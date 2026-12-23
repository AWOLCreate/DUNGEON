# The Dungeon Scavenger: a wiry, hunchbacked goblin that lives off what adventurers leave behind, and wears it. A looted sack rides on its
# back, a pot lid serves as its pauldron, and its club was the leg of somebody's table. 1.3 m to the crown, 1.1 m as it stoops.
import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'forge'))
from parts import *
import mats
NAME = 'Scavenger'; B = {}
def bone(k, at, up=None, sym=False):
    B[k] = (V(*at), up)
    if sym: B[other(k)] = (V(*at) * (-1, 1, 1), other(up) if up and up[-1] == 'L' else up)
J = lambda k: B[k][0]
bone('Rig', (0, 0, 0)); bone('Hip', (0, .035, .52), 'Rig'); bone('Chest', (0, .075, .68), 'Hip'); bone('Neck', (0, -.01, .93), 'Chest'); bone('Head', (0, -.095, 1.02), 'Neck'); bone('Jaw', (0, -.115, 1.035), 'Head'); bone('EarL', (.098, -.10, 1.095), 'Head', True); bone('EarTipL', (.205, -.055, 1.125), 'EarL', True)
bone('ArmL', (.158, .02, .875), 'Chest', True); bone('ElbowL', (.262, .085, .675), 'ArmL', True); bone('PalmL', (.315, -.095, .515), 'ElbowL', True)
bone('ThighL', (.082, .03, .505), 'Hip', True); bone('ShinL', (.135, -.075, .305), 'ThighL', True); bone('FootL', (.140, .035, .085), 'ShinL', True); bone('ToeL', (.152, -.065, .022), 'FootL', True)
bone('Sack', (.02, .175, .86), 'Chest'); bone('Scarf', (.05, -.075, .885), 'Chest'); bone('ClothF', (0, -.07, .495), 'Hip'); bone('ClothB', (0, .11, .50), 'Hip')
TIP = V(-.385, -.60, .765); HR = Hand(J('PalmR'), J('PalmR') - J('ElbowR') + V(.01, -.03, .02), TIP - J('PalmR'), .98, 4, (58, 72, 60), side=-1, thick=1.05); HL = Hand(J('PalmL'), J('PalmL') - J('ElbowL') + V(-.01, -.03, 0), V(-.25, -.75, .45), .98, 4, (24, 34, 30), side=1, thick=1.05, spread=.16, thumb=(24, 18))
if HR.p[0] < 0: HR = Hand(HR.w, HR.d, HR.a, .98, 4, (58, 72, 60), side=1, thick=1.05)
if HL.p[0] > 0: HL = Hand(HL.w, HL.d, HL.a, .98, 4, (24, 34, 30), side=-1, thick=1.05, spread=.16, thumb=(24, 18))
for i in range(3): B[f'DigitL{i}'] = (HL.fingers[(0, 1, 2)[i]][0], 'PalmL'); B[f'DigitR{i}'] = (HR.fingers[(0, 1, 2)[i]][0], 'PalmR')
B['ThumbL'] = (HL.thumb[0], 'PalmL'); B['ThumbR'] = (HR.thumb[0], 'PalmR'); HAFT = unit(HR.a); B['Tip'] = (HR.hold + HAFT * .52, 'PalmR'); TIP = J('Tip')


