# Hair, silk, threads and torn edges, as they are made for a game: flat bent cards that carry a picture of strands with nothing between them.
# They lie over one another like roof tiles from the tip of the coat to its root, follow the way the coat grows, and stand clear of the skin.
#   groups, sheet = [grow(...), grow(...)], fur_sheet(dict(clump=dict(...), wisp=dict(...)))
#   a creature's module says so in   def pelt(): return groups, sheet      and run.py puts them on it (b.pelt), hangs them and ships them.
# New (second round); every old call still works as it did:
#   strand_cell   draws locks, not a comb: each lock has its own length and ends in one narrow point, short dark hair lies behind long pale hair,
#                 edges are smooth. tips = how many locks; ragged = how much their lengths differ; body=.0-1: how far down each lock is closed into one
#                 mass that follows its outline (body=.6 covers with few cards and shows no gaps from afar; back= is the older plain mat). roots=.05: how
#                 unevenly they begin.
#   grow          swirl=.5, patch=.06: neighbouring locks turn aside together, up to that many radians, in patches of that many metres, so that a coat
#                 is not combed one way. uneven=.2: how much lengths differ. sink=.004: how deep the root lies under the skin (less for short hair). close=.004: no lock stands farther off the skin than that (lies flat).
#   nap           a short coat that lies flat, for skulls, cheeks, brows, hands: nap(body, box, n, way, long=.018, wide=.010, keep=...) with NAP as its
#                 cell: fur_sheet(dict(nap=dict(NAP, root=.., mid=.., tip=..), clump=...)).
#   hairs         the same painted: hairs(P, N, way, long=.018, wide=.0024) -> (height 0-1, tone -1 to 1, 0 at a hair's root to 1 at its tip) for each point
#                 of the skin. Every hair is a stroke of its own with a point; there is no wave in it, so no corduroy. H=.0004*height, colour by tone.
from forge import *
SHEET = (1024, 1024)          # wide, high; cells stand side by side, roots at the top
def scatter(body, box, n, keep=None, apart=.0, seed=1, turns=8):
    # Places on the skin of a sculpt inside a box ((lo), (hi)), evenly strewn. keep(P, N) -> chance of each to stay. apart: no two nearer than this.
    r = np.random.default_rng(seed); lo, hi = np.asarray(box[0], float), np.asarray(box[1], float); P = lo + r.random((n * 6, 3)) * (hi - lo); P = P[np.abs(body.at(P)) < .35 * float(np.min(hi - lo)) + .01]; P, N = body.on(P, turns); ok = (np.abs(body.at(P)) < .0025) & (P > lo - .004).all(1) & (P < hi + .004).all(1); P, N = P[ok], N[ok]
    if keep is not None: k = r.random(len(P)) < np.clip(keep(P, N), 0, 1); P, N = P[k], N[k]
    o = r.permutation(len(P)); P, N = P[o], N[o]
    if apart > 0:
        t = cKDTree(P); out = np.zeros(len(P), bool); got = []
        for i, q in enumerate(t.query_ball_point(P, apart)):
            if not out[i]: got.append(i); out[q] = True
        P, N = P[got], N[got]
    return P[:n], N[:n]
