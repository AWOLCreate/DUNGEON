# The Gloom Bat: a spear-nosed hunter grown to the size of a hound. A cross with a heavy chest: all that is thick on it is the muscle that beats
# the wings; the rest is long thin bone with skin drawn over it. 1.65 m across. It never lands while it lives: its own middle is the origin, and
# the game holds it in the air.
import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'forge'))
from parts import *
from anim import *
import pelt as _pelt
NAME = 'Bat'; B = {}; LIFT = .045
def bone(k, at, up=None): B[k] = (V(*at), up)
def pair(k, at, up):
    for q, sg in (('L', 1), ('R', -1)): B[k + q] = (V(*at) * (sg, 1, 1), up + q if up + q in B else up)
J = lambda k: B[k][0]
SHORT = .80; _in = lambda f: f if f < .040 else .040 + (f - .040) * SHORT
def h(x, f, u): return V(x, -.200 - _in(f), .045 + u)          # on the head: aside, forward (the muzzle drawn short), up
EAR0, EAR1 = V(.031, -.196, .082), V(.086, -.158, .252)
bone('Rig', (0, 0, 0)); bone('Core', (0, 0, 0), 'Rig'); bone('Skull', (0, -.165, .030), 'Core'); bone('Snout', (0, -.300, .045), 'Skull'); bone('Jaw', (0, -.225, .010), 'Skull'); bone('Fang', (0, -.325, -.005), 'Skull'); pair('Ear', EAR0, 'Skull')
SH, EL, WR = V(.070, -.075, .040), V(.245, .035, .050), V(.440, -.165, .075)
pair('Wing', SH, 'Core'); pair('Elbow', EL, 'Wing'); pair('Arm', WR, 'Elbow')
# The fingers: wrist, knuckle, joint, tip. The first is the thumb's claw; the second stiffens the leading edge and rides with the third.
F2 = [WR, V(.578, -.176, .093), V(.668, -.118, .097)]; F3 = [WR, V(.590, -.145, .092), V(.735, -.040, .095), V(.835, .115, .070)]; F4 = [WR, V(.560, -.050, .085), V(.650, .120, .080), V(.690, .275, .055)]; F5 = [WR, V(.490, -.010, .075), V(.500, .160, .065), V(.475, .315, .040)]
pair('FingA', lerp(F3[0], F3[1], .04), 'Arm'); pair('WingTip', F3[2], 'FingA'); pair('FingB', lerp(F4[0], F4[1], .04), 'Arm'); pair('FingB2', F4[2], 'FingB'); pair('FingC', lerp(F5[0], F5[1], .04), 'Arm'); pair('FingC2', F5[2], 'FingC')
HP, KN, HE = V(.045, .150, -.015), V(.115, .195, -.020), V(.125, .300, -.045); pair('Leg', HP, 'Core'); pair('Shin', KN, 'Leg'); pair('Toe', HE, 'Shin'); bone('Tail', (0, .180, -.01), 'Core'); bone('Tail2', (0, .280, -.015), 'Tail')
# ---- Trunk -------------------------------------------------------------------------------------------------------------------------
def trunk(s):
    C_ = 'Core'; s.limb(C_, [(0, .195, -.012, .026, .024), (0, .150, -.013, .044, .038), (0, .085, -.012, .056, .050), (0, .020, -.006, .070, .064), (0, -.050, .004, .086, .078), (0, -.105, .016, .074, .066), (0, -.150, .028, .052, .052)], .025)
    # The keel, and on each side of it the muscle that brings the wing down: half of what the creature weighs.
    s.limb(C_, [(0, -.115, -.052, .012, .020), (0, -.075, -.078, .013, .022), (0, -.010, -.080, .012, .021), (0, .050, -.064, .012, .018)], .014)
    s.muscle(C_, (.022, .050, -.066), (.128, -.046, .034), .052, .030, wide=(0, 1, 0), k=.024, at=.40, bow=(.014, -.010, -.014), ends=.45); s.muscle(C_, (.022, -.098, -.066), (.120, -.066, .034), .040, .026, wide=(0, 1, 0), k=.022, at=.45, bow=(.012, -.010, -.010), ends=.45)
    # Blade and the muscles that lift it again; spine between them; ribs behind.
    s.limb(C_, [(.030, .010, .066, .026, .012), (.060, -.040, .068, .028, .014), (*(SH + (.004, .006, .018)), .022, .016)], .016, wide=(0, 1, 0), sym=True); s.muscle(C_, (.010, -.100, .080), (.102, -.052, .058), .038, .024, wide=(0, 1, 0), k=.014); s.muscle(C_, (.012, .070, .044), (.100, -.034, .050), .040, .018, wide=(0, 1, 0), k=.016)
    for y in np.arange(-.10, .18, .019): s.ball(C_, (0, y, np.interp(y, (-.1, 0, .1, .18), (.086, .066, .042, .018))), (.005, .007, .006), .010)
    for i in range(6): y = .012 + .018 * i; s.limb(C_, [(.022, y - .010, np.interp(y, (0, .12), (.056, .034)), .0040), (np.interp(y, (0, .12), (.071, .055)), y + .003, .006, .0040), (.036, y + .010, np.interp(y, (0, .12), (-.058, -.050)), .0036)], .008, sym=True, n=9)
    s.limb(C_, [(0, .06, -.052, .040, .016), (0, .13, -.044, .034, .014)], .02); s.ball(C_, (.036, .140, .008), (.013, .022, .012), .012, sym=True)          # belly drawn in; hips
    s.limb('Skull', [(0, -.120, .024, .056, .054), (0, -.165, .038, .046, .046), (0, -.200, .050, .040, .042)], .022); s.muscle(C_, (.020, -.080, .078), (.022, -.180, .080), .026, .020, k=.014); s.muscle(C_, (.026, -.115, -.020), (.030, -.200, .020), .018, .016, k=.012)
