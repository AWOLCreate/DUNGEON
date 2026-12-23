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
O = V(-.05, -.02, -.045)          # where the head has gone, against the Grave Brute's
SH = J('ArmL') + (.13, .03, .04); SHAPE = tilt(-6, 24, 10)
# Where it grows. Everything in the paint that knows of the growth asks how far it is from these.
SITES = np.array([(*SH, .52), (.62, .16, 2.10, .30), (.33, -.28, 1.86, .30), (.17, .32, 2.10, .30), (-.10, .36, 1.88, .16), (*lerp(J('ArmL'), J('ElbowL'), .7), .26), (*lerp(J('ElbowL'), J('PalmL'), .4), .38), (*F['L'].at(.10), .26), (.07, -.50, 2.12, .16), (.36, .0, .98, .18), (*(J('ShinL') + (0, .08, -.10)), .14)])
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
def paw():
    # The great fist: its back one block, burst along the knuckles; the two outer fingers are stone still, the others stumps with crystal through them.
    G.F = F; R = hand(F, 'L', seed=60, bed=(.2, .3, 1), tris=460); return R + foot_(B, seed=80, bed=(.1, 0, 1), wide=1.18, long=1.10)
def head():
    U, D, N = G.head(); r = lambda q: larger(q, O)
    for q in U + D + N: q.c = q.c + O; q.D[:] = q.D + q.N @ O
    # The left of the face has come away: cheek and brow pushed out and up, the jaw hanging on that side.
    T = lambda q, s, w, p: turned(q, V(*s), w, V(*p) + HD + O); U[2] = T(U[2], (.030, -.006, .030), (0, -14, 10), (.10, -.55, 2.226)); U[3] = T(U[3], (.040, .010, -.022), (0, 16, -10), (.128, -.49, 2.08)); U[2].cracks = 2
    for i in range(len(D)): D[i] = T(D[i], (.012, .0, -.020), (-4, 9, 0), (-.12, -.45, 1.98))
    return U, D, N
def turned(r, s, w, p):
    Q = tilt(*w).T; N = r.N @ Q.T; r.D = r.D - r.N @ p + N @ (p + s); r.N = N; r.c = p + s + Q @ (r.c - p); r.A = r.A @ Q.T; r.V_ = None; return r
