"""python3 fp.py [look|ship|gloves] Gauntlet Cestus Claws : the fist weapons as the player sees them on their own arms. The same makers as the worn ones (arms/fists.py), laid
over the first-person fist with room for a glove under them, then hung on the arm's bones: each part is put back from the fist to the rest pose by the bones it goes with."""
import sys, os, copy, re, numpy as np, cv2
from make import *
import fparm, export, trimesh
from arms import fists
D = np.pi / 180; GEAR = fparm.FP + 'Gear/'
SOFT = ('glove', 'winding', 'rag', 'lining'); LIMB = ('ForearmTwist', 'WristHelp', 'Hand', 'ThumbProximal', 'ThumbIntermediate')


def gloves(base=fparm.ARMS + 'Gear/'):
    """python3 fp.py gloves [folder of the glove files] : how far the outermost glove stands off the bare arm, all round the fist, kept in gloves.npz."""
    def r(p): s, P, T, W = fparm.hand(p); fists._c.clear(); fists.HAND = (P, T); fists._hand(); return fists._c['r']
    Y, b = r(os.path.dirname(base.rstrip('/')) + '/Arms.fbx'); E = np.max([r(f'{base}{g}.fbx')[1] - b for g in ('IronPlateArms', 'PaddedArms', 'LeatherArms', 'ChainmailArms', 'ApprenticeArms', 'HollowdeepHands', 'HollowHunterHands', 'SovereignHands')], axis=0); np.savez_compressed(HERE + '/gloves.npz', Y=Y, E=E.astype(np.float32))


def room(name, q=None):
    """How far off the skin the inside of a fist weapon lies, over the heights and angles of fists._hand: every glove goes under it, but for the flared cuffs of plate ones, which hang over a winding."""
    from scipy.ndimage import gaussian_filter, maximum_filter; body = q is not None; q = q if body else np.load(HERE + '/gloves.npz'); Y, E = q['Y'][:, None], q['E']; top = np.clip((Y - .045) / .015, 0, 1); E = np.maximum(E, top * maximum_filter(E, (9, 11), mode=('nearest', 'wrap'))); r = gaussian_filter(maximum_filter(E, (4, 5), mode=('nearest', 'wrap')), (1.5, 2), mode=('nearest', 'wrap')) + .0009
    a = np.abs((np.arange(96) / 96 * 2 * np.pi + np.pi) % (2 * np.pi) - np.pi)[None]; palm = np.clip((a - 80 * D) / (30 * D), 0, 1) * np.clip((Y - .005) / .015, 0, 1)      # the heel of the hand and the root of the thumb swell most in a glove
    most = np.interp(Y, [-.10, -.04, -.012, .01, .055, .080, .10], ([.0165, .0205, .0185, .0125, .0105, .0105, .0105] if body else [.0165, .0150, .0120, .0105, .0105, .0105, .0105]) if name == 'Gauntlet' else [.0085, .0100, .0118, .0098, .0100, .0175, .0175]) + (.0060 if name == 'Claws' else .0035) * palm; r = np.clip(r + .0022 * palm + (.0030 * top if name == 'Cestus' else .0026 * palm if name == 'Claws' else 0), .0024, most)
    if body: r = r + .0048 * np.clip((a - 95 * D) / (35 * D), 0, 1) * np.exp(-((Y - .050) / .018) ** 2)      # the tip of its thumb lies over the palm
    # a winding draws in where it ends on the arm, so a plate glove's cuff comes out over it in one clean line
    return r if name == 'Gauntlet' else r * np.interp(Y, *(([-.10, -.034, -.006], [.10, .16, 1.]) if body else ([-.10, -.040, -.018], [.12, .16, 1.]) if name == 'Claws' else ([-.10, -.046, -.026], [.30, .34, 1.])))


def fit(name):
    """The hand that arms/fists.py measures: the first-person fist, with that room added."""
    s, P, T, W = fparm.hand(); fists._c.clear(); fists.HAND = (P, T); fists._hand(); Y, R = fists._c['r']; fists._c['r'] = (Y, R + room(name)); X, Z, F = fists._c['f']; fists._c['f'] = (X, Z, F + .0042); return s, P, T, W


