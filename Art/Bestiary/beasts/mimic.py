# The Mimic: a treasure chest that something has moved into. The coffer is the dungeon's own (Art/Cathedral/more.py: same planks, bands and rivets,
# so it can pass for one), grown through with sinew; four wet, plated legs folded up inside; a double row of teeth, a hooked tongue, and what it last ate.
# Shut, it is a chest to the finger's breadth. Bound with the lid thrown open OA degrees.
import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'forge'))
from parts import *
import mats
import calm
from walker import *
NAME = 'Mimic'
W, D, H0, OA = 1.16, .76, .31, 38          # how wide and deep, how high its floor is carried, how far open it is bound
HG = V(0, .385, H0 + .60); LIFT = rx(-radians(OA)); up = lambda p: HG + LIFT @ (np.asarray(p, float) - HG)
HIP = [V(.44, -.22, .37), V(.44, .22, .37)]; KNEE = [V(.80, -.38, .55), V(.80, .40, .57)]; ANK = [V(.86, -.47, .115), V(.88, .47, .115)]
LEG = [('Thigh', 'Shin', 'Foot'), ('Haunch', 'Calf', 'Heel')]
TO = [V(0, .10, .66), V(0, -.06, .84), V(0, -.28, .965), V(0, -.50, .975), V(0, -.72, .90), V(0, -.93, .80), V(0, -1.13, .72)]
B = dict(Rig=(V(0, 0, 0), None), Core=(V(0, 0, H0), 'Rig'), Body=(V(0, 0, H0), 'Core'), Lid=(HG, 'Body'), LidTip=(up((0, -.385, H0 + .60)), 'Lid'))
for i in range(6): B[f'Tongue{i + 1}'] = (TO[i], 'Body' if i == 0 else f'Tongue{i}')
B['TongueTip'] = (TO[6], 'Tongue6')
# What gives it away folds in when it hides: its strings go back over the lip, and the eye in the lock closes.
B['StringF'] = (V(0, -.385, H0 + .606), 'Body'); B['StringL'], B['StringR'] = ((V(s * .580, 0, H0 + .606), 'Body') for s in (1, -1))
for q, g in (('L', V(1, 1, 1)), ('R', V(-1, 1, 1))):
    for i in range(2): a, b, c = LEG[i]; B[a + q] = (HIP[i] * g, 'Body'); B[b + q] = (KNEE[i] * g, a + q); B[c + q] = (ANK[i] * g, b + q)
# ---- The coffer -----------------------------------------------------------------------------------------------------------------------
Z = lambda h: H0 + h                        # heights are measured from the chest's own floor
def warp(P, lid=False):
    # Swollen and hauled out of true by what is inside: bellied sides, a lip that sags in front and a lid that curls.
    P = np.array(P, float); x, y, h = P[:, 0], P[:, 1], P[:, 2] - H0 - (.60 if lid else 0); mid = np.cos(np.clip(x / W, -.5, .5) * pi) ** 2; fr = smooth(-y, .0, .36)
    if lid: P[:, 2] += .040 * mid * fr * smooth(h, .30, .0) - .012 * fr * smooth(abs(x), .40, .58) * smooth(h, .3, 0); P[:, 1] -= .016 * mid * fr * smooth(h, .25, .0)
    else: s = np.sin(np.clip(h / .6, 0, 1) * pi); P[:, 0] += .024 * s * np.clip(x / .58, -1, 1) * np.cos(np.clip(y / D, -.5, .5) * pi); P[:, 1] += .028 * s * np.clip(y / .38, -1, 1) * mid; P[:, 2] -= .060 * mid * fr * smooth(h, .30, .60); P[:, 1] -= .014 * mid * fr * smooth(h, .4, .6)
    return P
LOCK = up(warp([(0, -.408, H0 + .695)], True)[0]); B['BlinkU'] = B['BlinkD'] = (LOCK, 'Lid')       # where the eye in the lock sits, once all is hauled out of true
def raised(p, lid):
    # A piece made shut, warped, and carried up with the lid.
    for k in ('v', 'hv'):
        q = warp(getattr(p, k), lid); setattr(p, k, (q if not lid else HG + (q - HG) @ LIFT.T).astype(np.float32))
    if lid: p.n, p.hn = (p.n @ LIFT.T).astype(np.float32), (p.hn @ LIFT.T).astype(np.float32)
    return p
sq = lambda a: min(1.30, 1 / max(abs(cos(a)), abs(sin(a)), 1e-6))
def band(pts, w, t, wide=(1, 0, 0), n=None, sides=8): return swept([(*p[:3], w, t) for p in pts], sides, wide, n, shape=sq)
PROF = [(.385, 0), (.385, .085), (.385, .17)] + [(.385 * cos(t), .17 + .125 * sin(t)) for t in [k * pi / 12 for k in range(1, 12)]] + [(-.385, .17), (-.385, .085), (-.385, 0)]
PROF = np.array([(-y, z) for y, z in PROF])                                              # front foot over the top to the back
_L = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(PROF, axis=0), axis=1))]); _L /= _L[-1]
def over(u, out=0.):
    y, z = np.interp(u, _L, PROF[:, 0]), np.interp(u, _L, PROF[:, 1]); a, b = np.interp(u + .004, _L, PROF[:, 0]) - np.interp(u - .004, _L, PROF[:, 0]), np.interp(u + .004, _L, PROF[:, 1]) - np.interp(u - .004, _L, PROF[:, 1]); l = max(1e-9, sqrt(a * a + b * b)); return y - b / l * out, z + a / l * out
def gnaw(g, amp, f, seed):
    # Old wood: hacked, split along the grain, never flat.
    f = np.asarray(f) * .34; p = g.points(); m = abs(g.g) < .022; q = p[m]; g.g[m] += amp * (fbm(q * f, 2, seed) * .9 + .9 * np.clip(fbm(q * f * .6, 2, seed + 1), -.1, 1)); return g
def timber(step):
    r = np.random.default_rng(4); out = []; a = Sculpt(.0006); b = Sculpt(.0006); T = .045
    for k in range(3):
        z = Z(.105 + k * .175); j = lambda: r.uniform(-.004, .004)
        for s in (-1, 1): a.box('Body', (0, s * (D / 2 - T / 2) + j(), z + j()), (W / 2 - .012, T / 2, .0815), .009); b.box('Body', (s * (W / 2 - T / 2) + j(), 0, z + j()), (T / 2, D / 2 - .045, .0815), .009)
    for k in range(4): a.box('Body', (0, -.27 + k * .18, Z(.045)), (W / 2 - .03, .086, .020), .008)
    # Broken open below, where the legs come out.
    for s in (-1, 1):
        for y in (-.225, .225):
            b.ball(None, (s * .60, y, Z(.045)), (.12, .118, .105), .002, op=1); a.ball(None, (s * .47, y, Z(.03)), (.13, .105, .07), .002, op=1)
            for i in range(5): u = -1 + .5 * i; b.limb(None, [(s * .56, y + u * .10, Z(.15 - .05 * abs(u)), .010), (s * .56, y + u * .125 + r.uniform(-.02, .02), Z(.21 - .04 * abs(u) + r.uniform(0, .05)), .001)], .001, op=1)
    # Splits running in from the ends, and a bite out of the front lip.
    for i in range(16): z = Z(r.uniform(.05, .56)); s = r.choice([-1, 1]); y = r.choice([-1, 1]) * (D / 2); x = s * r.uniform(.15, .50); l = r.uniform(.06, .20); a.limb(None, [(x, y, z, .0035, .012), (x + l * .5, y, z + r.uniform(-.006, .006), .0030, .010), (x + l, y, z + r.uniform(-.01, .01), .0006, .003)], .001, wide=(0, 0, 1), op=1)
    for i in range(10): z = Z(r.uniform(.2, .56)); s = r.choice([-1, 1]); y = r.uniform(-.28, .10); l = r.uniform(.05, .16); b.limb(None, [(s * W / 2, y, z, .0035, .012), (s * W / 2, y + l, z + r.uniform(-.01, .01), .0008, .003)], .001, wide=(0, 0, 1), op=1)
    for x, w, h in ((-.20, .030, .05), (-.09, .022, .035), (.13, .034, .055), (.215, .018, .03), (.44, .03, .04), (-.42, .024, .03)): a.limb(None, [(x, -.38, Z(.62), w, .05), (x + .01, -.38, Z(.60 - h), .002, .05)], .002, op=1)
    out.append(raised(Piece.of('planks', gnaw(a.field(step), .0035, (5, 55, 60), 3), MAT['wood'], 2900, 'Body', dense=.9), False)); out.append(raised(Piece.of('ends', gnaw(b.field(step), .0035, (55, 5, 60), 5), MAT['wood2'], 2000, 'Body', dense=.9), False))
    c = Sculpt(.0006); e = Sculpt(.0006); n = 9
    for i in range(n):
        u0, u1 = i / n + .003, (i + 1) / n - .003; p0, p1 = over(u0, -.018), over(u1, -.018); c0 = V(r.uniform(-.004, .004), (p0[0] + p1[0]) / 2, Z(.60) + (p0[1] + p1[1]) / 2); d = V(0, p1[0] - p0[0], p1[1] - p0[1]); l = np.linalg.norm(d); d = d / l; c.box('Lid', c0, (W / 2 - .012, l / 2, .0175), .008, axes=(V(1, 0, 0), d, np.cross(V(1, 0, 0), d)))
    for s in (-1, 1): [e.box('Lid', (s * (W / 2 - .030), y, Z(.60 + h / 2)), (.0195, .082, h / 2), .008) for y, h in ((-.285, .232), (-.095, .287), (.095, .287), (.285, .232))]
    for i in range(14): u = r.uniform(.05, .8); y, z = over(u, .0); x = r.uniform(-.52, .40); l = r.uniform(.06, .22); c.limb(None, [(x, y, Z(.6) + z, .0035, .012), (x + l, y + r.uniform(-.008, .008), Z(.6) + z, .0008, .003)], .001, wide=(0, 1, 0), op=1)
    for x, w, h in ((-.30, .03, .045), (-.155, .025, .04), (.03, .03, .035), (.17, .026, .05), (.40, .03, .04)): c.limb(None, [(x, -.385, Z(.58), w, .05), (x - .01, -.385, Z(.60 + h), .002, .05)], .002, op=1)
    y, z = over(.36); c.ball(None, (.455, y, Z(.6) + z), (.055, .045, .06), .004, op=1); c.limb(None, [(.455, y, Z(.6) + z, .02, .04), (.33, y + .02, Z(.6) + z, .001, .02)], .002, wide=(0, 1, 0), op=1)     # stove in once
    out.append(raised(Piece.of('staves', gnaw(c.field(step), .0033, (5, 55, 60), 7), MAT['wood'], 2900, 'Lid', dense=.9), True)); out.append(raised(Piece.of('lidends', gnaw(e.field(step), .003, (60, 60, 6), 9), MAT['wood3'], 1100, 'Lid', dense=.9), True)); return out
