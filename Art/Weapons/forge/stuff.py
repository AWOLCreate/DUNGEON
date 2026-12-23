"""What weapons are made of. Each maker returns a painter: places on the surface in, colour, roughness, metal and relief out.
No light is painted: only the stuff, how it was worked, and where it has been rubbed, struck, sweated on or left damp."""
from noise import *
from math import pi
S = lambda *k: np.array(k, np.float32)


def lines(P, along, across, seed=0, oct=3):
    """Fine marks drawn out one way: noise stretched by the two scales (per metre)."""
    return fbm(P * S(*across) + seed * 1.7, 1., oct, .6)


def steel(tone=1., hue='c9c6c1', dark='2c2a29', rough=.34, polish=.12, scale=.55, hammer=0., grind=(60, 1500, 60), pits=.35, rust=.12, edge=.0045, blood=0., bevel=None, art=None, blue=0.):
    """Forged iron and steel. scale: how much black forge scale is left in the low places. hammer: depth of the hammer's facets (metres).
    grind: marks a metre along x, y, z. edge: width of the honed bevel. art(d) -> (0..1 mask, height, colour, metal, rough): inlay or engraving."""
    def go(d):
        P, ao, cv, sd = d['P'], d['ao'], d['cv'], d['seed']; n = len(P); big, mid, fine = fbm(P + sd, 14, 5, .55), fbm(P - sd, 70, 4, .55), fbm(P + 3 * sd, 420, 3, .6); gr = lines(P, 1, grind, sd, 3); H = np.zeros(n, np.float32)
        base = lin(hue) * tone; col = base * (1 + .08 * big + .05 * mid + .11 * gr)[:, None]; r = rough + .06 * mid + .07 * big + .05 * fine + .07 * gr
        H += gr * 5e-6 + fine * 5e-6 + mid * 1.2e-5
        if hammer:
            a, b, w = cells(P * S(1, .8, 1) + .013 * big[:, None], 85, .9); H += -hammer * np.exp(-(a * 85 / .42) ** 2) + mid * hammer * .25; col = col * (1 + .10 * (w - .5))[:, None]; r = r + .06 * (w - .5)
        # scale and old oil lying where nothing rubs
        low = np.clip((1 - ao) * 1.5 + .26 * big + .16 * mid + .12 * gr - .12, 0, 1) * scale; low = np.clip(low * (1 - step(cv, .15, .5)), 0, 1); dk = lin(dark) * (1 + .25 * mid)[:, None]; col = mix(col, dk, low); r = r + .22 * low; m = 1 - .35 * low
        if pits:
            a, b, w = cells(P + .002 * mid[:, None], 520, 1.); mask = step(fbm(P + 7 * sd, 26, 4, .6) + .35 * (1 - ao), .18, .62) * pits; hole = step(a * 520, .34, .12) * (w > .45) * mask; H -= hole * 7e-5; col = mix(col, lin('1f1a17'), hole * .75); r = r + .25 * hole
        if rust:
            q = fbm(P - 5 * sd, 38, 6, .62) + .9 * (1 - ao) - .25 * cv; k = step(q, .52, .95) * min(1, rust * 2.2); rc = ramp(.5 + .6 * fine + .3 * mid, (0., '2b1409'), (.5, '54290f'), (1., '7a4520')); col = mix(col, rc, k * .85); r = r + .32 * k; m = m * (1 - .85 * k); H += k * 2e-5 * (1 + fine)
        # rubbed bright on what stands proud
        hi = step(cv, .16, .62) * (.55 + .45 * step(mid + .5 * fine, -.35, .35)); col = mix(col, lin('d8d5cf') * (.85 * tone + .15), hi * .62); r = r - .10 * hi; m = np.clip(m + hi * .3, 0, 1)
        if 'ea' in d and edge:
            e = np.minimum(d['ea'] if bevel != 'b' else 9, d['eb'] if bevel != 'a' else 9); jag = edge * (1 + .06 * fbm(P + sd, 40, 3, .6)); k = step(e, jag * 1.04, jag * .96); hone = lines(P, 1, (300, 2600, 300), sd + 4, 2); col = mix(col, lin('dedcd8') * (.60 + .28 * min(tone, 1.) + .09 * hone)[:, None], k * .86); r = r * (1 - k) + k * (.26 + .08 * hone + .05 * mid); H = H * (1 - .7 * k) + k * hone * 3e-6; m = np.maximum(m, k)
            nick = step(cells(P * S(0, 1, 0) + sd, 48, 1.)[0] * 48, .10, .02) * step(e, .0022, .0004); H -= nick * 1.2e-4
        if polish: r = r - polish * step(ao, .7, 1) * (.5 + .5 * step(big, -.3, .3))
        if blue: col = mix(col, lin('3a4668') * 1.2, np.full(n, blue, np.float32) * (1 - low))
        if blood:
            q = step(fbm(P + 11 * sd, 30, 5, .6) + .8 * (1 - ao), .55, .9) * blood; col = mix(col, lin('2a0806'), q); r = r + .15 * q; m = m * (1 - q)
        o = dict(col=col, rough=r, metal=m, H=H)
        if art:
            k, h, c, me, ro = art(d); k = np.asarray(k, np.float32); o['col'] = mix(o['col'], c, k); o['H'] = o['H'] + h; o['metal'] = o['metal'] * (1 - k) + k * me; o['rough'] = o['rough'] * (1 - k) + k * ro
        return o
    return go


