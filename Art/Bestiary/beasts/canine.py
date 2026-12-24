# The hounds' common ancestor: a wolf. One set of anatomy that takes joints and proportions; Hollow, Alpha and Shadow are three of it.
# Metres at the family's scale; faces -Y, its left is +X. Bones are named as they always were, so every clip of the family fits.
import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'forge'))
from forge import *
import pelt as _pelt
from types import SimpleNamespace as NS
HAIRS = {}
def table(rows):
    B = {}
    for k, at, up in rows:
        B[k] = (V(*at), up)
        if k.endswith('L') and at[0] > 0: B[other(k)] = (V(*at) * (-1, 1, 1), other(up) if up.endswith('L') else up)
    return B
TOES = ((-.0345, .012, .043), (-.0118, -.004, .061), (.0118, -.004, .061), (.0345, .012, .043))          # across, back, how long


class Dog:
    def __init__(s, B, pitch=12., **shape):
        # shape: how it departs from a lean wolf. g girth of the muscles, bone thickness of the limbs, cage the sections of the chest, and so on.
        s.B = B; s.gall = None; a = radians(pitch); s.HF, s.HU = unit((0, -cos(a), -sin(a))), unit((0, -sin(a), cos(a))); s.HA = ((1, 0, 0), s.HF, s.HU); s.O = B['Skull'][0]
        d = dict(g=1., bone=1., paw=1., neck=1., cage=None, loin=(.052, .044), head=1., jaw=1., temple=0., muzzle=1., ribs=1., sunk=1., ears=1., tail=1., hollows=1., snarl=1., stop=1., dead={}, tell=1., fade=.0, pale=.0, scowl=0., rake=.030, rib=1., belly=.500, wounds=(), face=None, torn=(), tail_r=(.026, .019, .014, .010, .004)); d.update(shape); s.p = NS(**d); s._t = None; s.eye = s.h(.0425, .0895, .0180); s.eye_r = .0140 * s.p.head; s.gaze = unit(s.HF * .80 + V(.60, 0, .08))
    def J(s, k): return s.B[k][0]
    def h(s, x, f, u):
        # A place on the head: to its left, forward from the skull joint, up; muzzle stretches only what lies before the eyes.
        k = s.p.head; f = f if f < .10 else .10 + (f - .10) * s.p.muzzle; return s.O + V(x * k, 0, 0) + s.HF * f * k + s.HU * u * k
    def hr(s, *r): return tuple(x * s.p.head for x in r)
    def to_head(s, P): q = P - s.O; k = s.p.head; f = (q @ s.HF) / k; f = np.where(f < .10, f, .10 + (f - .10) / s.p.muzzle); return P[:, 0] / k, f, (q @ s.HU) / k
    # ---- The trunk -------------------------------------------------------------------------------------------------------------------
    def cage(s, y): c = np.asarray(s.p.cage, float); return [np.interp(y, c[:, 0], c[:, i]) for i in (1, 2, 3)]          # its top, its bottom, half its width
    def trunk(s):
        if s._t is not None: return s._t.copy()
        t = Sculpt(.03); c = np.asarray(s.p.cage, float); ow = lambda y: 'Withers' if y < -.02 else 'Spine'
        for a in range(len(c) - 1):          # an egg on its point: broad above, a keel below
            q = [(0, y, lerp(b, z, .60), w, (z - b) * .40) for y, z, b, w in c[a:a + 2]]; r = [(0, y, lerp(b, z, .28), w * .62, (z - b) * .285) for y, z, b, w in c[a:a + 2]]; o = ow(c[a:a + 2, 0].mean()); t.limb(o, q, .012 if a else .03); t.limb(o, r, .035)
        w, hh = s.p.loin; y1 = c[-1, 0]; zt = c[-1, 1]; cr = s.J('Croup'); t.limb('Spine', [(0, y1 - .03, zt - .055, c[-1, 3] * .92, .056), (0, y1 + .05, zt - .046, w * 1.02, hh), (0, y1 + .12, zt - .044, w, hh)], .03); t.limb('Croup', [(0, y1 + .10, zt - .044, w, hh), (0, cr[1] + .02, cr[2] - .022, w * .98, hh * 1.12), (0, cr[1] + .085, cr[2] - .018, w * .75, hh * .85), (0, cr[1] + .13, cr[2] - .014, .024, .024)], .03)
        yb, zb = c[-2, 0], c[-2, 2]; t.limb('Spine', [(0, yb - .04, zb + .030, .038, .022), (0, lerp(yb, cr[1], .45), lerp(zb, s.p.belly, .62), .034, .018), (0, cr[1] - .05, s.p.belly + .018, .034, .020)], .022); s._t = t; return t.copy()
    def rib(s, i, n=14, lift=0., span=(.10, .86)):
        # One rib of eleven, from the backbone round to where its gristle turns to the breastbone: (points, 1 = left).
        c = np.asarray(s.p.cage, float); y0 = c[0, 0] + .055 + (c[-1, 0] - c[0, 0] - .035) * i / 10; t = np.linspace(*span, n); long = 1 - .42 * max(0, (i - 7) / 3); t = t[0] + (t - t[0]) * long; a = t * pi; y = y0 + (s.p.rake * .8 + (.043 + s.p.rake) * i / 10) * np.sin(np.clip(t * 1.25, 0, 1) * pi / 2) - .050 * np.clip((t - .72) / .28, 0, 1) ** 1.5 * (i < 9); z, b, w = s.cage(y); P = np.stack([w * 1.35 * np.sin(a) + .004, y, (z + b) / 2 + (z - b) / 2 * np.cos(a) * 1.1], 1); q, m = s.trunk().on(P, 9); return q + m * lift, m
    def torso(s, x):
        g, q = s.p.g, s.p; c = np.asarray(q.cage, float); x.P, x.G, x.B = map(list, (s.trunk().P, s.trunk().G, s.trunk().B)); W, C, S = s.J('Withers'), s.J('Croup'), s.J('Spine')
        # The backbone under the hide: a row of knuckles, close together at the withers, broad over the loin.
        top = lambda y: float(np.interp(y, [c[0, 0], *c[1:, 0], C[1] + .02, C[1] + .12], [c[0, 1], *c[1:, 1], C[2] + .024, C[2] + .008])) + .004
        for y in np.arange(c[1, 0], C[1] + .09, .0265): x.ball('Withers' if y < -.02 else 'Spine' if y < C[1] - .1 else 'Croup', (0, y, top(y) + .002 * q.hollows - .0085), (.0100, .0142, .017), .018)
        x.muscle('Spine', (.026, C[1] - .02, C[2] + .012), (.030, W[1] + .06, W[2] + .010), .022 * g, .017 * g, sym=True, k=.018)
        # Breast: two muscles from the breastbone to the arms, the keel between them.
        sh, el = s.J('ShoulderL'), s.J('ForeL'); yb = c[1, 0]; zb = c[1, 2]
        x.muscle('Withers', (.012, sh[1] + .012, sh[2] - .012), (sh[0] - .012, sh[1] + .055, sh[2] - .075), .034 * g, .024 * g, k=.018, wide=(0, 0, 1)); x.muscle('Withers', (.014, yb + .015, zb + .030), (el[0] - .022, el[1] - .005, el[2] + .035), .030 * g, .022 * g, k=.018, wide=(0, 1, 0)); x.ball('Withers', (0, sh[1] - .002, sh[2] - .012), (.017 * g, .020, .026), .02)
        # The broad muscle of the back that draws the arm: a thin sheet from the ribs to the armpit.
        x.muscle('Withers', (s.cage(.03)[2] * .86, .03, W[2] - .075), (el[0] - .010, el[1] + .02, el[2] + .065), .050 * g, .012 * g, wide=(0, .4, 1), k=.022, at=.35)
        x.muscle('Withers', (.014, -.02, W[2] - .010), (.046, sh[1] + .085, W[2] - .022), .040 * g, .016 * g, k=.022, wide=(0, 1, .2))
    def neck(s, x):
        q = s.p; g = q.neck; W, N, K, O, sh = (s.J(k) for k in ('Withers', 'Nape', 'Crest', 'Skull', 'ShoulderL')); mid = lerp(N, K, .5)
        # Deep where it leaves the chest and tapering to the skull; not a pipe.
        x.limb('Withers', [(0, W[1] + .01, W[2] - .070, .066 * g, .080 * g), (0, W[1] - .06, W[2] - .078, .069 * g, .096 * g), (0, N[1] + .02, N[2] - .070, .062 * g, .096 * g)], .04); x.limb('Nape', [(0, N[1] + .01, N[2] - .064, .060 * g, .094 * g), (0, mid[1], mid[2] - .052, .050 * g, .072 * g), (0, K[1], K[2] - .038, .046 * g, .058 * g)], .035); x.limb('Crest', [(0, K[1] + .01, K[2] - .036, .046 * g, .058 * g), (0, lerp(K, O, .6)[1], lerp(K, O, .6)[2] - .026, .046 * g, .052 * g), (*(O + s.HF * -.012 + s.HU * -.008), .044 * q.head, .046 * q.head)], .03)
        x.muscle('Nape', (.018, W[1] - .02, W[2] + .012), (.024, O[1] + .035, O[2] + .022), .026 * g, .024 * g, k=.022, bow=(0, 0, .010 * g))                                      # the crest of the neck
        x.muscle('Nape', sh + (-.004, .010, .030), s.h(.045, -.022, -.010), .040 * g, .018 * g, wide=(0, 1, 1), k=.030, bow=(.006, 0, 0), at=.35)                        # from the arm to behind the ear
        x.muscle('Nape', (.012, sh[1] + .010, sh[2] + .030), s.h(.034, -.005, -.062), .016 * g, .016 * g, k=.014)                                                       # from the breastbone to the jaw
        x.limb('Nape', [(0, sh[1] + .015, sh[2] + .045, .015), (0, lerp(sh, K, .55)[1] - .004, lerp(sh, K, .5)[2] - .012, .017 * g), (*s.h(0, .015, -.078), .017)], .012)      # windpipe
    # ---- Forehand --------------------------------------------------------------------------------------------------------------------
    def foreleg(s, x):
        g, b = s.p.g, s.p.bone; bl, sh, el, wr, to = (s.J(k) for k in ('BladeL', 'ShoulderL', 'ForeL', 'PawL', 'ToeL')); back = bl + (.014, .075, -.055); out = V(.010, 0, 0)
        # Shoulder blade: a long triangle lying on the ribs, its top edge above the backbone, its spine a ridge between two muscles.
        x.limb('BladeL', [(*(bl + (.004, .012, .002)), .030, .010), (*(lerp(bl, sh, .28) + V(.004, .020, 0)), .044, .012), (*(lerp(bl, sh, .6) + V(.005, .014, 0)), .034, .013), (*(sh + (.002, .008, .012)), .022, .016)], .022, wide=(0, 1, .55), sym=True); x.limb('BladeL', [(*(bl + (.000, -.016, .004)), .009), (*(bl + (.002, .018, .002)), .0095), (*(bl + (.004, .048, -.020)), .009)], .012, sym=True)
        x.muscle('BladeL', bl + (.010, -.020, -.012), sh + (.004, -.004, .018), .028 * g, .018 * g, wide=(0, 1, .5), k=.022, bow=(.005 * g, -.010, 0), at=.5); x.muscle('BladeL', bl + (.012, .034, -.022), sh + (.008, .020, .012), .040 * g, .020 * g, wide=(0, 1, .5), k=.022, bow=(.011 * g, .016, .004), at=.45)
        x.limb('BladeL', [(*(bl + (.012, .004, -.006)), .0060), (*(lerp(bl, sh, .5) + V(.015 * g + .001, .008, 0)), .0050), (*(sh + (.008, .006, .032)), .0055)], .018, sym=True)
        x.limb('BladeL', [(*(lerp(bl, back, .45) + V(-.006, 0, -.014)), .040, .014), (*(lerp(bl, el, .45) + V(.000, .012, .020)), .058 * g, .024), (*(lerp(sh, el, .55) + V(-.004, .022, .034)), .046 * g, .024), (*(el + (-.004, .012, .030)), .024, .020)], .024, wide=(0, 1, .35), sym=True)
        # Upper arm, with the great three-headed muscle filling the corner between blade and elbow.
        x.ball('ShoulderL', sh + (.006, -.004, 0), (.023 * b, .024 * b, .026 * b), .018, sym=True); x.limb('ShoulderL', [(*sh, .026 * b, .028 * b), (*lerp(sh, el, .5), .021 * b, .024 * b), (*el, .023 * b, .025 * b)], .016, sym=True)
        x.muscle('ShoulderL', back + (.006, -.034, -.012), el + (.004, .024, .020), .050 * g, .027 * g, wide=(0, 1, .5), k=.020, at=.50, bow=(.012 * g, .010, .0)); x.muscle('ShoulderL', lerp(bl, sh, .72) + V(.018, .030, 0), el + (.010, .016, .010), .026 * g, .018 * g, wide=(0, 1, .3), k=.009, at=.45, bow=(.012 * g, .002, 0)); x.muscle('ShoulderL', sh + (.012, .010, .022), lerp(sh, el, .72) + (.014, -.004, 0), .021 * g, .015 * g, wide=(0, 1, 0), k=.010, at=.4); x.muscle('ShoulderL', sh + (-.004, -.012, .010), el + (-.004, -.022, -.020), .021 * g, .020 * g, k=.012, bow=(0, -.012 * g, 0))
        # Elbow, its point behind; forearm heavy above and all sinew below; a wrist that is a joint, with the stopper pad behind it.
        x.limb('ForeL', [(*(el + (0, .024, .032) * V(1, b, b)), .0115 * b, .0125 * b), (*(el + (0, .016, .0)), .016 * b, .018 * b)], .010, sym=True); L = lambda t, d=(0, 0, 0): lerp(el, wr, t) + V(*d)
        x.limb('ForeL', [(*el, .0235 * b, .0275 * b), (*L(.25), .0215 * b, .0255 * b), (*L(.60), .0145 * b, .0175 * b), (*L(.84), .0140 * b, .0155 * b), (*wr, .0195 * b, .0180 * b)], .012, sym=True)
        x.muscle('ForeL', el + (.010, -.014, .018), L(.86, (.004, -.010, 0)), .019 * g * b, .021 * g * b, k=.008, at=.26, bow=(.004, -.007, 0)); x.muscle('ForeL', el + (-.006, .014, .004), L(.90, (0, .012, 0)), .017 * g * b, .019 * g * b, k=.008, at=.24, bow=(0, .004, 0)); x.muscle('ForeL', el + (.014, .006, .004), L(.80, (.010, .004, 0)), .012 * g * b, .015 * g * b, k=.006, at=.28)
        x.limb('ForeL', [(*L(.55, (.004, .016 * b, 0)), .0050), (*L(.82, (.002, .0175 * b, 0)), .0046), (*(wr + (.002, .021 * b, .012)), .0060)], .006, sym=True)
        x.ball('PawL', wr + (0, -.004, .004), (.0225 * b, .0195 * b, .0205 * b), .010, sym=True); x.ball('PawL', wr + (.004, .021 * b, -.010), (.0105 * b, .0105 * b, .0135 * b), .007, sym=True); x.limb('PawL', [(*wr, .0205 * b, .0170 * b), (*lerp(wr, to, .55), .0215 * b, .0155 * b), (*to, .0280 * s.p.paw, .0190 * s.p.paw)], .012, sym=True)
        for d in (-.010, .003, .015): x.limb('PawL', [(*(wr + (d * .7 * b, -.013 * b, -.018)), .0040), (*(to + (d * 1.3 * b, -.010 * b, .010)), .0046)], .006, sym=True)
        x.limb('PawL', [(*(wr + (-.018 * b, .004, -.038)), .0085 * b), (*(wr + (-.023 * b, -.012, -.052)), .0070 * b)], .006, sym=True)          # the dewclaw's toe
        s.foot(x, 'ToeL', to, s.p.paw)
    def foot(s, x, b, c, k):
        # Four toes, each arched over its knuckle down onto its own pad; the web set back; the heel pad a three-lobed cushion. c stands .050 above the floor.
        z0 = c[2] / k
        for X, y, l in TOES:
            a = c + V(X * .46, y * .4 + .012, .004) * k; n = c + V(X * .92, y - l * .40, .006) * k; m = c + V(X * 1.06, y - l * .70, -.012) * k; e = c + V(X * 1.10, y - l * .98, -z0 + .0165) * k
            x.limb(b, [(*a, .0150 * k, .0190 * k), (*n, .0150 * k, .0190 * k), (*m, .0142 * k, .0170 * k), (*e, .0112 * k, .0125 * k)], .0095, sym=True, n=11); x.ball(b, n + V(0, -.001, .005) * k, V(.0118, .0130, .0120) * k, .008, sym=True); x.ball(b, m + V(0, -.002, .003) * k, V(.0112, .0110, .0105) * k, .006, sym=True)
            x.ball(b, c + V(X * 1.08, y - l * .80, -z0 + .0095) * k, V(.0125, .0175, .0100) * k, .004, sym=True)
        for X, y in ((-.0238, .006), (0, -.006), (.0238, .006)): x.limb(None, [(*(c + V(X * .95, y - .012, .028) * k), .0008 * k, .003 * k), (*(c + V(X * 1.02, y - .036, .012) * k), .0016 * k, .009 * k), (*(c + V(X * 1.08, y - .062, -z0 + .020) * k), .0030 * k, .018 * k)], .003, op=1, sym=True, n=7)
        x.limb(b, [(*(c + V(-.020, .010, -z0 + .0130) * k), .0140 * k, .0150 * k), (*(c + V(0, -.006, -z0 + .0135) * k), .0185 * k, .0165 * k), (*(c + V(.020, .010, -z0 + .0130) * k), .0140 * k, .0150 * k)], .010, sym=True, n=9); x.limb(b, [(*(c + V(0, .014, .000) * k), .0310 * k, .0200 * k), (*(c + V(0, -.012, -.014) * k), .0350 * k, .0200 * k), (*(c + V(0, -.030, -.024) * k), .0300 * k, .0120 * k)], .014, sym=True, n=5)
    def claws(s, l=.030, w=.0066):
        out = []; k = s.p.paw
        for sg in (1, -1):
            for b, c in (('Toe', s.J('ToeL')), ('Pad', s.J('PadL') + s.hindfoot)):
                for X, y, L in TOES:
                    m = V(sg, 1, 1); p = (c + V(X * 1.10, y - L * .98, -c[2] / k + .0185) * k) * m; d = unit((X * 1.2 * sg, -1, -.16)); q = l * k * (.92 if abs(X) > .02 else 1.); up = V(0, 0, 1); out.append((b + 'LR'[sg < 0], swept([(*(p - d * q * .30), w * k * .80, w * k), (*(p + d * q * .12 + up * .0022 * k), w * k * .82, w * k * 1.12), (*(p + d * q * .48 + up * .0004 * k), w * k * .60, w * k * .84), (*(p + d * q * .80 - up * .0066 * k), w * k * .32, w * k * .44), (*(p + d * q * .98 - up * .0128 * k), .0007, .0009)], 9, (1, 0, 0), 9)))
            wr = s.J('PawL'); m = V(sg, 1, 1); p = (wr + (-.024 * s.p.bone, -.014, -.055)) * m; d = unit((-.25 * sg, -.65, -.75)); out.append(('Paw' + 'LR'[sg < 0], swept([(*(p - d * .006), .0042, .0050), (*(p + d * .006), .0036, .0046), (*(p + d * .016 + (0, .003, 0)), .0006, .0008)], 7, (1, 0, 0), 5)))
        return out
    # ---- Hindquarters ----------------------------------------------------------------------------------------------------------------
    hindfoot = V(0, .010, .012)
    def hindleg(s, x):
        g, b = s.p.g, s.p.bone; C, hp, kn, hk, he, pd = (s.J(k) for k in ('Croup', 'HaunchL', 'CalfL', 'HockL', 'HeelL', 'PadL')); il = V(.050, C[1] - .058, C[2] + .010); isc = V(.034, C[1] + .110, C[2] - .036)
        # The basin shows: hip bones, seat bones and the slope between them.
        x.ball('Croup', il, (.013, .026, .013), .012, axes=(unit((1, .35, 0)), unit((-.35, 1, -.15)), (0, 0, 1)), sym=True); x.ball('Croup', isc, (.012, .015, .013), .012, sym=True); x.limb('Croup', [(*(il + (0, .02, -.004)), .012), (*(lerp(il, isc, .55) + V(-.004, 0, .010)), .013), (*isc, .012)], .018, sym=True)
        x.limb('HaunchL', [(*hp, .028 * b, .034 * b), (*lerp(hp, kn, .5), .025 * b, .031 * b), (*kn, .023 * b, .026 * b)], .018, sym=True); x.limb('HaunchL', [(*(lerp(il, isc, .5) + V(.006, .006, -.028)), .066, .020), (*(lerp(hp, kn, .35) + V(.004, .022, 0)), .070 * (.5 + .5 * g), .024 * g), (*(lerp(hp, kn, .72) + V(.000, .022, 0)), .046, .021), (*(kn + (0, .012, .004)), .026, .019)], .022, wide=(0, 1, -.15), sym=True); x.ball('HaunchL', hp + (.014, .008, .006), (.015, .020, .020), .014, sym=True)
        # Buttock over the hip; the front of the thigh, tight to the knee; the broad hamstring behind, flat, with a groove between.
        x.muscle('HaunchL', il + (.002, .020, -.006), hp + (.018, .022, -.030), .038 * g, .017 * g, wide=(0, 1, .2), k=.016, bow=(.010, 0, 0)); x.muscle('HaunchL', il + (.006, .004, -.030), kn + (.006, -.010, .020), .036 * g, .023 * g, wide=(0, 1, .5), k=.013, at=.50, bow=(.010 * g, -.012 * g, 0)); x.muscle('HaunchL', isc + (.014, -.008, -.010), kn + (.008, .040, -.020), .046 * g, .020 * g, wide=(0, 1, -.35), k=.013, at=.44, bow=(.016 * g, .010, 0)); x.muscle('HaunchL', isc + (.004, .008, -.010), kn + (-.004, .066, -.044), .024 * g, .020 * g, wide=(0, 1, 0), k=.011, at=.36, bow=(.002, .014 * g, 0)); x.muscle('HaunchL', (.022, hp[1] - .005, hp[2] - .015), kn + (-.014, .025, .010), .042 * g, .020 * g, wide=(0, 1, 0), k=.015)
        # The fold of skin from the flank to the knee.
        x.muscle('Spine', (.040, C[1] - .110, s.p.belly + .050), kn + (-.004, -.006, .045), .020, .008, wide=(0, 1, .4), k=.018)
        # Knee cap and shin; calf high up and the heel string standing off it, with a hollow between; the point of the hock.
        T = lambda t, d=(0, 0, 0): lerp(kn, hk, t) + V(*d); ax = unit(hk - kn); bk = unit(V(0, 1, 0) - ax * ax[1])
        x.ball('CalfL', kn + (.001, -.013, .004), (.0165 * b, .0155 * b, .0205 * b), .010, sym=True); x.limb('CalfL', [(*kn, .0205 * b, .0240 * b), (*T(.30), .0180 * b, .0215 * b), (*T(.70), .0135 * b, .0150 * b), (*hk, .0165 * b, .0180 * b)], .012, sym=True)
        pt = hk + V(0, .024, .022) * b; x.muscle('CalfL', kn + (.002, .040, -.004), T(.72) + bk * .026 * b, .025 * g, .022 * g, wide=(0, 1, 1), k=.008, at=.30, bow=bk * .010 * g); x.muscle('CalfL', kn + (.010, .002, -.012), T(.80, (.005, -.004, -.004)), .015 * g, .016 * g, k=.007, at=.28); x.limb('CalfL', [(*(T(.42) + bk * .030 * b), .0085 * b), (*(T(.72) + bk * .027 * b), .0060 * b), (*pt, .0080 * b)], .006, sym=True)
        x.limb('HockL', [(*pt, .0105 * b, .0115 * b), (*(hk + (0, .010, .004)), .0160 * b, .0180 * b)], .008, sym=True); x.ball('HockL', hk + (0, -.004, .000), (.0190 * b, .0175 * b, .0185 * b), .010, sym=True); x.limb('HockL', [(*hk, .0175 * b, .0185 * b), (*lerp(hk, he, .35), .0155 * b, .0165 * b), (*lerp(hk, he, .8), .0175 * b, .0155 * b), (*he, .0215 * b, .0175 * b)], .010, sym=True); x.limb('HockL', [(*(pt + (0, .002, -.012)), .0060), (*(lerp(hk, he, .5) + V(0, .0165 * b, 0)), .0048), (*(he + (0, .016 * b, .008)), .0062)], .006, sym=True)
        for d in (-.009, .009): x.limb('HockL', [(*(lerp(hk, he, .25) + V(d * .8 * b, -.012 * b, 0)), .0042), (*(he + (d * 1.3 * b, -.013 * b, .006)), .0046)], .006, sym=True)
        k = s.p.paw * .93; x.limb('HeelL', [(*he, .0215 * b, .0175 * b), (*(pd + (0, .014, .014)), .0270 * k, .0175 * k)], .012, sym=True); s.foot(x, 'PadL', pd + s.hindfoot, k)
    def tail(s, x):
        k = [s.J(b) for b in ('Tail', 'Tail2', 'Plume', 'Plume2')]; e = k[3] + (k[3] - k[2]) * 1.0; q = k + [e]; r = [a * s.p.tail for a in s.p.tail_r]; ow = ('Tail', 'Tail2', 'Plume', 'Plume2'); x.limb('Tail', [(*(q[0] + unit(q[0] - q[1]) * .035), r[0] * 1.15), (*q[0], r[0])], .022); s.tip = e
        for i in range(4): x.limb(ow[i], [(*q[i], r[i]), (*q[i + 1], r[i + 1])], .010)
        P = curve(np.array(q), 60); g = np.linalg.norm(np.diff(P, axis=0), axis=1).sum(); n = int(g / .030)
        for i, p in enumerate(curve(np.array(q), n)): u = i / (n - 1) * 4; j = min(3, int(u)); x.ball(ow[j], p, float(np.interp(u, range(5), r)) * 1.05 + .0004, .010)
    # ---- The head --------------------------------------------------------------------------------------------------------------------
    MOUTH = ((.066, -.050), (.10, -.045), (.16, -.041), (.24, -.036))          # the line of the lips: forward, up
    def head(s, x):
        h, hr, S, q, A = s.h, s.hr, 'Skull', s.p, s.HA; k = q.head; j = q.jaw; L = lambda b, P, r=.012, **o: x.limb(b, [(*h(*p[:3]), *(a * k for a in p[3:])) for p in P], r * k, **o); M = lambda b, p, e, w, t, r=.012, **o: x.muscle(b, h(*p), h(*e), w * k, t * k, k=r * k, **{'wide': (0, 1, 0), **o})
        # Brain case, the keel along it, brow, the wedge of the muzzle.
        x.ball(S, h(0, .012, .022), hr(.050, .066, .046), .02 * k, axes=A); L(S, [(0, -.062, .046, .011), (0, -.02, .068, .0065), (0, .04, .068, .0075), (0, .075, .056, .010)], .018); x.ball(S, h(0, -.058, .030), hr(.024, .018, .022), .02 * k, axes=A)
        L(S, [(0, .035, .036, .046, .030), (0, .085, .024, .043, .030), (0, .118, .008, .040, .031)], .02); L(S, [(0, .105, .002, .0405, .0360), (0, .145, -.006, .0355, .0305), (0, .195, -.010, .0305, .0255), (0, .236, -.012, .0265, .0225)], .016, n=16)
        L(S, [(0, .095, .034, .016, .010), (0, .15, .017, .0145, .009), (0, .21, .008, .0135, .009), (0, .238, .006, .013, .009)], .012); L(S, [(.0360, .085, -.018, .0095, .020), (.0325, .118, -.014, .0100, .020), (.0290, .165, -.018, .0098, .0155), (.0235, .212, -.019, .0100, .0130)], .012, sym=True)          # the roots of the great cheek teeth
        x.ball(S, h(.0195, .216, -.012), hr(.0105, .014, .017), .008 * k, axes=A, sym=True)                                                                            # and of the fang
        M(S, (.036, -.040, .042), (.050, .050, .000), .034, .012 + .010 * q.temple, .014, wide=(0, 1, .6))
        if q.temple < .5: x.ball(S, h(.058, .030, .034), hr(.012, .030, .018), .014 * k, axes=A, op=3, deep=.007 * (1 - q.temple), sym=True)
        L(S, [(.046, .108, -.006, .010, .012), (.0600, .080, -.012, .0090, .0115), (.0690, .045, -.012, .0080, .0105), (.0660, .012, -.010, .0080, .0100), (.056, -.010, -.006, .008, .010)], .009, sym=True)          # cheek arch
        L(S, [(.050, .092, -.022, .010, .016), (.058, .060, -.024, .008, .016), (.056, .030, -.022, .008, .016)], .012, sym=True)          # flesh under the arch
        L(S, [(.014, .108, .0290, .010, .0090), (.029, .100, .0330, .0115, .0100), (.0445, .084, .0345, .0110, .0100), (.0530, .058, .0320, .0100, .0100)], .016, sym=True); x.ball(S, h(.047, .062, .006), hr(.0135, .026, .024), .014 * k, axes=A, sym=True)                                            # brow
        L(S, [(.047, .124, .008, .006), (.040, .150, .002, .007), (.035, .180, -.004, .005)], .012, op=3, deep=.0035 * q.hollows, sym=True)                                      # the fall in front of the eye
        # Jaw muscle: from the cheek arch down over the corner of the jaw. It is what makes the wedge.
        x.muscle('Jaw', h(.0640, .050, -.014), h(.0475, .006, -.092), .037 * j * k, .013 * j * k, wide=(0, 1, 0), k=.018 * k, at=.42, bow=(.004 * j * k, 0, 0)); x.muscle('Jaw', h(.056, .066, -.030), h(.040, .040, -.094), .024 * j * k, .012 * j * k, wide=(0, 1, 0), k=.010 * k, bow=(.004, 0, 0)); L('Jaw', [(.040, -.004, -.080, .012, .016), (.030, .000, -.088, .014, .012)], .014, sym=True)
        L('Jaw', [(.0445, .020, -.076, .0110, .0200), (.0385, .075, -.073, .0105, .0200), (.0310, .130, -.068, .0100, .0175), (.0235, .185, -.061, .0100, .0145), (.0120, .222, -.0555, .0110, .0125), (0, .2300, -.054, .0110, .0120)], .012, sym=True, n=16); L('Jaw', [(0, .02, -.082, .030, .012), (0, .10, -.076, .028, .012), (0, .19, -.066, .019, .011), (0, .222, -.058, .012, .010)], .014)
        # Lips drawn up off the teeth: a rolled edge above and one below, and folds of the snarl running up from the fang.
        L(S, [(.0415, .088, -.0375, .0052, .0062), (.0385, .125, -.0345, .0050, .0060), (.0345, .165, -.0310, .0050, .0060), (.0285, .205, -.0290, .0052, .0062), (.0150, .236, -.0280, .0055, .0060), (0, .243, -.0260, .0055, .0065)], .006, sym=True, n=16)
        L('Jaw', [(.0405, .084, -.0560, .0050, .0055), (.0350, .125, -.0540, .0050, .0055), (.0290, .165, -.0510, .0048, .0052), (.0225, .200, -.0475, .0048, .0050), (.0110, .226, -.0445, .0048, .0050), (0, .2310, -.0440, .0048, .0050)], .006, sym=True, n=14)
        L(S, [(.0265, .222, -.0225, .0055), (.0290, .200, -.0205, .0060), (.0340, .172, -.0245, .0055)], .006, sym=True)          # the lip bunched over the fang
        L(S, [(.0440, .090, -.0350, .0050, .0070), (.0470, .072, -.0440, .0048, .0085), (.0455, .060, -.0580, .0040, .0070)], .010, sym=True)          # and gathered at the corner
        # Nose leather.
        x.ball(S, h(0, .246, -.001), hr(.0195, .0145, .0150), .006 * k, axes=A); x.ball(S, h(.0095, .2585, .000), hr(.0050, .0065, .0048), .003 * k, axes=A, op=1, sym=True); x.line([h(.0135, .254, -.003), h(.0190, .246, -.004)], .0030 * k, .0040 * k); x.line([h(0, .262, .003), h(0, .2585, -.012), h(0, .250, -.026)], .0026 * k, .0028 * k, sym=False)
        # The mouth: a gap from the corner forward, its roof arched, a trough for the tongue.
        m = [(0, .078, -.0475, .052, .0035), (0, .100, -.0450, .054, .0075), (0, .150, -.0425, .054, .0080), (0, .200, -.0395, .050, .0078), (0, .275, -.0350, .046, .0075)]; L(None, m, .003, op=1, n=12); L(None, [(0, .050, -.046, .016, .008), (0, .100, -.041, .0195, .0120), (0, .160, -.036, .0160, .0105), (0, .215, -.033, .0100, .0075)], .005, op=1, n=9); L(None, [(0, .075, -.056, .020, .008), (0, .14, -.053, .0165, .007), (0, .20, -.048, .010, .006)], .006, op=1, n=7)
        # Eyes: a skin over the ball, and a slit in it whose lids lie on the ball. Outer corner back and up.
        e, r, d = s.eye, s.eye_r, s.gaze; sd = np.cross(d, s.HU); sd = unit(sd * np.sign(sd[0])); up = unit(np.cross(sd, d)); up = up * np.sign(up @ s.HU); t = radians(13); sd, up = sd * cos(t) + up * sin(t), up * cos(t) - sd * sin(t); s.lid = (sd, up)
        x.ball(S, e - d * .0050, (r + .0062,) * 3, .012 * k, sym=True); x.ball(S, e, (r + .0024,) * 3, .006 * k, sym=True); at = lambda a, b, R: e + (d * cos(radians(a)) * cos(radians(b)) + sd * sin(radians(a)) * cos(radians(b)) + up * sin(radians(b))) * R
        for top, w, R in ((30, .0034, r + .0020), (-24, .0028, r + .0014)): x.limb(S, [(*at(a, top * cos(radians(a * 1.30)) ** .8 if abs(a) < 69 else 0, R), w * k * (1 - .35 * abs(a) / 72)) for a in (-70, -52, -34, -12, 12, 34, 52, 70)], .0022, sym=True, n=22)
        x.ball(S, e + d * r * .92 + up * r * .05, (r * .82, r * .44, r * .60), .0016, axes=(sd, up, d), op=1, sym=True)
        x.ball('Crest', h(.046, -.026, -.030), hr(.018, .030, .030), .016 * k, sym=True, axes=A)
    def face(s, g):
        # Drawn into the finished shape: the stop before the brow, the fall in front of the eye, creases round the lids, and on the side that still has its
        # hide the folds of the snarl, each a ridge with a sharp crease behind it, running up from the fang to the bridge.
        q = s.p; h = s.h; H = q.head; k = np.abs(g.g) < .016; P = g.points()[k]; ok = s.to_head(P)[1] > -.03; k[k] = ok; P = P[ok]; x, f, u = s.to_head(P); A = np.stack([np.abs(P[:, 0]), P[:, 1], P[:, 2]], 1); e = np.zeros(len(P), np.float32); pit = lambda c, r, z: z * np.exp(-(((np.abs(x) - c[0]) / r[0]) ** 2 + ((f - c[1]) / r[1]) ** 2 + ((u - c[2]) / r[2]) ** 2)) * H
        near = A[np.abs(g.g[k]) < .0016]; near = cKDTree(near), near
        def along(L, w, z, n=40): L = np.array(L); c = curve(L, n); a = np.array([h(*v) for v in c]); a = near[1][near[0].query(a)[1]]; a = gaussian_filter1d(a, 3., axis=0, mode='nearest'); d, i = cKDTree(a).query(A); t = i / (n - 1); return z * H * np.exp(-(d / (w * H)) ** 2) * smooth(t, -.02, .18) * smooth(t, 1.02, .82)
        e += pit((0, .124, .028), (.022, .020, .020), .0075 * q.stop) + pit((.040, .130, .006), (.014, .024, .012), .0042) + pit((0, .080, .055), (.006, .05, .02), .0024); D_ = s.eye; sd, up = s.lid; E = lambda a, b, R: D_ + (s.gaze * cos(radians(a)) * cos(radians(b)) + sd * sin(radians(a)) * cos(radians(b)) + up * sin(radians(b))) * R
        def round_(pts, w, z): a = curve(np.array(pts), 30); d, i = cKDTree(a).query(A); t = i / 29; return z * np.exp(-(d / w) ** 2) * smooth(t, -.02, .2) * smooth(t, 1.02, .8)
        R = s.eye_r + .004; e += round_([E(a, 52 - abs(a) * .35, R) for a in (-66, -30, 0, 30, 66)], .0028 * H, .0030 * H) + round_([E(a, -46 + abs(a) * .30, R) for a in (-60, -25, 15, 60)], .0026 * H, .0024 * H) + round_([E(a, -66 + abs(a) * .35, R + .003) for a in (-50, -20, 15, 50)], .0026 * H, .0016 * H)
        flesh = 1 - smooth(s.skull_bare(P), .02, .3)
        for i in range(4):
            f0 = .124 + .0250 * i; z = (.0040 + .0008 * (i % 2)) * q.snarl; L = [(.006, f0 + .012, .026 - .0052 * i), (.021, f0 + .004, .0140 - .0045 * i), (.0335 - .0016 * i, f0 + .003, -.006), (.0370 - .0022 * i, f0 + .012, -.024)]; e += flesh * (along([(a, b + .0060, c) for a, b, c in L], .0030, z * .80) - along([(a, b - .0025, c) for a, b, c in L], .0056, z * .85))
        e += along([(.0500, .082, -.026), (.0545, .064, -.040), (.0520, .050, -.060)], .0038, .0034) + along([(.0530, .094, -.018), (.0600, .074, -.032), (.0580, .056, -.054)], .0036, .0024); g.g[k] += e.astype(np.float32); return g
    def ears(s, x, bites=(), back=.35, out=.56, long=.084):
        # A cupped triangle with a root like a rolled leaf.
        k = s.p.head * s.p.ears; a = s.B['EarL'][0]; up = unit((out, back, .86)); n = unit(V(.62, -.78, .10)); n = unit(n - up * (n @ up)); w = unit(np.cross(up, n)); l = long * k; q = lambda t, o=0., d=0.: a + up * l * t + w * o * k + n * d * k + V(0, .010, 0) * t * t * k
        x.limb('EarL', [(*q(-.12), .027 * k, .017 * k), (*q(.12), .0325 * k, .0110 * k), (*q(.38), .0290 * k, .0078 * k), (*q(.66), .0180 * k, .0060 * k), (*q(.88), .0075 * k, .0046 * k), (*q(1.), .0030 * k, .0032 * k)], .012 * k, wide=w, sym=True, n=15); x.limb(None, [(*q(.10, 0, .0105), .0190 * k, .0095 * k), (*q(.34, 0, .0100), .0218 * k, .0085 * k), (*q(.60, 0, .0085), .0130 * k, .0065 * k), (*q(.84, 0, .0060), .0040 * k, .0040 * k)], .004, wide=w, sym=True, op=1, n=11)
        for g in (1, -1): x.limb('EarL', [(*q(-.02, g * .0255, .008), .0055 * k), (*q(.20, g * .0315, .006), .0046 * k), (*q(.44, g * .0265, .004), .0040 * k), (*q(.68, g * .0165, .002), .0034 * k), (*q(.98, g * .002, 0), .0026 * k)], .004, sym=True, n=13)
        for sg, t, o, r in bites: x.ball('EarL', q(t, o) * (sg, 1, 1), r * k, .003, op=1)
    def teeth(s, long=1.):
        out = []; h = s.h; k = s.p.head; F, U = s.HF, s.HU
        def tooth(b, at, d, l, w, bend=0., flat=.8, n=6, m=7): d = unit(d); l *= k; w *= k; bend *= k; at = np.asarray(at); out.append((b, swept([(*(at - d * l * .35), w * .92, w * flat * .9), (*(at + d * l * .22), w, w * flat), (*(at + d * l * .62 + F * -bend * .5), w * .60, w * flat * .60), (*(at + d * l + F * -bend), w * .07, w * .07)], m, F, n)))
        def cusp(b, at, d, l, w): tooth(b, at, d, l, w, 0., .52, 4, 6); tooth(b, at + F * w * .95 * k, d, l * .55, w * .55, 0, .6, 4, 5); tooth(b, at - F * w * .95 * k, d, l * .60, w * .60, 0, .6, 4, 5)
        for sg in (1, -1):
            tooth('Skull', h(sg * .0225, .2130, -.0290), -U + V(sg * .10, 0, 0) + F * .10, .036 * long, .0066, .011); tooth('Jaw', h(sg * .0185, .2215, -.0480), U + V(sg * .14, 0, 0) + F * .12, .030 * long, .0058, .008)
            for x, f, l in ((.0155, .2330, .0120), (.0098, .2385, .0100), (.0034, .2405, .0095)): tooth('Skull', h(sg * x, f, -.0290), -U + F * .18, l, .0032, .001, .8, 4, 6)
            for x, f, l in ((.0115, .2265, .0095), (.0070, .2290, .0090), (.0024, .2300, .0085)): tooth('Jaw', h(sg * x, f, -.0455), U + F * .20, l, .0028, .001, .8, 4, 6)
            for x, f, l, w in ((.0275, .1880, .0095, .0048), (.0300, .1660, .0125, .0058), (.0325, .1420, .0165, .0074), (.0345, .1160, .0110, .0068)): cusp('Skull', h(sg * x, f, -.0315), -U + V(sg * .08, 0, 0), l, w)
            for x, f, l, w in ((.0215, .1960, .0085, .0044), (.0240, .1760, .0110, .0054), (.0268, .1530, .0140, .0066), (.0300, .1280, .0155, .0074), (.0325, .1040, .0090, .0060)): cusp('Jaw', h(sg * x, f, -.0520), U + V(sg * .06, 0, 0), l, w)
        return out
    def eyes(s): c, r = s.eye, s.eye_r; e = [(r * sin(a), -r * cos(a)) for a in np.linspace(.42 * pi, pi, 10)]; d = s.gaze; return joined(lathe(e, c, d, 20), lathe(e, c * (-1, 1, 1), d * (-1, 1, 1), 20))
    def lids(s, hv):
        # Lids of their own: a band of wet skin that starts under the ball's curve, rolls over its own edge and runs out beneath the hide. hv: the hide's points.
        n = 34; out = []; r = s.eye_r; H = s.p.head; sd, up = s.lid; d = s.gaze; top, low, wide = 33 - 10 * s.p.scowl, 25 - 3 * s.p.scowl, 56
        for g in (1, -1):
            e = s.eye * (g, 1, 1); m = V(g, 1, 1); q = hv - e; R = np.linalg.norm(q, axis=1); k = (R < .040 * H) & (R > r * .8) & (q @ (d * m) > 0); q = q[k] / R[k][:, None]; t = cKDTree(q); R = R[k]; ph = np.linspace(0, 2 * pi, n + 1)[:-1]; A = wide * np.cos(ph); B = np.where(np.sin(ph) > 0, top, -low) * np.sin(ph) ** 2 * (1 + (.25 + .45 * s.p.scowl) * np.cos(ph) * (np.sin(ph) > 0)); rows = []
            for wd, lift in ((-5., None), (0., .0002), (2.5, .0009), (6., .0007), (11., .0000), (20., -.0018)):
                a, b = np.radians(A + np.cos(ph) * wd), np.radians(B + np.sin(ph) * wd); D_ = (d * np.cos(a)[:, None] * np.cos(b)[:, None] + sd * (np.sin(a) * np.cos(b))[:, None] + up * np.sin(b)[:, None]) * m
                if lift is None: rows.append(e + D_ * r * .975); continue
                z = np.quantile(R[t.query(D_, k=min(14, len(R)))[1]], .6, axis=1); z = np.convolve(np.r_[z[-4:], z, z[:4]], np.ones(5) / 5, 'same')[4:-4]; z = np.clip(z, r, r + .0065 * H); z = r + (z - r) * np.clip(wd / 11, 0, 1); rows.append(e + D_ * (np.maximum(z, r) + lift * H)[:, None])
            v = np.concatenate(rows); f = []
            for i in range(len(rows) - 1):
                for j in range(n): a, b = i * n + j, i * n + (j + 1) % n; f += [(a, b, b + n), (a, b + n, a + n)]
            f = np.array(f, np.int32); c = np.cross(v[f[:, 1]] - v[f[:, 0]], v[f[:, 2]] - v[f[:, 0]]); f = f if (c @ (d * m)).sum() > 0 else f[:, ::-1]; out.append((v.astype(np.float32), f.astype(np.int32)))
        return joined(*out)
    def tongue(s): h = s.h; k = s.p.head; L = lambda P: [(*h(*p[:3]), p[3] * k, p[4] * k) for p in P]; return Sculpt(.006).limb('Jaw', L([(0, .055, -.056, .017, .007), (0, .115, -.053, .0165, .0065)])).limb('Tongue', L([(0, .115, -.053, .0165, .0065), (.001, .170, -.049, .0140, .0055)])).limb('TongueTip', L([(.001, .170, -.049, .0140, .0055), (.002, .200, -.0465, .0110, .0042), (.002, .213, -.0455, .0055, .0030)])).line([h(0, .07, -.047), h(.001, .15, -.043), h(.002, .20, -.041)], .003, .002, sym=False)
    def drape(s, g, wide=.026, much=.92):
        # The hide lies over the flesh: it bridges what is hollow on the trunk, clings on the legs, and is left alone on the face and the feet.
        from scipy.ndimage import gaussian_filter
        O = [g.org[i] + np.arange(n) * g.step for i, n in enumerate(g.g.shape)]; Y, Z = O[1][None, :, None], O[2][None, None]; q = s.O; f = (Y - q[1]) * s.HF[1] + (Z - q[2]) * s.HF[2]; head = smooth(f, -.035, .010); leg = smooth(Z, s.J('ForeL')[2] + .06, s.J('ForeL')[2] - .06); hand = smooth(Z, .125, .095); a = g.g; b = gaussian_filter(a, wide / g.step, truncate=2.); d1 = np.clip(a - b, 0, None); b = gaussian_filter(a, .009 / g.step, truncate=2.5); d2 = np.clip(a - b, 0, None); c = gaussian_filter(a, wide * 1.8 / g.step, truncate=1.8); d3 = np.clip(a - c, 0, None); del c
        d1 = np.maximum(d1, d3 * .55); sm = gaussian_filter(a, .0052 / g.step, truncate=2.5); a = a + (sm - a) * np.clip((1 - smooth(f, .035, .075)) * (1 - hand) * (1 - .4 * leg), 0, 1); g.g = (a - (d1 * (1 - leg) * (1 - head) * much + d2 * (leg * (1 - hand) * .8 + head * .25))).astype(np.float32); return g
    def bones_of(s, side=1, n=40, lift=0.):
        # The lines of all the ribs as they lie under the skin: [(points, normals)] first to last.
        if not hasattr(s, '_ribs'): s._ribs = [s.rib(i, n) for i in range(11)]
        return [(P * (side, 1, 1) + N * (side, 1, 1) * lift, N * (side, 1, 1)) for P, N in s._ribs]
    def under(s, g, raised=.0040, sunk=.0030, near=.013):
        # What shows through a starved hide: ribs, and the hollows between them, where no muscle lies over.
        k = np.abs(g.g) < near; P = g.points()[k]; q = (P[:, 1] > -.27) & (P[:, 1] < s.J('Croup')[1]) & (P[:, 2] > .30); P = P[q]; t = s.trunk().at(P); own = g.g[k][q]; bare = smooth(np.abs(t - own), .010, .002) * smooth(t - own, .016, .004)
        L = np.concatenate([a for side in (1, -1) for a, b in s.bones_of(side)]); d = cKDTree(L).query(P, workers=-1)[0]; i = np.concatenate([np.full(len(a), j) for side in (1, -1) for j, (a, b) in enumerate(s.bones_of(side))]); e = np.zeros(len(k[k]), np.float32); z = (P[:, 2] - s.p.belly) / .16
        e[q] = bare * s.p.ribs * (raised * np.exp(-(d / .0085) ** 2) - sunk * smooth(d, .009, .0165) * smooth(d, .040, .022)); g.g[k] -= e; return g
    # ---- Where the hide is gone ------------------------------------------------------------------------------------------------------
    def gone(s, P):
        # How far from the middle of the hole a place is (1: where the hide ends), torn along the ribs; and the other way of reckoning, for what is open right through.
        f = np.full(len(P), 9., np.float32); o = f.copy()
        for side, y, z, ry, rz, tilt in s.p.wounds:
            k = (P[:, 0] * side > -.02) & (np.abs(P[:, 1] - y) < ry * 2) & (np.abs(P[:, 2] - z) < rz * 2.2)
            if not k.any(): continue
            q = P[k]; a = q[:, 1] - y; b = q[:, 2] - z - tilt * a; th = np.arctan2(b / rz, a / ry); e = np.sqrt((a / ry) ** 2 + (b / rz) ** 2) / (1 + .20 * np.sin(2 * th + .9) + .13 * np.sin(3 * th - .6) + .08 * np.sin(5 * th + 2)) + .001; L = lambda x, y_, s_: np.stack([x, y_, 0 * a], 1) * s_; n = fbm(L(q[:, 1], q[:, 2], 12), 3, seed=3); m = fbm(L(q[:, 1] * 2.4, q[:, 2], 20), 3, seed=6)
            # Strips of hide still cross it, slantwise over the bones; one has parted in the middle.
            st = np.full(len(q), -9., np.float32)
            for i, (a0, b0, a1, b1, w, brk) in enumerate(((-.55, 1.2, -.15, -1.2, .062, 0), (.30, 1.2, .62, -1.2, .050, .55))):
                A0, D0 = np.array((a0 * ry, b0 * rz)), np.array(((a1 - a0) * ry, (b1 - b0) * rz)); t = ((a - A0[0]) * D0[0] + (b - A0[1]) * D0[1]) / (D0 @ D0); d = np.abs((a - A0[0]) * D0[1] - (b - A0[1]) * D0[0]) / np.linalg.norm(D0) + fbm(L(q[:, 1], q[:, 2], 60), 2, seed=20 + i) * .003; v = 1 - d / (w * ry * (1 + .5 * np.abs(2 * t - 1) ** 2 * 1.6)); st = np.maximum(st, v if not brk else v - 2.2 * smooth(np.abs(t - brk), .20, .02) - .6 * smooth(np.abs(t - brk), .34, .10))
            st = smooth(st, -.25, .25); f[k] = np.minimum(f[k], (e + n * .22 + m * .12) + st * .9); o[k] = np.minimum(o[k], (e + n * .20 + m * .14) / .86 + st * .9)
        return f, o
    def inside(s, P, t=None):
        # The room behind the ribs: negative in it.
        t = s.trunk().at(P) if t is None else t; c = np.asarray(s.p.cage, float); top = np.interp(P[:, 1], c[:, 0], c[:, 1]) - .030; sp = .024 - np.hypot(P[:, 0], np.maximum(0, top - P[:, 2])) ; L = np.concatenate([a for side in (1, -1) for a, b in s.bones_of(side, lift=-.015)]); q = np.abs(t + .017) < .02; r = np.zeros(len(P), np.float32); r[q] = .0045 * np.exp(-(cKDTree(L).query(P[q], workers=-1)[0] / .007) ** 2); return np.maximum.reduce([t + .017 + r, sp, P[:, 1] - c[-1, 0] + .012, c[1, 0] + .05 - P[:, 1]]).astype(np.float32)
    def rot(s, g):
        if not s.p.wounds: return g
        P = g.points().reshape(-1, 3); a = g.g.reshape(-1); y0, y1 = min(w[1] - w[3] * 1.8 for w in s.p.wounds), max(w[1] + w[3] * 1.8 for w in s.p.wounds); c = np.asarray(s.p.cage, float); k = np.flatnonzero((P[:, 1] > min(y0, c[1, 0])) & (P[:, 1] < max(y1, c[-1, 0])) & (P[:, 2] > .33) & (np.abs(P[:, 0]) < .16) & (a < .02)); P = P[k]; v = a[k].copy(); t = s.trunk().at(P); f, o = s.gone(P)
        v += .0060 * smooth(f, 1.10, .98) - .0024 * np.exp(-((f - 1.17) / .06) ** 2)                      # the thickness of the hide, its edge dried and curled up
        room = s.inside(P, t); n = .004; v = np.maximum(v, -room); side = np.zeros(len(P), bool)
        for w in s.p.wounds: side |= P[:, 0] * w[0] > .012
        hole = np.maximum((o - 1) * .075, -(t + .034)); hole = np.where(side, hole, 1.); v = np.maximum(v, -hole); a = a.copy(); a[k] = v; g.g = a.reshape(g.g.shape); return g
    def bare_ribs(s, broken=()):
        # The bones themselves, where the hole shows them, running on under the hide at both ends; and the backbone that carries them.
        b = Sculpt(.005); c = np.asarray(s.p.cage, float)
        for w in s.p.wounds:
            for i, (P, N) in enumerate(s.bones_of(w[0], 60, -.0030)):
                f, o = s.gone(P); k = np.flatnonzero((f < 1.30) | (o < 1.30))
                if len(k) < 3: continue
                k = np.arange(max(0, k[0] - 7), min(len(P), k[-1] + 9)); cut = [q for q in broken if q[0] == i]; runs = [k] if not cut else [k[k < cut[0][1] * 60], k[k > cut[0][2] * 60]]
                for z in runs:
                    if len(z) < 4: continue
                    u = z / 59.; own = 1 + .16 * sin(i * 2.4 + 1); brk = cut and (z is runs[0]); e = np.interp(u, (0, .15, .45, .8, 1), (1.12, 1.05, 1., .72, .55)) * own; t = np.linspace(0, 1, len(z)); e = e * (np.where(t > .72, 1 - .80 * (t - .72) / .28, 1) if brk else np.where(t < .30, .25 + .75 * t / .30, 1) if cut else 1); bow = -N[z] * (.0015 + .0022 * ((i * 5) % 3))[:, None] if np.ndim(i) else -N[z] * (.0010 + .0020 * ((i * 5) % 3)); Q = P[z] + bow * np.sin(pi * t)[:, None] + V(0, 1, 0) * (.0022 * np.sin(t * 5 + i * 2))[:, None]; q = [(*Q[a], .0060 * s.p.rib * e[a], .0040 * s.p.rib * e[a]) for a in range(0, len(z), 2)] + [(*Q[-1], .0060 * s.p.rib * e[-1], .0040 * s.p.rib * e[-1])]; b.limb('Withers' if i < 4 else 'Spine', q, .002, wide=(0, 1, -.25), n=26)
        for i, y in enumerate(np.arange(c[1, 0] + .06, c[-1, 0], .0265)): z = np.interp(y, c[:, 0], c[:, 1]) - .034; o = 'Withers' if y < -.02 else 'Spine'; b.ball(o, (0, y, z), (.0165, .0118, .0150), .005); b.ball(o, (0, y + .013, z), (.0180, .0040, .0165), .003); b.limb(o, [(0, y, z - .002, .006), (.030, y + .006, z + .006, .0045)], .004, sym=True)
        return b
    def lights(s, seed=4):
        # What is left of its lungs and heart, dried to the backbone and hung in its own strings. It is this that smoulders.
        x = Sculpt(.012); r = np.random.default_rng(seed); c = np.asarray(s.p.cage, float); z = lambda y: float(np.interp(y, c[:, 0], (c[:, 1] + c[:, 2]) / 2)); g = (s.p.wounds[0][1] - .015) if s.p.wounds else 0.; H = V(.004, g - .045, z(g - .045) + .004); own = lambda y: 'Withers' if y < -.02 else 'Spine'
        x.ball(own(H[1]), H, (.026, .034, .032), .012); x.limb(own(H[1]), [(*(H + (0, .01, .02)), .012), (*(H + (.004, .03, .06)), .009), (0, g, z(g) + .085, .008)], .012); x.limb('Spine', [(.006, g - .01, z(g) + .045, .024, .020), (.010, g + .04, z(g + .04) + .038, .022, .018), (.006, g + .085, z(g + .08) + .030, .012, .010)], .014)
        for i in range(13):
            y = g + r.uniform(-.10, .10); a = r.uniform(0, 2 * pi); e = V(cos(a) * .052, y + r.uniform(-.03, .03), z(y) + sin(a) * .070); q = H + (0, (y - H[1]) * .6, .01) + r.normal(0, .010, 3); m = lerp(q, e, .5) + r.normal(0, .010, 3) - (0, 0, .008); x.limb(own(y), [(*q, .0070), (*m, .0030), (*e, .0050)], .008)
        return x
    def skull_bare(s, P):
        # Where the face has worn to the skull: 1 inside. face: (side, forward, up, how long, how high).
        if s.p.face is None: return np.zeros(len(P), np.float32)
        sd, f0, u0, a, b = s.p.face; x, f, u = s.to_head(P); e = np.sqrt(((f - f0) / a) ** 2 + ((u - u0) / b) ** 2) + fbm(P * 24, 2, seed=2) * .42 + fbm(P * 70, 2, seed=14) * .07; eye = np.linalg.norm(P * (np.sign(P[:, :1]) * (1, 0, 0) + (0, 1, 1)) - s.eye, axis=1) / s.p.head; return np.where(f > -.02, smooth(f + .010 * fbm(P * 40, 2, seed=8), f0 - a * .62, f0 - a * .50) * smooth(x * sd + .030 * fbm(P * 34, 3, seed=5), -.004, .004) * smooth(e, 1.10, .92) * smooth(eye, .0265, .0330), 0).astype(np.float32)
    def flay(s, g):
        if s.p.face is None: return g
        k = np.abs(g.g) < .014; P = g.points()[k]; q = P[:, 1] < s.J('Crest')[1]; k[k] = q; P = P[q]; b = s.skull_bare(P); e = np.exp(-((b - .16) / .13) ** 2); crack = smooth(abs(fbm(P * 46, 3, 15)), .035, .0) * smooth(b, .8, 1); g.g[k] += .0050 * smooth(b, .30, .62) - .0022 * e * (b > .01) + .0012 * crack; return g
    # ---- What it is made of ----------------------------------------------------------------------------------------------------------
    def way(s, P, N):
        # How the hair lies: from the nose back over the skull, down the neck and the flanks, down the legs, along the tail.
        d = np.zeros((len(P), 3)); d[:, 1] = 1; d[:, 2] = -.28; neck = smooth(P[:, 1], s.J('Withers')[1] - .02, s.J('Nape')[1] - .04); d[:, 2] -= neck * .45; side = np.abs(N[:, 0]); d[:, 2] -= side * .35; leg = smooth(P[:, 2], s.J('ForeL')[2] + .10, s.J('ForeL')[2] - .02) * (P[:, 1] < .06) + smooth(P[:, 2], s.J('HaunchL')[2] - .02, s.J('CalfL')[2]) * (P[:, 1] >= .06); leg = np.clip(leg, 0, 1)[:, None]; d = d * (1 - leg) + np.array((0, .30, -1.)) * leg; x, f, u = s.to_head(P); hd = smooth(f, -.05, .0)[:, None]; d = d * (1 - hd) + (-s.HF + s.HU * -.18 * (u < 0)[:, None]) * hd
        q = np.array([s.J(b) for b in ('Tail', 'Tail2', 'Plume', 'Plume2')] + [s.tip if hasattr(s, 'tip') else s.J('Plume2') * 2 - s.J('Plume')]); q = curve(q, 40); dd, i = cKDTree(q).query(P); t = np.gradient(q, axis=0)[i]; t /= np.linalg.norm(t, axis=1, keepdims=True); on = smooth(dd, .060, .035)[:, None] * (P[:, 1] > q[0, 1] - .005)[:, None]; d = d * (1 - on) + t * on; return d / np.maximum(np.linalg.norm(d, axis=1, keepdims=True), 1e-6)
    def flank(s, P, N):
        # The ribs' side, where a starved coat goes first.
        c = np.asarray(s.p.cage, float); z, b = np.interp(P[:, 1], c[:, 0], c[:, 1]), np.interp(P[:, 1], c[:, 0], c[:, 2]); t = (z - P[:, 2]) / (z - b); return smooth(P[:, 1], -.13, -.05) * smooth(P[:, 1], .24, .16) * smooth(np.abs(N[:, 0]), .35, .7) * smooth(t, .10, .26) * smooth(t, 1.05, .8)
    def tone(s, P, N):
        # Where the coat is of which colour: (the back 0-1, the head 0-1, the legs 0-1). What is left is flank and belly.
        zt = s.J('Withers')[2]; X, Y, Z = P.T; x, f, u = s.to_head(P); big = fbm(P * 8, 3, seed=1); hd = smooth(f + big * (.03 + .5 * s.p.fade), -.075 - s.p.fade + s.p.pale, -.010 + s.p.pale * 1.2) * (Z > zt - .26); ze, zk = s.J('ForeL')[2], s.J('CalfL')[2]; leg = np.where(Y < .06, smooth(Z + big * .05, ze + .035, ze - .085), smooth(Z + big * .05, zk + .055, zk - .085)); tl = (Y > s.J('Tail')[1] - .01) & (np.abs(X) < .052); leg = np.where(tl, 0, leg)
        up = np.clip(smooth(N[:, 2] + big * .5, -.30, .55) * .75 + smooth(Z + big * .06, zt - .15, zt + .01) * .45, 0, 1); neck = smooth(Y, s.J('Withers')[1] - .02, s.J('Nape')[1] - .02); up = np.clip(up + neck * .30 * smooth(Z, zt - .16, zt - .06), 0, 1); up = np.where(tl, np.clip(.75 - (Y - s.J('Tail')[1]) * 3.2, .0, 1), up); return up * (1 - leg), hd, leg
    def shade_of(s, P, N): a, h, l = s.tone(P, N); return np.maximum(a, h)
    def comb(s, P, N, wide=.0030, long=.045, seed=3):
        # Short coat: noise drawn out along the lie of the hair.
        d = s.way(P, N).astype(np.float32); d = d + .22 * np.stack([fbm(P * 13, 2, seed=seed + k) for k in (9, 10, 11)], 1); d = d - N * (d * N).sum(1, keepdims=True); d /= np.maximum(np.linalg.norm(d, axis=1, keepdims=True), 1e-5); d = d.astype(np.float32); T = np.linspace(-.5, .5, max(7, min(15, int(long / wide * .9)))) * long; o = 0
        for a in T: o = o + fbm((P + d * a) * (.62 / wide), 2, seed=seed)
        return np.clip(o / len(T) ** .5 * 1.15, -.8, .8)
    def hide_stuff(s, c, bald=.0, legs=1., glow=1.):
        # c: colours: back, side, pale, deep (roots), skin, blush, meat, crust, bone, ember. bald: how much of the coat is lost.
        c = {k: srgb(v) if isinstance(v, str) else np.asarray(v, np.float32) for k, v in c.items()}
        flank = s.flank
        def f(m):
            P, N, cv, ao = m['P'], m['N'], m['cv'], m['ao']; X, Y, Z = P.T; x, fo, u = s.to_head(P); hd = smooth(fo, -.03, .0); big = fbm(P * 7, 4, seed=1); mid = fbm(P * 26, 4, seed=2); back, head, leg = s.tone(P, N)
            # Every short hair is a stroke: long on the trunk, short on the legs and shorter toward the nose.
            ln = lambda Q: np.where(s.to_head(Q)[1] > -.03, .017 - .009 * smooth(s.to_head(Q)[1], .04, .16), np.where(Q[:, 2] > .36, .030, .015)); hh, tn, ut = _pelt.hairs(P, N, s.way, long=ln, wide=lambda Q: np.where(s.to_head(Q)[1] > -.03, .0017, .0024), thick=4.4, most=26, seed=5, swirl=.35); miss = hh <= 0; hh, tn, ut = np.where(miss, .30, hh), np.where(miss, -.22, tn), np.where(miss, .28, ut); hair = hh - .55; lock = fbm(P * 40, 2, seed=8) * .5
            t = s.trunk().at(P); g_, o_ = s.gone(P)
            # Colour of the coat: the head palest, ash along the back, dark on the flanks and black on the legs, so that it stands off the floor.
            w = mix(c['side'], c['back'], np.clip(back * 1.1 - .05 + mid * .15, 0, 1)); w = mix(w, c['pale'], np.clip(smooth(-N[:, 2], .0, .8) * .9, 0, .9) * (1 - head) * (1 - leg)); w = mix(w, c.get('leg', c['deep']), leg * .92); under = smooth(u, -.045, -.085); w = mix(w, c.get('mask', c['back']), head * (1 - .45 * under))
            E = np.linalg.norm(np.stack([np.abs(X), Y, Z], 1) - s.eye, axis=1) / s.p.head; soot = np.clip(smooth(E + mid * .006, .040, .020) + smooth(np.hypot(np.abs(x) - .036, (u + .004) * 1.0), .012, .004) * (fo > .10) * smooth(fo, .185, .12) * .75, 0, 1) * hd; w = mix(w, c['deep'], soot * .72); w = mix(w, c['side'], smooth(fo, .19, .235) * hd * .7)
            w = w * (1 + .24 * tn + .34 * (ut - .45) + .26 * hair + .16 * mid)[:, None]; w = mix(w, c['deep'], np.clip(smooth(hh, .30, .10) * .26 + smooth(-cv, .1, .7) * (.30 + .30 * hd), 0, .8))
            # Bare skin: nose, lips, lids, elbows, hocks, soles, a margin round the hole, and in patches where the coat has fallen out.
            knob = np.zeros(len(P), np.float32)
            for b, r_ in (('ForeL', .034), ('HockL', .036), ('CalfL', .020)): q = s.J(b) + (0, .022, .012) if b != 'CalfL' else s.J(b) + (0, -.02, 0); knob = np.maximum(knob, smooth(np.linalg.norm(np.stack([np.abs(X), Y, Z], 1) - q, axis=1) + mid * .012, r_, r_ * .55))
            nose = smooth(np.linalg.norm(P - s.h(0, .246, -.001), axis=1) / s.p.head, .0245, .0185); um = np.interp(fo, *np.array(s.MOUTH).T); lip = smooth(np.abs(u - um), .0165, .0085) * smooth(fo, .066, .084); lip = np.maximum(lip, smooth(np.hypot(np.minimum(0, fo - .060) + np.maximum(0, fo - .086), (fo - (.086 + (u + .046) * .95)) * .72) + mid * .004, .0075, .0025) * smooth(u, -.080, -.070) * smooth(u, -.040, -.047) * hd); lids = smooth(E, .0205, .0170); sole = smooth(-N[:, 2], .35, .7) * (Z < .035); rim = smooth(g_ + mid * .3, 1.75, 1.15); fall = smooth(big * .8 + mid * .5 + .34 * flank(P, N), .50 - bald * .5, .74 - bald * .5) * (1 - hd) * smooth(Z, .24, .38); bare = np.clip(np.maximum.reduce([knob, nose, lip, lids, sole, rim, fall * (bald > 0)] + ([s.gall(P)] if s.gall else [])), 0, 1); bare = np.clip(bare + (bare > .02) * (bare < .98) * (.5 - hh) * .55, 0, 1)
            wr = fbm(P * 78, 4, seed=6); pore = cells(P * 520, 3)[0]; sk = mix(c['skin'], c['deep'], np.clip(.34 + big * .7 + wr * .35 + smooth(-cv, .05, .6) * .5, 0, 1)); sk = mix(sk, c['blush'], np.clip(smooth(cv, .1, .7) * .55 + knob * .35, 0, .8)); fur = 1 - bare; col = mix(sk, w, fur); fold = smooth(-cv, .02, .5)
            H = fur * (.00060 * hh + .0002 * tn * (hh > .1)) * (1 - .30 * hd) + bare * (.00035 * wr * (.35 + fold) - .00012 * pore); rough = mix(.70 + .08 * wr, .86 - .05 * hair, fur); glo = np.zeros_like(P)
            leather = srgb('1a1617'); col = mix(col, leather * (1 + .3 * wr)[:, None], np.clip(nose + lip * .85 + lids * .8 + sole * .8, 0, .97)); rough = rough - .30 * nose - .20 * lip; H = H + nose * .00030 * (cells(P * 640 / s.p.head, 5)[0] - .4)
            # Within the lips: gums and palate.
            ins = smooth(np.abs(x), .046, .040) * (np.abs(u - um + .002) < .024) * smooth(fo, .052, .070) * smooth(ao, .62, .40); col = mix(col, mix(srgb('4a2529'), srgb('1d0f12'), np.clip(.4 + mid + (.5 - ao), 0, 1)), ins); rough = rough - .28 * ins
            # The hole: a hem of dried hide, meat gone to jerky between the ribs, and the dark room behind.
            if s.p.wounds:
                hem = np.exp(-((g_ - 1.10) / .11) ** 2) * (t > -.012); meat = smooth(g_, 1.07, .97) * (t > -.03); fib = fbm(P * (45, 150, 45), 3, seed=12); deep = np.clip(smooth(-t, .012, .017) * (g_ < 3) * ((np.abs(X) < .10) & (o_ < 9)), 0, 1); mt = mix(c['meat'], c['crust'], np.clip(.45 + fib * .45 + big * .5 + (.6 - ao) * .6, 0, 1)); col = mix(col, mt, meat * (1 - deep)); col = mix(col, c['crust'], hem * .75); H = H * (1 - meat) + meat * .0003 * fib; rough = mix(rough, .60 + .1 * fib, np.maximum(meat, hem)); wet = fbm(P * (55, 90, 40), 3, seed=13); rb = np.zeros(len(P), np.float32); z_ = deep > .02; rb[z_] = np.exp(-(cKDTree(np.concatenate([a for sd in (1, -1) for a, b in s.bones_of(sd, lift=-.015)])).query(P[z_], workers=2)[0] / .0055) ** 2) if z_.any() else 0; ln = mix(srgb('4a1f22'), srgb('0b0607'), np.clip(.55 + big * .8 + wet * .9 - .35 * rb, 0, 1)); ln = mix(ln, srgb('3a2c22'), rb * .5); col = mix(col, ln, deep); rough = mix(rough, np.clip(.40 + .25 * wet, .25, .7), deep); H = H + deep * .0011 * wet
                y0, z0 = s.p.wounds[0][1:3]; far = np.sqrt(((Y - y0 + .05) / .10) ** 2 + ((Z - z0 + .03) / .07) ** 2); v = fbm(P * 24, 4, seed=8); vein = smooth(np.abs(v), .10, .0); glo += c['ember'] * (deep * smooth(far, 1.5, .2) * (.06 + .85 * vein ** 2 * smooth(big, -.35, .25)) * glow)[:, None]
            b = s.skull_bare(P)
            if b.any(): bn = bone_stuff(m, c['bone'], '2e2116'); sin_ = smooth(fbm(P * (120, 26, 60), 3, seed=18), .02, .30) * smooth(fbm(P * 20, 2, seed=19), -.1, .25); bn['col'] = mix(bn['col'] * (1 + .5 * fbm(P * 17, 3, seed=16))[:, None], c['meat'] * .9, np.clip(sin_ * .75 + smooth(-cv, .0, .4) * .5, 0, .9)); bn['H'] = bn['H'] + .0004 * sin_; k = smooth(b, .40, .62); ed = np.exp(-((b - .28) / .16) ** 2) * (b > .01); col = mix(mix(col, c['crust'], ed * .8), bn['col'], k); rough = mix(rough, bn['rough'], k); H = H * (1 - k) + bn['H'] * k
            # Dust and mud from the ground up, worn thin over the knuckles.
            mud = smooth(Z + mid * .05, .15, .015) * np.clip(.55 + mid * .9 - smooth(cv, .1, .6) * .4, 0, 1) * .75; col = mix(col, c.get('mud', srgb('4b4034')) * (1 + .5 * hair)[:, None], mud * legs); rough = rough + .1 * mud; col = col * np.clip(.55 + .55 * ao, 0, 1.05)[:, None]; return dict(col=col, rough=np.clip(rough, .2, .95), H=H, glow=glo)
        return f
    # ---- Together --------------------------------------------------------------------------------------------------------------------
    def hide(s, bites=(), **e): x = Sculpt(.02); s.torso(x); s.neck(x); s.foreleg(x); s.hindleg(x); s.tail(x); s.head(x); s.ears(x, bites, **e); return x
    def jawness(s, v):
        # How far each point goes with the lower jaw: all or nothing at the lips, a slow passage over the cheek behind the corner of the mouth.
        x, f, u = s.to_head(np.asarray(v, float)); m = np.interp(f, *np.array(s.MOUTH).T); back = np.clip((.074 - f) / .055, 0, 1); w = .0015 + .034 * back; return np.clip((m - .012 * back - u) / w * .5 + .5, 0, 1) * smooth(f, -.032, .018)
    def carrier(s, p, sk, sigma=.012, spread=8):
        # Shares of the bones for one mesh: by the shapes they are made of, spread over the skin, and the jaw set apart cleanly.
        def f(v):
            names = list(s.B); n = len(names); ix = {k: i for i, k in enumerate(names)}; A = np.eye(n, dtype=bool)
            for k, (_, u) in s.B.items():
                if u: A[ix[k], ix[u]] = A[ix[u], ix[k]] = True
            near = (A.astype(int) @ A.astype(int)) > 0; D = sk.owners(v, names); D[:, ix['Skull']] = np.minimum(D[:, ix['Skull']], D[:, ix['Jaw']]); D[:, ix['Jaw']] = 1e3; b = D.argmin(1); D = np.where(near[b], D, 1e3); w = np.exp(-(D - D.min(1, keepdims=True)) / sigma); w /= w.sum(1, keepdims=True); w = even(v, p.f, w, spread, .3); j = s.jawness(v) * w[:, ix['Skull']]; w[:, ix['Jaw']] = j; w[:, ix['Skull']] -= j; w[w < .01] = 0; return {k: w[:, i] for k, i in ix.items() if w[:, i].any()}
        return f


