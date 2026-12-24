# The Burrower: a wedge pushed from behind. The skull is the wedge: broad at the neck, flat and horny at the lip, and everything the beast has in
# the way of strength is packed behind it into two shoulders and two spades. Blind; it listens with a pair of ribbed membranes that lie back along
# the neck while it digs (each breaks off by itself: FrillL, FrillR). Under all that callus the belly is as soft as a mole's.
import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'forge'))
from parts import *
from walker import *
import pelt as _pelt
NAME = 'Burrower'
B = {}
def bone(k, at, up=None, sym=False):
    B[k] = (V(*at), up)
    if sym: B[other(k)] = (V(*at) * (-1, 1, 1), other(up) if up and up[-1] == 'L' else up)
bone('Rig', (0, 0, 0)); bone('Croup', (0, .50, .87), 'Rig'); bone('Spine', (0, .15, .95), 'Croup'); bone('Withers', (0, -.22, 1.02), 'Spine'); bone('Nape', (0, -.55, 1.06), 'Withers'); bone('Skull', (0, -.85, 1.03), 'Nape'); bone('Jaw', (0, -.92, .93), 'Skull'); bone('MuzzleTip', (0, -1.40, .86), 'Skull'); bone('FrillL', (.150, -.80, 1.05), 'Skull', True)
bone('ShoulderL', (.25, -.42, .98), 'Withers', True); bone('ForeL', (.43, -.34, .63), 'ShoulderL', True); bone('FootL', (.36, -.66, .155), 'ForeL', True); bone('ClawL', (.35, -1.12, .03), 'FootL', True)
bone('HaunchL', (.22, .45, .84), 'Croup', True); bone('CalfL', (.33, .29, .50), 'HaunchL', True); bone('HeelL', (.31, .55, .13), 'CalfL', True); bone('Tail', (0, .66, .82), 'Croup'); bone('Tail2', (0, .92, .70), 'Tail'); bone('Tail3', (0, 1.18, .57), 'Tail2'); bone('TailTip', (0, 1.46, .47), 'Tail3')
J = lambda k: B[k][0]
HF, HU = unit((0, -.955, -.295)), unit((0, -.295, .955)); HA = ((1, 0, 0), HF, HU)
def h(x, f, u): return J('Skull') + V(x, 0, 0) + HF * f + HU * u
def to_head(P): q = P - J('Skull'); return P[:, 0], q @ HF, q @ HU
# The wedge: how far forward, half its width, half its height, where its middle lies.
WEDGE = np.array([(-.10, .150, .132, .004), (.02, .158, .134, .002), (.13, .153, .112, .000), (.25, .136, .084, -.004), (.37, .118, .058, -.008), (.48, .100, .036, -.008), (.57, .076, .019, -.006), (.61, .040, .010, -.005)])
def wedge(f): return [np.interp(f, WEDGE[:, 0], WEDGE[:, i]) for i in (1, 2, 3)]
MOUTH = ((.10, -.092), (.20, -.092), (.32, -.080), (.46, -.066))
# ---- Trunk -------------------------------------------------------------------------------------------------------------------------
TRUNK = ((-.60, 1.150, .700, .205), (-.46, 1.190, .560, .275), (-.30, 1.205, .470, .325), (-.12, 1.170, .425, .340), (.10, 1.105, .405, .325), (.28, 1.060, .430, .300), (.46, 1.020, .500, .262), (.60, .960, .600, .205), (.70, .905, .680, .140))
def trunk(s):
    own = lambda y: 'Withers' if y < -.05 else 'Spine' if y < .32 else 'Croup'
    for a, b in zip(TRUNK, TRUNK[1:]):          # a barrel, broad below where the bowels hang
        o = own((a[0] + b[0]) / 2); s.limb(o, [(0, y, lerp(l, t, .60), w * .95, (t - l) * .40) for y, t, l, w in (a, b)], .06); s.limb(o, [(0, y, lerp(l, t, .33), w, (t - l) * .33) for y, t, l, w in (a, b)], .07)
    s.limb('Nape', [(0, -.50, .955, .235, .235), (0, -.68, .985, .190, .190), (0, -.86, 1.005, .160, .150)], .08)
    # The great strap from the withers to the back of the skull that drives the wedge up; the ones beside it.
    s.muscle('Nape', (.055, -.20, 1.165), h(.060, -.06, .098), .095, .070, k=.045, bow=(.01, 0, .035), at=.4); s.muscle('Nape', (.20, -.34, 1.07), h(.120, -.050, .010), .100, .070, wide=(0, .3, 1), k=.04, bow=(.02, 0, 0), at=.35); s.muscle('Nape', (.07, -.52, .66), h(.085, .02, -.120), .080, .060, k=.04)
    s.muscle('Spine', (.070, -.10, 1.120), (.070, .56, .965), .070, .046, k=.035, at=.35)          # along the back
    for y in np.arange(-.02, .64, .062): s.ball('Spine' if y < .3 else 'Croup', (0, y, np.interp(y, [q[0] for q in TRUNK], [q[1] for q in TRUNK]) - .004), (.022, .026, .024), .030)
    s.muscle('Spine', (.30, .16, .80), (.16, .52, .60), .11, .05, wide=(0, .4, 1), k=.05)          # flank to groin
def folds(s):
    # Loose hide: rolls where the neck telescopes into the shoulders, behind the elbow, before the thigh.
    for j, (y, z, r) in enumerate(((-.560, .955, .262), (-.655, .975, .232), (-.745, .985, .205))): s.limb('Nape' if j else 'Withers', [(*(V(0, y + .045 * abs(sin(a)) - .05 * cos(a) * (cos(a) < 0), z) + V(sin(a) * r * .97, 0, cos(a) * r * .98)), .026 + .010 * sin(a * 3 + j)) for a in np.linspace(-pi * .98, pi * .98, 17)], .030, n=34)
    for j in range(3): s.line([(.30, -.05 + .055 * j, .92), (.345, -.02 + .05 * j, .74), (.30, .00 + .045 * j, .56), (.20, .01 + .04 * j, .45)], .024, .016)
    for j in range(3): s.line([(.20, .22 + .06 * j, .52), (.285, .20 + .055 * j, .66), (.285, .24 + .05 * j, .82)], .022, .014)
def tail(s):
    P = [(0, .60, .820, .128, .118), (0, .72, .780, .104, .098), (0, .92, .698, .078), (0, 1.06, .632, .064), (0, 1.18, .572, .053), (0, 1.32, .515, .037), (0, 1.42, .482, .024), (0, 1.468, .468, .013)]; C_ = curve(np.array([p + (p[3],) if len(p) == 4 else p for p in P]), 37)
    for a, b, n in ((0, 13, 'Tail'), (12, 25, 'Tail2'), (24, 37, 'Tail3')): s.limb(n, [tuple(x) for x in C_[a:b]], .05 if n == 'Tail' else .02, n=b - a)
    return C_
TC = tail(Sculpt(.02))
# ---- Forelimbs: a mole's arm on a badger's scale ------------------------------------------------------------------------------------
def _digit(x, y, dx, l, w): p = V(J('FootL')[0] + x, J('FootL')[1] + y, .088); q = p + V(dx * .45, -.074, -.008); return p, q, w, unit(V(dx, -1, 0)), l
DIGITS = [_digit(-.112, -.185, -.20, .150, .0300), _digit(-.060, -.222, -.08, .185, .0355), _digit(.000, -.234, .02, .200, .0375), _digit(.059, -.222, .12, .185, .0355), _digit(.110, -.186, .26, .145, .0300)]
def arms(s):
    a, b, c = J('ShoulderL'), J('ForeL'), J('FootL'); e = unit(c - b)
    # Blade and the packed muscle over it; then the short thick upper arm with its three heads running to a long elbow.
    s.limb('ShoulderL', [(.105, -.10, 1.150, .100, .050), (.185, -.24, 1.105, .120, .070), (*(a + (.005, .0, .03)), .125, .130)], .06, wide=(0, 1, .2), sym=True); s.limb('ShoulderL', [(*a, .135, .155), (*lerp(a, b, .5), .112, .130), (*b, .088, .098)], .05, sym=True)
    ol = b + (.018, .108, .062)
    s.muscle('ShoulderL', (.150, -.27, 1.150), lerp(a, b, .86) + (.045, -.020, .010), .142, .092, .45, .022, (0, 1, .2), (.096, .000, .024)); s.muscle('ShoulderL', (.190, -.07, 1.030), ol, .132, .098, .45, .024, (0, 1, .2), (.076, .034, .012)); s.muscle('ShoulderL', (.170, -.53, 1.010), b + (-.004, -.070, -.020), .100, .085, .45, .022, (0, 1, .2), (.058, -.050, 0)); s.muscle('ShoulderL', (.050, -.50, .650), lerp(a, b, .78) + (-.025, -.040, 0), .120, .075, .42, .035, (0, .5, 1), (.03, -.04, -.01)); s.muscle('ShoulderL', (.250, .12, .880), lerp(a, b, .62) + (-.01, .070, 0), .120, .055, .5, .035, (0, .3, 1), (.03, .02, 0))
    s.limb('ForeL', [(*ol, .036, .040), (*(b + (.010, .040, .025)), .055, .060)], .025, sym=True); s.limb('ForeL', [(*b, .092, .100), (*lerp(b, c, .3), .094, .104), (*lerp(b, c, .72), .072, .078), (*c, .086, .068)], .03, sym=True)
    s.muscle('ForeL', b + V(.045, -.02, .03), lerp(b, c, .92) + V(.035, -.02, .02), .066, .060, .28, .014, (0, 1, 0), (.036, -.016, .012)); s.muscle('ForeL', b + V(-.01, -.070, .02), lerp(b, c, .90) + V(-.02, -.02, .03), .062, .056, .28, .014, (0, 1, 0), (-.004, -.034, .014)); s.muscle('ForeL', ol + V(-.01, -.012, -.05), lerp(b, c, .94) + V(-.01, .045, -.01), .066, .060, .32, .014, (1, 0, 0), (0, .026, -.014)); s.muscle('ForeL', b + V(-.05, .02, -.01), lerp(b, c, .92) + V(-.05, .0, .0), .050, .054, .3, .014, (0, 1, 0), (-.018, 0, 0))
    # Wrist: a block of small bones, broader than the arm. The hand: a spade with a sixth, false finger along its inner edge.
    g = V(c[0], c[1], 0); s.ball('FootL', c + (0, -.005, .005), (.094, .070, .066), .025, sym=True); s.limb('FootL', [(*c, .088, .066), (*(g + V(0, -.095, .112)), .122, .062), (*(g + V(0, -.190, .092)), .146, .052)], .03, sym=True); s.ball('FootL', g + V(0, .000, .058), (.084, .066, .056), .070, sym=True); s.limb('FootL', [(*(g + V(-.075, -.015, .080)), .034), (*(g + V(-.128, -.085, .070)), .030, .036), (*(g + V(-.146, -.165, .062)), .018, .024)], .025, sym=True)
    s.ball('FootL', g + V(.055, -.155, .040), (.060, .062, .034), .025, sym=True); s.ball('FootL', g + V(-.055, -.155, .040), (.060, .062, .034), .025, sym=True)
    for p, q, w, d, l in DIGITS:
        s.limb('FootL', [(*(p + V(0, .070, .012)), w * .95), (*p, w * 1.14, w * 1.10), (*lerp(p, q, .52), w * .96, w * .98), (*q, w * 1.16, w * 1.12)], .012, sym=True); s.ball('FootL', p + V(0, -.004, w * .42), (w * .92, w * 1.05, w * .85), .014, sym=True)
        s.limb('FootL', [(*(lerp(c, p, .22) + V(0, 0, .050)), .009), (*(lerp(c, p, .7) + V(0, 0, .046)), .008), (*(p + V(0, 0, w * 1.0)), .010)], .014, sym=True)                       # sinews over the back of the hand
        s.limb('FootL', [(*(q + V(-w * 1.02, -.012, -.010)), .009), (*(q + V(-w * .70, -.016, w * .72)), .010), (*(q + V(0, -.018, w * 1.06)), .011), (*(q + V(w * .70, -.016, w * .72)), .010), (*(q + V(w * 1.02, -.012, -.010)), .009)], .008, sym=True, n=11)          # the fold the claw grows out of
        for u in (.30, .62): s.line([lerp(p, q, u) + V(-w, 0, w * .4), lerp(p, q, u) + V(0, -.004, w * 1.15), lerp(p, q, u) + V(w, 0, w * .4)], .008, .005)
