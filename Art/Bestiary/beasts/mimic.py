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
import forge as _forge
NAME = 'Mimic'
W, D, H0, OA = 1.16, .76, .31, 38          # how wide and deep, how high its floor is carried, how far open it is bound
HG = V(0, .385, H0 + .60); LIFT = rx(-radians(OA)); up = lambda p: HG + LIFT @ (np.asarray(p, float) - HG); shut = lambda P: HG + (P - HG) @ LIFT
Z = lambda h: H0 + h                        # heights are measured from the chest's own floor
HIP = [V(.46, -.21, Z(.145)), V(.46, .21, Z(.145))]; KNEE = [V(.855, -.400, .575), V(.860, .385, .590)]; ANK = [V(.86, -.47, .115), V(.88, .47, .115)]
LEG = [('Thigh', 'Shin', 'Foot'), ('Haunch', 'Calf', 'Heel')]
TO = [V(0, .13, .70), V(0, -.05, .850), V(0, -.26, .950), V(0, -.48, .965), V(0, -.70, .90), V(0, -.91, .80), V(0, -1.10, .72)]
LID = -.292, .614                           # the line the eyes and their lids turn on: just inside the front board of the lid, behind the gum
B = dict(Rig=(V(0, 0, 0), None), Core=(V(0, 0, H0), 'Rig'), Body=(V(0, 0, H0), 'Core'), Lid=(HG, 'Body'), LidTip=(up((0, -.385, H0 + .60)), 'Lid'))
for i in range(6): B[f'Tongue{i + 1}'] = (TO[i], 'Body' if i == 0 else f'Tongue{i}')
B['TongueTip'] = (TO[6], 'Tongue6')
B['StringF'] = (V(0, -.385, H0 + .606), 'Body'); B['StringL'], B['StringR'] = ((V(s * .580, 0, H0 + .606), 'Body') for s in (1, -1)); B['BlinkU'] = B['BlinkD'] = (up((0, LID[0], Z(LID[1]))), 'Lid')
for q, g in (('L', V(1, 1, 1)), ('R', V(-1, 1, 1))):
    for i in range(2): a, b, c = LEG[i]; B[a + q] = (HIP[i] * g, 'Body'); B[b + q] = (KNEE[i] * g, a + q); B[c + q] = (ANK[i] * g, b + q)
# What springs when it is awake, and closes when it hides. It is bound sprung. bone: (what it turns on, how far it is turned x y z, or moved).
_F = -D / 2; SPRUNG = dict(BoardL=(V(-.25, _F, Z(.31)), (0, 10.5, -13.5), None), BoardR=(V(.50, _F, Z(.31)), (0, 4.0, 10.5), None), BoardU=(V(.02, _F, Z(.59)), (-10.5, 0, 0), None), Band=(V(.30, _F, Z(.545)), (-14.5, 3.5, 0), None), Gut=(V(.05, -.33, Z(.39)), None, V(0, -.040, 0)))
for _q, _g in (('L', 1), ('R', -1)): SPRUNG['Side' + _q] = (V(_g * .56, 0, Z(.36)), None, V(_g * .034, 0, 0)); SPRUNG['FlapF' + _q] = (V(_g * W / 2, -.10, Z(.14)), (0, 0, _g * 60), None); SPRUNG['FlapH' + _q] = (V(_g * W / 2, .10, Z(.14)), (0, 0, -_g * 60), None); SPRUNG['FlapF2' + _q] = (SPRUNG['FlapF' + _q][0], (0, 0, _g * 34), None); SPRUNG['FlapH2' + _q] = (SPRUNG['FlapH' + _q][0], (0, 0, -_g * 38), None)
TURN = {b: np.eye(3) if t is None else rz(radians(t[2])) @ ry(radians(t[1])) @ rx(radians(t[0])) for b, (_, t, _m) in SPRUNG.items()}
for _b, (_p, _t, _m) in SPRUNG.items(): B[_b] = (_p, 'Body')
def moved(P, b, w=1.):
    # Places on the shut chest, as they lie when bone b has sprung; w: how much of it they take.
    p, _, m = SPRUNG[b]; P = np.atleast_2d(np.asarray(P, float)); return P + np.reshape(w, (-1, 1)) * ((P - p) @ TURN[b].T + p + (0 if m is None else m) - P)
def loose(name, m, mat, shares, raw=None, **k):
    # A made piece of the shut chest that springs: shares {bone: f(places) -> how much}.
    v = warp(m[0]); ws = {b: np.clip(np.broadcast_to(f(v), len(v)), 0, 1).astype(float) for b, f in shares.items()}; q = v.copy()
    for b, w in ws.items(): q += moved(v, b, w) - v
    ws['Body'] = np.clip(1 - sum(ws.values()), 0, 1); c = None if raw is None else dict(raw=np.asarray(raw(np.asarray(m[0], float)), np.float32)); return Piece(name, q.astype(np.float32), m[1], mat, lambda x: ws, carry=c, **k)
sideways = lambda P: np.cos(pi * np.clip(P[:, 1] / .66, -.5, .5)) * np.sin(pi * np.clip((P[:, 2] - Z(.21)) / .39, 0, 1)) ** .7
SHARE = dict(BoardL=lambda P: smooth(P[:, 0], -.31, -.19), BoardR=lambda P: smooth(P[:, 0], .55, .45), BoardU=lambda P: smooth(np.abs(P[:, 0] - .02), .27, .05), Band=lambda P: smooth(P[:, 2], Z(.562), Z(.515)))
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
STAVES = 9
def board(c, l, wide, w, t, n=8): return outward(*swept([(*(c + l * x), w, t) for x in np.linspace(-1, 1, n)], 16, tuple(wide), shape=sq))
def riven(at, x0, x1, h, teeth, along=0, thin=.30, run=.16, broke=(0, 1), sides=24, split=None):
    # A broken board from x0 to x1, whose ends break off in a line of splinters: teeth [(height -1..1, how far)]; to the break it splits thin, from inside.
    # at: (its outer face, middle height, half height); along 0: a front board, else the side it stands on (+-1, along y).
    f, z, w = at; v, t = swept([(u, 0, 0, w, .5) for u in np.linspace(0, 1, 9)], sides, (0, 0, 1), shape=sq); u, e, q = v[:, 0].astype(float), v[:, 1], np.clip(v[:, 2] / w, -1, 1); a, b = np.array(teeth).T; j = np.interp(q, a, b); l0 = x0 + (j if broke[0] else 0); l1 = x1 + (j if broke[1] else 0); x = l0 + (l1 - l0) * u
    d = np.minimum(np.abs(x - l0) if broke[0] else 9, np.abs(x - l1) if broke[1] else 9); v[:, 2] = v[:, 2] if split is None else lerp(split[0](np.abs(x)), split[1](np.abs(x)), (q + 1) / 2) - z; k = lerp(thin, 1, smooth(d, 0, run)); inn = (np.clip(e / .5, -1, 1) * .5 + .5) * T * k; p = np.stack([x, f + inn, z + v[:, 2]], 1) if not along else np.stack([f - along * inn, x, z + v[:, 2]], 1); return outward(p.astype(np.float32), t)
JAG = [(-1, .010), (-.8, .034), (-.62, -.012), (-.40, .048), (-.22, .006), (-.02, -.030), (.20, .026), (.36, -.040), (.55, .012), (.72, -.018), (1, .004)]
# Where the board at the foot of a side has split lengthwise: three long splinters that lie together without a gap when it is shut.
_t = lambda y: np.clip((y - .10) / .25, 0, 1); SPLIT = [lambda y: 0 * y + Z(.0762), lambda y: Z(.119 - .0425 * _t(y) ** 1.6 + .0035 * np.sin(y * 61) * (1 - _t(y))), lambda y: Z(.166 + .0430 * _t(y) ** 1.4 + .0040 * np.sin(y * 74 + 1) * (1 - _t(y))), lambda y: 0 * y + Z(.2098)]
def sprung():
    # The front has burst: its middle board is broken in two and stands out, the one above it is bent; the board at the foot of either side is broken out for the legs.
    M = MAT['plank']; E = MAT['end']; ro = lambda x: (lambda P: smooth(np.abs(P[:, 0] - x), .09, .0) * lerp(.45, 1, smooth(P[:, 1], _F, _F + .004))); h = ROWS[1]; o = [loose('broken', riven((_F, Z(h[0]), h[1]), -.568, .015, .0935, JAG, broke=(0, 1)), M, dict(BoardL=SHARE['BoardL']), ro(.015)), loose('broken', riven((_F, Z(h[0]), h[1]), .018, .568, .0935, JAG, broke=(1, 0)), M, dict(BoardR=SHARE['BoardR']), ro(.018))]
    h = ROWS[2]; o.append(loose('bent', board(V(0, _F + T / 2, Z(h[0])), V(W / 2 - .012, 0, 0), (0, 0, 1), h[1], T / 2, 14), M, dict(BoardU=SHARE['BoardU'])))
    for q, g in (('L', 1), ('R', -1)):
        x = g * W / 2; rest = [board(V(g * (W / 2 - T / 2), 0, Z(.0495)), V(0, .335, 0), (0, 0, 1), .0248, T / 2), riven((x, Z(.1435), .0665), -.098, .098, 0, JAG, g, 1., broke=(0, 0))]; o.append(raised(Piece('sill', *joined(*rest), E, 'Body'), False))
        for n, s in (('FlapF', -1), ('FlapH', 1)):
            for c, k, l in ((2, '', .374), (1, '2', .360), (0, '', .374)):
                m = riven((x, Z(.143), .067), s * .100, s * l, 0, [(a, b * .5 * s) for a, b in JAG], g, .25, .15, sides=16, split=(lambda y, c=c: SPLIT[c](y) + .0006, lambda y, c=c: SPLIT[c + 1](y) - .0006)); o.append(loose('shard', m, E, {n + k + q: lambda P, s=s: smooth(P[:, 1] * s, .090, .115)}, lambda P, s=s: np.maximum(smooth(P[:, 1] * s, .20, .38), .8 * smooth(np.abs(P[:, 1] * s - .10), .035, -.005)) * lerp(.18, 1, smooth(np.abs(P[:, 0]), W / 2, W / 2 - .004)), dense=.9))
    return o
