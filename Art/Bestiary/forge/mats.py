# What things are made of. Each maker returns a painter: (place, normal, how it bulges, how much sky it sees) -> colour, roughness, metal,
# height in metres and light of its own. Wear goes where hands, straps and stone would put it: edges bright, hollows dirty, feet muddy.
from forge import *
H3 = lambda c: srgb(c) if isinstance(c, str) else np.asarray(c, np.float32)
def _n(m, f, o=4, s=0): return fbm(m['P'] * f + m.get('seed', 0) * .37, o, s)
def edge(m, a=.10, b=.7): return smooth(m['cv'], a, b)
def pit(m, a=.05, b=.6): return smooth(-m['cv'], a, b)
def grime(m, much=1., f=20): return np.clip((1.05 - m['ao']) * 1.5 + _n(m, f, 4, 21) * .55 - .18, 0, 1) * much
def mud(m, z=.16, col='3a2f25'): return smooth(m['P'][:, 2], z, z * .1) * np.clip(.65 + _n(m, 26, 4, 22), 0, 1), H3(col)
def flesh(base, deep, blush, pale=None, warts=0., veins=0., spots=.5, wet=0., belly=None, scale=1., wrinkle=1., blood=None, floor=.14, extra=None):
    base, deep, blush = H3(base), H3(deep), H3(blush); pale = H3(pale) if pale is not None else base * 1.5
    def f(m):
        P, cv = m['P'], m['cv']; k = 1 / scale; big, mid = _n(m, 7 * k, 4, 1), _n(m, 30 * k, 4, 2); wr = _n(m, (150 * k, 150 * k, 60 * k), 4, 3); pore = cells(P * 420 * k, 4)[0]; c = mix(base, deep, np.clip(.42 + big * .8 + mid * .3, 0, 1)); c = mix(c, blush, np.clip(edge(m, .05, .6) * .55 + _n(m, 12 * k, 3, 5) * .45, 0, .75)); c = mix(c, pale, np.clip(smooth(-m['N'][:, 2], .1, .9) * .45 + edge(m, .4, 1.2) * .3, 0, .6) if belly is None else np.clip(belly(m), 0, 1)); c = mix(c, deep * .45, pit(m) * .7 + grime(m, .35)); H = .00055 * wr * wrinkle * scale - .00022 * pore * scale
        if spots: s = smooth(_n(m, 55 * k, 3, 6), .32, .5) * spots; c = mix(c, deep * .6, s)
        if warts: d, _ = cells(P * 62 * k, 7, .9); w = smooth(d, .30, .10) * smooth(_n(m, 9 * k, 2, 8), .02, .3) * warts; H = H + .0022 * w * scale; c = mix(c, blush * 1.1, w * .6)
        if veins: v = smooth(abs(_n(m, 15 * k, 3, 9)), .035, .0) * veins; H = H + .0007 * v * scale; c = mix(c, deep * .7, v * .6)
        r = .72 + .14 * wr + .08 * mid - .08 * edge(m) + .10 * pit(m) - .35 * wet; md, mc = mud(m, floor); c = mix(c, mc, md * .7); o = dict(col=c, rough=np.clip(r + .2 * md, .15, .95), H=H, glow=np.zeros_like(P))
        if extra: extra(m, o)
        return o
    return f
def leather(col='4a3324', dark='1f1611', worn='9a7550', scale=1., stitch=None, floor=.0):
    col, dark, worn = H3(col), H3(dark), H3(worn)
    def f(m):
        P = m['P']; g1, g2 = cells(P * 300 / scale, 3); grain = np.clip(g2 - g1, 0, .5); n, b = _n(m, 34, 4, 2), _n(m, 8, 3, 1); crk = smooth(abs(_n(m, 48, 3, 5)), .04, .0) * smooth(b, -.2, .4); c = mix(col, dark, np.clip(.35 + b * .8 + n * .3, 0, 1)); c = mix(c, worn, np.clip(edge(m, .1, .7) * .75 + smooth(n, .3, .6) * .25, 0, .85)); c = mix(c, dark * .5, np.clip(pit(m) * .8 + grime(m, .5) + crk * .5, 0, .9)); return dict(col=c, rough=np.clip(.62 - .16 * edge(m) + .15 * n + .2 * crk, .3, .95), H=.00045 * grain * scale - .0005 * crk + .0003 * n)
    return f
