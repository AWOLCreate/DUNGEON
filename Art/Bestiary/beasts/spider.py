# The Grave Spider: a hunter, not a weaver. Long and low, the shield and the flat belly in one line, the forelegs longest and thickest and held out
# before it; two great eyes and six small, set in the shell, that give back a torch. On its back pale down in which people see a dead man's face.
# One leg has been lost and grown again: thinner, paler. It eats what the dungeon leaves.
from arachnid import *
NAME = 'Spider'; B = {}
def bone(k, at, up=None): B[k] = (V(*at), up)
#         hip                    knee                 end of the shank        tip              thick
LEGS = [Leg(0, (.108, -.208, .322), (.222, -.420, .545), (.432, -.735, .330), (.520, -.872, 0), 1.40, pat=.092),
        Leg(1, (.142, -.130, .318), (.362, -.262, .536), (.700, -.405, .310), (.848, -.470, 0), 1.16),
        Leg(2, (.142, -.045, .318), (.350, .002, .500), (.660, .078, .282), (.795, .112, 0), .90, pat=.080),
        Leg(3, (.110, .036, .322), (.272, .262, .560), (.505, .595, .335), (.612, .775, 0), 1.02, pat=.094, tar=.68)]
TIP = [l.f for l in LEGS]
bone('Rig', (0, 0, 0)); bone('Core', (0, -.02, .345), 'Rig'); bone('Abdomen', (0, .068, .350), 'Core'); bone('Skull', (0, -.19, .350), 'Core'); bone('Fang', (0, -.415, .215), 'Skull')
CH = [V(.038, -.318, .352), V(.046, -.392, .242)]; FA = [V(.050, -.402, .243), V(.054, -.420, .214), V(.047, -.420, .176), V(.033, -.404, .142), V(.020, -.384, .120)]
PALP = [V(.074, -.290, .318), V(.118, -.408, .398), V(.150, -.482, .352), V(.128, -.560, .238)]
for q, sg in (('L', 1), ('R', -1)):
    bone('Chel' + q, CH[0] * M(sg), 'Skull'); bone('Claw' + q, FA[0] * M(sg), 'Chel' + q); bone('Palp' + q, PALP[0] * M(sg), 'Skull'); bone('Palp2' + q, PALP[1] * M(sg), 'Palp' + q)
    for l in LEGS: l.bones(bone, q, sg)
#        towards the place on the head       size of the bead
EYE = [((.0165, -.40, .386), .0100), ((.0420, -.385, .380), .0078), ((.0240, -.36, .425), .0185), ((.0640, -.300, .440), .0160)]
LOOK = [V(.25, -1, .10), V(.75, -1, .05), V(.42, -1, .42), V(1, -.35, .72)]
def front():
    # The one hard piece in front: a broad shield with the head standing up out of it, a slit in the middle where the stomach's muscle holds, and
    # furrows from there to between the legs. Its edge overhangs the hips.
    s = Sculpt(.02); s.ball('Core', (0, -.082, .338), (.150, .152, .070), .02); s.ball('Core', (0, -.040, .372), (.094, .096, .034), .04)
    s.limb('Skull', [(0, -.120, .372, .082, .040), (0, -.200, .374, .083, .053), (0, -.275, .372, .078, .057), (0, -.322, .366, .068, .052)], .026, n=11)
    s.ball('Skull', (0, -.290, .398), (.060, .060, .030), .024); s.limb('Skull', [(.050, -.325, .345, .026), (0, -.342, .342, .028)], .016, sym=True)          # the brow, and the face below it
    rim = [V(.150 * sin(a), -.082 - .152 * cos(a), .322) for a in np.linspace(.62, pi - .35, 11)]; s.limb('Core', [(*p, .0125, .0085) for p in rim], .010, wide=UP, sym=True, n=24)
    s.under((0, 0, .300), (0, 0, -1), .012)
    # slit, furrows, the two grooves that part the head from the shield
    s.line([(0, -.062, .42), (0, -.040, .42), (0, -.016, .41)], .0085, .013, sym=False); f0 = V(0, -.042, .43)
    for a, l, w, d in ((.62, .150, .011, .0095), (1.18, .140, .0105, .0070), (1.72, .140, .0105, .0068), (2.28, .130, .0105, .0062)): e = V(sin(a), -cos(a), 0); s.line([x for x in s.on([f0 + e * r + V(0, 0, .03 - .5 * r * r) for r in (.026, .055, .09, l)])[0]], w, d, n=14)
    for a in (.90, 1.45, 2.0): e = V(sin(a), -cos(a), 0); s.line([f0 + e * r - UP * r * .3 for r in (.05, .10, .135)], .020, -.0034, n=10)       # muscle under the shell stands between them
    s.line([(.020, -.13, .44), (.034, -.20, .45), (.030, -.27, .45)], .008, .0030)
    return s
