# Legs that never leap. When a body is crouched so low, or a foot drawn up so far, that wrist and shoulder all but meet, the way the elbow points is
# decided by nothing and turns over from one frame to the next. Clips are looked at as they are put into the rig: where a leg does that the body is
# held a little higher over it, and elbow and wrist are solved again the way the leg bends at rest, coming and going gently.
#   R = calm.keep(Rig(...))
import numpy as np
from scipy.ndimage import gaussian_filter1d, maximum_filter1d
from anim import *
import flow
class Clips(dict):
    def __init__(s, rig, **o): super().__init__(); s.rig, s.o = rig, o
    def __setitem__(s, k, v): super().__setitem__(k, calmed(s.rig, k, v, **s.o))
    def __reduce__(s): return dict, (dict(s),)
def keep(rig, **o): c = Clips(rig, **o); [dict.__setitem__(c, k, v) for k, v in rig.clips.items()]; rig.clips = c; return rig
def angle(A): return np.degrees(np.arccos(np.clip((np.trace(A, axis1=-2, axis2=-1) - 1) / 2, -1, 1)))
def leaps(rig, clip, most=42, ratio=2.):
    # limb -> frames where one of its bones turns much farther than just before and after.
    L, Rs, Ts, loop = clip; ix = {k: i for i, k in enumerate(rig.names)}; out = {}
    for n, l in rig.limbs.items():
        bad = np.zeros(len(Rs), bool)
        for b in l.c[:-1]:
            u = ix[rig.B[b][1]]; q = np.einsum('nji,njk->nik', Rs[:, u], Rs[:, ix[b]]); d = angle(np.einsum('nij,nkj->nik', q[1:], q[:-1]))
            for f in np.flatnonzero(d > most): near = np.r_[d[max(0, f - 2):f], d[f + 1:f + 3]]; bad[f:f + 2] |= d[f] > ratio * near.mean() or d[f] > 85
        if bad.any(): out[n] = bad
    return out
