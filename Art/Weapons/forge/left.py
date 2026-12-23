"""python3 left.py : the left hand's gauntlet, cestus and claws, for a fighter who wears one on each fist. The left hand's bones are the right hand's mirrored across x
(bodyfist.py), so each is the finished right one turned over, as a model and a prefab of its own (<Name>LeftModel) that sits on the left hand as the right one sits on the right.
They share the right one's pictures and material. Run after ship.py."""
import re, numpy as np, fbx, held, export
if __name__ == '__main__':
    for n in ('Gauntlet', 'Cestus', 'Claws'):
        d, k = f'{export.ART}{n}', np.array((-1., 1, 1)); ms, _ = fbx.meshes(f'{d}/{n}.fbx'); out = []
        for m, tail in zip(ms, ('', '_LOD1')):
            v, c, t, f = m['v'][m['f']].reshape(-1, 3), m['n'].reshape(-1, 3), m['t'].reshape(-1, 2), np.arange(m['f'].size).reshape(-1, 3); out.append((f'{n}_Left{tail}', dict(v=v * k, n=c * k, t=t, f=f[:, ::-1])))
        fbx.write(f'{d}/{n}_Left.fbx', out); fid = export.guid(n, 'left fbx'); open(f'{d}/{n}_Left.fbx.meta', 'w', newline='\n').write(re.sub(r'guid: \w+', 'guid: ' + fid, open(f'{d}/{n}.fbx.meta').read(), count=1))
        p = held.RES + held.PREFABS[n]; t = open(p + '.prefab').read(); old = export.id_of(f'{d}/{n}.fbx.meta')
        for tail in ('_LOD1', ''): a = str(held.fileid(n + tail)); assert a in t; t = t.replace(a, str(held.fileid(f'{n}_Left{tail}')))
        t = t.replace(old, fid).replace(f'm_Name: {n}Model', f'm_Name: {n}LeftModel'); t = re.sub(r'(m_LocalReferencePoint: \{x: )(\S+),', lambda q: f'{q[1]}{-float(q[2]):.7g},', t); q = p[:-len('Model')] + 'LeftModel.prefab'
        open(q, 'w', newline='\n').write(t); open(q + '.meta', 'w', newline='\n').write(re.sub(r'guid: \w+', 'guid: ' + export.guid(n, 'left prefab'), open(p + '.prefab.meta').read(), count=1)); print(n, [len(m['f']) for _, m in out], q[len(held.ROOT) + 1:])
