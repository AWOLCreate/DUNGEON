"""Grey review renders. blender -b -P review.py -- <sheet> [high]
sheets: hand, fingers, arm, pose, elbow, wrist, fp   -> Review/<sheet>.png"""
import bpy, sys, os, math, importlib
import numpy as np
from mathutils import Matrix, Vector
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
import armlib; importlib.reload(armlib)
from armlib import *

def setup(w=900, h=900, samples=48):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    s = bpy.context.scene
    s.render.engine = 'CYCLES'; s.cycles.samples = samples; s.cycles.use_denoising = True
    try:
        pr = bpy.context.preferences.addons['cycles'].preferences
        for t in ('OPTIX', 'CUDA', 'HIP', 'ONEAPI'):
            try: pr.compute_device_type = t
            except Exception: continue
            pr.get_devices()
            if any(d.type == t for d in pr.devices):
                for d in pr.devices: d.use = d.type == t
                s.cycles.device = 'GPU'; print('device', t); break
    except Exception as ex: print('cpu', ex)
    s.render.resolution_x, s.render.resolution_y = w, h
    s.view_settings.view_transform = 'Standard'
    wd = bpy.data.worlds.new('w'); s.world = wd; wd.use_nodes = True
    wd.node_tree.nodes['Background'].inputs[0].default_value = (.32, .33, .35, 1); wd.node_tree.nodes['Background'].inputs[1].default_value = .55
    return s

def to_bl(V):  # right-arm mm (x right, y up, z forward) -> Blender metres, viewed as in the game: x right, y forward, z up
    V = np.asarray(V); return np.stack([V[:, 0], V[:, 2], V[:, 1]], 1) / 1000.0

def mesh_obj(name, V, F, col=(.42, .42, .42), smooth=True):
    me = bpy.data.meshes.new(name); me.from_pydata(to_bl(V).tolist(), [], [tuple(reversed(f)) for f in F.tolist()]); me.update()
    if smooth: me.shade_smooth()
    o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o)
    m = bpy.data.materials.new(name); m.use_nodes = True
    b = m.node_tree.nodes['Principled BSDF']; b.inputs['Base Color'].default_value = (*col, 1); b.inputs['Roughness'].default_value = .55
    me.materials.append(m); return o

def light(loc, tgt, size, power):
    l = bpy.data.lights.new('l', 'AREA'); l.size = size; l.energy = power
    o = bpy.data.objects.new('l', l); o.location = loc; bpy.context.scene.collection.objects.link(o)
    o.rotation_euler = (Vector(tgt) - Vector(loc)).to_track_quat('-Z', 'Y').to_euler(); return o

def view(tgt, frm, upv, size, path, persp=None):
    """frm: direction from target to camera, in the arm's own axes (x, y up, z fwd). Key light sits up and left of the camera."""
    s = bpy.context.scene
    conv = lambda a: Vector((a[0], a[2], a[1]))
    t = conv(tgt) / 1000; d = conv(frm).normalized(); u = conv(upv)
    cam = bpy.data.cameras.new('c'); o = bpy.data.objects.new('c', cam); s.collection.objects.link(o)
    r = u.cross(d).normalized(); u = d.cross(r).normalized()
    m = Matrix((r, u, d)).transposed().to_4x4(); m.translation = t + d * (persp or .8); o.matrix_world = m
    if persp: cam.lens_unit = 'FOV'; cam.angle = 2 * math.atan(size / 2000 / persp)
    else: cam.type = 'ORTHO'; cam.ortho_scale = size / 1000
    cam.clip_start = .01
    s.camera = o
    k = size / 200
    L = [light(t + (d * .5 + u * .55 - r * .6) * .5 * k, t, .16 * k, 3.2 * k * k), light(t + (d * .3 - u * .3 + r * .9) * .5 * k, t, .3 * k, .8 * k * k),
         light(t + (-d * .7 + u * .5 + r * .5) * .5 * k, t, .2 * k, 2.2 * k * k)]
    s.render.filepath = path; bpy.ops.render.render(write_still=True)
    for q in L + [o]: bpy.data.objects.remove(q)