# ---- Hindquarters: they push ---------------------------------------------------------------------------------------------------------
TOES = ((-.078, -.30, .024), (-.040, -.10, .027), (.000, .02, .028), (.040, .14, .027), (.076, .36, .024))
def legs(s):
    d, e, f = J('HaunchL'), J('CalfL'), J('HeelL'); il = V(.150, .36, 1.000); isc = V(.095, .700, .800)
    s.ball('Croup', il, (.030, .055, .030), .035, sym=True); s.limb('HaunchL', [(*(d + (-.03, .01, .0)), .135, .165), (*lerp(d, e, .5), .118, .150), (*e, .078, .088)], .05, sym=True)
    s.muscle('HaunchL', il + (.03, -.02, -.03), e + (.012, -.035, .050), .125, .082, .5, .020, (0, 1, .4), (.050, -.035, 0)); s.muscle('HaunchL', isc, e + (.012, .080, -.020), .125, .078, .42, .020, (0, 1, -.3), (.070, .040, 0)); s.muscle('HaunchL', (.080, .50, 1.000), d + (.115, .02, -.130), .125, .066, .5, .024, (0, 1, .2), (.040, .01, .02)); s.muscle('HaunchL', isc + (-.02, -.05, -.02), e + (-.045, .030, .010), .090, .070, .4, .025, (0, 1, 0), (.0, .02, 0))
    s.ball('CalfL', e + (.004, -.046, .008), (.046, .036, .052), .018, sym=True); s.limb('CalfL', [(*e, .074, .084), (*lerp(e, f, .35), .066, .086), (*lerp(e, f, .78), .047, .056), (*f, .058, .058)], .025, sym=True); s.muscle('CalfL', e + (.004, .070, .0), f + (0, .050, .055), .064, .058, .3, .014, (1, 0, 0), (0, .040, .022)); s.muscle('CalfL', e + (.034, -.005, -.02), lerp(e, f, .9) + (.020, -.012, 0), .038, .042, .3, .012, (0, 1, 0), (.014, -.010, 0)); s.limb('CalfL', [(*(lerp(e, f, .50) + (0, .066, .02)), .016), (*(f + (0, .052, .030)), .022)], .014, sym=True)
    g = V(f[0], f[1], 0); s.ball('HeelL', g + V(0, .018, .054), (.054, .058, .052), .065, sym=True); s.limb('HeelL', [(*f, .060, .060), (*(g + V(.0, -.075, .078)), .076, .054), (*(g + V(.003, -.165, .056)), .096, .042)], .025, sym=True); s.ball('HeelL', g + V(.003, -.150, .034), (.088, .056, .032), .030, sym=True)
    for x, dx, w in TOES: p = g + V(x, -.190 + abs(x) * .35, .046); q = p + V(dx * .06, -.060, -.008); s.limb('HeelL', [(*(p + V(0, .05, .010)), w * .9), (*p, w * 1.12), (*lerp(p, q, .5), w * .96), (*q, w * 1.10)], .010, sym=True); s.line([lerp(p, q, .5) + V(-w, 0, .006), lerp(p, q, .5) + V(0, 0, w * 1.1), lerp(p, q, .5) + V(w, 0, .006)], .007, .005)
# ---- Head: the wedge itself -----------------------------------------------------------------------------------------------------------
EYE = h(.138, .205, .026)
def head(s):
    S = 'Skull'; s.limb(S, [(*h(0, f, u), w, t) for f, w, t, u in WEDGE], .02, n=26); s.ball(S, h(0, -.02, .035), (.120, .105, .110), .04, axes=HA)
    s.limb(S, [(*h(0, .32, .040), .122, .018), (*h(0, .45, .018), .124, .022), (*h(0, .54, .004), .108, .021), (*h(0, .590, -.003), .082, .018), (*h(0, .612, -.006), .058, .013)], .018, n=16)          # the lip of the shovel: thick horn, ground blunt
    for q, r_ in ((h(-.088, .600, .000), (.042, .034, .050)), (h(-.121, .520, .010), (.020, .038, .040)), (h(.106, .572, .004), (.018, .026, .040)), (h(.030, .634, -.004), (.024, .012, .040))): s.ball(S, q, r_, .012, axes=HA, op=1)          # it works with its right side: worn away there, chipped here and there on the other
    s.limb(S, [(*h(0, -.09, .128), .030, .030), (*h(0, .04, .134), .034, .022), (*h(0, .17, .104), .030, .016), (*h(0, .32, .058), .022, .012)], .05)                      # keel
    s.muscle(S, h(.050, -.075, .100), h(.128, .100, -.085), .110, .058, .45, .030, (0, 1, .3), (.040, 0, .010)); s.muscle('Jaw', h(.146, .150, -.028), h(.108, .020, -.130), .074, .042, .45, .022, (0, 1, 0), (.016, 0, 0)); s.muscle('Jaw', h(.134, .185, -.048), h(.092, .080, -.140), .046, .030, .45, .016, (0, 1, 0), (.010, 0, 0))          # temple; the two layers of the chewing muscle
    s.limb(S, [(*h(.132, .245, -.030), .016, .022), (*h(.154, .165, -.022), .018, .022), (*h(.166, .080, -.012), .018, .022), (*h(.158, .000, -.004), .018, .024)], .022, sym=True)          # cheek arch, buried
    # The eye has closed over: a seed under a fold.
    s.ball(S, EYE, (.017,) * 3, .008, op=1, sym=True)
    for g in (1, -1): s.limb(S, [(*h(.122, .240, .024 + g * .005), .007), (*h(.140, .218, .026 + g * .016), .0085), (*h(.150, .188, .026 + g * .014), .0085), (*h(.153, .162, .024 + g * .004), .007)], .007, sym=True)
    for i in range(3): s.line([h(.154, .155 - .014 * i, .050 + .008 * i), h(.160, .138 - .016 * i, .024), h(.158, .148 - .014 * i, .000 - .006 * i)], .008, .005)
    # The ear: a slit with a rolled rim, at the root of the membrane.
    s.ball(S, h(.172, .010, .006), (.020, .012, .026), .010, axes=HA, op=1, sym=True); s.limb(S, [(*h(.160, .032, .034), .009), (*h(.170, .036, .006), .011), (*h(.162, .028, -.026), .009)], .010, sym=True)
    # Lips closed behind the teeth, as a digger must; the snout hangs under the shovel's lip.
    s.limb(S, [(*h(.136, .105, -.078), .020, .024), (*h(.128, .190, -.076), .020, .022), (*h(.106, .300, -.064), .020, .020), (*h(.076, .400, -.052), .019, .018), (*h(.034, .452, -.046), .018, .016), (*h(0, .460, -.045), .018, .016)], .018, sym=True)
    s.ball(S, h(0, .565, -.040), (.062, .058, .036), .016, axes=HA); s.ball(S, h(.026, .606, -.040), (.024, .018, .023), .010, axes=HA, sym=True); s.ball(S, h(.024, .628, -.042), (.0120, .024, .0110), .006, axes=HA, op=1, sym=True); s.line([h(0, .625, -.024), h(0, .622, -.062), h(0, .58, -.076)], .010, .008, sym=False)          # a wet pad of flesh that shows its nostrils from the front
    for i, (a, l) in enumerate(((-.30, .036), (.10, .050), (.50, .058), (.90, .052), (1.32, .042))): p = h(.052 * cos(a), .598, -.040 - .030 * sin(a)); q = p + V(cos(a), 0, 0) * l * .80 - HU * sin(a) * l * .70 + HF * l * .55; s.limb(S, [(*p, .0125), (*lerp(p, q, .5), .0105), (*(q - HU * .004), .0085)], .005, sym=True)          # feelers about the nostrils
    # Pads the whiskers stand in.
    for f in (.300, .345, .390):
        for u in (-.024, -.046): w, t, c = wedge(f); s.ball(S, h(w * (.97 - .5 * (u < -.03) * .12), f, u), (.0125, .0125, .0110), .010, axes=HA, sym=True)
    # Lower jaw: deep behind, a scoop in front, shut away under the wedge.
    s.limb('Jaw', [(*h(.112, .010, -.120), .032, .042), (*h(.110, .100, -.136), .032, .040), (*h(.092, .210, -.134), .030, .033), (*h(.066, .310, -.121), .028, .028), (*h(.034, .385, -.108), .026, .024), (*h(0, .402, -.105), .026, .024)], .022, sym=True, n=16); s.limb('Jaw', [(*h(0, .000, -.138), .090, .034), (*h(0, .180, -.148), .072, .028), (*h(0, .330, -.126), .044, .022)], .03)
    s.limb(None, [(*h(0, .105, -.0935), .150, .0040), (*h(0, .200, -.0925), .142, .0075), (*h(0, .320, -.0800), .122, .0085), (*h(0, .480, -.0650), .100, .0100)], .004, op=1, n=12); s.limb(None, [(*h(0, .085, -.088), .062, .016), (*h(0, .22, -.082), .058, .018), (*h(0, .36, -.066), .038, .014)], .010, op=1, n=9); s.limb(None, [(*h(0, .12, -.102), .058, .012), (*h(0, .24, -.098), .046, .012), (*h(0, .34, -.090), .026, .009)], .008, op=1, n=9)
    s.limb('Jaw', [(*h(0, .09, -.112), .040, .012), (*h(0, .21, -.106), .034, .011), (*h(0, .310, -.096), .022, .008)], .008)          # tongue
