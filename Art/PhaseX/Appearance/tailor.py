"""Shared tools for what the character wears (cosmetics.py, ../../PhaseXII/starter_armour.py).

Everything is worked out in the body's own coordinates (DungeonMotion.fbx: 3.4 tall, z up, facing -y, the character's
left is +x) and measured from the body it is given, so a change to the body is taken up by running the builders again.

  shell    cloth: the body's own surface over a region, cut cleanly along a line, lifted off the skin. It keeps the skin's
           weights, so it bends exactly as the skin beneath it does.
  Tube     a limb or the trunk as (distance along it, angle round it, height off the skin): sleeves, plates, straps.
  solid    gives an open sheet its thickness, with a bevelled edge; trim binds that edge with a band of another material.
  strap, cord, disc, stud, buckle, lock ...   the small parts.

A part is dict(v (n,3), f faces, m material name, w weights: a bone's name for a rigid part or (n, bones) for a soft one).
Only numpy and Blender's own mathutils are used.
"""
import math
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree

def unit(a):
    a = np.asarray(a, float); return a / np.maximum(np.linalg.norm(a, axis=-1, keepdims=True), 1e-9)
def mixed(a, b, t): return a + (b - a) * t
def ease(t): t = np.clip(t, 0, 1); return t * t * (3 - 2 * t)
def bump(x, at, wide): return np.exp(-((x - at) / wide) ** 2)
def about(ax, a):
    """Rotation matrix, a in radians about ax."""
    x, y, z = unit(ax); c, s = math.cos(a), math.sin(a); d = 1 - c
    return np.array([[c + x * x * d, x * y * d - z * s, x * z * d + y * s], [y * x * d + z * s, c + y * y * d, y * z * d - x * s], [z * x * d - y * s, z * y * d + x * s, c + z * z * d]])

# ---------------------------------------------------------------- the body
# The half-way bones at the big joints, and the bones each stands between: skin rides them, but a region of the body is told by the
# bones it belongs to.
HALF = dict(ShoulderHelp=('Shoulder', 'UpperArm'), ArmTwist=('UpperArm',), ElbowHelp=('UpperArm', 'LowerArm'), HipHelp=('Hips', 'UpperLeg'), KneeHelp=('UpperLeg', 'LowerLeg'))
class Body:
    def __init__(s, V, F, W, names, joints):
        s.V = np.asarray(V, float); s.F = [tuple(int(i) for i in f) for f in F]; s.W = np.asarray(W, float); s.W = s.W / np.maximum(s.W.sum(1, keepdims=True), 1e-9)
        s.names = list(names); s.J = {k: np.asarray(v, float) for k, v in joints.items()}; s.dom = np.array(s.names)[s.whole(s.W).argmax(1)]; s._sub = {}; s._bvh = {}
    def whole(s, W):
        """Weights with the half-way bones given back to the bones they stand between."""
        W = np.array(W)
        for j, n in enumerate(s.names):
            for k, to in HALF.items():
                if n.endswith(k):
                    side = n[:-len(k)]
                    for t in to: W[:, s.names.index(t if t in s.names else side + t)] += W[:, j] / len(to)
                    W[:, j] = 0
        return W
    def bone(s, name):
        """A bone by name; on a body without the half-way bones, the one a plate would ride instead."""
        old = dict(ShoulderHelp='UpperArm', ArmTwist='UpperArm', ElbowHelp='LowerArm', HipHelp='UpperLeg', KneeHelp='LowerLeg')
        for k, t in old.items():
            if name.endswith(k) and name not in s.names: return name[:-len(k)] + t
        return name
    def ids(s, bones):
        out = []
        for b in bones:
            for n in (b, 'Left' + b, 'Right' + b):
                if n in s.names: out.append(s.names.index(n))
        return out
    def share(s, bones, W=None):
        """How much of each vertex rides the named bones (a name without its side takes both)."""
        return s.whole(s.W if W is None else W)[:, s.ids(bones)].sum(1)
    def sub(s, k):
        """The surface divided k times, smooth (Catmull and Clark), with its weights."""
        if k not in s._sub: s._sub[k] = (s.V, s.F, s.W) if k == 0 else divide(*s.sub(k - 1))
        return s._sub[k]
    def bvh(s, bones=None, least=.5):
        key = None if bones is None else tuple(bones) + (least,)
        if key not in s._bvh:
            V, F, W = s.sub(1)
            if bones is not None: ok = s.share(bones, W) > least; F = [f for f in F if all(ok[i] for i in f)]
            F = [t for f in F for t in ((f[0], f[1], f[2]), (f[0], f[2], f[3]))] if len(F[0]) == 4 else F
            s._bvh[key] = (BVHTree.FromPolygons([Vector(v) for v in V], F), F, V, W)
        return s._bvh[key]
    def cast(s, o, d, bones=None, least=.5):
        t = s.bvh(bones, least)[0]; h = t.ray_cast(Vector(o), Vector(d)); return None if h[0] is None else (np.array(h[0]), np.array(h[1]))
    def near(s, P, bones=None):
        """Nearest skin to each point: where, its outward normal, the distance (negative inside), its weights."""
        t, F, V, W = s.bvh(bones, .5 if bones else .5); P = np.asarray(P, float).reshape(-1, 3); Q = np.empty_like(P); N = np.empty_like(P); D = np.empty(len(P)); w = np.empty((len(P), W.shape[1]))
        for i, p in enumerate(P):
            q, n, fi, d = t.find_nearest(Vector(p)); Q[i] = q; N[i] = n; a, b, c = (V[k] for k in F[fi]); D[i] = d if (p - Q[i]) @ N[i] >= 0 else -d
            m = np.stack([a, b, c], 1); u = np.linalg.lstsq(np.vstack([m, np.ones(3)]), np.r_[Q[i], 1], rcond=None)[0]; u = np.clip(u, 0, 1); u /= max(u.sum(), 1e-9); w[i] = u @ W[list(F[fi])]
        return Q, N, D, w
    def weights(s, P, bones=None): return s.near(P, bones)[3]
