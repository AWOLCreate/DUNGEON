# The Broodmother: not the hunter grown large but what a hunter never becomes. A thick high shield, short strong legs drawn in round a belly so swollen
# with eggs that its plates have come apart and lie like islands on the skin. Jaws that strike downward, side by side. She does not chase: she stands
# over her brood with her forelegs up. Her silk holds everything she keeps: three sacs on the left flank, one of them hatched, and on the right
# somebody who came down here before you, wound in, with the skull and one hand outside.
from arachnid import *
NAME = 'Broodmother'; B = {}; Z = 1.6
def bone(k, at, up=None): B[k] = (V(*at), up)
#         hip                  knee               end of the shank     tip             thick (in the hunter's measure)
ROWS = [((.175, -.345, .485), (.385, -.640, .800), (.600, -1.030, .430), (.650, -1.185, 0), 1.66, dict(pat=.092, deep=1.20)),
        ((.230, -.235, .475), (.560, -.405, .735), (.855, -.560, .370), (.925, -.605, 0), 1.52, dict(pat=.090, deep=1.16)),
        ((.232, -.095, .475), (.590, -.045, .705), (.900, .060, .350), (.975, .085, 0), 1.40, dict(pat=.086, deep=1.12)),
        ((.178, .030, .485), (.600, .285, .830), (.835, .680, .430), (.880, .825, 0), 1.56, dict(pat=.094, deep=1.14, tar=.66))]
LEGS = [Leg(i, h, k, t, f, w * Z, **q) for i, (h, k, t, f, w, q) in enumerate(ROWS)]                                             # as it moves
SMALL = [Leg(i, *(tuple(V(*p) / Z) for p in (h, k, t, f)), w, **q) for i, (h, k, t, f, w, q) in enumerate(ROWS)]             # as it is made
bone('Rig', (0, 0, 0)); bone('Core', (0, -.05, .545), 'Rig'); bone('Abdomen', (0, .165, .560), 'Core'); bone('Belly', (0, .62, .52), 'Abdomen'); bone('Skull', (0, -.33, .550), 'Core'); bone('Fang', (0, -.690, .285), 'Skull')
CH = [V(.069, -.470, .560), V(.079, -.655, .425)]; FA = [V(.080, -.668, .412), V(.081, -.699, .360), V(.078, -.699, .306), V(.072, -.672, .258), V(.065, -.628, .232)]
PALP = [V(.150, -.420, .480), V(.225, -.640, .635), V(.268, -.765, .520), V(.250, -.850, .315)]
for q, sg in (('L', 1), ('R', -1)):
    bone('Chel' + q, CH[0] * M(sg), 'Skull'); bone('Claw' + q, FA[0] * M(sg), 'Chel' + q); bone('Palp' + q, PALP[0] * M(sg), 'Skull'); bone('Palp2' + q, PALP[1] * M(sg), 'Palp' + q)
    for l in LEGS: l.bones(bone, q, sg)
# Eight small eyes crowded on one knob: she needs them only for light and dark.
EYE = [((.0195, -.490, .690), .0175), ((.052, -.470, .672), .0110), ((.018, -.436, .716), .0070), ((.050, -.430, .702), .0125)]
LOOK = [V(.15, -1, .35), V(.9, -1, .15), V(.3, -.1, 1), V(1, .1, .55)]
def bigger(p, z=Z):
    for k in ('v', 'hv'): setattr(p, k, (getattr(p, k) * z).astype(np.float32))
    if callable(p.bone) and not isinstance(p.bone, Sculpt): f = p.bone; p.bone = lambda v: f(np.asarray(v) / z)
    return p
def front():
    s = Sculpt(.03); s.ball('Core', (0, -.150, .520), (.262, .262, .095), .03); s.ball('Core', (0, -.120, .560), (.185, .185, .085), .06)
    s.limb('Skull', [(0, -.230, .590, .150, .085), (0, -.330, .605, .150, .098), (0, -.420, .605, .136, .096), (0, -.480, .590, .116, .080)], .045, n=11)
    s.ball('Skull', (0, -.455, .668), (.066, .050, .040), .020)                                                                         # the knob the eyes stand on
    s.limb('Skull', [(.085, -.485, .550, .045), (0, -.505, .548, .046)], .026, sym=True)
    rim = [V(.262 * sin(a), -.150 - .262 * cos(a), .492) for a in np.linspace(.60, pi - .30, 11)]; s.limb('Core', [(*p, .024, .015) for p in rim], .016, wide=UP, sym=True, n=24)
    s.under((0, 0, .462), (0, 0, -1), .02)
    # A deep bowed slit across the middle, furrows from it, and the step between head and shield.
    s.line([(.055, -.070, .68), (.030, -.092, .68), (0, -.100, .68), (-.030, -.092, .68), (-.055, -.070, .68)], .014, .028, sym=False); f0 = V(0, -.095, .68)
    for a, l, w, d in ((.80, .24, .020, .017), (1.32, .24, .018, .011), (1.82, .24, .018, .011), (2.40, .22, .018, .010)): e = V(sin(a), -cos(a), 0); s.line([x for x in s.on([f0 + e * r + V(0, 0, .03 - .7 * r * r) for r in (.060, .10, .16, l)])[0]], w, d, n=14)
    for a in (1.06, 1.57, 2.1): e = V(sin(a), -cos(a), 0); s.line([f0 + e * r - UP * r * .35 for r in (.09, .16, .22)], .032, -.0065, n=10)
    # Old age: knobs along the edge of the shield, worn blunt; and a dent where something once hit her.
    for a, r in ((1.02, .017), (1.45, .021), (1.88, .019), (2.30, .015)): p = V(.250 * sin(a), -.150 - .250 * cos(a), .515); s.limb('Core', [(*p, r * 1.5), (*(p + V(sin(a), -cos(a), .8) * r * 1.5), r)], .014, sym=True)
    s.ball(None, (-.115, -.20, .685), (.050, .036, .030), .020, op=1); s.line([(-.155, -.185, .68), (-.118, -.205, .69), (-.085, -.190, .70), (-.052, -.215, .72)], .006, .009, sym=False)
    return s
def seats(s):
    out = []
    for (p, r), d in zip(EYE, LOOK): a, n = s.on([p], 12); out.append((a[0] - n[0] * r * .42, unit(unit(d) * .6 + n[0] * .7), r))
    return out
def facing(s, E):
    for c, d, r in E:
        x = unit(np.cross(d, UP)); y = np.cross(x, d); s.ball(None, c, r * 1.05, .003, op=1, sym=True); s.limb('Skull', [(*(c + (x * cos(a) + y * sin(a)) * r * 1.10 + d * r * .15), r * (.26 + .10 * sin(a))) for a in np.linspace(0, 2 * pi, 13)], .004, sym=True, n=24)
    return s
def jawbone():
    # Built to drive the fang straight down: a deep swollen block, flat where it rubs against the other, a rake of blunt teeth at its lip.
    a, b = CH; f = unit(b - a); s = Sculpt(.014); s.limb('ChelL', [(*(a + V(0, .055, .004)), .048, .056), (*(a + V(.002, .002, .012)), .0600, .0760), (*(lerp(a, b, .34) + V(.003, -.010, .026)), .0650, .0850), (*(lerp(a, b, .68) + V(.002, -.012, .016)), .0590, .0740), (*(lerp(a, b, .93) + V(.001, -.004, .004)), .0450, .0540), (*(b + f * .012), .0340, .0380)], .006, n=17)
    s.under((.0035, 0, 0), (-1, 0, 0), .008); s.limb(None, [(*(b + f * .022 + V(0, .004, -.018)), .018), (*(b + V(0, .050, -.040)), .020), (*(b + V(0, .110, -.050)), .014)], .008, op=1)
    for j in range(6): t = j / 5; s.ball('ChelL', b + V(.030 - .046 * t, -.036 + .012 * t, .004 + .016 * sin(pi * t)), (.0065, .0065, .0125), .005)
    s.line([lerp(a, b, .15) + V(.030, -.05, .10), lerp(a, b, .85) + V(.022, -.04, .08)], .018, -.0045, sym=False); return s
