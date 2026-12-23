"""The three pickaxes. Point toward +X."""
from arms.kit import *


def head(w, y, reach, drop, size, mat, chisel=True, tip=None, sag=1.7, seg=54, flare=1.25):
    """One forged bar, bowed: a point on +X, a flat chisel (or nothing) on -X."""
    for s in ((1, -1) if chisel else (1,)):
        t = np.linspace(0, 1, seg); x = s * (.012 + (reach - .012) * t); yy = y - drop * t ** sag; q = np.c_[x, yy, 0 * t]
        h = pw(t, (0, 1.), (.10, .86), (.5, .66), (.85, .34), (1, .06 if s > 0 else .20)) * size[0]; d = (pw(t, (0, 1.), (.10, .86), (.5, .66), (.85, .34), (1, .08)) if s > 0 else pw(t, (0, 1.), (.12, .84), (.5, .80), (.85, .84 * flare), (1, flare))) * size[1]
        T, S_, U = frames(q, (0, 0, 1.)); u = ring(36, 1, 1, 3.2, turn=pi / 36) if s < 0 else ring(36, 1, 1, 2.2, turn=pi / 36); P = q[:, None] + S_[:, None] * (u[None, :, :1] * h[:, None, None]) + U[:, None] * (u[None, :, 1:] * d[:, None, None]); w.add(Part(ends(P, (.0, .0012)), mat, name='arm', crease=34, attr=None).outward())


@arm('PickBasic', {'iron': st.steel(tone=.46, hue='b8b0a6', dark='1d1a18', rough=.48, scale=.85, hammer=1.6e-4, rust=.34, pits=.7, edge=0), 'worn': st.steel(tone=.80, rough=.30, scale=.4, rust=.05, pits=.4, edge=0), 'wood': ASH, 'leather': TAN}, near=(.56, .78), far=(-.17, .12))
def pick_basic(w):
    """A miner's own tool: bowed iron head with a point and a chisel end, eye wedged onto an ash haft swelling at the foot."""
    head(w, .612, .276, .060, (.0215, .0175), 'iron'); w.add(eye(.574, .642, .0320, .0270, 'iron', soft=.004, bulge=.001), eye(.560, .578, .0275, .0240, 'iron', soft=.003)); lift(w, 0, .120)      # .12 above its own measures
    r = by((-.155, .0265), (-.13, .0250), (-.09, .0212), (0, .0208), (.10, .0200), (.50, .0195), (.67, .0215), (.77, .0225)); w.add(haft(-.150, .770, r, 'wood', sz=.88, seed=23, knots=3, wander=.0016, under=[(-.072, .064)])); w.add(strap_wrap(-.070, .062, lambda v: r(v) + .0002, 'leather', pitch=.0220, lift=.0013, sz=.88, n=36)); w.add(block([(0, .760, 0), (0, .776, 0)], [(.0170, .0032), (.0155, .0026)], 'iron', p=5, soft=.001, name='wedge'))
    for yy in (-.074, .066): w.add(rings(yy, float(r(yy)) + .0016, .0020, 'leather', sz=.88, n=36, m=7))
    w.add(eye(-.160, -.138, (.0278, .0268), (.0248, .0240), 'iron', p=2.2, soft=.003))


@arm('PickReinforced', {'steel': st.steel(tone=.62, hue='bcc0c4', dark='1b1c1e', rough=.34, scale=.62, hammer=8e-5, rust=.05, pits=.3, edge=0), 'brass': st.gilt('brass', tarnish=.6), 'wood': st.wood('walnut', worn=.6), 'leather': OXBLOOD}, near=(.50, .77), far=(-.19, .13))
def pick_reinforced(w):
    """Steel for hard seams: a heavier ridged head with a diamond point, side cheeks, and long brass langets bolted down a walnut haft."""
    head(w, .708, .318, .072, (.0265, .0200), 'steel', flare=2.7); w.add(eye(.664, .744, .0370, .0310, 'steel', soft=.004, bulge=.001), collar(.648, .666, .0300, .0265, 'brass', lip=.0020), collar(.742, .756, .0300, .0265, 'brass', lip=.0018))
    for s in (1, -1): w.add(eye(.690, .728, (.0130, .0130), (.0245, .0245), 'brass', p=3.6, soft=.003, cx=s * .072, name='shackle'))
    for f in (1, -1): w.add(place(facet_pommel(round_corners([(0, .0070), (.0088, .0066), (.0108, .0036), (.0110, -.003), (0, -.003)], [0, .001, .001, 0, 0], 3), 6, 'brass', n=4, name='bolt'), rot((1, 0, 0), 90 * f), (0, .705, f * .0310)))
    r = by((-.175, .0285), (-.14, .0265), (-.095, .0232), (0, .0220), (.10, .0212), (.45, .0205), (.62, .0235), (.76, .0235)); w.add(haft(-.165, .757, r, 'wood', sz=.88, seed=29, knots=1, under=[(-.080, .072)])); w.add(*langets(.420, .655, .0206, .0100, 'brass', rivets=(.445, .520, .600), r=.024, th=.0018, rmat='steel')); w.add(eye(.404, .424, .0236, .0212, 'brass', p=2.1, soft=.002, name='band'))
    w.add(strap_wrap(-.080, .072, ribs(r, (-.035, .025), .0012, .005), 'leather', pitch=.0190, lift=.0012, sz=.88, n=38)); w.add(collar(.068, .080, .0232, .0206, 'brass'), collar(-.090, -.078, .0248, .0220, 'brass')); w.add(eye(-.180, -.145, (.0300, .0290), (.0268, .0258), 'brass', p=2.2, soft=.004)); w.add(pyramid((0, .757, 0), (0, 1, 0), .017, .014, 'steel', up=(1, 0, 0), flat=.4))


