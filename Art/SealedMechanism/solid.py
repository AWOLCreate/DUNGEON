# The geometry kit behind sealed.py: plain Python and numpy, no modelling program.
# V is a point, Part collects triangles (flat slabs with holes, lathed shapes, tubes), Solid is a finished mesh with its
# corner normals and texture places, write_obj puts solids in a file in Unity's axes. tracer.cpp does the heavy ray work.
import os, ctypes, subprocess, tempfile, hashlib
import numpy as np
from math import sin, cos, pi, hypot, sqrt
from shapely import constrained_delaunay_triangles
from shapely.geometry import Polygon, Point
from shapely.geometry.polygon import orient
here = os.path.dirname(os.path.abspath(__file__))

class V(tuple):
    __slots__ = ()
    def __new__(c, p=(0, 0, 0)): return tuple.__new__(c, (float(q) for q in p))
    x = property(lambda s: s[0]); y = property(lambda s: s[1]); z = property(lambda s: s[2])
    def __add__(a, b): return V(p + q for p, q in zip(a, b))
    def __sub__(a, b): return V(p - q for p, q in zip(a, b))
    def __mul__(a, k): return V(p * k for p in a)
    def __truediv__(a, k): return V(p / k for p in a)
    def dot(a, b): return sum(p * q for p, q in zip(a, b))
    def cross(a, b): return V((a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]))
    @property
    def length(a): return sqrt(a.dot(a))
    def normalized(a): return a / (a.length or 1)

def turning(axis, a, at=(0, 0, 0)):
    """4x4: a right-handed turn of a radians about an axis, then a move."""
    x, y, z = V(axis).normalized(); c, s, k = cos(a), sin(a), 1 - cos(a); M = np.eye(4)
    M[:3, :3] = [[c + x * x * k, x * y * k - z * s, x * z * k + y * s], [y * x * k + z * s, c + y * y * k, y * z * k - x * s], [z * x * k - y * s, z * y * k + x * s, c + z * z * k]]; M[:3, 3] = at; return M

def fill(loops):
    """Triangles (anticlockwise, as places in the joined list of loop points) covering an outline with holes."""
    pts = [q for l in loops for q in l]; own = {}
    for i, q in enumerate(pts): own.setdefault((round(q[0], 7), round(q[1], 7)), i)
    shape = Polygon(loops[0], loops[1:])
    if not shape.is_valid: shape = shape.buffer(0)
    out = []
    for t in constrained_delaunay_triangles(shape).geoms:
        ix = []
        for x, y in list(orient(t).exterior.coords)[:3]:
            i = own.get((round(x, 7), round(y, 7)))
            ix.append(i if i is not None else min(range(len(pts)), key=lambda k: (pts[k][0] - x) ** 2 + (pts[k][1] - y) ** 2))
        if len(set(ix)) == 3: out.append(ix)
    return out
def clip_ears(P):
    """A many-sided face, bent a little perhaps, cut into triangles."""
    P = [V(p) for p in P]; n = V()
    for a, b in zip(P, P[1:] + P[:1]): n += a.cross(b)
    ix, out = list(range(len(P))), []
    while len(ix) > 3:
        best = None
        for k in range(len(ix)):
            a, b, c = ix[k - 1], ix[k], ix[(k + 1) % len(ix)]; e, f, g = P[b] - P[a], P[c] - P[b], P[a] - P[c]; m = e.cross(f)
            if m.dot(n) <= 1e-16: continue
            if any(j not in (a, b, c) and all((P[q] - P[p]).cross(P[j] - P[p]).dot(n) > 0 for p, q in ((a, b), (b, c), (c, a))) for j in ix): continue
            s = m.length / (e.dot(e) + f.dot(f) + g.dot(g))
            if best is None or s > best[0]: best = (s, k)
        k = best[1] if best else 1; out.append((ix[k - 1], ix[k], ix[(k + 1) % len(ix)])); ix.pop(k)
    return out + [tuple(ix)]

