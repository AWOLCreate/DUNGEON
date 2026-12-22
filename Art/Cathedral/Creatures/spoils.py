# What is left of them: every spoil of the Cathedral, and the trident he throws. Most are cut from the creatures themselves and wear their textures;
# a few are made here and painted on a sheet of their own.     python3 spoils.py <out folder> <bishop.npz> <Crab.npz> <Relicback.npz> <Penitent.npz> <the statue's prop_pieces.npz> <Votive.npz> <SluiceEel.npz>
import sys, os, json
OWN = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, OWN)
from maker import *
from kit import tube, turned, grid, slab, Part, Mesh, curve, ramp01
import stuff
from noise import *
from math import *
unit = lambda d: np.asarray(d, float) / np.linalg.norm(d)
def turn(a, b):
    # The turn that carries one way onto another.
    a, b = unit(a), unit(b); v = np.cross(a, b); c = a @ b
    if c < -.9999: p = unit(np.cross(a, (0, 0, 1.) if abs(a[2]) < .9 else (1., 0, 0))); return 2 * np.outer(p, p) - np.eye(3)
    K = np.array(((0, -v[2], v[1]), (v[2], 0, -v[0]), (-v[1], v[0], 0))); return np.eye(3) + K + K @ K / (1 + c)


class Whole:
    # A creature's finished body, to cut pieces from.
    def __init__(s, path, mats): s.z = np.load(path); s.a = json.loads(str(s.z['about'])); s.mats = mats; s.B = {b[0]: (np.array(b[1]), np.array(b[2])) for b in s.a['bones']}; s.names = s.a.get('names') or [b[0] for b in s.a['bones']]
    def cut(s, sheet, pick):
        # pick(owner's name of each face, middle of each face) -> which faces.
        i = next(i for i, m in enumerate(s.a['meshes']) if m['name'] == sheet); g = lambda k: s.z[f'{k}{i}']; v, n, f, t, ft, wi, wv = (g(k) for k in ('v', 'n', 'f', 't', 'ft', 'wi', 'wv')); own = wi[np.arange(len(wi)), wv.argmax(1)]; nm = np.array(s.names + ['?']); k = pick(nm[own[f[:, 0]]], v[f].mean(1)); f, ft = f[k], ft[k]; u, r = np.unique(f, return_inverse=True); q, p = np.unique(ft, return_inverse=True); return dict(v=v[u].astype(float), n=n[u].astype(float), f=r.reshape(-1, 4), t=t[q], ft=p.reshape(-1, 4), mat=s.mats[sheet])
def laid(pieces, R=np.eye(3), at=None, size=1., rest=True):
    # Turned, brought to true size, its middle over the origin and (if it rests on something) its foot at zero.
    out = [dict(p) for p in pieces]
    for p in out: p['v'] = (p['v'] - (0 if at is None else np.asarray(at, float))) @ R.T * size; p['n'] = p['n'] @ R.T
    if at is None or rest:
        a = np.concatenate([p['v'] for p in out]); lo, hi = a.min(0), a.max(0); c = np.array(((lo[0] + hi[0]) / 2, (lo[1] + hi[1]) / 2, lo[2]))
        for p in out: p['v'] = p['v'] - c
    return out


def skinroll(t): P = t['P'].astype(np.float32); a, b = fbm(P, 30., 5, .6), fbm(P + 4, 120., 4, .6); f1, _ = cells(P * np.array((1, 1, .7), np.float32), 90., .9); s = smooth(f1, .40, .18); return dict(col=mix(ramp(np.clip(.5 + .6 * a, 0, 1), (0., '0a1210'), (.6, '1d3026'), (1., '3a4a32')), srgb('6a6c42')[None], s * .5), rough=.26 + .1 * b, H=.0006 * a + .0004 * s)
def inside_(t): a = fbm(t['P'].astype(np.float32), 40., 5, .6); return dict(col=ramp(.5 + .6 * a, (0., '8a6a5a'), (1., 'd8c0a4')), rough=.5 + .1 * a, H=.0004 * a)
def coldlight(t): r = t['y'] / t['h']; a = fbm(t['P'].astype(np.float32), 70., 5, .6); c = ramp(np.clip(r + .4 * a, 0, 1), (0., '1a5a78'), (.5, '4ac0e8'), (1., 'd8f8ff')); return dict(col=c, rough=np.full(len(r), .12), H=.0006 * a, glow=c * 1.7)
def blackpearl(t): P = t['P'].astype(np.float32); n = t['N']; a = fbm(P, 40., 4, .5); h = .5 + .4 * n[:, 2] + .4 * a; return dict(col=ramp(np.clip(h, 0, 1), (0., '0c1014'), (.4, '1c2a34'), (.7, '3a3450'), (1., '6a8a86')), rough=.10 + .05 * a, metal=.35, H=0 * h)
def raw(k):
    def go(t): r = stuff.gold(None, green=.08)(t); P = t['P'].astype(np.float32); r['H'] = r['H'] + k * fbm(P, 60., 5, .65); return r
    return go
