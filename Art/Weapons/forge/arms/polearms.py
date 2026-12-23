"""Spears, blades on poles, and the scythe."""
from arms.kit import *


def spearhead(y0, y1, pts, th, mat, seed=1, n=130, body='diamond', bevel=.005, full=None, **kw):
    y = rows(y0, y1, n, tip=.3); hw = pw(y, *pts); return blade(y, -hw, hw, pw(y, *th), mat, body=body, bevel=bevel, seed=seed, name='head', fullers=full(y) if full else (), **kw)


def socket(y0, y1, r0, r1, mat, n=40, sz=1., facets=0, **kw):
    """A rolled socket: a cone with a worked mouth."""
    p = round_corners([(r0 * .86, y0), (r0 + .0016, y0), (r0 + .0020, y0 + .004), (r0 + .0016, y0 + .009), (r0, y0 + .011), (r1, y1), (0, y1 + .002)], [0, .001, .002, .001, .001, .001, 0], 3); return lathe(p, mat, n=n, sz=sz, name='socket', crease=34, lobes=(lambda t, y, q: q * (1 + .5 * (1 / np.cos(pi / facets) - 1) * np.cos(facets * t) * ease(y, y0 + .012, y0 + .03))) if facets else None, **kw)


@arm('IronSpear', {'steel': blade_steel(stamp(0, 1.355, .0070, 0), rough=.34), 'iron': IRON, 'wood': ASH, 'leather': BROWN, 'cord': st.cord('5e4c34')}, near=(1.18, 1.60), far=(-.83, -.40))
def spear(w):
    """The guild's line spear: a broad leaf head with a strong midrib and two stop-lugs on the socket, riveted to a stout ash pole, iron shoe at the foot."""
    w.add(spearhead(1.290, 1.580, [(1.290, .0150), (1.315, .0250), (1.350, .0405), (1.385, .0440), (1.440, .0360), (1.520, .0170), (1.565, .0045), (1.580, 0)], [(1.290, .0170), (1.36, .0130), (1.5, .0085), (1.58, .001)], 'steel', seed=6, bevel=.0075))
    w.add(place(lathe(np.c_[pw(np.linspace(0, 1, 40), (0, .0205), (.25, .0145), (.55, .0085), (1, .0012)), np.linspace(1.285, 1.480, 40)], 'steel', n=28, sz=.74, name='rib', crease=60)))
    w.add(socket(1.110, 1.292, .0290, .0205, 'iron', facets=8, n=48)); [w.add(quillons((s * .010, 1.232, 0), ([(0, 0, 0, .0110, .0120), (.001, 0, 0, .0110, .0120)], [(0, 0, 0, .0120, .0120), (.020, .002, 0, .0095, .0078), (.044, .007, 0, .0075, .0052), (.066, .015, 0, .0045, .0036), (.0780, .0215, 0, .0016, .0016)]) if s > 0 else ([(0, 0, 0, .0120, .0120), (.020, .002, 0, .0095, .0078), (.044, .007, 0, .0075, .0052), (.066, .015, 0, .0045, .0036), (.0780, .0215, 0, .0016, .0016)], [(0, 0, 0, .0110, .0120), (.001, 0, 0, .0110, .0120)]), 'iron', n=60, p=2.6, name='lug')) for s in (1, -1)]
    for f in (1, -1): w.add(rivet((0, 1.145, f * .0278), (0, 0, f), .0056, .0034, 'iron', n=14))
    r = by((-.79, .0245), (-.60, .0262), (-.45, .0255), (-.10, .0290), (0, .0335), (.12, .0290), (.60, .0262), (1.05, .0258), (1.13, .0250)); w.add(haft(-.712, 1.130, r, 'wood', sz=.96, seed=41, knots=4, m=150, under=[(-.130, .150), (-.500, -.440)])); w.add(strap_wrap(-.120, .140, lambda v: r(v) + .0006, 'leather', pitch=.0250, lift=.0016, sz=.96, n=40)); [w.add(cord_wrap(a, b, lambda v: r(v) + .0006, 'cord', d=.0042, sz=.96, n=36)) for a, b in ((-.142, -.118), (.138, .162), (-.500, -.440))]
    w.add(eye(1.080, 1.106, .0278, .0268, 'iron', p=2., soft=.003, name='band')); w.add(place(socket(0, .085, .0278, .0155, 'iron', facets=8, n=48), rot((1, 0, 0), 180), (0, -.690, 0)), lathe(round_corners([(0, -.8120), (.0040, -.8080), (.0110, -.7860), (.0158, -.7740), (.0150, -.7680), (0, -.7670)], [0, .001, .002, .002, .001, 0], 3), 'iron', n=24, name='ferrule'))


