"""DUNGEON first-person arms: the anatomy (an implicit surface), the game topology wrapped on it, skeleton and weights.

Everything here is authored for the RIGHT arm, in millimetres, with the wrist joint at the origin:
  +z = towards the fingertips, +y = back of the hand (up, palm down), -x = thumb side.
build.py turns this into both arms in Unity space.
"""
import os
import numpy as np

# ------------------------------------------------------------------ small maths
def nrm(v):
    v = np.asarray(v, float)
    return v / np.maximum(np.linalg.norm(v, axis=-1, keepdims=True), 1e-12)

def smoothstep(a, b, x):
    x = np.clip((x - a) / (b - a), 0, 1)
    return x * x * (3 - 2 * x)

def gauss(x, w):
    return np.exp(-(x / w) ** 2)

def smin(a, b, k):
    h = np.maximum(k - np.abs(a - b), 0) / k
    return np.minimum(a, b) - h * h * k * .25

def smax(a, b, k):
    return -smin(-a, -b, k)

def pchip(xs, ys, x):
    """Monotone cubic through (xs, ys): no overshoot between stations."""
    xs = np.asarray(xs, float); ys = np.asarray(ys, float)
    h = np.diff(xs); d = np.diff(ys) / h
    m = np.zeros_like(ys)
    m[0], m[-1] = d[0], d[-1]
    for i in range(1, len(xs) - 1):
        if d[i - 1] * d[i] > 0:
            w1 = 2 * h[i] + h[i - 1]; w2 = h[i] + 2 * h[i - 1]
            m[i] = (w1 + w2) / (w1 / d[i - 1] + w2 / d[i])
    x = np.clip(x, xs[0], xs[-1])
    i = np.clip(np.searchsorted(xs, x, side='right') - 1, 0, len(xs) - 2)
    s = (x - xs[i]) / h[i]
    return ((1 + 2 * s) * (1 - s) ** 2 * ys[i] + s * (1 - s) ** 2 * h[i] * m[i]
            + s * s * (3 - 2 * s) * ys[i + 1] + s * s * (s - 1) * h[i] * m[i + 1])

BIG = 500.0

class Tube:
    """A limb: a curve with a cross-section (half width, height above, depth below, squareness) given at stations."""
    def __init__(self, pts, up, st, w, ht=None, hb=None, n=2.0, cap=(6, 6), samples=40, smooth=0, detail=None, capA=None):
        self.capA = cap[0] if capA is None else capA
        pts = np.asarray(pts, float)
        seg = np.linalg.norm(np.diff(pts, axis=0), axis=1)
        L = np.concatenate([[0], np.cumsum(seg)])
        self.len = L[-1]
        t = np.linspace(0, self.len, samples)
        C = np.stack([np.interp(t, L, pts[:, i]) for i in range(3)], 1)
        if smooth > 0:
            K = gauss(t[:, None] - t[None], smooth); K /= K.sum(1, keepdims=True)
            m = np.minimum(t, self.len - t); keep = 1 - smoothstep(0, smooth * 2, m)
            C = C * keep[:, None] + (K @ C) * (1 - keep[:, None])
        T = nrm(np.gradient(C, axis=0))
        up = np.asarray(up, float)
        if up.ndim == 2:
            us = np.linspace(0, self.len, len(up)) if up.shape[1] == 3 else None
            U0 = np.stack([np.interp(t, us, up[:, i]) for i in range(3)], 1)
        else:
            U0 = np.repeat(up[None], samples, 0)
        D = nrm(U0 - (U0 * T).sum(1, keepdims=True) * T)
        self.t, self.C, self.T, self.D, self.U = t, C, T, D, np.cross(D, T)
        ht = w if ht is None else ht; hb = ht if hb is None else hb
        self.tt = np.linspace(st[0], st[-1], 500)
        self.w, self.ht, self.hb = [pchip(st, a, self.tt) for a in (w, ht, hb)]
        self.n = np.full(500, n) if np.isscalar(n) else pchip(st, n, self.tt)
        self.cap = cap
        self.detail = detail
        r = max(self.w.max(), self.ht.max(), self.hb.max())
        self.lo = C.min(0) - r; self.hi = C.max(0) + r

    def local(self, P):
        """-> t along the curve, u across, v towards the back, for every point."""
        g = np.empty((len(P), len(self.t))); d2 = np.empty_like(g)
        for j in range(len(self.t)):
            q = P - self.C[j]
            g[:, j] = q @ self.T[j]; d2[:, j] = (q * q).sum(1)
        j = d2.argmin(1); r = np.arange(len(P))
        a = np.where(g[r, j] >= 0, j, j - 1); a = np.clip(a, 0, len(self.t) - 2); b = a + 1
        ga, gb = g[r, a], g[r, b]
        den = ga - gb
        lam = np.where(np.abs(den) > 1e-9, ga / np.where(np.abs(den) > 1e-9, den, 1), 0)
        inside = (ga >= 0) & (gb <= 0)
        lam = np.where(inside, lam, np.where(ga < 0, 0, 1))
        extra = np.where(ga < 0, ga, np.where(gb > 0, gb, 0))
        lam_ = lam[:, None]
        q = P - (self.C[a] * (1 - lam_) + self.C[b] * lam_)
        D = self.D[a] * (1 - lam_) + self.D[b] * lam_
        U = self.U[a] * (1 - lam_) + self.U[b] * lam_
        t = self.t[a] + lam * (self.t[b] - self.t[a]) + extra
        return t, (q * U).sum(1), (q * D).sum(1)

    def prof(self, t):
        f = lambda a: np.interp(t, self.tt, a)
        return f(self.w), f(self.ht), f(self.hb), f(self.n)

    def at(self, t):
        f = lambda A: np.array([np.interp(t, self.t, A[:, i]) for i in range(3)])
        c = f(self.C)
        if t > self.len: c = c + self.T[-1] * (t - self.len)
        if t < 0: c = c + self.T[0] * t
        return c, nrm(f(self.T)), nrm(f(self.D)), nrm(f(self.U))

    def raw(self, P, level=2):
        t, u, v = self.local(P)
        w, ht, hb, n = self.prof(t)
        h = np.where(v > 0, ht, hb)
        dA = np.maximum(self.capA - t, 0); dB = np.maximum(t - (self.len - self.cap[1]), 0)
        dt = np.where(dA > 0, dA / max(self.cap[0], 1e-6), dB / max(self.cap[1], 1e-6))
        dl = np.where(dA > 0, dA, dB)
        q = np.sqrt((np.abs(u / w) ** n + np.abs(v / h) ** n) ** (2 / n) + dt * dt)
        R = np.sqrt(u * u + v * v + dl * dl)
        f = np.where(q > 1e-4, R * (1 - 1 / np.maximum(q, 1e-4)), -np.minimum(w, h))
        if self.detail is not None and level > 0:
            f = f + self.detail(t, u, v, w, h, level)
        return f

    def __call__(self, P, level=2, margin=22):
        m = ((P > self.lo - margin) & (P < self.hi + margin)).all(1)
        out = np.full(len(P), BIG)
        if m.any(): out[m] = self.raw(P[m], level)
        return out

def tri_sheet(P, a, b, c, r):
    """Rounded triangular sheet (the skin between thumb and index)."""
    a, b, c = map(lambda q: np.asarray(q, float), (a, b, c))
    ba, cb, ac = b - a, c - b, a - c
    pa, pb, pc = P - a, P - b, P - c
    n = np.cross(ba, ac)
    s = (np.sign(pa @ np.cross(ba, n)) + np.sign(pb @ np.cross(cb, n)) + np.sign(pc @ np.cross(ac, n)))
    def e(p, d): return ((p - d * np.clip((p @ d) / (d @ d), 0, 1)[:, None]) ** 2).sum(1)
    edge = np.minimum(np.minimum(e(pa, ba), e(pb, cb)), e(pc, ac))
    face = (pa @ n) ** 2 / (n @ n)
    return np.sqrt(np.where(s < 2, edge, face)) - r

def poly_dist(P, pts):
    pts = np.asarray(pts, float); best = np.full(len(P), 1e9)
    for a, b in zip(pts[:-1], pts[1:]):
        ab = b - a
        s = np.clip(((P - a) @ ab) / (ab @ ab), 0, 1)
        best = np.minimum(best, ((P - a - s[:, None] * ab) ** 2).sum(1))
    return np.sqrt(best)

