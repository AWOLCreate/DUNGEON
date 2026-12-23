# The Crypt Skeleton: somebody buried with a sword, up again. Every bone is there that was there: ribs are missing on its left, where what
# killed it went in. A rotten belt, the rags of a shroud, a rusted longsword; a cold light far back in the skull. 1.68 m, 1.6 as it stoops.
import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'forge'))
from parts import *
import mats
NAME = 'Skeleton'; B = {}
def bone(k, at, up=None, sym=False):
    B[k] = (V(*at), up)
    if sym: B[other(k)] = (V(*at) * (-1, 1, 1), other(up) if up and up[-1] == 'L' else up)
J = lambda k: B[k][0]
bone('Rig', (0, 0, 0)); bone('Hip', (0, .03, .93), 'Rig'); bone('Chest', (0, .045, 1.10), 'Hip'); bone('Neck', (0, .005, 1.405), 'Chest'); bone('Head', (0, -.040, 1.495), 'Neck'); bone('Jaw', (0, -.055, 1.505), 'Head')
bone('ArmL', (.165, .025, 1.355), 'Chest', True); bone('ElbowL', (.235, .085, 1.085), 'ArmL', True); bone('PalmL', (.285, -.120, .945), 'ElbowL', True)
bone('ThighL', (.088, .025, .895), 'Hip', True); bone('ShinL', (.105, -.015, .490), 'ThighL', True); bone('FootL', (.110, .035, .085), 'ShinL', True); bone('ToeL', (.128, -.095, .022), 'FootL', True)
bone('ClothF', (0, -.075, .90), 'Hip'); bone('ClothB', (0, .13, .92), 'Hip'); bone('Shroud', (0, .12, 1.36), 'Chest')
def hands(sR=(58, 72, 60), way=V(-.10, -.80, .48), size=1.06):
    out = []
    for q, sg, a, c, sp, th in (('R', -1, way, sR, 0, (40, 30)), ('L', 1, V(-.25, -.75, .45), (20, 30, 26), .14, (20, 16))):
        w = J('Palm' + q); d = unit(w - J('Elbow' + q)) + V(-.06 * sg, -.12, .06); h = Hand(w, d, a, size, 4, c, side=1, spread=sp, thumb=th); h = h if h.p[0] * sg < 0 else Hand(w, d, a, size, 4, c, side=-1, spread=sp, thumb=th); out.append(h)
        for i in range(3): B[f'Digit{q}{i}'] = (h.fingers[i][0], 'Palm' + q)
        B['Thumb' + q] = (h.thumb[0], 'Palm' + q)
    return out
HR, HL = hands(); HAFT = HR.a; B['Tip'] = (HR.hold + HAFT * .86, 'PalmR'); TIP = J('Tip')
def knob(s, b, p, r, k=.006, sym=True): s.ball(b, p, r, k, sym=sym)
def shaft(s, b, a, e, w0, w1, w2, k=.008, bow=(0, 0, 0), sym=True, wide=(1, 0, 0), flat=1.): m = lerp(a, e, .5) + V(*bow); s.limb(b, [(*a, w0, w0 * flat), (*(lerp(a, m, .45)), w1 * 1.08, w1 * 1.08 * flat), (*m, w1, w1 * flat), (*(lerp(m, e, .55)), w1 * 1.08, w1 * 1.08 * flat), (*e, w2, w2 * flat)], k, wide=wide, sym=sym, n=13)
def spine(z0, z1):  # the back's own line: small of the back in, ribs out, neck forward
    z = np.linspace(z0, z1, 24); y = np.interp(z, [.96, 1.03, 1.12, 1.24, 1.34, 1.40, 1.46, 1.50, 1.53], [.062, .046, .066, .098, .078, .042, .010, -.014, -.030]); return [V(0, a, b) for a, b in zip(y, z)]
def skull(s):
    H = 'Head'; c = J('Head') + V(0, -.018, .095); s.ball(H, c + (0, .018, .012), (.071, .088, .070), .02); s.ball(H, c + (0, -.045, .010), (.060, .052, .058), .02); s.ball(H, c + (0, .070, -.012), (.052, .040, .048), .02)
    s.limb(H, [(*(c + (.012, -.088, -.008)), .012), (*(c + (.034, -.088, -.002)), .0115), (*(c + (.055, -.068, -.012)), .010)], .010, sym=True)                             # brow
    s.limb(H, [(*(c + (.050, -.066, -.050)), .012), (*(c + (.064, -.036, -.048)), .008, .010), (*(c + (.069, .000, -.040)), .006, .009), (*(c + (.064, .022, -.036)), .007)], .007, sym=True)     # cheek arch
    s.limb(H, [(*(c + (.057, -.064, -.014)), .008), (*(c + (.055, -.066, -.050)), .010)], .006, sym=True); s.limb(H, [(*(c + (0, -.078, -.050)), .030, .018), (*(c + (0, -.080, -.075)), .029, .018), (*(c + (0, -.076, -.092)), .027, .017)], .010); s.limb(H, [(*(c + (0, -.050, -.045)), .040, .03), (*(c + (0, -.030, -.055)), .036, .025)], .014)
    s.limb(H, [(*(c + (0, -.095, -.022)), .010), (*(c + (0, -.108, -.040)), .0065)], .006)
    s.ball(H, c + (.031, -.088, -.030), (.0205, .030, .0185), .006, op=1, sym=True); s.ball(H, c + (.029, -.060, -.028), (.017, .020, .015), .006, op=1, sym=True); s.limb(None, [(*(c + (0, -.112, -.046)), .005, .02), (*(c + (0, -.106, -.066)), .0125, .024)], .004, op=1, sym=False); s.limb(H, [(*(c + (0, -.088, -.046)), .0018), (*(c + (0, -.090, -.066)), .0018)], .002)
    s.ball(H, c + (.071, .008, -.012), (.014, .030, .026), .014, op=1, sym=True); s.ball(H, c + (.056, .030, -.034), (.015, .026, .024), .016, sym=True); s.limb(H, [(*(c + (.055, .034, -.040)), .014, .017), (*(c + (.052, .030, -.062)), .011, .013), (*(c + (.048, .024, -.080)), .006, .007)], .012, sym=True); s.ball(H, c + (0, .055, -.052), (.040, .036, .022), .018); s.limb(H, [(*(c + (.016, .036, -.066)), .008, .007), (*(c + (.011, .010, -.071)), .008, .008)], .006, sym=True); s.limb(H, [(*(c + (0, .016, -.060)), .020, .010), (*(c + (0, -.030, -.056)), .017, .012)], .012); s.ball(H, c + (0, .026, -.076), (.010, .012, .012), .004, op=1); s.limb(H, [(*(c + (.034, -.046, -.084)), .0065, .010), (*(c + (.030, -.066, -.085)), .0070, .011), (*(c + (.017, -.084, -.086)), .0070, .012), (*(c + (0, -.089, -.086)), .0070, .012)], .006, sym=True, wide=(0, 1, 0)); s.limb(H, [(*(c + (.050, -.058, -.058)), .009, .010), (*(c + (.036, -.056, -.078)), .008, .010)], .010, sym=True); s.line([c + (0, -.09, .035), c + (0, -.03, .083), c + (0, .05, .080), c + (0, .10, .03)], .003, .0014, sym=False); s.line([c + (.062, -.02, .04), c + (.03, -.012, .076), c + (0, -.01, .083)], .003, .0014)
    s.limb(None, [(*(c + (-.045, .015, .075)), .003, .02), (*(c + (-.056, -.018, .055)), .0035, .02), (*(c + (-.050, -.045, .045)), .001, .02)], .002, op=1, wide=(0, .5, 1)); s.ball(None, c + (-.048, .020, .078), (.013, .015, .022), .002, op=1); return c
