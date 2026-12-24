# Sculpting without a modelling program: muscle, bone, plate and cloth as signed distance fields, meshed, thinned, laid out, weighted
# and painted. Metres; it faces -Y, its left is +X, up is +Z. The picture maker and the noises are the Drowned Cathedral's.
import os, sys, ctypes, subprocess, pickle, time
import numpy as np, cv2
from math import *
from scipy.spatial import cKDTree
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, '..', '..', 'Cathedral', 'Creatures', 'bishop'))
from bake import raster, tris, relief, bleed, tosrgb, Skin                  # noqa
from picture import studio                                                # noqa
import noise as _noise                                                     # noqa
from noise import smooth, rnd, srgb, ramp                                  # noqa
from kit import frames                                                     # noqa

def fbm(p, octaves=4, seed=0, gain=.5): return _noise.fbm(np.asarray(p, np.float32) + np.array((seed * 17.31, seed * -9.77, seed * 5.13), np.float32), 1., octaves, gain)
def cells(p, seed=0, loose=1.): return _noise.cells(np.asarray(p, np.float32) + seed * 13.7, 1., loose)       # to the nearest seed, and the one after
def mix(a, b, t): t = np.asarray(t, np.float32); return a + (b - a) * (t[:, None] if t.ndim == 1 and max(np.ndim(a), np.ndim(b)) >= 1 and (np.shape(a)[-1:] == (3,) or np.shape(b)[-1:] == (3,)) and np.shape(a) != t.shape and np.shape(b) != t.shape else t)

_so = '/tmp/bestiary_field.so'; _c = os.path.join(HERE, 'field.c')
if not os.path.exists(_so) or os.path.getmtime(_so) < os.path.getmtime(_c):
    subprocess.run(['gcc', '-O3', '-march=native', '-ffast-math', '-fopenmp', '-shared', '-fPIC', _c, '-o', _so, '-lm'], check=True)
import quad
WEB = dict(bones=None, rings=(), more=1.2)          # what the squares follow while a creature is being built (run.py sets it)
C = ctypes.CDLL(_so); C.thin.restype = ctypes.c_long
PRIM = np.dtype([('kind', 'i4'), ('group', 'i4'), ('a', 'f4', 3), ('b', 'f4', 3), ('wa', 'f4'), ('ta', 'f4'), ('wb', 'f4'), ('tb', 'f4'), ('u', 'f4', 3), ('v', 'f4', 3), ('n', 'f4', 3), ('r', 'f4', 4)])
GROUP = np.dtype([('op', 'i4'), ('first', 'i4'), ('count', 'i4'), ('k', 'f4'), ('deep', 'f4'), ('lo', 'f4', 3), ('hi', 'f4', 3)])
ptr = lambda a: a.ctypes.data_as(ctypes.c_void_p)
V = lambda *a: np.array(a, float)
def unit(d): d = np.asarray(d, float); return d / max(np.linalg.norm(d), 1e-12)
def lerp(a, b, t): return np.asarray(a) + (np.asarray(b) - np.asarray(a)) * t


def other(name):
    # The same bone on the other side.
    if name is None: return None
    import re
    if re.search(r'[LR]\d$', name): return name[:-2] + ('R' if name[-2] == 'L' else 'L') + name[-1]
    return name[:-1] + 'R' if name.endswith('L') else name[:-1] + 'L' if name.endswith('R') and len(name) > 1 and not name.endswith('Rider') else name.replace('L_', 'R_') if 'L_' in name else name


def curve(p, n=26):
    # An even walk along a smooth line through p (Catmull-Rom); any number of columns.
    p = np.asarray(p, float)
    if len(p) == 2: return p[0] + (p[1] - p[0]) * np.linspace(0, 1, n)[:, None]
    q = np.concatenate([[2 * p[0] - p[1]], p, [2 * p[-1] - p[-2]]]); out = []
    for i in range(1, len(q) - 2):
        t = np.linspace(0, 1, 13)[:, None]; a, b, c, d = q[i - 1:i + 3]
        out.append(.5 * ((2 * b) + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3)[:-1 if i < len(q) - 3 else None])
    o = np.concatenate(out); s = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(o[:, :3], axis=0), axis=1))])
    return np.stack([np.interp(np.linspace(0, s[-1], n), s, o[:, k]) for k in range(o.shape[1])], 1)


