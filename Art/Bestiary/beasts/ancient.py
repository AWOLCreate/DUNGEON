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
def N(bone, at, half, r=(0, 0, 0), seed=0, **k): return Rock(bone, at, half, tilt(*r), seed, **{**dict(q=1.3, worn=.018, corners=6, jitter=12, bed=(.2, .1, 1)), **k})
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
    R = T('Chest', c, (.43, .105, .245), seed=400, axes=A, rank=1e5, hard=True, tris=3000, flakes=9, corners=2, name='frieze', dense=1.35, split=(c + V(-.20, 0, .1), unit((1, .1, -.55)), (0, .014, .016)), rough=.4, worn=.011, warp=.005); f0 = c + out * .105; R.carve = several(carved(f0, A[0], A[2], out, panel, .040, .30, 7), carved(f0, A[0], A[2], out, folds_, .012, .4, 8)); return R
def lintel():
    # The beam of the gate: two bands, a row of dentils under the upper one, letters nobody reads; an end of it gone.
    c = V(.04, .20, 2.26); A = tilt(-10, -2, -2); f0 = c - A[1] * .165; b0 = c + A[1] * .165
    def cut(u, v): band = np.maximum(np.abs(v + .015) - .008, np.abs(u) - .8); den = np.maximum(np.abs(v - .034) - .026, np.abs(np.modf(np.abs(u + 5) / .108)[0] - .5) * .108 - .019); return np.minimum(band, den)
    def let(u, v): i = np.floor((u + 3) / .045); q = (u + 3) / .045 - i - .5; r = np.abs(np.sin(i * 12.9898) * 43758.5453) % 1; s = np.where(r < .33, np.abs(q) - .13, np.where(r < .66, np.abs(np.abs(q) - .26) - .09, np.minimum(np.abs(q + (v + .062) * 9 * (r - .8) * 5) - .11, np.abs(v + .062) * 22 - .1))) * .045; return np.maximum(s, np.abs(v + .062) - .024)
    R = T('Chest', c, (.545, .165, .118), seed=402, axes=A, rank=1e6, hard=True, tris=2600, flakes=9, corners=1, name='lintel', rough=.45, warp=.006, bed=None); R.plane(A[0] * .8 - A[2] * .5 - A[1] * .2, c + A[0] * .53, 1.6); R.carve = several(*[carved(p, A[0], A[2], n, w, d, .35, i) for i, (p, n) in enumerate(((f0, -A[1]), (b0, A[1]))) for w, d in ((cut, .024), (let, .012))]); return R
def arch():
    # What stands of it: the springer and four voussoirs with the key among them, and on the other side one stump.
    o = V(.03, .21, 2.360); R = []; r0, r1 = .25, .44; r = np.random.default_rng(5)
    for i, (a, w, h, s) in enumerate(((16, 17, 0, 0), (47, 14, .004, .8), (74, 12.5, -.006, -1.2), (99, 12.0, .050, 1.5), (124, 12.5, -.012, -.8), (149, 12, .006, 1.), (171, 9.5, -.004, 0))):
        t = radians(a + s + 2.2); d = V(cos(t), 0, sin(t)); x = V(sin(t), 0, -cos(t)); A = np.stack([x, V(0, 1, 0), d]); k = i == 3; m = o + d * ((r0 + r1) / 2 + h / 2) + V(0, r.uniform(-.012, .012), 0); w_ = radians(w); rm = (r0 + r1) / 2; hh = (r1 - r0) / 2 + h / 2
        p = [((cos(w_ * .97), 0, -sin(w_ * .97)), rm * sin(w_) * cos(w_) * 1.0 if False else rm * sin(w_) - .003), ((-cos(w_ * .97), 0, -sin(w_ * .97)), rm * sin(w_) - .003), ((0, 1, 0), .135 + .012 * k), ((0, -1, 0), .135 + .02 * k), ((0, 0, 1), hh), ((0, 0, -1), hh)]
        if i in (4, 6): p.append((unit((-.8, .2, .9)), .120))
        q = Rock('Chest', m, (rm * sin(w_) * 1.3, .15, hh), A, 410 + i, 1., planes=p, mat='ashlar', name='arch', tag='arch', rank=7., worn=.010, rough=.5, warp=.005, flakes=6, tris=720 if k else 420, dense=1.1)
        cs = [carved(m + A[1] * g * (.135 + (.012 if g > 0 else .02) * k), A[0] * 1., A[2], A[1] * g, lambda u, v, y=rm + h / 2: np.minimum(np.abs(np.hypot(u, v + y) - r0 - .045) - .006, np.abs(np.hypot(u, v + y) - r1 + .035) - .006) if y is not None else u, .012, .3, 9) for g in (1, -1)]
        if k: cs = [carved(m + A[1] * g * (.135 + (.012 if g > 0 else .02)), A[0] * 1., A[2], A[1] * g, lambda u, v: np.maximum(np.maximum(np.abs(u) - .056, np.abs(v) - .100), .003 - mark(u, v - .012, .040)), .014, .25, 9) for g in (1, -1)]
        q.carve = several(*cs); R.append(q)
    return R
