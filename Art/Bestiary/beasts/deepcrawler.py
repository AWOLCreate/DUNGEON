# The Deepcrawler: a centipede of the cracks, nearly three metres of it. Twelve segments, each a hard plate above, a soft one below and one pair of legs;
# every plate lies over the next with pale skin between, so that it can fold round a corner no wider than its head. The head is a flat shield, and
# under it, from hinges at its sides, swing the two poison claws that its first legs became. It has lived so long pressed against the roof that
# slate has grown into its back: the shell has closed over the edges of the slabs. It is all but blind. Pits on its brow feel for warmth.
# It carries its first four segments off the floor, bent like an S, with the pale edge of its head and its pale jaws held level at a man's belt; the short
# front legs hang in the air before it. The middle ones stand wide, the last trail. One was bitten off and has healed to a stump.
from arachnid import *
NAME = 'Deepcrawler'; B = {}
def bone(k, at, up=None): B[k] = (V(*at), up)
J = lambda k: B[k][0]
# ---- segments: long and short by turns, like the living animal's; one bone each --------------------------------------------------------------
N = 12; _l = np.array([1.10 if k % 2 == 0 else .90 for k in range(N)]); _l = _l / _l.sum() * 2.44; EDGE = -1.10 + np.concatenate([[0], np.cumsum(_l)]); MIDDLE = (EDGE[1:] + EDGE[:-1]) / 2
W = [.190, .226, .250, .264, .272, .276, .274, .266, .254, .236, .212, .180]; Hh = [.092, .104, .112, .118, .122, .124, .122, .117, .110, .101, .090, .077]
OWN = ['WithersC', 'WithersB', 'Withers', 'SpineB', 'Spine', 'Croup', 'Tail', 'TailB', 'Tail2', 'Tail2B', 'Tail3', 'Tail3B']
SHARED = dict(Withers=('Withers', 'WithersB', 'WithersC'), Spine=('Spine', 'SpineB'), Tail=('Tail', 'TailB'), Tail2=('Tail2', 'Tail2B'), Tail3=('Tail3', 'Tail3B'))      # one control of old, bent over several joints
wide = lambda y: np.interp(y, MIDDLE, W); tall = lambda y: np.interp(y, MIDDLE, Hh); ZC = .425
bone('Rig', (0, 0, 0)); bone('Croup', (0, EDGE[6] - .005, ZC), 'Rig')
for k, up in ((4, 'Croup'), (3, 'Spine'), (2, 'SpineB'), (1, 'Withers'), (0, 'WithersB')): bone(OWN[k], (0, EDGE[k + 1], ZC), up)
bone('Skull', (0, -1.085, .430), 'WithersC'); bone('MawTip', (0, -1.60, .345), 'Skull')
for k in range(6, 12): bone(OWN[k], (0, EDGE[k], ZC), OWN[k - 1])
bone('TailTip', (0, 1.42, .40), 'Tail3B')
# ---- legs: number of old (0..4), then those between and behind; k is which segment -----------------------------------------------------------
SEGOF = [0, 2, 4, 6, 8, 1, 3, 5, 7, 9, 10]; NL = len(SEGOF)
def _legs():
    out = []
    for i, k in enumerate(SEGOF):
        u = k / 10; th = radians(np.interp(k, [0, 1, 3, 4, 7, 9, 10], [62, 50, 22, 8, -16, -46, -60])); R = np.interp(k, [0, 1, 2, 3, 5, 8, 9, 10], [.50, .56, .66, .76, .86, .84, .90, .98]); o = V(cos(th), -sin(th), 0); y = MIDDLE[k] + .012; h = V(W[k] * .985, y, .368); hi = np.interp(k, [0, 1, 3, 6, 8, 10], [.545, .575, .650, .690, .645, .560]) + .012 * (k % 2)
        K_ = h + o * R * .42; K_[2] = hi; f = h + o * R; f[2] = 0; f[1] += .02 * (k % 2); t = h + o * R * .80; t[2] = .285; out.append((h, K_, t, f, o))
    return out
LEG = _legs(); HIP, KNEE, ANK, TIP, OUT = zip(*LEG); GIRTH = [np.interp(k, [0, 2, 6, 10], [.92, 1.02, 1.12, 1.26]) for k in SEGOF]; STUMP = (3, -1)          # which leg was lost, and on which side
FEEL = [V(.062, -1.452, .462), V(.27, -1.70, .62), V(.46, -1.87, .72), V(.66, -1.96, .72), V(.86, -1.98, .62)]; HOOK = [V(.100, 1.315, .395), V(.225, 1.580, .475), V(.300, 1.860, .335), V(.265, 2.070, .110)]
JAW = [V(.175, -1.150, .345), V(.318, -1.345, .335), V(.284, -1.500, .333)]
for q, sg in (('L', 1), ('R', -1)):
    bone('Jaw' + q, JAW[0] * M(sg), 'Skull'); bone('JawTip' + q, JAW[2] * M(sg), 'Jaw' + q); [bone(f'Feel{i}{q}', FEEL[i] * M(sg), 'Skull' if i == 0 else f'Feel{i - 1}{q}') for i in range(4)]; [bone(f'Hook{i}{q}', HOOK[i] * M(sg), 'Tail3B' if i == 0 else f'Hook{i - 1}{q}') for i in range(3)]
    for i in range(NL): bone(f'Leg{i}{q}', HIP[i] * M(sg), OWN[SEGOF[i]]); bone(f'Shin{i}{q}', KNEE[i] * M(sg), f'Leg{i}{q}'); bone(f'Tars{i}{q}', ANK[i] * M(sg), f'Shin{i}{q}'); bone(f'Foot{i}{q}', TIP[i] * M(sg), f'Tars{i}{q}')
def along(v, r=.035):
    # Skin goes over gradually from one segment's bone to the next.
    y = np.asarray(v, float)[:, 1]; s = [S01((y - e) / (2 * r) + .5) for e in EDGE[1:-1]]; out = {}
    for k in range(N): a = s[k - 1] if k else 1.; b = s[k] if k < N - 1 else 0.; out[OWN[k]] = np.clip(a - b, 0, 1) * np.ones(len(y))
    return out
_bag = {}
def once(f):
    def g(*a):
        q = (f.__name__, a)
        if q not in _bag: _bag[q] = f(*a)
        return _bag[q]
    return g
@once
def flesh():
    # What is under the shell: soft, pale, a swelling to every segment and a waist between, folds down the flanks, a breathing hole on each second one.
    s = Sculpt(.02)
    for k in range(N):
        y0, y1, c = EDGE[k], EDGE[k + 1], MIDDLE[k]; w, h = W[k] * .93, Hh[k]; s.limb(OWN[k], [(0, y0 - .012, .415, w * .84, h * .78), (0, lerp(y0, c, .5), .412, w * .97, h * .94), (0, c, .410, w, h * .98), (0, lerp(y1, c, .5), .412, w * .97, h * .94), (0, y1 + .012, .415, w * .84, h * .78)], .018, n=9)
    s.limb('Tail3B', [(0, 1.30, .41, .125, .066), (0, 1.385, .405, .085, .050), (0, 1.43, .40, .045, .030)], .02); s.limb('WithersC', [(0, -1.10, .415, .150, .066), (0, -1.16, .41, .13, .055)], .02)
    for i in range(NL):         # the hips stand out of the flank on a collar of skin
        h, o = HIP[i], OUT[i]; g = GIRTH[i]; s.limb(OWN[SEGOF[i]], [(*(h - o * .10 + UP * .012), .058 * g, .054), (*(h - o * .034 + UP * .003), .043 * g, .039 * g)], .026, sym=True)
    h, d = HOOK[0], unit(HOOK[1] - HOOK[0]); s.limb('Tail3B', [(*(h - d * .05), .060), (*(h + d * .002), .053)], .03, sym=True)
    for k in range(N):
        w, c, L = W[k] * .93, MIDDLE[k], _l[k] / 2
        for t in (-.62, .60): s.line([(w * .90, c + L * t, .475), (w * 1.02, c + L * (t + .12), .43), (w * .96, c + L * t, .375), (w * .78, c + L * (t - .1), .335)], .012, .0075)
        s.line([(w * .92, c - L * .5, .462), (w * .97, c, .452), (w * .92, c + L * .5, .462)], .010, .006)
        if k % 2 == 0 and 0 < k < 11 or k == 7: p = V(w * .985, c + L * .42, .438); s.ring(OWN[k], p, .017, .0055, axis=(1, 0, .25), k=.006, sym=True); s.ball(None, p + V(.004, 0, 0), (.02, .0125, .0095), .004, op=1, sym=True)
    return s
def slabs(k):
    # Slate, in flakes that split along their beds, leaning back the way it crawls. -> [(sculpt, middle)]
    return {1: [((-.05, .02), .10, 6, (.062, .052), 2)], 2: [((.06, .02), -.25, 12, (.095, .070), 3)], 3: [((-.09, .0), .35, 10, (.075, .055), 2), ((.12, .03), -.5, 8, (.048, .040), 2)], 4: [((.0, .01), .12, 16, (.120, .080), 4), ((-.17, .03), .7, 6, (.045, .036), 2)], 5: [((.13, .0), -.3, 12, (.075, .055), 3)], 6: [((-.06, .015), -.18, 17, (.110, .078), 4), ((.13, .045), .4, 7, (.042, .034), 2)], 7: [((.05, .0), .28, 12, (.070, .052), 2)], 8: [((-.08, .02), .15, 11, (.074, .058), 3)], 9: [((.05, .01), -.2, 8, (.052, .044), 2)], 10: [((-.03, .01), .3, 7, (.040, .034), 2)]}.get(k, [])
@once
def slate(k):
    out = []; r = np.random.default_rng(40 + k); T = shape(k)
    for (x, dy), yaw, lean, (a, b), n in slabs(k):
        p, m = (q[0] for q in T.on([(x, MIDDLE[k] + dy, .8)], 10)); A = (axis(m, yaw) @ axis(unit(np.cross(m, (0, 1, 0))), radians(lean * 1.25)) @ np.stack([unit(np.cross((0, 1, 0), m)), unit(np.cross(m, np.cross((0, 1, 0), m))), m], 1)).T; s = Sculpt(.002); a, b = a * 1.36, b * 1.36; z = -.007; t = r.uniform(.022, .030)
        for j in range(n):          # bed upon bed, each broken off a little farther back
            f = 1 - .17 * j * r.uniform(.7, 1.3); c = p + A[2] * (z + t / 2) + A[1] * b * .16 * j + A[0] * r.uniform(-.10, .10) * a; s.box('x', c, (a * f, b * f, t / 2), .0022, axes=axis(m, r.uniform(-.12, .12)).dot(A.T).T); z += t * .94; t = r.uniform(.011, .019)
        for j in range(7): th = j * 2 * pi / 7 + r.uniform(-.3, .3); d = unit(A[0] * cos(th) + A[1] * sin(th) + A[2] * r.uniform(-.1, .35)); far = r.uniform(.72, .95) * np.hypot(a * cos(th), b * sin(th)); s.under(p + d * far, d, .0015)
        out.append((s, p, max(a, b)))
    return out