class Solid:
    """name, pivot; v points from the pivot, f triangles, n and t one per corner, m a material a triangle."""
    def __init__(s, name, pivot, v, f, t, m, crease=50):
        s.name, s.pivot, s.v, s.f, s.t, s.m = name, np.array(pivot, float), np.array(v, float), np.array(f, int), np.array(t, float), np.array(m, int); s.n = s.corner_normals(crease)
    def corner_normals(s, crease):
        # Weighted by area and shared round a point only across edges softer than the crease, so bevels round off and faces stay flat.
        a, b, c = (s.v[s.f[:, i]] for i in range(3)); g = np.cross(b - a, c - a); area = np.linalg.norm(g, axis=1, keepdims=True); u = g / np.maximum(area, 1e-20); lim = cos(np.radians(crease)); root = list(range(3 * len(s.f)))
        def find(i):
            while root[i] != i: root[i] = root[root[i]]; i = root[i]
            return i
        edge = {}
        for k, t in enumerate(s.f.tolist()):
            for i in range(3): p, q = t[i], t[(i + 1) % 3]; edge.setdefault((min(p, q), max(p, q)), []).append((3 * k + i, 3 * k + (i + 1) % 3) if p < q else (3 * k + (i + 1) % 3, 3 * k + i))
        for e in edge.values():
            if len(e) == 2 and u[e[0][0] // 3] @ u[e[1][0] // 3] > lim: root[find(e[0][0])] = find(e[1][0]); root[find(e[0][1])] = find(e[1][1])
        r = np.array([find(i) for i in range(len(root))]); acc = np.zeros((len(r), 3)); np.add.at(acc, r, np.repeat(g, 3, 0)); n = acc[r]; return (n / np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-20)).reshape(-1, 3, 3)
    def keep(s, k): s.f, s.t, s.m, s.n = s.f[k], s.t[k], s.m[k], s.n[k]; return s
    def corners(s, M=None):
        p = s.v[s.f]; return p + s.pivot if M is None else p @ M[:3, :3].T + M[:3, 3]

