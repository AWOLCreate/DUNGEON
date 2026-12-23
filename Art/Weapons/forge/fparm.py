"""The first-person arms and what is worn on them, read from the project's own files: points, weights, bones, and the hand bent as the game bends it
(FirstPersonArms.Fist). Frame: the hand bone's (+y to the knuckles, +x out of the back of the hand, -z to the thumb), metres, right hand."""
import os, numpy as np, fbx, held
FP = held.ROOT + '/Assets/Resources/FirstPerson/'
# FirstPersonArms.Fist: thumb, index, middle, ring, little; three joints each
FIST = (24, 38, 42, 82, 98, 58, 84, 100, 60, 86, 100, 60, 88, 98, 58); JOINTS = ('Proximal', 'Intermediate', 'Distal'); FINGERS = ('Thumb', 'Index', 'Middle', 'Ring', 'Little')
# a full fist draws its knuckles together, the little one back into the row (Art/FirstPerson/forge/rig.py, `close`): metres, thumb to little
DRAWN = np.array([(0, 0, 0), (0, 0, .008), (0, 0, 0), (0, 0, -.009), (-.002, -.007, -.022)])
FLIP = np.diag([-1., 1, 1, 1]); TURN = np.array([[0, 1., 0, 0], [0, 0, 1, 0], [1, 0, 0, 0], [0, 0, 0, 1]])      # hand bone's own axes to the frame above


def tree(path): t = fbx.read(path); t = t[0] if isinstance(t, tuple) else t; return t if isinstance(t, list) else t.kids
def parts(top): return next(k for k in top if k.name == 'Objects'), [k.props for k in next(k for k in top if k.name == 'Connections').kids]


class Skinned:
    def __init__(s, path):
        s.top = tree(path); O, C = parts(s.top); s.O = O; g = s.geo = next(k for k in O.kids if k.name == 'Geometry'); s.V = np.array(g.get('Vertices').props[0], float).reshape(-1, 3); T, f = [], []
        for i in g.get('PolygonVertexIndex').props[0]:
            f.append(i if i >= 0 else ~i)
            if i < 0: T += [(f[0], f[k], f[k + 1]) for k in range(1, len(f) - 1)]; f = []
        s.T = np.array(T); nm = {k.props[0]: k.props[1].split('\0')[0] for k in O.kids if k.name == 'Model'}; own = {c[2]: nm[c[1]] for c in C if c[1] in nm}; s.names, W, s.link, s.cluster = [], [], {}, {}
        for k in O.kids:
            if k.name == 'Deformer' and k.props[2] == 'Cluster':
                b = own[k.props[0]]; w = np.zeros(len(s.V)); s.cluster[b] = k
                if k.get('Indexes'): w[np.array(k.get('Indexes').props[0])] = k.get('Weights').props[0]
                s.names.append(b); W.append(w); s.link[b] = np.array(k.get('TransformLink').props[0], float).reshape(4, 4).T; tr = np.array(k.get('Transform').props[0], float).reshape(4, 4).T
                if b == 'RightHand': s.world = s.link[b] @ tr
        s.W = np.array(W); s.W /= np.maximum(s.W.sum(0, keepdims=True), 1e-9); s.to = TURN @ FLIP @ np.linalg.inv(s.link['RightHand']) @ s.world; s.X = (np.c_[s.V, np.ones(len(s.V))] @ s.to.T)
        s.frame = {b: TURN @ FLIP @ np.linalg.inv(s.link['RightHand']) @ L @ FLIP for b, L in s.link.items()}

    def bend(s, shape=FIST, close=None):
        """Each bone's move, from rest to the shape, in the frame of the hand."""
        B = {b: np.eye(4) for b in s.names}; close = float(tuple(shape) == FIST) if close is None else close
        for i, g in enumerate(FINGERS):
            acc = np.eye(4); acc[:3, 3] = close * DRAWN[i]
            for j, q in enumerate(JOINTS): b = 'Right' + g + q; F = s.frame[b]; acc = acc @ about(F[:3, 3], F[:3, 0], shape[i * 3 + j]); B[b] = acc
        return B

    def posed(s, B): return sum(w[:, None] * (s.X @ B[b].T) for b, w in zip(s.names, s.W) if w.any())[:, :3]
    def right(s): return sum(w for b, w in zip(s.names, s.W) if b.startswith('Right')) > .5


def about(c, a, deg):
    a = np.asarray(a, float); a = a / np.linalg.norm(a); t = np.radians(deg); K = np.array([[0, -a[2], a[1]], [a[2], 0, -a[0]], [-a[1], a[0], 0]]); R = np.eye(3) + np.sin(t) * K + (1 - np.cos(t)) * K @ K; m = np.eye(4); m[:3, :3] = R; m[:3, 3] = c - R @ c; return m


ARMS = os.environ.get('FP_ARMS', FP)      # where the arms and gloves to fit are, if not in the project yet


def hand(path=ARMS + 'Arms.fbx', shape=FIST, back=-.16):
    """The right hand in a shape: points, triangles, and each point's weights by bone."""
    s = Skinned(path); P = s.posed(s.bend(shape)); keep = s.right() & (s.X[:, 1] > back); r = -np.ones(len(P), int); r[keep] = np.arange(keep.sum()); T = s.T[keep[s.T].all(1)]; return s, P[keep], r[T], s.W[:, keep]
