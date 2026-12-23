"""Daggers: the guild's pair, the single dirk, and the Twin Fangs."""
from arms.kit import *


@arm('IronDagger', {'steel': blade_steel(stamp(0, .118, .0056), rough=.28), 'iron': IRON, 'leather': BROWN, 'brass': BRASS}, size=1024)
def dagger(w):
    """The guild's pair of parrying daggers: long leaf blades as wide as two fingers, up-swept cross with ball tips, wrapped grip. Light, and quick to turn over."""
    y = rows(.082, .480, 130, tip=.3); half = 1.5 * pw(y, (.082, .0125), (.134, .0110), (.185, .0107), (.268, .0136), (.327, .0126), (.413, .0066), (.467, .0014), (.480, 0)); w.add(blade(y, -half, half, 1.3 * pw(y, (.082, .0060), (.28, .0046), (.41, .0034), (.480, .0008)), 'steel', bevel=.0052, body='diamond', fullers=[(.5, .0044 * ease(y, .275, .205) ** .6, .0014 * ease(y, .275, .205))], dull=ease(y, .140, .112), seed=5))
    w.add(quillons((0, .0800, 0), [(0, 0, 0, .0078, .0118), (.015, 0, 0, .0072, .0106), (.026, .0004, 0, .0050, .0068), (.044, .0046, 0, .0041, .0049), (.0555, .0108, 0, .0043, .0047), (.0598, .0142, 0, .0070, .0070), (.0628, .0168, 0, .0050, .0050)], 'iron', n=70, p=2.3))
    r = by((-.083, .0136), (-.045, .0162), (0, .0168), (.035, .0156), (.073, .0136)); w.add(strap_wrap(-.081, .072, r, 'leather', pitch=.0096, lift=.0008, sz=.88, n=36)); w.add(collar(-.0855, -.0795, .0149, .0131, 'brass', lip=.0010), collar(.0690, .0745, .0149, .0131, 'brass', lip=.0010))
    w.add(facet_pommel(round_corners([(0, -.1070), (.0085, -.1064), (.0145, -.1015), (.0152, -.0950), (.0112, -.0872), (.0110, -.0845), (0, -.0840)], [0, .001, .0014, .0014, .001, 0, 0], 3), 8, 'iron', turn=pi / 8, sz=.88)); w.add(rivet((0, -.1067, 0), (0, -1, 0), .0044, .0021, 'iron', n=10))


@arm('IronDirk', {'steel': blade_steel(stamp(.001, .122, .0054), rough=.27), 'iron': IRON, 'wood': st.wood('bog', worn=.4), 'brass': BRASS}, size=1024)
def dirk(w):
    """One dagger, made to go through mail: a stiff single-edged spike with a thick back, held between two iron discs on a carved bog-oak grip."""
    y = rows(.083, .470, 130, tip=.2); full = 1.42 * pw(y, (.083, .0225), (.193, .0194), (.357, .0124), (.439, .0056), (.462, .0014), (.470, 0)); mid = .0005 - .0030 * ease(y, .09, .470); w.add(blade(y, mid - full * .5, mid + full * .5, 1.28 * pw(y, (.083, .0074), (.32, .0058), (.44, .0034), (.470, .0008)), 'steel', bevel=.0070, single=True, fullers=[(.26, .0032 * ease(y, .33, .26) ** .6, .0015 * ease(y, .33, .26))], dull=ease(y, .112, .092), seed=15, spine_curve=.0))
    disc = lambda y0, y1, r, name: lathe(round_corners([(0, y0), (r * .55, y0), (r * .62, y0 + .0003), (r * .90, y0 + .0002), (r, y0 + .0012), (r, y1 - .0012), (r * .90, y1 - .0002), (r * .62, y1 - .0003), (r * .55, y1), (0, y1)], [0, .0005, .0006, .0008, .0008, .0008, .0008, .0006, .0005, 0], 3), 'iron', n=96, lobes=lambda t, y, q: q * (1 - .030 * np.exp(-((((t * 8 / TAU) % 1) - .5) / .07) ** 2) * (q > r * .85)), name=name, crease=24); w.add(disc(.0765, .0835, .0270, 'guard'), disc(-.0905, -.0825, .0245, 'pommel'))
    w.add(lathe(round_corners([(0, -.0950), (.0052, -.0948), (.0090, -.0922), (.0097, -.0900), (0, -.0900)], [0, .001, .001, 0, 0]), 'brass', n=20, name='cap'))
    r = by((-.083, .0158), (-.055, .0148), (-.022, .0162), (0, .0170), (.020, .0162), (.050, .0144), (.077, .0156)); carve = lambda t, y, q: q * (1 - .055 * np.abs(np.sin(3 * (t + y * 62))) ** 6 - .055 * np.abs(np.sin(3 * (t - y * 62))) ** 6) * (1 + 0 * y); yy = np.linspace(-.083, .0770, 170); w.add(lathe(np.c_[[float(r(v)) for v in yy], yy], 'wood', n=72, lobes=carve, crease=60, weight=1.2, name='grip'))
    w.add(collar(-.0835, -.0780, .0164, .0164, 'brass', lip=.0009), collar(.0720, .0770, .0162, .0162, 'brass', lip=.0009))


