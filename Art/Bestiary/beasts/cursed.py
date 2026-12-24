# The Cursed Brute: a Grave Brute with something in it that grows. It took root in the left shoulder and drove the stones of it apart; the arm it reached
# is half as large again and hangs to the floor, the breast and the face on that side are split and following, and the whole of it goes bent over to where
# the weight is. They tried to hold it with iron: the iron is burst and the mineral has grown over the links.
from brute import *
import brute as G
NAME = 'Cursed'; BASE = 'brute'
PL = dict(Hip=(0, .06, 1.02), Chest=(.02, .07, 1.42), Neck=(-.02, -.20, 1.98), Head=(-.05, -.44, 2.03), Jaw=(-.05, -.48, 1.96), HornTip=(-.32, -.90, 2.12), Arm=(.66, -.02, 1.98), Elbow=(.88, .06, 1.42), Palm=(.88, -.22, 1.00), Thigh=(.29, .05, 1.02), Shin=(.41, -.06, .62), Foot=(.45, .05, .22), Toe=(.50, -.20, .08))
LEFT = dict(Arm=(.80, .02, 1.88), Elbow=(1.10, .10, 1.27), Palm=(1.09, -.24, .79), Shin=(.46, -.07, .60), Foot=(.52, .06, .22), Toe=(.60, -.22, .08)); SZ = dict(size=1.14); BIG = dict(size=1.52)
B, F = skeleton(PL, left=LEFT, fists=dict(L=BIG, R=SZ)); SB, SF = skeleton(PL, fists=dict(L=SZ, R=SZ))          # (the sound side is laid out as a mirror of itself)
J = lambda k: B[k][0]
O = V(-.10, -.075, .055)          # where the head has gone, against the Grave Brute's: away from what grows, out before the breast and up, with nothing about it
FACE = dict(at=G.FACE['at'] + O, s=1.22); TURN = (4, 1, 7)
SH = J('ArmL') + (.13, .03, .04); SHAPE = tilt(-6, 24, 10)
# Where it grows. Everything in the paint that knows of the growth asks how far it is from these.
SITES = np.array([(*SH, .52), (.62, .16, 2.10, .30), (.33, -.28, 1.86, .30), (.17, .32, 2.10, .30), (-.10, .36, 1.88, .16), (*lerp(J('ArmL'), J('ElbowL'), .7), .26), (*lerp(J('ElbowL'), J('PalmL'), .4), .38), (*F['L'].at(.10), .26), (*(FACE['at'] + (.13, -.02, .12)), .15), (.36, .0, .98, .18), (*(J('ShinL') + (0, .08, -.10)), .14)])
def near(P):
    d = np.full(len(P), 9., np.float32)
    for x, y, z, r in SITES: d = np.minimum(d, np.linalg.norm(P - np.array((x, y, z), np.float32), axis=1) / r)
    return d
def sound():
    # What is still a Grave Brute: the right arm, the right leg, most of the trunk.
    G.B, G.F = SB, SF; R = [r for r in G.limbs() if r.bone.endswith('R') or r.bone[-2:-1] == 'R']; G.B, G.F = B, F
    b = dict(q=1.32, worn=.018, corners=6, jitter=12)
    R += [S('Hip', (-.26, .08, 1.05), (.23, .27, .17), (4, 10, 6), 1, rank=1.4, tris=640, **b), S('Hip', (.27, .06, 1.06), (.25, .28, .17), (-3, -12, -5), 2, rank=1.4, tris=700, cracks=1, **b), S('Hip', (0, -.14, 1.00), (.16, .15, .16), (-10, 3, 0), 3, tris=460), S('Hip', (.02, .28, 1.05), (.22, .14, .18), (8, 0, 4), 4, tris=460)]
    R += [S('Hip', (-.03, -.07, 1.31), (.30, .27, .165), (-6, 5, 10), 5, rank=1.6, tris=800, **b), S('Hip', (.30, .02, 1.30), (.17, .24, .17), (0, -22, -10), 6, tris=560, **b), S('Hip', (0, .28, 1.32), (.27, .14, .14), (10, 0, 0), 20, tris=500)]
    R += [S('Chest', (-.27, -.14, 1.80), (.32, .31, .28), (-14, 16, 14), 10, rank=1.8, tris=1200, flakes=11, cracks=1, **b), S('Chest', (-.04, -.31, 1.58), (.17, .10, .13), (-14, 20, 8), 12, tris=360), S('Chest', (-.36, .05, 2.15), (.28, .27, .16), (-18, 14, 0), 15, tris=640, **b), S('Chest', (-.05, .10, 2.24), (.15, .19, .12), (-14, 6, 0), 17, rank=.6, tris=420)]
    R += [S('Chest', (-.29, .27, 1.62), (.25, .17, .22), (14, 0, 6), 18, tris=560), S('Chest', (-.24, .32, 1.98), (.29, .16, .19), (8, 0, 10), 19, tris=700, cracks=1, **b), S('Chest', (.27, .29, 1.58), (.25, .17, .20), (14, 0, -10), 22, tris=560)]
    return R