def calmed(rig, name, clip, skip=('Death', 'Dead'), least=.44, wide=2.2):
    if name in skip or len(clip[1]) < 4: return clip
    L, Rs, Ts, loop = clip; Rs, Ts = Rs.copy(), Ts.copy(); N = rig.names; ix = {k: i for i, k in enumerate(N)}; rest = {k: rig.B[k][0] for k in N}; n = len(Rs); kids = {}
    for k in N: kids.setdefault(rig.B[k][1], []).append(k)
    def under(k): return [k] + [q for c in kids.get(k, []) for q in under(c)]
    g = lambda x, s: gaussian_filter1d(x, s, axis=0, mode='wrap' if loop else 'nearest')
    for turn_ in range(3):
        bad = leaps(rig, (L, Rs, Ts, loop))
        if not bad: break
        W = {k: np.clip(g(maximum_filter1d(b.astype(float), 5 + 2 * turn_, mode='wrap' if loop else 'nearest'), 1.5) * 1.25, 0, 1) for k, b in bad.items()}; lift = np.zeros(n); plan = {}
        for k in bad:
            l = rig.limbs[k]
            if l.space or l.lock or len(l.c) != 4: continue
            q = [ix[b] for b in l.c]; J = [rest[b] for b in l.c]; u = ix[rig.B[l.c[0]][1]]; a, b = np.linalg.norm(J[1] - J[0]), np.linalg.norm(J[2] - J[1]); tr = ix[rig.root]; up = u
            # which bone of the trunk the leg hangs from: a shoulder blade swings with the leg, so what carries it is asked instead
            if l.blade: up = ix[rig.B[l.blade][1]]
            side = unit(np.cross(J[2] - J[1], J[1] - J[0])); sg = 1 if (axis(side, .3) @ (J[2] - J[3]) - (J[2] - J[3])) @ (J[0] - J[3]) < 0 else -1; plan[k] = (q, J, a, b, up, side, sg)
            for f in np.flatnonzero(W[k] > .02):
                A, E = Ts[f, q[0]], Ts[f, q[3]]; D = np.linalg.norm(E - A); full = sum(np.linalg.norm(y - x) for x, y in zip(J, J[1:])); lift[f] = max(lift[f], W[k][f] * max(0, full * (least + .06 * turn_) - D))
        if not plan: break
        lift = g(maximum_filter1d(lift, 3, mode='wrap' if loop else 'nearest'), 1.3); feet = {b for l in rig.limbs.values() if not l.space and not l.lock for c in l.c for b in under(c)}; body = [i for i, k in enumerate(N) if rig.B[k][1] and k not in feet]; F0, F1 = Rs.copy(), Ts.copy(); Ts[:, body, 2] += lift[:, None]
        for k, l in rig.limbs.items():
            if l.space or l.lock or len(l.c) != 4: continue
            q = [ix[b] for b in l.c]; J = [rest[b] for b in l.c]
            if k in plan: _, _, a, b, up, side, sg = plan[k]
            for f in range(n):
                w = W[k][f] if k in plan else 0.
                if w < .02 and lift[f] < 1e-4: continue
                A = F1[f, q[0]] + (0, 0, lift[f]); E = F1[f, q[3]]; F = F0[f, q[3]]
                if w < .02:
                    Ts[f, q[0]] = A; Ts[f, q[1]] = F1[f, q[1]] + (0, 0, lift[f]); Ts[f, q[2]] = F1[f, q[2]] + (0, 0, lift[f]) * 1; flow.bend(q, J, Rs[f], Ts[f], E, F)
                else:
                    P = F0[f, up]; r0 = P @ (J[3] - J[0]); now = E - A; sw = between(r0, now); far = np.linalg.norm(J[3] - J[0]); kk = max(-.4, min(1, (far - np.linalg.norm(now)) / far)); C = part(sw, l.follow) @ P @ axis(side, radians(l.fold) * kk * sg); C = flow.rot(flow.vec(C @ F0[f, q[2]].T) * w) @ F0[f, q[2]]; hk = E + C @ (J[2] - J[3]); d = hk - A; D = np.linalg.norm(d); a, b = np.linalg.norm(J[1] - J[0]), np.linalg.norm(J[2] - J[1]); D2 = float(np.clip(D, abs(a - b) * 1.05, (a + b) * .9985)); hk = A + d / max(D, 1e-9) * D2; ax = unit(hk - A); d0 = P @ (J[2] - J[0]); be = P @ (J[1] - J[0]); be = be - unit(d0) * (be @ unit(d0)); be = part(between(d0, hk - A), .85) @ be; ob = F1[f, q[1]] - F1[f, q[0]]; oa = unit(F1[f, q[2]] - F1[f, q[0]]); ob = ob - oa * (ob @ oa); mixb = unit(be) * w + unit(ob) * (1 - w); mixb = unit(mixb - ax * (mixb @ ax)); x = (a * a - b * b + D2 * D2) / (2 * D2); h = sqrt(max(0, a * a - x * x)); K = A + ax * x + mixb * h; bend0 = J[1] - J[0]; nr0 = np.cross(J[2] - J[0], bend0 - unit(J[2] - J[0]) * (bend0 @ unit(J[2] - J[0]))); nr = np.cross(ax, mixb)
                    Rs[f, q[0]] = frame(K - A, nr) @ frame(J[1] - J[0], nr0).T; Ts[f, q[0]] = A; Rs[f, q[1]] = frame(hk - K, nr) @ frame(J[2] - J[1], nr0).T; Ts[f, q[1]] = K; Rs[f, q[2]] = C; Ts[f, q[2]] = hk; Rs[f, q[3]] = F; Ts[f, q[3]] = hk + C @ (J[3] - J[2])
                for b in q:
                    for m in kids.get(N[b], []):
                        if ix[m] in q: continue
                        for z in under(m): z = ix[z]; o = F0[f, b]; Rs[f, z] = Rs[f, b] @ o.T @ F0[f, z]; Ts[f, z] = Ts[f, b] + Rs[f, b] @ o.T @ (F1[f, z] - F1[f, b])
    return L, Rs, Ts, loop