def limbs(s):
    U = lambda t, d=(0, 0, 0): lerp(SH, EL, t) + V(*d); L = lambda t, d=(0, 0, 0): lerp(EL, WR, t) + V(*d)
    s.limb('WingL', [(*SH, .028, .028), (*U(.3), .021, .020), (*U(.7), .0145, .0135), (*EL, .0140)], .016, sym=True); s.muscle('WingL', SH + (.004, -.018, .010), U(.92, (.004, -.010, .002)), .022, .018, k=.009, at=.36, bow=(.004, -.008, .002)); s.muscle('WingL', SH + (.000, .022, .010), EL + (.006, .014, .002), .022, .018, k=.009, at=.38, bow=(-.004, .010, .002)); s.muscle('WingL', SH + (.018, -.004, .024), U(.62, (0, 0, .010)), .022, .012, k=.009, at=.4, wide=(0, 1, 0))
    s.ball('ElbowL', EL + (.002, .008, 0), (.0145, .0155, .0135), .008, sym=True); s.limb('ElbowL', [(*EL, .0128), (*L(.25), .0112, .0102), (*L(.65), .0080, .0074), (*L(.94), .0084), (*WR, .0112, .0100)], .008, sym=True, n=14); s.muscle('ElbowL', EL + (.002, -.012, .004), L(.62), .0115, .0105, k=.005, at=.30, bow=(-.005, -.005, .002)); s.muscle('ElbowL', EL + (.012, .004, .004), L(.70), .0105, .0105, k=.005, at=.28, bow=(.004, .004, .002)); s.limb('ElbowL', [(*L(.40, (-.002, -.006, .006)), .0026), (*L(.75, (-.001, -.005, .007)), .0024), (*(WR + (0, -.004, .009)), .0030)], .004, sym=True)
    s.ball('ArmL', WR, (.0125, .0135, .0115), .008, sym=True); s.ball('ArmL', WR + (.008, .010, .001), (.0095, .0090, .0085), .007, sym=True)
    s.limb('ArmL', [(*WR, .0088), (*(WR + V(.006, -.022, .009)), .0070), (*(WR + V(.010, -.036, .010)), .0082), (*(WR + V(.014, -.056, .006)), .0062), (*(WR + V(.016, -.064, .003)), .0066)], .006, sym=True)          # thumb
    # Each finger: a long hand bone, then two joints, a knuckle at each, thinner and thinner, and bowed by the pull of the skin.
    for F, a, b, w in ((F3, 'FingAL', 'WingTipL', 1.), (F4, 'FingBL', 'FingB2L', .94), (F5, 'FingCL', 'FingC2L', .94)):
        s.limb(a, [(*F[0], .0088 * w), (*lerp(F[0], F[1], .14), .0060 * w), (*lerp(F[0], F[1], .5), .0050 * w), (*lerp(F[0], F[1], .90), .0050 * w), (*F[1], .0072 * w), (*(lerp(F[1], F[2], .12)), .0050 * w), (*lerp(F[1], F[2], .55), .0040 * w), (*lerp(F[1], F[2], .92), .0042 * w), (*F[2], .0058 * w)], .003, sym=True, n=30); s.limb(b, [(*F[2], .0054 * w), (*lerp(F[2], F[3], .12), .0038 * w), (*lerp(F[2], F[3], .6), .0028 * w), (*F[3], .0016)], .002, sym=True)
    s.limb('FingAL', [(*lerp(F2[0], F2[1], .04), .0070), (*lerp(F2[0], F2[1], .5), .0042), (*F2[1], .0052), (*lerp(F2[1], F2[2], .5), .0032), (*F2[2], .0020)], .003, sym=True, n=15)
    # Hind leg: thin, turned out, all hook at the end; the spur that spreads the tail skin.
    s.limb('LegL', [(*HP, .024, .024), (*lerp(HP, KN, .5), .0165, .0175), (*KN, .0105)], .014, sym=True); s.muscle('LegL', HP + (-.010, .008, .010), KN + (-.004, .004, .004), .017, .015, k=.008); s.limb('ShinL', [(*KN, .0108), (*lerp(KN, HE, .3), .0098, .0092), (*lerp(KN, HE, .75), .0060), (*HE, .0074)], .006, sym=True); s.limb('ShinL', [(*(HE + (-.004, .002, 0)), .0050), (*(HE + (-.030, .016, .001)), .0034), (*(HE + (-.060, .024, .004)), .0016)], .003, sym=True)
    s.limb('Tail', [(0, .17, -.01, .015), (0, .225, -.013, .0085), (0, .28, -.015, .0064)], .010); s.limb('Tail2', [(0, .28, -.015, .0062), (0, .385, -.03, .0022)], .003)
    for x, y, l in TOES: p = HE + V(x * .45, .006, -.001); s.limb('ToeL', [(*p, .0062), (*(HE + V(x * .9, y * .5, -.001)), .0046), (*(HE + V(x * 1.2, y, -.006)), .0050), (*(HE + V(x * 1.35, y + l, -.013)), .0040)], .0035, sym=True)
TOES = [((i - 2) * .0085, .026 - .0012 * abs(i - 2), .016) for i in range(5)]
def drape(g):
    # Hide over the trunk: what the muscles leave between them is bridged; the limbs are left as they are.
    from scipy.ndimage import gaussian_filter
    a = g.g; O = [g.org[i] + np.arange(n) * g.step for i, n in enumerate(a.shape)]; k = (smooth(np.abs(O[0]), .135, .095)[:, None, None] * smooth(O[1], .19, .15)[None, :, None]).astype(np.float32); i = np.flatnonzero(np.abs(O[0]) < .16); c = slice(i[0], i[-1] + 1); q = a[c]; b = gaussian_filter(q, .0075 / g.step, truncate=2.2); w = gaussian_filter(q, .020 / g.step, truncate=2.2); a[c] = q + (b - q - np.clip(b - w, 0, None) * .7) * k[c]; return g
def torso(): s = Sculpt(.02); trunk(s); limbs(s); return s
# ---- Head ----------------------------------------------------------------------------------------------------------------------------
EYE = h(.0315, .054, .0105); GAZE = unit(V(.74, -.65, .12)); BALL = .0100; MOUTH = ((.026, -.0230), (.050, -.0215), (.085, -.0205), (.128, -.0205))
def head():
    s = Sculpt(.008); S = 'Skull'; s.ball(S, h(0, .008, .010), (.0460, .0520, .0400), .012); s.limb(S, [(0, -.118, .024, .046, .046), (0, -.165, .038, .042, .043), (0, -.200, .050, .038, .040)], .02); s.ball(S, h(0, -.018, .030), (.028, .030, .024), .02)
    s.limb(S, [(*h(0, .040, .002), .0390, .0270), (*h(0, .070, -.004), .0310, .0205), (*h(0, .100, -.008), .0255, .0155), (*h(0, .120, -.0095), .0200, .0120)], .010); s.limb(S, [(*h(0, .035, .026), .013, .010), (*h(0, .075, .012), .011, .009), (*h(0, .108, .003), .011, .008)], .012)
    s.muscle(S, h(.022, -.012, .044), h(.041, .036, -.006), .026, .013, wide=(0, 1, .3), k=.010, at=.45, bow=(.006, 0, .004)); s.muscle('Jaw', h(.0425, .040, -.006), h(.0330, -.004, -.034), .022, .012, wide=(0, 1, 0), k=.008, at=.45, bow=(.004, 0, 0))          # temple and cheek: it bites through bone
    s.limb(S, [(*h(.0270, .078, -.006), .0046), (*h(.0350, .056, -.009), .0050), (*h(.0410, .026, -.006), .0050), (*h(.0390, .000, .002), .005)], .012, sym=True)
    # Brow over a small deep eye; the snarl folded between nose and eye.
    s.limb(S, [(*h(.0100, .086, .0110), .0056), (*h(.0220, .073, .0195), .0068), (*h(.0350, .052, .0235), .0064), (*h(.0420, .030, .0180), .0045)], .007, sym=True); s.ball(S, EYE + GAZE * .001, (BALL * 1.02,) * 3, .003, op=1, sym=True)
    e1 = unit(np.cross(GAZE, (0, 0, 1))); e2 = np.cross(e1, GAZE); e2 = e2 * np.sign(e2[2])          # lids: a tight wet ring on the ball, the upper one pressed down by the brow
    s.limb(S, [(*(EYE + GAZE * (.0056 - .0010 * sin(a)) + (e1 * cos(a) + e2 * sin(a) * (.84 if sin(a) > 0 else 1.)) * BALL * .90), .0021 + .0007 * max(0, sin(a))) for a in np.linspace(0, 2 * pi, 17)], .002, sym=True, n=34)
    for i in range(3): f = .086 + .0095 * i; s.line([h(.0085, f + .007, .0105 - .0030 * i), h(.0175, f + .004, .0030 - .0020 * i), h(.0250 - .0018 * i, f - .004, -.0050 - .0006 * i)], .0030, .0026)
    # The nose: a horseshoe of thick skin round the nostrils; the leaf (a sheet of its own) stands out of its upper rim.
    s.ball(S, h(0, .118, -.004), (.0180, .0120, .0110), .006); s.limb('Snout', [(*h(.0050, .1300, -.0140), .0030), (*h(.0145, .1270, -.0110), .0034), (*h(.0190, .1220, -.0020), .0034), (*h(.0160, .1180, .0070), .0034), (*h(.0070, .1185, .0110), .0036), (*h(0, .1190, .0115), .0036)], .003, sym=True, n=14); s.ball(S, h(.0068, .1300, -.0030), (.0042, .0080, .0052), .002, op=1, sym=True, axes=(unit((1, .3, .3)), (0, 1, 0), unit((-.3, 0, 1)))); s.limb('Snout', [(*h(0, .1310, -.0080), .0024), (*h(0, .1290, .0040), .0030)], .003)
    # Lips: split below the nose, lifted from the fangs; warts on the chin that feel where the bite goes.
    s.limb(S, [(*h(.0400, .030, -.0165), .0050, .0056), (*h(.0350, .060, -.0155), .0046, .0052), (*h(.0290, .086, -.0115), .0048, .0052), (*h(.0235, .106, -.0078), .0052, .0050), (*h(.0140, .1225, -.0098), .0048, .0046), (*h(.0036, .1280, -.0125), .0040, .0042)], .005, sym=True, n=15)
    s.limb('Jaw', [(*h(.0330, .002, -.0330), .0080, .0110), (*h(.0320, .034, -.0330), .0070, .0085), (*h(.0255, .070, -.0300), .0064, .0072), (*h(.0180, .098, -.0280), .0062, .0064), (*h(.0085, .1140, -.0275), .0062, .0062), (*h(0, .1170, -.0275), .0062, .0062)], .007, sym=True, n=15); s.limb('Jaw', [(*h(0, .010, -.036), .026, .0075), (*h(0, .060, -.0355), .020, .0060), (*h(0, .100, -.0320), .011, .0050)], .010)
    for i in range(5): a = -1.1 + .55 * i; s.ball('Jaw', h(.0085 * sin(a), .1215 - .0010 * abs(i - 2), -.0300 - .0040 * cos(a)), .0030, .0025)
    s.limb(None, [(*h(0, .030, -.0215), .050, .0012), (*h(0, .060, -.0215), .046, .0032), (*h(0, .082, -.0200), .040, .0048), (*h(0, .104, -.0180), .036, .0068), (*h(0, .120, -.0190), .030, .0056), (*h(0, .145, -.0200), .030, .0050)], .0015, op=1, n=14); s.line([h(0, .1330, -.0040), h(0, .1310, -.0100), h(0, .1290, -.0165)], .0036, .0050, sym=False); s.limb(None, [(*h(0, .020, -.0190), .018, .0060), (*h(0, .070, -.0165), .018, .0070), (*h(0, .108, -.0165), .011, .0050)], .004, op=1, n=8); s.limb(None, [(*h(0, .022, -.0260), .018, .0050), (*h(0, .070, -.0260), .015, .0050), (*h(0, .100, -.0250), .008, .0036)], .003, op=1, n=8)
    # Rolled gristle where the ears come out, and the pits before them.
    for t in range(9): a = -2.4 + .6 * t; s.ball(S, EAR0 + V(.021 * sin(a), -.016 * cos(a), .002 - .006 * sin(a)), .0060, .006, sym=True)
    return s