def h(x, f, u): return J('Head') + V(x, -.985 * f - .17 * u, .985 * u - .17 * f)       # to its left, out of the face, up
HA = ((1, 0, 0), (0, -.985, -.17), (0, -.17, .985))
def body():
    s = Sculpt(.02)
    s.limb('Hip', [(0, .035, .475, .072, .062), (0, .04, .53, .082, .070), (0, .045, .59, .076, .066)], .03); s.limb('Chest', [(0, .045, .60, .074, .066), (0, .055, .68, .088, .075), (0, .070, .76, .106, .086), (0, .062, .845, .108, .082), (0, .035, .90, .078, .060)], .04)
    s.ball('Hip', (0, -.018, .585), (.066, .050, .058), .04); s.ball('Chest', (0, .125, .80), (.074, .048, .075), .04)                                    # a small gut, and the hump
    for i in range(7): z = .60 + .045 * i; s.ball('Chest' if i else 'Hip', (0, .115 + .052 * sin(pi * i / 7) - .012 * (i > 5), z), (.009, .011, .014), .014)
    for i in range(5): z = .715 + .028 * i; s.line([(.020, -.020 + .012 * i / 4, z - .012), (.070, -.002, z), (.098, .055, z + .018), (.085, .115, z + .03)], .008, -.0045)       # ribs
    s.muscle('Chest', (.018, -.025, .80), (.135, .01, .855), .038, .016, wide=(0, .2, 1), k=.014, at=.4); s.limb('Chest', [(.012, -.030, .885, .008), (.075, -.018, .902, .008), (.150, .015, .900, .010)], .010, sym=True); s.muscle('Chest', (.030, .115, .74), (.145, .055, .85), .045, .018, wide=(0, .3, 1), k=.016); s.muscle('Chest', (.018, .06, .95), (.140, .04, .895), .026, .020, k=.018); s.limb('Chest', [(.05, .135, .86, .006), (.115, .105, .82, .006), (.065, .140, .73, .006)], .012, sym=True)
    s.muscle('Hip', (.030, -.055, .66), (.028, -.045, .52), .022, .012, k=.014); s.ball('Hip', (.070, .0, .555), (.016, .030, .014), .014, sym=True); s.ball('Hip', (.048, .085, .495), (.042, .040, .044), .025, sym=True)
    # neck, craning
    s.limb('Neck', [(0, .03, .885, .052, .050), (0, -.02, .945, .043, .043), (0, -.075, 1.005, .042, .042)], .03); s.muscle('Neck', (.018, -.030, .885), (.055, -.085, 1.035), .014, .012, k=.010); s.ball('Neck', (0, -.072, .945), (.011, .013, .016), .010); s.muscle('Neck', (.030, .055, .93), (.035, -.055, 1.05), .022, .018, k=.014)
    # arms: long, stringy
    a, e, p = J('ArmL'), J('ElbowL'), J('PalmL'); s.limb('ArmL', [(*a, .040, .036), (*lerp(a, e, .5), .026, .028), (*e, .024, .024)], .018, sym=True); s.muscle('ArmL', a + (-.012, .004, .040), lerp(a, e, .5) + (.014, 0, 0), .042, .030, wide=(0, 1, 0), k=.012, at=.4, bow=(.018, 0, .006)); s.muscle('ArmL', lerp(a, e, .12) + (-.004, -.022, 0), e + (.004, -.018, .014), .020, .022, k=.008, at=.55, bow=(0, -.012, 0)); s.muscle('ArmL', lerp(a, e, .10) + (.004, .024, 0), e + (.0, .020, .020), .021, .022, k=.008, at=.45, bow=(.004, .012, 0)); s.ball('ElbowL', e + (.004, .018, -.002), (.013, .014, .015), .010, sym=True)
    w = p - unit(p - e) * .004; s.limb('ElbowL', [(*e, .025, .025), (*lerp(e, w, .3), .025, .024), (*lerp(e, w, .75), .0175, .016), (*w, .020, .0165)], .012, sym=True, wide=(0, 1, -.8)); s.muscle('ElbowL', e + (.012, -.006, .010), lerp(e, w, .85) + (.008, 0, .006), .017, .016, k=.007, at=.3, bow=(.005, 0, .004)); s.muscle('ElbowL', e + (-.012, -.010, -.004), lerp(e, w, .85) + (-.006, 0, -.004), .018, .017, k=.007, at=.28, bow=(-.004, 0, -.004)); s.ball('ElbowL', w + (.013, .004, .006), .008, .006, sym=True)
    HL.sculpt(s, 'PalmL', ['DigitL0', 'DigitL1', 'DigitL2', 'DigitL2'], 'ThumbL'); HR.sculpt(s, 'PalmR', ['DigitR0', 'DigitR1', 'DigitR2', 'DigitR2'], 'ThumbR')
    # bandy legs
    t, n, f = J('ThighL'), J('ShinL'), J('FootL'); s.limb('ThighL', [(*t, .052, .056), (*lerp(t, n, .5), .040, .044), (*n, .030, .031)], .022, sym=True); s.muscle('ThighL', t + (.018, -.035, .020), n + (.006, -.016, .012), .036, .028, wide=(1, 0, 0), k=.010, at=.5, bow=(.010, -.010, 0)); s.muscle('ThighL', t + (.0, .045, -.005), n + (.0, .030, .010), .034, .026, wide=(1, 0, 0), k=.012, at=.4, bow=(0, .012, 0)); s.muscle('ThighL', t + (-.020, -.010, .0), n + (-.016, -.002, .02), .026, .024, k=.012, at=.35); s.ball('ShinL', n + (.002, -.018, .004), (.019, .015, .021), .010, sym=True)
    s.limb('ShinL', [(*n, .028, .029), (*lerp(n, f, .4), .023, .026), (*lerp(n, f, .85), .0165, .019), (*f, .021, .022)], .014, sym=True); s.muscle('ShinL', n + (.008, .024, -.010), lerp(n, f, .8) + (.002, .020, 0), .026, .024, k=.009, at=.32, bow=(.002, .014, 0)); s.limb('ShinL', [(*(n + V(-.002, -.018, -.02)), .008), (*(lerp(n, f, .5) + V(-.004, -.022, 0)), .0065), (*(f + V(-.004, -.016, .02)), .007)], .008, sym=True); s.ball('FootL', f + (.020, .004, .0), (.010, .012, .013), .008, sym=True); s.ball('FootL', f + (-.019, -.002, .006), (.010, .012, .013), .008, sym=True); global ENDS; ENDS = foot(s, 'FootL', f, 1.02, 3, True, .14, 'ToeL')
    face(s); return s
