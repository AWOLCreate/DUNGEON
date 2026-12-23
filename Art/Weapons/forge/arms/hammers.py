"""Hammers and maces."""
from arms.kit import *


@arm('IronWarhammer', {'iron': st.steel(tone=.52, hue='b8b4ae', dark='1c1b1a', rough=.40, scale=.75, hammer=8e-5, rust=.14, pits=.4, edge=0, art=stamp(.024, 1.005, .0085, 0)), 'steel': BRIGHT, 'wood': ASH, 'leather': BROWN}, near=(.80, 1.14), far=(-.365, .06))
def warhammer(w):
    """An armour-breaker's long hammer: small toothed face, a down-curved beak behind it, a square top spike, and steel straps running far down a slim haft."""
    r = by((-.355, .0215), (-.305, .0205), (0, .0190), (.90, .0185), (1.0, .018)); w.add(eye(.962, 1.046, .0270, .0255, 'iron', soft=.003), eye(.945, .966, .0245, .0232, 'steel', soft=.0025), eye(1.042, 1.056, .0245, .0232, 'steel', soft=.0025))
    w.add(block([(-.018, 1.005, 0), (-.034, 1.005, 0), (-.042, 1.005, 0), (-.052, 1.005, 0), (-.066, 1.005, 0), (-.078, 1.005, 0)], [(.030, .022), (.0205, .0170), (.0195, .0165), (.0225, .0195), (.0270, .0240), (.0275, .0245)], 'iron', p=5, soft=.0025, name='face'))
    for i in (-1, 0, 1):
        for j in (-1, 0, 1): w.add(pyramid((-.0800, 1.005 + i * .0165, j * .0148), (-1, 0, 0), .0098, .0115, 'steel', up=(0, 1, 0)))
    q = spline([(.018, 1.006, 0), (.045, 1.007, 0), (.085, 1.000, 0), (.125, .982, 0), (.158, .956, 0), (.180, .927, 0)], 44); s = np.linspace(0, 1, 44); h = np.stack([pw(s, (0, .0270), (.12, .0200), (.5, .0145), (.85, .0062), (1, .0012)), pw(s, (0, .0215), (.12, .0165), (.5, .0105), (.85, .0048), (1, .0012))], 1); u = ring(32, 1, 1, 1.35); w.add(sweep(q, u[None] * h[:, None], 'steel', up=(0, 0, 1.), cap=(.001, .0008), name='beak', crease=26))
    y = np.linspace(1.050, 1.120, 26); hw = pw(y, (1.050, .0120), (1.058, .0098), (1.066, .0118), (1.10, .0062), (1.117, .0012), (1.120, 0)); w.add(Part(ends(np.stack([np.stack([ring(24, a, a, 1.3)[:, 0], np.full(24, b), ring(24, a, a, 1.3)[:, 1]], 1) for a, b in zip(np.maximum(hw, .0004), y)]), (0, .0004)), 'steel', name='spike', crease=26).outward())
    w.add(haft(-.317, .985, r, 'wood', sz=.94, seed=5, knots=1, under=[(-.309, .150)])); w.add(*langets(.560, .952, .0182, .0095, 'iron', rivets=(.585, .670, .760, .850, .925), r=.0205, th=.0016, rmat='steel')); [w.add(q_.moved(lambda p: np.c_[p[:, 2], p[:, 1], -p[:, 0]]).outward()) for q_ in langets(.690, .952, .0194, .0085, 'iron', rivets=(.715, .800, .890), r=.0205, th=.0016, rmat='steel')]
    w.add(eye(.548, .566, .0222, .0212, 'iron', p=2.1, soft=.002, name='band')); rr = ribs(r, (-.20, -.13, .045, .105), .0014, .004); w.add(strap_wrap(-.305, .150, lambda v: rr(v) + .0003, 'leather', pitch=.0200, lift=.0011, sz=.94, n=36)); w.add(collar(.146, .158, .0205, .0195, 'iron'), collar(-.315, -.302, .0222, .0210, 'iron'))
    w.add(low(facet_pommel(round_corners([(0, -.3340), (.0120, -.3335), (.0200, -.3270), (.0245, -.3120), (.0225, -.2960), (.0190, -.2880), (0, -.2870)], [0, .001, .002, .003, .002, .001, 0], 3), 6, 'iron', n=6), .025))


