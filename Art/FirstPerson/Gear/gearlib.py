"""What is worn on the first-person arms: the tools. Everything is authored on the RIGHT arm in armlib's own millimetres (wrist at the
origin, +z fingers, +y back of the hand, -x thumb side) and mirrored at the end.
  Base     the bare arm (mesh, weights, bones) and Cover, a clean radius round forearm and hand that nothing of the skin stands out of
  glove()  a close glove: the arm's own faces and weights, lifted off the skin and drawn smooth
  plate()  a sheet with thickness, rounded or rolled edges and an inner lip, on any surface S(t, b)
  cord(), stud(), buckle()   the small parts
  Piece    collects parts, packs one UV layout, paints the maps (paint.py) and writes FBX, textures and materials"""
import bpy, sys, os, math, hashlib, time
import numpy as np
from mathutils import Matrix, Vector, kdtree
HERE = os.path.dirname(os.path.abspath(__file__)); UP = os.path.dirname(HERE)
for p in (HERE, UP):
    if p not in sys.path: sys.path.insert(0, p)
import armlib
from armlib import nrm, smoothstep, gauss, pchip, cast, catmull, arm_dir, FN, FOREARM, THUMB_DIR, PSI
OUT = os.path.normpath(os.path.join(HERE, '..', '..', '..', 'Assets', 'Resources', 'FirstPerson', 'Gear'))
ease = lambda x: smoothstep(0, 1, x)
D2R = np.pi / 180

# ------------------------------------------------------------------ the arm underneath
def grey_dilate(R, kz, kt):
    out = R.copy()
    for i in range(-kz, kz + 1):
        for j in range(-kt, kt + 1):
            if (i / (kz + .5)) ** 2 + (j / (kt + .5)) ** 2 > 1: continue
            Q = np.roll(R, j, 1); Q = Q[np.clip(np.arange(len(R)) + i, 0, len(R) - 1)]
            out = np.maximum(out, Q)
    return out
def blur(R, kz, kt):
    g = lambda k: np.exp(-.5 * (np.arange(-k, k + 1) / max(k / 2, .3)) ** 2)
    w = g(kz); w /= w.sum(); S = sum(w[i + kz] * R[np.clip(np.arange(len(R)) + i, 0, len(R) - 1)] for i in range(-kz, kz + 1))
    w = g(kt); w /= w.sum(); return sum(w[j + kt] * np.roll(S, j, 1) for j in range(-kt, kt + 1))

class Base:
    def __init__(s):
        key = hashlib.md5(open(armlib.__file__, 'rb').read()).hexdigest()[:10] + 'c'
        cache = os.path.join(HERE, '_cache'); os.makedirs(cache, exist_ok=True); f = os.path.join(cache, key + '.npz')
        s.arm = armlib.Arm()
        if os.path.exists(f):
            z = np.load(f, allow_pickle=True); s.V, s.F, s.W, s.names, s.R = z['V'], z['F'], z['W'], list(z['names']), z['R']; s.lab = [tuple(x) for x in z['lab']]; s.tags = [tuple(x) for x in z['tags']]
        else:
            t0 = time.time(); s.V, s.F, s.tags, _ = armlib.build_calm(s.arm); s.lab = armlib.build_mesh.labels; s.names, s.W = armlib.weights(s.arm, s.V, s.tags)
            s.zz = np.arange(-540, 101, 4.); th = np.arange(96) * 2 * np.pi / 96; Z, T = np.meshgrid(s.zz, th, indexing='ij')
            o = np.stack([Z * 0, Z * 0, Z], -1).reshape(-1, 3); d = np.stack([np.sin(T), np.cos(T), Z * 0], -1).reshape(-1, 3)
            q = cast(lambda p: s.arm(p, 0), o, d, 0, 90, 46); s.R = np.linalg.norm(q - o, axis=1).reshape(Z.shape)
            arr = lambda L: np.array([tuple(x) + (None,) * (4 - len(x)) for x in L], object)
            np.savez(f, V=s.V, F=s.F, W=s.W, names=np.array(s.names, object), R=s.R, lab=arr(s.lab), tags=arr(s.tags)); print('arm built in %.0f s' % (time.time() - t0))
        s.zz = np.arange(-540, 101, 4.)
        s.B = armlib.bones(s.arm)
        s.kd = kdtree.KDTree(len(s.V))
        for i, v in enumerate(s.V): s.kd.insert(v, i)
        s.kd.balance()
        s.cover = {}
        s.N = vnormals(s.V, [tuple(f) for f in s.F]); c = s.V - np.stack([s.V[:, 0] * 0, s.V[:, 1] * 0, s.V[:, 2]], 1)
        m = s.V[:, 2] < -20
        s.flip = (s.N[m] * c[m]).sum() < 0
        if s.flip: s.N = -s.N
    def r(s, z, deg, smooth=(4, 5)):
        """radius of the limb about its axis at z and an angle from the back of the hand towards the little finger; never inside the skin"""
        if smooth not in s.cover: s.cover[smooth] = blur(grey_dilate(s.R, *smooth), *smooth) if smooth != (0, 0) else s.R
        T = s.cover[smooth]; z, deg = np.broadcast_arrays(np.asarray(z, float), np.asarray(deg, float))
        i = np.clip((z + 540) / 4, 0, len(T) - 1.001); j = (deg / 360 * 96) % 96
        i0 = i.astype(int); j0 = j.astype(int) % 96; a, b = i - i0, j - np.floor(j); j1 = (j0 + 1) % 96
        return (T[i0, j0] * (1 - a) + T[i0 + 1, j0] * a) * (1 - b) + (T[i0, j1] * (1 - a) + T[i0 + 1, j1] * a) * b
    def weigh(s, P, k=4):
        W = np.zeros((len(P), len(s.names)))
        for i, p in enumerate(P):
            q = s.kd.find_n(p, k); w = np.array([1 / (d + .5) for _, _, d in q]); w /= w.sum()
            for (_, j, _), x in zip(q, w): W[i] += x * s.W[j]
        return tidy(W)