def seats(s):
    # Where each eye stands: on the shell, a third sunk in it.
    out = []
    for (p, r), d in zip(EYE, LOOK): a, n = s.on([p], 12); out.append((a[0] - n[0] * r * .30, unit(unit(d) * .6 + n[0] * .7), r))
    return out
def facing(s, E):
    for c, d, r in E:
        x = unit(np.cross(d, UP)); y = np.cross(x, d); s.ball(None, c, r * 1.05, .003, op=1, sym=True); s.limb('Skull', [(*(c + (x * cos(a) + y * sin(a)) * r * 1.08 + d * r * .18), r * (.24 + .10 * sin(a))) for a in np.linspace(0, 2 * pi, 13)], .0035, sym=True, n=24)
    s.limb('Skull', [(.012, -.352, .400, .007), (.050, -.345, .396, .0065)], .008, sym=True); return s
def jawbone():
    a, b = CH; f = unit(b - a); o = V(0, -1, 0); s = Sculpt(.008); s.limb('ChelL', [(*(a + V(0, .030, .002)), .026, .030), (*(a + V(.001, .002, .004)), .0335, .040), (*(lerp(a, b, .30) + V(.002, -.016, .004)), .0370, .0455), (*(lerp(a, b, .62) + V(.002, -.012, .0)), .0345, .0395), (*(lerp(a, b, .90) + V(.001, -.003, 0)), .0270, .0300), (*(b + f * .008), .0215, .0235)], .004, n=17)
    s.ball('ChelL', a + V(.014, -.028, .014), (.020, .016, .016), .010)                                                     # the boss it turns on
    s.limb(None, [(*(b + f * .016 + V(.006, -.012, 0)), .010), (*(b + f * .012 + V(-.012, .002, .004)), .010), (*(b + V(-.024, .010, .014)), .008)], .004, op=1)       # the furrow the fang folds into
    for z in (-1, 1): [s.ball('ChelL', b + V(-.006 - .0085 * j, -.004 + z * .0125 + .005 * j, -.002 + .006 * j), (.0036, .0036, .0060), .0025) for j in range(3)]
    s.line([lerp(a, b, .15) + V(-.010, -.06, .01), lerp(a, b, .85) + V(-.006, -.05, 0)], .010, -.0022, sym=False); return s