def to_head(P): f = -.200 - P[:, 1]; return P[:, 0], np.where(f < .040, f, .040 + (f - .040) / SHORT), P[:, 2] - .045
def jawness(v): x, f, u = to_head(np.asarray(v, float)); m = np.interp(f, *np.array(MOUTH).T); back = np.clip((.030 - f) / .03, 0, 1); return np.clip((m - .006 * back - u) / (.0008 + .018 * back) * .5 + .5, 0, 1) * smooth(f, -.016, .010)
def head_bones(v): v = np.asarray(v, float); j = jawness(v); c = smooth(v[:, 1], -.150, -.120); n = smooth(np.linalg.norm(v - h(0, .122, .004), axis=1), .024, .012) * (1 - j); return {'Jaw': j * (1 - c), 'Core': c, 'Snout': n * (1 - c), 'Skull': (1 - j) * (1 - c) * (1 - n)}
def ear(sg):
    # A leaf of gristle curled into a horn at its root and opening forward; ribbed across, so that it can fold; nicked by others of its kind.
    ax = EAR1 - EAR0; up = unit(ax); fw = V(.52, -1, .05); fw = unit(fw - up * (fw @ up)); rt = unit(np.cross(fw, up)); rt = rt if rt[0] > 0 else -rt; n, c = 31, 15; P = np.zeros((n, c, 3)); T = np.zeros((n, c)); l = np.linalg.norm(ax); r = np.random.default_rng(5 + (sg > 0))
    for i in range(n):
        t = i / (n - 1); w = float(PchipInterpolator((0, .12, .35, .58, .80, .93, 1), (.018, .028, .0420, .0410, .0270, .0120, .0015))(t)); A = float(np.interp(t, (0, .15, .5, 1), (2.35, 1.75, 1.25, .95))); R = w / sin(min(A, pi / 2)); mid = EAR0 - up * .010 + up * (l + .010) * t + V(.010, .030, 0) * t * t
        for j in range(c):
            v = j / (c - 1) * 2 - 1; a = v * A
            if v > .2: a *= 1 - .20 * smooth(t, .66, .80) * smooth(t, .98, .86) * (v - .2) / .8          # the notch in its outer edge
            for vt, tt, dt, dp in (((.92, .52, .035, .42),) if sg > 0 else ((-.95, .70, .030, .30), (.95, .36, .025, .26))): a *= 1 - dp * np.exp(-((t - tt) / dt) ** 2) * smooth(v * np.sign(vt), .35, .95)
            rib = .0016 * sin(t * 2 * pi * 10.5 + .6 * v) * smooth(t, .14, .26) * smooth(t, .92, .75) * (1 - v * v) ** .5; P[i, j] = mid + rt * R * sin(a) - fw * (R * cos(a) - R * cos(A) * .35 + rib) + up * .010 * (1 - v * v) * (1 - t); T[i, j] = .0048 * (1 - t) * (1 - .5 * abs(v)) + .0016 + .0016 * (abs(v) > .92)
    m = orient(sheet(P * (sg, 1, 1), T)); q = 'L' if sg > 0 else 'R'; e = Sculpt(.004); b = EAR0 + fw * .006
    tr = swept([(*(b - up * .004), .0085, .0028), (*(b + up * .018 + fw * .002), .0080, .0024), (*(b + up * .036 + fw * .001), .0050, .0018), (*(b + up * .050 - fw * .002), .0010, .0008)], 9, rt, 10); tr = (tr[0] * (sg, 1, 1), tr[1] if sg > 0 else tr[1][:, ::-1]); return [Piece('ear', *m, earm, 'Ear' + q, dense=1.4, thin=True), Piece('ear', *tr, earm, 'Ear' + q)]
def leaf():
    # The spear on its nose.
    n, c = 15, 9; P = np.zeros((n, c, 3)); T = np.zeros((n, c))
    for i in range(n):
        t = i / (n - 1); w = float(PchipInterpolator((0, .18, .42, .75, 1), (.0110, .0125, .0145, .0080, .0008))(t)); mid = h(0, .1200, .0085) + V(0, .022 * t * t + .003 * t, .050 * t)
        for j in range(c): v = j / (c - 1) * 2 - 1; P[i, j] = mid + V(w * v, .0050 * v * v - .0022 * np.exp(-(v / .22) ** 2), .0016 * sin(t * 9) * v * v); T[i, j] = .0018 + .0030 * np.exp(-(v / .25) ** 2) * (1 - .6 * t)
    return Piece('leaf', *orient(sheet(P, T)), facem, 'Snout', dense=2.)
