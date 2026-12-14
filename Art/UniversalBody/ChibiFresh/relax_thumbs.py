import bpy, os, math
from mathutils import Vector, Matrix

base = os.path.join(os.path.dirname(__file__), 'HandPhotoRebuild', 'FeetRefined', 'FullerFingers')
out = os.path.join(base, 'RelaxedThumbs')
os.makedirs(out, exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=os.path.join(base, 'DUNGEON_FullerFingers_Rigged.blend'))
body = next(o for o in bpy.data.objects if o.type == 'MESH')
rig = bpy.data.objects['DUNGEON_Humanoid']
pivots = {s: rig.data.bones[s+'Thumb1'].head_local.copy() for s in ['Left','Right']}
for v in body.data.vertices:
    side = 'Left' if v.co.x > 0 else 'Right'
    weight = sum(g.weight for g in v.groups if body.vertex_groups[g.group].name.startswith(side+'Thumb'))
    if weight > 0:
        pivot = pivots[side]
        rot = Matrix.Rotation(math.radians(20)*weight, 3, 'X')
        v.co = pivot + rot @ (v.co-pivot)
bpy.context.view_layer.objects.active = rig
bpy.ops.object.mode_set(mode='EDIT')
rot = Matrix.Rotation(math.radians(20), 3, 'X')
for side, pivot in pivots.items():
    for j in range(1,4):
        bone = rig.data.edit_bones[side+'Thumb'+str(j)]
        bone.head = pivot + rot @ (bone.head-pivot)
        bone.tail = pivot + rot @ (bone.tail-pivot)
bpy.ops.object.mode_set(mode='OBJECT')
scene = bpy.context.scene
scene.render.filepath = os.path.join(out, 'HandOpen.png')
bpy.ops.render.render(write_still=True)
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(out, 'DUNGEON_RelaxedThumbs.blend'))
bpy.ops.object.select_all(action='DESELECT')
body.select_set(True)
rig.select_set(True)
bpy.ops.export_scene.fbx(filepath=os.path.join(out, 'DUNGEON_RelaxedThumbs.fbx'), use_selection=True, object_types={'MESH','ARMATURE'}, use_armature_deform_only=True, add_leaf_bones=False, bake_anim=False, axis_forward='-Z', axis_up='Y')