def grow(body, P, N, way, long, wide, lift=.30, droop=.35, curl=.15, segs=4, cols=2, cell='clump', name='lock', clear=.0015, arch=.22, seed=1, tip=.55, turn=.0, swirl=.0, patch=.06, uneven=.20, close=None, sink=.004):
    # Cards rooted at P in a skin facing N. way(P, N) -> which way the hair lies there (it is laid flat to the skin). long, wide: metres, one figure or
    # one a card. lift: how far it stands up at the root; droop: how much its weight pulls it; curl: how it wanders sideways; tip: its width at the end
    # (share of the root's); arch: how much it is bowed across; turn: how far a card may be rolled about its own line (radians).
    r = np.random.default_rng(seed); n = len(P); P = np.asarray(P, float); N = np.asarray(N, float); L = np.broadcast_to(np.asarray(long, float), n) * r.uniform(1 - uneven * 1.1, 1 + uneven * .9, n); W = np.broadcast_to(np.asarray(wide, float), n) * r.uniform(.82, 1.15, n); d = np.asarray(way(P, N), float); d = d / np.maximum(np.linalg.norm(d, axis=1, keepdims=True), 1e-9); d = d - N * (d * N).sum(1, keepdims=True); steep = np.clip(1 - np.linalg.norm(d, axis=1, keepdims=True) * 2, 0, 1); d = d + ((0, 0, -1.) + N * N[:, 2:]) * steep; d /= np.maximum(np.linalg.norm(d, axis=1, keepdims=True), 1e-6)
    if swirl: a = np.clip(fbm(P / patch, 2, seed=seed + 11) * 2.4 + r.normal(0, .22, n), -1, 1)[:, None] * swirl; d = d * np.cos(a) + np.cross(N, d) * np.sin(a)
    s0 = np.cross(d, N); bend = r.uniform(-1, 1, n)[:, None] * curl; d = d + N * lift * r.uniform(.7, 1.3, n)[:, None]; d /= np.linalg.norm(d, axis=1, keepdims=True); p = P - N * sink - d * .06 * L[:, None]; line = [p]; dirs = [d]; step = L[:, None] / segs
    for i in range(segs):
        u = (i + .5) / segs; d = d + s0 * bend / segs * 1.6 + np.array((0, 0, -1.)) * droop / segs * (.35 + 1.3 * u); d /= np.linalg.norm(d, axis=1, keepdims=True); p = p + d * step
        if body is not None:          # it lies on the skin, never in it
            h = body.at(p); low = h < clear + .004 * u; e = .003
            if low.any(): q = p[low]; g = np.stack([body.at(q + V(*(np.arange(3) == k)) * e) - body.at(q - V(*(np.arange(3) == k)) * e) for k in range(3)], 1).astype(float); g /= np.maximum(np.linalg.norm(g, axis=1, keepdims=True), 1e-9); p[low] = q + g * np.clip(clear + .004 * u - h[low], 0, .05)[:, None]
            if close is not None:
                h = body.at(p); far = h > close
                if far.any(): q = p[far]; g = np.stack([body.at(q + V(*(np.arange(3) == k)) * e) - body.at(q - V(*(np.arange(3) == k)) * e) for k in range(3)], 1).astype(float); g /= np.maximum(np.linalg.norm(g, axis=1, keepdims=True), 1e-9); p[far] = q - g * np.clip(h[far] - close, 0, .02)[:, None]
        line.append(p); dirs.append(d)
    C = np.stack(line, 1); T = np.gradient(C, axis=1); T /= np.maximum(np.linalg.norm(T, axis=2, keepdims=True), 1e-9); roll = r.uniform(-turn, turn, n)[:, None, None]; S = np.cross(T, N[:, None] + 1e-6); S /= np.maximum(np.linalg.norm(S, axis=2, keepdims=True), 1e-9); U = np.cross(S, T); S = S * np.cos(roll) + U * np.sin(roll); U = np.cross(S, T); u = np.linspace(0, 1, segs + 1)[None, :, None, None]; x = np.linspace(-1, 1, cols + 1)[None, None, :, None]; w = (W[:, None] * (1 - (1 - tip) * np.linspace(0, 1, segs + 1)[None] ** 1.6))[:, :, None, None] / 2; v = C[:, :, None] + S[:, :, None] * x * w + U[:, :, None] * (1 - x ** 2) * w * arch * 2 * (1 - .5 * u)
    nn = N[:, None, None] * .62 + U[:, :, None] * .38 + S[:, :, None] * x * .35; nn /= np.linalg.norm(nn, axis=3, keepdims=True); uv = np.broadcast_to(np.concatenate([np.broadcast_to((x + 1) / 2, (1, segs + 1, cols + 1, 1)), np.broadcast_to(u, (1, segs + 1, cols + 1, 1))], 3), (n, segs + 1, cols + 1, 2)).copy(); f = []
    for i in range(segs):
        for j in range(cols): a = i * (cols + 1) + j; b = a + 1; c = a + cols + 1; f += [(a, b, c + 1), (a, c + 1, c)]
    return dict(name=name, cell=cell, v=v.astype(np.float32), n=nn.astype(np.float32), uv=uv.astype(np.float32), f=np.array(f, np.int32), root=P, flip=r.random(n) < .5, pick=r.integers(0, 1 << 20, n))
