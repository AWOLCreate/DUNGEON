# The Sea Bishop at full detail: head, hair, trunk, tail and what he wears, each sculpted on its own grid as finely as it needs.
# Built from the places of his joints (merman.py's frames), so he can be posed for a picture or stood straight for the game.
from merman import *
import merman
Z = SCALE; FS = .222 * SCALE       # FS: his face, chin to brow line, the unit everything about the head is measured in


def plume(c, guide, r0, n, sr, seed=0, wave=.25, twist=2.0, grow=.6, m=16):
    # A lock: many strands about one guiding line, spread in the middle and gathered at the tip.
    r = np.random.default_rng(seed); g = [V(p) for p in spline(guide, m)]; fr = []; x = None
    for i in range(m):
        t = (g[min(m - 1, i + 1)] - g[max(0, i - 1)]).normalized()
        if x is None: x = t.orthogonal().normalized()
        y = t.cross(x).normalized(); x = y.cross(t).normalized(); fr.append((x, y))
    L_ = sum((g[i + 1] - g[i]).length for i in range(m - 1))
    for k in range(n):
        a, q, w, ph, cut = r.uniform(0, 6.283), sqrt(r.uniform(0, 1)), r.uniform(.5, 1.5), r.uniform(0, 6.283), r.uniform(.72, 1.0); pts = []
        for i in range(m):
            t = i / (m - 1) * cut; j = t * (m - 1); i0 = min(m - 2, int(j)); f = j - i0; p = g[i0].lerp(g[i0 + 1], f); x, y = fr[i0]; b = r0 * q * (grow + (1 - grow) * sin(pi * min(1, t * 1.15 + .1))) * (1 - t) ** .45; an = a + twist * t
            pts.append((*(p + x * (b * cos(an) + wave * r0 * w * sin(t * 9 * w + ph) * t) + y * (b * sin(an) + wave * r0 * w * cos(t * 8 * w + ph * 1.7) * t)), max(sr * .16, sr * (1 - t / cut) ** .55 * (.75 + .25 * sin(pi * t)))))
        c.chain(pts)


def creases(x, y, lines):
    # lines: [(points on the plane, half width, depth)]. How far each point of the skin is pressed in; a line is deepest in its middle and dies away at its ends.
    h = np.zeros(len(x), np.float32); p = np.stack([x, y], 1).astype(np.float32)
    for pts, w, deep in lines:
        q = np.array([v[:2] for v in spline([(*v, 0) for v in pts], 18)], np.float32); lo, hi = q.min(0) - 3 * w, q.max(0) + 3 * w; k = np.flatnonzero(((p > lo) & (p < hi)).all(1))
        if not len(k): continue
        a, b = q[:-1], q[1:]; d = b - a; l = (d * d).sum(1); v = p[k][:, None] - a[None]; t = np.clip((v * d[None]).sum(2) / l, 0, 1); e = np.sqrt(((v - t[..., None] * d[None]) ** 2).sum(2)); i = e.argmin(1); r = e[np.arange(len(k)), i]; u = (i + t[np.arange(len(k)), i]) / len(d); fade = np.sin(pi * np.clip(u * .92 + .04, 0, 1)) ** .5
        h[k] = np.maximum(h[k], deep * fade * np.exp(-(r / w) ** 2)) - .28 * deep * fade * np.exp(-((r - 1.9 * w) / (1.1 * w)) ** 2) * (h[k] < deep * .2)
    return h


