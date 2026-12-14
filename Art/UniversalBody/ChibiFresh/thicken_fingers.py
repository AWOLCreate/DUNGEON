import bpy, os, math, json
from mathutils import Vector, Quaternion
base=os.path.join(os.path.dirname(__file__),'HandPhotoRebuild','FeetRefined')
out=os.path.join(base,'FullerFingers');os.makedirs(out,exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=os.path.join(base,'DUNGEON_FeetRefined_Rigged.blend'))
body=next(o for o in bpy.data.objects if o.type=='MESH');rig=bpy.data.objects['DUNGEON_Humanoid']
digits=['Index','Middle','Ring','Little'];changed=0
def segment(p,a,b):
    d=b-a;t=max(0,min(1,(p-a).dot(d)/d.length_squared));return a+d*t
for v in body.data.vertices:
    side='Left' if v.co.x>0 else 'Right'
    if abs(v.co.x)<.63 or v.co.z>1.27:continue
    thumb=sum(g.weight for g in v.groups if 'Thumb' in body.vertex_groups[g.group].name)
    if thumb>.02:continue
    choices=[]
    for digit in digits:
        for j in range(1,4):
            bone=rig.data.bones[side+digit+str(j)]
            q=segment(v.co,bone.head_local,bone.tail_local)
            choices.append(((v.co-q).length,q,digit))
    dist,q,digit=min(choices,key=lambda x:x[0])
    if dist>.063:continue
    root=rig.data.bones[side+digit+'1'].head_local.z
    t=max(0,min(1,(root-v.co.z)/.065));fade=t*t*(3-2*t)
    v.co=q+(v.co-q)*(1+.22*fade);changed+=1
scene=bpy.context.scene;cam=scene.camera
cam.location=(4,-2,1.36);cam.rotation_euler=(Vector((.79,-.05,1.28))-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.ortho_scale=.78
scene.render.filepath=os.path.join(out,'HandOpen.png');bpy.ops.render.render(write_still=True)
for pb in rig.pose.bones:
    if any(d in pb.name for d in digits):
        axis=pb.bone.matrix_local.to_3x3().inverted()@Vector((0,1 if pb.name.startswith('Left') else -1,0))
        pb.rotation_mode='QUATERNION';pb.rotation_quaternion=Quaternion(axis,.65)
scene.render.filepath=os.path.join(out,'HandCurl.png');bpy.ops.render.render(write_still=True)
for pb in rig.pose.bones:pb.rotation_mode='XYZ';pb.rotation_euler=(0,0,0)
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(out,'DUNGEON_FullerFingers_Rigged.blend'))
bpy.ops.object.select_all(action='DESELECT');body.select_set(True);rig.select_set(True)
bpy.ops.export_scene.fbx(filepath=os.path.join(out,'DUNGEON_FullerFingers_Rigged.fbx'),use_selection=True,object_types={'MESH','ARMATURE'},use_armature_deform_only=True,add_leaf_bones=False,bake_anim=False,axis_forward='-Z',axis_up='Y')
print('Finger vertices adjusted:',changed)