def face(s):
    H = 'Head'; s.ball(H, h(0, .010, .082), (.098, .108, .086), .02, axes=HA); s.ball(H, h(0, -.045, .070), (.080, .070, .070), .02, axes=HA); s.limb(H, [(*h(0, .06, .055), .080, .060), (*h(0, .085, .010), .070, .042)], .03)
    s.limb(H, [(*h(.004, .118, .094), .016, .015), (*h(.040, .114, .100), .020, .016), (*h(.078, .080, .098), .018, .015), (*h(.092, .045, .082), .012)], .012, sym=True)      # brow, heavy and drawn down
    s.limb(H, [(*h(.040, .100, .030), .018, .015), (*h(.076, .076, .036), .021, .017), (*h(.094, .030, .048), .014, .013)], .012, sym=True)     # cheekbones
    s.limb(H, [(*h(.074, .010, .040), .034, .026), (*h(.070, .016, .006), .030, .024), (*h(.056, .024, -.022), .024, .022)], .018, sym=True, wide=(0, 1, 0)); s.limb(H, [(*h(.040, .040, -.034), .034, .020), (*h(.030, .000, -.050), .036, .026), (*h(.016, -.050, -.055), .034, .030)], .022, sym=True)      # the corner of the jaw, and the throat behind it
    s.muscle(H, h(.070, -.020, .110), h(.084, .040, .044), .030, .014, wide=(0, 1, .4), k=.012); s.limb(H, [(*h(.062, .092, .022), .014, .012), (*h(.066, .078, .000), .013, .012), (*h(.062, .070, -.012), .009, .009)], .012, sym=True)      # temple, and the cheek hung from its bone
    s.ball(H, h(.045, .104, .064), (.027, .024, .021), .010, axes=HA, op=1, sym=True)
    s.limb(H, [(*h(.022, .121, .070), .006), (*h(.046, .124, .081), .0068), (*h(.070, .103, .070), .006)], .005, sym=True); s.limb(H, [(*h(.022, .119, .060), .0055), (*h(.046, .118, .046), .0070), (*h(.069, .100, .058), .0055)], .005, sym=True); s.line([h(.024, .118, .036), h(.050, .112, .026), h(.074, .088, .030)], .005, .003)
    # The nose: a great hooked thing, broken once.
    s.limb(H, [(*h(0, .108, .092), .016, .014), (*h(.003, .140, .076), .0175, .018), (*h(.006, .176, .056), .019, .018), (*h(.003, .200, .024), .021, .019), (*h(.0, .198, .000), .014, .013)], .010); s.ball(H, h(.006, .168, .070), (.014, .016, .012), .010, axes=HA); s.ball(H, h(.020, .172, .014), (.014, .019, .012), .008, axes=HA, sym=True); s.ball(H, h(.013, .184, .002), (.0065, .010, .007), .004, axes=HA, op=1, sym=True); s.line([h(.018, .160, .034), h(.032, .150, .014), h(.030, .140, .000)], .004, .003); s.ball(H, h(-.016, .186, .040), .0065, .004); s.ball(H, h(.030, .128, .046), .0055, .004); s.ball(H, h(-.060, .108, .022), .007, .004)
    s.limb(H, [(*h(.0, .128, -.004), .014, .012), (*h(.034, .118, -.004), .014, .012), (*h(.066, .086, .006), .010)], .010, sym=True)        # upper lip
    s.limb(H, [(*h(.026, .124, .026), .006), (*h(.050, .104, .004), .007), (*h(.072, .072, -.016), .006)], .010, sym=True)
    s.limb(H, [(*h(0, .03, -.012), .060, .010), (*h(0, .095, -.012), .056, .008), (*h(0, .150, -.012), .034, .007)], .006, op=1)
    for i in range(3): s.line([h(.0, .118 + .003 * i, .110 + .013 * i), h(.040, .110 + .002 * i, .117 + .013 * i), h(.075, .076, .118 + .012 * i)], .0045, .0026)
    for i in range(4): s.line([h(-.055 + .01 * i, .055 - .035 * i, .160 + .004 * i), h(.0, .066 - .036 * i, .166 + .004 * i), h(.055 - .01 * i, .055 - .035 * i, .160 + .004 * i)], .006, .0022, sym=False)
    for x, f, u, q in ((.045, .030, .158, .008), (-.030, -.03, .165, .010), (-.062, .05, .138, .007), (.020, -.08, .145, .009), (.07, -.05, .120, .008)): s.ball(H, h(x, f, u), q, .008)
    s.line([h(.080, .02, .130), h(.094, -.01, .100)], .012, .004); s.limb(H, [(*h(.060, .02, .125), .006), (*h(.078, -.010, .118), .005), (*h(.084, -.04, .100), .004)], .008, sym=True)
    # ears: long, ragged, a bite gone from the left one
    a, m, e = J('EarL'), J('EarTipL'), V(.300, .005, 1.135); s.limb('EarL', [(*(a + V(-.012, .0, -.01)), .034, .016), (*lerp(a, m, .35), .050, .010), (*m, .040, .007)], .012, wide=(-.15, .35, 1), sym=True); s.limb('EarTipL', [(*m, .040, .007), (*lerp(m, e, .5), .025, .005), (*e, .003, .002)], .006, wide=(-.15, .35, 1), sym=True); s.limb('EarL', [(*(a + V(.012, -.022, -.004)), .016, .012), (*(lerp(a, m, .5) + V(0, -.016, -.004)), .032, .010), (*(m + V(0, -.012, -.004)), .024, .006), (*(lerp(m, e, .5) + V(0, -.008, -.002)), .011, .004)], .006, wide=(-.15, .35, 1), sym=True, op=1); s.limb('EarL', [(*(a + V(-.004, -.016, .006)), .0075), (*(lerp(a, m, .45) + V(0, -.008, .008)), .0050), (*(lerp(a, m, .8) + V(.004, -.005, .010)), .0025)], .010, sym=True); w = unit((-.15, .35, 1))
    for g in (1, -1):       # the rim, rolled forward and thick where it leaves the head
        s.limb('EarL', [(*(a + w * g * .031 + V(-.008, -.008, -.006)), .0085), (*(lerp(a, m, .35) + w * g * .048 + V(0, -.007, 0)), .0068), (*(m + w * g * .0385 + V(0, -.006, 0)), .0052)], .006, sym=True, n=11); s.limb('EarTipL', [(*(m + w * g * .0385 + V(0, -.006, 0)), .0052), (*(lerp(m, e, .5) + w * g * .0235 + V(0, -.004, 0)), .0038), (*e, .0020)], .005, sym=True, n=9)
    s.ball('EarL', a + V(.012, -.026, -.020), (.012, .012, .016), .010, sym=True); [s.line([a + V(.03, -.02, -.012 + .012 * i), lerp(a, m, .6) + w * (-.024 + .018 * i) + V(0, -.02, 0), m + w * (-.022 + .016 * i) + V(.015, -.02, 0)], .005, .0022) for i in range(3)]
    for x, y, z, r in ((.245, -.02, 1.175, .017), (.222, -.03, 1.085, .012), (-.262, -.012, 1.112, .010), (-.196, -.04, 1.178, .009), (-.188, -.04, 1.172, .007)): s.ball(None, (x, y, z), r, .002, op=1)
def jaw():
    s = Sculpt(.012); K = 'Jaw'; s.muscle(K, h(.081, .040, .030), h(.066, .050, -.040), .030, .015, wide=(0, 1, 0), k=.012, at=.5, bow=(.007, 0, 0), ends=.6); [s.line([h(.093, .030 + .014 * i, .018), h(.092, .034 + .014 * i, -.006), h(.080, .040 + .013 * i, -.028)], .004, .0022) for i in range(3)]; s.limb(K, [(*h(.080, .020, .018), .013, .022), (*h(.072, .060, -.024), .015, .022), (*h(.046, .112, -.038), .017, .018), (*h(.012, .146, -.040), .018, .017)], .014, sym=True, n=11); s.limb(K, [(*h(0, .05, -.044), .058, .012), (*h(0, .11, -.050), .042, .014), (*h(0, .148, -.046), .020, .014)], .016); s.ball(K, h(0, .158, -.056), (.019, .017, .018), .014, axes=HA); s.limb(K, [(*h(.0, .160, -.026), .010), (*h(.034, .138, -.022), .0095), (*h(.066, .090, -.008), .008)], .008, sym=True); s.line([h(.0, .170, -.040), h(.03, .155, -.040), h(.05, .13, -.038)], .004, .0025); s.ball(K, h(.030, .146, -.052), .005, .004)
    s.limb(K, [(*h(0, .05, -.018), .046, .010), (*h(0, .115, -.018), .036, .009)], .006, op=1); return s
