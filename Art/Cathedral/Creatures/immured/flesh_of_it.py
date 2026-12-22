# The body that was in the stone: MakeHuman's man starved down to what holds him together, and then cut into by hand - every rib, cord and tendon that
# shows when there is nothing over it - and the skin, texel by texel. A man's metres, in the pose he is bound in.
import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..'))
from broken import *
from flesh import Chisel, curve
g_ = lambda x, w: np.exp(-(np.asarray(x) / w) ** 2)


# ---- The cutting -------------------------------------------------------------------------------------------------------------------------------------------------
def path_(p, q):
    # Distance in a plane from points to a line of places, and how far along.
    q = np.asarray(q, np.float32); a, d = q[:-1], np.diff(q, axis=0); l = np.maximum((d * d).sum(1), 1e-9); x = p[:, None] - a[None]; t = np.clip((x * d[None]).sum(2) / l, 0, 1); e = np.sqrt(((x - t[..., None] * d[None]) ** 2).sum(2)); i = e.argmin(1); r = np.arange(len(p)); return e[r, i], (i + t[r, i]) / len(d)
def ribs(P):
    # The cage of him: each rib runs from the spine forward and down, and lets go at the arch under the breastbone.
    x, y, z = abs(P[:, 0]), P[:, 1], P[:, 2]; a = np.arctan2(x, -(y + .018)); zr = z + .100 * (1 - a / pi) ** .9; w = np.clip(np.cos(zr / .0305 * 2 * pi), -1, 1); w = np.sign(w) * abs(w) ** .8; arch = 1.105 + .085 * g_(x, .050) - .50 * np.clip(x - .06, 0, .3); on = smooth(z, arch - .012, arch + .018) * smooth(z, 1.405, 1.345) * smooth(x, .200, .165) * np.where(a > 2.2, smooth(x, .018, .040), smooth(x, .016, .030)); return w * on, on
def trunk(P, N):
    # What the skin of the trunk is hung on, pushed out or sunk: metres along the normal.
    x, z = abs(P[:, 0]), P[:, 2]; q = np.stack([x, z], 1).astype(np.float32); f, b = smooth(-N[:, 1], -.1, .5), smooth(N[:, 1], -.1, .5); body = smooth(x, .235, .195) * smooth(z, .84, .90); h = np.zeros(len(P), np.float32); w, on = ribs(P); h += .0046 * w * body
    d, u = path_(q, [(.010, 1.404), (.055, 1.412), (.110, 1.424), (.168, 1.424)]); h += f * (.0095 * g_(d, .0085)); d, u = path_(q, [(.040, 1.440), (.090, 1.447), (.140, 1.446)]); h -= f * .014 * g_(d, .015); d, u = path_(q, [(.050, 1.385), (.100, 1.394), (.150, 1.396)]); h -= f * .006 * g_(d, .016)
    h -= f * .014 * g_(np.hypot(x, z - 1.420), .017); h += f * smooth(z, 1.17, 1.20) * smooth(z, 1.41, 1.39) * (.0035 * g_(x, .011) - .0050 * g_(x - .027, .011)); belly = f * g_(x, .085) * smooth(z, .94, 1.00) * smooth(z, 1.19, 1.12); h -= .024 * belly
    d, u = path_(q, [(.082, .985), (.112, 1.012), (.146, 1.006)]); h += (f + .4 * (1 - f)) * .013 * g_(d, .012); h -= f * .012 * g_(np.hypot(x - .062, (z - .975) * .8), .036)
    k = .55 + .45 * np.cos(z / .037 * 2 * pi); s = smooth(z, .90, .95) * smooth(z, 1.50, 1.44); h += b * s * (.0120 * g_(x, .0105) * k - .0065 * g_(x - .029, .013)); d, u = path_(q, [(.070, 1.410), (.056, 1.340), (.072, 1.250)]); h += b * .0110 * g_(d, .010); d, u = path_(q, [(.066, 1.385), (.112, 1.408), (.168, 1.420)]); h += b * .0085 * g_(d, .010); h -= b * (.010 * g_(np.hypot(x - .105, z - 1.340), .032) + .007 * g_(np.hypot(x - .040, z - 1.330), .020)); h += b * .008 * g_(np.hypot(x - .075, z - 1.246), .016)
    return h * body


def places(man):
    # The joints the cuts are measured from, of his left side.
    j = man.j; J = dict(S=j('l-shoulder'), E=j('l-elbow'), W=j('l-hand'), H=j('l-upper-leg'), K=j('l-knee'), A=j('l-ankle'))
    for q in range(1, 6): J[f'f{q}'] = [j(f'l-finger-{q}-{i}') for i in (1, 2, 3, 4)]; J[f't{q}'] = [j(f'l-toe-{q}-{i}') for i in ((1, 2, 3) if q == 1 else (1, 2, 3, 4))]
    return J
