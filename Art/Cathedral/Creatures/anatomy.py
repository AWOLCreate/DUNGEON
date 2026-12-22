# Shared tools for the Drowned Cathedral's creatures. Each creature's script imports this and:
#   1. builds its body from parts (tube, ball, lathe, flesh ...), every part tied to a bone or skinned across several;
#   2. calls rig(), which joins the parts and builds the skeleton;
#   3. writes its motions with clip(): poses in seconds, limbs given as places to reach (solved here, frame by frame),
#      so a planted foot stays planted and a blow lands on the frame moves.json says it does;
#   4. calls skin(), which paints the procedural materials (skins.py) into one set of textures;
#   5. calls finish(), which writes <Name>.blend and <Name>.fbx.
# Creatures face -Y and stand on z=0; +X is their left. Metres.   python3 <script>.py   (needs the bpy module)
import bpy, bmesh, math, os, json, sys
import numpy as np
from math import sin, cos, pi, radians, sqrt
from mathutils import Vector as V, Quaternion as Q, Matrix as M, noise
from scipy.interpolate import PchipInterpolator
bpy.ops.wm.read_factory_settings(use_empty=True)
here = os.path.dirname(os.path.abspath(__file__))
sc = bpy.context.scene
FPS = 30
sc.render.fps = FPS
MOVES = json.load(open(os.path.join(here, 'moves.json')))
parts, bones, order = [], {}, []
UP = V((0, 0, 1))


def bone(k, a, t, parent=''):
    bones[k] = (V(a), V(t), parent); order.append(k)


# ---- Parts ---------------------------------------------------------------------------------------------------------------
def solid(name, verts, faces, mat, tie='', smooth=True):
    me = bpy.data.meshes.new(name); me.from_pydata([tuple(v) for v in verts], [], faces); me.update()
    return adopt(bpy.data.objects.new(name, me), mat, tie, smooth)


def adopt(ob, mat, tie='', smooth=True):
    if ob.name not in sc.collection.objects: sc.collection.objects.link(ob)
    m = bpy.data.materials.get(mat) or bpy.data.materials.new(mat)
    ob.data.materials.clear(); ob.data.materials.append(m)
    for p in ob.data.polygons: p.use_smooth = smooth
    if isinstance(tie, str) and tie: ob.vertex_groups.new(name=tie).add(list(range(len(ob.data.vertices))), 1, 'REPLACE')
    elif callable(tie): soft(ob, tie)
    parts.append(ob); return ob


def soft(ob, near, sigma=.12, turns=6):
    # Skin across bones: near(x,y,z) names the candidates; the nearest pull hardest and the seams are smoothed.
    me = ob.data; n = len(me.vertices); names = list(bones); at = {k: i for i, k in enumerate(names)}; w = np.zeros((n, len(names)))
    for v in me.vertices:
        got = near(*v.co)
        if isinstance(got, tuple): got, sigma = got
        score = []
        for k in got:
            a, t, _ = bones[k]; d = t - a; off = v.co - a - d * max(0, min(1, (v.co - a).dot(d) / d.length_squared)); score.append((off.length_squared, k))
        base = min(score)[0]
        for r, k in score: w[v.index, at[k]] = math.exp((base - r) / sigma ** 2)
    w /= w.sum(1, keepdims=True)
    e = np.array([x.vertices[:] for x in me.edges])
    a, b = np.concatenate([e, e[:, ::-1]]).T; count = np.bincount(a, minlength=n)[:, None].clip(1)
    for _ in range(turns):
        s = np.zeros_like(w); np.add.at(s, a, w[b]); w = .4 * w + .6 * s / count
    ob.vertex_groups.clear(); groups = [ob.vertex_groups.new(name=k) for k in names]
    for i in range(n):
        best = np.argsort(w[i])[-4:]; total = w[i][best].sum()
        for j in best:
            if w[i, j] / total > .004: groups[j].add([i], float(w[i, j] / total), 'REPLACE')


def frames(pts, start=None):
    # A frame that travels along a path without twisting: (tangent, side, up) at each point.
    x = None; out = []
    for i in range(len(pts)):
        t = (pts[min(len(pts) - 1, i + 1)] - pts[max(0, i - 1)]).normalized()
        if x is None: x = V(start) if start else (V((1, 0, 0)) if abs(t.x) < .88 else V((0, 1, 0)))
        y = t.cross(x).normalized(); x = y.cross(t).normalized(); out.append((t, x, y))
    return out


