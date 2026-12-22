"""Hand-set poses, including the two in the drawing. Body axes: +x the character's left, -y ahead, z up."""
import numpy as np, pose
from pose import rot, B, REST, ORDER
def unit(v): v = np.asarray(v, float); return v / np.linalg.norm(v)
def mini(a, b):
    a, b = unit(a), unit(b); c = a @ b; v = np.cross(a, b)
    if c > .999999: return np.eye(3)
    K = np.array([[0, -v[2], v[1]], [v[2], 0, -v[0]], [-v[1], v[0], 0]]); return np.eye(3) + K + K @ K / (1 + c)
_bk = None
def bank():
    global _bk
    if _bk is None: _bk = pose.Banks()
    return _bk
def solve(turn={}, aim={}, hand={}, fingers={}, off=(0, 0, 0)):
    """turn: bone -> world rotation; aim: bone -> (direction, twist degrees); hand: side -> (finger direction, palm normal);
    fingers: side -> a hand shape name from the game's bank, or a dict bone -> local rotation matrix."""
    G = {}
    for n in ORDER:
        p = B[n]['parent']; Pm = G.get(p); L = np.linalg.inv(REST[p]) @ REST[n]
        g = (REST['Root'] @ L if Pm is None else Pm @ L).copy()
        if n == 'Hips': g[:3, 3] += off
        if n in turn: g[:3, :3] = turn[n] @ g[:3, :3]
        if n in aim:
            d, tw = aim[n]; cur = g[:3, 1]; R = mini(cur, d); g[:3, :3] = rot(unit(d), tw) @ R @ g[:3, :3]
        side = 'Left' if n.startswith('Left') else 'Right'
        if n in ('LeftHand', 'RightHand') and side in hand:
            fd, pn = hand[side]; fd = unit(fd); pn = np.asarray(pn, float); pn = unit(pn - fd * (pn @ fd))
            # rest frame of the hand: fingers along the bone, palm toward the body's middle
            s = 1 if side == 'Left' else -1; f0 = unit(REST[n][:3, 1]); p0 = np.array([-s, 0, 0.]); p0 = unit(p0 - f0 * (p0 @ f0))
            A = np.stack([f0, p0, np.cross(f0, p0)], 1); Bm = np.stack([fd, pn, np.cross(fd, pn)], 1); g[:3, :3] = Bm @ A.T @ REST[n][:3, :3]
        for sd, shape in fingers.items():
            if n.startswith(sd) and any(n[len(sd):].startswith(d) for d in ('Index', 'Middle', 'Ring', 'Little', 'Thumb')):
                if isinstance(shape, str): l = bank().local(shape, 0)[0][n]
                else: l = shape(n)
                g[:3, :3] = Pm[:3, :3] @ l
        G[n] = g
    return G
def blend_hand(a, b, k):
    A = bank().local(a, 0)[0]; Bb = bank().local(b, 0)[0]
    from scipy.spatial.transform import Rotation as Rn, Slerp
    return lambda n: Slerp([0, 1], Rn.from_matrix([A[n], Bb[n]]))([k]).as_matrix()[0]
X, Y, Z = (1, 0, 0), (0, 1, 0), (0, 0, 1)
def legs():
    # the character's right foot turned out, the left one facing the viewer
    return {'RightUpperLeg': ((-.10, -.10, -1), -30), 'RightLowerLeg': ((-.06, .10, -1), -4), 'LeftUpperLeg': ((.10, -.06, -1), 4), 'LeftLowerLeg': ((.03, .06, -1), 0)}
def footflat(t):
    return {'RightFoot': ((-.62, -.70, -.33), 0), 'LeftFoot': ((.10, -1, -.40), 0), 'RightToes': ((-.62, -.72, -.04), 0), 'LeftToes': ((.10, -1, -.05), 0)}
def head(yaw=-14, tilt=7, nod=4):
    H = rot(Z, yaw) @ rot(X, nod); T = rot(Y, -tilt)
    return {'Neck': rot(Z, yaw * .4) @ rot(Y, -tilt * .35), 'Head': rot(Z, yaw * .6) @ rot(Y, -tilt * .65) @ rot(X, nod)}
def shrug():
    t = {'Hips': rot(Z, -10), 'Spine': rot(Y, 1.5), 'Chest': rot(X, -2), 'LeftShoulder': rot(Y, -9), 'RightShoulder': rot(Y, 9)}; t.update(head())
    a = {'LeftUpperArm': ((.66, -.22, -.72), 0), 'LeftLowerArm': ((.42, -.52, .74), 0), 'RightUpperArm': ((-.80, -.20, -.56), 0), 'RightLowerArm': ((-.52, -.44, .73), 0)}
    a.update(legs()); a.update(footflat(0))
    h = {'Left': ((.34, -.12, .93), (.10, -.86, .50)), 'Right': ((-.62, -.10, .78), (.10, -.86, .50))}
    return solve(t, a, h, {'Left': blend_hand('Hand_OpenX', 'Hand_RestX', .55), 'Right': blend_hand('Hand_OpenX', 'Hand_RestX', .55)}, (0, 0, -.012))
def stand():
    t = {'Hips': rot(Z, -10), 'Spine': rot(Y, 1.5), 'Chest': rot(X, -1)}; t.update(head())
    a = {'LeftUpperArm': ((.36, .02, -.93), 0), 'LeftLowerArm': ((.12, -.22, -.97), 0), 'RightUpperArm': ((-.40, .06, -.92), 0), 'RightLowerArm': ((-.10, -.30, -.95), 0)}
    a.update(legs()); a.update(footflat(0))
    h = {'Left': ((.02, -.14, -.99), (-.86, .30, 0)), 'Right': ((-.06, -.22, -.97), (.90, .10, 0))}
    return solve(t, a, h, {'Left': 'Hand_RestX', 'Right': 'Hand_GripX'}, (0, 0, -.012))
def apose(): return pose.world_pose({})
POSES = {'shrug': shrug, 'stand': stand, 'apose': apose}