AB = [(.072, .352, .030, .026), (.110, .358, .082, .060), (.180, .366, .128, .092), (.290, .368, .158, .108), (.410, .362, .163, .108), (.520, .352, .132, .088), (.605, .342, .078, .056), (.640, .338, .040, .032)]   # y, z, half width, half height
_a = np.array(AB)
def girth(y): return np.interp(y, _a[:, 0], _a[:, 2]), np.interp(y, _a[:, 0], _a[:, 3]), np.interp(y, _a[:, 0], _a[:, 1])
def around(a, y, k=1.35): w, h, z = girth(y); return V(sin(a) * w * k, y, z + cos(a) * h * k)
def back():
    s = Sculpt(.03); s.limb('Abdomen', [(0, y, z, w, h) for y, z, w, h in AB], .01, n=30); s.ball('Abdomen', (0, .33, .330), (.120, .20, .085), .05); s.under((0, .30, .462), (0, -.03, 1), .05)      # flat above
    g = lambda a, y: s.on([around(a, y)])[0][0]
    # A low keel over the heart, the four pairs of dents where muscle ties back to belly, and folds down the flanks, deeper where it is starved.
    s.limb('Abdomen', [(*(g(0, y) - UP * r * .75), r * 1.7, r) for y, r in ((.12, .010), (.20, .016), (.32, .014), (.42, .006))], .022)
    for y, a, r in ((.205, .52, .0085), (.290, .50, .0105), (.375, .46, .0085), (.450, .42, .0065)): s.ball(None, g(a, y), (r, r * 1.25, r * .7), .009, op=1, sym=True)
    for y, d in ((.15, .0060), (.215, .0070), (.285, .0060), (.36, .0055), (.435, .0060), (.505, .0065), (.56, .006)): s.line([g(.95, y - .010), g(1.30, y + .006), g(1.70, y + .010), g(2.05, y)], .012, d, n=16)
    for y in (.545, .580, .610): s.line([g(a, y - .02 * abs(a)) for a in (-1.1, -.5, 0, .5, 1.1)], .009, .0042, sym=False)
    for a in (-.9, -.45, 0, .45, .9): s.line([g(a, .085), g(a * .9, .125)], .010, .0050, sym=False)
    # Below: the furrow, the lids of its lungs, and the vents before the spinnerets.
    u = lambda x, y: s.on([V(x, y, .20)])[0][0]; s.line([u(-.10, .200), u(-.05, .215), u(0, .218), u(.05, .215), u(.10, .200)], .008, .0070, sym=False)
    s.limb('Abdomen', [(*(u(.045, .150) + UP * .010), .030, .012), (*(u(.052, .195) + UP * .010), .034, .012)], .006, sym=True); s.line([u(.02, .205), u(.052, .208), u(.085, .196)], .005, .006)
    s.line([u(.03, .25), u(.045, .36), u(.03, .50)], .010, .0040); s.ball('Abdomen', (0, .655, .345), (.022, .016, .015), .008); return s
def pale(P):
    # The mark: 0 dark, 1 pale. A lance down the heart, two dark pits beside it, and bars behind that close up toward the spinnerets.
    y = P[:, 1]; w, h, z = girth(y); X = np.abs(P[:, 0]) / np.maximum(w, .02); n = fbm(P * 30, 3, 3) * .10; top = smooth(P[:, 2] - z, .30 * .1, .75 * .1); t = (y - .075) / .57
    field = smooth(X + n + .10 * np.sin(t * 34) * (t > .5), .66, .52) * smooth(t, .10, .20) * smooth(t, .60, .52); lance = smooth(X / .15 + np.abs(t - .27) / .24 + n * 2, 1.05, .85); pits = smooth(np.hypot((X - .36) / .19, (t - .40) / .085) + n * 1.5, 1.05, .82); mid = smooth(X + n, .05, .02) * smooth(t, .38, .50)
    bars = np.zeros(len(P))
    for t0, x1 in ((.60, .55), (.685, .50), (.765, .44), (.84, .36), (.90, .26)): bars = np.maximum(bars, smooth(np.abs(t - t0 + .10 * X + n * .25), .026, .014) * smooth(X + n, x1, x1 - .10))
    return np.clip(np.maximum(field * (1 - lance * .95) * (1 - pits), bars) * (1 - mid * .9), 0, 1) * top