def web(P, cell='web', name='silk', uv=None):
    # A sheet of silk (or any torn thing) from rows of places (rows, columns, 3): one card of many squares. It is carried like the skin nearest each point.
    P = np.asarray(P, float); r, c = P.shape[:2]; f = []
    for i in range(r - 1):
        for j in range(c - 1): a = i * c + j; f += [(a, a + 1, a + c + 1), (a, a + c + 1, a + c)]
    f = np.array(f, np.int32); n = normals(P.reshape(-1, 3), f).reshape(r, c, 3); q = np.stack(np.broadcast_arrays(np.linspace(0, 1, c)[None], np.linspace(0, 1, r)[:, None]), 2) if uv is None else uv; return dict(name=name, cell=cell, v=P[None].astype(np.float32), n=n[None].astype(np.float32), uv=q[None].astype(np.float32), f=f, root=P.reshape(1, -1, 3).mean(1), flip=np.zeros(1, bool), pick=np.zeros(1, int), loose=True)
def strand_cell(w, h, n=70, thick=(3., 1.1), spread=.92, tips=3, gather=.55, ragged=.35, wave=.03, seed=1, root='17151a', mid='3a3338', tip='6d6468', vary=.35, streak=None, streaks=.1, kind='hair', ss=3, rough=.78, back=0., body=0., roots=.05):
    # One picture of hair: strands leave the root side by side and draw together into locks; each lock has its own length and one narrow point. Behind to
    # front: short dark hair first, the long pale hair last.
    r = np.random.default_rng(seed); W, H = w * ss, h * ss; col = np.zeros((H, W, 3), np.float32); al = np.zeros((H, W), np.uint8); nx = np.zeros((H, W), np.float32); root, mid, tip = (srgb(c) if isinstance(c, str) else np.asarray(c, np.float32) for c in (root, mid, tip)); k = max(1, int(tips)); goal = (np.linspace(.5 - spread * .37, .5 + spread * .37, k) if k > 1 else np.array([.5])) + r.uniform(-.06, .06, k) * spread; own = 1 - ragged * r.permutation(np.linspace(0, 1, k) ** .8 if k > 1 else np.zeros(1)) * r.uniform(.75, 1.1, k); tone = 1 + vary * .55 * r.uniform(-1, 1, k); T = np.linspace(0, 1, 30); xx = np.arange(W) / W; y_ = np.arange(H)[:, None] / H
    if back: e = back * (1 + .35 * fbm(np.stack([xx * 9, 0 * xx, 0 * xx], 1), 3, seed)); mat = (y_ < e[None]) & (np.abs(xx - .5) < spread * .5)[None]
    for i in range(n):
        dep = i / max(1, n - 1); x0 = .5 + spread * .5 * r.uniform(-1, 1); g = int(np.argmin(np.abs(goal - x0) + r.uniform(0, .10, k))); under = dep < .38; end = own[g] * (r.uniform(.45, .85) if under else 1 - .30 * r.random() ** 1.7); draw = gather + (1 - gather) * .72 * (T * end / own[g]) ** 2.2; x = goal[g] + (x0 - goal[g]) * (1 - draw * T ** .9) + (.0 if under else r.normal(0, .006)); ph = r.uniform(0, 6.3); x = x + wave * np.sin(T * r.uniform(2, 5) + ph) * T * (1 - .6 * T); y = T * end * .985; bright = (.42 + .58 * dep) * tone[g] * (1 + vary * .6 * r.uniform(-1, 1)); tint = srgb(streak) if streak and r.random() < streaks else None; tk = r.uniform(.7, 1.25); side = float(np.clip((x0 - goal[g]) / (.5 * spread / k + .02), -1, 1) * .42 + r.uniform(-.16, .16))
        for a in range(len(T) - 1):
            u = T[a] * end; c = root + (mid - root) * min(1, u * 2.2) if u < .455 else mid + (tip - mid) * (u - .455) / .545; c = c if tint is None else c * .3 + tint * .7; wd = (thick[0] + (thick[1] - thick[0]) * T[a]) * ss * tk * (1 - .62 * max(0., (T[a] - .72) / .28)); wi = max(1, int(round(wd))); p, q = (int(x[a] * W * 16), int(y[a] * H * 16)), (int(x[a + 1] * W * 16), int(y[a + 1] * H * 16)); cv2.line(col, p, q, tuple(float(z) for z in c * bright), wi, cv2.LINE_8, 4); cv2.line(al, p, q, 255, wi, cv2.LINE_8, 4); cv2.line(nx, p, q, side, wi, cv2.LINE_8, 4)
            if wi >= 4: cv2.line(col, (p[0] + wi * 4, p[1]), (q[0] + wi * 4, q[1]), tuple(float(z) for z in c * bright * 1.28), max(1, wi // 3), cv2.LINE_8, 4)
    al = al.astype(np.float32) / 255; shut = mat if back else np.zeros((H, W), bool)
    if body:          # each lock closed between its strands, wide at the root and less and less toward the point
        for y in range(int(body * H)):
            x = np.flatnonzero(al[y] > .5)
            if len(x) > 1: e = np.arange(W); q = np.clip(np.searchsorted(x, e), 1, len(x) - 1); lo, hi = x[q - 1], x[q]; z = W * spread / k * .7 * (1 - y / H / body) ** .9; shut[y] = (e > lo) & (e < hi) & (hi - lo > 1) & (np.minimum(e - lo, hi - e) < z)
    if shut.any(): f = shut & (al < .5); g = 1 + .5 * fbm(np.stack(np.broadcast_arrays(xx[None] * 90, y_ * 5, y_ * 0), -1).reshape(-1, 3), 2, seed + 3).reshape(H, W); al[f] = 1; col[f] = ((root + (mid - root) * np.clip(y_, 0, 1)[..., None]) * .55 * g[..., None])[f]
    if roots: q = fbm(np.stack([xx * 26, 0 * xx, 0 * xx + 5], 1), 3, seed + 8) + .35 * fbm(np.stack([xx * 110, 0 * xx, 0 * xx + 5], 1), 2, seed + 9); al = al * (y_ > (roots * np.clip(.5 + 1.5 * q + 1.2 * np.abs(xx - .5) ** 2 * 4, 0, 2.2))[None])          # they begin one here, one there
    d = _down(col, al, nx, w, h, rough); d['a'] = np.clip(d['a'] * 1.45, 0, 1); return d
NAP = dict(n_=2, share=1.1, n=46, tips=6, gather=.35, ragged=.5, body=.55, roots=.16, thick=(3.2, 1.4), wave=.015, vary=.3)
def nap(body, box, n, way, long=.018, wide=.010, keep=None, apart=.0045, seed=1, cell='nap', name='nap', lift=.10, close=.0032, segs=3, cols=1, swirl=.35, patch=.035, uneven=.35, **k):
    # A short coat lying flat.
    P, N = scatter(body, box, n, keep, apart, seed); return grow(body, P - N * .0012, N, way, long(P, N) if callable(long) else long, wide, lift=lift, droop=0., curl=.12, segs=segs, cols=cols, cell=cell, name=name, clear=.0008, seed=seed + 3, swirl=swirl, patch=patch, uneven=uneven, close=close, **k)
def hairs(P, N, way, long=.018, wide=.0024, thick=3., seed=1, swirl=.3, patch=.04, most=18, part=400000):
    # Short hair as strokes, each with a root and a point, lying over one another like the real thing. long, wide: metres, or a function of the places.
    P = np.asarray(P, np.float32); r = np.random.default_rng(seed); at = np.floor(P / .02).astype(np.int64); at -= at.min(0); key = np.unique((at[:, 0] * 73856093) ^ (at[:, 1] * 19349663) ^ (at[:, 2] * 83492791)); area = len(key) * .02 ** 2 * .8; T0 = P[r.integers(0, len(P), 2000)]; L0 = float(np.mean(long(T0))) if callable(long) else float(long); W0 = float(np.mean(wide(T0))) if callable(wide) else float(wide); n = int(min(area * thick / (L0 * W0 * .6), len(P) * .5, 900000)); i = r.choice(len(P), n, replace=False)
    # Where the skin's picture is finer there are more points: thin the roots until they lie evenly.
    S = P[i]; near = cKDTree(S).query(S, k=min(5, n))[0][:, -1]; want = sqrt(4 / pi * area / n); ok = r.random(n) < np.clip((near / want) ** 2 * 1.3, .05, 1); i = i[ok]; S = P[i]; M = np.asarray(N, np.float32)[i]; d = np.asarray(way(S, M), np.float32); d = d - M * (d * M).sum(1, keepdims=True); d /= np.maximum(np.linalg.norm(d, axis=1, keepdims=True), 1e-6); a = (np.clip(fbm(S / patch, 2, seed=seed + 5) * 2.2, -1, 1) * swirl + r.normal(0, .12, len(S)))[:, None]; d = (d * np.cos(a) + np.cross(M, d) * np.sin(a)).astype(np.float32); c = np.cross(M, d).astype(np.float32); ln = (np.broadcast_to(np.asarray(long(S) if callable(long) else long, np.float32), len(S)) * r.uniform(.65, 1.3, len(S))).astype(np.float32); wd = ((wide(S) if callable(wide) else wide) * r.uniform(.7, 1.35, len(S))).astype(np.float32); rank = r.random(len(S)).astype(np.float32); tn = r.uniform(-1, 1, len(S)).astype(np.float32); bow = r.uniform(-.10, .10, len(S)).astype(np.float32); t = cKDTree(S + d * (ln * .5)[:, None]); K = min(most, len(S)); H, C, U = (np.zeros(len(P), np.float32) for _ in range(3))
    for q in range(0, len(P), part):
        p = P[q:q + part]; j = t.query(p, k=K, workers=2)[1]; x = p[:, None] - S[j]; u = (x * d[j]).sum(2) / ln[j]; v = (x * c[j]).sum(2) / wd[j] - bow[j] * (u * 2) ** 2 * 2; half = .5 * np.clip(1.15 - np.clip(u, 0, 1) ** 2.2 * 1.1, 0, 1); inn = (u > 0) & (u < 1) & (np.abs(v) < half); over = np.where(inn, rank[j] + .55 * u, -1); b = over.argmax(1); z = np.arange(len(p)); hit = over[z, b] >= 0; w_ = np.abs(v[z, b]) / np.maximum(half[z, b], .05); H[q:q + part] = np.where(hit, (.30 + .45 * rank[j[z, b]] + .25 * u[z, b]) * (1 - .55 * w_ ** 2), 0); C[q:q + part] = np.where(hit, tn[j[z, b]], -.6); U[q:q + part] = np.where(hit, u[z, b], 0)
    return H, C, U
def _down(col, al, nx, w, h, rough):
    m = al > .5; a = cv2.resize(al, (w, h), interpolation=cv2.INTER_AREA); wt = np.maximum(a, 1e-4); c = cv2.resize(col * al[..., None], (w, h), interpolation=cv2.INTER_AREA) / wt[..., None]; x = cv2.resize(nx * al, (w, h), interpolation=cv2.INTER_AREA) / wt; return dict(col=c, a=a, nx=x, rough=np.full((h, w), rough, np.float32))
def silk_cell(w, h, n=26, holes=.5, seed=1, col='b9b4a6', dust='6f6656', thick=1.4, ss=2, rough=.55, sheet=.35):
    # Spider silk: threads strung every way with thinner ones between them, matted where many cross, in tatters toward the bottom.
    r = np.random.default_rng(seed); W, H = w * ss, h * ss; al = np.zeros((H, W), np.float32); c = np.zeros((H, W, 3), np.float32); A, D = srgb(col), srgb(dust); knots = np.stack([r.uniform(0, 1, n), r.uniform(0, 1, n) ** 1.3], 1)
    for i in range(n * 7):
        a, b = knots[r.integers(n)], knots[r.integers(n)]
        if np.linalg.norm(a - b) > .45: continue
        k = (a + b) / 2 + np.array((0, .06 * r.random())); t = np.linspace(0, 1, 14)[:, None]; q = (1 - t) ** 2 * a + 2 * t * (1 - t) * k + t * t * b; q = (q * (W, H) * 16).astype(np.int32).reshape(-1, 1, 2); z = max(1, int(round(thick * ss * r.uniform(.5, 1.5)))); m = tuple(float(x) for x in mix(A, D, float(r.random() * .7))); cv2.polylines(al, [q], False, 1., z, cv2.LINE_8, 4); cv2.polylines(c, [q], False, m, z, cv2.LINE_8, 4)
    yy, xx = np.mgrid[0:H, 0:W].astype(np.float32); P = np.stack([xx.ravel() / W, yy.ravel() / H, 0 * xx.ravel()], 1); f = fbm(P * 5, 4, seed).reshape(H, W); full = (f + (1 - yy / H) * sheet - .12 - holes * .25 > 0); g = fbm(P * (60, 14, 1), 3, seed + 1).reshape(H, W); base = mix(D[None, None] * np.ones((H, W, 1), np.float32), A[None, None] * np.ones((H, W, 1), np.float32), np.clip(.45 + g, 0, 1)[..., None]); c = np.where((al > .5)[..., None], c, base * .8); al = np.maximum(al, full.astype(np.float32)); return _down(c, al, np.clip(g, -.5, .5), w, h, rough)
def fray_cell(w, h, seed=1, col='4a3a2c', dark='1d1712', rows=60, loose=.45, ss=2, rough=.9):
    # The torn end of a cloth: whole at the top, threads hanging from it below.
    r = np.random.default_rng(seed); W, H = w * ss, h * ss; al = np.zeros((H, W), np.float32); c = np.zeros((H, W, 3), np.float32); A, D = srgb(col), srgb(dark); n = rows
    for i in range(n * 2):
        x = r.uniform(0, 1); e = 1 - loose * r.random() ** .7; t = np.linspace(0, 1, 16); q = np.stack([x + .02 * np.sin(t * r.uniform(2, 7) + r.uniform(0, 6)) * np.clip(t * e - .35, 0, 1) * 2, t * e], 1); q = (q * (W, H) * 16).astype(np.int32).reshape(-1, 1, 2); z = max(1, int(W / n * r.uniform(.7, 1.6))); m = tuple(float(k) for k in mix(D, A, float(r.random()))); cv2.polylines(al, [q], False, 1., z, cv2.LINE_8, 4); cv2.polylines(c, [q], False, m, z, cv2.LINE_8, 4)
    al[:int(H * .12)] = 1; c[:int(H * .12)] = np.where((c[:int(H * .12)].sum(2) > 0)[..., None], c[:int(H * .12)], D); return _down(c, al, np.zeros((H, W), np.float32), w, h, rough)
def fur_sheet(cells_, size=SHEET, seed=1, gap=6):
    # cells_: name -> dict(kind='hair'|'silk'|'fray', share=width it takes, **what its maker is told). A name with n=3 is drawn three times over, differently.
    W, H = size; want = [(k, i, c) for k, c in cells_.items() for i in range(c.get('n_', 1))]; tot = sum(c.get('share', 1.) for _, _, c in want); col = np.zeros((H, W, 3), np.float32); a = np.zeros((H, W), np.float32); nx = np.zeros((H, W), np.float32); ro = np.full((H, W), .8, np.float32); at = {}; x = 0
    for k, i, c in want:
        w = int(W * c.get('share', 1.) / tot); q = {z: y for z, y in c.items() if z not in ('kind', 'share', 'n_')}; make = dict(hair=strand_cell, silk=silk_cell, fray=fray_cell)[c.get('kind', 'hair')]; q['seed'] = seed * 31 + i * 7 + sum(map(ord, k)); s = make(w - gap * 2, H - 8, **q); X = slice(x + gap, x + w - gap); col[4:H - 4, X] = s['col']; a[4:H - 4, X] = s['a']; nx[4:H - 4, X] = s['nx']; ro[4:H - 4, X] = s['rough']; at.setdefault(k, []).append(((x + gap) / W, (x + w - gap) / W)); x += w
    # What lies between the strands has the strands' colour, so that no dark or light seam shows round them from afar.
    hit = a > .35; from scipy.ndimage import distance_transform_edt as edt
    i = edt(~hit, return_distances=False, return_indices=True); col = np.where(hit[..., None], col, col[i[0], i[1]]); nx = np.where(hit, nx, nx[i[0], i[1]]); n = np.stack([nx, np.zeros_like(nx), np.sqrt(np.maximum(1 - nx ** 2, .1))], 2); n /= np.linalg.norm(n, axis=2, keepdims=True)
    return dict(col=np.clip(col, .001, 1).astype(np.float32), a=a, ts=n.astype(np.float32), rough=ro, at=at, high=(4 / H, 1 - 4 / H))
class Pelt:
    # All the cards of one creature with one sheet. After lay(b) they are carried by the bones that carry the skin at their roots.
    def __init__(s, groups, sheet):
        s.sheet = sheet; s.v, s.n, s.t, s.f, s.own, s.card, s.pieces, s.whole = [], [], [], [], [], [], [], []; o = 0; c0 = 0; t0, t1 = sheet['high']
        for gi, g in enumerate(groups):
            k, m = g['v'].shape[0], int(np.prod(g['v'].shape[1:3])); at = sheet['at'][g['cell']]; ab = np.array([at[i % len(at)] for i in g['pick']], np.float32); uv = g['uv'].reshape(k, m, 2).copy(); uv[g['flip'], :, 0] = 1 - uv[g['flip'], :, 0]; uv[..., 0] = ab[:, :1] + uv[..., 0] * (ab[:, 1:] - ab[:, :1]); uv[..., 1] = 1 - (t0 + uv[..., 1] * (t1 - t0)); s.v.append(g['v'].reshape(-1, 3)); s.n.append(g['n'].reshape(-1, 3)); s.t.append(uv.reshape(-1, 2)); s.f.append((g['f'][None] + np.arange(k)[:, None, None] * m).reshape(-1, 3) + o); s.own.append(np.full(k * len(g['f']), gi)); s.card.append(np.repeat(np.arange(k) + c0, len(g['f']))); s.whole.append(np.full(k * m, bool(g.get('loose')))); s.pieces.append(type('Card', (), dict(name=g['name'], sheer=True))()); s.pieces[-1] = Named(g['name']); o += k * m; c0 += k
        s.v, s.n, s.t = (np.concatenate(a).astype(np.float32) for a in (s.v, s.n, s.t)); s.f = np.concatenate(s.f).astype(np.int32); s.own, s.card, s.whole = map(np.concatenate, (s.own, s.card, s.whole)); s.tn = tangents(s.v, s.f, s.t); s.w = None; print(f'  pelt: {c0} cards, {len(s.f)} triangles', flush=True)
    def lay(s, b):
        w = b.still[3] if hasattr(b, 'still') else b.w; names = b.still[1] if hasattr(b, 'still') else b.names; t = cKDTree(b.v); s.names = list(names); s.w = np.zeros((len(s.v), len(names)), np.float32); m = np.zeros(len(s.v), int); m[s.f.ravel()] = np.repeat(s.card, 3)
        o = np.argsort(m, kind='stable'); cut = np.flatnonzero(np.diff(m[o])) + 1
        for q in np.split(o, cut):
            if s.whole[q[0]]: s.w[q] = w[t.query(s.v[q])[1]]; continue
            top = q[s.t[q, 1] > s.t[q, 1].max() - 1e-4]; x = w[t.query(s.v[top].mean(0))[1]]; k = np.argsort(-x)[:2]; y = np.zeros_like(x); y[k] = x[k]; s.w[q] = y / y.sum()
        s.shade(b); s.still = s.w.copy(); return s
    def shade(s, b):
        # The skin under a thick coat sees little of the sky.
        s.ao = np.ones(len(s.v), np.float32)
    def bend(s, b, pose): return type(b).bend(_Bent(s, b), pose)
    def look(s, b, pose=None, clay=False):
        v, n, t = (s.v, s.n, s.tn) if pose is None else s.bend(b, pose); c = lambda a: np.ascontiguousarray(a, np.float32); q = s.sheet; col = np.full_like(q['col'], .20) if clay else q['col']; return [(c(v), s.f, c(n), c(s.t), s.f, Skin(col, q['rough'] if not clay else np.full_like(q['rough'], .7), None, None if clay == 'form' else q['ts'], None, alpha=q['a'], tan=None if clay == 'form' else c(t)))]
    def fewer(s, share, wider):
        # For a distance: some of the cards, each as much broader as makes up for the rest.
        n = int(s.card.max()) + 1; r = np.random.default_rng(5); keep = np.zeros(n, bool); g = np.zeros(n, int); g[s.card] = s.own; lone = np.zeros(n, bool); m = np.zeros(len(s.v), int); m[s.f.ravel()] = np.repeat(s.card, 3); lone[m[s.whole]] = True
        for i in range(g.max() + 1): k = np.flatnonzero(g == i); keep[r.permutation(k)[:max(1, ceil(len(k) * share))]] = True
        keep |= lone; f = s.f[keep[s.card]]; u = np.unique(f); q = np.full(len(s.v), -1); q[u] = np.arange(len(u)); v = s.v.copy(); o = np.argsort(m, kind='stable')
        for a in np.split(o, np.flatnonzero(np.diff(m[o])) + 1):
            if keep[m[a[0]]] and not lone[m[a[0]]]:
                for z in np.unique(np.round(s.t[a, 1], 5)): e = a[np.abs(s.t[a, 1] - z) < 2e-5]; v[e] = v[e].mean(0) + (v[e] - v[e].mean(0)) * wider
        return dict(v=v[u], n=s.n[u], uv=s.t[u], f=q[f].astype(np.int32), w=s.w[u])
    def files(s, name, out):
        g8 = lambda a: np.clip(a * 255 + .5, 0, 255).astype(np.uint8); q = s.sheet; cv2.imwrite(f'{out}/{name}_Color.png', np.dstack([g8(tosrgb(q['col']))[..., ::-1], g8(q['a'])])); cv2.imwrite(f'{out}/{name}_Normal.jpg', g8(q['ts'] * .5 + .5)[..., ::-1], [1, 93]); m = np.zeros((*q['a'].shape, 4), np.uint8); m[..., 1] = 255; m[..., 3] = g8(1 - q['rough']); cv2.imwrite(f'{out}/{name}_Mask.png', cv2.resize(m, (m.shape[1] // 2, m.shape[0] // 2), interpolation=cv2.INTER_AREA))
class Named:
    sheer = True
    def __init__(s, name): s.name = name
class _Bent:
    def __init__(s, p, b): s.B, s.names, s.ix, s.v, s.n, s.tn, s.w = b.B, b.names, b.ix, p.v, p.n, p.tn, p.w
def both(b):
    # The creature and its cards as one thing, for whoever lays bones into what swings (sway.hang).
    p = b.pelt; c = type('Both', (), {})(); base = b.still if hasattr(b, 'still') else (b.B, b.names, b.ix, b.w); c.B, c.names, c.ix = base[:3]; k = len(b.pieces); c.v = np.concatenate([b.v, p.v]); c.w = np.concatenate([base[3], p.still]); c.f = np.concatenate([b.f, p.f + len(b.v)]); c.own = np.concatenate([b.own, p.own + k]); c.pieces = list(b.pieces) + p.pieces; return c
