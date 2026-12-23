# The Deepcrawler: a cave centipede three metres long that has hung from one ceiling for so many years that the ceiling has grown onto it. Seven
# plates crusted in dripstone, so that overhead it is only more roof; ten spiked legs, four teal eyes, and a pair of hooks under the head to carry things off with.
import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'forge'))
from parts import *
import mats
from walker import *
NAME = 'Deepcrawler'; B = {}
def bone(k, at, up=None): B[k] = (V(*at), up)
J = lambda k: B[k][0]
M = lambda sg: V(sg, 1, 1)
HIP = [V(.17, -.93, .40), V(.19, -.53, .40), V(.20, -.09, .40), V(.19, .36, .40), V(.16, .80, .40)]
KNEE = [V(.55, -1.13, .72), V(.60, -.62, .74), V(.61, -.07, .74), V(.58, .50, .73), V(.52, 1.02, .71)]
TIP = [V(.84, -1.47, 0), V(.96, -.76, 0), V(1.00, -.04, 0), V(.95, .68, 0), V(.82, 1.36, 0)]
def tars(i): a, b = KNEE[i], TIP[i]; o = unit((b - a) * (1, 1, 0)); return lerp(a, b, .52) + o * .06 + V(0, 0, .05)
bone('Rig', (0, 0, 0)); bone('Croup', (0, .12, .42), 'Rig'); bone('Spine', (0, -.32, .42), 'Croup'); bone('Withers', (0, -.78, .42), 'Spine'); bone('Skull', (0, -1.12, .42), 'Withers'); bone('MawTip', (0, -1.59, .34), 'Skull'); bone('Tail', (0, .20, .42), 'Croup'); bone('Tail2', (0, .58, .42), 'Tail'); bone('Tail3', (0, 1.00, .42), 'Tail2'); bone('TailTip', (0, 1.40, .40), 'Tail3')
OWN = ('Withers', 'Spine', 'Croup', 'Tail', 'Tail2')
FEEL = [V(.042, -1.385, .495), V(.27, -1.68, .68), V(.46, -1.86, .80), V(.66, -1.95, .80), V(.86, -1.97, .70)]; HOOK = [V(.075, 1.32, .40), V(.24, 1.56, .47), V(.31, 1.86, .33), V(.26, 2.08, .10)]
for q, sg in (('L', 1), ('R', -1)):
    bone('Jaw' + q, V(.120, -1.20, .355) * M(sg), 'Skull'); [bone(f'Feel{i}{q}', FEEL[i] * M(sg), 'Skull' if i == 0 else f'Feel{i - 1}{q}') for i in range(4)]; [bone(f'Hook{i}{q}', HOOK[i] * M(sg), 'Tail3' if i == 0 else f'Hook{i - 1}{q}') for i in range(3)]
    for i in range(5): bone(f'Leg{i}{q}', HIP[i] * M(sg), OWN[i]); bone(f'Shin{i}{q}', KNEE[i] * M(sg), f'Leg{i}{q}'); bone(f'Tars{i}{q}', tars(i) * M(sg), f'Shin{i}{q}'); bone(f'Foot{i}{q}', TIP[i] * M(sg), f'Tars{i}{q}')
SEG = [('Withers', -1.105, -.735, .250, .135), ('Spine', -.790, -.315, .290, .152), ('Croup', -.365, .155, .312, .165), ('Tail', .100, .590, .300, .158), ('Tail2', .535, 1.010, .258, .138), ('Tail3', .950, 1.345, .195, .106)]   # bone, from, to, half width, half height
def half(y): return np.interp(y, [-1.3, -.9, -.5, -.1, .35, .8, 1.15, 1.42], [.14, .185, .21, .22, .215, .185, .145, .085])
def flesh():
    # Under the plates: soft, pale, ringed, a bulge to every pair of legs.
    s = Sculpt(.02)
    for b, y0, y1, w, h in SEG:
        c = (y0 + y1) / 2; L = (y1 - y0) / 2; s.limb(b, [(0, y0 + .01, .415, half(y0) * .86, .092), (0, c - L * .3, .410, half(c) * 1.02, .118), (0, c + L * .3, .410, half(c) * 1.02, .118), (0, y1 - .01, .415, half(y1) * .86, .092)], .02, n=9)
        for x in (.45, .0): s.ball(b, (half(c) * x, c, .315), (.085, L * .74, .030), .02, sym=x > 0)
        for t in (-.55, .0, .55): s.line([(half(c) * 1.05, c + L * t, .47), (half(c) * 1.1, c + L * t + .015, .40), (half(c) * .6, c + L * t, .29)], .010, .006)
        s.line([(half(y1), y1, .5), (half(y1) * 1.1, y1, .40), (half(y1) * .5, y1, .30), (0, y1, .29)], .013, .014)
    for i in range(5):
        h, o = HIP[i], unit((KNEE[i] - HIP[i]) * (1, 1, 0)); s.limb(OWN[i], [(*(h - o * .06), .075, .070), (*(h + o * .015), .070, .062)], .03, sym=True); s.limb(f'Leg{i}L', [(*(h + o * .005), .056), (*(h + o * .045 + V(0, 0, .01)), .054), (*(h + o * .085 + V(0, 0, .03)), .044)], .012, sym=True)
    return s
