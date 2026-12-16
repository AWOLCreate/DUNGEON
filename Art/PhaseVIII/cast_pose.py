# Phase VIII+ item 113: casting poses, authored on the game's own rig. Run:
#   blender -b Art/PhaseIX/Hands/DungeonHands.blend -P Art/PhaseVIII/cast_pose.py -- <review folder>
# Each pose is set by aiming the arm bones and curling the fingers, keyed as an action (AN_Cast...), and written
# to Assets/Resources/DungeonCast.txt as local rotations in the same form as DungeonHold.txt.
# The rig faces -Y; +X is the character's left; Z is up.
import bpy, os, sys, math
from mathutils import Vector, Quaternion, Matrix
here=os.path.dirname(os.path.abspath(__file__))
root=os.path.dirname(os.path.dirname(here))
review=os.path.abspath(sys.argv[sys.argv.index('--')+1]) if '--' in sys.argv else os.path.join(here,'Cast')
os.makedirs(review,exist_ok=True)
arm=bpy.data.objects['DUNGEON_Humanoid']
P=arm.pose.bones; B=arm.data.bones
bpy.context.view_layer.objects.active=arm
arm.animation_data_create(); arm.animation_data.action=None
def rest():
    for p in P:
        p.rotation_mode='QUATERNION'; p.rotation_quaternion=(1,0,0,0); p.location=(0,0,0)
        for c in p.constraints: c.mute=True
    bpy.context.view_layer.update()
rest()
def aim(name,to,roll=None):
    p=P[name]; to=Vector(to).normalized()
    m=p.matrix.copy(); y=(m.to_3x3()@Vector((0,1,0))).normalized()
    q=y.rotation_difference(to).to_matrix().to_4x4()
    head=Matrix.Translation(m.translation)
    p.matrix=head@q@head.inverted()@m
    bpy.context.view_layer.update()
    if roll is not None:
        m=p.matrix.copy(); z=(m.to_3x3()@Vector((1,0,0))); want=Vector(roll); want-=want.dot(to)*to
        if want.length>1e-4:
            q=z.rotation_difference(want.normalized()).to_matrix().to_4x4()
            p.matrix=head@q@head.inverted()@m
            bpy.context.view_layer.update()
def curl(side,deg,thumb,spread=0):
    s=1 if side=='Left' else -1
    for k,f in enumerate(('Index','Middle','Ring','Little')):
        for i,w in ((1,1),(2,1.15),(3,.9)):
            q=Quaternion((0,0,1),math.radians(deg*w*s))
            # Open fingers fan apart at the knuckle.
            if i==1 and spread:q=Quaternion((1,0,0),math.radians(spread*(k-1.5)*s))@q
            P[side+f+str(i)].rotation_quaternion=q
    for i,w in ((1,.5),(2,.8),(3,.8)):
        P[side+'Thumb'+str(i)].rotation_quaternion=Quaternion((0,0,1),math.radians(thumb*w*-s))
    bpy.context.view_layer.update()
def chain(side,fingers=True):
    c=[side+'Shoulder',side+'UpperArm',side+'LowerArm',side+'Hand']
    if fingers:c+=[side+f+str(i) for f in ('Index','Middle','Ring','Little','Thumb') for i in (1,2,3)]
    return c
def left(upper,lower,hand,roll,fingers,thumb,spread=0):
    return dict(side='Left',upper=upper,lower=lower,hand=hand,roll=roll,curl=fingers,thumb=thumb,spread=spread)
def right(upper,lower,hand,roll):
    # The weapon hand keeps the grip the weapon gives it: arm only.
    return dict(side='Right',upper=upper,lower=lower,hand=hand,roll=roll,curl=None)
def gripping(side,upper,lower,hand,roll,fingers=78,thumb=42):
    # Spec 162, ladders: a hand closed round a rung (the right hand too; a held weapon is not drawn while climbing).
    return dict(side=side,upper=upper,lower=lower,hand=hand,roll=roll,curl=fingers,thumb=thumb,spread=0)
