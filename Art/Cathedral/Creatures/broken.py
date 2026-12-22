# Breaking stone (and tearing cloth): a piece cut out of a sheet along a line, with a face, a back, and the raw wall of the break between them.
# The line is where a number given at every point is nought, so an edge is as clean as the line it follows, not as coarse as the quads it runs through.
from robed import *
from scipy.spatial import cKDTree
from scipy.sparse import coo_matrix
from scipy.sparse.csgraph import connected_components


def finer(m, k=1):
    for _ in range(k): v, f, t, ft = smooth_quads(m.v, m.f, m.t, m.ft); m = Mesh(v, f, t, ft)
    return m
def turned_about(v, at, axis, deg): a = unit(axis); c, s = cos(radians(deg)), sin(radians(deg)); q = np.atleast_2d(v) - at; return at + q * c + np.cross(a, q) * s + np.outer(q @ a, a) * (1 - c)
def faced(m):
    # What cut() gave, without the back of it: for a piece that lies on something and is never seen from behind.
    k = m.front; keep = np.ones(len(m.f), bool); keep[k:2 * k] = False; u, i = np.unique(m.f[keep], return_inverse=True); return Mesh(m.v[u], i.reshape(-1, 4), m.t, m.ft[keep])
def _chains(e):
    # Edges end to end: lists of the edges' numbers in the order one walks them.
    go = {}; [go.setdefault(int(a), []).append(i) for i, (a, b) in enumerate(e)]; left = set(range(len(e))); out = []
    while left:
        i = min(left); left.discard(i); c = [i]
        while True:
            n = [j for j in go.get(int(e[c[-1], 1]), []) if j in left]
            if not n: break
            left.discard(n[0]); c.append(n[0])
        out.append(c)
    return out


