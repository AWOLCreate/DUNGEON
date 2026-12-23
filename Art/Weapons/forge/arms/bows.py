"""Bows, the crossbow, arrows and bolts. The string of a bow is drawn by the game between the stave's two ends; +x is the archer's side."""
from arms.kit import *


def stave(cx, wide, deep, mat, y1, m=150, n=30, belly=2.6, seed=1, wander=.0, name='stave', **kw):
    """A tapering limb-to-limb stave. cx, wide (half, across z), deep (half, along x): functions of |y|. Flat back, rounded belly."""
    y = np.linspace(-y1, y1, m); y = np.sign(y) * y1 * (np.abs(y) / y1) ** .92; rs = np.random.default_rng(seed); a, b = rs.uniform(0, TAU, 2); wz = wander * (np.sin(y * 9 + a) + .6 * np.sin(y * 21 + b)); wx = wander * .6 * np.sin(y * 13 + b); q = np.abs(y); P = np.stack([cx(q) + wx, y, wz], 1); T = np.gradient(P, axis=0); T /= np.linalg.norm(T, axis=1, keepdims=True); X = np.stack([T[:, 1], -T[:, 0], 0 * q], 1); Z = np.cross(X, T); t = np.arange(n) / n * TAU; c, s = np.cos(t), np.sin(t); u = np.where(c > 0, np.sign(c) * np.abs(c) ** (2 / belly) * 1.12, np.sign(c) * np.abs(c) ** (2 / 5.) * .88); v = np.sign(s) * np.abs(s) ** (2 / 2.7)
    return Part(ends(P[:, None] + X[:, None] * (u[None] * deep(q)[:, None])[..., None] + Z[:, None] * (v[None] * wide(q)[:, None])[..., None], (.002, .002)), mat, name=name, crease=50, **kw).outward()


def horn(w, cx, y1, mat, r0, r1, L=.052, s=1, groove=True, tilt=.0):
    """A carved horn nock slipped over the end of a limb, with the groove the string lies in and a loop of string served round it."""
    for f in (1, -1):
        y = np.linspace(0, 1, 40); d = cx(np.array([y1 - L * .9]))[0], cx(np.array([y1]))[0]; k = (d[1] - d[0]) / (L * .9); Y = y1 - L * .62 + L * y; X = d[1] + k * (Y - y1) + tilt * y ** 2.2; R = pw(y, (0, r0 * 1.04), (.06, r0 * 1.10), (.14, r0 * 1.02), (.45, r0 * .92), (.52, r0 * .70), (.60, r0 * .70), (.66, r0 * .88), (.8, r0 * .66), (1, r1)); w.add(tube(np.c_[X, f * Y, 0 * Y], R, mat, n=22, p=2.2, cap=(0, None), name='nock'))
        i = 22; g = np.linspace(0, TAU, 30, False); w.add(loop(np.c_[X[i] + R[i] * 1.12 * np.cos(g), f * (Y[i] + .0010 * np.cos(g)), R[i] * 1.12 * np.sin(g)], .0014, 'string', n=6, up=(0, 1., 0), name='loop'))