def hang(name, w, s, P, W):
    """Weights: hard parts whole to one place on the arm, soft ones as the skin beneath them. -> bones, weight of every point of the finest level."""
    m = w.lod[0]; v = m['v']; B = ['Right' + b for b in LIMB + tuple(f + 'Proximal' for f in fparm.FINGERS[1:])]; ix = [s.names.index(b) for b in B]; skin = W[ix].T; ok = skin[:, :5].sum(1) > .6; K = skin[ok]; K = K / K.sum(1, keepdims=True); tree = trimesh.caching.ndimage if 0 else __import__('scipy.spatial', fromlist=['cKDTree']).cKDTree(P[ok]); plain = K[:, 3:5].sum(1) < .02
    # along the arm: how forearm, wrist and hand share the skin at each height
    yy = P[ok][plain][:, 1]; q = K[plain][:, :3]; q = q / q.sum(1, keepdims=True); h = np.linspace(-.10, .08, 37); tab = np.array([q[np.argsort(np.abs(yy - c))[:60]].mean(0) for c in h]); along = lambda y: np.stack([np.interp(y, h, tab[:, k]) for k in range(3)], -1)
    out = np.zeros((len(v), len(B))); own = np.zeros(len(v), int); own[m['f'].ravel()] = np.repeat(m['own'], 3); kn = fists.KN
    for i, p in enumerate(w.parts):
        at = np.flatnonzero(own == i)
        if not len(at): continue
        c = p.P.reshape(-1, 3).mean(0); hold = np.zeros(len(B)); n = p.name; front = c[1] > .094
        if n in SOFT:
            d, j = tree.query(v[at], k=12); g = 1 / (d + .003) ** 2; o = (K[j] * g[..., None]).sum(1) / g.sum(1, keepdims=True); o[:, 5:] = 0; out[at] = o / o.sum(1, keepdims=True); continue
        if name == 'Gauntlet':
            if n == 'finger' or (n == 'rivet' and front and c[0] < .024): hold[5 + int(np.argmin([abs(c[2] - k[0] * .96) for k in kn]))] = 1
            elif c[1] < .0105: hold[0] = 1          # the cuff and all on it go with the forearm
            else: hold[:3] = along(c[1])
        elif name == 'Cestus' and (n in ('bolster', 'bar', 'seat', 'stud') or c[1] > .088): hold[6] = 1
        elif name == 'Cestus' and n == 'thong':
            t = np.clip((v[at][:, 1] - .060) / .034, 0, 1)[:, None]; o = np.zeros((len(at), len(B))); o[:, :3] = along(v[at][:, 1]); o *= 1 - t; o[:, 6] += t[:, 0]; out[at] = o; continue
        elif name == 'Claws' and c[1] > .015: hold[2] = 1
        else: hold[:3] = along(c[1])
        out[at] = hold
    return B, out / out.sum(1, keepdims=True)


def rest(s, B, W, v, n):
    """From the fist back to the bones' own rest pose."""
    M = s.bend(); A = np.einsum('ij,jkl->ikl', W, np.array([M[b] for b in B])); I = np.linalg.inv(A); p = np.einsum('ikl,il->ik', I, np.c_[v, np.ones(len(v))])[:, :3]; q = np.einsum('ikl,il->ik', np.linalg.inv(A[:, :3, :3]), n); return p, q / np.maximum(np.linalg.norm(q, axis=1, keepdims=True), 1e-9)


def pose(s, B, W, p, n, shape): M = s.bend(shape); A = np.einsum('ij,jkl->ikl', W, np.array([M[b] for b in B])); q = np.einsum('ikl,il->ik', A[:, :3, :3], n); return np.einsum('ikl,il->ik', A, np.c_[p, np.ones(len(p))])[:, :3], q / np.maximum(np.linalg.norm(q, axis=1, keepdims=True), 1e-9)


def build(name, size=2048, rays=40): s, P, T, W = fit(name); w = forge(name, size, rays); B, K = hang(name, w, s, P, W); p, n = rest(s, B, K, w.lod[0]['v'], w.lod[0]['n']); return dict(w=w, s=s, B=B, K=K, v=p, n=n)
SPELL = (-12, 8, 14, 8, 24, 16, 24, 34, 20, 38, 42, 24, 46, 46, 28)


def solid(P, T):
    n = np.zeros_like(P); a = np.cross(P[T[:, 1]] - P[T[:, 0]], P[T[:, 2]] - P[T[:, 0]]); [np.add.at(n, T[:, k], a) for k in range(3)]; n /= np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-12); vol = (P[T[:, 0]] * np.cross(P[T[:, 1]], P[T[:, 2]])).sum(); T, n = (T, n) if vol > 0 else (T[:, ::-1], -n); return dict(v=P * (-1, 1, 1), n=n * (-1, 1, 1), t=np.zeros((len(P), 2)), f=T[:, ::-1])


