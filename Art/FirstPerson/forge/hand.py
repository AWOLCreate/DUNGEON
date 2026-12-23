"""The bare arm: the player body's own hand (../body.py holds its measures) with its forms drawn finer, laid on the bones the game bends, and the
smooth charts everything worn is laid on: the limb (z, angle), the back of the hand (x, z) and each digit (along, angle)."""
import os, hashlib, numpy as np
from scipy import sparse
from scipy.sparse.linalg import splu
from scipy.ndimage import gaussian_filter, maximum_filter
from scipy.spatial import cKDTree
import embreex.rtcore_scene as rs, embreex.mesh_construction as mc
from rig import *
import armlib as A, body as BODY
from armlib import smoothstep, gauss, pchip, catmull
FN = A.FN; CACHE = HERE + '/_cache'; os.makedirs(CACHE, exist_ok=True)
tris = lambda F: np.concatenate([F[:, [0, 1, 2]], F[:, [0, 2, 3]]])
def vnormals(V, F): N = np.zeros_like(V); g = np.cross(V[F[:, 2]] - V[F[:, 0]], V[F[:, 3]] - V[F[:, 1]]); [np.add.at(N, F[:, i], g) for i in range(4)]; return nrm(N)
def edges(F): return np.unique(np.sort(np.vstack([F[:, [i, (i + 1) % 4]] for i in range(4)]), 1), axis=0)
class Rays:
    def __init__(s, V, T): s.sc = rs.EmbreeScene(); mc.TriangleMesh(s.sc, np.asarray(V, np.float32)[T])
    def go(s, o, d, far=1e4): return s.sc.run(np.asarray(o, np.float32), np.asarray(d, np.float32), dists=np.full(len(o), far, np.float32), query='DISTANCE')
    def hit(s, o, d, far): return s.go(o, d, far) < far * .9999

def shape(V, F, tags, arm, rig):
    """What a doll's hand lacks, kept so slight that it is still the body's hand: knuckles, the tendons that lead to them, the waist of each finger between its joints, the pads of palm and fingertips."""
    N = vnormals(V, F); up = smoothstep(.1, .75, N @ rig.back); dn = smoothstep(.1, .75, -(N @ rig.back)); d = np.zeros(len(V)); x, z = V[:, 0], V[:, 2]; T_ = np.array([t[0] for t in tags]); own = np.array([int(t[1]) if t[0] == 'finger' else -1 for t in tags])
    w = rig.at['Hand']
    for i, f in enumerate(FN):
        j = rig.at[f + 'Proximal']; k = .8 if f == 'Little' else 1.; q = np.hypot((x - j[0]) / (8.6 * k), (z - j[2] + 1) / 9.5); d += up * 1.5 * k * np.exp(-q ** 2.4); d -= up * .55 * np.exp(-((z - j[2] + 14) / 6.) ** 2 - ((x - j[0]) / 9) ** 2)
        c = w + [j[0] * .36, 0, 6]; s = np.clip((z - c[2]) / (j[2] - 6 - c[2]), 0, 1); lx = c[0] + (j[0] - c[0]) * s; d += up * .75 * np.exp(-((x - lx) / 2.9) ** 2) * smoothstep(.12, .45, s) * smoothstep(1., .82, s) * (T_ == 'palm')
        for g in (1, -1): d -= up * .35 * np.exp(-((x - lx - g * 8) / 4.) ** 2) * smoothstep(.45, .85, s) * smoothstep(1.25, 1., s) * (T_ == 'palm')
        m = own == i; T = arm.fingers[f]; t, u, v = T.local(V[m]); a, b, c_ = T.joints[1:]; L = c_; n = N[m]; bk = smoothstep(-.2, .6, n @ rig.back); pl = 1 - bk
        d[m] += .75 * gauss(t - a, 5.5) * (.6 + .4 * bk) + .45 * gauss(t - b, 4.) - .55 * gauss(t - a * .52, a * .24) * (.5 + .5 * pl) - .40 * gauss(t - (a + b) / 2, (b - a) * .28) - .35 * gauss(t - a, 1.9) * pl - .30 * gauss(t - b, 1.6) * pl + .8 * gauss(t - (b + .45 * (L - b)), 7.) * pl - .45 * gauss(t - (b + .62 * (L - b)), 5.) * bk
    m = T_ == 'thumb'; T = arm.thumb; t, u, v = T.local(V[m]); a, b, c_ = T.joints[1:]; bk = smoothstep(-.3, .6, (N[m] * T.up).sum(1)); d[m] += (1.1 * gauss(t - a, 7) * bk + .9 * gauss(t - b, 5.5) * (.4 + .6 * bk) - .5 * gauss(t - (a + b) / 2, 7) - .35 * gauss(t - b, 2) * (1 - bk) + .8 * gauss(t - b - 14, 9) * (1 - bk) - .5 * gauss(t - b - 17, 6) * bk) * smoothstep(20, 34, t)
    d += dn * (1.3 * np.exp(-((x + 22) / 16) ** 2 - ((z - 30) / 20) ** 2) + 1.0 * np.exp(-((x - 32) / 14) ** 2 - ((z - 36) / 24) ** 2) - 1.5 * np.exp(-((x - 6) / 13) ** 2 - ((z - 46) / 18) ** 2)) * (T_ == 'palm')
    d += np.exp(-((z + 13) / 10) ** 2) * .9 * np.exp(-((np.degrees(np.arctan2(x, V[:, 1])) - 48) / 24) ** 2) * (T_ == 'arm')          # the end of the ulna
    return V + N * d[:, None]

