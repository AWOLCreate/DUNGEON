# The brutes, of one kind: what carries them, how they move, and the gear that was put on them. Their stones are laid in brute.py, ancient.py, cursed.py.
from rocks import *
from biped import *
from scipy.ndimage import gaussian_filter1d
PLACES = dict(Hip=(0, .06, 1.03), Chest=(0, .08, 1.40), Neck=(0, -.12, 2.02), Head=(0, -.32, 2.10), Jaw=(0, -.36, 2.03), HornTip=(0, -.78, 2.26), Arm=(.63, .03, 2.00), Elbow=(.86, .08, 1.41), Palm=(.86, -.20, .95), Thigh=(.27, .05, 1.03), Shin=(.39, -.06, .62), Foot=(.43, .05, .22), Toe=(.47, -.20, .08), ClothF=(0, -.30, .98), ClothB=(0, .36, 1.0), Board=(.47, .02, 1.02))
# The fist: down, forward to the thumb, in to the palm.
class Fist:
    def __init__(s, palm, down=(-.05, -.20, -1), size=1., over={}):
        s.w = np.asarray(palm, float); s.d = unit(down); a = V(0, -1, .1); s.a = unit(a - s.d * (a @ s.d)); s.p = np.cross(s.a, s.d); s.p = s.p if s.p[0] < 0 else -s.p; s.k = size; s.A = np.stack([s.a, s.p, s.d]); s.knuckle = [s.at(.215 - .012 * abs(i - 1.2), (1.5 - i) * .104, -.01) for i in range(4)]; s.thumb = s.at(.10, .175, .05)
    def at(s, d, a=0., p=0.): return s.w + (s.d * d + s.a * a + s.p * p) * s.k
def skeleton(places=None, left=None, fists=None):
    # places: other joints than these. left: joints of the left side that differ (its own x and all). -> bones, the two fists
    q = {**PLACES, **(places or {})}; B = {'Rig': (V(0, 0, 0), None)}; M = V(-1, 1, 1)
    for k, u in (('Hip', 'Rig'), ('Chest', 'Hip'), ('Neck', 'Chest'), ('Head', 'Neck'), ('Jaw', 'Head'), ('HornTip', 'Head')): B[k] = (V(*q[k]), u)
    for k, u in (('Arm', 'Chest'), ('Elbow', 'Arm'), ('Palm', 'Elbow'), ('Thigh', 'Hip'), ('Shin', 'Thigh'), ('Foot', 'Shin'), ('Toe', 'Foot')):
        for s in 'RL': at = V(*q[k]) if s == 'L' else V(*q[k]) * M; at = V(*(left or {}).get(k, at)) if s == 'L' else at; B[k + s] = (at, u + s if u + s in B else u)
    F = {}
    for s in 'RL':
        f = Fist(B['Palm' + s][0] * (1 if s == 'L' else M), **(fists or {}).get(s, {})); F[s] = f
        for i in range(4): B[f'Knuckle{s}{i}'] = (f.knuckle[i] * (1 if s == 'L' else M), 'Palm' + s)
        B['Thumb' + s] = (f.thumb * (1 if s == 'L' else M), 'Palm' + s)
    for k in ('ClothF', 'ClothB'): B[k] = (V(*q[k]), 'Hip')
    for s in 'RL': B['Board' + s] = (V(*q['Board']) * (1 if s == 'L' else M), 'Hip')
    return B, F
def flip(R):
    R = [r.mirrored() for r in R]; [r.plane((0, 0, -1), (0, 0, .004), .1) for r in R if r.bone[:-1] in ('Foot', 'Toe')]; return R
def hand(F, q, mat='stone', seed=0, tris=420, bed=None, tall=1., fingers=4, stub=True):
    # A maul: the back of it one block, and folded under it three fingers of which no two are alike: a broad one that was two once, a square one before it, a
    # short one broken off behind. The thumb is a wedge laid across. Made for the left and mirrored by the caller. Every one of them goes into the next.
    f = F[q]; k = f.k; o = []; g = lambda b, at, h, A, sd, share, **w: o.append(Rock(b, at, V(*h) * k, A, seed + sd, bed=bed, mat=mat, tris=int(tris * share), **{**dict(q=1.12, corners=5, worn=.012, flakes=6, warp=.006, rank=1.5, ledge=.008), **w}))
    g('PalmL', f.at(.095, .004, -.012), (.222, .124, .142), f.A, 0, 1.8, rank=2., flakes=10, tag='palm')
    T = lambda a, b, c: np.stack([unit(f.a + f.d * a), unit(f.p + f.d * b), unit(f.d - f.a * a - f.p * b)]) if c is None else c
    g('KnuckleL1', f.at(.262, .012, -.020), (.098, .094, .128 * tall), T(.05, .06, None), 11, .95); g('KnuckleL1', f.at(.345, -.006, .072), (.090, .072, .066), np.stack([f.a, unit(f.p - f.d * .5), unit(f.d + f.p * .5)]), 21, .7)
    g('KnuckleL0', f.at(.246, .158, -.012), (.064, .086, .120 * tall), T(-.10, .02, None), 10, .8); g('KnuckleL0', f.at(.318, .148, .070), (.058, .070, .060), np.stack([unit(f.a - f.d * .15), unit(f.p - f.d * .6), unit(f.d + f.p * .6)]), 20, .55)
    g('KnuckleL3', f.at(.236, -.136, -.012), (.055, .080, .098 * tall), T(.16, .05, None), 13, .7, planes=None, corners=6)
    if not stub: g('KnuckleL3', f.at(.292, -.140, .060), (.048, .058, .050), np.stack([f.a, unit(f.p - f.d * .6), unit(f.d + f.p * .6)]), 23, .45)
    g('ThumbL', f.at(.150, .205, .062), (.070, .076, .125), np.stack([unit(f.a + f.d * .25), unit(f.p - f.d * .3), unit(f.d + f.p * .3 - f.a * .25)]), 31, .8); g('ThumbL', f.at(.272, .140, .132), (.060, .058, .072), np.stack([unit(f.a + f.d * .5), f.p, unit(f.d - f.a * .5)]), 32, .5); return o