class Sculpt:
    # Shapes added and cut in order, each group joined softly to what is there. Every added shape says which bone it belongs to.
    def __init__(s, k=.02): s.k = k; s.P, s.G, s.B, s.M = [], [], [], []
    def copy(s): c = Sculpt(s.k); c.P, c.G, c.B, c.M = list(s.P), list(s.G), list(s.B), list(s.M); return c
    def scaled(s, z):
        # The same thing larger.
        c = Sculpt(s.k * z); c.B, c.M = list(s.B), list(s.M); c.P = [{**q, **{k: np.asarray(q[k], float) * z for k in ('a', 'b', 'r') if k in q}, **{k: q[k] * z for k in ('wa', 'ta', 'wb', 'tb') if k in q}} for q in s.P]; c.G = [(o, f, n, k * z, d * z, np.where(abs(lo) < 1e8, lo * z, lo), np.where(abs(hi) < 1e8, hi * z, hi)) for o, f, n, k, d, lo, hi in s.G]; return c
    def _put(s, prims, bone, k, op, deep, sym):
        for m in ((1, -1) if sym else (1,)):
            lo, hi = np.full(3, 1e9), np.full(3, -1e9); first = len(s.P)
            for q in prims:
                q = dict(q)
                if m < 0:
                    for key in ('a', 'b', 'u', 'v', 'n'):
                        if key in q: q[key] = np.asarray(q[key], float) * (-1, 1, 1)
                s.P.append(q); r = max(q.get('wa', 0), q.get('ta', 0), q.get('wb', 0), q.get('tb', 0)) if q['kind'] == 0 else q['r'][0] + q['r'][1] if q['kind'] == 3 else 1e6 if q['kind'] == 4 else float(np.linalg.norm(q['r'][:3])) if q['kind'] == 2 else max(q['r'][:3])
                for e in ('a', 'b') if q['kind'] == 0 else ('a',): lo = np.minimum(lo, np.asarray(q[e]) - r); hi = np.maximum(hi, np.asarray(q[e]) + r)
            s.G.append((op, first, len(prims), s.k if k is None else k, deep, lo, hi)); s.B.append((bone if m > 0 else other(bone)) if op == 0 else None)
        return s
    def limb(s, bone, pts, k=None, wide=(1, 0, 0), n=None, sym=False, op=0, deep=0):
        # A strand through points (x, y, z, half width[, half thickness]); wide: which way its width lies.
        q = np.array([tuple(p) + (p[3],) if len(p) == 4 else tuple(p) for p in pts], float); q = curve(q, n or max(2, 4 * (len(q) - 1) + 1)) if len(q) > 2 else q; out = []
        for a, b in zip(q, q[1:]):
            d = unit(b[:3] - a[:3]); u = np.asarray(wide, float); u = u - d * (u @ d); u = u if np.linalg.norm(u) > .05 else np.cross(d, (0, .1, 1)); u = unit(u); v = np.cross(d, u)
            out.append(dict(kind=0, a=a[:3], b=b[:3], wa=max(a[3], 2e-4), ta=max(a[4], 2e-4), wb=max(b[3], 2e-4), tb=max(b[4], 2e-4), u=u, v=v, n=d))
        return s._put(out, bone, k, op, deep, sym)
    def muscle(s, bone, a, b, w, t=None, at=.45, k=None, wide=(1, 0, 0), bow=(0, 0, 0), ends=.35, sym=True):
        # A belly between two tendons. at: how far along it is fullest; bow: how far the belly stands off the straight line.
        a, b, bow = np.asarray(a, float), np.asarray(b, float), np.asarray(bow, float); t = t or w; u = np.linspace(0, 1, 9); e = np.where(u < at, u / at, (1 - u) / (1 - at)); r = ends + (1 - ends) * np.sin(e * pi / 2) ** 1.3
        return s.limb(bone, [(*(a + (b - a) * x + bow * sin(pi * x)), w * q, t * q) for x, q in zip(u, r)], k, wide, 9, sym)
    def ball(s, bone, at, r, k=None, axes=None, sym=False, op=0, deep=0):
        r = (r,) * 3 if np.isscalar(r) else r; A = np.eye(3) if axes is None else np.asarray(axes, float); return s._put([dict(kind=1, a=np.asarray(at, float), b=np.zeros(3), u=A[0], v=A[1], n=A[2], r=(*r, 0))], bone, k, op, deep, sym)
    def box(s, bone, at, half, round=.01, k=None, axes=None, sym=False, op=0, deep=0):
        A = np.eye(3) if axes is None else np.asarray(axes, float); return s._put([dict(kind=2, a=np.asarray(at, float), b=np.zeros(3), u=A[0], v=A[1], n=A[2], r=(*half, round))], bone, k, op, deep, sym)
    def ring(s, bone, at, R, r, axis=(0, 0, 1), k=None, sym=False, op=0, deep=0):
        n = unit(axis); u = unit(np.cross(n, (0, 1, .1))); return s._put([dict(kind=3, a=np.asarray(at, float), b=np.zeros(3), u=u, v=np.cross(n, u), n=n, r=(R, r, 0, 0))], bone, k, op, deep, sym)
    def under(s, at, normal, k=None, op=2, sym=False):
        # Keep (or cut) what lies behind a plane.
        n = unit(normal); u = unit(np.cross(n, (.1, 1, .2))); return s._put([dict(kind=4, a=np.asarray(at, float), b=np.zeros(3), u=u, v=np.cross(n, u), n=n, r=(0, 0, 0, 0))], None, k, op, 0, sym)
    def line(s, pts, w, deep, sym=True, n=None):
        # A crease pressed in (deep > 0) or a ridge raised along the surface, w wide.
        q = [(*p[:3], 5e-4) for p in pts]; return s.limb(None, q, w, n=n or max(3, 5 * len(q)), sym=sym, op=3, deep=deep)
    def pack(s):
        n = (len(s.P), len(s.G)); c = s.__dict__.get('_kept')
        if c is None or c[0] != n: c = s._kept = (n, s._pack())
        return c[1]
    def _pack(s):
        P = np.zeros(len(s.P), PRIM); G = np.zeros(len(s.G), GROUP)
        for i, q in enumerate(s.P):
            for k, x in q.items(): P[i][k] = x
        for i, g in enumerate(s.G): G[i] = tuple(g)
        return P, G
    def box_of(s):
        g = [g for g in s.G if g[0] == 0]; return np.min([q[5] for q in g], 0), np.max([q[6] for q in g], 0)
    def field(s, step, pad=.03, box=None):
        P, G = s.pack(); lo, hi = s.box_of() if box is None else box; lo, hi = np.asarray(lo, float) - pad, np.asarray(hi, float) + pad; dim = np.ceil((hi - lo) / step).astype(np.int32) + 1; out = np.empty(int(np.prod(dim.astype(np.int64))), np.float32); org = lo.astype(np.float32)
        C.field(ptr(P), ptr(G), len(G), ptr(org), ctypes.c_float(step), ptr(dim), ptr(out)); return Grid(out.reshape(dim), org, step)
    def at(s, x): P, G = s.pack(); x = np.ascontiguousarray(x, np.float32); o = np.empty(len(x), np.float32); C.at(ptr(P), ptr(G), len(G), ptr(x), ctypes.c_long(len(x)), ptr(o)); return o
    def on(s, p, turns=7):
        # The nearest places on the surface to these points, and which way out is.
        p = np.atleast_2d(np.asarray(p, float)).copy(); e = .002; g = p
        for _ in range(turns):
            g = np.stack([s.at(p + V(*(np.arange(3) == i)) * e) - s.at(p - V(*(np.arange(3) == i)) * e) for i in range(3)], 1).astype(float); g /= np.maximum(np.linalg.norm(g, axis=1, keepdims=True), 1e-9); p = p - g * s.at(p)[:, None] * .9
        return p, g
    def owners(s, x, names):
        P, G = s.pack(); ix = {n: i for i, n in enumerate(names)}; b = np.array([ix[q] if q is not None else -1 for q in s.B], np.int32); x = np.ascontiguousarray(x, np.float32); o = np.empty((len(x), len(names)), np.float32); C.owners(ptr(P), ptr(G), len(G), ptr(b), len(names), ptr(x), ctypes.c_long(len(x)), ptr(o)); return o