import calm
from scipy.ndimage import gaussian_filter1d
# ---- How it moves ------------------------------------------------------------------------------------------------------------------
from anim import *
# id: socket, damage, nearest, reach, startup, active, recovery, cooldown, advance, radius, weight, and the rest where it matters.
def bone_stuff(m, col='b3a68c', stain='4d3f30', wet=0.):
    P = m['P']; n = fbm(P * 46 + m['seed'], 4, seed=2); big = fbm(P * 13, 3, seed=6); grain = fbm(P * (300, 90, 300), 3, seed=5); col, stain = (srgb(c) if isinstance(c, str) else c for c in (col, stain)); dirt = np.clip(1.15 - m['ao'] * 1.25 + n * .35 + big * .45, 0, 1); c = mix(col, stain, dirt * .85); c = c * (1 + .10 * grain + .12 * n)[:, None]; crack = smooth(abs(fbm(P * (48, 22, 48), 3, seed=8)), .030, .0) * smooth(big, -.1, .25); return dict(col=c * (1 - .5 * crack[:, None]), rough=np.clip(.60 + .18 * dirt + .05 * grain - .15 * smooth(m['cv'], .2, .8) - wet, .2, .95), H=.00015 * n + .00008 * grain - .00035 * crack)
def rib_mat(D, col, stain, crust='1c0f0b'):
    # Dry in the middle of the hole, dark and sinewy where the hide still holds it.
    def f(m):
        o = bone_stuff(m, col, stain); g, _ = D.gone(m['P']); n = fbm(m['P'] * (90, 40, 160), 3, seed=23); k = smooth(g + n * .35, .62, 1.02); o['col'] = mix(o['col'], srgb(crust) * (1 + n)[:, None], np.clip(k * .85 + smooth(n, .18, .5) * .35, 0, .92)); o['rough'] = mix(o['rough'], .5, k); o['H'] = o['H'] + .0004 * n * k; return o
    return f
