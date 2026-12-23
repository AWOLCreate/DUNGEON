"""python3 bodyfist.py : the third-person body's own closed right fist, bent by the game's own Hand_Fist (DungeonHands.bytes), bare and in every glove it can wear.
Frame: the hand bone's as Unity has it (+y to the knuckles, +x out of the back of the hand, -z to the thumb), metres. Writes arms/fist.npz: what is worn on the
fist is laid over it. Everything in there is divided by BIG, the body's hand being that much larger than the first-person one, so one set of drawings does for both."""
import sys, io, struct, os, numpy as np
import fbx, fparm, held
BIG = 1.35; A = held.ROOT + '/Assets/'; BODY = A + 'CharacterValidation/DungeonMotion.fbx'; STARTER = A + 'Resources/Starter/StarterArmour.fbx'; SPECIAL = A + 'Resources/Loadout/SpecialArmour.fbx'
GLOVES = [(STARTER, g) for g in ('ApprenticeArms', 'TravelerArms', 'LeatherArms', 'PaddedArms', 'ChainmailArms', 'IronPlateArms')] + [(SPECIAL, g) for g in ('HollowHunterHands', 'HollowdeepHands', 'SovereignHands', 'TidewardenHands')]
F = np.diag([-1., 1, 1, 1])


def bank(path):
    """The game's baked poses (DungeonGait.cs, Bank) -> bone names, clip: turns by frame and bone."""
    b = io.BytesIO(open(path, 'rb').read()); I = lambda: struct.unpack('<i', b.read(4))[0]
    def S():
        n = s = 0
        while True:
            c = b.read(1)[0]; n |= (c & 127) << s; s += 7
            if c < 128: return b.read(n).decode()
    I(); N, C = I(), I(); names = [S() for _ in range(N)]; out = {}
    for _ in range(C): n, f = S(), I(); b.read(8); out[n] = np.frombuffer(b.read((f + 1) * (12 + 16 * N)), '<f4').reshape(f + 1, -1)[:, 3:].reshape(f + 1, N, 4).astype(float)
    return names, out


def turn(q): x, y, z, w = q / np.linalg.norm(q); return np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)], [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)], [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]])


def mesh(path, name=None):
    """A skinned piece: points (Unity's axes, the file's units), triangles, weights by bone, and the bones at rest."""
    O, C = fparm.parts(fparm.tree(path)); nm = {k.props[0]: k.props[1].split('\0')[0] for k in O.kids if k.name == 'Model'}; up = {}
    for c in C: up.setdefault(c[1], []).append(c[2])
    geo = next(k for k in O.kids if k.name == 'Geometry' and k.get('Vertices') and (name is None or any(nm.get(u) == name for u in up.get(k.props[0], ())))); V = np.array(geo.get('Vertices').props[0], float).reshape(-1, 3); T, f = [], []
    for i in geo.get('PolygonVertexIndex').props[0]:
        f.append(i if i >= 0 else ~i)
        if i < 0: T += [(f[0], f[k], f[k + 1]) for k in range(1, len(f) - 1)]; f = []
    W, L = {}, {}
    for k in O.kids:
        if k.name == 'Deformer' and k.props[2] == 'Cluster' and any(geo.props[0] in up.get(s, ()) for s in up.get(k.props[0], ())):
            b = next(nm[c[1]] for c in C if c[2] == k.props[0] and c[1] in nm); w = np.zeros(len(V)); w[np.array(k.get('Indexes').props[0]) if k.get('Indexes') else []] = k.get('Weights').props[0] if k.get('Weights') else []; W[b] = w
            M = np.array(k.get('TransformLink').props[0], float).reshape(4, 4).T
            if 'at' not in L: L['at'] = M @ np.array(k.get('Transform').props[0], float).reshape(4, 4).T
            M = F @ M @ F; M[:3, :3] /= np.linalg.norm(M[:3, 0]); L[b] = M
    return np.c_[V, np.ones(len(V))] @ (F @ L.pop('at')).T, np.array(T), W, L


# how far each knuckle moves in a full fist (metres in the hand's frame, thumb to little), so that the little finger lies in the row
DRAWN = np.array([(0, 0, 0), (0, 0, 0), (0, 0, 0), (0, 0, 0), (-.002, -.016, -.010)])


def fist(path=BODY, name=None, clip='Hand_Fist', back=-.16, drawn=None):
    """The right hand, closed. -> points in the hand's frame (metres), triangles."""
    names, C = bank(A + 'Resources/DungeonHands.bytes'); q = C[clip][0]; X, T, W, L = mesh(path, name); K = mesh(BODY)[3] if 'RightHand' not in L else L; P = {'RightHand': K['RightHand']}; out = np.zeros((len(X), 3)); mine = np.zeros(len(X)); total = sum(W.values())
    for i, f in enumerate(fparm.FINGERS):
        for j in (1, 2, 3): b, p = f'Right{f}{j}', f'Right{f}{j - 1}' if j > 1 else 'RightHand'; M = np.linalg.inv(K[p]) @ K[b]; M[:3, :3] = turn(q[names.index(b)]); M[:3, 3] += (DRAWN if drawn is None else np.asarray(drawn))[i] * 200 * (j == 1); P[b] = P[p] @ M
    for b, w in W.items():
        out += (w / np.maximum(total, 1e-9))[:, None] * (X @ (P[b] @ np.linalg.inv(K[b])).T if b in P else X)[:, :3]; mine += w * (b in P or b == 'RightLowerArm')
    O = (np.c_[out, np.ones(len(out))] @ np.linalg.inv(K['RightHand']).T)[:, :3] * .005; keep = (mine > .5) & (O[:, 1] > back); r = -np.ones(len(O), int); r[keep] = np.arange(keep.sum()); T = T[keep[T].all(1)]; return O[keep], r[T]      # .005: half size (the importer's globalScale), centimetres


if __name__ == '__main__':
    from arms import fists; R, G = [], []
    for p, g in [(BODY, None)] + GLOVES:
        v, f = fist(p, g); v = v / BIG; fists._c.clear(); fists.HAND = (v, f); fists._hand(); R.append(fists._c['r'][1]); G.append(fists._c['f'][2]); print(g or 'bare', len(v), v.min(0).round(3), v.max(0).round(3))
        if g is None: bare = v, f
    # how far the gloves stand off the bare fist: round it by height and angle, and over its front (the apprentice's loose sleeve hangs over anything, so it does not count)
    E = np.maximum(np.max(R[2:], axis=0) - R[0], 0); N = np.clip(np.max(G[2:], axis=0) - G[0], 0, .02) * (G[0] > .062); np.savez_compressed(os.path.dirname(os.path.abspath(__file__)) + '/arms/fist.npz', v=bare[0].astype(np.float32), f=bare[1].astype(np.int32), Y=fists._c['r'][0], E=E.astype(np.float32), N=N.astype(np.float32))
