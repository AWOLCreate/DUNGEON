# The Gloom Bat: a leaf-nosed bat the size of a hound, blind-looking, all ears and mouth, its wings worn to lace. 1.6 m across. It never
# lands while it lives: its own middle is the origin, and the game holds it in the air.
import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'forge'))
from parts import *
import mats
from anim import *
NAME = 'Bat'; B = {}
def bone(k, at, up=None): B[k] = (V(*at), up)
def pair(k, at, up):
    for q, sg in (('L', 1), ('R', -1)): B[k + q] = (V(*at) * (sg, 1, 1), up + q if up + q in B else up)
J = lambda k: B[k][0]
bone('Rig', (0, 0, 0)); bone('Core', (0, 0, 0), 'Rig'); bone('Skull', (0, -.165, .030), 'Core'); bone('Snout', (0, -.300, .045), 'Skull'); bone('Jaw', (0, -.225, .010), 'Skull'); bone('Fang', (0, -.325, -.005), 'Skull'); pair('Ear', (.036, -.215, .088), 'Skull')
SH, EL, WR = V(.070, -.075, .040), V(.245, .035, .050), V(.440, -.165, .075)
pair('Wing', SH, 'Core'); pair('Elbow', EL, 'Wing'); pair('Arm', WR, 'Elbow')
# The fingers: wrist, knuckle, joint, tip.
F3 = [WR, V(.590, -.145, .092), V(.735, -.040, .095), V(.835, .115, .070)]; F4 = [WR, V(.560, -.050, .085), V(.650, .120, .080), V(.690, .275, .055)]; F5 = [WR, V(.490, -.010, .075), V(.500, .160, .065), V(.475, .315, .040)]
pair('FingA', lerp(F3[0], F3[1], .04), 'Arm'); pair('WingTip', F3[2], 'FingA'); pair('FingB', lerp(F4[0], F4[1], .04), 'Arm'); pair('FingB2', F4[2], 'FingB'); pair('FingC', lerp(F5[0], F5[1], .04), 'Arm'); pair('FingC2', F5[2], 'FingC')
KN, HE = V(.115, .195, -.020), V(.125, .300, -.045); pair('Leg', (.045, .150, -.015), 'Core'); pair('Shin', KN, 'Leg'); pair('Toe', HE, 'Shin'); bone('Tail', (0, .180, -.01), 'Core'); bone('Tail2', (0, .280, -.015), 'Tail')
HA = V(0, -.232, .055)
def body():
    s = Sculpt(.02); s.limb('Core', [(0, .185, -.012, .036, .034), (0, .12, -.012, .056, .054), (0, .04, -.008, .070, .072), (0, -.045, .002, .086, .092), (0, -.115, .018, .070, .072)], .03); s.ball('Core', (0, -.055, -.050), (.050, .075, .040), .03); s.muscle('Core', (.018, -.10, -.060), (.115, -.045, .030), .044, .030, wide=(0, 1, 0), k=.018, ends=.4); s.muscle('Core', (.020, .03, .070), (.082, -.080, .048), .034, .022, wide=(0, 1, 0), k=.018)
    for i in range(5): s.limb('Core', [(.030, .045 - .022 * i, -.074 - .004 * i, .0042), (.066, .055 - .022 * i, -.030, .0050), (.072, .062 - .022 * i, .012, .0036)], .008, sym=True)
    s.limb('Skull', [(0, -.115, .022, .056, .058), (0, -.180, .040, .048, .050)], .03)
    # Head: a round skull, a short thick muzzle drawn up in a snarl, the leaf on its nose.
    s.ball('Skull', HA, (.056, .058, .052), .02); s.limb('Skull', [(0, -.250, .040, .044, .034), (0, -.290, .030, .034, .026), (0, -.318, .024, .026, .020)], .018); s.ball('Skull', (.022, -.302, .016), (.018, .020, .016), .012, sym=True); s.limb('Skull', [(.046, -.225, .052, .012), (.040, -.268, .064, .011), (.018, -.285, .068, .008)], .012, sym=True); s.muscle('Skull', (.034, -.200, .075), (.048, -.250, .015), .026, .016, wide=(0, 1, 0), k=.012)
    s.ball(None, (.031, -.281, .048), (.011, .011, .0095), .006, sym=True, op=1); s.limb('Skull', [(.024, -.290, .040, .0035), (.036, -.278, .038, .004), (.042, -.262, .044, .003)], .004, sym=True); s.limb('Skull', [(.018, -.292, .055, .004), (.032, -.283, .060, .0045), (.043, -.265, .056, .003)], .004, sym=True)
    for i in range(3): s.line([(.006, -.312 + .010 * i, .050 + .004 * i), (.018, -.304 + .008 * i, .043 + .004 * i), (.028, -.296 + .006 * i, .030)], .0035, .0022)
    s.limb('Snout', [(0, -.322, .040, .012, .004), (0, -.326, .056, .017, .0042), (0, -.322, .074, .012, .0036), (0, -.314, .094, .0022, .0020)], .006); s.limb('Snout', [(.017, -.318, .050, .006, .003), (.020, -.320, .036, .007, .0034), (.012, -.330, .024, .006, .0034), (0, -.333, .021, .005, .0034)], .004, sym=True); s.limb(None, [(0, -.334, .046, .0018), (0, -.332, .078, .0014)], .003, op=1); s.ball(None, (.0062, -.337, .035), (.0042, .010, .0036), .003, sym=True, op=1)
    s.limb(None, [(0, -.225, .000, .038, .006), (0, -.290, .000, .028, .006), (0, -.340, .000, .022, .006)], .006, op=1); s.limb('Skull', [(.034, -.262, .006, .006), (.026, -.306, .004, .006), (.010, -.330, .005, .005)], .006, sym=True)
    # Ears: deep, ribbed, as tall as the head is long.
    a, m, e = V(.036, -.216, .088), V(.068, -.205, .175), V(.096, -.185, .272); w = unit(V(.72, .62, -.12)); s.limb('EarL', [(*a, .026, .013), (*lerp(a, m, .5), .036, .009), (*m, .037, .0065), (*lerp(m, e, .5), .026, .0045), (*e, .0035, .0025)], .012, wide=w, sym=True, n=17); f = unit(np.cross(w, e - a)); f = f if f[1] < 0 else -f; s.limb(None, [(*(a + f * .012 + V(.002, 0, .016)), .016, .007), (*(m + f * .0080), .027, .0060), (*(lerp(m, e, .6) + f * .0055), .015, .0035), (*(e + f * .004 - V(.006, 0, .016)), .003, .002)], .005, op=1, wide=w, sym=True)
    for i in range(6): p = lerp(a, e, .18 + .11 * i) + f * .003; s.line([p - w * .026, p + f * .004, p + w * .022], .0030, -.0022)
    s.limb('EarL', [(*(a + f * .010), .008, .004), (*(a + f * .014 + V(.004, 0, .034)), .006, .003), (*(a + f * .015 + V(.007, 0, .060)), .0015, .0012)], .005, wide=w, sym=True)
    limbs(s); return s
