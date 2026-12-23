"""Parts -> one mesh, one sheet of texture space, three maps. Every texel is painted where it lies on the thing itself."""
import numpy as np, cv2, ctypes
from kit import *
import stuff as M
class Built: pass
def _loose_verts(l):
    """splits the glove where its texture islands part"""
    f, uv, isl = l['f'], l['uv'], l['isl']; names = list(dict.fromkeys(isl)); idn = np.array([names.index(i) for i in isl]); key = f.ravel().astype(np.int64) * 64 + np.repeat(idn, 4); u, ix, inv = np.unique(key, return_index=True, return_inverse=True); src = f.ravel()[ix]; g = inv.reshape(-1, 4); t = uv.reshape(-1, 2)[ix]; return src, g, t, idn[ix // 4], len(names)
def _best_turn(q):
    best = None; h = cv2.convexHull(q.astype(np.float32))[:, 0]
    for a in np.arange(0, 90, 3): c, s = np.cos(a * D2R), np.sin(a * D2R); r = h @ np.array([[c, -s], [s, c]]); e = r.max(0) - r.min(0); ar = e[0] * e[1]; best = (ar, a) if best is None or ar < best[0] else best
    a = best[1]; c, s = np.cos(a * D2R), np.sin(a * D2R); return q @ np.array([[c, -s], [s, c]])
def _cut(g, most=330.):
    """a long strip is laid down in lengths"""
    uv = g[3]; n = len(uv); L = np.ptp(uv[..., 1]); k = int(np.ceil(L / most))
    if k < 2: return [g]
    c = np.unique(np.searchsorted(uv[:, 0, 1], np.linspace(0, L, k + 1)[1:-1])); c = [0] + [int(i) for i in c if 0 < i < n - 1] + [n - 1]; return [[q[a:b + 1] for q in g] for a, b in zip(c[:-1], c[1:])]
def join(parts):
    B = Built(); V, N, A_, W, UV, T, own, chart, ST = [], [], [], [], [], [], [], [], []; n = 0; charts = []; stacks = {}
    for pi, p in enumerate(parts):
        todo = []
        if p.loose:
            l = p.loose; src, g, t, idn, k = _loose_verts(l); name_ = list(dict.fromkeys(l['isl'])); todo.append((l['v'][src], l['n'][src], l['att'][src], l['W'][src], t, tris(g), idn, k, True))
        for X, Nn, at, uv, w in [q for g in p.grids for q in _cut(g if p.name.endswith('_hem') else thin(g))]:
            i, j = X.shape[:2]; q = np.arange(i * j).reshape(i, j); a, b, c, d = q[:-1, :-1].ravel(), q[1:, :-1].ravel(), q[1:, 1:].ravel(), q[:-1, 1:].ravel(); Xf = X.reshape(-1, 3); t1 = np.stack([a, b, c], 1); t2 = np.stack([a, c, d], 1); alt = np.linalg.norm(Xf[b] - Xf[d], axis=1) < np.linalg.norm(Xf[a] - Xf[c], axis=1); t1[alt] = np.stack([a, b, d], 1)[alt]; t2[alt] = np.stack([b, c, d], 1)[alt]; tr = np.concatenate([t1, t2]); todo.append((Xf, Nn.reshape(-1, 3), at.reshape(-1, len(ATT)), w.reshape(-1, w.shape[-1]), uv.reshape(-1, 2), tr, np.zeros(i * j, int), 1, False))
        for x, nn, at, w, uv, tr, idn, k, loose in todo:
            g = np.cross(x[tr[:, 1]] - x[tr[:, 0]], x[tr[:, 2]] - x[tr[:, 0]]); ar = np.linalg.norm(g, axis=1); tr = tr[ar > 1e-5]; g = g[ar > 1e-5]; fl = (g * nn[tr].sum(1)).sum(1) < 0; tr[fl] = tr[fl][:, ::-1]; uv = uv.copy(); st_ = uv.copy()
            for q in range(k):
                m = idn == q; st = (p.stack, len(charts)) if False else p.stack
                if loose:
                    q0 = uv[m] - uv[m].mean(0); g_ = np.linalg.lstsq(q0, x[m, 2] - x[m, 2].mean(), rcond=None)[0]; g_ /= np.linalg.norm(g_); st_[m] = q0 @ np.array([[g_[1], g_[0]], [-g_[0], g_[1]]]); uv[m] = _best_turn(uv[m])
                    if name_[q].startswith('arm'): st_[m] = np.stack([np.arctan2(x[m, 0], x[m, 1]) * 44, x[m, 2]], 1)
                lo = uv[m].min(0); uv[m] -= lo; e = uv[m].max(0)
                if st is not None and st in stacks: c = stacks[st]; uv[m] *= np.array(charts[c][0]) / np.maximum(e, 1e-6)
                else:
                    c = len(charts); charts.append((tuple(e), p.weight))
                    if st is not None: stacks[st] = c
                idn = idn.copy(); idn[m] = -1 - c
            V.append(x); N.append(nn); A_.append(at); W.append(w); UV.append(uv); ST.append(st_); T.append(tr + n); own.append(np.full(len(x), pi)); chart.append(-1 - idn); n += len(x)
    B.parts = parts; B.V, B.N, B.A, B.W, B.uvmm, B.F, B.own, B.chart, B.st = [np.concatenate(q) for q in (V, N, A_, W, UV, T, own, chart, ST)]; B.charts = charts; used = np.zeros(len(B.V), bool); used[B.F] = True; mp = np.cumsum(used) - 1; B.F = mp[B.F]
    for k in ('V', 'N', 'A', 'W', 'uvmm', 'own', 'chart', 'st'): setattr(B, k, getattr(B, k)[used])
    B.W = tidy(B.W); return B
def _sky(sizes, S):
    order = sorted(range(len(sizes)), key=lambda i: -max(sizes[i])); cell = 4; n = S // cell; top = np.zeros(n, int); out = [None] * len(sizes)
    for i in order:
        best = None
        for rot in (0, 1):
            w, h = sizes[i][::-1] if rot else sizes[i]; cw, ch = -(-w // cell), -(-h // cell)
            if cw > n: continue
            from numpy.lib.stride_tricks import sliding_window_view as sw
            win = sw(top, cw); y = win.max(1); waste = (y[:, None] - win).sum(1); score = (y + ch) * n * 2 + waste; x = int(np.argmin(score))
            if y[x] + ch <= n and (best is None or score[x] < best[0]): best = (score[x], x, int(y[x]), rot, cw, ch)
        if best is None: return None
        _, x, y, rot, cw, ch = best; top[x:x + cw] = y + ch; out[i] = (x * cell, y * cell, rot)
    return out
def pack(B, S=2048, pad=5, most=6.):
    def attempt(k): return _sky([(int(np.ceil(w * k * q)) + 2 * pad, int(np.ceil(h * k * q)) + 2 * pad) for (w, h), q in B.charts], S)
    lo, hi = .3, most; r = attempt(hi)
    if r is None:
        for _ in range(13):
            m = (lo + hi) / 2; q = attempt(m)
            if q is None: hi = m
            else: lo, r = m, q
    else: lo = hi
    B.k = lo; B.S = S; px = np.zeros_like(B.uvmm)
    for c, ((w, h), q) in enumerate(B.charts):
        m = B.chart == c; x, y, rot = r[c]; u = B.uvmm[m] * lo * q
        if rot: u = np.stack([u[:, 1], w * lo * q - u[:, 0]], 1)
        px[m] = u + [x + pad, y + pad]
    B.px = px; B.uv = np.stack([px[:, 0] / S, 1 - px[:, 1] / S], 1); return B
def vertex_shape(B, reach=26., nr=48, hide=None):
    """how open each corner of the mesh lies, and how sharply it stands out"""
    e = np.unique(np.sort(np.vstack([B.F[:, [0, 1]], B.F[:, [1, 2]], B.F[:, [2, 0]]]), 1), axis=0); d = B.V[e[:, 1]] - B.V[e[:, 0]]; L = np.maximum(np.linalg.norm(d, axis=1), .05); c = ((B.N[e[:, 1]] - B.N[e[:, 0]]) * d).sum(1) / (L * L); s = np.zeros(len(B.V)); n = np.zeros(len(B.V)); np.add.at(s, e[:, 0], c); np.add.at(s, e[:, 1], c); np.add.at(n, e.ravel(), 1); B.cv = np.clip(s / np.maximum(n, 1), -1, 1.); return B
def hemi(n):
    i = np.arange(n) + .5; r = np.sqrt(i / n); t = np.pi * (1 + 5 ** .5) * i; return np.stack([r * np.cos(t), r * np.sin(t), np.sqrt(1 - i / n)], 1)
def bake(B, default, light=None, out_ao=True):
    S = B.S; xy = np.ascontiguousarray(B.px, np.float32); tri = np.ascontiguousarray(B.F, np.int32); idm = np.full(S * S, -1, np.int32); ba = np.zeros((S * S, 2), np.float32); C.raster(fp(xy), ip(tri), ln(len(tri)), S, S, ip(idm), fp(ba)); vertex_shape(B); on_ = np.flatnonzero(idm >= 0); t = B.F[idm[on_]]; w = ba[on_]; w = np.stack([1 - w.sum(1), w[:, 0], w[:, 1]], 1)[..., None]; g = lambda q: (q[t] * w).sum(1); P, N = g(B.V), nrm(g(B.N)); at = g(B.A); cv = (B.cv[t] * w[..., 0]).sum(1); uvmm = g(B.st); own = B.own[t[:, 0]]
    # how open each texel lies: at half size
    half_ = np.zeros(S * S, bool); half_.reshape(S, S)[::2, ::2] = True; pick = np.flatnonzero(half_[on_]); ry = Rays(np.concatenate([B.V, H.V - H.N * 1.]), np.concatenate([B.F, tris(H.F) + len(B.V)])); q = hemi(24); p, n = P[pick], N[pick]; a = nrm(np.cross(n, np.where(np.abs(n[:, :1]) > .8, [[0, 1., 0]], [[1., 0, 0]]))); b = np.cross(n, a); th = np.random.default_rng(1).random(len(p)) * 6.283; op = np.zeros(len(p)); org = p + n * .25
    for k in range(len(q)): cs, sn = np.cos(th), np.sin(th); x = q[k, 0] * cs - q[k, 1] * sn; y = q[k, 0] * sn + q[k, 1] * cs; r = ry.go(org, a * x[:, None] + b * y[:, None] + n * q[k, 2], 24.); op += np.clip(r / 24., 0, 1) ** .6
    im = np.zeros((S, S), np.float32); wm = np.zeros((S, S), np.float32); im.ravel()[on_[pick]] = op / len(q); wm.ravel()[on_[pick]] = 1; im, wm = im[::2, ::2], wm[::2, ::2]; im = cv2.GaussianBlur(im, (0, 0), 1.3); w2 = cv2.GaussianBlur(wm, (0, 0), 1.3); im = np.where(w2 > 1e-3, im / np.maximum(w2, 1e-3), 1); ao = cv2.resize(im, (S, S), interpolation=cv2.INTER_LINEAR).ravel()[on_]; ao = np.clip(ao * 1.18, 0, 1)
    col = np.zeros((S * S, 3), np.float32); hh = np.zeros(S * S, np.float32); ma = np.zeros((S * S, 4), np.float32); ma[:, 1] = 1; groups = {}
    for i, pt in enumerate(B.parts): groups.setdefault((pt.mat, pt.paint), []).append(i)
    for (mat, pf), ids in groups.items():
        m = np.flatnonzero(np.isin(own, ids))
        if not len(m): continue
        d = M.D(P=P[m], N=N[m], ao=ao[m], cv=cv[m], uv=uvmm[m], part=own[m], **{k: at[m, i] for i, k in enumerate(ATT)}); d.run = np.where(d.fid > -.5, d.fu * .15, np.where(d.ea <= d.eb, d.b, d.a)); d.run = np.where((d.eb > 98) & (d.fid < -.5), np.arctan2(d.P[:, 0], d.P[:, 1]) * np.maximum(np.hypot(d.P[:, 0], d.P[:, 1]), 20), d.run); default[mat](d)
        if pf: pf(d)
        i = on_[m]; col[i] = np.clip(d.col, 0, 1); hh[i] = d.H; ma[i, 0] = np.clip(d.me, 0, 1); ma[i, 3] = np.clip(d.sm, .02, .97); ma[i, 1] = np.clip(.12 + .88 * ao[m], 0, 1)
    ch = np.full(S * S, -1, np.int32); ch[on_] = B.chart[t[:, 0]]; ch = ch.reshape(S, S); hh = hh.reshape(S, S); gx, gy = np.zeros_like(hh), np.zeros_like(hh); wx, wy = np.zeros_like(hh), np.zeros_like(hh)
    for q, wt, ax in ((gx, wx, 1), (gy, wy, 0)):
        a = np.diff(hh, axis=ax); ok = np.diff(ch, axis=ax) == 0; a = a * ok; lo = [slice(None)] * 2; hi = [slice(None)] * 2; lo[ax] = slice(0, -1); hi[ax] = slice(1, None); q[tuple(lo)] += a; q[tuple(hi)] += a; wt[tuple(lo)] += ok; wt[tuple(hi)] += ok; q /= np.maximum(wt, 1)
    sc = np.array([q for _, q in B.charts], np.float32)[np.maximum(ch, 0)] * B.k; no = np.stack([-gx * sc, gy * sc, np.ones_like(gx)], -1); no /= np.linalg.norm(no, axis=-1, keepdims=True); maps = dict(Color=col.reshape(S, S, 3), Normal=(no * .5 + .5).astype(np.float32), Mask=ma.reshape(S, S, 4)); mask = (ch >= 0)
    # colours run on past the edges of each island
    from scipy.ndimage import distance_transform_edt as edt
    ix = edt(~mask, return_distances=False, return_indices=True); far = ~mask
    for k in maps: maps[k] = maps[k][ix[0], ix[1]]
    B.maps = maps; B.cover = mask.mean(); B.height = hh; return maps
def smaller(im, n): return cv2.resize(im, (n, n), interpolation=cv2.INTER_AREA)
