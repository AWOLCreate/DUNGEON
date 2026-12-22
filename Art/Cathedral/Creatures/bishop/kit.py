# Making things: sheets, tubes, plates and rings as clean quads that know their own size in metres, packed into one texture and painted there.
from flesh import Mesh, curve, ramp01, normals, smooth_quads
from bake import *
from math import *


class Part:
    # m: Mesh whose texture corners are metres on its own little cloth, size: that cloth. mat: what paints it. bone: what it hangs from (a name, or a function of the points giving names and shares).
    def __init__(s, name, m, size, mat, bone=None, same=None, dense=1., soft=0, seed=None, **more): s.name, s.m, s.size, s.mat, s.bone, s.same, s.dense, s.soft, s.more = name, m, size, mat, bone, same, dense, soft, more; s.seed = seed if seed is not None else sum(map(ord, name)) % 97
    def __getstate__(s): return {**s.__dict__, 'mat': None}


def grid(P, w=None, h=None, closed=False, flip=False):
    # P: rows (up) by columns (across) of places. Texture runs w across, h up; measured from the shape when not given.
    P = np.asarray(P, float); r, c = P.shape[:2]; idx = np.arange(r * c).reshape(r, c); C = c + 1 if closed else c; du = np.linalg.norm(np.diff(np.concatenate([P, P[:, :1]], 1) if closed else P, axis=1), axis=2).mean(0); dv = np.linalg.norm(np.diff(P, axis=0), axis=2).mean(1); w = w or du.sum(); h = h or dv.sum(); u = np.concatenate([[0], np.cumsum(du)]) / du.sum() * w; v = np.concatenate([[0], np.cumsum(dv)]) / dv.sum() * h; t = np.stack(np.meshgrid(u, v), 2).reshape(-1, 2); ti = np.arange(r * C).reshape(r, C); f, ft = [], []
    for i in range(r - 1):
        for j in range(C - 1): j1 = (j + 1) % c; f.append([idx[i, j], idx[i, j1], idx[i + 1, j1], idx[i + 1, j]]); ft.append([ti[i, j], ti[i, j + 1], ti[i + 1, j + 1], ti[i + 1, j]])
    f, ft = np.array(f), np.array(ft); return Mesh(P.reshape(-1, 3), f[:, ::-1] if flip else f, t, ft[:, ::-1] if flip else ft), (w, h)


def slab(P, thick, w=None, h=None, rim=.6, **k):
    # A sheet with two sides and a turned edge. thick may vary over it. The inside shares the outside's cloth, mirrored nowhere but darker by its own shade.
    P = np.asarray(P, float); m, (w, h) = grid(P, w, h); n = m.n; r, c = P.shape[:2]; T = np.broadcast_to(np.asarray(thick, float), (r, c)).reshape(-1, 1); N = len(m.v); v = np.concatenate([m.v, m.v - n * T]); f = np.concatenate([m.f, m.f[:, ::-1] + N]); ft = np.concatenate([m.ft, m.ft[:, ::-1]]); i = np.arange(N).reshape(r, c); ring = np.concatenate([i[0, :-1], i[:-1, -1], i[-1, :0:-1], i[:0:-1, 0]]); k_ = len(ring); q = np.stack([np.roll(ring, -1), ring, ring + N, np.roll(ring, -1) + N], 1); ft2 = np.stack([np.roll(ring, -1), ring, ring, np.roll(ring, -1)], 1); return Mesh(v, np.concatenate([f, q]), m.t, np.concatenate([ft, ft2])), (w, h)


def frames(p, up=(0, 0, 1)):
    p = np.asarray(p, float); T = np.gradient(p, axis=0); T /= np.linalg.norm(T, axis=1, keepdims=True); X = np.zeros_like(p); a = np.array(up, float); a = a - T[0] * (a @ T[0]); a = a if np.linalg.norm(a) > .1 else np.cross(T[0], (1, 0, .1)); a /= np.linalg.norm(a)
    for i in range(len(p)): a = a - T[i] * (a @ T[i]); a /= np.linalg.norm(a); X[i] = a
    return T, X, np.cross(T, X)


