# Pictures of the sealed mechanism, drawn by tracer.cpp:  python preview.py [gray] [lod1] [draft] [film] [only=front,open,...] [out=folder]
# Needs pyoidn (Intel's Open Image Denoise) as well, to clean the last grain out.
import os, sys
here = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, here)
from sealed import *
from PIL import Image, ImageDraw
import pyoidn
A = sys.argv[1:]; gray = 'gray' in A; draft = 'draft' in A
want = next((a[5:].split(',') for a in A if a.startswith('only=')), None); OUT = next((a[4:] for a in A if a.startswith('out=')), os.path.join(here, 'Pictures')); os.makedirs(OUT, exist_ok=True)
objs = build(1 if 'lod1' in A else 0)
class Mat(ctypes.Structure): _fields_ = [('c', ctypes.c_void_p), ('n', ctypes.c_void_p), ('m', ctypes.c_void_p), ('size', ctypes.c_int), ('metres', ctypes.c_float), ('tint', ctypes.c_float * 3), ('rough', ctypes.c_float), ('flat', ctypes.c_int)]
class Light(ctypes.Structure): _fields_ = [(k, ctypes.c_float * 3) for k in ('at', 'x', 'y', 'col')]
hold = []; mats = (Mat * 6)()
for i, k in enumerate(MATS):
    a = [np.array(Image.open(os.path.join(here, 'Textures', k + s + '.png')).convert(c)) for s, c in (('', 'RGB'), ('_N', 'RGB'), ('_M', 'RGBA'))]; hold += a
    mats[i] = Mat(*[ptr(q) for q in a], a[0].shape[0], 1, (.21, .21, .21), .5, int(gray))
mats[5] = Mat(None, None, None, 1, 1, (.21, .21, .21) if gray else (.06, .24, .28), .25, 1)
def light(at, to, size, power, col):
    d = (V(to) - V(at)).normalized(); x = d.cross(V((0, 0, 1))).normalized() * (size / 2); y = d.cross(x.normalized()).normalized() * (size / 2)
    if x.cross(y).dot(d) < 0: y = y * -1
    return Light(V(at), x, y, tuple(c * power / (pi * size * size) for c in col))
lights = (Light * 4)(light((-2.8, -3.2, 3.8), (0, 0, 1), 1.2, 250, (1, .94, .86)), light((3.4, -2.2, 1.8), (0, 0, 1), 1.8, 75, (.85, .92, 1)), light((1.8, 3.4, 3.2), (0, 0, 1.2), 1.0, 220, (.9, .95, 1)), light((-3, 2.4, 2), (0, 0, 1), 1.5, 90, (1, 1, 1)))
def ball(c, r=.125, n=48):
    a, b = np.meshgrid(np.linspace(0, 2 * pi, 2 * n + 1), np.linspace(0, pi, n + 1)); p = np.stack([np.sin(b) * np.cos(a), np.sin(b) * np.sin(a), np.cos(b)], 2); q = np.stack([p[:-1, :-1], p[1:, :-1], p[1:, 1:], p[:-1, :-1], p[1:, 1:], p[:-1, 1:]], 2).reshape(-1, 3, 3); return q * r + np.array(c), q
SHOTS = {  # time (None: before repair), cogs, camera, aim, lens (36 mm wide film), width, height
 'closed-empty': (None, 0, (-1.5, -4.1, 1.9), (0, 0, 1.0), 50, 800, 1000), 'closed': (1.05, 1, (-1.5, -4.1, 1.9), (0, 0, 1.0), 50, 800, 1000),
 'half': (4.45, 1, (-1.5, -4.1, 2.3), (0, 0, 1.08), 47, 800, 1000), 'open': (6, 1, (-1.5, -4.1, 2.5), (0, 0, 1.12), 45, 800, 1000),
 'front': (None, 0, (0, -5, 1.25), (0, 0, 1.05), 60, 800, 1000), 'side': (None, 0, (5, 0, 1.25), (0, 0, 1.05), 60, 800, 1000), 'back': (1.05, 1, (1.6, 4.3, 1.8), (0, 0, 1.03), 52, 800, 1000),
 'above': (None, 0, (0, -.9, 5.4), (0, 0, 1.4), 70, 900, 900), 'above-open': (6, 1, (0, -2.2, 5.0), (0, 0, 1.6), 62, 900, 900),
 'spindles': (None, 0, (-.55, -2.1, 1.25), (0, -.6, .86), 52, 1000, 1000), 'gears': (2.0, 1, (-.55, -2.1, 1.25), (0, -.6, .86), 52, 1000, 1000),
 'window': (2.0, 1, (.55, 2.0, 1.15), (.05, .4, .85), 50, 900, 1000), 'dials': (None, 0, (-.6, -1.75, 2.5), (0, -.25, 1.68), 48, 1100, 900), 'relic': (6, 1, (-.7, -2.1, 2.75), (0, 0, 1.85), 50, 1000, 900)}
