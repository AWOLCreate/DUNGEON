"""Loot models that were placeholders or shared (visual review, item and loot models).

Before: nine prizes shared Kista's Azure Relic model (the five boss-variant trophies, the Colossus Crystal and the three
objective prizes), caltrops, lockpicks and smoke bombs were all a copy of the key, a lump of ore was the cargo parcel,
and the ancient tablets were plain grey slabs. Each now has its own shape, in the game's chunky flat-shaded style.

    blender -b -P Art/PhaseX/Loot/loot_models.py
Writes Assets/Resources/Loot/LootModels.fbx (one object per model, origin at the base centre, sizes in metres, material
slots named by palette key; LootModelsBuild paints them) and Art/PhaseX/Loot/LootModels.blend, and a review render
Art/PhaseX/Loot/LootModels.png.
"""
import bpy, bmesh, math, os, random
from mathutils import Vector, Matrix, Euler

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..', '..'))
OUT = os.path.join(ROOT, 'Assets', 'Resources', 'Loot')
ART = os.path.dirname(os.path.abspath(__file__))
os.makedirs(OUT, exist_ok=True)
random.seed(7)

bpy.ops.wm.read_factory_settings(use_empty=True)
MATS = {}


def mat(key):
    if key not in MATS:
        MATS[key] = bpy.data.materials.new(key)
    return MATS[key]


class Part:
    """A model under construction: a bmesh plus material slot indices."""
    def __init__(self, name):
        self.name, self.bm, self.slots = name, bmesh.new(), []

    def slot(self, key):
        if key not in self.slots:
            self.slots.append(key)
        return self.slots.index(key)

    def add(self, geom_fn, key, m=Matrix()):
        before = set(self.bm.faces)
        geom_fn(self.bm)
        new = [f for f in self.bm.faces if f not in before]
        verts = {v for f in new for v in f.verts}
        bmesh.ops.transform(self.bm, matrix=m, verts=list(verts))
        s = self.slot(key)
        for f in new:
            f.material_index = s
        return new

    def finish(self):
        me = bpy.data.meshes.new(self.name)
        self.bm.normal_update()
        self.bm.to_mesh(me)
        for k in self.slots:
            me.materials.append(mat(k))
        for p in me.polygons:
            p.use_smooth = False
        o = bpy.data.objects.new(self.name, me)
        bpy.context.scene.collection.objects.link(o)
        # Origin at the base centre.
        zs = [v.co.z for v in me.vertices]; xs = [v.co.x for v in me.vertices]; ys = [v.co.y for v in me.vertices]
        off = Vector(((max(xs) + min(xs)) / 2, (max(ys) + min(ys)) / 2, min(zs)))
        me.transform(Matrix.Translation(-off))
        return o


def T(x=0, y=0, z=0):
    return Matrix.Translation((x, y, z))


def R(x=0, y=0, z=0):
    return Euler((math.radians(x), math.radians(y), math.radians(z))).to_matrix().to_4x4()


def S(x, y=None, z=None):
    y = x if y is None else y; z = x if z is None else z
    return Matrix.Diagonal((x, y, z, 1))


def cube(bm):
    bmesh.ops.create_cube(bm, size=1)


def cyl(seg=8, r1=.5, r2=.5, d=1):
    return lambda bm: bmesh.ops.create_cone(bm, cap_ends=True, segments=seg, radius1=r1, radius2=r2, depth=d)


def ico(sub=1, r=.5):
    return lambda bm: bmesh.ops.create_icosphere(bm, subdivisions=sub, radius=r)


def uv(seg=10, rings=6, r=.5):
    return lambda bm: bmesh.ops.create_uvsphere(bm, u_segments=seg, v_segments=rings, radius=r)


def jitter(part, faces, amount):
    vs = {v for f in faces for v in f.verts}
    for v in vs:
        v.co += Vector((random.uniform(-1, 1), random.uniform(-1, 1), random.uniform(-1, 1))) * amount


def prism(n, r, h, point=0):
    """An n-sided crystal: a prism with a pointed top (point = tip height above the shoulders)."""
    def make(bm):
        ring0 = [bm.verts.new((r * math.cos(2 * math.pi * i / n), r * math.sin(2 * math.pi * i / n), 0)) for i in range(n)]
        ring1 = [bm.verts.new((r * math.cos(2 * math.pi * i / n), r * math.sin(2 * math.pi * i / n), h)) for i in range(n)]
        tip = bm.verts.new((0, 0, h + point))
        bm.faces.new(list(reversed(ring0)))
        for i in range(n):
            j = (i + 1) % n
            bm.faces.new((ring0[i], ring0[j], ring1[j], ring1[i]))
            bm.faces.new((ring1[i], ring1[j], tip))
    return make


