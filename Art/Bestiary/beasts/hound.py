# The Hollow Hound: a wolfhound that starved in the dark and went on hunting. Its flank has rotted open; the ribs stand bare over the
# hole, and what moves it now burns violet where its entrails were. Shoulder .70 m, nose to rump 1.25 m.
import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'forge'))
from forge import *
B = {}
def bone(k, at, up=None, sym=False):
    B[k] = (V(*at), up)
    if sym: B[other(k)] = (V(*at) * (-1, 1, 1), other(up) if up and up[-1] == 'L' else up)
bone('Rig', (0, 0, 0)); bone('Croup', (0, .32, .60), 'Rig'); bone('Spine', (0, .10, .625), 'Croup'); bone('Withers', (0, -.13, .645), 'Spine'); bone('Nape', (0, -.31, .68), 'Withers'); bone('Crest', (0, -.40, .735), 'Nape'); bone('Skull', (0, -.485, .775), 'Crest'); bone('Muzzle', (0, -.80, .668), 'Skull'); bone('Jaw', (0, -.555, .695), 'Skull'); bone('Tongue', (0, -.64, .67), 'Jaw'); bone('TongueTip', (0, -.74, .645), 'Tongue')
bone('EarL', (.052, -.49, .845), 'Skull', True)
bone('BladeL', (.055, -.15, .70), 'Withers', True); bone('ShoulderL', (.094, -.305, .515), 'BladeL', True); bone('ForeL', (.104, -.185, .385), 'ShoulderL', True); bone('PawL', (.106, -.215, .135), 'ForeL', True); bone('ToeL', (.110, -.255, .045), 'PawL', True)
bone('HaunchL', (.078, .315, .565), 'Croup', True); bone('CalfL', (.106, .185, .395), 'HaunchL', True); bone('HockL', (.098, .435, .245), 'CalfL', True); bone('HeelL', (.100, .395, .065), 'HockL', True); bone('PadL', (.104, .345, .035), 'HeelL', True)
bone('Tail', (0, .415, .605), 'Croup'); bone('Tail2', (0, .54, .575), 'Tail'); bone('Plume', (0, .67, .565), 'Tail2'); bone('Plume2', (0, .80, .60), 'Plume')
J = lambda k: B[k][0]


def torso(s):
    s.limb('Spine', [(0, .30, .565, .056, .062), (0, .20, .563, .050, .060), (0, .09, .560, .060, .080), (0, -.02, .540, .080, .118)], .03)
    s.limb('Withers', [(0, .0, .545, .078, .110), (0, -.12, .525, .092, .146), (0, -.21, .535, .088, .128), (0, -.29, .56, .070, .094), (0, -.35, .585, .045, .06)], .04)
    s.limb('Croup', [(0, .24, .575, .054, .058), (0, .34, .585, .062, .062), (0, .415, .59, .040, .042), (0, .46, .59, .022, .024)], .03)
    # The backbone standing out of a starved back, and the long muscle on either side of it.
    for i, y in enumerate(np.linspace(-.16, .40, 15)): z = np.interp(y, [-.2, -.1, .1, .25, .42], [.690, .682, .652, .640, .622]); s.ball('Withers' if y < -.05 else 'Spine' if y < .2 else 'Croup', (0, y, z - .006), (.0085, .0135, .018), .016)
    s.muscle('Spine', (.026, .36, .622), (.030, -.12, .655), .021, .016, sym=True, k=.014)
    s.muscle('Withers', (.022, .02, .66), (.028, -.30, .69), .024, .020, k=.018)
    # Withers: the tops of the shoulder blades higher than the spine.
    s.muscle('BladeL', (.048, -.125, .695), (.086, -.285, .535), .046, .018, wide=(0, 1, .3), k=.012, at=.4)
    s.limb('BladeL', [(.052, -.140, .688, .010), (.076, -.20, .625, .007), (.090, -.285, .54, .009)], .012, sym=True)
    s.muscle('Withers', (.075, -.10, .60), (.088, -.17, .43), .055, .016, wide=(0, 1, 0), k=.03)
    s.muscle('Withers', (.02, -.37, .575), (.055, -.20, .385), .038, .028, k=.02, wide=(1, 0, 0))
    s.muscle('Withers', (.012, -.32, .50), (.020, -.06, .425), .024, .022, k=.02)
    # Belly line drawn up to the loin.
    s.limb('Spine', [(0, -.06, .418, .036, .018), (0, .05, .462, .030, .016), (0, .15, .502, .030, .016), (0, .25, .53, .036, .02)], .02)
    s.muscle('Spine', (.045, .24, .575), (.050, .04, .600), .026, .014, wide=(0, 0, 1), k=.014)
def neck(s):
    s.limb('Nape', [(0, -.22, .600, .074, .105), (0, -.32, .645, .070, .094), (0, -.41, .700, .058, .078)], .05)
    s.limb('Crest', [(0, -.39, .695, .058, .080), (0, -.45, .735, .054, .066), (0, -.50, .758, .048, .054)], .04)
    s.muscle('Nape', (.020, -.20, .705), (.030, -.46, .800), .026, .022, k=.016, bow=(0, .0, .008)); s.muscle('Nape', (.082, -.30, .545), (.048, -.47, .752), .030, .015, wide=(0, 1, 1), k=.022, bow=(.004, -.01, 0)); s.muscle('Nape', (.020, -.36, .56), (.030, -.49, .715), .018, .016, k=.012); s.limb('Nape', [(0, -.375, .565, .015), (0, -.435, .625, .017), (0, -.50, .69, .016)], .012)
def foreleg(s):
    sh, el, wr, to = J('ShoulderL'), J('ForeL'), J('PawL'), J('ToeL')
    s.limb('ShoulderL', [(*sh, .036, .034), (*lerp(sh, el, .5), .031, .036), (*el, .025, .03)], .018, sym=True)
    s.muscle('ShoulderL', (.090, -.175, .62), el + (.004, .022, .012), .044, .024, wide=(0, 1, .4), k=.014, at=.5, bow=(.010, .012, 0)); s.muscle('ShoulderL', (.098, -.225, .565), el + (.012, .008, .0), .024, .016, wide=(0, 1, .4), k=.010, bow=(.012, 0, 0)); s.muscle('ShoulderL', sh + (.012, -.004, .03), lerp(sh, el, .8) + (.012, -.012, 0), .026, .020, wide=(0, 1, 0), k=.012); s.muscle('ShoulderL', sh + (-.006, -.016, -.01), el + (-.006, -.02, -.03), .020, .018, k=.010)
    s.ball('ForeL', el + (.004, .026, .012), (.013, .016, .018), .012, sym=True)      # the point of the elbow
    s.limb('ForeL', [(*el, .024, .028), (*lerp(el, wr, .3), .019, .023), (*lerp(el, wr, .7), .0125, .015), (*wr, .0155, .0165)], .012, sym=True)
    s.muscle('ForeL', el + (.010, -.012, .012), lerp(el, wr, .82) + (.004, -.008, 0), .017, .019, k=.007, at=.28, bow=(.003, -.006, 0)); s.muscle('ForeL', el + (-.006, .012, .005), lerp(el, wr, .9) + (0, .012, 0), .014, .016, k=.007, at=.25); s.muscle('ForeL', el + (.013, .008, .0), lerp(el, wr, .72) + (.006, .005, 0), .010, .013, k=.006, at=.3)
    s.ball('PawL', wr + (0, -.002, 0), (.0185, .0185, .020), .010, sym=True); s.ball('PawL', wr + (0, .018, -.006), (.009, .010, .013), .008, sym=True); s.limb('PawL', [(*wr, .016, .015), (*lerp(wr, to, .6), .019, .0145), (*to, .024, .017)], .012, sym=True)
    paw(s, 'ToeL', to + (0, 0, 0), 1.05)
