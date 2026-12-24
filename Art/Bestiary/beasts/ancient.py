# The Ancient Brute: the ward of Kista's burial gate. When the gate came down it was built into what lived under it: pillar drums for a leg and an arm, the
# lintel across its shoulders with what stands of the arch, a frieze of mourners for a breast. It wears the mural crown, the city's walls in small, which the
# gate's keeper was given. It stood still for so long that roots went through it.
from brute import *
import brute as G
NAME = 'Ancient'; BASE = 'brute'
PL = dict(Hip=(0, .06, 1.04), Chest=(0, .07, 1.45), Neck=(0, -.20, 2.02), Head=(0, -.46, 2.07), Jaw=(0, -.50, 2.00), HornTip=(0, -.92, 2.24), Arm=(.75, -.01, 2.00), Elbow=(1.00, .07, 1.42), Palm=(1.00, -.22, .98), Thigh=(.30, .05, 1.05), Shin=(.42, -.05, .63), Foot=(.46, .06, .23), Toe=(.50, -.22, .08)); SZ = dict(size=1.30)
B, F = skeleton(PL, fists=dict(L=SZ, R=SZ)); G.B, G.F = B, F
J = lambda k: B[k][0]
CUT = V(0, .02, 1)
def T(bone, at, half, r=(0, 0, 0), seed=0, **k): return block(bone, at, half, r, seed, **k)
def N(bone, at, half, r=(0, 0, 0), seed=0, **k): return Rock(bone, at, half, tilt(*r), seed, **{**dict(q=1.36, worn=.026, corners=7, jitter=12, bed=(.2, .1, 1), crisp=.35, ledge=.005, split_=.5, flakes=5), **k})
# The frieze: three hooded mourners and the one they carry a ring for, worn to stumps where hands have been.
def figures(u, v):
    d = np.full(u.shape, 9.)
    for x, h, w in ((-.27, .150, .052), (-.10, .165, .056), (.27, .150, .052)):
        q = u - x - .04 * np.clip(v, -.2, .2) * np.sign(-x); body = np.maximum(np.abs(q) - np.interp(v, [-.17, .02, h * .62], [w * 1.25, w, w * .62]), np.maximum(-.175 - v, v - h * .62)); hd = np.hypot(q * 1.05, v - h * .80) - w * .62; d = np.minimum(d, np.minimum(body, hd))
    q = u - .085; body = np.maximum(np.abs(q) - np.interp(v, [-.17, 0, .12], [.078, .060, .046]), np.maximum(-.175 - v, v - .12)); hd = np.hypot(q, v - .155) - .036; ring = np.abs(np.hypot(q, v - .155) - .070) - .012; return np.minimum(d, np.minimum(np.minimum(body, hd), ring))
def folds_(u, v): return np.maximum(np.maximum(np.abs(np.modf(np.abs(u * 34 + .5 * v))[0] - .5) / 34 - .0035, figures(u, v) + .012), v - .06)
def frieze():
    c = V(.02, -.330, 1.665); A = tilt(-13, 0, 3); out = -A[1]
    def panel(u, v): rect = np.maximum(np.abs(u) - .375, np.abs(v) - .195); return np.maximum(rect, .003 - figures(u, v))
    R = T('Chest', c, (.43, .105, .245), seed=400, axes=A, rank=1e5, hard=True, tris=3000, flakes=9, corners=2, name='frieze', dense=1.35, split=(c + V(-.20, 0, .1), unit((1, .1, -.55)), (0, .014, .016)), rough=.4, worn=.005, warp=.003); f0 = c + out * .105; R.carve = several(carved(f0, A[0], A[2], out, panel, .040, .30, 7), carved(f0, A[0], A[2], out, folds_, .012, .4, 8)); return R
def lintel():
    # The beam of the gate: two bands, a row of dentils under the upper one, letters nobody reads; an end of it gone.
    c = V(.04, .20, 2.26); A = tilt(-10, -2, -2); f0 = c - A[1] * .165; b0 = c + A[1] * .165
    def cut(u, v): band = np.maximum(np.abs(v + .015) - .008, np.abs(u) - .8); den = np.maximum(np.abs(v - .034) - .026, np.abs(np.modf(np.abs(u + 5) / .108)[0] - .5) * .108 - .019); return np.minimum(band, den)
    def let(u, v): i = np.floor((u + 3) / .045); q = (u + 3) / .045 - i - .5; r = np.abs(np.sin(i * 12.9898) * 43758.5453) % 1; s = np.where(r < .33, np.abs(q) - .13, np.where(r < .66, np.abs(np.abs(q) - .26) - .09, np.minimum(np.abs(q + (v + .062) * 9 * (r - .8) * 5) - .11, np.abs(v + .062) * 22 - .1))) * .045; return np.maximum(s, np.abs(v + .062) - .024)
    R = T('Chest', c, (.545, .165, .118), seed=402, axes=A, rank=1e6, hard=True, tris=2600, flakes=9, corners=1, name='lintel', rough=.45, warp=.006, bed=None); R.plane(A[0] * .8 - A[2] * .5 - A[1] * .2, c + A[0] * .53, 1.6); R.carve = several(*[carved(p, A[0], A[2], n, w, d, .35, i) for i, (p, n) in enumerate(((f0, -A[1]), (b0, A[1]))) for w, d in ((cut, .024), (let, .012))]); return R