def head(D, step=.0026):
    # A gaunt old face: a brow that overhangs, narrow eyes set deep, a long nose, hollow cheeks, a mouth turned down. Small horns where eyebrows would be.
    s = FS; q = D.q @ Q((1, 0, 0), radians(90)); F = lambda x, y, z: D.at + D.q @ (V((x * s, -.052 * Z - z * s, .012 * Z + y * s))); r = lambda *v: tuple(k * s for k in v); P = lambda pts: [(*F(*p[:3]), p[3] * s) for p in pts]; c = Clay(.10 * s)
    c.ball(F(0, .0, -.24), r(.322, .53, .40), q).ball(F(0, .24, -.30), r(.380, .40, .42), q)
    for e in (-1, 1):
        z = lambda a: q @ Q((0, 0, 1), radians(e * a)); c.add()
        c.chain(P([(e * .300, -.05, -.22, .085), (e * .280, -.27, -.12, .074), (e * .160, -.46, .00, .066), (0, -.525, .045, .072)]), .07 * s); c.chain(P([(e * .345, -.005, -.13, .034), (e * .300, -.045, -.01, .040), (e * .215, -.090, .070, .044), (e * .150, -.120, .085, .034)]), .085 * s)
        c.cut().ball(F(e * .255, -.285, .110), r(.070, .130, .088), z(12), .11 * s).ball(F(e * .400, .13, -.02), r(.075, .15, .17), q, .08 * s).add()
        c.chain(P([(e * .338, .098, -.020, .036), (e * .245, .132, .078, .050), (e * .135, .092, .140, .052), (e * .052, .042, .152, .040)]), .036 * s); c.limb(F(e * .030, .040, .150), F(e * .036, .150, .118), .024 * s, .020 * s, .030 * s)
        c.cut().ball(F(e * .166, .000, .148), r(.112, .052, .086), z(-7), .026 * s).add()
        # Lids: heavy, with an edge the light can catch, and the folds above and below them.
        c.chain(P([(e * .078, -.012, .110, .011), (e * .110, .018, .124, .015), (e * .160, .030, .132, .020), (e * .212, .030, .112, .018), (e * .264, .008, .074, .010)]), .010 * s); c.chain(P([(e * .080, -.014, .106, .009), (e * .122, -.030, .118, .012), (e * .172, -.036, .116, .014), (e * .222, -.024, .097, .012), (e * .262, .004, .072, .009)]), .010 * s); c.chain(P([(e * .095, -.058, .124, .016), (e * .160, -.082, .122, .022), (e * .225, -.062, .100, .016)]), .022 * s)
        c.groove(.016 * s).chain(P([(e * .084, .046, .130, .003), (e * .160, .070, .124, .003), (e * .250, .064, .080, .003)]), .014 * s);
        c.add()
        c.ball(F(e * .046, -.198, .178), r(.036, .030, .045), q, .020 * s); c.cut().ball(F(e * .030, -.226, .196), r(.013, .012, .036), z(24), .010 * s).add()
        # The horns of the brow, longest at the outer end, swept up and back.
        for i, t in enumerate(np.linspace(0, 1, 6)):
            b = V(spline([(.080, .078, .178), (.150, .124, .172), (.240, .172, .112), (.332, .138, .012)], 21)[int(t * 20)]); l = (.060 + .105 * t) * s; d_ = D.q @ V((e * (.15 + .70 * t), -.75 + .85 * t, .80)); c.horn(F(e * b.x, b.y - .006, b.z - .010), d_, l, (.019 + .009 * t) * s, D.q @ V((0, 1.0, .5)) * .35, 6, tip=.05, k=.012 * s)
    c.chain(P([(0, .050, .118, .044), (0, -.015, .152, .046), (0, -.080, .172, .050), (0, -.150, .180, .054)]), .050 * s).chain(P([(0, .045, .158, .020), (0, -.020, .196, .020), (0, -.080, .222, .022), (0, -.145, .238, .026), (0, -.186, .250, .032)]), .030 * s); c.ball(F(0, -.198, .246), r(.036, .032, .036), q, .016 * s); c.ball(F(0, -.30, .108), r(.115, .050, .058), q, .05 * s)
    c.groove(.012 * s).chain(P([(0, -.236, .196, .002), (0, -.305, .162, .002)]), .018 * s).add(); c.chain(P([(-.118, -.376, .100, .008), (-.056, -.333, .146, .014), (0, -.338, .158, .013), (.056, -.333, .146, .014), (.118, -.376, .100, .008)]), .014 * s); c.chain(P([(-.090, -.392, .108, .009), (0, -.398, .148, .023), (.090, -.392, .108, .009)]), .02 * s)
    c.cut().chain(P([(-.112, -.392, .110, .006), (-.054, -.366, .150, .011), (0, -.366, .162, .013), (.054, -.366, .150, .011), (.112, -.392, .110, .006)]), .008 * s); c.groove(.030 * s).chain(P([(-.112, -.392, .104, .002), (-.150, -.440, .080, .002)]), .016 * s).chain(P([(.112, -.392, .104, .002), (.150, -.440, .080, .002)]), .016 * s); c.add()
    for i in range(11):
        u = (i - 5) / 5; a = P([(u * .100, -.350 - .030 * u * u, .148 - .045 * u * u, 0), (u * .100, -.395 - .026 * u * u, .140 - .045 * u * u, 0)]); c.limb(a[0][:3], V(a[0][:3]) + D.q @ V((0, -.004 * s, -.034 * s * (1 - .3 * abs(u)))), .0075 * s, .0014 * s, .002 * s)
        if i < 10: c.limb(V(a[1][:3]) + D.q @ V((.010 * s, 0, 0)), V(a[1][:3]) + D.q @ V((.010 * s, -.006 * s, .032 * s * (1 - .3 * abs(u)))), .0070 * s, .0012 * s, .002 * s)
    c.add(); inv = q.inverted().to_matrix(); O = np.array(F(0, 0, 0), np.float32); IM = np.array(inv, np.float32)
    def skin(v, n):
        w = (v - O) @ IM.T / s; x, y = np.abs(w[:, 0]), w[:, 1]; rim = np.clip(smooth(x, .245, .335) + smooth(y, .22, .34) + smooth(-w[:, 2], .02, .20), 0, 1); f1, f2 = cells(v, 62, .55); lift = smooth(f2 - f1, .02, .35) * rim; g, _ = cells(v, 260); fr = smooth(w[:, 2], -.12, -.02); wob = fbm(v, 16, 3) * .012; lines = [([(0, .186 + .050 * k), (.07, .206 + .050 * k), (.15, .214 + .052 * k), (.25, .196 + .055 * k)], .0085, .013 - .001 * k) for k in range(4)]
        lines += [([(.026, .030), (.034, .100), (.024, .172)], .010, .022), ([(.0, .046), (.03, .040), (.05, .030)], .007, .012), ([(.0, .020), (.03, .012), (.05, .0)], .007, .012), ([(.088, .046), (.160, .064), (.250, .052)], .009, .014), ([(.086, -.052), (.146, -.084), (.232, -.064)], .010, .020), ([(.090, -.096), (.150, -.134), (.215, -.128)], .010, .016), ([(.072, -.158), (.122, -.245), (.158, -.350), (.150, -.430)], .015, .032), ([(.205, -.150), (.232, -.265), (.205, -.380)], .014, .020), ([(.246, -.180), (.268, -.280), (.240, -.390)], .012, .014), ([(.112, -.398), (.146, -.450), (.142, -.505)], .011, .020), ([(.0, -.452), (.06, -.446), (.110, -.470)], .012, .018)] + [([(.272, .012 - .018 * i), (.335, .045 - .044 * i)], .007, .012) for i in range(4)]
        return lift * .0022 + fbm(v, 34, 5, .55) * .0011 - smooth(g, .35, .1) * .00035 - creases(x + wob, y + wob, lines) * s * fr, dict(x=w[:, 0], y=y, z=w[:, 2], rim=rim, seam=1 - smooth(f2 - f1, .0, .10))
    c.mesh('Head', st(step), skin, 'Face')
    for e in (-1, 1):
        p = F(e * .166, -.004, .044); bpy.ops.mesh.primitive_uv_sphere_add(segments=64, ring_count=32, radius=.078 * s, location=(0, 0, 0)); o = bpy.context.object; o.name = 'Eyeball'; o.data.shade_smooth(); d = (D.q @ V((e * .05, -1, -.04))).normalized(); o.rotation_mode = 'QUATERNION'; o.rotation_quaternion = V((0, 0, 1)).rotation_difference(d); o.location = p; mat(o, 'Iris')
    # Two long feelers from the lip, as an old carp has.
    w = Clay(.004); fw, rt, up = D.q @ V((0, -1, 0)), D.q @ V((1, 0, 0)), D.q @ V((0, 0, 1))
    for e in (-1, 1):
        g = spline([F(e * .062, -.262, .168), F(e * .150, -.262, .225), F(e * .250, -.360, .235), F(e * .300, -.560, .215), F(e * .335, -.800, .260), F(e * .430, -1.020, .330), F(e * .560, -1.120, .340)], 40); w.chain([(*p, max(.0035 * s, .031 * s * (1 - i / 39) ** .8)) for i, p in enumerate(g)])
        for i in range(2, 34): w.groove(.004 * s).ball(g[i], .001, k=.008 * s) if False else None
    w.mesh('Feelers', st(step), lambda v, n: fbm(v, 40, 4) * .0012 + np.sin(v[:, 2] * 260) * .0009, 'Feeler')
    return F


def hair(D, F, sea=(0, .25, 0), beard=1.0, seed=6, step=.0042):
    s = FS; sea = V(sea); b = Clay(.0016); r = np.random.default_rng(seed); fw, rt, up = D.q @ V((0, -1, 0)), D.q @ V((1, 0, 0)), D.q @ V((0, 0, 1)); dn = V((0, 0, -1)); clasp = Clay(.004)
    # The beard: locks from ear to ear, longest in the middle, drawn to a point and bound with two gold rings.
    jaw = [(-.335, -.06, -.14), (-.318, -.22, -.06), (-.235, -.385, .015), (-.120, -.460, .075), (0, -.485, .100), (.120, -.460, .075), (.235, -.385, .015), (.318, -.22, -.06), (.335, -.06, -.14)]; w = spline(jaw, 15)
    for row in range(2):
        for i, p in enumerate(w):
            u = i / 14 * 2 - 1; root = F(p[0] * (1 - .12 * row), p[1] + .05 * row, p[2] - .05 * row); l = (1.45 - .95 * abs(u) ** 1.5) * beard * (1 - .12 * row) * s * r.uniform(.9, 1.1); out = (fw * (.34 - .16 * abs(u)) + rt * u * .26); inward = rt * (-u) * .62
            plume(b, [root, root + out * .22 * s + dn * l * .18, root + out * .34 * s + dn * l * .45 + inward * .10 * s + sea * .05 * l, root + out * .22 * s + dn * l * .74 + inward * .22 * s + sea * .22 * l + rt * s * .05 * sin(i * 2.1), root + out * .20 * s + dn * l + inward * .30 * s + sea * .45 * l + fw * s * .05 * cos(i * 1.7)], .070 * s, 13, .0165 * s, 100 * row + i, .20, 2.4)
    c0 = F(0, -.485, .100)
    for t, q in ((.66, .070), (.80, .052)): clasp.ring(c0 + fw * .10 * s + dn * 1.45 * beard * s * t + sea * (.18 if t < .7 else .30) * s, q * s, .016 * s, Q((1, 0, 0), 0)); clasp.ring(c0 + fw * .10 * s + dn * (1.45 * beard * t + .035) * s + sea * (.18 if t < .7 else .30) * s, q * s, .010 * s)
    for e in (-1, 1):
        plume(b, [F(e * .025, -.268, .172), F(e * .110, -.300, .172), F(e * .215, -.420, .140), F(e * .285, -.600, .150) + dn * .02, F(e * .330, -.790, .185) + sea * .06, F(e * .430, -.880, .215) + sea * .10], .036 * s, 12, .0135 * s, 300 + e, .15, 3)
        plume(b, [F(e * .040, .098, .142), F(e * .130, .150, .138), F(e * .240, .182, .092), F(e * .360, .235, .005), F(e * .450, .330, -.07)], .024 * s, 10, .0105 * s, 320 + e, .12, 2)
    # The mane: thick locks from under the mitre, two of them over each shoulder, the rest down his back and wherever the water throws them.
    N_ = 21
    for layer in range(2):
        for i in range(N_):
            a = radians(-30 + 240 * i / (N_ - 1)); side = cos(a); back = sin(a); root = F(.385 * side * (1 - .06 * layer), .20 - .10 * layer, -.30 - .40 * back); o = (rt * side - fw * back).normalized(); front = 1 if (i < 3 or i > N_ - 4) else 0; l = r.uniform(1.9, 2.6) * s * (1 - .1 * layer); wv = rt * s * .16 * sin(i * 1.9 + layer) - fw * s * .12 * cos(i * 2.3)
            fall = dn * (1 - .30 * min(1, sea.length)); lean = fw * .32 * s if front else V((0, 0, 0))
            plume(b, [root, root + o * .24 * s + dn * .10 * l, root + o * .38 * s + fall * .32 * l + lean + wv * .5 + sea * .14 * l, root + o * .36 * s + fall * .62 * l + lean * 1.5 - wv + sea * .50 * l, root + o * .42 * s + fall * .95 * l + lean * 1.4 + wv + sea * 1.0 * l], .092 * s, 13, .0190 * s, 500 + layer * 50 + i, .24, 2.8)
    b.mesh('Hair', st(step), lambda v, n: (fbm(v, 40, 3) * .0006, dict(low=(np.array(F(0, 0, 0), np.float32)[2] - v[:, 2]) / s)), 'Hair'); clasp.mesh('Clasp', st(.004), None, 'Gold')


