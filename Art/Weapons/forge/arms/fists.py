"""What is worn on the fist. Frame of the hand bone: +y to the knuckles, +x out of the back of the hand, -z to the thumb. Everything is laid over
the player's own closed fist (fist.npz, made by bodyfist.py), measured by rays, so it neither floats nor lets the hand through."""
import os
from arms.kit import *
from arms.relics import ball
from smith import torus
_c = {}; HAND = None; FOR = ''      # another hand to lay it over (fp.py); the weapon being made, for the room it leaves for gloves
SIZE = lambda: 1.35 if HAND is None else 1.      # drawn on the body's hand at the first-person hand's size (bodyfist.py, BIG), then brought up to its own
def worn(name): global FOR; FOR = name; HAND is None and _c.clear()
AX = lambda y: np.interp(y, [-.10, 0, .05, .09], [.002, .002, -.004, -.010])


def _hand():
    if not _c:
        import trimesh; from scipy.ndimage import gaussian_filter; q = np.load(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'fist.npz')) if HAND is None else dict(v=HAND[0], f=HAND[1]); M = trimesh.Trimesh(q['v'], q['f'], process=False); Y = np.linspace(-.095, .100, 66); A = np.arange(96) / 96 * TAU; R = np.zeros((66, 96)); o, d, at = [], [], []
        for i, y in enumerate(Y):
            for j, a in enumerate(A): o.append((AX(y) + .3 * cos(a), y, .3 * sin(a))); d.append((-cos(a), 0, -sin(a))); at.append((i, j))
        p, r, _ = M.ray.intersects_location(np.array(o), np.array(d), multiple_hits=False); at = np.array(at)[r]; R[at[:, 0], at[:, 1]] = .3 - np.linalg.norm(p - np.array(o)[r], axis=1); _c['r'] = (Y, gaussian_filter(np.maximum(R, .02), (1.6, 2.2), mode=('nearest', 'wrap')))
        X = np.linspace(-.030, .030, 40); Z = np.linspace(-.075, .085, 90); g = np.array([(x, .3, z) for x in X for z in Z]); p, r, _ = M.ray.intersects_location(g, np.tile((0, -1., 0), (len(g), 1)), multiple_hits=False); F = np.full(len(g), .060); F[r] = p[:, 1]; _c['f'] = (X, Z, gaussian_filter(F.reshape(40, 90), (1.5, 1.5), mode='nearest'))
        if HAND is None: import fp; _c['r'] = (Y, _c['r'][1] + fp.room(FOR, q)); _c['f'] = (X, Z, _c['f'][2] + np.clip(gaussian_filter(q['N'].astype(float), (2, 2.5), mode='nearest'), .0012, .0068))
    return _c


def skin_r(y, a):
    """How far the hand's surface is from its own middle line, at height y, looking to angle a (0 the back, -90 thumb side, 180 the palm)."""
    from scipy.ndimage import map_coordinates; Y, R = _hand()['r']; y, a = np.broadcast_arrays(np.asarray(y, float), np.asarray(a, float)); s = y.shape; y, a = np.atleast_1d(y), np.atleast_1d(a); return map_coordinates(np.concatenate([R, R[:, :1]], 1), [np.clip((y - Y[0]) / (Y[1] - Y[0]), 0, 65), (a % TAU) / TAU * 96], order=1, mode='nearest').reshape(s)
def on(y, a, off=0.): y, a = np.broadcast_arrays(np.asarray(y, float), np.asarray(a, float)); r = skin_r(y, a) + off; return np.stack([AX(y) + r * np.cos(a), y, r * np.sin(a)], -1)
def front(x, z):
    from scipy.ndimage import map_coordinates; X, Z, F = _hand()['f']; x, z = np.broadcast_arrays(np.asarray(x, float), np.asarray(z, float)); s = x.shape; x, z = np.atleast_1d(x), np.atleast_1d(z); return map_coordinates(F, [np.clip((x - X[0]) / (X[1] - X[0]), 0, 39), np.clip((z - Z[0]) / (Z[1] - Z[0]), 0, 89)], order=1, mode='nearest').reshape(s)
