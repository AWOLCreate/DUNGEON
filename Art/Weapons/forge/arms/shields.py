"""Shields. The face looks to +z; the bar the hand closes on stands upright through the origin; both sides are built."""
from arms.kit import *
FRONT = np.stack([np.array((1., 0, 0)), np.array((0, 0, 1.)), np.array((0, -1., 0))], 1)      # +y of a turned part looks out of the face
BACK = np.stack([np.array((1., 0, 0)), np.array((0, 0, -1.)), np.array((0, 1., 0))], 1)


def plank(x0, x1, lo, hi, zf, th, mat, seed=0, soft=.0022, k=9, m=46, lift=0., name='plank'):
    """One board of the shield: straight sides, ends on the outline, its arrises worn round."""
    e = np.array([0, .25, .6, 1.]) * soft; w = x1 - x0; x = np.r_[x0 + e, np.linspace(x0 + soft, x1 - soft, k)[1:-1], (x1 - e)[::-1]]; v = np.linspace(0, 1, m); a, b = np.broadcast_to(lo(x), x.shape), np.broadcast_to(hi(x), x.shape); Y = a[None] + (b - a)[None] * v[:, None]; X = np.broadcast_to(x, Y.shape); C = np.stack([X, Y, zf(X, Y) + lift], 2); d = np.minimum(x - x0, x1 - x) / soft; h = th * (.62 + .38 * np.sqrt(np.clip(1 - (1 - np.clip(d, 0, 1)) ** 2, 0, 1)))
    return slab(C[:, 0], C[:, -1], lambda u, r: np.broadcast_to(h, u.shape), mat, us=(x - x0) / w, C=C, crease=40, name=name)


def band(p, q, width, zf, up, mat, m=50, th=.0016, k=9, name='band', ends_=.0, wave=0.):
    """A strap of iron or hide lying along the surface from p to q. up: how far its middle stands off the surface (sign: face or back)."""
    p, q = np.asarray(p, float), np.asarray(q, float); t = np.linspace(0, 1, m); c = p + (q - p) * t[:, None]; d = (q - p) / np.linalg.norm(q - p); n = np.array((-d[1], d[0])); u = np.linspace(-1, 1, k); W = width * (1 - ends_ * (np.clip((np.abs(t - .5) - .44) / .06, 0, 1)) ** 2); XY = c[:, None] + n * (W[:, None] * u[None])[..., None]; Z = zf(XY[..., 0], XY[..., 1]) + up + wave * np.sin(t * 9)[:, None]; C = np.concatenate([XY, Z[..., None]], 2); s = d[0] * n[1] - d[1] * n[0]
    return slab(C[:, 0], C[:, -1], lambda a, r: th * np.sqrt(np.clip(1 - np.abs(2 * a - 1) ** 7, 0, 1)) + .0002, mat, us=(u + 1) / 2, C=C, crease=34, flat=((n[0], n[1], 0), (d[0], d[1], 0)), name=name)


def rim(xy, zf, side, deep, mat, p=4., n=14, name='rim', dz=0.):
    c = np.asarray(xy, float); return loop(np.c_[c, zf(c[:, 0], c[:, 1]) + dz], side, mat, n=n, up=(0, 0, 1.), flat=deep / side, p=p, name=name, crease=34)


def studs(w, pts, zf, up, r, h, mat, d=1, n=12, facets=0): [w.add(rivet((x, y, float(zf(np.array(x), np.array(y))) + up), (0, 0, d), r, h, mat, n=n)) for x, y in pts]


def grip(w, half, back, iron, wrap, span=.082, wire=None, pitch=.0150, y0=0.):
    """The bar in the fist: forged ends riveted to the board, a wrapped middle."""
    p = spline([(0, span + .014, back + .002), (0, span + .010, back * .55), (0, span - .006, .006), (0, span - .026, 0), (0, 0, 0), (0, -span + .026, 0), (0, -span + .006, .006), (0, -span - .010, back * .55), (0, -span - .014, back + .002)], 80) + (0, y0, 0); r = pw(np.linspace(0, 1, 80), (0, half * 1.0), (.12, half * .80), (.24, half * .84), (.76, half * .84), (.88, half * .80), (1, half * 1.0)); w.add(tube(p, r, iron, n=16, p=2.6, up=(1., 0, 0), name='bar')); w.add(place(strap_wrap(-span + .032, span - .032, lambda v: half * .90 + 0 * np.asarray(v, float), wrap, pitch=pitch, lift=half * .11, n=34), None, (0, y0, 0))); [w.add(place(collar(a - .0035, a + .0035, half * 1.06, half * 1.06, iron, lip=.0006), None, (0, y0, 0))) for a in (-span + .030, span - .030)]
    for s in (1, -1): w.add(place(lathe(round_corners([(0, .0050), (.0150, .0046), (.0225, .0026), (.0235, 0), (.0235, -.001)], [0, .001, .001, .001, 0], 3), iron, n=30, sx=.80, name='plate'), BACK, (0, y0 + s * (span + .016), back + .0010))); [w.add(rivet((x, y0 + s * (span + .016) + dy, back - .0025), (0, 0, -1), .0034, .0022, iron, n=10)) for x, dy in ((.0125, 0), (-.0125, 0))]


def stand(w, d, held=()):
    """Everything but the bar set d further forward, so the knuckles of a closed hand (6 cm before the bar) clear the board."""
    w.parts = [p if any(p is h for h in held) else place(p, None, (0, 0, d)) for p in w.parts]