# ---- the belly -----------------------------------------------------------------------------------------------------------------------------
AB = [(.165, .560, .050, .042), (.215, .565, .130, .110), (.300, .575, .265, .235), (.430, .578, .400, .350), (.600, .565, .486, .415), (.780, .545, .490, .410), (.950, .525, .410, .345), (1.080, .505, .275, .235), (1.165, .490, .125, .115)]
_a = np.array(AB)
def girth(y): return np.interp(y, _a[:, 0], _a[:, 2]), np.interp(y, _a[:, 0], _a[:, 3]), np.interp(y, _a[:, 0], _a[:, 1])
def around(a, y, k=1.25): w, h, z = girth(y); return V(sin(a) * w * k, y, z + cos(a) * h * k)
#        angle   y     half across  half along   turned
MID = [(.00, .280, .150, .050, 0), (.02, .415, .225, .064, .03), (-.01, .575, .255, .070, -.04), (.02, .740, .245, .068, .05), (-.03, .893, .195, .060, -.02), (.0, 1.025, .125, .046, 0)]
SIDE = [(.92, .440, .084, .052, .2), (.98, .600, .098, .058, .1), (1.00, .765, .092, .056, -.1), (.98, .915, .070, .048, -.2), (1.50, .520, .058, .044, .3), (1.56, .690, .064, .046, 0), (1.54, .860, .052, .040, -.3)]
def lumps(): return [(a, y, x, l, t) for a, y, x, l, t in MID] + [(sg * a + .03 * (sg < 0), y + .014 * (sg < 0), x * (1 if sg > 0 else .93), l, sg * t) for a, y, x, l, t in SIDE for sg in (1, -1)]
_bag = {}
def bag():
    # The skin alone, before anything is set in it: sagging, heavier low down and behind, a little to the left where most of the eggs lie.
    if 'bag' in _bag: return _bag['bag']
    s = Sculpt(.03); s.limb('Abdomen', [(0, y, z, w, h) for y, z, w, h in AB], .01, n=34); s.ball('Abdomen', (.030, .730, .400), (.455, .400, .285), .09); s.ball('Abdomen', (.17, .82, .46), (.31, .28, .26), .08); s.under((0, .7, .118), (0, 0, -1), .06); _bag['bag'] = s; return s
def frame(a, y, t=0.):
    p, n = (x[0] for x in bag().on([around(a, y)], 12)); u = V(0, 1, 0); v = unit(u - n * (u @ n)); x = np.cross(v, n); c, s_ = cos(t), sin(t); return p, np.stack([x * c + v * s_, v * c - x * s_, n]), n
def back():
    if 'back' in _bag: return _bag['back']
    s = bag().copy(); F = [(frame(a, y, t), x, l) for a, y, x, l, t in lumps()]
    for (p, A, n), x, l in F: s.ball(None, p + n * .020, (x * 1.12, l * 1.20, .042), .030, op=1, axes=A)                                 # each plate lies in a hollow the skin swells round
    g = lambda a, y: s.on([around(a, y)])[0][0]
    for y, k, b in ((.348, .050, .030), (.497, .062, .036), (.660, .066, .038), (.820, .060, .034), (.965, .048, .028)):       # between the plates the skin bellies out, ring behind ring
        s.limb('Abdomen', [(*(lambda q: q[0][0] - q[1][0] * (k - b * (1 - .35 * abs(a) / 2.3)))(bag().on([around(a, y + .012 * sin(3 * a))], 12)), k * (1 - .18 * abs(a) / 2.3)) for a in np.linspace(-2.3, 2.3, 15)], .040, n=36)
    # Folds where the skin is still loose: at the root, round the vents, low on the flanks where it hangs.
    for y, d in ((.225, .012), (.260, .009)): s.line([g(a, y) for a in np.linspace(-2.6, 2.6, 13)], .016, d, sym=False, n=40)
    for y in (1.060, 1.095, 1.128): s.line([g(a, y) for a in np.linspace(-2.9, 2.9, 11)], .014, .008, sym=False, n=36)
    for a0, a1, y0, y1, d in ((1.75, 2.15, .36, .92, .010), (2.05, 2.45, .40, .88, .008), (-1.75, -2.2, .40, .98, .010), (-2.1, -2.5, .38, .80, .008), (1.62, 1.75, .30, .55, .007), (-1.60, -1.7, .32, .60, .007)): s.line([g(lerp(a0, a1, t), lerp(y0, y1, t)) for t in np.linspace(0, 1, 6)], .024, d, sym=False)
    for sg in (1, -1): s.line([g(sg * a, .345) for a in (2.2, 2.6, 3.05)], .014, .012, sym=False); s.ball('Abdomen', g(sg * 2.72, .315) + UP * .012, (.055, .040, .022), .016)                    # the furrow and the lids of her lungs
    s.ball('Abdomen', (0, 1.165, .490), (.055, .040, .045), .02); _bag['back'] = s; return s
def scutes():
    # What is left of the shell it had when it was slim.
    R = Sculpt(.004); r = np.random.default_rng(4)
    for a, y, x, l, t in lumps():
        p, A, n = frame(a, y, t); R.ball('Abdomen', p, (x, l, .085), .010, axes=A)
        for q in (-1, 1): R.ball('Abdomen', p + A[0] * q * x * .42 + A[1] * l * r.uniform(-.12, .12), (x * .58, l * r.uniform(.88, 1.06), .085), .014, axes=A)
    def swell(P, b, d): return .0022 * np.sin(d * 330) * smooth(d, -.006, -.02) + .022 * smooth(-d, -.004, .055) - .006
    g = plate(back(), R, -.012, .024, .0060, .0020, .012, swell, soft=.006); from scipy.ndimage import gaussian_filter
    g.g = gaussian_filter(g.g, .7); return g