class Hand(Chisel):
    # A chisel held by somebody: no line of it runs quite straight, or goes equally deep all the way.
    def __init__(s, v, n, seed=3): super().__init__(v, n, None); s.r = np.random.default_rng(seed); q = v.astype(np.float32); s.uneven = np.clip(1 + 1.1 * fbm(q + 5, 9., 3, .5), .35, 1.6); s.astray = np.stack([fbm(q + 20 + 7 * i, 11., 2, .5) for i in range(3)], 1) * .0060
    def line(s, pts, w, deep, sharp=.4, **k): h, v = s.h.copy(), s.v; s.v = v + s.astray * min(1., w / .006); super().line(pts, w, deep, sharp, **k); s.v = v; s.h = h + (s.h - h) * s.uneven; return s
    def lump(s, at, r, high, **k): h = s.h.copy(); super().lump(at, r, high, **k); s.h = h + (s.h - h) * (.55 + .45 * s.uneven); return s
def sinews(v, n, J):
    # Raised: negative depth. Everything on his left is done to his right as well.
    c = Hand(v, n); L = lambda q, w, d, s=.35, **k: c.line(q, w, d, s, **k); lump = c.lump; S, E, W, H, K, A = (J[k] for k in 'SEWHKA'); fwd = np.array((0, -1., 0)); on = c.on
    # -- Legs. Round from the front: plus is inward.
    T = lambda t, a: c.limb(H, K, fwd, t, a, .05); B = lambda t, a: c.limb(K, A, fwd, t, a, .04)
    L([T(.10, -18), T(.35, -12), T(.62, -6), T(.86, 0), T(.95, 0)], .012, -.0050, .1); L([T(.16, -46), T(.40, -40), T(.66, -34), T(.90, -30)], .014, .0080, .35); L([T(.12, 16), T(.36, 20), T(.62, 26), T(.80, 26)], .013, .0075, .35); L([T(.02, -40), T(.16, 0), T(.36, 38), T(.60, 66), T(.84, 88), T(.99, 96)], .009, -.0042, .15); L([T(.20, 62), T(.44, 78), T(.66, 96)], .017, .0090, .2)
    L([T(.18, -88), T(.46, -86), T(.74, -84), T(.97, -80)], .012, .0066, .35); L([T(.26, -112), T(.52, -110), T(.80, -112), T(.98, -122)], .009, -.0040, .15); lump(T(.84, 44), (.022, .026, .034), .0060); lump(T(.80, -36), (.018, .024, .036), .0038)
    # The knee: wider than what is above it or below. The cap, square at the top and blunt at the bottom; the two ends of the thigh bone; the cord down to the shin; the hollows either side of it.
    kn = T(.985, 0); lump(kn + (0, .006, .004), (.034, .040, .036), .0068); lump(kn + (.011, .004, .012), (.020, .030, .020), .0030); lump(kn + (-.011, .004, .012), (.020, .030, .020), .0030); [lump(kn + (x, .010, z), (.0170, .022, .0200), d) for x, z, d in ((.034, .014, -.0030), (-.034, .014, -.0030), (.024, -.032, -.0034), (-.024, -.032, -.0034))]; L([kn + (0, 0, .040), kn + (0, 0, .070), T(.80, 0)], .0100, -.0036, .1, taper=(1, .5)); L([kn + (.0, 0, -.030), B(.085, 2), B(.13, 4)], .0085, -.0048, .1); lump(B(.125, 5), (.019, .024, .024), .0046); lump(T(.975, 78), (.034, .040, .044), .0075); lump(T(.975, -80), (.034, .040, .044), .0066); lump(B(.10, -76), (.021, .024, .026), .0046)
    for a0 in (150, -150): L([T(.84, a0 * .92), T(.96, a0 * .98), B(.05, a0)], .0062, -.0068, .1)
    lump(T(1.0, 180), (.026, .026, .030), -.0085); 
    # The shin: one edge of bone from the knee to the ankle, and a trough beside it.
    L([B(.13, 8), B(.34, 13), B(.58, 14), B(.80, 12), B(.93, 16)], .0060, -.0066, .45); L([B(.12, -16), B(.36, -12), B(.62, -10), B(.84, -8)], .0105, .0072, .3); L([B(.18, 40), B(.42, 48), B(.66, 50), B(.86, 48)], .0125, .0052, .3); L([B(.16, -50), B(.42, -52), B(.70, -56)], .0095, .0040, .3); L([B(.20, -34), B(.46, -32), B(.74, -24), B(.95, -6)], .0070, -.0032, .1)
    lump(B(.27, 148), (.024, .030, .060), .0070); lump(B(.24, -150), (.022, .028, .050), .0058); L([B(.10, 180), B(.30, 180), B(.46, 180)], .0080, .0060, .4); L([B(.44, 118), B(.62, 122), B(.80, 118)], .0110, .0052, .25); L([B(.44, -118), B(.62, -122), B(.80, -118)], .0110, .0052, .25)
    L([B(.62, 180), B(.80, 180), B(.93, 180), B(1.04, 180)], .0072, -.0092, .1); [L([B(.72, s * 138), B(.88, s * 132), B(1.0, s * 128)], .0095, .0088, .25) for s in (1, -1)]; lump(B(.985, 92), (.0215, .0260, .0250), .0085); lump(B(1.01, -96), (.0190, .0240, .0270), .0082)
    # -- Feet: five cords from the ankle to the toes, and the hollows between; knuckles; the veins over the arch; a tendon to the little toe's side.
    a0 = B(.96, 0); a1 = B(1.0, 14)
    for q in range(1, 6): k1 = on(J[f't{q}'][0] + (0, -.004, .030)); k2 = on(J[f't{q}'][1] + (0, 0, .020)); st = a1 * (1.2 - q * .2) + a0 * (q * .2 - .2); m = (st + k1) / 2; m = on(m + (0, 0, .03)); L([st, m, k1, k2], .0036 if q > 1 else .0046, -.0036 if q > 1 else -.0050, .1, fade=.35); lump(k1, (.0078, .0092, .0075), .0036); [lump(on(p + (0, 0, .012)), (.0056, .0056, .0052), .0024) for p in J[f't{q}'][1:-1]]; [L([on(p + (-.010, 0, .012)), on(p + (0, -.001, .016)), on(p + (.010, 0, .012))], .0013, .0011, .5) for p in J[f't{q}'][1:-1]]
    for q in range(1, 5): k1 = (J[f't{q}'][0] + J[f't{q + 1}'][0]) / 2; m = on(k1 * .55 + B(.98, 0) * .45 + (0, 0, .03)); L([m, on(k1 + (0, .006, .030)), on(k1 + (0, -.010, .024))], .0050, .0046, .25)
    dx = lambda x, y: on(np.array((A[0] + x, A[1] + y, .10))); L([B(.86, 60), B(.98, 66), dx(-.022, -.050), dx(-.026, -.085), dx(-.014, -.112)], .0022, -.0021, .1, fade=.25); L([dx(-.024, -.070), dx(-.004, -.090), dx(.016, -.086), dx(.030, -.066)], .0019, -.0018, .1, fade=.25); L([dx(.030, -.066), dx(.032, -.030), B(.97, -60)], .0020, -.0018, .1, fade=.25)
    # Creases: over the front of the ankle, behind the knee, round the heel's cord.
    [L([B(.955 + .018 * i, -52), B(.965 + .018 * i, 0), B(.955 + .018 * i, 52)], .0018, .0016, .5) for i in range(3)]; [L([T(1.0 + .012 * i, 130), T(1.005 + .012 * i, 180), T(1.0 + .012 * i, -130)], .0020, .0020, .5) for i in range(2)]; [L([B(1.02 + .02 * i, 150), B(1.02 + .02 * i, 180), B(1.02 + .02 * i, -150)], .0016, .0014, .5) for i in range(2)]; [L([kn + (-.020, 0, .010 + .011 * i), kn + (0, 0, .013 + .011 * i), kn + (.020, 0, .010 + .011 * i)], .0016, .0014, .5) for i in range(3)]
    # -- Arms: skin over cord over bone.
    fr = W - E; lat = 1 if np.cross((E - S) / np.linalg.norm(E - S), fr) @ np.array((1, 0, 1.)) > 0 else -1; U = lambda t, a: c.limb(S, E, fr, t, a); G = lambda t, a: c.limb(E, W, -(E - S), t, a); o = 90 * lat
    L([U(-.02, o * .30), U(.18, o * .44), U(.34, o * .68), U(.47, o * .98)], .010, .0062, .4, fade=.35); L([U(.02, o * 1.75), U(.18, o * 1.60), U(.34, o * 1.32), U(.47, o * 1.02)], .010, .0058, .4, fade=.35); lump(U(-.02, o), (.026, .026, .022), .0085); L([U(.44, o * .74), U(.62, o * .82), U(.82, o * .80), U(.96, o * .70)], .009, .0070, .35); L([U(.30, -o * .80), U(.52, -o * .86), U(.76, -o * .82), U(.94, -o * .66)], .009, .0070, .35); L([U(.40, 4), U(.62, 0), U(.84, -4), U(.99, -2)], .0062, -.0046, .1); L([U(.36, 180), U(.60, 178), U(.86, 180)], .0100, -.0034, .1); L([U(.40, 140), U(.66, 142), U(.92, 146)], .0080, .0050, .3); L([U(.40, -140), U(.66, -142), U(.92, -146)], .0080, .0050, .3)
    lump(U(.985, 180), (.0190, .0220, .0220), .0092); lump(U(.97, o * 1.05), (.0200, .0230, .0230), .0066); lump(U(.97, -o * 1.05), (.0200, .0230, .0230), .0070); L([G(.02, 180), G(.30, 176), G(.60, 172), G(.90, 168)], .0050, -.0052, .35); L([G(.06, o * 1.42), G(.36, o * 1.46), G(.66, o * 1.5)], .0082, .0062, .3); L([G(.06, -o * 1.42), G(.36, -o * 1.46), G(.66, -o * 1.5)], .0082, .0056, .3); L([G(.10, o * .95), G(.36, o * .92), G(.66, o * .80), G(.94, o * .7)], .0076, .0056, .3); L([G(.10, -o * .95), G(.36, -o * .92), G(.66, -o * .85), G(.94, -o * .7)], .0076, .0050, .3); L([G(.04, o * .55), G(.24, o * .60), G(.46, o * .68), G(.70, o * .66)], .0062, -.0034, .1); lump(G(.955, 166), (.0210, .0230, .0230), .0050)
    for a in (-16, 6, 24): L([G(.50, a), G(.74, a * .8), G(1.0, a * .7)], .0036, -.0040, .1)
    for q in (((.05, 34), (.20, 42), (.34, 28), (.52, 40), (.72, 32), (.92, 44)), ((.16, -30), (.36, -20), (.55, -34), (.80, -24))): L([G(*x) for x in q], .0026, -.0021, .1, fade=.25)
    for q in (((.30, 32), (.44, 22), (.60, 32), (.78, 18), (.95, 28)),): L([U(*x) for x in q], .0026, -.0020, .1, fade=.25)
    # -- Hands: the back of each a fan of cords; knuckles; the web between sunk; loose skin over every joint.
    kn_ = [J[f'f{q}'][0] for q in range(2, 6)]; up = np.cross(kn_[0] - W, kn_[3] - W); up /= np.linalg.norm(up); up = up if up[2] > 0 else -up; wb = on(W + up * .03)
    for q in range(1, 6):
        p = J[f'f{q}']; u_ = up if q > 1 else unit(up + .8 * unit(np.cross(p[2] - p[0], up)) * (1 if np.cross(p[2] - p[0], up)[2] > 0 else -1)); k1 = on(p[0] + u_ * .016)
        if q > 1: L([wb * (1 - .12 * (q - 3.5)) * 0 + on(W + up * .03 + unit(kn_[0] - kn_[3]) * .006 * (3.5 - q)), on((W + p[0]) / 2 + up * .02), k1, on((p[0] + p[1]) / 2 + up * .012)], .0030, -.0038, .1, fade=.3)
        lump(k1, (.0135, .0135, .0135) if q > 1 else (.0170, .0170, .0170), .0032)
        for i in (1, 2): e = on(p[i] + u_ * .010); lump(e, (.0105, .0105, .0105), .0022); d = unit(p[i + 1] - p[i - 1]); s_ = unit(np.cross(d, u_)); [L([on(p[i] + u_ * .008 + s_ * .006 + d * x), on(p[i] + u_ * .012 + d * x), on(p[i] + u_ * .008 - s_ * .006 + d * x)], .0010, .0010, .5) for x in (-.003, .0, .003)]
    for q in range(4): 
        if q < 3: m = (kn_[q] + kn_[q + 1]) / 2; L([on(W * .62 + m * .38 + up * .02), on(W * .3 + m * .7 + up * .02), on(m + up * .016)], .0044, .0046, .25)
    L([on(W + up * .02 + (kn_[0] - W) * .2), on(W * .5 + kn_[1] * .5 + up * .02), on(W * .3 + kn_[3] * .7 + up * .02)], .0018, -.0016, .1, fade=.25)
    # -- Neck: everything in it stands out.
    F = c.front
    for q, w, d in ((((.062, .004, 1.600), (.052, -.034, 1.545), (.034, -.052, 1.490), (.012, -.062, 1.430)), .0070, -.0078), (((.050, -.020, 1.590), (.036, -.046, 1.530), (.018, -.056, 1.460)), .0072, .0060), (((.072, .010, 1.565), (.070, -.012, 1.520), (.078, -.020, 1.470)), .0085, .0060)): L([on(p) for p in q], w, d, .12 if d < 0 else .3, fade=.35)
    for i in range(6): z = 1.548 - .0125 * i; L([on((-.013, -.09, z + .001)), on((0, -.10, z)), on((.013, -.09, z + .001))], .0030, -.0020, .2, mirror=False)
    [L([on((0, -.10, z)), on((.032, -.08, z + .003)), on((.058, -.03, z + .010))], .0020, .0018, .5, fade=.3) for z in (1.545, 1.522, 1.500, 1.478)]; L([on((.075, -.03, 1.56)), on((.066, -.045, 1.52)), on((.070, -.045, 1.47))], .0024, -.0022, .1, fade=.25)
    # -- The face: skin on a skull.
    for k in range(4): z = 1.692 + .0120 * k; L([on((x, -.14, z + .004 * cos(x * 105) - .004)) for x in (-.044, -.030, -.015, 0, .015, .030, .044)], .0026, .0013, .4, mirror=False, fade=.5)
    L([F(.006, 1.652), F(.009, 1.666), F(.011, 1.680)], .0028, .0020, .45); e = J['eye']
    for a, l in ((.7, .020), (.35, .024), (0, .025), (-.35, .022), (-.7, .018)): x0, z0 = e[0] + .017, e[2] + .004 * a; L([F(x0, z0), F(x0 + l * .5, z0 + l * .45 * a), F(x0 + l * .95, z0 + l * a)], .0018, .0014, .55, fade=.35)
    for i in range(3): L([F(e[0] - .012, e[2] - .012 - .0045 * i), F(e[0] + .004, e[2] - .017 - .0052 * i), F(e[0] + .019, e[2] - .012 - .0040 * i)], .0022, .0018, .5)
    lump(F(.046, 1.628), (.016, .020, .010), .0044); lump(F(.048, 1.590), (.020, .030, .030), -.0060); L([F(.017, 1.610), F(.026, 1.596), F(.032, 1.576), F(.034, 1.552)], .0036, .0034, .45); L([on((.066, -.06, 1.610)), on((.062, -.066, 1.578)), on((.050, -.080, 1.548))], .0052, -.0036, .15); lump(on((.072, -.048, 1.690)), (.024, .032, .032), -.0062)
    for i in range(7): x = -.018 + .006 * i; z = 1.596 - .0006 * abs(i - 3); L([F(x, z + .001), F(x * 1.12, z + .010)], .0011, .0012, .5, mirror=False, fade=.3)
    L([on((.060, -.05, 1.715)), on((.063, -.055, 1.700)), on((.058, -.07, 1.688)), on((.060, -.066, 1.672))], .0018, -.0018, .1, fade=.25); return c.h