def gilt(kind='brass', worn=.5, tarnish=.5, engrave=None, hammer=0.):
    """Brass, bronze, gold, silver, copper: warm metals and their own tarnish."""
    hue, dk, pat = dict(brass=('a88a55', '35260f', '4c4a2a'), bronze=('8f6e44', '261a10', '3f5a4a'), gold=('d3aa5c', '4a3010', '5a4018'), silver=('d9d6cf', '262422', '3a3836'), copper=('a8694a', '3a1c10', '4a7a68'))[kind]
    def go(d):
        P, ao, cv, sd = d['P'], d['ao'], d['cv'], d['seed']; a, b, c = fbm(P + sd, 22, 5, .55), fbm(P - sd, 130, 4, .55), fbm(P + 2 * sd, 700, 2, .6); H = b * 1.2e-5 + c * 3e-6; col = lin(hue) * (1 + .10 * a + .08 * b)[:, None]; r = .33 + .08 * a + .08 * b + .04 * c; low = np.clip((1 - ao) * 1.7 + .3 * a + .25 * b - .15, 0, 1) * tarnish
        if hammer: q, _, w = cells(P, 160, .9); H -= hammer * np.exp(-(q * 160 / .42) ** 2)
        if engrave: e, h = engrave(d); H += h; low = np.clip(low + e * .8, 0, 1)
        col = mix(col, lin(dk), low * .88); r = r + .26 * low; m = 1 - .45 * low; g = step(a + .6 * (1 - ao) + .4 * b, .55, .95) * tarnish * (.7 if kind in ('bronze', 'copper') else .25); col = mix(col, lin(pat) * (1 + .3 * b)[:, None], g); m = m * (1 - .8 * g); r = r + .2 * g; hi = step(cv, .15, .6) * worn; col = mix(col, np.minimum(lin(hue) * 1.18, 1), hi); r = r - .10 * hi; return dict(col=col, rough=r, metal=np.clip(m, 0, 1), H=H)
    return go