def draw(t, cogs, eye, at, lens, w, h, spp):
    P, N, T, M = [], [], [], []; now = pose(t or 0); now['Base'] = ('Base', turning((0, 0, 1), 0, PIVOT['Base']))
    for n, (part, m) in now.items():
        if part == 'Cog' and not cogs: continue
        o = objs[part]; P.append(o.corners(m)); N.append(o.n @ m[:3, :3].T); T.append(o.t); M.append(o.m)
    if (t or 0) > 3.9: p, n = ball(V(RELIC) + V((0, 0, now['Core'][1][2, 3] - PIVOT['Core'][2]))); P.append(p); N.append(n); T.append(np.zeros((len(p), 3, 2))); M.append(np.full(len(p), 5))
    P, N, T = (np.ascontiguousarray(np.concatenate(q), np.float32) for q in (P, N, T)); M = np.ascontiguousarray(np.concatenate(M), np.int32)
    f = (V(at) - V(eye)).normalized(); r = f.cross(V((0, 0, 1))).normalized(); u = r.cross(f); k = 18 / lens; big = max(w, h); cam = np.array([V(eye), r * (k * w / big), u * (k * h / big), f], np.float32)
    c, a, n = (np.zeros((h, w, 3), np.float32) for _ in range(3)); lib().render(ptr(P), ptr(N), ptr(T), ptr(M), len(M), ctypes.byref(mats), ctypes.byref(lights), 4, ptr(cam), w, h, spp, ptr(c), ptr(a), ptr(n)); o = np.empty_like(c)
    with pyoidn.Device(pyoidn.OIDN_DEVICE_TYPE_CPU) as d:
        d.commit(); q = pyoidn.Filter(d, pyoidn.OIDN_FILTER_TYPE_RT)
        for s, b in ((pyoidn.OIDN_IMAGE_COLOR, c), (pyoidn.OIDN_IMAGE_ALBEDO, a), (pyoidn.OIDN_IMAGE_NORMAL, n), (pyoidn.OIDN_IMAGE_OUTPUT, o)): q.set_image(s, b, pyoidn.OIDN_FORMAT_FLOAT3)
        q.set_bool('hdr', True); q.commit(); q.execute(); e = d.get_error(); q.release() if hasattr(q, 'release') else None
        if e: raise RuntimeError(e)
    x = np.maximum(o, 0) * 1.25; x = x * (2.51 * x + .03) / (x * (2.43 * x + .59) + .14); x = np.clip(x, 0, 1); return Image.fromarray((np.where(x < .0031308, x * 12.92, 1.055 * x ** (1 / 2.4) - .055) * 255 + .5).astype(np.uint8))
if __name__ == '__main__' and 'film' not in A:
    for k, (t, c, eye, at, lens, w, h) in SHOTS.items():
        if want and k not in want: continue
        s = 1 if draft else 2; draw(t, c, eye, at, lens, w * s, h * s, 12).save(os.path.join(OUT, ('gray-' if gray else 'colour-') + k + '.jpg'), quality=92); print('SEALED PICTURE', k, flush=True)
elif __name__ == '__main__':
    F = [draw(min(6, i * 6.6 / 48), True, (-1.35, -4.0, 2.35), (0, 0, 1.08), 45, 480, 600, 16) for i in range(49)]
    pal = F[36].quantize(220); G = [f.quantize(palette=pal, dither=Image.Dither.NONE) for f in F]; G[0].save(os.path.join(OUT, 'opening.gif'), save_all=True, append_images=G[1:], duration=[500] + [137] * 47 + [1500], loop=0)
    pick = [0, 5, 8, 14, 20, 26, 30, 33, 36, 39, 42, 47]; w, h = F[0].size; S = Image.new('RGB', (w * 6, h * 2)); d = ImageDraw.Draw(S)
    for i, k in enumerate(pick): x, y = i % 6 * w, i // 6 * h; S.paste(F[k], (x, y)); d.text((x + 14, y + 12), '%.1f s' % min(6, k * 6.6 / 48), fill=(235, 235, 235), font_size=28)
    S.save(os.path.join(OUT, 'opening-sheet.jpg'), quality=90)
