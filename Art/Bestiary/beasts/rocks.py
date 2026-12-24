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
    if np.ndim(k) == 0 and k <= 0: return np.maximum(a, b)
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
    def __init__(s, bone, at, half, axes=None, seed=0, q=1.18, corners=5, worn=.012, rough=1., bed=None, ledge=.007, rank=1., tag=None, mat='stone', tris=620, flakes=7, cracks=0, split=None, cut=(), carve=None, warp=.012, jitter=9, name=None, dense=1., planes=None, gap=1., keep=(), rest=1., hard=False, crisp=.8, split_=1.):
        s.bone, s.c, s.half, s.A, s.seed, s.q, s.worn, s.rough, s.rank, s.tag, s.mat, s.tris = bone, np.asarray(at, float), np.asarray(half, float), np.eye(3) if axes is None else np.asarray(axes, float), int(seed), q, worn, rough, rank, tag, mat, tris
        s.bed, s.ledge, s.flakes, s.cracks, s.split, s.cut, s.carve, s.warp, s.name, s.dense, s.gap, s.keep, s.rest, s.hard, s.crisp, s.split_, s.V_ = None if bed is None else unit(bed), ledge, flakes, cracks, split, list(cut), carve, warp, name, dense, gap, keep, rest, hard, crisp, split_, None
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
        M = np.array((-1, 1, 1.)); A = s.A * M; A[0] *= -1; r = Rock(bone or other(s.bone), s.c * M, s.half, A, s.seed + 137 if seed is None else seed, s.q, 5, s.worn, s.rough, None if s.bed is None else s.bed * M, s.ledge, s.rank, s.tag, s.mat, s.tris, s.flakes, s.cracks, None, s.cut, None, s.warp, name=s.name, dense=s.dense, gap=s.gap, crisp=s.crisp, split_=s.split_)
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
        # It splits along its layers: they are of all thicknesses, most flush, a few standing out or gone, and on the face they lie in a sheet of them has come away.
        k_ = s.worn * 2.2 * (1 - s.crisp + s.crisp * (.16 + 1.35 * smooth(fbm(Q * 2.4 + k, 2, 50), -.06, .26))); sheet_ = 0.
        if s.bed is not None:
            h = Q @ s.bed.astype(np.float32) - float(s.c @ s.bed) + .014 * lo[:, 0] + .002 * n1; rl = np.random.default_rng(5000 + s.seed); e_ = np.cumsum(np.r_[-1., rl.choice([.012, .02, .035, .06, .10], 60, p=[.2, .25, .25, .2, .1]) * rl.uniform(.8, 1.2, 60)]); o_ = np.where(rl.random(62) < .55, rl.uniform(-.12, .12, 62), rl.uniform(-1, .7, 62)); i_ = np.searchsorted(e_, h); lo_, hi_ = np.r_[-9, e_][i_], np.r_[e_, 9][i_]; ledge = o_[i_] + .9 * smooth(np.minimum(h - lo_, hi_ - h), .004, .0)
            w_ = fbm(Q * 3.1 + k, 2, 41) + .05 * n1; sheet_ = (smooth(w_, .04, .06) + .8 * smooth(w_, .20, .22)) * s.split_
        f = np.full(len(P), -9., np.float32); m1 = f.copy(); m2 = f.copy()
        for n, d, r in zip(s.N, s.D, s.F):
            x = (W @ n.astype(np.float32)) - d + r * (.0085 * n1 + .0035 * n2)
            if s.bed is not None: x = x + s.ledge * ledge * (1 - abs(n @ s.bed)) ** .5 * (.5 + r) + (s.ledge * 1.1 * sheet_ * r ** .3 if abs(n @ s.bed) > .75 else 0.)
            f = smax(f, x, k_); m2 = np.maximum(m2, np.minimum(m1, x)); m1 = np.maximum(m1, x)
        for c in s.cut: f = smax(f, c(W), s.worn)
        out = dict(fresh=np.zeros(len(P), np.float32), crack=np.zeros(len(P), np.float32))
        if s.split is not None: g = .006 - np.abs(u0); g = np.minimum(g, f + .10); f = np.maximum(f, g); out['crack'] = smooth(np.abs(u0), .020, .006)
        if s.carve is not None: g = s.carve(W, f); f = np.maximum(f, np.minimum(g, f + .03)); 
        s.edge = m1 - m2
        if not hasattr(s, 'balls'): s._strike(P, f, m1 - m2)
        for c, R, k_ in s.balls: x = R - np.linalg.norm(P - c.astype(np.float32), axis=1) + .0022 * n2 + .0016 * np.sin(np.linalg.norm(P - c * 1.0, axis=1) * 330) * 0; hit = x > f; out['fresh'] = np.where(hit & (x > -.01), 1., out['fresh']); f = smax(f, x, .003)
        for c, n, R in s.chips:
            q_ = P - c.astype(np.float32); h_ = q_ @ n.astype(np.float32); x = h_ + .0022 * n2 + .0016 * n1 - .022 * np.maximum((q_ * q_).sum(1) - h_ * h_, 0) / (R * R)          # a shallow shell, that runs out on every side: no wall to it
            x = np.minimum(x, .05); out['fresh'] = np.where((x > f) & (x > -.01), 1., out['fresh']); f = np.maximum(f, x)
        for p0, n0, d0, L, w, dp in s.lines:
            t = np.abs((P - p0) @ n0 + .020 * fbm(P * 7 + k, 3, 8) + .004 * n2); al = np.clip(1 - ((P - p0) @ d0) / L, 0, 1) * (((P - p0) @ d0) > -.6); w_ = w * al ** .6; g = np.minimum(w_ - t, f + dp * al); out['crack'] = np.maximum(out['crack'], smooth(t, w_ + .010, w_) * (al > .02)); f = np.maximum(f, np.where(al > .02, g, -1))
        for c in s.keep: f = np.minimum(f, c(P))          # what grew on it afterwards
        return (f.reshape(sh), {a: b.reshape(sh) for a, b in out.items()}) if all else f.reshape(sh)
    def _strike(s, P, f, gap):
        # Where flakes came off the edges, and where a crack starts.
        r = np.random.default_rng(3000 + s.seed); z = float(np.cbrt(s.half.prod())); s.balls = []; s.lines = list(getattr(s, 'rifts', ())); s.chips = list(getattr(s, 'knock', ())); on = np.flatnonzero((np.abs(f) < .008) & (gap < .016))
        if len(on) > 8:
            for i in r.choice(on, min(s.flakes, len(on)), False):
                p = P[i].astype(float); n = s.N[np.argsort(-(s.N @ p - s.D))[:2]].sum(0) if not s.cut else s._out(P, f, p); n = unit(n + r.normal(0, .25, 3)); R = z * r.uniform(.55, 1.5); d = min(.034, z * r.uniform(.035, .085)); s.balls.append((p + n * (R - d), R, 0))
            # Struck: a wedge gone out of the arris, shallow at one end and stopped by a step at the other, two or three together where the blow fell.
            for i in r.choice(on, min(int(np.ceil(s.flakes * .55 * s.crisp)), len(on)), False):
                p = P[i].astype(float); two = s.N[np.argsort(-(s.N @ p - s.D))[:2]]; n = unit(two.sum(0)) if not s.cut else s._out(P, f, p); t = np.cross(two[0], two[1]); 
                if np.linalg.norm(t) < .55 or s.cut: continue          # a true arris, not two faces that nearly agree
                t = unit(t)
                for j in range(r.integers(1, 4)): d = min(.030, z * r.uniform(.05, .14)); m = unit(n + t * r.choice([-1, 1]) * r.uniform(.12, .36) + r.normal(0, .06, 3)); o = P[on[int(np.linalg.norm(P[on] - (p + t * r.normal(0, z * .25)).astype(np.float32), axis=1).argmin())]].astype(float) if j else p; s.chips.append((o - m * d, m, z * r.uniform(.20, .40)))
        face = np.flatnonzero((np.abs(f) < .008) & (gap > .03)); start = on if len(on) > 8 else face
        for _ in range(s.cracks if len(start) else 0):
            p = P[r.choice(start)].astype(float); d = unit(s.c - p + r.normal(0, z * .3, 3)); n = unit(np.cross(d, unit(r.normal(size=3)))); s.lines.append((p, n, d, z * r.uniform(1.1, 2.0), r.uniform(.005, .008), z * .28))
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
def tatter(top, fall, long, seed=0, out=(0, -1, 0), cols=40, rows=13, folds=.018, thick=.005, rips=5, flare=.06, threads=26):
    # What is left of a hanging: gathered at the top, its folds opening as they go down. The hem is worn to a slow line, a corner of it gone; here and there
    # it has torn upward along a thread, a narrow slit with its edges hanging unevenly; and the threads that held the rest hang out of it.
    r = np.random.default_rng(seed); T = curve(np.asarray(top, float), cols); o = unit(out); x = np.linspace(-1, 1, cols); L = .86 + .16 * fbm(np.stack([x * 1.3, 0 * x, 0 * x], 1), 2, seed) + .035 * fbm(np.stack([x * 14, 0 * x, 0 * x + 5], 1), 2, seed) - .30 * smooth(x * r.choice([-1, 1]), .45, 1.)
    for i in range(rips):
        j = r.integers(2, cols - 2); dp = r.uniform(.15, .5); w = r.integers(3, 8); side = r.choice([-1, 1]); L[j] -= dp
        for k in range(1, w):
            if 0 <= j + side * k < cols: L[j + side * k] -= r.uniform(.0, .10) * (1 - k / w)
    L = np.clip(L, .25, 1.05) * long; ph, f1, f2 = r.uniform(0, 6), r.uniform(2.2, 3.2), r.uniform(4.6, 6.4); u = np.linspace(0, 1, rows)[:, None]; w = folds * (np.sin(x * f1 + ph) + .55 * np.sin(x * f2 + 2 * ph) + .3 * np.sin(x * 11 + ph))
    P = T[None] + np.asarray(fall, float) * (L[None] * u)[..., None] + (T[-1] - T[0]) * (x[None] * flare * u ** 1.3)[..., None] + o * ((w[None] * (.25 + .95 * u ** .8)) + .012 * np.sin(5 * u + x[None] * 2 + ph) * u)[..., None]; th = np.full((rows, cols), thick); th[-1] *= .3; ms = [orient(sheet(P, th))]; d = unit(fall)
    for i in range(threads): j = r.integers(0, cols); q = P[-1, j] - d * .012; l = r.uniform(.02, .11) * (1 + (r.random() < .15)); s_ = V(r.uniform(-.25, .25), r.uniform(-.1, .1), 0) * l; ms.append(orient(swept([(*q, .0022), (*(q + d * l * .5 + s_ * .3), .0019), (*(q + d * l + s_), .0008)], 3, (1, 0, 0))))
    return joined(*ms)