def tube(path, mat, tie='', n=12, shape=None, start=None, smooth=True, caps=True, name='Tube'):
    # path: (x,y,z,r) or (x,y,z,rx,ry). shape(turn 0..1, along 0..1) scales the radius: ridges, keels, flats.
    pts = [V(p[:3]) for p in path]; fr = frames(pts, start); verts = []; faces = []
    for i, p in enumerate(pts):
        _, x, y = fr[i]; a, c = path[i][3], path[i][-1]; u = i / max(1, len(pts) - 1)
        for k in range(n):
            t = k * 2 * pi / n; q = shape(k / n, u) if shape else 1
            verts.append(p + x * a * q * cos(t) + y * c * q * sin(t))
            if i: d = i * n + k; e = i * n + (k + 1) % n; faces.append((d - n, e - n, e, d))
    if caps: faces += [tuple(reversed(range(n))), tuple(range(len(verts) - n, len(verts)))]
    return solid(name, verts, faces, mat, tie, smooth)


def ball(p, size, mat, tie='', turn=None, n=14, rings=9, smooth=True, name='Ball'):
    size = (size,) * 3 if isinstance(size, (int, float)) else size; verts = []; faces = []; q = turn if isinstance(turn, Q) else Q((1, 0, 0, 0))
    if isinstance(turn, (tuple, list)): q = euler(turn)
    for i in range(1, rings):
        t = -pi / 2 + pi * i / rings
        for k in range(n):
            a = 2 * pi * k / n; verts.append(V(p) + q @ V((size[0] * cos(t) * cos(a), size[1] * cos(t) * sin(a), size[2] * sin(t))))
            if i > 1: d = (i - 1) * n + k; e = (i - 1) * n + (k + 1) % n; faces.append((d - n, e - n, e, d))
    lo, hi = len(verts), len(verts) + 1; verts += [V(p) - q @ V((0, 0, size[2])), V(p) + q @ V((0, 0, size[2]))]; top = (rings - 2) * n
    for k in range(n): faces += [(lo, (k + 1) % n, k), (hi, top + k, top + (k + 1) % n)]
    return solid(name, verts, faces, mat, tie, smooth)


def spike(p, d, length, r, mat, tie='', n=6, bend=0):
    d = V(d).normalized(); s = d.cross(UP) if abs(d.z) < .9 else V((1, 0, 0)); lift = s.cross(d).normalized() * bend
    p = V(p); return tube([(*(p - d * r * .6), r * 1.1), (*(p + d * length * .35), r * .72), (*(p + d * length * .72 + lift * .5), r * .4), (*(p + d * length + lift), r * .05)], mat, tie, n, name='Spike')


def flesh(spheres, mat, tie, voxel=.04, keep=.35, name='Flesh'):
    # Soft bodies: overlapping balls (x,y,z,r) or capsules between consecutive entries of a list, melted into one skin.
    made = []
    for s in spheres:
        chain = s if isinstance(s[0], (tuple, list)) else [s]
        for i, c in enumerate(chain):
            bpy.ops.mesh.primitive_uv_sphere_add(segments=20, ring_count=12, radius=1, location=c[:3]); o = bpy.context.object
            o.scale = c[3:6] if len(c) > 5 else (c[3],) * 3; made.append(o)
            if i:
                a, b = V(chain[i - 1][:3]), V(c[:3]); d = b - a
                bpy.ops.mesh.primitive_cone_add(vertices=20, radius1=chain[i - 1][3] * .98, radius2=c[3] * .98, depth=d.length, location=(a + b) / 2, rotation=d.to_track_quat('Z', 'Y').to_euler()); made.append(bpy.context.object)
    bpy.ops.object.select_all(action='DESELECT')
    for o in made: o.select_set(True)
    bpy.context.view_layer.objects.active = made[0]; bpy.ops.object.transform_apply(location=False, rotation=True, scale=True); bpy.ops.object.join(); o = bpy.context.object
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    o.data.remesh_voxel_size = voxel; bpy.ops.object.voxel_remesh()
    for kind, kw in (('SMOOTH', dict(factor=.8, iterations=6)), ('DECIMATE', dict(ratio=keep))):
        m = o.modifiers.new(kind, kind)
        for k, v in kw.items(): setattr(m, k, v)
        bpy.ops.object.modifier_apply(modifier=m.name)
    o.name = name; return adopt(o, mat, tie)


def rough(ob, height, scale, seed=0, octaves=3):
    # Push a part's surface in and out along its normals: nothing grown is ever smooth.
    me = ob.data; ns = [v.normal.copy() for v in me.vertices]
    for v, n in zip(me.vertices, ns): v.co += n * (noise.fractal(v.co * scale + V((seed * 7.1, seed * 3.3, 0)), 1, 2, octaves) * height)
    me.update(); return ob