def limbs(s):
    s.limb('WingL', [(*SH, .030, .030), (*lerp(SH, EL, .35), .025, .022), (*EL, .0135)], .02, sym=True); s.muscle('WingL', SH + (.01, -.012, .012), lerp(SH, EL, .85), .020, .017, k=.01, at=.35); s.ball('ElbowL', EL, (.0145,) * 3, .008, sym=True); s.limb('ElbowL', [(*EL, .0135), (*lerp(EL, WR, .25), .0145, .0125), (*lerp(EL, WR, .7), .0090), (*WR, .0115)], .010, sym=True); s.muscle('ElbowL', EL + (.004, -.008, .006), lerp(EL, WR, .7), .011, .011, k=.006, at=.3); s.ball('ArmL', WR, (.0135, .0135, .0125), .008, sym=True)
    s.limb('ArmL', [(*WR, .0085), (*(WR + V(.012, -.034, .010)), .0068), (*(WR + V(.018, -.058, .010)), .0072)], .006, sym=True)
    for F, a, b in ((F3, 'FingAL', 'WingTipL'), (F4, 'FingBL', 'FingB2L'), (F5, 'FingCL', 'FingC2L')): s.limb(a, [(*F[0], .0090), (*lerp(F[0], F[1], .5), .0056), (*lerp(F[0], F[1], .90), .0052), (*F[1], .0074), (*lerp(F[0], F[1], 1.0) * .88 + F[2] * .12, .0050), (*lerp(F[1], F[2], .6), .0040), (*F[2], .0056)], .003, sym=True, n=22); s.limb(b, [(*F[2], .0054), (*lerp(F[2], F[3], .15), .0036), (*lerp(F[2], F[3], .6), .0025), (*F[3], .0012)], .002, sym=True)
    h = J('LegL'); s.limb('LegL', [(*h, .026, .024), (*lerp(h, KN, .5), .018), (*KN, .0115)], .014, sym=True); s.limb('ShinL', [(*KN, .0110), (*lerp(KN, HE, .4), .0092), (*HE, .0078)], .006, sym=True); s.limb('Tail', [(0, .17, -.01, .014), (0, .28, -.015, .0068)], .008); s.limb('Tail2', [(0, .28, -.015, .0066), (0, .385, -.03, .0025)], .003)
    for i in range(4): x = (i - 1.5) * .010; s.limb('ToeL', [(*HE, .0060), (*(HE + V(x * .7, .018, -.004)), .0046), (*(HE + V(x * 1.4, .038, -.012)), .0040)], .003, sym=True)