def iron():
    a, l, br, bl = [], [], [], []; r = np.random.default_rng(6); F = D / 2
    for h, w in ((.047, .026), (.575, .0275)):
        for s in (-1, 1):
            for x0, x1 in (((-.60, -.52), (-.33, .33), (.52, .60)) if h < .1 else ((-.592, .592),)): a.append(band([(x, s * (F + .003), Z(h)) for x in np.linspace(x0, x1, 3 if x1 - x0 < .2 else 15)], .0095, w, (0, 1, 0)))
            for y0, y1 in (((-.39, -.34), (-.10, .10), (.34, .39)) if h < .1 else ((-.376, .376),)): a.append(band([(s * (W / 2 + .003), y, Z(h)) for y in np.linspace(y0, y1, 3 if y1 - y0 < .1 else 11)], .0095, w, (1, 0, 0)))
    for s in (-1, 1):
        for c in (-1, 1):
            a.append(band([(s * (W / 2 - .022), c * (F - .022), Z(h)) for h in np.linspace(.03, .565, 9)], .0325, .0325)); a.append(band([(s * .30, c * (F + .005), Z(h)) for h in np.linspace(.055, .56, 9)], .0375, .0085))
            for h in (.12, .31, .5): br += [stud((s * (W / 2 - .024), c * (F + .010), Z(h)), (0, c, 0), .0135, .010, 7), stud((s * .30, c * (F + .013), Z(h)), (0, c, 0), .0135, .010, 7), stud((s * (W / 2 + .010), c * (F - .024), Z(h)), (s, 0, 0), .0135, .010, 7)]
        x = s * (W / 2 + .010)
        for y in (-.13, .13): a.append(band([(x + s * .000, y, Z(.365)), (x + s * .004, y, Z(.40)), (x + s * .000, y, Z(.436))], .024, .016, (0, 1, 0)))
        a.append(swept([(x + s * .020, -.13, Z(.395), .012), (x + s * .040, -.122, Z(.335), .013), (x + s * .045, -.06, Z(.296), .0145), (x + s * .045, .06, Z(.296), .0145), (x + s * .040, .122, Z(.335), .013), (x + s * .020, .13, Z(.395), .012)], 8, n=17))
        # The lid's bands; its near one has sprung and stands up off the wood.
        for x, w in ((s * (W / 2 - .030), .039), (s * .30, .0375)):
            sprung = x == .30; P = [(x, over(u, .006)[0], Z(.6) + over(u, .006)[1]) for u in np.linspace(.02 if not sprung else .27, .985, 25 if not sprung else 19)]
            if sprung: P = [(x + .030, P[0][1] - .115, P[0][2] + .020), (x + .024, P[0][1] - .085, P[0][2] - .012), (x + .012, P[0][1] - .045, P[0][2] - .010), (x + .003, P[0][1] - .014, P[0][2] + .000)] + P[1:]
            l.append(band(P, w, .0085, n=30))
            if sprung: l.append(band([(x, over(u, .006)[0], Z(.6) + over(u, .006)[1]) for u in np.linspace(.02, .17, 6)], w, .0085))
            for u in (.055, .22, .36, .5, .64, .78, .95):
                if sprung and u == .22: continue
                y, z = over(u, .013); y1, z1 = over(u, .03); bl.append(stud((x, y, Z(.6) + z), (0, y1 - y, z1 - z), .0135, .010, 7))
        l.append(band([(s * (W / 2 + .002), y, Z(.625)) for y in np.linspace(-.374, .376, 11)], .0095, .024, (1, 0, 0))); l.append(band([(s * .30, .400, Z(.60)), (s * .30, .410, Z(.61))], .055, .016)); a.append(swept([(s * .30 - .07, .402, Z(.60), .013), (s * .30 + .07, .402, Z(.60), .013)], 10, (0, 0, 1)))
    l.append(band([(x, -F - .003, Z(.625)) for x in np.linspace(-.59, .59, 17)], .0095, .0245, (0, 1, 0))); P = lambda n, m, mat, b, lid, **k: raised(Piece(n, *joined(*m), MAT[mat], b, **k), lid)
    out = [P('frame', a, 'iron', 'Body', False), P('bands', l, 'iron', 'Lid', True), P('rivets', br, 'brass', 'Body', False), P('rivets', bl, 'brass', 'Lid', True)]
    # The lock looks back: a wet eye where the keyhole was, and the hasp hanging by one end.
    s = Sculpt(.002); s.box('Lid', (0, -.394, Z(.69)), (.105, .012, .085), .005); s.box('Lid', (0, -.408, Z(.695)), (.076, .010, .060), .005); s.ring('Lid', (0, -.416, Z(.695)), .036, .008, (0, 1, 0), .003); s.ball(None, (0, -.420, Z(.695)), (.030, .022, .036), .002, op=1); s.box('Lid', (.012, -.408, Z(.565)), (.036, .009, .055), .004, axes=(ry(.22) @ V(1, 0, 0), V(0, 1, 0), ry(.22) @ V(0, 0, 1))); s.box(None, (.018, -.41, Z(.540)), (.010, .03, .022), .003, op=1, axes=(ry(.22) @ V(1, 0, 0), V(0, 1, 0), ry(.22) @ V(0, 0, 1)))
    [s.ball('Lid', (x, -.419, Z(z)), (.011, .007, .011), .001) for x in (-.088, .088) for z in (.622, .758)]; out.append(raised(Piece.of('lock', s.field(.0028), MAT['brass'], 1500, 'Lid', dense=1.4), True))
    out.append(raised(Piece('eye', *orb((0, -.408, Z(.695)), (0, -1, 0), .026, 16, 10), MAT['eye0'], 'Lid', dense=1.6), True)); a = lambda x, t: tuple(V(0, -.408, Z(.695)) + .0295 * V(sin(x) * cos(t * cos(x) ** .5), -cos(x) * cos(t * cos(x) ** .5), sin(t * cos(x) ** .5)))
    for g, b in ((1, 'BlinkU'), (-1, 'BlinkD')):
        e = Sculpt(.003); [e.limb(b, [(*a(x, g * radians(t)), w) for x in np.linspace(-1.35, 1.35, 9)], .003, n=14) for t, w in ((34, .0052), (50, .0042), (67, .0042), (84, .0042), (101, .0042))]; out.append(raised(Piece.of('eyelid', e.field(.0018), MAT['gum'], 420, b, dense=1.4), True))
    return out