# ---- what the silk holds -------------------------------------------------------------------------------------------------------------------
def spot(a, y, up=0.): p, n = (x[0] for x in bag().on([around(a, y)], 12)); return p + n * up, n
SACS = [(1.02, 1.000, .040, .125, 0), (1.50, .915, .052, .165, 1), (2.02, .800, .030, .140, 0), (1.44, .690, .024, .108, 0)]                          # angle, y, how far out, size, torn
WRAP = [(-.62, .455, .020, .080), (-.70, .520, .024, .135), (-.80, .610, .028, .128), (-.93, .700, .022, .098), (-1.02, .790, .026, .124), (-1.13, .880, .040, .112), (-1.26, .960, .030, .082), (-1.36, 1.03, .016, .064), (-1.36, 1.085, .010, .040)]
def sacs(): return [(*spot(a, y, u), r, t) for a, y, u, r, t in SACS]
def silken():
    s = Sculpt(.02); r = np.random.default_rng(6); q = [spot(a, y, u) for a, y, u, _ in WRAP]; w = [x[3] for x in WRAP]; ln = lambda pts, wd, dp: s.line(s.on(pts, 10)[0], wd, dp, sym=False, n=5 * len(pts))
    s.limb('Abdomen', [(*p, k, k * .80) for (p, n), k in zip(q, w)], .02, wide=(0, .3, 1), n=34)                                            # somebody: shoulders, waist, hips, and the legs drawn up
    p, n = spot(-1.02, .800, .115); p2, _ = spot(-.80, .930, .085); s.limb('Abdomen', [(*spot(-1.00, .770, .05)[0], .074), (*p, .062), (*p2, .050), (*spot(-.92, 1.045, .035)[0], .040)], .035, n=17)                 # the other knee
    p, n = spot(-.74, .505, .06); s.limb('Abdomen', [(*spot(-.92, .500, .085)[0], .052), (*spot(-1.12, .600, .092)[0], .044), (*spot(-1.14, .720, .088)[0], .034)], .030, n=13)          # an arm across it
    T = lambda t: tuple(np.interp(t, range(len(WRAP)), [x[i] for x in WRAP]) for i in range(4))
    # the felt they stand in, thick at their feet and thin at its edge
    for a, y, k in ((1.20, .86, .12), (1.60, .80, .13), (1.75, .96, .12), (1.25, 1.04, .10), (1.80, .68, .09), (.80, 1.02, .08), (1.98, .90, .10), (-1.35, .70, .10), (-1.30, .90, .10), (-.55, .60, .08), (-.60, .78, .08), (-.72, 1.02, .08), (-1.50, .55, .06)):
        p, A, n = frame(a, y); s.ball('Abdomen', p + n * .006, (k * 1.25, k, .028), .055, axes=A)
    for (c, n, R, torn) in sacs():      # flat lentils of paper silk, a seam round each
        x = unit(np.cross(n, UP)); y = np.cross(n, x); A = np.stack([x, y, n]); s.ball('Abdomen', c, (R, R * .92, R * .66), .034, axes=A)
    for i in range(24):                 # wound round and round: each turn bites in
        t = r.uniform(.45, len(WRAP) - 1.4); sl = r.uniform(-.8, .8); q = []
        for z in np.linspace(-1, 1, 9): a, y, u, k = T(np.clip(t + sl * z * .8, .4, len(WRAP) - 1)); q.append(spot(a + z * .42, y + sl * .05 * z, u + k * 1.3 * sqrt(max(.02, 1 - z * z)))[0])
        ln(q, r.uniform(.010, .017), r.uniform(.007, .013))
    for (c, n, R, torn) in sacs():
        x = unit(np.cross(n, UP)); y = np.cross(n, x); rim = [c + (x * cos(a) + y * sin(a)) * R * 1.02 + n * R * (.10 + .05 * sin(3 * a)) for a in np.linspace(0, 2 * pi, 17)]; ln(rim, .011, -.0085)
        for i in range(9): a = i * .698 + R * 40; b = a + r.uniform(.5, 1.1); ln([c + (x * cos(lerp(a, b, u)) + y * sin(lerp(a, b, u))) * R * (.12 + .82 * u) + n * R * .72 * sqrt(max(0, 1 - (.12 + .82 * u) ** 2)) for u in np.linspace(0, 1, 5)], .010, .0052 if i % 3 else -.0045)
        for i in range(3): a = r.uniform(0, 6.3); s.ball(None, c + (x * cos(a) + y * sin(a)) * R * .62 + n * R * .62, (R * .34, R * .30, R * .10), .030, op=1, axes=A if False else np.stack([x, y, n]))
        if torn:                        # split along one side and dried open
            A = np.stack([x, y, n]); s.ball(None, c, (R * .88, R * .80, R * .56), .006, op=1, axes=A); o = c + n * R * .50
            s.limb(None, [(*(o - x * R * .62 + y * R * .22), R * .10), (*(o - x * R * .22 - y * R * .02), R * .30), (*(o + x * R * .18 - y * R * .10), R * .36), (*(o + x * R * .55 + y * R * .16), R * .16)], .012, op=1, n=9)
            for a, l, k in ((.4, .62, .10), (1.3, .60, .13), (2.2, .55, .10), (3.6, .58, .12), (4.6, .62, .15), (5.5, .55, .10)): e = x * cos(a) + y * sin(a); s.limb(None, [(*(o + e * R * .15), R * k), (*(o + e * R * l), R * .025)], .008, op=1)
    p, n = spot(-.60, .395, .052); s.ball(None, p + V(-.004, -.062, .012), (.075, .070, .085), .016, op=1); return s                         # the face is out
def laid(m, at, F, k=1.): return (m[0] @ F.T * k + at).astype(np.float32), m[1]
def deadhead():
    # A dead man's head, a copy of the skeleton's as it stood, about its own middle; the lower jaw is gone.
    # Fourteen centimetres and a half across, eighteen and a half long: brow, sockets, cheek arches that stand free, the nose's pear, and every hole that belongs.
    s = Sculpt(.012); H = 'c'; c = V(0, 0, 0); ball = lambda at, r, k=.012, **o: s.ball(H, c + V(*at), r, k, **o); L = lambda pts, k=.006, **o: s.limb(H, [(*(c + V(*q[:3])), *q[3:]) for q in pts], k, **o)
    ball((0, .020, .014), (.0715, .0880, .0690), .02); ball((0, -.044, .014), (.0590, .0520, .0580), .02); ball((0, .070, -.008), (.0540, .0420, .0480), .02); ball((0, .050, -.044), (.0460, .0400, .0260), .02); [ball((g * .046, .044, .034), (.028, .032, .032), .02) for g in (1, -1)]; [ball((g * .024, -.076, .034), (.022, .018, .020), .02) for g in (1, -1)]
    L([(0, .016, -.060, .021, .010), (0, -.030, -.054, .018, .012), (0, -.052, -.046, .036, .028)], .012)
    for g in (1, -1):
        G = lambda pts, k=.006, **o: L([(g * q[0], *q[1:]) for q in pts], k, **o)
        G([(.008, -.0935, -.0060, .0090), (.022, -.0930, -.0015, .0085), (.038, -.0860, -.0010, .0078), (.050, -.0740, -.0060, .0074), (.0555, -.0650, -.0150, .0070)], .008, n=17)          # brow
        G([(.0555, -.0660, -.0120, .0068), (.0560, -.0660, -.0280, .0060), (.0530, -.0680, -.0440, .0078), (.0430, -.0760, -.0540, .0085), (.0310, -.0830, -.0560, .0080), (.0200, -.0880, -.0480, .0060)], .006, n=21)          # rim of the socket, cheek bone
        G([(.0520, -.0660, -.0470, .0090, .0110), (.0600, -.0500, -.0480, .0070, .0105), (.0670, -.0300, -.0455, .0042, .0076), (.0695, -.0100, -.0420, .0038, .0064), (.0675, .0080, -.0400, .0052, .0068), (.0600, .0190, -.0380, .0090, .0085)], .005, n=25)          # its arch
        G([(.0100, -.0935, -.0120, .0052), (.0125, -.0930, -.0280, .0048), (.0160, -.0900, -.0420, .0066), (.0185, -.0880, -.0580, .0080), (.0210, -.0840, -.0740, .0090)], .006, n=17)          # beside the nose, down to the eye tooth
        s.limb(H, [(*(c + V(g * q[0], *q[1:3])), *q[3:]) for q in ((.0300, -.0440, -.0760, .0060, .0110), (.0290, -.0600, -.0780, .0062, .0120), (.0225, -.0760, -.0790, .0062, .0125), (.0110, -.0865, -.0790, .0060, .0120), (.0, -.0890, -.0785, .0058, .0118))], .006, wide=(1, .4, 0), n=21)          # where the teeth stand
        G([(.0430, -.0640, -.0560, .0080, .0100), (.0330, -.0560, -.0700, .0080, .0100)], .010); G([(.0570, .0320, -.0400, .0130, .0170), (.0540, .0300, -.0600, .0110, .0130), (.0510, .0260, -.0780, .0066, .0076)], .010); G([(.0440, .0180, -.0560, .0036), (.0400, .0060, -.0800, .0014)], .003); G([(.0160, .0340, -.0660, .0085, .0070), (.0110, .0080, -.0700, .0085, .0080)], .005); G([(.0260, -.0300, -.0560, .0040, .0100), (.0250, -.0260, -.0800, .0026, .0070)], .005)
        ball((g * .0310, -.0910, -.0290), (.0192, .0300, .0172), .004, op=1, axes=(unit((1, 0, -.20 * g)), (0, 1, 0), unit((.20 * g, 0, 1)))); ball((g * .0275, -.0640, -.0290), (.0165, .0220, .0145), .005, op=1); ball((g * .0650, -.0300, -.0260), (.0130, .0330, .0230), .008, op=1); ball((g * .0705, .0060, -.0060), (.0100, .0400, .0280), .016, op=1); ball((g * .0690, .0160, -.0480), (.0090, .0044, .0050), .0025, op=1); ball((g * .0300, -.0900, -.0600), (.0022, .0060, .0020), .0015, op=1); ball((g * .0390, -.0920, .0060), (.0016, .0050, .0014), .001, op=1)
        s.line([c + V(g * .060, -.066, -.004), c + V(g * .060, -.044, .034), c + V(g * .066, .000, .046), c + V(g * .067, .040, .032), c + V(g * .062, .058, .000)], .0040, -.0022, sym=False)          # where the jaw's muscle was fixed
    L([(0, -.0935, -.0100, .0090, .0070), (0, -.0990, -.0220, .0066, .0056), (0, -.1050, -.0330, .0052, .0040)], .004); s.limb(None, [(*(c + V(0, -.112, -.0420)), .0050, .024), (*(c + V(0, -.108, -.0540)), .0098, .026), (*(c + V(0, -.106, -.0650)), .0112, .024)], .0025, op=1, wide=(1, 0, 0)); L([(.0006, -.082, -.044, .0014), (-.0006, -.084, -.066, .0016)], .001); L([(0, -.0935, -.0680, .0024), (0, -.0985, -.0665, .0014)], .002)
    ball((0, .026, -.070), (.0125, .0150, .0140), .003, op=1); L([(-.030, .098, -.020, .0036), (0, .108, -.016, .0066), (.030, .098, -.020, .0036)], .008); z_ = lambda P, a, n: [c + V(*q) + V(*a) * .0026 * (-1) ** i for i, q in enumerate(curve(np.array(P), n))]
    s.line(z_(((-.066, -.030, .000), (-.056, -.024, .046), (-.030, -.014, .078), (0, -.006, .084), (.030, -.014, .078), (.056, -.024, .046), (.066, -.030, .000)), (0, 1, 0), 45), .0018, .0016, sym=False, n=130); s.line(z_(((0, -.006, .084), (0, .040, .082), (0, .080, .056), (0, .098, .030)), (1, 0, 0), 31), .0018, .0016, sym=False, n=90); s.line(z_(((-.062, .066, -.020), (-.040, .092, .008), (0, .104, .030), (.040, .092, .008), (.062, .066, -.020)), (0, 0, 1), 35), .0018, .0016, sym=False, n=100)
    s.limb(None, [(*(c + V(-.026, .046, .090)), .0014, .013), (*(c + V(-.044, .010, .080)), .0024, .015), (*(c + V(-.058, -.024, .058)), .0010, .013)], .0010, op=1, wide=(.4, .3, .8)); s.limb(None, [(*(c + V(-.044, .010, .075)), .0010), (*(c + V(-.030, -.008, .082)), .0009), (*(c + V(-.026, -.030, .078)), .0004)], .0008, op=1); ball(None or (.0, 0, 0), 1e-4, .001); s.ball(None, c + V(0, .012, .008), (.062, .078, .060), .004, op=1)
    arc = curve(np.array(((.0300, -.0440, -.084), (.0290, -.0600, -.0855), (.0225, -.0770, -.0865), (.0110, -.0880, -.0870), (.0, -.0905, -.0868))), 40)
    for q, r in ((3, .0050), (11, .0048), (19, .0040), (26, .0036), (32, .0037), (38, .0042)): x, y, z = arc[q]; [s.ball(H, (g * x, y, z), (r, r * .8, .0085), .0015) for g in ((1, -1) if q != 19 else (1,))]
    return s
