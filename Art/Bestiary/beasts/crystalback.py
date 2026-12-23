# The Crystalback: a seam-keeper of the deep. Rhinoceros in front, armoured tail behind, hide of fitted basalt, five clusters of teal crystal
# rooted down its back (each breaks off by itself: bones Crystal0..4), a shield of slabs behind the skull, and a soft lit gland under the jaw.
import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'forge'))
from parts import *
import mats
from walker import *
NAME = 'Crystalback'
B = {}
def bone(k, at, up=None, sym=False):
    B[k] = (V(*at), up)
    if sym: B[other(k)] = (V(*at) * (-1, 1, 1), other(up) if up and up[-1] == 'L' else up)
bone('Rig', (0, 0, 0)); bone('Croup', (0, .62, 1.00), 'Rig'); bone('Spine', (0, .26, 1.03), 'Croup'); bone('Withers', (0, -.20, 1.05), 'Spine'); bone('Nape', (0, -.60, 1.05), 'Withers'); bone('Skull', (0, -.90, 1.01), 'Nape'); bone('Horn', (0, -1.38, 1.00), 'Skull'); bone('HornTip', (0, -1.68, 1.36), 'Horn'); bone('Jaw', (0, -.95, .90), 'Skull')
bone('ShoulderL', (.33, -.52, .98), 'Withers', True); bone('ForeL', (.41, -.42, .59), 'ShoulderL', True); bone('FootL', (.40, -.55, .17), 'ForeL', True); bone('HaunchL', (.31, .56, .97), 'Croup', True); bone('CalfL', (.40, .42, .57), 'HaunchL', True); bone('HeelL', (.39, .64, .17), 'CalfL', True)
bone('Tail', (0, .84, .98), 'Croup'); bone('Tail2', (0, 1.08, .92), 'Tail'); bone('Club', (0, 1.32, .84), 'Tail2'); bone('ClubTip', (0, 1.74, .68), 'Club')
RIDGE = [(-.56, 1.345, 'Withers'), (-.26, 1.385, 'Withers'), (.06, 1.330, 'Spine'), (.36, 1.290, 'Spine'), (.64, 1.225, 'Croup')]
for i, (y, z, b) in enumerate(RIDGE): bone(f'Crystal{i}', (0, y, z - .03), b)
J = lambda k: B[k][0]
HF, HU = unit((0, -.985, -.17)), unit((0, -.17, .985)); HA = ((1, 0, 0), HF, HU)
def h(x, f, u): return J('Skull') + V(x, 0, 0) + HF * f + HU * u
# ---- Flesh ----------------------------------------------------------------------------------------------------------------------------
def trunk(s):
    s.limb('Croup', [(0, .30, .87, .37, .34), (0, .55, .89, .345, .325), (0, .76, .93, .24, .235), (0, .90, .955, .150, .155)], .06); s.limb('Spine', [(0, .42, .86, .385, .355), (0, .18, .84, .425, .385), (0, -.06, .86, .415, .395)], .06); s.limb('Withers', [(0, .0, .86, .41, .395), (0, -.26, .89, .385, .42), (0, -.50, .93, .315, .375), (0, -.66, .955, .24, .30)], .06)
    s.limb('Withers', [(0, .02, 1.17, .16, .085), (0, -.24, 1.24, .17, .10), (0, -.48, 1.21, .15, .10), (0, -.66, 1.13, .12, .09)], .10)        # the hump the horn is driven by
    s.limb('Nape', [(0, -.52, .95, .235, .30), (0, -.70, .975, .200, .245), (0, -.86, .985, .165, .19)], .07); s.muscle('Nape', (.10, -.44, .74), (.10, -.84, .86), .085, .070, k=.05, bow=(.02, 0, -.02))
    # The keel of the breast, folds between the forelegs, the sag of the belly.
    s.limb('Withers', [(0, -.70, .80, .075, .08), (0, -.56, .64, .11, .09), (0, -.34, .54, .15, .07)], .07); s.limb('Spine', [(0, -.20, .53, .20, .07), (0, .10, .50, .25, .075), (0, .34, .54, .21, .07)], .08)
    for y in (-.12, .0, .12, .24, .36): s.line([(0, y, .43), (.20, y + .01, .46), (.36, y + .02, .60), (.42, y, .72)], .030, .011)
    for i, (y, z) in enumerate(((-.60, .72), (-.68, .78), (-.76, .82), (-.83, .86))): s.line([(0, y - .02, z - .10), (.14, y, z - .02), (.22, y + .03, z + .14)], .026, .012)
    for i in range(6): y = -.16 + i * .10; s.limb('Spine', [(.30, y, 1.06, .020), (.405, y + .02, .88, .024), (.37, y + .035, .68, .014)], .035, sym=True)        # ribs under the hide
def legs(s):
    a, b, c = J('ShoulderL'), J('ForeL'), J('FootL'); s.limb('ShoulderL', [(*(a + (-.02, .0, .06)), .160, .18), (*lerp(a, b, .5), .148, .168), (*b, .112, .126)], .05, sym=True)
    s.muscle('ShoulderL', (.27, -.34, 1.14), b + (.02, .055, .05), .135, .085, .45, .030, (0, 1, .3), (.055, .02, 0)); s.muscle('ShoulderL', (.27, -.62, 1.00), b + (.015, -.05, .03), .105, .085, .45, .028, (0, 1, .2), (.040, -.03, 0)); s.muscle('ShoulderL', (.30, -.20, 1.0), b + (0, .085, .02), .090, .07, .5, .03, (0, 1, 0), (.03, .03, 0))
    s.ball('ForeL', b + (.0, .085, .025), (.050, .045, .060), .03, sym=True); s.limb('ForeL', [(*b, .112, .124), (*lerp(b, c, .35), .110, .118), (*lerp(b, c, .75), .094, .098), (*c, .100, .102)], .03, sym=True); s.muscle('ForeL', b + (.03, -.03, .0), lerp(b, c, .85) + (.02, -.02, 0), .058, .055, .3, .018, (0, 1, 0), (.022, -.012, 0)); s.muscle('ForeL', b + (.0, .05, -.03), lerp(b, c, .8) + (0, .04, 0), .055, .050, .3, .018, (1, 0, 0), (0, .02, 0))
    d, e, f = J('HaunchL'), J('CalfL'), J('HeelL'); s.limb('HaunchL', [(*(d + (-.03, 0, .02)), .165, .20), (*lerp(d, e, .5), .135, .175), (*e, .095, .105)], .05, sym=True)
    s.muscle('HaunchL', (.22, .34, 1.12), e + (.015, -.03, .06), .150, .090, .5, .030, (0, 1, .4), (.050, -.03, .0)); s.muscle('HaunchL', (.22, .74, 1.06), e + (.0, .075, .0), .130, .090, .4, .030, (0, 1, -.2), (.050, .045, 0)); s.ball('CalfL', e + (.0, -.045, .015), (.062, .045, .070), .025, sym=True)
    s.limb('CalfL', [(*e, .104, .118), (*lerp(e, f, .35), .097, .118), (*lerp(e, f, .78), .084, .090), (*f, .096, .098)], .03, sym=True); s.muscle('CalfL', e + (0, .085, .0), f + (0, .045, .06), .066, .060, .3, .018, (1, 0, 0), (0, .035, .02)); s.muscle('CalfL', e + (.035, .0, -.02), lerp(e, f, .8) + (.018, 0, 0), .046, .050, .3, .016, (0, 1, 0), (.014, 0, 0)); s.limb('CalfL', [(*(lerp(e, f, .55) + (0, .062, .02)), .022), (*(f + (0, .066, .035)), .032)], .02, sym=True)
    for bn, p, z in (('FootL', c, 1.), ('HeelL', f, .95)):
        g = V(p[0], p[1], 0); s.limb(bn, [(*p, .102 * z, .104 * z), (*(g + (0, -.02, .10)), .122 * z, .126 * z), (*(g + (0, -.03, .035)), .140 * z, .140 * z)], .03, sym=True); s.ball(bn, g + (0, .035, .035), V(.105, .085, .040) * z, .025, sym=True)
        for x, y in TOES: d_ = unit(V(x * 1.1, y, 0)); s.limb(bn, [(*(g + V(x * .62, y * .62, .085) * z), .046 * z, .050 * z), (*(g + V(x * .98, y * .98, .064) * z), .052 * z, .046 * z), (*(g + V(x * 1.08, y * 1.08, .034) * z), .050 * z, .032 * z)], .018, wide=V(-d_[1], d_[0], 0), sym=True); s.ball(bn, g + V(x * .55, y * .55, .022) * z, V(.050, .050, .022) * z, .014, sym=True)
        for q in (.0, .5, 1.): s.line([p + V(-.09, -.05, .07 - q * .085), p + V(0, -.10, .055 - q * .085), p + V(.09, -.04, .07 - q * .085)], .014, .006)
        for q in range(4): s.line([lerp(p, g, .1) + V(.085, -.05 + q * .04, .02), lerp(p, g, .5) + V(.10, -.055 + q * .045, .0)], .010, .004)
    for y, z, w in ((-.50, .66, .06), (-.46, .60, .05)): s.line([(.30, y - .03, z), (.42, y - .06, z - .02), (.50, y, z)], .02, .010)