# ---- What is inside -------------------------------------------------------------------------------------------------------------------
EYES = ((.205, .215, .690, .056, 1), (-.195, .225, .705, .061, 1), (.385, .205, .660, .034, 2), (-.375, .190, .655, .030, 2), (.040, .245, .755, .026, 3), (-.070, .250, .640, .022, 3))
def lining():
    s = Sculpt(.02); s.box('Body', (0, 0, Z(.30)), (.533, .333, .262), .06); s.ball(None, (0, -.03, Z(.66)), (.455, .265, .31), .05, op=1)
    # The gum: a swollen rope all the way round, lumped where each tooth sits.
    r = np.random.default_rng(12); c = [(-.475, .24), (-.49, 0), (-.475, -.27), (-.25, -.305), (0, -.300), (.25, -.305), (.475, -.27), (.49, 0), (.475, .24)]; s.limb('Body', [(x, y, Z(.588 + .010 * sin(i * 2.1)), .040 + .006 * sin(i * 3.), .044) for i, (x, y) in enumerate(c)], .02, wide=(0, 0, 1), n=50)
    for x, y, h, d, l, w in LOWER: s.ball('Body', (x, y, Z(h - .012)), (w * 1.75, w * 1.75, w * 1.7), .014)
    # The gullet, and folds going down to it.
    s.limb(None, [(0, -.02, Z(.50), .13, .10), (0, .05, Z(.36), .105, .085), (0, .12, Z(.18), .085, .07)], .05, op=1)
    for i in range(14): a = 2 * pi * i / 14 + .2; s.line([(cos(a) * .12, .02 + sin(a) * .09, Z(.39)), (cos(a) * .26, sin(a) * .17, Z(.40)), (cos(a) * .40, sin(a) * .25, Z(.52))], .022, .012, sym=False)
    for x, y, h, q, _ in EYES: s.ball('Body', (x, y + q * .45, Z(h - q * .18)), (q * 1.30, q * 1.15, q * 1.22), .035); s.limb('Body', [(x, y + q * .3, Z(h - q * .8), q * 1.15), (x * 1.02, y + q * .5, Z(h - q * 2.6), q * 2.1)], .05); [s.line([(x + j * q * 1.05, y - q * .75, Z(h - q * 1.0)), (x + j * q * 1.3, y - q * .9, Z(h - q * 1.7)), (x + j * q * 1.8, y - q * 1.1, Z(h - q * 2.5))], .010, .006, sym=False) for j in (-.9, -.3, .3, .9)]; s.limb('Body', [(x - q * 1.2, y - q * .3, Z(h + q * .75), q * .22), (x, y - q * .55, Z(h + q * 1.12), q * .34), (x + q * 1.2, y - q * .3, Z(h + q * .75), q * .22)], .010)
    for x, y, h, q, _ in EYES:
        s.ball(None, (x, y, Z(h)), q * 1.02, .004, op=1); L = unit(V(-x * .25, -1, .22)); X = unit(np.cross(L, (0, 0, 1))); U = np.cross(X, L); c = V(x, y, Z(h)); rim = lambda a, k: c + L * q * (.62 - .2 * abs(cos(a))) + (X * cos(a) * 1.02 + U * sin(a) * k) * q * .98
        s.limb('Body', [(*rim(a, .62), q * (.17 + .06 * sin(a))) for a in np.linspace(0, pi, 7)], .006); s.limb('Body', [(*rim(a, .72), q * .14) for a in np.linspace(pi, 2 * pi, 7)], .006)
    # The belly sags out through the broken floor, and round each hip.
    s.ball('Body', (0, 0, Z(.035)), (.44, .27, .085), .03)
    for y in (-.18, -.06, .06, .18): s.line([(0, y, Z(-.05)), (.25, y, Z(-.045)), (.42, y, Z(.0))], .018, .010)
    for i in range(2): h = HIP[i]; s.ball('Body', h + (.015, 0, -.01), (.115, .112, .095), .035, sym=True)
    # Sinew that has got out: over the lip, down the front and the ends.
    for x, y, dx, dy, l, w in ((-.36, -.375, -.05, 0, .30, .015), (-.20, -.385, .06, 0, .20, .011), (-.02, -.39, -.03, 0, .16, .013), (.17, -.385, .02, 0, .34, .016), (.42, -.375, -.05, 0, .24, .012)):
        s.limb('Body', [(x, -.29, Z(.575), w * 1.5), (x + dx * .2, -.375, Z(.592 - .06 * cos(x * pi / W) ** 2), w * 1.2), (x + dx * .5, -.405 - .02 * cos(x * 2.6), Z(.54 - l * .25), w), (x + dx * 1.4, -.412, Z(.54 - l * .6), w * .75), (x + dx * .8, -.408, Z(.54 - l), w * .3)], .008, n=22)
        s.limb('Body', [(x + dx * .7, -.409, Z(.54 - l * .35), w * .7), (x + dx * .7 + .05, -.410, Z(.54 - l * .62), w * .5), (x + dx + .075, -.407, Z(.54 - l * .85), w * .2)], .006, n=12)
    for sg in (1, -1):
        for y, l, w in ((-.22, .22, .013), (.02, .30, .015), (.20, .18, .012)): s.limb('Body', [(sg * .49, y, Z(.58), w * 1.4), (sg * .578, y + .01, Z(.604), w * 1.2), (sg * .606, y + .02, Z(.52), w), (sg * .612, y - .015, Z(.56 - l * .7), w * .7), (sg * .606, y + .02, Z(.56 - l), w * .25)], .008, n=20)
    return s
def palate():
    s = Sculpt(.02); s.box('Lid', (0, 0, Z(.60 + .105)), (.525, .325, .098), .045); s.limb('Lid', [(-.50, 0, Z(.60 + .19), .27, .055), (.50, 0, Z(.60 + .19), .27, .055)], .04, wide=(0, 1, 0)); s.ball(None, (0, -.01, Z(.585)), (.445, .262, .175), .045, op=1)
    c = [(-.47, .26), (-.485, 0), (-.47, -.275), (-.25, -.315), (0, -.315), (.25, -.315), (.47, -.275), (.485, 0), (.47, .26)]; s.limb('Lid', [(x, y, Z(.632 + .008 * sin(i * 2.7)), .038, .040) for i, (x, y) in enumerate(c)], .02, wide=(0, 0, 1), n=50)
    for x, y, h, d, l, w in UPPER: s.ball('Lid', (x, y, Z(h + .012)), (w * 1.75, w * 1.75, w * 1.7), .014)
    for j in range(6): y = -.17 + j * .065; s.limb('Lid', [(0, y - .03, Z(.745), .012), (.16, y - .01, Z(.742), .015), (.33, y + .03, Z(.705), .008)], .014, sym=True, n=12)
    s.line([(0, -.24, Z(.70)), (0, 0, Z(.77)), (0, .22, Z(.71))], .014, .010, sym=False); return s
def grinders(lid):
    r = np.random.default_rng(31 + lid); o = []; e = .628 if lid else .598; d = -1 if lid else 1
    for x in ((-.43, -.335, -.265, -.195, -.13, -.06, .055, .125, .20, .27, .345, .44) if lid else (-.45, -.375, -.295, -.215, -.145, -.085, .09, .15, .225, .305, .38, .455)):
        big = abs(abs(x) - (.335 if lid else .30)) < .035; o.append((x, -.318 if lid else -.306, e, (x * .12 + r.uniform(-.06, .06), -.10 if not lid else .02, d), r.uniform(.080, .125) + big * .075 - .02 * (abs(x) < .1), r.uniform(.0125, .0165) + big * .006))
    for sg in (1, -1):
        for y in np.arange(-.20, .26, .085) + (.03 if lid else 0): o.append((sg * (.488 if not lid else .483), y + r.uniform(-.01, .01), e, (-sg * .16, r.uniform(-.1, .1), d), r.uniform(.055, .10) - .05 * max(0, y), r.uniform(.011, .015)))
    for i in range(12): x = -.40 + .8 * i / 11 + r.uniform(-.015, .015); o.append((x, -.262 + .05 * abs(x) ** 2 - (.012 if lid else 0), e - d * .004, (r.uniform(-.15, .15), .25, d), r.uniform(.035, .065), r.uniform(.008, .011)))        # the row behind
    return o
LOWER, UPPER = grinders(0), grinders(1)
def teeth(lid):
    m = []; r = np.random.default_rng(3)
    for x, y, h, d, l, w in (UPPER if lid else LOWER): m.append(fang((x, y, Z(h)), d, l * 1.12, w, (-.10 * x, .16 if y < -.25 else 0, 0), 7 if l > .09 else 5, flat=r.uniform(.75, .95)))
    return raised(Piece('teeth', *joined(*m), MAT['tooth'], 'Lid' if lid else 'Body', dense=1.1), bool(lid))