def wing():
    # Skin between the fingers, along the arm to the ankle, and across the legs: sagging between its struts, its edge worn into bays and holes.
    r = np.random.default_rng(12); out = []; U = 19
    def rib(F, n=U): return curve(np.array(F), n)
    def shares(names, u, cut):       # along a rib: first bone, then the second past the joint
        k = smooth(u, cut - .06, cut + .06); return {names[0]: 1 - k, names[1]: k}
    def patch(A, wa, C, wc, cols, bay, sag, seed, edge=None):
        n = len(A); P = np.zeros((n, cols, 3)); W = {}
        for j in range(cols):
            v = j / (cols - 1); q = lerp(A, C, v); hub = lerp(A[0], C[0], v); b = 1 - bay * sin(pi * v) ** .8 * (1 + .25 * fbm(np.array([[v * 5 + seed, seed, 0]]), 2, seed)[0]); 
            for i in range(n):
                u = i / (n - 1); k = u * b; f = k * (n - 1); i0 = min(int(f), n - 2); p = lerp(q[i0], q[i0 + 1], f - i0); P[i, j] = p + V(0, 0, -sag * sin(pi * v) * u ** .8 + .0035 * sin(v * pi * 5) * u * sin(pi * v))
                for d, w in ((wa(k), 1 - v), (wc(k), v)):
                    for b_, x in d.items(): W.setdefault(b_, np.zeros((n, cols)))[i, j] += float(x) * w
        return P, W
    a3, a4, a5 = rib(F3), rib(F4), rib(F5); s3 = lambda u: shares(('FingA', 'WingTip'), u, .60); s4 = lambda u: shares(('FingB', 'FingB2'), u, .60); s5 = lambda u: shares(('FingC', 'FingC2'), u, .58)
    side = rib([SH + (-.012, .02, -.01), V(.072, .06, -.010), V(.070, .14, -.015), KN + (-.02, .0, 0), HE + (0, .0, .004)]); arm = lambda u: {'Core': smooth(u, .72, .45), 'Leg': smooth(u, .45, .72) * smooth(u, .98, .80), 'Shin': smooth(u, .80, .98)}
    # From the forearm back: rows run from the arm's line to the trailing edge between the fifth finger and the ankle.
    top = curve(np.array([SH, lerp(SH, EL, .5), EL, lerp(EL, WR, .5), WR]), 21); n, c = 15, 21; tip = curve(np.array([HE, V(.215, .235, -.018), V(.345, .235, .012), F5[3]]), c); P = np.zeros((n, c, 3)); W = {k: np.zeros((n, c)) for k in ('Core', 'Wing', 'Elbow', 'Arm', 'Leg', 'Shin', 'FingC', 'FingC2')}
    for j in range(c):
        v = j / (c - 1); L = side; R_ = a5
        for i in range(n):
            u = i / (n - 1); l = L[int(round(u * (len(L) - 1)))] if False else np.array([np.interp(u, np.linspace(0, 1, len(L)), L[:, q]) for q in range(3)]); g = np.array([np.interp(u, np.linspace(0, 1, len(R_)), R_[:, q]) for q in range(3)]); tp, bt = top[j], tip[j]; P[i, j] = (1 - u) * tp + u * bt + (1 - v) * l + v * g - ((1 - u) * (1 - v) * top[0] + (1 - u) * v * top[-1] + u * (1 - v) * tip[0] + u * v * tip[-1]); P[i, j, 2] -= .030 * sin(pi * v) * sin(pi * u * .85) - .004 * sin(v * pi * 7) * u * sin(pi * v)
            t = 1 - u; el = .45; w = {'Wing': max(0, 1 - abs(v - .22) / .30), 'Elbow': max(0, 1 - abs(v - .72) / .34), 'Arm': max(0, 1 - abs(v - 1) / .16) * .6}
            for k, x in w.items(): W[k][i, j] += x * t
            for k, x in arm(u).items(): W[k][i, j] += float(x) * (1 - v) ** 1.5 * (.25 + u)
            for k, x in (('FingC', 1 - smooth(u, .5, .66)), ('FingC2', smooth(u, .5, .66))): W[k][i, j] += float(x) * v ** 1.5 * (.15 + u)
    big = (P, W); pro = np.zeros((6, 15, 3)); PW = {k: np.zeros((6, 15)) for k in ('Core', 'Wing', 'Elbow', 'Arm')}; t2 = curve(np.array([SH, lerp(SH, EL, .5), EL, lerp(EL, WR, .5), WR]), 15); lead = curve(np.array([V(.055, -.115, .040), V(.20, -.105, .052), V(.34, -.140, .066), WR + V(.004, -.012, 0)]), 15)
    for j in range(15):
        v = j / 14
        for i in range(6): u = i / 5; pro[i, j] = lerp(lead[j], t2[j], u) - V(0, 0, .010 * sin(pi * u) * sin(pi * v)); w = {'Core': max(0, .18 - v) / .18 * (1 - u * .3), 'Wing': max(0, 1 - abs(v - .25) / .32), 'Elbow': max(0, 1 - abs(v - .72) / .32), 'Arm': max(0, v - .85) / .15}; [PW[k].__setitem__((i, j), x) for k, x in w.items()]
    tl = curve(np.array([V(0, .175, -.012), V(0, .28, -.016), V(0, .375, -.028)]), 13); lg = curve(np.array([V(.040, .165, -.015), KN, HE + (0, .006, 0)]), 13); T = np.zeros((13, 9, 3)); TW = {k: np.zeros((13, 9)) for k in ('Tail', 'Tail2', 'Leg', 'Shin')}
    for i in range(13):
        for j in range(9): u, v = i / 12, j / 8; k = u * (1 - .22 * sin(pi * v)); f = k * 12; i0 = min(int(f), 11); p = lerp(lerp(tl[i0], tl[i0 + 1], f - i0), lerp(lg[i0], lg[i0 + 1], f - i0), v); T[i, j] = p - V(0, 0, .014 * sin(pi * v) * u); q = float(smooth(k, .4, .6)); TW['Tail'][i, j] = (1 - v) * (1 - q); TW['Tail2'][i, j] = (1 - v) * q; TW['Leg'][i, j] = v * (1 - q); TW['Shin'][i, j] = v * q
    return [patch(a3, s3, a4, s4, 11, .17, .022, 2), patch(a4, s4, a5, s5, 11, .15, .026, 5), big, (pro, PW), (T, TW)]
def skins():
    out = []
    for sg, q in ((1, 'L'), (-1, 'R')):
        for i, (P, W) in enumerate(wing()):
            P = P * (sg, 1, 1); v, f = sheet(P, .0022); w = {(k if k in ('Core', 'Tail', 'Tail2') else k + q): np.concatenate([x.ravel(), x.ravel()]) for k, x in W.items()}; f = f if sg > 0 else f[:, ::-1]; out.append(Piece(f'skin{i}{q}', v, f, MAT['skin'], (lambda w: lambda _: w)(w), dense=.8))
    return out
