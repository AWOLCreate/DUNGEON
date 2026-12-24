# Nothing goes through the floor. After the clips are made each is looked at with the skin on: whatever dips under is turned up at the joints
# that carry it, nearest first, the rest of the creature stays where it was, and the correction comes and goes gently. A hand that holds the
# weapon goes with it. What still dips (a trunk that lies too low) lifts the whole body by as much as it lacks.
import numpy as np
from scipy.ndimage import gaussian_filter1d, maximum_filter1d
from anim import *
import flow
def points(b, cell=.012):
    # Enough of the skin to know where it is.
    g = cell * max(.6, float(np.ptp(b.v[:, 2])) / 1.4); _, i = np.unique(np.round(b.v / g).astype(int), axis=0, return_index=True); return b.v[i].astype(float), b.w[i].astype(float)
def settle(rig, b, names=None, allow=.004, skip=(), reach=4, say=True, floor=0.):
    v, w = points(b); N = rig.names; ix = {k: i for i, k in enumerate(N)}; up = [ix[rig.B[k][1]] if rig.B[k][1] else -1 for k in N]; rest = np.stack([rig.B[k][0] for k in N]); root = ix[rig.root]; own = w.argmax(1); below = {}
    for i in range(len(N)):
        z = i
        while z >= 0: below.setdefault(z, []).append(i); z = up[z]
    off = v[:, None] - rest[None]; use = [np.flatnonzero(w[:, i] > .01) for i in range(len(N))]
    def high(R, T): z = np.zeros(len(v)); [np.add.at(z, use[i], w[use[i], i] * (off[use[i], i] @ R[i][2] + T[i][2])) for i in range(len(N)) if len(use[i])]; return z - floor
    def spot(R, T, p): return sum(w[p, i] * (R[i] @ off[p, i] + T[i]) for i in np.flatnonzero(w[p] > .01))
    out = {}
    for nm in names or list(rig.clips):
        if nm in skip: continue
        L, Rs, Ts, loop = rig.clips[nm]; n = len(Rs); Rs, Ts = Rs.copy(), Ts.copy(); first = min(high(Rs[f], Ts[f]).min() for f in range(n))
        if first > -allow: continue
        lift = np.zeros(n)
        for turn_ in range(3):
            R0, T0 = Rs.copy(), Ts.copy(); worst = 0; D = np.zeros((n, len(N), 3)); H = np.zeros(n)
            for f in range(n):
                R, T = Rs[f].copy(), Ts[f].copy(); z = high(R, T)
                if z.min() > -allow: continue
                for _ in range(26):
                    p = int(z.argmin()); d = -z[p]
                    if d < allow * .4: break
                    k = own[p]; chain = []
                    while k >= 0 and k != root and len(chain) < reach: chain.append(k); k = up[k]
                    at = spot(R, T, p); arm = np.array([np.linalg.norm((at - T[j])[:2]) for j in chain]) if chain else np.zeros(0); far = float(np.ptp(rest[:, 2])) * .035
                    if not len(arm) or arm.max() < far: H[f] += d; T[:, 2] += d; z += d; continue
                    s = arm * (.8 ** np.arange(len(arm))); s[arm < far] = 0; s /= s.sum(); before = [R[j].copy() for j in range(len(N))]
                    for j, q in zip(chain, s):
                        if q <= 0: continue
                        l = spot(R, T, p) - T[j]; h = np.linalg.norm(l[:2]); a = min(.35, d * q / h * 1.05); Q = axis(np.array([l[1], -l[0], 0.]), a) if (axis(np.array([l[1], -l[0], 0.]), .01) @ l)[2] > l[2] else axis(np.array([-l[1], l[0], 0.]), a)
                        for i in below[j]: R[i] = Q @ R[i]; T[i] = T[j] + Q @ (T[i] - T[j])
                    z = high(R, T)
                for j in range(len(N)):
                    u = up[j]; A = R[j] if u < 0 else R[u].T @ R[j]; B = Rs[f][j] if u < 0 else Rs[f][u].T @ Rs[f][j]; D[f, j] = flow.vec(A @ B.T)
            pad = dict(mode='wrap') if loop else dict(mode='nearest'); mag = np.linalg.norm(D, axis=2); grow = maximum_filter1d(mag, 5, axis=0, **pad); near = gaussian_filter1d(D, 1.6, axis=0, **pad); m2 = np.linalg.norm(near, axis=2); S = near * np.minimum(2.2, np.where(m2 > 1e-6, gaussian_filter1d(grow, 1.4, axis=0, **pad) / np.maximum(m2, 1e-6), 0))[..., None]; H = gaussian_filter1d(maximum_filter1d(H, 5, **pad), 1.4, **pad)
            for f in range(n):
                loc = [(Rs[f][j] if up[j] < 0 else Rs[f][up[j]].T @ Rs[f][j]) for j in range(len(N))]; lt = [(Ts[f][j] if up[j] < 0 else Rs[f][up[j]].T @ (Ts[f][j] - Ts[f][up[j]])) for j in range(len(N))]; R, T = np.empty_like(Rs[f]), np.empty_like(Ts[f])
                for j, u in enumerate(up):
                    a = flow.rot(S[f, j]) @ loc[j] if np.linalg.norm(S[f, j]) > 1e-7 else loc[j]; R[j] = a if u < 0 else R[u] @ a; T[j] = lt[j] if u < 0 else T[u] + R[u] @ lt[j]
                T[:, 2] += np.where(np.array(up) < 0, 0, H[f])
                for name, l in rig.limbs.items():
                    if not l.lock: continue
                    q = [ix[x] for x in l.c]; e, c = q[-1], ix[l.lock[0]]; rel = R0[f][c].T @ (T0[f][e] - T0[f][c]); rr = R0[f][c].T @ R0[f][e]; want = T[c] + R[c] @ rel
                    if np.linalg.norm(want - T[e]) < 1e-4: continue
                    F0, F1 = R.copy(), T.copy(); flow.bend(q, [rest[x] for x in q], R, T, want, R[c] @ rr); 
                    for i in below[q[0]]:
                        if i in q: continue
                        u = up[i]; ro, to = F0[u].T @ F0[i], F0[u].T @ (F1[i] - F1[u]); R[i] = R[u] @ ro; T[i] = T[u] + R[u] @ to
                Rs[f], Ts[f] = R, T
            low = np.array([high(Rs[f], Ts[f]).min() for f in range(n)])
            if low.min() > -allow: break
        lack = np.maximum(0, -low - allow * .5)
        if lack.max() > 0: lack = gaussian_filter1d(maximum_filter1d(lack, 7, **pad), 1.5, **pad); Ts[:, [i for i in range(len(N)) if up[i] >= 0], 2] += lack[:, None]
        last = min(high(Rs[f], Ts[f]).min() for f in range(n)); turned_ = max(float(np.degrees(np.linalg.norm(flow.vec(Rs[f][i] @ rig.clips[nm][1][f][i].T)))) for f in range(0, n, 3) for i in range(len(N))); rig.clips[nm] = (L, Rs, Ts, loop); out[nm] = (round(first * 100, 1), round(last * 100, 1), round(turned_), round(float(lack.max()) * 100, 1))
    if say and out: print('  floor: ' + ', '.join(f'{k} {a} to {c} cm (turned {t} deg, raised {h})' for k, (a, c, t, h) in out.items()), flush=True)
    return out
def depth(rig, b, floor=0.):
    # How far under the floor the lowest point of the skin comes, clip by clip.
    v, w = points(b); rest = np.stack([rig.B[k][0] for k in rig.names]); off = v[:, None] - rest[None]; own = [np.flatnonzero(w[:, i] > .01) for i in range(len(rest))]; out = {}
    for nm, (L, Rs, Ts, loop) in rig.clips.items():
        lo = 9.
        for R, T in zip(Rs, Ts): z = np.zeros(len(v)); [np.add.at(z, own[i], w[own[i], i] * (off[own[i], i] @ R[i][2] + T[i][2])) for i in range(len(rest)) if len(own[i])]; lo = min(lo, float(z.min()))
        out[nm] = lo - floor
    return out