TOES = ((-.098, -.112), (.0, -.158), (.098, -.112))
def head(s):
    S = 'Skull'; s.ball(S, h(0, .02, .015), (.158, .175, .135), .04, axes=HA); s.limb(S, [(*h(0, .06, .01), .148, .125), (*h(0, .22, .005), .122, .108), (*h(0, .36, -.005), .102, .096), (*h(0, .50, -.018), .092, .082), (*h(0, .565, -.040), .066, .054)], .04)
    s.ball(S, h(0, .455, .055), (.082, .115, .062), .05, axes=HA); s.ball(S, h(0, .24, .090), (.058, .075, .048), .04, axes=HA)                                                      # the bosses the horns stand on
    s.muscle(S, h(.10, -.03, .08), h(.125, .13, -.10), .075, .055, .5, .03, (0, .8, .6), (.035, 0, 0)); s.limb(S, [(*h(.045, .15, .115), .024), (*h(.105, .175, .100), .034, .026), (*h(.142, .225, .060), .026), (*h(.135, .27, .015), .015)], .02, sym=True)
    s.limb(S, [(*h(.150, .08, -.02), .028), (*h(.150, .18, -.035), .032, .026), (*h(.115, .30, -.040), .022)], .022, sym=True); s.limb(S, [(*h(.095, .28, -.055), .026, .028), (*h(.082, .42, -.068), .026, .026), (*h(.050, .545, -.082), .024, .024), (*h(0, .592, -.088), .022, .024)], .018, sym=True)
    s.ball(S, h(.118, .215, .040), (.034, .034, .029), .010, axes=HA, op=1, sym=True); [s.limb(S, [(*h(.098, .247, .040 + g * .010), .007), (*h(.130, .222, .040 + g * .027), .009), (*h(.143, .186, .040 + g * .008), .007)], .006, sym=True) for g in (1, -1)]
    for i in range(4): s.line([h(.100 + .006 * i, .265 + .014 * i, .075 - .015 * i), h(.118 + .002 * i, .262 + .018 * i, .03 - .012 * i), h(.118, .250 + .020 * i, -.01 - .01 * i)], .010, .005)
    s.ball(S, h(.058, .560, -.012), (.022, .026, .017), .008, axes=HA, op=1, sym=True); s.limb(S, [(*h(.034, .575, .008), .009), (*h(.060, .560, .016), .011), (*h(.082, .535, -.004), .009), (*h(.072, .545, -.028), .008)], .008, sym=True)
    for i in range(5): s.line([h(0, .30 + i * .022, .11 - i * .012), h(.05, .31 + i * .022, .095 - i * .012), h(.09, .33 + i * .02, .05 - i * .01)], .010, .005)
    s.limb(None, [(*h(0, .12, -.108), .085, .012), (*h(0, .40, -.104), .070, .012), (*h(0, .62, -.118), .050, .010)], .008, op=1)
    G = J('Skull') + V(0, .01, -.235); s.ball('Nape', G + (0, .04, .05), (.13, .15, .11), .05); s.ball(None, G + (0, -.03, -.045), (.092, .105, .072), .014, op=1)
    for i in range(6): a = pi * (i + .5) / 6 - pi; s.limb('Nape', [(*(G + V(cos(a) * .105, -.03 + sin(a) * .0 - .02, -.035 + abs(sin(a)) * -.02)), .016), (*(G + V(cos(a) * .135, .02, .03)), .020)], .016)
def jaw():
    s = Sculpt(.02); S = 'Jaw'; s.limb(S, [(*h(.125, .055, -.10), .032, .050), (*h(.108, .17, -.150), .034, .044), (*h(.080, .34, -.158), .030, .036), (*h(.045, .485, -.150), .030, .032), (*h(0, .545, -.140), .030, .030)], .016, sym=True, wide=(1, 0, 0)); s.limb(S, [(*h(0, .10, -.165), .100, .030), (*h(0, .32, -.170), .075, .028), (*h(0, .50, -.160), .040, .024)], .03)
    for x in (-.07, .0, .07): s.ball(S, h(x, .46 - abs(x) * 1.2, -.192), (.024, .035, .018), .016, axes=HA)
    s.limb(S, [(*h(0, .16, -.122), .062, .018), (*h(0, .38, -.120), .050, .016), (*h(0, .47, -.122), .030, .010)], .012); s.line([h(.10, .20, -.19), h(.06, .38, -.20), h(0, .46, -.21)], .012, .006); return s
def tail(s):
    s.limb('Tail', [(0, .80, .94, .170, .175), (0, .95, .945, .130, .125), (0, 1.09, .915, .105, .098)], .05); s.limb('Tail2', [(0, 1.06, .92, .106, .100), (0, 1.20, .885, .086, .080), (0, 1.33, .84, .078, .072)], .03); s.limb('Club', [(0, 1.31, .845, .078, .072), (0, 1.42, .80, .085, .078)], .02)
def flesh():
    s = Sculpt(.03); trunk(s); legs(s); head(s); tail(s); s.under((0, 0, .004), (0, 0, -1), .012); return s
