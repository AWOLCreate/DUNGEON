# Writes what the engine is given: textures for each of his four sheets, and the body data the Blender step builds the model from.
#   python3 export.py <folder for textures> <body.npz>
from build import *
import json
OUT = sys.argv[1] if len(sys.argv) > 1 else '/tmp/bishop_out'


def hand(m, uv, size):
    # +1 where the texture is laid on the right way round, -1 where it is mirrored: the green of a normal map follows the texture's own up.
    f, ft = tris(m.f), tris(m.ft); n = m.n; w, h = size; p = m.v[f]; q = uv[ft]; g = np.cross(p[:, 1] - p[:, 0], p[:, 2] - p[:, 0]); out = (g * n[f].mean(1)).sum(1); a = (q[:, 1] - q[:, 0]); b = (q[:, 2] - q[:, 0]); s = np.sign(a[:, 0] * b[:, 1] - a[:, 1] * b[:, 0]) * np.sign(out); _, _, i = raster(np.stack([uv[:, 0] * w, (1 - uv[:, 1]) * h], 1), None, ft, np.zeros((len(uv), 1), np.float32), w, h, depth=False); r = np.ones((h, w), np.float32); r[i >= 0] = s[i[i >= 0]]; return r, i >= 0


def hidden(parts, pts, normals, rays=128, size=900):
    # How much of the sky each point sees: the whole of him looked at from many sides, and whether the point is what is seen.
    pts, normals = np.asarray(pts, np.float32), np.asarray(normals, np.float32); see = np.zeros(len(pts), np.float32); tot = np.zeros(len(pts), np.float32); lo = np.min([v.min(0) for v, f in parts], 0); hi = np.max([v.max(0) for v, f in parts], 0); c = (lo + hi) / 2; rad = float(np.linalg.norm(hi - lo) / 2); V = np.concatenate([v for v, f in parts]); o = np.cumsum([0] + [len(v) for v, f in parts]); F = np.concatenate([tris(f) + o[i] for i, (v, f) in enumerate(parts)])
    for i in range(rays):
        z = 1 - 2 * (i + .5) / rays; a = i * 2.399963; d = np.array((sqrt(1 - z * z) * cos(a), sqrt(1 - z * z) * sin(a), z)); r = np.cross(d, (0, 0, 1.)) if abs(z) < .95 else np.cross(d, (1., 0, 0)); r /= np.linalg.norm(r); u = np.cross(r, d); k = size / (2 * rad); p = V - c; xy = np.stack([(p @ r + rad) * k, (p @ u + rad) * k], 1); _, zb, _ = raster(xy, -(p @ d), F, np.zeros((len(V), 1), np.float32), size, size); w = np.clip(normals @ d.astype(np.float32), 0, 1); m = w > .02; q = pts[m] - c + normals[m] * .0035; X, Y = ((q @ r + rad) * k - .5).astype(np.float32), ((q @ u + rad) * k - .5).astype(np.float32); s = np.concatenate([cv2.remap(zb, x[None], y[None], cv2.INTER_NEAREST, borderMode=cv2.BORDER_CONSTANT, borderValue=1e9)[0] for x, y in zip(np.array_split(X, len(X) // 30000 + 1), np.array_split(Y, len(X) // 30000 + 1))]); see[m] += w[m] * (-(q @ d) - .004 < s); tot[m] += w[m]
    return see / np.maximum(tot, 1e-6)


def png(path, im):
    # Colour and relief as fine JPEGs (Unity packs them again anyway), whatever needs its alpha or its four channels as PNG.
    jpg = im.shape[2] == 3; path = path[:-4] + '.jpg' if jpg else path; cv2.imwrite(path, im, [cv2.IMWRITE_JPEG_QUALITY, 96, cv2.IMWRITE_JPEG_SAMPLING_FACTOR, cv2.IMWRITE_JPEG_SAMPLING_FACTOR_444] if jpg else [cv2.IMWRITE_PNG_COMPRESSION, 7]); print(os.path.basename(path), im.shape, os.path.getsize(path) // 1000, 'kB', flush=True)
def eight(x): return (np.clip(x, 0, 1) * 255 + .5).astype(np.uint8)
def save(name, col, ts, rough, ao, metal=None, glow=None, alpha=None, size=None):
    def fit(a): return a if size is None or a.shape[1] == size[0] else cv2.resize(a, size, interpolation=cv2.INTER_AREA)
    c = eight(tosrgb(fit(col.astype(np.float32))))[..., ::-1]; c = np.dstack([c, eight(fit(alpha))]) if alpha is not None else c; png(f'{OUT}/{name}_Color.png', c); n = fit(ts); n = n / np.maximum(np.linalg.norm(n, axis=2, keepdims=True), 1e-6); png(f'{OUT}/{name}_Normal.png', eight(n * .5 + .5)[..., ::-1]); r = fit(rough); o = fit(ao); me = fit(metal) if metal is not None else r * 0; q = np.dstack([eight(r * 0), eight(o), eight(me), eight(1 - r)]); q = cv2.resize(q, None, fx=.5, fy=.5, interpolation=cv2.INTER_AREA) if q.shape[1] > 2048 else q; png(f'{OUT}/{name}_Mask.png', q)      # R metal, G hollows, A smoothness
    if glow is not None: g = eight(tosrgb(fit(glow)))[..., ::-1]; g = cv2.resize(g, None, fx=1024 / g.shape[1], fy=1024 / g.shape[1], interpolation=cv2.INTER_AREA) if g.shape[1] > 1024 else g; png(f'{OUT}/{name}_Glow.png', g)


def main():
    os.makedirs(OUT, exist_ok=True); T = time.time(); b = pickle.load(open('/tmp/bishop.pkl', 'rb')); b.look(); M, X = b.M, b.X; all_ = [(M.v, M.f), (b.all['v'], b.all['f'])]; print('loaded', round(time.time() - T, 1), flush=True)
    # The flesh and the tail.
    ao = hidden(all_, X.v, X.n); print('hollows', round(time.time() - T, 1), float(ao.min()), float(ao.mean()), flush=True); x = M.v[M.f].mean(1)[:, 0]; xx = X.v[X.f].mean(1)[:, 0]
    for name, sheet, ts, kc, kf, off, size in (('Flesh', b.F, b.ts[0], M.isle != 7, X.isle != 7, 0, (4096, 4096)), ('Tail', b.T_, b.ts[1], (M.isle == 7) & (x > 0), (X.isle == 7) & (xx > 0), 2, (4096, 2048))):
        h, w = sheet['hit'].shape; s, _ = hand(kit.Mesh(M.v, M.f[kc], M.t, M.ft[kc]), M.t - np.array((off, 0)), (w, h)); t = X.t - np.array((off, 0)); a, _, i = raster(np.stack([t[:, 0] * w, (1 - t[:, 1]) * h], 1), None, tris(X.ft[kf]), ao[:, None], w, h, depth=False, atri=tris(X.f[kf])); a = a[..., 0]; H = sheet['H']; hit = sheet['hit'].astype(np.float32); bl = lambda q: cv2.GaussianBlur(H * hit, (0, 0), q) / np.maximum(cv2.GaussianBlur(hit, (0, 0), q), 1e-3); cav = np.clip(1 + (H - bl(w / 700)) * 420, .45, 1); a = a * cav; a[~(i >= 0)] = 1; N = ts.copy(); N[..., 1] *= s; bleed(i >= 0, a, N, px=24); save('Bishop_' + name, sheet['col'], N, sheet['rough'], a, size=size if size[0] <= w else (w, h))
    # What was made: one sheet.
    R = b.R; h, w = R['hit'].shape; a = np.ones((h, w), np.float32); s = np.ones((h, w), np.float32); av = hidden(all_, b.all['v'], b.all['n']); o = 0
    for p in b.parts:
        n = len(p.m.v)
        if not p.same: xy = np.stack([p.uv[:, 0] * w, (1 - p.uv[:, 1]) * h], 1); q, _, i = raster(xy, None, tris(p.m.ft), av[o:o + n][:, None], w, h, depth=False, atri=tris(p.m.f)); m = i >= 0; a[m] = q[..., 0][m] * .75 + .25 * min(1, float(av[o:o + n].mean()) + .3); r, _ = hand(p.m, p.uv, (w, h)); s[m] = r[m]
        o += n
    H = R['H']; hit = R['hit'].astype(np.float32); bl = cv2.GaussianBlur(H * hit, (0, 0), 5) / np.maximum(cv2.GaussianBlur(hit, (0, 0), 5), 1e-3); a = a * np.clip(1 + (H - bl) * 380, .4, 1); N = R['ts'].copy(); N[..., 1] *= s; bleed(R['hit'], a, N, px=24); save('Bishop_Dress', R['col'], N, R['rough'], a, R['metal'])
    S = b.S; save('Bishop_Hair', S['col'], S['normal'], S['rough'], S['ao'], alpha=np.clip(S['alpha'] * 1.15, 0, 1)); I = iris(); f = np.dstack([I['rough'] * 0, I['rough'] * 0, I['rough'] * 0 + 1]); save('Bishop_Eye', I['col'], f, I['rough'], I['rough'] * 0 + 1, glow=I['glow'])
    # The body, for Blender: metres, stood on the floor.
    lift = np.array((0, 0, -GROUND)); d = {}; meshes = []
    def put(name, v, n, f, t, ft, W, sheet): i = len(meshes); o = np.argsort(-W, 1)[:, :4]; d.update({f'v{i}': ((v + lift) * SIZE).astype(np.float32), f'n{i}': n.astype(np.float32), f'f{i}': f.astype(np.int32), f't{i}': t.astype(np.float32), f'ft{i}': ft.astype(np.int32), f'wi{i}': o.astype(np.int16), f'wv{i}': np.take_along_axis(W, o, 1).astype(np.float32)}); meshes.append(dict(name=name, sheet=sheet))
    tl = M.isle == 7; put('Flesh', M.v, M.n, M.f[~tl], M.t, M.ft[~tl], b.Wb, 'Flesh'); put('Tail', M.v, M.n, M.f[tl], M.t - (2, 0), M.ft[tl], b.Wb, 'Tail')
    for e, sd in zip(b.eyes, 'LR'): put('Eye' + sd, e.v, e.n, e.f, e.t, e.ft, b.T.all_to(len(e.v), 'Eye' + sd), 'Eye')
    q = b.all; put('Dress', q['v'], q['n'], q['f'], q['t'], q['ft'], q['w'], 'Dress'); H = b.hair; put('Hair', H.v, H.nn, H.f, H.t, H.ft, b.Wh, 'Hair')
    from acts import world; B = [(k, np.asarray(a).tolist(), np.asarray(t).tolist(), up) for k, (a, t, up) in world(b.B).items()]; from sway import BODY; d['about'] = json.dumps(dict(meshes=meshes, bones=B, guards=[r * SIZE for *_, r in BODY], names=b.T.names)); np.savez_compressed(sys.argv[2] if len(sys.argv) > 2 else OUT + '/body.npz', **d); print('done', round(time.time() - T, 1), b.count())
if __name__ == '__main__': main()
