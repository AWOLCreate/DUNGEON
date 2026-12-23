"""Weapon geometry, written directly: every part is a surface laid out as a grid of points (rows along it, columns across it).
A grid gives clean quads, its own unfolding for the texture, and lower levels of detail by leaving out rows and columns that carry
no shape. Frame: Unity's, as the weapon is held: +Y to the tip, blade in the XY plane, +Z out of the flat; metres; the fist at the origin."""
import numpy as np
from math import pi, sin, cos, sqrt, atan2, radians
TAU = 2 * pi


# ---- curves -----------------------------------------------------------------------------------------------------------------
def smooth(t):
    t = np.clip(t, 0, 1); return t * t * (3 - 2 * t)


def ease(x, a, b):
    return smooth((np.asarray(x, float) - a) / (b - a))


def pw(x, *pts):
    """A smooth curve through (x, y) points without overshoot (monotone cubic)."""
    from scipy.interpolate import PchipInterpolator
    p = np.array(pts, float); return PchipInterpolator(p[:, 0], p[:, 1:] if p.shape[1] > 2 else p[:, 1], extrapolate=False)(np.clip(x, p[0, 0], p[-1, 0]))


def ln(x, *pts):
    p = np.array(pts, float); return np.interp(x, p[:, 0], p[:, 1])


def spline(pts, n=64, closed=False):
    """Centripetal Catmull-Rom through points of any dimension, evenly spaced."""
    p = np.asarray(pts, float)
    if len(p) == 2 and not closed:
        return p[0] + np.linspace(0, 1, n)[:, None] * (p[1] - p[0])
    p = np.vstack([p[-1], p, p[0], p[1]]) if closed else np.vstack([2 * p[0] - p[1], p, 2 * p[-1] - p[-2]])
    out = []
    for i in range(1, len(p) - 2):
        a, b, c, d = p[i - 1:i + 3]; t0 = 0.; t1 = t0 + max(np.linalg.norm(b - a), 1e-9) ** .5; t2 = t1 + max(np.linalg.norm(c - b), 1e-9) ** .5; t3 = t2 + max(np.linalg.norm(d - c), 1e-9) ** .5
        t = np.linspace(t1, t2, 40, endpoint=False)[:, None]
        A1 = (t1 - t) / (t1 - t0) * a + (t - t0) / (t1 - t0) * b; A2 = (t2 - t) / (t2 - t1) * b + (t - t1) / (t2 - t1) * c; A3 = (t3 - t) / (t3 - t2) * c + (t - t2) / (t3 - t2) * d
        B1 = (t2 - t) / (t2 - t0) * A1 + (t - t0) / (t2 - t0) * A2; B2 = (t3 - t) / (t3 - t1) * A2 + (t - t1) / (t3 - t1) * A3
        out.append((t2 - t) / (t2 - t1) * B1 + (t - t1) / (t2 - t1) * B2)
    out = np.vstack(out + [p[-2][None]]); return resample(out, n)


def resample(p, n):
    d = np.r_[0, np.cumsum(np.linalg.norm(np.diff(p, axis=0), axis=1))]; s = np.linspace(0, d[-1], n)
    return np.stack([np.interp(s, d, p[:, k]) for k in range(p.shape[1])], 1)


def round_corners(pts, r, n=5, closed=False):
    """A polyline with its corners rounded; r: one radius or one per point (0 keeps the corner). Corner points come doubled up closely, so
    shading stays crisp there."""
    p = np.asarray(pts, float); m = len(p); r = np.broadcast_to(np.asarray(r, float), (m,)); out = []
    for i in range(m):
        if not closed and i in (0, m - 1) or r[i] <= 0:
            out.append(p[i][None]); continue
        a, b, c = p[i - 1], p[i], p[(i + 1) % m]; u, v = a - b, c - b; lu, lv = np.linalg.norm(u), np.linalg.norm(v); u, v = u / lu, v / lv
        half = np.arccos(np.clip(u @ v, -1, 1)) / 2; d = min(r[i] / np.tan(max(half, 1e-3)), lu * .49, lv * .49)
        s, e = b + u * d, b + v * d; t = np.linspace(0, 1, n)[:, None]; out.append((1 - t) ** 2 * s + 2 * t * (1 - t) * b + t * t * e)
    return np.vstack(out)