TOES = ((-.0265, .009, .027), (-.0093, -.005, .037), (.0093, -.005, .037), (.0265, .009, .027))
def paw(s, b, c, k):
    # Four toes that part, each arched over its own joint onto its own pad, the web set back between them; the claws are pieces of their own (see claws()).
    for i, (x, y, l) in enumerate(TOES):
        a = c + V(x * .62, y + .016, .000) * k; n = c + V(x * .95, y - l * .20, .0065) * k; m = c + V(x * 1.10, y - l * .62, .001) * k; e = c + V(x * 1.18, y - l, -.0235) * k; s.limb(b, [(*a, .0098 * k, .0125 * k), (*n, .0092 * k, .0120 * k), (*m, .0098 * k, .0128 * k), (*e, .0078 * k, .0092 * k)], .0035, sym=True, n=11); s.ball(b, n + V(0, -.001, .004) * k, .0088 * k, .004, sym=True); s.ball(b, e + V(0, .011, -.0085) * k, V(.0088, .0125, .0062) * k, .003, sym=True)
    for x, y in ((-.0179, .002), (0, -.007), (.0179, .002)): s.limb(None, [(*(c + V(x * 1.0, y - .002, .020) * k), .0016 * k, .006 * k), (*(c + V(x * 1.12, y - .020, .004) * k), .0024 * k, .012 * k), (*(c + V(x * 1.16, y - .034, -.018) * k), .0034 * k, .016 * k)], .003, op=1, sym=True, n=7)
    s.limb(b, [(*(c + V(-.014, .012, -.0215) * k), .0105 * k, .0165 * k), (*(c + V(0, .000, -.0205) * k), .0140 * k, .0175 * k), (*(c + V(.014, .012, -.0215) * k), .0105 * k, .0165 * k)], .010, sym=True, n=9); s.limb(b, [(*(c + V(0, .010, .002) * k), .021 * k, .015 * k), (*(c + V(0, .004, -.016) * k), .019 * k, .012 * k)], .010, sym=True, n=5)
def toes(c, k): return [(c + V(x * 1.20, y - l - .003, -.019) * k, unit((x * 1.5, -1, -.30)), .031 * k) for x, y, l in TOES]
def hindleg(s):
    hp, kn, hk, he, pd = (J(k) for k in ('HaunchL', 'CalfL', 'HockL', 'HeelL', 'PadL'))
    s.ball('Croup', (.046, .245, .632), (.016, .030, .014), .014, axes=(unit((1, .3, 0)), unit((-.3, 1, -.2)), (0, 0, 1)), sym=True); s.ball('Croup', (.036, .425, .572), (.013, .016, .014), .014, sym=True)      # the points of the hip
    s.limb('HaunchL', [(*hp, .036, .048), (*lerp(hp, kn, .5), .033, .046), (*kn, .024, .028)], .02, sym=True)
    s.muscle('HaunchL', hp + (.004, -.045, .035), kn + (.004, -.012, .02), .044, .030, wide=(0, 1, .6), k=.012, at=.45, bow=(.008, -.018, 0)); s.muscle('HaunchL', hp + (.010, .055, .02), kn + (.004, .075, -.035), .054, .026, wide=(0, 1, -.4), k=.012, at=.38, bow=(.010, .016, 0)); s.muscle('HaunchL', hp + (-.010, .095, -.005), kn + (-.004, .10, -.045), .026, .024, wide=(0, 1, 0), k=.010, at=.35, bow=(0, .02, 0)); s.muscle('HaunchL', (.045, .27, .635), hp + (.018, .03, -.03), .036, .020, wide=(0, 1, .2), k=.014); s.muscle('HaunchL', hp + (-.035, .02, -.02), kn + (-.016, .03, .0), .040, .022, wide=(0, 1, 0), k=.014)
    s.ball('CalfL', kn + (.001, -.012, .006), (.017, .017, .021), .010, sym=True)
    s.limb('CalfL', [(*kn, .021, .026), (*lerp(kn, hk, .35), .017, .023), (*lerp(kn, hk, .75), .011, .014), (*hk, .0135, .017)], .012, sym=True)
    s.muscle('CalfL', kn + (.002, .045, .0), hk + (0, .018, .030), .023, .021, wide=(0, 1, 1), k=.007, at=.28, bow=(0, .010, .016)); s.muscle('CalfL', kn + (.010, .0, -.012), lerp(kn, hk, .8) + (.004, -.004, -.006), .013, .014, k=.006, at=.3); s.limb('CalfL', [(*lerp(kn, hk, .45) + V(0, .03, .022), .006), (*lerp(kn, hk, .75) + V(0, .022, .020), .0045), (*hk + V(0, .024, .018), .007)], .006, sym=True)
    s.ball('HockL', hk + (0, .020, .012), (.0125, .015, .018), .010, sym=True); s.limb('HockL', [(*hk, .0145, .018), (*lerp(hk, he, .4), .0125, .0145), (*he, .0165, .0155)], .010, sym=True); s.limb('HockL', [(*hk + V(0, .018, 0), .006), (*lerp(hk, he, .5) + V(0, .014, 0), .0045), (*he + V(0, .013, .01), .006)], .005, sym=True)
    s.limb('HeelL', [(*he, .0165, .0155), (*pd + V(0, .01, .012), .022, .0155)], .012, sym=True); paw(s, 'PadL', pd + (0, .012, .010), .98)
def tail(s):
    s.limb('Tail', [(0, .40, .598, .030, .028), (0, .47, .594, .021), (0, .54, .575, .017)], .02); s.limb('Tail2', [(0, .53, .577, .017), (0, .60, .567, .0145), (0, .67, .565, .0125)], .01); s.limb('Plume', [(0, .66, .565, .0125), (0, .74, .577, .010), (0, .80, .60, .009)], .01); s.limb('Plume2', [(0, .80, .60, .009), (0, .86, .632, .006), (0, .90, .66, .003)], .01)


# The head points down its muzzle: h(x, f, u) is x to its left, f forward from the skull joint, u up.
HF, HU = unit((0, -.95, -.312)), unit((0, -.312, .95))
def h(x, f, u):
    if f > .09: x, f, u = x * (1 + min(1, (f - .09) / .05) * .16), .09 + (f - .09) * .84, u * 1.12
    return J('Skull') + V(x, 0, 0) + HF * f + HU * u
HA = ((1, 0, 0), HF, HU)
def head(s):
    S = 'Skull'
    s.ball(S, h(0, .030, .020), (.053, .072, .050), .02, axes=HA); s.ball(S, h(0, -.028, .030), (.020, .036, .026), .02, axes=HA)
    s.limb(S, [(*h(0, -.03, .070), .006), (*h(0, .03, .073), .006), (*h(0, .075, .058), .004)], .014)              # the keel along the top
    s.muscle(S, h(.034, -.022, .048), h(.052, .075, -.006), .026, .018, wide=(0, .6, 1), k=.012)                  # temple
    s.limb(S, [(*h(.060, .025, -.004), .011, .009), (*h(.063, .070, -.006), .010, .010), (*h(.046, .118, -.004), .011, .010)], .010, sym=True)   # cheek arch
    s.limb(S, [(*h(.013, .118, .036), .010, .008), (*h(.030, .110, .038), .0125, .009), (*h(.049, .092, .040), .0125, .009), (*h(.060, .066, .036), .008, .007)], .010, sym=True)      # brow
    s.limb(S, [(*h(0, .085, .014), .043, .038), (*h(0, .14, .004), .038, .035), (*h(0, .22, -.002), .0315, .0295), (*h(0, .30, -.005), .0290, .0265), (*h(0, .355, -.008), .0255, .0235)], .018, n=14)
    s.limb(S, [(*h(0, .10, .040), .013, .008), (*h(0, .19, .021), .0115, .007), (*h(0, .30, .010), .011, .008), (*h(0, .35, .008), .012, .008)], .010)                      # bridge of the nose
    s.limb(S, [(*h(.028, .13, -.016), .010, .013), (*h(.026, .20, -.020), .010, .012), (*h(.0245, .30, -.021), .009, .011), (*h(.013, .362, -.019), .008, .010)], .010, sym=True)   # lips drawn back over the teeth
    s.ball(S, h(0, .368, .004), (.0165, .013, .0135), .006, axes=HA); s.ball(S, h(.0085, .377, .002), (.0045, .006, .0042), .004, axes=HA, op=1, sym=True); s.line([h(.0, .383, .0), h(0, .378, -.02)], .003, .002, sym=False)
    for i in range(4): s.line([h(.004, .150 + .018 * i, .034 - .005 * i), h(.018, .158 + .017 * i, .018 - .004 * i), h(.030, .166 + .014 * i, -.004)], .0055, .0024 - .0002 * i)       # the snarl
    s.limb(S, [(*h(.040, .135, .012), .010, .006), (*h(.034, .20, .004), .010, .005), (*h(.031, .27, .000), .006, .004)], .012, op=1, sym=True, wide=(0, .3, 1))     # the hollow in front of the eye
    s.limb(S, [(*h(.022, .125, .030), .006), (*h(.018, .20, .021), .005), (*h(.017, .30, .014), .005)], .010, sym=True)
    s.ball(S, h(.018, .345, .012), (.008, .012, .008), .008, axes=HA, sym=True)
    s.line([h(.050, .055, .062), h(.060, .030, .030), h(.058, -.020, .015)], .010, -.0035); s.line([h(-.030, .13, .036), h(-.044, .15, .010), h(-.040, .21, -.010), h(-.028, .24, .012), h(-.020, .19, .030)], .004, .0045, sym=False); s.ball(S, h(-.040, .175, .006), (.012, .034, .020), .006, axes=HA, op=3, deep=.0035)
    s.ball(S, h(.0395, .100, .016), (.0165, .0165, .0135), .008, axes=HA, op=1, sym=True)                            # sockets
    s.limb(S, [(*h(.026, .118, .020), .004), (*h(.043, .108, .026), .005), (*h(.055, .086, .025), .004)], .004, sym=True); s.limb(S, [(*h(.030, .113, .012), .0035), (*h(.043, .108, .003), .004), (*h(.052, .090, .008), .0035)], .004, sym=True)
    s.limb(S, [(*h(0, .05, -.030), .040, .010), (*h(0, .14, -.030), .024, .006), (*h(0, .35, -.028), .012, .004)], .01, op=1)      # the roof of the mouth
    s.ball('Crest', h(.046, -.010, -.030), (.017, .030, .026), .016, sym=True, axes=HA)