@arm('IronGlaive', {'steel': blade_steel(stamp(.014, 1.340, .0080, 0), rough=.33), 'iron': IRON, 'wood': st.wood('oak'), 'leather': DARKL, 'cloth': st.cloth('4a2420', '180a09')}, near=(1.10, 1.80), far=(-.64, -.20))
def glaive(w):
    """A long single-edged cleaver on a pole: swelling belly, clipped point and a small parrying horn on the back, seated in a crescent guard."""
    y = rows(1.235, 1.780, 150, tip=.26); u = (y - 1.235) / .545; back = pw(u, (0, -.0170), (.2, -.0225), (.45, -.0245), (.62, -.0200), (.80, -.0205), (1, -.0370)); edge = pw(u, (0, .0190), (.14, .0290), (.42, .0370), (.62, .0480), (.74, .0440), (.88, .0140), (.965, -.0200), (1, -.0370)); k = ease(y, 1.56, 1.50); w.add(blade(y, back, edge, pw(y, (1.235, .0110), (1.45, .0082), (1.7, .0050), (1.78, .001)), 'steel', bevel=.0095, single=True, fullers=[(.24, .0058 * k ** .6, .0022 * k)], dull=ease(y, 1.29, 1.255), seed=44))
    w.add(axe([(-.018, 1.470), (-.019, 1.500), (-.018, 1.535)], [(-.0500, 1.548), (-.0545, 1.556), (-.0560, 1.566)], [(-.018, 1.470), (-.028, 1.497), (-.040, 1.526), (-.0500, 1.548)], [(-.018, 1.535), (-.030, 1.538), (-.044, 1.550), (-.0560, 1.566)], (.0040, .0026), 'steel', bevel=.004, soft=.003, name='horn', m=26, k=14))
    for s in (1, -1): w.add(tube(spline([(0, 1.205, 0), (s * .035, 1.206, 0), (s * .072, 1.216, 0), (s * .102, 1.238, 0), (s * .1215, 1.272, 0)], 44), np.linspace(.0105, .0012, 44), 'iron', n=14, p=2.6, flat=.9, name='crescent'))
    w.add(eye(1.188, 1.226, (.0245, .0250), (.0215, .0200), 'iron', soft=.004), eye(1.222, 1.246, (.0235, .0260), (.0180, .0105), 'iron', soft=.003)); w.add(socket(1.060, 1.200, .0232, .0212, 'iron', facets=6, n=48)); w.add(*langets(.760, 1.075, .0212, .0085, 'iron', rivets=(.785, .870, .960, 1.040), r=.022, th=.0017))
    r = by((-.61, .0205), (-.40, .0215), (0, .0200), (.40, .0208), (.75, .0212), (1.08, .0205)); w.add(haft(-.600, 1.080, r, 'wood', sz=.98, seed=47, knots=3, m=150, under=[(-.060, .080), (-.330, -.250)])); w.add(strap_wrap(-.055, .075, lambda v: r(v) + .0004, 'leather', pitch=.0200, lift=.0011, n=36), strap_wrap(-.328, -.252, lambda v: r(v) + .0004, 'leather', pitch=.0200, lift=.0011, n=36)); [w.add(eye(a - .006, a + .006, .0222, .0222, 'iron', p=2., soft=.0018, name='band')) for a in (-.060, .080, -.334, -.246, .755)]
    # a strip of cloth knotted below the socket
    w.add(strap_wrap(1.012, 1.050, lambda v: .0212 + .0012, 'cloth', pitch=.0120, lift=.0022, n=36)); a = np.linspace(0, 1, 26)
    for s, l in ((1, .13), (-1, .095)): c = np.c_[s * (.0215 + .010 * np.sin(a * 2.6)), 1.028 - l * a, .010 * s + .010 * a + .004 * np.sin(a * 9)]; hw = .0085 + .0035 * a; w.add(slab(np.c_[c[:, 0], c[:, 1], c[:, 2] - hw], np.c_[c[:, 0], c[:, 1], c[:, 2] + hw], lambda p, q: .0006 + 0 * p, 'cloth', ncol=9, flat=((0, 0, 1), (0, 1, 0)), name='tail', crease=60))
    w.add(eye(-.612, -.560, (.0230, .0225), (.0230, .0225), 'iron', p=2.1, soft=.003), pyramid((0, -.609, 0), (0, -1, 0), .0165, .024, 'iron', up=(1, 0, 0), flat=.08))


