# Art pass: tileable surface textures (albedo + normal, 512 px) for the camp and later the dungeon. Run:
#   blender -b --factory-startup -P textures.py -- <repo root>
# Writes Assets/Resources/Art/Textures/<Name>.png and <Name>_N.png. Everything is procedural and seeded,
# so a rerun gives the same pixels.
import os
here = os.path.dirname(os.path.abspath(__file__))
exec(compile(open(os.path.join(here, 'kit.py')).read(), 'kit', 'exec'))

N = 512
OUT = os.path.join(ROOT, 'Assets', 'Resources', 'Art', 'Textures')
os.makedirs(OUT, exist_ok=True)
yy, xx = np.mgrid[0:N, 0:N] / N

def emit(name, rgb, height, strength):
    save_png(rgb, os.path.join(OUT, name + '.png'))
    save_png(normal_from(height, strength), os.path.join(OUT, name + '_N.png'))
    print('TEX', name)

def shade(rgb, h, amount=.35):
    return rgb * (1 - amount + amount * h[..., None] * 1.6)

# Sawn wood: grain runs along v (image rows top to bottom), with plank seams every quarter.
warp = periodic(N, 3, (6, 1), seed=1)
grain = np.sin((xx * 30 + warp * 1.4) * 2 * pi) * .5 + .5
fine = periodic(N, 90, (12, 1), seed=2)
seam = (np.abs(((xx * 4) % 1) - .5) > .485).astype(float)
h = grain * .45 + fine * .45 - seam * .6 + periodic(N, 10, seed=3) * .2
emit('Wood', shade(ramp(grain * .6 + fine * .4, (0, '4a2e1a'), (.5, '7a5032'), (1, 'a2744a')), h) * (1 - seam[..., None] * .55), h, 3)

# Weathered dark wood for posts and frames.
dark = ramp(grain * .5 + fine * .5, (0, '2a1a10'), (.6, '4b3220'), (1, '6a4a30'))
emit('DarkWood', shade(dark, h), h, 3)

# Bark: deep vertical ridges.
ridges = periodic(N, 22, (7, 1), power=1.3, seed=4)
cracks = np.clip((ridges - .35) * 3, 0, 1)
h = cracks * .8 + periodic(N, 60, seed=5) * .2
emit('Bark', shade(ramp(h, (0, '1c140e'), (.45, '3e2c1f'), (.8, '5d4734'), (1, '74614c')), h, .2), h, 6)

# Cut log end grain is not worth a texture; stone instead: rounded cobbles with mortar.
d1, d2, idx = cells(N, 26, seed=6)
edge = np.clip((d2 - d1) / 10, 0, 1)
tint = (np.sin(idx * 12.9898) * 43758.5453) % 1
h = np.sqrt(edge) * .8 + periodic(N, 50, seed=7) * .2
col = ramp(tint * .5 + periodic(N, 30, seed=8) * .5, (0, '55534d'), (.5, '77746b'), (1, '8f8a7d'))
emit('Stone', shade(col, h) * (.35 + .65 * np.sqrt(edge))[..., None], h, 5)

# Smooth carved stone (lectern, plinths): low-contrast mottling.
h = periodic(N, 14, seed=9) * .6 + periodic(N, 80, seed=10) * .4
emit('CarvedStone', ramp(h, (0, '6b675e'), (1, '9a958a')), h, 1.5)

# Canvas: plain weave.
weave = (np.sin(xx * N * pi / 2) * np.sin(yy * N * pi / 2)) * .5 + .5
blot = periodic(N, 5, seed=11)
h = weave * .5 + periodic(N, 40, seed=12) * .5
emit('Canvas', shade(ramp(blot * .7 + weave * .3, (0, '8e7f62'), (.6, 'b3a37f'), (1, 'c9b993')), h, .25), h, 2)

# Red cloth for banners and bands.
emit('RedCloth', shade(ramp(blot * .6 + weave * .4, (0, '4d0f0c'), (1, '962a1e')), h, .3), h, 2)

# Iron: dark, hammered, a little rust.
hammer = cells(N, 60, seed=13)[0]
hammer = hammer / hammer.max()
rust = np.clip((periodic(N, 9, seed=14) - .62) * 4, 0, 1)
h = hammer * .5 + periodic(N, 120, seed=15) * .5
col = ramp(h, (0, '33353a'), (1, '5d6068')) * (1 - rust[..., None]) + ramp(periodic(N, 50, seed=16), (0, '5a2d17'), (1, '8a4a24')) * rust[..., None]
emit('Iron', col, h, 2)

# Brass.
emit('Brass', ramp(h * .7 + blot * .3, (0, '7a5424'), (.6, 'b88a3e'), (1, 'e0b863')), h, 1.5)

# Straw: thin streaks along v, bound in bundles.
streak = periodic(N, 150, (18, 1), power=1.1, seed=17)
h = streak
emit('Straw', shade(ramp(streak, (0, '6e5525'), (.5, 'b79a52'), (1, 'e3c97d')), streak, .3), h, 4)

# Rope: diagonal twist.
twist = np.sin((xx * 8 + yy * 8) * 2 * pi) * .5 + .5
h = twist * .7 + periodic(N, 80, seed=18) * .3
emit('Rope', shade(ramp(h, (0, '5c4a30'), (1, 'a68c62')), h, .4), h, 4)

# Parchment.
h = periodic(N, 6, seed=19) * .7 + periodic(N, 90, seed=20) * .3
emit('Parchment', ramp(h, (0, 'b9a57c'), (.5, 'd8c69d'), (1, 'eadcb6')), h, .6)

# Leather (book covers, straps): pebbled.
peb = cells(N, 400, seed=21)[0]; peb = peb / peb.max()
h = peb * .6 + periodic(N, 8, seed=22) * .4
emit('Leather', shade(ramp(h, (0, '3c2416'), (1, '6e4428')), h, .3), h, 2)
emit('BlueLeather', shade(ramp(h, (0, '162138'), (1, '304a7a')), h, .3), h, 2)

# Camp ground: packed earth with grass patches and pebbles. Meant to repeat every 4 m.
patch = periodic(N, 4, power=2, seed=23)
grassy = np.clip((patch - .55) * 2.5, 0, 1) * (.55 + .45 * periodic(N, 60, seed=29))
blades = periodic(N, 200, seed=24)
peb_d = cells(N, 90, seed=25)[0]
pebble = np.clip(1 - peb_d / 4.5, 0, 1)
dirt = ramp(periodic(N, 30, seed=26) * .6 + blades * .4, (0, '3b2e22'), (.5, '5a4733'), (1, '6f5a42'))
grass = ramp(blades * .7 + patch * .3, (0, '2f3a1c'), (.5, '4f5e2a'), (1, '6d7a3a'))
col = dirt * (1 - grassy[..., None]) + grass * grassy[..., None]
col = col * (1 - pebble[..., None]) + ramp(blades, (0, '6a665e'), (1, '9a958a')) * pebble[..., None]
h = periodic(N, 30, seed=27) * .5 + blades * grassy * .3 + pebble * .5
emit('Ground', col, h, 3)

# Ash bed under a fire.
h = periodic(N, 40, seed=28)
emit('Ash', ramp(h, (0, '141210'), (.7, '3a3632'), (1, '6b645c')), h, 1)
