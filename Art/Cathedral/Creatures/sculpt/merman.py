# The Sea Bishop, sculpted: what has been living in the crab. Built from the places of his joints, so he can be posed.
# Measures are a man's, times SCALE. He faces -Y; +X is his left.
from relics import *
SCALE = 1.75


class Frame:
    def __init__(s, at, q): s.at, s.q = V(at), q
    def __call__(s, x, y, z): return s.at + s.q @ (V((x, y, z)) * SCALE)
    def L(s, pts): return [(*s(*p[:3]), p[3] * SCALE) for p in pts]


def R(*v): return tuple(k * SCALE for k in v)
def turn(x=0, y=0, z=0): return Q((0, 0, 1), radians(z)) @ Q((0, 1, 0), radians(y)) @ Q((1, 0, 0), radians(x))


def along(v, path):
    # For every point: how far down a path of (x,y,z) it lies, how far round it, and which way is out.
    from scipy.spatial import cKDTree
    p = np.array(spline(path, 400), np.float32); d = np.gradient(p, axis=0); d /= np.linalg.norm(d, axis=1, keepdims=True); s = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(p, axis=0), axis=1))]); x = np.zeros_like(p); a = np.array([1, 0, 0], np.float32)
    for i in range(len(p)): a = a - d[i] * (a @ d[i]); a /= np.linalg.norm(a); x[i] = a
    y = np.cross(d, x); _, i = cKDTree(p).query(v); w = v - p[i]; return s[i] + (w * d[i]).sum(1), np.arctan2((w * y[i]).sum(1), (w * x[i]).sum(1)), np.linalg.norm(w, axis=1)


def scales(s, a, girth, size):
    # Overlapping scales: each lifts toward its free edge, which lies toward the tail. Gives height (0..1) and a line at every edge.
    n = np.maximum(6, np.round(2 * pi * girth / (size * 1.25))); u = s / size; b = (a / (2 * pi) + .5) * n; h = np.zeros(len(s), np.float32); line = np.zeros(len(s), np.float32); done = np.zeros(len(s), bool)
    for k in (1, 0, -1):
        row = np.floor(u) + k - 1; off = .5 * (row % 2); cb = np.floor(b - off) + .5 + off; du, db = (u - row), (b - cb) * 1.0; r = np.sqrt((du * .56) ** 2 + (db * 1.05) ** 2); hit = (~done) & (du >= 0) & (r < .98); h[hit] = (r[hit] / .98) ** 1.5; line[hit] = smooth(r[hit], .86, .97); done |= hit
    return h, line