D = pi / 180


def shell(ys, a0, a1, off, th, mat, k=34, name='plate', crease=34, soft=.0025, closed=False, wobble=None):
    """A plate that follows the hand between two heights and two angles. off(t, u): how far it stands off; a0, a1: numbers or functions of t."""
    m = len(ys); t = np.linspace(0, 1, m); f = lambda q: np.broadcast_to(np.asarray(q(t) if callable(q) else q, float), (m,)); u = np.linspace(0, 1, k); A = f(a0)[:, None] + (f(a1) - f(a0))[:, None] * u[None]; T = np.broadcast_to(t[:, None], A.shape); U = np.broadcast_to(u[None], A.shape); y = np.asarray(ys, float)[:, None] + (wobble(T, U) if wobble else 0) + 0 * A; O = off(T, U) if callable(off) else off + 0 * A; L = ys[-1] - ys[0]; e = np.minimum(np.minimum(T, 1 - T) * abs(L), 1 if closed else np.minimum(U, 1 - U) * .06) / soft; h = th * np.sqrt(np.clip(1 - (1 - np.clip(e, 0, 1)) ** 2, .02, 1)); F, K = on(y, A, O + h), on(y, A, O)
    if closed: P = np.concatenate([F[:, :-1], F[:1, :-1] * 0 + F[-1:, :-1]]); P = np.concatenate([F[:, :-1], K[::-1, :-1], F[:1, :-1]]); return Part(P, mat, name=name, crease=crease).outward()
    return Part(np.concatenate([F, K[:, ::-1]], 1), mat, name=name, crease=crease).outward()


def strap(w, y, off, wd, mat, metal, a0=-pi, a1=pi, tilt=0., buckle=None, th=.0018):
    """A leather strap round the hand, its end tucked, a buckle on the back or the side."""
    m = 9; ys = np.linspace(y - wd, y + wd, m); w.add(shell(ys, a0, a1, off, th, mat, k=74, name='strap', wobble=lambda T, U: tilt * np.sin((U - .5) * TAU)))
    if buckle is not None:
        a = buckle; p = on(y + tilt * np.sin(((a - a0) / (a1 - a0) - .5) * TAU), a, off + th + .0012); n = np.array((cos(a), 0, sin(a))); g = np.array((-sin(a), 0, cos(a))); k = ring(30, wd * 1.35, .0085, 5.); w.add(loop(p + k[:, :1] * np.array((0, 1., 0)) + k[:, 1:] * g, .0017, metal, n=7, up=n, name='buckle'), tube(np.array([p - g * .0085 + n * .0012, p + n * .0022, p + g * .0095 + n * .0014]), .0012, metal, n=6, name='tongue'))
        [w.add(rivet(on(y, a + s * .52, off + th), (cos(a + s * .52), 0, sin(a + s * .52)), .0032, .0018, metal, n=9)) for s in (1,)]


def runes(line):
    G = [[(-.5, -1), (-.5, 1), (.5, .3), (-.5, -.2)], [(-.5, -1), (0, 1), (.5, -1)], [(-.5, 1), (.5, 0), (-.5, -1)], [(0, -1), (0, 1), (.55, .45)], [(-.5, -1), (-.5, 1), (.5, 0), (.5, 1)], [(-.5, 1), (.5, 1), (-.5, -1), (.5, -1)]]
    for i, g in enumerate(G): c = (i - 2.5) * .315; line([(c + x * .20, y * .150) for x, y in g], .030)
