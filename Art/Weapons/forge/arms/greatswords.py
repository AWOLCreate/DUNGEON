"""Two-handed swords."""
from arms.kit import *


@arm('IronGreatsword', {'steel': blade_steel(stamp(0, .292, .0072)), 'iron': IRON, 'leather': BROWN, 'dark': DARKL})
def greatsword(w):
    """The guild's two-hander: broad hexagonal blade with a long root fuller, angled cross ending in pierced four-lobed rings, a waisted grip for two spread hands and a wheel pommel."""
    y = rows(.206, 1.390, 190, tip=.30); half = pw(y, (.206, .0320), (.50, .0305), (.95, .0270), (1.22, .0220), (1.32, .0140), (1.37, .0055), (1.385, .0016), (1.390, 0)); k = ease(y, .72, .60); w.add(blade(y, -half, half, pw(y, (.206, .0100), (.7, .0078), (1.2, .0052), (1.39, .001)), 'steel', bevel=.0062, body='flat', fullers=[(.5, .0084 * k ** .6, .0026 * k)], dull=ease(y, .285, .235), seed=101))
    w.add(quillons((0, .1980, 0), [(0, 0, 0, .0140, .0170), (.020, .0010, 0, .0126, .0150), (.034, .0036, 0, .0084, .0112), (.090, .0230, 0, .0070, .0088), (.140, .0420, 0, .0066, .0078), (.1520, .0465, 0, .0074, .0076)], 'iron', n=90, p=3.4))
    for s in (1, -1):
        for a in range(4): t = np.linspace(0, TAU, 26, False); c = np.array((s * .1665, .0520 + .198, 0)) + .0092 * np.array((cos(a * pi / 2 + .35), sin(a * pi / 2 + .35), 0)); w.add(loop(np.c_[c[0] + .0066 * np.cos(t), c[1] + .0066 * np.sin(t), 0 * t], .0029, 'iron', n=8, flat=1.2, name='lobe'))
        w.add(place(lathe(round_corners([(0, .0044), (.0034, .0036), (.0046, 0), (.0034, -.0036), (0, -.0044)], [0, .001, .001, .001, 0]), 'iron', n=14, name='boss'), rot((1, 0, 0), 90), (s * .1665, .250, 0)))
    for f in (1, -1):
        yl = np.linspace(.196, .285, 26); hw = pw(yl, (.196, .0170), (.215, .0140), (.245, .0080), (.270, .0045), (.285, 0)); z = f * (.0052 + .0062 * ease(yl, .222, .203)); w.add(slab(np.stack([-hw, yl, z], 1), np.stack([hw, yl, z], 1), lambda a, b: .0012 + .0016 * (1 - abs(2 * a - 1)), 'iron', ncol=11, name='langet'))
    r = by((-.176, .0195), (-.150, .0215), (-.10, .0240), (-.045, .0232), (-.02, .0250), (0, .0260), (.03, .0250), (.10, .0225), (.180, .0205)); w.add(strap_wrap(-.176, -.046, ribs(r, (-.112,), .0014, .003), 'dark', pitch=.0170, sz=.86, n=42), strap_wrap(-.036, .182, ribs(r, (.060, .120), .0014, .003), 'leather', pitch=.0170, hand=-1, sz=.86, n=42)); w.add(collar(-.0475, -.0345, .0250, .0218, 'iron'), collar(-.1820, -.1720, .0212, .0184, 'iron'), collar(.1770, .1865, .0222, .0192, 'iron'))
    w.add(pommel_disc(-.2000, .0300, .0180, 'iron', stretch=1.05), lathe(round_corners([(0, -.2340), (.0056, -.2340), (.0074, -.2310), (.0080, -.2265), (0, -.224)], [0, .001, .001, 0, 0]), 'iron', n=8, name='peen'))


