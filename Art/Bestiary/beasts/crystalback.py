# The Crystalback: what the seams have instead of cattle. A beast built to push: the weight before the middle, a hump of muscle to drive the head, legs like
# piers. Its back is roofed in slate that it grows itself, plate over plate from the neck to the club in rows that run its whole length; between the two
# rows along the spine the mineral it eats comes out again and stands there in beds. Under the jaw, behind folds of hide, is the organ it grinds the ore in.
from rocks import *
from walker import *
from biped import Steady
NAME = 'Crystalback'
B = {}
def bone(k, at, up=None, sym=False):
    B[k] = (V(*at), up)
    if sym: B[other(k)] = (V(*at) * (-1, 1, 1), other(up) if up and up[-1] == 'L' else up)
bone('Rig', (0, 0, 0)); bone('Croup', (0, .62, 1.00), 'Rig'); bone('Spine', (0, .26, 1.03), 'Croup'); bone('Withers', (0, -.20, 1.05), 'Spine'); bone('Nape', (0, -.60, 1.05), 'Withers'); bone('Skull', (0, -.90, .98), 'Nape'); bone('Horn', (0, -1.38, .97), 'Skull'); bone('HornTip', (0, -1.70, 1.36), 'Horn'); bone('Jaw', (0, -.95, .86), 'Skull')
bone('ShoulderL', (.33, -.50, .98), 'Withers', True); bone('ForeL', (.42, -.42, .59), 'ShoulderL', True); bone('FootL', (.41, -.52, .17), 'ForeL', True); bone('HaunchL', (.31, .56, .97), 'Croup', True); bone('CalfL', (.41, .43, .57), 'HaunchL', True); bone('HeelL', (.40, .62, .17), 'CalfL', True)
bone('Tail', (0, .84, .98), 'Croup'); bone('Tail2', (0, 1.08, .92), 'Tail'); bone('Club', (0, 1.32, .84), 'Tail2'); bone('ClubTip', (0, 1.74, .68), 'Club')
RIDGE = [(-.54, 1.36, 'Withers'), (-.24, 1.40, 'Withers'), (.06, 1.34, 'Spine'), (.36, 1.275, 'Spine'), (.64, 1.21, 'Croup')]
for i, (y, z, b) in enumerate(RIDGE): bone(f'Crystal{i}', (0, y, z - .03), b)
J = lambda k: B[k][0]
HF, HU = unit((0, -.965, -.26)), unit((0, -.26, .965)); HA = ((1, 0, 0), HF, HU)
def h(x, f, u): return J('Skull') + V(x, 0, 0) + HF * f + HU * u
GL = V(0, -.785, .855); GR = V(.180, .165, .205)          # the organ, within the neck, and how far it reaches
# ---- Flesh ----------------------------------------------------------------------------------------------------------------------------
def trunk(s):
    s.limb('Croup', [(0, .30, .88, .38, .36), (0, .55, .90, .375, .345), (0, .76, .93, .27, .26), (0, .90, .950, .165, .170)], .06); s.limb('Spine', [(0, .42, .86, .395, .365), (0, .18, .84, .435, .395), (0, -.06, .87, .435, .420)], .06); s.limb('Withers', [(0, .0, .87, .43, .425), (0, -.26, .91, .420, .450), (0, -.50, .95, .355, .405), (0, -.68, .955, .27, .32)], .06)
    s.limb('Withers', [(0, .06, 1.15, .20, .11), (0, -.22, 1.23, .22, .13), (0, -.46, 1.22, .20, .13), (0, -.68, 1.12, .15, .11)], .10); s.limb('Spine', [(0, .05, 1.14, .17, .10), (0, .40, 1.10, .15, .08)], .08); s.limb('Croup', [(0, .42, 1.10, .16, .09), (0, .74, 1.03, .13, .09)], .08)
    s.limb('Nape', [(0, -.54, .96, .27, .33), (0, -.70, .955, .235, .275), (0, -.88, .945, .195, .215)], .07); s.muscle('Nape', (.13, -.44, .80), (.12, -.90, .84), .095, .080, k=.05, bow=(.03, 0, -.01)); s.muscle('Nape', (.13, -.50, 1.18), (.10, -.86, 1.10), .085, .08, k=.05, bow=(.02, 0, .02))
    # The keel of the breast, the pouch behind the jaw, the sag of the belly.
    s.limb('Withers', [(0, -.72, .78, .10, .09), (0, -.56, .62, .15, .10), (0, -.34, .53, .18, .08)], .07); s.limb('Spine', [(0, -.22, .52, .23, .08), (0, .10, .485, .28, .085), (0, .34, .53, .23, .075)], .08); s.ball('Nape', (0, -.77, .735), (.165, .185, .125), .06)
    for y in (-.14, .02, .18, .34): s.line([(0, y, .40), (.20, y + .02, .44), (.36, y + .03, .58), (.43, y + .01, .72)], .040, .015)
    for i in range(5): y = -.12 + i * .125; s.limb('Spine', [(.34, y, 1.04, .024), (.43, y + .02, .87, .028), (.40, y + .035, .67, .018)], .040, sym=True)          # ribs under the hide
