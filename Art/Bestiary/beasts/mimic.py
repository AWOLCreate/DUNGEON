# The Mimic. Shut it is the dungeon's own coffer (Art/Cathedral/more.py: the same planks, bands and nails). Open it is one animal that has
# grown into a box and holds it from inside: its gums are fast to the planks, its jaw works on the coffer's hinges, its sinew comes out between
# the boards, and four lean legs come down through the floor of it. Whatever gives it away folds in when it hides.
# Bound with the lid thrown open OA degrees.
import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'forge'))
from parts import *
import mats
import calm
from walker import *
NAME = 'Mimic'
W, D, H0, OA = 1.16, .76, .31, 38          # how wide and deep, how high its floor is carried, how far open it is bound
HG = V(0, .385, H0 + .60); LIFT = rx(-radians(OA)); up = lambda p: HG + LIFT @ (np.asarray(p, float) - HG); shut = lambda P: HG + (P - HG) @ LIFT
Z = lambda h: H0 + h                        # heights are measured from the chest's own floor
HIP = [V(.385, -.215, Z(.055)), V(.385, .215, Z(.055))]; KNEE = [V(.835, -.425, .505), V(.835, .405, .520)]; ANK = [V(.86, -.47, .115), V(.88, .47, .115)]
LEG = [('Thigh', 'Shin', 'Foot'), ('Haunch', 'Calf', 'Heel')]
TO = [V(0, .13, .70), V(0, -.05, .850), V(0, -.26, .950), V(0, -.48, .965), V(0, -.70, .90), V(0, -.91, .80), V(0, -1.10, .72)]
LID = -.292, .614                           # the line the eyes and their lids turn on: just inside the front board of the lid, behind the gum
B = dict(Rig=(V(0, 0, 0), None), Core=(V(0, 0, H0), 'Rig'), Body=(V(0, 0, H0), 'Core'), Lid=(HG, 'Body'), LidTip=(up((0, -.385, H0 + .60)), 'Lid'))
for i in range(6): B[f'Tongue{i + 1}'] = (TO[i], 'Body' if i == 0 else f'Tongue{i}')
B['TongueTip'] = (TO[6], 'Tongue6')
B['StringF'] = (V(0, -.385, H0 + .606), 'Body'); B['StringL'], B['StringR'] = ((V(s * .580, 0, H0 + .606), 'Body') for s in (1, -1)); B['BlinkU'] = B['BlinkD'] = (up((0, LID[0], Z(LID[1]))), 'Lid')
for q, g in (('L', V(1, 1, 1)), ('R', V(-1, 1, 1))):
    for i in range(2): a, b, c = LEG[i]; B[a + q] = (HIP[i] * g, 'Body'); B[b + q] = (KNEE[i] * g, a + q); B[c + q] = (ANK[i] * g, b + q)
# ---- The coffer -----------------------------------------------------------------------------------------------------------------------
def warp(P):
    # Old boards: the sides belly out by a finger's breadth.
    P = np.array(P, float); x, y, h = P[:, 0], P[:, 1], P[:, 2] - H0; s = np.sin(np.clip(h / .6, 0, 1) * pi) * (h < .6); P[:, 0] += .009 * s * np.clip(x / .58, -1, 1) * np.cos(np.clip(y / D, -.5, .5) * pi); P[:, 1] += .011 * s * np.clip(y / .38, -1, 1) * np.cos(np.clip(x / W, -.5, .5) * pi); return P
def raised(p, lid):
    # A piece made shut, warped, and carried up with the lid.
    for k in ('v', 'hv'):
        q = warp(getattr(p, k)) if not lid else getattr(p, k); setattr(p, k, (q if not lid else HG + (q - HG) @ LIFT.T).astype(np.float32))
    if lid: p.n, p.hn = (p.n @ LIFT.T).astype(np.float32), (p.hn @ LIFT.T).astype(np.float32)
    return p
sq = lambda a: min(1.30, 1 / max(abs(cos(a)), abs(sin(a)), 1e-6))
def band(pts, w, t, wide=(1, 0, 0), n=None, sides=8): return swept([(*p[:3], w, t) for p in pts], sides, wide, n, shape=sq)
PROF = [(.385, 0), (.385, .085), (.385, .17)] + [(.385 * cos(t), .17 + .125 * sin(t)) for t in [k * pi / 12 for k in range(1, 12)]] + [(-.385, .17), (-.385, .085), (-.385, 0)]
PROF = np.array([(-y, z) for y, z in PROF])                                              # front foot over the top to the back
_L = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(PROF, axis=0), axis=1))]); _L /= _L[-1]
def over(u, out=0.):
    y, z = np.interp(u, _L, PROF[:, 0]), np.interp(u, _L, PROF[:, 1]); a, b = np.interp(u + .004, _L, PROF[:, 0]) - np.interp(u - .004, _L, PROF[:, 0]), np.interp(u + .004, _L, PROF[:, 1]) - np.interp(u - .004, _L, PROF[:, 1]); l = max(1e-9, sqrt(a * a + b * b)); return y - b / l * out, z + a / l * out
def hewn(g, amp, f, seed):
    # Sawn and planed by hand: long shallow waves along the grain.
    f = np.asarray(f) * .34; p = g.points(); m = abs(g.g) < .022; q = p[m]; g.g[m] += amp * (fbm(q * f, 2, seed) * .9 + .9 * np.clip(fbm(q * f * .6, 2, seed + 1), -.1, 1)); return g
ROWS = [(.1175, .0925), (.3100, .0935), (.5030, .0930)]; T = .045           # the three boards of every side, middle and half height; between them the joints have opened by a hair
STAVES = 9; GATE = [(.445, -.245), (.445, .235)]                            # where the floor has been broken for the legs
def board(c, l, wide, w, t): return outward(*swept([(*(c + l * x), w, t) for x in np.linspace(-1, 1, 8)], 16, tuple(wide), shape=sq))
def endboard(s, y, w):
    # An end board of the lid: its top is cut to the round.
    ys = np.linspace(y + w, y - w, 6); P = np.array([(y - w, 0.), (y + w, 0.)] + [(q, np.interp(q, PROF[:, 0] * .965, PROF[:, 1] - .014)) for q in ys]); m = P.mean(0); inn = m + (P - m) * (1 - .006 / np.maximum(np.abs(P - m), .03)); x = s * (W / 2 - .032); n = len(P)
    v = np.array([(x + s * d, a, Z(.60) + b) for Q, d in ((inn, -.0195), (P, -.0135), (P, .0135), (inn, .0195)) for a, b in Q] + [(x - s * .0195, m[0], Z(.60) + m[1]), (x + s * .0195, m[0], Z(.60) + m[1])]); f = []
    for k in range(n):
        j = (k + 1) % n; f += [(4 * n, j, k), (4 * n + 1, 3 * n + k, 3 * n + j)] + [t for g in range(3) for t in ((g * n + k, g * n + j, g * n + n + j), (g * n + k, g * n + n + j, g * n + n + k))]
    f = np.array(f, np.int32); return outward(v.astype(np.float32), f)
def timber(step):
    r = np.random.default_rng(4); out = []; a = Sculpt(.0006); b = Sculpt(.0006); fl = Sculpt(.0006); walls, ends = [], []; j = lambda k=.003: r.uniform(-k, k); crack = lambda s, p, d, l, w, wide: s.limb(None, [(*p, w * 1.6), (*(p + d * l * .5 + j() * V(0, 0, 1)), w * 1.2), (*(p + d * l), .0005)], .001, wide=wide, op=1)
    for z, h in ROWS:
        for s in (-1, 1):
            p, q = V(0, s * (D / 2 - T / 2) + j(), Z(z) + j(.0015)), V(s * (W / 2 - T / 2) + j(), 0, Z(z) + j(.0015)); a.box('Body', p, (W / 2 - .012, T / 2, h), .008); b.box('Body', q, (T / 2, D / 2 - .045, h), .008)
            walls.append(board(p, V(W / 2 - .012, 0, 0), (0, 0, 1), h, T / 2)); ends.append(board(q, V(0, D / 2 - .045, 0), (0, 0, 1), h, T / 2))
    for k in range(4): fl.box('Body', (0, -.27 + k * .18, Z(.045)), (W / 2 - .045, .086, .017), .006)
    # Under it the boards are broken outward, from the inside.
    for s in (-1, 1):
        for x, y in GATE:
            fl.ball(None, (s * x, y, Z(.045)), (.098, .098, .09), .002, op=1)
            for k in range(9): t = 2 * pi * k / 9 + r.uniform(-.2, .2); c = V(s * x + cos(t) * .088, y + sin(t) * .088, Z(.045)); fl.limb(None, [(*c, .016, .05), (*(c + V(cos(t) * r.uniform(.03, .10), sin(t) * .015, 0)), .001, .05)], .001, op=1)
    # Seasoning: splits that run in from the ends and stop, the rim worn down where hands have lifted things over it, corners knocked round.
    for s, k, x, dz, l in ((-1, 0, -.548, .02, .20), (-1, 0, .548, -.03, .11), (-1, 1, .548, .035, .23), (-1, 2, -.548, -.02, .13), (-1, 2, .548, .01, .09), (1, 0, -.548, .0, .16), (1, 1, .548, -.02, .20), (1, 2, -.548, .03, .22), (1, 1, -.548, .04, .10)): crack(a, V(x, s * D / 2, Z(ROWS[k][0] + dz)), V(-np.sign(x), 0, 0), l, .0030, (0, 0, 1))
    for s, k, y, dz, l in ((-1, 0, -.33, .02, .14), (-1, 1, .33, -.02, .20), (-1, 2, -.33, -.03, .10), (1, 0, .33, .03, .17), (1, 1, -.33, .0, .12), (1, 2, .33, -.01, .20)): crack(b, V(s * W / 2, y, Z(ROWS[k][0] + dz)), V(0, -np.sign(y), 0), l, .0030, (0, 0, 1))
    a.limb(None, [(-.24, -.40, Z(.622), .022, .06), (-.02, -.40, Z(.6155), .024, .06), (.20, -.40, Z(.622), .022, .06)], .012, op=1)
    for x, z, q in ((.565, .05, .026), (-.57, .03, .020), (-.40, .035, .016), (.12, .03, .018), (.36, .30, .012), (-.47, .37, .010)): a.ball(None, (x, -.392, Z(z)), (q * 1.7, .016, q), .004, op=1)
    skin = lambda g, *k: biggest(*hewn(g.field(step), *k).mesh(), .02)
    # Flat boards are laid by hand with clean edges, the wear is in their skin; only the broken floor is thinned from the carving.
    out += [raised(Piece('planks', *joined(*walls), MAT['plank'], 'Body', fine=skin(a, .0022, (5, 55, 60), 3), dense=1.), False), raised(Piece('ends', *joined(*ends), MAT['end'], 'Body', fine=skin(b, .0022, (55, 5, 60), 5), dense=1.), False), raised(spare(Piece.of('floor', hewn(fl.field(step), .0022, (5, 55, 60), 3), MAT['plank'], 1200, 'Body', dense=.6), 1300), False)]
    c = Sculpt(.0006); e = Sculpt(.0006); n = STAVES; clean = []
    for i in range(n):
        u0, u1 = i / n + .0022, (i + 1) / n - .0022; p0, p1 = over(u0, -.018), over(u1, -.018); c0 = V(j(), (p0[0] + p1[0]) / 2, Z(.60) + (p0[1] + p1[1]) / 2); d = V(0, p1[0] - p0[0], p1[1] - p0[1]); l = np.linalg.norm(d); d = d / l; c.box('Lid', c0, (W / 2 - .012, l / 2, .0175), .007, axes=(V(1, 0, 0), d, np.cross(V(1, 0, 0), d))); clean.append(board(c0, V(W / 2 - .012, 0, 0), d, l / 2, .0175))
    for s in (-1, 1): [e.box('Lid', (s * (W / 2 - .032), y, Z(.60 + h / 2)), (.0195, .0935, h / 2), .007) for y, h in ((-.285, .232), (-.095, .287), (.095, .287), (.285, .232))]
    for u, x, l in ((.05, -.548, .18), (.20, .548, -.24), (.33, -.548, .12), (.45, .548, -.15), (.58, -.548, .27), (.72, .548, -.12), (.86, -.548, .16)): y, z = over(u); c.limb(None, [(x, y, Z(.6) + z, .0050), (x + l * .5, y + j(), Z(.6) + z, .0038), (x + l, y, Z(.6) + z, .0005)], .001, wide=(0, 1, 0), op=1)
    y, z = over(.36); c.ball(None, (-.12, y, Z(.6) + z + .006), (.075, .030, .013), .005, op=1); y, z = over(.55); c.ball(None, (.45, y, Z(.6) + z + .004), (.05, .022, .012), .004, op=1)          # knocks from above
    out.append(raised(Piece('staves', *joined(*clean), MAT['stave'], 'Lid', fine=skin(c, .0022, (5, 55, 60), 7), dense=1.), True))
    out.append(raised(Piece('lidends', *joined(*(endboard(q, y, .0935) for q in (-1, 1) for y in (-.285, -.095, .095, .285))), MAT['lidend'], 'Lid', fine=under(skin(e, .002, (60, 60, 6), 9)), dense=1.), True)); return out