def divide(V, F, W):
    V = np.asarray(V); E = {}; fp = np.array([V[list(f)].mean(0) for f in F]); fw = np.array([W[list(f)].mean(0) for f in F]); ef = []
    for k, f in enumerate(F):
        for a, b in zip(f, f[1:] + f[:1]):
            e = (a, b) if a < b else (b, a)
            if e not in E: E[e] = len(ef); ef.append([])
            ef[E[e]].append(k)
    ek = np.array(list(E)); ep = V[ek].mean(1); ew = W[ek].mean(1); n = len(V); m = len(F); edge = np.array([len(x) < 2 for x in ef]); np_ = ep.copy()
    for i, x in enumerate(ef):
        if len(x) == 2: np_[i] = (ep[i] * 2 + fp[x[0]] + fp[x[1]]) / 4
    A = np.zeros_like(V); val = np.zeros(n); B = np.zeros_like(V); bn = np.zeros(n); C = np.zeros_like(V)
    for i, (a, b) in enumerate(ek):
        for q in (a, b): A[q] += ep[i]; val[q] += 1
        if edge[i]:
            for q in (a, b): B[q] += ep[i]; bn[q] += 1
    cnt = np.zeros(n)
    for k, f in enumerate(F):
        for q in f: C[q] += fp[k]; cnt[q] += 1
    val = np.maximum(val, 1)[:, None]; P = (C / np.maximum(cnt, 1)[:, None] + 2 * A / val + (val - 3) * V) / val; on = bn > 0; P[on] = (B[on] / bn[on][:, None] + V[on]) / 2
    G = [(q, n + E[(q, r) if q < r else (r, q)], n + len(ek) + k, n + E[(o, q) if o < q else (q, o)]) for k, f in enumerate(F) for o, q, r in zip(f[-1:] + f[:-1], f, f[1:] + f[:1])]
    return np.vstack([P, np_, fp]), G, np.vstack([W, ew, fw])

# ---------------------------------------------------------------- meshes
def normals(v, f):
    N = np.zeros_like(v)
    for q in f:
        p = v[list(q)]; n = np.cross(p[2] - p[0], p[-1] - p[1]) if len(q) == 4 else np.cross(p[1] - p[0], p[2] - p[0]); N[list(q)] += n
    return unit(N)
def links(n, f):
    L = [set() for _ in range(n)]
    for q in f:
        for a, b in zip(q, q[1:] + q[:1]): L[a].add(b); L[b].add(a)
    return [np.array(sorted(x), int) for x in L]
def even(N, L, times, keep=2.):
    """Normals (or any vectors) averaged with their neighbours."""
    for _ in range(times): N = unit(np.array([N[i] * keep + N[l].sum(0) if len(l) else N[i] for i, l in enumerate(L)]))
    return N
def rims(f):
    """The open edges as ordered loops, running the way the faces do."""
    E = {}
    for q in f:
        for a, b in zip(q, q[1:] + q[:1]): E[a, b] = 1
    nxt = {}
    for a, b in E:
        if (b, a) not in E: nxt.setdefault(a, []).append(b)
    out = []
    while nxt:
        a = next(iter(nxt)); loop = [a]; c = a
        while c in nxt:
            b = nxt[c].pop()
            if not nxt[c]: del nxt[c]
            if b == a: break
            loop.append(b); c = b
        out.append(loop)
    return [l for l in out if len(l) > 2]