def catmull(pts, n=10):
    p = np.asarray(pts, float); p = np.vstack([2 * p[0] - p[1], p, 2 * p[-1] - p[-2]])
    out = []
    for i in range(1, len(p) - 2):
        for s in np.linspace(0, 1, n, endpoint=False):
            out.append(.5 * (2 * p[i] + (p[i + 1] - p[i - 1]) * s + (2 * p[i - 1] - 5 * p[i] + 4 * p[i + 1] - p[i + 2]) * s * s
                             + (3 * p[i] - p[i - 1] - 3 * p[i + 1] + p[i + 2]) * s ** 3))
    out.append(p[-2]); return np.array(out)

# ------------------------------------------------------------------ skeleton (joint centres)
FOREARM, UPPER = 255.0, 285.0
FN = ['Index', 'Middle', 'Ring', 'Little']
#          knuckle joint          phalanges        splay  roll  size
FINGER = {'Index':  ((-28.5, 1.5, 86.0), (41.0, 25.0, 23.0), -5.0, -8.0, 1.00),
          'Middle': ((-8.5, 3.6, 89.0),  (45.0, 28.0, 24.0), -.5, -1.0, 1.035),
          'Ring':   ((11.0, 2.4, 83.5),  (41.5, 26.5, 24.0), 4.0, 6.0, .965),
          'Little': ((28.0, -1.5, 75.0), (33.0, 19.0, 21.5), 10.0, 14.0, .86)}
BEND = 10.0
THUMB_CMC = np.array([-20.0, -7.0, 13.0])
THUMB_LEN = (45.0, 32.0, 28.0)
THUMB_DIR = [(-.60, -.28, .75), (-.50, -.25, .83), (-.40, -.27, .875)]
THUMB_ROLL = 62.0

def finger_joints(name):
    (mcp, L, splay, roll, _) = FINGER[name]
    a = np.radians(splay); pts = [np.array(mcp)]; ph = 0
    for l in L:
        ph += np.radians(BEND)
        d = np.array([np.sin(a) * np.cos(ph), -np.sin(ph), np.cos(a) * np.cos(ph)])
        pts.append(pts[-1] + d * l)
    r = np.radians(roll)
    side = np.array([np.cos(a), 0, -np.sin(a)])
    d0 = nrm(pts[1] - pts[0]); up0 = np.cross(d0, side)
    up = up0 * np.cos(r) + side * np.sin(r)
    return pts, up

def thumb_joints():
    pts = [THUMB_CMC.copy()]
    for d, l in zip(THUMB_DIR, THUMB_LEN): pts.append(pts[-1] + nrm(d) * l)
    r = np.radians(THUMB_ROLL)
    return pts, np.array([-np.sin(r), np.cos(r), -.25])

# ------------------------------------------------------------------ digits
def nail_detail(t, u, v, w, t0, t1, wn, level, L):
    """Nail plate, its folds and the free edge, as an offset of the finger's skin (negative = outwards)."""
    s = np.abs(u) / wn
    top = smoothstep(0, 2.0, v)
    # rounded lunula end: the plate starts further back in its middle
    tb = t0 + 1.8 * s ** 2
    t1 = t1 - 2.6 * np.minimum(s, 1.1) ** 2.5             # rounded free edge
    inside = smoothstep(-.35, .35, t - tb) * smoothstep(.35, -.35, (s - 1) * wn) * top
    grow = smoothstep(t0 + 5, t1, t)
    edge = smoothstep(.5, -.3, t - t1)
    d = -inside * edge * (.22 + .40 * grow)
    rim = gauss((s - 1) * wn, .55) * smoothstep(-1.2, .8, t - tb) * smoothstep(1.0, -1.5, t - t1 + 1)
    back = gauss(t - tb, .5) * smoothstep(1.15, .9, s)
    d = d + .24 * np.maximum(rim, back) * top
    d = d - .30 * gauss(t - tb + 1.7, 1.3) * smoothstep(1.5, .7, s) * top                      # skin fold behind the plate
    d = d - .22 * gauss((s - 1) * wn - 1.2, 1.0) * smoothstep(-1, 3, t - tb) * smoothstep(0, -4, t - t1) * top
    under = gauss(t - t1 - .35, .5) * smoothstep(1.05, .85, s) * top
    return d + .5 * under

def finger_tube(name):
    pts, up = finger_joints(name); (_, L, _, _, k) = FINGER[name]
    a, b, c = L[0], L[0] + L[1], sum(L)
    st = [-10, 0, .33 * a, .62 * a, a - 6, a, a + 6, a + .55 * L[1], b - 4, b, b + 5, b + .52 * L[2], c - 5, c]
    w  = [9.4, 9.7, 9.3, 8.55, 8.85, 9.45, 8.85, 7.95, 7.9, 8.3, 7.95, 7.75, 6.75, 5.4]
    ht = [8, 8.6, 8.2, 7.6, 8.1, 8.6, 7.9, 6.8, 6.8, 7.05, 6.2, 5.4, 4.9, 4.4]
    hb = [9, 9.6, 10.0, 9.4, 8.6, 8.2, 8.5, 8.7, 7.8, 7.4, 8.1, 8.6, 7.7, 6.4]
    n  = [2.2, 2.2, 2.2, 2.25, 2.3, 2.35, 2.3, 2.25, 2.3, 2.3, 2.3, 2.3, 2.25, 2.2]
    w, ht, hb = [[q * k for q in A] for A in (w, ht, hb)]
    t0, t1, wn = c - 13.2 * k, c - .9, 5.7 * k
    def det(t, u, v, w_, h_, level):
        d = nail_detail(t, u, v, w_, t0, t1, wn, level, c)
        dor = smoothstep(-1, 4, v); pal = smoothstep(1, -4, v)
        s = u / w_
        # back of the middle joint: an oval of cross wrinkles over a loose fold
        amp = .26 if level > 1 else .12
        for o, g in ((-4.6, .55), (-2.3, .9), (.1, 1.0), (2.5, .85), (4.7, .5)):
            d = d + amp * g * gauss(t - a - o - .9 * np.sign(o) * s * s * 1.6, .55) * dor * smoothstep(1.0, .35, np.abs(s))
        for o, g in ((-1.6, .8), (.4, 1.0), (2.2, .6)):
            d = d + amp * .62 * g * gauss(t - b - o + .5 * s * s, .45) * dor * smoothstep(.95, .3, np.abs(s))
        # flexion creases on the palm side, running up round the sides
        side = smoothstep(3.0, -4.5, v)
        wob = .35 * np.sin(u * .9 + a)
        d = d + .42 * gauss(t - a + .9 - 1.6 * s * s - wob, .85) * side + .26 * gauss(t - a - 1.7 - 1.0 * s * s + wob, .6) * side - .2 * gauss(t - a - .4, 1.0) * side
        d = d + .36 * gauss(t - b + .3 - 1.4 * s * s + wob, .75) * side + .14 * gauss(t - b - 2.0 - 1.2 * s * s - wob, .5) * side
        d = d + .36 * gauss(t - .47 * a - 1.5 * s * s + wob, .95) * pal + .18 * gauss(t - .47 * a + 2.8 - 1.5 * s * s - wob, .7) * pal
        return d
    T = Tube(pts, up, st, w, ht, hb, n, cap=(15, 9.0 * k), samples=64, smooth=3.0, detail=det, capA=5)
    T.joints = [0, a, b, c]; T.nail = (t0, t1, wn); T.name = name
    return T

def thumb_tube():
    pts, up = thumb_joints(); L = THUMB_LEN
    a, b, c = L[0], L[0] + L[1], sum(L)
    st = [0, 14, 28, a - 6, a, a + 6, a + 15, b - 6, b, b + 6, b + 14, c - 6, c]
    w  = [9, 10.5, 11, 11.2, 11.6, 10.9, 9.6, 10.0, 10.7, 10.6, 10.7, 9.6, 8.4]
    ht = [7, 8.5, 9, 10.0, 10.4, 9.5, 8.2, 8.6, 9.0, 7.9, 6.7, 5.9, 5.2]
    hb = [8, 11, 12, 11.4, 10.8, 10.7, 10.6, 9.6, 9.1, 10.0, 10.7, 9.4, 7.6]
    t0, t1, wn = c - 16, c - 1.0, 7.4
    def det(t, u, v, w_, h_, level):
        d = nail_detail(t, u, v, w_, t0, t1, wn, level, c)
        dor = smoothstep(-1, 4, v); s = u / w_
        amp = .26 if level > 1 else .12
        for o, g in ((-3.6, .5), (-1.5, .9), (.7, 1.0), (2.9, .7)):
            d = d + amp * g * gauss(t - b - o - .6 * np.sign(o) * s * s, .55) * dor * smoothstep(1.0, .35, np.abs(s))
        side = smoothstep(3.0, -4.5, v)
        d = d + .42 * gauss(t - b + .3 - .8 * s * s, .8) * side + .3 * gauss(t - b - 2.4 - .8 * s * s, .6) * side
        d = d + .32 * gauss(t - a - 3.0 - .8 * s * s, .9) * side + .16 * gauss(t - a + .4 - .8 * s * s, .7) * side
        return d
    T = Tube(pts, up, st, w, ht, hb, 2.2, cap=(6, 7.6), samples=64, smooth=4.0, detail=det)
    T.joints = [0, a, b, c]; T.nail = (t0, t1, wn); T.name = 'Thumb'
    return T

