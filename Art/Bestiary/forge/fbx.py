# A binary FBX 7.4 written byte by byte: skeleton, skinned meshes, every clip as a take. Sculpt space (left +X, faces -Y, up +Z, metres) goes
# out as Y up, facing +Z: (x, y, z) -> (x, z, -y). Bones rest without rotation, so a curve is plainly what the joint is turned by.
import struct, zlib, numpy as np
from math import pi
TICK = 46186158000
M = np.array([[1, 0, 0], [0, 0, 1], [0, -1, 0]], float)
class L(int): pass
class F(float): pass
class Bo(int): pass
def arr(a): a = np.asarray(a); return a
def prop(v):
    if isinstance(v, np.ndarray):
        c = {'d': b'd', 'f': b'f', 'i': b'i'}.get(v.dtype.char, b'l'); r = v.tobytes(); z = zlib.compress(r, 6); return c + struct.pack('<III', len(v), 1, len(z)) + z
    if isinstance(v, bytes): return b'R' + struct.pack('<I', len(v)) + v
    if isinstance(v, str): b = v.encode(); return b'S' + struct.pack('<I', len(b)) + b
    if isinstance(v, Bo): return b'C' + struct.pack('<B', v)
    if isinstance(v, L): return b'L' + struct.pack('<q', v)
    if isinstance(v, F): return b'F' + struct.pack('<f', v)
    if isinstance(v, (int, np.integer)): return b'I' + struct.pack('<i', v)
    return b'D' + struct.pack('<d', v)
class N:
    def __init__(s, name, *p, kids=()): s.name, s.p, s.kids = name, p, list(kids)
    def add(s, name, *p, kids=()): n = N(name, *p, kids=kids); s.kids.append(n); return n
    def write(s, at):
        ps = b''.join(prop(p) for p in s.p); nm = s.name.encode(); head = 13 + len(nm); pos = at + head + len(ps); body = b''
        for k in s.kids: b = k.write(pos); body += b; pos += len(b)
        if s.kids or not s.p or s.name in ('AnimationLayer', 'AnimationStack'): body += b'\0' * 13; pos += 13          # Unity finds no clips in a file whose layers have no end marker
        return struct.pack('<III', pos, len(s.p), len(ps)) + struct.pack('<B', len(nm)) + nm + ps + body
def P(name, a, b, c, *v): return N('P', name, a, b, c, *v)
def euler(R):
    # XYZ order (x first), unrolled along the clip so that no angle jumps.
    y = -np.arcsin(np.clip(R[:, 2, 0], -1, 1)); x = np.arctan2(R[:, 2, 1], R[:, 2, 2]); z = np.arctan2(R[:, 1, 0], R[:, 0, 0]); lock = np.abs(np.cos(y)) < 1e-5
    if lock.any(): x = np.where(lock, 0, x); z = np.where(lock, np.arctan2(-R[:, 0, 1], R[:, 1, 1]), z)
    e = np.stack([x, y, z], 1); o = e.copy()
    for i in range(1, len(e)):
        a = e[i]; b = np.array([a[0] + pi, pi - a[1], a[2] + pi]); w = lambda q: q + 2 * pi * np.round((o[i - 1] - q) / (2 * pi)); a, b = w(a), w(b); o[i] = a if np.abs(a - o[i - 1]).sum() <= np.abs(b - o[i - 1]).sum() else b
    return np.degrees(o)