def trunk():
    R = [N('Hip', (-.29, .08, 1.07), (.25, .28, .17), (4, 8, 6), 1, rank=1.4, tris=700), T('Hip', (.29, .07, 1.06), (.23, .28, .15), (-3, -7, -5), 2, rank=1.4), N('Hip', (0, -.16, 1.01), (.17, .15, .16), (-10, 3, 0), 3), T('Hip', (.02, .30, 1.06), (.25, .14, .16), (8, 0, 4), 4)]
    # The belly is a wall: three courses, laid by somebody, pushed about since.
    R += [T('Hip', (-.22, -.06, 1.30), (.20, .25, .095), (-4, 3, 4), 5, tris=700), T('Hip', (.17, -.05, 1.305), (.19, .26, .10), (-2, -4, -5), 6, tris=700), T('Hip', (.40, .05, 1.31), (.08, .20, .09), (0, 5, -12), 7, tris=300)]
    R += [T('Chest', (-.36, .00, 1.50), (.12, .24, .095), (-5, 6, 10), 8), T('Chest', (-.06, -.11, 1.505), (.18, .24, .10), (-8, -2, 0), 9, tris=700), T('Chest', (.29, -.05, 1.50), (.17, .25, .095), (-6, -6, -7), 10, tris=700)]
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
    R += hand(F, 'L', 'stone', 470 + 40 * (q == 'R'), bed=(.2, .3, 1)); return R if q == 'L' else [keepmirror(r) for r in R]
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
def head():
    # The keeper's face: planes like the Grave Brute's, squarer, cut once by a mason and weathered since; round it the mural crown, five merlons of seven.
    U, D, K = G.head(); O = J('Head') - V(0, -.42, 2.07); k = lambda at, half, r, s, **q: Rock('Head', V(*at) + G.HD + O, half, tilt(*r), s, **{**dict(tris=420, warp=.004, worn=.007, flakes=4, corners=2, jitter=2, q=1.0, rough=.5, dense=1.35, mat='face'), **q})
    for r in U + D: r.c = r.c + O; r.D[:] = r.D + r.N @ O
    for r in K: d = V(0, -.0, .02); r.c = r.c + d; r.D[:] = r.D + r.N @ d
    lo = k((.0, -.555, 2.232), (.225, .078, .050), (22, 2, 1), 520, rank=1e5, hard=True, tris=700, corners=1, flakes=4); f0 = lo.c - lo.A[1] * .078; lo.carve = carved(f0, lo.A[0], lo.A[2], -lo.A[1], lambda u, v: np.minimum(np.abs(v + .020) - .005, np.abs(np.hypot((np.abs(u + 5) % .064) - .032, v - .012) - .015) - .004), .009, .25, 4)
    U = [U[0], lo] + U[3:]; U[4].rank = 60.; crown = []; o = V(0, -.36, 2.315) + G.HD + O
    for i, (a, h) in enumerate(((-78, .060), (-47, .085), (-15, .030), (16, .095), (48, .080), (80, .035))):
        t = radians(a); d = V(sin(t) * .205, -cos(t) * .215, 0); y = unit(d); A = np.stack([V(cos(t), sin(t), 0), y, V(0, 0, 1)]) @ np.eye(3); crown.append(Rock('Head', o + d + V(0, 0, h * .5 - .01), (.052, .036, .042 + h * .5), A, 530 + i, 1.0, 2, .006, rough=.6, warp=.004, flakes=3, tris=260, mat='ashlar', rank=2., name='crown', dense=1.3, jitter=2))
    for i, a in enumerate((-60, -20, 20, 60)): t = radians(a); d = V(sin(t) * .195, -cos(t) * .205, 0); A = np.stack([V(cos(t), sin(t), 0), unit(d), V(0, 0, 1)]); crown.append(Rock('Head', o + d + V(0, 0, -.040), (.078, .046, .030), A, 540 + i, 1.0, 1, .006, rough=.5, warp=.004, flakes=3, tris=220, mat='ashlar', rank=2., name='crown', dense=1.3, jitter=2, tag='ring'))
    global BIG_; BIG_ = O + V(0, -.30, 2.05)
    for r in U + D + crown: larger(r, BIG_)
    return U, D, K, crown
