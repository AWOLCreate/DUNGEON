# His body: the man of human.py made old, strong and drowned, cut off at the hips, and sculpted. Everything here is in a man's metres and in the pose he is bound in.
import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'sculpt'))
from human import *
from scipy.spatial import cKDTree
from math import *
E_ = 'expression/units/caucasian/'
MAN = {'head/head-triangular': .25, 'head/head-scale-vert-incr': .30, 'head/head-fat-decr': .9, 'head/head-age-incr': .9, 'head/head-back-scale-depth-decr': .2,
       'forehead/forehead-temple-decr': .9, 'forehead/forehead-trans-backward': .25, 'forehead/forehead-nubian-incr': .5, 'eyebrows/eyebrows-trans-down': .9, 'eyebrows/eyebrows-trans-forward': .55, 'eyebrows/eyebrows-angle-up': .75,
       'eyes/l-eye-push1-in': .8, 'eyes/l-eye-push2-in': .8, 'eyes/l-eye-bag-incr': 1., 'eyes/l-eye-bag-out': .6, 'eyes/l-eye-scale-incr': .9, 'eyes/l-eye-corner1-down': .8, 'eyes/l-eye-corner2-up': 1.0,
       'cheek/l-cheek-bones-incr': 1., 'cheek/l-cheek-volume-decr': 1.1, 'cheek/l-cheek-inner-decr': 1.1, 'cheek/l-cheek-trans-up': .4,
       'nose/nose-hump-incr': .6, 'nose/nose-scale-vert-incr': .3, 'nose/nose-scale-depth-incr': .25, 'nose/nose-point-down': .2, 'nose/nose-flaring-incr': .6, 'nose/nose-width1-decr': .4, 'nose/nose-nostrils-width-incr': .4,
       'mouth/mouth-angles-down': .8, 'mouth/mouth-scale-horiz-incr': .8, 'mouth/mouth-upperlip-volume-decr': .6, 'mouth/mouth-lowerlip-volume-decr': .2, 'mouth/mouth-laugh-lines-in': 1.,
       'chin/chin-prominent-incr': .3, 'chin/chin-height-incr': .2, 'chin/chin-bones-incr': .8, 'chin/chin-width-decr': .3, E_ + 'eyebrows-left-down': 1.0, E_ + 'eye-left-slit': .35, E_ + 'nose-compression': .5, E_ + 'mouth-depression': .4,
       'neck/neck-scale-horiz-incr': .8, 'neck/neck-scale-depth-incr': .6, 'neck/neck-scale-vert-decr': .3, 'torso/torso-vshape-incr': .7, 'torso/torso-muscle-pectoral-incr': 1., 'torso/torso-muscle-dorsi-incr': .6, 'torso/measure-shoulder-dist-incr': .35, 'torso/torso-scale-depth-incr': .5, 'stomach/stomach-tone-incr': 1.,
       'arms/l-upperarm-muscle-incr': 1., 'arms/l-upperarm-shoulder-muscle-incr': 1., 'arms/l-lowerarm-muscle-incr': 1., 'hands/l-hand-scale-incr': .9, 'hands/l-hand-fingers-length-incr': .6}


def man():
    h = Human(); h.macro(old=.55, muscle=1, weight=.45, races=dict(caucasian=.45, african=.30, asian=.25), ideal=1, tall=.5); [h.add(n, k) for n, k in MAN.items()]; return h


def ramp01(x, a, b): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def curve(p, n=26):
    # An even walk along a smooth line through p.
    p = np.asarray(p, float)
    if len(p) == 2: return p[0] + (p[1] - p[0]) * np.linspace(0, 1, n)[:, None]
    q = np.concatenate([[2 * p[0] - p[1]], p, [2 * p[-1] - p[-2]]]); out = []
    for i in range(1, len(q) - 2):
        t = np.linspace(0, 1, 13)[:, None]; a, b, c, d = q[i - 1:i + 3]; out.append(.5 * ((2 * b) + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3)[:-1 if i < len(q) - 3 else None])
    o = np.concatenate(out); s = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(o, axis=0), axis=1))]); return np.stack([np.interp(np.linspace(0, s[-1], n), s, o[:, k]) for k in range(o.shape[1])], 1)