def dead_man():
    # Skull and hand: old, dry, half under the silk.
    out = []; q = Piece.of('skull', deadhead().field(.0030), MAT['bone'], 2200, 'Abdomen', web=False); c = V(0, -.012, -.020); p, n = spot(-.60, .395, .058); f = unit(V(-.28, -1, .10)); x = unit(np.cross(f, unit(n + V(-.35, 0, .2)))); u = np.cross(x, f); F = np.stack([-x, -f, u], 1); F = F if np.linalg.det(F) > 0 else np.stack([x, -f, u], 1)
    for k in ('v', 'hv'): setattr(q, k, ((getattr(q, k) - c) @ F.T * .98 + p).astype(np.float32))
    q.n, q.hn = (q.n @ F.T).astype(np.float32), (q.hn @ F.T).astype(np.float32); out.append(q)
    p, n = spot(-1.12, .800, .105); d = unit(n * .55 + V(-.2, -.35, -.62)); h = Hand(p + d * .085, d, unit(V(.1, 1, -.2)), 1.05, 4, (26, 38, 30), spread=.5, thick=.66); g = Sculpt(.006); h.sculpt(g, 'Abdomen', 'Abdomen', 'Abdomen', .0035); g.limb('Abdomen', [(*(p - d * .05), .022, .018), (*(p + d * .02), .019, .015), (*(p + d * .09), .017, .013)], .008)
    for i, fp in enumerate(h.fingers): g.line([h.w - h.p * .02, fp[0] - h.p * .02], .004, -.0025, sym=False)
    out.append(Piece.of('hand', grid_of(g, .0036), MAT['dried'], 1500, 'Abdomen', web=False)); return out
def eggs():
    r = np.random.default_rng(11); m = []
    for c, n, R, torn in sacs():
        if not torn: continue
        x = unit(np.cross(n, UP)); y = np.cross(n, x)
        for i in range(17): a, k = i * 2.4, sqrt((i + .5) / 17) * .66; m.append(orb(c + (x * cos(a) + y * sin(a)) * R * k * .95 - n * R * (.30 - .28 * k) + r.normal(0, .002, 3), n, R * r.uniform(.155, .20), 9, 6))
    return [Piece('egg', *joined(*m), MAT['egg'], 'Abdomen')]
def brood():
    # Those who are out: round the torn sac, and up over her back. Each a whole spider the size of a fist.
    r = np.random.default_rng(9); m = []; P = [(1.36, .830), (1.20, .900), (1.62, 1.04), (1.86, .930), (1.05, .800), (.62, .840), (.42, .655), (.98, .640), (.20, .800), (-.20, .640), (.55, .480), (1.10, .500), (-.12, .945)]
    s = silken() if 'silk' not in _bag else _bag['silk']; ab = _bag.get('both') or back()
    for i, (a, y) in enumerate(P):
        q = around(a, y, 1.45); k, n = (x[0] for x in ab.on([q], 14)); k2, n2 = (x[0] for x in s.on([q], 14)); p, n = (k2, n2) if np.linalg.norm(k2 - q) < np.linalg.norm(k - q) else (k, n); p = p + n * .010; z = r.uniform(.80, 1.30); f = V(r.normal(0, .9), -1, r.normal(0, .5)); f = unit(f - n * (f @ n)); x = np.cross(f, n); at = lambda u, v, w: p + (x * u + f * v + n * (w + .002)) * z
        m.append(lathe([(0, -.030), (.015, -.023), (.0225, -.006), (.019, .012), (0, .026)], at(0, -.030, .022), -f, 8)); m.append(lathe([(0, -.017), (.0125, -.011), (.0145, 0), (.009, .013), (0, .018)], at(0, .010, .017), f, 7))
        for sg in (1, -1):
            for j, g in enumerate((.95, .35, -.25, -.90)): b = r.normal(0, .003, 3); m.append(swept([(*at(sg * .009, .010 + g * .006, .016), .0032), (*(at(sg * .036, .012 + g * .026, .036) + b), .0030), (*(at(sg * .056, .010 + g * .046, .014) + b), .0020), (*at(sg * .066, .008 + g * .058, -.004), .0008)], 4, cap=False))
    return [Piece('young', *joined(*m), MAT['young'], 'Abdomen')]