def jaw(s):
    S = 'Jaw'; s.limb(S, [(*h(.043, .055, -.046), .011, .024), (*h(.037, .11, -.058), .0095, .017), (*h(.026, .20, -.057), .0085, .0135), (*h(.018, .29, -.052), .0085, .012), (*h(.006, .335, -.048), .0090, .011)], .010, sym=True, n=11)
    s.limb(S, [(*h(0, .06, -.062), .034, .012), (*h(0, .16, -.066), .024, .010), (*h(0, .27, -.060), .016, .009), (*h(0, .325, -.054), .009, .008)], .014); s.muscle(S, h(.050, .032, -.004), h(.043, .078, -.066), .024, .014, wide=(0, 1, 0), k=.010)
def ears(s):
    for i in range(1):
        a, m, e = V(.046, -.480, .838), V(.066, -.448, .890), V(.080, -.405, .930); s.limb('EarL', [(*a, .023, .0120), (*lerp(a, m, .5), .027, .0095), (*m, .022, .0070), (*lerp(m, e, .5), .014, .0045), (*e, .004, .0024)], .010, wide=(.55, .8, 0), sym=True); s.limb('EarL', [(*(a + V(.004, -.016, .008)), .012, .012), (*(lerp(a, m, .5) + V(.005, -.015, .002)), .017, .010), (*(m + V(.004, -.013, 0)), .013, .008), (*(lerp(m, e, .7) + V(0, -.008, 0)), .005, .004)], .004, wide=(.55, .8, 0), sym=True, op=1)
        w = unit((.55, .8, 0)); [s.limb('EarL', [(*(a + w * g * .020 + V(0, -.006, .0)), .0045), (*(lerp(a, m, .5) + w * g * .0255 + V(0, -.004, 0)), .0042), (*(m + w * g * .0205 + V(0, -.003, 0)), .0036), (*(lerp(m, e, .5) + w * g * .0125), .0028), (*e, .0018)], .003, sym=True, n=13) for g in (1, -1)]
        s.ball('EarL', V(.095, -.425, .905), .010, .003, sym=False, op=1); s.ball('EarL', V(-.078, -.462, .868), .0085, .003, op=1); s.ball('EarL', V(-.087, -.390, .932), .016, .003, op=1)
# The hole in its side.
HOLE = [(.0, .115, .555, .050), (.0, .04, .545, .070), (0, -.05, .528, .078)]
def hollow(s, k=.010):
    s.limb(None, [(0, .185, .580, .20, .014), (0, .14, .570, .20, .036), (0, .07, .555, .20, .060), (0, -.01, .540, .20, .074), (0, -.075, .525, .20, .052), (0, -.105, .52, .2, .018)], k, op=1, n=10)
    r = np.random.default_rng(7)                    # torn, not cut: tongues of hide between bites
    for sg in (1, -1):
        for i in range(15): a = 2 * pi * (i + r.uniform(-.3, .3)) / 15; y, z = .035 + .135 * cos(a), .552 + .012 * cos(a) + (.066 - .022 * cos(a)) * sin(a); d = V(0, cos(a), sin(a)); l = r.uniform(.012, .034); s.limb(None, [(sg * .16, *(V(y, z)), .010), (sg * .03, *(V(y, z)), .010)], .004, op=1, wide=(0, 1, 0)); s.limb(None, [(sg * .09, y, z, .0085, .05), (sg * .09, y + d[1] * l, z + d[2] * l, .002, .05)], .003, op=1, wide=(0, -d[2], d[1]))
def hide(cut=True):
    s = Sculpt(.02); torso(s); neck(s); foreleg(s); hindleg(s); tail(s); head(s); ears(s)
    for i in range(3): y = -.115 - .040 * i; s.limb('Withers', [(.030, y + .035, .655, .006), (.080, y + .02, .60, .006), (.094, y, .52, .006), (.078, y - .02, .43, .006)], .008, sym=True)
    if cut: hollow(s)
    s.line([(.055, .19, .625), (.066, .16, .57), (.052, .14, .52)], .016, .006); s.line([h(.030, .02, -.05), (.052, -.40, .66), (.080, -.33, .58)], .012, .004)
    return s
def ribs():
    # What stands over the hole: seven ribs a side, the backbone through it, the breastbone below.
    s = Sculpt(.006)
    for i in range(8):
        y = -.095 + .034 * i; t = i / 7; w = .083 - .024 * t; zt = .628 - .006 * t; zb = .425 + .075 * t; b = 'Withers' if i < 2 else 'Spine'; e = 1 if i < 6 else .62
        p = [(.012, y - .012, zt), (.040, y - .004, zt + .006), (w * .86, y + .006, zt - .032), (w, y + .014, .545 + .02 * t), (w * .88, y + .016, lerp(zt, zb, .74)), (w * .55, y + .006, zb + .010), (.014, y - .02, zb - .004)]; q = curve(np.array([(*a, (.0072 - .0014 * abs(j - 2) / 4), .0046) for j, a in enumerate(p)]), 22); q = q[:int(22 * e)]; q[-1, 3:] *= .5; s.limb(b, [tuple(a) for a in q], .003, wide=(0, 1, 0), n=22, sym=False)
        q = q.copy(); q[:, 0] *= -1; q = q[:len(q) - (6 if i == 3 else 0)]; s.limb(b, [tuple(a) for a in q], .003, wide=(0, 1, 0), n=20)
    for i, y in enumerate(np.linspace(-.10, .165, 10)): s.ball('Withers' if y < -.02 else 'Spine', (0, y, .614 + .004 * sin(i)), (.0155, .0125, .0135), .006); s.limb('Withers' if y < -.02 else 'Spine', [(0, y, .61, .006), (.028, y + .004, .620, .003)], .004, sym=True)
    s.limb('Withers', [(0, -.12, .398, .010, .006), (0, -.03, .412, .010, .006), (0, .06, .455, .008, .005)], .006); return s
def rift():
    # The thing in the hole: not a flame but a knot, drawn out along the body.
    s = Sculpt(.012); r = np.random.default_rng(4); s.ball('Spine', (0, .025, .535), (.024, .050, .026), .02)
    for i in range(9): a = r.uniform(0, 2 * pi); p = [(0, .02, .535)]; d = V(cos(a) * .8, r.uniform(-1.3, 1.3), sin(a) * .8); q = V(0, .02, .535); pts = [(*q, .012)]; [pts.append((*(q := q + d * .024 + r.normal(0, .009, 3)), .009 * (1 - j / 5))) for j in range(4)]; s.limb('Spine', pts, .010)
    return s