def limbs_():
    s = Sculpt(.01)
    for i in range(5):
        h, k, t, f = HIP[i], KNEE[i], tars(i), TIP[i]; o = unit((k - h) * (1, 1, 0)); u = V(0, 0, 1); a = h + o * .10 + u * .045; w = (1.12, 1., 1., 1., 1.04)[i]; b = f'Leg{i}L'; side = np.cross(o, u)
        s.limb(b, [(*(h + o * .055 + u * .02), .036 * w), (*a, .048 * w, .052 * w), (*(lerp(a, k, .40) + u * .018), .056 * w, .066 * w), (*(lerp(a, k, .80) + u * .012), .043 * w, .050 * w), (*(k - unit(k - a) * .035), .030 * w)], .010, sym=True, n=15, wide=side); s.muscle(b, lerp(a, k, .10) - u * .035, lerp(a, k, .92) - u * .02, .030 * w, .034 * w, k=.014, wide=side)
        d = unit(t - k); c_ = unit(k - a); q_ = unit(c_ - d); s.limb(b, [(*(k - c_ * .075), .034 * w, .040 * w), (*(k - c_ * .035 + q_ * .008), .0345 * w, .0405 * w), (*(k + q_ * .013), .0325 * w, .038 * w), (*(k + d * .045 + q_ * .008), .0315 * w, .037 * w), (*(k + d * .080), .029 * w, .033 * w)], .012, sym=True, n=15, wide=side); [s.line([k - c_ * .06 + side * g * .05 * w + q_ * .012, k + side * g * .05 * w - q_ * .012, k + d * .055 + side * g * .05 * w + q_ * .010], .007, .006) for g in (1, -1)]; s.line([k - c_ * .058 + side * x * .05 * w + q_ * (.05 - .03 * abs(x)) for x in (-1, -.5, 0, .5, 1)], .006, .005); s.limb(f'Shin{i}L', [(*(k + d * .040), .028 * w), (*(k + d * .10), .043 * w, .047 * w), (*lerp(k, t, .55), .037 * w, .041 * w), (*(t - d * .022), .026 * w)], .006, sym=True, n=13, wide=side)
        e = unit(f - t); s.ball(f'Tars{i}L', t, .0265 * w, .010, sym=True); s.limb(f'Tars{i}L', [(*(t + e * .010), .025 * w), (*(t + e * .055), .031 * w), (*lerp(t, f, .48), .0225 * w), (*lerp(t, f, .54), .0188 * w), (*lerp(t, f, .60), .0198 * w), (*lerp(t, f, .78), .0150 * w), (*(f + (0, 0, .055)), .0095 * w)], .005, sym=True, n=20)
        for z_ in (-.6, .6): s.line([lerp(a, k, x) + u * (.062 - .02 * abs(x - .4)) + side * .040 * z_ for x in (.05, .35, .65, .92)], .011, .007); s.line([lerp(k, t, x) + o * .045 + side * .026 * z_ for x in (.12, .4, .7, .95)], .008, .005)
        s.line([lerp(a, k, x) + side * .06 for x in (.05, .5, .95)], .012, .006); s.line([lerp(a, k, x) - side * .06 for x in (.05, .5, .95)], .012, .006)
        for x in (.24, .52, .78): p = lerp(a, k, x); s.line([p + side * .06 - u * .03, p + side * .045 + u * .05, p + u * .075, p - side * .045 + u * .05, p - side * .06 - u * .03], .007, .0055)
        for j in (.22, .5, .78): p = lerp(k, t, j); s.line([p + side * .05 + u * .02, p + o * .06 + u * .05, p - side * .05 + u * .02], .006, .004)
    # The hindmost pair never touch the ground: thick, spined, meeting like tongs.
    for i in range(3): a, b = HOOK[i], HOOK[i + 1]; d = unit(b - a); r = (.052, .043, .030)[i]; s.limb(f'Hook{i}L', [(*(a + d * .012), r * .80), (*lerp(a, b, .18), r * 1.05), (*lerp(a, b, .55), r), (*(b - d * .020), r * (.66 if i < 2 else .22))], .006, sym=True, n=11); s.ball(f'Hook{i}L', a, r * .74, .008, sym=True)
    return s
def head():
    s = Sculpt(.02); s.ball('Skull', (0, -1.215, .432), (.200, .205, .088), .03); s.limb('Skull', [(0, -1.09, .43, .150, .085), (0, -1.24, .44, .185, .082), (0, -1.375, .430, .120, .060)], .03, wide=(1, 0, 0), n=7); s.ball('Skull', (.110, -1.22, .485), (.090, .130, .045), .03, sym=True)
    s.line([(0, -1.10, .54), (0, -1.24, .54), (0, -1.38, .50)], .013, .012, sym=False); s.line([(.03, -1.14, .53), (.10, -1.17, .54), (.18, -1.20, .49)], .010, .007); s.line([(.015, -1.30, .52), (.055, -1.345, .51), (.07, -1.40, .47)], .010, .008)
    for x, y, z, r in EYES: s.limb('Skull', [(*(V(x, y, z) + V(-r * .9, -r * .5, r * .9)), r * .34), (*(V(x, y, z) + V(r * .1, -r * .1, r * 1.25)), r * .44), (*(V(x, y, z) + V(r * .9, r * .4, r * .8)), r * .36)], .008, sym=True); s.ball(None, (x, y, z), r * 1.04, .005, op=1, sym=True)
    s.ball('Skull', (.040, -1.385, .488), (.030, .026, .026), .012, sym=True); s.limb('Skull', [(.15, -1.13, .375, .070, .050), (.10, -1.24, .350, .075, .040), (0, -1.33, .345, .070, .034)], .025, sym=True)
    # Under it: two small jaws that work sideways, feelers to steady the meat, and the hooks' great shoulders.
    s.limb('Skull', [(.085, -1.325, .355, .036, .030), (.058, -1.400, .345, .030, .025), (.012, -1.440, .340, .014, .012)], .008, sym=True, n=9); s.limb('Skull', [(.055, -1.34, .322, .020), (.075, -1.43, .300, .019), (.040, -1.505, .285, .015), (.022, -1.53, .272, .009)], .006, sym=True, n=11); s.ball(None, (0, -1.43, .33), (.016, .05, .05), .01, op=1)
    a, b, c = V(.130, -1.17, .345), V(.225, -1.315, .335), V(.215, -1.43, .335); s.limb('JawL', [(*a, .072, .060), (*lerp(a, b, .55), .088, .066), (*b, .072, .054), (*c, .046, .038)], .012, sym=True, n=13); s.line([lerp(a, b, .3) + V(.02, .0, .07), lerp(a, b, .8) + V(.05, -.02, .055)], .012, .006); s.line([b + V(-.07, .02, .02), b + V(0, -.02, .062), b + V(.07, .0, .02)], .010, .009); s.ball('JawL', (.080, -1.300, .325), (.040, .045, .030), .015, sym=True); return s
