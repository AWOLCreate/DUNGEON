"""Takes the spike off the little fingertips of the player's body: on each hand a few points of the tip had been left about 29 mm out,
beside the ring finger. Only those points (and the normals round them) are changed, inside the file: bones, weights, layout and every
other point stay as they are.
  blender -b --factory-startup -P Art/PhaseX/Hands/little_tip.py -- <DungeonMotion.fbx> <out.fbx>"""
import sys, array
import numpy as np
from io_scene_fbx import parse_fbx, encode_bin
src, dst = sys.argv[sys.argv.index('--') + 1:][:2]
root, ver = parse_fbx.parse(src)
find = lambda e, n: [c for c in e.elems if c.id == n]
ob = find(root, b'Objects')[0]
geo = [g for g in find(ob, b'Geometry') if g.props[2] == b'Mesh'][0]
ve = find(geo, b'Vertices')[0]; pe = find(geo, b'PolygonVertexIndex')[0]; le = find(geo, b'LayerElementNormal')[0]; ne = find(le, b'Normals')[0]; ni = find(le, b'NormalsIndex')[0]
V = np.array(ve.props[0], float).reshape(-1, 3); N = np.array(ne.props[0], float).reshape(-1, 3); NI = np.array(ni.props[0])
F = []; f = []
for i in pe.props[0]:
    f.append(i if i >= 0 else ~i)
    if i < 0: F.append(f); f = []
# the skin cluster of each little fingertip, by the names of the bones
con = find(root, b'Connections')[0]; name = {}; cl = {}
for o in ob.elems:
    if o.id == b'Model': name[o.props[0]] = o.props[1].split(b'\x00')[0].decode()
    if o.id == b'Deformer' and o.props[2] == b'Cluster': cl[o.props[0]] = o
tips = {}
for c in con.elems:
    a, b = c.props[1], c.props[2]
    if b in cl and name.get(a, '') in ('LeftLittle3', 'RightLittle3', 'LeftLittle2', 'RightLittle2'): tips[name[a]] = cl[b]
nb = [set() for _ in V]
for f in F:
    for a, b in zip(f, f[1:] + f[:1]): nb[a].add(b); nb[b].add(a)
moved = []
for s in ('Left', 'Right'):
    ix = np.array(find(tips[s + 'Little3'], b'Indexes')[0].props[0]); w = np.array(find(tips[s + 'Little3'], b'Weights')[0].props[0]); ix = ix[w > .5]
    mid = np.median(V[ix], 0); d = np.linalg.norm(V[ix] - mid, axis=1); bad = ix[d > np.median(d) * 2.2]
    print('TIP', s, len(ix), 'points, stray', bad.tolist(), 'median', round(float(np.median(d)), 4), 'stray at', np.round(np.sort(d)[-8:], 4).tolist())
    assert len(bad) == 6
    for _ in range(300):
        for i in bad: V[i] = np.mean([V[j] for j in nb[i]], 0)
    good = np.setdiff1d(ix, bad); ring = np.array(sorted({j for i in bad for j in nb[i]} - set(bad)))
    # a little out, so that the end is round where they close it and not flat
    c = V[good].mean(0); out = V[bad].mean(0) - c; out /= np.linalg.norm(out); size = np.linalg.norm(V[ring] - V[ring].mean(0), axis=1).mean()
    for i in bad: V[i] += out * size * .30 * max(0, 1 - (np.linalg.norm(V[i] - V[bad].mean(0)) / (size * 1.6)) ** 2)
    moved += bad.tolist()
touch = sorted(set(moved) | {j for i in moved for j in nb[i]}); acc = {i: np.zeros(3) for i in touch}
for f in F:
    if set(f) & acc.keys():
        p = V[f]; n = sum((np.cross(p[k] - p[0], p[k + 1] - p[0]) for k in range(1, len(f) - 1)), np.zeros(3))
        for i in f:
            if i in acc: acc[i] += n
for i in touch: N[NI[i]] = acc[i] / np.linalg.norm(acc[i])
def build(e):
    o = encode_bin.FBXElem(e.id)
    for p, t in zip(e.props, bytes(e.props_type)):
        t = chr(t)
        if e is ve or e is ne: o.add_float64_array(array.array('d', (V if e is ve else N).ravel())); continue
        {'B': o.add_bool, 'C': o.add_char, 'Z': getattr(o, 'add_int8', None), 'Y': o.add_int16, 'I': o.add_int32, 'F': o.add_float32, 'D': o.add_float64, 'L': o.add_int64, 'R': o.add_bytes, 'S': o.add_string,
         'f': o.add_float32_array, 'i': o.add_int32_array, 'd': o.add_float64_array, 'l': o.add_int64_array, 'b': o.add_bool_array, 'c': o.add_byte_array}[t](p)
    o.elems = [build(c) for c in e.elems]; return o
encode_bin.write(dst, build(root), ver)
# read back: everything but those points must be the same
def flat(e, at=()):
    yield at + (e.id,), [bytes(e.props_type)] + [p.tobytes() if hasattr(p, 'tobytes') else p for p in e.props]
    for k, c in enumerate(e.elems): yield from flat(c, at + (e.id, k))
a, b = dict(flat(parse_fbx.parse(src)[0])), dict(flat(parse_fbx.parse(dst)[0]))
print('TIP keys same', a.keys() == b.keys(), 'changed:', [k[-1] for k in a if a[k] != b.get(k)])