def lick(size=1.):
    s = Sculpt(.01); q = [(*TO[0], .100, .070), (*TO[1], .098, .058), (*TO[2], .092, .047), (*TO[3], .078, .040), (*TO[4], .062, .034), (*TO[5], .045, .028), (*(TO[6] + (0, .02, .01)), .022, .018)]; C_ = curve(np.array(q), 25)
    for i in range(6): s.limb(f'Tongue{i + 1}', [tuple(x) for x in C_[i * 4:i * 4 + 5]], .010, n=5)
    tp = lambda i, a, b: V(*C_[i][:3]) + V(a * C_[i][3], 0, 0) + b * C_[i][4] * unit(np.cross(V(1, 0, 0), V(*C_[min(24, i + 1)][:3]) - V(*C_[max(0, i - 1)][:3])))
    n = np.sign(tp(8, 0, 1)[2] - tp(8, 0, 0)[2]); s.line([tp(i, 0, n * .95) for i in range(3, 24, 3)], .012, .008, sym=False)
    for x in (.45, .75): s.line([tp(i, x, n * .75) for i in range(3, 22, 3)], .007, .003)
    for i in range(2, 23): s.line([tp(i, -.8, -n * .45), tp(i, 0, -n * .95), tp(i, .8, -n * .45)], .006, .0030, sym=False, n=9)
    pap = []; r = np.random.default_rng(2)
    for i in range(2, 22):
        for x in np.linspace(-.76, .76, 6) + r.uniform(-.05, .05, 6): p, nn = s.on([tp(i, x, n * 1.05) + (0, r.uniform(-.012, .012), 0)], 5); dd = unit(nn[0] + V(0, .9, 0)); ll = r.uniform(.013, .022); pap.append((f'Tongue{min(6, i // 4 + 1)}', swept([(*(p[0] - dd * .003), .0050), (*(p[0] + dd * ll * .5), .0032), (*(p[0] + dd * ll + (0, .003, 0)), .0003)], 4)))
    out = [Piece.of('tongue', s.field(.0042), MAT['tongue'], 3700, s, dense=1.2)]
    for b in sorted({b for b, _ in pap}): out.append(Piece('barbs', *joined(*[m for c, m in pap if c == b]), MAT['tooth'], b, dense=.8))
    e = unit(TO[6] - TO[5]); t = TO[6] - e * .015; hook = [fang(t, e + V(0, 0, .10), .120, .017, (0, -.05, -.45), 9), fang(t + V(.012, .015, -.004), e + V(.9, .25, -.1), .060, .010, (.0, -.35, -.2), 7), fang(t + V(-.012, .015, -.004), e + V(-.9, .25, -.1), .060, .010, (0, -.35, -.2), 7)]; return out + [Piece('hook', *joined(*hook), MAT['tooth'], 'TongueTip', dense=1.4)]
def cheeks():
    # What is left of its cheeks, at the hinge: torn sheets and strings from the lower gum to the upper.
    out = []; r = np.random.default_rng(9); lo = lambda s, y: V(s * .492, y, Z(.590)); hi = lambda s, y: up(V(s * .486, y, Z(.612)))
    def share(a, b): d = b - a; return lambda v: (lambda u: {'Body': 1 - u, 'Lid': u})(np.clip(((v - a) @ d) / (d @ d), 0, 1))
    for s in (1, -1):
        rows = []
        for i, y in enumerate(np.linspace(.335, -.02, 8)):
            a, b = lo(s, y), hi(s, y - .01); sag = V(-s * .05, .10, 0) * (i / 7) * (1 + .3 * sin(i * 2.2 + s)); rows.append([lerp(a, b, u) + sag * sin(pi * u) + V(s * .006 * sin(u * 9 + i), 0, 0) for u in np.linspace(0, 1, 8)])
        P = np.array(rows); T = np.full((8, 8), .009); T[:, 0] = T[:, -1] = .022; T[-1] = .012; n = P.shape[1]; u = np.tile(np.linspace(0, 1, n), 8); m = orient(sheet(P, T)); uu = np.concatenate([u, u]); q = cKDTree(m[0]); f = lambda v, q=q, uu=uu: (lambda k: {'Body': 1 - k, 'Lid': k})(uu[q.query(v)[1]]); out.append(Piece('cheek', *m, MAT['gum'], f, dense=.9))
        for y in (-.055, -.10, -.155, -.225):
            a, b = lo(s, y), hi(s, y + r.uniform(-.03, .02)); g = V(0, r.uniform(.0, .03), 0); w = r.uniform(.0045, .008); out.append(Piece('string', *swept([(*(lerp(a, b, u) + g * sin(pi * u)), w * (1.9 - 1.75 * sin(pi * u) ** .6)) for u in np.linspace(0, 1, 9)], 6), MAT['gum'], share(a, b), dense=.8))
    return out
# ---- What carries it ------------------------------------------------------------------------------------------------------------------
def toes(i):
    a = ANK[i]; f = unit(V(.22, -1, 0) if i == 0 else V(.45, -1, 0)); r = V(-f[1], f[0], 0); g = V(a[0], a[1], 0); return g, f, r, [(g + r * x * .5 + f * .02 + V(0, 0, .055), g + r * x + f * y + V(0, 0, .052), g + r * x * 1.5 + f * (y + .075) + V(0, 0, .024)) for x, y in ((-.052, .075), (.002, .100), (.056, .070))] + [(g - f * .02 + V(0, 0, .05), g - f * .062 + r * .006 + V(0, 0, .046), g - f * .100 + r * .008 + V(0, 0, .022))]
def shank():
    s = Sculpt(.014)
    for i in range(2):
        a, b, c = [n + 'L' for n in LEG[i]]; h, k, t = HIP[i], KNEE[i], ANK[i]; o = unit((k - h) * (1, 1, 0)); u = V(0, 0, 1); sd = V(-o[1], o[0], 0); fw = V(0, -1, 0)
        s.limb(a, [(*h, .092), (*lerp(h, k, .35), .080), (*lerp(h, k, .7), .060), (*(k - o * .01), .050)], .02, sym=True)
        s.muscle(a, h + u * .055 - o * .02, k + u * .030 - o * .02, .074, .066, .42, .012, sd, u * .030); s.muscle(a, h - u * .05, k - u * .030 - o * .03, .064, .060, .38, .012, sd, -u * .030); s.muscle(a, h + sd * .055 - o * .01, k + sd * .026 - o * .04, .052, .048, .45, .010, u, sd * .025); s.muscle(a, h - sd * .055 - o * .01, k - sd * .026 - o * .04, .052, .048, .45, .010, u, -sd * .025)
        s.ball(a, k + o * .010 + u * .010, (.054, .054, .050), .012, sym=True); d = unit(t - k)
        s.limb(b, [(*k, .050), (*lerp(k, t, .3), .048), (*lerp(k, t, .75), .037), (*t, .038)], .014, sym=True); s.muscle(b, k - o * .030 + d * .03, t - o * .020 - d * .05, .054, .052, .28, .010, sd, -o * .028); s.muscle(b, k + sd * .026 + d * .03, t + sd * .012 - d * .09, .038, .036, .32, .008, o, sd * .016); s.muscle(b, k - sd * .026 + d * .03, t - sd * .012 - d * .09, .038, .036, .32, .008, o, -sd * .016)
        s.limb(b, [(*(k - o * .028 - d * -.05), .010), (*lerp(k, t, .6) - o * .044, .009), (*(t - o * .040 + d * .01), .012)], .008, sym=True); s.limb(b, [(*(k + o * .035 + d * .05), .012), (*(lerp(k, t, .5) + o * .032), .010), (*(t + o * .020), .010)], .010, sym=True)
        g, f, r, T = toes(i); s.limb(c, [(*t, .036, .038), (*(g + f * .010 + u * .060), .044, .040), (*(g + f * .055 + u * .044), .062, .032)], .014, wide=r, sym=True)
        for p, q, e in T: s.limb(c, [(*p, .026), (*lerp(p, q, .6) + u * .008, .021), (*q, .024), (*lerp(q, e, .55), .018), (*e, .017)], .007, sym=True, n=11); s.ball(c, lerp(q, e, .5) - u * .012, (.019, .022, .014), .008, sym=True)
        for j in range(4): s.line([lerp(h, k, .3 + j * .12) + u * .10 - sd * .06, lerp(h, k, .3 + j * .12) + u * .10 + sd * .06], .010, .004)
    return s
