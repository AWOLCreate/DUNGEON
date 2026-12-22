# The bones of a Vigil Saint, and nothing on them. What is seen of it is the marble (build.py: one carved figure for every way it stands); this is what the
# game feels for when a blade comes near: where its head, breast, arms and skirt are while it stands so. One still clip for every figure, and no other:
# nobody has ever seen it move.
#   python3 acts.py <out.npz>     the skeleton with a grain of marble on it, for:   python3 toengine.py saint <out.npz> VigilSaint.fbx
import sys, os, json
OWN = os.path.dirname(os.path.abspath(__file__)); sys.path[:0] = [os.path.join(OWN, '..'), OWN]
import numpy as np
import figure
from robed_acts import *
import robed_acts, anatomy
man = figure.model(); _B, _ = figure.stand(man)
bones_ = {k: (np.asarray(a, float) * figure.SCALE, np.asarray(t, float) * figure.SCALE, u) for k, (a, t, u) in _B.items()}
# The finger that has to lie on the lips was put there by trying (figure.stand): the same way here.
def lips(K, B0):
    p = K['StanceHush']; at = np.array((0, -.150, 1.585)) * figure.SCALE
    for _ in range(5): b = figure.Posed_(p, B0); tip = b.R['IndexR3'] @ (B0['IndexR3'][1] - B0['IndexR3'][0]) + b.p['IndexR3']; to = b.R['Head'] @ (at + np.array((0, -.020, .012)) * figure.SCALE - B0['Head'][0]) + b.p['Head']; p['handR']['at'] = tuple(np.array(p['handR']['at']) + to - tip)
    return K
robed_acts.STAFF_AXIS.clear(); B = robed_acts.body(bones_, 1.75 * figure.SCALE); K = lips(figure.poses(), bones_); name = 'VigilSaint'
for k, p in K.items(): clip(k, .2, p, p, loop=True)
clip('SaintSmite', beats('SaintSmite')[0], K['StanceSmite'], K['StanceSmite'])
if __name__ == '__main__':
    h = bones_['Hips'][0]; v = np.array(((0, 0, 0), (.01, 0, 0), (0, .01, 0), (0, 0, .01)), np.float32) + h; f = np.array(((0, 2, 1, 1), (0, 1, 3, 3), (1, 2, 3, 3), (2, 0, 3, 3))); n = v - v.mean(0); names = list(bones_); w = np.zeros((4, 4), np.float32); w[:, 0] = 1; i = np.zeros((4, 4), np.int16); i[:, 0] = names.index('Hips')
    np.savez_compressed(sys.argv[1], v0=v.astype(np.float32), n0=(n / np.linalg.norm(n, axis=1, keepdims=True)).astype(np.float32), f0=f.astype(np.int32), t0=np.zeros((4, 2), np.float32) + .5, ft0=f.astype(np.int32), wi0=i, wv0=w, about=json.dumps(dict(meshes=[dict(name='Grain', sheet='Stone')], bones=[(k, a.tolist(), t.tolist(), u) for k, (a, t, u) in bones_.items()], names=names)))
    print(len(names), 'bones', len(anatomy.clips), 'ways to stand', {k: tuple(round(float(q), 2) for q in tr[0].at['Head']) for k, (s, tr) in anatomy.clips.items()})
