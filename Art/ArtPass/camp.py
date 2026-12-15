# Art pass, batch 1: the camp hub. Run:
#   blender -b --factory-startup -P camp.py -- <repo root>
# Writes one FBX per prop to Assets/Resources/Camp/Models and a review render to Art/ArtPass/Review.
# Every prop is laid out in the same local frame CampHub.cs uses for the primitives it replaces, so the game
# places a model with the numbers it already has. Material names match Assets/Resources/Art/Materials.
import os
here = os.path.dirname(os.path.abspath(__file__))
exec(compile(open(os.path.join(here, 'kit.py')).read(), 'kit', 'exec'))

OUT = os.path.join(ROOT, 'Assets', 'Resources', 'Camp', 'Models')
REVIEW = os.path.join(here, 'Review')
os.makedirs(REVIEW, exist_ok=True)
def T(n): return os.path.join(ROOT, 'Assets', 'Resources', 'Art', 'Textures', n + '.png')
wood = material('Wood', '7a5032', T('Wood')); dark = material('DarkWood', '4b3220', T('DarkWood'))
bark = material('Bark', '3e2c1f', T('Bark')); stone = material('Stone', '77746b', T('Stone'))
carved = material('CarvedStone', '8a857a', T('CarvedStone')); canvas = material('Canvas', 'b3a37f', T('Canvas'))
red = material('RedCloth', '7a1f17', T('RedCloth')); iron = material('Iron', '4a4c52', T('Iron'))
brass = material('Brass', 'b88a3e', T('Brass')); straw = material('Straw', 'b79a52', T('Straw'))
rope = material('Rope', '8a7450', T('Rope')); parch = material('Parchment', 'd8c69d', T('Parchment'))
leather = material('Leather', '553420', T('Leather')); blue = material('BlueLeather', '24375c', T('BlueLeather'))
ash = material('Ash', '2a2724', T('Ash')); ember = material('Ember', 'ff7a1a'); core = material('FlameCore', 'ffd36a')
crystal = material('Crystal', '8fc4ff')
made = {}
def finish(p): made[p.name] = p.done(OUT)

# ---------------------------------------------------------------- palisade: one 3.3 m stretch of six logs.
# Logs stand on z=0; the binding rails are on the +z face, which the game turns towards the camp.
p = Prop('Palisade'); rng = random.Random(7)
for i in range(6):
    x = -1.375 + i * .55; h = 2.62 + rng.uniform(0, .42); r = .245 + rng.uniform(0, .03)
    lean = (rng.uniform(-1.5, 1.5), rng.uniform(0, 360), rng.uniform(-1.5, 1.5))
    p.add(log(11, seed=i, rings=6, wobble=.05, caps=False), bark, at=(x, h / 2 - .1, 0), size=(r * 2, h / 2 + .1, r * 2), euler_deg=lean, tile=1.2)
    p.add(lathe([(.5, 0), (.36, .45), (.12, .85), (0, 1)], n=11, seed=i), wood, at=(x, h - .02, 0), size=(r * 2, .42, r * 2), euler_deg=lean)
    for y in (.75, 2.05):
        p.add(unit_cyl(11, caps=False), rope, at=(x, y, 0), size=(r * 2 + .03, .05, r * 2 + .03), tile=3)
for y in (.75, 2.05):
    p.add(log(8, seed=20 + int(y * 10), rings=3, wobble=.04), bark, at=(0, y, .3), euler_deg=(0, 0, 90), size=(.19, 1.72, .19), tile=1.5)
finish(p)

# ---------------------------------------------------------------- campfire, at CampHub.Fire.
p = Prop('Campfire'); rng = random.Random(3)
p.add(unit_cyl(20, caps=True), ash, at=(0, .012, 0), size=(1.45, .012, 1.45), tile=.8)
for i in range(10):
    a = radians(i * 36 + rng.uniform(-6, 6)); d = .84 + rng.uniform(-.05, .05)
    s = (.36 + rng.uniform(0, .1), .26 + rng.uniform(0, .1), .3 + rng.uniform(0, .08))
    p.add(rock(i), stone, at=(sin(a) * d, s[1] * .3, cos(a) * d), size=s, euler_deg=(0, i * 53, 0), tile=1.6)
