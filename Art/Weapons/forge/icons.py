"""python3 icons.py [look] Name… : the bag's pictures, taken of the finished models in the project. Each goes over the picture the item already points at
(128 square, seen-through ground), so nothing else has to change. `look` only shows them together in /tmp/forge/icons.png."""
import sys, os, re, glob, numpy as np, cv2; from compare import got
import look, held, make
KIND = {'shield': ('Ward', 'WoodenShield', 'Greatshield', 'TowerShield', 'MirroredBuckler'), 'fist': ('Gauntlet', 'Cestus', 'Claws'), 'small': ('Grimoire', 'Orb', 'Relic', 'Talisman', 'Chime', 'Symbol')}
# which way it is looked at from, how far it leans to the left, how much of it (from the top) is in the picture
VIEW = {'shield': ((.42, .12, 1), 0, 1), 'fist': ((-1, .25, .55), 14, 1), 'small': ((.42, .22, 1), 14, 1), None: ((.30, .10, 1), 38, 1)}
WHOLE = ('IronGreatsword', 'Greatsword', 'ColossalBlade', 'Zweihander', 'Longbow', 'WoodenBow', 'IronGreataxe', 'BoneScythe')
OWN = {'Gauntlet': ((-1, .15, .25), 12, 1), 'Chime': ((-.9, .12, 1), 0, 1), 'Grimoire': ((.55, .25, 1), 12, 1), 'HeavyCrossbow': ((.35, .2, 1), 38, 1), 'PickBasic': ((.3, .1, 1), 14, .8), 'PickReinforced': ((.3, .1, 1), 14, .8), 'PickAdvanced': ((.3, .1, 1), 14, .8)}


def paths():
    """Every weapon's picture, by way of the item that carries both."""
    id_ = lambda p: re.search(r'guid: (\w+)', open(p).read())[1]; A = held.ROOT + '/Assets/Resources/'; pics = {id_(m): m[:-5] for m in glob.glob(A + '**/*Icon.*.meta', recursive=True)}; model = {id_(held.RES + p + '.prefab.meta'): n for n, p in held.PREFABS.items()}; out = {}
    for a in glob.glob(A + '**/*.asset', recursive=True):
        if os.path.getsize(a) > 20000: continue
        t = open(a, errors='ignore').read(); e, i = re.search(r'equippedModel: \{.*?guid: (\w+)', t), re.search(r'\n\s+icon: \{.*?guid: (\w+)', t)
        if e and i and e[1] in model and i[1] in pics: out[model[e[1]]] = pics[i[1]]
    return out


def picture(n, S=128, big=512, spp=48):
    g, maps = got(n, n)[:2]; v, nn = g['v'] * (-1, 1, 1), g['n'] * (-1, 1, 1); s = held.seats().get(n)
    if s and np.abs(s['turn']).max() > 5: R = held.euler(*s['turn']); v, nn = (v - s['core']) @ R.T, nn @ R.T
    m = dict(g, v=v * (-1, 1, 1), n=nn * (-1, 1, 1)); v = m['v']; kind = next((k for k, l in KIND.items() if n in l), None); T = np.ptp(v[:, 1]); d, lean, part = OWN.get(n, VIEW[kind]); part = .62 if kind is None and T > 1.45 and n not in OWN and n not in WHOLE else part; d = np.array(d, float); d /= np.linalg.norm(d)
    x = np.cross((0, 1., 0), d); x /= np.linalg.norm(x); y = np.cross(d, x); a = np.radians(lean); up = y * np.cos(a) + x * np.sin(a); rt = np.cross(up, d); q = v[v[:, 1] > v[:, 1].max() - part * T]; c0 = (q.min(0) + q.max(0)) / 2; p = np.stack([(q - c0) @ rt, (q - c0) @ up], 1); lo, hi = p.min(0), p.max(0); c = c0 + rt * (lo[0] + hi[0]) / 2 + up * (lo[1] + hi[1]) / 2; r = (hi - lo).max() / 2; fov = 12; at = r * 1.05 / np.tan(np.radians(fov / 2)) + np.ptp((q - c0) @ d) / 2
    im = look.shot([look.mesh(m, look.skin(maps), flipx=False)], c + d * at, c, up=up, fov=fov, res=(big, big), size=r, spp=spp, clear=True, expose=1.25).astype(np.float32) / 255; k = im[..., 3:]; f = lambda z: cv2.resize(z, (S, S), interpolation=cv2.INTER_AREA); al = f(k[..., 0])[..., None]; rgb = f(im[..., :3] * k) / np.maximum(al, 1e-4); soft = cv2.GaussianBlur(rgb, (0, 0), .8); return (np.clip(np.dstack([np.clip(rgb + .45 * (rgb - soft), 0, 1), al]), 0, 1) * 255 + .5).astype(np.uint8) * (al > .004)


def put(path, im):
    """im: blue, green, red, clearness; top row first."""
    if path.endswith('.png'): cv2.imwrite(path, im); return
    t = open(path, newline='').read(); n = im.shape[0]; raw = im[::-1][..., [2, 1, 0, 3]].astype(np.uint8).tobytes(); assert 'm_TextureFormat: 4' in t and 'm_MipCount: 1' in t
    for k, x in (('m_Width', n), ('m_Height', n), ('m_CompleteImageSize', len(raw)), ('image data', len(raw)), ('_typelessdata', raw.hex())): t, c = re.subn(r'(\n  ' + k + r': )\w+', lambda q: q[1] + str(x), t); assert c == 1, (path, k)
    open(path, 'w', newline='').write(t)


if __name__ == '__main__':
    make.every(); only = sys.argv[1] == 'look'; P = paths(); out = []
    for n in sys.argv[2:] if only else sys.argv[1:]:
        if n not in P: print('no item of its own:', n); continue
        im = picture(n); np.save(f'/tmp/forge/icon_{n}.npy', im); print(n, flush=True)
        if not only: put(P[n], im)