EYES = ((.100, -1.366, .476, .0365), (.176, -1.278, .478, .0285))
def back(i, bd, fine):
    # One plate: horn below, dripstone on top. Its rear lip lies over the next; its sides run out in spurs; stubs of stone hang off it where the water ran.
    b, y0, y1, w, h = SEG[i]; c = (y0 + y1) / 2; L = (y1 - y0) / 2; s = Sculpt(.02).limb(b, [(0, y0 + .02, .430, w * .84, h * .86), (0, c, .435, w * 1.0, h), (0, y1 - .01, .440, w * .97, h * 1.02)], .02, n=9); s.limb(b, [(w * .86, y0 + .05, .470, .060, .020), (w * 1.02, c - .02, .478, .092, .020), (w * 1.06, y1 - .02, .496, .090, .017)], .05, sym=True, n=7); [s.limb(b, [(w * .92, c + L * t - .02, .474, .060, .026), (w * (1.24 if t < .6 else 1.12), c + L * t + .02, .472, .030, .018)], .022, sym=True, n=2, wide=(0, 1, 0)) for t in (-.42, .17, .70)]; s.limb(b, [(0, y0 + .05, .44 + h * .80, .05, .05), (0, c, .44 + h * .96, .06, .055), (0, y1, .44 + h * 1.12, .05, .045)], .05, n=7)
    rg = Sculpt(.02).box(b, (0, c, .62), (w * 1.38, L, .185), .035); rg.under((0, y1 - .10, .5), (0, .92, -.38), .02, 2); rg.under((w * 1.2, y0 + .06, .5), (.62, -.78, 0), .03, 2, sym=True)
    for t, z in ((-.45, .0), (.05, -.012), (.62, -.02)): y = c + L * t; rg.ball(None, (w * 1.36, y + .080, .48), (.075, .045, .10), .02, op=1, sym=True)
    r = np.random.default_rng(i + 3)
    def crust(P, d, e):
        # Worn smooth where it slides under the next and over most of its breadth; stone heaped along the middle; a raised, chipped rim all the way round.
        y = (P[:, 1] - y0) / (y1 - y0); x = np.abs(P[:, 0]) / w; q = cells(P * 13 + fbm(P * 9, 2, i)[:, None] * .5, i + 4)[0]; lump = smooth(q, .62, .10); mid = smooth(x, .46, .12) * smooth(y, .12, .35); rim_ = smooth(np.abs(e + .021), .015, .005); out_ = smooth(x, .75, 1.05); return .012 * smooth(y, .62, 1.0) + .022 * mid * lump * smooth(fbm(P * 5.5, 3, i + 9), -.35, .10) + .012 * smooth(x, .17, .05) + .0075 * rim_ * (.75 + .6 * fbm(P * 14, 2, i + 2)) + (.0016 + .0045 * mid + .0035 * out_) * fbm(P * 26, 4, i) + .012 * smooth(abs(x - .55 - .06 * np.sin(y * 5)), .11, .02) * smooth(y, .05, .4) - .0045 * smooth(abs(np.modf(y * 5 + 2)[0] - .5), .12, .0) * smooth(x, .5, .7)
    g = plate(s, rg, -.004, .016, fine, .006, .016, crust); out = [Piece.of(f'plate{i}', g, MAT['crust'], 2500, b, dense=1.1)]; top = Sculpt(.02); top.P, top.G, top.B = list(s.P), list(s.G), list(s.B); n = (4, 6, 7, 7, 5, 3)[i]; st = []
    for j in range(n):
        x = (0 if j == 0 else r.uniform(-.62, .62) * w); y = c + L * (.30 if j == 0 else r.uniform(-.55, .70)); p, m = top.on([(x, y, .75)], 9); l = (.205 if j == 0 else r.uniform(.06, .150)) * (.70, 1., 1.20, 1.1, .85, .6)[i]; R = .026 + l * .155; d = unit(m[0] + V(0, .42, 0) + V(*r.normal(0, .12, 3))); u = np.linspace(0, 1, 9); st.append(swept([(*(p[0] - m[0] * .012 + d * l * a + V(0, .10 * l * a * a, 0)), R * (1 - a) ** .85 * (1 + .10 * sin(a * 23 + j)) + .0035) for a in u], 8, (1, 0, 0)))
    out.append(Piece('stub', *joined(*st), MAT['drip'], b))
    for sg in (1, -1):
        for t, l in ((-.42, .075), (.17, .10), (.70, .125)):
            y = c + L * t; p = V(sg * w * (1.04 if t < .6 else .98), y - .02, .478); d = unit(V(sg * 1, .55 + .5 * (t > .6), -.10)); p = p - d * (.022 if t < .6 else .050); L_ = l + w * .20 + .02; out.append(Piece('spur', *swept([(*(p + d * L_ * a + V(0, .22 * L_ * a * a, -.05 * L_ * a * a)), .034 * (1 - a) ** .8 * (1 + .06 * sin(a * 30)) + .0006, .019 * (1 - a) ** .8 + .0005) for a in np.linspace(0, 1, 9)], 8, unit(np.cross(d, (0, 0, 1)))), MAT['horn'], b))
    return out
def fittings():
    out = []
    for q, sg in (('L', 1), ('R', -1)):
        m = M(sg); P = lambda pts: [(*(V(*p[:3]) * m), *p[3:]) for p in pts]
        out.append(Piece('hook', *swept(P([(.216, -1.405, .335, .040, .036), (.222, -1.470, .334, .040, .036), (.205, -1.545, .332, .033, .030), (.160, -1.610, .330, .024, .022), (.098, -1.645, .328, .014, .013), (.040, -1.648, .326, .0015, .0015)]), 12, (0, 0, 1), 20), MAT['fang'], 'Jaw' + q, dense=1.4))
        for a, l in (((.190, -1.465, .334), .040), ((.176, -1.525, .333), .032)): out.append(Piece('barb', *fang(V(*a) * m, V(-1, -.35, 0) * m, l, .011, sides=6), MAT['fang'], 'Jaw' + q))
        for a, d, l in (((.022, -1.432, .342), (-.5, -1, -.1), .040), ((.040, -1.425, .338), (-.4, -1, -.3), .030)): out.append(Piece('tooth', *fang(V(*a) * m, V(*d) * m, l, .0095, sides=6), MAT['fang'], 'Skull'))
        for x, y, z, r in EYES: out.append(Piece('eye', *orb(V(x, y, z) * m, unit(V(x * 3.2, -.42, .22) * m), r, 16, 10), MAT['eye'], 'Skull', dense=1.6))
        # Feelers: beads on a string, each a little thinner than the last.
        c = curve([V(*p) for p in FEEL], 39); c = np.asarray(c); o = [[] for _ in range(4)]; n = len(c) - 1; js = [0] + [int(np.argmin(np.linalg.norm(c - FEEL[j], axis=1))) for j in (1, 2, 3)]
        for i in range(n): a, b = c[i], c[i + 1]; r = .0185 * (1 - i / n) ** .8 + .0032; k = int(np.searchsorted(js, i, 'right')) - 1; o[min(3, k)].append(swept([(*(lerp(a, b, -.12) * m), r * .80), (*(lerp(a, b, .12) * m), r * .88), (*(lerp(a, b, .80) * m), r * 1.02), (*(lerp(a, b, 1.0) * m), r * .82)], 7))
        for k in range(4): out.append(Piece('feeler', *joined(*o[k]), MAT['leg'], f'Feel{k}{q}'))
        for i in range(5):
            h, k, t, f = HIP[i], KNEE[i], tars(i), TIP[i]; e = unit(f - t); u = V(0, 0, 1); O = unit((k - h) * (1, 1, 0)); out.append(Piece('claw', *swept([(*((f + (0, 0, .070) - e * .01) * m), .0125), (*((f + V(0, 0, .040) + e * .004) * m), .0118), (*((f + V(0, 0, .0) + O * .004) * m), .0012)], 8, n=7), MAT['fang'], f'Foot{i}{q}'))
            for a, l, b in ((lerp(h, k, .55) + u * .078, .050, 'Leg'), (lerp(h, k, .80) + u * .066, .062, 'Leg'), (k + u * .036 + O * .012, .075, 'Leg'), (lerp(k, t, .42) + O * .040, .042, 'Shin'), (lerp(k, t, .78) + O * .032, .038, 'Shin')): out.append(Piece('spine', *fang(a * m, unit(O * .9 + u * .9 + V(0, .15, 0)) * m, l, .0105, (0, 0, .1), 6), MAT['horn'], f'{b}{i}{q}'))
        for i in range(3):
            a, b = HOOK[i], HOOK[i + 1]; r = (.052, .043, .030)[i]; d = unit(b - a); inn = unit(np.cross(d, (0, 0, 1))) * -1; inn = inn if inn[0] < 0 else -inn
            for j, x in enumerate((.35, .62, .88) if i < 2 else (.3, .55)): out.append(Piece('spine', *fang((lerp(a, b, x) + inn * r * .8) * m, unit(inn + d * .5) * m, .046 - .008 * i, .0100, sides=6), MAT['horn'], f'Hook{i}{q}')); out.append(Piece('spine', *fang((lerp(a, b, x) + V(0, 0, r * .8)) * m, unit(V(0, 0, 1) + d * .7) * m, .040 - .007 * i, .0095, sides=6), MAT['horn'], f'Hook{i}{q}'))
        d = unit(HOOK[3] - HOOK[2]); out.append(Piece('claw', *swept([(*((HOOK[3] - d * .05) * m), .016), (*((HOOK[3] + d * .02) * m), .015), (*((HOOK[3] + d * .075 + V(-.03, 0, .0)) * m), .0012)], 8, n=8), MAT['fang'], f'Hook2{q}'))
    return out