RUNES = Mark(runes, (.0065, .0560), .0560, 0, 1.2, px=1400)
def flat_yz(d): P, N = d['P'], d['N']; return dict(P=np.stack([P[:, 2], P[:, 1], P[:, 0]], 1), N=np.stack([N[:, 2], N[:, 1], N[:, 0]], 1))
def runed(d): o = st.steel(tone=.42, hue='aeb2b8', dark='14161a', rough=.38, scale=.7, hammer=5e-5, rust=.05, pits=.3, edge=0, blue=.12)(d); k = RUNES(flat_yz(d)) * (d['N'][:, 0] > .35); o['H'] = o['H'] - 6.5e-4 * k; o['col'] = mix(o['col'], lin('0c1a1e'), k); o['metal'] = o['metal'] * (1 - k); o['glow'] = lin('4fe0e8')[None] * (step(k, .55, 1.) * .55)[:, None]; return o
PALM = lambda a: ease(np.abs((a + pi) % TAU - pi), 95 * D, 140 * D)      # 1 in the palm, 0 on the back
KN = ((-.0356, .088, 'index'), (-.0079, .0850, 'middle'), (.0186, .0870, 'ring'), (.0412, .0880, 'little'))
OWN = ((-.0426, .0880, 'index'), (-.0074, .0850, 'middle'), (.0278, .0880, 'ring'), (.0556, .0860, 'little'))      # the body's own
STUD = (.0153, .0916, .0630), .0096      # the bone stud on the little knuckle of the Hollow Hunter's glove, and the room round it
def boss(y, a, off):
    """off, but swelling out over that stud."""
    (x, _, z), q = STUD; x = x - AX(.0916); R = np.hypot(x, z); return off + np.maximum(R + q - skin_r(y, a) - off, 0) * np.exp(-(R * np.sin(a - np.arctan2(z, x)) / .0185) ** 2) * ease(y, .0745, .0850)
def knuckles(): return KN if HAND is not None else OWN


