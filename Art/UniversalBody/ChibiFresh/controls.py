import bpy, os, math, json
from mathutils import Vector
out=os.path.join(os.path.dirname(__file__),os.environ.get('DUNGEON_VARIANT','AnatomyRebuild'))
bpy.ops.wm.open_mainfile(filepath=os.path.join(out,'DUNGEON_DrawingMatch_Rigged.blend'))
rig=bpy.data.objects['DUNGEON_Humanoid']
bpy.context.view_layer.objects.active=rig
bpy.ops.object.select_all(action='DESELECT'); rig.select_set(True)
configs=[]
for pb in rig.pose.bones:
    for c in list(pb.constraints):
        if c.type=='IK':
            c.driver_remove('influence')
            pb.constraints.remove(c)
bpy.ops.object.mode_set(mode='EDIT')
for eb in list(rig.data.edit_bones):
    if eb.name.startswith(('CTRL_','POLE_')):rig.data.edit_bones.remove(eb)
for side in ['Left','Right']:
    for limb,upper,lower in [('Arm','UpperArm','LowerArm'),('Leg','UpperLeg','LowerLeg')]:
        a=rig.data.edit_bones[side+upper]; b=rig.data.edit_bones[side+lower]
        target=rig.data.edit_bones.new('CTRL_'+side+limb)
        target.head=b.tail; target.tail=b.tail+Vector((0,0,.13)); target.use_deform=False
        target.parent=rig.data.edit_bones['Root']
        pole=rig.data.edit_bones.new('POLE_'+side+limb)
        pole.head=b.head+Vector((0,-.7 if limb=='Leg' else .7,0)); pole.tail=pole.head+Vector((0,0,.12))
        pole.use_deform=False; pole.parent=rig.data.edit_bones['Root']
        configs.append((side+limb,side+upper,side+lower,target.name,pole.name))
bpy.ops.object.mode_set(mode='POSE')
checks={}
for key,upper,lower,target,pole in configs:
    pb=rig.pose.bones[lower]; original=pb.head.copy()
    c=pb.constraints.new('IK'); c.name=key+'_IK'; c.target=rig; c.subtarget=target
    c.pole_target=rig; c.pole_subtarget=pole; c.chain_count=2; c.use_stretch=False
    best=(1e9,0)
    for i in range(72):
        c.pole_angle=-math.pi+i*math.tau/72
        bpy.context.view_layer.update()
        error=(pb.head-original).length
        if error<best[0]:best=(error,c.pole_angle)
    c.pole_angle=best[1]
    rig[key+'_IK']=0.0
    rig.id_properties_ui(key+'_IK').update(min=0,max=1,description='0 FK bone posing; 1 IK target and pole control')
    driver=c.driver_add('influence').driver; driver.type='SCRIPTED'
    var=driver.variables.new(); var.name='blend'; var.type='SINGLE_PROP'
    var.targets[0].id=rig; var.targets[0].data_path='["'+key+'_IK"]'; driver.expression='blend'
    checks[key]={'rest_joint_error_at_IK':best[0],'pole_angle':best[1]}
bpy.ops.object.mode_set(mode='OBJECT')
bpy.context.view_layer.update()
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(out,'DUNGEON_DrawingMatch_Rigged.blend'))
with open(os.path.join(out,'controls_validation.json'),'w') as f:json.dump(checks,f,indent=2)
with open(os.path.join(out,'validation.json')) as f:report=json.load(f)
report['stage']='Rigged anatomy revision with corrected torso weights and IK controls; production validation incomplete'
report['blender_bones']=len(rig.data.bones)
report['remaining']=[x for x in report['remaining'] if x!='IK/FK controls']
report['ik_checks']=checks
with open(os.path.join(out,'validation.json'),'w') as f:json.dump(report,f,indent=2)