def bits():
    # Spinnerets, waist, the underside of the front, the feelers, fangs and eyes.
    out = []; k = MAT
    for x, y, z, r, l, dz in ((.020, .648, .330, .0125, .046, -.18), (.011, .652, .352, .0095, .034, .10)): p = V(x, y, z); d = unit(V(.22, 1, dz)); g = Sculpt(.002).limb('Abdomen', [(*(p - d * .012), r * 1.05), (*(p + d * l * .42), r * 1.02), (*(p + d * l * .52), r * .82), (*(p + d * l * .60), r * .88), (*(p + d * l * .93), r * .62), (*(p + d * l), r * .30)], .001, n=20); out += both([shell('spinneret', g, .0020, k['chitin'], 200, 'Abdomen', (p, p + d * l))])
    q = [(0, .036, .348, .030, .022), (0, .052, .352, .021, .017), (0, .068, .354, .0185, .016), (0, .084, .356, .024, .021), (0, .100, .358, .040, .032)]; out.append(Piece('waist', *swept(q, 14, (1, 0, 0), 13), k['skin'], share('Core', 'Abdomen', (0, .068, .354), (0, 1, 0), .022)))
    s = Sculpt(.008); s.limb('Core', [(0, -.225, .296, .030, .012), (0, -.165, .288, .062, .015), (0, -.085, .284, .074, .016), (0, -.005, .288, .056, .014), (0, .040, .298, .018, .010)], .006, n=17); [s.line([V(x * .075, y, .27), V(x * .055, y + .004, .268)], .008, .004, sym=True) for x, y in ((1, -.17), (1, -.085), (1, 0.))]; out.append(shell('breast', s, .0034, k['chitin'], 420, 'Core', (V(0, -.22, .29), V(0, .04, .29)))); s = Sculpt(.01).ball('Core', (0, -.085, .310), (.120, .140, .022)); out.append(Piece.of('under', s.field(.006), k['skin'], 420, 'Core', web=False))
    # lip and the biting edges of the feelers' hips, which close the mouth from below
    s = Sculpt(.004).limb('Skull', [(0, -.236, .298, .018, .012), (0, -.272, .300, .013, .010)], .003); s.limb('Skull', [(.060, -.262, .308, .024, .018), (.036, -.300, .304, .020, .014), (.024, -.322, .300, .012, .010)], .003, sym=True, n=9); out.append(shell('mouth', s, .0032, k['chitin'], 420, 'Skull', (V(0, -.23, .3), V(0, -.32, .3))))
    a, b, c, d = PALP; f = unit(b - a); g = unit(c - b); h = unit(d - c); sd = unit(np.cross(f * (1, 1, 0), UP)); p = Sculpt(.003); p.limb('PalpL', [(*(a - f * .012), .0165), (*(a + f * .010), .0180), (*(a + f * .020), .0140), (*lerp(a, b, .35), .0180, .0205), (*lerp(a, b, .75), .0160, .0180), (*(b - f * .004), .0170, .0185)], .002, wide=sd, n=16); w = Sculpt(.003).limb('Palp2L', [(*(b + g * .004), .0135), (*(b + g * .020), .0155, .0170), (*(b + g * .042), .0145, .0155)], .002, wide=sd, n=9); w.limb('Palp2L', [(*(b + g * .055), .0130), (*(c - g * .012), .0160, .0170), (*(c + h * .004), .0145)], .002, wide=sd, n=9); w.limb('Palp2L', [(*(c + h * .016), .0125), (*lerp(c, d, .35), .0175, .0165), (*lerp(c, d, .70), .0165, .0155), (*lerp(c, d, .93), .0105), (*d, .0040)], .002, wide=sd, n=16)
    global _palp; _palp = (p, w); out += both([shell('palp', p, .0026, k['chitin'], 330, 'PalpL', (a, b)), shell('palp', w, .0026, k['chitin'], 600, 'Palp2L', (b, d)), sleeve(k['skin'], 'PalpL', 'Palp2L', b, f, g, .0138, .022, wide=sd), sleeve(k['skin'], 'Skull', 'PalpL', a, f, f, .0150, .016, 7, wide=sd), sleeve(k['skin'], 'Palp2L', 'Palp2L', c, g, h, .0118, .018, 7, wide=sd), Piece('claw', *fang(d - h * .004, h + V(0, .2, -.2), .016, .0032, sides=5), k['fang'], 'Palp2L')])
    r = (.0150, .0140, .0108, .0070, .0009); out += both([Piece('fang', *swept([(*(FA[0] + V(-.002, .006, .008)), .0135), *[(*x, y * 1.02, y) for x, y in zip(FA, r)]], 12, (0, 1, 0), 18), k['fang'], 'ClawL', dense=1.3), sleeve(k['skin'], 'ChelL', 'ClawL', FA[0] + V(-.001, .004, .004), CH[1] - CH[0], FA[1] - FA[0], .0150, .012, 7, 10, dense=1.1), shell('jaw', jawbone(), .0026, k['chitin'], 820, 'ChelL', (CH[0], CH[1])), sleeve(k['skin'], 'Skull', 'ChelL', CH[0] + V(0, .012, 0), V(0, -1, -.2), V(0, -1, -.4), .032, .020, 7, 14)])
    for c, d, r in SEAT: out += both([Piece('eye', *orb(c, d, r, 16 if r > .012 else 10, 10 if r > .012 else 7), k['eye'], 'Skull', dense=1.6)])
    return out