def cut(m, s, thick, out=None, rough_=.3, least=8, one=False, soft=False, n=None, patch=None, rank=None):
    # What is left of an open sheet where s < 0. 'out' is a place inside the thing, for a sheet that does not know its outside. one: only its largest piece.
    # n: which way its thickness goes, where the sheet folds in on itself. soft: cloth, whose edge is turned and not broken.
    # patch: (x0, y0, x1, y1, texels of the sheet to a metre), a bit of a finished sheet painted as broken stone; the cloth is then left where it lies on that sheet, and the walls are cut from the patch, and the whole back from the one named after it (x0, y0, x1, y1), if there is one. rank: only its largest piece (0), its next (1), ...
    # Gives (mesh, cloth size, where on the cloth the break begins, places along the break).
    s = np.asarray(s, float); f, ft, n, V = m.f, m.ft, m.n if n is None else n, m.v.copy(); keep = s[f].mean(1) < 0
    if not keep.any(): return None
    k = np.flatnonzero(keep); g = f[k]; r = np.repeat(np.arange(len(g)), 4); c, l = connected_components(coo_matrix((np.ones(len(r)), (r, len(g) + g.ravel())), (len(g) + len(V),) * 2), False); l = l[:len(g)]; cnt = np.bincount(l, minlength=c); ok = cnt >= least
    if one: ok = np.arange(c) == cnt.argmax()
    if rank is not None: ok &= np.arange(c) == (np.argsort(-cnt)[rank] if rank < c else -1)
    keep[k[~ok[l]]] = False
    if not keep.any(): return None
    inn = np.zeros(len(V), bool); inn[f[keep]] = True; ot = np.zeros(len(V), bool); ot[f[~keep]] = True; edge = inn & ot
    e = np.concatenate([f[:, [0, 1]], f[:, [1, 2]], f[:, [2, 3]], f[:, [3, 0]], f[:, [0, 2]], f[:, [1, 3]]]); e = np.concatenate([e, e[:, ::-1]]); e = e[edge[e[:, 0]] & (s[e[:, 0]] * s[e[:, 1]] < 0)]
    if len(e): q = s[e[:, 0]] / (s[e[:, 0]] - s[e[:, 1]]); p = V[e[:, 0]] + (V[e[:, 1]] - V[e[:, 0]]) * q[:, None]; d = np.linalg.norm(p - V[e[:, 0]], axis=1); o = np.lexsort((d, e[:, 0])); a, i = np.unique(e[o, 0], return_index=True); V[a] = p[o][i]
    F, T = f[keep], ft[keep]
    if out is not None and ((m.v[F].mean(1) - np.asarray(out, float)) * n[F].mean(1)).sum() < 0: n = -n; F, T = F[:, ::-1], T[:, ::-1]
    u, i = np.unique(F, return_inverse=True); F = i.reshape(-1, 4); v, n = V[u], n[u]; N = len(v); th = np.broadcast_to(np.asarray(thick, float), len(V))[u] * (1 + rough_ * np.clip(2 * fbm(v.astype(np.float32) + 5, 34., 4, .6), -1, 1)); back = v - n * th[:, None]
    q, i = np.unique(T, return_inverse=True); T = i.reshape(-1, 4); t = m.t[q]; t0 = t.min(0); t = t - t0 if patch is None else t; w0, h0 = t.max(0); w0 = max(w0, .03)
    e = np.concatenate([F[:, [j, (j + 1) % 4]] for j in range(4)]); et = np.concatenate([T[:, [j, (j + 1) % 4]] for j in range(4)]); key = np.sort(e, 1); _, inv, cnt = np.unique(key[:, 0].astype(np.int64) * N + key[:, 1], return_inverse=True, return_counts=True); b = cnt[inv] == 1; e, et = e[b], et[b]
    if soft: walls = np.stack([e[:, 1], e[:, 0], e[:, 0] + N, e[:, 1] + N], 1); wt = np.stack([et[:, 1], et[:, 0], et[:, 0], et[:, 1]], 1); M_ = Mesh(np.concatenate([v, back]), np.concatenate([F, F[:, ::-1] + N, walls]), t, np.concatenate([T, T[:, ::-1], wt])); M_.t0, M_.front = t0, len(F); return M_, (w0 + 1e-4, h0 + 1e-4), h0 + 1, v[e[:, 0]]
    if patch is not None:
        # Walls: a metre of break is so many texels, going back and forth over the patch.
        x0, y0, x1, y1, d, *old = patch; W, L, tall = [], 0., y1 - y0
        for a, b_ in e: l = float(np.linalg.norm(v[b_] - v[a])) * d; u = L % (2 * (x1 - x0)); u = min(u, 2 * (x1 - x0) - u); s_ = 1 if (L % (2 * (x1 - x0))) < (x1 - x0) else -1; u2 = float(np.clip(u + s_ * l, 0, x1 - x0)); L += l; k = min(1., float(th[a]) * d / tall); W.append(([v[b_], v[a], back[a], back[b_]], [(x0 + u2, y0), (x0 + u, y0), (x0 + u, y0 + k * tall), (x0 + u2, y0 + k * tall)]))
        a0, b0, a1, b1 = old or (x0, y0, x1, y1); fold = lambda a, lo, hi: hi - abs(np.mod(a - lo, 2 * (hi - lo)) - (hi - lo)); tb = np.stack([fold(t[:, 0], a0, a1), fold(t[:, 1], b0, b1)], 1)      # nobody ever carved the inside
        wv = np.array([p for q, _ in W for p in q]); wt = np.array([p for _, q in W for p in q]); wf = np.arange(len(wv)).reshape(-1, 4); return Mesh(np.concatenate([v, back, wv]), np.concatenate([F, F[:, ::-1] + N, wf + 2 * N]), np.concatenate([t, tb, wt]), np.concatenate([T, T[:, ::-1] + len(t), wf + 2 * len(t)])), (1, 1), 0, v[e[:, 0]]
    wv, wt = [], []; x, y, tall = 0., h0 + .003, 1.15 * float(np.max(th))
    for c in _chains(e):
        for j in c:
            a, b_ = e[j]; l = float(np.linalg.norm(v[b_] - v[a]))
            if x + l > w0: x = 0.; y += tall + .002
            wv += [v[b_], v[a], back[a], back[b_]]; wt += [(x + l, y), (x, y), (x, y + th[a]), (x + l, y + th[b_])]; x += l
        x += .003
    W = len(wv); wf = np.arange(W).reshape(-1, 4); M_ = Mesh(np.concatenate([v, back, wv]), np.concatenate([F, F[:, ::-1] + N, wf + 2 * N]), np.concatenate([t, wt]), np.concatenate([T, T[:, ::-1], wf + len(t)])); M_.t0, M_.front = t0, len(F); return M_, (w0 + 1e-4, y + tall + 1e-4), h0 + .0015, np.concatenate([v[e[:, 0]], (v[e[:, 0]] + v[e[:, 1]]) / 2])


def raw(base, h0, edge, scale, gilt=1., hot=0.):
    # The same stone, but white and grained like sugar where it broke, and gold along the break: it had been mended there.
    tree = cKDTree(edge)
    def go(t):
        r = base(t); P = t['P'].astype(np.float32) / scale
        if 'soil' in r: r['col'] = np.clip(r['col'] * r['soil'], .002, .95)
        w = t['y'] > h0; a, b = fbm(P + 31, 60., 5, .62), fbm(P + 37, 340., 3, .6); d = tree.query(P)[0] + .0012 * a; col = mix(r['col'], ramp(np.clip(.55 + .5 * a + .35 * b, 0, 1), (0., '8f8b80'), (.45, 'cfcbbf'), (1., 'f4f1e8')), w.astype(np.float32)); wd = .0014 + .0022 * np.clip(.5 + 1.6 * fbm(P + 51, 9., 4, .6), 0, 1); k = smooth(d, wd * 1.35, wd * .8) * gilt * smooth(fbm(P + 57, 7., 4, .6), -.32, -.20); m = np.broadcast_to(r.get('metal', 0.), len(k)); col = mix(col, srgb('d9a03e')[None], k); H = r.get('H', 0) * (1 - w) + w * (.0014 * a + .0009 * b) + .0010 * k
        out = dict(col=col, rough=np.where(w, np.clip(.62 + .2 * b, .3, .9), r['rough']) * (1 - k) + .28 * k, metal=m * (1 - w) * (1 - k) + .95 * k, H=H)
        if hot: so = smooth(d, .020, .004) * np.clip(.55 + 1.2 * a, 0, 1) * (1 - k); out['col'] = mix(out['col'], srgb('1c120c')[None], so * .80); out['rough'] = np.clip(out['rough'] + .2 * so, .2, .95); out['glow'] = srgb('ff8a22')[None] * (hot * k * smooth(fbm(P + 63, 5., 4, .6), -.15, .25))[:, None]
        return out
    return go