def endboard(s, y, w):
    # An end board of the lid: its top is cut to the round.
    ys = np.linspace(y + w, y - w, 6); P = np.array([(y - w, 0.), (y + w, 0.)] + [(q, np.interp(q, PROF[:, 0] * .965, PROF[:, 1] - .014)) for q in ys]); m = P.mean(0); inn = m + (P - m) * (1 - .006 / np.maximum(np.abs(P - m), .03)); x = s * (W / 2 - .032); n = len(P)
    v = np.array([(x + s * d, a, Z(.60) + b) for Q, d in ((inn, -.0195), (P, -.0135), (P, .0135), (inn, .0195)) for a, b in Q] + [(x - s * .0195, m[0], Z(.60) + m[1]), (x + s * .0195, m[0], Z(.60) + m[1])]); f = []
    for k in range(n):
        j = (k + 1) % n; f += [(4 * n, j, k), (4 * n + 1, 3 * n + k, 3 * n + j)] + [t for g in range(3) for t in ((g * n + k, g * n + j, g * n + n + j), (g * n + k, g * n + n + j, g * n + n + k))]
    f = np.array(f, np.int32); return outward(v.astype(np.float32), f)
def bellied(p):
    # The side boards bow outward over what fills them.
    w = sideways(p.v)[:, None]; g = lambda v: (v + sideways(v)[:, None] * (np.sign(v[:, :1]) * .034)).astype(np.float32); s = p.v[:, 0] > 0; p.v, p.hv = g(p.v), g(p.hv); w = w[:, 0]; p.bone = lambda v: {'SideL': w * s, 'SideR': w * ~s, 'Body': 1 - w}; return p
def timber(step):
    r = np.random.default_rng(4); out = []; a = Sculpt(.0006); b = Sculpt(.0006); fl = Sculpt(.0006); walls, ends = [], []; j = lambda k=.003: r.uniform(-k, k); crack = lambda s, p, d, l, w, wide: s.limb(None, [(*p, w * 1.6), (*(p + d * l * .5 + j() * V(0, 0, 1)), w * 1.2), (*(p + d * l), .0005)], .001, wide=wide, op=1)
    for z, h in ROWS:
        for s in (-1, 1):
            p, q = V(0, s * (D / 2 - T / 2) + j(), Z(z) + j(.0015)), V(s * (W / 2 - T / 2) + j(), 0, Z(z) + j(.0015))
            if s > 0 or z < .2: a.box('Body', p, (W / 2 - .012, T / 2, h), .008); walls.append(board(p, V(W / 2 - .012, 0, 0), (0, 0, 1), h, T / 2))
            if z > .2: b.box('Body', q, (T / 2, D / 2 - .045, h), .008); ends.append(board(q, V(0, D / 2 - .045, 0), (0, 0, 1), h, T / 2, 11))
    for k in range(4): fl.box('Body', (0, -.27 + k * .18, Z(.045)), (W / 2 - .045, .086, .017), .006)
    # Seasoning: splits that run in from the ends and stop, the rim worn down where hands have lifted things over it, corners knocked round.
    for s, k, x, dz, l in ((-1, 0, -.548, .02, .20), (-1, 0, .548, -.03, .11), (-1, 1, .548, .035, .23), (-1, 2, -.548, -.02, .13), (-1, 2, .548, .01, .09), (1, 0, -.548, .0, .16), (1, 1, .548, -.02, .20), (1, 2, -.548, .03, .22), (1, 1, -.548, .04, .10)): crack(a, V(x, s * D / 2, Z(ROWS[k][0] + dz)), V(-np.sign(x), 0, 0), l, .0030, (0, 0, 1))
    for s, k, y, dz, l in ((-1, 0, -.33, .02, .14), (-1, 1, .33, -.02, .20), (-1, 2, -.33, -.03, .10), (1, 0, .33, .03, .17), (1, 1, -.33, .0, .12), (1, 2, .33, -.01, .20)): crack(b, V(s * W / 2, y, Z(ROWS[k][0] + dz)), V(0, -np.sign(y), 0), l, .0030, (0, 0, 1))
    a.limb(None, [(-.24, -.40, Z(.622), .022, .06), (-.02, -.40, Z(.6155), .024, .06), (.20, -.40, Z(.622), .022, .06)], .012, op=1)
    for x, z, q in ((.565, .05, .026), (-.57, .03, .020), (-.40, .035, .016), (.12, .03, .018), (.36, .30, .012), (-.47, .37, .010)): a.ball(None, (x, -.392, Z(z)), (q * 1.7, .016, q), .004, op=1)
    skin = lambda g, *k: biggest(*hewn(g.field(step), *k).mesh(), .02)
    # Flat boards are laid by hand with clean edges, the wear is in their skin; only the broken floor is thinned from the carving.
    out += [raised(Piece('planks', *joined(*walls), MAT['plank'], 'Body', fine=skin(a, .0022, (5, 55, 60), 3), dense=1.), False), bellied(raised(Piece('ends', *joined(*ends), MAT['end'], 'Body', fine=skin(b, .0022, (55, 5, 60), 5), dense=1.), False)), raised(spare(Piece.of('floor', hewn(fl.field(step), .0022, (5, 55, 60), 3), MAT['plank'], 700, 'Body', dense=.6), 500), False)] + sprung()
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
def nail(p, n, r, k):
    h = r * k.uniform(.5, .8); r = r * k.uniform(.92, 1.10); return lathe([(0, -h * .3), (r, -h * .3), (r * .92, h * .5), (0, h)] if r < .0085 else [(0, -h * .4), (r, -h * .4), (r * .90, h * .55), (r * .45, h * .95), (0, h)], np.asarray(p, float), unit(V(*n) + k.normal(0, .06, 3)), 6)
def iron():
    a, l, br, bl = [], [], [], []; r = np.random.default_rng(6); F = D / 2; st, sb, sr, hd, pk = [], [], [], {1: [], -1: []}, {'BoardL': [], 'BoardR': [], 'BoardU': []}
    for h, w in ((.047, .026), (.575, .0265)):
        for s in (-1, 1): a.append(band([(x, s * (F + .004), Z(h)) for x in np.linspace(-.592, .592, 9)], .0095, w, (0, 1, 0))); a.append(band([(s * (W / 2 + .004), y, Z(h)) for y in np.linspace(-.376, .376, 7)], .0095, w, (1, 0, 0)))
    for s in (-1, 1):
        for c in (-1, 1):
            a.append(band([(s * (W / 2 - .020), c * (F - .020), Z(h)) for h in np.linspace(.012, .570, 9)], .0325, .0325)); (st if s > 0 and c < 0 else a).append(band([(s * .30, c * (F + .005), Z(h)) for h in np.linspace(.060, .562, 13)], .0365, .0080))
            for h in (.12, .31, .5): br += [nail((s * (W / 2 - .026), c * (F + .0125), Z(h)), (0, c, 0), .0145, r), nail((s * (W / 2 + .0125), c * (F - .026), Z(h)), (s, 0, 0), .0145, r)]; (sb if s > 0 and c < 0 else br).append(nail((s * .30, c * (F + .014), Z(h)), (0, c, 0), .0145, r))
            for k, (z, h) in enumerate(ROWS): (pk[('BoardL', 'BoardR')[s > 0] if k == 1 else 'BoardU'] if c < 0 and k else sr).extend(nail((s * (.30 + g * .19), c * (F + .0010), Z(z + e * h * .55)), (0, c, 0), .0062, r) for g in (1, -.55) for e in ((-1, 1) if g > 0 else (1,)))
        x = s * (W / 2 + .008); a.append(outward(*swept([(s * .40, y, Z(.018), .060, .0195) for y in np.linspace(-F - .010, F + .010, 5)], 16, shape=sq)))
        for y in (-.13, .13): hd[s].append(band([(x, y, Z(.362)), (x + s * .004, y, Z(.40)), (x, y, Z(.438))], .024, .012, (0, 1, 0))); hd[s] += [nail((x + s * .012, y, Z(h)), (s, 0, 0), .0065, r) for h in (.372, .428)]; hd[s].append(swept([(x + s * .004, y, Z(.408), .008), (x + s * .026, y, Z(.408), .008), (x + s * .032, y, Z(.394), .008), (x + s * .022, y, Z(.382), .008), (x + s * .004, y, Z(.382), .008)], 6, (0, 1, 0), 11))
        hd[s].append(swept([(x + s * .020, -.142, Z(.396), .0085), (x + s * .022, -.118, Z(.394), .0095), (x + s * .034, -.112, Z(.345), .0105), (x + s * .036, -.085, Z(.306), .0115), (x + s * .036, 0, Z(.299), .0135), (x + s * .036, .085, Z(.306), .0115), (x + s * .034, .112, Z(.345), .0105), (x + s * .022, .118, Z(.394), .0095), (x + s * .020, .142, Z(.396), .0085)], 7, n=19))
        for x, w in ((s * (W / 2 - .030), .0385), (s * .30, .0365)):
            l.append(band([(x, over(u, .006)[0], Z(.6) + over(u, .006)[1]) for u in np.linspace(.02, .985, 27)], w, .0080, n=24))
            for u in (.055, .22, .36, .5, .64, .78, .95): y, z = over(u, .0190); y1, z1 = over(u, .035); bl.append(nail((x, y, Z(.6) + z), (0, y1 - y, z1 - z), .0145, r))
        l.append(band([(s * (W / 2 + .003), y, Z(.6255)) for y in np.linspace(-.374, .376, 11)], .0095, .0235, (1, 0, 0)))
        # The hinges: five knuckles on one pin, three on the box and two on the lid, and a strap of each running out under the bands.
        for k in range(5): (l if k % 2 else a).append(lathe([(.0125, -.0125), (.0145, -.0100), (.0145, .0100), (.0125, .0125)], (s * .30 + (k - 2) * .0262, .391, Z(.600)), (1, 0, 0), 10))
        a.append(lathe([(0, -.074), (.0095, -.071), (.0095, -.064), (.005, -.062), (.005, .062), (.0095, .064), (.0095, .071), (0, .074)], (s * .30, .391, Z(.600)), (1, 0, 0), 8)); a.append(band([(s * .30, .394, Z(.585)), (s * .30, .397, Z(.50)), (s * .30, .397, Z(.44))], .046, .006)); l.append(band([(s * .30, .394, Z(.615)), (s * .30, .397, Z(.69)), (s * .30, .397, Z(.735))], .046, .006))
    l.append(band([(x, -F - .004, Z(.6255)) for x in np.linspace(-.59, .59, 17)], .0095, .0235, (0, 1, 0))); l.append(band([(x, F + .003, Z(.6255)) for x in np.linspace(-.59, .59, 17)], .0085, .0215, (0, 1, 0)))
    P = lambda n, m, mat, b, lid, **k: raised(Piece(n, *joined(*m), MAT[mat], b, **k), lid)
    # The lock: a box lock on an iron plate, its hasp hanging down over the staple. An honest keyhole.
    s = Sculpt(.002); s.box('Lid', (0, -.392, Z(.690)), (.105, .010, .085), .004); s.box('Lid', (0, -.404, Z(.596)), (.036, .0080, .052), .004); s.box(None, (0, -.404, Z(.572)), (.0085, .03, .017), .003, op=1); q = [raised(Piece.of('lock', s.field(.0026), MAT['iron'], 330, 'Lid', dense=1.3), True)]
    s = Sculpt(.002); s.box('Lid', (0, -.407, Z(.695)), (.075, .012, .060), .005); s.ring('Lid', (0, -.419, Z(.712)), .021, .0045, (0, 1, 0), .002); s.ball(None, (0, -.421, Z(.716)), (.0100, .02, .0100), .001, op=1); s.limb(None, [(0, -.421, Z(.712), .0050, .02), (0, -.421, Z(.672), .0095, .02)], .001, op=1)
    for x, z in ((0, .652), (.052, .738), (-.052, .738)): s.ball('Lid', (x, -.419, Z(z)), (.007, .005, .007), .002)
    q += [raised(Piece.of('lock', s.field(.0022), MAT['brass'], 620, 'Lid', dense=1.7), True), raised(Piece('studs', *joined(*[nail((x, -.402, Z(z)), (0, -1, 0), .0115, r) for x in (-.088, .088) for z in (.635, .748)]), MAT['brass'], 'Lid', dense=1.2), True)]
    a.append(swept([(0, -.386, Z(.586), .0055), (0, -.418, Z(.584), .0055), (0, -.424, Z(.572), .0055), (0, -.418, Z(.560), .0055), (0, -.386, Z(.558), .0055)], 6, (1, 0, 0), 11))
    return [P('frame', a, 'iron', 'Body', False), P('bands', l, 'iron', 'Lid', True), P('rivets', br, 'brass', 'Body', False, dense=1.2), P('rivets', sr, 'nails', 'Body', False), P('rivets', bl, 'brass', 'Lid', True, dense=1.2), *q, loose('strap', joined(*st), MAT['iron'], dict(Band=SHARE['Band'])), loose('studs', joined(*sb), MAT['brass'], dict(Band=SHARE['Band']), dense=1.2)] + [loose('handle', joined(*hd[g]), MAT['iron'], {n: lambda v: 1. * (np.abs(v[:, 0]) > 0) * .93}) for g, n in ((1, 'SideL'), (-1, 'SideR'))] + [loose('nails', joined(*m), MAT['nails'], {b: SHARE[b]}) for b, m in pk.items()]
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
    r = np.random.default_rng(31 + lid); f, L = arch(UPA if lid else LOWA); o = []; e = .612 if lid else .600; d = -1 if lid else 1; t = .020 if lid else 0.
    S = ([(.0125, .062), (.0130, .070), (.0135, .078), (.0215, .172), None, None, (.0195, .148), (.0150, .095), (.0165, .090), (.0165, .084), (.0155, .076), (.0150, .066), (.0135, .054), (.0120, .042)] if lid else
         [(.0125, .058), (.0130, .064), (.0135, .070), (.0140, .074), (.0165, .092), (.0225, .160), (.0180, .120), (.0155, .086), (.0165, .086), (.0165, .080), (.0160, .072), (.0150, .062), (.0135, .050), (.0120, .040)])
    for g in (1, -1):
        t = .018 if lid else (.0 if g > 0 else .030)
        for i, q in enumerate(S):
            if q is None: t += .066; continue
            w, l = q; t += w * 1.22
            if t > L - .01: break
            p, n = f(g * t); t += w * 1.22; k = (g > 0, i); lost = k in (((True, 8), (False, 10), (False, 1)) if lid else ((True, 2), (False, 9), (False, 3), (True, 8))); broke = k in (((False, 3), (True, 1), (False, 8)) if lid else ((True, 6), (False, 0), (False, 11))); j = r.uniform(-.13, .13, 2); side = smooth(abs(p[0]), .40, .46)
            if lost: o.append((V(p[0], p[1], e), None, 0, w, 1, 0)); continue
            o.append((V(p[0], p[1], e), unit(V(-n[0] * .16 + j[0], -n[1] * (.16 if not lid else .06) + j[1], d)), l * (r.uniform(.94, 1.08) if l > .11 else r.uniform(.62, 1.16)) * (.42 if broke else 1), w * r.uniform(.86, 1.12), lerp(.86, .52, side), g))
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
        s.ball(bone, q - d * w * .4, (w * 1.66, w * 1.66, w * 1.9), .010); s.ring(bone, q + d * w * .85, w * 1.08, w * .34, d, .006)
