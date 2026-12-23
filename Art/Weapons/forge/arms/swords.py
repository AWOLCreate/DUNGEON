"""One-handed swords. The guild's iron set shares its stuffs and its lantern stamp; each sword has its own blade section, outline, cross, grip
and pommel, so none is another one stretched."""
from arms.kit import *


# ---- Iron Shortsword --------------------------------------------------------------------------------------------------------
@arm('IronShortsword', {'steel': blade_steel(stamp(.0, .150)), 'iron': IRON, 'wood': st.wood('walnut', worn=.6, centre=(.09, 0, .12))})
def shortsword(w):
    """A close-quarters sword: waisted blade with a stiff middle ridge, and an H-shaped hilt whose two crescents lock the hand in."""
    y = rows(.099, .690, 150, tip=.3); half = 1.12 * pw(y, (.099, .0240), (.176, .0212), (.301, .0196), (.439, .0232), (.514, .0236), (.602, .0165), (.665, .0060), (.685, .0018), (.690, 0)); w.add(blade(y, -half, half, 1.05 * pw(y, (.099, .0084), (.42, .0072), (.60, .0062), (.69, .0012)), 'steel', bevel=.0055, body='diamond', dull=ease(y, .135, .112), seed=7))
    for y0, s, x in ((.0985, 1, .0500), (-.0995, -1, .0430)):   # the crescents
        w.add(quillons((0, y0, 0), [(0, 0, 0, .0072, .0150), (.014, .0006 * s, 0, .0070, .0148), (.028, .0050 * s, 0, .0062, .0125), (.040, .0125 * s, 0, .0052, .0098), (x, .0215 * s, 0, .0036, .0066)], 'iron', n=60, p=3.0))
    r = by((-.093, .0195), (-.052, .0170), (0, .0180), (.030, .0186), (.070, .0162), (.093, .0182)); grooves = lambda v: r(v) - sum(.0011 * np.exp(-((v - c) / .0011) ** 2) for c in (-.078, -.074, -.046, -.042, -.012, -.008, .022, .026, .056, .060)); w.add(core(-.094, .093, grooves, lambda v: grooves(v) * .86, 'wood', m=230, p=2.3))
    for z in (1, -1): w.add(rivet((0, -.0995, z * .0148), (0, 0, z), .0046, .0024, 'iron', n=14))
    w.add(collar(-.0955, -.0885, .0200, .0174, 'iron'), collar(.0865, .0935, .0192, .0168, 'iron'), low(lathe(round_corners([(0, -.0795), (.0052, -.0795), (.0066, -.0770), (.0072, -.0725), (0, -.0700)], [0, .001, .001, 0, 0]), 'iron', n=8, name='peen'), .033))


# ---- Iron Broadsword -------------------------------------------------------------------------------------------------------------
def bands(line):
    for k in (-.62, .0, .62): line([(-.9, k), (-.45, k + .28), (0, k), (.45, k - .28), (.9, k)], .07); line([(-.9, k), (-.45, k - .28), (0, k), (.45, k + .28), (.9, k)], .07)


@arm('IronBroadsword', {'steel': blade_steel(stamp(0, .215, .0075), rough=.35), 'iron': st.steel(tone=.44, hue='b8b2aa', dark='1e1c1b', rough=.46, scale=.8, hammer=6e-5, rust=.22, pits=.5, edge=0, art=inlay(Mark(bands, (0, .1405), .040, 0, .26, w=.05), Mark(bands, (0, -.052), .034, 0, .26), colour='b08a48')), 'leather': DARKL, 'bright': BRIGHT})
def broadsword(w):
    """Built to hit hard: a wide blade with one broad fuller running nearly to a round point, short heavy guard, and a three-lobed pommel to carry the weight."""
    y = rows(.147, .835, 150, tip=.35); half = pw(y, (.147, .0318), (.30, .0308), (.55, .0284), (.72, .0252), (.785, .0205), (.815, .0130), (.830, .0055), (.835, 0)); run = ease(y, .745, .66); w.add(blade(y, -half, half, pw(y, (.147, .0070), (.6, .0052), (.80, .0038), (.835, .0010)), 'steel', bevel=.0062, body='flat', fullers=[(.5, .0125 * run ** .5, .0020 * run)], dull=ease(y, .185, .158), seed=12))
    w.add(quillons((0, .1405, 0), [(0, 0, 0, .0095, .0195), (.030, .0004, 0, .0094, .0185), (.048, .0016, 0, .0086, .0150), (.0575, .0030, 0, .0066, .0098)], 'iron', n=60, p=3.4))
    r = by((-.043, .0225), (-.02, .0232), (0, .0245), (.05, .0240), (.10, .0218), (.131, .0232)); w.add(strap_wrap(-.043, .131, ribs(r, (.030, .078), .0016, .003), 'leather', pitch=.0215, lift=.0010, sz=.74, n=44))
    for yy in (-.0415, .0300, .0780, .1290): w.add(collar(yy - .0042, yy + .0042, float(r(yy)) + .0016, float(r(yy)) * .74 + .0016, 'bright', lip=.0009))
    w.add(quillons((0, -.052, 0), [(0, 0, 0, .0078, .0178), (.026, -.0004, 0, .0076, .0168), (.040, -.0014, 0, .0068, .0130), (.0480, -.0026, 0, .0052, .0085)], 'iron', n=60, p=3.4))
    # three lobes, the middle one tall, parted by twisted wire
    n = 64; x = np.linspace(-.0385, .0385, 70); top = np.maximum.reduce([.0410 * np.sqrt(np.clip(1 - (x / .0155) ** 2, 0, 1)) ** .8, .0235 * np.sqrt(np.clip(1 - ((abs(x) - .0245) / .0140) ** 2, 0, 1)) ** .8]); top = np.maximum(top, .0015)
    P = np.stack([np.stack([np.full(36, a), -.0585 - (.5 - .5 * np.cos(np.linspace(0, TAU, 36, endpoint=False))) ** .7 * b, .0140 * np.sqrt(b / .041) ** .7 * np.sin(np.linspace(0, TAU, 36, endpoint=False))], 1) for a, b in zip(x, top)]); w.add(Part(ends(P, (.0004, .0004)), 'iron', name='pommel', crease=40).outward())
    for s in (1, -1): a = np.linspace(0, TAU, 40, endpoint=False); w.add(loop(np.stack([np.full(40, s * .0137), -.0585 - (.5 - .5 * np.cos(a)) * .0225, .0125 * np.sin(a)], 1), .0012, 'bright', n=6, up=(1, 0, 0), name='wire'))