def scale_marks(d):
    P = d['P']; a, b, u = cells(P * st.S(1, .62, 1), 420, .35); k = step((b - a) * 420, .16, .02) * step(P[:, 1], .100, .115) * step(P[:, 1], .310, .230) * step(d['ea'], .004, .007); return k * .8, -1.3e-4 * k, lin('17120e'), .3, .7


@arm('Dagger', {'steel': blade_steel(scale_marks, tone=.80, rough=.26, hue='c4c8c6', rust=.05), 'bone': st.bone('cfc09c', '45331c', polish=.6), 'iron': st.steel(tone=.28, hue='aeb0ac', dark='131412', rough=.42, scale=.7, rust=.05, pits=.3, edge=0), 'cord': st.cord('2f3a2c', '0c100a'), 'eye': st.gem('b8c23a', '1c2006', light='c8d83a', power=.35)}, size=1024)
def fangs(w):
    """Twin Fangs: a matched pair shaped as a serpent's teeth. Deep-rooted blades sweep to a needle, scale-etched near the gum, held in jaws of dark iron over carved bone."""
    y = rows(.083, .530, 150, tip=.22); u = (y - .083) / .447; full = 1.18 * pw(u, (0, .0400), (.10, .0350), (.30, .0290), (.55, .0225), (.78, .0135), (.93, .0048), (.985, .0010), (1, 0)); mid = .0030 + 1.4 * (.0210 * np.sin(np.clip(u, 0, 1) * pi * .62) ** 1.3 - .0420 * u ** 2.0); w.add(blade(y, mid - full * .5, mid + full * .5, 1.12 * pw(y, (.083, .0086), (.27, .0066), (.45, .0042), (.53, .0008)), 'steel', bevel=.0048, body='hollow', fullers=[(.40, .0042 * ease(y, .34, .25) ** .6, .0019 * ease(y, .34, .25))], dull=ease(y, .118, .098), seed=25))
    # the jaw: a cross whose forward arm is a lower fang and rear arm a curled horn
    w.add(quillons((0, .0800, 0), ([(0, 0, 0, .0085, .0135), (.014, .0002, 0, .0078, .0120), (.024, .0016, 0, .0062, .0080), (.036, .0010, 0, .0050, .0058), (.0480, -.0014, 0, .0038, .0044), (.0560, -.0066, 0, .0024, .0028), (.0605, -.0130, 0, .0012, .0014)], [(0, 0, 0, .0085, .0135), (.014, .0002, 0, .0078, .0120), (.026, .0018, 0, .0064, .0080), (.040, .0080, 0, .0052, .0058), (.0510, .0200, 0, .0036, .0040), (.0565, .0350, 0, .0020, .0022), (.0570, .0450, 0, .0008, .0009)]), 'iron', n=96, p=2.3))
    for f in (1, -1):
        for x, h, l in ((-.012, .0060, .030), (.004, .0066, .040), (.0185, .0056, .032)): w.add(tube(spline([(x, .078, f * .0110), (x + .0010, .087, f * .0098), (x + .003, .080 + l * .62, f * .0062), (x + .0055, .080 + l, f * .0046)], 20), np.linspace(.0040, .0006, 20), 'iron', n=8, name='tooth'))
        w.add(place(lathe(round_corners([(0, .0042), (.0030, .0034), (.0042, .0010), (.0044, -.001), (0, -.001)], [0, .001, .001, 0, 0], 4), 'eye', n=16, sx=.55, name='eye'), rot((1, 0, 0), 90 * f), (.0225, .0815, f * .0082)))
    r = by((-.084, .0186), (-.045, .0200), (0, .0206), (.03, .0200), (.072, .0190)); bow = by((-.104, .0030), (-.050, .0004), (0, 0), (.08, .0012)); sway = lambda q: q.moved(lambda p: p + np.c_[bow(p[:, 1]), 0 * p[:, 1], 0 * p[:, 1]])
    vert = lambda t, y, q: q * (1 + .055 * np.cos(np.clip((y + .084) / .0129, 0, 12.1) * TAU)) * (1 + .05 * np.exp(-((np.angle(np.exp(1j * (t - pi)))) / .30) ** 2)); yy = np.linspace(-.084, .0725, 180); w.add(sway(lathe(np.c_[[float(r(v)) - .0008 for v in yy], yy], 'bone', n=44, sz=.84, lobes=vert, crease=70, weight=1.15, name='grip')).outward())
    w.add(sway(cord_wrap(.0560, .0720, lambda v: r(v) + .0002, 'cord', d=.0030, sz=.86, n=36)), sway(cord_wrap(-.0850, -.0730, lambda v: r(v) + .0004, 'cord', d=.0030, sz=.86, n=36)))
    p = spline([(.0040, -.0520, 0), (.0050, -.0600, 0), (.0085, -.0700, 0), (.0160, -.0765, 0), (.0250, -.0750, 0)], 40); w.add(low(tube(p, pw(np.linspace(0, 1, 40), (0, .0190), (.2, .0184), (.45, .0132), (.75, .0066), (1, .0010)), 'iron', n=18, flat=.86, cap=(.002, .001), name='pommel'), .029))
