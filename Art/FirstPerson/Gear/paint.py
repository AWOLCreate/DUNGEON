"""Surfaces for worn gear, worked out for every texel from where it lies on the arm: colour, smoothness, metal and height in mm."""
import numpy as np
from armlib import smoothstep, gauss
def hash3(i, j, k, s):
    h = (i * 374761393 + j * 668265263 + k * 1274126177 + s * 974711) & 0xffffffff; h = ((h ^ (h >> 13)) * 1103515245) & 0xffffffff; return ((h ^ (h >> 16)) & 0xffff) / 65535.
def noise(P, s=0):
    P = P.astype(np.float32); f = np.floor(P); i = f.astype(np.int64); t = P - f; t = t * t * (3 - 2 * t); out = 0
    for a in (0, 1):
        for b in (0, 1):
            for c in (0, 1): out = out + hash3(i[:, 0] + a, i[:, 1] + b, i[:, 2] + c, s) * np.abs(1 - a - t[:, 0]) * np.abs(1 - b - t[:, 1]) * np.abs(1 - c - t[:, 2])
    return out
def fbm(P, size, oct=3, s=0): return sum(noise(P * (2 ** o / size) + 31.7 * o, s + o) * .5 ** o for o in range(oct)) / sum(.5 ** o for o in range(oct))
def cells(P, size, s=0):
    """distance to the nearest and second nearest of scattered points, in cells"""
    Q = P / size; f = np.floor(Q).astype(np.int64); d1 = np.full(len(P), 9., np.float32); d2 = d1.copy()
    for a in (-1, 0, 1):
        for b in (-1, 0, 1):
            for c in (-1, 0, 1):
                i, j, k = f[:, 0] + a, f[:, 1] + b, f[:, 2] + c; d = np.sqrt((i + hash3(i, j, k, s) - Q[:, 0]) ** 2 + (j + hash3(i, j, k, s + 7) - Q[:, 1]) ** 2 + (k + hash3(i, j, k, s + 13) - Q[:, 2]) ** 2)
                m = d < d1; d2 = np.where(m, d1, np.minimum(d2, d)); d1 = np.where(m, d, d1)
    return d1, d2
def rgb(h): return np.array([int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)])
mix = lambda a, b, t: a * (1 - t) + b * t
def mixc(a, b, t): return a * (1 - t[:, None]) + np.asarray(b) * t[:, None]

class C:
    """The texels of one part: P where (mm), N, E edge distances, st on the sheet (mm), X the part's own fields; and what is painted."""
    def __init__(c, P, N, E, st, X):
        c.P, c.N, c.E, c.st, c.X = P, N, E, st, X; n = len(P); c.col = np.ones((n, 3)); c.smo = np.zeros(n); c.met = np.zeros(n); c.h = np.zeros(n)
        c.edge = np.abs(E[:, 0]); c.outer = E[:, 0] >= 0
        # along the nearest edge, for stitching
        c.along = np.where(E[:, 1] <= E[:, 2], st[:, 0], st[:, 1])

# ---- grounds
def leather(c, base, seed=1, worn=.5, light=None, grain=1., smo=.34, crease=1.):
    P = c.P; big = fbm(P, 30, 3, seed); mid = fbm(P, 7, 3, seed + 3); d1, d2 = cells(P, 1.7, seed); pore = np.clip(d2 - d1, 0, .5) * 2
    cr = 1 - np.abs(2 * fbm(P * np.array([1, 1, .55]), 11, 3, seed + 9) - 1); cr = smoothstep(.975, 1.0, cr) * smoothstep(.50, .68, fbm(P, 15, 2, seed + 14))      # fine creases
    base = np.asarray(base); light = base * 1.55 + .05 if light is None else np.asarray(light)
    c.col = base[None] * (.78 + .30 * big + .16 * mid)[:, None]
    w = np.clip(smoothstep(3.2, .2, c.edge) * (.35 + .9 * mid) + .35 * smoothstep(.60, .78, big) * mid, 0, 1) * worn
    c.col = mixc(c.col, light, w); c.col *= (1 - .05 * cr * crease)[:, None]
    c.h = c.h + grain * (.030 * pore + .05 * (mid - .5)) - .025 * cr * crease; c.smo = smo + .10 * (big - .5) + .08 * w - .06 * (1 - pore); c.met = c.met * 0
