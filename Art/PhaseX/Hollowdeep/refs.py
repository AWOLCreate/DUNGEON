# Reference images for Pixal3D: one clean 1024 px render per hard-surface piece, from the hand-built model with its
# palette textures, on a plain light background, all under the same light and camera (the shared style sheet, so the
# remade props match each other and the kit). Three-quarter front view from a little above, which shows the front and
# one side; Pixal3D guesses the back, so every result is checked from all sides after import.
# Run from the project root:  blender -b Art/PhaseX/Hollowdeep/HollowProps.blend -P Art/PhaseX/Hollowdeep/refs.py -- Cart Crate ...
#                        or:  blender -b Art/PhaseX/Hollowdeep/Hollowdeep.blend -P ... -- FireCup Seal ...
# Writes Art/PhaseX/Hollowdeep/Refs/<Name>.png.
import bpy as b, sys, os, math
from mathutils import Vector as V
here = os.path.dirname(os.path.abspath(__file__))
names = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
out = os.path.join(here, 'Refs'); os.makedirs(out, exist_ok=True)
sc = b.context.scene
eng = [e.identifier for e in b.types.RenderSettings.bl_rna.properties['engine'].enum_items]
sc.render.engine = 'BLENDER_EEVEE' if 'BLENDER_EEVEE' in eng else 'BLENDER_EEVEE_NEXT'
sc.render.resolution_x = sc.render.resolution_y = 1024
sc.render.film_transparent = False
sc.view_settings.view_transform = 'Standard'
w = b.data.worlds.new('Studio'); w.use_nodes = True
w.node_tree.nodes['Background'].inputs[0].default_value = (.82, .82, .82, 1); w.node_tree.nodes['Background'].inputs[1].default_value = .9
sc.world = w
for ob in list(sc.objects):
    if ob.type in ('CAMERA', 'LIGHT'): b.data.objects.remove(ob)
def light(rot, energy, size=8):
    ld = b.data.lights.new('L', 'SUN'); ld.energy = energy; ld.angle = math.radians(size)
    lo = b.data.objects.new('L', ld); lo.rotation_euler = rot; sc.collection.objects.link(lo)
light((math.radians(50), 0, math.radians(35)), 3.2)
light((math.radians(65), 0, math.radians(-120)), 1.0, 20)
cam = b.data.cameras.new('Ref'); cam.lens = 50; cam.sensor_width = 36
co = b.data.objects.new('Ref', cam); sc.collection.objects.link(co); sc.camera = co
meshes = [o for o in sc.objects if o.type == 'MESH']
for name in names:
    target = next((o for o in meshes if o.name == name), None)
    if not target: print('REF missing', name); continue
    for o in meshes: o.hide_render = o is not target
    corners = [target.matrix_world @ V(c) for c in target.bound_box]
    lo = V((min(c.x for c in corners), min(c.y for c in corners), min(c.z for c in corners)))
    hi = V((max(c.x for c in corners), max(c.y for c in corners), max(c.z for c in corners)))
    mid = (lo + hi) / 2; radius = (hi - lo).length / 2
    yaw, pitch = math.radians(-32), math.radians(18)      # front is -Y in Blender (Unity +Z faces the camera at 0)
    d = radius / math.tan(math.atan(18 / 50)) * 1.12
    co.location = mid + V((math.sin(-yaw) * math.cos(pitch) * -1, -math.cos(yaw) * math.cos(pitch), math.sin(pitch))) * d
    co.location = mid + V((math.sin(yaw) * math.cos(pitch), -math.cos(yaw) * math.cos(pitch), math.sin(pitch))) * d
    co.rotation_euler = (mid - co.location).to_track_quat('-Z', 'Y').to_euler()
    sc.render.filepath = os.path.join(out, name + '.png')
    b.ops.render.render(write_still=True)
    print('REF', name, [round(v, 2) for v in (hi - lo)])