def build(size=2048, fine=1., layout=True):
    ps = []; fr = facing(front(), SEAT); k = MAT; q = lambda v: (lambda u: {'Core': 1 - u, 'Skull': u})(S01((-.150 - v[:, 1]) / .09)); p = Piece.of('shield', grid_of(fr, .0036 * fine, .8), k['shield'], 3900, q, web=True); ps.append(p); ab = back(); p = Piece.of('abdomen', grid_of(ab, .0048 * fine), k['belly'], 3300, 'Abdomen', web=True); ps.append(p); ps += bits()
    for l in LEGS:
        L = l.pieces(k['chitin'], k['skin'], .0030 * fine, .92); L.append(l.claws(k['claw'], 1.15)); L += l.spines(k['claw']) if l.i < 2 else l.spines(k['claw'], ((.45, .036), (.90, .028)), ((.10, .028), (.5, .024)))
        ps += L
        for x in L:
            y = flip(x)
            if l.i == 1 and y.name in ('tibia', 'meta', 'tarsus', 'patella'): y.mat = k['regrown']; y = thinner(y, l, .80)         # lost once, and grown again from the knee down
            ps.append(y)
    return Beast(NAME, B, ps, size, None, .01, 5) if layout else ps
def thinner(p, l, z):
    m = M(-1); a, b, c = l.k * m, l.t * m, l.f * m; o, e = (a, b) if p.name in ('tibia', 'patella') else (b, c); d = unit(e - o)
    for k in ('v', 'hv'): x = getattr(p, k); t = ((x - o) @ d)[:, None] * d + o; setattr(p, k, (t + (x - t) * z).astype(np.float32))
    return p
def pelt():
    # Hair where a hunting spider has it: short and close on the belly, a fringe round the shield and on the brow, longer and looser on thighs and
    # shanks, brushes under the feet and at the fangs' edge. The furrows, the face and the tops of the knees are bare.
    r = np.random.default_rng(5); out = []; ab = back(); fr = front(); away = lambda P, N: np.stack([.25 * np.sign(P[:, 0]) * np.abs(P[:, 0]) / .15, np.ones(len(P)), -.25 * np.ones(len(P))], 1)
    P, N = pelts.scatter(ab, ((-.18, .050, .22), (.18, .66, .50)), 1150, keep=lambda P, N: np.where(N[:, 2] > -.3, 1., .35), apart=.0130, seed=2); long = .038 + .016 * smooth(np.abs(N[:, 0]), .5, .95) + .012 * smooth(P[:, 1], .45, .62); m = pale(P + V(0, 1, -.15) * long[:, None] * .55) > .45
    for c, k in (('down', ~m), ('pale', m)): out.append(self_grow(ab, P[k], N[k], away, long[k], .024, .30, c, r, segs=2))
    i = r.permutation(len(P))[:150]; out.append(self_grow(ab, P[i], N[i], away, .060, .020, .95, 'long', r, segs=3, turn=1.2))
    rim = lambda P: np.hypot(P[:, 0] / .150, (P[:, 1] + .082) / .152); P, N = pelts.scatter(fr, ((-.18, -.25, .31), (.18, .09, .42)), 240, keep=lambda P, N: smooth(rim(P), .78, .95), apart=.011, seed=3); out.append(self_grow(fr, P, N, lambda P, N: P * (1, 1, 0) + (0, .10, 0), .026, .013, .5, 'leg', r, segs=2)); P, N = pelts.scatter(fr, ((-.10, -.34, .36), (.10, .04, .46)), 130, keep=lambda P, N: (N[:, 2] > .35) * 1., apart=.016, seed=4); i = r.permutation(len(P))[:46]; out.append(self_grow(fr, P[i], N[i], lambda P, N: np.tile((0, -1., .3), (len(P), 1)), .046, .016, 1.3, 'long', r, segs=3, turn=1.4))
    for sg in (1, -1):
        jb = jawbone(); a, b = CH; t = r.uniform(.12, .95, 56); th = r.uniform(-1.9, 1.9, 56); P, N = jb.on(a + (b - a) * t[:, None] + np.stack([.06 * np.sin(th), -.06 * np.cos(th), 0 * t], 1), 9); out.append(self_grow(jb, P, N, unit(b - a), .028, .012, .5, 'leg', r, M(sg), segs=2)); t = r.uniform(0, 1, 9); P, N = jb.on(b + V(-.02, -.002, .008) + np.stack([-.012 * t, .024 * t - .01, .02 * t], 1), 9); out.append(self_grow(jb, P, N, V(-.6, 0, -1), .024, .015, .7, 'brush', r, M(sg), segs=2))
        for g, a, b, n, l in ((_palp[0], PALP[0], PALP[1], 28, .026), (_palp[1], PALP[1], PALP[2], 16, .024), (_palp[1], PALP[2], PALP[3], 56, .026)): t = r.uniform(.1, .95, n); th = r.uniform(0, 2 * pi, n); d = unit(b - a); x = unit(np.cross(d, UP)); y = np.cross(x, d); P, N = g.on(a + (b - a) * t[:, None] + (x * np.cos(th)[:, None] + y * np.sin(th)[:, None]) * .04, 9); out.append(self_grow(g, P, N, d, l, .010, .55, 'leg', r, M(sg), segs=2))
    for l in LEGS: out += l.coat(r, dense=.92)
    H = pelts.fur_sheet(dict(down=dict(n_=2, share=1.6, n=80, thick=(2.6, 1.), tips=5, gather=.35, ragged=.45, root='120d0b', mid='2f2119', tip='5b4330', back=.45), pale=dict(n_=2, share=1.5, n=80, thick=(2.6, 1.), tips=5, gather=.35, ragged=.45, root='3a2d20', mid='6f5e46', tip='a4926f', back=.45), leg=dict(n_=4, share=.7, n=17, thick=(2.6, .9), tips=3, gather=.3, ragged=.55, root='140e0b', mid='33241a', tip='725538'), long=dict(n_=2, share=1., n=7, thick=(3.2, .9), tips=3, gather=.1, spread=.8, ragged=.5, wave=.015, root='0d0908', mid='22170f', tip='8a6a48'), brush=dict(n_=1, share=1., n=70, thick=(2.4, 1.2), tips=6, gather=.15, ragged=.2, root='17100c', mid='2a2422', tip='6a6058', back=.5)), (1024, 512))
    return out, feather(H, ('down', 'pale', 'leg', 'long'))
