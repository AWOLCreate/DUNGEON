# The sealed mechanism: a free-standing round vault with working clockwork, every moving part its own object.
#   python Art/SealedMechanism/textures.py        (once: writes Textures/)
#   python Art/SealedMechanism/sealed.py          (or: blender -b -P Art/SealedMechanism/sealed.py)   writes the FBX and motion.json
#   check.py measures meshing and clipping, preview.py draws the pictures; both load this file.
# Needs numpy and shapely beside bpy. Metres, Blender z up, origin at the floor's centre, cog sockets toward -y (Unity +z).
import bpy, bmesh, json, os, sys, random
import numpy as np
from math import sin, cos, tan, pi, radians as rad, degrees as deg, atan, atan2, acos, sqrt, hypot, floor
from mathutils import Vector as V, Matrix
from mathutils.geometry import tessellate_polygon, delaunay_2d_cdt
from shapely.geometry import Polygon, LineString, Point, box as rect
from shapely.geometry.polygon import orient
from shapely.ops import unary_union
from shapely import affinity
here = os.path.dirname(os.path.abspath(__file__))
PAL = {k: v for k, v in json.load(open(os.path.join(here, 'palette.json'))).items() if k[0] != '_'}
MATS = list(PAL); STONE, BRONZE, IRON, BRASS, STEEL = range(5)
METRES = [PAL[k]['metres'] for k in MATS]

# ---- Mesh building -------------------------------------------------------------------------------------------------------
# A frame maps local (u, v, w) to the world and is right-handed: a shape is drawn in (u, v) and pushed along w.
def zframe(x=0, y=0, z=0, a=0):
    c, s = cos(a), sin(a); return lambda u, v, w: (x + c * u - s * v, y + s * u + c * v, z + w)
def front(x=0, z=0, a=0):                      # seen from the front: u right, v up, w toward the viewer (w = -y)
    c, s = cos(a), sin(a); return lambda u, v, w: (x + c * u - s * v, -w, z + s * u + c * v)
def bent(R):                                   # wrapped round the drum: u along the wall at radius R, v up, w outward from the axis
    return lambda u, v, w: (w * cos(u / R), w * sin(u / R), v)
def radial(a, z=0, r=0):                       # looking at the axis from outside: u tangent, v up, w outward
    c, s = cos(a), sin(a); return lambda u, v, w: (c * (w + r) - s * u, s * (w + r) + c * u, z + v)
def tangent(a, r, z):                          # axis along the rim: w tangent, u outward... kept right-handed
    c, s = cos(a), sin(a); return lambda u, v, w: (c * (r + v) - s * w, s * (r + v) + c * w, z + u)

class Part:
    def __init__(self, name, pivot=(0, 0, 0)): self.name, self.pivot = name, V(pivot); self.v, self.f, self.m, self.uv = [], [], [], []
    def add(self, verts, faces, mat, uvs=None, flat=None):
        """uvs: one (u, v) per corner per face; otherwise boxes are mapped in the unrolled space `flat`."""
        key, idx = {}, []
        for p in verts:
            k = tuple(round(c * 2e6) for c in p)
            if k not in key: key[k] = len(self.v); self.v.append(tuple(p))
            idx.append(key[k])
        flat = flat or verts; k = 1 / METRES[mat]; ox, oy = random.random(), random.random()
        for fi, f in enumerate(faces):
            g = [idx[i] for i in f]; keep = [i for i in range(len(g)) if g[i] != g[i - 1]]
            if len({g[i] for i in keep}) < 3: continue
            if uvs: uv = [uvs[fi][i] for i in keep]; uv = [(a * k + ox, b * k + oy) for a, b in uv]
            else:
                ps = [V(flat[f[i]]) for i in range(len(f))]; n = V()
                for a, b in zip(ps, ps[1:] + ps[:1]): n += a.cross(b)
                ax = max(range(3), key=lambda i: abs(n[i])); q = [((p.y, p.z), (p.x, p.z), (p.x, p.y))[ax] for p in ps]
                uv = [(q[i][0] * k + ox, q[i][1] * k + oy) for i in keep]
            self.f.append([g[i] for i in keep]); self.m.append(mat); self.uv.append(uv)
    def slab(self, region, w0, w1, frame, mat, bevel=.002, seg=1, back=True, bevel_back=True, caps=True, near=False):
        """A flat shape with holes, pushed from w0 to w1, its edges rounded."""
        loops = region if isinstance(region, list) else rings(region)
        if LOD: bevel = 0; seg = 0
        for one in ([loops] if isinstance(region, list) else loops):
            steps = [(bevel * (1 - sin(i / seg * pi / 2)), bevel * (1 - cos(i / seg * pi / 2))) for i in range(seg, -1, -1)] if bevel else [(0, 0)]
            # steps run from the wall (no inset, full depth in) to the cap (inset, at the surface)
            steps = [(b_, a_) for a_, b_ in steps][::-1] if bevel else steps
            rows = []
            if bevel and bevel_back: rows += [(i, w0 + d) for i, d in steps[::-1]]
            else: rows += [(0, w0)]
            rows += [(i, w1 - d) for i, d in steps]
            verts, flat, faces, start = [], [], [], []
            for loop in one:
                n = len(loop); base = len(verts); start.append((base, n)); nrm = mitres(loop)
                for ins, w in rows:
                    for (x, y), (nx, ny) in zip(loop, nrm): p = (x + nx * ins, y + ny * ins, w); flat.append(p); verts.append(frame(*p))
                for r in range(len(rows) - 1):
                    for i in range(n): j = (i + 1) % n; a = base + r * n; faces.append((a + i, a + j, a + n + j, a + n + i))
            for r, flip in ((len(rows) - 1, False), (0, True)):
                if flip and not back: continue
                if not caps: continue
                ix = [b + r * n + i for b, n in start for i in range(n)]
                tris = fill([[flat[b + r * n + i][:2] for i in range(n)] for b, n in start]) if near else tessellate_polygon([[V((flat[b + r * n + i][0], flat[b + r * n + i][1], 0)) for i in range(n)] for b, n in start])
                for t in tris:
                    a, b_, c = [ix[k] for k in t]; A, B, C = flat[a], flat[b_], flat[c]; s = (B[0] - A[0]) * (C[1] - A[1]) - (B[1] - A[1]) * (C[0] - A[0])
                    if abs(s) < 1e-12: continue
                    faces.append((a, b_, c) if (s > 0) != flip else (a, c, b_))
            self.add(verts, faces, mat, flat=flat)
    def lathe(self, prof, frame, mat, seg=24, a0=0, a1=2 * pi, closed=False):
        """prof: (r, h) running anticlockwise (out along the bottom, up the outside, back along the top)."""
        seg = max(6, int(seg * (.36 if LOD else .72))) if seg >= 12 else (6 if LOD else seg)
        if LOD and len(prof) > 7 and not closed: prof = [prof[0]] + prof[1:-1][::2] + [prof[-1]]
        full = abs(a1 - a0 - 2 * pi) < 1e-6; prof = list(prof) + ([prof[0]] if closed else []); n = len(prof); L = [0]
        for p, q in zip(prof, prof[1:]): L.append(L[-1] + hypot(q[0] - p[0], q[1] - p[1]))
        rm = max(p[0] for p in prof); verts, faces, uvs = [], [], []
        for i in range(seg + 1):
            a = a0 + (a1 - a0) * (i % seg if full else i) / seg
            verts += [frame(r * cos(a), r * sin(a), h) for r, h in prof]
        for i in range(seg):
            for j in range(n - 1):
                faces.append((i * n + j, (i + 1) * n + j, (i + 1) * n + j + 1, i * n + j + 1)); s0, s1 = (a1 - a0) * i / seg * rm, (a1 - a0) * (i + 1) / seg * rm
                uvs.append(((s0, L[j]), (s1, L[j]), (s1, L[j + 1]), (s0, L[j + 1])))
        self.add(verts, faces, mat, uvs)
        if not full and closed:
            for i, fl in ((0, False), (seg, True)):
                ix = [i * n + j for j in range(n - 1)]; self.add(verts, [ix if fl else ix[::-1]], mat)
    def tube(self, path, mat, seg=8):
        """path: (x, y, z, radius); round ends."""
        if LOD: seg = max(5, seg // 2)
        P = [V(p[:3]) for p in path]; verts, faces = [], []; up = V((0, 0, 1)) if abs((P[1] - P[0]).normalized().z) < .9 else V((1, 0, 0))
        for i, p in enumerate(P):
            d = (P[min(i + 1, len(P) - 1)] - P[max(i - 1, 0)]).normalized(); a = d.cross(up).normalized(); b = d.cross(a)
            verts += [tuple(p + (a * cos(k * 2 * pi / seg) + b * sin(k * 2 * pi / seg)) * path[i][3]) for k in range(seg)]
        for i in range(len(P) - 1):
            for k in range(seg): j = (k + 1) % seg; faces.append((i * seg + k, i * seg + j, (i + 1) * seg + j, (i + 1) * seg + k))
        faces.append(tuple(range(seg))[::-1]); faces.append(tuple(range((len(P) - 1) * seg, len(P) * seg))); self.add(verts, faces, mat)
    def make(self):
        me = bpy.data.meshes.new(self.name); p = self.pivot
        me.from_pydata([(x - p.x, y - p.y, z - p.z) for x, y, z in self.v], [], self.f)
        used = sorted(set(self.m)); slot = {m: i for i, m in enumerate(used)}
        for m in used: me.materials.append(material(m))
        me.polygons.foreach_set('material_index', [slot[m] for m in self.m]); me.polygons.foreach_set('use_smooth', [True] * len(self.f))
        uv = me.uv_layers.new(name='UVMap'); uv.data.foreach_set('uv', [c for f in self.uv for q in f for c in q])
        me.update(); me.set_sharp_from_angle(angle=rad(50)); o = bpy.data.objects.new(self.name, me); bpy.context.scene.collection.objects.link(o); o.location = p
        w = o.modifiers.new('W', 'WEIGHTED_NORMAL'); w.keep_sharp = True; w.weight = 60; t = o.modifiers.new('T', 'TRIANGULATE'); t.keep_custom_normals = True
        done = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); o.modifiers.clear(); o.data = done; done.name = self.name; bpy.data.meshes.remove(me)
        return o