def guige(w, a, b, sag, zb, width, hide, metal, zf=None):
    """The shoulder strap, hanging slack against the back between two rings, with its buckle."""
    t = np.linspace(0, 1, 70); a, b = np.asarray(a, float), np.asarray(b, float); c = a + (b - a) * t[:, None]; c[:, 1] -= sag * 4 * t * (1 - t); d = np.gradient(c, axis=0); d /= np.linalg.norm(d, axis=1, keepdims=True); n = np.c_[-d[:, 1], d[:, 0]]; u = np.linspace(-1, 1, 7); XY = c[:, None] + n[:, None] * (width * u)[None, :, None]; zz = zb(XY[..., 0], XY[..., 1]) - .0040 - .0030 * np.sin(t * 11)[:, None] ** 2 + .0012 * u[None] * np.sin(t * 7)[:, None]; C = np.concatenate([XY, zz[..., None]], 2); w.add(slab(C[:, 0], C[:, -1], lambda q, r: .0012 * np.sqrt(np.clip(1 - np.abs(2 * q - 1) ** 6, 0, 1)) + .0002, hide, us=(u + 1) / 2, C=C, crease=40, name='strap'))
    for e in (a, b): z = float(zb(np.array(e[0]), np.array(e[1]))); w.add(place(loop(np.stack([(width + .0040) * np.cos(np.arange(30) / 30 * TAU), 0 * np.arange(30), .0090 * np.sin(np.arange(30) / 30 * TAU)], 1), .0022, metal, n=7, up=(0, 1., 0), name='ring'), BACK, (e[0], e[1] + .0040, z - .0042))); w.add(place(lathe(round_corners([(0, .0040), (.0050, .0036), (.0090, .0010), (.0092, -.001)], [0, .001, .001, 0], 3), metal, n=20, name='plate'), BACK, (e[0], e[1] + .0130, z)))
    i = 22; q, dd = c[i], d[i]; ang = np.arctan2(dd[1], dd[0]) * 180 / pi; z = float(zb(np.array(q[0]), np.array(q[1]))) - .0075; k = ring(34, width + .0045, .0095, 5.); w.add(place(loop(np.c_[k[:, 1], k[:, 0], 0 * k[:, 0]], .0019, metal, n=7, name='buckle'), rot((0, 0, 1), ang), (*q, z)), place(tube(np.array([(-.0095, 0, -.0008), (0, 0, -.0022), (.0100, 0, -.0012)]), .0013, metal, n=6, name='tongue'), rot((0, 0, 1), ang), (*q, z)))


def round_board(w, R, hole, n, zf, th, mat, seed=3, jitter=.0007):
    rs = np.random.default_rng(seed); x = np.linspace(-R, R, n + 1); x[1:-1] += rs.uniform(-.06, .06, n - 1) * R * 2 / n; x[0] += .0012; x[-1] -= .0012; top = lambda q: np.sqrt(np.maximum(R * R - q * q, 1e-7)); inn = lambda q: np.sqrt(np.maximum(hole * hole - q * q, 0))
    for a, b in zip(x[:-1], x[1:]):
        l = rs.uniform(-1, 1) * jitter
        if hole and a < hole and b > -hole:
            w.add(plank(a, b, inn, top, zf, th, mat, lift=l), plank(a, b, lambda q: -top(q), lambda q: -inn(q), zf, th, mat, lift=l))
        else: w.add(plank(a, b, lambda q: -top(q), top, zf, th, mat, lift=l))


def boss(prof, back, mat, n=56, lobes=None, name='boss', thick=.0022, at=(0, 0, 0)):
    """A bowl of iron, open behind: outside profile (radius, height above the face plane), turned back inside."""
    out = round_corners(prof, [0] + [.003] * (len(prof) - 2) + [0], 5); inn = np.array([(max(r - thick, 0), h - thick * (1.0 if r < prof[-1][0] * .85 else .5)) for r, h in out])[::-1]; return place(lathe(np.concatenate([out, inn[inn[:, 1] > back - 1]]), mat, n=n, lobes=lobes, name=name, crease=36), FRONT, at)


