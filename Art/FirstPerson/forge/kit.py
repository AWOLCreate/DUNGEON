"""What everything worn is built from. A part is a grid of points with thickness and rounded edges (sheet), a cord swept along a path (cord), a turned
piece (lathe) or a close glove (glove); every point carries its bones and its place on the part, so that the painter can work texel by texel."""
import os, ctypes, subprocess, time, math, numpy as np
from hand import *
_so = '/tmp/fpkit.so'
if not os.path.exists(_so) or os.path.getmtime(_so) < os.path.getmtime(HERE + '/kit.c'): subprocess.run(['gcc', '-O3', '-march=native', '-ffast-math', '-fopenmp', '-shared', '-fPIC', HERE + '/kit.c', '-o', _so, '-lm'], check=True)
C = ctypes.CDLL(_so); fp = lambda a: a.ctypes.data_as(ctypes.POINTER(ctypes.c_float)); ip = lambda a: a.ctypes.data_as(ctypes.POINTER(ctypes.c_int)); ln = ctypes.c_long
H = Hand(); R = H.rig; D2R = np.pi / 180
ATT = ['e', 'a', 'b', 'inn', 'fid', 'ft', 'fu', 'fv', 'pal', 'k', 'ea', 'eb']            # mm from the edge, along, across, 1 on the underside; digit, along it, round it (degrees), palm side; k: the part's own; mm from the ends and from the sides
ease = lambda x: smoothstep(0, 1, x)
bump = lambda x, c, w: np.exp(-((np.asarray(x, float) - c) / w) ** 2)
wrap = lambda a: (np.asarray(a, float) + 180) % 360 - 180

class Part:
    """grids: list of (P [i, j, 3], n, attribute array [i, j, 10], uv in mm [i, j, 2], weights [i, j, bones]); or a loose mesh"""
    def __init__(s, mat, name, grids=None, loose=None, paint=None, stack=None, weight=1.): s.mat, s.name, s.grids, s.loose, s.paint, s.stack, s.weight = mat, name, grids or [], loose, paint, stack, weight
def bind(W, P, base=None):
    sh = P.shape[:-1]; q = (P if base is None else base).reshape(-1, 3); n = len(R.names)
    if isinstance(W, str): w = np.zeros((len(q), n)); w[:, R.names.index(W)] = 1
    elif callable(W): w = W(q)
    elif W is None: w = H.weigh(q)
    else: w = np.broadcast_to(np.asarray(W, float), (len(q), n))
    return w.reshape(sh + (n,))
def one(P, W=None):
    """small things sit stiff on one place: the weights there"""
    return bind(W, np.atleast_2d(np.asarray(P, float).reshape(-1, 3).mean(0)))[0] if not isinstance(W, str) else W

def gnormals(P, closed):
    """area-weighted, over the quads that meet at each point"""
    Q = np.concatenate([P, P[:, :1]], 1) if closed else P; g = np.cross(Q[1:, 1:] - Q[:-1, :-1], Q[1:, :-1] - Q[:-1, 1:]); N = np.zeros_like(Q)
    for a in (0, 1):
        for b in (0, 1): N[a:a + g.shape[0], b:b + g.shape[1]] += g
    if closed: N[:, 0] += N[:, -1]; N = N[:, :-1]
    return nrm(N)
def ROUND(th): return [(th * .5 * math.sin(a * D2R), -th * .5 * (1 - math.cos(a * D2R))) for a in (45, 100, 165)]
def BEVEL(th, b=.45): return [(b * .6, -b * .25), (b, -b), (b, -th)]
def ROLL(r, th): return [(r + r * math.sin(a * D2R), r * .15 + r * math.cos(a * D2R)) for a in (-60, -10, 40, 90, 140, 190)] + [(0, -th)]
def lines(n, L=None, near=()):
    """0..1 in n steps, with extra lines the given millimetres in from both ends of a length L"""
    t = np.linspace(0, 1, n + 1)
    if L is None or not len(near): return t
    x = np.array(near) / L; m = x.max() * 1.25; t = t[(t <= 0) | (t >= 1) | ((t > m) & (t < 1 - m))]; return np.unique(np.concatenate([t, x, 1 - x]))