# ---- Stone ----------------------------------------------------------------------------------------------------------------------------
def seeds(body):
    r = np.random.default_rng(7); P = []; lean = []
    def lay(q): p, n = body.on(np.array(q), 9); P.extend(zip(p, n))
    q = []
    for i, y in enumerate(np.linspace(-.70, .92, 11)):
        c = V(0, y, np.interp(y, [-.7, 0, .5, .95], [.98, .86, .90, .95])); m = 9 if abs(y) < .75 else 7; off = (i % 2) * .5
        for j in range(m): a = radians(-112 + 224 * (j + off * .9) / (m - 1 + .9 * .5)); q.append(c + V(sin(a) * .62, r.uniform(-.02, .02), cos(a) * .62))
    for y, z in ((1.00, .94), (1.12, .91), (1.24, .87)): q += [V(0, y, z) + V(sin(a) * .2, 0, cos(a) * .2) for a in radians(1) * np.array([-125, -75, -25, 25, 75, 125])]
    for sg in (1, -1):
        for y, z in ((-.62, .92), (-.46, .98), (-.30, .94), (-.56, .76), (-.38, .76), (.40, .92), (.60, .98), (.74, .84), (.46, .74), (.62, .72)): q.append(V(sg * .75, y, z))
        for b, e in (('ForeL', 'FootL'), ('CalfL', 'HeelL')):
            for u in (.12, .42, .70):
                for a in (-.9, .0, .9): k = lerp(J(b), J(e), u) * (sg, 1, 1); q.append(k + V(sg * cos(a), -sin(a) * 1. - .25, 0) * .2)
    for sg in (1, -1): q += [h(sg * x, f, u) for x, f, u in ((.045, .0, .25), (.12, .02, .2), (.2, .0, .08), (.2, .04, -.05), (.045, .10, .22), (.12, .11, .2), (.2, .11, -.12), (.18, .24, -.03), (.16, .32, .02), (.045, .34, .2), (.11, .36, .10), (.14, .42, .0), (.08, .50, .06), (.14, .33, -.06), (.13, .42, -.07), (.03, .56, .08), (.20, -.06, .14), (.20, -.05, -.02))]
    q += [V(sg * x, 1.2, z) for sg in (1, -1) for x, z in ((.14, .80), (.26, .92), (.30, .70))]; lay(q); return np.array([p for p, n in P]), np.array([n for p, n in P])
def slabs(body, step):
    # Basalt cools into fitted blocks: every block a cell round its own seed, tipped up behind, with a worn edge and a deep joint.
    g = body.field(step, .09); X, N = seeds(body); r = np.random.default_rng(3); t = cKDTree(X); m = (g.g < .10) & (g.g > -.03); P = g.points()[m]; B_ = g.g[m]; w = P + .016 * np.stack([fbm(P * 8, 2, k) for k in (1, 2, 3)], 1); d, i = t.query(w, 3, workers=-1); a, b, c = X[i[:, 0]], X[i[:, 1]], X[i[:, 2]]
    side = lambda q: ((d[:, 1 if q is b else 2] ** 2 - d[:, 0] ** 2) / (2 * np.maximum(np.linalg.norm(q - a, axis=1), 1e-6))); e = np.minimum(side(b), side(c)); own = i[:, 0]; H = .014 + .020 * r.random(len(X)); limb = abs(X[:, 0]) > .30; H = np.where(limb & (X[:, 2] < .62), H * .55, H); z = X[:, 2]; H = H * np.interp(z, [.3, .7, 1.1], [.8, .9, 1.25]); hd = X[:, 1] < -.86; H = np.where(hd, .005 + .006 * r.random(len(X)), H)
    back = np.stack([.15 * np.sign(X[:, 0]), np.full(len(X), .85), -.45 * np.ones(len(X))], 1); back /= np.linalg.norm(back, axis=1, keepdims=True); up_ = ((w - a) * back[own]).sum(1); lie = (w - a); keel = np.abs((lie * np.cross(back[own], N[own])).sum(1)); q = H[own] + up_ * .26 - keel * .10 + .010 * fbm(P * 26, 4, 5) + .006 * fbm(P * 9, 2, 6); q = q - .020 * smooth(e, .030, .006) ** 2; reach = np.where(hd[own], .078, np.where(limb[own] & (z[own] < .62), .095, .150)); ey = np.min([np.linalg.norm(P - h(x, .214, .040), axis=1) for x in (.13, -.13)], 0); lip = abs((P - J('Skull')) @ HU + .10) + 9 * ((P - J('Skull')) @ HF < .05); reach = np.where(hd[own] & ((ey < .056) | (lip < .030) | ((P - J('Skull')) @ HF > .545)), -1, reach); D = np.maximum(np.maximum(B_ - q, -(B_ + .012)), np.maximum(.0045 - e, d[:, 0] - reach)); out = np.full(g.g.shape, step * 3, np.float32); out[m] = D
    return Grid(np.where(g.g < -.03, step * 2, out), g.org, step)
def shield():
    # Slabs standing in a fan from the back of the skull.
    s = Sculpt(.004); spikes = []; r = np.random.default_rng(8)
    for i, a in enumerate(radians(1) * np.array([-118, -82, -48, -16, 16, 48, 82, 118])):
        o = V(sin(a), 0, cos(a)); bk = unit(V(0, .62, 0) + o * 1.); l = .150 + .030 * cos(a) + r.uniform(-.012, .012); c = h(0, -.045, .0) + V(o[0] * .165, 0, o[2] * .145) + bk * l * .52; sd = unit(np.cross(bk, V(0, 1, 0))) if abs(o[0]) + abs(o[2]) > 0 else V(1, 0, 0); n = unit(np.cross(sd, bk)); w = .066
        s.box('Skull', c, (w, l * .60, .021), .012, axes=(sd, bk, n)); s.box('Skull', c + bk * l * .10 + n * .014, (w * .62, l * .42, .016), .010, axes=(sd, bk, n), k=.012); tp = c + bk * l * .56; spikes.append((tp, unit(bk + o * .15), .075 + .03 * cos(a), .027))
        for q in (-1, 1): s.limb(None, [(*(c + bk * l * .72 + sd * q * w * 1.05), .030, .06), (*(c + bk * l * .42 + sd * q * w * 1.12), .004, .06)], .004, wide=sd, op=1)
    return s, spikes
def gem(at, d, l, w, seed=0, root=.25):
    # A six-sided crystal: narrow worn edges, a leaning point.
    r = np.random.default_rng(int(seed) + 5000); d = unit(d); x = unit(np.cross(d, r.normal(size=3))); y = np.cross(d, x); at = np.asarray(at, float); A = np.sort((np.arange(6) + r.uniform(-.16, .16, 6)) * pi / 3); R = r.uniform(.84, 1.12, 6); lean = (x * r.uniform(-.3, .3) + y * r.uniform(-.3, .3)) * w; ring = []
    def hexa(z, k, off=0., bev=.10): return [at + d * z + off * lean + (x * (cos(a) * R[i] * (1 - t) + cos(A[(i + g) % 6]) * R[(i + g) % 6] * t) + y * (sin(a) * R[i] * (1 - t) + sin(A[(i + g) % 6]) * R[(i + g) % 6] * t)) * w * k for i, a in enumerate(A) for g, t in ((-1, bev), (1, bev))]
    s = r.uniform(.62, .76); v = hexa(-l * root, .80) + hexa(l * (s - .02), 1.) + hexa(l * (s + .015), .93) + hexa(l * .985, .10, 1., .3); n = 12; f = [(i * n + j, i * n + (j + 1) % n, (i + 1) * n + (j + 1) % n) for i in range(3) for j in range(n)] + [(i * n + j, (i + 1) * n + (j + 1) % n, (i + 1) * n + j) for i in range(3) for j in range(n)] + [(3 * n, 3 * n + j, 3 * n + j + 1) for j in range(1, n - 1)]; return np.array(v, np.float32), np.array(f, np.int32)
