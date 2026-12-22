# Hair and beard, soaked: big locks first, each a planned line that clings to him; every lock then splits into thin waving cords that run out to points.
# Each lock also names the chain of bones it will swing on (see chains()). Nothing passes through him.
from flesh import *
from view import tris
from strands import KINDS


class Groom:
    def __init__(s, X, J, seed=5): s.v, s.n = X.v.astype(np.float64), X.n; s.tree = cKDTree(s.v); s.J = J; s.r = np.random.default_rng(seed); s.locks = []; s.strips = []
    def away(s, p): d, i = s.tree.query(p, 4); n = s.n[i].mean(1); n /= np.linalg.norm(n, axis=1, keepdims=True); return ((p - s.v[i].mean(1)) * n).sum(1), n
    def clear(s, p, gap, times=3):
        # Push places out of him until they lie 'gap' above the skin.
        p = np.array(p, float); g = np.broadcast_to(gap, len(p))
        for _ in range(times): h, n = s.away(p); k = h < g; p[k] += (n * (g - h)[:, None])[k]
        return p
    def cling(s, p, gap, hold):
        # Wet hair lies against what it hangs over: draw places in toward 'gap' above the skin, as firmly as 'hold' says.
        p = np.array(p, float)
        for _ in range(3): h, n = s.away(p); k = (h > gap) & (h < .09); p[k] -= (n * ((h - gap) * hold)[:, None])[k]
        return p
    def on(s, p, lift=0.): i = s.tree.query(p)[1]; return s.v[i] + s.n[i] * lift, s.n[i]
    def lock(s, pts, width, n, kinds=(0, 1, 2, 3), root=.02, gap=(.002, .008), wave=.007, hold=.0, name='mane', seg=12, chain='', long=1., pitch=.062, spray=1.0, cross=True, ease=1.):
        # pts: the planned line from the root. n cords in it, each about width/2 thick at the root. root: how wide a patch of skin they start from.
        # wave, pitch: how far a cord swings from its line and how long each swing is. spray: how far they part toward the ends. ease: over 1, more of its joints lie near the root, where it goes round the skull.
        r = s.r; m = 30; g = _even(curve(pts, 40), m); t = np.linspace(0, 1, m); gp = np.interp(t, [0, .25, 1], [gap[0], gap[1], gap[1]])
        if hold: g = s.cling(g, gp, np.interp(t, [0, .5, 1], [hold, hold, hold * .8])); 
        for _ in range(3): g[1:-1] = (g[:-2] + 2 * g[1:-1] + g[2:]) / 4
        g[2:] = s.clear(g[2:], gp[2:]); g = _even(g, m); T = _unit(np.gradient(g, axis=0)); O = _calm(s.away(g)[1], 8); O = _unit(O - T * (O * T).sum(1, keepdims=True)); S = np.cross(T, O); L = np.linalg.norm(np.diff(g, axis=0), axis=1).sum(); s.locks.append((g, name, chain, len(s.strips)))
        for c in range(n):
            u = ((c + .5) / n * 2 - 1) if n > 1 else 0; u += r.uniform(-.12, .12); lay = r.uniform(0, 1); ph, k, hand = r.uniform(0, 6.283), 2 * pi * L / (pitch * r.uniform(.75, 1.35)), r.choice((-1, 1)); am = wave * r.uniform(.6, 1.3) * np.interp(t, [0, .15, .5, 1], [0, .25, .8, 1.15]); part_ = np.interp(t, [0, .3, .7, 1], [.55, .55, .70, .95]) ** (1 / max(spray, .2)); side = u * width * part_ + am * np.sin(k * t + ph) + r.normal(0, .004) * t ** 2; lift = lay * .010 * np.interp(t, [0, .2, 1], [.1, .8, 1.]) + am * .55 * np.cos(k * t + ph) * hand; p = g + S * side[:, None] + O * lift[:, None]
            rp, _ = s.on(g[0] + S[0] * u * root + np.array((0, 0, r.uniform(-.005, .005))), -.0012); q = np.clip(1 - t / .14, 0, 1)[:, None] ** 1.5; p = p + (rp - p[0]) * q; end = r.uniform(.72, 1.0) if n > 2 else 1.; p = _even(p[:max(8, int(m * end))] , m); p[2:] = s.clear(p[2:], np.interp(t[2:], [0, .15], [.0010, .0028]), 2); ti = np.linspace(0, 1, seg + 1) ** ease; p = _even(p, 160)[np.round(ti * 159).astype(int)]; p[1:] = s.clear(p[1:], np.interp(ti[1:], [0, .05], [.0016, .0030]) + lay * .0022, 3) if ease != 1 else p[1:];  T2 = _unit(np.gradient(p, axis=0)); O2 = np.stack([np.interp(ti, t, O[:, j]) for j in range(3)], 1); O2 = _unit(O2 - T2 * (O2 * T2).sum(1, keepdims=True)); S2 = np.cross(T2, O2); w0 = width / max(1.6, n ** .5 * 1.05) * r.uniform(.85, 1.2); wd = w0 * np.interp(ti, [0, .12, .45, .8, 1], [.75, 1., .82, .60, .34]); kind = int(r.choice(kinds)); tw = r.normal(0, .16) + .35 * np.sin(ti * k * .5 + ph) * ti
            for x in ((0, 1) if cross and c % 2 == 0 else (0,)):
                a = (tw + (radians(68) if x else 0) * np.interp(ti, [0, .18], [.15, 1]))[:, None]; A = S2 * np.cos(a) + O2 * np.sin(a); N_ = np.cross(A, T2); s.strips.append(dict(p=p, side=A, n=N_ * np.where((N_ * O2).sum(1) < 0, -1, 1)[:, None], w=wd * (.75 if x else 1), kind=kind if not x else int(r.choice(kinds)), lay=lay, name=name, chain=chain, len=L * end, flat=bool(x), at=end, ti=ti))
        return s
    def mesh(s, names=None):
        # Every cord as a ribbon, cupped when it is the one that faces out. Normals lean round so it lights as a wet cord and not as tape.
        V, N, T, F, G, Tn = [], [], [], [], [], []; w = 1 / KINDS; b = 0; s.who = []
        for q in s.strips:
            if names and q['name'] not in names: continue
            m = len(q['p']); flip = (q['lay'] * 977 % 1) > .5; u0, u1 = q['kind'] * w + .002, (q['kind'] + 1) * w - .002; u0, u1 = (u1, u0) if flip else (u0, u1); tv = 1 - q.get('ti', np.linspace(0., 1., m)) * .99; cols = ((-1, 0., u0), (1, 0., u1)) if q['flat'] else ((-1, 0., u0), (0, .16, (u0 + u1) / 2), (1, 0., u1)); k = len(cols); v = np.stack([q['p'] + (q['side'] * c / 2 + q['n'] * h) * q['w'][:, None] for c, h, _ in cols], 1); nn = np.stack([_unit(q['n'] + q['side'] * c * .55) for c, _, _ in cols], 1); t = np.stack([np.stack([np.full(m, x), tv], 1) for _, _, x in cols], 1); i = np.arange(m - 1)[:, None] * k + b; F.append(np.concatenate([np.stack([i[:, 0] + c, i[:, 0] + c + 1, i[:, 0] + c + k + 1, i[:, 0] + c + k], 1) for c in range(k - 1)])); V.append(v.reshape(-1, 3)); N.append(nn.reshape(-1, 3)); T.append(t.reshape(-1, 2)); G.append(np.repeat(np.linspace(0, q['at'], m), k)); Tn.append(np.repeat(q['side'] * (-1 if flip else 1), k, 0)); s.who += [q['chain']] * (m * k); b += m * k
        M = Mesh(np.concatenate(V), np.concatenate(F), np.concatenate(T), np.concatenate(F)); M.nn = np.concatenate(N).astype(np.float32); M.tan = np.concatenate(Tn).astype(np.float32); M.along = np.concatenate(G); return M


