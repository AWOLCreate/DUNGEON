"""What things are made of, worked out for every texel from where it lies: colour (as seen on screen), smoothness, metal, and height in mm."""
import numpy as np, ctypes
from kit import C, fp, ln, smoothstep, bump
def fbm(p, size, oct=4, gain=.5, s=0):
    """about -1..1; size: mm a feature"""
    p = np.ascontiguousarray(np.asarray(p) + s * 13.7, np.float32); o = np.empty(len(p), np.float32); C.fbm(fp(p), ln(len(p)), ctypes.c_float(1 / size), oct, ctypes.c_float(gain), fp(o)); return o
def cells(p, size, loose=1., s=0): p = np.ascontiguousarray(np.asarray(p) + s * 7.3, np.float32); a, b, c = (np.empty(len(p), np.float32) for _ in range(3)); C.cells(fp(p), ln(len(p)), ctypes.c_float(1 / size), ctypes.c_float(loose), fp(a), fp(b), fp(c)); return a, b, c
rgb = lambda h: np.array([int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)]) if isinstance(h, str) else np.asarray(h, float)
mix = lambda a, b, t: a + (b - a) * t
def over(d, col, t): d.col = d.col + (np.asarray(col) - d.col) * np.clip(t, 0, 1)[:, None]
def rnd(*k): x = np.sin(sum(np.asarray(q, float) * (127.1 + 184.6 * i) for i, q in enumerate(k))) * 43758.5453; return x - np.floor(x)
class D:
    """texels of one part: P, N, ao (1 open), cv (toward 1 on corners), uv (mm on the sheet) and the part's own numbers by name"""
    def __init__(s, **k): s.__dict__.update(k); n = len(s.P); s.col = np.ones((n, 3)); s.sm = np.zeros(n); s.me = np.zeros(n); s.H = np.zeros(n); s.top = 1 - s.inn
    def like(s): return D(**{k: s.__dict__[k] for k in ('P', 'N', 'ao', 'cv', 'uv', 'e', 'a', 'b', 'inn', 'fid', 'ft', 'fu', 'fv', 'pal', 'k', 'part')})
    def blend(s, o, t, raise_=0.): t = np.clip(t, 0, 1); s.col = s.col + (o.col - s.col) * t[:, None]; s.sm = mix(s.sm, o.sm, t); s.me = mix(s.me, o.me, t); s.H = mix(s.H, o.H + raise_, t)
# ---- grounds
def leather(d, base, seed=1, worn=.6, light=None, grain=1., sm=.36, crease=1., streak=0.):
    P = d.P; base = rgb(base); big = fbm(P, 42, 4, .55, seed); mid = fbm(P, 9, 4, .55, seed + 2); c1, c2, _ = cells(P, 1.55, 1., seed); pore = np.clip((c2 - c1) / .5, 0, 1); ridge = 1 - np.abs(fbm(P * [1, 1, .5], 10, 3, .5, seed + 4)); cr = smoothstep(.93, 1., ridge) * smoothstep(-.1, .5, fbm(P, 22, 2, .5, seed + 5)) * crease
    light = np.minimum(base * 1.75 + .07, 1) if light is None else rgb(light); d.col = base[None] * (1 + .26 * big + .16 * mid)[:, None]; d.col *= np.array([1.03, 1., .95]) ** (big[:, None] * 2); dirt = smoothstep(.93, .55, d.ao) * (.7 + .5 * mid); d.col *= (1 - .42 * np.clip(dirt, 0, 1))[:, None]
    w = np.clip((smoothstep(.12, .62, d.cv) * 1.1 + .75 * smoothstep(2.6, .2, np.abs(d.e))) * (.55 + .6 * mid + .25 * big) + .22 * smoothstep(.25, .8, big), 0, 1) * worn; over(d, light, w * .72); d.col *= (1 - .20 * cr - .10 * (1 - pore) * grain)[:, None]; d.H += grain * .055 * pore - .11 * cr + .06 * mid; d.sm = sm + .09 * big + .12 * w - .10 * dirt - .07 * (1 - pore); d.me *= 0