def strings():
    # Threads that carry the load: taut from the felt to the plates and to the spinnerets, thick where many run together.
    m = []; ab, sk = back(), _bag['silk']
    def run(a0, y0, a1, y1, w, sag=.0, n=9, up=.012):
        q = []
        for i in range(n): t = i / (n - 1); a_ = around(lerp(a0, a1, t), lerp(y0, y1, t), 1.35); p, k = (x[0] for x in ab.on([a_], 12)); p2, k2 = (x[0] for x in sk.on([a_], 12)); p, k = (p2, k2) if np.linalg.norm(p2 - a_) < np.linalg.norm(p - a_) and abs(float(sk.at(p2[None])[0])) < .004 else (p, k); q.append((*(p + k * (up * sin(pi * t) ** .5 - .007) - UP * sag * sin(pi * t)), w * (1 + 1.1 * abs(2 * t - 1) ** 5)))
        m.append(swept(q, 4, (1, 0, 0), cap=False))
    for a0, y0, a1, y1, w in ((1.2, .80, .62, .60, .0020), (1.3, .75, .5, .49, .0018), (1.6, .66, 1.2, .33, .0022), (1.9, .68, 2.3, .38, .0020), (-.9, .56, -.5, .33, .0022), (-1.0, .60, -1.6, .36, .0018), (-1.4, .76, -2.3, .52, .0020), (-1.45, .86, -2.6, .86, .0022), (1.0, .92, .20, .72, .0032), (1.1, .86, .10, .56, .0024), (.95, 1.00, .1, .90, .0030), (1.35, .66, .30, .42, .0024), (1.5, .62, .95, .36, .0030), (1.75, .62, 1.45, .34, .0024), (2.1, .72, 2.5, .50, .0028), (2.15, .86, 2.9, .80, .0028), (-.60, .52, .05, .40, .0030), (-.70, .72, -.02, .73, .0032), (-.75, .84, .1, .89, .0024), (-1.3, .62, -1.75, .42, .0028), (-1.45, .80, -2.2, .70, .0030), (-1.4, .95, -2.1, 1.0, .0026), (-1.2, .56, -1.30, .32, .0024), (1.5, 1.04, 2.2, 1.12, .0036), (1.2, 1.08, 1.4, 1.15, .0036), (-1.1, 1.06, -1.3, 1.15, .0036), (.4, 1.06, .2, 1.15, .0030)): run(a0, y0, a1, y1, w * .95)
    fr = _bag['fr']; r = np.random.default_rng(23); M_ = [Piece('strand', *joined(*m), MAT['silk'], 'Abdomen')]; q = []
    for x, y, a, ya in ((.17, .055, .75, .42), (.215, -.01, 1.05, .47), (.10, .085, .25, .36), (-.14, .07, -.55, .40), (-.20, .02, -.85, .50), (-.225, -.03, -1.15, .46), (.235, -.05, 1.35, .52), (.05, .095, .62, .52)):
        e, n = (z[0] for z in fr.on([(x, y, .53)], 12)); c, n2 = (z[0] for z in ab.on([around(a, ya, 1.35)], 12)); e = e - n * .004; c = c - n2 * .004; w = r.uniform(.0018, .0032); q.append(swept([(*(lerp(e, c, t) - UP * r.uniform(.012, .035) * sin(pi * t)), w * (1 + 1.6 * abs(2 * t - 1) ** 5)) for t in np.linspace(0, 1, 8)], 4, (1, 0, 0), cap=False))
    p = Piece('bridge', *joined(*q), MAT['silk'], share('Core', 'Abdomen', (0, .18, .56), (0, 1, 0), .10)); return M_ + [p]
def bits():
    out = []; k = MAT
    for x, y, z, r, l, dz in ((.040, 1.175, .462, .024, .105, -.30), (.022, 1.185, .505, .017, .066, .12)): p = V(x, y, z); d = unit(V(.25, 1, dz)); g = Sculpt(.003).limb('Abdomen', [(*(p - d * .02), r * 1.05), (*(p + d * l * .42), r * 1.02), (*(p + d * l * .52), r * .82), (*(p + d * l * .60), r * .88), (*(p + d * l * .93), r * .62), (*(p + d * l), r * .30)], .002, n=20); out += both([shell('spinneret', g, .0034, k['chitin'], 220, 'Abdomen', (p, p + d * l))])
    q = [(0, .070, .545, .075, .055), (0, .105, .552, .050, .042), (0, .140, .557, .042, .037), (0, .175, .560, .052, .046), (0, .215, .565, .090, .080)]; out.append(Piece('waist', *swept(q, 16, (1, 0, 0), 13), k['skin'], share('Core', 'Abdomen', (0, .150, .557), (0, 1, 0), .045)))
    s = Sculpt(.014); s.limb('Core', [(0, -.385, .445, .050, .020), (0, -.290, .425, .115, .026), (0, -.150, .415, .140, .028), (0, -.020, .425, .105, .024), (0, .065, .445, .035, .018)], .01, n=17); [s.line([V(x * .14, y, .39), V(x * .10, y + .006, .388)], .013, .007, sym=True) for x, y in ((1, -.29), (1, -.155), (1, -.02))]; out.append(shell('breast', s, .0056, k['chitin'], 480, 'Core', (V(0, -.38, .43), V(0, .07, .43)))); s = Sculpt(.02).ball('Core', (0, -.150, .470), (.205, .240, .040)); out.append(Piece.of('under', s.field(.010), k['skin'], 440, 'Core', web=False))
    s = Sculpt(.007).limb('Skull', [(0, -.40, .462, .034, .022), (0, -.465, .462, .025, .018)], .005); s.limb('Skull', [(.115, -.405, .468, .044, .034), (.070, -.475, .458, .037, .027), (.044, -.515, .452, .022, .018)], .005, sym=True, n=9); out.append(shell('mouth', s, .0055, k['chitin'], 480, 'Skull', (V(0, -.38, .46), V(0, -.52, .46))))
    a, b, c, d = (x / Z for x in PALP); f = unit(b - a); g = unit(c - b); h = unit(d - c); sd = unit(np.cross(f * (1, 1, 0), UP)); w_ = 1.18; T = lambda *q: tuple((*p[:3], *(x * w_ for x in p[3:])) for p in q)
    p = Sculpt(.003); p.limb('PalpL', T((*(a - f * .012), .0165), (*(a + f * .010), .0180), (*(a + f * .020), .0140), (*lerp(a, b, .35), .0190, .0225), (*lerp(a, b, .75), .0165, .0190), (*(b - f * .004), .0175, .0190)), .002, wide=sd, n=16); w = Sculpt(.003).limb('Palp2L', T((*(b + g * .004), .0135), (*(b + g * .020), .0160, .0175), (*(b + g * .042), .0145, .0155)), .002, wide=sd, n=9); w.limb('Palp2L', T((*(b + g * .055), .0130), (*(c - g * .012), .0165, .0175), (*(c + h * .004), .0150)), .002, wide=sd, n=9); w.limb('Palp2L', T((*(c + h * .016), .0125), (*lerp(c, d, .35), .0180, .0170), (*lerp(c, d, .70), .0170, .0160), (*lerp(c, d, .93), .0110), (*d, .0040)), .002, wide=sd, n=16)
    _bag['palp'] = (p, w); out += both([bigger(x) for x in (shell('palp', p, .0028, k['chitin'], 380, 'PalpL', (a, b)), shell('palp', w, .0028, k['chitin'], 700, 'Palp2L', (b, d)), sleeve(k['skin'], 'PalpL', 'Palp2L', b, f, g, .0138 * w_, .022, wide=sd), sleeve(k['skin'], 'Skull', 'PalpL', a, f, f, .0150 * w_, .016, 7, wide=sd), sleeve(k['skin'], 'Palp2L', 'Palp2L', c, g, h, .0118 * w_, .018, 7, wide=sd), Piece('claw', *fang(d - h * .004, h + V(0, .2, -.2), .018, .0036, sides=5), k['claw'], 'Palp2L'))])
    r = (.0300, .0285, .0220, .0132, .0014); out += both([Piece('fang', *swept([(*(FA[0] + V(-.001, .014, .020)), .0245), *[(*x, y, y * 1.1) for x, y in zip(FA, r)]], 12, (1, 0, 0), 18), k['fang'], 'ClawL', dense=1.3), sleeve(k['skin'], 'ChelL', 'ClawL', FA[0] + V(0, .006, .008), CH[1] - CH[0], FA[1] - FA[0], .0290, .022, 7, 12, dense=1.1), shell('jaw', jawbone(), .0044, k['jaw'], 1000, 'ChelL', (CH[0], CH[1])), sleeve(k['skin'], 'Skull', 'ChelL', CH[0] + V(0, .022, 0), V(0, -1, -.2), V(0, -1, -.4), .058, .034, 7, 16)])
    for c, d, r in SEAT: out += both([Piece('eye', *orb(c, d, r, 14 if r > .012 else 10, 9 if r > .012 else 7), k['eye'], 'Skull', dense=1.6)])
    return out
def bellied(v):
    # What hangs lags: the low hind part of the sack swings on its own.
    v = np.asarray(v, float); u = S01((v[:, 1] - .32) / .55) * (.45 + .55 * S01((.80 - v[:, 2]) / .5)); return {'Abdomen': 1 - u, 'Belly': u}
