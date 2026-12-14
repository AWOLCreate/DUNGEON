import bpy, json, os
from mathutils import Vector, Quaternion, Matrix
arm=bpy.data.objects['DUNGEON_Humanoid']
P=arm.pose.bones; B=arm.data.bones
bpy.context.view_layer.objects.active=arm
arm.animation_data_create(); arm.animation_data.action=None
for p in P:
    p.rotation_mode='QUATERNION'; p.rotation_quaternion=(1,0,0,0); p.location=(0,0,0)
    for c in p.constraints: c.mute=True
bpy.context.view_layer.update()
def aim(name,to,roll=None):
    p=P[name]; to=Vector(to).normalized()
    m=p.matrix.copy(); y=(m.to_3x3()@Vector((0,1,0))).normalized()
    q=y.rotation_difference(to).to_matrix().to_4x4()
    head=Matrix.Translation(m.translation)
    p.matrix=head@q@head.inverted()@m
    bpy.context.view_layer.update()
    if roll is not None:
        # turn about the bone's own length so its local Z looks along 'roll' as nearly as it can
        m=p.matrix.copy(); z=(m.to_3x3()@Vector((1,0,0))); want=Vector(roll); want-=want.dot(to)*to
        if want.length>1e-4:
            q=z.rotation_difference(want.normalized()).to_matrix().to_4x4()
            p.matrix=head@q@head.inverted()@m
            bpy.context.view_layer.update()
def curl(side,deg,thumb):
    import math
    for f in ('Index','Middle','Ring','Little'):
        for i,k in ((1,1),(2,1.15),(3,.9)):
            P[side+f+str(i)].rotation_quaternion=Quaternion((0,0,1),math.radians(deg*k*SIGN))
    for i,k in ((1,.5),(2,.8),(3,.8)):
        P[side+'Thumb'+str(i)].rotation_quaternion=Quaternion((0,0,1),math.radians(thumb*k*TSIGN))
    bpy.context.view_layer.update()
POSES={
 # upper arm, forearm, hand direction, palm normal hint (bone Z), finger curl, thumb curl
 'HoldTorch':  dict(upper=(.22,-.30,-1),lower=(-.10,-.92,.62),hand=(-.12,-.9,.7),roll=(1,0,0),curl=CURL,thumb=THUMB),
 'HoldLantern':dict(upper=(.30,-.42,-1),lower=(.05,-1,-.05),hand=(.05,-1,-.1),roll=(0,0,1),curl=CURL,thumb=THUMB),
}
chain=['LeftShoulder','LeftUpperArm','LeftLowerArm','LeftHand']+['Left'+f+str(i) for f in ('Index','Middle','Ring','Little','Thumb') for i in (1,2,3)]
out={}
for name,d in POSES.items():
    for n in chain: P[n].rotation_quaternion=(1,0,0,0)
    bpy.context.view_layer.update()
    aim('LeftUpperArm',d['upper']); aim('LeftLowerArm',d['lower']); aim('LeftHand',d['hand'],d['roll'])
    curl('Left',d['curl'],d['thumb'])
    act=bpy.data.actions.get('AN_'+name) or bpy.data.actions.new('AN_'+name)
    act.use_fake_user=True; arm.animation_data.action=act
    rec={}
    for n in chain:
        p=P[n]; p.keyframe_insert('rotation_quaternion',frame=1,group=n)
        b=B[n]; local=b.parent.matrix_local.to_quaternion().inverted()@b.matrix_local.to_quaternion()@p.rotation_quaternion
        rec[n]=[round(v,5) for v in (local.x,-local.y,-local.z,local.w)]
    out[name]=rec
    print(name,'hand at',[round(v,2) for v in P['LeftHand'].head],'index tip',[round(v,2) for v in P['LeftIndex3'].tail])
arm.animation_data.action=bpy.data.actions['AN_'+SHOW]
bpy.context.scene.frame_set(1)
root=os.path.dirname(os.path.dirname(os.path.dirname(os.path.dirname(bpy.data.filepath))))
with open(os.path.join(root,'Assets','Resources','DungeonHold.txt'),'w') as f:
    for name,rec in out.items():
        for n,q in rec.items(): f.write('%s %s %s\n'%(name,n,' '.join(str(v) for v in q)))
# frame the left hand in the viewport, front-left three-quarter
if V:
    r3=V['area'].spaces.active.region_3d
    r3.view_perspective='PERSP'
    r3.view_location=P['LeftHand'].head.lerp(P['Chest'].head,.35)
    r3.view_distance=VIEWD
    r3.view_rotation=Quaternion((0,0,1),__import__('math').radians(YAW))@Quaternion((1,0,0),__import__('math').radians(78))
    V['area'].spaces.active.overlay.show_bones=False if HIDEBONES else True
    V['area'].tag_redraw()
print('saved',bpy.ops.wm.save_mainfile())