def trunk(H, C, D, pose, step=.0068):
    # Neck, chest, belly and arms: every muscle laid in, then cut apart with lines.
    c = Clay(.050 * Z); k3, k2, k1 = .026 * Z, .014 * Z, .009 * Z; mid = lambda t, x, y: C(x, y, -.16).lerp(H(x, y, .10), t); G = lambda deep, pts, w: c.groove(deep * Z).chain(pts, w * Z)
    c.ball(C(0, .012, .015), R(.172, .118, .205), C.q).limb(C(-.170, .008, .150), C(.170, .008, .150), .060 * Z, .060 * Z); [c.limb(C(e * .056, .012, -.10), H(e * .048, .008, .02), .096 * Z, .090 * Z) for e in (-1, 1)]; c.ball(H(0, .012, -.02), R(.146, .112, .115), H.q)
    n0, n1 = C(0, .022, .215), D(0, .035, -.075); c.limb(n0, n1, .070 * Z, .060 * Z, k3)
    for e in (-1, 1):
        c.add().limb(C(e * .030, -.052, .195), D(e * .066, .022, -.045), .017 * Z, .021 * Z, k1).limb(C(e * .024, -.078, .178), C(e * .200, -.030, .185), .0145 * Z, .0125 * Z, k1)       # the neck's cords; collarbones
        c.limb(C(e * .036, .032, .255), C(e * .195, .015, .172), .056 * Z, .048 * Z, k3).ball(C(e * .092, -.086, .072), R(.104, .046, .062), C.q @ turn(0, e * 16, 0), k2).ball(C(e * .086, -.092, .030), R(.096, .042, .048), C.q @ turn(0, e * -10, 0), k2)
        c.ball(C(e * .150, .032, -.045), R(.062, .086, .170), C.q, k3).ball(C(e * .100, .096, .060), R(.080, .030, .100), C.q @ turn(0, 0, e * -12), k2).limb(C(e * .036, .100, .16), mid(.9, e * .036, .092), .034 * Z, .036 * Z, k3)
        c.limb(mid(-.02, e * .040, -.082), mid(1.0, e * .032, -.084), .042 * Z, .034 * Z, k2).ball(mid(.50, e * .120, -.012), R(.046, .078, .115), C.q, k3).ball(C(e * .076, -.118, .040), (.0085 * Z,) * 3, k=.004)
        G(.011, C.L([(e * .185, -.062, .082, .003), (e * .150, -.105, .018, .003), (e * .085, -.134, -.012, .003), (e * .020, -.130, .004, .003)]), .013); G(.008, C.L([(e * .02, -.120, .100, .003), (e * .10, -.118, .112, .003), (e * .19, -.07, .125, .003)]), .013)
        for i in range(5): G(.010, C.L([(e * .108, -.108, -.040 - .036 * i, .003), (e * .150, -.064, -.018 - .036 * i, .003), (e * .176, -.004, .006 - .036 * i, .003)]), .012)
        for i, t in enumerate((-.02, .24, .50, .78)): G(.0095, [(*mid(t, e * .004, -.122), .003), (*mid(t - .02, e * .042, -.126), .003), (*mid(t - .06, e * .080, -.104), .003)], .011)
        G(.012, [(*mid(t, e * (.086 - .020 * t), -.104), .003) for t in np.linspace(-.12, .98, 8)], .014); G(.012, [(*mid(.70, e * .135, -.050), .003), (*H(e * .100, -.098, .035), .003), (*H(e * .048, -.118, -.030), .003), (*H(e * .015, -.122, -.080), .003)], .018); G(.012, C.L([(e * .055, .124, .13, .003), (e * .150, .098, .04, .003), (e * .165, .075, -.06, .003), (e * .08, .110, -.13, .003)]), .018)
        for i in range(3): G(.020, [(*C.at.lerp(D.at, 0), 0)] if False else [(*(n0.lerp(n1, .30 + .17 * i) + C.q @ V((e * .050 * Z, -.040 * Z, .008 * Z))), .002), (*(n0.lerp(n1, .34 + .17 * i) + C.q @ V((e * .068 * Z, -.005 * Z, .012 * Z))), .002), (*(n0.lerp(n1, .36 + .17 * i) + C.q @ V((e * .064 * Z, .028 * Z, .010 * Z))), .002)], .0085)
    G(.014, C.L([(0, -.140, .150, .003), (0, -.138, .06, .003), (0, -.126, -.04, .003)]) + [(*mid(t, 0, -.120), .003) for t in np.linspace(0, 1, 7)], .014); G(.020, C.L([(0, .128, .22, .003), (0, .132, .05, .003), (0, .122, -.12, .003)]) + [(*mid(t, 0, .112), .003) for t in np.linspace(.2, 1, 5)], .024); c.cut().ball(mid(.62, 0, -.128), (.009 * Z, .008 * Z, .012 * Z), k=.006).add(); hands = {}
    for e, k in ((-1, 'R'), (1, 'L')):
        S, E, W = C(e * .222, .010, .132), V(pose['elbow' + k]), V(pose['wrist' + k]); d, f = (E - S).normalized(), (W - E).normalized(); fr = f - d * f.dot(d); fr = fr.normalized() if fr.length > .05 else V((0, -1, 0)); sd = d.cross(fr).normalized(); u = Z; l, m = (E - S).length, (W - E).length; out = (S - C(0, 0, .10)).normalized(); A = lambda t, a=0, b=0: S + d * l * t + fr * a * u + sd * b * u; B = lambda t, a=0, b=0: E + f * m * t + fr2 * a * u + sd * b * u; fr2 = (f.cross(sd)).normalized(); fr2 = fr2 if fr2.dot(d) < 0 else -fr2
        c.limb(S - out * .02 * u, E, .054 * u, .043 * u, k3)
        for b, w in ((-.040, .050), (0, .060), (.040, .050)): c.limb(A(-.02, .020, b * .8) + out * .020 * u, A(.42, .012, b * .35) + out * .012 * u, w * u, .020 * u, k1)                           # the three heads of the shoulder
        c.limb(A(.34, .030, .013), A(.80, .020, .008), .036 * u, .026 * u, k1).limb(A(.34, .030, -.013), A(.80, .020, -.008), .036 * u, .026 * u, k1).limb(A(.24, -.030, .020), A(.70, -.024, .012), .038 * u, .024 * u, k1).limb(A(.24, -.030, -.020), A(.66, -.024, -.012), .038 * u, .024 * u, k1).ball(A(1.0, -.026, 0), (.024 * u,) * 3, k=k2)
        c.limb(E, W, .040 * u, .030 * u, k3); [c.limb(B(.04, a, b), B(q_, a * .5, b * .55), w * u, .019 * u, k1) for a, b, w, q_ in ((.018, .024, .036, .62), (.018, -.024, .036, .58), (-.018, .018, .032, .66), (-.018, -.018, .032, .60), (.0, .034, .026, .50))]
        G(.008, [(*A(t, .012, .046 - .01 * t), .002) for t in np.linspace(.35, .92, 6)], .010); G(.008, [(*A(t, .012, -.046 + .01 * t), .002) for t in np.linspace(.35, .92, 6)], .010); G(-.0045, [(*A(t, .050 - .010 * abs(t - .6), .012 * sin(t * 9)), .001) for t in np.linspace(.3, .95, 10)], .006); G(-.0042, [(*B(t, .040 - .016 * t, .016 * sin(t * 8 + 1)), .001) for t in np.linspace(.08, .95, 12)], .0055); c.add(); hands[k] = (S, E, W, f, sd)
    front = np.array(C.q @ V((0, -1, 0)), np.float32); axis = [(np.array(E, np.float32), np.array(W, np.float32), np.array(sd, np.float32)) for S, E, W, f, sd in hands.values()]; up_ = np.array([(np.array(S, np.float32), np.array(E, np.float32)) for S, E, W, f, sd in hands.values()]); h0 = np.array(H(0, 0, 0), np.float32); cz = np.array(C.q @ V((0, 0, 1)), np.float32); cx = np.array(C.q @ V((1, 0, 0)), np.float32); ca = np.array(C.at, np.float32)
    def skin(v, n):
        w = (v - ca) @ np.stack([cx, -front, cz], 1) / Z; arm = np.zeros(len(v), np.float32); far = np.zeros(len(v), np.float32); h = fbm(v, 30, 5, .55) * .0013; edge = np.zeros(len(v), np.float32); tone = np.zeros(len(v), np.float32)
        for (S_, E_) in up_:
            a = E_ - S_; l = np.linalg.norm(a); a /= l; t = (v - S_) @ a; q_ = np.linalg.norm(v - S_ - np.outer(t, a), axis=1); arm = np.maximum(arm, smooth(t / l, -.05, .28) * (q_ < .22))
        for E_, W_, sd_ in axis:
            a = W_ - E_; l = np.linalg.norm(a); a /= l; t = (v - E_) @ a; o = v - E_ - np.outer(t, a); q_ = np.linalg.norm(o, axis=1); k = (q_ < .15) & (t > -.12) & (t < l * 1.15); y = np.cross(a, sd_); on = smooth(t / l + .22 * fbm(v, 7, 4), .02, .30) * k; hh, ln, idn = scales2(t + 3, np.arctan2(o @ y, o @ sd_), .080, .034); h = h * (1 - on) + on * (hh * .0062 - ln * .0022); edge = np.maximum(edge, ln * on); tone = tone * (1 - on) + on * idn; far = np.maximum(far, on); arm = np.maximum(arm, k * 1.0)
        f1, f2 = cells(v, 46, .5); patch = smooth(fbm(v + 4, 3.2, 5) + .55 * (1 - smooth(n @ front, -.2, .5)) + .4 * arm, .18, .45) * (1 - far); h = h + patch * smooth(f2 - f1, .02, .32) * .0024; low = smooth(-(w[:, 2]), .28, .52)
        return h, dict(w=w[:, 0], y=w[:, 1], z=w[:, 2], arm=arm, far=far, edge=np.maximum(edge, patch * (1 - smooth(f2 - f1, .0, .10)) * .8), tone=tone, face=(n @ front).astype(np.float32), low=low)
    c.mesh('Trunk', st(step), skin, 'Skin'); return hands


