"""The Jaw Trap item (R51D.3): a real model and icon in place of the caltrops placeholders.

    blender -b -P Art/PhaseX/Loot/jaw_trap.py
Writes Assets/Resources/Loot/JawTrap.fbx (one object, origin at the base centre, metres, material slots named by the loot
palette: Iron, BlackIron, Rust), Assets/Resources/Loadout/JawTrapIcon.png (256 px icon, transparent) and a review render
Art/PhaseX/Loot/JawTrap.png. JawTrapBuild (editor) paints it with the loot materials and points the item at it.

The trap is laid open, as carried: two toothed half-hoop jaws flat on the ground, a flat leaf spring out to each side
with its sliding collar, the round trigger pan in the middle on its dog, and a short chain to a ring.
"""
import bpy, bmesh, math, os
from mathutils import Vector, Matrix, Euler

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..', '..'))
OUT = os.path.join(ROOT, 'Assets', 'Resources', 'Loot')
ICON = os.path.join(ROOT, 'Assets', 'Resources', 'Loadout', 'JawTrapIcon.png')
ART = os.path.dirname(os.path.abspath(__file__))
bpy.ops.wm.read_factory_settings(use_empty=True)
MATS = {}
COLOURS = {'Iron': (.34, .36, .39, 1), 'BlackIron': (.12, .11, .13, 1), 'Rust': (.42, .22, .12, 1)}


def mat(key):
    if key not in MATS:
        m = bpy.data.materials.new(key)
        m.use_nodes = True
        b = m.node_tree.nodes.get('Principled BSDF')
        b.inputs['Base Color'].default_value = COLOURS[key]
        b.inputs['Metallic'].default_value = .8 if key != 'Rust' else .3
        b.inputs['Roughness'].default_value = .45 if key == 'Iron' else .7
        MATS[key] = m
    return MATS[key]


def T(x=0, y=0, z=0): return Matrix.Translation((x, y, z))
def R(x=0, y=0, z=0): return Euler((math.radians(x), math.radians(y), math.radians(z))).to_matrix().to_4x4()
def S(x, y=None, z=None):
    y = x if y is None else y; z = x if z is None else z
    return Matrix.Diagonal((x, y, z, 1))


bm = bmesh.new(); slots = []


def add(fn, key, m):
    before = set(bm.faces)
    fn()
    new = [f for f in bm.faces if f not in before]
    bmesh.ops.transform(bm, matrix=m, verts=list({v for f in new for v in f.verts}))
    if key not in slots: slots.append(key)
    for f in new: f.material_index = slots.index(key)


def cube(): bmesh.ops.create_cube(bm, size=1)
def cyl(seg, r1, r2, d): return lambda: bmesh.ops.create_cone(bm, cap_ends=True, segments=seg, radius1=r1, radius2=r2, depth=d)
def torus(R0, r0, seg=16, side=6):
    def make():
        rings = []
        for i in range(seg):
            a = 2 * math.pi * i / seg
            ring = []
            for j in range(side):
                b = 2 * math.pi * j / side
                ring.append(bm.verts.new(((R0 + r0 * math.cos(b)) * math.cos(a), (R0 + r0 * math.cos(b)) * math.sin(a), r0 * math.sin(b))))
            rings.append(ring)
        for i in range(seg):
            for j in range(side):
                a, b = rings[i][j], rings[i][(j + 1) % side]
                c, d = rings[(i + 1) % seg][(j + 1) % side], rings[(i + 1) % seg][j]
                bm.faces.new((a, b, c, d))
    return make


# The jaws: each a half hoop of flat bar (radius 0.16 m) with teeth on its inner edge, lying open on the ground.
Rj = .16
for side in (1, -1):
    n = 9
    for k in range(n):
        a0 = math.pi * k / n; a1 = math.pi * (k + 1) / n; am = (a0 + a1) / 2
        x, y = Rj * math.cos(am), side * Rj * math.sin(am)
        seg = 2 * Rj * math.sin((a1 - a0) / 2) + .004
        add(cube, 'Iron', T(x, y, .009) @ R(0, 0, math.degrees(math.atan2(y, x)) + 90) @ S(seg, .016, .018))
        if 0 < k < n:
            tx, ty = (Rj - .016) * math.cos(am), side * (Rj - .016) * math.sin(am)
            add(cyl(4, .009, 0, .03), 'Iron', T(tx, ty, .016) @ R(0, 0, math.degrees(math.atan2(ty, tx))) @ R(0, -90, 0) @ T(0, 0, .012))
