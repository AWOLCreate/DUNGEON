"""Small floor clutter and floor marks for the Kista halls (room dressing pass).

The rooms had their furniture (bunks, racks, tombs, saints) but the floor between was bare flagstone. These are the small
things that say what a room was for: bones in an ossuary, straw and a bucket in a cell block, candles in a shrine, coins in a
treasury, plus flat marks on the floor (stains, puddles, moss, wax). None of them blocks anything.

    blender -b -P Art/PhaseX/Clutter/clutter.py
Writes Assets/Resources/Kista/Clutter/Clutter.fbx (one object per piece, origin at the base centre, material slots named
by palette key; ClutterBuild paints them and saves one prefab per piece) and Art/PhaseX/Clutter/Clutter.blend.
"""
import bpy, bmesh, math, os, random
from mathutils import Vector, Matrix, Euler

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..', '..'))
OUT = os.path.join(ROOT, 'Assets', 'Resources', 'Kista', 'Clutter')
ART = os.path.dirname(os.path.abspath(__file__))
os.makedirs(OUT, exist_ok=True)
random.seed(11)
bpy.ops.wm.read_factory_settings(use_empty=True)
MATS = {}


def mat(key):
    if key not in MATS:
        MATS[key] = bpy.data.materials.new(key)
    return MATS[key]


class Part:
    def __init__(self, name):
        self.name, self.bm, self.slots = name, bmesh.new(), []

    def add(self, fn, key, m=Matrix()):
        before = set(self.bm.faces)
        fn(self.bm)
        new = [f for f in self.bm.faces if f not in before]
        bmesh.ops.transform(self.bm, matrix=m, verts=list({v for f in new for v in f.verts}))
        if key not in self.slots:
            self.slots.append(key)
        for f in new:
            f.material_index = self.slots.index(key)
        return new

    def finish(self, ground=True):
        me = bpy.data.meshes.new(self.name)
        self.bm.normal_update(); self.bm.to_mesh(me)
        for k in self.slots:
            me.materials.append(mat(k))
        for p in me.polygons:
            p.use_smooth = False
        xs = [v.co.x for v in me.vertices]; ys = [v.co.y for v in me.vertices]; zs = [v.co.z for v in me.vertices]
        me.transform(Matrix.Translation(-Vector(((max(xs) + min(xs)) / 2, (max(ys) + min(ys)) / 2, min(zs) if ground else 0))))
        o = bpy.data.objects.new(self.name, me)
        bpy.context.scene.collection.objects.link(o)
        return o


def T(x=0, y=0, z=0): return Matrix.Translation((x, y, z))
def R(x=0, y=0, z=0): return Euler((math.radians(x), math.radians(y), math.radians(z))).to_matrix().to_4x4()
def S(x, y=None, z=None):
    return Matrix.Diagonal((x, x if y is None else y, x if z is None else z, 1))
def cube(bm): bmesh.ops.create_cube(bm, size=1)
def cyl(seg=8, r1=.5, r2=.5, d=1): return lambda bm: bmesh.ops.create_cone(bm, cap_ends=True, segments=seg, radius1=r1, radius2=r2, depth=d)
def ico(sub=1, r=.5): return lambda bm: bmesh.ops.create_icosphere(bm, subdivisions=sub, radius=r)
def uv(seg=10, rings=6, r=.5): return lambda bm: bmesh.ops.create_uvsphere(bm, u_segments=seg, v_segments=rings, radius=r)


def jitter(faces, amount):
    for v in {v for f in faces for v in f.verts}:
        v.co += Vector([random.uniform(-amount, amount) for _ in range(3)])


def blot(radius, npts=14, rough=.35, thick=.004):
    """A flat irregular mark on the floor."""
    def make(bm):
        # A smooth wobbly outline (a few low harmonics), not a spiky star.
        points2 = max(npts, 22)
        harm = [(k, random.uniform(-rough, rough) / k ** .6, random.uniform(0, 2 * math.pi)) for k in (2, 3, 5)]
        ring = []
        for i in range(points2):
            a = 2 * math.pi * i / points2
            r = radius * (1 + sum(h * math.sin(k * a + ph) for k, h, ph in harm))
            ring.append((math.cos(a) * r, math.sin(a) * r))
        n = points2
        lo = [bm.verts.new((x, y, 0)) for x, y in ring]
        hi = [bm.verts.new((x, y, thick)) for x, y in ring]
        bm.faces.new(list(reversed(lo))); bm.faces.new(hi)
        for i in range(n):
            j = (i + 1) % n
            bm.faces.new((lo[i], lo[j], hi[j], hi[i]))
    return make


def bone(p, at, yaw, length=.32, key='Bone'):
    m = T(*at) @ R(0, 0, yaw)
    p.add(cyl(6, .014, .014, length), key, m @ R(0, 90, 0))
    for e in (-1, 1):
        p.add(ico(1, .026), key, m @ T(e * length / 2, 0, 0) @ S(1, 1.3, .9))


models = []