def arch():
    # What stands of it, and it stands in the creature: the springers go down into the shoulders on either side of the beam. From the right it rises over the key and
    # there it is broken off; of the other half two stones are left on their pier, the upper one slipped. Behind, the wall it belonged to runs on down the back.
    o = V(.02, .235, 2.290); R = []; r0, r1 = .27, .52; r = np.random.default_rng(5)
    for i, (a, w, h, s, y) in enumerate(((172, 15, .03, 0, 0), (143.5, 13.2, -.012, -.9, 0), (117, 13.0, .010, .8, .010), (90.5, 13.2, .055, -.6, 0), (65, 12.6, -.020, .8, -.012), (400, 1, 0, 0, 0), (4, 15, .02, 0, 0))):
        if a == 400: continue          # (this one lies somewhere on the road behind it)
        t = radians(a + s); d = V(cos(t), 0, sin(t)); x = V(sin(t), 0, -cos(t)); A = np.stack([x, V(0, 1, 0), d]); k = i == 3; m = o + d * ((r0 + r1) / 2 + h / 2) + V(0, y, 0); w_ = radians(w); rm = (r0 + r1) / 2; hh = (r1 - r0) / 2 + h / 2; dp = .170 + .014 * k
        p = [((cos(w_ * .97), 0, -sin(w_ * .97)), rm * sin(w_) - .001), ((-cos(w_ * .97), 0, -sin(w_ * .97)), rm * sin(w_) - .002), ((0, 1, 0), dp), ((0, -1, 0), dp), ((0, 0, 1), hh), ((0, 0, -1), hh)]
        if i == 4: p += [(unit((.9, .25, .35)), .085), (unit((.75, -.5, -.2)), .110)]          # where it broke
        if i == 5: p += [(unit((-.8, .3, .75)), .120), (unit((-.6, -.5, .4)), .150)]
        q = Rock('Chest', m, (rm * sin(w_) * 1.3, dp, hh), A, 410 + i, 1., planes=p, mat='ashlar', name='arch', tag='arch', rank=7., worn=.0045, rough=.4, warp=.003, flakes=8, tris=700 if k else 420, dense=1.1, crisp=.6)
        if i == 4: q.F[6:] = 2.4
        cs = [carved(m + A[1] * g * dp, A[0] * 1., A[2], A[1] * g, lambda u, v, y=rm + h / 2: np.minimum(np.abs(np.hypot(u, v + y) - r0 - .055) - .008, np.abs(np.hypot(u, v + y) - r1 + .045) - .008), .016, .3, 9) for g in (1, -1)]
        if k: cs = [carved(m + A[1] * g * dp, A[0] * 1., A[2], A[1] * g, lambda u, v: np.maximum(np.maximum(np.abs(u) - .066, np.abs(v) - .118), .003 - mark(u, v - .012, .048)), .018, .25, 9) for g in (1, -1)]
        q.carve = several(*cs); R.append(q)
    # The two piers behind, block on block down the back.
    for i, (x, z, w, h, y) in enumerate(((-.375, 2.17, .155, .10, .370), (-.350, 1.965, .150, .095, .385), (-.365, 1.77, .140, .095, .375), (.405, 2.16, .150, .105, .365), (.385, 1.95, .140, .095, .375))): R.append(T('Chest', (x, y, z), (w, .115, h), (6, r.uniform(-2, 2), r.uniform(-3, 3)), 430 + i, rank=5., tris=460, tag=None))
    return R
def trunk():
    R = [N('Hip', (-.29, .08, 1.07), (.25, .28, .17), (4, 8, 6), 1, rank=1.4, tris=700), T('Hip', (.29, .07, 1.06), (.23, .28, .15), (-3, -7, -5), 2, rank=1.4), N('Hip', (0, -.16, 1.01), (.17, .15, .16), (-10, 3, 0), 3), T('Hip', (.02, .30, 1.06), (.25, .14, .16), (8, 0, 4), 4)]
    # The belly is a wall: three courses, laid by somebody, pushed about since.
    R += [T('Hip', (-.22, -.06, 1.30), (.20, .25, .095), (-4, 3, 4), 5, tris=700), T('Hip', (.17, -.05, 1.305), (.19, .26, .10), (-2, -4, -5), 6, tris=700), T('Hip', (.40, .05, 1.31), (.08, .20, .09), (0, 5, -12), 7, tris=300)]
    R += [T('Chest', (-.36, .00, 1.50), (.12, .24, .095), (-5, 6, 10), 8), T('Chest', (-.06, -.11, 1.505), (.18, .24, .10), (-8, -2, 0), 9, tris=700), T('Chest', (.29, -.05, 1.50), (.17, .25, .095), (-6, -6, -7), 10, tris=700)]
    R += [T('Chest', (-.16, -.13, 1.62), (.20, .15, .10), (-10, 2, 3), 30, tris=420), T('Chest', (.21, -.13, 1.62), (.19, .15, .10), (-10, -1, -3), 31, tris=420), T('Hip', (.02, -.10, 1.47), (.30, .22, .085), (-6, 0, 0), 32, tris=420, rank=.5)]
    # The breast: native rock either side, the frieze let in between.
    R += [N('Chest', (-.40, -.05, 1.83), (.26, .32, .26), (-12, 12, 14), 12, rank=1.6, tris=1000, cracks=1), N('Chest', (.43, -.04, 1.86), (.25, .32, .24), (-12, -14, -12), 13, rank=1.6, tris=1000), frieze()]
    R += [N('Chest', (-.40, .05, 2.13), (.28, .28, .13), (-16, 10, 0), 15, tris=700), T('Chest', (.42, .05, 2.13), (.24, .26, .12), (-14, -9, 3), 16, tris=600)]
    R += [T('Chest', (-.26, .29, 1.56), (.22, .14, .115), (12, 0, 5), 18), T('Chest', (.22, .30, 1.56), (.25, .14, .115), (12, 3, -4), 19), T('Chest', (-.05, .33, 1.80), (.24, .14, .115), (6, -2, 0), 21, tris=700), T('Chest', (.36, .28, 1.80), (.16, .16, .11), (6, 3, -14), 22), T('Chest', (-.42, .24, 1.81), (.13, .16, .11), (6, 3, 14), 23), T('Chest', (.05, .33, 2.03), (.36, .13, .105), (2, 2, 0), 24, tris=700), T('Hip', (0, .29, 1.32), (.28, .14, .11), (10, 0, 0), 20)]
    return R + [lintel()] + arch()
