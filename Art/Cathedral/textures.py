# Drowned Cathedral surface textures: a tileable albedo and normal map (512 px) per textured entry of palette.json, and the
# water's two maps. Procedural and seeded: a rerun gives the same pixels. Run from the project root:
#   blender -b --factory-startup -P Art/Cathedral/textures.py -- .        (or: python Art/Cathedral/textures.py -- .  with bpy)
import os, sys, json
here = os.path.dirname(os.path.abspath(__file__))
exec(compile(open(os.path.join(here, '../ArtPass/kit.py')).read(), 'kit', 'exec'))
N = 512
OUT = os.path.join(ROOT, 'Assets/Resources/World/Cathedral/Textures'); os.makedirs(OUT, exist_ok=True)
PALETTE = {k: v for k, v in json.load(open(os.path.join(here, 'palette.json'))).items() if not k.startswith('_')}
yy, xx = np.mgrid[0:N, 0:N] / N
def rgb(h): return np.array([int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)])
def unit(a): return (a - a.min()) / (np.ptp(a) + 1e-6)
def tint(v, base, spread):
    v = (unit(v) - .5) * 2 * spread; c = rgb(base)
    return np.clip(np.where(v[..., None] < 0, c * (1 + v[..., None]), c + (1 - c) * v[..., None] * .35), 0, 1)
def mix(a, h, k): return a * (1 - k[..., None]) + rgb(h) * k[..., None]
def ashlar(s):      # dressed blocks, salt bloom high on the faces, weed in the joints
    row = np.floor(yy * 4); cx = (xx * 2 + row % 2 * .5) % 1; cy = (yy * 4) % 1
    joint = np.clip(1 - np.minimum(np.minimum(cx, 1 - cx) * 2, np.minimum(cy, 1 - cy)) / .045, 0, 1)
    tone = (np.sin((row * 7 + np.floor(xx * 2 + row % 2 * .5) % 2 * 3 + s) * 12.99) * 437.5) % 1
    wear = periodic(N, 14, seed=s); grit = periodic(N, 120, seed=s + 1)
    return tone * .35 + wear * .45 + grit * .2 - joint * .5, wear * .5 + grit * .2 - joint * .8, 5, joint
def marble(s):      # slabs crossed by thin veins, polished by the water
    w = periodic(N, 5, seed=s); f = periodic(N, 24, seed=s + 1)
    vein = np.clip(1 - np.abs(np.sin((xx + yy + w * 1.3) * 2 * pi * 2)) * 9, 0, 1)
    return w * .5 + f * .25 - vein * .45, f * .3 - vein * .3, 2, vein * 0
def algae(s):
    d1, d2, _ = cells(N, 220, seed=s); m = unit(d2 - d1); f = periodic(N, 60, (1, 3), seed=s + 1)
    return m * .5 + f * .5, m * .7 + f * .3, 7, m * 0
def barnacle(s):
    d1, d2, i = cells(N, 260, seed=s); r = d1 / d1.max(); ring = np.exp(-((r - .42) / .16) ** 2)
    return ring * .7 + periodic(N, 90, seed=s) * .3, ring, 8, ring * 0
def verdigris(s):   # cast metal, green where it has stood wet
    p = periodic(N, 9, seed=s); g = periodic(N, 90, seed=s + 1)
    return p * .6 + g * .4, p * .4 + g * .5, 3, np.clip((p - .55) * 4, 0, 1) * .7
def timber(s):
    warp = periodic(N, 3, (8, 1), seed=s); grain = np.sin((xx * 22 + warp * 1.6) * 2 * pi) * .5 + .5
    crack = np.clip(1 - np.abs(((xx * 3 + warp * .4) % 1) - .5) * 50, 0, 1)
    return grain * .4 + periodic(N, 110, (14, 1), seed=s + 1) * .5 - crack * .5, grain * .5 - crack, 4, crack * 0
stain = {'ashlar': '43553f', 'verdigris': '2f4a44'}
for i, (name, p) in enumerate(PALETTE.items()):
    if not p['texture'] or [a for a in sys.argv if a.startswith('only=')] and 'only=' + name not in sys.argv: continue
    v, h, strength, k = globals()[p['texture']](211 + i * 19)
    col = tint(v, p['hex'], .45)
    if p['texture'] in stain: col = mix(col, stain[p['texture']], np.clip(k, 0, 1) * .75)
    save_png(col, os.path.join(OUT, name + '.png')); save_png(normal_from(unit(h), strength), os.path.join(OUT, name + '_N.png'))
    print('CATHEDRAL TEX', name)
if any(a.startswith('only=') for a in sys.argv): sys.exit()
w = periodic(N, 7, seed=5) * .6 + periodic(N, 18, seed=6) * .4
save_png(np.clip(rgb('2c5d63') * (.82 + .36 * unit(w))[..., None], 0, 1), os.path.join(OUT, 'Water.png'))
save_png(normal_from(unit(w), 9), os.path.join(OUT, 'Water_N.png'))
