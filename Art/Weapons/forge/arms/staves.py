"""Staves and the wand."""
from arms.kit import *
BLUE_STONE = st.gem('3f78c4', '0a1834', light='5aa2ff', power=.55)


@arm('ApprenticeStaff', {'wood': st.wood('ash', worn=.7), 'stone': st.gem('3a6cb0', '0b1730', light='4c94f0', power=.35), 'thong': st.leather('4a3320', '170d06', '7c5c3c'), 'iron': IRON, 'cord': st.cord('6e5a3c')}, near=(.80, 1.10), far=(-.88, -.55))
def apprentice(w):
    """A first staff, cut from the hedge: a forked ash limb with a rough blue stone wedged in the fork and lashed there by an unsure hand."""
    r = by((-.84, .0225), (-.4, .0245), (0, .0245), (.5, .0232), (.82, .0250), (.850, .0252), (.872, .0215), (.888, .0110)); w.add(haft(-.835, .888, r, 'wood', sz=.98, seed=81, knots=9, m=170, wander=.0030, n=32, under=[(-.080, .090), (.835, .880)]))
    w.add(root([(.0015, .835, 0), (.0105, .890, .001), (.018, .922, .002), (.036, .955, .004), (.043, 1.000, .002), (.030, 1.045, -.002), (.0190, 1.075, -.004)], .0195, .0060, 'wood', seed=4, n=20, name='fork'), root([(-.0015, .835, 0), (-.0110, .888, -.001), (-.020, .916, -.002), (-.038, .948, -.006), (-.0455, .985, -.004), (-.0400, 1.025, 0)], .0190, .0075, 'wood', seed=7, n=20, name='fork'), root([(-.004, .868, .008), (-.010, .905, .018), (-.010, .938, .027), (-.004, .965, .031), (.004, .990, .026)], .0095, .0035, 'wood', seed=9, n=12, name='twig'))
    w.add(Part(rough_ball((0, .985, 0), (.0300, .0420, .0270), 5), 'stone', name='stone', crease=26, tol=1.5).outward())
    for a, b in (((-.047, .975, .008), (.046, .985, .010)), ((-.044, 1.005, .008), (.045, .960, .010)), ((-.046, .962, .006), (.044, 1.010, .008))):
        for f in (1, -1): w.add(tube(spline([(a[0], a[1], f * a[2]), ((a[0] + b[0]) / 2, (a[1] + b[1]) / 2, f * .0300), (b[0], b[1], f * b[2])], 26), .0023, 'thong', n=8, name='thong'))
    for x, yy, rr in ((-.0435, .985, .0165), (.0435, .985, .0160)): w.add(*[torus((x, yy + k * .0052, 0), rr, .0026, 'thong', n=30, m=7) for k in (-1, 0, 1)])
    w.add(cord_wrap(.806, .850, lambda v: r(v) + .0008, 'cord', d=.0044, n=36)); w.add(strap_wrap(-.075, .085, lambda v: r(v) + .0002, 'thong', pitch=.0200, lift=.0012, n=40)); a = np.linspace(0, 1, 24); w.add(*[tube(np.c_[(.0278 - .0016 * a) * np.cos(b0 + .5 * np.sin(a * 2.2) * s_), .812 - l_ * a, (.0278 - .0016 * a) * np.sin(b0 + .5 * np.sin(a * 2.2) * s_)], .0020, 'cord', n=7, name='end') for b0, l_, s_ in ((1.25, .085, 1), (1.45, .062, -1))], *[ball((.0275 * cos(b_), y_, .0275 * sin(b_)), .0040, 'cord', n=12, m=8, name='knot') for b_, y_ in ((1.35, .816), (1.25 + .5 * sin(2.2), .727), (1.45 - .5 * sin(2.2), .750))])
    w.add(eye(-.860, -.812, (.0245, .0250), (.0240, .0245), 'iron', p=2.1, soft=.004))


