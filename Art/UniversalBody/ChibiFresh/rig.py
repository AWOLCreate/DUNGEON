# This executes inside the build scene after the base-mesh turnaround.
bpy.ops.object.select_all(action='DESELECT')
armdata=bpy.data.armatures.new('HumanoidSkeleton')
rig=bpy.data.objects.new('DUNGEON_Humanoid',armdata); bpy.context.collection.objects.link(rig)
rig.select_set(True); bpy.context.view_layer.objects.active=rig
bpy.ops.object.mode_set(mode='EDIT')
def bone(name,a,b,parent=None,deform=True):
    eb=armdata.edit_bones.new(name); eb.head=a; eb.tail=b; eb.use_deform=deform
    if parent: eb.parent=armdata.edit_bones[parent]
    return eb
bone('Root',(0,0,0),(0,0,.2),deform=False)
bone('Hips',(0,0,1.4),(0,0,1.65),'Root')
bone('Spine',(0,0,1.65),(0,0,1.95),'Hips')
bone('Chest',(0,0,1.95),(0,0,2.3),'Spine')
bone('Neck',(0,0,2.3),(0,0,2.57),'Chest')
bone('Head',(0,0,2.57),(0,0,3.3),'Neck')
for s,side in [(1,'Left'),(-1,'Right')]:
    def P(x,y,z):return (s*(x+max(0,2.35-z)*.20),y,z)
    bone(side+'Shoulder',P(.08,0,2.28),P(.38,0,2.28),'Chest')
    bone(side+'UpperArm',P(.38,0,2.28),P(.48,0,1.93),side+'Shoulder')
    bone(side+'LowerArm',P(.48,0,1.93),P(.56,-.025,1.48),side+'UpperArm')
    bone(side+'Hand',P(.56,-.025,1.48),P(.59,-.025,1.25),side+'LowerArm')
    for digit,path in hand_paths[s].items():
        parent=side+'Hand'
        for j in range(3):
            name=side+digit+str(j+1); bone(name,path[j],path[j+1],parent); parent=name
    def P(x,y,z):return (s*x,y,z)
    bone(side+'UpperLeg',P(.235,0,1.45),P(.34,-.035,.91),'Hips')
    bone(side+'LowerLeg',P(.34,-.035,.91),P(.38,0,.22),side+'UpperLeg')
    bone(side+'Foot',P(.38,0,.22),P(.38,-.28,.11),side+'LowerLeg')
    bone(side+'Toes',P(.38,-.28,.11),P(.38,-.44,.09),side+'Foot')
bpy.ops.object.mode_set(mode='OBJECT')
body.select_set(True); bpy.context.view_layer.objects.active=rig
bpy.ops.object.parent_set(type='ARMATURE_AUTO')
# Replace remote limb influence on the torso with smooth axial weights.
def smooth(a,b,x):
    t=max(0,min(1,(x-a)/(b-a))); return t*t*(3-2*t)
for v in body.data.vertices:
    x,y,z=v.co; ax=abs(x)
    if 1.35<z<2.3 and ax<.44:
        blend=(1-smooth(.30,.44,ax))*smooth(1.35,1.58,z)*(1-smooth(2.10,2.30,z))
        if blend<=0:continue
        weights={g.group:g.weight*(1-blend) for g in v.groups}
        if z<1.8:
            t=smooth(1.5,1.8,z); axial={'Hips':1-t,'Spine':t}
        else:
            t=smooth(1.8,2.12,z); axial={'Spine':1-t,'Chest':t}
        for name,w in axial.items():
            group=body.vertex_groups.get(name) or body.vertex_groups.new(name=name)
            weights[group.index]=weights.get(group.index,0)+w*blend
        for g in list(v.groups):body.vertex_groups[g.group].remove([v.index])
        for idx,w in weights.items():
            if w>1e-6:body.vertex_groups[idx].add([v.index],w,'REPLACE')
bpy.context.view_layer.objects.active=body
# Isolate the lower fingers from adjacent digits and blend smoothly at knuckles.
for v in body.data.vertices:
    side='Left' if v.co.x>0 else 'Right'; s=1 if v.co.x>0 else -1
    if abs(v.co.x)<.62 or v.co.z>1.30 or v.co.z<.95:continue
    candidates=[]
    for digit,path in hand_paths[s].items():
        if digit=='Thumb':continue
        a=Vector(path[0]);b=Vector(path[-1])
        t=max(0,min(1,(a.z-v.co.z)/(a.z-b.z)))
        center=a.lerp(b,t)
        candidates.append(((Vector((v.co.x,v.co.y,0))-Vector((center.x,center.y,0))).length,digit,path,t))
    dist,digit,path,t=min(candidates,key=lambda a:a[0])
    if dist>.065 or v.co.z>path[0][2]:continue
    blend=smooth(0,.20,t)
    weights={g.group:g.weight*(1-blend) for g in v.groups}
    values=[math.exp(-((t-c)/.22)**2) for c in [.20,.60,.90]]
    total=sum(values)
    for j,w in enumerate(values):
        idx=body.vertex_groups[side+digit+str(j+1)].index
        weights[idx]=weights.get(idx,0)+blend*w/total
    for g in list(v.groups):body.vertex_groups[g.group].remove([v.index])
    for idx,w in weights.items():
        if w>1e-6:body.vertex_groups[idx].add([v.index],w,'REPLACE')