def arm(q):
    # The right one: a fluted pillar under a capital. The left: rough blocks, the way walls were mended later.
    a, e, p = J('ArmL'), J('ElbowL'), J('PalmL'); f = unit(p - e); X = V(1, 0, 0); E = np.stack([X, np.cross(f, X), f]); d = unit(e - a); D = np.stack([unit(V(1, 0, 0) - d * d[0]), V(0, 1, 0), d]); D[1] = np.cross(D[2], D[0]); R = []
    if q == 'R':
        # The capital: the square slab, and under it the cushion that swells from the shaft to carry it.
        n = -d; X_ = unit(np.cross((0, 1, 0), n)); cap = np.stack([X_, np.cross(n, X_), n]) @ np.eye(3); c = a + (.075, -.01, .01)
        k = T('ArmL', c + n * .175, (.300, .310, .078), seed=450, axes=tilt(0, 0, 9) @ cap, rank=9e4, tris=900, flakes=11, name='abacus'); k.plane(-cap[0] + cap[1] * .5 + n * .8, c + n * .20 - cap[0] * .22 + cap[1] * .12); k.carve = several(*[carved(k.c + s * w, x, n, s, lambda u, v: np.abs(v + .022) - .006, .012, .3, 3) for s, x, w in ((k.A[0], k.A[1], .30), (-k.A[1], k.A[0], .31), (k.A[1], k.A[0], .31))]); R.append(k)
        def bell(P): z = (P - c) @ n; q = np.hypot((P - c) @ cap[0], (P - c) @ cap[1]); rr = np.interp(z, [-.12, -.075, -.06, -.03, .03, .08, .11], [.196, .197, .215, .222, .268, .292, .288]); return q - rr
        R.append(Rock('ArmL', c - n * .012, (.30, .30, .125), cap, 453, 1., planes=[((0, 0, 1), .118), ((0, 0, -1), .118)], cut=(bell,), mat='ashlar', name='echinus', rank=8e4, tris=1000, worn=.010, rough=.6, flakes=7, warp=.006))
        R.append(drum('ArmL', c + d * .13, lerp(a, e, .92) + (.01, 0, 0), .196, .182, 451, 16, .017, mat='ashlar', tris=1100, rank=1.6, name='drum')); R.append(drum('ElbowL', lerp(e, p, .12), lerp(e, p, .98), .195, .225, 452, 16, .018, .12, ((.90, .045, .030), (.70, .022, .014)), mat='ashlar', tris=1700, rank=3., name='drum', cracks=1, breaks=2)); R.append(N('ElbowL', e + (.0, .165, -.03), (.115, .075, .110), (20, 0, 0), 453, tris=360))
    else:
        R += [N('ArmL', a + (.085, .0, .03), (.285, .310, .290), (-8, 26, 6), 460, rank=2., tris=1200, flakes=10, cracks=1), N('ArmL', lerp(a, e, .56) + (.080, -.05, 0), (.140, .185, .230), seed=461, tris=700), N('ArmL', lerp(a, e, .56) + (-.07, .07, .01), (.130, .180, .220), seed=462)]
        R[-1].A = R[-2].A = D; R = [R[0]] + [Rock(r.bone, r.c, r.half, D, r.seed, 1.2, 6, .016, bed=D[2], tris=700) for r in R[1:]]
        R += [N('ElbowL', e + (.01, .155, -.02), (.120, .090, .120), (20, 0, 0), 463, tris=420), T('ElbowL', lerp(e, p, .36) + (.02, .0, 0), (.200, .205, .105), axes=E, seed=464, tris=900, rank=1.3, flakes=10), T('ElbowL', lerp(e, p, .80) + (.105, .0, 0), (.125, .225, .125), axes=E @ tilt(0, 0, 4), seed=465, tris=700), T('ElbowL', lerp(e, p, .80) + (-.115, .0, 0), (.105, .215, .120), axes=E, seed=466, tris=600)]
    R += hand(F, 'L', 'fore', 470 + 40 * (q == 'R'), bed=(.2, .3, 1)); return R if q == 'L' else [keepmirror(r) for r in R]
def keepmirror(r):
    # The very same stone on the other side, carving and all.
    M = np.array((-1, 1, 1.)); m = object.__new__(Rock); m.__dict__.update(r.__dict__); m.bone = other(r.bone); m.c = r.c * M; m.A = r.A * M; m.N = r.N * M; m.D = r.D.copy(); m.F = r.F.copy(); m.cut = [lambda P, c=c: c(np.asarray(P) * M.astype(np.float32)) for c in r.cut]; m.carve = None if r.carve is None else (lambda P, d, c=r.carve: c(P * M.astype(np.float32), d)); m.bed = None if r.bed is None else r.bed * M; return m
def leg(q):
    t, n, o = J('ThighL'), J('ShinL'), J('FootL'); R = []
    if q == 'L':
        # Stood on the foot of a pillar: shaft, two rings, and the square plinth it always had.
        R += [N('ThighL', lerp(t, n, .47) + (.09, -.10, 0), (.170, .165, .215), (-14, -12, 0), 480, rank=1.3, tris=760), N('ThighL', lerp(t, n, .47) + (.07, .13, .01), (.170, .140, .210), (-10, -10, 6), 481), N('ThighL', lerp(t, n, .50) + (-.11, .02, -.01), (.100, .185, .190), (-12, -8, 0), 482), N('ShinL', n + (.005, -.190, .0), (.130, .060, .120), (-8, 0, 4), 483, tris=460, rank=.8)]
        R.append(drum('ShinL', V(o[0], o[1] - .01, .56), V(o[0], o[1] - .01, .245), .205, .215, 484, 18, .018, .10, ((.93, .050, .040), (.66, .026, .020)), mat='ashlar', tris=1900, rank=1.6, name='drum', cracks=1)); f = foot_(B, 'stone', 490, wide=1.14, long=1.10); f[0] = T('FootL', V(o[0], o[1] + .015, .118), (.250, .245, .120), (0, 0, 9), 491, rank=1e5, hard=True, tris=700, flakes=12); f[0].plane((0, 0, -1), (0, 0, .004), .1); R += f
    else:
        R += [drum('ThighL', lerp(t, n, .05), lerp(t, n, .93), .235, .215, 500, 0, mat='ashlar', tris=1100, rank=1.3, name='drum', cracks=1, breaks=2), N('ShinL', n + (.005, -.185, .0), (.135, .070, .125), (-8, 0, 4), 503, tris=460, rank=.9), N('ShinL', lerp(n, o, .66) + (-.04, -.09, 0), (.185, .150, .190), (4, 3, 8), 504, rank=1.3, tris=760, cracks=1), N('ShinL', lerp(n, o, .64) + (.08, .125, .0), (.155, .140, .190), (4, -4, -10), 505), N('ShinL', lerp(n, o, .64) + (-.10, .11, .0), (.105, .145, .185), (3, 3, 0), 506)] + foot_(B, 'stone', 510, wide=1.14, long=1.08)
    return R if q == 'L' else [keepmirror(r) for r in R]
