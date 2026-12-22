# His bones, and what each piece of him hangs from. All in a man's metres, in the pose he is bound in; the exporter makes him his true size.
# Hair, beard, stole, lappets, cord and cross hang on chains ('Sway_<name>_<n>') that nothing animates: TideSway.cs lets them swing, drip and float.
from flesh import *
SIZE = 1.75; GROUND = -.418
FINGERS = ('Thumb', 'Index', 'Middle', 'Ring', 'Little')
TAILS = 10


def skeleton(M, G):
    # name -> (head, tail, parent)
    h, v = M.human, M.human.v; j = lambda n: h.joint('joint-' + n, v); B = {}
    B['Root'] = (np.array((0, 0, GROUND)), np.array((0, 0, GROUND + .2)), ''); B['Hips'] = (np.array((0, .0, .420)), np.array((0, .02, .505)), 'Root'); B['Spine'] = (np.array((0, .024, .505)), np.array((0, .040, .59)), 'Hips'); B['Spine2'] = (np.array((0, .040, .590)), np.array((0, .050, .70)), 'Spine'); B['Chest'] = (np.array((0, .050, .700)), np.array((0, .010, .93)), 'Spine2')
    B['Neck'] = (np.array((0, .000, .945)), np.array((0, -.014, 1.015)), 'Chest'); B['Neck2'] = (np.array((0, -.014, 1.015)), np.array((0, -.032, 1.085)), 'Neck'); B['Head'] = (np.array((0, -.032, 1.085)), np.array((0, -.045, 1.27)), 'Neck2'); B['Jaw'] = (np.array((0, -.060, 1.082)), np.array((0, -.150, .995)), 'Head')
    for s, n, sg in (('L', 'l', 1), ('R', 'r', -1)):
        e = j(n + '-eye'); B['Eye' + s] = (e, e + (0, -.05, 0), 'Head'); B['LidUp' + s] = (e, e + (0, -.03, .012), 'Head'); B['LidLow' + s] = (e, e + (0, -.03, -.012), 'Head'); B['Brow' + s] = (np.array((sg * .036, -.150, 1.148)), np.array((sg * .036, -.190, 1.148)), 'Head'); B['Ear' + s] = (np.array((sg * .078, -.040, 1.100)), np.array((sg * .16, .02, 1.14)), 'Head')
        c, a, u, el, w = np.array((sg * .026, -.030, .905)), None, j(n + '-shoulder'), j(n + '-elbow'), j(n + '-hand'); B['Shoulder' + s] = (c, u, 'Chest'); B['UpperArm' + s] = (u, el, 'Shoulder' + s); B['Forearm' + s] = (el, el + (w - el) * .5, 'UpperArm' + s); B['ForeTwist' + s] = (el + (w - el) * .5, w, 'Forearm' + s); mid = j(n + '-finger-3-1'); B['Hand' + s] = (w, mid, 'ForeTwist' + s)
        for i, f in enumerate(FINGERS):
            p = [j(f'{n}-finger-{i + 1}-{k}') for k in (1, 2, 3, 4)]
            for k in range(3): B[f'{f}{s}{k + 1}'] = (p[k], p[k + 1], ('Hand' + s) if k == 0 else f'{f}{s}{k}')
    k, d = j('r-finger-3-1'), None; palm = (j('r-hand') + j('r-finger-3-1')) / 2; nrm = np.cross(j('r-finger-2-1') - j('r-hand'), j('r-finger-5-1') - j('r-hand')); nrm /= np.linalg.norm(nrm); nrm = nrm if nrm[2] < 0 else -nrm; B['Trident'] = (palm + nrm * .034, palm + nrm * .034 + np.array((0, 0, .2)), 'HandR')
    P = M.path; at = lambda q: np.array([np.interp(q * M.L, M.s, P[:, i]) for i in range(3)]); qs = np.concatenate([[0], np.linspace(.07, 1, TAILS)])
    for i in range(TAILS): B[f'Tail{i + 1}'] = (at(qs[i]) if i else np.array((0, .005, .405)), at(qs[i + 1]), f'Tail{i}' if i else 'Hips')
    e, t = P[-1], M.tan[-1]; up = np.array((0, -t[2], t[1])); B['FanUp'] = (e, e + (t * .5 + up * .8) * .5, f'Tail{TAILS}'); B['FanLow'] = (e, e + (t * .6 - up * .7) * .4, f'Tail{TAILS}')
    for s, sg in (('L', 1), ('R', -1)): B['Hip' + s] = (np.array((sg * .165, .04, .31)), np.array((sg * .26, .20, .12)), 'Tail1')
    for name, (pts, up_) in chains(G).items():
        for i in range(len(pts) - 1): B[f'Sway_{name}_{i}'] = (pts[i], pts[i + 1], f'Sway_{name}_{i - 1}' if i else up_)
    return B