for i in range(5):
    a = radians(i * 72 + 15)
    foot = V((sin(a) * .62, .06, cos(a) * .62)); top = V((sin(a) * .06, .62, cos(a) * .06))
    p.between(log(8, seed=40 + i, rings=3, caps=False), bark, foot, top, .13, tile=2)
    p.between(lathe([(.5, -1), (.3, .2), (0, 1)], n=8), ash, top, top + (top - foot).normalized() * .07, .13)
for i in range(7):
    a = radians(i * 51); d = rng.uniform(.1, .38)
    p.add(rock(60 + i, detail=1), ember, at=(sin(a) * d, .03, cos(a) * d), size=(.09, .06, .08))
finish(p)

# The flame is its own model: the game keeps it bright and makes it flicker.
p = Prop('Flame'); rng = random.Random(5)
tongue = [(0, 0), (.42, .1), (.5, .25), (.36, .5), (.18, .75), (0, 1)]
for i in range(6):
    a = radians(i * 60 + rng.uniform(-15, 15)); d = .1 if i else 0
    h = .55 + rng.uniform(0, .3)
    p.add(lathe(tongue, n=10, seed=i, wobble=.1), ember, at=(sin(a) * d, .04, cos(a) * d), size=(.36, h, .36),
          euler_deg=(rng.uniform(-12, 12), rng.uniform(0, 360), rng.uniform(-12, 12)), smooth=True)
for i in range(3):
    a = radians(i * 120)
    p.add(lathe(tongue, n=8, seed=9 + i), core, at=(sin(a) * .05, .05, cos(a) * .05), size=(.2, .42 + i * .06, .2),
          euler_deg=(rng.uniform(-8, 8), 0, rng.uniform(-8, 8)))
finish(p)

# ---------------------------------------------------------------- log seat: a split log on two chocks, lying along x.
p = Prop('LogSeat')
p.add(log(12, seed=11, rings=5, wobble=.05, caps=False), bark, at=(0, .27, 0), euler_deg=(0, 0, 90), size=(.44, .9, .44), tile=1.3)
for s in (-1, 1):
    p.add(unit_cyl(12), wood, at=(s * .9, .27, 0), euler_deg=(0, 0, 90), size=(.43, .012, .43), tile=1.5)
    p.add(bx((.22, .12, .5), .02), dark, at=(s * .55, .06, 0), uvrot=True)
finish(p)

# ---------------------------------------------------------------- tent: an A-frame of canvas along z.
p = Prop('Tent'); rng = random.Random(9)
ridge = 1.76; half = 1.25; L = 1.42
for side in (-1, 1):
    pts = []; uvs = []; nu, nv = 6, 10
    for j in range(nv + 1):
        z = -L + 2 * L * j / nv
        for i in range(nu + 1):
            s = i / nu
            x = side * half * s; y = ridge * (1 - s)
            sag = .07 * sin(pi * s) * (.6 + .4 * sin(pi * j / nv))
            # Sag inward, perpendicular to the slope.
            nx, ny = -side * ridge, -half; ln = math.hypot(nx, ny)
            pts.append((x + nx / ln * sag, y + ny / ln * sag + (.04 if i == nu else 0) * 0, z))
            uvs.append((z * .8, s * 2.2 * .8))
    faces = []
    for j in range(nv):
        for i in range(nu):
            a = j * (nu + 1) + i
            q = [a, a + 1, a + nu + 2, a + nu + 1]
            faces.append(q)
    p.raw(pts, faces, uvs, canvas)
# Closed back, tied-open front flaps.
p.raw([(-half, 0, -L), (half, 0, -L), (0, ridge, -L)], [(0, 2, 1)], [(0, 0), (2, 0), (1, 1.4)], canvas)
for side in (-1, 1):
    p.raw([(0, ridge, L), (side * half, 0, L), (side * half * .95, .15, L + .35), (side * .5, 1.1, L + .25)],
          [(0, 1, 2, 3)], [(0, 1.4), (1, 0), (1.1, .1), (.5, .9)], canvas)
for z in (-L - .02, L + .02):
    p.add(unit_cyl(8), wood, at=(0, ridge / 2 + .04, z), size=(.07, ridge / 2 + .06, .07), tile=2)