def visage(P0, s, A, seed):
    # A keeper's mask in the old manner: one squared stone, a lintel for a brow, under it two deep square sockets, a nose that comes straight down out of the brow and
    # is worn to half, cheeks fallen in, a shut mouth cut by three strokes. The weather has taken the left side of it back to a plain stone.
    q = lambda P: ((np.asarray(P, np.float32) - P0.astype(np.float32)) @ A.T.astype(np.float32)) / s
    def hole(P):
        u = q(P); x, y, z = np.abs(u[:, 0]), u[:, 1], u[:, 2]; n = .010 * fbm(P * 10, 2, seed); lost = smooth(u[:, 0] + .5 * z + 4 * n, .03, .17)          # (how far the weather has been at it)
        nose = np.interp(z, [-.095, -.080, .06], [.044, .040, .024]) - x + n * .5; ny = np.interp(z, [-.085, .05], [-.222, -.182]) + .030 * lost          # its ridge
        field = np.minimum(np.minimum(.056 - z, -(y + .150)), z + .200)          # the whole face lies back behind the brow
        field = np.where(nose > 0, np.minimum(field, -(y - ny)), field)
        sock = np.minimum(np.minimum(.047 - np.abs(x - .087), .036 - .35 * (x - .087) * 0 - np.abs(z - .014)), -(y + .020)) * (1 - .25 * lost)
        cheek = 1 - np.sqrt(((x - .175) / .085) ** 2 + ((y + .165) / .050) ** 2 + ((z + .105) / .075) ** 2); mouth = np.minimum(np.minimum(.0065 - np.abs(z + .128 + .10 * x * x / .1), .078 - x), -(y + .128)); fold = np.minimum(.006 - np.abs(x - .070 - .28 * (-.085 - z)), np.minimum(np.minimum(-.080 - z, z + .150), -(y + .136)))
        band = np.maximum(np.minimum(.0055 - np.abs(z - .083), -(y + .172)), np.minimum(np.minimum(.013 - np.hypot((np.abs(u[:, 0] + 5) % .062) - .031, z - .112), -(y + .170)), .3))
        return s * np.maximum.reduce([field, sock, cheek * .05, np.where(lost < .6, np.maximum(mouth, fold), -1), np.where(lost < .75, band, -1)])
    return hole
def head():
    # The mask, a sill for a jaw, and round it the mural crown, five merlons of seven.
    A = tilt(6, 1, -1); c = V(0, -.595, 2.185) + J('Head') - V(0, -.46, 2.07); z = 1.22; k = lambda at, half, r, s, **q: Rock('Head', c + (V(*at) * z) @ A, V(*half) * z, A if r is None else tilt(*r), s, **{**dict(tris=420, warp=.004, worn=.005, flakes=4, corners=2, jitter=2, q=1.0, rough=.4, dense=1.35, mat='face', crisp=.6), **q})
    m = Rock('Head', c, V(.19, .20, .20) * z, A, 520, 1., planes=[(n, d * z) for n, d in (((0, -1, .03), .196), ((1, .02, 0), .182), ((-1, 0, .02), .180), ((0, .05, 1), .150), ((.02, -.10, -1), .152), ((0, 1, 0), .17), ((.75, -.75, .0), .240), ((-.75, -.75, .05), .244), ((.7, -.2, .75), .205), ((.62, -.5, -.65), .205), ((-.5, -.5, -.75), .222))], cut=(visage(c, z, A, 6),), mat='face', name='mask', tris=2300, worn=.0045, rough=.5, warp=.003, flakes=0, dense=1.45, crisp=.7); m.F[:] = .3
    m.knock = [(c + (V(*p) * z) @ A - unit(n) @ A * .02 * z, unit(n) @ A, R * z) for p, n, R in (((.15, -.17, .070), (.7, -.6, .4), .085), ((.12, -.19, .14), (.3, -.7, .7), .075), ((-.17, -.17, -.02), (-.8, -.6, 0), .050), ((.165, -.15, -.09), (.8, -.5, -.3), .080), ((-.05, -.19, .055), (0, -.8, -.6), .035))]; m.rifts = [(c + (V(.06, -.2, .10) * z) @ A, unit(V(1, .1, .35) @ A), unit(V(.2, .5, -1) @ A), .34 * z, .005, .03)]
    global EYES; EYES = [c + (V(x * .083, -.040, -.002) * z) @ A for x in (1, -1)]
    j_ = c + V(0, -.034, -.188) * z; jaw = Rock('Jaw', j_, V(.15, .17, .08) * z, A, 110, 1., planes=[(n, d * z) for n, d in (((0, -1, .10), .152), ((1, 0, .10), .134), ((-1, 0, .12), .130), ((0, 0, 1), .046), ((0, -.10, -1), .066), ((0, 1, 0), .16), ((.7, -.7, 0), .186), ((-.7, -.7, 0), .184), ((.65, -.1, -.75), .118), ((-.5, -.7, -.5), .150))], mat='face', name='jawbone', tris=900, worn=.0045, rough=.45, warp=.003, flakes=0, dense=1.45, crisp=.7)          # a sill, with the strokes of a carved beard in it
    jaw.knock = [(j_ + V(-.125, -.125, .045) * z, unit(V(-.7, -.6, .5)), .060 * z)]
    jaw.F[:] = .4; jaw.carve = carved(j_ + V(0, -.150, 0) * z, V(1, 0, 0), V(0, -.1, 1), V(0, -1, .10), lambda u, v: np.maximum(np.abs((u / z + 5) % .038 - .019) - .0045, np.abs(v / z + .012) - .040) * z, .011, .5, 7); o = c + V(0, .02, .150) * z; crown = []
    for i, (a, h) in enumerate(((-78, .060), (-47, .085), (-15, .030), (16, .095), (48, .080), (80, .035))):
        t = radians(a); d = V(sin(t) * .190, -cos(t) * .205, 0) * z; X = np.stack([V(cos(t), sin(t), 0), unit(d), V(0, 0, 1)]); crown.append(Rock('Head', o + d + V(0, 0, h * .5 + .012) * z, V(.052, .036, .042 + h * .5) * z, X, 530 + i, 1.0, 2, .004, rough=.5, warp=.003, flakes=3, tris=240, mat='ashlar', rank=2., name='crown', dense=1.3, jitter=2, crisp=.6))
    for i, a in enumerate((-60, -20, 20, 60)): t = radians(a); d = V(sin(t) * .158, -cos(t) * .168, 0) * z; X = np.stack([V(cos(t), sin(t), 0), unit(d), V(0, 0, 1)]); crown.append(Rock('Head', o + d + V(0, 0, -.012) * z, V(.076, .046, .026) * z, X, 540 + i, 1.0, 1, .004, rough=.4, warp=.003, flakes=2, tris=180, mat='ashlar', rank=2., name='crown', dense=1.3, jitter=2, tag='ring', crisp=.6))
    global BIG_; BIG_ = J('Head') + V(0, -.30 + .42, 2.05 - 2.07)
    return [m], [jaw], [S('Neck', (.0, -.28, 2.07), (.20, .22, .16), (-20, 0, 4), 120, tris=460, rank=.6)], crown
