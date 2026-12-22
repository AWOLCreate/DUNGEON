"""Worker: texel positions in, surface detail and colour masks out. Pure numpy. python bakework.py in.npy out.npy"""
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from armlib import *

def hash3(I, k):
    I = I.astype(np.int64); h = (I[..., 0] * 73856093) ^ (I[..., 1] * 19349663) ^ (I[..., 2] * 83492791) ^ (k * 2654435761)
    h = (h ^ (h >> 13)) * 1274126177 & 0x7fffffffffff; return ((h ^ (h >> 16)) & 0xffffff) / float(0x1000000)

def worley(P, seed=0):
    I = np.floor(P); f1 = np.full(len(P), 9.); f2 = np.full(len(P), 9.); ident = np.zeros(len(P))
    for a in (-1, 0, 1):
        for b in (-1, 0, 1):
            for c in (-1, 0, 1):
                J = I + (a, b, c); q = J + np.stack([hash3(J, seed + i) for i in range(3)], -1)
                d = np.sqrt(((P - q) ** 2).sum(-1)); n = d < f1
                f2 = np.where(n, f1, np.minimum(f2, d)); ident = np.where(n, hash3(J, seed + 9), ident); f1 = np.where(n, d, f1)
    return f1, f2, ident

def vnoise(P, seed=0):
    I = np.floor(P); f = P - I; f = f * f * (3 - 2 * f); o = 0
    for a in (0, 1):
        for b in (0, 1):
            for c in (0, 1):
                w = (f[:, 0] if a else 1 - f[:, 0]) * (f[:, 1] if b else 1 - f[:, 1]) * (f[:, 2] if c else 1 - f[:, 2]); o = o + w * hash3(I + (a, b, c), seed)
    return o * 2 - 1

def fbm(P, s, seed=0, n=4):
    o = 0; a = 1; t = 0
    for i in range(n): o = o + a * vnoise(P / s + 31.7 * i, seed + i); t += a; a *= .55; s = s / 2.03
    return o / t

A = Arm()
SCARS = [([(-26, 40), (-19, 47), (-14, 57)], 'h', .8), ([(16, 26), (21, 35)], 'h', .6), ([(24, -92), (40, -108), (47, -128)], 'a', 1.0), ([(-8, -150), (6, -158)], 'a', .8), ([(70, -196), (62, -214), (66, -232)], 'a', .9)]

def scar(P):
    d = np.full(len(P), 99.); s = np.zeros(len(P))
    ang = np.degrees(np.arctan2(P[:, 0], P[:, 1])); r = np.linalg.norm(P[:, :2], axis=1)
    for pl, k, w in SCARS:
        c = catmull(pl); m = (P[:, 2] > c[:, 1].min() - 6) & (P[:, 2] < c[:, 1].max() + 6) & ((P[:, 1] > 2) if k == 'h' else (P[:, 2] < 0))
        if not m.any(): continue
        if k == 'h': q = P[m][:, [0, 2]]; pc = c
        else: q = np.stack([np.radians(ang[m]) * r[m], P[m, 2]], 1); pc = np.stack([np.radians(c[:, 0]) * np.median(r[m]), c[:, 1]], 1)
        s[m] = np.maximum(s[m], gauss(poly_dist(q, pc) + .25 * vnoise(P[m] / 2.2, 77), w))
    return s

def regions(P):
    """soft masks in the hand's own terms"""
    R = {k: np.zeros(len(P)) for k in ('knuckle', 'tip', 'nail', 'nailedge', 'fold', 'lunula', 'under', 'joint_p')}
    near = P[:, 2] > 10
    if near.any():
        Q = P[near]; best = np.full(len(Q), BIG); acc = {k: np.zeros(len(Q)) for k in R}
        for T in list(A.fingers.values()) + [A.thumb]:
            d = T(Q, 0); own = (d < best) & (d < 4); best = np.minimum(best, d)
            if not own.any(): continue
            t, u, v = T.local(Q[own]); w = T.prof(t)[0]; a, b, c = T.joints[1:]; t0, t1, wn = T.nail; s = np.abs(u) / wn; dor = smoothstep(-1, 4, v); n = {}
            th = T.name == 'Thumb'
            n['knuckle'] = dor * np.maximum(gauss(t - a, 7.5), .8 * gauss(t - (b if not th else a), 5.5) if not th else gauss(t - b, 7)) * smoothstep(1.1, .5, np.abs(u) / w)
            n['joint_p'] = (1 - dor) * np.maximum(gauss(t - a, 3), gauss(t - b, 3))
            n['tip'] = smoothstep(b + 5, c - 1, t)
            tb = t0 + 1.8 * s ** 2; te = t1 - 2.6 * np.minimum(s, 1.1) ** 2.5; e = smoothstep(-.25, .35, t - tb) * smoothstep(.3, -.25, (s - 1) * wn) * smoothstep(0, 1.6, v)
            n['nail'] = e * smoothstep(.45, -.1, t - te); n['nailedge'] = e * smoothstep(te - 1.5, te - .9, t) * smoothstep(.45, -.1, t - te)
            n['lunula'] = e * smoothstep(1.0, .7, np.sqrt((u / (wn * .62)) ** 2 + ((t - t0) / (3.2 if not th else 4.2)) ** 2)) * (1 if th or T.name in ('Index', 'Middle') else .4)
            n['fold'] = np.maximum(gauss((s - 1) * wn - .1, .6) * smoothstep(-.8, .8, t - tb) * smoothstep(.8, -.5, t - te), gauss(t - tb + .15, .45) * smoothstep(1.1, .9, s)) * smoothstep(0, 1.6, v)
            n['under'] = gauss(t - te - .35, .45) * smoothstep(1.02, .8, s) * smoothstep(0, 1.6, v)
            for k in n: q = acc[k]; q[own] = n[k]
        for k in R: R[k][near] = acc[k]
    for f, (x, y, z, r) in {'I': (-28, 12, 86, 8.5), 'M': (-8.6, 16, 89, 9), 'R': (10.8, 14, 83.5, 8), 'L': (27.3, 9, 75, 7.5)}.items():
        R['knuckle'] = np.maximum(R['knuckle'], .95 * gauss(np.sqrt(((P - (x, y, z)) ** 2 * (1, .6, .8)).sum(1)), r))
    e = on(180, 36, -258); R['elbow'] = gauss(np.linalg.norm((P - e) * (1, 1, .7), axis=1), 24)
    return R