# ---- Ashen Greatsword ------------------------------------------------------------------------------------------------------------------
def ashen(d):
    """Steel that has been through a pyre: gray scale over everything, a crazed crust in the groove, bright only where it was ground again."""
    o = st.steel(tone=.62, hue='c2bdb6', dark='2b2826', rough=.46, scale=.85, rust=.03, pits=.5, edge=.0065, grind=(80, 700, 80))(d); P, sd = d['P'], d['seed']; e = np.minimum(d['ea'], d['eb']); a, b, u = cells(P * st.S(1, .16, 1) + .0016 * fbm(P, 90, 3, .5)[:, None], 210, 1.); f = fbm(P + sd, 22, 5, .58); crust = step(e, .010, .017) * step(f + .9 * step(P[:, 1], .80, .22), .15, .65); crack = step((b - a) * 210, .040, .008) * crust * step(f + 1.1 * step(P[:, 1], .62, .24), .35, .9); o['col'] = mix(o['col'], st.ramp(.5 + .5 * f + .25 * (u - .5), (0., '35312e'), (.6, '5a5550'), (1., '7b756d')), crust * .8); o['col'] = mix(o['col'], lin('0f0b09'), crack); o['metal'] = o['metal'] * (1 - .8 * crust); o['rough'] = o['rough'] * (1 - crust) + .82 * crust; o['H'] = o['H'] + crust * 1.0e-4 * (1 + .4 * f) - crack * 4e-4
    o['glow'] = lin('ff6a20')[None] * (crack ** 2 * step(fbm(P - 3 * sd, 16, 4, .55), .10, .50) * step(P[:, 1], .80, .30))[:, None] * .22; return o