def crystals(Q, X):
    # The growth itself. At each break one great one, others leaning from its foot; along every seam of what has burst, small ones shoulder to shoulder.
    g = np.random.default_rng(12); big, small = {}, {}
    def grow(b, at, n, rows, wide=.10):
        # rows: (to the side, along, how far it leans, length, width, end)
        at, n = V(*at), unit(n); x = unit(np.cross(n, (.3, 1, .2))); y = np.cross(n, x)
        if len(rows) > 1 and b != 'Head': crowd(b, at, n, 11, wide * 1.7, rows[0][3] * .30)
        for dx, dy, lean_, L, w, end in rows: big.setdefault(b, []).append((at + (x * dx + y * dy) * wide, unit(n + (x * dx + y * dy) * lean_), L, w, int(g.integers(1e4)), end))
    def crowd(b, at, n, k, wide, l):
        at, n = V(*at), unit(n); x = unit(np.cross(n, (.3, 1, .2))); y = np.cross(n, x)
        for i in range(k): a = g.uniform(0, 2 * pi); f = g.uniform(.3, 1.); L = l * g.uniform(.4, 1.) * (1.2 - .6 * f); small.setdefault(b, []).append((at + (x * cos(a) + y * sin(a)) * wide * f, unit(n + (x * cos(a) + y * sin(a)) * f * .7 + g.normal(0, .15, 3)), L, L * g.uniform(.16, .28), int(g.integers(1e4)), None))
    # Shoulder: up, out and back, the way the plates went.
    grow('ArmL', SH + (.05, .06, .24), (.30, .20, 1), [(0, 0, 0, .78, .135, 'point'), (.9, .3, .36, .60, .100, 'broken'), (-.8, .8, .42, .62, .086, 'chisel'), (.2, -1.1, .42, .42, .078, 'broken'), (-1., -.5, .50, .36, .060, 'point'), (.6, 1.3, .55, .40, .066, 'broken'), (1.5, -.5, .60, .30, .050, 'chisel')], .12)
    grow('ArmL', SH + (.30, -.02, .02), (1, -.10, .30), [(0, 0, 0, .52, .100, 'chisel'), (.4, 1., .42, .38, .070, 'broken'), (-.7, -.9, .45, .30, .058, 'point'), (1.1, -.3, .5, .24, .046, 'broken')], .10)
    grow('ArmL', SH + (.04, .30, .06), (.10, 1, .40), [(0, 0, 0, .46, .092, 'broken'), (.9, -.3, .42, .34, .062, 'point'), (-.8, .5, .5, .26, .050, 'chisel')], .10); grow('ArmL', SH + (-.02, -.33, .08), (.10, -1, .35), [(0, 0, 0, .30, .075, 'broken'), (.9, .4, .5, .22, .050, 'point')], .09)
    # From the shoulder toward the spine, smaller the farther it has got.
    grow('Chest', (.34, .18, 2.18), (.05, .40, 1), [(0, 0, 0, .50, .086, 'chisel'), (-.9, .3, .4, .36, .062, 'broken'), (.7, .8, .45, .28, .050, 'point')], .09); grow('Chest', (.16, .40, 1.98), (-.05, 1, .60), [(0, 0, 0, .34, .064, 'broken'), (.8, .6, .5, .25, .046, 'point'), (-.8, .2, .4, .20, .036, 'broken')], .08); grow('Chest', (-.10, .46, 1.90), (-.2, 1, .5), [(0, 0, 0, .19, .038, 'point'), (.8, .5, .5, .13, .026, 'broken')], .06)
    grow('Chest', (.36, -.42, 1.93), (.20, -1, .35), [(0, 0, 0, .26, .058, 'broken'), (.9, .6, .5, .18, .040, 'chisel')], .07)
    a, e, p = J('ArmL'), J('ElbowL'), J('PalmL'); u = lerp(a, e, .66); grow('ArmL', u + (.17, .08, 0), (1, .35, .3), [(0, 0, 0, .34, .066, 'broken'), (.8, .5, .5, .22, .042, 'point')], .08)
    # The forearm: blades standing back from the wrist toward the elbow.
    f = unit(p - e); w = lerp(e, p, .40); grow('ElbowL', w + (.20, .02, .03), unit(V(1, .20, .0) - f * .60), [(0, 0, 0, .52, .095, 'point'), (0, 1., .35, .42, .070, 'broken'), (.5, -1., .4, .34, .064, 'chisel'), (-1., .3, .4, .28, .050, 'broken')], .11)
    grow('ElbowL', w + (.02, .23, .02), unit(V(.1, 1, .2) - f * .4), [(0, 0, 0, .36, .072, 'broken'), (.8, .4, .45, .25, .048, 'point')], .10)
    q = F['L']; grow('PalmL', q.at(.10, .02, -.15), -q.p + q.d * .15, [(0, 0, 0, .27, .064, 'broken'), (.8, .5, .5, .21, .048, 'chisel'), (-.9, .2, .5, .17, .040, 'point')], .09); crowd('PalmL', q.at(.10, .02, -.14), -q.p, 14, .13, .10)
    # The face: where the left horn stood, and in the eye below it.
    h = V(.155, -.36, 2.275) + HD + O; grow('Head', h, (.62, .10, 1), [(0, 0, 0, .36, .062, 'chisel'), (.9, -.3, .5, .26, .046, 'broken'), (-.8, -.4, .45, .23, .042, 'point'), (.2, 1., .5, .20, .036, 'broken')], .055); crowd('Head', h, (.6, -.2, 1), 14, .075, .09); crowd('Head', V(.088, -.51, 2.152) + HD + O, (.25, -1, .1), 9, .030, .055)
    crowd('Hip', (.42, -.10, 1.04), (1, -.4, .2), 10, .07, .11); crowd('ShinL', J('ShinL') + (.12, .15, -.12), (.6, .8, .3), 9, .07, .11)
    # What fills the seams.
    for (R, n, push, tip, away), k, l in zip([x for x in Q if x[1]], (46, 16, 30, 22, 16, 14, 8), (.17, .10, .14, .10, .12, .10, .07)):
        for x, o, t in seams(R, k * 2, int(R.seed)):
            x = x + t * push * .75
            f = sorted(float((p.N @ x - p.D).max()) for p in X if p.bone == R.bone)
            if f[0] < -.02 or f[1] > .05: continue
            L = l * g.uniform(.45, 1.3) ** 1.3; small.setdefault(R.bone, []).append((x - o * .02, unit(o + g.normal(0, .28, 3)), L, L * g.uniform(.15, .30), int(g.integers(1e4)), None))
    FEET[:] = [(np.asarray(at, np.float32), unit(d).astype(np.float32), w) for b in big for at, d, L, w, _, _ in big[b]]
    out = [clump('shard', big[b], MAT['curse'], b, .85) for b in big] + [clump('crust', small[b], MAT['curse'], b, .9, 0) for b in small]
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
    s.limb('Neck', [(0, .04, 2.06, .20, .17), (-.03, -.24, 2.00, .15, .13), (-.05, -.42, 2.02, .12, .11)], .06); s.ball('Head', V(0, -.40, 2.13) + HD + O, (.115, .125, .095), .04); s.ball('Jaw', V(0, -.44, 1.98) + HD + O, (.10, .12, .035), .02); return s