@arm('Gauntlet', {'runed': runed, 'iron': st.steel(tone=.44, hue='b0b2b6', dark='17181b', rough=.40, scale=.7, hammer=7e-5, rust=.10, pits=.35, edge=0), 'edge': st.steel(tone=.66, hue='c2c4c8', dark='22242a', rough=.32, scale=.6, rust=.03, pits=.2, edge=0), 'leather': DARKL, 'lining': st.cloth('39424a', '12161a', weave=1900), 'silver': st.gilt('silver', tarnish=.6), 'stone': st.gem('2fb8c8', '06282e', light='58e8f0', power=1.)}, near=(-.10, .135), far=(-.10, .13), scale=SIZE)
def gauntlet(w):
    """A conduit worn, not held: a war gauntlet of dark iron, plate lapping plate from cuff to knuckle. Six runes are cut across the back of the hand, and they are lit."""
    worn('Gauntlet')
    a = 100 * D; w.add(shell(np.linspace(-.075, .070, 40), 0, TAU, lambda T, U: .0016 + .0010 * np.sin(T * 40) ** 2 * (T < .55), .0014, 'leather', k=73, closed=True, name='glove', wobble=lambda T, U: -(.030 if HAND is not None else .032) * PALM(U * TAU) * ease(T, .6, 1.)))
    # cuff: a bell in two plates, rolled at its mouth, ridged
    lo = -.092 if HAND is not None else -.074; ys = np.linspace(lo, .010, 34); fl = lambda T: .0055 + .0165 * (1 - T) ** 2.2; w.add(shell(ys, 0, TAU, lambda T, U: fl(T) + .0012 * np.exp(-((T - .30) / .035) ** 2) + .0012 * np.exp(-((T - .62) / .035) ** 2) + .0018 * np.exp(-((((U + .5) % 1) - .5) / .02) ** 2), .0021, 'iron', k=97, closed=True, name='cuff')); t = np.arange(90) / 90 * TAU
    w.add(loop(on(lo, t, .0232), .0036, 'edge', n=10, up=(0, 1., 0), name='roll'), shell(np.linspace(lo + .002, -.020, 14), 0, TAU, lambda T, U: .0040 + .0150 * (1 - T) ** 2.2, .0012, 'lining', k=65, closed=True, name='lining')); w.add(loop(on(.0095, t, .0068), .0022, 'edge', n=8, up=(0, 1., 0), name='bead'))
    for s in (1, -1): q = s * 90 * D; [w.add(rivet(on(y, q, float(fl(np.array((y - lo) / (.010 - lo)))) + .0020), (0, .15, s), .0046, .0030, 'edge', n=12)) for y in (lo + .022, -.016)]
    for q in np.arange(10) * TAU / 10 + .31: w.add(rivet(on(lo + .013, q, .0193), (cos(q), -.2, sin(q)), .0034, .0022, 'edge', n=10))
    # back of the hand: three lames, then the runed plate, then the knuckle plate
    lap = lambda hi: (lambda T, U: .0050 + .0030 * hi + .0016 * (1 - T) ** 2 + .0022 * np.exp(-((U - .5) / .05) ** 2))
    for i, (y0, y1) in enumerate(((.004, .022), (.017, .036))): w.add(shell(np.linspace(y0, y1, 12), -a, a, lap(1.2 - .5 * i), .0019, 'iron', k=60, name='lame', wobble=lambda T, U: -.0045 * (1 - np.abs(2 * U - 1)) * (1 - T))); [w.add(rivet(on((y0 + y1) / 2, s * 92 * D, .0104 - .0015 * i), (0, 0, s), .0036, .0024, 'edge', n=10)) for s in (1, -1)]
    w.add(shell(np.linspace(.031, .079, 30), -88 * D, 84 * D, lambda T, U: .0056 + .0012 * smooth(np.clip(T * 6, 0, 1)) * smooth(np.clip((1 - T) * 6, 0, 1)), .0022, 'runed', k=60, name='back', wobble=lambda T, U: -.0040 * (1 - np.abs(2 * U - 1)) * (1 - T)))
    kn = lambda T, U, z: sum(.0062 * np.exp(-((z - c) / .0105) ** 2) for c, _, _ in knuckles()) * np.sin(np.clip(T, 0, 1) * pi) ** .8
    ys = np.linspace(.074, .0995, 22); A0, A1 = -80 * D, 78 * D
    def ko(T, U): z = on(.086, A0 + (A1 - A0) * U)[..., 2]; o = .0068 + kn(T, U, z) + .0010 * (1 - T); return o if HAND is not None else boss(ys[0] + (ys[-1] - ys[0]) * T + rise(T, U), A0 + (A1 - A0) * U, o)
    rise = lambda T, U: (0. if HAND is not None else .0040) * np.exp(-((A0 + (A1 - A0) * U - 68 * D) / (13 * D)) ** 2) * T
    w.add(shell(ys, A0, A1, ko, .0022, 'iron', k=84, name='knuckles', wobble=rise))
    for z, y, _ in knuckles():      # a gadling on each knuckle: a four-sided spur, the ring one carries the stone
        x = float(front(0., 0.)) * 0 + .0; aa = float(np.clip(np.interp(z, on(.087, np.linspace(-80, 80, 90) * D)[:, 2], np.linspace(-80, 80, 90) * D), -58 * D, 58 * D)); p = on(.0868, aa, .0140); n = np.array((cos(aa), .35, sin(aa) * .6)); n /= np.linalg.norm(n); w.add(pyramid(tuple(p - n * .0010), tuple(n), .0086, .0125, 'edge', up=(0, 1, 0), flat=.12))
    from scipy.ndimage import gaussian_filter1d as gf
    # finger plates: three arched lames down the front of each closed finger, each tucked under the one before it, with a rolled lip
    for z, _, nm in knuckles():
        c = z * .96 + .0015; xx = np.linspace(-.022, .014, 30); fit = np.polynomial.Polynomial.fit(xx, gf(np.asarray(front(xx, np.full(30, c)), float), 2.), 2); under = lambda X: fit(np.clip(X, -.010, .012)) - 14. * np.clip(-.004 - X, 0, .03) ** 2; hw = .0148 if HAND is None else .0122
        for j, (x0, x1, up) in enumerate(((.0205, .0025, .0058), (.0070, -.0100, .0046), (-.0055, -.0230, .0034))):
            v = np.linspace(0, 1, 18)[:, None]; u = np.linspace(-1, 1, 25)[None]; X = x0 + (x1 - x0) * v - .0016 * (1 - u ** 2) * (v - .1); w_ = 1.05 * hw * (1 - .04 * j) * np.clip(1 - np.abs(2 * v - 1) ** 7, .0, 1) ** .30 * .55 + .45 * hw * (1 - .04 * j); Z = c + w_ * u; arch = .0040 * (1 - np.sqrt(1 - (.93 * u) ** 2)) / (1 - np.sqrt(1 - .93 ** 2)); Yp = under(X) + up - arch - .0068 * np.clip((X - .010) / .0105, 0, 1) ** 2 + .0010 * np.exp(-(u / .13) ** 2)
            lip = .0013 * np.exp(-((v - .91) / .055) ** 2) + .0007 * np.exp(-((np.abs(u) - .90) / .06) ** 2); th = (.0019 + lip) * np.sqrt(np.clip(1 - np.abs(2 * v - 1) ** 22, .03, 1)) * np.sqrt(np.clip(1 - np.abs(u) ** 22, .03, 1)); X, Yp, Z, th = np.broadcast_arrays(X, Yp, Z, th); w.add(Part(np.concatenate([np.stack([X, Yp + th, Z], 2), np.stack([X, Yp, Z], 2)[:, ::-1]], 1), 'iron', name='finger', crease=40).outward())
            for s in (1, -1): k = 12 + s * 8; w.add(rivet((float(X[5, k]), float(Yp[5, k] + th[5, k] - .0002), float(Z[5, k])), (0, 1, s * .55), .0021, .0014, 'edge', n=9))
    # stone on the wrist, straps on the palm side
    p = on(-.026, 0., .0098); T = aim((1., .10, 0), (0, 0, 1)); w.add(place(ball((0, 0, 0), .0098, 'stone', n=30, m=18, sy=.62), T, p), place(torus((0, 0, 0), .0106, .0022, 'silver', n=36, m=8), T, p), *[place(tube(np.array([(.0112 * cos(q), -.001, .0112 * sin(q)), (.0098 * cos(q), .0036, .0098 * sin(q)), (.0072 * cos(q), .0054, .0072 * sin(q))]), np.array([.0015, .0014, .0008]), 'silver', n=7, name='claw'), T, p) for q in np.arange(4) * TAU / 4 + .78])
    strap(w, .046, .0026, .0085, 'leather', 'silver', a0=95 * D, a1=265 * D, buckle=180 * D); strap(w, -.004, .0100, .0060, 'leather', 'silver', a0=90 * D, a1=270 * D, buckle=180 * D)