def lining():
    s = Sculpt(.02); s.box('Body', (0, 0, Z(.300)), (.533, .333, .262), .05); s.ball(None, (0, -.03, Z(.70)), (.430, .245, .355), .05, op=1); gums(s, 'Body', LOWA, .578, 1, LOWER)
    # Room for the eyes when it is shut.
    for x, q, _ in EYES: s.ball(None, (x, LID[0] + .012, Z(LID[1] + .010)), q * 1.02, .012, op=1)
    # The floor of the mouth: two ropes of muscle that pull the tongue forward, a bridle between them, folds on either side; behind it, the way down.
    s.limb('Body', [(.075, -.235, Z(.53), .040), (.085, -.12, Z(.415), .052), (.060, .03, Z(.385), .060)], .025, sym=True); s.limb('Body', [(0, -.225, Z(.52), .012, .03), (0, -.13, Z(.45), .010, .05), (0, -.03, Z(.44), .012, .04)], .014)
    for i in range(3): s.limb('Body', [(.17 + i * .085, -.20 + i * .02, Z(.50 + i * .012), .020), (.19 + i * .085, -.06, Z(.430 + i * .030), .024), (.16 + i * .075, .12, Z(.44 + i * .032), .026)], .020, sym=True)
    s.limb('Body', [(.30, .24, Z(.56), .050), (.20, .22, Z(.49), .060), (.10, .16, Z(.44), .060)], .035, sym=True); s.limb(None, [(0, .20, Z(.575), .085, .060), (0, .24, Z(.46), .070, .055), (0, .25, Z(.30), .055, .045)], .030, op=1); s.ring('Body', (0, .215, Z(.525)), .088, .017, (0, -.45, 1), .014)
    for i in range(9): t = pi * (i / 8 - .5) * 1.6; s.line([V(sin(t) * .085, .215 + .07 * cos(t) - .02, Z(.54)), V(sin(t) * .15, .215 + .10 * cos(t) - .05, Z(.57))], .008, .007, sym=False)
    return s
def palate():
    s = Sculpt(.02); s.box('Lid', (0, 0, Z(.707)), (.525, .330, .098), .04); s.limb('Lid', [(-.50, 0, Z(.79), .27, .055), (.50, 0, Z(.79), .27, .055)], .04, wide=(0, 1, 0)); s.ball(None, (0, -.005, Z(.585)), (.420, .240, .185), .045, op=1); gums(s, 'Lid', UPA, .632, -1, UPPER)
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
        pts = [(*(q - d * w * 1.3), w * .86), (*(q + d * w * .3), w * .98)] + [(*(q + d * l * u + inn * l * .16 * u * u), max(.0009, w * (1.02 - .22 * u - (.78 if l > 3.9 * w else .34) * u ** 2.2))) for u in a[1:]]; m.append(swept([(*x[:3], x[3], x[3] * fl) for x in pts], 7 if w > .012 else 5, side))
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
    e = unit(TO[6] - TO[5]); t = TO[6] - e * .012; s.ball('Tongue6', t - e * .014, (.029, .030, .024), .010); out = [Piece.of('tongue', s.field(.0042), MAT['tongue'], 2700, s, dense=1.2)]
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
        P = np.array(rows); T = np.full((9, n), .008); T[:, 0] = T[:, -1] = .022; T[-1] = .011; u = np.tile(np.linspace(0, 1, n), 9); m = orient(sheet(P, T)); uu = np.concatenate([u, u]); q = cKDTree(m[0]); f = lambda v, q=q, uu=uu: (lambda k: {'Body': 1 - k, 'Lid': k})(uu[q.query(v)[1]]); out.append(Piece('cheek', *m, MAT['gum'], f, dense=.65))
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
    P = np.array(rows); T = np.full((17, n), .010); T[:, 0] = T[:, -1] = .020; u = np.tile(np.linspace(0, 1, n), 17); m = orient(sheet(P, T)); uu = np.concatenate([u, u]); q = cKDTree(m[0]); return [Piece('cheek', *m, MAT['maw'], lambda v: (lambda k: {'Body': 1 - k, 'Lid': k})(uu[q.query(v)[1]]), dense=.5)]