def teeth():
    out = []
    def tooth(b, at, d, l, w, bend=0.): d = unit(d); at = np.asarray(at); out.append((b, swept([(*(at - d * l * .25), w * .9, w * .8), (*(at + d * l * .25), w, w * .8), (*(at + d * l * .65 + HF * -bend * .5), w * .62, w * .5), (*(at + d * l + HF * -bend), w * .06, w * .06)], 7, HF, 7)))
    for sg in (1, -1):
        tooth('Skull', h(sg * .0205, .322, -.027), -HU + V(sg * .10, 0, 0), .040, .0062, .010); tooth('Jaw', h(sg * .0165, .318, -.045), HU + V(sg * .12, 0, 0), .034, .0056, .008)
        for i, f in enumerate((.345, .353, .358)): x = (.0145, .0088, .003)[i]; tooth('Skull', h(sg * x, f, -.026), -HU + HF * .15, .013, .0030)
        for i, f in enumerate((.334, .340, .343)): x = (.0125, .0078, .0026)[i]; tooth('Jaw', h(sg * x, f, -.043), HU + HF * .2, .012, .0027)
        for i, f in enumerate((.290, .264, .236, .204, .172)): l = (.012, .015, .018, .025, .018)[i]; x = float(np.interp(f, [.17, .3], [.0275, .0225])); tooth('Skull', h(sg * x, f, -.027), -HU, l, l * .36); x2 = x - .004; tooth('Jaw', h(sg * x2, f - .012, -.047), HU, l * .92, l * .34)
    return out
EYE = h(.0370, .1005, .0165)
def eyes(): e = [(.0112 * sin(a), -.0112 * cos(a)) for a in np.linspace(0, pi, 9)]; return joined(lathe(e, EYE, unit(HF * .5 + V(.8, 0, 0)), 14), lathe(e, EYE * (-1, 1, 1), unit(HF * .5 - V(.8, 0, 0)), 14))
def tongue(): return Sculpt(.006).limb('Jaw', [(*h(0, .06, -.050), .018, .008), (*h(0, .13, -.050), .017, .007)]).limb('Tongue', [(*h(0, .13, -.050), .017, .007), (*h(.002, .22, -.045), .015, .0055)]).limb('TongueTip', [(*h(.002, .22, -.045), .015, .0055), (*h(.004, .29, -.043), .012, .004), (*h(.006, .325, -.046), .005, .003)]).line([h(0, .08, -.040), h(.002, .2, -.038), h(.004, .3, -.038)], .003, .002, sym=False)
def claws():
    out = []
    for sg in (1, -1):
        for b, c, k in (('Toe', J('ToeL'), 1.05), ('Pad', J('PadL') + (0, .012, .010), .98)):
            for p, d, l in toes(c, k): m = V(sg, 1, 1); p = p * m; d = d * m; out.append((b + 'LR'[sg < 0], swept([(*(p - d * l * .3), .0048, .0058), (*(p + d * l * .15 + (0, 0, .002)), .0044, .0056), (*(p + d * l * .5 + (0, 0, -.001)), .003, .0040), (*(p + d * l * .85 + (0, 0, -.010)), .0004, .0006)], 7, (1, 0, 0), 7)))
    return out


def coat():
    # Hackles from the crown to the shoulders, a ruff under the neck, feathering behind the thighs and elbows, and the split plume.
    r = np.random.default_rng(11); out = []; J1 = lambda n: n * r.uniform(-1, 1)
    for i in range(30):
        u = i / 29; y, z = np.interp(u, [0, .25, .55, 1], [-.47, -.40, -.27, -.04]), np.interp(u, [0, .25, .55, 1], [.808, .782, .712, .690])
        for x in (-.020, 0, .020): out.append(('Crest' if u < .3 else 'Nape' if u < .62 else 'Withers', tuft((x + J1(.006), y + J1(.008), z - abs(x) * .45), (x * 9 + J1(.2), .75, .62 - u * .30), (.135 - .05 * abs(2 * u - .8)) * r.uniform(.7, 1.25) * (1 if x == 0 else .8), .0155, .9, (1, .2, 0), curl=J1(.25))))
    q, n = hide(False).on([(.05 * sin(a) + J1(.006), -.60 + .4 * (1 - cos(a)) * .1, .60 - .13 * u) for a, u in zip(r.uniform(-1.1, 1.1, 20), np.linspace(0, 1, 20))]); q, n = q[q[:, 1] > -.46], n[q[:, 1] > -.46]
    for p, d in zip(q, n): out.append(('Nape', tuft(p, d * .45 + V(J1(.15), .25, -1), .085 * r.uniform(.6, 1.2), .0135, .1, np.cross(d, (0, 0, 1)), curl=J1(.35))))
    for sg in (1, -1):
        S = 'L' if sg > 0 else 'R'; hp, kn = J('HaunchL'), J('CalfL')
        for i in range(9): u = i / 8; p = lerp((.085, .425, .545), (.108, .285, .375), u); out.append(('Haunch' + S, tuft((sg * p[0], p[1] - .006, p[2]), (sg * .15 + J1(.2), .75, -.8), .080 * r.uniform(.7, 1.2), .0135, .5, (1, 0, 0), curl=J1(.3))))
        for i in range(5): u = i / 4; p = lerp((.105, -.150, .395), (.105, -.180, .27), u); out.append(('Fore' + S, tuft((sg * p[0], p[1], p[2]), (sg * .1 + J1(.2), .8, -.8), .055 * r.uniform(.7, 1.2), .0095, .4, (1, 0, 0), curl=J1(.3))))
    # Long guard hair where a starved coat still holds it: down the breast, behind the elbow, over the haunch and along the belly.
    def lay(b, pts, d, l, w, droop=.5, sg=1):
        q, n = hide(False).on(pts)
        for p, m in zip(q, n): e = V(*d) + V(J1(.25), J1(.15), J1(.2)); e = e - m * min(0, e @ m) + m * .16; out.append((b, tuft(p - m * .001, e, l * r.uniform(.65, 1.25), w * r.uniform(.8, 1.2), droop, unit(np.cross(m, e)), .22, 5, 5, J1(.4))))
    lay('Withers', [(.045 * r.uniform(-1, 1), -.325 + .10 * u, .53 - .13 * u) for u in np.linspace(0, 1, 34)], (0, .35, -1), .070, .0085)
    for sg in (1, -1):
        S = 'L' if sg > 0 else 'R'; el = J('ForeL'); lay('Shoulder' + S, [(sg * (.100 + J1(.012)), -.150 + .02 * u, .55 - .13 * u) for u in np.linspace(0, 1, 9)], (sg * .1, .75, -.7), .070, .0100); lay('Haunch' + S, [(sg * .12, .40 - .05 * u + J1(.018), .60 - .17 * u) for u in np.linspace(0, 1, 13)], (sg * .05, .8, -.65), .072, .0105); lay('Withers', [(sg * .10, -.10 + .10 * u + J1(.01), .46 + .02 * u) for u in np.linspace(0, 1, 7)], (0, .8, -.6), .055, .0090); lay('Nape', [(sg * (.075 + J1(.01)), -.42 + .16 * u, .70 - .08 * u + J1(.03)) for u in np.linspace(0, 1, 12)], (sg * .05, 1, -.55), .078, .0110)
        lay('Crest', [(sg * (.055 + J1(.006)), -.435 + J1(.02), .70 + .045 * J1(1)) for _ in range(7)], (sg * .2, 1, -.35), .055, .0085)
    for i in range(46):
        u = i / 45; y = .60 + .30 * u; z = float(np.interp(y, [.60, .67, .74, .80, .90], [.567, .565, .577, .60, .66])); a = r.uniform(0, 2 * pi); b = 'Tail2' if y < .67 else 'Plume' if y < .80 else 'Plume2'; out.append((b, tuft((.007 * cos(a), y, z + .007 * sin(a)), (cos(a) * .55, 1.1, sin(a) * .5 - .25), (.085 + .06 * sin(pi * u)) * r.uniform(.8, 1.2), .0115, .35, (sin(a) + .01, 0, -cos(a)), curl=J1(.2))))
    return out


# ---- What it is made of ----------------------------------------------------------------------------------------------------------
ASH, SLATE, GREY, SKINC, BONE, OLD, RIFT = (srgb(c) for c in ('4a4654', '25232c', '8a8590', '4c414c', 'c9bfa6', '55473a', 'b550fa'))
def flow(P): # which way the hair lies: back along the body and down the limbs
    leg = smooth(P[:, 2], .46, .34)[:, None]; d = np.zeros_like(P); d[:, 1] = 1; d[:, 2] = -.35; e = np.zeros_like(P); e[:, 2] = -1; e[:, 1] = .25; d = d * (1 - leg) + e * leg; return d / np.linalg.norm(d, axis=1, keepdims=True)