# ---- Wings -----------------------------------------------------------------------------------------------------------------------------
def skin_of(P, holes, thick):
    # A membrane from rows of places, both sides and every edge turned; holes: (row, column, half length along, half width) where it has worn or torn through.
    P = P.copy(); n, c = P.shape[:2]; q = np.arange(n * c).reshape(n, c); keep = np.ones((n - 1, c - 1), bool)
    thick = np.broadcast_to(np.asarray(thick, float), (n, c)).copy()
    for i, j, a, b in holes:
        keep[i - 1:i + 2, j - 1:j + 2] = False; o = P[i:i + 2, j:j + 2].mean((0, 1)); du, dv = unit(P[i + 2, j] - P[i - 1, j]), unit(P[i, j + 2] - P[i, j - 1]); ring_ = [(-1, -1), (-1, 0), (-1, 1), (-1, 2), (0, 2), (1, 2), (2, 2), (2, 1), (2, 0), (2, -1), (1, -1), (0, -1)]
        for k, (y, x) in enumerate(ring_): an = np.arctan2(x - .5, y - .5); f = 1 + .10 * sin(k * 1.7 + i); P[i + y, j + x] = o + du * a * cos(an) * f + dv * b * sin(an) * f; thick[i + y, j + x] *= 2.2
    a, b, d, e = q[:-1, :-1][keep], q[:-1, 1:][keep], q[1:, 1:][keep], q[1:, :-1][keep]; f = np.concatenate([np.stack([a, b, d], 1), np.stack([a, d, e], 1)]); v = P.reshape(-1, 3); nn = normals(v, f); N = len(v); E = np.concatenate([f[:, [0, 1]], f[:, [1, 2]], f[:, [2, 0]]]); S = set(map(tuple, E.tolist())); rim = np.array([x for x in S if (x[1], x[0]) not in S]); T = thick.reshape(-1, 1) / 2
    return np.concatenate([v + nn * T, v - nn * T]).astype(np.float32), np.concatenate([f, f[:, ::-1] + N, np.stack([rim[:, 1], rim[:, 0], rim[:, 0] + N], 1), np.stack([rim[:, 1], rim[:, 0] + N, rim[:, 1] + N], 1)]).astype(np.int32)
def rooted(p):
    # What carries the arm itself at a place on it: the skin must be carried by the same where it leaves the arm, all the way from armpit to wrist.
    p = np.asarray(p, float); u = float((p - SH) @ (EL - SH) / ((EL - SH) @ (EL - SH))); l = float((p - EL) @ (WR - EL) / ((WR - EL) @ (WR - EL))); du = np.linalg.norm(p - SH - (EL - SH) * np.clip(u, 0, 1)); dl = np.linalg.norm(p - EL - (WR - EL) * np.clip(l, 0, 1)); e = smooth(du - dl, -.014, .014); core = smooth(u, .10, -.06); a = smooth(l, .93, 1.02); return {'Core': (1 - e) * core, 'Wing': (1 - e) * (1 - core), 'Elbow': e * (1 - a), 'Arm': e * a}
def wing(sg):
    # The hand's three sails, the arm's great one to flank and ankle, the strip before the arm, the one between the legs. Each hangs from its bones like cloth
    # from a line, is drawn into folds that run the way it is pulled, and ends in a bow between two points. Its wounds are its own on each side.
    G = lambda F, n: curve(np.array(F), n); two = lambda a, b, cut: lambda u: {a: 1 - smooth(u, cut - .07, cut + .07), b: smooth(u, cut - .07, cut + .07)}; out = []
    def patch(A, wa, C, wc, cols, bay, sag, seed, folds=3.5, nicks=(), holes=(), far=1.):
        n = len(A); P = np.zeros((n, cols, 3)); W = {}; e = fbm(np.stack([np.linspace(0, 4, cols), np.full(cols, seed), 0 * np.linspace(0, 1, cols)], 1), 3, seed)
        for j in range(cols):
            v = j / (cols - 1); q = lerp(A, C, v); s_ = sin(pi * v); b = 1 - bay * s_ ** .75 * (1 + .30 * e[j]) - sum(d * np.exp(-((v - a) / w) ** 2) for a, w, d in nicks)
            for i in range(n):
                u = i / (n - 1); k = u * b; f = k * (n - 1); i0 = min(int(f), n - 2); p = lerp(q[i0], q[i0 + 1], f - i0); P[i, j] = p + V(0, 0, -sag * s_ * smooth(k, .0, .55) + .0030 * sin(v * pi * 2 * folds) * s_ * smooth(k, .06, .35) * (1 - .4 * k))
                for d, w in ((wa(k), 1 - v), (wc(k), v)):
                    for b_, x in d.items(): W.setdefault(b_, np.zeros((n, cols)))[i, j] += float(x) * w
        out.append((P, W, holes))
    L = sg > 0; a3, a4, a5 = G(F3, 25), G(F4, 25), G(F5, 25); w3, w4, w5 = two('FingA', 'WingTip', .60), two('FingB', 'FingB2', .60), two('FingC', 'FingC2', .58)
    patch(G(F2, 13), lambda k: {'FingA': 1.}, a3[:13], lambda k: {'FingA': 1.}, 5, .04, .003, 1, 1.)
    patch(a3, w3, a4, w4, 15, .17, .020, 2 + 9 * L, 3.5, ((.62, .05, .16),) if L else ((.30, .04, .07),), ((15, 5, .013, .006),) if L else ())
    patch(a4, w4, a5, w5, 15, .15, .024, 5 + 9 * L, 3.5, () if L else ((.45, .045, .30), (.60, .03, .10)), ((17, 9, .010, .007),) if L else ((12, 4, .009, .005),))
    # The arm's sail: rows from the arm's line back to the free edge between the fifth finger and the ankle.
    side = G([SH + (-.012, .020, -.010), V(.064, .060, -.006), V(.052, .125, -.012), lerp(HP, KN, .75) + (0, .004, 0), KN + (.002, .010, 0), HE + (0, 0, .002)], 40); arm = lambda u: {'Core': smooth(u, .66, .44), 'Leg': smooth(u, .44, .66) * smooth(u, .92, .74), 'Shin': smooth(u, .74, .92)}
    n, c = 19, 31; straight = lambda v: lerp(SH, EL, v / .45) if v < .45 else lerp(EL, WR, (v - .45) / .55); top = np.array([straight(v) for v in np.linspace(0, 1, c)]); tip = G([HE, V(.205, .222, -.016), V(.345, .218, .010), F5[3]], c); a5b = G(F5, 40); P = np.zeros((n, c, 3)); W = {k: np.zeros((n, c)) for k in ('Core', 'Wing', 'Elbow', 'Arm', 'Leg', 'Shin', 'FingC', 'FingC2')}; e = fbm(np.stack([np.linspace(0, 5, c), np.full(c, 3. + L), np.zeros(c)], 1), 3, 7); nick = ((.40, .030, .10),) if L else ((.66, .035, .20), (.30, .03, .06))
    at = lambda Q, u: np.array([np.interp(u, np.linspace(0, 1, len(Q)), Q[:, q]) for q in range(3)])
    for j in range(c):
        v = j / (c - 1); s_ = sin(pi * v); b = 1 - .05 * s_ * e[j] - sum(d * np.exp(-((v - a) / w) ** 2) for a, w, d in nick)
        for i in range(n):
            u = i / (n - 1) * b; l, g = at(side, u), at(a5b, u); bt = tip[j]; P[i, j] = (1 - u) * top[j] + u * bt + (1 - v) * l + v * g - ((1 - u) * (1 - v) * top[0] + (1 - u) * v * top[-1] + u * (1 - v) * tip[0] + u * v * tip[-1]); P[i, j, 2] += -.034 * s_ * sin(pi * u * .85) + .0040 * sin(v * pi * 9 + 2 * u) * smooth(u, .1, .5) * s_
            t = 1 - u; w = {'Wing': max(0, 1 - abs(v - .22) / .30), 'Elbow': max(0, 1 - abs(v - .72) / .34), 'Arm': max(0, 1 - abs(v - 1) / .16) * .6}
            for k, x in w.items(): W[k][i, j] += x * t
            for k, x in arm(u).items(): W[k][i, j] += float(x) * (1 - v) ** 1.5 * (.25 + u)
            for k, x in (('FingC', 1 - smooth(u, .5, .66)), ('FingC2', smooth(u, .5, .66))): W[k][i, j] += float(x) * v ** 1.5 * (.15 + u)
            r_ = float(smooth(u, .30, .05)) * (1 - .0 * v); tot = sum(W[k][i, j] for k in W)
            for k in W: W[k][i, j] *= (1 - r_) / max(tot, 1e-6)
            for k, x in rooted(straight(v)).items(): W[k][i, j] += float(x) * r_
    out.append((P, W, ((11, 11, .016, .007),) if L else ((8, 8, .009, .004),)))
    m = 25; pro = np.zeros((7, m, 3)); PW = {k: np.zeros((7, m)) for k in ('Core', 'Wing', 'Elbow', 'Arm')}; t2 = np.array([straight(v) for v in np.linspace(0, 1, m)]); mixed = lambda a, b, t: (lambda n: {k: a[k] * t + b[k] / n * (1 - t) for k in a})(max(sum(b.values()), 1e-6)); lead = G([V(.022, -.104, .022), V(.080, -.112, .040), V(.170, -.100, .052), V(.310, -.128, .064), WR + V(.006, -.030, .009)], m)
    for j in range(m):
        v = j / (m - 1)
        for i in range(7): u = i / 6; pro[i, j] = lerp(lead[j], t2[j], u) - V(0, 0, .010 * sin(pi * u) * sin(pi * v)); [PW[k].__setitem__((i, j), x) for k, x in mixed(rooted(straight(v)), {'Core': max(0, .18 - v) / .18, 'Wing': max(0, 1 - abs(v - .25) / .34), 'Elbow': max(0, 1 - abs(v - .72) / .34), 'Arm': max(0, v - .85) / .15}, float(smooth(u, .45, .92))).items()]
    out.append((pro, PW, ()))
    tl = G([V(0, .165, -.012), V(0, .28, -.016), V(0, .378, -.028)], 15); lg = G([V(.036, .160, -.014), KN + (0, .004, 0), HE + (-.004, .004, 0)], 15); T = np.zeros((15, 11, 3)); TW = {k: np.zeros((15, 11)) for k in ('Tail', 'Tail2', 'Leg', 'Shin')}
    for i in range(15):
        for j in range(11): u, v = i / 14, j / 10; k = u * (1 - .15 * sin(pi * v) - (.10 * np.exp(-((v - .4) / .08) ** 2) if L else 0)); p = lerp(at(tl, k), at(lg, k), v); T[i, j] = p - V(0, 0, .012 * sin(pi * v) * u); q = float(smooth(k, .4, .6)); TW['Tail'][i, j] = (1 - v) * (1 - q); TW['Tail2'][i, j] = (1 - v) * q; TW['Leg'][i, j] = v * (1 - q); TW['Shin'][i, j] = v * q
    out.append((T, TW, ())); return out
