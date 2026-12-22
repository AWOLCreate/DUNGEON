# The Vigil Saint: a marble figure off its plinth, two metres and a quarter with its halo. Nine figures, in fact, all cut from one cloth (figure.py), and one
# head with three faces (head.py). It was broken once and mended with gold; the mending is where it comes apart.
#   python3 build.py look <pose,pose> [size] [views]     |     python3 build.py export <folder>
import sys, os, json, time, pickle
OWN = os.path.dirname(os.path.abspath(__file__)); sys.path[:0] = [os.path.join(OWN, '..'), OWN]
from head import *
from maker import *
from maker import _named
import kit, stuff, cv2
WOUNDS = [((.045, -.150, 1.300), .26), ((-.120, -.190, .930), .24), ((.480, -.150, 1.150), .16), ((-.24, .06, 1.36), .20), ((.16, -.26, .46), .22), ((-.06, .20, 1.10), .30), ((.28, .22, .52), .24)]
KEEP = {}      # the size every piece of cloth had the first time: it keeps it in every pose, so one sheet of paint fits them all


# ---- What is carved into the cloth -----------------------------------------------------------------------------------------------------------------------------------------------------------
_orn = None
def ornament():
    # One length of the border, as a mason would draw it on the stone first: two waves running, a scallop between them, a pearl over each trough. White is high.
    global _orn
    if _orn is not None: return _orn
    W, H = 1536, 512; im = np.zeros((H, W), np.uint8); pts = lambda q: [np.round(np.array(q) * 16).astype(np.int32)]
    def draw(q, th): cv2.polylines(im, pts(q), False, 255, th, cv2.LINE_AA, 4)
    for k in (0, 1):
        x0 = k * 510 - 20
        for off in (-W, 0, W):
            t = np.linspace(0, 1, 60); a = np.pi * (1.02 - 2.9 * t); r = 168 * (1 - t) ** .82 + 20; cx, cy = x0 + 330 + off, 235; draw(np.stack([cx + r * np.cos(a), cy - r * np.sin(a) * .98], 1), 34); s = np.linspace(0, 1, 40); draw(np.stack([x0 - 60 + 222 * s + off, 455 - 218 * s ** 2.1], 1), 34); draw(np.stack([x0 + 40 + 150 * s + off, 440 - 120 * s ** 2.4], 1), 15); draw(np.stack([x0 + 330 + 235 * np.sin(np.pi * .5 * s) + off, 70 + 385 * (1 - np.cos(np.pi * .5 * s))], 1), 30); cv2.circle(im, (int(cx + 4), int(cy + 6)), 21, 255, -1, cv2.LINE_AA); cv2.circle(im, (int(x0 + 505 + off), 120), 24, 255, -1, cv2.LINE_AA)
    for off in (-W, 0, W):
        cx, cy = 1276 + off, 440
        for a in np.linspace(-68, 68, 9): b = radians(a); L = 330 - 40 * abs(a) / 68; draw([(cx + 26 * sin(b), cy - 30 * cos(b)), (cx + L * sin(b), cy - L * cos(b))], 20 + int(14 * (1 - abs(a) / 90))); cv2.circle(im, (int(cx + L * sin(b)), int(cy - L * cos(b))), 21, 255, -1, cv2.LINE_AA)
        cv2.ellipse(im, (int(cx), cy + 4), (92, 34), 0, 0, 360, 255, -1, cv2.LINE_AA)
    d = cv2.distanceTransform((im > 127).astype(np.uint8), cv2.DIST_L2, 5); h = np.sqrt(np.clip(1 - (1 - np.clip(d / 17., 0, 1)) ** 2, 0, 1)); _orn = cv2.GaussianBlur(h, (0, 0), 2.2).astype(np.float32); return _orn