def figure(pose, tail, wet=True):
    # pose: hip, waist and chest places with their turns, head turn, elbows and wrists. tail: places from the hips down.
    H, C, D = Frame(*pose['hip']), Frame(*pose['chest']), Frame(*pose['head']); c = Clay(.055 * SCALE); k3 = .03 * SCALE; k2 = .018 * SCALE
    # The trunk.
    c.ball(C(0, .01, .01), R(.172, .118, .205), C.q).limb(C(-.170, .005, .150), C(.170, .005, .150), .062 * SCALE, .062 * SCALE); [c.limb(C(e * .054, .010, -.10), H(e * .046, .005, .05), .100 * SCALE, .092 * SCALE) for e in (-1, 1)]; c.ball(H(0, .01, .0), R(.150, .112, .115), H.q)
    mid = lambda t, x, y: C(x, y, -.16).lerp(H(x, y, .10), t)
    for e in (-1, 1):
        c.ball(C(e * .088, -.084, .060), R(.102, .050, .076), C.q @ turn(0, e * 14, 0), k2).ball(C(e * .148, .030, -.045), R(.064, .086, .165), C.q, k3).limb(C(e * .034, .030, .250), C(e * .185, .015, .165), .056 * SCALE, .046 * SCALE, k3).ball(C(e * .088, .088, .055), R(.066, .028, .088), C.q @ turn(0, 0, e * -12), k2)
        for i in range(4): c.groove(.010 * SCALE).chain(C.L([(e * .112, -.098, -.030 - .042 * i, .003), (e * .150, -.050, -.012 - .042 * i, .003), (e * .165, .000, .006 - .042 * i, .003)]), .016 * SCALE)
        c.add(); c.limb(mid(-.05, e * .040, -.078), mid(1.0, e * .032, -.080), .040 * SCALE, .034 * SCALE, k3)
        c.ball(mid(.55, e * .118, -.010), R(.046, .078, .105), C.q, k3)
        for i, t in enumerate((.02, .30, .58)): c.groove(.0105 * SCALE).chain([(*mid(t, e * .004, -.112), .003), (*mid(t - .03, e * .040, -.116), .003), (*mid(t - .07, e * .076, -.100), .003)], .014 * SCALE)
        c.groove(.012 * SCALE).chain([(*mid(t, e * (.082 - .02 * t), -.095), .003) for t in np.linspace(-.1, .95, 7)], .018 * SCALE); c.groove(.010 * SCALE).chain([(*mid(.62, e * .125, -.055), .004), (*H(e * .085, -.100, .010), .004), (*H(e * .030, -.112, -.075), .004)], .022 * SCALE); c.groove(.010 * SCALE).chain(C.L([(e * .165, -.055, .055, .003), (e * .120, -.110, .000, .003), (e * .045, -.120, -.006, .003), (e * .008, -.115, .020, .003)]), .018 * SCALE)
        # Gills, three cuts over the ribs.
        for i in range(3): c.groove(.016 * SCALE).chain(C.L([(e * .128, -.070, -.050 - .026 * i, .002), (e * .150, -.030, -.040 - .026 * i, .002), (e * .156, .012, -.026 - .026 * i, .002)]), .009 * SCALE)
        c.add()
    c.groove(.014 * SCALE).chain(C.L([(0, -.125, .125, .003), (0, -.118, .03, .003), (0, -.108, -.06, .003)]) + [(*mid(t, 0, -.108), .003) for t in np.linspace(0, .95, 6)], .020 * SCALE); c.groove(.018 * SCALE).chain(C.L([(0, .118, .20, .004), (0, .122, .05, .004), (0, .112, -.12, .004)]) + [(*mid(t, 0, .104), .004) for t in np.linspace(.2, 1, 5)], .030 * SCALE).add()
    # Neck and head: the same face the shell wore.
    n0, n1 = C(0, .020, .215), D(0, .035, -.085); c.limb(n0, n1, .072 * SCALE, .062 * SCALE, k3); [c.limb(C(e * .020, -.045, .195), D(e * .062, .020, -.055), .017 * SCALE, .019 * SCALE, k2 * .7) for e in (-1, 1)]; c.ball(D(0, .035, .055), R(.079, .098, .090), D.q, k3); fs = .222 * SCALE; fq = D.q @ Q((1, 0, 0), radians(90)); face_ = lambda x, y, z: D.at + D.q @ (V((x * fs, -.052 * SCALE - z * fs, .012 * SCALE + y * fs))); visage(c, face_, fq, fs)
    for e in (-1, 1): c.cut().ball(face_(e * .175, .018, .118), (.080 * fs, .040 * fs, .05 * fs), fq, .012 * fs).add()
    # Arms.
    hands = {}
    for e, k in ((-1, 'R'), (1, 'L')):
        S, E, W = C(e * .218, .008, .130), V(pose['elbow' + k]), V(pose['wrist' + k]); d = (E - S).normalized(); f = (W - E).normalized(); fr = f - d * f.dot(d); fr = fr.normalized() if fr.length > .05 else V((0, -1, 0)); bk = -fr; u = SCALE
        c.ball(S + d * .02 * u, (.080 * u, .082 * u, .080 * u), k=k3).limb(S, E, .056 * u, .046 * u, k3).ball(S + d * .060 * u + (S - C(0, 0, .1)).normalized() * .014 * u, (.070 * u, .072 * u, .082 * u), k=k2); L_ = (E - S).length
        c.limb(S + d * L_ * .36 + fr * .024 * u, S + d * L_ * .72 + fr * .020 * u, .046 * u, .036 * u, k2).limb(S + d * L_ * .30 + bk * .026 * u, S + d * L_ * .66 + bk * .022 * u, .046 * u, .032 * u, k2); M_ = (W - E).length; sd = d.cross(f); sd = sd.normalized() if sd.length > .05 else V((e, 0, 0))
        c.limb(E, W, .044 * u, .031 * u, k3).limb(E + f * M_ * .12 + sd * .019 * u, E + f * M_ * .54 + sd * .010 * u, .043 * u, .027 * u, k2).limb(E + f * M_ * .10 - sd * .018 * u, E + f * M_ * .50 - sd * .008 * u, .041 * u, .027 * u, k2); hands[k] = (S, E, W, f, sd)
    # The tail: heavy at the hips as thighs are, long, and flattened toward the end.
    tp = spline(tail, 26); prof = lambda t: (np.interp(t, [0, .10, .22, .45, .70, .90, 1], [.128, .148, .142, .108, .066, .036, .022])) * SCALE
    pts = [(*p, float(prof(i / 25))) for i, p in enumerate(tp)]; c.chain(pts, .05 * SCALE)
    top_, down = np.array(C.at, np.float32), np.array(H.at, np.float32); front = np.array(C.q @ V((0, -1, 0)), np.float32); line = [tuple(C(0, 0, .02))] + [tuple(H(0, 0, .02))] + [tuple(p) for p in tp[2:]]
    armw = [(np.array(E, np.float32), np.array(W, np.float32)) for _, E, W, _, _ in hands.values()]
    def skinny(v, n):
        s, a, r = along(v, line); L0 = (H(0, 0, .02) - C(0, 0, .02)).length; g = np.maximum(r, .05); size = np.interp(s - L0, [-.6, .3, 2.0, 4.5], [.052, .082, .080, .05]).astype(np.float32); on = smooth(s - L0 + fbm(v, 4, 4) * .34, -.16, .14); arm = np.zeros(len(v), np.float32); h = fbm(v, 14, 5, .55) * .0045; edge = np.zeros(len(v), np.float32)
        hh, ln = scales(np.cumsum(np.zeros(1)) [0] + s, a, np.interp(s - L0, [0, 1, 2, 3.5, 4.5], [.24, .24, .17, .09, .05]), .078); body_ = np.minimum(on, 1); h = h * (1 - body_) + body_ * (hh * .020 - ln * .006); edge = ln * body_
        for A_, B_ in armw:
            d = B_ - A_; l = np.linalg.norm(d); d = d / l; t = ((v - A_) @ d); q = np.linalg.norm(v - A_ - np.outer(t, d), axis=1); w = smooth(t / l + fbm(v, 6, 3) * .2, .15, .45) * (q < .16) * (t < l * 1.1)
            if w.max() > 0: x = np.array([d[1], -d[0], 0], np.float32); x /= np.linalg.norm(x) + 1e-6; y = np.cross(d, x); o = v - A_; h2, l2 = scales(t, np.arctan2(o @ y, o @ x), np.full(len(v), .075, np.float32), .036); h = h * (1 - w) + w * (h2 * .007 - l2 * .002); edge = np.maximum(edge, l2 * w); arm = np.maximum(arm, w)
        pale = smooth(n @ front + .25 * fbm(v, 2, 4), -.05, .75); return h, dict(scale=np.maximum(body_, arm), edge=edge, pale=pale, down=(s - L0).astype(np.float32), ang=a.astype(np.float32))
    c.mesh('Body', st(.0085), skinny, 'Skin'); fins(tp, pts, H, C); return H, C, D, hands, face_, fs