def part(v, f, m, w='Head', **k): return dict(v=np.asarray(v, float), f=[tuple(int(i) for i in q) for q in f], m=m, w=w, **k)
def grid(P, closed=False, flip=False):
    """Faces over an array (rows, columns, 3); closed joins the last column to the first."""
    P = np.asarray(P, float); r, c = P.shape[:2]; f = []
    for j in range(r - 1):
        for i in range(c if closed else c - 1): k = (i + 1) % c; q = (j * c + i, j * c + k, (j + 1) * c + k, (j + 1) * c + i); f.append(q[::-1] if flip else q)
    return P.reshape(-1, 3), f
def mirrored(p, body=None):
    q = dict(p); q['v'] = p['v'] * (-1, 1, 1); q['f'] = [t[::-1] for t in p['f']]
    if isinstance(p['w'], str): q['w'] = swap(p['w'])
    else: q['w'] = p['w'][:, [body.names.index(swap(n)) for n in body.names]]
    return q
def swap(n): return 'Right' + n[4:] if n.startswith('Left') else 'Left' + n[5:] if n.startswith('Right') else n
def both(parts, body=None): return list(parts) + [mirrored(p, body) for p in parts]
def moved(p, R=None, t=(0, 0, 0), about_=(0, 0, 0)):
    q = dict(p); a = np.asarray(about_, float); q['v'] = (p['v'] - a) @ (np.eye(3) if R is None else np.asarray(R)).T + a + np.asarray(t, float); return q
def facing(v, f, out):
    """The faces turned to look away from the point (or along the per-face test) given."""
    v = np.asarray(v); c = 0.
    for q in f: p = v[list(q)]; c += np.cross(p[1] - p[0], p[2] - p[0]) @ (p.mean(0) - out)
    return f if c >= 0 else [q[::-1] for q in f]

def solid(p, thick, bevel=.35, rim=None, inside=True, tuck=.05):
    """An open sheet given its thickness (one number, or one a vertex) inward, its edge bevelled. rim: the edge's own material.
    inside=False closes only a hem of width tuck behind the edge (nothing else of the back is ever seen)."""
    v, f = p['v'], p['f']; N = p.get('n'); N = normals(v, f) if N is None else N; n = len(v); w = p['w']; soft = not isinstance(w, str); thick = np.broadcast_to(np.asarray(thick, float).reshape(-1, 1), (n, 1)); loops = rims(f); O = v.copy(); F = list(f); m = p['m']; M = [m] * len(F) if isinstance(m, str) else list(m); X = [O]; Y = [w] if soft else None; at = n
    if inside: X.append(v - N * thick); at += n; F += [tuple(i + n for i in q[::-1]) for q in f]; M += M[:len(f)]; Y = Y + [w] if soft else None
    for l in loops:
        T = outward(v, N, l); q = np.array(l); k = len(l); h = thick[q]; c = h * bevel; O[q] = v[q] - T * c; a = v[q] - N[q] * c; b = v[q] - N[q] * (h - c); r = [a, b]
        if inside: X[1][q] -= T * c; inner = [n + i for i in l]
        else: r += [v[q] - N[q] * h - T * c, v[q] - N[q] * h * 1.02 - T * tuck]
        base = at; X += r; at += k * len(r); Y = Y + [w[q]] * len(r) if soft else None; rows = [l] + [[base + j * k + i for i in range(k)] for j in range(len(r))] + ([inner] if inside else [])
        for A, B in zip(rows, rows[1:]):
            for i in range(k): j = (i + 1) % k; F.append((A[j], A[i], B[i], B[j])); M.append(rim or (m if isinstance(m, str) else m[0]))
    return part(np.vstack(X), F, M, np.vstack(Y) if soft else w)
def outward(v, N, loop):
    """At each point of an open edge, the way off the sheet: square to the edge, in the surface."""
    q = np.array(loop); a = v[np.roll(q, -1)] - v[np.roll(q, 1)]; t = unit(np.cross(a, N[q]))
    for _ in range(2): t = unit(t * 2 + np.roll(t, 1, 0) + np.roll(t, -1, 0))
    return unit(t - N[q] * dot(t, N[q])[:, None])
def dot(a, b): return (a * b).sum(-1)
def trim(p, width, high, m, thick=None, pick=None, over=.006, back=.6):
    """A binding round the open edges of a sheet: a flat raised band on its face that turns over the edge."""
    v, f = p['v'], p['f']; N = p.get('n'); N = normals(v, f) if N is None else N; out = []; thick = high if thick is None else thick; soft = not isinstance(p['w'], str)
    for l in rims(f):
        q = np.array(l)
        if pick is not None and not pick(v[q]): continue
        T = outward(v, N, l); n = N[q]; a = v[q]; c = high * .45
        rows = [a - T * width - n * high * .6, a - T * width + n * (high - c), a - T * (width - c) + n * high, a + T * (over - c) + n * high, a + T * over + n * (high - c), a + T * over - n * (thick), a - T * (width * back) - n * (thick + .004)]
        P = np.array(rows); k = len(l); g, h = grid(P, True); out.append(part(g, [t[::-1] for t in h], m, np.vstack([p['w'][q]] * len(rows)) if soft else p['w']))
    return out