def texel(m):
    # How far apart the places being painted lie: what is finer than two of them can not be drawn, only beat against them.
    P = m['P']; k = min(len(P), 200000); return float(np.median(np.linalg.norm(np.diff(P[:k], axis=0), axis=1))) if k > 8 else .001
def threads(m, size=.0015, kind='linen'):
    # The threads of a cloth, lying across and down it. size: how wide one is. Threads narrower than the sheet can hold fade out and leave what the eye
    # keeps of them: uneven yarn, slubs, pulled and missing threads, never a regular grid. -> (-1..1, light or dark; height)
    P, N = m['P'], m['N']; t = max(texel(m), 1e-5); sd = m.get('seed', 0) * .37; up = np.clip(np.abs(N[:, 2]), 0, 1); band = lambda w: 1 / max(w, 1.35 * t); Q = P + .0016 * np.stack([fbm(P * 21, 2, 51), fbm(P * 21, 2, 52), fbm(P * 21, 2, 53)], 1)
    if kind == 'wool':          # fulled: no thread shows, only a nap brushed downward, felted knots, thin places
        a = band(size * 1.6); nap = fbm(Q * (a, a, a * .22) + sd, 3, 31); knot = cells(Q * band(.0055) + sd, 33)[0]; k = smooth(knot, .34, .12) * smooth(fbm(P * 19, 2, 34), .05, .35); mot = fbm(P * 70, 3, 35); return np.clip(.60 * nap + .30 * mot + .25 * k, -1, 1), .00022 * nap + .00045 * k + .00025 * mot
    coarse = kind == 'sack'; w = size * (1.15 if coarse else 1.); hi = band(w); lo = hi * (.10 if coarse else .055); warp = fbm(Q * (hi, hi, lo) + sd, 2, 41); weft = fbm(Q * (lo, lo, hi) + sd, 2, 42); flat = smooth(up, .75, .95); weft = weft * (1 - flat) + fbm(Q * (lo, hi, lo) + sd, 2, 43) * flat; slub = smooth(fbm(Q * (18, 18, band(w * 2.2)) + sd, 2, 44), .18, .5) + .7 * smooth(fbm(Q * (band(w * 2.2), band(w * 2.2), 22) + sd, 2, 45), .22, .5); y = (1.1 * warp + .85 * weft) * (1.1 if coarse else .8) + .45 * slub - .1
    seen_ = float(np.clip((w / t - 1.7) / 1.2, 0, 1))          # wide enough to be drawn one by one
    if seen_ > 0: a = np.arctan2(N[:, 1], N[:, 0]); s_ = P[:, 0] * -np.sin(a) + P[:, 1] * np.cos(a); y = y * (1 - .4 * seen_) + .45 * seen_ * np.sin(Q[:, 2] * pi / w + pi * np.floor(s_ / w)) * np.clip(.6 + 1.6 * weft, 0, 1)
    if coarse: gone = smooth(fbm(Q * (hi * .8, hi * .8, lo) + sd, 2, 46), .30, .48) * smooth(fbm(P * 11, 2, 47), .0, .3); y = y - .9 * gone
    return np.clip(y, -1, 1), (.00034 if coarse else .00015) * y
def cloth(col='6b2320', dark='2a0f10', worn=None, weave=620., dirt=.6, floor=.0, trim=None, kind='linen'):
    col, dark = H3(col), H3(dark); worn = H3(worn) if worn is not None else mix(col, np.full(3, .30, np.float32), .35)
    def f(m):
        n, big = _n(m, 40, 4, 2), _n(m, 6, 4, 1); th, H = threads(m, 1.05 / weave, kind); c = mix(col, dark, np.clip(.35 + big * .75 + n * .35, 0, 1)); c = mix(c, worn, np.clip(edge(m, .05, .5) * .6 + smooth(n, .25, .6) * .3, 0, .8)); g = np.clip(grime(m, dirt) + smooth(_n(m, 11, 4, 7), .15, .55) * dirt * .5, 0, .85); c = mix(c, H3('1d1712'), g); return dict(col=c * np.clip(1 + .26 * th, .6, 1.3)[:, None], rough=.90 - .06 * n, H=H + .0006 * n)
    return f