def leather(tone='4a2f1e', deep='1c110b', pale='8a6544', grain=1., polish=.5, stitch=None):
    """Hide: pores and creases, dark with sweat in the low places, polished and pale where the hand runs. Uses 'f' (place across one turn of a
    wrap, 0..1) when the part has it, to darken and fray the edges of the strip."""
    def go(d):
        P, ao, cv, sd = d['P'], d['ao'], d['cv'], d['seed']; a, b = fbm(P + sd, 30, 5, .55), fbm(P - sd, 160, 4, .55); q, q2, w = cells(P + .0006 * b[:, None], 780, 1.); vein = step((q2 - q) * 780, .26, .02); cr = step(abs(fbm(P * S(1, 1.6, 1) + 9 * sd, 120, 3, .55)), .05, .0); H = -(vein * 2.6e-5 + cr * 3.5e-5) * grain + b * 2.5e-5
        t = np.clip(.45 + .38 * a + .22 * b + .10 * (w - .5) + .35 * (cv - .25) - .55 * (1 - ao), 0, 1); col = ramp(t, (0., deep), (.45, tone), (1., pale)); col = col * (1 - .22 * vein - .18 * cr)[:, None]; r = .62 + .10 * b + .12 * vein - polish * .30 * step(ao, .6, 1) * (.6 + .4 * step(a, -.4, .4))
        if 'f' in d: e = np.minimum(d['f'], 1 - d['f']); k = step(e, .10, .0); col = col * (1 - .45 * k)[:, None]; r = r + .15 * k; H -= k * 5e-5; worn = step(np.abs(d['f'] - .5), .38, .05) * step(a, -.1, .5); col = mix(col, lin(pale), worn * .22)
        return dict(col=col, rough=r, metal=0, H=H)
    return go


def cord(tone='6b5a42', deep='241a10', twist=900., fibre=1.):
    """Twisted cord or thong, linen, hemp or sinew."""
    def go(d):
        P, ao, cv, sd = d['P'], d['ao'], d['cv'], d['seed']; a, b = fbm(P + sd, 40, 4, .55), fbm(P - sd, 500, 3, .6); ply = np.sin((d['a'] + d['b'] * 1.4) * twist * 2 * pi / 1.) if twist else b; H = ply * 4e-5 * fibre + b * 2e-5; t = np.clip(.5 + .3 * a + .16 * b + .16 * ply - .7 * (1 - ao), 0, 1); return dict(col=ramp(t, (0., deep), (.6, tone), (1., tone)) * (1 + .12 * b)[:, None], rough=.78 + .08 * b, metal=0, H=H)
    return go


def wood(kind='ash', worn=.5, axis=(0, 1, 0), centre=(.02, 0, .035), char=0., grain=1.):
    """Split along the grain: rings round a heart that lies outside the staff, long fibres, pores, hand polish and handling dirt."""
    pale, mid, dark, ring, rr = dict(ash=('8c7252', '5f4832', '2a1d12', 420, .52), oak=('7d6040', '553b24', '24170d', 300, .55), yew=('b5733a', '8a4a20', '40200f', 520, .42), walnut=('6e4c32', '46301f', '1c120b', 380, .46), ebony=('3a302a', '231c18', '0c0908', 500, .36), bog=('5a4a38', '382c20', '15100b', 420, .55), birch=('c4a67c', '9a7a50', '5a4128', 460, .5))[kind]
    ax = np.array(axis, np.float32); ax /= np.linalg.norm(ax)
    def go(d):
        P, ao, cv, sd = d['P'], d['ao'], d['cv'], d['seed']; y = P @ ax; Q = P - y[:, None] * ax; L = Q * 1. + y[:, None] * ax * .06; w = fbm(L + sd, 34, 4, .5); rad = np.linalg.norm(Q - S(*centre) + .006 * np.stack([w, w * 0, fbm(L - sd, 30, 3, .5)], 1), axis=1); s = rad * ring + 1.2 * w; f = s - np.floor(s); late = step(f, .45, .92) * step(f, 1., .95); fib = fbm(Q * 1. + y[:, None] * ax * .03 + sd, 900, 3, .65); pore = step(fbm(Q + y[:, None] * ax * .045 - 2 * sd, 1500, 2, .5), .42, .62) * (1 - late * .6); a = fbm(P + sd, 12, 4, .55)
        t = np.clip(.62 - .42 * late + .20 * fib + .22 * a, 0, 1); col = ramp(t, (0., dark), (.42, mid), (1., pale)); col = col * (1 - .40 * pore)[:, None]; H = (-pore * 6e-5 - late * 1.2e-5 + fib * 2e-5) * grain; r = rr + .10 * late + .12 * pore + .06 * fib; dirt = np.clip((1 - ao) * 1.4 + .30 * a - .1, 0, 1); col = mix(col, lin(dark) * .6, dirt * .75); r = r + .15 * dirt; k = worn * step(cv, .10, .5); col = mix(col, lin(pale), k * .5); r = r - .10 * worn * step(ao, .7, 1)
        if char: q = step(a + .5 * fib + char * 1.6 - .8, 0, .5); col = mix(col, lin('0f0c0a') * (1 + .4 * fib)[:, None], q); r = r + .2 * q; H -= q * 6e-5 * step(abs(fbm(P, 160, 3, .5)), .08, 0)
        return dict(col=col, rough=np.clip(r, .2, 1), metal=0, H=H)
    return go