def taken():
    # What it has: these are fitted first, whole, and broken afterwards. -> [(stone, into how many, how far apart, tip, away)]
    b = dict(q=1.26, worn=.008, corners=6, jitter=12, rough=1.25); a, e, p = J('ArmL'), J('ElbowL'), J('PalmL'); d = unit(e - a); A = np.stack([unit(V(1, 0, 0) - d * d[0]), V(0, 1, 0), d]); A[1] = np.cross(A[2], A[0]); f = unit(p - e); E = np.stack([V(1, 0, 0), np.cross(f, V(1, 0, 0)), f]); t, n, o = J('ThighL'), J('ShinL'), J('FootL')
    k = lambda b_, at, h, A_, s, **q: Rock(b_, at, h, A_, s, **{**b, **dict(bed=unit(A_[2] + .25 * A_[0])), **q})
    Q = [(k('ArmL', SH, (.375, .385, .375), SHAPE, 50, rank=2.2, tris=2300, flakes=16, corners=8), 7, .115, 13, (.10, 0, .25))]
    Q += [(k('ArmL', lerp(a, e, .70) + (.03, .0, 0), (.205, .230, .200), A, 51, tris=1000, rank=1.2), 4, .050, 9, (0, 0, 0)), (k('ElbowL', lerp(e, p, .42) + (.015, .01, 0), (.265, .275, .270), E, 54, rank=1.5, tris=1800, flakes=12), 6, .070, 11, (.2, 0, 0)), (k('ElbowL', e + (.0, .19, -.02), (.13, .09, .13), tilt(20, 0, 0), 53, tris=420), 0, 0, 0, 0)]
    Q += [(S('Chest', (.33, -.14, 1.87), (.31, .31, .24), (-14, -16, -14), 14, rank=1.5, tris=1400, flakes=9, **b), 5, .055, 8, (.2, -.5, .1)), (S('Chest', (.22, -.14, 1.57), (.26, .27, .13), (-8, -6, -14), 11, tris=700, **b), 0, 0, 0, 0), (S('Chest', (.30, .08, 2.13), (.27, .27, .17), (-20, -4, 6), 16, tris=1000, **b), 4, .055, 9, (0, .2, .5)), (S('Chest', (.14, .33, 1.92), (.24, .15, .22), (10, 0, -8), 21, tris=900, **b), 4, .045, 8, (0, .6, 0))]
    Q += [(k('ThighL', lerp(t, n, .47) + (.085, -.095, 0), (.170, .165, .215), tilt(-14, -14, 0), 70, rank=1.3, tris=760, cracks=1), 0, 0, 0, 0), (k('ThighL', lerp(t, n, .47) + (.075, .125, .01), (.170, .145, .210), tilt(-10, -12, 6), 71), 0, 0, 0, 0), (k('ThighL', lerp(t, n, .50) + (-.105, .015, -.01), (.100, .185, .190), tilt(-12, -10, 0), 72), 0, 0, 0, 0), (k('ShinL', n + (.005, -.165, .0), (.135, .065, .120), tilt(-8, 0, 4), 73, tris=460, rank=.8), 0, 0, 0, 0), (k('ShinL', lerp(n, o, .64) + (0, .01, 0), (.215, .235, .195), tilt(4, 3, 8), 74, rank=1.3, tris=1500, flakes=10), 4, .024, 6, (0, 0, 0))]
    return Q
def dark(R):
    # What the growth has soaked: its stones are of another colour, to be told from the sound arm in any light.
    for r in R: r.mat = 'taken' if r.mat in ('stone', 'fore') else r.mat
    return R
def paw():
    # The great fist: its back one block, burst along the knuckles; the two outer fingers are stone still, the others stumps with crystal through them.
    G.F = F; R = dark(hand(F, 'L', seed=60, bed=(.2, .3, 1), tris=460, stub=False)); return R + foot_(B, seed=80, bed=(.1, 0, 1), wide=1.18, long=1.10)
def moved(p, at, w, by):
    # A finished piece taken out of its place: turned about a point (degrees), then put aside.
    Q = tilt(*w).T.astype(np.float32); at = np.asarray(at, np.float32)
    for k in ('v', 'hv'): setattr(p, k, ((getattr(p, k) - at) @ Q.T + at + np.asarray(by, np.float32)).astype(np.float32))
    for k in ('n', 'hn'): setattr(p, k, (getattr(p, k) @ Q.T).astype(np.float32))
    return p
