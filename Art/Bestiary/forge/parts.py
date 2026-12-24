# Things most bodies have: hands that close round a haft, feet with toes, eyeballs, teeth, claws, straps, buckles, rivets, cloth.
from forge import *
class Hand:
    # wrist, which way the knuckles are (d), which way the held thing runs (a: from the little finger to the thumb), how big. fingers: how many.
    def __init__(s, wrist, d, a, size=1., fingers=4, curl=(62, 70, 55), palm=.078, spread=0., side=1, thumb=(40, 30), thick=1., inward=None):
        s.w = np.asarray(wrist, float); s.d = unit(d); a = np.asarray(a, float); s.a = unit(a - s.d * (a @ s.d)); s.p = np.cross(s.d, s.a) * side; s.k = size; s.n = fingers; s.t = thick; L = palm * size; s.L = L; s.fingers = []; wd = (.021 if fingers == 4 else .027) * size; s.wd = wd
        for i in range(fingers):
            u = (i - (fingers - 1) / 2); ln = (.92, 1.05, 1., .82)[i] if fingers == 4 else (1., 1.08, .92)[i % 3]; K = s.w + s.d * L * (1 - .05 * u * u) + s.a * (-u) * wd * 1.05 + s.p * .0; ang = 0; pts = [K]; dd = unit(s.d + s.a * (-u) * spread)
            for c, l in zip(curl, (.046, .030, .024)): ang += radians(c); pts.append(pts[-1] + (dd * cos(ang) + s.p * sin(ang)) * l * size * ln)
            s.fingers.append(pts)
        # The thumb crosses from the first finger's side of the palm.
        b = s.w + s.d * L * .28 + s.a * wd * 1.55 + s.p * .012 * size; t1 = b + unit(s.d * .75 + s.a * .55 + s.p * .55) * .040 * size; t2 = t1 + unit(s.d * cos(radians(thumb[0])) + s.p * sin(radians(thumb[0])) * 1. - s.a * .15) * .032 * size; t3 = t2 + unit(s.d * cos(radians(sum(thumb))) * .6 + s.p * .8 - s.a * .5) * .024 * size; s.thumb = [b, t1, t2, t3]
        s.hold = s.w + s.d * L * .92 + s.p * (.020 + .012 * thick) * size                       # the middle of what is held
    def sculpt(s, g, palm, digits, thumb, k=.006, sym=False, nails=True):
        z, w, t = s.k, s.wd, s.t; g.limb(palm, [(*(s.w - s.d * .01 * z), .024 * z * t, .019 * z * t), (*(s.w + s.d * s.L * .45), w * s.n * .50, .017 * z * t), (*(s.w + s.d * s.L * .95), w * s.n * .53, .0145 * z * t)], k * 1.6, wide=s.a, sym=sym); g.ball(palm, s.w + s.d * s.L * .35 + s.a * w * .9 + s.p * .012 * z, (.020 * z * t,) * 3, k * 2, sym=sym); g.ball(palm, s.w + s.d * s.L * .45 - s.a * w * 1.2 + s.p * .010 * z, (.015 * z * t,) * 3, k * 2, sym=sym)
        for i, p in enumerate(s.fingers):
            b = digits[min(i * len(digits) // s.n, len(digits) - 1)] if isinstance(digits, (list, tuple)) else digits; r = w * .47 * t; q = [(*(p[0] - s.d * .018 * z), r * 1.02), (*p[0], r * 1.16), (*lerp(p[0], p[1], .5), r * .92), (*p[1], r * 1.06), (*lerp(p[1], p[2], .5), r * .84), (*p[2], r * .92), (*p[3], r * .66)]; g.limb(b, q, k * .7, wide=s.a, sym=sym, n=17); g.limb(palm, [(*(s.w + s.d * .02 * z - s.p * .014 * z * t + s.a * (-(i - (s.n - 1) / 2)) * w * .5), .003 * z), (*(p[0] - s.p * .010 * z * t), .0038 * z)], k, sym=sym)
        r = w * .56 * t; q = s.thumb; g.limb(thumb, [(*q[0], r * 1.25), (*q[1], r * 1.12), (*lerp(q[1], q[2], .5), r * .95), (*q[2], r * 1.02), (*q[3], r * .72)], k * 1.3, wide=s.a, sym=sym, n=13); return g
    def nails(s, l=.012, w=.0062, sides=6, claw=.35):
        # A nail or a claw on each finger end: (index, mesh); the thumb is -1.
        out = []; z = s.k
        for i, p in list(enumerate(s.fingers)) + [(-1, s.thumb)]: d = unit(p[-1] - p[-2]); b = unit(-s.p if i >= 0 else -s.a); o = np.cross(d, b); b = unit(np.cross(o, d)); at = p[-1] + b * s.wd * .16; out.append((i, swept([(*(at - d * l * z * .7), w * z * .8, w * z * .5), (*at, w * z, w * z * .55), (*(at + d * l * z * .6 - b * l * z * claw * .3), w * z * .6, w * z * .4), (*(at + d * l * z * 1.15 - b * l * z * claw), w * z * .06, w * z * .06)], sides, o, 6)))
        return out
def foot(g, b, ankle, size=1., toes=3, sym=True, out=.12, toe=None, k=.012, heel=1., long=1.):
    # A bare foot standing on the floor under the ankle. Returns where the toes end and which way they point.
    z = size; a = np.asarray(ankle, float); f = unit((out, -1, 0)); r = V(-f[1], f[0], 0); at = lambda x, y, h: V(a[0], a[1], 0) + r * x * z + f * y * z + V(0, 0, h * z); toe = toe or b; g.limb(b, [(*a, .026 * z, .030 * z), (*at(0, .01, .045), .029 * z, .034 * z)], k, sym=sym); g.ball(b, at(0, -.035, .024), V(.027, .032 * heel, .025) * z, k, axes=(r, f, (0, 0, 1)), sym=sym); g.limb(b, [(*at(0, -.01, .045), .027 * z, .034 * z), (*at(.0, .05, .036 * long), .031 * z, .026 * z), (*at(.002, .105 * long, .022), .042 * z, .017 * z)], k, wide=r, sym=sym); g.ball(b, at(.028, .085 * long, .016), V(.016, .026, .015) * z, k, axes=(r, f, (0, 0, 1)), sym=sym); g.ball(b, at(-.030, .075 * long, .015), V(.014, .026, .014) * z, k, axes=(r, f, (0, 0, 1)), sym=sym); ends = []
    for i in range(toes):
        u = (i - (toes - 1) / 2) / max(1, toes - 1) * 2; w = (.0185 if toes == 3 else .0135) * z * (1.15 if u < 0 and False else 1); p0 = at(u * .030, .098 * long - .010 * u * u, .018); p1 = at(u * .037, .128 * long - .012 * u * u, .022); p2 = at(u * .041, .156 * long - .016 * u * u, .011); g.limb(toe, [(*p0, w), (*p1, w * 1.02), (*p2, w * .80)], k * .45, sym=sym, n=9); ends.append((p2, unit(p2 - p1 + V(0, 0, .010 * z))))
    return ends
def orb(c, look, r, sides=16, n=9): return lathe([(r * sin(a), -r * cos(a)) for a in np.linspace(0, pi, n)], c, look, sides)
def fang(at, d, l, w, bend=(0, 0, 0), sides=7, side=(1, 0, 0), flat=.8): d = unit(d); at = np.asarray(at, float); b = np.asarray(bend, float) * l; return swept([(*(at - d * l * .3), w * .85, w * flat * .85), (*(at + d * l * .2 + b * .05), w, w * flat), (*(at + d * l * .65 + b * .45), w * .60, w * flat * .6), (*(at + d * l + b), w * .05, w * .05)], sides, side, 7)
def strap(body, pts, w=.018, t=.005, lift=.002, n=40, closed=False, k=1.):
    # A belt pulled over a body: its middle line laid on the surface, flat to it. Returns the mesh and the line with its outward directions.
    q = curve(np.asarray(pts, float), n); p, d = body.on(q, 9)
    for _ in range(3): p[1:-1] = (p[:-2] + p[2:]) / 4 + p[1:-1] / 2; d[1:-1] = (d[:-2] + d[2:]) / 4 + d[1:-1] / 2
    if closed: p[0] = p[-1] = (p[0] + p[-1]) / 2; d[0] = d[-1] = d[0] + d[-1]
    d /= np.linalg.norm(d, axis=1, keepdims=True); hold = body.at(p); p = p + d * np.clip(lift - hold, 0, None)[:, None]; r = []; T = np.gradient(p, axis=0); T /= np.linalg.norm(T, axis=1, keepdims=True); S = np.cross(T, d); S /= np.linalg.norm(S, axis=1, keepdims=True); prof = [(-1, 0), (-1, .7), (-.86, 1), (-.3, 1.12), (.3, 1.12), (.86, 1), (1, .7), (1, 0)]; P = np.stack([p + S * a * w + d * (b * t) for a, b in prof], 1); R, c = P.shape[:2]; i = np.arange(R - 1)[:, None] * c; j = np.arange(c)[None]; j1 = (j + 1) % c; f = np.concatenate([np.stack([i + j, i + j1, i + c + j1], -1).reshape(-1, 3), np.stack([i + j, i + c + j1, i + c + j], -1).reshape(-1, 3)]); v = P.reshape(-1, 3)
    if not closed: L = (R - 1) * c; f = np.concatenate([f, [[0, k + 1, k] for k in range(1, c - 1)], [[L, L + k, L + k + 1] for k in range(1, c - 1)]])
    m = (v.astype(np.float32), f.astype(np.int32)); vol = np.einsum('ij,ij->i', v[f[:, 0]] - p.mean(0), np.cross(v[f[:, 1]] - p.mean(0), v[f[:, 2]] - p.mean(0))).sum(); m = m if ((normals(*m)[len(prof) * (R // 2) + 3] @ d[R // 2]) > 0) else (m[0], m[1][:, ::-1].copy()); return m, p + d * t, d, T
def stud(at, n, r=.006, h=.004, sides=8): return lathe([(r, -h * .6), (r, 0), (r * .85, h * .55), (r * .45, h * .92), (0, h)], at, n, sides)
def buckle(at, n, t, w=.024, h=.020, r=.0032):
    # A square ring with its tongue, lying on a strap: n out of it, t along it.
    n, t = unit(n), unit(t); s = np.cross(n, t); at = np.asarray(at, float) + n * r * .8; c = [at + s * w * a + t * h * b for a, b in ((-1, -.8), (-.8, -1), (.8, -1), (1, -.8), (1, .8), (.8, 1), (-.8, 1), (-1, .8))]; return joined(swept([(*p, r) for p in c], 6, n, closed=True), swept([(*(at - t * h), r * .7), (*(at + n * r * .9), r * .75), (*(at + t * h * 1.05 + n * r * .8), r * .5)], 5, s, 6))
def orient(m, inside=None):
    # Faces outward (for a closed mesh).
    v, f = m; c = v.mean(0); vol = np.einsum('ij,ij->i', v[f[:, 0]] - c, np.cross(v[f[:, 1]] - c, v[f[:, 2]] - c)).sum(); return m if vol > 0 else (v, f[:, ::-1].copy())
def rag(top, fall, wide, long, rows=9, cols=7, thick=.004, ragged=.35, seed=0, folds=3., deep=.012, out=(0, -1, 0), flare=.15):
    # A torn hanging of cloth from a line (top: places), folds running down it, its hem in tatters.
    r = np.random.default_rng(seed); T = curve(np.asarray(top, float), cols); o = unit(out); P = np.zeros((rows, cols, 3)); ln = long * (1 - ragged * r.random(cols)); ph = r.uniform(0, 6)
    for j in range(cols):
        for i in range(rows): u = i / (rows - 1); s = (j / (cols - 1) - .5) * 2; P[i, j] = T[j] + np.asarray(fall, float) * ln[j] * u + (T[-1] - T[0]) * s * flare * .5 * u + o * (deep * sin(folds * pi * j / (cols - 1) * 2 + ph) * (.2 + u) + .010 * u * sin(3 * u + ph))
    th = np.full((rows, cols), thick); th[-1] *= .4; return orient(sheet(P, th))
def draped(body, top, fall, wide, long, lift=.010, over=.022, inside=.06, edge=.0062, **k):
    # A hanging that goes over a belt: outside it the cloth, a fold along the top, and the end of it tucked in behind. top: places near the belt's middle.
    p, d = body.on(curve(np.asarray(top, float), 9), 9); d = d * (1, 1, 0); d /= np.maximum(np.linalg.norm(d, axis=1, keepdims=True), 1e-6); up = np.array((0, 0, over)); q = p + d * lift + up; m = [rag(q, fall, wide, long, **k), swept([(*x, edge, edge * .72) for x in p + d * lift * .5 + up + (0, 0, edge * .2)], 8, (0, 0, 1), 15)]
    if inside: m.append(rag(p + d * .001 + up, (0, 0, -1), 0, inside, rows=4, cols=7, thick=.003, ragged=.2, folds=k.get('folds', 3.), deep=.001, out=k.get('out', (0, -1, 0)), flare=0))
    return joined(*m)
def scales(body, X, N, step, tall, tilt=.26, back=(0, .85, -.45), gap=.0045, reach=.15, keel=.10, rough=.010, warp=.016, worn=(.030, .020), keep=None, seed=3):
    # Armour grown out of a hide: every block a cell round its own seed (X, pointing N), its rear edge tipped up over the next, worn at the rim, a
    # deep joint between. tall, reach: one figure or one a seed. keep(points, distance, which seed) -> how far each point may be from its seed (metres).
    g = body.field(step, .09); X = np.asarray(X, float); t = cKDTree(X); top = float(np.max(tall)) + .07; m = (g.g < top) & (g.g > -.03); P = g.points()[m]; b0 = g.g[m]; w = P + warp * np.stack([fbm(P * 8, 2, k) for k in (1, 2, 3)], 1); d, i = t.query(w, 3, workers=-1); a = X[i[:, 0]]; own = i[:, 0]
    e = np.min([(d[:, j] ** 2 - d[:, 0] ** 2) / (2 * np.maximum(np.linalg.norm(X[i[:, j]] - a, axis=1), 1e-6)) for j in (1, 2)], 0); bk = np.asarray(back, float); bk = np.broadcast_to(bk, X.shape) - N * (np.broadcast_to(bk, X.shape) * N).sum(1, keepdims=True); bk = bk / np.maximum(np.linalg.norm(bk, axis=1, keepdims=True), 1e-6); lie = w - a
    H = np.broadcast_to(np.asarray(tall, float), len(X))[own] + (lie * bk[own]).sum(1) * tilt - np.abs((lie * np.cross(bk[own], N[own])).sum(1)) * keel + rough * fbm(P * 26, 4, seed + 2) + rough * .6 * fbm(P * 9, 2, seed + 3) - worn[1] * smooth(e, worn[0], .006) ** 2; far = np.broadcast_to(np.asarray(reach, float), len(X))[own]
    if keep is not None: far = np.minimum(far, keep(P, b0, own))
    out = np.full(g.g.shape, step * 3, np.float32); out[m] = np.maximum(np.maximum(b0 - H, -(b0 + .012)), np.maximum(gap - e, d[:, 0] - far)); return Grid(np.where(g.g < -.03, step * 2, out), g.org, step)
def belted(line, soft=.07, ways=(('Ear', 'Head'), ('Jaw', 'Neck'))):
    # A coat with a belt round it: above the belt it goes with the hip and never with a thigh, which would drag it out from under the belt when the knees
    # come up; below, the thighs take it over within `soft`. ways: whose share goes to whom besides (a collar is not to follow the ears).
    def f(v, w, names):
        w = np.array(w, np.float32); up = np.clip((v[:, 2] - line + soft) / soft, 0, 1); up = up * up * (3 - 2 * up)
        for i, n in enumerate(names):
            if n.startswith('Thigh') or n.startswith('Shin'): x = w[:, i] * up; w[:, i] -= x; w[:, names.index('Hip')] += x
            for a, b in ways:
                if n.startswith(a): w[:, names.index(b)] += w[:, i]; w[:, i] = 0
        return w
    return f