def rough_stone(P, seed, size, chips=16, deep=.018):
    """Breaks flat faces off a block, as a quarryman would."""
    rs = np.random.default_rng(seed); c = P.reshape(-1, 3).mean(0); Q = P - c
    for _ in range(chips):
        d = rs.normal(size=3); d /= np.linalg.norm(d); m = (Q.reshape(-1, 3) @ d).max(); o = m - rs.uniform(.15, 1.) * deep; over = np.maximum(Q @ d - o, 0); Q = Q - over[..., None] * d
    f = fbm((Q.reshape(-1, 3) + seed).astype(np.float32), 38, 5, .6).reshape(Q.shape[:2] + (1,)); n = Q / np.maximum(np.linalg.norm(Q, axis=2, keepdims=True), 1e-6); return Q + n * f * .0032 + c


@arm('Warhammer', {'stone': st.stone('6a665f', '211f1c', size=1.), 'iron': st.steel(tone=.36, hue='b4aca2', dark='191614', rough=.52, scale=.9, hammer=1.8e-4, rust=.28, pits=.6, edge=0), 'wood': st.wood('bog', worn=.7), 'hide': st.leather('4c3826', '191009', '8a6c4a', grain=1.5), 'rope': st.cord('7a6a4c', '271c10', twist=600)}, near=(.74, 1.18), far=(-.355, .16))
def maul(w):
    """Gravel Maul: a boulder cut to two striking faces and caged in forged straps, wedged onto a bent black haft. It is meant to break the ground."""
    n, m = 72, 60; u = ring(n, 1, 1, 4.2, turn=pi / n); x = np.linspace(-1, 1, m); X = np.sign(x) * np.abs(x) ** .85; ln_ = lambda q: np.interp(q, [-1, 0, 1], [-.232, -.01, .168]); fat = lambda q: 1 - .10 * np.abs(q) ** 2; P = np.stack([np.stack([np.full(n, ln_(a)), .985 + u[:, 0] * .118 * fat(a), u[:, 1] * .096 * fat(a)], 1) for a in X]); capL = [P[0] * (1, 0, 0) + (P[0] - (P[0, 0, 0], .985, 0)) * (0, k, k) + (0, .985, 0) + (-d_, 0, 0) for k, d_ in ((.93, .006), (.6, .010), (.25, .012), (0, .012))]; capR = [P[-1] * (1, 0, 0) + (P[-1] - (P[-1, 0, 0], .985, 0)) * (0, k, k) + (0, .985, 0) + (d_, 0, 0) for k, d_ in ((.93, .006), (.6, .010), (.25, .012), (0, .012))]; P = np.concatenate([np.stack(capL)[::-1], P, np.stack(capR)]); P = rough_stone(P, 7, 1., 22, .030); w.add(Part(P, 'stone', name='boulder', crease=34, tol=2.).outward())
    # cage: two hoops, four long straps, all following the stone
    hull = lambda q: np.array([np.interp(q, [-.232, -.01, .168], [.90, 1, .90])]).item()
    for xx in (-.118, .092): t = np.linspace(0, TAU, 72, False); g = ring(72, 1, 1, 4.6, turn=0); k = hull(xx); c = np.c_[np.full(72, xx), .985 + g[:, 0] * .1160 * k, g[:, 1] * .0950 * k]; sec = ring(16, .0078, .0140, 5.); d_ = np.roll(c, -1, 0) - np.roll(c, 1, 0); d_ /= np.linalg.norm(d_, axis=1, keepdims=True); U = np.array((1., 0, 0)); S_ = np.cross(d_, U); Q = c[:, None] + S_[:, None] * sec[None, :, :1] + U * sec[None, :, 1:]; w.add(Part(np.concatenate([Q, Q[:1]]), 'iron', name='hoop', crease=34).outward())
    for f in (1, -1):
        for yy in (.935, 1.035):
            xs = np.linspace(-.150, .122, 40); z = f * (.0965 * np.array([hull(v) for v in xs]) + .0055); w.add(slab(np.c_[xs, yy - .0125 + 0 * xs, z], np.c_[xs, yy + .0125 + 0 * xs, z], lambda a, b: .0034 * (1 - .5 * np.abs(2 * a - 1) ** 6) * np.sqrt(np.clip(1 - (2 * np.abs(b - .5)) ** 14, 0, 1)), 'iron', ncol=11, name='strap'))
            for xx in (-.118, .092): w.add(rivet((xx, yy, f * (.0965 * hull(xx) + .0095)), (0, 0, f), .0092, .0062, 'iron', n=14))
        w.add(place(lathe(round_corners([(.050, .000), (.050, .0060), (.046, .0085), (.032, .0085), (.030, .0060), (.030, 0)], [0, .002, .002, .002, .002, 0], 3), 'iron', n=40, name='boss'), rot((1, 0, 0), 0), (0, 0, 0)).moved(lambda p, f=f: np.c_[p[:, 0] * .9 - .005, .985 + p[:, 2] * 1.25, f * (.0955 + p[:, 1])]).outward()) if False else None
    w.parts = [p for p in w.parts if p is not None]
    for yy, s in ((.858, 1), (1.108, -1)): w.add(eye(yy - .014, yy + .014, (.050, .043) if s < 0 else (.043, .050), (.046, .040) if s < 0 else (.040, .046), 'iron', p=2.6, soft=.004, name='socket'))
    r = by((-.345, .0450), (-.285, .0440), (-.12, .0430), (-.055, .0370), (0, .0318), (.10, .0312), (.45, .0320), (.84, .0360), (1.12, .034)); bend = lambda q: q.moved(lambda p: p + np.c_[.012 * np.sin(np.clip((p[:, 1] - .10) / .72, 0, 1) * TAU) * 1., 0 * p[:, 1], .007 * np.sin(np.clip((p[:, 1] - .10) / .72, 0, 1) * pi) ** 2]); w.add(bend(haft(-.330, 1.128, r, 'wood', sz=.94, seed=19, knots=6, wander=.003, n=34, under=[(-.280, -.050)])).outward())
    w.add(strap_wrap(-.260, -.070, lambda v: r(v) + .0004, 'hide', pitch=.0310, lift=.0024, sz=.94, n=46), cord_wrap(-.070, -.046, lambda v: r(v) + .0010, 'rope', d=.0060, sz=.94, n=44), cord_wrap(-.284, -.260, lambda v: r(v) + .0010, 'rope', d=.0060, sz=.94, n=44)); q = cord_wrap(.760, .840, lambda v: r(v) + .0010, 'rope', d=.0072, sz=.94, n=44); w.add(bend(q))
    for a, b in ((-.03, .012), (.022, -.01)): w.add(block([(a, 1.112, b), (a * .9, 1.140, b)], [(.0120, .0055), (.0105, .0048)], 'wood', p=5, soft=.002, name='wedge', up=(0, 0, 1.)))
    w.add(eye(-.345, -.307, (.0480, .0470), (.0450, .0440), 'iron', p=2.2, soft=.005))