def hair(P, N, wide=.0030, long=.045, seed=3):
    # Short coat: fine noise drawn out along the lie of the hair, wherever the surface turns; locks part and cross a little.
    d = flow(P); d = d + .35 * np.stack([fbm(P * 11, 2, seed=seed + k) for k in (9, 10, 11)], 1); t = d - N * (d * N).sum(1, keepdims=True); w = smooth(np.linalg.norm(t, axis=1), .50, .15)[:, None]; e = V(0, .25, -1) - N * (N @ V(0, .25, -1))[:, None]; d = t + e * w; d = d / np.maximum(np.linalg.norm(d, axis=1, keepdims=True), 1e-6); d = d.astype(np.float32); T = np.linspace(-.5, .5, max(7, min(17, int(long / wide * .9)))) * long; o = 0
    for x in T: o = o + fbm((P + d * x) * (.62 / wide), 2, seed=seed)
    return np.clip(o / len(T) * len(T) ** .5 * 1.15, -.8, .8)
def bone_stuff(m, col=None, k=1.):
    P = m['P']; n = fbm(P * 60 + m['seed'], 4, seed=2); g = fbm(P * (400, 90, 400), 3, seed=5); dirt = np.clip(1.25 - m['ao'] * 1.3 + n * .35, 0, 1); c = mix(srgb('b9ae96') if col is None else col, OLD, dirt[:, None]); c = c * (.86 + .14 * g + .22 * fbm(P * 22, 3, seed=6))[:, None]; crack = smooth(abs(fbm(P * (55, 26, 55), 3, seed=8)), .035, .0); return dict(col=c * (1 - .55 * crack[:, None]), rough=.52 + .2 * dirt + .05 * g, H=.0002 * n + .00012 * g - .0004 * crack * k)
def worn(P):
    # Where the left of the face has come away: over the muzzle, and in a second patch on the crown.
    x, z = P[:, 0], P[:, 2]; f = (P - J('Skull')) @ HF; up = (P - J('Skull')) @ HU; mid = fbm(P * 34, 4, seed=2); r = fbm(P * 75, 3, seed=14); q = smooth(((f - .150) / .085) ** 2 + ((up - .012) / .040) ** 2 + mid * .5 + r * .35, 1.05, .86) * (x < -.004) * (z > .55) + smooth(((f + .0) / .07) ** 2 + ((up - .075) / .022) ** 2 + mid * .6 + r * .35, 1.0, .80) * (z > .8); return np.clip(q, 0, 1) * (1 - smooth(abs(x), .030, .040) * smooth(z, .822, .832))
def flay(g):
    # Skin has a thickness: it stands proud round the bone in a curled, notched edge, and the bone lies below it with the sutures showing.
    near = (abs(g.g) < .015); P = g.points()[near]; a = P[:, 2] > .66; P = P[a]; k = worn(P); e = smooth(abs(k - .35), .35, .0); d = np.zeros(len(a), np.float32); k = k * smooth(np.abs(P[:, 0]), .052, .042); d[a] = .0046 * smooth(k, .45, .8) - .0030 * e + .0011 * smooth(k, .7, .9) * smooth(abs(fbm(P * 48, 3, 15)), .05, .0); g.g[near] += d; return g
def hide_stuff(m):
    P, N, cv, ao = m['P'], m['N'], m['cv'], m['ao']; x, y, z = P.T; big = fbm(P * 9, 4, seed=1); mid = fbm(P * 34, 4, seed=2); h0 = hair(P, N, .0060, .060, 5); h1 = hair(P, N, .0021, .034) * .75 + h0 * .55
    # Where the coat has gone: the face, the legs below the joint, the edge of the wound, and in patches.
    f = (P - J('Skull')) @ HF; up = (P - J('Skull')) @ HU; face = smooth(f, .02, .12) * (z > .5); hole = np.sqrt(((y - .035) / .155) ** 2 + ((z - .552) / .080) ** 2); torn = smooth(hole, 1.42, 1.02) * (abs(x) < .14) * (z > .4); inside = smooth(-(N[:, 0] * np.sign(x)), -.1, .35) * (hole < 1.15) * (abs(y - .03) < .19) * (abs(z - .55) < .12)
    bare = np.clip(smooth(big + mid * .5, .22, .42) + face * .85 + torn + smooth(z, .16, .07) * .7, 0, 1); fur = 1 - bare
    lay = smooth(-N[:, 2], -.2, .7); c = mix(SLATE, ASH, np.clip(.45 + big * .8 + h1 * .55, 0, 1)[:, None]); c = mix(c, GREY, np.clip((h1 - .05) * 1.2 + lay * .30 - .12 + smooth(cv, .1, .5) * .3, 0, .8)[:, None] * .7); wr = fbm(P * (120, 120, 60), 4, seed=6); pore = cells(P * 620, 3)[0]
    s = mix(SKINC, SLATE, np.clip(.45 + wr * .8 + big * .6, 0, 1)[:, None]); s = mix(s, srgb('6d565e'), np.clip(smooth(cv, .05, .5) * .6, 0, 1)[:, None]); s = mix(s, srgb('241419'), np.clip(torn * smooth(hole, 1.22, 1.0) * .9 + inside, 0, 1)[:, None]); c = mix(s, c, fur[:, None])
    # The left of the face is worn to the skull.
    sk = smooth(worn(P), .35, .65); b = bone_stuff(m, srgb('b5aa92')); c = mix(c, b['col'], sk[:, None]); rim = smooth(abs(sk - .5), .5, .1); c = mix(c, srgb('3a1a20'), (rim * .8)[:, None])
    nose = smooth(np.linalg.norm(P - h(0, .372, .004), axis=1), .030, .018); c = mix(c, srgb('17151a'), nose[:, None]); lip = smooth(up, -.012, -.028) * smooth(f, .09, .13) * (z > .5); c = mix(c, srgb('2a171c'), (lip * .8 * (1 - sk))[:, None]); eye = smooth(np.linalg.norm(np.abs(P * (1, 0, 0)) + P * (0, 1, 1) - EYE, axis=1), .034, .014); c = mix(c, srgb('120d14'), (eye * .85)[:, None])
    mud = smooth(z, .20, .02) * np.clip(.6 + mid, 0, 1); c = mix(c, srgb('3b3028'), (mud * .6)[:, None]); c = c * (1 - .45 * smooth(-cv, .05, .5))[:, None]
    g = np.zeros_like(P); vein = smooth(abs(fbm(P * 17, 2, seed=12)), .07, .0) * smooth(hole, 1.75, 1.05) * (abs(x) > .03) * smooth(y, .235, .19) * smooth(y, -.26, -.20) * (z > .4) * (z < .68); g += RIFT * ((vein * .9 + inside * .30 * np.clip(.5 + mid, 0, 1)) * (1 - sk))[:, None]
    return dict(col=c, rough=np.clip(mix(.62 + .1 * wr, .90 - .08 * h1, fur) - .2 * nose - .12 * lip - .2 * inside, .2, .95) * (1 - sk) + b['rough'] * sk, H=(.0013 * h1 + .0012 * np.maximum(h0, -.2)) * fur + bare * (1 - sk) * (.0009 * wr - .00025 * pore) - .0014 * sk + b['H'] * sk, glow=g)
def fur_stuff(m):
    P = m['P']; n = fbm(P * (300, 60, 60), 3, seed=4); c = mix(SLATE, GREY, np.clip(.30 + n * .9 + fbm(P * 12, 3, seed=1) * .7, 0, 1)[:, None] * .75); return dict(col=c, rough=.86 + .08 * n, H=.0006 * n)
def rift_stuff(m):
    P = m['P']; n = fbm(P * 30, 4, seed=3); k = np.clip(.55 + n * 1.1 + m['cv'] * .2, .1, 1.4)[:, None]; return dict(col=np.tile(srgb('2a0f3a'), (len(P), 1)), rough=.45, glow=mix(RIFT * 1.1, srgb('f0d0ff') * 2.2, np.clip(k - .55, 0, 1)) * (.35 + k), H=.001 * n)
def eye_stuff(m):
    q = m['P'] * (np.sign(m['P'][:, :1]) * (1, 0, 0) + (0, 1, 1)) - EYE; a = q @ unit(HF * .5 + V(.8, 0, 0)) / .0112; it = smooth(a, .55, .80)[:, None]; pu = smooth(a, .93, .975)[:, None]; return dict(col=mix(srgb('150a1c'), RIFT * .4, it), rough=.12, glow=RIFT * (it * 1.6 * (1 - pu) + .10))