def chains(G):
    # The lines things swing on: name -> (places, what the first hangs from). Hair's are the middles of the locks they carry.
    C = {}
    def mean(names, n, pick): L = [q[0] for q in G.locks if q[2] in names and q[1] in ('beard', 'mane') and pick(q[0])]; return _run(np.mean([_run(l, 24) for l in L], 0), n)
    end = lambda l: l[-1]; C['BeardM'] = (mean(('beardM',), 6, lambda l: l[-1][2] < .78), 'Jaw')
    for s, sg in (('L', 1), ('R', -1)):
        C['Beard1' + s] = (mean(('beard' + s,), 6, lambda l: abs(l[0][0]) < .046 and l[0][2] < 1.03), 'Jaw'); C['Beard2' + s] = (mean(('beard' + s,), 6, lambda l: abs(l[0][0]) >= .046), 'Head')
        C['Fore1' + s] = (mean(('front' + s,), 7, lambda l: abs(l[-1][0]) < .125), 'Head'); C['Fore2' + s] = (mean(('front' + s,), 7, lambda l: abs(l[-1][0]) >= .125), 'Head')
        C['Back1' + s] = (mean(('back' + s,), 7, lambda l: abs(l[-1][0]) < .105), 'Head'); C['Back2' + s] = (mean(('back' + s,), 7, lambda l: abs(l[-1][0]) >= .105), 'Head')
        z = np.linspace(0, 1, 4); C['Lappet' + s] = (np.stack([sg * (.030 + .012 * z), .066 + .040 * np.sin(z * pi * .55) + .012 * z, 1.182 - .300 * z], 1), 'Head')
        C['Stole' + s] = (_run(np.array([(.104, -.188, .640), (.098, -.182, .500), (.099, -.188, .390), (.104, -.208, .270), (.110, -.218, .130), (.112, -.222, .070)]) * (sg, 1, 1), 6), 'Spine')
    C['BackM'] = (mean(('backM',), 7, lambda l: True), 'Head'); C['Cross'] = (np.array([(0, -.200, .672), (0, -.206, .575)]), 'Chest'); C['CordA'] = (np.array([(.095, -.155, .458), (.108, -.180, .30), (.112, -.190, .15), (.113, -.192, .07)]), 'Hips'); return C
def _run(p, n): s = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(p, axis=0), axis=1))]); return np.stack([np.interp(np.linspace(0, s[-1], n), s, p[:, k]) for k in range(3)], 1)


