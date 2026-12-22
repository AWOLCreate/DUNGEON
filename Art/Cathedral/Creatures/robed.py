# People in long clothes: what the Penitent and the Vigil Saint are both built on. A man (MakeHuman's CC0 body, bishop/human.py) for whatever of him
# shows, a skeleton, and cloth hung round him as rings that know how they fold. Metres, of a man 1.75 high; faces -Y; stands on z 0.
from maker import *
from maker import _named
from kit import tube, turned, grid, slab, Part, Mesh, curve, ramp01, frames
from human import Human, smooth_quads, normals
import stuff
from stuff import dome, sd_seg
from noise import *
from math import *
unit = lambda d: np.asarray(d, float) / np.linalg.norm(d)


FINGERS = {2: 'Index', 3: 'Middle', 4: 'Ring', 5: 'Little'}


class Man:
    def __init__(s, targets, high=1.75, free=(), **macro):
        # free: the fingers (2 to 5) that have bones of their own; the rest go together as one row ('Grip').
        s.h = h = Human(); h.macro(**macro); [h.add(n, k) for n, k in targets.items()]; v = h.v; b = np.unique(h.f[h.part('body')]); lo, hi = v[b, 2].min(), v[b, 2].max(); s.k = high / (hi - lo); s.v = (v - (0, 0, lo)) * s.k; s.w = h.weights(len(s.v)); s.high = high; s.free = tuple(free)
    def j(s, n): return s.h.joint('joint-' + n, s.v)
    def bones(s):
        # name -> (head, tail, parent). Hands have one bone to a row of knuckles, the four fingers shutting together, but for those that are free.
        j = s.j; B = {}; up = lambda p, z: np.asarray(p, float) + (0, 0, z)
        hip = (j('l-upper-leg') + j('r-upper-leg')) / 2; sp = [j(f'spine-{i}') for i in (4, 3, 2, 1)]; B['Root'] = ((0, 0, 0), (0, .2, 0), ''); B['Hips'] = (hip, sp[0], 'Root'); B['Spine'] = (sp[0], sp[2], 'Hips'); B['Spine2'] = (sp[2], sp[3], 'Spine'); B['Chest'] = (sp[3], j('neck'), 'Spine2'); B['Neck'] = (j('neck'), j('head'), 'Chest'); B['Head'] = (j('head'), j('head-2'), 'Neck'); B['Jaw'] = (j('jaw') * (1, .55, 1) + (0, 0, .02), j('jaw'), 'Head')
        for S, n, g in (('L', 'l', 1), ('R', 'r', -1)):
            c = j(n + '-clavicle'); sh, el, wr = j(n + '-shoulder'), j(n + '-elbow'), j(n + '-hand'); f = [j(f'{n}-finger-3-{i}') for i in (1, 2, 3, 4)]; t = [j(f'{n}-finger-1-{i}') for i in (1, 2, 3, 4)]
            B['Shoulder' + S] = (c, sh, 'Chest'); B['UpperArm' + S] = (sh, el, 'Shoulder' + S); B['Forearm' + S] = (el, wr, 'UpperArm' + S); B['ForeTwist' + S] = ((el + wr) / 2, wr, 'Forearm' + S); B['Hand' + S] = (wr, f[0], 'Forearm' + S)
            for i in range(3):
                if len(s.free) < 4: B[f'Grip{S}{i + 1}'] = (f[i], f[i + 1], f'Grip{S}{i}' if i else 'Hand' + S)
                B[f'Thumb{S}{i + 1}'] = (t[i], t[i + 1], f'Thumb{S}{i}' if i else 'Hand' + S)
            for q in s.free:
                e = [j(f'{n}-finger-{q}-{i}') for i in (1, 2, 3, 4)]
                for i in range(3): B[f'{FINGERS[q]}{S}{i + 1}'] = (e[i], e[i + 1], f'{FINGERS[q]}{S}{i}' if i else 'Hand' + S)
            h, k, a, q = j(n + '-upper-leg'), j(n + '-knee'), j(n + '-ankle'), j(n + '-foot-1'); B['Thigh' + S] = (h, k, 'Hips'); B['Shin' + S] = (k, a, 'Thigh' + S); B['Foot' + S] = (a, q, 'Shin' + S)
        return {k: (np.asarray(a, float), np.asarray(t, float), u) for k, (a, t, u) in B.items()}
    def owner(s, b):
        # Which of our bones one of MakeHuman's belongs to.
        n, _, S = b.partition('.'); f = n[:7]
        if n.startswith('finger'): i, k = int(n[6]), int(n[8]); return f'Thumb{S}{k}' if i == 1 else f'{FINGERS[i]}{S}{k}' if i in s.free else f'Grip{S}{k}'
        if n.startswith(('wrist', 'metacarpal')): return 'Hand' + S
        if n.startswith('lowerarm'): return 'Forearm' + S
        if n.startswith('upperarm'): return 'UpperArm' + S
        if n.startswith(('shoulder', 'clavicle')): return 'Shoulder' + S
        if n.startswith('neck'): return 'Neck'
        if n in ('spine05', 'spine04'): return 'Spine'
        if n in ('spine03',): return 'Spine2'
        if n.startswith(('spine', 'breast')): return 'Chest'
        if n.startswith(('root', 'pelvis')): return 'Hips'
        if n.startswith('upperleg'): return 'Thigh' + S
        if n.startswith('lowerleg'): return 'Shin' + S
        if n.startswith(('foot', 'toe')): return 'Foot' + S
        if n in ('jaw', 'oris01', 'oris02', 'oris07', 'special04') or n == 'oris06' and S or n.startswith('tongue'): return 'Jaw'      # the lower lip goes with it, the upper stays
        return 'Head'
    def mouth(s):
        # Which faces of the body are the inside of the mouth. To be asked of a face with its mouth shut; it is the same faces for every other.
        h = s.h; q = s.v[h.f[h.part('body')]]; c = q.mean(1); n = np.cross(q[:, 2] - q[:, 0], q[:, 3] - q[:, 1]); o = c - np.stack([0 * c[:, 0], 0 * c[:, 0] - .050, c[:, 2]], 1); return ((n * o).sum(1) < 0) & (abs(c[:, 0]) < .045) & (c[:, 1] > -.150) & (c[:, 2] < s.j('head')[2] + .022) & (c[:, 2] > s.j('neck')[2] + .02)
    def piece(s, name, pick, mat, rounds=0, dense=1., jaw=True, inside=False, carve=None, own=None, maw=None, fine=0, carry=None, gather=False, **more):
        # A piece of him: the faces whose middles 'pick' chooses, on their own bit of his skin's cloth. inside: the mouth too. carve(points, normals) -> how far each goes out. fine: painted from itself made this many times finer.
        # carry: numbers for every point of the whole man, taken along to the paint; also given there: 'hollow', how deep in a fold each place lies (metres, fine and broad).
        # inside='only': the mouth and nothing else.
        h = s.h; f = h.part('body'); c = s.v[h.f[f]].mean(1); keep = pick(c)
        if inside is not True and keep.any() and c[keep, 2].min() > s.j('neck')[2] - .06:
            # Of a head, not the inside of the mouth.
            w = s.mouth() if maw is None else maw; keep = keep & w if inside == 'only' else keep & ~w
        f = f[keep]; F, T = h.f[f], h.ft[f]; u, i = np.unique(F, return_inverse=True); q, k = np.unique(T, return_inverse=True); v, t, F, T = s.v[u], h.t[q].astype(float), i.reshape(-1, 4), k.reshape(-1, 4); own = [(own or s.owner)(b) for b in h.bones]; names = sorted(set(own)); W = np.stack([s.w[u][:, [a for a, o in enumerate(own) if o == n]].sum(1) for n in names], 1)
        if gather: t = gathered(t, T)
        if not jaw: W[:, names.index('Head')] += W[:, names.index('Jaw')]; W[:, names.index('Jaw')] = 0
        for _ in range(rounds):
            from human import spread
            W2 = spread(W, F, None); v, F, t, T = smooth_quads(v, F, t, T); W = W2
        put = lambda v, F: v + normals(v, F) * carve(v, normals(v, F))[:, None] if carve else v; v2, F2, t2, T2, n0 = v, F, t, T, len(v)
        from human import spread
        on_ = {k: np.asarray(a, float)[u] for k, a in (carry or {}).items()}
        for _ in range(max(0, fine - rounds)): on_ = {k: spread(a if a.ndim > 1 else a[:, None], F2, None) for k, a in on_.items()}; v2, F2, t2, T2 = smooth_quads(v2, F2, t2, T2)
        # The one that goes into the game has its points on the finished surface: they are the first of the finer one's.
        v2 = put(v2, F2); v = v2[:n0]
        a3 = np.linalg.norm(np.cross(v[F[:, 2]] - v[F[:, 0]], v[F[:, 3]] - v[F[:, 1]]), axis=1).sum() / 2; e, g = t[T[:, 2]] - t[T[:, 0]], t[T[:, 3]] - t[T[:, 1]]; a2 = abs(e[:, 0] * g[:, 1] - e[:, 1] * g[:, 0]).sum() / 2; t0, k_ = t.min(0), sqrt(a3 / a2); t = (t - t0) * k_; m = Mesh(v, F, t, T)
        if fine > rounds: more['cloth'] = Mesh(v2, F2, (t2 - t0) * k_, T2)
        if carry is not None: on_['hollow'] = folds(v2, F2); more['carry'] = on_
        return Part(name, m, tuple(t.max(0) + 1e-4), mat, lambda p, B, ix, W=W, names=names: np.stack([W[:, names.index(b)] if b in names else np.zeros(len(p)) for b in ix], 1).astype(np.float32), dense=dense, **more)


