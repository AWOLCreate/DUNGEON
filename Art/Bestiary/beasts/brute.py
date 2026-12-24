# The Grave Brute: the first of its kind. A cairn that got up. Greywacke boulders bearing on one another round a packed core, bent under the coped
# coffin lid it was buried beneath; a grave marker its shoulder closed round; the girdle, boards and irons that were put on it to keep it down.
from stonefolk import *
NAME = 'Brute'
PL = dict(Chest=(0, .07, 1.44), Neck=(0, -.20, 2.00), Head=(0, -.42, 2.07), Jaw=(0, -.46, 2.00), HornTip=(0, -.88, 2.23), Arm=(.66, -.02, 1.98), Elbow=(.90, .06, 1.42), Palm=(.90, -.22, .98)); SZ = dict(size=1.24)
B, F = skeleton(PL, fists=dict(L=SZ, R=SZ))
J = lambda k: B[k][0]
BED = unit((.16, .10, 1)); SLAB_UP = unit((.02, -.32, 1)); SLAB_N = unit(np.cross((1, 0, .0), SLAB_UP) * (-1 if np.cross((1, 0, 0), SLAB_UP)[1] < 0 else 1)); SLAB = V(.02, .36, 1.96)
def S(bone, at, half, r=(0, 0, 0), seed=0, **k): return Rock(bone, at, half, tilt(*r), seed, **{**dict(bed=BED), **k})
def trunk():
    # Few and large. No courses: each lies where its weight took it, and two small ones are wedged where the large ones do not meet.
    b = dict(q=1.32, worn=.018, corners=6, jitter=12); R = []
    R += [S('Hip', (-.26, .08, 1.05), (.23, .27, .17), (4, 10, 6), 1, rank=1.4, tris=700, **b), S('Hip', (.25, .06, 1.07), (.23, .28, .16), (-3, -12, -5), 2, rank=1.4, tris=700, **b), S('Hip', (0, -.14, 1.00), (.16, .15, .16), (-10, 3, 0), 3), S('Hip', (.02, .28, 1.05), (.22, .14, .18), (8, 0, 4), 4)]
    R += [S('Hip', (.07, -.07, 1.31), (.31, .27, .165), (-6, 9, -6), 5, rank=1.6, tris=900, **b), S('Hip', (-.27, .02, 1.33), (.16, .23, .17), (0, 22, 10), 6, **b)]
    # The breast: one great stone and two that hold against it, leaning out over the belly; the wedge that locks them.
    R += [S('Chest', (-.25, -.14, 1.80), (.34, .31, .27), (-14, 16, 12), 10, rank=1.8, tris=1300, flakes=11, cracks=1, **b), S('Chest', (.29, -.13, 1.93), (.32, .31, .20), (-14, -14, -8), 14, rank=1.5, tris=1000, flakes=9, **b), S('Chest', (.25, -.08, 1.62), (.27, .28, .16), (-8, -6, -10), 11, tris=760, **b), S('Chest', (.02, -.33, 1.64), (.11, .09, .13), (-14, 20, 0), 12, tris=340)]
    R += [S('Chest', (-.34, .05, 2.17), (.28, .27, .16), (-18, 14, 0), 15, tris=700, **b), S('Chest', (.29, .06, 2.22), (.30, .26, .16), (-20, -12, 3), 16, tris=700, **b), S('Chest', (.0, .10, 2.27), (.13, .19, .12), (-14, 0, 0), 17, rank=.6)]
    R += [S('Chest', (-.27, .25, 1.60), (.24, .16, .24), (14, 0, 6), 18), S('Chest', (.29, .25, 1.58), (.24, .16, .24), (14, 0, -6), 19), S('Hip', (0, .28, 1.32), (.26, .14, .13), (10, 0, 0), 20)]
    return R