def lid_stuff(deep='100c0c', skin='3a2e2b'):
    def f(m): P = m['P']; n = fbm(P * 240, 3, seed=9); w = smooth(m['ao'], .35, .8); return dict(col=mix(srgb(deep), srgb(skin), np.clip(.15 + .45 * w + n * .5 + smooth(m['cv'], .1, .7) * .3, 0, 1)), rough=np.clip(.42 + .30 * w, .2, .9), H=.00018 * n)
    return f
def tooth_stuff(m): r = bone_stuff(m, 'a89a76', '4f3820'); r['rough'] = np.clip(r['rough'] - .30, .22, .6); return r
def claw_stuff(m): P = m['P']; n = fbm(P * (260, 50, 260), 3, seed=7); tip = smooth(m['cv'], .1, .7); return dict(col=mix(srgb('1c1917'), srgb('6b5d4a'), np.clip(.18 + n * .55 + tip * .5, 0, 1)), rough=.46 + .12 * n - .1 * tip, H=.00018 * n)
def tongue_stuff(m): n = fbm(m['P'] * 250, 3, seed=7); return dict(col=mix(srgb('6a3438'), srgb('2f181c'), np.clip(.5 + n, 0, 1)), rough=.36, H=.0003 * n)
def eye_stuff(D, iris, glow, power=1., white='3a3230', blind=0, pupil=.90, burn=.9):
    # Set deep, wet; the light is behind the pupil, not painted on. blind: which side has gone to milk (1 left, -1 right).
    iris, glow, white = srgb(iris), srgb(glow), srgb(white)
    def f(m):
        P = m['P']; sg = np.sign(P[:, :1]); q = P * np.concatenate([sg, 0 * sg + 1, 0 * sg + 1], 1) - D.eye; a = q @ D.gaze / D.eye_r; it = smooth(a, .55, .66); pu = smooth(a, pupil, pupil + .04); ring = smooth(np.abs(a - .60), .06, .0); n = fbm(P * 900, 3, seed=3); c = mix(mix(white, white * .5, np.clip(.5 + n, 0, 1)), iris * (1 + .5 * n)[:, None], it); c = mix(c, np.full(3, .004, np.float32), np.clip(pu + ring * .6, 0, 1)); g = glow * (power * (it * (1 - pu) * (.45 + .5 * np.clip(n, 0, 1)) * (1 - .6 * smooth(a, .80, .58)) + pu * burn))[:, None]
        if blind: d = (sg[:, 0] == blind); c = np.where(d[:, None], mix(srgb('8d8a80'), srgb('4a4038'), np.clip(.22 + fbm(P * 160, 3, seed=4) * .5 + smooth(a, .75, .35) * .7, 0, 1)), c); g = np.where(d[:, None], 0, g)
        return dict(col=c, rough=.10, glow=g)
    return f