@arm('WoodenBow', {'wood': st.wood('oak', worn=.25, grain=1.6), 'leather': BROWN, 'cord': st.cord('6e5a3c'), 'horn': st.bone('5a4836', '171009', mid='3a2c20'), 'string': st.cord('c8bc9c', '6a5c40', twist=1600)}, near=(-.16, .20), far=(.58, .80))
def bow(w):
    """A hunter's flatbow in split ash: broad working limbs, a stiff carved grip with an arrow shelf, sinew bound where the limbs begin, horn tips."""
    cx = lambda q: pw(q, (0, .0), (.09, .0005), (.20, .0060), (.40, .0220), (.60, .0540), (.72, .0750), (.792, .0835)); wide = lambda q: pw(q, (0, .0165), (.055, .0160), (.09, .0165), (.15, .0255), (.24, .0265), (.45, .0205), (.68, .0120), (.792, .0085)); deep = lambda q: pw(q, (0, .0215), (.055, .0205), (.10, .0170), (.16, .0110), (.24, .0092), (.5, .0082), (.72, .0072), (.792, .0070))
    slim = lambda f: (lambda q: f(q) * (1 - .10 * (q < .057)))
    w.add(stave(cx, slim(wide), slim(deep), 'wood', .750, seed=5, wander=.0011)); horn(w, cx, .776, 'horn', .0100, .0030, L=.046)
    w.add(strap_wrap(-.056, .056, lambda v: .0215 + 0 * np.asarray(v, float), 'leather', pitch=.0200, lift=.0013, sz=.80, n=40))
    for y in (-.063, .063, -.128, .128): w.add(place(cord_wrap(-.0095, .0095, lambda v: .0100 + 0 * np.asarray(v, float), 'cord', d=.0027, n=40), np.diag([(float(deep(np.array([abs(y)]))[0]) * 1.10 + .0009) / .0100, 1, (float(wide(np.array([abs(y)]))[0]) * 1.03 + .0009) / .0100]), (float(cx(np.array([abs(y)]))[0]) + .0008, y, 0)).outward())
    w.add(block([(-.0015, .0660, .0165), (-.0010, .0760, .0205), (.0, .0850, .0180)], [(.0125, .0050), (.0120, .0060), (.0080, .0020)], 'leather', p=3., soft=.0016, name='shelf', up=(0, 0, 1.)))
    for f in (1, -1): w.add(place(cord_wrap(-.0070, .0070, lambda v: .0100 + 0 * np.asarray(v, float), 'cord', d=.0024, n=30), np.diag([.92, 1, 1.12]), (float(cx(np.array([.700]))[0]) + .0006, f * .700, 0)).outward())


def yew(d):
    """Yew: cream sapwood on the back, orange heartwood in the belly."""
    P = d['P']; q = np.abs(P[:, 1]); c = np.interp(q, *YEW); a = st.wood('ash', worn=.3)(d); b = st.wood('walnut', worn=.4)(d); n = fbm(P * st.S(1, .12, 1) + d['seed'], 70, 4, .6); k = step(P[:, 0] - c + .0028 * n, -.0042, .0009); o = {x: (a[x] * (1 - k[:, None]) + b[x] * k[:, None]) if np.ndim(a[x]) == 2 else a[x] * (1 - k) + b[x] * k for x in a}; g = fbm(P * st.S(1, .05, 1) - d['seed'], 420, 4, .6); o['col'] = mix(mix(lin('94713f'), lin('5f371e'), k), lin('2a1409'), np.clip(.30 + .75 * g, 0, 1) * (.55 + .25 * k)); pin = step(cells(P * st.S(1, .5, 1), 120, 1.)[0] * 120, .16, .05) * k; o['col'] = mix(o['col'], lin('1a0c06'), pin * .8); o['rough'] = .46 + .12 * g; return o
YEW_X = lambda q: pw(q, (0, -.0600), (.15, -.0565), (.30, -.0480), (.44, -.0325), (.59, -.0110), (.73, .0165), (.83, .0400), (.88, .0530)); _q = np.linspace(0, .9, 60); YEW = (_q, YEW_X(_q))