def limbs():
    R = []; a, e, p = J('ArmL'), J('ElbowL'), J('PalmL'); d = unit(e - a); A = np.stack([unit(np.cross((0, 1, 0), d) * (1 if np.cross((0, 1, 0), d)[0] > 0 else -1)), V(0, 1, 0), d]); A[1] = np.cross(A[2], A[0]); f = unit(p - e); G = np.stack([V(1, 0, 0), np.cross(f, V(1, 0, 0)), f])
    k = lambda b, at, h, A, s, **q: Rock(b, at, h, A, s, **{**dict(bed=unit(A[2] + .25 * A[0])), **q})
    # Arm: one great boulder on the shoulder, two long stones below it, a cap at the elbow's point, and a forearm that grows toward the fist.
    R += [k('ArmL', a + (.085, .0, .03), (.265, .300, .290), tilt(-8, 26, 6), 50, q=1.34, worn=.02, rank=1.8, tris=1100, flakes=10, corners=7), k('ArmL', lerp(a, e, .56) + (.075, -.05, 0), (.130, .170, .230), A, 51, tris=700, q=1.28), k('ArmL', lerp(a, e, .56) + (-.065, .06, .01), (.125, .175, .220), A, 52, q=1.28)]
    R += [k('ElbowL', e + (.01, .135, -.015), (.105, .085, .110), tilt(20, 0, 0), 53, tris=420, q=1.3, mat='fore'), k('ElbowL', lerp(e, p, .57) + (.105, .01, .0), (.125, .190, .250), G @ tilt(0, 5, 0), 54, rank=1.4, tris=800, cracks=1, mat='fore'), k('ElbowL', lerp(e, p, .58) + (-.085, -.065, .0), (.120, .145, .235), G, 55, tris=640, mat='fore'), k('ElbowL', lerp(e, p, .60) + (-.055, .125, .0), (.125, .110, .220), G, 56, mat='fore')]
    R += hand(F, 'L', 'fore', seed=60, bed=(.2, .3, 1))
    # Leg: a pillar of short drums split lengthwise, a slab for the knee, a plinth for the foot.
    t, n, o = J('ThighL'), J('ShinL'), J('FootL')
    R += [k('ThighL', lerp(t, n, .47) + (.085, -.095, 0), (.160, .155, .215), tilt(-14, -12, 0), 70, rank=1.3, tris=760), k('ThighL', lerp(t, n, .47) + (.065, .125, .01), (.160, .135, .210), tilt(-10, -10, 6), 71), k('ThighL', lerp(t, n, .50) + (-.105, .015, -.01), (.095, .180, .190), tilt(-12, -8, 0), 72)]
    R += [k('ShinL', n + (.005, -.155, .0), (.125, .060, .115), tilt(-8, 0, 4), 73, tris=460, rank=.8), k('ShinL', lerp(n, o, .66) + (-.03, -.085, 0), (.180, .140, .185), tilt(4, 3, 8), 74, rank=1.3, tris=700), k('ShinL', lerp(n, o, .64) + (.07, .115, .0), (.145, .130, .185), tilt(4, -4, -10), 75), k('ShinL', lerp(n, o, .64) + (-.095, .10, .0), (.095, .135, .180), tilt(3, 3, 0), 76)]
    R += foot_(B, seed=80, bed=(.1, 0, 1)); L = R; return L + flip(L)
HD = V(0, -.10, -.03)          # the head hangs before the breast, not on top of it
FACE = dict(at=V(0, -.545, 2.175), s=1.08)
def head():
    # One stone for the skull, one for the jaw; the crack between them is the mouth.
    U, E = skull(FACE['at'], FACE['s'], 100, turn=(5, 2, 1)); D = jawbone(FACE['at'] + (.004, -.050, -.232), FACE['s'], 110, turn=(-3, 2, -2)); global EYES; EYES = E
    return [U], [D], [S('Neck', (.02, -.24, 2.05), (.19, .19, .15), (-20, 0, 4), 120, tris=460, rank=.6)]
def teeth():
    # Stumps of quartz in the crack of its mouth: five, no two alike, sunk in the stone that holds them.
    c, z = FACE['at'], FACE['s']; up = [shard(c + V(x, -.158 + abs(x) * .5, -.138) * z, (g, -.10, -1), l, w, 40 + i, e, .003, flat=.8) for i, (x, g, l, w, e) in enumerate(((-.082, .15, .070, .025, 'broken'), (.018, -.1, .056, .029, 'broken'), (.074, -.2, .080, .022, 'chisel')))]
    dn = [shard(c + V(x, -.128 + abs(x) * .5, -.182) * z, (g, .0, 1), l, w, 60 + i, e, .003, flat=.8) for i, (x, g, l, w, e) in enumerate(((-.040, .1, .062, .027, 'broken'), (.046, -.12, .050, .024, 'broken')))]
    return [flat_piece('tooth', up, MAT['quartz'], 'Head', 1.3), flat_piece('tooth', dn, MAT['quartz'], 'Jaw', 1.3)]