p.add(unit_cyl(8), wood, at=(0, ridge + .02, 0), euler_deg=(90, 0, 0), size=(.06, L + .12, .06), tile=2)
for z in (-1, 1):
    a = V((0, ridge + .06, z * (L + .1))); b2 = V((0, .02, z * (L + .95)))
    p.between(unit_cyl(5, caps=False), rope, a, b2, .016, tile=4)
    p.add(bx((.05, .22, .05), .008), dark, at=tuple(b2 + V((0, .06, 0))), euler_deg=(z * -15, 0, 0))
for side in (-1, 1):
    for z in (-.9, .9):
        b2 = V((side * (half + .45), .02, z))
        p.between(unit_cyl(5, caps=False), rope, (side * half * .98, .05, z), b2, .014, tile=4)
        p.add(bx((.05, .2, .05), .008), dark, at=tuple(b2 + V((0, .05, 0))))
p.add(bx((1.7, .02, 2.5), .005), leather, at=(0, .01, 0))
p.add(unit_cyl(12), red, at=(-.25, .13, -.25), euler_deg=(90, 0, 0), size=(.26, .75, .26), tile=1.5)
for z in (-.75, .25):
    p.add(unit_cyl(12, caps=False), rope, at=(-.25, .13, z), euler_deg=(90, 0, 0), size=(.275, .03, .275), tile=3)
p.add(bx((.38, .42, .26), .04), leather, at=(.45, .21, -.7), euler_deg=(0, 12, 0))
p.add(bx((.4, .08, .28), .03), leather, at=(.45, .44, -.69), euler_deg=(4, 12, 0))
finish(p)

# ---------------------------------------------------------------- Muster Roll: a roofed notice board. Front is -z.
p = Prop('MusterBoard')
for x in (-.74, .74):
    p.add(bx((.13, 2.25, .13), .02), dark, at=(x, 1.1, 0))
p.add(bx((1.42, 1.02, .05), .01), wood, at=(0, 1.32, 0), uvrot=True)
for y in (.8, 1.84):
    p.add(bx((1.5, .07, .09), .012), dark, at=(0, y, 0), uvrot=True)
for s in (-1, 1):
    p.add(bx((1.9, .035, .42), .01), dark, at=(0, 2.1, s * .17), euler_deg=(s * 30, 0, 0), uvrot=True)
p.add(unit_cyl(8), dark, at=(0, 2.21, 0), euler_deg=(0, 0, 90), size=(.07, .97, .07))
for side in (-1, 1):
    for i in range(3):
        tilt = (3, 0, -4)[i] * (-side)
        at = (-.46 + i * .46, 1.36, side * .035)
        p.add(bx((.36, .66, .008), .002), parch, at=at, euler_deg=(0, 0, tilt), tile=1.5)
        p.add(bx((.03, .03, .02), .004), brass, at=(at[0], 1.66, side * .04))
    p.add(bx((.035, .4, .006), .002), iron, at=(-.46, 1.38, side * .042))
    p.add(bx((.14, .03, .006), .002), brass, at=(-.46, 1.26, side * .043))
    p.add(unit_cyl(6), blue, at=(0, 1.38, side * .042), euler_deg=(0, 0, 8), size=(.03, .22, .006))
    p.add(rock(70, detail=1, rough=.05), crystal, at=(.018, 1.62, side * .045), size=(.06, .06, .02))
    p.add(unit_cyl(14), brass, at=(.46, 1.4, side * .042), euler_deg=(90, 0, 0), size=(.16, .004, .16))
    for k in range(8):
        a = radians(k * 45)
        p.add(bx((.012, .06, .004), .001), brass, at=(.46 + sin(a) * .12, 1.4 + cos(a) * .12, side * .044), euler_deg=(0, 0, -k * 45))
finish(p)

# ---------------------------------------------------------------- Quartermaster's Chest: open chest and an armour stand.
p = Prop('Quartermaster')
cx = -.45
p.add(bx((1.1, .56, .62), .025), wood, at=(cx, .3, 0), uvrot=True)
p.add(bx((1.02, .02, .54), .005), leather, at=(cx, .575, 0))
for x in (-.32, .32):
    p.add(bx((.06, .6, .66), .01), iron, at=(cx + x, .3, 0))
for x in (-.55, .55):
    for z in (-.31, .31):
        p.add(bx((.08, .6, .08), .01), iron, at=(cx + x, .3, z))