class Grid:
    # A block of distances. Plates are made here: a shell of the body's own field, so armour lies on what wears it.
    def __init__(s, g, org, step): s.g, s.org, s.step = g, org, step
    def points(s): return np.stack(np.meshgrid(*[s.org[i] + np.arange(n) * s.step for i, n in enumerate(s.g.shape)], indexing='ij'), -1).astype(np.float32)
    def skin(s, r, much=1.):
        # Hide drawn over the flesh: hollows narrower than r (metres) are bridged, everything that stands out is kept.
        from scipy.ndimage import gaussian_filter
        b = gaussian_filter(s.g, r / s.step, truncate=2.5); d = np.clip(s.g - b, 0, None); s.g = s.g - d * much; return s
    def mesh(s):
        from skimage.measure import marching_cubes
        g = s.g.copy(); g[[0, -1]] = np.maximum(g[[0, -1]], s.step); g[:, [0, -1]] = np.maximum(g[:, [0, -1]], s.step); g[:, :, [0, -1]] = np.maximum(g[:, :, [0, -1]], s.step)
        v, f, n, _ = marching_cubes(g, 0, spacing=(s.step,) * 3, allow_degenerate=False, gradient_direction='descent'); return v.astype(np.float32) + s.org, f.astype(np.int32)


def plate(body, region, off, thick, step, rim=0, rimw=.012, extra=None, pad=.02, soft=.004):
    # Armour: between off and off+thick from the body, inside the region, its border rolled (rim higher over rimw). extra(points, distance to body, to the border) -> more height.
    box = region.box_of(); r = region.field(step, pad, box); lo = r.org; hi = lo + (np.array(r.g.shape) - 1) * step; b = body.field(step, 0, (lo, hi)); n = [min(a, c) for a, c in zip(r.g.shape, b.g.shape)]; R, B = r.g[:n[0], :n[1], :n[2]], b.g[:n[0], :n[1], :n[2]]; T = np.full(R.shape, thick, np.float32)
    if rim: e = np.clip(1 + R / rimw, 0, 1); T += rim * np.sin(e * pi / 2) ** 2 * (R < rimw)
    if extra is not None: near = (B < off + thick * 4 + .03) & (B > off - .03) & (R < .01); T[near] += extra(Grid(R, lo, step).points()[near], B[near], R[near])
    d = np.maximum(B - off - T, off - B); h = np.clip(soft - abs(d - R), 0, None) / soft; return Grid(np.maximum(d, R) + h * h * soft * .25, lo, step)


def normals(v, f):
    n = np.zeros((len(v), 3)); q = np.cross(v[f[:, 1]] - v[f[:, 0]], v[f[:, 2]] - v[f[:, 0]])
    for i in range(3): n += np.stack([np.bincount(f[:, i], q[:, k], len(v)) for k in range(3)], 1)
    return (n / np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-20)).astype(np.float32)
def even(v, f, x, turns, keep=0.):
    # A quantity spread over the surface, a step at a time.
    i, j = np.concatenate([f[:, 0], f[:, 1], f[:, 2]]), np.concatenate([f[:, 1], f[:, 2], f[:, 0]]); n = len(v); x = np.asarray(x, np.float32).reshape(n, -1).copy(); c = np.bincount(i, minlength=n).astype(np.float32).clip(1)
    for _ in range(turns): x = keep * x + (1 - keep) * np.stack([np.bincount(i, x[j, k], n) / c for k in range(x.shape[1])], 1).astype(np.float32)
    return x