# ---- What it carries to the paint ------------------------------------------------------------------------------------------------------------------------------------
LIMBS = (('Head', 'Jaw'), ('Neck',), ('UpperArm', 'Forearm'), ('Hand',), ('Thumb', 'Index', 'Middle', 'Ring', 'Little'), ('Thigh', 'Shin', 'Foot'), ('Shin', 'Foot'), ('Foot',))
def limbs(man): own = [man.owner(b) for b in man.h.bones]; return np.stack([man.w[:, [i for i, o in enumerate(own) if o.startswith(k)]].sum(1) for k in LIMBS], 1)
def down(P, line):
    # How far down a line of joints each place lies (whole numbers are joints), and how far off it.
    p = np.stack([abs(P[:, 0]), P[:, 1], P[:, 2]], 1).astype(np.float32); q = np.asarray(line, np.float32); a, d = q[:-1], np.diff(q, axis=0); l = (d * d).sum(1); best = np.full(len(p), 9e9, np.float32); u = np.zeros(len(p), np.float32)
    for i in range(len(a)): x = p - a[i]; t = np.clip(x @ d[i] / l[i], 0, 1); e = ((x - t[:, None] * d[i]) ** 2).sum(1); k = e < best; best[k] = e[k]; u[k] = i + t[k]
    return u, np.sqrt(best)