def cut(v, f, val, others=(), snap=.33):
    """Keeps the part of a mesh where val > 0, cut cleanly along val = 0. A vertex that is almost on the line is put on it, so
    the cut leaves no slivers. others: arrays carried along (weights, normals). Returns v, f, others."""
    v = np.array(v, float); val = np.array(val, float); O = [np.array(o, float) for o in others]; L = links(len(v), f); v0, o0 = v.copy(), [o.copy() for o in O]; k0 = val.copy()
    for i in range(len(v)):
        if k0[i] == 0: continue
        best = None
        for j in L[i]:
            if k0[i] * k0[j] < 0:
                t = k0[i] / (k0[i] - k0[j])
                if t < snap and (best is None or t < best[0]): best = (t, j)
        if best:
            t, j = best; v[i] = mixed(v0[i], v0[j], t); val[i] = 0.
            for o, q in zip(O, o0): o[i] = mixed(q[i], q[j], t)
    made = {}; X = list(v); Y = [list(o) for o in O]; G = []; val = list(val)
    def between(a, b):
        k = (a, b) if a < b else (b, a)
        if k not in made:
            t = val[a] / (val[a] - val[b]); made[k] = len(X); X.append(mixed(v[a], v[b], t))
            for y, o in zip(Y, O): y.append(mixed(o[a], o[b], t))
        return made[k]
    for q in f:
        s = [val[i] for i in q]
        if max(s) <= 0: continue
        if min(s) >= 0: G.append(tuple(q)); continue
        r = []
        for a, b in zip(q, q[1:] + q[:1]):
            if val[a] >= 0: r.append(a)
            if val[a] * val[b] < 0: r.append(between(a, b))
        if len(r) == 5: G += [(r[0], r[1], r[2]), (r[0], r[2], r[3], r[4])]
        elif len(r) > 2: G += [tuple(r)] if len(r) < 5 else [(r[0], r[i], r[i + 1]) for i in range(1, len(r) - 1)]
    used = sorted({i for q in G for i in q}); at = {i: k for k, i in enumerate(used)}; return np.array(X)[used], [tuple(at[i] for i in q) for q in G], [np.array(y)[used] for y in Y]
def trimmed(p, val):
    """A part cut by a value per vertex (or a function of its points)."""
    val = val(p['v']) if callable(val) else val; soft = not isinstance(p['w'], str); v, f, o = cut(p['v'], p['f'], val, [p['w']] if soft else []); return part(v, f, p['m'], o[0] / o[0].sum(1, keepdims=True) if soft else p['w'])
def smoothed(p, times=4, share=.5, rim=True):
    """Relaxed toward each vertex's neighbours; open edges only along themselves."""
    P = p['v'].copy(); f = p['f']; L = links(len(P), f); R = rims(f); edge = np.zeros(len(P), bool)
    for l in R: edge[l] = True
    for _ in range(times):
        Q = P.copy()
        for i, l in enumerate(L):
            if not edge[i] and len(l): Q[i] = P[i] * (1 - share) + P[l].mean(0) * share
        if rim:
            for l in R: q = np.array(l); Q[q] = P[q] * .4 + (P[np.roll(q, 1)] + P[np.roll(q, -1)]) * .3
        P = Q
    q = dict(p); q['v'] = P; q.pop('n', None); return q
def shell(body, field, lift, level=1, soft=20, relax=4, least=.6, m='Cloth', bones=None):
    """Cloth: the body's surface where field(points, weights) > 0, cut along field = 0, lifted off the skin by lift(points) or
    lift(points, normals). least: the share of the lift that smoothing must leave between it and the skin."""
    V, F, W = body.sub(level); N = even(normals(V, F), links(len(V), F), soft); v, f, (w, n) = cut(V, F, field(V, W), (W, N)); h = np.asarray(lift(v, unit(n)) if lift.__code__.co_argcount > 1 else lift(v), float) * np.ones(len(v)); p = part(v + unit(n) * h[:, None], f, m, w / w.sum(1, keepdims=True))
    if relax:
        p = smoothed(p, relax); q, nn, d, _ = body.near(p['v'], bones); p['v'] = p['v'] + nn * np.maximum(h * least - d, 0)[:, None]
    p['n'] = normals(p['v'], p['f']); return p