def biggest(v, f, least=.02):
    # Drop crumbs: islands with less than this share of the faces.
    from scipy.sparse import coo_matrix; from scipy.sparse.csgraph import connected_components
    k, l = connected_components(coo_matrix((np.ones(len(f)), (f[:, 0], f[:, 1])), (len(v), len(v))) + coo_matrix((np.ones(len(f)), (f[:, 1], f[:, 2])), (len(v), len(v))), False); c = np.bincount(l[f[:, 0]], minlength=k); ok = c >= least * len(f); f = f[ok[l[f[:, 0]]]]; u = np.unique(f); r = np.full(len(v), -1, np.int32); r[u] = np.arange(len(u)); return v[u], r[f]


def outward(v, f):
    # Every closed lump of a made mesh turned right side out.
    from scipy.sparse import coo_matrix; from scipy.sparse.csgraph import connected_components
    v, f = np.asarray(v, np.float32), np.asarray(f, np.int32); n = len(v); i, j = np.concatenate([f[:, 0], f[:, 1]]), np.concatenate([f[:, 1], f[:, 2]]); k, l = connected_components(coo_matrix((np.ones(len(i)), (i, j)), (n, n)), False); lf = l[f[:, 0]]; c = np.stack([np.bincount(l, v[:, a], k) for a in range(3)], 1) / np.maximum(np.bincount(l, minlength=k), 1)[:, None]; q = v[f] - c[lf][:, None]; vol = np.bincount(lf, np.einsum('ij,ij->i', q[:, 0], np.cross(q[:, 1], q[:, 2])), k); bad = vol[lf] < 0; f = f.copy(); f[bad] = f[bad][:, ::-1]; return v, f


class Piece:
    # One made thing: low mesh, the fine one it came from, what it is made of, and which bones carry it (a name, or shares).
    def __init__(s, name, v, f, mat, bone=None, fine=None, dense=1., carry=None, thin=False, share=True):
        if fine is None: v, f = outward(v, f)
        s.hid = None; s.name, s.v, s.f, s.mat, s.bone, s.dense, s.carry, s.sheer, s.share = name, np.asarray(v, np.float32), np.asarray(f, np.int32), mat, bone, dense, carry or {}, thin, share; hv, hf = fine if fine is not None else (s.v, s.f); hn = normals(hv, hf); s.w = None
        flat = even(hv, hf, hv, 2); wide = even(hv, hf, hv, 12); e = np.linalg.norm(hv[hf[:, 0]] - hv[hf[:, 1]], axis=1).mean(); s.hv, s.hn = hv.astype(np.float32), hn; s.cv = ((hv - wide) * hn).sum(1) / e; s.fine_faces = len(hf)
        s.n = hn[cKDTree(hv).query(s.v, workers=-1)[1]] if fine is not None else hn
    @staticmethod
    def of(name, grid, mat, faces, bone=None, least=.02, **k):
        # What bends is laid out in squares that follow the bones (quad.py); what is rigid is thinned where it is flat.
        web = k.pop('web', WEB['bones'] is not None and (not isinstance(bone, str) or name in ('jaw', 'head', 'skull', 'maw', 'palate', 'abdomen', 'shell')))
        v, f = biggest(*grid.mesh(), least)
        if web:
            say = {}; J = quad.folds(WEB['bones']); lv, lf, hid = quad.remesh(v, f, faces * WEB['more'], WEB['bones'], WEB['rings'], J, say=say); print(f"  {name}: {say['got']} triangles, {say['squares']:.0%} in squares, edges {say['edge'][0] * 1000:.0f} to {say['edge'][1] * 1000:.0f} mm" + (f", {say['left']} shares unsettled" if say['left'] else ''), flush=True); p = Piece(name, lv, lf, mat, bone, (v, f), **k); p.hid = hid; return p
        import fast_simplification
        t = min(.98, max(.0, 1 - faces / len(f))); lv, lf = fast_simplification.simplify(v, f, t, agg=4) if t > .02 else (v, f); lv, lf = biggest(np.asarray(lv, np.float32), np.asarray(lf, np.int32), least); return Piece(name, lv, lf, mat, bone, (v, f), **k)
    def __getstate__(s): return {k: x for k, x in s.__dict__.items() if k in ('name', 'v', 'f', 'n', 'dense', 'sheer', 'slot', 'bone') and not (k == 'bone' and not isinstance(x, str))}
    def mirrored(s, name=None):
        m = np.array((-1, 1, 1), np.float32); q = object.__new__(Piece); q.__dict__.update(s.__dict__); q.name = name or other(s.name); q.v, q.n, q.hv, q.hn, q.f = s.v * m, s.n * m, s.hv * m, s.hn * m, s.f[:, ::-1].copy(); q.hid = None if s.hid is None else np.array((1, 0, 2, -1), np.int8)[s.hid]; q.bone = other(s.bone) if isinstance(s.bone, str) else [other(b) for b in s.bone] if isinstance(s.bone, list) else s.bone; return q


