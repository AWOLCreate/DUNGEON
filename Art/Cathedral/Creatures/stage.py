# Statue and creature on one stage, for looking at them together before the game has seen either: the statue's figures as they were exported, the creature
# in any frame of its clips with what hangs from it swinging, shards on their way, a floor, lamps.   (needs saint/build.py export <folder> and see.py's body)
import sys, os, json, pickle, time
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
import numpy as np, cv2, see
from maker import *
import bake, hangs
lin = lambda im: (lambda c: np.where(c <= .04045, c / 12.92, ((c + .055) / 1.055) ** 2.4).astype(np.float32))(im[..., ::-1].astype(np.float32) / 255)


class Statue:
    def __init__(s, folder, size=2048):
        z = np.load(folder + '/saint_pieces.npz'); s.m = {}; s.note = json.load(open(folder + '/Saint.json')); rd = lambda n, k: cv2.resize(cv2.imread(f'{folder}/{n}'), (k, k), interpolation=cv2.INTER_AREA)
        for i, (n, sh) in enumerate(json.loads(str(z['about']))): s.m[n] = (*(z[f'{k}{i}'] for k in ('v', 'f', 'n', 't', 'ft')), sh)
        s.sheet = {}
        for sh, k in (('Saint_Stone', size), ('Saint_Head', min(size, 2048))): m = cv2.imread(f'{folder}/{sh}_Mask.png', -1); m = cv2.resize(m, (k // 2, k // 2), interpolation=cv2.INTER_AREA).astype(np.float32) / 255; N = rd(sh + '_Normal.jpg', k)[..., ::-1].astype(np.float32) / 127.5 - 1; s.sheet[sh] = dict(col=lin(rd(sh + '_Color.jpg', k)), rough=1 - m[..., 3], metal=m[..., 2], ts=N, glow=lin(rd(sh + '_Glow.jpg', k // 2)))
        s.soil = {}; s.folder = folder; s.size = size; s.tan = {}
    def part(s, name, soil=None, heat=0., R=None, at=(0, 0, 0), about=None):
        # A piece of it as a thing for the studio; turned about a place, then moved.
        v, f, n, t, ft, sh = s.m[name]; S = s.sheet[sh]; col = S['col']
        if soil:
            if soil not in s.soil: s.soil[soil] = np.clip(col * lin(cv2.resize(cv2.imread(f'{s.folder}/Saint_{soil}_Soil.jpg'), (col.shape[1],) * 2)) * 2, 0, 1)
            col = s.soil[soil]
        if name not in s.tan: from scene import tangents; s.tan[name] = tangents(Mesh(v, f, t, ft), t)
        tn = s.tan[name]; v = v.astype(float)
        if R is not None: c = np.zeros(3) if about is None else np.asarray(about, float); v = (v - c) @ np.asarray(R).T + c; n = n @ np.asarray(R).T; tn = tn @ np.asarray(R).T
        c = lambda a: np.asarray(a, np.float32); return (c(v + np.asarray(at, float)), f, c(n), t, ft, Skin(col, S['rough'], S['metal'], S['ts'], S['glow'] * (heat if sh == 'Saint_Stone' else max(heat, .0) + .0) + (S['glow'] * 1. if sh == 'Saint_Head' and name in ('FaceHowl',) else 0), tan=c(tn), cull=not name.startswith(('Crown', 'Face'))))
    def figure(s, pose, face=None, heat=0., at=(0, 0, 0), yaw=0., head=None):
        # The whole of it, in a pose, the head set on; yaw: turned round where it stands. head: a turn of its own for the head, about its joint (degrees: down, over, round).
        q = s.note['poses'][pose]; Y = _turn((0, 0, 1), yaw); M = np.array(((-1, 0, 0), (0, 0, 1), (0, -1, 0)), float); G = M.T @ _mat(q['turn']) @ M; j = M.T @ np.array(q['at']); j0 = M.T @ np.array(s.note['joint']); H = _turn((0, 0, 1), head[2]) @ _turn((1, 0, 0), head[0]) @ _turn((0, 1, 0), head[1]) @ G if head else G; soil = 'StanceHold' if pose == 'StanceBreach' else pose; out = [s.part(pose, soil, heat, Y, at)]
        for n in ('Face' + (face or q['face']), 'Crown'): v = s.part(n, None, heat, Y @ H, (0, 0, 0)); out.append((np.asarray(v[0] + Y @ (j - H @ j0) + np.asarray(at, float), np.float32), *v[1:]))
        if (face or q['face']) == 'Howl': e = M.T @ np.array(s.note['eye']); v = s.part('Eye', None, 1.2, Y @ H, (0, 0, 0)); v[5].glow = s.sheet['Saint_Head']['glow'] * 3; out.append((np.asarray(v[0] + Y @ (H @ (e - j0) + j) + np.asarray(at, float), np.float32), *v[1:]))
        return out
def _turn(a, deg): a = np.asarray(a, float); c, s = np.cos(np.radians(deg)), np.sin(np.radians(deg)); K = np.array(((0, -a[2], a[1]), (a[2], 0, -a[0]), (-a[1], a[0], 0))); return np.eye(3) + s * K + (1 - c) * K @ K
def _mat(q): x, y, z, w = q; return np.array(((1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)), (2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)), (2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y))))