@arm('WoodenShield', {'wood': st.wood('ash', worn=.95, grain=1.3), 'hide': st.leather('8a7350', '3a2a18', 'b8a078', grain=1.4), 'iron': st.steel(tone=.46, hue='b8b2aa', dark='1b1918', rough=.44, scale=.8, hammer=1.1e-4, rust=.22, pits=.5, edge=0), 'thong': st.cord('b09a70', '4a3820'), 'leather': BROWN, 'bar': st.wood('ash', worn=.7)}, near=(-.28, .28), far=(-.28, .28))
def round_shield(w):
    """What a new hand is given: seven split boards butted edge to edge, rawhide laced round the rim, a hammered boss over the fist, one long bar behind."""
    R = .2700; zf = lambda x, y: .0675 - .055 * (x * x + y * y); round_board(w, R, .062, 7, zf, .0052, 'wood', seed=4)
    t = np.arange(120) / 120 * TAU; q = (R - .0010 + .0012 * np.sin(t * 7)); w.add(rim(np.c_[q * np.cos(t), q * np.sin(t)], zf, .0065, .0095, 'hide', p=2.8, n=14)); 
    for k in range(44): a = k * TAU / 44; c, s = cos(a), sin(a); b = a + .045; w.add(tube(spline([((R - .013) * c, (R - .013) * s, float(zf(np.array(R - .013), 0.)) + .0052), ((R - .005) * cos(b), (R - .005) * sin(b), float(zf(np.array(R), 0.)) + .0104), ((R + .0055) * cos(b), (R + .0055) * sin(b), float(zf(np.array(R), 0.)) + .002)], 12), .0016, 'thong', n=6, name='lace'))
    w.add(boss([(.0860, .0008), (.0850, .0030), (.0650, .0040), (.0600, .0080), (.0560, .0380), (.0400, .0660), (.0160, .0780), (0, .0800)][::-1], 0, 'iron', at=(0, 0, .0710))); studs(w, [(.0755 * cos(a), .0755 * sin(a)) for a in np.arange(6) * TAU / 6 + .3], zf, .0092, .0062, .0044, 'iron')
    # the bar behind: one long lath, thick at the fist, clenched with nails; wrapped where it is held
    # the boards stand 6 cm before the bar, clear of the knuckles
    yy = np.linspace(-.262, .262, 90); q = np.abs(yy); hw = pw(q, (0, .0146), (.085, .0146), (.125, .0150), (.20, .0132), (.262, .0095)); hz = pw(q, (0, .0144), (.082, .0140), (.122, .0090), (.2, .0062), (.262, .0040)); cz = pw(q, (0, .0060), (.082, .0070), (.122, .0480), (.142, .0528), (.20, .0530), (.262, .0540)); u = ring(26, 1, 1, 3.); T = np.stack([u[None, :, 0] * hw[:, None], u[None, :, 1] * hz[:, None]], 2); w.add(sweep(np.c_[0 * yy, yy, cz], T, 'bar', up=(0, 0, 1.), cap=(.002, .002), name='bar')); w.add(place(strap_wrap(-.074, .074, lambda v: .0148 + 0 * np.asarray(v, float), 'leather', pitch=.0160, lift=.0012, n=34), None, (0, 0, .0062)))
    [w.add(rivet((0, y, float(np.interp(abs(y), yy[45:], (cz - hz)[45:])) + .0004), (0, 0, -1), .0048, .0024, 'iron', n=10), rivet((0, y, float(zf(np.array(0.), np.array(y))) + .0052), (0, 0, 1), .0050, .0034, 'iron', n=12)) for y in (-.235, -.160, .160, .235)]
    # two cross battens, and a patch where something once came through
    for y in (.155, -.170): L = sqrt(.245 ** 2 - y * y); w.add(band((-L, y), (-.018, y), .0140, zf, -.0088, 'wood', th=.0036, m=24, name='batten'), band((.018, y), (L, y), .0140, zf, -.0088, 'wood', th=.0036, m=24, name='batten')); studs(w, [(s * L * f, y) for s in (1, -1) for f in (.35, .85)], zf, .0052, .0040, .0026, 'iron', n=10)
    w.add(band((.120, .060), (.182, .118), .0230, zf, .0062, 'iron', m=20, th=.0009, name='patch')); studs(w, [(.120 + .062 * f - g * .0165 * .68, .060 + .058 * f + g * .0165 * .73) for f in (.12, .88) for g in (1, -1)], zf, .0070, .0030, .0020, 'iron', n=8)


def field(d):
    """Quarters of worn paint over oak, a white line between."""
    P = d['P']; o = st.wood('oak', worn=.7)(d); r = np.hypot(P[:, 0], P[:, 1]); a = np.arctan2(P[:, 1], P[:, 0]); f = fbm(P + d['seed'] * 0, 9, 5, .6); g = fbm(P, 85, 4, .6); q = np.sin(2 * a) > 0; c = np.where(q[:, None], lin('22333e'), lin('857b62')); ln = step(np.minimum(np.abs(P[:, 0]), np.abs(P[:, 1])), .0068, .0010); c = mix(c, lin('c0b698'), ln * .0); rg = step(np.abs(r - .196), .0060, .0010); c = mix(c, lin('6a2a1c'), rg); leafy = step(np.abs(r - .138) , .0042, .0008); c = mix(c, lin('a8894c'), leafy * .85); front = d['N'][:, 2] > .3
    keep = step(.62 + .55 * f + .40 * g - 1.1 * d['cv'] - 1.0 * np.clip((r - .225) / .05, 0, 1), .22, .22) * front; o['col'] = mix(o['col'], c * (1 + .18 * g + .12 * f)[:, None], keep * .92); o['rough'] = o['rough'] * (1 - keep) + .55 * keep; o['H'] = o['H'] * (1 - .5 * keep) + 6e-5 * keep; return o


def quilt(tone='4a3626', deep='160d07', pale='7c5e42', pitch=.030):
    base = st.leather(tone, deep, pale)
    def go(d): o = base(d); P = d['P']; u, v = (P[:, 0] + P[:, 1]) / pitch, (P[:, 0] - P[:, 1]) / pitch; e = np.minimum(np.abs((u % 1) - .5), np.abs((v % 1) - .5)); k = np.exp(-(e / .05) ** 2); s = k * (np.sin((P[:, 0] + P[:, 1] * .3) * TAU * 260) > -.2); o['H'] = o['H'] - 9e-4 * np.exp(-(e / .11) ** 1.5) + 1.2e-4 * s; o['col'] = o['col'] * (1 - .45 * k)[:, None] + lin('a08a60') * (.5 * s * k)[:, None]; return o
    return go