class Chisel:
    # Lines drawn on the skin and pressed in or raised, by true distance over the surface. h gathers what each point moves along its normal.
    def __init__(s, v, n, h): s.v, s.n = v, n; s.h = np.zeros(len(v), np.float32); s.arm = {}; s.tree = cKDTree(v); s.H = h; s.pull = np.zeros_like(v)
    def front(s, x, z): k = np.flatnonzero((abs(s.v[:, 0] - x) < .009) & (abs(s.v[:, 2] - z) < .009) & (s.n[:, 1] < .15)); return s.v[k[s.v[k, 1].argmin()]] if len(k) else np.array([x, -.1, z])
    def back(s, x, z): k = np.flatnonzero((abs(s.v[:, 0] - x) < .009) & (abs(s.v[:, 2] - z) < .009) & (s.n[:, 1] > -.15)); return s.v[k[s.v[k, 1].argmax()]] if len(k) else np.array([x, .1, z])
    def on(s, p): return s.v[s.tree.query(p)[1]]
    def limb(s, a, b, fr, t, ang, r0=.03):
        # A place on an arm: t of the way from a to b, ang degrees round from fr (toward the thumb side is plus).
        d = (b - a) / np.linalg.norm(b - a); fr = fr - d * (fr @ d); fr /= np.linalg.norm(fr); sd = np.cross(d, fr); o = fr * cos(radians(ang)) + sd * sin(radians(ang)); c = a + (b - a) * t; w = s.v - c; k = np.flatnonzero((abs(w @ d) < .012) & (np.linalg.norm(w, axis=1) < .11)); 
        if not len(k): return c + o * r0
        q = w[k] - np.outer(w[k] @ d, d); q /= np.maximum(np.linalg.norm(q, axis=1, keepdims=True), 1e-6); return s.v[k[(q @ o).argmax()]]
    def line(s, pts, w, deep, sharp=.4, fade=.5, mirror=True, smooth=True, side=None, taper=(1, 1)):
        # w: half width of the valley; deep > 0 presses in; sharp: how much of it is a narrow crease down the middle.
        p = curve(pts, max(8, 6 * len(pts)))
        for m in ((1, -1) if mirror else (1,)):
            q = (p * (m, 1, 1)).astype(np.float32); lo, hi = q.min(0) - 3 * w, q.max(0) + 3 * w; k = np.flatnonzero(((s.v > lo) & (s.v < hi)).all(1))
            if not len(k): continue
            a, d = q[:-1], np.diff(q, axis=0); l = np.maximum((d * d).sum(1), 1e-12); x = s.v[k][:, None] - a[None]; t = np.clip((x * d[None]).sum(2) / l, 0, 1); e = np.sqrt(((x - t[..., None] * d[None]) ** 2).sum(2)); i = e.argmin(1); j = np.arange(len(k)); r = e[j, i]; u = (i + t[j, i]) / len(d); f = np.clip(np.sin(pi * np.clip(u * .94 + .03, 0, 1)), 0, 1) ** fade * (taper[0] + (taper[1] - taper[0]) * u); g = (1 - sharp) * np.exp(-(r / w) ** 2) + sharp * np.exp(-(r / (w * .34)) ** 2)
            if side is not None: f = f * side(s.n[k])
            s.h[k] -= deep * f * g
        return s
    def lump(s, at, r, high, mirror=True, axes=None):
        # A soft swelling: r one radius or three (along axes, else x, y, z).
        for m in ((1, -1) if mirror else (1,)):
            c = np.asarray(at, float) * (m, 1, 1); w = s.v - c
            if axes is not None: A = np.asarray(axes, float) * (m, 1, 1); w = w @ A.T
            d = np.sqrt(((w / np.asarray(r)) ** 2).sum(1)); k = d < 1; s.h[k] += (high * (1 - d[k] ** 2) ** 2).astype(np.float32)
        return s


