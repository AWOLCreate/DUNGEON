# The Grave Brute: a hill-ogre walled up under a churchyard so long that the churchyard grew into it. Slate for hide, headstones through its
# back and shoulders, ram's horns, coffin boards and grave-chain for a girdle; embers where the eyes were. 2.65 m to the hump, 2.9 over the horns.
import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'forge'))
from parts import *
import mats
NAME = 'Brute'; B = {}
def bone(k, at, up=None): B[k] = (V(*at), up)
def pair(k, at, up):
    for q, sg in (('R', -1), ('L', 1)): B[k + q] = (V(*at) * (sg, 1, 1), up + q if up + q in B else up)
J = lambda k: B[k][0]
bone('Rig', (0, 0, 0)); bone('Hip', (0, .06, 1.07), 'Rig'); bone('Chest', (0, .08, 1.45), 'Hip'); bone('Neck', (0, -.14, 2.05), 'Chest'); bone('Head', (0, -.34, 2.14), 'Neck'); bone('Jaw', (0, -.36, 2.06), 'Head'); bone('HornTip', (0, -.78, 2.30), 'Head')
pair('Arm', (.60, .02, 2.02), 'Chest'); pair('Elbow', (.80, .06, 1.44), 'Arm'); pair('Palm', (.80, -.30, 1.00), 'Elbow'); pair('Thigh', (.24, .05, 1.09), 'Hip'); pair('Shin', (.36, -.09, .62), 'Thigh'); pair('Foot', (.40, .08, .20), 'Shin'); pair('Toe', (.44, -.20, .06), 'Foot')
H = Hand(J('PalmL'), (-.03, -.34, -.94), (0, -1, .22), 2.75, 4, (64, 78, 52), spread=.10, side=-1, thick=1.18, thumb=(78, 55))
if H.p[0] > 0: H = Hand(J('PalmL'), (-.03, -.34, -.94), (0, -1, .22), 2.75, 4, (64, 78, 52), spread=.10, side=1, thick=1.18, thumb=(78, 55))
_b = H.w + H.d * .062 + H.a * .092 + H.p * .02; _t = _b + H.d * .10 + H.a * .035 + H.p * .055; _u = _t + H.d * .075 - H.a * .025 + H.p * .040; H.thumb = [_b, _t, _u, _u + H.d * .012 - H.a * .080 + H.p * .006]
for i in range(4): pair(f'K{i}', (0, 0, 0), 'Palm')
for q, sg in (('R', -1), ('L', 1)):
    for i in range(4): B.pop(f'K{i}{q}'); B[f'Knuckle{q}{i}'] = (H.fingers[i][0] * (sg, 1, 1), 'Palm' + q)
    B['Thumb' + q] = (H.thumb[0] * (sg, 1, 1), 'Palm' + q)
bone('ClothF', (0, -.30, 1.02), 'Hip'); bone('ClothB', (0, .36, 1.04), 'Hip'); pair('Board', (.44, .02, 1.05), 'Hip')
# Where the churchyard came through: place, up, face, half width, height, half thickness, kind, bone.
STONES = (((.02, .32, 2.04), (.10, .42, 1), (0, 1, 0), .200, .44, .040, 'round', 'Chest'), ((-.27, .30, 2.08), (-.42, .50, 1), (-.2, 1, 0), .135, .33, .036, 'point', 'Chest'), ((.30, .32, 2.00), (.42, .62, 1), (.3, 1, 0), .150, .25, .036, 'round', 'Chest'), ((.05, .42, 1.76), (.05, 1.0, .70), (0, .6, -1), .150, .20, .036, 'point', 'Chest'),  ((-.68, .06, 2.16), (-.42, .10, 1), (-1, .25, 0), .165, .27, .040, 'round', 'ArmR'), ((-.80, -.06, 2.03), (-1, -.10, .75), (-.7, .0, -1), .130, .17, .034, 'point', 'ArmR'), ((.70, .06, 2.14), (.36, .06, 1), (.2, 1, 0), .115, .27, .038, 'cross', 'ArmL'), ((.80, .02, 1.98), (1, .05, .55), (.6, .0, -1), .150, .15, .036, 'round', 'ArmL'))
def lips(s):
    # The hide heaved up round every stone as it broke the surface: a swollen rim, torn open in cracks that run away from the corners.
    for i, (at, up, face, w, h, t, top, b) in enumerate(STONES):
        u = unit(up); n = unit(V(*face) - u * (V(*face) @ u)); x = np.cross(u, n); c = V(*at); r = np.random.default_rng(40 + i)
        for a in np.linspace(0, 2 * pi, 11)[:-1]: q = c + x * cos(a) * (w + .012) + n * sin(a) * (t + .026); g, m = s.on([q + u * .06]); s.ball(b, g[0] - m[0] * .012, V(.052, .052, .044) * r.uniform(.75, 1.25), .028)
        for a in np.linspace(0, 2 * pi, 8)[:-1] + r.uniform(0, .5):
            d = x * cos(a) + n * sin(a); q = c + x * cos(a) * (w + .015) + n * sin(a) * (t + .030); k = r.uniform(.10, .19); g, _ = s.on([q + u * .05, q + d * k * .5 + np.cross(d, u) * r.uniform(-.03, .03), q + d * k + np.cross(d, u) * r.uniform(-.05, .05)]); s.line(list(g), .011, .017, sym=False)
    return s