@arm('Ward', {'wood': field, 'iron': st.steel(tone=.50, hue='bab6b0', dark='1b1a19', rough=.40, scale=.8, hammer=8e-5, rust=.12, pits=.4, edge=0), 'steel': st.steel(tone=.6, hue='c4c2be', dark='262423', rough=.42, scale=.7, hammer=1.2e-4, rust=.05, pits=.2, edge=0), 'pad': quilt(), 'leather': DARKL, 'strap': BROWN, 'brass': BRASS}, near=(-.28, .28), far=(-.28, .28))
def ward(w):
    """A sworn guard's round shield: domed oak under quartered paint, iron rim and four riveted arms, a peaked boss that has turned a great many blades."""
    R = .2690; zf = lambda x, y: .0980 - .52 * (x * x + y * y); round_board(w, R, .058, 7, zf, .0068, 'wood', seed=8, jitter=.0004); t = np.arange(132) / 132 * TAU; w.add(rim(np.c_[R * np.cos(t), R * np.sin(t)], zf, .0105, .0118, 'iron', p=4.4, n=18)); r2 = R - .0125; w.add(rim(np.c_[r2 * np.cos(t), r2 * np.sin(t)], zf, .0022, .0022, 'iron', p=2., n=8, dz=.0092, name='bead')); studs(w, [(R * cos(a), R * sin(a)) for a in np.arange(20) * TAU / 20 + .157], zf, .0114, .0052, .0036, 'brass')
    for k in range(4):
        a = k * TAU / 4; c, s = cos(a), sin(a); L = .176; m = 46; v = np.linspace(0, 1, m); rr = .070 + (.262 - .070) * v; hw = pw(v, (0, .0170), (.35, .0100), (.72, .0092), (.86, .0190), (.94, .0150), (1, .0060)); u = np.linspace(-1, 1, 11); XY = np.stack([rr[:, None] * c - hw[:, None] * u * s, rr[:, None] * s + hw[:, None] * u * c], 2); C = np.concatenate([XY, (zf(XY[..., 0], XY[..., 1]) + .0082 + .0016 * (1 - np.abs(u)))[..., None]], 2); w.add(slab(C[:, 0], C[:, -1], lambda q, r: .0017 * np.sqrt(np.clip(1 - np.abs(2 * q - 1) ** 7, 0, 1)) + .0002, 'iron', us=(u + 1) / 2, C=C, crease=24, flat=((-s, c, 0), (c, s, 0)), name='arm')); studs(w, [(x * c, x * s) for x in (.112, .165, .226)], zf, .0108, .0050, .0036, 'steel')
    w.add(boss([(.0830, .0004), (.0820, .0044), (.0660, .0060), (.0600, .0120), (.0560, .0340), (.0400, .0560), (.0200, .0660), (.0120, .0740), (.0050, .0860), (0, .0870)][::-1], 0, 'steel', at=(0, 0, .0985))); w.add(place(torus((0, .0135, 0), .0605, .0026, 'brass', n=64, m=8), FRONT, (0, 0, .0985))); studs(w, [(.0745 * cos(a), .0745 * sin(a)) for a in np.arange(8) * TAU / 8 + .39], zf, .0128, .0056, .0040, 'iron')
    # behind: quilted pad, bar, forearm strap, shoulder strap
    n, m = 72, 16; q = ring(n, .118, .150, 3.4); v = np.array([0, .3, .55, .75, .88, .96, 1., 1., .97, .88, .5, 0]); zz = np.array([.0120, .0120, .0118, .0112, .0098, .0070, .0040, .0010, 0, 0, 0, 0]); P = np.stack([np.c_[q * a, zf(q[:, 0] * a, q[:, 1] * a) - .0068 - h] for a, h in zip(v, zz)]); w.add(Part(P, 'pad', name='pad', crease=50).outward()); grip(w, .0172, .0715, 'iron', 'leather', span=.098, pitch=.0160)
    guige(w, (-.150, .165), (.150, .165), .060, lambda x, y: zf(x, y) - .0068, .0120, 'strap', 'brass'); [w.add(band((s * .150, -.105), (s * .150, .020), .0135, zf, -.0100, 'strap', m=20, th=.0012, name='strap')) for s in (1, -1)]; [studs(w, [(s * .150, y)], zf, -.0110, .0046, .0030, 'brass', d=-1) for s in (1, -1) for y in (-.092, .008)]
from smith import torus