models = []

# ---- Caltrops: three four-pointed iron caltrops on a scrap of leather.
p = Part('Caltrops')
p.add(cyl(7, .13, .13, .012), 'Leather', T(0, 0, .006) @ S(1, .8, 1))
def caltrop(m):
    for d in [(0, 0, 1), (.94, 0, -.33), (-.47, .82, -.33), (-.47, -.82, -.33)]:
        dv = Vector(d).normalized()
        rot = dv.to_track_quat('Z', 'Y').to_matrix().to_4x4()
        p.add(cyl(4, .009, 0, .06), 'Iron', m @ rot @ T(0, 0, .03))
for x, y, a in [(-.05, -.03, 10), (.06, -.02, 70), (0, .06, 140)]:
    caltrop(T(x, y, .033) @ R(0, 0, a))
models.append(p.finish())

# ---- Lockpicks: a leather roll laid open with three picks and a tension wrench.
p = Part('Lockpicks')
p.add(cube, 'Leather', T(0, 0, .005) @ S(.24, .1, .01))
p.add(cyl(8, .022, .022, .1), 'Leather', T(-.13, 0, .022) @ R(90, 0, 0))
p.add(cube, 'Brass', T(.04, -.034, .013) @ S(.16, .006, .004))
for i, (y, tip) in enumerate([(-.012, 'hook'), (.01, 'rake'), (.032, 'diamond')]):
    p.add(cube, 'Iron', T(.02, y, .014) @ S(.17, .004, .003))
    p.add(cube, 'Wood', T(-.07, y, .015) @ S(.05, .009, .007))
    if tip == 'hook':
        p.add(cube, 'Iron', T(.105, y, .02) @ S(.004, .004, .012))
    elif tip == 'rake':
        for k in range(3):
            p.add(cube, 'Iron', T(.09 + k * .008, y, .018) @ S(.003, .004, .007))
    else:
        p.add(cube, 'Iron', T(.105, y, .016) @ R(0, 45, 0) @ S(.008, .004, .008))
models.append(p.finish())

# ---- Smoke bomb: a round clay pot with a corked neck, a tied cloth and a fuse.
p = Part('SmokeBomb')
p.add(uv(12, 8, .075), 'Clay', T(0, 0, .075))
p.add(cyl(10, .032, .028, .03), 'Clay', T(0, 0, .155))
p.add(cyl(8, .024, .02, .02), 'Cork', T(0, 0, .175))
p.add(cyl(12, .05, .042, .018), 'Cloth', T(0, 0, .14))
fuse = [(0, 0, .185), (.01, .004, .2), (.024, .006, .212), (.038, .004, .216)]
for a, b in zip(fuse, fuse[1:]):
    a, b = Vector(a), Vector(b); d = b - a
    rot = d.normalized().to_track_quat('Z', 'Y').to_matrix().to_4x4()
    p.add(cyl(5, .003, .003, d.length), 'Fuse', T(*((a + b) / 2)) @ rot)
p.add(ico(1, .007), 'Ember', T(.04, .004, .216))
models.append(p.finish())

# ---- Ore: a rough lump of rock with metal showing through.
p = Part('Ore')
f = p.add(ico(2, .12), 'Rock', T(0, 0, .1) @ S(1.15, .95, .8))
jitter(p, f, .02)
for i in range(12):
    a = random.uniform(0, 2 * math.pi); z = random.uniform(.06, .17)
    q = Vector((math.cos(a) * .125, math.sin(a) * .105, z))
    rot = (q - Vector((0, 0, .1))).normalized().to_track_quat('Z', 'Y').to_matrix().to_4x4()
    p.add(prism(5, .03, .016, .014), 'Fleck', T(q.x * .9, q.y * .9, q.z) @ rot @ R(0, 0, random.uniform(0, 90)))
models.append(p.finish())