def web(name, rays, mat_='Fin', ribs=.010, n=14, sag=.10):
    # A fin: rays (lists of places from root to tip) with skin between them, its free edge drawn in between the points.
    c = Clay(.01); verts, faces = [], []; W = [spline(r, n) for r in rays]; m = 7
    for r in W: c.chain([(*p, ribs * (1 - .75 * i / (n - 1))) for i, p in enumerate(r)])
    for a, b in zip(W, W[1:]):
        k = len(verts)
        for j in range(m + 1):
            t = j / m
            for i in range(n): pull = 1 - sag * 4 * t * (1 - t); q = min(n - 1, i * pull); i0 = int(q); f = q - i0; i1 = min(n - 1, i0 + 1); pa = V(a[i0]).lerp(V(a[i1]), f); pb = V(b[i0]).lerp(V(b[i1]), f); verts.append(tuple(pa.lerp(pb, t)))
        faces += [(k + j * n + i, k + j * n + i + 1, k + (j + 1) * n + i + 1, k + (j + 1) * n + i) for j in range(m) for i in range(n - 1)]
    me = bpy.data.meshes.new(name); me.from_pydata(verts, [], faces); me.shade_smooth(); o = bpy.data.objects.new(name, me); sc.collection.objects.link(o); mat(o, mat_); c.mesh(name + ' rays', st(.007), None, 'FinRay'); return o