def steel(d, base='9a9da1', seed=1, sm=.66, worn=.7, dark=.6, rust=.25, ham=.5, brush=1.):
    P = d.P; base = rgb(base); big = fbm(P, 46, 4, .55, seed); mid = fbm(P, 8, 4, .55, seed + 2); c1, _, _ = cells(P, 10., .9, seed + 3); dent = smoothstep(6.2, 0., c1); q = d.uv; scr = np.zeros(len(P))
    for k, (a, b) in enumerate(((.96, .28), (.6, -.8), (.15, .99))): x = q @ np.array([[a, -b], [b, a]]); n = fbm(np.stack([x[:, 0] / 34, x[:, 1] / .8, 0 * x[:, 0] + k * 9], 1), 1., 2, .5, seed + 6 + k); scr = np.maximum(scr, smoothstep(.60, .78, n) * smoothstep(-.1, .4, fbm(P, 26, 2, .5, seed + 20 + k)))
    fine = fbm(np.stack([q[:, 0] / .55, q[:, 1] / 13, q[:, 0] * 0], 1), 1., 3, .6, seed + 9); hollow = np.clip(smoothstep(.93, .5, d.ao) * (.8 + .5 * mid), 0, 1); d.col = base[None] * (1 + .08 * big + .05 * mid + .035 * fine * brush)[:, None]; stain = np.clip(smoothstep(-.05, .55, fbm(P, 24, 4, .6, seed + 8)) * .5 + hollow, 0, 1) * dark; over(d, base * [.42, .41, .42], stain * .72); over(d, rgb('6b4a32'), hollow * rust * smoothstep(-.1, .5, mid) * 1.3)
    e = np.clip((smoothstep(.10, .55, d.cv) + .8 * smoothstep(1.7, .1, np.abs(d.e))) * (.6 + .5 * mid), 0, 1) * worn; over(d, np.minimum(base * 1.26 + .06, 1), e * .8 + scr * .28); d.H += -.10 * ham * dent + .010 * fine * brush - .022 * scr + .018 * mid; d.sm = sm + .07 * big + .05 * fine * brush - .26 * stain + .10 * e - .10 * scr - .3 * hollow * rust; d.me = np.clip(1. - .30 * hollow * rust * 2 - .10 * stain, .5, 1)
def cloth(d, base, seed=1, weave=1.35, sm=.13, rough=1., worn=.35, st=None):
    P = d.P; st = d.uv if st is None else st; base = rgb(base); big = fbm(P, 40, 4, .55, seed); mid = fbm(P, 7, 4, .55, seed + 2); wob = fbm(P, 30, 2, .5, seed + 7) * 1.2; a, b = (st[:, 0] + wob) / weave, (st[:, 1] + wob * .6) / weave; i, j = np.floor(a), np.floor(b); fa, fb = a - i, b - j; ov = (i + j) % 2; ha = np.sin(np.pi * fa) ** .7; hb = np.sin(np.pi * fb) ** .7; h = np.where(ov > 0, ha * (.6 + .4 * hb), hb * (.6 + .4 * ha)); slub = np.where(ov > 0, fbm(np.stack([i * 3.1, b * .16, b * 0], 1), 1., 2, .5, seed + 3), fbm(np.stack([a * .16, j * 3.1, b * 0 + 5], 1), 1., 2, .5, seed + 4))
    d.col = base[None] * (.96 + .13 * big + .09 * mid + .10 * slub + .13 * (h - .7))[:, None]; dirt = np.clip(smoothstep(.95, .5, d.ao) * (.8 + .4 * mid), 0, 1); d.col *= 1 - (.40 * dirt)[:, None] * np.array([.8, .95, 1.1]); w = np.clip((smoothstep(.15, .6, d.cv) + smoothstep(2., .1, np.abs(d.e))) * (.5 + .6 * mid), 0, 1) * worn; over(d, np.minimum(base * 1.28 + .05, 1), w * .6); d.H += rough * (.11 * h + .05 * slub) + .05 * mid; d.sm = sm + .03 * big + .02 * h; d.me *= 0