# ---- Cloth ---------------------------------------------------------------------------------------------------------------------
class Skirt:
    # Rings from the top down: rows of (z, half width, half depth, how deep the folds are, how far it stands forward). Folds: three waves that wander as they fall.
    def __init__(s, rows, folds=(9, 13, 17), seed=1, turn=.5): s.r = np.array(rows, float)[::-1]; s.folds = folds; r = np.random.default_rng(seed); s.ph = r.uniform(0, 2 * pi, 3); s.dr = r.uniform(-turn, turn, 3); s.am = r.uniform(.6, 1., 3) * (1., .8, .5)
    def at(s, a, z):
        q = [np.interp(z, s.r[:, 0], s.r[:, i]) for i in range(1, 5)]; w = sum(k * np.cos(n * a + p + d * (1.5 - z) * 6) for n, p, d, k in zip(s.folds, s.ph, s.dr, s.am)) / 1.6; w = np.sign(w) * abs(w) ** .8; x = np.sin(a); y = -np.cos(a); return np.stack([x * (q[0] + q[2] * w), y * (q[1] + q[2] * w) - q[3], np.broadcast_to(z, np.shape(a)) * 1.], -1)
    def rings(s, zs, n=44): a = np.linspace(-pi, pi, n + 1); return np.stack([s.at(a, z) for z in zs])


