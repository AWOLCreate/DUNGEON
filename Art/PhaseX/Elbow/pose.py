"""Plays the game's own baked poses on the bind skeleton (linear blend skinning, as Unity does)."""
import numpy as np, shape as S
from readbank import Bank
import os
RES = os.environ.get('BANKS') or os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../../Assets/Resources/')
B = S.BONES; DEF = [n for n, b in B.items() if b['deform']]
ORDER = []
def _walk(n):
    ORDER.append(n)
    for m, b in B.items():
        if b['parent'] == n and b['deform']: _walk(m)
_walk('Hips')
def q2m(q):
    x, y, z, w = q; return np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)], [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)], [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]])
REST = {n: np.array(b['mat'], float) for n, b in B.items()}
class Banks:
    def __init__(s):
        s.clip = {}
        for f in ['DungeonGait', 'DungeonCombat', 'DungeonRush', 'DungeonContext', 'DungeonEvasion', 'DungeonClash', 'DungeonFinish', 'DungeonHands', 'DungeonGrips']:
            b = Bank(RES + f + '.bytes'); s.names = b.names
            for k, c in b.clips.items(): s.clip[k] = c
    def local(s, clip, t):
        """Local 3x3 rotations and the pelvis offset, in Blender's axes, at fraction t."""
        c = s.clip[clip]; f = int(round(t * c['frames'])); f = max(0, min(c['frames'], f))
        R = {}
        for i, n in enumerate(s.names):
            x, y, z, w = c['rot'][f, i]; R[n] = q2m((x, -y, -z, w))
        o = c['centers'][f]; return R, np.array([-o[0] * 2, -o[2] * 2, o[1] * 2])
def globals_(R, off):
    G = {}
    root = REST['Root'].copy()
    for n in ORDER:
        p = B[n]['parent']; Pm = G.get(p, root); L = np.linalg.inv(REST[p]) @ REST[n]
        l = np.eye(4); l[:3, 3] = L[:3, 3]; l[:3, :3] = R.get(n, L[:3, :3]) if n in R else L[:3, :3]
        G[n] = Pm @ l
        if n == 'Hips': G[n][:3, 3] += off
    return G
def restlocal():
    return {n: (np.linalg.inv(REST[B[n]['parent']]) @ REST[n])[:3, :3] for n in ORDER}
def matrices(G, names): return np.stack([G[n] @ np.linalg.inv(REST[n]) for n in names])
def skin(P, W, Mx):
    H = np.c_[P, np.ones(len(P))]; T = np.einsum('vb,bij->vij', W, Mx); return np.einsum('vij,vj->vi', T, H)[:, :3]
def rot(axis, deg):
    a = np.asarray(axis, float); a /= np.linalg.norm(a); t = np.radians(deg); K = np.array([[0, -a[2], a[1]], [a[2], 0, -a[0]], [-a[1], a[0], 0]]); return np.eye(3) + np.sin(t) * K + (1 - np.cos(t)) * K @ K
def world_pose(turn, off=(0, 0, 0)):
    """turn: bone -> 3x3 rotation in body axes applied about the bone's head on top of its parent's motion."""
    G = {}
    for n in ORDER:
        p = B[n]['parent']; Pm = G.get(p); L = np.linalg.inv(REST[p]) @ REST[n]
        g = (REST['Root'] @ L if Pm is None else Pm @ L)
        if n == 'Hips': g = g.copy(); g[:3, 3] += off
        if n in turn: g = g.copy(); g[:3, :3] = turn[n] @ g[:3, :3]
        G[n] = g
    return G