def made():
    # The few that are nobody's limb.
    out = {}
    q = np.linspace(0, 1, 60); a = q * 2 * pi * 2.6; r = .030 + .034 * q; L = np.stack([np.cos(a) * r, 0 * a, np.sin(a) * r], 1); y = np.linspace(-.11, .11, 12); P = np.stack([L + np.array((0, v, 0)) + .003 * np.sin(v * 60 + a * 2)[:, None] * (1, 0, 1) for v in y], 1); m, s = slab(P, .006); out['EelSkin'] = [Part('eelskin', m, s, skinroll, 'x', dense=1.)]
    m, s = tube([(.074 * cos(b), .02, .074 * sin(b)) for b in np.linspace(0, 2 * pi, 25)[:-1]], .0055, 6, closed=True, up=(0, 1, 0)); out['EelSkin'].append(Part('tie', m, s, inside_, 'x', dense=.8))
    m, s = turned([(.001, -.050), (.022, -.044), (.036, -.024), (.040, 0), (.034, .026), (.020, .046), (.009, .058), (.008, .078), (.002, .082)], 20, (0, 0, 0)); out['ColdLight'] = [Part('light', m, s, coldlight, 'x', dense=1.2)]; m, s = tube(curve([(0, 0, .074), (.012, 0, .10), (.004, .014, .126)], 9), [.0085, .007, .006, .0055, .005, .004, .003, .002, .001], 7); out['ColdLight'].append(Part('stalk', m, s, inside_, 'x', dense=.7))
    m, s = turned([(.0008, -.034), (.013, -.0315), (.024, -.024), (.0315, -.0128), (.034, 0), (.0315, .0128), (.024, .024), (.013, .0315), (.0008, .034)], 28, (0, 0, 0)); out['BlackPearl'] = [Part('pearl', m, s, blackpearl, 'x', dense=1.6)]
    rng = np.random.default_rng(4); g = []
    for i, (p0, p1, w) in enumerate((((-.10, 0, .0), (.0, .012, .012), .011), ((0, .012, .012), (.11, -.006, .0), .009), ((0, .012, .012), (.045, .062, .006), .007), ((-.05, .006, .006), (-.075, -.052, .002), .006), ((.055, .003, .006), (.085, .040, .0), .005))):
        p0, p1 = np.array(p0), np.array(p1); k = np.linspace(0, 1, 7); L = p0 + (p1 - p0) * k[:, None] + rng.normal(0, .0045, (7, 3)) * np.sin(k * pi)[:, None]; m, s = tube(L, w * np.array((.9, 1.1, .8, 1.2, .9, .8, .35)) * rng.uniform(.85, 1.15, 7), 7, squash=.45); g.append(Part(f'seam{i}', m, s, raw(.0016), 'x', dense=1.1))
    out['GoldSeam'] = g
    # A petal of the rose window, in its stone.
    sys.path.insert(0, os.path.join(OWN, 'crab')); import chapel; from robed import hemp
    H_, W_ = .27, .080; k = np.linspace(0, 1, 15); half = W_ * np.sin(pi * np.clip(k, 0, 1) ** .72) ** .85; Lx = np.stack([half, 0 * k, k * H_], 1); full = np.concatenate([Lx, (Lx * (-1, 1, 1))[-2:0:-1]]); m, s = tube(full, .0125, 7, closed=True, up=(0, 1, 0), squash=1.4); out['RoseGlass'] = [Part('petalstone', m, s, fine_(chapel.stone, .3), 'x', dense=.8)]
    P = np.stack([np.stack([x * half, 0 * k, k * H_], 1) for x in np.linspace(-1, 1, 9)], 1); m, s = slab(P, .006); out['RoseGlass'].append(Part('petalglass', m, s, fine_(chapel.lancetpane, .42), 'x', dense=1.2))
    # The knotted cord of a Penitent, in a loose coil.
    q = np.linspace(0, 1, 74); a = q * 2 * pi * 2.35; rr = .062 - .020 * q; L = np.stack([np.cos(a) * rr * 1.15, np.sin(a) * rr, .008 + .007 * np.sin(a * 1.9) + .010 * q], 1); tail = L[-1] + np.stack([np.linspace(0, .10, 12)[1:], -.02 * np.sin(np.linspace(0, 3, 11)), np.linspace(0, -.012, 11)], 1); L = np.concatenate([L, tail]); m, s = tube(L, .0062, 7); out['KnottedCord'] = [Part('cord', m, s, hemp, 'x', dense=1., turns=150.)]
    for i, j in enumerate((20, 46, 70, 80, 84)): d = unit(L[min(j + 1, 84)] - L[j - 1]); m, s = turned([(.001, -.013), (.008, -.0095), (.0112, 0), (.008, .0095), (.001, .013)], 9, L[j], d); out['KnottedCord'].append(Part(f'knot{i}', m, s, hemp, 'x', same='knot0' if i else None, dense=.8))
    return out
