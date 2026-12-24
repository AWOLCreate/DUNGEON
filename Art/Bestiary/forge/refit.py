# New clips for a body that is already in the game: the mesh, its skeleton and its weights are read out of its FBX, every clip is made afresh by
# the motion code, and the file is written again with the same mesh. For when only the way a creature moves has changed.
#   python3 refit.py hound [spider ...]       read the skins, make the clips, write <Name>.fbx, Flow/<Name>_Flow.fbx and moves.json
#   python3 refit.py same hound               write nothing: only say how far the clips are from those in the game
import os, sys, struct, zlib, json, pickle, types, importlib
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path[:0] = [os.path.join(HERE, '..', 'beasts'), HERE]
import numpy as np
import fbx, whole
GAME = os.path.join(HERE, '..', '..', '..', 'Assets', 'Resources', 'World', 'Bestiary')
def nodes(d, at, end):
    # The tree of a binary FBX, (name, values, children).
    out = []
    while at < end:
        stop, n, size, k = struct.unpack_from('<IIIB', d, at)
        if not stop: break
        name = d[at + 13:at + 13 + k].decode(); p = at + 13 + k; v = []
        for _ in range(n):
            c = chr(d[p]); p += 1
            if c in 'dfil': m, z, s = struct.unpack_from('<III', d, p); p += 12; r = d[p:p + s]; v.append(np.frombuffer(zlib.decompress(r) if z else r, {'d': '<f8', 'f': '<f4', 'i': '<i4', 'l': '<i8'}[c])); p += s
            elif c in 'SR': s, = struct.unpack_from('<I', d, p); v.append(d[p + 4:p + 4 + s]); p += 4 + s
            else: f = {'C': '<B', 'L': '<q', 'F': '<f', 'I': '<i', 'D': '<d', 'Y': '<h'}[c]; v.append(struct.unpack_from(f, d, p)[0]); p += struct.calcsize(f)
        out.append((name, v, nodes(d, p, stop) if p < stop else [])); at = stop
    return out
def read(path):
    # -> (bones, meshes) as fbx.write takes them.
    top = {n[0]: n for n in nodes(open(path, 'rb').read(), 27, os.path.getsize(path))}; I = fbx.M.T; kid = lambda n, k: next(x for x in n[2] if x[0] == k); title = lambda n: n[1][1].split(b'\0')[0].decode(); up = {}
    for _, v, _k in top['Connections'][2]:
        if v[0] == b'OO': up.setdefault(v[1], []).append(v[2])
    models, geo, skin, mats = {}, {}, {}, {}; clusters = []; A = {}
    for n in top['Objects'][2]:
        i = n[1][0]
        if n[0] == 'Model': models[i] = n
        elif n[0] == 'Geometry': geo[i] = n
        elif n[0] == 'Material': mats[i] = title(n)
        elif n[0] == 'Deformer' and n[1][2] == b'Skin': skin[i] = up[i][0]
        elif n[0] == 'Deformer': clusters.append(n)
    of = {m: next(g for g in geo if m in up.get(g, ())) for m, n in models.items() if n[1][2] == b'Mesh'}; paint = {m: next(t for i, t in mats.items() if m in up.get(i, ())) for m in of}; bones = {}
    for i, n in models.items():
        if i in of: continue
        p = next(x for x in kid(n, 'Properties70')[2] if x[1][0] == b'Lcl Translation')[1][4:]; u = next((title(models[q]) for q in up[i] if q in models), None); bones[title(n)] = (np.array(p) / 100 @ I.T + (bones[u][0] if u else 0), u)
    names = list(bones); meshes = {}
    for m, g in of.items():
        n = geo[g]; f = kid(n, 'PolygonVertexIndex')[1][0].reshape(-1, 3).copy(); f[:, 2] = ~f[:, 2]; v = kid(n, 'Vertices')[1][0].reshape(-1, 3) / 100 @ I.T; nr = np.zeros_like(v); nr[f.ravel()] = kid(kid(n, 'LayerElementNormal'), 'Normals')[1][0].reshape(-1, 3) @ I.T; meshes[title(models[m])] = dict(v=v, n=nr, f=f, uv=kid(kid(n, 'LayerElementUV'), 'UV')[1][0].reshape(-1, 2), w=np.zeros((len(v), len(names)), np.float32), mat=paint[m], g=g)
    for n in clusters:
        g = skin[up[n[1][0]][0]]; m = next(x for x in meshes.values() if x['g'] == g)
        if any(x[0] == 'Indexes' for x in n[2]): m['w'][kid(n, 'Indexes')[1][0], names.index(title(n))] = kid(n, 'Weights')[1][0]
    for m in meshes.values(): del m['g']
    return bones, meshes
