# The picture maker of the Drowned Cathedral, our own copy: see bishop/bake.py for the rest of it.
from bake import *
from bake import _tap, _shade, KEY
pi_ = np.pi


def studio(parts, eye, at, lens=85, res=(640, 720), ortho=0, light=KEY, back=(.022, .030, .034), ss=1, expose=1.0, shadows=True, lamps=(), fog=None):
    # lamps: small lights without shadows, (place, colour, strength, how far it reaches). fog: (how far one sees, in metres), to the colour behind everything.
    # parts: [(v, f, n, t, ft, Skin)]. GGX, two rims, a sky; contact shade from the depth buffer. Good enough to judge colour and relief by.
    w, h = res[0] * ss, res[1] * ss; e, R, k = camera(eye, at, lens, (w, h)); best = np.full((h, w), 1e9, np.float32); img = np.tile(np.array(back, np.float32), (h, w, 1)); G = {}
    for v, f, n, t, ft, sk in parts:
        if sk.cull: a_, b_ = tris(f), tris(ft); g_ = np.cross(v[a_[:, 1]] - v[a_[:, 0]], v[a_[:, 2]] - v[a_[:, 0]]); k_ = (g_ @ R[2] if ortho else (g_ * (v[a_[:, 0]] - e)).sum(1)) < 0; f, ft = a_[k_], b_[k_]
        # Each part is drawn in the smallest window that holds it.
        p = (v - e) @ R.T; s = w / ortho if ortho else k / np.maximum(p[:, 2], 1e-3); xy = np.stack([w / 2 + p[:, 0] * s, h / 2 - p[:, 1] * s], 1); x0, y0 = np.maximum(np.floor(xy.min(0)) - 1, 0).astype(int); x1, y1 = np.minimum(np.ceil(xy.max(0)) + 1, (w, h)).astype(int)
        if x1 <= x0 or y1 <= y0: continue
        x0, x1, y0, y1 = int(x0), int(x1), int(y0), int(y1); W, H_ = x1 - x0, y1 - y0; at_ = (slice(y0, y1), slice(x0, x1)); tf, tt = tris(f).ravel(), tris(ft).ravel(); q3d = np.stack([xy[:, 0] - x0, xy[:, 1] - y0], 1); o, zb, i = raster_cut(q3d[tf], p[:, 2][tf], np.concatenate([v[tf], n[tf], t[tt]] + ([sk.tan[tf]] if sk.tan is not None else []), 1), W, H_, 6, sk.alpha); m = zb < best[at_]
        # The side of a face is the triangle's own, not the smoothed normal's: near the edge of a shape the two disagree, and that drew black bands.
        a_ = tris(f); g_ = np.cross(v[a_[:, 1]] - v[a_[:, 0]], v[a_[:, 2]] - v[a_[:, 0]]); g_ *= np.where((g_ * n[a_].sum(1)).sum(1) < 0, -1, 1)[:, None]; away = ((g_ @ R[2] if ortho else (g_ * (v[a_[:, 0]] - e)).sum(1)) > 0)[np.maximum(i, 0)]
        if not m.any(): continue
        u, q = o[..., 6], o[..., 7]
        N = _tap(sk.normal, u, q) if sk.normal is not None else o[..., 3:6]
        if sk.tan is not None: g = o[..., 3:6] / np.maximum(np.linalg.norm(o[..., 3:6], axis=2, keepdims=True), 1e-6); T_ = o[..., 8:11] - g * (o[..., 8:11] * g).sum(2, keepdims=True); T_ /= np.maximum(np.linalg.norm(T_, axis=2, keepdims=True), 1e-6); bk = np.where(away[..., None], -1, 1); g = g * bk; B_ = np.cross(g, T_) * bk; N = T_ * N[..., :1] + B_ * N[..., 1:2] + g * N[..., 2:]
        N = N / np.maximum(np.linalg.norm(N, axis=2, keepdims=True), 1e-6); C = _tap(sk.col, u, q); ro = _tap(sk.rough, u, q) if not np.isscalar(sk.rough) else np.full((H_, W), sk.rough, np.float32); me = np.zeros((H_, W), np.float32) if sk.metal is None else _tap(sk.metal, u, q) if not np.isscalar(sk.metal) else np.full((H_, W), sk.metal, np.float32); gl = _tap(sk.glow, u, q) if sk.glow is not None else None
        best[at_][m] = zb[m]
        for name, a in (('N', N), ('C', C), ('R', ro), ('M', me), ('S', np.full((H_, W), sk.soft, np.float32)), ('X', o[..., :3]), ('L', gl if gl is not None else np.zeros((H_, W, 3), np.float32)), ('G', away.astype(np.float32))): G.setdefault(name, np.zeros((h, w) + a.shape[2:], np.float32))[at_][m] = a[m]
    if not G: return np.ascontiguousarray((np.tile(tosrgb(np.array(back, np.float32)), (res[1], res[0], 1)) * 255).astype(np.uint8)[..., ::-1])
    hit = best < 1e8; z = np.where(hit, best, best[hit].max() + .0 if hit.any() else 0).astype(np.float32); ao = np.zeros((h, w), np.float32); px = (ortho or (2 * np.median(best[hit]) * .5 * max(w, h) / k)) / w
    for q in (3, 9, 27): b = cv2.GaussianBlur(z, (0, 0), q * ss); ao += np.clip((z - b) / (q * ss * px * 1.4), 0, 1) / 3
    V = -R[2] if ortho else None; Vw = np.broadcast_to(V, G['N'].shape) if ortho else -(G['X'] - e) / np.maximum(np.linalg.norm(G['X'] - e, axis=2, keepdims=True), 1e-6); N = G['N']; N = np.where(G['G'][..., None] > .5, -N, N); turned = (N * Vw).sum(2, keepdims=True); N = N + Vw * np.maximum(.02 - turned, 0); N /= np.maximum(np.linalg.norm(N, axis=2, keepdims=True), 1e-6); nv = np.clip((N * Vw).sum(2), .02, 1); a2 = np.clip(G['R'], .05, 1) ** 4; F0 = .04 * (1 - G['M'][..., None]) + G['C'] * G['M'][..., None]; dif = G['C'] * (1 - G['M'][..., None]); out = np.zeros_like(img)
    for nm in ('key', 'fill', 'rim', 'rim2'):
        d, c, p = light[nm]; d = np.array(d, float) @ R; d /= np.linalg.norm(d); sh = _shade(parts, d, shadows if shadows > 1 else 2048)(G['X'])[..., None] if shadows and nm != 'fill' else 1.; sh = 1 - (1 - sh) * (.93 if nm == 'key' else .85); H = Vw + d; H /= np.linalg.norm(H, axis=2, keepdims=True); nl = (N * d).sum(2); wr = G['S'][..., None] * np.array((.55, .22, .12), np.float32); lam = np.clip((nl[..., None] + wr) / (1 + wr) ** 2, 0, 1); nl = np.clip(nl, 0, 1); nh = np.clip((N * H).sum(2), 0, 1); vh = np.clip((Vw * H).sum(2), 0, 1); D = a2 / (pi_ * (nh * nh * (a2 - 1) + 1) ** 2); gk = (G['R'] + 1) ** 2 / 8; vis = 1 / ((nv * (1 - gk) + gk) * (nl * (1 - gk) + gk) * 4); fr = F0 + (1 - F0) * ((1 - vh) ** 5)[..., None]; out += (lam * dif / pi_ + (D * vis * nl)[..., None] * fr) * np.array(c) * p * (1 - .35 * ao[..., None] * (nm == 'key')) * sh
    for p_, c, pw, far in lamps:
        d = (np.array(p_, np.float32) - G['X']).astype(np.float32); r2 = (d * d).sum(2); r1 = np.sqrt(r2) + 1e-4; d = d / r1[..., None]; att = pw * np.clip(1 - (r1 / far) ** 4, 0, 1) ** 2 / (r2 + .04); H = Vw + d; H = H / np.maximum(np.linalg.norm(H, axis=2, keepdims=True), 1e-6); nl = (N * d).sum(2); wr = G['S'][..., None] * np.array((.55, .22, .12), np.float32); lam = np.clip((nl[..., None] + wr) / (1 + wr) ** 2, 0, 1); nl = np.clip(nl, 0, 1); nh = np.clip((N * H).sum(2), 0, 1); vh = np.clip((Vw * H).sum(2), 0, 1); D = a2 / (pi_ * (nh * nh * (a2 - 1) + 1) ** 2); gk = (G['R'] + 1) ** 2 / 8; vis = 1 / ((nv * (1 - gk) + gk) * (nl * (1 - gk) + gk) * 4); fr = F0 + (1 - F0) * ((1 - vh) ** 5)[..., None]; out += (lam * dif / pi_ + np.minimum(D * vis * nl, 20)[..., None] * fr) * np.array(c, np.float32) * att[..., None]
    up, dn = light['sky']; t = (N[..., 2:] * .5 + .5); sky = np.array(up) * t + np.array(dn) * (1 - t); rfl = 2 * nv[..., None] * N - Vw; ts = np.clip(rfl[..., 2:] * .5 + .5, 0, 1); out += (dif * sky * 1.6 + (np.array(up) * ts ** 2 * 2.4 + np.array(dn)) * (F0 + (1 - G['R'][..., None]) * .25 * ((1 - nv) ** 5)[..., None])) * (1 - .75 * ao[..., None]) + G['L']
    if fog: k_ = np.exp(-np.linalg.norm(G['X'] - e, axis=2) / fog)[..., None]; out = out * k_ + np.array(back, np.float32) * (1 - k_)
    img = np.where(hit[..., None], out, img) * expose
    hot = np.clip(img - 1, 0, 8).astype(np.float32); img = img + .35 * cv2.GaussianBlur(hot, (0, 0), 5 * ss) + .15 * cv2.GaussianBlur(hot, (0, 0), 18 * ss); y = np.clip((img * (2.51 * img + .03)) / (img * (2.43 * img + .59) + .14), 0, 1); im = np.ascontiguousarray((tosrgb(y) * 255).astype(np.uint8)[..., ::-1]); return cv2.resize(im, res, interpolation=cv2.INTER_AREA) if ss > 1 else im
