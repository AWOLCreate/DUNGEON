"""Axes. Edge toward -X, as they are carried."""
from arms.kit import *
AXE = st.steel(tone=.60, rough=.38, scale=.45, hammer=9e-5, rust=.16, pits=.5, edge=.0135, grind=(900, 90, 900))


@arm('IronBattleaxe', {'bit': st.steel(tone=.50, rough=.40, scale=.45, hammer=9e-5, rust=.12, pits=.5, edge=.0165, grind=(90, 900, 90), art=cut(Mark(guild, (-.105, .842), .0115))), 'iron': IRON, 'wood': ASH, 'leather': BROWN, 'cord': st.cord('5a4a34')}, near=(.62, 1.03), far=(-.34, .10))
def battleaxe(w):
    """The guild's war axe: one broad crescent bit cut away under a hooked heel, a square hammer poll behind, straps riveted down the haft."""
    w.add(axe([(-.018, .775), (-.018, .835), (-.018, .895)], [(-.205, .640), (-.262, .745), (-.280, .850), (-.262, .945), (-.215, 1.012)], [(-.018, .775), (-.080, .780), (-.140, .745), (-.180, .690), (-.205, .640)], [(-.018, .895), (-.080, .900), (-.140, .930), (-.185, .975), (-.215, 1.012)], (.0230, .0042), 'bit', bevel=.017, cheek=2.0))
    w.add(eye(.758, .912, .0420, .0345, 'iron', bulge=.0012), eye(.744, .762, .0385, .0320, 'iron', soft=.003), eye(.908, .924, .0385, .0320, 'iron', soft=.003))
    w.add(block([(.028, .835, 0), (.050, .835, 0), (.066, .835, 0), (.082, .835, 0), (.096, .835, 0)], [(.040, .024), (.030, .0190), (.028, .0185), (.034, .0230), (.036, .0245)], 'iron', p=5))
    r = by((-.33, .0375), (-.29, .0350), (-.18, .0352), (0, .0335), (.20, .0325), (.40, .0295), (.74, .0290), (.95, .0285)); w.add(haft(-.315, .955, r, 'wood', sz=.88, seed=3, under=[(-.258, -.112)])); w.add(*langets(.560, .760, .0268, .0115, 'iron', rivets=(.590, .650, .715), r=.032)); w.add(rivet((0, .835, .0340), (0, 0, 1), .0078, .0042, 'iron', n=16), rivet((0, .835, -.0340), (0, 0, -1), .0078, .0042, 'iron', n=16))
    w.add(strap_wrap(-.250, -.120, lambda v: r(v) + .0004, 'leather', pitch=.0230, lift=.0015, sz=.88, n=44)); w.add(cord_wrap(-.262, -.247, lambda v: r(v) + .0004, 'cord', d=.0050, sz=.88, n=44), cord_wrap(-.123, -.108, lambda v: r(v) + .0004, 'cord', d=.0050, sz=.88, n=44))
    w.add(eye(-.330, -.285, (.0395, .0385), (.0350, .0340), 'iron', p=2.2, soft=.005)); w.add(place(lathe(round_corners([(0, .014), (.020, .012), (.030, .004), (.031, 0), (0, 0)], [0, .004, .003, 0, 0]), 'iron', n=36, sz=.88), rot((1, 0, 0), 180), (0, -.329, 0))); w.add(place(lathe(round_corners([(0, .010), (.016, .009), (.024, .002), (.025, 0), (0, 0)], [0, .003, .003, 0, 0]), 'iron', n=32, sz=.88, name='wedge'), None, (0, .953, 0)))