# ---- Iron Longsword --------------------------------------------------------------------------------------------------------------
@arm('IronLongsword', {'steel': blade_steel(stamp(0, .205, .0050), rough=.30), 'iron': IRON, 'leather': BROWN, 'cord': st.cord('5a4c3a')})
def longsword(w):
    """Reach first: a long, narrow, hollow-ground thrusting blade that never stops tapering, a wide plain cross, and a hand-and-a-half grip swelling at its ring."""
    y = rows(.156, 1.022, 160, tip=.30); half = pw(y, (.156, .0252), (.40, .0212), (.70, .0158), (.90, .0104), (.985, .0056), (1.012, .0022), (1.022, 0)); w.add(blade(y, -half, half, pw(y, (.156, .0098), (.5, .0074), (.85, .0056), (1.0, .0038), (1.022, .0010)), 'steel', bevel=.0034, body='hollow', dull=ease(y, .205, .172), seed=21))
    w.add(quillons((0, .1490, 0), [(0, 0, 0, .0100, .0135), (.014, 0, 0, .0092, .0125), (.022, 0, 0, .0070, .0095), (.030, 0, 0, .0060, .0078), (.085, -.0010, 0, .0052, .0062), (.106, -.0024, 0, .0066, .0070), (.116, -.0034, 0, .0082, .0078), (.1200, -.0040, 0, .0074, .0070)], 'iron', n=76, p=2.6))
    r = by((-.137, .0180), (-.105, .0195), (-.060, .0250), (-.02, .0282), (.0, .0290), (.022, .0282), (.060, .0235), (.110, .0190), (.140, .0196)); w.add(strap_wrap(.026, .140, ribs(r, (.060, .095), .0014, .003), 'leather', pitch=.0165, lift=.0011, sz=.80, n=44), cord_wrap(-.137, .018, r, 'cord', d=.0036, sz=.80, n=40))
    w.add(collar(.0165, .0275, .0300, .0244, 'iron'), collar(-.1415, -.1330, .0196, .0160, 'iron'), collar(.1345, .1430, .0205, .0168, 'iron'))
    w.add(low(facet_pommel(round_corners([(0, -.1540), (.0065, -.1530), (.0140, -.1490), (.0205, -.1400), (.0195, -.1320), (.0125, -.1185), (.0120, -.1150), (0, -.1140)], [0, .001, .001, .002, .002, .001, 0, 0], 3), 8, 'iron', turn=pi / 8, sz=.86), .025), low(lathe(round_corners([(0, -.1580), (.0042, -.1580), (.0055, -.1555), (.0058, -.1520), (0, -.150)], [0, .001, .001, 0, 0]), 'iron', n=8, name='peen'), .025))


# ---- Bastard Sword -------------------------------------------------------------------------------------------------------------
def vine(line):
    t = np.linspace(-1, 1, 60); line(np.c_[.32 * np.sin(t * 9), t], .06)
    for k in range(6): a = -0.85 + k * .33; s = 1 if k % 2 else -1; line([(s * .05, a), (s * .45, a + .10), (s * .62, a + .02)], .06)