def write(path, bones, meshes, clips=None, fps=30, material='Skin', still_=.01):
    # bones: name -> (place, parent). meshes: name -> dict(v, n, uv, f, w, names[, mat]). clips: name -> (length, R[frame, bone], T[frame, bone]), bones in order.
    ids = iter(range(1000000, 9000000)); nid = lambda: L(next(ids)); O = N('Objects'); C = N('Connections'); names = list(bones); ix = {k: i for i, k in enumerate(names)}; W = {k: M @ np.asarray(a, float) * 100 for k, (a, u) in bones.items()}; counts = {}
    def obj(kind, name, cls, sub, **k): i = nid(); n = O.add(kind, i, name + '\0\x01' + cls, sub); counts[kind] = counts.get(kind, 0) + 1; return i, n
    oo = lambda a, b: C.add('C', 'OO', a, b); op = lambda a, b, p: C.add('C', 'OP', a, b, p); mid = {}; bid = {}
    for k, (a, u) in bones.items():
        i, n = obj('Model', k, 'Model', 'LimbNode' if u or k.endswith('_Root') else 'Null'); bid[k] = i; t = W[k] - (W[u] if u else 0); n.add('Version', 232); n.add('Properties70', kids=[P('RotationActive', 'bool', '', '', 1), P('InheritType', 'enum', '', '', 1), P('Lcl Translation', 'Lcl Translation', '', 'A', *map(float, t)), P('Lcl Rotation', 'Lcl Rotation', '', 'A', 0., 0., 0.), P('Lcl Scaling', 'Lcl Scaling', '', 'A', 1., 1., 1.)]); n.add('Shading', Bo(1)); n.add('Culling', 'CullingOff'); at, q = obj('NodeAttribute', k, 'NodeAttribute', 'LimbNode' if u or k.endswith('_Root') else 'Null'); q.add('Properties70', kids=[P('Size', 'double', 'Number', '', 3.)]); q.add('TypeFlags', 'Skeleton' if u else 'Null'); oo(at, i); oo(i, bid[u] if u else L(0))
    I4 = lambda t=(0, 0, 0): np.array([1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, *t, 1], float); posed = [(bid[k], I4(W[k])) for k in names]
    for mn, m in meshes.items():
        gi, g = obj('Geometry', mn, 'Geometry', 'Mesh'); v = m['v'] @ M.T * 100; n = m['n'] @ M.T; f = np.asarray(m['f'], np.int32); pv = f.copy(); pv[:, 2] = ~pv[:, 2]; g.add('GeometryVersion', 124); g.add('Vertices', v.astype(np.float64).ravel()); g.add('PolygonVertexIndex', pv.ravel().astype(np.int32)); ln = g.add('LayerElementNormal', 0); ln.add('Version', 101); ln.add('Name', ''); ln.add('MappingInformationType', 'ByPolygonVertex'); ln.add('ReferenceInformationType', 'Direct'); ln.add('Normals', n[f.ravel()].astype(np.float64).ravel())
        lu = g.add('LayerElementUV', 0); lu.add('Version', 101); lu.add('Name', 'UVMap'); lu.add('MappingInformationType', 'ByPolygonVertex'); lu.add('ReferenceInformationType', 'IndexToDirect'); lu.add('UV', m['uv'].astype(np.float64).ravel()); lu.add('UVIndex', f.ravel().astype(np.int32)); lm = g.add('LayerElementMaterial', 0); lm.add('Version', 101); lm.add('Name', ''); lm.add('MappingInformationType', 'AllSame'); lm.add('ReferenceInformationType', 'IndexToDirect'); lm.add('Materials', np.zeros(1, np.int32)); la = g.add('Layer', 0); la.add('Version', 100)
        for q in ('Normal', 'UV', 'Material'): e = la.add('LayerElement'); e.add('Type', 'LayerElement' + q); e.add('TypedIndex', 0)
        i, q = obj('Model', mn, 'Model', 'Mesh'); q.add('Version', 232); q.add('Properties70', kids=[P('RotationActive', 'bool', '', '', 1), P('InheritType', 'enum', '', '', 1), P('Lcl Translation', 'Lcl Translation', '', 'A', 0., 0., 0.), P('Lcl Rotation', 'Lcl Rotation', '', 'A', 0., 0., 0.), P('Lcl Scaling', 'Lcl Scaling', '', 'A', 1., 1., 1.)]); q.add('Shading', Bo(1)); q.add('Culling', 'CullingOff'); oo(gi, i); oo(i, L(0)); posed.append((i, I4())); mt = m.get('mat', material)
        if mt not in mid: mid[mt], q = obj('Material', mt, 'Material', ''); q.add('Version', 102); q.add('ShadingModel', 'phong'); q.add('MultiLayer', 0); q.add('Properties70', kids=[P('DiffuseColor', 'Color', '', 'A', .8, .8, .8)])
        oo(mid[mt], i)
        if m.get('w') is not None:
            si, s = obj('Deformer', mn, 'Deformer', 'Skin'); s.add('Version', 101); s.add('Link_DeformAcuracy', 50.); oo(si, gi)
            for b in names:
                w = m['w'][:, ix[b]]; k = np.flatnonzero(w > 1e-5)
                if not len(k): continue
                ci, c = obj('Deformer', b, 'SubDeformer', 'Cluster'); c.add('Version', 100); c.add('UserData', '', ''); c.add('Indexes', k.astype(np.int32)); c.add('Weights', w[k].astype(np.float64)); c.add('Transform', I4(-W[b])); c.add('TransformLink', I4(W[b])); oo(ci, si); oo(bid[b], ci)
    pi_, p = obj('Pose', 'BIND', 'Pose', 'BindPose'); p.add('Type', 'BindPose'); p.add('Version', 100); p.add('NbPoseNodes', len(posed)); [p.add('PoseNode', kids=[N('Node', i), N('Matrix', m)]) for i, m in posed]; takes = N('Takes'); takes.add('Current', '')
    for cn, (length, Rs, Ts) in (clips or {}).items():
        n = len(Rs); stop = L(round(length * TICK)); time = np.round(np.linspace(0, length, n) * TICK).astype(np.int64); si, s = obj('AnimationStack', cn, 'AnimStack', ''); s.add('Properties70', kids=[P(k, 'KTime', 'Time', '', L(0) if 'Start' in k else stop) for k in ('LocalStart', 'LocalStop', 'ReferenceStart', 'ReferenceStop')]); li, _ = obj('AnimationLayer', cn, 'AnimLayer', ''); oo(li, si); Q = np.einsum('ij,nbjk,lk->nbil', M, Rs, M)
        for k, (a, u) in bones.items():
            if not u or ix[k] >= Rs.shape[1]: continue          # what swings by itself has no part in a clip
            i, j = ix[k], ix[u]; E = euler(np.einsum('nji,njk->nik', Q[:, j], Q[:, i])); t = np.einsum('nji,nj->ni', Q[:, j], (Ts[:, i] - Ts[:, j]) @ M.T * 100)
            for what, val, short, still in (('Lcl Rotation', E, 'R', np.zeros(3)), ('Lcl Translation', t, 'T', W[k] - W[u])):
                if short == 'T' and np.abs(val - still).max() < still_: continue
                ni, q = obj('AnimationCurveNode', short, 'AnimCurveNode', ''); q.add('Properties70', kids=[P('d|' + c, 'Number', '', 'A', float(val[0, h])) for h, c in enumerate('XYZ')]); oo(ni, li); op(ni, bid[k], what)
                for h, c in enumerate('XYZ'):
                    v = val[:, h]; tm = time
                    if np.ptp(v) < 1e-4: v = v[[0, -1]]; tm = time[[0, -1]]
                    ci, q = obj('AnimationCurve', '', 'AnimCurve', ''); q.add('Default', float(v[0])); q.add('KeyVer', 4008); q.add('KeyTime', tm.astype(np.int64)); q.add('KeyValueFloat', v.astype(np.float32)); q.add('KeyAttrFlags', np.array([4], np.int32)); q.add('KeyAttrDataFloat', np.zeros(4, np.float32)); q.add('KeyAttrRefCount', np.array([len(v)], np.int32)); op(ci, ni, 'd|' + c)
        tk = takes.add('Take', cn); tk.add('FileName', cn + '.tak'); tk.add('LocalTime', L(0), stop); tk.add('ReferenceTime', L(0), stop)
    H = N('FBXHeaderExtension'); H.add('FBXHeaderVersion', 1003); H.add('FBXVersion', 7400); H.add('EncryptionType', 0); H.add('CreationTimeStamp', kids=[N('Version', 1000), N('Year', 2026), N('Month', 12), N('Day', 22), N('Hour', 0), N('Minute', 0), N('Second', 0), N('Millisecond', 0)]); H.add('Creator', 'Dungeon bestiary forge')
    G = N('GlobalSettings'); G.add('Version', 1000); G.add('Properties70', kids=[P('UpAxis', 'int', 'Integer', '', 1), P('UpAxisSign', 'int', 'Integer', '', 1), P('FrontAxis', 'int', 'Integer', '', 2), P('FrontAxisSign', 'int', 'Integer', '', 1), P('CoordAxis', 'int', 'Integer', '', 0), P('CoordAxisSign', 'int', 'Integer', '', 1), P('OriginalUpAxis', 'int', 'Integer', '', 1), P('OriginalUpAxisSign', 'int', 'Integer', '', 1), P('UnitScaleFactor', 'double', 'Number', '', 1.), P('OriginalUnitScaleFactor', 'double', 'Number', '', 1.), P('TimeMode', 'enum', '', '', 6), P('TimeSpanStart', 'KTime', 'Time', '', L(0)), P('TimeSpanStop', 'KTime', 'Time', '', L(TICK)), P('CustomFrameRate', 'double', 'Number', '', float(fps))])
    D = N('Documents'); D.add('Count', 1); d = D.add('Document', nid(), '', 'Scene'); d.add('RootNode', L(0)); Df = N('Definitions'); Df.add('Version', 100); Df.add('Count', sum(counts.values()) + 1); Df.add('ObjectType', 'GlobalSettings', kids=[N('Count', 1)]); [Df.add('ObjectType', k, kids=[N('Count', c)]) for k, c in counts.items()]
    out = b'Kaydara FBX Binary  \0\x1a\0' + struct.pack('<I', 7400)
    for n in (H, N('FileId', bytes.fromhex('28b32aeb b624ccc2 bfc8b02a a92bfcf1'.replace(' ', ''))), N('CreationTime', '1970-01-01 10:00:00:000'), N('Creator', 'Dungeon bestiary forge'), G, D, N('References'), Df, O, C, takes): out += n.write(len(out))
    out += b'\0' * 13 + bytes.fromhex('fabcab09d0c8d466b176fb83 1cf7267e'.replace(' ', '')) + b'\0' * 4; out += b'\0' * ((16 - len(out) % 16) or 16); out += struct.pack('<I', 7400) + b'\0' * 120 + bytes.fromhex('f85a8c6adef5d97eece90ce3758f290b'); open(path, 'wb').write(out); return len(out)