def micro(P, back, nail):
    """height in mm of the fine relief: a net of tiny furrows, stretched along the limb; coarser and lined on the palm"""
    warp = np.stack([vnoise(P / 3.1, 5 + i) for i in range(3)], 1) * .35
    f1, f2, _ = worley(P * (1 / 1.05, 1 / 1.05, 1 / 1.45) + warp, 1); h1 = -np.exp(-((f2 - f1) / .13))
    g1, g2, _ = worley(P * (1 / 2.6, 1 / 2.6, 1 / 3.1) + warp * 1.3, 11); h2 = -np.exp(-((g2 - g1) / .09))
    p1, p2, _ = worley(P * (1 / 1.9, 1 / 1.9, 1 / 3.6) + warp * 1.6, 21); h3 = -np.exp(-((p2 - p1) / .10))
    h = back * (.036 * h1 + .044 * h2) + (1 - back) * (.045 * h3 + .018 * h1)
    ridges = .0035 * np.sin(P[:, 0] * 5.2 + .8 * vnoise(P / 2.5, 40))                      # faint lines along a nail
    return h * (1 - nail) + ridges * nail

def work(P, N):
    n = len(P); out = np.zeros((n, 16), np.float32)
    S, ok = A.project_along(P, N, 3, 2.6, 3.0, 15)
    S = np.where(ok[:, None], S, P)
    g = A.grad(S, 3, .14)[1]; G = nrm(g)
    bad = (G * N).sum(1) < .25; G[bad] = N[bad]
    R = regions(S)
    # back of the hand / outside against palm side, by the way the skin faces (the palm-coloured skin stops at the wrist)
    pal = smoothstep(.25, -.45, N[:, 1]) * smoothstep(-6, 10, S[:, 2]); 
    for T in A.fingers.values(): pass
    th = A.thumb; q = th(S, 0) < 3
    if q.any():
        t, u, v = th.local(S[q]); pal[q] = np.where(t > 38, smoothstep(2.5, -3.5, v), pal[q])
    back = 1 - pal; nail = R['nail']
    e = .10; h0 = micro(S, back, nail); dg = np.stack([(micro(S + np.eye(3)[i] * e, back, nail) - h0) / e for i in range(3)], 1)
    dg -= (dg * G).sum(1, keepdims=True) * G; Nd = nrm(G - dg * 1.0)
    sc = scar(S)
    # openness: how far the surface stays away as one walks out along the normal
    ao = np.zeros(n)
    for d, w in ((1.2, .22), (3, .28), (6, .28), (11, .22)): ao += w * np.clip(A(S + G * d, 2) / d, 0, 1)
    cav = np.clip((A(S + G * .9, 3) / .9), 0, 1.3)            # below 1 in a crease
    cav2 = np.clip(-(A(S - G * .9, 3) / .9), 0, 1.3)
    vein = np.clip(A.vein_height(S) / .36, 0, 1)
    out[:, 0:3] = Nd; out[:, 3] = ao; out[:, 4] = cav; out[:, 5] = pal; out[:, 6] = R['knuckle']; out[:, 7] = R['tip']; out[:, 8] = nail
    out[:, 9] = R['nailedge']; out[:, 10] = np.maximum(R['fold'], R['under']); out[:, 11] = R['lunula']; out[:, 12] = vein; out[:, 13] = sc; out[:, 14] = R['elbow']; out[:, 15] = h0
    extra = np.stack([fbm(S, 26, 100), fbm(S, 7, 120), fbm(S, 1.8, 140, 2), R['joint_p'], worley(S / 6.5, 60)[2] * smoothstep(.13, .05, worley(S / 6.5, 60)[0])], 1).astype(np.float32)
    return np.hstack([out, extra])

if __name__ == '__main__':
    D = np.load(sys.argv[1]); o = []
    for i in range(0, len(D), 60000): o.append(work(D[i:i + 60000, :3].astype(float), D[i:i + 60000, 3:6].astype(float)))
    np.save(sys.argv[2], np.vstack(o))