def muscles(c, J):
    F, B, L = c.front, c.back, c.line; P = lambda g, *q: [g(*a) for a in q]
    # Chest: the two plates, their split at the breastbone, the collarbones over them, the hollow of the throat.
    L(P(F, (.012, .885), (.010, .83), (.012, .77), (.016, .715)), .013, .0065, .35); L(P(F, (.014, .712), (.055, .690), (.112, .688), (.165, .712), (.215, .752), (.250, .792)), .016, .0095, .45, taper=(.8, 1.1)); L(P(F, (.118, .905), (.165, .885), (.215, .850), (.255, .808)), .014, .0085, .45)
    L(P(F, (.045, .893), (.090, .888), (.135, .893)), .014, .0060, .2); L(P(F, (.014, .902), (.060, .912), (.110, .922), (.165, .936)), .0085, -.0075, .25, fade=.35); c.lump(F(0, .892), .020, -.0085, False); c.lump(F(.095, .775), (.085, .06, .062), .0065); c.lump(F(.110, .725), (.055, .05, .038), .0040); c.lump(F(.108, .712), .0055, .0022)
    for i in range(5): L(P(F, (.020, .862 - .030 * i), (.090, .848 - .024 * i), (.190, .838 - .012 * i)), .006, .0011, .5)            # the fibres of the plate, fanned toward the arm
    # Belly: the arch of the ribs, the paired blocks, the line down the middle, the slips at the ribs, the flank and its V.
    L(P(F, (.006, .690), (.040, .672), (.078, .630), (.112, .580)), .012, .0060, .3); L(P(F, (0, .690), (0, .62), (0, .55), (0, .505)), .009, .0070, .45, mirror=False, fade=.3); L(P(F, (0, .470), (0, .42), (0, .36)), .008, .0040, .4, mirror=False)
    for z, d in ((.648, .0062), (.592, .0066), (.535, .0056)): L(P(F, (.004, z), (.034, z - .006), (.066, z + .008)), .0085, d, .45, fade=.35)
    L(P(F, (.070, .676), (.076, .610), (.076, .540), (.068, .470), (.050, .400)), .013, .0082, .35); [c.lump(F(.036, z), (.034, .04, .026), .0042) for z in (.674, .620, .563, .505)]
    for i in range(4): z = .668 - .034 * i; L([F(.128 + .004 * i, z - .026), F(.160 + .002 * i, z - .004), c.on((.200 - .006 * i, -.035, z + .024)), c.on((.205 - .008 * i, .010, z + .040))], .0085, .0062, .45)
    L(P(F, (.148, .505), (.140, .455), (.108, .405), (.062, .355)), .014, .0085, .4); L([F(.150, .515), c.on((.165, -.02, .500)), c.on((.165, .04, .492))], .012, .0050, .3); c.lump(F(.120, .545), (.038, .06, .05), .0055)
    # Back: the furrow of the spine between two cords, the shoulder blades, the great wedge of the lats.
    L(P(B, (0, .930), (0, .84), (0, .72), (0, .60), (0, .47)), .014, .0100, .3, mirror=False, fade=.3); L(P(B, (.034, .70), (.036, .60), (.034, .50)), .016, -.0060, .1); [c.lump(B(0, .925 - .034 * i), .010, .0030, False) for i in range(13)]
    L(P(B, (.072, .880), (.066, .82), (.080, .755), (.112, .715)), .015, .0080, .3); L(P(B, (.062, .885), (.120, .905), (.190, .925)), .010, -.0060, .2); L(P(B, (.115, .712), (.165, .745), (.215, .785)), .014, .0062, .35); L(P(B, (.004, .650), (.040, .730), (.075, .800)), .011, .0045, .4); L(P(B, (.030, .500), (.085, .570), (.140, .660), (.185, .730)), .013, .0045, .3); c.lump(B(.115, .82), (.05, .05, .07), .0040); c.lump(B(.150, .690), (.05, .05, .07), .0060)
    # Neck: the two cords to the breastbone, the windpipe, the slope of the shoulders.
    for q, w, d in ((((.064, .004, 1.030), (.050, -.036, .988), (.031, -.055, .942), (.011, -.062, .900)), .0095, -.0052), (((.060, .0, 1.000), (.058, -.030, .955), (.050, -.040, .912)), .008, -.0022), (((.044, -.050, .992), (.031, -.062, .958), (.017, -.062, .922)), .008, .0040), (((.074, .008, .985), (.073, -.016, .950), (.074, -.026, .922)), .011, .0045)): L([c.on(p) for p in q], w, d, .15 if d < 0 else .35, fade=.4)
    c.lump(c.on((0, -.09, .968)), (.013, .03, .014), .0055, False); [L([c.on((0, -.09, .950 - .011 * i)), c.on((.013, -.08, .949 - .011 * i))], .0035, .0016, .3) for i in range(4)]
    # Arms.
    S, El, W, fr = J['S'], J['E'], J['W'], J['W'] - J['E']; U = lambda t, a: c.limb(S, El, fr, t, a); G = lambda t, a: c.limb(El, W, -(El - S), t, a); lat = -1 if np.cross(El - S, fr)[0] < 0 else 1
    out = 90 * J['lat']
    L([U(-.02, out * .30), U(.18, out * .42), U(.34, out * .66), U(.47, out * .98)], .013, .0080, .4, fade=.35); L([U(.02, out * 1.75), U(.18, out * 1.62), U(.34, out * 1.32), U(.47, out * 1.02)], .013, .0072, .4, fade=.35); L([U(-.05, out * .72), U(.12, out * .78), U(.32, out * .92)], .009, .0040, .4); L([U(-.05, out * 1.28), U(.12, out * 1.22), U(.32, out * 1.06)], .009, .0040, .4)
    L([U(.44, out * .74), U(.60, out * .82), U(.78, out * .80), U(.95, out * .70)], .011, .0072, .4); L([U(.30, -out * .80), U(.50, -out * .86), U(.72, -out * .82), U(.93, -out * .66)], .012, .0072, .4); L([U(.38, 4), U(.55, 2), U(.72, 0)], .007, .0024, .5); c.lump(U(.58, 0), (.034, .034, .034), .0062); c.lump(U(.74, 0), (.028, .028, .028), .0030)
    L([U(.30, 180), U(.48, 180), U(.62, 180)], .009, .0050, .4); L([U(.52, out * 1.42), U(.66, 180 * J['lat'] * .93), U(.66, 180), U(.66, -out * 1.72), U(.54, -out * 1.48)], .010, .0052, .4); c.lump(U(.44, out * 1.55), (.034, .034, .040), .0056); c.lump(U(.46, -out * 1.55), (.034, .034, .040), .0044)
    # Forearm: the long muscle from above the elbow to the thumb, the bone's edge behind, cords at the wrist, veins.
    L([U(.80, out * .62), G(.10, -out * .30), G(.35, -out * .22), G(.62, -out * .10)], .010, .0050, .4); L([G(.02, 180), G(.30, 176), G(.60, 172), G(.88, 170)], .009, .0048, .4); L([G(.08, out * .95), G(.35, out * .92), G(.65, out * .80)], .010, .0042, .4); L([G(.10, -out * 1.35), G(.35, -out * 1.30), G(.62, -out * 1.2)], .010, .0040, .4)
    for a in (-14, 6, 22): L([G(.62, a), G(.80, a * .8), G(1.0, a * .7)], .0045, -.0022, .2)
    for q in (((.30, 34), (.44, 22), (.60, 30), (.78, 16), (.95, 26)), ((.42, -30), (.56, -18), (.70, -28), (.90, -14))): L([U(*x) for x in q], .0036, -.0017, .3, fade=.3)
    for q in (((.05, 20), (.20, 34), (.34, 22), (.52, 36), (.72, 28), (.92, 40)), ((.18, -30), (.36, -16), (.55, -30), (.80, -20)), ((.34, 22), (.44, 2), (.55, -12))): L([G(*x) for x in q], .0036, -.0019, .3, fade=.3)
    # Gills: four long cuts under the arm, each with a lip that lies over the next.
    for i in range(3): z = .772 - .040 * i; a = [c.on((.150 - .006 * i, -.10, z - .050)), c.on((.185 - .008 * i, -.055, z - .022)), c.on((.205 - .010 * i, -.005, z - .006)), c.on((.205 - .010 * i, .040, z - .012))]; L(a, .0062, .0105, .75, fade=.6); L([q + (0, 0, .0085) for q in a], .0055, -.0034, .1)
    return c