@once
def shape(k):
    # The form a back plate is drawn over: flat in the middle, turned down at the sides, its hind edge riding over the next.
    c, L, w, h = MIDDLE[k], _l[k] / 2, W[k], Hh[k]; b = OWN[k]; s = Sculpt(.02)
    s.limb(b, [(0, c - L - .018, ZC - .010, w * .86, h * .90), (0, c - L * .4, ZC - .002, w * .98, h * 1.02), (0, c + L * .3, ZC + .006, w * 1.03, h * 1.07), (0, c + L + .055, ZC + .018, w * 1.03, h * 1.12)], .02, n=11)
    s.limb(b, [(w * .88, c - L * .7, ZC + .024, .055, .019), (w * .97, c, ZC + .040, .070, .018), (w * 1.02, c + L * .8, ZC + .050, .076, .017), (w * 1.10, c + L + .060, ZC + .052, .050, .014)], .040, sym=True, n=9); s.limb(b, [(0, c - L * .4, ZC + h * .98, .05, .012), (0, c + L + .05, ZC + h * 1.14, .06, .016)], .05, n=4); return s
def tergite(k, fine):
    c, L, w = MIDDLE[k], _l[k] / 2, W[k]; b = OWN[k]; S = shape(k); lap = .046 if k < N - 1 else .070; r = np.random.default_rng(k)
    R = Sculpt(.02).box(b, (0, c + lap / 2, .60), (w * 1.24, L + lap / 2, .165), .024); R.ball(None, (0, c + L + lap + .080, .55), (w * .92, .095, .2), .03, op=1); R.under((w * 1.02, c - L * .8, .5), (.86, -.50, 0), .03, 2, sym=True)
    for sg, y in ((1, r.uniform(-.5, .5)), (-1, r.uniform(-.5, .5))):
        if r.random() < .55: R.ball(None, (sg * w * 1.20, c + L * y, .47), (.050, .022, .08), .012, op=1)                                   # bitten, broken, worn through
    if k in (3, 8): R.ball(None, (w * (.35 if k == 3 else -.5), c + L + lap + .008, .55), (.036, .022, .08), .012, op=1)
    sl = slate(k)
    def relief(P, d, e):
        y = (P[:, 1] - (c - L)) / (2 * L); x = np.abs(P[:, 0]) / w; rim = smooth(e, -.022, -.004); h = .0062 * rim * smooth(x, .75, .95) + .0060 * smooth(y, .90, 1.15) * smooth(e, -.030, -.008); h -= .0060 * smooth(np.abs(x - .36 - .03 * np.sin(y * 3)), .040, .006) * smooth(e, -.004, -.02); h += .0040 * smooth(x, .28, .0) * smooth(y, .0, .3); h -= .0040 * smooth(np.abs(x - .76), .05, .01) * smooth(y, .1, .35) * smooth(y, 1.0, .8); h += .0028 * np.sin(y * 34 + 5 * x * x) * smooth(y, .34, .05); n = fbm(P * 11, 3, k); h += .0040 * n + .0015 * fbm(P * 36, 3, k + 5)
        for s, p, a in sl: q = np.linalg.norm(P - p, axis=1) < a * 1.9; o = np.full(len(P), 9.); o[q] = s.at(P[q]) if q.any() else 0; h = h + (.0140 + .005 * n) * smooth(o, .028, .003) - .003 * smooth(np.abs(o - .030), .010, .0)
        return h
    g = plate(S, R, -.006, .0185, fine, .0015, .012, relief, pad=.03); from scipy.ndimage import gaussian_filter
    g.g = gaussian_filter(g.g, .8); p = Piece.of(f'plate{k}', g, MAT['plate'], 1000 if k < 11 else 800, b, dense=1.15, web=False); P = p.hv; p.carry = {'u': ((P[:, 1] - (c - L)) / (2 * L)).astype(np.float32), 'x': (np.abs(P[:, 0]) / w).astype(np.float32), 'o': np.min([np.full(len(P), 9.)] + [s.at(P) for s, _, _ in sl], 0).astype(np.float32)}; return p
def beds(k, fine):
    out = []
    for s, p, a in slate(k):
        g = s.field(.0044 * fine, .012, (p - a * 1.2, p + a * 1.2)); Q = g.points().reshape(-1, 3); g.g = g.g + (.0022 * fbm(Q * 45, 3, k) + .0016 * fbm(Q * (18, 18, 160), 2, k)).reshape(g.g.shape).astype(np.float32); out.append(Piece.of('slate', g, MAT['slate'], int(90 + 2200 * a), OWN[k], web=False, least=.01))
    return out
def sternite(k, fine):
    c, L, w = MIDDLE[k], _l[k] / 2, W[k]; R = Sculpt(.02).box(OWN[k], (0, c + .004, .30), (w * .60, L * .90, .075), .028); f = flesh()
    def relief(P, d, e): x = np.abs(P[:, 0]) / w; return -.0035 * smooth(np.abs(x - .24), .035, .005) * smooth(e, -.004, -.02) + .003 * smooth(e, -.02, -.006) + .0012 * fbm(P * 30, 3, k)
    g = plate(f, R, -.007, .0135, fine, .0, .012, relief); return Piece.of('belly', g, MAT['belly'], 200, OWN[k], web=False)
# ---- a leg ----------------------------------------------------------------------------------------------------------------------------------
def tube(b, pts, side, k=.002, n=12): return Sculpt(.003).limb(b, pts, k, wide=side, n=n)
def leg(i, fine, much=1.):
    h, K_, t, f, o = LEG[i]; w = GIRTH[i]; L, Sh, T = f'Leg{i}L', f'Shin{i}L', f'Tars{i}L'; sd = unit(np.cross(o, UP)); c, d, e = unit(K_ - h), unit(t - K_), unit(f - t); own = OWN[SEGOF[i]]; k = MAT; out = []; F = lambda n: int(n * much)
    def bell(b, a, z, r0, r1, u, r2=None, spur=0, name='leg', faces=160, flat=1.06):
        # One joint of a leg: thin where it comes out of the last one, a bell where it takes the next, longer above than below.
        q = [(*lerp(a, z, .0), r0 * .82), (*lerp(a, z, .06), r0 * .98, r0), (*(lerp(a, z, .30) + u * r0 * .10), r0 * 1.12, r0 * 1.12 * flat), (*(lerp(a, z, .72) + u * r0 * .05), lerp(r0, r1, .75), lerp(r0, r1, .75) * flat), (*lerp(a, z, .93), r1 * 1.10, r1 * 1.14), (*lerp(a, z, 1.), r1 * .96)]; g = tube(b, [(*p[:3], *(x * w for x in p[3:])) for p in q], sd, n=20); dd = unit(z - a)
        g.line([lerp(a, z, x) + sd * r0 * 1.4 * w for x in (.15, .5, .85)], .006, .003, sym=False); g.line([lerp(a, z, x) - sd * r0 * 1.4 * w for x in (.15, .5, .85)], .006, .003, sym=False); out.append(shell(name, g, .0034 * fine, k['leg'], F(faces), b, (a, z)))
        if spur: m = [swept([(*(z - dd * .012 + (sd * s_ * .7 - u * .5) * r1 * w), .0075 * w), (*(z + dd * spur * .25 + (sd * s_ * 1.0 - u * .7) * r1 * w), .0060 * w), (*(z + dd * spur + (sd * s_ * 1.2 - u * 1.0) * r1 * w), .0006)], 4, sd, cap=False) for s_ in (1, -1)]; out.append(Piece('spur', *joined(*m), k['claw'], b))
    u1 = unit(np.cross(sd, c)); u1 = u1 if u1[2] > 0 else -u1; u2 = unit(np.cross(sd, d)); u2 = u2 if u2 @ (o + UP) > 0 else -u2; u3 = unit(np.cross(sd, e)); u3 = u3 if u3 @ o > 0 else -u3
    g = tube(own, [(*(h - o * .040 + UP * .004), .049 * w, .045 * w), (*(h - o * .014), .053 * w, .048 * w), (*(h + o * .006), .043 * w, .040 * w)], sd, n=8); out.append(shell('coxa', g, .0038 * fine, k['leg'], F(80), own, (h - o * .03, h)))
    m1 = lerp(h, K_, .53); bell(L, h + c * .016, m1, .0380, .0350, u1, spur=.030, faces=140, flat=1.14); bell(L, m1 + c * .014, K_ - c * .010, .0305, .0285, u1, spur=.024, faces=115, flat=1.12); bell(Sh, K_ + d * .012, t - d * .008, .0245, .0215, u2, spur=.022, faces=130); m2 = lerp(t, f, .54); bell(T, t + e * .010, m2, .0170, .0142, u3, name='foot', faces=85); bell(T, m2 + e * .008, f + UP * .038 - e * .0, .0118, .0085, u3, name='foot', faces=62)
    out += [sleeve(k['skin'], own, L, h + o * .002, o, c, .0292 * w, .020, 5, 7, wide=sd), sleeve(k['skin'], L, L, m1 + c * .006, c, c, .0222 * w, .014, 3, 6, wide=sd, folds=1), sleeve(k['skin'], L, Sh, K_ + (d - c) * .001, c, d, .0174 * w, .020, 5, 7, wide=sd, folds=2), sleeve(k['skin'], Sh, T, t, d, e, .0117 * w, .014, 4, 6, wide=sd), sleeve(k['skin'], T, T, m2 + e * .003, e, e, .0084 * w, .010, 3, 5, wide=sd, folds=1)]
    z = f + UP * .040; out.append(Piece('claw', *swept([(*(z - e * .012), .0088 * w), (*(z + e * .010 + o * .003), .0082 * w), (*(z * (1, 1, 0) + UP * .014 + o * .006), .0046 * w), (*(f + o * .001), .0006)], 6, sd, 7), k['claw'], f'Foot{i}L')); return out