def legs(s):
    # Piers. The bones stand over one another; what is on them hangs in heavy skin that has slid down and lies in rings.
    a, b, c = J('ShoulderL'), J('ForeL'), J('FootL'); s.limb('ShoulderL', [(*(a + (-.02, .0, .06)), .185, .22), (*lerp(a, b, .5), .172, .200), (*b, .138, .152)], .05, sym=True)
    s.muscle('ShoulderL', (.27, -.32, 1.18), b + (.02, .055, .05), .155, .100, .45, .030, (0, 1, .3), (.060, .02, 0)); s.muscle('ShoulderL', (.27, -.62, 1.04), b + (.015, -.05, .03), .125, .100, .45, .028, (0, 1, .2), (.045, -.03, 0)); s.muscle('ShoulderL', (.30, -.16, 1.0), b + (0, .095, .02), .100, .08, .5, .03, (0, 1, 0), (.03, .03, 0))
    s.ball('ForeL', b + (.0, .105, .025), (.062, .055, .070), .03, sym=True); s.limb('ForeL', [(*b, .140, .150), (*lerp(b, c, .35), .136, .142), (*lerp(b, c, .75), .122, .126), (*c, .128, .132)], .03, sym=True)
    d, e, f = J('HaunchL'), J('CalfL'), J('HeelL'); s.limb('HaunchL', [(*(d + (-.03, 0, .02)), .190, .235), (*lerp(d, e, .5), .165, .205), (*e, .125, .140)], .05, sym=True)
    s.muscle('HaunchL', (.22, .34, 1.14), e + (.015, -.03, .06), .170, .105, .5, .030, (0, 1, .4), (.055, -.03, .0)); s.muscle('HaunchL', (.22, .76, 1.08), e + (.0, .085, .0), .150, .105, .4, .030, (0, 1, -.2), (.055, .045, 0)); s.ball('CalfL', e + (.0, -.060, .015), (.078, .058, .085), .025, sym=True)
    s.limb('CalfL', [(*e, .134, .150), (*lerp(e, f, .35), .124, .146), (*lerp(e, f, .78), .112, .120), (*f, .122, .126)], .03, sym=True); s.limb('CalfL', [(*(lerp(e, f, .45) + (0, .085, .02)), .034), (*(f + (0, .088, .035)), .046)], .025, sym=True)
    for bn, up, p, z in (('FootL', b, c, 1.), ('HeelL', e, f, .96)):
        g = V(p[0], p[1], 0); s.limb(bn, [(*p, .130 * z, .134 * z), (*(g + (0, -.01, .10)), .150 * z, .154 * z), (*(g + (0, -.02, .035)), .172 * z, .172 * z)], .03, sym=True); s.ball(bn, g + (0, .04, .035), V(.130, .110, .042) * z, .025, sym=True)
        for x, y in TOES: s.limb(bn, [(*(g + V(x * .60, y * .60, .095) * z), .060 * z, .062 * z), (*(g + V(x * .92, y * .92, .064) * z), .064 * z, .056 * z), (*(g + V(x * .98, y * .98, .034) * z), .062 * z, .036 * z)], .022, sym=True)
        r = np.random.default_rng(int(p[1] * 100) % 97)
        for u in (.22, .40, .56, .71, .86, 1.0): q = lerp(up, p, u); w = .165; s.line(list(s.on([q + V(cos(t) * w, sin(t) * w, .016 * sin(2 * t + u * 9) - .012 * sin(t)) for t in np.linspace(0, 2 * pi, 17)])[0]), .022, .011 + .005 * r.random())
        for x in (-.06, .06): s.line([g + V(x, -.21, .03), g + V(x * .9, -.17, .11), g + V(x * .5, -.12, .17)], .014, .010)
TOES = ((-.115, -.120), (.0, -.170), (.115, -.120))
def head(s):
    # A wedge: broad behind for the jaw's muscle, blunt before, everything on it leading into the root of the horn.
    S = 'Skull'; s.ball(S, h(0, .02, .02), (.200, .190, .160), .04, axes=HA); s.limb(S, [(*h(0, .06, .01), .188, .148), (*h(0, .22, .000), .164, .134), (*h(0, .36, -.012), .140, .120), (*h(0, .50, -.030), .122, .102), (*h(0, .590, -.060), .092, .070)], .04)
    s.ball(S, h(0, .43, .070), (.138, .150, .088), .05, axes=HA); s.ball(S, h(0, .565, .010), (.092, .075, .075), .04, axes=HA); s.ball(S, h(0, .20, .110), (.085, .095, .055), .04, axes=HA)
    s.muscle(S, h(.125, -.05, .08), h(.150, .16, -.14), .105, .075, .5, .03, (0, .8, .6), (.045, 0, 0))
    s.limb(S, [(*h(.092, .09, .118), .036), (*h(.150, .165, .098), .040, .032), (*h(.166, .245, .074), .032, .026), (*h(.138, .33, .050), .022)], .030, sym=True); s.limb(S, [(*h(.165, .10, -.020), .036), (*h(.170, .20, -.030), .038, .030), (*h(.142, .32, -.030), .028)], .030, sym=True)
    # The lips: thick, hanging over the lower jaw all the way back to the cheek. No tooth is seen while the mouth is shut.
    s.limb(S, [(*h(.150, .165, -.128), .036, .046), (*h(.138, .28, -.108), .038, .044), (*h(.116, .42, -.112), .036, .042), (*h(.074, .560, -.120), .034, .040), (*h(0, .630, -.118), .032, .044)], .022, sym=True); s.limb(S, [(*h(0, .640, -.070), .044, .050), (*h(0, .655, -.128), .030, .030)], .025)
    s.ball(S, h(.156, .222, .032), (.036, .037, .028), .008, axes=HA, op=1, sym=True)
    for g in (1, -1): s.limb(S, [(*h(.134, .268, .030 + g * .006), .009), (*h(.166, .248, .031 + g * .022), .011), (*h(.180, .216, .031 + g * .024), .012), (*h(.176, .180, .030 + g * .006), .010)], .006, sym=True)
    for i in range(3): s.line(list(s.on([h(.20, .262 + .018 * i - .01 * abs(t), .010 - .022 * i + t * .05) for t in (-1, -.5, 0, .5, 1)])[0]), .010, .007)
    s.ball(S, h(.088, .585, -.022), (.026, .032, .024), .010, axes=HA, op=1, sym=True); s.limb(S, [(*h(.052, .612, .004), .013), (*h(.092, .592, .016), .017), (*h(.116, .555, -.006), .013)], .012, sym=True)
    for i in range(4): s.line(list(s.on([h(x, .665 - .020 * i - abs(x) * .5, .20 - .06 * i - abs(x) * 1.1) for x in (-.13, -.07, 0, .07, .13)])[0]), .012, .007, sym=False)
    s.limb(None, [(*h(0, .16, -.134), .098, .010), (*h(0, .40, -.134), .084, .010), (*h(0, .62, -.142), .050, .008)], .008, op=1)
    # The throat: hide in heavy rings, and between the rings the slits it breathes the dust out of. The organ lies behind them.
    for i in range(5): s.line(list(s.on(ring_(-.648 - .0645 * i, 100))[0]), .034, -.013, sym=False)
    for i in range(4):
        p, n = s.on(ring_(-.680 - .0645 * i, 84 - 5 * (i % 2), 14 + 5 * i, 7))
        for d, r in ((-.004, .0145), (.016, .0125), (.034, .012), (.052, .014)): s.limb(None, [(*(q - m * d), r * (.35 + .65 * sin(pi * (k + .6) / 7.2) ** .7)) for k, (q, m) in enumerate(zip(p, n))], .005, op=1, sym=True)