def metal(col='8c8a86', rust=.5, polish=.45, dark='2b2826', stain='6b3a1e', dents=1., glow=None, scale=1., gild=None):
    col, dark, stain = H3(col), H3(dark), H3(stain)
    def f(m):
        P = m['P']; n, big = _n(m, 45 / scale, 5, 2), _n(m, 10 / scale, 4, 1); scr = np.maximum(smooth(abs(_n(m, (30, 260, 420), 3, 5)), .03, 0), smooth(abs(_n(m, (420, 60, 160), 3, 6)), .025, 0)); e = edge(m, .1, .7); r = np.clip(smooth(big + n * .6 + (1 - m['ao']) * .9 + pit(m) * .5 - e * .5, .62 - rust * .75, 1.0 - rust * .65), 0, 1); c = mix(col, dark, np.clip(.30 + n * .5 + pit(m) * .6 + grime(m, .5), 0, .92)); c = mix(c, col * 1.45, np.clip(e * .8 + scr * .3, 0, 1)); rc = mix(stain, stain * .32, np.clip(.4 + n * .9, 0, 1)); fl = cells(P * 160 / scale, 8)[0]; dn = _n(m, 22 / scale, 3, 9)
        return dict(col=mix(c, rc, r), rough=np.clip(mix(.62 - polish * .55 + .16 * n - .08 * e + .06 * scr, .90, r), .12, .97), metal=np.clip(1 - r * 1.15 - grime(m, .35), 0, 1), H=r * (.0005 * n + .0004 * fl) * scale - .00018 * scr + .0010 * dents * dn * scale)
    return f
def wood(col='5b4128', dark='20150d', along=(0, 0, 1), worn='a88a5c', scale=1.):
    col, dark, worn = H3(col), H3(dark), H3(worn); a = unit(along)
    def f(m):
        P = m['P']; t = (P @ a)[:, None] * a; q = (P - t) * 1. + t * .07; n = fbm(q * 260 / scale, 4, 3); ring = np.sin(fbm(q * 60 / scale, 3, 4) * 26); crk = smooth(abs(fbm(q * 85 / scale, 3, 6)), .05, 0); big = _n(m, 12, 3, 1); c = mix(col, dark, np.clip(.4 + ring * .22 + n * .5 + big * .3, 0, 1)); c = mix(c, worn, edge(m) * .65); c = mix(c, dark * .4, np.clip(crk * .8 + grime(m, .5), 0, .9)); return dict(col=c, rough=.78 - .15 * edge(m) + .1 * n, H=.0006 * n * scale - .0016 * crk * scale + .0002 * ring * scale)
    return f
def bone(col='b9ae96', dirt='55473a', much=1., scale=1., floor=0.):
    col, dirt = H3(col), H3(dirt)
    def f(m):
        n, big = _n(m, 60 / scale, 4, 2), _n(m, 14 / scale, 4, 1); g = _n(m, (420, 420, 110), 3, 5); d = np.clip((1.12 - m['ao']) * 1.35 + n * .4 + big * .35 - .12, 0, 1) * much; crk = smooth(abs(_n(m, (60, 60, 24), 3, 8)), .035, .0) * smooth(big, -.25, .35); pt = smooth(cells(m['P'] * 330 / scale, 9)[0], .22, .08) * smooth(n, .0, .4); c = mix(col, dirt, np.clip(d, 0, .92)); c = mix(c * (.88 + .16 * g + .20 * big)[:, None], col * 1.25, edge(m) * .5); c = mix(c, dirt * .35, np.clip(crk * .75 + pt * .6 + pit(m) * .45, 0, .95)); return dict(col=c, rough=np.clip(.56 + .22 * d + .05 * g - .1 * edge(m), .3, .95), H=(.00025 * n + .00012 * g - .0007 * crk - .0005 * pt) * scale)
    return f