def lights_stuff(ember, power=1.):
    ember = srgb(ember)
    def f(m): P = m['P']; n = fbm(P * 42, 4, seed=3); v = smooth(np.abs(n), .11, .0); w = smooth(fbm(P * 11, 3, seed=5), -.25, .30); return dict(col=mix(srgb('38202a'), srgb('130d12'), np.clip(.5 + n, 0, 1)), rough=.48 + .1 * n, H=.0012 * n - .0009 * v, glow=ember * (power * (.05 + 1.5 * v ** 2 * w))[:, None])
    return f
def hair_sheet(cells_, ragged=None, **k): return _pelt.fur_sheet(cells_, **k)
def coat_cells(dark, light, streak=None, head=None):
    # The same locks twice over: as they are on the back and as they are below. dark, light: (root, middle, tip)
    o = {}
    for tag, (a, b, c) in (('_d', dark), ('_l', light)):
        k = dict(root=a, mid=b, tip=c, vary=.42, streak=streak, streaks=.07 if streak else 0); o['clump' + tag] = dict(n_=2, share=1.35, n=110, tips=5, body=.68, ragged=.45, thick=(2.8, 1.3), **k); o['wisp' + tag] = dict(n_=1, share=.8, n=30, tips=3, gather=.7, ragged=.5, body=.35, thick=(2.8, 1.3), **k); o['short' + tag] = dict(n_=2, share=.9, n=60, tips=5, gather=.3, body=.55, ragged=.5, roots=.10, thick=(2.7, 1.3), **k); o['nap' + tag] = dict(_pelt.NAP, **{**k, 'root': mix(srgb(a), srgb(b), .82), 'mid': mix(srgb(b), srgb(c), .25), 'n_': 1, 'body': .0, 'n': 44, 'tips': 4, 'vary': .22, 'thick': (2.6, 1.3)})
    if head: a, b, c = head; k = dict(root=mix(srgb(a), srgb(b), .8), mid=mix(srgb(b), srgb(c), .25), tip=c, vary=.25); o['nap_h'] = dict(_pelt.NAP, **{**k, 'n_': 1, 'body': .0, 'n': 44, 'tips': 4, 'thick': (2.6, 1.3)}); o['short_h'] = dict(n_=1, share=.9, n=60, tips=5, gather=.3, body=.5, ragged=.5, roots=.10, thick=(2.7, 1.3), **{**k, 'root': a, 'mid': b})
    return o