def tube(p, r, sides=8, up=(0, 0, 1), closed=False, squash=1., cap=True, w=None):
    # Round a line; r one or many. Texture: round it (x), along it (y).
    p = np.asarray(p, float); T, X, Y = frames(p, up); r = np.broadcast_to(np.asarray(r, float), len(p)); a = np.arange(sides) * 2 * pi / sides
    if closed: tw = np.arctan2(np.cross(X[-1], X[0]) @ T[0], X[-1] @ X[0]); k = np.linspace(0, 1, len(p)) * tw; X, Y = X * np.cos(k)[:, None] + Y * np.sin(k)[:, None], Y * np.cos(k)[:, None] - X * np.sin(k)[:, None]
    P = p[:, None] + (X[:, None] * np.cos(a)[None, :, None] + Y[:, None] * np.sin(a)[None, :, None] * squash) * r[:, None, None]; m, s = grid(P, w or 2 * pi * r.mean(), None, True)
    if cap and not closed:
        n = len(m.v); v = np.concatenate([m.v, p[:1], p[-1:]]); nt = len(m.t); t = np.concatenate([m.t, [[s[0] / 2, 0], [s[0] / 2, s[1]]]]); L = (len(p) - 1) * sides; Lt = (len(p) - 1) * (sides + 1); two = [(j, j + 1, j + 2) if j + 2 <= sides else (j, j + 1, j + 1) for j in range(0, sides, 2)]; f = [[n, c % sides, b % sides, a] if c > b else [n, b % sides, a, a] for a, b, c in two] + [[n + 1, L + a, L + b % sides, L + c % sides] for a, b, c in two]; ft = [[nt, c, b, a] if c > b else [nt, b, a, a] for a, b, c in two] + [[nt + 1, Lt + a, Lt + b, Lt + c] for a, b, c in two]; m = Mesh(v, np.concatenate([m.f, f]), t, np.concatenate([m.ft, ft]))
    return m, s


def turned(profile, sides=24, at=(0, 0, 0), axis=(0, 0, 1), side=(1, 0, 0)):
    # A shape off a lathe: (radius, height) pairs, bottom to top.
    U = np.array(axis, float); U /= np.linalg.norm(U); X = np.array(side, float); X -= U * (X @ U); X /= np.linalg.norm(X); Y = np.cross(U, X); a = np.arange(sides) * 2 * pi / sides; P = np.array([[np.array(at) + (X * cos(b) + Y * sin(b)) * r + U * h for b in a] for r, h in profile]); return grid(P, 2 * pi * max(r for r, _ in profile), None, True)


def fuse(ms):
    v, f, t, ft, o, ot = [], [], [], [], 0, 0
    for m in ms: v.append(m.v); f.append(m.f + o); t.append(m.t); ft.append(m.ft + ot); o += len(m.v); ot += len(m.t)
    return Mesh(np.concatenate(v), np.concatenate(f), np.concatenate(t), np.concatenate(ft))
def moved(m, A, at): return Mesh(m.v @ np.asarray(A).T + np.asarray(at), m.f, m.t, m.ft)


def pack(parts, size, gap=6):
    # Shelves. Parts that are 'same' as an earlier one share its cloth.
    names = [p.name for p in parts]; twice = {n for n in names if names.count(n) > 1}; assert not twice, twice; assert all(not p.same or any(q.name == p.same and not q.same for q in parts) for p in parts), [p.name for p in parts if p.same and not any(q.name == p.same and not q.same for q in parts)]
    W, H = size; own = [p for p in parts if not p.same]; own.sort(key=lambda p: -min(p.size) * p.dense); lo, hi = 10., 40000.
    def lay(d):
        x = y = shelf = 0; out = {}
        for p in sorted(own, key=lambda p: -min(p.size[0], p.size[1]) * p.dense if max(p.size) * p.dense * d < W - 2 * gap else -max(p.size) * p.dense):
            w, h = p.size[0] * p.dense * d + gap, p.size[1] * p.dense * d + gap; rot = h > w and h < W - gap
            if rot: w, h = h, w
            if w > W: return None
            if x + w > W: x = 0; y += shelf; shelf = 0
            if y + h > H: return None
            out[p.name] = (x + gap / 2, y + gap / 2, rot); x += w; shelf = max(shelf, h)
        return out
    for _ in range(40):
        mid = (lo * hi) ** .5; lo, hi = (mid, hi) if lay(mid) else (lo, mid)
    where = lay(lo); by = {p.name: p for p in own}
    for p in parts:
        q = by[p.same or p.name]; x, y, rot = where[q.name]; d = lo * q.dense; t = p.m.t * d; h = q.size[1] * d; t = np.stack([t[:, 1], q.size[0] * d - t[:, 0]], 1) if rot else t; p.uv = np.stack([(t[:, 0] + x) / W, 1 - (H and (y + (q.size[0] * d if rot else h) - t[:, 1])) / H], 1) if False else np.stack([(x + t[:, 0]) / W, 1 - (y + (q.size[0] * d if rot else h) - t[:, 1]) / H], 1); p.texel = d
    return lo


def _bands(h, k): e = np.linspace(0, h, k + 1).astype(int); return [(max(0, a - 1), min(h, b + 1), 0 if a == 0 else 1, b - max(0, a - 1)) for a, b in zip(e, e[1:])]
def where(p, t):
    # Places on a part's own little cloth, as places on the sheet it was packed into.
    A = np.linalg.lstsq(np.concatenate([p.m.t, np.ones((len(p.m.t), 1))], 1), p.uv, rcond=None)[0]; return np.concatenate([t, np.ones((len(t), 1))], 1) @ A
