# What hangs loose on a creature (hair, manes, cloth, straps' ends, chains, smoke) and how it moves: short chains of bones laid into it after it is
# painted, and the rule they swing by. The game runs the same rule (Assets/Scripts/BeastSway.cs); here it is for the pictures and films.
#   python3 forge/sway.py scavenger ...      lays the chains into bodies already painted
import os, sys, json, pickle
from math import *
import numpy as np
from scipy.spatial import cKDTree
HERE = os.path.dirname(os.path.abspath(__file__)); HOME = os.path.join(HERE, '..')
# way: H strands in locks, C cloth in strips, K links, S smoke, R only rooted (stiff bristles). size: how far one lock reaches over the skin. least: strands shorter than this do not swing.
SOFT = dict(
    scavenger=[(('hair',), 'H', dict(size=.034, least=.03)), (('clothF', 'clothB', 'clothS', 'scarftail'), 'C', {})],
    hound=[(('fur',), 'H', dict(size=.17, least=.05, firm=1.5))], brute=[(('hideF', 'hideB'), 'C', dict(firm=1.3)), (('link',), 'K', {})],
    skeleton=[(('ragF', 'ragB', 'ragS', 'train', 'beltend'), 'C', dict(firm=.7)), (('link',), 'K', {})], knight=[(('tabF', 'tabB', 'cloak', 'beltend'), 'C', {})],
    spider=[(('hair',), 'R', {})], broodmother=[(('hair',), 'R', {})], bat=[(('ruff',), 'H', dict(size=.085, least=.048, firm=3.))], mimic=[],
    burrower=[(('hair',), 'H', dict(size=.15, least=.05, firm=1.2))], crystalback=[], sentinel=[], deepcrawler=[],
    alpha=[(('mane',), 'H', dict(size=.12, least=.04, firm=1.1)), (('hackle',), 'H', dict(size=.12, least=.04, firm=2.))], shadow=[(('strand',), 'S', dict(size=.13, least=.05))],
    trickster=[(('feather', 'tatter', 'quill'), 'H', dict(size=.075, least=.02, firm=1.3)), (('cord', 'bell'), 'K', {})], armored=[], ancient=[(('root',), 'H', dict(size=.10, least=.06, firm=1.8))], cursed=[])
# stiffness toward the shape it was made in (root, tip), drag, weight (m/s2), how much the air moves it, how far it may bend
RULE = dict(H=(.20, .09, .10, 4., .35, 75), C=(.075, .022, .07, 9., .5, 110), K=(.012, .012, .04, 9.8, .05, 150), S=(.055, .018, .16, -1.4, 1.5, 120))
HARD = {'biped': (('Thigh', 'Shin'), ('Shin', 'Foot')), 'beast': ()}
def soft(kind):
    # A creature's own module may say what hangs loose on it (SOFT, written as above); else it stands here.
    import importlib
    try: own = getattr(importlib.import_module(kind), 'SOFT', None)
    except ImportError: own = None
    return SOFT.get(kind, []) if own is None else own
def loose(b, names):
    # The strands: connected parts of the pieces of these names. -> list of (points, piece)
    from scipy.sparse import coo_matrix
    from scipy.sparse.csgraph import connected_components
    pick = np.isin(b.own, [i for i, p in enumerate(b.pieces) if p.name in names]); f = b.f[pick]
    if not len(f): return [], np.zeros(len(b.v), bool)
    _, same = np.unique(np.round(b.v * 1e5).astype(np.int64), axis=0, return_inverse=True); same = same.ravel(); g = same[f]; e = np.concatenate([g[:, :2], g[:, 1:]]); n, own = connected_components(coo_matrix((np.ones(len(e), np.int8), (e[:, 0], e[:, 1])), shape=(same.max() + 1,) * 2), directed=False)
    u = np.unique(f); lab = own[same[u]]; of = np.zeros(len(b.v), np.int32); of[f.ravel()] = np.repeat(b.own[pick], 3); o = np.argsort(lab, kind='stable'); cut = np.flatnonzero(np.diff(lab[o])) + 1; S = [q for q in np.split(u[o], cut) if len(q) > 5]; mask = np.zeros(len(b.v), bool); mask[u] = True; return [(q, int(of[q[0]])) for q in S], mask
