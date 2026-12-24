# From one blow into the next. Where the last blow has left the body, and how fast it was still going, is where the next one starts: every
# joint keeps its speed and is led over to the drawn-back pose of what follows, feet that must move are picked up and set down one after
# another, a hand on the weapon stays on it, and the last part of the wind-up is the next blow's own, at its own speed. So a joining clip
# begins exactly in the one blow and ends exactly in the other, at the moment it strikes.
#   python3 flow.py Knight [Hound ...]     write Bestiary/Flow/<Name>_Flow.fbx and flow.json, and say how well the joints fit
#   python3 flow.py cathedral            the links of the Drowned Cathedral's creatures (no clips)
#   python3 flow.py film Knight Swing,Reverse,Boot out.mp4      a string as the game plays it
import sys, os, json
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path[:0] = [os.path.join(HERE, '..', 'beasts'), HERE]
import numpy as np
from anim import *
from strings import STRINGS, CATHEDRAL
FLOW = os.path.join(HERE, '..', '..', '..', 'Assets', 'Resources', 'World', 'Bestiary', 'Flow'); BOOK = os.path.join(HERE, '..', 'flow.json')
def vec(R):
    # A turn as an axis times an angle.
    c = max(-1., min(1., (np.trace(R) - 1) / 2)); a = acos(c); w = V(R[2, 1] - R[1, 2], R[0, 2] - R[2, 0], R[1, 0] - R[0, 1])
    if a < 1e-6: return w / 2
    if a > pi - 1e-3: S = (R + np.eye(3)) / 2; i = int(np.argmax(np.diag(S))); u = S[:, i] / sqrt(max(S[i, i], 1e-9)); return u * a * (1 if u @ w >= 0 else -1)
    return w * (a / (2 * sin(a)))
def rot(v): a = float(np.linalg.norm(v)); return np.eye(3) if a < 1e-9 else axis(v / a, a)
def fade(x0, v0, d, t, most):
    # What is left at t of an offset that starts as x0 still moving at v0 and is gone, and at rest, at d.
    if t >= d: return x0 * 0.
    n = float(np.linalg.norm(v0)); top = (1.4 * float(np.linalg.norm(x0)) + most) / d; v = v0 * min(1., top / max(n, 1e-9)); T = d
    # quintic with x(0)=x0, x'(0)=v, x''(0)=0 and nothing left of it at T
    u = t / T; return x0 * (1 - 10 * u ** 3 + 15 * u ** 4 - 6 * u ** 5) + v * T * (u - 6 * u ** 3 + 8 * u ** 4 - 3 * u ** 5)
class Pose:
    # A clip read at any moment, each joint against the one that carries it, as the game reads it.
    def __init__(s, rig, name): s.L, s.R, s.T, _ = rig.clips[name]; s.n = len(s.R) - 1; ix = {k: i for i, k in enumerate(rig.names)}; s.up = [ix[rig.B[k][1]] if rig.B[k][1] else -1 for k in rig.names]
    def __call__(s, t):
        x = np.clip(t / s.L, 0, 1) * s.n; i = min(int(x), s.n - 1); f = x - i; A, B, P, Q = s.R[i], s.R[i + 1], s.T[i], s.T[i + 1]
        if f < 1e-6: return A.copy(), P.copy()
        R, T = np.empty_like(A), np.empty_like(P)
        for j, u in enumerate(s.up):
            if u < 0: R[j] = rot(vec(B[j] @ A[j].T) * f) @ A[j]; T[j] = P[j] * (1 - f) + Q[j] * f; continue
            a, b = A[u].T @ A[j], B[u].T @ B[j]; R[j] = R[u] @ rot(vec(b @ a.T) * f) @ a; T[j] = T[u] + R[u] @ (A[u].T @ (P[j] - P[u]) * (1 - f) + B[u].T @ (Q[j] - Q[u]) * f)
        return R, T
def through(rig, S, k):
    # When a blow has spent itself: the striking point has slowed to a third of its best.
    L, Rs, Ts, _ = rig.clips[k]; a, q, r = S[k]['time']; dt = L / (len(Rs) - 1); v = np.linalg.norm(np.gradient(Ts[:, rig.names.index(S[k]['socket'])], dt, axis=0), axis=1); e = a + q; t = np.arange(len(Rs)) * dt; return min(next((float(x) for x, y in zip(t, v) if x >= e and y < .34 * v.max()), e + .1), e + min(.2, .45 * r))