# ---- a part -----------------------------------------------------------------------------------------------------------------
class Part:
    """P: rows x columns x 3. wrap: the last column runs on into the first. charts: [(first column, last column, how)] where how is
    'unroll' or a pair of directions to lay it flat along ('fold': the last strip is the plate's own thickness, turned out flat beside it). weight: how much sharper than the rest its texture is. attr: extra numbers per
    point for the painter. small: its size, below which it is left out of the far model."""
    def __init__(s, P, mat, wrap=True, charts=None, weight=1., crease=38, attr=None, name='', N=None, keep=None, tol=1.):
        s.P = np.asarray(P, float); s.mat, s.wrap, s.weight, s.crease, s.name, s.N, s.tol = mat, wrap, weight, crease, name, N, tol
        s.attr = {k: np.broadcast_to(np.asarray(v, float), s.P.shape[:2]).copy() for k, v in (attr or {}).items()}
        n = s.P.shape[1]; s.charts = charts or [(0, n if wrap else n - 1, 'unroll')]; s.keep = keep or ([], [])

    def moved(s, f, **kw):
        """A copy with every point sent through f."""
        import copy
        q = copy.copy(s); q.P = f(s.P.reshape(-1, 3)).reshape(s.P.shape); q.attr = dict(s.attr)
        if s.N is not None:
            q.N = None
        for k, v in kw.items():
            setattr(q, k, v)
        return q

    def faces(s):
        """Corner columns/rows of each quad as (row, column) with the column not wrapped: columns run to n when it wraps."""
        ni, nj = s.P.shape[:2]; i, j = np.meshgrid(np.arange(ni - 1), np.arange(nj if s.wrap else nj - 1), indexing='ij'); return i, j

    def normals(s):
        """A normal for each corner of each quad [row, col, corner(00,01,11,10)], broken across edges sharper than the crease."""
        ni, nj = s.P.shape[:2]; P = np.concatenate([s.P, s.P[:, :1]], 1) if s.wrap else s.P
        a, b, c, d = P[:-1, :-1], P[:-1, 1:], P[1:, 1:], P[1:, :-1]
        g = np.cross(c - a, d - b); area = np.linalg.norm(g, axis=2, keepdims=True); u = g / np.maximum(area, 1e-14); w = np.where(area > 1e-13, area, 0)
        mi, mj = g.shape[:2]; cs = cos(radians(s.crease)); out = np.zeros((mi, mj, 4, 3))
        # quads of no width (a groove run out to nothing) are looked across: the nearest real quad to the left and to the right of each
        ok_ = area[..., 0] > 1e-13; ext = np.concatenate([ok_] * 3, 1) if s.wrap else ok_; J0 = np.arange(ext.shape[1]); lm = np.maximum.accumulate(np.where(ext, J0, -1), 1); rm = np.minimum.accumulate(np.where(ext, J0, 10 ** 6)[:, ::-1], 1)[:, ::-1]
        if s.wrap: lm, rm = lm[:, mj:2 * mj], rm[:, mj:2 * mj]; lm, rm = np.where(lm < 0, -1, lm % mj), np.where(rm >= 10 ** 6, 10 ** 6, rm % mj)
        cap = 4 * np.median(w[w > 0]) if (w > 0).any() else 1; aj = np.arange(mj); near = u.copy(); L_, R_ = np.take_along_axis(u, np.clip(lm, 0, mj - 1)[..., None], 1) * (lm >= 0)[..., None], np.take_along_axis(u, np.clip(rm, 0, mj - 1)[..., None], 1) * (rm < 10 ** 6)[..., None]; near = np.where(ok_[..., None], u, L_ + R_); near /= np.maximum(np.linalg.norm(near, axis=2, keepdims=True), 1e-12)
        # the four quads round each corner, by offset
        for k, (oi, oj) in enumerate(((0, 0), (0, 1), (1, 1), (1, 0))):
            acc = np.zeros((mi, mj, 3))
            for di in (-1, 0):
                I = np.arange(mi) + oi + di; okI = (I >= 0) & (I < mi); I = np.clip(I, 0, mi - 1)
                for dj in (-1, 0):
                    J = aj + oj + dj; okJ = np.ones(mj, bool) if s.wrap else (J >= 0) & (J < mj); J = J % mj if s.wrap else np.clip(J, 0, mj - 1); side = oj + dj       # -1 left, 0 itself, 1 right
                    maps = [lm] if side < 0 else [rm] if side > 0 else [lm, rm]
                    for q_, mp in enumerate(maps):
                        T = mp[I][:, J]; good = (T >= 0) & (T < 10 ** 6)
                        if side == 0 and q_ == 1: good = good & ~ok_[I]     # itself, once, when it is real
                        T = np.clip(T, 0, mj - 1); n2 = u[I[:, None], T]; w2 = w[I[:, None], T]; ok = (okI[:, None] & okJ[None] & good)[..., None] & (((n2 * near).sum(2, keepdims=True) > cs) | (np.linalg.norm(near, axis=2, keepdims=True) < .5)); acc += n2 * np.minimum(w2, cap) * ok
            out[:, :, k] = acc
        # a pole: a row whose points are all one
        for row, side, cn in ((0, 0, (0, 1)), (ni - 1, mi - 1, (3, 2))):
            if np.ptp(s.P[row], axis=0).max() < 1e-7:
                m = (u[side] * w[side]).sum(0); m /= max(np.linalg.norm(m), 1e-12)
                if ((u[side] @ m) > cs).all():
                    for k in cn:
                        out[side, :, k] = m
        l = np.linalg.norm(out, axis=3, keepdims=True); out = np.where(l > 1e-14, out / np.maximum(l, 1e-14), 0)
        # quads of no size borrow from a neighbour
        bad = (l[..., 0] <= 1e-14)
        if bad.any():
            out = np.where(bad[..., None], near[:, :, None], out); z = np.linalg.norm(out, axis=3) < .5; out[z] = (0, 1, 0)
        return out

    def flip(s):
        s.P = s.P[:, ::-1]; s.attr = {k: v[:, ::-1] for k, v in s.attr.items()}; n = s.P.shape[1]
        s.charts = [((n - 1 - b) if not s.wrap else (n - 1 - b), (n - 1 - a), m) for a, b, m in s.charts] if not s.wrap else [(-b - 1 + n, -a - 1 + n, m) for a, b, m in s.charts]
        s.keep = (s.keep[0], [n - 1 - k for k in s.keep[1]]); return s

    def volume(s):
        P = np.concatenate([s.P, s.P[:, :1]], 1) if s.wrap else s.P; c = P.reshape(-1, 3).mean(0); a, b, e, d = (x - c for x in (P[:-1, :-1], P[:-1, 1:], P[1:, 1:], P[1:, :-1]))
        return float((np.cross(a, b) * e).sum() + (np.cross(a, e) * d).sum()) / 6

    def outward(s):
        return s.flip() if s.volume() < 0 else s