def tidy(W):
    W = W.copy(); W[W < .004] = 0; o = np.argsort(-W, 1)[:, 4:]; np.put_along_axis(W, o, 0, 1); return W / W.sum(1, keepdims=True)

def vnormals(V, F):
    N = np.zeros_like(V)
    for k in (3, 4):
        f = np.array([q for q in F if len(q) == k], int)
        if not len(f): continue
        n = np.cross(V[f[:, 2]] - V[f[:, 0]], V[f[:, k - 1]] - V[f[:, 1]]) if k == 4 else np.cross(V[f[:, 1]] - V[f[:, 0]], V[f[:, 2]] - V[f[:, 0]])
        for i in range(k): np.add.at(N, f[:, i], n)
    return nrm(N)

class Part:
    """V mm, F faces, st: per face corner, mm on the unrolled sheet; E: mm from the nearest edge (negative on the inside)"""
    def __init__(s, V, F, st, W, mat, E=None, stack=None, paint=None, X=None, N=None, name=''):
        s.V, s.F, s.st, s.W, s.mat, s.stack, s.paint, s.X, s.N, s.name = np.asarray(V, float), F, st, W, mat, stack, paint, X or {}, N, name
        E = np.full(len(s.V), 99.) if E is None else np.asarray(E, float); s.E = np.repeat(E[:, None], 3, 1) if E.ndim == 1 else E
    def moved(s, R, t): s.V = s.V @ np.asarray(R).T + t; return s

# ------------------------------------------------------------------ sheets
def lines(n, L, e=()):
    """0..1 in n even steps, with extra lines the given millimetres in from both ends of a length L"""
    t = np.linspace(0, 1, n + 1); x = [q / L for q in e]; k = max(x) * 1.3 if x else 0
    t = t[(t <= 0) | (t >= 1) | ((t > k) & (t < 1 - k))]
    return np.unique(np.concatenate([t, x, [1 - q for q in x]]))

