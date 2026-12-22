# Textures, made texel by texel: where each texel lies on the fine sculpt (raster.c in texture space), then colour, wear and relief worked out right there.
# So nothing is stretched, seams agree, and no light is painted into the colour.
from view import *
from noise import *


class Sheet:
    # One square of texture. add() lays meshes into it; what they carry comes back per covered texel.
    def __init__(s, size, keys): s.w = size if isinstance(size, tuple) else (size, size); s.k = keys; w, h = s.w; s.maps = {k: np.zeros((h, w, n), np.float32) for k, n in keys.items()}; s.hit = np.zeros((h, w), bool); s.part = np.full((h, w), -1, np.int16)
    def add(s, t, ft, f, isle=0, **on):
        # t: texture corners 0..1 (v up). on: name -> values per point (or per corner when as long as t).
        w, h = s.w; xy = np.stack([t[:, 0] * w, (1 - t[:, 1]) * h], 1); tt, tp = tris(ft), tris(f)
        for k, a in on.items():
            a = np.asarray(a, np.float32); a = a[:, None] if a.ndim == 1 else a; o, zb, i = raster(xy, None, tt, a, w, h, depth=False, atri=tt if len(a) == len(t) and len(t) != 0 and k.endswith('_') else tp); m = i >= 0; s.maps[k][m] = o[m]
        s.hit |= m; s.part[m] = isle; return s
    def at(s, k, m=None): return s.maps[k][s.hit if m is None else m]


def relief(P, N, H, hit):
    # Bend the sculpt's normals by a height laid over it (metres), using how the texture lies on the surface.
    h, w = hit.shape; out = np.zeros((h, w, 3), np.float32); wide = hit[..., None]
    def d(a, ax):
        f = np.roll(a, -1, ax) - a; b = a - np.roll(a, 1, ax); hf = np.roll(hit, -1, ax) & hit; hb = np.roll(hit, 1, ax) & hit; k = (hf.astype(np.float32) + hb)[..., None] if a.ndim == 3 else hf.astype(np.float32) + hb; f = f * (hf[..., None] if a.ndim == 3 else hf); b = b * (hb[..., None] if a.ndim == 3 else hb); return (f + b) / np.maximum(k, 1)
    Pu, Pv, Hu, Hv = d(P, 1), d(P, 0), d(H, 1), d(H, 0); a, b = np.cross(Pv, N), np.cross(N, Pu); det = (np.cross(Pu, Pv) * N).sum(2); sg = np.where(det < 0, -1, 1) * np.maximum(abs(det), 1e-14); g = (a * Hu[..., None] + b * Hv[..., None]) / sg[..., None]; l = np.linalg.norm(g, axis=2, keepdims=True); g *= np.minimum(1, 2.2 / np.maximum(l, 1e-6)); n = N - g; n /= np.maximum(np.linalg.norm(n, axis=2, keepdims=True), 1e-9); out[hit] = n[hit]; return out


def bleed(hit, *ims, px=16):
    # Carry what is at the edge of each island out past it, so neither mip-maps nor a bilinear tap pick up the empty cloth between them.
    d, lab = cv2.distanceTransformWithLabels((~hit).astype(np.uint8), cv2.DIST_L2, 5, labelType=cv2.DIST_LABEL_PIXEL); where = np.zeros(lab.max() + 1, np.int64); k = np.flatnonzero(hit); where[lab.ravel()[k]] = k; near = np.flatnonzero((~hit).ravel() & (d.ravel() < px)); src = where[lab.ravel()[near]]
    for im in ims: q = im.reshape(hit.size, -1); q[near] = q[src]
    return ims


def tosrgb(x): x = np.clip(x, 0, 1); return np.where(x <= .0031308, x * 12.92, 1.055 * np.maximum(x, 1e-9) ** (1 / 2.4) - .055)


# ---- Looking at textured parts, at once -------------------------------------------------------------------------------------
class Skin:
    # colour (linear, h w 3), rough, metal, normal (in the model's own space), glow, and how much light goes through
    def __init__(s, col, rough, metal=None, normal=None, glow=None, soft=0., alpha=None, tan=None, cull=False): s.col, s.rough, s.metal, s.normal, s.glow, s.soft, s.alpha, s.tan, s.cull = col, rough, metal, normal, glow, soft, alpha, tan, cull      # cull: only seen from its front, as in the game


def _tap(m, u, v):
    h, w = m.shape[:2]; return cv2.remap(m, (u * w - .5).astype(np.float32), ((1 - v) * h - .5).astype(np.float32), cv2.INTER_LINEAR, borderMode=cv2.BORDER_REPLICATE)