GROW = 1.13
def up_(p, o=None): o = BIG_ if o is None else o; return o + (np.asarray(p, float) - o) * GROW
def larger(r, o, s=GROW):
    r.c = up_(r.c, o); r.half = np.asarray(r.half) * s; r.D[:] = s * r.D + (1 - s) * (r.N @ o); q = lambda P: np.asarray(P, np.float32) / s + (o * (1 - 1 / s)).astype(np.float32); r.cut = [lambda P, c=c: c(q(P)) * s for c in r.cut]
    if r.carve is not None: r.carve = lambda P, d, c=r.carve: c(q(P), d / s) * s
def packing():
    s = Sculpt(.06); a, e, p = J('ArmL'), J('ElbowL'), J('PalmL'); t, n, f = J('ThighL'), J('ShinL'), J('FootL')
    s.limb('Hip', [(0, .07, .99, .37, .20), (0, .06, 1.12, .36, .23), (0, .04, 1.36, .34, .22)], .08); s.limb('Chest', [(0, .04, 1.40, .34, .22), (0, .0, 1.62, .42, .25), (0, -.03, 1.92, .52, .25), (0, .06, 2.14, .48, .20)], .10)
    s.limb('ArmL', [(*(a - (.12, 0, 0)), .15), (*a, .17), (*lerp(a, e, .6), .12, .135), (*e, .11, .125)], .05, sym=True); s.limb('ElbowL', [(*e, .115, .125), (*lerp(e, p, .5), .12, .135), (*p, .11, .13)], .04, sym=True); g = F['L']; s.limb('PalmL', [(*p, .11, .125), (*g.at(.12), .15, .08), (*g.at(.21), .18, .055)], .03, wide=g.a, sym=True)
    s.limb('ThighL', [(*(t + (0, .02, .02)), .20), (*lerp(t, n, .5), .145, .155), (*n, .12, .125)], .06, sym=True); s.limb('ShinL', [(*n, .122, .128), (*lerp(n, f, .5), .12, .13), (*(f + (0, 0, -.05)), .13, .14)], .04, sym=True); s.limb('Neck', [(0, .04, 2.10, .22, .17), (0, -.26, 2.07, .17, .15), (0, -.44, 2.12, .13, .12)], .06); return s
def growth(R):
    # Roots: in at the lintel's broken end, over the left shoulder's side of the back, down between the courses; a few hang free.
    bd = Heap([r for r in R if r.bone in ('Chest', 'Hip') and r.name != 'arch'], .035); ch = Heap([r for r in R if r.bone == 'Chest'], .035); m = []
    for i, (p, w, l, r) in enumerate((((.50, .30, 2.40), (-.35, .15, -1), 1.35, .054), ((-.42, .36, 2.36), (.45, .1, -1), 1.15, .046), ((.58, -.02, 2.26), (-.25, -.7, -1), .80, .040), ((.16, .40, 2.38), (-.6, 0, -.8), .80, .030))): m += root(ch, p, w, l, r, 20 + i, .55, .25, .040, .42, 2, 9, .22)
    out = [Piece('roots', *joined(*m), MAT['bark'], 'Chest', dense=.9)]
    arm_ = Heap([r for r in R if r.bone == 'ArmL' and r.name is None], .035); m = root(arm_, J('ArmL') + (-.05, .1, .30), (.5, .1, -1), .85, .042, 41, .4, .25, .040, .4, 2, 9, .2) + root(arm_, J('ArmL') + (.0, -.15, .30), (.8, -.3, -1), .60, .028, 43, .4, .25, .040, .4, 1, 7, .2); out.append(Piece('roots', *joined(*m), MAT['bark'], 'ArmL', dense=.9)); g = np.random.default_rng(8); h = []
    for i in range(12): x = g.uniform(-.28, .30); q, n = bd.on([V(x, .7, g.uniform(1.12, 1.30))]); p = q[0] + n[0] * .004; l = g.uniform(.22, .55); r = g.uniform(.004, .011); s = V(g.uniform(-.06, .06), g.uniform(.02, .09), 0); h.append(swept([(*p, r), (*(p + s * .5 + V(0, .02, -l * .25)), r), (*(p + s * .7 + V(0, .02, -l * .6)), r * .75), (*(p + s * g.uniform(-.2, 1.2) - V(0, -.01, l)), r * .25)], 5, (1, 0, 0), 9))
    for i in range(9): x = g.uniform(.45, .66); q, n = ch.on([V(x, g.uniform(-.2, .3), 2.05)]); p = q[0]; l = g.uniform(.15, .40); r = g.uniform(.003, .006); h.append(swept([(*p, r), (*(p + V(.02, 0, -l * .4)), r), (*(p + V(g.uniform(-.05, .05), g.uniform(-.05, .05), -l)), r * .3)], 5, (1, 0, 0), 7))
    out.append(Piece('rootlet', *joined(*h), MAT['bark'], lambda v: {'Hip': (v[:, 2] < 1.36).astype(float), 'Chest': (v[:, 2] >= 1.36).astype(float)}, dense=.8)); return out