def wrapping(d):
    o = st.leather('5a3c26', '1c0f07', '96704c', grain=1.3)(d); return o


@arm('Cestus', {'hide': wrapping, 'pad': st.leather('38241a', '100906', '6a4a34'), 'iron': st.steel(tone=.44, hue='b6b0a8', dark='191715', rough=.42, scale=.8, hammer=1.2e-4, rust=.20, pits=.5, edge=0), 'steel': st.steel(tone=.68, hue='c2beb8', dark='24211f', rough=.32, scale=.6, rust=.06, pits=.25, edge=0), 'thread': st.cord('b89c6c', '4a3820', twist=1500), 'blood': st.cloth('5a1a16', '1c0605', weave=1600, stain=.7)}, near=(-.09, .15), far=(-.09, .15), scale=SIZE)
def cestus(w):
    """A pit fighter's hand: yards of greasy ox hide wound from wrist to knuckle, a rolled pad across the fist, and over it a bar of iron set with four studs."""
    worn('Cestus')
    # the winding, two layers that cross
    def wind(y0, y1, turns, wd, off, th, hand=1, ph=0., k=150, name='winding', mat='hide'):
        n = int(turns * 40); t = np.linspace(0, 1, n); a = hand * t * turns * TAU + ph; y = y0 + (y1 - y0) * t; u = np.linspace(-1, 1, 9); Y = y[:, None] + wd * u; A = a[:, None] + 0 * u; O = off + .0009 * np.sin(a * .5 + 1)[:, None] + .0008 * (u > .3) - .0004 * np.abs(u) ** 3 + .0005 * np.sin(a * 5)[:, None] * u; F, K = on(Y, A, O + th * np.sqrt(np.clip(1 - np.abs(u) ** 8, .05, 1))), on(Y, A, O - .0012); return Part(ends(np.concatenate([F, K[:, ::-1]], 1), (0, 0)), mat, name=name, crease=44).outward()
    palm = PALM; w.add(shell(np.linspace(-.080, .074, 36), 0, TAU, .0012, .0012, 'pad', k=65, closed=True, name='glove', wobble=lambda T, U: ease(T, .6, 1.) * ((.0250 if HAND is not None else .0275) - (.049 if HAND is not None else .058) * palm(U * TAU)))); w.add(wind(-.074, .040, 6.2, .0125, .0030, .0020)); w.add(wind(.052, -.050, 2.6, .0085, .0058, .0018, hand=-1, ph=1.2)); w.add(wind(-.078, -.062, 2., .0060, .0062, .0014, ph=.4, mat='blood', name='rag'))
    # pad: a rolled bolster bound over the front of the fist
    z = np.linspace(-.068, .080, 60); f = np.array([front(np.linspace(-.012, .010, 5), np.full(5, q)).max() for q in np.clip(z, -.056, .070)]); from scipy.ndimage import gaussian_filter1d as gf; f = gf(f, 6); path = np.stack([(.0025 if HAND is not None else .0045) + 0 * z - .004 * (np.abs((z - .006) / .074)) ** 2, f + .0040 - .014 * np.clip((np.abs((z - .006) / .074) - .62) / .38, 0, 1) ** 2, z], 1); r = ring(26, .0225, .0100, 2.8); w.add(sweep(path, r[None] * np.stack([1 - .12 * np.abs((z - .006) / .074) ** 3, 1 + .05 * np.sin(z * 260)], 1)[:, None], 'pad', up=(0, 1., 0), cap=(.005, .005), name='bolster', crease=60))
    # iron bar, curved like the row of knuckles
    q = (z[4:-4]); p2 = path[4:-4] + (0, .0100, 0); s = (q - .006) / .068; hw = .0165 * (1 - .22 * np.abs(s) ** 3); th = .0040 + .0012 * np.cos(np.clip(s, -1, 1) * pi * 3.9) ** 2; u = ring(24, 1, 1, 5., turn=pi / 24); w.add(sweep(p2, np.stack([u[None, :, 0] * hw[:, None], u[None, :, 1] * th[:, None]], 2), 'iron', up=(0, 1., 0), cap=(.002, .002), name='bar', crease=30))
    for i, zz in enumerate((-.0460, -.0110, .0240, .0585)): j = np.argmin(abs(q - zz)); c = p2[j]; w.add(place(lathe(round_corners([(0, .0002), (.0112, .0002), (.0112, .0026), (.0095, .0036), (0, .0036)], [0, .0004, .001, .0004, 0], 3), 'iron', n=26, name='seat'), None, c + (0, .0036, 0)), place(facet_pommel([(.0088, 0), (.0092, .0022), (.0072, .0085), (.0016, .0142), (0, .0146)], 4 if i % 2 == 0 else 4, 'steel', n=6, crease=14, name='stud', twist=0.), rot((0, 1, 0), 45), c + (0, .0066, 0)))
    for zz in (-.0285, .0065, .0415): j = np.argmin(abs(q - zz)); w.add(rivet(p2[j] + (0, .0044, 0), (0, 1, 0), .0042, .0028, 'steel', n=12))
    # what ties it down: ears of the bar, a thong through each, back along the hand; a lacing on the wrist
    for e, sg in ((0, -1), (-1, 1)):
        c = p2[e]
        for x in (.0085, -.0085):
            a1 = np.arctan2(sg * 1., .42 if x > 0 else -.35); P_ = np.array([c + (x, .0045, -sg * .004), c + (x * 1.1, .0010, sg * .0060), on(.074, a1, .0062), on(.055, a1 * .98, .0070), on(.036, a1 * .96, .0082), on(.016, a1 * .94, .0080)]); w.add(tube(spline([tuple(v) for v in P_], 40), .0021, 'thread', n=7, name='thong'))
    t = np.arange(60) / 60 * TAU; [w.add(loop(on(.0150 + .0044 * k + .0020 * np.sin(t + k), t, .0084), .0021, 'thread', n=7, up=(0, 1., 0), name='tie')) for k in (0, 1)]; g = np.linspace(0, 1, 22)
    for k in (1, -1): p0 = on(.0165, .2, .0095); w.add(tube(p0 + np.c_[.003 * np.sin(g * 5), -.032 * g * (1 + .3 * (k > 0)), k * .012 * g + .002 * np.sin(g * 7)], np.linspace(.0019, .0015, 22), 'thread', n=6, name='end'))
    w.add(ball(tuple(on(.0165, .2, .0095)), .0046, 'thread', n=14, m=9))


