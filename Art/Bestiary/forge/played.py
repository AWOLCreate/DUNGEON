# What turns too far in one frame as the game plays it, and the cure. The trial counts thirty pictures a second (BestiaryTrial.Mark); a picture falls
# anywhere between two of the clip's own frames, a walk is played up to 1.6 times as fast as it was made, a run 1.3, steps back and aside 1.9
# (MonsterBrain, Footfall), and the short ones are squeezed into a fixed time. A quick turn of a foot, spread over two frames here, is one there.
#   python3 forge/played.py [hound ...]      what still does
import os, sys
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path[:0] = [os.path.join(HERE, '..', 'beasts'), HERE]
import numpy as np
from scipy.spatial.transform import Rotation, Slerp
from steady import local, put
GAITS = dict(Walk=(.8, 1., 1.3, 1.6), Run=(.8, 1., 1.3), StrafeL=(1., 1.4, 1.9), StrafeR=(1., 1.4, 1.9), Back=(1., 1.4, 1.9)); QUICK = dict(Start=.135, Stop=.135, Flinch=.31, HeavyHit=.6, Parried=.34, Recover=.26)
def worst(r, N, L, loop, name, most, share=.3):
    # r: the joint's turn as a function of the frame. -> (degrees, speed, frame) of the worst turn that stands alone
    out = (0., 1., 0.)
    for s in GAITS.get(name, (L / QUICK[name],) if name in QUICK else (1.,)):
        for ph in np.arange(0, 1, .2):
            t = np.arange(ph / 30 * s, L * (3 if loop else 1), s / 30); t = t % L if loop else np.r_[t, L]
            if len(t) < 3: continue
            x = r(t / L * N); d = np.degrees((x[1:] * x[:-1].inv()).magnitude()); p, a = np.r_[0, d[:-1]], np.r_[d[1:], 0]; i = np.flatnonzero((d > most) & (p < share * d) & (a < share * d))
            if len(i): j = i[d[i].argmax()]; out = max(out, (float(d[j]), s, float((t[j] + .5 * s / 30) / L * N)))
    return out
def played(rig, most=38, only=None):
    out = {}
    for n, (L, Rs, Ts, loop) in rig.clips.items():
        if len(Rs) < 4 or only and n not in only: continue
        for b in rig.names:
            if not rig.B[b][1]: continue
            q = Rotation.from_matrix(local(rig, Rs, b)); N = len(q) - 1
            if np.degrees((q[1:] * q[:-1].inv()).magnitude()).max() < most * .35: continue
            w = worst(Slerp(np.arange(N + 1), q), N, L, loop, n, most)
            if w[0]: out[n, b] = w
    return out
def spread(q, L, loop, name, most, cost):
    # The same way from pose to pose, but no longer all at once: round the quick place the joint goes along its own way at an even pace. How many
    # frames before and after share it is chosen so that no foot that stands is dragged and none is pressed into the floor (cost, in centimetres).
    N = len(q) - 1; first = q
    for lap in range(4):
        d, s, f = worst(Slerp(np.arange(N + 1), q), N, L, loop, name, most)
        if not d: break
        best = (2 * (d - most) + 2 + cost(q), None); lo, hi = int(np.floor(f)), int(np.ceil(f))
        for h0 in (0, 1, 2, 3, 4, 6, 8):
            for h1 in (0, 1, 2, 3, 4, 6, 8):
                a, e = lo - h0, hi + h1
                if h0 + h1 < 1: continue
                if not loop: a, e = max(a, 0), min(e, N)
                elif e - a >= N: continue
                i = np.arange(a, e + 1); k = i % N if loop else i; p = q[k]
                if len(i) < 3: continue
                way = np.r_[0, np.cumsum((p[1:] * p[:-1].inv()).magnitude())]
                if way[-1] < 1e-4: continue
                way += np.arange(len(way)) * 1e-7; z0 = q.as_quat()
                for much in (.55, .9):
                    z = z0.copy(); z[k[1:-1]] = Slerp(way, p)(np.linspace(0, way[-1], len(way))[1:-1] * much + way[1:-1] * (1 - much)).as_quat()
                    if loop: z[N] = z[0]
                    z = Rotation.from_quat(z); c = cost(z)
                    if c >= best[0]: continue
                    w = worst(Slerp(np.arange(N + 1), z), N, L, loop, name, most)[0]; c += 2 * max(w - most, 0) + (2 if w else 0)
                    if c < best[0]: best = (c, z)
        if best[1] is None: break
        q = best[1]
    return q
def even(rig, skip=(), most=36, say=True, floor=0.):
    out = {}; made = {n: c[2] for n, c in rig.clips.items()}; ix = {k: i for i, k in enumerate(rig.names)}; soles = [l.c[-1] for l in rig.limbs.values() if not l.space and not l.lock]
    def under(b, z):
        while z:
            if z == b: return True
            z = rig.B[z][1]
        return False
    soles = [k for k in rig.names if any(under(f, k) for f in soles)]
    for lap in range(6):          # the last two let a foot give a little (under 5 cm) rather than leave a leg that leaps
        free, dear = (2, 1.) if lap < 4 else (4.5, .15); todo = {}
        for n, b in played(rig, most):
            if n not in skip: todo.setdefault(n, []).append(b)
        if not todo: break
        for n, J in todo.items():
            for b in sorted(J, key=lambda b: ix[b]):
                L, Rs, Ts, loop = rig.clips[n]; q = Rotation.from_matrix(local(rig, Rs, b)); P = Rs[:, ix[rig.B[b][1]]]; T = Ts[:, ix[b]]; E = [ix[k] for k in soles if k != b and under(b, k)]
                X = made[n][:, E]; Z = Ts[:, E]; low = Ts[:, E, 2].min(0) if E else None; stand = np.clip(1.5 - (X[..., 2] - low) / .03, 0, 1) if E else None
                def cost(z):
                    if not E: return 0.
                    Q = np.einsum('nij,njk,nlk->nil', P, (z * q.inv()).as_matrix(), P); Y = T[:, None] + np.einsum('nij,nkj->nki', Q, Z - T[:, None]); d = Y - X
                    slid = 100 * float((np.linalg.norm(d, axis=2) * stand).max()); return dear * slid + 20 * max(slid - free, 0) + 600 * float(np.clip(low - .004 - Y[..., 2], 0, None).max()) + 10 * float(np.linalg.norm(d, axis=2).max())
                r = spread(q, L, loop, n, most, cost)
                if r is q: continue
                r = r.as_matrix(); w = np.abs(r - q.as_matrix()).max((1, 2)) > 1e-6; rig.clips[n] = (L, *put(rig, Rs, Ts, {b: r}, w), loop); out.setdefault(n, set()).add(b)
    if say and out: print('  evened: ' + ', '.join(f"{k} {' '.join(sorted(v))}" for k, v in out.items()), flush=True)
    return out
if __name__ == '__main__':
    import whole; from jumps import ALL
    for k in sys.argv[1:] or ALL:
        R, _ = whole.body(k); J = played(R); print(f'{k}: {len(J)}' + ''.join(f'\n   {n} {b}: {d:.0f} at x{s:.2g}, frame {t:.1f}' for (n, b), (d, s, t) in sorted(J.items(), key=lambda x: -x[1][0])), flush=True)