# ---- makers -----------------------------------------------------------------------------------------------------------------
def ring(n, rx, rz=None, p=2., turn=0.):
    """A closed section in XZ: an ellipse (p 2), squarer above 2, a lozenge at 1."""
    t = np.arange(n) / n * TAU + turn; c, s = np.cos(t), np.sin(t); k = (np.abs(c) ** p + np.abs(s) ** p) ** (-1 / p); return np.stack([rx * k * c, (rx if rz is None else rz) * k * s], 1)


def ends(P, mat_round=(0, 0), n=4):
    """Closes a loft: rows that turn over the end (how far it bulges, start and finish) to a point."""
    out = [P]
    for e, r in ((0, mat_round[0]), (-1, mat_round[1])):
        if r is None:
            continue
        R = P[e]; c = R.mean(0); q = P[1] if e == 0 else P[-2]; d = c - q.mean(0); d /= max(np.linalg.norm(d), 1e-9); t = np.linspace(0, 1, n + 1)[1:]
        cap = np.stack([c + (R - c) * (cos(x * pi / 2) if r else 1 - x) + d * r * sin(x * pi / 2) for x in t]); cap[-1] = cap[-1].mean(0)
        out = [cap[::-1]] + out if e == 0 else out + [cap]
    return np.concatenate(out)


def lathe(profile, mat, n=40, lobes=None, sx=1., sz=1., at=(0, 0, 0), **kw):
    """profile: (radius, height) rows. lobes(angle, height, radius) -> radius: flutes, facets, gadroons."""
    p = np.asarray(profile, float); t = np.arange(n) / n * TAU; r = np.repeat(p[:, :1], n, 1); y = np.repeat(p[:, 1:2], n, 1)
    if lobes:
        r = lobes(np.broadcast_to(t, r.shape), y, r)
    P = np.stack([r * np.cos(t) * sx, y, r * np.sin(t) * sz], 2) + np.array(at); return Part(P, mat, **kw).outward()