@arm('BastardSword', {'steel': blade_steel(cut(Mark(vine, (0, .222), .0095, 0, 4.6, w=.06), colour='2a2017'), rough=.29), 'iron': st.steel(tone=.40, hue='a8adb4', dark='17181a', rough=.36, scale=.6, grind=(600, 140, 600), rust=.05, pits=.2, edge=0, blue=.25), 'leather': OXBLOOD, 'brass': BRASS})
def bastard(w):
    """A knight's sword of better make: triple-fullered blade etched at the root, blued cross with guard rings on both faces, fishtail pommel, oxblood grip bound in brass wire."""
    y = rows(.140, 1.124, 170, tip=.32); half = pw(y, (.140, .0305), (.35, .0285), (.65, .0245), (.90, .0195), (1.04, .0135), (1.095, .0070), (1.117, .0022), (1.124, 0)); a, b = ease(y, .60, .50), ease(y, .44, .36); w.add(blade(y, -half, half, pw(y, (.14, .0086), (.6, .0066), (1.0, .0044), (1.124, .0010)), 'steel', bevel=.0050, body='lens', fullers=[(.29, .0036 * b ** .6, .0016 * b), (.5, .0044 * a ** .6, .0019 * a), (.71, .0036 * b ** .6, .0016 * b)], dull=ease(y, .195, .158), seed=33))
    w.add(quillons((0, .1330, 0), ([(0, 0, 0, .0110, .0150), (.020, 0, 0, .0098, .0132), (.034, -.0004, 0, .0066, .0088), (.075, -.0040, 0, .0056, .0070), (.104, -.0115, 0, .0070, .0074), (.1160, -.0185, 0, .0092, .0082), (.1200, -.0225, 0, .0086, .0076)], [(0, 0, 0, .0110, .0150), (.020, 0, 0, .0098, .0132), (.034, .0004, 0, .0066, .0088), (.075, .0040, 0, .0056, .0070), (.104, .0115, 0, .0070, .0074), (.1160, .0185, 0, .0092, .0082), (.1200, .0225, 0, .0086, .0076)]), 'iron', n=84, p=2.5))
    for f in (1, -1): w.add(side_ring(.1335, .0265, .0100, .0300, .0036, 'iron', f), lathe(round_corners([(0, 0), (.0052, 0), (.0056, .0030), (.0030, .0046), (0, .0050)], [0, .001, .001, .001, 0]), 'brass', n=16, name='boss').moved(lambda p, f=f: np.stack([p[:, 0], .1335 + p[:, 2] * f, f * (.0146 + p[:, 1])], 1)).outward())
    r = by((-.128, .0225), (-.100, .0240), (-.055, .0305), (0, .0350), (.030, .0335), (.080, .0265), (.124, .0225)); sz = .78; w.add(core(-.128, .124, r, lambda v: r(v) * sz, 'leather', m=60, n=44))
    for h, p0 in ((1, 0), (1, .55), (1, 1.1)): w.add(tube(spiral(-.122, .118, 9, lambda v: r(v) + .0004, sz=sz, phase=p0, per=30), .00085, 'brass', n=5, name='wire'))
    w.add(collar(-.1325, -.1230, .0238, .0190, 'iron'), collar(.1180, .1255, .0238, .0190, 'iron')); w.add(*rope_ring(-.1215, .0236, .0190, .0010, 'brass', n=90, turns=24), *rope_ring(.1165, .0236, .0190, .0010, 'brass', n=90, turns=24))
    w.add(fishtail(-.1310, -.1660, .0165, .0345, .0125, .0100, 'iron', notch=.0085))


# ---- Iron Rapier --------------------------------------------------------------------------------------------------------------
@arm('IronRapier', {'steel': blade_steel(None, rough=.27, edge=.0022), 'iron': st.steel(tone=.50, hue='b4b0aa', dark='1c1b1a', rough=.40, scale=.7, grind=(600, 160, 600), rust=.14, pits=.3, edge=0), 'wire': st.steel(tone=.62, rough=.30, scale=.5, rust=.04, pits=0, edge=0), 'leather': DARKL})
def rapier(w):
    """All point: a stiff needle of a blade behind a swept cage of forged bars that wraps the fingers, wire-bound grip, long pommel to bring the balance back to the hand."""
    y = rows(.074, 1.040, 170, tip=.2); half = pw(y, (.074, .0088), (.135, .0088), (.16, .0098), (.5, .0072), (.9, .0046), (1.02, .0028), (1.036, .0012), (1.040, 0)); run = ease(y, .42, .34); w.add(blade(y, -half, half, pw(y, (.074, .0074), (.14, .0072), (.5, .0056), (1.0, .0034), (1.04, .0008)), 'steel', bevel=.0024, body='diamond', fullers=[(.5, .0026 * run ** .6, .0013 * run)], dull=ease(y, .165, .140), seed=41))
    q = 'iron'; cage = len(w.parts); w.add(quillons((0, .0800, 0), ([(0, 0, 0, .0080, .0098), (.012, 0, 0, .0072, .0086), (.020, 0, 0, .0044, .0050), (.070, .0025, 0, .0036, .0038), (.090, .0070, 0, .0044, .0044), (.0985, .0105, 0, .0066, .0064), (.1025, .0125, 0, .0054, .0052)], [(0, 0, 0, .0080, .0098), (.012, 0, 0, .0072, .0086), (.020, 0, 0, .0044, .0050), (.070, .0015, 0, .0036, .0038), (.088, .0060, 0, .0044, .0044), (.0965, .0095, 0, .0066, .0064), (.1005, .0115, 0, .0054, .0052)]), q, n=80, p=2.3))
    bar = lambda pts, r=.0030, n=40: tube(spline(pts, n), np.full(n, r) * (1 + .22 * np.cos(np.linspace(0, TAU, n))), q, n=10, name='bar')
    w.add(bar([(.018, .080, 0), (.056, .083, .001), (.0850, .069, .001), (.0955, .030, 0), (.0965, -.040, 0), (.0915, -.0950, 0), (.0660, -.1280, 0), (.0125, -.1340, 0)], .0032, 80))                          # knuckle bow
    for f in (1, -1):       # finger rings, side ring, and the sweep that joins them to the bow
        w.add(bar([(f * .0075, .084, 0), (f * .0200, .098, .0005), (f * .0210, .116, .0005), (f * .0090, .1275, 0)], .0029, 30)); w.add(side_ring(.1000, .0215, .0010, .0330 if f > 0 else .0240, .0029, q, f, drop=.004))
        w.add(bar([(.0215, .104, f * .002), (.040, .104, f * .018), (.067, .097, f * .021), (.0870, .077, f * .012), (.0945, .046, f * .002)], .0026, 44))
        w.add(bar([(-.0205, .103, f * .003), (-.020, .097, f * .020), (.004, .093, f * .0285), (.043, .091, f * .0240), (.0830, .075, f * .006)], .0025, 48))
    lift(w, cage, .016)      # room for steel finger plates under it
    r = by((-.104, .0114), (-.050, .0136), (0, .0142), (.03, .0138), (.084, .0114)); w.add(core(-.104, .087, lambda v: r(v) - .0012, lambda v: (r(v) - .0012) * .90, 'leather'))
    w.add(cord_wrap(-.101, .0830, lambda v: r(v) - .0012, 'wire', d=.0021, sz=.90, n=26)); w.add(*rope_ring(-.1020, .0122, .0112, .0012, 'wire', turns=14), *rope_ring(.0848, .0122, .0112, .0012, 'wire', turns=14))
    w.add(lathe(round_corners([(0, -.0995), (.0040, -.0995), (.0050, -.0970), (.0056, -.0945), (.0115, -.0915), (.0165, -.0830), (.0172, -.0745), (.0140, -.0650), (.0090, -.0590), (.0100, -.0560), (.0122, -.0540), (.0122, -.0515), (0, -.0510)], [0, .0008, .0008, .001, .002, .002, .002, .002, .001, .001, .0008, .0008, 0], 4), q, n=48, lobes=lambda t, y, r_: r_ * (1 + .055 * np.cos(t * 12) * np.exp(-((y + .079) / .012) ** 2)), at=(0, -.052, 0), name='pommel'))


