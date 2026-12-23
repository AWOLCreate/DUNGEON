# The stone kit of the heavy creatures: broken stones that are fitted to one another like a dry wall, carved blocks, slabs and drums, horns that
# grew ring by ring, crystals with uneven sides, and chain with weight in it. Every stone is a set of planes (a rough one where it broke, a
# smooth one where it weathered), its edges rounded, a few flakes struck off them, and at most a crack or two that go somewhere.
import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'forge'))
from parts import *
import mats
from scipy.ndimage import map_coordinates, gaussian_filter1d
FINE = .0085          # the grid the stones are cut on; clay looks use a coarser one


def smax(a, b, k):
    if k <= 0: return np.maximum(a, b)
    h = np.clip(k - np.abs(a - b), 0, None) / k; return np.maximum(a, b) + h * h * k * .25
def ax(x=None, y=None, z=None):
    # Three directions from one or two: rows are the stone's own right, back and up.
    if z is not None and x is not None: z = unit(z); x = unit(np.asarray(x, float) - z * (np.asarray(x, float) @ z)); return np.stack([x, np.cross(z, x), z])
    if z is not None and y is not None: z = unit(z); y = unit(np.asarray(y, float) - z * (np.asarray(y, float) @ z)); return np.stack([np.cross(y, z), y, z])
    if y is not None and x is not None: y = unit(y); x = unit(np.asarray(x, float) - y * (np.asarray(x, float) @ y)); return np.stack([x, y, np.cross(x, y)])
    return np.eye(3)
def tilt(rx=0, ry=0, rz=0):
    # The axes of a stone turned about x, y and z (degrees).
    a, b, c = np.radians((rx, ry, rz)); X = np.array([[1, 0, 0], [0, cos(a), -sin(a)], [0, sin(a), cos(a)]]); Y = np.array([[cos(b), 0, sin(b)], [0, 1, 0], [-sin(b), 0, cos(b)]]); Z = np.array([[cos(c), -sin(c), 0], [sin(c), cos(c), 0], [0, 0, 1]]); return (Z @ Y @ X).T