def scales2(s, a, girth, size, k=1.25):
    # Like scales(), and a number of its own for every scale, so no two are quite one colour.
    girth = np.broadcast_to(np.asarray(girth, np.float32), s.shape); m = np.maximum(6, 2 * np.round(pi * girth / (size * k))); u = s / size; b = (a / (2 * pi) + .5) * m; h = np.zeros(len(s), np.float32); line = np.zeros(len(s), np.float32); idn = np.zeros(len(s), np.float32); done = np.zeros(len(s), bool)
    for j in (1, 0, -1):
        row = np.floor(u) + j - 1; off = .5 * (row % 2); cb = np.floor(b - off) + .5 + off; du, db = u - row, b - cb; r = np.sqrt((du * .55) ** 2 + (db * 1.02) ** 2); hit = (~done) & (du >= 0) & (r < .98); q = r[hit] / .98; h[hit] = .35 * q + .65 * q ** 3 - .22 * (np.abs(db[hit]) < .035); line[hit] = smooth(r[hit], .86, .96); x = np.sin(row[hit] * 127.1 + np.mod(cb[hit], m[hit]) * 311.7) * 43758.55; idn[hit] = x - np.floor(x); done |= hit
    return h, line, idn


def tail(H, path, step=.0085, girth=1.0):
    # From the hips down: rows of scales along the sides and back, broad pale plates beneath, dark bars across.
    tp = spline(path, 34); n = len(tp); prof = lambda t: np.interp(t, [0, .06, .16, .30, .50, .70, .88, 1], [.138, .150, .152, .136, .104, .068, .038, .020]) * Z * girth; pts = [(*p, float(prof(i / (n - 1)))) for i, p in enumerate(tp)]; c = Clay(.045 * Z).chain(pts); L_ = sum((V(tp[i + 1]) - V(tp[i])).length for i in range(n - 1)); fr0 = np.array(H.q @ V((0, -1, 0)), np.float32)
    def skin(v, m):
        s, a, r = along_from(v, tp, fr0); t = np.clip(s / L_, 0, 1); g = np.interp(t, [0, .06, .16, .30, .50, .70, .88, 1], [.138, .150, .152, .136, .104, .068, .038, .020]) * Z * girth; size = .072; hh, ln, idn = scales2(s + 2, a, g, size); belly = smooth(np.abs(a), .92, .78)      # a = 0 is his front
        y = s / .105; fy = y - np.floor(y); plate = .40 * fy + .60 * fy ** 6; pl = smooth(fy, .90, .985); h = (1 - belly) * (hh * .017 - ln * .005) * np.interp(t, [0, .6, 1], [1, .85, .35]) + belly * (plate * .013 - pl * .006) + smooth(np.abs(np.abs(a) - .85), .06, .0) * -.006
        return h.astype(np.float32) + fbm(v, 24, 4) * .0016, dict(belly=belly, edge=np.where(belly > .5, pl, ln).astype(np.float32), tone=idn, t=t.astype(np.float32), s=s.astype(np.float32), a=a.astype(np.float32))
    c.mesh('Tail', st(step), skin, 'Scales'); return tp, pts


def along_from(v, tp, front):
    from scipy.spatial import cKDTree
    p = np.array(spline(tp, 600), np.float32); d = np.gradient(p, axis=0); d /= np.linalg.norm(d, axis=1, keepdims=True); s = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(p, axis=0), axis=1))]); x = np.zeros_like(p); a = front - d[0] * (front @ d[0]); a /= np.linalg.norm(a)
    for i in range(len(p)): a = a - d[i] * (a @ d[i]); a /= np.linalg.norm(a); x[i] = a
    y = np.cross(d, x); _, i = cKDTree(p).query(v); w = v - p[i]; return s[i] + (w * d[i]).sum(1), np.arctan2((w * y[i]).sum(1), (w * x[i]).sum(1)), np.linalg.norm(w, axis=1)