@arm('Greatsword', {'blade': ashen, 'iron': st.steel(tone=.26, hue='b4ada6', dark='151210', rough=.55, scale=.9, hammer=1.1e-4, rust=.10, pits=.7, edge=0), 'leather': st.leather('2a2421', '0b0908', '5d544c'), 'char': st.wood('bog', char=.5), 'ash': st.cloth('5a5550', '1c1917', stain=.6)})
def ashen_greatsword(w):
    """Flame-bladed: the edges ripple like the fire it was pulled from, thickest at the root and dying to a plain point. Gray crust still clings, with a few live cracks near the hilt."""
    y = rows(.216, 1.450, 230, tip=.22); base = pw(y, (.216, .0370), (.40, .0385), (.80, .0350), (1.15, .0290), (1.34, .0190), (1.41, .0085), (1.44, .0022), (1.450, 0)); amp = .0062 * ease(y, .33, .45) * ease(y, 1.36, 1.12); ph = (y - .33) / .118 * TAU * (1 + .12 * (y - .33)); L, R = -base + amp * np.sin(ph), base + amp * np.sin(ph); k = ease(y, 1.02, .80); w.add(blade(y, L, R, pw(y, (.216, .0112), (.7, .0088), (1.2, .0058), (1.45, .001)), 'blade', bevel=.0068, body='lens', fullers=[(.5, .0090 * k ** .6, .0026 * k)], dull=ease(y, .325, .29), seed=111, wob=.0003))
    # ricasso spurs
    for s in (1, -1): w.add(slab(np.array([(s * .034, .286, 0), (s * .034, .292, 0), (s * .034, .300, 0), (s * .034, .310, 0), (s * .034, .318, 0)]) * 1., spline([(s * .0365, .286, 0), (s * .050, .296, 0), (s * .0610, .3120, 0), (s * .0480, .3150, 0), (s * .0370, .3180, 0)], 5), lambda a, b: .0046 * (1 - .75 * a), 'blade', ncol=9, name='spur'))
    arm_ = [(0, 0, 0, .0160, .0200), (.024, -.0006, 0, .0140, .0172), (.042, -.0020, 0, .0098, .0120), (.090, -.0030, 0, .0092, .0104), (.130, .0050, 0, .0096, .0100), (.158, .0230, 0, .0080, .0084), (.1780, .0480, 0, .0050, .0054), (.1840, .0700, 0, .0016, .0018)]; w.add(quillons((0, .2060, 0), arm_, 'iron', n=110, p=2.7))
    for s in (1, -1): w.add(tube(spline([(s * .092, .203, 0), (s * .104, .190, 0), (s * .121, .184, 0), (s * .134, .188, 0)], 20), np.linspace(.0072, .0010, 20), 'iron', n=10, name='thorn'))
    for f in (1, -1):
        yl = np.linspace(.203, .300, 26); hw = pw(yl, (.203, .0200), (.225, .0165), (.255, .0100), (.285, .0030), (.300, 0)); z = f * (.0058 + .0085 * ease(yl, .236, .208)); w.add(slab(np.stack([-hw, yl, z], 1), np.stack([hw, yl, z], 1), lambda a, b: .0014 + .0020 * (1 - abs(2 * a - 1)), 'iron', ncol=11, name='langet'))
    r = by((-.170, .0275), (-.14, .0320), (-.10, .0352), (-.055, .0325), (-.02, .0345), (0, .0360), (.04, .0350), (.11, .0305), (.188, .0265)); rr = ribs(r, (-.125, -.085, .045, .095, .145), .0016, .0034); w.add(strap_wrap(-.170, .188, rr, 'leather', pitch=.0205, lift=.0014, sz=.84, n=44)); w.add(strap_wrap(-.052, -.026, lambda v: rr(v) + .0016, 'ash', pitch=.0088, lift=.0010, sz=.84, n=44, hand=-1), strap_wrap(.128, .160, lambda v: rr(v) + .0014, 'ash', pitch=.0088, lift=.0010, sz=.84, n=44, hand=-1))
    w.add(collar(-.1770, -.1650, .0300, .0256, 'iron'), collar(.1830, .1940, .0290, .0246, 'iron'))
    # pommel: a closed claw round a lump of cinder
    w.add(lathe(round_corners([(0, -.2090), (.0100, -.2070), (.0210, -.1980), (.0225, -.1880), (.0170, -.1780), (0, -.1760)], [0, .004, .005, .005, .002, 0], 4), 'char', n=30, name='cinder', lobes=lambda t, y, q: q * (1 + .07 * np.sin(3 * t + y * 260) + .05 * np.sin(5 * t - y * 410))))
    for k_ in range(4): a = k_ * TAU / 4 + pi / 4; p = spline([(.0230, -.1720), (.0300, -.1840), (.0292, -.1960), (.0200, -.2080), (.0050, -.2150)], 26); w.add(tube(np.c_[p[:, 0] * cos(a), p[:, 1], p[:, 0] * sin(a)], np.linspace(.0072, .0026, 26), 'iron', n=10, p=2.6, name='claw'))


# ---- Colossal Blade ---------------------------------------------------------------------------------------------------------------------------
def slabbed(d):
    o = st.steel(tone=.50, hue='bcb8b2', dark='23211f', rough=.44, scale=.85, hammer=3.2e-4, rust=.20, pits=.75, edge=.0135, grind=(60, 420, 60))(d); P, sd = d['P'], d['seed']; e = np.minimum(d['ea'], d['eb']); lay = np.sin(P[:, 0] * 520 + 2.8 * fbm(P * st.S(1, .35, 1) + sd, 26, 4, .55)); k = step(lay, .55, .95) * step(e, .016, .028); o['col'] = o['col'] * (1 - .20 * k)[:, None]; o['H'] = o['H'] - 6e-5 * k; g = step(np.abs(fbm(P * st.S(.35, 1, 1) + 5 * sd, 14, 3, .5)), .035, .0) * step(fbm(P - sd, 9, 3, .5), 0., .4); o['H'] = o['H'] - 2.6e-4 * g; o['col'] = mix(o['col'], lin('d2cec8'), g * .35); return o