def gathered(t, T, gap=.012):
    # The islands of a cloth that lie far apart, laid side by side.
    from scipy.sparse import coo_matrix; from scipy.sparse.csgraph import connected_components
    e = np.concatenate([np.stack([T[:, i], T[:, (i + 1) % 4]], 1) for i in range(4)]); k, l = connected_components(coo_matrix((np.ones(len(e)), (e[:, 0], e[:, 1])), (len(t),) * 2), False); t = t.copy(); box = []
    for i in range(k): q = t[l == i]; lo = q.min(0); t[l == i] = q - lo; box.append((*(q.max(0) - lo), i))
    box.sort(key=lambda b: -b[1]); W = max(max(b[0] for b in box), sum((b[0] + gap) * (b[1] + gap) for b in box) ** .5 * 1.12); x = y = row = 0
    for w, h, i in box:
        if x + w > W + 1e-9: x = 0; y += row + gap; row = 0
        t[l == i] += (x, y); x += w + gap; row = max(row, h)
    return t
def folds(v, f, rounds=(6, 60)):
    # How far each point lies under the mean of what is round it, close by and further off: grime goes there, and light does not.
    n = normals(v, f); e = np.concatenate([f[:, [i, (i + 1) % 4]] for i in range(4)]); e = np.concatenate([e, e[:, ::-1]]); c = np.maximum(np.bincount(e[:, 0], minlength=len(v)), 1)[:, None]; q = v.copy(); out = []; done = 0
    for r in rounds:
        for _ in range(r - done): q = np.stack([np.bincount(e[:, 0], q[e[:, 1], j], len(v)) for j in range(3)], 1) / c
        done = r; out.append(((q - v) * n).sum(1))
    return np.stack(out, 1).astype(np.float32)