def trims(bd):
    out = []; mk = lambda n, m, mat, b, **k: out.append(Piece(n, *m, MAT[mat], b, **k)); r = np.random.default_rng(6)
    for sg, q in ((1, 'L'), (-1, 'R')):
        M = V(sg, 1, 1); mk('eye', orb(V(.0305, -.2805, .048) * M, unit(V(.5, -1, .1) * M), .0088, 18, 12), 'eye', 'Skull', dense=1.4); mk('hook', fang((WR + V(.018, -.058, .010)) * M, V(.25, -.75, -.60) * M, .034, .0056, V(0, .15, -.35), 7), 'claw', 'Arm' + q)
        for i in range(4): x = (i - 1.5) * .010; mk('claw', fang((HE + V(x * 1.4, .038, -.012)) * M, V(x * 8, .55, -.8) * M, .026, .0034, V(0, -.35, -.1), 6), 'claw', 'Toe' + q)
        for x, y, d, l, w, b in ((.0165, -.324, (.05, -.05, -1), .036, .0046, 'Skull'), (.0050, -.333, (0, -.1, -1), .012, .0024, 'Skull'), (.024, -.306, (.1, 0, -1), .013, .0032, 'Skull'), (.027, -.290, (.1, 0, -1), .011, .0032, 'Skull'), (.0145, -.312, (.05, -.05, 1), .026, .0040, 'Jaw'), (.0045, -.318, (0, -.1, 1), .009, .0022, 'Jaw'), (.021, -.294, (.1, 0, 1), .011, .0030, 'Jaw'), (.024, -.278, (.1, 0, 1), .009, .0030, 'Jaw')): mk('tooth', fang(V(x, y, .003 if b == 'Skull' else -.006) * M, V(*d) * M, l, w, V(0, .10, 0), 7), 'tooth', b)
    j = Sculpt(.008); j.limb('Jaw', [(.037, -.225, .004, .009, .014), (.030, -.275, -.012, .0085, .010), (.018, -.308, -.013, .0080, .009), (0, -.320, -.013, .0085, .009)], .006, sym=True, n=11); j.limb('Jaw', [(0, -.235, -.014, .030, .008), (0, -.300, -.017, .016, .007)], .010); out.append(Piece.of('jaw', j.field(.0018), MAT['fur'], 1300, 'Jaw')); mk('tongue', swept([(0, -.235, -.006, .016, .005), (0, -.280, -.004, .013, .004), (.001, -.306, -.002, .008, .003), (.002, -.318, -.004, .002, .001)], 9, (1, 0, 0), 10), 'tongue', 'Jaw')
    # The ruff: long about the neck and shoulders, shorter down the back and belly.
    H = {}
    def lock(p, n, d, l, w, b): H.setdefault(b, []).append(tuft(p - n * .0012, unit(n * .15 + V(*d) - n * (n @ V(*d)) * .85 + V(*r.normal(0, .05, 3))), l * r.uniform(.6, 1.3), w * r.uniform(.8, 1.3), .30, np.cross(n, (0, 1, .1)), t=.20, n=4, sides=3, curl=r.uniform(-.12, .05)))
    ys = [r.uniform(-.195, .165) if i > 260 else r.uniform(-.190, -.060) for i in range(820)]; An = r.uniform(0, 2 * pi, 820); PP, NN = bd.on([V(.13 * sin(a), y, .01 + .13 * cos(a)) for a, y in zip(An, ys)])
    for y, p, n in zip(ys, PP, NN):
        if abs(p[0]) > .078 and p[2] > .0 and y > -.13: continue
        front = float(smooth(y, -.02, -.14)); lock(p, n, (0, 1.0, -.12), .030 + .030 * front * (.25 + .75 * float(smooth(p[2], -.04, .03))), .0060 + .0020 * front, 'Core' if y > -.15 else 'Skull')
    for p, n in zip(*bd.on([HA + V(.10 * sin(a), r.uniform(-.015, .045), .10 * cos(a)) for a in r.uniform(-1.9, 1.9, 170)])): lock(p, n, (0, 1.0, .10), .015, .0044, 'Skull')
    for b, m in H.items(): mk('ruff', joined(*m), 'ruff', b, thin=True)
    return out
def pelt(m):
    P, N = m['P'], m['N']; n, big = fbm(P * 60, 4, 2), fbm(P * 18, 4, 1); d = V(0, 1, -.1); e = np.cross(N, d); e /= np.maximum(np.linalg.norm(e, axis=1, keepdims=True), 1e-6); h = fbm(np.stack([(e * P).sum(1) * 700, P[:, 1] * 60, P[:, 2] * 200], 1), 3, 4); x, y, z = np.abs(P[:, 0]), P[:, 1], P[:, 2]; arm = smooth(x, .085, .13) + smooth(y, .165, .20); ear = smooth(z, .100, .125) * (y < -.12) * (x < .16); face = smooth(y, -.262, -.292) * (x < .08); bare = np.clip(arm + ear + face, 0, 1); f = mix(srgb('4a3a35'), srgb('1b1517'), np.clip(.42 + big * .7 + h * .5, 0, 1)); f = mix(f, srgb('8a7363'), np.clip(smooth(-N[:, 2], .1, .8) * .55 + smooth(h, .15, .5) * .3, 0, .8)); wr = fbm(P * (260, 90, 260), 3, 6); s = mix(srgb('6a4a48'), srgb('2c1d22'), np.clip(.45 + wr * .8 + big * .5, 0, 1)); s = mix(s, srgb('a8716a'), np.clip(face * .45 + ear * .30 * np.clip(-N[:, 1], 0, 1) + mats.edge(m, .1, .8) * .4, 0, .8)); s = mix(s, srgb('7e2f33'), np.clip(smooth(abs(fbm(P * 42, 3, 9)), .035, 0) * ear * .7, 0, 1)); c = mix(f, s, bare); c = mix(c, srgb('120c0e'), np.clip(mats.pit(m) * .8 + mats.grime(m, .4), 0, .9)); return dict(col=c, rough=np.clip(mix(.82 - .1 * h, .48 + .15 * wr, bare), .25, .95), H=mix(.0007 * h, .0005 * wr, bare))