# ---- Iron Sabre --------------------------------------------------------------------------------------------------------------------
@arm('IronSabre', {'steel': blade_steel(stamp(.006, .170, .0052), rough=.31), 'iron': IRON, 'leather': GREEN, 'brass': WIRE})
def sabre(w):
    """A rider's sabre: long shallow curve, broad fuller under a thick back, stirrup guard sweeping into a knuckle bow, ribbed grip under a backstrap."""
    y = rows(.086, .840, 150, tip=.28); u = (y - .086) / .754; mid = .010 * np.sin(u * pi * .85) - .030 * u ** 2.1 + .001; full = pw(y, (.086, .0320), (.32, .0305), (.61, .0290), (.733, .0265), (.793, .0190), (.826, .0085), (.840, .0)); edge = mid + full * .5; back = mid - full * .5; t = ease(y, .714, .840); back = back + 0 * t; k = ease(y, .634, .564)
    w.add(blade(y, back - .007 * t, edge - .007 * t, pw(y, (.086, .0082), (.41, .0062), (.733, .0042), (.840, .001)), 'steel', bevel=.0050, single=True, fullers=[(.36, .0074 * k ** .6, .0022 * k)], dull=ease(y, .145, .115), seed=51)); hilt = len(w.parts)
    r = by((-.052, .0165), (-.02, .0155), (0, .0160), (.03, .0168), (.054, .0158)); bow = lambda v: .0045 * np.sin(np.clip((v + .052) / .106, 0, 1) * pi); rr = ribs(r, np.linspace(-.044, .046, 9), .0011, .0030); w.add(core(-.052, .0605, rr, lambda v: rr(v) * .80, 'leather', m=150).moved(lambda p: p + np.c_[bow(p[:, 1]), p[:, 1] * 0, p[:, 1] * 0]).outward())
    for c in np.linspace(-.0385, .0405, 8): w.add(loop(np.stack([(r(c) + .0002) * np.cos(np.linspace(0, TAU, 32, False)) + bow(c), np.full(32, c), (r(c) + .0002) * .80 * np.sin(np.linspace(0, TAU, 32, False))], 1), .00075, 'brass', n=5, up=(0, 1, 0), name='wire'))
    yy = np.linspace(-.058, .0610, 34); w.add(slab(np.stack([yy * 0 - .0085, yy, yy * 0], 1) * 1., np.stack([yy * 0 + .0085, yy, yy * 0], 1), lambda a, b: np.full_like(a, .0013), 'iron', ncol=9, name='backstrap', crease=35).moved(lambda p: np.stack([-(np.array([float(r(v)) for v in p[:, 1]]) + .0006) * np.sqrt(np.clip(1 - (p[:, 0] / .0155) ** 2, 0, 1)) - p[:, 2] + bow(p[:, 1]), p[:, 1], p[:, 0] * 1.0], 1)).outward())
    # guard: one bar from the short rear quillon through the langets, out and down as the bow
    path = spline([(-.0315, .0745, 0), (-.0240, .0795, 0), (-.0100, .0815, 0), (.012, .0835, 0), (.046, .0860, 0), (.0690, .0760, 0), (.0785, .0400, 0), (.0785, -.0400, 0), (.0720, -.0900, 0), (.0480, -.1180, 0), (.0080, -.1220, 0)], 104); s = np.linspace(0, 1, 104); wd = pw(s, (0, .0078), (.05, .0066), (.14, .0140), (.26, .0150), (.40, .0095), (.65, .0070), (1, .0085)); th = pw(s, (0, .0056), (.06, .0042), (.2, .0042), (.4, .0030), (.8, .0026), (1, .0030)); sec = block_section(24, 3.)[None] * np.stack([th, wd], 1)[:, None]; w.add(sweep(path, sec, 'iron', up=(0, 0, 1.), cap=(.003, .001), name='guard'))
    for f in (1, -1): yl = np.linspace(.040, .094, 20); hw = pw(yl, (.040, .0), (.046, .0050), (.061, .0085), (.080, .0060), (.094, .0)); w.add(slab(np.stack([.002 - hw, yl, yl * 0 + f * .0130 - f * .0072 * ease(yl, .062, .080)], 1), np.stack([.002 + hw, yl, yl * 0 + f * .0130 - f * .0072 * ease(yl, .062, .080)], 1), lambda a, b: .0011 + .0009 * (1 - abs(2 * a - 1)), 'iron', ncol=9, name='langet'))
    c = lathe(round_corners([(0, -.0790), (.0100, -.0785), (.0190, -.0735), (.0205, -.0660), (.0180, -.0570), (.0168, -.0520), (0, -.0510)], [0, .002, .003, .003, .002, .001, 0], 4), 'iron', n=40, sz=.80, name='cap'); w.add(c.moved(lambda p: p + np.c_[-.0055 * smooth((-.052 - p[:, 1]) / .022) + 0 * p[:, 0], p[:, 0] * -.16 * smooth((-.052 - p[:, 1]) / .02), p[:, 0] * 0]).outward()); w.add(rivet((.0082, -.0700, 0), (0, -1, 0), .0052, .0030, 'iron', n=12))
    # everything on the grip was measured on a shorter one: drawn out so four fingers fit between guard and cap
    tall = lambda p: np.c_[p[:, 0], np.interp(p[:, 1], (-.2, -.052, .054, .2), (-.253, -.105, .076, .222)), p[:, 2]]; w.parts[hilt:] = [q if q.name == 'guard' else q.moved(tall) for q in w.parts[hilt:]]