KEY = dict(key=((-.55, .60, -.58), (1, .93, .84), 3.0), fill=((.85, .05, -.5), (.55, .75, .95), .55), rim=((.55, .45, .70), (.45, .80, 1.), 3.4), rim2=((-.75, .20, .62), (.45, .8, 1.), 1.7), sky=((.10, .13, .15), (.045, .05, .05)))
def _shade(parts, d, size=2048):
    # What one lamp sees: a depth picture along its rays, gaps in hair and all. Returns a test: places -> how much of the lamp reaches them.
    d = np.asarray(d, float) / np.linalg.norm(d); r = np.cross(d, (0, 0, 1.)); r /= np.linalg.norm(r); u = np.cross(r, d); R = np.stack([r, u, -d]); P = [p[0] @ R.T for p in parts]; lo = np.min([p.min(0) for p in P], 0) - .02; hi = np.max([p.max(0) for p in P], 0) + .02; k = size / max(hi[0] - lo[0], hi[1] - lo[1]); zb = np.full((size, size), 1e9, np.float32)
    for p, q in zip(parts, P): xy = np.stack([(q[:, 0] - lo[0]) * k, (q[:, 1] - lo[1]) * k], 1); tf, tt = tris(p[1]).ravel(), tris(p[4]).ravel(); _, z, _ = raster_cut(xy[tf], q[:, 2][tf], p[3][tt], size, size, 0, p[5].alpha); zb = np.minimum(zb, z)
    taps = [(cos_ * r_, sin_ * r_) for i in range(12) for r_, a in [(np.sqrt((i + .5) / 12) * 2.6, i * 2.399963)] for cos_, sin_ in [(np.cos(a), np.sin(a))]]
    def lit(X, bias=max(.006, 2.2 / k)):
        q = X @ R.T; U, V = ((q[..., 0] - lo[0]) * k - .5).astype(np.float32), ((q[..., 1] - lo[1]) * k - .5).astype(np.float32); z = q[..., 2]; o = np.zeros(z.shape, np.float32)
        for a, b in taps: s = cv2.remap(zb, U + np.float32(a), V + np.float32(b), cv2.INTER_NEAREST, borderMode=cv2.BORDER_CONSTANT, borderValue=1e9); o += (z - bias < s)
        return o / len(taps)
    return lit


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
        if not m.any(): continue
        u, q = o[..., 6], o[..., 7]
        N = _tap(sk.normal, u, q) if sk.normal is not None else o[..., 3:6]
        if sk.tan is not None: g = o[..., 3:6] / np.maximum(np.linalg.norm(o[..., 3:6], axis=2, keepdims=True), 1e-6); T_ = o[..., 8:11] - g * (o[..., 8:11] * g).sum(2, keepdims=True); T_ /= np.maximum(np.linalg.norm(T_, axis=2, keepdims=True), 1e-6); bk = np.where(((o[..., 3:6] * (o[..., :3] - e)).sum(2) > 0)[..., None], -1, 1); g = g * bk; B_ = np.cross(g, T_) * bk; N = T_ * N[..., :1] + B_ * N[..., 1:2] + g * N[..., 2:]
        N = N / np.maximum(np.linalg.norm(N, axis=2, keepdims=True), 1e-6); C = _tap(sk.col, u, q); ro = _tap(sk.rough, u, q) if not np.isscalar(sk.rough) else np.full((H_, W), sk.rough, np.float32); me = np.zeros((H_, W), np.float32) if sk.metal is None else _tap(sk.metal, u, q) if not np.isscalar(sk.metal) else np.full((H_, W), sk.metal, np.float32); gl = _tap(sk.glow, u, q) if sk.glow is not None else None
        best[at_][m] = zb[m]
        for name, a in (('N', N), ('C', C), ('R', ro), ('M', me), ('S', np.full((H_, W), sk.soft, np.float32)), ('X', o[..., :3]), ('L', gl if gl is not None else np.zeros((H_, W, 3), np.float32)), ('G', o[..., 3:6])): G.setdefault(name, np.zeros((h, w) + a.shape[2:], np.float32))[at_][m] = a[m]
    if not G: return np.ascontiguousarray((np.tile(tosrgb(np.array(back, np.float32)), (res[1], res[0], 1)) * 255).astype(np.uint8)[..., ::-1])
    hit = best < 1e8; z = np.where(hit, best, best[hit].max() + .0 if hit.any() else 0).astype(np.float32); ao = np.zeros((h, w), np.float32); px = (ortho or (2 * np.median(best[hit]) * .5 * max(w, h) / k)) / w
    for q in (3, 9, 27): b = cv2.GaussianBlur(z, (0, 0), q * ss); ao += np.clip((z - b) / (q * ss * px * 1.4), 0, 1) / 3
    V = -R[2] if ortho else None; Vw = np.broadcast_to(V, G['N'].shape) if ortho else -(G['X'] - e) / np.maximum(np.linalg.norm(G['X'] - e, axis=2, keepdims=True), 1e-6); N = G['N']; N = np.where(((G['G'] * Vw).sum(2) < 0)[..., None], -N, N); nv = np.clip((N * Vw).sum(2), .02, 1); a2 = np.clip(G['R'], .05, 1) ** 4; F0 = .04 * (1 - G['M'][..., None]) + G['C'] * G['M'][..., None]; dif = G['C'] * (1 - G['M'][..., None]); out = np.zeros_like(img)
    for nm in ('key', 'fill', 'rim', 'rim2'):
        d, c, p = light[nm]; d = np.array(d, float) @ R; d /= np.linalg.norm(d); sh = _shade(parts, d, shadows if shadows > 1 else 2048)(G['X'])[..., None] if shadows and nm != 'fill' else 1.; sh = 1 - (1 - sh) * (.93 if nm == 'key' else .85); H = Vw + d; H /= np.linalg.norm(H, axis=2, keepdims=True); nl = (N * d).sum(2); wr = G['S'][..., None] * np.array((.55, .22, .12), np.float32); lam = np.clip((nl[..., None] + wr) / (1 + wr) ** 2, 0, 1); nl = np.clip(nl, 0, 1); nh = np.clip((N * H).sum(2), 0, 1); vh = np.clip((Vw * H).sum(2), 0, 1); D = a2 / (pi_ * (nh * nh * (a2 - 1) + 1) ** 2); gk = (G['R'] + 1) ** 2 / 8; vis = 1 / ((nv * (1 - gk) + gk) * (nl * (1 - gk) + gk) * 4); fr = F0 + (1 - F0) * ((1 - vh) ** 5)[..., None]; out += (lam * dif / pi_ + (D * vis * nl)[..., None] * fr) * np.array(c) * p * (1 - .35 * ao[..., None] * (nm == 'key')) * sh
    for p_, c, pw, far in lamps:
        d = (np.array(p_, np.float32) - G['X']).astype(np.float32); r2 = (d * d).sum(2); r1 = np.sqrt(r2) + 1e-4; d = d / r1[..., None]; att = pw * np.clip(1 - (r1 / far) ** 4, 0, 1) ** 2 / (r2 + .04); H = Vw + d; H = H / np.maximum(np.linalg.norm(H, axis=2, keepdims=True), 1e-6); nl = (N * d).sum(2); wr = G['S'][..., None] * np.array((.55, .22, .12), np.float32); lam = np.clip((nl[..., None] + wr) / (1 + wr) ** 2, 0, 1); nl = np.clip(nl, 0, 1); nh = np.clip((N * H).sum(2), 0, 1); vh = np.clip((Vw * H).sum(2), 0, 1); D = a2 / (pi_ * (nh * nh * (a2 - 1) + 1) ** 2); gk = (G['R'] + 1) ** 2 / 8; vis = 1 / ((nv * (1 - gk) + gk) * (nl * (1 - gk) + gk) * 4); fr = F0 + (1 - F0) * ((1 - vh) ** 5)[..., None]; out += (lam * dif / pi_ + np.minimum(D * vis * nl, 20)[..., None] * fr) * np.array(c, np.float32) * att[..., None]
    up, dn = light['sky']; t = (N[..., 2:] * .5 + .5); sky = np.array(up) * t + np.array(dn) * (1 - t); rfl = 2 * nv[..., None] * N - Vw; ts = np.clip(rfl[..., 2:] * .5 + .5, 0, 1); out += (dif * sky * 1.6 + (np.array(up) * ts ** 2 * 2.4 + np.array(dn)) * (F0 + (1 - G['R'][..., None]) * .25 * ((1 - nv) ** 5)[..., None])) * (1 - .75 * ao[..., None]) + G['L']
    if fog: k_ = np.exp(-np.linalg.norm(G['X'] - e, axis=2) / fog)[..., None]; out = out * k_ + np.array(back, np.float32) * (1 - k_)
    img = np.where(hit[..., None], out, img) * expose
    hot = np.clip(img - 1, 0, 8).astype(np.float32); img = img + .35 * cv2.GaussianBlur(hot, (0, 0), 5 * ss) + .15 * cv2.GaussianBlur(hot, (0, 0), 18 * ss); y = np.clip((img * (2.51 * img + .03)) / (img * (2.43 * img + .59) + .14), 0, 1); im = np.ascontiguousarray((tosrgb(y) * 255).astype(np.uint8)[..., ::-1]); return cv2.resize(im, res, interpolation=cv2.INTER_AREA) if ss > 1 else im
pi_ = np.pi