@arm('IronMace', {'iron': st.steel(tone=.48, hue='b8b2aa', dark='1c1a19', rough=.42, scale=.8, hammer=7e-5, rust=.20, pits=.5, edge=0), 'steel': BRIGHT, 'leather': BROWN}, near=(.46, .73), far=(-.27, .12))
def mace(w):
    """A foot soldier's studded mace: an iron barrel set with three rings of filed studs, all-iron shaft with a hand stop, grip wrapped tight."""
    w.add(lathe(round_corners([(0, .5700), (.0100, .5690), (.0180, .5620), (.0350, .5520), (.0410, .5380), (.0420, .4300), (.0360, .4120), (.0240, .4020), (.0215, .3920), (.0245, .3860), (.0245, .3780), (.0200, .3740), (0, .3730)], [0, .002, .003, .005, .006, .006, .005, .003, .002, .0015, .0015, .001, 0], 5), 'iron', n=56, name='head'))
    for k, yy in enumerate((.4460, .4840, .5220)):
        for i in range(8): a = (i + .5 * (k % 2)) * TAU / 8; d_ = np.array((cos(a), 0, sin(a))); A_ = np.stack([np.cross(d_, (0, 1., 0)), d_, np.cross(np.cross(d_, (0, 1., 0)), d_)], 1); big = k == 1; w.add(place(lathe(round_corners([(0, -.003), (.0122, -.003), (.0122, .0022), (.0098, .0042), (0, .0042)], [0, 0, .0014, .0014, 0], 4), 'iron', n=28, name='seat'), A_, .0405 * d_ + (0, yy, 0)), place(facet_pommel([(0, .002), (.0092, .002), (.0092, .0062), (.0078, .0092), (.0012, .0215 if big else .0180), (0, .0220 if big else .0184)], 4, 'steel', n=6, crease=16, turn=pi / 4, name='stud'), A_, .0405 * d_ + (0, yy, 0)))
    for yy in (.4650, .5030): w.add(rings(yy, .0418, .0014, 'iron', n=56, m=6))
    w.add(pyramid((0, .5665, 0), (0, 1, 0), .0110, .0150, 'steel', up=(1, 0, 0))); lift(w, 0, .135, 1.08, .3730)      # the head, .135 above its own measures and a little larger
    r = by((-.240, .0185), (-.12, .0196), (0, .0200), (.10, .0192), (.16, .0178), (.512, .0170)); w.add(shaft(-.240, .513, r, 'iron', n=32, m=94, facets=8, under=[(-.193, .118)])); w.add(strap_wrap(-.193, .118, ribs(lambda v: r(v) - .0002, (-.10, -.04, .02, .08), .0013, .004), 'leather', pitch=.0165, lift=.0011, n=36)); w.add(collar(.1150, .1270, .0205, .0205, 'iron'), collar(-.2020, -.1900, .0208, .0208, 'iron'))
    w.add(lathe(round_corners([(.016, .1290), (.0310, .1300), (.0330, .1325), (.0310, .1350), (.016, .1385)], [0, .001, .001, .001, 0], 3), 'iron', n=40, name='stop')); w.add(low(facet_pommel(round_corners([(0, -.2300), (.0100, -.2295), (.0205, -.2210), (.0225, -.2080), (.0190, -.1900), (.0170, -.1840), (0, -.1830)], [0, .001, .002, .003, .002, .001, 0], 3), 8, 'iron', turn=pi / 8, n=5), .025))
    w.add(loop(np.c_[.0085 * np.cos(np.linspace(0, TAU, 28, False)), -.2585 + .0085 * np.sin(np.linspace(0, TAU, 28, False)), np.zeros(28)], .0018, 'steel', n=7, name='ring'))