def under(m):
    # The end boards are cut to the round of the lid, or their corners would stand through the staves.
    v = np.array(m[0]); top = Z(.6) + np.interp(v[:, 1], PROF[:, 0] * .965, PROF[:, 1] - .014); v[:, 2] = np.minimum(v[:, 2], np.where(v[:, 2] > Z(.72), top, 9)); return v, m[1]
def spare(p, faces):
    # Boards are flat: a second thinning, past what the first allows.
    import fast_simplification
    v, f = fast_simplification.simplify(p.v, p.f, max(0., 1 - faces / len(p.f)), agg=2.5); p.v, p.f = np.asarray(v, np.float32), np.asarray(f, np.int32); p.n = p.hn[cKDTree(p.hv).query(p.v)[1]]; return p
def nail(p, n, r, k): h = r * k.uniform(.5, .8); r = r * k.uniform(.92, 1.10); return lathe([(r, -h * .3), (r * .92, h * .5), (0, h)] if r < .0085 else [(r, -h * .4), (r * .90, h * .55), (r * .45, h * .95), (0, h)], np.asarray(p, float), unit(V(*n) + k.normal(0, .06, 3)), 6)
def iron():
    a, l, br, bl = [], [], [], []; r = np.random.default_rng(6); F = D / 2
    for h, w in ((.047, .026), (.575, .0265)):
        for s in (-1, 1): a.append(band([(x, s * (F + .004), Z(h)) for x in np.linspace(-.592, .592, 9)], .0095, w, (0, 1, 0))); a.append(band([(s * (W / 2 + .004), y, Z(h)) for y in np.linspace(-.376, .376, 7)], .0095, w, (1, 0, 0)))
    for s in (-1, 1):
        for c in (-1, 1):
            a.append(band([(s * (W / 2 - .020), c * (F - .020), Z(h)) for h in np.linspace(.012, .570, 9)], .0325, .0325)); a.append(band([(s * .30, c * (F + .005), Z(h)) for h in np.linspace(.060, .562, 9)], .0365, .0080)); a.append(swept([(s * .520, c * .325, Z(.045), .050), (s * .520, c * .325, Z(.018), .050), (s * .520, c * .325, Z(-.001), .044)], 8, n=4, shape=sq))
            for h in (.12, .31, .5): br += [nail((s * (W / 2 - .026), c * (F + .0125), Z(h)), (0, c, 0), .0125, r), nail((s * .30, c * (F + .014), Z(h)), (0, c, 0), .0125, r), nail((s * (W / 2 + .0125), c * (F - .026), Z(h)), (s, 0, 0), .0125, r)]
            for z, h in ROWS: br += [nail((s * (.30 + g * .19), c * (F + .0015), Z(z + e * h * .55)), (0, c, 0), .0075, r) for g in (1, -.55) for e in (-1, 1)]
            br += [nail((s * x, c * (F + .013), Z(h)), (0, c, 0), .010, r) for h in (.047, .575) for x in (.10, .43)] + [nail((s * (W / 2 + .013), c * .17, Z(h)), (s, 0, 0), .010, r) for h in (.047, .575)]
        x = s * (W / 2 + .008)
        for y in (-.13, .13): a.append(band([(x, y, Z(.362)), (x + s * .004, y, Z(.40)), (x, y, Z(.438))], .024, .012, (0, 1, 0))); br += [nail((x + s * .012, y, Z(h)), (s, 0, 0), .0065, r) for h in (.372, .428)]; a.append(swept([(x + s * .004, y, Z(.408), .008), (x + s * .026, y, Z(.408), .008), (x + s * .032, y, Z(.394), .008), (x + s * .022, y, Z(.382), .008), (x + s * .004, y, Z(.382), .008)], 6, (0, 1, 0), 11))
        a.append(swept([(x + s * .020, -.142, Z(.396), .0085), (x + s * .022, -.118, Z(.394), .0095), (x + s * .034, -.112, Z(.345), .0105), (x + s * .036, -.085, Z(.306), .0115), (x + s * .036, 0, Z(.299), .0135), (x + s * .036, .085, Z(.306), .0115), (x + s * .034, .112, Z(.345), .0105), (x + s * .022, .118, Z(.394), .0095), (x + s * .020, .142, Z(.396), .0085)], 7, n=19))
        for x, w in ((s * (W / 2 - .030), .0385), (s * .30, .0365)):
            l.append(band([(x, over(u, .006)[0], Z(.6) + over(u, .006)[1]) for u in np.linspace(.02, .985, 27)], w, .0080, n=24))
            for u in (.055, .22, .36, .5, .64, .78, .95): y, z = over(u, .0190); y1, z1 = over(u, .035); bl.append(nail((x, y, Z(.6) + z), (0, y1 - y, z1 - z), .0125, r))
        l.append(band([(s * (W / 2 + .003), y, Z(.6255)) for y in np.linspace(-.374, .376, 11)], .0095, .0235, (1, 0, 0)))
        # The hinges: five knuckles on one pin, three on the box and two on the lid, and a strap of each running out under the bands.
        for k in range(5): (l if k % 2 else a).append(lathe([(.0125, -.0125), (.0145, -.0100), (.0145, .0100), (.0125, .0125)], (s * .30 + (k - 2) * .0262, .391, Z(.600)), (1, 0, 0), 10))
        a.append(lathe([(0, -.074), (.0095, -.071), (.0095, -.064), (.005, -.062), (.005, .062), (.0095, .064), (.0095, .071), (0, .074)], (s * .30, .391, Z(.600)), (1, 0, 0), 8)); a.append(band([(s * .30, .394, Z(.585)), (s * .30, .397, Z(.50)), (s * .30, .397, Z(.44))], .046, .006)); l.append(band([(s * .30, .394, Z(.615)), (s * .30, .397, Z(.69)), (s * .30, .397, Z(.735))], .046, .006))
    l.append(band([(x, -F - .004, Z(.6255)) for x in np.linspace(-.59, .59, 17)], .0095, .0235, (0, 1, 0))); l.append(band([(x, F + .003, Z(.6255)) for x in np.linspace(-.59, .59, 17)], .0085, .0215, (0, 1, 0)))
    P = lambda n, m, mat, b, lid, **k: raised(Piece(n, *joined(*m), MAT[mat], b, **k), lid)
    # The lock: a box lock on an iron plate, its hasp hanging down over the staple. An honest keyhole.
    s = Sculpt(.002); s.box('Lid', (0, -.392, Z(.690)), (.100, .010, .082), .004); s.box('Lid', (0, -.406, Z(.695)), (.070, .012, .057), .005); s.ring('Lid', (0, -.417, Z(.700)), .021, .0045, (0, 1, 0), .002); s.ball(None, (0, -.420, Z(.706)), (.0085, .02, .0085), .001, op=1); s.box(None, (0, -.420, Z(.690)), (.0042, .02, .016), .001, op=1)
    s.box('Lid', (0, -.404, Z(.606)), (.030, .0075, .058), .004); s.box(None, (0, -.404, Z(.572)), (.0085, .03, .017), .003, op=1); [s.ball('Lid', (x, -.402, Z(z)), (.0095, .007, .0095), .001) for x in (-.084, .084) for z in (.624, .756)]; q = raised(Piece.of('lock', s.field(.0026), MAT['lock'], 1050, 'Lid', dense=1.5), True)
    a.append(swept([(0, -.386, Z(.586), .0055), (0, -.418, Z(.584), .0055), (0, -.424, Z(.572), .0055), (0, -.418, Z(.560), .0055), (0, -.386, Z(.558), .0055)], 6, (1, 0, 0), 11))
    return [P('frame', a, 'iron', 'Body', False), P('bands', l, 'iron', 'Lid', True), P('rivets', br, 'nails', 'Body', False), P('rivets', bl, 'nails', 'Lid', True), q]
# ---- What lives in it -----------------------------------------------------------------------------------------------------------------
EYES = ((-.238, .050, 1), (.236, .045, 1), (.331, .024, 2))                 # across, how big: two that judge how far you are, and a young one coming in beside the right
LOWA = np.array([(0, -.300), (.14, -.301), (.28, -.299), (.40, -.286), (.458, -.236), (.474, -.14), (.476, -.02), (.470, .10), (.455, .20)]); UPA = np.array([(0, -.317), (.14, -.318), (.28, -.316), (.405, -.302), (.462, -.250), (.476, -.15), (.478, -.02), (.472, .10), (.456, .20)])
def arch(A):
    # The line the teeth stand on, by how far along it from the middle; and which way is out of the mouth.
    c = curve(A, 80); c[:, :2] = c[:, :2]; L = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(c, axis=0), axis=1))]); L = L
    def f(t):
        g = np.sign(t) or 1; t = abs(t); p = V(np.interp(t, L, c[:, 0]), np.interp(t, L, c[:, 1])); q = V(np.interp(t + .01, L, c[:, 0]), np.interp(t + .01, L, c[:, 1])); d = unit(q - p) if t < L[-1] - .01 else V(0, 1); return V(p[0] * g, p[1]), V(d[1] * g, -d[0])
    return f, L[-1]
def grown(lid):
    # One row of teeth, each with its own place and its own work: small ones to hold in front, long ones to go in, blades along the sides to cut.
    # Behind it, half out of the gum, the ones that will replace them. -> (at, way, long, thick, flat, along the gum)
    r = np.random.default_rng(31 + lid); f, L = arch(UPA if lid else LOWA); o = []; e = .632 if lid else .600; d = -1 if lid else 1; t = .020 if lid else 0.
    S = ([(.0125, .062), (.0130, .070), (.0135, .078), (.0215, .172), None, None, (.0195, .148), (.0150, .095), (.0165, .090), (.0165, .084), (.0155, .076), (.0150, .066), (.0135, .054), (.0120, .042)] if lid else
         [(.0125, .058), (.0130, .064), (.0135, .070), (.0140, .074), (.0165, .092), (.0225, .160), (.0180, .120), (.0155, .086), (.0165, .086), (.0165, .080), (.0160, .072), (.0150, .062), (.0135, .050), (.0120, .040)])
    for g in (1, -1):
        t = .018 if lid else (.0 if g > 0 else .030)
        for i, q in enumerate(S):
            if q is None: t += .066; continue
            w, l = q; t += w * 1.22
            if t > L - .01: break
            p, n = f(g * t); t += w * 1.22; k = (g > 0, i); lost = k in (((True, 8), (False, 10)) if lid else ((True, 2), (False, 9))); broke = k == ((False, 3) if lid else (True, 6)); j = r.uniform(-.05, .05, 2); side = smooth(abs(p[0]), .40, .46)
            if lost: o.append((V(p[0], p[1], e), None, 0, w, 1, 0)); continue
            o.append((V(p[0], p[1], e), unit(V(-n[0] * .16 + j[0], -n[1] * (.16 if not lid else .06) + j[1], d)), l * r.uniform(.93, 1.07) * (.45 if broke else 1), w, lerp(.86, .52, side), g))
    for g in (1, -1):
        for i in range(5):
            t = .035 + i * .062 + r.uniform(-.008, .008); p, n = f(g * t)
            if lid and .17 < abs(p[0]) < .37: continue
            q = p - n * r.uniform(.050, .058); o.append((V(q[0], q[1], e - d * .010), unit(V(-n[0] * .5, -n[1] * .55, d)), r.uniform(.028, .052), .0100, .8, g))
    return o