def clusters():
    out = []; r = np.random.default_rng(17)
    for i, (y, z, b) in enumerate(RIDGE):
        c = V(0, y, z - .05); big = (.40, .50, .46, .40, .30)[i]; m = [gem(c + (r.uniform(-.02, .02), 0, 0), (r.uniform(-.08, .08), .20 + .05 * i, 1), big, .062 + .012 * (i in (1, 2)), i * 20)]; k = 8
        for j in range(k): a = 2 * pi * j / k + r.uniform(-.25, .25); o = V(cos(a), sin(a) * .9, 0); l = big * r.uniform(.38, .78); m.append(gem(c + o * V(.085, .075, 0) + V(0, 0, -.035 * abs(cos(a))), V(cos(a) * .75, sin(a) * .55 + .22, 1), l, r.uniform(.026, .046), i * 20 + j + 1))
        for j in range(7): a = r.uniform(0, 2 * pi); m.append(gem(c + V(cos(a) * .135, sin(a) * .115, -.055 - .02 * abs(cos(a))), V(cos(a) * 1.3, sin(a), .8), r.uniform(.06, .12), r.uniform(.012, .020), i * 20 + j + 60))
        out.append(Piece('crystal', *joined(*m), MAT['crystal'], f'Crystal{i}', dense=.95))
    return out
def horns():
    s = Sculpt(.006); t = [h(0, .43, .06), h(0, .52, .16), h(0, .60, .29), h(0, .635, .42), J('HornTip')]; s.limb('Horn', [(*t[0], .105, .115), (*t[1], .080, .092), (*t[2], .056, .062), (*t[3], .032, .036), (*t[4], .007, .008)], .01, n=22); q = [h(0, .23, .10), h(0, .27, .19), h(0, .275, .27)]; s.limb('Skull', [(*q[0], .068, .075), (*q[1], .044, .048), (*q[2], .008, .008)], .01, n=12)
    c = curve(np.array(t), 24)
    for i in range(1, 9): p = c[i]; w = np.interp(i, [0, 9], [.115, .055]); s.line([p + V(-w, 0, .005 * (i % 3)), p + HF * w - V(0, 0, .02), p + V(w, 0, .006 * (i % 2)), p - HF * w + V(0, 0, .02), p + V(-w, 0, .005 * (i % 3))], .010, .0050 + .002 * (i % 2), sym=False)
    for x in (-.03, .02, .05): s.line([c[1] + HF * .09 + V(x, 0, 0), c[9] + HF * .05 + V(x * .6, 0, 0), c[16] + HF * .03 + V(x * .3, 0, 0)], .008, .005, sym=False)
    return s
GL = J('Skull') + V(0, .01, -.235)
def sac():
    # The lit gland: a pouch of thin skin hung between the jaws, gathered in pleats at its neck, heavy at the bottom, blood vessels standing on it.
    c = GL + V(0, -.028, -.030); s = Sculpt(.03).limb('Nape', [(*(c + V(0, .020, .070)), .098, .110), (*(c + V(0, .004, .010)), .104, .112), (*(c + V(0, -.012, -.052)), .090, .096), (*(c + V(0, -.020, -.092)), .050, .054)], .03); s.ball('Nape', c + V(.034, -.030, -.060), (.052, .050, .050), .03); s.ball('Nape', c + V(-.038, .010, -.052), (.050, .054, .046), .03)
    at = lambda a, z: s.on([c + V(cos(a) * .15, sin(a) * .16 - .01, z)])[0][0]
    for i in range(17): a = 2 * pi * i / 17 + .1 * sin(i * 2.3); s.line([at(a, .075), at(a + .05, .035), at(a + .10 * sin(i), -.010 - .016 * (i % 3))], .011, .0085, sym=False)
    for i in range(9): a = 2 * pi * i / 9 + .3; s.line([at(a, .030), at(a + .16, -.012), at(a + .05, -.050), at(a + .28, -.080)], .0050, -.0038, sym=False); s.line([at(a + .16, -.012), at(a + .36, -.040), at(a + .42, -.066)], .0036, -.0026, sym=False)
    for z in (-.022, -.056): s.line([at(a, z + .008 * sin(a * 3)) for a in np.linspace(0, 2 * pi, 15)], .012, .0045, sym=False)
    return s
def club():
    s = Sculpt(.015); r = np.random.default_rng(5); m = []; C_ = V(0, 1.58, .735); Q = 1.38
    for p, q in (((0, 0, .02), (.105, .165, .095)), ((.105, .03, -.005), (.105, .130, .082)), ((-.105, .03, -.005), (.105, .130, .082)), ((0, .15, -.03), (.085, .09, .070)), ((.05, -.11, .02), (.07, .08, .07)), ((-.05, -.11, .02), (.07, .08, .07))): s.ball('Club', C_ + V(*p) * Q, tuple(V(*q) * Q), .012)
    for i in range(16): a = r.uniform(0, 2 * pi); d = unit(V(cos(a), sin(a) * .8, r.uniform(-.7, .9))); s.under(C_ + d * V(.185, .245, .100) * Q, d, .004) if i < 13 else None
    for d, l, w in (((1, .25, .25), .19, .044), ((-1, .25, .25), .19, .044), ((.75, .9, .1), .17, .038), ((-.75, .9, .1), .17, .038), ((.45, .2, 1), .15, .036), ((-.45, .3, 1), .14, .034), ((0, 1, .25), .19, .044), ((.95, -.35, .35), .12, .028), ((-.95, -.35, .35), .12, .028), ((0, -.1, 1), .12, .030)): e = unit(V(*d)); m.append(gem(C_ + e * V(.13, .16, .06) * Q, e, l * 1.3, w * 1.35, int(l * 1000 + d[0] * 10 + 50)))
    return s, m
def hoofs():
    m = []
    for b, z in (('FootL', 1.), ('HeelL', .95)):
        p = J(b); g = V(p[0], p[1], 0); q = []
        for i, (x, y) in enumerate(TOES):
            # A broad nail, bedded in the toe under a rolled quick: arched across, flat down the front, worn off level where it meets the ground.
            d = unit(V(x * 1.1, y, 0)); sd = V(-d[1], d[0], 0); c = g + V(x, y, 0) * z * 1.12; f = unit(d + V(0, 0, .42)); A = (sd, unit(np.cross((0, 0, 1), sd)), (0, 0, 1.)); s = Sculpt(.006).ball(b, c + d * .006 * z + V(0, 0, .030), V(.054, .056, .072) * z, axes=A); s.under(c + d * .016 * z, -d, .010, 2); s.under(c + d * .050 * z + V(0, 0, .030), f, .016, 2); s.under(c + V(0, 0, .080) * z, unit(V(0, 0, 1) - d * .55), .010, 2); s.under((0, 0, .004), (0, 0, -1), .004, 2)
            for k in range(3): u = .030 + .016 * k; s.line(list(s.on([c + d * .055 + sd * w * .05 + V(0, 0, u - abs(w) * .010) for w in (-1, -.5, 0, .5, 1)])[0]), .006, .0022, sym=False)
            w0 = (-.020, .012, .022)[i]; s.limb(None, [(*(c + d * .060 + sd * w0 + V(0, 0, .000)), .0045), (*(c + d * .054 + sd * (w0 + .004) + V(0, 0, .030)), .0014)], .003, op=1, n=2); q.append(s)
        for s in q: m.append(Piece.of('hoof', s.field(.0042), MAT['nail'], 420, b, dense=1.1))
    return m + [p.mirrored() for p in m]