# ---- What stands out of the hide ------------------------------------------------------------------------------------------------------
def shield(P):
    # Callus on the head: 1 on it, 0 off it, its border lobed; and how far toward the lip of the shovel.
    x, f, u = to_head(P); w, t, c = wedge(f); r = np.sqrt((x / (w * 1.02)) ** 2 + np.clip((c + t * .95 - u) / (t * 1.15 + .012), 0, None) ** 2 * smooth(f, .60, .30)); lob = fbm(P * 13, 3, seed=4) * .22 + fbm(P * 42, 2, seed=8) * .08; k = smooth(r + lob, 1.02, .88) * smooth(f + lob * .12, -.135, -.115) * smooth(u, c - .010, c + .006); lip = smooth(f, .30, .47); return k.astype(np.float32), lip.astype(np.float32)
def callus(P, N=None):
    # Where the tunnel roof rubs: over the nape, the withers and down the back, thinning out to nothing.
    y, z = P[:, 1], P[:, 2]; top = np.interp(y, [-.86] + [q[0] for q in TRUNK], [1.150] + [q[1] for q in TRUNK]); w = np.interp(y, (-.80, -.62, -.30, .10, .50, .62), (.10, .13, .165, .115, .07, .03)); r = np.abs(P[:, 0]) / w + np.clip(top - z - .02, 0, None) * 5.5 + fbm(P * 9, 3, seed=14) * .55; return (smooth(r, 1.05, .70) * smooth(y, -.86, -.78) * smooth(y, .64, .54)).astype(np.float32)
def _plates(P, k, seed): q = cells(P * k, seed); return q[1] - q[0], q[0]
# The twenty-odd largest scutes of the head are pieces of horn of their own, large on the crown, small toward cheek and shovel; each stands free at its
# hinder edge. (across, forward, how large)
SCUTES = [(.004, -.070, .058), (-.006, .035, .064), (.005, .135, .055), (-.004, .222, .044), (.006, .292, .034), (.078, -.030, .046), (-.082, -.022, .050), (.080, .068, .050), (-.076, .082, .045), (.070, .158, .040), (-.072, .165, .044), (.064, .232, .033), (-.060, .240, .031), (.046, .300, .026), (-.050, .304, .028),
          (.130, .018, .032), (-.132, .034, .034), (.128, .092, .028), (-.127, .108, .026), (.114, .156, .023), (-.116, .172, .025), (.102, .216, .019), (-.100, .228, .020), (.003, .350, .025), (.036, .352, .019), (-.034, .356, .021)]
def _roof(x, f): w, t, c = wedge(f); return h(x, f, c + t * 1.05 * np.sqrt(np.clip(1 - (x / (w * 1.12)) ** 2, .02, 1)))
def scutes(bd):
    S = np.array([_roof(x, f) for x, f, r in SCUTES]); R_ = np.array([q[2] for q in SCUTES]); S, NN = bd.on(S); out = []; rn = np.random.default_rng(12); n = 15
    for i, (c, m, r) in enumerate(zip(S, NN, R_)):
        fw = unit(HF - m * (HF @ m)); sd = np.cross(m, fw); rim = []
        for a in np.linspace(0, 2 * pi, n, endpoint=False) + rn.uniform(-.12, .12, n):
            d = sd * cos(a) + fw * sin(a); t = np.linspace(.2, 1.35, 60) * r; q = c + d * t[:, None]; D = np.linalg.norm(q[:, None] - S[None], axis=2) - R_ * .8; own = D[:, i].copy(); D[:, i] = 9; k = np.argmax(D.min(1) - own < .0065); l = t[k] if (D.min(1) - own < .0065).any() else t[-1]; rim.append((a, min(l, r * 1.12) * rn.uniform(.93, 1.)))
        if i in (6, 12): rim = [(a, l * (.62 if .3 < a - (3.4 if i == 6 else .4) < 1.5 else 1)) for a, l in rim]          # two have lost a corner
        rows = []; hi = .0050 + .15 * r
        for u, e, p_ in ((1.02, 0, -.006), (1.03, .55, 0), (.95, .92, 0), (.62, 1.05, 0), (.30, 1.12, 0)):
            q = np.array([c + (sd * cos(a) + fw * sin(a)) * l * u for a, l in rim]); q, nn = bd.on(q); back = np.array([-sin(a) for a, _ in rim]); rows.append(q + nn * (p_ + hi * e * (1 + .42 * back * (u > .5)))[:, None])
        top = bd.on(c[None]); mid = top[0][0] + top[1][0] * hi * 1.12; v = np.concatenate(rows + [mid[None]]); f = []
        for j in range(len(rows) - 1):
            for k in range(n): a, b = j * n + k, j * n + (k + 1) % n; f += [(a, b, b + n), (a, b + n, a + n)]
        o = (len(rows) - 1) * n; f += [(o + k, o + (k + 1) % n, len(v) - 1) for k in range(n)]; out.append((v, np.array(f, np.int32)))
    return Piece('scute', *orient(joined(*out)) if False else joined(*out), scutem, 'Skull', dense=1.15)
def under_scutes(P):
    # 1 where one of them lies.
    S = np.array([_roof(x, f) for x, f, r in SCUTES]); R_ = np.array([q[2] for q in SCUTES]); return smooth((np.linalg.norm(np.asarray(P)[:, None] - S[None], axis=2) - R_).min(1), .006, -.004)
def raise_(g):
    from scipy.ndimage import gaussian_filter
    # Hide drawn over the flesh wherever it is not horn, hand or face; then scutes, rings and creases on top of it.
    P = g.points(); a = g.g; x, f, u = to_head(P.reshape(-1, 3)); f = f.reshape(a.shape); hand = smooth(P[..., 2], .24, .16); b = gaussian_filter(a, .030 / g.step, truncate=2.2); s_ = gaussian_filter(a, .010 / g.step, truncate=2.2); keep = np.clip(smooth(f, -.04, .06) + hand, 0, 1); a = a + (s_ - a) * (1 - keep) - np.clip(s_ - b, 0, None) * .75 * (1 - keep); del b, s_
    k = np.abs(a) < .024; Q = P[k]; del P; e = np.zeros(len(Q), np.float32); hd = Q[:, 1] < -.76; q = Q[hd]
    sh, lip = shield(q); d, c0 = _plates(q * (1, .82, 1), 21, 3); _, fo, _u = to_head(q); hem = np.exp(-((sh - .30) / .20) ** 2) * (sh > .01); growth = np.sin((fo + .012 * fbm(q * 14, 2, 5)) * 2 * pi / .021); big_ = under_scutes(q); e[hd] = sh * (.0075 - .0040 * big_ + (1 - big_) * (1 - lip) * (.0060 * smooth(d, .03, .26) - .0050) + lip * .0012 * growth * smooth(fo, .60, .50)) + .0045 * hem - .0030 * smooth(np.abs(fbm(q * (26, 9, 26), 3, 12)), .035, .0) * sh * lip
    q = Q[~hd]; ca = callus(q); d, c0 = _plates(q * (1, .78, .6), 17, 6); rag = smooth(ca + fbm(q * 24, 2, 7) * .3, .30, .62); e2 = rag * (.0045 + .0065 * smooth(d, .03, .26) - .0040)
    # rings of small scales down the tail
    dd, i = cKDTree(TC[:, :3]).query(q); L = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(TC[:, :3], axis=0), axis=1))]); T = np.gradient(TC[:, :3], axis=0); T /= np.linalg.norm(T, axis=1, keepdims=True); l = L[i] + ((q - TC[i, :3]) * T[i]).sum(1); on = smooth(q[:, 1], .70, .84) * (dd < .16); ph = (l + .003 * fbm(q * 20, 2, 3)) / np.interp(l, (0, L[-1]), (.034, .017)); fr = ph % 1; e2 += on * (.0052 * fr ** 1.6 * smooth(1 - fr, 0, .14) - .0020) * np.interp(l, (0, L[-1]), (1.1, .55))
    # creases that run round limbs and body
    be = smooth(q[:, 2], .62, .46) * (np.abs(q[:, 0]) < .27) * (q[:, 1] < .55); n = fbm(q * (7, 24, 10), 3, 21); e2 -= (.0017 * smooth(np.abs(n), .16, .0) * (1 - rag) * (1 - on) * smooth(q[:, 2], .20, .32)) * (1 - .3 * be); e[~hd] = e2
    a[k] -= e; g.g = a; return g
def flesh(): s = Sculpt(.03); trunk(s); folds(s); tail(s); arms(s); legs(s); head(s); s.under((0, 0, .003), (0, 0, -1), .010); return s
def jawness(v): x, f, u = to_head(np.asarray(v, float)); m = np.interp(f, *np.array(MOUTH).T); back = np.clip((.115 - f) / .09, 0, 1); w = .002 + .055 * back; return np.clip((m - .016 * back - u) / w * .5 + .5, 0, 1) * smooth(f, -.050, .030) * smooth(f, .500, .478)          # the lower jaw ends at .43: all that hangs under the shovel's lip is snout
def carrier(p, sk, sigma=.022, spread=7):
    def f(v):
        names = list(B); n = len(names); ix = {k: i for i, k in enumerate(names)}; A = np.eye(n, dtype=bool)
        for k, (_, up) in B.items():
            if up: A[ix[k], ix[up]] = A[ix[up], ix[k]] = True
        near = (A.astype(int) @ A.astype(int)) > 0; D = sk.owners(v, names); D[:, ix['Skull']] = np.minimum(D[:, ix['Skull']], D[:, ix['Jaw']]); D[:, ix['Jaw']] = 1e3; b = D.argmin(1); D = np.where(near[b], D, 1e3); w = np.exp(-(D - D.min(1, keepdims=True)) / sigma); w /= w.sum(1, keepdims=True); w = even(v, p.f, w, spread, .3); j = jawness(v) * w[:, ix['Skull']]; w[:, ix['Jaw']] = j; w[:, ix['Skull']] -= j; w[w < .01] = 0; return {k: w[:, i] for k, i in ix.items() if w[:, i].any()}
    return f
# ---- The hearing membranes -------------------------------------------------------------------------------------------------------------
RAYS = 7; ARC = np.radians(V(-64, -36, -18, 8, 27, 53, 73)); LONG = V(.165, .235, .250, .300, .278, .272, .190); LEN = {1: LONG * V(1, 1, .96, 1, 1.04, .70, 1), -1: LONG * V(.9, .62, 1, .94, 1, 1.03, .8)}; HANG = V(.075, .085, .120, .105, .135, .095, .070)          # each side has lost the end of one rib
def _ray(a, l, v, k=0.):
    # A rib of gristle: out of the cuff behind the ear, back along the neck, its end curling outward.
    d = unit(V(.60 * cos(a) + .10, .62 + .12 * k, .86 * sin(a) + .10)); side = V(.72, -.30, 0); g_ = np.interp(a, ARC, HANG); return J('FrillL') + V(.030 * cos(a), .012, .062 * sin(a)) + d * l * v + unit(side) * .050 * v * v - V(0, 0, g_) * max(v, 0) ** 2.4 * (l / .28) + V(.008, .014, .012) * sin(v * 6 + a * 5) * v