def pictures(name, g, H=460, spp=22):
    """On the bare fist, on a leather and an iron glove, and in the open hand of a spell, seen about as the player sees it."""
    import look; w, s = g['w'], g['s']; sk = look.skin(w.maps); out = []
    def on(path, shape, dirs, mat):
        _, P, T, _ = fparm.hand(path, shape); v, n = pose(s, g['B'], g['K'], g['v'], g['n'], shape); f = w.lod[0]['f']; box = np.minimum(v.min(0), P[P[:, 1] > -.10].min(0)), np.maximum(v.max(0), P[P[:, 1] > -.10].max(0)); lo, hi = np.array([-box[1][0], box[0][1], box[0][2]]), np.array([-box[0][0], box[1][1], box[1][2]]); arm = look.mesh(solid(P, T), look.CLAY, flipx=False); me = look.mesh(dict(v=v, n=n, t=w.lod[0]['t'], f=f), sk if mat else look.CLAY); return [look.view([me, arm], (lo, hi), d, res=(H, H), spp=spp * 2) for d in dirs]
    A = ((-1, -.35, .10), (-.5, -.9, -.45), (.5, .15, -1), (1, .1, .2)); bare, GV = fparm.ARMS + 'Arms.fbx', fparm.ARMS + 'Gear/'; out.append(np.hstack(on(bare, fparm.FIST, A, 1))); out.append(np.hstack(on(bare, fparm.FIST, A[:2], 0) + on(bare, SPELL, A[:2], 1))); out.append(np.hstack(on(GV + 'LeatherArms.fbx', fparm.FIST, A[:2], 1) + on(GV + 'IronPlateArms.fbx', fparm.FIST, A[:2], 1))); return np.vstack(out)


def hung(old, B, K, v, n, uv, f, side):
    """The old file with the new shape in it: its skeleton, names and ids stay. side: 'Right', 'Left' (mirrored) or both."""
    s = fparm.Skinned(old); back = np.linalg.inv(s.to); p = v @ back[:3, :3].T + back[:3, 3]; m = n @ s.to[:3, :3]; m = m / np.linalg.norm(m, axis=1, keepdims=True)
    out = (p[f[:, 0]] * np.cross(p[f[:, 1]], p[f[:, 2]])).sum() > 0; f = f if out else f[:, ::-1]; V, N, U, T, W = [], [], [], [], []
    for k, (h, x) in enumerate((('Right', 1), ('Left', -1))):
        if side in (h, 'Both'): w = np.zeros((len(v), len(s.names))); w[:, [s.names.index(b.replace('Right', h)) for b in B]] = K; T.append((f if x > 0 else f[:, ::-1]) + len(v) * len(V)); V.append(p * (x, 1, 1)); N.append(m * (x, 1, 1)); U.append(uv); W.append(w)
    V, N, U, T, W = (np.concatenate(q) for q in (V, N, U, T, W)); W[W < .004] = 0; W /= W.sum(1, keepdims=True)
    q, vi = np.unique(np.c_[np.round(V, 7), np.round(W, 4)], axis=0, return_inverse=True); vi = vi.reshape(-1); w = q[:, 3:] / q[:, 3:].sum(1, keepdims=True); pi_ = vi[T].astype('<i4'); pi_[:, 2] = ~pi_[:, 2]; nn, ni = np.unique(np.round(N, 5), axis=0, return_inverse=True); uu, ui = np.unique(np.round(U, 6), axis=0, return_inverse=True); g = s.geo; g.kids = [k for k in g.kids if k.name not in ('Edges', 'LayerElementBinormal', 'LayerElementTangent')]; flat = lambda a: a.astype('<f8').ravel(); ix = lambda i: i.reshape(-1)[T].astype('<i4').ravel()
    g.get('Vertices').props = [flat(q[:, :3])]; g.get('PolygonVertexIndex').props = [pi_.ravel()]; e = g.get('LayerElementNormal'); e.get('Normals').props = [flat(nn)]; e.get('NormalsIndex').props = [ix(ni)]; e = g.get('LayerElementUV'); e.get('UV').props = [flat(uu)]; e.get('UVIndex').props = [ix(ui)]; e = g.get('LayerElementMaterial'); e.get('MappingInformationType').props = ['AllSame']; e.get('Materials').props = [np.zeros(1, '<i4')]; e = g.get('Layer'); e.kids = [k for k in e.kids if k.name != 'LayerElement' or k.get('Type').props[0] not in ('LayerElementBinormal', 'LayerElementTangent')]
    for j, b in enumerate(s.names):
        c = s.cluster[b]; c.kids = [k for k in c.kids if k.name not in ('Indexes', 'Weights')]; i = np.flatnonzero(w[:, j]); at = [k.name for k in c.kids].index('Transform'); c.kids[at:at] = [fbx.Node('Indexes', [i.astype('<i4')]), fbx.Node('Weights', [w[i, j].astype('<f8')])] if len(i) else []
    # one material is enough now that the glow is a picture of its own
    mats = [k for k in s.O.kids if k.name == 'Material' and k.props[1].startswith('Ember')]; ids = [k.props[0] for k in mats]; s.O.kids = [k for k in s.O.kids if k not in mats]; con = next(k for k in s.top if k.name == 'Connections'); con.kids = [k for k in con.kids if k.props[1] not in ids and k.props[2] not in ids]
    for k in next(k for k in s.top if k.name == 'Definitions').kids:
        if k.name == 'ObjectType' and k.props[0] == 'Material': k.get('Count').props = [1]
    fbx.dump(old, s.top)