@arm('ColossalBlade', {'blade': slabbed, 'iron': st.steel(tone=.34, hue='b2aca4', dark='191715', rough=.52, scale=.9, hammer=1.6e-4, rust=.22, pits=.6, edge=0), 'leather': st.leather('33241a', '100906', '6a4c34'), 'rope': st.cord('7a6748', '2a1e10', twist=700)})
def colossal(w):
    """Less a sword than a forged wall: a stacked slab with a chisel point and a lifting hole, a riveted mend across an old crack, a bolted beam for a cross and a haft-thick grip roped at both ends."""
    y = rows(.262, 1.885, 210, tip=.10); R = pw(y, (.262, .0700), (.32, .0790), (.60, .0820), (1.30, .0800), (1.62, .0780), (1.72, .0620), (1.82, .0300), (1.870, .0080), (1.885, .0)); L = -pw(y, (.262, .0700), (.32, .0790), (.60, .0820), (1.30, .0800), (1.76, .0770), (1.80, .0700), (1.845, .0420), (1.875, .0140), (1.885, .0)); rs = np.random.default_rng(5)
    def chips(A, sgn, at):
        for c, d_, s_ in at: A = A - sgn * d_ * np.exp(-np.abs((y - c) / s_) ** 1.6)
        return A
    R = chips(R, 1, ((.70, .0050, .009), (1.02, .0085, .013), (1.09, .0035, .006), (1.47, .0060, .010))); L = chips(L, -1, ((.88, .0065, .011), (1.28, .0040, .007), (1.60, .0075, .012))); k = ease(y, 1.50, 1.36) * ease(y, .43, .50); w.add(blade(y, L, R, pw(y, (.262, .0210), (.8, .0185), (1.5, .0145), (1.80, .0085), (1.885, .002)), 'blade', bevel=.0150, body='flat', shoulder=.60, fullers=[(.34, .0095 * k ** .6, .0040 * k), (.66, .0095 * k ** .6, .0040 * k)], dull=ease(y, .40, .34), seed=121, wob=.0007))
    # the mend: straps either side, four square-headed bolts through
    for f in (1, -1):
        yl = np.linspace(0, 1, 24); a = np.array((-.074, .885)); b = np.array((.036, 1.005)); d_ = (b - a) / np.linalg.norm(b - a); n_ = np.array((-d_[1], d_[0])); c = a + (b - a) * yl[:, None]; hw = .0170 * np.clip(np.minimum(yl, 1 - yl) / .05, .55, 1) ** .5; z = f * (.0092 + .0006 + 0 * yl); w.add(slab(np.c_[c - n_ * hw[:, None], z], np.c_[c + n_ * hw[:, None], z], lambda u, v: .0022 - .0006 * np.abs(2 * u - 1) ** 6, 'iron', ncol=11, flat=((1, 0, 0), (0, 1, 0)), name='strap'))
        for t in (.10, .36, .64, .90): q = a + (b - a) * t; w.add(place(facet_pommel(round_corners([(0, .0058), (.0068, .0055), (.0084, .0030), (.0086, -.0010), (0, -.0010)], [0, .001, .001, 0, 0], 3), 4, 'iron', turn=.3 + t, n=5, name='bolt'), rot((1, 0, 0), 90 * f), (*q, f * .0116)))
    w.add(place(lathe(round_corners([(.0130, -.0128), (.0195, -.0128), (.0210, -.0100), (.0210, .0100), (.0195, .0128), (.0130, .0128), (.0120, .0100), (.0120, -.0100), (.0130, -.0128)], [0, .001, .001, .001, .001, .001, .001, .001, 0], 3), 'iron', n=36, name='eye'), rot((1, 0, 0), 90), (0, .345, 0)))
    # cross: two beams clamped over the blade's root
    for f in (1, -1): w.add(quillons((0, .2320, f * .0170), [(0, 0, 0, .0240, .0128), (.060, 0, 0, .0230, .0124), (.110, 0, 0, .0185, .0112), (.190, .0010, 0, .0165, .0104), (.2110, .0012, 0, .0150, .0096)], 'iron', n=80, p=5.))
    for s in (1, -1):
        for f in (1, -1):
            for x in (.040, .150): w.add(place(facet_pommel(round_corners([(0, .0090), (.0092, .0086), (.0112, .0050), (.0114, -.0020), (0, -.0020)], [0, .001, .0012, 0, 0], 3), 6, 'iron', turn=x * 9, n=4, name='bolt'), rot((1, 0, 0), 90 * f), (s * x, .2320, f * .0290)))
        w.add(quillons((s * .1890, .2320, 0), [(0, 0, 0, .0215, .0320), (.0090, 0, 0, .0210, .0315), (.0120, 0, 0, .0190, .0290)], 'iron', n=30, p=5., name='band'))
    r = by((-.205, .0370), (-.17, .0425), (-.12, .0470), (-.06, .0445), (0, .0455), (.06, .0430), (.13, .0390), (.206, .0370)); rr = ribs(r, (-.150, -.09, .050, .105, .155), .0018, .0045); w.add(strap_wrap(-.200, .204, rr, 'leather', pitch=.0290, lift=.0019, sz=.90, n=48)); w.add(cord_wrap(.158, .200, lambda v: r(v) + .0020, 'rope', d=.0080, sz=.90, n=44), cord_wrap(-.198, -.158, lambda v: r(v) + .0020, 'rope', d=.0080, sz=.90, n=44)); w.add(collar(.1990, .2120, .0440, .0400, 'iron', lip=.0020), collar(-.2100, -.1970, .0420, .0380, 'iron', lip=.0020))
    t = np.linspace(0, TAU, 60, False); w.add(facet_pommel(round_corners([(0, -.2720), (.0330, -.2710), (.0500, -.2600), (.0530, -.2350), (.0400, -.2095), (0, -.2080)], [0, .003, .003, .004, .002, 0], 3), 8, 'iron', turn=pi / 8, sz=.92, n=6))