def lines_of_age(c):
    # The face: what the targets leave smooth.
    F, L, on = c.front, c.line, c.on
    for k in range(4): z = 1.181 + .0145 * k; L([F(-.056 + .004 * k, z - .004), F(-.034, z + .0035), F(-.013, z + .0005), F(0, z - .0028), F(.013, z + .0005), F(.034, z + .0035), F(.056 - .004 * k, z - .004)], .0034, .0021 - .0002 * k, .55, mirror=False, fade=.45)
    L([F(.0062, 1.131), F(.0100, 1.147), F(.0125, 1.163)], .0032, .0019, .45); L([F(-.0085, 1.1265), F(0, 1.1245), F(.0085, 1.1265)], .0022, .0017, .5, mirror=False); L([F(-.0085, 1.1195), F(0, 1.1175), F(.0085, 1.1195)], .0020, .0013, .5, mirror=False)
    e = c.J['eye']; 
    for a, l in ((.62, .022), (.30, .026), (-.02, .027), (-.34, .024)): x0 = e[0] + .0185; z0 = e[2] + .001 + .005 * a; L([F(x0, z0), F(x0 + l * .5, z0 + l * .45 * a), F(x0 + l * .95, z0 + l * a)], .0021, .0014, .55, fade=.4, taper=(1, .5))
    L([F(.018, 1.1115), F(.030, 1.1030), F(.046, 1.1050), F(.056, 1.1120)], .0030, .0024, .5); L([F(.020, 1.1035), F(.032, 1.0955), F(.047, 1.0985)], .0028, .0016, .5)
    L([F(.0175, 1.0800), F(.0275, 1.0660), F(.0350, 1.0480), F(.0375, 1.0300)], .0052, .0042, .45); L([F(.047, 1.0850), F(.054, 1.0600), F(.050, 1.0350)], .0060, .0034, .3); L([on((.066, -.09, 1.075)), on((.070, -.085, 1.050)), on((.064, -.085, 1.026))], .0050, .0024, .3)
    L([F(.0290, 1.0280), F(.0330, 1.0140), F(.0310, 1.0010)], .0036, .0028, .5); L([F(-.018, 1.0170), F(0, 1.0195), F(.018, 1.0170)], .0036, .0024, .4, mirror=False)
    for i in range(3): L([on((.0, -.10, .985 - .014 * i)), on((.030, -.08, .987 - .014 * i)), on((.056, -.04, .996 - .014 * i))], .0032, .0014, .5, fade=.3)
    return c