ROUND = lambda th: [(th / 2 * math.sin(a), -th / 2 + th / 2 * math.cos(a)) for a in (.9, math.pi / 2, math.pi - .9, math.pi)]
ROLL = lambda r, th: [(r * .8 + r * math.cos(a * D2R), r * .25 + r * math.sin(a * D2R)) for a in (120, 45, -30, -105)] + [(0, -th)]
LIP = lambda th: [(th * .42, -th * .22), (th * .42, -th * .85)]
CLOTH = lambda th: [(th * .35, -th * .25), (th * .35, -th * .75), (0, -th)]
def plate(S, t, b, mat, th=1.2, closed=False, rim=None, inner=(1, 1), W=None, bone=None, base=None, h=None, paint=None, stack=None, name='', flip=False):
    """S(T, B) -> points, centres. t runs along (0..1), b across (0..1) or round (closed; b must not repeat the first)."""
    t, b = np.asarray(t, float), np.asarray(b, float); T, Bm = np.meshgrid(t, b, indexing='ij'); P, C = S(T, Bm); na, nb = P.shape[:2]
    def diffs(P):
        da = np.gradient(P, axis=0)
        db = np.gradient(P, axis=1) if not closed else (np.roll(P, -1, 1) - np.roll(P, 1, 1)) / 2
        return da, db
    da, db = diffs(P); n = nrm(np.cross(da, db)); sg = 1 if (n * (P - C)).sum() > 0 else -1; n = n * sg
    if closed: Pc = np.concatenate([P, P[:, :1]], 1)
    else: Pc = P
    lb = np.linalg.norm(np.diff(Pc, axis=1), axis=2); Lb = np.concatenate([np.zeros((na, 1)), np.cumsum(lb, 1)], 1); La = np.concatenate([np.zeros((1, nb)), np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=2), 0)], 0)
    wide = Lb[:, -1:]; DA = np.minimum(La, La[-1:] - La); DB = np.full_like(DA, 99.) if closed else np.minimum(Lb, wide - Lb)[:, :nb]; D = DA
    D = np.minimum(DA, DB)
    if h is not None:
        P = P + n * h(D, T, Bm)[..., None]; da, db = diffs(P); n = nrm(np.cross(da, db)) * sg
    U = Lb - wide / 2; Vv = np.repeat(La.mean(1)[:, None], U.shape[1], 1)
    V = [P.reshape(-1, 3)]; E = [np.stack([D, DA, DB], -1).reshape(-1, 3)]; N = [n.reshape(-1, 3)]; nv = na * nb; F = []; st = []
    ix = lambda i, j: i * nb + (j % nb)
    for i in range(na - 1):
        for j in range(nb if closed else nb - 1):
            F.append((ix(i, j), ix(i, j + 1), ix(i + 1, j + 1), ix(i + 1, j))); st.append([(U[i, j], Vv[i, j]), (U[i, j + 1], Vv[i, j + 1]), (U[i + 1, j + 1], Vv[i + 1, j + 1]), (U[i + 1, j], Vv[i + 1, j])])
    prof = rim or ROUND(th)
    def border(loop, outs, uvd, ring, ks, prof=prof):
        """loop: grid (i, j) in order; outs: outward directions; uvd: outward on the sheet; ks: how many inner rows"""
        nonlocal nv
        m = len(loop); cyc = ring; last = [ix(i, j) for i, j in loop]; uv0 = np.array([(U[i, j], Vv[i, j]) for i, j in loop]); s = 0; prev = (0, 0); lastuv = uv0
        p0 = np.array([P[i, j % nb] for i, j in loop]); n0 = np.array([n[i, j % nb] for i, j in loop])
        rows = []
        for o, q in prof: rows.append(('r', p0 + outs * o + n0 * q, (o, q), 0))
        for k in range(1, ks + 1):
            L2 = [(min(max(i, k), na - 1 - k) if abs(uvd[x][1]) > .3 or not closed else i, j if closed else min(max(j, k), nb - 1 - k)) for x, (i, j) in enumerate(loop)]
            rows.append(('i', np.array([P[i, j % nb] - n[i, j % nb] * th for i, j in L2]), None, -np.array([D[i, j % nb] for i, j in L2]) - .01))
        if len(prof) < 1: return
        pp = p0
        for kind, Q, oq, e in rows:
            d = np.linalg.norm(Q - pp, axis=1); s = s + (d.mean() if kind == 'r' else d)
            uv = uv0 + uvd * (np.asarray(s)[..., None] if np.ndim(s) else s)
            V.append(Q); E.append(np.zeros((m, 3)) if kind == 'r' else np.repeat(np.asarray(e)[:, None], 3, 1)); N.append(None); idx = list(range(nv, nv + m)); nv += m
            for x in range(m if cyc else m - 1):
                y = (x + 1) % m
                if x + 1 == m and not cyc: break
                F.append((last[x], last[y], idx[y], idx[x])); st.append([tuple(lastuv[x]), tuple(lastuv[y]), tuple(uv[y]), tuple(uv[x])])
            last, lastuv, pp = idx, uv, Q
    ea, eb = nrm(da), nrm(db)
    if closed:
        for row, sd, k in ((0, -1, inner[0]), (na - 1, 1, inner[1])):
            loop = [(row, j) for j in range(nb + 1)]; outs = np.array([sd * ea[row, j % nb] for _, j in loop]); uvd = np.repeat([[0., sd]], nb + 1, 0)
            border(loop, outs, uvd, False, k, rim[row > 0] if isinstance(rim, tuple) else prof)
    else:
        loop = [(0, j) for j in range(nb)] + [(i, nb - 1) for i in range(1, na)] + [(na - 1, j) for j in range(nb - 2, -1, -1)] + [(i, 0) for i in range(na - 2, 0, -1)]
        outs = []; uvd = []
        for i, j in loop:
            o = np.zeros(3); q = np.zeros(2)
            if i == 0: o -= ea[i, j]; q[1] -= 1
            if i == na - 1: o += ea[i, j]; q[1] += 1
            if j == 0: o -= eb[i, j]; q[0] -= 1
            if j == nb - 1: o += eb[i, j]; q[0] += 1
            outs.append(nrm(o)); uvd.append(q / max(1e-9, np.linalg.norm(q)))
        border(loop, np.array(outs), np.array(uvd), True, inner[0])
    V = np.vstack(V); E = np.vstack(E)
    # weld the closed seam's double column and drop faces that closed up
    F, st, V, E = weld(V, F, st, E)
    if sg > 0: pass
    f = np.array([F[0]]); q = V[f[0]]; g = np.cross(q[2] - q[0], q[3] - q[1])
    if g @ n[0, 0] < 0: F = [x[::-1] for x in F]; st = [x[::-1] for x in st]
    if base is not None and W is None and bone is None: W = base.weigh(V)
    return Part(V, F, st, W if bone is None else bone, mat, E, stack, paint, name=name)

def weld(V, F, st, E, eps=1e-4):
    key = {}; m = np.zeros(len(V), int); keep = []
    for i, v in enumerate(np.round(V / eps).astype(np.int64)):
        k = tuple(v)
        if k not in key: key[k] = len(keep); keep.append(i)
        m[i] = key[k]
    F2 = []; s2 = []
    for f, s in zip(F, st):
        g = []; t = []
        for a, u in zip(f, s):
            if m[a] not in g: g.append(int(m[a])); t.append(u)
        if len(g) >= 3: F2.append(tuple(g)); s2.append(t)
    return F2, s2, V[keep], E[keep]