def frames(path, up=(0, 0, 1.)):
    """Tangent, side and up along a path, turned as little as possible."""
    d = np.gradient(path, axis=0); d /= np.maximum(np.linalg.norm(d, axis=1, keepdims=True), 1e-12); u = np.array(up, float); U = []
    for t in d:
        u = u - t * (u @ t)
        if np.linalg.norm(u) < 1e-6:
            u = np.cross(t, (1., .3, .2))
        u = u / np.linalg.norm(u); U.append(u)
    U = np.array(U); return d, np.cross(d, U), U


def sweep(path, section, mat, up=(0, 0, 1.), cap=(0, 0), twist=None, **kw):
    """section: n x 2 (side, up), one or one per point of the path."""
    path = np.asarray(path, float); T, S, U = frames(path, up); sec = np.asarray(section, float); sec = np.broadcast_to(sec, (len(path),) + sec.shape[-2:])
    if twist is not None:
        c, s = np.cos(twist)[:, None], np.sin(twist)[:, None]; sec = np.stack([sec[..., 0] * c - sec[..., 1] * s, sec[..., 0] * s + sec[..., 1] * c], 2)
    P = path[:, None] + S[:, None] * sec[..., :1] + U[:, None] * sec[..., 1:]
    if cap is not None:
        P = ends(P, cap)
    return Part(P, mat, **kw).outward()


def tube(path, r, mat, n=12, cap=(None, None), p=2., flat=1., **kw):
    """A round (or squarish) rod along a path; r one number or one a point."""
    path = np.asarray(path, float); r = np.broadcast_to(np.asarray(r, float), (len(path),)); u = ring(n, 1., flat, p); return sweep(path, u[None] * r[:, None, None], mat, cap=(r[0] * .5 if cap[0] is None else cap[0], r[-1] * .5 if cap[1] is None else cap[1]), **kw)


def loop(path, r, mat, n=8, up=(0, 0, 1.), flat=1., p=2., **kw):
    """A closed ring of rod."""
    path = np.asarray(path, float); d = np.roll(path, -1, 0) - np.roll(path, 1, 0); d /= np.linalg.norm(d, axis=1, keepdims=True); up = np.asarray(up, float); up = np.broadcast_to(up, path.shape); U = up - d * (up * d).sum(1, keepdims=True); U /= np.linalg.norm(U, axis=1, keepdims=True); S = np.cross(d, U)
    u = ring(n, 1., flat, p) * (np.asarray(r, float)[:, None, None] if np.ndim(r) else r); P = path[:, None] + S[:, None] * u[..., :1] + U[:, None] * u[..., 1:]; P = np.concatenate([P, P[:1]]); return Part(P, mat, **kw).outward()


def slab(A, B, half, mat, ncol=24, us=None, flat=((1, 0, 0), (0, 1, 0)), mid=None, edge_attr=True, crease=30, C=None, **kw):
    """A plate between two outline curves A(row) and B(row) (rows x 3), as thick as half(u, row numbers 0..1) says to either side
    (metres; u 0 at A, 1 at B). Blades, axe heads, wings, straps. mid(u, v): how far the middle surface itself bows out of the plane."""
    A, B = np.asarray(A, float), np.asarray(B, float); ni = len(A); u = np.linspace(0, 1, ncol) if us is None else np.asarray(us, float); u = np.broadcast_to(u, (ni, u.shape[-1])); v = np.linspace(0, 1, ni)[:, None] * np.ones_like(u)
    n = np.cross(flat[0], flat[1]).astype(float); C = (A[:, None] + (B - A)[:, None] * u[..., None]) if C is None else np.asarray(C, float); C = C + n * (mid(u, v)[..., None] if mid else 0); h = np.asarray(half(u, v), float)[..., None]
    F, K = C + n * h, C - n * h; m = u.shape[1]; w = np.linalg.norm(B - A, axis=1)[:, None]
    P = np.concatenate([F, K[:, ::-1]], 1); at = kw.pop('attr', {}); at = {k: np.asarray(x(u, v) if callable(x) else np.broadcast_to(x, u.shape)) for k, x in at.items()}
    at['ea'], at['eb'] = u * w, (1 - u) * w; at = {k: np.concatenate([x, x[:, ::-1]], 1) for k, x in at.items()}
    q = Part(P, mat, charts=[(0, m, (*flat, 'fold')), (m, 2 * m, (*flat, 'fold'))], attr=at, crease=crease, keep=([], [0, m - 1, m, 2 * m - 1]), **kw); return q.outward()