LOWER, UPPER = grown(0), grown(1)
def gums(s, bone, A, h, up_, row):
    # Lip, the groove behind it, the gum, and in it a socket for every tooth, with a cuff drawn up round its neck.
    f, L = arch(A); T = np.linspace(-L, L, 41); P = [f(t) for t in T]; s.limb(bone, [(*p, Z(h + .004 * sin(i * 1.3)), .036 + .003 * sin(i * 2.1), .040) for i, (p, _) in enumerate(P)], .018, wide=(0, 0, 1), n=70); s.limb(bone, [(*(p + n * (.030 if abs(p[0]) < .43 else .042)), Z(h - up_ * .012), .017, .022) for p, n in P], .010, wide=(0, 0, 1), n=70)
    s.line([(*(p + n * .022), Z(h + up_ * .020)) for p, n in P], .011, .009, sym=False, n=60); s.line([(*(p - n * .036), Z(h - up_ * .006)) for p, n in P], .014, .0045, sym=False, n=60)
    for p, d, l, w, fl, g in row:
        q = V(p[0], p[1], Z(p[2]))
        if d is None: s.ball(bone, q - V(0, 0, up_ * w * .3), w * 1.7, .010); s.ball(None, q + V(0, 0, up_ * w * 1.2), w * 1.05, .006, op=1); continue
        s.ball(bone, q - d * w * .5, (w * 1.62, w * 1.62, w * 1.7), .010); s.ring(bone, q + d * w * .85, w * 1.08, w * .34, d, .006)
def lining():
    s = Sculpt(.02); s.box('Body', (0, 0, Z(.300)), (.533, .333, .262), .05); s.ball(None, (0, -.03, Z(.70)), (.430, .245, .355), .05, op=1); gums(s, 'Body', LOWA, .578, 1, LOWER)
    # Room for the eyes when it is shut.
    for x, q, _ in EYES: s.ball(None, (x, LID[0] + .012, Z(LID[1] + .010)), q * 1.02, .012, op=1)
    # The floor of the mouth: two ropes of muscle that pull the tongue forward, a bridle between them, folds on either side; behind it, the way down.
    s.limb('Body', [(.075, -.235, Z(.53), .040), (.085, -.12, Z(.415), .052), (.060, .03, Z(.385), .060)], .025, sym=True); s.limb('Body', [(0, -.225, Z(.52), .012, .03), (0, -.13, Z(.45), .010, .05), (0, -.03, Z(.44), .012, .04)], .014)
    for i in range(3): s.limb('Body', [(.17 + i * .085, -.20 + i * .02, Z(.50 + i * .012), .020), (.19 + i * .085, -.06, Z(.430 + i * .030), .024), (.16 + i * .075, .12, Z(.44 + i * .032), .026)], .020, sym=True)
    s.limb('Body', [(.30, .24, Z(.56), .050), (.20, .22, Z(.49), .060), (.10, .16, Z(.44), .060)], .035, sym=True); s.limb(None, [(0, .20, Z(.575), .085, .060), (0, .24, Z(.46), .070, .055), (0, .25, Z(.30), .055, .045)], .030, op=1); s.ring('Body', (0, .215, Z(.525)), .088, .017, (0, -.45, 1), .014)
    for i in range(9): t = pi * (i / 8 - .5) * 1.6; s.line([V(sin(t) * .085, .215 + .07 * cos(t) - .02, Z(.54)), V(sin(t) * .15, .215 + .10 * cos(t) - .05, Z(.57))], .008, .007, sym=False)
    # It hangs a little through the floor, where that is broken.
    for x, y in GATE: s.ball('Body', (x, y, Z(.040)), (.110, .105, .060), .02, sym=True)
    return s
def palate():
    s = Sculpt(.02); s.box('Lid', (0, 0, Z(.707)), (.525, .330, .098), .04); s.limb('Lid', [(-.50, 0, Z(.79), .27, .055), (.50, 0, Z(.79), .27, .055)], .04, wide=(0, 1, 0)); s.ball(None, (0, -.005, Z(.585)), (.420, .240, .185), .045, op=1); gums(s, 'Lid', UPA, .652, -1, UPPER)
    for j in range(7): y = -.185 + j * .055; s.limb('Lid', [(.004, y - .022, Z(.766), .010), (.15, y - .008, Z(.762), .0135), (.31, y + .03, Z(.720), .007)], .012, sym=True, n=12)
    s.line([(0, -.24, Z(.71)), (0, -.05, Z(.775)), (0, .20, Z(.73))], .012, .010, sym=False)
    y0, h0 = LID
    for x, q, k in EYES:
        # A pit between two long teeth, right under the edge of the lid; a brow of gristle over it, a soft bag below.
        c = V(x, y0, Z(h0)); s.ball('Lid', c + V(0, .018, .012), (q * 1.55, q * 1.25, q * 1.35), .022); s.ball(None, c, q * 1.13, .004, op=1); s.limb(None, [(*(c + V(0, -.01, -.012)), q * 1.05), (*(c + V(0, -.07, -.035)), q * 1.10)], .008, op=1)
        s.limb('Lid', [(*(c + V(-q * 1.35, .004, q * .30)), q * .20), (*(c + V(-q * .7, -q * .55, q * .92)), q * .30), (*(c + V(q * .1, -q * .70, q * 1.10)), q * .34), (*(c + V(q * .8, -q * .5, q * .88)), q * .28), (*(c + V(q * 1.35, .004, q * .30)), q * .20)], .010, n=16)
        s.limb('Lid', [(*(c + V(-q * 1.3, .006, -q * .2)), q * .20), (*(c + V(0, q * .30, -q * 1.18)), q * .26), (*(c + V(q * 1.3, .006, -q * .2)), q * .20)], .010, n=12); [s.line([c + V(a * q, q * .55, -q * 1.25), c + V(a * q * 1.35, q * 1.2, -q * 1.35), c + V(a * q * 1.5, q * 2.0, -q * 1.1)], .006, .005, sym=False) for a in (-.8, -.25, .3, .8)]
    return s
def eyes():
    out = []; y0, h0 = LID; caps = {'BlinkU': [], 'BlinkD': []}
    for x, q, k in EYES:
        c = V(x, y0, Z(h0)); out.append(raised(Piece('eye', *orb(c, unit(LOOK(x)), q, 20 if k == 1 else 14, 13 if k == 1 else 9), MAT[f'eye{k}'], 'Lid', dense=1.8), True)); a = lambda t, e: tuple(c + q * 1.085 * V(sin(t), -cos(t) * cos(e), cos(t) * sin(e)))
        for g, b, first in ((1, 'BlinkU', 6), (-1, 'BlinkD', 56)):
            e = Sculpt(.004)
            for i in range(6 if g > 0 else 4): w = radians(first + i * 17) * g; e.limb(b, [(*a(t, w), q * (.150 if i == 0 else .125)) for t in np.linspace(-1.32, 1.32, 9)], q * .07, n=14)
            caps[b].append(raised(Piece.of('eyelid', e.field(max(.0017, q * .042)), MAT['lidskin'], 230 if k == 1 else 110, b, dense=1.4), True))
    return out + caps['BlinkU'] + caps['BlinkD']
LOOK = lambda x: V(-x * .25, -1, -.42)
def teeth(lid):
    m = []; r = np.random.default_rng(3 + lid); bone = 'Lid' if lid else 'Body'
    for p, d, l, w, fl, g in (UPPER if lid else LOWER):
        if d is None: continue
        q = V(p[0], p[1], Z(p[2])); inn = unit(V(-p[0] * (abs(p[0]) > .42), .6 if p[1] < -.2 else 0, 0) + 1e-6); a = np.linspace(0, 1, 7 if l > .1 else 5); side = V(0, 1, 0) if abs(p[0]) > .44 else V(1, 0, 0)
        pts = [(*(q - d * w * 1.3), w * .86), (*(q + d * w * .3), w * .98)] + [(*(q + d * l * u + inn * l * .16 * u * u), max(.0009, w * (1.02 - .22 * u - .78 * u ** 2.2))) for u in a[1:]]; m.append(swept([(*x[:3], x[3], x[3] * fl) for x in pts], 7 if w > .012 else 5, side))
    return raised(Piece('teeth', *joined(*m), MAT['tooth'], bone, dense=1.2), bool(lid))
def lick():
    # The tongue: a root as thick as an arm, a bundle down either side of a furrow, narrow behind the tip, and a barb of horn that has grown out of it.
    s = Sculpt(.012); q = [(*TO[0], .112, .086), (*TO[1], .104, .066), (*TO[2], .096, .054), (*TO[3], .082, .046), (*TO[4], .066, .039), (*TO[5], .049, .032), (*(TO[6] + (0, .03, .012)), .026, .020)]; C_ = curve(np.array(q), 25)
    nrm = lambda i: unit(np.cross(V(1, 0, 0), V(*C_[min(24, i + 1)][:3]) - V(*C_[max(0, i - 1)][:3]))) * -1; g = np.sign(nrm(8)[2]); tp = lambda i, a, b: V(*C_[i][:3]) + V(a * C_[i][3], 0, 0) + b * C_[i][4] * nrm(i) * g
    for i in range(6):
        s.limb(f'Tongue{i + 1}', [tuple(x) for x in C_[i * 4:i * 4 + 5]], .012, n=5)
        for a in (-.50, .50): s.limb(f'Tongue{i + 1}', [(*tp(j, a, .38), C_[j][3] * .46, C_[j][4] * .72) for j in range(i * 4, i * 4 + 5)], .012, n=5)
        s.limb(f'Tongue{i + 1}', [(*tp(j, 0, -.42), C_[j][3] * .50, C_[j][4] * .70) for j in range(i * 4, i * 4 + 5)], .016, n=5)
    s.line([tp(i, 0, 1.0) for i in range(1, 24, 2)], .010, .010, sym=False)
    for i in range(1, 23):
        k = .6 + .4 * sin(i * 2.4); s.line([tp(i, -.92, .1), tp(i, -.6, -.75), tp(i, 0, -1.10), tp(i, .6, -.75), tp(i, .92, .1)], .007, .0045 * k, sym=False, n=11)          # where it folds when it is drawn in
        if i % 2: s.line([tp(i, -.95, .3), tp(i, -.5, 1.08), tp(i, -.1, .95)], .007, .0028, sym=False, n=7); s.line([tp(i, .95, .3), tp(i, .5, 1.08), tp(i, .1, .95)], .007, .0028, sym=False, n=7)
    e = unit(TO[6] - TO[5]); t = TO[6] - e * .012; s.ball('Tongue6', t - e * .014, (.029, .030, .024), .010); out = [Piece.of('tongue', s.field(.0042), MAT['tongue'], 3300, s, dense=1.3)]
    pap = {}; r = np.random.default_rng(2)
    for i in range(3, 21):
        for x in (-.62, -.30, .30, .62): x = x + r.uniform(-.07, .07); p, nn = s.on([tp(i, x, 1.1) + V(0, r.uniform(-.012, .012), 0)], 6); dd = unit(nn[0] * .7 + V(0, .9, 0)); ll = r.uniform(.010, .016) * (1.2 - .5 * abs(x)); pap.setdefault(f'Tongue{min(6, i // 4 + 1)}', []).append(swept([(*(p[0] - dd * .003), .0050), (*(p[0] + dd * ll * .5), .0032), (*(p[0] + dd * ll + (0, .003, 0)), .0004)], 3))
    out += [Piece('papillae', *joined(*m), MAT['horn'], b, dense=.8) for b, m in pap.items()]; q = [(*(t - e * .018), .0150, .0130), (*(t + e * .012), .0140, .0125), (*(t + e * .050 + V(0, 0, .004)), .0095, .0085), (*(t + e * .086 + V(0, .004, .020)), .0045, .0042), (*(t + e * .100 + V(0, .012, .040)), .0006, .0006)]
    return out + [Piece('barb', *swept(q, 9, n=16), MAT['horn'], 'TongueTip', dense=1.4)]