SOFT = [(('hair',), 'R', {})]
_hard = horn('130e0c', '33231a', '7a5b40', .65, .47, wear=.7)
def shieldm(m):
    o = horn('120d0b', '302119', '7a5538', .0, .45, wear=.6, dustful=.25)(m); P = m['P']; f = P - (0, -.042, 0); a = np.arctan2(f[:, 0], -f[:, 1]); rad = np.hypot(f[:, 0], f[:, 1]); mid = smooth(np.abs(P[:, 0]) + .006 * fbm(P * 40, 3, 2), .022, .008) * smooth(P[:, 1] + .02 * fbm(P * 30, 2, 9), -.27, -.17) * (m['N'][:, 2] > .3); edge = smooth(np.hypot(P[:, 0] / .150, (P[:, 1] + .082) / .152) + .05 * fbm(P * 30, 3, 5), .82, .93) * (P[:, 1] > -.17) * smooth(P[:, 2], .312, .325); c = mix(o['col'], mats.H3('a48f6c'), np.clip(mid * .16 + edge * .30, 0, .5)); ray = smooth(np.abs(np.sin(a * 5.6)), .22, .05) * smooth(rad, .03, .06) * smooth(rad, .16, .12); c = mix(c, mats.H3('0c0807'), ray * .45 * (P[:, 1] > -.22)); scar = smooth(np.abs((P[:, 0] + .062) * .8 + (P[:, 1] + .09) * .55 + .003 * fbm(P * 60, 3, 8)), .0030, .0006) * smooth(np.hypot(P[:, 0] + .062, P[:, 1] + .09), .055, .040) * (m['N'][:, 2] > .2); o['col'] = mix(c, mats.H3('8d7a5e'), scar * .7); o['H'] = o['H'] - .0022 * scar; o['rough'] = np.clip(o['rough'] + .25 * scar + .2 * mid, .2, .95); return o