def paint(parts, size):
    # One sheet for all of them. A part may bring a finer body of itself ('cloth', a Mesh on the same little cloth) to be painted from. A material gets, for every texel of its part: x, y on the cloth (metres), the cloth's size, the place and normal in the world.
    S = Sheet(size, dict(P=3, N=3, q=2)); own = [p for p in parts if not p.same]
    for i, p in enumerate(own): m = p.more.get('cloth') or p.m; uv = p.uv if m is p.m else where(p, m.t); S.add(uv, m.ft, m.f, i, P=m.v, N=m.n.astype(np.float32)); s2 = Sheet(size, dict(q_=2)) if False else None; xy = np.stack([uv[:, 0] * size[0], (1 - uv[:, 1]) * size[1]], 1); tt = tris(m.ft); o, _, j = raster(xy, None, tt, m.t, size[0], size[1], depth=False); k = j >= 0; S.maps['q'][k] = o[k]; S.hit |= k; S.part[k] = i
    out = dict(col=np.zeros((size[1], size[0], 3), np.float32), rough=np.full((size[1], size[0]), .6, np.float32), metal=np.zeros((size[1], size[0]), np.float32), H=np.zeros((size[1], size[0]), np.float32), glow=np.zeros((size[1], size[0], 3), np.float32)); N = S.maps['N']; N /= np.maximum(np.linalg.norm(N, axis=2, keepdims=True), 1e-6)
    for i, p in enumerate(own):
        k = S.part == i
        if not k.any(): continue
        # Whatever else its points know about themselves ('carry': name -> a number or a few for each) comes along to the texels.
        m = p.more.get('cloth') or p.m; xy = where(p, m.t) if m is not p.m else p.uv; xy = np.stack([xy[:, 0] * size[0], (1 - xy[:, 1]) * size[1]], 1); own_ = {}
        for name, a in (p.more.get('carry') or {}).items():
            a = np.asarray(a, np.float32); a = a[:, None] if a.ndim == 1 else a; got = np.concatenate([raster(xy, None, tris(m.ft), a[:, c:c + 3], size[0], size[1], depth=False, atri=tris(m.f))[0][k] for c in range(0, a.shape[1], 3)], 1); own_[name] = got[:, 0] if got.shape[1] == 1 else got
        # A few million texels at a time: a big sheet does not fit in the room there is all at once.
        at = np.flatnonzero(k.ravel()); flat = lambda a: a.reshape(-1, *a.shape[2:]); maps = {n: flat(S.maps[n]) for n in 'PNq'}; o = {n: flat(a) for n, a in out.items()}; whole = {a: b for a, b in p.more.items() if a not in ('cloth', 'carry')}; step = 2000000
        for a0 in range(0, len(at), step):
            u = at[a0:a0 + step]; q = maps['q'][u]; r = p.mat(dict(x=q[:, 0], y=q[:, 1], w=p.size[0], h=p.size[1], P=maps['P'][u], N=maps['N'][u], seed=p.seed, q=np.stack([q[:, 0], q[:, 1], np.full(len(q), p.seed * 3.7, np.float32)], 1).astype(np.float32), **whole, **{n: a[a0:a0 + step] for n, a in own_.items()})); o['col'][u] = np.clip(r['col'], .002, .95); o['rough'][u] = np.clip(r.get('rough', .6), .05, 1); o['metal'][u] = r.get('metal', 0); o['H'][u] = r.get('H', 0)
            if 'glow' in r: o['glow'][u] = r['glow']
            if 'soil' in r:      # what lies over the colour in this one pose, as a number to multiply it by
                if 'soil' not in out: out['soil'] = np.ones((size[1], size[0], 3), np.float32)
                flat(out['soil'])[u] = r['soil']
            if 'data' in r:      # numbers for a shader of its own
                if 'data' not in out: out['data'] = np.zeros((size[1], size[0], 3), np.float32)
                flat(out['data'])[u] = r['data']
            if 'N' in r: maps['N'][u] = r['N']      # the material knows the true lie of its surface better than the mesh does
    out['normal'] = np.concatenate([relief(S.maps['P'][a:b], N[a:b], out['H'][a:b], S.hit[a:b])[lo:hi] for a, b, lo, hi in _bands(size[1], max(1, size[0] * size[1] // 3000000))]); out['hit'] = S.hit; out['N0'] = N; bleed(S.hit, out['col'], out['rough'], out['metal'], out['normal'], out['glow'], N, *[out[z] for z in ('data', 'soil') if z in out]); return out