def rough_ball(at, size, seed, n=40, m=26, chips=14):
    """A pebble knocked to flats."""
    t = np.linspace(0, pi, m); a = np.arange(n) / n * TAU; P = np.stack([np.sin(t)[:, None] * np.cos(a), -np.cos(t)[:, None] * np.ones(n), np.sin(t)[:, None] * np.sin(a)], 2); rs = np.random.default_rng(seed)
    for _ in range(chips): d = rs.normal(size=3); d /= np.linalg.norm(d); P = P - np.maximum(P @ d - rs.uniform(.72, .90), 0)[..., None] * d
    return P * np.array(size) + np.array(at)


@arm('Staff', {'wood': st.wood('oak', worn=.7), 'stone': BLUE_STONE, 'iron': st.steel(tone=.42, hue='b0b2b4', dark='191a1c', rough=.38, scale=.65, rust=.06, pits=.2, edge=0), 'leather': BLUE, 'brass': BRASS}, near=(1.12, 1.44), far=(-.54, -.16))
def crosier(w):
    """An academy staff: turned oak whose head is steamed into a crook, with a polished blue stone hung in the curl by an iron claw."""
    r = by((-.50, .0265), (-.2, .0280), (0, .0280), (.6, .0262), (1.10, .0240), (1.16, .0232)); w.add(haft(-.495, 1.165, r, 'wood', sz=.98, seed=83, knots=3, m=160, wander=.0010, n=32, under=[(-.100, .110)]))
    p = [(0, 1.150, 0), (.002, 1.215, 0), (.014, 1.290, 0), (.045, 1.355, 0), (.040, 1.405, 0), (-.005, 1.4150, 0), (-.046, 1.385, 0), (-.052, 1.330, 0), (-.022, 1.298, 0), (.0040, 1.305, 0)]; q = spline(p, 110); t = np.linspace(0, 1, 110); w.add(tube(q, pw(t, (0, .0230), (.3, .0205), (.6, .0155), (.85, .0100), (1, .0058)), 'wood', n=24, p=2.3, name='crook', cap=(.001, .003)))
    s = np.linspace(.18, .90, 14)
    for k in s: i = int(k * 109); d = q[i + 1] - q[i - 1]; rr = float(pw(k, (0, .0230), (.3, .0205), (.6, .0155), (.85, .0100), (1, .0058))); w.add(torus(q[i], rr + .0002, .0011, 'brass', turn=aim(d), n=26, m=6)) if int(k * 100) % 2 == 0 else None
    c = np.array((-.008, 1.352, 0)); w.add(ball(c, .0265, 'stone', n=36, m=22)); 
    for k in range(3): a = k * TAU / 3 + .5; w.add(tube(spline([c + (.002, .046, 0), c + (.020 * cos(a), .036, .020 * sin(a)), c + (.0275 * cos(a), .008, .0275 * sin(a)), c + (.0210 * cos(a), -.017, .0210 * sin(a))], 28), np.linspace(.0036, .0010, 28), 'iron', n=8, name='claw'))
    w.add(ball(c + (.002, .0440, 0), .0062, 'iron', n=16, m=10)); w.add(eye(1.120, 1.168, (.0265, .0262), (.0262, .0258), 'iron', p=2., soft=.004)); [w.add(rings(a, .0268, .0022, 'brass', n=40, m=7)) for a in (1.124, 1.164)]
    w.add(strap_wrap(-.095, .105, ribs(lambda v: r(v) + .0002, (-.045, .05), .0013, .005), 'leather', pitch=.0190, lift=.0012, n=40)); [w.add(collar(a - .006, a + .006, .0294, .0290, 'brass')) for a in (-.100, .110)]; [w.add(eye(a - .012, a + .012, float(r(a)) + .0016, float(r(a)) + .0014, 'iron', p=2., soft=.003, name='band')) for a in (.52, .86)]
    w.add(eye(-.520, -.462, (.0280, .0288), (.0276, .0284), 'iron', p=2.1, soft=.005))