def head(fine=.005):
    # Still a Grave Brute's skull, the palest thing on it. From inside the left temple something has pushed: the brow and the socket of that side are split off and
    # stand away from it, tipped, with the growth in the gap. The jaw has slipped after them. The other eye is alive.
    A = tilt(*TURN); c, z = FACE['at'], FACE['s']; w = lambda *p: c + (V(*p) * z) @ A; n1, n2 = unit(V(.86, -.12, .50) @ A), unit(V(.30, -.25, .92) @ A)
    def off(P): j = .012 * fbm(P * 13, 3, 31) + .010 * np.abs(fbm(P * 5, 2, 32)); return np.minimum((P - w(.050, 0, .0)) @ n1.astype(np.float32) + j, (P - w(.05, 0, -.045)) @ V(0, 0, 1).astype(np.float32) + .06 * 0 + j)          # what has come away: above the cheek, left of the nose
    a, E = skull(c, z, 100, turn=TURN); a.cut = a.cut + [off]; a.knock = a.knock[1:]; b, _ = skull(c, z, 100, turn=TURN, tris=1100, name='splinter'); b.cut = b.cut + [lambda P: -off(P)]; b.knock = b.knock[:1]
    d1 = unit(V(.55, -.35, .8) @ A); half = lambda P: (P - w(.105, -.02, .055)) @ d1.astype(np.float32) + .010 * fbm(P * 17, 2, 33); b2, _ = skull(c, z, 107, turn=TURN, tris=700, name='splinter'); b2.cut = b2.cut + [lambda P: -off(P), lambda P: -half(P)]; b2.knock = []; b.cut = b.cut + [half]
    jaw = jawbone(c + (.022, -.050, -.262), z, 110, turn=(-2, 11, -6)); global EYE; EYE = E[1]
    P = made([a, jaw], MAT, fine) + [moved(made([b], MAT, fine)[0], w(.08, -.05, -.02), (4, 13, 12), V(.052, -.014, .012)), moved(made([b2], MAT, fine)[0], w(.10, -.02, .10), (-12, 20, 16), V(.085, .006, .070))]
    m = lump(w(.075, -.015, .035), V(.080, .105, .080) * z, A, 16, 77); P.append(flat_piece('heart', [m], MAT['heart'], 'Head', .9, dict(grown=[np.zeros(len(m[0]), np.float32)], own=[np.full(len(m[0]), .4, np.float32)])))
    return P, [S('Neck', (-.03, -.27, 2.06), (.18, .20, .14), (-20, 0, 4), 120, tris=460, rank=.6)]
def turned(r, s, w, p):
    Q = tilt(*w).T; N = r.N @ Q.T; r.D = r.D - r.N @ p + N @ (p + s); r.N = N; r.c = p + s + Q @ (r.c - p); r.A = r.A @ Q.T; r.V_ = None; return r