def sheet(paths, cols, out):
    ims = []
    for p in paths:
        im = bpy.data.images.load(p); w, h = im.size
        a = np.empty(w * h * 4, np.float32); im.pixels.foreach_get(a); ims.append(a.reshape(h, w, 4)[::-1]); bpy.data.images.remove(im); os.remove(p)
    rows = []
    while len(ims) % cols: ims.append(np.zeros_like(ims[0]))
    for i in range(0, len(ims), cols): rows.append(np.concatenate(ims[i:i + cols], 1))
    a = np.concatenate(rows, 0)[::-1]
    im = bpy.data.images.new('s', a.shape[1], a.shape[0]); im.pixels.foreach_set(np.ascontiguousarray(a, np.float32).ravel())
    im.filepath_raw = out; im.file_format = 'PNG'; im.save()

def vnormals(v, f):
    n = np.cross(v[f[:, 2]] - v[f[:, 0]], v[f[:, 3]] - v[f[:, 1]]); o = np.zeros_like(v)
    for i in range(4): np.add.at(o, f[:, i], n)
    return -nrm(o)                      # the right arm's faces are wound inwards in this space

def subdivide(V, F, level):
    me = bpy.data.meshes.new('t'); me.from_pydata(V.tolist(), [], F.tolist())
    o = bpy.data.objects.new('t', me); bpy.context.scene.collection.objects.link(o)
    m = o.modifiers.new('s', 'SUBSURF'); m.levels = level; m.boundary_smooth = 'PRESERVE_CORNERS'
    e = o.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh()
    v = np.empty(len(e.vertices) * 3); e.vertices.foreach_get('co', v)
    f = np.empty(len(e.polygons) * 4, int); e.loops.foreach_get('vertex_index', f)
    v = v.reshape(-1, 3); f = f.reshape(-1, 4); o.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh_clear()
    bpy.data.objects.remove(o); return v, f

# ---- posing: plain linear skinning, exactly what the game does
def rot(axis, deg):
    a = nrm(axis); t = math.radians(deg); K = np.array([[0, -a[2], a[1]], [a[2], 0, -a[0]], [-a[1], a[0], 0]])
    return np.eye(3) + math.sin(t) * K + (1 - math.cos(t)) * K @ K

def pose(arm, V, names, W, rots):
    """rots: bone -> 3x3 rotation about its own head, in rest axes, applied on top of its parent."""
    B = bones(arm); G = {}
    for n in names:
        h, _, _, par = B[n]; h = np.array(h, float)
        R = rots.get(n, np.eye(3)); L = np.eye(4); L[:3, :3] = R; L[:3, 3] = h - R @ h
        G[n] = (G[par] if par else np.eye(4)) @ L
    out = np.zeros_like(V)
    for i, n in enumerate(names):
        w = W[:, i]; m = w > 0
        if m.any(): out[m] += w[m, None] * (V[m] @ G[n][:3, :3].T + G[n][:3, 3])
    return out

def hinge(arm, n):
    h, t, u, _ = bones(arm)[n]; d = nrm(np.array(t, float) - np.array(h, float)); return np.cross(u, d)   # + = flexion

def curl(arm, a, b, c, spread=None):
    r = {}
    for f in FN:
        for p, q in zip(('Proximal', 'Intermediate', 'Distal'), (a, b, c)): r[f + p] = rot(hinge(arm, f + p), q)
    return r

def thumb(arm, r, opp=(0, 0, 0), ip=(0, 0)):
    ax = nrm(np.array(THUMB_DIR[0])); u = bones(arm)['ThumbProximal'][2]; h = np.cross(u, ax)
    r['ThumbProximal'] = rot(ax, opp[2]) @ rot(u, opp[1]) @ rot(h, opp[0])
    r['ThumbIntermediate'] = rot(hinge(arm, 'ThumbIntermediate'), ip[0]); r['ThumbDistal'] = rot(hinge(arm, 'ThumbDistal'), ip[1])
    return r

HV = [((5, 0, 92), (0, 1, 0), (0, 0, 1), 235), ((5, 0, 92), (0, -1, 0), (0, 0, 1), 235), ((-10, -5, 92), (-1, .15, 0), (0, 0, 1), 235),
      ((5, 0, 92), (1, .1, 0), (0, 0, 1), 235), ((-5, -5, 88), (-.65, .75, .35), (0, 0, 1), 225), ((-5, -5, 88), (-.55, -.8, .3), (0, 0, 1), 225)]