# ---- Ascendant Star: an eight-pointed star of light set in a gold ring, standing on its lower points.
p = Part('AscendantStar')
def star(bm):
    pts, n = [], 8
    for i in range(2 * n):
        r = .2 if i % 2 == 0 else .085
        a = math.pi * i / n
        pts.append((r * math.cos(a), 0, r * math.sin(a)))
    front = bm.verts.new((0, -.045, 0)); back = bm.verts.new((0, .045, 0))
    ring = [bm.verts.new(c) for c in pts]
    for i in range(2 * n):
        j = (i + 1) % (2 * n)
        bm.faces.new((front, ring[i], ring[j])); bm.faces.new((back, ring[j], ring[i]))
p.add(star, 'StarGlow', T(0, 0, .2) @ R(0, 0, 0) @ R(0, 22.5, 0))
p.add(lambda bm: bmesh.ops.create_circle(bm, cap_ends=False, segments=24, radius=.135), 'Gold', T(0, 0, .2) @ R(90, 0, 0))
torus = bpy.data.meshes.new('t')
ring = Part('ring')
p.add(cyl(24, .14, .14, .02), 'Gold', T(0, 0, .2) @ R(90, 0, 0))
p.add(cyl(24, .118, .118, .024), 'StarCore', T(0, 0, .2) @ R(90, 0, 0))
p.add(cyl(8, .05, .07, .03), 'Gold', T(0, 0, .015))
models.append(p.finish())

# ---- Sundered Crest: a heraldic shield split corner to corner, the two halves leaning apart.
def shield_half(side):
    def make(bm):
        outline = [(0, .2), (.15, .19), (.16, .06), (.1, -.1), (0, -.2)]
        if side < 0:
            outline = [(-x, y) for x, y in outline]
        f = [bm.verts.new((x, -.02, y)) for x, y in outline]
        b = [bm.verts.new((x, .02, y)) for x, y in outline]
        n = len(outline)
        bm.faces.new(f if side < 0 else list(reversed(f))); bm.faces.new(list(reversed(b)) if side < 0 else b)
        for i in range(n):
            j = (i + 1) % n
            q = (f[i], f[j], b[j], b[i])
            bm.faces.new(q if side < 0 else tuple(reversed(q)))
    return make
p = Part('SunderedCrest')
p.add(shield_half(-1), 'CrestRed', T(-.03, 0, .2) @ R(0, -8, 0))
p.add(shield_half(1), 'CrestBlue', T(.03, .01, .19) @ R(0, 10, 0))
for s, x, a in [(-1, -.03, -8), (1, .03, 10)]:
    p.add(cube, 'Gold', T(x + s * .085, 0, .395) @ R(0, a, 0) @ S(.17, .05, .02))
    p.add(cube, 'Gold', T(x + s * .155, 0, .29) @ R(0, a, 0) @ S(.02, .05, .2))
p.add(ico(1, .03), 'Gem', T(-.06, -.03, .26))
models.append(p.finish())

# ---- Prism Heart: a heart cut from clear crystal, its facets catching light.
p = Part('PrismHeart')
def heart(bm):
    pts = []
    for i in range(20):
        t = 2 * math.pi * i / 20
        x = 16 * math.sin(t) ** 3; y = 13 * math.cos(t) - 5 * math.cos(2 * t) - 2 * math.cos(3 * t) - math.cos(4 * t)
        pts.append((x * .0095, y * .0095))
    front = bm.verts.new((0, -.06, .01)); back = bm.verts.new((0, .06, .01))
    ring = [bm.verts.new((x, 0, y)) for x, y in pts]
    for i in range(20):
        j = (i + 1) % 20
        bm.faces.new((front, ring[j], ring[i])); bm.faces.new((back, ring[i], ring[j]))
p.add(heart, 'Prism', T(0, 0, .17))
p.add(cyl(6, .06, .08, .04), 'Silver', T(0, 0, .02))
models.append(p.finish())

# ---- Blackened Seal: a heavy black-iron seal with a glowing sigil, a snapped chain through its eye.
p = Part('BlackenedSeal')
p.add(cyl(14, .12, .12, .04), 'BlackIron', T(0, 0, .02))
p.add(cyl(14, .1, .1, .006), 'BlackIron', T(0, 0, .043))
for i in range(5):
    a = 2 * math.pi * i / 5 + math.pi / 2
    b2 = 2 * math.pi * (i + 2) / 5 + math.pi / 2
    A = Vector((math.cos(a) * .07, math.sin(a) * .07, .047)); B = Vector((math.cos(b2) * .07, math.sin(b2) * .07, .047))
    d = B - A
    p.add(cube, 'Sigil', T(*((A + B) / 2)) @ R(0, 0, math.degrees(math.atan2(d.y, d.x))) @ S(d.length, .01, .005))