def plates(sk, step):
    # Its own planks for armour: laid along the thigh and the shin, split at their ends, bolted through.
    out = []; studs = []; r = np.random.default_rng(14)
    for i in range(2):
        a, b, c = LEG[i]; h, k, t = HIP[i], KNEE[i], ANK[i]; o = unit((k - h) * (1, 1, 0)); u = V(0, 0, 1); sd = V(-o[1], o[0], 0); d = unit(k - h); n = unit(np.cross(sd, d)); n = n if n[2] > 0 else -n; e = unit(t - k)
        R = Sculpt(.003)
        for j, x in enumerate((-.030, .012, .046)): R.box(a, lerp(h, k, .60 + .03 * (j == 1)) + sd * x + n * .06, (.140 + .015 * (j == 1), .0185, .10), .006, axes=(d, sd, n))
        for j in range(7): R.limb(None, [(*(lerp(h, k, 1.02 + .05 * r.random()) + sd * (-.055 + .018 * j) + n * .06), .008, .15), (*(lerp(h, k, .82 + .1 * r.random()) + sd * (-.053 + .018 * j) + n * .06), .0008, .15)], .001, wide=sd, op=1)
        g = plate(sk, R, .004, .017, step, extra=lambda P, b_, q, i=i: .0045 * fbm(P * 45, 3, 5 + i) + .004 * fbm(P * 14, 2, i)); out.append((a, Piece.of('shard', g, MAT['shard'], 560, a + 'L', dense=1.1)))
        R = Sculpt(.003)
        for j, x in enumerate((-.020, .018)): R.box(b, lerp(k, t, .47 + .05 * j) + sd * x + o * .05, (.145 - .02 * j, .0170, .07), .006, axes=(e, sd, o))
        for j in range(5): R.limb(None, [(*(lerp(k, t, .90 + .05 * r.random()) + sd * (-.036 + .018 * j) + o * .05), .008, .1), (*(lerp(k, t, .70 + .1 * r.random()) + sd * (-.034 + .018 * j) + o * .05), .0008, .1)], .001, wide=sd, op=1)
        for j in range(4): R.limb(None, [(*(lerp(k, t, .06) + sd * (-.03 + .02 * j) + o * .05), .009, .1), (*(lerp(k, t, .17 + .06 * r.random()) + sd * (-.028 + .02 * j) + o * .05), .0008, .1)], .001, wide=sd, op=1)
        g = plate(sk, R, .004, .015, step, extra=lambda P, b_, q, i=i: .004 * fbm(P * 45, 3, 8 + i)); out.append((b, Piece.of('shard', g, MAT['shard'], 420, b + 'L', dense=1.1)))
        # Splinters standing out of the knee; a hoop of the old iron round each thigh and shin.
        for j, (x, y, l) in enumerate(((0, .9, .125), (.6, .5, .085), (-.6, .55, .095), (.1, .15, .07))): out.append((a, Piece('splinter', *swept([(*(k + sd * x * .035 + o * .02), .017, .010), (*(k + sd * x * .055 + (o * (1 - y * .35) + u * y) * l * .55), .013, .007), (*(k + sd * x * .070 + (o * (1 - y * .35) + u * y * 1.05) * l), .0012, .001)], 6, sd, 7), MAT['shard'], a + 'L')))
        for bone, p, ax, q in ((a, lerp(h, k, .52), d, .10), (b, lerp(k, t, .40), e, .08)):
            X = sd; Y = unit(np.cross(ax, X)); full = sk.copy(); L = [p + (X * cos(w) + Y * sin(w)) * q for w in np.linspace(0, 2 * pi, 15)]; m, ln, nr, _ = strap(sk, L, .013, .006, .012, 20, True); out.append((bone, Piece('hoop', *m, MAT['iron'], bone + 'L'))); studs += [(bone, stud(ln[j], nr[j], .008, .007, 6)) for j in (2, 7, 12, 17)]
    for bone in {x for x, _ in studs}: out.append((bone, Piece('bolts', *joined(*[m for x, m in studs if x == bone]), MAT['brass'], bone + 'L')))
    return [q for _, p in out for q in (p, p.mirrored())]
def claws():
    out = []
    for i in range(2):
        g, f, r, T = toes(i); m = []
        for j, (p, q, e) in enumerate(T): d = unit((e - q) * (1, 1, 0)); L = .078 if j < 3 else .055; m.append(swept([(*(e - d * .012 + V(0, 0, .010)), .0150, .0165), (*(e + d * .012 + V(0, 0, .013)), .0150, .0165), (*(e + d * L * .5 + V(0, 0, .010)), .0105, .012), (*(e + d * L + V(0, 0, -.019)), .0012, .0012)], 8, np.cross(d, V(0, 0, 1)), 9))
        out.append(Piece('claw', *joined(*m), MAT['claw'], LEG[i][2] + 'L', dense=1.2))
    return out + [p.mirrored() for p in out]
def hoard(ln):
    # What it has eaten: coin in the folds, somebody's sword, and somebody.
    r = np.random.default_rng(21); m = []; X = np.array([(r.uniform(-.40, .40), r.uniform(-.25, .16), Z(.52)) for _ in range(120)]); X = X[(np.hypot(X[:, 0] / .15, (X[:, 1] - .03) / .13) > 1)]; p, n = ln.on(X)
    for a, b in list(zip(p, n))[:58]:
        if b[2] < .15: continue
        k = unit(b + r.normal(0, .35, 3)); m.append(lathe([(0, -.0026), (.0215, -.0026), (.0225, .0022), (.0190, .0028), (0, .0014)], a + b * r.uniform(.001, .012), k, 10))
    out = [raised(Piece('coin', *joined(*m), MAT['gold'], 'Body', dense=.8), False)]; h = V(.33, .04, Z(.665)); d = unit(V(.50, -.30, .62)); s = unit(np.cross(d, V(0, 1, .2))); g = h
    blade = swept([(*(g - d * .20), .004, .003), (*(g - d * .12), .020, .0045), (*(g), .023, .005)], 6, s, shape=lambda a: 1.); hilt = [swept([(*(g - s * .085 - d * .012), .008, .009), (*(g - s * .05), .009, .010), (*g, .013, .012), (*(g + s * .05), .009, .010), (*(g + s * .085 - d * .012), .008, .009)], 8, d, 11), lathe([(0, -.022), (.016, -.016), (.022, 0), (.016, .016), (0, .022)], g + d * .150, d, 12)]
    out += [raised(Piece('blade', *blade, MAT['steel'], 'Body'), False), raised(Piece('hilt', *joined(*hilt), MAT['brass'], 'Body'), False), raised(Piece('grip', *swept([(*(g + d * u), .0115 + .0018 * sin(u * 420)) for u in np.linspace(.010, .132, 15)], 9), MAT['leather'], 'Body'), False)]
    import skeleton
    sk = Sculpt(.02); skeleton.skull(sk); q = Piece.of('skull', sk.field(.0042), MAT['bone'], 1700, 'Body', dense=1.); c = skeleton.J('Head') + V(0, -.03, .06); F = rz(-.55) @ rx(.45) @ ry(-.35); at = V(-.315, -.06, Z(.475))
    for k in ('v', 'hv'): setattr(q, k, ((getattr(q, k) - c) @ F.T * 1.0 + at).astype(np.float32))
    q.n, q.hn = (q.n @ F.T).astype(np.float32), (q.hn @ F.T).astype(np.float32); out.append(q); return out
def strings(v):
    # Which of the flesh hangs outside the box, and over which side.
    v = np.atleast_2d(v); low = smooth(v[:, 2], Z(.635), Z(.605)); f = smooth(-v[:, 1], .374, .398) * low * (abs(v[:, 0]) < .56); l, r = (smooth(s * v[:, 0], .568, .592) * low * (1 - f) for s in (1, -1)); return {'Body': 1 - f - l - r, 'StringF': f, 'StringL': l, 'StringR': r}
def build(size=2048, fine=.0046, layout=True):
    ln, pl, sk = lining(), palate(), shank(); ps = timber(fine * 1.05) + iron(); ps.append(raised(Piece.of('maw', ln.field(fine), MAT['maw'], 6800, strings, dense=1.05), False)); ps.append(raised(Piece.of('palate', pl.field(fine), MAT['palate'], 3600, 'Lid'), True)); ps += [teeth(0), teeth(1)] + lick() + cheeks()
    ps += [raised(Piece('eye', *orb((x, y, Z(h)), unit(V(-x * .25, -1, .22)), q, 18 if q > .05 else 12, 11 if q > .05 else 8), MAT[f'eye{k}'], 'Body', dense=1.4), False) for x, y, h, q, k in EYES]
    ps.append(Piece.of('legs', sk.field(fine * .92), MAT['sinew'], 7600, sk, dense=1.05)); ps += plates(sk, fine * .75) + claws() + hoard(ln)
    bind = Sculpt(.02); bind.P, bind.G, bind.B, bind.M = list(sk.P), list(sk.G), list(sk.B), list(sk.M); return Beast(NAME, B, ps, size, bind, .012, 5) if layout else ps
# ---- What it is made of ---------------------------------------------------------------------------------------------------------------
def _seep(f):
    # Timber drinking what lies against it: dark and wet towards the mouth and the broken corners, pale where it has been gnawed.
    def g(m):
        o = f(m); P = m['P']; h = P[:, 2] - H0; n = fbm(P * 14, 4, 6); inn = smooth(np.maximum(abs(P[:, 0]) / .575, abs(P[:, 1]) / .375), .985, .90) * (h < .62); lip = smooth(h, .44, .60) * (h < .63) * np.clip(.5 + n * 1.6, 0, 1); foot = smooth(np.minimum(np.hypot(abs(P[:, 1]) - .225, h - .02), 1), .24, .10) * np.clip(.5 + n * 1.4, 0, 1) * (h < .4); w = np.clip(inn + lip * .75 + foot * .85, 0, 1)
        o['col'] = mix(o['col'], np.asarray(o['col']) * (.40, .20, .18), w * .85); o['rough'] = np.clip(o['rough'] - .35 * w, .2, 1); return o
    return g
def _wet(f, glow=0.):
    def g(m):
        o = f(m); P = m['P']
        if glow: d = np.sqrt((P[:, 0] / 1.1) ** 2 + (P[:, 1] - .07) ** 2 + ((P[:, 2] - Z(.27)) * .8) ** 2); o['glow'] = o.get('glow', 0) + srgb('ff8a24') * (smooth(d, .26, .05) * glow * np.clip(.7 + fbm(P * 30, 3, 4), .2, 1.4))[:, None]
        k = smooth(fbm(P * 21, 3, 31), .10, .35); o['rough'] = np.clip(np.asarray(o['rough']) * (1 - .55 * k), .10, .9); return o
    return g