class Rock:
    # bone, middle, half sizes, axes (rows). q: 1 a brick, 2 an egg. corners: how many of the eight are struck off, how deep. worn: roundness of the arrises (m).
    # bed: the direction its layers lie across, or None; ledge: how far the layers step out. rank: against a neighbour the higher one keeps its room.
    def __init__(s, bone, at, half, axes=None, seed=0, q=1.18, corners=5, worn=.012, rough=1., bed=None, ledge=.007, rank=1., tag=None, mat='stone', tris=620, flakes=7, cracks=0, split=None, cut=(), carve=None, warp=.012, jitter=9, name=None, dense=1., planes=None, gap=1., keep=(), rest=1., hard=False):
        s.bone, s.c, s.half, s.A, s.seed, s.q, s.worn, s.rough, s.rank, s.tag, s.mat, s.tris = bone, np.asarray(at, float), np.asarray(half, float), np.eye(3) if axes is None else np.asarray(axes, float), int(seed), q, worn, rough, rank, tag, mat, tris
        s.bed, s.ledge, s.flakes, s.cracks, s.split, s.cut, s.carve, s.warp, s.name, s.dense, s.gap, s.keep, s.rest, s.hard, s.V_ = None if bed is None else unit(bed), ledge, flakes, cracks, split, list(cut), carve, warp, name, dense, gap, keep, rest, hard, None
        r = np.random.default_rng(1000 + s.seed); N, D, F = [], [], []
        if planes is None:
            for i in range(3):
                for g in (1, -1): n = np.zeros(3); n[i] = g; n = unit(n + r.normal(0, radians(jitter), 3) * (np.arange(3) != i)); N.append(n); D.append(s.held(n) * r.uniform(.88, 1.)); F.append(r.choice([.15, .35, .8]))
            c = [V(a, b, d) for a in (1, -1) for b in (1, -1) for d in (1, -1)]; r.shuffle(c)
            for n in c[:corners]: n = n * r.uniform(.45, 1.25, 3); n = unit(n / s.half * s.half.mean()); N.append(n); D.append(s.held(n) * r.uniform(.80, .98)); F.append(r.uniform(.5, 1.2))
            for _ in range(max(0, corners // 2)): i = r.integers(3); n = r.choice([-1, 1], 3) * r.uniform(.5, 1.1, 3); n[i] *= .12; n = unit(n / s.half * s.half.mean()); N.append(n); D.append(s.held(n) * r.uniform(.84, .98)); F.append(r.uniform(.2, 1.))
        else:
            for n, d in planes: N.append(unit(n)); D.append(d); F.append(.3)
        s.N = np.array(N) @ s.A; s.D = np.array(D) + s.N @ s.c; s.F = np.array(F) * rough; s.free = len(s.N)
    def held(s, n): return float(((np.abs(np.asarray(n)) * s.half) ** s.q).sum() ** (1 / s.q))
    def far(s, n):
        # How far it goes along a direction (its corners by its blank, cut back by its own planes).
        if s.hard:          # one that must stay whole: its true corners
            if s.V_ is None:
                from scipy.spatial import HalfspaceIntersection
                N = np.vstack([s.N[:s.free], s.A, -s.A]); D = np.concatenate([s.D[:s.free] - s.N[:s.free] @ s.c, s.half, s.half]); s.V_ = HalfspaceIntersection(np.c_[N, -D], np.zeros(3)).intersections
            return float((s.V_ @ np.asarray(n, float)).max())
        n = np.asarray(n, float); d = s.held(s.A @ n); c = s.N[:s.free] @ n; k = c > .93; return min(d, float((s.D[:s.free] - s.N[:s.free] @ s.c)[k].min()) if k.any() else d)
    def mirrored(s, bone=None, seed=None, **k):
        # The same blank on the other side, broken in its own way.
        M = np.array((-1, 1, 1.)); A = s.A * M; A[0] *= -1; r = Rock(bone or other(s.bone), s.c * M, s.half, A, s.seed + 137 if seed is None else seed, s.q, 5, s.worn, s.rough, None if s.bed is None else s.bed * M, s.ledge, s.rank, s.tag, s.mat, s.tris, s.flakes, s.cracks, None, s.cut, None, s.warp, name=s.name, dense=s.dense, gap=s.gap)
        for a, b in k.items(): setattr(r, a, b)
        return r
    def plane(s, n, at, rough=.3): n = unit(n); s.N = np.vstack([s.N, n]); s.D = np.append(s.D, n @ np.asarray(at, float)); s.F = np.append(s.F, rough * s.rough); return s
    def reach(s): h = np.abs(s.A).T @ s.half; return s.c - h, s.c + h
    def value(s, P, all=False):
        P = np.asarray(P, np.float32); sh = P.shape[:-1]; P = P.reshape(-1, 3); k = s.seed * 3.17 + 11; Q = P.copy()
        if s.split is not None:
            # Broken through, and the two halves have slipped: (place, normal, slip)
            p0, n0, slip = (np.asarray(x, float) for x in s.split); u0 = ((P - p0) @ n0.astype(np.float32)) + .022 * fbm(P * 6, 2, int(k) % 50); Q = Q - np.where(u0 > 0, .5, -.5)[:, None] * slip.astype(np.float32)
        lo = np.stack([fbm(Q * 3.4 + k, 2, i) for i in (1, 2, 3)], 1); W = Q + s.warp * lo; n1 = fbm(Q * 9 + k, 3, 4); n2 = fbm(Q * 30 + k, 3, 5); ledge = 0.
        if s.bed is not None: h = (Q @ s.bed.astype(np.float32) + .018 * lo[:, 0] + .004 * n1) * 26; fl = np.floor(h); st = np.sin(fl * 127.1 + k) * 43758.5; ledge = (st - np.floor(st) - .5) * smooth(np.minimum(h - fl, 1 - h + fl), 0, .10)
        f = np.full(len(P), -9., np.float32); m1 = f.copy(); m2 = f.copy()
        for n, d, r in zip(s.N, s.D, s.F):
            x = (W @ n.astype(np.float32)) - d + r * (.0085 * n1 + .0035 * n2)
            if s.bed is not None: x = x + s.ledge * ledge * (1 - abs(n @ s.bed)) ** .5 * (.4 + r)
            f = smax(f, x, s.worn * 2.2); m2 = np.maximum(m2, np.minimum(m1, x)); m1 = np.maximum(m1, x)
        for c in s.cut: f = smax(f, c(W), s.worn)
        out = dict(fresh=np.zeros(len(P), np.float32), crack=np.zeros(len(P), np.float32))
        if s.split is not None: g = .006 - np.abs(u0); g = np.minimum(g, f + .10); f = np.maximum(f, g); out['crack'] = smooth(np.abs(u0), .020, .006)
        if s.carve is not None: g = s.carve(W, f); f = np.maximum(f, np.minimum(g, f + .03)); 
        s.edge = m1 - m2
        if not hasattr(s, 'balls'): s._strike(P, f, m1 - m2)
        for c, R, k_ in s.balls: x = R - np.linalg.norm(P - c.astype(np.float32), axis=1) + .0022 * n2 + .0016 * np.sin(np.linalg.norm(P - c * 1.0, axis=1) * 330) * 0; hit = x > f; out['fresh'] = np.where(hit & (x > -.01), 1., out['fresh']); f = smax(f, x, .003)
        for p0, n0, d0, L, w, dp in s.lines:
            t = np.abs((P - p0) @ n0 + .020 * fbm(P * 7 + k, 3, 8) + .004 * n2); al = np.clip(1 - ((P - p0) @ d0) / L, 0, 1) * (((P - p0) @ d0) > -.6); w_ = w * al ** .6; g = np.minimum(w_ - t, f + dp * al); out['crack'] = np.maximum(out['crack'], smooth(t, w_ + .010, w_) * (al > .02)); f = np.maximum(f, np.where(al > .02, g, -1))
        for c in s.keep: f = np.minimum(f, c(P))          # what grew on it afterwards
        return (f.reshape(sh), {a: b.reshape(sh) for a, b in out.items()}) if all else f.reshape(sh)
    def _strike(s, P, f, gap):
        # Where flakes came off the edges, and where a crack starts.
        r = np.random.default_rng(3000 + s.seed); z = float(np.cbrt(s.half.prod())); s.balls = []; s.lines = []; on = np.flatnonzero((np.abs(f) < .008) & (gap < .016))
        if len(on) > 8:
            for i in r.choice(on, min(s.flakes, len(on)), False):
                p = P[i].astype(float); n = s.N[np.argsort(-(s.N @ p - s.D))[:2]].sum(0) if not s.cut else s._out(P, f, p); n = unit(n + r.normal(0, .25, 3)); R = z * r.uniform(.55, 1.5); d = min(.034, z * r.uniform(.035, .085)); s.balls.append((p + n * (R - d), R, 0))
        face = np.flatnonzero((np.abs(f) < .008) & (gap > .03)); start = on if len(on) > 8 else face
        for _ in range(s.cracks if len(start) else 0):
            p = P[r.choice(start)].astype(float); d = unit(s.c - p + r.normal(0, z * .3, 3)); n = unit(np.cross(d, unit(r.normal(size=3)))); s.lines.append((p, n, d, z * r.uniform(1.1, 2.0), r.uniform(.006, .011), z * .28))
    def _out(s, P, f, p):
        # Which way is out at a place on something turned or carved: what its field says there.
        k = (np.abs(P - p.astype(np.float32)) < .022).all(1); q = P[k] - p; return unit(np.linalg.lstsq(np.c_[q, np.ones(len(q))], f[k], rcond=None)[0][:3])
    def grid(s, step=None):
        step = step or FINE; lo, hi = s.reach(); m = .03; mx = (s.D[None] - 0) if False else None; lo, hi = lo - m, hi + m
        # Planes set by neighbours may leave much of the box empty: a coarse look first.
        n = np.maximum(((hi - lo) / (step * 4)).astype(int) + 2, 2); C = np.stack(np.meshgrid(*[np.linspace(lo[i], hi[i], n[i]) for i in range(3)], indexing='ij'), -1).reshape(-1, 3); g = (C @ s.N.T - s.D).max(1) < step * 6
        if g.any(): lo, hi = C[g].min(0) - step * 4, C[g].max(0) + step * 4
        d = np.ceil((hi - lo) / step).astype(int) + 1; P = np.stack(np.meshgrid(*[lo[i] + np.arange(d[i]) * step for i in range(3)], indexing='ij'), -1).astype(np.float32); f, o = s.value(P, True); return Grid(f.astype(np.float32), lo.astype(np.float32), step), o


def fit(R, gap=.010, wide=None, far=()):
    # Neighbours share out the room between them: a flat bed where they touch, and a joint. wide: gap where the two ride on different bones.
    for i, a in enumerate(R):
        for b in R[i + 1:]:
            if (a.tag is not None and a.tag == b.tag) or (a.tag, b.tag) in far or (b.tag, a.tag) in far: continue
            la, ha = a.reach(); lb, hb = b.reach()
            if (la > hb).any() or (lb > ha).any(): continue
            d = b.c - a.c; c = [unit(d)] + list(a.N[:a.free]) + list(-b.N[:b.free]) + list(a.A) + list(-a.A) + list(b.A) + list(-b.A); best = None
            for n in c:
                if n @ d <= 0: continue
                o = a.far(n) + b.far(-n) - n @ d
                if best is None or o < best[0]: best = (o, n)
            o, n = best; g = (wide if wide is not None and a.bone != b.bone else gap) * max(a.gap, b.gap)
            if o < -g: continue
            t = b.rank / (a.rank + b.rank); m = a.c @ n + a.far(n) - o * t; a.plane(n, n * (m - g / 2), .25); b.plane(-n, n * (m + g / 2), .25)
    return R
class Heap:
    # What a strap or a chain feels when it is drawn round fitted stones: their planes, the joints between them bridged (k).
    def __init__(s, R, k=.05, more=None): s.R, s.k, s.more = R, k, more
    def at(s, P):
        P = np.asarray(P, float); f = np.full(len(P), 9.)
        for r in s.R:
            x = np.full(len(P), -9.)
            for n, d in zip(r.N, r.D): x = smax(x, P @ n - d, .02)
            for c in r.cut: x = smax(x, c(P), .02)
            f = -smax(-f, -x, s.k)
        return f
    on = Sculpt.on
def made(R, MAT, step=None, least=.03, tris=1.):
    # Stones -> pieces, each rigid on its bone.
    out = []; n = {}
    for s in R:
        g, o = s.grid(step)
        if (g.g < 0).sum() < 30: print('  a stone was squeezed away:', s.bone, np.round(s.c, 2), flush=True); continue
        k = s.name or 'stone'; n[k] = n.get(k, 0) + 1; p = thin(f'{k}{n[k]}', g, MAT[s.mat] if isinstance(s.mat, str) else s.mat, max(60, int(s.tris * tris)), s.bone, least, s.dense); q = ((p.hv - g.org) / g.step).T
        for a, x in o.items(): p.carry[a] = map_coordinates(x, q, order=1, mode='nearest').astype(np.float32)
        p.rock = s; out.append(p)
    return out
def thin(name, grid, mat, faces, bone, least=.02, dense=1.):
    # A field -> a piece of about so many triangles; the ripple of the grid is ironed out of the fine one first.
    import fast_simplification
    v, f = biggest(*grid.mesh(), least); w = even(v, f, v, 3, .3); lv, lf = w.astype(np.float32), f
    for _ in range(3):
        t = 1 - faces / len(lf)
        if t < .03: break
        lv, lf = fast_simplification.simplify(np.asarray(lv, np.float32), np.asarray(lf, np.int32), min(.93, t), agg=3)
    lv, lf = biggest(np.asarray(lv, np.float32), np.asarray(lf, np.int32), least); return Piece(name, lv, lf, mat, bone, (w.astype(np.float32), f), dense)
def tatter(top, fall, long, seed=0, out=(0, -1, 0), cols=22, rows=13, folds=.018, thick=.005, rips=5, flare=.06):
    # What is left of a hanging: gathered at the top, its folds opening as they go down, hem worn away unevenly and ripped along the threads.
    r = np.random.default_rng(seed); T = curve(np.asarray(top, float), cols); o = unit(out); x = np.linspace(-1, 1, cols); L = .80 + .30 * fbm(np.stack([x * 1.6, 0 * x, 0 * x], 1), 2, seed) + .16 * fbm(np.stack([x * 7, 0 * x, 0 * x + 5], 1), 2, seed)
    for i in range(rips): j = r.integers(1, cols - 1); L[j] *= r.uniform(.45, .85); L[j + (1 if j < cols - 2 else -1)] *= r.uniform(.75, 1.)
    L = np.clip(L, .30, 1.05) * long; ph, f1, f2 = r.uniform(0, 6), r.uniform(2.2, 3.2), r.uniform(4.6, 6.4); u = np.linspace(0, 1, rows)[:, None]; w = folds * (np.sin(x * f1 + ph) + .55 * np.sin(x * f2 + 2 * ph) + .3 * np.sin(x * 11 + ph)); s = np.cumsum(np.abs(np.gradient(w)))
    P = T[None] + np.asarray(fall, float) * (L[None] * u)[..., None] + (T[-1] - T[0]) * (x[None] * flare * u ** 1.3)[..., None] + o * ((w[None] * (.25 + .95 * u ** .8)) + .012 * np.sin(5 * u + x[None] * 2 + ph) * u)[..., None]; th = np.full((rows, cols), thick); th[-1] *= .3; return orient(sheet(P, th))
def pins(R, body, n, seed, bones=None, size=(.028, .055), mat='stone', tris=90, box=None):
    # The small stones a waller drives into his joints: found where two stones meet at the surface.
    r = np.random.default_rng(seed); out = []; P = []
    for i, a in enumerate(R):
        for b in R[i + 1:]:
            if a.bone != b.bone or (bones and a.bone not in bones): continue
            for n_, d in zip(a.N[a.free:], a.D[a.free:]):
                k = [j for j, m in enumerate(b.N[b.free:]) if m @ n_ < -.9999 and abs(b.D[b.free + j] + d) < .03]
                if not k: continue
                for _ in range(6): t = unit(np.cross(n_, r.normal(size=3))); p = (a.c + b.c) / 2; p = p - n_ * (n_ @ p - d); q = p + t * np.linspace(0, .6, 40)[:, None]; v = np.maximum((q @ a.N.T - a.D).max(1), (q @ b.N.T - b.D).max(1)); e = np.flatnonzero(v > .012); P.append((q[max(0, e[0] - 1)] - t * .012, n_, t, a.bone)) if len(e) and e[0] > 0 else None
    r.shuffle(P)
    for i, (p, n_, t, b) in enumerate(P):
        if len(out) >= n: break
        if box is not None and not box(p): continue
        if any(np.linalg.norm(p - o.c) < .12 for o in out): continue
        z = r.uniform(*size); out.append(Rock(b, p, (z * r.uniform(.9, 1.6), z * r.uniform(.7, 1.1), z * .62), ax(x=np.cross(n_, t), z=n_), seed * 50 + i, 1.4, 4, .006, 1., rank=.2, flakes=1, tris=tris, mat=mat, warp=.004, name='pin'))
    return out
def core(s, step, amp=.012, seed=5, k=17.):
    # What is packed between the stones: rubble in earth. A sculpt's own field, lumped.
    g = s.field(step); n = np.abs(g.g) < .05; P = g.points()[n]; a, b = cells(P * k, seed); c, d = cells(P * k * 2.6, seed + 1); g.g[n] += amp * (np.clip(a, 0, .7) * 1.5 - .45) + amp * .4 * (np.clip(c, 0, .7) * 1.5 - .5) + .006 * fbm(P * 8, 2, seed); return g


def drum(bone, a, b, r, r2=None, seed=0, flutes=0, deep=.014, ends=.25, torus=(), **k):
    # A length of a pillar from a to b: turned, its flutes worn shallow on one side, its ends sawn or broken. torus: (share along it, how thick, how far out) mouldings.
    a, b = np.asarray(a, float), np.asarray(b, float); r2 = r2 or r; d = unit(b - a); L = np.linalg.norm(b - a); x = unit(np.cross(d, (.2, 1, .1))); A = np.stack([x, np.cross(d, x), d]); q = np.random.default_rng(seed); ph = q.uniform(0, 6); R = max(r, r2) + max([t[2] for t in torus], default=0)
    def side(P):
        z = ((P - a) @ d) / L; u, v = (P - a) @ A[0], (P - a) @ A[1]; rho = np.hypot(u, v); t = np.arctan2(v, u); rr = r + (r2 - r) * np.clip(z, 0, 1) + .02 * r * np.sin(pi * np.clip(z, 0, 1)); n = fbm(np.asarray(P, np.float32) * 6, 3, seed); fl = 0
        if flutes: w = np.clip(.95 - .75 * smooth(np.cos(t - ph) + .8 * n, .1, .8), .06, 1); fl = -deep * w * np.sqrt(np.clip(1 - (np.abs(np.modf(np.abs(t * flutes / (2 * pi)) + .5)[0] - .5) * 2.35) ** 2, 0, 1))
        for at, th, out in torus: rr = rr + out * np.sqrt(np.clip(1 - ((z - at) * L / th) ** 2, 0, 1))
        return rho - (rr + fl) + .006 * n
    p = [((q.uniform(-ends, ends), q.uniform(-ends, ends), 1), L / 2), ((q.uniform(-ends, ends), q.uniform(-ends, ends), -1), L / 2)]
    for _ in range(k.pop('breaks', 1)): t = q.uniform(0, 6.3); n = V(cos(t), sin(t), q.choice([-1, 1]) * q.uniform(.6, 1.2)); p.append((n, float(np.hypot(R * np.hypot(n[0], n[1]), 0) + abs(n[2]) * L / 2) / np.linalg.norm(n) - q.uniform(.03, .075)))
    s = Rock(bone, (a + b) / 2, (R, R, L / 2), A, seed, 1.02, planes=p, **{**dict(cut=(side,), warp=.006, worn=.010, rough=.8, flakes=6), **k}); s.F[:] = .5; return s
def block(bone, at, half, r=(0, 0, 0), seed=0, axes=None, **k):
    # A dressed stone out of a wall: square, its arrises gone soft, a corner or two knocked off.
    return Rock(bone, at, half, tilt(*r) if axes is None else axes, seed, **{**dict(q=1.0, corners=2, jitter=2.2, worn=.013, rough=.55, warp=.007, flakes=8, mat='ashlar'), **k})
def root(bd, start, way, l, r, seed=0, down=.5, lift=.4, step=.035, wander=.5, fork=2, sides=7, end=.18):
    # A root that crept over the stones and into their joints: it lies on them, thickens where it turns, and forks. -> meshes
    g = np.random.default_rng(seed); out = []; p = np.asarray(start, float); d = unit(way); n = max(4, int(l / step)); Q = []; w = 0.
    for i in range(n + 1):
        q, m = bd.on(p[None], 6); u = i / n; rr = r * (1 - (1 - end) * u ** .8) * (1 + .16 * sin(i * 1.7 + seed) + .10 * g.uniform(-1, 1)); go = min(1., .35 + .25 * i); rr *= go; Q.append((*(q[0] + m[0] * rr * (lift - 1.2 * (1 - go))), rr, rr * .85)); w = .7 * w + g.normal(0, wander) * .5; d = d - m[0] * (d @ m[0]); d = unit(unit(d) + np.cross(m[0], unit(d)) * w * .5 + V(0, 0, -down) * .25); p = q[0] + d * step
        if fork and 1 < i < n - 3 and g.random() < fork / n * 1.3: s = np.cross(m[0], d) * g.choice([-1, 1]); out += root(bd, q[0], unit(d + s * g.uniform(.6, 1.1)), l * (1 - u) * g.uniform(.5, .9), rr * .62, seed * 7 + i + 1, down, lift, step, wander, max(0, fork - 1), max(5, sides - 1), end)
    return [swept(Q, sides, (0, 0, 1) if abs(d[2]) < .9 else (1, 0, 0), int(n * 1.3) + 2)] + out
def bark(col='4b3b2b', dark='1b140e', light='7c6a50'):
    col, dark, light = srgb(col), srgb(dark), srgb(light)
    def f(m): P = m['P']; n = fbm(P * 45, 4, 2); g = fbm(P * (190, 190, 40), 3, 3); k = smooth(np.abs(fbm(P * (90, 90, 24), 2, 4)), .06, .0); c = mix(col, dark, np.clip(.4 + n * .7 + mats.grime(m, .6), 0, 1)); c = mix(c, light, np.clip(smooth(g, .1, .5) * .35 + mats.edge(m, .3, 1.) * .3, 0, .7)); c = mix(c, dark * .5, k * .7); return dict(col=c, rough=.86, H=.0012 * g - .0014 * k + .0012 * n)
    return f


# ---- Horn -----------------------------------------------------------------------------------------------------------------------------------
def horn(path, sides=18, rings=22, up=(0, 0, 1), broken=None, seed=0, keel=.16, along=64, deep=.15, chip=1., slant=.42):
    # Grown ring by ring from a boss: path (x, y, z, r). Rings are close at the root and wider apart as it grew fast, each with a lip toward the tip; a keel
    # along the front; the outer curve worn smooth. broken: it ends there (a share of its length), in a splintered face. -> low mesh, fine mesh
    r = np.random.default_rng(seed); at = np.sort(np.concatenate([[0], np.cumsum(r.uniform(.6, 1.5, rings))])); at = at / at[-1]; big = r.uniform(.55, 1.35, rings + 1); end = broken or 1.
    def surf(ns, m):
        c = curve(np.asarray(path, float), 240); u0 = np.linspace(0, 1, 240); u = np.linspace(0, end, ns) if ns > 100 else np.unique(np.clip(np.concatenate([np.concatenate([(at[1:-1] - .006), (at[1:-1] + .010)]) ** (1 / .85), [0, .012, end * .97, end]]), 0, end)); ns = len(u); q = np.stack([np.interp(u, u0, c[:, i]) for i in range(4)], 1); T, X, Y = frames(q[:, :3], up); a = np.arange(m) * 2 * pi / m; i = np.clip(np.searchsorted(at, u ** .85, 'right') - 1, 0, rings - 1); v = (u ** .85 - at[i]) / (at[i + 1] - at[i]); saw = (v ** 1.6 - .45) * big[i] * deep * (1 - .75 * u)
        A, U = np.meshgrid(a, u); C = q[:, None, :3]; sec = 1 + keel * np.exp(-((np.angle(np.exp(1j * (A - .5 * pi)))) / .42) ** 2) - .06 * np.cos(2 * A); wob = fbm(np.stack([np.cos(A) * 1.7, np.sin(A) * 1.7, U * 26], -1).reshape(-1, 3), 3, seed).reshape(A.shape); fib = fbm(np.stack([np.cos(A) * 9, np.sin(A) * 9, U * 7], -1).reshape(-1, 3), 3, seed + 1).reshape(A.shape); boss = .20 * np.exp(-(U / .035) ** 2) * (1 + .8 * wob)
        s2 = np.interp((U ** .85 + .012 * wob).ravel(), np.linspace(0, 1.05, 900), np.interp(np.linspace(0, 1.05, 900), u ** .85, saw)).reshape(A.shape); wear = smooth(fbm(np.stack([np.cos(A) * 1.1, np.sin(A) * 1.1, U * 5], -1).reshape(-1, 3), 2, seed + 2).reshape(A.shape), .12, .34) * chip; R = q[:, None, 3] * (sec + s2 * (1 - .8 * wear) - .055 * wear + .016 * fib * (1 - U) + .03 * wob * (1 - U) + boss)
        if broken: C = C + T[:, None] * (q[-1, 3] * (slant * np.cos(A - 1.1) + .10 * np.cos(3 * A) + min(.22, slant * .7) * wob) * smooth(U / end, 1 - np.clip(1.4 * q[-1, 3] / max(1e-6, np.linalg.norm(np.diff(q[:, :3], axis=0), axis=1).sum()), .07, .4), 1.))[..., None]
        P = C + X[:, None] * (np.cos(A) * R)[..., None] + Y[:, None] * (np.sin(A) * R)[..., None]; n, m_ = P.shape[:2]; i = np.arange(n - 1)[:, None] * m_; j = np.arange(m_)[None]; j1 = (j + 1) % m_; f = np.concatenate([np.stack([i + j, i + j1, i + m_ + j1], -1).reshape(-1, 3), np.stack([i + j, i + m_ + j1, i + m_ + j], -1).reshape(-1, 3)]); w = P.reshape(-1, 3); L = (n - 1) * m_; tip = P[-1].mean(0) - (T[-1] * q[-1, 3] * .22 if broken else -T[-1] * q[-1, 3]); w = np.concatenate([w, P[0].mean(0)[None], tip[None]]); j = np.arange(m_); f = np.concatenate([f, np.stack([np.full(m_, len(w) - 2), (j + 1) % m_, j], 1), np.stack([np.full(m_, len(w) - 1), L + j, L + (j + 1) % m_], 1)]); return w, f, np.concatenate([U.ravel(), [0, end]]), np.concatenate([(wear * (1 - .0)).ravel(), [0, 1. if broken else 0]])
    v, f, _, _ = surf(along, sides); hv, hf, u, w = surf(along * 6, sides * 5); return (*outward(v, f), *outward(hv, hf), u, w)
def horn_piece(name, h, mat, bone, dense=1.1):
    v, f, hv, hf, u, w = h; return Piece(name, v, f, mat, bone, (hv, hf), dense, dict(grown=u, worn=w))
def hornskin(root='2b231c', mid='6d5a43', tip='a8977a', dirt='1a1511', stain=None):
    root, mid, tip, dirt = (srgb(x) for x in (root, mid, tip, dirt))
    def f(m):
        P = m['P']; u, w = m['grown'], m['worn']; n, fb = fbm(P * 24, 4, 2), fbm(P * (260, 260, 90), 3, 4); e, p = mats.edge(m, .03, .5), mats.pit(m, .02, .4); c = mix(root, mid, smooth(u + n * .16, .02, .45)); c = mix(c, tip, np.clip(smooth(u + n * .12, .55, 1.) * .8 + e * .35 + w * .30, 0, .9)); c = mix(c, dirt, np.clip(p * .85 + mats.grime(m, .55) + smooth(fbm(P * 9, 3, 7), .1, .5) * .3, 0, .9)); c = c * (1 + .22 * fb + .12 * n)[:, None]
        if stain is not None: c = mix(c, srgb(stain), smooth(fbm(P * (14, 14, 5), 3, 9), .0, .4) * .4)
        return dict(col=c, rough=np.clip(.70 - .22 * w - .12 * e + .12 * n + .1 * p, .25, .95), H=.0007 * fb * (1 - w * .6) + .0008 * n)
    return f


# ---- Crystal -------------------------------------------------------------------------------------------------------------------------------
def solid(N, D, at, chamfer=0., rough=None):
    # The body that a set of planes leaves (n . p < d, from `at`), its edges broken by narrow facets; every face shaded flat. -> v, f, n
    from scipy.spatial import HalfspaceIntersection, ConvexHull
    N, D = np.asarray(N, float), np.asarray(D, float)
    def hull(N, D): h = HalfspaceIntersection(np.c_[N, -D], np.zeros(3)); return h.intersections, h.dual_facets
    X, F = hull(N, D)
    if chamfer:
        E = {}
        for i, q in enumerate(F):
            for a in range(len(q)):
                for b in range(a): k = (min(q[a], q[b]), max(q[a], q[b])); E.setdefault(k, []).append(i)
        ex = [(unit(N[a] + N[b]), max(X[i] @ unit(N[a] + N[b]) for i in t)) for (a, b), t in E.items() if len(t) >= 2 and np.linalg.norm(N[a] + N[b]) > .3 and np.ptp(X[t], 0).max() > chamfer]
        if ex: N = np.vstack([N, [e[0] for e in ex]]); D = np.append(D, [e[1] - chamfer for e in ex]); X, F = hull(N, D)
    v, f, nn = [], [], []; o = 0; S = [[] for _ in N]
    for i, q in enumerate(F): [S[j].append(i) for j in q]
    for j, t in enumerate(S):
        p = X[t]; 
        if len(t) < 3: continue
        p = p[np.unique(np.round(p, 6), axis=0, return_index=True)[1]]
        if len(p) < 3: continue
        c = p.mean(0); a = unit(p[0] - c); b = np.cross(N[j], a); p = p[np.argsort(np.arctan2((p - c) @ b, (p - c) @ a))]; m = len(p); v.append(p); nn.append(np.tile(N[j], (m, 1))); f += [(o, o + k, o + k + 1) for k in range(1, m - 1)]; o += m
    return np.concatenate(v).astype(np.float32) + np.asarray(at, np.float32), np.array(f, np.int32), np.concatenate(nn).astype(np.float32)
def shard(at, d, l, w, seed=0, end=None, chamfer=None, sink=.3, flat=None):
    # One crystal: six sides of uneven width, the thickness changing a little; it ends in a leaning point, a chisel, or a break. at: its foot; sink: how much of it is in the bed.
    r = np.random.default_rng(int(seed) + 900); d = unit(d); x = unit(np.cross(d, r.normal(size=3))); y = np.cross(d, x); flat = r.uniform(.72, 1.) if flat is None else flat; end = end or r.choice(['point', 'point', 'chisel', 'broken', 'broken']); c = np.asarray(at, float) + d * l * .3; N, D = [], []; a = np.arange(6) * pi / 3 + r.uniform(-.13, .13, 6); taper = r.uniform(.0, .07)
    for i, t in enumerate(a): n = unit(x * cos(t) + y * sin(t) * 1. + d * (taper + r.uniform(-.015, .03))); N.append(n); D.append(w * r.uniform(.78, 1.08) * (flat if i % 3 == 0 else 1))
    top = l * .7
    if end == 'broken':
        for _ in range(r.integers(1, 4)): n = unit(d + (x * r.uniform(-1, 1) + y * r.uniform(-1, 1)) * .75); N.append(n); D.append(top * r.uniform(.72, .95) * (n @ d))
    else:
        s = r.uniform(.85, 1.5); m = [0, 2, 4] if end == 'point' else [0, 3]; k = r.integers(6)
        for i in range(6): big = 1. if (i % 3 == 0 if end == 'chisel' else i % 2 == 0) else r.uniform(1.06, 1.35); t = a[(i + k) % 6]; n = unit(d + (x * cos(t) + y * sin(t)) * s * r.uniform(.9, 1.1)); N.append(n); D.append((top * r.uniform(.94, 1.)) * (n @ d) * big)
    N.append(-d); D.append(l * (.3 + sink)); return solid(N, D, c, (w * .07 if chamfer is None else chamfer))
def flat_piece(name, ms, mat, bone, dense=1., carry=None):
    # Made of faces each shaded flat. carry: name -> one array for each of ms.
    v, f, n, o = [], [], [], 0
    for q in ms: v.append(q[0]); f.append(q[1] + o); n.append(q[2]); o += len(q[0])
    v, f, n = np.concatenate(v), np.concatenate(f), np.concatenate(n); g = np.cross(v[f[:, 1]] - v[f[:, 0]], v[f[:, 2]] - v[f[:, 0]]); bad = (g * n[f[:, 0]]).sum(1) < 0; f[bad] = f[bad][:, ::-1]; p = Piece(name, v, f, mat, bone, (v, f), dense, {k: np.concatenate(x) for k, x in (carry or {}).items()}); p.n = n; p.hn = n; return p
def crust(at, out, wide, n, seed, l=(.02, .06), w=(.007, .016), up=(0, 0, 0), on=None, hole=0.):
    # A bed of small ones round something larger: shorter and flatter toward its rim. on(points) -> places on the surface, their outward way. -> shards with their feet
    r = np.random.default_rng(seed); out = unit(out); x = unit(np.cross(out, (0.1, 1, .2))); y = np.cross(out, x); wd = np.broadcast_to(wide, 2); ms = []
    for i in range(n):
        a = r.uniform(0, 2 * pi); k = hole + (1 - hole) * sqrt(r.random()); p = np.asarray(at, float) + (x * cos(a) * wd[0] + y * sin(a) * wd[1]) * k; g = out
        if on is not None: q, nn = on(p[None]); p, g = q[0], nn[0]
        z = 1 - .55 * k; ms.append((shard(p, unit(g + (x * cos(a) + y * sin(a)) * .55 * k + r.normal(0, .22, 3) + np.asarray(up)), r.uniform(*l) * z * 1.3, r.uniform(*w) * (.6 + .6 * z), seed * 31 + i, sink=.35, chamfer=0), p))
    return ms


def tops(ms, feet):
    # For each of these crystals how far up it every corner is (0 its foot, 1 its end), and a number of its own. feet: (place, direction, length)
    g, k = [], []
    for i, (q, (at, d, l)) in enumerate(zip(ms, feet)): g.append((((q[0] - np.asarray(at, np.float32)) @ unit(d).astype(np.float32)) / l).astype(np.float32)); k.append(np.full(len(q[0]), (i * .6180339 + .13) % 1, np.float32))
    return dict(grown=g, own=k)
def clump(name, S, mat, bone, dense=1., chamfer=None):
    # S: rows of (foot, direction, length, width, seed, end) -> one piece, every face flat.
    ms = [shard(at, d, l, w, sd, e, chamfer) for at, d, l, w, sd, e in S]; return flat_piece(name, ms, mat, bone, dense, tops(ms, [(s[0], s[1], s[2]) for s in S]))
def lump(at, half, A, n, seed):
    # The dark body of a growth, that the crystals stand on: many faces, no two alike.
    r = np.random.default_rng(seed); N = unit(r.normal(size=(n, 3))) if False else np.stack([unit(x) for x in r.normal(size=(n, 3))]); N = np.vstack([N, np.eye(3), -np.eye(3)]); D = 1 / np.sqrt(((N / 1.) ** 2 / 1.).sum(1)) * r.uniform(.82, 1.08, len(N)); h = np.asarray(half, float); M = N / h; L = np.linalg.norm(M, axis=1); v, f, nn = solid((M / L[:, None]) @ np.asarray(A), D / L, at, h.min() * .03); return v, f, nn
def burst(R, n, push, seed, tip=9., spread=.55, away=(0, 0, 0), seeds=None):
    # A stone driven apart from within: cut into n by planes between places in it, each part gone outward and tipped. Fit it to its neighbours first.
    g = np.random.default_rng(seed); P = None
    for _ in range(60):          # places well apart
        q = g.uniform(-1, 1, (n, 3)); q /= np.maximum(1, np.linalg.norm(q, axis=1))[:, None] * 1.; m = min((np.linalg.norm(q[i] - q[j]) for i in range(n) for j in range(i)), default=1)
        if P is None or m > P[0]: P = (m, q)
    P = R.c + (P[1] * R.half * spread) @ R.A if seeds is None else R.c + (np.asarray(seeds, float) * R.half) @ R.A; out = []; R.parts = P
    for i in range(n):
        r = object.__new__(Rock); r.__dict__.update(R.__dict__); N, D, F = [R.N], [R.D], [R.F]
        for j in range(n):
            if j != i: m = unit(P[j] - P[i]); N.append(m[None]); D.append([m @ (P[i] + P[j]) / 2 - .002]); F.append([.9])
        N, D = np.concatenate(N), np.concatenate(D); o = unit(P[i] - R.c + np.asarray(away, float)); s = o * push * g.uniform(.75, 1.25); Q = axis_(np.cross(o, g.normal(size=3)), radians(g.uniform(.4, 1.) * tip)); M = N @ Q.T; r.D = D - N @ P[i] + M @ (P[i] + s); r.N = M; r.F = np.concatenate(F); r.c = P[i] + s; r.A = R.A @ Q.T; r.seed = R.seed + 31 * (i + 1); r.cracks = 0; r.flakes = max(3, R.flakes // 2); r.tris = int(R.tris * 1.7 / n); r.split = None; r.bed = None if R.bed is None else Q @ R.bed; r.V_ = None; r.free = len(r.N); out.append(r)
    return out
def seams(R, n, seed):
    # Places along the breaks of a burst stone, where they come to its surface, and the way out there.
    g = np.random.default_rng(seed); P = R.parts; out = []
    for _ in range(n * 30):
        if len(out) >= n: break
        i, j = g.choice(len(P), 2, False); m = unit(P[j] - P[i]); c = (P[i] + P[j]) / 2; t = g.normal(size=3); t = unit(t - m * (t @ m)); a = R.N @ t; b = R.D - R.N @ c; k = np.where(a > 1e-6, b / np.maximum(a, 1e-6), 9e9); w = int(k.argmin()); q = c + t * k[w]
        if (b < 0).any() or np.linalg.norm(q - P, axis=1).min() < np.linalg.norm(q - P[i]) - 1e-4 or w >= R.free: continue
        out.append((q, unit(R.N[w] + .6 * t), t))
    return out
def axis_(d, a):
    d = unit(d); K = np.array([[0, -d[2], d[1]], [d[2], 0, -d[0]], [-d[1], d[0], 0]]); return np.eye(3) + sin(a) * K + (1 - cos(a)) * K @ K
def glass(deep, body, tip, light, power=.35, reach=.30, frost=.5, clear=.5, rough=.16, scum=None, band=0.):
    # Mineral, not a lamp: dark where it is thick, pale where it thins, clouded planes and flaws within, its edges bruised; what light it has is at its foot.
    deep, body, tip, light = (srgb(x) for x in (deep, body, tip, light)); scum = None if scum is None else srgb(scum)
    def f(m):
        P, N = m['P'], m['N']; u = m['grown']; o = m['own']; n, fine = fbm(P * 11, 4, 3), fbm(P * 90, 3, 5); k = np.modf(np.abs(np.sin(np.round(N * 4.1) @ np.array([12.9, 78.2, 37.7], np.float32) + o * 9)) * 437.5)[0]
        c = mix(deep, body, np.clip(smooth(u + .35 * n, .0, .85) * .8 + (k - .5) * .45 * clear + (o - .5) * .35, 0, 1)); c = mix(c, tip, np.clip(smooth(u + .3 * n + .25 * (o - .5), .55, 1.05) * .75, 0, 1))
        w = P + .03 * np.stack([fbm(P * 8, 2, i) for i in (21, 22, 23)], 1); fl = np.minimum(np.abs(np.modf(np.abs(w @ np.array([31., 17., 53.], np.float32)) * (1 + .0 * o))[0] - .5), np.abs(np.modf(np.abs(w @ np.array([-23., 47., 11.], np.float32)))[0] - .5)); veil = smooth(fl, .06, .0) * smooth(n, -.05, .25); c = mix(c, tip, veil * .38 * clear); milk = smooth(fbm(P * 5 + o[:, None] * 7, 3, 9), .05, .4) * (.35 + .4 * o); c = mix(c, mix(body, tip, .5), milk * .5)
        if band: c = c * (1 + band * np.sin(u * 40 + 3 * n))[:, None]
        e = mats.edge(m, .06, .6) * smooth(n + .4 * fine, -.3, .2); c = mix(c, tip, e * frost); g = smooth(u, .16, -.02) * np.clip(.7 + n, 0, 1); 
        if scum is not None: c = mix(c, scum, g * .8)
        li = np.clip(smooth(u, reach, .0) * (.55 + .9 * n), 0, 1) ** 1.5 * (.6 + .8 * k) * power; return dict(col=np.clip(c, .004, .55), rough=np.clip(rough + .25 * veil + .3 * e + .45 * milk * .6 + .5 * g * (scum is not None) + .06 * fine, .07, .9), H=.0007 * n + .0004 * fine + .0009 * np.sin(u * 60 + 5 * n) * smooth(np.abs(np.sin(u * 7 + o * 9)), .5, 1) * .6, glow=light[None] * li[:, None])
    return f


# ---- Iron ----------------------------------------------------------------------------------------------------------------------------------
def link(c, d, o, L=.05, W=.032, r=.011, n=14, sides=7, worn=.16):
    # A forged link: a flattened oval of round bar, thinner where the next one has worn it; d along the chain, o across it.
    d, o = unit(d), unit(o); p = []
    for t in np.arange(n) * 2 * pi / n: a, b = cos(t), sin(t); s = (abs(a) ** .72) * np.sign(a); p.append((*(np.asarray(c) + d * L * s * .98 + o * W * (abs(b) ** .80) * np.sign(b)), r * (1 - worn * abs(a) ** 6)))
    return swept(p, sides, np.cross(d, o), closed=True)
def links(pts, L=.05, W=.032, r=.011, side=(1, 0, 0), n=14, sides=7, seed=0, droop=0.):
    # A chain through these places: every other link stands across, none of them quite straight.
    g = np.random.default_rng(seed); q = curve(np.asarray(pts, float), 200); s = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(q, axis=0), axis=1))]); pitch = 2 * (L - r * 1.02); m = max(1, int(round(s[-1] / pitch))); out = []; t = (np.arange(m) + .5) / m * s[-1]; c = np.stack([np.interp(t, s, q[:, i]) for i in range(3)], 1); T = np.gradient(q, axis=0); T = np.stack([np.interp(t, s, T[:, i]) for i in range(3)], 1); o = None
    for i in range(m): d = unit(T[i]); b = np.asarray(side, float) if o is None else o; b = unit(b - d * (b @ d)); o = b; w = np.cross(d, b); x = b if i % 2 else w; x = unit(x + np.cross(d, x) * g.uniform(-.28, .28)); out.append(link(c[i], d, x, L * (s[-1] / m / pitch if m > 2 else 1), W, r, n, sides))
    return joined(*out)