def ring_(y, a1, a0=None, n=13):
    # A line about the lower neck, from one side to the other or (a0) on one side only.
    return [V(sin(radians(a)) * .30, y - .05 * cos(radians(a)), .90 - cos(radians(a)) * .30) for a in np.linspace(-a1 if a0 is None else a0, a1, n)]
def jaw():
    s = Sculpt(.02); S = 'Jaw'; s.limb(S, [(*h(.158, .040, -.128), .040, .070), (*h(.140, .17, -.188), .046, .058), (*h(.112, .34, -.200), .042, .050), (*h(.066, .500, -.192), .042, .048), (*h(0, .590, -.184), .042, .046)], .018, sym=True, wide=(1, 0, 0)); s.limb(S, [(*h(0, .10, -.195), .130, .034), (*h(0, .32, -.205), .105, .034), (*h(0, .52, -.196), .055, .030)], .03)
    for x in (-.09, .0, .09): s.ball(S, h(x, .48 - abs(x) * 1.2, -.232), (.034, .046, .022), .018, axes=HA)
    s.limb(S, [(*h(0, .16, -.150), .080, .018), (*h(0, .38, -.150), .065, .016), (*h(0, .50, -.150), .040, .010)], .012); s.line([h(.13, .20, -.225), h(.08, .40, -.238), h(0, .50, -.245)], .014, .009); s.line([h(.17, .10, -.19), h(.14, .30, -.21), h(.08, .47, -.215)], .012, .007); return s
def tail(s):
    s.limb('Tail', [(0, .80, .94, .190, .190), (0, .95, .940, .152, .145), (0, 1.09, .912, .122, .114)], .05); s.limb('Tail2', [(0, 1.06, .92, .122, .114), (0, 1.20, .885, .104, .096), (0, 1.33, .84, .096, .090)], .03); s.limb('Club', [(0, 1.31, .845, .096, .090), (0, 1.44, .80, .105, .095)], .02)
_F = []
def flesh():
    if not _F: s = Sculpt(.03); trunk(s); legs(s); head(s); tail(s); s.under((0, 0, .004), (0, 0, -1), .012); _F.append(s)
    return _F[0]