def crystals(Q, X):
    # The growth itself. At each break one great one, others leaning from its foot; along every seam of what has burst, small ones shoulder to shoulder.
    g = np.random.default_rng(12); big, small = {}, {}
    def grow(b, at, n, rows, wide=.10):
        # rows: (to the side, along, how far it leans, length, width, end)
        at, n = V(*at), unit(n); x = unit(np.cross(n, (.3, 1, .2))); y = np.cross(n, x)
        if len(rows) > 1 and b != 'Head': crowd(b, at, n, 16, wide * 1.25, rows[0][3] * .34)
        for dx, dy, lean_, L, w, end in rows: big.setdefault(b, []).append((at + (x * dx + y * dy) * wide, unit(n + (x * dx + y * dy) * lean_), L, w, int(g.integers(1e4)), end))
    def crowd(b, at, n, k, wide, l):
        at, n = V(*at), unit(n); x = unit(np.cross(n, (.3, 1, .2))); y = np.cross(n, x)
        for i in range(k): a = g.uniform(0, 2 * pi); f = g.uniform(.3, 1.); L = l * g.uniform(.4, 1.) * (1.2 - .6 * f); small.setdefault(b, []).append((at + (x * cos(a) + y * sin(a)) * wide * f, unit(n + (x * cos(a) + y * sin(a)) * f * .7 + g.normal(0, .15, 3)), L, L * g.uniform(.16, .28), int(g.integers(1e4)), None))
    def rooted(b, x):
        # Only out of a break: a place between two stones of that bone, or in what they leave open.
        f = sorted(float(np.max(p.N @ x - p.D)) for p in X if p.bone == b); return len(f) < 2 or (f[0] > -.022 and f[1] < .085)
    # Shoulder: up, out and back, the way the plates went.
    grow('ArmL', SH + (.05, .06, .24), (.30, .20, 1), [(0, 0, 0, .78, .135, 'point'), (.9, .3, .36, .60, .100, 'broken'), (-.8, .8, .42, .62, .086, 'chisel'), (.2, -1.1, .42, .42, .078, 'broken'), (-1., -.5, .50, .36, .060, 'point'), (.6, 1.3, .55, .40, .066, 'broken'), (1.5, -.5, .60, .30, .050, 'chisel')], .12)
    grow('ArmL', SH + (.30, -.02, .02), (1, -.10, .30), [(0, 0, 0, .52, .100, 'chisel'), (.4, 1., .42, .38, .070, 'broken'), (-.7, -.9, .45, .30, .058, 'point'), (1.1, -.3, .5, .24, .046, 'broken')], .10)
    grow('ArmL', SH + (.04, .30, .06), (.10, 1, .40), [(0, 0, 0, .46, .092, 'broken'), (.9, -.3, .42, .34, .062, 'point'), (-.8, .5, .5, .26, .050, 'chisel')], .10); grow('ArmL', SH + (-.02, -.33, .08), (.10, -1, .35), [(0, 0, 0, .30, .075, 'broken'), (.9, .4, .5, .22, .050, 'point')], .09)
    # From the shoulder toward the spine, smaller the farther it has got.
    grow('Chest', (.34, .18, 2.18), (.05, .40, 1), [(0, 0, 0, .50, .086, 'chisel'), (-.9, .3, .4, .36, .062, 'broken'), (.7, .8, .45, .28, .050, 'point')], .09); grow('Chest', (.16, .40, 1.98), (-.05, 1, .60), [(0, 0, 0, .34, .064, 'broken'), (.8, .6, .5, .25, .046, 'point'), (-.8, .2, .4, .20, .036, 'broken')], .08); grow('Chest', (-.10, .46, 1.90), (-.2, 1, .5), [(0, 0, 0, .19, .038, 'point'), (.8, .5, .5, .13, .026, 'broken')], .06)
    a, e, p = J('ArmL'), J('ElbowL'), J('PalmL'); u = lerp(a, e, .66); grow('ArmL', u + (.17, .08, 0), (1, .35, .3), [(0, 0, 0, .34, .066, 'broken'), (.8, .5, .5, .22, .042, 'point')], .08)
    # The forearm: blades standing back from the wrist toward the elbow.
    f = unit(p - e); w = lerp(e, p, .40); grow('ElbowL', w + (.20, .02, .03), unit(V(1, .20, .0) - f * .60), [(0, 0, 0, .52, .095, 'point'), (0, 1., .35, .42, .070, 'broken'), (.5, -1., .4, .34, .064, 'chisel'), (-1., .3, .4, .28, .050, 'broken')], .11)
    grow('ElbowL', w + (.02, .23, .02), unit(V(.1, 1, .2) - f * .4), [(0, 0, 0, .36, .072, 'broken'), (.8, .4, .45, .25, .048, 'point')], .10)
    q = F['L']; grow('PalmL', q.at(.10, .02, -.15), -q.p + q.d * .15, [(0, 0, 0, .27, .064, 'broken'), (.8, .5, .5, .21, .048, 'chisel'), (-.9, .2, .5, .17, .040, 'point')], .09); crowd('PalmL', q.at(.10, .02, -.14), -q.p, 14, .13, .10)
    # The face: out of the left temple, where the horn stood, and up through what it has split.
    A = tilt(*TURN); w_ = lambda *p: FACE['at'] + (V(*p) * FACE['s']) @ A; h = w_(.095, -.01, .10); grow('Head', h, (.55, -.05, 1), [(0, 0, 0, .40, .070, 'chisel'), (.9, -.3, .42, .30, .050, 'point'), (-.8, -.5, .30, .22, .040, 'broken'), (.2, 1., .45, .25, .044, 'point'), (1.2, .6, .7, .19, .034, 'broken')], .060)
    for q, n_, l in ((w_(.115, -.120, .020), (.5, -1, .25), .115), (w_(.060, -.125, .045), (.1, -1, .55), .085), (w_(.135, -.085, .055), (.9, -.7, .4), .10), (w_(.070, -.135, -.005), (.2, -1, -.1), .070), (w_(.030, -.090, .115), (-.1, -.6, 1), .080), (w_(.150, -.05, -.01), (1, -.3, .1), .075)): small.setdefault('Head', []).append((q, unit(n_), l, l * .24, int(g.integers(1e4)), 'point'))
    crowd('Hip', (.42, -.10, 1.04), (1, -.4, .2), 10, .07, .11); crowd('ShinL', J('ShinL') + (.12, .15, -.12), (.6, .8, .3), 9, .07, .11)
    # What fills the seams.
    for (R, n, push, tip, away), k, l in zip([x for x in Q if x[1]], (46, 16, 30, 22, 16, 14, 8), (.17, .10, .14, .10, .12, .10, .07)):
        for x, o, t in seams(R, k * 2, int(R.seed)):
            x = x + t * push * .75
            f = sorted(float((p.N @ x - p.D).max()) for p in X if p.bone == R.bone)
            if f[0] < -.02 or f[1] > .05: continue
            L = l * g.uniform(.45, 1.3) ** 1.3; small.setdefault(R.bone, []).append((x - o * .02, unit(o + g.normal(0, .28, 3)), L, L * g.uniform(.15, .30), int(g.integers(1e4)), None))
    for b in small: small[b] = [q for q in small[b] if b == 'Head' or rooted(b, np.asarray(q[0], float))]
    FEET[:] = [(np.asarray(at, np.float32), unit(d).astype(np.float32), w) for b in big for at, d, L, w, _, _ in big[b]]
    out = [clump('shard', big[b], MAT['curse'], b, .85) for b in big] + [clump('crust', small[b], MAT['curse'], b, .9, 0) for b in small if small[b]]
    for b, at, half, A, n in (('ArmL', SH, (.27, .28, .27), SHAPE, 20), ('ArmL', u, (.13, .15, .17), np.eye(3), 12), ('ElbowL', w, (.175, .185, .19), np.eye(3), 16), ('Chest', V(.33, -.13, 1.87), (.22, .22, .17), np.eye(3), 14), ('Chest', V(.29, .10, 2.12), (.18, .18, .11), np.eye(3), 12), ('Chest', V(.14, .31, 1.92), (.15, .10, .14), np.eye(3), 10), ('ShinL', lerp(J('ShinL'), J('FootL'), .64), (.14, .15, .13), np.eye(3), 10)):
        m = lump(at, half, A, n, int(half[0] * 1e4)); out.append(flat_piece('heart', [m], MAT['heart'], b, .8, dict(grown=[np.zeros(len(m[0]), np.float32)], own=[np.full(len(m[0]), .4, np.float32)])))
    return out
