"""The weapons as they stand in the project now: every held prefab's visible mesh, in Unity's own model space.
Used to keep length, held point, handle thickness and edge side, and for before/after pictures."""
import re, os, glob, pickle, numpy as np, xxhash
import fbx
ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', '..'))
RES = ROOT + '/Assets/Resources/'

PREFABS = {**{n: f'Starter/{n}Model' for n in '''ApprenticeStaff IronBattleaxe IronBroadsword IronDagger IronDirk IronGlaive IronGreataxe
IronGreatsword IronHalberd IronKatana IronLongsword IronMace IronRapier IronSabre IronScimitar IronShortsword IronSpear IronSword
IronWarhammer PilgrimsScepter WoodenBow WoodenShield IronArrow'''.split()},
    **{n: f'Loadout/{n}Model' for n in 'BastardSword Battleaxe Dagger Greatsword Longbow Mace Spear Staff Symbol Ward Warhammer Arrow'.split()},
    **{n: f'Loadout/Conduits/{n}Model' for n in 'ArchmageStaff Chime Emberbrand Gauntlet Greatstaff Grimoire OakheartStaff Orb Relic StormSpear Talisman Wand'.split()},
    **{n: f'Loadout/Greatswords/{n}Model' for n in ('ColossalBlade', 'Zweihander')},
    **{n: f'Loadout/Shields/{n}Model' for n in ('Greatshield', 'TowerShield')},
    **{n: f'Loadout/Exotic/{n}Model' for n in ('MirroredBuckler', 'BoneScythe')},
    **{n: f'Loadout/Fist/{n}Model' for n in ('Claws', 'Cestus')}, **{n: f'Loadout/Ranged/{n}Model' for n in ('HeavyCrossbow', 'Bolt')},
    **{n: f'World/Hollowdeep/Tools/{n}Model' for n in ('PickBasic', 'PickReinforced', 'PickAdvanced')},
    'Wayfarer': 'Loadout/Wayfarer', 'ShepherdsTrident': 'World/Cathedral/Creatures/ShepherdsTridentModel'}


def guids():
    c = '/tmp/guids.pkl'
    if os.path.exists(c):
        return pickle.load(open(c, 'rb'))
    g = {}
    for d, _, fs in os.walk(ROOT + '/Assets'):
        for f in fs:
            if f.endswith('.meta'):
                m = re.search(r'guid: (\w+)', open(os.path.join(d, f), errors='ignore').read(200))
                if m:
                    g[m[1]] = os.path.join(d, f)[:-5]
    pickle.dump(g, open(c, 'wb'))
    return g


def fileid(name, kind='Mesh', nth=0):
    """The number Unity gives a sub-asset of an imported model (fileIdsGeneration 2)."""
    h = xxhash.xxh64_intdigest(f'Type:{kind}->{name}{nth}'.encode())
    return h - (1 << 64) if h >> 63 else h


def unity_asset(path):
    t = open(path).read(); n = int(re.search(r'm_VertexCount: (\d+)', t)[1])
    ib = np.frombuffer(bytes.fromhex(re.search(r'm_IndexBuffer: (\w+)', t)[1]), '<u4' if re.search(r'm_IndexFormat: 1', t) else '<u2')
    raw = bytes.fromhex(re.search(r'_typelessdata: (\w+)', t)[1]); ch = re.findall(r'- stream: (\d+)\s+offset: (\d+)\s+format: (\d+)\s+dimension: (\d+)', t)
    size = [4, 2, 1, 1, 2, 2, 1, 1, 2, 2, 4, 4]
    stride = sum(size[int(f)] * (int(d) & 15) for s, o, f, d in ch if s == '0')
    return np.frombuffer(raw, 'u1')[:n * stride].reshape(n, stride)[:, :12].copy().view('<f4').astype(float), ib.reshape(-1, 3).astype(int)


def prim(kind):
    import trimesh
    if kind == 10202:
        m = trimesh.creation.box((1, 1, 1))
    elif kind == 10207:
        m = trimesh.creation.icosphere(2, .5)
    else:
        m = trimesh.creation.cylinder(.5, 2, 24); m.vertices = m.vertices[:, [0, 2, 1]]
    return np.array(m.vertices), np.array(m.faces)