def _eye(m):
    P = m['P']; q = np.abs(P * (1, 0, 0)) + P * (0, 1, 1) - V(.0305, -.2805, .048); d = unit(V(.5, -1, .1)); r = q / .0088; c = r @ d; w = r - d * c[:, None]; x = w @ unit(np.cross(d, (0, 0, 1))); a = np.arctan2(w[:, 2], x); s = np.linalg.norm(w, axis=1); pu = smooth(np.hypot(x / .16, w[:, 2] / .52), 1.05, .85); iris = smooth(s, .86, .74); ray = .75 + .25 * np.sin(a * 23 + 2 * np.sin(a * 5)); ring = smooth(s, .62, .80) * iris; col = mix(srgb('1a0d06'), mix(srgb('d9902a'), srgb('7a3208'), ring), iris * (1 - pu)); return dict(col=col, rough=.06 + 0 * s, H=0 * s, glow=srgb('ffb03a') * (iris * (1 - pu) * ray * (1 - .55 * ring) * 1.25)[:, None])
def web(m):
    # Skin with the light through it: veins branching off the bones, scars, thin at the edge.
    # Drawn tight between its struts: folds run out from the wrist across the hand, and from the elbow back to the flank.
    P = m['P']; Q = np.abs(P * (1, 0, 0)) + P * (0, 1, 1); a = Q - WR; t = np.arctan2(a[:, 1], a[:, 0]); d = np.linalg.norm(a[:, :2], axis=1); e = Q - EL; t2 = np.arctan2(e[:, 1], e[:, 0]); d2 = np.linalg.norm(e[:, :2], axis=1); hand = smooth(Q[:, 0], .43, .50); wob = fbm(P * 9, 2, 14); fold = (hand * np.sin(t * 34 + wob * 5) * smooth(d, .03, .12) * smooth(d, .42, .20) + (1 - hand) * np.sin(t2 * 26 + wob * 6) * smooth(d2, .03, .10) * smooth(d2, .34, .14)) * (.55 + .8 * fbm(P * 6, 2, 15))
    n, big = fbm(P * 30, 4, 2), fbm(P * 7, 4, 1); v = smooth(abs(fbm(P * 11 + n[:, None] * .12, 3, 5)), .030, 0); v2 = smooth(abs(fbm(P * 27 + n[:, None] * .2, 3, 7)), .035, 0); wr = fbm(P * (180, 45, 60), 3, 3); c = mix(srgb('46282b'), srgb('20141a'), np.clip(.45 + big * .75 + wr * .35 + n * .2, 0, 1)); c = mix(c, srgb('6e3f3b'), np.clip(.25 + n * .5, 0, .4)); c = mix(c, srgb('190c10'), np.clip(v * .75 + v2 * .4, 0, .85)); sc = smooth(cells(P * 13, 4)[0], .10, .05); c = mix(c, srgb('b08a78'), sc * .45); c = c * (1 + .30 * np.clip(fold, -1, 1))[:, None]; return dict(col=c, rough=np.clip(.70 + .20 * wr + .10 * n - .1 * v - .12 * smooth(fold, .25, .6), .42, .95), H=.0009 * v + .0005 * v2 + .0005 * wr - .0008 * sc + .0030 * fold)
MAT = dict(fur=pelt, skin=web, ruff=lambda m: dict(col=mix(mix(srgb('1a1416'), srgb('5a463e'), np.clip(.45 + fbm(m['P'] * 70, 3, 2) * 1.2 + m['cv'] * .2, 0, 1)), srgb('9a8472'), smooth(-m['P'][:, 2], .0, .09) * .5), rough=.8, H=.0004 * fbm(m['P'] * (600, 80, 300), 3, 3)), eye=_eye, claw=mats.bone('2c2624', '0c0a0a', .8), tooth=mats.bone('d6c9a4', '6a4a2c', .7), tongue=mats.flesh('8a3a40', '4a1a22', 'b0646a', wet=.6, spots=0))
def build(size=2048, fine=.0024, layout=True):
    bd = body(); ps = [Piece.of('fur', bd.field(fine), MAT['fur'], 13000, bd)] + trims(bd) + skins(); return Beast(NAME, B, ps, size, bd, .008, 5) if layout else ps
STRIKES = dict(
    Bite=dict(socket='Fang', damage=5, reach=1.5, time=(.32, .16, .50), cooldown=.8, advance=.6, radius=.26, weight=1.4, stagger=.2, push=.2),
    Rake=dict(socket='ToeL', damage=6, reach=1.3, time=(.36, .20, .46), cooldown=1.2, advance=.5, radius=.28, weight=1.1, stagger=.3, push=.3, note='stands on the air and strikes with both feet'),
    Lunge=dict(socket='Fang', damage=8, minimum=1.6, reach=3.2, time=(.50, .20, .60), cooldown=2.2, advance=2.2, radius=.28, weight=1.2, stagger=.5, push=.6, note='wings shut, straight in'),
    Buffet=dict(socket='ArmL', damage=4, reach=1.2, time=(.40, .22, .48), cooldown=3., radius=.60, weight=.8, stagger=.7, push=2.4, note='both wings clapped together in front of it'),
    Shriek=dict(socket='Snout', damage=3, minimum=.8, reach=2.1, time=(.62, .50, .60), cooldown=8., radius=1.5, weight=.6, stagger=1.1, push=.4, blockable=False, note='a cry you feel in your teeth'),
    Wheel=dict(socket='WingTipL', damage=6, reach=1.2, time=(.30, .26, .44), cooldown=1.8, radius=.36, weight=1.2, stagger=.4, push=.6, flank=True, note='banks right round on whoever is behind it'))
