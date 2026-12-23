"""Binary FBX, read and written directly (no DCC tool): just enough for static meshes with one UV set and split normals."""
import struct, zlib, numpy as np

HEAD = b'Kaydara FBX Binary  \x00\x1a\x00'


class Node:
    def __init__(self, name, props=(), kids=()):
        self.name, self.props, self.kids = name, list(props), list(kids)

    def get(self, name):
        return next((k for k in self.kids if k.name == name), None)

    def all(self, name):
        return [k for k in self.kids if k.name == name]


# ---- reading ---------------------------------------------------------------------------------------------------------------
def _prop(b, o):
    t = chr(b[o]); o += 1
    if t in 'YCILFD':
        f = {'Y': '<h', 'C': '<?', 'I': '<i', 'L': '<q', 'F': '<f', 'D': '<d'}[t]
        v = struct.unpack_from(f, b, o)[0]; return {'L': L, 'Y': Y, 'F': F}.get(t, lambda x: x)(v), o + struct.calcsize(f)
    if t in 'SR':
        n = struct.unpack_from('<I', b, o)[0]; o += 4
        d = b[o:o + n]
        return (d.decode('utf8', 'replace') if t == 'S' else d), o + n
    n, enc, size = struct.unpack_from('<III', b, o); o += 12
    d = b[o:o + size]
    if enc:
        d = zlib.decompress(d)
    return np.frombuffer(d, {'f': '<f4', 'd': '<f8', 'l': '<i8', 'i': '<i4', 'b': '?', 'c': 'u1'}[t], n), o + size


def read(path):
    b = open(path, 'rb').read()
    assert b[:len(HEAD)] == HEAD, path
    ver = struct.unpack_from('<I', b, 23)[0]
    fmt, null = ('<QQQB', 25) if ver >= 7500 else ('<IIIB', 13)

    def node(o):
        end, n, plen, ln = struct.unpack_from(fmt, b, o)
        if end == 0:
            return None, o + null
        o += null
        name = b[o:o + ln].decode(); o += ln
        props = []
        for _ in range(n):
            p, o = _prop(b, o); props.append(p)
        kids = []
        while o < end:
            k, o = node(o)
            if k is None:
                break
            kids.append(k)
        return Node(name, props, kids), end
    o, top = 27, []
    while True:
        k, o = node(o)
        if k is None:
            return Node('', [ver], top)
        top.append(k)


def meshes(path):
    """[(name, vertices as stored, triangles, corner normals, corner uv, node transform props)], in the file's own axes."""
    r = read(path); obj, con = r.get('Objects'), r.get('Connections')
    up = {}
    for c in con.kids:
        up.setdefault(c.props[1], []).append(c.props[2])
    models = {m.props[0]: m for m in obj.all('Model')}
    out = []
    for g in obj.all('Geometry'):
        v = np.array(g.get('Vertices').props[0], float).reshape(-1, 3)
        pi = np.array(g.get('PolygonVertexIndex').props[0])
        ends = np.flatnonzero(pi < 0); idx = np.where(pi < 0, ~pi, pi)
        corner, s = [], 0
        for e in ends:
            for k in range(s + 1, e):
                corner.append((s, k, k + 1))
            s = e + 1
        corner = np.array(corner)

        def layer(node, data, index, w):
            L = g.get(node)
            if L is None:
                return None
            d = np.array(L.get(data).props[0], float).reshape(-1, w)
            if L.get('ReferenceInformationType').props[0] == 'IndexToDirect':
                d = d[np.array(L.get(index).props[0])]
            return d[corner] if L.get('MappingInformationType').props[0] == 'ByPolygonVertex' else d[idx[corner]]
        m = next((models[u] for u in up.get(g.props[0], []) if u in models), None)
        tr = {p.props[0]: p.props[4:] for p in (m.get('Properties70').kids if m and m.get('Properties70') else [])}
        out.append(dict(name=m.props[1].split('\x00')[0] if m else '?', v=v, f=idx[corner],
                        n=layer('LayerElementNormal', 'Normals', 'NormalsIndex', 3),
                        t=layer('LayerElementUV', 'UV', 'UVIndex', 2), tr=tr))
    return out, r