def teeth():
    a, b = [], []
    for sg in (1, -1):
        for i in range(7): f = .20 + i * .042; x = sg * np.interp(f, [.2, .5], [.088, .056]); a.append(swept([(*h(x, f, -.070), .017, .019), (*h(x, f, -.103), .0165, .018), (*h(x * .98, f, -.112), .010, .011)], 6, (1, 0, 0))); b.append(swept([(*h(x, f + .02, -.150), .017, .019), (*h(x, f + .02, -.121), .0165, .018), (*h(x * .98, f + .02, -.113), .010, .011)], 6, (1, 0, 0)))
    return [Piece('tooth', *joined(*a), MAT['tooth'], 'Skull'), Piece('tooth', *joined(*b), MAT['tooth'], 'Jaw')]
def build(size=2048, fine=.0078, layout=True):
    bd = flesh(); sh, sp = shield(); cl, cg = club(); g = bd.field(fine); ps = [Piece.of('hide', g, MAT['hide'], 15000, bd), Piece.of('slabs', slabs(bd, fine * .85), MAT['slab'], 15500, bd, least=.0005)]
    ps += [Piece.of('jaw', jaw().field(fine * .7), MAT['hide'], 1900, 'Jaw'), Piece.of('shield', sh.field(fine * .75), MAT['slab'], 3600, 'Skull', least=.002), Piece.of('horn', horns().field(fine * .7), MAT['horn'], 2600, lambda v: {'Horn': (v @ HF > J('Skull') @ HF + .335).astype(float), 'Skull': (v @ HF <= J('Skull') @ HF + .335).astype(float)}, dense=1.2), Piece.of('club', cl.field(fine * .8), MAT['slab'], 2400, 'Club'), Piece('crystal', *joined(*cg), MAT['crystal'], 'Club')]
    ps.append(Piece('spike', *joined(*[fang(p, d, l, w, (0, 0, 0), 7) for p, d, l, w in sp]), MAT['horn'], 'Skull')); ps.append(Piece.of('gland', sac().field(.0055), MAT['gland'], 1700, 'Nape', dense=1.1))
    for q in (1, -1): ps.append(Piece('eye', *orb(h(q * .117, .214, .040), unit(V(q * .85, -.6, .10)), .029, 16, 10), MAT['eye'], 'Skull', dense=1.6))
    # Young crystal breaking through wherever the blocks have parted: brow, shoulders, haunches, down the tail.
    r = np.random.default_rng(23); m = {}
    for p, b, d in [((.27, -.40, 1.22), 'Withers', (.8, .2, 1)), ((.35, -.14, 1.12), 'Withers', (.9, .2, .8)), ((.30, .20, 1.16), 'Spine', (.8, .2, 1)), ((.28, .52, 1.14), 'Croup', (.8, .3, 1)), ((.10, 1.02, 1.03), 'Tail', (.5, .4, 1)), ((.07, 1.2, .95), 'Tail2', (.5, .4, 1)), ((.46, -.60, 1.04), 'ShoulderL', (1, -.2, .7)), ((.44, .62, 1.05), 'HaunchL', (1, .3, .7)), (tuple(h(.10, .10, .135)), 'Skull', (.5, .1, 1))]:
        for sg in (1, -1):
            q, n = bd.on([V(*p) * (sg, 1, 1)]); e = unit(V(*d) * (sg, 1, 1))
            for j in range(4): o = V(*r.normal(0, .032, 3)); s = q[0] + o - n[0] * (o @ n[0]); m.setdefault(b if sg > 0 else other(b), []).append(gem(s, unit(e + r.normal(0, .35, 3)), r.uniform(.05, .13) * (1.2 if j == 0 else .8), r.uniform(.012, .022), len(m) * 10 + j + int(1000 * p[1])))
    ps += [Piece('crystal', *joined(*q), MAT['crystal'], b) for b, q in m.items()] + clusters() + hoofs() + teeth(); return Beast(NAME, B, ps, size, bd, .030, 6) if layout else ps
# ---- What it is made of ---------------------------------------------------------------------------------------------------------------
TEAL = srgb('2ff0d8')
_roots = np.array([(0, y, z) for y, z, b in RIDGE])
def _lit(m, cr): P = m['P']; d = cKDTree(_roots).query(P)[0]; return TEAL, np.clip(cr * smooth(d, .40, .12) * .7, 0, .8)
pitted = lambda m: mats.pit(m, .05, .5)
_st = mats.stone('565b62', '23262b', 'a2a7a8', 1.6, .9, _lit, '4f6a52', .3); _hd = mats.stone('54504b', '262322', '9d9488', .8, .35, None, None)
def hide(m):
    # Stone that has to bend: fine-scaled above, pale and pocked as pumice below.
    o = _hd(m); P, N = m['P'], m['N']; low = np.clip(smooth(-N[:, 2], -.15, .75) * smooth(P[:, 2], .30, .48) + smooth(P[:, 2], .62, .50) * smooth(abs(P[:, 0]), .36, .24), 0, 1) * smooth(P[:, 1], -1.05, -.80); n = fbm(P * 30, 4, 7); d1, d2 = cells(P * 34 * (1, 1, .8), 11); sc = smooth(d2 - d1, .30, .04); pore = smooth(cells(P * 62, 5)[0], .34, .12)
    c = mix(o['col'], mix(srgb('a08d74'), srgb('5e4f42'), np.clip(.4 + n * 1.1, 0, 1)), low * .9); c = mix(c, c * .42, np.clip(sc * .55 * (1 - low) + pore * low * .75 + mats.pit(m) * .5 + mats.grime(m, .4), 0, .9)); mud, mc = mats.mud(m, .20, '39322a'); o['col'] = mix(c, mc, mud * .8); o['H'] = o['H'] * .35 - .0022 * sc * (1 - low) - .0024 * pore * low; o['rough'] = np.clip(.72 + .12 * n + .1 * low, .4, .95); return o
def hornm(m):
    P = m['P']; n, big = fbm(P * 40, 4, 2), fbm(P * 11, 3, 1); g = fbm(P * (150, 150, 26), 3, 5); tip = smooth((P - J('Skull')) @ HU, .15, .48); c = mix(srgb('3b3834'), srgb('8f8676'), np.clip(tip * .8 + n * .5 + mats.edge(m) * .5, 0, 1)); c = mix(c, srgb('16130f'), np.clip(mats.pit(m) * .8 + mats.grime(m, .4) + smooth(big, .1, .4) * .3, 0, .9)); return dict(col=c * (1 + .2 * g)[:, None], rough=np.clip(.52 - .18 * mats.edge(m) + .12 * n, .2, .9), H=.0012 * g + .0008 * n)
def _foot(P):
    # How far a place on a crystal is from the stone it grows out of: height over the ridge, or, for the small ones elsewhere, over nothing in particular.
    d, i = cKDTree(_roots).query(P); return np.where(d < .62, np.maximum((P - _roots[i])[:, 2], 0) + .02, .06)