def fins(tp, pts, H, C):
    # Fluke, a ragged ridge down the back, and a pair at the hips.
    P = [V(p) for p in tp]; e = P[-1]; d = (P[-1] - P[-3]).normalized(); s = d.cross(UP if abs(d.z) < .9 else V((0, 1, 0))).normalized(); u = s.cross(d); z = SCALE
    for k in (-1, 1): web('Fluke', [[e - d * .10 * z, e + d * (.10 + .30 * cos(t)) * z + s * k * (.50 * sin(t)) * z, e + d * (.16 + .62 * cos(t) - .10 * sin(t)) * z + s * k * (1.02 * sin(t) ** .9 + .02) * .62 * z] for t in np.linspace(.05, 1.42, 7)], n=16)
    rays = []
    for i in range(3, 17):
        t = (P[i + 1] - P[i - 1]).normalized(); o = (H.q @ V((0, 1, 0))) if i < 5 else None; up = s.cross(t).normalized() if False else (UP - t * t.z); up = up.normalized() if up.length > .2 else V((0, 1, 0)); back = up if up.length else UP; h = (.15 * sin(pi * min(1, (i - 2) / 14)) + .03) * z * (1.15 if i % 2 else .85); r = pts[i][3]; rays.append([P[i] + back * r * .8, P[i] + back * (r + h * .6) + t * h * .25, P[i] + back * (r + h) + t * h * .7])
    web('Ridge', rays, n=8, sag=.16)
    for k in (-1, 1): web('Hip fin', [[H(k * .13, .02, -.05), H(k * (.13 + .13 * cos(a)), .06 + .06 * a, -.05 - .16 * sin(a)), H(k * (.13 + .26 * cos(a)), .13 + .12 * a, -.05 - .34 * sin(a))] for a in np.linspace(.35, 1.45, 6)], n=10)