class Tie:
    # Shares of bones for many points, four at most.
    def __init__(s, B): s.B = B; s.names = list(B); s.i = {k: n for n, k in enumerate(s.names)}; s.C = {}
    def none(s, n): return np.zeros((n, len(s.names)), np.float32)
    def all_to(s, n, name): w = s.none(n); w[:, s.i[name]] = 1; return w
    def trim(s, w, k=4): o = np.argsort(-w, 1)[:, k:]; w = w.copy(); np.put_along_axis(w, o, 0, 1); w[w < .004] = 0; return w / np.maximum(w.sum(1, keepdims=True), 1e-9)
    def chain(s, p, names, sigma=.030):
        # By which lines a place hangs, and where along them.
        w = s.none(len(p)); D, T = [], []
        for c in names:
            q = np.array([s.B[f'Sway_{c}_{i}'][0] for i in range(99) if f'Sway_{c}_{i}' in s.B]); q = np.concatenate([q, [s.B[f'Sway_{c}_{len(q) - 1}'][1]]]); a, d = q[:-1], np.diff(q, axis=0); l = (d * d).sum(1); x = p[:, None] - a[None]; t = np.clip((x * d[None]).sum(2) / l, 0, 1); e = np.linalg.norm(x - t[..., None] * d[None], axis=2); i = e.argmin(1); j = np.arange(len(p)); D.append(e[j, i]); T.append(i + t[j, i])
        D = np.array(D).T; g = np.exp(-((D - D.min(1, keepdims=True)) / sigma) ** 2); o = np.argsort(-g, 1)[:, 2:]; np.put_along_axis(g, o, 0, 1); g /= g.sum(1, keepdims=True)
        for k, c in enumerate(names):
            n = sum(f'Sway_{c}_{i}' in s.B for i in range(99)); t = np.clip(T[k] - .5, 0, n - 1); i = np.floor(t).astype(int); f = t - i; i2 = np.minimum(i + 1, n - 1); first = s.i[f'Sway_{c}_0']; r = np.arange(len(p)); np.add.at(w, (r, first + i), g[:, k] * (1 - f)); np.add.at(w, (r, first + i2), g[:, k] * f)
        return w


def body_weights(M, T):
    h = M.human; src = M.on['w']; w = T.none(len(M.v)); v = M.v
    def to(name): 
        s = 'L' if name.endswith('.L') else 'R' if name.endswith('.R') else ''; k = name.split('.')[0]
        if k.startswith('finger'): return f'{FINGERS[int(k[6]) - 1]}{s}{k[8]}'
        return {'metacarpal': 'Hand', 'wrist': 'Hand', 'lowerarm01': 'Forearm', 'lowerarm02': 'ForeTwist', 'upperarm': 'UpperArm', 'shoulder': 'Shoulder', 'clavicle': 'Shoulder', 'eye': 'Eye', 'orbicularis03': 'LidUp', 'orbicularis04': 'LidLow', 'oculi': 'Brow'}.get(next((q for q in ('metacarpal', 'wrist', 'lowerarm01', 'lowerarm02', 'upperarm', 'shoulder', 'clavicle', 'eye', 'orbicularis03', 'orbicularis04', 'oculi') if k.startswith(q)), ''), '') + s if any(k.startswith(q) for q in ('metacarpal', 'wrist', 'lowerarm', 'upperarm', 'shoulder', 'clavicle', 'eye', 'orbicularis', 'oculi')) else \
            'Jaw' if k in ('jaw', 'oris01', 'oris02', 'oris07', 'special04') or k == 'oris06' and s or k.startswith('tongue') else 'Neck' if k in ('neck01',) else 'Neck2' if k in ('neck02', 'neck03') else {'spine01': 'Chest', 'spine02': 'Chest', 'breast': 'Chest', 'spine03': 'Spine2', 'spine04': 'Spine', 'spine05': 'Hips', 'root': 'Hips', 'pelvis': 'Hips', 'upperleg01': 'Hips', 'upperleg02': 'Hips'}.get(k, 'Head')
    lost = set()
    for i, b in enumerate(h.bones):
        t = to(b)
        if t not in T.i: lost.add((b, t)); t = 'Hips'
        w[:, T.i[t]] += src[:, i]
    # MakeHuman's spine02 reaches low: hand the belly over by height instead, softly.
    core = [T.i[k] for k in ('Hips', 'Spine', 'Spine2', 'Chest')]; tot = w[:, core].sum(1); z = v[:, 2]; ring = lambda a, b: ramp01(z, a, b); s1, s2, s3 = ring(.455, .545), ring(.540, .640), ring(.640, .770); w[:, core[0]] = tot * (1 - s1); w[:, core[1]] = tot * s1 * (1 - s2); w[:, core[2]] = tot * s1 * s2 * (1 - s3); w[:, core[3]] = tot * s1 * s2 * s3
    # The tail, ring by ring; the hips let go of it over a hand's breadth.
    d = M.on['down']; tail = d > 1e-6; mids = np.array([np.interp(0, [0], [0])] + [0] * 0); qs = np.concatenate([[0], np.linspace(.07, 1, TAILS)]) * M.L
    k = np.flatnonzero(tail | ((z < .47) & (w[:, core].sum(1) > .5))); dd = np.where(tail[k], d[k], -np.maximum(0, z[k] - .415)); w[k] = 0; c = (qs[:-1] + qs[1:]) / 2; lo = np.searchsorted(c, dd) - 1; first = T.i['Tail1']
    for a, (i, x) in enumerate(zip(lo, dd)):
        if i < 0: f = ramp01(x, -.055, c[0]); hip = 1 - f; s_ = ramp01(z[k[a]], .455, .545); w[k[a], T.i['Hips']] = hip * (1 - s_); w[k[a], T.i['Spine']] = hip * s_; w[k[a], first] = f
        elif i >= TAILS - 1: w[k[a], first + TAILS - 1] = 1
        else: f = ramp01(x, c[i], c[i + 1]); w[k[a], first + i] = 1 - f; w[k[a], first + i + 1] = f
    if lost: print('unplaced', lost)
    return T.trim(w)