def foot_(B, mat='stone', seed=0, bed=None, tris=520, wide=1., long=1.):
    # A plinth split off a bed of slate, and before it three toes: a slab that bears, a block, a stump. Flat below.
    f, t = B['FootL'][0], B['ToeL'][0]; o = V(f[0], f[1], 0); fw = unit((t - f) * (1, 1, 0)); r = V(-fw[1], fw[0], 0); r = r if r[0] > 0 else -r; A = np.stack([r, -fw, V(0, 0, 1)]); R = [Rock('FootL', o + fw * .045 * long + V(0, 0, .125), (.215 * wide, .245 * long, .150), A, seed + 40, 1.10, 6, .014, bed=bed, tris=tris, rank=2.5, flakes=11, mat=mat)]
    for i, (u, w, l, h, tw) in enumerate(((-.92, .096, .150, .098, -.10), (.28, .080, .128, .084, .04), (1.18, .054, .098, .070, .22))): R.append(Rock('ToeL', o + fw * (.325 - .05 * (i == 2)) * long + r * u * .138 * wide + V(0, 0, h * .84), (w * wide, l * long, h), np.stack([unit(r - fw * tw), unit(-fw - r * tw), V(0, 0, 1)]), seed + 44 + i, 1.12, 5, .012, bed=bed, tris=int(tris * (.62, .52, .38)[i]), flakes=6, mat=mat))
    for x in R: x.plane((0, 0, -1), (0, 0, .004), .1)
    return R
def skull(at, s=1., seed=100, mat='face', tris=2200, turn=(0, 0, 0), nose=1., break_=0., rough=1., name='skull', hollow_=1.):
    # The head is one stone. Water and use have opened it: a shelf for the brow, two holes under it that go in deep, a ridge between them that ends in a break,
    # the cheeks standing out, and below them the edge the jaw closes on. at: the middle of it. -> stone, the places of the two eyes
    A = tilt(*turn); at = np.asarray(at, float); q = lambda P: ((np.asarray(P, np.float32) - at.astype(np.float32)) @ A.T.astype(np.float32)) / s
    def hole(P):
        u = q(P); x, y, z = np.abs(u[:, 0]), u[:, 1], u[:, 2]; n = fbm(P * 11, 2, seed) * .012; sg = np.sign(u[:, 0])
        ridge = np.interp(z, [-.080, -.03, .03, .06], [.034, .026, .030, .044]) * nose - x + n                       # what is left standing between
        shelf = .020 + .34 * np.clip(x, 0, .12) - z + n * .4          # the brow comes down toward the nose
        under = np.minimum(np.minimum(-(y + .128 + .12 * x) + n, shelf), z + .070 + .10 * x); under = np.minimum(under, -ridge)          # below the shelf, down to the cheek
        e = 1 - np.sqrt(((x - .086) / .054) ** 2 + ((y + .120) / .115) ** 2 + ((z + .010 - .42 * (x - .086)) / .036) ** 2); eye = e * .040 * hollow_
        e = 1 - np.sqrt((u[:, 0] / .028) ** 2 + ((y + .190) / .060) ** 2 + ((z + .066) / .032) ** 2); nas = e * .026
        cheek = 1 - np.sqrt(((x - .215) / .095) ** 2 + ((y + .07) / .12) ** 2 + ((z + .120) / .070) ** 2); return s * np.maximum.reduce([under * .9, eye, nas, cheek * .07])
    P = [((0, -1, .22), .206), ((.05, -.60, .80), .196), ((-.04, -.10, 1), .168), ((0, 1, .1), .19), ((1, .05, .10), .176), ((-1, .0, .14), .172), ((.80, -.62, .12), .196), ((-.78, -.66, .06), .200), ((.0, -.10, -1), .152), ((.62, -.2, -.85), .176), ((-.66, -.1, -.8), .182), ((.7, .1, .75), .186), ((-.62, -.05, .85), .178), ((.02, -.8, -.55), .196)]
    r = Rock('Head', at, V(.20, .21, .19) * s, A, seed, 1., planes=[(n, d * s) for n, d in P], cut=(hole,), mat=mat, name=name, tris=tris, worn=.008 * s, rough=.8 * rough, warp=.006, flakes=0, dense=1.4, crisp=.7); r.F[:] = .6; r.bed = unit(V(.10, .30, 1) @ A); r.ledge = .0045; r.rifts = [(at + (V(-.060, -.19, .030) * s) @ A, unit(V(1, .1, .30) @ A), unit(V(-.25, .75, .9) @ A), .30 * s, .0055, .035), (at + (V(.12, -.15, -.10) * s) @ A, unit(V(.5, .2, 1) @ A), unit(V(.8, .8, -.2) @ A), .20 * s, .004, .02)]; K = [((.11, -.175, .075), (.7, -.6, .55), .070), ((-.15, -.13, .062), (-.9, -.5, -.1), .055), ((.03, -.12, .150), (.1, -.7, .8), .085), ((-.13, -.12, -.100), (-.6, -.6, -.5), .060), ((.0, -.19, -.055), (.5, -.8, -.5), .035)]; r.knock = [(at + (V(*c) * s) @ A - unit(n) @ A * .022 * s, unit(n) @ A, R * s * 1.6) for c, n, R in K]; return r, [at + (V(x * .076, -.030, -.012) * s) @ A for x in (1, -1)]