def lid():
    # A coped coffin lid: wider at the shoulders, two slopes to a ridge, a cross and Kista's mark left standing between sunk panels, one shoulder of it broken off.
    A = np.stack([unit(np.cross(SLAB_N, SLAB_UP)), SLAB_N, SLAB_UP]); A[0] *= np.sign(A[0][0]); n = V
    def panel(u, v):
        w = np.interp(v, [-.62, .62], [.30, .445]) - .050; rect = np.maximum(np.maximum(np.abs(u) - w, v - .545), -.60 - v); shaft = np.maximum(np.abs(u) - .034, v - .40); arm = np.maximum(np.abs(u) - w * .74, np.abs(v - .13) - .032); mk = mark(u, v - .32, .098); foot = np.maximum(np.abs(u) - np.interp(v, [-.60, -.47], [.12, .034]), v + .47); keep = np.minimum(np.minimum(np.minimum(shaft, arm), mk), foot); return np.maximum(rect, .004 - keep)
    def lines(u, v): t = np.abs(np.modf((v + 2.) / .052)[0] - .5) * .052 - .006; brk = fbm(np.stack([u * 24, np.floor((v + 2) / .052) * 3.1, v * 0], -1).reshape(-1, 3), 2, 4).reshape(u.shape); return np.maximum.reduce([.021 - t - .012, np.abs(np.abs(u) - .175) - .085, np.abs(v + .22) - .17, (.02 - brk) * .1])
    out = SLAB + SLAB_N * .075; R = Rock('Chest', SLAB, (.46, .10, .68), A, 200, 1., rough=.5, worn=.010, warp=.006, tris=3000, flakes=10, rank=1e6, cracks=0, mat='grave', name='lid', tag='g', dense=1.1, split=(SLAB + V(.16, 0, .36), unit((.8, .05, .75)), (.006, .016, -.010)), planes=[((1, 0, -.115), .385), ((-1, 0, -.115), .385), ((.17, 1, .02), .092), ((-.17, 1, .02), .092), ((0, -1, 0), .070), ((0, 0, 1), .66), ((0, 0, -1), .655), ((-.78, .2, 1), .70), ((.30, .5, 1), .70)])
    R.carve = several(carved(out, A[0], A[2], A[1], panel, .020, .30, 3), carved(out, A[0], A[2], A[1], lines, .026, .5, 6)); return R
def marker():
    # The headstone the right shoulder closed round: a wheel-cross, leaning, one arm of it gone.
    up = unit((-.40, .10, 1)); n = unit((-.15, 1, -.10)); A = ax(x=np.cross(up, n) * -1, z=up); A[0] = A[0] * np.sign(A[0][0]); A[1] = A[1] * np.sign(A[1][1]); c = V(-.50, .10, 2.40); top = c + up * .18
    def shape(P):
        u, v = (P - top) @ A[0].astype(np.float32), (P - top) @ A[2].astype(np.float32); up_ = np.maximum(np.abs(u) - .046 - .16 * np.clip(np.abs(v) - .05, 0, .2) * (v > 0) - .10 * np.clip(-v - .05, 0, .5), v - .20); ac = np.maximum(np.abs(v) - .044 - .17 * np.clip(np.abs(u) - .05, 0, .2), np.abs(u) - .205); return np.minimum(up_, ac)
    R = Rock('Chest', c, (.24, .050, .42), A, 210, 1., rough=.4, worn=.010, warp=.005, tris=900, flakes=0, rank=1e6, mat='grave', name='marker', tag='g', planes=[((1, 0, 0), .22), ((-1, 0, 0), .22), ((0, 1, 0), .046), ((0, -1, 0), .046), ((0, 0, 1), .37), ((0, 0, -1), .42), ((1, .15, .35), .185)], cut=(shape,)); R.carve = carved(top + A[1] * .046, A[0], A[2], A[1], lambda u, v: np.minimum(np.maximum(np.abs(u) - .010, np.abs(v + .02) - .15), np.maximum(np.abs(v) - .010, np.abs(u) - .15)), .010, .3, 5); return R