def part_weights(parts, M, T, Wb):
    # What each made piece hangs from.
    tree = cKDTree(M.v); out = []; tails = lambda p: near(p); fing = {f'Hand{s}{i}': f'{FINGERS[i - 1]}{s}3' for s in 'LR' for i in range(1, 6)}
    def near(p, k=6): d, i = tree.query(p, k); g = np.exp(-(d / .03) ** 2) + 1e-6; g /= g.sum(1, keepdims=True); return (Wb[i] * g[..., None]).sum(1)
    P, L = M.path, M.L; tcols = [T.i[f'Tail{i + 1}'] for i in range(TAILS)]
    for p in parts:
        v, b, n = p.m.v, p.bone, len(p.m.v)
        if b in T.i: w = T.all_to(n, b)
        elif b in fing: w = T.all_to(n, fing[b])
        elif b in ('ShoulderL', 'ShoulderR'): w = T.all_to(n, b)
        elif b == 'Beard': w = T.chain(np.repeat(v.mean(0)[None], n, 0), ['BeardM'])
        elif b.startswith('Lappet'): w = T.chain(v, [b])
        elif b == 'Cord': w = T.chain(v, ['CordA'])
        elif b.startswith('Stole'): c = T.chain(v, [b]); hang = ramp01(v[:, 2], .640, .560) * (v[:, 1] < 0); w = near(v) * (1 - hang)[:, None] + c * hang[:, None]
        elif b == 'Hips': w = near(v)
        elif b == 'Chest':
            if p.name.startswith(('crossarm', 'boss', 'garnet', 'bail')): w = T.all_to(n, 'Sway_Cross_0')
            else: c = np.repeat(v.mean(0)[None], n, 0); w = near(c) * 1.
        elif b.startswith('Forearm'): c = ramp01(((v - T.B[b][0]) @ (T.B['Hand' + b[-1]][0] - T.B[b][0])) / np.sum((T.B['Hand' + b[-1]][0] - T.B[b][0]) ** 2), .25, .75); c = np.repeat(c.mean(), n) if p.name.startswith('vambrace') else c; w = T.none(n); w[:, T.i[b]] = 1 - c; w[:, T.i['ForeTwist' + b[-1]]] = c
        elif b.startswith('Ridge'): q = v.copy(); d, i = cKDTree(P).query(q); low = near(np.stack([v[:, 0] * 0, v[:, 1], v[:, 2]], 1)); w = low; k = v[:, 2] < .44; s = M.s[np.clip(i, 0, len(M.s) - 1)]; qs = np.concatenate([[0], np.linspace(.07, 1, TAILS)]) * L; c = (qs[:-1] + qs[1:]) / 2; g = np.stack([np.interp(s, c, np.eye(TAILS)[j]) for j in range(TAILS)], 1); w[k] = 0; w[np.ix_(np.flatnonzero(k), tcols)] = g[k]
        elif b == 'Fan': e = P[-1]; t = M.tan[-1]; up = np.array((0, -t[2], t[1])); a = (v - e) @ up; f = ramp01(a, -.05, .05); r = ramp01(np.linalg.norm(v - e, axis=1), .02, .16); w = T.none(n); w[:, T.i[f'Tail{TAILS}']] = 1 - r; w[:, T.i['FanUp']] = r * f; w[:, T.i['FanLow']] = r * (1 - f)
        else: raise KeyError((p.name, b))
        out.append(T.trim(w))
    return out


