# Build queue item 7: four-view turnaround sheet for the Pixal3D Multi-View workflow, rendered from a model in Blender.
#   blender -b --factory-startup -P mvsheet.py -- <model.fbx|.glb|.blend> <object name or ''> <out.png> [cell px]
# The weapon stands along +Z (grip low), edge toward +X. Cells: front (looking +Y), left (looking +X), back, right,
# laid out 2x2 as the workflow reads them: front | left / back | right, on a plain light background.
import bpy as b, sys, os, math
import numpy as np
from mathutils import Vector

a = sys.argv[sys.argv.index('--') + 1:]
src, name, out = a[0], a[1], a[2]
cell = int(a[3]) if len(a) > 3 else 1024
for o in list(b.data.objects):
    b.data.objects.remove(o)
if src.lower().endswith('.fbx'):
    b.ops.import_scene.fbx(filepath=src)
elif src.lower().endswith(('.glb', '.gltf')):
    b.ops.import_scene.gltf(filepath=src)
else:
    with b.data.libraries.load(src) as (fr, to):
        to.objects = fr.objects
    for o in to.objects:
        b.context.scene.collection.objects.link(o)
sc = b.context.scene
meshes = [o for o in sc.objects if o.type == 'MESH']
if name:
    keep = [o for o in meshes if o.name == name or o.name.split('.')[0] == name]
    for o in meshes:
        if o not in keep:
            b.data.objects.remove(o)
    meshes = keep
    for o in meshes:
        o.parent = None
        o.location = (0, 0, 0)
b.context.view_layer.update()
# models with no material render white: give them plain iron so the generated texture isn't blank
iron = b.data.materials.new('iron')
iron.use_nodes = True
iron.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (.32, .33, .35, 1)
iron.node_tree.nodes['Principled BSDF'].inputs['Metallic'].default_value = .6
iron.node_tree.nodes['Principled BSDF'].inputs['Roughness'].default_value = .45
for o in meshes:
    if not o.data.materials:
        o.data.materials.append(iron)
if len(a) > 4 and a[4] == 'paint':
    # an untextured model: iron head above the given share of its length, leather grip at the bottom, wood between
    def mat(n, col, met, rough):
        m = b.data.materials.new(n)
        m.use_nodes = True
        p = m.node_tree.nodes['Principled BSDF']
        p.inputs['Base Color'].default_value = col
        p.inputs['Metallic'].default_value = met
        p.inputs['Roughness'].default_value = rough
        return m
    head = float(a[5]) if len(a) > 5 else .72
    mats = [iron, mat('wood', (.30, .17, .08, 1), 0, .7), mat('leather', (.12, .07, .05, 1), 0, .8)]
    for o in meshes:
        o.data.materials.clear()
        for m in mats:
            o.data.materials.append(m)
        zs = [(o.matrix_world @ v.co).z for v in o.data.vertices]
        z0, z1 = min(zs), max(zs)
        for p in o.data.polygons:
            t = ((o.matrix_world @ p.center).z - z0) / (z1 - z0)
            p.material_index = 0 if t > head or t < .04 else (2 if t < .3 else 1)
pts = np.array([(o.matrix_world @ v.co)[:] for o in meshes for v in o.data.vertices])
lo, hi = pts.min(0), pts.max(0)
c = (lo + hi) / 2
size = (hi - lo).max() * 1.08

cam = b.data.objects.new('cam', b.data.cameras.new('cam'))
sc.collection.objects.link(cam)
cam.data.type = 'ORTHO'
cam.data.ortho_scale = size
sc.camera = cam
for ang, en in ((50, 3.0), (-130, 1.2)):
    s = b.data.objects.new('sun', b.data.lights.new('sun', 'SUN'))
    s.data.energy = en
    s.rotation_euler = (math.radians(55), 0, math.radians(ang))
    sc.collection.objects.link(s)
w = sc.world or b.data.worlds.new('w')
sc.world = w
w.use_nodes = True
w.node_tree.nodes['Background'].inputs[0].default_value = (.55, .55, .58, 1)
w.node_tree.nodes['Background'].inputs[1].default_value = .9
sc.render.engine = 'BLENDER_EEVEE'
sc.render.resolution_x = sc.render.resolution_y = cell
sc.render.film_transparent = True
sc.view_settings.view_transform = 'Standard'

views = {'front': (0, -1), 'left': (1, 0), 'back': (0, 1), 'right': (-1, 0)}
tiles = {}
tmp = os.path.splitext(out)[0]
for v, (dx, dy) in views.items():
    cam.location = Vector((c[0] + dx * 5, c[1] + dy * 5, c[2]))
    cam.rotation_euler = (math.radians(90), 0, math.atan2(dx, -dy))
    sc.render.filepath = f'{tmp}_{v}.png'
    b.ops.render.render(write_still=True)
    im = b.data.images.load(sc.render.filepath)
    px = np.array(im.pixels[:]).reshape(cell, cell, 4)
    rgb = px[..., :3] * px[..., 3:] + (1 - px[..., 3:]) * .93   # light grey background
    tiles[v] = rgb
sheet = np.ones((cell * 2, cell * 2, 3))
# Blender pixel rows run bottom-up: the bottom half of the array is the top of the picture
sheet[cell:, :cell], sheet[cell:, cell:] = tiles['front'], tiles['left']
sheet[:cell, :cell], sheet[:cell, cell:] = tiles['back'], tiles['right']
img = b.data.images.new('sheet', cell * 2, cell * 2)
img.pixels = np.concatenate([sheet, np.ones((cell * 2, cell * 2, 1))], 2).ravel()
img.filepath_raw = out
img.file_format = 'PNG'
img.save()
print('MVSHEET', out, 'size %.3f' % size)