WEB = 14; UL = 16.          # the outer edge of the hand gives further back, or the little finger steps in from it when a fist gathers the knuckles
def weights(V, F, tags, arm, rig):
    """Every joint bends the skin that lies about it: half of the turn at the joint itself, on both sides of it."""
    ix = {n: i for i, n in enumerate(rig.names)}; W = np.zeros((len(V), len(ix))); names, W0 = A.weights(_limb(), V, tags); z = V[:, 2]
    for b in ('UpperArm', 'LowerArm', 'ForearmTwist', 'WristHelp', 'Hand', 'ElbowHelp'): W[:, ix[b]] = W0[:, names.index(b)]
    s = W.sum(1); W[:, ix['Hand']] += 1 - s; kind = np.array([t[0] for t in tags]); own = np.array([int(t[1]) if t[0] == 'finger' else -1 for t in tags]); share = np.zeros((len(V), 5)); parts = {}; N = vnormals(V, F)
    for i, f in enumerate(FN):
        a, b, c, e = [rig.at[f + q] for q in P3 + ['Tip']]; x = nrm(b - a); t = (V - a) @ x; side = nrm(np.cross(rig.back, x)); u = (V - a) @ side; top = smoothstep(-.3, .5, N @ rig.back); lo, hi = -9.5 + 1.5 * top, 9.5 + 4 * (1 - top); lo = lo - (UL * smoothstep(.2, .85, N @ -rig.thumb) if f == 'Little' else 0); g = smoothstep(lo, hi, t); half = 10.5 if f == 'Little' else 13.5
        lat = np.where(own == i, 1, smoothstep(half + 5, half - 4, np.abs(u))) * ((own == i) | (own < 0)); lat = np.where(kind == 'thumb', 0, lat); share[:, i + 1] = g * lat
        t2 = (V - b) @ nrm(nrm(b - a) + nrm(c - b)); t3 = (V - c) @ nrm(nrm(c - b) + nrm(e - c)); k = .8 if f == 'Little' else 1.; parts[i + 1] = smoothstep(-6.5 * k, 6.5 * k, t2), smoothstep(-5.2 * k, 5.2 * k, t3)
    a, b, c, e = [rig.at['Thumb' + q] for q in P3 + ['Tip']]; T = arm.thumb; t, u, v = T.local(V); r = np.sqrt(u * u + v * v); th = kind == 'thumb'; pm = kind == 'palm'; share[:, 0] = np.where(th, np.maximum(smoothstep(-6, 26, t) * smoothstep(38, 12, r), smoothstep(20, 34, t)), np.where(pm, smoothstep(-6, 26, t) * smoothstep(30, 10, r) * .8, 0))
    parts[0] = smoothstep(-8, 8, (V - b) @ nrm(nrm(b - a) + nrm(c - b))) * th, smoothstep(-6.5, 6.5, (V - c) @ nrm(nrm(c - b) + nrm(e - c))) * th
    q = share.sum(1); share /= np.maximum(q, 1)[:, None]; keep = 1 - share.sum(1); W *= keep[:, None]
    for i, d in enumerate(DIG): p, r = parts[i]; W[:, ix[d + 'Proximal']] = share[:, i] * (1 - p); W[:, ix[d + 'Intermediate']] = share[:, i] * p * (1 - r); W[:, ix[d + 'Distal']] = share[:, i] * p * r
    e = edges(F); n = len(V); M = sparse.coo_matrix((np.ones(len(e) * 2), (np.r_[e[:, 0], e[:, 1]], np.r_[e[:, 1], e[:, 0]])), (n, n)).tocsr(); M = sparse.diags(1 / np.maximum(np.asarray(M.sum(1)).ravel(), 1)) @ M; near = np.where(z > 20, .5, 0) * np.where((own >= 0), .55, 1); near = near[:, None]
    for _ in range(5): W = W * (1 - near) + (M @ W) * near
    x = .5 * (rig.at['RingProximal'] + rig.at['LittleProximal']); q = V - x; web = (smoothstep(15, 6, np.abs(q @ rig.thumb)) * smoothstep(26, 12, np.abs(q @ nrm(rig.at['RingTip'] - rig.at['RingProximal']) - 4)) * .5)[:, None]
    for _ in range(WEB): W = W * (1 - web) + (M @ W) * web          # the web beside the little finger is stretched furthest in a fist: it gives gradually
    return tidy(W)
