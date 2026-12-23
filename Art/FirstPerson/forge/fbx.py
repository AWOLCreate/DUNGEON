"""Reads and writes binary FBX, in plain Python. The arms' skeleton (names, places, axes, bind poses) is a contract with the game's grip and
animation code, so it is not made anew: `skin()` takes the file that carries it, puts a new mesh, new weights and new materials on it,
and leaves every joint exactly where it was."""
import struct, zlib
import numpy as np

SHORT = {'Y': '<h', 'C': '<B', 'I': '<i', 'F': '<f', 'D': '<d', 'L': '<q'}
KIND = {'f': '<f4', 'd': '<f8', 'l': '<i8', 'i': '<i4', 'b': 'u1'}

class Node:
    def __init__(s, name, props=(), kids=()): s.name, s.props, s.kids = name, list(props), list(kids)      # props: (type letter, value)
    def get(s, name): return next((k for k in s.kids if k.name == name), None)
    def all(s, name): return [k for k in s.kids if k.name == name]
    def val(s, i=0): return s.props[i][1]
    def put(s, name, *props):
        k = s.get(name)
        if k is None: k = Node(name); s.kids.append(k)
        k.props = list(props); return k

def read(path):
    b = open(path, 'rb').read(); assert b[:20] == b'Kaydara FBX Binary  '; ver = struct.unpack_from('<I', b, 23)[0]; big = ver >= 7500
    def node(p):
        end, n, _ = struct.unpack_from('<QQQ' if big else '<III', b, p); p += 24 if big else 12; ln = b[p]; name = b[p + 1:p + 1 + ln].decode(); p += 1 + ln
        if end == 0: return None, p
        props = []
        for _ in range(n):
            t = chr(b[p]); p += 1
            if t in SHORT: props.append((t, struct.unpack_from(SHORT[t], b, p)[0])); p += struct.calcsize(SHORT[t])
            elif t in 'SR': m = struct.unpack_from('<I', b, p)[0]; props.append((t, b[p + 4:p + 4 + m])); p += 4 + m
            else: cnt, enc, m = struct.unpack_from('<III', b, p); raw = b[p + 12:p + 12 + m]; props.append((t, np.frombuffer(zlib.decompress(raw) if enc else raw, KIND[t], cnt).copy())); p += 12 + m
        kids = []
        while p < end:
            k, p = node(p)
            if k is None: break
            kids.append(k)
        return Node(name, props, kids), end
    root = Node(''); p = 27
    while True:
        k, p = node(p)
        if k is None: break
        root.kids.append(k)
    return root, ver

def write(path, root, ver=7400):
    out = bytearray(b'Kaydara FBX Binary  \0\x1a\0' + struct.pack('<I', ver)); assert ver < 7500
    def prop(t, v):
        if t in SHORT: return t.encode() + struct.pack(SHORT[t], v)
        if t in 'SR': v = v.encode() if isinstance(v, str) else v; return t.encode() + struct.pack('<I', len(v)) + v
        raw = np.asarray(v, KIND[t]).tobytes(); z = zlib.compress(raw, 6); return t.encode() + struct.pack('<III', len(v), 1, len(z)) + z
    def node(k):
        at = len(out); ps = b''.join(prop(*p) for p in k.props); nm = k.name.encode(); out.extend(b'\0' * 12 + bytes([len(nm)]) + nm + ps)
        for q in k.kids: node(q)
        if k.kids or not k.props: out.extend(b'\0' * 13)
        struct.pack_into('<III', out, at, len(out), len(k.props), len(ps))
    for k in root.kids: node(k)
    out.extend(b'\0' * 13 + bytes.fromhex('fabcab09d0c8d466b176fb831cf7267e') + b'\0' * 4); out.extend(b'\0' * ((16 - len(out) % 16) or 16)); out.extend(struct.pack('<I', ver) + b'\0' * 120 + bytes.fromhex('f85a8c6adef5d97eece90ce3758f290b'))
    open(path, 'wb').write(out); return len(out)

nm = lambda k: k.props[1][1].split(b'\0')[0].decode()
def links(root): return [(c.val(0), c.val(1), c.val(2)) for c in root.get('Connections').kids]
def props70(k): return {p.val(0).decode(): [q[1] for q in p.props[4:]] for p in (k.get('Properties70').kids if k.get('Properties70') else [])}