def headplate(fine):
    h = head(); rg = Sculpt(.02).ball('Skull', (0, -1.205, .53), (.205, .185, .12), .02); [rg.ball(None, (x, y - .02, z - .005), r * 1.75, .010, op=1, sym=True) for x, y, z, r in EYES]; rg.ball(None, (.045, -1.42, .50), .045, .01, op=1, sym=True); g = plate(h, rg, .0, .012, fine, .005, .014, lambda P, d, e: .012 * smooth(cells(P * 17, 3)[0], .6, .1) * smooth(P[:, 1], -1.33, -1.18) + .006 * fbm(P * 28, 4, 2)); return [Piece.of('brow', g, MAT['crust'], 1700, 'Skull', dense=1.3)]
def build(size=2048, fine=.0062, layout=True):
    bd, lg, hd = flesh(), limbs_(), head(); ps = [Piece.of('flesh', bd.field(fine * 1.15), MAT['flesh'], 5200, bd), Piece.of('legs', lg.field(fine * .72), MAT['leg'], 12500, lg, least=.0005), Piece.of('head', hd.field(fine * .72), MAT['leg'], 5200, hd, dense=1.3)]
    for i in range(6): ps += back(i, bd, fine)
    for i in range(5):       # stone has begun on the thighs too
        h, k = HIP[i], KNEE[i]; o = unit((k - h) * (1, 1, 0)); u = V(0, 0, 1); d = unit(k - h); a = lerp(h, k, .55); rg = Sculpt(.02).box(f'Leg{i}L', a + u * .085, (.055, .115 + .01 * (i % 3), .055), .03, axes=(unit(np.cross(d, u)), d, unit(np.cross(np.cross(d, u), d)))); p = Piece.of('thigh', plate(lg, rg, -.003, .008, fine * .85, .003, .012, lambda P, dd, e, i=i: .016 * smooth(cells(P * 21, i + 7)[0], .6, .12) + .007 * fbm(P * 30, 3, i)), MAT['crust'], 420, f'Leg{i}L', dense=1.1); ps += [p, p.mirrored()]
    ps += headplate(fine * .8) + fittings(); return Beast(NAME, B, hollow(ps), size, bd, .016, 5) if layout else ps
_pts = np.array([p for i in range(5) for p in (KNEE[i], tars(i), lerp(tars(i), TIP[i], .54), HIP[i] + V(.05, 0, .01))] + [HOOK[1], HOOK[2]])
def legm(m):
    # Horn the colour of dried blood, gone pale and raw where it bends.
    P = m['P']; q = np.abs(P * (1, 0, 0)) + P * (0, 1, 1); D = cKDTree(_pts).query(q)[0]; n, big, g = fbm(P * 38, 4, 2), fbm(P * 7, 3, 1), fbm(P * 150, 3, 4); c = mix(srgb('3f1f18'), srgb('1b0f10'), np.clip(.45 + big * .8 + n * .4, 0, 1)); band = smooth(D + n * .012, .062, .022); low = smooth(P[:, 2], .34, .05) * (np.abs(P[:, 0]) > .5); c = mix(c, srgb('9c5a34'), np.clip(low * .55 + band * .35 + n * .2 * low, 0, .8)); c = mix(c, srgb('c9a077'), np.clip(band * smooth(-m['cv'], .0, .4) * .8 + mats.edge(m, .1, .7) * .30, 0, .75)); c = mix(c, srgb('0d0808'), np.clip(mats.pit(m) * .6 + mats.grime(m, .5), 0, .9)); sp = smooth(cells(P * 85, 6)[0], .24, .10); return dict(col=c, rough=np.clip(.52 + .20 * n + .12 * band + .10 * g, .3, .92), H=.0006 * n + .0003 * g - .0005 * sp)
def crustm(m):
    # Dripstone: buff and grey, terraced by the water, a teal vein of whatever it eats out of the rock showing in the cracks.
    P = m['P']; big, n, g = fbm(P * 4.5, 4, 1), fbm(P * 20, 5, 2), fbm(P * 95, 4, 3); a, b = cells(P * 11 + n[:, None] * .35, 5); v = smooth(b - a, .060, .0) * smooth(big, -.30, .15); ter = np.sin((P[:, 2] * 1.0 + .012 * n) * 210); c = mix(srgb('6a6254'), srgb('34322e'), np.clip(.42 + big * .9 + n * .5, 0, 1)); c = mix(c, srgb('a89c80'), np.clip(mats.edge(m, .08, .65) * .60 + smooth(g, .22, .5) * .2, 0, .85)); c = mix(c, srgb('543c29'), np.clip(smooth(fbm(P * (9, 9, 4), 3, 8), .10, .40) * .55, 0, .6)); c = c * (1 + .07 * ter)[:, None]; c = mix(c, srgb('1d1c19'), np.clip(mats.pit(m) * .7 + v * .7 + mats.grime(m, .55), 0, .93)); wet = smooth(fbm(P * 6, 3, 12), .05, .35); vein = v * smooth(fbm(P * 8, 3, 14), .02, .28); return dict(col=mix(c, srgb('1c6a63'), vein * .7), rough=np.clip(.86 - .42 * wet + .07 * g, .22, .97), H=.0011 * n + .0006 * g + .0003 * ter - .0034 * v, glow=srgb('28c8b0') * (vein * .22)[:, None])
def dripm(m): o = crustm(m); P = m['P']; up = smooth(m['cv'], .0, .5); o['col'] = mix(o['col'], srgb('b5aa90'), .28 + .3 * smooth(P[:, 2], .56, .80)); o['rough'] = np.clip(o['rough'] - .22, .16, .9); o['glow'] = o['glow'] * .5; return o
def eyem(m):
    # A dark bead with a light a long way down in it.
    P = m['P']; q = np.abs(P * (1, 0, 0)) + P * (0, 1, 1); d = np.min([np.linalg.norm(q - (V(x, y, z) + unit(V(x * 3.2, -.55, .16)) * r), axis=1) / r for x, y, z, r in EYES], 0); g = np.clip(smooth(d, 1.05, .15), 0, 1); f = .75 + .5 * fbm(P * 160, 3, 2); return dict(col=mix(srgb('03100f'), srgb('0d5a52'), g), rough=.06, H=0 * g, glow=mix(srgb('0b7d74'), srgb('6dfff0'), g ** 2) * (g ** 1.3 * 1.5 * f)[:, None])