# ---- Iron Scimitar -----------------------------------------------------------------------------------------------------------------
@arm('IronScimitar', {'steel': blade_steel(stamp(.004, .195, .0052), rough=.28, scale=.5), 'iron': IRON, 'horn': st.bone('54412f', '0e0a07', polish=1.1, crack=.25, mid='2a1e16'), 'brass': BRASS})
def scimitar(w):
    """Deep curve for the draw cut: slim forte, blade that swells at the last third before its point, drooping cross with long tongues, hooked grip of dark horn."""
    y = rows(.121, .775, 160, tip=.22); u = (y - .121) / .654; mid = .040 * np.sin(np.clip(u, 0, 1) * pi * .80) ** 1.2 * 1.0 - .052 * u ** 2.6; full = pw(y, (.121, .0305), (.35, .0290), (.50, .0300), (.60, .0385), (.66, .0375), (.72, .0245), (.757, .0095), (.775, 0)); k = ease(y, .53, .47); back = mid - full * .52; edge = mid + full * .48
    w.add(blade(y, back, edge, pw(y, (.121, .0078), (.45, .0058), (.60, .0042), (.775, .001)), 'steel', bevel=.0052, single=True, fullers=[(.22, .0030 * k ** .6, .0013 * k), (.42, .0040 * k ** .6, .0014 * k)], dull=ease(y, .19, .15), seed=61))
    w.add(quillons((.001, .1240, 0), [(0, 0, 0, .0088, .0120), (.016, .0002, 0, .0076, .0104), (.030, -.0010, 0, .0056, .0070), (.056, -.0075, 0, .0050, .0056), (.068, -.0140, 0, .0068, .0066), (.0735, -.0180, 0, .0060, .0056)], 'iron', n=72, p=2.4))
    for f in (1, -1): yl = np.linspace(.085, .176, 30); hw = pw(yl, (.085, 0), (.095, .0042), (.112, .0075), (.124, .0100), (.136, .0075), (.160, .0040), (.176, 0)); z = f * (.0132 - .0082 * ease(yl, .127, .142)); w.add(slab(np.stack([.001 - hw, yl, z], 1), np.stack([.001 + hw, yl, z], 1), lambda a, b: .0010 + .0013 * (1 - abs(2 * a - 1)), 'iron', ncol=9, name='langet'))
    bow = by((-.092, .0230), (-.070, .0120), (-.040, .0030), (0, 0), (.120, 0)); rx = by((-.094, .0130), (-.080, .0205), (-.060, .0225), (-.03, .0225), (0, .0243), (.05, .0225), (.116, .0185)); rz = by((-.094, .0120), (-.080, .0165), (-.05, .0150), (0, .0165), (.116, .0135)); w.add(*scales(-.094, .117, rx, rz, .0022, 'horn', bow=bow))
    ys = np.linspace(-.0935, .1185, 40); tb = np.array([float(bow(v)) for v in ys]); tr = np.array([float(rx(v)) for v in ys]) + .0004; w.add(slab(np.stack([tb - tr, ys, ys * 0], 1), np.stack([tb + tr, ys, ys * 0], 1), lambda a, b: np.full_like(a, .0024), 'iron', ncol=8, name='tang'))
    for yy in (-.052, .012, .084):
        for f in (1, -1): w.add(rivet((float(bow(yy)), yy, f * (float(rz(yy)) - .0002)), (0, 0, f), .0042, .0018, 'brass', n=16)); w.add(lathe([(.0072, -.0004), (.0072, .0006), (.0040, .0008), (.0040, -.0004)], 'brass', n=20, name='washer').moved(lambda p, f=f, yy=yy: np.stack([p[:, 0] + float(bow(yy)), yy + p[:, 2] * f, f * (float(rz(yy)) - .0002 + p[:, 1])], 1)).outward())
    w.add(collar(.1085, .1175, .0192, .0142, 'iron'))


# ---- Iron Katana -----------------------------------------------------------------------------------------------------------------------
def temper(d):
    """The hard edge's milky line, wandering along the blade."""
    P = d['P']; e = d['eb'] - .0085 - .0016 * fbm(P * st.S(0, 1, 0), 70, 3, .55) - .0010 * np.sin(P[:, 1] * 190); k = step(-e, -.0004, .0006); cloud = .75 + .25 * fbm(P, 500, 3, .6); return k * .55 * cloud, np.zeros(len(P), np.float32), lin('e9e8e6'), 1., .42