def ring_surface(base, z0, z1, lift, a0=0., span=360., smooth=(4, 5), sq=None):
    """Round the limb: t from z0 to z1 (numbers or functions of the angle in degrees), b round from a0. lift(z, deg) in mm."""
    f = lambda q: q if callable(q) else (lambda a, q=q: np.full(np.shape(a), float(q)))
    z0, z1 = f(z0), f(z1)
    def S(T, B):
        A = a0 + B * span; Z = z0(A) * (1 - T) + z1(A) * T; r = base.r(Z, A, smooth) + (lift(Z, A) if callable(lift) else lift)
        if sq: r = sq(Z, A, r)
        C = np.stack([Z * 0, Z * 0, Z], -1); return C + np.stack([np.sin(A * D2R), np.cos(A * D2R), Z * 0], -1) * r[..., None], C
    return S
def around(n): return np.arange(n) / n

# ------------------------------------------------------------------ small parts
def frames(P, up, closed):
    T = nrm(np.roll(P, -1, 0) - np.roll(P, 1, 0)) if closed else nrm(np.gradient(P, axis=0)); up = np.broadcast_to(np.asarray(up, float), P.shape)
    u = nrm(up - (up * T).sum(1, keepdims=True) * T); return T, u, np.cross(T, u)
def cord(P, r, mat, W, up=(0, 1, 0), n=8, closed=False, flat=1., stack=None, paint=None, name=''):
    """A round (or flattened) cord along points, ends closed. r: number or one per point."""
    P = np.asarray(P, float); m = len(P); T, u, s = frames(P, up, closed); r = np.broadcast_to(np.asarray(r, float), (m,)); a = np.arange(n) * 2 * np.pi / n
    V = (P[:, None] + (s[:, None] * np.cos(a)[None, :, None] + u[:, None] * np.sin(a)[None, :, None] * flat) * r[:, None, None]).reshape(-1, 3)
    L = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(np.vstack([P, P[:1]]) if closed else P, axis=0), axis=1))]); c = 2 * np.pi * r.mean(); F = []; st = []
    for i in range(m if closed else m - 1):
        for j in range(n):
            i1 = (i + 1) % m; j1 = (j + 1) % n; F.append((i * n + j, i * n + j1, i1 * n + j1, i1 * n + j)); st.append([(c * j / n, L[i]), (c * (j + 1) / n, L[i]), (c * (j + 1) / n, L[i + 1]), (c * j / n, L[i + 1])])
    V = list(V)
    if not closed:
        for e, i, sg in ((0, 0, -1), (1, m - 1, 1)):
            V.append(P[i] + T[i] * sg * r[i] * .55); k = len(V) - 1; y = L[-1] if e else 0
            for j in range(n):
                j1 = (j + 1) % n; q = (i * n + j, i * n + j1, k); w = [(c * j / n, y), (c * (j + 1) / n, y), (c * (j + .5) / n, y + sg * r[i])]; F.append(q if e else q[::-1]); st.append(w if e else w[::-1])
    V = np.array(V); f = F[0]; g = np.cross(V[f[2]] - V[f[0]], V[f[3]] - V[f[1]])
    if g @ (V[f[0]] - P[0]) < 0: F = [x[::-1] for x in F]; st = [x[::-1] for x in st]
    return Part(V, F, st, W, mat, None, stack, paint, name=name)
def lathe(prof, at, n, mat, W, seg=10, stack=None, name='', up=None):
    """A turned part on a point: (radius, height) along the outward direction n, closed at the top."""
    n = nrm(np.asarray(n, float)); a = nrm(np.cross(n, up if up is not None else ((0, 0, 1) if abs(n[2]) < .9 else (1, 0, 0)))); c = np.cross(n, a); V = []; F = []; st = []; k = 0; q = np.arange(seg) * 2 * np.pi / seg; s = 0; rows = []
    top = prof[-1][0] < 1e-6; body = prof[:-1] if top else prof; tot = sum(math.dist(x, y) for x, y in zip(prof[:-1], prof[1:])); d = tot
    for i, (r, h) in enumerate(body):
        if i: d -= math.dist(prof[i - 1], prof[i])
        V += list(np.asarray(at) + n * h + (a * np.cos(q)[:, None] + c * np.sin(q)[:, None]) * r); rows.append(np.stack([np.cos(q), np.sin(q)], 1) * max(d, .01))
    for i in range(len(body) - 1):
        for j in range(seg):
            j1 = (j + 1) % seg; F.append((i * seg + j, i * seg + j1, (i + 1) * seg + j1, (i + 1) * seg + j)); st.append([tuple(rows[i][j]), tuple(rows[i][j1]), tuple(rows[i + 1][j1]), tuple(rows[i + 1][j])])
    if top:
        V.append(np.asarray(at) + n * prof[-1][1]); k = len(V) - 1; i = len(body) - 1
        for j in range(seg): j1 = (j + 1) % seg; F.append((i * seg + j, i * seg + j1, k)); st.append([tuple(rows[i][j]), tuple(rows[i][j1]), (0., 0.)])
    V = np.array(V); f = F[-1]; g = np.cross(V[f[1]] - V[f[0]], V[f[2]] - V[f[0]])
    if g @ n < 0: F = [x[::-1] for x in F]; st = [x[::-1] for x in st]
    return Part(V, F, st, W, mat, None, stack or name or None, name=name)
