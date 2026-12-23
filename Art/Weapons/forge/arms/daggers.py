"""Daggers: the guild's pair, the single dirk, and the Twin Fangs."""
from arms.kit import *


@arm('IronDagger', {'steel': blade_steel(stamp(0, .078, .0042), rough=.28), 'iron': IRON, 'leather': BROWN, 'brass': BRASS}, size=1024)
def dagger(w):
    """The guild's pair of parrying daggers: narrow leaf blades, short down-curved cross with ball tips, slim wrapped grip. Light, and quick to turn over."""
    y = rows(.054, .289, 90, tip=.3); half = pw(y, (.054, .0125), (.085, .0108), (.115, .0104), (.165, .0136), (.200, .0126), (.250, .0062), (.281, .0014), (.289, 0)); w.add(blade(y, -half, half, pw(y, (.054, .0060), (.17, .0046), (.25, .0034), (.289, .0008)), 'steel', bevel=.0036, body='diamond', fullers=[(.5, .0030 * ease(y, .150, .115) ** .6, .0011 * ease(y, .150, .115))], dull=ease(y, .108, .084), seed=5))
    w.add(quillons((0, .0520, 0), [(0, 0, 0, .0062, .0092), (.010, 0, 0, .0056, .0082), (.017, -.0004, 0, .0036, .0050), (.030, -.0040, 0, .0030, .0036), (.0375, -.0085, 0, .0032, .0034), (.0405, -.0110, 0, .0052, .0052), (.0428, -.0130, 0, .0038, .0038)], 'iron', n=70, p=2.3))
    r = by((-.036, .0108), (-.015, .0132), (0, .0135), (.02, .0126), (.045, .0108)); w.add(strap_wrap(-.036, .045, r, 'leather', pitch=.0072, lift=.0007, sz=.86, n=34)); w.add(collar(-.0395, -.0345, .0120, .0104, 'brass', lip=.0009), collar(.0420, .0470, .0120, .0104, 'brass', lip=.0009))
    w.add(facet_pommel(round_corners([(0, -.0575), (.0070, -.0570), (.0118, -.0530), (.0122, -.0475), (.0088, -.0410), (.0086, -.0385), (0, -.0380)], [0, .001, .0012, .0012, .0008, 0, 0], 3), 8, 'iron', turn=pi / 8, sz=.86)); w.add(rivet((0, -.0572, 0), (0, -1, 0), .0036, .0018, 'iron', n=10))


@arm('IronDirk', {'steel': blade_steel(stamp(.001, .083, .0042), rough=.27), 'iron': IRON, 'wood': st.wood('bog', worn=.4), 'brass': BRASS}, size=1024)
def dirk(w):
    """One dagger, made to go through mail: a stiff single-edged spike with a thick back, held between two iron discs on a carved bog-oak grip."""
    y = rows(.053, .289, 90, tip=.2); full = pw(y, (.053, .0225), (.12, .0190), (.22, .0118), (.27, .0052), (.284, .0014), (.289, 0)); mid = .0005 - .0022 * ease(y, .06, .289); w.add(blade(y, mid - full * .5, mid + full * .5, pw(y, (.053, .0074), (.2, .0058), (.27, .0034), (.289, .0008)), 'steel', bevel=.0052, single=True, fullers=[(.26, .0022 * ease(y, .19, .15) ** .6, .0012 * ease(y, .19, .15))], dull=ease(y, .078, .062), seed=15, spine_curve=.0))
    disc = lambda y0, y1, r, name: lathe(round_corners([(0, y0), (r * .55, y0), (r * .62, y0 + .0003), (r * .90, y0 + .0002), (r, y0 + .0012), (r, y1 - .0012), (r * .90, y1 - .0002), (r * .62, y1 - .0003), (r * .55, y1), (0, y1)], [0, .0005, .0006, .0008, .0008, .0008, .0008, .0006, .0005, 0], 3), 'iron', n=96, lobes=lambda t, y, q: q * (1 - .030 * np.exp(-((((t * 8 / TAU) % 1) - .5) / .07) ** 2) * (q > r * .85)), name=name, crease=24); w.add(disc(.0470, .0535, .0240, 'guard'), disc(-.0540, -.0465, .0215, 'pommel'))
    w.add(lathe(round_corners([(0, -.0580), (.0045, -.0578), (.0078, -.0555), (.0084, -.0535), (0, -.0535)], [0, .001, .001, 0, 0]), 'brass', n=20, name='cap'))
    r = by((-.047, .0128), (-.030, .0116), (-.012, .0130), (0, .0137), (.012, .0130), (.030, .0112), (.047, .0126)); carve = lambda t, y, q: q * (1 - .055 * np.abs(np.sin(3 * (t + y * 62))) ** 6 - .055 * np.abs(np.sin(3 * (t - y * 62))) ** 6) * (1 + 0 * y); yy = np.linspace(-.047, .0475, 120); w.add(lathe(np.c_[[float(r(v)) for v in yy], yy], 'wood', n=72, lobes=carve, crease=60, weight=1.2, name='grip'))
    w.add(collar(-.0475, -.0430, .0133, .0133, 'brass', lip=.0008), collar(.0430, .0475, .0133, .0133, 'brass', lip=.0008))