@arm('Greatshield', {'wood': st.wood('oak', worn=1., grain=1.4), 'iron': st.steel(tone=.40, hue='b2ada6', dark='181615', rough=.48, scale=1., hammer=1.5e-4, rust=.20, pits=.55, edge=0), 'stud': st.steel(tone=.62, hue='bcb8b2', dark='201e1d', rough=.36, scale=.8, rust=.10, pits=.3, edge=0), 'leather': DARKL, 'pad': quilt('3c2c20', '120b06', '6e5440', .036), 'strap': st.leather('4c3422', '170d06', '80603f')}, near=(-.62, .62), far=(-.62, .62))
def bulwark(w):
    """A gate that is carried. Five oak beams strapped in black iron, a keel down the middle to split a charge, shod with two spikes so it can be planted and stood behind."""
    zf = lambda x, y: .0720 - .30 * x * x - .012 * (y / .6) ** 2; W = lambda y: np.interp(y, [-.60, -.42, .30, .60], [.300, .345, .3600, .3480]); top = lambda x: .5960 - .32 * np.clip(np.abs(x) - .20, 0, 1) ** 1.6 * 2.2 + .012 * np.cos(np.clip(np.abs(x) / .20, 0, 1) * pi / 2); bot = lambda x: -.5520 + 1.6 * np.clip(np.abs(x) - .17, 0, 1) ** 1.7
    xs = [-.352, -.216, -.072, .072, .216, .352]
    for i in range(5):
        a, b = xs[i], xs[i + 1]; p = plank(a, b, bot, top, zf, .0110, 'wood', soft=.0040, k=9, m=60, lift=(-.0010, .0008, 0, .0010, -.0006)[i])
        if i in (0, 4): s = -1 if i == 0 else 1; p = p.moved(lambda q, s=s: np.c_[np.where(np.abs(q[:, 0]) > .216, s * (.216 + (np.abs(q[:, 0]) - .216) * (W(q[:, 1]) - .010 - .216) / (.352 - .216)), q[:, 0]), q[:, 1], q[:, 2]]).outward()
        w.add(p)
    # outline for the rim
    n = 44; xt = np.linspace(.335, -.335, n); yt = top(xt); yl = np.linspace(.5480, -.4820, n)[1:-1]; xb = np.linspace(-.290, .290, n); yb = bot(xb); o = np.concatenate([np.c_[xt, yt], np.c_[-(W(yl) - .010), yl], np.c_[xb, yb], np.c_[W(yl[::-1]) - .010, yl[::-1]]]); o = np.concatenate([o, o[:1]]); from geo import resample as rs_; o = rs_(np.c_[o, 0 * o[:, 0]], 190)[:-1, :2]; k = np.array([1, 2, 3, 2, 1.]) / 9; o = np.stack([sum(np.roll(o[:, j], i - 2) * k[i] for i in range(5)) for j in (0, 1)], 1); w.add(rim(o, zf, .0125, .0165, 'iron', p=5., n=18)); d = np.roll(o, -1, 0) - np.roll(o, 1, 0); d /= np.linalg.norm(d, axis=1, keepdims=True); studs(w, [tuple(o[i]) for i in range(4, len(o), 9)], zf, .0163, .0064, .0044, 'stud', n=10)
    # straps
    for y, wd in ((.395, .0250), (-.330, .0250), (.060, .0280)): L = float(W(y)) - .024; w.add(band((-L, y), (L, y), wd, zf, .0134, 'iron', th=.0026, m=64, k=11, name='strap')); studs(w, [(x, y) for x in (-.300, -.255, -.175, -.115, .115, .175, .255, .300)], zf, .0158, .0092, .0070, 'stud', n=12)
    for x in (-.216, .216): w.add(band((x, -.500), (x, .560), .0200, zf, .0138, 'iron', th=.0024, m=70, k=9, name='upright')); studs(w, [(x, y) for y in (-.44, -.24, -.14, -.02, .14, .24, .31, .48)], zf, .0160, .0070, .0052, 'stud', n=10)
    # keel: a ridge of folded plate, widest at the middle
    yy = np.linspace(-.545, .590, 90); hw = pw(yy, (-.545, .0200), (-.3, .0340), (.06, .0560), (.38, .0340), (.590, .0220)); hh = pw(yy, (-.545, .008), (-.3, .0190), (.06, .0270), (.38, .0170), (.590, .008)); u = np.linspace(-1, 1, 17); X = hw[:, None] * u; Z = zf(X, yy[:, None]) + .0136 + hh[:, None] * np.clip(1.06 - np.abs(u), 0, 1) ** 1.25 * (np.abs(u) < .999); C = np.stack([X, yy[:, None] + 0 * X, Z], 2); w.add(slab(C[:, 0], C[:, -1], lambda a, r: .0022 + 0 * a, 'iron', us=(u + 1) / 2, C=C, crease=20, name='keel')); kz = lambda x, y: zf(x, y) + .0136 + np.interp(y, yy, hh) * np.clip(1.06 - np.abs(x) / np.interp(y, yy, hw), 0, 1) ** 1.25
    studs(w, [(s * float(np.interp(y, yy, hw)) * .70, y) for s in (1, -1) for y in (-.46, -.40, -.26, -.19, -.12, .20, .26, .32, .46, .52)], kz, .0022, .0056, .0042, 'stud', n=10)
    for y, e in ((-.330, .0240), (.060, .0300), (.395, .0240)):      # straps folded over the keel, cut to a point below and above
        k = 21; H_ = np.linspace(-1, 1, 16); u2 = np.linspace(-1, 1, k); X = u2[None] * (np.interp(y, yy, hw) + .0100) + 0 * H_[:, None]; Y = y + H_[:, None] * (e + .020 * (1 - np.abs(u2)) ** 1.0); C = np.stack([X, Y, np.maximum(kz(X, Y), zf(X, Y) + .0150) + .0036], 2); w.add(slab(C[:, 0], C[:, -1], lambda a, r: .0022 * np.sqrt(np.clip(1 - np.abs(2 * r - 1) ** 10, 0, 1)) + .0002, 'iron', us=(u2 + 1) / 2, C=C, crease=22, name='saddle')); studs(w, [(s * np.interp(y, yy, hw) * .82, y) for s in (1, -1)], kz, .0060, .0072, .0058, 'stud', n=12)
    w.add(pyramid((0, .060, float(kz(np.array(0.), np.array(.060))) + .0030), (0, 0, 1), .0200, .0100, 'stud', up=(0, 1, 0), flat=.35))
    # crossing: a forged square plate under the keel's crown with four diamond heads
    [w.add(pyramid((s * .083, .060 + q * .0, float(zf(np.array(.083), np.array(.06))) + .0162), (0, 0, 1), .0165, .0140, 'stud', up=(0, 1, 0), flat=.5)) for s in (1, -1) for q in (0,)]
    # feet
    for x in (-.150, .150): z = float(zf(np.array(x), np.array(-.55))); w.add(eye(-.572, -.505, .0300, .0190, 'iron', p=5, soft=.003, cx=x, name='shoe').moved(lambda p, z=z: p + (0, 0, z)).outward(), facet_pommel([(.0150, -.560), (.0155, -.575), (.0090, -.600), (0, -.6180)], 4, 'stud', n=5, crease=12, name='spike').moved(lambda p, z=z, x=x: p + (x, 0, z)).outward())
    # behind
    n = 80; q = ring(n, .150, .215, 4.); v = np.array([0, .3, .6, .8, .92, .98, 1., 1., .97, .85, .5, 0]); zz = np.array([.0130, .0130, .0126, .0118, .0096, .0064, .0034, .0008, 0, 0, 0, 0]); P = np.stack([np.c_[q * a, zf(q[:, 0] * a, q[:, 1] * a) - .0105 - h] for a, h in zip(v, zz)]); w.add(Part(P, 'pad', name='pad', crease=50).outward()); hold = len(w.parts); grip(w, .0172, .0640, 'iron', 'leather', span=.098, pitch=.0160); held = w.parts[hold:]
    for y in (.300, -.330): w.add(band((-.300, y), (.300, y), .0260, zf, -.0170, 'wood', th=.0070, m=40, name='ledger')); studs(w, [(x, y) for x in (-.27, -.15, .15, .27)], zf, -.0240, .0066, .0040, 'stud', d=-1, n=10)
    guige(w, (-.205, .400), (.205, .400), .070, lambda x, y: zf(x, y) - .0110, .0170, 'strap', 'stud'); stand(w, .014, held)