@arm('IronKatana', {'steel': st.steel(art=temper, tone=.80, hue='b9bcc0', rough=.24, scale=.35, rust=.03, pits=.12, edge=.0012, grind=(120, 1700, 120)), 'iron': st.steel(tone=.30, hue='a9a29a', dark='151312', rough=.55, scale=.85, hammer=8e-5, rust=.25, pits=.6, edge=0), 'skin': st.leather('c9c0ac', '6a604e', 'e4dcc8', grain=2.2, polish=.2), 'silk': st.cloth('26303c', '0a0d12', weave=1900, stain=.3), 'copper': st.gilt('copper', tarnish=.6)})
def katana(w):
    """A clean, exact cutter: ridged blade with a tempered edge line and a squared point, pierced iron disc guard, long grip in ray skin under a crossed braid."""
    y = rows(.213, .850, 150, tip=.12); u = (y - .213) / .637; mid = .0135 * np.sin(u * pi * .62) - .0300 * u ** 1.9; full = pw(y, (.213, .0310), (.50, .0275), (.80, .0232), (.812, .0228)); full = np.where(y > .812, .0228 * np.sqrt(np.clip(1 - (np.maximum(y - .812, 0) / .038) ** 1.8, 0, 1)), full); back = mid - .0145 + .002 * u; back = back - .0015 * ease(y, .8, .85); edge = back + full
    p = w.add(blade(y, back, edge, pw(y, (.213, .0076), (.80, .0058), (.838, .0040), (.850, .001)), 'steel', bevel=.0040, single=True, spine_curve=-.55, shoulder=.62, fullers=[(.24, .0026 * ease(y, .69, .665) ** .6, .0011 * ease(y, .69, .665))], wob=.00004, dull=ease(y, .232, .216), seed=71))
    # guard: a four-lobed plate with two openings, hammered, edge raised
    n = 72; t = np.arange(n) / n * TAU; lob = .0365 * (1 + .045 * np.cos(4 * t)); prof = [(.20, .0018), (.60, .0020), (.84, .0020), (.90, .0030), (.965, .0033), (1.0, .0022)]; prof = prof + [(a, -b) for a, b in prof[::-1]]; w.add(Part(np.stack([np.stack([a * lob * np.cos(t), .2020 + np.full(n, b), a * lob * .94 * np.sin(t)], 1) for a, b in prof]), 'iron', name='tsuba', crease=30).outward())
    w.add(collar(.2045, .2100, .0180, .0080, 'copper', p=2.6, lip=.0005), collar(.1945, .1995, .0195, .0125, 'copper', p=2.4, lip=.0005)); hb = np.linspace(.2075, .236, 16); w.add(slab(np.stack([np.interp(hb, y, back) - .0011 + 0 * hb, hb, 0 * hb], 1), np.stack([np.interp(hb, y, edge) + .0004 - .002 * ease(hb, .224, .236), hb, 0 * hb], 1), lambda a, b: np.interp(a, [0, .3, 1], [.0047, .0045, .0020]) * (1 - .12 * b), 'copper', ncol=12, name='habaki'))
    r = by((-.166, .0205), (-.08, .0190), (0, .0186), (.06, .0190), (.192, .0200)); bow = lambda v: -.0035 * ((np.asarray(v) - .03) / .16) ** 2; sway = lambda q: q.moved(lambda p: p + np.c_[bow(p[:, 1]), 0 * p[:, 1], 0 * p[:, 1]]).outward() if q.wrap else q.moved(lambda p: p + np.c_[bow(p[:, 1]), 0 * p[:, 1], 0 * p[:, 1]])
    w.add(sway(core(-.164, .192, lambda v: r(v) - .0010, lambda v: (r(v) - .0010) * .74, 'skin', p=2.4, n=40, m=50))); w.add(*[sway(q) for q in ito(-.160, .186, r, 'silk', pitch=.0190, wide=.0118, thick=.0016, sz=.745)])
    for yy, f in ((.112, 1), (.026, -1)): w.add(place(lathe(round_corners([(0, -.0150), (.0040, -.0120), (.0056, -.0050), (.0046, 0), (.0056, .0050), (.0040, .0120), (0, .0150)], [0, .002, .003, .003, .003, .002, 0], 4), 'copper', n=24, sz=.5, name='menuki', lobes=lambda t, y, q: q * (1 + .10 * np.cos(4 * t + y * 500))), rot((0, 0, 1), 9), (bow(yy), yy, f * .0128)))
    w.add(sway(collar(.184, .1945, .0212, .0160, 'iron', p=2.4))); cap = lathe(round_corners([(0, -.1320), (.0140, -.1318), (.0200, -.1285), (.0214, -.1230), (.0212, -.1155), (.0196, -.1150), (0, -.1150)], [0, .002, .003, .002, .0006, .0004, 0], 4), 'iron', n=44, sz=.76, name='kashira'); w.add(sway(low(cap, .042)))


# ---- Wayfarer: the guild's own sword ---------------------------------------------------------------------------------------------------
def road(line):
    line([(-.55, -1.), (-.55, .9)], .10); line([(.55, -1.), (.55, .9)], .10)
    for k in range(9): a = -.9 + k * .21; line([(-.3, a), (.3, a + .10)], .09)