def load(path):
    """mesh in the file's own units: v, f (polygons), uv and n per corner, material per polygon, names, weights, bones' bind matrices"""
    root, ver = read(path); O = root.get('Objects'); con = links(root); obj = {k.val(0): k for k in O.kids}; g = O.get('Geometry'); v = g.get('Vertices').val().reshape(-1, 3); pv = g.get('PolygonVertexIndex').val(); ends = np.flatnonzero(pv < 0); idx = np.where(pv < 0, ~pv, pv); f = np.split(idx, ends + 1)[:-1]
    ln = g.get('LayerElementNormal'); n = ln.get('Normals').val().reshape(-1, 3); n = n[ln.get('NormalsIndex').val()] if ln.get('NormalsIndex') else n; n = n[idx] if ln.get('MappingInformationType').val() == b'ByVertice' else n
    lu = g.get('LayerElementUV'); uv = lu.get('UV').val().reshape(-1, 2); uv = uv[lu.get('UVIndex').val()] if lu.get('UVIndex') else uv
    lm = g.get('LayerElementMaterial'); m = lm.get('Materials').val() if lm else np.zeros(1, int); m = np.full(len(f), m[0]) if len(m) == 1 else m
    W = {}; bind = {}; mats = []; par = {}
    for c in con:
        a, b = obj.get(c[1]), obj.get(c[2])
        if a is None or b is None: continue
        if b.name == 'Deformer' and a.name == 'Model': cl = b; W[nm(a)] = (cl.get('Indexes').val() if cl.get('Indexes') else np.zeros(0, int), cl.get('Weights').val() if cl.get('Weights') else np.zeros(0)); bind[nm(a)] = cl.get('TransformLink').val().reshape(4, 4).T
        if a.name == 'Material' and b.name == 'Model': mats.append(nm(a))
        if a.name == 'Model' and b.name == 'Model': par[nm(a)] = nm(b)
    return dict(root=root, ver=ver, v=v, f=f, n=n, uv=uv, m=m, mats=mats, W=W, bind=bind, par=par, scale=props70(root.get('GlobalSettings')).get('UnitScaleFactor'))

def skin(src, out, name, v, n, uv, f, mi, mats, W, bones):
    """src: the file whose skeleton is kept. v, n, uv: one a vertex; f: triangles; mi: material number of each; W: weights, a column a bone."""
    d = load(src); root = d['root']; O = root.get('Objects'); con = links(root); obj = {k.val(0): k for k in O.kids}; g = O.get('Geometry'); f = np.asarray(f, int)
    model = next(k for k in O.kids if k.name == 'Model' and k.props[2][1] == b'Mesh'); full = lambda a, c: (a.encode() + b'\0\x01' + c); g.props[1] = ('S', full(name, b'Geometry')); model.props[1] = ('S', full(name, b'Model'))
    pv = f.copy(); pv[:, 2] = ~pv[:, 2]; keep = [k for k in g.kids if k.name in ('Properties70', 'GeometryVersion')]; g.kids = keep; g.put('Vertices', ('d', np.asarray(v, float).ravel())); g.put('PolygonVertexIndex', ('i', pv.ravel()))
    def layer(kind, mp, ref, *kids): k = Node('LayerElement' + kind, [('I', 0)], [Node('Version', [('I', 101)]), Node('Name', [('S', 'UVMap' if kind == 'UV' else '')]), Node('MappingInformationType', [('S', mp)]), Node('ReferenceInformationType', [('S', ref)])] + [Node(a, [b]) for a, b in kids]); g.kids.append(k)
    layer('Normal', 'ByPolygonVertex', 'Direct', ('Normals', ('d', np.asarray(n, float)[f.ravel()].ravel()))); layer('UV', 'ByPolygonVertex', 'IndexToDirect', ('UV', ('d', np.asarray(uv, float).ravel())), ('UVIndex', ('i', f.ravel()))); layer('Material', 'ByPolygon', 'IndexToDirect', ('Materials', ('i', np.asarray(mi))))
    g.kids.append(Node('Layer', [('I', 0)], [Node('Version', [('I', 100)])] + [Node('LayerElement', [], [Node('Type', [('S', 'LayerElement' + t)]), Node('TypedIndex', [('I', 0)])]) for t in ('Normal', 'UV', 'Material')]))
    # materials: as many as asked for, under the names the slots have
    C = root.get('Connections'); old = [k for k in O.kids if k.name == 'Material']; ids = {k.val(0) for k in old}; proto = old[0]; O.kids = [k for k in O.kids if k.val(0) not in ids]; C.kids = [c for c in C.kids if c.val(1) not in ids and c.val(2) not in ids]; base = 700000001
    for i, m in enumerate(mats): O.kids.append(Node('Material', [('L', base + i), ('S', full(m, b'Material')), ('S', '')], proto.kids)); C.kids.append(Node('C', [('S', 'OO'), ('L', base + i), ('L', model.val(0))]))
    # weights
    who = {}
    for _, a, b in con:
        if obj.get(b) is not None and obj[b].name == 'Deformer' and obj.get(a) is not None and obj[a].name == 'Model': who[b] = nm(obj[a])
    for k in O.kids:
        if k.name != 'Deformer': continue
        if k.props[2][1] == b'Skin': k.props[1] = ('S', full(name, b'Deformer')); continue
        b = who[k.val(0)]; w = W[:, bones.index(b)] if b in bones else np.zeros(len(v)); i = np.flatnonzero(w > 1e-5); k.put('Indexes', ('i', i)); k.put('Weights', ('d', w[i]))
    # who made it, and when it does not matter
    for k in O.kids:
        if k.name == 'Material': continue
    H = root.get('FBXHeaderExtension'); H.put('Creator', ('S', 'Dungeon first-person forge'))
    H.kids = [k for k in H.kids if k.name != 'SceneInfo']; c = root.get('Creator')
    if c: c.props = [('S', 'Dungeon first-person forge')]
    for t in root.get('Definitions').kids:
        if t.name == 'ObjectType' and t.val() == b'Material': t.get('Count').props = [('I', len(mats))]
    n_ = sum(t.get('Count').val() for t in root.get('Definitions').kids if t.name == 'ObjectType'); root.get('Definitions').put('Count', ('I', n_))
    return write(out, root, d['ver'])