class Creature_:
    # It in its clips, moved about the stage, with its hair and cloth.
    def __init__(s, folder='immured', body=None): s.b, s.C = see.body(folder) if body is None else (see.load('see_build', os.path.join(HERE, folder, 'build.py')), pickle.load(open(body, 'rb'))); s.A = see.load('see_acts', os.path.join(HERE, folder, 'acts.py')); s.clips = s.A.anatomy.clips; s.loops = s.A.anatomy.loops; s.g = [g * s.b.SCALE for g in s.b.GUARDS]; s.hang = None
    def pose(s, clip, sec, at=(0, 0, 0), yaw=0., mix=None):
        # mix: (another clip, its time, share) to come from.
        def one(c, x):
            tr = s.clips[c][1]; N = len(tr) - 1; f = x * 30; f = f % N if s.loops.get(c) else min(max(f, 0), N); i = int(f); j = min(i + 1, N); u = f - i; a, b = tr[i], tr[j]; return {k: a.turn[k].slerp(b.turn[k], u) for k in a.turn}, {k: a.at[k].lerp(b.at[k], u) for k in a.at}
        T, P = one(clip, sec)
        if mix and mix[2] > 0: T2, P2 = one(mix[0], mix[1]); T = {k: T[k].slerp(T2[k], mix[2]) for k in T}; P = {k: P[k].lerp(P2[k], mix[2]) for k in P}
        Y = _turn((0, 0, 1), yaw); a = np.asarray(at, float); return Posed({k: Y @ np.array(T[k].to_matrix()) for k in T}, {k: Y @ np.array(P[k]) + a for k in P})
    def step(s, P, dt, fresh=False):
        if s.hang is None or fresh: s.hang = hangs.Hangs(s.C.B, s.g, floor=0.)
        return s.hang.step(P, dt)
    def look(s, P, only=None, pulse=None):
        # only: these sheets of it. pulse(distance 0..1) -> how hot the lava is there now.
        L = s.C.look(P)
        for sh, p in zip(s.C.all, L):
            if pulse is not None and sh == 'Flesh' and 'data' in s.C.R[sh]: D = s.C.R[sh]['data']; p[5].glow = _lava(D, pulse)
        return [p for sh, p in zip(s.C.all, L) if only is None or sh in only]
def _lava(D, pulse): from flesh_of_it import molten; h = D[..., 0] * pulse(D[..., 1]); return (molten(h.ravel()).reshape(*h.shape, 3) * 1.6 + D[..., 2:3] * pulse(D[..., 1])[..., None] * np.array((.55, .07, .015), np.float32)).astype(np.float32)


def floor(size=9., tile=1.1, seed=3):
    # Worn flags with sea in the joints.
    n = 1024; y, x = np.mgrid[0:n, 0:n].astype(np.float32) / n * 4 * tile; P = np.stack([x.ravel(), y.ravel(), 0 * x.ravel()], 1).astype(np.float32); a, b, c = (fbm(P + 5 * i, s_, 5, .58).reshape(n, n) for i, s_ in enumerate((1.3, 7., 45.))); u, v = x / tile + .5 * (np.floor(y / tile) % 2), y / tile; e = np.minimum(np.minimum(u % 1, 1 - u % 1), np.minimum(v % 1, 1 - v % 1)) * tile; j = np.clip((e + .012 * b) / .022, 0, 1); k = rnd(np.floor(u).ravel() % 4, np.floor(v).ravel()).reshape(n, n); col = ramp(np.clip(.35 + .4 * k + .3 * a + .2 * b, 0, 1).ravel(), (0., '14181a'), (.5, '2b3132'), (1., '474b47')).reshape(n, n, 3); col = col * (.25 + .75 * j)[..., None]; H = .006 * j + .003 * b + .0012 * c; gx, gy = cv2.Sobel(H, cv2.CV_32F, 1, 0, ksize=3) / 8, cv2.Sobel(H, cv2.CV_32F, 0, 1, ksize=3) / 8; d = 4 * tile / n; N = np.dstack([-gx / d, -gy / d, np.ones_like(H)]); N /= np.linalg.norm(N, axis=2, keepdims=True); wet = np.clip(.5 - 1.6 * a, 0, 1); rough = np.clip(.72 - .5 * wet + .1 * c, .12, .95)
    m = int(np.ceil(2 * size / (4 * tile))); V, F, T, FT = [], [], [], []; g = 6
    for i in range(m * g + 1):
        for q in range(m * g + 1): V.append(((i / g - m / 2) * 4 * tile, (q / g - m / 2) * 4 * tile, 0))
    for i in range(m * g):
        for q in range(m * g): r = m * g + 1; F.append((i * r + q, (i + 1) * r + q, (i + 1) * r + q + 1, i * r + q + 1)); b_ = len(T); u0, v0 = (i % g) / g, (q % g) / g; T += [(u0, 1 - v0), (u0 + 1 / g, 1 - v0), (u0 + 1 / g, 1 - v0 - 1 / g), (u0, 1 - v0 - 1 / g)]; FT.append((b_, b_ + 1, b_ + 2, b_ + 3))
    V = np.array(V, np.float32); return (V, np.array(F), np.tile(np.array((0, 0, 1.), np.float32), (len(V), 1)), np.array(T, np.float32), np.array(FT), Skin(col.astype(np.float32), rough.astype(np.float32), None, N.astype(np.float32), None, tan=np.tile(np.array((1., 0, 0), np.float32), (len(V), 1))))