def jaw():
    s = Sculpt(.008); K = 'Jaw'; c = J('Head') + V(0, -.018, .095); s.limb(K, [(*(c + (.058, .006, -.050)), .006, .010), (*(c + (.056, -.004, -.078)), .0065, .014), (*(c + (.051, -.016, -.108)), .008, .012), (*(c + (.038, -.055, -.122)), .0085, .011), (*(c + (.014, -.086, -.125)), .010, .012), (*(c + (-.001, -.090, -.126)), .011, .012)], .006, sym=True, n=17); s.limb(K, [(*(c + (.055, -.022, -.070)), .0045, .006), (*(c + (.054, -.012, -.095)), .006, .010)], .006, sym=True); s.ball(K, c + (0, -.096, -.132), (.014, .010, .011), .008); return s
def teeth():
    out = []; c = J('Head') + V(0, -.018, .095); r = np.random.default_rng(3)
    for i in range(13):
        u = (i - 6) / 6; x = .029 * sin(u * 1.45); y = -.091 + .036 * (1 - cos(u * 1.45)) ** .9; d = unit((sin(u * 1.45), -cos(u * 1.45), 0)); w = .0036 if abs(u) < .5 else .0044
        for up in (1, 0):
            if (i, up) in ((3, 1), (9, 0), (10, 0), (2, 0)): continue
            z = -.093 if up else -.117; l = .013 * r.uniform(.85, 1.15); g = -1 if up else 1; p = c + V(x * (1 if up else .95), y + (0 if up else .003), z); out.append(('Head' if up else 'Jaw', swept([(*(p - V(0, 0, g * .006)), w * .8, .0035), (*p, w, .0038), (*(p + V(0, 0, g * l * .7)), w * 1.05, .0032), (*(p + V(0, 0, g * l) + d * .0004), w * .85, .0014)], 7, (-d[1], d[0], 0))))
    return out
