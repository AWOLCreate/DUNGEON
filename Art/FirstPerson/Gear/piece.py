"""From parts to a file for the game: one UV layout, painted maps, both arms, FBX, materials. And the pictures to judge it by."""
import bpy, os, sys, math, time, hashlib
import numpy as np
from gearlib import *
from gearlib import HERE, OUT
import paint as PT
from bpy_extras.io_utils import axis_conversion
MAPS = os.path.join(OUT, 'Maps'); REV = os.path.join(HERE, 'Review')

def image(name, a, path=None, linear=False):
    h, w = a.shape[:2]; im = bpy.data.images.new(name, w, h, alpha=True); im.alpha_mode = 'CHANNEL_PACKED'
    if linear: im.colorspace_settings.name = 'Non-Color'
    q = np.ones((h, w, 4), np.float32); q[..., :a.shape[2]] = np.clip(a, 0, 1); im.pixels.foreach_set(q.ravel())
    if path: im.filepath_raw = path; im.file_format = 'PNG'; im.save()
    return im

class Piece:
    """mats: material name -> (paint function(c, part), material slot)"""
    def __init__(s, name, base, res=2048): s.name, s.base, s.res, s.parts, s.grounds, s.slots = name, base, res, [], {}, {}
    def add(s, *ps):
        for p in ps:
            if isinstance(p, (list, tuple)): s.add(*p)
            else: s.parts.append(p)
        return s
    # ---- one mesh of the right arm
    def join(s):
        V = []; F = []; st = []; W = []; own = []; E = []; n = 0; B = s.base; ix = {k: i for i, k in enumerate(B.names)}
        for k, p in enumerate(s.parts):
            V.append(p.V); E.append(p.E); w = p.W
            if isinstance(w, str): q = np.zeros((len(p.V), len(B.names))); q[:, ix[w]] = 1; w = q
            W.append(w); F += [tuple(x + n for x in f) for f in p.F]; st += p.st; own += [k] * len(p.F); n += len(p.V)
        s.V, s.E, s.W, s.F, s.st, s.own = np.vstack(V), np.vstack(E), np.vstack(W), F, st, np.array(own)
        # smooth shading over everything that meets
        fn = np.zeros_like(s.V); area = 0
        for k in (3, 4):
            f = np.array([q for q in F if len(q) == k], int)
            if len(f): g = np.cross(s.V[f[:, 2]] - s.V[f[:, 0]], s.V[f[:, k - 1]] - s.V[f[:, 1]]) if k == 4 else np.cross(s.V[f[:, 1]] - s.V[f[:, 0]], s.V[f[:, 2]] - s.V[f[:, 0]]); [np.add.at(fn, f[:, i], g) for i in range(k)]
        key = {}; m = np.zeros(n, int)
        for i, v in enumerate(np.round(s.V / 2e-3).astype(np.int64)): m[i] = key.setdefault(tuple(v), len(key))
        q = np.zeros((len(key), 3)); np.add.at(q, m, fn); s.N = nrm(q[m]); s.weld = m; s.tris = sum(len(f) - 2 for f in F); return s
    # ---- UV
    def pack(s):
        first = {}; use = []
        for k, p in enumerate(s.parts):
            if p.stack is None: use.append(k)
            elif p.stack not in first: first[p.stack] = k; use.append(k)
        U = [None] * len(s.F); fk = {k: [] for k in range(len(s.parts))}
        for i, k in enumerate(s.own): fk[k].append(i)
        V = []; F = []; uv = []; x = 0; idx = []
        for k in use:
            q = np.concatenate([np.array(s.st[i], float) for i in fk[k]]); lo = q.min(0); wide = np.ptp(q[:, 0]) + 5
            # a long strip is cut into lengths, or it would set the scale of the whole sheet
            cut = {i: int((np.mean([a for a, _ in s.st[i]]) - lo[0]) // 330) if wide > 480 else 0 for i in fk[k]}; wide += 6 * max(cut.values())
            for i in fk[k]: b = len(V); V += [s.V[j] for j in s.F[i]]; F.append(tuple(range(b, b + len(s.F[i])))); uv += [((a - lo[0] + x + 6 * cut[i]) / 1000, (c - lo[1]) / 1000) for a, c in s.st[i]]; idx.append(i)
            x += wide
        me = bpy.data.meshes.new('pk'); me.from_pydata([tuple(v) for v in V], [], F)
        import bmesh
        me.uv_layers.new(name='UVMap'); me.uv_layers[0].data.foreach_set('uv', np.array(uv, np.float32).ravel()); o = bpy.data.objects.new('pk', me); bpy.context.scene.collection.objects.link(o)
        # islands are found through shared corners: weld what shares both place and layout
        bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5); same = len(bm.faces) == len(F); bm.to_mesh(me) if same else None; bm.free()
        for q in bpy.context.selected_objects: q.select_set(False)
        bpy.context.view_layer.objects.active = o; o.select_set(True); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.select_all(action='SELECT')
        bpy.ops.uv.pack_islands(rotate=True, rotate_method='CARDINAL', scale=True, margin_method='FRACTION', margin=.0035, shape_method='CONCAVE'); bpy.ops.object.mode_set(mode='OBJECT')
        q = np.zeros(len(me.loops) * 2, np.float32); me.uv_layers[0].data.foreach_get('uv', q); q = q.reshape(-1, 2); k = 0; a0 = a1 = 0
        ar = lambda p: abs(sum(p[j][0] * p[(j + 1) % len(p)][1] - p[(j + 1) % len(p)][0] * p[j][1] for j in range(len(p)))) / 2
        for f, i in zip(me.polygons, idx): U[i] = q[f.loop_start:f.loop_start + f.loop_total].copy(); a0 += ar(s.st[i]); a1 += ar(U[i])
        for k, p in enumerate(s.parts):
            if p.stack is not None and first[p.stack] != k:
                for a, b in zip(fk[k], fk[first[p.stack]]): U[a] = U[b]
        bpy.data.objects.remove(o); s.U = U; s.k = math.sqrt(a1 / a0) * s.res; s.inuse = set(use); print('%s: %d tris both arms, UV used %.2f, %.1f texels a mm' % (s.name, s.tris * 2, a1, s.k)); return s
    # ---- texels
    def raster(s):
        R = s.res; tri = np.full((R, R), -1, np.int32); ba = np.zeros((R, R, 2), np.float32); T = []; To = []; Tl = []
        for i, f in enumerate(s.F):
            if s.own[i] not in s.inuse: continue
            for a in range(1, len(f) - 1):
                p = np.array([s.U[i][0], s.U[i][a], s.U[i][a + 1]], float) * R - .5; k = len(T); T.append((f[0], f[a], f[a + 1])); To.append(s.own[i]); Tl.append((s.st[i][0], s.st[i][a], s.st[i][a + 1]))
                lo = np.clip(np.floor(p.min(0) - .5).astype(int), 0, R - 1); hi = np.clip(np.ceil(p.max(0) + .5).astype(int) + 1, 1, R); d = (p[1][0] - p[0][0]) * (p[2][1] - p[0][1]) - (p[1][1] - p[0][1]) * (p[2][0] - p[0][0])
                if abs(d) < 1e-9: continue
                x = np.arange(lo[0], hi[0])[None]; y = np.arange(lo[1], hi[1])[:, None]
                u = ((x - p[0][0]) * (p[2][1] - p[0][1]) - (y - p[0][1]) * (p[2][0] - p[0][0])) / d; v = ((p[1][0] - p[0][0]) * (y - p[0][1]) - (p[1][1] - p[0][1]) * (x - p[0][0])) / d
                m = (u >= -.02) & (v >= -.02) & (u + v <= 1.02); w = tri[lo[1]:hi[1], lo[0]:hi[0]]; w[m] = k; q = ba[lo[1]:hi[1], lo[0]:hi[0]]; q[m, 0] = np.broadcast_to(u, m.shape)[m]; q[m, 1] = np.broadcast_to(v, m.shape)[m]
        s.tri, s.ba, s.T, s.To, s.Tl = tri, ba, np.array(T), np.array(To), np.array(Tl); return s
    def paint(s, ao=True):
        s.raster(); R = s.res; ok = s.tri >= 0; col = np.zeros((R, R, 3), np.float32); smo = np.zeros((R, R), np.float32); met = smo.copy(); H = smo.copy(); start = np.cumsum([0] + [len(p.V) for p in s.parts]); own = np.where(ok, s.To[s.tri], -1)
        A = s.bake_ao() if ao else np.ones((R, R), np.float32)
        for k in sorted(s.inuse):
            p = s.parts[k]; m = own == k
            if not m.any(): continue
            t = s.tri[m]; b = s.ba[m]; w = np.stack([1 - b[:, 0] - b[:, 1], b[:, 0], b[:, 1]], 1); v = s.T[t]; g = lambda a: (a[v] * w[..., None]).sum(1) if a.ndim == 2 else (a[v] * w).sum(1)
            X = {a: (q[v - start[k]] * w).sum(1) for a, q in p.X.items()}
            c = PT.C(g(s.V), nrm(g(s.N)), g(s.E), (s.Tl[t] * w[..., None]).sum(1), X); c.ao = A[m]; c.name = p.name; s.grounds[p.mat](c, p)
            if p.paint: p.paint(c, p)
            col[m] = np.clip(c.col, 0, 1); smo[m] = np.clip(c.smo, .02, .95); met[m] = np.clip(c.met, 0, 1); H[m] = c.h
        # height to normals, within each island only
        def nb(dy, dx): q = np.roll(H, (dy, dx), (0, 1)); o = np.roll(own, (dy, dx), (0, 1)); return np.where(o == own, q, H), (o == own)
        a, ma = nb(0, -1); b, mb = nb(0, 1); gx = (a - b) / np.maximum(ma.astype(int) + mb, 1) * s.k; a, ma = nb(-1, 0); b, mb = nb(1, 0); gy = (a - b) / np.maximum(ma.astype(int) + mb, 1) * s.k
        N = nrm(np.stack([-gx, -gy, np.ones_like(gx)], -1)); N[~ok] = (0, 0, 1)
        col *= (.55 + .45 * A)[..., None]
        for _ in range(10):      # bleed past the islands' edges
            bad = ~ok
            if not bad.any(): break
            cnt = np.zeros((R, R), np.float32); S = [np.zeros_like(q) for q in (col, smo, met, N, A)]
            for d in ((0, 1), (0, -1), (1, 0), (-1, 0)):
                o = np.roll(ok, d, (0, 1)) & bad; cnt += o
                for q, r in zip(S, (col, smo, met, N, A)): q[o] += np.roll(r, d, (0, 1))[o]
            g = cnt > 0
            for q, r in zip(S, (col, smo, met, N, A)): r[g] = q[g] / (cnt[g][:, None] if r.ndim == 3 else cnt[g])
            ok = ok | g
        fill = col[ok].mean(0); col[~ok] = fill; smo[~ok] = .3; A[~ok] = 1
        s.maps = dict(Color=col, Normal=N * .5 + .5, Mask=np.stack([met, A, A * 0, smo], -1)); return s
    def bake_ao(s):
        t0 = time.time(); sc = bpy.context.scene; R = min(1024, s.res); o = s.object('ao', right=True); me = o.data; me.materials.clear(); m = bpy.data.materials.new('ao'); m.use_nodes = True; me.materials.append(m)
        im = bpy.data.images.new('ao', R, R, alpha=False, float_buffer=True); im.colorspace_settings.name = 'Non-Color'; nd = m.node_tree.nodes.new('ShaderNodeTexImage'); nd.image = im; m.node_tree.nodes.active = nd
        for p in me.polygons: p.material_index = 0
        B = s.base; sk = bpy.data.meshes.new('sk'); sk.from_pydata((B.V / 1000).tolist(), [], (B.F if not B.flip else B.F[:, ::-1]).tolist()); so = bpy.data.objects.new('sk', sk); sc.collection.objects.link(so)
        gpu(); sc.cycles.samples = 48; sc.cycles.use_denoising = False
        if not sc.world: sc.world = bpy.data.worlds.new('w')
        sc.world.light_settings.distance = .014
        for q in bpy.context.selected_objects: q.select_set(False)
        o.select_set(True); bpy.context.view_layer.objects.active = o; bpy.ops.object.bake(type='AO', margin=6, use_clear=True)
        a = np.empty(R * R * 4, np.float32); im.pixels.foreach_get(a); a = a.reshape(R, R, 4)[..., 0]; bpy.data.objects.remove(o); bpy.data.objects.remove(so)
        a = sum(np.roll(a, (i, j), (0, 1)) * w for i, j, w in ((0, 0, .4), (0, 1, .15), (0, -1, .15), (1, 0, .15), (-1, 0, .15)))
        if s.res != R: a = np.repeat(np.repeat(a, s.res // R, 0), s.res // R, 1)
        print('ao %.0f s' % (time.time() - t0)); return .30 + .70 * np.clip(a * 1.08, 0, 1)          # never quite black: what is covered at rest comes into view when a joint bends
    # ---- Blender objects. With right=True the right arm alone, in armlib's axes, for baking and pictures.
    def object(s, name, right=False, V=None, N=None, side=None):
        V = s.V if V is None else V; N = s.N if N is None else N; slots = sorted({s.slots.get(p.mat, s.name) for p in s.parts}); mi = [slots.index(s.slots.get(s.parts[k].mat, s.name)) for k in s.own]
        if right: P = V / 1000; F = s.F; U = s.U; Q = N
        else:
            import build as AB
            a, b = AB.fbx(AB.unity(V, 1)), AB.fbx(AB.unity(V, -1)); n = len(V); d = N * np.array([-1, 1, 1]); P = np.vstack([a, b]); Q = np.vstack([d, d * np.array([-1, 1, 1])])
            F = [f[::-1] for f in s.F] + [tuple(x + n for x in f) for f in s.F]; U = [u[::-1] for u in s.U] + list(s.U); mi = mi + mi; m_ = len(s.F)
            if side == 'Right': P, Q, F, U, mi = P[:n], Q[:n], F[:m_], U[:m_], mi[:m_]
            if side == 'Left': P, Q, F, U, mi = P[n:], Q[n:], [tuple(x - n for x in f) for f in F[m_:]], U[m_:], mi[m_:]
        me = bpy.data.meshes.new(name); me.from_pydata(P.tolist(), [], F); me.uv_layers.new(name='UVMap'); me.uv_layers[0].data.foreach_set('uv', np.concatenate(U).astype(np.float32).ravel()); me.polygons.foreach_set('use_smooth', [True] * len(F)); me.polygons.foreach_set('material_index', mi)
        for q in slots:          # the name must be exactly the slot's: Unity finds the material by it
            old = bpy.data.materials.get(q)
            if old: old.name = 'old'
            m = bpy.data.materials.new(q); assert m.name == q; me.materials.append(m)
        me.update(); me.normals_split_custom_set_from_vertices([tuple(x) for x in Q]); o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o); s.slotnames = slots; return o
    # ---- onto the hand the game shows. Everything is made on armlib's hand; body.py takes it to the body's.
    def carry(s):
        import body as HAND
        global _W
        if '_W' not in globals(): 
            from mathutils.bvhtree import BVHTree
            old, new, F, tags, Vo, Vn, V0 = HAND.pair(); f = [tuple(map(int, q)) for q in F]; _W = (HAND.Warp(Vo, Vn), HAND.bones(new), BVHTree.FromPolygons(Vo.tolist(), f), BVHTree.FromPolygons(Vn.tolist(), f))
        s.V0, s.N0 = s.V, s.N; w = _W[0]; s.V = w.far(s.V); e = .4; J = np.stack([(w.far(s.V0 + d) - w.far(s.V0 - d)) / (2 * e) for d in np.eye(3) * e], 2)      # columns: where each axis goes
        s.N = nrm(np.linalg.solve(np.swapaxes(J, 1, 2) + np.eye(3) * 1e-6, s.N0[..., None])[..., 0]); s.N *= np.sign(np.linalg.det(J))[:, None]; s.bones = _W[1]
        # What lay close over the old skin lies as far over the new: in the web of the thumb the carrying alone lets skin through.
        def off(tree, p):
            c, n, i, d = tree.find_nearest(p, 12); return (None, 0) if c is None else (n, float(np.dot(np.subtract(p, c), n)))
        out = np.sign(off(_W[2], tuple(s.V0[np.argmax(s.V0[:, 1])]))[1]) or 1.; pushed = 0; low = 0.
        for i in range(len(s.V)):
            a = off(_W[2], s.V0[i])[1] * out
            if not 0 < a < 5: continue
            n, b = off(_W[3], s.V[i]); b *= out; want = max(min(a, 3.), .9)
            if n is not None and b < want: s.V[i] += np.array(n) * out * min(want - b, 4.); pushed += 1; low = min(low, b)
        print('kept clear of the skin: %d of %d points, the worst %.1f mm under it' % (pushed, len(s.V), low))
        print('carried: moved %.1f mm at most, squeezed to %.2f at worst' % (np.linalg.norm(s.V - s.V0, axis=1).max(), np.linalg.det(J).min())); return s
    # ---- files
    def export(s, tint=None, scale=None, side=None):
        """tint: slot -> (hex colour) for materials whose map is neutral and takes the outfit's dye"""
        import build as AB
        os.makedirs(MAPS, exist_ok=True); sc = bpy.context.scene; tint = tint or {}
        half = lambda a: a if a.shape[0] <= 1024 else (a[::2, ::2] + a[1::2, ::2] + a[::2, 1::2] + a[1::2, 1::2]) / 4
        if not hasattr(s, 'bones'): s.carry()
        for k, a in getattr(s, 'maps', {}).items():
            if side: break
            a = half(a) if k != 'Normal' else a; f = os.path.join(MAPS, '%s_%s.png' % (s.name, k)); image(s.name + k, a, f, k != 'Color'); texture_meta(f, k)
        o = s.object(s.name, side=side); G = axis_conversion(to_forward='-Z', to_up='Y').to_4x4(); ad = bpy.data.armatures.new('Rig'); ao = bpy.data.objects.new('Rig', ad); sc.collection.objects.link(ao); ao.matrix_world = G.inverted()
        for q in bpy.context.selected_objects: q.select_set(False)
        bpy.context.view_layer.objects.active = ao; ao.select_set(True); bpy.ops.object.mode_set(mode='EDIT')
        for pre, sd in (('Right', 1), ('Left', -1)):
            for nme, (h, t, up, par) in s.bones.items():
                e = ad.edit_bones.new(pre + nme); e.head = Vector(AB.fbx(AB.unity(h, sd))); e.tail = Vector(AB.fbx(AB.unity(t, sd))); e.align_roll(Vector(AB.fbx(np.array(up, float) * np.array([sd, 1, 1]))).cross(e.tail - e.head))
                if par: e.parent = ad.edit_bones[pre + par]
        bpy.ops.object.mode_set(mode='OBJECT'); n = len(s.V)
        for off, pre in ((0, 'Right'), (0 if side else n, 'Left')):
            for i, nme in enumerate(s.base.names):
                w = s.W[:, i]; nz = np.nonzero(w)[0]
                if nme.endswith('Tip'): continue
                vg = o.vertex_groups.new(name=pre + nme)
                if side and pre != side: continue
                for k in nz: vg.add([int(k) + off], float(w[k]), 'REPLACE')
        o.parent = ao; md = o.modifiers.new('Rig', 'ARMATURE'); md.object = ao; o.matrix_world = G.inverted(); f = os.path.join(OUT, s.name + ('_' + side if side else '') + '.fbx'); AB.export(o, ao, f)
        mats = {q: material(q, s.name, tint.get(q)) for q in s.slotnames}; model_meta(f, mats); bpy.data.objects.remove(o); bpy.data.objects.remove(ao); print('wrote', f, os.path.getsize(f) // 1024, 'KB'); return s

GUID = lambda t: hashlib.md5(('Dungeon.FirstPersonGear.' + t).encode()).hexdigest()
def texture_meta(f, kind):
    src = open(os.path.join(HERE, 'texture.meta.txt')).read(); n = os.path.basename(f)[:-4]; nm = kind == 'Normal'
    src = src.replace('%GUID%', GUID(n)).replace('%SRGB%', '1' if kind == 'Color' else '0').replace('%TYPE%', '1' if nm else '0').replace('%SIZE%', '2048'); open(f + '.meta', 'w', newline='\n').write(src)
def material(slot, piece, tint):
    n = slot if slot == piece else slot + '_' + piece.replace('Outfit_', ''); f = os.path.join(MAPS, n + '.mat'); src = open(os.path.join(HERE, 'material.txt')).read(); c = PT.rgb(tint) if tint else (1, 1, 1)
    src = src.replace('%NAME%', n).replace('%COLOR%', GUID(piece + '_Color')).replace('%NORMAL%', GUID(piece + '_Normal')).replace('%MASK%', GUID(piece + '_Mask')).replace('%RGB%', 'r: %.4f, g: %.4f, b: %.4f' % tuple(c))
    if slot.startswith('Ember'): src = src.replace('  - _METALLICSPECGLOSSMAP', '  - _EMISSION\n  - _METALLICSPECGLOSSMAP').replace('_EmissionColor: {r: 0, g: 0, b: 0, a: 1}', '_EmissionColor: {r: 1.7, g: 0.42, b: 0.06, a: 1}').replace('m_LightmapFlags: 4', 'm_LightmapFlags: 2')
    open(f, 'w', newline='\n').write(src)
    open(f + '.meta', 'w', newline='\n').write('fileFormatVersion: 2\nguid: %s\nNativeFormatImporter:\n  externalObjects: {}\n  mainObjectFileID: 2100000\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n' % GUID('mat.' + n)); return GUID('mat.' + n)
def model_meta(f, mats):
    src = open(os.path.join(HERE, 'model.meta.txt')).read(); src = src.replace('isReadable: 0', 'isReadable: 1') if os.path.basename(f)[:-4].endswith(('Arms', 'Hands')) else src; ext = ''.join('\n  - first:\n      type: UnityEngine:Material\n      assembly: UnityEngine.CoreModule\n      name: %s\n    second: {fileID: 2100000, guid: %s, type: 2}' % (k, g) for k, g in mats.items())
    open(f + '.meta', 'w', newline='\n').write(src.replace('%GUID%', GUID('model.' + os.path.basename(f)[:-4])).replace('%EXT%', ext))

# ------------------------------------------------------------------ pictures
def gpu():
    s = bpy.context.scene; s.render.engine = 'CYCLES'
    try:
        pr = bpy.context.preferences.addons['cycles'].preferences
        for t in ('OPTIX', 'CUDA', 'HIP', 'ONEAPI'):
            try: pr.compute_device_type = t
            except Exception: continue
            pr.get_devices()
            if any(d.type == t for d in pr.devices):
                for d in pr.devices: d.use = d.type == t
                s.cycles.device = 'GPU'; break
    except Exception as ex: print('cpu', ex)
def rot(axis, deg):
    a = nrm(axis); t = math.radians(deg); K = np.array([[0, -a[2], a[1]], [a[2], 0, -a[0]], [-a[1], a[0], 0]]); return np.eye(3) + math.sin(t) * K + (1 - math.cos(t)) * K @ K
def pose(base, V, W, rots, N=None):
    B = base.B; G = {}
    for n in base.names: h, _, _, par = B[n]; h = np.array(h, float); R = rots.get(n, np.eye(3)); L = np.eye(4); L[:3, :3] = R; L[:3, 3] = h - R @ h; G[n] = (G[par] if par else np.eye(4)) @ L
    out = np.zeros_like(V); no = np.zeros_like(V)
    for i, n in enumerate(base.names):
        w = W[:, i]; m = w > 0
        if m.any():
            out[m] += w[m, None] * (V[m] @ G[n][:3, :3].T + G[n][:3, 3])
            if N is not None: no[m] += w[m, None] * (N[m] @ G[n][:3, :3].T)
    return (out, nrm(no)) if N is not None else out
def hinge(base, n): h, t, u, _ = base.B[n]; d = nrm(np.array(t, float) - np.array(h, float)); return np.cross(u, d)
def curl(base, a, b, c, th=None):
    r = {}
    for f in FN:
        for p, q in zip(('Proximal', 'Intermediate', 'Distal'), (a, b, c)): r[f + p] = rot(hinge(base, f + p), q)
    if th: (x, y, z), ip = th; ax = nrm(np.array(THUMB_DIR[0])); u = base.B['ThumbProximal'][2]; h = np.cross(u, ax); r['ThumbProximal'] = rot(ax, z) @ rot(u, y) @ rot(h, x); r['ThumbIntermediate'] = rot(hinge(base, 'ThumbIntermediate'), ip[0]); r['ThumbDistal'] = rot(hinge(base, 'ThumbDistal'), ip[1])
    return r
def half(a, b):
    """half way from one turn to another, as the wrist's helper bone goes"""
    q = Matrix(a.tolist()).to_quaternion().slerp(Matrix(b.tolist()).to_quaternion(), .5); return np.array(q.to_matrix())
def bent(r, fx=0, roll=0, dev=0, elbow=0):
    r = dict(r)
    if fx or roll or dev: r['Hand'] = rot((0, 0, 1), roll * .5) @ rot((0, 1, 0), dev) @ rot((1, 0, 0), fx); r['ForearmTwist'] = rot((0, 0, 1), roll * .5)
    if fx or roll or dev: r['WristHelp'] = half(r['ForearmTwist'], r['Hand'])
    if elbow: ax = -np.cross(arm_dir(0), (0, 0, 1)); r['LowerArm'] = rot(ax, elbow); r['ElbowHelp'] = rot(ax, elbow / 2)
    return r
def tucked(p):
    """how far the game pulls the skin in under this piece: the rule of FirstPersonWorn.Cover, read from the file so that the pictures show what the game does"""
    B = p.base; little = np.array([n.startswith('Little') and 'Proximal' not in n for n in B.names])
    if not (p.W[:, little] > .5).any(): return np.zeros(len(B.V))          # no fingers in it: the skin stays
    helps = 'WristHelp' in open(os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../../Assets/Scripts/FirstPersonWorn.cs'), encoding='utf8').read()
    return 3.2 * B.W[:, [n == 'Hand' or n.startswith(('Thumb', 'Index', 'Middle', 'Ring', 'Little')) or (helps and n == 'WristHelp') for n in B.names]].sum(1)
def light(loc, tgt, size, power):
    l = bpy.data.lights.new('l', 'AREA'); l.size = size; l.energy = power; o = bpy.data.objects.new('l', l); o.location = loc; bpy.context.scene.collection.objects.link(o); o.rotation_euler = (Vector(tgt) - Vector(loc)).to_track_quat('-Z', 'Y').to_euler(); return o
def to_bl(V): return np.stack([V[:, 0], V[:, 2], V[:, 1]], 1) / 1000.
class Studio:
    def __init__(s, piece, w=800, h=640, samples=40):
        s.p = piece; sc = bpy.context.scene; gpu(); sc.cycles.samples = samples; sc.cycles.use_denoising = True; sc.render.resolution_x, sc.render.resolution_y = w, h; sc.view_settings.view_transform = 'Standard'; sc.render.film_transparent = False
        wd = sc.world or bpy.data.worlds.new('w'); sc.world = wd; wd.use_nodes = True; nt = wd.node_tree; nt.nodes.clear(); o = nt.nodes.new('ShaderNodeOutputWorld'); bg = nt.nodes.new('ShaderNodeBackground'); g = nt.nodes.new('ShaderNodeTexGradient'); tc = nt.nodes.new('ShaderNodeTexCoord'); mp = nt.nodes.new('ShaderNodeMapping'); rp = nt.nodes.new('ShaderNodeValToRGB')
        mp.inputs['Rotation'].default_value = (0, math.pi / 2, 0); nt.links.new(tc.outputs['Generated'], mp.inputs[0]); nt.links.new(mp.outputs[0], g.inputs[0]); nt.links.new(g.outputs[0], rp.inputs[0]); nt.links.new(rp.outputs[0], bg.inputs[0]); nt.links.new(bg.outputs[0], o.inputs[0]); rp.color_ramp.elements[0].color = (.05, .05, .055, 1); rp.color_ramp.elements[1].color = (.62, .66, .72, 1); bg.inputs[1].default_value = .62
        s.shots = []
    def mat(s, name, grey, slot=None, tint=None):
        m = bpy.data.materials.new(name); m.use_nodes = True; b = m.node_tree.nodes['Principled BSDF']; nt = m.node_tree
        if grey or not hasattr(s.p, 'maps'): b.inputs['Base Color'].default_value = (.42, .42, .42, 1); b.inputs['Roughness'].default_value = .5; return m
        im = {k: image(k, a, None, k != 'Color') for k, a in s.p.maps.items()} if not hasattr(s, 'im') else s.im; s.im = im; t = {}
        for k in im: t[k] = nt.nodes.new('ShaderNodeTexImage'); t[k].image = im[k]
        c = t['Color'].outputs[0]
        if tint: x = nt.nodes.new('ShaderNodeMix'); x.data_type = 'RGBA'; x.blend_type = 'MULTIPLY'; x.inputs[0].default_value = 1; nt.links.new(c, x.inputs[6]); x.inputs[7].default_value = (*(PT.rgb(tint) ** 2.2), 1); c = x.outputs[2]
        nt.links.new(c, b.inputs['Base Color']); sp = nt.nodes.new('ShaderNodeSeparateColor'); nt.links.new(t['Mask'].outputs[0], sp.inputs[0]); nt.links.new(sp.outputs[0], b.inputs['Metallic']); iv = nt.nodes.new('ShaderNodeMath'); iv.operation = 'SUBTRACT'; iv.inputs[0].default_value = 1; nt.links.new(t['Mask'].outputs[1], iv.inputs[1]); nt.links.new(iv.outputs[0], b.inputs['Roughness'])
        nm = nt.nodes.new('ShaderNodeNormalMap'); nt.links.new(t['Normal'].outputs[0], nm.inputs['Color']); nt.links.new(nm.outputs[0], b.inputs['Normal']); return m
    def set(s, rots, grey=True, tint=None, skin=True, cyl=None, wire=False):
        for o in list(bpy.context.scene.objects): bpy.data.objects.remove(o)
        p = s.p; B = p.base; V, N = pose(B, p.V, p.W, rots, p.N); F = [f[::-1] for f in p.F]; me = bpy.data.meshes.new('g'); me.from_pydata(to_bl(V).tolist(), [], F)
        if hasattr(p, 'U'): me.uv_layers.new(name='UVMap'); me.uv_layers[0].data.foreach_set('uv', np.concatenate([u[::-1] for u in p.U]).astype(np.float32).ravel())
        me.polygons.foreach_set('use_smooth', [True] * len(F)); o = bpy.data.objects.new('g', me); bpy.context.scene.collection.objects.link(o); slots = sorted({p.slots.get(q.mat, p.name) for q in p.parts}); me.polygons.foreach_set('material_index', [slots.index(p.slots.get(p.parts[k].mat, p.name)) for k in p.own])
        for q in slots: me.materials.append(s.mat(q, grey, q, (tint or {}).get(q)))
        me.update(); me.normals_split_custom_set_from_vertices([tuple(x) for x in N[:, [0, 2, 1]]])
        if wire: q = o.copy(); q.data = me.copy(); bpy.context.scene.collection.objects.link(q); q.data.materials.clear(); k = bpy.data.materials.new('k'); k.use_nodes = True; k.node_tree.nodes['Principled BSDF'].inputs[0].default_value = (.01, .01, .01, 1); q.data.materials.append(k); md = q.modifiers.new('w', 'WIREFRAME'); md.thickness = .0004; md.use_even_offset = False
        if skin:
            Q = pose(B, B.V - B.N * tucked(p)[:, None], B.W, rots); sm = bpy.data.meshes.new('s'); sm.from_pydata(to_bl(Q).tolist(), [], (B.F[:, ::-1] if not B.flip else B.F).tolist()); sm.polygons.foreach_set('use_smooth', [True] * len(B.F)); m = bpy.data.materials.new('skin'); m.use_nodes = True; m.node_tree.nodes['Principled BSDF'].inputs[0].default_value = (.75, .22, .16, 1) if grey else (.62, .38, .27, 1); m.node_tree.nodes['Principled BSDF'].inputs['Roughness'].default_value = .5; sm.materials.append(m); so = bpy.data.objects.new('s', sm); bpy.context.scene.collection.objects.link(so)
        if cyl:
            c, ax, r, L = cyl; n = nrm(ax); a = nrm(np.cross(n, (0, 0, 1))); b = np.cross(n, a); q = np.arange(40) * 2 * np.pi / 40; ring = (a * np.cos(q)[:, None] + b * np.sin(q)[:, None]) * r; P = np.vstack([np.array(c) - n * L * .4 + ring, np.array(c) + n * L * .6 + ring]); cm = bpy.data.meshes.new('c'); cm.from_pydata(to_bl(P).tolist(), [], [(i, (i + 1) % 40, 40 + (i + 1) % 40, 40 + i) for i in range(40)]); m = bpy.data.materials.new('c'); m.use_nodes = True; m.node_tree.nodes['Principled BSDF'].inputs[0].default_value = (.10, .13, .22, 1); cm.materials.append(m); co = bpy.data.objects.new('c', cm); bpy.context.scene.collection.objects.link(co)
    def shoot(s, tgt, frm, upv, size, persp=None):
        sc = bpy.context.scene; cv = lambda a: Vector((a[0], a[2], a[1])); t = cv(tgt) / 1000; d = cv(frm).normalized(); u = cv(upv); cam = bpy.data.cameras.new('c'); o = bpy.data.objects.new('c', cam); sc.collection.objects.link(o); r = u.cross(d).normalized(); u = d.cross(r).normalized(); m = Matrix((r, u, d)).transposed().to_4x4(); m.translation = t + d * (persp or .8); o.matrix_world = m
        if persp: cam.lens_unit = 'FOV'; cam.angle = 2 * math.atan(size / 2000 / persp)
        else: cam.type = 'ORTHO'; cam.ortho_scale = size / 1000
        cam.clip_start = .01; sc.camera = o; k = size / 200
        L = [light(t + (d * .5 + u * .55 - r * .6) * .5 * k, t, .16 * k, 3.2 * k * k), light(t + (d * .3 - u * .3 + r * .9) * .5 * k, t, .3 * k, .8 * k * k), light(t + (-d * .7 + u * .5 + r * .5) * .5 * k, t, .2 * k, 2.6 * k * k)]
        f = os.path.join(REV, '_%d_%d.png' % (os.getpid(), len(s.shots))); sc.render.filepath = f; bpy.ops.render.render(write_still=True); s.shots.append(f)
        for q in L + [o]: bpy.data.objects.remove(q)
    def sheet(s, cols, name):
        ims = []
        for p in s.shots:
            im = bpy.data.images.load(p); w, h = im.size; a = np.empty(w * h * 4, np.float32); im.pixels.foreach_get(a); ims.append(a.reshape(h, w, 4)[::-1]); bpy.data.images.remove(im); os.remove(p)
        while len(ims) % cols: ims.append(np.zeros_like(ims[0]))
        a = np.concatenate([np.concatenate(ims[i:i + cols], 1) for i in range(0, len(ims), cols)], 0)[::-1]; im = bpy.data.images.new('s', a.shape[1], a.shape[0]); im.pixels.foreach_set(np.ascontiguousarray(a, np.float32).ravel()); im.filepath_raw = os.path.join(REV, name); im.file_format = 'JPEG' if name.endswith('jpg') else 'PNG'; im.save(); s.shots = []; print('picture', name)
GRIP = lambda b: curl(b, 48, 66, 32, ((8, -14, 34), (14, 22)))
FIST = lambda b: curl(b, 78, 92, 58, ((18, -30, 42), (25, 45)))
def review(piece, tint=None, grey=True, full=True):
    """<Name>_grey.jpg and <Name>.jpg: rest from above and below, a grip, a fist, a bent wrist, from the player's eye."""
    b = piece.base; S = Studio(piece)
    def run(g):
        S.set({}, g, tint)
        S.shoot((0, 0, -30), (-.25, 1, .1), (0, 0, 1), 420); S.shoot((0, 0, -30), (-.9, .5, .2), (0, 1, 0), 420); S.shoot((0, 0, -30), (.1, -1, 0), (0, 0, 1), 420)
        S.set(GRIP(b), g, tint, cyl=((0, -28.5, 82), (1, .05, -.08), 15, 200)); S.shoot((-8, -8, 45), (-.35, .85, .5), (0, 0, 1), 200); S.shoot((-8, -10, 45), (-.9, .4, -.35), (0, 1, 0), 200); S.shoot((-8, -15, 45), (.55, .5, .8), (0, 1, 0), 200)
        S.set(bent(FIST(b), 45), g, tint); S.shoot((0, -10, 0), (-.8, .6, .1), (0, 1, 0), 260); S.set(bent(GRIP(b), -45, 60), g, tint); S.shoot((0, 5, 0), (-.5, .8, -.4), (0, 1, 0), 260)
        S.set(bent(GRIP(b), 10, 30, 15, 55), g, tint, cyl=((0, -28.5, 82), (-1, .05, -.08), 15, 300)); S.shoot((0, 20, -110), (-.75, .75, -.55), (0, 1, 0), 460)
        S.sheet(3, piece.name + ('_grey.jpg' if g else '.jpg'))
    if grey: run(True)
    if full: run(False)