@arm('IronHalberd', {'steel': st.steel(tone=.66, rough=.35, scale=.68, hammer=8e-5, rust=.12, pits=.4, edge=.010, grind=(800, 200, 800), art=cut(Mark(guild, (-.262, 1.395), .0150))), 'iron': IRON, 'wood': ASH, 'leather': BROWN}, near=(1.12, 1.71), far=(-.66, -.25))
def halberd(w):
    """The gate guard's weapon, three tools in one: a slanted axe blade pierced with a cross, a hooked beak to drag riders down, and a long stiff spike."""
    w.add(axe([(-.016, 1.330), (-.016, 1.400), (-.016, 1.470)], [(-.290, 1.225), (-.352, 1.315), (-.388, 1.415), (-.400, 1.515)], [(-.016, 1.330), (-.090, 1.330), (-.200, 1.290), (-.290, 1.225)], [(-.016, 1.470), (-.095, 1.452), (-.200, 1.450), (-.310, 1.477), (-.400, 1.515)], (.0145, .0034), 'steel', bevel=.0130, soft=.004, m=54, k=30, cheek=2.2))
    w.add(axe([(.016, 1.345), (.016, 1.400), (.016, 1.455)], [(.318, 1.262), (.3205, 1.265), (.3230, 1.270)], [(.016, 1.345), (.090, 1.352), (.180, 1.345), (.258, 1.312), (.318, 1.262)], [(.016, 1.455), (.090, 1.442), (.180, 1.415), (.262, 1.350), (.3230, 1.270)], (.0145, .0026), 'steel', bevel=.004, soft=.0065, m=40, k=34, cheek=1.0, name='beak'))
    y = rows(1.480, 1.701, 90, tip=.2); hw = pw(y, (1.480, .0165), (1.500, .0140), (1.525, .0165), (1.62, .0112), (1.685, .0034), (1.701, 0)); w.add(blade(y, -hw, hw, pw(y, (1.48, .0240), (1.53, .0220), (1.65, .0120), (1.701, .001)), 'steel', body='diamond', bevel=.0035, name='spike', seed=9))
    w.add(eye(1.322, 1.482, .0245, .0205, 'iron', soft=.004, bulge=.0008), eye(1.300, 1.326, .0255, .0232, 'iron', soft=.003), eye(1.476, 1.494, .0225, .0190, 'iron', soft=.003)); [w.add(rivet((x, yy, f * .0215), (0, 0, f), .0058, .0034, 'iron', n=14)) for f in (1, -1) for x, yy in ((0, 1.350), (0, 1.452))]
    for f in (1, -1): w.add(place(lathe(round_corners([(.0050, -.0012), (.0072, .0008), (.0112, .0010), (.0125, -.0008)], [0, .001, .001, 0], 3), 'iron', n=24, name='ring'), rot((1, 0, 0), 90 * f), (-.130, 1.392, f * .0060)))
    r = by((-.63, .0245), (-.40, .0255), (0, .0246), (.5, .0246), (1.0, .0240), (1.31, .0215)); w.add(haft(-.620, 1.310, r, 'wood', sz=.94, seed=53, knots=5, m=160, facets=8, n=48, under=[(-.080, .090), (-.420, -.300)])); w.add(*langets(.880, 1.312, .0232, .0110, 'iron', rivets=(.910, 1.000, 1.100, 1.200, 1.275), r=.030, th=.0019)); w.add(strap_wrap(-.075, .085, lambda v: r(v) + .0006, 'leather', pitch=.0230, lift=.0013, sz=.94, n=40), strap_wrap(-.415, -.305, lambda v: r(v) + .0006, 'leather', pitch=.0230, lift=.0013, sz=.94, n=40)); [w.add(eye(a - .007, a + .007, .0268, .0254, 'iron', p=2.1, soft=.002, name='band')) for a in (-.082, .092, -.422, -.298, .872)]
    w.add(eye(-.636, -.560, (.0262, .0268), (.0250, .0256), 'iron', p=2.2, soft=.004), pyramid((0, -.632, 0), (0, -1, 0), .0185, .018, 'iron', up=(1, 0, 0), flat=.15))