def _leg(m, o):
    P = m['P']; low = smooth(P[:, 2], .34, .06); n = fbm(P * 24, 4, 3); o['col'] = mix(o['col'], srgb('2b1a17') * (1 + n)[:, None], np.clip(low * .75 + n * .3, 0, .85)); fib = fbm(P * (190, 190, 34), 3, 8); o['H'] = o['H'] + .0007 * fib; o['col'] = o['col'] * (1 + .22 * fib)[:, None]
MAT = dict(wood=_seep(mats.wood('7a5a42', '2b1b12', (1, 0, 0), 'b9966c', 1.3)), wood2=_seep(mats.wood('74553e', '291a11', (0, 1, 0), 'b9966c', 1.3)), wood3=_seep(mats.wood('74553e', '291a11', (0, .3, 1), 'b9966c', 1.3)), shard=_seep(mats.wood('4a3527', '170e09', (.5, .3, .8), '8a6b49', 1.1)), iron=mats.metal('4b4d52', .52, .40, '191a1d', '5a301a', 1.3), brass=mats.metal('97763a', .32, .5, '2c2010', '3f5238'), gold=mats.metal('d9a93a', .04, .72, '5a3c10', '6a4418', .4), steel=mats.metal('8a8a88', .5, .4), leather=mats.leather('3a2518', '140c07', '7d5b3e'), bone=mats.bone('b7a988', '4a3221', 1.1), tooth=lambda m: _tooth(m), claw=mats.plain('1a1312', .28),
    gum=_wet(mats.flesh('8a3b3e', '3a1216', 'c0706a', veins=.6, wet=.8, floor=-1)), maw=_wet(mats.flesh('7c2f36', '2a0b11', 'b45e5c', '93474a', warts=.35, veins=.9, wet=.9, floor=-1, scale=1.3), .9), palate=_wet(mats.flesh('8b3d42', '300e14', 'bd6d6a', '8a3c40', veins=.7, wet=.9, floor=-1, scale=1.2)), tongue=_wet(mats.flesh('93404a', '431520', 'c97f7e', 'a5545a', warts=.6, veins=.5, wet=.95, floor=-1)), sinew=_wet(mats.flesh('6d2c2e', '260d10', 'a8605a', '7c3b38', warts=.25, veins=1., wet=.6, floor=.10, extra=_leg)))