def gear(R):
    out = []; add = lambda n, m, mat, b, **k: out.append(Piece(n, *m, MAT[mat], b, **k)); bd = Heap([r for r in R if r.bone == 'Hip'], .10); O = J('Head') - V(0, -.46, 2.07); H_ = G.HD + O + V(0, -.05, .02)
    # Horns as old as the rest: one whole and split along its grain, one gone to a stump the crown sits against.
    P = [(.130, -.36, 2.235, .076), (.232, -.335, 2.300, .080), (.352, -.29, 2.290, .076), (.432, -.29, 2.200, .067), (.440, -.36, 2.090, .056), (.408, -.46, 2.020, .044), (.372, -.565, 2.015, .030), (.352, -.650, 2.055, .017), (.350, -.710, 2.110, .004)]
    for sg, br in ((-1, None), (1, .52)): h = horn([(*up_((x * sg, y + H_[1], z + H_[2])), w * GROW) for x, y, z, w in P], 16, 26, (0, 1, 0), br, 31 + sg, deep=.17, chip=1., slant=.16); out.append(horn_piece('horn', h, MAT['horn'], 'Head'))
    for sg in (1, -1): add('eye', orb(EYES[0 if sg > 0 else 1], (0, -1, 0), .0125, 10, 7), 'ember', 'Head')
    # The girdle of the office: bronze plates on two chains, green with age; one plate lost and the gap tied over with iron.
    Pt, Od = taut(bd, V(0, .05, 1.12), (0, 0, 1), .06, n=90); s = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(np.vstack([Pt, Pt[:1]]), axis=0), axis=1))]); n = 15; at = lambda u: (np.stack([np.interp((u % 1) * s[-1], s, np.append(Pt[:, k], Pt[0, k])) for k in range(3)]), unit(np.stack([np.interp((u % 1) * s[-1], s, np.append(Od[:, k], Od[0, k])) for k in range(3)]))); front = int(Od[:, 1].argmin()) / 90
    for i in range(n):
        u = front + i / n; p, o = at(u); o = unit(o * (1, 1, 0)); t = np.cross((0, 0, 1), o); w = s[-1] / n * .5
        if i in (4,): add('chain', links([p - t * w * 1.5 + o * .02 + V(0, 0, g), p + o * .025 + V(0, 0, g - .02), p + t * w * 1.5 + o * .02 + V(0, 0, g)], .040, .026, .010, (0, 0, 1), 12, 6), 'iron', girt) if (g := .0) == 0 else None; continue
        r = np.random.default_rng(i); A = np.stack([t, o, V(0, 0, 1)]); h = (.085, .070)[i % 2]; b = Rock('Hip', p + o * .016 + V(0, 0, r.uniform(-.008, .008)), (w * .86, .013, h), A @ tilt(0, r.uniform(-3, 3), 0) if False else A, 560 + i, 1., mat='bronze', name='plate', planes=[((1, 0, 0), w * .86), ((-1, 0, 0), w * .86), ((0, 1, 0), .013), ((0, -1, 0), .012), ((0, 0, 1), h), ((0, 0, -1), h), ((1, 0, -1), (w * .86 + h) * .72 - .012), ((-1, 0, -1), (w * .86 + h) * .72 - .012)], rough=.25, worn=.004, warp=.002, flakes=1, tris=170); f0 = b.c + o * .013
        b.carve = carved(f0, t, (0, 0, 1), o, (lambda u, v, q=h: np.maximum(np.maximum(np.abs(u) - w * .60, np.abs(v) - q * .74), .002 - mark(u, v - .008, .024))) if i % 2 == 0 else (lambda u, v, q=h: np.abs(np.maximum(np.abs(u) / (w * .6), np.abs(v) / (q * .7)) - .9) * w * .6 - .004), .006, .3, i); q = made([b], MAT, .0045)[0]; q.bone = girt; out.append(q)
        p2, o2 = at(u + .5 / n)
        if i not in (3,): add('ring', swept([(*(p2 + o2 * (.022 + .012 * cos(a)) + unit(np.cross((0, 0, 1), o2)) * .026 * sin(a) + V(0, 0, z)), .0065) for a in np.linspace(0, 2 * pi, 11)[:-1] for z in (.035,)], 6, (0, 0, 1), closed=True), 'iron', girt); add('ring', swept([(*(p2 + o2 * (.022 + .012 * cos(a)) + unit(np.cross((0, 0, 1), o2)) * .026 * sin(a) + V(0, 0, -.035)), .0065) for a in np.linspace(0, 2 * pi, 11)[:-1]], 6, (0, 0, 1), closed=True), 'iron', girt)
    # Before it hang the plates of the apron, three deep, ring in ring; at the sides votive tablets.
    p0, o0 = at(front); o0 = unit(o0 * (1, 1, 0)); t0 = np.cross((0, 0, 1), o0)
    for j, (dx, m) in enumerate(((-.105, 3), (0., 4), (.105, 2))):
        z = p0[2] - .085
        for i in range(m):
            h = .062; c = V(0, p0[1], 0) + o0 * .022 + t0 * dx + V(0, 0, z - h - .012); A = np.stack([t0, o0, V(0, 0, 1)]); w = .046; b = Rock('ClothF', c, (w, .010, h), A, 600 + 10 * j + i, 1., mat='bronze', name='plate', planes=[((1, 0, 0), w), ((-1, 0, 0), w), ((0, 1, 0), .010), ((0, -1, 0), .009), ((0, 0, 1), h), ((0, 0, -1), h)] + ([((1, 0, -1.2), h * .82), ((-1, 0, -1.2), h * .82)] if i == m - 1 else []), rough=.25, worn=.004, warp=.002, flakes=1, tris=130); b.carve = carved(c + o0 * .010, t0, (0, 0, 1), o0, lambda u, v: np.abs(np.maximum(np.abs(u) / .034, np.abs(v) / .050) - .95) * .034 - .003, .005, .3, i); out += made([b], MAT, .0045)
            for x in (-.026, .026): add('ring', swept([(*(c + o0 * .014 * cos(a) + t0 * x + V(0, 0, h + .010 + .022 * sin(a))), .005) for a in np.linspace(0, 2 * pi, 10)[:-1]], 5, t0, closed=True), 'iron', 'ClothF')
            z -= 2 * h + .020
    r = np.random.default_rng(4)
    for q, sg in (('L', 1), ('R', -1)):
        for i, (a, l, w) in enumerate(((.85, .27, .085), (1.38, .34, .092)) if sg > 0 else ((.95, .33, .092), (1.50, .24, .082))):
            nn = V(sg * sin(a), -cos(a), 0); t = np.cross((0, 0, 1), nn); far_ = float(np.max(((Pt - V(0, .05, 0)) @ nn)[np.abs((Pt - V(0, .05, 0)) @ t) < .12])); c = V(0, .05, .985) + nn * (far_ + .030); dn = unit(V(0, 0, -1) + nn * .10 + t * r.uniform(-.06, .06)); A = np.stack([t, nn, -dn]); A[1] = np.cross(A[2], A[0]); b = Rock('Board' + q, c + dn * l * .5, (w, .022, l * .5), A, 640 + i + 5 * (sg < 0), 1., mat='ashlar', name='tablet', planes=[((1, 0, 0), w), ((-1, 0, 0), w), ((0, 1, 0), .022), ((0, -1, 0), .022), ((0, 0, 1), l * .5), ((r.uniform(-.5, .5), 0, -1), l * .5)], rough=.4, worn=.006, warp=.003, flakes=3, tris=420); f0 = b.c + A[1] * .022; b.carve = several(carved(f0, A[0], A[2], A[1], lambda u, v, l=l, w=w: np.minimum(np.maximum(np.abs(np.modf(np.abs(v + 5) / .034)[0] - .5) * .034 - .005, np.maximum(np.abs(u) - w * .62, v - l * .14)), mark(u, v - l * .30, .030)), .008, .4, i)); out += made([b], MAT, .0055)
            for x in (-.55, .55): s0 = c + t * w * x; add('hanger', links([s0 + V(0, 0, .085), s0 + V(0, 0, .02), s0 + dn * .03 + A[1] * .02], .028, .019, .007, t, 10, 5), 'iron', hang('Board' + q, 1.02, .97))
    # The chain it was made fast to the gate with: twice round the pillar arm, up through a staple in the capital, and a broken end hanging down the back.
    e, p = J('ElbowR'), J('PalmR'); d = unit(p - e); el = Heap([r for r in R if r.bone == 'ElbowR'], .05); u, v = V(1, 0, 0), np.cross(d, V(1, 0, 0)); Tm = np.linspace(0, 1, 60); q = np.stack([e + d * (.13 + .15 * t + .01 * sin(8 * t)) + (u * cos(t * 4.1 * pi) + v * sin(t * 4.1 * pi)) * .4 for t in Tm]); add('wound', links(drop(el, q, e, d), .068, .045, .0175, d, 11, 6, 4), 'iron', 'ElbowR')
    c, o = Heap([r for r in R if r.bone == 'ElbowL'], .05), V(.6, -.8, 0); e, p = J('ElbowL'), J('PalmL'); m, eye, o = shackle(lerp(e, p, .99), unit(p - e), Heap([r for r in R if r.bone in ('ElbowL', 'PalmL')], .05), .024, .046, 1, open_=(.7, -.5, .1)); add('manacle', m, 'iron', 'ElbowL'); s0 = eye + o * .03; add('link', links([s0, s0 + V(.015, 0, -.09), s0 + V(.02, 0, -.27)], .046, .030, .0125, (0, 1, 0), 12, 6, 3), 'iron', 'ElbowL')
    return out