GROW = 1.13
def up_(p, o=None): o = BIG_ if o is None else o; return o + (np.asarray(p, float) - o) * GROW
def larger(r, o, s=GROW):
    r.c = up_(r.c, o); r.half = np.asarray(r.half) * s; r.D[:] = s * r.D + (1 - s) * (r.N @ o); q = lambda P: np.asarray(P, np.float32) / s + (o * (1 - 1 / s)).astype(np.float32); r.cut = [lambda P, c=c: c(q(P)) * s for c in r.cut]
    if r.carve is not None: r.carve = lambda P, d, c=r.carve: c(q(P), d / s) * s
def packing():
    s = Sculpt(.06); a, e, p = J('ArmL'), J('ElbowL'), J('PalmL'); t, n, f = J('ThighL'), J('ShinL'), J('FootL')
    s.limb('Hip', [(0, .07, .99, .37, .20), (0, .06, 1.12, .36, .23), (0, .04, 1.36, .34, .22)], .08); s.limb('Chest', [(0, .04, 1.40, .34, .22), (0, .0, 1.62, .42, .25), (0, -.03, 1.92, .52, .25), (0, .06, 2.14, .48, .20)], .10)
    s.limb('ArmL', [(*(a - (.12, 0, 0)), .15), (*a, .17), (*lerp(a, e, .6), .12, .135), (*e, .11, .125)], .05, sym=True); s.limb('ElbowL', [(*e, .115, .125), (*lerp(e, p, .5), .12, .135), (*p, .11, .13)], .04, sym=True); g = F['L']; s.limb('PalmL', [(*p, .11, .125), (*g.at(.12), .15, .08), (*g.at(.21), .18, .055)], .03, wide=g.a, sym=True)
    s.limb('ThighL', [(*(t + (0, .02, .02)), .20), (*lerp(t, n, .5), .145, .155), (*n, .12, .125)], .06, sym=True); s.limb('ShinL', [(*n, .122, .128), (*lerp(n, f, .5), .12, .13), (*(f + (0, 0, -.05)), .13, .14)], .04, sym=True); O = J('Head') - V(0, -.42, 2.07); s.limb('Neck', [(0, .04, 2.10, .22, .17), (0, -.26, 2.05, .16, .14), (0, -.44, 2.08, .12, .11)], .06); s.ball('Head', up_(V(0, -.40, 2.13) + G.HD + O), (.130, .141, .107), .04); s.ball('Jaw', up_(V(0, -.44, 1.99) + G.HD + O), (.113, .135, .04), .02); return s