def tailfins(tp, pts, H, step=.007):
    P = [V(p) for p in tp]; n = len(P); z = Z; e = P[-1]; d = (P[-1] - P[-4]).normalized(); s = d.cross(UP); s = s.normalized() if s.length > .3 else V((1, 0, 0)); u = s.cross(d).normalized()
    for k in (-1, 1): web2('Fluke', [[e - d * .16 * z + s * k * .01, e + d * (.06 + .30 * cos(t)) * z + s * k * (.34 * sin(t)) * z + u * .03 * z * sin(t * 2), e + d * (.12 + .58 * cos(t) ** 1.3 + .12 * (t > 1.0)) * z + s * k * (.86 * sin(t) ** .85 + .02) * .72 * z + u * .05 * z * sin(t * 3)] for t in np.linspace(.03, 1.40, 11)], 22, .06, step)
    rays = []
    for i in range(4, n - 5):
        t = (P[i + 1] - P[i - 1]).normalized(); back = -(H.q @ V((0, -1, 0))); up = back - t * back.dot(t) if i < 9 else UP - t * t.z; up = up.normalized() if up.length > .25 else UP; h = (.06 + .19 * sin(pi * (i - 3) / (n - 7)) ** .8) * z * (1.0 if i % 2 else .80); r = pts[i][3]; rays.append([P[i] + up * r * .7, P[i] + up * (r + h * .55) + t * h * .22, P[i] + up * (r + h) + t * h * .75])
    web2('Dorsal', rays, 10, .20, step)
    for k in (-1, 1): web2('Hip fin', [[H(k * .125, .03, -.06), H(k * (.125 + .15 * cos(a)), .07 + .05 * a, -.06 - .19 * sin(a)), H(k * (.125 + .31 * cos(a)), .15 + .10 * a, -.06 - .41 * sin(a))] for a in np.linspace(.18, 1.42, 9)], 14, .10, step)


def web2(name, rays, n=12, sag=.10, step=.007, mat_='Fin'):
    # A fin with a thickness: rays that taper and fork, skin between them, a ragged edge.
    r_ = np.random.default_rng(len(name) * 7 + len(rays)); W = [spline(r, n) for r in rays]; c = Clay(.004); verts, faces, u_, m = [], [], [], 8
    for r in W: c.chain([(*p, max(.0018, .0085 * (1 - .8 * i / (n - 1)))) for i, p in enumerate(r)])
    for ai, (a, b) in enumerate(zip(W, W[1:])):
        k = len(verts); jag = r_.uniform(.0, .05, m + 1)
        for j in range(m + 1):
            t = j / m
            for i in range(n):
                pull = 1 - sag * 4 * t * (1 - t) - (jag[j] if 0 < j < m else 0); q = min(n - 1, i * pull); i0 = int(q); f = q - i0; i1 = min(n - 1, i0 + 1); pa, pb = V(a[i0]).lerp(V(a[i1]), f), V(b[i0]).lerp(V(b[i1]), f); p = pa.lerp(pb, t); verts.append(tuple(p)); u_.append(i / (n - 1))
        faces += [(k + j * n + i, k + j * n + i + 1, k + (j + 1) * n + i + 1, k + (j + 1) * n + i) for j in range(m) for i in range(n - 1)]
        for j in (2, 4, 6): c.chain([(*verts[k + j * n + i], max(.0012, .0034 * (1 - .7 * i / n))) for i in range(int(n * .30), n)])
    me = bpy.data.meshes.new(name); me.from_pydata(verts, [], faces); me.shade_smooth(); a = me.attributes.new('tipward', 'FLOAT', 'POINT'); a.data.foreach_set('value', np.array(u_, np.float32)); o = bpy.data.objects.new(name, me); sc.collection.objects.link(o); mat(o, mat_); c.mesh(name + ' rays', st(step * .8), None, 'FinRay'); return o


