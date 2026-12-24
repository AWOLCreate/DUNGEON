# Going somewhere while it does it. A move is a way over the ground (to its left, ahead, turned to its left, against time) laid under what the
# body does. The feet are planned afresh for it: one that stands stays where it stands in the room, and is picked up and set down ahead when the
# body has gone on too far without it; a hop takes them all along; a run is the creature's own run, taken as fast as the ground goes by. The body
# leans into its speeding up, its braking and its turns, and what hangs on it trails behind. The game moves the creature along the same way.
#   way(...)      a path from a few keys: {time: (left, ahead, turned)}
#   splice(...)   one body out of pieces of its clips
#   tread(...)    feet, balance and drag, for a body and a path; the clip and its path go into the rig
import numpy as np
from scipy.interpolate import PchipInterpolator, CubicHermiteSpline
from scipy.ndimage import gaussian_filter1d
from anim import *
import flow
STEP = 1 / 15.   # how finely the way is written down for the game
def way(keys, L):
    t = sorted(keys); y = np.array([(tuple(keys[a]) + (0, 0, 0))[:3] for a in t], float)
    if t[0] > 0: t = [0.] + t; y = np.concatenate([y[:1] * 0, y])
    if t[-1] < L: t = t + [L]; y = np.concatenate([y, y[-1:]])
    return PchipInterpolator(t, y, axis=0)
class Way:
    # A way as the game has it: places every STEP, straight between them.
    def __init__(s, k): s.k = np.asarray(k, float); s.t = np.arange(len(s.k)) * STEP
    def __call__(s, t): return np.stack([np.interp(t, s.t, s.k[:, i]) for i in range(3)], -1)
def wave_way(vel, L):
    # A steady pace, for something that goes round and round.
    return lambda t: np.asarray(vel, float) * np.asarray(t)[..., None] if np.ndim(t) else np.asarray(vel, float) * t
def ease(x): x = np.clip(x, 0, 1); return x * x * (3 - 2 * x)
def feet(rig): return [n for n, l in rig.limbs.items() if not l.space and not l.lock]
def tree(rig):
    N = rig.names; ix = {k: i for i, k in enumerate(N)}; up = [ix[rig.B[k][1]] if rig.B[k][1] else -1 for k in N]; return N, ix, up, np.stack([rig.B[k][0] for k in N])
def loc(R, T, up): return np.stack([R[i] if u < 0 else R[u].T @ R[i] for i, u in enumerate(up)]), np.stack([T[i] if u < 0 else R[u].T @ (T[i] - T[u]) for i, u in enumerate(up)])
def glob(r, t, up):
    R, T = np.empty_like(r), np.empty_like(t)
    for i, u in enumerate(up): R[i] = r[i] if u < 0 else R[u] @ r[i]; T[i] = t[i] if u < 0 else T[u] + R[u] @ t[i]
    return R, T
def mixed(a, b, w, up):
    if w <= 0: return a
    if w >= 1: return b
    (r, t), (q, s) = loc(*a, up), loc(*b, up); return glob(np.stack([flow.rot(flow.vec(y @ x.T) * w) @ x for x, y in zip(r, q)]), t * (1 - w) + s * w, up)
def pace(rig, name, legs=None):
    # How fast a gait's feet go by under it when it is played at its own speed: the first foot's, or, if that one is carried clear of the floor (the front of the Deepcrawler), what most of those on the floor do.
    L, Rs, Ts, _ = rig.clips[name]
    def by(f):
        i = rig.names.index(rig.limbs[f].c[-1]); y = np.diff(Ts[:, i, 1]) * (len(Rs) - 1) / L; z = Ts[:-1, i, 2]; m = (z < z.min() + .04 * np.ptp(z) + 1e-4) & (y > 0); return float(np.percentile(y[m], 75)) if m.any() else float(np.percentile(y, 90))
    up = lambda f: float(Ts[:, rig.names.index(rig.limbs[f].c[-1]), 2].min()) - float(rig.B[rig.limbs[f].c[-1]][0][2]); first, *more = feet(rig)          # how far over where it stands it stays, at its lowest
    return by(first) if up(first) < .2 else float(np.median([by(f) for f in more if up(f) < .03]))