# ---- Hair ------------------------------------------------------------------------------------------------------------------------------
def fur(D, body, plan, seed=1):
    # plan: rows of dict(name, box, n, long, wide, cell, and what scatter and grow take besides). Nothing grows in the hole, on the face or where keep says no.
    out = []
    for i, q in enumerate(plan):
        q = dict(q); coat = q.pop('coat', None); box, n, keep = q.pop('box'), q.pop('n'), q.pop('keep', None); apart = q.pop('apart', .0); flat = q.pop('flat', False); q.setdefault('swirl', .45); q.setdefault('uneven', .35); long, wide = q.pop('long'), q.pop('wide'); way = q.pop('way', D.way); q.update(dict(lift=.10, droop=0., curl=.12, segs=2, cols=1, cell='nap', clear=.0008, close=.0036, swirl=.35, patch=.035) | q) if flat else None
        def ok(P, N, keep=keep, all_=q.pop('all', False)):
            g, _ = D.gone(P); x, f, u = D.to_head(P); k = (g > 1.32) * (1. if all_ else np.where(f > -.012, 0, 1.)); return k * (keep(P, N) if keep else 1.)
        P, N = _pelt.scatter(body, box, n, ok, apart, seed + i); P = P - N * (.0025 if not flat else .0012)
        if len(P) < 1: continue
        lo = np.broadcast_to(np.asarray(long(P, N) if callable(long) else long, float), len(P)); cl = q.pop('cell'); dark = D.shade_of(P, N) + np.random.default_rng(seed + i).uniform(-.22, .22, len(P)) > .5
        mask = (np.ones(len(P), bool) if D.p.fade <= 0 else D.tone(P, N)[1] + np.random.default_rng(seed + 40 + i).uniform(-.3, .3, len(P)) > .5) if coat else None
        if flat or cl == 'short': q.setdefault('sink', .0014)
        for w, tag in ((dark, '_d'), (~dark, '_l')) if not coat else ((mask, coat), (~mask, '_d')):
            if w.sum() > 2:
                g = _pelt.grow(body, P[w], N[w], way, lo[w], wide, cell=cl + tag, seed=seed + 20 + i, **q); a, b = g['v'][:, 0].mean(1), g['v'][:, -1].mean(1); hi = body.at(b.astype(np.float32)); ok_ = hi < .60 * np.linalg.norm(b - a, axis=1) + .003
                for z in ('v', 'n', 'uv', 'root', 'flip', 'pick'): g[z] = g[z][ok_]
                if ok_.sum() > 2: out.append(g)
    return out