def clips(path):
    # Clip -> {bone and channel: (times, values)}: what the file says, for comparing.
    top = {n[0]: n for n in nodes(open(path, 'rb').read(), 27, os.path.getsize(path))}; obj = {n[1][0]: n for n in top['Objects'][2]}; links = [n[1] for n in top['Connections'][2]]; kid = lambda n, k: next(x for x in n[2] if x[0] == k); title = lambda i: obj[i][1][1].split(b'\0')[0].decode(); layer = {}; bone = {}; out = {}
    for v in links:
        if v[1] in obj and obj[v[1]][0] == 'AnimationCurveNode': (layer if v[0] == b'OO' else bone)[v[1]] = v[2] if v[0] == b'OO' else (title(v[2]), v[3].decode()[4:5])
    for v in links:
        if v[1] in obj and obj[v[1]][0] == 'AnimationCurve': c = title(layer[v[2]]); out.setdefault(c, {})[(*bone[v[2]], v[3].decode()[-1])] = (kid(obj[v[1]], 'KeyTime')[1][0], kid(obj[v[1]], 'KeyValueFloat')[1][0])
    return out
def world(path, bones, rig):
    # Clip -> (turns, places) of the rig's bones, frame by frame, as they are in the file.
    C = clips(path); out = {}; N = rig.names; I = fbx.M.T
    for c, K in C.items():
        n = max(len(t) for t, _ in K.values()); at = max((t for t, _ in K.values()), key=len); Rs = np.zeros((n, len(N), 3, 3)); Ts = np.zeros((n, len(N), 3)); g = lambda b, w, h, d: np.interp(at, *K[b, w, h]) if (b, w, h) in K else np.full(n, d)
        for i, b in enumerate(N):
            u = bones[b][1]
            if not u: Rs[:, i] = np.eye(3); Ts[:, i] = bones[b][0]; continue
            j = N.index(u); x, y, z = (np.radians(g(b, 'R', h, 0.)) for h in 'XYZ'); o, l = np.zeros(n), np.ones(n); S = lambda *r: np.stack([np.stack(q, 1) for q in r], 1); q = S((np.cos(z), -np.sin(z), o), (np.sin(z), np.cos(z), o), (o, o, l)) @ S((np.cos(y), o, np.sin(y)), (o, l, o), (-np.sin(y), o, np.cos(y))) @ S((l, o, o), (o, np.cos(x), -np.sin(x)), (o, np.sin(x), np.cos(x))); q = I @ q @ I.T; d = fbx.M @ (bones[b][0] - bones[u][0]) * 100; t = np.stack([g(b, 'T', h, d[e]) for e, h in enumerate('XYZ')], 1) / 100 @ I.T; Rs[:, i] = Rs[:, j] @ q; Ts[:, i] = Ts[:, j] + np.einsum('nij,nj->ni', Rs[:, j], t)
        out[c] = Rs, Ts
    return out
def body(kind):
    # The rig with its new clips, on the skin the game has.
    m = importlib.import_module(kind); bones, meshes = read(f'{GAME}/{m.NAME}.fbx'); os.makedirs(whole.WORK, exist_ok=True); p = f'{whole.WORK}/{kind}.pkl'; q = meshes[f'{m.NAME}_LOD0']; new = types.SimpleNamespace(v=q['v'], w=q['w'])
    if not os.path.exists(p): pickle.dump(new, open(p, 'wb'))
    R, m = whole.body(kind, m, new, say=True); return R, m, bones, meshes
def refit(kind):
    import ship, flow, shutil
    R, m, bones, meshes = body(kind); path = f'{GAME}/{m.NAME}.fbx'; assert list(bones)[:len(R.names)] == R.names; size = fbx.write(path + '~', bones, meshes, {k: c[:3] for k, c in R.clips.items()}, material=m.NAME + '_Skin'); b2, m2 = read(path + '~'); assert all(np.abs(meshes[k][q] - m2[k][q]).max() < 1e-6 for k in meshes for q in ('v', 'n', 'uv', 'w', 'f')); os.replace(path + '~', path)
    book = json.load(open(os.path.join(ship.HOME, 'moves.json')))[m.NAME]; assert set(book['loops']) == {k for k, c in R.clips.items() if c[3]}, 'other loops'; ship.restate(m.NAME, m.STRIKES, R); print(m.NAME, len(R.clips), 'clips', f'{size / 1e6:.1f} MB', flush=True); flow.make(m.NAME)
def same(kind):
    R, m, bones, meshes = body(kind); old = clips(f'{GAME}/{m.NAME}.fbx'); t = f'{whole.WORK}/{kind}.fbx'; fbx.write(t, bones, meshes, {k: c[:3] for k, c in R.clips.items()}, material=m.NAME + '_Skin'); new = clips(t); print(m.NAME, 'the same file' if open(t, 'rb').read() == open(f'{GAME}/{m.NAME}.fbx', 'rb').read() else 'another file', '| clips only in one:', set(old) ^ set(new) or 'none'); far = {}
    for c in old:
        if c in new: far[c] = max((float(np.abs(np.interp(old[c][k][0], *new[c][k]) - old[c][k][1]).max()) if k in new[c] else 999. for k in old[c]), default=0.)
    print('  furthest (degrees or cm):', sorted(((round(v, 3), k) for k, v in far.items()), reverse=True)[:6])
if __name__ == '__main__':
    a = sys.argv[1:]; do = same if a[0] == 'same' else refit; [do(k) for k in (a[1:] if a[0] == 'same' else a)]