def even_(P, W, v):
    # Round a hole the skin's points were moved: each is carried by what carries the skin at the place it stands in now.
    a = P.reshape(-1, 3); m = len(a); b = (v[:m] + v[m:]) / 2; out = {k: x.ravel().copy() for k, x in W.items()}; mv = np.flatnonzero(np.linalg.norm(a - b, axis=1) > 1e-4)
    if len(mv): d, i = cKDTree(a).query(b[mv], k=4); q = 1 / (d + 1e-4) ** 2; q /= q.sum(1, keepdims=True); out = {k: (lambda y: (y.__setitem__(mv, (x.ravel()[i] * q).sum(1)), y)[1])(out[k]) for k, x in W.items()}
    return out
def skins():
    out = []
    for sg, q in ((1, 'L'), (-1, 'R')):
        for i, (P, W, holes) in enumerate(wing(sg)):
            t = np.linspace(.0024, .0014, P.shape[0])[:, None]; v, f = skin_of(P, holes, t); v = v * np.array((sg, 1, 1), np.float32); f = f if sg > 0 else f[:, ::-1]; w = {(k if k in ('Core', 'Tail', 'Tail2') else k + q): np.concatenate([x, x]) for k, x in even_(P, W, v * np.array((sg, 1, 1), np.float32)).items()}; f = f if normals(v, f)[:P[..., 0].size, 2].mean() > 0 else f[:, ::-1]; out.append(Piece(f'skin{i}{q}', v, f, web, (lambda w: lambda _: w)(w), dense=.8))
    return out
# ---- Teeth and claws ---------------------------------------------------------------------------------------------------------------------
def trims():
    out = []; mk = lambda n, m, mat, b, **k: out.append(Piece(n, *m, mat, b, **k)); E = {}; put = lambda b, m: E.setdefault(b, []).append(m)
    for sg, q in ((1, 'L'), (-1, 'R')):
        M = V(sg, 1, 1); mk('eye', orb(EYE * M, GAZE * M, BALL, 20, 13), eyem, 'Skull', dense=1.6); mk('hook', fang((WR + V(.016, -.062, .004)) * M, V(.10, -.80, -.55) * M, .036, .0060, V(0, .22, -.30), 9), hornm, 'Arm' + q); mk('claw', joined(*[fang((HE + V(x * 1.35, y + l, -.013)) * M, V(x * 6, .55, -.8) * M, .026, .0040, V(0, -.42, -.10), 7) for x, y, l in TOES]), hornm, 'Toe' + q)
        up_ = lambda x, f, d, l, w, b='Skull', bend=.10: put(b, fang(h(x, f, -.0185 if b == 'Skull' else -.0255) * M, V(*d) * M, l, w, V(0, bend, 0), 8))
        up_(.0165, .1130, (.10, -.12, -1), .0300, .0046, bend=.14); up_(.0045, .1210, (0, -.1, -1), .0080, .0022); up_(.0092, .1190, (.05, -.1, -1), .0062, .0019); up_(.0130, .1080, (.10, -.05, 1), .0225, .0040, 'Jaw', .12); up_(.0040, .1130, (0, -.1, 1), .0055, .0019, 'Jaw')
        for f, x, l, w in ((.098, .0200, .0080, .0032), (.086, .0228, .0095, .0040), (.072, .0258, .0090, .0044), (.058, .0286, .0070, .0042)): up_(x, f, (.12, 0, -1), l, w); up_(x + .0015, f - .003, (.2, .25, -1), l * .6, w * .7); up_(x - .0035, f - .006, (.08, 0, 1), l * .88, w * .9, 'Jaw')
    for b, m in E.items(): mk('tooth', joined(*m), toothm, b, dense=1.6)
    mk('tongue', swept([(*h(0, .020, -.0290), .013, .004), (*h(0, .070, -.0270), .0115, .0036), (*h(.001, .096, -.0255), .0075, .0028), (*h(.001, .107, -.0265), .0020, .0012)], 9, (1, 0, 0), 10), lambda m: dict(col=mix(srgb('5e3034'), srgb('2c161a'), np.clip(.5 + fbm(m['P'] * 300, 3, 2), 0, 1)), rough=.36, H=.0002 * fbm(m['P'] * 600, 2, 3)), 'Jaw'); return out
def build(size=2048, fine=.0022, layout=True):
    bd = torso(); hs = head(); ps = [Piece.of('fur', drape(bd.field(fine)), bodym, 11800, bd, least=.0005), Piece.of('head', hs.field(.0012), bodym, 6500, head_bones, dense=1.7)] + ear(1) + ear(-1) + [leaf()] + trims() + skins(); return Beast(NAME, B, ps, size, bd, .008, 5) if layout else ps
# ---- What it is made of ------------------------------------------------------------------------------------------------------------------------
def coat(P):
    # Where hair grows: trunk, shoulders, crown and cheeks; it thins out along the upper arm and the thigh. 1 full .. 0 bare.
    x, f, u = to_head(P); n = fbm(P * 26, 3, 5) * .35; hd = P[:, 1] < -.175; ax = np.abs(P[:, 0]); arm = smooth(ax + n * .06, .165, .095); leg = smooth(P[:, 1] + n * .05, .205, .165); face = smooth(f + n * .03 - 1.1 * np.clip(u - .014, 0, None) + .4 * np.clip(ax - .030, 0, None), .046, .026); return np.where(hd, face * smooth(np.linalg.norm(np.stack([ax, P[:, 1], P[:, 2]], 1) - EAR0, axis=1), .020, .030), arm * leg).astype(np.float32)