def among(P, pts, keep):
    # < 0 inside the loose cells numbered 'keep', > 0 in all others: nought on the seams between them, in metres or near it.
    keep = np.asarray(keep); no = np.setdiff1d(np.arange(len(pts)), keep); return cKDTree(pts[keep]).query(P)[0] - cKDTree(pts[no]).query(P)[0]
def seam(x, z, pts):
    # How far x lies to the right of a zigzag line going up through (x, z) places.
    p = np.array(sorted(pts, key=lambda q: q[1])); return x - np.interp(z, p[:, 1], p[:, 0])
def stub(m, s, patch, rough_=.0045, apart=False):
    # A solid thing broken off, a hand or a foot: what of it lies where s < 0, and the raw face of the break across every end it is left with, off the same patch as in cut(). apart: the two of them each for itself.
    s = np.asarray(s, float); V = m.v.copy(); keep = s[m.f].mean(1) < 0; k = np.flatnonzero(keep); g = m.f[k]; r = np.repeat(np.arange(len(g)), 4); c, l = connected_components(coo_matrix((np.ones(len(r)), (r, len(g) + g.ravel())), (len(g) + len(V),) * 2), False); l = l[:len(g)]; keep[k[l != np.bincount(l, minlength=c).argmax()]] = False; f = m.f
    inn = np.zeros(len(V), bool); inn[f[keep]] = True; ot = np.zeros(len(V), bool); ot[f[~keep]] = True; edge = inn & ot; e = np.concatenate([f[:, [0, 1]], f[:, [1, 2]], f[:, [2, 3]], f[:, [3, 0]]]); e = np.concatenate([e, e[:, ::-1]]); e = e[edge[e[:, 0]] & (s[e[:, 0]] * s[e[:, 1]] < 0)]
    if len(e): q = s[e[:, 0]] / (s[e[:, 0]] - s[e[:, 1]]); p = V[e[:, 0]] + (V[e[:, 1]] - V[e[:, 0]]) * q[:, None]; d = np.linalg.norm(p - V[e[:, 0]], axis=1); o = np.lexsort((d, e[:, 0])); a, i = np.unique(e[o, 0], return_index=True); V[a] = p[o][i]
    F, T = f[keep], m.ft[keep]; e = np.concatenate([F[:, [j, (j + 1) % 4]] for j in range(4)]); e = e[e[:, 0] != e[:, 1]]; key = np.sort(e, 1); _, inv, cnt = np.unique(key[:, 0].astype(np.int64) * len(V) + key[:, 1], return_inverse=True, return_counts=True); e = e[cnt[inv] == 1]; x0, y0, x1, y1, per, *_ = patch; L = [Mesh(V, F, m.t, T)]
    for ch in _chains(e):
        if len(ch) < 6: continue
        P = V[[int(e[j, 0]) for j in ch]]; n_ = len(P); c = P.mean(0); n = -np.cross(P - c, np.roll(P, -1, 0) - c).sum(0); n /= np.linalg.norm(n); X = np.cross(n, (.31, .87, .38)); X /= np.linalg.norm(X); Y = np.cross(n, X); R = []
        for k, a in enumerate((1., .80, .55, .28, .02)): q = c + (P - c) * a; q = q + n * (rough_ * 2.2 * fbm(q.astype(np.float32) + 11, 55., 4, .6) * (k > 0))[:, None]; R.append(q)
        Q = np.concatenate(R); i = np.arange(n_); j = (i + 1) % n_; G = np.concatenate([np.stack([j + n_ * k, i + n_ * k, i + n_ * (k + 1), j + n_ * (k + 1)], 1) for k in range(4)]); t = np.stack([(Q - c) @ X, (Q - c) @ Y], 1) * per; w = np.array((x1 - x0, y1 - y0)); t = t * min(1., float((w * .96 / np.maximum(np.ptp(t, axis=0), 1e-9)).min())) + ((x0 + x1) / 2, (y0 + y1) / 2); L.append(Mesh(Q, G, t, G))
    import kit; return (L[0], kit.fuse(L[1:])) if apart else kit.fuse(L)
