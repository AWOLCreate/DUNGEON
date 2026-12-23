"""Reads every written file back and holds it against the one it replaces: same skeleton, sound weights, sound mesh, same finger thickness."""
from make import *
def check(rel, new=None):
    a, b = fbx.load(ORIG + rel + '.fbx'), fbx.load(GAME + rel + '.fbx'); bad = []; say = lambda ok, s: None if ok else bad.append(s)
    say(set(a['bind']) == set(b['bind']) and all(np.abs(a['bind'][k] - b['bind'][k]).max() < 1e-9 for k in a['bind']), 'bind poses'); say(a['par'] == {k: v for k, v in b['par'].items()} or {k: v for k, v in a['par'].items() if 'Rig' not in v} == {k: v for k, v in b['par'].items() if 'Rig' not in v}, 'parents'); say(set(b['mats']) <= set(a['mats']), 'slots'); say(a['scale'] == b['scale'] and a['ver'] == b['ver'], 'scale')
    n = len(b['v']); W = np.zeros((n, len(b['W']))); [W[:, i].__setitem__(q[0], q[1]) for i, q in enumerate(b['W'].values())]; say(np.abs(W.sum(1) - 1).max() < 1e-5, 'weights sum'); say((W > 0).sum(1).max() <= 4, 'more than four bones'); say(np.isfinite(b['v']).all() and np.isfinite(b['n']).all() and np.isfinite(b['uv']).all(), 'numbers'); say(b['uv'].min() >= 0 and b['uv'].max() <= 1, 'uv range'); f = np.array(b['f']); g = np.cross(b['v'][f[:, 1]] - b['v'][f[:, 0]], b['v'][f[:, 2]] - b['v'][f[:, 0]]); say((np.linalg.norm(g, axis=1) > 1e-12).all(), 'empty triangles'); nn = b['n'].reshape(-1, 3, 3).sum(1); turned = ((g * nn).sum(1) < 0).mean(); say(turned < .003, 'turned faces %.4f' % turned); say(abs(np.linalg.norm(b['n'], axis=1) - 1).max() < 1e-3, 'normal length'); L_ = b['v'][:, 0] > 0; say(L_.sum() * 2 == n and np.abs(np.sort(np.abs(b['v'][L_, 0])) - np.sort(np.abs(b['v'][~L_, 0]))).max() < 1e-9, 'mirror')
    print('%-26s %s  tris %6d (was %6d)  verts %6d' % (rel, 'ok ' if not bad else 'BAD ' + ', '.join(bad), len(b['f']), sum(len(q) - 2 for q in a['f']), n)); return not bad
if __name__ == '__main__':
    keep_originals(); ok = all([check(n) for n in ['Arms'] + ['Gear/' + p for p in PIECES]]); O, N_ = arm_of(ORIG + 'Arms.fbx', R), arm_of(GAME + 'Arms.fbx', R)
    for d in DIG:
        J = H.dig[d]['L']; o = []
        for V in (O, N_):
            q = Rays(V['v'], V['f']); r = []
            for t in ((J[1]) / 2 if d != 'Thumb' else 30, (J[1] + J[2]) / 2, (J[2] + J[3]) / 2): c, x, u, v = H.frame(d, t); r.append(np.mean([q.go([c], [u * np.cos(k) + v * np.sin(k)], 60)[0] for k in np.radians([0, 90, 180, 270] if t > J[1] else [0, 180])]))
            tip = R.at[d + 'Tip'] - R.at[d + 'Distal']; r.append(((V['v'][np.linalg.norm(V['v'] - R.at[d + 'Tip'], axis=1) < 14] - R.at[d + 'Distal']) @ nrm(tip)).max()); o.append(r)
        print('%-7s radius at the three bones, and reach of the tip, mm: was %s  now %s' % (d, np.round(o[0], 1), np.round(o[1], 1)))
    sys.exit(not ok)