@arm('Spear', {'steel': blade_steel(cut(Mark(lambda l: [l([(0, -1), (0, .9)], .06)] + [l([(0, -.8 + .3 * k), (s * .6, -.62 + .3 * k)], .06) for k in range(5) for s in (1, -1)], (0, 1.420), .0100, 0, 5.), deep=1.6e-4), rough=.28, rust=.04), 'iron': st.steel(tone=.40, hue='aeb0ac', dark='181917', rough=.38, scale=.65, rust=.06, pits=.2, edge=0), 'wood': ASH, 'brass': BRASS, 'leather': GREEN, 'cloth': st.cloth('2f3f33', '0d130f')}, near=(1.14, 1.64), far=(-.83, -.40))
def warden_spear(w):
    """Warden's Spear: a long hollow-ground sword-like head with shoulders swept back into barbs, brass-shod, green leather hand zones and a warden's pennon cord."""
    y = rows(1.265, 1.620, 150, tip=.28); hw = pw(y, (1.265, .0115), (1.285, .0125), (1.300, .0180), (1.318, .0340), (1.340, .0385), (1.40, .0320), (1.50, .0240), (1.575, .0125), (1.608, .0036), (1.620, 0)); w.add(blade(y, -hw, hw, pw(y, (1.265, .0170), (1.33, .0130), (1.5, .0084), (1.62, .001)), 'steel', body='hollow', bevel=.0058, seed=61))
    for s in (1, -1): w.add(axe([(s * .024, 1.306), (s * .028, 1.316), (s * .033, 1.330)], [(s * .0500, 1.2720), (s * .0520, 1.2740), (s * .0530, 1.2770)], [(s * .024, 1.306), (s * .034, 1.297), (s * .043, 1.284), (s * .0500, 1.2720)], [(s * .033, 1.330), (s * .042, 1.318), (s * .049, 1.300), (s * .0530, 1.2770)], (.0046, .0022), 'steel', bevel=.003, soft=.0032, m=24, k=16, name='barb'))
    w.add(socket(1.120, 1.272, .0262, .0140, 'iron', facets=6, n=48)); w.add(lathe(round_corners([(.0125, 1.262), (.0180, 1.265), (.0200, 1.272), (.0180, 1.279), (.0125, 1.282)], [0, .002, .002, .002, 0], 4), 'brass', n=36, name='knop', sz=.95), collar(1.106, 1.122, .0285, .0285, 'brass', lip=.0018))
    for f in (1, -1): w.add(rivet((0, 1.150, f * .0240), (0, 0, f), .0050, .0030, 'brass', n=14))
    r = by((-.79, .0235), (-.5, .0248), (0, .0252), (.5, .0246), (1.13, .0238)); w.add(haft(-.725, 1.140, r, 'wood', sz=.98, seed=57, knots=2, m=150, wander=.0009, under=[(-.115, .125), (-.560, -.400)])); [w.add(strap_wrap(a, b, ribs(lambda v: r(v) + .0004, c, .0012, .005), 'leather', pitch=.0190, lift=.0012, sz=.98, n=40)) for a, b, c in ((-.110, .120, (-.05, .05)), (-.555, -.405, (-.48,)))]; [w.add(collar(a - .007, a + .007, .0268, .0262, 'brass')) for a in (-.115, .125, -.560, -.400)]
    # cord bound under the head, with two tassels
    w.add(cord_wrap(1.060, 1.100, lambda v: r(v) + .0006, 'cloth', d=.0040, n=36)); a = np.linspace(0, 1, 30)
    for s, l in ((1, .115), (-1, .150)): c = np.c_[.0265 * s + s * .014 * np.sin(a * 2.4), 1.070 - l * a, .012 * a * s + .006 * np.sin(a * 6)]; w.add(tube(c, .0020, 'cloth', n=7, name='cord')); e = c[-1]; w.add(lathe(round_corners([(0, .004), (.0042, .002), (.0040, -.003), (.0052, -.010), (.0066, -.036), (0, -.037)], [0, .001, .001, .002, .001, 0], 3), 'cloth', n=22, at=e, name='tassel', lobes=lambda t, y, q: q * (1 + .10 * np.cos(8 * t) * (y < e[1] - .006))))
    w.add(place(socket(0, .075, .0264, .0170, 'iron', facets=6, n=48), rot((1, 0, 0), 180), (0, -.705, 0)), lathe(round_corners([(0, -.8190), (.0060, -.8160), (.0150, -.8020), (.0170, -.7900), (.0165, -.7780), (0, -.7770)], [0, .002, .003, .003, .001, 0], 4), 'brass', n=30, name='ferrule'))


def storm(d):
    """Stormglass: slate-blue, clouded, with lightning frozen in it."""
    o = st.gem('2f5880', '060e1a', light='7fc4ff', power=.045)(d); P, sd = d['P'], d['seed']; s = np.abs(fbm(P * st.S(1.4, .55, 1) + sd, 34, 4, .55)); b = np.abs(fbm(P * st.S(1.2, .8, 1) - 3 * sd, 80, 3, .55)); k = np.clip(step(s, .045, .004) + .6 * step(b, .035, .003) * step(s, .20, .05), 0, 1); o['glow'] = o['glow'] + lin('a8dcff')[None] * (k * (.6 + .6 * fbm(P, 30, 2, .5)))[:, None] * 1.3; o['col'] = mix(o['col'], lin('dff0ff'), k * .6); return o