def cuff(s):
    # The gristle and muscle they are spread by: part of the head, not something stuck on it.
    O = J('FrillL'); s.limb('Skull', [(*(O + V(.012 * cos(a) - .012, -.006, .078 * sin(a))), .024, .028) for a in np.linspace(-1.45, 1.45, 7)], .024, sym=True, n=13); s.muscle('Nape', O + (.000, -.010, -.035), (.215, -.53, .930), .040, .026, k=.022); s.muscle('Nape', O + (-.02, -.005, .055), (.130, -.54, 1.130), .040, .024, k=.022)
    for a in ARC: s.limb('Skull', [(*_ray(a, .26, -.10), .012), (*_ray(a, .26, .02), .0150), (*_ray(a, .26, .10), .0120)], .012, sym=True)
def fan(sg):
    M = V(sg, 1, 1); cols = (RAYS - 1) * 5 + 1; rows = 9; P = np.zeros((rows, cols, 3)); T = np.zeros((rows, cols)); tear = {11: .74, 12: .40, 13: .58, 14: .84, 22: .80, 3: .82, 27: .66, 28: .74} if sg > 0 else {6: .70, 7: .52, 8: .66, 17: .88, 18: .46, 19: .74, 27: .80, 2: .78}; LONG_ = LEN[sg]
    for j in range(cols):
        u = j / 5; i = min(RAYS - 2, int(u)); w = u - i; a = lerp(ARC[i], ARC[i + 1], w); l = lerp(LONG_[i], LONG_[i + 1], w) * (1 - (.16 + .10 * ((i * 5 + (sg > 0)) % 3)) * sin(pi * w)) * tear.get(j, 1.)
        for k in range(rows): v = k / (rows - 1); p = _ray(a, l, .02 + .98 * v) - V(.60, -.20, 0) * .034 * sin(pi * w) * sin(pi * min(1, v * .85)) - V(0, 0, .020) * sin(pi * w) * v * v; P[k, j] = p; T[k, j] = .0070 * (1 - v) + .0026
    rays = []
    for i, (a, l) in enumerate(zip(ARC, LONG_)):
        n = 11; q = [_ray(a, l * 1.045, v) for v in np.linspace(-.04, 1, n)]; rays.append(swept([(*p, (.0105 * (1 - v) ** 1.3 + .0022) * (1.28 if k in (4, 7) else 1.)) for k, (p, v) in enumerate(zip(q, np.linspace(0, 1, n)))], 7))
    b = 'FrillL' if sg > 0 else 'FrillR'; m = orient(sheet(P * M, T)); r = joined(*rays); r = (r[0] * M, r[1] if sg > 0 else r[1][:, ::-1]); return [Piece('fan', *m, fanm, b, dense=1.2, thin=True), Piece('ray', *r, raym, b)]
# ---- Horn and tooth --------------------------------------------------------------------------------------------------------------------
def spade(q, w, d, l, bow=.030, tip=.013, wear=.42):
    # A digger's claw: a gutter of horn, thick through, broad to the end and ground off blunt.
    n = 9; c = []; s = q + V(0, .016, .004)
    for i in range(n): u = i / (n - 1); z = lerp(s[2], tip, u ** 1.35) + bow * sin(pi * min(1, u * 1.1)) ** 1.0; c.append((s[0] + d[0] * l * u, s[1] + d[1] * l * u, z, w * (1.04 - (1.04 - wear) * u ** 1.5) * (1 if u < .99 else .55), w * (.92 - .62 * u ** 1.2) * (1 if u < .99 else .5)))
    return swept(c, 10, (1, 0, 0), 14, shape=lambda a: 1 - .22 * max(0, -sin(a)) + .10 * max(0, sin(a)) ** 5)
def ivory():
    out = []; r = np.random.default_rng(3); short = {(1, 0): .80, (-1, 3): .66, (1, 3): .92, (-1, 1): .94}
    for sg in (1, -1):
        M = V(sg, 1, 1); m = [spade(q * M, w, d * M, l * short.get((sg, i), 1.) * r.uniform(.95, 1.04), wear=.42 / short.get((sg, i), 1.) ** 1.5) for i, (p, q, w, d, l) in enumerate(DIGITS)]; g = V(J('FootL')[0], J('FootL')[1], 0) * M; e = V(J('HeelL')[0], J('HeelL')[1], 0) * M; q = 'L' if sg > 0 else 'R'; out.append(Piece('claw', *joined(*m), clawm, 'Foot' + q, dense=1.25)); L = []
        for x, dx, w in TOES: p = e + V(x * sg + dx * .06 * sg, -.250 + abs(x) * .35, .038); L.append(spade(p, w * .92, unit(V(dx * sg, -1, 0)), .062 * r.uniform(.85, 1.08), .010, .008, .36))
        out.append(Piece('claw', *joined(*L), clawm, 'Heel' + q))
    up_, dn = [], []; sq = lambda a: min(1.2, 1 / max(abs(cos(a)), abs(sin(a))))
    for sg in (1, -1):
        up_.append(swept([(*h(sg * .0205, .425, -.040), .0195, .013), (*h(sg * .0205, .474, -.066), .0195, .013), (*h(sg * .0195, .488, -.100), .0180, .011), (*h(sg * .0185, .480, -.134), .0150, .0030)], 8, (1, 0, 0), 9, shape=sq)); dn.append(swept([(*h(sg * .0165, .360, -.112), .0155, .012), (*h(sg * .0165, .425, -.098), .0155, .012), (*h(sg * .0160, .458, -.078), .0140, .010), (*h(sg * .0155, .466, -.056 - .010 * (sg < 0)), .0120, .0030)], 8, (1, 0, 0), 9, shape=sq))
        for i in range(6): f = .150 + i * .040; x = sg * np.interp(f, [.14, .36], [.094, .062]); up_.append(fang(h(x, f, -.078 + .06 * max(0, f - .2)), -HU + V(sg * .10, 0, 0), .026 - .0015 * i, .0125, (0, .1, 0), 7)); dn.append(fang(h(x * .95, f + .018, -.116 + .05 * max(0, f - .2)), HU + V(sg * .08, 0, 0), .025, .0115, (0, .1, 0), 7))
    return out + [Piece('tooth', *joined(*up_), toothm, 'Skull', dense=1.2), Piece('tooth', *joined(*dn), toothm, 'Jaw', dense=1.2)]
# What it has carried out of the ground: a corner of dressed stone with its mortar, driven into the hump long ago and healed round; dead roots caught under the callus.
_n = unit((-.52, -.34, .80)); _t = unit(np.cross(_n, (.25, .9, .3))); STONE = (V(-.150, -.300, 1.150), _n, _t, np.cross(_n, _t))
def stone(bd):
    p, n = bd.on(STONE[0][None]); c = p[0]; n = STONE[1]; t, o = STONE[2], STONE[3]; s = Sculpt(.02).box('Withers', c + n * .012, (.052, .038, .050), .006, axes=(t, o, n)); s.under(c + n * .046 + t * .030, unit(n + t * .9), .004, 2); s.under(c + n * .030 - o * .034, unit(-o * 1. + n * .7 + t * .3), .004, 2); s.under(c + n * .054, unit(n - .25 * o), .003, 2); g = s.field(.0045); k = abs(g.g) < .02; P = g.points()[k]; g.g[k] += .0035 * fbm(P * 34, 4, 3) + .0016 * fbm(P * 90, 2, 5); return g
def roots(bd):
    out = []
    for P, r in ((((.10, -.52, 1.17), (.14, -.40, 1.19), (.21, -.28, 1.17), (.24, -.12, 1.10), (.30, .02, 1.00), (.32, .08, .90)), .0125), (((.21, -.28, 1.17), (.27, -.24, 1.10), (.31, -.12, 1.01), (.36, -.06, .90)), .0080), (((-.02, .18, 1.12), (.06, .27, 1.09), (.14, .36, 1.05), (.17, .47, .98), (.24, .54, .90)), .0100)):
        L = curve(np.array(P), 30); p, n = bd.on(L); u = np.linspace(0, 1, 30); L = p + n * (r * (.35 + .5 * np.sin(u * 11 + r * 900)) + .016 * smooth(u, .84, 1.) - .010 * smooth(u, .10, .0))[:, None]; out.append(swept([(*q, r * (1.05 - .72 * w) * (1 + .22 * sin(w * 37))) for q, w in zip(L, u)], 6))
    return joined(*out)
def build(size=2048, fine=.0050, layout=True):
    bd = body(); hd = Piece.of('skin', raise_(bd.field(fine)), skinm, 25000, bd); hd.bone = carrier(hd, bd)
    rt = Piece('root', *roots(bd), rootm); w_ = carrier(rt, bd, spread=3); rt.bone = w_; ps = [hd, scutes(bd), Piece.of('stone', stone(bd), stonem, 420, 'Withers'), rt] + fan(1) + fan(-1) + ivory() + [Piece('eye', *orb(EYE * (q, 1, 1), unit(V(q, -.3, .15)), .0145, 14, 9), lambda m: dict(col=mix(srgb('15110f'), srgb('57555a'), np.clip(.35 + fbm(m['P'] * 160, 3, 2), 0, 1)), rough=.10), 'Skull', dense=1.5) for q in (1, -1)]
    return Beast(NAME, B, ps, size, bd, .022, 6) if layout else ps
def body():
    s = flesh(); cuff(s); c, n, t, o = STONE
    for a in np.linspace(0, 2 * pi, 9)[:-1]: s.ball('Withers', c + t * cos(a) * .066 + o * sin(a) * .054 - n * .004, (.026, .026, .020), .022)          # the hide has grown up round the stone
    return s
# ---- What it is made of ------------------------------------------------------------------------------------------------------------------
LIMBS = [(k, r) for k, r in (('ForeL', .13), ('FootL', .12), ('CalfL', .12), ('HeelL', .12))]
def belly(P, N): return smooth(P[:, 2] + .05 * fbm(P * 8, 3, 31), .66, .50) * smooth(-N[:, 2] + .25 * smooth(P[:, 2], .60, .46), -.10, .35) * (np.abs(P[:, 0]) < .31) * smooth(P[:, 1], -.62, -.50) * smooth(P[:, 1], .70, .58) * smooth(P[:, 2], .33, .40)
def way(P, N=None):
    # The coat is brushed back by the tunnel wall and hangs on the limbs.
    P = np.asarray(P, float); a = (smooth(P[:, 2], .66, .40) * (np.abs(P[:, 0]) > .20))[:, None]; side = smooth(np.abs(P[:, 0]), .05, .30)[:, None]; return np.concatenate([0 * a, 1 + 0 * a, -.18 - .60 * side], 1) * (1 - a) + np.array((0, .45, -1.)) * a