def growth(R):
    # Roots: in at the lintel's broken end, over the left shoulder's side of the back, down between the courses; a few hang free.
    bd = Heap([r for r in R if r.bone in ('Chest', 'Hip') and r.name != 'arch'], .035); ch = Heap([r for r in R if r.bone == 'Chest'], .035); m = []
    for i, (p, w, l, r) in enumerate((((.52, .33, 2.34), (-.5, .1, -1), .95, .030), ((.38, .38, 2.38), (-.1, 0, -1), .85, .026), ((.60, -.05, 2.25), (-.3, -.6, -1), .75, .024), ((.20, .40, 2.38), (-.5, 0, -1), .70, .020), ((.50, .16, 2.36), (-1, .1, .1), .60, .022))): m += root(ch, p, w, l, r, 20 + i, .55)
    out = [Piece('roots', *joined(*m), MAT['bark'], 'Chest', dense=.9)]
    arm_ = Heap([r for r in R if r.bone == 'ArmL' and r.name is None], .035); m = root(arm_, J('ArmL') + (-.05, .1, .30), (.4, .2, -1), .60, .022, 41, .4) + root(arm_, J('ArmL') + (.0, -.15, .30), (.8, -.3, -1), .55, .018, 43, .4); out.append(Piece('roots', *joined(*m), MAT['bark'], 'ArmL', dense=.9)); g = np.random.default_rng(8); h = []
    for i in range(20): x = g.uniform(-.28, .30); q, n = bd.on([V(x, .7, g.uniform(1.12, 1.30))]); p = q[0] + n[0] * .004; l = g.uniform(.22, .55); r = g.uniform(.0035, .008); s = V(g.uniform(-.06, .06), g.uniform(.02, .09), 0); h.append(swept([(*p, r), (*(p + s * .5 + V(0, .02, -l * .25)), r), (*(p + s * .7 + V(0, .02, -l * .6)), r * .75), (*(p + s * g.uniform(-.2, 1.2) - V(0, -.01, l)), r * .25)], 5, (1, 0, 0), 9))
    for i in range(9): x = g.uniform(.45, .66); q, n = ch.on([V(x, g.uniform(-.2, .3), 2.05)]); p = q[0]; l = g.uniform(.15, .40); r = g.uniform(.003, .006); h.append(swept([(*p, r), (*(p + V(.02, 0, -l * .4)), r), (*(p + V(g.uniform(-.05, .05), g.uniform(-.05, .05), -l)), r * .3)], 5, (1, 0, 0), 7))
    out.append(Piece('rootlet', *joined(*h), MAT['bark'], lambda v: {'Hip': (v[:, 2] < 1.36).astype(float), 'Chest': (v[:, 2] >= 1.36).astype(float)}, dense=.8)); return out
def gear(R):
    out = []; add = lambda n, m, mat, b, **k: out.append(Piece(n, *m, MAT[mat], b, **k)); bd = Heap([r for r in R if r.bone == 'Hip'], .10); O = J('Head') - V(0, -.42, 2.07); H_ = G.HD + O
    # Horns as old as the rest: one whole and split along its grain, one gone to a stump the crown sits against.
    P = [(.125, -.36, 2.265, .076), (.225, -.335, 2.330, .080), (.345, -.29, 2.315, .076), (.425, -.29, 2.215, .067), (.430, -.36, 2.100, .056), (.390, -.47, 2.035, .044), (.360, -.585, 2.055, .029), (.362, -.675, 2.125, .010)]
    for sg, br in ((-1, None), (1, .52)): h = horn([(*up_((x * sg, y + H_[1], z + H_[2])), w * GROW) for x, y, z, w in P], 16, 26, (0, 1, 0), br, 31 + sg, deep=.17, chip=1., slant=.16); out.append(horn_piece('horn', h, MAT['horn'], 'Head'))
    for sg in (1, -1): add('eye', orb(up_(V(sg * .072, -.492, 2.132) + H_), (0, -1, 0), .0105, 10, 7), 'ember', 'Head')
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
    P = m['P']; n, b, f = fbm(P * 40, 4, 2), fbm(P * 9, 3, 1), fbm(P * 160, 2, 3); e = mats.edge(m, .10, .7); g = np.clip(smooth(b + .8 * n + (1 - m['ao']) * 1.2 - .9 * e, -.15, .45), 0, 1); c = mix(srgb('4e3a22'), srgb('20170e'), np.clip(.45 + n, 0, 1)); c = mix(c, srgb('8f7446'), e * (1 - g) * .7); c = mix(c, mix(srgb('4a6457'), srgb('24332d'), np.clip(.45 + n + f * .4, 0, 1)), g * .92); return dict(col=c, rough=np.clip(.52 + .38 * g - .1 * e, .35, .95), metal=np.clip(1 - 1.15 * g, 0, 1), H=.0008 * g * (n + f) + .0003 * n)