def moss(m, n, fine):
    # Only where water stays: hollows and joints that look up or are shut in, more of it on the left and behind.
    P, up, ao = m['P'], m['N'][:, 2], m['ao']; side = .45 + .75 * smooth(P[:, 0] + .8 * (P[:, 1] - .1), -.35, .45); q = smooth(ao + .12 * n + .08 * fine, .93, .62) * smooth(up + .35 * n, -.25, .35); q = np.maximum(q, m.get('crack', 0) * smooth(up, -.2, .3) * .8); return np.clip(q * side * smooth(fbm(P * 5, 3, 41), -.22, .02) * 1.3 * smooth(P[:, 2], .25, .6), 0, 1)
def amber(m, o): P = m['P']; q = smooth(m['ao'], .22, .05) * smooth(np.linalg.norm((P - V(0, .0, 1.75)) * (1, 1, .8), axis=1), .50, .20); o['glow'] = srgb('d9a050')[None] * (.08 * q * np.clip(.5 + fbm(P * 14, 2, 3), 0, 1))[:, None]
def bronze(m):
    # Nearly black with age. It is bare only where the plates have rubbed on one another; green lies under what holds water and runs down from there, nowhere else.
    P = m['P']; n, b, f = fbm(P * 40, 4, 2), fbm(P * 9, 3, 1), fbm(P * 160, 2, 3); e = mats.edge(m, .20, .9) * smooth(n, -.2, .3); c = mix(srgb('4a3a24'), srgb('1e1710'), np.clip(.45 + n, 0, 1)); c = mix(c, srgb('8f7444'), e * .7); run = smooth(fbm(P * (34, 34, 3.2), 3, 7), .10, .34) * smooth(b, -.12, .25); cup = smooth(m['ao'], .62, .25) * smooth(n + .5 * b, -.15, .25); g = np.clip(np.maximum(run * .75, cup) * (1 - e), 0, 1); c = mix(c, mix(srgb('3d5248'), srgb('1e2a25'), np.clip(.45 + n + f * .4, 0, 1)), g * .85)
    return dict(col=c, rough=np.clip(.55 + .33 * g - .15 * e + .05 * f, .32, .95), metal=np.clip(1 - 1.2 * g, 0, 1) * .85, H=.0008 * g * (n + f) + .0003 * n)