@arm('Longbow', {'yew': yew, 'horn': st.bone('3a3028', '0c0806', polish=.9, mid='241c16'), 'leather': OXBLOOD, 'brass': BRASS, 'cord': st.cord('24382c', '0a120e', twist=1500), 'string': st.cord('d2c8a8', '6a5c40', twist=1600), 'pearl': st.bone('b9ad97', '5c5040', polish=1., crack=.4)}, near=(-.20, .22), far=(.64, .885))
def longbow(w):
    """A war bow of one yew stave, pale sapwood on its back and dark heart in its belly, tall as the archer; black horn nocks, oxblood grip between brass, a pearl arrow plate."""
    cx = YEW_X; wide = lambda q: pw(q, (0, .0195), (.15, .0190), (.45, .0155), (.70, .0110), (.88, .0068)); deep = lambda q: pw(q, (0, .0200), (.15, .0190), (.45, .0150), (.70, .0108), (.88, .0066)); slim = lambda f: (lambda q: f(q) * (1 - .10 * (q < .066)))
    w.add(stave(cx, slim(wide), slim(deep), 'yew', .832, m=170, belly=2.2, seed=9, wander=.0008)); horn(w, cx, .866, 'horn', .0092, .0022, L=.066, tilt=-.0060)
    x0 = float(cx(np.array([0.]))[0]); shift = lambda p: p.moved(lambda q: q + np.c_[np.interp(np.abs(q[:, 1]), *YEW), 0 * q[:, 1], 0 * q[:, 1]] + (.0010, 0, 0)).outward(); r = by((-.075, .0216), (0, .0224), (.075, .0216)); w.add(shift(strap_wrap(-.062, .066, r, 'leather', pitch=.0125, lift=.0011, sz=.96, n=42))); w.add(shift(tube(spiral(-.060, .064, 10.2, lambda v: r(v) + .0012, per=30), .0008, 'brass', n=5, name='wire')))
    for a in (-.0655, .0700): w.add(shift(collar(a - .0042, a + .0042, .0234, .0226, 'brass', lip=.0010)))
    for y in (.150, .300, -.150, -.300): q = np.array([abs(y)]); w.add(place(cord_wrap(-.0075, .0075, lambda v: .0100 + 0 * np.asarray(v, float), 'cord', d=.0019, n=36), np.diag([(float(deep(q)[0]) * 1.10 + .0012) / .0100, 1, (float(wide(q)[0]) + .0013) / .0100]), (float(cx(q)[0]) + .0008, y, 0)).outward())
    p = np.linspace(0, 1, 16); hw = .0085 * np.sin(np.clip(p * .9 + .1, 0, 1) * pi) ** .5; yy = .080 + .034 * p; zz = np.interp(yy, [0, .15], [.0195, .0190]) + .0002
    w.add(slab(np.c_[np.interp(yy, *YEW) - hw, yy, zz], np.c_[np.interp(yy, *YEW) + hw, yy, zz], lambda a, b: .0012 * np.sqrt(np.clip(1 - np.abs(2 * a - 1) ** 6, 0, 1)) + .0001, 'pearl', ncol=9, name='plate')); o_ = np.r_[np.c_[np.interp(yy, *YEW) - hw - .0004, yy, zz + .0006], np.c_[np.interp(yy, *YEW) + hw + .0004, yy, zz + .0006][::-1]]; w.add(loop(o_, .0009, 'brass', n=6, up=(0, 0, 1.), name='rim')); [w.add(rivet((float(np.interp(a, *YEW)), a, .0207), (0, 0, 1), .0014, .0009, 'brass', n=8)) for a in (.0865, .1075)]