def gems(m):
    # Cut by its own growth: every face its own tone, flat and clean; inside, a lit core, and fracture planes that catch the light where they cross a face.
    P, N = m['P'], m['N']; e = .16 * mats.edge(m, .06, .7); lo = np.clip(m['ao'] * 1.2 - .15, 0, 1); k = np.round(N * 3.2) @ np.array([12.99, 78.23, 37.72]); tone = np.modf(np.abs(np.sin(k)) * 437.58)[0]; n = fbm(P * 9, 3, 2); fr = np.zeros(len(P)); r = np.random.default_rng(31); foot = smooth(_foot(P), .17, .0)
    for i in range(4): d = unit(r.normal(size=3) + V(0, 0, .8)); u = (P @ d) * (9 + 4 * i) + .35 * fbm(P * 5, 2, i); fr = np.maximum(fr, smooth(u - np.floor(u), .0, .55) * smooth(u - np.floor(u), 1., .96) * smooth(fbm(P * 6, 2, 20 + i), .02, .22))          # veils: planes inside it, dim on one side, ending clean
    haze = smooth(n, .0, .4) * .5; rim = np.clip(mats.edge(m, .06, .7), 0, 1); core = np.clip(1.15 - lo * .55 + haze * .5, 0, 1.3) * (.35 + .65 * tone)
    c = mix(srgb('03222b'), srgb('17727c'), np.clip(.02 + .62 * tone + haze * .30, 0, 1)); c = mix(c, srgb('2fa39f'), fr * .38); c = mix(c, srgb('7f9f98') * (.75 + .5 * np.clip(n + .3, 0, 1))[:, None], foot * .72); c = c * (1 - .42 * rim * (1 - foot))[:, None]; return dict(col=c, rough=np.clip(.06 + .08 * tone + .06 * fr + .34 * foot, .05, .5), H=.0003 * foot * n, glow=TEAL * np.clip(.012 + .085 * core * core * (1 - .65 * foot) + .07 * fr * (1 - foot) - .03 * rim, 0, .30)[:, None])
def gland(m):
    # Skin first, light second: brown and creased at the neck, thinning to a glow low down that the vessels cross dark.
    P = m['P']; q = P - GL - V(0, -.028, -.030); n, w = fbm(P * 38, 4, 2), fbm(P * (160, 160, 70), 3, 6); v = smooth(abs(fbm(P * 21, 3, 4)), .045, 0); thin = smooth(q[:, 2] + n * .03, .060, -.045); ridge = mats.edge(m, .08, .6); fold = mats.pit(m, .05, .5); c = mix(srgb('4a4038'), srgb('1f5a58'), np.clip(thin * .9 + n * .08, 0, 1)); c = mix(c, srgb('16302f'), np.clip(v * .6 + fold * .7 + ridge * thin * .25, 0, .9)); g = thin ** 1.6 * np.clip(.62 + n * .18 - v * .45 - ridge * .22 - fold * .35, .05, 1.1); return dict(col=c, rough=np.clip(.50 + .15 * w - .10 * thin, .25, .8), H=.0010 * v + .0007 * w, glow=TEAL * (g * .36)[:, None])
MAT = dict(hide=hide, slab=_st, crystal=gems, horn=hornm, nail=mats.stone('3a3835', '171513', '8a8478', .5, .4), tooth=mats.bone('a3957a', '4c3b28', 1.2), gland=gland, eye=mats.eye([h(.117, .214, .040), h(-.117, .214, .040)], [V(.85, -.6, .10), V(-.85, -.6, .10)], .0292, 'ffa73a', '6b4a2a', True, 1.1))
# ---- Its blows ------------------------------------------------------------------------------------------------------------------------
STRIKES = dict(
    Headbutt=dict(socket='HornTip', damage=18, reach=2.3, time=(.55, .20, .50), cooldown=.8, advance=.4, radius=.40, weight=1.3, stagger=.8, push=1.4, note='head drawn in, then driven forward'),
    Gore=dict(socket='HornTip', damage=22, reach=2.2, time=(.62, .18, .58), cooldown=1.6, advance=.3, radius=.38, weight=1.2, stagger=1., push=1.8, note='horn scrapes the floor and rips upward'),
    Charge=dict(socket='HornTip', damage=30, minimum=3.6, reach=8.5, time=(.75, .60, .70), cooldown=6., advance=6.5, radius=.55, weight=1.3, stagger=1.4, push=3., armor=40, blockable=False, note='paws the ground, then runs through whatever is there'),
    Tailsweep=dict(socket='ClubTip', damage=20, reach=2.6, time=(.60, .25, .55), cooldown=1.6, radius=.48, weight=1.5, stagger=1., push=2.2, flank=True, note='the club swung round at knee height'),
    Stomp=dict(socket='FootR', damage=17, reach=1.8, time=(.58, .12, .50), cooldown=1.4, advance=.2, radius=.46, weight=1., stagger=.7, push=.8, note='one forefoot, straight down'),
    Trample=dict(socket='FootL', damage=11, reach=1.9, time=(.55, .78, .60), cooldown=4., advance=1.1, radius=.50, weight=.8, stagger=.5, push=.8, armor=15, note='left, right, left, walking over it'),
    Quake=dict(socket='FootL', damage=26, reach=2.85, time=(.95, .15, .80), cooldown=5., radius=1.6, weight=.9, stagger=1.4, push=1.6, armor=35, blockable=False, note='rears up and brings down everything it weighs'),
    Bristle=dict(socket='Crystal2', damage=10, reach=1.7, time=(.60, .30, .55), cooldown=6., radius=1.45, weight=.8, stagger=.6, push=2., armor=60, note='sinks down and drives its crystals out'))