def vest(H, C, D, hands, face_, fs, sea=(0, .25, 0), crest=1.0, stole=True):
    # What makes him a bishop: the mitre that is a crest, pieces of the shell he wore, a stole, a mane and beard like the sea's own weed.
    z = SCALE; m = Clay(.012 * z); T = lambda x, y, h: D(x, y, h)
    for f, lean in ((-1, -.020), (1, .075)):
        rays = []
        for u in np.linspace(-1, 1, 11):
            top = .30 * (1 - abs(u)) ** .72 + .060; bow = f * .070 * sqrt(max(0, 1 - (u * .92) ** 2)); rays.append([T(.080 * u, .035 + bow * 1.02, .100), T(.096 * u, .035 + bow * 1.12 + lean * .3, .100 + top * .42 * crest), T(.100 * u * (1 - .10 * (1 - abs(u))), .035 + bow * .62 + lean, .100 + top * crest)])
        web('Mitre', rays, 'Mitre', .0060 * z, 14, .02); rim_ = [r[-1] for r in rays]; m.chain([(*p, .0075 * z) for p in spline(rim_, 44)]); m.chain([(*p, .0100 * z * (1 - .3 * i / 13)) for i, p in enumerate(spline(rays[5], 14))]); m.ball(rays[5][-1], .016 * z)
        for q in (.36, .62): p = spline(rays[5], 14)[int(q * 13)]; m.limb(V(p) - D.q @ V((.030 * z * (1.3 - q), 0, 0)), V(p) + D.q @ V((.030 * z * (1.3 - q), 0, 0)), .0075 * z, .0075 * z)
    for i in range(28): a, b = 2 * pi * i / 28, 2 * pi * (i + 1) / 28; m.limb(T(.086 * cos(a), .035 + .104 * sin(a), .098), T(.086 * cos(b), .035 + .104 * sin(b), .098), .0085 * z, .0085 * z).limb(T(.084 * cos(a), .035 + .102 * sin(a), .124), T(.084 * cos(b), .035 + .102 * sin(b), .124), .006 * z, .006 * z)
    for x in (-.05, 0, .05): m.ball(T(x, -.066 + abs(x) * .22, .111), (.012 * z,) * 3)
    # A pectoral chain and the great clasp of the cope.
    ch = [(-.150, .02, .185), (-.110, -.085, .12), (-.055, -.128, .05), (0, -.142, .015), (.055, -.128, .05), (.110, -.085, .12), (.150, .02, .185)]; p = [C(*q) for q in spline(ch, 34)]; [m.ball(q, .0095 * z if i % 2 else .0065 * z) for i, q in enumerate(p)]; o = C(0, -.150, -.028); m.limb(o + C.q @ V((0, 0, .040 * z)), o - C.q @ V((0, 0, .062 * z)), .0075 * z, .0075 * z).limb(o + C.q @ V((-.036 * z, 0, .008 * z)), o + C.q @ V((.036 * z, 0, .008 * z)), .0075 * z, .0075 * z).ring(o + C.q @ V((0, 0, .010 * z)), .022 * z, .0045 * z, C.q @ Q((1, 0, 0), pi / 2)); m.mesh('Regalia', st(.0055), None, 'Gold')
    for e in (-1, 1): web('Ear fin', [[T(e * .076, .020, .030), T(e * (.076 + .075 * cos(a)), .055 + .02 * a, .030 + .085 * sin(a)), T(e * (.076 + .150 * cos(a)), .110 + .02 * a, .030 + .175 * sin(a))] for a in np.linspace(-.5, 1.1, 6)], n=9, ribs=.007 * z)
    # Shell still on his shoulders and forearms, broken where it tore free.
    for e, k in ((-1, 'R'), (1, 'L')):
        S, E, W, f, sd = hands[k]; d = (E - S).normalized(); o = (C.q @ V((e * .35, .10, 1))).normalized(); up = (o - d * o.dot(d)).normalized(); x = d.cross(up); q = K._basis(x, d, up); s = Clay(.03 * z); at = S + d * .030 * z + up * .012 * z
        s.ball(at + up * .020 * z, R(.108, .118, .092), q); s.cut().ball(at - up * .020 * z + d * .010 * z, R(.098, .150, .088), q, .012 * z).ball(at - d * .120 * z - up * .040 * z, .070 * z, k=.02 * z).ball(at + x * .090 * z + d * .100 * z, .036 * z, k=.01 * z).add()
        for a, l in ((-52, .075), (-26, .110), (2, .145), (30, .105), (56, .070)): v_ = Q(d, radians(a)) @ up; s.horn(at + up * .020 * z + v_ * .084 * z, v_ + d * -.25, l * z, .026 * z, d * -.25, 5, .06)
        for i in range(3): s.groove(.012 * z).chain([(*(at + up * .020 * z + (Q(d, radians(a)) @ up) * .098 * z + d * (-.03 + .042 * i) * z), .003) for a in np.linspace(-80, 80, 9)], .016 * z)
        s.add(); s.mesh('Pauldron', st(.0085), lambda v, n: hide(v, n, .45, 1.8), 'Shell'); g = Clay(.02 * z); l = (W - E).length; bk = -(E - S).cross(f).cross(f).normalized() if (E - S).cross(f).length > .02 else UP
        for i in range(3): t = .30 + .19 * i; c0 = E + f * l * t; g.ball(c0 + bk * .013 * z, R(.043 - .004 * i, .043 - .004 * i, .036), UP.rotation_difference(f), .008 * z); g.horn(c0 + bk * .040 * z, bk + f * -.5, .055 * z, .013 * z, f * -.2, 4, .05)
        g.mesh('Vambrace', st(.0075), lambda v, n: hide(v, n, .35, 2.2), 'Shell')
    # Mane and beard: thick wet strands, each its own curl, thrown by 'sea'.
    sea = V(sea); h = Clay(.006 * z); r_ = np.random.default_rng(6)
    for i in range(120):
        a = r_.uniform(-.35, pi + .35); b = r_.uniform(.0, .085); p0 = T(.074 * cos(a), .040 + .088 * sin(a) * (1 if sin(a) > -.2 else .5), b); out = (p0 - T(0, .03, .0)).normalized(); l = r_.uniform(.30, .62) * z; c1, c2, w = r_.uniform(0, 6.28), r_.uniform(.7, 1.6), r_.uniform(.02, .05) * z; side = out.cross(UP).normalized(); pts = []
        for t in np.linspace(0, 1, 15): pts.append((*(p0 + out * (.075 * z * sin(min(1, t * 2) * pi / 2)) + (UP * -(1 - .4 * sea.length) + sea * 1.5) * l * t ** 1.25 + side * w * sin(c1 + t * 7 * c2) * t + sea * .3 * l * sin(t * 4 + c1) * t), max(.003, .0135 * z * (1 - t) ** .6 * (.55 + .45 * sin(pi * min(1, t * 1.4 + .25))))))
        h.chain(pts)
    for i in range(30):
        x = r_.uniform(-.34, .34); y = -.40 - .10 * (1 - (x / .34) ** 2); p0 = face_(x, y, .07 - .55 * x * x); l = r_.uniform(.16, .36) * z * (1 - 1.1 * abs(x)); c1, w = r_.uniform(0, 6.28), r_.uniform(.010, .028) * z; dn = (D.q @ V((x * .25, -.35, -1))).normalized(); side = dn.cross(D.q @ V((0, -1, 0))).normalized()
        h.chain([(*(p0 + dn * l * t + side * w * sin(c1 + t * 8) * t + sea * .5 * l * t * t), max(.0025, .0115 * z * (1 - t) ** .65)) for t in np.linspace(0, 1, 12)])
    h.mesh('Mane', st(.0062), lambda v, n: fbm(v, 22, 3) * .003, 'Mane')
    # The stole: two bands from the back of the neck down the front, long, gold at the ends.
    if stole:
        for e in (-1, 1): ribbon([C(e * .035, .075, .235), C(e * .090, .020, .245), C(e * .118, -.066, .185), C(e * .122, -.128, .070), C(e * .112, -.134, -.080), C(e * .100, -.128, -.260), H(e * .102, -.140, -.10) + sea * .10, H(e * .118, -.145, -.36) + sea * .35, H(e * .135, -.130, -.62) + sea * .8], .034 * z, C, seed=int(e) + 3)
    eyes = [face_(e * .175, .018, .075) for e in (-1, 1)]
    for p in eyes: bpy.ops.mesh.primitive_uv_sphere_add(segments=32, ring_count=16, radius=.040 * fs, location=p); o = bpy.context.object; o.data.shade_smooth(); mat(o, 'EyeLit')