def on_head(D, f0=.17, f1=.06, under=1.):
    # The short coat of the head: thick behind the eyes, thinning over ten centimetres toward the nose; none on lids, lips, bare bone.
    def k(P, N): x, f, u = D.to_head(P); E = np.linalg.norm(np.stack([np.abs(P[:, 0]), P[:, 1], P[:, 2]], 1) - D.eye, axis=1) / D.p.head; um = np.interp(f, *np.array(D.MOUTH).T); return smooth(f, f0, f1) * (f > -.055) * (E > .0195) * ((np.abs(u - um) > .0135) | (f < .06)) * (D.skull_bare(P) < .05) * np.where(u < -.05, under, 1.)
    return k
def head_box(D): q = [D.h(x, f, u) for x in (-.085, .085) for f in (-.07, .20) for u in (-.12, .09)]; return tuple(np.min(q, 0)), tuple(np.max(q, 0))


STRIKES = dict(
    Bite=dict(socket='Muzzle', damage=9, reach=1.35, time=(.32, .17, .31), cooldown=.55, advance=.25, radius=.26, weight=1.5, stagger=.3, push=.5),
    Snap=dict(socket='Muzzle', damage=6, reach=1.45, time=(.30, .52, .34), cooldown=1.6, advance=.5, radius=.26, weight=.9, stagger=.25, push=.4, note='two bites, left then right, walking in'),
    Swipe=dict(socket='PawR', damage=9, reach=1.33, time=(.40, .22, .35), cooldown=.8, advance=.2, radius=.24, weight=1.1, stagger=.35, push=.6),
    Rake=dict(socket='PawL', damage=14, reach=1.45, time=(.58, .18, .52), cooldown=3.2, advance=.45, radius=.34, weight=.8, stagger=.8, push=1.3, armor=12, note='rears and comes down with both forepaws'),
    Lunge=dict(socket='Muzzle', damage=15, minimum=1.58, reach=2.95, time=(.50, .28, .42), cooldown=2.4, advance=1.91, radius=.30, weight=1.2, stagger=1., push=1.4, blockable=False),
    Harry=dict(socket='Muzzle', damage=10, reach=1.5, time=(.36, .20, .44), cooldown=1.4, radius=.34, weight=1.3, stagger=.4, push=.7, flank=True, side=1, note='whips round on whoever is behind it, on its left'),
    HarryR=dict(socket='Muzzle', damage=10, reach=1.5, time=(.36, .20, .44), cooldown=1.4, radius=.34, weight=1.3, stagger=.4, push=.7, flank=True, side=-1, note='and on its right'),
    Rift=dict(socket='Muzzle', damage=16, minimum=.6, reach=2.2, time=(.86, .50, .64), cooldown=9., radius=1., weight=.55, stagger=.9, push=1.8, blockable=False, armor=14, note='plants its feet and vomits the fire it carries'))