def fine_(mat, k):
    def go(t): q = dict(t); [q.__setitem__(a, t[a] / k) for a in ('x', 'y', 'w', 'h', 'P', 'q')]; r = dict(mat(q)); r['H'] = r.get('H', 0) * k; return r
    return go


def main(out, bishop, crab, relic, pen, saint, vot, eel):
    os.makedirs(out, exist_ok=True); It = {}
    b = Whole(bishop, dict(Dress='Bishop_Dress')); tr = b.cut('Dress', lambda o, c: np.isin(o, ('Trident', 'TineTip', 'TineButt'))); g, tip, butt = b.B['Trident'][0], b.B['TineTip'][0], b.B['TineButt'][0]; It['TridentProp'] = laid([tr], turn(tip - butt, (0, -1, 0)), (tip * .5 + butt * .5), rest=False)
    hd = b.B['Head'][0]; mi = b.cut('Dress', lambda o, c: (o == 'Head') & (c[:, 2] > hd[2] + .10 * 1.75 * .3)); It['BishopMitre'] = laid([mi])
    c = Whole(crab, dict(Shell='Crab_Shell', Chapel='Crab_Chapel')); fi = c.cut('Shell', lambda o, m: (o == 'FingerR')); ax = c.B['FingerR'][1] - c.B['FingerR'][0]; It['CrusherTip'] = laid([fi], turn(ax, (1, .1, .12)), size=.42); be = c.cut('Chapel', lambda o, m: (o == 'BellBreak1')); It['BellBronze'] = laid([be], turn(c.B['Bell'][1] - c.B['Bell'][0], (0, .6, 1)), size=.62)
    r = Whole(relic, dict(Shell='Relicback_Shell', Vessel='Relicback_Vessel')); cup = r.cut('Vessel', lambda o, m: (o == 'Vessel')); It['RelicCup'] = laid([cup], turn(r.B['Vessel'][1] - r.B['Vessel'][0], (0, 0, -1)), size=.46); cl = r.cut('Shell', lambda o, m: np.isin(o, ('PalmL', 'FingerL', 'ClawTipL'))); It['RelicbackClaw'] = laid([cl], turn(r.B['PalmL'][1] - r.B['PalmL'][0], (1, .1, .05)), size=.8)
    p = Whole(pen, dict(Robe='Penitent_Robe')); st0, st1 = p.B['Staff']; d = unit(st1 - st0); h = lambda m: (m - st0) @ d; ca = p.cut('Robe', lambda o, m: (o == 'Staff') & (h(m) > .635) & (np.linalg.norm(m - st0 - np.outer(h(m), d), axis=1) < .034)); It['PenitentCandle'] = laid([ca], turn(d, (0, 0, 1)), size=1.)
    # The hand of the saint that reaches: one of the pieces the statue breaks into (saint/build.py), the wrist where the wrist broke.
    z = np.load(saint); k = next(i for i, (n, _) in enumerate(json.loads(str(z['about']))) if n == 'StanceReach_Bit_HandR'); ha = dict({q: z[f'{q}{k}'] for q in ('v', 'n', 'f', 't', 'ft')}, mat='Saint_Stone'); It['SaintHand'] = laid([ha], turn(np.linalg.svd(ha['v'] - ha['v'].mean(0), full_matrices=False)[2][0] * -1, (.97, .1, .12)))
    v = Whole(vot, dict(Glass='Votive_Glass')); It['VotiveHeart'] = laid([v.cut('Glass', lambda o, m: o == 'Lamp')]); th = v.cut('Glass', lambda o, m: np.char.startswith(o.astype(str), 'Sway_Thread2_')); q = th['v']; z0 = q[:, 2].max(); u = (z0 - q[:, 2]) / (z0 - q[:, 2].min()); a = u * 2 * pi * 2.4; mid = q - q.mean(0) * (1, 1, 0); cc = np.stack([np.interp(q[:, 2], *(np.array(sorted(zip(np.round(q[:, 2], 3), q[:, k]))).T)) for k in (0, 1)], 1); off = q[:, :2] - np.array((np.interp(u, (0, 1), (q[u < .05, 0].mean(), q[u > .95, 0].mean())), np.interp(u, (0, 1), (q[u < .05, 1].mean(), q[u > .95, 1].mean())))).T; off = np.clip(off, -.01, .01); rr = .055 - .022 * u; th['v'] = np.stack([np.cos(a) * (rr + off[:, 0]), np.sin(a) * (rr + off[:, 0]), .010 + .006 * np.sin(a * 1.7) + off[:, 1]], 1); It['StingingThread'] = laid([th], size=1.3)
    M = made(); parts = [x for L in M.values() for x in L]
    for i, (k, L) in enumerate(M.items()):
        for x in L: x.bone = k
    C = Creature('Spoils', {k: ((0, 0, 0), (0, 0, .1), '') for k in M}, {'Own': (parts, 1024)}); C.paint(); C.export(out, extra={}); w = Whole(f'{out}/Spoils.npz', dict(Own='Spoils_Own'))
    for k in M: It[k] = laid([w.cut('Own', lambda o, m, k=k: o == k)])
    d = {}; about = []
    for k, L in It.items():
        a = np.concatenate([x['v'] for x in L]); print(f'{k:<16} {sum(len(x["f"]) for x in L) * 2:>5} triangles, {np.ptp(a[:, 0]):.2f} x {np.ptp(a[:, 1]):.2f} x {np.ptp(a[:, 2]):.2f} m', L[0]['mat'])
        for j, x in enumerate(L): i = len(about); about.append((k, x['mat'])); d.update({f'{q}{i}': x[q] for q in ('v', 'n', 'f', 't', 'ft')})
    np.savez(f'{out}/items.npz', about=json.dumps(about), **d)
