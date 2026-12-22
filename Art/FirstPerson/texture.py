"""Bakes and paints the skin textures. blender -b -P texture.py -- [size]      Needs Arms.blend (run build.py first)."""
import bpy, sys, os, subprocess, tempfile
import numpy as np
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
from armlib import nrm, smoothstep, gauss
OUT = os.path.normpath(os.path.join(HERE, '..', '..', 'Assets', 'Resources', 'FirstPerson'))
a_ = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
S = int(a_[0]) if a_ and a_[0].isdigit() else 2048
CACHE = os.path.join(tempfile.gettempdir(), 'dungeon_fp_bake_%d.npz' % S)

def gather():
    bpy.ops.wm.open_mainfile(filepath=os.path.join(HERE, 'Arms.blend'))
    me = bpy.data.objects['Arms'].data; me.calc_tangents(uvmap=me.uv_layers[0].name)
    nl = len(me.loops); vi = np.zeros(nl, int); me.loops.foreach_get('vertex_index', vi)
    co = np.zeros(len(me.vertices) * 3); me.vertices.foreach_get('co', co); co = co.reshape(-1, 3)
    N = np.zeros(nl * 3); me.loops.foreach_get('normal', N); T = np.zeros(nl * 3); me.loops.foreach_get('tangent', T); B = np.zeros(nl); me.loops.foreach_get('bitangent_sign', B)
    uv = np.zeros(nl * 2); me.uv_layers[0].data.foreach_get('uv', uv)
    P = co[vi].reshape(-1, 3, 3); N = N.reshape(-1, 3, 3); T = T.reshape(-1, 3, 3); B = B.reshape(-1, 3); uv = uv.reshape(-1, 3, 2) * S
    right = P[:, :, 0].mean(1) < 0          # x is mirrored in the file: the right arm sits at -x
    ys, xs, dat = [], [], []
    for p, n, t, b, q in zip(P[right], N[right], T[right], B[right], uv[right]):
        lo = np.maximum(np.floor(q.min(0) - 1).astype(int), 0); hi = np.minimum(np.ceil(q.max(0) + 1).astype(int), S)
        y, x = np.mgrid[lo[1]:hi[1], lo[0]:hi[0]]; X = np.stack([x.ravel() + .5, y.ravel() + .5], 1)
        M = np.array([[q[0, 0] - q[2, 0], q[1, 0] - q[2, 0]], [q[0, 1] - q[2, 1], q[1, 1] - q[2, 1]]])
        det = np.linalg.det(M)
        if abs(det) < 1e-9: continue
        w = (X - q[2]) @ np.linalg.inv(M).T; w = np.c_[w, 1 - w.sum(1)]; m = (w > -1e-3).all(1)
        if not m.any(): continue
        w = np.clip(w[m], 0, 1); w /= w.sum(1, keepdims=True)
        ys.append(y.ravel()[m]); xs.append(x.ravel()[m]); dat.append(np.c_[w @ p, w @ n, w @ t, w @ b])
    ys = np.concatenate(ys); xs = np.concatenate(xs); dat = np.concatenate(dat)
    k = np.unique(ys * S + xs, return_index=True)[1]; return ys[k], xs[k], dat[k]

def run():
    ys, xs, D = gather(); print('texels', len(ys))
    # file axes (metres) -> the author's millimetres
    P = np.stack([(-D[:, 0] - .18) * 1000, D[:, 1] * 1000, (D[:, 2] - .54) * 1000], 1); N = nrm(D[:, 3:6]) * (-1, 1, 1)
    old = None; redo = np.ones(len(P), bool)
    if 'limb' in a_ and os.path.exists(CACHE):          # only the limb changed: keep the hand from the last bake
        q = np.load(CACHE); k0 = q['ys'].astype(np.int64) * S + q['xs']; k1 = ys.astype(np.int64) * S + xs; j = np.minimum(np.searchsorted(k0, k1), len(k0) - 1)
        redo = ~((k0[j] == k1) & (P[:, 2] > 44) & (np.abs(q['D'][j] - D).max(1) < .02) & (np.abs(q['P'][j] - P).max(1) < .02)); old = q['r'][j]; print('texels to bake', redo.sum())
    full = P; P, N = P[redo], N[redo]
    order = np.argsort(P[:, 2]); I = np.c_[P, N][order]; n = 9; ps = []
    py = os.path.join(sys.prefix, 'bin', 'python.exe'); 
    for i, idx in enumerate(np.array_split(np.arange(len(I)), n * 3)): np.save(os.path.join(tempfile.gettempdir(), 'fpb_in%d.npy' % i), I[idx])
    todo = list(range(n * 3))[::-1]; act = []
    while todo or act:
        act = [p for p in act if p.poll() is None]
        while todo and len(act) < n:
            i = todo.pop(); act.append(subprocess.Popen([py, os.path.join(HERE, 'bakework.py')] + [os.path.join(tempfile.gettempdir(), 'fpb_%s%d.npy' % (k, i)) for k in ('in', 'out')], env=dict(os.environ, OMP_NUM_THREADS='1', OPENBLAS_NUM_THREADS='1'), creationflags=0x4000))
        try: act[0].wait(1)
        except Exception: pass
    R = np.vstack([np.load(os.path.join(tempfile.gettempdir(), 'fpb_out%d.npy' % i)) for i in range(n * 3)]); r = np.empty_like(R); r[order] = R; P = full
    if old is not None: old[redo] = r; r = old
    np.savez(CACHE, ys=ys, xs=xs, D=D, P=P, r=r); return ys, xs, D, P, r