def swept(pts, sides=8, wide=(1, 0, 0), n=None, cap=True, shape=None, closed=False):
    # A tube of any section along a line of (x, y, z, w[, t]): claws, teeth, straps, cords. shape: (angle) -> how far out, 1 = the ellipse.
    q = np.array([tuple(p) + (p[3],) if len(p) == 4 else tuple(p) for p in pts], float); q = curve(q, n) if n else q; T, X, Y = frames(q[:, :3], wide); a = np.arange(sides) * 2 * pi / sides; k = np.ones(sides) if shape is None else np.array([shape(x) for x in a]); P = q[:, None, :3] + X[:, None] * (np.cos(a) * k)[None, :, None] * q[:, None, 3:4] + Y[:, None] * (np.sin(a) * k)[None, :, None] * q[:, None, 4:5]; r, c = P.shape[:2]; v = P.reshape(-1, 3); f = []; rr = r if closed else r - 1; i = np.arange(rr)[:, None] * c; j = np.arange(c)[None]; j1 = (j + 1) % c; nx = ((np.arange(rr)[:, None] + 1) % r) * c
    f = np.concatenate([np.stack([i + j, i + j1, nx + j1], -1).reshape(-1, 3), np.stack([i + j, nx + j1, nx + j], -1).reshape(-1, 3)])
    if cap and not closed: m = len(v); v = np.concatenate([v, q[:1, :3], q[-1:, :3]]); j = np.arange(c); L = (r - 1) * c; f = np.concatenate([f, np.stack([np.full(c, m), (j + 1) % c, j], 1), np.stack([np.full(c, m + 1), L + j, L + (j + 1) % c], 1)])
    return v.astype(np.float32), f.astype(np.int32)
def lathe(profile, at, axis, sides=20, side=(1, 0, 0), flat=1.):
    # Turned: (radius, height) pairs from bottom to top; closed on the axis when the radius is nothing.
    U = unit(axis); X = np.asarray(side, float); X = X - U * (X @ U); X = unit(X) if np.linalg.norm(X) > .05 else unit(np.cross(U, (0, 1, .1))); Y = np.cross(U, X); a = np.arange(sides) * 2 * pi / sides; P = np.array([[np.asarray(at, float) + (X * cos(b) + Y * sin(b) * flat) * max(r, 1e-5) + U * h for b in a] for r, h in profile]); r, c = P.shape[:2]; i = np.arange(r - 1)[:, None] * c; j = np.arange(c)[None]; j1 = (j + 1) % c
    return P.reshape(-1, 3).astype(np.float32), np.concatenate([np.stack([i + j, i + j1, i + c + j1], -1).reshape(-1, 3), np.stack([i + j, i + c + j1, i + c + j], -1).reshape(-1, 3)]).astype(np.int32)
def sheet(P, thick=.003):
    # A cloth or a membrane from rows of places, two sides and a turned edge.
    P = np.asarray(P, float); r, c = P.shape[:2]; v = P.reshape(-1, 3); i = np.arange(r - 1)[:, None] * c; j = np.arange(c - 1)[None]; f = np.concatenate([np.stack([i + j, i + j + 1, i + c + j + 1], -1).reshape(-1, 3), np.stack([i + j, i + c + j + 1, i + c + j], -1).reshape(-1, 3)]); n = normals(v, f); t = np.broadcast_to(np.asarray(thick, float), (r, c)).reshape(-1, 1) / 2; N = len(v); q = np.arange(N).reshape(r, c); e = np.concatenate([q[0, :-1], q[:-1, -1], q[-1, :0:-1], q[:0:-1, 0]]); e1 = np.roll(e, -1)
    return np.concatenate([v + n * t, v - n * t]).astype(np.float32), np.concatenate([f, f[:, ::-1] + N, np.stack([e1, e, e + N], 1), np.stack([e1, e + N, e1 + N], 1)]).astype(np.int32)
def tuft(at, d, l, w, droop=.3, side=(1, 0, 0), t=.35, n=5, sides=5, curl=0.):
    # A lock of coarse hair: flat, thick at the root, bending down (droop) and sideways (curl) as it runs out.
    d = unit(d); at = np.asarray(at, float); q = []; p = at - d * l * .12; s = unit(side)
    for i in range(n): u = i / (n - 1); r = w * (1 - u) ** .75 * (1 + .5 * sin(pi * min(1, u * 1.4))) + 2e-4; q.append((*p, r, r * t)); p = p + unit(d + V(0, 0, -droop * u) + s * curl * u) * l / (n - 1) * 1.12
    return swept(q, sides, side)
def joined(*ms):
    v, f, o = [], [], 0
    for a, b in ms: v.append(a); f.append(b + o); o += len(a)
    return np.concatenate(v), np.concatenate(f)
def turned(m, A, at=(0, 0, 0)): return (np.asarray(m[0]) @ np.asarray(A).T + np.asarray(at)).astype(np.float32), m[1]


def seen(parts, pts, nrm, rays=96, size=900, lift=.0035):
    # How much of the sky each point sees: the whole of it looked at from many sides.
    pts, nrm = np.asarray(pts, np.float32), np.asarray(nrm, np.float32); see = np.zeros(len(pts), np.float32); tot = np.zeros(len(pts), np.float32); A = np.concatenate([v for v, f in parts]).astype(np.float32); o = np.cumsum([0] + [len(v) for v, f in parts]); F = np.concatenate([f + o[i] for i, (v, f) in enumerate(parts)]); lo, hi = A.min(0), A.max(0); c = (lo + hi) / 2; rad = float(np.linalg.norm(hi - lo) / 2)
    for i in range(rays):
        z = 1 - 2 * (i + .5) / rays; a = i * 2.399963; d = np.array((sqrt(1 - z * z) * cos(a), sqrt(1 - z * z) * sin(a), z)); r = unit(np.cross(d, (0, 0, 1.) if abs(z) < .95 else (1., 0, 0))); u = np.cross(r, d); k = size / (2 * rad); p = A - c; xy = np.stack([(p @ r + rad) * k, (p @ u + rad) * k], 1); _, zb, _ = raster(xy, -(p @ d), F, np.zeros((len(A), 1), np.float32), size, size); w = np.clip(nrm @ d.astype(np.float32), 0, 1); m = np.flatnonzero(w > .02); q = pts[m] - c + nrm[m] * lift; X, Y = (q @ r + rad) * k - .5, (q @ u + rad) * k - .5; s = zb[np.clip(np.rint(Y).astype(int), 0, size - 1), np.clip(np.rint(X).astype(int), 0, size - 1)]; see[m] += w[m] * (-(q @ d) - lift < s); tot[m] += w[m]
    return see / np.maximum(tot, 1e-6)