def tongue(): return Sculpt(.006).limb('Jaw', [(*h(0, .04, -.030), .028, .010), (*h(0, .09, -.026), .026, .009), (*h(.004, .130, -.022), .015, .006)]).line([h(0, .05, -.018), h(.003, .12, -.014)], .003, .002, sym=False)
EY = [h(.0445, .098, .0635), h(-.0445, .098, .0635)]; LOOK = [(.20, -1, -.10), (-.20, -1, -.10)]
def bits():
    # eyes, teeth, nails
    eyes = joined(*[orb(c, l, .0195) for c, l in zip(EY, LOOK)]); T = []; r = np.random.default_rng(5); U = V(*HA[2])
    for i in range(9):
        u = (i - 4) / 4; x = .052 * u; f = .146 - .052 * u * u
        if i not in (3,): T.append(('Jaw', fang(h(x, f, -.022), U + V(r.normal(0, .12), r.normal(0, .08), 0), .017 * (1.75 if i in (1, 7) else r.uniform(.75, 1.1)), .0052 * (1.35 if i in (1, 7) else 1), (0, .10, 0))))
        if i not in (5, 6): T.append(('Head', fang(h(x * .92, f - .010, -.006), -U + V(r.normal(0, .1), 0, 0), .012 * r.uniform(.7, 1.3), .0048)))
    N = [(f'DigitL{min(i, 2)}' if i >= 0 else 'ThumbL', m) for i, m in HL.nails(.013, .0058, claw=.6)] + [(f'DigitR{min(i, 2)}' if i >= 0 else 'ThumbR', m) for i, m in HR.nails(.013, .0058, claw=.6)]
    for p, d in ENDS:
        for sg in (1, -1): m = V(sg, 1, 1); q, e = p * m, d * m; N.append(('ToeL' if sg > 0 else 'ToeR', fang(q + V(0, 0, .004), e + V(0, 0, -.1), .024, .0072, (0, 0, -.28), 7, (1, 0, 0), .7)))
    return eyes, T, N
def region(*g):
    s = Sculpt(.02)
    for a in g: s.limb('Chest', *a[:1], **(a[1] if len(a) > 1 else {}))
    return s