def dress_(H, C, D, F, hands, sea=(0, .2, 0), stole=True, crest=1.0):
    z = Z; T = lambda x, y, h: D(x, y, h); m = Clay(.003 * z)
    # The mitre: two pointed fins, ivory skin on gold ribs, a jewelled band, and two lappets behind.
    for f, lean in ((-1, -.022), (1, .080)):
        rays = []
        for u in np.linspace(-1, 1, 15):
            top = .315 * (1 - abs(u)) ** .70 + .055; bow = f * .072 * sqrt(max(0, 1 - (u * .92) ** 2)); rays.append([T(.082 * u, .035 + bow * 1.03, .100), T(.098 * u, .035 + bow * 1.12 + lean * .3, .100 + top * .42 * crest), T(.102 * u * (1 - .10 * (1 - abs(u))), .035 + bow * .60 + lean, .100 + top * crest)])
        web2('Mitre', rays, 18, .015, .0055, 'Mitre'); edge = [r[-1] for r in rays]; m.chain([(*p, .0068 * z) for p in spline(edge, 60)]); mid = spline(rays[7], 24)
        for w in (-1, 1): m.chain([(*(V(p) + D.q @ V((w * .0125 * z * (1 - .55 * i / 23), 0, 0))), .0042 * z) for i, p in enumerate(mid)])
        for q in np.linspace(.12, .86, 6): i = int(q * 23); m.ball(V(mid[i]) + D.q @ V((0, f * .006 * z, 0)), .0085 * z * (1.15 - .4 * q))
        o = V(mid[12]) + D.q @ V((0, f * .007 * z, 0)); m.limb(o - D.q @ V((.036 * z, 0, 0)), o + D.q @ V((.036 * z, 0, 0)), .0055 * z, .0055 * z); [m.ball(o + D.q @ V((x * z, 0, 0)), .0085 * z) for x in (-.036, .036)]; m.ball(V(edge[7]) + D.q @ V((0, 0, .012 * z)), .0135 * z)
    ring = lambda h, r1, r2, w: [m.limb(T(r1 * cos(2 * pi * i / 40), .035 + r2 * sin(2 * pi * i / 40), h), T(r1 * cos(2 * pi * (i + 1) / 40), .035 + r2 * sin(2 * pi * (i + 1) / 40), h), w * z, w * z) for i in range(40)]
    ring(.092, .090, .108, .0062); ring(.128, .088, .106, .0062); ring(.110, .0875, .1055, .0052)
    gem = Clay(.002)
    for i in range(11): a = -pi / 2 + (i - 5) * .30; p = T(.0905 * cos(a), .035 + .1085 * sin(a), .110); (gem if i % 2 else m).ball(p, (.0105 * z,) * 3)
    for i in range(36): a = 2 * pi * i / 36; m.ball(T(.0915 * cos(a), .035 + .1095 * sin(a), .128), .0036 * z); m.ball(T(.0935 * cos(a), .035 + .1115 * sin(a), .092), .0036 * z)
    # A pectoral cross on a beaded chain; a girdle with a shell for its clasp.
    ch = [(-.165, .02, .190), (-.120, -.095, .13), (-.060, -.142, .055), (0, -.152, .015), (.060, -.142, .055), (.120, -.095, .13), (.165, .02, .190)]; bead = spline([C(*p) for p in ch], 46); [m.ball(p, (.0066 if i % 3 else .0100) * z) for i, p in enumerate(bead)]
    o = C(0, -.166, -.048); X = lambda x, y: o + C.q @ V((x * z, 0, y * z)); [m.limb(X(0, y * .1), X(0, y), .0060 * z, .0098 * z) for y in (.046, -.066)]; [m.limb(X(x * .1, .004), X(x, .004), .0060 * z, .0098 * z) for x in (-.042, .042)]; m.ring(X(0, .004), .024 * z, .0042 * z, C.q @ Q((1, 0, 0), pi / 2)); gem.ball(X(0, .004), (.0125 * z,) * 3)
    for k, (h, r1, r2) in enumerate(((.052, .150, .122), (.018, .154, .126))):
        for i in range(52): a, b = 2 * pi * i / 52, 2 * pi * (i + 1) / 52; m.limb(H(r1 * cos(a), .010 + r2 * sin(a), h), H(r1 * cos(b), .010 + r2 * sin(b), h), .0070 * z, .0070 * z)
    for i in range(26): a = 2 * pi * i / 26; m.ball(H(.155 * cos(a), .010 + .127 * sin(a), .035), .0092 * z)
    b = H(0, -.138, .034); [m.limb(b + H.q @ V((0, 0, -.018 * z)), b + H.q @ V((.044 * z * sin(t), -.010 * z, -.018 * z + .056 * z * cos(t))), .004 * z, .0098 * z) for t in np.linspace(-1.25, 1.25, 7)]
    m.mesh('Regalia', st(.0040), None, 'Gold'); gem.mesh('Gems', st(.0040), None, 'Gem')
    for e in (-1, 1): web2('Ear fin', [[T(e * .074, .025, .025), T(e * (.074 + .085 * cos(a)), .060 + .02 * a, .025 + .095 * sin(a)), T(e * (.074 + .175 * cos(a)), .120 + .02 * a, .025 + .200 * sin(a))] for a in np.linspace(-.65, 1.20, 9)], 12, .13, .006)
    # Tassets of shell round the hips, leaving the front to the stole.
    t = Clay(.012 * z)
    for i in range(11):
        a = radians(-52 + 284 * i / 10); p = H(.158 * cos(a), .010 + .132 * sin(a), -.040); o_ = (H.q @ V((cos(a), sin(a), 0))).normalized(); dn = (H.q @ V((0, 0, -1)) + o_ * .18).normalized(); x = dn.cross(o_).normalized(); q = K._basis(x, dn, o_); t.ball(p + dn * .045 * z, R(.050, .086, .018), q, .004 * z); t.groove(.006 * z).chain([(*(p + dn * k * .1 * z + o_ * .018 * z), .002) for k in np.linspace(-.2, 1.1, 6)], .010 * z).add(); t.horn(p + dn * .118 * z, dn + o_ * .15, .040 * z, .014 * z, (0, 0, 0), 3, tip=.05)
    t.mesh('Tassets', st(.0058), lambda v, n: hide(v, n, .28, 2.6), 'Shell')
    # What is left of the shell on his shoulders: three lames over a cap, spined, broken at the edge; and plates on the forearms with a fin.
    for e, k in ((-1, 'R'), (1, 'L')):
        S, E, W, f, sd = hands[k]; d = (E - S).normalized(); o = (C.q @ V((e * .40, .08, 1))).normalized(); up = (o - d * o.dot(d)).normalized(); x = d.cross(up); q = K._basis(x, d, up); at = S + d * .010 * z + up * .012 * z; s = Clay(.010 * z)
        for i, (l, r) in enumerate(((-.050, .112), (.012, .118), (.072, .110), (.126, .096))): s.ball(at + d * l * z, (r * z, .060 * z, r * .94 * z), q, .003 * z)
        s.cut().ball(at - up * .050 * z + d * .030 * z, R(.098, .200, .104), q, .008 * z); s.ball(at - d * .150 * z - up * .02 * z, .070 * z, k=.015 * z)
        for a in np.linspace(-80, 80, 9): s.ball(at + d * (.186 + .012 * sin(a * .2)) * z + (Q(d, radians(a)) @ up) * .098 * z, .020 * z, k=.004 * z)
        s.add()
        for i, (l, r, hh) in enumerate(((-.050, .112, .10), (.012, .118, .15), (.072, .110, .115), (.126, .096, .07))):
            for a in ((-34, 0, 34) if i % 2 else (-18, 18)): v_ = Q(d, radians(a)) @ up; s.horn(at + d * l * z + v_ * r * .93 * z, v_ + d * -.15, hh * z * (1 - abs(a) / 90), .021 * z, d * -.22, 5, tip=.05, k=.006 * z)
        s.mesh('Pauldron', st(.0062), lambda v, n: hide(v, n, .38, 2.2), 'Shell'); g = Clay(.006 * z); l = (W - E).length; bk = -(f.cross(sd)).normalized(); bk = bk if bk.dot(UP) > -.2 else -bk
        for i in range(4): c0 = E + f * l * (.24 + .165 * i); g.ball(c0 + bk * .016 * z, (.050 * z * (1 - .07 * i), .050 * z * (1 - .07 * i), .040 * z), UP.rotation_difference(f), .003 * z)
        g.cut().limb(E - f * .1 * z - bk * .040 * z, W + f * .05 * z - bk * .034 * z, .056 * z, .046 * z, .006 * z).add(); g.mesh('Vambrace', st(.0052), lambda v, n: hide(v, n, .26, 2.8), 'Shell')
        web2('Arm fin', [[E + f * l * t + bk * .040 * z, E + f * l * (t - .10) + bk * (.040 + .075 * sin(pi * (t - .05))) * z, E + f * l * (t - .26) + bk * (.040 + .155 * sin(pi * (t - .05)) ** .8) * z] for t in np.linspace(.16, .92, 8)], 9, .16, .006)
    if stole:
        for e in (-1, 1): ribbon([C(e * .035, .085, .245), C(e * .100, .020, .262), C(e * .135, -.074, .195), C(e * .140, -.142, .070), C(e * .124, -.146, -.080), C(e * .104, -.138, -.260), H(e * .094, -.158, -.06), H(e * .100, -.176, -.30) + V(sea) * .25, H(e * .112, -.170, -.56) + V(sea) * .6, H(e * .120, -.160, -.80) + V(sea)], .036 * z, C, seed=int(e) + 3, n=140, torn=.06)


def fist(W, f, grip, side, size=1.0, step=.0042):
    # A closed hand round a shaft along 'grip': knuckles, webs, claws. side: toward the thumb's side of the shaft (its near face).
    z = Z * size; f, g = V(f).normalized(), V(grip).normalized(); f2 = (f - g * f.dot(g)).normalized(); n = g.cross(f2).normalized(); n = n if n.dot(V(side)) > 0 else -n; c = Clay(.010 * z); pm = W + f * .040 * z; q = K._basis(n, f2, g); c.limb(W - f * .02 * z, pm, .029 * z, .030 * z, .02 * z).ball(pm + f2 * .006 * z, (.020 * z, .040 * z, .046 * z), q, .016 * z); r = .030 * z
    for i in range(4):
        o = pm + f2 * .040 * z + g * (.036 - .0235 * i) * z - n * .004 * z; ax = o + n * r + f2 * .002 * z; P_ = lambda a, k=1.0: ax + (-n * cos(a) + f2 * sin(a)) * r * k; pts = [o - f2 * .014 * z, P_(.35, 1.02), P_(1.35, 1.08), P_(2.35, 1.05), P_(3.35, .98), P_(3.9, .92)]; rr = (.0135, .0150, .0128, .0135, .0112, .0095); c.chain([(*p, a * z) for p, a in zip(pts, rr)], .004 * z); d = (pts[-1] - pts[-2]).normalized(); c.horn(pts[-1], d, .026 * z, .0078 * z, n * -.2, 4, tip=.04, k=.002 * z)
        c.groove(.003 * z).ball(pts[2] - (ax - pts[2]).normalized() * .012 * z, (.007 * z,) * 3, k=.006 * z).add()
    o = pm + g * .040 * z + n * .010 * z; pts = [o, o + (g * .018 + n * .022 + f2 * .014) * z, o + (g * .010 + n * .046 + f2 * .034) * z, o + (g * -.004 + n * .060 + f2 * .050) * z]; c.chain([(*p, a * z) for p, a in zip(pts, (.018, .0155, .0135, .0100))], .006 * z); d = (pts[-1] - pts[-2]).normalized(); c.horn(pts[-1], d, .024 * z, .0078 * z, (0, 0, 0), 4, tip=.04, k=.002 * z)
    c.mesh('Hand', st(step), lambda v, m: handskin(v, W), 'Skin')