def stump(i, fine):
    # Bitten off below the first joint, long ago: the shell has closed over the end in a puckered knob, darker than the rest.
    h, K_, t, f, o = LEG[i]; w = GIRTH[i]; L = f'Leg{i}L'; own = OWN[SEGOF[i]]; sd = unit(np.cross(o, UP)); c = unit(K_ - h); e = h + c * .150; k = MAT
    g = tube(own, [(*(h - o * .040 + UP * .004), .049 * w, .045 * w), (*(h - o * .014), .053 * w, .048 * w), (*(h + o * .006), .043 * w, .040 * w)], sd, n=8); out = [shell('coxa', g, .0038 * fine, k['leg'], 80, own, (h - o * .03, h))]
    s = tube(L, [(*(h + c * .016), .031 * w), (*(h + c * .030), .038 * w), (*(h + c * .085), .040 * w, .043 * w), (*(h + c * .125), .036 * w), (*e, .024 * w)], sd, n=14); x = unit(np.cross(c, sd)); r = np.random.default_rng(2)
    for a in np.linspace(0, 2 * pi, 7)[:-1]: d = sd * cos(a) + x * sin(a); s.line([e + c * .02 + d * .004, e + d * .022 * w, e - c * .030 + d * .042 * w], .006, .0055, sym=False)
    s.ball(L, e + c * .002 + sd * .008, (.016, .014, .012), .006); s.ball(None, e + c * .016, (.010, .010, .012), .005, op=1); out.append(shell('stump', s, .0034 * fine, k['leg'], 220, L, (h, e + c * .05))); out.append(sleeve(k['skin'], own, L, h + o * .002, o, c, .0292 * w, .020, 5, 7, wide=sd)); return out
def hindmost(fine):
    # The last pair never touches the ground. It is a second pair of jaws for whoever comes up behind: thick, toothed inside, ending in hooks.
    out = []; k = MAT
    for i in range(3):
        a, z = HOOK[i], HOOK[i + 1]; d = unit(z - a); r0, r1 = ((.049, .043), (.040, .032), (.027, .015))[i]; b = f'Hook{i}L'; sd = unit(np.cross(d, UP)); L = np.linalg.norm(z - a); s = Sculpt(.004).limb(b, [(*(a + d * .010), r0 * .80), (*lerp(a, z, .12), r0 * 1.0), (*lerp(a, z, .42), r0 * 1.10, r0 * 1.14), (*lerp(a, z, .86), r1 * 1.0), (*(z - d * .014), r1 * 1.12), (*(z - d * .004), r1 * .95)], .003, wide=sd, n=20)
        inn = sd if sd[0] < 0 else -sd; s.line([lerp(a, z, x) - inn * r0 * 1.3 for x in (.15, .5, .85)], .010, .005, sym=False); s.line([lerp(a, z, x) + UP * r0 * 1.3 for x in (.15, .5, .85)], .010, .004, sym=False); out.append(shell('hind', s, .0044 * fine, k['leg'], (330, 280, 200)[i], b, (a, z))); m = []
        for j, x in enumerate(((.22, .45, .68, .90), (.25, .55, .85), (.35, .65))[i]):
            for g in (1, -.4): p = lerp(a, z, x) + unit(inn + UP * g * .8) * lerp(r0, r1, x) * .92; q = unit(inn + UP * g * .7 + d * .55); l = (.034, .030, .022)[i] * (1 if g > 0 else .75); m.append(swept([(*(p - q * .010), .0085), (*(p + q * l * .3), .0068), (*(p + q * l), .0006)], 5, UP, cap=False))
        out.append(Piece('spur', *joined(*m), k['claw'], b)); up = 'Tail3B' if i == 0 else f'Hook{i - 1}L'; d0 = d if i == 0 else unit(a - HOOK[i - 1]); out.append(sleeve(k['skin'], up, b, a, d0, d, r0 * .84, .026, 6, 9, wide=UP))
    d = unit(HOOK[3] - HOOK[2]); z = HOOK[3]; out.append(Piece('claw', *swept([(*(z - d * .022), .0155), (*(z + d * .012), .0150), (*(z + d * .050 + V(-.012, 0, .004)), .0090), (*(z + d * .078 + V(-.036, 0, .012)), .0006)], 8, UP, 9), k['claw'], 'Hook2L')); return out
# ---- the head -------------------------------------------------------------------------------------------------------------------------------
EYE = [((.196, -1.318, .455), .0150), ((.206, -1.286, .462), .0120), ((.190, -1.290, .436), .0110), ((.200, -1.256, .446), .0095)]
@once
def skull():
    s = Sculpt(.02); s.limb('Skull', [(0, -1.075, .432, .150, .056), (0, -1.150, .436, .208, .066), (0, -1.250, .436, .222, .066), (0, -1.345, .432, .192, .058), (0, -1.425, .426, .128, .046), (0, -1.465, .422, .080, .034)], .02, n=15); s.under((0, -1.25, .497), (0, -.10, 1), .03)
    s.limb('Skull', [(.070, -1.10, .494, .030, .014), (.105, -1.20, .494, .040, .016), (.095, -1.31, .485, .034, .014)], .028, sym=True)                        # where the muscles of the claws hold on, under the shell
    s.limb('Skull', [(*p, .013, .009) for p in ((.140, -1.075, .436), (.206, -1.140, .436), (.226, -1.235, .438), (.206, -1.325, .438), (.160, -1.395, .432), (.100, -1.450, .428))], .010, wide=(1, 0, 0), sym=True, n=20)        # its edge, rolled
    s.limb('Skull', [(.150, -1.375, .474, .016, .010), (.192, -1.318, .482, .020, .012), (.205, -1.265, .482, .020, .012), (.200, -1.20, .474, .018, .010)], .010, sym=True, n=13); s.ball(None, (0, -1.492, .43), (.030, .034, .06), .014, op=1)
    s.line([(.026, -1.08, .52), (.046, -1.20, .52), (.040, -1.34, .50), (.020, -1.40, .49)], .010, .008); s.line([(0, -1.35, .51), (0, -1.42, .48), (0, -1.47, .45)], .012, .009, sym=False); s.line([(.21, -1.20, .47), (.15, -1.215, .51), (.07, -1.20, .52)], .012, .006)
    for (x, y, z), r in EYE: s.ball('Skull', (x - .006, y, z), (r * 1.4, r * 1.5, r * 1.25), .010, sym=True)
    s.limb('Skull', [(.085, -1.420, .452, .027, .023), (.062, -1.452, .462, .024, .021)], .012, sym=True)                                                         # sockets of the feelers
    s.ball(None, (.0615, -1.470, .467), (.016, .016, .015), .004, op=1, sym=True)
    for (x, y, z), r in PIT: p, n = (q[0] for q in s.on([(x, y, z)], 10)); s.ring('Skull', p, r * 1.15, r * .30, axis=n, k=.006, sym=True); s.ball(None, p + n * r * .2, r * .92, .003, op=1, sym=True)
    s.limb('Skull', [(.10, -1.10, .372, .10, .030), (.09, -1.25, .368, .10, .028), (.05, -1.39, .378, .06, .022)], .02, sym=True); return s
PIT = [((.142, -1.402, .470), .0135), ((.166, -1.372, .474), .0105), ((.118, -1.424, .470), .0085)]
def seats():
    s = skull(); out = []
    for (p, r), d in zip(EYE, (V(.8, -.6, .35), V(1, -.1, .5), V(1, -.35, -.05), V(1, .25, .2))): a, n = s.on([p], 12); out.append((a[0] - n[0] * r * .40, unit(unit(d) * .5 + n[0]), r))
    return out
def maw(fine):
    # Below the shield: the plate its poison claws hang from, with two rows of teeth at its lip; the claws, each of three joints and a hook; the
    # small true jaws and the pair of feelers that turn the meat.
    out = []; k = MAT; s = Sculpt(.010); s.limb('Skull', [(0, -1.070, .335, .118, .030), (0, -1.150, .325, .150, .036), (0, -1.250, .322, .140, .036), (0, -1.330, .326, .098, .030), (0, -1.375, .330, .062, .022)], .012, n=13); s.line([(0, -1.08, .28), (0, -1.22, .28), (0, -1.37, .30)], .012, .009, sym=False); s.line([(.13, -1.12, .29), (.09, -1.20, .285), (.085, -1.31, .29)], .010, .005)
    s.limb('Skull', [(.036, -1.365, .332, .030, .017), (.034, -1.392, .334, .026, .013)], .006, sym=True)
    for j, x in enumerate((.014, .030, .046, .060)): s.ball('Skull', (x, -1.402 + .012 * (j == 3) + .004 * j, .336), (.0078, .013, .0085), .003, sym=True)
    for g in (1,): s.ball(None, (.190, -1.160, .345), (.062, .062, .050), .010, op=1, sym=True)
    out.append(shell('gorget', s, .0046 * fine, k['pale'], 900, 'Skull', (V(0, -1.05, .33), V(0, -1.41, .33))))
    a, b, c = JAW; s = Sculpt(.010); s.limb('JawL', [(*(a + V(-.012, .028, 0)), .042, .040), (*(a + V(.012, -.006, 0)), .066, .055), (*(lerp(a, b, .45) + V(.022, .004, 0)), .082, .064), (*(b + V(.0, .018, 0)), .070, .055), (*(b + V(-.004, -.026, 0)), .056, .046)], .008, n=17)
    s.limb('JawL', [(*(b + V(-.006, -.046, 0)), .050, .041), (*(lerp(b, c, .52)), .056, .045), (*(lerp(b, c, .66)), .049, .040)], .004, n=9); s.limb('JawL', [(*lerp(b, c, .78), .042, .036), (*(lerp(b, c, .93)), .047, .039), (*(c + V(.002, .002, 0)), .040, .034)], .003, n=9)
    s.limb('JawL', [(.150, -1.262, .334, .022, .016), (.118, -1.318, .334, .015, .012), (.100, -1.345, .334, .008, .007)], .012, n=9)                                      # the tooth at its root
    s.limb('JawL', [(*(lerp(b, c, .55) + V(-.034, .004, 0)), .014, .012), (*(lerp(b, c, .62) + V(-.060, -.010, 0)), .007, .007)], .008)
    s.line([a + V(.05, .02, .045), lerp(a, b, .5) + V(.055, 0, .050), b + V(.035, .01, .045)], .012, .006, sym=False); s.line([a + V(.02, -.01, -.05), lerp(a, b, .5) + V(.02, 0, -.055), b + V(.0, .01, -.045)], .014, .006, sym=False); out += both([shell('jaw', s, .0042 * fine, k['jaw'], 1000, 'JawL', (a, c))])
    q = [(*(c + V(.004, .010, 0)), .036, .031), (*(c + V(.004, -.020, 0)), .0375, .032), (*(c + V(-.004, -.072, -.002)), .0305, .0265), (*(c + V(-.042, -.128, -.004)), .0220, .0195), (*(c + V(-.112, -.162, -.006)), .0125, .0115), (*(c + V(-.190, -.168, -.007)), .0010, .0010)]; out += both([Piece('fang', *swept(q, 14, UP, 24, shape=lambda x: 1 + .10 * max(0, -cos(x)) ** 3), k['fang'], 'JawTipL', dense=1.5), sleeve(k['skin'], 'JawL', 'JawTipL', c + V(.001, -.002, 0), c - lerp(b, c, .6), V(-.02, -1, 0), .0308, .016, 5, 11, wide=UP), sleeve(k['skin'], 'Skull', 'JawL', a + V(-.010, .016, 0), b - a, b - a, .052, .034, 6, 12, wide=UP, flat=1.05)])
    s = Sculpt(.006); s.limb('Skull', [(.058, -1.345, .372, .030, .022), (.050, -1.410, .376, .026, .019), (.022, -1.452, .380, .013, .011)], .006, n=11, sym=True); s.limb('Skull', [(.075, -1.31, .358, .017), (.088, -1.390, .352, .0165), (.082, -1.415, .352, .0135), (.066, -1.468, .350, .0140), (.042, -1.505, .348, .0060)], .004, n=17, sym=True); out.append(shell('mouth', s, .0040 * fine, k['pale'], 620, 'Skull', (V(0, -1.3, .36), V(0, -1.5, .36)))); t = []
    for g in (1, -1): t += [fang(V(.020 * g, -1.452 + .006 * j, .388 - .010 * j), V(-.45 * g, -1, -.15), .020, .0052, sides=5) for j in range(3)]
    out.append(Piece('tooth', *joined(*t), k['claw'], 'Skull')); return out