# ---- Zweihander ----------------------------------------------------------------------------------------------------------------------------------
@arm('Zweihander', {'steel': blade_steel(cut(Mark(guild, (0, .585), .0090, 0)), rough=.28, rust=.05), 'iron': st.steel(tone=.42, hue='b2b0ac', dark='1a1918', rough=.38, scale=.65, grind=(500, 150, 500), rust=.08, pits=.3, edge=0), 'leather': st.leather('2c2320', '0c0807', '64504a'), 'red': OXBLOOD, 'brass': BRASS, 'cloth': st.cloth('5a1c1a', '1c0707')})
def zweihander(w):
    """A pike-breaker's sword: leather-bound ricasso under a pair of parrying hooks, a very wide scrolled cross with guard rings, a two-stage grip and a fluted pear pommel."""
    y = rows(.392, 1.769, 200, tip=.28); half = pw(y, (.392, .0210), (.500, .0210), (.565, .0215), (.585, .0290), (.62, .0288), (1.20, .0262), (1.62, .0215), (1.71, .0125), (1.750, .0045), (1.764, .0014), (1.769, 0)); k = ease(y, 1.02, .86) * ease(y, .57, .60); w.add(blade(y, -half, half, pw(y, (.392, .0120), (.58, .0105), (1.1, .0076), (1.6, .0052), (1.769, .001)), 'steel', bevel=.0056, body='diamond', fullers=[(.40, .0032 * k ** .6, .0014 * k), (.60, .0032 * k ** .6, .0014 * k)], dull=ease(y, .625, .59), seed=131))
    # parrying hooks, one plate each side of the ricasso
    for s in (1, -1): A = spline([(s * .016, .545, 0), (s * .016, .562, 0), (s * .018, .580, 0), (s * .0235, .5905, 0)], 26); B = spline([(s * .018, .5410, 0), (s * .044, .553, 0), (s * .0640, .5760, 0), (s * .0670, .6050, 0)], 26); u = np.linspace(0, 1, 26); A2 = A + (B - A) * (ease(u, .55, 1.) * 1.0)[:, None] * .985; w.add(slab(A2, B, lambda a, b: .0052 * (1 - .72 * a ** 2) * (1 - .75 * b ** 3), 'steel', ncol=12, name='hook', attr=dict(dull=1.)))
    w.add(strap_wrap(.402, .528, lambda v: .0222, 'red', pitch=.0230, lift=.0010, sz=.36, n=44)); w.add(collar(.5240, .5350, .0238, .0092, 'iron', p=3.2), collar(.3960, .4060, .0238, .0092, 'iron', p=3.2))
    arm_ = [(0, 0, 0, .0140, .0180), (.022, 0, 0, .0126, .0160), (.040, 0, 0, .0084, .0110), (.120, .0016, 0, .0070, .0086), (.180, .0080, 0, .0066, .0076), (.214, .0220, 0, .0058, .0064), (.2240, .0410, 0, .0050, .0056), (.2120, .0520, 0, .0044, .0048), (.1990, .0450, 0, .0036, .0040), (.2010, .0350, 0, .0028, .0030)]; w.add(quillons((0, .3800, 0), arm_, 'iron', n=170, p=2.6))
    for s in (1, -1): w.add(place(lathe(round_corners([(0, -.0062), (.0050, -.0046), (.0062, 0), (.0050, .0046), (0, .0062)], [0, .001, .002, .001, 0]), 'brass', n=20, name='bead'), None, (s * .2080, .4170, 0)), tube(spline([(s * .118, .383, 0), (s * .128, .398, 0), (s * .146, .404, 0), (s * .156, .396, 0)], 22), np.linspace(.0048, .0012, 22), 'iron', n=8, name='curl'))
    for f in (1, -1): w.add(side_ring(.3810, .0560, .0110, .0560, .0058, 'iron', f), side_ring(.3810, .0260, .0120, .0270, .0042, 'iron', f))
    r = by((-.200, .0255), (-.17, .0310), (-.12, .0385), (-.075, .0400), (-.035, .0350), (0, .0360), (.05, .0375), (.12, .0345), (.22, .0290), (.352, .0245)); w.add(core(-.200, -.040, r, lambda v: r(v) * .82, 'red', m=50, n=44)); [w.add(tube(spiral(-.196, -.050, 7, lambda v: r(v) + .0004, sz=.82, phase=p0, per=30), .0010, 'brass', n=5, name='wire')) for p0 in (0, .45)]
    w.add(strap_wrap(-.030, .356, ribs(r, (.090, .180, .270), .0016, .0036), 'leather', pitch=.0225, lift=.0013, sz=.82, n=44)); w.add(collar(-.0440, -.0270, .0372, .0308, 'iron', lip=.0018), collar(-.2060, -.1950, .0278, .0232, 'iron'), collar(.3530, .3640, .0262, .0218, 'iron')); w.add(*rope_ring(-.0265, .0366, .0300, .0014, 'brass', n=90, turns=26), *rope_ring(-.0445, .0370, .0304, .0014, 'brass', n=90, turns=26))
    # a tassel of cloth below the cross
    w.add(lathe(round_corners([(0, -.2540), (.0055, -.2535), (.0070, -.2490), (.0130, -.2450), (.0270, -.2330), (.0300, -.2210), (.0220, -.2080), (.0200, -.2040), (0, -.2035)], [0, .001, .001, .003, .005, .006, .003, 0, 0], 4), 'iron', n=64, name='pommel', lobes=lambda t, y, q: q * (1 + .07 * (np.abs(np.cos(t * 5)) ** .7 - .6) * np.exp(-((y + .225) / .015) ** 2))))