def _unit(a): return a / np.maximum(np.linalg.norm(a, axis=-1, keepdims=True), 1e-9)
def _even(p, n): s = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(p, axis=0), axis=1))]); return np.stack([np.interp(np.linspace(0, s[-1], n), s, p[:, k]) for k in range(3)], 1)
def _calm(a, k):
    for _ in range(k): b = a.copy(); b[1:-1] = (a[:-2] + 2 * a[1:-1] + a[2:]) / 4; a = b
    return _unit(a)


ROWS = [([(.0735, -.040, 1.110), (.071, -.062, 1.082), (.064, -.088, 1.050), (.050, -.114, 1.026), (.032, -.134, 1.010), (.014, -.144, 1.003), (0, -.146, 1.002)], 1.0, .010), ([(.071, -.040, 1.072), (.067, -.064, 1.032), (.052, -.098, 1.000), (.032, -.122, .985), (.012, -.134, .980)], .92, .004), ([(.060, -.036, 1.016), (.048, -.068, .988), (.026, -.095, .974), (.0, -.106, .970)], .80, .0)]
def beard(G, long=1.0):
    F = lambda x, z: G.v[(k := np.flatnonzero((abs(G.v[:, 0] - x) < .006) & (abs(G.v[:, 2] - z) < .006) & (G.n[:, 1] < .1)))[G.v[k, 1].argmin()]]; r = G.r
    # Three rows of roots, ear to ear, and up the cheek before the ear. The middle is longest; every lock leans in toward the breastbone, waving.
    for ri, (row, lk, out) in enumerate(ROWS):
        n = (10, 7, 4)[ri]; q = curve(row, n)
        for i, p in enumerate(q):
            for sg in ((1, -1) if p[0] > .004 else (1,)):
                u = max(0., p[0] / .072); root, nr = G.on(p * (sg, 1, 1)); ez = 1.0 - (.325 - .185 * u ** 1.2) * long * lk + r.uniform(-.018, .018); ex = sg * (.020 + .054 * u) * r.uniform(.8, 1.15); mid = (root[2] + ez) / 2; fy = -.146 - .026 * (1 - u) - out; w1, w2 = r.uniform(-.008, .008, 2)
                pts = [root, root + nr * .010 + np.array((0, -.003, -.013)), (sg * abs(root[0]) * 1.0 + sg * .003, min(root[1] - .024, fy + .012 + .045 * u), root[2] - .055), (ex * 1.16 + w1, fy - .010 + .035 * u, mid - .012), (ex * .84 + w2, fy - .004 + .030 * u, ez + .05), (ex * .70 - w1, fy + .010 + .026 * u, ez)]
                G.lock(pts, .026 - .003 * ri, (6, 5, 4)[ri], (0, 1, 2, 3, 4) if ri else (1, 2, 3, 4, 5), .011, (.003, .010), .0062, 0, 'beard', 13, ('beardM' if u < .30 else 'beardL' if sg > 0 else 'beardR'), pitch=.060, spray=1.3)
    # Moustache: rooted under the nose, combed down over the lip and out past the corners of the mouth, dripping to a point.
    for sg in (1, -1):
        for k, (x0, z0, w, n) in enumerate(((.0035, 1.0500, .010, 3), (.0095, 1.0515, .011, 4), (.0165, 1.0510, .011, 4), (.0235, 1.0480, .011, 4), (.0300, 1.0430, .011, 3), (.0345, 1.0370, .010, 3))):
            p = F(sg * x0, z0); e = .046 + .0045 * k; G.lock([p, p + (sg * .0030, -.0050, -.0050), p + (sg * (.010 + .002 * k), -.0085, -.0130), (sg * (.034 + .0050 * k), p[1] + .008 + .002 * k, 1.012 - .003 * k), (sg * e, p[1] + .006, .970 - .006 * k), (sg * (e + .006), p[1] + .010, .905 + .008 * k)], w, n, (0, 2, 3, 4), .0050, (.0018, .006), .0040, 0, 'beard', 12, 'beardL' if sg > 0 else 'beardR', pitch=.055, spray=.8)
    # Brows: short, coarse, combed out along the ridge and left to hang wet over the lids at their outer ends.
    for sg in (1, -1):
        for k, u in enumerate(np.linspace(0, 1, 13)):
            x, z = .0090 + .0500 * u, np.interp(u, [0, .35, .7, 1], [1.1365, 1.1440, 1.1515, 1.1530]); p = F(sg * x, z); l = .012 + .008 * sin(pi * min(1, u * .8 + .15)) + .004 * u; up = .45 - .35 * u
            for j, dz in enumerate((-.0014, .0016)): q = F(sg * x, z + dz); G.lock([q, q + np.array((sg * .30, -.22, .40 * up + .15)) * l, q + np.array((sg * .70, -.22, .55 * up)) * l, q + np.array((sg * 1.05, -.10, .50 * up - .22)) * l], .0058, 2, (4, 5, 4, 6), .0022, (.0006, .0020), .0008, 0, 'brow', 5, '', pitch=.03, spray=1.1, cross=False)
    for x in (-.012, -.004, .004, .012): p = F(x, 1.0215); G.lock([p, p + (0, -.006, -.008), p + (x * .3, -.013, -.045), p + (x * .2, -.012, -.100)], .012, 2, (2, 3, 4), .004, (.002, .008), .004, 0, 'beard', 9, 'beardM')