def _tooth(m): c = np.clip(.55 + fbm(m['P'] * 40, 3, 2) * .8 + (1 - m['ao']) * .9 - .3, 0, 1); g = fbm(m['P'] * (260, 260, 40), 3, 5); return dict(col=mix(srgb('d2bf90'), srgb('4a2a16'), c) * (1 + .15 * g)[:, None], rough=.24 + .15 * c, H=.0003 * g)
for _k in (0, 1, 2, 3):
    _E = [(x, y, Z(h)) for x, y, h, q, k in EYES if k == _k] if _k else [LOCK]; _Q = [unit(V(-x * .25, -1, .22)) for x, y, h, q, k in EYES if k == _k] if _k else [LIFT @ V(0, -1, 0)]; MAT[f'eye{_k}'] = mats.eye(_E, _Q, (.026, .0585, .032, .024)[_k], 'ffab24', 'a58a4e', True, 1.5)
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
SPEED = 4.4; POLE = [-30, 0]
def rig():
    M = {'L': V(1, 1, 1), 'R': V(-1, 1, 1)}; limbs = {}
    for i in range(2):
        for q in 'LR': a, b, c = LEG[i]; limbs[c + q] = Limb(a + q, b + q, c + q, grip=(ANK[i] * (1, 1, 0) + unit(V(.22, -1, 0) if i == 0 else V(.45, -1, 0)) * .16) * M[q])
    st = {'Body': (0, .02, .02), 'Core': (-3, 0, 0), 'Lid': (4, 0, 0), 'Tongue1': (0, 0, 0), 'Tongue3': (10, 0, 0), 'Tongue4': (20, 6, 0), 'Tongue5': (18, 8, 0), 'Tongue6': (-16, 8, 0), 'FootL': (.02, -.05, 0), 'FootR': (-.02, .02, 0), **OUT}
    coil = {'Tongue1': (22, 38, 0), 'Tongue2': (40, 62, 0), 'Tongue3': (14, 74, 0), 'Tongue4': (-6, 78, 0), 'Tongue5': (0, 80, 0), 'Tongue6': (0, 76, 0)}
    R = calm.keep(Rig(B, limbs, [], 'Core', st)); inner = R.pose
    def pose(c):
        # A lid only opens and shuts, and stops where it meets the box.
        c = dict(c); l = np.asarray(c.get('Lid', (0, 0, 0)), float)
        c['Lid'] = V(np.clip(l[0], -78, OA), l[1] * .04, l[2] * .06); return inner(c)
    R.pose = pose; k = .42; rest = {**{q: (0, 0, 0) for q in st}, 'Body': (0, 0, -.06), 'Lid': (22, 0, 0), **{t: tuple(V(*x) * .0) for t, x in coil.items()}, 'Tongue3': (24, 0, 0), 'Tongue4': (32, -8, 0), 'Tongue5': (22, -8, 0), 'Tongue6': (-10, -6, 0)}
    four = dict(FootL=.0, HeelR=.08, FootR=.5, HeelL=.58); bound = dict(FootL=.06, FootR=.18, HeelL=.56, HeelR=.66)
    dead = {'Body': (.02, .04, -.205), 'Core': (3, 6, -6), 'Lid': (-66, 0, 0), 'FootL': (.14, -.10, .035), 'FootR': (-.10, -.20, .035), 'HeelL': (.16, .10, .035), 'HeelR': (-.12, .16, .035), 'FootL.turn': (20, 30, 20), 'FootR.turn': (25, -30, -20), 'HeelL.turn': (10, 60, 30), 'HeelR.turn': (10, -70, -30), 'Tongue1': (-8, 6, 0), 'Tongue2': (14, 6, 0), 'Tongue3': (42, 10, 0), 'Tongue4': (34, 14, 0), 'Tongue5': (0, 16, 0), 'Tongue6': (-46, 24, 0)}
    w = Walker(R, STRIKES, SPEED, k, 'Core', 'Lid', (four, .62, .10, 25, .50), (bound, .42, .15, 40, .40), ('FootL', 'FootR'), tail=('Tongue3', 'Tongue4', 'Tongue5', 'Tongue6'), rest=rest, dead=dead, fall={'Idle': 1}, heavy=1.1, bob=1.4, roll=1.3, gallop=.85, look=.3); w.common(); C, go, v, b = R.clip, w.go, w.v, w.b; o = lambda x, y, z: v('Body', (x, y, z))
    def lips(n, a): return lambda u: {'Lid': V(-a * .5 * (1 - cos(2 * pi * n * u)), 0, 0), 'Body': V(0, 0, -.006 * (1 - cos(2 * pi * n * u))), 'Core': V(.8 * wave(u, n), 0, 0), **{f'Tongue{i}': V(2.5 * wave(u, n, .1 * i), 5 * wave(u, 1, .13 * i), 0) for i in range(2, 7)}}
    rs = lambda c, d=(0, 0, 0): v(c, d, w.rest)
    # At rest it tastes the air, tries its lid, and scratches at the floor.
    C('Idle', 4., {'Lid': {.9: rs('Lid', (6, 0, 0)), 1.5: rs('Lid', (4, 0, 0)), 2.5: rs('Lid', (-14, 0, 0)), 2.7: rs('Lid', (13, 0, 0)), 2.85: rs('Lid', (0, 0, 0)), 3.0: rs('Lid', (12, 0, 0))}, 'Core': {.9: rs('Core', (3, 8, -1.5)), 1.5: rs('Core', (3, 8, -1.5)), 2.6: rs('Core', (-3, -7, 1.5)), 3.2: rs('Core', (0, -5, 1))}, 'Body': {.9: rs('Body', (.03, 0, .01)), 2.6: rs('Body', (-.03, 0, .02))}, 'Tongue1': {1.1: (-6, 14, 0), 2.3: (0, -16, 0)}, 'FootL': {1.4: rs('FootL'), 1.52: rs('FootL', (0, -.05, .06)), 1.64: rs('FootL', (0, -.07, 0)), 1.84: rs('FootL', (0, .03, 0)), 1.94: rs('FootL', (0, .02, .05)), 2.05: rs('FootL')}}, lips(2, 4), loop=True, base=rest)
    line = lambda s=0., p=0.: {'Tongue1': (12 + p, s, 0), 'Tongue2': (4, 0, 0), 'Tongue3': (6, 0, 0), 'Tongue4': (-16, 0, 0), 'Tongue5': (-18, 0, 0), 'Tongue6': (-6, 0, 0)}; pull = {'Tongue1': (6, 0, 0), 'Tongue2': (-26, 0, 0), 'Tongue3': (-60, 20, 0), 'Tongue4': (-84, 24, 0), 'Tongue5': (-70, 14, 0), 'Tongue6': (-40, 0, 0)}
    def tongue(*at):
        # (time, pose) pairs for the whole tongue at once.
        d = {}
        for t, p in at:
            for n in range(1, 7): d.setdefault(f'Tongue{n}', {})[float(t)] = p.get(f'Tongue{n}', st.get(f'Tongue{n}', (0, 0, 0)))
        return d
    gape = {'Tongue1': (-10, 0, 0), 'Tongue2': (-14, 0, 0), 'Tongue3': (-20, 0, 0), 'Tongue4': (10, 0, 0), 'Tongue5': (20, 0, 0), 'Tongue6': (20, 0, 0)}
    a, q, e, L = w.T('Chomp')
    go('Chomp', {'Body': {a * .6: o(0, .16, -.05), a - .05: o(0, .12, .02), a + q * .7: o(0, -.36, .03), e + .06: o(0, -.36, -.02), e + .34: o(0, -.12, .0)}, 'Core': {a * .6: (-15, 0, 0), a + q * .7: (12, 0, 0), e + .05: (13, 0, 0), e + .12: (11, 9, 3), e + .20: (10, -9, -3), e + .28: (6, 5, 2)}, 'Lid': {a * .6: (-34, 0, 0), a: (-42, 0, 0), a + q * .75: (31, 0, 0), e + .02: (26, 0, 0), e + .06: (31, 0, 0), e + .30: (30, 0, 0)}, **tongue((a * .6, gape), (a, gape), (a + q * .7, coil), (e + .28, coil)), 'FootL': w.step('FootL', a - .10, a + q, (0, -.24, 0), e + .30, .16, L), 'FootR': w.step('FootR', a * .1, a * .4, (0, .08, 0), L - .22, .12, L - .04)})
    a, q, e, L = w.T('Gnash'); bites = [a + .08, a + .34, e - .06]; ld, bd, cr = {a * .7: (-26, 0, 0)}, {a * .7: o(0, .10, -.02)}, {a * .7: (-10, 0, 0)}
    for i, t in enumerate(bites): ld.update({t - .09: (-30, 0, 0), t: (31, 0, 0), t + .05: (28, 0, 0)}); y = -.10 - .10 * i; bd.update({t - .10: o(0, y + .10, .05), t: o((-1) ** i * .03, y - .06, -.02)}); cr.update({t - .10: (-8, 6 * (-1) ** i, 2), t: (10, -7 * (-1) ** i, -3)})
    go('Gnash', {'Lid': ld, 'Body': bd, 'Core': cr, **tongue((a * .7, gape), (a, coil), (e, coil), (e + .2, gape)), 'FootL': {a: v('FootL'), a + .13: v('FootL', (0, -.10, .10)), a + .24: v('FootL', (0, -.20, 0)), e: v('FootL', (0, -.20, 0)), L - .25: v('FootL', (0, -.20, 0)), L - .14: v('FootL', (0, -.1, .07)), L - .04: v('FootL')}, 'FootR': {a + .24: v('FootR'), a + .36: v('FootR', (0, -.14, .10)), a + .48: v('FootR', (0, -.28, 0)), L - .38: v('FootR', (0, -.28, 0)), L - .27: v('FootR', (0, -.12, .07)), L - .16: v('FootR')}})
    a, q, e, L = w.T('Rake')
    go('Rake', {'Body': {a * .65: o(.07, .08, .05), a + q * .5: o(.02, -.20, -.02), e: o(.06, -.20, -.04), e + .1: o(.05, -.16, -.02)}, 'Core': {a * .65: (-10, -20, 7), a + q * .5: (5, 14, 0), e: (6, 26, 2), e + .1: (5, 24, 2)}, 'Lid': {a * .65: (-14, 0, 0), a + q * .5: (-24, 0, 0), e + .1: (16, 0, 0)}, 'FootR': {a * .2: v('FootR'), a * .7: v('FootR', (-.14, .10, .62)), a - .03: v('FootR', (-.12, -.02, .66)), a + q * .5: v('FootR', (.42, -.62, .34)), e: v('FootR', (1.02, -.46, .12)), e + .10: v('FootR', (1.0, -.30, .12)), e + .26: v('FootR', (.4, -.10, .16)), L - .06: v('FootR')}, 'FootR.turn': {a * .3: (0, 0, 0), a * .7: (-50, 0, 0), a: (-60, 0, 0), a + q * .5: (0, 40, 40), e: (20, 70, 50), e + .26: (20, 20, 0)}, **tongue((a * .7, gape), (e + .1, st))})
    a, q, e, L = w.T('Lash')
    go('Lash', {'Body': {a * .7: o(0, .16, -.06), a - .04: o(0, .15, -.07), a + q * .6: o(0, -.14, .04), e: o(0, -.16, .03), e + .20: o(0, .10, -.02)}, 'Core': {a * .7: (-10, 0, 0), a + q * .6: (5, 0, 0), e: (5, 0, 0), e + .20: (-8, 0, 0)}, 'Lid': {a * .4: (14, 0, 0), a * .75: (6, 0, 0), a: (-26, 0, 0), e + .05: (-28, 0, 0), e + .24: (22, 0, 0), e + .34: (16, 0, 0)}, **tongue((a * .5, coil), (a - .05, coil), (a + q * .6, line()), (e + .03, line()), (e + .22, coil), (e + .34, coil))})
    a, q, e, L = w.T('Thrash'); wide = lambda s, lag: {'Tongue1': (12, s * 34, 0), 'Tongue2': (4, s * 16 + lag, 0), 'Tongue3': (4, s * 12 + lag, 0), 'Tongue4': (-14, s * 8 + lag, 0), 'Tongue5': (-16, s * 6 + lag, 0), 'Tongue6': (-8, lag, 0)}
    go('Thrash', {'Body': {a * .7: o(.05, .06, -.02), a + q * .5: o(0, -.12, .0), e: o(-.05, -.08, 0)}, 'Core': {a * .7: (-6, 22, 5), a: (-4, 24, 5), a + q * .5: (2, 0, 0), e: (0, -24, -5), e + .12: (-2, -26, -5)}, 'Lid': {a * .6: (-10, 0, 0), a: (-30, 0, 0), e + .05: (-32, 0, 0), e + .3: (14, 0, 0)}, **tongue((a * .6, wide(1, 10)), (a, wide(1.1, 14)), (a + q * .5, wide(0, 12)), (e, wide(-1.1, -4)), (e + .10, wide(-1.2, -14)), (e + .34, coil)), 'FootR': w.step('FootR', a * .1, a * .5, (-.10, -.05, 0), e + .3, .12, L - .02)})
    a, q, e, L = w.T('Slam'); hi = lambda c, s, y, z: v(c, (s * -.02, y, z))
    go('Slam', {'Body': {a * .25: o(0, .10, -.12), a * .75: o(0, .26, .20), a - .04: o(0, .20, .23), a + q * .7: o(0, -.20, -.10), e + .14: o(0, -.20, -.12), e + .34: o(0, -.08, .0)}, 'Core': {a * .25: (6, 0, 0), a * .75: (-44, 0, 0), a - .04: (-46, 0, 0), a + q * .7: (12, 0, 0), e + .14: (12, 0, 0)}, 'Lid': {a * .25: (20, 0, 0), a * .75: (-20, 0, 0), a - .04: (-30, 0, 0), a + q * .7: (28, 0, 0), e + .06: (10, 0, 0), e + .2: (24, 0, 0)}, **{f'Foot{c}': {a * .28: v('Foot' + c), a * .75: hi('Foot' + c, s, .06, .78), a - .04: hi('Foot' + c, s, -.10, .86), a + q * .7: v('Foot' + c, (s * -.16, -.42, 0)), e + .26: v('Foot' + c, (s * -.16, -.42, 0)), L - .14: v('Foot' + c, (s * -.08, -.2, .08)), L - .02: v('Foot' + c)} for c, s in (('L', 1), ('R', -1))}, **{f'Foot{c}.turn': {a * .32: (0, 0, 0), a * .75: (-40, 0, 0), a: (-50, 0, 0), a + q * .7: (0, 0, 0)} for c in 'LR'}, **tongue((a * .75, gape), (a, gape), (a + q, coil), (e + .3, coil))})
    a, q, e, L = w.T('Buck')
    go('Buck', {'Body': {a * .6: o(0, .10, -.12), a: o(0, -.04, .02), a + q * .6: o(0, -.12, .16), e: o(0, -.12, .16), e + .2: o(0, .02, -.08)}, 'Core': {a * .6: (-6, 14, 0), a: (8, 0, 0), a + q * .6: (30, 0, 0), e: (30, 0, 0), e + .2: (-4, 0, 0)}, 'Lid': {a * .6: (24, 0, 0), a + q * .6: (-26, 0, 0), e + .2: (30, 0, 0), e + .3: (12, 0, 0)}, **{f'Heel{c}': {a - .10: v('Heel' + c), a: v('Heel' + c, (s * -.14, -.12, .30)), a + q * .6: v('Heel' + c, (s * -.30, .62, .62)), e: v('Heel' + c, (s * -.28, .58, .60)), e + .18: v('Heel' + c, (s * -.05, .10, .10)), e + .26: v('Heel' + c)} for c, s in (('L', 1), ('R', -1))}, **{f'Heel{c}.turn': {a: (30, 0, 0), a + q * .6: (95, 0, 0), e: (90, 0, 0), e + .2: (10, 0, 0)} for c in 'LR'}, **tongue((a * .6, coil), (a + q, gape), (e + .2, st))})
    a, q, e, L = w.T('Gulp'); chew = [e + .14, e + .26, e + .38]; ld = {a * .3: (20, 0, 0), a * .7: (-60, 0, 0), a - .02: (-72, 0, 0), a + q * .7: (OA, 0, 0), e + .08: (OA, 0, 0)}; [ld.update({t - .05: (24, 0, 0), t: (36, 0, 0)}) for t in chew]
    go('Gulp', {'Body': {a * .3: o(0, .10, -.14), a * .75: o(0, .16, .16), a - .05: o(0, -.02, .26), a + q * .7: o(0, -.36, -.08), e + .08: o(0, -.36, -.12), e + .42: o(0, -.10, .06)}, 'Core': {a * .3: (4, 0, 0), a * .75: (-34, 0, 0), a - .05: (-26, 0, 0), a + q * .7: (20, 0, 0), e + .08: (20, 0, 0), e + .30: (2, 4, 2), e + .42: (-20, 0, 0), e + .52: (-16, 0, 0)}, 'Lid': ld, **tongue((a * .3, coil), (a * .7, gape), (a, line(0, -10)), (a + q * .7, coil), (L - .12, coil)), **{f'Foot{c}': {a * .34: v('Foot' + c), a * .75: v('Foot' + c, (s * .06, -.06, .46)), a - .04: v('Foot' + c, (s * .08, -.22, .46)), a + q * .8: v('Foot' + c, (s * .04, -.30, 0)), e + .34: v('Foot' + c, (s * .04, -.30, 0)), L - .14: v('Foot' + c, (0, -.15, .08)), L - .03: v('Foot' + c)} for c, s in (('L', 1), ('R', -1))}})
    a, q, e, L = w.T('Crash'); fold = lambda c, s, i: (s * -.34, (.10, -.16)[i], .0)
    go('Crash', {'Body': {a * .4: o(0, .10, -.20), a * .62: o(0, .10, -.21), a - .12: o(0, 0, .60), a + q * .1: o(0, -.04, .62), a + q * .8: o(0, -.04, -.31), e + .06: o(0, -.04, -.31), e + .14: o(0, -.04, -.27), e + .24: o(0, -.04, -.30)}, 'Core': {a * .5: (-8, 0, 0), a - .1: (-22, 0, 0), a + q * .1: (4, 0, 0), a + q * .8: (0, 0, 0), e + .12: (0, 0, 4), e + .22: (0, 0, -2)}, 'Lid': {a * .3: (-10, 0, 0), a * .5: (OA, 0, 0), a + q * .8: (OA, 0, 0), e + .05: (8, 0, 0), e + .16: (34, 0, 0), e + .3: (20, 0, 0)}, **tongue((a * .5, coil), (e + .2, coil)), **{f'{n}{c}': {a * .66: v(n + c), a - .14: v(n + c, (s * -.30, (.12, -.14)[i], .62)), a + q * .1: v(n + c, (s * -.12, (.0, .0)[i], .78)), a + q * .8: v(n + c, (s * .13, (-.12, .10)[i], .03)), e + .22: v(n + c, (s * .13, (-.12, .10)[i], .0)), L - .10: v(n + c, (s * .05, 0, .05)), L - .01: v(n + c)} for i, n in enumerate(('Foot', 'Heel')) for c, s in (('L', 1), ('R', -1))}})
    # ---- The chest it passes for: shut, on the floor, everything folded away inside -------------------------------------------------------
    hid = {'Body': (0, 0, -H0), 'Core': (0, 0, 0), 'Lid': (OA, 0, 0), **coil, **IN}
    for i, n in enumerate(('Foot', 'Heel')):
        for c, s in (('L', 1), ('R', -1)): hid[n + c] = tuple(V(s * .15, (-.06, .10)[i], .30) - ANK[i] * M[c] * (1, 1, 0) + V(0, 0, -.115)); hid[n + c + '.turn'] = (0, 0, 0); hid[n + c + '.pole'] = (POLE[i] * s,)
    st0 = {**{n + c + '.pole': (0.,) for n in ('Foot', 'Heel') for c in 'LR'}, **st, **{n + c + '.turn': (0, 0, 0) for n in ('Foot', 'Heel') for c in 'LR'}}
    C('Dormant', 1., None, None, loop=True, base=hid); h = lambda c, d=(0, 0, 0): v(c, d, hid)
    C('Shiver', .55, {'Lid': {.1375: h('Lid', (-4, 0, 0)), .2: h('Lid', (0, 0, 0)), .27: h('Lid', (-5, 0, 0)), .33: h('Lid'), .39: h('Lid', (-2.5, 0, 0)), .45: h('Lid')}, 'Core': {.1375: (0, 0, 0), .19: (0, .8, .7), .25: (0, -.9, -.8), .31: (0, .7, .5), .38: (0, -.4, -.3), .46: (0, 0, 0)}}, base=hid)
    L = 1.; go_ = {}
    for i, n in enumerate(('Foot', 'Heel')):
        for c, s in (('L', 1), ('R', -1)): t = .20 + .05 * i + .03 * (s < 0); go_[n + c] = {.12: h(n + c), t: tuple(V(*h(n + c)) * .55 + V(s * .06, 0, .16)), t + .12: tuple(V(*st0.get(n + c, (0, 0, 0))) + V(s * .10, 0, .10)), t + .20: v(n + c, (s * .08, 0, 0)), .80: v(n + c, (s * .08, 0, 0)), .90: v(n + c, (s * .03, 0, .05)), .97: v(n + c)}
    C('Reveal', L, {**go_, **{k: {.10 if k[0] == 'B' else .24: IN[k], .16 if k[0] == 'B' else .50: OUT[k]} for k in IN}, 'Body': {.08: (0, 0, -H0), .24: (0, .02, .10), .36: (0, .02, .16), .48: (0, .04, -.10), .66: (0, .06, .06), .84: (0, .03, .04)}, 'Core': {.1: (0, 0, 0), .16: (0, 3, 3), .24: (-6, -4, -3), .48: (4, 0, 0), .66: (-18, 0, 0), .84: (-12, 0, 0)}, 'Lid': {.06: h('Lid'), .12: h('Lid', (-14, 0, 0)), .17: h('Lid', (-2, 0, 0)), .34: (-20, 0, 0), .48: (18, 0, 0), .66: (-52, 0, 0), .72: (-46, 0, 0), .78: (-54, 0, 0), .86: (-40, 0, 0)}, **{t: {.40: coil[t], .68: gape[t], .84: gape[t]} for t in coil}}, start=hid, end=st0)
    rest0 = {**{n + c + '.pole': (0.,) for n in ('Foot', 'Heel') for c in 'LR'}, **rest, **{n + c + '.turn': (0, 0, 0) for n in ('Foot', 'Heel') for c in 'LR'}}; bk = {}
    for i, n in enumerate(('Foot', 'Heel')):
        for c, s in (('L', 1), ('R', -1)): t = .52 + .07 * i + .05 * (s < 0); bk[n + c] = {t: v(n + c, (s * .06, 0, 0), rest), t + .16: tuple(V(*h(n + c)) * .5 + V(s * .10, 0, .02)), t + .32: h(n + c)}
    C('Settle', 1.3, {**bk, **{k: {.85 if k[0] == 'B' else .10: OUT[k], .97 if k[0] == 'B' else .62: IN[k]} for k in IN}, 'Body': {.30: (0, 0, .03), .50: (0, 0, -.12), .72: (0, 0, -.26), .90: (0, 0, -H0), 1.02: (0, 0, -H0 + .012), 1.10: (0, 0, -H0)}, 'Core': {.3: (-3, 5, 0), .6: (2, -4, 2), .9: (0, 0, 0), 1.02: (0, 0, 1.5), 1.12: (0, 0, 0)}, 'Lid': {.25: (-8, 0, 0), .55: (4, 0, 0), .92: h('Lid', (-12, 0, 0)), 1.0: h('Lid'), 1.06: h('Lid', (-4, 0, 0)), 1.13: h('Lid')}, **{t: {.5: coil[t]} for t in coil}}, start=rest0, end=hid)
    return R
STAGE = dict(eye=V(-2.4, -3.0, 1.9), at=V(0, -.1, .62), wide=2.9)
SHOTS = [((-2.0, -3.0, 1.9), (0, -.1, .68), 2.1), ((-4, -.01, .95), (0, -.1, .68), 2.1), ((0, -4, 1.5), (0, 0, .68), 2.1), ((.7, -2.2, 1.9), (.0, -.12, .92), 1.15), ((2.2, 3, 1.9), (0, .05, .65), 2.1), ((-1.0, -3, 1.7), (-.62, -.3, .42), .95)]
FRONT = .40