# ------------------------------------------------------------------ the whole arm
PSI = 35.0     # the elbow's pit looks up and inwards by this much when the palm is down
def arm_dir(deg, z=None):
    """Direction in the elbow's own frame: 0 = pit of the elbow, 90 = outer side, 180 = point of the elbow, 270 = inner side."""
    a = np.radians(deg - PSI)
    return np.array([np.sin(a), np.cos(a), 0])

def on(deg, r, z):
    p = arm_dir(deg) * r; p[2] = z; return p

class Arm:
    def __init__(self, calm=True):
        self.calm = None
        # --- the core: one long tube from the shoulder into the hand
        z  = [-690, -600, -540, -470, -400, -330, -285, -255, -225, -185, -140, -100, -60, -30, -10, 6, 22, 45, 68, 97]
        cx = [0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, .3, 1.0, .5, -.5, -1.5]
        cy = [0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, .5, 1.5, 2.5, 3.2, 3.0]
        w  = [47, 47, 45.5, 41, 38, 34.5, 33.5, 34.5, 34.5, 34.5, 32, 28, 25.3, 25.4, 27.2, 29.0, 31.2, 34, 36.5, 36.5]
        ht = [47, 47, 45.5, 41, 37, 33.5, 31.5, 30.5, 31.0, 31.5, 28, 23.0, 19.3, 18.0, 17.8, 17.3, 15.6, 12.6, 10.4, 8.4]
        hb = [47, 47, 45.5, 41, 37, 33, 31, 31, 31, 31.5, 28.5, 23.5, 19.6, 18.2, 18.2, 17.8, 17.0, 14.8, 12.8, 11.5]
        n  = [2, 2, 2, 2, 2, 2.05, 2.1, 2.1, 2.05, 2.05, 2.05, 2.1, 2.2, 2.3, 2.3, 2.3, 2.35, 2.5, 2.6, 2.6]
        zz = np.linspace(z[0], z[-1], 120)
        P = np.stack([pchip(z, cx, zz), pchip(z, cy, zz), zz], 1)
        psi = np.radians(PSI) * smoothstep(-20, -190, zz)
        up = np.stack([-np.sin(psi), np.cos(psi), np.zeros_like(psi)], 1)
        self.core = Tube(P, up, [q - z[0] for q in z], w, ht, hb, n, cap=(0, 20), samples=130)
        M = self.muscles = []
        def add(name, pts, up, w, h, k, cap=8, st=None, hb=None, n=2.0, samples=26):
            pts = catmull(pts, 8); L = np.linalg.norm(np.diff(pts, axis=0), axis=1).sum()
            st_ = np.linspace(0, L, len(w)) if st is None else [s * L for s in st]
            M.append((name, Tube(pts, up, st_, w, h, hb, n, cap=(cap, cap), samples=samples), k))
        o = on
        # --- upper arm
        add('biceps', [o(5, 14, -478), o(4, 22, -430), o(2, 25, -380), o(0, 22, -325), o(-6, 16, -282), o(-10, 12, -252)], arm_dir(0),
            [12, 21, 25, 21, 10, 5], [11, 18, 21, 17, 9, 6], 9)
        add('brachialis_o', [o(62, 24, -400), o(58, 28, -345), o(50, 25, -292), o(30, 16, -250)], arm_dir(60), [8, 13, 12, 6], [6, 11, 10, 6], 10)
        add('brachialis_i', [o(-62, 22, -390), o(-62, 26, -340), o(-55, 22, -290)], arm_dir(-60), [8, 11, 8], [6, 9, 7], 10)
        add('triceps_lat', [o(125, 24, -505), o(132, 29, -440), o(140, 30, -390), o(155, 24, -330)], arm_dir(135), [12, 20, 18, 9], [10, 16, 14, 7], 9)
        add('triceps_long', [o(215, 22, -510), o(222, 29, -430), o(218, 29, -375), o(205, 24, -318)], arm_dir(215), [12, 21, 19, 9], [10, 17, 15, 7], 9)
        add('triceps_tendon', [o(180, 25, -380), o(180, 26, -320), o(180, 26, -272)], arm_dir(180), [15, 13, 10], [6, 6, 6], 9)
        add('deltoid', [o(75, 22, -660), o(78, 31, -545), o(82, 28, -455), o(85, 22, -420)], arm_dir(80), [30, 26, 14, 6], [20, 18, 10, 5], 14)
        # --- elbow
        add('olecranon', [o(180, 21, -276), o(180, 25, -262), o(178, 22, -240)], arm_dir(180), [9, 10, 8], [8, 10, 8], 13)
        add('epi_medial', [o(262, 26, -270), o(262, 29, -260), o(256, 26, -248)], arm_dir(262), [8, 8.5, 7], [7, 8, 6], 13)
        add('epi_lateral', [o(100, 24, -272), o(100, 26, -260), o(100, 23, -244)], arm_dir(100), [8, 9, 8], [7, 8, 7], 14)
        # --- forearm: thumb-side mass (brachioradialis and the long wrist extensors), over the top to the thumb side of the wrist
        add('brachiorad', [o(82, 22, -312), o(74, 28, -270), o(58, 32, -228), o(36, 32, -180), (-13, 25, -130), (-17.5, 12.5, -85), (-19, 5, -40), (-20.5, 1, -8)],
            [nrm(arm_dir(75)), nrm(arm_dir(62)), nrm(arm_dir(45)), (-.6, .8, 0), (-.85, .5, 0), (-1, .2, 0)],
            [6, 11, 14, 13.5, 10, 6.5, 5, 5], [5, 10, 12.5, 11.5, 8, 5.5, 4.5, 4.5], 9, samples=40)
        add('ecr', [o(94, 22, -275), o(84, 30, -225), o(68, 30, -175), (6, 25, -125), (-4, 17.5, -75), (-9, 14, -25), (-12, 12, 4)],
            [nrm(arm_dir(90)), nrm(arm_dir(75)), (.4, .9, 0), (0, 1, 0), (-.2, 1, 0)], [7, 13, 13, 9, 5, 4, 3.5], [6, 10, 10.5, 7, 4.5, 4, 3.5], 8, samples=36)
        add('ext_dig', [o(112, 23, -262), o(114, 30, -210), (27, 13, -160), (19, 18, -110), (9, 17.5, -55), (3, 15.5, -8), (2, 14.5, 14)],
            [nrm(arm_dir(112)), (.85, .4, 0), (.5, .85, 0), (.2, 1, 0), (0, 1, 0)], [7, 12, 13, 10, 7.5, 6.5, 6], [6, 9.5, 9.5, 7, 4.5, 3.8, 3.5], 8, samples=36)
        add('ulna_edge', [o(178, 24, -238), o(166, 28, -190), (23.5, -16, -140), (22, -8, -90), (20.8, 2, -45), (20.5, 6.5, -18)],
            [nrm(arm_dir(175)), (.6, -.8, 0), (.95, -.3, 0), (1, .2, 0)], [7, 7, 6.5, 6, 6, 6], [6, 6, 5.5, 5, 5.5, 6], 9, samples=32)
        # flexor mass, inner and under side
        add('flexor_a', [o(258, 25, -262), o(250, 32, -215), o(238, 33, -170), (-3, -26, -122), (-3, -18, -75), (-3, -14.5, -30)],
            [nrm(arm_dir(255)), nrm(arm_dir(240)), (-.2, -1, 0), (0, -1, 0)], [8, 17, 17, 13, 8, 7], [7, 12.5, 12.5, 9, 5, 4], 9, samples=36)
        add('flexor_b', [o(266, 25, -258), o(272, 32, -215), o(272, 32, -170), (-22, -13, -120), (-17, -12, -75), (-12, -12, -30)],
            [nrm(arm_dir(268)), nrm(arm_dir(270)), (-.8, -.5, 0), (-.5, -.8, 0)], [8, 14, 13.5, 10, 7, 5], [6, 11, 10.5, 7.5, 5, 4], 9, samples=36)
        add('fcu', [o(236, 24, -258), o(218, 30, -205), o(206, 31, -160), (13, -23, -110), (17, -15.5, -60), (19, -11, -14)],
            [nrm(arm_dir(230)), nrm(arm_dir(212)), (.4, -.9, 0), (.6, -.8, 0)], [7, 12, 12, 9, 5.5, 4], [6, 9.5, 9.5, 7, 4.5, 4], 9, samples=36)
        # --- wrist
        add('ulna_head', [(19.0, 6.5, -30), (20.8, 9.0, -17), (19.8, 7.5, -4)], (.6, .8, 0), [6.5, 8.6, 7], [5, 6.6, 5], 9, cap=8)
        add('radial_styloid', [(-18, 2, -28), (-21.0, 1, -10), (-21.5, 0, 6)], (-1, .2, 0), [8, 8.5, 7], [5, 6, 5], 8, cap=6)
        for nme, x0, x1, r in (('fcr_tendon', -9, -10.5, 2.3), ('pl_tendon', -2.5, -3.0, 2.1), ('fcu_tendon', 17, 19, 2.6)):
            add(nme, [(x0, -16.5 if x0 < 10 else -13.5, -72), (x1, -17.2 if x0 < 10 else -13.8, -30), (x1, -17.0 if x0 < 10 else -13.4, 3)], (0, -1, 0), [r * .8, r, r * .9], [r * .7, r, r * .7], 5.0, cap=9)
        # --- the hand's block: pads of the palm
        add('thenar', [(-14, -11, 8), (-22, -14.5, 22), (-32, -16.5, 36), (-42, -17.5, 49)], (-.35, -1, 0), [10, 14, 14, 10], [7, 10.5, 10.5, 8], 9, cap=8)
        add('hypothenar', [(17, -8, 4), (22, -11, 20), (25.5, -10.5, 40), (28, -7.5, 60)], (.35, -1, 0), [9, 12, 11.5, 9], [7, 10, 9.5, 7], 9, cap=8)
        add('pads', [(-30, -6.5, 80), (-9, -5.5, 85), (11, -6, 80), (29, -8, 70)], (0, -1, 0), [9, 9.5, 9.5, 8.5], [7.5, 8, 7.5, 6.5], 8, cap=7)
        add('mc5_edge', [(23, 0, 8), (28.5, -1, 38), (33, -1.5, 68)], (1, 0, 0), [8, 8, 8], [5, 5.5, 5], 10)
        # --- back of the hand: knuckles, tendons over the metacarpals
        kn = {'Index': (-28, 7.0, 84.5, 7.6), 'Middle': (-8.6, 9.6, 87.5, 8.1), 'Ring': (10.8, 8.2, 82, 7.3), 'Little': (27.3, 4.4, 73.5, 6.6)}
        for f, (x, y, zc, r) in kn.items():
            add('knuckle' + f, [(x, y - 1.6, zc - 9), (x, y, zc - 1), (x, y - 1.0, zc + 6)], (0, 1, 0), [r * .75, r, r * .8], [r * .65, r * .86, r * .65], 5.5, cap=6)
        for f, x0, x1, y1, z1, r in (('Index', -7, -27, 11.8, 78, 1.8), ('Middle', -2, -8.4, 14.2, 81, 2.1), ('Ring', 3, 10.6, 13.0, 75, 1.9), ('Little', 8, 26.6, 8.4, 67, 1.6)):
            xm = x0 + (x1 - x0) * .52
            ym = 16.0 - .010 * xm * xm * .9
            add('tendon' + f, [(x0, 15.6, 12), (xm, ym - .6, 44), (x1, y1 - .4, z1)], (0, 1, 0), [r, r, r * 1.15], [r * .85, r, r * .9], 5.0, cap=6)
        # first back muscle between thumb and index
        add('interosseous', [(-22, 3, 28), (-28.5, 4.0, 46), (-31, 3.5, 64), (-31, 3.0, 78)], (-.6, .8, 0), [6, 9, 8, 5], [5, 7.5, 6.5, 4], 10, cap=7)
        # --- digits and webs
        self.fingers = {f: finger_tube(f) for f in FN}
        self.thumb = thumb_tube()
        self.webs = []
        for (f, g), zw, yw in ((('Index', 'Middle'), 101.5, -2.5), (('Middle', 'Ring'), 101.0, -2.6), (('Ring', 'Little'), 92.5, -5.0)):
            a, b = self.fingers[f], self.fingers[g]
            def mid(z_):
                pa = self._atz(a, z_); pb = self._atz(b, z_)
                return (pa + pb) / 2
            p0, p1 = mid(zw - 22), mid(zw)
            p1[1] += yw * .5
            self.webs.append(Tube([p0, (p0 + p1) / 2, p1], (0, 1, 0), [0, 8, 15, 22], [6, 5.5, 5, 4.5], [8.5, 6.6, 4.2, 2.2], [9.5, 9, 8, 6.5], 2.2, cap=(5, 4.5), samples=12))
        self.creases = [  # palm lines: polyline (x, z), depth, width
            (catmull([(-8, 18), (-15, 32), (-17, 48), (-24, 62), (-38, 70)]), .85, 1.6),
            (catmull([(-38, 71), (-20, 70), (0, 62), (20, 49), (27, 42)]), .5, 1.25),
            (catmull([(35, 58), (20, 66), (4, 72), (-8, 82), (-15, 92)]), .58, 1.25),
            (catmull([(-20, 5), (-6, 3.5), (8, 3.5), (21, 6)]), .34, 1.0),
            (catmull([(-21, -4), (-6, -6), (8, -6), (22, -3)]), .22, .9)]
        self.dorsal = [(catmull([(-22, 0), (-6, 4), (8, 4), (20, 0)]), .07, 1.3), (catmull([(-21, -7), (-6, -4), (8, -4), (18, -8)]), .05, 1.2)]
        if calm: self.calm = self.calm_table()

    @staticmethod
    def _atz(T, z):
        i = np.interp(z, T.C[:, 2], np.arange(len(T.t)))
        return np.array([np.interp(i, np.arange(len(T.t)), T.C[:, q]) for q in range(3)])

    # The limb from the shoulder to the root of the hand is a calmed copy of the muscles: radius round the axis, low-passed round the
    # limb (broad muscle forms stay, the long grooves between them go) and along it. Tendons survive only in the last 5 cm.
    TZ0, TDZ, TN = -696.0, 2.0, 128
    CALM = 1                       # raise when the shape below changes
    # What another hand (body.py) sets for itself: spacing of the rings about a joint, the thumb's first rings, where the fingers part.
    JK = 1.0; ROOT = (18, 22.5, 27, 31, 35)
    def base_z(self, f): return BASE_Z[f]
    def finger_joints(self, f): return finger_joints(f)
    def thumb_joints(self): return thumb_joints()
    def size(self, f): return FINGER[f][4]
    def calm_table(self):
        import hashlib, inspect
        key = hashlib.md5((inspect.getsource(Arm.__init__) + inspect.getsource(Arm.calm_table) + inspect.getsource(Tube)).encode()).hexdigest()[:10]
        path = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'forearm_table.npz')
        if os.path.exists(path):
            q = np.load(path)
            if str(q['key']) == key: return q['R'], q['S']
        z = np.arange(self.TZ0, 42, self.TDZ); a = np.arange(self.TN) / self.TN * 2 * np.pi
        Z, A_ = np.meshgrid(z, a, indexing='ij'); O = np.stack([0 * Z, 0 * Z, Z], -1).reshape(-1, 3); D = np.stack([np.sin(A_), np.cos(A_), 0 * Z], -1).reshape(-1, 3)
        R = np.concatenate([np.linalg.norm(cast(lambda p: self.body(p, 2), o, d, 4.0, 72.0, 30) - o, axis=1) for o, d in zip(np.array_split(O, 24), np.array_split(D, 24))]).reshape(Z.shape)
        m = np.arange(self.TN // 2 + 1)
        s = np.interp(z, [-690, -320, -285, -245, -215, -75, -45, -15, 8, 30], [2.2, 2.2, 3.0, 2.6, 1.05, 1.05, 2.4, 4.5, 8, 14])
        F = np.fft.rfft(R, axis=1) * np.exp(-np.maximum(m[None] - 2, 0) ** 2 / (2 * s[:, None] ** 2)); R = np.fft.irfft(F, self.TN, axis=1)
        sg = np.interp(z, [-690, -240, -200, -60, -35, 6, 26], [7, 7, 12, 12, 9, 8, 3]); K = np.exp(-(z[None] - z[:, None]) ** 2 / (2 * sg[:, None] ** 2)); K /= K.sum(1, keepdims=True)
        E = 2 * R[:1] - R[1:2]; R = K @ R
        R = R - (.9 * smoothstep(-235, -205, z) * smoothstep(-22, -50, z))[:, None]           # filled grooves must not push through the gloves and sleeves
        S = np.sqrt(1 + np.gradient(R, self.TDZ, axis=0) ** 2 + ((np.roll(R, -1, 1) - np.roll(R, 1, 1)) / (4 * np.pi / self.TN) / R) ** 2)
        np.savez(path, R=R, S=S, key=key); return R, S

    def calm_field(self, P):
        R, S = self.calm; r = np.linalg.norm(P[:, :2], axis=1); a = np.arctan2(P[:, 0], P[:, 1]) / (2 * np.pi) * self.TN; z = (P[:, 2] - self.TZ0) / self.TDZ
        ia, iz = np.floor(a).astype(int), np.floor(z).astype(int); fa, fz = a - ia, z - iz
        b = lambda t: ((1 - t) ** 3 / 6, (3 * t ** 3 - 6 * t * t + 4) / 6, (-3 * t ** 3 + 3 * t * t + 3 * t + 1) / 6, t ** 3 / 6)
        wa, wz = b(fa), b(fz); o = 0; n = len(R)
        for i in range(4):
            zi = np.clip(iz + i - 1, 0, n - 1)
            for j in range(4): o = o + wz[i] * wa[j] * R[zi, (ia + j - 1) % self.TN]
        sl = S[np.clip(iz, 0, n - 1), ia % self.TN]
        d = np.where(r < 6, 6 - o, r - o) / np.minimum(sl, 1.6)
        return np.maximum(d, self.TZ0 + 6 - P[:, 2])

    def body(self, P, level=2):
        if self.calm is None: return self.body_full(P, level)
        P = np.asarray(P, float); t = smoothstep(10, 30, P[:, 2]); d = np.empty(len(P)); a = t < 1; b = t > 0
        if a.any(): c = self.calm_field(P[a])
        if b.any(): f = self.body_full(P[b], level)
        if a.any(): d[a] = c * (1 - t[a])
        if b.any(): e = np.where(a, d, 0); e[b] += f * t[b]; d = e
        return d

    def body_full(self, P, level=2):
        """Everything but the digits, every muscle and tendon by itself."""
        d = self.core(P, level, 60)
        for _, m, k in self.muscles: d = smin(d, m(P, level), k)
        th = self.thumb
        near = ((P > np.array([-75, -50, 0])) & (P < np.array([10, 40, 110]))).all(1)
        if near.any():
            Q = P[near]
            s = tri_sheet(Q, (-23, -2, 24), (-49, -15.5, 50), (-32, .5, 75), 5.6)
            s2 = tri_sheet(Q, (-25, 3, 34), (-43, -9, 43), (-31, 4, 68), 6.0)
            d[near] = smin(d[near], smin(s, s2, 8), 14)
        return d

    def __call__(self, P, level=2, skip=()):
        P = np.asarray(P, float)
        d = self.body(P, level)
        near = P[:, 2] > -10
        if near.any():
            Q = P[near]; dn = d[near]
            for w in self.webs: dn = smin(dn, w(Q, level), 8)
            dn = smin(dn, self.thumb(Q, level), 9)
            f = np.full(len(Q), BIG)
            kf = .02 + 6 * smoothstep(110, 94, Q[:, 2])          # neighbours melt together behind the webs, stay apart beyond
            for n, t in self.fingers.items(): f = smin(f, t(Q, level), kf)
            dn = smin(dn, f, 8)
            m = (Q[:, 2] < 100)
            if m.any():
                q = Q[m]; add = np.zeros(len(q))
                pal = smoothstep(0, -8, q[:, 1]); dor = smoothstep(4, 10, q[:, 1])
                amp = 1.0 if level > 1 else .6
                q2 = q[:, [0, 2]] + .5 * np.sin(q[:, [2, 0]] * np.array([.21, .27]) + 1) + .16 * np.sin(q[:, [2, 0]] * np.array([.9, .7]))
                for pl, dep, wd in self.creases: add += amp * dep * gauss(poly_dist(q2, pl), wd) * pal * smoothstep(0, 13, np.linalg.norm(q2 - pl[0], axis=1)) ** .6 * smoothstep(0, 13, np.linalg.norm(q2 - pl[-1], axis=1)) ** .6
                for pl, dep, wd in self.dorsal: add += amp * dep * gauss(poly_dist(q2, pl), wd) * dor
                dn[m] += add
            d[near] = dn
        if level >= 3: d = d - self.vein_height(P)
        return d

    # veins: back of the hand in (x, z), forearm in (degrees round the arm from straight up, z); radius in mm
    VEIN_H = [([(-18, 80), (-19, 66), (-15, 50), (-17, 34), (-21, 16), (-20, -4)], 1.3), ([(1, 80), (0, 68), (-4, 58), (-15, 50)], 1.0), ([(1, 70), (7, 58), (15, 48)], .9),
              ([(19, 74), (19, 62), (15, 48), (17, 32), (13, 14), (12, -6)], 1.25), ([(15, 48), (4, 38), (-3, 24), (-15, 16)], .8), ([(-37, 46), (-30, 36), (-19, 25)], .8)]
    VEIN_A = [([(-49, -2), (-52, -30), (-46, -62), (-38, -95), (-44, -130), (-34, -170), (-30, -215), (-26, -262)], 1.45), ([(34, -4), (28, -34), (12, -60), (4, -92), (-14, -118), (-40, -140)], 1.1),
              ([(28, -34), (44, -70), (50, -110), (62, -150)], .9), ([(188, -8), (186, -40), (196, -80), (188, -125), (206, -175), (225, -225), (262, -262)], 1.0), ([(210, -30), (222, -70), (206, -110), (188, -125)], .7),
              ([(-26, -262), (-38, -300), (-20, -350), (-12, -420)], 1.3)]
    def vein_height(self, P):
        h = np.zeros(len(P)); wob = .55 * np.sin(P[:, 2] * .085 + P[:, 0] * .06) + .2 * np.sin(P[:, 2] * .23 + 1)
        m = (P[:, 2] > -8) & (P[:, 2] < 90) & (P[:, 1] > 3)
        if m.any():
            q = np.stack([P[m, 0] + wob[m], P[m, 2]], 1); d = np.zeros(m.sum())
            for pl, r in self.VEIN_H: d = np.maximum(d, .25 * r * gauss(poly_dist(q, catmull(pl)), 1.55 * r) * smoothstep(0, 16, np.linalg.norm(q - pl[0], axis=1)) * (smoothstep(-2, 11, np.linalg.norm(q - pl[-1], axis=1)) if r < 1 else 1))
            h[m] = d * smoothstep(-8, 2, P[m, 2]) * smoothstep(3, 7, P[m, 1])
        m = P[:, 2] < 4
        if m.any():
            r_ = np.linalg.norm(P[m, :2], axis=1); a = np.degrees(np.arctan2(P[m, 0], P[m, 1])); d = np.zeros(m.sum())
            for pl, r in self.VEIN_A:
                c = catmull(pl); a0 = np.interp(P[m, 2], c[::-1, 1], c[::-1, 0]); da = np.radians((a - a0 + 180) % 360 - 180) * r_ + wob[m]
                sl = np.interp(P[m, 2], c[::-1, 1], np.abs(np.gradient(np.radians(c[::-1, 0]) * 30, c[::-1, 1]))); da = da / np.sqrt(1 + np.minimum(sl, 3) ** 2)
                z0, z1 = c[:, 1].min(), c[:, 1].max()
                d = np.maximum(d, .12 * r * gauss(da, 2.1 * r) * smoothstep(z0 - 1, z0 + 22, P[m, 2]) * smoothstep(z1 + 3, z1 - 3, P[m, 2]))
            h[m] = np.maximum(h[m], d * smoothstep(4, -6, P[m, 2]))
        return h

    def grad(self, P, level=2, e=.05, f0=None):
        f0 = self(P, level) if f0 is None else f0
        g = np.empty_like(P)
        for i in range(3):
            q = P.copy(); q[:, i] += e; g[:, i] = (self(q, level) - f0) / e
        return f0, g

    def project_along(self, P, N, level=2, out=2.2, inn=2.6, n=13):
        """Outermost surface along each point's normal: cannot fall into folds or thin places."""
        ts = np.linspace(out, -inn, n); lo = np.zeros(len(P)); hi = np.zeros(len(P)); done = np.zeros(len(P), bool)
        for a, b in zip(ts[:-1], ts[1:]):
            m = np.where(~done)[0]
            if not len(m): break
            v = self(P[m] + N[m] * b, level); h = m[v < 0]; lo[h] = b; hi[h] = a; done[h] = True
        m = np.where(done)[0]
        for _ in range(9):
            c = (lo[m] + hi[m]) / 2; v = self(P[m] + N[m] * c[:, None], level); lo[m] = np.where(v < 0, c, lo[m]); hi[m] = np.where(v < 0, hi[m], c)
        return P + N * ((lo + hi) / 2)[:, None], done

    def project(self, P, level=2, it=4, maxstep=6.0):
        P = P.copy()
        for _ in range(it):
            f, g = self.grad(P, level)
            g2 = np.maximum((g * g).sum(1), .15)
            s = np.clip(f / np.sqrt(g2), -maxstep, maxstep)
            P -= nrm(g) * s[:, None]
        return P

# ------------------------------------------------------------------ game topology
NC = 52                      # columns round the arm: 22 on the back, 4 a side, 22 on the palm
TOP = list(range(0, 23)); BOT = [48 - j for j in range(23)]   # vertex columns, thumb side to little side
SL = [51, 50, 49]; SR = [23, 24, 25]

def cast(fn, o, d, r0=0.0, r1=90.0, n=46):
    """First way out along each ray, from inside."""
    o = np.asarray(o, float); d = nrm(d); N = len(o)
    ts = np.linspace(r0, r1, n); lo = np.full(N, r0); hi = np.full(N, r1); done = np.zeros(N, bool)
    for a, b in zip(ts[:-1], ts[1:]):
        v = fn(o + d * b)
        hit = (~done) & (v > 0); lo[hit] = a; hi[hit] = b; done |= hit
        if done.all(): break
    for _ in range(18):
        m = (lo + hi) / 2; v = fn(o + d * m[:, None]); lo = np.where(v > 0, lo, m); hi = np.where(v > 0, m, hi)
    return o + d * ((lo + hi) / 2)[:, None]

class Mesh:
    def __init__(self): self.v = []; self.f = []; self.tag = []; self.fl = []
    def add(self, p, tag):
        self.v.append(np.asarray(p, float)); self.tag.append(tag); return len(self.v) - 1

def base_t(T, z):
    return float(np.interp(z, T.C[:, 2], T.t))

# palm-end line for the middle of each digit and the webs between
BASE_Z = {'Index': 103.5, 'Middle': 106.5, 'Ring': 103.0, 'Little': 93.5}

def build_mesh(arm, level=1):
    M = Mesh(); P = lambda q: arm(q, level)
    # ---- arm rings (radial casts), wrist outwards to the shoulder
    zs = [0, -5, -10, -15, -21, -28, -36, -45, -55, -66, -78, -91, -105, -119, -133, -147, -161, -175, -189, -202, -214, -224,
          -232, -239, -245, -250, -255, -260, -265, -271, -278, -287, -298, -311, -326, -343, -362, -382, -404, -428, -454, -482, -511, -540, -572, -606, -640, -668]
    th = (np.arange(NC) - 11) * 2 * np.pi / NC
    rings = {}
    for i, z in enumerate(zs):
        asp = .72 if z > -60 else .72 + .28 * smoothstep(-60, -170, z)
        roll = np.radians(-PSI) * smoothstep(-20, -190, z) * .0
        d = np.stack([np.sin(th + roll), asp * np.cos(th + roll), np.zeros(NC)], 1)
        o = np.tile([0, 0, z], (NC, 1)).astype(float)
        q = cast(P, o, d)
        rings[-i] = [M.add(p, ('arm', z)) for p in q]
    # ---- finger tubes
    FR = {}
    for fi, f in enumerate(FN):
        T = arm.fingers[f]; a, b, c = T.joints[1:]; k = arm.size(f); J = arm.JK
        t0 = base_t(T, arm.base_z(f))
        s = a - t0
        s = s - 6.2 * J; ts = [t0, t0 + s * .2, t0 + s * .4, t0 + s * .6, t0 + s * .8] + [a + q * J for q in (-6.2, -4.0, -2.2, -.8, .6, 2.0, 3.8, 6.0)]
        m = b - a
        ts += [a + 6 * J + (m - 11 * J) * .33, a + 6 * J + (m - 11 * J) * .67] + [b + q * J for q in (-5, -3, -1.4, 0, 1.4, 3.2)]
        n0, n1, _ = T.nail
        ts += [n0 - 1.5 * k, n0 + .3 * J, n0 + 2.4 * k, n0 + 4.8 * k, n0 + 7.0 * k, c - 4.4 * k, c - 2.6 * k, c - 1.1 * k]
        ang = np.radians(-45 + 22.5 * np.arange(16))
        loops = []
        for i, t in enumerate(ts):
            C, Tn, D, U = T.at(t)
            w, ht, hb, _ = T.prof(np.array([t]))
            dd = np.sin(ang)[:, None] * U + np.cos(ang)[:, None] * D
            q = cast(lambda x: T(x, level), np.tile(C, (16, 1)), dd, 0, 20, 24)
            loops.append((t, q))
        FR[f] = loops
    # ---- palm rings: K steps from the wrist to the finger bases
    K = 21
    sk = np.array([0, .045, .092, .142, .195, .25, .305, .36, .415, .47, .525, .578, .63, .68, .728, .772, .812, .85, .886, .921, .958, 1.0])
    wr = np.array([M.v[i] for i in rings[0]])
    endp = np.zeros((NC, 3))
    for fi, f in enumerate(FN):
        q = FR[f][0][1]
        for j in range(5): endp[TOP[fi * 6 + j]] = q[j]
        for j in range(5): endp[BOT[fi * 6 + 4 - j]] = q[8 + j]
        if fi == 0:
            for j in range(3): endp[49 + j] = q[13 + j]
        if fi == 3:
            for j in range(3): endp[23 + j] = q[5 + j]
    for g in range(3):
        for A in (TOP, BOT):
            l, r = endp[A[g * 6 + 4]], endp[A[g * 6 + 6]]
            endp[A[g * 6 + 5]] = (l + r) / 2 + np.array([0, 0, -3.0])
    PR = [rings[0]]
    guess = []
    for k in range(1, K + 1):
        s = sk[k]
        q = wr * (1 - s) + endp * s
        # x spreads early (the carpus widens quickly), y keeps the block's thickness
        sx = smoothstep(-.35, 1.0, s); sx = (sx - smoothstep(-.35, 1, 0)) / (1 - smoothstep(-.35, 1, 0))
        q[:, 0] = wr[:, 0] * (1 - sx) + endp[:, 0] * sx
        PR.append([M.add(p, ('palm', k, c)) for c, p in enumerate(q)])
    # sides of the finger bases and the web strips
    side = {}
    for fi, f in enumerate(FN):
        q = FR[f][0][1]
        side[(f, 'R')] = [PR[K][c] for c in SR] if fi == 3 else [M.add(q[5 + j], ('web', fi)) for j in range(3)]
        side[(f, 'L')] = [PR[K][c] for c in SL[::-1]] if fi == 0 else [M.add(q[13 + j], ('web', fi)) for j in range(3)]
    for g in range(3):
        R = side[(FN[g], 'R')]; Lh = side[(FN[g + 1], 'L')][::-1]
        mid = [M.add((M.v[R[j]] + M.v[Lh[j]]) / 2 + np.array([0, 0, -3.5]), ('web', g)) for j in range(3)]
        cols = [[PR[K][TOP[g * 6 + 4]]] + R + [PR[K][BOT[g * 6 + 4]]],
                [PR[K][TOP[g * 6 + 5]]] + mid + [PR[K][BOT[g * 6 + 5]]],
                [PR[K][TOP[g * 6 + 6]]] + Lh + [PR[K][BOT[g * 6 + 6]]]]
        for a in range(2):
            for j in range(4): M.f.append((cols[a][j], cols[a + 1][j], cols[a + 1][j + 1], cols[a][j + 1])); M.fl.append(('web', g, a, j))
    # ---- thumb: a hole in the thumb side of the palm, 6 rings long and 4 high
    ka, kb = 3, 9
    HS = [49, 48, 47]; ht_, hb_ = 50, 46
    hole = [PR[k][ht_] for k in range(ka, kb + 1)] + [PR[kb][c] for c in HS] + [PR[k][hb_] for k in range(kb, ka - 1, -1)] + [PR[ka][c] for c in HS[::-1]]
    TT = arm.thumb; a, b, c = TT.joints[1:]
    J = arm.JK; tts = list(arm.ROOT) + [a + q * J for q in (-6.8, -4.2, -1.6, .8, 3.2, 6, 11, 17)] + [b + q * J for q in (-9, -5.6, -3.2, -1.2, .6, 2.6, 5.2)]
    n0, n1, _ = TT.nail
    tts += [n0 + q * J for q in (-1.4, .4, 3, 6, 9)] + [c + q * J for q in (-4.6, -2.6, -1.1)]
    # corners at 0, 6, 10, 16: long edges lie on the thumb's back and pad. The long top edge runs wrist -> index, and the thumb's
    # +u side is the one towards the index.
    ta = np.concatenate([np.linspace(-52, 52, 7), np.linspace(52, 128, 5)[1:], np.linspace(128, 232, 7)[1:], np.linspace(232, 308, 5)[1:-1]])
    ta = np.radians(ta)
    TL = []
    for i, t in enumerate(tts):
        C, Tn, D, U = TT.at(t)
        dd = np.sin(ta)[:, None] * U + np.cos(ta)[:, None] * D
        q = cast(lambda x: TT(x, level), np.tile(C, (20, 1)), dd, 0, 24, 24)
        TL.append((t, q))
    thumb_loops = [hole]
    hp = np.array([M.v[i] for i in hole]); q5 = TL[5][1]
    for i in range(5):                      # the root flows from the hole to the first clean ring
        s = (i + 1) / 6; TL[i] = (TL[i][0], hp * (1 - s) + q5 * s)
    for i, (t, q) in enumerate(TL): thumb_loops.append([M.add(p, ('thumb', i, t)) for p in q])
    for i, (A, B) in enumerate(zip(thumb_loops[:-1], thumb_loops[1:])):
        for j in range(20):
            j1 = (j + 1) % 20; M.f.append((A[j], A[j1], B[j1], B[j])); M.fl.append(('thumb', i, j))
    M.f += cap_grid(M, arm, thumb_loops[-1], 6, 4, TT.at(c + .2)[0], TT, level, ('thumb', 99, c))
    # ---- fingers
    floops = {}
    for fi, f in enumerate(FN):
        T = arm.fingers[f]
        L0 = [PR[K][TOP[fi * 6 + j]] for j in range(5)] + side[(f, 'R')] + [PR[K][BOT[fi * 6 + 4 - j]] for j in range(5)] + side[(f, 'L')]
        loops = [L0]
        for (t, q) in FR[f][1:]: loops.append([M.add(p, ('finger', fi, t)) for p in q])
        for i, (A, B) in enumerate(zip(loops[:-1], loops[1:])):
            for j in range(16):
                j1 = (j + 1) % 16; M.f.append((A[j], A[j1], B[j1], B[j])); M.fl.append(('finger', fi, i, j))
        M.f += cap_grid(M, arm, loops[-1], 4, 4, T.at(T.joints[3] + .2)[0], T, level, ('finger', fi, T.joints[3]))
        floops[f] = loops
    # ---- quads of the arm and palm
    order = [rings[-i] for i in range(len(zs) - 1, -1, -1)] + PR[1:]
    nA = len(zs) - 1
    for r, (A, B) in enumerate(zip(order[:-1], order[1:])):
        k = r - nA
        for j in range(NC):
            j1 = (j + 1) % NC
            if ka <= k < kb and j in (46, 47, 48, 49): continue
            M.f.append((A[j], A[j1], B[j1], B[j])); M.fl.append(('arm', M.tag[B[j]][1] if k < 0 else 0, j) if k < 0 else ('palm', k, j))
    sh = rings[-nA]; loop = sh[:23] + sh[23:26] + sh[26:49] + sh[49:]     # corner 0, 22 along, 4 down, 22 back, 4 up
    G = [[None] * 23 for _ in range(5)]
    for i in range(23): G[0][i] = sh[i]; G[4][i] = sh[48 - i]
    for j in range(1, 4): G[j][22] = sh[22 + j]; G[j][0] = sh[52 - j]
    for j in range(1, 4):
        for i in range(1, 22):
            a_, b_ = M.v[sh[i]], M.v[sh[48 - i]]; q = a_ + (b_ - a_) * j / 4
            rr = min(np.linalg.norm(q[:2]) / 48, 1); q[2] = zs[-1] - 16 * np.sqrt(max(1 - rr * rr, 0)); G[j][i] = M.add(q, ('arm', zs[-1]))
    for j in range(4):
        for i in range(22): M.f.append((G[j][i], G[j + 1][i], G[j + 1][i + 1], G[j][i + 1])); M.fl.append(('end', j, i))
    # ---- settle the palm, webs and thumb root on the surface
    V = np.array(M.v)
    F = np.array(M.f)
    N = len(V)
    free = np.zeros(N)
    for i, tg in enumerate(M.tag):
        if tg[0] == 'palm': free[i] = 1 if tg[1] < K else 0
        if tg[0] == 'web': free[i] = 0
        if tg[0] == 'thumb' and tg[1] < 12: free[i] = 1 if tg[1] < 7 else 1 - (tg[1] - 6) / 6
    for g in range(3):   # the web strip's middle column
        for A in (TOP, BOT): free[PR[K][A[g * 6 + 5]]] = 1
    webmid = [i for i, tg in enumerate(M.tag) if tg[0] == 'web']
    e = np.vstack([F[:, [0, 1]], F[:, [1, 2]], F[:, [2, 3]], F[:, [3, 0]]]); e = np.unique(np.sort(e, 1), axis=0)
    deg = np.bincount(e.ravel(), minlength=N).astype(float)
    # web middles are free too
    sides = set(sum([side[k_] for k_ in side], []))
    for i in webmid:
        free[i] = .7 if i in sides else 1
    for c in range(NC): free[PR[K][c]] = max(free[PR[K][c]], .7)
    for f in FN:
        for j_, w_ in ((1, .5), (2, .3), (3, .15)):
            for i in floops[f][j_]: free[i] = w_
    idx = np.where(free > 0)[0]
    # keep the ring spacing asked for: remember the lattice's own unevenness
    def lap(X):
        S = np.zeros_like(X); np.add.at(S, e[:, 0], X[e[:, 1]]); np.add.at(S, e[:, 1], X[e[:, 0]]); return S / deg[:, None] - X
    for it in range(200):
        lv = lap(V)
        V[idx] += .5 * free[idx, None] * lv[idx]
        if it % 2 == 1 or it > 194:
            V[idx] = arm.project(V[idx], level, 2, 4.0)
    q_ = V[:, 2] > zs[-1] - .5; V[q_] = arm.project(V[q_], level, 2, 1.5)
    # unused vertices (inside the thumb hole) go
    used = np.zeros(N, bool); used[F.ravel()] = True
    remap = np.cumsum(used) - 1
    V = V[used]; F = remap[F]; tags = [t for t, u in zip(M.tag, used) if u]
    build_mesh.labels = M.fl; assert len(M.fl) == len(F)
    return V, F, tags

def build_calm(arm):
    """The mesh as first laid out (its UVs, its hand), with the limb moved onto the calmed surface. -> V, F, tags, V before"""
    V0, F, tags = build_mesh(Arm(calm=False)); V = V0.copy(); m = (V[:, 2] < 36) & (V[:, 2] > -684)
    m &= np.array([t[0] not in ('finger',) for t in tags]); V[m] = arm.project(V[m], 1, 5)
    return V, F, tags, V0

def cap_grid(M, arm, loop, nx, ny, tip, T, level, tag):
    """Close a fingertip with an nx x ny patch of quads. loop: corner 0, nx along the back, ny down, nx back along the pad, ny up."""
    p = [M.v[i] for i in loop]
    G = [[None] * (nx + 1) for _ in range(ny + 1)]
    for i in range(nx + 1): G[0][i] = loop[i]; G[ny][i] = loop[2 * nx + ny - i]
    for j in range(1, ny): G[j][nx] = loop[nx + j]; G[j][0] = loop[2 * nx + 2 * ny - j]
    c0 = np.mean(p, 0); ax = nrm(tip - c0)
    for j in range(1, ny):
        for i in range(1, nx):
            s, r = i / nx, j / ny
            q = ((1 - r) * M.v[G[0][i]] + r * M.v[G[ny][i]] + (1 - s) * M.v[G[j][0]] + s * M.v[G[j][nx]]
                 - ((1 - r) * (1 - s) * M.v[G[0][0]] + (1 - r) * s * M.v[G[0][nx]] + r * (1 - s) * M.v[G[ny][0]] + r * s * M.v[G[ny][nx]]))
            o = q - ax * 6
            q = cast(lambda x: T(x, level), o[None], ax[None], 0, 14, 20)[0]
            G[j][i] = M.add(q, tag)
    f = []
    for j in range(ny):
        for i in range(nx): f.append((G[j][i], G[j][i + 1], G[j + 1][i + 1], G[j + 1][i])); M.fl.append(('cap',) + tag[:2] + (j,))
    return f

# ------------------------------------------------------------------ bones and weights
def bones(arm):
    """name -> (head, tail, back direction, parent), right arm, mm, wrist at the origin."""
    B = {}
    zE, zS = -FOREARM, -FOREARM - UPPER
    fossa = arm_dir(0)
    B['UpperArm'] = ((0, 0, zS), (0, 0, zE), (0, 1, 0), None)
    B['LowerArm'] = ((0, 0, zE), (0, 0, 0), (0, 1, 0), 'UpperArm')
    B['ElbowHelp'] = ((0, 0, zE), (0, 0, zE + 40), (0, 1, 0), 'UpperArm')
    B['ForearmTwist'] = ((0, 0, zE + .6 * FOREARM), (0, 0, 0), (0, 1, 0), 'LowerArm')
    B['WristHelp'] = ((0, 0, 0), (0, 0, 30), (0, 1, 0), 'LowerArm')
    B['Hand'] = ((0, 0, 0), (0, 0, 80), (0, 1, 0), 'LowerArm')
    P3 = ['Proximal', 'Intermediate', 'Distal']
    for f in ['Thumb'] + FN:
        pts, up = arm.thumb_joints() if f == 'Thumb' else arm.finger_joints(f)
        par = 'Hand'
        for i in range(3):
            d = nrm(pts[i + 1] - pts[i]); u = nrm(up - (up @ d) * d)
            B[f + P3[i]] = (pts[i], pts[i + 1], u, par); par = f + P3[i]
        B[f + 'Tip'] = (pts[3], pts[3] + nrm(pts[3] - pts[2]) * 8, u, par)
    return B

BL = 6.0
def weights(arm, V, tags):
    names = [b for b in bones(arm)]; ix = {n: i for i, n in enumerate(names)}
    W = np.zeros((len(V), len(names)))
    z = V[:, 2]
    # --- arm: along the limb
    zE = -FOREARM
    isarm = np.ones(len(V), bool)
    rel = z - zE
    r_ = np.maximum(np.linalg.norm(V[:, :2], axis=1), 1e-6); pit = smoothstep(.1, .85, (V[:, :2] @ arm_dir(0)[:2]) / r_)   # inside the elbow the skin folds short, so flesh meets flesh
    up = smoothstep(16 - 8 * pit, -30 + 18 * pit, rel)         # upper arm
    lo = smoothstep(-22 + 12 * pit, 26 - 16 * pit, rel)
    helpw = np.maximum(1 - up - lo, 0) + .0
    # the ring round the joint belongs mostly to the helper
    h = gauss(rel, 30 - 18 * pit) * (.78 - .30 * pit)
    up = up * (1 - h); lo = lo * (1 - h); hp = h + helpw * (1 - h)
    s = up + lo + hp; up, lo, hp = up / s, lo / s, hp / s
    tw = smoothstep(zE + .22 * FOREARM, zE + .80 * FOREARM, z)  # roll is shared out along the forearm
    q = np.clip((z + 23) / 57, 0, 1); bend = .55 * q + .45 * q * q * (3 - 2 * q)      # share of the hand's bend, over 6 cm: 0 forearm, 1/2 helper, 1 hand
    bend = np.where(z > -24, bend, 0); hand = np.clip(2 * bend - 1, 0, 1); wh = np.where(bend < .5, 2 * bend, 2 - 2 * bend)
    W[:, ix['UpperArm']] = up; W[:, ix['ElbowHelp']] = hp
    W[:, ix['LowerArm']] = lo * (1 - tw)
    W[:, ix['ForearmTwist']] = lo * tw * (1 - hand - wh)
    W[:, ix['WristHelp']] = wh
    W[:, ix['Hand']] = hand
    P3 = ['Proximal', 'Intermediate', 'Distal']
    # --- fingers
    hs = W[:, ix['Hand']].copy()
    allf = np.zeros((len(V), 4)); tt = np.zeros((len(V), 4)); uu = np.zeros((len(V), 4))
    for i, f in enumerate(FN):
        T = arm.fingers[f]; t, u, v = T.local(V)
        zq = (V - T.C[0]) @ T.T[0]
        t = np.where(zq < 0, zq, t)
        tt[:, i] = t; uu[:, i] = np.abs(u) / T.prof(np.clip(t, 0, None))[0]
        own = np.array([(tg[0] == 'finger' and tg[1] == i) for tg in tags])
        other = np.array([(tg[0] == 'finger' and tg[1] != i) or tg[0] == 'thumb' for tg in tags])
        lat = smoothstep(1.65, .75, uu[:, i])
        back = smoothstep(-4, 4, v)
        # over the knuckle the skin turns about the joint; on the palm side it gives further along, at the finger's root crease
        g = back * smoothstep(-3.0, 9.5, t) + (1 - back) * smoothstep(-2, 17, t)
        allf[:, i] = np.where(own, np.maximum(smoothstep(-2, 9, t), g), np.where(other, 0, g * lat))
    tot = allf.sum(1); sc = np.where(tot > 1, 1 / np.maximum(tot, 1e-9), 1); allf *= sc[:, None]
    W[:, ix['Hand']] = hs * (1 - allf.sum(1))
    for i, f in enumerate(FN):
        T = arm.fingers[f]; a, b, c = T.joints[1:]; t = tt[:, i]; k = FINGER[f][4]
        w2 = smoothstep(a - BL * k, a + BL * k, t); w3 = smoothstep(b - BL * .85 * k, b + BL * .85 * k, t)
        W[:, ix[f + 'Proximal']] = allf[:, i] * (1 - w2)
        W[:, ix[f + 'Intermediate']] = allf[:, i] * w2 * (1 - w3)
        W[:, ix[f + 'Distal']] = allf[:, i] * w2 * w3
    # --- thumb
    T = arm.thumb; a, b, c = T.joints[1:]; t, u, v = T.local(V)
    own = np.array([tg[0] == 'thumb' for tg in tags])
    palm = np.array([tg[0] == 'palm' for tg in tags])
    r = np.sqrt(u * u + v * v)
    along = smoothstep(-4, 26, t)
    fall = smoothstep(27, 9, r)
    g = np.where(own, np.maximum(along * smoothstep(34, 10, r), smoothstep(26, 40, t)), np.where(palm, along * fall * .85, 0))
    w2 = smoothstep(a - 7, a + 6, t); w3 = smoothstep(b - 5.5, b + 5.5, t)
    w2 = np.where(own, w2, 0); w3 = np.where(own, w3, 0)
    keep = 1 - g
    W *= keep[:, None]
    W[:, ix['ThumbProximal']] = g * (1 - w2)
    W[:, ix['ThumbIntermediate']] = g * w2 * (1 - w3)
    W[:, ix['ThumbDistal']] = g * w2 * w3
    # four bones a vertex, tidy
    W[W < .004] = 0
    o = np.argsort(-W, 1)[:, 4:]; np.put_along_axis(W, o, 0, 1)
    W /= W.sum(1, keepdims=True)
    return names, W