# ---- Slate ----------------------------------------------------------------------------------------------------------------------------
class Scute:
    # A plate of its own growing: sheets of slate, each a little smaller than the one under it and broken in its own way, so the edge goes up in steps; coped to the
    # beast's side, keeled if it is a great one, the hind edge thick and free. (x across, y toward the tail, z out)
    mat, dense = 'slate', 1.05
    def __init__(s, bone, c, A, w, l, t, seed, kind=0, keel=0., curve=1., tris=300, sheets=4, name='plate'): s.bone, s.c, s.A, s.w, s.l, s.t, s.seed, s.kind, s.keel, s.curve, s.tris, s.sheets, s.name = bone, c, A, w * 1.10, l * 1.09, t, seed, kind, keel, curve, tris, sheets, name
    def grid(s, step=None):
        step = min(step or .006, s.t / 4.5); w, l, t = s.w, s.l, s.t; r = np.random.default_rng(s.seed); k = s.seed * 1.37 + 3; H = np.array([w * 1.12, l * 1.12, t * 2.2]); e = np.abs(s.A).T @ H + step * 3; org = s.c - e; n = np.ceil(2 * e / step).astype(int) + 1
        P = np.stack(np.meshgrid(*[org[i] + np.arange(n[i]) * step for i in range(3)], indexing='ij'), -1).astype(np.float32); q = (P - s.c.astype(np.float32)) @ s.A.T.astype(np.float32); near = (np.abs(q) < H + step * 2).all(-1); p = q[near]; W = P[near]; x, y, z = p.T
        z = z + s.curve * .7 * (x * x) + s.curve * .25 * (np.minimum(y, 0) ** 2); n1 = np.stack([fbm(W * 8 + k, 3, i) for i in (1, 2)], 1); n2 = np.stack([fbm(W * 34 + k, 3, i) for i in (3, 4)], 1); u = lambda a=.07: r.uniform(-a, a)
        E = [((1, -.10 + u()), w), ((-1, -.10 + u()), w), ((u(), -1), l), ((.8, -1), (w + l) * .60), ((-.8, -1), (w + l) * .60)] + [[((.50 + u(), 1), l * .98), ((-.50 + u(), 1), l * .98), ((u(), 1), l * .95)], [((u(.10), 1), l * .92), ((1, .95 + u()), (w + l) * .60), ((-1, .95 + u()), (w + l) * .60)], [((.9 + u(), 1), l * .92), ((-.9 + u(), 1), l * .92)]][s.kind]
        if r.random() < .5: E.append(((r.choice([-1, 1]) * r.uniform(.6, 1.2), r.uniform(.5, 1.1)), (w + l) * r.uniform(.44, .52)))
        E = [(np.array(a) / np.linalg.norm(a), d / np.linalg.norm(a) if abs(a[0]) > .6 and abs(a[1]) > .6 else d) for a, d in E]; f = np.full(len(p), 9., np.float32); fresh = np.zeros(len(p), np.float32); top = 0; M = s.sheets; ks = s.keel * np.clip(1 - np.abs(x) / (w * .62), 0, 1) * np.clip(.55 + .6 * y / l, .15, 1.1)
        for j in range(M):
            ins = j * .155 * min(w, l) * r.uniform(.75, 1.2); o = np.array([r.uniform(-.05, .05) * w, -r.uniform(.0, .10) * l]) * (j > 0); D = np.full(len(p), -9., np.float32); a, b = (.012, .004) if j else (.006, .0035)
            for m, d in E: v = (x - o[0]) * m[0] + (y - o[1]) * m[1] - d + ins + r.uniform(-.02, .02) * w * (j > 0) + a * n1[:, j % 2] + b * n2[:, j % 2]; D = smax(D, v, .004)
            for _ in range(r.integers(1, 4)):          # bites out of the edge
                g = r.uniform(-2.2, 2.2) + pi / 2; e_ = np.array([cos(g), sin(g)]); d = min(dd / max(1e-3, m @ e_) for m, dd in E if m @ e_ > .05) - ins; R = r.uniform(.05, .13) * w * 1.6; c = e_ * (d + R * .55); bite = R - np.hypot(x - c[0], y - c[1]) + .5 * b * n2[:, 0]; fresh = np.where((bite > D) & (bite > -.006) & (z > top), 1., fresh); D = smax(D, bite, .004)
            top = top + t * (.42 if j == 0 else .62 / (M - 1)) * r.uniform(.8, 1.2); lid = z - top - ks * (.6 + .4 * j / max(1, M - 1)) - t * .20 * y / l - .0016 * n1[:, 0] - .0012 * n2[:, 1]; f = np.minimum(f, smax(D, lid, .0055 if j == 0 else .0022))
        f = smax(f, -z - t * .55, .005); crack = np.zeros(len(p), np.float32)
        if r.random() < .30: g = r.uniform(-.5, .5) + pi * (r.random() < .5); m = np.array([cos(g), sin(g)]); d = np.abs(x * m[0] + y * m[1] - r.uniform(-.3, .3) * w + .018 * n1[:, 1] + .004 * n2[:, 0]); L = np.clip(1 - (x * m[1] - y * m[0]) / l * r.choice([-1, 1]) * .9, 0, 1.6) / 1.6; f = np.maximum(f, np.minimum(.0055 * L ** .5 - d, f + t * .5 * (L > .1))); crack = smooth(d, .013, .004) * (L > .15)
        G = np.full(q.shape[:-1], step * 3, np.float32); G[near] = f; o = {}
        for a, b in (('fresh', fresh), ('crack', crack)): X = np.zeros(q.shape[:-1], np.float32); X[near] = b; o[a] = X
        return Grid(G, org.astype(np.float32), step), o
def plate(body, bone, q, w, l, t, seed, lift=13., yaw=0., back=(0, 1, -.12), kind=0, tris=300, keel=0., curve=1.0, sink=.1, sheets=4):
    # Laid on the hide, its hind edge standing over the front of the next.
    p, n = body.on([q], 12); p, n = p[0], n[0]; b = unit(np.asarray(back, float) - n * (np.asarray(back, float) @ n)); s = np.cross(b, n); a = radians(yaw); b, s = b * cos(a) + s * sin(a), s * cos(a) - b * sin(a); e = radians(lift); N, Bk = n * cos(e) - b * sin(e), b * cos(e) + n * sin(e); return Scute(bone, p + n * (t * (.55 - sink) + l * sin(e) * .55), np.stack([np.cross(Bk, N), Bk, N]), w, l, t, seed, kind, keel, curve, tris, sheets)