@arm('IronGreataxe', {'bit': st.steel(tone=.40, rough=.44, scale=.50, hammer=1.5e-4, rust=.16, pits=.65, edge=.0205, grind=(80, 700, 80), art=cut(Mark(guild, (-.120, .985), .0130), Mark(guild, (.115, .985), .0130))), 'iron': BLACK, 'wood': st.wood('oak', worn=.6), 'leather': DARKL, 'rope': st.cord('6a583c', '20170d', twist=700)}, near=(.74, 1.20), far=(-.46, .06))
def greataxe(w):
    """All weight: two unequal crescents on a bolted iron barrel, the forward one larger and notched by use, a spear-point above and a haft like a fence post."""
    B = [(-.225, .790), (-.290, .880), (-.312, .985), (-.292, 1.085), (-.235, 1.165)]; w.add(axe([(-.030, .910), (-.030, .985), (-.030, 1.060)], B, [(-.030, .910), (-.095, .905), (-.155, .880), (-.200, .840), (-.225, .790)], [(-.030, 1.060), (-.095, 1.066), (-.155, 1.090), (-.205, 1.130), (-.235, 1.165)], (.0290, .0058), 'bit', bevel=.021, cheek=2.0, soft=.008))
    w.add(axe([(.030, .920), (.030, .985), (.030, 1.050)], [(.205, .835), (.262, .905), (.282, .990), (.262, 1.070), (.215, 1.130)], [(.030, .920), (.090, .920), (.140, .905), (.180, .875), (.205, .835)], [(.030, 1.050), (.090, 1.052), (.140, 1.070), (.185, 1.100), (.215, 1.130)], (.0290, .0058), 'bit', bevel=.021, cheek=2.0, soft=.008, name='bit2'))
    w.add(eye(.885, 1.085, .0520, .0440, 'iron', bulge=.002, soft=.006), eye(.862, .892, .0475, .0410, 'iron', soft=.004), eye(1.078, 1.104, .0475, .0410, 'iron', soft=.004))
    for f in (1, -1):
        for yy in (.925, 1.045): w.add(place(facet_pommel(round_corners([(0, .0095), (.0105, .0090), (.0130, .0050), (.0132, -.004), (0, -.004)], [0, .001, .0015, 0, 0], 3), 6, 'iron', n=4, turn=yy * 7, name='bolt'), rot((1, 0, 0), 90 * f), (0, yy, f * .0445)))
    y = np.linspace(1.095, 1.191, 30); hw = pw(y, (1.095, .0200), (1.112, .0175), (1.135, .0205), (1.165, .0120), (1.186, .0022), (1.191, 0)); w.add(blade(y, -hw, hw, pw(y, (1.095, .0260), (1.14, .0180), (1.18, .0060), (1.191, .001)), 'bit', body='diamond', bevel=.005, name='spike'))
    r = by((-.45, .0420), (-.40, .0410), (-.20, .0405), (-.10, .0365), (0, .0355), (.16, .0355), (.45, .0345), (.86, .0365), (1.09, .036)); w.add(haft(-.435, 1.090, r, 'wood', sz=.90, seed=8, knots=4, under=[(-.354, -.086)])); w.add(*langets(.560, .870, .0340, .0150, 'iron', rivets=(.595, .660, .740, .820), r=.040, th=.0022, rr=.0058))
    w.add(strap_wrap(-.330, -.110, lambda v: r(v) + .0004, 'leather', pitch=.0280, lift=.0018, sz=.90, n=46), cord_wrap(-.110, -.082, lambda v: r(v) + .0006, 'rope', d=.0070, sz=.90, n=44), cord_wrap(-.358, -.330, lambda v: r(v) + .0006, 'rope', d=.0070, sz=.90, n=44))
    for yy in (.300, .470): w.add(eye(yy - .014, yy + .014, float(r(yy)) + .0022, float(r(yy)) * .90 + .0022, 'iron', p=2.1, soft=.003, name='band'))
    w.add(eye(-.445, -.385, (.0470, .0445), (.0425, .0400), 'iron', p=2.2, soft=.006)); w.add(place(pyramid((0, 0, 0), (0, -1, 0), .034, .034, 'iron', up=(1, 0, 0), flat=.2), None, (0, -.440, 0)))


def knots(line):
    for k in range(3):
        c = -.62 + k * .62; t = np.linspace(0, TAU, 40); line(np.c_[.55 * np.sin(t), c + .42 * np.sin(2 * t) * .8], .085, True)
    line([(-.86, -1.0), (-.86, 1.0)], .06); line([(.86, -1.0), (.86, 1.0)], .06)