def build(size=2048, fine=1., layout=True):
    k = MAT; ps = []; fr = facing(front(), SEAT); q = lambda v: (lambda u: {'Core': 1 - u, 'Skull': u})(S01((-.215 - v[:, 1]) / .13)); ps.append(Piece.of('shield', grid_of(fr, .0058 * fine, .8), k['shield'], 4600, q, web=True))
    ps.append(Piece.of('abdomen', grid_of(back(), .0095 * fine), k['belly'], 6500, bellied, web=True)); ps.append(Piece.of('scute', scutes(), k['scute'], 4200, bellied, web=False, least=.001))
    _bag['silk'] = silken(); g = grid_of(_bag['silk'], .0070 * fine, .7); ps.append(Piece.of('silk', g, k['silk'], 8400, bellied, web=False, least=.004)); _bag['fr'] = fr; L = dead_man() + eggs() + brood() + strings()
    for p in L: p.bone = bellied if p.name != 'bridge' else p.bone
    ps += L + bits()
    for l in SMALL:
        L = l.pieces(k['chitin'], k['skin'], .0032 * fine, .92); L.append(l.claws(k['claw'], 1.35)); L += l.spines(k['claw'], ((.30, .034), (.58, .038), (.86, .030)), ((.12, .028), (.48, .024)), .0050) if l.i < 2 else l.spines(k['claw'], ((.55, .030), (.90, .026)), ((.2, .024),), .0050)
        ps += both([bigger(x) for x in L])
    return Beast(NAME, B, ps, size, None, .014, 5) if layout else ps
def pelt():
    # Bristles: thick on shanks and jaws, a fringe round the shield, single long ones standing at the plates. The stretched skin is bare. Silk in sheets.
    r = np.random.default_rng(5); out = []; fr = front(); ab = back(); sk = _bag['silk'] if 'silk' in _bag else silken()
    rim = lambda P: np.hypot(P[:, 0] / .262, (P[:, 1] + .150) / .262); P, N = pelts.scatter(fr, ((-.30, -.42, .47), (.30, .14, .64)), 230, keep=lambda P, N: smooth(rim(P), .80, .96), apart=.018, seed=3); out.append(self_grow(fr, P, N, lambda P, N: P * (1, 1, 0) + (0, .15, 0), .048, .024, .5, 'leg', r, segs=2))
    P, N = pelts.scatter(fr, ((-.16, -.54, .55), (.16, -.20, .75)), 120, keep=lambda P, N: (N[:, 2] > .1) * 1., apart=.030, seed=4); out.append(self_grow(fr, P[:60], N[:60], lambda P, N: np.tile((0, -1., .3), (len(P), 1)), .060, .024, 1.2, 'long', r, segs=2, turn=1.4))
    P, N, D = [], [], []
    for a, y, x, l, t in lumps():
        p, A, n = frame(a, y, t); k = int(9 + 60 * x); th = r.uniform(0, 2 * pi, k); q = p + (A[0] * np.cos(th)[:, None] * x * 1.12 + A[1] * np.sin(th)[:, None] * l * 1.15) + n * .03; q, m = ab.on(q, 10); P.append(q); N.append(m); D.append(np.tile(A[1], (k, 1)) * .6 + (q - p) * 4)
    P, N, D = (np.concatenate(x) for x in (P, N, D)); out.append(self_grow(ab, P, N, lambda P, N: D, .066, .022, .75, 'long', r, segs=2, turn=1.2))
    for sg in (1, -1):
        jb = jawbone(); a, b = CH; n = 64; t = r.uniform(.05, .80, n); th = r.uniform(-1.2, 1.7, n); P, N = jb.on(a + (b - a) * t[:, None] + np.stack([.12 * np.sin(th), -.10 * np.cos(th), .09 * np.cos(th)], 1), 10); out.append(self_grow(jb, P, N, unit(b - a), .038, .017, .32, 'face', r, M(sg), segs=2, swirl=.4)); t = r.uniform(0, 1, 12); P, N = jb.on(b + np.stack([.030 - .055 * t, -.02 + 0 * t, .0 * t], 1), 9); out.append(self_grow(jb, P, N, V(-.1, -.1, -1), .040, .026, .6, 'brush', r, M(sg), segs=2))
        _p = _bag['palp']; q = [x / Z for x in PALP]
        for g, a, b, n, l in ((_p[0], q[0], q[1], 30, .026), (_p[1], q[1], q[2], 18, .024), (_p[1], q[2], q[3], 52, .028)): t = r.uniform(.1, .95, n); th = r.uniform(0, 2 * pi, n); d = unit(b - a); x = unit(np.cross(d, UP)); y = np.cross(x, d); P, N = g.on(a + (b - a) * t[:, None] + (x * np.cos(th)[:, None] + y * np.sin(th)[:, None]) * .04, 9); out.append(grown_(self_grow(g, P, N, d, l, .012, .6, 'leg', r, M(sg), segs=2)))
    for l in SMALL: out += [grown_(g) for g in l.coat(r, dense=1., long=.80)]
    out += sheets(ab, sk)
    H = pelts.fur_sheet(dict(leg=dict(n_=4, share=.7, n=16, thick=(3.0, 1.), tips=2, gather=.45, ragged=.55, body=.35, root='0e0a09', mid='271b15', tip='523f30'), face=dict(n_=2, share=.7, n=34, thick=(2.8, 1.), tips=3, gather=.3, ragged=.55, body=.5, root='3a2715', mid='6b4d2a', tip='a07f50'), long=dict(n_=2, share=.8, n=6, thick=(3.2, .9), tips=3, gather=.1, spread=.8, ragged=.5, wave=.015, root='0d0908', mid='1c1410', tip='56463a'), brush=dict(n_=1, share=.8, n=70, thick=(2.4, 1.2), tips=6, gather=.15, ragged=.2, root='17100c', mid='2a2422', tip='6a6058', back=.5), web=dict(kind='silk', n_=1, share=3.2, n=58, holes=2.0, col='8d8676', dust='3c362d', thick=.9, sheet=.10, rough=.75), rag=dict(kind='silk', n_=1, share=2.4, n=40, holes=2.6, col='8d8676', dust='3c362d', thick=.8, sheet=.04, rough=.75), drip=dict(n_=2, share=1.1, n=15, thick=(1.3, .7), tips=7, gather=.35, spread=.95, ragged=.85, wave=.09, vary=.5, roots=.02, root='4d473c', mid='5d574b', tip='6b6558', rough=.8)), (1024, 512))
    return out, feather(H, ('leg', 'long', 'face'))
def grown_(g, z=Z):
    for k in ('v', 'root'): g[k] = g[k] * np.asarray(z, g[k].dtype)
    return g
def sheets(ab, sk):
    # Grey sheets, spun one over another for years: from the felt to the plates, over the sacs, and in rags below, never the same on both sides.
    out = []; r = np.random.default_rng(12)
    def lay(a0, a1, y0, y1, rows, cols, up=.012, cell='web', bulge=.0, skew=0., over=True):
        P = np.zeros((rows, cols, 3)); q = []
        for i in range(rows):
            for j in range(cols): u, w = i / (rows - 1), j / (cols - 1); q.append(around(lerp(a0, a1, u) + skew * (w - .5), lerp(y0, y1, w) + .02 * sin(5 * u + 3 * w), 1.5 if over else 1.2))
        q = np.array(q); p, n = ab.on(q, 14); far = ((q - p) * n).sum(1)
        if over: p2, n2 = sk.on(q, 14); f2 = np.linalg.norm(q - p2, axis=1); k = (f2 < np.linalg.norm(q - p, axis=1)) & (np.abs(sk.at(p2)) < .004); p = np.where(k[:, None], p2, p); n = np.where(k[:, None], n2, n)
        u = np.repeat(np.linspace(0, 1, rows), cols); w = np.tile(np.linspace(0, 1, cols), rows); e = np.sin(pi * u) * np.sin(pi * w); P = (p + n * (up * (.25 + e) + bulge * e)[:, None]).reshape(rows, cols, 3)
        for _ in range(6): P[1:-1, 1:-1] = .4 * P[1:-1, 1:-1] + .15 * (P[:-2, 1:-1] + P[2:, 1:-1] + P[1:-1, :-2] + P[1:-1, 2:])
        out.append(pelts.web(P, cell))
    lay(.62, 2.25, .60, 1.13, 9, 8, .014); lay(.20, 1.45, .74, 1.12, 7, 6, .020, 'rag', skew=.2); lay(-.25, -1.75, .50, 1.12, 9, 8, .014); lay(-.10, -1.0, .36, .80, 6, 6, .018, 'rag', skew=-.3); lay(.5, -.7, .90, 1.15, 6, 5, .012, 'rag')
    def hang(a0, a1, y0, y1, fall, seed, cell='drip', cols=6, rows=5):
        P = np.zeros((rows, cols, 3))
        for j in range(cols):
            w = j / (cols - 1); p, n = spot(lerp(a0, a1, w), lerp(y0, y1, w), .004); f = fall * (.65 + .5 * sin(2.2 * w + seed))
            for i in range(rows): u = i / (rows - 1); P[i, j] = p - UP * f * u + n * (.05 * sin(pi * min(1, u * .8)) + .012 * sin(7 * w + seed + 3 * u)) * (1 if u else 0)
        P[:, :, 2] = np.maximum(P[:, :, 2], .035); out.append(pelts.web(P, cell))
    hang(1.95, 2.10, .52, .74, .20, .3); hang(2.05, 2.20, .80, 1.0, .25, 1.7); hang(1.75, 2.25, 1.00, 1.10, .27, 1.1); hang(-1.75, -1.9, .60, .80, .15, 2.0); hang(-1.5, -2.2, 1.08, 1.12, .20, .9); hang(-1.55, -1.70, .86, 1.0, .13, .2)
    return out