p.add(cyl(10, .025, .025, .02), 'BlackIron', T(0, .13, .02))
for k in range(3):
    p.add(cyl(8, .022, .022, .008), 'Iron', T(0, .16 + k * .035, .02 + (k % 2) * .004) @ R(90 if k % 2 else 0, 0, 0) @ S(1, .6, 1))
models.append(p.finish())

# ---- Molten Heartstone: a lump of dark rock split by glowing seams, the heat showing through.
p = Part('MoltenHeartstone')
f = p.add(ico(2, .11), 'Basalt', T(0, 0, .1) @ S(1, .9, 1.1))
jitter(p, f, .012)
# Glowing cracks lying on the surface: thin in the normal direction, long along it, each kinked once.
for i in range(9):
    yaw = random.uniform(0, 360); pitch = random.uniform(-35, 45)
    n = (Euler((0, math.radians(-pitch), math.radians(yaw))).to_matrix() @ Vector((1, 0, 0)))
    rot = n.to_track_quat('Z', 'Y').to_matrix().to_4x4() @ R(0, 0, random.uniform(0, 180))
    centre = Vector((0, 0, .1)) + Vector((n.x * 1, n.y * .9, n.z * 1.1)) * .095
    length = random.uniform(.06, .1)
    p.add(cube, 'Magma', T(*centre) @ rot @ S(length, .013, .012))
    p.add(cube, 'Magma', T(*centre) @ rot @ T(length * .5, 0, 0) @ R(0, 0, 50) @ T(length * .2, 0, 0) @ S(length * .4, .01, .012))
models.append(p.finish())

# ---- Colossus Crystal: a jagged cluster of iron-blue crystal grown on a broken stub of plate.
p = Part('ColossusCrystal')
p.add(cube, 'Iron', T(0, 0, .02) @ R(0, 0, 12) @ S(.22, .17, .04))
for (x, y, h, r, tx, ty) in [(0, 0, .26, .045, 0, 0), (.06, .03, .17, .035, 18, -12), (-.06, .02, .19, .036, -16, -8),
                              (.02, -.06, .14, .03, 10, 20), (-.03, -.05, .12, .028, -12, 22), (.08, -.04, .1, .025, 30, 15)]:
    p.add(prism(6, r, h * .78, h * .22), 'IceGlow', T(x, y, .03) @ R(ty, tx, random.uniform(0, 60)))
models.append(p.finish())

# ---- Vault Cog: a brass cog with square teeth, spokes and a keyed hub, lying flat.
p = Part('VaultCog')
p.add(cyl(20, .16, .16, .03), 'Brass', T(0, 0, .015))
for i in range(12):
    a = 2 * math.pi * i / 12
    p.add(cube, 'Brass', T(math.cos(a) * .175, math.sin(a) * .175, .015) @ R(0, 0, math.degrees(a)) @ S(.04, .04, .03))
p.add(cyl(16, .12, .12, .034), 'BrassDark', T(0, 0, .016))
for i in range(4):
    a = 90 * i + 45
    p.add(cube, 'Brass', T(0, 0, .02) @ R(0, 0, a) @ S(.24, .03, .036))
p.add(cyl(10, .04, .04, .05), 'Brass', T(0, 0, .025))
p.add(cube, 'Iron', T(0, 0, .03) @ S(.03, .012, .052))
models.append(p.finish())

# ---- Ancient Relic: a small gilded reliquary with a domed lid and a gem, on little feet.
p = Part('AncientRelic')
for x in (-.08, .08):
    for y in (-.05, .05):
        p.add(ico(1, .018), 'Gold', T(x, y, .015))
p.add(cube, 'Gold', T(0, 0, .085) @ S(.2, .13, .11))
p.add(cube, 'Wine', T(0, -.066, .085) @ S(.15, .004, .07))
p.add(cube, 'Gold', T(0, 0, .145) @ S(.215, .145, .015))
p.add(uv(12, 6, .09), 'Gold', T(0, 0, .15) @ S(1.1, .75, .6))
p.add(ico(1, .025), 'Gem', T(0, 0, .21))
p.add(cube, 'Gold', T(0, 0, .245) @ S(.012, .012, .05))
p.add(cube, 'Gold', T(0, 0, .25) @ S(.04, .012, .012))
models.append(p.finish())