@arm('Wayfarer', {'steel': blade_steel(inlay(Mark(guild, (0, .176), .0085), Mark(road, (0, .262), .0060, 0, 9., w=.05), colour='c2954a'), rough=.25, scale=.45, rust=.02, pits=.12), 'brass': st.gilt('brass', tarnish=.45), 'iron': st.steel(tone=.36, hue='a9b0ba', dark='15171b', rough=.34, scale=.55, grind=(600, 140, 600), rust=.03, pits=.1, edge=0, blue=.35), 'leather': BLUE, 'light': st.gem('ffb45a', '6a2c08', light='ff9a3c', power=.55), 'wire': WIRE})
def wayfarer(w):
    """The guild's own sword, given to those who come back: brass-inlaid road running up the blade, lantern-hook cross, blue grip, and a small caged lantern for a pommel."""
    y = rows(.122, .900, 160, tip=.33); half = pw(y, (.122, .0262), (.16, .0262), (.185, .0228), (.40, .0222), (.62, .0212), (.80, .0160), (.868, .0085), (.892, .0028), (.900, 0)); run = ease(y, .66, .55); w.add(blade(y, -half, half, pw(y, (.122, .0082), (.5, .0062), (.8, .0044), (.90, .001)), 'steel', bevel=.0046, body='lens', fullers=[(.5, .0070 * run ** .6, .0020 * run)], dull=ease(y, .186, .176), seed=81))
    arm_ = [(0, 0, 0, .0105, .0145), (.017, .0004, 0, .0096, .0130), (.029, .0010, 0, .0062, .0084), (.062, .0035, 0, .0052, .0062), (.086, .0100, 0, .0050, .0056), (.0980, .0220, 0, .0046, .0052), (.0940, .0335, 0, .0040, .0046), (.0840, .0350, 0, .0036, .0042)]; w.add(quillons((0, .1130, 0), arm_, 'iron', n=110, p=2.8))
    for s in (1, -1): w.add(place(lathe(round_corners([(0, -.0052), (.0046, -.0036), (.0054, 0), (.0046, .0036), (0, .0052)], [0, .001, .002, .001, 0]), 'brass', n=20, name='bead'), None, (s * .0815, .1465, 0)))
    for f in (1, -1): w.add(place(lathe(round_corners([(0, .0062), (.0030, .0058), (.0072, .0030), (.0088, .0022), (.0098, .0), (0, 0)], [0, .001, .001, .0006, .0006, 0], 3), 'brass', n=32, name='boss'), rot((1, 0, 0), 90 * f), (0, .1135, f * .0140)))
    r = by((-.095, .0215), (-.045, .0245), (0, .0262), (.03, .0258), (.070, .0215), (.103, .0205)); w.add(strap_wrap(-.095, .103, ribs(r, (.034,), .0016, .0032), 'leather', pitch=.0128, lift=.0009, sz=.82, n=44)); w.add(tube(spiral(-.091, .099, 15, lambda v: ribs(r, (.034,), .0016, .0032)(v) + .0006, sz=.82, per=30, phase=.4), .0008, 'wire', n=5, name='wire'))
    w.add(collar(-.1020, -.0925, .0228, .0190, 'brass'), collar(.0975, .1055, .0216, .0180, 'brass'))
    # lantern: hexagonal frame of six posts, roof and floor, a warm glass inside
    lamp = len(w.parts)
    w.add(facet_pommel(round_corners([(0, -.0760), (.0150, -.0760), (.0185, -.0800), (.0262, -.0905), (.0262, -.0930), (.0225, -.0940), (0, -.0940)], [0, .001, .001, .0008, .0008, .0008, 0], 3), 6, 'brass', name='roof')); w.add(facet_pommel(round_corners([(0, -.1290), (.0225, -.1290), (.0258, -.1300), (.0258, -.1330), (.0180, -.1390), (.0090, -.1440), (.0062, -.1480), (.0070, -.1520), (0, -.1560)], [0, .0008, .0008, .0008, .001, .002, .001, .002, 0], 3), 6, 'brass', name='floor'))
    w.add(facet_pommel([(0, -.0935), (.0170, -.0935), (.0178, -.1115), (.0170, -.1295), (0, -.1295)], 6, 'light', name='glass'))
    for k in range(6): a = k * TAU / 6 + pi / 6; c, s = .0232 * cos(a), .0232 * sin(a); w.add(tube(np.array([(c, -.0925, s), (c * 1.02, -.111, s * 1.02), (c, -.1300, s)]), .0021, 'iron', n=8, p=3, name='post'))
    lift(w, lamp, -.025)


# ---- Emberbrand ------------------------------------------------------------------------------------------------------------------------
def vein(d):
    """The ember seam: cracks in a dark crust, brightest in the depth of the groove and fading toward the point."""
    P, sd = d['P'], d['seed']; x, y = P[:, 0], P[:, 1]; w = fbm(P * st.S(1, .7, 0) + sd, 60, 4, .55); line_ = np.abs(x - .0022 * w - .0030 * np.sin(y * 31)); k1 = step(line_, .0021, .0007); br = np.abs(fbm(P * st.S(1, 1, 0) - 2 * sd, 85, 4, .55)); k2 = step(br, .034, .006) * step(np.abs(x), .0165, .004); k = np.clip(k1 + k2 * .85, 0, 1) * step(y, .75, .60) * step(y, .150, .175); return k