def tidy(W): W = W.copy(); W[W < .006] = 0; o = np.argsort(-W, 1)[:, 4:]; np.put_along_axis(W, o, 0, 1); return W / W.sum(1, keepdims=True)
_L = []
def _limb():
    if not _L: _L.append(A.Arm(calm=False))
    return _L[0]

def island(l):
    k = l[0]
    if k in ('arm', 'end'): c = l[2]; return 'arm_a' if c < 25 or c > 49 else 'arm_b'
    if k == 'palm': c = l[2]; return 'back' if c < 25 or c > 49 else 'palm'
    if k == 'web': return 'back' if l[3] < 2 else 'palm'
    if k == 'thumb': return 'thumb_a' if l[2] < 8 or l[2] > 17 else 'thumb_b'
    if k == 'finger': return 'f%d_a' % l[1] if l[3] < 6 or l[3] > 13 else 'f%d_b' % l[1]
    return ('thumb' if l[1] == 'thumb' else 'f%d' % l[2]) + ('_a' if l[-1] < 2 else '_b')
def unwrap(V, F, isl):
    """Each island laid flat with its angles kept (least squares conformal), at true size on average. -> uv in mm, one per face corner"""
    out = np.zeros((len(F), 4, 2)); info = {}; isl = np.asarray(isl)
    for name in dict.fromkeys(isl):
        k = np.flatnonzero(isl == name); f = F[k]; used, inv = np.unique(f, return_inverse=True); g = inv.reshape(-1, 4); P = V[used]; T = tris(g); n = len(P); a, b, c = P[T[:, 0]], P[T[:, 1]], P[T[:, 2]]; ex = nrm(b - a); nn = nrm(np.cross(b - a, c - a)); ey = np.cross(nn, ex); x1 = np.linalg.norm(b - a, axis=1); x2 = ((c - a) * ex).sum(1); y2 = ((c - a) * ey).sum(1); s = np.sqrt(np.maximum(x1 * y2, 1e-9))
        # (x + iy) * conj gradient, two rows a triangle
        wr = np.stack([x2 - x1, -x2, x1], 1) / s[:, None]; wi = np.stack([y2, -y2, 0 * y2], 1) / s[:, None]; m = len(T); r = np.repeat(np.arange(m), 3); c_ = T.ravel(); wr, wi = wr.ravel(), wi.ravel(); M = sparse.bmat([[sparse.coo_matrix((wr, (r, c_)), (m, n)), sparse.coo_matrix((-wi, (r, c_)), (m, n))], [sparse.coo_matrix((wi, (r, c_)), (m, n)), sparse.coo_matrix((wr, (r, c_)), (m, n))]]).tocsr()
        q = P - P.mean(0); ax = np.linalg.svd(q, full_matrices=False)[2][0]; i0, i1 = np.argmin(q @ ax), np.argmax(q @ ax); pin = np.array([i0, i1, i0 + n, i1 + n]); val = np.array([0, 0, 0, np.linalg.norm(P[i1] - P[i0])]); free = np.setdiff1d(np.arange(2 * n), pin); B = M[:, free]; rhs = -M[:, pin] @ val; x = np.zeros(2 * n); x[pin] = val; x[free] = splu((B.T @ B + 1e-10 * sparse.eye(len(free))).tocsc()).solve(B.T @ rhs); uv = np.stack([x[:n], x[n:]], 1); ar = lambda p: (p[T[:, 1], 0] - p[T[:, 0], 0]) * (p[T[:, 2], 1] - p[T[:, 0], 1]) - (p[T[:, 1], 1] - p[T[:, 0], 1]) * (p[T[:, 2], 0] - p[T[:, 0], 0]); a2 = ar(uv); a3 = np.linalg.norm(np.cross(b - a, c - a), axis=1); uv *= np.sqrt(a3.sum() / np.abs(a2).sum()); a2 = ar(uv); out[k] = uv[g]; r = np.sqrt(np.abs(a2) / a3); info[name] = (float(np.percentile(r, 2)), float(np.percentile(r, 98)), int((a2 * np.sign(a2.sum()) <= 0).sum()))
    return out, info