def tub(y): return V(0, y, np.interp(y, [-.7, 0, .5, .95], [.98, .88, .90, .95]))
def ray(y, a): a = radians(a); return tub(y) + V(sin(a) * .75, 0, cos(a) * .75)
own_ = lambda y: 'Withers' if y < -.06 else 'Spine' if y < .44 else 'Croup'
def plates(bd):
    R = []; k = 0
    for sg in (1, -1):
        m = lambda b: b if sg > 0 else other(b); g = lambda *v: V(sg * v[0], v[1], v[2]); r = np.random.default_rng(5 + sg)
        def put(b, q, w, l, t, **o): nonlocal k; k += 1; R.append(plate(bd, b, q, w, l, t, 100 + k * 7 + (sg < 0) * 500, **o))
        # The two rows beside the spine: the largest over the withers, smaller toward the tail. The next row lies half a plate behind, and so on down.
        for i, (y, w, l) in enumerate(((-.62, .120, .125), (-.42, .150, .150), (-.19, .165, .160), (.04, .160, .155), (.26, .150, .150), (.47, .140, .145), (.67, .118, .130), (.85, .092, .105))): put(own_(y), ray(y, sg * (29 + 2 * (i % 2))), w, l, .040, back=(sg * .10, 1, -.1), kind=0, tris=420, keel=.020)
        for i, (y, w, l) in enumerate(((-.70, .115, .115), (-.29, .150, .150), (-.06, .165, .160), (.16, .165, .160), (.37, .150, .150), (.80, .105, .115))): put(own_(y) if i else 'Withers', ray(y, sg * (60 + 2 * (i % 2))), w, l, .036, back=(sg * .06, 1, -.12), kind=1, tris=400, keel=.012)
        for i, (y, w, l) in enumerate(((-.16, .125, .130), (.05, .135, .140), (.25, .125, .130))): put(own_(y), ray(y, sg * 88), w, l, .030, back=(0, 1, -.1), kind=0, tris=300, lift=11)
        for i, y in enumerate((-.20, -.07, .06, .19, .31)): put(own_(y), ray(y, sg * (109 + 3 * (i % 2))), .080, .092, .022, back=(0, 1, -.05), kind=2, tris=170, lift=10, sheets=3)
        # Shoulder and hip carry shields of their own, three over one another: they ride on the leg, over the rows of the back.
        put(m('ShoulderL'), g(.80, -.44, .73), .125, .125, .028, back=(0, .20, -1), kind=0, tris=300, lift=10, curve=2.2); put(m('ShoulderL'), g(.8, -.46, .90), .160, .150, .036, back=(0, .45, -.9), kind=1, tris=420, lift=11, curve=1.6); put(m('ShoulderL'), g(.75, -.43, 1.12), .185, .185, .046, back=(sg * .02, .55, -.8), kind=0, tris=560, lift=10, keel=.022)
        put(m('ShoulderL'), g(.50, -.95, 1.02), .085, .110, .026, back=(sg * .5, .6, -.7), kind=2, tris=220, lift=10, curve=2, sheets=3)
        put(m('HaunchL'), g(.8, .47, .68), .115, .120, .028, back=(0, .15, -1), kind=0, tris=300, lift=10, curve=2.2); put(m('HaunchL'), g(.8, .54, .86), .150, .150, .036, back=(0, .4, -.9), kind=1, tris=420, lift=11, curve=1.5); put(m('HaunchL'), g(.75, .56, 1.08), .180, .180, .044, back=(sg * .02, .6, -.8), kind=0, tris=560, lift=10, keel=.020)
        for b, e in (('ForeL', 'FootL'), ('CalfL', 'HeelL')):          # greaves, the lower under the upper
            for u, w, l in ((.70, .082, .080), (.36, .094, .092), (.02, .104, .098)): q = lerp(J(b), J(e), u) + V(.13, -.26, 0); put(m(b), g(*q), w, l, .022, back=(0, 0, -1), kind=0, tris=200, lift=9, curve=3.4, sheets=3)
        # Neck: a collar in two courses.
        for y, a, w, l in ((-.79, 26, .110, .110), (-.78, 68, .105, .105)): put('Nape', V(0, y, .97) + V(sin(radians(a)) * sg, 0, cos(radians(a))) * .6, w, l, .030, back=(sg * .1, 1, .05), kind=0, tris=280, lift=13, keel=.010)
        # The skull's own: the flange behind the jaw, the brow.
        put('Skull', h(sg * .50, .015, .06), .090, .110, .030, back=tuple(-HF + HU * .20), kind=0, tris=300, lift=15, curve=1.5, sheets=3); put('Skull', h(sg * .16, .135, .40), .062, .110, .026, back=tuple(-HF + V(sg * .25, 0, 0)), kind=2, tris=260, lift=10, curve=2, sheets=3)
        for y, z, b, w, l in ((.95, 1.0, 'Tail', .090, .100), (1.10, .96, 'Tail', .080, .092), (1.23, .92, 'Tail2', .070, .082)): put(b, V(sg * .28, y, z + .16), w, l, .024, back=(sg * .05, 1, -.25), kind=0, tris=190, lift=11, curve=2.4, sheets=3); put(b, V(sg * .5, y + .02, z - .10), w * .85, l * .95, .020, back=(0, 1, -.2), kind=2, tris=150, lift=10, curve=2.4, sheets=3)
    R.append(plate(bd, 'Skull', h(0, .02, .5), .090, .140, .036, 901, 10, back=tuple(-HF), kind=0, tris=340, keel=.014))
    return R
def club():
    # What the tail ends in: four stones it has never been able to shed, grown together, and the stumps of crystal that broke on something.
    C_ = V(0, 1.58, .735); k = lambda at, half, r, s, **q: Rock('Club', C_ + V(*at), half, tilt(*r), s, 1.25, 6, .014, mat='slate', name='club', rough=1.1, flakes=7, bed=(.2, .3, 1), ledge=.006, rank=q.pop('rank', 1.), **{**dict(tris=640), **q})
    R = [k((.095, .02, .01), (.155, .215, .135), (6, 10, 14), 701, cracks=1), k((-.10, .05, .0), (.150, .225, .130), (-4, -12, -10), 702, tris=640), k((.01, -.14, .03), (.135, .120, .125), (10, 0, 5), 703, tris=440), k((0, .19, -.03), (.13, .11, .105), (-8, 5, 0), 704, tris=440)]; fit(R, .006); g = np.random.default_rng(9); S = []
    for d, l, w, e in (((1, .15, .45), .20, .052, 'broken'), ((-1, .30, .30), .23, .056, 'point'), ((.55, .5, 1), .17, .044, 'broken'), ((-.35, .1, 1), .20, .050, 'chisel'), ((.15, 1, .35), .19, .050, 'broken'), ((-.7, .9, .0), .15, .038, 'point'), ((.8, .95, .05), .13, .036, 'broken')): e_ = unit(V(*d)); S.append((C_ + e_ * V(.17, .20, .10), e_, l, w, int(g.integers(1e4)), e)); S += [(C_ + e_ * V(.17, .20, .10) + g.normal(0, .035, 3), unit(e_ + g.normal(0, .5, 3)), g.uniform(.04, .09), g.uniform(.010, .018), int(g.integers(1e4)), None) for _ in range(4)]
    return R, S