def coat(P, N):
    # Where long guard hair still stands, 0 to 1: a mantle over the shoulder, the skirt of the flank, the buttock and the back of each arm. Elsewhere the walls have worn it off.
    q = np.abs(P * (1, 0, 0)) + P * (0, 1, 1); blob = lambda c, r: np.sqrt((((q - V(*c)) / V(*r)) ** 2).sum(1)); d = np.min([blob((.24, -.30, 1.02), (.17, .22, .22)), blob((.33, -.10, .74), (.16, .22, .20)), blob((.31, .16, .66), (.14, .28, .14)), blob((.27, .52, .80), (.17, .21, .26)), blob((.45, -.23, .60), (.12, .12, .22))], 0); x, f, u = to_head(P)
    return (smooth(d + fbm(P * 7, 3, 3) * .55 + fbm(P * 22, 2, 5) * .18, 1.02, .78) * (callus(P) < .10) * (1 - belly(P, N)) * smooth(f, -.03, -.09) * smooth(P[:, 2], .33, .40)).astype(np.float32)
def skinm(m):
    P, N, cv, ao = m['P'], m['N'], m['cv'], m['ao']; X, Y, Z = P.T; q = np.abs(P * (1, 0, 0)) + P * (0, 1, 1); big, mid, fin = fbm(P * 5, 4, 1), fbm(P * 19, 4, 2), fbm(P * 85, 3, 3); x, f, u = to_head(P)
    sh, lip = shield(P); hd = Y < -.76; sh = sh * hd; ca = callus(P) * (1 - hd); d0, c0 = _plates(P * (1, .82, 1), 21, 3); d1, c1 = _plates(P * (1, .78, .6), 17, 6); rag = smooth(ca + fbm(P * 24, 2, 7) * .3, .30, .62); horn = np.clip(np.maximum(smooth(sh, .35, .75), rag), 0, 1); joint = np.where(hd, smooth(d0, .20, .03) * (1 - lip), smooth(d1, .20, .03)) * horn; big_ = under_scutes(P) * hd if len(P) < 9e6 else 0
    be = belly(P, N); hand = smooth(Z, .27, .14); head = smooth(f, -.10, .04) * hd; M = np.interp(f, *np.array(MOUTH).T); lips = hd * smooth(np.abs(u - M), .034, .012) * smooth(f, .08, .13) * smooth(f, .50, .47); snout = hd * smooth(f, .470, .520) * smooth(u, -.004, -.020); soft = np.clip(np.maximum.reduce([be, snout, lips * .8]), 0, 1); fur = coat(P, N)
    # Hide: umber, bare, dull; dark and wet beneath; black under the long hair, which is drawn hair by hair.
    c = mix(srgb('5a4c40'), srgb('392f28'), np.clip(.45 + big * .8 + mid * .22 - smooth(N[:, 2], .1, .9) * .25 + smooth(Z, .62, .42) * .30, 0, 1)); hh, tn, ut = _pelt.hairs(P, N, way, long=lambda Q: np.where(Q[:, 2] < .3, .018, .036), wide=.0042, thick=3.2, most=18, seed=7, swirl=.5, patch=.07); some = np.clip(fur + .30 * smooth(fbm(P * 9, 3, 8), -.1, .3), 0, 1) * (1 - horn) * (1 - soft) * (1 - hand) * (1 - head)
    c = mix(c, mix(srgb('211b17'), srgb('6d5f50'), np.clip(.25 + .30 * tn + .55 * (ut - .3) + .25 * hh, 0, 1)), some * np.where(hh > .02, .9, .5) * (.35 + .65 * fur)); wet = mix(srgb('46322f'), srgb('241a1a'), np.clip(.45 + big * .7 + mid * .5, 0, 1)); c = mix(c, wet, np.clip(be * .95, 0, 1)); fl = mix(srgb('a07b72'), srgb('6a4642'), np.clip(.40 + mid * .8 + big * .3 + (1 - ao) * .6, 0, 1)); c = mix(c, fl, np.clip(np.maximum(snout, lips * .85), 0, 1)); c = mix(c, srgb('5c2f2f'), smooth(np.abs(fbm(P * 34, 3, 9)), .03, .0) * snout * .5)
    rough = .80 - .06 * mid - .38 * be * smooth(mid + big, -.35, .15) - .36 * snout; H = .0005 * fin * (1 - some) + .0011 * hh * some
    c = mix(c, srgb('1a1411'), np.clip(smooth(-cv, .06, .7) * .60, 0, .75)); c = mix(c, srgb('7c6455'), np.clip(smooth(cv, .3, 1.) * .30, 0, .35) * (1 - soft))
    # Callus: horn, dark in its joints, worn pale toward the shovel, whose lip is polished by stone and scored the way it goes.
    g = fbm(P * (24, 130, 60), 3, 5); hn = mix(srgb('75664f'), srgb('453a2d'), np.clip(.45 + big * .6 + g * .35 - lip * .5 + (.5 - np.where(hd, c0, c1)) * .5, 0, 1)); hn = mix(hn, srgb('a5937a'), np.clip(lip * smooth(f, .34, .56) * .80 + smooth(cv, .1, .7) * .40, 0, .9)); score = smooth(np.abs(fbm(P * (150, 9, 40), 3, 7)), .040, .0) * hd * smooth(f, .18, .45); hn = mix(hn, srgb('c2b398'), score * .40); hn = mix(hn, srgb('17110c'), np.clip(joint * .85 + smooth(-cv, .1, .8) * .3 + big_ * .75, 0, .92)); c = mix(c, hn, horn); rough = mix(rough, .60 + .10 * g - .20 * lip * smooth(f, .42, .58) + .15 * joint, horn); H = mix(H, .0007 * g - .0009 * score, horn)
    # Inside the lips; the nostrils.
    ins = hd * (np.abs(u - M + .004) < .034) * smooth(ao, .58, .36) * smooth(f, .08, .12) * (f < .47); c = mix(c, mix(srgb('5d3335'), srgb('251315'), np.clip(.4 + mid + (.5 - ao), 0, 1)), ins); rough = rough - .3 * ins; nos = smooth(np.linalg.norm(np.stack([np.abs(x) - .024, f - .622, u + .042], 1) / (.0135, .024, .0125), axis=1), 1.10, .80) * hd; c = mix(c, srgb('140a0a'), nos)
    d = np.min([np.linalg.norm(q - J(k) - ((.0, .10, .05) if k == 'ForeL' else (0, 0, 0)), axis=1) / r for k, r in LIMBS], 0); c = mix(c, srgb('8a5a4e') * (1 + .4 * mid)[:, None], smooth(d + mid * .4, .75, .30) * .40 * (1 - horn) * (1 - hand))
    # The clay it digs in, dried pale: caked on hands and wrists, on brow and cheek, in a broken crust along the back. It cracks, and falls off where the hide bends.
    up_ = smooth(N[:, 2], .15, .75); n1 = mid * .8 + big * .7; cake = np.maximum.reduce([smooth(Z + .16 * mid + .10 * big, .37, .17), head * (1 - snout) * (1 - lips) * smooth(u + .10 * mid, -.10, -.02) * .92 * smooth(f, .56, .40), smooth(up_ * .8 + n1 * .8 + fin * .35 - fur * .9, .40, 1.15) * smooth(Z, .72, .95) * .62]); cake = np.clip(cake * (1 - ins) * (1 - nos) * (1 - be) - .55 * smooth(cv, .45, 1.1) - .30 * horn * lip, 0, 1); k0, k1 = cells(P * 46 + fbm(P * 20, 2, 4)[:, None] * .5, 5); crack = smooth(k1 - k0, .09, .02) * smooth(cake, .60, .95) * smooth(fbm(P * 11, 3, 15), -.02, .22); clay = mix(srgb('a59580'), srgb('74644f'), np.clip(.42 + mid * .7 + fin * .5 + big * .3, 0, 1)); clay = mix(clay, srgb('5b4c3d'), np.clip(crack * .8 + (1 - ao) * .5, 0, .9)); edge = smooth(cake + .10 * fin, .10, np.where(Z < .45, .42, .62))
    c = mix(c, clay, edge * (.40 + .48 * cake)); rough = np.clip(mix(rough, .94, edge), .2, .97); H = H * (1 - .6 * edge) + edge * (.0016 + .0008 * mid - .0016 * crack); pal = hand * (N[:, 2] < -.3); c = mix(c, srgb('5d4a3f'), pal * .6)
    return dict(col=c * np.clip(.50 + .60 * ao, 0, 1.05)[:, None], rough=rough, H=H)
def scutem(m):
    # Old horn: rings of growth, a rubbed crown, clay packed in at the root.
    P, cv, ao = m['P'], m['cv'], m['ao']; S = np.array([_roof(x, f) for x, f, r in SCUTES]); R_ = np.array([q[2] for q in SCUTES]); d, i = cKDTree(S).query(P); r = d / R_[i]; x, f, u = to_head(P); mid, fin = fbm(P * 24, 4, 2), fbm(P * 110, 3, 3); own = np.random.default_rng(5).uniform(-1, 1, len(S))[i]; ring = np.sin((r + .10 * mid) * 26 + own * 9); g = fbm(P * (120, 14, 60), 3, 7)
    c = mix(srgb('988467'), srgb('4f4131'), np.clip(.48 + own * .34 + mid * .7 + .10 * ring + .2 * smooth(r, .5, 1.) - .25 * smooth(f, .1, .35), 0, 1)); c = mix(c, srgb('c0b093'), np.clip(smooth(cv, .15, .8) * .55 + smooth(np.abs(g), .035, 0) * .35, 0, .8)); c = mix(c, srgb('241b13'), np.clip(smooth(ao, .75, .35) * .85 + smooth(-cv, .1, .7) * .4, 0, .92)); dust = smooth(mid + .5 * fin + .4 * (1 - ao), .12, .40); c = mix(c, srgb('a8977f') * (1 + .3 * fin)[:, None], dust * .42)
    return dict(col=c * np.clip(.45 + .62 * ao, 0, 1.05)[:, None], rough=np.clip(.58 + .12 * mid + .3 * dust - .12 * smooth(cv, .2, .8), .3, .95), H=.0005 * ring * smooth(r, .25, .6) + .0005 * fin - .0006 * smooth(np.abs(g), .03, 0))
def stonem(m):
    P, N, cv, ao = m['P'], m['N'], m['cv'], m['ao']; n, fi = fbm(P * 30, 4, 2), fbm(P * 160, 3, 3); mort = smooth(((P - STONE[0]) @ STONE[3]) + .006 * n, .012, .022); c = mix(srgb('8a8984'), srgb('55544f'), np.clip(.45 + n * .9 - cv * .5, 0, 1)); c = mix(c, srgb('b8ae9b') * (1 + .3 * fi)[:, None], mort); c = mix(c, srgb('40342a'), np.clip((1 - ao) * 1.2, 0, .9)); return dict(col=c, rough=.92, H=.0012 * n + .0010 * fi)