# ---- writing ----------------------------------------------------------------------------------------------------------------
class L(int):
    """A 64-bit whole number (object ids)."""
class Y(int): """A 16-bit whole number."""
class F(float): """A 32-bit number with a fraction."""


def _pack(p):
    if isinstance(p, bool): return b'C' + struct.pack('<?', p)
    if isinstance(p, L): return b'L' + struct.pack('<q', p)
    if isinstance(p, Y): return b'Y' + struct.pack('<h', p)
    if isinstance(p, F): return b'F' + struct.pack('<f', p)
    if isinstance(p, int): return b'I' + struct.pack('<i', p)
    if isinstance(p, float): return b'D' + struct.pack('<d', p)
    if isinstance(p, str): q = p.encode(); return b'S' + struct.pack('<I', len(q)) + q
    if isinstance(p, bytes): return b'R' + struct.pack('<I', len(p)) + p
    t = {'f8': b'd', 'f4': b'f', 'i4': b'i', 'i8': b'l', 'b1': b'b', 'u1': b'c'}[p.dtype.str[1:]]; raw = p.tobytes(); z = zlib.compress(raw, 6)
    return t + (struct.pack('<III', p.size, 1, len(z)) + z if len(z) < len(raw) else struct.pack('<III', p.size, 0, len(raw)) + raw)


def _node(n, at):
    props = b''.join(_pack(p) for p in n.props); name = n.name.encode(); body = props; pos = at + 13 + len(name) + len(props); kids = b''
    for k in n.kids:
        b = _node(k, pos + len(kids)); kids += b
    if n.kids or not n.props: kids += b'\0' * 13
    return struct.pack('<IIIB', pos + len(kids), len(n.props), len(props), len(name)) + name + body + kids