def axis_(n): x = unit(np.cross(n, (0, .1, 1))); return x, np.cross(n, x)
def gear(bd):
    # What it has put on. Everything lies on the body it is worn over.
    out = []; add = lambda n, m, mat, b, **k: out.append(Piece(n, *m, mat, b, **k)); lea, lea2, red, iron, brass, wd, rope = MAT['leather'], MAT['leather2'], MAT['red'], MAT['iron'], MAT['brass'], MAT['wood'], MAT['rope']
    # jerkin: leather, open down the front, hacked off at the shoulders
    r = Sculpt(.02); r.limb('Chest', [(0, .04, .545, .16, .16), (0, .06, .70, .17, .17), (0, .06, .87, .17, .15), (0, .05, .915, .10, .10)], .02); r.limb(None, [(.225, .02, .93, .066, .10), (.19, .03, .82, .05, .085)], .02, op=1, sym=True); r.limb(None, [(0, -.14, .96, .065, .08), (.006, -.12, .84, .034, .08), (.010, -.10, .70, .020, .08), (.014, -.12, .52, .042, .08)], .008, op=1); r.limb(None, [(0, 0, .97, .07, .07), (0, -.02, 1.02, .08, .08)], .02, op=1)
    for x, y, z in ((.10, -.06, .535), (-.06, -.07, .55), (-.12, .06, .54), (.04, .14, .535), (.13, .08, .545), (-.02, .15, .55)): r.ball(None, (x, y, z), (.018, .03, .022), .006, op=1)
    g = plate(bd, r, .006, .008, .0035, .004, .010); out.append(Piece.of('jerkin', g, lea, 3600, Sculpt(.02).limb('Hip', [(0, .035, .47, .08), (0, .04, .59, .08)]).limb('Chest', [(0, .055, .62, .08), (0, .06, .86, .1)])))
    eye_ = {}                       # lacing: a cord through each pair of eyelets, slack over the gap, its ends knotted and hanging
    for sg in (1, -1):
        for i in range(4): z = .64 + .055 * i; p, n = bd.on([(sg * .040, -.1, z)]); eye_[sg, i] = (p[0] + n[0] * .0155, n[0]); x_ = axis_(n[0]); add('eyelet', swept([(*(eye_[sg, i][0] + (x_[0] * cos(a) + x_[1] * sin(a)) * .0052), .0022) for a in np.linspace(0, 2 * pi, 11)[:-1]], 5, n[0], closed=True), brass, 'Chest')
    def cord(a, b, lift):
        (p, n), (q, m) = a, b; return swept([(*(p - n * .008), .0026), (*(p + n * .002), .0029), (*(lerp(p, q, .18) + n * (.0055 + lift)), .0030), (*(lerp(p, q, .5) + (n + m) * .5 * (.0045 + lift) - V(0, 0, .0045)), .0030), (*(lerp(p, q, .82) + m * (.0055 + lift)), .0030), (*(q + m * .002), .0029), (*(q - m * .008), .0026)], 6, (0, 1, 0), 17)
    add('lace', cord(eye_[1, 0], eye_[-1, 0], 0), rope, 'Chest')
    for i in range(3): add('lace', cord(eye_[1, i], eye_[-1, i + 1], .0), rope, 'Chest'); add('lace', cord(eye_[-1, i], eye_[1, i + 1], .0048), rope, 'Chest')
    k0 = lerp(eye_[1, 3][0], eye_[-1, 3][0], .5) + V(0, -.006, .002); add('lace', joined(cord(eye_[1, 3], (k0, V(0, -1, 0)), 0), cord(eye_[-1, 3], (k0, V(0, -1, 0)), 0), orb(k0 + V(0, -.003, 0), (0, -1, 0), .0072, 8, 6), *[swept([(*(k0 + V(sg * .002, -.004, 0)), .0028), (*(k0 + V(sg * .014, -.012, -.014)), .0028), (*(k0 + V(sg * (.018 + .004 * sg), -.010, -.045 + .008 * sg)), .0026), (*(k0 + V(sg * .016, -.007, -.070 + .012 * sg)), .0034)], 6, n=12) for sg in (1, -1)]), rope, 'Chest')
    # belt, buckle, pouches, keys, a knife
    ring_ = [(.20 * sin(a), .04 - .20 * cos(a), .535 + .010 * cos(a)) for a in np.linspace(0, 2 * pi, 17)]; m, p, d, t = strap(bd, ring_, .019, .0055, .016, 52, True); add('belt', m, lea2, 'Hip'); i = 1; add('buckle', buckle(p[i], d[i], t[i], .026, .021), brass, 'Hip')
    for k, (ang, w, hh, dp) in enumerate(((.95, .030, .034, .020), (-1.15, .024, .028, .018), (-2.2, .034, .038, .022))):
        j = int((ang % (2 * pi)) / (2 * pi) * 51); n, q = unit(d[j] * (1, 1, 0)), p[j]; x = np.cross((0, 0, 1), n); A = (x, n, (0, 0, 1.)); c = q + n * dp * .7 + V(0, 0, -hh * .75); s = Sculpt(.006).box('Hip', c, (w * .72, dp * .55, hh * .72), .012, axes=A).ball('Hip', c + V(0, 0, -hh * .35) + n * .004, (w * .85, dp * .9, hh * .6), .014, axes=A); s.box('Hip', c + V(0, 0, hh * .48) + n * dp * .30, (w * .86, dp * .62, hh * .36), .006, .002, axes=A); s.line([c + x * w * .8 + n * dp + V(0, 0, hh * .10), c + n * dp * 1.3 + V(0, 0, hh * .02), c - x * w * .8 + n * dp + V(0, 0, hh * .10)], .003, .003, sym=False); out.append(Piece.of('pouch', s.field(.003), lea2 if k % 2 else lea, 520, 'Hip')); add('stud', stud(c + n * dp * 1.35 + V(0, 0, hh * .22), n, .005, .004), brass, 'Hip')
    j = int(((-.55) % (2 * pi)) / (2 * pi) * 51); q, n = p[j] + V(0, 0, -.03), unit(d[j] * (1, 1, 0)); x = np.cross((0, 0, 1), n); rg = [q + n * .010 + x * .017 * cos(a) + V(0, 0, .017 * sin(a) - .006) for a in np.linspace(0, 2 * pi, 13)[:-1]]; add('keys', joined(swept([(*c, .0022) for c in rg], 5, n, closed=True), *[joined(swept([(*(q + n * .012 + x * o + V(0, 0, -.020)), .0028), (*(q + n * .014 + x * o * 2.0 + V(0, 0, -.066)), .0026)], 5), swept([(*(q + n * .014 + x * (o * 2 + .001) + V(0, 0, -.060)), .003, .0016), (*(q + n * .014 + x * (o * 2 + .013) + V(0, 0, -.058)), .005, .0016)], 4)) for o in (-.010, .001, .012)]), iron, 'Hip')
    # rag round the neck, its tail down the front
    s = Sculpt(.014); rr = np.random.default_rng(2)
    for k in range(3): s.limb('Chest', [(.082 * sin(a) * (1 + .1 * k), .010 - .078 * cos(a) - .012 * k, .905 + .020 * k - .020 * cos(a) + .008 * sin(3 * a + k), .017, .014) for a in np.linspace(0, 2 * pi, 12)], .010, wide=(0, 0, 1), n=30)
    s.ball('Chest', (.050, -.085, .893), (.024, .018, .022), .012); out.append(Piece.of('scarf', s.field(.0035), red, 1500, 'Chest')); add('scarftail', rag([(.028, -.100, .888), (.052, -.104, .890), (.074, -.094, .888)], (.10, -.10, -1), .05, .20, 8, 5, .0045, .3, 4, 2, .006), red, 'Scarf'); add('scarftail', rag([(.040, -.108, .882), (.068, -.106, .884)], (.5, -.12, -1), .05, .13, 7, 4, .0045, .3, 9, 2, .006), red, 'Scarf')
    # loincloth
    add('clothF', rag([(-.066, -.052, .528), (0, -.078, .520), (.066, -.052, .528)], (0, -.06, -1), .14, .24, 10, 9, .0045, .42, 1, 2.2, .010), red, _hang('ClothF', .53, .40)); add('clothB', rag([(.080, .110, .530), (0, .140, .524), (-.080, .110, .530)], (0, .10, -1), .16, .26, 10, 9, .0045, .45, 3, 2.4, .010, (0, 1, 0)), MAT['brown'], _hang('ClothB', .53, .40)); add('clothS', rag([(-.105, .010, .530), (-.100, .055, .530), (-.086, .095, .530)], (-.25, .05, -1), .1, .17, 8, 6, .0045, .45, 6, 2, .008, (-1, 0, 0)), lea, _hang('ThighR', .56, .42, 'Hip')); add('clothS', rag([(.086, .095, .530), (.100, .055, .530), (.105, .010, .530)], (.25, .05, -1), .1, .15, 8, 6, .0045, .45, 8, 2, .008, (1, 0, 0)), lea, _hang('ThighL', .56, .42, 'Hip'))
    # pauldron: a pot lid beaten to fit, on its left shoulder, over a padded cap; and its strap
    a = J('ArmL'); ax = unit((.56, -.12, .82)); c = a + ax * .050 + V(-.006, 0, .004); add('lid', _lid(c, ax), iron, _two('ArmL', 'Chest', .55), dense=1.1); s = Sculpt(.012).ball('ArmL', a + ax * .010, (.066, .068, .056), .01, axes=(unit(np.cross((0, 1, 0), ax)), (0, 1, 0), ax)); s.under(a - ax * .018, -ax, .008, 2); out.append(Piece.of('pad', s.field(.004), MAT['brown'], 700, _two('ArmL', 'Chest', .5)))
    m, p2, d2, t2 = strap(bd, [(.135, -.02, .92), (.075, -.09, .86), (-.02, -.10, .76), (-.11, -.05, .66), (-.13, .05, .61)], .012, .004, .017, 40); add('strap', m, lea2, 'Chest'); add('strapbuckle', buckle(p2[17], d2[17], t2[17], .017, .014, .0024), brass, 'Chest'); m, *_ = strap(bd, [(-.13, .05, .61), (-.08, .16, .70), (.02, .19, .82), (.11, .12, .91), (.135, .0, .925)], .012, .004, .017, 40); add('strap', m, lea2, 'Chest')
    # rag wraps on shins and left forearm
    for sg in (1, -1):
        n0, f0 = J('ShinL') * (sg, 1, 1), J('FootL') * (sg, 1, 1)
        for k in range(4): u0, u1 = .30 + .15 * k, .52 + .15 * k; ln = [(*(lerp(n0, f0, lerp(u0, u1, q)) + V(cos(2 * pi * q * 1.1) * .06, sin(2 * pi * q * 1.1) * .06 + .004, 0)),) for q in np.linspace(0, 1, 9)]; m, *_ = strap(bd, ln, .0125, .0030, .002 + .0008 * k, 26); add('wrap', m, MAT['linen'], 'ShinL' if sg > 0 else 'ShinR')
    e0, p0 = J('ElbowL'), J('PalmL'); X = unit(np.cross(p0 - e0, (0, 0, 1))); Y = unit(np.cross(p0 - e0, X))
    for k in range(4): u0, u1 = .28 + .15 * k, .50 + .15 * k; m, *_ = strap(bd, [lerp(e0, p0, lerp(u0, u1, q)) + (X * cos(7 * q + k) + Y * sin(7 * q + k)) * .05 for q in np.linspace(0, 1, 9)], .0115, .0028, .002 + .0008 * k, 26); add('wrap', m, MAT['linen'], 'ElbowL')
    e0, p0 = J('ElbowR'), J('PalmR'); ax = unit(p0 - e0); m0 = lerp(e0, p0, .62); r = Sculpt(.01).limb('ElbowR', [(*lerp(e0, p0, .36), .05), (*lerp(e0, p0, .88), .05)], .01); out.append(Piece.of('bracer', plate(bd, r, .002, .006, .003, .003, .007), lea, 900, 'ElbowR'))
    for k in (.45, .78): m, *_ = strap(bd, [lerp(e0, p0, k) + (unit(np.cross(ax, (0, 0, 1))) * cos(a) + unit(np.cross(ax, np.cross(ax, (0, 0, 1)))) * sin(a)) * .05 for a in np.linspace(0, 2 * pi, 13)], .007, .003, .009, 26, True); add('bstrap', m, lea2, 'ElbowR')
    e, m_ = J('EarL'), J('EarTipL'); c = lerp(e, m_, .75) + V(0, -.012, -.050); add('earring', swept([(*(c + V(.016 * cos(q), 0, .016 * sin(q))), .0026) for q in np.linspace(0, 2 * pi, 13)[:-1]], 6, (0, 1, 0), closed=True), brass, 'EarL')
    rh = np.random.default_rng(12)          # what hair it has
    for i in range(26): a = rh.uniform(-1, 1); f = rh.uniform(-.13, -.01); q, n = bd.on([h(.05 * a, f, .16)]); out.append(Piece('hair', *tuft(q[0], n[0] + V(a * .5, .9, .1), rh.uniform(.05, .11), .0052, .8, (1, 0, 0), .4, 5, 5, rh.uniform(-.4, .4)), MAT['hair'], 'Head', thin=True))
    return out + sack() + club()
