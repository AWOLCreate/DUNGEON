# Clay in Python: shapes added and cut with soft joins, meshed finely enough to sculpt on. See clay.c.
#   c=Clay(); c.ball(at,radii); c.limb(a,b,ra,rb); c.horn([...]); c.cut().limb(...); c.groove(...); ob=c.mesh('Claw',.01,detail)
import ctypes, os, subprocess, numpy as np, bpy
from mathutils import Vector as V, Quaternion as Q
from math import *
_here = os.path.dirname(os.path.abspath(__file__)); _so = '/tmp/clay.so'
if not os.path.exists(_so) or os.path.getmtime(_so) < os.path.getmtime(os.path.join(_here, 'clay.c')):
    subprocess.run(['gcc', '-O3', '-march=native', '-ffast-math', '-fopenmp', '-shared', '-fPIC', os.path.join(_here, 'clay.c'), '-o', _so, '-lm'], check=True)
_c = ctypes.CDLL(_so); F = ctypes.POINTER(ctypes.c_float)
_T = np.dtype([('kind', 'i4'), ('op', 'i4'), ('k', 'f4'), ('a', 'f4', 3), ('b', 'f4', 3), ('r', 'f4', 4), ('q', 'f4', 4)])
def _p(a): return a.ctypes.data_as(F)


def fbm(p, scale, octaves=5, gain=.5): p = np.ascontiguousarray(p, np.float32); o = np.empty(len(p), np.float32); _c.fbm(_p(p), ctypes.c_long(len(p)), ctypes.c_float(scale), octaves, ctypes.c_float(gain), _p(o)); return o
def cells(p, scale, loose=1.0): p = np.ascontiguousarray(p, np.float32); a, b = np.empty(len(p), np.float32), np.empty(len(p), np.float32); _c.cells(_p(p), ctypes.c_long(len(p)), ctypes.c_float(scale), ctypes.c_float(loose), _p(a), _p(b)); return a, b
def lay(v, f, x, turns):
    # x evened out over the surface, a few steps: what is left when it is taken from the original is the detail.
    i = f.ravel(); j = f[:, [1, 2, 0]].ravel(); n = len(v); c = np.bincount(i, minlength=n).astype(np.float32).clip(1); x = x.astype(np.float32).reshape(n, -1).copy()
    for _ in range(turns): x = np.stack([(np.bincount(i, x[j, k], n) / c) for k in range(x.shape[1])], 1).astype(np.float32) * .6 + .4 * x
    return x


def smooth(x, a, b): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)


MADE, ALL = [], []     # every part meshed, and every shape added to anything: what shades what


def shade(step=.045):
    # How hidden each point is, from the distance field of the whole sculpt: hollows, and what stands over them.
    from scipy.ndimage import map_coordinates
    c = Clay(); c.ops = [(k, 0, 0, a, b, r, q) for k, o, _, a, b, r, q in ALL if k != 4]; g, org = c.solve(step, pad=.8)
    for m in MADE:
        v, n = m['v'], m['n']; dark = np.zeros(len(v), np.float32); w = 1.0
        for h in (.06, .13, .28, .60): p = (v + n * h - org) / step; d = map_coordinates(g, p.T, order=1, mode='nearest'); dark += w * np.clip(h - d, 0, h) / h; w *= .72
        m['ao'] = np.clip(1 - dark / 2.0, 0, 1)
        base = lay(v, m['f'], v, 3); m['cv'] = ((v - base) * n).sum(1) / m['step']; wide = lay(v, m['f'], base, 14); m['cm'] = ((base - wide) * n).sum(1) / m['step']


def colour(recipes):
    # Paint each part, point by point, with its material's recipe: (part) -> rgb, roughness, metal.
    for m in MADE:
        c, r, k = recipes[m['mat']](m); me = m['ob'].data; n = len(m['v']); a = me.attributes.new('Col', 'FLOAT_COLOR', 'POINT'); q = np.ones((n, 4), np.float32); q[:, :3] = c; a.data.foreach_set('color', q.ravel())
        for name, x in (('Rgh', r), ('Met', k)): a = me.attributes.new(name, 'FLOAT', 'POINT'); a.data.foreach_set('value', np.broadcast_to(np.asarray(x, np.float32), (n,)).copy())