def hollow(pieces, rays=80):
    # Faces nothing can ever show are left out: what one bone carries is looked at alone, from every side, so a plate that breaks off still has something under it.
    for b in {p.bone for p in pieces if isinstance(p.bone, str)}:
        q = [p for p in pieces if p.bone == b]; P = [np.concatenate([p.v, p.v[p.f].mean(1)]) for p in q]; N = []
        for p in q: n = np.cross(p.v[p.f[:, 1]] - p.v[p.f[:, 0]], p.v[p.f[:, 2]] - p.v[p.f[:, 0]]); N.append(np.concatenate([p.n, n / np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-12)]))
        o = seen([(p.v, p.f) for p in q], np.concatenate(P), np.concatenate(N), rays, 1100, .0025) > .004; i = 0
        for p, x in zip(q, P):
            z = o[i:i + len(x)]; i += len(x); keep = z[len(p.v):] | z[p.f].any(1); made = p.fine_faces == len(p.f)
            if keep.sum() < 4 or keep.all(): continue
            if p.hid is not None: p.hid = p.hid[keep]
            u, f = np.unique(p.f[keep], return_inverse=True); p.v, p.n, p.f = p.v[u], p.n[u], f.reshape(-1, 3).astype(np.int32); p.fine_faces = len(p.f) if made else p.fine_faces
    return pieces


def tangents(v, f, uv):
    p, q = v[f], uv[f]; e1, e2, d1, d2 = p[:, 1] - p[:, 0], p[:, 2] - p[:, 0], q[:, 1] - q[:, 0], q[:, 2] - q[:, 0]; r = d1[:, 0] * d2[:, 1] - d2[:, 0] * d1[:, 1]; r = np.where(abs(r) < 1e-14, 1e-14, r); t = (e1 * d2[:, 1:] - e2 * d1[:, 1:]) / r[:, None]; a = np.linalg.norm(np.cross(e1, e2), axis=1, keepdims=True); t = t / np.maximum(np.linalg.norm(t, axis=1, keepdims=True), 1e-12) * a; o = np.zeros_like(v); [np.add.at(o, f[:, i], t) for i in range(3)]; return (o / np.maximum(np.linalg.norm(o, axis=1, keepdims=True), 1e-12)).astype(np.float32)