def fuller(P, up, across):
    # The same sheet of places through more rows and more columns, bending where it was only cornered.
    from scipy.interpolate import PchipInterpolator as C
    P = np.asarray(P, float); r, c = P.shape[:2]; P = C(np.arange(r), P, axis=0)(np.linspace(0, r - 1, up)); return C(np.arange(c), P, axis=1)(np.linspace(0, c - 1, across))


def hung(P, thick, name, mat, bone, dense=1., **more):
    # A sheet with an inside, the way it faces put right: rings are seen from without.
    c = P.reshape(-1, 3).mean(0); m, s = grid(P); k = len(m.v) // 2; out = ((m.v - (c[0], c[1], 0)) * m.n)[:, :2].sum()
    if out < 0: P = P[:, ::-1]
    m, s = slab(P, thick); return Part(name, m, s, mat, bone, dense=dense, **more)


def dripping(lines, top, base='Hips', legs=0., shins=0.):
    # Cloth that hangs: at 'top' it belongs to base; lower down to whichever swinging lines are nearest round it, each place between two of a line's bones.
    def go(p, B, ix):
        w = np.zeros((len(p), len(ix)), np.float32); L = []
        for n in lines: q = [B[f'Sway_{n}_{i}'][0] for i in range(9) if f'Sway_{n}_{i}' in B]; q.append(B[f'Sway_{n}_{len(q) - 1}'][1]); L.append(np.array(q))
        an = np.arctan2(p[:, 0], -p[:, 1]); la = np.array([atan2(q[-1][0], -q[-1][1]) for q in L]); d = abs((an[:, None] - la[None] + pi) % (2 * pi) - pi); o = np.argsort(d, 1)[:, :2]; r = np.arange(len(p)); d0, d1 = d[r, o[:, 0]], d[r, o[:, 1]]; g = d1 / np.maximum(d0 + d1, 1e-6); g = g * g * (3 - 2 * g)
        z0, z1 = top; k = np.clip((z0 - p[:, 2]) / (z0 - z1), 0, 1); k = k * k * (3 - 2 * k); w[:, ix[base]] += 1 - k
        for c, e in ((0, g), (1, 1 - g)):
            for li, q in enumerate(L):
                m = o[:, c] == li
                if not m.any(): continue
                n = len(q) - 1; t = np.interp(-p[m, 2], -q[:, 2], np.arange(n + 1.)) - .5; i = np.clip(np.floor(t), 0, n - 1).astype(int); f = np.clip(t - i, 0, 1); j = np.minimum(i + 1, n - 1); rr = r[m]; b = np.array([ix[f'Sway_{lines[li]}_{x}'] for x in range(n)]); np.add.at(w, (rr, b[i]), (k * e)[m] * (1 - f)); np.add.at(w, (rr, b[j]), (k * e)[m] * f)
        if legs:
            # What the knees push in front of them.
            for S, sg in (('L', 1), ('R', -1)): u = legs * np.clip(sg * p[:, 0] / .10 * .5 + .5, 0, 1) * np.clip(-p[:, 1] / .10, 0, 1) * np.clip((z0 - p[:, 2]) / .25, 0, 1) * np.clip((p[:, 2] - .10) / .3, 0, 1); w *= (1 - u)[:, None]; w[:, ix['Thigh' + S]] += u
        if shins:
            # And what goes along with the feet, before and behind.
            for S, sg in (('L', 1), ('R', -1)): u = shins * np.clip(sg * p[:, 0] / .12 * .5 + .5, 0, 1) * np.clip((.62 - p[:, 2]) / .34, 0, 1); w *= (1 - u)[:, None]; w[:, ix['Shin' + S]] += u
        return w
    return go