def shared(a, b, one='Body', two='Lid'): a, b = np.asarray(a, float), np.asarray(b, float); d = b - a; return lambda v: (lambda u: {one: 1 - u, two: u})(np.clip(((np.atleast_2d(v) - a) @ d) / (d @ d), 0, 1))
def cheeks():
    # The jaw hangs in the coffer's hinges, but this is what shuts it: on either side a fan of muscle from the lower gum to the upper, a skin over it, torn in front.
    out = []; r = np.random.default_rng(9); lo = lambda s, y, i=0.: V(s * (.486 - i), y, Z(.585)); hi = lambda s, y, i=0.: up(V(s * (.482 - i), y, Z(.640)))
    for s in (1, -1):
        rows = []; n = 8
        for i, y in enumerate(np.linspace(.325, .02 if s > 0 else -.03, 9)):
            a, b = lo(s, y), hi(s, y - .012); sag = V(-s * .045, .09, 0) * (i / 8) * (1 + .3 * sin(i * 2.2 + s)); rows.append([lerp(a, b, u) + sag * sin(pi * u) + V(s * .006 * sin(u * 9 + i), 0, 0) for u in np.linspace(0, 1, n)])
        P = np.array(rows); T = np.full((9, n), .008); T[:, 0] = T[:, -1] = .022; T[-1] = .011; u = np.tile(np.linspace(0, 1, n), 9); m = orient(sheet(P, T)); uu = np.concatenate([u, u]); q = cKDTree(m[0]); f = lambda v, q=q, uu=uu: (lambda k: {'Body': 1 - k, 'Lid': k})(uu[q.query(v)[1]]); out.append(Piece('cheek', *m, MAT['gum'], f, dense=.9))
        for y, w in ((.255, .026), (.195, .028), (.135, .024), (.085, .018)): a, b = lo(s, y, .020), hi(s, y + .012, .018); out.append(Piece('masseter', *swept([(*(lerp(a, b, u) + V(-s * .012, 0, 0) * sin(pi * u)), w * (.62 + .45 * sin(pi * u) - .1 * u), w * (.50 + .30 * sin(pi * u))) for u in np.linspace(-.12, 1.12, 9)], 7, (0, 1, 0)), MAT['meat'], shared(a, b), dense=.9))
        # Spit: three threads that have not let go yet.
        for y, i in ((-.075, 0), (-.150, .012), (-.262, .03)) if s > 0 else ((-.10, 0), (-.215, .02)):
            a, b = lo(s, y, i) + V(0, 0, .02), hi(s, y + r.uniform(-.03, .02), i) - V(0, 0, .02); g = V(0, r.uniform(.0, .03), 0); w = r.uniform(.0030, .0045); out.append(Piece('spit', *swept([(*(lerp(a, b, u) + g * sin(pi * u)), w * (2.6 - 2.3 * sin(pi * u) ** .5)) for u in np.linspace(0, 1, 9)], 5), MAT['spit'], shared(a, b), dense=.6))
        # The bones of the hinge show at the corner: the arm of the lower jaw, and what it turns against.
        j = Sculpt(.008).limb('Body', [(s * .488, .06, Z(.572), .018, .026), (s * .497, .19, Z(.585), .016, .026), (s * .503, .300, Z(.592), .017, .024)], .008, wide=(1, 0, 0)).ball('Body', (s * .500, .330, Z(.598)), (.026, .021, .021), .010); out.append(raised(Piece.of('jawbone', j.field(.0035), MAT['bone'], 260, 'Body'), False))
        j = Sculpt(.008).limb('Lid', [(s * .488, .09, Z(.668), .016, .022), (s * .497, .20, Z(.655), .015, .022), (s * .503, .295, Z(.640), .016, .020)], .008, wide=(1, 0, 0)).ball('Lid', (s * .500, .322, Z(.638)), (.028, .024, .014), .010); out.append(raised(Piece.of('jawbone', j.field(.0035), MAT['bone'], 240, 'Lid'), True))
    return out
def back():
    # Behind, along the hinges, gum runs up into gum: nothing of the room behind it can be seen.
    X = np.linspace(-.500, .500, 17); n = 6; rows = []
    for i, x in enumerate(X): a, b = V(x, .305, Z(.560)), up(V(x, .300, Z(.690))); rows.append([lerp(a, b, u) + V(0, -.035 * sin(pi * u) * (1 + .4 * sin(i * 1.9)), .010 * sin(i * 2.3) * sin(pi * u)) for u in np.linspace(0, 1, n)])
    P = np.array(rows); T = np.full((17, n), .010); T[:, 0] = T[:, -1] = .020; u = np.tile(np.linspace(0, 1, n), 17); m = orient(sheet(P, T)); uu = np.concatenate([u, u]); q = cKDTree(m[0]); return [Piece('cheek', *m, MAT['maw'], lambda v: (lambda k: {'Body': 1 - k, 'Lid': k})(uu[q.query(v)[1]]), dense=.9)]
def roots():
    # Where it holds the box from outside: flesh laid over the rim, dividing, and going in again between the boards.
    s = Sculpt(.010); r = np.random.default_rng(5); seam = (.4065, .2135)
    def claw(b, at, n, t, wide, ends):
        at, n, t = V(*at), V(*n), V(*t); P = lambda u, h, o: at + t * u + n * o + V(0, 0, Z(h)); s.limb(b, [(*P(0, .588, -.062), wide * .9, .020), (*P(0, .612, -.028), wide * .85, .014), (*P(0, .612, .010), wide * .72, .010), (*P(0, .585, .024), wide * .60, .009), (*P(0, .540, .016), wide * .50, .007)], .010, wide=t, n=16); s.limb(b, [(*P(-wide * 2.1, .606, -.018), .004), (*P(-wide * 1.2, .609, -.006), .010, .014), (*P(0, .609, .004), .014, .018), (*P(wide * 1.3, .609, -.006), .010, .014), (*P(wide * 2.4, .606, -.020), .004)], .016, wide=(0, 0, 1), n=18)
        for u, v, k, w in ends: h = seam[k]; s.limb(b, [(*P(u * .4, .570, .022), w * 1.7, .008), (*P(u, .525, .012), w * 1.35, .0075), (*P(lerp(u, v, .55), lerp(.525, h, .5), .0105), w * .85, .0068), (*P(v * .97, h + .022, .0090), w * .62, .0055), (*P(v, h + .002, .002), w * .45, .006), (*P(v * 1.05, h - .003, -.016), w * .5, .006)], .013, wide=t, n=22); g = 1 if k else -1; s.limb(b, [(*P(lerp(u, v, .4), lerp(.525, h, .38), .0118), w * .7, .0065), (*P(lerp(u, v, .7) + g * .022, lerp(.525, h, .62), .0120), w * .52, .0058), (*P(v + g * .032, lerp(.525, h, .86), .0112), w * .32, .0042)], .007, wide=t, n=10)
    F, S = -D / 2, W / 2
    claw('StringF', (-.440, F, 0), (0, -1, 0), (1, 0, 0), .070, ((-.030, -.052, 0, .012), (.012, .004, 1, .0135), (.045, .092, 0, .011))); claw('StringF', (.165, F, 0), (0, -1, 0), (1, 0, 0), .046, ((-.022, -.050, 0, .0105), (.020, .038, 0, .0115))); claw('StringF', (.455, F, 0), (0, -1, 0), (1, 0, 0), .050, ((-.025, -.040, 1, .0115), (.020, .048, 0, .0100)))
    claw('StringL', (S, -.205, 0), (1, 0, 0), (0, 1, 0), .056, ((-.026, -.050, 0, .0105), (.012, .010, 1, .0125), (.035, .060, 0, .010))); claw('StringL', (S, .245, 0), (1, 0, 0), (0, 1, 0), .036, ((-.012, -.030, 0, .010), (.014, .026, 0, .009)))
    claw('StringR', (-S, -.235, 0), (-1, 0, 0), (0, 1, 0), .046, ((-.020, -.036, 0, .0105), (.020, .040, 0, .0115))); claw('StringR', (-S, .215, 0), (-1, 0, 0), (0, 1, 0), .050, ((-.022, -.045, 1, .0115), (.022, .045, 0, .0105))); return s
# ---- What carries it ------------------------------------------------------------------------------------------------------------------
def thigh(i):
    # A thigh bone bent like a bow, so that it can come down through the floor and up again outside the wall.
    h, k = HIP[i], KNEE[i]; g = -1 if i == 0 else 1; return [V(*h), V(.440, h[1] + g * .030, .272), V(.545, h[1] + g * .075, .240), V(.640, h[1] + g * .118, .268), V(.735, h[1] + g * .160, .380), V(*(k - V(.010, 0, .018)))]
def toes(i):
    a = ANK[i]; f = unit(V(.22, -1, 0) if i == 0 else V(.45, -1, 0)); r = V(-f[1], f[0], 0); g = V(a[0], a[1], 0)
    return g, f, r, [(g + r * x * .45 + f * .015 + V(0, 0, .062), g + r * x + f * y + V(0, 0, .060), g + r * x * 1.75 + f * (y + .092) + V(0, 0, .020)) for x, y in ((-.056, .078), (.002, .112), (.058, .074))] + [(g - f * .02 + V(0, 0, .055), g - f * .066 + r * .006 + V(0, 0, .050), g - f * .110 + r * .008 + V(0, 0, .020))]
def shank():
    s = Sculpt(.014)
    for i in range(2):
        a, b, c = [n + 'L' for n in LEG[i]]; k, t = KNEE[i], ANK[i]; q = curve(np.array([(*p, r) for p, r in zip(thigh(i), (.060, .050, .044, .044, .034, .034))]), 17); o = unit((k - HIP[i]) * (1, 1, 0)); u = V(0, 0, 1); sd = V(-o[1], o[0], 0); at = lambda x: V(*[np.interp(x * 16, range(17), q[:, j]) for j in range(3)]); ac = lambda x: unit(at(min(1, x + .05)) - at(max(0, x - .05))); nn = lambda x: unit(np.cross(sd, ac(x))) * (1 if np.cross(sd, ac(x)) @ (u + o * -.6) > 0 else -1)
        s.ball('Body', HIP[i] + V(.018, 0, -.005), (.108, .104, .070), .03, sym=True); s.limb(a, [tuple(x) for x in q], .02, sym=True, n=17)
        # Three bundles round the bone, each with its own belly and its own string to the knee.
        s.ball(a, at(.58) + V(-.004, 0, -.022), (.047, .050, .042), .014, sym=True)
        for w, z, lo, hi, r in ((0, .036, .46, .97, .036), (1.35, .037, .40, .93, .034), (-1.35, .037, .40, .93, .034), (2.6, .032, .50, .97, .027), (-2.6, .032, .50, .97, .027), (.3, .040, .02, .60, .033), (2.2, .038, .02, .62, .031), (-1.7, .038, .02, .62, .033)):
            s.limb(a, [(*(at(x) + (nn(x) * cos(w) + sd * sin(w)) * z * (1 - .25 * v)), r * max(.24, sin(pi * min(1, .10 + v * .82)) ** 1.1)) for v in np.linspace(0, 1, 9) for x in (lerp(lo, hi, v),)], .0045, sym=True, n=14)
        s.ball(a, k + V(0, 0, -.006) + sd * .016, (.030, .030, .034), .010, sym=True); s.ball(a, k + V(0, 0, -.006) - sd * .016, (.030, .030, .034), .010, sym=True); s.ball(a, k + o * .026 + u * .016, (.021, .021, .025), .007, sym=True); d = unit(t - k); L = np.linalg.norm(t - k)
        s.limb(b, [(*(k + d * .01), .036), (*lerp(k, t, .22), .028), (*lerp(k, t, .7), .021), (*t, .027)], .010, sym=True); s.muscle(b, k - o * .024 + d * .02, t - o * .018 - d * L * .22, .050, .046, .30, .008, sd, -o * .024); s.muscle(b, k + sd * .024 + d * .02, t + sd * .014 - d * L * .30, .034, .034, .30, .007, o, sd * .014); s.muscle(b, k - sd * .024 + d * .02, t - sd * .014 - d * L * .30, .034, .034, .30, .007, o, -sd * .014)
        s.limb(b, [(*(k - o * .034 + d * L * .35), .010), (*(lerp(k, t, .7) - o * .038), .0085), (*(t - o * .038 + d * .015), .012)], .006, sym=True); s.limb(b, [(*(k + o * .032 + d * .02), .014), (*(lerp(k, t, .35) + o * .031), .012, .008), (*(lerp(k, t, .7) + o * .024), .009, .006), (*(t + o * .020), .011)], .005, sym=True)
        g, f, r, TT = toes(i); s.limb(c, [(*t, .031, .033), (*(g + f * .010 + u * .066), .040, .036), (*(g + f * .055 + u * .054), .056, .024)], .012, wide=r, sym=True)
        for p, x, e in TT: s.limb(c, [(*p, .022), (*(lerp(p, x, .6) + u * .010), .0165), (*x, .0215), (*(lerp(x, e, .5) + u * .004), .0145), (*e, .0165)], .006, sym=True, n=13); s.limb(c, [(*(p + u * .018), .006), (*(x + u * .021), .006), (*(lerp(x, e, .8) + u * .014), .0045)], .005, sym=True); s.ball(c, lerp(x, e, .55) - u * .010, (.016, .020, .012), .007, sym=True)
        for j in range(4): p = lerp(TT[1][0], TT[1][1], j / 3) + u * .03; s.line([p - r * .035, p + r * .035], .006, .0025)
    return s