def drawn(rig, S, k):
    # When it is drawn all the way back: the stillest moment before it goes.
    L, Rs, Ts, _ = rig.clips[k]; a = S[k]['time'][0]; dt = L / (len(Rs) - 1); v = np.linalg.norm(np.gradient(Ts, dt, axis=0), axis=2).mean(1) + .5 * np.linalg.norm(np.gradient(Ts[:, rig.names.index(S[k]['socket'])], dt, axis=0), axis=1); w = [i for i in range(len(Rs)) if .4 * a <= i * dt <= a - .08]; return float(min(w, key=lambda i: v[i]) * dt) if w else a * .6
def warp(a, coil, beat):
    # Where in the next blow's own wind-up the joining clip is, t seconds in; at the end it runs at its own speed.
    lead = a - coil
    if beat > lead + .1:
        pre = beat - lead; s0 = coil - min(.45 * pre, .5 * coil, .16); return (lambda t: s0 + (coil - s0) * (lambda u: u + .0 * u)(t / pre) if t < pre else coil + (t - pre)), max(pre + .3 * lead, .22 if beat > .3 else beat * .7)
    k = (lead - beat) / beat ** 2; return (lambda t: a - ((beat - t) + k * (beat - t) ** 2)), beat * .74
def bend(chain, J, Rs, Ts, at, foot):
    # The limb solved to put its end `at`, turned as `foot`, bending the way it already bends. J: places at rest, in the chain's order.
    q = chain; e = q[-1]
    if len(q) == 4: C = Rs[q[2]]; hk = at - C @ (J[3] - J[2])
    else: hk = at
    A, K0, H0 = Ts[q[0]], Ts[q[1]], Ts[q[2]]; a, b = np.linalg.norm(J[1] - J[0]), np.linalg.norm(J[2] - J[1]); d = hk - A; D = np.linalg.norm(d); m = (a + b) * .9995; D2 = min(max(D, abs(a - b) * 1.001 + 1e-6), m); ax = d / max(D, 1e-9); g = between(H0 - A, ax); bd = g @ (K0 - A); bd = bd - ax * (bd @ ax)
    if np.linalg.norm(bd) < 1e-6: bd = Rs[q[0]] @ V(0, 1, 0); bd = bd - ax * (bd @ ax)
    bd = unit(bd); x = (a * a - b * b + D2 * D2) / (2 * D2); h = sqrt(max(0, a * a - x * x)); K = A + ax * x + bd * h; H = A + ax * D2; R0 = between(g @ (K0 - A), K - A) @ g @ Rs[q[0]]; base = R0 @ Rs[q[0]].T @ Rs[q[1]]; R1 = between(base @ (J[2] - J[1]), H - K) @ base; Rs[q[0]] = R0; Ts[q[1]] = K; Rs[q[1]] = R1; Ts[q[2]] = H
    if len(q) == 4: Ts[q[3]] = H + Rs[q[2]] @ (J[3] - J[2])
    Rs[e] = foot