def _two(w, n=2): k = np.argsort(-w)[:n]; o = np.zeros_like(w); o[k] = w[k]; return o / max(o.sum(), 1e-9)
def hang(b, kind, rigid=None):
    # A creature with a pelt (forge/pelt.py) and its skin are hung as one, and told apart again.
    if getattr(b, 'pelt', None) is not None and rigid is None:
        import pelt; still = b.still if hasattr(b, 'still') else (b.B, b.names, b.ix, b.w); c = hang(pelt.both(b), kind); b.still = still; b.B, b.names, b.ix, b.sway = c.B, c.names, c.ix, c.sway; b.w, b.pelt.w = c.w[:len(b.v)], c.w[len(b.v):]; return b
    # rigid: point -> column of the bone a worn piece rides on (variants), instead of the weights of the skin below it.
    if hasattr(b, 'still'): b.B, b.names, b.ix, b.w = b.still          # laid in before: begin again
    b.still = (b.B, b.names, b.ix, b.w); B = dict(b.B); w = b.w.copy(); base = len(b.names); new = []; cols = []; chains = []; tag = 'Sv' if rigid is not None else 'Sw'; count = {}
    def add(letter, parent, line, share, firm, beside=None, held=None):
        # line: places of the joints, the first where it is rooted. share: (points, u along it in joints, how much of each point it has)
        i = count[letter] = count.get(letter, -1) + 1; ns = [f'{tag}{letter}{i}_{j}' for j in range(len(line))]; up = parent
        for q, p in zip(ns, line): B[q] = (np.asarray(p, float), up); up = q
        c0 = base + len(new); new.extend(ns); seg = len(line) - 1
        for pts, u, much in share:
            x = np.clip(u - .5, 0, seg - 1); j = np.minimum(np.floor(x).astype(int), max(seg - 2, 0)); t = x - j; cols.append((pts, c0 + j, (1 - t) * much)); seg > 1 and cols.append((pts, c0 + j + 1, t * much))
        chains.append(dict(kind=letter, root=parent, bones=ns, firm=firm, beside=beside, held=held)); return len(chains) - 1
    for names, way, o in soft(kind):
        S, mask = loose(b, names)
        if not S: print('  nothing called', names, 'on', kind); continue
        skin = np.flatnonzero(~mask); tree = cKDTree(b.v[skin]); firm = o.get('firm', 1.)
        if way in 'HSR':
            L = []
            for q, p in S:
                P = b.v[q]; d, j = tree.query(P); far = P - P.mean(0); ax = np.linalg.svd(far, full_matrices=False)[2][0]; s = far @ ax; lo, hi = s < np.quantile(s, .12), s > np.quantile(s, .88); lo = hi if d[hi].mean() < d[lo].mean() else lo; r = P[lo].mean(0); ln = np.linalg.norm(P - r, axis=1); L.append((q, r, ln, ln.max(), int(skin[tree.query(r)[1]])))
            for q, r, ln, l, at in L:          # rooted as one thing in the skin it grows from: it can not come away from it
                w[q] = _two(b.w[at]) if rigid is None else b.w[q[0]]
            if way == 'R': continue
            L = [x for x in L if x[3] >= o['least']]; root = np.array([x[1] for x in L]); par = np.array([int(w[x[0][0]].argmax()) for x in L])
            for bone in np.unique(par):
                k = np.flatnonzero(par == bone); left = list(k); seeds = []
                while left:          # locks: the strands around one, then around the farthest one left
                    c = left[0] if not seeds else max(left, key=lambda i: min(np.linalg.norm(root[i] - root[s]) for s in seeds)); 
                    if seeds and min(np.linalg.norm(root[c] - root[s]) for s in seeds) < o['size']: break
                    seeds.append(c); left.remove(c)
                near = np.linalg.norm(root[k][:, None] - root[seeds][None], axis=2).argmin(1)
                for s in range(len(seeds)):
                    m = [L[i] for i in k[near == s]]; W = np.array([x[3] for x in m]) ** 2; full = float((np.array([x[3] for x in m]) * W).sum() / W.sum()); seg = 3 if full > .24 else 2; line = []
                    for t in np.linspace(0, 1, seg + 1): line.append(sum(wt * (b.v[x[0]] * (g := np.exp(-((x[2] / x[3] - t) / .12) ** 2))[:, None]).sum(0) / g.sum() for x, wt in zip(m, W)) / W.sum())
                    share = []
                    for q, r, ln, l, at in m: u = ln / l * seg * min(1., l / full); share.append((q, u, np.clip(u * 1.6, 0, 1)))
                    add(way, b.names[bone], line, share, firm)
        if way == 'C':
            for pid in sorted({p for q, p in S}):
                q = max((q for q, p in S if p == pid), key=lambda q: np.ptp(b.v[q], axis=0).max()); P = b.v[q]; z1, z0 = P[:, 2].max(), P[:, 2].min(); s = (z1 - P[:, 2]) / (z1 - z0); flat = (P - P.mean(0))[:, :2]; ax = np.linalg.svd(flat[s < .4] - flat[s < .4].mean(0), full_matrices=False)[2][0]; x = flat @ ax; x0, x1 = np.quantile(x, .02), np.quantile(x, .98); wide = x1 - x0; strips = int(np.clip(round(wide / .085), 1, 6)); seg = 2 if z1 - z0 < .30 else 3 if z1 - z0 < .8 else 4; low = b.w[q][s > .5].mean(0); bone = b.names[int(low.argmax())]
                lat = np.clip((x - x0) / max(wide, 1e-6), 0, 1) * (strips - 1); start = .10; u = np.clip((s - start) / (1 - start), 0, 1) * seg; last = None; w[q] = np.apply_along_axis(_two, 1, b.w[q])
                for i in range(strips):
                    side = np.clip(1 - np.abs(lat - i), 0, 1) if strips > 1 else np.ones(len(q)); line = []
                    for j in range(seg + 1): g = np.exp(-((u - j) / .35) ** 2 - ((lat - i) / .45) ** 2) + 1e-9; line.append((P * g[:, None]).sum(0) / g.sum())
                    k = side > 0; last = add('C', bone, line, [(q[k], u[k], side[k] * np.clip(u[k] * 1.5, 0, 1))], firm, beside=last if i else None)
        if way == 'K':
            C = np.array([b.v[q].mean(0) for q, p in S]); left = set(range(len(S)))
            while left:          # links that touch are one chain
                run = [left.pop()]; 
                for i in run:
                    for j in [j for j in left if np.linalg.norm(C[i] - C[j]) < .075]: left.discard(j); run.append(j)
                run.sort(key=lambda i: -C[i][2]); top = C[run[0]]; ln = np.array([np.linalg.norm(C[i] - top) for i in run]) + .02; full = ln.max() + .01; seg = 1 if len(run) < 2 else min(3, len(run)); end = C[max(run, key=lambda i: np.linalg.norm(C[i] - top))] - (0, 0, .012); line = [top + (0, 0, .01) + (end - top - (0, 0, .01)) * t for t in np.linspace(0, 1, seg + 1)]; bone = b.names[int(b.w[S[run[0]][0]].mean(0).argmax())]
                if np.linalg.norm(line[-1] - line[0]) < .02: continue
                add('K', bone, line, [(S[i][0], np.full(len(S[i][0]), (0 if i == run[0] else np.ceil(l / full * seg) - .5) or .5), np.full(len(S[i][0]), 0. if i == run[0] else 1.)) for i, l in zip(run, ln)], firm)
    # the shares: what the chains have is taken from what the point had
    n = len(new); W = np.zeros((len(w), base + n), np.float32); W[:, :base] = w; have = np.zeros(len(w), np.float32)
    for p, c, m in cols: np.add.at(have, p, m)
    W[:, :base] *= np.clip(1 - have, 0, 1)[:, None]
    for p, c, m in cols: np.add.at(W, (p, c), m)
    if n: k = np.argsort(-W, 1)[:, 4:]; np.put_along_axis(W, k, 0, 1); W[W < .004] = 0; W /= np.maximum(W.sum(1, keepdims=True), 1e-9)
    b.B, b.names = B, list(b.names) + new; b.ix = {k: i for i, k in enumerate(b.names)}; b.w = W if n else w.astype(np.float32); b.sway = dict(chains=chains, hard=[])
    # What cloth may not go through: the legs, as thick as they are, but never thicker than leaves it where it hangs.
    legs = [(f'{a}{q}', f'{c}{q}') for q in 'LR' for a, c in (('Thigh', 'Shin'), ('Shin', 'Foot'))]
    for a, c in legs:
        if a not in b.B or c not in b.B or rigid is not None: continue
        k = (b.still[3][:, b.still[2][a]] > .6); p, e = b.B[a][0], b.B[c][0]; t = np.clip(((b.v[k] - p) @ (e - p)) / ((e - p) @ (e - p)), 0, 1); r = float(np.quantile(np.linalg.norm(b.v[k] - p - t[:, None] * (e - p), axis=1), .7)); b.sway['hard'].append((a, c, r))
    for c in chains:
        c['clear'] = []
        for i, (a, e, r) in enumerate(b.sway['hard']):
            if c['kind'] != 'C': continue
            p, q = b.B[a][0], b.B[e][0]; d = min(float(np.linalg.norm(x - p - np.clip(((x - p) @ (q - p)) / ((q - p) @ (q - p)), 0, 1) * (q - p))) for x in (b.B[n][0] for n in c['bones'][1:])); c['clear'].append((i, round(min(r + .008, d * .97), 4)))
    print(f'  {kind}: {len(chains)} chains, {n} bones,', {k: sum(c["kind"] == k for c in chains) for k in RULE}, flush=True); return b
