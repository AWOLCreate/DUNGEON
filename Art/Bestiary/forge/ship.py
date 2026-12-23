# Out of the workshop: lighter copies for a distance, the texture sheets, the FBX with every clip, the list of blows, and the pictures.
import os, sys, json, subprocess
from forge import *
import fbx, anim
HOME = os.path.join(HERE, '..'); GAME = os.path.join(HOME, '..', '..', 'Assets', 'Resources', 'World', 'Bestiary'); SHOWN = os.path.join(HOME, 'renders')
def lighter(b, share, sparse=0):
    # A copy with this share of the triangles: collapses only, so every point left keeps its place in the layout, its normal and its weights.
    # Of loose locks (sheer pieces) every sparse-th is left out, or with sparse=-n only every n-th is kept.
    keep = np.ones(len(b.f), bool); n = 0
    for i, p in enumerate(b.pieces):
        if p.sheer and sparse: n += 1; keep[b.own == i] = n % sparse != 0 if sparse > 0 else n % -sparse == 0
    f = b.f[keep]; _, first, same = np.unique(np.round(b.v * 1e5).astype(np.int64), axis=0, return_index=True, return_inverse=True); same = same.ravel(); v = np.ascontiguousarray(b.v[first], np.float32); g = np.ascontiguousarray(same[f], np.int32); w = np.ascontiguousarray(f, np.int32); lock = np.zeros(len(v), np.uint8); guard = np.ones(len(v), np.float32)
    left = C.thin(ptr(v), ctypes.c_long(len(v)), ptr(g), ptr(w), ctypes.c_long(len(g)), ptr(lock), ptr(guard), ctypes.c_long(int(len(b.f) * share))); w = w[:left]; g = g[:left]; ok = (g[:, 0] != g[:, 1]) & (g[:, 1] != g[:, 2]) & (g[:, 0] != g[:, 2]); w = w[ok]; u = np.unique(w); r = np.full(len(b.v), -1); r[u] = np.arange(len(u)); return dict(v=b.v[u], n=b.n[u], uv=b.t[u], f=r[w].astype(np.int32), w=b.w[u])
def sheets(b, name, out):
    R = b.R; w = lambda k, a, q=93: cv2.imwrite(f'{out}/{name}_{k}', a, [cv2.IMWRITE_JPEG_QUALITY, q] if k.endswith('jpg') else []); g8 = lambda a: np.clip(a * 255 + .5, 0, 255).astype(np.uint8); w('Color.jpg', g8(tosrgb(R['col']))[..., ::-1]); w('Normal.jpg', g8(R['ts'] * .5 + .5)[..., ::-1], 95); m = np.zeros((*R['ao'].shape, 4), np.uint8); m[..., 2] = g8(R['metal']); m[..., 1] = g8(R['ao']); m[..., 3] = g8(1 - R['rough']); w('Mask.png', m); glow = R['glow'].max() > .01
    if glow: k = max(1., float(R['glow'].max())); w('Glow.jpg', g8(tosrgb(R['glow'] / k))[..., ::-1]); return k
    return 0.
def told(strikes):
    # The blows as the game reads them, with everything unsaid said.
    return [dict(id=k, socket=s['socket'], damage=s['damage'], minimum=s.get('minimum', 0), reach=s['reach'], startup=s['time'][0], active=s['time'][1], recovery=s['time'][2], cooldown=s.get('cooldown', 1), advance=s.get('advance', 0), radius=s['radius'], weight=s.get('weight', 1), stagger=s.get('stagger', .4), push=s.get('push', .6), armor=s.get('armor', 0), armorFrom=s.get('armorFrom', .35), clash=s.get('clash', 0), turn=s.get('turn', 35), blockable=s.get('blockable', True), flank=s.get('flank', False), side=s.get('side', 0), follow=s.get('follow', ''), chance=s.get('chance', 0), note=s.get('note', '')) for k, s in strikes.items()]
def restate(name, strikes):
    # The figures of the blows alone; clips and bodies stay as they are.
    book = os.path.join(HOME, 'moves.json'); J = json.load(open(book)); J[name]['strikes'] = told(strikes); json.dump(J, open(book, 'w'), indent=1)
def ship(b, rig, strikes, name=None, shares=(1, .5, .22), sparse=(0, 3, -3), out=None):
    name = name or b.name; out = out or GAME; os.makedirs(out, exist_ok=True); M = {}; tri = []
    for i, (s, q) in enumerate(zip(shares, sparse)): m = lighter(b, s, q) if i else dict(v=b.v, n=b.n, uv=b.t, f=b.f, w=b.w); M[f'{name}_LOD{i}'] = m; tri.append(len(m['f']))
    clips = {k: (L, R, T) for k, (L, R, T, loop) in rig.clips.items()}; size = fbx.write(f'{out}/{name}.fbx', b.B, M, clips, material=name + '_Skin'); glow = sheets(b, name + '_Skin', out); book = os.path.join(HOME, 'moves.json'); J = json.load(open(book)) if os.path.exists(book) else {}
    J[name] = dict(triangles=tri, bones=len(b.B), glow=round(glow, 3), loops=[k for k, c in rig.clips.items() if c[3]], strikes=told(strikes)); json.dump(J, open(book, 'w'), indent=1); print(name, 'triangles', tri, f'{size / 1e6:.1f} MB,', len(clips), 'clips'); return J[name]
def readback(b, rig, name=None, clips=None):
    # The file read by somebody else's reader (three.js, in node): is every point where it was put, in every clip looked at?
    name = name or b.name; tmp = f'/tmp/readback_{name}'; os.makedirs(tmp, exist_ok=True); jobs = []; k = 0
    for c in clips or list(rig.clips):
        L = rig.clips[c][0]; i = int((len(rig.clips[c][1]) - 1) * .45); t = L * i / (len(rig.clips[c][1]) - 1); b.bend(rig.world(c, t))[0].astype(np.float32).tofile(f'{tmp}/{k}.bin'); jobs.append((c, t, k)); k += 1
    json.dump(jobs, open(f'{tmp}/jobs.json', 'w')); r = subprocess.run(['node', os.path.join(HERE, 'readback.mjs'), f'{GAME}/{name}.fbx', name, tmp], capture_output=True, text=True); print(r.stdout[-1500:], r.stderr[-1500:]); return r.stdout
def distance(b, name, out, at=(0, 0, .5), wide=1.9, eye=(-3, -2, 1.2), res=(600, 480)):
    # The three copies side by side, near, and again at the size they are used.
    ims = []
    for i, (s, q) in enumerate(zip((1, .5, .22), (0, 3, -3))): m = lighter(b, s, q) if i else dict(v=b.v, n=b.n, uv=b.t, f=b.f, w=b.w); c = object.__new__(Beast); c.__dict__.update(b.__dict__); c.v, c.n, c.t, c.f, c.w = m['v'], m['n'], m['uv'], m['f'], m['w']; c.tn = tangents(c.v, c.f, c.t); ims.append(cv2.putText(view(c, eye, at, wide, res=res).copy(), f'LOD{i}  {len(c.f)}', (10, 22), 0, .6, (255, 255, 255), 1, cv2.LINE_AA)); ims.append(view(c, eye, at, wide, res=res, clay='form'))
    cv2.imwrite(out, sheet_of(ims[::2] + ims[1::2], 3))