@arm('OakheartStaff', {'wood': st.wood('oak', worn=.8), 'bark': st.wood('bog', worn=.3, grain=2.2), 'brass': st.gilt('brass', tarnish=.6, engrave=lambda d: ((k := step(np.abs(np.sin(np.arctan2(d['P'][:, 2], d['P'][:, 0]) * 7 + np.sin(d['P'][:, 1] * 420) * 1.6)), .22, .06)), -1.6e-4 * k)), 'heart': st.gem('d08a34', '3a1a08', light='ff9e38', power=.8), 'leaf': st.gilt('bronze', tarnish=.9), 'leather': GREEN}, near=(1.10, 1.44), far=(-.54, -.16))
def oakheart(w):
    """A journeyman's staff of seasoned oak: at its head the roots grew closed round a knot of amber heartwood, and brass was bound on where the wood would not hold."""
    r = by((-.50, .0310), (-.25, .0330), (-.10, .0315), (0, .0310), (.12, .0315), (.6, .0300), (1.0, .0285), (1.20, .0300)); w.add(haft(-.495, 1.190, r, 'wood', sz=.96, seed=87, knots=7, m=170, wander=.0026, n=34, under=[(-.105, .110)]))
    for k in range(6):
        a = k * TAU / 6 + .2; b = a + .9; c = a + 1.7; R = .046; w.add(root([(.022 * cos(a), 1.150, .022 * sin(a)), (.036 * cos(a + .2), 1.215, .036 * sin(a + .2)), (R * cos(b), 1.285, R * sin(b)), (.040 * cos(b + .5), 1.345, .040 * sin(b + .5)), (.018 * cos(c), 1.395, .018 * sin(c)), (.006 * cos(c + .6), 1.418, .006 * sin(c + .6))], .0135, .0046, 'bark', seed=20 + k, n=14, m=56, name='rootlet'))
    w.add(Part(rough_ball((0, 1.292, 0), (.0310, .0480, .0310), 11, n=40), 'heart', name='heart', crease=30, tol=1.5).outward())
    w.add(Part(rough_ball((0, 1.205, 0), (.0300, .0340, .0300), 3, n=36), 'bark', name='burl', crease=50, tol=1.5).outward())
    for k in range(6):      # bronze oak leaves, lobed, lying up against the roots
        a = k * TAU / 6 + .72; n = 17; m = 56; L = .092 if k % 2 else .074; v = np.linspace(0, 1, m); u = np.linspace(-1, 1, n); hw = .0235 * (np.sin(np.clip(v ** .85 * .97 + .03, 0, 1) * pi) ** .75) * (.84 + .16 * np.cos((v - .10) * TAU * 3.4)) * np.where(v < .16, .30 + .70 * v / .16, 1) + .0006; X = hw[:, None] * u; rise = (.0345 + .0085 * np.sin(v * 1.9) + .0040 * v ** 4)[:, None]; vein = .0012 * np.exp(-(np.abs(X) / .0013) ** 2) + .00060 * np.cos((v[:, None] * L + np.abs(X) * .9) * 620) * np.clip(np.abs(u) * 2, 0, 1); Zc = rise - np.abs(X) ** 2 * 9.; h = .0010 * np.sqrt(np.clip(1 - np.abs(u) ** 8, 0, 1)) + .00015; Y = 1.086 + L * v[:, None] + .0032 * np.abs(u) * np.sin(v * TAU * 3.6)[:, None] * 0; F = np.stack([X, Y + 0 * X, Zc + h + vein * (np.abs(u) < .97)], 2); K = np.stack([X, Y + 0 * X, Zc - h], 2); Q = np.concatenate([F, K[:, ::-1]], 1); c, s = cos(a), sin(a); w.add(Part(ends(np.stack([Q[..., 0] * -s + Q[..., 2] * c, Q[..., 1], Q[..., 0] * c + Q[..., 2] * s], 2), (.0003, .0003)), 'leaf', name='leaf', crease=60).outward())
    for a, h in ((1.072, .016), (.780, .020), (.420, .016), (-.300, .018)): w.add(eye(a - h, a + h, float(r(a)) + .0020, float(r(a)) * .96 + .0020, 'brass', p=2., soft=.003, name='band')); [w.add(rings(a + q, float(r(a)) + .0030, .0017, 'brass', sz=.97, n=44, m=6)) for q in (-h, h)]
    w.add(strap_wrap(-.100, .105, lambda v: r(v) + .0004, 'leather', pitch=.0220, lift=.0014, sz=.97, n=40)); [w.add(collar(a - .007, a + .007, .0334, .0322, 'brass')) for a in (-.105, .110)]; w.add(eye(-.520, -.455, (.0330, .0345), (.0318, .0332), 'brass', p=2.1, soft=.006), ball((0, -.512, 0), .022, 'brass', sy=.5, n=28, m=12))