ARM = ('upperarm', 'lowerarm', 'wrist', 'metacarpal', 'finger'); FACE = ('head', 'jaw', 'eye', 'levator', 'oculi', 'orbicularis', 'oris', 'risorius', 'special', 'temporalis', 'tongue')
def parts(M):
    # What each point belongs to, as a few plain numbers that can be carried down to the texture.
    b = M.human.bones; g = lambda *k: M.on['w'][:, [i for i, x in enumerate(b) if x.startswith(k)]].sum(1); s = lambda k: M.on['w'][:, [i for i, x in enumerate(b) if x.startswith(ARM) and x.endswith(k)]].sum(1)
    return np.stack([g(*FACE), g('neck'), g(*ARM), g('lowerarm', 'wrist', 'metacarpal', 'finger'), g('wrist', 'metacarpal', 'finger'), g('finger'), M.on['down'], s('.L') - s('.R')], 1)


def sculpt(level=3):
    # The finished surface, fine, and the cage it was grown from laid back upon it (its own points are the first of the fine ones).
    M = cage(); v = M.v; k = (M.on['down'] < .16) & (v[:, 2] < .52) & (M.on['w'][:, [i for i, b in enumerate(M.human.bones) if b.startswith(ARM)]].sum(1) < .01); e = np.concatenate([np.stack([M.f[:, i], M.f[:, (i + 1) % 4]], 1) for i in range(4)]); deg = np.bincount(e.ravel(), minlength=len(v)); w = (ramp01(v[:, 2], .53, .47) * ramp01(M.on['down'], .17, .10) * k * np.where(v[:, 1] > -.03, 1, .35))[:, None]
    for _ in range(26): a = np.stack([np.bincount(e.ravel(), v[e[:, ::-1].ravel(), j], len(v)) for j in range(3)], 1) / np.maximum(deg, 1)[:, None]; v = v + (a - v) * w * .7
    M.v = v; H = M.human; hv = H.v; J = {k: np.array(H.joint('joint-l-' + n, hv)) for k, n in dict(S='shoulder', E='elbow', W='hand', eye='eye').items()}; d = (J['E'] - J['S']) / np.linalg.norm(J['E'] - J['S']); fr = J['W'] - J['E']; fr = fr - d * (fr @ d); J['lat'] = 1 if np.cross(d, fr) @ np.array((1, 0, 1.)) > 0 else -1
    X = Mesh(M.v, M.f, M.t, M.ft, part=parts(M), around=M.on['around']); X.isle = M.isle
    for _ in range(level): X = X.finer()
    X.isle = np.tile(M.isle, 1) if not level else np.repeat(M.isle, 4 ** level)
    X.v = X.v.astype(np.float32); n = X.n.astype(np.float32); c = Chisel(X.v, n, H); c.J = J; muscles(c, J); lines_of_age(c); X.smooth_v = X.v.copy(); X.v = X.v + n * c.h[:, None]; M.v = X.v[:len(M.v)].astype(np.float64); return M, X, J