def palm(W, f, up, out, size=1.0, curl=.35, step=.0042):
    # An open hand: fingers spread, webbed between. up: toward the first finger. out: the way the palm looks.
    z = Z * size; f = V(f).normalized(); u = V(up); u = (u - f * u.dot(f)).normalized(); o_ = f.cross(u).normalized(); o_ = o_ if o_.dot(V(out)) > 0 else -o_; c = Clay(.010 * z); pm = W + f * .046 * z; q = K._basis(o_, f, u); c.limb(W - f * .02 * z, pm, .029 * z, .030 * z, .02 * z).ball(pm, (.019 * z, .046 * z, .047 * z), q, .014 * z); tips = []
    for i in range(4):
        b = pm + f * .040 * z + u * (.036 - .024 * i) * z; d = (f + u * (.42 - .27 * i)).normalized(); pts = [b]
        for j, l in enumerate((.040, .032, .026)): d = (d + o_ * curl * (.35 + .25 * j)).normalized(); pts.append(pts[-1] + d * l * z * (1.0 if 0 < i < 3 else .88))
        c.chain([(*p, a * z) for p, a in zip(pts, (.0150, .0138, .0120, .0095))], .004 * z); c.horn(pts[-1], d, .028 * z, .0078 * z, o_ * .25, 4, tip=.04, k=.002 * z); tips.append(pts)
    d = (u * .95 + f * .55 + o_ * .25).normalized(); b = pm + u * .034 * z - f * .012 * z; pts = [b, b + d * .034 * z, b + d * .064 * z + o_ * .008 * z]; c.chain([(*p, a * z) for p, a in zip(pts, (.018, .0145, .0105))], .006 * z); c.horn(pts[-1], (d + o_ * .4), .026 * z, .0078 * z, (0, 0, 0), 4, tip=.04, k=.002 * z); c.mesh('Hand', st(step), lambda v, m: handskin(v, W), 'Skin'); [web2('Hand web', [[p for p in a[:3]], [p for p in b_[:3]]], 6, .30, .006) for a, b_ in zip(tips, tips[1:])]


def handskin(v, W):
    n = len(v); o = np.zeros(n, np.float32); f1, f2 = cells(v, 70, .5); return fbm(v, 60, 4) * .0009 + smooth(f2 - f1, .02, .3) * .0011, dict(w=o, y=o, z=o, arm=o + 1, far=o + .55, edge=(1 - smooth(f2 - f1, .0, .10)) * .6, tone=f1, face=o + .1, low=o)


def trident2(butt, d, up, L=3.6, step=.0046):
    # Black wood, wire-bound; the three horns, clean now, with a sea-green stone where they meet.
    a, d = V(butt), V(d).normalized(); u = V(up); u = (u - d * u.dot(d)).normalized(); w_ = d.cross(u); A = lambda l, x=0, o=0: a + d * l + u * x + w_ * o; b = L - 1.12; w = Clay(.004).limb(A(.18), A(b - .06), .031, .036)
    for k in range(2): w.groove(.004).chain([(*A(l, .034 * cos(l * 16 + pi * k), .034 * sin(l * 16 + pi * k)), .002) for l in np.linspace(.3, b - .3, 150)], .008)
    w.add(); w.mesh('Shaft', st(.0055), lambda v, n: fbm(v, 26, 5) * .0016, 'Iron'); g = Clay(.010); g.horn(A(.24), -d, .46, .043, (0, 0, 0), 6, tip=.02)
    for l, r, t in ((.20, .040, .013), (.27, .041, .008), (.60, .037, .010), (.66, .038, .006), (1.30, .038, .010), (1.36, .039, .006), (b - .42, .040, .008), (b - .34, .041, .013), (b - .26, .042, .008)): g.ring(A(l), r, t, UP.rotation_difference(d), .003)
    for l in np.linspace(1.42, b - .48, 44): g.ring(A(l), .0385, .0052, UP.rotation_difference(d @ Q((1, 0, 0), .0) if False else d), 0)
    g.limb(A(b - .24), A(b - .02), .050, .078).ball(A(b + .02), (.092, .092, .100)); g.chain([(*A(b + .06), .066), (*A(b + .34), .058), (*A(b + .66), .046), (*A(b + .96), .032), (*A(b + 1.30), .0025)], .02)
    for s in (-1, 1):
        g.chain([(*A(b + .04, 0), .056), (*A(b - .01, s * .16), .056), (*A(b + .05, s * .305), .056), (*A(b + .24, s * .385), .051), (*A(b + .50, s * .385), .043), (*A(b + .78, s * .345), .029), (*A(b + 1.06, s * .290), .0025)], .02)
        g.horn(A(b + .66, s * .355), -d * .8 - u * s * .7, .20, .024, (0, 0, 0), 4, tip=.03, k=.006).horn(A(b + .08, s * .315), -d * .9 + u * s * .6, .20, .030, u * s * .2, 5, tip=.03, k=.01).horn(A(b + 1.02, 0), -d * .85 + u * s * .7, .20, .022, (0, 0, 0), 4, tip=.03, k=.006)
        g.groove(.010).chain([(*A(b + .30 + .1 * i, s * .385 + .0, .045), .002) for i in range(5)], .014).add(); g.chain([(*A(b + .16, s * .06, 0), .016), (*A(b + .24, s * .17, 0), .015), (*A(b + .14, s * .25, 0), .013)], .008)
    for s in (-1, 1): g.groove(.012).chain([(*A(b + .15 + .13 * i, 0, s * .058), .002) for i in range(7)], .014).add()
    g.mesh('Tines', st(step), lambda v, n: fbm(v, 18, 5) * .0016, 'Gold'); m = Clay(.003); [m.ball(A(b + .02, 0, s * .072), (.050, .050, .050)) for s in (-1, 1)]; m.mesh('Stone', st(.006), None, 'Gem'); m = Clay(.002); [m.ring(A(b + .02, 0, s * .098), .050, .009, UP.rotation_difference(w_)) for s in (-1, 1)]; m.mesh('Bezel', st(.0045), None, 'Gold'); return A


