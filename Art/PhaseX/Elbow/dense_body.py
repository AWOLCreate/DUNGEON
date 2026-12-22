# dense copy (same surface, same weights, only subdivided) so the project's test has enough palm faces to measure against
import bpy,sys
i,o=sys.argv[1:]
bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=i)
m=[x for x in bpy.data.objects if x.type=='MESH'][0];bpy.context.view_layer.objects.active=m
s=m.modifiers.new('s','SUBSURF');s.subdivision_type='CATMULL_CLARK';s.levels=2
bpy.ops.object.modifier_move_to_index(modifier='s',index=0);bpy.ops.object.modifier_apply(modifier='s')
bpy.ops.object.select_all(action='SELECT');bpy.ops.export_scene.fbx(filepath=o,object_types={'MESH','ARMATURE'},use_armature_deform_only=True,add_leaf_bones=False,bake_anim=False,axis_forward='-Z',axis_up='Y')
