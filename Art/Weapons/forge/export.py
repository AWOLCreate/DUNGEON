"""Puts a finished weapon into the project: model, three textures, material, prefab and icon. Keeps the guids, so everything that already points
at the weapon goes on pointing at it."""
import os, re, uuid, hashlib, numpy as np, cv2
import fbx, held
from noise import srgb
ART = held.ROOT + '/Assets/WeaponArt/'


def guid(*k): return hashlib.md5(('dungeon forge ' + ' '.join(k)).encode()).hexdigest()
def model_space(m, seat):
    """From the held frame back to the model's own (its seat in the hand undone), then to the file's axes (x turned about)."""
    v, n = m['v'], m['n']
    if seat: R = held.euler(*seat['turn']); v, n = v @ R + seat['core'], n @ R
    k = np.array((-1., 1, 1)); return dict(v=v * k, n=n * k, t=m['t'], f=m['f'][:, ::-1])


def eight(x): return (np.clip(x, 0, 1) * 255 + .5).astype(np.uint8)
def textures(w, folder, name):
    M = w.maps; j = [cv2.IMWRITE_JPEG_QUALITY, 93, cv2.IMWRITE_JPEG_SAMPLING_FACTOR, cv2.IMWRITE_JPEG_SAMPLING_FACTOR_444]; cv2.imwrite(f'{folder}/{name}_Base.jpg', eight(srgb(M['col']))[..., ::-1], j); cv2.imwrite(f'{folder}/{name}_Normal.jpg', eight(M['ts'] * .5 + .5)[..., ::-1], j)
    half = lambda x: cv2.resize(x, None, fx=.5, fy=.5, interpolation=cv2.INTER_AREA); q = lambda x: np.round(eight(half(x)) / 4.) * 4; q3 = np.dstack([np.zeros_like(half(M['rough'])), q(M['ao']), q(M['metal']), q(1 - M['rough'])]); cv2.imwrite(f'{folder}/{name}_Mask.png', np.clip(q3, 0, 255).astype(np.uint8), [cv2.IMWRITE_PNG_COMPRESSION, 9])
    lit = M['glow'].max() > .02
    if lit: g = M['glow']; top = float(np.percentile(g.max(2)[g.max(2) > .02], 99)); cv2.imwrite(f'{folder}/{name}_Glow.jpg', eight(srgb(half(g) / top))[..., ::-1], [cv2.IMWRITE_JPEG_QUALITY, 92]); return top
    return 0


def metas(folder, name, glow):
    """Import settings: the project's own, copied from what this weapon had (or from the Iron Sword's)."""
    like = ART + 'IronSword/IronSword'; read = lambda *ps: next(open(p).read() for p in ps if os.path.exists(p)); new = lambda t, tag: re.sub(r'guid: \w+', 'guid: ' + guid(name, tag), t, count=1); had = os.path.exists(f'{folder}/{name}.fbx.meta')
    for tag in ('Base', 'Normal', 'Mask', 'Glow'):
        if tag == 'Glow' and not glow: continue
        ext = 'png' if tag == 'Mask' else 'jpg'; old = f'{folder}/{name}_{tag}.png.meta'; new_ = f'{folder}/{name}_{tag}.{ext}.meta'
        if os.path.exists(new_): t = open(new_).read()
        elif os.path.exists(old): t = open(old).read()
        else: src = 'Base' if tag == 'Glow' else tag; t = new(read(f'{like}_{src}.{ext}.meta', f'{like}_{src}.png.meta'), tag)
        t = re.sub(r'(buildTarget: DefaultTexturePlatform\n\s+maxTextureSize: )\d+', r'\g<1>' + ('2048' if tag in ('Base', 'Normal') else '1024'), t); t = re.sub(r'aniso: \d+', 'aniso: 4', t); t = re.sub(r'(DefaultTexturePlatform(?:\n.*){4}\n\s+compressionQuality: )\d+', r'\g<1>100', t)
        if ext == 'jpg':
            for q in (old, old[:-5]):
                if os.path.exists(q): os.remove(q)
        open(new_, 'w', newline='\n').write(t)
    if not had: open(f'{folder}/{name}.fbx.meta', 'w', newline='\n').write(new(open(like + '.fbx.meta').read(), 'fbx'))
    if not os.path.exists(f'{folder}/{name}.mat'): t = open(like + '.mat').read().replace('m_Name: IronSword', 'm_Name: ' + name); [t := t.replace(id_of(f'{like}_{tag}.{e}.meta'), id_of(f'{folder}/{name}_{tag}.{e}.meta')) for tag, e in (('Base', 'jpg'), ('Normal', 'jpg'), ('Mask', 'png'))]; open(f'{folder}/{name}.mat', 'w', newline='\n').write(t); open(f'{folder}/{name}.mat.meta', 'w', newline='\n').write(new(open(like + '.mat.meta').read(), 'mat'))
    if not os.path.exists(folder + '.meta'): open(folder + '.meta', 'w', newline='\n').write(f'fileFormatVersion: 2\nguid: {guid(name, "folder")}\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {{}}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n')
    m = open(f'{folder}/{name}.mat').read()
    if glow:
        gid = id_of(f'{folder}/{name}_Glow.jpg.meta'); m = re.sub(r'(- _EmissionMap:\n\s+m_Texture: )\{[^}]*\}', r'\g<1>{fileID: 2800000, guid: ' + gid + ', type: 3}', m); m = re.sub(r'- _EmissionColor: .*', f'- _EmissionColor: {{r: {glow:.3f}, g: {glow:.3f}, b: {glow:.3f}, a: 1}}', m); m = m if '- _EMISSION' in m else m.replace('  - _METALLICSPECGLOSSMAP', '  - _EMISSION\n  - _METALLICSPECGLOSSMAP'); m = re.sub(r'm_LightmapFlags: \d', 'm_LightmapFlags: 2', m)
    else: m = m.replace('  - _EMISSION\n', ''); m = re.sub(r'(- _EmissionMap:\n\s+m_Texture: )\{[^}]*\}', r'\g<1>{fileID: 0}', m); m = re.sub(r'- _EmissionColor: .*', '- _EmissionColor: {r: 0, g: 0, b: 0, a: 1}', m)
    open(f'{folder}/{name}.mat', 'w', newline='\n').write(m)