def bone(tone='cdbb97', deep='4a3820', polish=.4, crack=.6, mid='9a835c'):
    def go(d):
        P, ao, cv, sd = d['P'], d['ao'], d['cv'], d['seed']; a, b = fbm(P + sd, 26, 5, .55), fbm(P * S(1, .25, 1) - sd, 420, 4, .6); ck = step(abs(fbm(P * S(1, .16, 1) + 4 * sd, 75, 4, .55)), .035, .0) * step(fbm(P - 3 * sd, 18, 3, .5), -.1, .35) * crack; po = step(cells(P, 900, 1.)[0] * 900, .30, .1) * step(a, .0, .5); t = np.clip(.72 + .25 * a + .14 * b - .8 * (1 - ao) + .25 * cv, 0, 1); col = ramp(t, (0., deep), (.5, mid), (1., tone)); col = mix(col, lin('2a1c10'), np.clip(ck + po * .5, 0, 1) * .8); return dict(col=col, rough=.52 + .1 * b - polish * .22 * step(ao, .6, 1) + .2 * ck, metal=0, H=b * 1.5e-5 - ck * 1.2e-4 - po * 4e-5)
    return go


def cloth(tone='6a2420', deep='220a0a', weave=1500., stain=.4):
    def go(d):
        P, ao, cv, sd = d['P'], d['ao'], d['cv'], d['seed']; u, v = d['b'] * weave, d['a'] * weave; k = np.floor(u) + np.floor(v); fu, fv = u - np.floor(u) - .5, v - np.floor(v) - .5; over = (k % 2 == 0); h = np.where(over, np.cos(fv * pi) * .5 + .5, np.cos(fu * pi) * .5 + .5).astype(np.float32); a, b = fbm(P + sd, 34, 5, .55), fbm(P - sd, 600, 2, .6); t = np.clip(.5 + .35 * a + .2 * (h - .5) - .8 * (1 - ao), 0, 1); col = ramp(t, (0., deep), (1., tone)) * (1 + .12 * b)[:, None]; q = step(a + .5 * (1 - ao), .35, .8) * stain; return dict(col=mix(col, lin('1a120b'), q * .7), rough=.88 - .1 * q, metal=0, H=(h * 5e-5 + b * 1.5e-5))
    return go