# ---- Survey Stone: a dressed marker stone with cut survey lines and a brass sighting disc set in its face.
p = Part('SurveyStone')
p.add(cube, 'Stone', T(0, 0, .14) @ S(.17, .09, .28))
p.add(prism(4, .12, .0, .06), 'Stone', T(0, 0, .28) @ R(0, 0, 45) @ S(1, .53, 1))
p.add(cyl(14, .045, .045, .008), 'Brass', T(0, -.048, .19) @ R(90, 0, 0))
p.add(cube, 'Iron', T(0, -.053, .19) @ S(.07, .004, .006))
for z in (.06, .09, .12):
    p.add(cube, 'Groove', T(0, -.0455, z) @ S(.13, .002, .006))
p.add(cube, 'Groove', T(-.04, -.0455, .09) @ S(.006, .002, .07))
models.append(p.finish())

# ---- Ancient Tablet: a clay tablet with rows of pressed glyphs and a broken corner.
def tablet(name, parchment):
    p = Part(name)
    def slab(bm):
        outline = [(-.15, -.11), (.15, -.11), (.15, .07), (.11, .11), (-.15, .11)]
        lo = [bm.verts.new((x, y, 0)) for x, y in outline]; hi = [bm.verts.new((x, y, .035)) for x, y in outline]
        bm.faces.new(list(reversed(lo))); bm.faces.new(hi)
        for i in range(len(outline)):
            j = (i + 1) % len(outline)
            bm.faces.new((lo[i], lo[j], hi[j], hi[i]))
    p.add(slab, 'Clay')
    for row in range(5):
        y = -.08 + row * .036
        n = 9 if row < 4 else 6
        for k in range(n):
            x = -.125 + k * .028
            w = .012 if (k + row) % 3 else .02
            p.add(cube, 'ClayDark', T(x, y, .036) @ R(0, 0, (k * 37 + row * 11) % 30 - 15) @ S(w, .006, .004))
    if parchment:
        p.add(cube, 'Parchment', T(.02, -.02, .04) @ R(0, 0, -12) @ S(.2, .14, .004))
        p.add(cube, 'Ribbon', T(.02, -.02, .043) @ R(0, 0, -12) @ S(.022, .145, .004))
        p.add(cube, 'Ribbon', T(.02, -.02, .043) @ R(0, 0, -12) @ S(.205, .022, .004))
    return p.finish()
models.append(tablet('AncientTablet', False))
models.append(tablet('TranslatedTablet', True))

# ---- Passage Stone: a smooth palm-sized river stone with a glowing doorway rune; it shared the Glowstone's lump before.
p = Part('PassageStone')
f = p.add(uv(14, 8, .07), 'Slate', T(0, 0, .03) @ S(1.25, .95, .42))
def arch(bm):
    pts = [(-.032, -.035), (-.032, .01)] + [(.032 * math.cos(math.pi - math.pi * k / 6), .01 + .032 * math.sin(math.pi - math.pi * k / 6)) for k in range(1, 6)] + [(.032, .01), (.032, -.035)]
    for (x0, y0), (x1, y1) in zip(pts, pts[1:]):
        c = Vector(((x0 + x1) / 2, (y0 + y1) / 2, 0)); d = Vector((x1 - x0, y1 - y0, 0))
        v = bmesh.ops.create_cube(bm, size=1)['verts']
        m = T(*c) @ R(0, 0, math.degrees(math.atan2(d.y, d.x))) @ S(d.length + .006, .007, .004)
        bmesh.ops.transform(bm, matrix=m, verts=v)
p.add(arch, 'Rune', T(0, 0, .059))
p.add(cube, 'Rune', T(0, -.035, .059) @ S(.05, .007, .004))
models.append(p.finish())

# ---- Export.
for o in bpy.context.scene.objects:
    o.select_set(o in models)
xs = 0
for o in models:       # laid out in a row in the .blend for review; positions are not exported (origins at base)
    pass
bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, 'LootModels.fbx'), use_selection=True, object_types={'MESH'},
                         bake_space_transform=True, add_leaf_bones=False, bake_anim=False,
                         apply_scale_options='FBX_SCALE_ALL', mesh_smooth_type='FACE')
for o in models:
    d = o.dimensions
    print(f'LOOTMODEL {o.name}: {d.x:.3f} x {d.y:.3f} x {d.z:.3f} m, {len(o.data.polygons)} faces, slots {[m.name for m in o.data.materials]}')
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ART, 'LootModels.blend'))