class Hand:
    def __init__(s):
        s.rig = Rig(); s.arm = BODY.BodyArm(); key = hashlib.md5(b''.join(open(p, 'rb').read() for p in (A.__file__, BODY.__file__, __file__))).hexdigest()[:12]; f = CACHE + '/hand_' + key + '.npz'
        if not os.path.exists(f):
            V, F, tags = A.build_mesh(s.arm); lab = A.build_mesh.labels; V = BODY.smooth(V, F, tags); V = shape(V, F, tags, s.arm, s.rig); V = settle(V, F, tags); W = weights(V, F, tags, s.arm, s.rig); uv, info = unwrap(V, F, [island(l) for l in lab]); print('unwrap', info); o = lambda L: np.array([tuple(x) + (None,) * (4 - len(x)) for x in L], object); np.savez(f, V=V, F=F, W=W, uv=uv, tags=o(tags), lab=o(lab))
        z = np.load(f, allow_pickle=True); s.V, s.F, s.W, s.uv = z['V'], z['F'], z['W'], z['uv']; s.tags = [tuple(x) for x in z['tags']]; s.lab = [tuple(x) for x in z['lab']]; s.N = vnormals(s.V, s.F)
        if (s.N[:, 1] * s.V[:, 1])[s.V[:, 2] < -50].sum() < 0: s.F = s.F[:, ::-1]; s.uv = s.uv[:, ::-1]; s.N = -s.N
        s.rays = Rays(s.V, tris(s.F)); s.tree = cKDTree(s.V); s.own = np.array([DIG.index(FN[int(t[1])]) if t[0] == 'finger' else 0 if t[0] == 'thumb' else -1 for t in s.tags]); s._charts()
    def weigh(s, P, k=5):
        d, i = s.tree.query(P, k); w = 1 / (d + .6) ** 1.5; w /= w.sum(1, keepdims=True); return tidy((s.W[i] * w[..., None]).sum(1))
    # ---- charts
    def _charts(s):
        s.zz = np.arange(-560, 41, 3.); s.na = 120; a = np.arange(s.na) * 2 * np.pi / s.na; Z, A_ = np.meshgrid(s.zz, a, indexing='ij'); o = np.stack([0 * Z, 0 * Z, Z], -1).reshape(-1, 3); d = np.stack([np.sin(A_), np.cos(A_), 0 * Z], -1).reshape(-1, 3); m = s.own < 0; T = tris(s.F); T = T[m[T].all(1)]; r = Rays(s.V, T).go(o, d, 200).reshape(Z.shape); r = np.minimum(r, 75); s.Rl = gaussian_filter(r, (2., 2.), mode=('nearest', 'wrap')); s.Rs = gaussian_filter(np.maximum(r, maximum_filter(r, (5, 9), mode=('nearest', 'wrap')) * .5 + r * .5), (5, 5), mode=('nearest', 'wrap'))
        s.bx, s.bz = np.arange(-80, 100, 2.), np.arange(-60, 131, 2.); X, Z = np.meshgrid(s.bx, s.bz, indexing='ij'); top = 80.; T = tris(s.F); own = s.own; keep = (own[T] != 0).all(1); y = top - Rays(s.V, T[keep]).go(np.stack([X, 0 * X + top, Z], -1).reshape(-1, 3), np.tile([0, -1., 0], (X.size, 1)), 400).reshape(X.shape); bad = y < -12; w = (~bad).astype(float); y = np.where(bad, 0, y); g = lambda q: gaussian_filter(q, 2.2); s.By = g(y * w) / np.maximum(g(w), 1e-6); far = g(w) < 1e-3; s.By[far] = 0
        s.dig = {}; s.dt = np.arange(-24, 90, 1.5); s.da = np.arange(72) * 5.
        for i, d in enumerate(DIG):
            J = [s.rig.at[d + q] for q in P3 + ['Tip']]; L = np.r_[0, np.cumsum(np.linalg.norm(np.diff(J, axis=0), axis=1))]; back = s.arm.thumb.up if i == 0 else s.rig.back; T = tris(s.F); m = (own == i) | (own < 0); T = T[m[T].all(1)]; ry = Rays(s.V, T); fr = [s.frame(d, t) for t in s.dt]; o = np.array([q[0] for q in fr]); x, u, v = [np.array([q[k] for q in fr]) for k in (1, 2, 3)]; q = np.radians(s.da); D = u[:, None] * np.cos(q)[None, :, None] + v[:, None] * np.sin(q)[None, :, None]; O = np.repeat(o[:, None], 72, 1); R = ry.go(O.reshape(-1, 3), D.reshape(-1, 3), 60).reshape(len(s.dt), 72); w = (R < 24).astype(float); R = np.where(R < 24, R, 0); g = lambda q: gaussian_filter(q, (1.2, 1.2), mode=('nearest', 'wrap')); s.dig[d] = dict(R=g(R * w) / np.maximum(g(w), 1e-3), L=L)
        s.pz = np.arange(-40, 85, 2.5); Z, A_ = np.meshgrid(s.pz, a, indexing='ij'); O = np.stack([*s.palm_mid(Z), Z], -1).reshape(-1, 3); D = np.stack([np.sin(A_), np.cos(A_), 0 * Z], -1).reshape(-1, 3); m = s.own < 0; T = tris(s.F); T = T[m[T].all(1)]; r = Rays(s.V, T).go(O, D, 90).reshape(Z.shape); w = (r < 80).astype(float); r = np.where(r < 80, r, 0); g = lambda q: gaussian_filter(q, (1.6, 1.6), mode=('nearest', 'wrap')); s.Rp = g(r * w) / np.maximum(g(w), 1e-3)
    def palm_mid(s, z): return np.interp(z, [-40, 0, 40, 84], [2, 2, 6, 8]), np.interp(z, [-40, 0, 40, 84], [0, -2, -5, -5])
    def palm(s, z, deg, lift=0.):
        z, deg = np.broadcast_arrays(np.asarray(z, float), np.asarray(deg, float)); r = _bi(s.Rp, (z + 40) / 2.5, deg / 360 * s.na, True) + lift; q = np.radians(deg); x, y = s.palm_mid(z); return np.stack([x + np.sin(q) * r, y + np.cos(q) * r, z], -1)
    def frame(s, d, t):
        """at t mm from the knuckle: the middle, the way along, out of the back, to the side (little finger's side for fingers)"""
        J = np.array([s.rig.at[d + q] for q in P3 + ['Tip']]); L = np.r_[0, np.cumsum(np.linalg.norm(np.diff(J, axis=0), axis=1))]; T = nrm(np.diff(J, axis=0)); k = int(np.clip(np.searchsorted(L, t, side='right') - 1, 0, 2)); c = J[k] + T[k] * (t - L[k]); x = T[k].copy()
        for j in (1, 2):          # the way turns smoothly across a joint
            a = np.clip((t - L[j]) / 6., -1, 1)
            if abs(a) < 1: x = nrm(T[j - 1] * (1 - a) / 2 + T[j] * (1 + a) / 2)
        b = s.arm.thumb.up if d == 'Thumb' else s.rig.back; u = nrm(b - x * (b @ x)); return c, x, u, np.cross(u, x) * (1 if np.cross(u, x)[0] > 0 or d == 'Thumb' else -1)
    def limb(s, z, deg, lift=0., soft=False):
        z, deg = np.broadcast_arrays(np.asarray(z, float), np.asarray(deg, float)); g = lambda T: _bi(T, (z + 560) / 3, deg / 360 * s.na, True); k = float(soft); r = (g(s.Rs) * k if k else 0) + (g(s.Rl) * (1 - k) if k < 1 else 0) + lift; q = np.radians(deg); return np.stack([np.sin(q) * r, np.cos(q) * r, z], -1)
    def back(s, x, z, lift=0.):
        x, z = np.broadcast_arrays(np.asarray(x, float), np.asarray(z, float)); f = lambda a, b: _bi(s.By, (a + 80) / 2, (b + 60) / 2); y = f(x, z); n = nrm(np.stack([-(f(x + 2, z) - f(x - 2, z)) / 4, np.ones_like(y), -(f(x, z + 2) - f(x, z - 2)) / 4], -1)); return np.stack([x, y, z], -1) + n * np.asarray(lift)[..., None]
    def digit(s, d, t, deg, lift=0.):
        t, deg = np.broadcast_arrays(np.asarray(t, float), np.asarray(deg, float)); R = _bi(s.dig[d]['R'], (t + 24) / 1.5, deg / 5, True) + lift; tq, ti = np.unique(t.ravel(), return_inverse=True); fr = [s.frame(d, q) for q in tq]; c, x, u, v = [np.array([q[k] for q in fr])[ti.ravel()].reshape(t.shape + (3,)) for k in range(4)]; q = np.radians(deg)[..., None]; return c + (u * np.cos(q) + v * np.sin(q)) * R[..., None]