def stone(tone='6d6a64', deep='24221f', vein=None, glow=None, size=1.):
    """Quarried stone: chipped faces, grit, lichen in the damp places; vein: colour of a seam running through it."""
    def go(d):
        P, ao, cv, sd = d['P'], d['ao'], d['cv'], d['seed']; a, b, c = fbm(P + sd, 16 * size, 6, .58), fbm(P - sd, 110 * size, 5, .6), fbm(P + 5 * sd, 900, 2, .6); q, q2, w = cells(P + .004 * b[:, None], 60 * size, 1.); chip = step((q2 - q) * 60 * size, .10, .0) * step(a, -.2, .4); t = np.clip(.5 + .35 * a + .2 * b + .12 * c + .45 * (cv - .2) - .7 * (1 - ao), 0, 1); col = ramp(t, (0., deep), (.55, tone), (1., 'a19c92')); H = b * 1.3e-4 + c * 3e-5 - chip * 2.4e-4 + a * 1e-4; r = .82 + .08 * c; o = dict(metal=0)
        lich = step(fbm(P - 8 * sd, 42, 5, .6) + .5 * (1 - ao), .55, .85); col = mix(col, lin('4c5238') * (1 + .3 * c)[:, None], lich * .45)
        if vein: s = abs(fbm(P * S(1, .7, 1) + 2 * sd, 20 * size, 4, .55)); k = step(s, .055, .012); col = mix(col, lin(vein), k); r = r - .35 * k; H += -k * 1.5e-4; o['glow'] = lin(glow)[None] * (k * step(s, .03, .0))[:, None] * 2.2 if glow else np.zeros((len(P), 3), np.float32)
        return dict(col=col, rough=r, H=H, **o)
    return go


def gem(tone='2c5fa8', deep='081226', light=None, clear=.5, power=1.):
    """Cut or grown crystal: clouded inside, sharp-faced, brighter toward its thin places. light: a glow held inside, never flat."""
    def go(d):
        P, ao, cv, sd = d['P'], d['ao'], d['cv'], d['seed']; a, b = fbm(P + sd, 60, 5, .6), fbm(P * S(1, .4, 1) - sd, 260, 4, .6); q, q2, _ = cells(P + .003 * a[:, None], 130, 1.); crack = step((q2 - q) * 130, .06, .0); veil = step(fbm(P * S(1, .5, 1) + 5 * sd, 34, 3, .5), .05, .5); crack = crack * veil; t = np.clip(.26 + .20 * a + .06 * b + .55 * cv + .22 * veil - .3 * (1 - ao), 0, 1); col = ramp(t, (0., deep), (.62, tone), (1., tone)); col = mix(col, np.minimum(lin(tone) * 1.9 + .05, 1), np.clip(crack * .35 + step(cv, .45, .9) * .45, 0, 1)); o = dict(col=col, rough=.07 + .04 * step(b, 0, .6) + .06 * crack, metal=np.full(len(P), .30, np.float32), H=b * 2e-6 - crack * 1e-5)
        if light: k = np.clip(.10 + .50 * veil * step(ao, 0, .8) + .22 * step(a, -.2, .6) + .45 * crack - .5 * step(cv, .4, .9), 0, 1); o['glow'] = lin(light)[None] * (k * power)[:, None]
        return o
    return go


def paper(tone='c9b48a', deep='5a4326'):
    def go(d):
        P, sd = d['P'], d['seed']; a, b = fbm(P + sd, 60, 5, .6), fbm(P * S(1, 1, 1), 900, 2, .5); leaf = np.sin(P[:, 0] * 7800 + 1.2 * a) * .5 + .5; t = np.clip(.6 + .3 * a - .35 * leaf - .8 * (1 - d['ao']), 0, 1); return dict(col=ramp(t, (0., deep), (1., tone)), rough=.9, metal=0, H=leaf * 5e-5 + b * 1e-5)
    return go


def paint_over(under, colour, hold=.6, chip=.5, rough=.55):
    """A coat of paint on something: gone from edges and where it was struck."""
    def go(d):
        o = under(d); P, sd = d['P'], d['seed']; a, b = fbm(P + sd, 24, 6, .6), fbm(P - sd, 200, 4, .6); keep = step(.5 + .5 * a + .28 * b - 1.3 * chip * d['cv'] - .55 * (1 - hold), .18, .30); c = lin(colour) if isinstance(colour, str) else colour(d); o['col'] = mix(o['col'], c * (1 + .16 * a + .10 * b)[:, None], keep * .94); o['rough'] = o['rough'] * (1 - keep) + keep * (rough + .1 * b); o['metal'] = o['metal'] * (1 - keep); o['H'] = o['H'] * (1 - .6 * keep) + keep * 4e-5; return o
    return go