def packing():
    s = Sculpt(.06); t, n, f = J('ThighL'), J('ShinL'), J('FootL'); M = V(-1, 1, 1)
    s.limb('Hip', [(0, .07, .98, .35, .20), (0, .06, 1.12, .34, .22), (.01, .05, 1.32, .30, .21)], .08); s.limb('Chest', [(.01, .04, 1.36, .30, .21), (.0, .0, 1.62, .38, .25), (.0, -.03, 1.90, .48, .24), (0, .06, 2.12, .42, .19)], .10)
    for q in 'LR':
        a, e, p = J('Arm' + q), J('Elbow' + q), J('Palm' + q); g = 1. if q == 'R' else 1.18; h = F[q]; x = -1 if q == 'R' else 1; at = (lambda v: v * M) if q == 'R' else (lambda v: v); wd = h.a * (M if q == 'R' else 1)
        s.limb('Arm' + q, [(*(a - (.12 * x, 0, 0)), .15), (*a, .17), (*lerp(a, e, .6), .115 * g, .135 * g), (*e, .105 * g, .115 * g)], .05); s.limb('Elbow' + q, [(*e, .108 * g, .115 * g), (*lerp(e, p, .5), .115 * g, .13 * g), (*p, .105 * g, .12 * g)], .04); k = h.k / 1.24; s.limb('Palm' + q, [(*p, .105 * g, .115 * g), (*at(h.at(.12)), .14 * k, .07 * k), (*at(h.at(.21)), .17 * k, .05 * k)], .03, wide=wd)
        t, n, f = J('Thigh' + q), J('Shin' + q), J('Foot' + q); s.limb('Thigh' + q, [(*(t + (0, .02, .02)), .19), (*lerp(t, n, .5), .135, .15), (*n, .110, .115)], .06); s.limb('Shin' + q, [(*n, .112, .118), (*lerp(n, f, .5), .115, .125), (*(f + (0, 0, -.05)), .125, .135)], .04)
    s.limb('Neck', [(0, .04, 2.08, .20, .17), (-.04, -.26, 2.08, .16, .14), (-.08, -.46, 2.14, .12, .11)], .06); return s
def gear(R):
    out = []; add = lambda n, m, mat, b, **k: out.append(Piece(n, *m, MAT[mat], b, **k)); bd = Heap([r for r in R if r.bone == 'Hip'], .10); H_ = HD + O; g = np.random.default_rng(3)
    # The horn that is left has gone brittle: grown on crooked since, split down its length.
    P = [(-.110, -.36, 2.270, .072), (-.215, -.330, 2.350, .070), (-.330, -.29, 2.330, .064), (-.385, -.30, 2.225, .056), (-.365, -.38, 2.115, .046), (-.315, -.49, 2.065, .036), (-.272, -.60, 2.085, .024), (-.262, -.68, 2.130, .012), (-.268, -.725, 2.175, .003)]; out.append(horn_piece('horn', horn([(*(FACE['at'] + (V(x, y, z) + HD - G.FACE['at']) * 1.13), w * 1.13) for x, y, z, w in P], 16, 21, (0, 1, 0), None, 17, deep=.19, chip=1.6), MAT['horn'], 'Head'))
    add('eye', orb(EYE + (0, -.022, 0), (0, -1, 0), .0190, 14, 10), 'ember', 'Head')
    # A girdle of chain, since leather would not last on it, and what rag is left.
    Pt, Od = taut(bd, V(0, .05, 1.12), (0, 0, 1), .05, n=90)
    for i, (z, sag) in enumerate(((.022, .0), (-.045, .02))): Q = Pt + Od * .020 + V(0, 0, z) + V(0, 0, 1) * (sag * Od[:, 1:2] - .06 * Pt[:, :1]); add('chain', links(np.vstack([Q, Q[:1]]), .050, .033, .0125, (0, 0, 1), 10, 5, 4 + i), 'iron', girt)
    at = lambda a: Pt[int(((Pt - V(0, .05, 0)) @ V(sin(a), -cos(a), 0) / np.linalg.norm((Pt - V(0, .05, 0))[:, :2], axis=1)).argmax())]; T = lambda q: [tuple(at(a) * (1.012, 1.10, 1) + V(0, 0, z - .06 * at(a)[0])) for a, z in q]
    add('hideF', tatter(T([(-.62, .02), (-.35, .01), (-.05, .0), (.18, .0), (.36, .01)]), (-.04, -.03, -1), .62, 13, rips=7), 'shroud', hang('ClothF', 1.0, .86)); add('hideB', tatter(T([(2.7, .03), (2.95, .02), (3.2, .01), (3.5, .02), (3.75, .03)]), (0, .07, -1), .70, 16, (0, 1, 0), 26, rips=7), 'shroud', hang('ClothB', 1.02, .88))
    # The irons: hoops that were shut round the arm before it grew, sprung open; one still holds by a pin, its chain stiff with mineral.
    e, p = J('ElbowL'), J('PalmL'); f = unit(p - e); el = Heap([r for r in R if r.bone == 'ElbowL'], .06); u = V(1, 0, 0); v = np.cross(f, u); small = []
    for i, (s, w, a0, a1) in enumerate(((.16, .036, .9, 5.3), (.70, .042, 2.2, 7.2))):
        c = lerp(e, p, s); a = np.linspace(a0, a1, 26); q = drop(el, np.stack([c + (u * cos(t) + v * sin(t)) * .4 for t in a]), e, f); o = q - (e + ((q - e) @ f)[:, None] * f); r = np.linalg.norm(o, axis=1); o /= r[:, None]; r = gaussian_filter1d(np.maximum(r, gaussian_filter1d(r, 4)), 2) + .006 + .15 * smooth(np.arange(26.), 19, 25) ** 2 + .07 * smooth(np.arange(26.), 5, 0) ** 2; q = e + ((q - e) @ f)[:, None] * f + o * r[:, None]; m = swept([(*x, w, .017) for x in q], 8, f, 28); add('hoop', orient(m), 'iron', 'ElbowL')
        for k in (3, 13, 21): add('rivet', stud(q[k] + o[k] * .010, o[k], .015, .012, 8), 'iron', 'ElbowL')
        if i: s0 = q[2] + o[2] * .03; pts = [s0, s0 + V(.02, -.01, -.10), s0 + V(.03, 0, -.27), s0 + V(.02, .01, -.40)]; add('link', links(pts, .048, .031, .0125, (0, 1, 0), 11, 6, 3), 'iron', 'ElbowL'); small += [(x + g.normal(0, .010, 3), unit(g.normal(size=3)), l, l * .3, int(g.integers(1e4)), None) for x in curve(np.array(pts[:3]), 9) for l in (g.uniform(.03, .065), g.uniform(.02, .04))]
    out.append(clump('scale', small[:14], MAT['curse'], 'ElbowL', .9, 0))
    # The collar on the sound wrist, whole, and the chain it dragged out of the wall.
    e, p = J('ElbowR'), J('PalmR'); m, eye, o = shackle(lerp(e, p, .88), unit(p - e), Heap([r for r in R if r.bone in ('ElbowR', 'PalmR')], .05), .021, .042, 2, 'ElbowR', (-.7, -.4, .1)); add('manacle', m, 'iron', 'ElbowR'); s0 = eye + o * .02; add('link', links([s0, s0 + V(-.015, 0, -.09), s0 + V(-.02, 0, -.34)], .046, .029, .0115, (0, 1, 0), 11, 6, 5), 'iron', 'ElbowR')
    return out