# ---- Mineral --------------------------------------------------------------------------------------------------------------------------
# Along the spine, bed by bed: (how high and thick the bed is, its great crystals as (to the side, along, lean to the side, lean back, length, width, end), how many of the second size, how many small)
BEDS = [((.085, .105, .040), [(.01, .0, .35, .20, .25, .050, 'broken'), (-.05, .05, -.60, .45, .20, .036, 'point')], 4, 16),
        ((.115, .130, .055), [(-.025, -.02, -.42, .12, .44, .074, 'point'), (.05, .03, .62, .34, .37, .058, 'broken'), (-.01, .10, -.05, .95, .30, .044, 'point')], 7, 24),
        ((.120, .140, .060), [(.030, .01, .30, .42, .60, .090, 'point'), (-.060, -.02, -.62, .26, .42, .076, 'broken'), (.05, -.08, .45, -.30, .26, .048, 'chisel'), (-.03, .11, -.25, 1.0, .33, .048, 'point')], 8, 28),
        ((.105, .125, .048), [(-.02, .02, -.30, .50, .31, .080, 'broken'), (.055, -.02, .75, .30, .33, .050, 'point'), (-.05, -.06, -.8, -.1, .19, .040, 'chisel')], 6, 22),
        ((.080, .100, .036), [(.0, .02, .30, .65, .22, .044, 'point'), (-.045, -.03, -.65, .3, .15, .034, 'broken')], 4, 15)]
def mineral(bd):
    out = []; g = np.random.default_rng(21)
    for i, ((y, z, b), ((w, l, t), big, mid, small)) in enumerate(zip(RIDGE, BEDS)):
        bn = f'Crystal{i}'; o = bd.on([V(0, y, z + .1)], 12)[0][0]; s = Sculpt(.030)
        for _ in range(11): a = g.uniform(0, 2 * pi); k = sqrt(g.random()); q = bd.on([o + V(cos(a) * w * k * .9, sin(a) * l * k * .95, .05)])[0][0]; s.ball(bn, q + V(0, 0, t * .25), V(.036, .040, .030) * g.uniform(.8, 1.35) * (1.25 - .5 * k), .022)
        s.ball(bn, o, (w * .8, l * .85, t), .03); f = s.field(.006); z_ = np.abs(f.g) < .04; P = f.points()[z_]; c1, _ = cells(P * 46, 3); f.g[z_] += .010 * (np.clip(c1, 0, .8) - .45) + .010 * fbm(P * 22, 4, i); bed = Piece.of('bed', f, MAT['crust'], 900, bn, dense=1.); out.append(bed)
        S = [(o + V(x, dy, t * .35), unit(V(lx, ly, 1)), L, W, int(g.integers(1e4)), e) for x, dy, lx, ly, L, W, e in big]; far_ = max(q[2] for q in S)
        for _ in range(mid): a = g.uniform(0, 2 * pi); k = g.uniform(.55, .95); L = far_ * g.uniform(.24, .62); S.append((o + V(cos(a) * w * k, sin(a) * l * k, t * (.35 - .3 * k)), unit(V(cos(a) * .85 * k, sin(a) * .7 * k + .2, 1) + g.normal(0, .12, 3)), L, L * g.uniform(.13, .22), int(g.integers(1e4)), None))
        T = []
        for _ in range(small): a = g.uniform(0, 2 * pi); k = g.uniform(.5, 1.12); q = bd.on([o + V(cos(a) * w * k, sin(a) * l * k, .05)])[0][0]; L = g.uniform(.030, .095) * (1.3 - .6 * k); T.append((q + V(0, 0, t * .5 * (1.12 - k)), unit(V(cos(a) * k, sin(a) * k, .75) + g.normal(0, .25, 3)), L, L * g.uniform(.20, .34), int(g.integers(1e4)), None))
        ROOTS.append((*o, w)); out += [clump('crystal', S, MAT['crystal'], bn, 1.), clump('crystallet', T, MAT['crystal'], bn, 1., 0)]
    # Where the plates have parted it comes through in small: over a shoulder, a hip, at the root of the tail. Not everywhere, and not the same on both sides.
    for q, b, n, k in (((.40, -.30, 1.35), 'Withers', (.7, .3, 1), 9), ((-.46, .30, 1.20), 'Spine', (-.9, .3, .8), 8), ((.62, .70, 1.10), 'HaunchL', (1, .3, .6), 7), ((-.62, -.60, 1.12), 'ShoulderR', (-1, -.2, .6), 8), ((-.10, .90, 1.3), 'Croup', (-.2, .4, 1), 7)):
        p = bd.on([V(*q)])[0][0]; T = [(bd.on([p + g.normal(0, .034, 3)])[0][0], unit(V(*n) + g.normal(0, .30, 3)), g.uniform(.05, .15) * (1.25 if j == 0 else .8), g.uniform(.013, .026), int(g.integers(1e4)), None) for j in range(k)]; ROOTS.append((*p, .042)); out.append(clump('crystallet', T, MAT['crystal'], b, 1., 0))
    return out
ROOTS = []
# ---- Horn, nails, the organ ------------------------------------------------------------------------------------------------------------
def horns():
    t = [(*h(0, .385, .03), .092), (*h(0, .43, .13), .108), (*h(0, .53, .22), .090), (*h(0, .625, .33), .064), (*h(0, .665, .44), .038), (*J('HornTip'), .010)]; q = [(*h(0, .15, .10), .080), (*h(0, .185, .165), .066), (*h(.004, .21, .225), .046), (*h(.012, .215, .275), .030)]
    return [horn_piece('horn', horn(t, 20, 26, (1, 0, 0), None, 3, .10, 60, .12, 1.7), MAT['horn'], lambda v: {'Horn': (v @ HF > J('Skull') @ HF + .40).astype(float), 'Skull': (v @ HF <= J('Skull') @ HF + .40).astype(float)}, 1.2), horn_piece('horn', horn(q, 13, 10, (1, 0, 0), .93, 6, .08, 36, .12, 1.4), MAT['horn'], 'Skull', 1.2)]