def jawbone(at, s=1., seed=110, mat='face', tris=900, turn=(0, 0, 0)):
    # A kerb: broad before, let in behind where it hangs on the skull.
    A = tilt(*turn); P = [((0, -1, -.12), .125), ((.75, -.75, -.1), .170), ((-.8, -.7, -.05), .172), ((1, 0, .05), .150), ((-1, 0, .1), .154), ((.05, .05, 1), .052), ((.03, -.25, -1), .070), ((.5, -.2, -.9), .100), ((-.55, -.1, -.85), .104), ((0, 1, 0), .16)]
    r = Rock('Jaw', at, V(.17, .17, .08) * s, A, seed, 1., planes=[(n, d * s) for n, d in P], mat=mat, name='jawbone', tris=tris, worn=.009 * s, rough=.9, warp=.006, flakes=7, dense=1.4); r.F[:] = .65; r.bed = unit(V(.05, .2, 1) @ A); r.ledge = .005; r.rifts = [(at + (V(.035, -.13, .05) * s) @ A, unit(V(1, .15, .2) @ A), unit(V(.1, .1, -1) @ A), .14 * s, .004, .025)]; return r


# ---- Kista's mark: a broken ring over a downward nail ----------------------------------------------------------------------------------------
def mark(u, v, z=1.):
    # How far a place (in units of the ring's radius times z) is from the mark: below nothing inside it.
    u, v = u / z, v / z; r = np.hypot(u, v - .35); ring = np.abs(r - 1) - .15; gap = np.abs(np.angle(np.exp(1j * (np.arctan2(v - .35, u) - .85)))) - .30; ring = np.maximum(ring, -gap); w = np.interp(v, [-2.3, -1.9, 1.15, 1.2], [.0, .12, .17, .17]); nail = np.maximum(np.abs(u) - w, np.abs(v + .55) - 1.75); head = np.maximum(np.abs(u) - .42, np.abs(v - 1.33) - .14); return np.minimum(np.minimum(ring, nail), head) * z
def carved(at, X, Z, out, what, deep, worn=.35, seed=1):
    # Something cut into the face of a stone: at its middle, X and Z along it, out of it. what(u, v) -> distance to the drawing, inside below nothing.
    at, X, Z, out = (np.asarray(x, np.float32) for x in (at, unit(X), unit(Z), unit(out)))
    def f(P, d): q = P - at; dp = deep * np.clip(1 - worn * 1.6 * smooth(fbm(P * 4.3, 2, seed), -.15, .4), .05, 1); h = q @ out; g = np.minimum(np.minimum(-what(q @ X, q @ Z), d + dp), h + dp + .022); return np.where(h > -.09, g, -1)
    return f
def several(*fs): return lambda P, d: np.max([f(P, d) for f in fs], 0)
def clasp(c, n, r=.075, bone='Hip', step=.0055, tris=1500):
    # The girdle's iron plate: the ring, broken, over the nail.
    n = unit(n); x = unit(np.cross((0, 0, 1), n)); x = x if x[0] > 0 else -x; z = np.cross(n, x); z = z if z[2] > 0 else -z; A = np.stack([x, n, z]); ex = V(1.7, .6, 2.45) * r; d = np.ceil(2 * ex / step).astype(int) + 1; U = np.stack(np.meshgrid(*[-ex[i] + np.arange(d[i]) * step for i in range(3)], indexing='ij'), -1); u, w, v = U[..., 0], U[..., 1], U[..., 2]; m = mark(u, v, r); back = np.hypot(u, v * .92) - 1.42 * r; back = smax(np.maximum(back, np.abs(w) - .008), -(np.hypot(np.abs(u) - 1.12 * r, v - .3 * r) - .10 * r), .003); f = np.minimum(back, smax(m - .003, np.abs(w - .012) - .013 - .008 * np.clip(-m / (.16 * r), 0, 1), .008)); f = f + .0016 * fbm(U.reshape(-1, 3) * 30, 3, 4).reshape(f.shape)
    p = thin('clasp', Grid(f.astype(np.float32), np.zeros(3, np.float32), step), None, tris, bone); T = lambda q: ((q - ex) @ A + c).astype(np.float32); p.v, p.hv = T(p.v), T(p.hv)
    if np.linalg.det(A) < 0: p.f = p.f[:, ::-1].copy(); 
    p.n, p.hn = (p.n @ A).astype(np.float32), (p.hn @ A).astype(np.float32); return p
