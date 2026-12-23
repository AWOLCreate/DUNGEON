# The surface of a sculpture laid out in squares: edges run along each limb and round it, close together where a joint folds and where a form
# is small, wide where it is broad and still, and round the eyes and the mouth. quad.c finds the lattice; here the guide is made, the
# triangles are put together in pairs, and the corners are settled on the sculpture.
import os, ctypes, subprocess
import numpy as np
from scipy.spatial import cKDTree
HERE = os.path.dirname(os.path.abspath(__file__)); _so, _c = '/tmp/bestiary_quad.so', os.path.join(HERE, 'quad.c')
if not os.path.exists(_so) or os.path.getmtime(_so) < os.path.getmtime(_c): subprocess.run(['gcc', '-O3', '-march=native', '-ffast-math', '-fopenmp', '-shared', '-fPIC', _c, '-o', _so, '-lm'], check=True)
C = ctypes.CDLL(_so); C.knots.restype = ctypes.c_int
ptr = lambda a: a.ctypes.data_as(ctypes.c_void_p); f3 = lambda a: np.ascontiguousarray(a, np.float32); i3 = lambda a: np.ascontiguousarray(a, np.int32)
def unit(a): return a / np.maximum(np.linalg.norm(a, axis=-1, keepdims=True), 1e-12)
def normals(v, f):
    n = np.zeros((len(v), 3)); q = np.cross(v[f[:, 1]] - v[f[:, 0]], v[f[:, 2]] - v[f[:, 0]])
    for i in range(3): n += np.stack([np.bincount(f[:, i], q[:, k], len(v)) for k in range(3)], 1)
    return unit(n).astype(np.float32)