def roots():
    # Where it holds the box from outside: flesh laid over the rim, dividing, and going in again between the boards.
    s = Sculpt(.010); r = np.random.default_rng(5); seam = (.4065, .2135)
    def claw(b, at, n, t, wide, ends):
        at, n, t = V(*at), V(*n), V(*t); P = lambda u, h, o: at + t * u + n * o + V(0, 0, Z(h)); s.limb(b, [(*P(0, .588, -.062), wide * .9, .020), (*P(0, .612, -.028), wide * .85, .014), (*P(0, .612, .010), wide * .72, .010), (*P(0, .585, .024), wide * .60, .009), (*P(0, .540, .016), wide * .50, .007)], .010, wide=t, n=16); s.limb(b, [(*P(-wide * 2.1, .606, -.018), .004), (*P(-wide * 1.2, .609, -.006), .010, .014), (*P(0, .609, .004), .014, .018), (*P(wide * 1.3, .609, -.006), .010, .014), (*P(wide * 2.4, .606, -.020), .004)], .016, wide=(0, 0, 1), n=18)
        for u, v, k, w in ends: h = seam[k]; s.limb(b, [(*P(u * .4, .570, .022), w * 1.7, .008), (*P(u, .525, .012), w * 1.35, .0075), (*P(lerp(u, v, .55), lerp(.525, h, .5), .0105), w * .85, .0068), (*P(v * .97, h + .022, .0090), w * .62, .0055), (*P(v, h + .002, .002), w * .45, .006), (*P(v * 1.05, h - .003, -.016), w * .5, .006)], .013, wide=t, n=22); g = 1 if k else -1; s.limb(b, [(*P(lerp(u, v, .4), lerp(.525, h, .38), .0118), w * .7, .0065), (*P(lerp(u, v, .7) + g * .022, lerp(.525, h, .62), .0120), w * .52, .0058), (*P(v + g * .032, lerp(.525, h, .86), .0112), w * .32, .0042)], .007, wide=t, n=10)
    def torn(b, at, n, t, wide, long):
        # One as thick as a wrist, folded over the rim and torn off below: a stump, and the strips that are left of it.
        at, n, t = V(*at), V(*n), V(*t); P = lambda u, h, o: at + t * u + n * o + V(0, 0, Z(h)); s.limb(b, [(*P(0, .588, -.062), wide, .026), (*P(0, .620, -.028), wide * .98, .020), (*P(.002, .618, .010), wide * .88, .015), (*P(.004, .580, .026), wide * .74, .014), (*P(.008, .52, .022), wide * .66, .013), (*P(.004, .455, .017), wide * .52, .011), (*P(-.002, .415, .012), wide * .30, .007)], .010, wide=t, n=18)
        s.limb(b, [(*P(-wide * 1.9, .606, -.022), .005), (*P(-wide * 1.0, .612, -.006), .013, .018), (*P(wide * 1.0, .612, -.006), .013, .018), (*P(wide * 2.0, .606, -.022), .005)], .016, wide=(0, 0, 1), n=18)
        for u, h, w in ((-.62, .31, .0085), (-.28, .385, .0070), (.02, long, .0110), (.34, .40, .0060), (.66, .345, .0080)): s.limb(b, [(*P(u * wide * .8, .50, .020), w * 1.5, .009), (*P(u * wide, .43, .016), w * 1.2, .008), (*P(u * wide * 1.15 + .006, lerp(.43, h, .6), .0115), w, .006), (*P(u * wide * 1.25, h, .009), w * .35, .003)], .007, wide=t, n=14)
        for u in (-.5, -.12, .3, .62): s.line([P(u * wide, .60, .03), P(u * wide * .9, .53, .04), P(u * wide * .8, .44, .03)], .007, .006, sym=False)
    def vein(b, at, n, t, ways):
        # Threads no thicker than a finger, that part and part again; where two come near each other there is a skin between.
        at, n, t = V(*at), V(*n), V(*t); P = lambda u, h, o: at + t * u + n * o + V(0, 0, Z(h))
        for u0, u1, h, w in ways:
            s.limb(b, [(*P(u0, .590, -.050), w * 1.8, .012), (*P(u0, .611, -.020), w * 1.6, .011), (*P(u0, .608, .012), w * 1.3, .009), (*P(u0, .560, .022), w * 1.1, .008), (*P(lerp(u0, u1, .4), lerp(.56, h, .45), .0115), w * .85, .0070), (*P(u1, h, .0095), w * .45, .0048)], .008, wide=t, n=20); m = lerp(u0, u1, .4); g = 1 if u1 > u0 else -1; s.limb(b, [(*P(m, lerp(.56, h, .45), .0115), w * .6, .006), (*P(m - g * .020, lerp(.56, h, .72), .0105), w * .42, .005), (*P(m - g * .030, lerp(.56, h, .86), .009), w * .25, .0035)], .006, wide=t, n=10)
        u = [w[0] for w in ways]; s.limb(b, [(*P(min(u) - .03, .606, -.02), .004), (*P(min(u), .610, -.004), .009, .012), (*P(max(u), .610, -.004), .009, .012), (*P(max(u) + .03, .606, -.02), .004)], .012, wide=(0, 0, 1), n=14)
    F, S = -D / 2, W / 2
    torn('StringF', (-.445, F, 0), (0, -1, 0), (1, 0, 0), .060, .235); claw('StringF', (.440, F, 0), (0, -1, 0), (1, 0, 0), .042, ((-.024, -.050, 0, .0095), (.018, .030, 1, .0100)))
    vein('StringF', (.130, F, 0), (0, -1, 0), (1, 0, 0), ((-.030, -.062, .47, .0080), (.022, .040, .44, .0070)))
    vein('StringL', (S, -.205, 0), (1, 0, 0), (0, 1, 0), ((-.045, -.030, .36, .0085), (-.005, .030, .27, .0100), (.040, .072, .41, .0070))); claw('StringL', (S, .245, 0), (1, 0, 0), (0, 1, 0), .036, ((-.012, -.030, 0, .010), (.014, .026, 0, .009)))
    torn('StringR', (-S, -.190, 0), (-1, 0, 0), (0, 1, 0), .046, .30); vein('StringR', (-S, .215, 0), (-1, 0, 0), (0, 1, 0), ((-.030, -.055, .33, .0090), (.020, .035, .44, .0070))); return s
# ---- What is behind the boards --------------------------------------------------------------------------------------------------------
def gut():
    # Where the front has burst: wet muscle pressing out between the boards, and strings from board to board that hold it together.
    s = Sculpt(.016); r = np.random.default_rng(14)
    for z, x0, x1, w, o in ((.425, -.24, .42, .026, .020), (.392, -.20, .36, .030, .036), (.345, -.22, .40, .034, .022), (.290, -.24, .43, .034, .012), (.235, -.20, .44, .026, .012)): s.limb('Gut', [(x, -.338 - o * sin(pi * (x - x0) / (x1 - x0)) - .006 * sin(x * 37 + z * 50), Z(z + .010 * sin(x * 19 + z * 90)), w * (.78 + .22 * sin(x * 31 + z * 70))) for x in np.linspace(x0, x1, 15)], .012, n=30)
    for x, z, w in ((-.06, .40, .030), (.09, .405, .034), (.19, .38, .026), (.02, .33, .036)): s.ball('Gut', (x, -.362, Z(z)), (w * 1.3, w * .9, w), .014)
    out = [Piece.of('gut', s.field(.0042), MAT['gut'], 900, 'Gut', dense=.9)]; F = _F
    def string(a, b, w, sag=.0):
        # (bone, place on the shut chest) at either end; it lies between them where they have gone.
        P = [moved(V(*p), n, SHARE[n](np.array([p], float)) if n in SHARE else 1.)[0] for n, p in (a, b)]; d = P[1] - P[0]; P[0], P[1] = P[0] - unit(d) * .014, P[1] + unit(d) * .014; f = shared(P[0], P[1], a[0], b[0]); out.append(Piece('cord', *swept([(*(lerp(P[0], P[1], u) + V(0, sag * sin(pi * u), 0)), w * (1.75 - 1.15 * sin(pi * u) ** .6)) for u in np.linspace(0, 1, 8)], 5), MAT['string'], f, dense=.9))
    for x0, x1, w in ((-.150, -.120, .0085), (-.085, -.040, .0060), (-.050, -.062, .0045), (.075, .070, .0070), (.120, .160, .0080), (.185, .170, .0050)): string(('BoardU', (x0, F + .012, Z(.425))), ('BoardL' if x1 < 0 else 'BoardR', (x1, F + .010, Z(.388))), w, -.004)
    for z0, z1, w in ((.350, .325, .0075), (.300, .285, .0055), (.262, .275, .0070), (.375, .372, .0045)): string(('BoardL', (-.035, F + .010, Z(z0))), ('BoardR', (.072, F + .010, Z(z1))), w)
    for x, w in ((.10, .0065), (.21, .0080), (.16, .0045)): string(('BoardR', (x, F + .010, Z(.232))), ('Gut', (x - .03, -.372, Z(.205))), w)
    return out
def loot():
    # What was in the hands of those who opened it: coins trodden into the gum, and half a knife that has stayed in it.
    o = []; r = np.random.default_rng(12)
    for x, y, h, a in ((.262, -.252, .598, (.3, -.6, .8)), (.292, -.246, .594, (-.5, -.3, .8)), (-.338, -.240, .596, (.2, -.8, .6)), (-.200, -.244, .588, (-.3, -.5, .9))): o.append(lathe([(0, -.0016), (.0150, -.0016), (.0158, 0), (.0150, .0016), (.0118, .0010), (0, .0012)], (x, y, Z(h)), a, 12))
    a, b = V(-.108, -.300, Z(.606)), V(-.086, -.318, Z(.468)); k = [(*lerp(a, b, u), w, .0022 * (1.2 - u * .6)) for u, w in ((-.12, .0120), (.2, .0125), (.55, .0118), (.8, .0098), (1., .0012))]
    return [Piece('coins', *joined(*o), MAT['brass'], 'Body', dense=1.6), raised(Piece('knife', *swept(k, 6, (1, .1, 0)), MAT['blade'], 'Lid', dense=1.6), True)]
# ---- What carries it ------------------------------------------------------------------------------------------------------------------
def thigh(i):
    # Straight out through the broken board, sagging under its own meat.
    h, k = HIP[i], KNEE[i] - V(.010, 0, -.012); return [lerp(h, k, t) - V(0, 0, .022 * sin(pi * t)) for t in (0, .2, .4, .6, .8, 1.)]
BONE = (.058, .052, .046, .040, .034, .034); BULK = dict(FootL=1.12, FootR=1., HeelL=1.08, HeelR=.66)          # the right hind one has never grown
def toes(i):
    a = ANK[i]; f = unit(V(.22, -1, 0) if i == 0 else V(.45, -1, 0)); r = V(-f[1], f[0], 0); g = V(a[0], a[1], 0)
    return g, f, r, [(g + r * x * .45 + f * .015 + V(0, 0, .062), g + r * x + f * y + V(0, 0, .060), g + r * x * 1.75 + f * (y + .092) + V(0, 0, .020)) for x, y in ((-.056, .078), (.002, .112), (.058, .074))] + [(g - f * .02 + V(0, 0, .055), g - f * .066 + r * .006 + V(0, 0, .050), g - f * .110 + r * .008 + V(0, 0, .020))]