# Skull: a cranium, eye sockets, a jaw.
p = Part('Skull')
f = p.add(uv(10, 7, .085), 'Bone', T(0, 0, .085) @ S(1, 1.15, .95)); jitter(f, .004)
p.add(cube, 'Bone', T(0, -.075, .035) @ S(.1, .07, .05))
for e in (-1, 1):
    p.add(uv(8, 5, .024), 'Socket', T(e * .035, -.088, .095))
p.add(cube, 'Socket', T(0, -.112, .06) @ R(0, 45, 0) @ S(.018, .01, .018))
models.append(p.finish())

# Bones: three long bones crossed on the floor.
p = Part('Bones')
bone(p, (0, 0, .026), 15); bone(p, (.05, .06, .05), -40, .28); bone(p, (-.04, -.05, .05), 70, .22)
models.append(p.finish())

# Ribcage: a spine and curved ribs lying on their side.
p = Part('Ribcage')
p.add(cyl(6, .02, .02, .42), 'Bone', T(0, 0, .03) @ R(0, 90, 0))
for k in range(6):
    x = -.16 + k * .065
    for s in (-1, 1):
        for j in range(4):
            a0 = math.radians(20 + j * 35); a1 = math.radians(20 + (j + 1) * 35)
            A = Vector((x, s * .11 * math.sin(a0), .03 + .11 * (1 - math.cos(a0)) * .55))
            B = Vector((x, s * .11 * math.sin(a1), .03 + .11 * (1 - math.cos(a1)) * .55))
            d = B - A
            p.add(cyl(4, .008, .008, d.length), 'Bone', T(*((A + B) / 2)) @ d.normalized().to_track_quat('Z', 'Y').to_matrix().to_4x4())
models.append(p.finish())

# Straw: a loose flat pile of stalks.
p = Part('Straw')
f = p.add(blot(.42, 16, .3, .03), 'StrawDark'); jitter(f, .008)
for i in range(46):
    a = random.uniform(0, 360); r = random.uniform(0, .36); t = random.uniform(0, 2 * math.pi)
    p.add(cube, 'Straw', T(math.cos(t) * r, math.sin(t) * r, .035 + random.uniform(0, .025)) @ R(random.uniform(-8, 8), 0, a) @ S(random.uniform(.18, .32), .008, .006))
models.append(p.finish())

# Chain: a coil of heavy links on the floor.
p = Part('Chain')
for k in range(16):
    a = k * .55; r = .06 + k * .012
    at = Vector((math.cos(a) * r, math.sin(a) * r, .012 + (k % 2) * .004))
    p.add(cyl(8, .022, .022, .01), 'Iron', T(*at) @ R(90 if k % 2 else 0, 0, math.degrees(a) + 90) @ S(1, .6, 1))
models.append(p.finish())

# Bucket: a wooden pail with iron bands.
p = Part('Bucket')
p.add(cyl(12, .12, .14, .26), 'Wood', T(0, 0, .13))
for z in (.05, .2):
    p.add(cyl(12, .133 - z * .08, .135 - z * .08, .022), 'Iron', T(0, 0, z))
p.add(cyl(12, .11, .11, .01), 'Water', T(0, 0, .2))
models.append(p.finish())

# Candles: a cluster of stubby candles in a pool of old wax, flames lit.
p = Part('Candles')
f = p.add(blot(.16, 12, .25, .012), 'Wax'); jitter(f, .003)
for x, y, h, r in [(0, 0, .2, .028), (.07, .03, .13, .024), (-.06, .04, .1, .022), (.02, -.07, .16, .025), (-.05, -.05, .07, .02)]:
    p.add(cyl(8, r, r * .95, h), 'Wax', T(x, y, h / 2))
    p.add(cyl(4, .003, .003, .015), 'Fuse', T(x, y, h + .007))
    p.add(uv(6, 4, .012), 'Flame', T(x, y, h + .028) @ S(1, 1, 1.9))
models.append(p.finish())

# Coins: a spill of coins and a tipped pouch.
p = Part('Coins')
p.add(uv(8, 6, .07), 'Leather', T(-.08, 0, .05) @ R(0, 70, 0) @ S(1, .9, .75))
for i in range(22):
    t = random.uniform(0, 2 * math.pi); r = random.uniform(.0, .22)
    p.add(cyl(8, .022, .022, .005), 'Gold', T(.05 + math.cos(t) * r, math.sin(t) * r * .8, .003 + random.uniform(0, .01)) @ R(random.uniform(-15, 15), random.uniform(-15, 15), 0))
models.append(p.finish())

# Broken sword: the blade snapped in two, the hilt half and the point.
p = Part('BrokenSword')
p.add(cube, 'Steel', T(0, 0, .008) @ S(.4, .045, .01))
p.add(cube, 'Wood', T(-.26, 0, .015) @ S(.12, .025, .025))
p.add(cube, 'Iron', T(-.2, 0, .015) @ S(.02, .16, .03))
p.add(ico(1, .022), 'Iron', T(-.33, 0, .018))
p.add(cube, 'Steel', T(.36, .1, .008) @ R(0, 0, 25) @ S(.24, .04, .01))
p.add(cube, 'Steel', T(.49, .162, .008) @ R(0, 0, 70) @ S(.04, .03, .01))
models.append(p.finish())