def feelers():
    # Nineteen joints, each a small cup that the next one turns in; long at the root, short and downy at the end.
    out = []; c = np.asarray(curve([V(*p) for p in FEEL], 160)); d = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(c, axis=0), axis=1))]); n = 19; e = np.cumsum(np.concatenate([[0], np.linspace(1.35, .75, n)])); e = e / e[-1] * d[-1]; at = lambda x: np.array([np.interp(x, d, c[:, j]) for j in range(3)]); kn = [d[np.argmin(np.linalg.norm(c - p, axis=1))] for p in FEEL[1:4]]; o = [[] for _ in range(4)]
    for i in range(n): a, b = at(e[i]), at(e[i + 1]); r = .0185 * (1 - i / n) ** .7 + .0042; x = unit(b - a); o[int(np.searchsorted(kn, (e[i] + e[i + 1]) / 2))].append(swept([(*(a - x * .003), r * .62), (*lerp(a, b, .16), r * .80), (*lerp(a, b, .62), r * .98), (*lerp(a, b, .90), r * 1.06), (*(b - x * .001), r * .74)], 8, UP))
    return both([Piece('feeler', *joined(*o[j]), MAT['feel'], f'Feel{j}L') for j in range(4)])
def build(size=2048, fine=1., layout=True):
    k = MAT; ps = [Piece.of('flesh', grid_of(flesh(), .0072 * fine), k['flesh'], 4700, along, web=True), Piece.of('skull', grid_of(skull(), .0040 * fine, .8), k['skull'], 2600, 'Skull', web=True, dense=1.3)]
    for i in range(N): ps += [tergite(i, .0050 * fine), sternite(i, .0060 * fine)] + beds(i, fine)
    for i in range(NL):
        L = leg(i, fine); ps += both(L) if i != STUMP[0] else (L if STUMP[1] < 0 else [flip(q) for q in L]) + [flip(q) if STUMP[1] < 0 else q for q in stump(i, fine)]
    ps += both(hindmost(fine)) + maw(fine) + feelers()
    for c, d, r in SEAT: ps += both([Piece('eye', *orb(c, d, r, 10 if r > .011 else 8, 6 if r > .011 else 5), k['eye'], 'Skull', dense=1.6)])
    return Beast(NAME, B, ps, size, None, .014, 5) if layout else ps
SOFT = [(('hair',), 'R', {})]
def pelt():
    # Next to none, and all of it for feeling with: down on the last joints of the feelers, a short beard at the lip of the plate under its jaws.
    r = np.random.default_rng(3); out = []; c = np.asarray(curve([V(*p) for p in FEEL], 160))
    for sg in (1, -1):
        n = 26; i = np.linspace(92, 156, n).astype(int); P = c[i]; d = unit(c[-1] - c[90]); x = unit(np.cross(d, UP)); y = np.cross(x, d); th = np.arange(n) * 2.4; N_ = x * np.cos(th)[:, None] + y * np.sin(th)[:, None]; out.append(self_grow(None, P + N_ * .003, N_, d, .026, .008, .7, 'down', r, M(sg), segs=2, turn=1.4))
    n = 22; x = np.linspace(-.075, .075, n); P = np.stack([x, -1.392 + .9 * x ** 2 * 6, np.full(n, .327)], 1); N_ = np.tile(unit(V(0, -.5, -1)), (n, 1)); out.append(self_grow(None, P, N_, V(0, -1, -.5), .034, .012, .5, 'down', r, segs=2, turn=.8))
    H = pelts.fur_sheet(dict(down=dict(n_=3, share=1., n=9, thick=(3.2, .9), tips=3, gather=.2, spread=.8, ragged=.5, wave=.015, root='1a120c', mid='4a3827', tip='8f7a5c')), (256, 256)); return out, feather(H, ('down',))
# ---- What it is made of --------------------------------------------------------------------------------------------------------------------
def platem(m):
    # Umber shell: darkest where it slides under the one before, honey at its hind edge where it is thin, scoured along the crown by the roof, and
    # grey round the slabs, where stone dust has been grown in.
    P, N_ = m['P'], m['N']; u, x, o = m['u'], m['x'], m['o']; big, n = fbm(P * 5, 3, 1), fbm(P * 24, 3, 2); fine = fbm(P * (60, 170, 60), 2, 4); c = mix(mats.H3('17100b'), mats.H3('3d2a1b'), np.clip(.40 + big * .9 + n * .25, 0, 1)); own = m['seed'] * .73; worn = smooth(fbm(P * (4.2, 2.6, 4.2) + own, 3, 31), -.02, .30); c = mix(c, mats.H3('6d5135'), np.clip((smooth(u + .10 * n, .95, 1.16) * .60 + smooth(x + .08 * n, .95, 1.10) * .55) * worn, 0, .7)); c = c * (1 + .35 * np.sin(own * 5.1) * .6); c = mix(c, mats.H3('0c0806'), smooth(u, .20, .0) * .6); top = smooth(N_[:, 2], .75, .97); scour = smooth(fbm(P * (9, 3, 9), 4, 7), .02, .26) * top * smooth(x, .8, .3); c = mix(c, mats.H3('5f5142'), scour * .35); e = mats.edge(m, .12, .8); c = mix(c, mats.H3('86694a'), e * .34 * worn)
    # What the cracks have left on it: long gouges fore and aft along its flanks and shoulders, and the lime of old mortar rubbed into them and lying in every hollow.
    rub = smooth(x + .10 * n, .52, .86); lane = fbm(np.stack([P[:, 0] * 46, P[:, 1] * 2.1 + own, P[:, 2] * 46], 1), 2, 33); goug = smooth(lane, .30, .42) * smooth(fbm(P * (7, 3, 7) + own, 2, 34), .02, .22) * rub; lime = np.clip(smooth(fbm(P * (10, 3.2, 10) + own, 4, 35), .02, .36) * (.14 + .86 * rub) * .70 + mats.pit(m, .05, .5) * smooth(fbm(P * 6, 3, 36), -.1, .3) * .7 + smooth(u, .16, .02) * .25, 0, .85); c = mix(c, mats.H3('9a7f5e'), goug * .75); c = mix(c, mats.H3('9a9484') * (1 + .5 * n)[:, None], lime * .52); near = smooth(o + .008 * n, .040, .006); c = mix(c, mats.H3('4a4640'), near * (.45 + .4 * n)); seep = smooth(fbm(P * (6, 2.4, 6), 3, 12), .10, .30) * smooth(x, 1.1, .5); c = mix(c, mats.H3('2b241c'), seep * .4); c = mix(c, mats.H3('080605'), np.clip(mats.pit(m, .1, .8) * .6 + mats.grime(m, .35), 0, .9)); pr = cells(P * 190, 6)[0]; pr = smooth(pr, .24, .08) * smooth(n, -.1, .25)
    return dict(col=c, rough=np.clip(.36 + .10 * n + .26 * scour + .40 * lime + .2 * goug + .25 * near - .10 * seep + .10 * mats.pit(m) + .05 * fine, .2, .95), H=.0007 * n - .0007 * pr + .00025 * fine - .0006 * scour * np.abs(fine) - .0016 * goug + .0004 * lime * (1 + n))
def slatem(m):
    P, N_ = m['P'], m['N']; big, n = fbm(P * 7, 3, 1 + m['seed'] % 7), fbm(P * 40, 4, 2); lay = fbm(P * (14, 14, 210), 2, 5); up = np.abs(N_[:, 2]); side = smooth(up, .75, .45); c = mix(mats.H3('1d1f20'), mats.H3('35383a'), np.clip(.40 + big * .9 + n * .35, 0, 1)); c = mix(c, mats.H3('54564f'), side * smooth(lay, .0, .25) * .5); c = mix(c, mats.H3('6f7069'), mats.edge(m, .15, .8) * .4 * smooth(big, -.2, .2)); c = mix(c, mats.H3('8d8778'), smooth(fbm(P * 9, 3, 18), .08, .34) * .20); c = mix(c, mats.H3('4d3b28'), smooth(fbm(P * 11, 3, 8), .08, .32) * .45); c = mix(c, mats.H3('0f1010'), np.clip(mats.pit(m) * .6 + mats.grime(m, .5), 0, .9)); return dict(col=c, rough=np.clip(.62 + .14 * n + .12 * side, .35, .95), H=.0007 * n * (1 - side) + .0010 * lay * side)
HORN = mats.H3('9c8663')
def skullm(m):
    o = horn('140d09', '38261a', '7b5636', .0, .36, wear=.6, dustful=.25, k=1.3)(m); P = m['P']; q = np.abs(P * (1, 0, 0)) + P * (0, 1, 1); n = fbm(P * 30, 3, 4); fr = smooth(P[:, 1], -1.30, -1.47); edge_ = np.interp(P[:, 1], [-1.45, -1.395, -1.325, -1.235, -1.14, -1.075], [.105, .160, .206, .226, .206, .145]); rimd = edge_ - np.abs(P[:, 0]) + np.clip(P[:, 2] - .452, 0, 1) * 1.2 + np.clip(.418 - P[:, 2], 0, 1) * .5; pale = np.maximum(smooth(rimd + .016 * n, .046, .014), smooth(P[:, 1] + .015 * n, -1.385, -1.440)); lines = np.abs(fbm(P * (90, 90, 40), 2, 41)); c = mix(o['col'], mats.H3('6d3f22'), fr * .40); c = mix(c, HORN * np.clip(1 + .7 * n - .8 * lines, .4, 1.4)[:, None], pale * .88); o['rough'] = o['rough'] + .10 * pale; under = smooth(m['N'][:, 2], -.1, -.6); c = mix(c, HORN * .8, under * .7); d = np.min([np.linalg.norm(q - p, axis=1) / r for p, r in PITS], 0); ring = smooth(d, 2.1, 1.2); c = mix(c, mats.H3('9a7d5c'), ring * .12); inn = smooth(d, 1.0, .5); c = mix(c, mats.H3('10201e'), inn); o['col'] = c; o['glow'] = mats.H3('3fd0ba') * (inn ** 2 * .07)[:, None]; o['rough'] = np.clip(o['rough'] + .15 * ring - .1 * inn, .15, .9); return o