def taut(bd, at, d, w, x=(1, 0, 0), n=72, lift=.004, far=.8):
    # A strap drawn tight round something lies on what stands out and bridges what does not: the hull of the section it goes round. -> places, outward
    from scipy.spatial import ConvexHull
    d = unit(d); x = unit(np.asarray(x, float) - d * (np.asarray(x, float) @ d)); y = np.cross(d, x); a = np.linspace(0, 2 * pi, n + 1)[:-1]; o = x * np.cos(a)[:, None] + y * np.sin(a)[:, None]; R = np.zeros(n)
    for g in (-w, -w * .3, w * .3, w):
        lo, hi = np.zeros(n), np.full(n, far)
        for _ in range(16): m = (lo + hi) / 2; i = bd.at(np.asarray(at) + d * g + o * m[:, None]) < 0; lo = np.where(i, m, lo); hi = np.where(i, hi, m)
        R = np.maximum(R, hi)
    q = np.stack([np.cos(a), np.sin(a)], 1) * (R + lift)[:, None]; h = q[ConvexHull(q).vertices]; h = np.vstack([h, h[:1]]); s = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(h, axis=0), axis=1))]); t = np.linspace(0, s[-1], n + 1)[:-1]; h = np.stack([np.interp(t, s, h[:, k]) for k in (0, 1)], 1); h = gaussian_filter1d(h, 1.2, axis=0, mode='wrap') * 1.004; e = np.roll(h, -1, 0) - np.roll(h, 1, 0); u = np.stack([e[:, 1], -e[:, 0]], 1); u /= np.linalg.norm(u, axis=1, keepdims=True); f = np.sign((u * h).sum()); u = u * f; return np.asarray(at) + x * h[:, :1] + y * h[:, 1:], x * u[:, :1] + y * u[:, 1:]
def hoop(P, O, d, w, t, prof=((-1, 0), (-1, .7), (-.86, 1), (0, 1.12), (.86, 1), (1, .7), (1, 0)), sag=None):
    # A band of this section along such a line.
    d = unit(d); n = len(P); D = np.zeros((n, 3)) + d if sag is None else d + np.asarray(sag)[:, None] * O; D /= np.linalg.norm(D, axis=1, keepdims=True); Q = np.stack([P + O * b * t + D * g * w for g, b in prof], 1); c = Q.shape[1]; i = np.arange(n)[:, None] * c; i1 = ((np.arange(n)[:, None] + 1) % n) * c; j = np.arange(c)[None]; j1 = (j + 1) % c; f = np.concatenate([np.stack([i + j, i + j1, i1 + j1], -1).reshape(-1, 3), np.stack([i + j, i1 + j1, i1 + j], -1).reshape(-1, 3)]); return outward(Q.reshape(-1, 3), f)
def belt(bd, z, w, t, at=(0, .05), tip=0., n=72, bow=0.):
    # -> mesh, its outer middle line, outward. tip: lower on one side; bow: lower in front.
    P, O = taut(bd, V(*at, z), (0, 0, 1), w, n=n); P = P + V(0, 0, 1) * (tip * P[:, :1] / .4 - bow * np.clip(-P[:, 1:2] / .3, -1, 1)); r = np.random.default_rng(int(z * 1000)); P[:, 2] += gaussian_filter1d(r.normal(0, .012, n), 5, mode='wrap'); return hoop(P, O, (0, 0, 1), w, t), P + O * t * 1.05, O
def girt(v):
    # The girdle gives where a thigh comes up under it.
    t = .35 * smooth(-v[:, 1], .02, .24) * smooth(np.abs(v[:, 0]), .10, .24) * smooth(v[:, 2], 1.14, .98); return {'Hip': 1 - t, 'ThighL': t * (v[:, 0] > 0), 'ThighR': t * (v[:, 0] <= 0)}
def hang(b, top, low, up='Hip'): return lambda v: {up: smooth(v[:, 2], low, top), b: 1 - smooth(v[:, 2], low, top)}
def shackle(at, d, bd, r=.028, w=.052, seed=0, bone='ElbowL', open_=(0, -1, 0)):
    # A forged cuff in two halves: a hinge on one side, an eye and a pin on the other. bd: what it lies round. -> mesh, the eye's place, the way out there
    d = unit(d); P, o = taut(bd, at, d, w, np.cross(d, (0, .3, 1)), 30, .004, .5); m = [hoop(P, o, d, w, r, ((-1, 0), (-1, .8), (-.86, 1.15), (-.62, 1.15), (-.5, .85), (.5, .85), (.62, 1.15), (.86, 1.15), (1, .8), (1, 0)))]; k = int((o @ np.asarray(open_, float)).argmax()); e = o[k]; p = P[k] + e * r; t = np.cross(d, e)
    for s in (-1, 1): m.append(solid(np.vstack([np.eye(3), -np.eye(3)]) @ np.stack([t, e, d]), [.012, .040, w * .8] * 2, p + t * s * .017 + e * .012, .005)[:2])          # the two lugs, and the pin through them
    m.append(swept([(*(p + e * .024 - t * .055), .013), (*(p + e * .024 + t * .050), .012)], 8, d)); h = (k + 15) % 30; q = P[h] + o[h] * r * .9; m.append(swept([(*(q - d * w * 1.05), .019), (*(q + d * w * 1.05), .019)], 9, o[h])); return joined(*m), p + e * .055, e