def main():
    args = sys.argv[sys.argv.index('--') + 1:]; what = args[0]; high = 'high' in args
    R = os.path.join(HERE, 'Review'); os.makedirs(R, exist_ok=True)
    s = setup(); arm = Arm()
    V, F, tags, V0 = build_calm(arm); mv = ((V - V0) * nrm(np.c_[V0[:, :2], 0 * V0[:, 2]])).sum(1)
    for a_, b_ in ((-300, -200), (-200, -120), (-120, -50), (-50, 0), (0, 36)): q_ = mv[(V0[:, 2] > a_) & (V0[:, 2] < b_)]; print('moved outwards mm at z', a_, b_, np.percentile(q_, [0, 10, 50, 90, 100]).round(1))
    names, W = weights(arm, V, tags)
    print('quads', len(F), 'tris', len(F) * 2, 'verts', len(V))
    # honesty checks
    a_, b_, c_ = V[F[:, 0]], V[F[:, 1]], V[F[:, 2]]
    fn = np.cross(b_ - a_, c_ - a_); g = arm.grad(V[F].mean(1), 1)[1]
    print('faces against the surface:', int((((fn * g).sum(1)) > 0).sum()), 'or', int((((fn * g).sum(1)) < 0).sum()))
    def shoot(sh, P, Fa, views, cols, tag, persp=None):
        ob = mesh_obj('m', P, Fa); ps = []
        for i, v in enumerate(views):
            p = os.path.join(R, '_%s%d.png' % (tag, i)); view(v[0], v[1], v[2], v[3], p, v[4] if len(v) > 4 else None); ps.append(p)
        bpy.data.objects.remove(ob); return ps
    def fine(P, Fa):
        if not high: return P, Fa
        if what in ('hand', 'fingers', 'web'): Fa = Fa[(P[Fa][:, :, 2] > -62).all(1)]; u_ = np.unique(Fa); m_ = np.zeros(len(P), int); m_[u_] = np.arange(len(u_)); P = P[u_]; Fa = m_[Fa]
        v, f = subdivide(P, Fa, 3); print('high', len(v)); return arm.project_along(v, vnormals(v, f), 2)[0], f
    if what in ('hand', 'all'):
        s.render.resolution_x, s.render.resolution_y = 660, 880
        P, Fa = fine(V, F); sheet(shoot(what, P, Fa, HV, 3, 'h'), 3, os.path.join(R, 'hand%s.png' % ('_high' if high else '')))
    if what in ('fingers',):
        s.render.resolution_x, s.render.resolution_y = 1000, 700
        P, Fa = fine(V, F)
        views = [((-15, 0, 140), (-.1, 1, .2), (0, 0, 1), 90), ((0, -5, 80), (0, -1, 0), (0, 0, 1), 110), ((-60, -20, 78), (-.7, .7, .2), (0, 0, 1), 80), ((0, 5, 80), (0, .8, .6), (0, 0, 1), 110)]
        sheet(shoot(what, P, Fa, views, 2, 'f'), 2, os.path.join(R, 'fingers%s.png' % ('_high' if high else '')))
    if what in ('arm', 'all'):
        s.render.resolution_x, s.render.resolution_y = 1500, 420
        P, Fa = fine(V, F)
        views = [((0, 0, -180), d, (0, 1, 0) if abs(d[1]) < .5 else (-1, 0, 0), 740) for d in ((0, 1, 0), (0, -1, 0), (-1, 0, 0), (1, 0, 0))]
        sheet(shoot(what, P, Fa, views, 1, 'a'), 1, os.path.join(R, 'arm%s.png' % ('_high' if high else '')))
    if what == 'wire':
        s.render.resolution_x, s.render.resolution_y = 1000, 1100
        ob = mesh_obj('w', V, F, (.6, .6, .6)); m2 = ob.copy(); m2.data = ob.data.copy(); s.collection.objects.link(m2)
        md = m2.modifiers.new('w', 'WIREFRAME'); md.thickness = .0005; md.offset = 0; md.use_even_offset = False
        m2.data.materials[0] = bpy.data.materials.new('k'); m2.data.materials[0].use_nodes = True; m2.data.materials[0].node_tree.nodes['Principled BSDF'].inputs[0].default_value = (.01, .01, .01, 1)
        ps = []
        for i, v in enumerate([HV[0], HV[1], ((-38, -5, 60), (-.55, .75, .5), (0, 0, 1), 80), ((-38, -5, 60), (-.3, -.8, .6), (0, 0, 1), 80)]): p = os.path.join(R, '_w%d.png' % i); view(*v, p); ps.append(p)
        sheet(ps, 2, os.path.join(R, 'wire.png'))
    if what == 'web':
        s.render.resolution_x, s.render.resolution_y = 800, 800
        vs = [((-34, -5, 60), d, (0, 0, 1), 85) for d in ((-.55, .75, .5), (-.3, -.8, .6), (-1, .1, .2))] + [((0, 5, 82), d, (0, 0, 1), 110) for d in ((0, 1, .1), (.3, .6, .8), (0, -1, .3))]
        ps = shoot(what, *((V, F) if not high else fine(V, F)), vs, 3, 'v'); sheet(ps, 3, os.path.join(R, 'web%s.png' % ('_high' if high else '')))
    if what in ('pose', 'all'):
        s.render.resolution_x, s.render.resolution_y = 760, 760; ps = []
        fist = thumb(arm, curl(arm, 78, 92, 58), (18, -30, 42), (25, 45))
        grip = thumb(arm, curl(arm, 48, 66, 32), (8, -14, 34), (14, 22))
        for k, (nm, r) in enumerate((('fist', fist), ('grip', grip))):
            Q = pose(arm, V, names, W, r); cyl = None
            if nm == 'grip': cyl = cylinder((0, -28.5, 82), (1, .05, -.08), 17, 170)
            vs = [((-8, -15, 65), d, (0, 0, 1) if abs(d[1]) > .6 else (0, 1, 0), 175) for d in ((-.3, .9, .35), (-.9, .25, .5), (0, -1, .15), (.8, .3, .6))]
            ps += shoot(what, Q, F, vs, 4, 'p%d' % k)
            if cyl: bpy.data.objects.remove(cyl)
        sheet(ps, 4, os.path.join(R, 'pose.png'))
    if what in ('elbow', 'all'):
        s.render.resolution_x, s.render.resolution_y = 760, 620; ps = []
        ax = np.cross(arm_dir(0), (0, 0, 1)) * -1   # flexion: forearm towards the pit of the elbow
        for a in (45, 110, 130):
            H = rot(ax, a / 2)
            r = {'LowerArm': rot(ax, a), 'ElbowHelp': H}
            Q = pose(arm, V, names, W, r)
            side = nrm(np.cross(arm_dir(0), (0, 0, 1)))
            vs = [((0, 0, -255), side, arm_dir(0), 420), ((0, 0, -255), -side, arm_dir(0), 420), ((0, 0, -255), arm_dir(180) + np.array([0, 0, .5]), (0, 0, 1), 420)]
            ps += shoot(what, Q, F, vs, 3, 'e%d' % a)
        sheet(ps, 3, os.path.join(R, 'elbow.png'))
    if what in ('wrist', 'all'):
        s.render.resolution_x, s.render.resolution_y = 760, 560; ps = []
        for k, (fx, rl) in enumerate(((75, 0), (-75, 0), (0, 80), (-60, 50))):
            H = rot((0, 0, 1), rl) @ rot((1, 0, 0), fx); T_ = rot((0, 0, 1), rl * .55)
            r = {'Hand': H, 'ForearmTwist': T_, 'WristHelp': half(T_, H)}
            Q = pose(arm, V, names, W, r)
            vs = [((0, 0, -15), (-1, .2, 0), (0, 1, 0), 330), ((0, 0, -15), (.2, 1, 0), (-1, 0, 0), 330), ((0, 0, -15), (1, .2, 0), (0, 1, 0), 330)]
            ps += shoot(what, Q, F, vs, 3, 'w%d' % k)
        sheet(ps, 3, os.path.join(R, 'wrist.png'))

def half(A, B):
    """slerp(A, B, 1/2)"""
    return np.array((Matrix(A).to_quaternion().slerp(Matrix(B).to_quaternion(), .5)).to_matrix())

def cylinder(c, axis, r, L):
    n = nrm(np.array(axis, float)); a = nrm(np.cross(n, (0, 0, 1))); b = np.cross(n, a); V = []; F = []
    for s in (-.5, .5):
        for i in range(48):
            t = i / 48 * 2 * math.pi; V.append(np.array(c) + n * L * s + (a * math.cos(t) + b * math.sin(t)) * r)
    F = np.array([(i, (i + 1) % 48, 48 + (i + 1) % 48, 48 + i) for i in range(48)])
    return mesh_obj('cyl', np.array(V), F, (.12, .16, .25))

if __name__ == '__main__': main()
