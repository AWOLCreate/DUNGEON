"""How near BodyArm comes to the body's own hand, and a grey picture of both.   blender -b -P body_look.py -- <body_Right.npz> <out dir> [nopic]
The npz is made by Art/PhaseX/Hands/hand_points.py."""
import bpy, sys, os, time
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from body import *
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree
src, out = sys.argv[sys.argv.index('--') + 1:][:2]; t0 = time.time()
q = np.load(src); P = q['P'].copy(); P[:, 1] *= -1; names = list(q['names']); W = q['W']; F = [list(dict.fromkeys(f.tolist())) for f in q['F']]
use = [i for i, n in enumerate(names) if n.startswith('Right') and any(x in n for x in ('LowerArm', 'ArmTwist', 'Elbow', 'Hand', 'Thumb', 'Index', 'Middle', 'Ring', 'Little'))]
own = W[:, use].sum(1) > .5; B = lean(P) * K; B[:, 2] = np.where(P[:, 2] < 0, P[:, 2] * S_ARM, B[:, 2]); fs = [f for f in F if own[f].all() and P[f][:, 2].min() > -150]
old, new, Fq, tags, Vo, Vn, V0 = pair(); print('LOOK built %.0f s, %d points' % (time.time() - t0, len(Vn)))
T = BVHTree.FromPolygons([Vector(v) for v in Vn], [f.tolist() for f in Fq]); Tb = BVHTree.FromPolygons([Vector(v) for v in B], fs)
dom = np.array([names[i] for i in W.argmax(1)]); far = {}; ins = sorted({i for f in fs for i in f})
for i in ins: h = T.find_nearest(Vector(B[i])); far.setdefault(dom[i], []).append((h[3] * (1 if (Vector(B[i]) - h[0]).dot(h[1]) > 0 else -1), i))
for n, v in sorted(far.items()): d = np.array([a for a, _ in v]); print('LOOK', n, 'mean |%.1f| mm, bias %+.1f, worst %.1f at' % (np.abs(d).mean(), d.mean(), d[np.abs(d).argmax()]), np.round(B[v[int(np.abs(d).argmax())][1]], 0).tolist())
al = np.array([abs(a) for v in far.values() for a, _ in v]); print('LOOK all: mean %.2f, 95%% within %.1f, worst %.1f mm' % (al.mean(), np.percentile(al, 95), al.max()))
e = np.array([[Vn[f[1]] - Vn[f[0]], Vn[f[3]] - Vn[f[0]]] for f in Fq]); nn = np.cross(e[:, 0], e[:, 1]); g = new.grad(Vn[Fq].mean(1), 1)[1]; s = (nn * g).sum(1); s *= np.sign(np.median(s)); print('LOOK turned faces', int((s < 0).sum()), [tags[Fq[i][0]] for i in np.where(s < 0)[0][:8]])
if 'nopic' not in sys.argv:
    import review
    sc = review.setup(480, 600, 24); mat = bpy.data.materials.new('g'); mat.use_nodes = True; b = mat.node_tree.nodes['Principled BSDF']; b.inputs['Base Color'].default_value = (.42, .42, .42, 1); b.inputs['Roughness'].default_value = .55
    for tag, vv, ff in (('third', B, fs), ('first', Vn, Fq.tolist())):
        ok = [f for f in ff if min(vv[i][2] for i in f) > -200]; me = bpy.data.meshes.new(tag); me.from_pydata([(v[0] / 1000, v[2] / 1000, v[1] / 1000) for v in vv], [], ok); me.update(); me.materials.append(mat); o = bpy.data.objects.new(tag, me); sc.collection.objects.link(o); me.shade_smooth()
        import bmesh; bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS'); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(me); bm.free(); me.shade_smooth(); t = Vector((.005, .06, 0))
        for vn, d in (('back', (0, 0, -1)), ('palm', (0, 0, 1)), ('thumb', (-1, 0, .12)), ('threequarter', (-.7, -.35, -.8))):
            d = Vector(d).normalized(); u = Vector((0, 1, 0)); r = u.cross(d).normalized(); u = d.cross(r); cam = bpy.data.cameras.new('c'); c = bpy.data.objects.new('c', cam); sc.collection.objects.link(c); m = Matrix((r, u, d)).transposed().to_4x4(); m.translation = t + d * .8; c.matrix_world = m; cam.type = 'ORTHO'; cam.ortho_scale = .26; sc.camera = c
            k = 1.3; Ls = [review.light(t + (d * .5 + u * .55 - r * .6) * .5 * k, t, .16 * k, 3.2 * k * k), review.light(t + (d * .3 - u * .3 + r * .9) * .5 * k, t, .3 * k, .8 * k * k), review.light(t + (-d * .7 + u * .5 + r * .5) * .5 * k, t, .2 * k, 2.2 * k * k)]
            sc.render.filepath = f'{out}/hand_{tag}_{vn}.png'; bpy.ops.render.render(write_still=True)
            for x in Ls + [c]: bpy.data.objects.remove(x)
        bpy.data.objects.remove(o)
print('LOOK done %.0f s' % (time.time() - t0))