def sinew():
    # What it hangs in: cords from the broken edge of the floor to the thigh, drawn long, and between them a skin.
    out = []; r = np.random.default_rng(8)
    for i in range(2):
        a = LEG[i][0] + 'L'; x, y = GATE[i]; q = curve(np.array([(*p, r_) for p, r_ in zip(thigh(i), (.060, .050, .044, .044, .034, .034))]), 17); g = -1 if i == 0 else 1; ax = unit(V(*q[9][:3]) - V(*q[5][:3])); X = unit(np.cross(ax, (0, 0, 1))); Y = np.cross(X, ax)
        for j, t in enumerate((-2.5, -1.4, -.5, .35, 1.3, 2.3)):
            e0 = V(x + cos(t) * .100, y + sin(t) * .100, Z(.034)); c = 5 + j % 3 * 1.6; p1 = V(*[np.interp(c, range(17), q[:, k]) for k in range(3)]); w = unit(e0 - p1); w = unit(w - ax * (w @ ax)); e1 = p1 + w * .052; z = r.uniform(.0065, .0095); m = swept([(*(e0 + V(0, 0, .020)), z * 1.8), (*e0, z * 1.5), (*(lerp(e0, e1, .5) + w * .006), z * .75), (*e1, z * 1.3), (*(e1 + ax * .045 - w * .012), z * .7)], 5, n=9); out.append(Piece('cord', *m, MAT['cord'], shared(e0, e1, 'Body', a), dense=.8))
        # Splinters of the floor, pushed down with it.
        m = []
        for t, l in ((-2.0, .075), (-.6, .060), (.9, .085), (2.3, .055)): c = V(x + cos(t) * .096, y + sin(t) * .092, Z(.040)); d = unit(V(cos(t) * .35, sin(t) * .25, -1)); m.append(swept([(*(c - d * .02 + V(cos(t), sin(t), 0) * .012), .020, .0085), (*(c + d * l * .45), .014, .007), (*(c + d * l), .0015, .001)], 6, V(-sin(t), cos(t), 0), 6))
        out.append(Piece('splinter', *joined(*m), MAT['end'], 'Body', dense=.8))
    # The other side is weighed on the other side's bones.
    both = []
    for p in out:
        q = p.mirrored(); both += [p, q]
        if callable(p.bone): q.bone = lambda v, f=p.bone: {other(n): w for n, w in f(np.atleast_2d(v) * (-1, 1, 1)).items()}
    return both
def claws():
    out = []
    for i in range(2):
        g, f, r, T_ = toes(i); m = []
        for j, (p, q, e) in enumerate(T_): d = unit((e - q) * (1, 1, 0)); L = .070 if j < 3 else .050; m.append(swept([(*(e - d * .012 + V(0, 0, .008)), .0135, .0150), (*(e + d * .012 + V(0, 0, .011)), .0130, .0150), (*(e + d * L * .5 + V(0, 0, .010)), .0090, .0115), (*(e + d * L + V(0, 0, -.018)), .0012, .0012)], 7, np.cross(d, V(0, 0, 1)), 6))
        out.append(Piece('claw', *joined(*m), MAT['claw'], LEG[i][2] + 'L', dense=1.2))
    return out + [p.mirrored() for p in out]
def build(size=2048, fine=.0046, layout=True):
    ln, pl, sk, rt = lining(), palate(), shank(), roots(); ps = timber(fine * 1.05) + iron(); ps.append(raised(Piece.of('maw', ln.field(fine), MAT['maw'], 5000, 'Body', dense=1.05), False)); ps.append(raised(Piece.of('palate', pl.field(fine), MAT['palate'], 3600, 'Lid', dense=1.05), True)); ps += [teeth(0), teeth(1)] + eyes() + lick() + cheeks() + back()
    ps.append(raised(Piece.of('roots', rt.field(fine * .8), MAT['root'], 3400, rt, dense=1.), False)); ps.append(Piece.of('legs', sk.field(fine * .92), MAT['sinew'], 6500, sk, dense=1.05)); ps += sinew() + claws()
    bind = Sculpt(.02); bind.P, bind.G, bind.B, bind.M = list(sk.P), list(sk.G), list(sk.B), list(sk.M); return Beast(NAME, B, ps, size, bind, .012, 5) if layout else ps
# ---- What it is made of ---------------------------------------------------------------------------------------------------------------
def oak(lid, along, face):
    # Sawn oak: every board its own colour and its own rings, drawn out long, bent round its knots; pores along the grain, silver where hands and
    # feet have been, blue-black round the iron (the tannin does that), dark at the foot from wet floors.
    a = 0 if along == 'x' else 1 if along == 'y' else 2; base, dark, worn, tan = mats.H3('5a4632'), mats.H3('281b12'), mats.H3('8d7a5e'), mats.H3('16161a')
    def f(m):
        P = m['P']; Q = shut(P) if lid else P; x, y, h = Q[:, 0], Q[:, 1], Q[:, 2] - H0; N = m['N'] @ LIFT if lid else m['N']
        if lid and face == 'stave': rd = lambda b, a: np.mod(np.arctan2(b, a) + .5, 2 * pi) - .5; u = np.interp(rd(h - .60 - .02, -y), rd(PROF[:, 1] - .02, -PROF[:, 0]), _L); q = u * STAVES; w = q * .115
        elif lid: q = (y + .38) / .19; w = y
        else: q = np.interp(h, (.0255, .2135, .4065, .598), (0, 1, 2, 3)) if face != 'floor' else (y + .36) / .18; w = h
        i = np.clip(np.floor(q), 0, 9).astype(int); sd = np.where((y if face == 'plank' else x) > 0, 1, 0) * 4 + (20 if lid else 0) + (40 if along == 'y' else 0); k = (i * 7 + sd * 3) % 17; rnd = lambda c: np.modf(np.sin(k * 12.99 + c * 78.2) * 43758.5)[0] % 1.; s = Q[:, a]; depth = (np.abs(y) - .38 if face == 'plank' else np.abs(x) - .58) if not lid else h * 0
        q3 = np.stack([s * .9 + k * 3.1, w * 9, depth * 9 + k], 1); wob = fbm(q3, 3, 4); wob2 = fbm(q3 * (3, 3.2, 3), 3, 6); ks = (rnd(1) - .5) * .8; kw = (rnd(2) - .5) * .09; mid = np.where(lid & (face == 'stave'), (i + .5) * .115, 0) if lid else np.array([.1175, .31, .503, .503])[np.clip(i, 0, 3)]; dk = np.hypot((s - ks) * .42, w - (mid + kw if face != 'lidend' else (i - 1.5) * .19)); has = (rnd(3) > .45); knot = smooth(dk, .020, .006) * has; bend = np.exp(-(dk / .040) ** 2) * has
        R = np.hypot(w - (mid if face != 'lidend' else 0) + (rnd(4) - .5) * .06, .035 + depth * .5) + wob * .030 + wob2 * .006 + bend * .030; ph = R * lerp(150, 250, rnd(5)); ring = (ph % 1.); late = smooth(ring, .45, .92) * smooth(ring, 1., .95); fine = fbm(np.stack([s * 14, w * 420, depth * 420], 1), 3, 8); pore = smooth(fbm(np.stack([s * 11, w * 430, depth * 430], 1), 2, 9), .22, .42) * (.35 + .65 * (1 - late)); big = fbm(Q * 7, 4, 1); e = mats.edge(m, .12, .75)
        c = mix(base, dark, np.clip(.26 + late * .34 + fine * .30 + big * .35 + (rnd(6) - .5) * .30, 0, 1)); c = c * (1 + (rnd(7) - .5) * .26)[:, None]; c = mix(c, dark * .55, np.clip(knot * .85 + pore * .40, 0, .9))
        rub = np.clip(e * .75 + smooth(N[:, 2], .3, .95) * lid * np.clip(.35 + big * 1.2, 0, 1) * .55 + smooth(h, .52, .60) * (not lid) * smooth(abs(x), .34, .10) * .35, 0, .85); c = mix(c, worn * (.92 + .5 * fine)[:, None], rub * (1 - pore * .6))
        iron_ = smooth(np.minimum(np.abs(np.abs(x) - .30) - .037, np.abs(np.abs(x) - .55) - .036), .022, .0) * (h > .06); nails = np.min([np.hypot(np.abs(x) - (.30 + g * .19), (h - z - e_ * hh * .55) * np.where(h < z + e_ * hh * .55, .30, 1.3)) for g in (1, -.55) for z, hh in ROWS for e_ in (-1, 1)], 0) if (face == 'plank' and not lid) else 9.; st = np.clip(np.maximum(iron_ * .55, smooth(nails, .020, .006) * .75) * (.75 + big * 1.4), 0, .85); c = mix(c, tan, st * .8)
        foot = smooth(h, .13, .02) * np.clip(.55 + big * 1.5, 0, 1) * (not lid); c = mix(c, mats.H3('1d1812'), foot * .75); crk = mats.pit(m, .15, .8); c = mix(c, dark * .30, np.clip(crk * .9 + mats.grime(m, .75), 0, .95))
        # Next to what lives in it the wood has drunk: dark, reddish, wet.
        o_ = np.sign(y) * N[:, 1] if face == 'plank' else np.sign(x) * N[:, 0] if face in ('end', 'lidend') else (N[:, 1] * y + N[:, 2] * (h - .62)) / np.maximum(np.hypot(y, h - .62), 1e-6); inn = np.maximum(smooth(-o_, .15, .7), smooth(np.minimum(np.abs(h - .600), 9), .020, .004) * np.clip(.4 + big * 1.6, 0, 1) * .6); inn = np.clip(inn * (.8 + big), 0, 1); c = mix(c, c * V(.55, .26, .22) * 1.0, inn * .85); return dict(col=c, rough=np.clip(.80 - .20 * rub + .12 * fine - .10 * late - .35 * inn + .06 * st, .25, .97), H=.0007 * fine - .0010 * pore - .0007 * late + .0011 * knot * (1 - late))
    return f
def wet(f, much=.42):
    def g(m): o = f(m); k = smooth(fbm(m['P'] * 21, 3, 31), .05, .35); o['rough'] = np.clip(np.asarray(o['rough']) * (1 - much * k), .24, .9); return o
    return g
def hold(m, o):
    # The gum: pale and tight at the neck of a tooth, liver-dark in the groove; down in the throat no light comes back.
    P = m['P']; h = P[:, 2] - H0; deep = smooth(np.hypot(P[:, 0] / 1.3, P[:, 1] - .16), .30, .10) * smooth(h, .56, .40); o['col'] = mix(o['col'], mats.H3('0d0405'), np.clip(deep * .95 + smooth(h, .50, .36) * .55, 0, .97))
    d = GUM[0].query(P)[0]; k = smooth(d, .030, .012); o['col'] = mix(o['col'], mats.H3('a8716a'), k * .45)
def hold2(m, o): d = GUM[1].query(m['P'])[0]; k = smooth(d, .030, .012); o['col'] = mix(o['col'], mats.H3('a8716a'), k * .45); Q = shut(m['P']); o['col'] = mix(o['col'], mats.H3('14070a'), np.clip(smooth(Q[:, 2] - H0, .72, .79) * smooth(Q[:, 1], -.05, .20) * .85, 0, .9))
def strung(m, o):
    # Meat without a skin: fibres along the limb, white strings where they run out into tendon, dirt from the floor up.
    P = m['P']; low = smooth(P[:, 2], .26, .05); n = fbm(P * 24, 4, 3); fib = fbm(P * (190, 190, 34), 3, 8); t = smooth(m['cv'], .12, .55) * smooth(P[:, 2], .46, .34) * smooth(P[:, 0], .60, .72); o['col'] = mix(o['col'], mats.H3('a78a76'), np.clip(t * .75, 0, .8)); o['col'] = mix(o['col'], mats.H3('241713') * (1 + n)[:, None], np.clip(low * .80 + n * .3, 0, .88)); o['H'] = o['H'] + .0007 * fib; o['col'] = o['col'] * (1 + .24 * fib)[:, None]; o['rough'] = np.clip(np.asarray(o['rough']) + .30 * low, .1, .95)