# ---- How they move ---------------------------------------------------------------------------------------------------------------------------
# How wide and deep the trunk is at each height, the thickness of an arm of stone added: no fist goes through the breast.
BREAST = [(.95, .44, -.30, .40), (1.20, .45, -.38, .42), (1.45, .46, -.40, .44), (1.70, .52, -.48, .44), (1.95, .55, -.48, .44), (2.15, .50, -.36, .42), (2.32, .36, -.16, .36)]
STRIKES = dict(
    Crush=dict(socket='KnuckleR1', damage=25, reach=2.05, time=(.746, .16, .65), cooldown=1.2, advance=.2, radius=.32, weight=1.2, stagger=1.2, push=1.6, clash=2.6),
    Backhand=dict(socket='KnuckleL1', damage=25, reach=2.05, time=(.65, .26, .573), cooldown=1.2, advance=.15, radius=.34, weight=1.1, stagger=1.2, push=2.2, clash=2.4),
    Hook=dict(socket='KnuckleL1', damage=22, reach=1.95, time=(.58, .22, .55), cooldown=1.6, advance=.2, radius=.34, weight=1., stagger=1.1, push=1.8, clash=2.2),
    Smash=dict(socket='KnuckleR1', damage=40, reach=1.95, time=(1.253, .14, .90), cooldown=5., advance=.2, radius=.7, weight=.8, stagger=2., push=2.4, blockable=False, armor=34, note='both fists into the floor'),
    Drive=dict(socket='KnuckleR1', damage=32, minimum=1.4, reach=2.7, time=(.79, .22, .72), cooldown=3., advance=.75, radius=.34, weight=1., stagger=1.5, push=3., clash=2.8, note='the whole weight behind one straight arm'),
    Gore=dict(socket='HornTip', damage=28, minimum=1.8, reach=3.8, time=(.82, .34, .80), cooldown=6., advance=2.2, radius=.5, weight=.8, stagger=1.6, push=3.6, armor=30, note='lowers the horns and runs, then tosses'),
    Stomp=dict(socket='ToeL', damage=18, reach=1.7, time=(.72, .12, .62), cooldown=4., radius=1.1, weight=.7, stagger=1.4, push=1.2, blockable=False, armor=26, note='answers whoever stays under its arms'),
    Sweep=dict(socket='KnuckleR1', damage=24, reach=1.85, time=(.60, .44, .70), cooldown=3., radius=.36, weight=1.1, stagger=1.2, push=2.4, flank=True, armor=20))
def fall(R, more={}):
    # It falls as a wall does: the foot of it gives, it stands a moment on its knees, and then all of it comes forward together. With what such a one carries on its head and back it
    # cannot fold up, or the crown would go through the floor and all of it hop.
    m = lambda *a: tuple(V(*a) * 2.); end = {'Body': m(.05, -.20, -.23), 'Hip': (70, 4, 6), 'Chest': (-2, 6, 4), 'Neck': (-14, 12, 4), 'Head': (-32, 30, 8), 'Jaw': (16, 0, 0), 'HandR': m(.01, -.18, .55), 'HandR.turn': (-80, 0, 0), 'HandL': m(.06, -.05, .475), 'HandL.turn': (-80, 0, 0), 'FootL': m(.02, .35, .125), 'FootR': m(-.03, .43, .13), 'FootL.turn': (88, 10, 0), 'FootR.turn': (92, -24, 0)}
    R.clip('Death', 1.3, {'Body': {.12: m(.01, .05, -.04), .40: m(.0, .03, -.24), .54: m(.01, .0, -.25), .80: m(.04, -.17, -.22)}, 'Hip': {.12: (-6, 0, 4), .40: (4, 0, 3), .54: (12, 0, 3), .80: (68, 4, 6)}, 'Chest': {.12: (-16, 12, 8), .40: (8, 2, 0), .54: (4, 0, 0), .80: (-4, 5, 4)}, 'Neck': {.4: (0, 4, 0), .8: (-16, 10, 4)}, 'Head': {.1: (-18, 18, 14), .38: (12, 6, 4), .56: (0, 8, 4), .80: (-36, 26, 8)}, 'Jaw': {.1: (26, 0, 0), .4: (8, 0, 0)}, 'HandR': {.14: m(-.06, .03, .12), .42: m(-.05, -.06, .10), .60: m(-.03, -.18, .30)}, 'HandL': {.14: m(.06, 0, .12), .42: m(.05, -.05, .10), .60: m(.05, -.14, .28)}, 'FootL': {.2: tuple(R.stance['FootL']), .42: m(.01, .08, .05), .60: m(.01, .16, .08)}, 'FootR': {.2: tuple(R.stance['FootR']), .42: m(-.02, .14, .05), .60: m(-.02, .22, .08)}, 'FootL.turn': {.2: (0, 6, 0), .42: (52, 8, 0), .60: (74, 8, 0)}, 'FootR.turn': {.2: (0, -24, 0), .42: (56, -20, 0), .60: (78, -24, 0)}, **more}, end=end); R.clip('Dead', .1, None, start=end, end=end, swing=0); return R