def hand(s, h, q):
    P = 'Palm' + q; z = h.k
    for i in range(6): a = (i % 3 - 1) * .015 * z; f = .002 + .014 * (i // 3); s.ball(P, h.w + h.a * a + h.d * f * z + h.p * .002, (.0088 * z, .0085 * z, .0080 * z), .004)
    for i, p in enumerate(h.fingers):
        b = f'Digit{q}{min(i, 2)}'; o = h.w + h.d * .024 * z + h.a * (-(i - 1.5)) * .0145 * z; s.limb(P, [(*o, .0062 * z), (*lerp(o, p[0], .5), .0042 * z), (*p[0], .0068 * z)], .003, n=7)
        for a, e in zip(p, p[1:]): d = unit(e - a); s.limb(b, [(*(a + d * .003), .0062 * z), (*lerp(a, e, .5), .0040 * z), (*(e - d * .003), .0056 * z)], .002, n=7)
        s.limb(b, [(*(p[-1] - unit(p[-1] - p[-2]) * .004), .0050 * z), (*(p[-1] + unit(p[-1] - p[-2]) * .010 * z), .0016)], .003)
    for a, e, b in ((h.thumb[0], h.thumb[1], P), (h.thumb[1], h.thumb[2], 'Thumb' + q), (h.thumb[2], h.thumb[3], 'Thumb' + q)): s.limb(b, [(*a, .0068 * z), (*lerp(a, e, .5), .0046 * z), (*e, .0062 * z)], .003, n=7)
def body():
    s = Sculpt(.006); S = spine(.965, 1.522)
    for i, p in enumerate(S):
        b = 'Hip' if i < 3 else 'Chest' if i < 19 else 'Neck'; u = i / 23; w = .0225 - .0085 * u; t = S[min(i + 1, 23)] - S[max(i - 1, 0)]; t = unit(t); bk = unit(np.cross((1, 0, 0), t)); bk = bk if bk[1] > 0 else -bk; s.limb(b, [(*(p - t * .0090), w, w * .84), (*(p - t * .0045), w * .90, w * .75), (*p, w * .84, w * .70), (*(p + t * .0045), w * .90, w * .75), (*(p + t * .0090), w, w * .84)], .002); L = .040 if 5 < i < 18 else .030; s.limb(b, [(*(p + bk * w * .8), .006, .008), (*(p + bk * (w + L * .6) - t * .012), .0042, .008), (*(p + bk * (w + L) - t * .020), .0056, .007)], .004); s.limb(b, [(*(p + bk * w * .9), .006), (*(p + bk * w * 1.2 + V(.024 if i < 19 else .020, 0, .002)), .0052)], .004, sym=True); s.ball(b, p + bk * w * 1.0 + V(.011, 0, .010), .0065, .004, sym=True)
    # ribs: twelve a side; five are gone from its left
    st = lambda t: V(0, -.052 - .030 * sin(pi * min(1, t * 1.1)) , 1.345 - .165 * t)
    for i in range(12):
        v = S[18 - i] if 18 - i >= 5 else S[5]; u = i / 11; w = [.060, .086, .102, .112, .119, .123, .125, .124, .119, .110, .098, .080][i]; drop = .030 + .055 * u; back = .022
        for sg in (1, -1):
            if sg > 0 and i in (5, 6, 7): cut = .30 + .05 * (i % 2)
            else: cut = 1.
            p = [v + V(.012 * sg, .012, .0), v + V(w * .50 * sg, back + .020, -.006), v + V(w * .93 * sg, -.010, -.020 - drop * .35), v + V(w * sg, -.060, -.030 - drop * .75)]
            if i < 7: e = st(i / 6.5); p += [V(w * .80 * sg, lerp(v[1] - .1, e[1], .6), v[2] - .035 - drop * 1.05), V(w * .42 * sg, e[1] + .002, lerp(v[2] - .035 - drop, e[2], .6)), V(.013 * sg, e[1], e[2])]
            elif i < 10: e = st(1.); p += [V(w * .84 * sg, v[1] - .128, v[2] - .030 - drop * .95), V(w * (.62 + .06 * (i - 7)) * sg, v[1] - .158 + .008 * (i - 7), v[2] - .020 - drop * .85)]
            else: p = p[:3] + [v + V(w * .98 * sg, -.050, -.050)]
            q = curve(np.array([(*a, .0075 if j < 5 else .0065, .0044) for j, a in enumerate(p)]), 24); q = q[:max(5, int(24 * cut))]
            if cut < 1: q[-1, 3:] *= .35
            s.limb('Chest', [tuple(a) for a in q], .003, wide=(0, .2, 1), n=24)
    s.limb('Chest', [(*(st(-.02) + (0, .002, .006)), .024, .008), (*st(.12), .019, .007), (*st(.2), .013, .006), (*st(.6), .017, .006), (*st(.95), .014, .006), (*(st(1.0) + (0, .004, -.022)), .005, .004)], .004)
    a = J('ArmL'); s.limb('Chest', [(*(st(0) + (.016, 0, .008)), .010), (.060, -.052, 1.372, .0068), (.115, -.012, 1.388, .0066), (*(a + (-.008, .008, .036)), .0095, .007)], .004, sym=True, wide=(0, 1, 0))        # collar bones
    sc = [V(.062, .112, 1.378), V(.082, .124, 1.225), V(.142, .066, 1.350)]          # shoulder blades: a thin plate with thick edges, a spine across it, a shallow cup for the arm
    for u in np.linspace(.0, .96, 11): p0, p1 = lerp(sc[0], sc[1], u), lerp(sc[2], sc[1], u); s.limb('Chest', [(*p0, .0115, .0024), (*(lerp(p0, p1, .5) + V(.006, .010, 0) * (1 - u)), .0115, .0018), (*p1, .0115, .0028)], .005, sym=True, wide=sc[0] - sc[1])
    for f, g, w in ((0, 1, .0042), (1, 2, .0055), (0, 2, .0040)): s.limb('Chest', [(*sc[f], w), (*(lerp(sc[f], sc[g], .5) + V(.003, .005, 0)), w * .9), (*sc[g], w)], .006, sym=True)
    s.limb('Chest', [(*(lerp(sc[0], sc[1], .24)), .004, .005), (*(lerp(sc[0], sc[2], .5) + V(.004, .030, -.012)), .005, .009), (*(a + (-.010, .036, .028)), .0085, .0075), (*(a + (.008, .014, .036)), .012, .006), (*(a + (.002, -.006, .037)), .009, .006)], .005, sym=True); s.ball('Chest', a + (-.026, .010, -.004), (.011, .015, .021), .008, sym=True); s.ball('Chest', a + (-.004, .002, -.002), (.0225, .022, .023), .003, sym=True, op=1); s.limb('Chest', [(*(a + (-.034, -.004, .018)), .007), (*(a + (-.022, -.026, .016)), .0058), (*(a + (-.010, -.030, .008)), .0055)], .005, sym=True)
    # arms
    e, w = J('ElbowL'), J('PalmL'); knob(s, 'ArmL', a + (-.004, 0, 0), (.0225, .022, .022)); knob(s, 'ArmL', a + (.014, -.004, -.006), (.014, .016, .018)); shaft(s, 'ArmL', a + (.004, 0, -.012), e + (0, 0, .012), .015, .0098, .013, .010, (.004, .004, 0)); x = unit(np.cross(w - e, (0, 0, 1))); x = x if x[0] > 0 else -x; d = unit(w - e); bk = unit(V(0, 1, .25) - d * (V(0, 1, .25) @ d))
    s.limb('ArmL', [(*(e - x * .026 + V(0, .002, .010)), .0070, .0075), (*(e - x * .017 + V(0, .001, .004)), .0110, .0100), (*(e - x * .009), .0125, .0125), (*(e - x * .001), .0086, .0086), (*(e + x * .008), .0110, .0110), (*(e + x * .016 - bk * .002), .0125, .0125), (*(e + x * .023 + V(0, 0, .007)), .0070, .0085)], .004, sym=True, n=19); s.limb('ArmL', [(*(e + V(0, .004, .048)), .012, .009), (*(e + V(0, .003, .022)), .021, .0065)], .012, sym=True); s.ball('ArmL', e + bk * .012 + V(0, 0, .016), (.008, .006, .008), .004, sym=True, op=1)
    shaft(s, 'ElbowL', e + d * .016 - x * .006 + bk * .008, w - x * .013 - d * .012, .0100, .0066, .0075, .006); s.limb('ElbowL', [(*(e - d * .013 - x * .004 + bk * .012 + V(0, 0, .004)), .0075, .006), (*(e - d * .008 - x * .004 + bk * .0185), .0090, .0075), (*(e + d * .012 - x * .005 + bk * .0155), .0090, .0080), (*(e + d * .034 - x * .007 + bk * .006), .0085, .0085)], .005, sym=True); s.limb('ElbowL', [(*(e + d * .019 - x * .004 + bk * .004), .008), (*(e + d * .0165 - x * .004 - bk * .010), .0055)], .004, sym=True)
    s.limb('ElbowL', [(*(e + d * .0135 + x * .016), .0108, .0105), (*(e + d * .021 + x * .016), .0104, .0100), (*(e + d * .031 + x * .015), .0068, .0068)], .003, sym=True); shaft(s, 'ElbowL', e + d * .029 + x * .015, w + x * .010 - d * .012, .0068, .0072, .0115, .006, tuple(x * .006)); s.ball('ElbowL', e + d * .043 + x * .010 - bk * .003, (.005, .005, .007), .005, sym=True)
    hand(s, HL, 'L'); hand(s, HR, 'R')
    # hips
    P = 'Hip'; s.limb(P, [(0, .060, .975, .034, .020), (0, .080, .935, .029, .015), (0, .090, .895, .018, .010), (0, .078, .865, .008, .007)], .010)
    for z, w_, y in ((1.000, .060, .058), (.982, .076, .050), (.958, .084, .042), (.930, .086, .036)): s.limb(P, [(.030, y + .032, z - .020, .009, .008), (w_, y + .018, z, .011, .006), (w_ + .034, y - .034, z - .004, .010, .006), (w_ + .026, y - .076, z - .030, .008, .007)], .009, sym=True, wide=(0, 0, 1))
    t, n, f = J('ThighL'), J('ShinL'), J('FootL'); s.ball(P, t, (.031, .030, .031), .010, sym=True); s.limb(P, [(*(t + (-.010, -.028, .010)), .011), (.045, -.058, .882, .010), (.010, -.066, .868, .012, .014)], .008, sym=True); s.limb(P, [(*(t + (-.004, .012, -.028)), .011), (.066, .040, .835, .012), (.048, .012, .822, .011), (.026, -.030, .840, .008), (.010, -.060, .860, .008)], .008, sym=True); s.ball(P, t + V(.012, -.004, -.004), .0262, .003, sym=True, op=1)
    knob(s, 'ThighL', t + (.004, 0, 0), .0235); s.limb('ThighL', [(*t, .014), (*(t + (.044, .004, -.036)), .017)], .008, sym=True); knob(s, 'ThighL', t + (.052, .008, -.022), (.016, .019, .024), .010); shaft(s, 'ThighL', t + (.046, .002, -.050), n + (0, 0, .030), .019, .0132, .020, .014, (.010, -.016, 0))
    for q in (1, -1): s.limb('ThighL', [(*(n + (q * .0165, -.016, .021)), .0105, .013), (*(n + (q * .0195, .002, .013)), .0125, .0165), (*(n + (q * .0205, .020, .016)), .0125, .0155), (*(n + (q * .018, .026, .026)), .010, .010)], .006, sym=True); s.ball('ThighL', n + (q * .033, .006, .022), (.006, .011, .010), .008, sym=True)
    s.limb('ThighL', [(*(n + (0, .002, .052)), .0195, .015), (*(n + (0, -.004, .030)), .026, .015)], .012, sym=True); s.limb('ThighL', [(*(n + (0, -.036, .034)), .0045), (*(n + (0, -.030, .010)), .005), (*(n + (0, .006, -.006)), .0062), (*(n + (0, .036, .012)), .0070)], .005, sym=True, op=1)
    s.limb('ShinL', [(*(n + (0, -.034, .034)), .0150, .0060), (*(n + (0, -.0375, .022)), .0185, .0080), (*(n + (0, -.036, .010)), .0140, .0065), (*(n + (0, -.033, .002)), .0070, .0045)], .004, sym=True)
    s.limb('ShinL', [(*(n + (-.030, .004, -.0085)), .0130, .0062), (*(n + (-.016, .005, -.0095)), .0220, .0064), (*(n + (.016, .005, -.0095)), .0220, .0064), (*(n + (.030, .004, -.0085)), .0130, .0062)], .004, sym=True, wide=(0, 1, 0)); s.limb('ShinL', [(*(n + (0, .003, -.014)), .032, .021), (*(n + (-.001, .001, -.034)), .025, .019), (*(n + (-.003, -.003, -.062)), .0155, .0155)], .006, sym=True); s.ball('ShinL', n + (0, .002, .000), (.0035, .010, .0065), .005, sym=True); s.ball('ShinL', n + (.0, -.021, -.036), (.0085, .0065, .012), .008, sym=True)
    shaft(s, 'ShinL', n + (-.003, -.003, -.050), f + (-.005, -.002, .034), .0165, .0118, .0150, .012, (0, -.006, 0)); s.limb('ShinL', [(*(n + (-.002, -.017, -.045)), .006), (*(lerp(n, f, .35) + V(-.003, -.016, 0)), .0045)], .008, sym=True); s.limb('ShinL', [(*(f + (-.005, -.002, .046)), .0150, .0135), (*(f + (-.004, -.001, .029)), .0205, .0175), (*(f + (-.004, -.001, .021)), .0200, .0175)], .006, sym=True); s.limb('ShinL', [(*(f + (-.019, -.004, .030)), .0075, .010), (*(f + (-.0225, -.004, .010)), .0060, .0085), (*(f + (-.0215, -.003, .001)), .0035, .0050)], .005, sym=True)
    s.ball('ShinL', n + (.034, .015, -.030), (.0095, .011, .010), .004, sym=True); shaft(s, 'ShinL', n + (.034, .014, -.038), f + (.0215, .006, .026), .0072, .0054, .0068, .004, (.004, .006, 0)); s.limb('ShinL', [(*(f + (.0215, .006, .030)), .0068, .008), (*(f + (.0235, .006, .008)), .0072, .0105), (*(f + (.0225, .007, -.008)), .0040, .0055)], .004, sym=True)
    # The ankle bone under the shin like a pulley, the heel bone under and behind it, and an arch of small blocks out to the toes: each lies on the next.
    F = 'FootL'; fw = unit((.10, -1, 0)); r = V(-fw[1], fw[0], 0); at = lambda x, y, h: V(f[0], f[1], 0) + r * x + fw * y + V(0, 0, h)
    s.limb(F, [(*at(-.0165, .002, .083), .0165, .0165), (*at(0, .002, .082), .0150, .0150), (*at(.0165, .002, .083), .0165, .0165)], .003, sym=True, wide=(0, 1, 0)); s.box(F, at(0, .002, .072), (.0165, .020, .010), .006, .006, sym=True); s.limb(F, [(*at(-.003, .012, .074), .0130, .0115), (*at(-.007, .030, .064), .0125, .0115), (*at(-.009, .036, .060), .0145, .0130)], .006, sym=True)
    s.limb(F, [(*at(.004, .026, .046), .0125, .0125), (*at(.003, .006, .048), .0160, .0140), (*at(.002, -.016, .046), .0130, .0165), (*at(.002, -.038, .036), .0140, .0205), (*at(.002, -.052, .027), .0150, .0190), (*at(.002, -.058, .021), .0110, .0130)], .005, sym=True); s.limb(F, [(*at(-.006, .004, .054), .010, .006), (*at(-.018, .008, .056), .0085, .0055)], .005, sym=True); s.ball(F, at(.008, -.044, .0085), (.006, .008, .004), .006, sym=True); s.limb(F, [(*at(.024, -.006, .050), .004), (*at(.022, .010, .040), .0055)], .004, sym=True)
    s.limb(F, [(*at(-.020, .044, .052), .0110, .0062), (*at(-.009, .049, .058), .0135, .0065), (*at(.003, .046, .054), .0105, .0060)], .003, sym=True, wide=(0, 0, 1)); s.ball(F, at(-.024, .044, .046), (.0055, .007, .0065), .005, sym=True)
    for x, y, h, q in ((-.018, .064, .042, (.0085, .0115, .0125)), (-.004, .064, .049, (.0062, .0110, .0100)), (.0065, .063, .046, (.0062, .0110, .0095)), (.0185, .050, .034, (.0095, .0180, .0110))): s.box(F, at(x, y, h), q, .004, .0025, axes=(r, fw, V(0, 0, 1)), sym=True)
    global ENDS; ENDS = []
    for i in range(5): x = -.026 + .0125 * i; a0 = at((-.019, -.0045, .0070, .0165, .0250)[i], (.074, .072, .071, .066, .062)[i], (.040, .046, .043, .033, .028)[i]); a1 = at(x * 1.25, .128 - .006 * i, .013); l = (.030, .026, .023, .020, .017)[i]; q = (.0078, .006, .0055, .0052, .005)[i]; s.limb(F, [(*a0, q * 1.12, q * 1.35), (*lerp(a0, a1, .18), q * .9), (*lerp(a0, a1, .55), q * .7), (*a1, q * 1.15)], .003, sym=True, n=7); b0 = a1 + fw * .0035; b1 = b0 + fw * l + V(0, 0, .002); b2 = b1 + fw * l * .75 + V(0, 0, -.005); s.limb('ToeL', [(*b0, q), (*lerp(b0, b1, .5), q * .7), (*b1, q)], .002, sym=True, n=7); s.limb('ToeL', [(*b1, q * .9), (*b2, q * .55)], .002, sym=True)
    skull(s); return s
def sword(o, x, wide, L=.86, mat='steel', b='PalmR'):
    # A knightly longsword, notched and eaten: x along the blade, wide across its flats.
    out = []; y = unit(wide - x * (wide @ x)); z = np.cross(x, y); r = np.random.default_rng(6); n = 40; rows = []
    for i in range(n):
        u = i / (n - 1); d = .070 + (L - .070) * u; w = .0235 * (1 - .32 * u) * (1 if u < .90 else max(.03, (1 - u) / .10) ** .75); t = .0040 * (1 - .35 * u); nl, nr = (max(0, r.normal(0, .0016)) + (.008 if i in (17, 26) else 0) for _ in range(2)); c = o + x * d; g = .0011 if u < .62 else 0; rows.append([c + y * (w - nl), c + y * w * .55 + z * t * .75, c + y * w * .22 + z * (t - g), c + z * (t - g * 1.8), c - y * w * .22 + z * (t - g), c - y * w * .55 + z * t * .75, c - y * (w - nr), c - y * w * .55 - z * t * .75, c - y * w * .22 - z * (t - g), c - z * (t - g * 1.8), c + y * w * .22 - z * (t - g), c + y * w * .55 - z * t * .75])
    P = np.array(rows); R_, c_ = P.shape[:2]; i = np.arange(R_ - 1)[:, None] * c_; j = np.arange(c_)[None]; j1 = (j + 1) % c_; f = np.concatenate([np.stack([i + j, i + j1, i + c_ + j1], -1).reshape(-1, 3), np.stack([i + j, i + c_ + j1, i + c_ + j], -1).reshape(-1, 3), [[0, k + 1, k] for k in range(1, c_ - 1)], [[(R_ - 1) * c_, (R_ - 1) * c_ + k, (R_ - 1) * c_ + k + 1] for k in range(1, c_ - 1)]])
    out.append(('blade', (P.reshape(-1, 3), f), mat)); out.append(('guard', joined(swept([(*(o + x * .066 - y * .092 - x * .006), .0050, .0062), (*(o + x * .062 - y * .080), .0062, .0068), (*(o + x * .058 - y * .03), .0066, .0072), (*(o + x * .058 + y * .03), .0066, .0072), (*(o + x * .062 + y * .080), .0062, .0068), (*(o + x * .066 + y * .092 - x * .006), .0050, .0062)], 8, x, 15), swept([(*(o + x * .048), .013, .009), (*(o + x * .072), .014, .009)], 8, y)), mat)); out.append(('hilt', swept([(*(o - x * .080), .0105, .0092), (*(o - x * .03), .0135, .0115), (*(o + x * .02), .0130, .0110), (*(o + x * .052), .0115, .0100)], 10, y, 9), 'leather')); out.append(('wire', swept([(*(o + x * (-.072 + .118 * t) + (y * cos(t * 60) * .0136 + z * sin(t * 60) * .0118)), .0014) for t in np.linspace(0, 1, 80)], 4, x), 'brass')); out.append(('pommel', lathe([(0, -.020), (.010, -.018), (.0185, -.010), (.0205, 0), (.0185, .010), (.010, .018), (0, .020)], o - x * .098, z, 16), mat)); return [Piece(n_, *m, MAT[k], b, dense=1.1) for n_, m, k in out]
def gear(bd):
    out = []; add = lambda n, m, mat, b, **k: out.append(Piece(n, *m, MAT[mat], b, **k)); from scavenger import _hang
    belly = Sculpt(.03).ball('Hip', (0, .02, .965), (.112, .082, .05), .02).ball('Hip', (0, .03, .93), (.118, .085, .05), .03); rr = [(.20 * sin(a), .02 - .16 * cos(a), .958 - .020 * sin(a + .5)) for a in np.linspace(0, 2 * pi, 17)]; m, p, d, t = strap(belly, rr, .019, .0045, .004, 52, True); add('belt', m, 'leather', 'Hip'); add('buckle', buckle(p[1], d[1], t[1], .025, .021), 'brass', 'Hip'); m, *_ = strap(belly, [p[2] - V(0, 0, .0), p[2] + d[2] * .012 - V(0, 0, .05), p[2] + d[2] * .010 - V(.004, 0, .12), p[2] - V(.010, 0, .19)], .013, .0035, .0, 16); add('beltend', m, 'leather', 'ClothF')
    add('ragF', draped(belly, [(-.074, -.094, .957), (0, -.112, .952), (.066, -.098, .957)], (0, -.03, -1), .15, .48, rows=14, cols=9, thick=.0035, ragged=.5, seed=5, folds=2.6, deep=.010), 'shroud', _hang('ClothF', .95, .78)); add('ragB', draped(belly, [(.090, .085, .960), (0, .118, .955), (-.090, .085, .960)], (0, .06, -1), .2, .57, rows=14, cols=11, thick=.0035, ragged=.5, seed=2, folds=3, deep=.011, out=(0, 1, 0)), 'shroud', _hang('ClothB', .95, .78)); add('ragS', draped(belly, [(.108, .05, .960), (.118, .0, .957), (.100, -.045, .958)], (.12, 0, -1), .1, .32, rows=10, cols=7, thick=.0035, ragged=.5, seed=7, folds=2, deep=.007, out=(1, 0, 0)), 'shroud', _hang('ThighL', .96, .75, 'Hip'))
    # what is left of the shroud, over its shoulders and down its back; a strap across the ribs
    c = Sculpt(.04).ball('Chest', (0, .035, 1.30), (.140, .105, .110), .03).limb('Chest', [(-.235, .035, 1.18, .040), (-.205, .030, 1.34, .042), (-.12, .035, 1.395, .042), (0, .040, 1.405, .050), (.12, .035, 1.395, .042), (.205, .030, 1.34, .042), (.235, .035, 1.18, .040)], .05); r = Sculpt(.01).limb('Chest', [(-.24, .03, 1.375, .11, .13), (0, .03, 1.36, .10, .16), (.24, .03, 1.375, .11, .13)], .02, wide=(0, 0, 1))
    for i in range(22): a = i * 2 * pi / 22; r.limb(None, [(.30 * sin(a), .03 - .2 * cos(a), 1.21, .030), (.26 * sin(a), .03 - .17 * cos(a), 1.265 + .035 * sin(i * 2.7) + .02 * sin(i * 5.1), .006)], .004, op=1)
    r.ball(None, (0, -.05, 1.43), (.075, .10, .07), .02, op=1)
    for x, y, z, q in ((.16, -.06, 1.35, .035), (-.10, -.11, 1.33, .030), (.05, -.11, 1.33, .026), (-.20, .11, 1.33, .032), (.10, .13, 1.32, .028), (-.05, .15, 1.31, .024), (-.23, .0, 1.35, .024)): r.ball(None, (x, y, z), q, .006, op=1)
    g = plate(c, r, .004, .0045, .0035, 0, extra=lambda P, b_, r_: .008 * fbm(P * (30, 30, 9), 3, 4) + .005 * np.sin(np.arctan2(P[:, 0], P[:, 1] - .03) * 17)); out.append(Piece.of('cowl', g, MAT['shroud'], 2200, 'Chest')); add('train', draped(c, [(.118, .150, 1.375), (.02, .186, 1.365), (-.128, .150, 1.375)], (0, .05, -1), .1, .52, .0095, 0., 0, .0055, rows=14, cols=11, thick=.0035, ragged=.55, seed=11, folds=3, deep=.012, out=(0, 1, 0)), 'shroud', _hang('Shroud', 1.36, 1.20, 'Chest'))
    # an iron band, once a helm's; and shackle stubs on its left arm
    c0 = J('Head') + V(0, -.018, .095); rg = [(sin(a) * .0735, .010 + -cos(a) * .096, .030 + .010 * cos(a)) for a in np.linspace(0, 2 * pi, 37)[:-1]]; add('circlet', joined(swept([(*(c0 + V(*q)), .0105 + .003 * (i % 9 == 0), .0022) for i, q in enumerate(rg)], 6, (0, 0, 1), closed=True), *[fang(c0 + V(*rg[i]) + V(0, 0, .008), V(rg[i][0] * .6, rg[i][1] * .6, .16), l, .0075, sides=5, flat=.4) for i, l in ((0, .030), (6, .020), (12, .024), (24, .022), (30, .012))]), 'steel', 'Head')
    e, w = J('ElbowL'), J('PalmL'); d = unit(w - e); q = lerp(e, w, .80); add('shackle', lathe([(.026, -.013), (.030, -.013), (.031, -.009), (.031, .009), (.030, .013), (.026, .013), (.026, -.013)], q, d, 22), 'steel', 'ElbowL'); x = unit(np.cross(d, (0, 1, 0)))
    for i in range(3): p0 = q + V(.030, .010, -.012 - .024 * i); add('link', swept([(*(p0 + (V(1, 0, 0) if i % 2 else V(0, 1, 0)) * .0075 * cos(a) + V(0, 0, -.015 * sin(a))), .0026) for a in np.linspace(0, 2 * pi, 11)[:-1]], 5, (0, 1, 0) if i % 2 else (1, 0, 0), closed=True), 'steel', 'ElbowL')
    return out + sword(HR.hold, HAFT, HR.d)
EYES = [J('Head') + V(s * .029, -.080, .066) for s in (1, -1)]
def moss(m, o):
    P = m['P']; q = np.clip(smooth(m['N'][:, 2], .1, .8) * smooth(fbm(P * 13, 4, 11), .02, .35), 0, 1) * .75; o['col'] = mix(o['col'], mix(srgb('3f4a2a'), srgb('1d2414'), np.clip(.5 + fbm(P * 90, 3, 2), 0, 1)), q); o['H'] = o['H'] + .0008 * q; e = np.minimum(np.linalg.norm(P - EYES[0], axis=1), np.linalg.norm(P - EYES[1], axis=1)); g = smooth(e, .019, .004); o['glow'] = srgb('6fd0ff')[None] * (g * .16)[:, None]; o['col'] = mix(o['col'], srgb('0c0f12'), smooth(e, .034, .014) * .93)
def _bone():
    f = mats.bone('97896c', '382c1e', 1.25)
    def g(m): o = f(m); o.setdefault('glow', np.zeros_like(m['P'])); moss(m, o); return o
    return g
MAT = dict(bone=_bone(), sinew=mats.leather('5a4028', '24170e', '8a6a44'), tooth=mats.bone('b8a676', '4a3518'), steel=mats.metal('76736d', .95, .18, stain='5e3118'), leather=mats.leather('33251a', '130c07', '6d543b'), brass=mats.metal('8a6f3a', .35, .4, '2c2010', '3b4a2e'), shroud=mats.cloth('5a5443', '221e16', '8b846c', 700, .95), light=mats.plain('9fe4ff', .3, 0, '8fdcff', 2.4))
def sinew():
    # What still holds it together: dried cord down the spine, over the joints, along the sole.
    s = Sculpt(.004); S = spine(.965, 1.522); c = J('Head') + V(0, -.018, .095)
    for lo, hi, b in ((0, 4, 'Hip'), (3, 20, 'Chest'), (19, 24, 'Neck')): s.limb(b, [(*(p + V(0, .0, 0)), .0165 - .006 * (lo + i) / 23, .0125 - .004 * (lo + i) / 23) for i, p in enumerate(S[lo:hi])], .003)
    for q in (1, -1): s.limb('Neck', [(*(S[21] + V(.008 * q, .010, 0)), .0035), (*(c + (.012 * q, .024, -.068)), .0045)], .003)
    s.limb('Head', [(*(c + (0, .010, -.066)), .010), (*(S[23] + V(0, 0, .002)), .010)], .004)
    a, e, w, n, f, t = J('ArmL'), J('ElbowL'), J('PalmL'), J('ShinL'), J('FootL'), J('ThighL'); d = unit(w - e); x = unit(np.cross(w - e, (0, 0, 1))); x = x if x[0] > 0 else -x; bk = unit(V(0, 1, .25) - d * (V(0, 1, .25) @ d))
    for y, z in ((-.018, .010), (.004, .023), (.021, .006)): s.limb('ArmL', [(*(a + (-.027, y * .8, z)), .0050, .0026), (*(a + (.004, y * 1.25, z * 1.15)), .0050, .0026), (*(a + (.016, y * .8, z - .018)), .0045, .0024)], .003, sym=True)
    for q in (1, -1): s.limb('ElbowL', [(*(e + x * q * .024 + V(0, 0, .010)), .0040, .0024), (*(e + x * q * .021 + d * .004), .0040, .0024), (*(e + x * q * .013 + d * .030), .0036, .0024)], .003, sym=True); s.limb('ShinL', [(*(n + (q * .035, .004, .024)), .0055, .0024), (*(n + (q * .0345, .003, .002)), .0050, .0024), (*(n + (q * .028, .001, -.030)), .0048, .0024)], .003, sym=True, wide=(0, 1, 0))
    s.limb('ShinL', [(*(n + (0, -.034, .044)), .0085, .0028), (*(n + (0, -.0395, .024)), .0085, .0095), (*(n + (0, -.034, .000)), .0065, .0034), (*(n + (0, -.0265, -.034)), .0060, .0032)], .003, sym=True); s.limb('ThighL', [(*(n + (0, .012, .026)), .009), (*(n + (0, .008, -.008)), .010)], .004, sym=True); s.limb('ElbowL', [(*(e - x * .004), .0085), (*(e + d * .022), .007)], .004, sym=True)
    fw = unit((.10, -1, 0)); r = V(-fw[1], fw[0], 0); at = lambda x, y, h: V(f[0], f[1], 0) + r * x + fw * y + V(0, 0, h)
    s.limb('FootL', [(*at(-.021, .002, .088), .0055, .0026), (*at(-.021, .004, .062), .0050, .0026)], .003, sym=True, wide=(0, 1, 0)); s.limb('FootL', [(*at(.023, .0, .080), .0045, .0024), (*at(.017, .006, .052), .0045, .0024)], .003, sym=True, wide=(0, 1, 0)); s.limb('FootL', [(*at(.0, .012, .074), .010, .009), (*at(-.001, .046, .052), .013, .0065), (*at(-.001, .066, .042), .017, .0055), (*at(.001, .080, .035), .019, .0045)], .004, sym=True); s.limb('FootL', [(*at(.002, -.030, .020), .008, .003), (*at(0, .040, .026), .012, .0028), (*at(0, .100, .015), .017, .0026)], .003, sym=True)
    s.limb('ToeL', [(*at(-.022, .116, .012), .0075, .0032), (*at(.022, .100, .011), .0065, .0030)], .004, sym=True, wide=(0, 1, 0)); s.limb('Hip', [(*(t + (-.02, -.006, .016)), .010), (*(t + (.010, -.004, .004)), .015)], .005, sym=True)
    return s
def build(size=2048, fine=.0028, layout=True):
    bd = body(); jw = jaw(); ps = [Piece.of('bones', bd.field(fine), MAT['bone'], 34000, bd, least=.0004), (lambda q: Piece.of('sinew', q.field(.0024), MAT['sinew'], 5200, q, least=.0001))(sinew()), Piece.of('jaw', jw.field(.0022), MAT['bone'], 1300, 'Jaw'), Piece('light', *joined(*[orb(e + V(0, .026, 0), (0, -1, 0), .0048, 8, 6) for e in EYES]), MAT['light'], 'Head')] + [Piece('tooth', *m, MAT['tooth'], b) for b, m in teeth()] + gear(bd); return Beast(NAME, B, ps, size, bd, .004, 0) if layout else ps
from biped import *
STRIKES = dict(
    Swing=dict(socket='Tip', damage=9, reach=1.75, time=(.48, .22, .42), cooldown=.8, advance=.15, radius=.18, weight=1.3, stagger=.35, push=.6, clash=1.2),
    Reverse=dict(socket='Tip', damage=9, reach=1.75, time=(.40, .23, .41), cooldown=.8, advance=.12, radius=.18, weight=1.1, stagger=.35, push=.6, clash=1.2),
    Overhead=dict(socket='Tip', damage=16, reach=1.7, time=(.93, .10, .55), cooldown=1.8, advance=.2, radius=.2, weight=.8, stagger=1., push=1., clash=1.4),
    Thrust=dict(socket='Tip', damage=12, reach=2.05, time=(.52, .14, .46), cooldown=1.6, advance=.35, radius=.15, weight=1., stagger=.4, push=.8, clash=.9),
    Reap=dict(socket='Tip', damage=10, reach=1.75, time=(.60, .24, .52), cooldown=3., advance=.1, radius=.2, weight=.6, stagger=.8, push=.4, clash=1., note='a low cut at the legs'),
    Lurch=dict(socket='Tip', damage=15, minimum=2.0, reach=3.4, time=(.66, .18, .66), cooldown=5., advance=1.7, radius=.24, weight=.8, stagger=1., push=1.1, blockable=False, armor=10, note='throws itself, all its weight behind the blade'),
    Whirl=dict(socket='Tip', damage=10, reach=1.75, time=(.38, .36, .50), cooldown=2., radius=.2, weight=1., stagger=.5, push=.8, clash=1., flank=True))
def rig():
    sp = [('ClothF', (0, -.10, .60), 120, 7, 0, .75), ('ClothB', (0, .16, .58), 110, 7, 0, .75), ('Shroud', (0, .16, 1.05), 110, 7, 0, .7), ('Jaw', J('Jaw') + V(0, -.07, -.08), 420, 11, .02, .5)]
    b = Biped(B, STRIKES, 3.1, 1.15, .045, 5, 1.5, springs=sp, haft=dict(R=(HR.hold, HAFT)), arms=1.12, legs=1.65, dip=-2, dead={'Body': tuple(V(.05, -.14, -.425) * 1.15), 'Hip': (78, 6, 10)}, idle={'Neck': (4, 0, 0), 'Head': (-2, 0, 7), 'HandR.turn': (52, 0, 0)}).common(); b.swing(); b.reverse(); b.overhead(); b.thrust(); b.swing('Reap', .9, .9); b.leap('Lurch', .22); b.whirl(); return b.R
STAGE = dict(eye=(-2.2, -3, 1.4), at=(0, -.05, .88), wide=2.7)
SHOTS = [((-2.2, -3, 1.6), (0, -.02, .86), 2.05), ((-4, -.01, 1.0), (0, 0, .86), 2.05), ((0, -4, 1.0), (0, 0, .86), 2.05), ((-1.3, -3, 1.7), (0, -.05, 1.50), .55), ((2.2, 3, 1.8), (0, 0, .86), 2.05), ((2.6, -2.2, 1.4), (.02, -.05, 1.15), .85)]
