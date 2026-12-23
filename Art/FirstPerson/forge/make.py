"""python3 make.py --export Arms IronPlateArms ...: builds, paints and writes over the game's files. Without --export only pictures are made, in /tmp: plain gray, or with --paint textured."""
import sys, time; from bake import *; import gear as G, look as L
PIECES = dict(IronPlateArms='iron_plate', LeatherArms='leather_arms', TravelerArms='traveler', PaddedArms='padded', ApprenticeArms='apprentice', ChainmailArms='chainmail', HollowHunterHands='hunter', HollowdeepHands='hollowdeep', SovereignHands='sovereign', Outfit_Tunic='tunic', Outfit_Shirt='shirt', Outfit_Doublet='doublet', Outfit_Wraps='wraps')
def built(name, S=2048): g = getattr(G, PIECES[name])(); B = pack(join(g['parts']), S); B.mats = g['mats']; B.g = g; return B
def meshes(B, pose=None, close=0, skin=True, kind='clay', wrist=(0, 0, 0), elbow=0, tint=(1, 1, 1)):
    Q = R.pose(pose, close=close, wrist=wrist, elbow=elbow); v, n = R.bend(B.V, B.W, Q, B.N); ms = [L.mesh(v, n, B.uv, B.F, L.clay() if kind == 'clay' else L.painted(B.maps, tint, kind == 'relief'))]
    if skin: hv, hn = R.bend(H.V - H.N * (3.2 if (B.W[:, ix_l] > .5).any() else .0), H.W, Q, H.N); f = tris(H.F); ms.append(L.mesh(hv, hn, np.zeros((len(hv), 2)), f, L.clay((.24, .235, .23) if kind != 'full' else (.50, .27, .165), .5)))
    return ms
ix_l = R.names.index('LittleDistal')
VIEWS = dict(back=((3, 0, -50), (-.15, 1, .12), (0, 0, 1), 420), thumb=((0, 0, -50), (-1, .35, .1), (0, 0, 1), 420), palm=((3, 0, -50), (.1, -1, .1), (0, 0, 1), 420), hand=((3, 0, 55), (-.4, 1, .35), (0, 0, 1), 210), arm=((0, 0, -170), (.5, .9, .2), (0, 0, 1), 300), inner=((0, 0, -150), (-.6, -.8, .1), (0, 0, 1), 300), fist=((0, 0, 40), (-.5, .8, .75), (0, 1, 0), 240))
def look(B, name, kinds=('clay',), views=('hand', 'fist', 'arm', 'inner'), res=(640, 760), light='studio', path=None):
    ims = []
    for k in kinds:
        for v in views: ms = meshes(B, G_FIST if v == 'fist' else None, 1 if v == 'fist' else 0, kind=k); at, d, up, size = VIEWS[v]; ims.append(L.shoot(ms, at, d, up, size, res=res, light=light, spp=16))
    return L.sheet(ims, len(views), path or '/tmp/%s.jpg' % name)
from rig import FIST as G_FIST
def both(v, n, uv, f, m, W):
    """the right arm and its mirror, in the file's own units; the left one's faces turned round"""
    k = len(v); V = np.vstack([to_file(v, 1), to_file(v, -1)]); N_ = np.vstack([n * [-1, 1, 1], n]); w = np.zeros((2 * k, 2 * len(R.names))); w[:k, :len(R.names)] = W; w[k:, len(R.names):] = W; fr = f.copy(); g = np.cross(V[fr[:, 1]] - V[fr[:, 0]], V[fr[:, 2]] - V[fr[:, 0]]); fl = (g * N_[fr].sum(1)).sum(1) < 0; fr[fl] = fr[fl][:, ::-1]; return V, nrm(N_), np.vstack([uv, uv]), np.vstack([fr, fr[:, ::-1] + k]), np.r_[m, m], w, ['Right' + q for q in R.names] + ['Left' + q for q in R.names]
def export(B, name):
    """over the file of that name: its .meta, and so everything that points to it, stays"""
    slots = B.g.get('slots', {}); of = [slots.get(p.mat, name) for p in B.parts]; mats = list(dict.fromkeys(of)); m = np.array([mats.index(of[o]) for o in B.own[B.F[:, 0]]]); path = GAME + 'Gear/%s.fbx' % name; o = np.argsort(m, kind='stable'); V, N_, uv, f, mi, w, bones = both(B.V, B.N, B.uv, B.F[o], m[o], B.W); f2 = np.vstack([f[mi == i] for i in range(len(mats))]); src = ORIG + 'Gear/%s.fbx' % name; old = fbx.load(src)['mats']; assert set(mats) <= set(old), (mats, old); mats2 = [x for x in old if x in mats]; mi = np.array([mats2.index(mats[i]) for i in mi]); fbx.skin(src, path, name, V, N_, uv, f, mi, mats2, w, bones)
    M_ = GAME + 'Gear/Maps/' + name; u8 = lambda a: np.clip(np.round(a * 255), 0, 255).astype(np.uint8); h = B.S // 2; cv2.imwrite(M_ + '_Normal.png', u8(B.maps['Normal'][..., ::-1])); cv2.imwrite(M_ + '_Color.png', u8(smaller(B.maps['Color'], h)[..., ::-1])); cv2.imwrite(M_ + '_Mask.png', u8(smaller(B.maps['Mask'], h)[..., [2, 1, 0, 3]])); return len(f)
def export_arms():
    """the bare arms: no maps, as before; the skin's colour is the material's"""
    isl = np.array([island(l) for l in H.lab]); att = np.zeros((len(H.V), len(ATT))); B = pack(join([Part('skin', 'skin', loose=dict(v=H.V, n=H.N, f=H.F, uv=H.uv, isl=isl, att=att, W=H.W))]), 2048); V, N_, uv, f, mi, w, bones = both(B.V, B.N, B.uv, B.F, np.zeros(len(B.F), int), B.W); src = ORIG + 'Arms.fbx'; d = fbx.load(src); return fbx.skin(src, GAME + 'Arms.fbx', 'Arms', V, N_, uv, f, mi, d['mats'], w, bones), len(f)
# the skeleton is always taken from the files as they were, so that running this twice gives the same thing
ORIG = CACHE + '/original/'
def keep_originals():
    import subprocess
    for n in ['Arms'] + ['Gear/' + p for p in PIECES]:
        q = ORIG + n + '.fbx'
        if not os.path.exists(q): os.makedirs(os.path.dirname(q), exist_ok=True); open(q, 'wb').write(subprocess.run(['git', '-C', ROOT, 'show', '891be35f:Assets/Resources/FirstPerson/%s.fbx' % n], check=True, capture_output=True).stdout)
if __name__ == '__main__':
    keep_originals()
    if 'Arms' in sys.argv: print('Arms', export_arms())
    for n in [a for a in sys.argv[1:] if a[0] != '-' and a != 'Arms']:
        t = time.time(); B = built(n); t1 = time.time(); k = ('clay',)
        if '--paint' in sys.argv or '--export' in sys.argv: bake(B, B.mats); k = ('full',)
        print(n, 'tris', len(B.F), 'verts', len(B.V), 'charts', len(B.charts), 'px/mm %.2f' % B.k, 'build %.1f bake %.1f' % (t1 - t, time.time() - t1), end=' '); print('' if '--export' not in sys.argv else export(B, n), '' if '--nolook' in sys.argv else look(B, n, k), '%.1f' % (time.time() - t))