def rig(B, STRIKES, gd_=None, idle_=None, dead_=None, stoop=2, crouch=.055, floor=.265, trunk=BREAST, over=None, turn=None):
    # over: blow -> (a, q, e, L, m, at) -> what is done otherwise in it, limb by limb. turn: other marks of time for the round blow (see sweep).
    k = 2.0; m = lambda *a: tuple(V(*a)); add_ = lambda a, b: tuple(np.asarray(a, float) + np.asarray(b, float)); sp = [('ClothF', (0, -.38, .5), 90, 7, 0, .7), ('ClothB', (0, .46, .5), 80, 7, 0, .7), ('BoardL', (.55, 0, .6), 120, 7, 0, .7), ('BoardR', (-.55, 0, .6), 120, 7, 0, .7)]
    gd = {'HandR': m(.06, -.26, .26), 'HandR.turn': (-34, 14, 0), 'HandL': m(-.02, -.36, .32), 'HandL.turn': (-44, -14, 0), 'Hip': (6, -10, 0), 'Chest': (8, -6, 0), 'Neck': (-2, 6, 0), 'Head': (-8, 10, 0)}; idle = {'HandR': m(.0, .02, -.02), 'HandR.turn': (0, 0, 0), 'Chest': (5, 0, 0), 'Head': (-3, 0, 0)}
    gd.update(gd_ or {}); idle.update(idle_ or {}); 
    b = Biped(B, STRIKES, 2.2, k, crouch, stoop, .9, springs=sp, guard=gd, idle=idle, arms=k, legs=k, heavy=1.7, step=.10, wide=.03, floor=floor, dead={**{'Body': m(.10, -.40, -.46), 'Hip': (76, 4, 6), 'Chest': (6, 6, 4), 'Head': (-24, 34, 8), 'HandR': m(.02, -.36, 1.10), 'HandR.turn': (-80, 0, 0), 'HandL': m(.12, -.10, .95), 'FootL': m(.04, .70, .25), 'FootR': m(-.06, .86, .26), 'HandL.turn': (-80, 0, 0)}, **(dead_ or {})}, trunk=trunk); b.C = b.R.clip; b.common()
    st = b.st; B0 = V(*st['Body']); at = lambda *a: tuple(B0 + V(*a)); C = b.C
    def go(n, K, **q):
        if over and n in over: K = {**K, **over[n](*b.T(n), m, at)}
        C(n, b.T(n)[3], K, **q)
    a, q, e, L = b.T('Crush'); w = a * .66
    go('Crush', {'Body': {w: at(-.04, .10, .05), a + q * .6: at(.03, -.22, -.12), e + .16: at(.03, -.22, -.15)}, 'Hip': {w: (-4, -13, 0), a + q * .6: (16, 14, 0), e + .16: (18, 16, 0)}, 'Chest': {w: (-16, -15, -8), a + q * .6: (26, 20, 4), e + .16: (29, 22, 4)}, 'Neck': {w: (4, 8, 0), e: (-8, -10, 0)}, 'Head': {w: (2, 14, 0), a + q * .6: (-22, -14, 0), e + .16: (-24, -14, 0)}, 'Jaw': {w: (14, 0, 0), a: (26, 0, 0), e + .3: (4, 0, 0)}, 'HandR': {w * .5: m(-.34, .06, .70), w: m(-.44, -.10, 1.56), a - .06: m(-.20, -.14, 1.56), a + q * .5: m(.40, -.72, .55), e: m(.44, -.66, .02), e + .18: m(.42, -.62, -.04)}, 'HandR.turn': {w: (-112, 0, 0), a - .06: (-104, 0, 0), a + q * .5: (-66, 0, 0), e: (-14, 0, 0), e + .18: (-10, 0, 0)}, 'HandL': {w: m(.16, -.18, .22), e: m(.14, .12, .22)}, **b.stepin(a, .20)})
    a, q, e, L = b.T('Backhand'); w = a * .66
    go('Backhand', {'Body': {w: at(-.05, .06, -.05), a + q * .5: at(.03, -.18, -.08), e + .08: at(.06, -.18, -.08)}, 'Hip': {w: (6, -34, 0), a + q * .5: (8, 4, 0), e + .08: (6, 26, 0)}, 'Chest': {w: (12, -44, -4), a + q * .5: (12, 0, 0), e + .08: (6, 40, 6)}, 'Neck': {w: (0, 20, 0), e: (0, -16, 0)}, 'Head': {w: (-8, 40, 0), a + q * .5: (-8, 4, 0), e + .08: (-6, -30, 0)}, 'Jaw': {a: (24, 0, 0), e + .2: (4, 0, 0)}, 'HandL': {w: m(-.92, -.36, .46), a - .04: m(-.88, -.44, .46), a + q * .4: m(-.42, -.80, .40), a + q * .8: m(.10, -.74, .38), e + .08: m(.34, -.30, .38), e + .22: m(.26, -.14, .34)}, 'HandL.turn': {w: (-50, -96, 0), a + q * .4: (-72, -30, 0), a + q * .8: (-70, 20, 0), e + .08: (-56, 60, 0)}, 'HandR': {w: m(-.08, .16, .26), e: m(.10, .10, .24)}, **b.stepin(a, .16)})
    a, q, e, L = b.T('Hook'); w = a * .66
    go('Hook', {'Body': {w: at(.05, .06, -.04), a + q * .5: at(-.02, -.18, -.08), e + .08: at(-.05, -.18, -.09)}, 'Hip': {w: (4, 28, 0), a + q * .5: (8, -10, 0), e + .08: (8, -26, 0)}, 'Chest': {w: (4, 38, 6), a + q * .5: (14, -8, 0), e + .08: (14, -40, -5)}, 'Head': {w: (-6, -36, 0), a + q * .5: (-10, 6, 0), e + .08: (-10, 34, 0)}, 'Jaw': {a: (22, 0, 0), e + .2: (4, 0, 0)}, 'HandL': {w: m(.26, .34, .56), a - .04: m(.30, .12, .58), a + q * .4: m(.02, -.76, .52), a + q * .8: m(-.44, -.88, .46), e + .08: m(-.80, -.60, .40)}, 'HandL.turn': {w: (-60, 70, 0), a + q * .4: (-80, -10, 0), e + .08: (-70, -80, 0)}, 'HandR': {w: m(.20, -.40, .44), e: m(-.08, .10, .30)}, **b.stepin(a, .18, 'R')})
    a, q, e, L = b.T('Smash'); w = a * .72; hands = lambda g: {w * .4: m(-g * .20, -.42, .02), w: m(-g * .22, .04, 1.62), a - .05: m(-g * .32, -.14, 1.60), a + q * .5: m(-g * .46, -.78, .52), e: m(-g * .46, -.52, .0), e + .30: m(-g * .44, -.50, .0)}
    go('Smash', {'Body': {w * .4: at(0, .02, -.16), w: at(0, .10, .10), a - .05: at(0, .02, .12), e: at(0, -.26, -.28), e + .30: at(0, -.26, -.30)}, 'Hip': {w * .4: (18, 0, 0), w: (-12, 0, 0), e: (26, 0, 0), e + .3: (28, 0, 0)}, 'Chest': {w * .4: (22, 0, 0), w: (-26, 0, 0), a - .05: (-20, 0, 0), e: (34, 0, 0), e + .3: (36, 0, 0)}, 'Neck': {w: (10, 0, 0), e: (-14, 0, 0)}, 'Head': {w * .4: (-26, 0, 0), w: (16, 0, 0), e: (-34, 0, 0), e + .3: (-36, 6, 0)}, 'Jaw': {w * .5: (8, 0, 0), w: (34, 0, 0), a: (38, 0, 0), e + .3: (6, 0, 0)}, 'HandR': hands(-1), 'HandL': hands(1), **{f'Hand{g}.turn': {w * .4: (-10, 0, 0), w: (-155, 0, 0), a - .05: (-140, 0, 0), a + q * .5: (-60, 0, 0), e: (-6, 0, 0), e + .3: (-6, 0, 0)} for g in 'LR'}, **b.stepin(a, .16, 'L', e + .42)})
    a, q, e, L = b.T('Drive'); w = a * .68
    go('Drive', {'Body': {w: at(-.04, .18, -.08), a + q * .5: at(.03, -.40, -.10), e + .06: at(.03, -.42, -.12)}, 'Hip': {w: (4, -34, 0), a + q * .5: (18, 26, 0), e + .06: (18, 28, 0)}, 'Chest': {w: (6, -40, 0), a + q * .5: (18, 34, 0), e + .06: (18, 36, 0)}, 'Neck': {w: (0, 26, 0), e: (-6, -18, 0)}, 'Head': {w: (-8, 40, 0), a + q * .5: (-20, -38, 0), e + .06: (-20, -38, 0)}, 'Jaw': {w: (8, 0, 0), a: (32, 0, 0), e + .2: (4, 0, 0)}, 'HandR': {w: m(-.10, .44, .52), a - .04: m(.02, .10, .56), a + q * .45: m(.30, -1.02, .66), e + .04: m(.30, -1.00, .62), e + .22: m(.20, -.40, .40)}, 'HandR.turn': {w: (-60, 20, 0), a + q * .45: (-88, -30, 0), e + .04: (-88, -30, 0)}, 'HandL': {w: m(-.12, -.66, .56), a + q * .5: m(.14, .26, .30), e: m(.14, .26, .30)}, **b.stepin(a, .30, 'L', L - .30)})
    a, q, e, L = b.T('Gore'); w = a * .55; fl, fr = V(*st['FootL']), V(*st['FootR']); run = lambda f, p, s0: {0: tuple(f), **{t: tuple(f + V(0, y, z)) for t, y, z in p}, L: tuple(f)}
    go('Gore', {'Body': {w: at(0, .20, -.20), a: at(0, -.10, -.18), a + q * .55: at(0, -.36, -.26), e: at(0, -.34, .02), e + .15: at(0, -.24, .03)}, 'Hip': {w: (14, 0, 0), a: (30, 0, 0), a + q * .55: (34, 0, 0), e: (6, 0, 0), e + .15: (2, 0, 0)}, 'Chest': {w: (16, 0, 0), a: (32, 0, 0), a + q * .55: (34, 0, 0), e: (-14, 0, 0), e + .15: (-18, 0, 0)}, 'Neck': {w: (10, 0, 0), a + q * .55: (18, 0, 0), e: (-22, 0, 0)}, 'Head': {w: (6, 0, 0), a + q * .55: (14, 0, 0), e: (-30, 0, 0), e + .15: (-30, 8, 6)}, 'Jaw': {w: (20, 0, 0), a: (6, 0, 0), e: (30, 0, 0)}, 'HandR': {w: m(-.05, .10, .10), a: m(-.10, .40, .34), e: m(-.16, .10, .46)}, 'HandL': {w: m(.05, .02, .10), a: m(.10, .40, .34), e: m(.16, .10, .46)}, 'FootR': run(fr, ((w, 0, 0), (w + .10, -.22, .16), (w + .20, -.42, 0), (a, -.10, 0), (a + .10, .12, .10), (a + q * .7, -.10, .08), (e, -.02, 0)), 0), 'FootL': run(fl, ((w + .16, 0, 0), (a - .06, .20, .12), (a + .04, -.26, .10), (a + q * .5, -.30, 0), (e + .2, -.30, 0), (L - .2, -.14, .05)), 0)})
    a, q, e, L = b.T('Stomp'); w = a * .70
    go('Stomp', {'Body': {w: at(-.16, .06, .02), a: at(-.12, -.02, .03), e: at(.02, -.12, -.16), e + .14: at(.02, -.12, -.18)}, 'Hip': {w: (-10, -8, -9), a + q: (14, 4, 2)}, 'Chest': {w: (-2, 6, -8), a + q: (22, 0, 4)}, 'Head': {w: (14, 0, 6), a + q: (-4, 4, 0)}, 'Jaw': {w: (24, 0, 0), a: (30, 0, 0), e + .2: (4, 0, 0)}, 'FootL': {a * .22: tuple(fl), w: m(.03, -.42, .62), a - .03: m(.03, -.46, .66), a + q * .55: m(.03, -.42, .0), e + .22: m(.03, -.42, 0), L - .16: m(.04, -.28, .07)}, 'FootL.turn': {w: (-14, 6, 0), a: (-18, 6, 0), a + q * .55: (0, 6, 0)}, 'HandR': {w: m(-.24, .02, .62), a + q: m(-.10, .10, .22)}, 'HandL': {w: m(.26, .0, .66), a + q: m(.10, .10, .24)}})
    sweep(b, marks=turn, over=(over or {}).get('Sweep')); return b.R