def mail(d, base='8b8e92', seed=1, p=5.2, sm=.62, st=None, dark='17171a'):
    """Riveted rings, each through four others, in rows that hang along the arm."""
    st = d.uv if st is None else st; row = p * .54; Rr = p * .47; w = p * .135; best = np.full(len(st), -2.); idn = np.zeros(len(st)); riv = np.zeros(len(st)); y0 = np.floor(st[:, 1] / row)
    for dr in (-1, 0, 1, 2):
        r = y0 + dr; o = (r % 2) * p / 2; x0 = np.floor((st[:, 0] - o) / p + .5)
        for dc in (-1, 0, 1): cx = (x0 + dc) * p + o; cy = r * row; t = rnd(cx, cy, seed); dx, dy = st[:, 0] - cx, (st[:, 1] - cy) * (1 + .08 * (t - .5)); q = np.hypot(dx, dy); u = w * w - (q - Rr) ** 2; h = np.where(u > 0, np.sqrt(np.maximum(u, 0)) + dy / Rr * .52 + np.abs(dx) / Rr * .12 * np.where(r % 2 == 0, 1, -1), -2.); m = h > best; best = np.where(m, h, best); idn = np.where(m, t, idn); riv = np.where(m, np.exp(-((dx - Rr * .1) ** 2 + (dy + Rr) ** 2) / .32), riv)
    on_ = smoothstep(-1.1, -.5, best); lev = np.clip((best + .6) / 1.7, 0, 1); base = rgb(base); big = fbm(d.P, 34, 3, .5, seed); d.col = base[None] * (.66 + .12 * big + .20 * (idn - .5) + .42 * lev)[:, None]; d.col = rgb(dark)[None] * (1 - on_)[:, None] + d.col * on_[:, None]; over(d, rgb('6b4a32'), on_ * smoothstep(.2, .7, fbm(d.P, 13, 3, .5, seed + 3)) * .35 * (1 - lev)); d.H += np.where(best > -1.5, best * .80 + .35 * riv, -1.25); d.sm = mix(.14, sm + .10 * (idn - .5) + .06 * lev, on_); d.me = on_ * 1.