# ---------------------------------------------------------------- along a limb
class Tube:
    """A limb, the trunk or the neck laid out flat: s runs along it, a round it (degrees), h off the skin."""
    def __init__(s, body, line, bones, side, front, ns=48, na=48, least=.5, smooth=1):
        s.body, s.bones = body, bones; s.C = np.asarray(line, float); d = np.linalg.norm(np.diff(s.C, axis=0), axis=1); s.S = np.r_[0, np.cumsum(d)]; s.L = s.S[-1]; s.side0, s.front0 = np.asarray(side, float), np.asarray(front, float); s.ns, s.na = ns, na; R = np.full((ns, na), np.nan)
        for j, u in enumerate(np.linspace(0, s.L, ns)):
            c, t, x, y = s.frame(u)
            for i in range(na):
                a = 2 * math.pi * i / na; r = x * math.cos(a) + y * math.sin(a); h = body.cast(c + r * 1.2, -r, bones, least)
                if h: k = 1.2 - np.linalg.norm(c + r * 1.2 - h[0]); R[j, i] = k if k > 0 else np.nan
        # where the limb runs into the body there is no skin of its own: carried over from what is beside it
        while np.isnan(R).any():
            Q = np.stack([np.roll(R, 1, 1), np.roll(R, -1, 1), np.vstack([R[1:], R[-1:]]), np.vstack([R[:1], R[:-1]])]); c = (~np.isnan(Q)).sum(0); m = np.where(c > 0, np.nansum(Q, 0) / np.maximum(c, 1), np.nan) if (~np.isnan(R)).any() else np.full_like(R, .1); b = np.isnan(R); R[b] = m[b]
        for _ in range(smooth): R = R * .5 + (np.roll(R, 1, 1) + np.roll(R, -1, 1)) * .15 + (np.vstack([R[1:], R[-1:]]) + np.vstack([R[:1], R[:-1]])) * .1
        s.R = R
    def frame(s, u):
        """Middle, direction along, and the two ways across (side, front) at distance u."""
        u = float(u); c = np.array([np.interp(u, s.S, s.C[:, k]) for k in range(3)]); e = .06
        if u < 0: c = c + unit(s.C[1] - s.C[0]) * u
        if u > s.L: c = c + unit(s.C[-1] - s.C[-2]) * (u - s.L)
        a, b = max(0, u - e), min(s.L, u + e); a, b = (a, b) if b - a > e else ((0, e) if u < e else (s.L - e, s.L)); f = lambda q: np.array([np.interp(q, s.S, s.C[:, k]) for k in range(3)]); t = unit(f(b) - f(a)); y = unit(s.front0 - t * (s.front0 @ t)); x = np.cross(y, t); x = x if x @ s.side0 > 0 else -x; return c, t, x, y
    def skin(s, u, a):
        j = np.clip(u / s.L, 0, 1) * (s.ns - 1); i = (a % 360) / 360 * s.na; j0 = int(min(j, s.ns - 2)); i0 = int(i) % s.na; i1 = (i0 + 1) % s.na; p, q = j - j0, i - int(i); return (s.R[j0, i0] * (1 - q) + s.R[j0, i1] * q) * (1 - p) + (s.R[j0 + 1, i0] * (1 - q) + s.R[j0 + 1, i1] * q) * p
    def at(s, u, a, h=0., round_=0.):
        """round_ (0..1) draws the skin's own shape toward a plain circle of the same girth."""
        c, t, x, y = s.frame(u); r = s.skin(u, a)
        if round_: r = r + (np.mean([s.skin(u, k) for k in range(0, 360, 30)]) - r) * round_
        a = math.radians(a); return c + (x * math.cos(a) + y * math.sin(a)) * (r + h)
    def sheet(s, us, angles, h, closed=False, round_=0.):
        """h: a number or h(u, angle)."""
        g = h if callable(h) else (lambda u, a: h); return np.array([[s.at(u, a, g(u, a), round_) for a in angles] for u in us])
    def w(s, P): return s.body.weights(P, s.bones)

def sleeve(tube, us, h, m, n=28, w=None, round_=0., start=0.):
    """A closed tube round a limb, open at both ends."""
    A = start + np.arange(n) * 360. / n; P = tube.sheet(us, A, h, True, round_); v, f = grid(P, True); f = facing(v, f, None) if False else f; p = part(v, f, m, tube.w(v) if w is None else w); return outwards(p, tube)
def plate(tube, us, angles, h, m, w, round_=0.):
    """A piece of a tube: rows along us, columns over the angles."""
    P = tube.sheet(us, angles, h, False, round_); v, f = grid(P); return outwards(part(v, f, m, tube.w(v) if w is None else w), tube)