def pins(R, body, n, seed, bones=None, size=(.028, .055), mat='stone', tris=90, box=None, across=False, apart=.12):
    # The small stones a waller drives into his joints: found where two stones meet at the surface.
    r = np.random.default_rng(seed); out = []; P = []
    for i, a in enumerate(R):
        for b in R[i + 1:]:
            if (a.bone != b.bone and not across) or (bones and a.bone not in bones): continue
            for n_, d in zip(a.N[a.free:], a.D[a.free:]):
                k = [j for j, m in enumerate(b.N[b.free:]) if m @ n_ < -.9999 and abs(b.D[b.free + j] + d) < .04]
                if not k: continue
                for _ in range(6): t = unit(np.cross(n_, r.normal(size=3))); p = (a.c + b.c) / 2; p = p - n_ * (n_ @ p - d); q = p + t * np.linspace(0, .6, 40)[:, None]; v = np.maximum((q @ a.N.T - a.D).max(1), (q @ b.N.T - b.D).max(1)); e = np.flatnonzero(v > .012); P.append((q[max(0, e[0] - 1)] - t * .012, n_, t, a.bone)) if len(e) and e[0] > 0 else None
    r.shuffle(P)
    for i, (p, n_, t, b) in enumerate(P):
        if len(out) >= n: break
        if box is not None and not box(p): continue
        if any(np.linalg.norm(p - o.c) < apart for o in out): continue
        z = r.uniform(*size); out.append(Rock(b, p, (z * r.uniform(.9, 1.6), z * r.uniform(.7, 1.1), z * .62), ax(x=np.cross(n_, t), z=n_), seed * 50 + i, 1.4, 4, .006, 1., rank=.2, flakes=1, tris=tris, mat=mat, warp=.004, name='pin'))
    return out