def join(rig, S, A, ta, B, beat, carry=1.):
    # carry: how much of its speed it keeps. A guard throws a blow back a little.
    # -> (length, R, T, loop): the way from A at ta into B at the moment it strikes.
    pa, pb = Pose(rig, A), Pose(rig, B); a = S[B]['time'][0]; coil = drawn(rig, S, B); tb, d = warp(a, coil, beat)
    if S[B].get('like') and beat <= a: tb, d = (lambda t: a - beat + t), beat * .74          # it is on its way already: its feet are where the way has them
    n = max(3, round(beat * FPS) + 1); ts = np.linspace(0, beat, n); N = rig.names; ix = {k: i for i, k in enumerate(N)}; up = [ix[rig.B[k][1]] if rig.B[k][1] else -1 for k in N]; rest = np.stack([rig.B[k][0] for k in N]); h = 1 / 60
    def local(P): R, T = P; r = np.stack([R[i] if u < 0 else R[u].T @ R[i] for i, u in enumerate(up)]); t = np.stack([T[i] if u < 0 else R[u].T @ (T[i] - T[u]) for i, u in enumerate(up)]); return r, t
    r0 = (tb(h) - tb(0)) / h; now, was = pa(ta), pa(ta - h); goal, before = pb(tb(0)), pb(max(0., tb(0) - r0 * h)); la, lw, lb, lp = local(now), local(was), local(goal), local(before); X = [vec(p @ q.T) for p, q in zip(la[0], lb[0])]; XV = [(x - vec(p @ q.T)) / h for x, p, q in zip(X, lw[0], lp[0])]; XV = [v * carry if np.linalg.norm(v) < 40 else v * 0 for v in XV]; Y = la[1] - lb[1]; YV = (Y - (lw[1] - lp[1])) / h * carry
    tall = float(np.ptp(rest[:, 2])); L = {}
    for name, l in rig.limbs.items():
        if l.space and not l.lock: continue
        q = [ix[b] for b in l.c]; f = q[-1]; J = [rest[i] for i in q]; b = ix[l.lock[0]] if l.lock else None; g = rest[f] if l.grip is None else np.asarray(l.grip, float)
        def put(P, b=b, f=f): R, T = P; return (R[f], T[f]) if b is None else (R[b].T @ R[f], R[b].T @ (T[f] - T[b]))
        ra, xa = put(now); rw, xw = put(was); rb, xb = put(goal); rp, xp = put(before); low = lambda P: (P[1][f] + P[0][f] @ (g - rest[f]))[2]; down = b is None and max(low(now), low(goal)) < .035 * tall + .01; L[name] = dict(q=q, f=f, J=J, b=b, put=put, x=xa - xb, v=((xa - xb) - (xw - xp)) / h * carry, r=vec(ra @ rb.T), w=(vec(ra @ rb.T) - vec(rw @ rp.T)) / h * carry, down=down)
    walk = sorted([k for k, l in L.items() if l['down'] and np.linalg.norm(l['x']) > .025 * tall], key=lambda k: -np.linalg.norm(L[k]['x'])); span = max(min(d, beat - .04), .14)
    legs = [k for k in rig.limbs if k in L and L[k]['b'] is None]
    for j, k in enumerate(walk): g = (legs.index(k) // 2 + legs.index(k)) % 2 if len(legs) > 2 else j % 2; L[k]['go'] = ((0, .58), (.36, 1.))[g]
    Rs, Ts = [], []
    for t in ts:
        P = pb(tb(t)); r, x = local(P); R, T = np.empty_like(r), np.empty_like(x)
        for i, u in enumerate(up):
            o = r[i] if t >= d else rot(fade(X[i], XV[i], d, t, .5)) @ r[i]; y = x[i] + fade(Y[i], YV[i], d, t, .03 * tall)
            if u < 0: R[i], T[i] = o, y
            else: R[i] = R[u] @ o; T[i] = T[u] + R[u] @ y
        if t >= d and all(t >= span * l['go'][1] for l in L.values() if 'go' in l): Rs.append(P[0]); Ts.append(P[1]); continue
        F0, F1 = R.copy(), T.copy()
        for k, l in L.items():
            f, b = l['f'], l['b']; rb, xb = l['put'](P); turn_ = rot(fade(l['r'], l['w'], d, t, .3)) @ rb
            if b is None and l['down']:
                w0, w1 = l.get('go', (0., 1.)); u = min(1., max(0., (t / span - w0) / (w1 - w0))); e = u * u * (3 - 2 * u); far = float(np.linalg.norm(l['x'][:2])); at = xb + l['x'] * (1 - e) + V(0, 0, (min(.30 * far, .07 * tall) + .008 * tall) * sin(pi * u) if 'go' in l else 0.)
                turn_ = rot(l['r'] * (1 - e)) @ rb
            else: at = xb + fade(l['x'], l['v'], d, t, .04 * tall)
            if b is not None: at = T[b] + R[b] @ at; turn_ = R[b] @ turn_
            kids = [i for i in range(len(N)) if i not in l['q'] and any(under(up, i, z) for z in l['q'])]; old = R[l['q']].copy() if False else {z: (R[z].copy(), T[z].copy()) for z in l['q']}; bend(l['q'], l['J'], R, T, at, turn_)
            for i in kids:
                u = up[i]; Ru = old[u][0] if u in old else F0[u]; Tu = old[u][1] if u in old else F1[u]; ro, to = Ru.T @ F0[i], Ru.T @ (F1[i] - Tu); R[i] = R[u] @ ro; T[i] = T[u] + R[u] @ to
            for i in kids: F0[i], F1[i] = R[i], T[i]
            for z in l['q']: F0[z], F1[z] = R[z], T[z]
        Rs.append(R); Ts.append(T)
    return beat, np.stack(Rs), np.stack(Ts), False
def under(up, i, z):
    while i >= 0:
        i = up[i]
        if i == z: return True
    return False
def linked(R, S, l):
    # The joining clip with no joint leaping in it (steady.py).
    import steady, types; c = joined(R, S, l); r = types.SimpleNamespace(names=R.names, B=R.B, limbs=R.limbs, root=R.root, clips={'c': c}); steady.steady(r, say=False); steady.soften(r, most=55, say=False); n = r.clips['c']; return n if n[2][:, :, 2].min() > c[2][:, :, 2].min() - .02 else c          # not at the price of going through the floor
def joined(R, S, l):
    # The joining clip of a link; one that would dip into the floor is made again without its speed.
    A, B = l['after'], l['next']; ta = l['at'] / .34 * R.clips['Parried'][0] if A == 'Parried' else l['at']; floor = min(float(R.clips[A][2][:, :, 2].min()), float(R.clips[B][2][:, :, 2].min())) - .03
    for carry in ((-.2,) if l['on'] == 'block' else (1., .5)) + (0.,):
        c = join(R, S, A, ta, B, l['beat'], carry)
        if c[2][:, :, 2].min() > floor: return c
    # Still too low: it is carried over the floor for as long as it needs to be.
    lack = np.maximum(0, floor + .03 - c[2][:, :, 2].min(1)); lack = np.array([max(lack[j] * (.5 + .5 * cos(pi * min(1, abs(i - j) / 5))) for j in range(len(lack))) for i in range(len(lack))]); lack[0] = lack[-1] = 0; c[2][:, [i for i, k in enumerate(R.names) if R.B[k][1]], 2] += lack[:, None]
    return c
def title(l): return f"{l['after']}_{'' if l['on'] == 'any' else l['on'] + '_'}{'held_' if l.get('held') else ''}{l['next']}"
RECOIL = .22      # seconds after a parry at which it comes back
def book(kind, m=None, R=None):
    # Every link of a creature with its moment, its clip and what it is allowed to reach.
    import importlib
    import whole; R, m = (R, m) if R else whole.body(kind.lower(), m); S = m.STRIKES; D = STRINGS[getattr(m, 'BASE', m.NAME).capitalize()]; out = []; seen = set()
    for l in D['links']:
        l = dict(l); A, B = l['after'], l['next']; assert B in S and (A in S or A == 'Parried'), l; key = (A, l['on'], B); l['held'] = key in seen; seen.add(key); a, q, _r = S[A]['time'] if A in S else (0, 0, 0)
        # a guard stops it as it lands; otherwise it runs out first. Turned aside, it is thrown back and comes again from there.
        l['at'] = round(RECOIL if A == 'Parried' else a + q * .8 if l['on'] == 'block' else through(R, S, A), 3); l['clip'] = title(l); out.append(l)
    return m, R, S, D, out
def written(name, D, links):
    import fcntl
    with open('/tmp/flow.lock', 'w') as lk:
        fcntl.flock(lk, fcntl.LOCK_EX); J = json.load(open(BOOK)) if os.path.exists(BOOK) else {}; J[name] = dict(most=D['most'], restraint=D['restraint'], breath=D['breath'], links=[{k: l[k] for k in ('after', 'on', 'next', 'at', 'beat', 'weight', 'clip')} for l in links]); json.dump(J, open(BOOK, 'w'), indent=1)
def cathedral():
    # Links alone: they take over as the active part of a blow ends (a guard: as it lands), and the game does the rest.
    M = json.load(open(os.path.join(HERE, '..', '..', 'Cathedral', 'Creatures', 'moves.json')))
    for name, D in CATHEDRAL.items():
        S = {b['id']: b for b in M[name]}
        for l in D['links']: b = S[l['after']]; assert l['next'] in S, l; l['at'] = round(b['startup'] + b['active'] * (.8 if l['on'] == 'block' else 1) + (0 if l['on'] == 'block' else .06), 3); l['clip'] = ''
        written(name, D, D['links']); print(name, len(D['links']), 'links')
def make(kind):
    import fbx
    m, R, S, D, links = book(kind); st = R.clips['Parried'][0]; clips = {}; rows = []; fast = {}
    speed = lambda T, dt: np.linalg.norm(np.diff(T, axis=0), axis=2).max(1) / dt
    for k, (L, r, T, _) in R.clips.items(): fast[k] = float(speed(T, L / (len(r) - 1)).max())
    top = max(fast[k] for k in S); N = R.names; feet = [(n, N.index(l.c[-1])) for n, l in R.limbs.items() if not l.space]
    for l in links:
        ta = l['at'] / .34 * st if l['after'] == 'Parried' else l['at']; c = linked(R, S, l); clips[l['clip']] = c[:3]; r0, t0 = Pose(R, l['after'])(ta); r1, t1 = Pose(R, l['next'])(S[l['next']]['time'][0]); e0 = float(np.abs(c[2][0] - t0).max()); e1 = float(np.abs(c[2][-1] - t1).max()); v = float(speed(c[2], l['beat'] / (len(c[1]) - 1)).max()); gap = max(float(np.abs(c[2][:, N.index(b)] - c[2][:, N.index(a)] - np.einsum('nij,j->ni', c[1][:, N.index(a)], R.B[b][0] - R.B[a][0])).max()) for n_, q in R.limbs.items() for a, b in zip(q.c, q.c[1:])) if R.limbs else 0.; low = float(min(c[2][:, i, 2].min() for i in range(len(N)))); base = min(float(R.clips[l['after']][2][:, :, 2].min()), float(R.clips[l['next']][2][:, :, 2].min())); rows.append((l['clip'], e0, e1, v, v / top, low - base, gap))
    os.makedirs(FLOW, exist_ok=True); size = fbx.write(f'{FLOW}/{m.NAME}_Flow.fbx', {**{'Flow': (np.zeros(3), None)}, **R.B}, {}, {k: (L, np.concatenate([np.tile(np.eye(3), (len(r), 1, 1, 1)), r], 1), np.concatenate([np.zeros((len(r), 1, 3)), T], 1)) for k, (L, r, T) in clips.items()}, still_=.25); written(m.NAME, D, links)
    print(f"{m.NAME}: {len(links)} links, {size / 1e6:.2f} MB; begins within {max(r[1] for r in rows) * 1000:.1f} mm, ends within {max(r[2] for r in rows) * 1000:.1f} mm"); print(f'   limbs hold together within {max(r[6] for r in rows) * 1000:.1f} mm'); worst = sorted(rows, key=lambda r: -r[4])[:4]; print('   fastest against its own blows:', ', '.join(f'{r[0]} x{r[4]:.2f}' for r in worst)); deep = [r for r in rows if r[5] < -.03]; print('   lower than either blow goes:', ', '.join(f'{r[0]} {r[5] * 100:.0f} cm' for r in deep) or 'none'); return m, R, clips, links
def played(m, R, links, names, how=()):
    # A string as the game plays it: [(clip, from, to)], and when each blow strikes. how: what became of each blow, 'any' where nothing is said.
    S = m.STRIKES; out = []; t0 = 0.; now = names[0]; blows = []; t = 0.
    for i, nx in enumerate(names[1:]):
        on = how[i] if i < len(how) else None; held = nx.endswith('+'); nx = nx.rstrip('+'); l = next(l for l in links if l['after'] == now and l['next'] == nx and (on is None or l['on'] in (on, 'any')) and l['held'] == held); end = l['at'] / .34 * R.clips['Parried'][0] if now == 'Parried' else l['at']
        if now in S and t0 < S[now]['time'][0]: blows.append(t + S[now]['time'][0] - t0)
        out.append((now, t0, end)); t += end - t0; out.append((l['clip'], 0., l['beat'])); t += l['beat']; blows.append(t); now = nx; t0 = S[nx]['time'][0]
    out.append((now, t0, R.clips[now][0])); return out, blows
def look(parts, t):
    for c, a, b in parts:
        if t <= b - a: return c, a + t
        t -= b - a
    return parts[-1][0], parts[-1][2]
def ready(kind, clips=()):
    # Its painted body at half its triangles, ready to be drawn quickly; its rig with the joining clips in it.
    import pickle, cv2, ship; from forge import tangents
    m, R, S, D, links = book(kind); b = pickle.load(open(f'/tmp/{kind.lower()}.pkl', 'rb')); q = ship.lighter(b, .5); b.v, b.n, b.t, b.f, b.w = q['v'], q['n'], q['uv'], q['f'], q['w']; b.tn = tangents(b.v, b.f, b.t); b.R = {k: (cv2.resize(x, None, fx=.5, fy=.5, interpolation=cv2.INTER_AREA) if x.dtype != bool else x) for k, x in b.R.items()}
    for l in links:
        if not clips or (l['after'], l['next']) in clips: R.clips[l['clip']] = linked(R, S, l)
    return m, R, links, b
def film(kind, strings, path, fps=30, res=(560, 420)):
    # strings: 'Swing,Reverse:block,Boot' (what became of a blow stands after it).
    import subprocess, cv2; from forge import view
    names = [[w.split(':') for w in s.split(',')] for s in strings]; pairs = {(a[0], b[0].rstrip('+')) for s in names for a, b in zip([[x[0].rstrip('+')] + x[1:] for x in s], s[1:])}; m, R, links, b = ready(kind, pairs); st = m.STAGE; ff = subprocess.Popen(['ffmpeg', '-y', '-loglevel', 'error', '-f', 'rawvideo', '-pix_fmt', 'bgr24', '-s', f'{res[0]}x{res[1]}', '-r', str(fps), '-i', '-', '-c:v', 'libx264', '-pix_fmt', 'yuv420p', '-crf', '20', path], stdin=subprocess.PIPE)
    for s in names:
        parts, blows = played(m, R, links, [x[0] for x in s], [x[1] if len(x) > 1 else None for x in s]); T = sum(b_ - a for _, a, b_ in parts); say = ' > '.join(x[0].rstrip('+') + (f' ({x[1]})' if len(x) > 1 else '') for x in s)
        for i in range(int(T * fps) + 6): t = min(T, i / fps); im = np.ascontiguousarray(view(b, st['eye'], st['at'], st['wide'] * 1.1, res=res, pose=R.world(*look(parts, t))), np.uint8).copy(); cv2.putText(im, m.NAME, (12, 24), 0, .6, (240, 240, 240), 1, cv2.LINE_AA); cv2.putText(im, say, (12, res[1] - 14), 0, .46, (200, 215, 230), 1, cv2.LINE_AA); any(0 <= t - x < .1 for x in blows) and cv2.circle(im, (res[0] - 22, 20), 7, (60, 120, 255), -1, cv2.LINE_AA); ff.stdin.write(im.tobytes())
    ff.stdin.close(); ff.wait()
def strip(kind, a, b_, out, on=None, n=12, res=(260, 230)):
    # A joining movement frame by frame, from just before the hand-over to just after the next blow lands.
    import cv2; from forge import view
    m, R, links, b = ready(kind, {(a, b_.rstrip('+'))}); parts, blows = played(m, R, links, [a, b_], [on]); t0 = parts[0][2] - parts[0][1]; st = m.STAGE; ims = [cv2.putText(np.ascontiguousarray(view(b, st['eye'], st['at'], st['wide'] * 1.1, res=res, pose=R.world(*look(parts, t))), np.uint8).copy(), f'{look(parts, t)[0]} {t:.2f}', (5, 14), 0, .38, (235, 235, 235), 1, cv2.LINE_AA) for t in np.linspace(max(0, t0 - .12), blows[-1] + .12, n)]; w = (n + 1) // 2; cv2.imwrite(out, np.concatenate([np.concatenate(ims[i:i + w], 1) for i in range(0, n, w)]))
if __name__ == '__main__':
    if sys.argv[1] == 'film': film(sys.argv[2], sys.argv[4:], sys.argv[3])
    elif sys.argv[1] == 'strip': strip(sys.argv[2], *sys.argv[4].split(',')[:2], sys.argv[3], *(sys.argv[5:6]))
    elif sys.argv[1] == 'cathedral': cathedral()
    else: [make(k) for k in sys.argv[1:]]