MAT = dict(G.MAT); MAT.update(stone=stone('4d4a44', '27251f', '8e897c', '6a675d', '565446', bed=.06, lichen=.7, runs=.7, moss=moss, glow=amber, damp=.5), ashlar=stone('6e685a', '3b372e', 'a39a85', '8a826e', '5c5a4e', lichen=.7, runs=.8, moss=moss, glow=amber, pocks=.9, tone=.16, damp=.5), face=stone('7f7968', '3f3b31', 'aaa28d', '8d8674', '6a6455', lichen=.35, runs=.6, damp=0., moss=moss, pocks=.6), horn=hornskin('2f2b25', '625a4b', '8b8471', '171410', stain='5b6046'), ember=lambda m: dict(col=np.tile(srgb('0e0a06'), (len(m['P']), 1)), rough=.25, glow=srgb('d08a3c')[None] * (.01 + .16 * np.clip(-m['N'][:, 1], 0, 1)[:, None] ** 5)), bark=bark('463c30', '1a1611', '74695a'), bronze=bronze, iron=iron(much=.85))
def stones():
    U, D, K, C_ = head(); R = trunk() + arm('L') + arm('R') + leg('L') + leg('R') + K; fit(R, .012, .018); fit(U, .006); fit(D, .006); fit(C_, .005); return R, U, D, C_
def build(size=2048, fine=None, layout=True):
    fine = fine or (.0085 if layout else .011); R, U, D, C_ = stones(); ps = made(R, MAT, fine, tris=.88) + made(U + D + C_, MAT, fine * .65) + made(pins(R, None, 22, 6), MAT, .007); bd = packing(); ps.append(Piece.of('core', core(bd, .012), MAT['core'], 6500, bd)); O = J('Head') - V(0, -.42, 2.07); tt = G.teeth()
    for t in tt: t.v = up_(t.v + O).astype(np.float32); t.hv = up_(t.hv + O).astype(np.float32)
    ps += tt + gear(R) + growth(R); print('  ', sum(len(p.f) for p in ps), 'triangles', {k: sum(len(p.f) for p in ps if p.name.rstrip('0123456789') == k) for k in sorted({p.name.rstrip('0123456789') for p in ps})}); return Beast(NAME, B, hollow(ps), size, bd, .035, 5) if layout else ps
def rig(): return G._rig(B, STRIKES, gd_={}, idle_={'Chest': (7, 0, 2), 'Head': (0, 0, 0)}, stoop=4, crouch=.05)
SOFT = [(('rootlet',), 'H', dict(size=.10, least=.06, firm=1.6)), (('link',), 'K', {})]
SHOTS = [((-3.6, -5, 2.6), (0, .0, 1.42), 3.5), ((-6, -.01, 1.6), (0, .05, 1.42), 3.5), ((0, -6, 1.6), (0, 0, 1.42), 3.5), ((-1.1, -3.4, 2.4), (0, -.58, 2.14), 1.1), ((3.2, 5, 2.8), (0, .05, 1.46), 3.5), ((.6, -4.2, 2.0), (.05, -.2, 1.72), 1.4)]