def scale_marks(d):
    P = d['P']; a, b, u = cells(P * st.S(1, .62, 1), 420, .35); k = step((b - a) * 420, .16, .02) * step(P[:, 1], .100, .115) * step(P[:, 1], .215, .165) * step(d['ea'], .004, .007); return k * .8, -1.3e-4 * k, lin('17120e'), .3, .7


@arm('Dagger', {'steel': blade_steel(scale_marks, tone=.80, rough=.26, hue='c4c8c6', rust=.05), 'bone': st.bone('cfc09c', '45331c', polish=.6), 'iron': st.steel(tone=.28, hue='aeb0ac', dark='131412', rough=.42, scale=.7, rust=.05, pits=.3, edge=0), 'cord': st.cord('2f3a2c', '0c100a'), 'eye': st.gem('b8c23a', '1c2006', light='c8d83a', power=.35)}, size=1024)
def fangs(w):
    """Twin Fangs: a matched pair shaped as a serpent's teeth. Deep-rooted blades sweep to a needle, scale-etched near the gum, held in jaws of dark iron over carved bone."""
    y = rows(.083, .370, 110, tip=.22); u = (y - .083) / .287; full = pw(u, (0, .0400), (.10, .0350), (.30, .0290), (.55, .0225), (.78, .0135), (.93, .0048), (.985, .0010), (1, 0)); mid = .0040 + .0210 * np.sin(np.clip(u, 0, 1) * pi * .62) ** 1.3 - .0420 * u ** 2.0; w.add(blade(y, mid - full * .5, mid + full * .5, pw(y, (.083, .0086), (.2, .0066), (.32, .0042), (.37, .0008)), 'steel', bevel=.0042, body='hollow', fullers=[(.40, .0036 * ease(y, .25, .19) ** .6, .0017 * ease(y, .25, .19))], dull=ease(y, .118, .098), seed=25))
    # the jaw: a cross whose forward arm is a lower fang and rear arm a curled horn
    w.add(quillons((0, .0800, 0), ([(0, 0, 0, .0085, .0135), (.014, .0002, 0, .0078, .0120), (.024, .0016, 0, .0062, .0080), (.036, .0010, 0, .0050, .0058), (.0460, -.0060, 0, .0038, .0044), (.0480, -.0150, 0, .0024, .0028), (.0440, -.0215, 0, .0012, .0014)], [(0, 0, 0, .0085, .0135), (.014, .0002, 0, .0078, .0120), (.026, .0018, 0, .0064, .0080), (.040, .0080, 0, .0052, .0058), (.0510, .0200, 0, .0036, .0040), (.0565, .0350, 0, .0020, .0022), (.0570, .0450, 0, .0008, .0009)]), 'iron', n=96, p=2.3))
    for f in (1, -1):
        for x, h, l in ((-.012, .0060, .030), (.004, .0066, .040), (.0185, .0056, .032)): w.add(tube(spline([(x, .078, f * .0110), (x + .0010, .087, f * .0098), (x + .003, .080 + l * .62, f * .0062), (x + .0055, .080 + l, f * .0046)], 20), np.linspace(.0040, .0006, 20), 'iron', n=8, name='tooth'))
        w.add(place(lathe(round_corners([(0, .0042), (.0030, .0034), (.0042, .0010), (.0044, -.001), (0, -.001)], [0, .001, .001, 0, 0], 4), 'eye', n=16, sx=.55, name='eye'), rot((1, 0, 0), 90 * f), (.0225, .0815, f * .0082)))
    r = by((-.055, .0168), (-.03, .0190), (0, .0205), (.03, .0192), (.072, .0166)); bow = by((-.075, .0062), (-.03, .0008), (0, 0), (.08, .0012)); sway = lambda q: q.moved(lambda p: p + np.c_[bow(p[:, 1]), 0 * p[:, 1], 0 * p[:, 1]])
    vert = lambda t, y, q: q * (1 + .055 * np.cos(np.clip((y + .055) / .0126, 0, 10.1) * TAU)) * (1 + .05 * np.exp(-((np.angle(np.exp(1j * (t - pi)))) / .30) ** 2)); yy = np.linspace(-.055, .0725, 150); w.add(sway(lathe(np.c_[[float(r(v)) - .0008 for v in yy], yy], 'bone', n=44, sz=.84, lobes=vert, crease=70, weight=1.15, name='grip')).outward())
    w.add(sway(cord_wrap(.0560, .0720, lambda v: r(v) + .0002, 'cord', d=.0030, sz=.86, n=36)), sway(cord_wrap(-.0560, -.0440, lambda v: r(v) + .0004, 'cord', d=.0030, sz=.86, n=36)))
    p = spline([(.0040, -.0520, 0), (.0050, -.0600, 0), (.0085, -.0700, 0), (.0160, -.0765, 0), (.0250, -.0750, 0)], 40); w.add(tube(p, pw(np.linspace(0, 1, 40), (0, .0172), (.2, .0166), (.45, .0120), (.75, .0062), (1, .0010)), 'iron', n=18, flat=.86, cap=(.002, .001), name='pommel'))