def stud(at, n, r, mat, W, high=.55, seg=7, stack='stud'): return lathe([(r, -r * .1), (r * .8, r * high * .75), (0, r * high)], at, n, mat, W, seg, stack + '%.1f' % r)
def buckle(at, n, along, w, l, mat, W, r=1.15, stack='buckle'):
    """A square buckle with round corners and its tongue. along: the way the strap runs; w across the strap, l along it."""
    n, y = nrm(np.asarray(n, float)), None; y = nrm(np.asarray(along, float) - (np.asarray(along) @ n) * n); x = np.cross(y, n); c = min(w, l) * .22; P = []
    for sx, sy, a0 in ((1, 1, 0), (-1, 1, 90), (-1, -1, 180), (1, -1, 270)):
        for a in (0, 45, 90): q = (a0 + a) * D2R; P.append(np.asarray(at) + x * (sx * (w / 2 - c) + c * math.cos(q)) + y * (sy * (l / 2 - c) + c * math.sin(q)))
    k = '%s%.0f%.0f' % (stack, w, l)
    return [cord(np.array(P), r, mat, W, n, 6, True, stack=k), cord(np.array([np.asarray(at) - y * l * .5 + n * r * .9, np.asarray(at) + n * r * 1.5, np.asarray(at) + y * l * .56 + n * r * .9]), r * .72, mat, W, n, 6, stack=k + 't')]