bpy.ops.object.mode_set(mode='WEIGHT_PAINT')
bpy.ops.object.vertex_group_limit_total(limit=4)
bpy.ops.object.vertex_group_normalize_all(lock_active=False)
bpy.ops.object.mode_set(mode='OBJECT')
bpy.ops.object.select_all(action='DESELECT'); body.select_set(True); bpy.context.view_layer.objects.active=body
bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.smart_project(island_margin=.02); bpy.ops.object.mode_set(mode='OBJECT')
report['stage']='Automatically skinned humanoid prototype; not production validated'
report['bones']=len(armdata.bones)
report['unweighted_vertices']=sum(not v.groups for v in body.data.vertices)
report['max_influences']=max(len(v.groups) for v in body.data.vertices)
report['remaining']=['Manual deformation topology','Detailed weight refinement','IK/FK controls','Unity Avatar validation','Reference match review']
with open(os.path.join(OUT,'validation.json'),'w') as f:json.dump(report,f,indent=2)
rig.show_in_front=True
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT,'DUNGEON_DrawingMatch_Rigged.blend'))
rig.select_set(True)
bpy.ops.export_scene.fbx(filepath=os.path.join(OUT,'DUNGEON_DrawingMatch_Rigged.fbx'),use_selection=True,object_types={'ARMATURE','MESH'},add_leaf_bones=False,bake_anim=False,axis_forward='-Z',axis_up='Y')
for name,angle in [('LeftLowerArm',-60),('RightLowerArm',-40),('LeftLowerLeg',45)]:
    pb=rig.pose.bones[name]; pb.rotation_mode='XYZ'; pb.rotation_euler.x=math.radians(angle)
cam.location=(5,-8,3); aim(cam,(0,0,1.7)); scene.render.filepath=os.path.join(OUT,'BendTest.png'); bpy.ops.render.render(write_still=True)
for pb in rig.pose.bones:pb.rotation_euler=(0,0,0)
tests={
    'ArmsRaised':{'LeftUpperArm':(0,0,-1.1),'RightUpperArm':(0,0,1.1)},
    'Crouch':{'LeftUpperLeg':(-.65,0,0),'RightUpperLeg':(-.65,0,0),'LeftLowerLeg':(1.0,0,0),'RightLowerLeg':(1.0,0,0)},
    'FingerCurl':{side+digit+str(j):(0,0,-.6) for side in ['Left','Right'] for digit in ['Index','Middle','Ring','Little'] for j in [1,2,3]}
}
for name,poses in tests.items():
    for pb in rig.pose.bones:pb.rotation_mode='XYZ'; pb.rotation_euler=(0,0,0)
    for bn,angles in poses.items():rig.pose.bones[bn].rotation_euler=angles
    if name=='FingerCurl':
        from mathutils import Quaternion
        for bn in poses:
            pb=rig.pose.bones[bn]
            axis=pb.bone.matrix_local.to_3x3().inverted() @ Vector((0,1 if bn.startswith('Left') else -1,0))
            pb.rotation_mode='QUATERNION'; pb.rotation_quaternion=Quaternion(axis,.65)
    if name=='FingerCurl':
        cam.location=(4,-2,1.36);aim(cam,(.79,-.05,1.28));cam.data.ortho_scale=.78
    scene.render.filepath=os.path.join(OUT,name+'.png'); bpy.ops.render.render(write_still=True)
for pb in rig.pose.bones:
    pb.rotation_mode='XYZ'; pb.rotation_euler=(0,0,0)
for name,pos in [('HandBack',(4,-2,1.36)),('HandPalm',(-3,-2,1.36)),('HandSide',(.80,-5,1.30))]:
    cam.location=pos;aim(cam,(.79,-.05,1.28));cam.data.ortho_scale=.78
    scene.render.filepath=os.path.join(OUT,name+'.png');bpy.ops.render.render(write_still=True)
# Independently reimport the FBX, checking that the skeleton, UVs and skin survive.
existing=set(bpy.data.objects)
bpy.ops.import_scene.fbx(filepath=os.path.join(OUT,'DUNGEON_DrawingMatch_Rigged.fbx'))
imported=[o for o in bpy.data.objects if o not in existing]
report['fbx_roundtrip']={'meshes':sum(o.type=='MESH' for o in imported),'armatures':sum(o.type=='ARMATURE' for o in imported),'bones':[len(o.data.bones) for o in imported if o.type=='ARMATURE'],'uv_layers':[len(o.data.uv_layers) for o in imported if o.type=='MESH']}
with open(os.path.join(OUT,'validation.json'),'w') as f:json.dump(report,f,indent=2)
