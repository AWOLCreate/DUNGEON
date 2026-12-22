# Cloth let fall over somebody: a garment laid out near where it should be, and left to find its folds (sculpt/cloth.c). What comes back is still.
from robed import *
from scipy.spatial import cKDTree
import ctypes, subprocess
_s = os.path.join(HERE, 'sculpt', 'cloth.c') if 'HERE' in globals() else os.path.join(os.path.dirname(os.path.abspath(__file__)), 'sculpt', 'cloth.c'); _so = '/tmp/cloth.so'
if not os.path.exists(_so) or os.path.getmtime(_so) < os.path.getmtime(_s): subprocess.run(['gcc', '-O3', '-march=native', '-ffast-math', '-shared', '-fPIC', _s, '-o', _so, '-lm'], check=True)
_c = ctypes.CDLL(_so); _F, _I = ctypes.POINTER(ctypes.c_float), ctypes.POINTER(ctypes.c_int); _f = lambda a: a.ctypes.data_as(_F) if a is not None else None; _i = lambda a: a.ctypes.data_as(_I) if a is not None else None


class Solid:
    # What the cloth lies on: how far every place in a box is from the nearest skin, less than nothing inside. Takes any number of (points, normals), and with them how deep
    # a thing that is only a sheet is taken to be: behind that there is nothing.
    def __init__(s, skins, h=.012, pad=.09):
        v = np.concatenate([a[0] for a in skins]); s.h = h; s.o = v.min(0) - pad; s.n = np.ceil((v.max(0) + pad - s.o) / h).astype(int) + 1; g = np.stack(np.meshgrid(*[s.o[k] + np.arange(s.n[k]) * h for k in range(3)], indexing='ij'), 3).reshape(-1, 3); d = np.full(len(g), 9., np.float32)
        for a, n, *deep in skins: q, i = cKDTree(a).query(g, 3, workers=2); w = 1 / (q + 1e-5); w /= w.sum(1, keepdims=True); m = (((g[:, None] - a[i]) * n[i]).sum(2) * w).sum(1); d = np.minimum(d, np.where((m < 0) & (q[:, 0] < (deep[0] if deep else 9.)), -q[:, 0], q[:, 0]))
        s.d = d.astype(np.float32)


def links(v, f, give=(0., 2e-7, 4e-6), pattern=None):
    # Every pair that keeps its distance: along the weave, across it, and over one another so that it does not fold like paper. give: how much each kind does.
    P = v if pattern is None else pattern; e = np.concatenate([f[:, [i, (i + 1) % 4]] for i in range(4)]); e = np.unique(np.sort(e, 1), axis=0); x = np.concatenate([f[:, [0, 2]], f[:, [1, 3]]]); nb = {}
    for q in f:
        for i in range(4): a, b = int(q[i]), int(q[(i + 1) % 4]); nb.setdefault(a, {}).setdefault(b, []); nb.setdefault(b, {}).setdefault(a, [])
    # Straight on through a point: its two neighbours that lie most opposite.
    far = []
    for c, m in nb.items():
        m = list(m); d = P[m] - P[c]; d /= np.maximum(np.linalg.norm(d, axis=1, keepdims=True), 1e-9); w = d @ d.T
        for i in range(len(m)):
            j = int(w[i].argmin())
            if w[i, j] < -.55 and m[i] < m[j]: far.append((m[i], m[j]))
    far = np.unique(np.array(far), axis=0) if far else np.zeros((0, 2), int); E = np.concatenate([e, x, far]).astype(np.int32); k = np.concatenate([np.full(len(e), give[0]), np.full(len(x), give[1]), np.full(len(far), give[2])]).astype(np.float32); return E, np.linalg.norm(P[E[:, 0]] - P[E[:, 1]], axis=1).astype(np.float32), k
def fall(v, f, held, solid=None, to=None, pattern=None, seconds=3., dt=1 / 600., give=(0., 2e-7, 4e-6), thick=.010, skin=.006, mu=.6, air=1.2, gravity=9.8, floor=-9., apart=True, wind=None, settle=14., seed=1, wob=.002, weight=None):
    # held: which points stay where they are (or go to 'to'). Everything else falls, folds and lies still.
    r = np.random.default_rng(seed); x = (np.asarray(v) + r.normal(0, wob, v.shape) * ~np.asarray(held)[:, None]).astype(np.float32).copy(order='C'); w = np.where(held, 0, 1.).astype(np.float32) if weight is None else np.where(held, 0, weight).astype(np.float32); E, L, k = links(np.asarray(v), f, give, pattern); t = np.ascontiguousarray(v if to is None else to, np.float32); sn = solid.n.astype(np.int32) if solid else None; so = solid.o.astype(np.float32) if solid else None; wi = np.asarray(wind, np.float32) if wind is not None else None; F = ctypes.c_float
    _c.drape(_f(x), _f(w), _f(t), ctypes.c_long(len(x)), _i(np.ascontiguousarray(E)), _f(L), _f(k), ctypes.c_long(len(E)), _f(solid.d) if solid else None, _i(sn), _f(so), F(solid.h if solid else 1), int(seconds / dt), F(dt), F(gravity), F(air), F(mu), F(thick), F(skin), F(floor), int(apart), _f(wi), F(settle)); return x.astype(float)
