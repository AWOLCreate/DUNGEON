import bpy
src = r'C:\Users\Titan\Documents\Dungeon\Assets\TestHumanoid\Hitem3d_TestRig.blend'
out = r'C:\Users\Titan\Documents\Dungeon\Assets\TestHumanoid\Hitem3d_TestRig.fbx'
bpy.ops.wm.open_mainfile(filepath=src)
bpy.ops.object.select_all(action='DESELECT')
for obj in bpy.data.objects:
    if obj.type in {'ARMATURE', 'MESH'}:
        obj.select_set(True)
        bpy.context.view_layer.objects.active = obj
bpy.ops.export_scene.fbx(
    filepath=out,
    use_selection=True,
    object_types={'ARMATURE','MESH'},
    add_leaf_bones=False,
    bake_anim=False,
    path_mode='AUTO',
    axis_forward='-Z',
    axis_up='Y',
    use_space_transform=True,
    bake_space_transform=True,
)
print('EXPORTED', out)