def euler(d): return Q((0, 0, 1), radians(d[2])) @ Q((0, 1, 0), radians(d[1])) @ Q((1, 0, 0), radians(d[0]))


# ---- Skeleton ------------------------------------------------------------------------------------------------------------
def join(obs, name):
    bpy.ops.object.select_all(action='DESELECT')
    for o in obs: o.select_set(True)
    bpy.context.view_layer.objects.active = obs[0]; bpy.ops.object.join(); o = bpy.context.object; o.name = o.data.name = name; return o


def rig(name, crease=50):
    global arm, mesh, rest
    mesh = join(parts, name + ' skin'); parts[:] = [mesh]
    data = bpy.data.armatures.new(name + ' bones'); arm = bpy.data.objects.new('Rig', data); sc.collection.objects.link(arm)
    bpy.ops.object.select_all(action='DESELECT'); arm.select_set(True); bpy.context.view_layer.objects.active = arm
    bpy.ops.object.mode_set(mode='EDIT')
    for k in order:
        a, t, up = bones[k]; e = data.edit_bones.new(k); e.head = a; e.tail = t
        if up: e.parent = data.edit_bones[up]
    bpy.ops.object.mode_set(mode='OBJECT')
    mesh.parent = arm; mesh.modifiers.new('Skin', 'ARMATURE').object = arm
    mesh.data.set_sharp_from_angle(angle=radians(crease))
    rest = {k: data.bones[k].matrix_local.to_quaternion() for k in order}
    loose = sum(not v.groups for v in mesh.data.vertices); most = max(len(v.groups) for v in mesh.data.vertices)
    tris = sum(len(p.vertices) - 2 for p in mesh.data.polygons)
    print(f'{name}: {len(mesh.data.vertices)} vertices, {tris} triangles, {len(order)} bones, {loose} untied, at most {most} influences')
    assert not loose and most <= 4
    arm.animation_data_create()
    for p in arm.pose.bones: p.rotation_mode = 'QUATERNION'
    return mesh


# A body posed in numbers: where each bone is and how it is turned, parents first. Turns are written in the creature's own
# axes (x pitch, y roll, z yaw, degrees), like Art/PhaseIII/forge.py.
class Body:
    def __init__(s, pose, limbs):
        s.turn, s.at, s.local = {}, {}, {}; s.pose = pose; s.limbs = limbs
        s.move = V(pose.get('move', (0, 0, 0)))
        solved = {k for l in limbs.values() for k in l['bones']}; late = []
        for k in order:
            if k in solved or late and bones[k][2] in late: late.append(k); continue
            s.set(k, euler(pose.get(k, (0, 0, 0))))
        for name, l in limbs.items(): l['solve'](s, name, l)
        for k in order:
            if k not in s.turn: s.set(k, euler(pose.get(k, (0, 0, 0))))

    def base(s, k):
        a, _, up = bones[k]
        if not up: return Q((1, 0, 0, 0)), a + s.move
        return s.turn[up], s.at[up] + s.turn[up] @ (a - bones[up][0])

    # delta: the turn, in the creature's axes, on top of the parent's. The FK way.
    def set(s, k, delta):
        q, p = s.base(k); s.turn[k] = q @ delta; s.at[k] = p
        up = bones[k][2]; r = rest[k]; s.local[k] = r.inverted() @ delta @ r

    # world: the bone's whole turn from rest, whatever its parent does. The IK way.
    def force(s, k, world):
        q, p = s.base(k); s.set(k, q.inverted() @ world)

    def aim(s, k, d, twist=0):
        # Point a bone along d with the least turning from where its parent would carry it.
        q, p = s.base(k); along = q @ (bones[k][1] - bones[k][0]).normalized(); d = V(d).normalized()
        t = along.rotation_difference(d) @ q
        if twist: t = Q(d, radians(twist)) @ t
        s.force(k, t)

    def tip(s, k): return s.at[k] + s.turn[k] @ (bones[k][1] - bones[k][0])

    def point(s, k, p): return s.at[k] + s.turn[k] @ (V(p) - bones[k][0])


def bend(root, goal, a, b, pole):
    # Two lengths from root to goal, bent toward the pole: the elbow's place.
    d = goal - root; r = min(max(d.length, abs(a - b) + 1e-3), (a + b) * .999); d = d.normalized()
    x = (a * a - b * b + r * r) / (2 * r); y = sqrt(max(0, a * a - x * x)); side = (pole - d * pole.dot(d))
    side = side.normalized() if side.length > 1e-5 else d.orthogonal().normalized()
    return root + d * x + side * y