# ------------------------------------------------------------------ the glove
def glove(base, mat, hem=-45, lift=None, lo=.7, hi=None, relax=14, th=1.3, keep=None, paint=None, name='glove', rim=None, inner=7., cut=None, coarse=True, hemmed=True, stiff=None):
    """The skin's own faces from the fingertips back to the ring at z = hem, lifted and drawn smooth between lo and hi off the skin."""
    B = base; V0 = B.V; lab = B.lab
    if keep is None: keep = lambda l: (l[0] != 'arm' or l[1] > hem + .1) and not (l[0] == 'cap' and l[1] == 'arm')
    fi = [i for i, l in enumerate(lab) if keep(l) and V0[B.F[i]][:, 2].mean() > -640]
    F = B.F[fi] if not B.flip else B.F[fi][:, ::-1]; L = [lab[i] for i in fi]
    if coarse:                  # fewer loops: a glove has no wrinkles or nails to model
        mp = loops_kept(B, hem)[F]; ok = [len(set(q)) == 4 for q in mp.tolist()]; F = mp[ok]; L = [l for l, k in zip(L, ok) if k]
    if cut is not None:         # what a plate always hides
        c_ = V0[F].mean(1); n_ = B.N[F].mean(1); ok = ~cut(c_, n_, L); F = F[ok]; L = [l for l, k in zip(L, ok) if k]
    used = np.unique(F); mp = np.full(len(V0), -1); mp[used] = np.arange(len(used)); F = mp[F]; V = V0[used]; N = B.N[used]; W = B.W[used]; tg = [B.tags[i] for i in used]
    pal = smoothstep(.15, -.45, N[:, 1]) * smoothstep(-25, 5, V[:, 2]); own = np.array([t[0] in ('finger', 'thumb') for t in tg]); dig = {n: i for i, n in enumerate(FN)}
    lf = np.full(len(V), 1.2) if lift is None else lift(V, N, pal, own)
    kn = np.zeros(len(V))         # over a bent joint the skin stands out furthest
    for i, t in enumerate(tg):
        if t[0] in ('finger', 'thumb'): T = B.arm.thumb if t[0] == 'thumb' else B.arm.fingers[FN[int(t[1])]]; kn[i] = max(math.exp(-((float(t[2]) - j) / 5.) ** 2) for j in T.joints[1:3]); kn[i] = max(kn[i], .9 * float(smoothstep(T.joints[3] - 8, T.joints[3] - 2, float(t[2]))))
        if t[0] in ('palm', 'arm') and abs(V[i, 2] + 8) < 40: kn[i] = 2.2 * math.exp(-((V[i, 2] + 8) / 16.) ** 2)
    lf = np.where(V[:, 2] < -30, np.minimum(lf, 1.25), lf) + .45 * kn * (1 - pal)     # close to the arm where a cuff goes over it
    lo = np.broadcast_to(lo, lf.shape) if not callable(lo) else lo(V, N, pal, own); hi_ = (lf + 1.6) * (1 - pal) + 1.45 * pal if hi is None else hi(V, N, pal, own)
    lo = lo + .5 * kn * (1 - pal)
    e = np.vstack([F[:, [i, (i + 1) % 4]] for i in range(4)]); es = np.sort(e, 1); ue, inv, cnt = np.unique(es, axis=0, return_inverse=True, return_counts=True); deg = np.bincount(ue.ravel(), minlength=len(V)).astype(float)
    bd = cnt[np.ravel(inv)] == 1; be = e[bd]; edge = np.zeros(len(V), bool); edge[be.ravel()] = True
    X = V + N * lf[:, None]
    def lap(X): S = np.zeros_like(X); np.add.at(S, ue[:, 0], X[ue[:, 1]]); np.add.at(S, ue[:, 1], X[ue[:, 0]]); return S / deg[:, None] - X
    tip = np.array([t[0] in ('finger', 'thumb') and False for t in tg])
    for it in range(relax):
        d = lap(X); X = X + np.where(edge, .0, .55)[:, None] * d
        if it % 3 == 2 or it >= relax - 2:
            f, g = B.arm.grad(X, 0); gn = nrm(g); X = X + gn * np.clip(np.maximum(lo - f, 0) - np.maximum(f - hi_, 0), -3, 3)[:, None]
    if stiff is not None:       # under a plate the glove goes with the hand as the plate does, not with the wrist's helper. The skin still bends with the helper: it stays under only because FirstPersonWorn.Cover pulls it in (3.2 mm)
        h, o = B.names.index('Hand'), [B.names.index(q) for q in ('WristHelp', 'ForearmTwist', 'LowerArm')]; t = smoothstep(stiff - 7, stiff + 4, V[:, 2]) * smoothstep(-.45, .05, N[:, 1]); W = W.copy(); mv = W[:, o] * t[:, None]; W[:, o] -= mv; W[:, h] += mv.sum(1)
    # islands: like the bare arm's
    import uvcut
    isl = [uvcut.island(l) if l[0] != 'arm' else ('back' if (l[2] <= 23 or l[2] >= 50) else 'palm') for l in L]
    st = unwrap(X, F, isl)
    XX = {}
    for k, nme in enumerate(FN + ['Thumb']):
        T = B.arm.thumb if nme == 'Thumb' else B.arm.fingers[nme]; t, u, v = T.local(V); m = np.array([(q[0] == 'thumb') if nme == 'Thumb' else (q[0] == 'finger' and q[1] == k) for q in tg])
        for a, q in (('ft', t), ('fu', u), ('fv', v)): XX.setdefault(a, np.full(len(V), -99.)); XX[a][m] = q[m]
        XX.setdefault('fid', np.full(len(V), -1.)); XX['fid'][m] = k
    XX['pal'] = pal; XX['z'] = V[:, 2]
    F = [tuple(int(x) for x in f) for f in F]; E = np.full(len(X), 99.)
    parts = []
    # the open end: turned under
    nx = {int(a): int(b) for a, b in be}; loops = []
    while nx:
        a = next(iter(nx)); lp = [a]; b = nx.pop(a)
        while b != a and b in nx: lp.append(b); b = nx.pop(b)
        loops.append(lp)
    NX = vnormals(X, F)
    if (NX * N).sum() < 0: NX = -NX
    print(name, 'open ends', [(len(l), round(float(X[l][:, 2].mean()), 1)) for l in loops])
    for lp in loops:
        if len(lp) < 8 or hemmed is None or (len(lp) == 52 and not hemmed): continue
        P = X[lp]; n = NX[lp]; tn = nrm(np.roll(P, -1, 0) - np.roll(P, 1, 0)); o = np.cross(tn, n); c = X[[x for f in F for x in f if set(f) & set(lp)]].mean(0) if False else None
        mid = P.mean(0); nb = X.mean(0) - mid; o = o * (-1 if (o * nb).sum() > 0 else 1); m = len(lp)
        L_ = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(np.vstack([P, P[:1]]), axis=0), axis=1))]); prof = rim or ROUND(th); rows = [(P + o * a + n * b, 0.) for a, b in prof] + [(P - o * inner - n * th, -inner)]
        Vr = [P]; Er = [np.full(m, .0)]; Fr = []; sr = []; y = 0; pq = P
        for k, (Q, e_) in enumerate(rows):
            Vr.append(Q); Er.append(np.full(m, e_ if e_ else 0.)); y1 = y + np.linalg.norm(Q - pq, axis=1).mean(); pq = Q
            for j in range(m): j1 = (j + 1) % m; Fr.append((k * m + j, k * m + j1, (k + 1) * m + j1, (k + 1) * m + j)); sr.append([(L_[j], y), (L_[j + 1], y), (L_[j + 1], y1), (L_[j], y1)])
            y = y1
        Vr = np.vstack(Vr); f = Fr[0]; g = np.cross(Vr[f[2]] - Vr[f[0]], Vr[f[3]] - Vr[f[1]])
        if g @ (n[0] * .3 + o[0]) < 0: Fr = [x[::-1] for x in Fr]; sr = [x[::-1] for x in sr]
        Nr = [n] + [None] * len(rows); r = Part(Vr, Fr, sr, np.vstack([W[lp]] * (len(rows) + 1)), mat, np.concatenate(Er), name=name + '_hem'); r.first = (m, n); parts.append(r)
        E = np.minimum(E, np.linalg.norm(X[:, None] - P[None, ::2], axis=2).min(1)) if len(X) < 9000 else E
    g = Part(X, F, st, W, mat, E, paint=paint, X=XX, name=name); return [g] + parts