def grow(img, mask, k=10):
    """bleed the islands outwards so mip maps do not pick up the background"""
    for _ in range(k):
        s = np.zeros_like(img); c = np.zeros(mask.shape)
        for dy, dx in ((0, 1), (0, -1), (1, 0), (-1, 0), (1, 1), (-1, -1), (1, -1), (-1, 1)):
            m = np.roll(mask, (dy, dx), (0, 1)); s += np.roll(img, (dy, dx), (0, 1)) * m[..., None]; c += m
        new = ~mask & (c > 0); img[new] = s[new] / c[new][:, None]; mask = mask | new
    img[~mask] = img[mask].mean(0); return img

def save(name, ys, xs, V):
    a = np.zeros((S, S, V.shape[1])); m = np.zeros((S, S), bool); a[ys, xs] = V; m[ys, xs] = True; a = grow(a, m)
    if a.shape[2] == 3: a = np.concatenate([a, np.ones((S, S, 1))], 2)
    im = bpy.data.images.new(name, S, S, alpha=True); im.alpha_mode = 'CHANNEL_PACKED'; im.colorspace_settings.name = 'Non-Color'
    im.pixels.foreach_set(np.clip(a, 0, 1).astype(np.float32).ravel()); im.filepath_raw = os.path.join(OUT, name + '.png'); im.file_format = 'PNG'; im.save()

def paint(ys, xs, D, P, r):
    f = lambda i: r[:, i:i + 1].astype(float)
    Nd = r[:, :3].astype(float) * (-1, 1, 1)                      # back to the file's axes
    Nv, T, b = D[:, 3:6], D[:, 6:9], D[:, 9:10]; B = np.cross(Nv, T) * np.sign(b)
    M = np.stack([T, B, Nv], 2); t = nrm(np.linalg.solve(M, Nd[..., None])[..., 0]); t[:, 2] = np.maximum(t[:, 2], .15); t = nrm(t)
    save('Skin_Normal', ys, xs, t * .5 + .5)
    ao, cav, pal, kn, tip, nail, edge, fold, lun, vein, sc, elb, mic = [f(i) for i in range(3, 16)]
    big, mid, fine, jp, spot = [f(i) for i in range(16, 21)]
    crease = np.clip((1 - cav) * 1.5, 0, 1) * (1 - nail)
    C = np.ones((len(ys), 3)) * (.905, .885, .868)
    C += np.array([.012, .016, .018]) * big + np.array([.008, .014, .016]) * mid + .007 * fine
    C = C + pal * np.array([.030, .012, .006])
    red = np.clip(.95 * kn + .55 * tip * (1 - .3 * pal) + .75 * elb + .30 * pal * (.6 + .6 * mid) + .35 * jp + .12 * np.clip(big + mid, 0, 1), 0, 1.15) * (.88 + .25 * mid)
    C = C * (1 - red * np.array([.005, .115, .130]))
    C = C * (1 - vein * (1 - .6 * kn) * (1 - .5 * smoothstep(10, -20, P[:, 2:3])) * np.array([.060, .026, .012]))
    C = C * (1 - .55 * np.clip(-mic / .08, 0, 1) * np.array([.05, .08, .09]))
    C = C * (1 - crease * np.array([.17, .27, .30]))
    C = C * (1 - spot * (1 - pal) * np.array([.10, .16, .19]))
    C = C * (1 - sc * .9) + sc * .9 * (np.array([.955, .885, .872]) + .01 * fine)
    nc = np.array([.93, .835, .815]) + .010 * fine; nc = nc * (1 - lun * .7) + lun * .7 * np.array([.945, .895, .88]); nc = nc * (1 - edge) + edge * np.array([.925, .905, .85])
    C = C * (1 - nail) + nc * nail
    dirt = np.clip(fold * (.34 + .30 * mid) + .45 * edge * np.clip(.35 + mid, 0, 1) + .22 * crease * np.clip(.4 + big + mid, 0, 1), 0, .85)
    C = C * (1 - dirt) + dirt * C * np.array([.50, .43, .38])
    save('Skin_Albedo', ys, xs, C)
    occ = np.clip(.42 + .60 * ao, 0, 1) * (1 - .30 * crease) * (1 - .15 * fold)
    sm = .335 + .035 * mid + .025 * fine + .05 * kn + .035 * tip + .02 * pal + .06 * sc + .6 * np.clip(mic, -.08, 0) - .09 * crease
    sm = sm * (1 - nail) + (.52 + .03 * fine) * nail; sm = sm - .15 * dirt
    save('Skin_Mask', ys, xs, np.hstack([np.zeros_like(occ), occ, np.zeros_like(occ), np.clip(sm, .2, .56)]))
    print('albedo mean', C.mean(0).round(3), 'min', C.min(0).round(2), 'smooth', sm.min().round(2), sm.max().round(2), 'normal z', np.percentile(t[:, 2], [1, 50]).round(2))

os.makedirs(OUT, exist_ok=True)
if 'paint' in a_ and os.path.exists(CACHE): z = np.load(CACHE); d = [z[k] for k in ('ys', 'xs', 'D', 'P', 'r')]
else: d = run()
paint(*d)
