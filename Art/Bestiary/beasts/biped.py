# How things on two legs move: one set of footwork, balance and blows, worn differently by the goblin, the dead and the knight.
import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'forge'))
from anim import *
lerp_ = lambda a, b, t: a + (b - a) * t
class Steady(Rig):
    # The rig of a thing on two legs. Two things a limb solved frame by frame gets wrong are put right here: when the whole body turns past half
    # a circle its knees and elbows no longer swing over to the other side, and an elbow or a knee never leaps round between two frames.
    def solve(s, n, l, c, R, T, A):
        # '<limb>.side': where the elbow is to stand, seen from the breast.
        s.solve_(n, l, c, R, T, A); w = c.get(n + '.side')
        if w is None: return
        a = unit(T[l.c[2]] - A); e = T[l.c[1]] - A; w = R['Chest'] @ np.asarray(w, float); c = {**c, n + '.pole': np.ravel(c.get(n + '.pole', 0.))[:1] + degrees(atan2(np.cross(e, w) @ a, e @ w - (e @ a) * (w @ a)))}; s.solve_(n, l, c, R, T, A)
    def solve_(s, n, l, c, R, T, A):
        y = float(np.ravel(c.get(s.root, (0, 0, 0)))[1]); a = (y + 180) % 360 - 180; spin = y - (a if abs(a) <= 90 else copysign(180, a) - a)
        if abs(spin) < 1e-6: return Rig.solve(s, n, l, c, R, T, A)
        Z = rz(radians(spin)).T; c2 = dict(c); R2, T2 = {k: Z @ x for k, x in R.items()}, {k: Z @ x for k, x in T.items()}
        if n + '.pull' in c: c2[n + '.pull'] = Z @ np.asarray(c[n + '.pull'], float)
        if not l.space: g0 = s.B[l.c[-1]][0] if l.grip is None else np.asarray(l.grip, float); c2[n] = Z @ (g0 + np.asarray(c.get(n, (0, 0, 0)), float)[:3]) - g0; t = np.array(c.get(n + '.turn', (0, 0, 0)), float); t[1] -= spin; c2[n + '.turn'] = t
        Rig.solve(s, n, l, c2, R2, T2, Z @ A)
        for b in l.c: R[b], T[b] = Z.T @ R2[b], Z.T @ T2[b]
        T[n + '.wants'] = Z.T @ T2[n + '.wants']
    trunk = None; near, over = -.12, .70
    def clip(s, name, length, keys=None, layer=None, loop=False, **k):
        # trunk: rows of (height, half width, front, back) in the breast's own resting frame. With it no arm goes through the breast.
        if s.trunk is not None and name not in s.lying:
            if s.limbs['HandL'].lock is not None and keys and 'HandR' in keys: keys = {**keys, 'HandR': {t: (p[0], min(p[1], s.near) if p[2] < s.over else p[1], p[2]) for t, p in keys['HandR'].items()}}          # with both hands on it the weapon is not drawn back past the breast
            s.calm(name, length, keys, layer, loop, **k); more = s.clear(name, length, loop)
            if more is not None:
                go, want = more; lay = lambda x, l=None: layers(l, x) if l else x; at = lambda D: (lambda u: {q: x[int(round((u if loop else u / length) * (len(x) - 1)))] for q, x in D.items()})
                Rig.clip(s, name, length, keys, lay(at({**go, **{q + '.side': x for q, x in want.items()}, **{q: x for q, x in s.eased.items() if q[:-5] not in want}}), layer), loop, **k)
            return s
        return s.calm(name, length, keys, layer, loop, **k)
    lying = ('Death', 'Dead')
    def side(s, q, clip):
        # The line from shoulder to wrist, frame by frame, and to which side of it the elbow stands; both in the breast's frame.
        _, Rs, Ts, _ = clip; i = s.names.index('Chest'); A, E, H = (np.einsum('nji,nj->ni', Rs[:, i], Ts[:, s.names.index(x)] - Ts[:, i]) + s.B['Chest'][0] for x in s.limbs[q].c[:3]); a = H - A; a /= np.linalg.norm(a, axis=1, keepdims=True); e = E - A; e -= a * (e * a).sum(1, keepdims=True); return a, e / np.maximum(np.linalg.norm(e, axis=1, keepdims=True), 1e-6)
    def inside(s, p):
        t = np.asarray(s.trunk, float); a, f, b = (np.interp(p[..., 2], t[:, 0], t[:, i]) for i in (1, 2, 3)); h = np.maximum((b - f) / 2, .01); r = np.sqrt((p[..., 0] / a) ** 2 + ((p[..., 1] - (f + b) / 2) / h) ** 2 + 1e-9); out = np.maximum(t[0, 0] - p[..., 2], 0) + np.maximum(p[..., 2] - t[-1, 0], 0); return (1 - r) * np.minimum(a, h) - out
    def clear(s, name, length, loop, thick=.040, tight=.972):
        # Finds, for the whole clip at once, how far each hand must stand off and how far each elbow must swing out for the arms to pass round the
        # trunk instead of through it, moving as little as it can and never suddenly. A blow's own moment is held to more strictly than the rest.
        from scipy.optimize import minimize
        clip = s.clips[name]; _, Rs, Ts, _ = clip; n = len(Ts); i = s.names.index('Chest'); loc = lambda x: np.einsum('nji,nj->ni', Rs[:, i], Ts[:, s.names.index(x)] - Ts[:, i]) + s.B['Chest'][0]; arms = [q for q in ('HandR', 'HandL') if q in s.limbs]; D = {}
        for q in arms: A, H = loc(s.limbs[q].c[0]), loc(s.limbs[q].c[2]); J = [s.B[x][0] for x in s.limbs[q].c]; D[q] = (A, H, np.linalg.norm(J[1] - J[0]), np.linalg.norm(J[2] - J[1]), *s.side(q, clip))
        def points(q, pull, phi):
            A, H, a, b, _, e = D[q]; H = H + pull; d = H - A; L = np.linalg.norm(d, axis=1); m = np.minimum(L, (a + b) * .9985); ax = d / L[:, None]; e = e - ax * (e * ax).sum(1, keepdims=True); e /= np.maximum(np.linalg.norm(e, axis=1, keepdims=True), 1e-6); y = np.cross(ax, e); x = (a * a - b * b + m * m) / (2 * m); h = np.sqrt(np.maximum(a * a - x * x, 0)); w = e * np.cos(phi)[:, None] + y * np.sin(phi)[:, None]; K = A + ax * x[:, None] + w * h[:, None]; return A, K, A + ax * m[:, None], L - tight * (a + b), w
        def deep(q, pull, phi): A, K, H, over, w = points(q, pull, phi); P = np.stack([lerp_(A, K, t) for t in (.55, .8)] + [K] + [lerp_(K, H, t) for t in (.25, .5, .75, 1.)]); return s.inside(P) + np.array([.6, .9, 1.1, 1., 1., .9, .7])[:, None] * thick, over, K[:, 2] - np.maximum(A[:, 2], H[:, 2]), w
        two = s.limbs['HandL'].lock is not None; groups = [arms] if two else [[q] for q in arms]; go, want = {}, {}; hit = np.ones(n)
        if name in s.blows: a, q = s.blows[name]; t = np.linspace(0, length, n); hit += 8 * ((t > a - .03) & (t < a + q + .03))
        if not loop: hit[[0, -1]] = 4000; hit[[1, -2]] = 300
        for g in groups:
            if max(np.maximum(deep(q, 0, np.zeros(n))[0], 0).max() for q in g) < thick * .9: continue
            def frames(X):
                c = 1.2 * hit * (X[:, :3] ** 2).sum(1); w = []
                for j, q in enumerate(g): d, over, up, side = deep(q, X[:, :3], X[:, 3 + j]); c = c + 60 * (np.maximum(d, 0) ** 2).sum(0) + 90 * np.maximum(over, 0) ** 2 + 8 * np.maximum(up - .02, 0) ** 2 + (.0015 + (hit > 200) * .5) * X[:, 3 + j] ** 2; w.append(side)
                return c, np.stack(w, 1)
            k = 3 + len(g); W = np.array([14.] * 3 + [.01] * len(g)); S = .35; W2 = W * 5
            def cost(z):
                X = z.reshape(n, k); f, w = frames(X); G = np.zeros_like(X); dw = np.diff(w, axis=0); gw = np.zeros_like(w); gw[1:] += 2 * S * dw; gw[:-1] -= 2 * S * dw          # (S: an elbow does not leap from one side to the other)
                if loop: d = w[0] - w[-1]; gw[0] += 2 * S * d; gw[-1] -= 2 * S * d
                for j in range(k): Y = X.copy(); Y[:, j] += 1e-4; f1, w1 = frames(Y); G[:, j] = (f1 - f) / 1e-4 + (gw * (w1 - w)).sum((1, 2)) / 1e-4
                d = np.diff(X, axis=0); v = f.sum() + S * (dw ** 2).sum() + (S * ((w[0] - w[-1]) ** 2).sum() if loop else 0) + (W * d ** 2).sum(); G[1:] += 2 * W * d; G[:-1] -= 2 * W * d; dd = np.diff(X, 2, axis=0); v += (W2 * dd ** 2).sum(); G[2:] += 2 * W2 * dd; G[1:-1] -= 4 * W2 * dd; G[:-2] += 2 * W2 * dd
                if loop: d = X[0] - X[-1]; v += 50 * (W * d ** 2).sum(); G[0] += 100 * W * d; G[-1] -= 100 * W * d
                return v, G.ravel()
            best = None
            for f0 in ((0,), (-1.2,), (1.2,)) if not two else ((0, 0), (0, -1.2), (0, 1.2), (0, .8, -.22)): x0 = np.zeros((n, k)); x0[:, 3:] = f0[:len(g)]; x0[:, 1] = f0[len(g)] if len(f0) > len(g) else 0; r = minimize(cost, x0.ravel(), jac=True, method='L-BFGS-B', options=dict(maxiter=160)); best = r if best is None or r.fun < best.fun else best
            X = best.x.reshape(n, k)
            for q in g[:1]: go[q] = X[:, :3]
            for j, q in enumerate(g): want[q] = deep(q, X[:, :3], X[:, 3 + j])[3]
        return (go, want) if go else None
    blows = {}
    def calm(s, name, length, keys=None, layer=None, loop=False, **k):
        Rig.clip(s, name, length, keys, layer, loop, **k); L, Rs, Ts, _ = s.clips[name]; n = len(Ts); add = {}
        for q, l in s.limbs.items():
            a, b, c = (Ts[:, s.names.index(x)] for x in l.c[:3]); ax = c - a; ax /= np.maximum(np.linalg.norm(ax, axis=1, keepdims=True), 1e-9); e = b - a; e = e - ax * (e * ax).sum(1, keepdims=True); h = np.linalg.norm(e, axis=1); e /= np.maximum(h, 1e-9)[:, None]; d = np.zeros(n)
            for i in range(1, n): was = between(ax[i - 1], ax[i]) @ e[i - 1]; d[i] = degrees(atan2(np.cross(was, e[i]) @ ax[i], was @ e[i]))
            if np.abs(d).max() < 24: continue
            go = np.cumsum(d); w = np.where(h > .012, 1., .15); sm = go.copy()          # (a limb held straight has no side to its joint)
            for sig in (1.4, 2.2, 3.2, 4.5):
                pad = (lambda x: np.pad(x, 12, mode='wrap' if abs(go[-1]) < 20 else 'edge')) if loop else (lambda x: np.pad(x, 12, mode='edge')); sm = (gaussian_filter1d(pad(go * w), sig) / gaussian_filter1d(pad(w), sig))[12:-12]
                if np.abs(np.diff(sm)).max() < 26: break
            t = np.linspace(0, 1, n); edge = np.ones(n) if loop else np.clip(np.minimum(t, 1 - t) * (n - 1) / 3, 0, 1); add[q + '.pole'] = (sm - go) * edge
        s.eased = add
        if add:
            def more(u): i = int(round((u if loop else u / length) * (n - 1))); return {q: x[i] for q, x in add.items()}
            Rig.clip(s, name, length, keys, layers(layer, more) if layer else more, loop, **k)
        return s
