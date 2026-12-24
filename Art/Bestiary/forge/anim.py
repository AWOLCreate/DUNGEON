# Movement without an animation program. A pose is a few named controls: where the body is, how each joint is turned, and where each foot
# or hand is to be; legs and arms are solved to reach. A clip is those controls against time, eased; tails, ears, cloth and jaws that hang
# are swung afterwards by springs. Angles are degrees: (nod, turn, lean): + nods the nose down, turns to its own left, leans to its own left.
import numpy as np
from math import *
from scipy.interpolate import PchipInterpolator
from scipy.ndimage import gaussian_filter1d
FPS = 30
V = lambda *a: np.array(a, float)
def rx(a): c, s = cos(a), sin(a); return np.array([[1, 0, 0], [0, c, -s], [0, s, c]])
def ry(a): c, s = cos(a), sin(a); return np.array([[c, 0, s], [0, 1, 0], [-s, 0, c]])
def rz(a): c, s = cos(a), sin(a); return np.array([[c, -s, 0], [s, c, 0], [0, 0, 1]])
def turn(e): a, b, c = np.radians(np.asarray(e, float)[:3]); return rz(b) @ ry(c) @ rx(a)
def unit(d): return d / max(np.linalg.norm(d), 1e-12)
def axis(d, a): d = unit(d); K = np.array([[0, -d[2], d[1]], [d[2], 0, -d[0]], [-d[1], d[0], 0]]); return np.eye(3) + sin(a) * K + (1 - cos(a)) * K @ K
def between(a, b):
    a, b = unit(a), unit(b); c = np.cross(a, b); d = float(a @ b); n = np.linalg.norm(c); return np.eye(3) if n < 1e-9 else axis(c, atan2(n, d))
def part(R, t):
    # A share of a rotation.
    a = acos(max(-1, min(1, (np.trace(R) - 1) / 2))); w = V(R[2, 1] - R[1, 2], R[0, 2] - R[2, 0], R[1, 0] - R[0, 1]); return np.eye(3) if a < 1e-6 else axis(w, a * t)
def frame(d, u): d = unit(d); u = unit(u - d * (u @ d)); return np.stack([d, u, np.cross(d, u)], 1)


class Limb:
    # chain: upper, lower, (cannon,) foot. grip: the place that is put where the control says; the ankle follows when the foot is turned.
    # follow: how much of the leg's swing the cannon takes up; fold: how far (degrees) it folds as the leg is drawn all the way up.
    # lock: (bone, place, turn): the hand holds a place on what that bone carries, unless '<limb>.free' lets it go (0..1).
    # toe: a joint in front of the grip that stays flat on the ground while the heel comes up. floor: a hand is never put lower than this.
    # haft: (a place on it, its direction): what the hand is closed round. The hand rolls round it rather than let the wrist fold double.
    # space: the bone whose frame the target lives in (None: the ground). blade: a bone above that swings along, and its share.
    def __init__(s, *chain, grip=None, follow=.45, fold=60, space=None, blade=None, share=.35, toe=None, pole=None, floor=None, lock=None, haft=None): s.lock = lock; s.haft = haft; s.c, s.grip, s.follow, s.fold, s.space, s.blade, s.share, s.toe, s.pole, s.floor = chain, grip, follow, fold, space, blade, share, toe, pole, floor