def tooth_stuff(m): r = bone_stuff(m, srgb('d8c9a0')); r['rough'] = r['rough'] - .22; return r
def claw_stuff(m): n = fbm(m['P'] * (300, 40, 300), 3, seed=7); return dict(col=mix(srgb('1b181a'), srgb('6a5c4c'), np.clip(.25 + n * .7 + m['cv'] * .4, 0, 1)[:, None]), rough=.38 + .12 * n, H=.0002 * n)
def tongue_stuff(m): n = fbm(m['P'] * 250, 3, seed=7); return dict(col=mix(srgb('5a2f3c'), srgb('2f1826'), np.clip(.5 + n, 0, 1)[:, None]), rough=.32, H=.0004 * n)
def drawn(g):
    # The hide bridges the hollows of the body, but not between the toes.
    a = g.g.copy(); g.skin(.014); z = g.org[2] + np.arange(g.g.shape[2]) * g.step; k = smooth(z, .10, .065).astype(np.float32); g.g = g.g * (1 - k) + a * k; return flay(g)
def build(size=2048, fine=.0030, layout=True):
    body = hide(); jw = Sculpt(); jaw(jw); rb, rf, tg = ribs(), rift(), tongue(); one = lambda n, L, mat, thin=False: [Piece(n, *q, mat, b, thin=thin) for b, q in L]
    ps = [Piece.of('hide', drawn(body.field(fine)), hide_stuff, 17000), Piece.of('ribs', rb.field(.0018), bone_stuff, 3600, rb), Piece.of('rift', rf.field(.0025), rift_stuff, 1100, 'Spine'), Piece.of('jaw', jw.field(.0022), hide_stuff, 1900, 'Jaw'), Piece('eye', *eyes(), eye_stuff, 'Skull', dense=1.6), Piece.of('tongue', tg.field(.002), tongue_stuff, 420, tg)] + one('tooth', teeth(), tooth_stuff) + one('claw', claws(), claw_stuff) + one('fur', coat(), fur_stuff, True)
    return Beast(NAME, B, ps, size, body, .012, 8) if layout else ps