def around(n): return np.arange(n) / n

def sheet(S, u, v, mat, th=1.2, closed=False, rim=None, inner=3., W=None, h=None, name='sheet', paint=None, stack=None, k=0., weight=1., under=True, rim2=None):
    """S(U, V) -> points of the outer face; u runs along, v across (or round, closed). h(e, a, b, U, V): height worked into the face, mm. rim, rim2: the edge's profile (outward, up) at the ends and the sides."""
    U, Vv = np.meshgrid(np.asarray(u, float), np.asarray(v, float), indexing='ij'); P = np.asarray(S(U, Vv), float); ni, nj = P.shape[:2]; n = gnormals(P, closed); near = H.tree.query(P[ni // 2])[1]; sg = np.sign((n[ni // 2] * H.N[near]).sum()) or 1.; n = n * sg
    Q = np.concatenate([P, P[:, :1]], 1) if closed else P; lb = np.linalg.norm(np.diff(Q, axis=1), axis=2); cb = np.concatenate([np.zeros((ni, 1)), np.cumsum(lb, 1)], 1); wide = cb[:, -1:].copy(); la = np.linalg.norm(np.diff(P, axis=0), axis=2); ca = np.concatenate([np.zeros((1, nj)), np.cumsum(la, 0)], 0); ei = np.minimum(ca, ca[-1:] - ca); eb = np.full_like(ei, 99.) if closed else np.minimum(cb, wide - cb); e = np.minimum(ei, eb); b_ = cb[:, :nj] - wide / 2
    if h is not None: P = P + n * h(e, ca, b_, U, Vv)[..., None]; n = gnormals(P, closed) * sg
    w = bind(W, P); r1 = list(rim or ROUND(th)); r2 = list(rim2 or r1); r = max(len(r1), len(r2)); pad = lambda q: q + [q[-1]] * (r - len(q)); r1, r2 = pad(r1), pad(r2)
    if under: r1 = r1 + [(-inner, -th)]; r2 = r2 + [(-inner, -th)]; r += 1
    di = np.zeros_like(P); di[0] = P[0] - P[1]; di[-1] = P[-1] - P[-2]; dj = np.zeros_like(P)
    if not closed: dj[:, 0] = P[:, 0] - P[:, 1]; dj[:, -1] = P[:, -1] - P[:, -2]
    fl = lambda d: nrm(d - n * (d * n).sum(-1, keepdims=True)); di, dj = fl(di), fl(dj); I = np.arange(-r, ni + r); J = np.arange(nj) if closed else np.arange(-r, nj + r); Ic, Jc = np.clip(I, 0, ni - 1), np.clip(J, 0, nj - 1); ai = np.abs(I - Ic)[:, None]; aj = np.abs(J - Jc)[None]; s = np.maximum(ai, aj); ii, jj = np.meshgrid(Ic, Jc, indexing='ij'); R1 = np.array([(0, 0)] + r1); R2 = np.array([(0, 0)] + r2); m = np.where((ai >= aj)[..., None], R1[s], R2[s]); od = nrm(di[ii, jj] * ai[..., None] + dj[ii, jj] * aj[..., None]) * (s > 0)[..., None]; X = P[ii, jj] + od * m[..., :1] + n[ii, jj] * m[..., 1:]
    A_ = np.zeros(X.shape[:2] + (len(ATT),)); A_[..., 0] = np.where(s == 0, e[ii, jj], 0); A_[..., 1] = ca[ii, jj]; A_[..., 2] = b_[ii, jj]; A_[..., 3] = (s >= r - 1 if under else s > r) * 1.; A_[..., 4] = -1; A_[..., 9] = k; A_[..., 10] = np.where(s == 0, ei[ii, jj], 0); A_[..., 11] = np.where(s == 0, eb[ii, jj], np.where(aj > 0, 0, eb[ii, jj])); ww = w[ii, jj]
    return Part(mat, name, [_grid(X, A_, ww, closed, X[r + ni // 2], n[ni // 2] if closed else np.pad(n[ni // 2], ((r, r), (0, 0)), 'edge'))], paint=paint, stack=stack, weight=weight)
def thin(g, tol=.17, turn_=.13, soft=.06, far=7):
    """leaves out the lines of a grid that a straight line between their neighbours stands in for just as well: in place, in shading and in weight"""
    for ax in (0, 1):
        X, N, _, _, w = [np.moveaxis(q, ax, 0) for q in g]; n = len(X); keep = [0]; i = 0
        if n < 4: continue
        s = np.r_[0, np.cumsum(np.linalg.norm(np.diff(X, axis=0), axis=2).max(1))]
        while i < n - 1:
            best = i + 1
            for j in range(i + 2, min(i + far, n - 1) + 1):
                t = ((s[i + 1:j] - s[i]) / max(s[j] - s[i], 1e-9))[:, None, None]; f = lambda q: np.abs(q[i][None] * (1 - t) + q[j][None] * t - q[i + 1:j]).max()
                if s[j] - s[i] > 26 or f(X) > tol or f(N) > turn_ or f(w) > soft: break
                best = j
            i = best; keep.append(i)
        g = [np.take(q, keep, ax) for q in g]
    return g
def _grid(X, A_, w, closed, mid=None, out=None):
    N = gnormals(X, closed); k = len(X) // 2; o = out if out is not None else None
    if o is not None and (N[k] * o).sum() < 0: N = -N
    if closed: X, N, A_, w = [np.concatenate([q, q[:, :1]], 1) for q in (X, N, A_, w)]
    lb = np.linalg.norm(np.diff(X, axis=1), axis=2); cb = np.concatenate([np.zeros((len(X), 1)), np.cumsum(lb, 1)], 1); wide = cb[:, -1:]; cb = cb / np.maximum(wide, 1e-9) * np.where(closed, wide.mean(), wide); wide = cb[:, -1:]; dv = np.linalg.norm(np.diff(X, axis=0), axis=2); dv = np.sort(dv, 1)[:, dv.shape[1] // 4:].mean(1); uv = np.stack([cb - wide / 2, np.repeat(np.r_[0, np.cumsum(dv)][:, None], X.shape[1], 1)], -1); return [X, N, A_, uv, w]

def limb_ring(z0, z1, lift, soft=True, a0=0., span=360.):
    """round the limb: u from z0 to z1 (numbers, or functions of the angle), v round from a0. angle 0 is the back of the arm, 90 the little finger's side, 270 the thumb's. lift(z, angle), mm"""
    f = lambda q: q if callable(q) else (lambda a: np.full(np.shape(a), float(q))); z0, z1 = f(z0), f(z1); l = lift if callable(lift) else (lambda z, a: lift)
    def S(U, V): a = a0 + V * span; z = z0(a) * (1 - U) + z1(a) * U; return H.limb(z, a, l(z, a), soft)
    return S
def ring(z0, z1, lift, mat, th=1.4, nu=6, nv=40, soft=True, near=(1.6,), **k): L = abs(np.mean([(z1(q) if callable(z1) else z1) - (z0(q) if callable(z0) else z0) for q in (0., 90., 180., 270.)])); return sheet(limb_ring(z0, z1, lift, soft), lines(nu, L, near), around(nv), mat, th, True, **k)

def cord(P, r, mat, W=None, n=8, closed=False, flat=1., up=None, name='cord', paint=None, stack=None, stiff=False, weight=1., twist=0.):
    """A cord along points; r one number or one a point. flat: height over width; up: the way it is flat towards"""
    P = np.asarray(P, float); m = len(P); T = nrm(np.roll(P, -1, 0) - np.roll(P, 1, 0)) if closed else nrm(np.gradient(P, axis=0)); up = H.N[H.tree.query(P)[1]] if up is None else np.broadcast_to(np.asarray(up, float), P.shape); u = nrm(up - T * (up * T).sum(1, keepdims=True)); s = np.cross(T, u); r = np.broadcast_to(np.asarray(r, float), (m,)); a = np.arange(n) * 2 * np.pi / n; tw = np.arange(m)[:, None] * twist; c, z = np.cos(a[None] + tw), np.sin(a[None] + tw); X = P[:, None] + (s[:, None] * c[..., None] + u[:, None] * z[..., None] * flat) * r[:, None, None]; own = P[:, None].repeat(n, 1)
    if closed: X = np.concatenate([X, X[:1]], 0); own = np.concatenate([own, own[:1]], 0)
    else:
        caps = [(P[0] - T[0] * r[0] * f * flat + (X[0] - P[0]) * g)[None] for g, f in ((.05, .62), (.6, .45))]; capz = [(P[-1] + T[-1] * r[-1] * f * flat + (X[-1] - P[-1]) * g)[None] for g, f in ((.6, .45), (.05, .62))]; X = np.concatenate(caps + [X] + capz, 0); own = np.concatenate([own[:1]] * 2 + [own] + [own[-1:]] * 2, 0)
    L = np.r_[0, np.cumsum(np.linalg.norm(np.diff(own[:, 0], axis=0), axis=1))]; A_ = np.zeros(X.shape[:2] + (len(ATT),)); A_[..., 0] = 9; A_[..., 1] = L[:, None]; A_[..., 2] = (np.arange(n) / n * 360)[None]; A_[..., 4] = -1; W = one(P, W) if stiff else W; g = _grid(X, A_, bind(W, own), True)
    k = len(X) // 2; o = X[k] - own[k]
    if (g[1][k, :-1] * o).sum() < 0: g[1] = -g[1]
    if closed: N = nrm(g[1][0] + g[1][-1]); g[1][0] = g[1][-1] = N
    return Part(mat, name, [g], paint=paint, stack=stack, weight=weight)
def lathe(prof, at, n, mat, W=None, seg=14, name='lathe', stack=None, up=(0, 0, 1.), paint=None, sq=None, weight=1., facet=False):
    """A turned part standing on a point: (radius, height) from its foot up the way n. sq: radius factor for each angle (radians)"""
    n = nrm(n); up = np.asarray(up, float); a = nrm(np.cross(n, up if abs(nrm(up) @ n) < .95 else (1., 0, 0))); c = np.cross(n, a); q = np.arange(seg) * 2 * np.pi / seg; f = np.ones(seg) if sq is None else np.array([sq(x) for x in q]); at = np.asarray(at, float); X = np.array([at + n * h + (a * np.cos(q)[:, None] + c * np.sin(q)[:, None]) * (np.maximum(r, 1e-3) * f)[:, None] for r, h in prof]); A_ = np.zeros(X.shape[:2] + (len(ATT),)); s = np.r_[0, np.cumsum([math.dist(x, y) for x, y in zip(prof[:-1], prof[1:])])]; A_[..., 0] = 9; A_[..., 1] = s[:, None]; A_[..., 2] = (q / D2R)[None]; A_[..., 4] = -1; A_[..., 9] = np.array([p[0] for p in prof])[:, None]; w = bind(one(at, W), X); g = _grid(X, A_, w, True); k = 0
    if ((g[1][:, :-1] * (X - (at + n * (prof[0][1] - 1.)))).sum()) < 0: g[1] = -g[1]
    return Part(mat, name, [g], paint=paint, stack=stack, weight=weight, )
def rivet(at, n, r, mat, W=None, high=.5, stack='rivet', washer=False):
    p = [(r * 1.02, -.6), (r, .05), (r * .88, r * high * .52), (r * .52, r * high * .93), (0, r * high * 1.02)]
    if washer: p = [(r * 1.55, -.6), (r * 1.55, .12), (r * 1.42, .38), (r * 1.08, .42)] + [(a, b + .42) for a, b in p[1:]]
    return lathe(p, at, n, mat, W, 9, 'rivet', '%s%.1f%d' % (stack, r, washer))
def buckle(at, n, along, w, l, mat, W=None, r=1.25, tongue=True):
    """A forged D buckle lying on a strap: bowed frame, straight bar, a tongue that rests on the bow. along: the way the strap runs; w across it."""
    n = nrm(n); y = np.asarray(along, float); y = nrm(y - n * (y @ n)); x = np.cross(y, n); at = np.asarray(at, float); W = one(at, W); q = np.linspace(-np.pi / 2, np.pi / 2, 9); bow = [(np.sign(math.sin(t)) * abs(math.sin(t)) ** .55 * w / 2, abs(math.cos(t)) ** .8 * l * .62 - l * .12) for t in q]; loop = [(-w / 2, -l * .38)] + bow + [(w / 2, -l * .38)] + [(w * f, -l * .38) for f in (.25, 0, -.25)]; P = np.array([at + x * a + y * b + n * (.55 * r + .10 * w * (1 - (2 * a / w) ** 2) * .25) for a, b in loop]); P = _loop(P, 26); k = '%.0f_%.0f_%.1f' % (w, l, r)
    out = [cord(P, r, mat, W, 8, True, .82, n, 'buckle', stack='bk' + k)]
    if tongue: t = np.linspace(0, 1, 7); T = at + y * ((-.42 + t * 1.0) * l)[:, None] + n * (r * (.9 + 1.5 * np.sin(t * np.pi * .75)))[:, None]; out += [cord(T, r * np.array([.95, .85, .75, .7, .65, .6, .45]), mat, W, 7, False, .8, n, 'tongue', stack='tg' + k), cord(at - y * l * .40 + np.linspace(-1.9, 1.9, 4)[:, None] * x * r + n * r * .6, r * 1.45, mat, W, 8, False, 1., n, 'hinge', stack='hg' + k)]
    return out
def _loop(P, n): Q = catmull(np.vstack([P, P[:1]]), 8); L = np.r_[0, np.cumsum(np.linalg.norm(np.diff(Q, axis=0), axis=1))]; t = np.arange(n) / n * L[-1]; return np.stack([np.interp(t, L, Q[:, i]) for i in range(3)], 1)
def along(P, n): L = np.r_[0, np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))]; t = np.linspace(0, L[-1], n); return np.stack([np.interp(t, L, P[:, i]) for i in range(3)], 1)
def on(z, a, lift, soft=True):
    p = H.limb(np.array(z * 1.), np.array(a * 1.), lift, soft); q = H.limb(np.array(z * 1. + 1), np.array(a * 1.), lift, soft) - p; s = H.limb(np.array(z * 1.), np.array(a + 2.), lift, soft) - p; n = nrm(np.cross(q, s)); return p, n * np.sign(n @ (p * [1, 1, 0]))

# ---- the glove ---------------------------------------------------------------------------------------------------------------
_edge = {}
def glove(mat, lift, hem=-95., reach=None, fold=1., relax=6, least=.75, paint=None, name='glove', rim=1.3, stiff=None, cut=None):
    """The hand's own faces lifted off the skin. lift(N, pal, own, z): mm. reach: digit -> how far along it the glove goes (mm from the knuckle); None: closed fingertips. fold: how deep the leather creases."""
    V, F, N, W = H.V, H.F, H.N, H.W; own = H.own; kind = np.array([t[0] for t in H.tags]); att = np.zeros((len(V), len(ATT))); att[:, 0] = 99; att[:, 11] = 99; att[:, 4] = own; pal = smoothstep(.25, -.45, N @ R.back) * smoothstep(-24, 4, V[:, 2])
    for i, d in enumerate(DIG):
        m = own == i; T = H.arm.thumb if d == 'Thumb' else H.arm.fingers[d]; t, u, v = T.local(V[m]); att[m, 5] = t; att[m, 6] = np.degrees(np.arctan2(u, v)); att[m, 7] = v; pal[m] = smoothstep(.35, -.35, v / np.maximum(np.hypot(u, v), 1e-6))
    att[:, 8] = pal; att[:, 1] = V[:, 2]; att[:, 2] = V[:, 0]; ok = (V[:, 2] > hem - .5)
    if reach: 
        for i, d in enumerate(DIG): ok &= ~((own == i) & (att[:, 5] > reach[d]))
    keep = ok[F].all(1); 
    if cut is not None: keep &= ~cut(V[F].mean(1), N[F].mean(1), own[F].max(1), att[F].mean(1))
    lf = lift(N, pal, own, V[:, 2]) * np.ones(len(V)); X = V + N * lf[:, None]; j = np.zeros(len(V))
    if fold:        # the leather gathers where the hand bends: round the wrist, across each joint, in the crook of the thumb
        z = V[:, 2]; a = np.degrees(np.arctan2(V[:, 0], V[:, 1])); w = np.exp(-((z + 6) / 17) ** 2) * (own < 0); q = z + 4.5 * np.sin(a * D2R * 2 + .7) + 2.2 * np.sin(a * D2R * 5); j += w * (.95 * np.sin(q * .56) + .5 * np.sin(q * .93 + 1.3))
        for i, d in enumerate(DIG):
            T = H.arm.thumb if i == 0 else H.arm.fingers[d]; m = own == i; t = att[m, 5]
            for c in T.joints[1:3]: s = t - c; j[m] += np.exp(-(s / 6.5) ** 2) * .42 * np.cos(s * 1.25 + .5 * np.sin(att[m, 6] * D2R * 2)) * (.5 + .5 * pal[m])
        X = X + N * (fold * j)[:, None]
    e = edges(F[keep]); deg = np.maximum(np.bincount(e.ravel(), minlength=len(V)), 1).astype(float)[:, None]
    for it in range(relax):
        q = np.zeros_like(X); np.add.at(q, e[:, 0], X[e[:, 1]]); np.add.at(q, e[:, 1], X[e[:, 0]]); X = X + .34 * (q / deg - X); up = ((X - V) * N).sum(1); X = X + N * (np.maximum(least - up, 0) + np.minimum(lf + 1.6 - up, 0))[:, None]
    if fold: X = X + N * (fold * .55 * j)[:, None]; up = ((X - V) * N).sum(1); X = X + N * np.maximum(least - up, 0)[:, None]
    W = W.copy()
    if stiff is not None: a, b = [R.names.index(q) for q in ('WristHelp', 'Hand')]; t = smoothstep(stiff - 7, stiff + 4, V[:, 2]) * smoothstep(-.45, .05, N[:, 1]); mv = W[:, a] * t; W[:, a] -= mv; W[:, b] += mv
    f = F[keep]; NX = vnormals(X, f); s = (NX * N).sum(); NX = NX if s > 0 else -NX; isl = np.array([island(l) for l in H.lab])[keep]; parts = []
    # open ends are turned in
    E_ = np.vstack([f[:, [i, (i + 1) % 4]] for i in range(4)]); key = np.sort(E_, 1); _, inv, cnt = np.unique(key, axis=0, return_inverse=True, return_counts=True); bd = E_[cnt[inv.ravel()] == 1]; nx = {int(a): int(b) for a, b in bd}; seen = set()
    for st in list(nx):
        if st in seen: continue
        lp = [st]; seen.add(st); b = nx[st]
        while b != st and b in nx and b not in seen: lp.append(b); seen.add(b); b = nx[b]
        if len(lp) < 6: continue
        P = X[lp]; n = NX[lp]; t = nrm(np.roll(P, -1, 0) - np.roll(P, 1, 0)); o = np.cross(t, n); into = X[f[np.isin(f, lp).any(1)]].mean((0, 1)) - P.mean(0); o = o * (-1 if (o @ into).sum() > 0 else 1); att[:, 0] = np.minimum(att[:, 0], cKDTree(P).query(X)[0])
        rows = [(0, 0)] + ROUND(rim) + [(-3.5, -rim)]; Y = np.array([P + o * a + n * b for a, b in rows]); A_ = np.zeros(Y.shape[:2] + (len(ATT),)); A_[:] = att[lp][None]; A_[..., 0] = 0; A_[-1, :, 3] = 1; g = _grid(Y, A_, np.repeat(W[lp][None], len(rows), 0), True)
        if (g[1][0, :-1] * n).sum() < 0: g[1] = -g[1]
        g[1][0, :-1] = nrm(g[1][0, :-1] * .5 + n); g[1][0, -1] = g[1][0, 0]; NX[lp] = g[1][0, :-1]; parts.append(Part(mat, name + '_hem', [g], paint=paint))
    return [Part(mat, name, loose=dict(v=X, n=NX, f=f, uv=H.uv[keep], isl=isl, att=att, W=W), paint=paint)] + parts
def lifted(d, t, deg, g):
    """a point on the glove's own lift g over a digit"""
    return H.digit(d, t, deg, g)

def gem(at, n, up, w, l, hgt, mat, W, name='gem'):
    """a cut stone: a low wall, eight broad faces drawn up to a short ridge; every face flat"""
    n = nrm(n); y = np.asarray(up, float); y = nrm(y - n * (y @ n)); x = np.cross(y, n); at = np.asarray(at, float); W = one(at, W); q = [(-.5, -.28), (-.28, -.5), (.28, -.5), (.5, -.28), (.5, .28), (.28, .5), (-.28, .5), (-.5, .28)]; g = lambda s, h: [at + x * a * w * s + y * b * l * s + n * h for a, b in q]; A0, A1, A2 = g(1., -.5), g(1., hgt * .30), g(.62, hgt * .84); out = []
    def face(P, st):
        P = np.array(P).reshape(2, 2, 3); a = np.zeros((2, 2, len(ATT))); a[..., 0] = 9; a[..., 4] = -1; e1, e2 = P[1, 0] - P[0, 0], P[0, 1] - P[0, 0]; a[..., 9] = rnd_(st); gr = _grid(P, a, bind(W, P), False)
        if (gr[1][0, 0] @ (P.mean((0, 1)) - at + n * .2 * hgt)) < 0: gr[1] = -gr[1]
        gr[1][:] = nrm(gr[1].sum((0, 1))); out.append(Part(mat, name, [gr], stack='%s%d_%.0f' % (name, st, w)))
    for i in range(8): j = (i + 1) % 8; face([A0[i], A1[i], A0[j], A1[j]], i % 4); face([A1[i], A2[i], A1[j], A2[j]], 4 + i % 4)
    c = at + n * hgt
    for i in range(4): a, b = [(0, 3), (3, 4), (4, 7), (7, 0)][i]; face([A2[a], c, A2[b], c + (A2[b] - A2[a]) * 1e-3], 8 + i)
    face([A2[0], A2[1], A2[3], A2[2]], 12); face([A2[4], A2[5], A2[7], A2[6]], 12); return out
rnd_ = lambda s: (math.sin(s * 91.7) * 437.5) % 1
def bezel(at, n, up, w, l, mat, W, th=1.6, high=1.7):
    """the setting a stone sits in: a rolled collar and four claws"""
    n = nrm(n); y = np.asarray(up, float); y = nrm(y - n * (y @ n)); x = np.cross(y, n); at = np.asarray(at, float); W = one(at, W); t = np.arange(20) * 2 * np.pi / 20; f = lambda q: np.sign(q) * np.abs(q) ** .72; P = at + x * (f(np.cos(t)) * (w / 2 + th * .4))[:, None] + y * (f(np.sin(t)) * (l / 2 + th * .4))[:, None] + n * high * .45
    out = [cord(P, th, mat, W, 8, True, 1., n, 'bezel', stack='bz%.0f' % w), cord(P + (P - at - n * high * .45) * .16 - n * high * .35, th * .7, mat, W, 6, True, 1., n, 'bezel2', stack='bzz%.0f' % w)]
    for a, b in ((-1, -1), (1, -1), (1, 1), (-1, 1)): o = at + x * a * w * .40 + y * b * l * .40; d = nrm(x * a * w + y * b * l); out.append(cord(np.array([o + d * 1.9 + n * .4, o + d * 1.5 + n * high * 1.5, o - d * .6 + n * high * 2.1]), [1.15, .95, .6], mat, W, 6, False, 1., n + d, 'claw', stack='claw'))
    return out