def sleeve(B, S, rings, n=14, sag=.0, seed=3):
    # A tube along an arm: rings of (how far down it: 0 shoulder, 1 elbow, 2 wrist, further on past it; radius; how much lower the under side hangs).
    A = [B['UpperArm' + S][0], B['Forearm' + S][0], B['Forearm' + S][1]]; A.append(A[2] + (A[2] - A[1])); P = []; rng = np.random.default_rng(seed); ph = rng.uniform(0, 6, 3); line = curve(A, 61); T = np.gradient(line, axis=0); T /= np.linalg.norm(T, axis=1, keepdims=True); a = np.linspace(-pi, pi, n + 1)
    for u, r, lo in rings:
        i = u / 3 * 60; c = np.array([np.interp(i, np.arange(61), line[:, k]) for k in range(3)]); d = unit([np.interp(i, np.arange(61), T[:, k]) for k in range(3)]); up = np.array((0, 0, 1.)); up = unit(up - d * (up @ d)); sd = np.cross(d, up); f = 1 + .07 * np.cos(5 * a + ph[0] + u * 2) + .05 * np.cos(8 * a + ph[1] - u * 3); P.append(c + (up[None] * np.cos(a)[:, None] + sd[None] * np.sin(a)[:, None]) * (r * f)[:, None] - np.array((0, 0, 1.)) * (lo * np.clip(-np.cos(a), 0, 1) ** 1.4)[:, None])
    return np.array(P)
def on_arm(S): return near('UpperArm' + S, 'Forearm' + S, 'Shoulder' + S, sigma=.055)


def rope(p, r, mat, bone, name, turns=60., dense=1., **k): m, s = tube(p, r, 8, **k); return Part(name, m, s, mat, bone, dense=dense, turns=turns)
def hemp(t): x, y, w, h = t['x'], t['y'], t['w'], t['h']; a = fbm(t['q'], 80., 4, .6); s = abs(np.mod(x / w * 3 + y * t.get('turns', 60.) / 2, 1) - .5) * 2; return dict(col=ramp(np.clip(.5 + .6 * a - .4 * smooth(s, .75, 1.), 0, 1), (0., '2c2418'), (.6, '6e5f42'), (1., '968560')), rough=.78 + .1 * a, H=.0022 * np.sqrt(np.clip(1 - s ** 2, 0, 1)) + .0004 * a)


# ---- The skeleton's dressing: where cloth swings and what it must not go through -------------------------------------------------------
def line(B, name, pts, up):
    for i in range(len(pts) - 1): B[f'Sway_{name}_{i}'] = (np.asarray(pts[i], float), np.asarray(pts[i + 1], float), f'Sway_{name}_{i - 1}' if i else up)
    B['SwayEnd_' + name] = (np.asarray(pts[-1], float), np.asarray(pts[-1], float) + (0, 0, -.03), f'Sway_{name}_{len(pts) - 2}')
def guard(B, i, up, a, b): B[f'Guard_{i}_a'] = (np.asarray(a, float), np.asarray(a, float) + (0, 0, .03), up); B[f'Guard_{i}_b'] = (np.asarray(b, float), np.asarray(b, float) + (0, 0, .03), up)
def ordered(B): return {k: B[k] for k in [k for k in B if not k.startswith(('Sway', 'Guard'))] + [k for k in B if k.startswith(('Sway', 'Guard'))]}
def larger(parts, B, k):
    # Everything at another size: the same man, taller, painted at his true size.
    for p in parts:
        p.m = Mesh(p.m.v * k, p.m.f, p.m.t * k, p.m.ft); p.size = (p.size[0] * k, p.size[1] * k); c = p.more.get('cloth')
        if c: p.more['cloth'] = Mesh(c.v * k, c.f, c.t * k, c.ft)
    return {n: (a * k, t * k, u) for n, (a, t, u) in B.items()}