def loops_kept(B, hem):
    mp = np.arange(len(B.V)); by = {}
    for i, t in enumerate(B.tags):
        if t[0] in ('finger', 'thumb', 'arm'): by.setdefault((t[0], t[1] if t[0] != 'thumb' and t[0] != 'arm' else 0), {}).setdefault(float(t[1] if t[0] == 'arm' else t[2]), []).append(i)
    for (k, d), loops in by.items():
        ts = sorted(loops, reverse=k == 'arm'); 
        if k == 'arm': ts = [t for t in ts if t > hem - .5]; js = []; end = None
        else: T = B.arm.thumb if k == 'thumb' else B.arm.fingers[FN[int(d)]]; js = T.joints[1:3]; end = T.joints[3]
        full = 20 if k == 'thumb' else (52 if k == 'arm' else 16); last = None
        for n, t in enumerate(ts):
            if len(loops[t]) != full: last = None if k != 'arm' else last; continue
            near = min([abs(t - j) for j in js] or [99]); gap = (1.9 if near < 6 else 6.) if k != 'arm' else (4.5 if t > -40 else 14.)
            if end is not None and t > end - 9: gap = 1.6
            keep_ = last is None or abs(t - last) >= gap or n == len(ts) - 1 or (k == 'thumb' and t < 36) or (k == 'arm' and t == 0)
            if keep_: last = t
            else: mp[loops[t]] = mp[loops[last]]
    return mp

def unwrap(V, F, isl):
    """Flattens the islands with Blender's unwrap; back in millimetres, each island moved clear of the others by the packer later."""
    me = bpy.data.meshes.new('u'); me.from_pydata(V.tolist(), [], [list(map(int, f)) for f in F]); me.uv_layers.new(name='UVMap'); o = bpy.data.objects.new('u', me); bpy.context.scene.collection.objects.link(o)
    ef = {}
    for i, f in enumerate(F):
        for a in range(len(f)): ef.setdefault(tuple(sorted((int(f[a]), int(f[(a + 1) % len(f)])))), []).append(i)
    for e in me.edges: fs = ef[tuple(sorted(e.vertices))]; e.use_seam = len(fs) < 2 or isl[fs[0]] != isl[fs[1]]
    for q in bpy.context.selected_objects: q.select_set(False)
    bpy.context.view_layer.objects.active = o; o.select_set(True); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.unwrap(method='ANGLE_BASED', margin=0.0, correct_aspect=False); bpy.ops.object.mode_set(mode='OBJECT')
    uv = np.zeros(len(me.loops) * 2); me.uv_layers[0].data.foreach_get('uv', uv); uv = uv.reshape(-1, 2); bpy.data.objects.remove(o); st = []; k = 0
    for f in F: st.append(uv[k:k + len(f)].copy()); k += len(f)
    for n in set(isl):
        m = [i for i in range(len(F)) if isl[i] == n]; a2 = a3 = 0
        for i in m:
            q = st[i]; p = V[list(F[i])]; k = len(q); a2 += abs(sum(q[j][0] * q[(j + 1) % k][1] - q[(j + 1) % k][0] * q[j][1] for j in range(k))) / 2; a3 += np.linalg.norm(np.cross(p[2] - p[0], p[-1] - p[1])) / 2
        s = math.sqrt(a3 / max(a2, 1e-12))
        for i in m: st[i] = st[i] * s
    return [[tuple(x) for x in q] for q in st]

# ------------------------------------------------------------------ finger plates: sheets that turn about the joints
def digit_frames(base, d):
    """joints (4 points), and for each bone its direction, back and side"""
    B = base.B; pts = [np.array(B[d + p][0], float) for p in ('Proximal', 'Intermediate', 'Distal')] + [np.array(B[d + 'Distal'][1], float)]; fr = []
    for i, p in enumerate(('Proximal', 'Intermediate', 'Distal')):
        x = nrm(pts[i + 1] - pts[i]); u = np.array(B[d + p][2], float); u = nrm(u - (u @ x) * x); fr.append((x, u, np.cross(u, x)))
    return pts, fr