def body():
    s = Sculpt(.06)
    # Trunk: a barrel on a narrow, sunken belly, the hump higher than the head.
    s.limb('Hip', [(0, .05, .92, .27, .20), (0, .06, 1.08, .33, .25), (0, .05, 1.24, .32, .25)], .09); s.limb('Chest', [(0, .05, 1.26, .32, .25), (0, .05, 1.45, .37, .29), (0, .06, 1.70, .47, .34), (0, .08, 1.94, .50, .34), (0, .08, 2.12, .38, .27)], .10); s.ball('Chest', (0, .17, 2.14), (.42, .30, .26), .12)
    s.muscle('Chest', (.07, -.24, 1.78), (.52, -.10, 1.96), .20, .13, wide=(0, 0, 1), k=.035, at=.42, ends=.45, bow=(0, -.06, -.03)); s.muscle('Chest', (.10, .34, 1.40), (.46, .16, 1.98), .19, .11, wide=(1, 0, 0), k=.05, bow=(.03, .05, 0)); s.muscle('Chest', (.10, .20, 2.34), (.56, .06, 2.16), .15, .15, k=.06, ends=.6)
    for i in range(3): s.ball('Chest' if i < 2 else 'Hip', (.105 - .008 * i, -.235 + .020 * i, 1.53 - .135 * i), (.125, .070, .078), .055, sym=True)
    for i in range(4): s.muscle('Chest', (.24, -.20 + .02 * i, 1.60 - .085 * i), (.40, -.02 + .03 * i, 1.66 - .085 * i), .042, .040, k=.022, at=.4)
    s.ball('Hip', (0, -.13, 1.16), (.27, .16, .17), .08); s.muscle('Hip', (.05, .24, 1.08), (.20, .14, .92), .16, .14, k=.05, ends=.6); s.muscle('Chest', (.06, .33, 1.30), (.10, .36, 2.0), .085, .07, k=.03)
    # Arms: longer than the legs, a boulder at the shoulder and another below the elbow.
    a, e, p = J('ArmL'), J('ElbowL'), J('PalmL'); s.limb('ArmL', [(*(a - (.10, 0, -.02)), .22), (*a, .225), (*lerp(a, e, .5), .150), (*e, .125)], .07, sym=True); s.ball('ArmL', a + (.06, 0, .03), (.215, .250, .235), .06, sym=True); s.muscle('ArmL', a + (.12, -.05, .06), lerp(a, e, .62) + (.07, .0, 0), .15, .13, wide=(0, 1, 0), k=.03, bow=(.05, 0, 0)); s.muscle('ArmL', a + (-.02, -.13, -.08), e + (-.02, -.10, .02), .115, .115, k=.025, at=.52, bow=(0, -.05, 0)); s.muscle('ArmL', a + (.02, .14, -.04), e + (.02, .08, .04), .13, .11, k=.03, at=.42, bow=(.02, .06, 0)); s.ball('ElbowL', e + (.01, .09, .0), (.085, .085, .095), .04, sym=True)
    s.limb('ElbowL', [(*e, .125), (*lerp(e, p, .32), .165, .155), (*lerp(e, p, .75), .130, .115), (*p, .105, .090)], .05, wide=(0, 1, 0), sym=True); s.muscle('ElbowL', e + (.09, -.02, .08), lerp(e, p, .85) + (.05, 0, .02), .125, .10, wide=(0, 1, -1), k=.028, at=.35, bow=(.055, 0, 0)); s.muscle('ElbowL', e + (-.05, -.06, .02), lerp(e, p, .9) + (-.04, -.03, .02), .105, .09, k=.028, at=.36, bow=(-.03, -.04, 0)); s.muscle('ElbowL', e + (.02, .08, .02), lerp(e, p, .9) + (.02, .06, 0), .08, .08, k=.025, at=.35)
    # A fist that is a hand first: a flat back with cords to each knuckle, four fingers that part, a thumb laid across them.
    h = H; W = lambda d, a, p: h.w + h.d * d + h.a * a + h.p * p; s.limb('PalmL', [(*W(-.03, 0, 0), .112, .094), (*W(.07, 0, .004), .118, .072), (*W(.165, 0, .006), .124, .052)], .035, wide=h.a, sym=True); s.ball('PalmL', W(.075, .085, .035), (.058, .058, .062), .03, sym=True); s.ball('PalmL', W(.085, -.085, .030), (.045, .05, .06), .03, sym=True)
    for i, k in enumerate(h.fingers):
        r = .0275 * (1., 1.06, 1.0, .88)[i]; s.limb('PalmL', [(*W(.0, (1.5 - i) * .040, -.062), .012), (*(k[0] - h.d * .035 - h.p * .026), .016)], .018, sym=True); s.limb(f'KnuckleL{i}', [(*(k[0] - h.d * .055), r * .95), (*(k[0] - h.d * .004 - h.p * .008), r * 1.36), (*lerp(k[0], k[1], .5), r * 1.02), (*k[1], r * 1.18), (*lerp(k[1], k[2], .5), r * .96), (*k[2], r * 1.06), (*k[3], r * .84)], .007, wide=h.a, sym=True, n=21)
    for i in range(3): k0, k1 = h.fingers[i], h.fingers[i + 1]; s.limb(None, [(*(lerp(k0[0], k1[0], .5) - h.d * .022 - h.p * .040), .003, .010), (*(lerp(k0[0], k1[0], .5) + h.d * .030 - h.p * .022), .006, .022), (*(lerp(k0[1], k1[1], .5) + h.d * .008), .0065, .026), (*(lerp(k0[2], k1[2], .5) + h.p * .004), .0065, .022)], .007, op=1, wide=h.a, sym=True)
    q = h.thumb; r = .036; s.limb('ThumbL', [(*q[0], r * 1.35), (*q[1], r * 1.22), (*lerp(q[1], q[2], .5), r * 1.0), (*q[2], r * 1.20), (*q[3], r * .80)], .010, wide=h.a, sym=True)
    # Legs: short, bowed, columns more than limbs.
    t, n, f = J('ThighL'), J('ShinL'), J('FootL'); s.limb('ThighL', [(*t, .215, .225), (*lerp(t, n, .5), .185, .195), (*n, .135, .140)], .08, sym=True); s.muscle('ThighL', t + (.02, -.12, -.02), n + (0, -.06, .06), .145, .12, k=.03, at=.45, bow=(.01, -.05, 0)); s.muscle('ThighL', t + (.12, -.02, .04), n + (.05, -.01, .05), .13, .10, wide=(0, 1, 0), k=.03, bow=(.045, 0, 0)); s.muscle('ThighL', t + (-.03, .13, -.05), n + (0, .09, -.03), .13, .12, k=.03, bow=(0, .05, 0)); s.ball('ShinL', n + (.0, -.085, .01), (.090, .075, .095), .035, sym=True)
    s.limb('ShinL', [(*n, .145, .150), (*lerp(n, f, .35), .155, .170), (*lerp(n, f, .8), .130, .135), (*f, .140, .145)], .05, sym=True); s.muscle('ShinL', n + (.03, .08, .0), lerp(n, f, .8) + (.02, .06, 0), .115, .10, k=.028, at=.35, bow=(.015, .05, 0)); s.limb('ShinL', [(*(n + (.0, -.11, -.06)), .032), (*(lerp(n, f, .5) + (.0, -.125, 0)), .030), (*(f + (.01, -.10, .03)), .035)], .035, sym=True)
    fw = unit((.13, -1, 0)); r_ = V(-fw[1], fw[0], 0); o = V(f[0], f[1], 0); s.limb('FootL', [(*(o - fw * .06 + (0, 0, .10)), .135, .10), (*(o + fw * .08 + (0, 0, .12)), .150, .12), (*(o + fw * .24 + (0, 0, .085)), .185, .085)], .05, wide=(1, 0, 0), sym=True); s.ball('FootL', o - fw * .09 + (0, 0, .07), (.12, .12, .07), .04, sym=True)
    for i, u in enumerate((-1, 0, 1)): c = o + r_ * u * .118; s.limb('ToeL', [(*(c + fw * .22 + (0, 0, .085)), .066, .070), (*(c + fw * (.345 - .03 * abs(u)) + (0, 0, .080)), .070, .070), (*(c * 1 + r_ * u * .02 + fw * (.44 - .04 * abs(u)) + (0, 0, .050)), .058, .048)], .018, wide=r_, sym=True)
    # Head: slung low before the hump. A brow like a lintel, a flat broken nose, the underjaw thrust out past it all.
    s.limb('Neck', [(0, .02, 2.12, .26, .24), (0, -.16, 2.12, .23, .21), (0, -.30, 2.14, .19, .19)], .08); s.ball('Head', (0, -.40, 2.22), (.175, .205, .165), .05); s.limb('Head', [(.165, -.46, 2.225, .045, .055), (.085, -.575, 2.235, .055, .060), (0, -.590, 2.225, .045, .05)], .03, n=11, sym=True, wide=(0, 1, 0)); s.limb('Head', [(0, -.40, 2.38, .05, .03), (0, -.52, 2.32, .05, .03), (0, -.58, 2.25, .04, .03)], .03)
    s.limb('Head', [(0, -.56, 2.20, .038, .04), (0, -.62, 2.135, .050, .042), (0, -.625, 2.105, .058, .032)], .022); s.ball('Head', (.044, -.612, 2.100), (.026, .032, .023), .014, sym=True); s.limb('Head', [(.155, -.42, 2.16, .05, .045), (.130, -.535, 2.130, .048, .042), (.070, -.590, 2.085, .04, .035)], .03, sym=True, wide=(0, 0, 1)); s.ball('Head', (0, -.52, 2.075), (.110, .095, .045), .03)
    s.ball(None, (.086, -.590, 2.175), (.046, .040, .031), .016, sym=True, op=1); s.ball(None, (.026, -.652, 2.094), (.012, .02, .010), .006, sym=True, op=1); s.limb(None, [(.13, -.47, 2.035, .012), (.07, -.60, 2.040, .014), (0, -.66, 2.042, .014)], .012, op=1, sym=True, n=11); s.ball(None, (0, -.50, 2.035), (.085, .115, .022), .015, op=1)
    s.limb('Jaw', [(.150, -.34, 2.06, .050, .075), (.150, -.47, 1.985, .052, .062), (.095, -.605, 1.975, .055, .058), (0, -.655, 1.975, .060, .056)], .03, sym=True, wide=(0, 1, 0), n=15); s.ball('Jaw', (0, -.50, 1.975), (.12, .13, .045), .03); s.ball('Jaw', (0, -.668, 1.950), (.062, .045, .045), .025); s.muscle('Jaw', (.150, -.36, 2.16), (.155, -.45, 1.995), .06, .035, wide=(0, 1, 0), k=.02)
    for x0, x1 in (((.05, -.20, 2.33), (.13, -.42, 2.34)),): s.muscle('Neck', x0, x1, .07, .06, k=.04)
    lips(s)
    for p in ([(.03, -.60, 2.28), (.10, -.585, 2.29), (.17, -.50, 2.275)], [(.055, -.63, 2.15), (.10, -.60, 2.105), (.135, -.53, 2.06)], [(.02, -.55, 2.335), (.10, -.52, 2.335), (.15, -.44, 2.32)]): s.line(p, .012, .009)
    return s