def length(k): return (bones[k][1] - bones[k][0]).length


# ---- Motions -------------------------------------------------------------------------------------------------------------
def spread(keys):
    # Keys without a time share what is left evenly.
    ts = [k[0] if isinstance(k, tuple) else None for k in keys]; ps = [k[1] if isinstance(k, tuple) else k for k in keys]
    if ts[0] is None: ts[0] = 0
    if ts[-1] is None: ts[-1] = 1
    i = 0
    while i < len(ts):
        if ts[i] is None:
            j = i
            while ts[j] is None: j += 1
            for m in range(i, j): ts[m] = ts[i - 1] + (ts[j] - ts[i - 1]) * (m - i + 1) / (j - i + 1)
            i = j
        i += 1
    return ts, ps


def flat(pose):
    out = {}
    for k, v in pose.items():
        if isinstance(v, dict):
            for j, w in v.items(): out[(k, j)] = w
        else: out[(k, '')] = v
    return out


def curves(keys, loop):
    ts, ps = spread(keys); fs = [flat(p) for p in ps]; names = {}
    for f in fs:
        for k, v in f.items(): names.setdefault(k, np.atleast_1d(np.zeros_like(np.array(v, float))))
    made = {}
    for k, zero in names.items():
        # A channel a key does not name keeps its neighbours' curve, except turns, which rest at zero.
        pts = [(t, np.atleast_1d(np.array(f[k], float))) for t, f in zip(ts, fs) if k in f] if k[1] else [(t, np.atleast_1d(np.array(f.get(k, zero), float))) for t, f in zip(ts, fs)]
        x = [p[0] for p in pts]; y = np.array([p[1] for p in pts])
        if len(x) == 1: made[k] = (lambda t, c=y[0]: c); continue
        if loop:   # wrap a turn either side so the ends meet moving
            x = [t - 1 for t in x[:-1]] + x + [t + 1 for t in x[1:]]; y = np.concatenate([y[:-1], y, y[1:]])
        made[k] = PchipInterpolator(np.array(x), y, axis=0, extrapolate=True)
    return made


def channelbag(act):
    slot = act.slots.new(id_type='OBJECT', name='Rig'); layer = act.layers.new('Layer'); strip = layer.strips.new(type='KEYFRAME')
    return slot, strip.channelbag(slot, ensure=True)


clips, loops = {}, {}
arm = None


def dry(table):
    # Motions only: the bones as plain numbers (name -> (head, tail, parent)), no body and nothing written. The poses are kept in clips[name] = (seconds, track).
    global rest, arm
    bones.clear(); order.clear(); [bone(k, a, t, up) for k, (a, t, up) in table.items()]; rest = {k: Q((1, 0, 0, 0)) for k in order}; arm = None


LIMBS, ALSO = {}, None


CALM = None
def living(limbs, also=None):
    # The limbs every clip solves, and what is laid over every clip: breath, feelers and hair that trail behind.
    global LIMBS, ALSO
    LIMBS, ALSO = limbs, also


def beats(name):
    # The clock of a blow: K(0,x) is x of the way through its wind-up, K(1,x) through its blow, K(2,x) through its recovery.
    m = next(m for l in MOVES.values() if isinstance(l, list) for m in l if m['id'] == name); w = [m['startup'], m['active'], m['recovery']]; whole = sum(w)
    return whole, lambda part, x: (sum(w[:part]) + w[part] * x) / whole