def splice(rig, L, parts, path=None):
    # parts: (when it begins, clip, moment of the clip, [speed, how long it takes to come in]). speed 'ground': as fast as the path goes.
    N, ix, up, rest = tree(rig); n = max(2, round(L * FPS) + 1); ts = np.linspace(0, L, n); run = np.zeros(n); stretch = np.ones(n); out = None; parts = sorted(parts, key=lambda p: p[0]); v = np.linalg.norm(np.gradient(path(ts)[:, :2], ts, axis=0), axis=1) if path is not None else ts * 0
    for j, p in enumerate(parts):
        t0, clip, m = p[:3]; sp = p[3] if len(p) > 3 else 1.; fd = p[4] if len(p) > 4 else .12; P = flow.Pose(rig, clip); loop = rig.clips[clip][3]; own = pace(rig, clip) if sp == 'ground' else 1.
        if sp == 'ground': top = 1.9; r = v / own; rate = np.where(r > 1.1, np.minimum(top, 1.1 + (r - 1.1) * .55), np.maximum(r, .55)); s = np.clip(r / np.maximum(rate, 1e-3), .25, 1.75); ph = m + np.concatenate([[0], np.cumsum((rate[1:] + rate[:-1]) / 2 * np.diff(ts))]); ph -= np.interp(t0, ts, ph) - m
        else: ph = m + (ts - t0) * sp; s = np.ones(n)
        got = [None if t < t0 - 1e-6 else P((x % P.L) if loop else min(max(x, 0), P.L)) for t, x in zip(ts, ph)]
        if out is None: out = [g or P(m) for g in got]; run[:] = sp == 'ground'; stretch = s.copy(); continue
        for i, t in enumerate(ts):
            if got[i] is None: continue
            w = float(ease((t - t0) / max(fd, 1e-6))); out[i] = mixed(out[i], got[i], w, up); run[i] = run[i] * (1 - w) + (sp == 'ground') * w; stretch[i] = stretch[i] * (1 - w) + s[i] * w
    return np.stack([o[0] for o in out]), np.stack([o[1] for o in out]), run, stretch
