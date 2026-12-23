"""The arms' skeleton as the game has it, and the way the game bends it (FirstPersonArms.Lay, in Python), so that what is made can be looked at
in the poses it will be seen in. Right arm, millimetres, wrist at zero: +z fingers, +y back of the hand, -x thumb."""
import os, sys
import numpy as np
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.abspath(HERE + '/../../..'); GAME = ROOT + '/Assets/Resources/FirstPerson/'
sys.path[:0] = [p for p in (HERE, os.path.dirname(HERE)) if p not in sys.path]
import fbx
SX, WZ = 180., 540.
DIG = ['Thumb', 'Index', 'Middle', 'Ring', 'Little']; P3 = ['Proximal', 'Intermediate', 'Distal']
nrm = lambda v: np.asarray(v, float) / np.maximum(np.linalg.norm(v, axis=-1, keepdims=True), 1e-12)
def to_mm(v): v = np.asarray(v, float) * 1000; return np.stack([-v[..., 0] - SX, v[..., 1], v[..., 2] - WZ], -1)
def to_file(P, side=1): P = np.asarray(P, float); return np.stack([-(P[..., 0] + SX) * side, P[..., 1], P[..., 2] + WZ], -1) / 1000
def turn(axis, deg):
    a = nrm(axis); t = np.radians(deg); K = np.array([[0, -a[2], a[1]], [a[2], 0, -a[0]], [-a[1], a[0], 0]]); return np.eye(3) + np.sin(t) * K + (1 - np.cos(t)) * K @ K
def half(A, B, k=.5):
    from scipy.spatial.transform import Rotation as R, Slerp
    return Slerp([0, 1], R.from_matrix([A, B]))(k).as_matrix()

class Rig:
    def __init__(s, path=GAME + 'Arms.fbx'):
        d = fbx.load(path); s.names = [b[5:] for b in d['bind'] if b.startswith('Right')]; s.at = {b[5:]: to_mm(m[:3, 3]) for b, m in d['bind'].items() if b.startswith('Right')}; s.par = {b[5:]: (d['par'][b][5:] if d['par'].get(b, 'Rig') != 'Rig' else None) for b in d['bind'] if b.startswith('Right')}
        if 'ThumbTip' not in s.at: pass
        a = s.at; I, M, R, L = [a[d_ + 'Proximal'] for d_ in DIG[1:]]; kn = (I + M + R + L) / 4; s.fingers = nrm(kn - a['Hand']); th = I - L; s.thumb = nrm(th - s.fingers * (th @ s.fingers)); s.back = np.cross(s.thumb, s.fingers); s.back *= np.sign(s.back[1]); s.knuckles = kn; s.axis = {}; s.dir = {}
        for i, d_ in enumerate(DIG):
            for j, p in enumerate(P3):
                f = a[d_ + p]; t = a[d_ + (P3 + ['Tip'])[j + 1]]; al = nrm(t - f); into = -s.back if i else nrm(-s.back * .85 - s.thumb * .5) if j == 0 else nrm(-s.thumb * .8 - s.back * .55 + s.fingers * .1); s.axis[d_ + p] = nrm(np.cross(al, into)); s.dir[d_ + p] = al
        # one arm of the file, by the corner
    def pose(s, shape=None, wrist=(0, 0, 0), elbow=0, spread=0, cup=0, close=0):
        """shape: 15 bends as in FirstPersonArms (thumb first), or None. wrist: (bend to the palm, sideways, roll), degrees. -> bone: (R, t), x -> R x + t"""
        G = {}; sh = np.zeros(15) if shape is None else np.asarray(shape, float)[:15]; about = lambda R, c, p: (R, p - R @ c)
        E = turn((-.82, -.57, 0), elbow); e = s.at['LowerArm']; G['UpperArm'] = (np.eye(3), np.zeros(3)); G['LowerArm'] = about(E, e, e); G['ElbowHelp'] = about(half(np.eye(3), E), e, e); rl = turn((0, 0, 1), wrist[2] * .6); tw = E @ rl; ft = s.at['ForearmTwist']; G['ForearmTwist'] = about(tw, ft, E @ (ft - e) + e)
        w = s.at['Hand']; wp = E @ (w - e) + e; H = E @ turn((0, 0, 1), wrist[2]) @ turn((0, 1, 0), wrist[1]) @ turn((1, 0, 0), wrist[0]); G['Hand'] = about(H, w, wp); G['WristHelp'] = about(half(tw, H), w, wp); cupv = -s.back * 8.5 - s.fingers * 4 + s.thumb * 2
        for i, d_ in enumerate(DIG):
            r = H; p = wp + H @ (s.at[d_ + 'Proximal'] + (cupv * cup if i == 4 else 0) - w)
            p = p + H @ (close * ((0, 8, 0, -9, -22)[i] * -s.thumb - (2 * s.back + 7 * s.fingers if i == 4 else 0)))         # a fist draws its knuckles together; the little one, which rests furthest forward, also goes back into the row
            if i == 0 and spread: r = r @ turn(s.back, -spread)
            for j, q in enumerate(P3):
                r = r @ turn(s.axis[d_ + q], sh[i * 3 + j]); G[d_ + q] = about(r, s.at[d_ + q], p)
                if j < 2: p = p + r @ (s.at[d_ + P3[j + 1]] - s.at[d_ + q])
            G[d_ + 'Tip'] = G[d_ + 'Distal']
        return G
    def bend(s, V, W, G, N=None):
        o = np.zeros_like(V); m = np.zeros_like(V)
        for i, b in enumerate(s.names):
            w = W[:, i]; k = w > 0
            if k.any():
                R, t = G[b]; o[k] += w[k, None] * (V[k] @ R.T + t)
                if N is not None: m[k] += w[k, None] * (N[k] @ R.T)
        return (o, nrm(m)) if N is not None else o

FIST = [24, 38, 42, 82, 98, 58, 84, 100, 60, 86, 100, 60, 88, 98, 58]
GRIP = [18, 30, 34, 62, 80, 44, 64, 80, 44, 66, 78, 44, 66, 74, 44]
LOOSE = [6, 10, 12, 22, 26, 14, 28, 32, 18, 33, 36, 20, 37, 38, 22]
POINT = [26, 34, 36, 2, 6, 4, 78, 96, 56, 84, 98, 58, 86, 98, 58]

def arm_of(path, rig):
    """The right half of a finished file, one vertex a corner-kind: v, n (mm), uv, f, material, W in the rig's order"""
    d = fbx.load(path); nv = len(d['v']); corner = np.concatenate(d['f']); V = to_mm(d['v']); right = d['v'][:, 0] < 0
    tri = []; mi = []; at = 0
    for f, m in zip(d['f'], d['m']):
        if right[f[0]]:
            for a in range(1, len(f) - 1): tri.append((at, at + a, at + a + 1)); mi.append(m)
        at += len(f)
    W = np.zeros((nv, len(rig.names)), np.float32)
    for b, (i, w) in d['W'].items():
        if b.startswith('Right') and b[5:] in rig.names: W[i, rig.names.index(b[5:])] = w
    tri = np.array(tri); key = np.concatenate([corner[:, None], np.round(d['uv'] * 65536).astype(int), np.round(d['n'] * 400).astype(int)], 1); u, ix, inv = np.unique(key[tri.ravel()], axis=0, return_index=True, return_inverse=True); src = tri.ravel()[ix]; c = corner[src]; N = d['n'][src] * [-1, 1, 1]
    return dict(v=V[c], n=nrm(N), t=d['uv'][src], f=inv.reshape(-1, 3), m=np.array(mi), W=W[c], mats=d['mats'], own=c)