def gear(R):
    out = []; add = lambda n, m, mat, b, **k: out.append(Piece(n, *m, MAT[mat], b, **k)); bd = Heap([r for r in R if r.bone == 'Hip'], .10); H_ = HD + O; g = np.random.default_rng(3)
    # The horn that is left has gone brittle: grown on crooked since, split down its length.
    P = [(-.115, -.36, 2.275, .068), (-.215, -.330, 2.350, .070), (-.330, -.29, 2.330, .064), (-.385, -.30, 2.225, .056), (-.365, -.38, 2.115, .046), (-.300, -.50, 2.070, .036), (-.265, -.62, 2.100, .023), (-.275, -.70, 2.160, .007)]; out.append(horn_piece('horn', horn([(*(V(x, y, z) + H_), w) for x, y, z, w in P], 16, 21, (0, 1, 0), None, 17, deep=.19, chip=1.6), MAT['horn'], 'Head'))
    add('eye', orb(V(-.078, -.480, 2.160) + H_, (0, -1, 0), .0100, 12, 9), 'ember', 'Head')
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
    ms = G.teeth(); 
    for t, dz in zip(ms, (0, -.02)): t.v = (t.v + O + V(0, 0, dz)).astype(np.float32); t.hv = (t.hv + O + V(0, 0, dz)).astype(np.float32)
    return ms
# ---- What it looks like: the same greywacke, gone black and glassy where the growth has soaked into it, paler and dry where it has not got to.
FEET = []
def rot(m, o):
    P = m['P']; n, fine = fbm(P * 9, 4, 5), fbm(P * 60, 3, 6); d = near(P) + .30 * n; soak = smooth(d, 1.30, .70); deep = np.clip(m.get('crack', 0) + smooth(m['ao'], .34, .10), 0, 1) * smooth(d, 1.05, .35)
    x = P + .02 * np.stack([fbm(P * 12, 2, i) for i in (61, 62, 63)], 1); v = np.minimum(np.abs(fbm(x * 7, 3, 64)), np.abs(fbm(x * 7 + 9, 3, 65))); vein = smooth(v, .016, .004) * smooth(d, 1.5, .8) * smooth(fbm(P * 4, 2, 66), -.1, .15)
    c = o['col']; c = mix(c, mix(srgb('2a2531'), srgb('15121a'), np.clip(.5 + n, 0, 1)), soak * .88); c = mix(c, srgb('9a92a6'), np.clip(mats.edge(m, .10, .7) * soak * .35 + smooth(fine, .15, .45) * soak * .12, 0, 1)); c = mix(c, mix(srgb('6b5a86'), srgb('2c2140'), np.clip(.5 + fine, 0, 1)), vein * .8); o['col'] = np.clip(c, .004, .55); o['rough'] = np.clip(o['rough'] - .30 * soak * smooth(n, -.2, .3) - .25 * vein, .3, .98); o['H'] = o['H'] + .0009 * vein
    hurt = np.zeros(len(P), np.float32)          # where one of the great ones comes through a plate its rim is crushed and black
    for a, d_, w in FEET: q = P - a; t = q @ d_; hurt = np.maximum(hurt, smooth(np.linalg.norm(q - t[:, None] * d_, axis=1) / w + .35 * fine + .2 * n, 2.0, 1.15) * (np.abs(t) < .3))
    o['col'] = mix(o['col'], srgb('0b090e'), hurt * .85); o['H'] = o['H'] - .002 * hurt * (1 + fine)
    o['glow'] = srgb('7a48d0')[None] * (.22 * deep * smooth(n, -.25, .35))[:, None]
