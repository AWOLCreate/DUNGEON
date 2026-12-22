# What things are made of. Each takes the texels of a part (see kit.paint) and gives colour, roughness, metal and relief. No light, no shadow: only the stuff itself and what the sea did to it.
from noise import *
from math import pi
sd_seg = lambda x, y, a, b: np.hypot(x - a[0] - (h := np.clip(((x - a[0]) * (b[0] - a[0]) + (y - a[1]) * (b[1] - a[1])) / ((b[0] - a[0]) ** 2 + (b[1] - a[1]) ** 2), 0, 1)) * (b[0] - a[0]), y - a[1] - h * (b[1] - a[1]))
def dome(d, r): return np.sqrt(np.clip(1 - (np.clip(d, 0, r) / r) ** 2, 0, 1))      # a cord of radius r seen from the side
def edge_of(t): return np.minimum(np.minimum(t['x'], t['w'] - t['x']), np.minimum(t['y'], t['h'] - t['y']))


def gold(H=None, worn=.5, tint=1.0, green=.35):
    # Old gilt over bronze: satin, not mirror. Rubbed bright on the high places, brown in the low, a little green where water stood.
    def go(t):
        q = t['q']; h = H(t) if H else np.zeros(len(q), np.float32); a, b, c = fbm(q, 26., 6, .55), fbm(q + 5, 95., 4, .6), fbm(q + 9, 9., 5, .55); hi = float(np.percentile(h, 97)) if H else 0; lo = float(np.percentile(h, 4)) if H else 0; k = np.clip((h - lo) / max(hi - lo, 1e-6), 0, 1) if hi > lo else np.full(len(q), .7, np.float32)
        col = ramp(np.clip(.5 + .5 * a + .2 * b, 0, 1), (.0, '7d5a26'), (.5, 'a07a38'), (1., 'c29a52')) * tint; low = (1 - smooth(k, .08, .5)) * (1 if H else .25); col = mix(col, srgb('3b2812')[None], low * .80); g = smooth(c + .5 * a - .15 + .25 * low, .12, .34) * green; col = mix(col, ramp(.5 + .7 * b, (0., '2f4a3e'), (1., '6b8a74')), g * (.35 + .5 * low)); metal = np.clip(1 - .55 * low - .85 * g, 0, 1); s1 = smooth(abs(fbm(q * np.array((1., .16, 1), np.float32), 420., 2, .5)), .05, .0); rough = .34 + .12 * a + .08 * b + .28 * low + .34 * g + .07 * s1 - .05 * smooth(k, .7, 1.) * worn
        return dict(col=col, rough=rough, metal=metal, H=h + (.00010 * a + .00005 * b) - .00003 * s1)
    return go


def iron(t):
    q = t['q']; a, b = fbm(q, 18., 6, .58), fbm(q + 4, 80., 4, .6); r = smooth(a + .3 * b, .05, .32); col = mix(ramp(.5 + .5 * b, (0., '1d1e20'), (1., '3a3d40')), ramp(.5 + .6 * b, (0., '2e160c'), (1., '6b3a1e')), r * .8); return dict(col=col, rough=.46 + .3 * r + .1 * b, metal=.95 - .8 * r, H=.00018 * a + .00010 * b + .00012 * r)


def pearl(t):
    # Black pearl: dark, a slow change of hue, not a lamp.
    q = t['P'].astype(np.float32); a = fbm(q, 60., 4, .5); n = t['N']; return dict(col=ramp(.5 + .55 * n[:, 2] * .5 + .5 * a, (0., '15181c'), (.5, '2b2f36'), (.8, '3c3a44'), (1., '4d5a58')), rough=np.full(len(q), .20, np.float32) + .06 * a, metal=.25)


def horn(dark='241009', mid='6a2f14', pale='c9a071', along='y', base=.30, tip=.92, ring=.0075):
    # Keratin, as spines, claws and the crab's own horns are: lengthwise fibres, growth rings crowding toward the root, a pale worn point.
    def go(t):
        q = t['q']; l = t['y'] / t['h']; a, b = fbm(q * np.array((3.2, .35, 1), np.float32), 40., 5, .6), fbm(q, 14., 5, .55); y = np.clip(l + .10 * b, 0, 1); col = ramp(y, (.0, dark), (base, mid), (tip, pale), (1., pale)) * (1 + .22 * a[:, None] + .12 * b[:, None]); r = np.sin((t['y'] * (1 + .5 * l) + .55 * ring * b + .10 * ring * a) / ring * 2 * pi); rr = smooth(r, .3, 1.) * (1 - smooth(l, .30, .75)) * (.6 + .8 * smooth(b, -.3, .4)); g = fbm(q * np.array((5., .12, 1), np.float32), 55., 4, .6); return dict(col=col * (1 - .10 * rr)[:, None], rough=np.clip(.46 + .14 * a + .12 * rr - .12 * smooth(l, .7, 1), .2, .8), H=(.00022 * a + .00055 * g) * (1 - .7 * l) + .00026 * rr)
    return go


def cloth(a='1d0a1c', b='3a1433', H=None, thread=None, weave=.00085, stain=.5, art=None):
    # A heavy twill: threads over and under, folds rubbed pale, salt at the hem. art(t) -> (0..1 how much gold thread, its height) worked over it.
    def go(t):
        q = t['q']; x, y = t['x'], t['y']; g1, g2, g3 = fbm(q, 7., 6, .55), fbm(q + 3, 60., 4, .6), fbm(q + 8, 300., 2, .5); u, v = (x + y) / weave / 2.0, y / weave; tw = np.sin((x / weave + np.floor(v) * .5) * pi) ** 2 * (.55 + .45 * np.sin(v * 2 * pi)); warp = .5 + .5 * np.sin((x * .8 + y) / weave * pi); col = ramp(np.clip(.5 + .55 * g1 + .18 * g2, 0, 1), (.0, a), (1., b)) * (1 + .20 * (tw - .5) + .16 * g3)[:, None]; e = edge_of(t); h = (.55 * tw + .45 * warp) * weave * .16 + .00016 * g2; rough = .86 + .06 * g2; metal = np.zeros(len(q), np.float32); salt = smooth(g1 + .5 * g2 + .55 * smooth(t['y'], .16, .0), .34, .62) * stain; col = mix(col, ramp(.5 + .5 * g2, (0., '4e4640'), (1., '8d8478')), salt * .38)
        if art is not None: k, hh, base = art(t); wear = smooth(g2 + .8 * g1, .40, .16); k = k * (.25 + .75 * wear); tt = .5 + .5 * np.sin((x * 1.7 + y * .9) / .0011 * pi); col = mix(col, ramp(np.clip(.45 + .4 * g2 + .25 * (tt - .5), 0, 1), (0., '5e4018'), (.6, '9a7332'), (1., 'c09a55')), k); metal = k * .62; rough = rough * (1 - k) + k * (.46 + .12 * g2); h = h * (1 - k) + (hh + .00012 * tt) * k
        return dict(col=col, rough=rough, metal=metal, H=h)
    return go