def prayer(line):
    for k in range(7): a = -.86 + k * .285; line([(-.5, a), (-.1, a + .06), (-.5, a + .13)], .07); line([(.05, a), (.05, a + .14)], .07); line([(.25, a + .14), (.55, a + .07), (.25, a)], .07)


@arm('Mace', {'flange': st.steel(tone=.44, rough=.45, scale=.35, hammer=5e-5, rust=.03, pits=.35, edge=.0065, grind=(700, 300, 700)), 'gold': st.gilt('gold', tarnish=.55), 'iron': st.steel(tone=.42, hue='b6b4b0', dark='1a1918', rough=.34, scale=.6, rust=.04, pits=.2, edge=0), 'leather': st.leather('d0c2a4', '6a563a', 'efe4cc', grain=.8, polish=.3), 'light': st.gem('d9822a', '4a1e06', light='ff9c3a', power=.55), 'silver': st.gilt('silver')}, near=(.40, .715), far=(-.16, .14))
def pilgrim_mace(w):
    """A blessed flanged mace: seven swept wings like the rays of a sun round a caged core of light, gilt collars, a white hide grip polished by prayer."""
    w.add(lathe(round_corners([(.0165, .430), (.0265, .440), (.0265, .452), (.0205, .462), (.0205, .628), (.0265, .640), (.0265, .650), (.0165, .662)], [0, .003, .003, .003, .003, .003, .003, 0], 4), 'iron', n=48, name='barrel'))
    for i in range(7):      # each wing: root on the barrel, a pointed shoulder two thirds up, a hollow lower edge
        a = i * TAU / 7; q = axe([(.018, .455), (.018, .545), (.018, .640)], [(.034, .462), (.0580, .515), (.0785, .588), (.0560, .622), (.030, .642)], [(.018, .455), (.026, .458), (.034, .462)], [(.018, .640), (.024, .641), (.030, .642)], (.0062, .0032), 'flange', bevel=.0075, soft=.002, m=46, k=16, name='wing', cheek=1.2, tol=.45); c, s = cos(a), sin(a); w.add(q.moved(lambda p, c=c, s=s: np.c_[p[:, 0] * c - p[:, 2] * s, p[:, 1], p[:, 0] * s + p[:, 2] * c]).outward())
    # the core: one band of lit glass let into the barrel, so each gap between wings shows a tall slit of it
    w.add(lathe(round_corners([(.0200, .5000), (.0222, .5030), (.0226, .5400), (.0222, .5770), (.0200, .5800)], [0, .001, .02, .001, 0], 4), 'light', n=64, name='core')); [w.add(collar(y_ - .0030, y_ + .0030, .0236, .0236, 'gold', lip=.0007)) for y_ in (.4995, .5805)]
    # crown and finial flame
    w.add(collar(.6420, .6560, .0275, .0275, 'gold'), collar(.4330, .4470, .0275, .0275, 'gold')); yy = np.linspace(.655, .702, 40); w.add(lathe(np.c_[pw(yy, (.655, .0165), (.660, .0130), (.672, .0165), (.688, .0090), (.699, .0020), (.702, 0)), yy], 'gold', n=48, name='flame', lobes=lambda t, y, q: q * (1 + .16 * np.cos(5 * t + (y - .655) * 95))))
    r = by((-.13, .0205), (-.05, .0212), (0, .0210), (.06, .0214), (.12, .0190), (.145, .0170), (.43, .0165)); w.add(shaft(.110, .440, r, 'iron', n=36, m=60, facets=6)); w.add(tube(spiral(.165, .415, 2.6, lambda v: .0178, per=40), .0013, 'gold', n=6, name='wire'), tube(spiral(.165, .415, 2.6, lambda v: .0178, per=40, hand=-1), .0013, 'gold', n=6, name='wire'))
    for yy in (.160, .290, .420): w.add(collar(yy - .007, yy + .007, .0190, .0190, 'gold', lip=.0011))
    w.add(strap_wrap(-.112, .122, ribs(r, (-.05, .055), .0012, .004), 'leather', pitch=.0145, lift=.0010, n=38)); w.add(tube(spiral(-.108, .118, 8, lambda v: ribs(r, (-.05, .055), .0012, .004)(v) + .0009, per=32), .0010, 'gold', n=5, name='wire')); w.add(collar(.1190, .1320, .0215, .0215, 'gold'), collar(-.1210, -.1080, .0222, .0222, 'gold'))
    w.add(lathe(round_corners([(0, -.1560), (.0070, -.1550), (.0110, -.1500), (.0240, -.1440), (.0265, -.1370), (.0240, -.1290), (.0190, -.1230), (0, -.1220)], [0, .002, .002, .003, .003, .003, .001, 0], 4), 'iron', n=56, lobes=lambda t, y, q: q * (1 + .05 * np.cos(14 * t) * np.exp(-((y + .137) / .006) ** 2)), name='pommel')); w.add(rings(-.1370, .0258, .0016, 'gold', n=48, m=6))