def packing():
    # What the stones are set in. It bends; they do not.
    s = Sculpt(.06); a, e, p = J('ArmL'), J('ElbowL'), J('PalmL'); t, n, f = J('ThighL'), J('ShinL'), J('FootL')
    s.limb('Hip', [(0, .07, .98, .34, .20), (0, .06, 1.12, .33, .22), (0, .05, 1.32, .29, .21)], .08); s.limb('Chest', [(0, .04, 1.36, .29, .21), (0, .0, 1.62, .37, .25), (0, -.03, 1.92, .48, .25), (0, .06, 2.16, .42, .20)], .10)
    s.limb('ArmL', [(*(a - (.12, 0, 0)), .15), (*a, .17), (*lerp(a, e, .6), .115, .135), (*e, .105, .115)], .05, sym=True); s.limb('ElbowL', [(*e, .108, .115), (*lerp(e, p, .5), .115, .13), (*p, .105, .12)], .04, sym=True); g = F['L']; s.limb('PalmL', [(*p, .105, .115), (*g.at(.12), .14, .07), (*g.at(.21), .17, .05)], .03, wide=g.a, sym=True)
    s.limb('ThighL', [(*(t + (0, .02, .02)), .19), (*lerp(t, n, .5), .135, .15), (*n, .110, .115)], .06, sym=True); s.limb('ShinL', [(*n, .112, .118), (*lerp(n, f, .5), .115, .125), (*(f + (0, 0, -.05)), .125, .135)], .04, sym=True); s.limb('Neck', [(0, .04, 2.08, .20, .17), (0, -.24, 2.03, .15, .13), (0, -.40, 2.06, .12, .11)], .06); s.ball('Head', V(0, -.40, 2.13) + HD, (.115, .125, .095), .04); s.ball('Jaw', V(0, -.44, 1.99) + HD, (.10, .12, .035), .02); return s