# What is larger than a man has a sheet to match: at arm's length it should be as sharp as the rest.
BIG = {'Sentinel', 'Brute', 'Ancient', 'Cursed', 'Crystalback', 'Deepcrawler', 'Broodmother'}
class Beast:
    def __init__(s, name, bones, pieces, size=2048, skin=None, sigma=.016, spread=8, tame=None):
        # bones: name -> (place, parent). skin: the sculpt whose shapes say which bone owns what.
        # tame: name of a piece -> f(points, weights, names of the bones) -> weights, where the nearest shape is the wrong one to follow (parts.belted).
        size = 4096 if name in BIG and size == 2048 else size; s.name, s.B, s.size = name, {k: (np.asarray(a, float), u) for k, (a, u) in bones.items()}, size; s.names = list(s.B); s.ix = {k: i for i, k in enumerate(s.names)}; s.pieces = pieces; near = s._near()
        for p in pieces: p.w = s._weigh(p, skin, sigma, spread, near)
        for p in pieces:
            if tame and p.name in tame: p.w = tame[p.name](p.v, p.w, s.names)
        s._lay()
    def _near(s, far=2):
        n = len(s.names); A = np.eye(n, dtype=bool)
        for k, (_, u) in s.B.items():
            if u: A[s.ix[k], s.ix[u]] = A[s.ix[u], s.ix[k]] = True
        M = A.copy()
        for _ in range(far - 1): M = (M.astype(int) @ A.astype(int)) > 0
        return M
    def _weigh(s, p, skin, sigma, spread, near):
        w = np.zeros((len(p.v), len(s.names)), np.float32)
        if isinstance(p.bone, str): w[:, s.ix[p.bone]] = 1; return w
        if callable(p.bone): 
            for k, x in p.bone(p.v).items(): w[:, s.ix[k]] += x
            np.put_along_axis(w, np.argsort(-w, 1)[:, 4:], 0, 1); return w / np.maximum(w.sum(1, keepdims=True), 1e-6)     # four bones to a point, as the engine has it
        sk = p.bone if isinstance(p.bone, Sculpt) else skin; D = sk.owners(p.v, s.names)
        if isinstance(p.bone, list): m = np.ones(len(s.names), bool); m[[s.ix[b] for b in p.bone]] = False; D[:, m] = 1e3
        b = D.argmin(1); D = np.where(near[b], D, 1e3); w = np.exp(-(D - D.min(1, keepdims=True)) / sigma); w /= w.sum(1, keepdims=True); w = even(p.v, p.f, w, spread, .3); k = np.argsort(-w, 1)[:, 4:]; np.put_along_axis(w, k, 0, 1); w[w < .01] = 0; return w / w.sum(1, keepdims=True)
    def _lay(s):
        # One layout for all of it. Afterwards the points are split along the seams: v, n, f, uv, w.
        import xatlas
        key = [(p.v.tobytes(), p.f.tobytes()) for p in s.pieces]; A = xatlas.Atlas()
        for p in s.pieces: A.add_mesh(p.v * p.dense, p.f.astype(np.uint32), p.n)
        co = xatlas.ChartOptions(); co.max_iterations = 1; co.normal_deviation_weight = 1.; co.max_cost = 9.; po = xatlas.PackOptions(); po.padding = 3 if s.size == 2048 else 5; po.bilinear = True; po.resolution = s.size; po.bruteForce = False
        lo, hi = 30., 6000.; area = sum(float(np.linalg.norm(np.cross(p.v[p.f[:, 1]] - p.v[p.f[:, 0]], p.v[p.f[:, 2]] - p.v[p.f[:, 0]]), axis=1).sum() / 2) * p.dense ** 2 for p in s.pieces); po.texels_per_unit = sqrt(s.size ** 2 * .46 / area)
        for t in range(40):
            A.generate(co, po) if t == 0 else A.generate(co, po)
            if A.atlas_count <= 1 and max(A.width, A.height) <= s.size: break
            po.texels_per_unit *= .955
        s.density = po.texels_per_unit; W, H = s.size, s.size; k = np.array((A.width / W, A.height / H), np.float32); s.v, s.n, s.f, s.t, s.w, s.own = [], [], [], [], [], []; o = 0; s.hid = np.concatenate([p.hid if p.hid is not None else np.full(len(p.f), -1, np.int8) for p in s.pieces])
        for i, p in enumerate(s.pieces):
            m, f, uv = A[i]; m = m.astype(np.int64); uv = np.asarray(uv, np.float32) * k; p.slot = (o, o + len(m)); s.v.append(p.v[m]); s.n.append(p.n[m]); s.f.append(np.asarray(f, np.int32) + o); s.t.append(np.stack([uv[:, 0], 1 - uv[:, 1]], 1)); s.w.append(p.w[m]); s.own.append(np.full(len(f), i)); o += len(m)
        s.v, s.n, s.f, s.t, s.w, s.own = (np.concatenate(q) for q in (s.v, s.n, s.f, s.t, s.w, s.own)); s.tn = tangents(s.v, s.f, s.t); print(f'{s.name}: {len(s.f)} triangles, {len(s.v)} points, {s.density:.0f} texels a metre, {A.chart_count} charts, {A.utilization * 100 if np.isscalar(A.utilization) else float(np.max(A.utilization)) * 100:.0f}% used', flush=True)
    def paint(s, scale=1.):
        z = int(s.size * scale); s.res = z; O = dict(col=np.zeros((z, z, 3), np.float32), rough=np.full((z, z), .6, np.float32), metal=np.zeros((z, z), np.float32), H=np.zeros((z, z), np.float32), glow=np.zeros((z, z, 3), np.float32), ao=np.ones((z, z), np.float32)); hit = np.zeros((z, z), bool); P, N = np.zeros((z, z, 3), np.float32), np.zeros((z, z, 3), np.float32); L = np.zeros((z, z, 3), np.float32); L[..., 2] = 1
        if not hasattr(s, 'sky'): s.sky = seen([(s.v, s.f)], s.v, s.n)
        xy = np.stack([s.t[:, 0] * z, (1 - s.t[:, 1]) * z], 1).astype(np.float32); own_cv = np.zeros(len(s.v), np.float32); at = np.concatenate([s.v, s.n, s.tn, s.sky[:, None], own_cv[:, None]], 1); G = np.zeros((z, z, 6), np.float32)
        for i, p in enumerate(s.pieces):
            f = s.f[s.own == i]; plain = p.fine_faces == len(p.f)
            # What was made by hand is its own fine mesh: its corners are shaded across each face, not guessed from the nearest ones.
            if plain and len(f): u = np.unique(f); at[u, 10] = p.cv[cKDTree(p.hv).query(s.v[u])[1]]
            o, _, idn = raster(xy, None, f, at, z, z, depth=False); k = idn >= 0; o = o[k]
            if not len(o): continue
            tr = cKDTree(p.hv); q = o[:, :3]; d, j = tr.query(q, k=3, workers=-1); w = 1 / (d + 1e-5); w /= w.sum(1, keepdims=True); hn = (p.hn[j] * w[..., None]).sum(1); ln = o[:, 3:6] / np.maximum(np.linalg.norm(o[:, 3:6], axis=1, keepdims=True), 1e-9); hn = np.where(((hn * ln).sum(1) < .15)[:, None], ln, hn); hn /= np.maximum(np.linalg.norm(hn, axis=1, keepdims=True), 1e-9); hn = ln if plain else hn; cv = o[:, 10] if plain else (p.cv[j] * w).sum(1); m = dict(P=q, N=hn.astype(np.float32), cv=cv.astype(np.float32), ao=o[:, 9], seed=float(sum(map(ord, p.name)) % 97))
            for name, a in p.carry.items(): m[name] = (np.asarray(a, np.float32)[j] * w).sum(1).astype(np.float32)
            r = p.mat(m); O['col'][k] = np.clip(r['col'], .002, .95); O['rough'][k] = np.clip(r.get('rough', .6), .06, 1); O['metal'][k] = np.clip(r.get('metal', 0), 0, 1); O['H'][k] = r.get('H', 0); O['ao'][k] = o[:, 9] * r.get('ao', 1.); P[k], N[k] = q, hn; G[k] = o[:, 3:9]; hit |= k
            if 'glow' in r: O['glow'][k] = r['glow']
        n = relief(P, N, O['H'], hit); g = G[hit][:, :3]; g /= np.maximum(np.linalg.norm(g, axis=1, keepdims=True), 1e-9); t = G[hit][:, 3:]; t -= g * (t * g).sum(1, keepdims=True); t /= np.maximum(np.linalg.norm(t, axis=1, keepdims=True), 1e-9); b = np.cross(g, t); q = n[hit]; L[hit] = np.stack([(q * t).sum(1), (q * b).sum(1), (q * g).sum(1)], 1); L[..., 2] = np.maximum(L[..., 2], .08); L /= np.linalg.norm(L, axis=2, keepdims=True); hf = hit.astype(np.float32); H = O['H']; bl = cv2.GaussianBlur(H * hf, (0, 0), 4) / np.maximum(cv2.GaussianBlur(hf, (0, 0), 4), 1e-3); per = 1 / max(1e-6, float(np.percentile(abs(H - bl)[hit], 97))); O['ao'] = O['ao'] * np.clip(1 + (H - bl) * per * .35, .55, 1.); bleed(hit, O['col'], O['rough'], O['metal'], O['glow'], O['ao'], L, px=20); O['ts'] = L; O['hit'] = hit; s.R = O; return s
    # ---- Standing in a pose ------------------------------------------------------------------------------------------------------
    def bend(s, pose):
        # pose: name -> (turn in the world, place). What it does not name rides on its parent.
        R, T = {}, {}
        for k, (a, u) in s.B.items():
            if k in pose: R[k], T[k] = pose[k]
            else: R[k] = R[u] if u else np.eye(3); T[k] = T[u] + R[u] @ (a - s.B[u][0]) if u else a
        M = np.stack([R[k] for k in s.names]).astype(np.float32); D = np.stack([T[k] - R[k] @ s.B[k][0] for k in s.names]).astype(np.float32); A = np.einsum('nb,bij->nij', s.w, M); return np.einsum('nij,nj->ni', A, s.v) + s.w @ D, np.einsum('nij,nj->ni', A, s.n), np.einsum('nij,nj->ni', A, s.tn)
    def look(s, pose=None, clay=False, glow=1.):
        v, n, t = (s.v, s.n, s.tn) if pose is None else s.bend(pose); R = s.R; c = lambda a: np.ascontiguousarray(a, np.float32)
        if clay: g = np.full_like(R['col'], .23) * R['ao'][..., None]; sk = Skin(g, np.full_like(R['rough'], .62), None, R['ts'] if clay != 'form' else None, None, tan=c(t) if clay != 'form' else None)
        else: sk = Skin(R['col'] * (.4 + .6 * R['ao'][..., None]), R['rough'], R['metal'], R['ts'], R['glow'] * glow, tan=c(t))
        return [(c(v), s.f, c(n), c(s.t), s.f, sk)] + (s.pelt.look(s, pose, clay) if getattr(s, 'pelt', None) is not None else [])