def _tooth(m):
    d = np.minimum(GUM[0].query(m['P'])[0], GUM[1].query(m['P'])[0]); root = smooth(d, .055, .010); n = fbm(m['P'] * 40, 3, 2); g = fbm(m['P'] * (260, 260, 40), 3, 5); c = np.clip(root * .85 + n * .35 + (1 - m['ao']) * .7 - .10, 0, 1); return dict(col=mix(mats.H3('c2b592'), mats.H3('4e3420'), c) * (1 + .15 * g)[:, None], rough=.26 + .22 * c, H=.0003 * g - .0004 * smooth(abs(g), .05, 0))
GUM = [cKDTree(np.array([(p[0], p[1], Z(p[2])) for p, d, *_ in LOWER if d is not None])), cKDTree(np.array([up((p[0], p[1], Z(p[2]))) for p, d, *_ in UPPER if d is not None]))]
MAT = dict(plank=oak(False, 'x', 'plank'), end=oak(False, 'y', 'end'), stave=oak(True, 'x', 'stave'), lidend=oak(True, 'z', 'lidend'), iron=mats.metal('34353a', .42, .34, '111215', '4a2816', 1.5), nails=mats.metal('3b3a3b', .50, .45, '121113', '55301b', 1.2), lock=mats.metal('3b3122', .55, .28, '17120a', '2c3326', 1.3), bone=mats.bone('a8987a', '4a2c22', 1.2), tooth=_tooth, horn=mats.plain('6e5a44', .35), claw=mats.plain('17110f', .30), spit=mats.plain('8d7a72', .10),
    gum=wet(mats.flesh('6e2b2c', '2a0c0e', '9c5450', veins=.5, wet=.8, floor=-1)), meat=wet(mats.flesh('6a2323', '260a0b', '8f4038', veins=.3, wet=.7, floor=-1)), lidskin=wet(mats.flesh('5c2a28', '260e0e', '87504a', veins=.6, wet=.6, floor=-1)), maw=wet(mats.flesh('6c2729', '24090c', '99504c', '7d3a3c', warts=.2, veins=.8, wet=.9, floor=-1, scale=1.3, extra=hold)), palate=wet(mats.flesh('743034', '2a0c10', 'a05a56', '7a3638', veins=.7, wet=.9, floor=-1, scale=1.2, extra=hold2)),
    tongue=wet(mats.flesh('7c3638', '34100f', 'a8645f', '8a4644', warts=.5, veins=.4, wet=.95, floor=-1)), root=wet(mats.flesh('66292a', '260c0d', '935048', veins=.9, wet=.6, floor=-1)), sinew=wet(mats.flesh('582422', '220d0c', '8f5046', '6c332d', warts=.12, veins=.8, wet=.42, floor=-1, extra=strung)), cord=wet(mats.flesh('8a5c4e', '3a1512', 'b08a76', veins=.2, wet=.6, floor=-1)))
def _eye(k):
    # Yellowed white, a dull amber ring, and a pupil that lies on its side like a goat's: it sees the whole room without moving.
    C = np.array([up((x, LID[0], Z(LID[1]))) for x, q, j in EYES if j == k]); L = np.array([LIFT @ unit(LOOK(x)) for x, q, j in EYES if j == k]); r = np.array([q for x, q, j in EYES if j == k]); X = np.array([unit(np.cross(l, (0, 0, 1.))) for l in L]); white, iris, rim = mats.H3('a59478'), mats.H3('7d5a22'), mats.H3('2b1a0c')
    def f(m):
        i = ((m['P'][:, None] - C[None]) ** 2).sum(2).argmin(1); q = (m['P'] - C[i]) / r[i][:, None]; a = (q * L[i]).sum(1); s = (q * X[i]).sum(1); h = (q * np.cross(X[i], L[i])).sum(1); it = smooth(a, .68, .74); n = fbm(m['P'] * 700, 3, 3); sp = fbm(np.stack([np.arctan2(h, s) * 9, a * 6, r[i] * 90], 1), 3, 5); c = mix(white, mats.H3('6b2a22'), np.clip(smooth(abs(fbm(m['P'] * 260, 3, 5)), .06, 0) * .7 + smooth(a, .55, .0), 0, 1)); c = mix(c, iris * (1 + .8 * sp)[:, None], it); c = mix(c, rim, it * smooth(a, .80, .73) * .8); pu = smooth(np.hypot(np.maximum(abs(s) - .15, 0), h), .110, .088) * (a > .5); return dict(col=mix(c, np.full(3, .003, np.float32), pu), rough=.08 + .02 * n)
    return f
for _k in (1, 2): MAT[f'eye{_k}'] = _eye(_k)
# ---- Its blows ------------------------------------------------------------------------------------------------------------------------
STRIKES = dict(
    Chomp=dict(socket='LidTip', damage=16, reach=1.5, time=(.57, .08, .50), cooldown=.7, advance=.2, radius=.45, weight=1.4, stagger=.6, push=.6, note='gapes, lunges, snaps shut and worries what it has'),
    Gnash=dict(socket='LidTip', damage=9, reach=1.6, time=(.45, .70, .55), cooldown=2.5, advance=.7, radius=.42, weight=1., stagger=.35, push=.4, note='three bites, walking its prey back'),
    Rake=dict(socket='FootR', damage=13, reach=1.6, time=(.46, .16, .46), cooldown=.9, advance=.2, radius=.30, weight=1.2, stagger=.5, push=.8, note='a forefoot dragged across'),
    Lash=dict(socket='TongueTip', damage=12, minimum=1.3, reach=2., time=(.64, .06, .60), cooldown=3., radius=.26, weight=1.2, stagger=.7, push=-1.2, note='the tongue straight out, and in again with whatever the hook has found'),
    Thrash=dict(socket='TongueTip', damage=11, reach=1.9, time=(.60, .34, .60), cooldown=3.5, radius=.30, weight=.9, stagger=.5, push=1., note='the tongue swung flat from one side to the other'),
    Slam=dict(socket='FootL', damage=20, reach=1.6, time=(.78, .14, .66), cooldown=4., advance=.3, radius=.50, weight=.8, stagger=1.1, push=1.4, armor=15, note='up on its hind legs, and down with everything'),
    Buck=dict(socket='HeelL', damage=15, reach=1.7, time=(.48, .18, .58), cooldown=2.5, radius=.42, weight=1.4, stagger=.9, push=2.2, flank=True, note='kicks out behind with both feet'),
    Gulp=dict(socket='LidTip', damage=30, reach=2.3, time=(.90, .08, .65), cooldown=6., advance=1.2, radius=.50, weight=.8, stagger=1.2, push=.2, armor=20, note='the whole mouth, from above; then it swallows'),
    Crash=dict(socket='Body', damage=22, minimum=1.6, reach=3.2, time=(.80, .20, .60), cooldown=7., advance=2.6, radius=1., weight=.8, stagger=1.2, push=2., armor=30, blockable=False, note='shuts, leaps, and lands on it'))
IN = {'StringF': (-262, 0, 0), 'StringL': (0, 0, -262), 'StringR': (0, 0, 262), 'BlinkU': (42, 0, 0), 'BlinkD': (-42, 0, 0)}; OUT = {k: (0, 0, 0) for k in IN}
SPEED = 4.4; FLIP = np.diag([-1., 1., 1.])
def _laid(i):
    # For thigh, shin and foot of a left leg: how each is turned half way out, and put away.
    h, k, t = HIP[i], KNEE[i], ANK[i]; g = -1 if i == 0 else 1; sd = unit(np.cross(k - h, t - k)); f = toes(i)[1]; fr = lambda d, n: np.stack([unit(d), unit(np.cross(n, d)), unit(n)], 1); to = lambda d0, n0, d1, n1: fr(d1, V(*n1) - unit(d1) * (V(*n1) @ unit(d1))) @ fr(d0, n0).T; out = []
    a, b = k - h, t - k; n = lambda s_: V(0, s_, 0) * np.sign(sd[1])
    out.append((to(a, sd, V(-.80, -.05 * g, -.62), n(1)), to(a, sd, V(-1, -.06 * g, .10), n(1)))); out.append((to(b, sd, V(1, -.05 * g, .05), n(1)), to(b, sd, V(1, -.10 * g, .30), n(1))))
    out.append((to(f, V(0, 0, 1), V(.3, -.9, -.4), V(.3, -.2, 1)), to(f, V(0, 0, 1), V(-1, -.12 * g, .12), V(.1, 0, 1)))); return out