class Rig:
    def __init__(s, bones, limbs, springs=(), root=None, stance=None, gain=None):
        # gain: control -> what its keyed offsets are multiplied by (longer legs, longer arms).
        s.gain = gain or {}
        s.B = {k: (np.asarray(a, float), u) for k, (a, u) in bones.items()}; s.names = list(s.B); s.limbs = limbs; s.root = root or next(k for k, (a, u) in s.B.items() if u == 'Rig'); s.springs = springs; s.stance = stance or {}; s.clips = {}; s.kids = {k: [q for q, (a, u) in s.B.items() if u == k] for k in s.B}; s.solved = {b for l in limbs.values() for b in l.c}
    def pose(s, c):
        R, T = {}, {}; done = set(); zero = np.zeros(3); limb_of = {l.c[0]: (n, l) for n, l in s.limbs.items()}; blade_of = {l.blade: (n, l) for n, l in s.limbs.items() if l.blade}; toe_of = {l.toe: (n, l) for n, l in s.limbs.items() if l.toe}
        for k, (a, u) in s.B.items():
            if k in done: continue
            if u is None: R[k], T[k] = np.eye(3), a.copy(); continue
            P = T[u] + R[u] @ (a - s.B[u][0]); e = c.get(k, zero)
            if k == s.root: P = P + np.asarray(c.get('Body', zero))[:3]; R[k] = R[u] @ turn(e); T[k] = P; continue
            if k in blade_of: n, l = blade_of[k]; g0, g = s.goal(n, l, c, R, T); h0 = s.B[l.c[0]][0]; h = P + R[u] @ (h0 - a); q = part(between(R[u] @ (g0 - h0), g - h), l.share); q = part(q, 1.); R[k] = q @ R[u] @ turn(e); T[k] = P; continue
            if k in limb_of: s.solve(*limb_of[k], c, R, T, P); done |= set(limb_of[k][1].c); continue
            R[k] = R[u] @ turn(e); T[k] = P
            if k in toe_of: n, l = toe_of[k]; pt = float(np.ravel(c.get(n + '.turn', zero))[0]); up = min(1, max(0, float(np.ravel(c.get(n, zero))[2])) / .05); R[k] = R[k] @ rx(-radians(max(0, min(pt, 75)) * (.95 - .75 * up)))
        return R, T
    def goal(s, n, l, c, R, T):
        f = l.c[-1]; g0 = s.B[f][0] if l.grip is None else np.asarray(l.grip, float); o = np.asarray(c.get(n, (0, 0, 0)), float)[:3]
        if l.space:
            p = T[l.space] + R[l.space] @ (g0 + o - s.B[l.space][0]); p[2] = p[2] if l.floor is None or p[2] > l.floor * 1.6 else l.floor + max(0, p[2] - l.floor * .4) / 1.2 * .6 if p[2] > l.floor * .4 else l.floor; return g0, p
        return g0, g0 + o
    def solve(s, n, l, c, R, T, A):
        # A body that spins: which way a knee or an elbow points is told from a share of the body's turn, and a share of a turn leaps as the turn
        # passes half a circle. So the spin is taken off first, the limb is solved for a body that never faces away, and the spin is put back.
        y = float(np.ravel(c.get(s.root, (0, 0, 0)))[1]); a = (y + 180) % 360 - 180; spin = y - (a if abs(a) <= 90 else copysign(180, a) - a)
        if abs(spin) < 1e-6: return s.solve_(n, l, c, R, T, A)
        Z = rz(radians(spin)).T; c2 = dict(c); R2, T2 = {k: Z @ x for k, x in R.items()}, {k: Z @ x for k, x in T.items()}
        if n + '.pull' in c: c2[n + '.pull'] = Z @ np.asarray(c[n + '.pull'], float)
        if not l.space: g0 = s.B[l.c[-1]][0] if l.grip is None else np.asarray(l.grip, float); c2[n] = Z @ (g0 + np.asarray(c.get(n, (0, 0, 0)), float)[:3]) - g0; t = np.array(c.get(n + '.turn', (0, 0, 0)), float); t[1] -= spin; c2[n + '.turn'] = t
        s.solve_(n, l, c2, R2, T2, Z @ A)
        for b in l.c: R[b], T[b] = Z.T @ R2[b], Z.T @ T2[b]
        T[n + '.wants'] = Z.T @ T2[n + '.wants']
    def solve_(s, n, l, c, R, T, A):
        J = [s.B[b][0] for b in l.c]; up = s.B[l.c[0]][1]; Rp = R[up]; g0, g = s.goal(n, l, c, R, T); g = g + np.asarray(c.get(n + '.pull', 0.), float); F = turn(c.get(n + '.turn', (0, 0, 0))); F = (R[l.space] if l.space else np.eye(3)) @ F; e = g + F @ (J[-1] - g0)
        if l.lock:
            b, at, Q = l.lock; at = at + s.along * float(np.ravel(c[n + '.slide'])[0]) if n + '.slide' in c else at; fr = min(1, max(0, float(np.ravel(c.get(n + '.free', 0.))[0]))); q = T[b] + R[b] @ (at - s.B[b][0]); G = R[b] @ Q; e = q + (e - q) * fr; F = part(F @ G.T, fr) @ G
        rl = c.get(n + '.roll')
        if rl is not None and l.haft: h = l.haft[0] - J[-1]; F2 = F @ axis(l.haft[1], radians(float(np.ravel(rl)[0]))); e = e + F @ h - F2 @ h; F = F2
        rest = J[-1] - J[0]; now = e - A
        T[n + '.wants'] = e
        if len(l.c) == 4:
            full = sum(np.linalg.norm(b - a) for a, b in zip(J, J[1:])); sw = between(rest, now); k = max(-.4, min(1, (np.linalg.norm(rest) - np.linalg.norm(now)) / np.linalg.norm(rest))); side = unit(np.cross(J[2] - J[1], J[1] - J[0])); sg = 1 if (axis(side, .3) @ (J[2] - J[3]) - (J[2] - J[3])) @ (J[0] - J[3]) < 0 else -1; C = part(sw, l.follow) @ axis(side, radians(l.fold) * k * sg) @ part(turn(c.get(n + '.shin', (0, 0, 0))), 1.); C = part(F, .5) @ C; hk = e + C @ (J[2] - J[3])
        else: C, hk = F, e
        a, b = np.linalg.norm(J[1] - J[0]), np.linalg.norm(J[2] - J[1]); d = hk - A; D = np.linalg.norm(d); m = (a + b) * .9985
        if D > m: hk = A + d / D * m; D = m; e = hk + (C @ (J[3] - J[2]) if len(l.c) == 4 else 0)
        if D < abs(a - b) * 1.02 + 1e-4: hk = A + unit(d) * (abs(a - b) * 1.02 + 1e-4); D = abs(a - b) * 1.02 + 1e-4
        d0 = J[2] - J[0]; bend = J[1] - J[0]; bend = bend - unit(d0) * (bend @ unit(d0)); bend = unit(np.asarray(l.pole, float)) if l.pole is not None else bend; b1 = part(Rp, .7) @ bend; b1 = part(between(d0, hk - A), .8) @ b1; sp = c.get(n + '.pole')
        if sp is not None and np.any(sp): b1 = axis(hk - A, radians(float(np.ravel(sp)[0]))) @ b1
        ax = unit(hk - A); b1 = unit(b1 - ax * (b1 @ ax)); x = (a * a - b * b + D * D) / (2 * D); h = sqrt(max(0, a * a - x * x)); K = A + ax * x + b1 * h; nrm0 = np.cross(d0, bend); nrm = np.cross(ax, b1)
        R[l.c[0]] = frame(K - A, nrm) @ frame(J[1] - J[0], nrm0).T; T[l.c[0]] = A; R[l.c[1]] = frame(hk - K, nrm) @ frame(J[2] - J[1], nrm0).T; T[l.c[1]] = K
        tw = c.get(n + '.twist')
        if tw is not None: R[l.c[1]] = R[l.c[1]] @ axis(J[2] - J[1], radians(float(np.ravel(tw)[0])))
        if len(l.c) == 4: R[l.c[2]], T[l.c[2]] = C, hk; R[l.c[3]] = F; T[l.c[3]] = hk + C @ (J[3] - J[2])
        else: R[l.c[2]], T[l.c[2]] = F, hk
    # ---- Clips ---------------------------------------------------------------------------------------------------------------------
    def clip(s, name, length, keys=None, layer=None, loop=False, start=None, end=None, base=None, hold=(), swing=1., turns=False):
        # keys: control -> {time: value}. What is not named keeps the stance; what is starts and ends in it unless told otherwise.
        base = {**s.stance, **(base or {})}; n = max(2, round(length * FPS) + 1); ts = np.linspace(0, length, n); C = {}; start, end = {**base, **(start or {})}, {**base, **(end or {})}
        for k in set(start) | set(end) | set(keys or {}):
            q = {float(t): np.atleast_1d(np.asarray(v, float)) for t, v in (keys or {}).get(k, {}).items()}; z = np.zeros(1 if k.endswith(('.pole', '.free')) else 3)
            if loop and q: q.setdefault(0., q.get(float(length), np.asarray(base.get(k, z), float))); q[float(length)] = q[0.]
            q.setdefault(0., np.atleast_1d(np.asarray(start.get(k, z), float))[:len(z)])
            if k not in hold: q.setdefault(float(length), np.atleast_1d(np.asarray(end.get(k, z), float))[:len(z)])
            t = sorted(q); y = np.stack([q[a] for a in t])
            if loop and len(t) > 2: t2 = [a - length for a in t[:-1]] + t + [a + length for a in t[1:]]; y = np.concatenate([y[:-1], y, y[1:]]); C[k] = PchipInterpolator(t2, y, axis=0)(ts)
            else: C[k] = PchipInterpolator(t, y, axis=0)(np.clip(ts, t[0], t[-1])) if len(t) > 1 else np.repeat(y, n, 0)
        F = []; Cs = []
        for i, t in enumerate(ts):
            c = {k: x[i] * s.gain.get(k, 1.) for k, x in C.items()}
            if layer:
                for k, x in layer(t / length if loop else t).items(): c[k] = np.asarray(c.get(k, 0.)) + np.asarray(x, float)
            Cs.append(c)
        F = [s.pose(c) for c in Cs]
        for l in sorted((n for n, l in s.limbs.items() if l.haft), key=lambda n: s.limbs[n].lock is not None):
            r, q = s.roll(l, F, loop)
            if np.any(r) or np.any(q):
                for c, x, y in zip(Cs, r, q): c[l + '.roll'], c[l + '.twist'] = x, y
                F = [s.pose(c) for c in Cs]
        for n, l in s.limbs.items():
            if l.lock and l.haft: F = s.join(n, l, Cs, F, loop)
        Rs = np.stack([[f[0][k] for k in s.names] for f in F]); Ts = np.stack([[f[1][k] for k in s.names] for f in F]); s.sway(Rs, Ts, loop, swing); s.clips[name] = (length, Rs, Ts, loop); return s
    def join(s, n, l, Cs, F, loop, slide=.06, most=.24):
        # Two hands on one haft: where the second cannot reach its place it slides up the haft, and the first comes in by what is still wanting.
        lead = next(k for k, o in s.limbs.items() if o.c[-1] == l.lock[0]); s.along = unit(s.limbs[lead].haft[1]); ease = lambda x: gaussian_filter1d(np.pad(x, ((6, 6), (0, 0)), mode='wrap' if loop else 'edge'), 1.2, axis=0)[6:-6]; pull = np.zeros((len(F), 3)); hold = np.array([1 - min(1, max(0, float(np.ravel(c.get(n + '.free', 0.))[0]))) for c in Cs])[:, None]
        short = lambda: np.stack([T[l.c[-1]] - T[n + '.wants'] for _, T in F]) * hold
        m = short(); far = np.linalg.norm(m, axis=1, keepdims=True)
        if far.max() < .004: return F
        up = ease(np.minimum(far * 1.2, slide))
        for c, q in zip(Cs, up): c[n + '.slide'] = q
        for _ in range(5):
            F = [s.pose(c) for c in Cs]; pull = pull + short() * 1.05; d = np.linalg.norm(pull, axis=1, keepdims=True); p = ease(pull * np.minimum(1, most / np.maximum(d, 1e-9)))
            for c, q in zip(Cs, p): c[lead + '.pull'] = q
        return [s.pose(c) for c in Cs]
    def roll(s, n, F, loop, near=45, far=95):
        # How far a hand has to roll round what it holds, frame by frame, so that the wrist bends no more than it must, and how far the
        # forearm turns along with it (degrees). A wrist that is easy is left alone. Either way round will do from upside down, but it stays
        # the way it began, and it is never sudden.
        l = s.limbs[n]; J = [s.B[b][0] for b in l.c]; f = unit(J[-1] - J[-2]); M = np.stack([R[l.c[-2]].T @ R[l.c[-1]] for R, _ in F]); X = lambda a: np.array([[0, -a[2], a[1]], [a[2], 0, -a[0]], [-a[1], a[0], 0]]); step = lambda x: np.clip(x, 0, 1) ** 2 * (3 - 2 * np.clip(x, 0, 1))
        def settle(best, w, lean):
            # The turn that takes the shortest way round, in each stretch of time that asks for one.
            best = np.unwrap(best); out = np.zeros(len(F)); on = np.flatnonzero(w > 0)
            for g in np.split(on, np.flatnonzero(np.diff(on) > 1) + 1):
                if len(g): m = (best[g] * w[g]).sum() / w[g].sum(); out[g] = np.degrees(best[g] - 2 * pi * round(m / (2 * pi) - lean)) * w[g]
            q = np.pad(out, 6, mode='wrap' if loop else 'edge'); return gaussian_filter1d(q, 2)[6:-6]
        side = .12 if n[-1] == 'R' else -.12; out = np.zeros(len(F))
        if l.haft: a = unit(l.haft[1]); bend = np.degrees(np.arccos(np.clip(np.einsum('i,nij,j->n', f, M, f), -1, 1))); out = settle(np.arctan2(np.einsum('i,nij,j->n', f, M, X(a) @ f), np.einsum('i,nij,j->n', f, M, f - a * (a @ f))), step((bend - near) / (far - near)), side); M = M @ np.stack([axis(a, radians(x)) for x in out])
        t = np.arctan2(-np.einsum('nij,ji->n', M, X(f)), np.trace(M, axis1=1, axis2=2) - np.einsum('i,nij,j->n', f, M, f)); return out, settle(t, step((np.abs(np.degrees(t)) - 25) / 60), 0) * .7
    def sway(s, Rs, Ts, loop, much=1.):
        # Each hanging joint is a weight on a spring pulled along by what carries it. spring: (bone, tip, pull, drag, weight, share)
        if not s.springs: return
        ix = {k: i for i, k in enumerate(s.names)}; n = len(Rs); L = [(k, np.asarray(tip, float) - s.B[k][0], pull, drag, w, sh) for k, tip, pull, drag, w, sh in s.springs]; own = {k for k, *_ in L}; st = {}; sub = 4; dt = 1 / FPS / sub; want = Rs.copy(); order = [k for k in s.names]; under = set()
        for k in s.names:
            if k in own or s.B[k][1] in under: under.add(k)
        loc = {k: np.einsum('nji,njk->nik', want[:, ix[s.B[k][1]]], want[:, ix[k]]) for k in under}; byname = {l[0]: l for l in L}
        for lap in range(3 if loop else 1):
            for f in range(n):
                for k in order:
                    if k not in under: continue
                    u = ix[s.B[k][1]]; i = ix[k]; base = Rs[f, u] @ loc[k][f]; P = Ts[f, u] + Rs[f, u] @ (s.B[k][0] - s.B[s.B[k][1]][0]); Ts[f, i] = P
                    if k not in own: Rs[f, i] = base; continue
                    _, tip, pull, drag, w, sh = byname[k]; ln = np.linalg.norm(tip); goal = P + base @ tip
                    if k not in st: st[k] = [goal.copy(), np.zeros(3)]
                    p, v = st[k]
                    for q in range(sub): v += ((goal - p) * pull - v * drag + V(0, 0, -9.8 * w)) * dt; p += v * dt
                    d = p - P; m = np.linalg.norm(d); p = P + d / max(m, 1e-6) * ln; p = goal + (p - goal) * min(1, .9 * ln / max(np.linalg.norm(p - goal), 1e-6)); st[k] = [p, v]; Rs[f, i] = part(between(base @ tip, p - P), sh * much) @ base
        if loop: Rs[-1], Ts[-1] = Rs[0], Ts[0]
    # ---- Gaits ---------------------------------------------------------------------------------------------------------------------
    def gait(s, phase, speed, period, duty, lift, curl=35, centre=None, reach=0., swingout=0.):
        # Feet that hold the ground: while down each goes back exactly as fast as the body goes on. phase: limb -> when it lands (0..1).
        st = speed * period * duty
        def f(u):
            c = {}
            for n, ph in phase.items():
                up = lift[n[:-1]] if isinstance(lift, dict) else lift; x = (u - ph) % 1.; y0 = (centre or {}).get(n, 0.) - reach
                if x < duty: k = x / duty; y = -st / 2 + st * k; z = 0.; p = curl * .55 * max(0, (k - .72) / .28) ** 1.6; o = 0.
                else: k = (x - duty) / (1 - duty); e = k * k * (3 - 2 * k); e = e * .75 + k * .25; y = st / 2 - st * e; z = up * sin(pi * k ** .8) ** 1.1; p = curl * (.55 * (1 - k) ** 2 + sin(pi * min(1, k * 1.15)) * .85) - curl * .35 * max(0, (k - .7) / .3) * (1 - max(0, (k - .92) / .08)); o = swingout * sin(pi * k)
                sg = 1 if n.endswith('L') else -1; c[n] = V(o * sg, y0 + y, z); c[n + '.turn'] = V(p, 0, 0)
            return c
        return f
    def mirror(s, name, new):
        # The same blow from the other side.
        L, R, T, loop = s.clips[name]; F = np.diag([-1., 1, 1]); o = lambda k: k[:-1] + ('R' if k[-1] == 'L' else 'L') if k[-1] in 'LR' and (k[:-1] + ('R' if k[-1] == 'L' else 'L')) in s.B else k; i = [s.names.index(o(k)) for k in s.names]; s.clips[new] = (L, F @ R[:, i] @ F, T[:, i] @ F, loop); return s
    def world(s, name, t): L, R, T, _ = s.clips[name]; i = int(round(np.clip(t / L, 0, 1) * (len(R) - 1))); return {k: (R[i, j], T[i, j]) for j, k in enumerate(s.names)}
    def path(s, name, bone): return s.clips[name][2][:, s.names.index(bone)]