def sheet_face(d):
    o = st.steel(tone=.46, hue='bcb8b2', dark='1d1c1b', rough=.47, scale=1.1, hammer=1.6e-4, rust=.13, pits=.4, edge=0)(d); return o


@arm('TowerShield', {'face': sheet_face, 'iron': st.steel(tone=.36, hue='b0aba4', dark='151413', rough=.44, scale=.9, hammer=9e-5, rust=.14, pits=.45, edge=0), 'stud': st.steel(tone=.70, hue='c0bcb6', dark='232120', rough=.32, scale=.7, rust=.06, pits=.2, edge=0), 'wood': st.wood('oak', worn=.5), 'leather': DARKL, 'strap': BROWN, 'pad': quilt('4a3626', '160d07', '7c5e42', .032), 'enamel': st.paint_over(st.steel(tone=.4, rust=.1, edge=0), '561a18', hold=1.2, chip=.30, rough=.5), 'dark': st.steel(tone=.10, rough=.8, rust=.05, edge=0)}, near=(-.52, .52), far=(-.52, .52))
def tower(w):
    """A curved wall of iron sheet over oak, panelled like a door, with a barred sight at the eyes and a red pale worn down its middle."""
    zf = lambda x, y: .0560 - .44 * x * x; X0, Y0, Y1 = .2720, -.5050, .4960; crown = lambda x: Y1 + .010 * np.cos(np.clip(np.abs(x) / X0, 0, 1) * pi / 2)
    xs = np.linspace(-.268, .268, 6); [w.add(plank(a, b, lambda q: Y0 + 0 * q, crown, zf, .0060, 'wood', soft=.0030, m=40, k=7, lift=-.0060)) for a, b in zip(xs[:-1], xs[1:])]
    def sheet(x0, x1, y0, y1, mat, bulge=.0060, up=.0034, m=30, k=22, name='panel', emb=0):
        x, y = np.linspace(x0, x1, k), np.linspace(y0, y1, m); X, Y = np.meshgrid(x, y); d = np.minimum(np.minimum(X - x0, x1 - X), np.minimum(Y - y0, y1 - Y)); p_, q_ = (X - x0) / (x1 - x0), (Y - y0) / (y1 - y0); X_ = np.minimum(np.abs(p_ - q_), np.abs(p_ + q_ - 1)) * min(x1 - x0, y1 - y0); dm = np.abs(p_ - .5) + np.abs(q_ - .5); Z = zf(X, Y) + up + bulge * smooth(np.clip(d / .016, 0, 1)) - (emb * .0030 * smooth(np.clip((d - .022) / .010, 0, 1)) - emb * .0052 * np.clip(1 - np.abs(X_) / .017, 0, 1) * smooth(np.clip((d - .022) / .010, 0, 1)) if emb else 0); C = np.stack([X, Y, Z], 2); return slab(C[:, 0], C[:, -1], lambda a, r: .0011 + 0 * a, mat, us=np.linspace(0, 1, k), C=C, crease=40, name=name)
    rows = ((-.500, -.215), (-.215, .165), (.165, .492))
    for i, (a, b) in enumerate(rows):
        for s in (1, -1): w.add(sheet(*sorted((s * .046, s * .268)), a, b, 'face', k=34, m=44, emb=1))
        w.add(sheet(-.046, .046, a, b, 'enamel', bulge=.0025, up=.0036, k=12))
    # frame
    n = 40; xt = np.linspace(X0, -X0, n); yl = np.linspace(Y1, Y0, n)[1:-1]; o = np.concatenate([np.c_[xt, crown(xt)], np.c_[0 * yl - X0, yl], np.c_[xt[::-1], 0 * xt + Y0], np.c_[0 * yl + X0, yl[::-1]]]); from geo import resample as rs_; o = rs_(np.c_[np.concatenate([o, o[:1]]), np.zeros(len(o) + 1)], 210)[:-1, :2]; w.add(rim(o, zf, .0095, .0140, 'iron', p=5., n=18)); studs(w, [tuple(o[i]) for i in range(5, len(o), 10)], zf, .0138, .0050, .0034, 'stud', n=10)
    for y in (-.215, .165): w.add(band((-.262, y), (.262, y), .0165, zf, .0108, 'iron', th=.0024, m=60, k=9)); studs(w, [(x, y) for x in np.linspace(-.24, .24, 9)], zf, .0130, .0056, .0042, 'stud', n=10)
    for x in (-.052, .052): w.add(band((x, -.495), (x, .492), .0095, zf, .0112, 'iron', th=.0022, m=70, k=7)); studs(w, [(x, y) for y in np.linspace(-.46, .46, 13) if min(abs(y + .215), abs(y - .165)) > .03 and not .30 < y < .45], zf, .0132, .0040, .0030, 'stud', n=8)
    # sight: a hooded box with a dark slot and three bars
    y = .372; w.add(block([(-.080, y, .0600), (0, y, .0640), (.080, y, .0600)], [(.0360, .0130)] * 3, 'iron', p=6, soft=.004, name='hood', up=(0, 0, 1.))); w.add(block([(-.062, y, .0745), (0, y, .0772), (.062, y, .0745)], [(.0165, .0012)] * 3, 'dark', p=6, soft=.001, name='slot', up=(0, 0, 1.))); [w.add(tube(np.array([(x, y - .0230, .0750 + .0022), (x, y, .0820), (x, y + .0230, .0750 + .0022)]), .0034, 'stud', n=10, name='bar')) for x in (-.040, 0, .040)]
    w.add(band((-.086, y + .0310), (.086, y + .0310), .0070, lambda a, b: .0790 - .44 * a * a, 0, 'iron', th=.0030, m=30, name='brow')); studs(w, [(s * .0880, y + q) for s in (1, -1) for q in (.024, -.024)], zf, .0125, .0046, .0036, 'stud', n=10)
    # middle: an umbo hammered as a wedge
    n = 60; u = ring(n, .072, .100, 2.6); hts = [(1., .0060), (.97, .0100), (.86, .0112), (.80, .0140), (.62, .0230), (.34, .0290), (0, .0305)]; P = np.stack([np.c_[u * a, zf(u[:, 0] * a, u[:, 1] * a) * a + (1 - a) * .0560 + h - .008 * (np.abs(u[:, 0]) / .072) * (1 - a) * a * 2] for a, h in hts] + [np.c_[u * a, zf(u[:, 0] * a, u[:, 1] * a) + .001] for a in (1., .5, 0)]); w.add(Part(P[::-1], 'face', name='umbo', crease=30).outward()); u2 = ring(72, .0745, .1030, 2.6); w.add(loop(np.c_[u2, zf(u2[:, 0], u2[:, 1]) + .0122], .0032, 'iron', n=9, up=(0, 0, 1.), name='flange')); studs(w, [(.0650 * cos(a), .0905 * sin(a)) for a in np.arange(10) * TAU / 10 + .31], zf, .0112, .0050, .0036, 'stud', n=10)
    # behind
    n = 72; q = ring(n, .125, .165, 4.); v = np.array([0, .3, .6, .8, .92, .98, 1., 1., .97, .85, .5, 0]); zz = np.array([.0095, .0095, .0092, .0086, .0074, .0050, .0030, .0008, 0, 0, 0, 0]); P = np.stack([np.c_[q * a, zf(q[:, 0] * a, q[:, 1] * a) - .0118 - h] for a, h in zip(v, zz)]); w.add(Part(P, 'pad', name='pad', crease=50).outward()); hold = len(w.parts); grip(w, .0172, .0660, 'iron', 'leather', span=.098, pitch=.0160); held = w.parts[hold:]
    t = np.linspace(-1, 1, 60); X = .150 * t; Z = zf(X, 0) - .0110 - .020 * np.clip(1 - np.abs(t) ** 2.4, 0, 1); C0 = np.stack([X, 0 * X + .262, Z], 1); w.add(slab(C0 - (0, .0230, 0), C0 + (0, .0230, 0), lambda a, r: .0022 * np.sqrt(np.clip(1 - np.abs(2 * a - 1) ** 6, 0, 1)) + .0003, 'strap', ncol=9, flat=((0, 1, 0), (1, 0, 0)), name='brace')); [studs(w, [(s * .143, .262 + q)], zf, -.0134, .0050, .0030, 'stud', d=-1, n=10) for s in (1, -1) for q in (.012, -.012)]; guige(w, (-.180, .430), (.180, .430), .040, lambda x, y: zf(x, y) - .0120, .0130, 'strap', 'stud'); stand(w, .026, held)