@arm('StormSpear', {'glass': storm, 'steel': blade_steel(None, tone=.72, rough=.25, hue='c0cad4', rust=0, scale=.4), 'iron': st.steel(tone=.34, hue='a4aebc', dark='12151a', rough=.32, scale=.55, grind=(500, 150, 500), rust=0, pits=.15, edge=0, blue=.25), 'silver': st.gilt('silver', tarnish=.6), 'wood': st.wood('ebony'), 'leather': st.leather('2a3340', '0a0d12', '5c6c80')}, near=(1.06, 1.64), far=(-.83, -.45))
def stormspear(w):
    """Stormglass Spear: a splinter of storm-struck glass held in a forked steel head like a caught lightning bolt, with bands of the same glass let into the socket."""
    y = rows(1.300, 1.620, 120, tip=.25); u = (y - 1.3) / .32; zig = .0055 * np.interp(u, [0, .22, .24, .46, .48, .70, .72, 1], [0, 1, -1, .8, -.8, .5, -.4, 0]); zig = np.convolve(np.pad(zig, 3, 'edge'), np.ones(7) / 7, 'valid'); hw = pw(y, (1.300, .0130), (1.350, .0255), (1.40, .0265), (1.50, .0185), (1.585, .0075), (1.612, .0020), (1.620, 0)); w.add(blade(y, zig - hw, zig + hw, pw(y, (1.300, .0230), (1.38, .0240), (1.5, .0160), (1.60, .0060), (1.62, .001)), 'glass', body='diamond', bevel=.004, wob=.0006, seed=66, name='shard'))
    # the fork: two blades of steel that clasp it, edges out
    for s in (1, -1): w.add(axe([(s * .0110, 1.262), (s * .0230, 1.330), (s * .0262, 1.400), (s * .0200, 1.476)], [(s * .0290, 1.262), (s * .0560, 1.310), (s * .0510, 1.380), (s * .0205, 1.480)], [(s * .0110, 1.262), (s * .0290, 1.262)], [(s * .0200, 1.476), (s * .0205, 1.480)], (.0068, .0040), 'steel', bevel=.0070, soft=.004, m=60, k=16, cheek=1.2, name='fork')); w.add(tube(spline([(s * .0270, 1.292, 0), (s * .0470, 1.270, 0), (s * .0610, 1.256, 0), (s * .0665, 1.236, 0)], 26), np.linspace(.0058, .0008, 26), 'steel', n=10, p=2.4, name='spur'))
    for f in (1, -1):
        for x in (-.0095, .0095): w.add(tube(spline([(x * .8, 1.262, f * .0140), (x, 1.300, f * .0150), (x * 1.2, 1.335, f * .0142), (x * .5, 1.372, f * .0125)], 26), np.linspace(.0040, .0008, 26), 'steel', n=8, name='claw'))
    w.add(eye(1.236, 1.276, (.0205, .0225), (.0190, .0178), 'iron', soft=.004, p=2.6)); w.add(socket(1.040, 1.240, .0215, .0185, 'iron', facets=6, n=48)); [w.add(lathe(round_corners([(.0170, a - .010), (.0225, a - .009), (.0232, a), (.0225, a + .009), (.0170, a + .010)], [0, .0015, .003, .0015, 0], 4), 'glass', n=36, name='band'), collar(a - .0145, a - .0085, .0222, .0222, 'silver', lip=.0010), collar(a + .0085, a + .0145, .0222, .0222, 'silver', lip=.0010)) for a in (1.085, 1.140, 1.195)]
    r = by((-.79, .0190), (-.5, .0200), (0, .0200), (.6, .0200), (1.06, .0198)); w.add(haft(-.752, 1.060, r, 'wood', sz=1., seed=63, knots=0, m=130, wander=.0005, facets=6, n=48, under=[(-.100, .115), (-.470, -.330)])); [w.add(strap_wrap(a, b, lambda v: r(v) + .0004, 'leather', pitch=.0170, lift=.0011, n=38)) for a, b in ((-.096, .111), (-.466, -.334))]; [w.add(collar(a - .006, a + .006, .0214, .0214, 'silver')) for a in (-.100, .115, -.470, -.330, .620, .660)]; w.add(tube(spiral(.670, 1.035, 3.2, lambda v: r(v) + .0004, per=40), .0011, 'silver', n=5, name='wire'), tube(spiral(.670, 1.035, 3.2, lambda v: r(v) + .0004, per=40, hand=-1), .0011, 'silver', n=5, name='wire'))
    w.add(place(socket(0, .060, .0222, .0165, 'iron', facets=6, n=48), rot((1, 0, 0), 180), (0, -.735, 0)), facet_pommel([(0, -.8200), (.0040, -.8120), (.0125, -.7980), (.0140, -.7900), (0, -.7880)], 6, 'glass', n=3, crease=10, name='butt'))


def carved(d):
    """Grooves cut along the bone, stained dark with old smoke."""
    P = d['P']; k = step(np.abs(np.sin(d['ea'] * 520 + .35 * fbm(P, 30, 3, .5) * 3)), .16, .03) * step(d['ea'], .055, .040) * step(d['ea'], .004, .010); return k


def scythe_bone(d):
    o = st.bone('d2c4a2', '473520', polish=.5, crack=.8)(d); k = carved(d); e = step(d['eb'], .016, .010); o['col'] = mix(o['col'], lin('1c120a'), k * .85); o['H'] = o['H'] - 3e-4 * k; o['col'] = mix(o['col'], lin('e6ddc8'), e * .75); o['rough'] = o['rough'] * (1 - e) + .30 * e; return o


