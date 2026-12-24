# Out of the workshop: lighter copies for a distance, the texture sheets, the FBX with every clip, the list of blows, and the pictures.
import os, sys, json, glob, subprocess
from forge import *
import fbx, anim, afar
# BESTIARY_OUT: a folder to try things in. Files for the game, books and pictures then go there and nothing in the project is touched.
OUT = os.environ.get('BESTIARY_OUT'); HOME = OUT or os.path.join(HERE, '..'); GAME = os.path.join(OUT, 'game') if OUT else os.path.join(HOME, '..', '..', 'Assets', 'Resources', 'World', 'Bestiary'); SHOWN = os.path.join(HOME, 'renders')
LODS = ((1, 0, 0, .35), (.45, 3, .012, .35), (.16, -2, .018, .0))          # how much is left, which locks go, what is too small to be seen from there (share of the creature's size), how far a face may turn
def entire(v, g0, w0, g, w, least=.88):
    # Nothing may come apart: a thing standing by itself (a crystal, a strap, a nail) that has lost too much of its surface to the thinning is put back as it was.
    from scipy.sparse import coo_matrix
    from scipy.sparse.csgraph import connected_components
    e = np.concatenate([g0[:, :2], g0[:, 1:]]); n, own = connected_components(coo_matrix((np.ones(len(e), np.int8), (e[:, 0], e[:, 1])), shape=(len(v), len(v))), directed=False); area = lambda f: np.bincount(own[f[:, 0]], np.linalg.norm(np.cross(v[f[:, 1]] - v[f[:, 0]], v[f[:, 2]] - v[f[:, 0]]), axis=1), n)
    bad = area(g) < area(g0) * least; bad &= np.bincount(own[g0[:, 0]], minlength=n) < 4000; return np.concatenate([w[~bad[own[g[:, 0]]]], w0[bad[own[g0[:, 0]]]]])
def lighter(b, share, sparse=0, small=0, turn=.35):
    # A copy with this share of the triangles: collapses only, so every point left keeps its place in the layout, its normal and its weights.
    # Of loose locks (sheer pieces) every sparse-th is left out, or with sparse=-n only every n-th is kept. What shines is never left out.
    keep = np.ones(len(b.f), bool); n = 0; size = float(np.ptp(b.v, axis=0).max()) * small
    for i, p in enumerate(b.pieces):
        if p.sheer and sparse: n += 1; keep[b.own == i] = n % sparse != 0 if sparse > 0 else n % -sparse == 0
        if small and np.linalg.norm(np.ptp(p.v, axis=0)) < size and not p.name.startswith(('eye', 'light', 'orb')): keep[b.own == i] = False
    want = int(len(b.f) * share)
    f = b.f[keep]; _, first, same = np.unique(np.round(b.v * 1e5).astype(np.int64), axis=0, return_index=True, return_inverse=True); same = same.ravel(); v = np.ascontiguousarray(b.v[first], np.float32); g = np.ascontiguousarray(same[f], np.int32); w = np.ascontiguousarray(f, np.int32); lock = np.zeros(len(v), np.uint8); guard = np.ones(len(v), np.float32)
    whole_g, whole_w = g.copy(), w.copy(); left = C.thin(ptr(v), ctypes.c_long(len(v)), ptr(g), ptr(w), ctypes.c_long(len(g)), ptr(lock), ptr(guard), ctypes.c_long(want), ctypes.c_float(turn)); w = w[:left]; g = g[:left]; ok = (g[:, 0] != g[:, 1]) & (g[:, 1] != g[:, 2]) & (g[:, 0] != g[:, 2]); w = entire(v, whole_g, whole_w, g[ok], w[ok]); u = np.unique(w); r = np.full(len(b.v), -1); r[u] = np.arange(len(u)); return dict(v=b.v[u], n=b.n[u], uv=b.t[u], f=r[w].astype(np.int32), w=b.w[u])
def lod(b, i):
    # The two lighter copies are made once in a run and kept with the body.
    if i == 1 and '_middle' not in b.__dict__: b._middle = afar.middle(b, say=True)
    return b._middle if i == 1 else dict(v=b.v, n=b.n, uv=b.t, f=b.f, w=b.w)          # the third is far()