def shank():
    s = Sculpt(.014)
    for i in range(2):
        for sd_, m_ in (('L', V(1, 1, 1)), ('R', V(-1, 1, 1))):
            bulk = BULK[LEG[i][2] + sd_]; small = bulk < .8; a, b, c = [n + sd_ for n in LEG[i]]; wd = lambda o: {k_: (V(*x_) * m_ if k_ == 'wide' else x_) for k_, x_ in o.items()}
            limb = lambda bn, P, k_=None, **o: s.limb(bn, [(*(V(*p[:3]) * m_), *(q_ * bulk for q_ in p[3:])) for p in P], k_, **wd(o)); ball = lambda bn, p, q_, k_=None: s.ball(bn, V(*p) * m_, tuple(x_ * bulk for x_ in (q_ if not np.isscalar(q_) else (q_,) * 3)), k_)
            def muscle(bn, p, q_, w, t, at_, k_, wide, bow): s.muscle(bn, V(*p) * m_, V(*q_) * m_, w * bulk, t * bulk, at_, k_, V(*wide) * m_, V(*bow) * m_, sym=False)
            k, t = KNEE[i], ANK[i]; q = curve(np.array([(*p, r) for p, r in zip(thigh(i), BONE)]), 17); o = unit((k - HIP[i]) * (1, 1, 0)); u = V(0, 0, 1); sd = V(-o[1], o[0], 0); at = lambda x: V(*[np.interp(x * 16, range(17), q[:, j]) for j in range(3)]); ac = lambda x: unit(at(min(1, x + .05)) - at(max(0, x - .05))); nn = lambda x: unit(np.cross(sd, ac(x))) * (1 if np.cross(sd, ac(x)) @ (u + o * -.6) > 0 else -1)
            # The socket: a lip of torn flesh round the bone where the board has given way.
            s.ball('Body', (HIP[i] + V(.018, 0, -.005)) * m_, (.100, .104, .078), .03); e = V(.556, HIP[i][1] + (-.030 if i == 0 else .030), Z(.146)); s.limb('Body', [(*((e + V(.004 * sin(3 * t_), cos(t_) * .092, sin(t_) * .060)) * m_), .019 + .005 * sin(2 * t_ + i)) for t_ in np.linspace(0, 2 * pi, 15)], .014, n=28); limb(a, [tuple(x) for x in q], .02, n=17)
            # The muscles of the thigh, each with its own belly and its own string to the knee; the big one on top.
            for w, z, lo, hi, r in ((.0, .030, .20, .95, .047), (1.15, .036, .26, .93, .037), (-1.15, .036, .26, .93, .037), (2.5, .032, .22, .88, .036), (-2.5, .032, .22, .90, .034), (.3, .030, .02, .50, .032), (-1.9, .034, .02, .52, .031)):
                limb(a, [(*(at(x) + (nn(x) * cos(w) + sd * sin(w)) * z * bulk * (1 - .30 * v)), r * max(.22, sin(pi * min(1, .10 + v * .82)) ** 1.15)) for v in np.linspace(0, 1, 9) for x in (lerp(lo, hi, v),)], .004, n=14)
            for w in (.62, -.62, 1.85, -1.85): s.line([(at(x) + (nn(x) * cos(w) + sd * sin(w)) * .070 * bulk) * m_ for x in (.32, .5, .7, .86)], .008, .008 * bulk, sym=False)
            ball(a, k + V(0, 0, -.006) + sd * .016 * bulk, (.030, .030, .034), .010); ball(a, k + V(0, 0, -.006) - sd * .016 * bulk, (.030, .030, .034), .010); ball(a, k + (o * .026 + u * .016) * bulk, (.021, .021, .025), .007); d = unit(t - k); L = np.linalg.norm(t - k)
            O, SD, U = o * bulk, sd * bulk, u * bulk
            limb(b, [(*(k + d * .01), .036), (*lerp(k, t, .22), .028), (*lerp(k, t, .7), .021), (*t, .027)], .010); muscle(b, k - O * .024 + d * .02, t - O * .018 - d * L * .22, .050, .046, .30, .008, sd, -O * .024); muscle(b, k + SD * .024 + d * .02, t + SD * .014 - d * L * .30, .034, .034, .30, .007, o, SD * .014); muscle(b, k - SD * .024 + d * .02, t - SD * .014 - d * L * .30, .034, .034, .30, .007, o, -SD * .014)
            limb(b, [(*(k - O * .034 + d * L * .35), .010), (*(lerp(k, t, .7) - O * .038), .0085), (*(t - O * .038 + d * .015), .012)], .006); limb(b, [(*(k + O * .032 + d * .02), .014), (*(lerp(k, t, .35) + O * .031), .012, .008), (*(lerp(k, t, .7) + O * .024), .009, .006), (*(t + O * .020), .011)], .005)
            if small: ball(b, lerp(k, t, .48) + O * .026, (.034, .034, .044), .012); ball(b, lerp(k, t, .86) - O * .016, (.030, .030, .026), .010)          # broken once, and badly grown together
            g, f, r, TT = toes(i); limb(c, [(*t, .031, .033), (*(g + f * .010 + u * .066), .040, .036), (*(g + f * .055 + u * .054), .056, .024)], .012, wide=r)
            for n_, (p, x, e) in enumerate(TT):
                if small and n_ in (0, 3): x, e = lerp(p, x, .55), lerp(p, x, .62); limb(c, [(*p, .022), (*x, .024), (*e, .020)], .006, n=9); continue          # two toes it never had
                limb(c, [(*p, .022), (*(lerp(p, x, .6) + u * .010), .0165), (*x, .0215), (*(lerp(x, e, .5) + u * .004), .0145), (*e, .0165)], .006, n=13); limb(c, [(*(p + U * .018), .006), (*(x + U * .021), .006), (*(lerp(x, e, .8) + U * .014), .0045)], .005); ball(c, lerp(x, e, .55) - U * .010, (.016, .020, .012), .007)
            for j in range(4): p = lerp(TT[1][0], TT[1][1], j / 3) + u * .03; s.line([(p - r * .035) * m_, (p + r * .035) * m_], .006, .0025, sym=False)
    return s
def sinew():
    # What it hangs in: cords from the broken board to the thigh, drawn long.
    out = []; r = np.random.default_rng(8)
    for i in range(2):
        for c, m_ in (('L', V(1, 1, 1)), ('R', V(-1, 1, 1))):
            a = LEG[i][0] + c; bulk = BULK[LEG[i][2] + c]; q = curve(np.array([(*p, r_) for p, r_ in zip(thigh(i), BONE)]), 17); ax = unit(V(*q[12][:3]) - V(*q[6][:3])); y0 = HIP[i][1] + (-.028 if i == 0 else .028)
            for j, t in enumerate((-2.6, -1.5, -.4, .5, 1.45, 2.4)):
                t = t + r.uniform(-.2, .2); e0 = V(.557, y0 + cos(t) * .106, Z(.146) + sin(t) * .068); c_ = 7.5 + r.uniform(0, 4.5); p1 = V(*[np.interp(c_, range(17), q[:, k]) for k in range(3)]); w = e0 - p1; w = unit(w - ax * (w @ ax)); e1 = p1 + w * .070 * bulk; z = r.uniform(.0060, .0095) * lerp(1, bulk, .5); mid = lerp(e0, e1, .5) + V(.012, 0, 0)
                e0, e1, mid, w1, a1 = e0 * m_, e1 * m_, mid * m_, w * m_, ax * m_; out.append(Piece('cord', *swept([(*(e0 - V(.022 * m_[0], 0, 0)), z * 1.9), (*e0, z * 1.5), (*mid, z * .75), (*e1, z * 1.3), (*(e1 + a1 * .055 - w1 * .016 * bulk), z * .7)], 5, n=9), MAT['cord'], shared(e0, e1, 'Body', a), dense=.8))
    return out
def claws():
    out = []
    for i in range(2):
        g, f, r, T_ = toes(i); m = []; fewer = []
        for j, (p, q, e) in enumerate(T_): d = unit((e - q) * (1, 1, 0)); L = .070 if j < 3 else .050; m.append(swept([(*(e - d * .012 + V(0, 0, .008)), .0135, .0150), (*(e + d * .012 + V(0, 0, .011)), .0130, .0150), (*(e + d * L * .5 + V(0, 0, .010)), .0090, .0115), (*(e + d * L + V(0, 0, -.018)), .0012, .0012)], 7, np.cross(d, V(0, 0, 1)), 6)); fewer += [m[-1]] if j in (1, 2) else []
        out += [Piece('claw', *joined(*m), MAT['claw'], LEG[i][2] + 'L', dense=1.2), Piece('claw', *joined(*(fewer if BULK[LEG[i][2] + 'R'] < .8 else m)), MAT['claw'], LEG[i][2] + 'L', dense=1.2).mirrored()]
    return out
def build(size=2048, fine=.0046, layout=True):
    ln, pl, sk, rt = lining(), palate(), shank(), roots(); ps = timber(fine * 1.05) + iron(); ps.append(raised(Piece.of('maw', ln.field(fine), MAT['maw'], 3200, 'Body', dense=.74), False)); ps.append(raised(Piece.of('palate', pl.field(fine), MAT['palate'], 2700, 'Lid', dense=.80), True)); ps += [teeth(0), teeth(1)] + eyes() + lick() + cheeks() + back() + gut() + loot()
    ps.append(raised(Piece.of('roots', rt.field(fine * .8), MAT['root'], 2300, rt, dense=1.), False)); ps.append(Piece.of('legs', sk.field(fine * .92), MAT['sinew'], 5600, sk, dense=1.05)); ps += sinew() + claws()
    bind = Sculpt(.02); bind.P, bind.G, bind.B, bind.M = list(sk.P), list(sk.G), list(sk.B), list(sk.M); return Beast(NAME, B, ps, size, bind, .012, 5) if layout else ps