@arm('ArchmageStaff', {'wood': st.wood('ebony', worn=.5), 'brass': st.gilt('brass', tarnish=.45), 'grad': st.gilt('gold', tarnish=.6, engrave=lambda d: ((k := step(np.abs(np.sin(d['a'] * 700)), .20, .06) * step(np.abs(np.sin(d['b'] * 120)), .9, .2)), -1.4e-4 * k)), 'crystal': st.gem('8f6fe0', '180c34', light='9a7cff', power=1.0), 'stars': st.gem('dfe8ff', '4a5a90', light='b8ccff', power=1.2), 'velvet': st.cloth('2a1a44', '0a0614', weave=2200, stain=.2), 'silver': st.gilt('silver')}, near=(1.26, 1.69), far=(-.58, -.15), levels=dict(most=(26000, 4600)))
def archmage(w):
    """Rare. An orrery on a staff: three graduated brass rings turning about a violet crystal, small stars riding them, held up by a horned yoke over an inlaid ebony shaft."""
    r = by((-.53, .0205), (-.2, .0230), (0, .0230), (.7, .0222), (1.22, .0205)); w.add(haft(-.524, 1.230, r, 'wood', sz=1., seed=91, knots=0, m=150, wander=0, facets=8, n=48, under=[(-.115, .125)]))
    for h, p0 in ((1, 0), (1, pi)): w.add(tube(spiral(.180, 1.170, 7.5, lambda v: r(v) + .0002, per=34, phase=p0), .0014, 'brass', n=5, name='inlay'))
    c = np.array((0, 1.480, 0)); rs = (.158, .128, .098); turns = (rot((1, 0, 0), 90), rot((0, 0, 1), 62) @ rot((1, 0, 0), 18), rot((0, 0, 1), -38) @ rot((1, 0, 0), 24))
    for R, T, th in zip(rs, turns, (.0062, .0052, .0044)): t = np.linspace(0, TAU, 110, False); sec = ring(14, th * .55, th * 1.35, 5.); C = np.stack([np.cos(t) * R, 0 * t, np.sin(t) * R], 1); rad = C / R; Q = C[:, None] + rad[:, None] * sec[None, :, :1] + np.array((0, 1., 0)) * sec[None, :, 1:]; w.add(Part((np.concatenate([Q, Q[:1]]) @ T.T) + c, 'grad', name='ring', crease=34).outward())
    for (R, T, a, z) in ((rs[0], turns[0], 0.6, .0095), (rs[1], turns[1], 2.2, .0085), (rs[2], turns[2], 4.4, .0075), (rs[1], turns[1], 5.1, .0060)): p = T @ np.array((cos(a) * R, 0, sin(a) * R)) + c; w.add(facet_pommel([(0, -z * 1.3), (z * .8, -z * .45), (z * .8, z * .45), (0, z * 1.3)], 6, 'stars', n=3, crease=10, name='star').moved(lambda q, p=p: q + p).outward()); w.add(torus(p, z * .95, .0013, 'silver', n=26, m=6))
    for s in (1, -1): w.add(ball(c + (s * rs[0], 0, 0), .0100, 'brass', n=20, m=12), tube(np.array([c + (s * (rs[0] - .012), 0, 0), c + (s * (rs[0] + .010), 0, 0), c + (s * (rs[0] + .030), 0, 0)]), np.array([.0050, .0050, .0012]), 'brass', n=12))
    # crystal: two points, needle-thin rods hold it
    w.add(facet_pommel([(0, c[1] - .080), (.0060, c[1] - .066), (.0290, c[1] - .018), (.0290, c[1] + .012), (.0070, c[1] + .070), (0, c[1] + .084)], 6, 'crystal', n=4, crease=10, name='crystal', twist=.25)); [w.add(shard(c + (.020 * cos(a), -.020, .020 * sin(a)), (cos(a) * .8, .9 * s, sin(a) * .8), .0085, .044, 'crystal', seed=k + 3)) for k, (a, s) in enumerate(((.4, 1), (2.6, 1), (4.5, 1), (1.5, -1), (3.7, -1)))]
    for s in (1, -1): w.add(tube(np.array([c + (0, s * .078, 0), c + (0, s * .115, 0), c + (0, s * .1600, 0)]), .0028, 'brass', n=10), ball(c + (0, s * .158, 0), .0092, 'brass', n=20, m=12))
    w.add(lathe(round_corners([(.0050, 1.640), (.0080, 1.643), (.0048, 1.650), (.0060, 1.655), (0, 1.669)], [0, .001, .001, .001, 0], 3), 'brass', n=20, name='finial'))
    # yoke
    for s in (1, -1): w.add(tube(spline([(s * .010, 1.232, 0), (s * .070, 1.262, 0), (s * .140, 1.320, 0), (s * .176, 1.400, 0), (s * .1640, 1.478, 0)], 70), pw(np.linspace(0, 1, 70), (0, .0155), (.3, .0105), (.7, .0080), (1, .0066)), 'brass', n=16, p=2.6, name='yoke')); w.add(tube(spline([(s * .150, 1.345, 0), (s * .180, 1.352, 0), (s * .200, 1.380, 0), (s * .206, 1.420, 0)], 26), np.linspace(.0060, .0009, 26), 'brass', n=10, name='horn')); w.add(tube(spline([(s * .046, 1.250, 0), (s * .062, 1.222, 0), (s * .054, 1.196, 0), (s * .034, 1.196, 0), (s * .032, 1.212, 0)], 40), np.linspace(.0060, .0022, 40), 'brass', n=10, name='scroll'))
    w.add(lathe(round_corners([(.0215, 1.160), (.0270, 1.166), (.0240, 1.178), (.0250, 1.196), (.0330, 1.214), (.0340, 1.226), (.0220, 1.242), (.0140, 1.262), (.0100, 1.300), (.0098, 1.318), (0, 1.322)], [0, .002, .003, .004, .003, .003, .004, .004, .002, .001, 0], 4), 'brass', n=56, name='capital', lobes=lambda t, y, q: q * (1 + .05 * np.cos(8 * t) * np.exp(-((y - 1.218) / .012) ** 2))))
    w.add(strap_wrap(-.110, .120, ribs(lambda v: r(v) + .0002, (-.05, .055), .0012, .005), 'velvet', pitch=.0170, lift=.0011, n=40)); w.add(tube(spiral(-.106, .116, 9, lambda v: ribs(r, (-.05, .055), .0012, .005)(v) + .0012, per=34), .0010, 'silver', n=5, name='wire')); [w.add(collar(a - .008, a + .008, .0250, .0250, 'brass')) for a in (-.116, .126, .172, 1.166)]; [w.add(eye(a - .014, a + .014, .0246, .0246, 'grad', p=2., soft=.003, name='band')) for a in (.480, .800)]
    w.add(place(socket(0, .040, .0262, .0215, 'brass'), rot((1, 0, 0), 180), (0, -.506, 0)), facet_pommel([(0, -.566), (.0070, -.556), (.0155, -.546), (0, -.544)], 6, 'crystal', n=3, crease=10, name='foot'))