def ship(name, g):
    """Into the project, over the three files, the pictures and the material that are there."""
    w = g['w']; m = w.lod[0]; M = w.maps; to = f'{GEAR}Maps/Fist_{name}'; png = [cv2.IMWRITE_PNG_COMPRESSION, 9]
    for side, tail in (('Right', '_Right'), ('Left', '_Left'), ('Both', '')): hung(f'{GEAR}Fist_{name}{tail}.fbx', g['B'], g['K'], g['v'], g['n'], m['t'], m['f'], side)
    e = export.eight; cv2.imwrite(to + '_Color.png', e(export.srgb(M['col']))[..., ::-1], png); cv2.imwrite(to + '_Normal.png', e(M['ts'] * .5 + .5)[..., ::-1], png); half = lambda x: cv2.resize(x, None, fx=.5, fy=.5, interpolation=cv2.INTER_AREA); q = lambda x: np.clip(np.round(e(half(x)) / 4.) * 4, 0, 255).astype(np.uint8); cv2.imwrite(to + '_Mask.png', np.dstack([q(M['rough'] * 0), q(M['ao']), q(M['metal']), q(1 - M['rough'])]), png)
    if M['glow'].max() > .02:
        G = M['glow']; top = float(np.percentile(G.max(2)[G.max(2) > .02], 99)); cv2.imwrite(to + '_Glow.png', e(export.srgb(half(G) / top))[..., ::-1], png); gid = export.guid('Fist_' + name, 'fp glow'); open(to + '_Glow.png.meta', 'w', newline='\n').write(re.sub(r'guid: \w+', 'guid: ' + gid, open(to + '_Color.png.meta').read(), count=1)); t = open(to + '.mat').read(); t = re.sub(r'(- _EmissionMap:\n\s+m_Texture: )\{[^}]*\}', r'\g<1>{fileID: 2800000, guid: ' + gid + ', type: 3}', t); t = re.sub(r'- _EmissionColor: .*', f'- _EmissionColor: {{r: {top:.3f}, g: {top:.3f}, b: {top:.3f}, a: 1}}', t); t = t if '- _EMISSION' in t else t.replace('  - _METALLICSPECGLOSSMAP', '  - _EMISSION\n  - _METALLICSPECGLOSSMAP'); open(to + '.mat', 'w', newline='\n').write(re.sub(r'm_LightmapFlags: \d', 'm_LightmapFlags: 2', t))
    for tail in ('_Right', '_Left', ''): p = f'{GEAR}Fist_{name}{tail}.fbx.meta'; t = open(p).read(); open(p, 'w', newline='\n').write(re.sub(r'  - first:\n      type: UnityEngine:Material\n.*\n      name: Ember\n    second: .*\n', '', t))
    print('   shipped first-person', name, len(m['f']), 'triangles')


if __name__ == '__main__':
    every()
    if sys.argv[1] == 'look':
        for n in sys.argv[2:]: cv2.imwrite(f'/tmp/forge/fp_{n}.png', pictures(n, build(n, 1024, 24)))
    if sys.argv[1] == 'gloves': gloves(*sys.argv[2:])
    if sys.argv[1] == 'ship':
        for n in sys.argv[2:]: ship(n, build(n))