# ---- What stone looks like -----------------------------------------------------------------------------------------------------------------
def stone(col, dark, light, fresh, warm=None, bed=.0, lichen=0., dust='8d8672', damp=.55, moss=None, runs=.4, tone=.22, speck=0., glow=None, pocks=.3, rough=.86, grain=1.):
    # Tone by the stone, colour by its layers, light along the worn edges, dark where air does not reach; dust lies on what is level, wet comes up from the floor.
    col, dark, light, fresh, dust = (srgb(x) for x in (col, dark, light, fresh, dust)); warm = srgb(warm) if warm is not None else col
    def f(m):
        P, N, ao = m['P'], m['N'], m['ao']; sd = m['seed']; r = np.random.default_rng(int(sd) * 7 + 3); t = r.uniform(-1, 1); b = unit(r.normal(size=3) * (.35, .35, 1.)); z = np.zeros(len(P), np.float32); fr, cr = m.get('fresh', z), m.get('crack', z)
        big, n, fine = fbm(P * 2.6 + sd, 3, 1), fbm(P * 13 + sd, 4, 2), fbm(P * 95, 3, 3); e = mats.edge(m, .10, .75) * smooth(n + .5 * fine, -.30, .15); hol = np.clip(1.08 - ao * 1.25, 0, 1)
        c = mix(col, dark, np.clip(.34 + .34 * big + .20 * n + .16 * fine, 0, 1)); c = mix(c, warm, np.clip(.5 * (t > .25) + .5 * big, 0, .6)); 
        if bed: h = P @ b.astype(np.float32) * 46 + 2.2 * big + .6 * n; c = c * (1 + bed * (.6 * np.sin(h) + .4 * np.sin(h * 2.7 + 1)) * (.5 + .5 * smooth(big, -.3, .3)))[:, None]
        c = c * (1 + tone * t + .07 * fine)[:, None]
        if speck: q = cells(P * 210, 4)[0]; c = mix(c, light, smooth(q, .20, .08) * speck); c = mix(c, dark * .5, smooth(cells(P * 170, 9)[0], .20, .08) * speck)
        c = mix(c, fresh, fr * np.clip(.62 + .3 * n, 0, .85)); gr = fbm(P * 260, 2, 6); c = c * (1 + .10 * gr)[:, None]; c = mix(c, light, e * (.46 + .3 * fine) * (1 - .5 * fr)); H = .0010 * n + (.00065 * fine + .0003 * gr) * grain
        if pocks: pk = smooth(cells(P * 58 + n[:, None] * .3, 8)[0], .26, .10) * smooth(big, .0, .35) * pocks; c = mix(c, dark * .6, pk * .6); H = H - .0016 * pk
        up = N[:, 2]; du = smooth(up + .25 * n, .35, .85) * np.clip(.55 + .6 * n + .3 * big, 0, 1) * smooth(P[:, 2], .2, .8); c = mix(c, dust, du * .55)
        if runs: ru = smooth(fbm(P * (46, 46, 2.2) + sd, 4, 12), .20, .36) * smooth(fbm(P * (7, 7, 1.2) + sd, 2, 13), .05, .3) * smooth(np.abs(up), .75, .25) * runs * smooth(big, -.2, .25); c = mix(c, light * (1.05, 1.03, .97), ru * .6)
        ro = rough + .06 * fine - .07 * e + .05 * du
        if lichen:
            q = P + .012 * np.stack([fbm(P * 40, 2, i) for i in (31, 32, 33)], 1); d1, d2 = cells(q * 12.5, 14); k = smooth(fbm(P * 1.9, 2, 15), .10, .30) * lichen; dk = smooth(d1 + .10 * fine, .40, .36) * smooth(k, .3, .5) * lichen * smooth(ao, .55, .85); rim = smooth(np.abs(d1 - .33), .05, .0) * dk; c = mix(c, mix(srgb('8b8f7c'), srgb('a19048'), smooth(fbm(P * 4.3, 2, 16), .02, .16)), dk * np.clip(.50 + .7 * fine, 0, .85)); c = mix(c, light, rim * .4); H = H + .0009 * dk * (1 + fine); ro = ro + .05 * dk
        if moss is not None: q = moss(m, n, fine); g = mix(srgb('48521f'), srgb('1b2410'), np.clip(.5 + .9 * fine + .4 * n, 0, 1)); c = mix(c, g, np.clip(q * 1.4, 0, .96)); H = H + .0045 * q * (1 + .7 * fine); ro = mix(ro, np.full_like(ro, .97), q)
        wet = smooth(P[:, 2] + .10 * big, .62, .05) * damp; c = c * (1 - .42 * wet)[:, None]; ro = ro - .20 * wet; md, mc = mats.mud(m, .20, '2e261d'); c = mix(c, mc, md * .75)
        c = mix(c, dark * .30, np.clip(hol * .75 + cr * .92 + mats.pit(m, .08, .7) * .35, 0, .95)); o = dict(col=np.clip(c, .012, .55), rough=np.clip(ro, .45, .98), H=H, glow=np.zeros_like(P))
        if glow is not None: glow(m, o)
        return o
    return f