class Biped:
    # arms, legs: their own scale against the goblin's, where the build is not a goblin's.
    # dip: how far the weapon tips down at the end of an overhead. dead: what is different about how it lies.
    # k: size against the goblin. crouch: how far it sinks into its stance. stoop: how it hangs forward. loose: how much it sways. shield: the left arm carries one.
    def __init__(s, B, strikes, speed, k=1., crouch=.05, stoop=0., loose=1., shield=False, springs=(), grips=None, guard=None, idle=None, heavy=1., step=.10, wide=.02, dip=-4., dead=None, arms=None, legs=None, lock=None, reach=1., floor=.085, haft=None, paces=None, trunk=None):
        # paces: how fast it walks and runs (m/s), where that is not to follow from speed.
        # trunk: how wide and deep the breast is at each height, so that the arms go round it (see Steady).
        # haft: hand -> (a place on what it holds, its direction).
        # lock: the left hand on the right's weapon. reach: how wide the horizontal blows are drawn.
        s.reach = reach; s.paces = paces
        s.dip, s.dead = dip, dead
        s.B, s.S, s.k, s.loose, s.shield, s.heavy, s.speed = B, strikes, k, loose, shield, heavy, speed; limbs = {}
        for q in 'LR': limbs['Hand' + q] = Limb('Arm' + q, 'Elbow' + q, 'Palm' + q, space='Chest', floor=floor * k, lock=lock if q == 'L' else None, haft=(haft or {}).get(q)); limbs['Foot' + q] = Limb('Thigh' + q, 'Shin' + q, 'Foot' + q, grip=(B['Toe' + q][0][0], B['Toe' + q][0][1], 0), toe='Toe' + q)
        o = lambda *a: tuple(V(*a) * k); s.o = o
        s.st = {'Body': o(0, 0, -crouch), 'Hip': (4 + stoop * .4, -12, 0), 'Chest': (6 + stoop * .6, -6, 0), 'Neck': (0, 8, 0), 'Head': (-8 - stoop, 10, 0), 'Jaw': (4, 0, 0), 'HandR': o(.045, -.10, .17), 'HandR.turn': (-14, 8, 0), 'HandL': o(-.03, -.11, .16), 'HandL.turn': (-30, 0, 0), 'FootL': o(wide, -step, 0), 'FootR': o(-wide, step * .9, 0), 'FootR.turn': (0, -24, 0), 'FootL.turn': (0, 6, 0)}
        s.st.update(guard or {}); s.rest = {'Body': o(0, 0, -crouch * .25), 'Hip': (0, 0, 0), 'Chest': (2 + stoop * .5, 0, 0), 'Neck': (0, 0, 0), 'Head': (-2 - stoop * .5, 0, 0), 'Jaw': (2, 0, 0), 'HandR': (0, 0, 0), 'HandR.turn': (22, 0, 0), 'HandL': (0, 0, 0), 'HandL.turn': (0, 0, 0), 'FootL': (0, 0, 0), 'FootR': (0, 0, 0), 'FootR.turn': (0, -8, 0), 'FootL.turn': (0, 8, 0)}; s.rest.update(idle or {}); s.R = Steady(B, limbs, springs, 'Hip', s.st, {'HandL': (arms or k) / k, 'HandR': (arms or k) / k, 'Body': (legs or k) / k, 'FootL': (legs or k) / k, 'FootR': (legs or k) / k}); s.R.trunk = trunk; s.R.blows = {n: (d['time'][0], d['time'][1]) for n, d in strikes.items()}; s.C = s.R.clip
    def breath(s, n=1, a=1.):
        k, l = s.k, s.loose * a; return lambda u: {'Body': (0, 0, -.004 * k * l * (1 - cos(2 * pi * n * u))), 'Chest': (1.6 * l * wave(u, n), 0, 0), 'Head': (-1.2 * l * wave(u, n, .1), 0, 0), 'HandR': (0, 0, .005 * k * l * wave(u, n, .08)), 'HandL': (0, 0, .005 * k * l * wave(u, n, .08))}
    def common(s):
        C, o, k, l, h = s.C, s.o, s.k, s.loose, s.heavy; r, st = s.rest, s.st; P = lambda b, d: tuple(np.asarray(b, float) + np.asarray(d, float))
        C('Idle', 3.6, {'Body': {0: r['Body'], .9: P(r['Body'], o(.018, 0, -.006)), 2.6: P(r['Body'], o(-.018, .004, -.008))}, 'Hip': {.9: (0, 0, -2 * l), 2.6: (0, 0, 2 * l)}, 'Chest': {.9: P(r['Chest'], (0, 4 * l, 2 * l)), 2.6: P(r['Chest'], (1, -5 * l, -2 * l))}, 'Neck': {.7: (0, 9, 0), 1.6: (2, 12, 2), 2.4: (0, -10, 0), 3.1: (0, -6, 0)}, 'Head': {.6: P(r['Head'], (4, 12, 4 * l)), 1.5: P(r['Head'], (-3, 16, -4 * l)), 2.3: P(r['Head'], (5, -16, -5 * l)), 3.: P(r['Head'], (0, -8, 3 * l))}, 'HandR.turn': {0: r['HandR.turn'], 1.8: P(r['HandR.turn'], (6, 4, 0))}, 'EarL': {1.2: (0, 0, 0), 1.3: (0, 0, 16), 1.5: (0, 0, 0)}, 'EarR': {2.6: (0, 0, 0), 2.7: (0, 0, -18), 2.9: (0, 0, 0)}}, s.breath(2), loop=True, base=r)
        C('Alert', 1.1, {'Body': {.14: o(0, .01, .008), .5: o(0, .02, -.02)}, 'Chest': {.14: (-8, 0, 0), .5: (-2, 10, 0)}, 'Neck': {.13: (-8, 0, 0), .5: (-4, 16, 0)}, 'Head': {.12: (-8, 0, 0), .36: (-6, 24, 8), .66: (-6, -18, -6)}, 'Jaw': {.12: (16, 0, 0), .7: (8, 0, 0)}, 'EarL': {.1: (0, 14, 22), .8: (0, 8, 12)}, 'EarR': {.1: (0, -14, -22), .8: (0, -8, -12)}, 'HandR': {.3: o(.01, -.10, .12), .7: o(.04, -.12, .2)}, 'HandL': {.3: o(-.02, -.12, .22), .7: o(-.03, -.12, .18)}, 'FootL': {.45: (0, 0, 0), .60: o(.01, -.06, .035), .74: st['FootL']}, 'FootR': {.70: (0, 0, 0), .82: o(-.01, .05, .03), .96: st['FootR']}, 'FootR.turn': {.7: r['FootR.turn'], .9: st['FootR.turn']}}, start=r, base=st)
        C('Guard', 1.4, {'Body': {0: st['Body'], .45: P(st['Body'], o(.016, -.004, -.012)), 1.0: P(st['Body'], o(-.014, .006, -.004))}, 'Hip': {.45: P(st['Hip'], (0, 3, -2 * l)), 1.: P(st['Hip'], (0, -3, 2 * l))}, 'HandR': {.4: P(st['HandR'], o(.012, -.012, .02)), 1.: P(st['HandR'], o(-.01, .006, -.01))}, 'HandR.turn': {.4: P(st['HandR.turn'], (-6 * l, 5 * l, 0)), 1.: P(st['HandR.turn'], (5 * l, -5 * l, 0))}, 'HandL': {.5: P(st['HandL'], o(-.01, .01, .012)), 1.: P(st['HandL'], o(.008, -.012, -.008))}, 'Head': {.5: P(st['Head'], (2, -3, 4 * l)), 1.: P(st['Head'], (0, 3, -4 * l))}}, s.breath(2), loop=True)
        def shuffle(sg):
            def f(u):
                c = {}
                for n, ph in (('FootL', 0), ('FootR', .5)): x = (u - ph) % 1; q = min(1, x / .42); up = sin(pi * q) if x < .42 else 0; w = -cos(pi * q) if x < .42 else 1 - 2 * (x - .42) / .58; c[n] = V(sg * w * .02, w * (.05 if (n[-1] == 'L') == (sg < 0) else -.05), .04 * up) * k; c[n + '.turn'] = V(14 * up, sg * 14 * w, 0)
                c['Hip'] = V(0, 6 * sg, 2 * wave(u)); c['Chest'] = V(0, 9 * sg, 0); c['Head'] = V(0, 12 * sg, 0); c['Body'] = V(.012 * k * wave(u, 1, .1), 0, -.008 * k * (1 + wave(u, 2))); return c
            return f
        C('TurnLeft', .55, None, shuffle(1), loop=True); C('TurnRight', .55, None, shuffle(-1), loop=True)
        leg = float(np.linalg.norm(s.B['ThighL'][0] - s.B['ShinL'][0]) + np.linalg.norm(s.B['ShinL'][0] - s.B['FootL'][0]))
        wv, rv = s.paces or (s.speed / 2.75, s.speed / 1.25); wt = max(.62, 1.15 * leg / wv * (1.1 if h > 1 else 1)); wt = min(wt, 1.2); rt = max(.40, min(.80, 2.5 * leg / rv)); s.periods = (wt, rt); z = {q: (0, 0, 0) for q in ('FootL', 'FootR', 'FootR.turn', 'FootL.turn')}
        def swing_arms(a, tw, p):
            return lambda u: {'Hip': (0, -tw * wave(u, 1, p), 3.5 * l * wave(u, 1, .25 + p)), 'Chest': (0, tw * 1.9 * wave(u, 1, p), -3 * l * wave(u, 1, .25 + p)), 'Neck': (0, -tw * .5 * wave(u, 1, p), 0), 'Head': (1.5 * wave(u, 2, .1), -tw * .4 * wave(u, 1, p), 1.5 * l * wave(u, 1)), 'HandL': (0, a * k * wave(u, 1, p), a * .35 * k * abs(wave(u, 1, p))), 'HandR': (0, -a * .7 * k * wave(u, 1, p), a * .25 * k * abs(wave(u, 1, p))), 'HandR.turn': (8 * wave(u, 1, p), 0, 0)}
        gw = s.R.gait(dict(FootL=0., FootR=.5), wv, wt, .60, .055 * (legs_ := s.R.gain['Body'] * k), 34); gr = s.R.gait(dict(FootL=0., FootR=.5), rv, rt, .34, .12 * legs_, 62)
        C('Walk', wt, None, layers(gw, swing_arms(.075, 5, .30), lambda u: {'Body': (.018 * k * wave(u, 1, .05), 0, (.013 * h) * k * wave(u, 2, .20))}), loop=True, base={**z, 'Hip': (st['Hip'][0], 0, 0), 'Chest': (st['Chest'][0] + 2, 0, 0), 'Neck': (0, 0, 0), 'Head': (st['Head'][0], 0, 0)})
        C('Run', rt, None, layers(gr, swing_arms(.16, 8, .26), lambda u: {'Body': (.010 * k * wave(u, 1, .05), 0, .030 * k * wave(u, 2, .34) + .012 * k)}), loop=True, base={**z, 'Hip': (st['Hip'][0] + 9, 0, 0), 'Chest': (st['Chest'][0] + 12, 0, 0), 'Neck': (-6, 0, 0), 'Head': (st['Head'][0] - 14, 0, 0), 'HandR': P(st['HandR'], o(0, .05, .02)), 'HandL': P(st['HandL'], o(0, .03, .06)), 'Jaw': (12, 0, 0)})
        C('Start', .31, {'Body': {.10: P(st['Body'], o(0, .03, -.045)), .22: P(st['Body'], o(0, -.05, -.01))}, 'Chest': {.1: P(st['Chest'], (12, 0, 0))}, 'FootR': {.1: st['FootR'], .22: o(-.01, -.06, .07)}, 'FootR.turn': {.2: (36, -8, 0)}})
        C('Stop', .42, {'Body': {0: P(st['Body'], o(0, -.02, .02)), .13: P(st['Body'], o(0, .045, -.05)), .27: P(st['Body'], o(0, -.01, -.01))}, 'Hip': {.12: (-7, -12, 0)}, 'Chest': {.12: (-4, -6, 0), .25: P(st['Chest'], (9, 0, 0))}, 'Head': {.12: (8, 10, 0)}, 'FootL': {0: o(.02, -.13, .03), .1: o(.02, -.17, 0), .26: o(.02, -.17, 0), .36: o(.02, -.13, .02)}, 'FootR': {.12: st['FootR'], .22: o(-.02, .05, .03), .32: st['FootR']}})
        C('Flinch', .38, {'Body': {.07: P(st['Body'], o(.01, .05, -.01))}, 'Chest': {.06: (-10, 12, 8), .2: P(st['Chest'], (6, 0, 0))}, 'Neck': {.06: (-10, 14, 0)}, 'Head': {.06: (-14, 26, 16), .2: P(st['Head'], (8, -6, -6))}, 'Jaw': {.05: (22, 0, 0), .22: (6, 0, 0)}, 'HandL': {.08: P(st['HandL'], o(0, .06, .10))}, 'HandR': {.08: P(st['HandR'], o(-.05, .08, .03))}, 'EarL': {.06: (0, 0, -25)}, 'EarR': {.06: (0, 0, 25)}})
        C('HeavyHit', .67, {'Body': {.10: P(st['Body'], o(.03, .14, -.03)), .28: P(st['Body'], o(.02, .20, -.09)), .5: P(st['Body'], o(0, .08, -.03))}, 'Hip': {.1: (-8, 6, 4), .3: (12, -4, 0)}, 'Chest': {.09: (-22, 22, 14), .28: (24, 0, -4)}, 'Neck': {.08: (-14, 16, 0), .26: (16, 0, 0)}, 'Head': {.08: (-20, 26, 20), .28: (14, -8, -10)}, 'Jaw': {.07: (28, 0, 0), .4: (8, 0, 0)}, 'HandR': {.1: o(-.10, .06, .22), .3: o(-.02, .0, .06)}, 'HandR.turn': {.12: (-50, -30, 0), .32: (20, 0, 0)}, 'HandL': {.1: o(.12, .02, .28), .3: o(-.05, -.10, .10)}, 'FootR': {.08: st['FootR'], .16: o(-.03, .20, .05), .26: o(-.04, .27, 0), .5: o(-.03, .20, .03)}, 'FootL': {.22: st['FootL'], .32: o(.02, .0, .04), .42: o(.02, .03, 0), .56: o(.02, -.04, .025)}})
        C('Parried', .45, {'Body': {.09: P(st['Body'], o(0, .09, .01)), .26: P(st['Body'], o(0, .10, -.04))}, 'Hip': {.09: (-6, -26, 0)}, 'Chest': {.09: (-14, -34, -8), .26: (4, -14, 0)}, 'Head': {.09: (-10, 24, -10)}, 'HandR': {.08: o(-.16, .14, .52), .24: o(-.12, .10, .30)}, 'HandR.turn': {.08: (-84, -46, 0), .26: (-34, -24, 0)}, 'HandL': {.1: o(.10, -.02, .30)}, 'FootR': {.05: st['FootR'], .14: o(-.03, .16, .05), .23: o(-.04, .21, 0), .36: o(-.03, .14, .03)}})
        sn = {'Body': o(0, .02, -.115), 'Hip': (12, 0, 0), 'Chest': (24, 0, 0), 'Neck': (14, 0, 0), 'Head': (12, 0, 0), 'Jaw': (16, 0, 0), 'HandR': o(.03, -.05, -.01), 'HandR.turn': (44, 0, 0), 'HandL': o(-.10, -.16, .02), 'HandL.turn': (0, 0, 0), 'FootL': o(.03, -.10, 0), 'FootR': o(-.03, .08, 0), 'FootR.turn': (0, -20, 0), 'FootL.turn': (0, 10, 0)}
        C('Stunned', 1.5, {'Body': {.5: o(.028, .02, -.125), 1.05: o(-.028, .02, -.12)}, 'Hip': {.5: (12, 0, 5), 1.05: (12, 0, -5)}, 'Chest': {.55: (26, 6, 4), 1.1: (24, -6, -4)}, 'Head': {.45: (14, 14, 14), 1.: (12, -14, -14)}, 'Neck': {.5: (15, 6, 0), 1.05: (13, -6, 0)}}, s.breath(2, 2.), loop=True, base=sn)
        C('Recover', .58, {'Head': {.16: (6, 26, 18), .27: (2, -24, -16), .38: (-8, 14, 8)}, 'Chest': {.3: (10, 0, 0)}, 'Body': {.3: o(0, 0, -.05)}}, start=sn)
        # Dying: the knees go, it pitches onto its left side and front, the weapon arm flung out.
        dd = {'Body': o(.05, -.14, -.335), 'Hip': (74, 6, 14), 'Chest': (4, 8, 8), 'Neck': (-8, 14, 4), 'Head': (-14, 40, 10), 'Jaw': (16, 0, 0), 'HandR': o(-.17, -.0, .34), 'HandR.turn': (-46, 30, 0), 'HandL': o(.16, .06, .30), 'HandL.turn': (-60, 0, 0), 'FootL': o(.02, .42, .05), 'FootR': o(-.06, .56, .04), 'FootL.turn': (88, 10, 0), 'FootR.turn': (92, -24, 0)}; dd.update(getattr(s, 'dead', None) or {})
        z = {q: {(.80 if q in ('Body', 'Hip', 'Chest', 'FootL', 'FootR') else .92): v, 1.3: v} for q, v in dd.items()}
        z['Body'].update({.12: P(st['Body'], o(.01, .06, .0)), .36: o(.01, -.02, -.20), .56: o(.02, -.08, -.255)}); z['Hip'].update({.12: (-6, 0, 4), .36: (8, 0, 0), .58: (30, 4, 6)}); z['Chest'].update({.11: (-18, 14, 10), .38: (16, 0, 0), .60: (14, 4, 6)}); z['Head'].update({.1: (-20, 20, 16), .4: (20, 0, 0), .66: (4, 16, 8)}); z['Jaw'].update({.1: (26, 0, 0)}); z['HandR'].update({.14: o(-.12, .06, .22), .4: o(-.06, -.02, .06), .68: o(-.12, -.16, .22)}); z['HandL'].update({.14: o(.10, 0, .22), .5: o(0, -.12, .16)}); z['FootL'].update({.2: st['FootL'], .4: o(.02, .02, .02), .6: o(.02, .22, .05)}); z['FootR'].update({.2: st['FootR'], .4: o(-.03, .16, .02), .6: o(-.04, .36, .04)}); z['FootL.turn'].update({.2: (0, 6, 0), .42: (50, 6, 0), .6: (80, 8, 0)}); z['FootR.turn'].update({.2: (0, -24, 0), .42: (55, -20, 0), .6: (82, -24, 0)}); C('Death', 1.3, z, end=dd); C('Dead', .1, None, start=dd, end=dd, swing=0); return s
    # ---- Blows. Each takes its name; the timing is the strike's own. -----------------------------------------------------------------
    def T(s, n): a, q, r = s.S[n]['time']; return a, q, a + q, a + q + r
    def stepin(s, a, far=.10, foot='L', back=None):
        # A step into the blow, and back out of it.
        sg = 1 if foot == 'L' else -1; b = V(*s.st['Foot' + foot]); f = b + V(0, -far, 0) * s.k; return {'Foot' + foot: {a - .16: tuple(b), a - .07: tuple((b + f) / 2 + V(0, 0, .05) * s.k), a + .01: tuple(f), (back or a + .35): tuple(f), (back or a + .35) + .13: tuple((b + f) / 2 + V(0, 0, .03) * s.k)}}
    def swing(s, n='Swing', big=1., low=0., step=.12):
        a, q, e, L = s.T(n); o = s.o; w = a * .62; st = s.st; g = -.30 * low
        s.C(n, L, {'Body': {w: tuple(V(*st['Body']) + V(-.02, .035, -.02 - .10 * low) * s.k), a + q * .45: tuple(V(*st['Body']) + V(.01, -.075, -.03 - .14 * low) * s.k), e + .06: tuple(V(*st['Body']) + V(.015, -.08, -.045 - .12 * low) * s.k)}, 'Hip': {w: (2, -30 * big, 0), a + q * .5: (6 + 8 * low, 12, 0), e + .05: (7, 20 * big, 0)}, 'Chest': {w: (2, -38 * big, -4), a + q * .45: (12 + 12 * low, 8, 2), e + .05: (12, 34 * big, 4)}, 'Neck': {w: (0, 26, 0), e: (0, -14, 0)}, 'Head': {w: (-6, 34, 0), a + q * .5: (-10 - 8 * low, -4, 0), e + .05: (-8, -28, 0)}, 'Jaw': {w: (10, 0, 0), a + .02: (24, 0, 0), e + .1: (6, 0, 0)}, 'HandR': {w: o(-.11, .19, .42 + g), a * .86: o(-.14, .06, .43 + g), a + q * .35: o(-.02, -.30, .32 + g * 1.2), a + q * .72: o(.22, -.31, .30 + g * 1.2), e + .05: o(.40, -.16, .30 + g * .6), e + .16: o(.38, -.12, .28 + g * .3)}, 'HandR.turn': {w: (-46, -76, 0), a * .86: (-20, -92, 0), a + q * .35: (26, -28, 0), a + q * .72: (28, 34, 0), e + .05: (22, 86, 0), e + .16: (14, 90, 0)}, 'HandL': {w: o(.02, -.16, .30), a + q * .5: o(.10, .0, .24), e + .06: o(.12, .12, .20)}, **s.stepin(a, step, 'L', max(e + .08, L - .30))}); return s
    def reverse(s, n='Reverse', big=1., step=.10, low=0.):
        a, q, e, L = s.T(n); o = s.o; w = a * .60; st = s.st
        s.C(n, L, {'Body': {w: tuple(V(*st['Body']) + V(.02, .03, -.02) * s.k), a + q * .5: tuple(V(*st['Body']) + V(-.01, -.07, -.03) * s.k), e + .06: tuple(V(*st['Body']) + V(-.02, -.07, -.03) * s.k)}, 'Hip': {w: (4, 18 * big, 0), a + q * .5: (6, -14, 0), e + .05: (5, -30 * big, 0)}, 'Chest': {w: (10, 34 * big, 4), a + q * .45: (10, -4, 0), e + .05: (4, -34 * big, -5)}, 'Neck': {w: (0, -14, 0), e: (0, 18, 0)}, 'Head': {w: (-8, -30, 0), a + q * .5: (-8, 8, 0), e + .05: (-6, 32, 0)}, 'Jaw': {a: (20, 0, 0), e + .1: (6, 0, 0)}, 'HandR': {w: o(.42, -.10, .40), a * .88: o(.38, -.20, .40), a + q * .35: o(.20, -.33, .33), a + q * .72: o(-.02, -.32, .32), e + .05: o(-.17, -.06, .36), e + .15: o(-.17, -.0, .34)}, 'HandR.turn': {w: (-26, 104, 0), a * .88: (0, 92, 0), a + q * .35: (26, 34, 0), a + q * .72: (26, -30, 0), e + .05: (16, -84, 0), e + .15: (4, -88, 0)}, 'HandL': {w: o(-.10, -.06, .26), a + q * .5: o(.06, .02, .22), e + .06: o(.12, .08, .22)}, **s.stepin(a, step, 'R', max(e + .08, L - .28))}); return s
    def overhead(s, n='Overhead', big=1., both=False, step=.14):
        a, q, e, L = s.T(n); o = s.o; w = a * .70; st = s.st; bh = {} if not both else {'HandL': {w * .6: o(-.20, -.10, .60), w: o(-.24, .04, .74), a - .02: o(-.26, -.20, .66), a + q * .7: o(-.26, -.40, .14), e + .14: o(-.25, -.36, .06)}, 'HandL.turn': {w: (-150, 0, 0), a + q: (20, 0, 0)}}
        s.C(n, L, {'Body': {w * .4: tuple(V(*st['Body']) + V(0, .03, -.05) * s.k), w: tuple(V(*st['Body']) + V(0, .05, .035) * s.k), a - .03: tuple(V(*st['Body']) + V(0, -.02, .02) * s.k), a + q * .7: tuple(V(*st['Body']) + V(0, -.10, -.11) * s.k), e + .16: tuple(V(*st['Body']) + V(0, -.10, -.125) * s.k)}, 'Hip': {w: (-9 * big, -14, 0), a + q * .7: (22, -2, 0), e + .16: (24, 0, 0)}, 'Chest': {w: (-22 * big, -14, 0), a - .03: (-10, -8, 0), a + q * .7: (30, 4, 0), e + .16: (33, 6, 0)}, 'Neck': {w: (4, 8, 0), e: (-10, 0, 0)}, 'Head': {w: (10, 14, 0), a + q * .7: (-24, 0, 0), e + .16: (-26, 0, 0)}, 'Jaw': {w: (22, 0, 0), a: (30, 0, 0), e + .2: (8, 0, 0)}, 'HandR': {w * .5: o(.0, .0, .52), w: o(.13, .13, .74), a - .05: o(.15, -.02, .78), a + q * .3: o(.16, -.36, .52), a + q * .8: o(.16, -.40, .27), e + .16: o(.16, -.38, .23)}, 'HandR.turn': {w * .5: (-80, 0, 0), w: (-138, 4, 0), a - .05: (-118, 4, 0), a + q * .3: (-52, 2, 0), a + q * .8: (s.dip, 0, 0), e + .16: (s.dip + 4, 0, 0)}, 'HandL': {w: o(.02, -.24, .46), a + q: o(.10, .06, .20)}, **bh, **s.stepin(a, step, 'L', max(e + .20, L - .30))}); return s
    def thrust(s, n='Thrust', step=.20, high=0., far=.42, back=.20):
        a, q, e, L = s.T(n); o = s.o; w = a * .66; st = s.st
        s.C(n, L, {'Body': {w: tuple(V(*st['Body']) + V(0, .06, -.035) * s.k), a + q * .4: tuple(V(*st['Body']) + V(0, -.13, -.045) * s.k), e: tuple(V(*st['Body']) + V(0, -.13, -.045) * s.k)}, 'Hip': {w: (4, -32, 0), a + q * .4: (12, 16, 0), e: (12, 16, 0)}, 'Chest': {w: (6, -34, 0), a + q * .4: (14, 22, 0), e: (14, 20, 0)}, 'Neck': {w: (0, 24, 0), a + q * .4: (-4, -10, 0)}, 'Head': {w: (-8, 36, 0), a + q * .4: (-16, -24, 0), e: (-16, -24, 0)}, 'HandR': {w: o(-.02, back, .26 + high), a - .02: o(.02, min(.02, back - .04), .27 + high), a + q * .4: o(.14, -far, .28 + high), e: o(.14, .02 - far, .28 + high), e + .16: o(.08, -.14, .24)}, 'HandR.turn': {w: (22, 30, 0), a + q * .4: (26, -34, 0), e: (26, -34, 0)}, 'HandL': {w: o(-.02, -.24, .28), a + q * .4: o(.12, .12, .24), e: o(.12, .12, .24)}, 'Jaw': {a: (22, 0, 0), e + .1: (4, 0, 0)}, **s.stepin(a, step, 'L', max(e + .06, L - .28))}); return s
    def whirl(s, n='Whirl', side=1, low=0.):
        # All the way round on the front foot: for whoever is behind. The whole body turns once in the clip (it ends as it began).
        a, q, e, L = s.T(n); o = s.o; st = s.st; w = a * .55; b = V(*st['Body']); full = 360 * side; bl, br = V(*st['FootL']), V(*st['FootR']); rot = lambda p, d, base: tuple(rz(radians(d)) @ (V(*base) + p) - V(*base)); fl, fr = V(s.B['ToeL'][0][0], s.B['ToeL'][0][1], 0), V(s.B['ToeR'][0][0], s.B['ToeR'][0][1], 0); K = {}
        ts = [0, w, a + q * .10, a + q * .5, e, e + .12, L - .12, L]; ds = [0, -26 * side, 70 * side, 180 * side, 280 * side, 330 * side, 360 * side, 360 * side]; K['Hip'] = {t: (st['Hip'][0] + (6 if 0 < i < 6 else 0), st['Hip'][1] + d, 0) for i, (t, d) in enumerate(zip(ts, ds))}; m = 24; tt = np.linspace(w, L - .12, m); dd = np.interp(tt, ts, ds)
        for f, base, ph in (('FootL', fl, 0), ('FootR', fr, .5)):
            off = V(*st[f]); K[f] = {0: tuple(off)}; K[f + '.turn'] = {0: st[f + '.turn']}; last = 0.
            for j, (t, d) in enumerate(zip(tt, dd)):
                x = d * side / 120 + ph; g = x % 1; o0 = floor(x); at_ = lambda i: min(360., max(0., (i + .22 - ph) * 120)) * side; e_ = np.clip((g - .45) / .55, 0, 1); mv = lerp_(at_(o0), at_(o0 + 1), e_ * e_ * (3 - 2 * e_)); p = rz(radians(mv)) @ (base + off) - base; K[f][float(t)] = (p[0], p[1], .045 * s.k * sin(pi * max(0, (g - .45) / .55))); K[f + '.turn'][float(t)] = (12 * sin(pi * max(0, (g - .45) / .55)), st[f + '.turn'][1] + mv, 0)
            K[f][L] = tuple(off); K[f + '.turn'][L] = (0, st[f + '.turn'][1] + 360 * side, 0)
        end = {**st, 'Hip': K['Hip'][L], 'FootL.turn': K['FootL.turn'][L], 'FootR.turn': K['FootR.turn'][L]}
        s.C(n, L, {'Body': {w: tuple(b + V(0, .02, -.05) * s.k), a + q * .5: tuple(b + V(0, 0, -.045 - .05 * low) * s.k), e + .1: tuple(b + V(0, -.01, -.05) * s.k)}, 'Chest': {w: (12, -22 * side, 0), a: (10, 24 * side, 0), e: (12, 20 * side, 0)}, 'Head': {w: (-8, 30 * side, 0), a: (-8, 34 * side, 0), e: (-8, 14 * side, 0)}, 'HandR': {w: o(.30, -.12, .34) if side < 0 else o(-.10, .12, .34), a: o(-.06, -.22, .32), a + q * .5: o(-.09, -.24, .30), e: o(-.05, -.24, .30)}, 'HandR.turn': {w: (0, 70 if side < 0 else -70, 0), a: (26, -44 if side > 0 else -30, 0), e: (26, 10 if side > 0 else -80, 0)}, 'HandL': {a: o(.12, .0, .30), e: o(.12, .0, .30)}, 'Jaw': {a: (24, 0, 0), e: (12, 0, 0)}, **{k: v for k, v in K.items()}}, end=end); return s
    def leap(s, n='Leap', high=.30):
        a, q, e, L = s.T(n); o = s.o; st = s.st; b = V(*st['Body']); u = a - .16; ft = {}
        for f, g, d in (('FootL', 1, 0), ('FootR', -1, .03)): p = V(*st[f]); ft[f] = {u - .10: tuple(p), u + .02: tuple(p + V(0, .05, .01) * s.k), a - .02: tuple(p + V(0, .02 - .06 * g, high * .95) * s.k), e - .03 + d: tuple(V(g * .03, -.10 if g > 0 else .12, 0) * s.k), L - .28 + d * 3: tuple(V(g * .03, -.10 if g > 0 else .12, 0) * s.k), L - .14 + d * 2: tuple((V(g * .03, -.10 if g > 0 else .12, 0) * s.k + p) / 2 + V(0, 0, .03) * s.k)}; ft[f + '.turn'] = {u - .10: st[f + '.turn'], u + .02: (55, st[f + '.turn'][1], 0), a: (35, 0, 0), e - .03 + d: (0, st[f + '.turn'][1], 0)}
        s.C(n, L, {'Body': {u * .7: tuple(b + V(0, .05, -.10) * s.k), u - .04: tuple(b + V(0, .05, -.12) * s.k), u + .04: tuple(b + V(0, -.02, .06) * s.k), a - .03: tuple(b + V(0, -.05, high) * s.k), e: tuple(b + V(0, -.08, -.12) * s.k), e + .14: tuple(b + V(0, -.08, -.15) * s.k)}, 'Hip': {u * .8: (16, -14, 0), a - .05: (-10, -8, 0), e: (24, 0, 0)}, 'Chest': {u * .8: (18, -10, 0), a - .05: (-26, -6, 0), e: (34, 4, 0), e + .14: (36, 4, 0)}, 'Head': {u * .8: (-26, 12, 0), a - .05: (4, 6, 0), e: (-30, 0, 0)}, 'Jaw': {u: (10, 0, 0), a: (34, 0, 0), e + .2: (8, 0, 0)}, 'HandR': {u * .8: o(-.02, .12, .16), a - .10: o(.12, .10, .72), a - .01: o(.15, -.05, .78), a + q * .45: o(.16, -.38, .46), e: o(.16, -.40, .27), e + .14: o(.16, -.38, .23)}, 'HandR.turn': {u * .8: (10, -10, 0), a - .10: (-140, 0, 0), a - .01: (-118, 0, 0), a + q * .45: (-52, 0, 0), e: (s.dip, 0, 0), e + .14: (s.dip + 4, 0, 0)}, 'HandL': {u * .8: o(0, .10, .12), a - .05: o(-.02, -.20, .56), e: o(.08, .04, .18)}, **ft}); return s
    def kick(s, n='Kick', high=.30, foot='R', far=.56):
        a, q, e, L = s.T(n); o = s.o; st = s.st; b = V(*st['Body']); p = V(*st['Foot' + foot]); g = -1 if foot == 'R' else 1
        s.C(n, L, {'Body': {a * .6: tuple(b + V(-g * .035, .02, .0) * s.k), a + q * .5: tuple(b + V(-g * .03, -.05, .015) * s.k), e + .08: tuple(b + V(-g * .03, -.02, -.01) * s.k)}, 'Hip': {a * .6: (-4, -20, 0), a + q * .5: (-16, 16, 0), e + .08: (-6, 4, 0)}, 'Chest': {a * .6: (10, -6, 0), a + q * .5: (-10, -10, 0)}, 'Head': {a * .6: (-8, 18, 0), a + q * .5: (12, 0, 0)}, 'Foot' + foot: {a * .35: tuple(p), a * .7: tuple(p + V(0, .02, .14) * s.k), a + q * .5: tuple(p + V(-g * .06, -far, high) * s.k), e + .08: tuple(p + V(0, -.25, .16) * s.k), e + .24: tuple(p)}, 'Foot' + foot + '.turn': {a * .7: (50, 0, 0), a + q * .5: (-46, 0, 0), e + .08: (10, 0, 0), e + .24: st['Foot' + foot + '.turn']}, 'HandR': {a: o(-.10, .06, .22)}, 'HandL': {a: o(.12, -.02, .26)}}); return s
    def done(s, *names): return s.R