def write(path, objects, creator='DUNGEON forge'):
    """objects: [(name, mesh)], mesh: v, f, n (per point), t (per point) in the file's own axes (right-handed, Y up, metres)."""
    N = Node; P = lambda *a: N('P', a); ids = 1000003; G, M, con, mat = [], [], [], L(900001)
    for i, (name, m) in enumerate(objects):
        g, o = L(ids + i * 10), L(ids + i * 10 + 5); v, vi = np.unique(np.round(m['v'], 7), axis=0, return_inverse=True); f = vi.reshape(-1)[m['f']].astype('<i4'); pi_ = f.copy(); pi_[:, 2] = ~pi_[:, 2]; nn, ni = np.unique(np.round(m['n'], 5), axis=0, return_inverse=True); tt, ti = np.unique(np.round(m['t'], 6), axis=0, return_inverse=True); layer = lambda kind, ver, nm, data, idx: N(kind, [0], [N('Version', [ver]), N('Name', [nm]), N('MappingInformationType', ['ByPolygonVertex']), N('ReferenceInformationType', ['IndexToDirect']), data, idx])
        el = lambda k: N('LayerElement', [], [N('Type', [k]), N('TypedIndex', [0])])
        G.append(N('Geometry', [g, name + '\0\1Geometry', 'Mesh'], [N('Properties70'), N('GeometryVersion', [124]), N('Vertices', [v.astype('<f8').ravel()]), N('PolygonVertexIndex', [pi_.ravel()]),
            layer('LayerElementNormal', 101, '', N('Normals', [nn.astype('<f8').ravel()]), N('NormalsIndex', [ni.reshape(-1)[m['f']].astype('<i4').ravel()])), layer('LayerElementUV', 101, 'UVMap', N('UV', [tt.astype('<f8').ravel()]), N('UVIndex', [ti.reshape(-1)[m['f']].astype('<i4').ravel()])),
            N('LayerElementMaterial', [0], [N('Version', [101]), N('Name', ['']), N('MappingInformationType', ['AllSame']), N('ReferenceInformationType', ['IndexToDirect']), N('Materials', [np.zeros(1, '<i4')])]), N('Layer', [0], [N('Version', [100]), el('LayerElementNormal'), el('LayerElementUV'), el('LayerElementMaterial')])]))
        M.append(N('Model', [o, name + '\0\1Model', 'Mesh'], [N('Version', [232]), N('Properties70', [], [P('DefaultAttributeIndex', 'int', 'Integer', '', 0), P('InheritType', 'enum', '', '', 1)]), N('MultiLayer', [0]), N('MultiTake', [0]), N('Shading', [True]), N('Culling', ['CullingOff'])])); con += [(o, L(0)), (g, o), (mat, o)]
    col = lambda n, *c: P(n, 'Color', '', 'A', *map(float, c)); mt = N('Material', [mat, objects[0][0] + '\0\1Material', ''], [N('Version', [102]), N('ShadingModel', ['Phong']), N('MultiLayer', [0]), N('Properties70', [], [col('DiffuseColor', .8, .8, .8)])])
    I = lambda n, v: P(n, 'int', 'Integer', '', v); num = lambda n, v: P(n, 'double', 'Number', '', v); ot = lambda n, c: N('ObjectType', [n], [N('Count', [c])])
    top = [N('FBXHeaderExtension', [], [N('FBXHeaderVersion', [1003]), N('FBXVersion', [7400]), N('EncryptionType', [0]), N('CreationTimeStamp', [], [N(k, [v]) for k, v in (('Version', 1000), ('Year', 2026), ('Month', 12), ('Day', 22), ('Hour', 12), ('Minute', 0), ('Second', 0), ('Millisecond', 0))]), N('Creator', [creator])]),
           N('FileId', [bytes.fromhex('28b32aebb624ccc2bfc8b02aa92bfcf1')]), N('CreationTime', ['1970-01-01 10:00:00:000']), N('Creator', [creator]),
           N('GlobalSettings', [], [N('Version', [1000]), N('Properties70', [], [I('UpAxis', 1), I('UpAxisSign', 1), I('FrontAxis', 2), I('FrontAxisSign', 1), I('CoordAxis', 0), I('CoordAxisSign', 1), I('OriginalUpAxis', -1), I('OriginalUpAxisSign', 1), num('UnitScaleFactor', 100.), num('OriginalUnitScaleFactor', 100.), P('TimeMode', 'enum', '', '', 11)])]),
           N('Documents', [], [N('Count', [1]), N('Document', [L(559176024), 'Scene', 'Scene'], [N('Properties70', [], [P('SourceObject', 'object', '', ''), P('ActiveAnimStackName', 'KString', '', '', '')]), N('RootNode', [L(0)])])]), N('References'),
           N('Definitions', [], [N('Version', [100]), N('Count', [1 + len(G) + len(M) + 1]), ot('GlobalSettings', 1), ot('Geometry', len(G)), ot('Model', len(M)), ot('Material', 1)]), N('Objects', [], G + M + [mt]), N('Connections', [], [N('C', ['OO', a, b]) for a, b in con]), N('Takes', [], [N('Current', [''])])]
    dump(path, top)


def dump(path, top):
    """Writes a whole tree, built here or read from another file."""
    out = HEAD + struct.pack('<I', 7400)
    for n in top: out += _node(n, len(out))
    out += b'\0' * 13 + bytes.fromhex('fabcab09d0c8d466b176fb831cf7267e') + b'\0' * 4; pad = 16 - len(out) % 16; out += b'\0' * pad + struct.pack('<I', 7400) + b'\0' * 120 + bytes.fromhex('f85a8c6adef5d97eece90ce3758f290b'); open(path, 'wb').write(out)