def id_of(meta): return re.search(r'guid: (\w+)', open(meta).read())[1]


def prefab(name, folder, m0):
    """The held prefab shows the new model. One that already did needs only its measure; one built of blocks gets a plain root with both levels."""
    path = held.RES + held.PREFABS[name] + '.prefab'; t = open(path).read(); lo, hi = m0['v'].min(0), m0['v'].max(0); c = (lo + hi) / 2 * (-1, 1, 1); fid, mid = id_of(f'{folder}/{name}.fbx.meta'), id_of(f'{folder}/{name}.mat.meta'); child = 'm_Name: Remade' in t
    if fid in t and not child:
        t = re.sub(r'm_LocalReferencePoint: \{.*\}', 'm_LocalReferencePoint: {x: %.7g, y: %.7g, z: %.7g}' % tuple(c), t); t = re.sub(r'm_Size: \S+', 'm_Size: %.7g' % np.ptp(np.stack([lo, hi]), axis=0).max(), t)
    else:
        root = next(re.search(r'm_GameObject: \{fileID: (-?\d+)', b)[1] for b in re.findall(r'--- !u!4 &-?\d+\n(.*?)(?=\n--- |\Z)', t, re.S) if 'm_Father: {fileID: 0}' in b); rootT = next(i for i, b in re.findall(r'--- !u!4 &(-?\d+)\n(.*?)(?=\n--- |\Z)', t, re.S) if 'm_Father: {fileID: 0}' in b); nm = re.search(r'--- !u!1 &' + root + r'\n.*?m_Name: (.*?)\n', t, re.S)[1]
        s = open(held.RES + held.PREFABS['IronSword'] + '.prefab').read(); a = lambda k: str(int(guid(name, k)[:15], 16)); ids = {'7904835608660753350': a('lod go'), '4288183346436802019': a('lod t'), '6462275913059030604': a('lod f'), '6944178415689862927': a('lod r'), '7943154629169127456': root, '1939049907518399747': rootT, '4278690962461651118': a('f'), '1448626382350433016': a('r'), '3595735634019360676': a('g')}
        for x, y in ids.items(): s = s.replace(x, y)
        sw = ART + 'IronSword/IronSword'; s = s.replace(id_of(sw + '.fbx.meta'), fid).replace(id_of(sw + '.mat.meta'), mid).replace(str(held.fileid('IronSword_LOD1')), str(held.fileid(name + '_LOD1'))).replace(str(held.fileid('IronSword')), str(held.fileid(name))).replace('m_Name: IronSwordModel', 'm_Name: ' + nm); s = re.sub(r'm_LocalReferencePoint: \{.*\}', 'm_LocalReferencePoint: {x: %.7g, y: %.7g, z: %.7g}' % tuple(c), s); t = re.sub(r'm_Size: \S+', 'm_Size: %.7g' % np.ptp(np.stack([lo, hi]), axis=0).max(), s)
    open(path, 'w', newline='\n').write(t)


def icon(name, im):
    """The bag's picture: 128 square, seen-through ground, in the project's own texture asset."""
    path = held.RES + held.PREFABS[name].replace('Model', '') + 'Icon.asset'; path = path if os.path.exists(path) else None; return path


def put(w, name=None, seat=None):
    import smith; name = name or w.name; folder = ART + name; os.makedirs(folder, exist_ok=True); own = smith.ARMS.get(name, {}).get('own'); seat = {} if own else held.seats().get(name) if seat is None else seat; a, b = (model_space({**m, 'v': m['v'] + np.array(own or (0, 0, 0))}, seat) for m in w.lod); fbx.write(f'{folder}/{name}.fbx', [(name, a), (name + '_LOD1', b)]); glow = textures(w, folder, name); metas(folder, name, glow); prefab(name, folder, a); return folder


def readback(name):
    """Opens the written file again and compares it with the prefab's numbers."""
    ms, _ = fbx.meshes(f'{ART}{name}/{name}.fbx'); v, f = held.load(name); return [(m['name'], len(m['f'])) for m in ms], v.min(0), v.max(0)