LINED = dict(Trickster=14000, Armored=14000, Crystalback=14000)          # cloth and plate lying close over a body: with fewer the inside comes through
def far(b, most=0, size=512):
    # The copy for a distance is a skin of its own: thinned as one surface, without the seams of the near one's layout, laid out again and
    # given a small sheet taken from the large one. Returns a creature that looks and bends like the other.
    import xatlas
    most = most or LINED.get(b.name, 9000); _, sparse, small, turn = LODS[2]; keep = np.ones(len(b.f), bool); n = 0; big = float(np.ptp(b.v, axis=0).max()) * small; hairs = sum(p.sheer for p in b.pieces)
    for i, p in enumerate(b.pieces):
        if p.sheer and p.name in ('fur', 'hair', 'mane', 'hackle') and hairs > 12: n += 1; keep[b.own == i] = n % -sparse == 0
        if np.linalg.norm(np.ptp(p.v, axis=0)) < big and not p.name.startswith(afar.WHOLE): keep[b.own == i] = False
    # Every piece is thinned by itself and has its share: one budget for all of it would be saved on whatever is thin (a frill, a crystal, a feeler).
    ids = [i for i in range(len(b.pieces)) if keep[b.own == i].any()]; area = np.linalg.norm(np.cross(b.v[b.f[:, 1]] - b.v[b.f[:, 0]], b.v[b.f[:, 2]] - b.v[b.f[:, 0]]), axis=1) / 2; F = {i: b.f[(b.own == i) & keep] for i in ids}; W = {i: max(float(area[b.own == i].sum()), 1e-9) ** .62 for i in ids}; want = {i: 0 for i in ids}; free = set(ids); left = min(most, int(len(b.f) * .24))
    for i in ids: want[i] = min(len(F[i]), 16)
    left -= sum(want.values())
    for _ in range(12):          # what a small piece cannot use goes to the others
        t = sum(W[i] for i in free)
        if left < 8 or not free: break
        give = {i: min(len(F[i]) - want[i], int(left * W[i] / t)) for i in free}
        for i, x in give.items(): want[i] += x; left -= x
        free = {i for i in free if want[i] < len(F[i])}
    vs, gs, Ns, Ws, o = [], [], [], [], 0; least = {}
    for tries in range(4):
        vs, gs, Ns, Ws, Of, o = [], [], [], [], [], 0
        for i in ids:
            q = np.unique(F[i]); r = np.full(len(b.v), -1); r[q] = np.arange(len(q)); f = r[F[i]]; pv = b.v[q]; _, first, same = np.unique(np.round(pv * 1e5).astype(np.int64), axis=0, return_index=True, return_inverse=True); same = same.ravel(); v = np.ascontiguousarray(pv[first], np.float32); g = np.ascontiguousarray(same[f], np.int32); g = np.ascontiguousarray(g[(g[:, 0] != g[:, 1]) & (g[:, 1] != g[:, 2]) & (g[:, 0] != g[:, 2])]); w = g.copy()
            if not len(g): continue
            g, _ = afar.thinned(v, g, w, want[i], .05); have = np.linalg.norm(np.cross(v[g[:, 1]] - v[g[:, 0]], v[g[:, 2]] - v[g[:, 0]]), axis=1).sum() / 2 / max(float(area[(b.own == i) & keep].sum()), 1e-9)
            if have < .72 and len(F[i]) > 24 and not b.pieces[i].sheer and sum(least.values()) < 9000: least[i] = min(len(F[i]), int(max(want[i], 16) * 1.7))          # a band or a panel that is coming to pieces gets more
            u = np.unique(g); r = np.full(len(v), -1); r[u] = np.arange(len(u)); vs.append(v[u]); gs.append(r[g] + o); Of.append(np.full(len(g), i)); Ns.append(b.n[q][first][u]); Ws.append(b.w[q][first][u]); o += len(u)
        n = sum(map(len, gs))
        if n <= most and not any(want[i] < x for i, x in least.items()): break
        k = min(1., max(.35, (most * .97 / n) ** 1.5)); want = {i: max(8, least.get(i, 0), int(x * k)) for i, x in want.items()}
    v, g, N, W = np.concatenate(vs), np.concatenate(gs).astype(np.int32), np.concatenate(Ns), np.concatenate(Ws)
    v = v.copy(); sat = np.array([np.linalg.norm(np.ptp(p.v, axis=0)) for p in b.pieces]); set_ = afar.seat(dict(v=v, f=g), np.concatenate(Of), b.v, b.f, b.own, sat, slack=.008); print(f'  far copy: {len(g)} triangles, {set_} pieces set back on their seat', flush=True)
    A = xatlas.Atlas(); A.add_mesh(v, g.astype(np.uint32), N); co = xatlas.ChartOptions(); co.max_iterations = 1; co.max_cost = 14.; co.normal_deviation_weight = .8; po = xatlas.PackOptions(); po.padding = 2; po.bilinear = True; po.resolution = size; area = float(np.linalg.norm(np.cross(v[g[:, 1]] - v[g[:, 0]], v[g[:, 2]] - v[g[:, 0]]), axis=1).sum() / 2); po.texels_per_unit = sqrt(size ** 2 * .62 / area)
    for t in range(40):
        A.generate(co, po)
        if A.atlas_count <= 1 and max(A.width, A.height) <= size: break
        po.texels_per_unit *= .95
    m, q, uv = A[0]; m = m.astype(np.int64); uv = np.asarray(uv, np.float32) * np.array((A.width / size, A.height / size), np.float32); o = object.__new__(Beast); o.name, o.B, o.names, o.ix = b.name, b.B, b.names, b.ix; o.v, o.n, o.f, o.w = v[m], N[m], np.asarray(q, np.int32), W[m]; o.t = np.stack([uv[:, 0], 1 - uv[:, 1]], 1); o.tn = tangents(o.v, o.f, o.t); o.hid = None
    # The near one's sheet as points in the room, and for every point of the small sheet the nearest that faces the same way.
    z = b.R['col'].shape[0]; h = 1024; k = z / h; at = lambda t, z: np.stack([t[:, 0] * z, (1 - t[:, 1]) * z], 1).astype(np.float32); a = np.concatenate([b.v, b.n, b.tn], 1).astype(np.float32); p, _, idn = raster(at(b.t, h), None, b.f, a, h, h, depth=False); hit = idn >= 0; p = p[hit]; sm = lambda x: cv2.resize(x, (h, h), interpolation=cv2.INTER_AREA)[hit] if z != h else x[hit]
    nn = p[:, 3:6] / np.maximum(np.linalg.norm(p[:, 3:6], axis=1, keepdims=True), 1e-9); tt = p[:, 6:9] - nn * (p[:, 6:9] * nn).sum(1, keepdims=True); tt /= np.maximum(np.linalg.norm(tt, axis=1, keepdims=True), 1e-9); bb = np.cross(nn, tt); ts = sm(b.R['ts']); wn = tt * ts[:, :1] + bb * ts[:, 1:2] + nn * ts[:, 2:]
    e, _, idn = raster(at(o.t, size), None, o.f, np.concatenate([o.v, o.n, o.tn], 1).astype(np.float32), size, size, depth=False); ok = idn >= 0; e = e[ok]; en = e[:, 3:6] / np.maximum(np.linalg.norm(e[:, 3:6], axis=1, keepdims=True), 1e-9); et = e[:, 6:9] - en * (e[:, 6:9] * en).sum(1, keepdims=True); et /= np.maximum(np.linalg.norm(et, axis=1, keepdims=True), 1e-9); eb = np.cross(en, et); d, j = cKDTree(p[:, :3]).query(e[:, :3], k=8, workers=-1); s = d - .01 * (nn[j] * en[:, None]).sum(2) * (1 + np.ptp(b.v[:, 2])); j = j[np.arange(len(j)), s.argmin(1)]; R = {}
    other(b)
    for key in ('col', 'rough', 'metal', 'glow', 'ao') + (('other',) if 'other' in b.R else ()): x = sm(b.R[key].astype(np.float32)); y = np.zeros((size, size) + x.shape[1:], np.float32); y[ok] = x[j]; R[key] = y
    x = wn[j]; L = np.zeros((size, size, 3), np.float32); L[..., 2] = 1; L[ok] = np.stack([(x * et).sum(1), (x * eb).sum(1), np.maximum((x * en).sum(1), .08)], 1); L /= np.linalg.norm(L, axis=2, keepdims=True); bleed(ok, R['col'], R['rough'], R['metal'], R['glow'], R['ao'], L, px=6); R['ts'] = L; R['hit'] = ok; o.R = R; return o