def tread(rig, name, base, path, L, hops=(), loop=False, lean=1., lift=None, slack=None, swing=None, air=None, drop=1., drag=.6, curl=32, roll=None, over=None, keep=.03, foot=True, bob=1., squat=1.):
    # base: (R, T[, run, stretch]). hops: (off, down, height[, how far the feet are drawn up]). roll: (from, to, degrees over, degrees sideways).
    # over: what else the body does, t -> {bone: turn}, on top of it all.
    N, ix, up, rest = tree(rig); Rs, Ts = base[0].copy(), base[1].copy(); n = len(Rs); ts = np.linspace(0, L, n); dt = ts[1]; run = base[2] if len(base) > 2 else np.zeros(n); stretch = base[3] if len(base) > 3 else np.ones(n); W = path(ts); tall = float(np.ptp(rest[:, 2])); F = feet(rig) if foot else []; root = ix[rig.root]; own = [i for i in range(len(N)) if up[i] >= 0]
    if loop:          # what the body itself does was cut out of something longer: what parts its end from its beginning is taken up on the way
        r0, t0 = loc(Rs[0], Ts[0], up); r1, t1 = loc(Rs[-1], Ts[-1], up); gap = [flow.vec(a @ b.T) for a, b in zip(r0, r1)]
        for i in range(n): u = i / (n - 1); u = u * u * (3 - 2 * u); r, t = loc(Rs[i], Ts[i], up); Rs[i], Ts[i] = glob(np.stack([flow.rot(g * u) @ x for g, x in zip(gap, r)]), t + (t0 - t1) * u, up)
    below = {i: [] for i in range(len(N))}
    for i in range(len(N)):
        z = i
        while z >= 0: below[z].append(i); z = up[z]
    P = np.stack([W[:, 0], -W[:, 1], W[:, 0] * 0], 1); Y = np.radians(W[:, 2]); far = lambda t: (lambda w: (V(w[0], -w[1], 0), radians(w[2])))(path(t if loop else np.clip(t, 0, L)))
    # ---- Balance: the floor pushes it the way it speeds up; it leans that way.
    pad = 'wrap' if loop else 'nearest'; s1 = .055 / dt; vel = np.gradient(P, dt, axis=0) if not loop else np.repeat(((P[-1] - P[0]) / L)[None], n, 0); acc = np.gradient(gaussian_filter1d(vel, s1, axis=0, mode=pad), dt, axis=0) if not loop else vel * 0; acc = gaussian_filter1d(acc, s1, axis=0, mode=pad); inv = [rz(-y) for y in Y]; av = np.stack([q @ a for q, a in zip(inv, acc)]); vv = np.stack([q @ a for q, a in zip(inv, gaussian_filter1d(vel, s1, axis=0, mode=pad))]); lk = lean * min(1., (1.0 / max(tall, .5)) ** .35)
    trunk = [i for i in own if not any(N[i] in l.c for l in rig.limbs.values())]; far_ = float(np.ptp(rest[trunk, 1])) / 2; stiff = float(np.clip(.55 * tall / max(far_, .1), .2, 1)); nod = np.clip(-av[:, 1] * 1.15 - vv[:, 1] * 1.3, -10, 17) * lk * stiff; tip = np.clip(av[:, 0] * 1.2 + vv[:, 0] * 1.2, -17, 17) * lk; pace_ = np.linalg.norm(vv, axis=1); legs = [sum(np.linalg.norm(rest[ix[b]] - rest[ix[a]]) for a, b in zip(rig.limbs[f].c, rig.limbs[f].c[1:])) for f in F]; leg = float(np.mean(legs)) if F else tall; H = -drop * .055 * leg * np.minimum(1, pace_ / (2.2 * leg + .5)) * (1 - run)
    hop = np.full(n, -1.); high = np.zeros(n); tuck = np.zeros(n)
    for q in hops:
        a, b, h = q[:3]; tk = q[3] if len(q) > 3 else .10 * leg; x = (ts - a) / (b - a); m = (x > 0) & (x < 1); high = np.where(m, 4 * h * x * (1 - x), high); tuck = np.where(m, tk * np.sin(pi * np.clip(x, 0, 1)), tuck); hop = np.where(m, x, hop); c = squat * min(.16 * leg, .10 * leg + .35 * h); g = lambda t0, w: np.exp(-((ts - t0) / w) ** 2); H -= c * g(a - .075, .085) + c * 1.15 * g(b + .065, .10); nod += lk * stiff * (7 * g(a - .08, .09) - 9 * g(a + .05, .08) + 8 * g(b + .06, .10)) * (1 if h > .02 else 0)
    H = H + high
    # ---- The feet.
    k = max(leg, .3); slack = slack or .17 * k; T0 = swing or .155 * (k / .6) ** .35; lift = lift or .11 * k; air = air or max(1, len(F) // 2); grip = {}; home = np.zeros((len(F), n, 3)); low = np.zeros(len(F))
    for j, f in enumerate(F):
        l = rig.limbs[f]; e = ix[l.c[-1]]; g = np.asarray(l.grip, float) if l.grip is not None else rest[e]; grip[f] = g - rest[e]; home[j] = Ts[:, e] + Rs[:, e] @ grip[f]; low[j] = home[j][:, 2].min()
        if np.any(run > 0): c = rest[e] + grip[f]; o = home[j] - c; home[j] = c + o * np.where(run > .01, 1 + (stretch - 1) * run, 1)[:, None] * V(1, 1, 0) + o * V(0, 0, 1)
    def there(j, t):
        x = np.clip(t / L, 0, 1) * (n - 1) if not loop else (t / L % 1) * (n - 1); i = min(int(x), n - 2); h = home[j][i] * (1 - x + i) + home[j][i + 1] * (x - i); p, y = far(t); q = p + rz(y) @ (h * V(1, 1, 0)); return q, y
    # A gait goes round and round: its feet must end a round where they began it. The steps are laid a little longer or shorter until they do.
    shift = (P[-1] - P[0]) if loop else np.zeros(3); best = None; whole_ = slack
    for size in (1, .94, 1.06, .88, 1.12, .82, 1.2, .75, 1.3) if loop else (1,):
        slack = whole_ * size; at = np.zeros((len(F), n, 3)); face = np.zeros((len(F), n)); bow = np.zeros((len(F), n)); st = [dict(p=there(j, 0)[0], y=there(j, 0)[1], s=None, o=None) for j in range(len(F))]; up_ = np.zeros(n); open_ = 9.
        for lap in range(9 if loop else 1):
            was = (at.copy(), face.copy(), bow.copy(), up_.copy()); up_[:] = 0
            if lap:
                for s in st:
                    s['p'] = s['p'] - shift
                    if s['s'] is not None: a, b, p0, p1, y0, y1 = s['s']; s['s'] = (a - L, b - L, p0 - shift, p1 - shift, y0, y1)
            for i, t in enumerate(ts[:-1] if loop else ts):
                sp = float(pace_[i]); T = max(T0 * (1 - .34 * min(1, sp / (5 * k + 1))), .085); fast = min(1., sp / (3.2 * k + .8)); left = L - t; need = slack * (1 if sp > .25 or loop else .42); need = need if left > .30 or loop else slack * .22; busy = sum(s['s'] is not None for s in st); order = []
                for j, s in enumerate(st):
                    h, y = there(j, t); az = home[j][i][2] - low[j]
                    if hop[i] >= 0:
                        # Taken along through the air, and set down where it will be wanted.
                        q = next(q for q in hops if q[0] < t < q[1]); 
                        if s['s'] is None or s['s'][1] != q[1]: e = there(j, min(q[1] + .04, L)); s['s'] = (t - dt, q[1], s['p'], e[0], s['y'], e[1])
                    elif run[i] > .5 or az > keep * 1.0:
                        # Its own run, or a foot the blow itself lifts: that goes with the body.
                        if s['s'] is not None: a, b, p0, p1, y0, y1 = s['s']; x = ease((t - a) / (b - a)); s['p'] = p0 + (p1 - p0) * x; s['s'] = None
                        if s['o'] is None: s['o'] = (t, s['p'] - h)
                        d = s['o'][1] * (1 - ease((t - s['o'][0]) / .12)); s['p'] = h + d; s['y'] = y; at[j, i] = s['p'] + V(0, 0, 1) * az; face[j, i] = y; bow[j, i] = 0; continue
                    s['o'] = None
                    if s['s'] is not None:
                        a, b, p0, p1, y0, y1 = s['s']; x = (t - a) / (b - a)
                        if x >= 1: s['p'], s['y'], s['s'] = p1, y1, None
                    if s['s'] is None: m = there(j, t + T * .5)[0]; order.append((np.linalg.norm(m - s['p']) / need + abs(y - s['y']) / radians(24) * .8, j))
                for d, j in sorted(order, reverse=True):
                    most = air + round(fast * (len(F) - air) * .8)
                    if d > 1 and (busy < most or d > 2.4) and (loop or left > .05) and hop[i] < 0:
                        s = st[j]; b = t + min(T, max(.07, left)) if not loop else t + T; e, y = there(j, b); e2 = e
                        for tau in np.arange(.02, .34, .02):
                            q, yy = there(j, b + tau)
                            if np.linalg.norm(q - e) > slack * .95: break
                            e2, y = q, yy
                        s['s'] = (t, b, s['p'], e2, s['y'], y); busy += 1
                for j, s in enumerate(st):
                    if s['o'] is not None: continue
                    az = max(0, home[j][i][2] - low[j])
                    if s['s'] is None: at[j, i] = s['p'] + V(0, 0, az); face[j, i] = s['y']; bow[j, i] = 0; continue
                    a, b, p0, p1, y0, y1 = s['s']; x = float(np.clip((t - a) / (b - a), 0, 1)); e = x * x * (3 - 2 * x); z = lift * min(1.5, .55 + np.linalg.norm(p1 - p0) / (2.2 * slack)) * sin(pi * x ** .85) if hop[i] < 0 else high[i] + tuck[i]; at[j, i] = p0 + (p1 - p0) * e + V(0, 0, az + z); face[j, i] = y0 + (y1 - y0) * e; bow[j, i] = curl * sin(pi * min(1, x * 1.1)) * (1 if hop[i] < 0 else .8); up_[i] += sin(pi * x) / len(F)
            if loop and lap > 1:
                d = was[0][:, 0] - at[:, 0]; open_ = float(np.abs(d).max())
                if best is None or open_ < best[0]: best = (open_, *was, d)
            if open_ < .002: break
        if open_ < .002: break
    if loop:          # what is still wanting is made up while each foot is in the air
        _, at, face, bow, up_, d = best; up_ = up_ * 3
        for j in range(len(F)): m = np.r_[0., (bow[j, 1:-1] > 0) + 1e-6]; at[j, :-1] += d[j] * (np.cumsum(m) / m.sum())[:, None]
    if loop: at[:, -1] = at[:, 0] + shift; face[:, -1], bow[:, -1], up_[-1] = face[:, 0], bow[:, 0], up_[0]
    H = H + bob * .030 * leg * gaussian_filter1d(up_, .035 / dt, mode=pad) * (hop < 0) * (1 - run)
    # ---- Put together.
    for i, t in enumerate(ts):
        A = rx(radians(nod[i])) @ ry(radians(tip[i])); c = Ts[i, root].copy(); R0, U0 = Rs[i].copy(), Ts[i].copy(); piv = V(c[0], c[1], c[2] * .55); go = V(0, 0, H[i])
        if roll is not None and roll[0] < t < roll[1]:
            x = ease((t - roll[0]) / (roll[1] - roll[0])); q = rx(radians(roll[2] * x)) @ ry(radians(roll[3] * x)); mid = V(c[0], c[1], c[2] * .92); piv = mid; A = q @ A
        extra = over(t) if over is not None else {}
        if 'Body' in extra: go = go + extra['Body']
        for m in own: Ts[i, m] = piv + A @ (Ts[i, m] - piv) + go; Rs[i, m] = A @ Rs[i, m]
        if over is not None:
            for b_, e in extra.items():
                if b_ not in ix: continue
                m0 = ix[b_]; Q = Rs[i, up[m0]] @ turn(e) @ Rs[i, up[m0]].T; o = Ts[i, m0].copy()
                for m in below[m0]: Rs[i, m] = Q @ Rs[i, m]; Ts[i, m] = o + Q @ (Ts[i, m] - o)
        rolling = 0. if roll is None else float(np.clip(min((t - roll[0]) / .10, (roll[1] - t) / .10), 0, 1))
        for j, f in enumerate(F):
            l = rig.limbs[f]; q = [ix[b] for b in l.c]; e = q[-1]; y = float(np.clip(face[j, i] - Y[i], -.75, .75)); p = inv[i] @ (at[j, i] - P[i]); p[2] = at[j, i, 2] + low[j]; Q = rz(y) @ rx(radians(bow[j, i])) @ R0[e]; want = p - (rz(y) @ R0[e]) @ grip[f] * 1. ; want = want + (rz(y) @ R0[e] - Q) @ grip[f] * .5
            if rolling > 0: want = want * (1 - rolling) + Ts[i, e] * rolling; Q = flow.rot(flow.vec(Rs[i, e] @ Q.T) * rolling) @ Q
            C0, D0 = Rs[i].copy(), Ts[i].copy(); flow.bend(q, [rest[x] for x in q], Rs[i], Ts[i], want, Q)
            for m in below[q[0]]:
                if m in q: continue
                u = up[m]; Rs[i, m] = Rs[i, u] @ (C0[u].T @ C0[m]); Ts[i, m] = Ts[i, u] + Rs[i, u] @ (C0[u].T @ (D0[m] - D0[u]))
        for nm, l in rig.limbs.items():
            if not l.lock: continue
            q = [ix[x] for x in l.c]; e, b = q[-1], ix[l.lock[0]]; w = Ts[i, b] + Rs[i, b] @ (R0[b].T @ (U0[e] - U0[b]))
            if np.linalg.norm(w - Ts[i, e]) > 1e-4: flow.bend(q, [rest[x] for x in q], Rs[i], Ts[i], w, Rs[i, b] @ R0[b].T @ R0[e])
    if rig.springs and drag > 0:
        # Cloth, ears and tails feel the room go by.
        g = np.stack([rz(y) for y in Y]); Rw = np.einsum('nij,nkjl->nkil', g, Rs); Tw = np.einsum('nij,nkj->nki', g, Ts) + P[:, None]
        if not loop: rig.sway(Rw, Tw, False, drag); Rs = np.einsum('nji,nkjl->nkil', g, Rw); Ts = np.einsum('nji,nkj->nki', g, Tw - P[:, None])
    if loop: Rs[-1], Ts[-1] = Rs[0], Ts[0]
    if F:
        off = [max((np.linalg.norm((np.asarray(Ts[i, ix[rig.limbs[f].c[-1]]] + Rs[i, ix[rig.limbs[f].c[-1]]] @ grip[f] - inv[i] @ (at[j, i] - P[i])))[:2]) for i in range(n) if bow[j, i] == 0 and hop[i] < 0 and run[i] < .5 and not (roll is not None and roll[0] - .05 < ts[i] < roll[1] + .05)), default=0.) for j, f in enumerate(F)]; rig.off = getattr(rig, 'off', {}); rig.off[name] = round(float(max(off)) * 100, 1)
    rig.clips[name] = (L, Rs, Ts, loop); rig.paths = getattr(rig, 'paths', {}); rig.paths[name] = path; return rig
def told(rig, name):
    # The way as the game reads it: left, ahead, turned, every fifteenth of a second.
    L = rig.clips[name][0]; n = int(ceil(L / STEP - 1e-6)) + 1; W = rig.paths[name](np.minimum(np.arange(n) * STEP, L)); return [[round(float(x), 3) for x in w[:2]] + [round(float(w[2]), 1)] for w in W]
def trail(b, rig, names, out, n=9, res=(1500, 420), every=None, eye=(-4, -2.2, 2.2), wide=6., at=None, cols=1):
    # The creature drawn along its way, moment by moment, in the room.
    import cv2; from forge import view; rows = []
    for nm in names:
        L = rig.clips[nm][0]; im = None; W = rig.paths[nm]; c = W(np.linspace(0, L, 20)).mean(0); mid = np.asarray(at if at is not None else (c[0], -c[1], .5), float)
        for t in np.linspace(0, L, n):
            w = W(t); G = rz(radians(w[2])); pose = {k: (G @ r, G @ q + V(w[0], -w[1], 0)) for k, (r, q) in rig.world(nm, t).items()}; v = view(b, np.asarray(eye, float) + mid * V(1, 1, 0), mid, wide, res=res, pose=pose, clay=False).astype(np.int16); im = v if im is None else np.where(np.abs(v - bg).max(2, keepdims=True) > 6, v, im) if False else (np.where(np.abs(v - v[0, 0]).max(2, keepdims=True) > 5, v, im))
        im = np.ascontiguousarray(im, np.uint8); cv2.putText(im, f'{nm} {L:.2f}s', (8, 20), 0, .55, (235, 235, 235), 1, cv2.LINE_AA); rows.append(im)
    cv2.imwrite(out, np.concatenate(rows))