SOFT = [(('hair',), 'R', {})]
# ---- What it is made of --------------------------------------------------------------------------------------------------------------------
_h = dict(gloss=.46, wear=.6, k=1.6, band=(.16, .05, .89, .97), fuzz=.8, down='38291f', dust='78716a', dustful=.40)
_hard = horn('0d0a09', '221712', '7d5a34', .48, **_h)
OCHRE = mats.H3('94703f')
def jawm(m):
    # The one warm, light thing about her: jaws the colour of old brass where the bristles are short, nearly black along the outside and at the lip.
    o = horn('120b08', '30190f', 'a06a30', .0, .38, wear=.5, dustful=.1, k=1.6)(m); P, N = m['P'], m['N']; u = m['u']; n = fbm(P * 24, 3, 22); fz = smooth(.75 * -N[:, 1] + .75 * N[:, 2] + .25 * n, .10, .70) * smooth(u + .10 * n, .98, .70); hh, tn, ut = pelts.hairs(P, N, lambda A, B: np.tile((0., -.5, -1.), (len(A), 1)), long=.030, wide=.0030, thick=3., most=14, seed=8, swirl=.4); q = np.clip(fz * (.80 + .3 * (hh > 0)), 0, 1); o['col'] = mix(o['col'], OCHRE * np.clip((.60 + .18 * tn + .60 * ut) * (1 - .5 * smooth(fbm(P * 14, 3, 32), .0, .35) - .25 * smooth(u, .35, .8)), .3, 1.5)[:, None], q); o['H'] = o['H'] + .0008 * hh * fz; o['rough'] = np.clip(o['rough'] + .3 * fz, .2, .9); return o
def shieldm(m):
    o = horn('0d0a09', '231813', '65492f', .0, .44, wear=.7, dustful=.5, k=1.6, dust='78716a')(m); P = m['P']; f = P - (0, -.095, 0); a = np.arctan2(f[:, 0], -f[:, 1]); rad = np.hypot(f[:, 0], f[:, 1]); up = m['N'][:, 2]; edge = smooth(np.hypot(P[:, 0] / .262, (P[:, 1] + .150) / .262) + .05 * fbm(P * 18, 3, 5), .84, .96) * smooth(P[:, 2], .47, .50); c = mix(o['col'], mats.H3('86694a'), np.clip(edge * .45, 0, .6) * smooth(P[:, 1], -.36, -.24)); ray = smooth(np.abs(np.sin(a * 5.2)), .22, .05) * smooth(rad, .05, .10) * smooth(rad, .27, .20); c = mix(c, mats.H3('0a0706'), ray * .4 * (P[:, 1] > -.33)); hit = smooth(np.linalg.norm((P - (-.115, -.20, .665)) / (.075, .055, .06), axis=1) + .3 * fbm(P * 30, 3, 4), 1.1, .5); c = mix(c, mats.H3('6f5a45'), hit * .5); q = np.abs(P * (1, 0, 0)) + P * (0, 1, 1); n2 = fbm(P * 30, 3, 21); e = np.min([np.linalg.norm(q - c_, axis=1) / r for c_, _, r in SEAT], 0); rim_ = smooth(e + .25 * n2, 2.3, 1.45) * smooth(e, 1.05, 1.2); brow = smooth(-P[:, 1] + .02 * n2, .455, .505) * smooth(P[:, 2], .53, .56); hh, tn, ut = pelts.hairs(P, m['N'], lambda A, B: np.tile((0., -.6, -1.), (len(A), 1)), long=.024, wide=.0028, thick=3., most=14, seed=6, swirl=.5); w = np.clip(np.maximum(rim_, brow * .95) * (.75 + .35 * (hh > 0)), 0, 1); c = mix(c, OCHRE * np.clip((.62 + .16 * tn + .60 * ut) * (1 - .45 * smooth(fbm(P * 18, 3, 33), .0, .35)), .3, 1.5)[:, None], w); o['rough'] = np.clip(o['rough'] + .3 * w, .2, .95); o['H'] = o['H'] + .0008 * hh * w; o['col'] = c; o['rough'] = np.clip(o['rough'] + .2 * hit + .12 * edge, .2, .95); o['H'] = o['H'] + .0007 * fbm(P * 45, 3, 6) * (up > 0); return o
def bagm(m):
    # Skin drawn so thin over the eggs that they show: pale discs low down, dark branching vessels, shine where it is tightest; grey and thick at the folds.
    P, N = m['P'], m['N']; n, big = fbm(P * 22, 3, 2), fbm(P * 4.5, 3, 1); low = smooth(P[:, 2], .62, .34); tight = np.clip(.5 + big * .7 + .35 * low, 0, 1); c = mix(mats.H3('2e2621'), mats.H3('65554a'), np.clip(tight * .85 + n * .18, 0, 1)); heap = smooth(fbm(P * 5.5, 3, 41) + .10 * low, .06, .30); d = cells(P * 27 + .55 * fbm(P * 9, 2, 3)[:, None], 4)[0]; near = .5 + .5 * smooth(fbm(P * 16, 2, 43), -.25, .25); egg = smooth(d, .52, .18) * low * heap * near * smooth(P[:, 1], .26, .42); c = mix(c, mats.H3('8d7a5e'), egg * .60); c = mix(c, mats.H3('3a2a22'), smooth(np.abs(d - .54), .12, .0) * low * heap * .30)
    v = np.abs(fbm(P * (7, 4.4, 7) + .4 * fbm(P * 12, 3, 8)[:, None], 3, 5)); ves = smooth(v, .034, .008) * smooth(fbm(P * 3, 2, 9), -.25, .1); v2 = np.abs(fbm(P * (17, 11, 17), 3, 6)); ves = np.maximum(ves, smooth(v2, .030, .008) * .55 * (big > -.1)); c = mix(c, mats.H3('2c1c1c'), ves * .55); c = mix(c, mats.H3('241913'), np.clip(mats.pit(m, .1, .8) * .75 + mats.grime(m, .45, 9), 0, .9)); lay = smooth(N[:, 2], .3, .95) * smooth(fbm(P * 8, 4, 9), -.15, .35); c = mix(c, mats.H3('6d6357'), lay * .35); fine = np.abs(fbm(P * (60, 190, 60), 2, 4)); return dict(col=c, rough=np.clip(.60 - .10 * tight + .10 * n + .22 * lay + .2 * mats.pit(m), .28, .9), H=.0011 * egg + .0005 * ves + .0009 * fine * (1 - low * .5))
def scutem(m):
    o = horn('0f0a09', '261813', '7a5b42', .0, .40, wear=.45, dustful=.5, k=1.6)(m); P = m['P']; r = fbm(P * (20, 90, 20), 3, 4); o['H'] = o['H'] + .0008 * r; e = mats.edge(m, .05, .6); o['col'] = mix(o['col'], mats.H3('8f6d4c'), e * .14); return o