def mane(G):
    # Rooted under the circlet. seat() is the crown's own measure of his head.
    from regalia import seat
    r = G.r; root = lambda a, dz=.004: G.on(seat(radians(a), dz, -.004))[0]
    # Down the back, slicked to the skull and the nape, then parting over the shoulder blades. Two layers.
    for lay, (n, dz, ln) in enumerate(((12, .004, 1.0), (11, -.022, .90))):
        for i in range(n):
            a = 26 + 128 * (i + .5 * lay) / (n - 1); p = root(a, dz); c, s_ = cos(radians(a)), sin(radians(a)); ez = .665 + .07 * abs(c) + r.uniform(-.03, .03) + (1 - ln) * .35; x1 = c * .150 + r.uniform(-.012, .012); w = r.uniform(-.012, .012, 3)
            G.lock([p, G.on((c * .084, -.045 + .098 * s_, 1.135))[0], G.on((c * .076, .010 + .045 * s_, 1.060))[0], G.on((c * .084, .060, .985))[0], (x1 * .80 + w[0], .098, .905), (x1 + w[1], .118, .815), (x1 * 1.02 + w[2], .116, (.815 + ez) / 2), (x1 * .98 - w[1], .112, ez)], .034, 5, (0, 1, 2, 3), .015, (.002, .006 + .005 * (1 - lay)), .0072, .75, 'mane', 14, 'backL' if c > .30 else 'backR' if c < -.30 else 'backM', pitch=.075, spray=1.25)
    # Before and behind the ears: down the side of the neck, over the collarbone, onto the breast.
    for sg in (1, -1):
        for k, (a, x1, x2, y2, ez) in enumerate(((-54, .082, .096, -.106, .800), (-45, .084, .106, -.104, .770), (-35, .086, .122, -.092, .745), (-24, .088, .136, -.074, .770), (-12, .090, .146, -.050, .800), (2, .088, .148, -.015, .835), (15, .086, .140, .030, .850))):
            aa = a if sg > 0 else 180 - a; p = root(aa); w = r.uniform(-.008, .008, 3); G.lock([p, G.on((sg * .083, p[1] * .92 + .004, 1.135))[0], (sg * x1, p[1] * .78 + .004, 1.065), (sg * (x1 + .002), p[1] * .55, .995), (sg * (x1 + .018 + w[0]), y2 * .62, .945), (sg * (x2 + w[1]), y2 - .012, .880), (sg * (x2 + .004 + w[2]), y2 - .040, (.88 + ez) / 2), (sg * (x2 - .006 - w[1]), y2 - .044, ez)], .030, 5, (0, 1, 2, 3, 4), .012, (.002, .007), .0070, .55, 'mane', 14, 'frontL' if sg > 0 else 'frontR', pitch=.070, spray=1.25)
    for i in range(14): a = r.uniform(-50, 230); p = root(a); c, s_ = cos(radians(a)), sin(radians(a)); back = s_ > .3; G.lock([p, G.on((c * .085, -.045 + .098 * s_, 1.130))[0] + np.array((c, s_, 0)) * .010, (c * .100, s_ * .07 - .01, 1.04), (c * .125, .10 * s_ + (.02 if back else -.03), .95), (c * .15 + r.uniform(-.02, .02), .13 if back else -.11, .82)], .030, 1, (6, 7, 5), .006, (.004, .018), .012, 0, 'loose', 12, ('backM' if abs(c) < .3 else 'backL' if c > 0 else 'backR') if back else ('frontL' if c > 0 else 'frontR'), cross=False)
