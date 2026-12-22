# How his hair, beard and cloth move: the same rules as Assets/Scripts/TideSway.cs, here to be tried and filmed.
# A chain is a line of weighted places. Each tick a place keeps going as it was, falls (or, under water, floats and goes with the
# current), is drawn a little toward the shape it was combed in, is kept its own distance from the one above, and is put out of his body.
from rig import *
# held: how firmly it is drawn back to its combed shape at the root and at the tip (so many times a second). heavy: pull of the earth. air: how fast the air stills it.
FEEL = dict(Beard=dict(held=(30., .9), heavy=1.0, air=.7, r=.010), Fore=dict(held=(40., .5), heavy=1.0, air=.6, r=.010), Back=dict(held=(40., .5), heavy=1.0, air=.6, r=.010), Lappet=dict(held=(8., .6), heavy=1.0, air=1.8, r=.006), Stole=dict(held=(6., .4), heavy=1.0, air=1.8, r=.010), Cord=dict(held=(2., .2), heavy=1.2, air=.6, r=.012), Cross=dict(held=(2., .5), heavy=1.4, air=.5, r=.008))
# What they may not pass through: bone, ends of a capsule as he is bound, its radius.
BODY = [('Head', (0, -.055, 1.115), (0, -.035, 1.17), .080), ('Jaw', (0, -.095, 1.030), (0, -.075, 1.050), .050), ('Neck', (0, -.002, .950), (0, -.018, 1.030), .058), ('Chest', (-.085, -.030, .835), (.085, -.030, .835), .128), ('Chest', (-.075, -.036, .735), (.075, -.036, .735), .134), ('ShoulderL', (.150, -.010, .900), (.235, -.010, .885), .066), ('ShoulderR', (-.150, -.010, .900), (-.235, -.010, .885), .066), ('UpperArmL', (.262, -.014, .862), (.440, -.026, .670), .066), ('UpperArmR', (-.262, -.014, .862), (-.440, -.026, .670), .066), ('Spine2', (-.040, -.028, .630), (.040, -.028, .630), .108), ('Spine', (-.045, -.030, .520), (.045, -.030, .520), .108), ('Hips', (-.040, -.022, .420), (.040, -.022, .420), .128), ('Tail1', (0, -.008, .360), (0, -.012, .240), .172), ('Tail2', (0, -.010, .200), (0, .000, .100), .172)]


