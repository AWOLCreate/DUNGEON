"""Before and after, both read from finished game files: python3 review.py old_dir out_dir Name ...; or: python3 review.py eye|fists out.jpg Name ..."""
from make import *
from rig import GRIP as G_GRIP
TINT = dict(Wear_Tunic=(.3647, .4353, .5412), Trim_Tunic=(.7882, .6431, .3529), Wear_Doublet=(.42, .25, .17), Trim_Doublet=(.36, .16, .12)); SKIN = (.50, .27, .165)
def scene(root, name, kind, pose=None, close=0, wrist=(0, 0, 0), elbow=0):
    a = arm_of(root + 'Gear/%s.fbx' % name, R) if name else None; b = arm_of(root + 'Arms.fbx', R); Q = R.pose(pose, close=close, wrist=wrist, elbow=elbow); ms = []
    def put(d, f, bs, sink=0): v, n = R.bend(d['v'] - d['n'] * sink, d['W'], Q, d['n']); ms.append(L.mesh(v, n, d['t'], f, bs))
    hid = False
    if a:
        hid = (a['W'][:, ix_l] > .5).any(); maps = None
        for i, m in enumerate(a['mats']):
            f = a['f'][a['m'] == i]
            if not len(f): continue
            if kind != 'gray' and maps is None: maps = {k: cv2.imread(root + 'Gear/Maps/%s_%s.png' % (name, k), -1) for k in ('Color', 'Normal', 'Mask')}; maps = {k: cv2.resize(x[..., [2, 1, 0, 3]] if x.shape[-1] == 4 else x[..., ::-1], (2048, 2048)).astype(np.float32) / 255 for k, x in maps.items()}
            put(a, f, L.clay() if kind == 'gray' else L.painted(maps, TINT.get(m + '_' + name[7:], (1, 1, 1))))
    f = b['f']
    if hid:          # as FirstPersonWorn.Cover does it: drawn in under the glove, and not drawn where the glove hides it wholly
        q = np.array([n in ('Hand', 'WristHelp') or n[:4] in ('Thum', 'Inde', 'Midd', 'Ring', 'Litt') for n in R.names]); d = q & (np.array(R.names) != 'WristHelp'); b = dict(b, v=b['v'] - b['n'] * 3.2 * b['W'][:, q].sum(1, keepdims=True)); u = b['W'][:, d].sum(1) > .97; f = f[~u[f].all(1)]
    put(b, f, L.clay((.24, .235, .23) if kind == 'gray' else SKIN, .5))
    return ms
SHOTS = (('hand', None, 0), ('arm', None, 0))
def eye(out, names):
    """by torchlight, about where the player's eyes are, closed on a shaft"""
    ims = []
    for n in names:
        s = scene(GAME, n, 'full', G_GRIP); G_ = R.pose(G_GRIP); c = np.mean([R.bend(R.at[d + q][None], np.eye(len(R.names))[[R.names.index(d + q)]], G_)[0] for d in ('Index', 'Middle', 'Ring') for q in ('Proximal', 'Distal')], 0); s.append(L.rod(c + [-230, 0, -8], c + [230, 0, -8], 12., (.09, .05, .03), .6)); ims.append(L.label(L.shoot(s, (0, 0, -20), None, (0, 1, 0), eye=(-170, 260, -430), fov=38, res=(560, 460), light='torch', spp=40, expose=1.5), n or 'Bare arm'))
    L.sheet(ims, 4, out)
def fists(out, names):
    ims = []
    for n in names: at, d, up, size = VIEWS['fist']; ims.append(L.label(L.shoot(scene(GAME, n, 'full', G_FIST, 1), at, d, up, size, res=(560, 460), spp=20), n or 'Bare arm'))
    L.sheet(ims, 4, out)
def piece(old, out, name):
    ims = []
    for kind in ('gray', 'full'):
        for root, w in ((old, 'before'), (GAME, 'after')):
            for v, p, c in (SHOTS if name else (('hand', None, 0), ('fist', G_FIST, 1))): at, d, up, size = VIEWS[v]; ims.append(L.shoot(scene(root, name, kind, p, c), at, d, up, size, res=(480, 560), spp=16)); L.label(ims[-1], w)
    n = name or 'Arms'; im = np.concatenate([np.concatenate(ims[:4], 1), np.concatenate(ims[4:], 1)], 0); cv2.imwrite(out + '/%s.jpg' % n, im, [cv2.IMWRITE_JPEG_QUALITY, 90])
if __name__ == '__main__':
    if sys.argv[1] in ('eye', 'fists'): (eye if sys.argv[1] == 'eye' else fists)(sys.argv[2], ['' if n == 'Arms' else n for n in sys.argv[3:]]); sys.exit()
    for n in sys.argv[3:]: piece(sys.argv[1], sys.argv[2], '' if n == 'Arms' else n)
