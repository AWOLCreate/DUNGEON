# Hollowdeep surface textures: a tileable albedo and normal map (512 px) for every textured entry in palette.json.
# Run from the project root:
#   blender -b --factory-startup -P Art/PhaseX/Hollowdeep/textures.py -- .
# Writes Assets/Resources/World/Hollowdeep/Textures/<Material>.png and <Material>_N.png. Procedural and seeded:
# a rerun gives the same pixels. The colour comes from the palette, the recipe only gives pattern and relief,
# so changing a hex in palette.json and rerunning this repaints the material.
import os, json
here = os.path.dirname(os.path.abspath(__file__))
exec(compile(open(os.path.join(here, '../../ArtPass/kit.py')).read(), 'kit', 'exec'))

N = 512
OUT = os.path.join(ROOT, 'Assets', 'Resources', 'World', 'Hollowdeep', 'Textures')
os.makedirs(OUT, exist_ok=True)
PALETTE = {k: v for k, v in json.load(open(os.path.join(here, 'palette.json'))).items() if not k.startswith('_')}
yy, xx = np.mgrid[0:N, 0:N] / N

def rgb(h):
    return np.array([int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)])

def tint(value, base, spread=.55, warm=0.0, seed=0):
    """Paint a 0..1 value pattern in the palette colour: value .5 lands on the palette colour itself, the ends go
    spread darker or lighter. warm shifts some patches toward red-brown (rust, stain) or back."""
    c = rgb(base)
    v = (value - .5) * 2 * spread
    out = np.where(v[..., None] < 0, c * (1 + v[..., None]), c + (1 - c) * v[..., None] * .3)
    if warm:
        patch = periodic(N, 6, seed=seed + 90)
        out = out * (1 + warm * (patch[..., None] - .5) * np.array([.5, 0, -.5]))
    return np.clip(out, 0, 1)

# ------------------------------------------------------------------ recipes: (value 0..1, height 0..1, strength)
def rock(seed):
    # Blasted mine rock: broad fractured facets, strata running across, drill-steel scores and grit.
    d1, d2, idx = cells(N, 34, seed=seed)
    facet = (np.sin(idx * 7.13) * 43758.5) % 1
    crack = np.clip(1 - (d2 - d1) / 2.2, 0, 1) * (periodic(N, 5, seed=seed + 5) > .45)
    strata = periodic(N, 3, (1, 9), power=1.4, seed=seed + 1)
    grit = periodic(N, 140, seed=seed + 2)
    broad = periodic(N, 8, seed=seed + 3)
    score = np.clip(1 - np.abs(((xx * 5 + broad * .6) % 1) - .5) * 28, 0, 1) * (periodic(N, 3, seed=seed + 4) > .62)
    h = broad * .5 + facet * .3 + strata * .25 + grit * .12 - crack * .3 - score * .2
    v = broad * .4 + facet * .15 + strata * .3 + grit * .2 - crack * .35 - score * .15
    return v, h, 10

def rubble(seed):
    # Packed broken stone with dark dust between the pieces.
    d1, d2, idx = cells(N, 70, seed=seed)
    edge = np.clip((d2 - d1) / 7, 0, 1)
    tone = (np.sin(idx * 12.9898) * 43758.5453) % 1
    grit = periodic(N, 120, seed=seed + 1)
    h = np.sqrt(edge) * .75 + grit * .25
    v = (tone * .5 + grit * .3 + .2) * (.3 + .7 * np.sqrt(edge))
    return v, h, 6

def timber(seed):
    # Rough-sawn pit timber: grain along v, checks (drying cracks), adze marks, grime toward the ends.
    warp = periodic(N, 3, (8, 1), seed=seed)
    grain = np.sin((xx * 22 + warp * 1.6) * 2 * pi) * .5 + .5
    fine = periodic(N, 110, (14, 1), seed=seed + 1)
    check = np.clip(1 - np.abs(((xx * 3 + warp * .35) % 1) - .5) * 60, 0, 1) * (periodic(N, 2, (1, 3), seed=seed + 2) > .55)
    adze = np.clip(np.sin(yy * N / 9 + periodic(N, 20, seed=seed + 3) * 4) * .5 + .5, 0, 1) * .25
    grime = periodic(N, 4, seed=seed + 4)
    h = grain * .4 + fine * .35 + adze - check * .9
    v = grain * .35 + fine * .35 + grime * .3 - check * .6
    return v, h, 4

def iron(seed):
    # Wrought iron: hammer dimples, mill scale, rust bloom in the low spots.
    hammer = cells(N, 90, seed=seed)[0]; hammer = hammer / hammer.max()
    scale = periodic(N, 40, seed=seed + 1)
    h = hammer * .55 + scale * .3 + periodic(N, 160, seed=seed + 2) * .15
    v = scale * .5 + hammer * .3 + .2
    return v, h, 4

def copper(seed):
    # Native copper and worked copper: bright where rubbed, green-brown where it has sat in the damp.
    knob = periodic(N, 12, seed=seed)
    fine = periodic(N, 120, seed=seed + 1)
    h = knob * .7 + fine * .3
    v = knob * .6 + fine * .4
    return v, h, 5

def ashlar(seed):
    # The ancient builders' dressed stone: tight courses, fine joints, faint tooling.
    course = (np.abs(((yy * 4) % 1) - .5) > .488)
    joint = (np.abs(((xx * 2 + np.floor(yy * 4) * .5) % 1) - .5) > .492)
    tool = periodic(N, 60, (1, 6), seed=seed) * .3 + periodic(N, 10, seed=seed + 1) * .7
    gap = (course | joint).astype(float)
    h = tool * .6 + .4 - gap * .8
    v = tool * .8 + .2 - gap * .5
    return v, h, 3

def rope(seed):
    twist = np.sin((xx * 10 + yy * 10) * 2 * pi) * .5 + .5
    fibre = periodic(N, 160, (1, 10), seed=seed)
    h = twist * .7 + fibre * .3
    return twist * .5 + fibre * .5, h, 4

RECIPES = {'rock': rock, 'rubble': rubble, 'timber': timber, 'iron': iron, 'copper': copper, 'ashlar': ashlar, 'rope': rope}

for i, (name, p) in enumerate(PALETTE.items()):
    recipe = p.get('texture')
    if not recipe: continue
    v, h, strength = RECIPES[recipe](101 + i * 17)
    v = (v - v.min()) / (np.ptp(v) + 1e-6); h = (h - h.min()) / (np.ptp(h) + 1e-6)
    col = tint(v, p['hex'], .6 if recipe in ('rock', 'rubble') else .35 if recipe == 'copper' else .5)
    if recipe == 'iron':
        rust = np.clip((periodic(N, 9, seed=i) - .6) * 3.5, 0, 1) * (1 - h) ** .5
        col = col * (1 - rust[..., None]) + tint(v, '6a3418', .4) * rust[..., None]
    if recipe == 'copper':
        damp = np.clip((periodic(N, 7, seed=i + 5) - .55) * 3, 0, 1) * (1 - h)
        col = col * (1 - damp[..., None] * .8) + tint(v, '4f6b52', .3) * damp[..., None] * .8
    if recipe == 'timber':
        col = col * (1 - .25 * np.clip(periodic(N, 3, seed=i + 7) - .5, 0, 1)[..., None])
    save_png(col, os.path.join(OUT, name + '.png'))
    save_png(normal_from(h, strength), os.path.join(OUT, name + '_N.png'))
    print('HD TEX', name, recipe)