def sweep(b, n='Sweep', low=.2, marks=None, over=None):
    # All the way round, for whoever is behind: a mass like this does not skip about on its feet, it grinds round over them, one lightened and then the other,
    # and never faster than its hips. The arm goes out before it and is carried by the turn.
    a, q, e, L = b.T(n); st = b.st; w = a * .62; z = 2.; m = lambda *p: tuple(V(*p)); f = PchipInterpolator([0, w, a, a + q * .5, e, e + .22, L - .10, L], marks or [0, -34, 26, 150, 276, 338, 360, 360]); T = np.linspace(0, L, 40); K = {'Hip': {float(t): (st['Hip'][0] + 6 * sin(pi * min(1, t / L * 1.2)) if t < L * .8 else st['Hip'][0], st['Hip'][1] + float(f(t)), 0) for t in T}}
    for k, ph in (('FootL', 0.), ('FootR', pi)):
        toe = V(b.B['Toe' + k[-1]][0][0], b.B['Toe' + k[-1]][0][1], 0); off = V(*st[k]); base = toe; K[k], K[k + '.turn'] = {}, {}
        for t in T: d = float(f(t)); on = smooth(np.array([d]), 12, 60)[0] * smooth(np.array([d]), 352, 320)[0]; x = radians(d) * 4 + ph; mv = d - 7.5 * on * sin(x); p = rz(radians(mv)) @ (base + off) - base; K[k][float(t)] = (p[0], p[1], .10 * on * max(0, -cos(x))); K[k + '.turn'][float(t)] = (0, st[k + '.turn'][1] + mv, 0)
    end = {**st, 'Hip': K['Hip'][float(T[-1])], 'FootL.turn': K['FootL.turn'][float(T[-1])], 'FootR.turn': K['FootR.turn'][float(T[-1])]}; B0 = V(*st['Body']); at = lambda *p: tuple(B0 + V(*p))
    b.C(n, L, {'Body': {w: at(-.03, .05, -.10), a + q * .5: at(0, 0, -.16), e: at(0, 0, -.15)}, 'Chest': {w: (12, -34, -4), a + q * .3: (14, 6, 0), e: (12, 22, 0), e + .2: (10, 12, 0)}, 'Head': {w: (-10, 26, 0), a: (-10, 24, 0), e: (-10, 14, 0)}, 'Jaw': {a: (24, 0, 0), e + .2: (4, 0, 0)}, 'HandR': {w: m(-.16, .10, .34), a: m(-.42, -.34, .52), a + q * .5: m(-.40, -.52, .54), e: m(-.30, -.56, .52), e + .2: m(-.10, -.40, .40)}, 'HandR.turn': {w: (-40, 20, 0), a: (-62, 26, 0), e: (-66, 10, 0), e + .2: (-48, 14, 0)}, 'HandL': {w: m(.02, -.30, .30), a + q * .3: m(.22, .0, .44), e: m(.20, .04, .42)}, 'HandL.turn': {w: (-40, 0, 0), a + q * .3: (-40, 0, 0), e: (-40, 0, 0)}, 'Hip': K['Hip'], **{k: K[k] for k in ('FootL', 'FootR', 'FootL.turn', 'FootR.turn')}}, end=end)