def hoofs():
    m = []
    for b, z in (('FootL', 1.), ('HeelL', .96)):
        p = J(b); g = V(p[0], p[1], 0)
        for i, (x, y) in enumerate(TOES):
            d = unit(V(x * 1.0, y, 0)); sd = V(-d[1], d[0], 0); c = g + V(x, y, 0) * z * 1.10; f = unit(d + V(0, 0, .45)); A = (sd, unit(np.cross((0, 0, 1), sd)), (0, 0, 1.)); s = Sculpt(.006).ball(b, c + d * .010 * z + V(0, 0, .034), V(.066, .064, .084) * z, axes=A); s.under(c + d * .014 * z, -d, .010, 2); s.under(c + d * .058 * z + V(0, 0, .034), f, .016, 2); s.under(c + V(0, 0, .092) * z, unit(V(0, 0, 1) - d * .55), .010, 2); s.under((0, 0, .004), (0, 0, -1), .004, 2)
            for k in range(3): u = .032 + .018 * k; s.line(list(s.on([c + d * .064 + sd * w * .06 + V(0, 0, u - abs(w) * .010) for w in (-1, -.5, 0, .5, 1)])[0]), .007, .0028, sym=False)
            w0 = (-.024, .014, .026)[i]; s.limb(None, [(*(c + d * .070 + sd * w0), .0070), (*(c + d * .062 + sd * (w0 + .005) + V(0, 0, .034)), .0018)], .003, op=1, n=2); m.append(Piece.of('hoof', s.field(.005), MAT['nail'], 360, b, dense=1.05))
    return m + [p.mirrored() for p in m]
def organ():
    # Two lobes and what binds them, wet and dark, lit from inside. It fills the lower neck; the hide lies on it.
    s = Sculpt(.030); s.ball('Nape', GL + V(.075, .0, -.010), GR * (.62, 1, .95), .03); s.ball('Nape', GL + V(-.078, .012, .0), GR * (.60, .97, .96), .03); s.ball('Nape', GL + V(0, .0, -.05), GR * (.6, .9, .85), .03)
    for i in range(9): y = -.15 + i * .036; s.line(list(s.on([GL + V(sin(a) * .25, y + .014 * sin(3 * a + i), -cos(a) * .25) for a in np.linspace(-1.9, 1.9, 13)])[0]), .016, .009, sym=False)
    return s
def teeth():
    a, b = [], []
    for sg in (1, -1):
        for i in range(6): f = .20 + i * .050; x = sg * np.interp(f, [.2, .5], [.100, .066]); a.append(swept([(*h(x, f, -.085), .024, .026), (*h(x, f, -.124), .023, .025), (*h(x * .98, f, -.132), .016, .017)], 6, (1, 0, 0))); b.append(swept([(*h(x, f + .024, -.176), .024, .026), (*h(x, f + .024, -.142), .023, .025), (*h(x * .98, f + .024, -.134), .016, .017)], 6, (1, 0, 0)))
    return [Piece('tooth', *joined(*a), MAT['tooth'], 'Skull'), Piece('tooth', *joined(*b), MAT['tooth'], 'Jaw')]
def build(size=2048, fine=None, layout=True):
    fine = fine or (.0078 if layout else .010); ROOTS.clear(); bd = flesh(); g = bd.field(fine); cl, cs = club(); ps = [Piece.of('hide', g, MAT['hide'], 17000, bd), Piece.of('jaw', jaw().field(.0062), MAT['hide'], 1900, 'Jaw')]
    ps += mineral(bd) + made(plates(bd), MAT, .0056 if layout else .0072) + made(cl, MAT, .0085) + [clump('crystallet', cs, MAT['crystal'], 'Club', .9)] + horns() + hoofs() + teeth() + [Piece.of('organ', organ().field(.007), MAT['organ'], 1100, 'Nape', dense=.9)]
    for q in (1, -1): ps.append(Piece('eye', *orb(h(q * .150, .222, .031), unit(V(q * .85, -.6, .06)), .029, 16, 10), MAT['eye'], 'Skull', dense=1.6))
    print('  ', sum(len(p.f) for p in ps), 'triangles', {k: sum(len(p.f) for p in ps if p.name.rstrip('0123456789') == k) for k in sorted({p.name.rstrip('0123456789') for p in ps})}); return Beast(NAME, B, hollow(ps), size, bd, .030, 6) if layout else ps
# ---- What it is made of ---------------------------------------------------------------------------------------------------------------
SEA = srgb('58c9ae')
def rooted(P): R = np.array(ROOTS, np.float32) if ROOTS else np.array([(0, y, z, .1) for y, z, b in RIDGE], np.float32); return np.min([np.linalg.norm(P - r[:3], axis=1) / r[3] for r in R], 0)
def veins(P, k=1.):
    # Threads of mineral: a few thick ones that run from bed to bed, finer ones that leave them.
    x = P + .035 * np.stack([fbm(P * 6, 3, i) for i in (71, 72, 73)], 1); a, b = np.abs(fbm(x * 3.1 * (1, .55, 1), 3, 74)), np.abs(fbm(x * 8, 3, 75)); return smooth(a, .018 * k, .003), smooth(b, .014 * k, .002) * smooth(a, .16, .02)