def lie(P, N):
    # The way the hair lies: back from the face, outward on the shoulder, down the breast.
    P = np.asarray(P, float); return np.stack([np.sign(P[:, 0]) * .16 * smooth(np.abs(P[:, 0]), .05, .10), np.ones(len(P)), -.22 - .35 * np.abs(N[:, 0])], 1)
def cheek(P):
    # Down on the cheeks, brow and chin: 1, thinning to nothing at nose, lips and lids.
    x, f, u = to_head(P); q = np.stack([np.abs(P[:, 0]), P[:, 1], P[:, 2]], 1); return (smooth(f + fbm(P * 40, 2, 9) * .02, .098, .070) * smooth(-P[:, 1], .17, .19) * smooth(np.linalg.norm(q - EYE - GAZE * .004, axis=1), .0125, .0165) * smooth(np.abs(u - np.interp(f, *np.array(MOUTH).T)), .006, .011) * smooth(np.linalg.norm(q - EAR0, axis=1), .018, .026)).astype(np.float32)
def _comb(P, N, fine): return fbm(np.stack([np.cross(N, (0, 1., -.1))[:, 2] * 0 + P[:, 0] * fine + P[:, 2] * fine * .35, P[:, 1] * fine * .09, P[:, 2] * fine], 1), 3, 4)
def bodym(m):
    P, N, cv, ao = m['P'], m['N'], m['cv'], m['ao']; big, mid = fbm(P * 14, 4, 1), fbm(P * 60, 4, 2); fur = coat(P); hd = smooth(-P[:, 1], .175, .20); ck = cheek(P); below = smooth(-N[:, 2], -.1, .7) * (1 - hd); hh, tn, ut = _pelt.hairs(P, N, lie, long=lambda Q: np.where(-Q[:, 1] > .185, .0085, .017), wide=lambda Q: np.where(-Q[:, 1] > .185, .0011, .0017), thick=4., most=22, seed=4, swirl=.45, patch=.02)
    f = mix(srgb('3a312b'), srgb('1b1715'), np.clip(.45 + big * .5 + smooth(N[:, 2], .0, .8) * .25, 0, 1)); f = mix(f, srgb('6a5a4b'), below * .55); f = mix(f, srgb('97836f'), smooth(-P[:, 1] + .03 * fbm(P * 45, 3, 12), .135, .205) * .85); f = f * (1 + .28 * tn + .50 * (ut - .4) + .2 * (hh - .5))[:, None]; f = mix(f, f * .30, smooth(hh, .25, .05) * .8 * (1 - .4 * hd)); s = facem(m); fc = np.maximum(smooth(-P[:, 1], .205, .235), 0); arm = skinm(m); sk = {k: mix(arm[k], s[k], fc) for k in ('col', 'rough', 'H')}; fur = np.maximum(fur, ck * .92)
    return dict(col=mix(sk['col'], f, fur) * np.clip(.46 + .62 * ao, 0, 1.05)[:, None], rough=mix(sk['rough'], .86, fur), H=mix(sk['H'], .0007 * hh * np.where(hd > .5, .55, 1), fur))
def skinm(m):
    # Bare hide over arm, finger and foot: thin, dark, dry; pale only where a joint pushes through.
    P, cv = m['P'], m['cv']; big, n = fbm(P * 12, 3, 1), fbm(P * 90, 3, 2); wr = fbm(P * (320, 320, 320), 3, 6); c = mix(srgb('3b302b'), srgb('221a1a'), np.clip(.45 + big * .7 + n * .35, 0, 1)); c = mix(c, srgb('625045'), np.clip(smooth(cv, .15, .9) * .55, 0, .7)); c = mix(c, srgb('120e0f'), np.clip(smooth(-cv, .05, .7) * .6 + (.7 - m['ao']) * .5, 0, .8)); return dict(col=c, rough=np.clip(.62 + .10 * wr - .08 * smooth(cv, .2, .9), .3, .9), H=.00030 * wr + .0002 * n)
def facem(m):
    P, cv, ao = m['P'], m['cv'], m['ao']; x, f, u = to_head(P); big, n = fbm(P * 24, 3, 1), fbm(P * 150, 3, 2); wr = fbm(P * (420, 260, 420), 3, 6); pore = cells(P * 620, 3)[0]; nose = smooth(np.linalg.norm(P - h(0, .124, .004), axis=1), .034, .020) + (P[:, 2] > .062) * (f > .095); nose = np.clip(nose, 0, 1); c = mix(srgb('8f7668'), srgb('5b463f'), np.clip(.42 + big * .8 + n * .3, 0, 1)); c = mix(c, mix(srgb('7c6056'), srgb('513c38'), np.clip(.42 + big + n * .4, 0, 1)), nose * .85); c = mix(c, srgb('a88d7b'), smooth(cv, .2, 1.) * .35); c = mix(c, srgb('100b0c'), np.clip(smooth(-cv, .05, .6) * .65 + (.75 - ao) * .7, 0, .88))
    um = np.interp(f, *np.array(MOUTH).T); lip = smooth(np.abs(u - um), .009, .004) * smooth(f, .024, .036) * smooth(f, .135, .128); c = mix(c, srgb('3a2122'), lip * .7); ins = lip * smooth(ao, .55, .35); c = mix(c, srgb('5c2a2c'), ins * .8); lid = smooth(np.linalg.norm(np.stack([np.abs(P[:, 0]), P[:, 1], P[:, 2]], 1) - EYE, axis=1), .0150, .0108); c = mix(c, srgb('120d0e'), lid * .85); return dict(col=c, rough=np.clip(.56 + .10 * wr - .26 * nose - .20 * ins - .24 * lip - .22 * lid, .18, .9), H=.00024 * wr - .00010 * pore + .00015 * n)
def earm(m):
    # Outside: hair at the root thinning upward; inside: bare, ruddy, vessels climbing from the root, ribs of gristle across.
    P = m['P']; q = np.stack([np.abs(P[:, 0]), P[:, 1], P[:, 2]], 1); up = unit(EAR1 - EAR0); t = (q - EAR0) @ up / np.linalg.norm(EAR1 - EAR0); n, big = fbm(P * 90, 3, 2), fbm(P * 26, 3, 1); inn = smooth((m['N'] * np.sign(P[:, :1]) * (1, 0, 0) + m['N'] * (0, 1, 1)) @ unit(V(.52, -1, .05)), -.1, .35); c = mix(srgb('5a473d'), srgb('33282a'), np.clip(.4 + big * .7 + n * .4 + .2 * t, 0, 1)); c = mix(c, mix(srgb('a3806f'), srgb('6a4c45'), np.clip(.38 + big * .6 + n * .3 - .1 * t, 0, 1)), inn * .9); c = mix(c, srgb('4a2f2c'), inn * smooth(t, .28, .02) * .8); c = mix(c, srgb('55433b'), smooth(t, .80, 1.02) * .6); hr = _comb(P[:, [0, 2, 1]], m['N'], 600); down = (1 - inn) * smooth(t + n * .2, .55, .15); c = mix(c, srgb('4a3d33') * (1 + .5 * hr)[:, None], down); c = mix(c, srgb('ab8f7d'), smooth(m['cv'], .3, 1.2) * .3); return dict(col=c * np.clip(.5 + .55 * m['ao'], 0, 1.05)[:, None], rough=np.clip(.60 + .1 * n + .15 * down, .3, .9), H=.0003 * hr * down + .0002 * n)