def border(s, d, wide=.060, unit_=.180, S=SCALE):
    # s: how far along an edge, d: how far in from it (metres, a man's). Height 0..1 of what is carved there, and how much of a frame it is.
    s, d = s / S, d / S; im = ornament(); H, W = im.shape; v = (d - .013) / (wide - .020); on = (v > 0) & (v < 1); x = np.mod(s / unit_, 1) * W; o = np.zeros(len(s), np.float32); o[on] = np.concatenate([cv2.remap(im, a[None], b[None], cv2.INTER_LINEAR, borderMode=cv2.BORDER_WRAP)[0] for a, b in zip(*(np.array_split(q.astype(np.float32), on.sum() // 30000 + 1) for q in (x[on], (1 - v[on]) * (H - 1))))]) if on.any() else 0; roll = np.exp(-((d - .0030) / .0026) ** 2) + np.exp(-((d - .0095) / .0014) ** 2) * .7 + np.exp(-((d - wide) / .0016) ** 2) * .8; bead = np.sqrt(np.clip(1 - ((np.mod(s / .0092, 1) - .5) * 2.3) ** 2 - ((d - wide - .0052) / .0030) ** 2, 0, 1)); return o * .95 + bead * .7, roll
def hemmed(edges):
    # edges(t) -> [(along, in)] for every edge that is worked. Gives the relief and the gilding of it.
    def cut_(t):
        H = np.zeros(len(t['x']), np.float32)
        for s, d in edges(t): o, r = border(s, d); on = d < .080 * SCALE; H = np.maximum(H, np.where(on, (.0030 * o + .0022 * r) * SCALE, 0)); H = H - np.where(on & (d > .013 * SCALE) & (d < .058 * SCALE), .0009 * SCALE * (1 - o), 0)
        return H
    def gild(t):
        g = np.zeros(len(t['x']), np.float32)
        for s, d in edges(t): o, r = border(s, d); g = np.maximum(g, np.where(d < .075 * SCALE, smooth(o + r, .25, .7), 0))
        return g * .85
    return cut_, gild
def twisted(t): w = t['w']; r = w / (2 * pi); s = (t['x'] / r + t['y'] / (r * 6.4) * 2 * pi) * 3 / (2 * pi); s = abs(np.mod(s, 1) - .5) * 2; f = np.sin((t['x'] / r * 9 - t['y'] / r * 3.2)) * .5; return .0052 * np.sqrt(np.clip(1 - s ** 2, 0, 1)) + .0005 * f
def fringe(t): a = t['x'] / t['w'] * 2 * pi; v = t['y'] / t['h']; lo = smooth(v, .52, .40); return (.0030 * np.abs(np.sin(a * 11 + .6 * np.sin(v * 9))) * lo + .0010 * np.sin(v * 210) * smooth(v, .55, .60) * smooth(v, .80, .75))


# ---- Pieces --------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------
def eased(m, rounds=3):
    # What lies between one point of the weave and the next was never cloth: take that, and leave the folds.
    e = np.concatenate([m.f[:, [i, (i + 1) % 4]] for i in range(4)]); e = np.concatenate([e, e[:, ::-1]]); c = np.maximum(np.bincount(e[:, 0], minlength=len(m.v)), 1)[:, None]; v = m.v.copy(); u = np.zeros(len(v), bool); u[np.unique(m.f)] = True
    for _ in range(rounds):
        for k in (.62, -.60): a = np.stack([np.bincount(e[:, 0], v[e[:, 1], j], len(v)) for j in range(3)], 1) / c; v = np.where(u[:, None], v + k * (a - v), v)
    return Mesh(v, m.f, m.t, m.ft)
def despiked(m, rounds=2):
    # A single point of the weave that stands off by itself is no fold.
    e = np.concatenate([m.f[:, [i, (i + 1) % 4]] for i in range(4)]); e = np.concatenate([e, e[:, ::-1]]); N = len(m.v); c = np.maximum(np.bincount(e[:, 0], minlength=N), 1)[:, None]; v = m.v.copy(); u = np.zeros(N, bool); u[np.unique(m.f)] = True; rim = np.bincount(m.f.ravel(), minlength=N) < 4
    for _ in range(rounds):
        a = np.stack([np.bincount(e[:, 0], v[e[:, 1], j], N) for j in range(3)], 1) / c; l = np.bincount(e[:, 0], np.linalg.norm(v[e[:, 0]] - v[e[:, 1]], axis=1), N) / c[:, 0]; bad = u & (np.linalg.norm(v - a, axis=1) > np.where(rim, 1.15, .72) * l); v[bad] = a[bad]
    return Mesh(v, m.f, m.t, m.ft)
def withdrawn(m, most=900, gap=.006):
    # Where a corner of the sheet has come out through another part of the same sheet it goes back in: the cloth was never asked to keep clear of itself.
    v, f = m.v.copy(), m.f; N = len(v); e = np.unique(np.sort(np.concatenate([f[:, [i, (i + 1) % 4]] for i in range(4)]), 1), axis=0); T = np.concatenate([f[:, [0, 1, 2]], f[:, [0, 2, 3]]]); moved = 0
    for _ in range(3):
        A, Bv, C_ = v[T[:, 0]], v[T[:, 1]], v[T[:, 2]]; tc = (A + Bv + C_) / 3; a, b = v[e[:, 0]], v[e[:, 1]]; near_ = cKDTree(tc).query((a + b) / 2, 40, distance_upper_bound=.03)[1]; ei, k = np.nonzero(near_ < len(T)); ti = near_[ei, k]; ok = (T[ti] != e[ei, 0][:, None]).all(1) & (T[ti] != e[ei, 1][:, None]).all(1); ei, ti = ei[ok], ti[ok]
        d = b[ei] - a[ei]; e1, e2 = Bv[ti] - A[ti], C_[ti] - A[ti]; q = np.cross(d, e2); det = (e1 * q).sum(1); det = np.where(abs(det) < 1e-14, 1e-14, det); s_ = a[ei] - A[ti]; x = (s_ * q).sum(1) / det; r = np.cross(s_, e1); y = (d * r).sum(1) / det; t = (e2 * r).sum(1) / det; hit = np.zeros(len(e), bool); hit[ei[(x >= 0) & (y >= 0) & (x + y <= 1) & (t > 0) & (t < 1)]] = True
        if not hit.any(): break
        g = e[~hit]; k, lab = connected_components(coo_matrix((np.ones(len(g)), (g[:, 0], g[:, 1])), (N, N)), False); size = np.bincount(lab); used = np.zeros(N, bool); used[np.unique(f)] = True; main = np.bincount(lab[used]).argmax(); poke = used & (lab != main) & (size[lab] < most)
        if not poke.any(): break
        n = normals(v, f); body_ = np.flatnonzero(used & (lab == main)); tree = cKDTree(v[body_]); P = np.flatnonzero(poke); dd, i = tree.query(v[P], 14); i = body_[i]; h = ((v[P][:, None] - v[i]) * n[i]).sum(2); w = 1 / (dd + 1e-3); w /= w.sum(1, keepdims=True); hh = (h * w).sum(1); nn = (n[i] * w[..., None]).sum(1); nn /= np.maximum(np.linalg.norm(nn, axis=1, keepdims=True), 1e-9); D = np.zeros((N, 3)); D[P] = -nn * (np.clip(hh, 0, .05) + gap)[:, None]; E2 = np.concatenate([e, e[:, ::-1]]); cnt = np.maximum(np.bincount(E2[:, 0], minlength=N), 1)[:, None]
        for _ in range(5): S_ = np.stack([np.bincount(E2[:, 0], D[E2[:, 1], j], N) for j in range(3)], 1) / cnt; D = np.where(poke[:, None], .7 * D + .3 * S_, S_)
        v = v + D; moved += len(P)
    return Mesh(v, m.f, m.t, m.ft), moved
def holes(g, m):
    # Where the arms go through the gown: the edge of either opening, as rings of points in order.
    f = m.f; e = np.concatenate([f[:, [i, (i + 1) % 4]] for i in range(4)]); key = np.sort(e, 1); _, inv, c = np.unique(key[:, 0].astype(np.int64) * len(m.v) + key[:, 1], return_inverse=True, return_counts=True); e = e[c[inv] == 1]; nxt = dict(zip(e[:, 0].tolist(), e[:, 1].tolist())); out = {}
    while nxt:
        a = next(iter(nxt)); ring = []
        while a in nxt: ring.append(a); a = nxt.pop(a)
        x = g.m.v[ring].mean(0)
        if abs(x[0]) > .10: out['L' if x[0] > 0 else 'R'] = ring
    return out
def tucked(gown, sleeves, rings):
    # The edge of either arm-hole goes in under its sleeve, wherever the gown has slipped off over it and left a slit.
    v = gown.v.copy(); f = gown.f; N = len(v); e = np.concatenate([f[:, [i, (i + 1) % 4]] for i in range(4)]); e = np.concatenate([e, e[:, ::-1]]); cnt = np.maximum(np.bincount(e[:, 0], minlength=N), 1)[:, None]
    for S, ring in rings.items():
        m = sleeves[S]; u = np.unique(m.f); p, n = m.v[u], m.n[u]; ring = np.array(ring); d, i = cKDTree(p).query(v[ring], 5); w = 1 / (d + 1e-3); w /= w.sum(1, keepdims=True); q = (p[i] * w[..., None]).sum(1); nn = (n[i] * w[..., None]).sum(1); nn /= np.maximum(np.linalg.norm(nn, axis=1, keepdims=True), 1e-9); h = ((v[ring] - q) * nn).sum(1); out = (h > -.0035) & (d[:, 0] < .06)
        if not out.any(): continue
        fixed = np.zeros(N, bool); fixed[ring] = True; D = np.zeros((N, 3)); D[ring[out]] = (q - nn * .0055 - v[ring])[out]; D0 = D.copy(); near_ = cKDTree(v[ring[out]]).query(v)[0]; k = np.clip(1 - near_ / .055, 0, 1)[:, None]
        for _ in range(30): a = np.stack([np.bincount(e[:, 0], D[e[:, 1], j], N) for j in range(3)], 1) / cnt; D = np.where(fixed[:, None], D0, a * k)
        v = v + D
    return Mesh(v, f, gown.t, gown.ft)
def kept(p):
    # The same size of cloth as ever.
    w0 = KEEP.setdefault(p.name, p.size); k = np.array(w0) / np.array(p.size); p.m = Mesh(p.m.v, p.m.f, p.m.t * k, p.m.ft); p.size = w0; c = p.more.get('cloth')
    if c: p.more['cloth'] = Mesh(c.v, c.f, c.t * k, c.ft)
    return p
def behind(v, f, thick):
    # Which way in from every point, and how far, so that an inside follows its outside into every fold and never comes out through another.
    n = normals(v, f); N = len(v); e = np.concatenate([f[:, [i, (i + 1) % 4]] for i in range(4)]); e = np.concatenate([e, e[:, ::-1]]); c = np.maximum(np.bincount(e[:, 0], minlength=N), 1)[:, None]; ns = n.copy(); tree = cKDTree(v)
    for _ in range(8): ns = np.stack([np.bincount(e[:, 0], ns[e[:, 1], j], N) for j in range(3)], 1) / c * .7 + ns * .3
    ns /= np.maximum(np.linalg.norm(ns, axis=1, keepdims=True), 1e-9); t = np.full(N, thick)
    for _ in range(8): b = v - ns * t[:, None]; d, i = tree.query(b, 12); h = ((b[:, None] - v[i]) * n[i]).sum(2); bad = ((h > -.0014) & (d < max(.015, thick))).any(1); t[bad] *= .62
    for _ in range(2): q = t.copy(); np.minimum.at(q, e[:, 0], t[e[:, 1]]); t = q      # as thin all round a tight place as in it, and then evenly thicker away from it
    for _ in range(5): t = np.minimum(t, np.bincount(e[:, 0], t[e[:, 1]], N) / c[:, 0]) * .5 + np.bincount(e[:, 0], t[e[:, 1]], N) / c[:, 0] * .5
    return ns, t
def stiff(name, g, m, mat, thick=.007, **more):
    # A sheet of marble: an outside, and an inside a little way behind it.
    m = eased(despiked(m)); m, n_ = withdrawn(m); u, i = np.unique(m.f, return_inverse=True); f = i.reshape(-1, 4); v = m.v[u]; N = len(v); ns, t = behind(v, f, thick); b = v - ns * t[:, None]; q, i = np.unique(m.ft, return_inverse=True); ft = i.reshape(-1, 4); tt = m.t[q]; E = np.concatenate([f[:, [j, (j + 1) % 4]] for j in range(4)]); Et = np.concatenate([ft[:, [j, (j + 1) % 4]] for j in range(4)]); key = np.sort(E, 1); _, inv, cnt = np.unique(key[:, 0].astype(np.int64) * N + key[:, 1], return_inverse=True, return_counts=True); k = cnt[inv] == 1; E, Et = E[k], Et[k]
    M2 = Mesh(np.concatenate([v, b]), np.concatenate([f, f[:, ::-1] + N, np.stack([E[:, 1], E[:, 0], E[:, 0] + N, E[:, 1] + N], 1)]), tt, np.concatenate([ft, ft[:, ::-1], np.stack([Et[:, 1], Et[:, 0], Et[:, 0], Et[:, 1]], 1)])); r0, rn = g.m.v[u], g.m.n[u]; return kept(Part(name, M2, g.size, mat, 'Root', cloth=Mesh(v, f, tt, ft), frame=True, carry=dict(rest=r0.astype(np.float32), restn=rn.astype(np.float32), hollow=folds(v, f)), **more))
def flesh_rest(c): return dict(rest=c.v.astype(np.float32), restn=c.n.astype(np.float32))
def flesh_piece(man, B, body, name, pick, mat, dense, fine=1):
    p = man.piece(name, pick, mat, dense=dense, fine=fine, carry={}, gather=True); names = list(body.R); ix = {k: i for i, k in enumerate(names)}; w = p.bone(p.m.v, B, ix); w[:, ix['Head']] += w[:, ix['Jaw']]; w[:, ix['Jaw']] = 0; w /= np.maximum(w.sum(1, keepdims=True), 1e-9); c = p.more['cloth']; d, i = cKDTree(p.m.v).query(c.v, 3); k = 1 / (d + 1e-5); k /= k.sum(1, keepdims=True); wc = (w[i] * k[..., None]).sum(1); p.more['carry'].update(flesh_rest(c)); p.more['cloth'] = Mesh(body.carry(c.v, wc, names, flesh=True), c.f, c.t, c.ft); p.m = Mesh(body.carry(p.m.v, w, names, flesh=True), p.m.f, p.m.t, p.m.ft); p.bone = 'Root'; return p
def limb_(man, B, body, name, mat):
    # An arm from above its elbow, for a sleeve slides; or a foot, for under a hem.
    g = 1 if name[-1] == 'L' else -1; return flesh_piece(man, B, body, name, (lambda c: c[:, 0] * g > .345) if name.startswith('hand') else (lambda c: (c[:, 2] < .115) & (c[:, 0] * g > 0)), mat, 1.35 if name.startswith('hand') else .8)
def ringed(P, c, up, pad):
    # The cord's way round something pleated: out over the ridges, never down into a fold.
    x = unit(np.cross(up, (0, 1., .01))); y = np.cross(up, x); q = P - c; a = np.arctan2(q @ y, q @ x); r = np.hypot(q @ x, q @ y); h = q @ up; A = np.linspace(-pi, pi, 121)[:-1]; R = np.array([np.max(r[abs((a - z + pi) % (2 * pi) - pi) < .13], initial=.03) for z in A]); Hh = np.array([np.mean(h[abs((a - z + pi) % (2 * pi) - pi) < .13]) for z in A]); roll = lambda v, k: np.convolve(np.concatenate([v[-k:], v, v[:k]]), np.ones(2 * k + 1) / (2 * k + 1), 'valid'); R, Hh = roll(R, 4) + pad, roll(Hh, 6); return lambda z: c + np.interp(z, A, R, period=2 * pi) * (cos(z) * x + sin(z) * y) + np.interp(z, A, Hh, period=2 * pi) * up


def hung(a, b, l, tassel, out_, side, tree, gp, gn, n=30):
    # The end of a cord: out of its knot at a, over the edge of it at b, and from there hanging, with a tassel on it, down the front of the gown. A chain of points let go a little way out
    # from him, to come back against the cloth and lie still. Gives the cord, and which way the tassel hangs.
    k = max(4, round(tassel / l * n)); N = n + k; s = np.concatenate([np.linspace(0, l, n), l + tassel * np.arange(1, k + 1) / k]); L = np.diff(s); x = b + out_ * (.35 * s)[:, None] + side * (.05 * s)[:, None] - np.array((0, 0, 1.)) * (.93 * s)[:, None]; old = x.copy(); gap = np.where(np.arange(N) >= n, .0195, .0100); m = np.where(np.arange(N) >= n, .35, 1.); m[0] = 0; dt = 1 / 240.
    for it in range(720):
        v = (x - old) * .985; old = x.copy(); x = x + v * (m > 0)[:, None]; x[1:, 2] -= 9.8 * dt * dt
        for _ in range(14):
            for r in (0, 1):
                i = np.arange(r, N - 1, 2); d = x[i + 1] - x[i]; h = np.linalg.norm(d, axis=1); w = m[i] + m[i + 1]; c = ((h - L[i]) / np.maximum(h, 1e-9) / w)[:, None] * d; x[i] += c * m[i][:, None]; x[i + 1] -= c * m[i + 1][:, None]
            x[0] = b; i = np.arange(1, N - 1); mid = (x[i - 1] + x[i + 1]) / 2; x[i] += (mid - x[i]) * .04 * (m[i] > 0)[:, None]      # it is rope, and does not bend like thread
        d, i = tree.query(x, 4); w = 1 / (d + 1e-4); w /= w.sum(1, keepdims=True); nn = (gn[i] * w[..., None]).sum(1); nn /= np.maximum(np.linalg.norm(nn, axis=1, keepdims=True), 1e-9); h = (((x[:, None] - gp[i]) * nn[:, None]).sum(2) * w).sum(1); hit = (h < gap) & (d[:, 0] < .06); hit[0] = False; x[hit] += nn[hit] * np.minimum(gap - h, .01)[hit][:, None]; old[hit] += (x[hit] - old[hit]) * .35
    x[0] = b; q = np.concatenate([curve([a, (a + b) / 2 + out_ * .004, b], 5)[:-1], x[:n]]); return q, unit(x[-1] - x[n - 1])
def statue(man, B, G, name, body, o):
    # One figure's parts, in a man's metres.
    o = dict(o); o['gown'] = tucked(o['gown'], {S: o['sleeve' + S] for S in 'LR'}, holes(G['gown'], o['gown'])); P = []; mw = mended(WOUNDS); rest_ = dict(cracked=mw); w = lambda t: t['w']; r = np.random.default_rng(31)
    cg, gg = hemmed(lambda t: [(t['x'], t['h'] - t['y'])]); P.append(stiff('gown', G['gown'], o['gown'], marble(cut=cg, gild=gg, green=.36, fold=.8), dense=1., **rest_)); cs, gs = hemmed(lambda t: [(t['x'], t['h'] - t['y'])])
    for S in 'LR': P.append(stiff('sleeve' + S, G['sleeve' + S], o['sleeve' + S], marble(cut=cs, gild=gs, fold=.8), dense=1., **rest_))
    cm, gm = hemmed(lambda t: [(t['y'], np.where(t['y'] > .20 * SCALE, t['x'], 9.)), (t['y'], np.where(t['y'] > .20 * SCALE, t['w'] - t['x'], 9.)), (t['x'], t['h'] - t['y'])]); P.append(stiff('mantle', G['mantle'], o['mantle'], marble(cut=cm, gild=gm, green=.40, fold=.8), dense=1., **rest_)); stone = marble()
    for S in 'LR': P.append(limb_(man, B, body, 'hand' + S, stone)); P[-1].more['cracked'] = mw
    for S in 'LR': P.append(limb_(man, B, body, 'foot' + S, marble(green=.5)))
    P.append(flesh_piece(man, B, body, 'under', lambda c: (c[:, 2] > 1.12) & (c[:, 2] < 1.50) & (abs(c[:, 0]) > .085) & (abs(c[:, 0]) < .36), marble(), .30))      # what one sees of him where the sleeve goes in under the mantle
    # The cord under the breast, twice round and knotted; its ends down the front, each in a tassel.
    gw = o['gown']; C = G['gown'].C; ring = gw.v[G['gown'].belt * C:(G['gown'].belt + 1) * C]; near_ = gw.v[(G['gown'].belt - 1) * C:(G['gown'].belt + 2) * C]; c = ring.mean(0); up = body.R['Spine'] @ np.array((0, 0, 1.)); path = ringed(near_, c, up, .0085); rope = marble(cut=twisted)
    mu = np.unique(o['mantle'].f); mp, mn = o['mantle'].v[mu], o['mantle'].n[mu]; mt = cKDTree(mp); mn = mn if ((mp - c) * (1, 1, 0) * mn).sum() > 0 else -mn
    def under(q, gap):
        # Behind it lies under the mantle.
        for _ in range(3): d, i = mt.query(q, 6); h = ((q[:, None] - mp[i]) * mn[i]).sum(2).max(1); nn = mn[i].mean(1); nn /= np.linalg.norm(nn, axis=1, keepdims=True); q = q - nn * (np.maximum(0, h + gap) * (d[:, 0] < .06))[:, None]
        for _ in range(3): q = (np.roll(q, 1, 0) + 2 * q + np.roll(q, -1, 0)) / 4
        return q
    for i, s in enumerate((.0100, -.0100)): q = under(np.array([path(z) + up * (s + .0022 * sin(3 * z + i)) for z in np.linspace(-pi, pi, 97)[:-1]]), .024); m, sz = tube(q, .0098, 9, closed=True, up=tuple(up)); P.append(kept(Part(f'cord{i}', m, sz, rope, 'Root', dense=.8)))
    front = [z for z in np.linspace(-pi, pi, 240)]; pt = np.array([path(z) for z in front]); fwd = body.R['Hips'] @ np.array((-.30, -1., 0)); k0 = pt[((pt - c) @ fwd).argmax()]; out_ = unit(k0 - c - up * ((k0 - c) @ up)); sd = np.cross(out_, up); kn = k0 + out_ * .010; t = np.linspace(0, 2 * pi, 44)[:-1]; m, sz = tube(kn + .0150 * (np.sin(t) + 1.35 * np.sin(2 * t))[:, None] * sd * .62 + .0150 * (np.cos(t) - 1.35 * np.cos(2 * t))[:, None] * up * .62 + .0100 * -np.sin(3 * t)[:, None] * out_, .0092, 9, closed=True, up=tuple(out_)); P.append(kept(Part('knot', m, sz, rope, 'Root', dense=.8))); us = np.unique(gw.f); gt, gn = cKDTree(gw.v[us]), gw.n[us]; gp = gw.v[us]
    def outside(p, gap):
        for _ in range(3): d, i = gt.query(p, 8); i = np.minimum(i, len(gp) - 1); h = ((p[:, None] - gp[i]) * gn[i]).sum(2).min(1); nn = gn[i].mean(1); nn /= np.linalg.norm(nn, axis=1, keepdims=True); p = p + nn * np.maximum(0, gap - h)[:, None]
        return p
    for i, (x, l) in enumerate(((.016, .50), (-.018, .37))):
        q, end = hung(kn + sd * x * .5, kn + sd * x * 1.6 + out_ * .013 - up * .030, l, .092, out_, sd * np.sign(x), gt, gp, gn)
        m, sz = tube(q, .0078, 8, up=tuple(out_)); P.append(kept(Part(f'end{i}', m, sz, rope, 'Root', dense=.8))); m, sz = turned([(.0030, .010), (.0120, .006), (.0150, -.004), (.0125, -.014), (.0100, -.020), (.0130, -.026), (.0175, -.050), (.0190, -.082), (.0165, -.092), (.0020, -.088)][::-1], 16, q[-1] - end * .004, -end, tuple(unit(sd - end * (sd @ end)))); P.append(kept(Part(f'tassel{i}', m, sz, marble(cut=fringe), 'Root', dense=.9)))
    # What holds the mantle: a boss on either side, and a chain across.
    M_ = o['mantle']; Cm = G['mantle'].C; gold = stuff.gold(lambda t: .0010 * np.cos(np.clip(t['y'] / t['h'], 0, 1) * 40) * (t['y'] / t['h'] > .3) + .0010 * np.abs(np.sin(t['x'] / t['w'] * pi * 12)) * (t['y'] / t['h'] < .55), green=.35); plain = stuff.gold(None, green=.35); B2 = []
    for i, cs_ in enumerate((slice(0, 4), slice(Cm - 4, Cm))): q = np.concatenate([M_.v[j * Cm + np.arange(Cm)[cs_]] for j in range(1, 4)]); p = q.mean(0); nn = np.concatenate([M_.n[j * Cm + np.arange(Cm)[cs_]] for j in range(1, 4)]).mean(0); f_ = body.R['Chest'] @ np.array((0, -1., .25)); nn = unit(nn + 1.4 * f_); p = p + nn * .010; m, sz = turned([(.0265, -.004), (.0275, .002), (.0235, .0065), (.0195, .0050), (.0155, .0085), (.0085, .0105), (.0060, .0145), (.0005, .0160)], 20, p, nn, unit(np.cross(nn, (0, 0, 1.)))); P.append(kept(Part(f'boss{i}', m, sz, gold, 'Root', same='boss0' if i else None, dense=1.4))); B2.append((p, nn))
    a, b = B2[0][0], B2[1][0]; sag = .055; q = np.array([a + (b - a) * u - np.array((0, 0, 1.)) * sag * 4 * u * (1 - u) + (body.R['Chest'] @ np.array((0, -1., 0))) * .012 for u in np.linspace(0, 1, 60)]); q[3:-3] = outside(q[3:-3], .0085); s = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(q, axis=0), axis=1))]); nl = 19
    for i in range(nl): u = np.interp((i + .5) / nl * s[-1], s, np.arange(60)); p = np.array([np.interp(u, np.arange(60), q[:, j]) for j in range(3)]); T = unit(q[min(59, int(u) + 2)] - q[max(0, int(u) - 2)]); fr = unit(body.R['Chest'] @ np.array((0, -1., .1)) - T * ((body.R['Chest'] @ np.array((0, -1., .1))) @ T)); sd2 = np.cross(T, fr); X = sd2 if i % 2 else fr; t = np.linspace(0, 2 * pi, 11)[:-1]; L = s[-1] / nl; m, sz = tube(p + T * (np.cos(t) * L * .74)[:, None] + X * (np.sin(t) * .0058)[:, None], .0021, 5, closed=True, up=tuple(np.cross(T, X))); P.append(kept(Part(f'link{i}', m, sz, plain, 'Root', same='link0' if i else None, dense=.8)))
    # The piece of its plinth that came with it, and what has settled on it since.
    low_ = np.concatenate([gw.v[us][gw.v[us][:, 2] < .10], M_.v[np.unique(M_.f)][M_.v[np.unique(M_.f)][:, 2] < .10]]); c = np.array((*low_[:, :2].mean(0), 0)); A = np.linspace(-pi, pi, 61)[:-1]; an = np.arctan2(low_[:, 1] - c[1], low_[:, 0] - c[0]); R = np.array([np.percentile(np.hypot(*(low_ - c)[abs((an - z + pi) % (2 * pi) - pi) < .16][:, :2].T), 62) if (abs((an - z + pi) % (2 * pi) - pi) < .16).any() else .3 for z in A]); R = np.convolve(np.concatenate([R[-4:], R, R[:4]]), np.ones(9) / 9, 'valid') + .010 + .034 * fbm(np.stack([np.cos(A), np.sin(A), 0 * A], 1).astype(np.float32), 3.1, 4, .65) + .016 * np.sign(np.sin(A * 7 + 1)) * (np.abs(np.sin(A * 3.5)) > .6); prof = [(1., .0), (1.02, .012), (.99, .032), (.965, .046), (.94, .052), (.80, .054), (.50, .058), (.02, .060)]; Q = np.array([[c + (cos(z) * R[i] * k, sin(z) * R[i] * k, h + (.004 * sin(z * 9 + h * 200) if .005 < h < .04 else 0)) for i, z in enumerate(A)] for k, h in prof]); m, sz = grid(Q, closed=True); m = m if m.n[:, 2].sum() > 0 else Mesh(m.v, m.f[:, ::-1], m.t, m.ft[:, ::-1]); P.append(kept(Part('plinth', m, sz, marble(cut=lambda t: .006 * fbm((t['P'] / SCALE).astype(np.float32), 26., 5, .62) * smooth(t['P'][:, 2] / SCALE, .051, .044), green=1.2), 'Root', dense=.7)))
    n0 = 0
    for i in range(400):
        g, key = (gw, 'gown') if r.random() < .55 else (M_, 'mantle'); fs = g.f; j = int(r.integers(len(fs))); row = G[key].row[fs[j, 0]] / G[key].R; 
        if row < .80 or r.random() > (row - .78) / .20: continue
        p = g.v[fs[j]].mean(0); nn = g.n[fs[j]].mean(0); nn = nn / np.linalg.norm(nn); rr = r.uniform(.0045, .0105); 
        if n0 >= 46: break
        nn = unit(nn + r.normal(0, .18, 3)); m, sz = turned([(1.05, -.25), (1.0, .10), (.78, .62), (.52, .98), (.40, .92), (.30, .45), (.02, .35)], 8, (0, 0, 0), (0, 0, 1), (1, 0, 0)); X = unit(np.cross(nn, (.3, .1, 1.))); Y = np.cross(nn, X); m = Mesh((m.v * rr) @ np.stack([X, Y, nn]) + p + nn * .004, m.f, m.t * .010, m.ft); P.append(kept(Part(f'barnacle{n0}', m, (sz[0] * .010, sz[1] * .010), shellwhite, 'Root', same='barnacle0' if n0 else None, dense=1.6))); n0 += 1
    return P
def rubble(t): P = np.stack([t['x'], t['y'], 0 * t['x']], 1).astype(np.float32) / SCALE; a, b, c = fbm(P + 31, 60., 5, .62), fbm(P + 37, 340., 3, .6), fbm(P + 7, 14., 5, .55); return dict(col=ramp(np.clip(.60 + .26 * a + .40 * b + .12 * c, 0, 1), (0., '8a8679'), (.45, 'cdc9bd'), (1., 'f6f3ea')), rough=np.clip(.66 + .2 * b, .3, .95), H=(.0019 * a + .0010 * b + .0016 * c))
def unseen(t):
    # The inside of it: as the point left it when it was hollowed out, and dark with what has stood in there.
    P = np.stack([t['x'], t['y'], 0 * t['x']], 1).astype(np.float32) / SCALE; a, b, c, d = fbm(P + 71, 9., 5, .55), fbm(P + 73, 55., 4, .6), fbm(P + 79, 330., 3, .6), fbm(P + 83, 22., 4, .6); g = smooth(cells(P * np.array((1., .42, 1.), np.float32) + .02 * d[:, None], 62., .9)[0], .62, .12); e = smooth(cells(P * np.array((.8, 1., 1.), np.float32) + 5, 130., 1.)[0], .30, .08) * smooth(d, .0, .25)
    col = ramp(np.clip(.44 + .34 * a + .12 * b + .16 * c - .10 * g, 0, 1), (0., '2b2721'), (.5, '5d574b'), (1., '968e7c')); col = mix(col, srgb('3b2c1c')[None], smooth(fbm(P + 91, 6., 4, .6), .10, .40) * .45); return dict(col=mix(col, srgb('17140f')[None], e * .7), rough=np.clip(.80 + .12 * c, .5, .98), H=.0011 * b + .0006 * c - .0017 * g - .0010 * e)
def shellwhite(t): v = t['y'] / t['h']; a = fbm(t['q'] * 6, 90., 4, .6); g = np.abs(np.sin(t['x'] / t['w'] * pi * 8 + .8 * a)); return dict(col=mix(ramp(np.clip(.5 + .5 * a + .3 * (v - .5), 0, 1), (0., '6b6655'), (.6, 'b3ac96'), (1., 'd8d2bd')), srgb('0d0c09')[None], smooth(v, .78, .95) * .95), rough=.72 + .1 * a, H=.0009 * g * smooth(v, .75, .6))
def seen_only(P, least=.012):
    # Whatever nobody could ever see from anywhere is not there: the gown under the mantle, the inside of every fold. And how much of the sky the rest of it sees, for the paint.
    from export import hidden
    all_ = [(p.m.v, p.m.f) for p in P]; V = np.concatenate([p.m.v for p in P]); N = np.concatenate([p.m.n for p in P]); a = hidden(all_, V, N, rays=96, size=1100); o = 0
    for p in P:
        n = len(p.m.v); s_ = a[o:o + n].astype(np.float32); o += n; c = p.more.get('cloth')
        if not c: c = p.m; p.more.update(cloth=p.m, frame=True)      # painted whole all the same: the sheet is one for every pose
        n0 = len(c.v); k = 1 if p.more.get('frame') else 3; d, i = cKDTree(p.m.v[:n0]).query(c.v, k); p.more['carry'] = {**(p.more.get('carry') or {}), 'sky': s_[i] if k == 1 else s_[i].mean(1)}
        if n < 200: continue
        near_ = s_[p.m.f].max(1) > least; hot = np.zeros(n, bool); hot[p.m.f[near_]] = True; k = hot[p.m.f].any(1)      # and one more row, for the look round a corner
        if k.all() or not k.any(): continue
        f, ft = p.m.f[k], p.m.ft[k]; u, i = np.unique(f, return_inverse=True); p.m = Mesh(p.m.v[u], i.reshape(-1, 4), p.m.t, ft)
    return P
FACING = dict(Calm=['FaceAwake', 'FaceHowl'], Awake=['FaceCalm', 'FaceHowl'], Howl=['FaceCalm', 'FaceAwake'])


OFF = 'rubble', 'unseen'
class Whole:
    # Everything that was cut, kept between one look and the next (/tmp) until a source changes.
    def __init__(s, names=None):
        s.man = model(); s.B, s.K = stand(s.man); s.G = wardrobe(s.man, s.B); src = max(os.path.getmtime(p) for p in (os.path.join(OWN, 'figure.py'), os.path.join(OWN, '..', 'drape.py'), os.path.join(OWN, '..', 'sculpt', 'cloth.c'))); s.o = {}
        for k in names or s.K:
            f = f'/tmp/saint_{k}.pkl'
            if os.path.exists(f) and os.path.getmtime(f) > src: s.o[k] = {n: Mesh(*q) for n, q in pickle.load(open(f, 'rb')).items()}; continue
            o = carve(s.man, s.B, s.G, s.K[k], name=k); pickle.dump({n: (m.v, m.f, m.t, m.ft) for n, m in o.items()}, open(f, 'wb')); s.o[k] = o; print('carved', k, flush=True)
    def figure(s, k, size, floor=0.):
        P = statue(s.man, s.B, s.G, k, s.K[k], s.o[k]); P = seen_only(P)
        for q, mat, tall in ((OFF[0], rubble, .15), (OFF[1], unseen, .30)): m, sz = grid([[(x, 0, y) for x in np.linspace(0, .42, 3)] for y in np.linspace(0, tall, 3)]); P.append(kept(Part(q, Mesh(m.v * 1e-5 + (0, 0, 1.), m.f, m.t, m.ft), sz, mat, 'Root', cloth=m, frame=True, dense=1.2)))      # no part of him: what the stone looks like where it breaks, and where nobody has ever seen it
        B = larger(P, {'Root': (np.zeros(3), np.array((0, .2, 0)), '')}, SCALE); C = Creature(k, B, {'Stone': (P, size)}); C.cull = ('Stone',); return C
    def heads(s, size): F = faces(s.man, s.B); H = locks(s.man, s.B) + halo(s.B); [setattr(p, 'apart', 'Face' + k) for k, v in F.items() for p in v]; A = [p for v in F.values() for p in v] + H; [setattr(p, 'bone', 'Root') for p in A]; B = larger(A, {'Root': (np.zeros(3), np.array((0, .2, 0)), '')}, SCALE); return Creature('Head', B, {'Head': (A, size)})
    def crown(s, k):
        # Where the head sits on a figure: a turn and a place, for something cut round the rest pose.
        b = s.K[k]; R = b.R['Head']; return R, (b.p['Head'] - R @ s.B['Head'][0]) * SCALE
VIEWS = dict(three=((-1.9, -3.9, 2.0), (0, -.12, 1.14), (800, 1000), 2.02), front=((0, -4.6, 1.6), (0, -.1, 1.14), (800, 1000), 2.02), back=((1.9, 3.9, 2.2), (0, .05, 1.12), (800, 1000), 2.02), side=((-4.4, -.6, 1.7), (0, -.1, 1.14), (800, 1000), 2.02), other=((2.4, -3.7, 1.7), (0, -.12, 1.14), (800, 1000), 2.02), bust=((-.9, -2.5, 2.05), (0, -.12, 1.72), (900, 1000), .92), hem=((-1.3, -3.0, 1.0), (-.05, -.15, .30), (900, 1000), 1.05), low=((-.9, -2.6, .35), (0, -.12, 1.25), (800, 1000), 2.02), high=((-1.2, -2.6, 4.2), (0, -.12, 1.10), (800, 1000), 1.9), cuff=((-1.4, -2.4, 1.5), (-.25, -.35, 1.35), (900, 1000), .60), neck=((-.5, -2.5, 1.9), (0, -.12, 1.62), (1000, 1000), .50), shoulder=((1.4, -1.6, 2.4), (.20, -.02, 1.62), (1000, 1000), .55))
def seen(C, Hd, W, k, views, ss=1):
    R, at = W.crown(k); L = C.look(None); hd = [(p[0] @ R.T.astype(np.float32) + at.astype(np.float32), p[1], p[2] @ R.T.astype(np.float32), p[3], p[4], p[5]) for p in Hd.look(None, hide=FACING[FACES[k]])]
    for p in hd: p[5].tan = p[5].tan @ R.T.astype(np.float32)
    return [cv2.resize(im, (int(im.shape[1] * 900 / im.shape[0]), 900)) for im in (studio(L + hd, np.array(e, float), np.array(a, float), res=r, ortho=o, ss=ss, shadows=2048) for e, a, r, o in (VIEWS[n] for n in views))]


# ---- In pieces ----------------------------------------------------------------------------------------------------------------------------------------------------
RIM = [(-180, .80), (-150, .92), (-120, 1.02), (-95, .90), (-70, .84), (-45, .60), (-20, .50), (0, .44), (18, .52), (40, .66), (65, .92), (90, 1.00), (120, .86), (150, .74), (180, .80)]      # how high the cage still stands, all the way round (degrees from the front toward its left): lowest where it came out
def cells_of(rest):
    # Which cell of the net it was mended along each point lies in.
    import head as H_
    if H_._net is None: net(np.zeros((1, 3), np.float32))
    P = rest.astype(np.float32); Q = (P + .018 * np.stack([fbm(P + k * 9, 9., 4, .6) for k in range(3)], 1)).astype(float); return Q, H_._net.query(Q)[1], np.asarray(H_._net.data)
AREA = {'gown': 16, 'mantle': 20, 'sleeveL': 9, 'sleeveR': 9}
def pieces(W, k='StanceBreak', seed=6, stands=True, area=AREA, names=('Shard', 'Heap')):
    # The figure as it stands when it gives way: what stays standing for a breath longer (the husk: a cage with nobody in it), the lumps that breaks into in its turn (the heap), and all that flies at once. Each a thing with a face, a back and the raw stone between.
    # stands: whether any of it stands at all; if not, everything flies.
    # Gives (name, mesh in texture places, sheet). They wear the statue's own two sheets; where they broke, a corner of the first kept for that.
    C = W.figure(k, 256); P = {p.name: p for p in C.sheets['Stone'][0]}; kit.pack(C.sheets['Stone'][0], UVS, gap=16); r = np.random.default_rng(seed); patch = _patch(P); out = []; o = W.o[k]; body = W.K[k]; ax = (body.p['Hips'] * .5 + body.p['Spine'] * .5)[:2] * (1, 1); wrap = lambda v: np.degrees(np.arctan2(v[:, 0] - ax[0], -(v[:, 1] - ax[1]))); ra, rz = np.array(RIM).T
    def sheet(name): p = P[name]; return lambda t: kit.where(p, t * SCALE)
    lay = []
    for g in ('gown', 'mantle', 'sleeveL', 'sleeveR'): m = o[g]; u = np.unique(m.f); Q, i, N = cells_of(W.G[g].m.v[u]); lay.append((g, u, Q, i))
    # Cells that stand, cells that fly: by where their middles have come to be.
    up = {}
    for g, u, Q, i in lay:
        v = o[g].v[u]; hi = v[:, 2] - np.interp(wrap(v), ra, rz) / 1.0 + (0 if stands else 9)
        for j in np.unique(i): a = up.setdefault((g, int(j)), []); a.append(hi[i == j].mean())
    sheets_ = {}
    def take(g, keep, thick, fine=1, rank=None):
        if (g, thick, fine) not in sheets_:
            m = eased(o[g]); u, i = np.unique(m.f, return_inverse=True); f = i.reshape(-1, 4); q, j = np.unique(m.ft, return_inverse=True); rest = W.G[g].m.v[u]; m = Mesh(m.v[u], f, m.t[q], j.reshape(-1, 4)); at = rest
            for _ in range(fine): from human import spread; at = spread(at, m.f, None); m = finer(m)
            Q, _, N = cells_of(at); sheets_[g, thick, fine] = (Q, N, *behind(m.v, m.f, thick), Mesh(m.v, m.f, sheet(g)(m.t), m.ft))
        Q, N, ns, t, sh = sheets_[g, thick, fine]; s_ = among(Q, N, np.array(sorted(keep)))
        if rank is not None: g_ = cut(sh, s_, t, n=ns, rough_=.12, least=6, patch=patch, rank=rank); return g_[0] if g_ is not None else None
        # Whatever still stands stands on the floor: what is left hanging beside it is not there.
        L = []
        for r_ in range(12):
            g_ = cut(sh, s_, t, n=ns, rough_=.12, least=30, patch=patch, rank=r_)
            if g_ is None: break
            if g_[0].v[:, 2].min() < .10: L.append(g_[0])
        return kit.fuse(L)
    def limb(n):
        # Broken off: a hand a little way up from its wrist (or as far as the sleeve has slid), a foot at the ankle, both of them stone right through.
        q = limb_(W.man, W.B, body, n, None).m; S = n[-1]; J = ('Hand', 'Forearm') if n.startswith('hand') else ('Foot', 'Shin'); a, d = body.p[J[0] + S], unit(body.p[J[0] + S] - body.p[J[1] + S]); deep = .030
        if n.startswith('hand'): z = o['sleeve' + S].v - a; h = z @ d; by = np.linalg.norm(z - np.outer(h, d), axis=1) < .085; deep = float(np.clip(.015 - h[by].max(), .044, .20)) if by.any() else .20
        s = -((q.v - a) @ d) - deep + .014 * fbm(q.v.astype(np.float32) + 3, 24., 4, .6); return stub(Mesh(q.v, q.f, P[n].uv, q.ft), s, patch)
    solid_ = lambda ns: [Mesh(P[n].m.v / SCALE, P[n].m.f, P[n].uv, P[n].m.ft) for n in ns]; base = [n for n in P if n == 'plinth' or n.startswith('barnacle') and P[n].m.v[:, 2].mean() / SCALE < .06]; low_ = [n for n in P if n.startswith('foot')]
    if stands: stand_ = [take(g, [j for (g2, j), a in up.items() if g2 == g and a[0] < 0], th) for g, th in (('gown', .026), ('mantle', .022))]; out.append(('Husk', kit.fuse(stand_ + solid_(low_ + base + [n for n in P if n.startswith('barnacle') and n not in base and P[n].m.v[:, 2].mean() / SCALE < .42])), 'Saint_Stone'))
    out.append((('' if stands else k + '_') + 'Base', kit.fuse(solid_(base)), 'Saint_Stone')); n = 0
    def lumps(g, th, which, many, name):
        # Cells gathered into lumps, a seed for each as far from the others as may be.
        nonlocal n
        loose = np.array(which); _, _, N = cells_of(np.zeros((1, 3))); pt = N[loose]; pk = [int(r.integers(len(loose)))]; dd = np.linalg.norm(pt - pt[pk[0]], axis=1)
        for _ in range(many - 1): pk.append(int(dd.argmax())); dd = np.minimum(dd, np.linalg.norm(pt - pt[pk[-1]], axis=1))
        lump = cKDTree(pt[pk]).query(pt)[1]
        for l in range(len(pk)):
            for r_ in range(8):      # every bit that hangs together is a piece of its own
                m = take(g, loose[lump == l].tolist(), th, 0, r_)
                if m is None or np.linalg.norm(np.cross(m.v[m.f[:, 2]] - m.v[m.f[:, 0]], m.v[m.f[:, 3]] - m.v[m.f[:, 1]]), axis=1).sum() / 4 < .0045: break
                out.append((f'{name}_{n:02d}', m, 'Saint_Stone')); n += 1
    Shard = names[0]
    if stands:
        # The cage itself, when it goes: heavier lumps, and the feet.
        for g, th, many in (('gown', .024, 13), ('mantle', .020, 13)): lumps(g, th, [j for (g2, j), a in up.items() if g2 == g and a[0] < 0], many, names[1])
        for q in low_: out.append((f'{names[1]}_{n:02d}', limb(q), 'Saint_Stone')); n += 1
        n = 0
    for g, th in (('gown', .017), ('mantle', .016), ('sleeveL', .013), ('sleeveR', .013)): lumps(g, th, [j for (g2, j), a in up.items() if g2 == g and (a[0] >= 0 or g.startswith('sleeve'))], area[g], Shard)
    if not stands:
        for q in low_: out.append((f'{Shard}_{n:02d}', limb(q), 'Saint_Stone')); n += 1
    whole = lambda names: kit.fuse([Mesh(P[a].m.v / SCALE, P[a].m.f, P[a].uv, P[a].m.ft) for a in names])
    for S in 'LR': out.append((f'{Shard}_Hand{S}', limb('hand' + S), 'Saint_Stone')); n += 1
    for names in (['boss0', 'boss1'] + [a for a in P if a.startswith('link')], ['cord0', 'cord1', 'knot'], ['end0', 'tassel0'], ['end1', 'tassel1']): out.append((f'{Shard}_{n:02d}', whole(names), 'Saint_Stone')); n += 1
    # The head: the face in five, the hair in lumps, the halo in two.
    Hd = W.heads(256); H = {p.name: p for p in Hd.sheets['Head'][0]}; kit.pack(Hd.sheets['Head'][0], UVH, gap=12); R, at = W.crown(k); q = H['face' + FACES[k]]; f = Mesh(q.m.v / SCALE, q.m.f, q.uv, q.m.ft); z, x = f.v[:, 2], f.v[:, 0]; hz = W.B['Head'][0][2]; w = f.v.astype(np.float32); wob = .010 * fbm(w, 22., 4, .6); mid = x - .012 + wob + .018 * np.sin(z * 60); brow = z - (hz + .075) + wob * 1.5 + .3 * x; jaw = z - (hz - .012) + wob + .2 * abs(x); neck_ = z - (hz - .075) + wob; ns = f.v - (0, W.B['Head'][0][1] + .02, hz + .05); ns = ns * (1, 1, .4); ns /= np.linalg.norm(ns, axis=1, keepdims=True)
    for s_ in (np.maximum(-brow, mid), np.maximum(-brow, -mid), np.maximum(np.maximum(brow, -jaw), mid), np.maximum(np.maximum(brow, -jaw), -mid), np.maximum(jaw, -neck_), neck_):
        g_ = cut(f, s_, .014, n=ns, one=True, rough_=.15)      # the head's own sheet has no broken corner: its walls are its own skin, pinched
        if g_ is None: continue
        m = g_[0]; inside_ = m.t[:, 1] > g_[2]; tt = f.t; back = _wall_uv(f, m, g_); out.append((f'{Shard}_{n:02d}', Mesh(m.v @ R.T + at / SCALE, m.f, back, m.ft), 'Saint_Head')); n += 1
    names = [a for a in H if a.startswith(('lock', 'brow')) or a == 'cap']; pt = np.array([H[a].m.v.mean(0) for a in names]); pk = [0]; dd = np.linalg.norm(pt - pt[0], axis=1)
    for _ in range(6): pk.append(int(dd.argmax())); dd = np.minimum(dd, np.linalg.norm(pt - pt[pk[-1]], axis=1))
    lump = cKDTree(pt[pk]).query(pt)[1]; hang = lambda a: Mesh(a.m.v / SCALE @ R.T + at / SCALE, a.m.f, a.uv, a.m.ft)
    for l in range(7): out.append((f'{Shard}_{n:02d}', kit.fuse([hang(H[a]) for a, q in zip(names, lump) if q == l]), 'Saint_Head')); n += 1
    out.append((f'{Shard}_{n:02d}', kit.fuse([hang(H[a]) for a in H if a.startswith(('halo', 'ray', 'boss', 'spoke', 'stem'))]), 'Saint_Head')); return [(a, Mesh(m.v * SCALE, m.f, m.t, m.ft), b) for a, m, b in out]
HOLE = (-.115, -.265, 1.265), .088      # where the arm comes through, while it holds itself shut: its right breast; and how wide
def breached(W, k='StanceHold'):
    # The same figure with a hole struck in it from within, and what was in the hole.
    C = W.figure(k, 256); parts = C.sheets['Stone'][0]; P = {p.name: p for p in parts}; kit.pack(parts, UVS, gap=16); patch = _patch(P); g = W.G['gown']; m = eased(W.o[k]['gown']); u, i = np.unique(m.f, return_inverse=True); f = i.reshape(-1, 4); q, j = np.unique(m.ft, return_inverse=True); rest = g.m.v[u]; Q, c, N = cells_of(rest); at, r = np.array(HOLE[0]), HOLE[1]; v = m.v[u]; gone = np.unique(c[np.linalg.norm(v - at, axis=1) < r]); all_ = np.unique(c); ns, t = behind(v, f, .019); uv = kit.where(P['gown'], m.t[q] * SCALE); sheet = Mesh(v, f, uv, j.reshape(-1, 4)); keep = np.setdiff1d(all_, gone); whole = cut(sheet, among(Q, N, keep), t, n=ns, rough_=.15, patch=patch)[0]; whole = Mesh(whole.v * SCALE, whole.f, whole.t, whole.ft)
    from export import hidden
    others = [p for p in parts if p.name not in ('gown', 'under', *OFF)]; a = hidden([(p.m.v, p.m.f) for p in others] + [(whole.v, whole.f)], whole.v, whole.n, rays=96, size=1100); hot = np.zeros(len(whole.v), bool); hot[whole.f[a[whole.f].max(1) > .012]] = True; k_ = hot[whole.f].any(1); whole = Mesh(whole.v, whole.f[k_], whole.t, whole.ft[k_]); out = [('StanceBreach', kit.fuse([Mesh(p.m.v, p.m.f, p.uv, p.m.ft) for p in others] + [whole]), 'Saint_Stone')]; n = 0
    for x in gone:
        c_ = cut(finer(sheet), among(cells_of(finer(Mesh(rest, f, m.t[q], j.reshape(-1, 4))).v)[0], N, [x]), .017, one=True, rough_=.15, patch=patch)
        if c_ is None or np.ptp(c_[0].v, 0).max() < .03: continue
        z = c_[0]; out.append((f'Chip_{n:02d}', Mesh(z.v * SCALE, z.f, z.t, z.ft), 'Saint_Stone')); n += 1
    return out
def _patch(P):
    # Where on the sheet those two lie, for cut(): the middle of each, and how many texels a metre has there.
    out = []
    for n in OFF: q = P[n].uv; c = (q.min(0) + q.max(0)) / 2; h = np.ptp(q, axis=0) * .44; w = P[n].size[0]; d = float(max(np.ptp(q[:, 0]), np.ptp(q[:, 1])) / w); out += [c[0] - h[0], c[1] - h[1], c[0] + h[0], c[1] + h[1]] + ([d * SCALE] if n == OFF[0] else [])
    return tuple(float(x) for x in out)
def _wall_uv(f, m, g_):
    # cut() gives the walls and the front a cloth of their own when there is no patch: give every corner back a place on the sheet, by the nearest point of the face it was cut from.
    tree = cKDTree(f.v); c = np.zeros((len(m.t), 3)); c[m.ft.ravel()] = m.v[m.f.ravel()]; i = tree.query(c)[1]; uv = np.zeros((len(f.v), 2)); uv[f.f.ravel()] = f.t[f.ft.ravel()]; return uv[i]


# ---- For the engine ----------------------------------------------------------------------------------------------------------------------------------------------
UVS, UVH = (4096, 4096), (2048, 2048)
def export(out, only=None):
    import export as X; from scene import flatten
    os.makedirs(out, exist_ok=True); X.OUT = out; T = time.time(); W = Whole(); d, about = {}, []; note = dict(poses={}, scale=SCALE)
    def put(name, sheet, m):
        u, i = np.unique(m.f, return_inverse=True); q, j = np.unique(m.ft, return_inverse=True); k = len(about); about.append((name, sheet)); d.update({f'v{k}': m.v[u].astype(np.float32), f'n{k}': m.n[u].astype(np.float32), f'f{k}': i.reshape(-1, 4).astype(np.int32), f't{k}': m.t[q].astype(np.float32), f'ft{k}': j.reshape(-1, 4).astype(np.int32)})
    def one(parts): return kit.fuse([Mesh(p.m.v, p.m.f, p.uv, p.m.ft) for p in parts if p.name not in OFF])
    def laid(parts, R, z, name, glow):
        N = flatten(parts, R, z); h, w = R['hit'].shape; g = np.ones((h, w), np.float32)
        for p in parts:
            if p.same: continue
            m = p.more['cloth'] if p.more.get('frame') else p.m; r, hit = X.hand(m, kit.where(p, m.t) if m is not p.m else p.uv, (w, h)); g[hit] = r[hit]
        N[..., 1] *= g; H = R['H']; hit = R['hit'].astype(np.float32); bl = cv2.GaussianBlur(H * hit, (0, 0), 6) / np.maximum(cv2.GaussianBlur(hit, (0, 0), 6), 1e-3); ao = np.clip(1 + (H - bl) * 380, .4, 1); bleed(R['hit'], N, ao, px=24); X.save(name, R['col'], N, R['rough'], ao, R['metal'], glow=glow)
    lay = None
    for k in W.K:
        C = W.figure(k, 1024); parts = C.sheets['Stone'][0]; kit.pack(parts, UVS, gap=16); at_ = {p.name: (p.uv.min(0).round(5).tolist(), p.uv.max(0).round(5).tolist()) for p in parts if not p.same}; lay = lay or at_; assert at_ == lay, (k, 'is laid out otherwise', [a for a in lay if lay[a] != at_.get(a)])
        if k == 'Idle': R = kit.paint(parts, UVS); laid(parts, R, UVS, 'Saint_Stone', srgb('ff7a1c')[None, None] * R['data'][..., :1] ** .8); del R
        S = kit.paint(parts, (1024, 1024)); X.png(f'{out}/Saint_{k}_Soil.png', X.eight(tosrgb(S['soil'] / 2))[..., ::-1]); put(k, 'Saint_Stone', one(parts)); R_, p_ = W.K[k].R['Head'], W.K[k].p['Head'] * SCALE; M = np.array(((-1, 0, 0), (0, 0, 1), (0, -1, 0)), float); G = M @ R_ @ M.T; note['poses'][k] = dict(at=(M @ p_).round(5).tolist(), turn=_quat(G), face=FACES[k]); print(k, C.count()['triangles'], round(time.time() - T, 1), flush=True)
    Hd = W.heads(2048); parts = Hd.sheets['Head'][0]; kit.pack(parts, UVH, gap=12); R = kit.paint(parts, UVH); R['col'] = R['col'] * np.clip(R.get('soil', 1.), 0, 1.3) if 'soil' in R else R['col']; laid(parts, R, UVH, 'Saint_Head', R['glow'] + srgb('ff7a1c')[None, None] * (R['data'][..., :1] * (R['metal'][..., None] > .5)) ** .8 * .6)
    for f in ('Calm', 'Awake', 'Howl'): put('Face' + f, 'Saint_Head', one([p for p in parts if getattr(p, 'apart', '') == 'Face' + f and p.name != 'eyeHowlR']))
    put('Crown', 'Saint_Head', one([p for p in parts if not getattr(p, 'apart', '')])); e = next(p for p in parts if p.name == 'eyeHowlR'); c = e.m.v[e.m.v[:, 1] < np.median(e.m.v[:, 1]) + 1].mean(0); r_ = .0085 * SCALE; c = np.array((e.m.v[:, 0].mean(), e.m.v[:, 1].min() + r_, e.m.v[:, 2].mean())); m = one([e]); put('Eye', 'Saint_Head', Mesh(m.v - c, m.f, m.t, m.ft)); note['joint'] = (M @ (W.B['Head'][0] * SCALE)).round(5).tolist(); note['eye'] = (M @ c).round(5).tolist()
    for name, m, sheet in breached(W) + pieces(W): put(name, sheet, m)
    print(len(about), 'meshes', sum(len(d[f'f{k}']) for k in range(len(about))) * 2, 'triangles', round(time.time() - T, 1)); note['shards'] = sum(a.startswith('Shard') for a, _ in about); note['heaps'] = sum(a.startswith('Heap') for a, _ in about); note['chips'] = sum(a.startswith('Chip') for a, _ in about); note['poses']['StanceBreach'] = note['poses']['StanceHold']; note['hole'] = (M @ (np.array(HOLE[0]) * SCALE)).round(4).tolist(); note['stands'] = [dict(pose=k, **q) for k, q in note['poses'].items()]; json.dump(note, open(f'{out}/Saint.json', 'w'), indent=1); np.savez(f'{out}/saint_pieces.npz', about=json.dumps(about), **d)
def _quat(M):
    # A turn as x, y, z, w.
    w = sqrt(max(0, 1 + M[0, 0] + M[1, 1] + M[2, 2])) / 2; x, y, z = (sqrt(max(0, 1 + a)) / 2 for a in (M[0, 0] - M[1, 1] - M[2, 2], -M[0, 0] + M[1, 1] - M[2, 2], -M[0, 0] - M[1, 1] + M[2, 2])); return [round(float(q), 6) for q in (np.copysign(x, M[2, 1] - M[1, 2]), np.copysign(y, M[0, 2] - M[2, 0]), np.copysign(z, M[1, 0] - M[0, 1]), w)]
def fbx(out, src='saint_pieces', dst='Saint'):
    # Blender's part: every piece an object; the figures and the head with two leaner copies of themselves, for further off.
    import bpy; bpy.ops.wm.read_factory_settings(use_empty=True); z = np.load(f'{out}/{src}.npz'); obs = {}; tri = {}
    def lods(name):
        # How much of each is kept, near and far.
        if name == 'Husk': return .34, .10, .03
        if name.startswith(('Shard', 'Heap')): return .55,
        if '_Bit_' in name: return .26,
        if name == 'Rubble': return .16, .05, .015
        if name == 'StanceBreach': return .62, .22
        if name == 'HaloProp': return .5,
        if name.startswith(('Chip', 'Eye', 'Stump')): return 1,
        if name.endswith('Base'): return .8,
        return .62, .22, .06
    for i, (name, mat) in enumerate(json.loads(str(z['about']))):
        v, n, f, t, ft = (z[f'{k}{i}'] for k in ('v', 'n', 'f', 't', 'ft')); whole = np.ones((len(f), 4), bool); whole[:, 3] = f[:, 2] != f[:, 3]; cnt = whole.sum(1); far = len(lods(name)) > 1
        for lod, keep in enumerate(lods(name)):
            nm = f'{name}_LOD{lod}' if far else name; me = bpy.data.meshes.new(nm); me.vertices.add(len(v)); me.vertices.foreach_set('co', v.ravel()); me.loops.add(int(cnt.sum())); me.loops.foreach_set('vertex_index', f.astype(np.int32)[whole]); me.polygons.add(len(f)); me.polygons.foreach_set('loop_start', np.concatenate([[0], np.cumsum(cnt)[:-1]]).astype(np.int32)); me.update(calc_edges=True); uv = me.uv_layers.new(name='UVMap'); uv.data.foreach_set('uv', t[ft[whole]].astype(np.float32).ravel()); me.shade_smooth(); me.materials.append(bpy.data.materials.get(mat) or bpy.data.materials.new(mat)); o = bpy.data.objects.new(nm, me); bpy.context.scene.collection.objects.link(o)
            if keep < 1: q = o.modifiers.new('Lean', 'DECIMATE'); q.ratio = keep; q.use_collapse_triangulate = True; dg = bpy.context.evaluated_depsgraph_get(); m2 = bpy.data.meshes.new_from_object(o.evaluated_get(dg)); o.modifiers.clear(); o.data = m2; m2.name = nm; m2.shade_smooth()
            else: me.normals_split_custom_set_from_vertices((n / np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-9)).tolist())
            tri[nm] = sum(len(p.vertices) - 2 for p in o.data.polygons)
    small = lambda k: k.startswith(('Shard', 'Heap', 'Chip')) or '_Bit_' in k; print({k: q for k, q in tri.items() if not small(k)}, 'pieces', sum(q for k, q in tri.items() if small(k)), 'in', sum(map(small, tri)))
    bpy.ops.object.select_all(action='SELECT'); bpy.ops.export_scene.fbx(filepath=f'{out}/{dst}.fbx', object_types={'MESH'}, bake_space_transform=True, add_leaf_bones=False, bake_anim=False, apply_scale_options='FBX_SCALE_ALL', mesh_smooth_type='OFF', path_mode='STRIP', axis_forward='-Z', axis_up='Y'); print(dst, os.path.getsize(f'{out}/{dst}.fbx') // 1000, 'kB', len(tri), 'things')


# ---- To stand about the place ----------------------------------------------------------------------------------------------------------------------------------
PROPS = ('Idle', 'StanceRest', 'StancePoint', 'StanceReach', 'StanceHush', 'StanceHold')
def stump(W):
    # What a neck is like where the head has gone from it: made where the head would be, for any figure.
    B = W.B; a, b = B['Neck'][0], B['Head'][0]; d = unit(b - a); X = np.array((1., 0, 0)); Y = np.cross(d, X); A = np.linspace(-pi, pi, 25)[:-1]; P = []
    for h, r in ((-.030, .064), (.020, .058), (.050, .056), (.062, .050), (.064, .034), (.060, .016), (.063, .002)): P.append([a + d * (h + (.012 * fbm(np.array([[cos(z) * 2, sin(z) * 2, r * 30]], np.float32), 1., 3)[0] if h > .04 else 0)) + (X * cos(z) + Y * sin(z) * 1.05) * r for z in A])
    return grid(np.array(P), closed=True)
def props(out):
    # The same figures to be set down anywhere: each in pieces for when somebody breaks it, one without its head, and a heap of what is left of another.
    T = time.time(); W = Whole(list(PROPS)); d, about = {}, []
    def put(name, sheet, m): u, i = np.unique(m.f, return_inverse=True); q, j = np.unique(m.ft, return_inverse=True); k = len(about); about.append((name, sheet)); d.update({f'v{k}': m.v[u].astype(np.float32), f'n{k}': m.n[u].astype(np.float32), f'f{k}': i.reshape(-1, 4).astype(np.int32), f't{k}': m.t[q].astype(np.float32), f'ft{k}': j.reshape(-1, 4).astype(np.int32)})
    for k in PROPS:
        L = pieces(W, k, seed=11, stands=False, area={'gown': 20, 'mantle': 22, 'sleeveL': 7, 'sleeveR': 7}, names=(k + '_Bit', ''))
        for a, m, sh in L: put(a, sh, m)
        print(k, len(L), round(time.time() - T, 1), flush=True)
        if k == 'StanceRest': heap = L
    C = W.figure('Idle', 256); parts = C.sheets['Stone'][0]; kit.pack(parts, UVS, gap=16); P = {p.name: p for p in parts}; x0, y0, x1, y1, per, *_ = _patch(P); m, sz = stump(W); t = m.t / np.array(sz) * (x1 - x0, y1 - y0) + (x0, y0); m = Mesh(m.v * SCALE, m.f if (m.n[:, 2] * (m.v[:, 2] - m.v[:, 2].mean())).sum() > 0 else m.f[:, ::-1], t, m.ft); put('Stump', 'Saint_Stone', m)
    # The heap: a whole one, come down (collapse.py), its head lying before it on one cheek and its halo on top of the rest.
    import collapse; body = [m for a, m, sh in heap if sh == 'Saint_Stone' and not a.endswith('Base')]; base = next(m for a, m, _ in heap if a.endswith('Base')); at = collapse.fallen([(m.v, m.f) for m in body]); front = np.array((-.46, -.92))
    S_ = [Mesh(base.v, base.f, base.t, base.ft)] + [Mesh(q, m.f, m.t, m.ft) for q, m in zip(at, body) if np.hypot(*(q.mean(0)[:2] - front)) > .27]; ground = collapse.Ground()
    for m in S_: on, _, hi = ground.under(m.v, m.f); ground.H[on] = np.maximum(ground.H[on], hi)
    Hd = W.heads(256); parts = Hd.sheets['Head'][0]; kit.pack(parts, UVH, gap=12); whole = lambda ps: kit.fuse([Mesh(p.m.v, p.m.f, p.uv, p.m.ft) for p in ps]); ring = lambda p: p.name.startswith(('halo', 'ray', 'boss', 'spoke')); turn = lambda v, *R: turn(turned_about(v, np.zeros(3), *R[0]), *R[1:]) if R else v
    # Its neck is broken stone right across, or one would look up into a mask.
    q = next(p for p in parts if p.name == 'faceCalm'); hz = W.B['Head'][0][2]; face, neck = stub(Mesh(q.m.v, q.m.f, q.uv, q.m.ft), (hz - .066) * SCALE - q.m.v[:, 2] + .020 * fbm((q.m.v / SCALE).astype(np.float32) + 9, 20., 4, .6), (x0, y0, x1, y1, per / SCALE), apart=True)
    m = kit.fuse([face, whole([p for p in parts if p is not q and (getattr(p, 'apart', '') == 'FaceCalm' or not getattr(p, 'apart', '') and not ring(p) and not p.name.startswith('stem'))])] + [Mesh(p.m.v, p.m.f[:, ::-1], p.uv, p.m.ft[:, ::-1]) for p in parts if p.name.startswith(('lock', 'brow'))]); c = m.v.mean(0); lie = lambda v: turn(v - c, ((0, 1, 0), 84), ((0, 0, 1), 28)); low_ = lie(m.v)[:, 2].min() + .006; put('RubbleHead', 'Saint_Head', Mesh(lie(m.v) + (*front, -low_), m.f, m.t, m.ft)); put('Rubble', 'Saint_Stone', kit.fuse(S_ + [Mesh(lie(neck.v) + (*front, -low_), neck.f, neck.t, neck.ft)]))
    m = whole([p for p in parts if ring(p)]); c = m.v - m.v.mean(0); v = turn(c, ((1, 0, 0), 78), ((0, 0, 1), -40)) + (.44, -.40, 0); put('RubbleHalo', 'Saint_Head', Mesh(ground.lay(v, m.f, 93, 0), m.f, m.t, m.ft)); put('HaloProp', 'Saint_Head', Mesh(turn(c, ((1, 0, 0), 90)), m.f, m.t, m.ft)); np.savez(f'{out}/prop_pieces.npz', about=json.dumps(about), **d); print(len(about), 'meshes', sum(len(d[f'f{k}']) for k in range(len(about))) * 2, round(time.time() - T, 1))
if __name__ == '__main__' and sys.argv[1] == 'export': export(sys.argv[2])
if __name__ == '__main__' and sys.argv[1] == 'props': props(sys.argv[2])
if __name__ == '__main__' and sys.argv[1] == 'fbx': fbx(sys.argv[2]); fbx(sys.argv[2], 'prop_pieces', 'SaintProps')
if __name__ == '__main__' and sys.argv[1] == 'look':
    T = time.time(); names = sys.argv[2].split(','); size = int(sys.argv[3]) if len(sys.argv) > 3 else 1024; views = (sys.argv[4] if len(sys.argv) > 4 else 'three').split(','); W = Whole(names); Hd = W.heads(size // 2 if size > 1024 else 1024); Hd.paint(); ims = []; print('head', round(time.time() - T, 1), flush=True)
    for k in names: C = W.figure(k, size); C.paint(); print(k, C.count(), round(time.time() - T, 1), flush=True); ims += seen(C, Hd, W, k, views, int(os.environ.get('SS', 1)))
    cv2.imwrite('/tmp/saint.png', np.concatenate(ims, 1)); print('seen', round(time.time() - T, 1))