def ribbon(path, half, C, seed=0, n=90, mat_='Stole', torn=.10):
    p = [V(q) for q in spline(path, n)]; verts, uv, edge, s = [], [], [], 0; r = np.random.default_rng(seed); ph = r.uniform(0, 6)
    for i in range(n):
        if i: s += (p[i] - p[i - 1]).length
        t = (p[min(n - 1, i + 1)] - p[max(0, i - 1)]).normalized(); out = (p[i] - C(0, 0, 0)); out = (out - t * out.dot(t)).normalized(); x = t.cross(out).normalized(); w = half * (1 + .35 * max(0, i / n - .75) * 4 * .5)
        for j in range(13): k = j / 6 - 1; verts.append(tuple(p[i] + x * k * w + out * (.012 * SCALE * (1 - k * k) + .02 * SCALE * sin(k * 3 + s * 5 + ph) * (i / n) ** 2))); uv.append((k * w + w, s)); edge.append(w * (1 - abs(k)))
    L_ = s; edge = [min(e, L_ - uv[i][1]) for i, e in enumerate(edge)]; faces = [(i * 13 + j, i * 13 + j + 1, (i + 1) * 13 + j + 1, (i + 1) * 13 + j) for i in range(n - 1) for j in range(12) if not (i > n * (1 - torn) and r.random() < .35)]
    me = bpy.data.meshes.new('Stole'); me.from_pydata(verts, [], faces); l = me.uv_layers.new(name='UVMap'); vi = np.empty(len(me.loops), np.int32); me.loops.foreach_get('vertex_index', vi); l.data.foreach_set('uv', np.array(uv, np.float32)[vi].ravel()); a = me.attributes.new('hem', 'FLOAT', 'POINT'); a.data.foreach_set('value', np.array(edge, np.float32)); me.shade_smooth(); o = bpy.data.objects.new('Stole', me); sc.collection.objects.link(o); m = o.modifiers.new('Thick', 'SOLIDIFY'); m.thickness = .014; mat(o, mat_)