def _lid(c, ax):
    # Beaten sheet: two raised rings, a rolled rim, a dent, and a strap handle riveted across the top.
    x = unit(np.cross(ax, (0, 1, 0))); y = np.cross(ax, x); v, f = lathe([(.0, .004), (.034, .002), (.058, -.009), (.080, -.027), (.087, -.036), (.094, -.036), (.096, -.031), (.091, -.026), (.084, -.0205), (.072, -.0105), (.069, -.0055), (.064, -.0045), (.060, -.0035), (.040, .0065), (.037, .0105), (.032, .0112), (.028, .0095), (.0, .0125)], c, ax, 36); q = v - c; d = np.linalg.norm(q - (x * .045 + y * .030 - ax * .004), axis=1); v = v - ax * (.011 * smooth(d, .034, .006))[:, None]; b = [swept([(*(c + y * s * .034 + ax * .008), .0065, .0024), (*(c + y * s * .030 + ax * .013), .0060, .0026), (*(c + y * s * .022 + ax * .026), .0055, .0030), (*(c + ax * .030), .0055, .0034)], 8, x, 8) for s in (1, -1)]; return joined((v.astype(np.float32), f), *b, *[stud(c + y * s * .036 + x * o + ax * .0085, ax, .0040, .0030) for s in (1, -1) for o in (-.004, .004)], *[stud(c + (x * cos(a) + y * sin(a)) * .0905 - ax * .0265, unit(ax + (x * cos(a) + y * sin(a)) * .6), .0032, .0024, 6) for a in np.linspace(0, 2 * pi, 11)[:-1]])
def _hang(b, top, low, up='Hip'):
    def f(v): u = smooth(v[:, 2], top, low); return {b: .15 + .85 * u, up: .85 * (1 - u)}
    return f