@arm('HeavyCrossbow', {'wood': st.wood('walnut', worn=.7), 'steel': st.steel(tone=.62, hue='bcbab6', dark='201e1d', rough=.34, scale=.8, hammer=4e-5, rust=.08, pits=.3, edge=0), 'iron': IRON, 'bone': st.bone(polish=.7), 'rope': st.cord('8a7450', '2c2012', twist=700), 'string': st.cord('b8a884', '4a3c26', twist=900), 'leather': DARKL, 'brass': BRASS}, near=(.02, .39), far=(-.20, .10), levels=dict(most=(26000, 4400)))
def crossbow(w):
    """A siege arbalest cut down for the shoulder: forged steel prod lashed through a walnut tiller, bone nut, long iron tickler, toothed rack and hand crank to span it, stirrup at the nose."""
    # tiller. +z is its top; the bolt lies on z = .031
    ys = np.array([-.190, -.186, -.165, -.130, -.105, -.080, -.040, 0, .050, .100, .150, .200, .260, .300, .336, .342]); hx = pw(ys, (-.19, .0195), (-.165, .0235), (-.12, .0225), (-.08, .0215), (0, .0205), (.1, .0215), (.2, .0225), (.30, .0230), (.342, .0205)); top = pw(ys, (-.19, .028), (-.165, .036), (-.11, .0300), (-.07, .0235), (-.03, .0225), (.02, .0250), (.05, .0272), (.342, .0272)); bot = pw(ys, (-.19, -.066), (-.165, -.078), (-.120, -.062), (-.080, -.030), (-.03, -.0235), (.1, -.0240), (.2, -.0300), (.29, -.0290), (.342, -.0200)); yq = np.linspace(-.190, .342, 90); I = lambda q: pw(yq, *zip(ys, q)); hx, top, bot = I(hx), I(top), I(bot); u = u_ = ring(48, 1, 1, 4.4, turn=pi / 48); P = np.stack([np.stack([u[:, 0] * a, np.full(48, y), (t + b) / 2 + u[:, 1] * (t - b) / 2], 1) for a, y, t, b in zip(hx, yq, top, bot)]); w.add(Part(ends(P, (.004, .003)), 'wood', name='tiller', crease=36).outward())
    # groove: two rails of bone with the channel between them
    for s in (1, -1): w.add(block([(s * .0095, .085, .0280), (s * .0095, .200, .0280), (s * .0095, .338, .0280)], [(.0040, .0028)] * 3, 'bone', p=5, soft=.001, name='rail', up=(0, 0, 1.)))
    [w.add(rivet((s * .0095, y, .0306), (0, 0, 1), .0018, .0010, 'brass', n=8)) for s in (1, -1) for y in (.100, .160, .220, .280, .326)]
    # nut in its iron cheeks
    t = np.arange(30) / 30 * TAU; r = np.full(30, .0150); r[(t > 1.25) & (t < 1.75)] = .0105; prof = np.c_[r * np.cos(t), r * np.sin(t)]; w.add(Part(ends(np.stack([np.stack([np.full(30, x), .0655 + prof[:, 0], .0210 + prof[:, 1]], 1) for x in (-.0118, -.0110, 0, .0110, .0118)]), (0, 0)), 'bone', name='nut', crease=30).outward())
    for s in (1, -1): w.add(block([(s * .0222, .030, .0085), (s * .0226, .065, .0085), (s * .0226, .102, .0085)], [(.0022, .0115), (.0022, .0150), (.0022, .0105)], 'iron', p=5, soft=.0012, name='cheek', up=(0, 0, 1.))); [w.add(rivet((s * .0246, y, .0085), (s, 0, 0), .0042, .0026, 'iron', n=12)) for y in (.040, .092)]; w.add(rivet((s * .0246, .0655, .0150), (s, 0, 0), .0052, .0036, 'brass', n=14))
    # tickler
    w.add(tube(spline([(0, .046, -.018), (0, .030, -.030), (0, -.010, -.044), (0, -.060, -.054), (0, -.105, -.076), (0, -.128, -.0790)], 60), pw(np.linspace(0, 1, 60), (0, .0052), (.5, .0042), (1, .0050)), 'iron', n=12, p=3, name='tickler', up=(1, 0, 0), flat=.7)); w.add(ball((0, -.130, -.0790), .0062, 'iron', n=14, m=9)); w.add(eye(.036, .056, .0232, .0010, 'iron', name='plate')) if False else None
    # prod: a deep steel spring, thickest at the lashing
    a = np.linspace(-1, 1, 90); X = .388 * a; q = np.abs(a); Y = .3315 - .0240 * q ** 2.0 + .006 * np.clip(q - .88, 0, 1) / .12; Hz = pw(q, (0, .0240), (.3, .0240), (.6, .0190), (.85, .0128), (.95, .0100), (1, .0074)); Hy = pw(q, (0, .0108), (.3, .0108), (.6, .0084), (.85, .0060), (.95, .0062), (1, .0044)); u = ring(26, 1, 1, 4.6, turn=pi / 26); w.add(sweep(np.c_[X, Y, 0 * X + .0040], np.stack([u[None, :, 0] * Hy[:, None], u[None, :, 1] * Hz[:, None]], 2), 'steel', up=(0, 0, 1.), cap=(.003, .003), name='prod', crease=30))
    for s in (1, -1): x = .372; w.add(block([(s * (x - .016), .3095, .0040), (s * (x + .002), .3085, .0040), (s * (x + .013), .3160, .0040)], [(.0088, .0122), (.0105, .0126), (.0060, .0090)], 'steel', p=3.6, soft=.002, name='tip', up=(0, 0, 1.)))
    # string: twisted, drawn to the nut, served in the middle
    f = np.linspace(0, 1, 60)
    for s in (1, -1):
        A, B = np.array((s * .3700, .2990, .0080)), np.array((s * .0130, .0790, .0330)); path = A + (B - A) * f[:, None]; d = (B - A) / np.linalg.norm(B - A); e1 = np.cross(d, (0, 0, 1.)); e1 /= np.linalg.norm(e1); e2 = np.cross(d, e1); [w.add(tube(path + (np.cos(f * 90 + p)[:, None] * e1 + np.sin(f * 90 + p)[:, None] * e2) * .0017, .0021, 'string', n=6, name='cord')) for p in (0, TAU / 3, 2 * TAU / 3)]; g = np.linspace(0, TAU, 26, False); w.add(loop(np.c_[np.full(26, s * .3700) + .0030 * np.cos(g) * 0, .3090 + .0125 * np.cos(g), .0040 + .0150 * np.sin(g)], .0024, 'string', n=7, up=(1., 0, 0), name='loop'))
    w.add(tube(np.array([(-.034, .0915, .0316), (-.013, .0785, .0332), (0, .0755, .0334), (.013, .0785, .0332), (.034, .0915, .0316)]), .0046, 'rope', n=10, name='serving'))
    # lashing: rope bridle crossing over the prod, through a hole in the tiller
    for s in (1, -1):
        for k in range(5): o = (k - 2) * .0056; g = np.linspace(0, TAU, 34, False); w.add(loop(np.c_[s * (.0268 + .0052 * np.cos(g) + .0008 * k) + o * 0 + s * (.006 + .0055 * k) * (np.sin(g) * .28), .3150 + .0275 * np.cos(g) , .0040 + (.0268 + .001 * (k % 2)) * np.sin(g)] + (s * (k * .0048), 0, 0), .0030, 'rope', n=7, up=(1., 0, 0), name='bridle'))
    w.add(block([(-.0265, .2905, .004), (0, .2905, .004), (.0265, .2905, .004)], [(.0050, .0190)] * 3, 'iron', p=4, soft=.002, name='wedge', up=(0, 0, 1.)))
    # nose: iron cap and stirrup
    w.add(block([(0, .334, .0030), (0, .3490, .0030)], [(.0235, .0265), (.0215, .0245)], 'iron', p=4.4, soft=.003, name='cap', up=(0, 0, 1.))); w.add(tube(spline([(0, .344, .0300), (0, .356, .0390), (0, .374, .0360), (0, .3800, .0180), (0, .3805, -.0100), (0, .374, -.0290), (0, .356, -.0320), (0, .344, -.0240)], 70) * (1, 1, 1), .0052, 'iron', n=12, p=3, name='stirrup', up=(1, 0, 0)))
    # rack and crank on the left side; axle through the tiller
    yy = np.linspace(-.060, .170, 116); teeth = .0018 * (np.abs(((yy * 100) % 1) - .5) * 4 - 1); w.add(slab(np.c_[0 * yy - .0262, yy, 0 * yy - .0145 - .0050 + 0 * teeth], np.c_[0 * yy - .0262, yy, -.0145 + .0050 + teeth], lambda a_, b: .0024 + 0 * a_, 'steel', ncol=5, flat=((0, 0, 1), (0, 1, 0)), name='rack')); w.add(block([(-.0232, .118, -.0130), (-.0320, .118, -.0130)], [(.0155, .0160), (.0140, .0145)], 'iron', p=6, soft=.0015, name='gearbox', up=(0, 0, 1.)))
    A = rot((0, 0, 1), 90); w.add(place(lathe(round_corners([(0, .0325), (.0095, .0325), (.0105, .0345), (.0105, .0385), (.0060, .0400), (.0060, .0460), (0, .0470)], [0, .001, .001, .001, .001, .001, 0], 3), 'brass', n=26, name='axle'), A, (0, .118, -.0130)))
    w.add(block([(-.0430, .118, -.0130), (-.0430, .095, -.0310), (-.0430, .072, -.0480)], [(.0024, .0062), (.0020, .0046), (.0024, .0054)], 'iron', p=4, soft=.001, name='crank', up=(1., 0, 0))); w.add(place(lathe(round_corners([(0, .0410), (.0045, .0415), (.0060, .0470), (.0072, .0560), (.0066, .0680), (.0040, .0720), (0, .0722)], [0, .001, .002, .004, .002, .001, 0], 4), 'wood', n=22, name='handle'), A, (0, .072, -.0480)))
    w.add(tube(np.array([(-.0262, .165, -.0145), (-.0262, .172, .010), (-.0240, .168, .030)]), np.array([.0040, .0036, .0022]), 'iron', n=9, name='hook'))
    # butt: iron plate; leather on the wrist
    w.add(block([(0, -.1855, -.0195), (0, -.1935, -.0195)], [(.0215, .0500), (.0200, .0480)], 'iron', p=3.6, soft=.002, name='butt', up=(0, 0, 1.))); [w.add(rivet((0, -.1945, z), (0, -1, 0), .0040, .0022, 'iron', n=12)) for z in (.010, -.052)]
    yl = np.linspace(-.064, .014, 90); f = ((yl + .064) / .0156) % 1; e = .0010 + .0013 * np.where(f < .12, f / .12, 1 - .45 * ((f - .12) / .88) ** 2); e[[0, -1]] = -.0006; hx, top, bot = (np.interp(yl, yq, q) for q in (hx, top, bot)); P = np.stack([np.stack([u_[:, 0] * (a + k), np.full(48, y) + .0030 * u_[:, 0] * (abs(y + .025) < .036), (t + b) / 2 + u_[:, 1] * ((t - b) / 2 + k)], 1) for a, y, t, b, k in zip(hx, yl, top, bot, e)]); w.add(Part(P, 'leather', name='wrap', crease=40).outward())