CURSE = ('07060a', '241d33', '6f6980', '7a48d0')
MAT = dict(G.MAT); MAT.update(stone=stone('4c4c50', '242428', '8a8a8c', '62626a', '524d4c', bed=.09, lichen=.15, runs=.5, glow=rot), face=stone('5d5b59', '302f30', '9b9994', '6b6a6c', '625c54', bed=.05, lichen=.0, runs=.3, damp=0., glow=rot), core=packed('17151a', '3c3942'), curse=glass(*CURSE, power=.15, reach=.20, frost=.35, rough=.30), heart=glass('060509', '161024', '383048', '7a48d0', power=.045, reach=.5, frost=.2, rough=.32), horn=hornskin('26211d', '55483a', '8d8068', '14100e', stain='3a3142'), iron=iron(much=.9), ember=lambda m: dict(col=np.tile(srgb('0a070e'), (len(m['P']), 1)), rough=.2, glow=srgb('a070f0')[None] * (.01 + .22 * np.clip(-m['N'][:, 1], 0, 1)[:, None] ** 5)))
def stones():
    U, D, N = head(); Q = taken(); R = sound(); H_ = paw(); fit(R + [q[0] for q in Q] + H_ + N, .012, .018); fit(U, .006); fit(D, .006); W = R + H_ + N; X = []
    for i, (r, n, push, tip, away) in enumerate(Q): X += burst(r, n, push, 7 + i, tip, away=away) if n else [r]
    return W + X, U, D, Q
def build(size=2048, fine=None, layout=True):
    fine = fine or (.0085 if layout else .011); R, U, D, Q = stones(); ps = made(R, MAT, fine, tris=.85) + made(U + D, MAT, fine * .65) + made(pins([r for r in R if r.bone in ('Hip', 'Chest', 'ArmR')], None, 14, 5), MAT, .007); bd = packing(); ps.append(Piece.of('core', core(bd, .012), MAT['core'], 6500, bd)); ps += teeth() + crystals(Q, R) + gear(R); print('  ', sum(len(p.f) for p in ps), 'triangles', {k: sum(len(p.f) for p in ps if p.name.rstrip('0123456789') == k) for k in sorted({p.name.rstrip('0123456789') for p in ps})}); return Beast(NAME, B, hollow(ps), size, bd, .035, 5) if layout else ps
# Everything it does it does bent over to the left, the sound arm carried, the other hauled.
def rig(): return G._rig(B, STRIKES, gd_={'Hip': (6, -10, 5), 'Chest': (10, -4, 9), 'Neck': (-2, 6, -5), 'Head': (-8, 10, -8), 'HandL': (-.02, -.20, .10), 'HandL.turn': (-26, -10, 0)}, idle_={'Hip': (2, 0, 5), 'Chest': (8, 4, 9), 'Neck': (0, 0, -5), 'Head': (-4, 0, -7), 'HandL': (0, -.02, .04)}, stoop=3, crouch=.05, trunk=[(z, a + .03, f, b_) for z, a, f, b_ in BREAST])
SOFT = [(('hideF', 'hideB'), 'C', dict(firm=1.3)), (('link',), 'K', {})]
STAGE = dict(eye=(-3.6, -5, 2.4), at=(.1, -.1, 1.5), wide=5.4)
SHOTS = [((3.6, -5, 2.6), (.12, .0, 1.38), 3.5), ((6, -.01, 1.6), (0, .05, 1.38), 3.5), ((0, -6, 1.6), (.14, 0, 1.38), 3.5), ((1.0, -3.4, 2.3), (.0, -.55, 2.06), 1.1), ((3.4, 4.8, 2.8), (.12, .05, 1.42), 3.5), ((3.4, -3.8, 2.4), (.82, 0, 1.85), 1.5)]