def outwards(p, tube):
    v, f = p['v'], p['f']; s = 0.
    for q in f[:: max(1, len(f) // 40)]:
        c = v[list(q)].mean(0); k = min(range(0, 25), key=lambda i: np.linalg.norm(tube.frame(tube.L * i / 24)[0] - c)); n = np.cross(v[q[1]] - v[q[0]], v[q[2]] - v[q[0]]); s += np.sign(n @ (c - tube.frame(tube.L * k / 24)[0]))
    if s < 0: p['f'] = [q[::-1] for q in f]
    return p

# ---------------------------------------------------------------- small parts
def frames(path, up, closed=False):
    P = np.asarray(path, float); n = len(P); T = unit(np.roll(P, -1, 0) - np.roll(P, 1, 0)) if closed else unit(np.gradient(P, axis=0)); U = np.broadcast_to(np.asarray(up, float), P.shape).copy(); U = unit(U - T * dot(U, T)[:, None]); return T, U, np.cross(T, U)
def strap(path, up, wide, thick, m, w, closed=False, bevel=.3, cap=True, sunk=.4, taper=None):
    """A flat band along a path, up being its face at each point. sunk: the share of its thickness below the path."""
    P = np.asarray(path, float); T, U, S = frames(P, up, closed); c = thick * bevel; k = np.ones(len(P)) if taper is None else np.asarray(taper, float); a, b = wide / 2, thick * (1 - sunk); d = -thick * sunk
    prof = [(-a, d), (-a, b - c), (-a + c, b), (a - c, b), (a, b - c), (a, d)]; R = np.array([P + S * (x * k)[:, None] + U * y for x, y in prof]); R = np.swapaxes(R, 0, 1); n = len(prof); v, f = grid(R, True)
    if closed: q = len(P) - 1; f += [(q * n + i, q * n + (i + 1) % n, (i + 1) % n, i) for i in range(n)]
    elif cap: f += [tuple(range(n))[::-1], tuple((len(P) - 1) * n + i for i in range(n))]
    f = [t for q_ in f for t in ([q_] if len(q_) < 5 else [(q_[0], q_[i], q_[i + 1]) for i in range(1, len(q_) - 1)])]
    return part(v, _signed(v, f), m, w if isinstance(w, str) else np.repeat(w, n, 0))
def _signed(v, f):
    """Closed shapes: faces turned so the volume is positive."""
    t = 0.
    for q in f:
        for i in range(1, len(q) - 1): t += np.dot(v[q[0]], np.cross(v[q[i]], v[q[i + 1]]))
    return f if t >= 0 else [q[::-1] for q in f]
def cord(path, r, m, w, sides=8, closed=False, flat=1., up=(0, 0, 1), ends=True):
    """A round cord; r a number or one per point, flat < 1 squashes it along up."""
    P = np.asarray(path, float); T, U, S = frames(P, up, closed); r = np.broadcast_to(np.asarray(r, float), (len(P),)); A = np.arange(sides) * 2 * math.pi / sides; R = np.array([P + (S * math.cos(a) + U * (math.sin(a) * flat)) * r[:, None] for a in A]); v, f = grid(np.swapaxes(R, 0, 1), True); n = len(P)
    if closed: f += [((n - 1) * sides + i, (n - 1) * sides + (i + 1) % sides, (i + 1) % sides, i) for i in range(sides)]
    elif ends:
        v = np.vstack([v, P[0] - T[0] * r[0] * .5, P[-1] + T[-1] * r[-1] * .5]); a, b = len(v) - 2, len(v) - 1; f += [((i + 1) % sides, i, a) for i in range(sides)] + [((n - 1) * sides + i, (n - 1) * sides + (i + 1) % sides, b) for i in range(sides)]
    if not isinstance(w, str): w = np.repeat(w, sides, 0); w = np.vstack([w, w[:1], w[-1:]]) if (not closed and ends) else w
    if not closed and not ends:   # an open tube has no volume to go by: its faces look away from its own middle line
        out_ = (normals(v, f) * (v - np.repeat(P, sides, 0))).sum() >= 0; return part(v, f if out_ else [q[::-1] for q in f], m, w)
    return part(v, _signed(v, f), m, w)
def turned(profile, at, axis, m, w, n=20, side=None, squash=1., arc=None):
    """A shape turned about an axis: profile is (radius, height) pairs."""
    ax = unit(axis); x = np.asarray(side if side is not None else ((1, 0, 0) if abs(ax[0]) < .8 else (0, 1, 0)), float); x = unit(x - ax * (x @ ax)); y = np.cross(ax, x); P = []
    for r, h in profile: P.append([np.asarray(at, float) + ax * h + (x * math.cos(a) + y * (math.sin(a) * squash)) * max(r, 1e-4) for a in np.arange(n) * 2 * math.pi / n])
    v, f = grid(np.array(P), True); return part(v, _signed(v, close(f, len(profile), n)), m, w)
def close(f, rows, n): return f + [tuple(range(n))[::-1][i:i + 1] + () for i in range(0)] + [(0, i + 1, i) for i in range(1, n - 1)] + [((rows - 1) * n, (rows - 1) * n + i, (rows - 1) * n + i + 1) for i in range(1, n - 1)]
def stud(at, axis, r, h, m, w, n=8): return turned([(r, -h * .6), (r, h * .35), (r * .7, h * .85), (r * .25, h)], at, axis, m, w, n)
def disc(at, axis, r, high, m, w, rim=None, thick=.03, n=24, rimw=.16, squash=1., side=None, boss=0.):
    """A domed round plate with a raised rim; returns its parts."""
    b = [(r * .985, -thick), (r * (1 - rimw), high * .22)] + [(r * (1 - rimw) * math.cos(t), high * (.22 + .78 * math.sin(t))) for t in np.linspace(0, math.pi / 2 * .97, 7)[1:]]; out = [turned(b, at, axis, m, w, n, side, squash)]
    if rim: e = r * rimw; out.append(turned([(r - e, -thick), (r, -thick * .9), (r + e * .12, 0), (r, high * .2 + .006), (r - e * .55, high * .34 + .012), (r - e * 1.15, high * .24)], at, axis, rim, w, n, side, squash))
    if boss: out.append(turned([(r * .26, high * .8), (r * .24, high * 1.04 + boss * .5), (r * .12, high * 1.04 + boss)], at, axis, rim or m, w, max(8, n // 2), side, squash))
    return out
def buckle(at, axis, up, wide, tall, m, w, r=.012):
    ax = unit(axis); u = np.asarray(up, float); u = unit(u - ax * (u @ ax)); s = np.cross(u, ax); a = np.asarray(at, float) + ax * r * .6; q = [(-1, -1), (1, -1), (1, 1), (-1, 1)]; k = .72; path = []
    for (x0, y0), (x1, y1) in zip(q, q[1:] + q[:1]):
        for t in (.14, .5, .86): path.append(a + s * mixed(x0, x1, t) * wide / 2 + u * mixed(y0, y1, t) * tall / 2)
    return [cord(path, r, m, w, 6, True, up=ax), cord([a - s * wide * .42 + ax * r * .3, a + ax * r * .9, a + s * wide * .46 + ax * r * .3], r * .75, m, w, 6, up=ax)]
def block(size, r, at=(0, 0, 0), R=None, m='Metal', w='Head', n=2):
    """A box with rounded edges."""
    h = np.asarray(size, float) / 2; r = min(r, h.min() * .98); g = []; ts = np.linspace(0, math.pi / 2, n + 1); xs = lambda q: [-(q - r) - r * math.cos(t) for t in ts] + [(q - r) + r * math.sin(t) for t in ts]
    # rows run bottom to top, each a rounded rectangle
    rows = []
    for t in ts: rows.append((-(h[2] - r) - r * math.cos(t), r * (1 - math.sin(t))))
    for t in ts: rows.append(((h[2] - r) + r * math.sin(t), r * (1 - math.cos(t))))
    P = []
    for z, e in rows:
        ring = []
        for cx, cy, a0 in ((1, 1, 0), (-1, 1, 90), (-1, -1, 180), (1, -1, 270)):
            for t in ts: a = math.radians(a0) + t; q = r - e; ring.append((cx * (h[0] - r) + q * math.cos(a), cy * (h[1] - r) + q * math.sin(a), z))
        P.append(ring)
    P = np.array(P); k = P.shape[1]; v, f = grid(P, True); f = close(f, len(rows), k); v = v @ (np.eye(3) if R is None else np.asarray(R)).T + np.asarray(at, float); return part(v, _signed(v, f), m, w)
def lock(path, wide, thick, m='Hair', w='Head', up=(0, 0, 1), sides=8, tip=.12, root=.75, peak=.35, bend=None):
    """A tapering lock of hair along a path: flat underneath, round above, fullest at peak of its length."""
    P = np.asarray(path, float); n = len(P); T, U, S = frames(P, up); u = np.linspace(0, 1, n); k = np.where(u < peak, mixed(root, 1, ease(u / max(peak, 1e-3))), 1 - (1 - tip) * ease((u - peak) / (1 - peak)) ** 1.15); A = np.arange(sides) * 2 * math.pi / sides; R = []
    for a in A: c, z = math.cos(a), math.sin(a); R.append(P + S * (c * wide / 2 * k)[:, None] + U * ((z if z > 0 else z * .45) * thick * (.35 + .65 * k))[:, None])
    v, f = grid(np.swapaxes(np.array(R), 0, 1), True); v = np.vstack([v, P[0], P[-1] + T[-1] * wide * tip * .5]); a, b = len(v) - 2, len(v) - 1; f += [((i + 1) % sides, i, a) for i in range(sides)] + [((n - 1) * sides + i, (n - 1) * sides + (i + 1) % sides, b) for i in range(sides)]; return part(v, _signed(v, f), m, w)
def curve(points, n=16, closed=False):
    """A smooth line through the points (Catmull and Rom)."""
    p = np.asarray(points, float); k = len(p); out = []; q = (lambda i: p[i % k]) if closed else (lambda i: p[i] if 0 <= i < k else 2 * p[0] - p[1] if i < 0 else 2 * p[-1] - p[-2])
    for t in (np.arange(n) / n * k if closed else np.linspace(0, k - 1, n)):
        i = min(int(t), k - 1 if closed else k - 2); u = t - i; a, b, c, d = q(i - 1), q(i), q(i + 1), q(i + 2); out.append(.5 * ((2 * b) + (c - a) * u + (2 * a - 5 * b + 4 * c - d) * u * u + (3 * b - a - 3 * c + d) * u ** 3))
    return np.array(out)

# ---------------------------------------------------------------- finishing
def creased(p, angle):
    """Faces that meet at more than angle degrees no longer share their corners, so each shades flat to the edge between them."""
    v, f = p['v'], p['f']; N = [unit(np.cross(v[q[1]] - v[q[0]], v[q[2]] - v[q[0]]) + (np.cross(v[q[2]] - v[q[0]], v[q[3]] - v[q[0]]) if len(q) > 3 else 0)) for q in f]; c = math.cos(math.radians(angle)); E = {}; at = [[] for _ in v]
    for k, q in enumerate(f):
        for a, b in zip(q, q[1:] + q[:1]): E.setdefault((min(a, b), max(a, b)), []).append(k)
        for a in q: at[a].append(k)
    X, Y, new = [], [], {}
    for i, fs in enumerate(at):
        g = {k: k for k in fs}
        def root(k):
            while g[k] != k: k = g[k]
            return k
        for k in fs:
            for j in f[k]:
                for o in E.get((min(i, j), max(i, j)), ()) if j != i else ():
                    if o != k and o in g and N[o] @ N[k] > c: g[root(o)] = root(k)
        ids = {}
        for k in fs:
            r = root(k)
            if r not in ids: ids[r] = len(X); X.append(v[i]); Y.append(i)
            new[k, i] = ids[r]
    q = dict(p); q['v'] = np.array(X); q['f'] = [tuple(new[k, i] for i in t) for k, t in enumerate(f)]; q.pop('crease', None)
    if not isinstance(p['w'], str): q['w'] = p['w'][Y]
    return q
def whole(p, least=1e-6):
    """The part without faces that have shrunk to a line or a point (the poles and corners of rounded shapes) and without the points they leave."""
    v, f = p['v'], p['f']; m = [p['m']] * len(f) if isinstance(p['m'], str) else list(p['m']); g, k = [], []; short = np.array([min(np.abs(v[q[i]] - v[q[i - 1]]).max() for i in range(len(q))) for q in f]) < least
    for q, x, s in zip(f, m, short):
        if s: q = tuple(a for i, a in enumerate(q) if np.abs(v[a] - v[q[i - 1]]).max() >= least)
        if len(q) > 2 and (not s or np.linalg.norm(sum(np.cross(v[q[i]] - v[q[0]], v[q[i + 1]] - v[q[0]]) for i in range(1, len(q) - 1))) > least ** 1.5): g.append(tuple(q)); k.append(x)
    if not short.any(): return p
    used = sorted({i for q in g for i in q}); to = {a: b for b, a in enumerate(used)}; r = dict(p); r['v'] = v[used]; r['f'] = [tuple(to[i] for i in q) for q in g]; r['m'] = k; r.pop('n', None)
    if not isinstance(p['w'], str): r['w'] = p['w'][used]
    return r
def weld(parts, body):
    """All parts as one: vertices, faces, a material per face, weights (n, bones)."""
    V, F, M, W = [], [], [], []; at = 0
    for p in parts:
        if p.get('crease'): p = creased(p, p['crease'])
        p = whole(p)
        n = len(p['v']); V.append(p['v']); F += [tuple(i + at for i in q) for q in p['f']]; M += [p['m']] * len(p['f']) if isinstance(p['m'], str) else list(p['m'])
        if isinstance(p['w'], str): w = np.zeros((n, len(body.names))); w[:, body.names.index(body.bone(p['w']))] = 1
        else: w = p['w']
        W.append(w); at += n
    return np.vstack(V), F, M, np.vstack(W)
def few(W, most=4, least=.02):
    """At most four bones to a vertex, as the game skins (of bones that share a weight, the first)."""
    keep = np.zeros(W.shape, bool); np.put_along_axis(keep, np.argsort(-W, 1, kind='stable')[:, :most], True, 1); W = np.where(keep & (W >= least), W, 0.); return W / W.sum(1, keepdims=True)
def triangles(f): return sum(len(q) - 2 for q in f)