def split(g, bd):
    # The hide has set: broken along its grain into slabs, deep over the back and arms, hardly at all at the face and the joints.
    near = abs(g.g) < .05; P = g.points()[near]; d = V(1.0, 1.0, .72); w = fbm(P * 3.2, 2, 2)[:, None] * .55; a, b = cells(P * 4.2 * d + w, 3); calm = np.ones(len(P))
    for c, r0, r1 in ((V(0, -.52, 2.13), .20, .38), (V(0, -.25, 1.45), .10, .50), (J('ElbowL') + (0, -.1, .0), .04, .20), (J('ElbowR') + (0, -.1, .0), .04, .20), (J('ShinL') + (0, .1, .0), .04, .20), (J('ShinR') + (0, .1, .0), .04, .20), (J('PalmL') + (0, -.1, -.2), .15, .38), (J('PalmR') + (0, -.1, -.2), .15, .38)): calm *= np.maximum(.10, smooth(np.linalg.norm(P - c, axis=1), r0, r1))
    g.g[near] += (.019 * smooth(b - a, .16, .0) - .012 * (.5 - np.clip(a, 0, .8))) * calm; return g
def headstone(at, up, face, w, h, t, top='round', seed=0, mat='grave', b='Chest', lean=0.):
    # A slab set in the hide: kerbed face, a cut border, a cross or lines of a name nobody can read, a corner gone.
    r = np.random.default_rng(seed); u = unit(up); n = unit(np.asarray(face, float) - u * (np.asarray(face, float) @ u)); x = np.cross(u, n); c = np.asarray(at, float); A = (x, n, u); s = Sculpt(.01).box(b, c + u * h * .5, (w, t, h * .5), .012, axes=A)
    if top == 'round': s.limb(b, [(*(c + u * h * .98 - n * t * .96), w * .985, w * .985), (*(c + u * h * .98 + n * t * .96), w * .985, w * .985)], .004, wide=x); s.under(c + n * t, n, .008, 2); s.under(c - n * t, -n, .008, 2)
    if top == 'cross': s.box(b, c + u * h * 1.22, (w * .30, t, h * .36), .010, axes=A); s.box(b, c + u * h * 1.26, (w * .92, t, h * .115), .010, axes=A); s.limb(None, [(*(c + u * h * 1.26 + x * w * .92 - n), .09), (*(c + u * h * 1.26 + x * w * .92 + n), .09)], .01, op=1)
    if top == 'point': s.box(b, c + u * h * .99, (w * .70, t, w * .70), .01, axes=(unit(x + u), n, unit(u - x)))
    for sg in (1, -1):
        f = lambda a, z: c + x * a * w + u * z * h + n * sg * t
        ln = lambda pts, wd, dp: s.line([f(*p) for p in pts], wd, dp, sym=False)
        if top != 'cross': ln([(-.80, .02), (-.80, .97)], .012, .010); ln([(.80, .02), (.80, .97)], .012, .010); ln([(-.80, .97), (0, .97 + .74 * w / h if top == 'round' else 1.5), (.80, .97)], .012, .010)
        if top == 'round': ln([(0, .62), (0, 1.22)], .020, .013); ln([(-.34, 1.02), (.34, 1.02)], .020, .013)
        for i in range(3): e = r.uniform(.25, .62); ln([(-e, .50 - .13 * i), (e * r.uniform(.6, 1), .50 - .13 * i)], .009, .008)
    k = c + u * h * r.uniform(.9, 1.2) + x * w * r.choice([-1, 1]) * .95; s.ball(None, k, (.08, .12, .08), .01, op=1); s.limb(None, [(*(c + x * w * 1.1 + u * h * .5 + n * t * 1.2), .005), (*(c + x * w * .2 + u * h * .62 + n * t * 1.25), .006), (*(c - x * w * .5 + u * h * .52 + n * t * 1.2), .003)], .004, op=1); g = s.field(.0075); near = abs(g.g) < .03; P = g.points()[near]; g.g[near] += .004 * smooth(fbm(P * 7, 3, seed), .15, .5) + .0015 * fbm(P * 22, 3, seed); return g