def teeth():
    A = tilt(*TURN); c, z = FACE['at'], FACE['s']; w = lambda x, y, h: c + (V(x, y, h) * z) @ A; up = [shard(w(x, -.150 + abs(x) * .5, -.138), (g, -.10, -1), l, r, 40 + i, e, .003, flat=.8) for i, (x, g, l, r, e) in enumerate(((-.082, .15, .080, .028, 'broken'), (-.012, -.1, .060, .032, 'broken'), (.060, -.2, .088, .025, 'chisel')))]
    dn = [shard(w(x, -.120 + abs(x) * .5, -.200 + .12 * -x), (g + .1, .0, 1), l, r, 60 + i, e, .003, flat=.8) for i, (x, g, l, r, e) in enumerate(((-.110, .1, .115, .034, 'chisel'), (.030, -.12, .056, .027, 'broken'), (.100, -.1, .085, .030, 'broken')))]; return [flat_piece('tooth', up, MAT['quartz'], 'Head', 1.3), flat_piece('tooth', dn, MAT['quartz'], 'Jaw', 1.3)]
# ---- What it looks like: the same greywacke, gone black and glassy where the growth has soaked into it, paler and dry where it has not got to.
FEET = []
def rot(m, o):
    P = m['P']; n, fine = fbm(P * 9, 4, 5), fbm(P * 60, 3, 6); d = near(P) + .30 * n; soak = smooth(d, 1.55, .85) * np.where(m['P'][:, 1] < -.44, .55, 1.); deep = np.clip(m.get('crack', 0) + smooth(m['ao'], .34, .10), 0, 1) * smooth(d, 1.05, .35)
    x = P + .02 * np.stack([fbm(P * 12, 2, i) for i in (61, 62, 63)], 1); v = np.minimum(np.abs(fbm(x * 7, 3, 64)), np.abs(fbm(x * 7 + 9, 3, 65))); vein = smooth(v, .016, .004) * smooth(d, 1.5, .8) * smooth(fbm(P * 4, 2, 66), -.1, .15); q1, q2 = cells(P * 15 + .3 * n[:, None], 67); q3, q4 = cells(P * 37 + .3 * n[:, None], 68); craze = np.maximum(smooth(q2 - q1, .055, .0) * smooth(d, 1.35, 1.0), smooth(q4 - q3, .06, .0) * smooth(d, 1.05, .75) * .8)
    c = o['col']; c = mix(c, mix(srgb('2a2531'), srgb('15121a'), np.clip(.5 + n, 0, 1)), soak * .88); c = mix(c, srgb('9a92a6'), np.clip(mats.edge(m, .10, .7) * soak * .35 + smooth(fine, .15, .45) * soak * .12, 0, 1)); c = mix(c, mix(srgb('6b5a86'), srgb('2c2140'), np.clip(.5 + fine, 0, 1)), vein * .8); c = mix(c, srgb('08070b'), craze * .85); o['H'] = o['H'] - .0030 * craze; o['col'] = np.clip(c, .004, .55); o['rough'] = np.clip(o['rough'] - .30 * soak * smooth(n, -.2, .3) - .25 * vein, .3, .98); o['H'] = o['H'] + .0009 * vein
    hurt = np.zeros(len(P), np.float32)          # where one of the great ones comes through a plate its rim is crushed and black
    for a, d_, w in FEET: q = P - a; t = q @ d_; hurt = np.maximum(hurt, smooth(np.linalg.norm(q - t[:, None] * d_, axis=1) / w + .35 * fine + .2 * n, 2.0, 1.15) * (np.abs(t) < .3))
    o['col'] = mix(o['col'], srgb('0b090e'), hurt * .85); o['H'] = o['H'] - .002 * hurt * (1 + fine)
    o['glow'] = srgb('7a48d0')[None] * (.22 * deep * smooth(n, -.25, .35))[:, None]
