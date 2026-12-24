# No joint leaps. A limb is solved moment by moment, and where the hand passes right behind the shoulder, or the foot comes up against the hip, nothing
# says which way the elbow points: it can stand on one side in one frame and on the other in the next. Every finished clip is looked at for that.
# Hand and foot stay exactly where they are; only the elbow (or knee) is led round between them, along the way over the whole clip that turns the
# joints least, starting and ending where it did. And a limb that was stretched as far as it goes and all at once has slack again snaps shut like a
# knife: there its joints are eased over the few frames on either side, and a second hand on the same haft follows.
#   python3 steady.py hound [40]     what still leaps
import numpy as np
from scipy.ndimage import gaussian_filter1d, maximum_filter1d
from anim import *
import flow
def angle(A): return np.degrees(np.arccos(np.clip((np.trace(A, axis1=-2, axis2=-1) - 1) / 2, -1, 1)))
def local(rig, Rs, b): ix = rig.names.index; return np.einsum('nji,njk->nik', Rs[:, ix(rig.B[b][1])], Rs[:, ix(b)])
def leaps(rig, clip, bones, most=45, ratio=2.2):
    # Between which frames one of these turns much farther than just before and after.
    bad = np.zeros(len(clip[1]) - 1, bool)
    for b in bones:
        q = local(rig, clip[1], b); d = angle(np.einsum('nij,nkj->nik', q[1:], q[:-1]))
        for f in np.flatnonzero(d > most): bad[f] |= d[f] > ratio * np.median(np.r_[d[max(0, f - 3):f], d[f + 1:f + 4]]) + 8
    return bad
def spun(ax, th):
    # Turns about each axis by each angle: (frame, angle, 3, 3).
    K = np.zeros((len(ax), 3, 3)); K[:, 0, 1], K[:, 0, 2], K[:, 1, 2] = -ax[:, 2], ax[:, 1], -ax[:, 0]; K -= K.transpose(0, 2, 1); return np.eye(3) + np.sin(th)[None, :, None, None] * K[:, None] + (1 - np.cos(th))[None, :, None, None] * (K @ K)[:, None]