def chain(pts, r=.013, L=.050, w=.024, side=(1, 0, 0)):
    n = max(2, int(np.linalg.norm(np.diff(np.asarray(pts), axis=0), axis=1).sum() / (L * 1.28))); c = curve(pts, n + 1); out = []
    for i, (a, b) in enumerate(zip(c, c[1:])): d = unit(b - a); o = np.cross(d, side); o = unit(o) if i % 2 else unit(np.cross(d, unit(o))); m = (a + b) / 2; out.append(swept([(*(m + d * L * cos(x) + o * w * sin(x)), r * .72) for x in np.linspace(0, 2 * pi, 10)[:-1]], 6, np.cross(d, o), closed=True))
    return joined(*out)
def _mix(d): return lambda v: {k: np.full(len(v), x) for k, x in d.items()}
def _girt(v):
    # The belt gives where a thigh comes up under it.
    t = .45 * smooth(-v[:, 1], .02, .24) * smooth(np.abs(v[:, 0]), .10, .24) * smooth(v[:, 2], 1.17, 1.02); return {'Hip': 1 - t, 'ThighL': t * (v[:, 0] > 0), 'ThighR': t * (v[:, 0] <= 0)}
def gear(bd):
    out = []; add = lambda n, m, mat, b, **k: out.append(Piece(n, *m, MAT[mat], b, **k))
    # The churchyard: what stands out of its back and shoulders.
    for i, (at, up, face, w, h, t, top, b) in enumerate(STONES): out.append(Piece.of('stone' + str(i), headstone(V(*at) - unit(up) * h * .30, up, face, w, h * 1.22, t, top, i), MAT['grave'], 1100, b, dense=.8))
    # Horns: a full turn, ribbed, one broken short.
    for q, sg in (('L', 1), ('R', -1)):
        P = [(.120, -.36, 2.325, .078), (.225, -.33, 2.42, .078), (.345, -.27, 2.42, .072), (.405, -.25, 2.32, .063), (.400, -.32, 2.21, .053), (.355, -.43, 2.16, .043), (.330, -.54, 2.195, .031), (.340, -.625, 2.265, .018), (.350, -.665, 2.325, .004)]; P = P if q == 'L' else P[:6] + [(.345, -.47, 2.165, .036)]
        c = curve(P, 74 if q == 'L' else 54); l = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(c[:, :3], axis=0), axis=1))]); c[:, 3] *= 1 + .075 * np.abs(np.sin(l * 62)) ** .6 - .03; m = swept([(x * sg, y, z, w, w * .86) for x, y, z, w in c], 14, (0, 1, 0)); add('horn', m, 'horn', 'Head', dense=1.1)
        for (x, y, z), d, L, w in (((.098, -.640, 2.005), (.30, -.42, 1), .175 if q == 'L' else .13, .030), ((.050, -.672, 2.010), (.05, -.3, 1), .055, .017), ((.122, -.575, 2.010), (.1, -.1, 1), .050, .016)): add('tusk', fang((x * sg, y, z), (d[0] * sg, d[1], d[2]), L, w, (-.10 * sg, .22, 0), 10), 'ivory', 'Jaw')
        for x, y in ((.030, -.618), (.075, -.598)): add('tooth', fang((x * sg, y, 2.062), (0, -.15, -1), .042, .016, sides=7), 'ivory', 'Head')
        add('eye', orb((sg * .086, -.560, 2.176), (0, -1, 0), .0195, 12, 8), 'ember', 'Head')
        h = H
        for i, m in H.nails(.011, .0068, 6, .15)[:-1]: add('nail', (m[0] * (sg, 1, 1), m[1]), 'horn', f'Knuckle{q}{i}')
        f = J('FootL'); fw = unit((.13, -1, 0)); r_ = V(-fw[1], fw[0], 0); o = V(f[0], f[1], 0)
        for u in (-1, 0, 1): c = o + r_ * u * .138 + fw * (.470 - .04 * abs(u)) + V(0, 0, .060); m = fang(c, fw + V(0, 0, -.35), .085, .042, (0, 0, -.12), 8, r_, .6); add('claw', (m[0] * (sg, 1, 1), m[1]), 'horn', 'Toe' + q)
    # Girdle: two thick straps, a lych-gate ring for a clasp, chain, and coffin boards hung for tassets.
    lp = lambda z, a, b, t=0.: [(a * sin(x), .05 - b * cos(x), z + t * sin(x)) for x in np.linspace(0, 2 * pi, 17)]
    for z, w in ((1.125, .058), (1.015, .045)): m, p, d, T = strap(bd, lp(z, .5, .45, .02), w, .018, .030, 72, True); add('girdle', m, 'leather', _girt); [add('boss', stud(p[i] + d[i] * .002, d[i], .020, .016, 9), 'iron', _girt) for i in range(5, 70, 6)]; mid = (p[0], d[0])
    c0 = V(0, -.375, 1.085); g, nn = bd.on([V(0, -.6, 1.085)]); c0 = g[0] + nn[0] * .055; k_ = Sculpt(.01).ring('Hip', c0, .095, .020, (0, -1, .1)); k_.limb('Hip', [(*(c0 + (0, .005, .10)), .020), (*(c0 - (0, -.005, .10)), .020)], .012); k_.limb('Hip', [(*(c0 + (.10, .005, .0)), .020), (*(c0 - (.10, -.005, .0)), .020)], .012); k_.ball('Hip', c0 - (0, .012, 0), (.042, .024, .042), .012); out.append(Piece.of('clasp', k_.field(.0055), MAT['iron'], 900, 'Hip'))
    for sg in (1, -1): s0 = c0 + V(sg * .10, -.01, 0); add('chain', chain([s0, V(sg * .26, -.37, .93), V(sg * .42, -.22, .95), V(sg * .47, -.02, 1.03)], .015, .042, .024), 'iron', _girt)
    hp = Sculpt(.06).limb('Hip', [(0, .05, .92, .27, .20), (0, .06, 1.08, .33, .25), (0, .05, 1.24, .32, .25)], .09); hp.ball('Hip', (0, -.13, 1.16), (.27, .16, .17), .08)
    for q, sg in (('L', 1), ('R', -1)):
        for i, (a, L, w) in enumerate(((.62, .40, .062), (1.02, .48, .066), (1.45, .43, .064), (1.9, .37, .060))):
            if q == 'R' and i == 2: L *= .55
            n = V(sg * sin(a), -cos(a), 0); g, nn = bd.on([V(0, .05, 1.0) + n * .6]); t = np.cross((0, 0, 1), n); c = g[0] * (1, 1, 0) + n * .040 + V(0, 0, 1.03); dn = unit(V(0, 0, -1) + n * .13); s = Sculpt(.006).box('Board' + q, c + dn * L * .5, (w, .013, L * .5), .004, axes=(t, unit(n - dn * (n @ dn)), dn)); rr = np.random.default_rng(i + (q == 'R') * 9)
            for j in range(4): s.limb(None, [(*(c + dn * (L * rr.uniform(.93, 1.02)) + t * w * (j - 1.5) * .6 - n * .1), rr.uniform(.008, .022)), (*(c + dn * L * 1.0 + t * w * (j - 1.5) * .6 + n * .1), rr.uniform(.008, .022))], .003, op=1)
            out.append(Piece.of('board', s.field(.0055), MAT['wood'], 260, 'Board' + q))
            for x in (-.55, .55): m, *_ = strap(hp, [c + t * w * x + n * .02 + V(0, 0, .15), c + t * w * x + n * .012 + V(0, 0, .02), c + t * w * x + n * .008 + dn * .10], .020, .006, .034, 12); add('hanger', m, 'leather', lambda v, q=q: (lambda k: {'Hip': k, 'Board' + q: 1 - k})(smooth(v[:, 2], 1.02, 1.07)))
            for z in (.05, .15): add('band', orient(swept([(*(c + dn * z + t * w * x + n * (.016 if abs(x) < 1 else .004)), .015, .004) for x in (-1.06, -.9, 0, .9, 1.06)], 6, dn, 7)), 'iron', 'Board' + q) if z < .1 or i % 2 == 0 else None
            for x in (-.6, .6): add('nail', stud(c + dn * .05 + t * w * x + n * .020, n, .010, .008, 7), 'iron', 'Board' + q)
    add('hideF', rag([(-.17, -.345, 1.02), (0, -.375, 1.02), (.17, -.345, 1.02)], (0, -.03, -1), .3, .56, 14, 11, .012, .40, 3, 2.2, .030), 'pelt', _hang('ClothF', 1.0, .84)); add('hideB', rag([(.26, .33, 1.05), (0, .39, 1.05), (-.26, .33, 1.05)], (0, .08, -1), .4, .62, 14, 13, .012, .40, 6, 2.6, .034, (0, 1, 0)), 'pelt', _hang('ClothB', 1.02, .86))
    # Right forearm: wound in grave-chain. Left: a manacle with its links torn out of a wall.
    e, p = J('ElbowR'), J('PalmR'); d = unit(p - e); u = unit(np.cross(d, (1, 0, 0))); v = np.cross(d, u); pts = [e + d * (.13 + .30 * t) + (u * cos(t * 6 * pi) + v * sin(t * 6 * pi)) * .3 for t in np.linspace(0, 1, 40)]; g, nn = _drop(bd, pts, e, d); add('wound', chain(g + nn * .012, .016, .044, .026, d), 'iron', 'ElbowR')
    e, p = J('ElbowL'), J('PalmL'); d = unit(p - e); u = unit(np.cross(d, (1, 0, 0))); v = np.cross(d, u); c = lerp(e, p, .80); cuff = Sculpt(.01).limb('ElbowL', [(*(c - d * .055), .20), (*(c + d * .055), .20)], .01); cuff.under(c - d * .055, -d, .006, 2); cuff.under(c + d * .055, d, .006, 2); out.append(Piece.of('manacle', plate(bd, cuff, .012, .026, .0075, .010, .018), MAT['iron'], 700, 'ElbowL')); g, nn = _drop(bd, [c + v * .4 * (1 if v[1] > 0 else -1)], c, d); s0 = g[0] + nn[0] * .05; add('eyelet', orient(swept([(*(s0 + nn[0] * .028 * cos(a) + d * .028 * sin(a)), .010) for a in np.linspace(0, 2 * pi, 11)[:-1]], 6, np.cross(nn[0], d), closed=True)), 'iron', 'ElbowL'); add('links', chain([s0 + nn[0] * .03, s0 + nn[0] * .06 - V(0, 0, .13), s0 + nn[0] * .055 - V(0, 0, .30)], .015, .044, .026), 'iron', _hang2('ElbowL'))
    return out