def iron(c, base, seed=1, smo=.58, met=.85, worn=.6, dents=1., dark=.45):
    P = c.P; big = fbm(P, 38, 3, seed); mid = fbm(P, 6, 3, seed + 2); d1, _ = cells(P, 9., seed + 5); ham = smoothstep(.75, .1, d1)
    scr = np.zeros(len(P))
    for k, (a, b, f) in enumerate(((.9, .2, 1.), (-.5, .8, .8), (.3, -.95, .7))):
        q = c.st @ np.array([[a, -b], [b, a]]); n = noise(np.stack([q[:, 0] / 26, q[:, 1] / .55, q[:, 0] * 0 + k], 1), seed + 20 + k); scr = np.maximum(scr, smoothstep(.90, .97, n) * f)
    base = np.asarray(base); e = smoothstep(2.4, .3, c.edge) * (.45 + .8 * mid) * worn
    stain = smoothstep(.52, .75, fbm(P, 16, 3, seed + 8)) * dark
    c.col = base[None] * (.86 + .28 * big)[:, None]; c.col = mixc(c.col, base * .52, stain * .55); c.col = mixc(c.col, np.minimum(1, base * 1.42 + .06), np.clip(e + scr * .30, 0, 1))
    c.h = c.h - .055 * dents * ham - .010 * scr + .010 * (mid - .5); c.smo = smo + .10 * (big - .5) - .20 * stain + .10 * e - .05 * scr; c.met = np.full(len(P), met) - .22 * stain
def cloth(c, base, seed=1, weave=1.3, smo=.12, rough=1., worn=.25, st=None):
    P = c.P; st = c.st if st is None else st; big = fbm(P, 34, 3, seed); mid = fbm(P, 5, 3, seed + 2); a = st[:, 0] / weave; b = st[:, 1] / weave
    slub = noise(np.stack([a * .12, np.floor(b), b * 0], 1), seed + 5) * .5 + noise(np.stack([np.floor(a), b * .12, b * 0 + 4], 1), seed + 6) * .5
    over = (np.floor(a) + np.floor(b)) % 2; ha = np.sin(np.pi * (a % 1)); hb = np.sin(np.pi * (b % 1)); hh = np.where(over > 0, ha, hb)
    base = np.asarray(base); c.col = base[None] * (.80 + .22 * big + .12 * mid + .16 * (slub - .5) + .10 * (hh - .6))[:, None]; e = smoothstep(2.5, 0, c.edge) * worn * (.4 + mid); c.col = mixc(c.col, np.minimum(1, base * 1.25 + .05), np.clip(e, 0, 1))
    c.h = c.h + rough * (.10 * hh + .10 * (slub - .5)); c.smo = np.full(len(P), smo) + .03 * (big - .5); c.met = c.met * 0