def rootm(m): P, ao = m['P'], m['ao']; n = fbm(P * 60, 4, 3); return dict(col=mix(mix(srgb('6e5a44'), srgb('3a2c20'), np.clip(.5 + n, 0, 1)), srgb('1e1610'), np.clip((1 - ao) * 1.1, 0, .85)), rough=.88, H=.0010 * n)
def clawm(m):
    P = m['P']; n, g = fbm(P * 30, 4, 2), fbm(P * (70, 9, 9), 3, 5); lo = smooth(P[:, 2], .075, .012); c = mix(srgb('4a3e31'), srgb('85745b'), np.clip(.40 + g * .30 + n * .3, 0, 1)); c = mix(c, srgb('a39277'), lo * np.clip(.65 + g * .3, 0, 1)); s_ = smooth(np.abs(fbm(P * (150, 8, 8), 2, 7)), .03, .0); c = mix(c, srgb('b5a68c'), s_ * lo * .25); dirt = np.clip((1 - m['ao']) * 1.1 + smooth(n, .05, .4) * .4, 0, 1); return dict(col=mix(c, srgb('33271c'), dirt * .8), rough=np.clip(.50 + .15 * n - .14 * lo + .25 * dirt, .2, .95), H=.0004 * g - .0002 * s_)
def toothm(m): P = m['P']; n, g = fbm(P * 40, 3, 2), fbm(P * (180, 180, 25), 3, 5); d = np.clip((1 - m['ao']) * 1.2 + n * .4, 0, 1); return dict(col=mix(mix(srgb('8a7650'), srgb('b3a484'), np.clip(.5 + g, 0, 1)), srgb('3a2614'), d * .8), rough=.34 + .2 * d, H=.0003 * g)
def _own(P): return P * np.where(P[:, :1] > 0, 1, -1) * (1, 0, 0) + P * (0, 1, 1)
def _along(P):
    # On a membrane: how far out from its root, and how near a rib.
    q = _own(P); O = J('FrillL'); r = np.linalg.norm(q - O, axis=1); d = np.zeros(len(P), np.float32)
    for sg in (1, -1):
        k = P[:, 0] * sg > 0
        if k.any(): d[k] = cKDTree(np.concatenate([[_ray(a, l, v) for v in np.linspace(0, 1, 24)] for a, l in zip(ARC, LEN[sg])])).query(q[k])[0]
    return r, d
def fanm(m):
    # Skin so thin that light comes through between the ribs; vessels run out from the root and fork; the margin is dry and nicked.
    P = m['P']; r, d = _along(P); n, big = fbm(P * 34, 4, 2), fbm(P * 11, 3, 1); v = smooth(np.abs(fbm(P * (15, 9, 15), 3, 4)), .030, .0) * smooth(r, .30, .12); v2 = smooth(np.abs(fbm(P * 40, 3, 7)), .035, .0); c = mix(srgb('9c8078'), srgb('5e4742'), np.clip(.40 + n * .6 + big * .6 + smooth(r, .12, .02) * .5, 0, 1)); c = mix(c, srgb('b09488'), smooth(d, .010, .030) * .35); c = mix(c, srgb('45262a'), np.clip(v * .65 + v2 * .28, 0, .8)); rim = smooth(r, .21, .29); c = mix(c, srgb('3d2f2a'), rim * .55); dirt = np.clip(smooth(n + big, .15, .6) * .6 + (1 - m['ao']) * .6, 0, .8); c = mix(c, srgb('3f3226'), dirt); return dict(col=c, rough=np.clip(.50 + .16 * n + .2 * dirt + .1 * rim, .3, .95), H=.0006 * v + .0003 * v2 + .0005 * fbm(P * (120, 60, 120), 2, 5), glow=srgb('6a3a30') * (.018 * smooth(d, .006, .030) * (1 - v) * (1 - dirt))[:, None])
def raym(m): P = m['P']; r, _ = _along(P); n = fbm(P * 50, 3, 2); c = mix(srgb('8d7066'), srgb('57423a'), np.clip(.45 + n * .8, 0, 1)); c = mix(c, srgb('a08c78'), smooth(m['cv'], .2, .9) * .4 + smooth(r, .22, .30) * .3); return dict(col=mix(c, srgb('33281f'), np.clip((1 - m['ao']) * .9, 0, .8)), rough=.60 + .12 * n, H=.0005 * n)
# ---- Hair: long guard hair where the walls do not reach it, brushed back; none anywhere else --------------------------------------------------------
def pelt():
    bd = body(); ALL = ((-.56, -.62, .32), (.56, .80, 1.26)); core = lambda P, N: smooth(coat(P, N), .30, .75); rim = lambda P, N: (coat(P, N) > .06) * .9
    long = lambda P: np.interp(P[:, 2], (.40, .70, 1.0, 1.2), (.105, .150, .125, .090)); k = dict(swirl=.45, patch=.09, uneven=.35)
    plan = [dict(box=ALL, n=1500, apart=.015, long=lambda P: long(P) * .58, wide=.027, cell='short_d', lift=.10, droop=.15, segs=2, cols=1, keep=rim, **k), dict(box=ALL, n=1150, apart=.018, long=long, wide=.024, cell='clump_d', lift=.17, droop=.30, segs=3, cols=1, keep=core, **k), dict(box=ALL, n=560, apart=.025, long=lambda P: long(P) * 1.15, wide=.019, cell='wisp_l', lift=.24, droop=.42, segs=3, cols=1, keep=core, **k),
        dict(box=((-.12, .86, .44), (.12, 1.46, .80)), n=60, apart=.026, long=.060, wide=.014, cell='wisp_l', lift=.35, droop=.1, segs=2, cols=1, keep=lambda P, N: np.ones(len(P)), **k)]
    out = []
    for i, q in enumerate(plan):
        q = dict(q); P, N = _pelt.scatter(bd, q.pop('box'), q.pop('n'), q.pop('keep'), q.pop('apart'), 11 + i); l = q.pop('long'); out.append(_pelt.grow(bd, P - N * .003, N, way, l(P) if callable(l) else l, q.pop('wide'), name='hair', seed=31 + i, **q))
    # Whiskers: stiff, in rows, each from its own pad, all of them forward and out to feel the walls.
    r = np.random.default_rng(6); P, N, D_ = [], [], []
    for sg in (1, -1):
        for f in (.300, .345, .390):
            for u in (-.024, -.046):
                p, n = bd.on(h(sg * .16, f, u)[None]); [(P.append(p[0]), N.append(n[0]), D_.append(unit(n[0] + HF * .45 + V(*r.normal(0, .16, 3)) + V(0, 0, .12)))) for _ in range(2)]
    D_ = np.array(D_); out.append(_pelt.grow(None, np.array(P), np.array(N), lambda P, N: D_, .22, .0050, lift=1.6, droop=.35, curl=.25, segs=5, cols=1, cell='whisk', name='whisker', tip=.5, seed=44))
    cs = {}
    for t, (a, b, c) in (('_d', ('1c1612', '43372d', '6f6050')), ('_l', ('241c16', '5d4e40', 'a08f7a'))): h_ = dict(root=a, mid=b, tip=c, vary=.42); cs['clump' + t] = dict(n_=2, share=1.3, n=90, tips=4, body=.62, ragged=.45, thick=(2.8, 1.3), **h_); cs['short' + t] = dict(n_=2, share=1., n=64, tips=5, gather=.3, body=.55, ragged=.5, roots=.10, thick=(2.7, 1.3), **h_); cs['wisp' + t] = dict(n_=1, share=.8, n=28, tips=3, gather=.7, ragged=.5, body=.30, thick=(2.8, 1.3), **h_)
    cs['whisk'] = dict(n_=1, share=.22, n=2, tips=1, gather=.9, ragged=.1, thick=(5., 1.5), root='1a1512', mid='4c4238', tip='8a7d6c', vary=.1); return out, _pelt.fur_sheet(cs)
SOFT = [(('whisker',), 'H', dict(size=.12, least=.05, firm=1.4))]
STRIKES = dict(
    Rake=dict(socket='ClawR', damage=12, reach=1.9, time=(.42, .18, .42), cooldown=.7, advance=.2, radius=.34, weight=1.4, stagger=.45, push=.7, note='one hand of claws, high to low across'),
    Creep=dict(socket='ClawL', damage=9, reach=1.8, time=(.40, .45, .50), cooldown=1.4, advance=.5, radius=.34, weight=1.1, stagger=.3, push=.4, note='belly down, two quick scoops at the legs'),
    Bite=dict(socket='MuzzleTip', damage=13, reach=1.7, time=(.44, .12, .44), cooldown=1.1, advance=.3, radius=.30, weight=1.1, stagger=.4, push=.4, note='chisel teeth'),
    Scythe=dict(socket='ClawR', damage=18, reach=1.9, time=(.66, .18, .60), cooldown=3., advance=.3, radius=.45, weight=.9, stagger=.8, push=.6, note='both arms thrown wide and shut like a trap'),
    Spring=dict(socket='MuzzleTip', damage=16, minimum=2.4, reach=5.5, time=(.70, .30, .65), cooldown=3.5, advance=4.2, radius=.50, weight=1.3, stagger=.9, push=1.4, note='gathers and leaps, claws first'),
    Maul=dict(socket='ClawL', damage=20, reach=2.1, time=(.75, .20, .70), cooldown=5., advance=.4, radius=.50, weight=.9, stagger=1.1, push=1., armor=20, note='up on its haunches, both hands down like picks'),
    Tailwhip=dict(socket='TailTip', damage=10, reach=1.9, time=(.44, .22, .46), cooldown=1.6, radius=.36, weight=1.3, stagger=.5, push=1.2, flank=True, note='the bare tail laid across whoever is behind it'),
    Erupt=dict(socket='MuzzleTip', damage=22, reach=2.6, time=(.25, .25, .70), cooldown=0., advance=.9, radius=.90, weight=0., stagger=1.3, push=2.2, armor=30, blockable=False, note='the ambush: straight out of the ground'))