def vein(d):
    """Threads of the crystal grown into the steel, thickest beside the core and dying out along the arms."""
    P = d['P']; q = np.abs(P[:, 0]); n = np.abs(fbm(P * st.S(.55, 1.2, 1.2) + 4, 42, 4, .5)); k = step(n, .040 * step(q, .26, .03) + .004, .002) * step(q, .22, .06); return k, -1.0e-4 * k, mix(lin('2f7f92'), lin('a6eef8'), step(n, .02, .0)), .1, .18


@arm('PickAdvanced', {'hollow': st.steel(tone=.34, hue='a4b4c0', dark='10151a', rough=.30, scale=.6, hammer=5e-5, rust=.0, pits=.2, edge=0, blue=.18, art=vein), 'bright': st.steel(tone=.80, hue='cfd8de', rough=.22, scale=.35, rust=0, pits=.1, edge=0), 'crystal': st.gem('62c8e6', '0a2a3a', light='4fc4ea', power=1.3), 'wood': st.wood('ebony', worn=.4), 'silver': st.gilt('silver', tarnish=.6), 'leather': st.leather('28323a', '0a0e12', '5a6a76')}, near=(.58, .86), far=(-.21, .15))
def pick_advanced(w):
    """Rare. Hollowsteel hammer and spike clamped about a crystal core that hums when stone is near: the only tool here that breaks deep rock."""
    y0 = .780; w.add(block([(-.030, y0, 0), (-.052, y0, 0), (-.066, y0, 0), (-.082, y0, 0), (-.112, y0, 0), (-.135, y0, 0), (-.142, y0, 0)], [(.030, .026), (.0215, .0200), (.0215, .0200), (.0340, .0310), (.0390, .0355), (.0390, .0355), (.0370, .0335)], 'hollow', p=5., soft=.003, name='hammer')); w.add(block([(-.1430, y0, 0), (-.1500, y0, 0)], [(.0340, .0305), (.0335, .0300)], 'bright', p=5, soft=.004, name='face'))
    t = np.linspace(0, 1, 60); q = np.c_[.030 + .308 * t, y0 - .078 * t ** 1.8, 0 * t]; h = pw(t, (0, .0290), (.10, .0225), (.5, .0165), (.85, .0070), (1, .0010)); d = pw(t, (0, .0250), (.10, .0190), (.5, .0125), (.85, .0055), (1, .0010)); u = ring(36, 1, 1, 1.35); T, S_, U = frames(q); w.add(Part(ends(q[:, None] + S_[:, None] * (u[None, :, :1] * h[:, None, None]) + U[:, None] * (u[None, :, 1:] * d[:, None, None]), (0, .0008)), 'hollow', name='spike', crease=26).outward())
    # crystal held between two forked cheeks
    w.add(facet_pommel([(0, y0 - .048), (.0120, y0 - .044), (.0285, y0 - .018), (.0285, y0 + .018), (.0130, y0 + .045), (0, y0 + .052)], 6, 'crystal', n=4, crease=10, name='core', turn=.26))
    for f in (1, -1):
        for s in (1, -1): w.add(tube(spline([(s * .034, y0 - .056, f * .010), (s * .0300, y0 - .034, f * .0270), (s * .0240, y0, f * .0325), (s * .0300, y0 + .034, f * .0270), (s * .026, y0 + .054, f * .010)], 30), .0052, 'hollow', n=10, p=3, name='cheek'))
    w.add(eye(y0 - .078, y0 - .046, (.0330, .0400), (.0300, .0330), 'hollow', soft=.004, p=3.), collar(y0 - .092, y0 - .076, .0325, .0295, 'silver', lip=.0018)); w.add(lathe(round_corners([(0, y0 + .066), (.0090, y0 + .064), (.0200, y0 + .058), (.0330, y0 + .050), (.0330, y0 + .043), (.0200, y0 + .038), (0, y0 + .038)], [0, .002, .003, .003, .002, .001, 0], 4), 'hollow', n=40, name='cap', sz=.85))
    for s in (-1, 1): w.add(eye(y0 - .024, y0 + .024, .0050, .0235, 'silver', p=2.3, soft=.002, cx=s * .0530, name='shackle'))
    r = by((-.195, .0300), (-.15, .0285), (-.10, .0250), (0, .0240), (.10, .0228), (.45, .0220), (.66, .0275), (.73, .028)); w.add(haft(-.185, .720, r, 'wood', sz=.90, seed=37, knots=0, facets=8, n=48, under=[(-.086, .081)])); w.add(*langets(.440, .700, .0240, .0095, 'hollow', rivets=(.465, .545, .630), r=.026, th=.0018, rmat='silver')); w.add(tube(spiral(.150, .420, 2.5, lambda v: r(v) + .0004, sz=.90, per=44), .0011, 'silver', n=5, name='wire')); [w.add(collar(a - .007, a + .007, .0250, .0228, 'silver')) for a in (.150, .425)]
    w.add(strap_wrap(-.085, .080, ribs(r, (-.04, .03), .0013, .005), 'leather', pitch=.0170, lift=.0012, sz=.90, n=40)); w.add(collar(.076, .088, .0254, .0230, 'silver'), collar(-.095, -.083, .0270, .0244, 'silver')); w.add(eye(-.198, -.158, (.0318, .0306), (.0290, .0278), 'hollow', p=2.4, soft=.004)); w.add(place(facet_pommel([(0, -.010), (.0090, -.006), (.0130, .002), (0, .003)], 6, 'crystal', n=3, crease=10, name='gem'), None, (0, -.199, 0)))