def mortar_(m):
    # Kista's lime, gone soft and brown, and where wet gets in, moss.
    o = packed('352e22', '857d69', '8d846c', '3d3225')(m); P = m['P']; n, fine = fbm(P * 13, 4, 2), fbm(P * 95, 3, 3); q = moss({**m, 'ao': np.minimum(m['ao'], .75)}, n, fine); q = np.maximum(q, .75 * smooth(fbm(P * 3.4, 2, 43), .06, .24) * smooth(m['N'][:, 2], -.5, .3)); o['col'] = mix(o['col'], mix(srgb('48521f'), srgb('1b2410'), np.clip(.5 + .9 * fine + .4 * n, 0, 1)), np.clip(q * 1.2, 0, .9)); o['H'] = o['H'] + .004 * q * (1 + .7 * fine); amber(m, o); return o
MAT = dict(G.MAT); MAT.update(stone=stone('4d4a44', '27251f', '8e897c', '6a675d', '565446', bed=.06, lichen=.7, runs=.7, moss=moss, glow=amber, damp=.5), ashlar=stone('6e685a', '3b372e', 'a39a85', '8a826e', '5c5a4e', lichen=.75, runs=.8, moss=moss, glow=amber, pocks=.9, tone=.20, damp=.5), face=stone('958d78', '4c4638', 'c6bda4', '9c9480', '7f7862', lichen=.55, runs=.9, damp=0., moss=moss, pocks=.8, tone=0., glow=G.hollows), fore=stone('57544a', '2c2a23', '99937f', '74705f', '5e5c4a', bed=.06, lichen=.7, runs=.6, moss=moss, glow=amber), core=mortar_, horn=hornskin('2f2b25', '625a4b', '8b8471', '171410', stain='5b6046'), ember=lambda m: dict(col=np.tile(srgb('0e0a06'), (len(m['P']), 1)), rough=.25, glow=srgb('d08a3c')[None] * (.01 + .16 * np.clip(-m['N'][:, 1], 0, 1)[:, None] ** 5)), bark=bark('463c30', '1a1611', '74695a'), bronze=bronze, iron=iron(much=.85))
def stones():
    U, D, K, C_ = head(); R = trunk() + arm('L') + arm('R') + leg('L') + leg('R') + K; fit(R, .007, -.026); fit(C_, .004); return R, U, D, C_
def teeth():
    # Behind the sill a few worn stumps, hardly seen.
    return []
def build(size=2048, fine=None, layout=True):
    fine = fine or (.0085 if layout else .011); R, U, D, C_ = stones(); ps = made(R, MAT, fine, tris=.84) + made(U + D + C_, MAT, fine * .62) + made(pins(R, None, 20, 6, across=True, tris=80), MAT, .007); ps += G.earth(R, 5400, packing(), MAT['core']); ps += gear(R) + growth(R); print('  ', sum(len(p.f) for p in ps), 'triangles', {k: sum(len(p.f) for p in ps if p.name.rstrip('0123456789') == k) for k in sorted({p.name.rstrip('0123456789') for p in ps})}); return Beast(NAME, B, hollow(ps), size, packing(), .035, 5) if layout else ps
def over():
    # It rests longer after a blow than its kin, and the game draws the whole motion out to match; so where theirs is still falling its own has landed. Both fists are down
    # as soon as the blow counts, and they lie there.
    def smash(a, q, e, L, m, at): w = a * .66; h = lambda g: {w * .4: m(-g * .20, -.42, .02), w: m(-g * .22, .04, 1.60), a - .15: m(-g * .30, -.10, 1.58), a - .06: m(-g * .44, -.76, .95), a + .02: m(-g * .46, -.60, .06), e: m(-g * .46, -.52, .0), e + .34: m(-g * .44, -.50, .0)}; t = {w * .4: (-10, 0, 0), w: (-155, 0, 0), a - .15: (-138, 0, 0), a - .06: (-70, 0, 0), a + .03: (-8, 0, 0), e + .3: (-6, 0, 0)}; return {'HandR': h(-1), 'HandL': h(1), 'HandR.turn': t, 'HandL.turn': t, 'Body': {w * .4: at(0, .02, -.16), w: at(0, .10, .10), a - .15: at(0, .04, .12), a + .02: at(0, -.26, -.26), e + .30: at(0, -.26, -.30)}, 'Hip': {w * .4: (18, 0, 0), w: (-12, 0, 0), a + .02: (25, 0, 0), e + .3: (28, 0, 0)}, 'Chest': {w * .4: (22, 0, 0), w: (-26, 0, 0), a - .15: (-22, 0, 0), a + .02: (33, 0, 0), e + .3: (36, 0, 0)}}
    return dict(Smash=smash)
def rig():
    R = G._rig(B, STRIKES, gd_={}, idle_={'Chest': (7, 0, 2), 'Head': (0, 0, 0)}, stoop=4, crouch=.05, over=over(), turn=[0, -34, 46, 232, 322, 350, 360, 360])
    return G.fall(R)
SOFT = [(('rootlet',), 'H', dict(size=.10, least=.06, firm=1.6)), (('link',), 'K', {})]
SHOTS = [((-3.6, -5, 2.6), (0, .0, 1.42), 3.5), ((-6, -.01, 1.6), (0, .05, 1.42), 3.5), ((0, -6, 1.6), (0, 0, 1.42), 3.5), ((-1.1, -3.4, 2.4), (0, -.62, 2.20), 1.1), ((3.2, 5, 2.8), (0, .05, 1.46), 3.5), ((.6, -4.2, 2.0), (.05, -.2, 1.72), 1.4)]