def save(x, path): pickle.dump(x, open(path, 'wb'), 4)
def sheet_of(ims, cols, h=None):
    h = h or ims[0].shape[0]; ims = [cv2.resize(i, (int(i.shape[1] * h / i.shape[0]), h), interpolation=cv2.INTER_AREA) for i in ims]; rows = [np.concatenate(ims[i:i + cols], 1) for i in range(0, len(ims), cols)]; w = max(r.shape[1] for r in rows); return np.concatenate([np.pad(r, ((0, 0), (0, w - r.shape[1]), (0, 0))) for r in rows])
STUDIO = dict(key=((-.55, .60, -.58), (1, .94, .86), 3.4), fill=((.85, .05, -.5), (.62, .76, .95), .9), rim=((.55, .45, .70), (.6, .82, 1.), 3.0), rim2=((-.75, .20, .62), (.6, .8, 1.), 1.4), sky=((.17, .19, .21), (.08, .08, .08)))
def view(b, eye, at, wide, res=(900, 800), pose=None, clay=False, ss=1, back=(.05, .055, .06), **k): return studio(b.look(pose, clay), np.asarray(eye, float), np.asarray(at, float), res=res, ortho=wide, light=STUDIO, back=back, ss=ss, shadows=1536, **k)
def quick(pieces, shots, out, res=(800, 700), cols=3, colours=None, ss=1, pelt=None):
    # A look at the clay before anything is laid out or painted. shots: (eye, at, wide)
    L = []
    for i, p in enumerate(pieces):
        v, f = (p.hv, p.f) if False else (p.v, p.f); g = np.full((4, 4, 3), .25, np.float32) * np.array((colours or {}).get(p.name.rstrip('0123456789LR'), (1, 1, 1)), np.float32); L.append((v, f, p.n, np.zeros((len(v), 2), np.float32), f, Skin(g, .6)))
    if pelt is not None: L += pelt.look(None, None, True)
    ims = [studio(L, np.asarray(e, float), np.asarray(a, float), res=res, ortho=w, light=STUDIO, back=(.05, .055, .06), shadows=1536, ss=ss) for e, a, w in shots]; cv2.imwrite(out, sheet_of(ims, cols))
