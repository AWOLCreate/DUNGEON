import bpy, os
from mathutils import Vector

base = os.path.join(os.path.dirname(__file__), 'HandPhotoRebuild', 'FeetRefined', 'FullerFingers', 'RelaxedThumbs')
out = os.path.join(base, 'LowerJunction')
os.makedirs(out, exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=os.path.join(base, 'DUNGEON_RelaxedThumbs.blend'))
body = next(o for o in bpy.data.objects if o.type == 'MESH')
rig = bpy.data.objects['DUNGEON_Humanoid']

def offset(z):
    t = max(0.0, min(1.0, (z-1.13)/.25))
    return .045*t*t*(3-2*t)

for v in body.data.vertices:
    weight = sum(g.weight for g in v.groups if 'Thumb' in body.vertex_groups[g.group].name)
    if weight:
        # Lower the fleshy root most; preserve the tip and adjacent fingers.
        v.co.z -= offset(v.co.z)*weight

bpy.context.view_layer.objects.active = rig
bpy.ops.object.mode_set(mode='EDIT')
for bone in rig.data.edit_bones:
    if 'Thumb' in bone.name:
        h, t = bone.head.copy(), bone.tail.copy()
        h.z -= offset(h.z)
        t.z -= offset(t.z)
        bone.head, bone.tail = h, t
bpy.ops.object.mode_set(mode='OBJECT')
bpy.context.scene.render.filepath = os.path.join(out, 'HandOpen.png')
bpy.ops.render.render(write_still=True)
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(out, 'DUNGEON_ThumbJunction.blend'))
bpy.ops.object.select_all(action='DESELECT')
body.select_set(True)
rig.select_set(True)
bpy.ops.export_scene.fbx(filepath=os.path.join(out, 'DUNGEON_ThumbJunction.fbx'), use_selection=True, object_types={'MESH','ARMATURE'}, use_armature_deform_only=True, add_leaf_bones=False, bake_anim=False, axis_forward='-Z', axis_up='Y')