from arms.relics import ball


def fletch(w, y0, y1, r, high, mats, turn=0., n=3, lean=.10, cut='shield'):
    """Three split feathers: a quill, a vane that waves and splits, set a little off the line so the shaft spins."""
    for k in range(n):
        a = turn + k * TAU / n; m = 46; v = np.linspace(0, 1, m); y = y0 + (y1 - y0) * v; h = high * (pw(v, (0, .55), (.05, .92), (.20, 1.), (.55, .82), (.85, .42), (1, .06)) if cut == 'shield' else pw(v, (0, .30), (.10, .78), (.35, 1.), (.7, .72), (1, .04))); rs = np.random.default_rng(int(turn * 100) + k + n); nick = np.zeros(m)
        for c in rs.uniform(.1, .85, 3): nick += rs.uniform(.10, .28) * np.exp(-((v - c) / .012) ** 2)
        h = h * (1 - nick); th = a + lean * (v - .5); q = np.linspace(0, 1, 7); wave = .0011 * np.sin(v * 13 + k * 2)[:, None] * q[None]; rad = r + h[:, None] * q[None]; c, s = np.cos(th)[:, None], np.sin(th)[:, None]; Yb = y[:, None] - .30 * h[:, None] * q[None]; e = .00042 * (1 - .6 * q)[None]; F = np.stack([rad * c - (wave + e) * s, Yb, rad * s + (wave + e) * c], 2); K = np.stack([rad * c - (wave - e) * s, Yb, rad * s + (wave - e) * c], 2); w.add(Part(np.concatenate([F, K[:, ::-1]], 1), mats[k % len(mats)], name='vane', crease=50, charts=None).outward()); w.add(tube(np.c_[(r + .0003) * np.cos(th), y, (r + .0003) * np.sin(th)], np.linspace(.0011, .0006, m), 'quill', n=6, name='quill'))