def claw_steel(d):
    o = st.steel(tone=.62, hue='bebab4', dark='1f1d1c', rough=.28, scale=.7, rust=.10, pits=.3, edge=.0020, bevel=None)(d); return o


@arm('Claws', {'steel': claw_steel, 'iron': st.steel(tone=.40, hue='b2aea8', dark='171614', rough=.42, scale=.8, hammer=9e-5, rust=.16, pits=.45, edge=0), 'leather': DARKL, 'strap': BROWN, 'brass': BRASS, 'thread': st.cord('8a7048', '302412')}, near=(.02, .32), far=(-.07, .12), scale=SIZE)
def claws(w):
    """Three hooked blades riveted to a plate over the back of the hand, strapped at palm and wrist. They go where the knuckles go."""
    worn('Claws'); corner = lambda T, U: -(0. if HAND is not None else .0150) * ease(U, .80, .98) * ease(T, .45, 1.)      # clear of the bone stud on a Hollow Hunter's little knuckle
    w.add(shell(np.linspace(-.062, .066, 34), 0, TAU, lambda T, U: .0014 + .0004 * np.sin(T * 60), .0014, 'leather', k=65, closed=True, name='glove', wobble=lambda T, U: -.026 * PALM(U * TAU) * ease(T, .6, 1.))); w.add(shell(np.linspace(-.060, -.010, 18), -125 * D, 125 * D, lambda T, U: .0038 + .0010 * np.sin(T * pi), .0034, 'strap', k=50, name='bracer')); t = np.linspace(-120, 120, 60) * D; [w.add(tube(on(y, t, .0074), .0010, 'thread', n=5, name='stitch')) for y in (-.0555, -.0145)]
    w.add(shell(np.linspace(-.006, .092, 40), lambda q: -np.interp(q, [0, .25, .7, 1], [34, 52, 78, 74]) * D, lambda q: np.interp(q, [0, .25, .7, 1], [36, 54, 76, 72]) * D, lambda T, U: .0044 + .0008 * np.sin(T * pi), .0026, 'iron', k=56, name='plate', wobble=corner)); w.add(shell(np.linspace(-.004, .090, 20), lambda q: -np.interp(q, [0, .25, .7, 1], [38, 57, 83, 79]) * D, lambda q: np.interp(q, [0, .25, .7, 1], [40, 59, 81, 77]) * D, .0024, .0022, 'strap', k=40, name='liner', wobble=corner))
    for i, (z, L) in enumerate(((-.0330, .292), (.0080, .311), (.0490, .287))):
        L = L if HAND is not None else L * .79      # on the body they end where the blow is read (sweepEnd)
        aa = float(np.interp(z, on(.075, np.linspace(-80, 80, 120) * D)[:, 2], np.linspace(-80, 80, 120) * D)); y = np.r_[np.linspace(.016, .112, 14), np.linspace(.118, L, 44)]; base = np.array([on(min(v, .092), aa * np.interp(v, [.016, .075], [.80, 1.]), .0100) for v in y]); s = np.clip((y - .092) / (L - .092), 0, 1); splay = (z - .008) * .32; cx = base[:, 0] + .0030 * s ** .5 + .012 * np.sin(s * pi * .9) - .034 * s ** 2.4; cz = base[:, 2] + splay * np.sin(s * pi * .55) - splay * .55 * s ** 2.5
        # width (across x) and thickness (across z) of the blade; the inner edge, to the palm, is ground
        W = pw(y, (.016, .0052), (.085, .0068), (.105, .0088), (.130, .0125), (min(.19, L - .060), .0118), (L - .045, .0078), (L - .012, .0030), (L, .0004)); H = pw(y, (.016, .0072), (.085, .0066), (.105, .0052), (.130, .0040), (min(.19, L - .045), .0034), (L - .03, .0022), (L, .0004)); g = ease(y, .100, .126); sq = ring(16, 1, 1, 5., turn=pi / 16); bl = np.stack([np.interp(np.arange(16) / 16 * TAU, *zip(*[(0, 1.), (.8, .90), (pi / 2, .30), (2.3, -.30), (pi, -1.12), (TAU - 2.3, -.30), (3 * pi / 2, .30), (TAU - .8, .90), (TAU, 1.)])), np.interp(np.arange(16) / 16 * TAU, *zip(*[(0, .62), (.8, .95), (pi / 2, 1.), (2.3, .72), (pi - .0, .0), (TAU - 2.3, -.72), (3 * pi / 2, -1.), (TAU - .8, -.95), (TAU, -.62)]))], 1); bl[0] = (1.0, .0); sec = sq * (1 - g[:, None, None]) + bl * g[:, None, None]; path = np.stack([cx, y, cz], 1); T_ = np.gradient(path, axis=0); T_ /= np.linalg.norm(T_, axis=1, keepdims=True); Zv = np.array((0, 0, 1.)) - T_ * T_[:, 2:]; Zv /= np.linalg.norm(Zv, axis=1, keepdims=True); Xv = np.cross(T_, Zv); Xv *= np.sign(Xv[:, :1]); P = path[:, None] + Xv[:, None] * (sec[..., 0] * W[:, None])[..., None] + Zv[:, None] * (sec[..., 1] * H[:, None])[..., None]; w.add(Part(ends(P, (.002, .0004)), 'steel', name='claw', crease=22).outward())
        c = on(.094, aa, .0100); w.add(block([(cx[11] - .0005, .0800, cz[11]), (cx[12], .0930, cz[12]), (cx[13], .1060, cz[13])], [(.0105, .0098), (.0112, .0092), (.0104, .0072)], 'iron', p=4, soft=.002, name='knuckle', up=(0, 0, 1.))); [w.add(rivet((float(np.interp(v, y, cx)) + float(np.interp(v, y, W)) * .96, v, float(np.interp(v, y, cz))), (cos(aa * .5), 0, sin(aa * .5)), .0046, .0030, 'brass', n=12)) for v in (.028, .058)]
    w.add(shell(np.linspace(.038, .050, 9), -66 * D, 66 * D, lambda T, U: .0165 - .0066 * np.abs(2 * U - 1) ** 6, .0024, 'iron', k=50, name='bridge')); [w.add(rivet(on(.044, s * 61 * D, .0140), (cos(s * 61 * D), 0, sin(s * 61 * D)), .0036, .0026, 'brass', n=10)) for s in (1, -1)]
    strap(w, .044, .0040, .0090, 'strap', 'brass', a0=62 * D, a1=298 * D, buckle=180 * D, th=.0022); strap(w, -.024, .0086, .0075, 'strap', 'brass', a0=0, a1=TAU, buckle=182 * D, th=.0020); strap(w, -.048, .0086, .0060, 'strap', 'brass', a0=0, a1=TAU, buckle=182 * D, th=.0020); [w.add(rivet(on(.044, s * 72 * D, .0074), (cos(s * 72 * D), 0, sin(s * 72 * D)), .0050, .0030, 'brass', n=12)) for s in (1, -1)]