def told(b): return dict(hard=[dict(a=a, b=c) for a, c, r in b.sway['hard']], chains=[dict(kind=c['kind'], root=c['root'], bones=c['bones'], firm=c['firm'], beside=-1 if c['beside'] is None else c['beside'], hard=[i for i, r in c['clear']], clear=[r for i, r in c['clear']], far=[round(float(x), 4) for f in c.get('far', ()) for x in f]) for c in b.sway['chains']])
def _to(a, b):
    v = np.cross(a, b); c = a @ b
    if c < -.9999: return np.eye(3)
    K = np.array([[0, -v[2], v[1]], [v[2], 0, -v[0]], [-v[1], v[0], 0]]); return np.eye(3) + K + K @ K / (1 + c)
FLOOR = .02          # how far above the floor the middle of a lock or a strip stops
def over(p, d, l, floor):
    # The way d from p, but not into the floor.
    if l < 1e-5 or p[2] + d[2] * l >= floor: return d
    up = min(1., (floor - p[2]) / l); f = np.array([d[0], d[1], 0.]); n = np.linalg.norm(f); return (f / n if n > 1e-4 else np.array([1., 0, 0])) * sqrt(1 - up * up) + np.array([0, 0, up])
def reach(b):
    # The outermost hairs of every lock: (which of its bones, where from it). The game keeps them out of the floor (BeastSway.Press).
    g = getattr(b, 'pelt', None); k = np.arange(20) + .5; z = 1 - k / 10; a = k * 2.39996; D = np.stack([np.cos(a) * np.sqrt(1 - z * z), np.sin(a) * np.sqrt(1 - z * z), z], 1)
    for c in b.sway['chains']:
        c['far'] = []
        if g is None or c['kind'] not in 'HS': continue
        ix = [b.names.index(n) for n in c['bones']]; W = np.asarray(g.w)[:, ix]; s = np.flatnonzero(W.sum(1) > .6)
        if not len(s): continue
        X = np.asarray(g.v, float)[s]
        for i in sorted(set((X @ D.T).argmax(0).tolist())): j = int(W[s[i]].argmax()); c['far'].append((j, *(X[i] - np.asarray(b.B[c['bones'][j]][0], float))))
    return b