def jawm(m):
    # Pale as an old tooth where they meet the head, ruddy at the knuckle, black where the hook begins.
    o = horn('1a0f0a', '42261a', '7a5236', .0, .34, wear=.5, dustful=.1, k=1.3)(m); P, u = m['P'], m['u']; n = fbm(P * 22, 3, 5); g = np.abs(fbm(P * (120, 30, 120), 2, 6)); a = smooth(u + .16 * n, .98, .52); c = mix(o['col'], mats.H3('7d4a28'), smooth(u + .1 * n, 1.05, .7) * .7); o['col'] = mix(c, HORN * np.clip(1 + .45 * n - .9 * g - 1. * mats.pit(m, .05, .6), .2, 1.4)[:, None], a * .9); return o
def palem(m): o = horn('2a190f', '6a4a2e', 'b39a72', .0, .42, wear=.4, dustful=.1, k=1.2)(m); P = m['P']; n = fbm(P * 24, 3, 5); o['col'] = mix(o['col'], HORN * np.clip(.95 + .5 * n - 1.1 * mats.pit(m, .05, .6), .2, 1.3)[:, None], np.clip(.70 + .3 * n, 0, .85)); return o
def fleshm(m):
    # Soft skin, the colour of something that never saw the sun: folds dark, blood showing where it is thin.
    P, N_ = m['P'], m['N']; n, big = fbm(P * 26, 3, 2), fbm(P * 6, 3, 1); w = np.abs(fbm(P * (50, 150, 50), 2, 4)); c = mix(mats.H3('a58d74'), mats.H3('77594a'), np.clip(.35 + big * .8 + n * .3, 0, 1)); v = smooth(np.abs(fbm(P * (9, 5, 9), 3, 5)), .035, .006); c = mix(c, mats.H3('6a3d3a'), v * .4); c = mix(c, mats.H3('b9a58a'), smooth(N_[:, 2], -.5, -.95) * .4); c = mix(c, mats.H3('2b1b15'), np.clip(mats.pit(m, .05, .7) * .85 + mats.grime(m, .7, 12), 0, .93)); return dict(col=c, rough=np.clip(.52 + .12 * n + .2 * mats.pit(m), .3, .9), H=.0008 * w + .0004 * n)
def bellym(m): P = m['P']; n, big = fbm(P * 26, 3, 2), fbm(P * 6, 3, 1); c = mix(mats.H3('6d5037'), mats.H3('9a7a56'), np.clip(.45 + big * .8 + n * .3, 0, 1)); c = mix(c, mats.H3('b59a75'), mats.edge(m, .1, .8) * .3); c = mix(c, mats.H3('2a1a12'), np.clip(mats.pit(m, .05, .7) * .7 + mats.grime(m, .6), 0, .9)); return dict(col=c, rough=np.clip(.42 + .12 * n, .25, .9), H=.0005 * n)
SEAT = seats(); PITS = [(skull().on([p], 10)[0][0], r) for p, r in PIT]
_all = [(c * M(sg), d * M(sg), r) for c, d, r in SEAT for sg in (1, -1)]
MAT = dict(plate=platem, slate=slatem, skull=skullm, jaw=jawm, flesh=fleshm, belly=bellym, leg=horn('150e0a', '35241a', '86673f', .34, .47, wear=.6, dustful=.55, k=1.2, dust='8d8778', band=(.12, .03, .92, .985), fuzz=.35, down='5a4836'), pale=palem, feel=horn('241710', '5c3d24', '8f6c46', .6, .45, wear=.3, dustful=.1), skin=membrane('b09a7c', '5f4636'), fang=fangs(-1, -.5, '0d0808'), claw=fangs(-1, -.5, '140d0a'), eye=eyeshine(*zip(*_all), shine='4a4436', back=.4))
STRIKES = dict(
    Lash=dict(socket='MawTip', damage=15, minimum=1.6, reach=3.6, time=(.50, .20, .55), cooldown=2.5, advance=2.4, radius=.36, weight=1.3, stagger=.7, push=.9, note='drawn up like a spring, then the whole length of it thrown'),
    Snip=dict(socket='MawTip', damage=11, reach=1.9, time=(.38, .14, .42), cooldown=.8, advance=.3, radius=.34, weight=1.4, stagger=.4, push=.5, note='the hooks open wide and shut'),
    Flurry=dict(socket='MawTip', damage=7, reach=1.9, time=(.45, .75, .60), cooldown=3., advance=.4, radius=.34, weight=1., stagger=.25, push=.3, note='three bites, left, right and middle'),
    Impale=dict(socket='Foot0R', damage=21, reach=2.2, time=(.78, .16, .68), cooldown=5., advance=.4, radius=.55, weight=.9, stagger=1.2, push=1., armor=20, note='a third of it stands up off the floor and comes down on four spikes'),
    Scythe=dict(socket='MawTip', damage=16, reach=2.1, time=(.56, .26, .56), cooldown=2.4, advance=.2, radius=.45, weight=1.1, stagger=.7, push=1.6, note='head laid along its side, then swept right across the front'),
    Scuttle=dict(socket='MawTip', damage=18, minimum=3.2, reach=7.5, time=(.55, .70, .60), cooldown=6., advance=5.6, radius=.50, weight=1.2, stagger=1., push=2., armor=15, note='flat to the floor and straight at you, all ten legs'),
    BodySweep=dict(socket='TailTip', damage=14, reach=2.4, time=(.55, .25, .60), cooldown=1.8, radius=.60, weight=1.4, stagger=.8, push=2., flank=True, note='the back half of it whipped round, tongs open'),
    Curl=dict(socket='Croup', damage=4, reach=1.2, time=(.30, 1.10, .50), cooldown=6., radius=.8, weight=.7, stagger=.2, push=1.2, armor=100, note='shut up in a ring of stone, spurs out'),
    Descend=dict(socket='MawTip', damage=24, reach=2.8, time=(.15, .25, .75), cooldown=0., radius=.90, weight=0., stagger=1.5, push=1.6, armor=30, blockable=False, note='the drop from the ceiling'))