def mortar(R, s, step=.012, r=.080, inset=.030, amp=.008, seed=5):
    # Earth driven into every joint: the stones as they are, broken edges and all, with what is between them filled up to a little under their faces.
    # s: a sculpt that fills the hollow middle. -> for the trunk and for each arm: a field, and the shares of the bones (each place goes with the stones it lies against)
    from scipy.ndimage import distance_transform_edt
    # Limbs are filled each for itself, and each with what it hangs on: a hand that rests by the thigh is not to be mortared to it.
    P0, P1 = np.min([q.reach()[0] for q in R], 0) - .15, np.max([q.reach()[1] for q in R], 0) + .15; d = np.ceil((P1 - P0) / step).astype(int) + 1
    KIN = dict(Arm='a', Elbow='f', Palm='f', Knuckle='f', Thumb='f', Thigh='t', Shin='s', Foot='s', Toe='s')
    def what(b): k = b.rstrip('0123456789'); return k[-1] + KIN[k[:-1]] if k[:-1] in KIN else '-'
    F = {}
    for q in R:
        w = what(q.bone); f1 = F.setdefault(w, np.full(d, 9., np.float32)); lo, hi = q.reach(); i0 = np.maximum(((lo - .11 - P0) / step).astype(int), 0); i1 = np.minimum(((hi + .11 - P0) / step).astype(int) + 2, d); X = np.stack(np.meshgrid(*[P0[k] + np.arange(i0[k], i1[k]) * step for k in range(3)], indexing='ij'), -1).astype(np.float32); at = tuple(slice(a, b) for a, b in zip(i0, i1)); f1[at] = np.minimum(f1[at], q.value(X))
    g = s.field(step, 0, (P0, P0 + (d - 1) * step)).g[:d[0], :d[1], :d[2]]; parts = [{'-'}] + [{'-', x + 'a'} for x in 'LR'] + [{'-', x + 't'} for x in 'LR'] + [{x + 'a', x + 'f'} for x in 'LR'] + [{x + 't', x + 's'} for x in 'LR']; r_ = {k[0] for k in F if k[-1] == 'a'}
    from scipy.ndimage import gaussian_filter
    # The earth of an arm and that of the trunk are two bodies that meet in the shoulder's joint and run a little into each other: a raised arm opens the joint and pulls no dough after it.
    C_ = {'-': np.full(d, 9., np.float32), **{x: np.full(d, 9., np.float32) for x in r_}}
    for G_ in parts:
        have = [F[k] for k in G_ if k in F]; rest = [F[k] for k in F if k not in G_]
        if not have: continue
        u = np.minimum.reduce(have); o = np.minimum.reduce(rest) if rest else np.full(d, 9., np.float32); u = np.minimum(u, np.where(u <= o, g, 9)); out = distance_transform_edt(np.pad(u < r, 1)).astype(np.float32)[1:-1, 1:-1, 1:-1] * step - .5 * step; e = r + inset - out; arm = [k[0] for k in G_ if k[-1] == 'a']
        if '-' in G_ and arm and arm[0] in r_: h = np.clip(F['-'] - F[arm[0] + 'a'], -.2, .2) / 2; C_['-'] = np.minimum(C_['-'], np.maximum(e, h - .014)); C_[arm[0]] = np.minimum(C_[arm[0]], np.maximum(e, -h - .014))
        else: w = arm[0] if arm else '-'; C_[w] = np.minimum(C_[w], e)
    res = []
    for w, c in C_.items():
        c = gaussian_filter(c, .8); G = Grid(c.astype(np.float32), P0.astype(np.float32), step); n = np.abs(c) < .04; P = G.points()[n]; a, b = cells(P * 26, seed); G.g[n] += amp * (np.clip(a, 0, .7) * 1.6 - .75) + .5 * amp * fbm(P * 30, 2, seed); names = sorted({q.bone for q in R if (what(q.bone) in (w + 'a', w + 'f')) or (w == '-' and what(q.bone)[-1] not in 'af')})
        def share(v, names=names):
            D = {k: np.full(len(v), 9., np.float32) for k in names}
            for q in R:
                if q.bone in D: lo, hi = q.reach(); D[q.bone] = np.minimum(D[q.bone], np.maximum(((v @ q.N.T.astype(np.float32)) - q.D.astype(np.float32)).max(1), np.maximum(lo - v, v - hi).max(1)).astype(np.float32))
            X = np.stack([D[k] for k in names]); near = X.argmin(0); kin = np.array([[any({what(i), what(j)} <= q for q in parts) for j in names] for i in names]); m = X.min(0); return {k: np.exp(-np.clip(D[k] - m, 0, 1) / .022) * kin[i][near] for i, k in enumerate(names)}
        res.append((w, G, share))
    return res