class Clay:
    def __init__(s, k=.05): s.ops = []; s.k = k; s.op = 0; s.deep = 0
    def _add(s, kind, a, b=(0, 0, 0), r=(0, 0, 0, 0), q=None, k=None):
        q = (q or Q((1, 0, 0, 0))).inverted(); r = (list(r) + [0, 0, 0, 0])[:4]
        if s.op == 3: r[3] = s.deep
        s.ops.append((kind, s.op, s.k if k is None else k, tuple(a), tuple(b), tuple(r), (q.w, q.x, q.y, q.z))); return s
    def add(s): s.op = 0; return s
    def cut(s): s.op = 1; return s
    def keep(s): s.op = 2; return s
    def groove(s, deep): s.op = 3; s.deep = deep; return s      # follows whatever surface it is laid over; negative raises a rib
    def ball(s, at, r, q=None, k=None): return s._add(0, at, r=(r,) * 3 if isinstance(r, (int, float)) else r, q=q, k=k)
    def limb(s, a, b, ra, rb, k=None): return s._add(1, a, b, (ra, rb), k=k)
    def box(s, at, half, round=.02, q=None, k=None): return s._add(2, at, r=(*half, round), q=q, k=k)
    def ring(s, at, R, r, q=None, k=None): return s._add(3, at, r=(R, r), q=q, k=k)
    def below(s, at, q=None, k=None): return s._add(4, at, q=q, k=k)
    def chain(s, pts, k=None):
        # A curve of round cones: (x,y,z,r) ...
        for a, b in zip(pts, pts[1:]): s.limb(a[:3], b[:3], a[3], b[3], k)
        return s
    def horn(s, p, d, length, r, bend=(0, 0, 0), n=5, k=None, tip=.03):
        p, d, e = V(p), V(d).normalized(), V(bend); return s.chain([(*(p + d * length * t + e * t * t * length), max(r * tip, r * (1 - t) ** .85)) for t in np.linspace(0, 1, n + 1)], k)

    def solve(s, step, pad=.06, box=None):
        ps = np.zeros(len(s.ops), _T)
        for i, o in enumerate(s.ops): ps[i] = o
        lo, hi = np.full(3, 1e9), np.full(3, -1e9)
        for o in s.ops:
            if o[1] != 0: continue
            r = max(o[5][:2]) if o[0] == 1 else (o[5][0] + o[5][1] if o[0] == 3 else (max(o[5][:3]) if o[0] == 0 else sum(o[5][:3])))
            for c in ([o[3], o[4]] if o[0] == 1 else [o[3]]): lo = np.minimum(lo, np.array(c) - r); hi = np.maximum(hi, np.array(c) + r)
        if box: lo, hi = np.maximum(lo, box[0]), np.minimum(hi, box[1])
        lo -= pad; hi += pad; dim = np.ceil((hi - lo) / step).astype(np.int32) + 1; out = np.empty(int(np.prod(dim.astype(np.int64))), np.float32); org = lo.astype(np.float32)
        _c.field(ps.ctypes.data_as(ctypes.c_void_p), len(ps), _p(org), ctypes.c_float(step), dim.ctypes.data_as(ctypes.POINTER(ctypes.c_int)), _p(out)); return out.reshape(dim), org

    def mesh(s, name, step, detail=None, mat=None, box=None):
        from skimage.measure import marching_cubes
        g, org = s.solve(step, box=box); v, f, n, _ = marching_cubes(g, 0, spacing=(step,) * 3, allow_degenerate=False, gradient_direction='descent'); v = v.astype(np.float32) + org; n = -n.astype(np.float32)
        paint = {}
        if detail:
            out = detail(v, n); out, paint = out if isinstance(out, tuple) else (out, {}); v = v + n * out[:, None].astype(np.float32)
        o = build(name, v, f, mat, paint); MADE.append(dict(ob=o, v=v, n=n, f=f, mat=mat, paint=paint, step=step)); ALL.extend(q for q in s.ops if q[1] == 0); return o


def build(name, v, f, mat=None, paint=None, smooth_=True):
    me = bpy.data.meshes.new(name); n, m = len(v), len(f); me.vertices.add(n); me.vertices.foreach_set('co', np.asarray(v, np.float32).ravel()); me.loops.add(m * 3); me.loops.foreach_set('vertex_index', np.asarray(f, np.int32).ravel())
    me.polygons.add(m); me.polygons.foreach_set('loop_start', np.arange(0, m * 3, 3, dtype=np.int32)); me.update(calc_edges=True); me.validate()
    if smooth_: me.shade_smooth()
    for k, w in (paint or {}).items(): a = me.attributes.new(k, 'FLOAT', 'POINT'); a.data.foreach_set('value', np.asarray(w, np.float32))
    o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o)
    if mat: me.materials.append(bpy.data.materials.get(mat) or bpy.data.materials.new(mat))
    return o