# Shield: a round wooden shield face down with a boss and two planks split.
p = Part('Shield')
p.add(cyl(14, .3, .3, .03), 'ShieldPaint', T(0, 0, .015) @ R(4, 0, 0))
p.add(cyl(14, .31, .31, .018), 'Iron', T(0, 0, .012) @ R(4, 0, 0))
p.add(uv(10, 5, .07), 'Iron', T(0, 0, .03) @ S(1, 1, .45))
p.add(cube, 'Wood', T(.18, .12, .04) @ R(0, 0, 30) @ S(.24, .05, .02))
models.append(p.finish())

# Rubble: fallen stones of different sizes.
p = Part('Rubble')
for i in range(8):
    r = random.uniform(.05, .13); t = random.uniform(0, 2 * math.pi); d = random.uniform(0, .3)
    f = p.add(ico(1, r), 'Stone' if i % 3 else 'StoneDark', T(math.cos(t) * d, math.sin(t) * d, r * .6) @ S(1, .9, .7)); jitter(f, r * .2)
models.append(p.finish())

# Shards: a broken pot.
p = Part('Shards')
# The pot's broken lower half lying on its side, the rest in pieces around it.
p.add(cyl(10, .07, .1, .1), 'Clay', T(0, 0, .085) @ R(90, 0, 20))
p.add(cyl(10, .06, .088, .09), 'ClayDark', T(0, 0, .086) @ R(90, 0, 20) @ T(0, 0, .012))
for i in range(7):
    t = random.uniform(0, 2 * math.pi); d = random.uniform(.15, .3)
    p.add(cube, 'Clay', T(math.cos(t) * d, math.sin(t) * d, .008) @ R(random.uniform(-20, 20), 0, random.uniform(0, 360)) @ S(random.uniform(.05, .09), random.uniform(.04, .07), .012))
models.append(p.finish())

# Crockery: plates, a bowl and a tipped mug.
p = Part('Crockery')
for x, y in [(0, 0), (.06, .02)]:
    p.add(cyl(12, .11, .08, .018), 'Pewter', T(x, y, .009 + (x > 0) * .018))
p.add(cyl(10, .08, .05, .06), 'Clay', T(-.2, .05, .03))
p.add(cyl(10, .045, .045, .1), 'Wood', T(.12, -.17, .045) @ R(90, 0, 30))
models.append(p.finish())

# Tomes: a stack of books and an open one.
p = Part('Tomes')
for k, (w, d, c) in enumerate([(.24, .17, 'BookRed'), (.22, .16, 'BookBrown'), (.2, .15, 'BookGreen')]):
    p.add(cube, c, T(0, 0, .02 + k * .04) @ R(0, 0, k * 11 - 8) @ S(w, d, .038))
    p.add(cube, 'Parchment', T(.006, 0, .02 + k * .04) @ R(0, 0, k * 11 - 8) @ S(w - .02, d - .01, .03))
for s in (-1, 1):
    p.add(cube, 'Parchment', T(.3 + s * .085, .02, .012) @ R(0, s * -6, 5) @ S(.16, .2, .012))
p.add(cube, 'BookBrown', T(.3, .02, .004) @ R(0, 0, 5) @ S(.35, .22, .008))
models.append(p.finish())

# Floor marks: flat and slightly above the flagstones.
p = Part('Stain'); p.add(blot(.55, 18, .45), 'StainDark'); models.append(p.finish())
p = Part('Blood'); p.add(blot(.38, 16, .5), 'BloodDark')
for i in range(5):
    t = random.uniform(0, 2 * math.pi); d = random.uniform(.45, .7)
    p.add(blot(.05, 8, .4), 'BloodDark', T(math.cos(t) * d, math.sin(t) * d, 0))
models.append(p.finish())
p = Part('Puddle'); p.add(blot(.6, 18, .35, .003), 'Puddle'); models.append(p.finish())
p = Part('Moss'); p.add(blot(.5, 16, .45, .012), 'Moss')
for i in range(6):
    t = random.uniform(0, 2 * math.pi); d = random.uniform(.2, .55)
    p.add(blot(.12, 8, .4, .02), 'MossLight', T(math.cos(t) * d, math.sin(t) * d, 0))
models.append(p.finish())

for o in bpy.context.scene.objects:
    o.select_set(o in models)
bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, 'Clutter.fbx'), use_selection=True, object_types={'MESH'},
                         bake_space_transform=True, add_leaf_bones=False, bake_anim=False,
                         apply_scale_options='FBX_SCALE_ALL', mesh_smooth_type='FACE')
for o in models:
    d = o.dimensions
    print(f'CLUTTER {o.name}: {d.x:.2f} x {d.y:.2f} x {d.z:.2f} m, {len(o.data.polygons)} faces, slots {[m.name for m in o.data.materials]}')
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ART, 'Clutter.blend'))