# What the blue of a mask says, for Assets/Resources/Shaders/BeastHide.shader: how much of a point is crystal, or thin skin, or smoke. By the names of the
# pieces; BestiaryImport.Look says which of the three a creature has. Nought everywhere else, and the ordinary shader does not read it.
OTHER = dict(Crystalback=dict(crystal=1, crystallet=1, bed=.45, scale=.6), Cursed=dict(shard=1, splinter=1, crust=.5, scale=.6, heart=.6), Bat=dict(skin=1, ear=.7, leaf=.5), Burrower=dict(fan=1, ray=.25))
VAPOUR = dict(Shadow=('smoke',))          # cells of the hair sheet
def other(b):
    want = OTHER.get(b.name); z = b.R['col'].shape[0]
    if not want or 'other' in b.R: return b.R.get('other')
    a = np.array([want.get(p.name.rstrip('0123456789LR'), 0.) for p in b.pieces], np.float32); h = min(z, 2048); _, _, idn = raster(np.stack([b.t[:, 0] * h, (1 - b.t[:, 1]) * h], 1).astype(np.float32), None, b.f, np.zeros((len(b.v), 1), np.float32), h, h, depth=False); m = np.where(idn >= 0, a[b.own[np.maximum(idn, 0)]], 0).astype(np.float32); assert m.max() > 0, f'{b.name}: none of the pieces {list(want)}'
    for _ in range(4): m = np.where(idn >= 0, m, cv2.dilate(m, np.ones((3, 3), np.uint8)))          # over the edge of each patch, as the colours go
    b.R['other'] = m if h == z else cv2.resize(m, (z, z), interpolation=cv2.INTER_NEAREST); return b.R['other']