# ---- Where it is open ---------------------------------------------------------------------------------------------------------------------------------------------------
# The gold of the mending ran into him molten and has not cooled. It is hottest at the breastbone, and goes out from there.
HEARTS = [((.026, -.115, 1.295), .23), ((-.050, -.055, 1.500), .12), ((-.075, -.095, 1.085), .13), ((.120, -.050, .800), .14), ((-.120, .040, 1.360), .15), ((.0, .090, 1.200), .20), ((-.350, -.060, 1.200), .13), ((-.030, -.110, 1.705), .060), ((-.135, -.05, .480), .11), ((.150, .02, .300), .09)]
CORE = np.array((.020, -.110, 1.300), np.float32)
def fissures(P, near_edge):
    # near_edge: metres to the nearest seam of the cells the statue was mended along. Gives, for every place: how far across a fissure it lies (0 its middle, 1 its lip, more beyond), how near one of the hearts it is, and how wide it is there.
    k = np.zeros(len(P), np.float32); w = fbm(P + 71, 6., 4, .6)
    for c, r in HEARTS: k = np.maximum(k, 1 - np.linalg.norm(P - np.array(c, np.float32), axis=1) / r + .38 * w)
    k = np.clip(k, 0, 1); on = smooth(k, .02, .22); w1 = (.0009 + .0072 * k ** 1.25 * np.clip(.62 + 1.3 * fbm(P + 88, 21., 4, .6), .25, 1.7)) * on + 1e-6; u = near_edge / w1
    # Beside the great ones, small ones that branch from them and give out.
    f1, f2 = cells(P + .010 * np.stack([fbm(P + 5 * i, 30., 3, .6) for i in range(3)], 1), 24., .95); e2 = (f2 - f1) / 48.; w2 = .0014 * smooth(k, .30, .85) * smooth(near_edge, .040, .010) * np.clip(.7 + 1.5 * fbm(P + 93, 40., 3, .6), .0, 1.6) + 1e-6; u = np.minimum(u, e2 / w2); return np.where(on > .02, u, 99.), k, w1