class Sway:
    TICK = 1 / 90
    def __init__(s, B):
        s.B = B; s.c = []; body = [(k, np.array(a, float), np.array(b, float), r) for k, a, b, r in BODY]; s.body = body
        for n in dict.fromkeys(k.split('_')[1] for k in B if k.startswith('Sway_')):
            names = [k for k in B if k.startswith(f'Sway_{n}_')]; p = np.array([B[k][0] for k in names] + [B[names[-1]][1]]); f = next(v for q, v in FEEL.items() if n.startswith(q)); up = B[names[0]][2]; m = len(p); t = np.linspace(0, 1, m); L = np.linalg.norm(np.diff(p, axis=0), axis=1)
            # He is never pushed off the way he was combed: a place that lies inside a capsule at rest makes that capsule thinner for itself.
            room = np.array([[min(r + f['r'], s._far(q, a, b) - .0005) for _, a, b, r in body] for q in p]); s.c.append(dict(name=n, names=names, up=up, rest=p, off=p - B[up][0], L=L, f=f, at=p.copy(), was=p.copy(), held=np.exp(np.log(f['held'][0]) * (1 - t) + np.log(f['held'][1]) * t), room=room, m=m))
        s.clock = 0.; s.fresh = True
    @staticmethod
    def _far(p, a, b): d = b - a; t = np.clip((p - a) @ d / (d @ d), 0, 1); return float(np.linalg.norm(p - a - d * t))
    def step(s, pose, dt, water=-9., flow=lambda p, t: np.zeros_like(p), breeze=0.):
        n = max(1, int(round(dt / s.TICK))); h = dt / n; caps = [(pose.p[k] + pose.R[k] @ (a - s.B[k][0]), pose.p[k] + pose.R[k] @ (b - s.B[k][0])) for k, a, b, _ in s.body]; last = getattr(s, 'caps', caps); roots = {c['name']: (pose.R[c['up']], pose.p[c['up']]) for c in s.c}; old = getattr(s, 'roots', roots)
        for i in range(n):
            u = (i + 1) / n; s.clock += h; now = [(a0 + (a1 - a0) * u, b0 + (b1 - b0) * u) for (a0, b0), (a1, b1) in zip(last, caps)]
            for c in s.c:
                R, p0 = roots[c['name']]; R1, p1 = old[c['name']]; root = p1 + (p0 - p1) * u; combed = root + c['off'] @ R.T; f = c['f']; at, was = c['at'], c['was']
                if s.fresh: at[:] = combed; was[:] = combed
                wet = np.clip((water - at[:, 2]) / .06, 0, 1)[:, None]; v = (at - was); still = np.exp(-(f['air'] * (1 - wet) + 5.5 * wet) * h); g = np.array((0, 0, -9.8 / SIZE)) * f['heavy']; push = flow(at, s.clock); v = v * still + g * (1 - wet) * h * h + np.array((0, 0, 1.15 if f['heavy'] <= 1 else -1.5)) * wet * h * h + push * wet * (1 - still) * h; v += (np.array((np.sin(s.clock * 1.3 + at[:, 2] * 5), np.cos(s.clock * .9 + at[:, 0] * 7), 0 * at[:, 0])).T * breeze) * (1 - wet) * h * h; was[:] = at; at += v
                k = 1 - np.exp(-c['held'][:, None] * (1 - .85 * wet) * h); at += (combed - at) * k; at[0] = combed[0]; q = c['off'][1] - c['off'][0]; at[1] = at[1] + (combed[1] - at[1]) * min(1, k[1, 0] * 3)
                for _ in range(3):
                    for j in range(1, c['m']): d = at[j] - at[j - 1]; l = np.linalg.norm(d) + 1e-9; at[j] = at[j - 1] + d * (c['L'][j - 1] / l) if j == 1 or l > c['L'][j - 1] * 1.002 else at[j - 1] + d * (1 + (c['L'][j - 1] / l - 1) * .8)
                    for w, (a, b) in enumerate(now):
                        d = b - a; t = np.clip((at - a) @ d / (d @ d), 0, 1); o = at - a - t[:, None] * d; l = np.linalg.norm(o, axis=1); r = c['room'][:, w]; hit = l < r; hit[0] = False
                        if hit.any(): at[hit] += o[hit] / np.maximum(l[hit], 1e-6)[:, None] * (r[hit] - l[hit])[:, None]; was[hit] += (at[hit] - was[hit]) * .06
            s.fresh = False
        s.caps, s.roots = caps, roots; return s.lay(pose)
    def lay(s, pose):
        # Turn each link to look at the next, with no more twist than it needs.
        for c in s.c:
            R = pose.R[c['up']]
            for i, k in enumerate(c['names']): d0 = c['rest'][i + 1] - c['rest'][i]; R = _toward(R @ d0, c['at'][i + 1] - c['at'][i]) @ R; pose.R[k] = R; pose.p[k] = c['at'][i].copy()
        return pose
    def worst(s, pose):
        # How deep the deepest place lies inside him.
        w = 0
        for c in s.c:
            for j, (k, a, b, r) in enumerate(s.body): a1, b1 = pose.p[k] + pose.R[k] @ (a - s.B[k][0]), pose.p[k] + pose.R[k] @ (b - s.B[k][0]); d = b1 - a1; t = np.clip((c['at'] - a1) @ d / (d @ d), 0, 1); w = max(w, float((c['room'][1:, j] - np.linalg.norm(c['at'] - a1 - t[:, None] * d, axis=1)[1:]).max()))
        return w
from rig import _toward