def fill(loops):
    """Triangles that join neighbouring points only, for shapes about to be bent round the drum."""
    p = [V(q) for l in loops for q in l]; e, b = [], 0
    for l in loops: e += [(b + i, b + (i + 1) % len(l)) for i in range(len(l))]; b += len(l)
    v, _, t, orig, *_r = delaunay_2d_cdt(p, e, [], 0, 1e-7); shape = Polygon(loops[0], loops[1:]).buffer(0)
    own = [o[0] if o else min(range(len(p)), key=lambda k: (p[k] - v[i]).length) for i, o in enumerate(orig)]
    return [[own[i] for i in q] for q in t if shape.contains(Point(*(sum((v[i] for i in q), V((0, 0))) / 3)))]
def rings(g):
    out = []
    for p in (g.geoms if hasattr(g, 'geoms') else [g]):
        if p.geom_type != 'Polygon' or p.area < 1e-7: continue
        p = orient(p); out.append([clean(r.coords) for r in [p.exterior] + list(p.interiors)])
    return out
def clean(c):
    c = [tuple(p[:2]) for p in c][:-1]; return [p for i, p in enumerate(c) if hypot(p[0] - c[i - 1][0], p[1] - c[i - 1][1]) > 2e-4]
def mitres(loop):
    n = len(loop); out = []
    for i in range(n):
        (ax, ay), (bx, by), (cx, cy) = loop[i - 1], loop[i], loop[(i + 1) % n]; l0, l1 = hypot(bx - ax, by - ay) or 1, hypot(cx - bx, cy - by) or 1
        n0, n1 = (-(by - ay) / l0, (bx - ax) / l0), (-(cy - by) / l1, (cx - bx) / l1); d = 1 + n0[0] * n1[0] + n0[1] * n1[1]; d = max(d, .35)
        out.append(((n0[0] + n1[0]) / d, (n0[1] + n1[1]) / d))
    return out
def polar(r, a): return (r * cos(a), r * sin(a))
def circle(r, n=None, x=0, y=0, hole=False):
    n = n or 24
    if LOD: n = max(6, int(n * .55))
    p = [(x + r * cos(i * 2 * pi / n), y + r * sin(i * 2 * pi / n)) for i in range(n)]; return p[::-1] if hole else p