def bellym(m):
    # Skin, not shell: soft, dull, dark, taking its pattern from the down that grows on it.
    P, N = m['P'], m['N']; n, big = fbm(P * 40, 3, 2), fbm(P * 8, 3, 1); q = pale(P); fine = fbm(P * (420, 120, 420), 2, 4); c = mix(mats.H3('1c1410'), mats.H3('4a3425'), np.clip(.42 + big * .8 + n * .3 - .2 * N[:, 2], 0, 1)); c = mix(c, mats.H3('7d6b4f'), np.clip(q * (.75 + .5 * n), 0, .85)); und = smooth(N[:, 2], -.2, -.75); c = mix(c, mats.H3('6b5342'), und * .6); c = mix(c, mats.H3('0e0a08'), np.clip(mats.pit(m, .1, .8) * .7 + mats.grime(m, .35), 0, .9)); return dict(col=c * (1 + .18 * fine)[:, None], rough=np.clip(.72 + .1 * n + .1 * fine, .4, .95), H=.0003 * fine + .0002 * n)
SEAT = seats(front())
_all = [(c * M(sg), d * M(sg), r) for c, d, r in SEAT for sg in (1, -1)]
MAT = dict(chitin=_hard, shield=shieldm, regrown=horn('3a2a1e', '6d5036', 'b48a5a', .5, .48, wear=.3), skin=membrane('a98a6c', '553a2d'), belly=bellym, fang=fangs(.12, .20), claw=fangs(-1, -.5, '120c0a'), eye=eyeshine(*zip(*_all), shine='9a9460'))
STRIKES = dict(
    Bite=dict(socket='Fang', damage=10, reach=1.2, time=(.34, .16, .42), cooldown=.7, advance=.25, radius=.26, weight=1.4, stagger=.35, push=.4, note='rocks back, then both fangs down'),
    Stab=dict(socket='Foot0R', damage=8, reach=1.6, time=(.38, .16, .40), cooldown=.8, advance=.1, radius=.22, weight=1.3, stagger=.3, push=.5, note='one foreleg like a spear'),
    Lash=dict(socket='Fang', damage=11, minimum=1.3, reach=2.8, time=(.50, .20, .55), cooldown=2., advance=1.8, radius=.30, weight=1.1, stagger=.6, push=.8, note='the pounce'),
    Flurry=dict(socket='Foot0L', damage=5, reach=1.6, time=(.42, .60, .55), cooldown=2.4, advance=.2, radius=.28, weight=.9, stagger=.25, push=.3, note='four stabs, right and left'),
    Slam=dict(socket='Foot0L', damage=15, reach=1.6, time=(.74, .14, .62), cooldown=4., radius=.45, weight=.7, stagger=1., push=1.2, armor=10, note='rears to its full height and drops on both forelegs'),
    Venom=dict(socket='Fang', damage=7, minimum=1.2, reach=2.1, time=(.70, .36, .56), cooldown=6., radius=1.2, weight=.6, stagger=.2, push=.2, blockable=False, note='spits, sweeping left to right'),
    Whirl=dict(socket='Foot3L', damage=9, reach=1.6, time=(.34, .34, .46), cooldown=2., radius=.30, weight=1.2, stagger=.5, push=.8, flank=True, note='spins on whoever is behind it'))
SPEED = 4.6
STAGE = dict(eye=V(-2.0, -2.6, 1.7), at=V(0, 0, .30), wide=2.6)
SHOTS = [((-2.0, -3, 1.7), (0, -.03, .28), 2.05), ((-4, -.01, .9), (0, -.03, .30), 2.05), ((0, -4, 1.1), (0, 0, .28), 2.0), ((.9, -2.3, 1.15), (.02, -.27, .35), .56), ((2.0, 3, 2.2), (0, 0, .30), 2.05), ((.55, -.30, 3), (.10, -.02, .4), .80)]
FRONT = .42
def rig():
    # It dies on its back and its legs close over it.
    dead = {'Body': (.04, .05, -.205), 'Core': (-7, 14, 163), 'Skull': (-8, 0, 6), 'Abdomen': (-10, 6, -4)}
    return prowl(B, LEGS, STRIKES, SPEED, 1., .40, dead=dead)