def mirror(d):
    """Rock crystal ground flat and silvered behind: a cold, almost clean reflection, with ghosts of light under the surface."""
    P = d['P']; f = fbm(P + d['seed'], 40, 5, .6); g = fbm(P, 300, 3, .6); sc = step(np.abs(fbm(P * st.S(1, .15, 1), 180, 3, .6)), .010, .010); k = step(np.abs(fbm(P, 24, 4, .55)), .035, .035); n = len(P); return dict(col=mix(mix(lin('b9bbbc'), lin('e4e5e5'), np.clip(.5 + .8 * f, 0, 1)), lin('6d7276'), .10 * k), rough=np.clip(.055 + .03 * f + .10 * sc + .05 * k, .03, 1), metal=np.full(n, .98, np.float32), H=-1.5e-5 * sc, glow=lin('8fd0ff')[None] * (.10 * step(.75 - d['ao'], 0, .35))[:, None])


@arm('MirroredBuckler', {'mirror': mirror, 'iron': st.steel(tone=.40, hue='b4b0ac', dark='181716', rough=.40, scale=.7, hammer=6e-5, rust=.08, pits=.3, edge=0), 'silver': st.gilt('silver', tarnish=.6), 'stone': st.gem('6aa8d8', '10263c', light='86ccff', power=.55), 'leather': BROWN, 'back': st.steel(tone=.20, hue='aaa49c', dark='121110', rough=.60, scale=.7, hammer=2.2e-4, rust=.0, pits=.5, edge=0)}, near=(-.165, .165), far=(-.165, .165))
def buckler(w):
    """Rare. An iron dish faced with one great crystal, ground to twenty-four planes like a rose and silvered from behind. What looks into it is looked back at."""
    zb = lambda r: .0470 - .75 * r * r; R = .1500
    prof = [(0, .0470), (.05, zb(.05)), (.10, zb(.10)), (.140, zb(.140)), (.150, zb(.150)), (.1500, zb(.150) - .0030), (.1400, zb(.140) - .0032), (.10, zb(.10) - .0032), (.05, zb(.05) - .0032), (0, .0438)]; w.add(place(lathe(round_corners(prof, [0, .02, .02, .004, .001, .001, .004, .02, .02, 0], 4), 'back', n=72, name='dish'), FRONT, (0, 0, 0)))
    # the crystal: table, two rows of facets, girdle. Flat planes need corners of their own, so every facet is a small plate of the grid.
    k = 12; ringp = lambda r, z, o: np.array([(r * cos((i + o) * TAU / k), r * sin((i + o) * TAU / k), z) for i in range(k)]); T, M_, G = ringp(.036, .0640, 0), ringp(.082, .0590, .5), ringp(.1210, .0455, 0); c = np.array((0, 0, .0648)); tri = []
    for i in range(k): j = (i + 1) % k; tri += [(c, T[i], T[j]), (T[i], M_[i], T[j]), (M_[i - 1], M_[i], T[i]), (M_[i], G[i], G[j]) if False else (M_[i], G[i], G[j]), (M_[i - 1], G[i], M_[i])]
    for a, b, d in tri:
        nn = np.cross(b - a, d - a); nn /= np.linalg.norm(nn); nn = nn * np.sign(nn[2]); cen = (a + b + d) / 3; o = np.concatenate([p_ + (q_ - p_) * np.linspace(0, 1, 4, endpoint=False)[:, None] for p_, q_ in ((a, b), (b, d), (d, a))]); w.add(Part(np.stack([cen + (o - cen) * f - nn * e for f, e in ((.6, .0030), (1, .0030), (1, .0004), (.975, 0), (.5, 0), (0, 0))]), 'mirror', name='facet', crease=8).outward())
    t = np.arange(96) / 96 * TAU; z0 = lambda x, y: .0455 + 0 * x; w.add(rim(np.c_[.1235 * np.cos(t), .1235 * np.sin(t)], z0, .0040, .0050, 'silver', p=3., n=12, name='bezel'))
    w.add(place(lathe(round_corners([(.1125, .0445), (.1125, .0494), (.1148, .0512), (.1205, .0512), (.1262, .0494), (.1282, .0440), (.1125, .0440)], [0, .0008, .0014, .0016, .0016, 0, 0], 4), 'silver', n=96, name='lip', crease=34), FRONT, (0, 0, 0)))
    ang = np.arange(120) / 120 * TAU; sec = round_corners([(.1255, .0300), (.1255, .0440), (.1300, .0462), (.1440, .0420), (.1480, .0440), (.1560, .0410), (.1590, .0330), (.1560, .0255), (.1500, .0265)], [0, .001, .002, .003, .001, .002, .003, .002, 0], 4); w.add(place(lathe(sec, 'iron', n=96, name='rim', crease=34), FRONT, (0, 0, 0)))
    for i in range(12):
        a = i * TAU / 12; x, y = .1370 * cos(a), .1370 * sin(a)
        if i % 3 == 0: w.add(place(ball((0, 0, 0), .0068, 'stone', n=20, m=12, sy=.62), FRONT, (x, y, .0444)), place(torus((0, 0, 0), .0074, .0016, 'silver', n=24, m=7), FRONT, (x, y, .0444)))
        else: w.add(rivet((x, y, .0436), (0, 0, 1), .0046, .0034, 'silver', n=12))
        b = a + TAU / 24; p = np.linspace(-1, 1, 14); w.add(tube(np.c_[(.1370 + .0030 * np.cos(p * pi)) * np.cos(b + .16 * p), (.1370 + .0030 * np.cos(p * pi)) * np.sin(b + .16 * p), .0444 + 0 * p], np.linspace(.0009, .0009, 14) + .0007 * (1 - p ** 2), 'silver', n=6, name='scroll'))
    [w.add(rivet((.1370 * cos(a), .1370 * sin(a), .0275), (0, 0, -1), .0042, .0024, 'iron', n=10)) for a in np.arange(12) * TAU / 12 + .1]
    [w.add(torus((0, 0, .0405 - .0032 * j * 0), r, .0016, 'back', turn=BACK, n=60, m=6)) for j, r in enumerate((.060,))]; stand(w, .020); grip(w, .0172, .0542, 'iron', 'leather', span=.096, pitch=.0160)      # the dish stands clear of the knuckles
from arms.relics import ball