CURSE = ('07050d', '2a1c46', '9a8cc0', '7a48d0')
def scar(m, o): rot(m, o); G.hollows(m, o)
def bond(m):
    # On the sound side earth, as on the others; where the growth has been, a crust of its own grains holds the stones: black, glinting, violet at the bottom.
    P = m['P']; o = packed('25211f', '55504a', '665e54')(m); d = near(P) + .25 * fbm(P * 7, 3, 9); k = smooth(d, 1.45, .95); a, b = cells(P * 42, 6); j = np.modf(np.abs(np.sin(np.floor(a * 0 + fbm(P * 21, 2, 3) * 9))) * 91.3)[0]; g = smooth(b - a, .04, .16); c = mix(srgb('0c0a11'), mix(srgb('2b2440'), srgb('6d6486'), np.clip(j * 1.1 - .1, 0, 1) ** 2), g); deep = smooth(m['ao'], .42, .10)
    return dict(col=mix(o['col'], c, k), rough=mix(o['rough'], .22 + .35 * (1 - g), k), H=mix(o['H'], .006 * g, k), glow=srgb('7a48d0')[None] * (.20 * k * deep * np.clip(.6 + 1.4 * fbm(P * 9, 2, 8), 0, 1))[:, None])
MAT = dict(G.MAT); MAT.update(stone=stone('46474a', '202124', '84847f', '62626a', '4d4947', bed=.10, lichen=.35, runs=.6, glow=rot), taken=stone('29272e', '100f14', '6a6674', '3b3743', '2c2830', bed=.10, lichen=.0, runs=.25, dust='4d4a4c', glow=rot), fore=stone('77756d', '403f39', 'b0ad9f', '85847f', '78715f', bed=.10, lichen=.45, runs=.5), face=stone('938d7e', '4d473c', 'cbc4b0', '9b9688', '8b806b', bed=.14, lichen=.0, runs=.7, damp=0., tone=0., pocks=.7, glow=scar), core=bond, curse=glass(*CURSE, power=.42, reach=.24, frost=.75, rough=.12), heart=glass('060509', '161024', '383048', '7a48d0', power=.045, reach=.5, frost=.2, rough=.32), horn=hornskin('26211d', '55483a', '8d8068', '14100e', stain='3a3142'), iron=iron(much=.9), ember=lambda m: dict(col=np.tile(srgb('0a070e'), (len(m['P']), 1)), rough=.2, glow=srgb('b48cff')[None] * (.10 + 1.5 * np.clip(-m['N'][:, 1], 0, 1)[:, None] ** 4)))
def stones():
    N = [S('Neck', (-.04, -.28, 2.08), (.18, .20, .14), (-20, 0, 4), 120, tris=460, rank=.6)]; Q = taken(); [dark([q[0]]) for q in Q if q[0].bone in ('ArmL', 'ElbowL') or q[0].c[0] > .28 and q[0].bone == 'Chest']; R = sound(); H_ = paw(); fit(R + [q[0] for q in Q] + H_ + N, .006, -.030); W = R + H_ + N; X = []
    for i, (r, n, push, tip, away) in enumerate(Q): X += burst(r, n, push, 7 + i, tip, away=away) if n else [r]
    return W + X, Q
def build(size=2048, fine=None, layout=True):
    fine = fine or (.0085 if layout else .011); R, Q = stones(); U, _ = head(.0052 if layout else .0066); ps = made(R, MAT, fine, tris=.85) + U + made(pins([r for r in R if r.bone in ('Hip', 'Chest', 'ArmR', 'ElbowR', 'ShinR', 'ThighR', 'ThighL')], None, 22, 5, across=True, tris=80), MAT, .007); ps += G.earth(R, 5600, packing(), MAT['core']); ps += teeth() + crystals(Q, R) + gear(R); print('  ', sum(len(p.f) for p in ps), 'triangles', {k: sum(len(p.f) for p in ps if p.name.rstrip('0123456789') == k) for k in sorted({p.name.rstrip('0123456789') for p in ps})}); return Beast(NAME, B, hollow(ps), size, packing(), .035, 5) if layout else ps
