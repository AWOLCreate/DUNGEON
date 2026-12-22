# Review pictures of a staged weapon: textured, in perspective, from the front, the back and the bearer's eye.
#   blender -b --factory-startup -P look.py -- <fbx> <base png> <out png> [label]
# Frame as fit.py writes it: length +Z, hand point at the origin, a shield's face toward -Y (the bearer at +Y).
import bpy as b, sys, math, os
import numpy as np
from mathutils import Vector as V
a = sys.argv[sys.argv.index('--') + 1:]
fbx, png, out = a[:3]
b.ops.wm.read_factory_settings(use_empty=True)
sc = b.context.scene
b.ops.import_scene.fbx(filepath=fbx)
obs = [o for o in sc.objects if o.type == 'MESH']
for o in obs:
    o.location = (0, 0, 0)
    o.hide_render = 'LOD' in o.name
m = b.data.materials.new('m')
m.use_nodes = True
nt = m.node_tree
bs = nt.nodes['Principled BSDF']
tx = nt.nodes.new('ShaderNodeTexImage')
tx.image = b.data.images.load(png)
nt.links.new(tx.outputs['Color'], bs.inputs['Base Color'])
bs.inputs['Roughness'].default_value = .6
for o in obs:
    o.data.materials.clear()
    o.data.materials.append(m)
b.context.view_layer.update()
o = [o for o in obs if 'LOD' not in o.name][0]
P = np.array([tuple(o.matrix_world @ v.co) for v in o.data.vertices])
lo, hi = P.min(0), P.max(0)
c = V(((lo + hi) / 2).tolist())
R = float(np.linalg.norm(hi - lo)) / 2
sc.render.engine = 'BLENDER_EEVEE' if 'BLENDER_EEVEE' in [e.identifier for e in b.types.RenderSettings.bl_rna.properties['engine'].enum_items] else 'BLENDER_EEVEE_NEXT'
sc.render.resolution_x, sc.render.resolution_y = 640, 720
w = b.data.worlds.new('w')
sc.world = w
w.use_nodes = True
w.node_tree.nodes['Background'].inputs['Color'].default_value = (.55, .62, .72, 1)
w.node_tree.nodes['Background'].inputs['Strength'].default_value = 1.0
sun = b.data.objects.new('sun', b.data.lights.new('sun', 'SUN'))
sun.data.energy = 3
sun.rotation_euler = (math.radians(50), 0, math.radians(30))
sc.collection.objects.link(sun)
cam = b.data.objects.new('cam', b.data.cameras.new('cam'))
sc.collection.objects.link(cam)
sc.camera = cam
cam.data.lens = 50
shots = []
views = [((-.55, -1, .35), c, 2.9), ((.55, 1, .3), c, 2.9), ((.15, 1, .25), V((0, 0, 0)), 1.5)]
for d, tgt, k in views:
    d = V(d).normalized()
    cam.location = tgt + d * R * k
    cam.rotation_euler = (-d).to_track_quat('-Z', 'Y').to_euler()
    fn = out + '_%d.png' % len(shots)
    sc.render.filepath = fn
    b.ops.render.render(write_still=True)
    shots.append(fn)
strip = []
for fn in shots:
    im = b.data.images.load(fn)
    strip.append(np.array(im.pixels[:], dtype=np.float32).reshape(720, 640, 4))
    b.data.images.remove(im)
    os.remove(fn)
sheet = np.concatenate(strip, axis=1)
im = b.data.images.new('sheet', sheet.shape[1], sheet.shape[0], alpha=True)
im.pixels[:] = sheet.ravel()
im.filepath_raw = out
im.file_format = 'PNG'
im.save()
print('LOOK wrote', out)