def rivet(at, d, r, h, mat, n=10, up=None, facets=0, **kw):
    """A domed head standing on a surface, facing d."""
    d = np.asarray(d, float); d /= np.linalg.norm(d); a = np.cross(d, (0, 1, 0) if abs(d[1]) < .9 else (1, 0, 0)); a /= np.linalg.norm(a); b = np.cross(d, a); prof = np.array([(1.0, -.6), (1.02, 0), (.98, .28), (.80, .66), (.48, .92), (0, 1.)]); t = np.arange(n) / n * TAU
    P = np.asarray(at, float) + (prof[:, :1] * r)[:, :, None] * (np.cos(t)[None, :, None] * a + np.sin(t)[None, :, None] * b) + (prof[:, 1:] * h)[:, :, None] * d; return Part(P, mat, **{'name': 'rivet', **kw}).outward()


def helix_wrap(y0, y1, r, mat, pitch, strip, n=28, per=8, hand=1, sx=1., sz=1., **kw):
    """Something wound round a handle. r(y): radius of the core; strip(f, y): how far the surface stands off the core at a place f (0..1)
    across one turn. Rows follow the winding, so its ridges are clean."""
    L = y1 - y0; turns = L / pitch; f = np.unique(np.round(np.r_[np.linspace(0, 1, per, endpoint=False), kw.pop('at', [])], 5)); k = np.arange(-1, int(np.ceil(turns)) + 1); g = np.sort((k[:, None] + f[None]).ravel())
    def P_(t):
        y = y0 + (g[:, None] + hand * t[None] / TAU) * pitch; yc = np.clip(y, y0, y1); fr = np.broadcast_to((g - np.floor(g + 1e-9))[:, None], y.shape); inside = np.clip(np.minimum(y - y0 + .0004, y1 - y + .0004) / .0004, 0, 1); q = np.asarray(r(yc), float) + strip(fr, yc) * inside; return np.stack([q * np.cos(t) * sx, yc, q * np.sin(t) * sz], 2), fr
    t = np.linspace(0, TAU, n + 1); dt = t[1]; big, fr = P_(np.r_[-dt, t, TAU + dt]); w = Part(big, mat, wrap=False, crease=kw.get('crease', 50)); N = w.normals()[:, 1:-1]; ok = np.ptp(big[..., 1], axis=1) > 1e-9; a = np.flatnonzero(ok); lo, hi = a[0], a[-1] + 1
    q = Part(big[lo:hi, 1:-1], mat, wrap=False, N=N[lo:hi - 1], attr={'f': fr[lo:hi, 1:-1]}, **{'crease': 50, **kw})
    if q.N is not None and ((q.N[len(q.N) // 2, :, 0, [0, 2]].T * q.P[len(q.N) // 2, :-1][:, [0, 2]]).sum() < 0):
        q.P = q.P[:, ::-1]; q.attr = {k: v[:, ::-1] for k, v in q.attr.items()}; q.N = q.N[:, ::-1][:, :, [1, 0, 3, 2]] * -1
    return q


# ---- moving things about ----------------------------------------------------------------------------------------------------
def rot(axis, deg):
    a = np.asarray(axis, float); a /= np.linalg.norm(a); t = radians(deg); K = np.array([[0, -a[2], a[1]], [a[2], 0, -a[0]], [-a[1], a[0], 0]]); return np.eye(3) + sin(t) * K + (1 - cos(t)) * K @ K


def place(part, R=None, t=(0, 0, 0), s=1.):
    R = np.eye(3) if R is None else R; return part.moved(lambda p: (p * s) @ R.T + np.asarray(t, float)).outward()


def mirror(part, axis=0):
    k = np.ones(3); k[axis] = -1; q = part.moved(lambda p: p * k); return q.outward()
