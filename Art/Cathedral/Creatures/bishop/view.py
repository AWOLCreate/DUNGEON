# Quick looks at a mesh without a renderer, and the texture baker's hands. See rast.c.
import os, ctypes, subprocess, numpy as np, cv2
_h = os.path.dirname(os.path.abspath(__file__)); _so = '/tmp/rast.so'
if not os.path.exists(_so) or os.path.getmtime(_so) < os.path.getmtime(os.path.join(_h, 'rast.c')): subprocess.run(['gcc', '-O3', '-march=native', '-ffast-math', '-fopenmp', '-shared', '-fPIC', os.path.join(_h, 'rast.c'), '-o', _so, '-lm'], check=True)
_c = ctypes.CDLL(_so); _f = ctypes.POINTER(ctypes.c_float); _i = ctypes.POINTER(ctypes.c_int)
def tris(f): return np.concatenate([f[:, [0, 1, 2]], f[:, [0, 2, 3]]]).astype(np.int32) if f.shape[1] == 4 else f.astype(np.int32)


def raster(xy, z, tri, attr, w, h, depth=True, atri=None, grow=0.):
    xy = np.ascontiguousarray(xy, np.float32); tri = np.ascontiguousarray(tri, np.int32); atri = tri if atri is None else np.ascontiguousarray(atri, np.int32); attr = np.ascontiguousarray(attr, np.float32); k = attr.shape[1]; out = np.zeros((h, w, k), np.float32); zb = np.full((h, w), 1e9, np.float32); idn = np.full((h, w), -1, np.int32); zz = None if z is None else np.ascontiguousarray(z, np.float32)
    _c.raster(xy.ctypes.data_as(_f), zz.ctypes.data_as(_f) if zz is not None else None, tri.ctypes.data_as(_i), ctypes.c_long(len(tri)), atri.ctypes.data_as(_i), attr.ctypes.data_as(_f), k, w, h, out.ctypes.data_as(_f), zb.ctypes.data_as(_f), idn.ctypes.data_as(_i), int(depth), ctypes.c_float(grow)); return out, zb, idn


def raster_cut(xy, z, attr, w, h, ux=0, alpha=None, cut=.5):
    # Loose triangles (three corners each); alpha tested before depth is written, so what is behind a gap shows through it.
    xy, z, attr = (np.ascontiguousarray(a, np.float32) for a in (xy, z, attr)); k = attr.shape[1]; out = np.zeros((h, w, k), np.float32); zb = np.full((h, w), 1e9, np.float32); idn = np.full((h, w), -1, np.int32); al = None if alpha is None else np.ascontiguousarray(alpha, np.float32)
    _c.raster_cut(xy.ctypes.data_as(_f), z.ctypes.data_as(_f), ctypes.c_long(len(xy) // 3), attr.ctypes.data_as(_f), k, ux, al.ctypes.data_as(_f) if al is not None else None, al.shape[1] if al is not None else 0, al.shape[0] if al is not None else 0, ctypes.c_float(cut), w, h, out.ctypes.data_as(_f), zb.ctypes.data_as(_f), idn.ctypes.data_as(_i)); return out, zb, idn


def camera(eye, at, lens, res):
    e, a = np.array(eye, float), np.array(at, float); f = a - e; f /= np.linalg.norm(f); r = np.cross(f, (0, 0, 1)); r /= np.linalg.norm(r); u = np.cross(r, f); return e, np.stack([r, u, f]), lens / 36 * max(res)


def look(parts, eye, at, lens=85, res=(640, 720), ortho=0, grid=0, back=(46, 52, 56)):
    # parts: [(v, f, n, colour)]; colour one rgb or one per point (0..1, as seen). Two lamps, a rim, a little dark in the hollows.
    e, R, k = camera(eye, at, lens, res); w, h = res; acc = None
    V, F, N, C, o = [], [], [], [], 0
    for v, f, n, c in parts: t = tris(f); V.append(v); F.append(t + o); N.append(n); C.append(np.broadcast_to(np.asarray(c, np.float32), (len(v), 3))); o += len(v)
    V, F, N, C = np.concatenate(V), np.concatenate(F), np.concatenate(N), np.concatenate(C); p = (V - e) @ R.T
    s = w / ortho if ortho else k / np.maximum(p[:, 2], 1e-3); xy = np.stack([w / 2 + p[:, 0] * s, h / 2 - p[:, 1] * s], 1); out, zb, _ = raster(xy, p[:, 2], F, np.concatenate([N, C, V], 1), w, h); hit = zb < 1e8; n = out[..., :3]; n /= np.maximum(np.linalg.norm(n, axis=2, keepdims=True), 1e-6); view = -R[2]; n = np.where((n @ view)[..., None] < 0, -n, n)
    L = lambda d: np.clip(n @ (np.array(d, float) @ R / np.linalg.norm(d)), 0, 1); key, fill, rim = L((-.62, .62, -.55)), L((.8, -.1, -.45)), L((.75, .35, .62)); z = np.where(hit, zb, np.nan); zf = np.where(hit, zb, zb[hit].max() if hit.any() else 0).astype(np.float32); ao = np.zeros((h, w), np.float32)
    for q in (3, 8, 20): b = cv2.GaussianBlur(zf, (0, 0), q); ao += np.clip((zf - b) / (.0011 * q * (ortho or 1) / .5 * (640 / w) * 1.6 + 1e-6), 0, 1) / 3
    spec = np.clip(n @ ((lambda q: q / np.linalg.norm(q))((np.array((-.62, .62, -.55)) / np.linalg.norm((-.62, .62, -.55)) + np.array((0, 0, -1))) @ R)), 0, 1) ** 28
    lit = (.10 + .80 * key + .16 * fill)[..., None] * (1 - .55 * ao[..., None]) * out[..., 3:6] ** 2.2 + (.40 * rim * (1 - np.clip(n @ view, 0, 1)) ** 1.5)[..., None] * np.array((.6, .85, 1.)) + .10 * spec[..., None]; im = np.clip(lit, 0, 1) ** (1 / 2.2) * 255; im = np.where(hit[..., None], im, np.array(back)[None, None]).astype(np.uint8)[..., ::-1].copy()
    if grid and ortho:
        a = np.array(at, float); ax = 0 if abs(R[0, 0]) > .5 else 1; x0 = a[ax] * np.sign(R[0, ax]) - ortho / 2; z1 = a[2] + ortho * h / w / 2
        for q in np.arange(np.ceil((a[2] - ortho * h / w / 2) / grid) * grid, z1, grid): y = int((z1 - q) * w / ortho); m = abs(q / grid - round(q / grid / 5) * 5) < .1; cv2.line(im, (0, y), (w, y), (90, 200, 90) if m else (90, 120, 90), 1); m and cv2.putText(im, f'{q:.2f}', (2, y - 2), 0, .36, (120, 255, 120), 1)
        for q in np.arange(np.ceil(x0 / grid) * grid, x0 + ortho, grid): x = int((q - x0) * w / ortho); m = abs(q / grid - round(q / grid / 5) * 5) < .1; cv2.line(im, (x, 0), (x, h), (200, 90, 90) if m else (120, 90, 90), 1); m and cv2.putText(im, f'{q * np.sign(R[0, ax]):.2f}', (x + 2, h - 4), 0, .36, (255, 160, 120), 1)
    return im
def row(ims, gap=6): h = max(i.shape[0] for i in ims); return np.concatenate([cv2.copyMakeBorder(i, 0, h - i.shape[0], 0, gap, cv2.BORDER_CONSTANT) for i in ims], 1)