def buried(p, R, deep=.05):
    # Of what is packed between the stones only that is kept which is not deep inside one.
    c = p.v[p.f].mean(1); w = np.full(len(c), 9., np.float32)
    for q in R: w = np.minimum(w, ((c @ q.N.T) - q.D).max(1).astype(np.float32)) if not q.cut else w
    k = w > -deep; u, f = np.unique(p.f[k], return_inverse=True); p.hid = None if p.hid is None else p.hid[k]; p.v, p.n, p.f = p.v[u], p.n[u], f.reshape(-1, 3).astype(np.int32); return p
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
    s = Rock(bone, (a + b) / 2, (R, R, L / 2), A, seed, 1.02, planes=p, **{**dict(cut=(side,), warp=.004, worn=.006, rough=.6, flakes=6), **k}); s.F[:] = .5; return s
def block(bone, at, half, r=(0, 0, 0), seed=0, axes=None, **k):
    # A dressed stone out of a wall: square, its arrises gone soft, a corner or two knocked off.
    return Rock(bone, at, half, tilt(*r) if axes is None else axes, seed, **{**dict(q=1.0, corners=2, jitter=1.6, worn=.0045, rough=.32, warp=.003, flakes=9, mat='ashlar', crisp=.7), **k})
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
        c = curve(np.asarray(path, float), 240); u0 = np.linspace(0, 1, 240); u = np.linspace(0, end, ns) if ns > 100 else np.unique(np.clip(np.concatenate([np.concatenate([(at[1:-1] - .006), (at[1:-1] + .010)]) ** (1 / .85), [0, .012], end * np.array([.80, .86, .91, .95, .98, 1.])]), 0, end)); ns = len(u); q = np.stack([np.interp(u, u0, c[:, i]) for i in range(4)], 1); T, X, Y = frames(q[:, :3], up); a = np.arange(m) * 2 * pi / m; i = np.clip(np.searchsorted(at, u ** .85, 'right') - 1, 0, rings - 1); v = (u ** .85 - at[i]) / (at[i + 1] - at[i]); saw = (v ** 1.6 - .45) * big[i] * deep * (1 - .75 * u)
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
class Cut(tuple): pass          # a crystal's mesh, and with it the planes it was cut by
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
    N.append(-d); D.append(l * (.3 + sink)); o = Cut(solid(N, D, c, (w * .07 if chamfer is None else chamfer))); o.N, o.D, o.at, o.d, o.l, o.w, o.end, o.seed = np.array(N, np.float32), np.array([a_ + n_ @ c for a_, n_ in zip(D, N)], np.float32), np.asarray(at, np.float32), d.astype(np.float32), l, w, end, seed; return o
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
    ms = [shard(at, d, l, w, sd, e, chamfer) for at, d, l, w, sd, e in S]; return flat_piece(name, ms, knowing(mat, ms), bone, dense, tops(ms, [(s[0], s[1], s[2]) for s in S]))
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
def knowing(mat, ms):
    # The painter is told of each place which crystal it is on, how far from the nearest edge, and where it lies in that crystal's own measure.
    ms = [q for q in ms if isinstance(q, Cut)]
    if not ms: return mat
    def f(m):
        P = m['P'].astype(np.float32); n = len(P); who, best = np.zeros(n, np.int32), np.full(n, 9., np.float32); K = max(1, 4000000 // max(1, 12 * n))
        for i, q in enumerate(ms):
            near_ = np.flatnonzero((np.abs(P - (q.at + q.d * q.l * .4)) < q.l * .75 + q.w * 2).all(1))
            if len(near_): x = np.abs((P[near_] @ q.N.T - q.D).max(1)); k = x < best[near_]; best[near_[k]] = x[k]; who[near_[k]] = i
        u, edge_, wide, ends = np.zeros(n, np.float32), np.zeros(n, np.float32), np.ones(n, np.float32), np.zeros(n, np.float32); L = np.zeros((n, 3), np.float32); own, face = np.zeros(n, np.float32), np.zeros(n, np.float32)
        for i in np.unique(who):
            q = ms[i]; k = np.flatnonzero(who == i); x = q.D - P[k] @ q.N.T; o = np.argsort(x, 1); j = o[:, 0]; s_ = np.sqrt(np.clip(1 - (q.N[o[:, 0]] * q.N[o[:, 1]]).sum(1) ** 2, .05, 1)); edge_[k] = (x[np.arange(len(k)), o[:, 1]] - x[np.arange(len(k)), j]) / s_; z = (P[k] - q.at) @ q.d; u[k] = z / q.l; wide[k] = q.w; g = q.N[j] @ q.d; ends[k] = (g > .30) * (2. if q.end == 'broken' else 1.); a = unit(np.cross(q.d, (.31, .83, .46))).astype(np.float32); b = np.cross(q.d, a); r = P[k] - q.at; L[k] = np.stack([r @ a, r @ b, z], 1) / q.w; own[k] = (i * .6180339 + .13) % 1; face[k] = j
        return mat({**m, 'grown': u, 'own': own, 'rim': edge_, 'wide': wide, 'ends': ends, 'L': L, 'face': face, 'sure': np.ones(n, np.float32)})
    return f
def glass(deep, body, tip, light, power=.35, reach=.30, frost=.5, clear=.5, rough=.12, scum=None, band=0., clean=.75):
    # Clear mineral, painted so that it holds where nothing can be seen through it. Dark in the thick of it; bright along every edge, where it gathers what light there is; within,
    # two or three planes where it once broke and healed, each a fine line with a veil going off to one side of it; the far edges showing faintly through each
    # face; clouded with what it grew out of only at the foot, and there, if anywhere, it is lit.
    deep, body, tip, light = (srgb(x) for x in (deep, body, tip, light)); scum = None if scum is None else srgb(scum)
    def f(m):
        P, N = m['P'], m['N']; u = m['grown']; o = m['own']; n, fine = fbm(P * 11, 4, 3), fbm(P * 90, 3, 5)
        if 'sure' not in m:          # a lump, not a crystal: only its body
            e = mats.edge(m, .06, .6); li = np.clip(smooth(u, reach, .0) * (.55 + .9 * n), 0, 1) ** 1.5 * power; return dict(col=np.clip(mix(mix(deep, body, np.clip(.4 + n, 0, 1)), tip, e * .3 * frost), .003, .5), rough=np.clip(rough + .2 + .1 * n, .07, .9), H=.001 * n, glow=light[None] * li[:, None])
        L, w, rim, en, fc = m['L'], m['wide'], m['rim'], m['ends'], m['face']; k = np.modf(np.abs(np.sin(fc * 12.9898 + o * 78.233)) * 43758.5)[0]; h = lambda j: np.modf(np.abs(np.sin(o * 91.7 + j * 17.13)) * 9143.1)[0]
        c = mix(deep, body, np.clip(.10 + .42 * k + .5 * smooth(u, .25, 1.05) + .25 * (o - .5), 0, 1))          # every face takes the light in its own way
        veil, line = np.zeros(len(P), np.float32), np.zeros(len(P), np.float32); W = L + .10 * np.stack([fbm(L * .9 + o[:, None] * 31, 2, i) for i in (21, 22, 23)], 1)
        for j in range(3):
            a = 6.283 * h(j); t = .5 + 1.1 * h(j + 5); q = np.stack([np.cos(a), np.sin(a), np.full_like(a, t)], 1); q /= np.linalg.norm(q, axis=1, keepdims=True); top = L[:, 2] / np.maximum(u, .02); at = (.30 + .55 * h(j + 9)) * np.clip(top, 0, 30) * q[:, 2]; d = (W * q).sum(1) - at; on = (h(j + 14) < .80); line = np.maximum(line, smooth(np.abs(d), .035, .0) * on); veil = np.maximum(veil, np.exp(-np.clip(d, 0, 9) / (.16 + .3 * h(j + 20))) * (d > 0) * on * (.45 + .55 * h(j + 25)))
        along = np.arctan2(L[:, 1], L[:, 0]); back = np.abs(np.modf(np.abs(along + .55 + .25 * np.sin(L[:, 2] * .3 + o * 6) + 6.283) / 1.0472)[0] - .5); back = smooth(back, .055, .0) * (en < .5) * smooth(u, .15, .4)
        c = mix(c, mix(body, tip, .55), np.clip(veil * (.55 + .5 * n), 0, 1) * .62 * clear); c = mix(c, tip, line * .55 * clear); c = mix(c, mix(body, tip, .45), back * .42 * clear)
        px = np.maximum(.045 * w, .0014); e = smooth(rim, px * 1.6, px * .4); halo = smooth(rim, .30 * w, .0) ** 2; c = mix(c, mix(body, tip, .4), halo * .40); bright = mix(tip, np.full(3, .62, np.float32), .35); c = mix(c, bright, e * np.clip(.55 + .9 * n + .4 * fine, .15, 1) * (.45 + .55 * frost))
        br = (en > 1.5); fr = np.where(br, np.clip(.30 + .9 * np.sin(np.linalg.norm(L[:, :2] - .7, axis=1) * 9 + 3 * n) * .3 + .5 * n, 0, 1), 0); c = mix(c, tip, fr * .5)          # a break is shelled, not flat
        if band: c = c * (1 + band * np.sin(u * 40 + 3 * n))[:, None]
        foot = smooth(u + .10 * n, .26, .02); milk = foot * np.clip(.65 + n, 0, 1); c = mix(c, mix(body, tip, .30) if scum is None else mix(body, scum, .55), milk * .55)
        if scum is not None: c = mix(c, scum, smooth(u + .07 * n, .10, .0) * .7)
        li = np.clip(smooth(u, reach, .0) * (.35 + .5 * k + .9 * n + .6 * veil), 0, 1.3) ** 1.4 * power + .30 * power * (line + .5 * back) * smooth(u, .75, .1)
        return dict(col=np.clip(c, .003, .60), rough=np.clip(rough * .55 + .10 * veil * clear + .22 * e + .30 * fr + .45 * milk + .03 * fine, .06, .85), H=.0004 * n * br * 3 + .00025 * fine * milk + .00035 * np.sin(L[:, 2] * 14 + 3 * n) * smooth(np.sin(L[:, 2] * 1.7 + o * 9), .55, 1.) * (en < .5), glow=light[None] * li[:, None])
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
def stone(col, dark, light, fresh, warm=None, bed=.0, lichen=0., dust='7f7a6c', damp=.55, moss=None, runs=.4, tone=.22, speck=0., glow=None, pocks=.3, rough=.86, grain=1.):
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
        if runs:          # water has run over it in broad slow sheets: a dark tail under every ledge, chalk where it dried
            side = smooth(np.abs(up), .85, .35); w1 = fbm(P * (9, 9, .9) + sd, 3, 12) + .25 * n; w2 = fbm(P * (15, 15, 1.4) + sd, 3, 13); ru = smooth(w1, .10, .42) * side * runs; c = mix(c, dark * .75, ru * .50); ch = smooth(w2 + .4 * big, .26, .50) * side * runs; c = mix(c, light * (1.02, 1.0, .94), ch * .34)
        ro = rough + .06 * fine - .07 * e + .05 * du
        if lichen:
            # Crusts: a few as broad as a hand that have run into one another, their young along the rim, and specks where the next will be. Only where light and wet fall.
            q = P + .016 * np.stack([fbm(P * 16, 3, i) for i in (31, 32, 33)], 1); k = np.clip(smooth(fbm(P * 1.7 + sd * .3, 2, 15) + .10 * n, -.10, .26), 0, 1) * smooth(up + .30 * n, .22, .72) * smooth(ao, .45, .80) * smooth(P[:, 2], .25, .8) * lichen; lob = .10 * fbm(P * 60, 3, 17)
            a1, a2, a3 = cells(q * 5.2, 14)[0] + lob, cells(q * 13, 24)[0] + lob, cells(q * 36, 34)[0] + lob; f1, f2, f3 = .62 * k - a1, .52 * smooth(k, .15, .9) - a2, .42 * smooth(k, .05, .6) - a3; cr_ = np.maximum(np.maximum(smooth(f1, .0, .035), smooth(f2, .0, .05)), .85 * smooth(f3, .0, .07)); rim = np.maximum(smooth(np.abs(f1 - .03), .035, .0) * (f1 > 0), smooth(np.abs(f2 - .04), .04, .0) * (f2 > 0) * (f1 < 0)); kind = smooth(fbm(P * 3.1 + sd, 2, 16), .14, .20) * (f1 < .02)
            lc = mix(mix(srgb('7d8272'), srgb('9a9c88'), np.clip(.5 + 1.2 * fine + .5 * n, 0, 1)), srgb('8c7a3a'), kind * .8); lc = mix(lc, srgb('4d5247'), smooth(f1, .12, .34) * np.clip(.5 + n, 0, 1) * .7); c = mix(c, lc, cr_ * np.clip(.80 + .5 * fine, 0, .92)); c = mix(c, srgb('b4b5a4'), rim * .45); H = H + cr_ * (.0010 + .0012 * fine) + .0005 * rim; ro = ro + .06 * cr_
        if moss is not None: q = moss(m, n, fine); g = mix(srgb('48521f'), srgb('1b2410'), np.clip(.5 + .9 * fine + .4 * n, 0, 1)); c = mix(c, g, np.clip(q * 1.4, 0, .96)); H = H + .0045 * q * (1 + .7 * fine); ro = mix(ro, np.full_like(ro, .97), q)
        wet = smooth(P[:, 2] + .10 * big, .62, .05) * damp; c = c * (1 - .42 * wet)[:, None]; ro = ro - .20 * wet; md, mc = mats.mud(m, .20, '2e261d'); c = mix(c, mc, md * .75)
        c = mix(c, dark * .30, np.clip(hol * .75 + cr * .92 + mats.pit(m, .08, .7) * .35, 0, .95)); o = dict(col=np.clip(c, .012, .55), rough=np.clip(ro, .45, .98), H=H, glow=np.zeros_like(P))
        if glow is not None: glow(m, o)
        return o
    return f
def packed(col='2a231b', bit='5d564a', dust='6f6552', root='3d3023'):
    # Earth driven into the joints: damp and dark within, dry at the lip, grit and small stones in it, a hair of root here and there.
    col, bit, dust, root = srgb(col), srgb(bit), srgb(dust), srgb(root)
    def f(m):
        P, ao = m['P'], m['ao']; n, fine = fbm(P * 22, 4, 2), fbm(P * 130, 3, 5); a, b = cells(P * 30, 3); a2, b2 = cells(P * 78, 4); peb = smooth(b - a, .10, .22) * smooth(fbm(P * 9, 2, 5), -.12, .12); p2 = smooth(b2 - a2, .10, .24) * smooth(fbm(P * 17, 2, 6), .0, .2)
        c = mix(col, col * .45, np.clip(.4 + n, 0, 1)); c = mix(c, dust, np.clip(smooth(ao + .4 * n, .35, .85) * .55, 0, .7)); tone = np.clip(.5 + 1.6 * fbm(P * 12, 2, 8), 0, 1); c = mix(c, mix(bit * .55, bit * 1.15, tone), np.maximum(peb, .7 * p2) * .85); w = P + .02 * np.stack([fbm(P * 14, 2, i) for i in (71, 72, 73)], 1); r = smooth(np.abs(fbm(w * 11, 2, 74)), .018, .006) * smooth(fbm(P * 5, 2, 75), .02, .2); c = mix(c, root, r * .8); c = mix(c, col * .25, np.clip(1 - ao * 2.2, 0, 1) * .8)
        return dict(col=c * (1 + .14 * fine)[:, None], rough=.95 - .10 * peb, H=.0055 * peb + .0022 * p2 + .0016 * fine + .0030 * r)
    return f
def iron(col='3a3735', rust='5a2f17', bright='8f8c86', much=.55, wet=0.):
    # Wrought iron that lay in the ground: black scale, rust from the seams outward and down, bare only where it rubs.
    col, rust, bright = srgb(col), srgb(rust), srgb(bright)
    def f(m):
        P = m['P']; n, big, fine = fbm(P * 42, 4, 2), fbm(P * 9, 3, 1), fbm(P * 170, 3, 4); e = mats.edge(m, .12, .8); r = np.clip(smooth(big * .8 + n * .7 + (1 - m['ao']) * 1.1 - .5 * e, .62 - much * .75, 1. - much * .55), 0, 1); c = mix(col, col * .45, np.clip(.4 + n, 0, 1)); c = mix(c, mix(rust, rust * .35, np.clip(.45 + n * 1.2 + fine * .4, 0, 1)), r * .92); b = e * (1 - r * .8) * smooth(n, -.3, .2); c = mix(c, bright, b * .8); return dict(col=c, rough=np.clip(.58 + .30 * r - .26 * b + .1 * fine, .22, .97), metal=np.clip(1 - r * 1.2, 0, 1) * np.clip(.35 + b, 0, 1), H=r * (.0009 * fine + .0008 * n) + .0004 * n)
    return f