def fbx(out):
    import bpy; bpy.ops.wm.read_factory_settings(use_empty=True); z = np.load(f'{out}/items.npz'); obs = {}
    for i, (name, mat) in enumerate(json.loads(str(z['about']))):
        v, n, f, t, ft = (z[f'{k}{i}'] for k in ('v', 'n', 'f', 't', 'ft')); me = bpy.data.meshes.new(name); me.from_pydata(v.tolist(), [], f.tolist()); uv = me.uv_layers.new(name='UVMap'); uv.data.foreach_set('uv', t[ft].astype(np.float32).ravel()); me.polygons.foreach_set('use_smooth', np.ones(len(f), bool)); me.update(); nn = n / np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-9); me.normals_split_custom_set_from_vertices(nn.tolist()); m = bpy.data.materials.get(mat) or bpy.data.materials.new(mat); me.materials.append(m); o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o); obs.setdefault(name, []).append(o)
    bpy.ops.object.select_all(action='SELECT'); bpy.ops.export_scene.fbx(filepath=f'{out}/Spoils.fbx', object_types={'MESH'}, bake_space_transform=True, add_leaf_bones=False, bake_anim=False, apply_scale_options='FBX_SCALE_ALL', mesh_smooth_type='OFF', path_mode='STRIP', axis_forward='-Z', axis_up='Y'); print('Spoils.fbx', os.path.getsize(f'{out}/Spoils.fbx') // 1000, 'kB', len(obs), 'things')
if __name__ == '__main__': main(*sys.argv[1:]); fbx(sys.argv[1])