def mail(c, base, seed=1, p=5.6, smo=.52, met=.85, st=None):
    """Riveted rings, four through each, hanging along the arm."""
    st = c.st if st is None else st; P = c.P; row = p * .56; R = p * .50; w = p * .125; best = np.full(len(st), -1.); idn = np.zeros(len(st)); y0 = np.floor(st[:, 1] / row)
    for dr in (-1, 0, 1, 2):
        r = y0 + dr; o = (r % 2) * p / 2; x0 = np.floor((st[:, 0] - o) / p + .5)
        for dc in (-1, 0, 1):
            cx = (x0 + dc) * p + o; cy = r * row; dx, dy = st[:, 0] - cx, st[:, 1] - cy; d = np.sqrt(dx * dx + dy * dy); q = w * w - (d - R) ** 2
            tilt = np.where(r % 2 == 0, 1, -1) * dx / R * .42 + dy / R * .16; h = np.where(q > 0, np.sqrt(np.maximum(q, 0)) + .5 * w + tilt, -1.); m = h > best; best = np.where(m, h, best); idn = np.where(m, hash3((x0 + dc).astype(np.int64), r.astype(np.int64), 0, seed), idn)
    ring = smoothstep(-.6, -.2, best); lev = np.clip((best + .3) / 1.1, 0, 1); big = fbm(P, 30, 3, seed); base = np.asarray(base)
    c.col = base[None] * (.62 + .25 * big + .22 * idn + .28 * lev)[:, None]; c.col = mixc(base[None] * .16, c.col, ring); c.h = c.h + np.where(best > -.9, best * .85, -.9); c.smo = mix(.15, smo + .1 * (idn - .5), ring); c.met = mix(.2, met, ring); c.ring = ring; c.lev = lev
# ---- marks
def stitch(c, dist, along, col, pitch=4.2, length=.62, r=.42, h=.35, groove=.10, where=None):
    """A row of stitches where dist (mm across the seam) is zero."""
    k = np.abs((along / pitch) % 1 - .5) * 2; body = smoothstep(length + .12, length - .12, k); m = smoothstep(r + .15, r - .12, np.abs(dist)) * body
    if where is not None: m = m * where
    g = gauss(dist, .9); g = g if where is None else g * where
    c.h = c.h - groove * g + h * m * np.sqrt(np.clip(1 - (dist / (r * 1.2)) ** 2, 0, 1)); c.col = mixc(c.col * (1 - .22 * g * (1 - m))[:, None], col, m); c.smo = mix(c.smo, .2, m)
def groove(c, dist, w=.6, d=.35, dark=.4, where=None):
    g = gauss(dist, w); g = g if where is None else g * where; c.h = c.h - d * g; c.col = c.col * (1 - dark * g)[:, None]
def ridge(c, dist, w=.9, d=.4, where=None, light=.12):
    g = gauss(dist, w); g = g if where is None else g * where; c.h = c.h + d * g; c.col = c.col * (1 + light * g)[:, None]

def quilt(c, base, seed=1, pitch=20., along='z', z0=0., deep=.9):
    cloth(c, base, seed, 1.25, .10, 1.); q = (c.P[:, 2] - z0) / pitch if along == 'z' else c.st[:, 0] / pitch; d = np.abs((q + .5) % 1 - .5) * pitch; g = gauss(d, 1.6)
    c.col *= (1 - .30 * g)[:, None]; c.h += deep * (1 - np.exp(-d / 2.6)); o = c.st[:, 0] if along == 'z' else c.st[:, 1]; stitch(c, d, o, np.asarray(base) * 1.25, 3.6, .55, .4, .22, .1); pk = fbm(np.stack([o / 5, d / 14, np.floor(q + .5) * 3], 1), 1., 2, seed + 4); c.h += .5 * (pk - .5) * gauss(d, 5.)
def hide(c, base, seed=1, light=None):
    leather(c, base, seed, .5, light, .6, .18); f = fbm(np.stack([c.st[:, 0] / .8, c.st[:, 1] / 7, c.st[:, 0] * 0], 1), 1., 3, seed + 6); m = smoothstep(.35, .75, fbm(c.P, 20, 3, seed + 8)); c.col *= (1 + (f - .5) * .5 * (.4 + .6 * m))[:, None]; c.h += .12 * (f - .5)
def crystal(c, base, seed=1):
    v = fbm(c.P, 5, 3, seed); c.col = np.asarray(base)[None] * (.62 + .75 * v)[:, None] + .16 * smoothstep(.62, .75, v)[:, None]; c.smo = np.full(len(v), .9); c.met = np.full(len(v), .1); c.h = c.h * 0