def led(rig, clip, l, bad, room=9, steps=72):
    # The angles by which the elbow is led round, frame by frame.
    L, Rs, Ts, loop = clip; ix = rig.names.index; q = [ix(b) for b in l.c]; n = len(Rs); P = Rs[:, ix(rig.B[l.c[0]][1])]; ax = Ts[:, q[2]] - Ts[:, q[0]]; ax = ax / np.maximum(np.linalg.norm(ax, axis=1, keepdims=True), 1e-9); th = (np.arange(steps) - steps // 2) * 2 * pi / steps; Q = spun(ax, th); U = np.einsum('nji,nqjk,nkl->nqil', P, Q, Rs[:, q[0]]); E = np.einsum('nqij,njk->nqik', Q, Rs[:, q[1]]); W = np.einsum('nji,nqjk,nkl->nqil', P, Q, Rs[:, q[1]]); H = np.einsum('nqji,njk->nqik', E, Rs[:, q[2]])
    near = np.zeros(n); near[:-1] += bad; near[1:] += bad; loose = np.clip(gaussian_filter1d(maximum_filter1d(np.minimum(near, 1), 2 * room + 1), 1.5), 0, 1); hold = th[None] ** 2 * (.012 + 3 * (1 - loose[:, None]) ** 2); hold[[0, -1]] = np.where(th == 0, 0, 1e6)
    # An elbow is not led through the breast: on its own side of the shoulder it is free.
    e = np.einsum('nji,nqjk,nk->nqi', P, Q, Ts[:, q[1]] - Ts[:, q[0]]); s = 1 if rig.B[l.c[0]][0][0] > 0 else -1; a = np.linalg.norm(rig.B[l.c[1]][0] - rig.B[l.c[0]][0]); hold += .06 * np.clip(-s * e[..., 0] / a - .15, 0, 1) ** 2 * loose[:, None]
    def cost(X, f): t = X[f - 1].reshape(steps, 9) @ X[f].reshape(steps, 9).T; return np.arccos(np.clip((t - 1) / 2, -1, 1)) ** 2
    best = hold[0].copy(); back = np.zeros((n, steps), int)
    for f in range(1, n): c = best[:, None] + cost(U, f) + cost(W, f) * .6 + cost(H, f) * .4; back[f] = c.argmin(0); best = c.min(0) + hold[f]
    j = steps // 2; w = [j]
    for f in range(n - 1, 0, -1): j = back[f][j]; w.append(j)
    w = np.unwrap(th[np.array(w[::-1])]); g = gaussian_filter1d(w, 1.1, mode='nearest'); g[0], g[-1] = w[0], w[-1]; return g
def steady(rig, skip=(), say=True):
    out = {}; ix = {k: i for i, k in enumerate(rig.names)}; kids = {k: [ix[z] for z in rig.names if rig.B[z][1] == k] for k in rig.names}
    def under(i): return [i] + [z for c in kids[rig.names[i]] for z in under(c)]
    for nm, clip in list(rig.clips.items()):
        if nm in skip or len(clip[1]) < 5: continue
        for n, l in rig.limbs.items():
            bad = leaps(rig, clip, l.c[:3])
            if not bad.any(): continue
            w = led(rig, clip, l, bad)
            if np.abs(w).max() < 1e-3: continue
            L, Rs, Ts, loop = clip; Rs, Ts = Rs.copy(), Ts.copy(); q = [ix[b] for b in l.c]
            for f in np.flatnonzero(np.abs(w) > 1e-4):
                A = Ts[f, q[0]].copy(); Q = axis(Ts[f, q[2]] - A, w[f])
                for b in q[:2]:
                    for z in [b] + [y for c in kids[rig.names[b]] if c not in q for y in under(c)]: Rs[f, z] = Q @ Rs[f, z]; Ts[f, z] = A + Q @ (Ts[f, z] - A)
            new = (L, Rs, Ts, loop); worst = lambda c: max(float(angle(np.einsum('nij,nkj->nik', x[1:], x[:-1])).max()) for x in (local(rig, c[1], b) for b in l.c)); a, b = worst(clip), worst(new)
            if b < a: rig.clips[nm] = clip = new; out[nm, n] = (round(a), round(b))
    if say and out: print('  steadied: ' + ', '.join(f'{k} {n} {a} to {b}' for (k, n), (a, b) in out.items()), flush=True)
    return out
def eased(rig, clip, l, bad, wide=1.):
    # The limb's own joints, each frame a mean of its neighbours, only where it leaps.
    L, Rs, Ts, loop = clip; n = len(Rs); near = np.zeros(n); near[:-1] += bad; near[1:] += bad; W = np.clip(gaussian_filter1d(maximum_filter1d(np.minimum(near, 1), 5), .9) * 1.15, 0, 1); W[[0, -1]] = 0; k = np.arange(-3, 4); g = np.exp(-.5 * (k / wide) ** 2); out = {}
    for b in l.c:
        q = local(rig, Rs, b); r = q.copy()
        for f in np.flatnonzero(W > .02): r[f] = flow.rot(sum(w * flow.vec(q[min(max(f + i, 0), n - 1)] @ q[f].T) for i, w in zip(k, g)) / g.sum() * W[f]) @ q[f]
        out[b] = r
    return out, W
def put(rig, Rs, Ts, new, touched):
    # The clip again with these joints turned as `new` says (bone -> its own turn in every frame), and a hand on a haft kept on it.
    N = rig.names; ix = {k: i for i, k in enumerate(N)}; up = [ix[rig.B[k][1]] if rig.B[k][1] else -1 for k in N]; rest = [rig.B[k][0] for k in N]; Rs, Ts = Rs.copy(), Ts.copy(); hung = [l for l in rig.limbs.values() if l.lock]
    for f in np.flatnonzero(touched):
        R0, T0 = Rs[f].copy(), Ts[f].copy(); R, T = Rs[f], Ts[f]
        for i, u in enumerate(up):
            if u < 0: continue
            R[i] = R[u] @ (new[N[i]][f] if N[i] in new else R0[u].T @ R0[i]); T[i] = T[u] + R[u] @ (R0[u].T @ (T0[i] - T0[u]))
        for l in hung:
            q = [ix[b] for b in l.c]; c = ix[l.lock[0]]; want = T[c] + R[c] @ (R0[c].T @ (T0[q[-1]] - T0[c])); foot = R[c] @ (R0[c].T @ R0[q[-1]]); F0, F1 = R.copy(), T.copy(); flow.bend(q, [rest[x] for x in q], R, T, want, foot)
            for i, u in enumerate(up):
                if i in q or not any(N[u] == b or under(up, i, ix[b]) for b in l.c): continue
                R[i] = R[u] @ (F0[u].T @ F0[i]); T[i] = T[u] + R[u] @ (F0[u].T @ (F1[i] - F1[u]))
    return Rs, Ts
def quiet(rig, skip=(), most=36, alone=.36, say=True):
    # The last look, over every joint and not the limbs alone: tongues, feelers, ears, wings, and a foot that is laid flat between one frame and the
    # next. A turn that stands alone is shared out over the frames beside it. A foot does it while it is off the floor: it is flat before it lands.
    out = {}; feet = {l.c[-1] for l in rig.limbs.values() if not l.space and not l.lock}; feet |= {q for q in rig.names if rig.B[q][1] in feet}; ix = rig.names.index
    for nm, clip in list(rig.clips.items()):
        if nm in skip or len(clip[1]) < 5: continue
        L, Rs, Ts, loop = clip; n = len(Rs); new = {}; touched = np.zeros(n, bool)
        for b in rig.names:
            if not rig.B[b][1]: continue
            q = local(rig, Rs, b); was = q
            for lap in range(6):
                d = angle(np.einsum('nij,nkj->nik', q[1:], q[:-1])); p = np.r_[d[-1] if loop else d[1], d[:-1]]; a = np.r_[d[1:], d[0] if loop else d[-2]]; bad = np.flatnonzero((d > most) & (np.maximum(p, a) < alone * d))
                if not len(bad): break
                q = q.copy()
                for f in bad:
                    # weights: how much of the turn is done by each of the frames around it
                    low = Ts[f, ix(b), 2] - Ts[min(f + 1, n - 1), ix(b), 2]; k = (-1, 0) if b in feet and low > .004 else (1, 2) if b in feet and low < -.004 else (0, 1); w = flow.vec(q[f + 1] @ q[f].T); c = {0: .30, 1: .30} if k == (0, 1) else {-1: .28, 0: .62} if k == (-1, 0) else {1: .62, 2: .28}
                    for j, s in c.items():
                        i = f + j
                        if loop: i %= n - 1
                        elif i <= 0 or i >= n - 1: continue
                        q[i] = flow.rot(w * (s if j <= 0 else -s)) @ q[i]
                    if loop: q[-1] = q[0]
            if q is not was: new[b] = q; out.setdefault(nm, []).append(b); touched |= np.abs(q - was).max((1, 2)) > 1e-6
        if new: Rs, Ts = put(rig, Rs, Ts, new, touched); rig.clips[nm] = (L, Rs, Ts, loop)
    if say and out: print('  quieted: ' + ', '.join(f"{k} {' '.join(v)}" for k, v in out.items()), flush=True)
    return out
def soften(rig, skip=(), most=50, say=True):
    out = {}
    for nm, clip in list(rig.clips.items()):
        if nm in skip or len(clip[1]) < 5: continue
        for turn_ in range(4):
            todo = {n: bad for n, l in rig.limbs.items() if not l.lock for bad in [leaps(rig, clip, l.c, most)] if bad.any()}
            if not todo: break
            new = {}; L, Rs, Ts, loop = clip; touched = np.zeros(len(Rs), bool)
            for n, bad in todo.items(): r, W = eased(rig, clip, rig.limbs[n], bad); new.update(r); touched |= W > .02; out[nm, n] = turn_ + 1
            Rs, Ts = put(rig, Rs, Ts, new, touched)
            rig.clips[nm] = clip = (L, Rs, Ts, loop)
    if say and out: print('  softened: ' + ', '.join(f'{k} {n} x{t}' for (k, n), t in out.items()), flush=True)
    return out
def under(up, i, z):
    while i >= 0:
        i = up[i]
        if i == z: return True
    return False
if __name__ == '__main__':
    import sys, whole
    for k in sys.argv[1:2]:
        R, _ = whole.body(k); m = float(sys.argv[2]) if len(sys.argv) > 2 else 45
        for c, x in R.clips.items():
            r = {n: np.flatnonzero(leaps(R, x, l.c, m)).tolist() for n, l in R.limbs.items()}; r = {n: v for n, v in r.items() if v}; r and print(c, len(x[1]), r)