def _hang2(b): return b
def _drop(bd, pts, e, d):
    # Points brought straight in towards a limb's middle line until they touch it.
    P = np.array(pts, float); ax = e + ((P - e) @ d)[:, None] * d; o = P - ax; o /= np.linalg.norm(o, axis=1, keepdims=True); lo, hi = np.zeros(len(P)), np.full(len(P), .45)
    for _ in range(18): m = (lo + hi) / 2; i = bd.at(ax + o * m[:, None]) < 0; lo = np.where(i, m, lo); hi = np.where(i, hi, m)
    return ax + o * lo[:, None], o
def _hang(b, top, low, up='Hip'): return lambda v: {up: smooth(v[:, 2], low, top), b: 1 - smooth(v[:, 2], low, top)}
def ember(m, cr):
    P = m['P']; q = smooth(np.linalg.norm(P - V(0, -.44, 2.04), axis=1), .13, .05); return srgb('ff6a1c')[None] * np.ones((len(P), 1)), q * np.clip(.35 + fbm(P * 45, 4, 2) * 1.5, .02, 1)
MAT = dict(hide=mats.stone('5b6068', '24272c', '9aa0a4', 2.2, .75, ember, None), grave=mats.stone('86837a', '3c3b38', 'b9b4a6', 1.4, .9, None, '4c5a2c', .4), horn=mats.bone('84694a', '2a1d13', 1.3, 2.5), ivory=mats.bone('c9b98c', '5a4024', .8, 1.6), leather=mats.leather('38281c', '120c08', '7a5f45', 2.6), iron=mats.metal('5e5b57', .85, .3, '1f1c1a', '6b3517', 1.4, None, 2.2), wood=mats.wood('4b3a2a', '18100b', (0, 0, 1), '8c775a', 2.2), pelt=mats.leather('4a3a2c', '17110c', '7d6a54', 4.), ember=mats.plain('ff7a22', .4, 0, 'ff6a18', 3.2))
def build(size=2048, fine=.0085, layout=True):
    bd = body(); ps = [Piece.of('hide', split(bd.field(fine), bd), MAT['hide'], 24000, bd)] + gear(bd); return Beast(NAME, B, ps, size, bd, .035, 5) if layout else ps