_way = [unit(V(*x)) for x in ((.2, 1, .5), (1, -.3, .6), (-.5, .4, 1), (.7, .9, -.4), (-1, .5, .1))]
def silkm(col='6f685b', dark='2b2620', paper='76654a'):
    # Thread over thread, every way at once; grey with dust, brown where something has soaked through. The sacs are of a tighter, yellower paper.
    col, dark, paper = mats.H3(col), mats.H3(dark), mats.H3(paper); C = np.array([c for c, _, _, _ in sacs()]); R = np.array([k for _, _, k, _ in sacs()])
    def f(m):
        P = m['P']; big = fbm(P * 7, 3, 1); wob = fbm(P * 9, 3, 11); th = np.zeros(len(P), np.float32)
        for i, (d, l, w) in enumerate((((.3, 1., .2), .11, .0024), ((1., -.2, .5), .07, .0016), ((-.4, .3, 1.), .05, .0013))): hh, tn, ut = pelts.hairs(P, m['N'], lambda A, B, d=d: np.tile(d, (len(A), 1)), long=l, wide=w, thick=1.5, most=12, seed=20 + i, swirl=2.2, patch=.10); q = (hh > 0) * np.clip(.62 + .5 * tn, 0, 1) * smooth(fbm(P * 9, 2, 30 + i), -.28, .15); th = np.maximum(th, q)
        sac = smooth((np.linalg.norm(P[:, None] - C[None], axis=2) / R[None]).min(1), 1.12, .92); base = mix(col, paper, sac * .8); c = mix(base, dark, np.clip(.30 + big * .7 + mats.pit(m, .0, .6) * .8 + mats.grime(m, .8, 12), 0, .93)); c = mix(c, mats.H3('4a3526'), smooth(fbm(P * 4.5, 3, 8), .10, .38) * .6); c = mix(c, mats.H3('9d9686'), th * .50); return dict(col=c, rough=np.clip(.74 - .14 * th + .1 * big - .10 * sac, .4, .95), H=.0011 * th + .0006 * fbm(P * 60, 2, 5))
    return f
def grimy(f):
    # Dust in every hollow, old silk drawn over it in strands: it has been carried about for a long time.
    def g(m):
        o = f(m); P = m['P']; n = fbm(P * 22, 3, 12); hh, tn, ut = pelts.hairs(P, m['N'], lambda A, B: np.tile((.4, 1., .2), (len(A), 1)), long=.060, wide=.0016, thick=.8, most=10, seed=14, swirl=1.4, patch=.08); o['col'] = mix(o['col'], mats.H3('2a211a'), np.clip(.30 + .9 * n + 1.2 * mats.grime(m, .6) + .4 * smooth(m['N'][:, 2], .2, -.6), 0, .8)); o['col'] = mix(o['col'], mats.H3('7d7668'), (hh > 0) * .55); o['H'] = o['H'] + .0008 * hh; o['rough'] = np.clip(o['rough'] + .1, .3, .95); return o
    return g
def eggm(m): P, N = m['P'], m['N']; n = fbm(P * 40, 3, 2); d = smooth(fbm(P * 24, 2, 5), .0, .25); return dict(col=mix(mix(mats.H3('b7a078'), mats.H3('7d6243'), np.clip(.4 + n, 0, 1)), mats.H3('33211a'), np.clip(d * .7 + mats.grime(m, .6), 0, .9)), rough=np.clip(.30 + .15 * n, .2, .7), H=.0003 * n)
def youngm(m): P = m['P']; n = fbm(P * 90, 3, 3); return dict(col=mix(mats.H3('8f7452'), mats.H3('2a1c14'), np.clip(.40 + n * 1.3 + mats.grime(m, .3), 0, 1)), rough=.5 + .1 * n, H=.0003 * n)
SEAT = seats(front())
_all = [(c * M(sg), d * M(sg), r) for c, d, r in SEAT for sg in (1, -1)]
MAT = dict(chitin=_hard, shield=shieldm, scute=scutem, skin=membrane('86623e', '37241a'), belly=bagm, fang=fangs(.19, .33), jaw=jawm, claw=fangs(-1, -.5, '120c0a'), eye=eyeshine(*zip(*_all), shine='8a7f58', back=.7), silk=silkm(), bone=grimy(mats.bone('7f715a', '2c221a', 1.6)), dried=horn('241a13', '4b382a', '7d654b', .0, .62, wear=.6, k=1.), egg=eggm, young=youngm)
def grown(d, k, r, t, **m):
    d = {**d, 'damage': k, 'reach': round(d['reach'] * r, 2), 'time': tuple(round(x * t, 3) for x in d['time']), 'radius': round(d['radius'] * 1.45, 2)}
    for q in ('advance', 'minimum'):
        if q in d: d[q] = round(d[q] * r, 2)
    return {**d, **m}
import spider as _young
S_ = _young.STRIKES
STRIKES = dict(Bite=grown(S_['Bite'], 19, 1.5, 1.3), Stab=grown(S_['Stab'], 16, 1.5, 1.25), Lash=grown(S_['Lash'], 19, 1.5, 1.2, armor=16), Flurry=grown(S_['Flurry'], 8, 1.5, 1.2), Slam=grown(S_['Slam'], 28, 1.5, 1.3, armor=34, stagger=1.6, push=2., blockable=False), Venom=grown(S_['Venom'], 14, 1.6, 1.15, armor=20, reach=3.1), Whirl=grown(S_['Whirl'], 17, 1.5, 1.4, armor=16),
    Brood=dict(socket='Abdomen', damage=10, reach=2.4, time=(.95, .80, .75), cooldown=11., radius=2., weight=.5, stagger=.5, push=1.6, blockable=False, armor=40, note='shakes the hatching brood off its back over everything around it'))
SPEED = 3.4
STAGE = dict(eye=V(-3.0, -4.0, 2.3), at=V(0, .05, .50), wide=3.7)
SHOTS = [((-3.1, -4.4, 2.3), (0, -.02, .48), 3.1), ((-6, -.01, 1.2), (0, -.02, .50), 2.9), ((0, -6, 1.5), (0, 0, .48), 2.8), ((1.0, -3.4, 1.5), (.02, -.46, .53), .95), ((3.2, 4.2, 2.8), (0, .05, .48), 3.0), ((2.2, 1.9, 1.7), (.30, .80, .56), 1.05)]
FRONT = .65
STAND = ('Guard', .3)
def rig():
    # Her stand: weight back over the brood, both forelegs up and open, jaws lifted. The sack hangs: when its root is raised its bottom stays behind.
    g = lambda *a: tuple(V(*a) * 1.5)
    st = {'Body': g(0, .035, .010), 'Core': (-13, 0, 0), 'Skull': (2, 0, 0), 'Abdomen': (9, 0, 0), 'ChelL': (-22, 4, 0), 'ChelR': (-22, -4, 0), 'Foot0L': g(.03, .13, .60), 'Foot0R': g(-.06, .06, .46), 'PalpL': (-16, 8, 0), 'PalpR': (-12, -8, 0)}
    def hang(c): c = dict(c); a, k = np.asarray(c.get('Abdomen', (0, 0, 0)), float), np.asarray(c.get('Core', (0, 0, 0)), float); c['Belly'] = V(-.55 * (a[0] + min(0, k[0]) * .6), -.35 * a[1], -.5 * a[2] - .6 * (k[2] if abs(k[2]) < 40 else 0)); return c
    dead = {'Body': (.07, .06, -.23), 'Core': (-3, 10, 116), 'Skull': (-8, 0, 10), 'Abdomen': (-4, 27, 8), **{f'curl{i}L': (1, .9, 0) for i in range(4)}, **{f'curl{i}R': (1, .2, 0) for i in range(4)}}
    return prowl(B, LEGS, STRIKES, SPEED, 1.5, .36, dead=dead, dying={'Body': {.40: g(0, .04, -.03), .56: g(.02, .05, -.03), .70: g(.04, .05, -.12)}, **{f'curl{i}R': {.22 + .05 * i: (0, 0, 0), .58 + .04 * i: (.7, .3, 0), .90 + .02 * i: (1, .2, 0)} for i in range(4)}, **{f'curl{i}L': {.16 + .03 * i: (0, 0, 0), .40: (.75, 1, 0), .62: (1, .9, 0)} for i in range(4)}}, st=st, walk=(.62, .085, 18, .66), run=(.54, .105, 24, .47), heavy=1.4, bob=.6, low=-.03, big=True, aside=(1.7, 1.5), fold=True, extra=hang, heft=.72,
        # Broken: the forelegs she stands with come down and lie; the sack is on the floor and spreads, the head hangs between the knees.
        broken=dict(drop=.115, nod=12., lean=11., tail=(-9, -7, 5), up_=None, fore=(.16, -.12), down=(.20, -.02), head=(8, 9, 5), jaws=(-30, -20), give=.17, slip=.12, sink=(.04, .0)))
