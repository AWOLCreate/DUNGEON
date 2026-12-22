"""Cuts and flattens one arm. Islands: back and palm of the hand, each digit's back and pad side, forearm, upper arm."""
import bpy, bmesh
import numpy as np
import armlib

def island(l):
    k = l[0]
    if k == 'arm': return 'forearm' if l[1] > -254 else 'upper'
    if k == 'palm': return 'back' if (l[2] <= 23 or l[2] >= 50) else 'palm'
    if k == 'end': return 'end'
    if k == 'web': return 'back' if l[3] < 2 else 'palm'
    if k == 'thumb':
        d = l[2] <= 7 or l[2] >= 18
        return ('back' if d else 'palm') if l[1] < 5 else ('thumb_b' if d else 'thumb_p')
    if k == 'finger': return 'f%d_%s' % (l[1], 'b' if (l[3] <= 5 or l[3] >= 14) else 'p')
    if k == 'cap': return ('thumb' if l[1] == 'thumb' else 'f%d' % l[2]) + ('_b' if l[3] < 2 else '_p')

SCALE = {'forearm': .66, 'upper': .40, 'end': .12}          # texels go to the hands first, then the forearm

def cut(ob, V, F, tags, arm):
    lab = armlib.build_mesh.labels; isl = [island(l) for l in lab]
    bpy.context.view_layer.objects.active = ob; ob.select_set(True)
    me = ob.data
    ef = {}
    for fi, f in enumerate(F):
        for a in range(4):
            e = tuple(sorted((int(f[a]), int(f[(a + 1) % 4])))); ef.setdefault(e, []).append(fi)
    for e in me.edges:
        fs = ef[tuple(sorted(e.vertices))]
        s = len(fs) < 2 or isl[fs[0]] != isl[fs[1]]
        if len(fs) == 2 and lab[fs[0]][0] == 'arm' and lab[fs[1]][0] == 'arm' and {lab[fs[0]][2], lab[fs[1]][2]} == {36, 37}: s = True
        e.use_seam = s
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.unwrap(method='ANGLE_BASED', margin=0.0, correct_aspect=False)
    bpy.ops.uv.select_all(action='SELECT'); bpy.ops.uv.average_islands_scale()
    bpy.ops.object.mode_set(mode='OBJECT')
    uv = np.zeros(len(me.loops) * 2); me.uv_layers[0].data.foreach_get('uv', uv); uv = uv.reshape(-1, 4, 2)
    for n in set(isl):
        m = np.array([i == n for i in isl]); uv[m] *= SCALE.get(n, 1.0)
    # turn every island so the limb's length runs along v
    for n in set(isl):
        m = np.array([i == n for i in isl]); q = uv[m].reshape(-1, 2); z = V[F[m]].reshape(-1, 3)[:, 2]
        g = np.linalg.lstsq(np.c_[q, np.ones(len(q))], z, rcond=None)[0][:2]; a = np.arctan2(g[0], g[1])
        c, s = np.cos(a), np.sin(a); uv[m] = uv[m] @ np.array([[c, s], [-s, c]])
    me.uv_layers[0].data.foreach_set('uv', uv.ravel())
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.select_all(action='SELECT')
    bpy.ops.uv.pack_islands(rotate=True, rotate_method='CARDINAL', scale=True, margin_method='FRACTION', margin=.006, shape_method='CONCAVE')
    bpy.ops.object.mode_set(mode='OBJECT')
    uv = np.zeros(len(me.loops) * 2); me.uv_layers[0].data.foreach_get('uv', uv); uv = uv.reshape(-1, 4, 2)
    tri = lambda a, b, c: .5 * ((b - a)[:, 0] * (c - a)[:, 1] - (b - a)[:, 1] * (c - a)[:, 0])
    ar = tri(uv[:, 0], uv[:, 1], uv[:, 2]) + tri(uv[:, 0], uv[:, 2], uv[:, 3])
    hand = np.array([i not in SCALE for i in isl])
    P = V[F]; a3 = .5 * np.linalg.norm(np.cross(P[:, 1] - P[:, 0], P[:, 2] - P[:, 0]), axis=1) + .5 * np.linalg.norm(np.cross(P[:, 2] - P[:, 0], P[:, 3] - P[:, 0]), axis=1)
    r = np.sqrt(np.abs(ar) / a3) * 2048
    print('UV used %.2f hand %.2f  px/mm hand %.1f (%.1f-%.1f) arm %.1f  flipped %d of %d' % (np.abs(ar).sum(), np.abs(ar[hand]).sum(), np.median(r[hand]),
          np.percentile(r[hand], 2), np.percentile(r[hand], 98), np.median(r[~hand]), min((ar > 0).sum(), (ar < 0).sum()), len(ar)))
    draw(uv, isl); return uv

def draw(uv, isl):
    import os
    S = 1024; im = np.ones((S, S, 4), np.float32) * np.array([.1, .1, .12, 1], np.float32); rng = np.random.RandomState(3); col = {n: rng.rand(3) * .6 + .4 for n in sorted(set(isl))}
    cnt = np.zeros((S, S), int)
    for q, n in zip(uv, isl):
        lo = np.floor(q.min(0) * S).astype(int); hi = np.ceil(q.max(0) * S).astype(int) + 1
        lo = np.clip(lo, 0, S - 1); hi = np.clip(hi, 1, S)
        y, x = np.mgrid[lo[1]:hi[1], lo[0]:hi[0]]; p = np.stack([(x + .5) / S, (y + .5) / S], -1); ins = []
        for i in range(4):
            a, b = q[i], q[(i + 1) % 4]; ins.append((b[0] - a[0]) * (p[..., 1] - a[1]) - (b[1] - a[1]) * (p[..., 0] - a[0]))
        ins = np.array(ins); m = (ins > 0).all(0) | (ins < 0).all(0)
        im[lo[1]:hi[1], lo[0]:hi[0]][m, :3] = col[n]; cnt[lo[1]:hi[1], lo[0]:hi[0]] += m
    im[cnt > 1] = [1, 0, 0, 1]; print('UV overlap px', int((cnt > 1).sum()))
    b = bpy.data.images.new('uv', S, S); b.pixels.foreach_set(im.ravel()); b.filepath_raw = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'Review', 'uv.png'); b.file_format = 'PNG'; b.save()