from biped import *
STRIKES = dict(
    Crush=dict(socket='KnuckleR1', damage=25, reach=2.05, time=(.746, .16, .65), cooldown=1.2, advance=.2, radius=.32, weight=1.2, stagger=1.2, push=1.6, clash=2.6),
    Backhand=dict(socket='KnuckleL1', damage=25, reach=2.05, time=(.65, .26, .573), cooldown=1.2, advance=.15, radius=.34, weight=1.1, stagger=1.2, push=2.2, clash=2.4),
    Hook=dict(socket='KnuckleL1', damage=22, reach=1.95, time=(.58, .22, .55), cooldown=1.6, advance=.2, radius=.34, weight=1., stagger=1.1, push=1.8, clash=2.2),
    Smash=dict(socket='KnuckleR1', damage=40, reach=1.95, time=(1.253, .14, .90), cooldown=5., advance=.2, radius=.7, weight=.8, stagger=2., push=2.4, blockable=False, armor=34, note='both fists into the floor'),
    Drive=dict(socket='KnuckleR1', damage=32, minimum=1.4, reach=2.7, time=(.79, .22, .72), cooldown=3., advance=.75, radius=.34, weight=1., stagger=1.5, push=3., clash=2.8, note='the whole weight behind one straight arm'),
    Gore=dict(socket='HornTip', damage=28, minimum=1.8, reach=3.8, time=(.82, .34, .80), cooldown=6., advance=2.2, radius=.5, weight=.8, stagger=1.6, push=3.6, armor=30, note='lowers the horns and runs, then tosses'),
    Stomp=dict(socket='ToeL', damage=18, reach=1.7, time=(.72, .12, .62), cooldown=4., radius=1.1, weight=.7, stagger=1.4, push=1.2, blockable=False, armor=26, note='answers whoever stays under its arms'),
    Sweep=dict(socket='KnuckleR1', damage=24, reach=1.85, time=(.60, .44, .70), cooldown=3., radius=.36, weight=1.1, stagger=1.2, push=2.4, flank=True, armor=20))