@arm('Battleaxe', {'bit': st.steel(tone=.58, rough=.33, scale=.38, hammer=4e-5, rust=.05, pits=.3, edge=.0145, grind=(90, 1000, 90), art=inlay(Mark(knots, (-.078, .903), .027, 0, 1.15, w=.06), colour='c8c2b4', deep=1.2e-4)), 'iron': st.steel(tone=.42, hue='b0aeaa', rough=.38, scale=.7, rust=.08, pits=.3, edge=0), 'wood': st.wood('walnut', worn=.7), 'silver': st.gilt('silver'), 'leather': st.leather('4a3222', '170d07', '84603e'), 'bone': st.bone(polish=.6)}, near=(.66, 1.04), far=(-.29, .10))
def bearded(w):
    """A raider's long axe: thin, wide-bearded bit that hooks shields, silver knotwork let into the cheek, a long dark haft with a carved bone foot."""
    w.add(axe([(-.012, .872), (-.012, .905), (-.012, .942)], [(-.226, .655), (-.254, .765), (-.266, .880), (-.260, .968), (-.238, 1.024)], [(-.012, .872), (-.050, .882), (-.096, .872), (-.138, .815), (-.164, .725), (-.190, .668), (-.226, .655)], [(-.012, .942), (-.070, .944), (-.130, .966), (-.190, .990), (-.236, 1.021)], (.0180, .0030), 'bit', bevel=.015, cheek=2.4, soft=.004, m=56, k=30))
    w.add(eye(.842, .968, .0330, .0290, 'iron', bulge=.0012, soft=.004)); q_ = spline([(.018, .908, 0), (.042, .912, 0), (.072, .906, 0), (.102, .884, 0), (.122, .850, 0)], 44); s_ = np.linspace(0, 1, 44); h_ = np.stack([pw(s_, (0, .0290), (.12, .0205), (.22, .0165), (.30, .0190), (.38, .0150), (.8, .0066), (1, .0010)), pw(s_, (0, .0205), (.12, .0150), (.22, .0120), (.30, .0145), (.38, .0110), (.8, .0048), (1, .0010))], 1); w.add(sweep(q_, ring(32, 1, 1, 1.45)[None] * h_[:, None], 'iron', up=(0, 0, 1.), cap=(.001, .0008), name='fluke', crease=26))
    w.add(*[eye(yy - .0062, yy + .0062, .0352, .0312, 'silver', bulge=.0008, soft=.0026, name='band') for yy in (.8455, .9645)])
    r = by((-.28, .0330), (-.24, .0300), (-.14, .0315), (-.05, .0265), (0, .0250), (.10, .0252), (.50, .0240), (.80, .0235), (.99, .0230)); bend = lambda q: q.moved(lambda p: p + np.c_[-.010 * np.sin(np.clip((p[:, 1] - .05) / .75, 0, 1) * pi) ** 2, 0 * p[:, 1], 0 * p[:, 1]])
    w.add(bend(haft(-.255, .995, r, 'wood', sz=.90, seed=14, knots=1, under=[(-.215, -.075)])).outward()); w.add(strap_wrap(-.215, -.075, lambda v: r(v) + .0004, 'leather', pitch=.0165, lift=.0012, sz=.90, n=42)); w.add(*rope_ring(-.0745, .0290, .0262, .0016, 'silver', turns=15, n=90), *rope_ring(-.2165, .0320, .0288, .0016, 'silver', turns=16, n=90))
    w.add(eye(.770, .836, .0268, .0245, 'silver', p=2.1, soft=.002, name='band')); yy = np.linspace(-.298, -.232, 46); w.add(lathe(np.c_[pw(yy, (-.298, .004), (-.294, .0180), (-.282, .0300), (-.268, .0345), (-.254, .0322), (-.240, .0330), (-.232, .0320)), yy], 'bone', n=60, sz=.90, crease=60, lobes=lambda t, y, q: q * (1 + .045 * np.cos(6 * t + (y + .27) * 90) * np.exp(-((y + .268) / .014) ** 2)), name='foot'))
    for f in (1, -1): w.add(rivet((-.004, .905, f * .0285), (0, 0, f), .0060, .0030, 'silver', n=16))
    # a bound tail of cord where the leather ends
    w.add(place(lathe(round_corners([(0, .012), (.012, .010), (.0225, .002), (.023, 0), (0, 0)], [0, .003, .003, 0, 0]), 'iron', n=30, sz=.9, name='wedge'), None, (0, .993, 0)))