def _two(a, b, t): return lambda v: {a: np.full(len(v), t), b: np.full(len(v), 1 - t)}
def sack():
    c = V(.035, .235, .775); s = Sculpt(.03); s.ball('Sack', c, (.112, .098, .122), .02); s.ball('Sack', c + (-.05, .01, -.06), (.080, .080, .075), .03); s.ball('Sack', c + (.055, .02, -.045), (.066, .072, .072), .03); s.ball('Sack', c + (.01, .03, .05), (.075, .06, .06), .03); s.limb('Sack', [(*(c + (0, -.01, .09)), .066), (*(c + (-.008, -.035, .150)), .030), (*(c + (-.010, -.042, .172)), .024), (*(c + (-.012, -.050, .200)), .046), (*(c + (-.012, -.054, .222)), .052, .040)], .016); s.limb(None, [(*(c + (-.012, -.052, .200)), .020), (*(c + (-.012, -.054, .245)), .042, .030)], .004, op=1)
    for i in range(13): a = i * 2 * pi / 13; q = V(cos(a), sin(a), 0); s.line([c + (0, -.03, .165) + q * .030, c + (0, -.02, .115) + q * .080, c + (0, 0, .05) + q * .120, c + q * (.13, .12, 0) + (0, 0, -.02 - .02 * (i % 3))], .012, .0065 * (1 - .3 * (i % 2)), sym=False)
    for i in range(5): u = -.05 - .025 * i; s.line([c + V(-.13, .02 + .01 * i, u + .03), c + V(-.07, .11, u), c + V(.0, .125, u - .012 * (-1) ** i), c + V(.08, .10, u + .008), c + V(.13, .02, u + .02)], .010, .0045, sym=False)
    s.limb('Sack', [(*(c + (.08, .055, -.02)), .014), (*(c + (.105, .070, -.055)), .012)], .02); s.ball('Sack', c + (-.075, .065, .0), (.022, .020, .03), .02)
    body_ = Piece.of('sack', s.field(.0045), MAT['sack'], 2600, 'Sack'); k = c + V(-.009, -.038, .160); cords = [swept([(*(k + V(cos(q) * .029, sin(q) * .029, .006 * j + .003 * sin(q))), .0042) for q in np.linspace(0, 2 * pi, 13)[:-1]], 6, (0, 0, 1), closed=True) for j in (-1, 0, 1)]
    out = [body_, Piece('cord', *joined(*cords, swept([(*(k + V(.02, .025, 0)), .004), (*(k + V(.04, .055, -.03)), .0038), (*(k + V(.042, .062, -.085)), .003)], 6, (1, 0, 0), 8)), MAT['rope'], 'Sack')]
    # a silver candlestick and a sword's hilt stick out of it
    a = c + V(-.030, -.040, .19); x = unit((-.32, .10, .94)); out.append(Piece('candlestick', *lathe([(.0, -.08), (.007, -.08), (.007, .0), (.013, .006), (.013, .012), (.006, .020), (.0065, .050), (.012, .056), (.016, .064), (.022, .070), (.022, .074), (.010, .075), (.010, .092), (.013, .095), (.010, .097), (.0, .092)], a, x, 14), MAT['brass'], 'Sack')); b = c + V(.022, -.050, .19); y = unit((.55, -.05, .83)); w = unit(np.cross(y, (0, 1, 0))); out.append(Piece('hilt', *joined(lathe([(0, -.08), (.008, -.08), (.008, .010), (.0075, .075), (0, .075)], b, y, 8), lathe([(.0, .072), (.011, .078), (.014, .087), (.011, .096), (0, .099)], b, y, 12), swept([(*(b - w * .058 + y * .004), .0055), (*(b - w * .03 + y * .010), .0065), (*(b + w * .03 + y * .010), .0065), (*(b + w * .058 + y * .004), .0055)], 7, y, 9)), MAT['iron'], 'Sack')); return out
def club():
    # A turned table leg, banded with iron where it split, and driven full of nails.
    o, x = HR.hold, HAFT; P = [(0, -.115), (.017, -.115), (.0185, -.108), (.0165, -.098), (.0135, -.090), (.0140, .07), (.0175, .085), (.0240, .096), (.0240, .104), (.0170, .114), (.0205, .135), (.0290, .170), (.0325, .215), (.0300, .250), (.0370, .262), (.0370, .272), (.0310, .282), (.0360, .310), (.0430, .370), (.0440, .420), (.0370, .470), (.0390, .480), (.0390, .492), (.0280, .505), (0, .509)]; q = []; [q.extend([(lerp(a[0], b[0], t), lerp(a[1], b[1], t)) for t in (0, .5)]) for a, b in zip(P, P[1:])]; q.append(P[-1]); w = lathe(q, o, x, 18); v = w[0]; n = fbm(v * 26, 3, 3)[:, None]; r = v - (o + ((v - o) @ x)[:, None] * x); v = v + r * n * .10; out = [Piece('club', v.astype(np.float32), w[1], mats.wood('5d4129', '1e130b', x, 'a08056'), 'PalmR', dense=1.15)]
    out.append(Piece('grip', *swept([(*(o + x * (-.075 + .13 * t) + (HR.d * cos(t * 44) + HR.p * sin(t * 44)) * .0150), .0052, .0030) for t in np.linspace(0, 1, 64)], 5, x), MAT['leather2'], 'PalmR'))
    for z, R in ((.325, .0400), (.448, .0425)): out.append(Piece('band', *lathe([(R - .004, -.013), (R + .001, -.013), (R + .0030, -.010), (R + .0030, .010), (R + .001, .013), (R - .004, .013)], o + x * z, x, 20), MAT['iron'], 'PalmR'))
    r = np.random.default_rng(8)
    for i in range(15): a = i * 2.4; z = .345 + .092 * ((i * .618) % 1); d = unit(HR.d * cos(a) + HR.p * sin(a) + x * r.uniform(-.25, .35)); c = o + x * z + d * .040; l = r.uniform(.026, .046); out.append(Piece('nail', *swept([(*(c - d * .012), .0036), (*(c + d * l * .55), .0034), (*(c + d * l + x * r.uniform(-.006, .006)), .0005)], 5, x), MAT['iron'], 'PalmR'))
    for i in range(6): a = i * 1.05 + .3; d = HR.d * cos(a) + HR.p * sin(a); out.append(Piece('rivet', *stud(o + x * (.325 if i % 2 else .448) + d * (.043 if i % 2 else .0455), d, .005, .003, 7), MAT['iron'], 'PalmR'))
    return out
def goblin(m, o):
    # Redder nose, ears and knuckles; dark lips and lids; a scar; the ears thin enough to let light through.
    P = m['P']; nose = smooth(np.linalg.norm(P - h(0, .19, .02), axis=1), .060, .015); ear = smooth(abs(P[:, 0]), .12, .20) * (P[:, 2] > 1.02); o['col'] = mix(o['col'], srgb('7c4a35'), nose * .55 + ear * .42); eye = np.minimum(np.linalg.norm(P - EY[0], axis=1), np.linalg.norm(P - EY[1], axis=1)); o['col'] = mix(o['col'], srgb('2a2418'), smooth(eye, .036, .019) * .75); v = smooth(abs(fbm(P * 48, 3, 9)), .05, 0) * ear; o['col'] = mix(o['col'], srgb('5a2b22'), v * .6); s = smooth(abs((P - h(-.052, .10, .08)) @ unit((.95, 0, -.3))), .004, .0012) * smooth(np.linalg.norm(P - h(-.052, .11, .066), axis=1), .055, .045) * (P[:, 0] < 0); o['col'] = mix(o['col'], srgb('a9806a'), s * .8); o['H'] = o['H'] + .0012 * s; mouth = smooth(np.linalg.norm((P - h(0, .10, -.012)) * (.6, 1, 2.2), axis=1), .055, .03); o['col'] = mix(o['col'], srgb('3a1d18'), mouth * .75); o['rough'] = o['rough'] - .18 * nose