from arms.polearms import socket


def rooted(g, y0=1.690, fall=.050):
    """A crystal lit from its bed: strong at the root, gone at the point, its own edges catching the last of it."""
    def go(d): o = g(d); y = d['P'][:, 1]; e = step(d['cv'], .22, .62); up = np.exp(-np.clip(y - y0, 0, 1) / fall); o['glow'] = lin('52e0c4')[None] * (up * (.34 + .30 * np.clip(o['glow'].max(1), 0, 1)) + .30 * e * (.25 + up))[:, None]; o['col'] = mix(o['col'], lin('c8fff2'), .7 * e); return o
    return go


@arm('Greatstaff', {'wood': st.wood('bog', worn=.7), 'iron': st.steel(tone=.36, hue='b2aea8', dark='171615', rough=.48, scale=.85, hammer=1.3e-4, rust=.16, pits=.5, edge=0), 'crystal': rooted(st.gem('3f9c8e', '04181c', light='52e0c4', power=1.)), 'leather': st.leather('3a2a20', '120b07', '6e5440'), 'chain': IRON}, near=(1.52, 1.93), far=(-.67, -.22))
def greatstaff(w):
    """Ironbound: a beam of bog oak too heavy to lift one-handed, strapped and banded in black iron, crowned by raw sea-green crystal bursting from a four-horned iron crown."""
    r = by((-.62, .0345), (-.3, .0335), (0, .0322), (.12, .0325), (.8, .0330), (1.45, .0350), (1.66, .0370)); w.add(haft(-.610, 1.665, r, 'wood', sz=1., seed=95, knots=5, m=170, wander=.0015, facets=6, n=48, under=[(-.330, -.180), (-.090, .100)]))
    for a, h in ((1.625, .034), (1.460, .020), (1.180, .020), (.860, .018), (.520, .018), (-.420, .020)): w.add(eye(a - h, a + h, float(r(a)) + .0034, float(r(a)) + .0034, 'iron', p=2.2, soft=.004, name='band')); [w.add(rivet(((float(r(a)) + .0032) * cos(b), a, (float(r(a)) + .0032) * sin(b)), (cos(b), 0, sin(b)), .0056, .0040, 'iron', n=12)) for b in (pi / 2, -pi / 2, 0, pi)]
    for f in (1, -1): w.add(*langets(1.190, 1.600, .0340, .0130, 'iron', sides=(f,), rivets=(1.250, 1.330, 1.400, 1.530), r=.040, th=.0024, rr=.0054))
    c = 1.690
    for k in range(4):
        a = k * TAU / 4 + pi / 4; w.add(tube(np.array([(q[0] * cos(a), q[1], q[0] * sin(a)) for q in spline([(.034, 1.612), (.052, 1.660), (.074, 1.710), (.084, 1.760), (.076, 1.810), (.062, 1.848)], 50)]), pw(np.linspace(0, 1, 50), (0, .0040), (.10, .0100), (.22, .0122), (.4, .0112), (.7, .0085), (1, .0012)), 'iron', n=14, p=3., up=(0, 1, .1), name='horn')); w.add(tube(np.array([(q[0] * cos(a), q[1], q[0] * sin(a)) for q in spline([(.070, 1.700), (.090, 1.690), (.098, 1.664), (.092, 1.640)], 24)]), np.linspace(.0062, .0010, 24), 'iron', n=10, up=(0, 1, .1), name='barb'))
    w.add(torus((0, 1.722, 0), .0770, .0056, 'iron', n=72, m=12, flat=1.5, p=4)); w.add(lathe(round_corners([(.036, 1.640), (.047, 1.652), (.052, 1.668), (.040, 1.684), (0, 1.690)], [0, .003, .004, .004, 0], 4), 'iron', n=48, name='bed'))
    w.add(shard((0, 1.672, 0), (.03, 1, .02), .0310, .234, 'crystal', seed=2, point=.30)); [w.add(shard((.022 * cos(a), 1.676, .022 * sin(a)), (cos(a) * l, 1, sin(a) * l), q, h, 'crystal', seed=40 + i)) for i, (a, l, q, h) in enumerate(((.3, .42, .0190, .150), (1.5, .55, .0165, .115), (2.7, .38, .0200, .165), (3.9, .60, .0160, .108), (5.1, .45, .0180, .135), (.95, .85, .0110, .080), (3.3, .9, .0115, .078), (5.7, .8, .0105, .072)))]
    for a, b in ((-.330, -.180), (-.088, .098)): w.add(strap_wrap(a, b, lambda v: r(v) + .0004, 'leather', pitch=.0260, lift=.0017, n=44)); [w.add(eye(q - .008, q + .008, float(r(q)) + .0032, float(r(q)) + .0032, 'iron', p=2., soft=.003, name='band')) for q in (a, b)]
    w.add(eye(-.645, -.560, (.0385, .0390), (.0385, .0390), 'iron', p=2.4, soft=.007), pyramid((0, -.642, 0), (0, -1, 0), .024, .010, 'iron', up=(1, 0, 0), flat=.45)); t = np.linspace(0, 1, 40); w.add(*chain(np.c_[.0370 * np.cos(-1.2 + 2.6 * t), 1.440 - .055 * np.sin(pi * t), .0370 * np.sin(-1.2 + 2.6 * t) + .004], .0095, .0020, 'chain'))