MAT = dict(flesh=mats.flesh('b9a48c', '6b4b46', 'a87466', 'd6c8ad', veins=.6, spots=.35, wet=.35, floor=-1, scale=1.3, wrinkle=1.5), leg=legm, crust=crustm, drip=dripm, horn=mats.bone('7a5a3c', '1f120d', .9, 1.4), fang=lambda m: dict(col=mix(srgb('120a0b'), srgb('5a2418'), np.clip(.35 + fbm(m['P'] * 22, 3, 2) + mats.edge(m) * .3, 0, 1)), rough=.17 + .10 * fbm(m['P'] * 70, 3, 1), H=.0003 * fbm(m['P'] * (40, 200, 200), 3, 2)), eye=eyem)
STRIKES = dict(
    Lash=dict(socket='MawTip', damage=15, minimum=1.6, reach=3.6, time=(.50, .20, .55), cooldown=2.5, advance=2.4, radius=.36, weight=1.3, stagger=.7, push=.9, note='drawn up like a spring, then the whole length of it thrown'),
    Snip=dict(socket='MawTip', damage=11, reach=1.9, time=(.38, .14, .42), cooldown=.8, advance=.3, radius=.34, weight=1.4, stagger=.4, push=.5, note='the hooks open wide and shut'),
    Flurry=dict(socket='MawTip', damage=7, reach=1.9, time=(.45, .75, .60), cooldown=3., advance=.4, radius=.34, weight=1., stagger=.25, push=.3, note='three bites, left, right and middle'),
    Impale=dict(socket='Foot0R', damage=21, reach=2.2, time=(.78, .16, .68), cooldown=5., advance=.4, radius=.55, weight=.9, stagger=1.2, push=1., armor=20, note='a third of it stands up off the floor and comes down on four spikes'),
    Scythe=dict(socket='MawTip', damage=16, reach=2.1, time=(.56, .26, .56), cooldown=2.4, advance=.2, radius=.45, weight=1.1, stagger=.7, push=1.6, note='head laid along its side, then swept right across the front'),
    Scuttle=dict(socket='MawTip', damage=18, minimum=3.2, reach=7.5, time=(.55, .70, .60), cooldown=6., advance=5.6, radius=.50, weight=1.2, stagger=1., push=2., armor=15, note='flat to the floor and straight at you, all ten legs'),
    BodySweep=dict(socket='TailTip', damage=14, reach=2.4, time=(.55, .25, .60), cooldown=1.8, radius=.60, weight=1.4, stagger=.8, push=2., flank=True, note='the back half of it whipped round, tongs open'),
    Curl=dict(socket='Croup', damage=4, reach=1.2, time=(.30, 1.10, .50), cooldown=6., radius=.8, weight=.7, stagger=.2, push=1.2, armor=100, note='shut up in a ring of stone, spurs out'),
    Descend=dict(socket='MawTip', damage=24, reach=2.8, time=(.15, .25, .75), cooldown=0., radius=.90, weight=0., stagger=1.5, push=1.6, armor=30, blockable=False, note='the drop from the ceiling'))