def gear(L, R):
    out = []; add = lambda n, m, mat, b, **k: out.append(Piece(n, *m, MAT[mat], b, **k)); bd = Heap([r for r in R if r.bone == 'Hip'], .10); el = {q: Heap([r for r in R if r.bone in ('Elbow' + q, 'Palm' + q)], .05) for q in 'LR'}
    U, D, N = L
    # Horns: old growth, the left all there but for its point, the right snapped where it turned.
    for q, sg in (('L', 1), ('R', -1)):
        P = [(.115, -.36, 2.275, .066), (.205, -.335, 2.345, .070), (.320, -.29, 2.350, .066), (.395, -.285, 2.265, .058), (.408, -.35, 2.150, .049), (.385, -.455, 2.085, .038), (.352, -.560, 2.078, .025), (.335, -.650, 2.118, .013), (.334, -.705, 2.165, .003)]; h = horn([(x * sg, y + HD[1], z + HD[2], w) for x, y, z, w in P], 16, 24, (0, 1, 0), None if q == 'L' else .60, 7 + (sg < 0), deep=.13); out.append(horn_piece('horn', h, MAT['horn'], 'Head'))
        e = EYES[0 if sg > 0 else 1]; add('eye', orb(e, (0, -1, .1), .0085, 10, 7), 'ember', 'Head')
    # Two tusks of the lower jaw, worn down to use.
    for sg, l in ((1, .115), (-1, .078)): c = FACE['at'] + V(sg * .102, -.138, -.200) * FACE['s']; h = horn([(*(c - (sg * .006, -.030, .030)), .030), (*(c + (sg * .006, .0, .012)), .034), (*(c + (sg * .016, -.018, l * .62)), .020), (*(c + (sg * .012, -.004, l * .92)), .006 if sg > 0 else .012)], 9, 6, (1, 0, 0), None if sg > 0 else .9, 20 + sg, .06, 12, .025); out.append(horn_piece('tusk', h, MAT['tusk'], 'Jaw', 1.3))
    m, p, d = belt(bd, 1.12, .066, .024, tip=.012, bow=.01); add('girdle', m, 'leather', girt); i0 = 0
    for i in range(4, 70, 6): add('boss', stud(p[i] + d[i] * .001, d[i], .021, .014, 9), 'iron', girt)
    m2, p2, d2 = belt(bd, 1.03, .032, .016, tip=-.022, bow=.03); add('girdle', m2, 'leather', girt)
    front = int(d[:, 1].argmin()); c0 = p[front] * (0, 1, 1) + V(0, -.012, -.01); k = clasp(c0, d[front] * (0, 1, 1), .080); k.mat = MAT['iron']; out.append(k)
    # Coffin boards hung from the girdle by iron: they were nailed over it.
    r = np.random.default_rng(9)
    for q, sg in (('L', 1), ('R', -1)):
        for i, (a, l, w) in enumerate(((.70, .40, .075), (1.12, .50, .080), (1.58, .44, .078)) if sg > 0 else ((.74, .47, .080), (1.20, .27, .078), (1.66, .43, .075))):
            n = V(sg * sin(a), -cos(a), 0); t = np.cross((0, 0, 1), n); far_ = max((p2 - V(0, .05, 0)) @ n) if False else float(np.max(((p2 - V(0, .05, 0)) @ n)[np.abs((p2 - V(0, .05, 0)) @ t) < .10])); c = V(0, .05, 1.045) + n * (far_ + .026); dn = unit(V(0, 0, -1) + n * .16 + t * r.uniform(-.05, .05)); A = np.stack([t, -np.cross(t, dn) if np.cross(t, dn) @ n < 0 else np.cross(t, dn), -dn]); b = Rock('Board' + q, c + dn * l * .5, (w, .016, l * .5), A, 300 + i + 10 * (sg < 0), 1., mat='wood', name='board', rough=.35, worn=.004, warp=.004, tris=300, flakes=3, planes=[((1, 0, r.uniform(-.05, .05)), w), ((-1, 0, r.uniform(-.05, .05)), w), ((0, 1, 0), .015), ((0, -1, 0), .015), ((0, 0, 1), l * .5), ((r.uniform(-.6, .6), 0, -1), l * .5), ((r.uniform(-1.4, 1.4), 0, -1), l * .55)]); out += made([b], MAT, .005, tris=1.)
            for z in (.05, .19): 
                if z < l - .1: y = A[1]; add('band', orient(swept([(*(c + dn * z + t * w * x + y * o), .017, .0045) for x, o in ((-1.05, .002), (-1.02, .021), (0, .023), (1.02, .021), (1.05, .002))], 6, dn, 9)), 'iron', 'Board' + q); [add('nail', stud(c + dn * z + t * w * x + y * .024, y, .011, .009, 7), 'iron', 'Board' + q) for x in (-.62, .66)]
            for x in (-.5, .5): s0 = c + t * w * x; add('hanger', links([s0 + n * .012 + V(0, 0, .085), s0 + n * .014 + dn * .0, s0 + A[1] * .012 + dn * .045], .026, .017, .006, t, 10, 5), 'iron', hang('Board' + q, 1.075, 1.03))
    edge_ = lambda a: p[int(((p - V(0, .05, 0)) @ V(sin(a), -cos(a), 0) / np.linalg.norm((p - V(0, .05, 0))[:, :2], axis=1)).argmax())]; T = lambda q: [tuple(edge_(a) + d[int(np.linalg.norm(p - edge_(a), axis=1).argmin())] * .012 + V(0, 0, z)) for a, z in q]
    add('hideF', tatter(T([(-.55, .035), (-.28, .02), (0, .01), (.26, .02), (.5, .03)]), (0, -.03, -1), .80, 3), 'shroud', hang('ClothF', 1.0, .86)); add('hideB', tatter(T([(2.5, .03), (2.8, .02), (3.14, .01), (3.5, .02), (3.85, .03)]), (0, .07, -1), .78, 6, (0, 1, 0), 26), 'shroud', hang('ClothB', 1.02, .88))
    # Irons. Left wrist: a cuff, and what is left of the chain with the lump of wall it was let into. Right forearm: the rest of the chain, wound on.
    w = el['L']; e, p = J('ElbowL'), J('PalmL'); d_ = unit(p - e); m, eye, o = shackle(lerp(e, p, .90), d_, w, .020, .040, 1, open_=(.6, -.2, .2)); add('manacle', m, 'iron', 'ElbowL')
    c = eye + o * .02; pts = [c, c + V(.015, 0, -.07), c + V(.018, .0, -.20), c + V(.015, .005, -.335)]; add('link', links(pts, .044, .028, .0105, (0, 1, 0), 12, 6, 3), 'iron', 'ElbowL'); z = pts[-1] + V(0, 0, -.045); lump = made([Rock('ElbowL', z, (.058, .050, .052), tilt(10, 20, 30), 333, 1.15, 6, .006, tris=200, flakes=4, mat='grave', name='link')], MAT, .006)[0]; lump.name = 'link'; out.append(lump)
    e, p = J('ElbowR'), J('PalmR'); d_ = unit(p - e); u = V(1, 0, 0); v = np.cross(d_, u); w = el['R']; T = np.linspace(0, 1, 60); q = np.stack([e + d_ * (.17 + .22 * t + .015 * sin(9 * t)) + (u * cos(t * 5.2 * pi) + v * sin(t * 5.2 * pi)) * .4 for t in T]); q = drop(w, q, e, d_) ; add('wound', links(q, .050, .033, .0125, d_, 12, 6, 4), 'iron', 'ElbowR'); return out