def molten(h):
    # What a thing that hot looks like: black, then the dull red of a poker, orange, yellow, and white at the end. Goes above one: it is a light.
    h = np.clip(np.asarray(h, np.float32), 0, 1.6); return np.stack([smooth(h, .02, .42) * (.9 + 1.5 * h), smooth(h, .22, .95) ** 1.35 * (.42 + .75 * h), smooth(h, .62, 1.30) ** 1.5 * .75], 1).astype(np.float32)
def lava(P, near_edge):
    # The open places as they are painted: heat 0..1, how red the flesh is lit from under, how charred it is, and what all that does to the surface.
    u, k, w = fissures(P, near_edge); a, b = fbm(P + 61, 70., 4, .6), fbm(P + 67, 210., 3, .6)
    # In it: a skin that cools and tears. Plates of it float, darker, thickest at the banks.
    f1, f2 = cells(P + .0016 * np.stack([a, b, a - b], 1), 170., 1.); plate = smooth(f2 - f1, .10, .30) * smooth(rnd(np.floor(P[:, 0] * 170), np.floor(P[:, 1] * 170), np.floor(P[:, 2] * 170)) + .9 * a, .30, .62); inside = smooth(u, 1.04, .86); heat = inside * np.clip(1.10 - .62 * np.clip(u, 0, 1) ** 1.6 + .22 * a, 0, 1.2) * (.50 + .62 * k); heat = heat * (1 - .70 * plate * smooth(u, .05, .45))
    # The banks: burnt black and lifted, with hair cracks that still glow; beyond them flesh with the light coming through it.
    f1, f2 = cells(P, 120., 1.); hair = smooth(f2 - f1, .075, .015); char = smooth(u + .35 * a, 3.6, 1.2) * (1 - inside) * smooth(k, .05, .30); heat = np.maximum(heat, hair * char * smooth(u, 3.0, 1.1) * .42 * k); under = np.exp(-np.clip(u - 1, 0, 40) / 3.2) * smooth(k, .10, .75) * (1 - inside)
    deep = -.0042 * smooth(u, 1.10, .55) * smooth(w, .0010, .0035) - .0012 * inside + .0006 * plate * inside; lip = .0011 * g_(u - 1.45, .38) * smooth(w, .0012, .004) * (1 + .8 * a); crackle = -.0005 * hair * char; return dict(heat=np.clip(heat, 0, 1), under=under, char=char, inside=inside, H=deep + lip + crackle, k=k, u=u)