def clip(name, seconds, *keys, loop=False, limbs=None, also=None):
    # Poses at shares of the clip. also(pose, t, seconds) may add to a pose at every frame.
    n = max(1, round(seconds * FPS)); cs = curves(keys, loop); limbs = LIMBS if limbs is None else limbs
    quats = {k: np.empty((n + 1, 4)) for k in order}; moves = np.empty((n + 1, 3)); root = order[0]; held = {}
    track = []
    def at(t):
        t = t % 1 if loop else min(1, max(0, t)); pose = {}
        for (k, j), c in cs.items():
            v = c(t); v = float(v[0]) if len(np.atleast_1d(v)) == 1 else tuple(float(q) for q in v)
            if j: pose.setdefault(k, {})[j] = v
            else: pose[k] = v
        if also and also is not ALSO: also(pose, t, seconds)
        return pose
    for f in range(n + 1):
        t = f / n; pose = at(t)
        if ALSO: ALSO(pose, t, seconds, at, loop)
        b = Body(pose, limbs); track.append(b)
        for k in order:
            q = b.local[k]
            if k in held and held[k].dot(q) < 0: q = -q
            held[k] = q; quats[k][f] = q
        moves[f] = rest[root].inverted() @ b.move
    loops[name] = loop
    if arm is None:
        # An elbow that would swing right round between one frame and the next is given time for it (robed_acts.calm).
        if CALM: track = CALM(track, limbs, loop)
        clips[name] = (seconds, track); return track
    if name in bpy.data.actions: bpy.data.actions.remove(bpy.data.actions[name])
    act = bpy.data.actions.new(name); act.use_fake_user = True; slot, bag = channelbag(act)
    x = np.arange(1, n + 2, dtype=float)
    def curve(path, i, y):
        c = bag.fcurves.new(path, index=i); c.keyframe_points.add(n + 1); c.keyframe_points.foreach_set('co', np.stack([x, y], 1).ravel().astype(np.float32))
        c.keyframe_points.foreach_set('interpolation', np.full(n + 1, 1, np.int32)); c.update()
    for k in order:
        for i in range(4): curve(f'pose.bones["{k}"].rotation_quaternion', i, quats[k][:, i])
    for i in range(3): curve(f'pose.bones["{root}"].location', i, moves[:, i])
    act.use_frame_range = True; act.frame_start = 1; act.frame_end = n + 1
    clips[name] = (seconds, track); return track


def play(name, t=0):
    act = bpy.data.actions[name]; arm.animation_data.action = act; arm.animation_data.action_slot = act.slots[0]
    sc.frame_set(1 + round(t * (act.frame_end - 1)))


# ---- Out -----------------------------------------------------------------------------------------------------------------
def finish(name):
    play('Idle'); bpy.ops.object.select_all(action='DESELECT'); arm.select_set(True); mesh.select_set(True); bpy.context.view_layer.objects.active = arm
    os.makedirs(os.path.join(here, name), exist_ok=True); out = os.path.join(here, name, name)
    bpy.ops.wm.save_as_mainfile(filepath=out + '.blend', compress=True)
    bpy.ops.export_scene.fbx(filepath=out + '.fbx', use_selection=True, add_leaf_bones=False, bake_anim_use_nla_strips=False, bake_anim_use_all_actions=True,
                             bake_anim_force_startend_keying=True, bake_anim_simplify_factor=.25, use_mesh_modifiers=False, mesh_smooth_type='FACE', path_mode='STRIP', axis_forward='-Z', axis_up='Y')
    old = out + '.blend1'
    if os.path.exists(old): os.remove(old)
    print(f'{name}: {len(clips)} clips, {os.path.getsize(out + ".fbx") / 1e6:.1f} MB')


def shrink(k):
    # Motions written k times too large, for a body drawn so: everything back to true metres, once, when all clips are made.
    for a in list(bones): h, t, up = bones[a]; bones[a] = (h * k, t * k, up)
    for sec, track in clips.values():
        for b in track: b.move = b.move * k; b.at = {a: p * k for a, p in b.at.items()}


# What each blow's socket does while it can hurt, against what moves.json promises. Prints one line for each blow.
def strikes(name):
    bad = 0
    for m in MOVES[name]:
        if m['id'] not in clips: print('  MISSING', m['id']); bad += 1; continue
        seconds, track = clips[m['id']]; whole = m['startup'] + m['active'] + m['recovery']
        if abs(seconds - whole) > .034: print(f"  LENGTH {m['id']} clip {seconds:.2f} s, blow {whole:.2f} s"); bad += 1
        n = len(track) - 1; a, b = round(m['startup'] / whole * n), round((m['startup'] + m['active']) / whole * n)
        pts = [track[f].tip(m['socket']) for f in range(a, b + 1)]
        far = max(-p.y for p in pts); low = min(p.z for p in pts); path = sum((pts[i + 1] - pts[i]).length for i in range(len(pts) - 1))
        ok = m.get('free') or (far + m['radius'] >= m['reach'] - m.get('advance', 0) - .6 and low - m['radius'] < 1.3)
        bad += not ok
        print(f"  {'ok  ' if ok else 'WEAK'} {m['id']:<18} socket {m['socket']:<10} reaches {far:.1f} m ahead (asks {m['reach']}, steps {m.get('advance', 0)}), lowest {low:.1f} m, travels {path:.1f} m in {m['active']:.2f} s")
    print(f'{name}: {len(MOVES[name])} blows, {bad} to look at'); return bad