def vapour(p, name, out):
    # The same in the mask of a hair sheet, cell by cell.
    f = f'{out}/{name}_Hair_Mask.png'; m = cv2.imread(f, cv2.IMREAD_UNCHANGED); w = m.shape[1]; m[..., 0] = 0
    for c in VAPOUR.get(name, ()):
        for a, z in p.sheet['at'][c]: m[:, int(a * w):ceil(z * w), 0] = 255
    cv2.imwrite(f, m)
def sheets(b, name, out):
    R = b.R; w = lambda k, a, q=93: cv2.imwrite(f'{out}/{name}_{k}', a, [cv2.IMWRITE_JPEG_QUALITY, q] if k.endswith('jpg') else []); g8 = lambda a: np.clip(a * 255 + .5, 0, 255).astype(np.uint8); w('Color.jpg', g8(tosrgb(R['col']))[..., ::-1]); w('Normal.jpg', g8(R['ts'] * .5 + .5)[..., ::-1], 95); m = np.zeros((*R['ao'].shape, 4), np.uint8); m[..., 2] = g8(R['metal']); m[..., 1] = g8(R['ao']); m[..., 3] = g8(1 - R['rough']); q = other(b); m[..., 0] = 0 if q is None else g8(q); m = cv2.resize(m, (2048, 2048), interpolation=cv2.INTER_AREA) if len(m) > 2048 else m; w('Mask.png', m); glow = R['glow'].max() > .01
    if glow: k = max(1., float(R['glow'].max())); w('Glow.jpg', g8(tosrgb(R['glow'] / k))[..., ::-1]); return k
    return 0.
def told(strikes, rig=None):
    # The blows as the game reads them, with everything unsaid said, and the way each one goes.
    return [dict(id=k, socket=s['socket'], damage=s['damage'], minimum=s.get('minimum', 0), reach=s['reach'], startup=s['time'][0], active=s['time'][1], recovery=s['time'][2], cooldown=s.get('cooldown', 1), advance=s.get('advance', 0), radius=s['radius'], weight=s.get('weight', 1), stagger=s.get('stagger', .4), push=s.get('push', .6), armor=s.get('armor', 0), armorFrom=s.get('armorFrom', .35), clash=s.get('clash', 0), turn=s.get('turn', 35), blockable=s.get('blockable', True), flank=s.get('flank', False), side=s.get('side', 0), follow=s.get('follow', ''), chance=s.get('chance', 0), note=s.get('note', ''), like=s.get('like', ''), way=flat(rig, k)) for k, s in strikes.items()]
def flat(rig, k):
    import travel
    return [x for w in travel.told(rig, k) for x in w] if rig is not None and k in getattr(rig, 'paths', {}) else []
def ways(rig):
    # What it does between its blows. One that takes it well aside or away before a blow could land will do to get out of its way.
    import travel; A = []
    for k, a in getattr(rig, 'antics', {}).items():
        w = travel.told(rig, k); i = min(6, len(w) - 1); A.append(dict(id=k, seconds=round(rig.clips[k][0], 4), minimum=a['minimum'], maximum=a['maximum'], cooldown=a['cooldown'], weight=a['weight'], near=a['when'] == 'near', dodge=bool(sqrt(w[i][0] ** 2 + w[i][1] ** 2) > .6 and w[i][1] < .5), into=a['into'], way=[x for q in w for x in q]))
    # walk, run: metres a second the feet go by in its own clips; nought for what has none on the floor.
    walk, run = (round(travel.pace(rig, k), 3) if travel.feet(rig) and k in rig.clips else 0. for k in ('Walk', 'Run'))
    return dict(antics=A, weave=getattr(rig, 'weave', 0.), side=getattr(rig, 'pace', (0, 0))[0], back=getattr(rig, 'pace', (0, 0))[1], walk=walk, run=run)