# ---- The cage: MakeHuman's own quads down to the hips, no ears, then one long tail grown from the loop that is left ----------------
class Mesh:
    # Points, quads, and corners in texture space. 'on' carries anything per point (weights, where it lies along the tail ...).
    def __init__(s, v, f, t, ft, **on): s.v, s.f, s.t, s.ft, s.on = np.asarray(v, np.float64), np.asarray(f, np.int32), np.asarray(t, np.float64), np.asarray(ft, np.int32), on
    def finer(s):
        n = len(s.v); v, f, t, ft = smooth_quads(s.v, s.f, s.t, s.ft); return Mesh(v, f, t, ft, **{k: spread(x, s.f, len(v)) for k, x in s.on.items()})
    @property
    def n(s): return normals(s.v, s.f)


def _edges(f):
    from collections import defaultdict
    ef, vv = defaultdict(list), defaultdict(set)
    for i, q in enumerate(f):
        for a in range(4): x, y = int(q[a]), int(q[(a + 1) % 4]); ef[(min(x, y), max(x, y))].append(i); vv[x].add(y); vv[y].add(x)
    return ef, vv
def _loop(ef, vv, a, b):
    l = [a, b]
    while len(l) < 400:
        a, b = l[-2:]; fs = set(ef[(min(a, b), max(a, b))]); c = [x for x in vv[b] if x != a and not fs & set(ef[(min(b, x), max(b, x))])]
        if len(vv[b]) != 4 or len(c) != 1: return None
        if c[0] == l[0]: return l
        l.append(c[0])
def _side(f, ef, ring, seed):
    # Faces reached from 'seed' without stepping over the ring.
    wall = {(min(a, b), max(a, b)) for a, b in zip(ring, ring[1:] + ring[:1])}; got = np.zeros(len(f), bool); go = [seed]; got[seed] = True
    while go:
        q = f[go.pop()]
        for a in range(4):
            e = (min(q[a], q[(a + 1) % 4]), max(q[a], q[(a + 1) % 4]))
            if e in wall: continue
            for j in ef[e]:
                if not got[j]: got[j] = True; go.append(j)
    return got


HIP, EAR = 4317, (12355, 12353)      # one point on the loop he is cut at; an edge of the loop an ear stands on
TAIL = [(0, .000, .415), (0, -.012, .28), (0, -.010, .15), (0, .045, .03), (0, .17, -.075), (0, .36, -.150), (0, .62, -.185), (0, .92, -.205), (0, 1.24, -.222), (0, 1.56, -.236), (0, 1.86, -.246)]      # where it runs in the pose he is bound in
GIRTH = ([0, .05, .12, .20, .32, .48, .66, .82, .93, 1], [.150, .166, .180, .180, .152, .108, .070, .042, .028, .022], [.108, .134, .160, .168, .150, .114, .080, .056, .046, .044])      # half its width and half its height, along it
RINGS = 58


def _layout(M):
    # Where each island goes: sheet 0 the man (head large), sheet 1 (u from 2 on) the tail. The islands keep MakeHuman's own seams.
    from scipy.sparse import coo_matrix; from scipy.sparse.csgraph import connected_components
    e = np.concatenate([np.stack([M.ft[:, i], M.ft[:, (i + 1) % 4]], 1) for i in range(4)]); n = len(M.t); k, l = connected_components(coo_matrix((np.ones(len(e)), (e[:, 0], e[:, 1])), (n, n)), False); t = M.t; M.isle = np.zeros(len(M.f), np.int8)
    def put(i, name, x, y, sc, rot=False):
        q = l == i; a = t[q]; lo, hi = a.min(0), a.max(0); a = np.stack([(a[:, 1] - lo[1]), (hi[0] - a[:, 0])], 1) if rot else a - lo; t[q] = a * sc + (x, y); M.isle[l[M.ft[:, 0]] == i] = name
    big = []
    for i in range(k):
        a = t[l == i]; lo, hi = a.min(0), a.max(0); c = (lo + hi) / 2
        if lo[0] >= 1.9: M.isle[l[M.ft[:, 0]] == i] = 7
        elif c[0] > .64 and hi[1] > .7: put(i, 0, .004, .004, 1.40, True)
        elif hi[1] > .9: put(i, 2, .004, .528, 1.0)
        elif c[0] > .75 and hi[1] < .2: put(i, 1, .948, .440, .30)
        elif c[0] < .1: put(i, 3, .948, .400, .35)
        elif c[0] < .2: put(i, 5, .972, .400, .35)
        elif c[0] < .56: put(i, 4, .757, .530, 1.22)
        else: put(i, 6, .757, .766, 1.22)