SPEED = 3.7
def rig():
    M = {'L': V(1, 1, 1), 'R': V(-1, 1, 1)}; limbs = {}
    for a, b, c in (('Shoulder', 'Fore', 'Foot'), ('Haunch', 'Calf', 'Heel')):
        for q in 'LR': limbs[c + q] = Limb(a + q, b + q, c + q, grip=(J(c + 'L') * (1, 1, 0) + (0, -.13, 0)) * M[q])
    st = {'Body': (0, .0, -.03), 'Croup': (2, 0, 0), 'Withers': (2, 0, 0), 'Nape': (8, 0, 0), 'Skull': (6, 0, 0), 'Tail': (-4, 0, 0), 'Tail2': (-6, 0, 0), 'Club': (-4, 0, 0), 'FootL': (.02, -.06, 0), 'FootR': (-.02, .03, 0)}
    R = Rig(B, limbs, [], 'Croup', st); k = .90; four = dict(HeelL=.0, FootL=.22, HeelR=.5, FootR=.72); bound = dict(HeelL=.0, HeelR=.12, FootL=.45, FootR=.58)
    dead = {'Body': (.05, .02, -.43), 'Croup': (0, 4, 20), 'Withers': (2, 5, 6), 'Nape': (11, 14, 4), 'Skull': (4, 10, 12), 'Jaw': (9, 0, 0), 'Tail': (-18, 14, -10), 'Tail2': (-6, 18, 0), 'Club': (6, 16, 0), 'FootL': (.40, -.42, .02), 'FootR': (-.42, -.30, .0), 'HeelL': (.44, -.12, .02), 'HeelR': (-.40, .20, .0), 'FootL.turn': (0, 40, 0), 'FootR.turn': (0, -50, 0), 'HeelL.turn': (0, 60, 0), 'HeelR.turn': (0, -65, 0)}
    rest = {q: (0, 0, 0) for q in st}; rest['Nape'] = (4, 0, 0); w = Walker(R, STRIKES, SPEED, k, 'Croup', 'Skull', (four, .70, .10, 22, .95), (bound, .46, .17, 34, .62), ('FootL', 'FootR'), chest='Withers', neck='Nape', jaw='Jaw', tail=('Tail', 'Tail2', 'Club'), rest=rest, dead=dead, heavy=1.7, bob=1.1, roll=1.1, gape=.7, look=.75, spine=('Spine',), gallop=.6, droop=.3); w.common(); C, go, v = R.clip, w.go, w.v; o = lambda x, y, z: v('Body', (x, y, z)); step = lambda n, *a: w.step(n, *a)
    wag = lambda *ks: {t: {float(a): (x * p, y * p, 0) for a, x, y in ks} for t, p in (('Tail', 1.), ('Tail2', .9), ('Club', .8))}
    a, q, e, L = w.T('Headbutt')
    go('Headbutt', {'Body': {a * .65: o(0, .22, -.02), a - .06: o(0, .22, -.05), a + q * .6: o(0, -.30, -.03), e + .05: o(0, -.32, -.05)}, 'Croup': {a * .65: (-3, 0, 0), a + q * .6: (4, 0, 0)}, 'Withers': {a * .65: (-6, 0, 0), a + q * .6: (5, 0, 0)}, 'Nape': {a * .65: (4, 0, 0), a + q * .6: (6, 0, 0), e + .06: (4, 0, 0)}, 'Skull': {a * .65: (34, 0, 0), a - .04: (36, 0, 0), a + q * .6: (14, 0, 0), e + .06: (10, 0, 0)}, 'Jaw': {a + q: (8, 0, 0)}, 'FootL': step('FootL', a - .12, a + q * .6, (0, -.30, 0), e + .16, .16, L - .02), 'FootR': step('FootR', a * .1, a * .45, (0, .12, 0), L - .18, .10, L - .01), **wag((a * .65, 6, 0), (a + q, -10, 0))})
    a, q, e, L = w.T('Gore')
    go('Gore', {'Body': {a * .7: o(.02, .12, -.07), a - .04: o(.02, .06, -.08), a + q * .8: o(-.02, -.30, .06), e + .08: o(-.02, -.28, .05)}, 'Croup': {a * .7: (6, 0, 3), a + q * .8: (-9, 0, -4), e + .1: (-8, 0, -4)}, 'Withers': {a * .7: (9, 8, 4), a + q * .8: (-10, -8, -4)}, 'Nape': {a * .7: (17, 10, 6), a - .04: (18, 10, 6), a + q * .8: (-20, -12, -6), e + .08: (-22, -14, -6)}, 'Skull': {a * .7: (8, 8, 10), a - .04: (9, 8, 10), a + q * .4: (4, 0, 0), a + q * .8: (-22, -14, -12), e + .08: (-24, -16, -12)}, 'Jaw': {a + q: (14, 0, 0)}, 'FootL': step('FootL', a - .08, a + q * .5, (0, -.28, 0), e + .2, .14, L - .02), **wag((a * .7, -6, -8), (e, 10, 12))})
    # The charge: a real gallop laid under the blow while it runs.
    a, q, e, L = w.T('Charge'); g = R.gait(bound, 7.5, .30, .40, .18, 34)
    def run(t):
        x = min(1., max(0., min((t - (a - .06)) / .08, (e + .12 - t) / .12))); x = x * x * (3 - 2 * x)
        if x <= 0: return {}
        u = ((t - a) / .30) % 1.; c = {n: p * x * (V(.7, .55, 1) if not n.endswith('.turn') else 1) for n, p in g(u).items()}; return {**c, 'Body': V(0, 0, .05 * wave(u, 1, .5)) * x, 'Croup': V(-7 * wave(u, 1, .9), 0, 0) * x, 'Withers': V(8 * wave(u, 1, .86), 0, 0) * x, 'Nape': V(-7 * wave(u, 1, .9), 0, 0) * x, 'Tail': V(9 * wave(u, 1, .1), 0, 0) * x, 'Tail2': V(9 * wave(u, 1, .2), 0, 0) * x}
    paw = {a * .12: v('FootR'), a * .22: v('FootR', (0, -.18, .16)), a * .32: v('FootR', (0, -.20, .0)), a * .44: v('FootR', (0, .16, .0)), a * .52: v('FootR', (0, .0, .16)), a * .62: v('FootR', (0, -.20, .0)), a * .74: v('FootR', (0, .16, 0)), a * .84: v('FootR', (0, .04, .06)), a * .93: v('FootR')}
    C('Charge', L, {'Body': {a * .5: o(0, .14, -.10), a - .06: o(0, .20, -.14), a + q * .2: o(0, -.12, -.06), e: o(0, -.14, -.05), e + .14: o(0, .16, -.10), e + .40: o(0, .04, -.05)}, 'Nape': {a * .5: (18, 0, 0), a: (22, 0, 0), a + q * .2: (18, 0, 0), e - .05: (16, 0, 0), e + .08: (-14, 0, 0), e + .3: (2, 0, 0)}, 'Skull': {a * .5: (24, 0, 0), a: (28, 0, 0), a + q * .2: (20, 0, 0), e - .05: (18, 0, 0), e + .08: (-16, 0, 0), e + .3: (4, 0, 0)}, 'Croup': {a - .06: (-3, 0, 0), a + .1: (5, 0, 0), e + .14: (-6, 0, 0)}, 'FootR': paw, 'FootL': {e + .06: v('FootL'), e + .14: v('FootL', (0, -.22, .02)), e + .36: v('FootL', (0, -.22, 0)), e + .5: v('FootL', (0, -.1, .08)), L - .04: v('FootL')}, 'Jaw': {a * .5: (10, 0, 0), e: (12, 0, 0)}}, run)
    a, q, e, L = w.T('Tailsweep')
    go('Tailsweep', {'Body': {a * .7: o(.10, -.04, -.05), a + q * .5: o(-.06, .06, -.04), e: o(-.12, .05, -.05)}, 'Croup': {a * .7: (0, 22, 3), a: (0, 24, 3), a + q * .5: (2, -8, 0), e: (2, -28, -4), e + .1: (1, -30, -4)}, 'Withers': {a * .7: (2, -12, 0), e: (2, 14, 0)}, 'Nape': {a * .7: (4, -18, 0), a + q * .5: (6, 22, 0), e: (6, 26, 0)}, 'Skull': {a * .7: (4, -14, 0), e: (4, 24, 0)}, 'Tail': {a * .7: (12, 34, 0), a: (14, 38, 0), a + q * .5: (12, 0, 0), e: (10, -40, 0), e + .1: (6, -42, 0)}, 'Tail2': {a * .7: (4, 30, 0), a + q * .2: (4, 40, 0), a + q * .6: (4, 8, 0), e: (4, -36, 0), e + .1: (0, -44, 0)}, 'Club': {a * .7: (-6, 22, 0), a + q * .25: (-6, 34, 0), a + q * .7: (-6, 14, 0), e: (-6, -28, 0), e + .1: (-4, -40, 0)}, 'HeelL': step('HeelL', a * .1, a * .5, (.10, .05, 0), e + .24, .08, L - .02), 'HeelR': step('HeelR', a - .04, a + q * .7, (-.12, -.06, 0), e + .14, .08, L - .10), 'FootR': step('FootR', a - .02, e, (.02, -.12, 0), e + .2, .07, L - .06)})
    a, q, e, L = w.T('Stomp')
    go('Stomp', {'Body': {a * .7: o(.08, .10, .04), a - .04: o(.07, .06, .06), a + q * .8: o(-.03, -.12, -.08), e + .1: o(-.03, -.12, -.10)}, 'Croup': {a * .7: (-6, 0, 3), a + q * .8: (4, 0, -2)}, 'Withers': {a * .7: (-8, 6, 5), a + q * .8: (6, -4, -3)}, 'Nape': {a * .7: (4, -6, 0), a + q * .8: (14, -6, 0)}, 'Skull': {a * .7: (14, -8, -6), a + q * .8: (2, -4, 0)}, 'FootR': {a * .2: v('FootR'), a * .7: v('FootR', (.04, -.16, .50)), a - .04: v('FootR', (.06, -.26, .54)), a + q * .8: v('FootR', (.12, -.44, 0)), e + .18: v('FootR', (.12, -.44, 0)), L - .14: v('FootR', (.06, -.2, .09)), L - .03: v('FootR')}, 'FootR.turn': {a * .2: (0, 0, 0), a * .7: (45, 0, 0), a - .04: (30, 0, 0), a + q * .7: (0, 0, 0)}, 'Jaw': {a * .7: (12, 0, 0), e: (4, 0, 0)}, **wag((a * .7, 8, -8), (e, -8, 4))})
    a, q, e, L = w.T('Trample'); hit = [a + .08, a + .40, e - .06]; bd, cr, wi, ft = {a * .7: o(0, .12, .04)}, {a * .7: (-8, 0, 0)}, {a * .7: (-8, 0, 0)}, {'FootL': {a * .2: v('FootL')}, 'FootR': {a + .10: v('FootR')}}
    for i, t in enumerate(hit):
        s = 1 if i % 2 == 0 else -1; n = 'FootL' if s > 0 else 'FootR'; y = -.10 - .10 * i; bd.update({t - .16: o(-.05 * s, y + .06, .05), t: o(.05 * s, y - .06, -.08)}); cr.update({t - .16: (-6, 0, -4 * s), t: (4, 0, 3 * s)}); wi.update({t - .16: (-8, -4 * s, -5 * s), t: (6, 3 * s, 4 * s)}); ft[n].update({t - .24 + .06 * (i == 0) * 0: v(n, (0, (-.12 if i == 2 else -.02), .08 if i else .12)), t - .11: v(n, (0, y - .10, .44)), t: v(n, (0, y - .18, 0)), t + .14: v(n, (0, y - .12, 0))})
    for n, s, t in (('FootL', 1, L - .10), ('FootR', -1, L - .26)): ft[n].update({t - .12: v(n, (0, -.24, .0)), t - .04: v(n, (0, -.12, .09)), t + .06: v(n)})
    go('Trample', {'Body': bd, 'Croup': cr, 'Withers': wi, **ft, 'Nape': {a * .7: (0, 0, 0), a + .1: (14, 6, 0), a + .4: (14, -6, 0), e: (14, 6, 0)}, 'Skull': {a * .7: (8, 0, 0), a + .1: (14, 0, 6), a + .4: (14, 0, -6), e: (14, 0, 6)}, 'Jaw': {a: (14, 0, 0), e: (10, 0, 0)}, **wag((a * .7, 8, 0), (a + .2, 0, 10), (e, 0, -10))})
    a, q, e, L = w.T('Quake')
    go('Quake', {'Body': {a * .25: o(0, .08, -.12), a * .72: o(0, .34, .14), a - .05: o(0, .30, .17), a + q * .7: o(0, -.08, -.14), e + .16: o(0, -.08, -.17), e + .40: o(0, -.04, -.06)}, 'Croup': {a * .25: (4, 0, 0), a * .72: (-36, 0, 0), a - .05: (-38, 0, 0), a + q * .7: (6, 0, 0), e + .16: (6, 0, 0)}, 'Withers': {a * .25: (6, 0, 0), a * .72: (-10, 0, 0), a - .05: (-12, 0, 0), a + q * .7: (10, 0, 0)}, 'Nape': {a * .25: (16, 0, 0), a * .72: (-6, 0, 0), a - .05: (4, 0, 0), a + q * .7: (8, 0, 0), e + .2: (8, 0, 0)}, 'Skull': {a * .72: (10, 0, 0), a - .05: (18, 0, 0), a + q * .7: (4, 0, 0)}, 'Jaw': {a * .5: (18, 0, 0), a: (22, 0, 0), e: (4, 0, 0)}, **{f'Foot{c}': {a * .28: v('Foot' + c), a * .72: v('Foot' + c, (s * -.04, .10, .80)), a - .05: v('Foot' + c, (s * -.04, -.06, .86)), a + q * .7: v('Foot' + c, (s * .03, -.30, 0)), e + .30: v('Foot' + c, (s * .03, -.30, 0)), L - .20 + .08 * (s < 0): v('Foot' + c, (0, -.14, .08)), L - .10 + .08 * (s < 0): v('Foot' + c)} for c, s in (('L', 1), ('R', -1))}, **{f'Foot{c}.turn': {a * .3: (0, 0, 0), a * .72: (50, 0, 0), a - .05: (35, 0, 0), a + q * .6: (0, 0, 0)} for c in 'LR'}, **wag((a * .72, 20, 0), (a - .05, 22, 0), (a + q, -14, 0), (e + .2, 6, 0))})
    a, q, e, L = w.T('Bristle'); fl = lambda s: {f'Crystal{i}': {a * .7: (4 * s, 0, 0), a + q * .3: ((-13, -7, 0, 7, 13)[i] * -1.2 * s, 0, 0), a + q * .6: ((-13, -7, 0, 7, 13)[i] * -.7 * s, 0, 0), e: ((-13, -7, 0, 7, 13)[i] * -1.1 * s, 0, 0)} for i in range(5)}
    go('Bristle', {'Body': {a * .7: o(0, .04, -.24), a - .03: o(0, .04, -.26), a + q * .3: o(0, 0, .10), e: o(0, 0, .06), e + .16: o(0, .02, -.08)}, 'Croup': {a * .7: (4, 0, 0), a + q * .3: (-4, 0, 3), a + q * .65: (-2, 0, -3), e: (-3, 0, 2)}, 'Withers': {a * .7: (10, 0, 0), a + q * .3: (6, 0, -3), a + q * .65: (7, 0, 3), e: (6, 0, -2)}, 'Nape': {a * .7: (12, 0, 0), a + q * .4: (24, 0, 0), e: (22, 0, 0)}, 'Skull': {a * .7: (8, 0, 0), a + q * .4: (22, 0, 0), e: (22, 0, 0)}, **fl(1), **wag((a * .7, -10, 0), (a + q * .3, 26, 0), (e, 22, 0))})
    # At its seam: head down, grinding ore between its teeth.
    f = lambda u: {'Jaw': V(6 + 6 * wave(u, 4), 7 * wave(u, 4, .25), 0), 'Skull': V(3 * wave(u, 2), 4 * wave(u, 1), 3 * wave(u, 2, .2)), 'Tail': V(0, 8 * wave(u, 1, .1), 0), 'Tail2': V(0, 10 * wave(u, 1, .22), 0), 'Club': V(0, 10 * wave(u, 1, .34), 0), 'Body': V(.01 * wave(u, 1), 0, -.008 * (1 + wave(u, 2)))}
    C('Feed', 2.4, None, f, loop=True, base={**rest, 'Body': (0, -.05, -.10), 'Withers': (12, 0, 0), 'Nape': (30, 0, 0), 'Skull': (8, 0, 0), 'FootL': (.05, -.14, 0), 'FootR': (-.05, .02, 0)}); return R
STAGE = dict(eye=V(-3.4, -4.2, 2.3), at=V(0, .05, .85), wide=4.4)
SHOTS = [((-3.0, -4.2, 2.2), (0, .02, .86), 3.35), ((-6, -.01, 1.3), (0, .05, .90), 3.6), ((0, -6, 1.5), (0, 0, .92), 2.6), ((-1.7, -2.9, 1.55), (0, -1.10, 1.02), 1.25), ((3.0, 4.4, 2.6), (0, .15, .85), 3.4), ((.8, 1.2, 6), (0, .05, .8), 3.7)]
FRONT = .35