def quat(q):
    x, y, z, w = q
    return np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)], [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)], [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]])


_f = {}
def load(name):
    g = guids(); t = open(RES + PREFABS[name] + '.prefab').read(); docs = {}
    for k, i, body in re.findall(r'--- !u!(\d+) &(-?\d+)\n(.*?)(?=\n--- |\Z)', t, re.S):
        docs[i] = (k, body)
    vec = lambda b, k: [float(x) for x in re.search(k + r': \{x: (\S+), y: (\S+), z: (\S+?)(?:, w: (\S+))?\}', b).groups() if x]
    tr = {re.search(r'm_GameObject: \{fileID: (\d+)', b)[1]: (i, b) for i, (k, b) in docs.items() if k == '4'}

    def world(i):
        b = docs[i][1]; M = np.eye(4); M[:3, :3] = quat(vec(b, 'm_LocalRotation')) @ np.diag(vec(b, 'm_LocalScale')); M[:3, 3] = vec(b, 'm_LocalPosition')
        f = re.search(r'm_Father: \{fileID: (\d+)', b)[1]
        return M if f == '0' else world(f) @ M
    V, F, o = [], [], 0
    for i, (k, b) in docs.items():
        if k != '33':
            continue
        go = re.search(r'm_GameObject: \{fileID: (\d+)', b)[1]
        if 'm_Name: LOD1' in docs[go][1]:
            continue
        fid, gu = re.search(r'm_Mesh: \{fileID: (-?\d+), guid: (\w+)', b).groups()
        if gu.startswith('0000'):
            v, f = prim(int(fid))
        else:
            p = g[gu]
            if p.endswith('.asset'):
                v, f = unity_asset(p)
            else:
                if p not in _f:
                    _f[p] = fbx.meshes(p)
                ms, r = _f[p]; m = next(m for m in ms if fileid(m['name']) == int(fid) or fileid(m['name'].replace('.', '_')) == int(fid)); v = m['v'].copy()
                u = next(q.props[4] for q in r.get('GlobalSettings').get('Properties70').kids if q.props[0] == 'UnitScaleFactor') / 100
                s = np.array(m['tr'].get('Lcl Scaling', [1, 1, 1]), float)
                v = v * u * (s if abs(s[0] - 1) > .01 and abs(u - 1) > .01 else 1); v[:, 0] *= -1; f = m['f'][:, ::-1]
        M = world(tr[go][0]); V.append(v @ M[:3, :3].T + M[:3, 3]); F.append(f + o); o += len(v)
    return np.concatenate(V), np.concatenate(F)


def seats():
    """GripSeat's table: held point, own turn, half-thickness right and left."""
    t = open(ROOT + '/Assets/Scripts/WeaponHold.cs', encoding='utf8').read(); out = {}
    for n, a in re.findall(r'\["(\w+)"\]=new\(([^)]*)\)', t):
        q = [float(x.strip().rstrip('f')) for x in a.split(',') if re.match(r'^\s*-?[\d.]+f?\s*$', x)]
        out[n[:-5] if n.endswith('Model') else n] = dict(core=np.array(q[:3]), turn=q[3:6], right=q[6], left=q[7], apart=q[8])
    return out


def euler(x, y, z):
    """Unity's Quaternion.Euler as a matrix."""
    x, y, z = np.radians([x, y, z]); c, s = np.cos, np.sin
    X = np.array([[1, 0, 0], [0, c(x), -s(x)], [0, s(x), c(x)]]); Y = np.array([[c(y), 0, s(y)], [0, 1, 0], [-s(y), 0, c(y)]]); Z = np.array([[c(z), -s(z), 0], [s(z), c(z), 0], [0, 0, 1]])
    return Y @ X @ Z


def seated(name):
    """The old model in the frame it is held in: its own turn taken off, the held point at the origin."""
    v, f = load(name); s = seats().get(name)
    return ((v - s['core']) @ euler(*s['turn']).T if s else v), f, s