def eyem(m): P = m['P']; q = np.stack([np.abs(P[:, 0]), P[:, 1], P[:, 2]], 1) - EYE; a = q @ GAZE / BALL; return dict(col=mix(srgb('1a1110'), srgb('050405'), smooth(a, .35, .75)), rough=.04)          # all pupil: it hunts in the dark
def hornm(m): P = m['P']; n = fbm(P * (300, 60, 300), 3, 7); return dict(col=mix(srgb('171313'), srgb('5b4d40'), np.clip(.18 + n * .5 + smooth(m['cv'], .1, .8) * .45, 0, 1)), rough=.42 + .12 * n, H=.0001 * n)
def toothm(m): P = m['P']; n = fbm(P * 260, 3, 2); d = np.clip((1 - m['ao']) * 1.4 + n * .3, 0, 1); return dict(col=mix(srgb('a0947a'), srgb('4a3522'), d * .85), rough=.28 + .2 * d, H=.00005 * n)
_ST = None
def _struts():
    global _ST
    if _ST is None: L = [curve(np.array(F), 90) for F in (F2, F3, F4, F5, [SH, EL], [EL, WR], [HP, KN, HE])]; _ST = (cKDTree(np.concatenate(L)), np.concatenate([np.gradient(q, axis=0) for q in L]))
    return _ST
_VE = None
def _veins():
    # In plan (aside, back): every vessel starts on a bone, runs for the trailing edge, forks every few centimetres and ends in threads.
    global _VE
    if _VE is None:
        r = np.random.default_rng(8); pts = []; bones = cKDTree(np.concatenate([curve(np.array(F), 90)[:, :2] for F in (F3, F4, F5, [HP, KN, HE])])); H = lambda *d: np.arctan2(d[1], d[0])
        def grow_(p, a, w, l, deep, aim):
            p = np.array(p, float); fork = r.uniform(.020, .045); run = 0.
            for i in range(int(l / .004)):
                a += r.normal(0, .10) + .06 * np.sin(aim - a); p = p + .004 * V(np.cos(a), np.sin(a), 0)[:2]; run += .004; u = i * .004 / l; pts.append((*p, w * (1 - .75 * u)))
                if run > .03 and bones.query(p)[0] < .0035: return
                if run > fork and deep: g = r.choice((-1, 1)); grow_(p, a + g * r.uniform(.45, .8), w * (1 - .75 * u) * .72, (l - i * .004) * r.uniform(.55, .85), deep - 1, aim + g * .35); a -= g * .18; fork = run + r.uniform(.022, .050)
        for t in (.45, .85): grow_(lerp(SH, EL, t)[:2], H(.05, 1), .0017, .26, 3, H(.05, 1))
        for t in (.22, .55, .86): grow_(lerp(EL, WR, t)[:2], H(.15, 1) - .3 * t, .0017, .30, 3, H(.06, 1))
        for F, sides in ((F3, (-1,)), (F4, (1, -1)), (F5, (1, -1))):
            L = curve(np.array(F), 60)[:, :2]; T = np.gradient(L, axis=0)
            for g in sides:
                for u in (.10, .30, .50, .70): k = int(u * 59); d = np.arctan2(T[k, 1], T[k, 0]); grow_(L[k], d + g * r.uniform(.40, .65), .0013, .17 * (1.05 - .5 * u), 2, d + g * .12)
        Q = np.array(pts); D_ = np.diff(Q, axis=0); ok = np.linalg.norm(D_[:, :2], axis=1) < .006; Q = np.concatenate([Q[:-1][ok] + D_[ok] * t for t in np.linspace(0, 1, 8)]); _VE = (cKDTree(Q[:, :2]), Q[:, 2])
    return _VE
def web(m):
    # Leather a hair thick. Dark and dry along the bones where it is doubled, thinner and ruddier between them; fine elastic threads cross from bone to
    # bone; vessels leave the arm and the fingers and fork toward the free edge, which is pale with wear.
    P = m['P']; q = np.stack([np.abs(P[:, 0]), P[:, 1], P[:, 2]], 1); d, i = _struts()[0].query(q, workers=-1); T = _struts()[1][i]; T = T / np.maximum(np.linalg.norm(T, axis=1, keepdims=True), 1e-9); al = (q * T).sum(1); big, n, fi = fbm(P * 6, 4, 1), fbm(P * 24, 4, 2), fbm(P * 240, 2, 3)
    thin_ = smooth(d, .008, .060); c = mix(srgb('2b2221'), mix(srgb('574840'), srgb('382e2b'), np.clip(.42 + big * 1.0 + n * .25, 0, 1)), thin_); vd, vi = _veins()[0].query(q[:, :2], workers=2); vw = _veins()[1][vi]; back_ = q[:, 1] > np.interp(q[:, 0], (SH[0], EL[0], WR[0]), (SH[1], EL[1], WR[1])); wv = np.maximum(vw * 1.25, .0021); v = np.exp(-(vd / wv) ** 2) * (vw * 1.25 / wv) ** .6 * smooth(d, .003, .009) * back_; v2 = 0 * v; c = mix(c, c * 1.5, smooth(vd / wv, 3.2, 1.2) * (1 - v) * .4 * back_); c = mix(c, srgb('1c0c10'), v * .80); thr = np.sin(al * 2 * pi / .0150 + 5 * n) * smooth(d, .004, .012) * smooth(d, .075, .035); c = c * (1 + .06 * thr * smooth(n, -.25, .25) + .05 * fi)[:, None]
    # folds run out from the wrist over the hand and from the elbow to the flank
    a = q - WR; t = np.arctan2(a[:, 1], a[:, 0]); r = np.linalg.norm(a[:, :2], axis=1); e = q - EL; t2 = np.arctan2(e[:, 1], e[:, 0]); r2 = np.linalg.norm(e[:, :2], axis=1); hand = smooth(q[:, 0], .43, .50); wob = fbm(P * 8, 2, 14); fold = (hand * np.sin(t * 38 + wob * 4) * smooth(r, .03, .10) * smooth(r, .34, .16) + (1 - hand) * np.sin(t2 * 30 + wob * 5) * smooth(r2, .03, .08) * smooth(r2, .26, .10)) * smooth(big, -.35, .15); c = c * (1 + .09 * np.clip(fold, -1, 1))[:, None]
    rim = smooth(m['cv'], .8, 2.5) * smooth(d, .006, .02); c = mix(c, srgb('8a6d5d'), rim * .5); hairy = smooth(q[:, 0], .125, .085) * (q[:, 1] < .19); c = mix(c, srgb('241d1a'), hairy * .8); return dict(col=c, rough=np.clip(.60 + .10 * n + .05 * fi - .06 * smooth(fold, .3, .8) + .08 * (1 - thin_), .4, .92), H=.0009 * v + .00010 * thr * smooth(n, -.25, .25) + .0008 * fold )