def feather(tone, dark, bars=.6):
    """Vane: fine barbs swept back, dark bars across."""
    def go(d):
        P, sd = d['P'], d['seed']; rr = np.hypot(P[:, 0], P[:, 2]); s = P[:, 1] + .30 * rr; g = np.sin(s * TAU * 1400 + 2 * fbm(P + sd, 300, 3, .6)); b = step(np.sin(s * TAU * 42 + 1.2 * fbm(P - sd, 60, 3, .6)), .15, .5) * bars; o = st.base(d) if hasattr(st, 'base') else st.cloth('8a8070')(d); n = fbm(P + sd, 160, 4, .6); o['col'] = mix(lin(tone), lin(dark), np.clip(b + .20 * n + .10 * g, 0, 1)); o['H'] = 3e-5 * g; o['rough'] = .74 + .06 * g; o['metal'] = 0 * g; return o
    return go


def nock(w, y, r, mat, d=1):
    """The slot end of a shaft: two horns with the string's gap between them."""
    w.add(collar(y + .0100, y + .0140, r * 1.22, r * 1.22, 'thread', lip=.0002)); w.add(lathe(round_corners([(r, y + .0160), (r * 1.10, y + .010), (r * 1.10, y + .0075), (0, y + .0074)], [0, .001, .0005, 0], 3), mat, n=18, name='nock')); [w.add(block([(s * r * .66, y + .0085, 0), (s * r * .74, y + .0040, 0), (s * r * .70, y, 0)], [(r * .34, r * .80), (r * .34, r * .78), (r * .22, r * .50)], mat, p=2.6, soft=r * .14, n=14, name='horn', up=(0, 0, 1.))) for s in (1, -1)]