def dur(k): return sum(STRIKES[k]['time'])
def rig(D, post=None, tail=1.):
    # post: control -> degrees or metres added to every clip but the dying ones: how this one carries itself.
    B, J, h = D.B, D.J, D.h; limbs = {}; to, pd = J('ToeL'), J('PadL') + D.hindfoot
    for s in 'LR':
        m = V(1 if s == 'L' else -1, 1, 1); limbs['Fore' + s] = Limb('Shoulder' + s, 'Fore' + s, 'Paw' + s, 'Toe' + s, grip=V(to[0], to[1] - .030, 0) * m, follow=.35, fold=75, blade='Blade' + s, share=.38); limbs['Hind' + s] = Limb('Haunch' + s, 'Calf' + s, 'Hock' + s, 'Heel' + s, grip=V(pd[0], pd[1] - .026, 0) * m, follow=.4, fold=75, toe='Pad' + s)
    sp = [('EarL', J('EarL') + V(.04, .04, .08), 420, 16, .02, .6), ('EarR', J('EarR') + V(-.04, .04, .08), 420, 16, .02, .6), ('Tail', J('Tail2'), 150, 11, .10, .55), ('Tail2', J('Plume'), 110, 9, .12, .7), ('Plume', J('Plume2'), 90, 7.5, .14, .8), ('Plume2', J('Plume2') * 2 - J('Plume'), 80, 6.5, .16, .85), ('Tongue', J('TongueTip'), 260, 16, .1, .3), ('TongueTip', h(.002, .213, -.0455), 220, 15, .15, .35)]
    st = {'Body': (0, .015, -.055), 'Croup': (3, 0, 0), 'Withers': (2, 0, 0), 'Nape': (14, 0, 0), 'Crest': (6, 0, 0), 'Skull': (-14, 0, 0), 'Jaw': (7, 0, 0), 'Tail': (10, 0, 0), 'ForeL': (.012, -.03, 0), 'ForeR': (.012, .02, 0), 'HindL': (.012, .03, 0), 'HindR': (.012, -.02, 0)}
    for k in st:
        if k.endswith('R') and k[:-1] + 'L' in st: st[k] = (-st[k][0], *st[k][1:])
    stand = {k: (0, 0, 0) for k in st}; stand.update({'Jaw': (3, 0, 0), 'Nape': (4, 0, 0), 'Skull': (-2, 0, 0)}); R = calm.keep(Rig(B, limbs, sp, 'Croup', st))
    W = D.p.tell
    def C(n, L, keys=None, layer=None, **k):
        if post and n not in ('Death', 'Dead'): f = layer; layer = lambda u: {q: np.asarray(post.get(q, 0.), float) + (np.asarray(a.get(q, 0.), float)) for a in [f(u) if f else {}] for q in set(a) | set(post)}
        return R.clip(n, L, keys, layer, **k)
    breath = lambda k=1, a=1.: lambda u: {'Body': (0, 0, -.004 * a * (1 - cos(2 * pi * k * u)) / 2), 'Spine': (.8 * a * wave(u, k), 0, 0), 'Nape': (1.4 * a * wave(u, k, .15), 0, 0), 'Jaw': (2.2 * a * (1 + wave(u, k, .1)), 0, 0), 'Tongue': (2 * a * wave(u, k, .2), 0, 0)}
    # At rest: weight goes from side to side, the head hangs and lifts, an ear turns.
    C('Idle', 4.0, {'Skull': {0: (4, 0, 0), .9: (8, 9, 3), 1.5: (6, 11, 4), 2.3: (3, -10, -3), 3.0: (6, -8, -2)}, 'Nape': {0: (12, 0, 0), 1.2: (18, 6, 0), 2.6: (11, -7, 0)}, 'EarL': {1.3: (0, 0, 0), 1.42: (-14, 0, 14), 1.6: (0, 0, 0)}, 'EarR': {2.5: (0, 0, 0), 2.62: (-12, 0, -16), 2.8: (0, 0, 0)}, 'Tail': {0: (6, 0, 0), 1.: (6, 12, 0), 3.: (6, -12, 0)}, 'Body': {0: (0, 0, -.012), 1.4: (.012, 0, -.018), 3.0: (-.012, .004, -.016)}, 'Croup': {0: (0, 0, 0), 1.4: (0, 0, -1.5), 3.: (0, 0, 1.5)}}, breath(3), loop=True, base=stand)
    # Something heard: up, tall, still, one forefoot off the ground.
    C('Alert', 1.0, {'Body': {.18: (0, .02, .012), .6: (0, .015, .010)}, 'Nape': {.16: (-22, 0, 0), .5: (-18, 0, 0)}, 'Crest': {.18: (-10, 0, 0), .6: (-8, 0, 0)}, 'Skull': {.14: (22, 8, 0), .42: (19, -9, 4), .7: (18, 3, -3)}, 'Jaw': {.1: (0, 0, 0), .8: (0, 0, 0)}, 'EarL': {.08: (18, 0, -8), .8: (14, 0, -6)}, 'EarR': {.08: (18, 0, 8), .8: (14, 0, 6)}, 'ForeR': {.25: (0, .02, .07), .75: (0, .02, .065)}, 'ForeR.turn': {.25: (48, 0, 0), .75: (45, 0, 0)}, 'Tail': {.2: (-24, 0, 0), .8: (-18, 0, 0)}}, start=stand, base=stand, end=st)
    C('Guard', 1.2, {'Skull': {0: (-14, 0, 0), .4: (-12, 4, 5), .85: (-15, -4, -4)}, 'Body': {0: st['Body'], .55: (.012, .015, -.066), .9: (-.010, .018, -.060)}, 'Tail': {0: (10, 0, 0), .4: (12, 14, 0), .9: (12, -14, 0)}, 'Jaw': {0: (8, 0, 0), .3: (15, 0, 0), .6: (9, 0, 0), .9: (14, 0, 0)}}, breath(2, 1.2), loop=True)
    def shuffle(sg):
        def f(u):
            c = {}
            for n, ph in (('ForeL', 0), ('HindR', .08), ('ForeR', .5), ('HindL', .58)):
                x = (u - ph) % 1; k = min(1, x / .42); z = .045 * sin(pi * k) if x < .42 else 0; w = -cos(pi * k) if x < .42 else 1 - 2 * (x - .42) / .58; fr = n[0] == 'F'; c[n] = V(sg * w * (.055 if fr else -.045), 0, z); c[n + '.turn'] = V(35 * sin(pi * k) if x < .42 else 0, 0, 0)
            c['Croup'] = V(0, 5 * sg + 2 * wave(u), 2 * wave(u, 1, .2)); c['Withers'] = V(0, 7 * sg, 0); c['Nape'] = V(0, 13 * sg, 0); c['Skull'] = V(0, 10 * sg, 3 * sg); c['Body'] = V(0, 0, -.006 * (1 + wave(u, 2))); return c
        return f
    C('TurnLeft', .5, None, shuffle(1), loop=True); C('TurnRight', .5, None, shuffle(-1), loop=True)
    # Walk: a stalker's four-beat, head swinging low, shoulders rolling. Run: a double-suspension gallop, all in the back.
    wk = R.gait(dict(HindL=.0, ForeL=.24, HindR=.5, ForeR=.74), 5 / 2.75, .5, .58, dict(Hind=.05, Fore=.07), 40)
    C('Walk', .5, None, layers(wk, lambda u: {'Body': (.012 * wave(u, 1, .1), 0, .010 * wave(u, 2, .10)), 'Croup': (1.2 * wave(u, 2, .2), 4 * wave(u, 1, .0), 4 * wave(u, 1, .20)), 'Spine': (0, -4 * wave(u, 1, 0), -2 * wave(u, 1, .2)), 'Withers': (1.5 * wave(u, 2, .55), -5 * wave(u, 1, .25), -4 * wave(u, 1, .45)), 'Nape': (4 * wave(u, 2, .5), 4 * wave(u, 1, .25), 0), 'Skull': (-4 * wave(u, 2, .55), 3 * wave(u, 1, .3), 2 * wave(u, 1, .4)), 'Tail': (0, 12 * wave(u, 1, .1), 0), 'Jaw': (3 + 3 * wave(u, 2), 0, 0)}), loop=True)
    gl = R.gait(dict(HindL=.02, HindR=.12, ForeR=.46, ForeL=.58), 4.0, .44, .235, dict(Hind=.075, Fore=.14), 55, reach=0.02)
    C('Run', .44, None, layers(gl, lambda u: {'Body': (0, .02 * wave(u, 1, .2), .030 + .045 * wave(u, 1, .56)), 'Croup': (-13 * wave(u, 1, .92) - 3, 0, 2 * wave(u, 1, .1)), 'Spine': (15 * wave(u, 1, .88), 0, 0), 'Withers': (13 * wave(u, 1, .86), 0, 2 * wave(u, 1, .4)), 'Nape': (-14 * wave(u, 1, .90) - 8, 0, 0), 'Crest': (-4 * wave(u, 1, .92), 0, 0), 'Skull': (-3 * wave(u, 1, .9) + 6, 0, 0), 'Jaw': (8 + 6 * wave(u, 1), 0, 0), 'EarL': (-28, 0, 0), 'EarR': (-28, 0, 0), 'Tail': (8 + 16 * wave(u, 1, .1), 0, 0), 'Tail2': (10 * wave(u, 1, .2), 0, 0)}), loop=True, base={k: (0, 0, 0) for k in ('ForeL', 'ForeR', 'HindL', 'HindR')})
    C('Start', .31, {'Body': {.10: (0, .06, -.095), .22: (0, -.05, -.02)}, 'Croup': {.10: (-6, 0, 0), .22: (8, 0, 0)}, 'Spine': {.1: (8, 0, 0)}, 'Nape': {.1: (22, 0, 0), .22: (4, 0, 0)}, 'ForeL': {.12: (.012, -.03, .02), .24: (.012, -.16, .09)}, 'ForeL.turn': {.2: (45, 0, 0)}, 'HindR': {.2: (-.012, .05, 0)}, 'HindR.turn': {.24: (25, 0, 0)}})
    C('Stop', .42, {'Body': {0: (0, -.03, -.02), .12: (0, .05, -.085), .26: (0, .0, -.06)}, 'Croup': {.12: (-9, 0, 0)}, 'Withers': {.12: (6, 0, 0)}, 'Nape': {.12: (-6, 0, 0), .24: (20, 0, 0)}, 'ForeL': {0: (.012, -.12, .04), .1: (.012, -.13, 0), .3: (.012, -.03, 0)}, 'ForeR': {.1: (-.012, -.08, .0), .22: (-.012, -.03, .03), .34: (-.012, .02, 0)}, 'HindL': {.1: (.012, -.06, 0), .24: (.012, -.02, .03), .36: (.012, .03, 0)}})
    # ---- Blows
    a = STRIKES; t = a['Bite']['time']; q = t[0]
    C('Bite', dur('Bite'), {'Body': {.13: (.02, .075, -.080), .22: (.02, .080, -.085), q: (0, -.10, -.035), q + .1: (0, -.13, -.045), .62: (0, -.02, -.06)}, 'Croup': {.14: (-6 * W, 0, 0), .22: (-6 * W, 0, 0), q: (5, 0, 0)}, 'Withers': {.14: (-8 * W, 10, 6), .22: (-8 * W, 10, 6), q + .04: (-6, -4, 0)}, 'Nape': {.15: (-34 * W, 26, 0), .225: (-36 * W, 27, 0), q + .02: (26, -5, 0), q + .12: (24, -9, 0)}, 'Crest': {.15: (-22 * W, 8, 0), .225: (-22 * W, 8, 0), q + .02: (12, 0, 0)}, 'Tail': {.15: (-52, 10, 0), .24: (-50, 0, 0), .5: (4, 0, 0)}, 'Skull': {.15: (26 * W, -22, 30), .22: (24 * W, -20, 30), q - .02: (-30, 0, 12), q + .05: (-22, -4, -10), q + .12: (-16, -12, -18), .62: (-14, 2, 0)}, 'Jaw': {.14: (24, 0, 0), q - .05: (40, 0, 0), q + .03: (38, 0, 0), q + .075: (0, 0, 0), .60: (2, 0, 0)}, 'Tongue': {q: (-6, 0, 0)}, 'ForeR': {.07: (-.05, .01, .03), .14: (-.095, .0, 0), .52: (-.095, .0, 0), .62: (-.05, .01, .03), .70: (-.012, .02, 0)}, 'ForeL': {.06: (.05, -.03, .03), .13: (.085, -.04, 0), .20: (.085, -.05, 0), q - .02: (.040, -.17, .03), q + .06: (.016, -.18, 0), .66: (.012, -.17, 0), .74: (.012, -.08, .03)}, 'EarL': {q: (-30, 0, 0)}, 'EarR': {q: (-30, 0, 0)}})
    q = a['Snap']['time'][0]; r2 = q + .34
    C('Snap', dur('Snap'), {'Body': {.15: (.02, .07, -.085), q: (-.02, -.08, -.04), q + .14: (.0, .0, -.075), r2: (.02, -.13, -.035), r2 + .12: (.01, -.12, -.05)}, 'Withers': {.15: (4, -10, 0), q + .03: (-4, 8, 0), q + .15: (4, 10, 0), r2 + .03: (-5, -8, 0)}, 'Tail': {.15: (-46, -14, 0), .5: (-30, 14, 0), .9: (4, 0, 0)}, 'Nape': {.14: (-26 * W, -30, 0), .20: (-26 * W, -30, 0), q + .03: (24, 14, 0), q + .16: (-10, 16, 0), r2 + .03: (26, -12, 0)}, 'Crest': {.14: (-16 * W, -8, 0), .20: (-16 * W, -8, 0), q + .03: (0, 0, 0)}, 'Skull': {.14: (20 * W, 18, -28), .20: (18 * W, 16, -28), q - .01: (-30, 8, -22), q + .08: (-14, 18, 10), q + .18: (2, 12, 18), r2 - .02: (-34, -8, 24), r2 + .08: (-14, -20, -12)}, 'Jaw': {.12: (10, 0, 0), q - .04: (38, 0, 0), q + .02: (36, 0, 0), q + .07: (0, 0, 0), q + .16: (12, 0, 0), r2 - .05: (42, 0, 0), r2 + .02: (40, 0, 0), r2 + .07: (0, 0, 0), r2 + .24: (3, 0, 0)}, 'ForeR': {.07: (-.05, .02, .03), .14: (-.085, .02, 0), .20: (-.085, .01, 0), q - .02: (-.03, -.02, .04), q + .05: (-.014, -.13, 0), 1.0: (-.012, -.10, 0)}, 'ForeL': {.06: (.05, -.03, .03), .12: (.075, -.03, 0), q + .12: (.060, -.03, 0), r2 - .08: (.012, -.12, .05), r2 + .02: (.012, -.20, 0), 1.02: (.012, -.14, .02)}, 'HindL': {q + .1: (.012, .03, 0), r2: (.012, -.03, .03), r2 + .1: (.012, -.05, 0), 1.0: (.012, 0, .02)}})
    q = a['Swipe']['time'][0]
    C('Swipe', dur('Swipe'), {'Body': {.24: (.035, .075, -.045), q: (.0, -.07, -.02), q + .16: (-.02, -.09, -.07), .76: (-.01, -.01, -.06)}, 'Croup': {.24: (-9, 0, 4), q + .05: (-6, 0, -2)}, 'Spine': {.24: (-4, -5, 4), q + .1: (4, 6, -4)}, 'Withers': {.24: (-7, -14, 8), q: (-4, 2, 0), q + .14: (6, 16, -9)}, 'Nape': {.24: (4, -8, 0), q + .1: (14, 4, 0)}, 'Skull': {.24: (-10, 8, -10), q + .1: (-16, -8, 8)}, 'Jaw': {.2: (22, 0, 0), q + .1: (26, 0, 0)}, 'ForeR': {.10: (-.02, .02, .05), .26: (-.16, .02, .46), q - .02: (-.18, -.36, .44), q + .08: (.02, -.45, .27), q + .18: (.16, -.28, .08), q + .26: (.10, -.18, .0), .82: (-.0, -.06, .03)}, 'ForeR.turn': {.24: (-20, 0, 0), q - .02: (-55, 0, -10), q + .08: (-10, 30, 0), q + .2: (25, 20, 0), q + .27: (0, 0, 0)}, 'ForeR.shin': {.24: (25, 0, 0), q: (-10, 0, 0)}, 'ForeL': {.2: (-.03, -.03, 0), .8: (-.03, -.03, 0)}})
    q = a['Rake']['time'][0]
    both = {}
    for s, g in (('L', 1), ('R', -1)): both['Fore' + s] = {.12: (g * .012, -.03, 0), .30: (g * .02, -.03, .42), .46: (g * .05, -.22, .82), q - .06: (g * .05, -.44, .80), q + .03: (g * .02, -.50, .42), q + .11: (g * .015, -.42, .0), 1.02: (g * .012, -.38, .0), 1.16: (g * .012, -.16, .04)}; both['Fore' + s + '.turn'] = {.3: (45, 0, 0), .46: (-10, 0, 0), q - .05: (-50, 0, 0), q + .11: (0, 0, 0)}; both['Fore' + s + '.shin'] = {.32: (45, 0, 0), .46: (30, 0, 0), q: (-15, 0, 0)}
    C('Rake', dur('Rake'), {'Body': {.14: (0, .06, -.11), .46: (0, -.03, -.03), q: (0, -.12, -.01), q + .12: (0, -.20, -.085), 1.02: (0, -.17, -.075)}, 'Croup': {.14: (4, 0, 0), .46: (-50, 0, 0), q - .03: (-46, 0, 0), q + .11: (5, 0, 0), .95: (3, 0, 0)}, 'Spine': {.46: (-8, 0, 0), q + .11: (7, 0, 0)}, 'Withers': {.46: (-4, 0, 0), q + .11: (8, 0, 0)}, 'Nape': {.14: (20, 0, 0), .46: (20, 0, 0), q + .11: (4, 0, 0)}, 'Skull': {.46: (18, 0, 0), q + .1: (-26, 0, 0), .95: (-22, 0, 0)}, 'Jaw': {.4: (30, 0, 0), q + .1: (34, 0, 0), .9: (12, 0, 0)}, 'HindL': {.46: (.03, .05, 0), 1.0: (.03, -.03, 0)}, 'HindR': {.46: (-.03, .0, 0), 1.0: (-.03, -.06, 0)}, **both})
    q = a['Lunge']['time'][0]; e = q + .28
    fl = {}
    for s, g, d in (('L', 1, 0), ('R', -1, .03)): fl['Fore' + s] = {.09 + d: (g * .07, -.05, .035), .18 + d: (g * .125, -.075, 0), .37: (g * .125, -.075, 0), q - .05 + d: (g * .05, -.15, .13), q + .04: (g * .035, -.40, .42), e - .10: (g * .03, -.40, .26), e + d: (g * .015, -.22, 0), 1.1: (g * .012, -.05, 0)}; fl['Fore' + s + '.turn'] = {.32: (0, 0, 0), q - .04: (40, 0, 0), q + .05: (-35, 0, 0), e - .08: (-20, 0, 0), e + d: (0, 0, 0)}; fl['Hind' + s] = {.42: (g * .012, .02, 0), q + .02: (g * .012, .14, .02), q + .12: (g * .02, .28, .20), e - .04: (g * .02, .06, .20), e + .10 + d: (g * .012, -.10, 0), 1.08: (g * .012, 0, 0)}; fl['Hind' + s + '.turn'] = {.40: (0, 0, 0), q + .02: (45, 0, 0), q + .12: (80, 0, 0), e: (30, 0, 0), e + .1: (0, 0, 0)}
    C('Lunge', dur('Lunge'), {'Body': {.22: (0, .10, -.150), .39: (0, .12, -.155), q + .02: (0, -.04, .07), q + .14: (0, -.10, .17), e: (0, -.10, .02), e + .12: (0, -.06, -.12), 1.05: (0, 0, -.07)}, 'Croup': {.22: (13, 0, 0), .37: (13, 0, 0), q: (-22, 0, 0), q + .14: (-6, 0, 0), e: (12, 0, 0), e + .12: (0, 0, 0)}, 'Spine': {.22: (4, 0, 0), .37: (4, 0, 0), q + .08: (-9, 0, 0), e + .1: (8, 0, 0)}, 'Withers': {.34: (4, 0, 0), q + .08: (-6, 0, 0)}, 'Nape': {.22: (-20 * W, 0, 0), .37: (-22 * W, 0, 0), q + .1: (22, 0, 0), e + .08: (6, 0, 0)}, 'Crest': {.24: (-14 * W, 0, 0), .37: (-14 * W, 0, 0), q + .06: (0, 0, 0)}, 'Skull': {.24: (10 * W, 0, 26), .37: (8 * W, 0, 30), q: (-22, 0, 0), q + .2: (-28, 6, 14), e + .08: (-12, -8, -16)}, 'Jaw': {.24: (22, 0, 0), .37: (26, 0, 0), q: (26, 0, 0), q + .10: (46, 0, 0), q + .18: (44, 0, 0), q + .235: (0, 0, 0), e + .2: (2, 0, 0)}, 'EarL': {.34: (-30, 0, 0), e: (-34, 0, 0)}, 'EarR': {.34: (-30, 0, 0), e: (-34, 0, 0)}, 'Tail': {.20: (-66, 0, 0), .39: (-70, 0, 0), q + .1: (-20, 0, 0)}, 'Tail2': {.22: (-14, 0, 0), .39: (-14, 0, 0), q + .1: (0, 0, 0)}, **fl})
    q = a['Harry']['time'][0]
    C('Harry', dur('Harry'), {'Body': {.18: (-.05, .02, -.06), q + .04: (.10, .06, -.05), q + .16: (.10, .06, -.05), .84: (.02, .02, -.06)}, 'Croup': {.18: (0, -10, 0), q + .04: (0, 48, -6), q + .16: (0, 50, -6)}, 'Spine': {.18: (0, -10, 0), q + .04: (0, 34, -4), q + .18: (0, 34, 0)}, 'Withers': {.18: (0, -12, 0), q + .04: (0, 36, 0), q + .18: (0, 34, 0)}, 'Nape': {.18: (6, -20, 0), q: (12, 26, 0), q + .08: (20, 34, 0)}, 'Crest': {q + .05: (6, 14, 0)}, 'Skull': {.18: (-10, -18, 0), q - .02: (-30, 18, 24), q + .07: (-18, 24, -8), q + .2: (-10, 14, 0)}, 'Jaw': {q - .05: (40, 0, 0), q + .05: (40, 0, 0), q + .11: (0, 0, 0)}, 'ForeL': {.2: (.012, -.03, 0), q - .06: (.18, .06, .08), q + .06: (.30, .18, 0), .72: (.30, .18, 0), .88: (.12, .05, .07)}, 'ForeR': {.12: (-.012, .02, 0), q - .10: (.10, .0, .10), q + .03: (.26, .05, .0), .66: (.26, .05, 0), .82: (.08, .02, .07)}, 'HindL': {.2: (.012, .03, 0), q: (.02, .06, .0), .8: (.02, .06, 0)}, 'HindR': {.24: (-.012, -.02, 0), q - .04: (.02, -.08, .05), q + .05: (.05, -.12, 0), .74: (.05, -.12, 0), .9: (.0, -.05, .04)}})
    R.mirror('Harry', 'HarryR')
    q = a['Rift']['time'][0]; E2 = q + .5
    shake = lambda u: {'Skull': (1.6 * sin(u * 71), 1.8 * sin(u * 57), 0), 'Withers': (.8 * sin(u * 63), 0, .8 * sin(u * 49))} if .3 < u < E2 else {}
    C('Rift', dur('Rift'), {'Body': {.35: (0, .09, -.10), .72: (0, .11, -.12), q + .02: (0, -.05, -.05), E2: (0, -.07, -.055), E2 + .2: (0, -.01, -.10)}, 'Croup': {.6: (-4, 0, 0), q + .02: (4, 0, 0)}, 'Spine': {.4: (-7, 0, 0), .72: (-10, 0, 0), q + .02: (7, 0, 0), E2: (5, 0, 0)}, 'Withers': {.4: (-4, 0, 0), .72: (-7, 0, 0), q: (6, 0, 0)}, 'Nape': {.4: (-22, 0, 0), .74: (-38, 0, 0), q + .03: (22, -14, 0), q + .25: (22, 0, 0), E2: (22, 14, 0), E2 + .22: (30, 0, 0)}, 'Crest': {.74: (-16, 0, 0), q + .03: (8, 0, 0)}, 'Skull': {.4: (-2, 0, 0), .74: (-10, 0, 0), q + .03: (-36, -8, 0), E2: (-34, 8, 0), E2 + .22: (-8, 0, 0)}, 'Jaw': {.4: (12, 0, 0), .74: (20, 0, 0), q: (48, 0, 0), E2: (48, 0, 0), E2 + .14: (8, 0, 0)}, 'ForeL': {.14: (.06, -.03, .03), .26: (.110, -.03, 0), 1.66: (.110, -.03, 0), 1.82: (.05, -.03, .03)}, 'ForeR': {.30: (-.06, -.03, .03), .42: (-.110, -.03, 0), 1.70: (-.110, -.03, 0), 1.86: (-.05, 0, .03)}, 'HindL': {.36: (.03, .05, 0), 1.7: (.03, .05, 0)}, 'HindR': {.46: (-.03, .05, 0), 1.7: (-.03, .05, 0)}, 'EarL': {.6: (-32, 0, 0), E2: (-32, 0, 0)}, 'EarR': {.6: (-32, 0, 0), E2: (-32, 0, 0)}, 'Tail': {.7: (26, 0, 0), q: (-10, 0, 0)}}, shake)
    # ---- Hurts
    C('Flinch', .33, {'Body': {.07: (.02, .05, -.075)}, 'Withers': {.06: (-4, 9, 8)}, 'Nape': {.06: (-16, 16, 0), .16: (6, 4, 0)}, 'Skull': {.06: (-4, 14, 22), .18: (-14, -4, -6)}, 'Jaw': {.06: (28, 0, 0), .2: (6, 0, 0)}, 'ForeR': {.08: (-.02, .02, .03), .18: (-.02, .05, 0)}, 'EarL': {.05: (-34, 0, 0)}, 'EarR': {.05: (-34, 0, 0)}})
    C('HeavyHit', .56, {'Body': {.10: (.07, .12, -.10), .24: (.08, .14, -.12), .42: (.02, .04, -.07)}, 'Croup': {.10: (-4, 8, 10), .28: (2, 4, 6)}, 'Withers': {.09: (-8, 16, 16), .26: (6, 4, 4)}, 'Nape': {.09: (-28, 22, 0), .24: (22, 0, 0)}, 'Skull': {.09: (-6, 20, 30), .24: (2, -10, -14), .4: (-10, 0, 6)}, 'Jaw': {.08: (38, 0, 0), .3: (10, 0, 0)}, 'ForeR': {.12: (.03, .10, .08), .24: (.05, .12, 0), .44: (0, .05, .03)}, 'ForeL': {.1: (.012, -.03, 0), .22: (.10, .05, .05), .32: (.10, .06, 0), .48: (.04, 0, .03)}, 'HindL': {.14: (.06, .08, .03), .24: (.09, .10, 0), .46: (.03, .05, .02)}, 'HindR': {.36: (.02, .06, 0)}, 'Tail': {.12: (24, 20, 0)}})
    C('Parried', .42, {'Body': {.09: (-.02, .13, -.03), .24: (-.02, .10, -.10)}, 'Croup': {.09: (-10, 0, 0), .24: (2, 0, 0)}, 'Withers': {.09: (-10, -8, -6)}, 'Nape': {.08: (-34, -10, 0), .22: (10, 0, 0)}, 'Skull': {.08: (-24, -10, -18), .2: (4, 8, 12)}, 'Jaw': {.06: (34, 0, 0), .2: (12, 0, 0)}, 'ForeL': {.10: (.03, .02, .16), .22: (.02, .07, 0), .34: (.012, .02, .03)}, 'ForeR': {.12: (-.03, .08, .12), .24: (-.02, .10, 0), .36: (-.012, .05, .03)}})
    C('Stunned', 1.4, {'Body': {0: (0, .03, -.14), .5: (.03, .03, -.155), 1.0: (-.03, .03, -.15)}, 'Croup': {0: (4, 0, 0), .5: (4, 0, 4), 1.: (4, 0, -4)}, 'Withers': {0: (8, 0, 0), .55: (8, 0, 6), 1.05: (8, 0, -6)}, 'Nape': {0: (26, 0, 0), .4: (30, 12, 0), .9: (26, -12, 0)}, 'Skull': {0: (-6, 0, 0), .45: (-4, 6, 16), .95: (-8, -8, -16)}, 'Jaw': {0: (18, 0, 0), .5: (24, 0, 0)}, 'EarL': {0: (-20, 0, 0)}, 'EarR': {0: (-20, 0, 0)}, 'Tail': {0: (30, 0, 0)}, 'ForeL': {0: (.06, -.06, 0)}, 'ForeR': {0: (-.06, .03, 0)}, 'HindL': {0: (.05, .06, 0)}, 'HindR': {0: (-.05, 0, 0)}}, breath(2, 1.6), loop=True)
    down = dict(Body=(0, .03, -.14)); C('Recover', .56, {'Skull': {.18: (4, 24, 20), .28: (0, -24, -20), .38: (-6, 14, 12)}, 'Nape': {.2: (20, 8, 0), .3: (18, -8, 0)}, 'Jaw': {.3: (20, 0, 0)}}, start={'Body': (0, .03, -.14), 'Croup': (4, 0, 0), 'Withers': (8, 0, 0), 'Nape': (26, 0, 0), 'Skull': (-6, 0, 0), 'Jaw': (18, 0, 0), 'Tail': (30, 0, 0), 'ForeL': (.06, -.06, 0), 'ForeR': (-.06, .03, 0), 'HindL': (.05, .06, 0), 'HindR': (-.05, 0, 0)})
    # Dying: the forelegs go first, it rolls onto its right side, and the head comes down last.
    # (pole: which way the knee points, so that the under leg lies on the floor)
    dead = {'Body': (-.13, .06, -.452), 'Croup': (0, 0, -84), 'Spine': (0, -4, -2), 'Withers': (0, -8, -3), 'Nape': (6, 0, 2), 'Crest': (2, 6, 0), 'Skull': (0, 9, 2), 'Jaw': (20, 0, 0), 'Tail': (8, 4, 0), 'Tail2': (0, 3, 0), 'Plume': (0, -3, 0), 'EarL': (-20, 0, 0), 'EarR': (0, 0, 50), 'HindR.pole': (-60, 0, 0), 'HindL.pole': (8, 0, 0), 'ForeL': (.30, -.05, .10), 'ForeR': (.34, -.02, .035), 'HindL': (.34, .06, .085), 'HindR': (.32, .10, .035), 'ForeL.turn': (40, 0, -78), 'ForeR.turn': (30, 0, -90), 'HindL.turn': (35, 0, -78), 'HindR.turn': (30, 0, -90)}
    dead.update(D.p.dead); z = {k: {} for k in dead}
    for k, v in dead.items(): v = V(*v) if not k.endswith('.pole') else V(v[0]); z[k] = {.62 if k in ('Body', 'Croup', 'Spine') else .72: tuple(v * (1.02 if k == 'Croup' else 1)), 1.3: tuple(v)}
    z['HindR.pole'].update({.46: (-60,)}); z['Body'].update({.12: (.02, .06, -.05), .30: (.01, -.02, -.23), .46: (-.05, .02, -.33)}); z['Croup'].update({.12: (-5, 4, 6), .30: (12, 0, 4), .46: (6, 0, -34)}); z['Nape'].update({.10: (-26, 12, 0), .34: (24, 0, 0), .62: (-14, -4, 8), .84: (8, -4, 2)}); z['Skull'].update({.10: (-10, 14, 20), .34: (8, 0, 0), .60: (-14, 10, 10)}); z['Jaw'].update({.1: (40, 0, 0), .4: (14, 0, 0), .7: (30, 0, 0)}); z['ForeL'].update({.14: (.03, -.10, .02), .34: (.08, .02, .02)}); z['ForeR'].update({.2: (-.02, .10, .02), .36: (.04, .12, .015)}); z['HindL'].update({.3: (.03, .03, 0), .46: (.14, .02, .03)}); z['HindR'].update({.3: (-.02, 0, 0), .48: (.10, .05, .01)})
    C('Death', 1.3, z, end=dead, swing=.3); C('Dead', .1, None, start=dead, end=dead, swing=0)
    return R