@arm('Wand', {'wood': st.wood('ash', worn=.8), 'glass': st.gem('3f86d8', '0a1a38', light='5aaaff', power=.9), 'silver': st.gilt('silver'), 'thread': st.cord('28405c', '0a121c', twist=1500)}, size=1024, near=(.14, .33), far=(-.10, .12))
def wand(w):
    """A twist of ash carved to a spiral above a corded grip, silver-capped, ending in a drop of blue glass drawn out to a point."""
    yy = np.linspace(-.086, .262, 220); base = pw(yy, (-.086, .0128), (-.066, .0158), (-.035, .0148), (0, .0150), (.040, .0146), (.070, .0156), (.086, .0112), (.12, .0094), (.18, .0078), (.262, .0060)); w.add(lathe(np.c_[base, yy], 'wood', n=32, crease=70, name='stem', lobes=lambda t, y, q: q * (1 + .11 * np.cos(2 * t + (y - .088) * 95) * ease(y, .086, .105) * ease(y, .262, .240))).moved(lambda p: p + np.c_[.0028 * np.sin((p[:, 1] - .06) * 22) * ease(p[:, 1], .08, .14), 0 * p[:, 1], 0 * p[:, 1]]).outward())
    e = .0028 * np.sin(.202 * 22); tip = len(w.parts); w.add(lathe(round_corners([(.0046, .252), (.0070, .254), (.0076, .258), (.0064, .264), (.0086, .270), (.0090, .273), (.0050, .275), (0, .275)], [0, .001, .001, .001, .001, .001, .001, 0], 3), 'silver', n=28, name='cap')); q = np.linspace(.268, .3070, 40); w.add(lathe(np.c_[pw(q, (.268, .0056), (.276, .0112), (.284, .0104), (.297, .0040), (.305, .0008), (.3070, 0)), q], 'glass', n=30, name='drop', crease=60, lobes=lambda t, y, z: z * (1 + .10 * np.cos(4 * t + (y - .27) * 90))))
    for k in range(4): a = k * TAU / 4; w.add(tube(np.array([(z[0] * cos(a), z[1], z[0] * sin(a)) for z in spline([(.0070, .262), (.0128, .2690), (.0138, .279), (.0108, .289), (.0078, .2955), (.0092, .3000)], 26)]), np.linspace(.0024, .0006, 26), 'silver', n=6, name='prong'))
    lift(w, tip, 0, 1.25, .256); w.parts[tip:] = [place(p, None, (e, 0, 0)) for p in w.parts[tip:]]; R = lambda v: np.interp(v, yy, base)
    w.add(cord_wrap(-.0600, .0620, lambda v: R(v) + .0005, 'thread', d=.0021, n=30)); [w.add(collar(a - .0032, a + .0032, float(R(a)) + .0011, float(R(a)) + .0011, 'silver', lip=.0007)) for a in (-.0635, .0655, .0840)]; w.add(ball((0, -.0870, 0), .0116, 'glass', n=20, m=12, sy=.8)); w.add(collar(-.0850, -.0790, .0142, .0142, 'silver', lip=.0008))
