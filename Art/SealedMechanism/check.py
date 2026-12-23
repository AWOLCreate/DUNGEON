# Measures the sealed mechanism:  python check.py [lod1] [whole: hidden triangles left in] [file: also read the OBJ back]
# 1. meshing: every pair of wheels, 48 phases through one tooth pitch: overlap of the two outlines and the closest gap.
# 2. clipping: every pair of parts through the whole opening, plus the pendulum and escape wheel through two full swings.
# 3. each part's outer reach.
import os, sys
here = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, here)
from sealed import *
import itertools, time
A = sys.argv[1:]; objs = build(1 if 'lod1' in A else 0, cull='whole' not in A); bad = 0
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
T = {k: Tree(o.corners() - o.pivot) for k, o in objs.items()}; ONE = np.eye(4); ONE[:3, 3] = PIVOT['Base']; hits, reach, moved, prev, box = {}, {}, set(), {}, {}
def scan(t, only=None):
    P = {n: v for n, v in pose(t).items() if only is None or n in only}; P['Base'] = ('Base', ONE); moved = set()
    for n, (part, m) in P.items():
        if n not in prev or np.abs(prev[n] - m).max() > 1e-9:
            c = T[part].pts @ m[:3, :3].T + m[:3, 3]; box[n] = (c.min(0), c.max(0)); prev[n] = m; moved.add(n)
            if not (part == 'Cog' and t < T_SEAT[2][1]): reach[part] = max(reach.get(part, 0), float(np.hypot(c[:, 0], c[:, 1]).max()))
    for a, b in itertools.combinations(P, 2):
        if (a not in moved and b not in moved) or (box[a][0] > box[b][1]).any() or (box[b][0] > box[a][1]).any(): continue
        n = crossings(T[P[a][0]], P[a][1], T[P[b][0]], P[b][1])
        if n: h = hits.setdefault((a, b), [0, 0, t]); h[0] += 1; h[1] = max(h[1], n)
t0 = time.time(); steps = 61
for i in range(steps): scan(DURATION * i / (steps - 1))
for i in range(81): scan(2 * TICK * i / 80, ('Escapement', 'Pendulum'))
for i in range(25): scan(T_TRAIN[0] + .9 + .006 * i)
print('CLIPPING  %d steps through the opening, 81 through a full pendulum swing, 25 fine steps with the train at speed (%.0f s)' % (steps, time.time() - t0))
for (a, b), (n, k, t) in sorted(hits.items()): bad += 1; print('  CLIP %-11s %-11s in %d steps, up to %d triangle pairs, first at %.2f s' % (a, b, n, k, t))
if not hits: print('  no two parts touch or cross at any step')
probe = objs['Cog'].corners() - objs['Cog'].pivot; near_ = np.eye(4); near_[:3, 3] = (.0005, 0, 0); print('  the test itself: a cog laid over a cog half a millimetre off gives', crossings(T['Cog'], np.eye(4), T['Cog'], near_), 'crossing pairs')
b = objs['Base'].corners().reshape(-1, 3); print('REACH  base %.3f m radius; closed height %.3f; widest at any time: %s' % (np.hypot(b[:, 0], b[:, 1]).max(), max(o.corners()[..., 2].max() for o in objs.values()), ', '.join('%s %.3f' % q for q in sorted(reach.items(), key=lambda q: -q[1])[:3])))
if 'file' in A:     # read the written file back and hold it against motion.json, as Unity will see it
    J = json.load(open(os.path.join(here, 'motion.json')))['parts']; O, v, vn, mats, worst = {}, [], [], set(), 1
    for l in open(os.path.join(here, 'SealedMechanism.obj')):
        q = l.split()
        if not q: continue
        if q[0] == 'v': v.append([float(c) for c in q[1:]])
        elif q[0] == 'vn': vn.append([float(c) for c in q[1:]])
        elif q[0] == 'o': O[q[1]] = f_ = []
        elif q[0] == 'usemtl': mats.add(q[1])
        elif q[0] == 'f': f_.append([[int(c) - 1 for c in w.split('/')] for w in q[1:]])
    v, vn = np.array(v), np.array(vn); back = 0; miss = [k for k in J if k not in O or k + '_LOD1' not in O]
    for k, f in O.items(): f = np.array(f); p = v[f[:, :, 0]]; g = np.cross(p[:, 1] - p[:, 0], p[:, 2] - p[:, 0]); back += int(((g * vn[f[:, :, 2]].mean(1)).sum(1) < 0).sum())
    P0 = {k: v[np.array(f)[:, :, 0]].reshape(-1, 3) + J[k.replace('_LOD1', '')]['pivotUnity'] for k, f in O.items()}; M_ = np.array(((-1, 0, 0), (0, 0, 1), (0, -1, 0)), float); w = 0
    for k, p in J.items():
        if 'axis' in p and p['kind'] != 'slide': w = max(w, np.abs(M_ @ turning(p['axis'], .7)[:3, :3] @ M_.T - turning(p['axisUnity'], .7)[:3, :3]).max())
        w = max(w, np.abs(M_ @ p['pivot'] - p['pivotUnity']).max())
    bad += len(miss) + (w > 1e-4); print('FILE   %d objects, missing %s, materials %s, triangles whose normal points inward %d, axis and pivot error %.6f, spindle tips at z %.3f' % (len(O), miss, sorted(mats), back, w, P0['Base'][:, 2].max()))
print('CHECK', 'PASS' if not bad else 'FAIL %d' % bad)