# ---- What it is made of ---------------------------------------------------------------------------------------------------------------
def oak(lid, along, face):
    # Sawn oak: every board its own colour and its own rings, drawn out long, bent round its knots; pores along the grain, silver where hands and
    # feet have been, blue-black round the iron (the tannin does that), dark at the foot from wet floors.
    a = 0 if along == 'x' else 1 if along == 'y' else 2; dark, worn, tan, grey, fresh = mats.H3('24170f'), mats.H3('947c5c'), mats.H3('191613'), mats.H3('6d675b'), mats.H3('8f7657'); K = [mats.H3(q) for q in ('70503a', '775034', '665444', '5e4631', '7b5b3a', '6a4a35')]
    def f(m):
        P = m['P']; Q = shut(P) if lid else P; x, y, h = Q[:, 0], Q[:, 1], Q[:, 2] - H0; N = m['N'] @ LIFT if lid else m['N']
        if lid and face == 'stave': rd = lambda b, a: np.mod(np.arctan2(b, a) + .5, 2 * pi) - .5; u = np.interp(rd(h - .60 - .02, -y), rd(PROF[:, 1] - .02, -PROF[:, 0]), _L); q = u * STAVES; w = q * .115
        elif lid: q = (y + .38) / .19; w = y
        else: q = np.interp(h, (.0255, .2135, .4065, .598), (0, 1, 2, 3)) if face != 'floor' else (y + .36) / .18; w = h
        i = np.clip(np.floor(q), 0, 9).astype(int); sd = np.where((y if face == 'plank' else h * 0 if face == 'stave' else x) > 0, 1, 0) * 4 + (20 if lid else 0) + (40 if along == 'y' else 0); k = (i * 7 + sd * 3) % 17; rnd = lambda c: np.modf(np.sin(k * 12.99 + c * 78.2) * 43758.5)[0] % 1.; s = Q[:, a]; depth = (np.abs(y) - .38 if face == 'plank' else np.abs(x) - .58) if not lid else h * 0
        # Each board is its own piece of a tree: some cut through the heart, with long pointed arches, some beside it, with straight lines; wide years or narrow.
        big = fbm(Q * 7, 4, 1); e = mats.edge(m, .12, .75); mid = (np.where(face == 'stave', (i + .5) * .115, (i - 1.5) * .19) if lid else np.array([.1175, .31, .503, .503])[np.clip(i, 0, 3)]); wob = fbm(np.stack([s * 1.7 + k * 3.1, w * 6, depth * 6 + k], 1), 3, 4); s0 = (rnd(1) - .5) * 1.0; ks = (rnd(3) - .5) * .8; kw = (rnd(2) - .5) * .11; dk = np.hypot((s - ks) * .40, w - mid - kw); has = (rnd(9) > .55); knot = smooth(dk, .017, .006) * has; bend = np.exp(-(dk / .036) ** 2) * has
        ww = w - mid + (rnd(4) - .5) * .07 + wob * .022; heart = rnd(8) > .42; R = np.where(heart, np.hypot(ww, .012 + .085 * np.abs(s - s0) + depth * .5), np.abs(ww + .30 + .03 * (s - s0) * (rnd(10) - .5))) + bend * .026; ring = (R * lerp(85, 165, rnd(5))) % 1.; late = smooth(ring, .25, .90) * smooth(ring, 1., .93)
        fine = fbm(np.stack([s * 9, w * 230, depth * 230 + k], 1), 3, 8); pore = smooth(fbm(np.stack([s * 8, w * 210, depth * 210 + k], 1), 2, 9), .20, .42) * (.35 + .65 * (1 - late)); stop = (.568 - np.abs(x)) if along == 'x' else (.335 - np.abs(y)) if along == 'y' else np.full_like(h, 9.)
        base = np.array(K)[(rnd(6) * 5.99).astype(int)]; c = mix(base, dark, np.clip(.10 + late * lerp(.30, .62, rnd(11)) + fine * .26 + big * .30, 0, 1)); c = c * (1 + (rnd(7) - .5) * .46)[:, None]
        # The ends drink and dry first: grey, and checked along the grain.
        end = smooth(stop, .13, .01) * np.clip(.55 + big * 1.4 + (rnd(12) - .5) * .8, 0, 1); check = smooth(fbm(np.stack([s * 3.2 + k, w * 105, depth * 60], 1), 2, 12), .16, .27) * np.clip(end * 1.3, 0, 1); c = mix(c, grey * (.72 + .5 * fine)[:, None], end * .62); c = mix(c, dark * .35, check * .9)
        c = mix(c, dark * .55, np.clip(knot * .85 + pore * .34, 0, .9))
        rub = np.clip(e * .75 + smooth(N[:, 2], .3, .95) * lid * np.clip(.35 + big * 1.2, 0, 1) * .55 + smooth(h, .52, .60) * (not lid) * smooth(abs(x), .34, .10) * .35, 0, .85); c = mix(c, worn * (.92 + .5 * fine)[:, None], rub * (1 - pore * .6))
        iron_ = smooth(np.minimum(np.abs(np.abs(x) - .30) - .037, np.abs(np.abs(x) - .55) - .036) if along == 'x' else np.abs(np.abs(y) - .36) - .034, .022, .0) * (h > .06) * (face != 'lidend'); nails = np.min([np.hypot(np.abs(x) - (.30 + g * .19), (h - z - e_ * hh * .55) * np.where(h < z + e_ * hh * .55, .30, 1.3)) for g in (1, -.55) for z, hh in ROWS for e_ in (-1, 1)], 0) if (face == 'plank' and not lid) else 9.; st = np.clip(np.maximum(iron_ * .55, smooth(nails, .020, .006) * .75) * (.75 + big * 1.4), 0, .85); c = mix(c, tan, st * .8)
        foot = smooth(h, .13, .02) * np.clip(.55 + big * 1.5, 0, 1) * (not lid); c = mix(c, mats.H3('1d1812'), foot * .75); crk = mats.pit(m, .15, .8); c = mix(c, dark * .30, np.clip(crk * .9 + mats.grime(m, .75), 0, .95))
        rw = np.asarray(m.get('raw', h * 0)); fib = fbm(np.stack([s * 2.0 + k, w * 75, depth * 75], 1), 2, 15); raw = smooth(rw + fib * .8 * (rw > .01), .34, .85); c = mix(c, fresh * np.clip(.85 + .9 * fib - .35 * late, .35, 1.25)[:, None], raw * .80)
        # Next to what lives in it the wood has drunk: dark, reddish, wet.
        o_ = np.sign(y) * N[:, 1] if face == 'plank' else np.sign(x) * N[:, 0] if face in ('end', 'lidend') else (N[:, 1] * y + N[:, 2] * (h - .62)) / np.maximum(np.hypot(y, h - .62), 1e-6); inn = np.maximum(smooth(-o_, .15, .7), smooth(np.minimum(np.abs(h - .600), 9), .020, .004) * np.clip(.4 + big * 1.6, 0, 1) * .6); inn = np.clip(inn * (.8 + big), 0, 1); c = mix(c, c * V(.55, .26, .22) * 1.0, inn * .85); return dict(col=c, rough=np.clip(.80 - .20 * rub + .12 * fine - .10 * late - .35 * inn + .06 * st, .25, .97), H=.0007 * fine - .0009 * pore - .0008 * late + .0011 * knot * (1 - late) - .0022 * check + .0022 * raw * fib)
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
    P = m['P']; low = smooth(P[:, 2], .26, .05); n = fbm(P * 24, 4, 3); fib = fbm(P * (190, 190, 34), 3, 8); ax = np.abs(P[:, 0]); t = np.maximum(smooth(m['cv'], .12, .55) * smooth(P[:, 2], .56, .42) * smooth(ax, .60, .72), .75 * smooth(ax, .76, .84) * smooth(P[:, 2], .46, .56) * smooth(m['cv'], -.1, .5)); t = np.maximum(t, .55 * smooth(fbm(P * (52, 52, 9), 3, 17), .16, .34) * smooth(ax, .60, .68) * (P[:, 2] > .40)); o['col'] = mix(o['col'], mats.H3('2a0a0a'), smooth(ax, .64, .56) * .55); o['col'] = mix(o['col'], mats.H3('a07c66'), np.clip(t * .52, 0, .6)); o['col'] = mix(o['col'], mats.H3('241713') * (1 + n)[:, None], np.clip(low * .80 + n * .3, 0, .88)); o['H'] = o['H'] + .0007 * fib; o['col'] = o['col'] * (1 + .24 * fib)[:, None]; o['rough'] = np.clip(np.asarray(o['rough']) + .30 * low, .1, .95)
def _tooth(m):
    d = np.minimum(GUM[0].query(m['P'])[0], GUM[1].query(m['P'])[0]); root = smooth(d, .072, .016); n = fbm(m['P'] * 40, 3, 2); g = fbm(m['P'] * (260, 260, 40), 3, 5); c = np.clip(root * 1.0 + n * .45 + (1 - m['ao']) * .6 - .12, 0, 1); return dict(col=mix(mix(mats.H3('c4b48c'), mats.H3('8f6f3e'), np.clip(c * 2, 0, 1)), mats.H3('3e2617'), np.clip(c * 1.7 - .7, 0, 1)) * (1 + .15 * g)[:, None], rough=.26 + .22 * c, H=.0003 * g - .0004 * smooth(abs(g), .05, 0))
def lit(f, least):
    # In the gap of the boards: enough light finds its way to show that it is wet and alive.
    def g(m): o = f(m); o['ao'] = np.clip(least / np.maximum(m['ao'], .06), 1, 6) * o.get('ao', 1.); return o
    return g
GUM = [cKDTree(np.array([(p[0], p[1], Z(p[2])) for p, d, *_ in LOWER if d is not None])), cKDTree(np.array([up((p[0], p[1], Z(p[2]))) for p, d, *_ in UPPER if d is not None]))]
MAT = dict(plank=oak(False, 'x', 'plank'), end=oak(False, 'y', 'end'), stave=oak(True, 'x', 'stave'), lidend=oak(True, 'z', 'lidend'), iron=mats.metal('3f3a35', .46, .22, '1a1613', '4a2b1a', 1.5), nails=mats.metal('3d3834', .55, .30, '171310', '4d2d1a', 1.2), brass=mats.metal('7d6238', .32, .38, '2e2110', '3a3520', 1.), blade=mats.metal('77736a', .62, .40, '2a2522', '5e3219', 1.), bone=mats.bone('a8987a', '4a2c22', 1.2), tooth=_tooth, horn=mats.plain('6e5a44', .35), claw=mats.plain('17110f', .30), spit=mats.plain('8d7a72', .10),
    gum=wet(mats.flesh('6e2b2c', '2a0c0e', '9c5450', veins=.5, wet=.8, floor=-1)), meat=wet(mats.flesh('6a2323', '260a0b', '8f4038', veins=.3, wet=.7, floor=-1)), gut=lit(wet(mats.flesh('8c3030', '3a0d0e', 'b0584c', veins=.5, wet=.9, floor=-1), .6), .62), string=lit(wet(mats.flesh('a87866', '4a1c18', 'c8a48e', veins=.2, wet=.7, floor=-1)), .7), lidskin=wet(mats.flesh('5c2a28', '260e0e', '87504a', veins=.6, wet=.6, floor=-1)), maw=wet(mats.flesh('6c2729', '24090c', '99504c', '7d3a3c', warts=.2, veins=.8, wet=.9, floor=-1, scale=1.3, extra=hold)), palate=wet(mats.flesh('743034', '2a0c10', 'a05a56', '7a3638', veins=.7, wet=.9, floor=-1, scale=1.2, extra=hold2)),
    tongue=wet(mats.flesh('7c3638', '34100f', 'a8645f', '8a4644', warts=.5, veins=.4, wet=.95, floor=-1)), root=wet(mats.flesh('66292a', '260c0d', '935048', veins=.9, wet=.6, floor=-1)), sinew=wet(mats.flesh('582422', '220d0c', '8f5046', '6c332d', warts=.12, veins=.8, wet=.42, floor=-1, extra=strung)), cord=wet(mats.flesh('8a5c4e', '3a1512', 'b08a76', veins=.2, wet=.6, floor=-1)))
def _eye(k):
    # Yellowed white, a dull amber ring, and a pupil that lies on its side like a goat's: it sees the whole room without moving.
    C = np.array([up((x, LID[0], Z(LID[1]))) for x, q, j in EYES if j == k]); L = np.array([LIFT @ unit(LOOK(x)) for x, q, j in EYES if j == k]); r = np.array([q for x, q, j in EYES if j == k]); X = np.array([unit(np.cross(l, (0, 0, 1.))) for l in L]); white, iris, rim = mats.H3('b3a284'), mats.H3('a87424'), mats.H3('2b1a0c')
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
    # For thigh, shin and foot of a left leg: how each is turned when it is put away. The thigh points at its hole, the shin lies back beside it.
    h, k, t = HIP[i], KNEE[i], ANK[i]; g = -1 if i == 0 else 1; sd = unit(np.cross(k - h, t - k)); f = toes(i)[1]; fr = lambda d, n: np.stack([unit(d), unit(np.cross(n, d)), unit(n)], 1); to = lambda d0, n0, d1, n1: fr(d1, V(*n1) - unit(d1) * (V(*n1) @ unit(d1))) @ fr(d0, n0).T
    n = V(0, np.sign(sd[1]), 0); return [to(k - h, sd, V(1, .02 * g, -.04), n), to(t - k, sd, V(-1, -.24 * g, .02), n), to(f, V(0, 0, 1), V(-1, .05 * g, .10), V(.1, 0, 1))]