def ember_steel(d):
    o = st.steel(tone=.30, hue='b0a8a4', dark='120f0e', rough=.42, scale=.75, rust=.0, pits=.5, edge=.0042, grind=(120, 1100, 120))(d); k = vein(d); q, q2, u = cells(d['P'] * st.S(1, 1, 0), 330, 1.); heat = np.clip(.55 + .6 * fbm(d['P'], 90, 4, .6), .1, 1.2); crust = step((q2 - q) * 330, .05, .25); near = step(k, .25, .85); q_ = np.exp(-(np.abs(d['P'][:, 0]) / .0095) ** 2) * step(d['P'][:, 1], .76, .55) * (.7 + .5 * fbm(d['P'], 40, 3, .5)); o['col'] = mix(mix(o['col'], lin('5a3a5e'), np.clip(q_ * .55, 0, 1)), lin('a8642c'), np.clip((q_ - .55) * 1.1, 0, .6)); o['col'] = mix(o['col'], lin('140c09'), near); o['metal'] = o['metal'] * (1 - near); o['rough'] = o['rough'] * (1 - near) + .8 * near; o['H'] = o['H'] - k * 3.5e-4 + near * crust * 5e-5
    o['glow'] = (lin('ff5a14')[None] * (k * heat)[:, None] + lin('ffc060')[None] * (np.clip(k * heat - .75, 0, 1) * 1.6)[:, None]) * (.35 + .65 * (1 - crust))[:, None] * 1.5; return o


@arm('Emberbrand', {'blade': ember_steel, 'iron': st.steel(tone=.24, hue='b6aaa2', dark='120e0c', rough=.48, scale=.8, hammer=9e-5, rust=.05, pits=.4, edge=0), 'leather': st.leather('2a1713', '0c0605', '6a3a2a'), 'coal': st.gem('5a1a08', '160603', light='ff5a16', power=1.7), 'copper': st.gilt('copper', tarnish=.75)})
def emberbrand(w):
    """A blade that was quenched before the fire left it: scorched steel split by an ember seam, brazier-horn cross curling toward the point, a live coal gripped in the pommel."""
    y = rows(.142, .792, 160, tip=.33); half = pw(y, (.142, .0250), (.19, .0232), (.40, .0225), (.55, .0245), (.66, .0225), (.735, .0140), (.775, .0052), (.788, .0016), (.792, 0)); run = ease(y, .72, .56); w.add(blade(y, -half, half, pw(y, (.142, .0086), (.5, .0066), (.72, .0046), (.792, .001)), 'blade', bevel=.0050, body='lens', fullers=[(.5, .0088 * run ** .6, .0022 * run)], dull=ease(y, .20, .172), seed=91, wob=.00035, weight=1.1))
    horn = [(0, 0, 0, .0120, .0165), (.016, .0006, 0, .0110, .0150), (.030, .0012, 0, .0082, .0110), (.058, .0030, 0, .0078, .0088), (.084, .0125, 0, .0072, .0076), (.1020, .0310, 0, .0056, .0060), (.1100, .0520, 0, .0036, .0040), (.1100, .0660, 0, .0014, .0016)]; w.add(quillons((0, .1330, 0), horn, 'iron', n=100, p=2.5))
    for s in (1, -1):       # smaller inner horns hug the blade
        w.add(tube(spline([(s * .019, .140, 0), (s * .0315, .156, 0), (s * .0345, .176, 0), (s * .0290, .196, 0)], 24), np.linspace(.0052, .0009, 24), 'iron', n=10, name='thorn'))
        for f in (1, -1): w.add(tube(spline([(s * .004, .127, f * .0140), (s * .010, .146, f * .0125), (s * .0105, .168, f * .0080), (s * .003, .190, f * .0062)], 22), np.linspace(.0040, .0009, 22), 'iron', n=8, name='claw'))
    for f in (1, -1): w.add(place(lathe(round_corners([(0, .0058), (.0050, .0046), (.0072, .0010), (.0076, -.002), (0, -.002)], [0, .002, .002, 0, 0], 4), 'coal', n=18, name='ember'), rot((1, 0, 0), 90 * f), (0, .1330, f * .0156)), place(rings(0, .0084, .0016, 'copper', n=28), rot((1, 0, 0), 90), (0, .1330, f * .0160)))
    r = by((-.040, .0205), (-.015, .0182), (0, .0180), (.03, .0192), (.075, .0212), (.121, .0196)); w.add(strap_wrap(-.040, .121, ribs(r, (.040, .082), .0014, .003), 'leather', pitch=.0118, lift=.0010, sz=.84, n=40)); w.add(tube(spiral(-.036, .117, 6.5, lambda v: ribs(r, (.040, .082), .0014, .003)(v) + .0008, sz=.84, per=34), .0012, 'copper', n=6, name='wire'))
    w.add(collar(-.0465, -.0375, .0214, .0182, 'iron'), collar(.1165, .1245, .0210, .0178, 'iron')); w.add(lathe(round_corners([(0, -.0865), (.0060, -.0850), (.0130, -.0790), (.0162, -.0690), (.0135, -.0580), (.0080, -.0530), (0, -.0520)], [0, .002, .004, .004, .003, .002, 0], 4), 'coal', n=30, name='coal', lobes=lambda t, y, r_: r_ * (1 + .06 * np.sin(3 * t + y * 200) + .04 * np.sin(7 * t - y * 330))))
    for k in range(5): a = k * TAU / 5 + .3; p = spline([(.0150, -.0440), (.0215, -.0540), (.0225, -.0690), (.0165, -.0835), (.0060, -.0905)], 26); w.add(tube(np.c_[p[:, 0] * cos(a), p[:, 1], p[:, 0] * sin(a)], np.linspace(.0044, .0018, 26), 'iron', n=8, name='claw'))
    w.add(collar(-.0530, -.0450, .0175, .0165, 'iron'))