FOLD = [_laid(0), _laid(1)]; LEGS = [(n, i, c, s) for i, n in enumerate(('Foot', 'Heel')) for c, s in (('L', 1), ('R', -1))]
def rig():
    M = {'L': V(1, 1, 1), 'R': V(-1, 1, 1)}; limbs = {}
    for i in range(2):
        for q in 'LR': a, b, c = LEG[i]; limbs[c + q] = Limb(a + q, b + q, c + q, grip=(ANK[i] * (1, 1, 0) + unit(V(.22, -1, 0) if i == 0 else V(.45, -1, 0)) * .16) * M[q])
    def lie(d, *P):
        # The bends that lay the tongue along these places (how far forward, how high above the floor of the box).
        P = [V(0, y, Z(h)) for y, h in P]; t = [f'Tongue{i}' for i in range(1, 7)] + ['TongueTip']; got = 0; o_ = {'Draw': (d, 0, 0)}; ang = lambda q: degrees(atan2(q[2], -q[1]))
        for i in range(6): a_ = -(ang(P[i + 1] - P[i]) - ang(B[t[i + 1]][0] - B[t[i]][0])); a_ = (a_ + 180) % 360 - 180; o_[t[i]] = (a_ - got, 0, 0); got = a_
        return o_
    st = {'Body': (0, .02, .02), 'Core': (-3, 0, 0), 'Lid': (4, 0, 0), 'FootL': (.02, -.05, 0), 'FootR': (-.02, .02, 0), **lie(.62, (.16, .37), (.105, .505), (.0, .610), (-.13, .690), (-.27, .720), (-.405, .690), (-.475, .565)), **OUT}
    coil = lie(.55, (.17, .37), (.135, .495), (.04, .580), (-.085, .605), (-.195, .560), (-.235, .445), (-.16, .37))
    R = Rig(B, limbs, [], 'Core', st); inner = R.pose
    def pose(c):
        # A lid only opens and shuts, and stops where it meets the box.
        c = dict(c); l = np.asarray(c.get('Lid', (0, 0, 0)), float)
        c['Lid'] = V(np.clip(l[0], -78, OA), l[1] * .04, l[2] * .06); Rs, Ts = inner(c); Rs, Ts = dict(Rs), dict(Ts); d = float(np.ravel(c.get('Draw', 1.))[0])
        # The tongue is a muscle: it grows short and long. Draw is how much of its length it has let out. It goes over the edge of the box, never through it.
        t = [f'Tongue{i}' for i in range(1, 7)] + ['TongueTip']; Rb, Tb = Rs['Body'], Ts['Body']; own = [Rb.T @ Rs[t[0]]] + [Rs[a].T @ Rs[b] for a, b in zip(t, t[1:])]; u = np.linspace(0, 6, 61); rr = np.interp(u, range(7), (.080, .062, .052, .045, .038, .030, .018))
        def laid(x):
            Q, P = [], [B[t[0]][0] - B['Body'][0] + V(0, .07, -.04) * (1 - d) * 1.2]; G = np.eye(3)
            for k, L in enumerate(own):
                G = G @ rx(radians((-46, -16, 0, 26, 22, 0, 0)[k] * x)) @ L; Q.append(G)
                if k < 6: P.append(P[-1] + G @ (B[t[k + 1]][0] - B[t[k]][0]) * (d if k < 5 else .5 + d * .5))
            return Q, P
        def through(P):
            q = np.array(P); y, x, h = (np.interp(u, range(7), q[:, k]) for k in (1, 0, 2)); wall = smooth(-y, .29, .325) * smooth(-y, .435, .40) * (abs(x) < .57); wall = np.maximum(wall, smooth(abs(x), .48, .52) * smooth(abs(x), .635, .60) * (y > -.38)); return float((np.minimum(.605 + rr - h, .35) * wall).max())
        Q, P = laid(0.)
        if not any(float(np.ravel(c.get(f'fold{i}{q}', 0.))[0]) > .02 for i in (0, 1) for q in 'LR') and through(P) > .004:
            lo, hi = 0., 1.
            for _ in range(9): mid = (lo + hi) / 2; lo, hi = (lo, mid) if through(laid(mid)[1]) <= .004 else (mid, hi)
            Q, P = laid(hi)
        for b, q, p in zip(t, Q, P): Rs[b], Ts[b] = Rb @ q, Tb + Rb @ p
        # What has grown over the rim draws in over it, and down inside.
        for b, n in (('StringF', V(0, .115, -.11)), ('StringL', V(-.105, 0, -.11)), ('StringR', V(.105, 0, -.11))): t = min(1., float(np.abs(np.asarray(c.get(b, (0, 0, 0)), float)).max()) / 262); Ts[b] = Ts[b] + Rs['Body'] @ n * smooth(t, .35, 1.)
        # A leg that is put away lies along the floor of the box, the shin back upon the thigh. It comes out downward through the hole, and then to the side.
        for i in range(2):
            for q, g in (('L', 1), ('R', -1)):
                w0 = float(np.ravel(c.get(f'fold{i}{q}', 0.))[0])
                if w0 < 1e-4: continue
                n = [x + q for x in LEG[i]]; Rb = Rs['Body']; at = Ts[n[0]]
                for j, x in enumerate(n):
                    w = w0 if j == 0 else 1 - (1 - w0) ** 2.6          # the shin stays up against the thigh until that is out
                    X = Rb.T @ Rs[x]; M_, F_ = (Q if g > 0 else FLIP @ Q @ FLIP for Q in FOLD[i][j]); X = X @ part(X.T @ M_, min(1, w * 2)) if w < .5 else M_ @ part(M_.T @ F_, w * 2 - 1); Rs[x] = Rb @ X; Ts[x] = at
                    if j < 2: at = at + Rs[x] @ (B[n[j + 1]][0] - B[x][0])
        return Rs, Ts
    R.pose = pose; k = .42; rest = {**{q: (0, 0, 0) for q in st}, 'Draw': (.55, 0, 0), 'Body': (0, 0, -.06), 'Lid': (22, 0, 0), **lie(.55, (.17, .37), (.135, .495), (.04, .580), (-.085, .605), (-.195, .560), (-.235, .445), (-.16, .37))}
    four = dict(FootL=.0, HeelR=.08, FootR=.5, HeelL=.58); bound = dict(FootL=.06, FootR=.18, HeelL=.56, HeelR=.66)
    dead = {'Body': (.02, .04, -.205), 'Core': (3, 6, -6), 'Lid': (-66, 0, 0), 'FootL': (.14, -.10, .035), 'FootR': (-.10, -.20, .035), 'HeelL': (.16, .10, .035), 'HeelR': (-.12, .16, .035), 'FootL.turn': (20, 30, 20), 'FootR.turn': (25, -30, -20), 'HeelL.turn': (10, 60, 30), 'HeelR.turn': (10, -70, -30), **lie(.90, (.16, .37), (.08, .56), (-.07, .70), (-.26, .755), (-.42, .66), (-.475, .47), (-.49, .29))}
    w = Walker(R, STRIKES, SPEED, k, 'Core', 'Lid', (four, .62, .10, 25, .50), (bound, .42, .15, 40, .40), ('FootL', 'FootR'), tail=('Tongue3', 'Tongue4', 'Tongue5', 'Tongue6'), rest=rest, dead=dead, fall={'Idle': 1}, heavy=1.1, bob=1.4, roll=1.3, gallop=.85, look=.3); w.common(); C, go, v, b = R.clip, w.go, w.v, w.b; o = lambda x, y, z: v('Body', (x, y, z))
    def lips(n, a): return lambda u: {'Lid': V(-a * .5 * (1 - cos(2 * pi * n * u)), 0, 0), 'Body': V(0, 0, -.006 * (1 - cos(2 * pi * n * u))), 'Core': V(.8 * wave(u, n), 0, 0), **{f'Tongue{i}': V(2.5 * wave(u, n, .1 * i), 5 * wave(u, 1, .13 * i), 0) for i in range(2, 7)}}
    rs = lambda c, d=(0, 0, 0): v(c, d, w.rest)
    # At rest it tastes the air, tries its lid, and scratches at the floor.
    C('Idle', 4., {'Lid': {.9: rs('Lid', (6, 0, 0)), 1.5: rs('Lid', (4, 0, 0)), 2.5: rs('Lid', (-14, 0, 0)), 2.7: rs('Lid', (13, 0, 0)), 2.85: rs('Lid', (0, 0, 0)), 3.0: rs('Lid', (12, 0, 0))}, 'Core': {.9: rs('Core', (3, 8, -1.5)), 1.5: rs('Core', (3, 8, -1.5)), 2.6: rs('Core', (-3, -7, 1.5)), 3.2: rs('Core', (0, -5, 1))}, 'Body': {.9: rs('Body', (.03, 0, .01)), 2.6: rs('Body', (-.03, 0, .02))}, 'Tongue1': {1.1: (-6, 14, 0), 2.3: (0, -16, 0)}, 'FootL': {1.4: rs('FootL'), 1.52: rs('FootL', (0, -.05, .06)), 1.64: rs('FootL', (0, -.07, 0)), 1.84: rs('FootL', (0, .03, 0)), 1.94: rs('FootL', (0, .02, .05)), 2.05: rs('FootL')}}, lips(2, 4), loop=True, base=rest)
    line = lambda s=0., p=0.: {'Draw': (1.12, 0, 0), 'Tongue1': (12 + p, s, 0), 'Tongue2': (4, 0, 0), 'Tongue3': (6, 0, 0), 'Tongue4': (-16, 0, 0), 'Tongue5': (-18, 0, 0), 'Tongue6': (-6, 0, 0)}; pull = {'Tongue1': (6, 0, 0), 'Tongue2': (-26, 0, 0), 'Tongue3': (-60, 20, 0), 'Tongue4': (-84, 24, 0), 'Tongue5': (-70, 14, 0), 'Tongue6': (-40, 0, 0)}
    def tongue(*at):
        # (time, pose) pairs for the whole tongue at once.
        d = {}
        for t, p in at:
            for n in [f'Tongue{i}' for i in range(1, 7)] + ['Draw']: d.setdefault(n, {})[float(t)] = p.get(n, st.get(n, (0, 0, 0)))
        return d
    gape = {'Draw': (.60, 0, 0), 'Tongue1': (-10, 0, 0), 'Tongue2': (-14, 0, 0), 'Tongue3': (-20, 0, 0), 'Tongue4': (10, 0, 0), 'Tongue5': (20, 0, 0), 'Tongue6': (20, 0, 0)}
    a, q, e, L = w.T('Chomp')
    go('Chomp', {'Body': {a * .6: o(0, .16, -.05), a - .05: o(0, .12, .02), a + q * .7: o(0, -.36, .03), e + .06: o(0, -.36, -.02), e + .34: o(0, -.12, .0)}, 'Core': {a * .6: (-15, 0, 0), a + q * .7: (12, 0, 0), e + .05: (13, 0, 0), e + .12: (11, 9, 3), e + .20: (10, -9, -3), e + .28: (6, 5, 2)}, 'Lid': {a * .6: (-34, 0, 0), a: (-42, 0, 0), a + q * .75: (31, 0, 0), e + .02: (26, 0, 0), e + .06: (31, 0, 0), e + .30: (30, 0, 0)}, **tongue((a * .6, gape), (a, gape), (a + q * .7, coil), (e + .28, coil)), 'FootL': w.step('FootL', a - .10, a + q, (0, -.24, 0), e + .30, .16, L), 'FootR': w.step('FootR', a * .1, a * .4, (0, .08, 0), L - .22, .12, L - .04)})
    a, q, e, L = w.T('Gnash'); bites = [a + .08, a + .34, e - .06]; ld, bd, cr = {a * .7: (-26, 0, 0)}, {a * .7: o(0, .10, -.02)}, {a * .7: (-10, 0, 0)}
    for i, t in enumerate(bites): ld.update({t - .09: (-30, 0, 0), t: (31, 0, 0), t + .05: (28, 0, 0)}); y = -.10 - .10 * i; bd.update({t - .10: o(0, y + .10, .05), t: o((-1) ** i * .03, y - .06, -.02)}); cr.update({t - .10: (-8, 6 * (-1) ** i, 2), t: (10, -7 * (-1) ** i, -3)})
    go('Gnash', {'Lid': ld, 'Body': bd, 'Core': cr, **tongue((a * .7, gape), (a, coil), (e, coil), (e + .2, gape)), 'FootL': {a: v('FootL'), a + .13: v('FootL', (0, -.10, .10)), a + .24: v('FootL', (0, -.20, 0)), e: v('FootL', (0, -.20, 0)), L - .25: v('FootL', (0, -.20, 0)), L - .14: v('FootL', (0, -.1, .07)), L - .04: v('FootL')}, 'FootR': {a + .24: v('FootR'), a + .36: v('FootR', (0, -.14, .10)), a + .48: v('FootR', (0, -.28, 0)), L - .38: v('FootR', (0, -.28, 0)), L - .27: v('FootR', (0, -.12, .07)), L - .16: v('FootR')}})
    a, q, e, L = w.T('Rake')
    go('Rake', {'Body': {a * .65: o(.07, .08, .05), a + q * .5: o(.02, -.20, -.02), e: o(.06, -.20, -.04), e + .1: o(.05, -.16, -.02)}, 'Core': {a * .65: (-10, -20, 7), a + q * .5: (5, 14, 0), e: (6, 26, 2), e + .1: (5, 24, 2)}, 'Lid': {a * .65: (-14, 0, 0), a + q * .5: (-24, 0, 0), e + .1: (16, 0, 0)}, 'FootR': {a * .2: v('FootR'), a * .7: v('FootR', (-.14, .10, .62)), a - .03: v('FootR', (-.12, -.02, .66)), a + q * .5: v('FootR', (.42, -.62, .34)), e: v('FootR', (1.02, -.46, .12)), e + .10: v('FootR', (1.0, -.30, .12)), e + .26: v('FootR', (.4, -.10, .16)), L - .06: v('FootR')}, 'FootR.turn': {a * .3: (0, 0, 0), a * .7: (-50, 0, 0), a: (-60, 0, 0), a + q * .5: (0, 40, 40), e: (20, 70, 50), e + .26: (20, 20, 0)}, **tongue((a * .7, gape), (e + .1, st))})
    a, q, e, L = w.T('Lash')
    go('Lash', {'Body': {a * .7: o(0, .16, -.06), a - .04: o(0, .15, -.07), a + q * .6: o(0, -.14, .04), e: o(0, -.16, .03), e + .20: o(0, .10, -.02)}, 'Core': {a * .7: (-10, 0, 0), a + q * .6: (5, 0, 0), e: (5, 0, 0), e + .20: (-8, 0, 0)}, 'Lid': {a * .4: (14, 0, 0), a * .75: (6, 0, 0), a: (-26, 0, 0), e + .05: (-28, 0, 0), e + .24: (22, 0, 0), e + .34: (16, 0, 0)}, **tongue((a * .5, coil), (a - .05, coil), (a + q * .6, line()), (e + .03, line()), (e + .22, coil), (e + .34, coil))})
    a, q, e, L = w.T('Thrash'); wide = lambda s, lag: {'Draw': (1.05, 0, 0), 'Tongue1': (12, s * 34, 0), 'Tongue2': (4, s * 16 + lag, 0), 'Tongue3': (4, s * 12 + lag, 0), 'Tongue4': (-14, s * 8 + lag, 0), 'Tongue5': (-16, s * 6 + lag, 0), 'Tongue6': (-8, lag, 0)}
    go('Thrash', {'Body': {a * .7: o(.05, .06, -.02), a + q * .5: o(0, -.12, .0), e: o(-.05, -.08, 0)}, 'Core': {a * .7: (-6, 22, 5), a: (-4, 24, 5), a + q * .5: (2, 0, 0), e: (0, -24, -5), e + .12: (-2, -26, -5)}, 'Lid': {a * .6: (-10, 0, 0), a: (-30, 0, 0), e + .05: (-32, 0, 0), e + .3: (14, 0, 0)}, **tongue((a * .6, wide(1, 10)), (a, wide(1.1, 14)), (a + q * .5, wide(0, 12)), (e, wide(-1.1, -4)), (e + .10, wide(-1.2, -14)), (e + .34, coil)), 'FootR': w.step('FootR', a * .1, a * .5, (-.10, -.05, 0), e + .3, .12, L - .02)})
    a, q, e, L = w.T('Slam'); hi = lambda c, s, y, z: v(c, (s * -.02, y, z))
    go('Slam', {'Body': {a * .25: o(0, .10, -.12), a * .75: o(0, .26, .20), a - .04: o(0, .20, .23), a + q * .7: o(0, -.20, -.10), e + .14: o(0, -.20, -.12), e + .34: o(0, -.08, .0)}, 'Core': {a * .25: (6, 0, 0), a * .75: (-44, 0, 0), a - .04: (-46, 0, 0), a + q * .7: (12, 0, 0), e + .14: (12, 0, 0)}, 'Lid': {a * .25: (20, 0, 0), a * .75: (-20, 0, 0), a - .04: (-30, 0, 0), a + q * .7: (28, 0, 0), e + .06: (10, 0, 0), e + .2: (24, 0, 0)}, **{f'Foot{c}': {a * .28: v('Foot' + c), a * .75: hi('Foot' + c, s, .06, .78), a - .04: hi('Foot' + c, s, -.10, .86), a + q * .7: v('Foot' + c, (s * -.16, -.42, 0)), e + .26: v('Foot' + c, (s * -.16, -.42, 0)), L - .14: v('Foot' + c, (s * -.08, -.2, .08)), L - .02: v('Foot' + c)} for c, s in (('L', 1), ('R', -1))}, **{f'Foot{c}.turn': {a * .32: (0, 0, 0), a * .75: (-40, 0, 0), a: (-50, 0, 0), a + q * .7: (0, 0, 0)} for c in 'LR'}, **tongue((a * .75, gape), (a, gape), (a + q, coil), (e + .3, coil))})
    a, q, e, L = w.T('Buck')
    # Its hind end is thrown round from its left to its right as it kicks, for there is no telling on which side of it somebody stands.
    ks = [(a, -34., 1.02, .40), (a + q * .25, -26., 1.20, .60), (a + q * .5, 0., 1.24, .64), (a + q * .8, 27., 1.22, .60), (e + .02, 38., 1.12, .52)]; far = lambda c, s, y, r, z: v('Heel' + c, tuple(rz(radians(y)) @ V(s * .15, r, 0) - ANK[1] * (s, 1, 0) + V(0, 0, z)))
    go('Buck', {'Body': {a * .6: o(0, .10, -.12), a: o(0, -.04, .04), a + q * .5: o(0, -.12, .16), e: o(0, -.12, .14), e + .2: o(0, .02, -.08)}, 'Core': {a * .6: (-6, -24, 0), **{t: (8 if k == 0 else 28, y * 1.05, 0) for k, (t, y, r, z) in enumerate(ks)}, e + .24: (-4, 8, 0)}, 'Lid': {a * .6: (24, 0, 0), a + q * .6: (-26, 0, 0), e + .2: (30, 0, 0), e + .3: (12, 0, 0)}, **{f'Heel{c}': {a - .12: v('Heel' + c), **{t: far(c, s, y, r, z) for t, y, r, z in ks}, e + .20: v('Heel' + c, (s * -.05, .10, .10)), e + .28: v('Heel' + c)} for c, s in (('L', 1), ('R', -1))}, **{f'Heel{c}.turn': {a: (30, -30, 0), a + q * .5: (90, 0, 0), e: (90, 34, 0), e + .2: (10, 0, 0)} for c in 'LR'}, **tongue((a * .6, coil), (a + q, gape), (e + .2, st))})
    a, q, e, L = w.T('Gulp'); chew = [e + .14, e + .26, e + .38]; ld = {a * .3: (20, 0, 0), a * .7: (-60, 0, 0), a - .02: (-72, 0, 0), a + q * .7: (OA, 0, 0), e + .08: (OA, 0, 0)}; [ld.update({t - .05: (24, 0, 0), t: (36, 0, 0)}) for t in chew]
    go('Gulp', {'Body': {a * .3: o(0, .10, -.14), a * .75: o(0, .16, .16), a - .05: o(0, -.02, .26), a + q * .7: o(0, -.36, -.08), e + .08: o(0, -.36, -.12), e + .42: o(0, -.10, .06)}, 'Core': {a * .3: (4, 0, 0), a * .75: (-34, 0, 0), a - .05: (-26, 0, 0), a + q * .7: (20, 0, 0), e + .08: (20, 0, 0), e + .30: (2, 4, 2), e + .42: (-20, 0, 0), e + .52: (-16, 0, 0)}, 'Lid': ld, **tongue((a * .3, coil), (a * .7, gape), (a, line(0, -10)), (a + q * .7, coil), (L - .12, coil)), **{f'Foot{c}': {a * .34: v('Foot' + c), a * .75: v('Foot' + c, (s * .06, -.06, .46)), a - .04: v('Foot' + c, (s * .08, -.22, .46)), a + q * .8: v('Foot' + c, (s * .04, -.30, 0)), e + .34: v('Foot' + c, (s * .04, -.30, 0)), L - .14: v('Foot' + c, (0, -.15, .08)), L - .03: v('Foot' + c)} for c, s in (('L', 1), ('R', -1))}})
    a, q, e, L = w.T('Crash'); fold = lambda c, s, i: (s * -.34, (.10, -.16)[i], .0)
    go('Crash', {'Body': {a * .4: o(0, .10, -.20), a * .62: o(0, .10, -.21), a - .12: o(0, 0, .60), a + q * .1: o(0, -.04, .62), a + q * .8: o(0, -.04, -.31), e + .06: o(0, -.04, -.31), e + .14: o(0, -.04, -.27), e + .24: o(0, -.04, -.30)}, 'Core': {a * .5: (-8, 0, 0), a - .1: (-22, 0, 0), a + q * .1: (4, 0, 0), a + q * .8: (0, 0, 0), e + .12: (0, 0, 4), e + .22: (0, 0, -2)}, 'Lid': {a * .3: (-10, 0, 0), a * .5: (OA, 0, 0), a + q * .8: (OA, 0, 0), e + .05: (8, 0, 0), e + .16: (34, 0, 0), e + .3: (20, 0, 0)}, **tongue((a * .5, coil), (e + .2, coil)), **{f'{n}{c}': {a * .66: v(n + c), a - .14: v(n + c, (s * -.30, (.12, -.14)[i], .62)), a + q * .1: v(n + c, (s * -.12, (.0, .0)[i], .78)), a + q * .8: v(n + c, (s * .13, (-.12, .10)[i], .03)), e + .22: v(n + c, (s * .13, (-.12, .10)[i], .0)), L - .10: v(n + c, (s * .05, 0, .05)), L - .01: v(n + c)} for i, n in enumerate(('Foot', 'Heel')) for c, s in (('L', 1), ('R', -1))}})
    # ---- The chest it passes for: shut, on the floor, everything folded away inside -------------------------------------------------------
    hid = {'Body': (0, 0, -H0), 'Core': (0, 0, 0), 'Lid': (OA, 0, 0), **coil, **IN}
    for n, i, c, s in LEGS: hid[f'fold{i}{c}'] = (1., 0, 0)
    out = {f'fold{i}{c}': (0., 0, 0) for n, i, c, s in LEGS}; st0 = {**st, **out}
    C('Dormant', 1., None, None, loop=True, base=hid); h = lambda c, d=(0, 0, 0): v(c, d, hid)
    C('Shiver', .55, {'Lid': {.1375: h('Lid', (-4, 0, 0)), .2: h('Lid', (0, 0, 0)), .27: h('Lid', (-5, 0, 0)), .33: h('Lid'), .39: h('Lid', (-2.5, 0, 0)), .45: h('Lid')}, 'Core': {.1375: (0, 0, 0), .19: (0, .8, .7), .25: (0, -.9, -.8), .31: (0, .7, .5), .38: (0, -.4, -.3), .46: (0, 0, 0)}, 'BlinkU': {.13: IN['BlinkU'], .20: (4, 0, 0), .33: (4, 0, 0), .40: IN['BlinkU']}, 'BlinkD': {.13: IN['BlinkD'], .20: (-4, 0, 0), .33: (-4, 0, 0), .40: IN['BlinkD']}}, base=hid)
    L = 1.; go_ = {}
    for n, i, c, s in LEGS: t = .12 + .02 * i + .03 * (s < 0); go_[f'fold{i}{c}'] = {t: (1., 0, 0), t + .11: (.54, 0, 0), t + .25: (0., 0, 0)}; go_[n + c] = {.0: v(n + c, (s * .10, 0, .14)), t + .25: v(n + c, (s * .10, 0, .10)), .47: v(n + c, (s * .08, 0, 0)), .80: v(n + c, (s * .08, 0, 0)), .90: v(n + c, (s * .03, 0, .05)), .97: v(n + c)}
    C('Reveal', L, {**go_, **{k: {.10 if k[0] == 'B' else .24: IN[k], .16 if k[0] == 'B' else .50: OUT[k]} for k in IN}, 'Body': {.08: (0, 0, -H0), .22: (0, .02, .13), .34: (0, .02, .17), .48: (0, .04, -.10), .66: (0, .06, .06), .84: (0, .03, .04)}, 'Core': {.1: (0, 0, 0), .16: (0, 3, 3), .24: (-6, -4, -3), .48: (4, 0, 0), .66: (-18, 0, 0), .84: (-12, 0, 0)}, 'Lid': {.06: h('Lid'), .12: h('Lid', (-14, 0, 0)), .17: h('Lid', (-2, 0, 0)), .34: (-20, 0, 0), .48: (18, 0, 0), .66: (-52, 0, 0), .72: (-46, 0, 0), .78: (-54, 0, 0), .86: (-40, 0, 0)}, **{t: {.40: coil[t], .68: gape[t], .84: gape[t]} for t in coil}}, start=hid, end=st0)
    rest0 = {**rest, **out}; bk = {}
    for n, i, c, s in LEGS: t = .42 + .03 * i + .04 * (s < 0); bk[f'fold{i}{c}'] = {t: (0., 0, 0), t + .15: (.46, 0, 0), t + .30: (1., 0, 0)}; bk[n + c] = {t: v(n + c, (s * .06, 0, 0), rest), t + .12: v(n + c, (s * .04, 0, .10), rest)}
    C('Settle', 1.3, {**bk, **{k: {.85 if k[0] == 'B' else .10: OUT[k], .97 if k[0] == 'B' else .62: IN[k]} for k in IN}, 'Body': {.30: (0, 0, -.12), .46: (0, 0, .08), .60: (0, 0, .11), .70: (0, 0, .02), .84: (0, 0, -H0), .92: (0, 0, -H0 + .016), 1.00: (0, 0, -H0)}, 'Core': {.3: (-3, 5, 0), .6: (2, -4, 2), .9: (0, 0, 0), 1.02: (0, 0, 1.5), 1.12: (0, 0, 0)}, 'Lid': {.25: (-8, 0, 0), .55: (4, 0, 0), .92: h('Lid', (-12, 0, 0)), 1.0: h('Lid'), 1.06: h('Lid', (-4, 0, 0)), 1.13: h('Lid')}, **{t: {.5: coil[t]} for t in coil}}, start=rest0, end=hid)
    return R
STAGE = dict(eye=V(-2.4, -3.0, 1.9), at=V(0, -.1, .62), wide=2.9)
SHOTS = [((-2.0, -3.0, 1.9), (0, -.1, .68), 2.1), ((-4, -.01, .95), (0, -.1, .68), 2.1), ((0, -4, 1.5), (0, 0, .68), 2.1), ((.55, -2.2, 1.65), (.0, -.12, .95), 1.15), ((2.2, 3, 1.9), (0, .05, .65), 2.1), ((-1.0, -3, 1.3), (-.55, -.3, .42), .95)]
FRONT = .40; STAND = ('Guard', .3)
