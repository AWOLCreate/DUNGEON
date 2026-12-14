import bpy, os, math, json, bmesh
from mathutils import Vector, Quaternion
base=os.path.join(os.path.dirname(__file__),'AnatomyRebuild','FeetRefined')
out=os.path.join(base,'NaturalHands');os.makedirs(out,exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=os.path.join(base,'DUNGEON_FeetRefined_Rigged.blend'))
body=next(o for o in bpy.data.objects if o.type=='MESH');rig=bpy.data.objects['DUNGEON_Humanoid']
names={g.index:g.name for g in body.vertex_groups}
for v in body.data.vertices:
    x,y,z=v.co
    if abs(x)<.62 or not 1.0<z<1.52:continue
    thumb=sum(g.weight for g in v.groups if 'Thumb' in names[g.group])
    # Reposition the whole thumb away from the index, with more distal length.
    t=max(0,min(1,(1.43-z)/.18))
    v.co.y-=thumb*(.025+.075*t)
    v.co.z-=thumb*.025*t
    # Pull the soft interdigital saddles back toward the knuckle line.
    valley=sum(math.exp(-((y-c)/.021)**2) for c in [-.125,-.025,.075])
    v.co.z+=.027*min(1,valley)*math.exp(-((z-1.245)/.065)**2)*(1-thumb)
bpy.context.view_layer.objects.active=rig
bpy.ops.object.mode_set(mode='EDIT')
for eb in rig.data.edit_bones:
    if 'Thumb' not in eb.name:continue
    for point in [eb.head,eb.tail]:
        t=max(0,min(1,(1.43-point.z)/.18))
        point.y-=.025+.075*t;point.z-=.025*t
bpy.ops.object.mode_set(mode='OBJECT')
scene=bpy.context.scene;cam=scene.camera
cam.location=(4,-2,1.36);cam.rotation_euler=(Vector((.79,-.06,1.29))-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.ortho_scale=.75
scene.render.filepath=os.path.join(out,'HandOpen.png');bpy.ops.render.render(write_still=True)
for pb in rig.pose.bones:
    if any(d in pb.name for d in ['Index','Middle','Ring','Little']):
        axis=pb.bone.matrix_local.to_3x3().inverted()@Vector((0,1 if pb.name.startswith('Left') else -1,0))
        pb.rotation_mode='QUATERNION';pb.rotation_quaternion=Quaternion(axis,.65)
scene.render.filepath=os.path.join(out,'HandGrip.png');bpy.ops.render.render(write_still=True)
for pb in rig.pose.bones:pb.rotation_mode='XYZ';pb.rotation_euler=(0,0,0)
bm=bmesh.new();bm.from_mesh(body.data)
report={'nonmanifold_edges':sum(not e.is_manifold for e in bm.edges),'vertices':len(body.data.vertices),'max_influences':max(len(v.groups) for v in body.data.vertices),'status':'Hand anatomy revision; game topology and Unity validation still required'};bm.free()
with open(os.path.join(out,'validation.json'),'w') as f:json.dump(report,f,indent=2)
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(out,'DUNGEON_NaturalHands_Rigged.blend'))
bpy.ops.object.select_all(action='DESELECT');body.select_set(True);rig.select_set(True)
bpy.ops.export_scene.fbx(filepath=os.path.join(out,'DUNGEON_NaturalHands_Rigged.fbx'),use_selection=True,object_types={'ARMATURE','MESH'},use_armature_deform_only=True,add_leaf_bones=False,bake_anim=False,axis_forward='-Z',axis_up='Y')