def hand(W, f, grip, thumb, size=1.0, open_=False, spread=None):
    # A webbed hand: round a shaft that runs along 'grip', or spread flat on something.
    z = SCALE * size; f, g = V(f).normalized(), V(grip).normalized(); t = V(thumb).normalized(); c = Clay(.016 * z); pm = W + f * .045 * z; q = K._basis(g.cross(f).normalized(), f, g) if abs(g.dot(f)) < .95 else Q((1, 0, 0, 0)); c.ball(pm, (.018 * z, .046 * z, .040 * z), q).limb(W, pm, .024 * z, .026 * z)
    n = g.cross(f).normalized() * (1 if g.cross(f).dot(t) > 0 else -1)
    for i in range(4):
        o = pm + f * .036 * z + g * (.030 - .020 * i) * z
        if open_: d = (f + g * (.35 - .24 * i)).normalized(); pts = [o, o + d * .032 * z + n * .006 * z, o + d * .062 * z + n * -.002 * z, o + d * .088 * z + n * -.016 * z]
        else: r = .026 * z; cc = o + n * r; pts = [o, cc + (-n * cos(1.0) + f * sin(1.0)) * r, cc + (-n * cos(2.3) + f * sin(2.3)) * r, cc + (-n * cos(3.5) + f * sin(3.5)) * r * .95]
        c.chain([(*p, (.0125 - .0018 * j) * z) for j, p in enumerate(pts)], .008 * z); d = (pts[-1] - pts[-2]).normalized(); c.horn(pts[-1], d, .024 * z, .007 * z, (0, 0, 0), 3, .05)
    o = pm + g * .030 * z; c.chain([(*o, .015 * z), (*(o + g * .022 * z + n * .020 * z + f * .012 * z), .0125 * z), (*(o + g * .016 * z + n * .044 * z + f * .026 * z), .011 * z)], .010 * z); c.mesh('Hand', st(.0055), lambda v, n_: (fbm(v, 30, 4) * .0016, dict(scale=np.full(len(v), .6, np.float32), edge=np.zeros(len(v), np.float32), pale=np.full(len(v), .15, np.float32), down=np.zeros(len(v), np.float32), ang=np.zeros(len(v), np.float32))), 'Skin')


def trident(butt, d, up, L=3.55):
    # Dark wood bound in gold wire; and the three horns, clean now.
    a, d = V(butt), V(d).normalized(); u = V(up); u = (u - d * u.dot(d)).normalized(); A = lambda l, x=0, o=0: a + d * l + u * x + d.cross(u) * o; w = Clay(.01).limb(A(.18), A(L - 1.05), .034, .038); w.mesh('Shaft', st(.0075), lambda v, n: fbm(v * np.array([1, 1, 1], np.float32), 12, 5) * .005, 'Iron'); g = Clay(.03)
    g.horn(A(.22), -d, .42, .045, (0, 0, 0), 5, .03); [g.ring(A(l), .043, .011, UP.rotation_difference(d), .006) for l in (.20, .27, .62, .66, .70, 1.5, 1.54, 1.58, L - 1.35, L - 1.22, L - 1.18)]; b = L - 1.10
    g.ball(A(b), (.095, .095, .10)).chain([(*A(b, 0), .070), (*A(b + .30), .062), (*A(b + .62), .050), (*A(b + .92), .036), (*A(b + 1.22), .003)], .03)
    for s in (-1, 1): g.chain([(*A(b + .06, 0), .06), (*A(b + .02, s * .16), .058), (*A(b + .08, s * .30), .056), (*A(b + .26, s * .375), .052), (*A(b + .52, s * .375), .044), (*A(b + .78, s * .335), .030), (*A(b + 1.02, s * .285), .003)], .03); g.horn(A(b + .60, s * .350), -d * .75 - u * s * .6, .17, .024, (0, 0, 0), 3, .04).horn(A(b + .10, s * .30), -d + u * s * .5, .16, .03, (0, 0, 0), 4, .04)
    for s in (-1, 1): g.horn(A(b + .92, 0), -d * .8 + u * s * .6, .17, .024, (0, 0, 0), 3, .04)
    g.mesh('Tines', st(.006), None, 'Gold'); return A