def mirror(v):return (-v[0],v[1],v[2])
# Left-hand directions (upper arm, forearm, hand, palm roll). High: reaching forward and up to the rung above the head,
# elbow soft. Low: pulling at the chest, forearm turned in toward the middle of the ladder, knuckles up.
HIGH=((.14,-.56,.82),(-.06,-.62,.78),(-.04,-.74,.67),(0,0,1))
LOW=((.22,-.42,-.88),(-.36,-.88,.31),(-.2,-.96,.2),(0,0,-1))
POSES={
 # Free hand: power gathered in a cupped palm at the ribs, then pushed out through an open hand.
 'CastHandReady':  [left((.34,-.12,-1),(-.42,-.86,.30),(-.45,-.85,.25),(0,0,1),38,20)],
 'CastHandRelease':[left((.20,-.86,-.36),(.02,-1,.20),(-.06,-.55,.83),(1,0,0),4,0,9)],
 # Holy symbol: held to the heart, then lifted high.
 'CastSymbolReady':  [left((.36,-.16,-1),(-.74,-.56,.38),(-.7,-.5,.5),(0,-1,0),72,45)],
 'CastSymbolRelease':[left((.42,-.74,.30),(.12,-.62,.80),(.05,-.4,1),(0,-1,0),72,45)],
 # Staff or blessed weapon in the weapon hand: drawn upright before the body, then driven forward.
 'CastRaiseReady':  [right((-.32,-.20,-1),(-.06,-.80,.62),(0,-.3,1),(1,0,0))],
 'CastRaiseRelease':[right((-.22,-.84,-.34),(-.04,-1,.22),(0,-.75,.66),(1,0,0))],
 # Two-handed staff: the other hand comes across to steady it.
 'CastBothReady':  [right((-.32,-.20,-1),(-.06,-.80,.62),(0,-.3,1),(1,0,0)),left((.30,-.34,-1),(-.62,-.74,.30),(-.7,-.6,.3),(0,0,1),70,40)],
 'CastBothRelease':[right((-.22,-.84,-.34),(-.04,-1,.22),(0,-.75,.66),(1,0,0)),left((.22,-.80,-.52),(-.40,-.90,.16),(-.5,-.8,.3),(0,0,1),70,40)],
 # Interrupted: the casting arm is knocked wide and the fingers fly open.
 'CastBroken':     [left((.86,.16,-.48),(.62,-.30,.72),(.5,-.1,.86),(0,-1,0),10,0,12)],
 'CastBrokenRaise':[right((-.86,.16,-.48),(-.62,-.30,.72),(-.5,-.1,.86),(0,-1,0))],
 # Ladder: hand over hand. One hand reaches high for the next rung while the other pulls at the chest; the climb
 # alternates between the two.
 'ClimbLeftHigh':[gripping('Left',*HIGH),gripping('Right',*map(mirror,LOW[:3]),LOW[3])],
 'ClimbRightHigh':[gripping('Right',*map(mirror,HIGH[:3]),HIGH[3]),gripping('Left',*LOW)],
}
cam=bpy.data.cameras.new('CastReview');camo=bpy.data.objects.new('CastReview',cam);bpy.context.scene.collection.objects.link(camo)
bpy.context.scene.camera=camo
def look(at_from,to):
    camo.location=at_from;camo.rotation_euler=(Vector(to)-Vector(at_from)).to_track_quat('-Z','Y').to_euler()
sc=bpy.context.scene
try:sc.render.engine='BLENDER_EEVEE_NEXT'
except Exception:sc.render.engine='BLENDER_EEVEE'
sc.render.resolution_x=300;sc.render.resolution_y=330;sc.render.film_transparent=False
out={}
for name,parts in POSES.items():
    rest()
    rec={}
    for d in parts:
        s=d['side']
        aim(s+'UpperArm',d['upper']); aim(s+'LowerArm',d['lower']); aim(s+'Hand',d['hand'],d['roll'])
        if d['curl'] is not None:curl(s,d['curl'],d['thumb'],d.get('spread',0))
    act=bpy.data.actions.get('AN_'+name) or bpy.data.actions.new('AN_'+name)
    act.use_fake_user=True; arm.animation_data.action=act
    for d in parts:
        s=d['side']
        for n in chain(s,d['curl'] is not None):
            p=P[n]; p.keyframe_insert('rotation_quaternion',frame=1,group=n)
            b=B[n]; local=b.parent.matrix_local.to_quaternion().inverted()@b.matrix_local.to_quaternion()@p.rotation_quaternion
            rec[n]=[round(v,5) for v in (local.x,-local.y,-local.z,local.w)]
    out[name]=rec
    print('CAST',name,'left hand',[round(v,2) for v in P['LeftHand'].head],'right hand',[round(v,2) for v in P['RightHand'].head])
    # Two views: three-quarter front, and from the side.
    for view,eye in (('front',(2.4,-5.4,2.6)),('side',(5.6,-1.2,2.4))):
        look(eye,(0,-.25,2.0));sc.render.filepath=os.path.join(review,name+'_'+view+'.png');bpy.ops.render.render(write_still=True)
arm.animation_data.action=None
with open(os.path.join(root,'Assets','Resources','DungeonCast.txt'),'w') as f:
    for name,rec in out.items():
        for n,q in rec.items(): f.write('%s %s %s\n'%(name,n,' '.join(str(v) for v in q)))
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(here,'Cast','DungeonCast.blend'),copy=True)
import numpy as np
names=list(POSES)
w,h=sc.render.resolution_x,sc.render.resolution_y
for view in ('front','side'):
    cols=(len(names)+1)//2
    sheet=np.zeros((h*2,w*cols,4),dtype=np.float32)
    for i,n in enumerate(names):
        im=bpy.data.images.load(os.path.join(review,n+'_'+view+'.png'))
        px=np.array(im.pixels[:],dtype=np.float32).reshape(h,w,4)
        r,c=1-i%2,i//2
        sheet[r*h:(r+1)*h,c*w:(c+1)*w]=px
    o=bpy.data.images.new('Sheet_'+view,w*cols,h*2);o.pixels[:]=sheet.ravel().tolist();o.filepath_raw=os.path.join(review,'CastSheet_'+view+'.png');o.file_format='PNG';o.save()
print('CAST saved',len(out),'poses; sheet columns',[names[i]+' / '+names[i+1] for i in range(0,len(names)-1,2)])