# ---- How it moves ------------------------------------------------------------------------------------------------------------------
import calm
from anim import *
# id: socket, damage, nearest, reach, startup, active, recovery, cooldown, advance, radius, weight, and the rest where it matters.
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
def rig():
    limbs = {}
    for s in 'LR':
        m = V(1 if s == 'L' else -1, 1, 1); limbs['Fore' + s] = Limb('Shoulder' + s, 'Fore' + s, 'Paw' + s, 'Toe' + s, grip=V(.112, -.275, 0) * m, follow=.35, fold=75, blade='Blade' + s, share=.38); limbs['Hind' + s] = Limb('Haunch' + s, 'Calf' + s, 'Hock' + s, 'Heel' + s, grip=V(.104, .335, 0) * m, follow=.4, fold=75, toe='Pad' + s)
    sp = [('EarL', (.08, -.405, .93), 420, 16, .02, .6), ('EarR', (-.08, -.405, .93), 420, 16, .02, .6), ('Tail', J('Tail2'), 150, 11, .10, .55), ('Tail2', J('Plume'), 110, 9, .12, .7), ('Plume', J('Plume2'), 90, 7.5, .14, .8), ('Plume2', (0, .90, .66), 80, 6.5, .16, .85), ('Tongue', J('TongueTip'), 260, 13, .1, .6), ('TongueTip', h(.006, .325, -.046), 220, 11, .15, .7)]
    st = {'Body': (0, .015, -.055), 'Croup': (3, 0, 0), 'Withers': (2, 0, 0), 'Nape': (14, 0, 0), 'Crest': (6, 0, 0), 'Skull': (-14, 0, 0), 'Jaw': (7, 0, 0), 'Tail': (10, 0, 0), 'ForeL': (.012, -.03, 0), 'ForeR': (.012, .02, 0), 'HindL': (.012, .03, 0), 'HindR': (.012, -.02, 0)}
    for k in st:
        if k.endswith('R') and k[:-1] + 'L' in st: st[k] = (-st[k][0], *st[k][1:])
    stand = {k: (0, 0, 0) for k in st}; stand.update({'Jaw': (3, 0, 0), 'Nape': (4, 0, 0), 'Skull': (-2, 0, 0)}); R = calm.keep(Rig(B, limbs, sp, 'Croup', st)); C = R.clip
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
    C('Bite', dur('Bite'), {'Body': {.16: (0, .085, -.085), q: (0, -.10, -.035), q + .1: (0, -.13, -.045), .62: (0, -.02, -.06)}, 'Croup': {.16: (-3, 0, 0), q: (5, 0, 0)}, 'Withers': {.16: (5, 6, 0), q + .04: (-6, -4, 0)}, 'Nape': {.17: (-14, 8, 0), q + .02: (26, -5, 0), q + .12: (24, -9, 0)}, 'Crest': {.17: (-12, 0, 0), q + .02: (12, 0, 0)}, 'Skull': {.17: (6, 6, 14), q - .04: (-34, 0, 12), q + .05: (-22, -4, -10), q + .12: (-16, -12, -18), .62: (-14, 2, 0)}, 'Jaw': {.14: (12, 0, 0), q - .05: (40, 0, 0), q + .03: (38, 0, 0), q + .075: (0, 0, 0), .60: (2, 0, 0)}, 'Tongue': {q: (-6, 0, 0)}, 'ForeL': {.14: (.012, -.03, 0), q - .02: (.016, -.17, .03), q + .06: (.016, -.18, 0), .66: (.012, -.17, 0), .74: (.012, -.08, .03)}, 'EarL': {q: (-30, 0, 0)}, 'EarR': {q: (-30, 0, 0)}})
    q = a['Snap']['time'][0]; r2 = q + .34
    C('Snap', dur('Snap'), {'Body': {.15: (.02, .07, -.085), q: (-.02, -.08, -.04), q + .14: (.0, .0, -.075), r2: (.02, -.13, -.035), r2 + .12: (.01, -.12, -.05)}, 'Withers': {.15: (4, -10, 0), q + .03: (-4, 8, 0), q + .15: (4, 10, 0), r2 + .03: (-5, -8, 0)}, 'Nape': {.15: (-8, -14, 0), q + .03: (24, 14, 0), q + .16: (-10, 16, 0), r2 + .03: (26, -12, 0)}, 'Skull': {.15: (4, -10, -16), q - .02: (-32, 8, -22), q + .08: (-14, 18, 10), q + .18: (2, 12, 18), r2 - .02: (-34, -8, 24), r2 + .08: (-14, -20, -12)}, 'Jaw': {.12: (10, 0, 0), q - .04: (38, 0, 0), q + .02: (36, 0, 0), q + .07: (0, 0, 0), q + .16: (12, 0, 0), r2 - .05: (42, 0, 0), r2 + .02: (40, 0, 0), r2 + .07: (0, 0, 0), r2 + .24: (3, 0, 0)}, 'ForeR': {q - .06: (-.012, .0, .04), q + .03: (-.012, -.13, 0), 1.0: (-.012, -.10, 0)}, 'ForeL': {q + .12: (.012, -.03, 0), r2 - .08: (.012, -.12, .05), r2 + .02: (.012, -.20, 0), 1.02: (.012, -.14, .02)}, 'HindL': {q + .1: (.012, .03, 0), r2: (.012, -.03, .03), r2 + .1: (.012, -.05, 0), 1.0: (.012, 0, .02)}})
    q = a['Swipe']['time'][0]
    C('Swipe', dur('Swipe'), {'Body': {.24: (.035, .075, -.045), q: (.0, -.07, -.02), q + .16: (-.02, -.09, -.07), .76: (-.01, -.01, -.06)}, 'Croup': {.24: (-9, 0, 4), q + .05: (-6, 0, -2)}, 'Spine': {.24: (-4, -5, 4), q + .1: (4, 6, -4)}, 'Withers': {.24: (-7, -14, 8), q: (-4, 2, 0), q + .14: (6, 16, -9)}, 'Nape': {.24: (4, -8, 0), q + .1: (14, 4, 0)}, 'Skull': {.24: (-10, 8, -10), q + .1: (-16, -8, 8)}, 'Jaw': {.2: (22, 0, 0), q + .1: (26, 0, 0)}, 'ForeR': {.10: (-.02, .02, .05), .26: (-.16, .02, .46), q - .02: (-.18, -.36, .44), q + .08: (.02, -.45, .27), q + .18: (.16, -.28, .08), q + .26: (.10, -.18, .0), .82: (-.0, -.06, .03)}, 'ForeR.turn': {.24: (-20, 0, 0), q - .02: (-55, 0, -10), q + .08: (-10, 30, 0), q + .2: (25, 20, 0), q + .27: (0, 0, 0)}, 'ForeR.shin': {.24: (25, 0, 0), q: (-10, 0, 0)}, 'ForeL': {.2: (-.03, -.03, 0), .8: (-.03, -.03, 0)}})
    q = a['Rake']['time'][0]
    both = {}
    for s, g in (('L', 1), ('R', -1)): both['Fore' + s] = {.12: (g * .012, -.03, 0), .30: (g * .02, -.03, .42), .46: (g * .05, -.22, .82), q - .06: (g * .05, -.44, .80), q + .03: (g * .02, -.50, .42), q + .11: (g * .015, -.42, .0), 1.02: (g * .012, -.38, .0), 1.16: (g * .012, -.16, .04)}; both['Fore' + s + '.turn'] = {.3: (45, 0, 0), .46: (-10, 0, 0), q - .05: (-50, 0, 0), q + .11: (0, 0, 0)}; both['Fore' + s + '.shin'] = {.32: (45, 0, 0), .46: (30, 0, 0), q: (-15, 0, 0)}
    C('Rake', dur('Rake'), {'Body': {.14: (0, .06, -.11), .46: (0, -.03, -.03), q: (0, -.12, -.01), q + .12: (0, -.20, -.085), 1.02: (0, -.17, -.075)}, 'Croup': {.14: (4, 0, 0), .46: (-50, 0, 0), q - .03: (-46, 0, 0), q + .11: (5, 0, 0), .95: (3, 0, 0)}, 'Spine': {.46: (-8, 0, 0), q + .11: (7, 0, 0)}, 'Withers': {.46: (-4, 0, 0), q + .11: (8, 0, 0)}, 'Nape': {.14: (20, 0, 0), .46: (20, 0, 0), q + .11: (4, 0, 0)}, 'Skull': {.46: (18, 0, 0), q + .1: (-26, 0, 0), .95: (-22, 0, 0)}, 'Jaw': {.4: (30, 0, 0), q + .1: (34, 0, 0), .9: (12, 0, 0)}, 'HindL': {.46: (.03, .05, 0), 1.0: (.03, -.03, 0)}, 'HindR': {.46: (-.03, .0, 0), 1.0: (-.03, -.06, 0)}, **both})
    q = a['Lunge']['time'][0]; e = q + .28
    fl = {}
    for s, g, d in (('L', 1, 0), ('R', -1, .03)): fl['Fore' + s] = {.3: (g * .012, -.03, 0), q - .06 + d: (g * .02, -.14, .16), q + .04: (g * .035, -.40, .42), e - .10: (g * .03, -.40, .26), e + d: (g * .015, -.22, 0), 1.1: (g * .012, -.05, 0)}; fl['Fore' + s + '.turn'] = {.32: (0, 0, 0), q - .04: (40, 0, 0), q + .05: (-35, 0, 0), e - .08: (-20, 0, 0), e + d: (0, 0, 0)}; fl['Hind' + s] = {.42: (g * .012, .02, 0), q + .02: (g * .012, .14, .02), q + .12: (g * .02, .28, .20), e - .04: (g * .02, .06, .20), e + .10 + d: (g * .012, -.10, 0), 1.08: (g * .012, 0, 0)}; fl['Hind' + s + '.turn'] = {.40: (0, 0, 0), q + .02: (45, 0, 0), q + .12: (80, 0, 0), e: (30, 0, 0), e + .1: (0, 0, 0)}
    C('Lunge', dur('Lunge'), {'Body': {.30: (0, .13, -.165), .40: (0, .14, -.17), q + .02: (0, -.04, .07), q + .14: (0, -.10, .17), e: (0, -.10, .02), e + .12: (0, -.06, -.12), 1.05: (0, 0, -.07)}, 'Croup': {.34: (6, 0, 0), q: (-22, 0, 0), q + .14: (-6, 0, 0), e: (12, 0, 0), e + .12: (0, 0, 0)}, 'Spine': {.34: (9, 0, 0), q + .08: (-9, 0, 0), e + .1: (8, 0, 0)}, 'Withers': {.34: (4, 0, 0), q + .08: (-6, 0, 0)}, 'Nape': {.34: (-2, 0, 0), q + .1: (22, 0, 0), e + .08: (6, 0, 0)}, 'Skull': {.34: (-6, 0, 0), q: (-22, 0, 0), q + .2: (-28, 6, 14), e + .08: (-12, -8, -16)}, 'Jaw': {.3: (4, 0, 0), q: (26, 0, 0), q + .10: (46, 0, 0), q + .18: (44, 0, 0), q + .235: (0, 0, 0), e + .2: (2, 0, 0)}, 'EarL': {.34: (-30, 0, 0), e: (-34, 0, 0)}, 'EarR': {.34: (-30, 0, 0), e: (-34, 0, 0)}, 'Tail': {.34: (-14, 0, 0), q + .1: (-20, 0, 0)}, **fl})
    q = a['Harry']['time'][0]
    C('Harry', dur('Harry'), {'Body': {.18: (-.05, .02, -.06), q + .04: (.10, .06, -.05), q + .16: (.10, .06, -.05), .84: (.02, .02, -.06)}, 'Croup': {.18: (0, -10, 0), q + .04: (0, 48, -6), q + .16: (0, 50, -6)}, 'Spine': {.18: (0, -10, 0), q + .04: (0, 34, -4), q + .18: (0, 34, 0)}, 'Withers': {.18: (0, -12, 0), q + .04: (0, 36, 0), q + .18: (0, 34, 0)}, 'Nape': {.18: (6, -20, 0), q: (12, 26, 0), q + .08: (20, 34, 0)}, 'Crest': {q + .05: (6, 14, 0)}, 'Skull': {.18: (-10, -18, 0), q - .02: (-30, 18, 24), q + .07: (-18, 24, -8), q + .2: (-10, 14, 0)}, 'Jaw': {q - .05: (40, 0, 0), q + .05: (40, 0, 0), q + .11: (0, 0, 0)}, 'ForeL': {.2: (.012, -.03, 0), q - .06: (.18, .06, .08), q + .06: (.30, .18, 0), .72: (.30, .18, 0), .88: (.12, .05, .07)}, 'ForeR': {.12: (-.012, .02, 0), q - .10: (.10, .0, .10), q + .03: (.26, .05, .0), .66: (.26, .05, 0), .82: (.08, .02, .07)}, 'HindL': {.2: (.012, .03, 0), q: (.02, .06, .0), .8: (.02, .06, 0)}, 'HindR': {.24: (-.012, -.02, 0), q - .04: (.02, -.08, .05), q + .05: (.05, -.12, 0), .74: (.05, -.12, 0), .9: (.0, -.05, .04)}})
    R.mirror('Harry', 'HarryR')
    q = a['Rift']['time'][0]; E2 = q + .5
    shake = lambda u: {'Skull': (1.6 * sin(u * 71), 1.8 * sin(u * 57), 0), 'Withers': (.8 * sin(u * 63), 0, .8 * sin(u * 49))} if .3 < u < E2 else {}
    C('Rift', dur('Rift'), {'Body': {.35: (0, .09, -.10), .72: (0, .11, -.12), q + .02: (0, -.05, -.05), E2: (0, -.07, -.055), E2 + .2: (0, -.01, -.10)}, 'Croup': {.6: (-4, 0, 0), q + .02: (4, 0, 0)}, 'Spine': {.4: (-7, 0, 0), .72: (-10, 0, 0), q + .02: (7, 0, 0), E2: (5, 0, 0)}, 'Withers': {.4: (-4, 0, 0), .72: (-7, 0, 0), q: (6, 0, 0)}, 'Nape': {.4: (-22, 0, 0), .74: (-38, 0, 0), q + .03: (22, -14, 0), q + .25: (22, 0, 0), E2: (22, 14, 0), E2 + .22: (30, 0, 0)}, 'Crest': {.74: (-16, 0, 0), q + .03: (8, 0, 0)}, 'Skull': {.4: (-2, 0, 0), .74: (-10, 0, 0), q + .03: (-36, -8, 0), E2: (-34, 8, 0), E2 + .22: (-8, 0, 0)}, 'Jaw': {.4: (12, 0, 0), .74: (20, 0, 0), q: (48, 0, 0), E2: (48, 0, 0), E2 + .14: (8, 0, 0)}, 'ForeL': {.3: (.05, -.03, 0), 1.7: (.05, -.03, 0)}, 'ForeR': {.42: (-.05, -.03, 0), 1.7: (-.05, -.03, 0)}, 'HindL': {.36: (.03, .05, 0), 1.7: (.03, .05, 0)}, 'HindR': {.46: (-.03, .05, 0), 1.7: (-.03, .05, 0)}, 'EarL': {.6: (-32, 0, 0), E2: (-32, 0, 0)}, 'EarR': {.6: (-32, 0, 0), E2: (-32, 0, 0)}, 'Tail': {.7: (26, 0, 0), q: (-10, 0, 0)}}, shake)
    # ---- Hurts
    C('Flinch', .33, {'Body': {.07: (.02, .05, -.075)}, 'Withers': {.06: (-4, 9, 8)}, 'Nape': {.06: (-16, 16, 0), .16: (6, 4, 0)}, 'Skull': {.06: (-4, 14, 22), .18: (-14, -4, -6)}, 'Jaw': {.06: (28, 0, 0), .2: (6, 0, 0)}, 'ForeR': {.08: (-.02, .02, .03), .18: (-.02, .05, 0)}, 'EarL': {.05: (-34, 0, 0)}, 'EarR': {.05: (-34, 0, 0)}})
    C('HeavyHit', .56, {'Body': {.10: (.07, .12, -.10), .24: (.08, .14, -.12), .42: (.02, .04, -.07)}, 'Croup': {.10: (-4, 8, 10), .28: (2, 4, 6)}, 'Withers': {.09: (-8, 16, 16), .26: (6, 4, 4)}, 'Nape': {.09: (-28, 22, 0), .24: (22, 0, 0)}, 'Skull': {.09: (-6, 20, 30), .24: (2, -10, -14), .4: (-10, 0, 6)}, 'Jaw': {.08: (38, 0, 0), .3: (10, 0, 0)}, 'ForeR': {.12: (.03, .10, .08), .24: (.05, .12, 0), .44: (0, .05, .03)}, 'ForeL': {.1: (.012, -.03, 0), .22: (.10, .05, .05), .32: (.10, .06, 0), .48: (.04, 0, .03)}, 'HindL': {.14: (.06, .08, .03), .24: (.09, .10, 0), .46: (.03, .05, .02)}, 'HindR': {.36: (.02, .06, 0)}, 'Tail': {.12: (24, 20, 0)}})
    C('Parried', .42, {'Body': {.09: (-.02, .13, -.03), .24: (-.02, .10, -.10)}, 'Croup': {.09: (-10, 0, 0), .24: (2, 0, 0)}, 'Withers': {.09: (-10, -8, -6)}, 'Nape': {.08: (-34, -10, 0), .22: (10, 0, 0)}, 'Skull': {.08: (-24, -10, -18), .2: (4, 8, 12)}, 'Jaw': {.06: (34, 0, 0), .2: (12, 0, 0)}, 'ForeL': {.10: (.03, .02, .16), .22: (.02, .07, 0), .34: (.012, .02, .03)}, 'ForeR': {.12: (-.03, .08, .12), .24: (-.02, .10, 0), .36: (-.012, .05, .03)}})
    C('Stunned', 1.4, {'Body': {0: (0, .03, -.14), .5: (.03, .03, -.155), 1.0: (-.03, .03, -.15)}, 'Croup': {0: (4, 0, 0), .5: (4, 0, 4), 1.: (4, 0, -4)}, 'Withers': {0: (8, 0, 0), .55: (8, 0, 6), 1.05: (8, 0, -6)}, 'Nape': {0: (26, 0, 0), .4: (30, 12, 0), .9: (26, -12, 0)}, 'Skull': {0: (-6, 0, 0), .45: (-4, 6, 16), .95: (-8, -8, -16)}, 'Jaw': {0: (18, 0, 0), .5: (24, 0, 0)}, 'EarL': {0: (-20, 0, 0)}, 'EarR': {0: (-20, 0, 0)}, 'Tail': {0: (30, 0, 0)}, 'ForeL': {0: (.06, -.06, 0)}, 'ForeR': {0: (-.06, .03, 0)}, 'HindL': {0: (.05, .06, 0)}, 'HindR': {0: (-.05, 0, 0)}}, breath(2, 1.6), loop=True)
    down = dict(Body=(0, .03, -.14)); C('Recover', .56, {'Skull': {.18: (4, 24, 20), .28: (0, -24, -20), .38: (-6, 14, 12)}, 'Nape': {.2: (20, 8, 0), .3: (18, -8, 0)}, 'Jaw': {.3: (20, 0, 0)}}, start={'Body': (0, .03, -.14), 'Croup': (4, 0, 0), 'Withers': (8, 0, 0), 'Nape': (26, 0, 0), 'Skull': (-6, 0, 0), 'Jaw': (18, 0, 0), 'Tail': (30, 0, 0), 'ForeL': (.06, -.06, 0), 'ForeR': (-.06, .03, 0), 'HindL': (.05, .06, 0), 'HindR': (-.05, 0, 0)})
    # Dying: the forelegs go first, it rolls onto its right side, and the head comes down last.
    # (pole: which way the knee points, so that the under leg lies on the floor)
    dead = {'Body': (-.13, .06, -.452), 'Croup': (0, 0, -84), 'Spine': (0, -4, -2), 'Withers': (0, -8, -3), 'Nape': (6, 0, 2), 'Crest': (2, 6, 0), 'Skull': (0, 9, 2), 'Jaw': (20, 0, 0), 'Tail': (8, 4, 0), 'Tail2': (0, 3, 0), 'Plume': (0, -3, 0), 'EarL': (-20, 0, 0), 'EarR': (0, 0, 50), 'HindR.pole': (-60, 0, 0), 'HindL.pole': (8, 0, 0), 'ForeL': (.30, -.05, .10), 'ForeR': (.34, -.02, .035), 'HindL': (.34, .06, .085), 'HindR': (.32, .10, .035), 'ForeL.turn': (40, 0, -78), 'ForeR.turn': (30, 0, -90), 'HindL.turn': (35, 0, -78), 'HindR.turn': (30, 0, -90)}
    z = {k: {} for k in dead}
    for k, v in dead.items(): v = V(*v) if not k.endswith('.pole') else V(v[0]); z[k] = {.62 if k in ('Body', 'Croup', 'Spine') else .72: tuple(v * (1.02 if k == 'Croup' else 1)), 1.3: tuple(v)}
    z['HindR.pole'].update({.46: (-60,)}); z['Body'].update({.12: (.02, .06, -.05), .30: (.01, -.02, -.23), .46: (-.05, .02, -.33)}); z['Croup'].update({.12: (-5, 4, 6), .30: (12, 0, 4), .46: (6, 0, -34)}); z['Nape'].update({.10: (-26, 12, 0), .34: (24, 0, 0), .62: (-14, -4, 8), .84: (8, -4, 2)}); z['Skull'].update({.10: (-10, 14, 20), .34: (8, 0, 0), .60: (-14, 10, 10)}); z['Jaw'].update({.1: (40, 0, 0), .4: (14, 0, 0), .7: (30, 0, 0)}); z['ForeL'].update({.14: (.03, -.10, .02), .34: (.08, .02, .02)}); z['ForeR'].update({.2: (-.02, .10, .02), .36: (.04, .12, .015)}); z['HindL'].update({.3: (.03, .03, 0), .46: (.14, .02, .03)}); z['HindR'].update({.3: (-.02, 0, 0), .48: (.10, .05, .01)})
    C('Death', 1.3, z, end=dead, swing=.3); C('Dead', .1, None, start=dead, end=dead, swing=0)
    return R


NAME = 'Hound'
STAGE = dict(eye=(-3, -1.2, .8), at=(0, -.05, .55), wide=2.3)
SHOTS = [((-3, -2.2, 1.3), (0, -.0, .50), 1.75), ((-4, 0, .6), (0, 0, .48), 1.95), ((0, -4, .7), (0, 0, .5), 1.1), ((-2, -2.2, 1.0), (0, -.62, .73), .55), ((2.4, 3, 1.6), (0, .1, .5), 1.75), ((-3, -.8, .5), (0, .02, .52), .6)]
RINGS = [(EYE * (s, 1, 1), .024, (.8 * s, -.45, .25)) for s in (1, -1)]