def hair_weights(H, G, T):
    # Roots hold to the skin; the rest hangs on the two nearest chains of its own side.
    v = H.v; w = T.none(len(v)); who = np.array(G.who); al = H.along; group = {'beardM': ['BeardM', 'Beard1L', 'Beard1R'], 'beardL': ['Beard1L', 'Beard2L', 'BeardM'], 'beardR': ['Beard1R', 'Beard2R', 'BeardM'], 'frontL': ['Fore1L', 'Fore2L'], 'frontR': ['Fore1R', 'Fore2R'], 'backL': ['Back1L', 'Back2L', 'BackM'], 'backR': ['Back1R', 'Back2R', 'BackM'], 'backM': ['BackM', 'Back1L', 'Back1R']}
    for c in set(G.who):
        k = np.flatnonzero(who == c)
        if c == '': left = v[k][:, 0] > 0; w[k[left], T.i['BrowL']] = 1; w[k[~left], T.i['BrowR']] = 1; continue
        x = T.chain(v[k], group[c]); hold = ramp01(al[k], .16, .02); jaw = ramp01(v[k][:, 2], 1.045, 1.015) if c.startswith('beard') else np.zeros(len(k)); w[k] = x * (1 - hold)[:, None]; w[k, T.i['Head']] += hold * (1 - jaw); w[k, T.i['Jaw']] += hold * jaw
    return T.trim(w)


# ---- Posing, for looks and for trying the swing out -------------------------------------------------------------------------
def rot(x=0, y=0, z=0):
    x, y, z = np.radians((x, y, z)); cx, sx, cy, sy, cz, sz = cos(x), sin(x), cos(y), sin(y), cos(z), sin(z); return np.array([[cz, -sz, 0], [sz, cz, 0], [0, 0, 1]]) @ np.array([[cy, 0, sy], [0, 1, 0], [-sy, 0, cy]]) @ np.array([[1, 0, 0], [0, cx, -sx], [0, sx, cx]])


class Pose:
    # turns: bone -> 3x3 in his own axes, on top of its parent's. Gives each bone's matrix from rest.
    def __init__(s, B, turns=None, move=(0, 0, 0), set_=None):
        s.B = B; s.R, s.p = {}, {}; turns = turns or {}
        for k, (a, t, up) in B.items():
            R0, p0 = (s.R[up], s.p[up] + s.R[up] @ (a - B[up][0])) if up else (np.eye(3), a + np.array(move, float)); s.R[k] = R0 @ np.asarray(turns.get(k, np.eye(3))); s.p[k] = p0
            if set_ and k in set_: s.R[k], s.p[k] = set_[k]
    def skin(s, v, W, names, n=None):
        A = np.array([s.R[k] for k in names]); b = np.array([s.p[k] - s.R[k] @ s.B[k][0] for k in names]); M_ = np.tensordot(W, A.reshape(-1, 9), 1).reshape(-1, 3, 3); o = np.einsum('nij,nj->ni', M_, v) + W @ b
        if n is None: return o
        q = np.einsum('nij,nj->ni', M_, n); return o, q / np.maximum(np.linalg.norm(q, axis=1, keepdims=True), 1e-9)


def _toward(a, b):
    # The least turning that lays direction a along b.
    a, b = a / np.linalg.norm(a), b / np.linalg.norm(b); v = np.cross(a, b); c = a @ b
    if c < -.9999: x = np.cross(a, (1, 0, 0)); x = x if np.linalg.norm(x) > .1 else np.cross(a, (0, 1, 0)); x /= np.linalg.norm(x); return 2 * np.outer(x, x) - np.eye(3)
    K = np.array([[0, -v[2], v[1]], [v[2], 0, -v[0]], [-v[1], v[0], 0]]); return np.eye(3) + K + K @ K / (1 + c)