def recipes():
    paint.cloth('Stole', '3a0a1e', '7d1a3e', 'e0ac4c', ((.0, .012), (.019, .024)), False)
    # An orange creature, but a deep-sea one: cream before, fire along the sides, near black down the back, barred like a tiger.
    from paint import _c, blend, ramp
    def skin(m):
        v, n, q = m['v'], m['n'], m['paint']; ao, cv, cm = m['ao'], m['cv'], m['cm']; b = fbm(v, 1.6, 6, .55); pale = q['pale']; sc_ = q['scale']; bar = smooth(np.sin(q['down'] * 8.5 + 2.2 * b + .9 * np.cos(q['ang'])), .35, .85) * smooth(.72 - pale, .0, .5) * smooth(q['down'], -.9, .2)
        c = ramp(np.clip(.10 + .80 * pale + .28 * b, 0, 1), (.0, '4a1206'), (.28, 'b03a08'), (.55, 'f07a1c'), (.80, 'ffb066'), (1., 'f7dcb4')); c = blend(c, _c('2a0a08'), bar * .86); e = q['edge']; c = blend(c, _c('ffcf86'), smooth(cv, .02, .10) * .45 * (1 - e)); c = blend(c, _c('330b04'), e * .62 * sc_)
        c = blend(c, _c('200606'), np.clip((1 - smooth(ao, .25, .9)) * .85 + smooth(-cm, .05, .45) * .55, 0, .95)); c = blend(c, _c('6a2a3a'), smooth(fbm(v + 11, 5, 5), .10, .4) * .22 * (1 - sc_)); r = np.clip(.42 - .14 * sc_ + .12 * b, .18, .6); return c, r, sc_ * .12
    from paint import simple, shell as sh
    paint.RECIPES.update(Skin=skin, Mane=simple('4a0d04', 'f0741a', 5, .36, edge='ffc27a', dirt='180402', edge_at=.6), FinRay=simple('5a1606', 'c9561a', 6, .4, edge='ffd29a', dirt='1a0503'))
    for k in ('Skin', 'Mane', 'FinRay'):
        n = paint.S(paint._m(k)); a = n.new('ShaderNodeAttribute'); a.attribute_name = 'Col'; n.out(a.outputs['Color'], n.attr('Rgh'), n.attr('Met'), n.sum((n.noise(70, 3, .6), .0012)), .45, sss=.10)
    for name, a, b, glow in (('Fin', '3a0a10', 'ff7a22', .25), ('Mitre', '5a1408', 'ffa648', .30)):
        n = paint.S(paint._m(name)); g = n.noise(6, 6, .65, .5); col = n.ramp(g, (.3, a), (.72, b)); t = n.new('ShaderNodeBsdfTranslucent'); d = n.out(col, .32, 0., n.sum((g, .006)), .5); n.put(t.inputs[0], col); mx = n.new('ShaderNodeMixShader'); mx.inputs[0].default_value = .45; o = next(x for x in n.t.nodes if x.type == 'OUTPUT_MATERIAL'); n.t.links.new(d.outputs[0], mx.inputs[1]); n.t.links.new(t.outputs[0], mx.inputs[2]); n.t.links.new(mx.outputs[0], o.inputs[0])
    n = paint.S(paint._m('EyeLit')); n.out('ffffff', .2, 0., glow='7dffe6', power=9.)