class Net:
    # Who is next to whom.
    def __init__(s, n, f): e = np.concatenate([f[:, [0, 1]], f[:, [1, 2]], f[:, [2, 0]], f[:, [1, 0]], f[:, [2, 1]], f[:, [0, 2]]]); k = np.unique(e[:, 0].astype(np.int64) * n + e[:, 1]); s.i, s.j = (k // n).astype(np.int32), (k % n).astype(np.int32); s.h = np.concatenate([[0], np.cumsum(np.bincount(s.i, minlength=n))]).astype(np.int32); s.n = n; s.c = np.maximum(np.bincount(s.i, minlength=n), 1)
    def even(s, x, turns):
        x = np.asarray(x, np.float64).reshape(s.n, -1).copy()
        for _ in range(turns): x = .5 * x + .5 * np.stack([np.bincount(s.i, x[s.j, k], s.n) for k in range(x.shape[1])], 1) / s.c[:, None]
        return x
def strands(bones):
    # Every stretch of bone: from, to, and how thick what hangs on it may be. End bones run on a little the way they came.
    kids = {}; [kids.setdefault(u, []).append(k) for k, (a, u) in bones.items() if u]; out = []; at = {k: np.asarray(a, float) for k, (a, u) in bones.items()}; top = {k for k, (a, u) in bones.items() if not u}
    for k, (a, u) in bones.items():
        if k in top: continue
        ends = [at[q] for q in kids.get(k, []) if np.linalg.norm(at[q] - at[k]) > .02]
        if not ends and u not in top and np.linalg.norm(at[k] - at[u]) > .02: ends = [at[k] + (at[k] - at[u]) * .7]
        out += [(at[k], e) for e in ends]
    return out
def folds(bones, share=.32):
    # Where the skin folds: every bone end that has a stretch on both sides of it.
    at = {k: np.asarray(a, float) for k, (a, u) in bones.items()}; out = []
    for k, (a, u) in bones.items():
        if not u or not bones[u][1]: continue
        l = [np.linalg.norm(at[k] - at[u])] + [np.linalg.norm(at[q] - at[k]) for q, (_, w) in bones.items() if w == k]; l = [x for x in l if x > .02]
        if len(l) > 1: out.append((at[k], max(.018, share * min(l))))
    return out
def guide(v, n, bones, rings=()):
    # Which way the edges run: along the nearest bone, as far as the skin there does; round a ring's middle near a ring. rings: (middle, radius, axis).
    d = np.zeros((len(v), 3)); w = np.zeros(len(v)); S = strands(bones)
    if S:
        A = np.array([a for a, b in S]); B = np.array([b for a, b in S]) - A; l2 = (B * B).sum(1); best = np.full(len(v), 1e9); who = np.zeros(len(v), int)
        for i in range(len(S)): q = v - A[i]; t = np.clip(q @ B[i] / l2[i], 0, 1); e = np.linalg.norm(q - t[:, None] * B[i], axis=1); m = e < best; best[m] = e[m]; who[m] = i
        D = unit(B)[who]; far = np.sqrt(l2)[who]; t = D - n * (D * n).sum(1, keepdims=True); c = np.linalg.norm(t, axis=1); d = t; w = np.clip((c - .5) / .3, 0, 1) * np.clip(1.7 - best / np.maximum(far, .02), 0, 1) * .6
    for at, r, ax in rings:
        q = v - np.asarray(at, float); ax = unit(np.asarray(ax, float)); rad = q - (q @ ax)[:, None] * ax; l = np.linalg.norm(rad, axis=1); k = np.exp(-(np.maximum(0, np.linalg.norm(q, axis=1) - r) / (r * .6)) ** 2) * (l > r * .15) * .9; m = k > w; d[m] = rad[m]; w[m] = k[m]
    return f3(d), f3(w)
def spacing(v, f, n, net, want, joints=None, round_=1.05, close=.72, least=None, grade=.35, tight=.27):
    # How long an edge is at each point, so that about `want` triangles come of it.
    e = np.linalg.norm(v[net.i] - v[net.j], axis=1); ns = unit(net.even(n, 14)); k = np.linalg.norm(ns[net.i] - ns[net.j], axis=1) / np.maximum(e, 1e-9); km = np.zeros(len(v)); np.maximum.at(km, net.i, k); km = net.even(km, 14)[:, 0]; area = np.zeros(len(v)); A = np.linalg.norm(np.cross(v[f[:, 1]] - v[f[:, 0]], v[f[:, 2]] - v[f[:, 0]]), axis=1) / 6; [np.add.at(area, f[:, i], A) for i in range(3)]
    fine = float(e.mean()); least = max(least or 0, fine * 1.7); own = np.maximum(round_ / np.maximum(km, 1e-6), least); near = np.ones(len(v))
    if joints is not None and len(joints): a, b = cKDTree(np.array([j for j, r in joints])).query(v, k=min(3, len(joints))); r = np.array([r for j, r in joints]); a = a.reshape(len(v), -1); b = b.reshape(len(v), -1); near = 1 - (1 - close) * np.exp(-(a / r[b]) ** 2).max(1)
    lo, hi = fine * 2, 1.
    def of(z):
        s = np.minimum(np.maximum(own, z * tight), z) * near; s = np.maximum(s, least)
        for _ in range(10): m = s.copy(); np.minimum.at(m, net.i, s[net.j] + grade * e); s = m
        return net.even(s, 6)[:, 0]
    for _ in range(14):
        z = (lo * hi) ** .5; got = 2 * float((area / of(z) ** 2).sum()); lo, hi = (z, hi) if got > want else (lo, z)
    s = of((lo * hi) ** .5); return f3(s), 2 * float((area / s ** 2).sum()), km
def remesh(v, f, want, bones=None, rings=(), joints=None, sweeps=8, say=None, settle=8, **k):
    # -> corners, triangles, and for each triangle which of its edges (0, 1, 2) is only the diagonal of a square (-1: it is a triangle).
    v, f = f3(v), i3(f); n = normals(v, f); net = Net(len(v), f); flat = f3(net.even(v, 3)); ns = normals(flat, f); s, hope, km = spacing(v, f, ns, net, want, joints, **k); cq, cw = guide(flat, ns, bones or {}, rings); q, o = np.zeros_like(v), np.zeros_like(v); C.crosses(ptr(v), ptr(ns), ptr(s), ptr(cq), ptr(cw), len(v), ptr(f), ctypes.c_long(len(f)), sweeps, ptr(q), ptr(o))
    order = i3(np.argsort(np.linalg.norm(o - v, axis=1) / s)); at = np.zeros(len(v), np.int32); m = C.knots(ptr(v), ptr(ns), ptr(s), ptr(o), len(v), ctypes.c_float(.66), ptr(order), ptr(at)); at = at[:m].copy(); lab = np.zeros(len(v), np.int32)
    for turn in range(40):
        c = f3(o[at]); C.shares(ptr(v), ptr(ns), ptr(q), ptr(s), len(v), ptr(net.h), ptr(net.j), ptr(c), ptr(at), len(at), ptr(lab)); t = lab[f]; t = t[(t[:, 0] != t[:, 1]) & (t[:, 1] != t[:, 2]) & (t[:, 0] != t[:, 2])]; e = np.concatenate([t[:, [0, 1]], t[:, [1, 2]], t[:, [2, 0]]]).astype(np.int64); N = len(at); key = e[:, 0] * N + e[:, 1]; u, cnt = np.unique(key, return_counts=True); rev = np.isin(u // N + (u % N) * N, u); bad = u[(cnt > 1) | ~rev]
        # two shares that touch in two places, or a share with nobody round it: another knot goes where the share is widest
        used = np.zeros(N, bool); used[t.ravel()] = True; b = np.unique(np.concatenate([bad // N, bad % N, np.flatnonzero(~used)])).astype(int)
        if not len(b): break
        inb = np.zeros(N, bool); inb[b] = True; p = np.flatnonzero((lab >= 0) & inb[np.maximum(lab, 0)]); far = np.linalg.norm(v[p] - v[at[lab[p]]], axis=1); o_ = np.argsort(-far); _, first = np.unique(lab[p][o_], return_index=True); new = p[o_][first]; o[new] = v[new]; new = np.setdiff1d(new, at)
        if not len(new): break
        s[new] = s[new]; at = i3(np.concatenate([at, new]))
    left = len(b); P = o[at].astype(float); tree = cKDTree(v); used = np.unique(t); r = np.full(len(at), -1); r[used] = np.arange(len(used)); t = r[t]; P = P[used]; at = at[used]; N = len(P)
    def onto(p):
        d, j = tree.query(p, k=4, workers=-1); w = 1 / (d + 1e-6); w /= w.sum(1, keepdims=True); m = unit((n[j] * w[..., None]).sum(1)); a = (v[j] * w[..., None]).sum(1); return p + m * ((a - p) * m).sum(1, keepdims=True), m
    P, pn = onto(P); far = np.linalg.norm(P - v[at], axis=1) > 1.2 * s[at]; P[far] = v[at[far]]; Q, S = q[at], s[at]
    # In pairs: the edge that crosses a square of the lattice goes.
    def pairs(P):
        e = np.stack([t, np.roll(t, -1, 1)], 2).reshape(-1, 2); k = np.minimum(e[:, 0], e[:, 1]).astype(np.int64) * N + np.maximum(e[:, 0], e[:, 1]); o_ = np.argsort(k, kind='stable'); a, b = o_[:-1], o_[1:]; two = k[a] == k[b]; a, b = a[two], b[two]; i, j = e[a, 0], e[a, 1]; fa, fb = a // 3, b // 3; ap, bp = t[fa, (a % 3 + 2) % 3], t[fb, (b % 3 + 2) % 3]; d = P[j] - P[i]; l = np.linalg.norm(d, axis=1); T = np.cross(pn[i], Q[i]); x, y = (d * Q[i]).sum(1), (d * T).sum(1); slant = np.abs(2 * x * y) / np.maximum(x * x + y * y, 1e-12)
        ang = lambda c, x, y: np.arccos(np.clip((unit(x - c) * unit(y - c)).sum(1), -1, 1)); A = np.stack([ang(P[ap], P[i], P[j]), ang(P[bp], P[i], P[j]), ang(P[i], P[ap], P[j]) + ang(P[i], P[bp], P[j]), ang(P[j], P[ap], P[i]) + ang(P[j], P[bp], P[i])], 1); sq = 1 - np.abs(A - np.pi / 2).max(1) / (np.pi / 2); n1 = unit(np.cross(P[j] - P[i], P[ap] - P[i])); n2 = unit(np.cross(P[bp] - P[i], P[j] - P[i])); fold = (n1 * n2).sum(1); sc = slant * .6 + sq * 1.2 + (fold - 1) * .8 + .0 * l; ok = (sq > .12) & (fold > .3) & (sc > .35); mate = np.full(len(t), -1); hid = np.full(len(t), -1)
        for z in np.argsort(-sc):
            if ok[z] and mate[fa[z]] < 0 and mate[fb[z]] < 0: mate[fa[z]] = fb[z]; mate[fb[z]] = fa[z]; hid[fa[z]] = a[z] % 3; hid[fb[z]] = b[z] % 3
        return mate, hid
    mate, hid = pairs(P)
    for _ in range(settle):
        e = np.stack([t, np.roll(t, -1, 1)], 2)[np.arange(3)[None] != hid[:, None]]; g = np.zeros_like(P); w = 1. + 0 * S[e[:, 0]]; c = np.maximum(np.bincount(e[:, 0], w, N) + np.bincount(e[:, 1], w, N), 1e-9); g = np.stack([np.bincount(e[:, 0], P[e[:, 1], z] * w, N) + np.bincount(e[:, 1], P[e[:, 0], z] * w, N) for z in range(3)], 1) / c[:, None]; d = g - P; d -= pn * (d * pn).sum(1, keepdims=True); P, pn = onto(P + d * .45)
    # Where the form comes to an edge narrower than a square (an ear's rim, a torn border) the nearest corner stands on that edge.
    lb = r[lab]; e = np.linalg.norm(v[net.i] - v[net.j], axis=1).mean(); wide = net.even(v, 12); cv = ((v - wide) * n).sum(1) / e; top = np.full(N, -1.); own = lb >= 0; np.maximum.at(top, lb[own], cv[own]); k = own & (cv > .82 * top[np.maximum(lb, 0)]) & (top[np.maximum(lb, 0)] > np.percentile(cv, 90)) ; c = np.bincount(lb[k], minlength=N); g = np.stack([np.bincount(lb[k], v[k, z], N) for z in range(3)], 1) / np.maximum(c, 1)[:, None]; m = (c > 0) & (np.linalg.norm(g - P, axis=1) < .75 * S); P[m] = P[m] * .3 + g[m] * .7; P, pn = onto(P)
    mate, hid = pairs(P)
    # The shorter way across each square.
    done = set(); t = t.copy()
    for a in np.flatnonzero(mate >= 0):
        b = mate[a]
        if a > b: continue
        i, j = t[a, hid[a]], t[a, (hid[a] + 1) % 3]; p, q_ = t[a, (hid[a] + 2) % 3], t[b, (hid[b] + 2) % 3]
        if np.linalg.norm(P[p] - P[q_]) < .97 * np.linalg.norm(P[i] - P[j]) and np.cross(P[p] - P[i], P[q_] - P[i]) @ np.cross(P[q_] - P[j], P[p] - P[j]) > 0 and np.cross(P[q_] - P[i], P[p] - P[i]) @ (pn[i] + pn[j]) > 0: t[a] = (i, q_, p); hid[a] = 1; t[b] = (j, p, q_); hid[b] = 1
    # squares kept side by side
    k = np.minimum(np.arange(len(t)), np.where(mate >= 0, mate, np.arange(len(t)))); o_ = np.argsort(k, kind='stable'); t, hid = t[o_], hid[o_]
    if say is not None: d, _ = cKDTree(P[t].mean(1)).query(v, k=1); say.update(want=int(want), hope=int(hope), got=len(t), squares=float((hid >= 0).mean()), left=int(left), turns=turn, edge=(float(s.min()), float(s.max())))
    return P.astype(np.float32), t.astype(np.int32), hid.astype(np.int8)