def put(book, J):
    # Numbers of a list on one line: ways are long.
    import re, fcntl
    with open('/tmp/moves.lock', 'w') as lk: fcntl.flock(lk, fcntl.LOCK_EX); A = json.load(open(book)) if os.path.exists(book) else {}; A.update(J); t = book + '.new'; open(t, 'w').write(re.sub(r'\[[-\d.,\s]+\]', lambda m: '[' + ','.join(m.group(0)[1:-1].split()).replace(',,', ', ') + ']', json.dumps(A, indent=1))); os.replace(t, book)
def restate(name, strikes, rig):
    # The figures of the blows alone; clips and bodies stay as they are.
    book = os.path.join(HOME, 'moves.json'); J = json.load(open(book)); put(book, {name: {**J[name], 'strikes': told(strikes, rig), **ways(rig)}})
def ship(b, rig, strikes, name=None, out=None):
    name = name or b.name; out = out or GAME; os.makedirs(out, exist_ok=True); M = {}; tri = []
    fb = b._far = far(b); near = [lod(b, 0), lod(b, 1), dict(v=fb.v, n=fb.n, uv=fb.t, f=fb.f, w=fb.w, mat=name + '_Far')]
    for i, m in enumerate(near): M[f'{name}_LOD{i}'] = m; tri.append(len(m['f']))
    p = getattr(b, 'pelt', None)          # its hair, if it has any made of strands (pelt.py): a mesh and a sheet of their own at every distance
    for i, (share, wider) in enumerate(((1, 1), (.5, 1.5), (.18, 2.6))) if p is not None else ():
        m = dict(v=p.v, n=p.n, uv=p.t, f=p.f, w=p.w) if i == 0 else p.fewer(share, wider); M[f'{name}_Hair_LOD{i}'] = dict(m, mat=name + '_Hair'); tri[i] += len(m['f'])
    if p is not None: p.files(name + '_Hair', out); vapour(p, name, out)
    else:          # it had hair of its own once: what this wrote then goes too, or the game would carry it along
        for q in glob.glob(f'{out}/{name}_Hair*'): os.remove(q); print('  no hair of its own any more; taken away:', os.path.basename(q))
    clips = {k: (L, R, T) for k, (L, R, T, loop) in rig.clips.items()}; size = fbx.write(f'{out}/{name}.fbx', b.B, M, clips, material=name + '_Skin'); glow = sheets(b, name + '_Skin', out); sheets(fb, name + '_Far', out); J = dict(triangles=tri, bones=len(b.B), glow=round(glow, 3), loops=[k for k, c in rig.clips.items() if c[3]], strikes=told(strikes, rig), **ways(rig)); put(os.path.join(HOME, 'moves.json'), {name: J}); print(name, 'triangles', tri, f'{size / 1e6:.1f} MB,', len(clips), 'clips'); return J
def readback(b, rig, name=None, clips=None, out=None):
    # The file read by somebody else's reader (three.js, in node): is every point where it was put, in every clip looked at?
    name = name or b.name; tmp = f'/tmp/readback_{name}'; os.makedirs(tmp, exist_ok=True); jobs = []; k = 0
    for c in clips or list(rig.clips):
        L = rig.clips[c][0]; i = int((len(rig.clips[c][1]) - 1) * .45); t = L * i / (len(rig.clips[c][1]) - 1); b.bend(rig.world(c, t))[0].astype(np.float32).tofile(f'{tmp}/{k}.bin'); jobs.append((c, t, k)); k += 1
    json.dump(jobs, open(f'{tmp}/jobs.json', 'w')); r = subprocess.run(['node', os.path.join(HERE, 'readback.mjs'), f'{out or GAME}/{name}.fbx', name, tmp], capture_output=True, text=True); print(r.stdout[-1500:], r.stderr[-1500:]); return r.stdout
def distance(b, name, out, at=(0, 0, .5), wide=1.9, eye=(-3, -2, 1.2), res=(600, 480)):
    # The three copies side by side, near, and again at the size they are used.
    ims = []
    for i in range(3):
        if i == 2: c = b.__dict__.get('_far') or far(b)
        else: m = lod(b, i); c = object.__new__(Beast); c.__dict__.update(b.__dict__); c.v, c.n, c.t, c.f, c.w = m['v'], m['n'], m['uv'], m['f'], m['w']; c.tn = tangents(c.v, c.f, c.t)
        ims.append(cv2.putText(view(c, eye, at, wide, res=res).copy(), f'LOD{i}  {len(c.f)}', (10, 22), 0, .6, (255, 255, 255), 1, cv2.LINE_AA)); ims.append(view(c, eye, at, wide, res=res, clay='form'))
    cv2.imwrite(out, sheet_of(ims[::2] + ims[1::2], 3))