def about(x, a): x = np.asarray(x, float) / np.linalg.norm(x); a = radians(a); K = np.array([[0, -x[2], x[1]], [x[2], 0, -x[0]], [-x[1], x[0], 0]]); return np.eye(3) + K * sin(a) + K @ K * (1 - cos(a))
def _frame(f, n): f = np.asarray(f, float) / np.linalg.norm(f); n = np.asarray(n, float); n = n - f * (n @ f); n /= np.linalg.norm(n); return np.stack([f, n, np.cross(f, n)], 1)


class Man(Pose):
    # A pose with hands that go where they are told. arms: side -> dict(at, f, n, pole, curl): where the grip is, which way the fingers and the palm look.
    def __init__(s, B, turns=None, move=(0, 0, 0), arms=None, hold=None):
        super().__init__(B, turns, move); kids = {}; [kids.setdefault(up, []).append(k) for k, (_, _, up) in B.items()]; turns = dict(turns or {})
        def again(k):
            for c in kids.get(k, []): a, t, up = B[c]; s.p[c] = s.p[up] + s.R[up] @ (a - B[up][0]); s.R[c] = s.R[up] @ np.asarray(turns.get(c, np.eye(3))); again(c)
        for d, g in (arms or {}).items():
            U, F, T, H = 'UpperArm' + d, 'Forearm' + d, 'ForeTwist' + d, 'Hand' + d; S, E, W = B[U][0], B[F][0], B[H][0]; f0 = B['Middle' + d + '1'][0] - W; n0 = np.cross(B['Index' + d + '1'][0] - W, B['Little' + d + '1'][0] - W); n0 = n0 if n0[2] < 0 else -n0; R = _frame(g['f'], g['n']) @ _frame(f0, n0).T; f0u = f0 / np.linalg.norm(f0); n0u = _frame(f0, n0)[:, 1]; grip = f0 * .62 + n0u * g.get('off', .030); w = np.asarray(g['at'], float) - R @ grip; sh = s.p[U]; a, b = np.linalg.norm(E - S), np.linalg.norm(W - E); r = w - sh; l = np.linalg.norm(r); l2 = np.clip(l, abs(a - b) + 1e-3, (a + b) * .998); r /= l; w = sh + r * l2; x = (a * a - b * b + l2 * l2) / (2 * l2); y = sqrt(max(0, a * a - x * x)); p = np.asarray(g.get('pole', (0, 1, -1)), float); p = p - r * (p @ r); p /= np.linalg.norm(p); e = sh + r * x + p * y
            s.R[U] = _toward(s.R['Shoulder' + d] @ (E - S), e - sh) @ s.R['Shoulder' + d]; s.p[F] = e; s.R[F] = _toward(s.R[U] @ (W - E), w - e) @ s.R[U]; D = s.R[F].T @ R; ax = (W - E) / np.linalg.norm(W - E); q = D @ n0u; q0 = n0u - ax * (n0u @ ax); q1 = q - ax * (q @ ax); tw = np.degrees(np.arctan2(np.cross(q0, q1) @ ax, q0 @ q1)); s.p[T] = e + s.R[F] @ (B[T][0] - E); s.R[T] = s.R[F] @ about(ax, tw * .55); s.p[H] = w; s.R[H] = R
            for i, fg in enumerate(FINGERS):
                c = np.broadcast_to(g.get('curl', (8, 14, 10)), 3) * (g.get('thumb', .55) if i == 0 else 1); par = H
                for k in range(3): b_ = f'{fg}{d}{k + 1}'; d0 = B[b_][1] - B[b_][0]; ax_ = np.cross(d0, n0u); ax_ = np.cross(d0, np.cross(n0u, f0u) * (-1 if d == 'L' else 1) * 0 + (n0u if i else f0u * .3 + n0u * .9)); s.p[b_] = s.p[par] + s.R[par] @ (B[b_][0] - B[par][0]); s.R[b_] = s.R[par] @ about(ax_, c[k]); par = b_
            for c in kids.get(H, []):
                if c.startswith('Trident'): s.p[c] = s.p[H] + R @ grip; s.R[c] = np.asarray(hold) if hold is not None else R; again(c)