p.add(bx((.16, .2, .03), .008), brass, at=(cx, .44, -.32))
p.add(unit_cyl(10), red, at=(cx - .2, .62, .02), euler_deg=(0, 0, 90), size=(.16, .35, .16), tile=1.5)
for i in range(6):
    p.add(unit_cyl(10), brass, at=(cx + .2 + (i % 3) * .05, .59 + (i // 3) * .012, -.1 + (i % 2) * .04), size=(.04, .005, .04))
hinge = M.Translation(V((cx, .58, .31))) @ euler((105, 0, 0))
p.add(bx((1.12, .07, .64), .02), wood, at=(0, .035, -.32), pre=hinge, uvrot=True)
for x in (-.32, .32):
    p.add(bx((.065, .085, .66), .01), iron, at=(x, .04, -.32), pre=hinge)
# Armour stand.
ax = .7
for r in (0, 90):
    p.add(bx((.6, .07, .12), .015), dark, at=(ax, .035, 0), euler_deg=(0, r + 45, 0), uvrot=True)
p.add(bx((.08, 1.72, .08), .012), wood, at=(ax, .88, 0))
p.add(bx((.66, .07, .07), .012), wood, at=(ax, 1.38, 0), uvrot=True)
torso = [(0, .72), (.19, .73), (.23, .85), (.25, 1.05), (.27, 1.25), (.25, 1.36), (.12, 1.42), (.06, 1.44), (0, 1.44)]
p.add(lathe(torso, n=16), iron, at=(ax, 0, 0), size=(1, 1, .62), tile=4)
p.add(unit_cyl(16, caps=False), leather, at=(ax, .8, 0), size=(.49, .035, .31), tile=2)
p.add(bx((.06, .05, .02), .005), brass, at=(ax, .8, -.16))
for s in (-1, 1):
    p.between(lathe([(.07, -1), (.085, 0), (.07, 1)], n=10), iron, (ax + s * .24, 1.34, 0), (ax + s * .42, 1.02, 0), 1, tile=4)
helm = [(0, .3), (.06, .29), (.12, .25), (.155, .17), (.165, .07), (.17, 0), (.18, -.01), (.0, -.01)]
p.add(lathe(helm, n=18), iron, at=(ax, 1.72, 0), tile=3)
p.add(bx((.03, .16, .02), .005), iron, at=(ax, 1.68, -.18))
p.add(unit_cyl(18, caps=False), brass, at=(ax, 1.735, 0), size=(.35, .02, .35))
shield = M.Translation(V((ax, .36, -.24))) @ euler((-14, 0, 0))
p.add(unit_cyl(24), wood, at=(0, 0, 0), pre=shield, euler_deg=(90, 0, 0), size=(.58, .016, .58), uvrot=True)
p.add(unit_cyl(24, caps=False), iron, pre=shield, euler_deg=(90, 0, 0), size=(.6, .022, .6))
p.add(lathe([(.08, 0), (.06, .03), (.02, .05), (0, .055)], n=12), brass, pre=shield, euler_deg=(-90, 0, 0), at=(0, 0, -.015))
p.add(bx((.5, .04, .005), .002), red, pre=shield, at=(0, 0, -.017))
# A sword leaning on the chest.
sw = M.Translation(V((cx + .62, .02, -.2))) @ euler((0, 30, 16))
p.add(bx((.05, .62, .008), .003), iron, pre=sw, at=(0, .34, 0))
p.add(bx((.2, .03, .03), .008), brass, pre=sw, at=(0, .66, 0))
p.add(unit_cyl(8), leather, pre=sw, at=(0, .74, 0), size=(.035, .07, .035))
p.add(rock(80, detail=1, rough=.02), brass, pre=sw, at=(0, .83, 0), size=(.05, .05, .05))
finish(p)

# ---------------------------------------------------------------- Campaign Tome: a carved lectern with an open book.
p = Prop('Lectern')
p.add(bx((.82, .12, .72), .03), carved, at=(0, .06, 0))
p.add(bx((.68, .08, .6), .025), carved, at=(0, .16, 0))
p.add(lathe([(.25, 0), (.2, .1), (.18, .55), (.21, .66), (.27, .72)], n=8), carved, at=(0, .2, 0), size=(1, 1, .9), tile=1.5)
top = M.Translation(V((0, .95, 0))) @ euler((-14, 0, 0))
p.add(bx((.86, .08, .7), .02), carved, pre=top)
p.add(bx((.06, .06, .7), .01), carved, pre=top, at=(0, .06, .0)) if False else None
p.add(bx((.82, .02, .5), .004), blue, pre=top, at=(0, .05, 0))
for s in (-1, 1):
    pg = top @ M.Translation(V((s * .2, .072, 0))) @ euler((0, 0, -s * 5))
    p.add(bx((.37, .035, .46), .006), parch, pre=pg, tile=1.5)
    for k in range(5):
        p.add(bx((.25, .002, .006), .001), dark, pre=pg, at=(0, .019, -.12 + k * .05))
p.add(bx((.025, .002, .3), .001), red, pre=top, at=(.02, .093, .1))
p.add(bx((.025, .4, .004), .001), red, pre=top, at=(.02, -.11, -.25), euler_deg=(14, 0, 0))
for x in (-.36, .36):
    p.add(unit_cyl(10), parch, pre=top, at=(x, .14, .22), size=(.05, .07, .05))
    p.add(unit_cyl(10), brass, pre=top, at=(x, .065, .22), size=(.09, .01, .09))
finish(p)

p = Prop('Focus')
p.add(lathe([(0, -.11), (.055, 0), (0, .11)], n=6), crystal, smooth=False)
finish(p)

# ---------------------------------------------------------------- Muster Bell, with the expedition roll board.
p = Prop('MusterBell')
p.add(bx((.17, 2.66, .17), .025), dark, at=(-.6, 1.31, 0))
p.add(bx((.85, .13, .13), .02), dark, at=(-.28, 2.5, 0), uvrot=True)
p.between(bx((.08, 2, .08), .01), dark, (-.58, 2.0, 0), (-.18, 2.47, 0), 1)
for a in range(4):
    p.add(rock(90 + a, detail=1), stone, at=(-.6 + sin(a * 1.6) * .22, .06, cos(a * 1.6) * .22), size=(.2, .14, .18))
p.add(bx((.12, .1, .1), .015), wood, at=(-.05, 2.41, 0))
bell = [(0, .2), (.05, .2), (.08, .18), (.1, .12), (.11, .03), (.13, -.07), (.17, -.15), (.2, -.2), (.19, -.215), (.15, -.2), (0, -.17)]
p.add(lathe(bell, n=20), brass, at=(-.05, 2.17, 0), tile=3)
p.add(unit_cyl(6, caps=False), rope, at=(-.05, 1.6, 0), size=(.025, .42, .025), tile=4)
p.add(rock(95, detail=1, rough=.05), rope, at=(-.05, 1.16, 0), size=(.06, .07, .06))
p.add(bx((.95, 1.1, .06), .01), dark, at=(.45, 1.3, 0), uvrot=True)
for y in (.74, 1.86):
    p.add(bx((1.03, .08, .09), .015), wood, at=(.45, y, 0), uvrot=True)
for x in (-.06, .96):
    p.add(bx((.08, 1.2, .09), .015), wood, at=(x, 1.3, 0))
p.add(bx((.12, .76, .12), .02), wood, at=(.45, .37, 0))
finish(p)

# ---------------------------------------------------------------- Sparring Bell: a small iron bell on a post.
p = Prop('SparBell')
p.add(bx((.13, 1.92, .13), .02), dark, at=(0, .96, 0))
p.add(bx((.1, .09, .55), .015), dark, at=(0, 1.84, -.2))
p.add(lathe(bell, n=16), iron, at=(0, 1.64, -.38), size=(.68, .68, .68), tile=3)
p.add(unit_cyl(6, caps=False), rope, at=(0, 1.32, -.38), size=(.02, .18, .02), tile=4)
for a in range(3):
    p.add(rock(100 + a, detail=1), stone, at=(sin(a * 2.1) * .14, .05, cos(a * 2.1) * .14), size=(.16, .11, .14))
finish(p)

# ---------------------------------------------------------------- Striking dummy: a fixed foot and a body that sways.
p = Prop('DummyFoot')
for r in (0, 90):
    p.add(bx((1.0, .08, .16), .02), dark, at=(0, .04, 0), euler_deg=(0, r + 20, 0), uvrot=True)
p.add(bx((.22, .14, .22), .02), wood, at=(0, .1, 0))
finish(p)
p = Prop('DummyBody')
p.add(unit_cyl(10), wood, at=(0, .8, 0), size=(.11, .76, .11), tile=2)
body = [(0, .72), (.18, .74), (.27, .86), (.29, 1.05), (.27, 1.3), (.22, 1.45), (.1, 1.52), (0, 1.53)]
p.add(lathe(body, n=16, seed=3, wobble=.05), straw, size=(1, 1, .82), tile=2.5)
for y, r in ((.85, .27), (1.12, .3), (1.38, .25)):
    p.add(unit_cyl(16, caps=False), rope if y != 1.12 else red, at=(0, y, 0), size=(r * 2 + .02, .03 if y != 1.12 else .05, (r * 2 + .02) * .82), tile=3)
p.add(unit_cyl(8), wood, at=(0, 1.36, 0), euler_deg=(0, 0, 90), size=(.08, .64, .08), tile=2)
for s in (-1, 1):
    p.add(lathe([(0, -.13), (.07, -.1), (.08, 0), (.07, .1), (0, .13)], n=10, seed=s + 5, wobble=.08), straw, at=(s * .52, 1.36, 0), euler_deg=(0, 0, 90), tile=2.5)
p.add(unit_cyl(10), rope, at=(0, 1.58, 0), size=(.12, .03, .12), tile=3)
head = [(0, -.15), (.1, -.13), (.16, -.05), (.17, .04), (.14, .12), (.07, .17), (0, .18)]
p.add(lathe(head, n=14, seed=8, wobble=.04), canvas, at=(0, 1.77, 0), tile=2)
for s in (-1, 1):
    for r in (45, -45):
        p.add(bx((.06, .012, .006), .001), dark, at=(s * .06, 1.8, -.165), euler_deg=(0, 0, r))
p.add(bx((.1, .012, .006), .001), dark, at=(0, 1.71, -.16))
finish(p)

# ---------------------------------------------------------------- yard fence: a 1 m rail along z (scaled to length) and a post.
p = Prop('FenceRail')
p.add(log(8, seed=120, rings=3, wobble=.05, caps=True), wood, euler_deg=(90, 0, 0), size=(.11, .5, .11), tile=1.5)
finish(p)
p = Prop('FencePost')
p.add(bx((.15, 1.2, .15), .02), dark, at=(0, .6, 0))
p.add(lathe([(.106, 0), (0, .16)], n=4), dark, at=(0, 1.2, 0), euler_deg=(0, 45, 0), smooth=False)
for y in (.5, 1.02):
    p.add(unit_cyl(8, caps=False), rope, at=(0, y, 0), size=(.18, .05, .18), tile=3)
finish(p)

# ---------------------------------------------------------------- review renders (Blender only, for checking)
def place(name, offset):
    o = made[name]; o.location = to_blender(offset); return o
lay = {'Palisade': (0, 0, 3), 'Campfire': (-3, 0, 0), 'Flame': (-3, 0, 0), 'LogSeat': (-3, 0, -1.8), 'Tent': (4.5, 0, 0),
       'MusterBoard': (-6, 0, -1), 'Quartermaster': (0, 0, -1), 'Lectern': (2.2, 0, -1.5), 'Focus': (2.2, 1.5, -1.4),
       'MusterBell': (-8.6, 0, -1), 'SparBell': (7, 0, -1.5), 'DummyFoot': (8.4, 0, -1.5), 'DummyBody': (8.4, 0, -1.5),
       'FenceRail': (9.8, 1, -1), 'FencePost': (9.8, 0, -1.5)}
obs = [place(k, v) for k, v in lay.items()]
bpy.context.view_layer.update()
review(os.path.join(REVIEW, 'Camp_All.png'), obs, (0, 6, -13), (0, 1, 0), res=(1400, 640))
review(os.path.join(REVIEW, 'Camp_Left.png'), obs, (-4.5, 2.4, -5), (-4.5, 1, 0), res=(960, 600))
review(os.path.join(REVIEW, 'Camp_Mid.png'), obs, (1.2, 2.2, -4.6), (1.2, .9, 0), res=(960, 600))
review(os.path.join(REVIEW, 'Camp_Right.png'), obs, (7.2, 2.4, -5), (7.2, 1, 0), res=(960, 600))
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(here, 'Camp.blend'))