def hide(d, base='4b3b2b', seed=1, light=None): leather(d, base, seed, .5, light, .7, .20); st = d.uv; f = fbm(np.stack([st[:, 0] / .8, st[:, 1] / 9, st[:, 0] * 0], 1), 1., 3, .6, seed + 6); m = smoothstep(-.3, .4, fbm(d.P, 22, 3, .5, seed + 8)); d.col *= (1 + .34 * f * (.35 + .65 * m))[:, None]; d.H += .13 * f * m
def fur(d, base='2a241e', tip='6d5c49', seed=1): st = np.stack([d.b / 26, d.a / 11, d.b * 0], 1); f = fbm(st, 1., 3, .6, seed); base = rgb(base); d.col = base[None] * (1 + .4 * f)[:, None]; over(d, rgb(tip), smoothstep(8, 26, d.a) * (.45 + .5 * f)); d.H += .28 * f; d.sm = .22 + .06 * f; d.me *= 0; d.col *= (.5 + .5 * smoothstep(0, 9, d.a) * smoothstep(.2, .9, d.ao))[:, None]
def bone(d, base='cdbf9f', seed=1): n = fbm(d.P, 7, 4, .55, seed); g = fbm(np.stack([d.b / 14, d.a / 9, d.b * 0], 1), 1., 3, .6, seed + 3); base = rgb(base); d.col = base[None] * (1 + .10 * n + .08 * g)[:, None]; over(d, rgb('5e4a31'), .8 * smoothstep(.15, .6, g) * .5 + .75 * smoothstep(.95, .5, d.ao)); over(d, rgb('e9e0c8'), smoothstep(.2, .6, d.cv) * .5); d.H += .10 * g; d.sm = .42 + .10 * n; d.me *= 0
def crystal(d, base='4c9fe8', seed=1): v = fbm(d.P, 5, 4, .6, seed); u = fbm(d.P, 1.8, 3, .5, seed + 2); base = rgb(base); d.col = base[None] * (.72 + .5 * v)[:, None]; over(d, np.minimum(base * 1.2 + .28, 1), smoothstep(.2, .7, v) * .5 + smoothstep(.1, .5, d.cv) * .45); over(d, base * .28, smoothstep(.3, .7, -u) * .4); d.sm = .93 - .05 * np.abs(u); d.me = .05 + 0 * v
def skin(d):
    """Pale: the material's own colour is laid over it. Only what a hand has at this distance: a little more blood at knuckles and fingertips, pores, the fine net of lines."""
    P = d.P; big = fbm(P, 30, 4, .5, 3); c1, c2, _ = cells(P, 1.7, 1., 5); net = smoothstep(.0, .45, c2 - c1); warm = np.zeros(len(P)); d.col[:] = (.965, .955, .95); d.col *= (1 + .028 * big)[:, None]; own = d.fid > -.5; warm = np.maximum(warm, np.where(own, .55 * smoothstep(.55, 1., d.ft / d.k), 0)); warm = np.maximum(warm, d.b * 1.); d.col *= 1 - np.clip(warm, 0, 1)[:, None] * np.array([.0, .085, .10]); d.col *= (1 - .10 * smoothstep(.9, .4, d.ao))[:, None] ** np.array([.6, 1, 1.1]); d.H += .030 * net + .02 * big; d.sm = .46 + .05 * big - .05 * (1 - net); d.me *= 0
# ---- marks
def seam(d, dist, deep=.55, wide=.9, dark=.45, where=1.): g = np.exp(-(dist / wide) ** 2) * where; d.H -= deep * g; d.col *= (1 - dark * g)[:, None]
def ridge(d, dist, high=.5, wide=1.1, where=1., light=.10): g = np.exp(-(dist / wide) ** 2) * where; d.H += high * g; d.col *= (1 + light * g)[:, None]
def stitch(d, dist, run, thread='a98f62', pitch=4.6, length=.60, r=.46, h=.42, where=1.):
    """a row of thread where dist is zero; each stitch sinks at its ends"""
    k = np.abs((run / pitch) % 1 - .5) * 2; body = smoothstep(length + .16, length - .12, k); m = smoothstep(r + .18, r - .14, np.abs(dist)) * body * where; pit = np.exp(-(dist / .55) ** 2 - ((1 - k) / .22) ** 2) * where; g = np.exp(-(dist / 1.05) ** 2) * where; tw = .5 + .5 * np.sin(run * 5.2 + dist * 5); d.H += -.16 * g - .28 * pit * (1 - m) + h * m * np.sqrt(np.clip(1 - (dist / (r * 1.25)) ** 2, 0, 1)) * (1 - .4 * k * k); d.col *= (1 - .28 * g * (1 - m) - .35 * pit * (1 - m))[:, None]; over(d, rgb(thread) * 1., m * .96); d.col *= (1 - .16 * m * tw)[:, None]; d.sm = mix(d.sm, .22, m); d.me *= 1 - m
def hem(d, at=3., thread='a98f62', pitch=4.6, press=True, where=1.):
    """the stitched border of a leather or cloth part: a row along the nearest edge, the edge itself pressed down"""
    w = d.top * where; stitch(d, d.e - at, d.run, thread, pitch, where=w)
    if press: seam(d, d.e - at * 1.85, .22, .7, .22, w)
def panel(d, dist, high=.9, soft=.22, where=1.):
    """a layer sewn on top: dist > 0 inside it. -> how far inside, 0..1"""
    m = smoothstep(-soft, soft, dist) * where; d.H += high * m; d.col *= (1 - .45 * np.exp(-((dist + .35) / .55) ** 2) * where * (dist < .2))[:, None]; return m