def cage(h=None):
    h = h or man(); v = h.v.astype(np.float64); k = h.part('body'); f, ft = h.f[k], h.ft[k]; ef, vv = _edges(f); W = h.weights(len(v)); mid = [j for j in vv[HIP] if v[j, 0] > .002 and abs(v[j, 2] - v[HIP, 2]) < .02][0]; ring = _loop(ef, vv, HIP, mid); up = _side(f, ef, ring, int(np.argmax(v[f][:, :, 2].mean(1))))
    ears = []
    for a, b in (EAR, tuple(int(np.argmin(np.linalg.norm(v[:13380] - v[i] * (-1, 1, 1), axis=1))) for i in EAR)): r = _loop(ef, vv, a, b); c = v[r].mean(0); out = int(np.argmax(np.sign(c[0]) * v[f][:, :, 0].mean(1) * (np.linalg.norm(v[f].mean(1) - c, axis=1) < .05))); up &= ~_side(f, ef, r, out); ears.append(r)
    f, ft = f[up], ft[up]; t = h.t.copy(); extra_v, extra_w, ef2, et2 = [], [], [], []; n = len(v); nt = len(t); tv = {int(a): int(b) for a, b in zip(f.ravel(), ft.ravel())}
    for r in ears:      # close the holes: a ring half the size, then a small rosette
        c = v[r].mean(0); q = c + (v[r] - c) * .5; b = n + len(extra_v); extra_v += list(q) + [c]; extra_w += list(W[r]) + [W[r].mean(0)]; tc = t[[tv[i] for i in r]].mean(0); bt = len(t); t = np.concatenate([t, tc + (t[[tv[i] for i in r]] - tc) * .5, [tc]]); m = len(r); ccw = None
        e0 = (r[0], r[1]); fc = next(x for x in f if e0[0] in x and e0[1] in x); i0 = list(fc).index(e0[0]); ccw = fc[(i0 + 1) % 4] == e0[1]      # the wall's own turn, so the lid faces out
        for i in range(m): j = (i + 1) % m; a = [r[j], r[i], b + i, b + j]; at = [tv[r[j]], tv[r[i]], bt + i, bt + j]; ef2.append(a if ccw else a[::-1]); et2.append(at if ccw else at[::-1])
        for i in range(0, m, 2): j, k_ = (i + 1) % m, (i + 2) % m; a = [b + m, b + k_, b + j, b + i]; at = [bt + m, bt + k_, bt + j, bt + i]; ef2.append(a if ccw else a[::-1]); et2.append(at if ccw else at[::-1])
    v = np.concatenate([v, extra_v]); W = np.concatenate([W, extra_w]); f, ft = np.concatenate([f, ef2]), np.concatenate([ft, et2])
    # The tail. Column 0 is his front; they run round toward his left.
    m = len(ring); P = curve(TAIL, RINGS + 1); s_ = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))]); L = s_[-1]; tg = np.gradient(P, axis=0); tg /= np.linalg.norm(tg, axis=1, keepdims=True); X = np.array((1., 0, 0)); c0 = v[ring].mean(0); base = v[ring] - c0; ang0 = np.unwrap(np.arctan2(v[ring][:, 0] - c0[0], -(v[ring][:, 1] - c0[1]))); ang0 -= ang0[0]; ang1 = np.arange(m) * 2 * pi / m * np.sign(ang0[-1])
    off = P[0] - c0; tv0, tw = [], []; o = len(v)
    for i in range(1, RINGS + 1):
        q = s_[i] / L; fwd = np.array((0, tg[i][2], -tg[i][1])); k = ramp01(q, .0, .16); rx, ry = np.interp(q, GIRTH[0], GIRTH[1]), np.interp(q, GIRTH[0], GIRTH[2]); a = ang0 * (1 - k) + ang1 * k; e = .92; el = np.stack([np.sign(np.sin(a)) * abs(np.sin(a)) ** e * rx, np.sign(np.cos(a)) * abs(np.cos(a)) ** e * ry], 1); b = np.stack([base[:, 0], -base[:, 1]], 1); z = base[:, 2] * (1 - ramp01(q, 0, .10)); c = b * (1 - k) + el * k; tv0.append(P[i] - off * (1 - ramp01(q, 0, .12)) + c[:, :1] * X + c[:, 1:] * fwd - z[:, None] * tg[i])
    grid = np.concatenate([[ring], o + np.arange(RINGS * m).reshape(RINGS, m)]); v = np.concatenate([v] + tv0); W = np.concatenate([W, np.repeat(W[ring].mean(0)[None], RINGS * m, 0)]); bt = len(t); half = m // 2; rings = np.concatenate([v[ring][None], np.array(tv0)]); C = np.linalg.norm(np.roll(rings, -1, 1) - rings, axis=2).sum(1); fr_ = np.arange(half + 1) / half; t = np.concatenate([t, np.stack([np.repeat(2.003 + .990 * s_ / L, half + 1), (.004 + .990 * 2 * (C[:, None] / 2 / L) * fr_[None]).ravel()], 1)]); gt = bt + np.arange((RINGS + 1) * (half + 1)).reshape(RINGS + 1, half + 1); fold = lambda j: min(j % m, m - j % m); qf, qt = [], []
    for i in range(RINGS):
        for j in range(m): j1 = (j + 1) % m; qf.append([grid[i, j], grid[i, j1], grid[i + 1, j1], grid[i + 1, j]]); qt.append([gt[i, fold(j)], gt[i, fold(j + 1)], gt[i + 1, fold(j + 1)], gt[i + 1, fold(j)]])
    qf, qt = np.array(qf), np.array(qt); nn = np.cross(v[qf[:, 2]] - v[qf[:, 0]], v[qf[:, 3]] - v[qf[:, 1]]); flip = (nn[5] @ (v[qf[5]].mean(0) - P[0])) < 0
    if flip: qf, qt = qf[:, ::-1], qt[:, ::-1]
    tip = len(v); v = np.concatenate([v, [P[-1] + tg[-1] * .02]]); W = np.concatenate([W, W[-1:]]); ttip = len(t); t = np.concatenate([t, [[2.9975, .012]]]); cf = [[grid[-1, j], grid[-1, (j + 1) % m], grid[-1, (j + 2) % m], tip] for j in range(0, m, 2)]; ct = [[gt[-1, fold(j)], gt[-1, fold(j + 1)], gt[-1, fold(j + 2)], ttip] for j in range(0, m, 2)]
    if flip: cf, ct = [x[::-1] for x in cf], [x[::-1] for x in ct]
    f, ft = np.concatenate([f, qf, cf]), np.concatenate([ft, qt, ct]); down = np.zeros(len(v)); down[o:o + RINGS * m] = np.repeat(s_[1:], m); down[tip] = L; around = np.zeros(len(v)); fa = np.array([fold(j) for j in range(m)]) / half * pi; around[o:o + RINGS * m] = np.tile(fa, RINGS); around[ring] = np.minimum(abs(ang0), 2 * pi - abs(ang0)); k = ramp01(s_[1:] / L, 0, .16)[:, None]; around[o:o + RINGS * m] = (np.minimum(abs(ang0), 2 * pi - abs(ang0)) * (1 - k) + fa * k).ravel(); around[tip] = pi / 2
    u = np.unique(f); r = np.full(len(v), -1); r[u] = np.arange(len(u)); ut = np.unique(ft); rt = np.full(len(t), -1); rt[ut] = np.arange(len(ut)); M = Mesh(v[u], r[f], t[ut], rt[ft], w=W[u], down=down[u], around=around[u]); M.cut = dict(at=c0, ang=np.minimum(abs(ang0), 2 * pi - abs(ang0)), z=v[ring][:, 2].copy()); _layout(M); M.path, M.tan, M.s, M.L = P, tg, s_, L; M.grid = r[grid]; M.human = h; M.old = u; return M