def swell(*pts):
    """A head's outline drawn through its points in one smooth curve, so its four faces swell and taper without a step."""
    q = np.array(pts, float); from scipy.interpolate import PchipInterpolator as pc; y = np.linspace(q[0, 1], q[-1, 1], 22); return np.c_[pc(q[:, 1], q[:, 0])(y), y]


@arm('IronArrow', {'wood': st.wood('ash', worn=.5), 'iron': st.steel(tone=.40, hue='bab6b0', dark='1c1a19', rough=.44, scale=.6, hammer=3e-5, rust=.16, pits=.5), 'grey': feather('8c8578', '3a352e'), 'cock': feather('8a3a26', '2c100a', .3), 'quill': st.bone('d8ccb0'), 'thread': st.cord('4a3a28', twist=1600)}, size=1024, near=(-.38, -.22), far=(.26, .41), levels=dict(most=(7000, 1100)))
def iron_arrow(w):
    """The guild's issue: ash shaft, socketed bodkin, grey goose with one russet cock feather."""
    r = .0044; w.add(lathe([(0, -.3600), (r, -.3600), (r, -.20), (r * 1.06, 0), (r, .20), (r * .92, .3350), (0, .3352)], 'wood', n=16, name='shaft', tol=.3)); nock(w, -.3750, r, 'wood'); fletch(w, -.350, -.262, r, .0125, ('cock', 'grey', 'grey'), turn=pi / 2); [w.add(cord_wrap(a, b, lambda v: r + .0001 + 0 * np.asarray(v, float), 'thread', d=.0011, n=14)) for a, b in ((-.3560, -.3490), (-.2640, -.2550))]
    w.add(lathe(round_corners([(r * .9, .3180), (.0060, .3182), (.0062, .3210), (.0052, .3240), (.0044, .3440), (.0040, .3520)], [0, .0004, .001, .002, .003, 0], 3), 'iron', n=20, name='socket'), facet_pommel(swell((.0034, .3440), (.0044, .3510), (.0066, .3590), (.0074, .3660), (.0062, .3790), (.0040, .3950), (.0014, .4070), (0, .4100)), 4, 'iron', n=6, crease=24, name='bodkin'), lathe(round_corners([(.0036, .3470), (.0054, .3474), (.0056, .3490), (.0054, .3506), (.0036, .3510)], [0, .0006, .0006, .0006, 0], 3), 'iron', n=18, name='bead'))