SPEED = 5.4
def rig():
    M = {'L': V(1, 1, 1), 'R': V(-1, 1, 1)}; limbs = {}
    for q in 'LR': limbs['Foot' + q] = Limb('Shoulder' + q, 'Fore' + q, 'Foot' + q, grip=V(.36, -1.02, 0) * M[q]); limbs['Heel' + q] = Limb('Haunch' + q, 'Calf' + q, 'Heel' + q, grip=V(.31, .38, 0) * M[q])
    st = {'Body': (0, .02, -.06), 'Croup': (0, 0, 0), 'Withers': (3, 0, 0), 'Nape': (2, 0, 0), 'Skull': (-2, 0, 0), 'FrillL': (0, -4, 4), 'FrillR': (0, 4, -4), 'Tail': (6, 0, 0), 'Tail2': (6, 0, 0), 'Tail3': (6, 0, 0), 'FootL': (.02, -.05, 0), 'FootR': (-.02, .04, 0)}
    R = Rig(B, limbs, [], 'Croup', st); k = .80; four = dict(HeelL=.0, FootL=.24, HeelR=.5, FootR=.74); bound = dict(HeelL=.0, HeelR=.10, FootL=.48, FootR=.60)
    lay = lambda n, x, y, z: tuple(V(x, y, z) - limbs[n].grip); dead = {'Body': (.10, .02, -.385), 'Croup': (4, -5, 70), 'Spine': (4, -7, 0), 'Withers': (4, -7, -4), 'Nape': (4, 8, -6), 'Skull': (8, 6, -6), 'Jaw': (20, 0, 0), 'FrillL': (0, 26, 24), 'FrillR': (0, -20, 30), 'Tail': (-6, -14, 0), 'Tail2': (0, -8, 0), 'Tail3': (0, 6, 0), 'FootL': lay('FootL', -.34, -1.36, .19), 'FootR': lay('FootR', -.72, -.62, .16), 'HeelL': lay('HeelL', -.52, .22, .08), 'HeelR': lay('HeelR', -.62, .56, .16), 'FootL.turn': (0, -70, 78), 'FootR.turn': (0, -80, 100), 'HeelL.turn': (0, -60, 78), 'HeelR.turn': (0, -70, 100)}
    rest = {q: (0, 0, 0) for q in st}; w = Walker(R, STRIKES, SPEED, k, 'Croup', 'Skull', (four, .66, .12, 26, .50), (bound, .38, .19, 40, .42), ('FootL', 'FootR'), chest='Withers', neck='Nape', jaw='Jaw', tail=('Tail', 'Tail2', 'Tail3'), rest=rest, dead=dead, heavy=1.05, bob=1.2, roll=1.4, look=1., spine=('Spine',), gallop=.9, droop=.7); w.common(); C, go, v = R.clip, w.go, w.v; o = lambda x, y, z: v('Body', (x, y, z)); step = w.step
    fr = lambda *ks: {'FrillL': {t: (a, -b, c) for t, a, b, c in ks}, 'FrillR': {t: (a, b, -c) for t, a, b, c in ks}}; flat = (6, -14, -34);          # laid up along the nape, clear of the shoulder
    wide_ = (0, 16, 10); flare = (0, 30, 14)          # spread to the utmost: what is seen from the front when it means it
    # It listens with its fans, and one hand always reads the ground.
    a, q, e, L = w.T('Rake')
    go('Rake', {'Body': {a * .65: o(.06, .10, .05), a + q * .5: o(-.02, -.20, -.02), e: o(-.05, -.20, -.05), e + .1: o(-.04, -.16, -.03)}, 'Croup': {a * .65: (-8, -8, 3), a + q * .5: (4, 6, -2), e: (5, 10, -3)}, 'Withers': {a * .65: (-10, -16, 14), a + q * .5: (6, 12, -4), e: (8, 20, -6)}, 'Nape': {a * .65: (-6, 14, 6), e: (4, -14, 0)}, 'Skull': {a * .65: (-4, 10, 8), e: (2, -10, 0)}, 'Jaw': {a: (16, 0, 0), e + .1: (4, 0, 0)}, **fr((a * .6, *flare), (a, *flare), (e, *flat)), 'FootR': {a * .22: v('FootR'), a * .7: v('FootR', (-.44, .16, .86)), a - .03: v('FootR', (-.42, .06, .92)), a + q * .5: v('FootR', (.22, -.44, .46)), e: v('FootR', (.80, -.22, .16)), e + .08: v('FootR', (.86, -.08, .14)), e + .24: v('FootR', (.4, .0, .14)), L - .05: v('FootR')}, 'FootR.turn': {a * .25: (0, 0, 0), a * .7: (-70, -20, 0), a - .03: (-74, -20, 0), a + q * .5: (10, 30, 20), e: (34, 66, 30), e + .24: (10, 20, 0)}})
    a, q, e, L = w.T('Creep'); t1, t2 = a + .10, a + .34
    go('Creep', {'Body': {a * .7: o(0, .08, -.22), t1: o(.02, -.12, -.22), t2: o(-.02, -.20, -.22), e + .1: o(0, -.18, -.18)}, 'Withers': {a * .7: (4, 0, 0), t1: (6, -10, -4), t2: (6, 10, 4)}, 'Nape': {a * .7: (-8, 0, 0), t1: (-8, 8, 0), t2: (-8, -8, 0)}, 'Skull': {a * .7: (-6, 0, 0)}, 'Jaw': {a: (12, 0, 0), e: (12, 0, 0)}, **fr((a * .7, *wide_), (e, *wide_)), 'FootL': {a * .4: v('FootL'), a * .85: v('FootL', (.10, .10, .22)), t1: v('FootL', (-.16, -.44, .10)), t1 + .10: v('FootL', (-.34, -.24, .10)), t2: v('FootL', (-.06, -.14, .04)), t2 + .08: v('FootL', (0, -.14, 0)), L - .20: v('FootL', (0, -.14, 0)), L - .11: v('FootL', (0, -.05, .07)), L - .03: v('FootL')}, 'FootL.turn': {a * .4: (0, 0, 0), a * .85: (-40, 10, 0), t1: (6, -20, 0), t1 + .1: (20, -50, 0), t2: (0, 0, 0)}, 'FootR': {t1 - .02: v('FootR'), t2 - .10: v('FootR', (-.10, .06, .22)), t2: v('FootR', (.16, -.48, .10)), t2 + .10: v('FootR', (.36, -.24, .10)), t2 + .24: v('FootR', (.1, -.10, .06)), t2 + .32: v('FootR')}, 'FootR.turn': {t1: (0, 0, 0), t2 - .10: (-40, -10, 0), t2: (6, 20, 0), t2 + .1: (20, 50, 0), t2 + .26: (0, 0, 0)}})
    a, q, e, L = w.T('Bite')
    go('Bite', {'Body': {a * .65: o(-.10, .13, .05), a + q * .6: o(0, -.26, -.03), e + .06: o(0, -.26, -.05)}, 'Croup': {a * .65: (-10, 0, 0), a + q * .6: (3, 0, 0)}, 'Withers': {a * .65: (-10, -6, -8), a + q * .6: (6, 0, 0)}, 'Nape': {a * .65: (-26, -14, 0), a + q * .6: (14, 0, 0), e + .06: (15, 0, 0), e + .12: (12, 8, 0), e + .2: (10, -8, 0)}, 'Skull': {a * .65: (-10, -10, -14), a + q * .6: (6, 0, 0), e + .12: (4, 8, 10), e + .2: (4, -8, -10)}, 'Jaw': {a * .65: (26, 0, 0), a + q * .3: (34, 0, 0), a + q * .8: (0, 0, 0), e + .2: (0, 0, 0)}, **fr((a * .6, *flare), (a, *flare), (a + q, *flat), (e, *flat)), 'FootL': {a * .22: v('FootL'), a * .7: v('FootL', (.24, .02, .34)), a - .04: v('FootL', (.22, -.02, .36)), a + q * .6: v('FootL', (.02, -.22, 0)), e + .14: v('FootL', (.02, -.22, 0)), L - .14: v('FootL', (.01, -.10, .07)), L - .03: v('FootL')}, 'FootL.turn': {a * .25: (0, 0, 0), a * .7: (-34, 10, 0), a + q * .6: (0, 0, 0)}})
    a, q, e, L = w.T('Scythe'); arm = lambda c, s: {f'Foot{c}': {a * .22 + .04 * (s < 0): v('Foot' + c), a * .72: v('Foot' + c, (s * .42, .16, .66)), a - .04: v('Foot' + c, (s * .48, .10, .68)), a + q * .5: v('Foot' + c, (s * .16, -.50, .48)), e: v('Foot' + c, (s * -.42, -.38, .34)), e + .10: v('Foot' + c, (s * -.46, -.28, .30)), e + .30: v('Foot' + c, (s * -.1, -.14, .14)), L - .08 + .04 * (s < 0): v('Foot' + c)}, f'Foot{c}.turn': {a * .3: (0, 0, 0), a * .72: (-30, s * 40, 0), a - .04: (-30, s * 46, 0), a + q * .5: (0, s * -10, 0), e: (10, s * -66, 0), e + .10: (12, s * -70, 0), e + .32: (0, 0, 0)}}
    go('Scythe', {'Body': {a * .72: o(0, .14, .14), a - .04: o(0, .10, .16), a + q * .6: o(0, -.22, .06), e + .1: o(0, -.22, .02)}, 'Croup': {a * .72: (-26, 0, 0), a + q * .6: (-10, 0, 0), e + .1: (-6, 0, 0)}, 'Withers': {a * .72: (-14, 0, 0), a + q * .6: (6, 0, 0), e: (8, 0, 0)}, 'Nape': {a * .72: (12, 0, 0), e: (6, 0, 0)}, 'Skull': {a * .72: (14, 0, 0), e: (4, 0, 0)}, 'Jaw': {a * .72: (30, 0, 0), e: (6, 0, 0)}, **fr((a * .6, *wide_), (e, *flat)), **arm('L', 1), **arm('R', -1)})
    a, q, e, L = w.T('Spring')
    go('Spring', {'Body': {a * .7: o(0, .18, -.26), a - .08: o(0, .18, -.28), a + q * .3: o(0, -.10, .40), a + q * .65: o(0, -.12, .34), e: o(0, -.08, -.10), e + .10: o(0, -.04, -.24), e + .34: o(0, 0, -.06)}, 'Croup': {a * .7: (4, 0, 0), a - .08: (2, 0, 0), a + q * .3: (-20, 0, 0), a + q * .7: (2, 0, 0), e: (8, 0, 0), e + .1: (4, 0, 0)}, 'Spine': {a * .7: (8, 0, 0), a + q * .3: (-6, 0, 0), e: (6, 0, 0)}, 'Withers': {a * .7: (6, 0, 0), a + q * .3: (-6, 0, 0), e: (4, 0, 0)}, 'Nape': {a * .7: (-10, 0, 0), a + q * .3: (6, 0, 0), e: (-4, 0, 0)}, 'Skull': {a * .7: (-8, 0, 0), e: (-4, 0, 0)}, 'Jaw': {a * .7: (8, 0, 0), a + q * .3: (30, 0, 0), e: (2, 0, 0)}, **fr((a * .7, *flat), (e, *flat)), **{f'Foot{c}': {a - .07: v('Foot' + c), a + q * .3: v('Foot' + c, (s * -.02, -.40, .66)), a + q * .65: v('Foot' + c, (s * -.06, -.52, .56)), e: v('Foot' + c, (s * .05, -.34, .0)), e + .30: v('Foot' + c, (s * .05, -.34, 0)), L - .14 + .06 * (s < 0): v('Foot' + c, (0, -.16, .08)), L - .07 + .06 * (s < 0): v('Foot' + c)} for c, s in (('L', 1), ('R', -1))}, **{f'Foot{c}.turn': {a - .07: (0, 0, 0), a + q * .3: (-26, 0, 0), a + q * .65: (6, 0, 0), e: (0, 0, 0)} for c in 'LR'}, **{f'Heel{c}': {a - .02: v('Heel' + c), a + q * .3: v('Heel' + c, (0, .34, .34)), a + q * .65: v('Heel' + c, (0, .20, .36)), e + .02: v('Heel' + c, (s * .03, -.06, .02)), e + .32: v('Heel' + c, (s * .03, -.06, 0)), e + .42: v('Heel' + c, (0, 0, .05)), e + .52: v('Heel' + c)} for c, s in (('L', 1), ('R', -1))}, **{f'Heel{c}.turn': {a - .06: (10, 0, 0), a + q * .3: (60, 0, 0), a + q * .7: (30, 0, 0), e + .02: (0, 0, 0)} for c in 'LR'}, 'Tail': {a * .7: (-10, 0, 0), a + q * .3: (16, 0, 0), e: (20, 0, 0), e + .2: (0, 0, 0)}})
    def picks(a_, hold, e_, L_, y=0.): return {**{f'Foot{c}': {a_ * .28 + .03 * (s < 0): v('Foot' + c), a_ * .72: v('Foot' + c, (s * -.02, .16, 1.70)), a_ - .04: v('Foot' + c, (s * -.06, .04, 1.86)), a_ + hold * .7: v('Foot' + c, (s * -.12, -.40 + y, .02)), e_ + .22: v('Foot' + c, (s * -.12, -.40 + y, .02)), L_ - .20 + .08 * (s < 0): v('Foot' + c, (0, -.18, .09)), L_ - .10 + .08 * (s < 0): v('Foot' + c)} for c, s in (('L', 1), ('R', -1))}, **{f'Foot{c}.turn': {a_ * .32: (0, 0, 0), a_ * .72: (-72, 0, 0), a_ - .04: (-64, 0, 0), a_ + hold * .4: (10, 0, 0), a_ + hold * .7: (4, 0, 0), e_ + .22: (0, 0, 0)} for c in 'LR'}}
    a, q, e, L = w.T('Maul')
    go('Maul', {'Body': {a * .25: o(0, .06, -.12), a * .72: o(0, .24, .12), a - .04: o(0, .20, .15), a + q * .7: o(0, -.20, -.14), e + .16: o(0, -.20, -.17)}, 'Croup': {a * .25: (5, 0, 0), a * .72: (-46, 0, 0), a - .04: (-48, 0, 0), a + q * .7: (8, 0, 0), e + .16: (8, 0, 0)}, 'Withers': {a * .72: (-12, 0, 0), a + q * .7: (12, 0, 0), e + .1: (12, 0, 0)}, 'Nape': {a * .72: (22, 0, 0), a - .04: (26, 0, 0), a + q * .7: (-8, 0, 0)}, 'Skull': {a * .72: (22, 0, 0), a + q * .7: (-6, 0, 0)}, 'Jaw': {a * .6: (30, 0, 0), a: (34, 0, 0), e: (6, 0, 0)}, **fr((a * .72, *wide_), (a + q, *flat)), 'Tail': {a * .72: (30, 0, 0), a + q: (0, 0, 0)}, **picks(a, q, e, L)})
    a, q, e, L = w.T('Tailwhip')
    go('Tailwhip', {'Body': {a * .7: o(.06, -.02, -.04), e: o(-.08, .04, -.04)}, 'Croup': {a * .7: (0, 22, 3), a + q * .5: (0, -8, 0), e: (0, -30, -4), e + .08: (0, -31, -4)}, 'Withers': {a * .7: (2, -12, 0), e: (2, 16, 0)}, 'Nape': {a * .7: (0, -14, 0), e: (0, 24, 0)}, 'Skull': {a * .7: (0, -12, 0), e: (0, 24, 0)}, 'Tail': {a * .7: (16, 34, 0), a + q * .4: (18, 6, 0), e: (16, -40, 0)}, 'Tail2': {a * .7: (8, 34, 0), a + q * .3: (8, 44, 0), a + q * .7: (8, 0, 0), e: (8, -36, 0), e + .08: (6, -44, 0)}, 'Tail3': {a * .7: (4, 24, 0), a + q * .4: (4, 46, 0), a + q * .8: (4, 14, 0), e + .02: (4, -40, 0), e + .10: (4, -50, 0)}, 'HeelL': step('HeelL', a * .1, a * .5, (.08, .03, 0), e + .2, .08, L - .02), 'HeelR': step('HeelR', a - .04, a + q * .7, (-.10, -.04, 0), e + .1, .08, L - .10), 'Jaw': {a: (14, 0, 0)}})
    # Out of the ground: Emerge brings it up through the hole with its hands over its head; Erupt is what those hands do next.
    high = {**{c: st.get(c, (0, 0, 0)) for c in st}, 'Body': o(0, .06, .0), 'Croup': (-52, 0, 0), 'Withers': (-10, 0, 0), 'Nape': (4, 0, 0), 'Skull': (6, 0, 0), 'Jaw': (26, 0, 0), 'FootL': v('FootL', (-.10, .26, 1.90)), 'FootR': v('FootR', (.10, .26, 1.90)), 'FootL.turn': (-86, 0, 0), 'FootR.turn': (-86, 0, 0), 'FrillL': (6, 14, -34), 'FrillR': (6, -14, 34)}; stt = {**st, 'FootL.turn': (0, 0, 0), 'FootR.turn': (0, 0, 0), 'Jaw': (0, 0, 0)}
    C('Emerge', .8, {'Body': {.0: o(0, .10, -.04), .55: o(0, .08, .10), .72: o(0, -.02, -.10)}, 'Croup': {.55: (-46, 0, 0), .72: (4, 0, 0)}, 'Withers': {.55: (-10, 0, 0), .72: (8, 0, 0)}, 'FootL': {.18: v('FootL', (-.06, .10, 1.80)), .34: v('FootL', (-.10, .26, 1.90)), .52: v('FootL', (.02, -.06, 1.3)), .68: v('FootL', (.03, -.12, 0))}, 'FootR': {.18: v('FootR', (.10, .26, 1.90)), .34: v('FootR', (.06, .10, 1.80)), .54: v('FootR', (-.02, -.02, 1.3)), .71: v('FootR', (-.03, -.06, 0))}, 'FootL.turn': {.5: (-60, 0, 0), .68: (0, 0, 0)}, 'FootR.turn': {.5: (-60, 0, 0), .71: (0, 0, 0)}, 'Jaw': {.5: (34, 0, 0), .74: (10, 0, 0)}, **fr((.45, 6, -14, -34), (.66, 0, 20, 12))}, start={**high, 'Tail': (22, 0, 0), 'Tail2': (16, 0, 0), 'Tail3': (12, 0, 0)}, end=stt)
    a, q, e, L = w.T('Erupt')
    go('Erupt', {'Body': {a * .75: o(0, .12, -.20), a + q * .4: o(0, -.14, .34), a + q * .8: o(0, -.26, .16), e + .08: o(0, -.24, -.14), e + .3: o(0, -.12, -.10)}, 'Croup': {a * .75: (6, 0, 0), a + q * .4: (-44, 0, 0), a + q * .8: (-12, 0, 0), e + .08: (8, 0, 0)}, 'Withers': {a * .75: (8, 0, 0), a + q * .4: (-14, 0, 0), e + .08: (8, 0, 0)}, 'Nape': {a * .75: (10, 0, 0), a + q * .4: (-6, 0, 0), e: (2, 0, 0)}, 'Skull': {a * .75: (4, 0, 0), a + q * .4: (-8, 0, 0)}, 'Jaw': {a: (20, 0, 0), a + q * .4: (40, 0, 0), e: (10, 0, 0)}, **fr((a, *flat), (a + q * .5, *wide_), (e + .2, *wide_)), **{f'Foot{c}': {a * .8: v('Foot' + c), a + q * .4: v('Foot' + c, (s * .10, .10, 1.95)), a + q * .75: v('Foot' + c, (s * .0, -.44, .9)), e + .06: v('Foot' + c, (s * .02, -.42, .0)), L - .26: v('Foot' + c, (s * .02, -.42, 0)), L - .16 + .06 * (s < 0): v('Foot' + c, (0, -.2, .09)), L - .08 + .06 * (s < 0): v('Foot' + c)} for c, s in (('L', 1), ('R', -1))}, **{f'Foot{c}.turn': {a * .8: (0, 0, 0), a + q * .4: (-60, 0, 0), a + q * .75: (-6, 0, 0), e + .06: (0, 0, 0)} for c in 'LR'}})
    # Going down: nose in, the two hands taking turns to throw the floor out behind.
    def dig(u):
        c = {}
        for n, s, p in (('FootL', 1, 0.), ('FootR', -1, .5)): x = (u - p) % 1; k = min(1, x / .5); up_ = x < .5; c[n] = V(s * (-.10 + (.0 if up_ else .14 * sin(pi * (x - .5) * 2))), (.16 - .52 * k) if up_ else (-.36 + .52 * (x - .5) * 2), (.34 * sin(pi * k)) if up_ else -.02 * 0); c[n + '.turn'] = V(-34 * sin(pi * k) if up_ else 26 * sin(pi * (x - .5) * 2), 0, 0)
        c.update({'Body': V(0, .02 * wave(u, 2), .018 * wave(u, 2, .2)), 'Withers': V(3 * wave(u, 2), 5 * wave(u, 1), 6 * wave(u, 1, .1)), 'Skull': V(5 * wave(u, 2, .3), -5 * wave(u, 1), 0), 'Tail': V(0, 10 * wave(u, 1, .2), 0), 'Tail2': V(0, 12 * wave(u, 1, .3), 0)}); return c
    C('Burrow', .6, None, dig, loop=True, base={**stt, 'Body': o(0, .04, -.18), 'Croup': (16, 0, 0), 'Withers': (8, 0, 0), 'Nape': (14, 0, 0), 'Skull': (8, 0, 0), 'FrillL': (6, 14, -34), 'FrillR': (6, -14, 34), 'FootL': (-.04, -.05, 0), 'FootR': (.04, -.05, 0), 'Tail': (14, 0, 0)}); return R
STAGE = dict(eye=V(-2.6, -3.4, 1.9), at=V(0, -.05, .72), wide=3.4)
SHOTS = [((-2.4, -3.4, 1.8), (0, .02, .66), 2.75), ((-5, -.01, 1.0), (0, .03, .68), 3.0), ((0, -5, 1.2), (0, 0, .72), 2.0), ((-1.6, -2.6, 1.30), (0, -1.02, .98), .95), ((2.6, 3.6, 2.1), (0, .1, .66), 2.75), ((-.9, -2.6, 1.0), (-.25, -.85, .28), 1.2)]
FRONT = .35
RINGS = [(EYE * (s, 1, 1), .026, (.9 * s, -.4, .15)) for s in (1, -1)]