def stone(col='6c675f', dark='2c2a28', light='a59c8b', scale=1., cracks=1., glow=None, moss=None, layers=0., metalness=0.):
    col, dark, light = H3(col), H3(dark), H3(light)
    def f(m):
        P = m['P']; k = 1 / scale; big, n, fine = _n(m, 3.4 * k, 5, 1), _n(m, 16 * k, 5, 2), _n(m, 110 * k, 4, 3); a, b = cells(P * 7.5 * k + n[:, None] * .25, 5); cr = smooth(b - a, .055, .0) * smooth(big, -.45, .15) * cracks; a2, b2 = cells(P * 24 * k + n[:, None] * .3, 6); cr2 = smooth(b2 - a2, .05, 0) * smooth(n, .05, .45) * cracks; c = mix(col, dark, np.clip(.38 + big * .6 + n * .5, 0, 1)); c = mix(c, light, np.clip(edge(m, .08, .6) * .75 + smooth(fine, .25, .6) * .22, 0, .9)); 
        if layers: s = np.sin((P[:, 2] + n * .02) * 90 * k); c = c * (1 + .12 * layers * s)[:, None]
        c = mix(c, dark * .30, np.clip(cr * .9 + cr2 * .6 + pit(m) * .5 + grime(m, .45), 0, .95)); pocks = smooth(cells(P * 70 * k, 8)[0], .28, .12) * smooth(n, -.1, .4); o = dict(col=c, rough=np.clip(.86 - .10 * edge(m) + .08 * fine, .4, .98), H=(.0035 * n + .0009 * fine - .006 * cr - .0022 * cr2 - .0014 * pocks) * scale, glow=np.zeros_like(P))
        if moss: q = np.clip(smooth(m['N'][:, 2], .25, .85) * smooth(_n(m, 9 * k, 4, 11), -.1, .3), 0, 1); o['col'] = mix(o['col'], mix(H3(moss), H3(moss) * .4, np.clip(.5 + fine, 0, 1)), q * .85); o['H'] = o['H'] + .002 * q * (1 + fine)
        if glow is not None: g, w = glow(m, cr); o['glow'] = g * w[:, None]
        return o
    return f
def crystal(col='1f8a8c', glow='38f0e0', power=.8, tip=None):
    col, glow = H3(col), H3(glow)
    def f(m):
        n, v = _n(m, 22, 4, 2), smooth(abs(_n(m, 26, 3, 4)), .08, .0); k = np.clip(.35 + n * .7 + v * .5, 0, 1.3) if tip is None else np.clip(tip(m) + n * .3 + v * .3, 0, 1.4); return dict(col=mix(col * .5, col * 1.6, np.clip(edge(m) * .8 + v * .4, 0, 1)), rough=np.clip(.12 + .12 * n + .1 * v, .06, .5), H=.0006 * n, glow=glow * (k * power * (.45 + .9 * edge(m, .1, 1.2)))[:, None])
    return f
def eye(centres, look, r, iris, white='b8b09a', slit=False, glow=0., pupil=.93, lid=0., small=0.):
    # lid: how dark the upper lid's shadow lies on the ball; small: how much smaller the iris is (then the reddened white shows round it, and the iris has a dark rim).
    C = np.atleast_2d(np.asarray(centres, float)); L = np.atleast_2d(np.asarray(look, float)); L = L / np.linalg.norm(L, axis=1, keepdims=True); iris, white = H3(iris), H3(white)
    def f(m):
        d = ((m['P'][:, None] - C[None]) ** 2).sum(2); i = d.argmin(1); q = (m['P'] - C[i]) / r; a = (q * L[i]).sum(1); it = smooth(a, .70 + small, .84 + small * .5); s = np.cross(L[i], (0, 0, 1.)); s /= np.maximum(np.linalg.norm(s, axis=1, keepdims=True), 1e-6); side = abs((q * s).sum(1)); pu = smooth(side, .13, .07) * smooth(a, .78, .86) if slit else smooth(a, pupil, pupil + .035); n = _n(m, 700, 3, 3); c = mix(mix(white, white * (.8, .35, .3), np.clip(smooth(abs(_n(m, 300, 3, 5)), .05, 0) * .7 + smooth(a, .3, -.2), 0, 1)), iris * (1 + .5 * n)[:, None], it); c = c if not small else c * (1 - .75 * it * smooth(a, .92 + small * .2, .84 + small * .5))[:, None]; c = c if not lid else c * (1 - lid * smooth(q[:, 2], .02, .62))[:, None]; return dict(col=mix(c, np.full(3, .004, np.float32), pu), rough=.10 if not lid else .06, glow=iris * (it * (1 - pu) * glow)[:, None])
    return f
def plain(col, rough=.5, metal=0., glow=None, power=1.):
    c = H3(col)
    def f(m): n = _n(m, 60, 4, 2); return dict(col=mix(c, c * .4, np.clip(.3 + n * .6 + pit(m) * .5, 0, 1)), rough=np.clip(rough + .15 * n, .08, 1), metal=metal, H=.0002 * n, glow=np.zeros_like(m['P']) if glow is None else H3(glow) * (power * np.clip(.8 + n, .2, 1.5))[:, None])
    return f