class Part:
    metres = [1.]; lod = 0; rnd = None      # set by sealed.py
    def __init__(s, name, pivot=(0, 0, 0)): s.name, s.pivot = name, V(pivot); s.v, s.f, s.m, s.uv = [], [], [], []
    def add(s, verts, faces, mat, uvs=None, flat=None):
        """uvs: a place per corner per face, in metres; without them faces are mapped square-on in the unrolled space `flat`."""
        key, idx = {}, []
        for p in verts:
            k = tuple(round(c * 2e6) for c in p)
            if k not in key: key[k] = len(s.v); s.v.append(tuple(p))
            idx.append(key[k])
        flat = flat or verts; k = 1 / s.metres[mat]; ox, oy = s.rnd.random(), s.rnd.random()
        for fi, f in enumerate(faces):
            keep = [i for i in range(len(f)) if idx[f[i]] != idx[f[i - 1]]]
            if len({idx[f[i]] for i in keep}) < 3: continue
            if uvs: uv = [(uvs[fi][i][0] * k + ox, uvs[fi][i][1] * k + oy) for i in keep]
            else:
                ps = [V(flat[f[i]]) for i in keep]; n = V()
                for a, b in zip(ps, ps[1:] + ps[:1]): n += a.cross(b)
                ax = max(range(3), key=lambda i: abs(n[i])); q = [((p[1], p[2]), (p[0], p[2]), (p[0], p[1]))[ax] for p in ps]; uv = [(a * k + ox, b * k + oy) for a, b in q]
            for t in ([(0, 1, 2)] if len(keep) == 3 else clip_ears([s.v[idx[f[i]]] for i in keep])):
                g = [idx[f[keep[i]]] for i in t]
                if len(set(g)) == 3: s.f.append(g); s.m.append(mat); s.uv.append([uv[i] for i in t])
    def slab(s, region, w0, w1, frame, mat, bevel=.002, back=True, bevel_back=True, caps=True):
        """A flat shape with holes, pushed from w0 to w1, its edges cut back by the bevel."""
        if s.lod: bevel = 0
        for one in ([region] if isinstance(region, list) else rings(region)):
            rows = ([(bevel, w0), (0, w0 + bevel)] if bevel and bevel_back else [(0, w0)]) + ([(0, w1 - bevel), (bevel, w1)] if bevel else [(0, w1)]); verts, flat, faces, start = [], [], [], []
            for loop in one:
                n = len(loop); base = len(verts); start.append((base, n)); nrm = mitres(loop)
                for ins, w in rows:
                    for (x, y), (nx, ny) in zip(loop, nrm): p = (x + nx * ins, y + ny * ins, w); flat.append(p); verts.append(frame(*p))
                for r in range(len(rows) - 1):
                    for i in range(n): j = (i + 1) % n; a = base + r * n; faces.append((a + i, a + j, a + n + j, a + n + i))
            for r, flip in ((len(rows) - 1, False), (0, True)) if caps else ():
                if flip and not back: continue
                ix = [b + r * n + i for b, n in start for i in range(n)]
                for t in fill([[flat[b + r * n + i][:2] for i in range(n)] for b, n in start]): a, b_, c = [ix[k] for k in t]; faces.append((a, c, b_) if flip else (a, b_, c))
            s.add(verts, faces, mat, flat=flat)
    def lathe(s, prof, frame, mat, seg=24, a0=0, a1=2 * pi, closed=False):
        """prof: (radius, height) running anticlockwise: out along the bottom, up the outside, back along the top."""
        seg = max(6, int(seg * (.36 if s.lod else .68))) if seg >= 12 else (6 if s.lod else seg)
        if s.lod and len(prof) > 7 and not closed: prof = [prof[0]] + prof[1:-1][::2] + [prof[-1]]
        full = abs(a1 - a0 - 2 * pi) < 1e-6; prof = list(prof) + ([prof[0]] if closed else []); n = len(prof); L = [0]
        for p, q in zip(prof, prof[1:]): L.append(L[-1] + hypot(q[0] - p[0], q[1] - p[1]))
        rm = max(p[0] for p in prof); verts, faces, uvs = [], [], []
        for i in range(seg + 1): a = a0 + (a1 - a0) * (i % seg if full else i) / seg; verts += [frame(r * cos(a), r * sin(a), h) for r, h in prof]
        for i in range(seg):
            for j in range(n - 1): s0, s1 = (a1 - a0) * i / seg * rm, (a1 - a0) * (i + 1) / seg * rm; faces.append((i * n + j, (i + 1) * n + j, (i + 1) * n + j + 1, i * n + j + 1)); uvs.append(((s0, L[j]), (s1, L[j]), (s1, L[j + 1]), (s0, L[j + 1])))
        s.add(verts, faces, mat, uvs)
    def tube(s, path, mat, seg=8):
        """path: (x, y, z, radius)."""
        if s.lod: seg = max(5, seg // 2)
        P = [V(p[:3]) for p in path]; verts, faces = [], []; up = V((0, 0, 1)) if abs((P[1] - P[0]).normalized().z) < .9 else V((1, 0, 0))
        for i, p in enumerate(P):
            d = (P[min(i + 1, len(P) - 1)] - P[max(i - 1, 0)]).normalized(); a = d.cross(up).normalized(); b = d.cross(a); verts += [p + (a * cos(k * 2 * pi / seg) + b * sin(k * 2 * pi / seg)) * path[i][3] for k in range(seg)]
        for i in range(len(P) - 1):
            for k in range(seg): j = (k + 1) % seg; faces.append((i * seg + k, i * seg + j, (i + 1) * seg + j, (i + 1) * seg + k))
        faces.append(tuple(range(seg))[::-1]); faces.append(tuple(range((len(P) - 1) * seg, len(P) * seg))); s.add(verts, faces, mat)
    def done(s): p = s.pivot; return Solid(s.name, p, [(x - p[0], y - p[1], z - p[2]) for x, y, z in s.v], s.f, s.uv, s.m)

def rings(g):
    out = []
    for p in (g.geoms if hasattr(g, 'geoms') else [g]):
        if p.geom_type != 'Polygon' or p.area < 1e-7: continue
        p = orient(p); out.append([clean(r.coords) for r in [p.exterior] + list(p.interiors)])
    return out
def clean(c): c = [tuple(p[:2]) for p in c][:-1]; return [p for i, p in enumerate(c) if hypot(p[0] - c[i - 1][0], p[1] - c[i - 1][1]) > 2e-4]
def mitres(loop):
    """For each corner of an outline, the inward step that moves both its edges in by one."""
    n = len(loop); out = []
    for i in range(n):
        (ax, ay), (bx, by), (cx, cy) = loop[i - 1], loop[i], loop[(i + 1) % n]; l0, l1 = hypot(bx - ax, by - ay) or 1, hypot(cx - bx, cy - by) or 1
        n0, n1 = (-(by - ay) / l0, (bx - ax) / l0), (-(cy - by) / l1, (cx - bx) / l1); d = max(1 + n0[0] * n1[0] + n0[1] * n1[1], .35); out.append(((n0[0] + n1[0]) / d, (n0[1] + n1[1]) / d))
    return out

def write_obj(path, solids, mats, note=''):
    """One named object a part, points from its own pivot, in Unity's axes: (-x, z, -y) of ours, left-handed, y up. The corner order is
    turned round with it, so cross(b - a, c - a) is the outward normal, which is Unity's own rule for a front face."""
    o = open(path, 'w', newline='\n'); o.write('# %s\nmtllib SealedMechanism.mtl\n' % note.replace('\n', '\n# ')); nv = nt = nn = 1; U = lambda a: np.stack([-a[..., 0], a[..., 2], -a[..., 1]], -1)
    def table(tag, a, d):
        r = np.round(a, d) + 0.; q, ix = np.unique(r, axis=0, return_inverse=True); o.write('\n'.join(tag + ' ' + ' '.join('%.*f' % (d, c) for c in p) for p in q) + '\n'); return ix.reshape(-1), len(q)
    for s in solids:
        o.write('o %s\n' % s.name); used = s.v[s.f].reshape(-1, 3); v, a = table('v', U(used), 6); t, b = table('vt', s.t.reshape(-1, 2), 4); n, c = table('vn', U(s.n.reshape(-1, 3)), 4)
        for m in sorted(set(s.m)):
            o.write('usemtl %s\n' % mats[m])
            for k in np.flatnonzero(s.m == m): o.write('f ' + ' '.join('%d/%d/%d' % (v[i] + nv, t[i] + nt, n[i] + nn) for i in (3 * k, 3 * k + 2, 3 * k + 1)) + '\n')
        nv += a; nt += b; nn += c
    o.close()

_lib = None
def lib():
    global _lib
    if _lib is None:
        src = os.path.join(here, 'tracer.cpp'); so = os.path.join(tempfile.gettempdir(), 'sealed-tracer-%s.so' % hashlib.md5(open(src, 'rb').read()).hexdigest()[:10])
        if not os.path.exists(so): subprocess.run(['g++', '-O3', '-march=native', '-ffast-math', '-std=c++17', '-shared', '-fPIC', '-pthread', src, '-o', so + '.tmp%d' % os.getpid()], check=True); os.replace(so + '.tmp%d' % os.getpid(), so)
        _lib = ctypes.CDLL(so); _lib.tree.restype = ctypes.c_void_p; _lib.drop.argtypes = [ctypes.c_void_p]; _lib.crossings.argtypes = [ctypes.c_void_p, ctypes.c_void_p, ctypes.c_void_p]
    return _lib
def ptr(a): return a.ctypes.data_as(ctypes.c_void_p)
class Tree:
    def __init__(s, corners): a = np.ascontiguousarray(corners, np.float32); s.h = lib().tree(ptr(a), len(a)); s.pts = corners.reshape(-1, 3)
    def __del__(s): lib().drop(s.h)
def crossings(A, MA, B, MB): m = np.ascontiguousarray((np.linalg.inv(MA) @ MB)[:3], np.float64); return lib().crossings(A.h, B.h, ptr(m))
