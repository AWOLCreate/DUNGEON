"""Rebuilds Assets/CharacterValidation/DungeonMotion.fbx: Art/PhaseVII/KistaHands.blend, the QA-011 shoulder fix
(Art/QA/Tools/shoulder_probe.py fix), then hands_x.reshape. Without hands_x the output is byte-identical in vertices and
bones to the body that shipped before (checked).
  blender -b <copy of KistaHands.blend> --python Art/PhaseX/Hands/build_body.py -- <out dir>
"""
import bpy,sys,os,runpy,importlib.util
here=os.path.dirname(os.path.abspath(__file__))
out=sys.argv[sys.argv.index('--')+1]
sys.argv=[sys.argv[0],'--',out,'fix']
runpy.run_path(os.path.join(here,'..','..','QA','Tools','shoulder_probe.py'),run_name='__main__')
spec=importlib.util.spec_from_file_location('hands_x',os.path.join(here,'hands_x.py'));hx=importlib.util.module_from_spec(spec);spec.loader.exec_module(hx)
rig=bpy.data.objects['DUNGEON_Humanoid'];mesh=next(o for o in bpy.context.scene.objects if o.type=='MESH')
for pb in rig.pose.bones:pb.matrix_basis.identity()
bpy.context.view_layer.update()
print('HANDS moved',hx.reshape(rig,mesh))
print('HANDS palm',hx.thin_palm(rig,mesh))
print('HANDS reweighted',hx.reweight(rig,mesh))
bpy.ops.object.select_all(action='DESELECT')
for o in (mesh,rig):o.hide_set(False);o.select_set(True)
bpy.context.view_layer.objects.active=rig
bpy.ops.export_scene.fbx(filepath=os.path.join(out,'DungeonMotion.fbx'),use_selection=True,object_types={'MESH','ARMATURE'},use_armature_deform_only=True,add_leaf_bones=False,bake_anim=False,axis_forward='-Z',axis_up='Y')
print('HANDS exported',os.path.join(out,'DungeonMotion.fbx'))