@arm('BoneScythe', {'bone': scythe_bone, 'knuckle': st.bone('b9a883', '3c2b18', polish=.4, crack=.7), 'iron': BLACK, 'wood': st.wood('ebony', worn=.5, char=.25), 'sinew': st.cord('9a8258', '2e2010', twist=1100), 'cloth': st.cloth('1c1a1d', '070607', stain=.5)}, near=(1.05, 1.62), far=(-.16, .30))
def scythe(w):
    """An exotic reaper: one great rib ground to an edge, bound with sinew into a jaw of black iron, on a crooked charred pole hung with rags and knucklebones."""
    # the blade: spine (root side a) and edge, sweeping out along +X and hooking down
    t = np.linspace(0, 1, 90); sp = spline([(-.060, 1.500), (.020, 1.560), (.150, 1.590), (.300, 1.572), (.440, 1.505), (.545, 1.405), (.602, 1.290)], 90); ed = spline([(-.045, 1.430), (.030, 1.452), (.150, 1.476), (.290, 1.468), (.415, 1.420), (.525, 1.345), (.604, 1.286)], 90)
    n = 26; u = 1 - (1 - np.linspace(0, 1, n)) ** 1.15; C = sp[:, None] + (ed - sp)[:, None] * u[None, :, None]; wd = np.linalg.norm(ed - sp, axis=1); s_ = (1 - u)[None] * wd[:, None]; th = pw(t, (0, .0145), (.15, .0125), (.6, .0075), (.92, .0034), (1, .0004)); bev = np.minimum(.030, wd * .45)[:, None]; hb = th[:, None] * (.62 + .38 * np.sqrt(np.clip(1 - (2 * np.clip(u[None] * 1.6, 0, 1) - 1) ** 2, 0, 1))) ; h = np.where(s_ < bev, .0002 + (hb - .0002) * (s_ / np.maximum(bev, 1e-6)) ** 1.15, hb); h[:, 0] *= .55; h[:, 1] *= .85; nick = np.zeros(90)
    for c, d_ in ((.33, .006), (.52, .009), (.71, .005)): nick += d_ * np.exp(-np.abs((t - c) / .012) ** 1.5)
    C = C + ((sp - ed) / np.maximum(wd, 1e-6)[:, None])[:, None] * (nick[:, None] * u[None] ** 3)[..., None]; C = np.concatenate([C, np.zeros((90, n, 1))], 2); C[..., 2] += -.030 * smooth(np.clip((C[..., 0] - .1) / .5, 0, 1)) - .012; q = slab(C[:, 0], C[:, -1], lambda a, b: h, 'bone', us=np.tile(u, (90, 1)), C=C, crease=24, name='rib', tol=1.4); e = np.concatenate([s_, s_[:, ::-1]], 1); q.attr['eb'] = e if np.allclose(q.P[45, 0], C[45, 0] + (0, 0, h[45, 0]), atol=1e-6) or np.allclose(q.P[45, 0], C[45, 0] - (0, 0, h[45, 0]), atol=1e-6) else e[:, ::-1]; q.attr['ea'] = np.maximum(np.tile(wd[:, None], (1, 2 * n)) - q.attr['eb'], 0); w.add(q)
    # jaw that holds it, and the binding
    w.add(eye(1.395, 1.560, (.0360, .0330), (.0320, .0290), 'iron', soft=.005, bulge=.002, p=2.6)); w.add(block([(-.030, 1.482, -.012), (.010, 1.497, -.012), (.060, 1.519, -.013), (.105, 1.533, -.014)], [(.052, .0240), (.054, .0250), (.050, .0205), (.040, .0170)], 'iron', p=4, soft=.004, name='jaw'))
    for x, a in ((.070, 12), (.092, 9)): g = np.linspace(0, TAU, 44, False); r2 = ring(44, .0580 - (x - .07) * .15, .0232, 3.0); c = np.c_[x + r2[:, 0] * -sin(radians(a)), 1.520 + (x - .07) * .3 + r2[:, 0] * cos(radians(a)), -.013 + r2[:, 1]]; [w.add(loop(c + (.0052 * k, .001 * k, 0), .0030, 'sinew', n=7, up=(1, 0, 0), name='lash')) for k in range(-1, 2)]
    for f in (1, -1): w.add(rivet((.028, 1.500, -.012 + f * .0245), (0, 0, f), .0078, .0050, 'iron', n=14), rivet((-.030, 1.482, -.012 + f * .0235), (0, 0, f), .0066, .0044, 'iron', n=14))
    for a, ln_, x in ((25, .060, -.030), (-5, .048, -.034), (-38, .040, -.030)): d_ = np.array((-cos(radians(a)), sin(radians(a)), 0)); p0 = np.array((x, 1.478 + a * .0010, 0)); w.add(tube(spline([p0, p0 + d_ * ln_ * .5 + (0, .004, 0), p0 + d_ * ln_ + (0, .016, 0)], 20), np.linspace(.0095, .0010, 20), 'knuckle', n=12, name='tine'))
    r = by((-.15, .0275), (-.10, .0265), (0, .0198), (.10, .0205), (.50, .0225), (1.0, .0240), (1.45, .0270)); bend = lambda q: q.moved(lambda p: p + np.c_[-.030 * smooth((p[:, 1] - .20) / .5) * smooth((1.40 - p[:, 1]) / .5), 0 * p[:, 1], .010 * np.sin(np.clip((p[:, 1] - .2) / 1.1, 0, 1) * TAU)]); w.add(bend(haft(-.118, 1.420, r, 'wood', sz=1., seed=71, knots=7, m=170, wander=.0022, n=34, under=[(-.075, .095)])).outward())
    w.add(strap_wrap(-.072, .092, lambda v: r(v) + .0008, 'cloth', pitch=.0150, lift=.0016, n=36)); [w.add(cord_wrap(a, b, lambda v: r(v) + .0010, 'sinew', d=.0034, n=36)) for a, b in ((-.092, -.070), (.090, .112))]; w.add(bend(strap_wrap(1.180, 1.330, lambda v: r(v) + .0012, 'cloth', pitch=.0230, lift=.0024, n=36))); w.add(bend(cord_wrap(1.170, 1.186, lambda v: r(v) + .0024, 'sinew', d=.0040, n=36)))
    a = np.linspace(0, 1, 30)
    for s, l, z in ((1, .20, .012), (-1, .16, -.014), (.4, .24, .022)): c = np.c_[-.012 + s * (.026 + .012 * np.sin(a * 3)), 1.200 - l * a, z + .010 * np.sin(a * 5 + s)]; hw = .0100 + .006 * a - .010 * a ** 6; w.add(slab(np.c_[c[:, 0], c[:, 1], c[:, 2] - hw], np.c_[c[:, 0], c[:, 1] - .012 * a, c[:, 2] + hw], lambda p, q: .0007 + 0 * p, 'cloth', ncol=9, flat=((0, 0, 1), (0, 1, 0)), name='rag', crease=60))
    c = np.c_[-.045 - .004 * np.sin(a * 3), 1.170 - .115 * a, .004 * a]; w.add(tube(c, .0014, 'sinew', n=6, name='thong')); [w.add(place(lathe(round_corners([(0, .0085), (.0066, .0072), (.0052, 0), (.0066, -.0072), (0, -.0085)], [0, .003, .004, .003, 0], 4), 'knuckle', n=18, sz=.8, name='knuckle'), rot((0, 0, 1), 20 * k - 20), c[i])) for k, i in enumerate((14, 21, 28))]
    w.add(lathe(round_corners([(0, -.1520), (.0100, -.1510), (.0240, -.1430), (.0300, -.1300), (.0290, -.1100), (.0262, -.1040), (0, -.1030)], [0, .003, .005, .005, .002, .001, 0], 4), 'knuckle', n=36, name='foot', lobes=lambda t, y, q: q * (1 + .07 * np.cos(2 * t + .4) * ease(y, -.12, -.14))))