def drop(bd, pts, e, d):
    # Points brought straight in towards a limb's middle line until they touch it.
    P = np.array(pts, float); ax_ = e + ((P - e) @ d)[:, None] * d; o = P - ax_; o /= np.linalg.norm(o, axis=1, keepdims=True); lo, hi = np.zeros(len(P)), np.full(len(P), .45)
    for _ in range(18): m = (lo + hi) / 2; i = bd.at(ax_ + o * m[:, None]) < 0; lo = np.where(i, m, lo); hi = np.where(i, hi, m)
    return ax_ + o * (lo + .012)[:, None]
def spark(m):
    # What looks out: hardly a light.
    k = np.clip(-m['N'][:, 1], 0, 1)[:, None] ** 5; return dict(col=np.tile(srgb('0e0906'), (len(m['P']), 1)), rough=.18, glow=srgb('e8702a')[None] * (.012 + .20 * k))
def quartz(m): P = m['P']; n = fbm(P * 60, 4, 2); return dict(col=mix(srgb('8b8168'), srgb('453a2a'), np.clip(.35 + n * .9 + mats.grime(m, .6), 0, 1)), rough=np.clip(.66 + .2 * n, .5, .9), H=.0004 * n)
def linen(m):
    P = m['P']; w = fbm(P * (420, 420, 60), 2, 8) + fbm(P * (60, 60, 420), 2, 9); n, b = fbm(P * 30, 4, 2), fbm(P * 6, 3, 1); wet = smooth(P[:, 2] + .08 * b, .75, .45); c = mix(srgb('594f3f'), srgb('2c241b'), np.clip(.4 + .8 * b + .3 * n, 0, 1)); c = mix(c, srgb('1d1711'), np.clip(wet * .75 + mats.grime(m, .5), 0, .9)); return dict(col=c * (1 + .10 * w)[:, None], rough=.92 - .15 * wet, H=.0003 * w + .0008 * n)
def hollows(m, o):
    # Soot-dark in the holes of the face and the crack of the mouth, so that they are holes from far off as well.
    k = smooth(m['ao'], .50, .14); o['col'] = mix(o['col'], srgb('0f0c09'), k * .85); n = fbm(m['P'] * 20, 3, 6); o['col'] = mix(o['col'], srgb('3a3226'), smooth(m['ao'] + .25 * n, .78, .45) * .5)