SPEED = 5.
def rig():
    limbs = {f'Foot{i}{q}': Limb(f'Leg{i}{q}', f'Shin{i}{q}', f'Tars{i}{q}', f'Foot{i}{q}', grip=TIP[i] * M(sg), follow=.55, fold=36, pole=unit(V(0, 0, 1) + unit((KNEE[i] - HIP[i]) * (1, 1, 0)) * M(sg) * .25)) for i in range(5) for q, sg in (('L', 1), ('R', -1))}
    st = {'Body': (0, 0, -.05), 'Croup': (0, 0, 0), 'Spine': (-4, 0, 0), 'Withers': (-8, 0, 0), 'Skull': (10, 0, 0), 'JawL': (0, 10, 0), 'Tail': (4, 0, 0), 'Tail2': (6, 0, 0), 'Tail3': (6, 0, 0), 'Feel0L': (-12, 0, 0)}
    sp = [(f'Feel{i}{q}', FEEL[i + 1] * M(sg), 110 - 18 * i, 6, .0, .75) for q, sg in (('L', 1), ('R', -1)) for i in range(4)]; sp += [(f'Hook{i}{q}', HOOK[i + 1] * M(sg), 150, 9, .0, .55) for q, sg in (('L', 1), ('R', -1)) for i in range(3)]
    R = Rig(B, limbs, sp, 'Croup', st); inner = R.pose
    def pose(c):
        # What the left of the head does the right does too, unless it is told otherwise.
        for a in ('Jaw', 'Feel0', 'Feel1', 'Feel2', 'Hook0', 'Hook1', 'Hook2'):
            if a + 'L' in c and a + 'R' not in c: x = np.asarray(c[a + 'L'], float); c[a + 'R'] = V(x[0], -x[1], -x[2])
        return inner(c)
    R.pose = pose; Z3 = (0, 0, 0); k = .55; ph = {f'Foot{i}{q}': ((4 - i) * .20 + (q == 'R') * .5) % 1 for i in range(5) for q in 'LR'}
    dead = {'Body': (.05, .02, -.045), 'Croup': (4, 6, 168), 'Spine': (10, 14, 6), 'Withers': (8, 18, 6), 'Skull': (6, 14, 0), 'Tail': (-6, 14, 0), 'Tail2': (-6, 16, 0), 'Tail3': (-6, 18, 0), 'JawL': (0, 22, 0), 'Feel0L': (4, -40, 0)}
    for i in range(5):
        for q, sg in (('L', 1), ('R', -1)): t = V(-sg * (.10 + .05 * (i % 2)), HIP[i][1] + .10 * (i - 2) * .4 + .05 * sg, .60 + .05 * ((i + (sg > 0)) % 2)); dead[f'Foot{i}{q}'] = tuple(t - TIP[i] * M(sg))
    rest = {q: Z3 for q in st}; rest['Body'] = (0, 0, -.12); rest['Hook0L'] = (12, 0, 0); rest['Feel0L'] = (-6, 0, 0); w = Walker(R, STRIKES, SPEED, k, 'Croup', 'Skull', (ph, .62, .13, 18, .44), (ph, .50, .15, 22, .34), ('Foot0L', 'Foot0R'), chest='Spine', neck='Withers', jaw=None, tail=('Tail', 'Tail2', 'Tail3'), rest=rest, dead=dead, fall={'Feel0L': {.24: (-10, -30, 0), .45: (-20, -58, 0), .8: (0, -50, 0)}, 'Body': {.36: (0, 0, .12), .56: (0, 0, .26), .74: (0, 0, .10)}}, heavy=1., bob=.5, roll=1.5, look=.8, droop=.12); w.common(); C, go, v = R.clip, w.go, w.v; o = lambda *a: v('Body', a); F = lambda i, s, *a: v(f'Foot{i}' + 'LR'[s < 0], V(*a) * M(s)); step = w.step; opn, shut = (0, 34, 0), (0, -12, 0); legs = [(i, s, f'Foot{i}' + 'LR'[s < 0]) for i in range(5) for s in (1, -1)]
    a, q, e, L = w.T('Lash')
    go('Lash', {'Body': {a * .7: o(0, .34, -.08), a - .04: o(0, .36, -.10), a + q * .5: o(0, -.34, .02), e + .04: o(0, -.38, -.04), e + .22: o(0, -.20, -.05)}, 'Spine': {a * .35: (-4, 16, 0), a * .7: (-6, 26, 0), a + q * .5: (0, 0, 0), e: (3, 0, 0)}, 'Withers': {a * .7: (-14, -34, 0), a + q * .5: (0, 0, 0), e: (2, 0, 0)}, 'Skull': {a * .7: (8, 10, 0), a + q * .5: (0, 0, 0), e: (6, 0, 0)}, 'Tail': {a * .7: (4, -22, 0), a + q * .5: (0, 4, 0)}, 'Tail2': {a * .7: (4, 28, 0), a + q * .5: (0, -4, 0)}, 'Tail3': {a * .7: (6, 14, 0), a + q * .5: (10, 0, 0)}, 'JawL': {a * .7: opn, a + q * .55: (0, 40, 0), e: shut, e + .22: shut}, 'Hook0L': {a * .7: (10, -10, 0), a + q: (4, 14, 0)},
        **{n: {a - .06: v(n), a + q * .4: F(i, s, -.06, -.22 if i < 2 else .10, .16 if i < 2 else .04), e: F(i, s, -.04, -.34 if i < 2 else -.05, 0), e + .16: F(i, s, -.04, -.34 if i < 2 else -.05, 0), e + .26 + .03 * i: F(i, s, 0, -.16, .08), e + .36 + .03 * i: v(n)} for i, s, n in legs}})
    a, q, e, L = w.T('Snip')
    go('Snip', {'Body': {a * .65: o(0, .12, .0), a + q * .5: o(0, -.20, .0), e + .06: o(0, -.20, -.02)}, 'Spine': {a * .65: (-8, 0, 0), a + q * .5: (2, 0, 0)}, 'Withers': {a * .65: (-20, 0, 0), a + q * .5: (4, 0, 0), e + .08: (4, 0, 0)}, 'Skull': {a * .65: (16, 0, 0), a + q * .5: (4, 0, 0), e + .08: (6, 0, 12), e + .18: (6, 0, -8)}, 'JawL': {a * .65: opn, a + q * .3: (0, 40, 0), a + q * .8: shut, e + .16: shut}, 'Foot0L': step('Foot0L', a * .3, a + q * .4, (-.02, -.18, 0), e + .14, .16, L - .02), 'Foot0R': step('Foot0R', a * .45, a + q * .6, (.02, -.20, 0), e + .20, .16, L)})
    a, q, e, L = w.T('Flurry'); hit = [a + q * x for x in (.06, .44, .82)]; Wi, Sk, Jw, Bo, Sp = ({a * .7: x} for x in ((-22, 0, 0), (14, 0, 0), opn, o(0, .10, .02), (-8, 0, 0)))
    for t, y in zip(hit, (16, -18, 0)): Wi.update({t - .11: (-20, -y * .6, 0), t + .02: (2, y, 0)}); Sk.update({t - .11: (14, -y * .4, 0), t + .02: (4, y * .7, y * .6)}); Jw.update({t - .08: (0, 38, 0), t + .04: shut}); Bo.update({t - .11: o(0, -.02, .03), t + .02: o(0, -.20, -.01)}); Sp.update({t - .11: (-8, -y * .3, 0), t + .02: (2, y * .5, 0)})
    go('Flurry', {'Withers': Wi, 'Skull': Sk, 'JawL': Jw, 'Body': Bo, 'Spine': Sp, 'Foot0L': step('Foot0L', a * .4, hit[0], (.04, -.14, 0), e + .16, .14, L - .05), 'Foot0R': step('Foot0R', hit[0] + .05, hit[1], (-.04, -.16, 0), e + .24, .14, L), 'Tail': {hit[0]: (4, -8, 0), hit[1]: (4, 9, 0), hit[2]: (4, 0, 0)}, 'Tail2': {hit[0]: (6, -8, 0), hit[1]: (6, 9, 0), hit[2]: (6, 0, 0)}})
    # Up on its hind six, the front of it swaying over whoever is there.
    a, q, e, L = w.T('Impale'); rear = {}
    for i, s, n in legs:
        if i == 0: rear[n] = {a * .2: v(n), a * .7: F(i, s, -.30, .22, 1.34), a - .05: F(i, s, -.34, .10, 1.42), a + q * .6: F(i, s, -.44, -.42, .02), e + .20: F(i, s, -.44, -.42, .0), L - .16 + .05 * (s < 0): F(i, s, -.2, -.16, .12), L - .06 + .05 * (s < 0): v(n)}
        if i == 1: rear[n] = {a * .3: v(n), a * .7: F(i, s, -.30, -.06, .82), a - .05: F(i, s, -.30, -.12, .86), a + q * .75: F(i, s, -.26, -.36, .0), e + .22: F(i, s, -.26, -.36, 0), L - .14 + .05 * (s < 0): F(i, s, -.1, -.14, .10), L - .05 + .04 * (s < 0): v(n)}
    go('Impale', {'Body': {a * .3: o(0, .06, -.08), a * .7: o(0, .16, .05), a - .05: o(0, .14, .06), a + q * .7: o(0, -.16, -.02), e + .16: o(0, -.16, -.06)}, 'Croup': {a * .7: (-10, 0, 0), a + q * .7: (2, 0, 0)}, 'Spine': {a * .3: (6, 0, 0), a * .7: (-40, 0, 0), a - .05: (-42, 0, 0), a + q * .7: (0, 0, 0), e + .16: (0, 0, 0)}, 'Withers': {a * .3: (4, 0, 0), a * .55: (-22, 8, 0), a * .7: (-26, 0, 0), a - .05: (-24, -6, 0), a + q * .7: (1, 0, 0)}, 'Skull': {a * .7: (46, 0, 0), a - .05: (50, 0, 0), a + q * .7: (6, 0, 0)}, 'JawL': {a * .6: opn, a: (0, 42, 0), a + q * .8: shut, e + .2: shut}, 'Tail': {a * .7: (8, 0, 0), e: (0, 0, 0)}, 'Tail2': {a * .7: (10, 0, 0)}, 'Hook0L': {a * .7: (14, 16, 0), e: (0, -6, 0)}, **rear})
    a, q, e, L = w.T('Scythe'); y_ = lambda p, s_, h: {'Spine': (-6, 20 * p, 0), 'Withers': (-10 + h, 44 * p, 6 * p), 'Skull': (10, 22 * p, 10 * p)}; key = {a * .7: y_(1, 1, 0), a - .03: y_(1.04, 1, 0), a + q * .5: y_(0, 1, 4), e: y_(-1, 1, 4), e + .09: y_(-1.08, 1, 4)}
    go('Scythe', {**{b: {t: x[b] for t, x in key.items()} for b in ('Spine', 'Withers', 'Skull')}, 'Body': {a * .7: o(-.08, .16, .0), a + q * .5: o(0, -.14, .01), e: o(.08, -.02, .0)}, 'Croup': {a * .7: (0, 8, 0), e: (0, -8, 0)}, 'JawL': {a * .7: opn, a + q * .9: (0, 40, 0), e + .10: shut}, 'Tail': {a * .7: (4, 12, 0), e: (4, -12, 0)}, 'Tail2': {a * .7: (6, 14, 0), e: (6, -14, 0)}, 'Foot0L': step('Foot0L', a * .15, a * .6, (.10, .10, 0), e + .16, .16, L - .02), 'Foot0R': step('Foot0R', a - .02, e - .04, (-.14, .16, 0), e + .20, .16, L)})
    # The run: low, legs a blur, the body one long ripple.
    a, q, e, L = w.T('Scuttle'); g = R.gait(ph, 8., .20, .46, .13, 26)
    def run(t):
        x = min(1., max(0., min((t - (a - .05)) / .07, (e + .12 - t) / .12))); x = x * x * (3 - 2 * x)
        if x <= 0: return {}
        u = ((t - a) / .20) % 1.; z = (t - a) / .34; c = {n: p * x * (V(.6, .60, 1) if not n.endswith('.turn') else 1) for n, p in g(u).items()}; return {**c, **{b: V(0, a_ * sin(2 * pi * (z - d)), 0) * x for b, a_, d in (('Withers', 9, .0), ('Spine', 7, .12), ('Croup', 4, .25), ('Tail', 9, .40), ('Tail2', 12, .52), ('Tail3', 14, .66))}, 'Skull': V(0, -7 * sin(2 * pi * z), 0) * x}
    C('Scuttle', L, {'Body': {a * .6: o(0, .24, -.10), a - .04: o(0, .28, -.12), a + .10: o(0, -.12, -.09), e: o(0, -.14, -.07), e + .14: o(0, .10, .0), e + .34: o(0, .02, -.02)}, 'Spine': {a * .6: (0, 14, 0), a + .1: (2, 0, 0), e + .10: (-6, 0, 0)}, 'Withers': {a * .6: (-4, -24, 0), a + .1: (0, 0, 0), e - .05: (0, 0, 0), e + .08: (-26, 0, 0)}, 'Skull': {a * .6: (4, 8, 0), a + .1: (2, 0, 0), e + .08: (-4, 0, 0)}, 'JawL': {a * .5: opn, e - .12: (0, 40, 0), e: shut, e + .24: shut}, 'Hook0L': {a * .6: (18, 14, 0), e: (6, 0, 0)}}, run)
    a, q, e, L = w.T('BodySweep'); tl = lambda p, z: {'Tail': (4 + z, 24 * p, 0), 'Tail2': (6, 34 * p, 0), 'Tail3': (4, 34 * p, 0)}; K_ = {b: {} for b in ('Tail', 'Tail2', 'Tail3')}
    for b, d in (('Tail', 0.), ('Tail2', .03), ('Tail3', .06)): K_[b] = {a * .7 + d: tl(1.05, 4)[b], a + q * .5 + d: tl(.0, 4)[b], e + d: tl(-1.15, 2)[b], e + .10 + d: tl(-1.25, 0)[b]}
    go('BodySweep', {**K_, 'Croup': {a * .7: (0, 16, 0), a + q * .5: (0, -6, 0), e: (0, -26, 0), e + .1: (0, -28, 0)}, 'Body': {a * .7: o(.05, -.04, .0), e: o(-.06, .04, .0)}, 'Spine': {a * .7: (-4, -14, 0), e: (-4, 22, 0)}, 'Withers': {a * .7: (-8, -18, 0), a + q * .4: (-8, 16, 0), e: (-8, 30, 0)}, 'Skull': {a * .7: (10, -10, 0), e: (10, 18, 0)}, 'Hook0L': {a * .7: (0, -4, 0), a + q * .5: (0, 26, 0), e + .05: (0, -14, 0)}, 'Hook1L': {a * .7: (0, -8, 0), a + q * .5: (0, 16, 0), e + .05: (0, -20, 0)}, 'JawL': {a: opn, e: (0, 8, 0)},
        **{n: {a * .15 + .02 * i: v(n), a * .45: F(i, s, 0, 0, .10), a * .7: v(n, rz(radians(12)) @ (TIP[i] * M(s)) - TIP[i] * M(s)), a + q * .3: v(n, V(0, 0, .10)), e: v(n, rz(radians(-20)) @ (TIP[i] * M(s)) - TIP[i] * M(s)), e + .22 + .03 * i: v(n, rz(radians(-20)) @ (TIP[i] * M(s)) - TIP[i] * M(s)), e + .32 + .03 * i: v(n, V(0, 0, .08)), e + .42 + .03 * i: v(n)} for i, s, n in legs if i > 1}})
    a, q, e, L = w.T('Curl'); ring = {'Body': o(-.26, .06, -.05), 'Croup': (0, 0, 0), 'Spine': (0, 58, 0), 'Withers': (0, 66, 0), 'Skull': (-2, 34, 0), 'Tail': (0, -52, 0), 'Tail2': (1, -58, 0), 'Tail3': (2, -46, 0), 'JawL': (0, -6, 0), 'Hook0L': (26, -10, 0), 'Hook0R': (26, 10, 0), 'Feel0L': (-34, -10, 0)}
    def tuck(p):
        # Feet stay beside the segment that carries them, drawn in close.
        c = inner({**{b: np.asarray(st.get(b, Z3), float) for b in B}, **{b: np.asarray(x, float) for b, x in p.items()}}); f = {}
        for i, s, n in legs: r, t = c[0][OWN[i]], c[1][OWN[i]]; z = t + r @ (V((TIP[i][0] * .56) * s, lerp(HIP[i][1], TIP[i][1], .25), .42) - J(OWN[i])); f[n] = tuple(V(z[0], z[1], 0) - TIP[i] * M(s))
        return f
    tk = tuck(ring); go('Curl', {**{b: {a * .95: x, a + q * .35: tuple(V(*x) * (1 if b == 'Body' else 1.03)), a + q * .7: x, e: x} for b, x in ring.items()}, **{n: {a * .1 + .012 * i: v(n), a * .6: tuple((V(*v(n)) + V(*tk[n])) / 2 + V(0, 0, .12)), a * .98: tk[n], e: tk[n], e + .06 + .02 * i: tk[n], e + .22 + .02 * i: tuple((V(*v(n)) + V(*tk[n])) / 2 + V(0, 0, .12)), e + .34 + .02 * i: v(n)} for i, s, n in legs}})
    # ---- Overhead. It is turned over by the game: here the ceiling is the floor and what sags, rises.
    wide = {n: tuple(V(*v(n)) + V(.05 * s, .02 * (i - 2), 0)) for i, s, n in legs}; hang = {**{b: Z3 for b in st}, 'Body': (0, 0, -.13), 'Spine': (0, 5, 0), 'Withers': (2, 7, 0), 'Skull': (0, 5, 0), 'Tail': (0, 5, 0), 'Tail2': (0, 7, 0), 'Tail3': (0, 8, 0), 'JawL': (0, -8, 0), 'Hook0L': (0, -6, 0), **wide}
    C('Hang', 4., {'Skull': {1.1: (0, 14, 4), 1.9: (-3, 12, 0), 2.7: (0, -6, -4)}, 'Foot1L': {1.6: hang['Foot1L'], 1.72: tuple(V(*hang['Foot1L']) + V(0, -.04, .07)), 1.84: tuple(V(*hang['Foot1L']) + V(.02, -.05, 0)), 3.4: tuple(V(*hang['Foot1L']) + V(.02, -.05, 0)), 3.52: tuple(V(*hang['Foot1L']) + V(.01, -.03, .06)), 3.64: hang['Foot1L']}}, lambda u: {'Body': V(0, 0, .010 * (1 - cos(2 * pi * u * 2))), 'Feel0L': V(6 * wave(u, 1), 8 * wave(u, 2, .1), 0), 'Feel0R': V(6 * wave(u, 1, .3), -8 * wave(u, 2, .35), 0), 'JawL': V(0, 4 * wave(u, 3), 0), 'Tail3': V(0, 3 * wave(u, 1, .4), 0)}, loop=True, base=hang)
    # A second's warning (to .3): the front lets go and cranes out into the air, hooks wide. Then everything lets go, spread for the floor.
    air = {n: tuple(V(*v(n)) + V(.02 * s, .06 * (i - 2), .34)) for i, s, n in legs}
    C('Drop', 1., {'Body': {.10: (0, .02, -.10), .28: (0, .05, .04), .42: (0, 0, .10), .8: (0, 0, .06)}, 'Spine': {.12: (-10, 4, 0), .28: (-24, 0, 0), .45: (-6, 0, 0), .8: (4, 0, 0)}, 'Withers': {.12: (-16, 6, 0), .28: (-34, -4, 0), .45: (-8, 0, 0), .8: (6, 0, 0)}, 'Skull': {.12: (6, -10, 0), .20: (10, 10, 0), .28: (20, 0, 0), .45: (6, 0, 0)}, 'JawL': {.1: (0, 14, 0), .28: (0, 42, 0), .9: (0, 40, 0)}, 'Tail': {.3: (0, 3, 0), .5: (12, 0, 0)}, 'Tail2': {.3: (0, 3, 0), .5: (12, 0, 0)}, 'Tail3': {.3: (0, 3, 0), .5: (14, 0, 0)}, 'Hook0L': {.3: (0, -6, 0), .5: (10, 22, 0)}, **{n: ({.05 + .03 * (s < 0): hang[n], .16 + .03 * (s < 0): tuple(V(*v(n)) + V(-.16 * s, -.02, .42)), .28: tuple(V(*v(n)) + V(-.18 * s, -.10, .55)), .5: air[n], .85: air[n]} if i == 0 else {.27 + .015 * i: hang[n], .5: air[n], .85: air[n]}) for i, s, n in legs}}, lambda t: {} if t > .3 else {'Skull': V(0, 2.2 * sin(t * 170), 2 * sin(t * 130)) * min(1, t * 12), 'Withers': V(0, 1.2 * sin(t * 150), 0) * min(1, t * 12)}, start=hang, end={**st, 'Body': o(0, 0, .02), 'JawL': (0, 40, 0), **{n: tuple(V(*v(n)) + V(.03 * s, 0, .10)) for i, s, n in legs}})
    a, q, e, L = w.T('Descend')
    C('Descend', L, {'Body': {.06: o(0, -.02, -.13), a: o(0, -.06, -.14), a + q * .5: o(0, -.24, -.02), e: o(0, -.26, -.07), e + .25: o(0, -.12, -.04)}, 'Spine': {.06: (0, 0, 0), a + q * .3: (-8, 0, 0), a + q * .7: (4, 0, 0)}, 'Withers': {.06: (-5, 0, 0), a + q * .25: (-18, 0, 0), a + q * .7: (6, 0, 0), e + .1: (6, 0, 0)}, 'Skull': {a + q * .25: (18, 0, 0), a + q * .7: (4, 0, 0), e + .10: (6, 10, 14), e + .22: (6, -10, -14), e + .34: (6, 6, 8)}, 'JawL': {a + q * .5: (0, 42, 0), a + q * .8: shut, e + .36: shut}, 'Tail': {.06: (8, 0, 0), .2: (-2, 0, 0)}, 'Tail3': {.08: (16, 0, 0), .24: (0, 0, 0)}, **{n: {.05: F(i, s, .05, 0, 0), a + q: F(i, s, .05, -.16 if i == 0 else 0, 0), e + .26 + .04 * i: F(i, s, .05, -.16 if i == 0 else 0, 0), e + .34 + .04 * i: F(i, s, .02, 0, .08), e + .42 + .04 * i: v(n)} for i, s, n in legs}}, start={**st, 'Body': o(0, 0, .02), 'JawL': (0, 40, 0), **{n: tuple(V(*v(n)) + V(.03 * s, 0, .10)) for i, s, n in legs}})
    gt = R.gait(ph, 2.6, .36, .64, .11, 16); C('Climb', .36, None, layers(gt, lambda u: {'Withers': V(0, 5 * wave(u, 1), 0), 'Spine': V(0, 4 * wave(u, 1, .12), 0), 'Tail': V(0, 5 * wave(u, 1, .35), 0), 'Tail2': V(0, 6 * wave(u, 1, .5), 0), 'Tail3': V(0, 7 * wave(u, 1, .62), 0), 'Skull': V(0, -4 * wave(u, 1), 0), 'JawL': V(0, 6 + 3 * wave(u, 1), 0)}), loop=True, base={**{b: Z3 for b in st}, 'Body': (0, 0, -.12), 'Hook0L': (16, 0, 0)}); return R
STAGE = dict(eye=V(-3.0, -3.6, 2.6), at=V(0, 0, .35), wide=4.0)
SHOTS = [((-2.6, -3.6, 2.3), (0, .02, .32), 3.3), ((-5, -.01, .9), (0, .10, .40), 4.0), ((0, -5, 1.3), (0, 0, .42), 2.4), ((-1.0, -3.2, 1.25), (0, -1.36, .44), 1.05), ((2.6, 3.8, 2.3), (0, .3, .32), 3.3), ((.3, .3, 5), (0, .03, .4), 4.4)]
FRONT = .8
