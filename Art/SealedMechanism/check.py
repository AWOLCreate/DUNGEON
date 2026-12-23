# Measures the sealed mechanism:  python check.py [lod1] [fast]
# 1. meshing: every pair of wheels, 48 phases through one tooth pitch: overlap of the two outlines and the closest gap.
# 2. clipping: every pair of parts through the whole opening, plus the pendulum and escape wheel through two full swings.
# 3. each part's outer reach, and open edges in the meshes.
import os, sys
here = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, here)
from sealed import *
from mathutils.bvhtree import BVHTree
import itertools, time
A = sys.argv[1:]; objs = fresh(1 if 'lod1' in A else 0); bad = 0
def spin(c, a, at): return affinity.translate(affinity.rotate(c, deg(a), origin=(0, 0)), *at)
print('MESHING  module %.0f mm, pressure angle 25' % (M * 1000))
for g in TRAIN:
    if 'lod1' in A and 'Ring' in g['driven']: print('  %-9s %-9s teeth hidden in the cornice, left off the far model' % (g['driver'], g['driven'])); continue
    if g.get('bevel'): print('  %-9s %-9s %2d:%2d bevel pair, measured in 3D below' % (g['driver'], g['driven'], *g['teeth'])); continue
    za, zb = g['teeth']; ca, cb = g['centres']; d = hypot(ca[0] - cb[0], ca[1] - cb[1]); want = (za + zb if not g['internal'] else zb - za) * M / 2; a = Polygon(outline(za, n=4)).buffer(0)
    b = Polygon(outline(zb, n=4)) if not g['internal'] else Point(0, 0).buffer(.62).difference(Polygon(outline(zb, add=DED, ded=ADD, lash=-LASH, n=4)))
    over, gap = 0, 9
    for i in range(48):
        da = 2 * pi / za * i / 48; s = za / zb * (1 if g['internal'] else -1); p, q = spin(a, rest[g['driver']] + da, ca), spin(b, rest[g['driven']] + da * s, cb); over = max(over, p.intersection(q).area); gap = min(gap, p.distance(q))
    bad += over > 1e-9; print('  %-9s %-9s %2d:%2d centres %.4f m (wanted %.4f)  overlap %.3f mm2  closest gap %.2f mm' % (g['driver'], g['driven'], za, zb, d, want, over * 1e6, gap * 1000))
data = {k: ([v.co.copy() for v in o.data.vertices], [tuple(p.vertices) for p in o.data.polygons]) for k, o in objs.items()}
def tree(part, m): v, f = data[part]; return BVHTree.FromPolygons([m @ c for c in v], f)
fixed = tree('Base', Matrix.Identity(4)); hits, reach, prev, cache = {}, {}, {}, {}
def scan(t, only=None):
    P = {n: v for n, v in pose(t).items() if only is None or n in only}; T = {'Base': fixed}; B = {}
    for n, (part, m) in P.items():
        key = tuple(round(c, 7) for r in m for c in r)
        if prev.get(n) != key: vs = [m @ c for c in data[part][0]]; cache[n] = (BVHTree.FromPolygons(vs, data[part][1]), [min(c[i] for c in vs) for i in range(3)], [max(c[i] for c in vs) for i in range(3)], max(hypot(c.x, c.y) for c in vs), max(c.z for c in vs)); prev[n] = key; moved.add(n)
        T[n] = cache[n][0]; r, z = cache[n][3:]; a = reach.setdefault(part, [0, 0]); a[0] = max(a[0], r) if not (n.startswith('Cog') and t < T_SEAT[2][1]) else a[0]; a[1] = max(a[1], z)
    for a, b in itertools.combinations(T, 2):
        if a not in moved and b not in moved: continue
        if a != 'Base' and any(cache[a][1][i] > cache[b][2][i] or cache[b][1][i] > cache[a][2][i] for i in range(3)): continue
        n = len(T[a].overlap(T[b]))
        if n: h = hits.setdefault((a, b), [0, 0, t]); h[0] += 1; h[1] = max(h[1], n)
moved = set(); t0 = time.time(); steps = 61 if 'fast' not in A else 13
for i in range(steps): moved = set() if i else {'*'}; scan(DURATION * i / (steps - 1))
print('CLIPPING  %d steps through the opening (%.0f s)' % (steps, time.time() - t0))
for i in range(81): moved = set(); scan(2 * TICK * i / 80, ('Escapement', 'Pendulum'))
for i in range(25): moved = set(); x = T_TRAIN[0] + .9 + .006 * i; scan(x)      # finely, through the meshes at full speed
print('          81 steps through a full pendulum swing, 25 fine steps with the train at speed')
for (a, b), (n, k, t) in sorted(hits.items()): bad += 1; print('  CLIP %-11s %-11s in %d steps, up to %d face pairs, first at %.2f s' % (a, b, n, k, t))
if not hits: print('  no two parts touch or cross at any step')
for k, o in objs.items():
    bm = bmesh.new(); bm.from_mesh(o.data); e = sum(1 for x in bm.edges if len(x.link_faces) == 1); nm = sum(1 for x in bm.edges if len(x.link_faces) > 2); bm.free()
    if e or nm: print('  %s: %d open edges (backs left off where buried in the part), %d shared by more than two faces' % (k, e, nm))
b = objs['Base'].data.vertices; print('REACH  Base %.3f m radius, %.3f high; whole closed: %.3f high' % (max(hypot(v.co.x, v.co.y) for v in b), max(v.co.z for v in b), max(PIVOT['Petal1'][2] + v.co.z for v in objs['Petal1'].data.vertices)))
print('       widest at any time:', ', '.join('%s %.3f' % (k, v[0]) for k, v in sorted(reach.items(), key=lambda q: -q[1][0])[:5])); print('CHECK', 'PASS' if not bad else 'FAIL %d' % bad)