def disc(r, n=24, x=0, y=0): return Polygon(circle(r, n, x, y))
def sector(r0, r1, a0, a1, n):
    if LOD: n = max(1, n // 2)
    return Polygon([polar(r1, a0 + (a1 - a0) * i / n) for i in range(n + 1)] + [polar(r0, a1 + (a0 - a1) * i / n) for i in range(n + 1)])
def densify(g, ds):
    """Points added on every edge so a flat shape bends smoothly round the drum."""
    def go(c):
        out = []
        for (x0, y0), (x1, y1) in zip(c, c[1:]):
            n = max(1, int(np.ceil(abs(x1 - x0) / ds - 1e-6))); out += [(x0 + (x1 - x0) * i / n, y0 + (y1 - y0) * i / n) for i in range(n)]
        return out + [out[0]]
    return Polygon(go([p[:2] for p in g.exterior.coords]), [go([p[:2] for p in r.coords]) for r in g.interiors])
def hump(r, w, h=0):     # a rivet, low dome
    return [(r, h), (r * .72, h + w * .8), (0, h + w)]

def material(i):
    k = MATS[i]; m = bpy.data.materials.get(k)
    if m: return m
    p = PAL[k]; m = bpy.data.materials.new(k); m.use_nodes = True; nt = m.node_tree; b = nt.nodes['Principled BSDF']
    def tex(s, non):
        t = nt.nodes.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(os.path.join(here, 'Textures', k + s + '.png'), check_existing=True)
        if non: t.image.colorspace_settings.name = 'Non-Color'
        return t
    c, n, g = tex('', False), tex('_N', True), tex('_M', True); g.image.alpha_mode = 'CHANNEL_PACKED'
    nt.links.new(c.outputs[0], b.inputs['Base Color']); nm = nt.nodes.new('ShaderNodeNormalMap'); nm.inputs[0].default_value = .8
    nt.links.new(n.outputs[0], nm.inputs[1]); nt.links.new(nm.outputs[0], b.inputs['Normal']); nt.links.new(g.outputs[0], b.inputs['Metallic'])
    inv = nt.nodes.new('ShaderNodeMath'); inv.operation = 'SUBTRACT'; inv.inputs[0].default_value = 1; nt.links.new(g.outputs[1], inv.inputs[1]); nt.links.new(inv.outputs[0], b.inputs['Roughness'])
    return m

# ---- Gearing -------------------------------------------------------------------------------------------------------------
M = .019; ALPHA = rad(25); ADD, DED, LASH = .88 * M, 1.12 * M, .075 * M     # one module for every wheel
def inv_(a): return tan(a) - a
def tooth(z, add=ADD, ded=DED, lash=LASH, n=3):
    """Half of one involute tooth: (radius, half-angle) from root to tip, n points on the flank (1: a straight flank, always inside the true curve). z need not be whole (bevel wheels use a virtual count)."""
    r = z * M / 2; rb = r * cos(ALPHA); ra, rd = r + add, r - ded; half = pi / 2 / z - lash / 2 / r
    def psi(q): return half + inv_(ALPHA) - inv_(acos(min(1, rb / q)))
    if LOD or n == 1: return [(rd, half + .11 * M / rd), (ra, psi(ra))]
    lo = max(rb * 1.0005, rd); qs = [lo + (ra - lo) * (i / (n - 1)) for i in range(n)]
    return ([(rd, psi(lo) + .17 * M / rd)] if rd < lo - .0006 else []) + [(q, psi(q)) for q in qs]
def outline(z, **k):
    h = tooth(z, **k); out = []
    for i in range(z):
        a = i * 2 * pi / z; out += [polar(r, a - p) for r, p in h] + [polar(r, a + p) for r, p in h[::-1]]
    return out
def mates(z1, t1, z2, c1, c2, internal=False):
    """Rest angle and ratio of wheel 2 so its teeth fit wheel 1's (angles anticlockwise in the plane both lie in)."""
    b = atan2(c2[1] - c1[1], c2[0] - c1[0])
    if internal: return b + (t1 - b) * z1 / z2, z1 / z2
    return b + pi - (t1 - b) * z1 / z2 + pi / z2, -z1 / z2
def windows(r0, r1, n, spoke, corner=.012, turn=0, fine=False):
    """The openings between spokes, with rounded corners."""
    out = []
    ring_ = Polygon(circle_(r1, 48)).difference(Polygon(circle_(r0, 32)))
    bars = unary_union([affinity.rotate(rect(0, -spoke / 2, r1 * 1.1, spoke / 2), i * 360 / n + turn, origin=(0, 0)) for i in range(n)])
    for g in ring_.difference(bars).geoms:
        g = g.buffer(-corner).buffer(corner * .98, quad_segs=2 if fine and not LOD else 1).simplify(.0009 if fine and not LOD else .004)
        if g.area > 1e-5: out.append(clean(orient(g).exterior.coords)[::-1])
    return out
def circle_(r, n): return [(r * cos(i * 2 * pi / n), r * sin(i * 2 * pi / n)) for i in range(n)]
def wheel(p, z, fr, w, t, mat, bore, spokes=5, spoke=.02, rim=.02, hub=.035, hubmat=None, trim=True, hubup=.008, hubdown=.006, seg=1, bevel=.0022, n=2, bb=False):
    """A toothed wheel centred on w, t thick, on its own shaft hole."""
    r = z * M / 2; root = r - DED; rin = root - rim; holes = windows(hub * 1.02, rin, spokes, spoke) if spokes and not LOD else []
    p.slab([outline(z, n=n)] + ([circle(bore, 14, hole=True)] if bore > .02 else []) + holes, w - t / 2, w + t / 2, fr, mat, bevel, seg, bevel_back=bb)
    if trim and not LOD and rin > .05:
        a, b = w - t / 2 - .003, w + t / 2 + .003; p.lathe([(rin + rim * .2, a), (root - rim * .2, a), (root - rim * .2, b), (rin + rim * .2, b)], fr, mat, 40, closed=True)
    a, b = w - t / 2 - hubdown, w + t / 2 + hubup
    if LOD or not bevel: p.lathe([(0, a), (hub, a), (hub, b), (0, b)], fr, mat if hubmat is None else hubmat, 16); return
    p.lathe([(bore * .9, a), (hub * .9, a), (hub, a + .003), (hub, b - .004), (hub * .86, b), (bore * .9, b)], fr, mat if hubmat is None else hubmat, 18)
def shaft(p, fr, w0, w1, r=.014, mat=STEEL, seg=10): p.lathe([(0, w0), (r, w0), (r, w1), (0, w1)], fr, mat, seg)
def bevel_wheel(p, z, mate, fr, turn, mat, fw, bore, back, backr):
    """A bevel wheel whose cone meets its mate's at the frame's origin; teeth by Tredgold's approximation."""
    r, rm = z * M / 2, mate * M / 2; d = atan(z / mate); L = hypot(r, rm); prof = tooth(z / cos(d), n=1); r0 = r / cos(d); big, small, k = [], [], 1 - fw / L
    for i in range(z):
        for q, s in [(q, -s) for q, s in prof] + prof[::-1]:
            a = turn + i * 2 * pi / z + s / cos(d); rr = r + (q - r0) * cos(d); h = rm - (q - r0) * sin(d)
            big.append((*polar(rr, a), h)); small.append((*polar(rr * k, a), h * k))
    if LOD: bore += .02 if z > 20 else 0; p.lathe([(bore, h - .02), (r * k, small[0][2]), (r, big[0][2]), (r, back), (bore, back)], fr, mat, 40, closed=True); return
    n = len(big); ang = [atan2(b[1], b[0]) for b in big]
    rows = [[(*polar(backr, a), back) for a in ang], big, small, [(*polar(bore, a), small[0][2] * 1.0) for a in ang], [(*polar(bore, a), back) for a in ang]]
    vs = [v for row in rows for v in row]; fs = [(j * n + i, j * n + (i + 1) % n, ((j + 1) % 5) * n + (i + 1) % n, ((j + 1) % 5) * n + i) for j in range(5) for i in range(n)]
    if back > 0 and sum(V(vs[f[0]]).dot((V(vs[f[1]]) - V(vs[f[0]])).cross(V(vs[f[2]]) - V(vs[f[0]]))) for f in fs) < 0: fs = [f[::-1] for f in fs]
    p.add([fr(*v) for v in vs], fs, mat, flat=vs)

# ---- Where everything stands ---------------------------------------------------------------------------------------------
Zc = .882                                       # the clock's centre on the front plate
DIST = (20 + 12) * M / 2                        # a cog beside an idler
def on(a, r=DIST): return (r * cos(rad(a)), Zc + r * sin(rad(a)))
SOCKET = [on(210), on(90), on(330)]             # in the order the drive reaches them
PB, PC = on(150), on(30); PA = (SOCKET[0][0], SOCKET[0][1] - DIST); PD = (SOCKET[2][0], SOCKET[2][1] - DIST)
PLANE = .642; RE = (10 + 18) * M / 2; ZE = PD[1] + sqrt(RE ** 2 - PD[0] ** 2); YE = .445     # wheel E behind the pendulum
SAT = (36 + 12) * M / 2; STEP = 2 * deg(np.arcsin(DIST / 2 / SAT))                          # upright shafts round the core
AZ = {'G': 90, 'I': 90 - STEP, 'K': 90 + STEP, 'H': 90 - 2 * STEP, 'J': 90 - 3 * STEP, 'L': 90 + 2 * STEP, 'M': 90 + 3 * STEP}
AT = {k: polar(SAT, rad(a)) for k, a in AZ.items()}
rest, ratio, count = {'A': 0.}, {'A': 1.}, {}
def link(b, a, za, zb, ca, cb, internal=False):
    t, r = mates(za, rest[a], zb, ca, cb, internal); rest[b] = t; ratio[b] = ratio[a] * r; TRAIN.append(dict(driver=a, driven=b, teeth=[za, zb], internal=internal, centres=[list(map(float, ca)), list(map(float, cb))]))
TRAIN = []
link('Cog1', 'A', 12, 20, PA, SOCKET[0]); link('B', 'Cog1', 20, 12, SOCKET[0], PB); link('Cog2', 'B', 12, 20, PB, SOCKET[1])
link('C', 'Cog2', 20, 12, SOCKET[1], PC); link('Cog3', 'C', 12, 20, PC, SOCKET[2]); link('D', 'Cog3', 20, 12, SOCKET[2], PD)
link('E', 'D', 10, 18, PD, (0, ZE)); link('F', 'E', 12, 36, (0, 0), (0, 1)); TRAIN[-1].update(bevel=True, centres=[[0, ZE], [0, 0]])
rest['F'] = -pi / 2 - (rest['E'] - pi / 2) * 12 / 36 + pi / 36
link('G', 'F', 36, 12, (0, 0), AT['G']); link('H', 'F', 36, 12, (0, 0), AT['H'])
link('I', 'G', 20, 12, AT['G'], AT['I']); link('K', 'G', 20, 12, AT['G'], AT['K']); link('J', 'H', 20, 12, AT['H'], AT['J'])
link('L', 'K', 20, 12, AT['K'], AT['L']); link('M', 'L', 12, 20, AT['L'], AT['M'])
link('RingInner', 'G', 10, 38, AT['G'], (0, 0)); link('RingOuter', 'G', 10, 58, AT['G'], (0, 0), True)
rest['RingOuter'] = pi / 2 + (rest['G'] - pi / 2) * 10 / 58
WALL = .78; A0, A1 = -48.0, 228.0; WIN = [90 + k * 55.2 for k in (-2, -1, 0, 1, 2)]
PETAL_R, PETAL_Z = .415, 1.655; PETAL_OPEN = 104; BOLT_Z, BOLT_TRAVEL = 1.5175, .095; CORE_RISE = .28; RELIC = (0, 0, 1.80)
PIV = Zc + .085 / cos(rad(42)); PEND_W = .551; TICK = 1.0; SWING = 5.0; ESC0 = 144.5

def glyph(i, s):
    """Twelve invented marks, drawn with straight strokes and small rings."""
    G = [['o0,0,.8', 'd0,0,.24'], ['o0,.3,.6', '0,-.3 0,-1.1', '-.4,-.7 .4,-.7'], ['0,1 .8,-.6 -.8,-.6 0,1 .8,-.6', 'd0,-.1,.17'], ['c0,0,.9', 'd.35,0,.2'], ['0,1 .7,0 0,-1 -.7,0 0,1 .7,0', 'd0,0,.2'], ['o0,0,.8', '-.8,0 .8,0'],
         ['0,-1.1 0,.2', 'o0,.6,.42', 'd-.5,-.6,.15', 'd.5,-.6,.15'], ['0,-1 .8,.6 -.8,.6 0,-1 .8,.6', 'd0,.1,.17'], ['-.8,-.7 .8,-.7', '-.8,0 .8,0', 'd0,.65,.24'], ['0,1.05 0,.35', '0,-.35 0,-1.05', '.35,0 1.05,0', '-.35,0 -1.05,0', 'd0,0,.2'], ['c0,0,.9', '-.1,0 1,0'], ['d0,.7,.22', 'd-.62,-.4,.22', 'd.62,-.4,.22', 'o0,-.05,.3']][i % 12]
    out = []
    for st in G:
        if st[0] == 'd': x, y, r = map(float, st[1:].split(',')); out.append(Point(x * s, y * s).buffer(r * s, quad_segs=2)); continue
        if st[0] == 'c': x, y, r = map(float, st[1:].split(',')); out.append(Point(x * s, y * s).buffer(r * s, quad_segs=3).difference(Point((x + .42) * s, y * s).buffer(r * s * .82, quad_segs=3))); continue
        if st[0] == 'o': x, y, r = map(float, st[1:].split(',')); c = Point(x * s, y * s); out.append(c.buffer(r * s + .0026, quad_segs=2).difference(c.buffer(r * s - .0026, quad_segs=2)))
        else: out.append(LineString([tuple(float(c) * s for c in p.split(',')) for p in st.split()]).buffer(.0027, cap_style='flat', join_style='mitre'))
    return unary_union(out)

# ---- The parts -----------------------------------------------------------------------------------------------------------
def arch(half, foot, spring, rise, n=6):
    """A pointed-arch opening about u = 0."""
    if LOD: n = 3
    c = (rise ** 2 - half ** 2) / (2 * half) if rise > half else 0; R = half + c; top = atan2(rise, c) if rise > half else pi / 2
    side = [(-c + R * cos(top * i / n), spring + (R * sin(top * i / n) if rise >= half else rise * sin(pi / 2 * i / n))) for i in range(n + 1)]
    return Polygon([(half, foot)] + side + [(-x, z) for x, z in side[-2::-1]] + [(-half, foot)])
def base():
    p = Part('Base'); zf = zframe(); ff = front(); R = random.Random(41)
    # The plinth: two rings of dressed blocks over a solid heart
    for r0, r1, z0, z1, n, turn in ((.60, .94, 0, .125, 14, 6), (.60, .868, .125, .238, 12, 20)):
        g = .014 if not LOD else .002; p.lathe([(r1 - g, z0), (r1 - g, z1 - g / 2), (r0, z1 - g / 2)], zf, STONE, 40 if not LOD else 78)
        for i in range(n if not LOD else 0):
            a0, a1 = rad(turn + i * 360 / n) + .0035, rad(turn + (i + 1) * 360 / n) - .0035
            p.slab(sector(r0 + .04, r1 - R.uniform(0, .005), a0, a1, 4), z0, z1 - R.uniform(0, .003), zf, STONE, R.uniform(.008, .013), back=False, bevel_back=False)
    p.lathe([(0, .232), (.70, .232), (.815, .232), (.826, .240), (.826, .256), (.818, .264), (.802, .270), (0, .270)], zf, BRONZE, 64)
    # The wall: a lining, dressed courses outside it, windows framed in bronze
    s = lambda a: rad(a) * WALL
    wall = rect(s(A0), .268, s(A1), 1.424); opens = [affinity.translate(arch(.205, .47, 1.0, .235), s(a), 0) for a in WIN]
    lining = wall.difference(unary_union(opens)); cuts = np.linspace(s(A0), s(A1), 37 if not LOD else 19); piece = []
    for c0, c1 in zip(cuts, cuts[1:]): piece += rings(lining.intersection(rect(c0, 0, c1, 2)))
    for loops in piece:
        for face, w, fl in (('out', .764 if not LOD else .782, 0), ('in', .68, 1)):
            for t in tessellate_polygon([[V((x, y, 0)) for x, y in l] for l in loops]):
                P = [[q for l in loops for q in l][k] for k in t]; ar = (P[1][0] - P[0][0]) * (P[2][1] - P[0][1]) - (P[1][1] - P[0][1]) * (P[2][0] - P[0][0])
                if abs(ar) < 1e-10: continue
                if (ar > 0) == bool(fl): P = P[::-1]
                p.add([bent(WALL)(x, y, w) for x, y in P], [(0, 1, 2)], STONE, [[(x, y) for x, y in P]])
    for o in opens:     # the depth of each opening
        c = clean(orient(densify(o, (cuts[1] - cuts[0]))).exterior.coords); n = len(c)
        p.add([bent(WALL)(x, y, w) for w in (.68, .782) for x, y in c], [(i, i + n, (i + 1) % n + n, (i + 1) % n) for i in range(n)], STONE, flat=[(x, y, w) for w in (.68, .782) for x, y in c])
    for a in (A0, A1):  # the two ends, behind the door columns
        e = [bent(WALL)(s(a), z, w) for w, z in ((.68, .268), (.782, .268), (.782, 1.424), (.68, 1.424))]; p.add(e, [(0, 1, 2, 3) if a == A0 else (3, 2, 1, 0)], STONE)
    keep = unary_union([o.buffer(.034, join_style='mitre', quad_segs=2) for o in opens]); zs = np.linspace(.272, 1.420, 6); ds = WALL * rad(7.5 if not LOD else 15)
    for c, (z0, z1) in enumerate(zip(zs, zs[1:]) if not LOD else ()):
        for q in rect(s(A0), z0, s(A1), z1).difference(keep).geoms if hasattr(rect(s(A0), z0, s(A1), z1).difference(keep), 'geoms') else [rect(s(A0), z0, s(A1), z1).difference(keep)]:
            x0, _, x1, _ = q.bounds; n = max(1, round((x1 - x0) / .31)) + (c % 2 if x1 - x0 > .45 else 0); xs = [x0 + (x1 - x0) * i / n for i in range(n + 1)]
            if x1 - x0 > 2: xs = [x0 + (x1 - x0) * (i + (.5 if 0 < i < n and c % 2 else 0)) / n for i in range(n + 1)]
            for i in range(n):
                g = q.intersection(rect(xs[i], z0, xs[i + 1], z1)).buffer(-.0028, join_style='mitre')
                for h in (g.geoms if hasattr(g, 'geoms') else [g]):
                    if h.area < .0006: continue
                    p.slab(densify(h.simplify(.0005), ds), .762, .7815 + R.uniform(-.003, .0035), bent(WALL), STONE, near=True, bevel=R.uniform(.006, .010), back=False, bevel_back=False)
    for o in opens:
        f = bent(WALL)
        p.slab(densify(o.buffer(.040, join_style='mitre').difference(o.buffer(-.004, join_style='mitre')), ds), .752, .790, f, BRONZE, near=True, bevel=.004, back=False, bevel_back=False)
        if not LOD: p.slab(densify(o.buffer(.026, join_style='mitre').difference(o.buffer(.008, join_style='mitre')), ds), .788, .797, f, BRONZE, near=True, bevel=.003, back=False, bevel_back=False)
        x = o.centroid.x; p.slab(densify(rect(x - .262, .428, x + .262, .464), ds), .76, .812, f, BRONZE, near=True, bevel=.006)      # sill
        p.slab(affinity.translate(Polygon([(-.024, 1.216), (.024, 1.216), (.032, 1.292), (-.032, 1.292)]), x, 0), .77, .812, f, BRONZE, .005)         # keystone
    for z, h in ((.345, .040), (1.362, .044)):     # iron hoops
        p.slab(densify(rect(s(A0) + .01, z - h / 2, s(A1) - .01, z + h / 2), ds), .77, .794, bent(WALL), IRON, near=True, bevel=.004, back=False, bevel_back=False)
        if not LOD:
            for k in range(16): a = A0 + 4 + k * (A1 - A0 - 8) / 15; p.lathe(hump(.0095, .008), radial(rad(a), z, .7935), IRON, 6)
    # The floor and roof of the clock room, the core's shaft, and the bearings of the upright shafts
    p.lathe([(.68, 1.424), (.796, 1.424), (.812, 1.430), (.818, 1.440), (.812, 1.452), (.80, 1.458), (.68, 1.458)], zf, BRONZE, 64, closed=True)
    p.slab([circle(.69, 40), circle(.15, 24, hole=True), circle(.0215, 12, *AT['G'], hole=True)], 1.426, 1.455, zf, IRON, 0)
    p.lathe([(.150, .27), (.224, .27), (.224, .295), (.205, .308), (.200, .32), (.200, .560), (.254, .566), (.2555, .572), (.2555, .630), (.250, .636), (.205, .640), (.200, .650), (.200, 1.36), (.206, 1.372), (.222, 1.386), (.222, 1.4265), (.150, 1.4265)], zf, IRON, 32, closed=True)
    for z in (.86, 1.24): p.lathe([(.199, z - .016), (.207, z - .012), (.207, z + .012), (.199, z + .016)], zf, BRONZE, 32)
    for k, (x, y) in AT.items() if not LOD else ():
        f = zframe(x, y); p.lathe([(0, .268), (.034, .268), (.034, .280), (.024, .288), (0, .288)], f, BRASS, 14)
        if k != 'G': p.lathe([(0, 1.404), (.024, 1.404), (.034, 1.412), (.034, 1.4265), (0, 1.4265)], f, BRASS, 14)
    p.lathe([(0, .19), (.036, .19), (.036, .226), (.028, .234), (0, .234)], front(0, ZE), BRASS, 16)       # E's inner bearing, on the core's shaft
    # The face: an iron plate, bronze-framed, open round the escapement and down the pendulum's slot
    eye = disc(.150, 32, 0, Zc + .018); slot = Polygon([(-.112, Zc), (.112, Zc), (.112, .40), (.100, .368), (.07, .345), (0, .333), (-.07, .345), (-.100, .368), (-.112, .40)])
    hole = eye.union(slot); bar = rect(-.2, Zc - .010, .2, Zc + .010); plate = rect(-.524, .270, .524, 1.426)
    drill = unary_union([disc(.0225, 12, *c) for c in (PA, PB, PC, PD)]); p.slab(plate.difference(hole.difference(bar)).difference(drill), .570, .600, ff, IRON, .0025)
    p.slab(plate.buffer(-.012, join_style='mitre').difference(plate.buffer(-.042, join_style='mitre')), .598, .612, ff, BRONZE, .004, back=False, bevel_back=False)
    lip = hole.buffer(.018, quad_segs=3).difference(hole.buffer(.001, quad_segs=3)).difference(unary_union([disc(.093, 32, *c) for c in SOCKET]))
    p.slab(lip.simplify(.0006), .598, .610, ff, BRONZE, .003, back=False, bevel_back=False)
    p.lathe([(0, .598), (.019, .598), (.019, .606), (.014, .611), (0, .613)], front(0, Zc), BRASS, 16)       # the escape wheel's front bearing
    if not LOD:
        for x in (-.497, .497):
            for z in np.linspace(.32, 1.376, 7): p.lathe(hump(.0095, .008, .6115), front(x, z), BRONZE, 6)
        for z in (.297, 1.399):
            for x in (-.43, -.12, .12, .43): p.lathe(hump(.0095, .008, .6115), front(x, z), BRONZE, 6)
    # Three spindles: a stepped bronze seat with a dark dished ring, and a bright bare pin standing well proud of it
    for x, z in SOCKET:
        f = front(x, z)
        p.lathe([(.090, .598), (.090, .606), (.086, .610), (.074, .610), (.070, .6035), (.050, .6035), (.046, .610), (.036, .611), (.0265, .611)], f, BRONZE, 26)
        p.lathe([(.0265, .609), (.0265, .700), (.0225, .7055), (.0225, .7075), (.017, .7125), (0, .7135)], f, STEEL, 20)
        ghost = Polygon(circle(.2085, 36, x, z)).difference(Polygon(circle(.2025, 36, x, z))).difference(hole.buffer(.020)).difference(unary_union([disc(.042, 20, *c) for c in (PA, PB, PC, PD)]))
        if not LOD: p.slab(ghost, .598, .6018, ff, BRASS, 0, back=False, bevel_back=False)
    for c in (PA, PB, PC, PD): p.lathe([(.040, .598), (.040, .607), (.036, .610), (.0235, .610)], front(*c), BRONZE, 20)
    # The pendulum's cock, behind the plate
    p.slab(rect(-.185, PIV - .012, .185, PIV + .012), .494, .504, ff, BRASS, .002)
    for x in (-.172, .172): p.lathe([(.012, .5035), (.012, .5705)], front(x, PIV), BRASS, 10)
    # Two columns carry the cornice over the face
    for sx in (-1, 1):
        p.lathe([(.040, .268), (.040, .300), (.034, .310), (.036, .328), (.028, .344), (.026, .36), (.0245, .84), (.026, 1.33), (.031, 1.348), (.027, 1.360), (.040, 1.396), (.040, 1.4265), (0, 1.4265)], zframe(sx * .545, -.566), BRONZE, 18)
        for z in (.62, 1.08): p.lathe([(.0245, z - .014), (.031, z - .009), (.031, z + .009), (.0245, z + .014)], zframe(sx * .545, -.566), BRASS, 18)
    # The cornice: blocks between six bolt housings, a bronze lip, and the well the core rises through
    for k in range(6):
        a = 90 + 60 * k; b0, b1 = a + 4.05, a + 55.95
        p.slab(sector(.7655, .772, rad(b0 - .6), rad(b1 + .6), 8), 1.456, 1.576, zf, STONE, 0)
        if LOD: p.slab(sector(.770, .816, rad(b0), rad(b1), 8), 1.459, 1.574, zf, STONE, 0)
        for i in range(2 if not LOD else 0): c0 = b0 + (b1 - b0) / 2 * i; p.slab(sector(.770, .816 + R.uniform(-.002, .002), rad(c0) + .003, rad(c0 + (b1 - b0) / 2) - .003, 4), 1.459, 1.574, zf, STONE, .008)
        f = radial(rad(a), BOLT_Z); sq = rect(-.053, -.0575, .053, .0575)
        p.slab(Polygon(sq.exterior.coords, [circle(.0243 if not LOD else .030, 16)]), .766, .822, f, BRONZE, .005, back=False, bevel_back=False)
    p.lathe([(.770, 1.573), (.822, 1.573), (.832, 1.580), (.835, 1.590), (.830, 1.602), (.820, 1.608), (.776, 1.608), (.770, 1.603)], zf, BRONZE, 100, closed=True)
    p.lathe([(.150, 1.453), (.305, 1.453), (.305, 1.607), (.150, 1.607)], zf, IRON, 40, closed=True)
    p.lathe([(.145, 1.608), (.150, 1.606), (.430, 1.606), (.436, 1.612), (.436, 1.632), (.428, 1.640), (.366, 1.640), (.360, 1.634), (.192, 1.634), (.186, 1.640), (.150, 1.640), (.145, 1.635)], zf, BRONZE, 64, closed=True)
    for k in range(8):     # inlaid rays on the well's rim, and the petals' hinge lugs
        a = rad(-90 + 45 * k)
        if not LOD: p.slab([(-.004, -.055), (.004, -.055), (.010, .03), (0, .058), (-.010, .03)] and Polygon([(-.004, -.055), (.004, -.055), (.010, .03), (0, .058), (-.010, .03)]), 1.632, 1.6385, zframe(*polar(.276, a), 0, a - pi / 2), BRASS, .001, back=False, bevel_back=False)
        for s0, s1 in ((-.086, -.059), (.059, .086)) if not LOD else ():
            t = tangent(a, PETAL_R, PETAL_Z); p.lathe([(0, s0), (.012, s0), (.012, s1), (0, s1)], t, IRON, 10)
            c, s_ = cos(a), sin(a); p.slab(rect(-.0085, s0 + .002, .0085, s1 - .002), 1.638, PETAL_Z - .003, zframe(*polar(PETAL_R, a), 0, a), IRON, 0)
    return p
def affinity_frame(f, x, z): return lambda u, v, w: f(u + x, v + z, w)

def cog(i=0):
    x, z = SOCKET[i]; p = Part('Cog', (x, -PLANE, z)); f = front(x, z); r = 10 * M; root = r - DED; t = .046
    # Built with a tooth at its own zero angle; motion.json gives the angle for each spindle
    p.slab([outline(20, n=2), circle(.0285, 18, hole=True)] + windows(.062, root - .030, 5, .026, .014, fine=True), PLANE - t / 2, PLANE + t / 2, f, BRASS, .0034)
    for s in (1, -1):
        e = PLANE + s * t / 2; q = [(root - .004, e - s * .001), (root - .004, e + s * .002), (root - .0065, e + s * .0045), (root - .0225, e + s * .0045), (root - .025, e + s * .002), (root - .025, e - s * .001)]
        p.lathe(q if s > 0 else q[::-1], f, BRASS, 40)
    a, b = PLANE - t / 2 - .007, PLANE + t / 2 + .010
    p.lathe([(.0285, a), (.052, a), (.056, a + .004), (.056, b - .009), (.052, b - .004), (.043, b - .004), (.041, b), (.0315, b), (.0285, b - .003)], f, BRONZE, 28, closed=True)
    return p

def gears():
    out = []
    def P(k, x, y, z): p = Part('Gear' + k, (x, y, z)); out.append(p); return p
    for k, c, mat in (('A', PA, BRONZE), ('B', PB, IRON), ('C', PC, IRON), ('D', PD, BRONZE)):
        p = P(k, c[0], -PLANE, c[1]); f = front(*c, rest[k]); wheel(p, 12, f, PLANE, .036, mat, .012, 0, hub=.040, bevel=.0028, hubup=.010, n=2, bb=True)
        if not LOD: p.lathe([(.083, PLANE + .017), (.083, PLANE + .0195), (.0805, PLANE + .022), (.056, PLANE + .022), (.0535, PLANE + .0195), (.0535, PLANE + .017)], f, mat, 36)
        if k != 'D': shaft(p, f, .563, PLANE + .020)
        else:
            shaft(p, f, YE - .03, PLANE + .020); wheel(p, 10, f, YE, .030, STEEL, .012, 0, hub=.030, bevel=0, n=1)
        p.lathe([(.024, PLANE + .026), (.024, PLANE + .036), (.016, PLANE + .043), (0, PLANE + .045)], f, BRASS, 6 if not LOD else 11)
    p = P('E', 0, -YE, ZE); f = front(0, ZE, rest['E']); wheel(p, 18, f, YE, .026, BRASS, .012, 6, .016, .016, .036); shaft(p, f, .238, YE + .024)
    bevel_wheel(p, 12, 36, front(0, ZE), rest['E'], STEEL, .055, .013, .362, .085)
    p = P('F', 0, 0, ZE + .114); bevel_wheel(p, 36, 12, zframe(0, 0, ZE), rest['F'], BRONZE, .055, .2595, .138, .330)
    f = zframe(0, 0, 0, rest['F']); p.slab([outline(36, n=1) if not LOD else circle(.318, 60), circle(.2595 if not LOD else .280, 40, hole=True)], .600, .634, f, BRONZE, 0, back=False, bevel_back=False)
    def up(k): x, y = AT[k]; return x, y, zframe(x, y, 0, rest[k])
    top = {'G': 1.552}
    for k in 'GHIJKLM':
        z = {'G': .622, 'H': .622, 'I': .95, 'J': 1.10, 'K': .95, 'L': .78, 'M': .78}[k]; x, y, f = up(k); p = P(k, x, y, z); shaft(p, f, .290, top.get(k, 1.402))
        if k in 'GH': wheel(p, 12, f, .622, .034, STEEL, .012, 0, hub=.036, bevel=0, n=1)
        if k == 'G': wheel(p, 20, f, .95, .030, BRASS, .012, 5, bevel=0, n=1, trim=False); wheel(p, 10, f, 1.520, .040, STEEL, .012, 0, hub=.03, trim=False, bevel=0, n=1) if not LOD else None
        if k == 'H': wheel(p, 20, f, 1.10, .030, BRONZE, .012, 5, bevel=0, n=1, trim=False)
        if k == 'I': wheel(p, 12, f, .95, .036, STEEL, .012, 0, hub=.036, bevel=0, n=1)
        if k == 'J': wheel(p, 12, f, 1.10, .036, STEEL, .012, 0, hub=.036, bevel=0, n=1)
        if k == 'K': wheel(p, 12, f, .95, .036, STEEL, .012, 0, hub=.036, bevel=0, n=1); wheel(p, 20, f, .78, .030, BRONZE, .012, 5, bevel=0, n=1, trim=False)
        if k == 'L': wheel(p, 12, f, .78, .036, STEEL, .012, 0, hub=.036, bevel=0, n=1)
        if k == 'M': wheel(p, 20, f, .78, .030, BRASS, .012, 5, bevel=0, n=1, trim=False)
    return out

RW, CLEAR = .085, .0012
def escapement():
    p = Part('Escapement', (0, -PEND_W, Zc)); f = front(0, Zc, rad(ESC0)); pts = []
    for i in range(15): a = rad(24 * i); pts += [polar(.066, a - rad(3)), polar(RW, a - rad(1.1)), polar(RW, a + rad(1.1)), polar(.066, a + rad(10))]
    p.slab([pts, circle(.008, 10, hole=True)] + (windows(.020, .055, 5, .009, .004) if not LOD else []), PEND_W - .005, PEND_W + .005, f, BRASS, 0)
    p.lathe([(.008, PEND_W - .009), (.018, PEND_W - .009), (.018, PEND_W + .007), (.015, PEND_W + .009), (.008, PEND_W + .009)], f, BRASS, 14, closed=True); shaft(p, f, PEND_W - .010, .5688, .009, STEEL)
    return p
def pendulum():
    p = Part('Pendulum', (0, -PEND_W, PIV)); f = front(0, Zc); a = lambda r, d: polar(r, rad(d)); c = RW + CLEAR; h = PIV - Zc
    p.slab(orient(Polygon([a(c, 135.5), a(c, 128.5), a(.0935, 126), (0, h), a(.0935, 54), a(c, 51.5), a(c, 44.5), a(.104, 43), (.013, h + .017), (-.013, h + .017), a(.104, 137)])), PEND_W - .007, PEND_W + .007, f, STEEL, .001)
    g = front(0, PIV); p.lathe([(0, .5065), (.0075, .5065), (.0075, .524), (.0135, .525), (.0135, PEND_W + .009), (.009, PEND_W + .012), (0, PEND_W + .012)], g, BRASS, 14)
    L = PIV - .462; p.slab(Polygon([(-.0055, 0), (-.0055, -L), (.0055, -L), (.0055, 0)]), .528, .537, g, STEEL, .0012)
    b = front(0, .462); p.lathe([(0, .507), (.030, .510), (.049, .518), (.054, .5245), (.054, .528), (.049, .5345), (.036, .541), (.033, .5405), (.030, .5435), (.012, .547), (0, .5475)], b, BRASS, 32)
    n = zframe(0, -.5325, 0); p.lathe([(0, .385), (.006, .387), (.011, .394), (.011, .402), (.0055, .404), (.0055, .415)], n, STEEL, 10)
    return p

def ring(name, r0, r1, marks, size, mid, ticks, tick_r, nt, seed):
    """A dial: dark iron under a bronze face, the marks cut right through the face."""
    p = Part(name, (0, 0, 1.6)); zf = zframe(); top = 1.600; seg = 72
    e = top - (.005 if not LOD else 0); u = 1.570 if name == 'RingInner' else 1.5655; p.lathe([(r1, u), (r1, e), (r0, e), (r0, u)], zf, IRON if not LOD else BRONZE, 88)
    if not LOD:
        cut = [affinity.translate(affinity.rotate(glyph(i * (5 if seed == 0 else 7) + seed, size), 360 / marks * i - 90 + 180, origin=(0, 0)), *polar(mid, 2 * pi / marks * i)) for i in range(marks)]
        cut += [affinity.rotate(rect(tick_r - .010, -.0024, tick_r + .010, .0024), 360 / nt * i, origin=(0, 0)) for i in range(nt)]
        face = Polygon(circle(r1 - .004, seg)).difference(Polygon(circle(max(r0 + .004, .441) if name == 'RingInner' else r0 + .004, 72))).difference(unary_union(cut))
        p.slab(face, top - .006, top, zf, BRONZE, 0, back=False, bevel_back=False)
    for r in () if LOD else ((r1 - .008,) if name == 'RingInner' else (r0 + .010, r1 - .009)): p.lathe([(r + .006, top - .001), (r + .004, top + .005), (r - .004, top + .005), (r - .006, top - .001)], zf, BRASS, 80)
    return p
def dials():
    a = ring('RingOuter', .592, .760, 12, .036, .692, None, .628, 36, 0); b = ring('RingInner', .312, .585, 8, .036, .525, None, .467, 24, 4)
    if LOD: return [a, b]      # their teeth are out of sight inside the cornice
    f = zframe(0, 0, 0, rest['RingOuter']); hole = outline(58, add=DED, ded=ADD, lash=-2.4 * LASH, n=1)[::-1]; a.slab([circle(.600, 58), hole], 1.500, 1.5665, f, IRON, 0, caps=False)
    b.slab([outline(38, n=1), circle(.312, 40, hole=True)], 1.500, 1.5715, zframe(0, 0, 0, rest['RingInner']), IRON, 0, caps=False)
    return [a, b]

def bolt(k):
    a = rad(90 + 60 * k); p = Part('Bolt%d' % (k + 1), (.822 * cos(a), .822 * sin(a), BOLT_Z)); f = radial(a, BOLT_Z)
    p.lathe([(0, .614), (.017, .614), (.0225, .622), (.0225, .8245)], f, STEEL, 20)
    p.lathe([(.0225, .8235), (.030, .8235), (.036, .8265), (.037, .833), (.034, .839), (.026, .841), (.022, .8385), (.015, .8385), (.012, .844), (0, .846)], f, BRASS, 20)
    return p

PROFILE = [(.398, 1.648), (.401, 1.675), (.4015, 1.705), (.398, 1.742), (.386, 1.786), (.362, 1.832), (.323, 1.878), (.266, 1.920), (.198, 1.954), (.130, 1.980), (.078, 2.000), (.044, 2.018), (.027, 2.034), (.0245, 2.044), (.031, 2.056), (.034, 2.066), (.028, 2.078), (.014, 2.090), (.006, 2.096)]
def petal(k):
    """One eighth of the dome: a lobed shell with a raised border and spine, hinged at its foot."""
    a0 = -90 + 45 * k; p = Part('Petal%d' % (k + 1), (*polar(PETAL_R, rad(a0)), PETAL_Z)); full = rad(22.5); n = len(PROFILE)
    pr = PROFILE if not LOD else PROFILE[::3] + [PROFILE[13], PROFILE[15], PROFILE[-1]]
    if LOD: pr = [PROFILE[i] for i in (0, 3, 5, 7, 9, 12, 15, 18)]
    cols = [-1, -.955, -.79, -.765, -.4, 0, .4, .765, .79, .955, 1] if not LOD else [-1, -.5, 0, .5, 1]
    if not LOD:      # rows doubled where the border steps down to the panel
        def mix(a, b, t): return (a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t)
        pr = [PROFILE[0], mix(PROFILE[0], PROFILE[1], .2)] + PROFILE[1:2] + [mix(PROFILE[1], PROFILE[2], .25)] + [PROFILE[i] for i in (2, 3, 4, 5, 6, 7, 8)] + [mix(PROFILE[9], PROFILE[8], .3), PROFILE[9]] + [PROFILE[i] for i in (10, 11, 13, 15, 16, 18)]
    m = len(pr); nr = []
    for i in range(m):
        q0, q1 = pr[max(0, i - 1)], pr[min(m - 1, i + 1)]; dr, dz = q1[0] - q0[0], q1[1] - q0[1]; l = hypot(dr, dz); nr.append((dz / l, -dr / l))
    def pt(i, c, off):
        r, z = pr[i]; lob = min(1, max(0, (z - 1.70) / .09)) * min(1, r / .2); r2 = r * (1 + .034 * lob * (1 - c * c)); r2 += nr[i][0] * off; z2 = z + nr[i][1] * off; r2 = max(r2, .0035)
        half = full - min(.0006 / r2, full * .45); a = rad(a0) + c * half; return (*polar(r2, a), z2)
    outer, inner = [], []; _ = 0
    for i in range(m):
        for c in cols:
            ed = abs(c) > .98 or i == 0; low = not LOD and 3 <= i <= m - 9 and abs(c) < .78; edge = -.0018 if ed and not LOD else 0
            outer.append(pt(i, c, edge - ((.0075 if c else .001) if low else 0)))
        th = min(.015, pr[i][0] * .55)
        inner += [pt(i, c, -th) for c in cols]
    w = len(cols); no = len(outer); vs = outer + inner; fs = []
    fs += [(i * w + j, i * w + j + 1, (i + 1) * w + j + 1, (i + 1) * w + j) for i in range(m - 1) for j in range(w - 1)]
    ri = list(range(0, m - 1, 2)) + [m - 1]; ci = [0, 2, 4, 5, 6, 8, 10] if not LOD else [0, 2, 4]     # the inner face needs fewer lines
    fs += [(no + b * w + c, no + b * w + d, no + a * w + d, no + a * w + c) for a, b in zip(ri, ri[1:]) for c, d in zip(ci, ci[1:])]
    for a, b in zip(ri, ri[1:]):
        fs.append([i * w for i in range(a, b + 1)] + [no + b * w, no + a * w]); fs.append([i * w + w - 1 for i in range(b, a - 1, -1)] + [no + a * w + w - 1, no + b * w + w - 1])
    for c, d in zip(ci, ci[1:]):
        fs.append(list(range(d, c - 1, -1)) + [no + c, no + d]); q = (m - 1) * w; fs.append([q + k for k in range(c, d + 1)] + [no + q + d, no + q + c])
    L = [0]
    for q0, q1 in zip(pr, pr[1:]): L.append(L[-1] + hypot(q1[0] - q0[0], q1[1] - q0[1]))
    uv = {i * w + j: (cols[j] * pr[i][0] * full, L[i]) for i in range(m) for j in range(w)}; uv.update({no + q: (v[0], v[1] + .4) for q, v in list(uv.items())}); th_ = lambda f: [(uv[v][0] + uv[v][1] - (.4 if v >= no else 0), .015 if v >= no else 0) for v in f]
    p.add(vs, fs, BRONZE, [[uv[v] for v in f] if all(v < no for v in f) or all(v >= no for v in f) else th_(f) for f in fs])
    f = tangent(rad(a0), PETAL_R, PETAL_Z); e = .0565
    p.lathe([(0, -e), (.0125, -e), (.0125, e), (0, e)], f, BRASS, 10)
    if LOD: return p
    for c, k0, k1, w0 in ((0, 2, m - 5, .0055), (.79, 2, m - 7, .0036), (-.79, 2, m - 7, .0036)):     # brass veins, seen when the petal lies open
        p.tube([(*pt(i, c, -min(.015, pr[i][0] * .55) - .0008), w0 * (1 - .6 * (i - k0) / (k1 - k0))) for i in range(k0, k1 + 1, 2)], BRASS, 4)
    g = radial(rad(a0), 0); p.slab(Polygon([(-.045, PETAL_Z - .004), (.045, PETAL_Z - .004), (.038, 1.688), (.014, 1.704), (.011, 1.730), (0, 1.744), (-.011, 1.730), (-.014, 1.704), (-.038, 1.688)]), .394, .4085, g, BRASS, .002, back=False, bevel_back=False)
    return p

def core():
    p = Part('Core', (0, 0, 1.643)); f = zframe(); C = V(RELIC)
    p.lathe([(0, 1.20), (.094, 1.20), (.100, 1.206), (.100, 1.446), (.108, 1.448), (.108, 1.462), (.100, 1.464), (.100, 1.544), (.108, 1.546), (.108, 1.562), (.100, 1.564), (.100, 1.6435), (.126, 1.6435), (.136, 1.650), (.137, 1.660), (.130, 1.668), (.112, 1.671), (.104, 1.666), (.078, 1.666), (.070, 1.6735), (.056, 1.670), (0, 1.665)], f, BRONZE, 34)
    for k in range(6):
        a = rad(60 * k + 30); pts = []
        for i in range(6 if not LOD else 3):
            t = i / (5 if not LOD else 2); el = rad(-66 + 74 * t); rr = .1385 + .006 * (t > .99) + (.004 if t < .1 else 0) + .02 * max(0, t - .8); th = .0125 - .0078 * t; q = C + V((cos(a) * cos(el), sin(a) * cos(el), sin(el))) * rr; pts.append((*q, th))
        p.tube(pts, BRASS, 7); q = pts[-1]
        if not LOD: p.lathe([(0, -.009), (.0065, -.0065), (.009, 0), (.0065, .0065), (0, .009)], zframe(q[0], q[1], q[2]), BRASS, 7)
    return p

def build(lod=0):
    global LOD
    LOD = lod; random.seed(77); parts = [base(), cog()] + gears() + [escapement(), pendulum()] + dials() + [bolt(k) for k in range(6)] + [petal(k) for k in range(8)] + [core()]
    objs = {}
    for p in parts:
        n = p.name; o = p.make(); o.name = n + ('_LOD1' if lod else ''); o.data.name = o.name; objs[n] = o
    return objs
LOD = 0

# ---- Motion --------------------------------------------------------------------------------------------------------------
T_SEAT = [(0., .55), (.25, .80), (.5, 1.05)]; T_TRAIN = (1.05, 3.75); T_BOLT = 3.45; T_PETAL = (4.0, 5.15); T_CORE = (4.75, 6.0); DURATION = 6.0
DRIVE = 90 / abs(deg(1) * rad(1) * ratio['RingInner'])       # degrees wheel A turns while the inner dial turns a quarter
def ease(t, a, b): x = min(1, max(0, (t - a) / (b - a))); return x * x * (3 - 2 * x)
def drive(t): return DRIVE * ease(t, *T_TRAIN)
def swing(t): return SWING * sin(pi * t / TICK)
def tick(t):       # the escape wheel moves half a tooth each time the pendulum crosses the middle, and stands still between
    n = floor(t / TICK + .5); w = np.arcsin(.6 / SWING) / pi * TICK; x = min(1, max(0, (t - n * TICK) / (2 * w) + .5)); return -12 * (n - .5 + x)
def pose(t):
    """Every moving instance at time t: name -> (part, matrix that carries the rest mesh, already at its pivot, into place)."""
    out = {}
    def turn(name, part, piv, axis, a, off=(0, 0, 0)): out[name] = (part, Matrix.Translation(V(piv) + V(off)) @ Matrix.Rotation(rad(a), 4, V(axis)))
    FY, UP = (0, -1, 0), (0, 0, 1); th = drive(t)
    for i, (x, z) in enumerate(SOCKET): turn('Cog%d' % (i + 1), 'Cog', (x, -PLANE, z), FY, deg(rest['Cog%d' % (i + 1)]) + th * ratio['Cog%d' % (i + 1)], (0, -.14 * (1 - ease(t, *T_SEAT[i])), 0))
    for k in 'ABCDE': turn('Gear' + k, 'Gear' + k, PIVOT['Gear' + k], FY, th * ratio[k])
    for k in 'FGHIJKLM': turn('Gear' + k, 'Gear' + k, PIVOT['Gear' + k], UP, th * ratio[k])
    for k in ('RingInner', 'RingOuter'): turn(k, k, PIVOT[k], UP, th * ratio[k])
    turn('Escapement', 'Escapement', PIVOT['Escapement'], FY, tick(t)); turn('Pendulum', 'Pendulum', PIVOT['Pendulum'], FY, swing(t))
    for k in range(6): a = rad(90 + 60 * k); d = BOLT_TRAVEL * ease(t, T_BOLT + .08 * k, T_BOLT + .08 * k + .35); turn('Bolt%d' % (k + 1), 'Bolt%d' % (k + 1), PIVOT['Bolt%d' % (k + 1)], UP, 0, (d * cos(a), d * sin(a), 0))
    for k in range(8): a = rad(-90 + 45 * k); turn('Petal%d' % (k + 1), 'Petal%d' % (k + 1), PIVOT['Petal%d' % (k + 1)], (-sin(a), cos(a), 0), PETAL_OPEN * ease(t, *T_PETAL))
    turn('Core', 'Core', PIVOT['Core'], UP, 0, (0, 0, CORE_RISE * ease(t, *T_CORE))); return out
PIVOT = {}
def motion():
    def R(v, n=5): return [round(float(c), n) + 0. for c in v]
    def U(v): return R((-v[0], v[2], -v[1]))             # a point or a slide, Blender to Unity
    def UA(v): return R((v[0], -v[2], v[1]))             # a turning axis: the same positive degrees in Quaternion.AngleAxis
    def part(name, kind, axis=None, **k):
        d = dict(kind=kind, pivot=R(PIVOT[name]), pivotUnity=U(PIVOT[name]))
        if axis: d.update(axis=R(axis), axisUnity=(U if kind == 'slide' else UA)(axis))
        d.update(k); return d
    FY, UP = (0, -1, 0), (0, 0, 1); P = {'Base': part('Base', 'static')}
    P['Cog'] = part('Cog', 'gear', FY, teeth=20, note='One mesh, used three times and as the floor pickup. Its mesh sits at socket 1 with a tooth at angle 0; put a copy at each socket pivot and turn it restAngle about the axis before adding the drive.', material='VaultBrass',
                    sockets=[dict(pivot=R((x, -PLANE, z)), pivotUnity=U((x, -PLANE, z)), restAngle=round(deg(rest['Cog%d' % (i + 1)]) % 18, 4), ratio=round(ratio['Cog%d' % (i + 1)], 6), seatFrom=R((0, -.14, 0)), seatFromUnity=U((0, -.14, 0))) for i, (x, z) in enumerate(SOCKET)])
    teeth = dict(A=[12], B=[12], C=[12], D=[12, 10], E=[18, 12], F=[36, 36], G=[12, 20, 10], H=[12, 20], I=[12], J=[12], K=[12, 20], L=[12], M=[20])
    for k in 'ABCDEFGHIJKLM': P['Gear' + k] = part('Gear' + k, 'gear', FY if k in 'ABCDE' else UP, teeth=teeth[k], ratio=round(ratio[k], 6))
    P['RingOuter'] = part('RingOuter', 'gear', UP, teeth=[58], ratio=round(ratio['RingOuter'], 6)); P['RingInner'] = part('RingInner', 'gear', UP, teeth=[38], ratio=round(ratio['RingInner'], 6))
    P['Escapement'] = part('Escapement', 'tick', FY, teeth=15, degreesPerTick=-12, secondsPerTick=TICK, stepSeconds=round(2 * float(np.arcsin(.6 / SWING)) / pi * TICK, 4), formula='n = floor(t/secondsPerTick + 0.5); x = clamp01((t - n*secondsPerTick)/stepSeconds + 0.5); angle = degreesPerTick*(n - 0.5 + x)')
    P['Pendulum'] = part('Pendulum', 'swing', FY, amplitude=SWING, period=2 * TICK, formula='angle = amplitude*sin(2*pi*t/period), same t as the Escapement')
    for k in range(6): a = rad(90 + 60 * k); P['Bolt%d' % (k + 1)] = part('Bolt%d' % (k + 1), 'slide', (cos(a), sin(a), 0), range=[0, BOLT_TRAVEL])
    for k in range(8): a = rad(-90 + 45 * k); P['Petal%d' % (k + 1)] = part('Petal%d' % (k + 1), 'hinge', (-sin(a), cos(a), 0), range=[0, PETAL_OPEN])
    P['Core'] = part('Core', 'slide', UP, range=[0, CORE_RISE], relicSeat=R(RELIC), relicSeatUnity=U(RELIC), relicDiameter=.25)
    ev = [dict(start=a, end=b, part='Cog', socket=i + 1, action='seat') for i, (a, b) in enumerate(T_SEAT)]
    ev += [dict(start=T_TRAIN[0], end=T_TRAIN[1], part='drive', action='turn', degrees=round(DRIVE, 4))]
    ev += [dict(start=round(T_BOLT + .08 * k, 3), end=round(T_BOLT + .08 * k + .35, 3), part='Bolt%d' % (k + 1), action='slide', to=BOLT_TRAVEL) for k in range(6)]
    ev += [dict(start=T_PETAL[0], end=T_PETAL[1], part='Petal1-8', action='hinge', to=PETAL_OPEN), dict(start=T_CORE[0], end=T_CORE[1], part='Core', action='slide', to=CORE_RISE)]
    return dict(about='Sealed mechanism motion. Distances in metres, angles in degrees, times in seconds.',
        convention=dict(blender='x right, y back, z up; sockets face -y. A positive angle is right-handed (anticlockwise seen with the axis pointing at you).',
            unity='pivotUnity, slides and axisUnity are ready to use in the imported FBX: sockets face +z. localRotation = restRotation * Quaternion.AngleAxis(angle, axisUnity) with the same signed angle. Unity = (-x, z, -y) for points; axisUnity already carries the handedness flip.',
            ratio='angle = drive * ratio, where drive is the angle of GearA. Every part except Cog is modelled in its resting phase, so all angles are 0 at rest.'),
        ease='smoothstep x*x*(3-2x) on every event', duration=DURATION, drive=dict(part='GearA', degrees=round(DRIVE, 4)), beforeRepair='Only Escapement and Pendulum move.', module=M, pressureAngle=25, parts=P, timeline=ev, meshes=TRAIN)

def tris(o): return sum(len(p.vertices) - 2 for p in o.data.polygons)
def fresh(lod=0):
    bpy.ops.wm.read_factory_settings(use_empty=True); o = build(lod); PIVOT.update({k: tuple(v.location) for k, v in o.items()}); return o
if __name__ == '__main__':
    hi = fresh(); lo = build(1); used3 = lambda s: sum(tris(o) * (3 if k == 'Cog' else 1) for k, o in s.items())
    for k in hi: print('SEALED %-11s %6d %6d' % (k, tris(hi[k]), tris(lo[k])))
    print('SEALED TOTAL with three cogs: LOD0 %d  LOD1 %d' % (used3(hi), used3(lo)))
    json.dump(motion(), open(os.path.join(here, 'motion.json'), 'w'), indent=1)
    # As in Art/Cathedral, but the front already faces -y, which is Unity's +z, so no half turn
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.export_scene.fbx(filepath=os.path.join(here, 'SealedMechanism.fbx'), object_types={'MESH'}, bake_space_transform=True, add_leaf_bones=False, bake_anim=False, apply_scale_options='FBX_SCALE_ALL', path_mode='STRIP')
