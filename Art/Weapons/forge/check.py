"""python3 check.py [Name…] : opens every written model again (with this kit's reader) and holds it against the weapon it replaces, taken from git.
Length, butt, thickness of the handle where the fists close, side of the edge, triangle counts, broken faces, normals, UV range and overlap, texture and prefab links."""
import sys, os, re, json, pickle, numpy as np, cv2
import held, export, fbx, smith, make
OLD = pickle.load(open('/tmp/old.pkl', 'rb')); G = held.guids(); make.every(); S = held.seats(); BASE = {'IronDirk': 'IronDagger'}


def handle(v, f, y):
    """Half-thickness of the thing round the fist's own line at height y: along x, and across."""
    import trimesh; m = trimesh.Trimesh(v, f, process=False); sec = m.section((0, 1, 0), (0, y, 0))
    if sec is None: return None
    p = sec.vertices; p = p[np.hypot(p[:, 0], p[:, 2]) < .075]; return (np.ptp(p[:, 0]) / 2, np.ptp(p[:, 2]) / 2) if len(p) else None


def one(n):
    r = dict(name=n, bad=[]); p = f'{export.ART}{n}/{n}.fbx'; ms, _ = fbx.meshes(p); s = S.get(n); v, f = held.load(n); inv = held.euler(*s['turn']).T if s else np.eye(3); a = (v - s['core']) @ inv if s else v; o = OLD[BASE.get(n, n)]; b = o[0]
    names = [m['name'] for m in ms]
    if names != [n, n + '_LOD1']: r['bad'].append(f'mesh names {names}')
    r['tris'] = [len(m['f']) for m in ms]; r['new'] = [a.min(0).round(3).tolist(), a.max(0).round(3).tolist()]; r['old'] = [b.min(0).round(3).tolist(), b.max(0).round(3).tolist()]; r['d'] = (np.r_[a.min(0) - b.min(0), a.max(0) - b.max(0)] * 1000).round().astype(int).tolist()
    L0, L1 = np.ptp(b[:, 1]), np.ptp(a[:, 1]); r['len'] = [round(L0, 3), round(L1, 3)]
    if s:
        for side in ('right', 'left'):
            if s[side]: h = [handle(q, g, .0) for q, g in ((a, f), (b, o[1]))]; r['grip'] = [round(s[side], 4)] + [None if x is None else [round(x[0], 4), round(x[1], 4)] for x in h]; break
    for m in ms:
        q, g = m['v'], m['f']; e = np.cross(q[g[:, 1]] - q[g[:, 0]], q[g[:, 2]] - q[g[:, 0]]); A = np.linalg.norm(e, axis=1) / 2; z = int((A < 1e-12).sum()); nn = m['n']; nl = np.linalg.norm(nn, axis=2); fn = e / np.maximum(2 * A[:, None], 1e-20); d = (fn * nn.mean(1)).sum(1); w = A / A.sum()
        r.setdefault('zero', []).append(z); r.setdefault('against', []).append(round(float(w[d < 0].sum()) * 100, 2)); u = m['t']
        if not np.isfinite(q).all() or abs(nl - 1).max() > .02: r['bad'].append('normals')
        if u.min() < -1e-4 or u.max() > 1.0001: r['bad'].append('uv outside')
        if m is ms[0]:      # overlap: paint every triangle's texels, count those hit more than once
            N = 1024; c = np.zeros((N, N), np.uint16); one_ = np.zeros((N, N), np.uint8); t = np.zeros((N, N), np.uint16)
            for tri in (u * N * 16).round().astype(np.int32): x0, y0 = tri.min(0) >> 4; x1, y1 = (tri.max(0) >> 4) + 1; sub = np.zeros((max(1, y1 - y0 + 1), max(1, x1 - x0 + 1)), np.uint8); cv2.fillConvexPoly(sub, tri - np.array([x0, y0]) * 16, 1, shift=4); k = cv2.erode(sub, np.ones((3, 3), np.uint8), borderValue=0); t[y0:y0 + sub.shape[0], x0:x0 + sub.shape[1]] += k[:max(0, N - y0), :max(0, N - x0)]
            r['overlap'] = round(float((t > 1).sum()) / max(1, (t > 0).sum()) * 100, 2)
    pf = open(held.RES + held.PREFABS[n] + '.prefab').read(); fid, mid = export.id_of(p + '.meta'), export.id_of(f'{export.ART}{n}/{n}.mat.meta')
    for k in (n, n + '_LOD1'):
        if f'fileID: {held.fileid(k)}, guid: {fid}' not in pf: r['bad'].append('prefab lacks ' + k)
    if mid not in pf: r['bad'].append('prefab lacks its material')
    mat = open(f'{export.ART}{n}/{n}.mat').read()
    for t in re.findall(r'm_Texture: \{fileID: 2800000, guid: (\w+)', mat):
        if t not in G: r['bad'].append('texture lost ' + t)
        elif not os.path.exists(G[t]): r['bad'].append('texture file gone ' + G[t])
    return r


if __name__ == '__main__':
    out = [one(n) for n in (sys.argv[1:] or held.PREFABS)]
    for r in out: print(f"{r['name']:17s} {str(r['tris']):15s} len {r['len'][0]:.3f}>{r['len'][1]:.3f} d {r['d']} grip {r.get('grip')} zero {r['zero']} against {r['against']} overlap {r['overlap']} {r['bad'] or ''}")
    os.makedirs('/tmp/forge/check', exist_ok=True); [json.dump(r, open(f"/tmp/forge/check/{r['name']}.json", 'w')) for r in out]