def phalanx(base, d, i, HI, HO, wI, wO, mat, th=.9, phi=60, back=148, over=64, tip=False, step=.8, n=6, paint=None, nose=10., lift_mid=0., ridge=.8):
    """One finger lame on bone i of a digit. HI: height of the sheet over its own joint, on which it turns under the plate behind it;
    HO: height over the next joint, where it covers the plate ahead. wI, wO: the half widths there."""
    J, fr = digit_frames(base, d); x, u, s = fr[i]; L = np.linalg.norm(J[i + 1] - J[i]); sec = []   # centre, outward, height, width, spread
    for q in np.linspace(back, 90, 4)[:-1]: k = (back - q) / (back - 90); sec.append((J[i], x * math.cos(q * D2R) + u * math.sin(q * D2R), HI, wI, phi * (.62 + .38 * k ** .6)))
    end = L if not tip else L - nose; hh = lambda y: HI + (HO - HI) * float(smoothstep(6, end - 2, y)) + lift_mid * math.sin(math.pi * min(1, max(0, y / end))); ww = lambda y: wI + (wO - wI) * float(smoothstep(4, end - 2, y))
    ys = [0, end * .26, end * .5, end * .525, end * .56, end * .8, end] if step else [0, end * .5, end]
    for y in ys: k = step * (float(y >= end * .53) - .5) * 1.0 if step else 0; k = k * math.sin(math.pi * y / end) if step else 0; sec.append((J[i] + x * y, u, hh(y) + k, ww(y) + k * .6, phi))
    if tip:
        c = J[i] + x * end
        for q in (66, 40, 18, 3): r = nose / HO; sec.append((c, x * math.cos(q * D2R) * r + u * math.sin(q * D2R), HO, wO * (.55 + .45 * math.sin(q * D2R) ** .6), phi * (1 - .1 * (90 - q) / 90)))
    else:
        for q in np.linspace(90, over, 3)[1:]: k = (90 - q) / (90 - over); sec.append((J[i + 1], x * math.cos(q * D2R) + u * math.sin(q * D2R), HO + .5 * k, wO, phi * (1 - .22 * k * k)))
    C = np.array([a[0] for a in sec]); O = np.array([a[1] for a in sec]); H = np.array([a[2] for a in sec]); Wd = np.array([a[3] for a in sec]); Ph = np.array([a[4] for a in sec]); m = len(sec)
    def S(T, B):
        k = np.rint(T * (m - 1)).astype(int); f = (B * 2 - 1) * Ph[k] * D2R; c = C[k]
        return c + O[k] * (H[k] * np.cos(f) + ridge * (np.abs(B - .5) < .01))[..., None] + s * (Wd[k] * np.sin(f))[..., None], c - O[k] * 3
    return plate(S, np.linspace(0, 1, m), np.linspace(0, 1, n + 1), mat, th, rim=LIP(th * 1.5), inner=(0, 0), bone=d + ('Proximal', 'Intermediate', 'Distal')[i], paint=paint, name='lame')

def round_patch(base, zc, hz, ac, ha, lift, k=.62, smooth=(1, 3)):
    """A patch with round corners on the limb: about z = zc, half length hz, about the angle ac, half width ha degrees."""
    def S(T, B):
        u, v = B * 2 - 1, T * 2 - 1; x = u * np.sqrt(1 - k * v * v / 2); y = v * np.sqrt(1 - k * u * u / 2); A = ac + x * ha; Z = zc + y * hz; r = base.r(Z, A, smooth) + lift; C = np.stack([Z * 0, Z * 0, Z], -1); return C + np.stack([np.sin(A * D2R), np.cos(A * D2R), Z * 0], -1) * r[..., None], C
    return S
def spiral(base, z0, z1, wide, turns, lift, mat, th=1.2, step=1.3, per=20, a0=40., wob=.8, seed=0, paint=None, bone=None, smooth=(4, 5), name='wrap'):
    """One long strip wound round the limb from z0 (wrist) to z1, each turn lapping over the one before."""
    # the strip starts and ends as a point against a straight ring, so no loose corner stands off the arm
    dz = -1 if z1 < z0 else 1; e0, e1 = z0 - dz * wide * .32, z1 + dz * wide * .32; z0, z1 = z0 - dz * wide * .75, z1 + dz * wide * .75; lo, hi = min(e0, e1), max(e0, e1)
    n = int(per * turns); rg = np.random.RandomState(seed); w0, w1, w2 = rg.rand(3) * 6
    def S(T, B):
        A = B * 360 * turns; zc = z0 + (z1 - z0) * B + wob * (np.sin(A * D2R * 1.3 + w0) + .6 * np.sin(A * D2R * .47 + w1)); Z = zc + (T - .5) * (wide + .8 * np.sin(A * D2R * .8 + w2)) * (-1 if z1 < z0 else 1); Z = np.where(np.abs(np.clip(Z, lo, hi) - Z) > 0, np.clip(Z, lo + (1 - T) * .6 * (dz > 0) + T * .6 * (dz < 0), hi - (1 - T) * .6 * (dz < 0) - T * .6 * (dz > 0)), Z); r = base.r(Z, A + a0, smooth) + lift + step * (1 - T) + .25 * np.sin(A * D2R * 2.3 + w1); C = np.stack([Z * 0, Z * 0, Z], -1)
        return C + np.stack([np.sin((A + a0) * D2R), np.cos((A + a0) * D2R), Z * 0], -1) * r[..., None], C
    return plate(S, np.linspace(0, 1, 4), np.linspace(0, 1, n + 1), mat, th, rim=LIP(th), inner=(0, 0), base=base, bone=bone, h=lambda D, T, b: -.5 * smoothstep(1.5, 0, D), paint=paint, name=name)