AWAY = .50                                  # how far the hip is drawn in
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
                n = [x + q for x in LEG[i]]; Rb = Rs['Body']; at = Ts[n[0]] + Rb @ V(-g * AWAY * smooth(w0, .42, 1.), 0, 0)
                for j, x in enumerate(n):
                    w = min(1., w0 / .5); w = w if j == 0 else 1 - (1 - w) ** 2.4          # it comes out knee first, the shin beside the thigh, and only then unfolds
                    F_ = FOLD[i][j] if g > 0 else FLIP @ FOLD[i][j] @ FLIP; X = Rb.T @ Rs[x]; Rs[x] = Rb @ (X @ part(X.T @ F_, w)); Ts[x] = at
                    if j < 2: at = at + Rs[x] @ (B[n[j + 1]][0] - B[x][0])
        # The box itself: 'shut' 1 is a chest with nothing wrong with it, 0 as it stands when awake, less than nothing swollen. 'flap': the boards the legs come out by.
        Rb = Rs['Body']; val = lambda n, d=0.: float(np.ravel(c.get(n, d))[0]); a, f_ = 1 - val('shut'), 1 - val('flap')
        for b, (p, turn_, m) in SPRUNG.items():
            u_ = f_ if b[:4] == 'Flap' else a
            if m is None: Rs[b] = Rb @ (part(TURN[b], u_) if u_ >= 0 else np.eye(3)) @ TURN[b].T
            else: Ts[b] = Ts[b] + Rb @ (m * (u_ - 1))
        # One hinge has let go: the lid hangs from the other, turned aside.
        hg = np.asarray(c.get('Hang', (0, 0, 0)), float)
        if np.abs(hg).max() > .01:
            Q_ = Rb @ rz(radians(hg[1])) @ ry(radians(hg[2])) @ rx(radians(hg[0])) @ Rb.T; o_ = Tb + Rb @ (V(.30, .385, Z(.60)) - B['Body'][0])
            for b in ('Lid', 'LidTip', 'BlinkU', 'BlinkD'): Rs[b], Ts[b] = Q_ @ Rs[b], o_ + Q_ @ (Ts[b] - o_)
        return Rs, Ts
    R.pose = pose; k = .42; rest = {**{q: (0, 0, 0) for q in st}, 'Draw': (.55, 0, 0), 'Body': (0, 0, -.06), 'Lid': (22, 0, 0), **lie(.55, (.17, .37), (.135, .495), (.04, .580), (-.085, .605), (-.195, .560), (-.235, .445), (-.16, .37))}
    four = dict(FootL=.0, HeelR=.08, FootR=.5, HeelL=.58); bound = dict(FootL=.06, FootR=.18, HeelL=.56, HeelR=.66)
    dead = {'Body': (.02, .04, -.205), 'Core': (3, 6, -6), 'Lid': (-66, 0, 0), 'FootL': (.14, -.10, .035), 'FootR': (-.10, -.20, .035), 'HeelL': (.16, .10, .035), 'HeelR': (-.12, .16, .035), 'FootL.turn': (20, 30, 20), 'FootR.turn': (25, -30, -20), 'HeelL.turn': (10, 60, 30), 'HeelR.turn': (10, -70, -30), **lie(.90, (.16, .37), (.08, .56), (-.07, .70), (-.26, .755), (-.42, .66), (-.475, .47), (-.49, .29))}
    fallen = lambda w: w.posture(side=1, drop=.66, nod=5., lean=8., turn=-5., give=.30, keep=.06, slip=.24, length=1.9, pose={'Lid': (-34, 0, 0), 'Hang': (0, -17, -15), 'shut': (-.55, 0, 0), 'FootL.turn': (0, 30, 0), 'HeelL.turn': (0, -20, 0), **lie(1.12, (.16, .37), (.07, .56), (-.10, .685), (-.32, .700), (-.47, .56), (-.53, .30), (-.72, .05))},
        stir={'Lid': {.22: (-9, 0, 0), .34: (3, 0, 0), .42: (-2, 0, 0), .8: (0, 0, 0)}, 'Hang': {.24: (0, 3, 2), .36: (0, -2, -3), .5: (0, 0, 0)}, 'shut': {.26: (-.5, 0, 0), .45: (.2, 0, 0), .70: (-.35, 0, 0), .85: (0, 0, 0)}, 'Tongue5': {.3: (0, 9, 0), .6: (0, -7, 0), .8: (0, 0, 0)}, 'Tongue6': {.35: (0, 14, 0), .65: (0, -12, 0), .85: (0, 0, 0)}})
    w = Walker(R, STRIKES, SPEED, k, 'Core', 'Lid', (four, .62, .10, 25, .50), (bound, .42, .15, 40, .40), ('FootL', 'FootR'), tail=('Tongue3', 'Tongue4', 'Tongue5', 'Tongue6'), rest=rest, dead=dead, fall={'Idle': 1}, heavy=1.1, bob=1.4, roll=1.3, gallop=.85, look=.3, broken=fallen); w.common(); C, go, v, b = R.clip, w.go, w.v, w.b; o = lambda x, y, z: v('Body', (x, y, z))
    def lips(n, a): return lambda u: {'shut': V(-.16 * (1 - cos(2 * pi * n * u)), 0, 0), 'Lid': V(-a * .5 * (1 - cos(2 * pi * n * u)), 0, 0), 'Body': V(0, 0, -.006 * (1 - cos(2 * pi * n * u))), 'Core': V(.8 * wave(u, n), 0, 0), **{f'Tongue{i}': V(2.5 * wave(u, n, .1 * i), 5 * wave(u, 1, .13 * i), 0) for i in range(2, 7)}}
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
    rise = {'Draw': (.74, 0, 0), 'Tongue1': (-16, 0, 0), 'Tongue2': (-20, 0, 0), 'Tongue3': (-22, 0, 0), 'Tongue4': (-4, 0, 0), 'Tongue5': (34, 0, 0), 'Tongue6': (46, 0, 0)}
    go('Lash', {'Body': {a * .3: o(0, .06, -.07), a * .72: o(0, .15, .10), a - .04: o(0, .16, .11), a + q * .6: o(0, -.14, .04), e: o(0, -.16, .03), e + .20: o(0, .10, -.02)}, 'Core': {a * .3: (3, 0, 0), a * .72: (-25, 0, 0), a - .04: (-27, 0, 0), a + q * .6: (5, 0, 0), e: (5, 0, 0), e + .20: (-8, 0, 0)}, 'shut': {a * .25: (.35, 0, 0), a * .7: (-1.5, 0, 0), a - .03: (-1.8, 0, 0), a + q: (.5, 0, 0), e + .2: (-.2, 0, 0)}, 'Lid': {a * .25: (16, 0, 0), a * .65: (-44, 0, 0), a - .03: (-52, 0, 0), a + q * .6: (-26, 0, 0), e + .05: (-28, 0, 0), e + .24: (22, 0, 0), e + .34: (16, 0, 0)}, **tongue((a * .25, coil), (a * .7, rise), (a - .04, rise), (a + q * .6, line()), (e + .03, line()), (e + .22, coil), (e + .34, coil)),
        **{f'Foot{c}': {a * .28: v('Foot' + c), a * .5: v('Foot' + c, (s * .05, -.03, .10)), a * .72: v('Foot' + c, (s * .12, -.06, .0)), e + .16: v('Foot' + c, (s * .12, -.06, 0)), e + .28: v('Foot' + c, (s * .05, -.03, .06)), e + .40: v('Foot' + c)} for c, s in (('L', 1), ('R', -1))}})
    a, q, e, L = w.T('Thrash'); wide = lambda s, lag: {'Draw': (1.05, 0, 0), 'Tongue1': (12, s * 34, 0), 'Tongue2': (4, s * 16 + lag, 0), 'Tongue3': (4, s * 12 + lag, 0), 'Tongue4': (-14, s * 8 + lag, 0), 'Tongue5': (-16, s * 6 + lag, 0), 'Tongue6': (-8, lag, 0)}
    go('Thrash', {'Body': {a * .7: o(.05, .06, -.02), a + q * .5: o(0, -.12, .0), e: o(-.05, -.08, 0)}, 'Core': {a * .7: (-6, 22, 5), a: (-4, 24, 5), a + q * .5: (2, 0, 0), e: (0, -24, -5), e + .12: (-2, -26, -5)}, 'Lid': {a * .6: (-10, 0, 0), a: (-30, 0, 0), e + .05: (-32, 0, 0), e + .3: (14, 0, 0)}, **tongue((a * .6, wide(1, 10)), (a, wide(1.1, 14)), (a + q * .5, wide(0, 12)), (e, wide(-1.1, -4)), (e + .10, wide(-1.2, -14)), (e + .34, coil)), 'FootR': w.step('FootR', a * .1, a * .5, (-.10, -.05, 0), e + .3, .12, L - .02)})
    a, q, e, L = w.T('Slam'); hi = lambda c, s, y, z: v(c, (s * -.02, y, z))
    go('Slam', {'Body': {a * .25: o(0, .10, -.12), a * .75: o(0, .26, .20), a - .04: o(0, .20, .23), a + q * .7: o(0, -.28, -.10), e + .14: o(0, -.28, -.12), e + .34: o(0, -.10, .0)}, 'Core': {a * .25: (6, 0, 0), a * .75: (-44, 0, 0), a - .04: (-46, 0, 0), a + q * .7: (12, 0, 0), e + .14: (12, 0, 0)}, 'Lid': {a * .25: (20, 0, 0), a * .75: (-20, 0, 0), a - .04: (-30, 0, 0), a + q * .7: (28, 0, 0), e + .06: (10, 0, 0), e + .2: (24, 0, 0)}, **{f'Foot{c}': {a * .28: v('Foot' + c), a * .75: hi('Foot' + c, s, .06, .78), a - .04: hi('Foot' + c, s, -.10, .86), a + q * .7: v('Foot' + c, (s * -.16, -.50, 0)), e + .26: v('Foot' + c, (s * -.16, -.50, 0)), L - .14: v('Foot' + c, (s * -.08, -.24, .08)), L - .02: v('Foot' + c)} for c, s in (('L', 1), ('R', -1))}, **{f'Foot{c}.turn': {a * .32: (0, 0, 0), a * .75: (-40, 0, 0), a: (-50, 0, 0), a + q * .7: (0, 0, 0)} for c in 'LR'}, **tongue((a * .75, gape), (a, gape), (a + q, coil), (e + .3, coil))})
    a, q, e, L = w.T('Buck')
    # Its hind end is thrown round from its left to its right as it kicks, for there is no telling on which side of it somebody stands.
    ks = [(a, -34., 1.02, .40), (a + q * .25, -26., 1.20, .60), (a + q * .5, 0., 1.24, .64), (a + q * .8, 36., 1.28, .60), (e + .02, 50., 1.22, .52)]; far = lambda c, s, y, r, z: v('Heel' + c, tuple(rz(radians(y)) @ V(s * .15, r, 0) - ANK[1] * (s, 1, 0) + V(0, 0, z)))
    go('Buck', {'Body': {a * .6: o(0, .10, -.12), a: o(0, -.04, .04), a + q * .5: o(0, -.12, .16), e: o(0, -.12, .14), e + .2: o(0, .02, -.08)}, 'Core': {a * .6: (-6, -24, 0), **{t: (8 if k == 0 else 28, y * 1.05, 0) for k, (t, y, r, z) in enumerate(ks)}, e + .24: (-4, 8, 0)}, 'Lid': {a * .6: (24, 0, 0), a + q * .6: (-26, 0, 0), e + .2: (30, 0, 0), e + .3: (12, 0, 0)}, **{f'Heel{c}': {a - .12: v('Heel' + c), **{t: far(c, s, y, r, z) for t, y, r, z in ks}, e + .20: v('Heel' + c, (s * -.05, .10, .10)), e + .28: v('Heel' + c)} for c, s in (('L', 1), ('R', -1))}, **{f'Heel{c}.turn': {a: (30, -30, 0), a + q * .5: (90, 0, 0), e: (90, 34, 0), e + .2: (10, 0, 0)} for c in 'LR'}, **tongue((a * .6, coil), (a + q, gape), (e + .2, st))})
    a, q, e, L = w.T('Gulp'); chew = [e + .14, e + .26, e + .38]; ld = {a * .3: (20, 0, 0), a * .7: (-60, 0, 0), a - .02: (-72, 0, 0), a + q * .7: (OA, 0, 0), e + .08: (OA, 0, 0)}; [ld.update({t - .05: (24, 0, 0), t: (36, 0, 0)}) for t in chew]
    go('Gulp', {'Body': {a * .3: o(0, .10, -.14), a * .75: o(0, .16, .16), a - .05: o(0, -.02, .26), a + q * .7: o(0, -.36, -.08), e + .08: o(0, -.36, -.12), e + .42: o(0, -.10, .06)}, 'Core': {a * .3: (4, 0, 0), a * .75: (-34, 0, 0), a - .05: (-26, 0, 0), a + q * .7: (20, 0, 0), e + .08: (20, 0, 0), e + .30: (2, 4, 2), e + .42: (-20, 0, 0), e + .52: (-16, 0, 0)}, 'Lid': ld, **tongue((a * .3, coil), (a * .7, gape), (a, line(0, -10)), (a + q * .7, coil), (L - .12, coil)), **{f'Foot{c}': {a * .34: v('Foot' + c), a * .75: v('Foot' + c, (s * .06, -.06, .46)), a - .04: v('Foot' + c, (s * .08, -.22, .46)), a + q * .8: v('Foot' + c, (s * .04, -.30, 0)), e + .34: v('Foot' + c, (s * .04, -.30, 0)), L - .14: v('Foot' + c, (0, -.15, .08)), L - .03: v('Foot' + c)} for c, s in (('L', 1), ('R', -1))}})
    a, q, e, L = w.T('Crash'); fold = lambda c, s, i: (s * -.34, (.10, -.16)[i], .0)
    go('Crash', {'Body': {a * .4: o(0, .10, -.20), a * .62: o(0, .10, -.21), a - .12: o(0, 0, .60), a + q * .1: o(0, -.04, .62), a + q * .8: o(0, -.04, -.31), e + .06: o(0, -.04, -.31), e + .14: o(0, -.04, -.27), e + .24: o(0, -.04, -.30)}, 'Core': {a * .5: (-8, 0, 0), a - .1: (-22, 0, 0), a + q * .1: (4, 0, 0), a + q * .8: (0, 0, 0), e + .12: (0, 0, 4), e + .22: (0, 0, -2)}, 'Lid': {a * .3: (-10, 0, 0), a * .5: (OA, 0, 0), a + q * .8: (OA, 0, 0), e + .05: (8, 0, 0), e + .16: (34, 0, 0), e + .3: (20, 0, 0)}, **tongue((a * .5, coil), (e + .2, coil)), **{f'{n}{c}': {a * .66: v(n + c), a - .14: v(n + c, (s * -.30, (.12, -.14)[i], .62)), a + q * .1: v(n + c, (s * -.12, (.0, .0)[i], .78)), a + q * .8: v(n + c, (s * .13, (-.12, .10)[i], .03)), e + .22: v(n + c, (s * .13, (-.12, .10)[i], .0)), L - .10: v(n + c, (s * .05, 0, .05)), L - .01: v(n + c)} for i, n in enumerate(('Foot', 'Heel')) for c, s in (('L', 1), ('R', -1))}})
    # ---- The chest it passes for: shut, on the floor, everything folded away inside -------------------------------------------------------
    hid = {'Body': (0, 0, -H0), 'Core': (0, 0, 0), 'Lid': (OA, 0, 0), **coil, **IN, 'shut': (1., 0, 0), 'flap': (1., 0, 0)}
    for n, i, c, s in LEGS: hid[f'fold{i}{c}'] = (1., 0, 0)
    out = {**{f'fold{i}{c}': (0., 0, 0) for n, i, c, s in LEGS}, 'shut': (0., 0, 0), 'flap': (0., 0, 0)}; st0 = {**st, **out}
    C('Dormant', 1., None, None, loop=True, base=hid); h = lambda c, d=(0, 0, 0): v(c, d, hid)
    C('Shiver', .55, {'Lid': {.1375: h('Lid', (-4, 0, 0)), .2: h('Lid', (0, 0, 0)), .27: h('Lid', (-5, 0, 0)), .33: h('Lid'), .39: h('Lid', (-2.5, 0, 0)), .45: h('Lid')}, 'Core': {.1375: (0, 0, 0), .19: (0, .8, .7), .25: (0, -.9, -.8), .31: (0, .7, .5), .38: (0, -.4, -.3), .46: (0, 0, 0)}, 'BlinkU': {.13: IN['BlinkU'], .20: (4, 0, 0), .33: (4, 0, 0), .40: IN['BlinkU']}, 'BlinkD': {.13: IN['BlinkD'], .20: (-4, 0, 0), .33: (-4, 0, 0), .40: IN['BlinkD']}}, base=hid)
    L = 1.; go_ = {}
    for n, i, c, s in LEGS: t = .12 + .02 * i + .03 * (s < 0); go_[f'fold{i}{c}'] = {t: (1., 0, 0), t + .11: (.46, 0, 0), t + .25: (0., 0, 0)}; go_[n + c] = {.0: v(n + c, (s * .10, 0, .14)), t + .25: v(n + c, (s * .10, 0, .10)), .47: v(n + c, (s * .08, 0, 0)), .80: v(n + c, (s * .08, 0, 0)), .90: v(n + c, (s * .03, 0, .05)), .97: v(n + c)}
    C('Reveal', L, {**go_, 'flap': {.10: (1., 0, 0), .17: (.0, 0, 0)}, 'shut': {.30: (1., 0, 0), .46: (.55, 0, 0), .54: (.70, 0, 0), .66: (-.9, 0, 0), .84: (-.2, 0, 0)}, **{k: {.10 if k[0] == 'B' else .24: IN[k], .16 if k[0] == 'B' else .50: OUT[k]} for k in IN}, 'Body': {.08: (0, 0, -H0), .22: (0, .02, .13), .34: (0, .02, .17), .48: (0, .04, -.10), .66: (0, .06, .06), .84: (0, .03, .04)}, 'Core': {.1: (0, 0, 0), .16: (0, 3, 3), .24: (-6, -4, -3), .48: (4, 0, 0), .66: (-18, 0, 0), .84: (-12, 0, 0)}, 'Lid': {.06: h('Lid'), .12: h('Lid', (-14, 0, 0)), .17: h('Lid', (-2, 0, 0)), .34: (-20, 0, 0), .48: (18, 0, 0), .66: (-52, 0, 0), .72: (-46, 0, 0), .78: (-54, 0, 0), .86: (-40, 0, 0)}, **{t: {.40: coil[t], .68: gape[t], .84: gape[t]} for t in coil}}, start=hid, end=st0)
    rest0 = {**rest, **out}; bk = {}
    for n, i, c, s in LEGS: t = .42 + .03 * i + .04 * (s < 0); bk[f'fold{i}{c}'] = {t: (0., 0, 0), t + .15: (.44, 0, 0), t + .30: (1., 0, 0)}; bk[n + c] = {t: v(n + c, (s * .06, 0, 0), rest), t + .12: v(n + c, (s * .04, 0, .10), rest)}
    C('Settle', 1.3, {**bk, 'flap': {.72: (0., 0, 0), .86: (1., 0, 0)}, 'shut': {.12: (0., 0, 0), .34: (-.5, 0, 0), .62: (1., 0, 0)}, **{k: {.85 if k[0] == 'B' else .10: OUT[k], .97 if k[0] == 'B' else .62: IN[k]} for k in IN}, 'Body': {.30: (0, 0, -.12), .46: (0, 0, .08), .60: (0, 0, .11), .70: (0, 0, .02), .84: (0, 0, -H0), .92: (0, 0, -H0 + .016), 1.00: (0, 0, -H0)}, 'Core': {.3: (-3, 5, 0), .6: (2, -4, 2), .9: (0, 0, 0), 1.02: (0, 0, 1.5), 1.12: (0, 0, 0)}, 'Lid': {.25: (-8, 0, 0), .55: (4, 0, 0), .92: h('Lid', (-12, 0, 0)), 1.0: h('Lid'), 1.06: h('Lid', (-4, 0, 0)), 1.13: h('Lid')}, **{t: {.5: coil[t]} for t in coil}}, start=rest0, end=hid)
    return R
STAGE = dict(eye=V(-2.4, -3.0, 1.9), at=V(0, -.1, .62), wide=2.9)
SHOTS = [((-2.0, -3.0, 1.9), (0, -.1, .68), 2.1), ((-4, -.01, .95), (0, -.1, .68), 2.1), ((0, -4, 1.5), (0, 0, .68), 2.1), ((.55, -2.2, 1.65), (.0, -.12, .95), 1.15), ((2.2, 3, 1.9), (0, .05, .65), 2.1), ((-1.0, -3, 1.3), (-.55, -.3, .42), .95)]
FRONT = .40; STAND = ('Guard', .3)