def seam(m, o):
    P = m['P']; n, fine = fbm(P * 14, 4, 76), fbm(P * 80, 3, 77); d = rooted(P); near = smooth(d + .8 * n, 3.4, 1.2); v, w = veins(P); t = np.clip(v * (.35 + .65 * near) + w * near * .8, 0, 1); c = o['col']; c = mix(c, mix(srgb('b9b4a2'), srgb('7f9d8d'), near), t * .80); cr = smooth(d + .7 * n + .3 * fine, 1.75, 1.05); c = mix(c, mix(srgb('8fa392'), srgb('3f6a60'), np.clip(.5 + fine + n, 0, 1)), cr * .85); o['col'] = np.clip(c, .01, .55); o['H'] = o['H'] + .0014 * t + .0022 * cr * (1 + fine); o['rough'] = np.clip(o['rough'] - .15 * t, .3, .98); o['glow'] = SEA[None] * (.10 * cr * smooth(m['ao'], .45, .1))[:, None]
def crusty(m):
    P = m['P']; n, fine = fbm(P * 30, 4, 2), fbm(P * 110, 3, 3); c = mix(srgb('77857a'), srgb('2c4640'), np.clip(.5 + n + (1 - m['ao']) * .6, 0, 1)); c = mix(c, srgb('b8b8a4'), np.clip(mats.edge(m, .08, .8) * .7 + smooth(fine, .2, .5) * .3, 0, .9)); return dict(col=c, rough=np.clip(.72 + .2 * fine, .4, .95), H=.0016 * n + .0010 * fine, glow=SEA[None] * (.13 * smooth(m['ao'], .50, .12) * np.clip(.6 + n, 0, 1))[:, None])
def hide(m):
    # Skin that has to bend: elephant-thick, cracked into small scale along its folds, clay-coloured; softer and paler below, where a blade gets in.
    P, N, ao = m['P'], m['N'], m['ao']; n, big, fine = fbm(P * 26, 4, 7), fbm(P * 5, 3, 8), fbm(P * 130, 3, 9); d1, d2 = cells(P * 40 * (1, 1, .7) + .5 * np.stack([n, n, n], 1), 11); sc = smooth(d2 - d1, .20, .02); e1, e2 = cells(P * 15, 12); wr = smooth(e2 - e1, .10, .01) * smooth(big, -.2, .2)
    low = np.clip(smooth(-N[:, 2], -.05, .70) * smooth(P[:, 2], .32, .48) * smooth(np.abs(P[:, 0]), .42, .22), 0, 1) * smooth(P[:, 1], -1.0, -.75); c = mix(srgb('57493b'), srgb('2f2822'), np.clip(.45 + .7 * big + .4 * n, 0, 1)); c = mix(c, mix(srgb('8f7961'), srgb('5e4a3b'), np.clip(.45 + n, 0, 1)), low * .85); c = c * (1 - .42 * sc * (1 - .6 * low) - .35 * wr)[:, None]; e = mats.edge(m, .10, .7); c = mix(c, srgb('8d7d68'), e * .35); c = mix(c, srgb('16110d'), np.clip(mats.pit(m, .06, .6) * .7 + mats.grime(m, .5), 0, .92)); du = smooth(N[:, 2] + .3 * n, .4, .9) * .35; c = mix(c, srgb('77705f'), du); mud, mc = mats.mud(m, .26, '2e261d'); c = mix(c, mc, mud * .8)
    q = (P - GL) / GR; r = np.linalg.norm(q, axis=1); lit = smooth(r + .10 * n, 1.42, 1.05) * smooth(P[:, 2], .98, .82); deep = smooth(ao, .62, .20) * lit; c = mix(c, srgb('5a4a40'), lit * .4)
    return dict(col=np.clip(c, .008, .5), rough=np.clip(.74 + .10 * fine - .12 * low - .10 * e, .4, .95), H=-.0016 * sc * (1 - .5 * low) - .0022 * wr + .0006 * fine, glow=mix(SEA, srgb('9a6a48'), smooth(ao, .30, .75))[...] * np.clip(.16 * deep + .012 * lit, 0, .3)[:, None])
def organs(m):
    P = m['P']; q = P - GL; n, f = fbm(P * 34, 4, 2), fbm(P * 120, 3, 3); v = smooth(np.abs(fbm(P * 20, 3, 4)), .05, .0); c = mix(srgb('1d4a45'), srgb('0d2422'), np.clip(.5 + n + .5 * v, 0, 1)); g = np.clip(.60 + 1.1 * n + .35 * fbm(P * 9, 2, 8) - .70 * v, .04, 1.3) * smooth(q[:, 2], .16, -.05); return dict(col=c, rough=np.clip(.22 + .2 * f, .12, .5), H=.0010 * v + .0004 * f, glow=SEA[None] * (.20 * g ** 1.6)[:, None])
MAT = dict(hide=hide, slate=stone('4a4e50', '25282a', '8f9290', '5e6668', '55534c', bed=.12, lichen=.12, runs=.35, damp=.35, tone=.16, glow=seam, dust='7c786a'), crust=crusty, crystal=glass('051a18', '16443e', '6f8f82', '4fc4a8', power=.17, reach=.24, frost=.42, clear=.9, rough=.33, scum='7f8a78'), organ=organs, horn=hornskin('2a2620', '5d5344', 'a39a84', '14110d'), nail=hornskin('2b2620', '4a4236', '7d725d'), tooth=mats.bone('a3957a', '4c3b28', 1.2), eye=mats.eye([h(.150, .222, .031), h(-.150, .222, .031)], [V(.85, -.6, .06), V(-.85, -.6, .06)], .0292, '8a5520', '33261a', True, .35))
def nailed(f):
    def g(m): P = m['P']; m = dict(m); m['grown'] = np.clip(1 - P[:, 2] / .11, 0, 1) * .9; m['worn'] = smooth(P[:, 2], .05, .0) * .6; return f(m)
    return g
MAT['nail'] = nailed(MAT['nail'])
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
    R = Steady(B, limbs, [], 'Croup', st); k = .90; four = dict(HeelL=.0, FootL=.22, HeelR=.5, FootR=.72); bound = dict(HeelL=.0, HeelR=.12, FootL=.45, FootR=.58)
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