MAT = dict(skin=mats.flesh('525c36', '283019', '7d6c44', '7f7d55', warts=.8, veins=.5, extra=goblin), leather=mats.leather('4d3624', '1f150e', 'a07c54'), leather2=mats.leather('33241a', '140d09', '7d5f42'), red=mats.cloth('64201b', '250c0b', '8f5144'), brown=mats.cloth('4b3d2c', '1c160f', '7c6a4e', dirt=.8), linen=mats.cloth('8c7f66', '3d3526', 'b5a88c', 900, .8), sack=mats.cloth('75603f', '352817', 'a68e64', 420, .6), iron=mats.metal('7d7a75', .78, .28), brass=mats.metal('a8803c', .12, .55, '3a2a12', '3f4a2c'), wood=mats.wood(), rope=mats.cloth('8d774f', '3a2d1a', 'b8a274', 1500, .5), tooth=mats.bone('c2ad78', '5a3f20'), nail=mats.plain('3b3020', .45), hair=mats.plain('1c1712', .7), eye=mats.eye(EY, LOOK, .0195, 'e0a020', 'cfc08a', True, .55), mouth=mats.flesh('6b2e30', '3a1518', '94504c', wet=.8, spots=0))
def build(size=2048, fine=.0036, layout=True):
    bd = body(); w = bd.copy(); jw = jaw(); eyes, T, N = bits(); ps = [Piece.of('skin', w.field(fine).skin(.006), MAT['skin'], 14500), Piece.of('jaw', jw.field(.0026), MAT['skin'], 1500, 'Jaw'), Piece.of('tongue', tongue().field(.0025), MAT['mouth'], 260, 'Jaw'), Piece('eye', *eyes, MAT['eye'], 'Head', dense=1.5)] + [Piece('tooth', *m, MAT['tooth'], b) for b, m in T] + [Piece('nail', *m, MAT['nail'], b) for b, m in N] + gear(bd); return Beast(NAME, B, ps, size, bd, .012, 6) if layout else ps
# ---- How it fights -------------------------------------------------------------------------------------------------------------------
from biped import *
STRIKES = dict(
    Swing=dict(socket='Tip', damage=10, reach=1.36, time=(.445, .22, .40), cooldown=.7, advance=.15, radius=.20, weight=1.3, stagger=.35, push=.7, clash=1.),
    Reverse=dict(socket='Tip', damage=10, reach=1.35, time=(.38, .23, .39), cooldown=.7, advance=.12, radius=.20, weight=1.1, stagger=.35, push=.7, clash=1., note='also the second half of a Swing'),
    Overhead=dict(socket='Tip', damage=18, reach=1.24, time=(.93, .08, .52), cooldown=1.6, advance=.15, radius=.22, weight=.8, stagger=1., push=1.1, clash=1.2),
    Jab=dict(socket='Tip', damage=7, reach=1.45, time=(.28, .14, .34), cooldown=.9, advance=.2, radius=.16, weight=1., stagger=.25, push=.9, clash=.6, note='the butt-end poke that keeps a shield busy'),
    Ankles=dict(socket='Tip', damage=9, reach=1.35, time=(.52, .22, .46), cooldown=2.4, advance=.1, radius=.22, weight=.7, stagger=.8, push=.4, clash=.8, note='ducks under and sweeps the legs'),
    Leap=dict(socket='Tip', damage=16, minimum=1.7, reach=3.0, time=(.62, .16, .60), cooldown=4.5, advance=1.7, radius=.26, weight=.9, stagger=1., push=1.2, blockable=False, armor=8),
    Kick=dict(socket='ToeR', damage=4, reach=1.05, time=(.30, .12, .36), cooldown=2.2, radius=.20, weight=.6, stagger=.7, push=1.8, note='dirt in the eyes, and room to swing'),
    Whirl=dict(socket='Tip', damage=11, reach=1.35, time=(.34, .34, .46), cooldown=1.8, radius=.22, weight=1., stagger=.5, push=.8, clash=.9, flank=True, note='spins on whoever got behind it'))
def rig():
    sp = [('EarL', J('EarTipL'), 520, 20, .015, .5), ('EarR', J('EarTipR'), 520, 20, .015, .5), ('EarTipL', (.300, .005, 1.135), 300, 12, .02, .8), ('EarTipR', (-.300, .005, 1.135), 300, 12, .02, .8), ('Sack', (.03, .24, .72), 190, 9, .0, .45), ('Scarf', (.07, -.12, .70), 120, 8, .0, .8), ('ClothF', (0, -.10, .32), 150, 9, .0, .75), ('ClothB', (0, .15, .32), 130, 8, .0, .75)]
    b = Biped(B, STRIKES, 3.5, 1., .055, 4, 1.25, springs=sp, haft=dict(R=(HR.hold, HAFT))).common(); b.swing(); b.reverse(); b.overhead(); b.thrust('Jab', .12); b.swing('Ankles', .9, 1., .08); b.leap(); b.kick(); b.whirl(); return b.R


TINT = dict(jerkin=(.8, .7, .6), red=(1.5, .5, .5)); STAGE = dict(eye=(-2.2, -3, 1.2), at=(0, -.05, .66), wide=2.1)
SHOTS = [((-2.2, -3, 1.3), (0, -.02, .66), 1.7), ((-4, -.01, .8), (0, 0, .66), 1.7), ((0, -4, .8), (0, 0, .66), 1.7), ((-1.4, -3, 1.3), (0, -.14, 1.07), .62), ((2.2, 3, 1.4), (0, 0, .66), 1.7), ((2.6, -2.2, .9), (.02, -.05, .72), .9)]