def girth(m):
    # A strap that has been in the ground: black with it, stiff, scuffed pale only along its upper edge, soil in every crease.
    P = m['P']; n, b, f = fbm(P * 30, 4, 2), fbm(P * 7, 3, 1), fbm(P * 160, 3, 3); g1, g2 = cells(P * 230, 3); cr = smooth(np.abs(fbm(P * (60, 60, 14), 3, 5)), .05, .0); e = mats.edge(m, .15, .8); so = np.clip(smooth(b + .6 * n, -.05, .35) + mats.grime(m, .5), 0, 1); c = mix(srgb('2b2119'), srgb('120d09'), np.clip(.45 + n, 0, 1)); c = mix(c, srgb('6a5844'), e * np.clip(.4 + n, 0, 1) * .5); c = mix(c, srgb('453b2e'), so * .75); c = mix(c, srgb('0c0906'), cr * .7); return dict(col=c * (1 + .12 * f)[:, None], rough=np.clip(.80 + .12 * so - .15 * e, .5, .97), H=.0004 * np.clip(g2 - g1, 0, .5) - .0010 * cr + .0010 * so * (.5 + f))
MAT = dict(fore=stone('6a6a64', '383833', 'a9a698', '7c7f7e', '6e675a', bed=.10, lichen=.55, runs=.45), face=stone('857f70', '453f34', 'bfb7a2', '918d7e', '7f745e', bed=.16, lichen=.5, runs=.9, damp=0., tone=0., pocks=.8, glow=hollows), stone=stone('43474a', '1f2224', '83867f', '626b70', '4d4842', bed=.10, lichen=.55, runs=.45), grave=stone('6f6a5e', '413d36', '9a9384', '938b78', '6d6a62', lichen=.8, runs=.3, damp=.4, tone=.05, pocks=.6), core=packed(), horn=hornskin(), tusk=hornskin('2c241a', '6b5c44', '94845f'), quartz=quartz, leather=girth, iron=iron(much=.7), wood=mats.wood('40342a', '16110c', (0, 0, 1), '77684f', 2.2), shroud=linen, ember=spark)
def stones():
    U, D, N = head(); R = trunk() + limbs() + [lid(), marker()] + N; fit(R, .006, -.030); return R, U, D, N
def build(size=2048, fine=None, layout=True):
    fine = fine or (.0085 if layout else .011); R, U, D, N = stones(); P = pins(R, None, 34, 5, across=True, apart=.11, size=(.026, .060), tris=80); ps = made(R, MAT, fine) + made(U + D, MAT, fine * .6) + made(P, MAT, .007); ps += earth(R, 5200); ps += teeth() + gear((U, D, N), R); print('  ', sum(len(p.f) for p in ps), 'triangles', {k: sum(len(p.f) for p in ps if p.name.rstrip('0123456789') == k) for k in sorted({p.name.rstrip('0123456789') for p in ps})}); return Beast(NAME, B, hollow(ps), size, packing(), .035, 5) if layout else ps
def earth(R, tris, bd=None, mat=None):
    return [buried(Piece.of('core' + w.strip('-'), G, mat or MAT['core'], int(tris * (.62 if w == '-' else .22)), share, web=False), R) for w, G, share in mortar(R, bd or packing())]
_rig = rig
def rig():
    # On its knees the shroud and the coffin boards are drawn back between its legs instead of going through the floor, and as it tips forward they come to lie along them.
    back = lambda x: {.20: (0, 0, 0), .36: (x, 0, 0), .56: (x * 1.02, 0, 0), .68: (x * .72, 0, 0), .80: (x * .32, 0, 0), .96: (x * .16, 0, 0), 1.2: (x * .14, 0, 0)}
    return fall(_rig(B, STRIKES), dict(ClothF=back(66), BoardL=back(56), BoardR=back(56), ClothB=back(48)))
SOFT = [(('hideF', 'hideB'), 'C', dict(firm=1.3)), (('link',), 'K', {})]
STAGE = dict(eye=(-3.6, -5, 2.4), at=(0, -.2, 1.5), wide=5.2)
SHOTS = [((-3.6, -5, 2.6), (0, -.0, 1.32), 3.3), ((-6, -.01, 1.6), (0, .05, 1.32), 3.3), ((0, -6, 1.6), (0, 0, 1.32), 3.3), ((-1.3, -3.4, 2.3), (0, -.55, 2.07), 1.05), ((3.2, 5, 2.8), (0, .05, 1.36), 3.3), ((-3.0, -4.2, 1.9), (-.55, -.1, 1.55), 1.5)]