def packed(col='1d1916', bit='4a453d'):
    # The core: earth and grit between the stones.
    col, bit = srgb(col), srgb(bit)
    def f(m): P = m['P']; a, b = cells(P * 34, 3); n = fbm(P * 40, 3, 2); s = smooth(b - a, .02, .2) * smooth(fbm(P * 11, 2, 5), -.1, .3); c = mix(col, bit, np.clip(s * .7 + n * .25, 0, 1)); c = mix(c, col * .4, mats.pit(m, .05, .6) * .7 + mats.grime(m, .3)); return dict(col=c, rough=.93, H=.0025 * s + .001 * n)
    return f
def iron(col='3a3735', rust='5a2f17', bright='8f8c86', much=.55, wet=0.):
    # Wrought iron that lay in the ground: black scale, rust from the seams outward and down, bare only where it rubs.
    col, rust, bright = srgb(col), srgb(rust), srgb(bright)
    def f(m):
        P = m['P']; n, big, fine = fbm(P * 42, 4, 2), fbm(P * 9, 3, 1), fbm(P * 170, 3, 4); e = mats.edge(m, .12, .8); r = np.clip(smooth(big * .8 + n * .7 + (1 - m['ao']) * 1.1 - .5 * e, .62 - much * .75, 1. - much * .55), 0, 1); c = mix(col, col * .45, np.clip(.4 + n, 0, 1)); c = mix(c, mix(rust, rust * .35, np.clip(.45 + n * 1.2 + fine * .4, 0, 1)), r * .92); b = e * (1 - r * .8) * smooth(n, -.3, .2); c = mix(c, bright, b * .8); return dict(col=c, rough=np.clip(.58 + .30 * r - .26 * b + .1 * fine, .22, .97), metal=np.clip(1 - r * 1.2, 0, 1) * np.clip(.35 + b, 0, 1), H=r * (.0009 * fine + .0008 * n) + .0004 * n)
    return f