def sea_iron(d):
    o = st.gilt('bronze', tarnish=1.0, hammer=5e-5)(d); P, sd = d['P'], d['seed']; f = fbm(P + sd, 40, 5, .6); k = step(f + .9 * (1 - d['ao']) - .5 * d['cv'], .10, .55); o['col'] = mix(o['col'], st.ramp(.5 + .6 * fbm(P, 160, 3, .6), (0., '1c3a38'), (.6, '3f6f68'), (1., '7fa89c')), k * .85); o['rough'] = o['rough'] * (1 - k) + .78 * k; o['metal'] = o['metal'] * (1 - .85 * k); o['H'] = o['H'] + k * 6e-5; return o


def horn_steel(d):
    o = st.bone('c9c0ac', '3a3428', polish=.7, crack=.5, mid='8a806a')(d); P = d['P']; g = np.sin(d['a'] * 300 + 2 * fbm(P, 30, 3, .5)); o['H'] = o['H'] + 1.2e-4 * g; o['col'] = o['col'] * (1 - .16 * step(-g, .2, .9))[:, None]; k = step(d['tip'], .72, .97); o['col'] = mix(o['col'], lin('2a2622'), k * .8); o['rough'] = o['rough'] - .15 * k; return o


@arm('ShepherdsTrident', {'horn': horn_steel, 'bronze': sea_iron, 'gold': st.gilt('gold', tarnish=.8), 'wood': st.wood('bog', worn=.7), 'pearl': st.gem('bfe6dc', '1c4a48', light='7fe0d0', power=.9), 'cord': st.cord('6a5a48', '1f170f'), 'barn': st.stone('a8a294', '4a4438', size=3.)}, near=(1.02, 1.72), far=(-.65, -.20))
def trident(w):
    """Legendary. The three horns of the Walking Chapel, still growing: ridged horn tines barbed like hooks, rooted in a drowned bronze shrine that holds a single sea-lit pearl; barnacles climb the pole."""
    def tine(path, r0, name, flat=.82):
        q = spline([(*p, 0) for p in path], 90); t = np.linspace(0, 1, 90); r = r0 * pw(t, (0, 1.), (.25, .92), (.6, .66), (.88, .34), (1, .02)) * (1 + .045 * np.sin(t * 62) * (t < .8)); p = tube(q, r, 'horn', n=22, flat=flat, cap=(0, .0005), name=name); s = np.clip(np.concatenate([np.zeros(4), t, np.ones(4)])[:len(p.P)], 0, 1); p.attr['tip'] = np.repeat(s[:, None], p.P.shape[1], 1); return p
    w.add(tine([(0, 1.240), (.002, 1.34), (-.003, 1.45), (.002, 1.58), (0, 1.700)], .0185, 'middle'))
    for s in (1, -1):
        w.add(tine([(s * .012, 1.232), (s * .075, 1.222), (s * .150, 1.262), (s * .182, 1.345), (s * .165, 1.440), (s * .150, 1.530), (s * .170, 1.638)], .0205, 'outer'))
        w.add(tine([(s * .165, 1.440 - .025), (s * .200, 1.402), (s * .232, 1.390), (s * .250, 1.402)], .0092, 'barb'), tine([(s * .158, 1.590), (s * .138, 1.566), (s * .118, 1.546), (s * .112, 1.520)], .0078, 'hook'))
        w.add(tine([(s * .004, 1.555), (s * .024, 1.530), (s * .040, 1.512), (s * .044, 1.488)], .0074, 'hook'))
        # bronze shoes where the horns are rooted
        w.add(tube(spline([(s * .004, 1.232, 0), (s * .060, 1.218, 0), (s * .105, 1.226, 0)], 30), pw(np.linspace(0, 1, 30), (0, .0275), (.7, .0245), (.86, .0238), (.92, .0268), (1, .0262)), 'bronze', n=28, flat=.86, name='shoe')); w.add(tube(spline([(s * .020, 1.205, 0), (s * .055, 1.176, 0), (s * .060, 1.140, 0), (s * .036, 1.118, 0), (s * .022, 1.132, 0)], 34), np.linspace(.0082, .0030, 34), 'bronze', n=10, p=2.4, name='scroll'))
    w.add(lathe(round_corners([(.0185, 1.290), (.0225, 1.292), (.0240, 1.300), (.0225, 1.308), (.0185, 1.310)], [0, .002, .002, .002, 0], 3), 'gold', n=32, name='ring'), socket(1.232, 1.296, .0245, .0212, 'bronze'))
    # the shrine: a little arched niche on each face with a pearl in it
    w.add(eye(1.150, 1.250, (.0300, .0340), (.0275, .0290), 'bronze', soft=.006, p=2.8, bulge=.003)); [w.add(tube(spline([(-.0150, 1.168, f * .0292), (-.0165, 1.200, f * .0312), (-.0085, 1.226, f * .0318), (0, 1.236, f * .0318), (.0085, 1.226, f * .0318), (.0165, 1.200, f * .0312), (.0150, 1.168, f * .0292)], 44), .0030, 'gold', n=8, name='arch'), place(lathe(round_corners([(0, .0138), (.0098, .0098), (.0138, 0), (.0098, -.0098), (0, -.0138)], [0, .004, .006, .004, 0], 5), 'pearl', n=24, name='pearl'), None, (0, 1.196, f * .0285)), quillons((0, 1.166, f * .0290), [(0, 0, 0, .0034, .0055), (.0190, 0, 0, .0032, .0048)], 'gold', n=20, name='sill')) for f in (1, -1)]
    w.add(socket(1.020, 1.156, .0225, .0245, 'bronze', facets=8, n=48)); [w.add(rings(a, .0246, .0026, 'gold', n=44, m=7)) for a in (1.045, 1.148)]
    r = by((-.60, .0205), (-.3, .0190), (0, .0178), (.4, .0182), (1.04, .0200)); w.add(haft(-.578, 1.035, r, 'wood', sz=1., seed=77, knots=6, m=170, wander=.0022, n=32, under=[(-.090, .100), (-.340, -.200)])); [w.add(cord_wrap(a, b, lambda v: r(v) + .0004, 'cord', d=.0040, n=34)) for a, b in ((-.086, .096), (-.336, -.204))]; [w.add(collar(a - .006, a + .006, .0206, .0206, 'bronze')) for a in (-.092, .102, -.342, -.198)]
    w.add(eye(.560, .590, .0212, .0212, 'bronze', p=2., soft=.003), eye(.800, .830, .0220, .0220, 'bronze', p=2., soft=.003)); rs = np.random.default_rng(3)
    for k in range(16):      # barnacles
        yy, a = rs.uniform(.62, 1.01) if k < 11 else rs.uniform(-.56, -.42), rs.uniform(0, TAU); z = rs.uniform(.0045, .0085); R0 = float(r(yy)); d_ = np.array((cos(a), .15, sin(a))); d_ /= np.linalg.norm(d_); prof = [(z * 1.15, -.003), (z * .95, z * .35), (z * .55, z * 1.0), (z * .42, z * 1.02), (z * .30, z * .55), (0, z * .5)]; q = lathe(prof, 'barn', n=16, crease=50, lobes=lambda t, y, q: q * (1 + .10 * np.cos(6 * t)), name='barnacle'); A = np.cross(d_, (0, 1, 0)); A /= np.linalg.norm(A); w.add(place(q, np.stack([A, d_, np.cross(A, d_)], 1), np.array((R0 * cos(a), yy, R0 * sin(a))) * (1, 1, 1)))
    w.add(place(socket(0, .055, .0232, .0145, 'bronze', facets=8, n=48), rot((1, 0, 0), 180), (0, -.560, 0)), tube(np.array([(0, -.610, 0), (0, -.620, 0), (0, -.635, 0)]), np.array([.0125, .0085, .0010]), 'horn', n=16, name='spur')); w.parts[-1].attr['tip'] = np.ones(w.parts[-1].P.shape[:2]) * .9