def rig():
    k = 2.0; m = lambda *a: tuple(V(*a)); add_ = lambda a, b: tuple(np.asarray(a, float) + np.asarray(b, float)); sp = [('ClothF', (0, -.38, .5), 90, 7, 0, .7), ('ClothB', (0, .46, .5), 80, 7, 0, .7), ('BoardL', (.55, 0, .6), 120, 7, 0, .7), ('BoardR', (-.55, 0, .6), 120, 7, 0, .7)]
    gd = {'HandR': m(.06, -.26, .26), 'HandR.turn': (-34, 14, 0), 'HandL': m(-.02, -.36, .32), 'HandL.turn': (-44, -14, 0), 'Hip': (6, -10, 0), 'Chest': (8, -6, 0), 'Neck': (-2, 6, 0), 'Head': (-8, 10, 0)}; idle = {'HandR': m(.0, .02, -.02), 'HandR.turn': (0, 0, 0), 'Chest': (5, 0, 0), 'Head': (-3, 0, 0)}
    b = Biped(B, STRIKES, 2.2, k, .055, 2, .9, springs=sp, guard=gd, idle=idle, arms=k, legs=k, heavy=1.7, step=.10, wide=.03, floor=.15, dead={'Body': m(.10, -.40, -.50), 'Hip': (76, 4, 6), 'Chest': (6, 6, 4), 'Head': (-24, 34, 8), 'HandR': m(.02, -.36, 1.10), 'HandR.turn': (-80, 0, 0), 'HandL': m(.12, -.10, .95), 'FootL': m(.04, .70, .25), 'FootR': m(-.06, .86, .26), 'HandL.turn': (-80, 0, 0)}).common()
    st = b.st; B0 = V(*st['Body']); at = lambda *a: tuple(B0 + V(*a)); C = b.C
    def go(n, K, **q): C(n, b.T(n)[3], K, **q)
    a, q, e, L = b.T('Crush'); w = a * .66
    go('Crush', {'Body': {w: at(-.04, .10, .05), a + q * .6: at(.03, -.22, -.12), e + .16: at(.03, -.22, -.15)}, 'Hip': {w: (-4, -26, 0), a + q * .6: (16, 14, 0), e + .16: (18, 16, 0)}, 'Chest': {w: (-16, -26, -6), a + q * .6: (26, 20, 4), e + .16: (29, 22, 4)}, 'Neck': {w: (4, 14, 0), e: (-8, -10, 0)}, 'Head': {w: (2, 26, 0), a + q * .6: (-22, -14, 0), e + .16: (-24, -14, 0)}, 'Jaw': {w: (14, 0, 0), a: (26, 0, 0), e + .3: (4, 0, 0)}, 'HandR': {w * .5: m(-.12, .16, .60), w: m(-.05, .30, 1.12), a - .06: m(.05, .02, 1.20), a + q * .5: m(.40, -.72, .55), e: m(.44, -.66, .02), e + .18: m(.42, -.62, -.04)}, 'HandR.turn': {w: (-112, 0, 0), a - .06: (-104, 0, 0), a + q * .5: (-66, 0, 0), e: (-14, 0, 0), e + .18: (-10, 0, 0)}, 'HandL': {w: m(-.10, -.52, .50), e: m(.12, .12, .22)}, **b.stepin(a, .20)})
    a, q, e, L = b.T('Backhand'); w = a * .66
    go('Backhand', {'Body': {w: at(-.05, .06, -.05), a + q * .5: at(.03, -.18, -.08), e + .08: at(.06, -.18, -.08)}, 'Hip': {w: (6, -34, 0), a + q * .5: (8, 4, 0), e + .08: (6, 26, 0)}, 'Chest': {w: (12, -44, -4), a + q * .5: (12, 0, 0), e + .08: (6, 40, 6)}, 'Neck': {w: (0, 20, 0), e: (0, -16, 0)}, 'Head': {w: (-8, 40, 0), a + q * .5: (-8, 4, 0), e + .08: (-6, -30, 0)}, 'Jaw': {a: (24, 0, 0), e + .2: (4, 0, 0)}, 'HandL': {w: m(-.92, -.36, .46), a - .04: m(-.88, -.44, .46), a + q * .4: m(-.42, -.80, .40), a + q * .8: m(.10, -.74, .38), e + .08: m(.34, -.30, .38), e + .22: m(.26, -.14, .34)}, 'HandL.turn': {w: (-50, -96, 0), a + q * .4: (-72, -30, 0), a + q * .8: (-70, 20, 0), e + .08: (-56, 60, 0)}, 'HandR': {w: m(-.08, .16, .26), e: m(.10, .10, .24)}, **b.stepin(a, .16)})
    a, q, e, L = b.T('Hook'); w = a * .66
    go('Hook', {'Body': {w: at(.05, .06, -.04), a + q * .5: at(-.02, -.18, -.08), e + .08: at(-.05, -.18, -.09)}, 'Hip': {w: (4, 28, 0), a + q * .5: (8, -10, 0), e + .08: (8, -26, 0)}, 'Chest': {w: (4, 38, 6), a + q * .5: (14, -8, 0), e + .08: (14, -40, -5)}, 'Head': {w: (-6, -36, 0), a + q * .5: (-10, 6, 0), e + .08: (-10, 34, 0)}, 'Jaw': {a: (22, 0, 0), e + .2: (4, 0, 0)}, 'HandL': {w: m(.26, .34, .56), a - .04: m(.30, .12, .58), a + q * .4: m(.02, -.76, .52), a + q * .8: m(-.44, -.88, .46), e + .08: m(-.80, -.60, .40)}, 'HandL.turn': {w: (-60, 70, 0), a + q * .4: (-80, -10, 0), e + .08: (-70, -80, 0)}, 'HandR': {w: m(.20, -.40, .44), e: m(-.08, .10, .30)}, **b.stepin(a, .18, 'R')})
    a, q, e, L = b.T('Smash'); w = a * .72; hands = lambda g: {w * .4: m(-g * .20, -.42, .02), w: m(-g * .44, .10, 1.26), a - .05: m(-g * .46, -.14, 1.30), a + q * .5: m(-g * .46, -.78, .52), e: m(-g * .46, -.52, .0), e + .30: m(-g * .44, -.50, .0)}
    go('Smash', {'Body': {w * .4: at(0, .02, -.16), w: at(0, .10, .10), a - .05: at(0, .02, .12), e: at(0, -.26, -.28), e + .30: at(0, -.26, -.30)}, 'Hip': {w * .4: (18, 0, 0), w: (-12, 0, 0), e: (26, 0, 0), e + .3: (28, 0, 0)}, 'Chest': {w * .4: (22, 0, 0), w: (-26, 0, 0), a - .05: (-20, 0, 0), e: (34, 0, 0), e + .3: (36, 0, 0)}, 'Neck': {w: (10, 0, 0), e: (-14, 0, 0)}, 'Head': {w * .4: (-26, 0, 0), w: (16, 0, 0), e: (-34, 0, 0), e + .3: (-36, 6, 0)}, 'Jaw': {w * .5: (8, 0, 0), w: (34, 0, 0), a: (38, 0, 0), e + .3: (6, 0, 0)}, 'HandR': hands(-1), 'HandL': hands(1), **{f'Hand{g}.turn': {w * .4: (-10, 0, 0), w: (-155, 0, 0), a - .05: (-140, 0, 0), a + q * .5: (-60, 0, 0), e: (-6, 0, 0), e + .3: (-6, 0, 0)} for g in 'LR'}, **b.stepin(a, .16, 'L', e + .42)})
    a, q, e, L = b.T('Drive'); w = a * .68
    go('Drive', {'Body': {w: at(-.04, .18, -.08), a + q * .5: at(.03, -.40, -.10), e + .06: at(.03, -.42, -.12)}, 'Hip': {w: (4, -34, 0), a + q * .5: (18, 26, 0), e + .06: (18, 28, 0)}, 'Chest': {w: (6, -40, 0), a + q * .5: (18, 34, 0), e + .06: (18, 36, 0)}, 'Neck': {w: (0, 26, 0), e: (-6, -18, 0)}, 'Head': {w: (-8, 40, 0), a + q * .5: (-20, -38, 0), e + .06: (-20, -38, 0)}, 'Jaw': {w: (8, 0, 0), a: (32, 0, 0), e + .2: (4, 0, 0)}, 'HandR': {w: m(-.10, .44, .52), a - .04: m(.02, .10, .56), a + q * .45: m(.30, -1.02, .66), e + .04: m(.30, -1.00, .62), e + .22: m(.20, -.40, .40)}, 'HandR.turn': {w: (-60, 20, 0), a + q * .45: (-88, -30, 0), e + .04: (-88, -30, 0)}, 'HandL': {w: m(-.12, -.66, .56), a + q * .5: m(.14, .26, .30), e: m(.14, .26, .30)}, **b.stepin(a, .30, 'L', L - .30)})
    a, q, e, L = b.T('Gore'); w = a * .55; fl, fr = V(*st['FootL']), V(*st['FootR']); run = lambda f, p, s0: {0: tuple(f), **{t: tuple(f + V(0, y, z)) for t, y, z in p}, L: tuple(f)}
    go('Gore', {'Body': {w: at(0, .20, -.20), a: at(0, -.10, -.18), a + q * .55: at(0, -.36, -.26), e: at(0, -.34, .02), e + .15: at(0, -.24, .03)}, 'Hip': {w: (14, 0, 0), a: (30, 0, 0), a + q * .55: (34, 0, 0), e: (6, 0, 0), e + .15: (2, 0, 0)}, 'Chest': {w: (16, 0, 0), a: (32, 0, 0), a + q * .55: (34, 0, 0), e: (-14, 0, 0), e + .15: (-18, 0, 0)}, 'Neck': {w: (10, 0, 0), a + q * .55: (18, 0, 0), e: (-22, 0, 0)}, 'Head': {w: (6, 0, 0), a + q * .55: (14, 0, 0), e: (-30, 0, 0), e + .15: (-30, 8, 6)}, 'Jaw': {w: (20, 0, 0), a: (6, 0, 0), e: (30, 0, 0)}, 'HandR': {w: m(-.05, .10, .10), a: m(-.10, .40, .34), e: m(-.16, .10, .46)}, 'HandL': {w: m(.05, .02, .10), a: m(.10, .40, .34), e: m(.16, .10, .46)}, 'FootR': run(fr, ((w, 0, 0), (w + .10, -.22, .16), (w + .20, -.42, 0), (a, -.10, 0), (a + .10, .12, .10), (a + q * .7, -.10, .08), (e, -.02, 0)), 0), 'FootL': run(fl, ((w + .16, 0, 0), (a - .06, .20, .12), (a + .04, -.26, .10), (a + q * .5, -.30, 0), (e + .2, -.30, 0), (L - .2, -.14, .05)), 0)})
    a, q, e, L = b.T('Stomp'); w = a * .70
    go('Stomp', {'Body': {w: at(-.16, .06, .02), a: at(-.12, -.02, .03), e: at(.02, -.12, -.16), e + .14: at(.02, -.12, -.18)}, 'Hip': {w: (-10, -8, -9), a + q: (14, 4, 2)}, 'Chest': {w: (-2, 6, -8), a + q: (22, 0, 4)}, 'Head': {w: (14, 0, 6), a + q: (-4, 4, 0)}, 'Jaw': {w: (24, 0, 0), a: (30, 0, 0), e + .2: (4, 0, 0)}, 'FootL': {a * .22: tuple(fl), w: m(.03, -.42, .62), a - .03: m(.03, -.46, .66), a + q * .55: m(.03, -.42, .0), e + .22: m(.03, -.42, 0), L - .16: m(.04, -.28, .07)}, 'FootL.turn': {w: (-14, 6, 0), a: (-18, 6, 0), a + q * .55: (0, 6, 0)}, 'HandR': {w: m(-.24, .02, .62), a + q: m(-.10, .10, .22)}, 'HandL': {w: m(.26, .0, .66), a + q: m(.10, .10, .24)}})
    b.whirl('Sweep', low=.2)
    return b.R
STAGE = dict(eye=(-3.6, -5, 2.4), at=(0, -.2, 1.5), wide=5.2)
SHOTS = [((-3.6, -5, 2.6), (0, -.05, 1.42), 3.5), ((-6, -.01, 1.6), (0, 0, 1.42), 3.5), ((0, -6, 1.6), (0, 0, 1.42), 3.5), ((1.8, -3.4, 2.5), (.02, -.35, 2.18), 1.15), ((3.6, 5, 2.8), (0, .05, 1.42), 3.5), ((3.0, -4.2, 1.6), (.30, -.2, 1.15), 1.6)]