def recipes2():
    # Kept apart so he reads at a glance: a pale face and front, burning sides, a black-barred back; deep red-orange hair; ivory and gold on his head.
    from paint import _c, blend, ramp, simple
    def grime(c, m, dark, k=.9): return blend(c, _c(dark), np.clip((1 - smooth(m['ao'], .06, .70)) * .8 + smooth(-m['cm'], .10, .60) * .55 + smooth(-m['cv'], .08, .30) * .45, 0, .95) * k)
    def face(m):
        # Drowned: cream with something green under it, wine in the hollows; fire and dark bars creep in from the edges.
        v, q = m['v'], m['paint']; x, y, z = q['x'], q['y'], q['z']; ax = np.abs(x); b = fbm(v, 5, 6, .55); c = ramp(np.clip(.52 + .42 * b, 0, 1), (.0, 'c9ab86'), (.5, 'e6cfa8'), (1., 'f7ead0')); hollow = np.clip(smooth(np.sqrt(((ax - .235) / .10) ** 2 + ((y + .27) / .17) ** 2), 1.2, .2) + .8 * smooth(np.sqrt(((ax - .168) / .15) ** 2 + ((y + .055) / .07) ** 2), 1.2, .3), 0, 1); c = blend(c, _c('7f8a72'), hollow * .55)
        side = np.clip(q['rim'] + .25 * b, 0, 1); c = blend(c, ramp(np.clip(.5 + .8 * b, 0, 1), (.0, 'a83a0a'), (1., 'f28a2a')), side * .92); bar = smooth(np.sin((y + .35 * ax) * 38 + 2 * b), .25, .75) * smooth(ax + .3 * np.clip(y - .15, 0, 1), .21, .33); c = blend(c, _c('3a0e0a'), bar * .80)
        d = np.sqrt((ax - .166) ** 2 + ((y + .002) * 1.6) ** 2); c = blend(c, _c('1c070c'), smooth(d, .140, .080) * .90); c = blend(c, _c('74302c'), smooth(np.sqrt((x / .14) ** 2 + ((y + .372) / .042) ** 2), 1.15, .6) * smooth(z, .05, .1) * .75); c = blend(c, _c('a8543a'), smooth(np.sqrt((x / .06) ** 2 + ((y + .17) / .08) ** 2), 1.3, .5) * .30)
        horn = smooth(z - np.interp(ax, [0, .1, .2, .3, .36], [.19, .165, .125, .045, -.05]), .0, .045) * smooth(y, .075, .11); c = blend(c, _c('5a1206'), horn * .85); c = blend(c, _c('ffb45c'), smooth(horn, .75, 1.) * smooth(m['cv'], .05, .3) * .8)
        c = blend(c, _c('5a1c0c'), q['seam'] * q['rim'] * .55); c = grime(c, m, '2c0a10'); c = blend(c, _c('fff8e6'), smooth(m['cv'], .12, .36) * .30); return c, np.clip(.38 + .15 * b - .08 * q['rim'], .2, .6), 0.
    def skin(m):
        v, q = m['v'], m['paint']; b = fbm(v, 2.2, 6, .55); w = np.abs(q['w']); front = smooth(q['face'], -.10, .45) * smooth(w, .200, .150) * (1 - q['arm']); front = np.clip(front + .20 * b * front, 0, 1); c = ramp(np.clip(.45 + .55 * b, 0, 1), (.0, 'a43a08'), (.45, 'd9661a'), (1., 'f79a3c')); c = blend(c, ramp(np.clip(.5 + .5 * b, 0, 1), (.0, 'e2a878'), (.6, 'f4d3ac'), (1., 'fdeed6')), front * .95)
        c = blend(c, ramp(q['tone'], (.0, 'b8430a'), (.6, 'ee7f22'), (1., 'ffb85c')), q['far'] * .9); back = smooth(-q['face'], .05, .7) * (1 - q['arm']); bar = smooth(np.sin(q['z'] * 44 + 2.4 * b + 9 * w), .30, .80) * np.clip(smooth(q['face'], .35, -.25) + q['arm'] * .55, 0, 1) * (1 - .5 * q['far']); c = blend(c, _c('7a2406'), back * .55); c = blend(c, _c('2a0a0a'), bar * .84)
        c = blend(c, _c('54190a'), q['edge'] * .60 * (1 - front * .6)); c = blend(c, _c('ffd9a4'), smooth(m['cv'], .12, .36) * .35); return grime(c, m, '34100c'), np.clip(.42 + .10 * b - .08 * q['far'], .2, .6), 0.
    def scale(m):
        v, q = m['v'], m['paint']; b = fbm(v, 1.4, 6, .55); a = np.abs(q['a']); up = a / pi; c = ramp(np.clip(q['tone'] * .75 + .28 * b + .12, 0, 1), (.0, '9c3206'), (.35, 'd85c12'), (.75, 'f98c2a'), (1., 'ffc066')); c = blend(c, _c('6a1c06'), smooth(up, .50, .95) * .60); bar = smooth(np.sin(q['s'] * 7.6 + 1.6 * b + 1.1 * np.cos(q['a'])), .30, .72) * smooth(a, .80, 1.25); c = blend(c, _c('1c0a10'), bar * .88)
        c = blend(c, ramp(np.clip(.5 + .8 * b, 0, 1), (.0, 'e0a673'), (.6, 'f6d9b2'), (1., 'fff1da')), q['belly'] * .96); c = blend(c, _c('4a1408'), q['edge'] * (.62 - .25 * q['belly'])); c = blend(c, _c('ffd596'), smooth(m['cv'], .12, .36) * (1 - q['belly']) * .40); c = blend(c, _c('1c0a10'), smooth(q['t'], .86, 1.) * .6); return grime(c, m, '260a08', .85), np.clip(.34 + .10 * b, .18, .5), (1 - q['belly']) * .10
    def hair_(m):
        v = m['v']; g = fbm(v * np.array([1, 1, .35], np.float32), 30, 4, .55); low = m['paint']['low']; c = ramp(np.clip(.36 + .55 * g + .10 * low, 0, 1), (.0, '4a0c02'), (.40, 'b43404'), (.72, 'ee6a12'), (1., 'ffae4a')); c = blend(c, _c('ffc878'), smooth(m['cv'], .14, .40) * .45); return blend(c, _c('1e0402'), np.clip((1 - smooth(m['ao'], .02, .60)) * .92 + smooth(-m['cv'], .06, .26) * .6, 0, .96)), .38, 0.
    paint.RECIPES.update(Face=face, Skin=skin, Scales=scale, Hair=hair_, Feeler=simple('8a2c08', 'f08a34', 7, .32, edge='ffd29a', dirt='2a0804'), FinRay=simple('7a2406', 'e0701c', 6, .4, edge='ffd29a', dirt='2a0804'), Gem=simple('064a42', '18b39a', 6, .08, edge='9affea', dirt='02201c'))
    for k in ('Face', 'Skin', 'Scales', 'Hair', 'FinRay', 'Gem', 'Feeler'):
        n = paint.S(paint._m(k)); a = n.new('ShaderNodeAttribute'); a.attribute_name = 'Col'; b = n.out(a.outputs['Color'], n.attr('Rgh'), n.attr('Met'), n.sum((n.noise(140, 3, .6), .0005)), .35 if k != 'Hair' else .15, sss=.10 if k in ('Face', 'Skin') else 0.); b.inputs['Specular IOR Level'].default_value = .45
        if k == 'Gem': n.put(b.inputs['Emission Color'], '18e0c0'); b.inputs['Emission Strength'].default_value = .5
    for name, a, b, tip in (('Fin', '7a1c08', 'ff8a2c', '1a0a14'), ('Mitre', 'b89a68', 'f6ecd2', 'e8d8b0')):
        n = paint.S(paint._m(name)); g = n.noise(9, 6, .65, .5); col = n.ramp(g, (.3, a), (.7, b)); col = n.mix(n.step(n.attr('tipward'), .55, 1.0), col, tip) if name == 'Fin' else col; t = n.new('ShaderNodeBsdfTranslucent'); d = n.out(col, .34, 0., n.sum((g, .004)), .4); n.put(t.inputs[0], col); mx = n.new('ShaderNodeMixShader'); mx.inputs[0].default_value = .40; o = next(x for x in n.t.nodes if x.type == 'OUTPUT_MATERIAL'); n.t.links.new(d.outputs[0], mx.inputs[1]); n.t.links.new(t.outputs[0], mx.inputs[2]); n.t.links.new(mx.outputs[0], o.inputs[0])
    # An eye with an iris: black round a lit ring, a slot of a pupil. The globe's own +Z looks out.
    n = paint.S(paint._m('Iris')); z = n.new('ShaderNodeSeparateXYZ'); n.put(z.inputs[0], n.at); x, y, w = z.outputs; rr = n.do('ARCTAN2', n.do('SQRT', n.do('ADD', n.do('MULTIPLY', x, x), n.do('MULTIPLY', y, y))), w); ring = n.do('MULTIPLY', n.step(rr, .16, .22), n.step(rr, .60, .50)); slot = n.do('LESS_THAN', n.do('ADD', n.do('MULTIPLY', n.do('ABSOLUTE', x), 60), n.do('MULTIPLY', n.do('ABSOLUTE', y), 16)), .42); spokes = n.noise(1, 3, .5, 0, n.move(scale=(90, 90, 10))); lit = n.do('MULTIPLY', n.do('MULTIPLY', n.step(rr, .62, .48), n.do('SUBTRACT', 1, slot)), n.ramp(spokes, (.3, .45), (.7, 1.))); n.out(n.mix(lit, '120507', '1e7a6a'), .04, 0., None, 1., n.ramp(rr, (.0, 'eafff6'), (.30, '6dffe0'), (.52, '0f8f7c')), n.do('MULTIPLY', lit, 2.6))