# ---- Fur -------------------------------------------------------------------------------------------------------------------------------------
def pelt():
    # Short aligned locks over a dark painted coat, a ruff on neck and shoulder, the shortest down on the face.
    full, hs = torso(), head(); ok = lambda a: lambda P, N: (coat(P) > a) * 1.; k = dict(swirl=.40, patch=.030, uneven=.32); pale = lambda P, N: smooth(-N[:, 2] + .8 * smooth(-P[:, 1], .09, .18), -.05, .6)
    plan = [(full, ((-.17, -.16, -.13), (.17, .20, .11)), 1050, .0080, .027, .0115, 'short', .11, .08, 2, ok(.40)), (full, ((-.13, -.175, -.12), (.13, -.050, .11)), 520, .0082, .042, .0110, 'clump', .22, .28, 3, ok(.5)), (hs, ((-.06, -.200, -.03), (.06, -.13, .11)), 170, .0075, .036, .0100, 'clump', .24, .20, 3, ok(.6)), (full, ((-.06, -.10, -.13), (.06, .10, -.04)), 150, .0085, .034, .0105, 'clump', .16, .20, 3, lambda P, N: (N[:, 2] < -.2) * 1.), (full, ((-.06, .12, -.05), (.06, .20, .04)), 70, .0080, .026, .0100, 'short', .15, .1, 2, ok(.4))]; out = []
    for i, (b, box, n, ap, l, w, cell, lift, droop, segs, keep) in enumerate(plan):
        P, N = _pelt.scatter(b, box, n, keep, ap, 5 + i); lt = pale(P, N) + np.random.default_rng(i).uniform(-.3, .3, len(P)) > .5
        keel = (np.abs(P[:, 0]) < .024) & (P[:, 2] < -.060); lg = np.where(keel, .62, 1.) * l; swings = (P[:, 2] > -.030) & (i in (1, 2))          # on the breastbone it is short and lies still; only the collar swings
        for q, t, nm in ((~lt & swings, '_d', 'ruff'), (lt & swings, '_l', 'ruff'), (~lt & ~swings, '_d', 'down'), (lt & ~swings, '_l', 'down')):
            if q.sum() > 2: out.append(_pelt.grow(b, P[q] - N[q] * .0015, N[q], lie, lg[q], w, lift=lift, droop=droop * (.4 if nm == 'down' else 1), curl=.10, segs=segs, cols=1, cell=cell + t, name=nm, seed=21 + i, clear=.0008, sink=.0014, **k))
    out.append(_pelt.nap(hs, ((-.06, -.285, -.02), (.06, -.18, .10)), 620, lie, long=.0115, wide=.0056, keep=lambda P, N: cheek(P) * .95, apart=.0042, seed=9, segs=2, cell='nap', lift=.14)); cs = {}
    for t, (a, b, c) in (('_d', ('120e0d', '342b26', '5f5145')), ('_l', ('2a221c', '6b5a4b', 'a3907c'))): h_ = dict(root=a, mid=b, tip=c, vary=.40); cs['short' + t] = dict(n_=2, share=1., n=56, tips=4, gather=.35, body=.55, ragged=.5, roots=.10, thick=(2.7, 1.2), **h_); cs['clump' + t] = dict(n_=2, share=1., n=70, tips=3, gather=.55, body=.55, ragged=.5, thick=(2.7, 1.2), **h_)
    cs['nap'] = dict(_pelt.NAP, root='6f5e50', mid='8d7a67', tip='b09c86', vary=.25, n_=1, n=40, tips=4, body=.0, thick=(2.6, 1.2)); return out, _pelt.fur_sheet(cs)
SOFT = [(('ruff',), 'H', dict(size=.07, least=.036, firm=9.))]
STRIKES = dict(
    Bite=dict(socket='Fang', damage=5, reach=1.5, time=(.32, .16, .50), cooldown=.8, advance=.6, radius=.26, weight=1.4, stagger=.2, push=.2),
    Rake=dict(socket='ToeL', damage=6, reach=1.3, time=(.36, .20, .46), cooldown=1.2, advance=.5, radius=.28, weight=1.1, stagger=.3, push=.3, note='stands on the air and strikes with both feet'),
    Lunge=dict(socket='Fang', damage=8, minimum=1.6, reach=3.2, time=(.50, .20, .60), cooldown=2.2, advance=2.2, radius=.28, weight=1.2, stagger=.5, push=.6, note='wings shut, straight in'),
    Buffet=dict(socket='ArmL', damage=4, reach=1.2, time=(.40, .22, .48), cooldown=3., radius=.60, weight=.8, stagger=.7, push=2.4, note='both wings clapped together in front of it'),
    Shriek=dict(socket='Snout', damage=3, minimum=.8, reach=2.1, time=(.62, .50, .60), cooldown=8., radius=1.5, weight=.6, stagger=1.1, push=.4, blockable=False, note='a cry you feel in your teeth'),
    Wheel=dict(socket='WingTipL', damage=6, reach=1.2, time=(.30, .26, .44), cooldown=1.8, radius=.36, weight=1.2, stagger=.4, push=.6, flank=True, note='banks right round on whoever is behind it'))
FRONT = .28
def rig():
    R = Rig(B, {}, [('Tail', J('Tail2'), 160, 9, .05, .5), ('Tail2', (0, .385, -.03), 120, 7, .05, .7), ('EarL', tuple(EAR1), 380, 15, .02, .5), ('EarR', tuple(EAR1 * (-1, 1, 1)), 380, 15, .02, .5)], 'Core', {'Core': (-17, 0, 0), 'Skull': (15, 0, 0), 'Jaw': (5, 0, 0), 'LegL': (32, 0, 0), 'LegR': (32, 0, 0), 'ShinL': (-14, 0, 0), 'ShinR': (-14, 0, 0)}); T0 = .30
    def C(n, L, keys=None, layer=None, **k):
        # It rides on its wings: the body lies about its own middle, no lower, however it is posed; only the dead one is let down.
        if n not in ('Death', 'Dead'): f = layer; layer = lambda u: (lambda a: {**a, 'Body': np.asarray(a.get('Body', (0, 0, 0)), float) + (0, 0, LIFT)})(f(u) if f else {})
        return R.clip(n, L, keys, layer, **k)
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
    sn = {**st, 'Core': (-30, 0, 30), 'Skull': (50, 0, 0), 'Jaw': (26, 0, 0), 'Body': (0, .04, -.50)}
    def lame(u):
        # One wing beats fast and shallow to hold it up, the other hangs half shut from the shoulder and only twitches; it sinks between the strokes.
        c = beat(u * 6, .55, 26, .12); h_ = wings(-34 + 6 * sin(2 * pi * u * 2), .42 + .06 * sin(2 * pi * u * 4), 10, .25, 'R'); c.update(h_); c['Body'] = V(0, 0, -.020 * cos(2 * pi * u * 6) - .035 * cos(2 * pi * u * 2)); return c
    C('Stunned', 1.5, {'Body': {.4: at(.09, .04, -.56), .75: at(0, .06, -.46), 1.1: at(-.07, .04, -.56)}, 'Core': {.4: (-34, 6, 44), 1.1: (-26, -6, 16)}, 'Skull': {.5: (54, 18, 10), 1.1: (48, -20, -22)}, 'EarL': {.3: at(-40, 0, 10), 1.2: at(-46, 0, 6)}, 'EarR': {.3: at(-52, 0, -10), 1.2: at(-40, 0, -6)}}, lame, loop=True, base={**sn, 'EarL': (-44, 0, 8), 'EarR': (-46, 0, -8)})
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
    a, q, e, L = T('Bite'); w = warp(L, [(0, 0), (a * .45, .42), (a * .95, .52), (a + q, 1.1), (L, 3)]); blow('Bite', {'Body': {a * .65: at(0, .16, .17), a - .03: at(0, .15, .18), a + q * .5: at(0, -.22, -.05), e + .08: at(0, -.18, -.04)}, 'Core': {a * .65: v('Core', (-38, 0, 0)), a - .03: v('Core', (-40, 0, 0)), a + q * .5: v('Core', (30, 0, 0)), e + .1: v('Core', (16, 0, 0))}, **{'Leg' + g: {a * .7: at(-30, 0, 0), a + q * .6: v('LegL', (0, 0, 0))} for g in 'LR'}, 'Skull': {a * .65: v('Skull', (6, 0, 0)), a + q * .4: v('Skull', (-22, 0, 10)), e + .05: v('Skull', (-2, 0, -14))}, 'Jaw': {a * .7: at(44, 0, 0), a + q * .3: at(46, 0, 0), a + q * .7: at(-3, 0, 0), e + .12: at(0, 0, 0)}}, w)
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
SHOTS = [((-1.8, -3, 1.4), (0, .02, .03), 1.75), ((-4, -.01, .4), (0, 0, .06), 1.1), ((0, -4, .3), (0, 0, .06), 1.75), ((-1.5, -2.4, .5), (0, -.24, .11), .40), ((1.6, 3, 1.6), (0, .02, .03), 1.75), ((0, .3, 4), (0, .02, 0), 1.75)]
RINGS = [(EYE * (s, 1, 1), .012, GAZE * (s, 1, 1)) for s in (1, -1)]