# ---- His skin -----------------------------------------------------------------------------------------------------------------------------------------------------------------
def skin_of_it(edge, S=1.):
    # edge(P) -> metres to the nearest seam. S: how much larger than a man he is painted.
    def go(t):
        P = (t['P'] / S).astype(np.float32); n = t['N']; L = np.clip(t['limb'], 0, 1); J = t['J']; head, neck, arm, hand_, finger, leg, shank, foot = (L[:, i] for i in range(8)); x = abs(P[:, 0]); fine, broad = t['hollow'][:, 0], t['hollow'][:, 1]
        tl, _ = down(P, [J['H'], J['K'], J['A'], J['t3'][-1]]); ta, _ = down(P, [J['S'], J['E'], J['W'], J['f3'][-1]]); a, b, c, d = fbm(P, 5.5, 5, .56), fbm(P + 4, 22., 5, .58), fbm(P + 8, 95., 4, .58), fbm(P + 12, 420., 3, .6); H = np.zeros(len(P), np.float32); up = n[:, 2]
        # Bloodless, thin, a little yellow; every bone under it shows as a paler, tighter place, every hollow holds dirt.
        col = ramp(np.clip(.50 + .34 * a + .20 * b + .10 * c, 0, 1), (0., '37322f'), (.35, '574f48'), (.7, '7a6f61'), (1., '9a8d77')); bone = smooth(-fine * 1000 - .25 * broad * 1000 + .15 * b, .12, 1.05); col = mix(col, srgb('b9aa8c')[None] * (1 + .15 * c[:, None]), bone * .46); grey = smooth(a + .4 * b, .02, .5); col = mix(col, col * np.array((.80, .88, .90), np.float32), grey * .8)
        # He stood upright, dead, for a very long time: what blood there was went down into his legs and stayed there, and the ends of him dried black.
        pooled = leg * smooth(tl + .30 * a + .16 * b, .05, 1.25); pooled = np.maximum(pooled, .55 * smooth(n[:, 1] + .5 * a, .25, .95) * (1 - head) * (1 - arm)); pooled = np.maximum(pooled, np.maximum(arm, hand_) * smooth(ta + .25 * a, 1.0, 1.9) * .85); pool = ramp(np.clip(.5 + .5 * b + .25 * c, 0, 1), (0., '2a1a24'), (.5, '46293a'), (1., '61404a')); col = mix(col, pool, pooled * .72 * (1 - .45 * bone))
        dry = np.maximum(leg * smooth(tl + .16 * a + .13 * b + .04 * c, 1.52, 2.06), np.maximum(np.maximum(arm, hand_), finger) * smooth(ta + .18 * a + .12 * b, 1.55, 2.15)); rim = smooth(dry, .04, .30) * smooth(dry, .72, .40); col = mix(col, srgb('5a2a1f')[None] * (1 + .4 * b[:, None]), rim * .55); black = ramp(np.clip(.42 + .55 * b + .30 * c, 0, 1), (0., '0b090a'), (.5, '1b1516'), (1., '3a2c27')); col = mix(col, black, smooth(dry, .25, .85) * .94)
        # Veins: dark, branching, standing a little out of him where he is thinnest.
        vq = P * np.where(leg[:, None] > .5, np.array((1., 1., .55), np.float32), np.array((1., 1., .8), np.float32)); v1, v2 = abs(fbm(vq + 20, 8.5, 3, .5)), abs(fbm(vq + 27, 21., 3, .5)); vein = np.maximum(smooth(v1, .030, .006), .75 * smooth(v2, .026, .005)) * smooth(a + b * .5, -.45, -.02) * (1 - .6 * bone); col = mix(col, srgb('1a1b2a')[None], vein * .72 * (1 - .8 * dry)); H += .00055 * vein * (1 - .6 * dry)
        # Dirt in every fold, in runs down from them, and the sea's own green where he was wet longest.
        pit = smooth(fine * 1000 + .35 * broad * 1000 + .25 * b, .10, 1.0); col = mix(col, srgb('1e1712')[None] * (1 + .5 * c[:, None]), pit * .72); runs = smooth(fbm(P * np.array((26., 26., 1.5), np.float32) + 50, 1., 4, .55), .12, .36) * smooth(abs(up), .8, .4); col = mix(col, srgb('2b2119')[None], runs * .55)
        # Lime from the stone: only where it was cast tight against him - knees, hips, shoulders, elbows, the tops of his feet - as a crust with an edge, cracked, and coming off.
        J3 = [(J['K'] + (0, -.045, .004), .075), (J['H'] + (.03, -.03, .085), .085), (J['S'] + (.012, .0, .040), .080), (J['E'] + (.0, .03, .0), .050), ((J['A'] * .45 + J['t3'][0] * .55) + (0, 0, .040), .060), (J['K'] * .45 + J['A'] * .55 + (.0, -.035, 0), .070), (np.array((.075, .085, 1.42)), .080)]; pm = np.stack([x, P[:, 1], P[:, 2]], 1); cast = np.max([1 - np.linalg.norm(pm - np.asarray(q, np.float32), axis=1) / r for q, r in J3], 0); crust = smooth(cast * .9 + .75 * a + .55 * b + .18 * c - .24, .06, .13) * (1 - head) * (1 - finger); f1, f2 = cells(P + .002 * np.stack([c, d, c - d], 1), 62., 1.); split = smooth(f2 - f1, .10, .02) * crust; crust = crust * (1 - split); col = mix(col, ramp(np.clip(.52 + .42 * b + .30 * c, 0, 1), (0., '7f796b'), (.5, 'b0a996'), (1., 'd6cfbc')), crust * .90); col = mix(col, srgb('2c241c')[None], split * .8); H += .00125 * crust * (1 + .5 * b + .2 * c); dust = smooth(cast + .5 * a, -.25, .45) * (1 - crust) * (1 - head); col = mix(col, srgb('a79f8d')[None], dust * smooth(c + .4 * d, .05, .4) * .42)
        # The skin itself: pores, a fine cross-hatch, crepe across the limbs where the flesh went from under it; ridges along them where it dried.
        p1, _ = cells(P, 560., 1.); q1, q2 = cells(P * np.array((1, 1, .62), np.float32), 230., .9); smoothly = (1 - crust); H += smoothly * (-.00011 * smooth(p1, .34, .10) - .00009 * smooth(q2 - q1, .16, .0) * (1 - .6 * bone) + .00016 * c + .00005 * d); ax = np.where(leg > .5, P[:, 2], P[:, 0] * .8 - P[:, 2] * .6); crepe = np.sin((ax + .0045 * b + .0018 * c) * 2 * pi / .0042) * smooth(b, -.15, .25); H += .00016 * crepe * smoothly * np.clip(leg + arm, 0, 1) * (1 - bone) * (1 - dry); shr = fbm(P * np.where(leg[:, None] > .5, np.array((1., 1., .16), np.float32), np.array((1., 1., .5), np.float32)), 130., 4, .6); H += .00055 * shr * smooth(dry, .2, .8) * smoothly
        # Sockets, the mouth, the roots of his hair.
        q = t['eyes']; d_ = np.min([np.linalg.norm((P - e) * np.array((1, .45, 1.10), np.float32), axis=1) for e in q], 0); col = mix(col, srgb('0b090b')[None], smooth(d_, .034, .016) * .95); col = mix(col, srgb('3a2226')[None], smooth(d_, .048, .030) * smooth(d_, .014, .028) * .5); mo = t['gob']; m = smooth(x, .036, .028) * smooth(P[:, 1], mo[1] + .012, mo[1] + .026) * smooth(abs(P[:, 2] - mo[2]), .050, .040); lip = smooth(np.hypot(x / .032, (P[:, 2] - mo[2]) / .037), 1.30, .98) * (1 - m) * head; col = mix(col, srgb('24141a')[None], lip * .72); col = mix(col, ramp(np.clip(.5 + .7 * b, 0, 1), (0., '10070a'), (1., '3a1a1e')), m * .96); r_ = t['root']; k = smooth(np.linalg.norm((P - r_) * np.array((1., .85, 1.), np.float32), axis=1) + .010 * b, .118, .092) * smooth(P[:, 2], r_[2] - .010, r_[2] + .020); comb = fbm(P * np.array((160, 160, 26), np.float32), 1., 3, .6); col = mix(col, ramp(.45 + .7 * comb, (0., '070607'), (1., '262021')), k * .84)
        # And where he is open.
        V = lava(P, edge(P)); burnt = np.clip(V['char'] * (1 + .5 * b), 0, 1); near_ = smooth(V['u'], 7., 2.) * smooth(V['k'], .1, .5) * (1 - V['inside']); col = mix(col, srgb('43170f')[None] * (1 + .5 * b[:, None]), near_ * .55); col = mix(col, ramp(np.clip(.4 + .6 * c, 0, 1), (0., '040303'), (1., '1d1411')), burnt * .94); col = mix(col, srgb('0b0504')[None], V['inside']); H = H * (1 - V['inside']) + V['H']
        wet = smooth(fbm(P * np.array((1, 1, .34), np.float32) + 17, 11., 5, .56), -.02, .26) * (1 - crust) * (1 - .8 * dust); rough = .60 + .10 * b + .06 * c - .16 * bone - .24 * wet + .26 * crust + .12 * dust - .10 * smooth(dry, .3, .8); rough = np.where(m > .5, .20, rough); rough = np.clip(rough * (1 - burnt) + burnt * (.50 + .25 * c), .15, .95)
        beat = np.linalg.norm(P - CORE, axis=1); beat = np.where(leg > .5, .42 + tl * .42, np.where(np.maximum(arm, hand_) > .5, .20 + ta * .28, beat)); return dict(col=col, rough=rough, H=H, glow=molten(V['heat']) * .5 + srgb('ff3a08')[None] * (.10 * V['under'] * (1 + .4 * b))[:, None], data=np.stack([V['heat'], np.clip(beat / 1.8, 0, 1), V['under']], 1))
    return go