class Swing:
    # The rule itself. step(pose, dt) -> the pose with the loose bones in it.
    def __init__(s, *bodies, floor=0.): s.C = [(b, c) for b in bodies for c in b.sway['chains']]; s.hard = bodies[0].sway['hard']; s.p = None; s.floor = floor; s.t = 0.; s.off = np.cumsum([0] + [len(b.sway['chains']) for b in bodies]); s.B = {}; [s.B.update(b.B) for b in bodies]
    def step(s, pose, dt, settle=False):
        R, T = {}, {}
        for k, (a, u) in s.B.items():
            if k in pose: R[k], T[k] = pose[k]
            elif not k.startswith(('Sw', 'Sv')): R[k] = R[u] if u else np.eye(3); T[k] = T[u] + R[u] @ (a - s.B[u][0]) if u else a
        fresh = s.p is None or settle; n = 40 if fresh else max(1, ceil(dt * 60 - .01)); h = 1 / 60 if fresh else dt / n; out = dict(pose)
        if fresh: s.p = []; s.q = []
        old = getattr(s, 'root', None); s.root = {}
        for i, (b, c) in enumerate(s.C): s.root[i] = (R[c['root']], T[c['root']] + R[c['root']] @ (s.B[c['bones'][0]][0] - s.B[c['root']][0]))
        for m in range(n):
            s.t += h; first = 0
            for i, (b, c) in enumerate(s.C):
                ns = c['bones']; k0, k1, drag, weight, air, most = RULE[c['kind']]; k0, k1 = min(.9, k0 * c['firm']), min(.9, k1 * c['firm']); rt, at = s.root[i]; at = at if fresh or old is None else old[i][1] + (at - old[i][1]) * (m + 1) / n
                if len(s.p) <= i: s.p.append(np.array([at + rt @ (s.B[q][0] - s.B[ns[0]][0]) for q in ns])); s.q.append(s.p[i].copy())
                P, Q = s.p[i], s.q[i]; P[0] = at; Rk = rt; seg = len(ns) - 1; f = h * 60; dr = (1 - drag) ** f
                for j in range(1, seg + 1):
                    rest = s.B[ns[j]][0] - s.B[ns[j - 1]][0]; l = np.linalg.norm(rest); aim = Rk @ rest; k = 1 - (1 - (k0 + (k1 - k0) * (j - 1) / max(1, seg - 1))) ** f; x = P[j]; v = (x - Q[j]) * dr; Q[j] = x.copy(); gust = air * np.array([sin(s.t * 1.7 + at[1] * 2 + i), cos(s.t * 1.3 + at[0] * 2 + i * .7), .3 * sin(s.t * 2.3 + i)]); x = x + v + (np.array([0, 0, -weight]) + gust) * h * h; x = x + (P[j - 1] + aim - x) * k
                    for hi, r in c['clear']:
                        a, e, _ = s.hard[hi]; pa, pe = T[a], T[e]; t = np.clip(((x - pa) @ (pe - pa)) / ((pe - pa) @ (pe - pa)), 0, 1); o = x - pa - t * (pe - pa); d = np.linalg.norm(o)
                        if d < r: x = x + o / max(d, 1e-6) * (r - d)
                    if x[2] < s.floor + FLOOR: x[2] = s.floor + FLOOR; Q[j][:2] += (x[:2] - Q[j][:2]) * .5
                    d = x - P[j - 1]; d = d / max(np.linalg.norm(d), 1e-9); g = aim / l; co = d @ g
                    if co < cos(radians(most)): side = d - g * co; side /= max(np.linalg.norm(side), 1e-9); d = g * cos(radians(most)) + side * sin(radians(most))
                    d = over(P[j - 1], d, l, s.floor + FLOOR); P[j] = P[j - 1] + d * l; Rk = _to(g, d) @ Rk
            for i, (b, c) in enumerate(s.C):          # strips of one cloth stay beside each other
                if c['beside'] is None: continue
                g = int(np.searchsorted(s.off, i, 'right') - 1); o = s.off[g] + c['beside']
                for j in range(1, len(c['bones'])):
                    if j >= len(s.p[o]): continue
                    l = np.linalg.norm(s.B[c['bones'][j]][0] - s.B[s.C[o][1]['bones'][j]][0]); d = s.p[i][j] - s.p[o][j]; n_ = np.linalg.norm(d); t = np.clip(n_, l * .7, l * 1.15); e = d / max(n_, 1e-9) * (t - n_) * .5; s.p[i][j] += e; s.p[o][j] -= e
        for i, (b, c) in enumerate(s.C):
            ns = c['bones']; Rk = s.root[i][0]
            for j in range(1, len(ns)): d = s.p[i][j] - s.p[i][j - 1]; l = np.linalg.norm(d); s.p[i][j] = s.p[i][j - 1] + over(s.p[i][j - 1], d / max(l, 1e-9), l, s.floor + FLOOR) * l
            for j in range(len(ns) - 1): aim = Rk @ (s.B[ns[j + 1]][0] - s.B[ns[j]][0]); d = s.p[i][j + 1] - s.p[i][j]; Rk = _to(aim / np.linalg.norm(aim), d / max(np.linalg.norm(d), 1e-9)) @ Rk; out[ns[j]] = (Rk, s.p[i][j].copy())
            out[ns[-1]] = (Rk, s.p[i][-1].copy())
            for lap in range(4 if c.get('far') else 0):          # a lock is broader than its bones: what of it would lie in the floor lifts all of it
                at = out[ns[0]][1]; X = [out[ns[int(f[0])]][1] + out[ns[int(f[0])]][0] @ np.array(f[1:]) for f in c['far']]; x = min(X, key=lambda x: x[2]); w = x - at; l = np.linalg.norm(w)
                if x[2] >= s.floor + FLOOR - .01 or l < .01: break
                M = _to(w / l, over(at, w / l, l, s.floor + FLOOR)); out.update({n: (M @ out[n][0], at + M @ (out[n][1] - at)) for n in ns})
        return out
if __name__ == '__main__':
    sys.path[:0] = [HERE, os.path.join(HERE, '..', 'beasts')]
    for k in sys.argv[1:]: p = f'/tmp/{k}.pkl'; t = os.stat(p); b = pickle.load(open(p, 'rb')); hang(b, k); pickle.dump(b, open(p, 'wb'), 4); os.utime(p, (t.st_atime, t.st_mtime))