def _bi(T, i, j, wrap=False):
    n, m = T.shape; i = np.clip(i, 0, n - 1.0001); a = i.astype(int); u = i - a; b = np.floor(j).astype(int); v = j - b
    if wrap: b0, b1 = b % m, (b + 1) % m
    else: j = np.clip(j, 0, m - 1.0001); b0 = j.astype(int); v = j - b0; b1 = b0 + 1
    return (T[a, b0] * (1 - u) + T[a + 1, b0] * u) * (1 - v) + (T[a, b1] * (1 - u) + T[a + 1, b1] * u) * v
def settle(V, F, tags):
    """Draws even what the laying-out of points left uneven: the roots of the fingers, the webs, the ends of the fingertips. In and out in turn, so nothing shrinks."""
    e = edges(F); deg = np.bincount(e.ravel(), minlength=len(V)).astype(float)[:, None]; k = np.array([t[0] for t in tags]); last = np.array([float(t[2]) if t[0] in ('finger', 'thumb') else 0 for t in tags]); own = np.array([int(t[1]) if t[0] == 'finger' else 9 if t[0] == 'thumb' else -1 for t in tags]); m = np.where(k == 'arm', 0, np.where(k == 'finger', .22, np.where(k == 'thumb', .3, .55)))
    for o in (0, 1, 2, 3, 9): q = own == o; top = last[q].max(); m[q] = np.maximum(m[q], .8 * smoothstep(top - 11, top - 4, last[q])); m[q] = np.maximum(m[q], .8 * smoothstep(9, 0, last[q]) if o < 9 else .8 * smoothstep(40, 26, last[q]))
    m = np.maximum(m, .85 * ((k == 'palm') | (k == 'web')) * smoothstep(48, 66, V[:, 2])); m = np.maximum(m, .8 * (k == 'thumb') * (own == 9) * smoothstep(40, 26, last)); m = m[:, None]
    for _ in range(7):
        for s in (.5, -.51): q = np.zeros_like(V); np.add.at(q, e[:, 0], V[e[:, 1]]); np.add.at(q, e[:, 1], V[e[:, 0]]); V = V + s * m * (q / deg - V)
    return V