@arm('Arrow', {'wood': st.wood('ash', worn=.4), 'steel': BRIGHT, 'white': feather('c8c0ae', '6a5e4c', .35), 'cock': feather('2f4a3a', '101a14', .4), 'quill': st.bone('d8ccb0'), 'thread': st.cord('7a2a20', '240a08', twist=1600), 'crest': st.paint_over(st.wood('ash', worn=.4), '27402f', hold=1.6, chip=.1)}, size=1024, near=(-.395, -.20), far=(.28, .44), levels=dict(most=(7000, 1100)))
def arrow(w):
    """A broadhead: barbed, ground bright, its shaft crested in green under white goose."""
    r = .0046; w.add(lathe([(0, -.3740), (r, -.3740), (r, -.20), (r * 1.08, 0), (r, .20), (r * .92, .3500), (0, .3502)], 'wood', n=16, name='shaft', tol=.3)); nock(w, -.3900, r, 'wood'); fletch(w, -.364, -.248, r, .0200, ('cock', 'white', 'white'), turn=pi / 2, cut='low'); [w.add(cord_wrap(a, b, lambda v: r + .0001 + 0 * np.asarray(v, float), 'thread', d=.0011, n=14)) for a, b in ((-.3720, -.3630), (-.2500, -.2380), (.3140, .3280))]
    w.add(lathe([(r * 1.01, -.2350), (r * 1.05, -.2340), (r * 1.05, -.2100), (r * 1.01, -.2090)], 'crest', n=16, name='crest'), lathe([(r * 1.01, -.2050), (r * 1.05, -.2045), (r * 1.05, -.1990), (r * 1.01, -.1985)], 'crest', n=16, name='crest'))
    w.add(lathe(round_corners([(r * .9, .3250), (.0062, .3252), (.0064, .3280), (.0054, .3320), (.0046, .3600), (.0030, .3850), (0, .4000)], [0, .0004, .001, .002, .004, .003, 0], 3), 'steel', n=18, name='socket'))
    v = np.linspace(0, 1, 34); y = .352 + .088 * v; o = pw(v, (0, .0148), (.10, .0156), (.30, .0128), (.70, .0062), (1, .0002))
    for s in (1, -1): inn = np.where(v < .20, .0030 + .0070 * np.clip(1 - v / .20, 0, 1) ** 1.2, 0.); w.add(slab(np.c_[s * inn, y - .0 * v, 0 * v], np.c_[s * o, y - .0110 * (1 - v) ** 3, 0 * v], lambda a, b: .0016 * (1 - a) ** .7 * (1 - .4 * b) + .00012, 'steel', ncol=10, name='barb', crease=20))


@arm('Bolt', {'wood': st.wood('oak', worn=.5), 'iron': st.steel(tone=.40, hue='b8b4ae', dark='1b1918', rough=.45, scale=.7, hammer=5e-5, rust=.16, pits=.5), 'vane': st.leather('8a6a40', '3a2612', 'b89868', grain=.7), 'quill': st.leather('5a4024'), 'thread': st.cord('3a2c1c', twist=1400), 'brass': BRASS}, size=1024, near=(-.245, -.10), far=(.14, .275), levels=dict(most=(7000, 1100)))
def bolt(w):
    """A quarrel for the arbalest: stubby oak, thick as a finger, stiff hide vanes and a square armour-breaking head."""
    r = .0074; w.add(lathe([(0, -.2385), (r * .92, -.2380), (r * .98, -.232), (r, -.10), (r * 1.06, 0), (r * .96, .12), (r * .86, .2080), (0, .2082)], 'wood', n=18, name='shaft', tol=.3)); w.add(collar(-.2420, -.2300, r * 1.10, r * 1.10, 'brass', lip=.0005))
    for k in range(3): a = pi / 2 + k * TAU / 3; v = np.linspace(0, 1, 26); h = .0290 * pw(v, (0, .80), (.10, 1.), (.45, .88), (1, .10)); y = -.224 + .096 * v; c, s = cos(a), sin(a); w.add(slab(np.c_[(r * .9) * c + 0 * v, y, (r * .9) * s + 0 * v], np.c_[(r + h) * c, y - .010 * h / .03, (r + h) * s], lambda p, q: .0011 * (1 - .45 * p), 'vane', ncol=8, flat=((c, 0, s), (0, 1, 0)), name='vane'))
    [w.add(cord_wrap(a, b, lambda v: r + .0002 + 0 * np.asarray(v, float), 'thread', d=.0015, n=16)) for a, b in ((-.2290, -.2230), (-.1300, -.1180), (.1560, .1660))]
    w.add(lathe(round_corners([(r * .9, .1650), (.0098, .1652), (.0102, .1690), (.0088, .1740), (.0074, .2000), (.0070, .2100)], [0, .0006, .002, .003, .004, 0], 3), 'iron', n=20, name='socket'), facet_pommel(swell((.0060, .1990), (.0078, .2080), (.0118, .2170), (.0131, .2250), (.0114, .2400), (.0074, .2560), (.0026, .2690), (0, .2730)), 4, 'iron', n=7, crease=24, name='head'), lathe(round_corners([(.0066, .2040), (.0092, .2046), (.0096, .2068), (.0092, .2090), (.0066, .2096)], [0, .0009, .0009, .0009, 0], 3), 'iron', n=20, name='bead'))