# The hinge posts where the jaws meet, both ends.
for x in (Rj, -Rj):
    add(cyl(8, .016, .016, .04), 'BlackIron', T(x, 0, .02))
# The base bar across, the leaf springs out to each side and their sliding collars.
add(cube, 'BlackIron', T(0, 0, .005) @ S(2 * Rj + .05, .03, .01))
for s in (1, -1):
    add(cube, 'BlackIron', T(s * (Rj + .085), 0, .012) @ R(0, s * -6, 0) @ S(.17, .036, .008))
    add(cube, 'BlackIron', T(s * (Rj + .02), 0, .02) @ S(.03, .05, .03))
    add(cube, 'BlackIron', T(s * (Rj + .16), 0, .02) @ S(.02, .04, .02))
# The pan and its dog.
add(cyl(14, .055, .055, .008), 'Iron', T(0, 0, .016))
add(cube, 'BlackIron', T(0, .05, .016) @ S(.012, .1, .006))
# The chain: links alternating, out from the base bar to a ring.
for i in range(5):
    add(torus(.016, .004, 12, 5), 'Rust', T(-Rj - .005 - i * .02, -.03 - i * .022, .006) @ R(0 if i % 2 else 90, 0, 45))
add(torus(.03, .006, 16, 6), 'Rust', T(-Rj - .12, -.16, .006))

me = bpy.data.meshes.new('JawTrap')
bm.normal_update(); bm.to_mesh(me)
for k in slots: me.materials.append(mat(k))
for p in me.polygons: p.use_smooth = False
xs = [v.co.x for v in me.vertices]; ys = [v.co.y for v in me.vertices]; zs = [v.co.z for v in me.vertices]
me.transform(Matrix.Translation(-Vector(((max(xs) + min(xs)) / 2, (max(ys) + min(ys)) / 2, min(zs)))))
o = bpy.data.objects.new('JawTrap', me)
bpy.context.scene.collection.objects.link(o)
o.select_set(True)
bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, 'JawTrap.fbx'), use_selection=True, object_types={'MESH'},
                         bake_space_transform=True, add_leaf_bones=False, bake_anim=False,
                         apply_scale_options='FBX_SCALE_ALL', mesh_smooth_type='FACE')
d = o.dimensions
print(f'JAWTRAP {d.x:.3f} x {d.y:.3f} x {d.z:.3f} m, {len(me.polygons)} faces, slots {slots}')

# Icon and review render: three-quarter view from above, transparent background.
sc = bpy.context.scene
sc.render.engine = 'BLENDER_EEVEE' if 'BLENDER_EEVEE' in [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties['engine'].enum_items] else 'BLENDER_EEVEE_NEXT'
sc.render.film_transparent = True
sc.world = bpy.data.worlds.new('W'); sc.world.use_nodes = True
sc.world.node_tree.nodes['Background'].inputs['Strength'].default_value = .6
cam = bpy.data.objects.new('Cam', bpy.data.cameras.new('Cam')); sc.collection.objects.link(cam); sc.camera = cam
cam.data.type = 'ORTHO'; cam.data.ortho_scale = max(d.x, d.y) * 1.15
cam.location = (.0, -.42, .42); cam.rotation_euler = Euler((math.radians(48), 0, 0))
for name, loc, power in (('Key', (.4, -.5, .8), 45), ('Fill', (-.6, -.2, .4), 14), ('Rim', (0, .6, .5), 25)):
    l = bpy.data.objects.new(name, bpy.data.lights.new(name, 'POINT')); l.data.energy = power; l.location = loc; sc.collection.objects.link(l)
for path, size in ((ICON, 256), (os.path.join(ART, 'JawTrap.png'), 768)):
    sc.render.resolution_x = sc.render.resolution_y = size
    sc.render.filepath = path
    bpy.ops.render.render(write_still=True)
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ART, 'JawTrap.blend'))