# Everything it does it does bent over to the left, the sound arm carried, the other hauled.
def over():
    # The sound arm strikes while the other lies; the other strikes and the body has to haul it: it starts late, goes wide, and swings on past where a sound one would
    # have stopped. The times at which a blow lands are the family's.
    low = lambda a, e: {a * .5: tuple(V(.12, .02, .0)), a: tuple(V(.18, .10, .04)), e: tuple(V(.16, .16, .06))}
    def crush(a, q, e, L, m, at): w = a * .66; return {'HandL': {w: m(.16, .06, .05), e: m(.20, .16, .08), e + .2: m(.14, .04, .08)}, 'HandL.turn': {w: (0, -10, 0), e: (10, -10, 0)}}
    def smash(a, q, e, L, m, at): return {}
    def drive(a, q, e, L, m, at): w = a * .68; return {'HandL': {w: m(.16, -.18, .10), a + q * .5: m(.22, .26, .16), e: m(.22, .28, .16)}}
    def back(a, q, e, L, m, at): w = a * .66; return {'HandR': {w: m(-.16, .20, .20), e: m(-.14, .18, .20)}, 'HandL': {w * .45: m(-.10, -.22, .06), w: m(-.80, -.40, .34), a - .02: m(-.88, -.48, .42), a + q * .4: m(-.42, -.82, .40), a + q * .8: m(.10, -.76, .38), e + .08: m(.40, -.34, .34), e + .24: m(.50, .02, .20), e + .36: m(.34, .08, .10)}, 'Hip': {w: (8, -34, 2), a + q * .5: (10, 4, 0), e + .08: (6, 28, -4), e + .26: (4, 24, 8)}}
    def hook(a, q, e, L, m, at): w = a * .66; return {'HandR': {w: m(-.10, .16, .20), e: m(-.16, .20, .22)}, 'HandL': {w * .45: m(.16, .10, .06), w: m(.34, .34, .44), a - .03: m(.36, .14, .56), a + q * .4: m(.04, -.78, .52), a + q * .8: m(-.44, -.90, .46), e + .08: m(-.80, -.60, .36), e + .22: m(-.72, -.34, .16), e + .36: m(-.40, -.24, .08)}, 'Hip': {w: (6, 30, 8), a + q * .5: (10, -10, 0), e + .08: (10, -28, -4), e + .24: (10, -24, 6)}}
    return dict(Crush=crush, Drive=drive, Backhand=back, Hook=hook)
def rig():
    R = G._rig(B, STRIKES, gd_={'Hip': (6, -10, 5), 'Chest': (10, -4, 9), 'Neck': (-4, 4, -5), 'Head': (-10, 6, -8), 'HandL': (.12, -.04, .04), 'HandL.turn': (-10, -12, 0), 'HandR': (-.10, -.16, .30), 'HandR.turn': (-34, 14, 0)}, idle_={'Hip': (2, 0, 5), 'Chest': (8, 4, 9), 'Neck': (-2, 0, -5), 'Head': (-6, 0, -7), 'HandL': (.04, -.02, .03)}, stoop=3, crouch=.05, trunk=[(z, a + .03, f, b_) for z, a, f, b_ in BREAST], over=over())
    # Its balance broken: the great arm pulls it down on that side to one knee's height, the head swings over the other way and hangs, and it hauls and does not come up.
    o = lambda *p: tuple(V(*p) * 2.); sn = {'Body': o(.07, -.01, -.150), 'Hip': (16, 8, 16), 'Chest': (30, 10, 24), 'Neck': (18, 0, -16), 'Head': (20, 0, -22), 'Jaw': (24, 0, 0), 'HandL': o(.10, -.10, -.01), 'HandL.turn': (0, 0, 0), 'HandR': o(-.16, -.06, .30), 'HandR.turn': (-30, 0, 0), 'FootL': o(.05, -.09, 0), 'FootR': o(-.06, .10, 0), 'FootR.turn': (0, -24, 0), 'FootL.turn': (0, 12, 0)}; P = lambda k, *d: tuple(np.asarray(sn[k], float) + d)
    R.clip('Stunned', 1.5, {'Body': {.4: P('Body', .02, 0, -.03), .8: P('Body', -.03, .01, .05), 1.1: P('Body', .02, 0, -.02)}, 'Hip': {.45: P('Hip', 2, 0, 3), .85: P('Hip', -4, 0, -5)}, 'Chest': {.45: P('Chest', 3, 3, 3), .85: P('Chest', -8, -4, -8), 1.15: P('Chest', 3, 0, 2)}, 'Head': {.35: P('Head', 4, -10, -6), .75: P('Head', -8, 12, 6), 1.2: P('Head', 6, -6, -4)}, 'Neck': {.5: P('Neck', 4, 0, 0)}, 'HandR': {.45: P('HandR', -.05, .02, .10), .9: P('HandR', .06, -.02, -.12)}}, None, loop=True, base=sn)
    R.clip('Recover', .58, {'Head': {.16: (6, 20, 10), .30: (0, -16, -12)}, 'Chest': {.3: (12, 0, 14)}, 'Body': {.3: o(.02, 0, -.06)}}, start=sn); return R
SOFT = [(('hideF', 'hideB'), 'C', dict(firm=1.3)), (('link',), 'K', {})]
STAGE = dict(eye=(-3.6, -5, 2.4), at=(.1, -.1, 1.5), wide=5.4)
SHOTS = [((3.6, -5, 2.6), (.12, .0, 1.38), 3.5), ((6, -.01, 1.6), (0, .05, 1.38), 3.5), ((0, -6, 1.6), (.14, 0, 1.38), 3.5), ((-.7, -3.4, 2.3), (.0, -.60, 2.22), 1.1), ((3.4, 4.8, 2.8), (.12, .05, 1.42), 3.5), ((3.4, -3.8, 2.4), (.82, 0, 1.85), 1.5)]