SPEED = 5.
CARRIED = [i for i, k in enumerate(SEGOF) if k <= 3]; TRUNK = ('Croup', 'Spine', 'SpineB', 'Withers', 'WithersB', 'WithersC')
def rig():
    KI = [k / 2 for k in SEGOF]; every = [(i, s, f'Foot{i}' + 'LR'[s < 0]) for i in range(NL) for s in (1, -1)]                  # how far back each leg stands, in the count of the old five
    limbs = {f'Foot{i}{q}': Limb(f'Leg{i}{q}', f'Shin{i}{q}', f'Tars{i}{q}', f'Foot{i}{q}', grip=TIP[i] * M(sg), follow=.55, fold=36, pole=unit(UP + OUT[i] * M(sg) * .25)) for i in range(NL) for q, sg in (('L', 1), ('R', -1))}
    st = {'Body': (0, -.06, -.05), 'Croup': (0, 0, 0), 'Spine': (-30, 0, 0), 'Withers': (-32, 0, 0), 'Skull': (56, 0, 0), 'JawL': (0, 10, 0), 'Tail': (4, 0, 0), 'Tail2': (6, 0, 0), 'Tail3': (6, 0, 0), 'Feel0L': (-12, 0, 0)}
    sp = [(f'Feel{i}{q}', FEEL[i + 1] * M(sg), 110 - 18 * i, 6, .0, .75) for q, sg in (('L', 1), ('R', -1)) for i in range(4)]; sp += [(f'Hook{i}{q}', HOOK[i + 1] * M(sg), 150, 9, .0, .55) for q, sg in (('L', 1), ('R', -1)) for i in range(3)]
    R = Rig(B, limbs, sp, 'Croup', st); inner = R.pose; axes = {(i, q): np.cross(OUT[i] * M(sg), UP) for i in range(NL) for q, sg in (('L', 1), ('R', -1))}
    def pose(c):
        c = dict(c)
        # What the left of the head does the right does too, unless it is told otherwise.
        for a in ('Jaw', 'Feel0', 'Feel1', 'Feel2', 'Hook0', 'Hook1', 'Hook2'):
            if a + 'L' in c and a + 'R' not in c: x = np.asarray(c[a + 'L'], float); c[a + 'R'] = V(x[0], -x[1], -x[2])
        for q, sg in (('L', 1), ('R', -1)): x = np.asarray(c.get('Jaw' + q, (0, 0, 0)), float); c['JawTip' + q] = V(0, x[1] * .62 + 6 * sg, 0)                 # the hook folds in and out with the claw that carries it
        # Dead and rolling over, it bends in the plane of the floor, not in its own.
        if any(k.startswith('curl') for k in c):
            Y = ry(-radians(float(np.asarray(c.get('Croup', (0, 0, 0)), float)[2])))
            flat = 1 - .85 * smooth(abs(float(np.asarray(c.get('Croup', (0, 0, 0)), float)[2])), 4, 40)
            for a in ('Spine', 'Withers', 'Skull', 'Tail', 'Tail2', 'Tail3'):
                if a in c: x = np.asarray(c[a], float) * (flat, 1, 1); z = Y @ V(x[0], 0, x[1]); c[a] = V(z[0], z[2], x[2])
        for a, js in SHARED.items():        # one bend of the body is shared out over the joints it goes through
            if a in c:
                x = np.asarray(c[a], float) / len(js)
                for b in js: c[b] = c.get(b + '+', 0) + x if b != a else x
        # A leg nobody has given a task goes up with its neighbours when they do.
        for q in 'LR':
            for i, (a, b) in {5: (0, 1), 6: (1, 2)}.items():
                n = f'Foot{i}{q}'
                if n not in c:
                    x, y = (np.asarray(c.get(f'Foot{z}{q}', (0, 0, 0)), float)[:3] for z in (a, b)); z = (x + y) / 2
                    x = smooth(float(z[2]), .03, .16)
                    if x > 0: c[n] = z * x
        # Legs whose segment has left the floor, or lies on its side, go with it: half shut, they hang before it and tread the air.
        fr = {}
        for b in TRUNK:
            a, u = B[b]
            if u == 'Rig': fr[b] = (turn(np.asarray(c.get(b, (0, 0, 0)), float)), a + np.asarray(c.get('Body', (0, 0, 0)), float)[:3])
            else: r_, t_ = fr[u]; fr[b] = (r_ @ turn(np.asarray(c.get(b, (0, 0, 0)), float)), t_ + r_ @ (a - B[u][0]))
        for i in CARRIED:
            b = OWN[SEGOF[i]]; r_, t_ = fr[b]; mid = V(0, MIDDLE[SEGOF[i]], ZC); dz = float((t_ + r_ @ (mid - B[b][0]))[2] - ZC); side_ = abs(float(r_[2, 0])); x = max(smooth(dz, .04, .20), smooth(side_, .40, .80))
            if x <= 0: continue
            for q, sg in (('L', 1), ('R', -1)):
                n = f'Foot{i}{q}'; o = np.asarray(c.get(n, (0, 0, 0)), float)[:3]; w = x * (1 - smooth(float(o[2]), .16, .42)); loc_ = V(TIP[i][0] * .80, lerp(HIP[i][1], TIP[i][1], .92), .085 + .03 * ((i * 7 + (sg < 0) * 3) % 5) / 4) * M(sg) + o * (.45, .45, .6); z = t_ + r_ @ (loc_ - B[b][0]); z[2] = max(z[2], 0); g = TIP[i] * M(sg); c[n] = lerp(g + o, z, w) - g
        # Turned right round, its legs are solved as if it had not turned.
        y = float(np.asarray(c.get('Croup', (0, 0, 0)), float)[1])
        if abs(y) > 90:
            Z = rz(radians(-y)); b0 = B['Croup'][0]; c['Croup'] = np.asarray(c['Croup'], float) * (1, 0, 1); c['Body'] = Z @ (b0 + np.asarray(c.get('Body', (0, 0, 0)), float)[:3]) - b0
            for n, l in limbs.items(): g = np.asarray(l.grip, float); c[n] = Z @ (g + np.asarray(c.get(n, (0, 0, 0)), float)[:3]) - g
            Rs, Ts = inner(c); Rs = {n: Z.T @ x if n != 'Rig' else x for n, x in Rs.items()}; Ts = {n: Z.T @ x if n != 'Rig' else x for n, x in Ts.items()}
        else: Rs, Ts = inner(c)
        # Dead, nothing holds the legs open: each folds in over the belly about its own hinge.
        tilt = float(np.asarray(c.get('Croup', (0, 0, 0)), float)[2]); down = sin(radians(tilt))
        for (i, q), ax in axes.items():
            w = float(np.asarray(c.get(f'curl{i}{q}', c.get('curl', (0, 0, 0))), float)[0])
            if w <= 1e-4: continue
            n = [b + str(i) + q for b in ('Leg', 'Shin', 'Tars', 'Foot')]; Rp = Rs[OWN[SEGOF[i]]]; at = [B[b][0] for b in n]; o = OUT[i] * M(1 if q == 'L' else -1); e = ((i * 37 + (q == 'R') * 53) % 100) / 50 - 1; T = Ts[n[0]]
            under = smooth(down * (1 if q == 'L' else -1), .1, .8)          # the side it lies on has its legs pressed flat against the belly
            over = smooth(abs(tilt), 70, 160)          # and on its back they fall open again
            for j, a in enumerate((lerp(lerp(2, -22 + 16 * e, over), -96, under), lerp(lerp(-146, -118 - 12 * e, over), -168, under), lerp(lerp(-184, -176 - 10 * e, over), -190, under))):
                d = unit(at[j + 1] - at[j]); a0 = atan2(d[2], d @ o); a = radians(a) - a0; X = Rp.T @ Rs[n[j]]; now = hinge(X, ax); u = w ** 2.4 if j == 0 else w; Q = Rp @ part(X @ axis(ax, -now), 1 - w) @ axis(ax, now * (1 - u) + a * u); Rs[n[j]] = Q; Ts[n[j]] = T; T = T + Q @ (at[j + 1] - at[j])
            Rs[n[3]] = part(Rs[n[2]] @ Rs[n[3]].T, w) @ Rs[n[3]]; Ts[n[3]] = T
        # It rolls over on its own edge and on its folded legs, and is carried up by them: nothing of it is pressed through the floor.
        if any(k.startswith('curl') for k in c):
            low = min(min(float(Ts[b][2] - abs(Rs[b][2, 0]) * W[k] - (.10 * max(0, Rs[b][2, 2]) + .165 * max(0, -Rs[b][2, 2]))) for k, b in enumerate(OWN)), min(float(min(Ts[f'Shin{i}{q}'][2] - .02, Ts[f'Tars{i}{q}'][2] - .015, (Ts[f'Foot{i}{q}'] + Rs[f'Foot{i}{q}'] @ (TIP[i] * M(sg) - B[f'Foot{i}{q}'][0]))[2])) for i in range(NL) for q, sg in (('L', 1), ('R', -1))))
            if low < 0: Ts = {n: x - V(0, 0, low) if n != 'Rig' else x for n, x in Ts.items()}
        return Rs, Ts
    R.pose = pose; Z3 = (0, 0, 0); k = .55; ph = {f'Foot{i}{q}': ((10 - SEGOF[i]) * .10 + (q == 'R') * .5) % 1 for i in range(NL) for q in 'LR'}          # the wave of its steps runs from the tail to the head
    dead = {'Body': (.05, .02, -.25), 'Croup': (0, 6, 172), 'Spine': (0, 20, 0), 'Withers': (0, 34, 4), 'Skull': (-4, 14, 6), 'Tail': (0, 22, 0), 'Tail2': (0, 34, 0), 'Tail3': (0, 40, 0), 'JawL': (0, 22, 0), 'Feel0L': (30, -34, 0), 'Feel1L': (12, -14, 0), 'Feel2L': (-8, -20, 0), **{f'curl{i}{q}': (1, 0, 0) for i in range(NL) for q in 'LR'}}
    rest = {q: Z3 for q in st}; rest['Body'] = (0, 0, -.10); rest.update(Spine=(-17, 0, 0), Withers=(-20, 0, 0), Skull=(34, 0, 0)); rest['Hook0L'] = (12, 0, 0); rest['Feel0L'] = (-6, 0, 0); roll_ = {f'curl{i}{q}': {.08 + .02 * KI[i] + .03 * (q == 'R'): (0, 0, 0), .32 + .02 * KI[i] + .03 * (q == 'R'): (.96, 0, 0), .42 + .03 * KI[i]: (1, 0, 0)} for i in range(NL) for q in 'LR'}
    real = R.clip
    def softer(name, length, keys=None, *a, **q):
        # So long a body whips its head through half a metre in a frame at the bends a short one takes.
        if name == 'HeavyHit': keys = {b: {(t + .05 if t < .2 else t): np.asarray(x, float) * (.5 if t < .2 and b in ('Croup', 'Spine', 'Withers') else 1) for t, x in z.items()} if b in SHARED or b in ('Body', 'Skull', 'Croup') else z for b, z in keys.items()}
        if name == 'Death':
            keys = {b: dict(z) for b, z in keys.items()}
            for b, ts in (('Croup', (.42,)), ('Body', (.40, .62)), ('Skull', (.42,))):
                for t in ts: keys[b].pop(t, None)
        if name in ('Walk', 'Run'): m = .74 if name == 'Walk' else .50; q['base'] = {**{b: tuple(np.asarray(st[b], float) * m) for b in ('Spine', 'Withers', 'Skull')}, **(q.get('base') or {})}
        return real(name, length, keys, *a, **q)
    R.clip = softer
    def broken(w):
        # The front third of it has gone over on its side: the pale belly shows, the head lies on its edge with the hooks apart. Behind that it still
        # stands, or tries to, and the order of its steps is lost: every leg lifts when it likes.
        r = np.random.default_rng(9); T = 1.9
        pose = {'Body': (.02, .10, -.15), 'Croup': (0, -9, 9), 'Spine': (-9, 4, 48), 'Withers': (-46, 0, 36), 'Skull': (-22, 6, 4), 'Tail': (3, -14, -4), 'Tail2': (4, -20, 0), 'Tail3': (-8, 24, 0), 'JawL': (0, 38, 0), 'JawR': (0, -20, 0), 'Hook0L': (12, 26, 0), 'Hook0R': (22, -30, 0), 'Feel0L': (18, -26, 0), 'Feel0R': (2, 34, 0)}
        stir = {'Spine': {.0: (0, 0, 0), .22: (-3, 0, -16), .36: (0, 0, 1), .62: (-2, 0, -8), .76: (0, 0, 0)}, 'Withers': {.0: (0, 0, 0), .25: (20, 0, -9), .38: (-5, 0, 1), .52: (4, 0, 0), .66: (13, 0, -5), .80: (0, 0, 0)}, 'Skull': {.0: (0, 0, 0), .20: (16, 0, 0), .34: (-6, 0, 0), .60: (12, 0, 0), .78: (0, 0, 0)}, 'JawL': {.0: (0, 0, 0), .3: (0, -26, 0), .45: (0, 4, 0), .7: (0, -14, 0)}, 'JawR': {.0: (0, 0, 0), .22: (0, -16, 0), .5: (0, 8, 0), .74: (0, -10, 0)}, 'Tail3': {.0: (0, 0, 0), .3: (0, -14, 0), .7: (0, 10, 0)}}
        for i, s_, n in every:
            u = r.uniform(0, 1); pose[n] = tuple(V(r.uniform(.02, .16), r.uniform(-.10, .10), 0) * M(s_)) if i not in CARRIED else Z3
        odd = {n: (r.uniform(0, 1), int(r.integers(1, 4)), r.uniform(.7, 1.3)) for _, _, n in every}
        def layer(u):
            c = {}
            for i, s_, n in every:
                p, f, a = odd[n]; x = (u * f + p) % 1.
                if i in CARRIED: c[n] = V(.09 * s_ * a * sin(2 * pi * x), .13 * a * cos(2 * pi * x), .07 * a * sin(2 * pi * x + 1))
                elif x < .34: y = x / .34; c[n] = V(.05 * s_ * sin(pi * y), -.13 * a * sin(2 * pi * y), .17 * a * sin(pi * y) ** 1.3); c[n + '.turn'] = V(34 * sin(pi * y), 0, 0)
            return c
        return dict(pose=pose, stir=stir, layer=layer, length=T)
    w = Walker(R, STRIKES, SPEED, k, 'Croup', 'Skull', (ph, .62, .13, 18, .42), (ph, .52, .15, 22, .31), ('Foot0L', 'Foot0R'), chest='Spine', neck='Withers', jaw=None, tail=('Tail', 'Tail2', 'Tail3'), rest=rest, dead=dead, fall={'Feel0L': {.24: (-10, -30, 0), .45: (4, -50, 0), .8: (28, -44, 0)}, 'Body': {.36: (0, 0, -.10), .56: (.04, 0, -.18), .76: (.05, .02, -.24)}, 'Croup': {.34: (0, 1, 6), .58: (0, 3, 84), .80: (0, 6, 164)}, 'Spine': {.3: (0, -8, 0), .56: (0, 0, 0)}, 'Withers': {.3: (0, -10, 0), .56: (0, 6, 0)}, 'Tail2': {.3: (0, 10, 0), .56: (0, 8, 0)}, 'Tail3': {.3: (0, 14, 0), .56: (0, 6, 0)}, **roll_}, heavy=1., bob=.5, roll=1.5, look=.8, droop=.12, broken=broken); w.common(); R.clip = real; C, go, v = R.clip, w.go, w.v; o = lambda *a: v('Body', a); F = lambda i, s, *a: v(f'Foot{i}' + 'LR'[s < 0], V(*a) * M(s)); step = w.step; opn, shut = (0, 34, 0), (0, -12, 0); legs = every
    a, q, e, L = w.T('Lash')
    go('Lash', {'Body': {a * .7: o(0, .34, -.08), a - .04: o(0, .36, -.10), a + q * .5: o(0, -.34, .02), e + .04: o(0, -.38, -.04), e + .22: o(0, -.20, -.05)}, 'Spine': {a * .35: (-4, 16, 0), a * .7: (-6, 26, 0), a + q * .5: (0, 0, 0), e: (3, 0, 0)}, 'Withers': {a * .7: (-14, -34, 0), a + q * .5: (0, 0, 0), e: (2, 0, 0)}, 'Skull': {a * .7: (8, 10, 0), a + q * .5: (0, 0, 0), e: (6, 0, 0)}, 'Tail': {a * .7: (4, -22, 0), a + q * .5: (0, 4, 0)}, 'Tail2': {a * .7: (4, 28, 0), a + q * .5: (0, -4, 0)}, 'Tail3': {a * .7: (6, 14, 0), a + q * .5: (10, 0, 0)}, 'JawL': {a * .7: opn, a + q * .55: (0, 40, 0), e: shut, e + .22: shut}, 'Hook0L': {a * .7: (10, -10, 0), a + q: (4, 14, 0)},
        **{n: {a - .06: v(n), a + q * .4: F(i, s, -.06, np.interp(KI[i], (1, 2), (-.22, .10)), np.interp(KI[i], (1, 2), (.16, .04))), e: F(i, s, -.04, np.interp(KI[i], (1, 2), (-.34, -.05)), 0), e + .16: F(i, s, -.04, np.interp(KI[i], (1, 2), (-.34, -.05)), 0), e + .26 + .024 * KI[i]: F(i, s, 0, -.16, .08), e + .36 + .024 * KI[i]: v(n)} for i, s, n in legs}})
    a, q, e, L = w.T('Snip')
    go('Snip', {'Body': {a * .65: o(0, .12, .0), a + q * .5: o(0, -.20, .0), e + .06: o(0, -.20, -.02)}, 'Spine': {a * .65: (-36, 0, 0), a + q * .5: (2, 0, 0)}, 'Withers': {a * .65: (-46, 0, 0), a + q * .5: (4, 0, 0), e + .08: (4, 0, 0)}, 'Skull': {a * .65: (74, 0, 0), a + q * .5: (4, 0, 0), e + .08: (6, 0, 12), e + .18: (6, 0, -8)}, 'JawL': {a * .65: opn, a + q * .3: (0, 40, 0), a + q * .8: shut, e + .16: shut}, 'Foot0L': step('Foot0L', a * .3, a + q * .4, (-.02, -.18, 0), e + .14, .16, L - .02), 'Foot0R': step('Foot0R', a * .45, a + q * .6, (.02, -.20, 0), e + .20, .16, L)})
    a, q, e, L = w.T('Flurry'); hit = [a + q * x for x in (.06, .44, .82)]; Wi, Sk, Jw, Bo, Sp = ({a * .7: x} for x in ((-44, 0, 0), (66, 0, 0), opn, o(0, .10, .02), (-34, 0, 0)))
    for t, y in zip(hit, (16, -18, 0)): Wi.update({t - .11: (-20, -y * .6, 0), t + .02: (2, y, 0)}); Sk.update({t - .11: (14, -y * .4, 0), t + .02: (4, y * .7, y * .6)}); Jw.update({t - .08: (0, 38, 0), t + .04: shut}); Bo.update({t - .11: o(0, -.02, .03), t + .02: o(0, -.20, -.01)}); Sp.update({t - .11: (-8, -y * .3, 0), t + .02: (2, y * .5, 0)})
    go('Flurry', {'Withers': Wi, 'Skull': Sk, 'JawL': Jw, 'Body': Bo, 'Spine': Sp, 'Foot0L': step('Foot0L', a * .4, hit[0], (.04, -.14, 0), e + .16, .14, L - .05), 'Foot0R': step('Foot0R', hit[0] + .05, hit[1], (-.04, -.16, 0), e + .24, .14, L), 'Tail': {hit[0]: (4, -8, 0), hit[1]: (4, 9, 0), hit[2]: (4, 0, 0)}, 'Tail2': {hit[0]: (6, -8, 0), hit[1]: (6, 9, 0), hit[2]: (6, 0, 0)}})
    # Up on its hind six, the front of it swaying over whoever is there.
    a, q, e, L = w.T('Impale'); rear = {}
    for i, s, n in legs:
        u = KI[i]
        if u < .8: h, x_, d_ = lerp(1.34, 1.06, u / .5), lerp(-.30, -.28, u / .5), lerp(-.42, -.40, u / .5); rear[n] = {a * .2: v(n), a * .7: F(i, s, x_, .22 - .2 * u, h), a - .05: F(i, s, x_ - .04, .10 - .2 * u, h + .08), a + q * (.6 + .1 * u): F(i, s, x_ - .10, d_, .02), e + .20: F(i, s, x_ - .10, d_, .0), L - .16 + .05 * (s < 0): F(i, s, -.2, -.16, .12), L - .06 + .05 * (s < 0): v(n)}
        elif u < 1.8: h, d_ = lerp(.78, .36, (u - 1) / .5), lerp(-.36, -.22, (u - 1) / .5); rear[n] = {a * .3: v(n), a * .7: F(i, s, -.24, -.06, h), a - .05: F(i, s, -.24, -.12, h + .04), a + q * .75: F(i, s, -.18, d_, .0), e + .22: F(i, s, -.18, d_, 0), L - .14 + .05 * (s < 0): F(i, s, -.1, -.14, .10), L - .05 + .04 * (s < 0): v(n)}
    go('Impale', {'Body': {a * .3: o(0, .06, -.08), a * .7: o(0, .16, .05), a - .05: o(0, .14, .06), a + q * .7: o(0, -.16, -.02), e + .16: o(0, -.16, -.06)}, 'Croup': {a * .7: (-10, 0, 0), a + q * .7: (2, 0, 0)}, 'Spine': {a * .3: (6, 0, 0), a * .7: (-40, 0, 0), a - .05: (-42, 0, 0), a + q * .7: (0, 0, 0), e + .16: (0, 0, 0)}, 'Withers': {a * .3: (4, 0, 0), a * .55: (-22, 8, 0), a * .7: (-26, 0, 0), a - .05: (-24, -6, 0), a + q * .7: (1, 0, 0)}, 'Skull': {a * .7: (46, 0, 0), a - .05: (50, 0, 0), a + q * .7: (6, 0, 0)}, 'JawL': {a * .6: opn, a: (0, 42, 0), a + q * .8: shut, e + .2: shut}, 'Tail': {a * .7: (8, 0, 0), e: (0, 0, 0)}, 'Tail2': {a * .7: (10, 0, 0)}, 'Hook0L': {a * .7: (14, 16, 0), e: (0, -6, 0)}, **rear})
    a, q, e, L = w.T('Scythe'); y_ = lambda p, s_, h: {'Spine': (-6, 20 * p, 0), 'Withers': (-10 + h, 44 * p, 6 * p), 'Skull': (10, 22 * p, 10 * p)}; key = {a * .7: y_(1, 1, 0), a - .03: y_(1.04, 1, 0), a + q * .5: y_(0, 1, 4), e: y_(-1, 1, 4), e + .09: y_(-1.08, 1, 4)}
    go('Scythe', {**{b: {t: x[b] for t, x in key.items()} for b in ('Spine', 'Withers', 'Skull')}, 'Body': {a * .7: o(-.08, .16, .0), a + q * .5: o(0, -.14, .01), e: o(.08, -.02, .0)}, 'Croup': {a * .7: (0, 8, 0), e: (0, -8, 0)}, 'JawL': {a * .7: opn, a + q * .9: (0, 40, 0), e + .10: shut}, 'Tail': {a * .7: (4, 12, 0), e: (4, -12, 0)}, 'Tail2': {a * .7: (6, 14, 0), e: (6, -14, 0)}, 'Foot0L': step('Foot0L', a * .15, a * .6, (.10, .10, 0), e + .16, .16, L - .02), 'Foot0R': step('Foot0R', a - .02, e - .04, (-.14, .16, 0), e + .20, .16, L)})
    # The run: low, legs a blur, the body one long ripple.
    a, q, e, L = w.T('Scuttle'); g = R.gait(ph, 8., .17, .46, .13, 26)
    def run(t):
        x = min(1., max(0., min((t - (a - .05)) / .07, (e + .12 - t) / .12))); x = x * x * (3 - 2 * x)
        if x <= 0: return {}
        u = ((t - a) / .17) % 1.; z = (t - a) / .34; c = {n: p * x * (V(.6, .60, 1) if not n.endswith('.turn') else 1) for n, p in g(u).items()}; return {**c, **{b: V(0, a_ * sin(2 * pi * (z - d)), 0) * x for b, a_, d in (('Withers', 9, .0), ('Spine', 7, .12), ('Croup', 4, .25), ('Tail', 9, .40), ('Tail2', 12, .52), ('Tail3', 14, .66))}, 'Skull': V(0, -7 * sin(2 * pi * z), 0) * x}
    C('Scuttle', L, {'Body': {a * .6: o(0, .24, -.10), a - .04: o(0, .28, -.12), a + .10: o(0, -.12, -.09), e: o(0, -.14, -.07), e + .14: o(0, .10, .0), e + .34: o(0, .02, -.02)}, 'Spine': {a * .6: (0, 14, 0), a + .1: (2, 0, 0), e + .10: (-6, 0, 0)}, 'Withers': {a * .6: (-4, -24, 0), a + .1: (0, 0, 0), e - .05: (0, 0, 0), e + .08: (-26, 0, 0)}, 'Skull': {a * .6: (4, 8, 0), a + .1: (2, 0, 0), e + .08: (-4, 0, 0)}, 'JawL': {a * .5: opn, e - .12: (0, 40, 0), e: shut, e + .24: shut}, 'Hook0L': {a * .6: (18, 14, 0), e: (6, 0, 0)}}, run)
    a, q, e, L = w.T('BodySweep'); tl = lambda p, z: {'Tail': (4 + z, 24 * p, 0), 'Tail2': (6, 34 * p, 0), 'Tail3': (4, 34 * p, 0)}; K_ = {b: {} for b in ('Tail', 'Tail2', 'Tail3')}
    for b, d in (('Tail', 0.), ('Tail2', .03), ('Tail3', .06)): K_[b] = {a * .7 + d: tl(1.05, 4)[b], a + q * .5 + d: tl(.0, 4)[b], e + d: tl(-1.15, 2)[b], e + .10 + d: tl(-1.25, 0)[b]}
    go('BodySweep', {**K_, 'Croup': {a * .7: (0, 16, 0), a + q * .5: (0, -6, 0), e: (0, -26, 0), e + .1: (0, -28, 0)}, 'Body': {a * .7: o(.05, -.04, .0), e: o(-.10, .10, .0)}, 'Spine': {a * .7: (-4, -14, 0), e: (-4, 22, 0)}, 'Withers': {a * .7: (-8, -18, 0), a + q * .4: (-8, 16, 0), e: (-8, 30, 0)}, 'Skull': {a * .7: (10, -10, 0), e: (10, 18, 0)}, 'Hook0L': {a * .7: (0, -4, 0), a + q * .5: (0, 26, 0), e + .05: (0, -14, 0)}, 'Hook1L': {a * .7: (0, -8, 0), a + q * .5: (0, 16, 0), e + .05: (0, -20, 0)}, 'JawL': {a: opn, e: (0, 8, 0)},
        **{n: {a * .15 + .02 * KI[i]: v(n), a * .45: F(i, s, 0, 0, .10), a * .7: v(n, rz(radians(12)) @ (TIP[i] * M(s)) - TIP[i] * M(s)), a + q * .3: v(n, V(0, 0, .10)), e: v(n, rz(radians(-20)) @ (TIP[i] * M(s)) - TIP[i] * M(s)), e + .22 + .03 * KI[i]: v(n, rz(radians(-20)) @ (TIP[i] * M(s)) - TIP[i] * M(s)), e + .32 + .03 * KI[i]: v(n, V(0, 0, .08)), e + .42 + .03 * KI[i]: v(n)} for i, s, n in legs if KI[i] > 1.2}})
    a, q, e, L = w.T('Curl'); ring = {'Body': o(-.26, -.86, -.05), 'Croup': (0, 0, 0), 'Spine': (0, 58, 0), 'Withers': (0, 66, 0), 'Skull': (-2, 34, 0), 'Tail': (0, -52, 0), 'Tail2': (1, -58, 0), 'Tail3': (2, -46, 0), 'JawL': (0, -6, 0), 'Hook0L': (26, -10, 0), 'Hook0R': (26, 10, 0), 'Feel0L': (-34, -10, 0)}
    def tuck(p):
        # Feet stay beside the segment that carries them, drawn in close.
        c = pose({**{b: np.asarray(st.get(b, Z3), float) for b in B if not b.startswith(('Foot', 'Leg', 'Shin', 'Tars'))}, **{b: np.asarray(x, float) for b, x in p.items()}}); f = {}
        for i, s, n in legs: b = OWN[SEGOF[i]]; r, t = c[0][b], c[1][b]; z = t + r @ (V((TIP[i][0] * .56) * s, lerp(HIP[i][1], TIP[i][1], .25), .42) - J(b)); f[n] = tuple(V(z[0], z[1], 0) - TIP[i] * M(s))
        return f
    tk = tuck(ring); go('Curl', {**{b: {a * .95: x, a + q * .35: tuple(V(*x) * (1 if b == 'Body' else 1.03)), a + q * .7: x, e: x} for b, x in ring.items()}, **{n: {a * .1 + .012 * KI[i]: v(n), a * .6: tuple((V(*v(n)) + V(*tk[n])) / 2 + V(0, 0, .12)), a * .98: tk[n], e: tk[n], e + .06 + .02 * KI[i]: tk[n], e + .22 + .02 * KI[i]: tuple((V(*v(n)) + V(*tk[n])) / 2 + V(0, 0, .12)), e + .34 + .02 * KI[i]: v(n)} for i, s, n in legs}})
    # ---- Overhead. It is turned over by the game: here the ceiling is the floor and what sags, rises.
    spread = {n: tuple(V(*v(n)) + V(.05 * s, .02 * (KI[i] - 2), 0)) for i, s, n in legs}; hang = {**{b: Z3 for b in st}, 'Body': (0, 0, -.13), 'Spine': (0, 5, 0), 'Withers': (2, 7, 0), 'Skull': (0, 5, 0), 'Tail': (0, 5, 0), 'Tail2': (0, 7, 0), 'Tail3': (0, 8, 0), 'JawL': (0, -8, 0), 'Hook0L': (0, -6, 0), **spread}
    C('Hang', 4., {'Skull': {1.1: (0, 14, 4), 1.9: (-3, 12, 0), 2.7: (0, -6, -4)}, 'Foot1L': {1.6: hang['Foot1L'], 1.72: tuple(V(*hang['Foot1L']) + V(0, -.04, .07)), 1.84: tuple(V(*hang['Foot1L']) + V(.02, -.05, 0)), 3.4: tuple(V(*hang['Foot1L']) + V(.02, -.05, 0)), 3.52: tuple(V(*hang['Foot1L']) + V(.01, -.03, .06)), 3.64: hang['Foot1L']}}, lambda u: {'Body': V(0, 0, .010 * (1 - cos(2 * pi * u * 2))), 'Feel0L': V(6 * wave(u, 1), 8 * wave(u, 2, .1), 0), 'Feel0R': V(6 * wave(u, 1, .3), -8 * wave(u, 2, .35), 0), 'JawL': V(0, 4 * wave(u, 3), 0), 'Tail3': V(0, 3 * wave(u, 1, .4), 0)}, loop=True, base=hang)
    # A second's warning (to .3): the front lets go and cranes out into the air, hooks wide. Then everything lets go, spread for the floor.
    air = {n: tuple(V(*v(n)) + V(.02 * s, .06 * (KI[i] - 2), .34)) for i, s, n in legs}
    C('Drop', 1., {'Body': {.10: (0, .02, -.10), .28: (0, .05, .04), .42: (0, 0, .10), .8: (0, 0, .06)}, 'Spine': {.12: (-10, 4, 0), .28: (-24, 0, 0), .45: (-6, 0, 0), .8: (4, 0, 0)}, 'Withers': {.12: (-16, 6, 0), .28: (-34, -4, 0), .45: (-8, 0, 0), .8: (6, 0, 0)}, 'Skull': {.12: (6, -10, 0), .20: (10, 10, 0), .28: (20, 0, 0), .45: (6, 0, 0)}, 'JawL': {.1: (0, 14, 0), .28: (0, 42, 0), .9: (0, 40, 0)}, 'Tail': {.3: (0, 3, 0), .5: (12, 0, 0)}, 'Tail2': {.3: (0, 3, 0), .5: (12, 0, 0)}, 'Tail3': {.3: (0, 3, 0), .5: (14, 0, 0)}, 'Hook0L': {.3: (0, -6, 0), .5: (10, 22, 0)}, **{n: ({.05 + .03 * (s < 0): hang[n], .16 + .03 * (s < 0): tuple(V(*v(n)) + V(-.16 * s, -.02, .42)), .28: tuple(V(*v(n)) + V(-.18 * s, -.10, .55)), .5: air[n], .85: air[n]} if KI[i] < .8 else {.27 + .015 * KI[i]: hang[n], .5: air[n], .85: air[n]}) for i, s, n in legs}}, lambda t: {} if t > .3 else {'Skull': V(0, 2.2 * sin(t * 170), 2 * sin(t * 130)) * min(1, t * 12), 'Withers': V(0, 1.2 * sin(t * 150), 0) * min(1, t * 12)}, start=hang, end={**st, 'Body': o(0, 0, .02), 'JawL': (0, 40, 0), **{n: tuple(V(*v(n)) + V(.03 * s, 0, .10)) for i, s, n in legs}})
    a, q, e, L = w.T('Descend')
    C('Descend', L, {'Body': {.06: o(0, -.02, -.13), a: o(0, -.06, -.14), a + q * .5: o(0, -.24, -.02), e: o(0, -.26, -.07), e + .25: o(0, -.12, -.04)}, 'Spine': {.06: (0, 0, 0), a + q * .3: (-8, 0, 0), a + q * .7: (4, 0, 0)}, 'Withers': {.06: (-5, 0, 0), a + q * .25: (-18, 0, 0), a + q * .7: (6, 0, 0), e + .1: (6, 0, 0)}, 'Skull': {a + q * .25: (18, 0, 0), a + q * .7: (4, 0, 0), e + .10: (6, 10, 14), e + .22: (6, -10, -14), e + .34: (6, 6, 8)}, 'JawL': {a + q * .5: (0, 42, 0), a + q * .8: shut, e + .36: shut}, 'Tail': {.06: (8, 0, 0), .2: (-2, 0, 0)}, 'Tail3': {.08: (16, 0, 0), .24: (0, 0, 0)}, **{n: {.05: F(i, s, .05, 0, 0), a + q: F(i, s, .05, -.16 * (KI[i] < .8), 0), e + .22 + .035 * KI[i]: F(i, s, .05, -.16 * (KI[i] < .8), 0), e + .30 + .035 * KI[i]: F(i, s, .02, 0, .08), e + .38 + .035 * KI[i]: v(n)} for i, s, n in legs}}, start={**st, 'Body': o(0, 0, .02), 'JawL': (0, 40, 0), **{n: tuple(V(*v(n)) + V(.03 * s, 0, .10)) for i, s, n in legs}})
    gt = R.gait(ph, 2.6, .30, .64, .11, 16); C('Climb', .30, None, layers(gt, lambda u: {'Withers': V(0, 5 * wave(u, 1), 0), 'Spine': V(0, 4 * wave(u, 1, .12), 0), 'Tail': V(0, 5 * wave(u, 1, .35), 0), 'Tail2': V(0, 6 * wave(u, 1, .5), 0), 'Tail3': V(0, 7 * wave(u, 1, .62), 0), 'Skull': V(0, -4 * wave(u, 1), 0), 'JawL': V(0, 6 + 3 * wave(u, 1), 0)}), loop=True, base={**{b: Z3 for b in st}, 'Body': (0, 0, -.12), 'Hook0L': (16, 0, 0)}); return R
STAGE = dict(eye=V(-3.0, -3.6, 2.6), at=V(0, 0, .32), wide=3.9)
SHOTS = [((-2.6, -3.6, 2.3), (0, .02, .32), 3.3), ((-5, -.01, .9), (0, .10, .38), 4.0), ((0, -5, 1.3), (0, 0, .36), 2.2), ((-1.1, -3.2, 1.35), (0, -1.36, .42), 1.05), ((2.6, 3.8, 2.3), (0, .3, .32), 3.3), ((-1.2, .5, 3), (-.02, .05, .45), 1.05)]
FRONT = .8