FRONT = .28
def rig():
    R = Rig(B, {}, [('Tail', J('Tail2'), 160, 9, .05, .5), ('Tail2', (0, .385, -.03), 120, 7, .05, .7), ('EarL', (.096, -.185, .272), 380, 15, .02, .5), ('EarR', (-.096, -.185, .272), 380, 15, .02, .5)], 'Core', {'Core': (-24, 0, 0), 'Skull': (20, 0, 0), 'Jaw': (6, 0, 0), 'LegL': (20, 0, 0), 'LegR': (20, 0, 0)}); C = R.clip; T0 = .30
    def wings(up, fold, tw=0., fan=0., only=None):
        # up: degrees raised at the shoulder; fold: 0 open .. 1 shut against the body; tw: leading edge down; fan: fingers closed.
        c = {}
        for q, g in (('L', 1), ('R', -1)):
            if only and q != only: continue
            c['Wing' + q] = V(tw, 34 * fold * g, -up * g); c['Elbow' + q] = V(0, -62 * fold * g, -up * .22 * g); c['Arm' + q] = V(0, 88 * fold * g, -up * .16 * g); s = fold + fan
            for k, a in (('FingA', 30), ('FingB', 16), ('FingC', 2)): c[k + q] = V(0, a * s * g, -up * .10 * g)
            for k in ('WingTip', 'FingB2', 'FingC2'): c[k + q] = V(0, 14 * s * g, -up * .18 * g)
        return c
    def beat(ph, a=1., mean=4., deep=0.):
        # One stroke: down open and hard, up half folded. The body rides against it, the fingers trail.
        s, d = cos(2 * pi * ph), sin(2 * pi * ph); f = max(0., -d) ** 1.2 * .42 + deep; c = wings(mean + 44 * a * s, f, 14 * a * d); lag = cos(2 * pi * (ph - .10)) - s
        for q, g in (('L', 1), ('R', -1)):
            for k, x in (('WingTip', 40), ('FingB2', 34), ('FingC2', 26), ('FingA', 14), ('FingB', 12)): c[k + q] = c[k + q] + V(0, 0, -x * a * lag * g)
        c['Body'] = V(0, 0, -.042 * a * cos(2 * pi * (ph - .22))); c['Core'] = V(3 * a * cos(2 * pi * (ph - .05)), 0, 0); c['LegL'] = V(5 * a * s, 0, 0); c['LegR'] = V(5 * a * s, 0, 0); return c
    def flap(L, a=1., mean=4., T=T0): n = max(1, round(L / T)); return lambda u: beat(u * n, a, mean)
    at = lambda *p: tuple(p); st = R.stance; v = lambda k, d: tuple(V(*st.get(k, (0, 0, 0))) + V(*d))
    L = 3.6; C('Idle', L, {'Skull': {0: v('Skull', (0, 0, 0)), .8: v('Skull', (4, 26, 8)), 1.5: v('Skull', (-6, 20, -8)), 2.4: v('Skull', (6, -28, -8)), 3.1: v('Skull', (-2, -12, 6))}, 'Body': {.9: at(.05, .02, .03), 1.8: at(0, .0, -.03), 2.7: at(-.05, .02, .02)}, 'EarL': {.6: at(0, 0, 0), .7: at(-14, 0, 12), .9: at(0, 0, 0)}, 'EarR': {1.9: at(0, 0, 0), 2.0: at(-14, 0, -12), 2.2: at(0, 0, 0)}, 'Core': {.9: v('Core', (0, 0, 5)), 2.7: v('Core', (0, 0, -5))}}, flap(L, .9), loop=True)
    C('Alert', .9, {'Core': {.2: v('Core', (-14, 0, 0))}, 'Body': {.2: at(0, .06, .08), .6: at(0, .02, .03)}, 'Skull': {.15: v('Skull', (8, 18, 0)), .4: v('Skull', (8, -20, 0)), .65: v('Skull', (4, 0, 0))}, 'Jaw': {.2: at(24, 0, 0), .5: at(20, 0, 0)}, 'EarL': {.12: at(-20, 0, 6)}, 'EarR': {.12: at(-20, 0, -6)}}, flap(.9, 1.15))
    C('Guard', 1.2, {'Body': {.3: at(.06, 0, .03), .6: at(0, .02, -.02), .9: at(-.06, 0, .03)}, 'Core': {.3: v('Core', (0, 0, 9)), .9: v('Core', (0, 0, -9))}, 'Skull': {.3: v('Skull', (0, 0, -9)), .9: v('Skull', (0, 0, 9))}, 'Jaw': {.4: at(16, 0, 0), .8: at(4, 0, 0)}}, flap(1.2, 1.), loop=True)
    for n, g in (('TurnLeft', 1), ('TurnRight', -1)): C(n, .60, None, layers(flap(.6, 1.), lambda u, g=g: {'Core': V(-24, 0, 16 * g), 'Skull': V(20, 16 * g, -8 * g), 'Jaw': V(6, 0, 0), 'Tail': V(0, -12 * g, 0)}), loop=True, base={k: (0, 0, 0) for k in st})
    C('Walk', .60, None, flap(.6, .95), loop=True, base={**st, 'Core': (-4, 0, 0), 'Skull': (2, 0, 0)}); C('Run', .48, None, layers(flap(.48, 1.15, 2, .24)), loop=True, base={**st, 'Core': (14, 0, 0), 'Skull': (-14, 0, 0), 'LegL': (4, 0, 0), 'LegR': (4, 0, 0), 'Jaw': (12, 0, 0)})
    C('Start', .30, {'Core': {.12: v('Core', (-10, 0, 0)), .24: v('Core', (18, 0, 0))}, 'Body': {.1: at(0, .06, -.03), .22: at(0, -.05, .02)}}, flap(.3, 1.25)); C('Stop', .42, {'Core': {0: v('Core', (14, 0, 0)), .16: v('Core', (-30, 0, 0))}, 'Body': {.14: at(0, .06, .05)}, 'LegL': {.14: at(-30, 0, 0)}, 'LegR': {.14: at(-30, 0, 0)}}, flap(.42, 1.3, 10))
    C('Flinch', .38, {'Body': {.08: at(.05, .12, -.06)}, 'Core': {.08: v('Core', (-12, 14, 26)), .22: v('Core', (4, -4, -8))}, 'Skull': {.07: v('Skull', (-24, 20, 10))}, 'Jaw': {.06: at(34, 0, 0), .25: at(8, 0, 0)}}, flap(.38, .8, 14))
    C('HeavyHit', .67, {'Body': {.12: at(.08, .30, -.10), .34: at(.06, .26, -.30), .52: at(0, .1, -.10)}, 'Core': {.12: v('Core', (-30, 40, 60)), .30: v('Core', (10, 20, -30)), .5: v('Core', (-6, 0, 10))}, 'Skull': {.1: v('Skull', (-34, 26, 0)), .34: v('Skull', (20, 0, 0))}, 'Jaw': {.08: at(40, 0, 0), .4: at(10, 0, 0)}}, lambda u: {**beat(u * 2, 1.2 * abs(cos(pi * u)), 10, .35 * sin(pi * min(1, u * 1.6)) if u < .62 else 0)})
    C('Parried', .45, {'Body': {.1: at(0, .22, .10), .28: at(0, .16, -.05)}, 'Core': {.1: v('Core', (-44, 0, 14))}, 'Skull': {.1: v('Skull', (-10, -20, 0))}, 'Jaw': {.08: at(36, 0, 0)}, 'LegL': {.1: at(-24, 0, 0)}, 'LegR': {.1: at(-24, 0, 0)}}, flap(.45, 1.2, 16, .45))
    sn = {**st, 'Core': (-34, 0, 0), 'Skull': (52, 0, 0), 'Jaw': (22, 0, 0), 'Body': (0, .04, -.22)}; C('Stunned', 1.5, {'Body': {.4: at(.07, .04, -.26), .75: at(0, .06, -.20), 1.1: at(-.07, .04, -.26)}, 'Core': {.4: (-34, 0, 18), 1.1: (-34, 0, -18)}, 'Skull': {.5: (54, 18, 14), 1.1: (50, -18, -14)}}, flap(1.5, .62, 16, .375), loop=True, base=sn)
    C('Recover', .58, {'Skull': {.16: v('Skull', (0, 28, 16)), .28: v('Skull', (0, -26, -16))}, 'Body': {.3: at(0, 0, .05)}}, flap(.58, 1.3), start=sn)
    # Shot out of the air: it folds, spins and lies on its back, wings half open on the floor.
    lie = {**{k: tuple(x) for k, x in wings(-6, .45, 0, .2).items()}, 'Body': (.02, .02, .185), 'Core': (172, 0, 8), 'Skull': (-8, 0, 62), 'EarL': (-62, 0, 0), 'EarR': (-62, 0, 0), 'Jaw': (26, 0, 0), 'LegL': (-34, 0, 14), 'LegR': (-24, 0, -14), 'ShinL': (50, 0, 0), 'ShinR': (40, 0, 0), 'Tail': (10, 0, 0)}
    # On its back up is down: the wings open level with the floor, the left one crumpled.
    lie.update({k: tuple(x) for k, x in wings(4, .85, 0, .3, 'L').items()}); K = {k: {.72: x, .9: x} for k, x in lie.items()}; K['Core'].update({.10: v('Core', (-30, 10, 20)), .34: (40, 20, 60), .55: (120, 8, 30)}); K['Body'].update({.10: at(0, .10, .02), .34: at(0, .10, .06), .55: at(.02, .06, .13)}); K['Jaw'].update({.08: at(44, 0, 0)})
    for k, x in wings(48, .55).items(): K[k][.30] = tuple(x); K[k][.12] = tuple(wings(20, .8)[k])
    C('Death', .9, K, end=lie, swing=.4); C('Dead', .1, None, start=lie, end=lie, swing=0)
    T = lambda n: (lambda t: (t[0], t[1], t[0] + t[1], sum(t)))(STRIKES[n]['time'])
    def blow(n, keys, fl): C(n, T(n)[3], keys, fl)
    def warp(L, pts):    # beats timed to the blow: (time, stroke) pairs
        ts, bs = zip(*pts); return lambda u, a=1., m=4., d=0.: beat(float(PchipInterpolator(ts, bs)(u * L)), a, m, d)
    a, q, e, L = T('Bite'); w = warp(L, [(0, 0), (a * .7, 1.0), (a + q, 1.6), (L, 3)]); blow('Bite', {'Body': {a * .65: at(0, .14, .07), a + q * .5: at(0, -.22, -.05), e + .08: at(0, -.18, -.04)}, 'Core': {a * .65: v('Core', (-20, 0, 0)), a + q * .5: v('Core', (30, 0, 0)), e + .1: v('Core', (16, 0, 0))}, 'Skull': {a * .65: v('Skull', (-26, 0, 0)), a + q * .4: v('Skull', (-22, 0, 10)), e + .05: v('Skull', (-2, 0, -14))}, 'Jaw': {a * .7: at(44, 0, 0), a + q * .3: at(46, 0, 0), a + q * .7: at(-3, 0, 0), e + .12: at(0, 0, 0)}}, w)
    a, q, e, L = T('Rake'); w = warp(L, [(0, 0), (a * .75, 1.0), (a + q, 1.5), (L, 3)]); blow('Rake', {'Body': {a * .7: at(0, .16, .14), a + q * .5: at(0, -.10, .10), e + .06: at(0, -.06, .06)}, 'Core': {a * .7: v('Core', (-24, 0, 0)), a + q * .5: v('Core', (-62, 0, 0)), e + .06: v('Core', (-50, 0, 0))}, 'Skull': {a + q * .5: v('Skull', (44, 0, 0))}, 'Jaw': {a: at(30, 0, 0), e + .1: at(8, 0, 0)}, **{'Leg' + g: {a * .7: at(40, 0, 0), a + q * .15: at(-52, 0, 0), a + q * .8: at(-70, 0, 0), e + .08: at(-10, 0, 0)} for g in 'LR'}, **{'Shin' + g: {a * .7: at(-60, 0, 0), a + q * .3: at(10, 0, 0), a + q * .8: at(40, 0, 0), e + .1: at(0, 0, 0)} for g in 'LR'}}, w)
    a, q, e, L = T('Lunge'); shut = lambda u: float(smooth(u * L, a - .12, a + .02) * smooth(u * L, e + .06, e - .06)); w = warp(L, [(0, 0), (a - .16, 1.0), (a, 1.45), (e, 1.55), (e + .1, 2.), (L, 4)]); blow('Lunge', {'Body': {a * .6: at(0, .22, .14), a - .1: at(0, .22, .16), a + q * .5: at(0, -.16, -.02), e: at(0, -.14, -.05), e + .16: at(0, .04, .05)}, 'Core': {a * .6: v('Core', (-24, 0, 0)), a - .04: v('Core', (26, 0, 0)), a + q * .5: v('Core', (38, 0, 90)), e: v('Core', (36, 0, 0)), e + .18: v('Core', (-30, 0, 0))}, 'Skull': {a * .6: v('Skull', (-10, 0, 0)), a: v('Skull', (-34, 0, 0)), e: v('Skull', (-30, 0, 0))}, 'Jaw': {a - .1: at(20, 0, 0), a: at(46, 0, 0), e - .05: at(46, 0, 0), e + .01: at(-3, 0, 0), e + .2: at(4, 0, 0)}}, lambda u: w(u, 1 - .85 * shut(u), 4 - 14 * shut(u), .85 * shut(u)))
    a, q, e, L = T('Buffet'); keys = {k: {} for k in wings(0, 0)}
    for t, x in ((0, wings(48, 0)), (a * .6, wings(62, .05, -10)), (a - .03, wings(58, .0, -14)), (a + q * .5, wings(-14, -.22, 30)), (e, wings(-34, -.30, 34)), (e + .14, wings(-20, .30, 10)), (L, wings(48, 0))):
        for k, y in x.items(): keys[k][t] = tuple(y)
    for g, s_ in (('L', 1), ('R', -1)): keys['Wing' + g].update({a + q * .5: at(34, -58 * s_, 10 * s_), e: at(38, -76 * s_, 22 * s_)})
    blow('Buffet', {**keys, 'Body': {a * .6: at(0, .08, -.08), a + q * .5: at(0, .02, .12), e: at(0, .10, .10)}, 'Core': {a * .6: v('Core', (-20, 0, 0)), e: v('Core', (-14, 0, 0))}, 'Jaw': {a: at(28, 0, 0), e + .1: at(6, 0, 0)}}, None)
    a, q, e, L = T('Shriek'); w = warp(L, [(0, 0), (a * .8, 2.0), (e, 5.0), (L, 7)]); shake = lambda u: smooth(u * L, a - .04, a + .02) * smooth(u * L, e + .04, e - .04)
    blow('Shriek', {'Body': {a * .7: at(0, .12, .10), a + .05: at(0, -.04, .04), e: at(0, -.02, .04)}, 'Core': {a * .7: v('Core', (-24, 0, 0)), a + .04: v('Core', (2, 0, 0)), e: v('Core', (0, 0, 0))}, 'Skull': {a * .7: v('Skull', (-30, 0, 0)), a + .04: v('Skull', (-14, 0, 0)), e: v('Skull', (-14, 0, 0))}, 'Jaw': {a * .7: at(12, 0, 0), a + .02: at(52, 0, 0), e: at(50, 0, 0), e + .12: at(6, 0, 0)}, 'EarL': {a * .7: at(34, 0, 0), e: at(30, 0, 0)}, 'EarR': {a * .7: at(34, 0, 0), e: at(30, 0, 0)}}, lambda u: {**w(u, .8, 14), 'Skull': V(0, 3.5 * sin(u * L * 95), 0) * float(shake(u)), 'Jaw': V(3 * sin(u * L * 120), 0, 0) * float(shake(u))})
    a, q, e, L = T('Wheel'); K = {k: {} for k in wings(0, 0)}
    for t, x in ((0, wings(48, 0)), (a * .7, wings(30, .3)), (a, wings(4, -.05)), (e, wings(-6, -.05)), (e + .14, wings(10, .4)), (L, wings(48, 0))):
        for k, y in x.items(): K[k][t] = tuple(y)
    end = {**st, 'Core': (-24, 360, 0)}; blow_end = {'Core': {a * .7: at(-16, -34, -16), a + q * .5: at(6, 150, 46), e: at(2, 262, 40), L - .1: at(-20, 352, 6)}, 'Body': {a * .7: at(0, .04, .07), a + q * .5: at(0, 0, -.02), e: at(0, 0, 0)}, 'Skull': {a * .7: v('Skull', (0, 30, 0)), a + q * .5: v('Skull', (-14, 30, 0)), e: v('Skull', (-10, 10, 0))}, 'Jaw': {a: at(30, 0, 0), e + .1: at(6, 0, 0)}, **K}; C('Wheel', L, blow_end, None, end=end)
    return R
STAGE = dict(eye=(-2, -3, 1.2), at=(0, 0, 0), wide=2.0)
SHOTS = [((-1.8, -3, 1.4), (0, .02, .03), 1.75), ((-4, -.01, .4), (0, 0, .06), 1.1), ((0, -4, .3), (0, 0, .06), 1.75), ((.9, -2.4, .5), (.01, -.24, .09), .46), ((1.6, 3, 1.6), (0, .02, .03), 1.75), ((0, .3, 4), (0, .02, 0), 1.75)]
