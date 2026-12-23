"""python3 compare.py <Name> [y0 y1] : the weapon as it was on master beside the files now in the project (read back from disk: a check on the export too)."""
import sys, os, re, subprocess, tempfile, numpy as np, cv2
import fbx, held, look
from noise import lin
BASE = '891be35f'


def was(path):
    r = subprocess.run(['git', '-C', held.ROOT, 'show', f'{BASE}:{path}'], capture_output=True); return r.stdout if r.returncode == 0 else None


def got(folder, name, old=False):
    """Mesh and maps straight from the files."""
    d = tempfile.mkdtemp(); out = {}
    for tag in ('.fbx', '_Base.png', '_Base.jpg', '_Normal.png', '_Normal.jpg', '_Mask.png', '_Glow.jpg'):
        p = f'Assets/WeaponArt/{folder}/{name}{tag}'; b = was(p) if old else (open(f'{held.ROOT}/{p}', 'rb').read() if os.path.exists(f'{held.ROOT}/{p}') else None)
        if b: q = f'{d}/x{tag}'; open(q, 'wb').write(b); out[tag.split('.')[0] or 'fbx'] = q
    if 'fbx' not in out: return None
    m = fbx.meshes(out['fbx'])[0]; m = m[0] if isinstance(m, list) else m; v = m['v'][m['f']].reshape(-1, 3) * 1.; n = m['n'].reshape(-1, 3); t = m['t'].reshape(-1, 2); f = np.arange(len(v)).reshape(-1, 3); im = lambda k: cv2.imread(out[k], cv2.IMREAD_UNCHANGED).astype(np.float32) / 255; to = lambda x: np.where(x <= .04045, x / 12.92, ((x + .055) / 1.055) ** 2.4); b = im('_Base'); b = b[..., :3][..., ::-1]; S = b.shape[0]; fit = lambda x: x if x.shape[0] == S else cv2.resize(x, (S, S)); k = fit(im('_Mask')); ts = fit(im('_Normal'))[..., :3][..., ::-1] * 2 - 1
    maps = dict(col=to(b).astype(np.float32), rough=1 - k[..., 3], metal=k[..., 2], ao=k[..., 1], ts=ts)
    if '_Glow' in out: c = re.search(r'_EmissionColor: \{r: (\S+),', open(f'{held.ROOT}/Assets/WeaponArt/{folder}/{name}.mat').read()); maps['glow'] = to(im('_Glow')[..., ::-1]).astype(np.float32) * float(c[1])
    return dict(v=v, n=n, t=t, f=f), maps


def pair(name, zone=None, H=900, spp=64):
    """Whole, turned, and close at the hilt: before on the left, after on the right."""
    rows = []
    for old in (True, False):
        g = got(name, name, old)
        if g: M, K = look.mesh(g[0], look.skin(g[1]), flipx=False), look.mesh(g[0], look.CLAY, flipx=False); v = g[0]['v']
        else: v, f = OLD[name][0] * (-1, 1, 1), OLD[name][1]; e = v[f[:, ::-1]].reshape(-1, 3); n = np.cross(e[1::3] - e[::3], e[2::3] - e[::3]); n /= np.linalg.norm(n, axis=1, keepdims=True) + 1e-12; K = M = look.mesh(dict(v=e, n=np.repeat(n, 3, 0), t=e[:, :2] * 0, f=np.arange(len(e)).reshape(-1, 3)), look.CLAY, flipx=False)
        lo, hi = v.min(0), v.max(0); a, b = zone or (lo[1], lo[1] + .32 * (hi[1] - lo[1])); q = v[(v[:, 1] > a) & (v[:, 1] < b)]; z = (np.r_[q[:, 0].min(), a, q[:, 2].min()], np.r_[q[:, 0].max(), b, q[:, 2].max()]); w = max(200, int(H * ((hi[0] - lo[0]) * .85 + (hi[2] - lo[2]) * .5 + .02) / (hi[1] - lo[1])) + 60); t = 'before' if old else 'after'
        rows.append(np.hstack([look.label(look.view([M], (lo, hi), (.45, .1, 1), res=(w, H), spp=spp), t), look.view([M], z, (.55, .3, 1), res=(560, H), spp=spp * 2), look.view([K], z, (.55, .3, 1), res=(440, H), spp=spp)]))
    return np.hstack([rows[0], np.full((H, 8, 3), 200, np.uint8), rows[1]])


import pickle
OLD = {k: v for k, v in pickle.load(open('/tmp/old.pkl', 'rb')).items()} if os.path.exists('/tmp/old.pkl') else {}
if __name__ == '__main__':
    os.makedirs('/tmp/forge', exist_ok=True); a = sys.argv; cv2.imwrite(f'/tmp/forge/pair_{a[1]}.png', pair(a[1], tuple(map(float, a[2:4])) or None))