@arm('PilgrimsScepter', {'brass': st.gilt('brass', tarnish=.55), 'iron': st.steel(tone=.46, hue='b6b2ac', dark='1c1b1a', rough=.36, scale=.65, rust=.08, pits=.2, edge=0), 'wood': st.wood('walnut'), 'stone': st.gem('f4ecd0', '7a6a44', light='ffe6a8', power=.5), 'cord': st.cord('8a2f24', '2a0c08')}, size=1024, near=(.44, .66), far=(-.18, .12))
def scepter(w):
    """A travelling cleric's rod: walnut banded in brass, swelling to a full grip, topped by an open crown of leaves about a pale stone, a red prayer cord knotted below the hand."""
    r = by((-.150, .0150), (-.12, .0166), (-.07, .0174), (-.045, .0162), (-.02, .0158), (0, .0160), (.05, .0158), (.085, .0148), (.13, .0132), (.505, .0112)); w.add(shaft(-.150, .528, r, 'wood', n=28, m=110, wander=.0003)); [w.add(collar(y - h, y + h, float(r(y)) + .0012, float(r(y)) + .0012, 'brass', lip=.0009)) for y, h in ((-.055, .005), (.075, .005), (.262, .004), (.284, .004), (.505, .007), (-.135, .008))]; crown = len(w.parts)
    w.add(lathe(round_corners([(.0105, .356), (.0140, .362), (.0120, .372), (.0165, .380), (.0240, .388), (.0250, .392), (.0170, .397), (.0100, .400), (0, .4005)], [0, .001, .002, .002, .001, .001, .002, .001, 0], 4), 'brass', n=48, name='cup'))
    for k in range(6):
        a = k * TAU / 6; p = spline([(.0165, .388), (.0330, .402), (.0440, .428), (.0400, .455), (.0230, .472), (.0085, .4790)], 34); t = np.linspace(0, 1, 34); hw = pw(t, (0, .0046), (.25, .0062), (.5, .0068), (.8, .0044), (1, .0030)); s = np.linspace(-1, 1, 9); d = np.gradient(p, axis=0); d /= np.linalg.norm(d, axis=1, keepdims=True); nn = np.c_[d[:, 1], -d[:, 0]]; M = p[:, None] + nn[:, None] * (-.0022 * (1 - np.abs(s)) ** 1.0)[None, :, None] * -1; X = np.stack([M[..., 0], M[..., 1], hw[:, None] * s[None]], 2); T = .0013 * np.sqrt(np.clip(1 - np.abs(s) ** 6, 0, 1)) + .0002; N3 = np.stack([nn[:, 0], nn[:, 1], 0 * nn[:, 0]], 1)[:, None]; F, K = X + N3 * T[None, :, None], X - N3 * T[None, :, None]; Q = np.concatenate([F, K[:, ::-1]], 1); c, s_ = cos(a), sin(a); Q = np.stack([Q[..., 0] * c - Q[..., 2] * s_, Q[..., 1], Q[..., 0] * s_ + Q[..., 2] * c], 2); w.add(Part(ends(Q, (.0005, .0005)), 'brass', name='leaf', crease=42).outward())
    w.add(facet_pommel([(0, .4000), (.0090, .4010), (.0185, .4150), (.0225, .4310), (.0185, .4470), (.0075, .4610), (0, .4620)], 6, 'stone', n=3, name='stone', crease=12)); w.add(lathe(round_corners([(0, .4990), (.0030, .4980), (.0058, .4935), (.0036, .4895), (.0052, .4872), (.0112, .4850), (.0128, .4815), (.0128, .4765), (.0105, .4735), (.0060, .4705), (0, .4700)], [0, .001, .002, .001, .001, .001, .0012, .0012, .001, .001, 0], 4), 'brass', n=32, name='finial')); lift(w, crown, .156, 1.08, .3560)      # cup, leaves and stone, .156 above their own measures
    w.add(cord_wrap(-.128, -.062, lambda v: r(v) + .0002, 'cord', d=.0026, n=30)); w.add(lathe(round_corners([(0, -.1720), (.0060, -.1715), (.0146, -.1650), (.0177, -.1560), (.0162, -.1480), (0, -.1470)], [0, .001, .003, .003, .001, 0], 4), 'brass', n=40, name='foot', lobes=lambda t, y, q: q * (1 + .04 * np.cos(12 * t) * np.exp(-((y + .157) / .006) ** 2))))