def layers(*fs):
    def f(t):
        c = {}
        for g in fs:
            for k, x in g(t).items(): c[k] = np.asarray(c.get(k, 0.)) + np.asarray(x, float)
        return c
    return f
wave = lambda u, k=1, p=0.: sin(2 * pi * (u * k - p))


def strip(b, rig, names, out, eye=(-3, -1.2, .8), at=(0, 0, .5), wide=2.2, n=8, res=(300, 260), clay=True, times=None):
    # A row of moments for each clip.
    import cv2; from forge import view, sheet_of; rows = []
    for nm in names:
        L = rig.clips[nm][0]; ts = (times or {}).get(nm) or np.linspace(0, L, n); ims = [cv2.putText(view(b, np.asarray(eye), np.asarray(at), wide, res=res, pose=rig.world(nm, t), clay=clay).copy(), f'{nm} {t:.2f}', (6, 16), 0, .45, (235, 235, 235), 1, cv2.LINE_AA) for t in ts]; rows.append(np.concatenate(ims, 1))
    w = max(r.shape[1] for r in rows); cv2.imwrite(out, np.concatenate([np.pad(r, ((0, 0), (0, w - r.shape[1]), (0, 0))) for r in rows]))
def lowest(b, rig, every=3):
    # How far each clip goes through the floor, or hangs over it, at its worst (metres).
    out = {}
    for nm, (L, Rs, Ts, _) in rig.clips.items(): out[nm] = [round(float(b.bend(rig.world(nm, L * i / (len(Rs) - 1)))[0][:, 2].min()), 3) for i in range(0, len(Rs), every)]
    return {k: (min(v), max(v)) for k, v in out.items()}
def reaches(rig, strikes, front):
    # Where the striking point is while it strikes: how far ahead of the middle, how high, how far it is to the side; and whether the clip is as long as the blow.
    for k, s in strikes.items():
        L, Rs, Ts, _ = rig.clips[k]; p = rig.path(k, s['socket']); t = np.linspace(0, L, len(p)); a, q, _r = s['time']; m = (t >= a - .02) & (t <= a + q + .02); far = np.hypot(p[m, 0], p[m, 1]).max() if s.get('flank') else -p[m, 1].min(); print(f"{k:10s} clip {L:.2f}/{sum(s['time']):.2f}  ahead {-p[m,1].max():.2f}..{-p[m,1].min():.2f}  side {p[m,0].min():+.2f}..{p[m,0].max():+.2f}  high {p[m,2].min():.2f}..{p[m,2].max():.2f}  covers {far + s['radius'] + front:.2f} of {s['reach']:.2f}" + (f" (+{s['advance']} forward)" if s.get('advance') else ''))
