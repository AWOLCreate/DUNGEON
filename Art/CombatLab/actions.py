"""Key poses for the existing DUNGEON bind. Distances are in Blender units."""
import bpy, os, math, struct
from mathutils import Vector as V, Quaternion as Q
from math import sin,cos,radians,pi,sqrt
out=os.path.dirname(os.path.abspath(__file__))
sc=bpy.context.scene
rig=bpy.data.objects['DUNGEON_Humanoid']
rig.animation_data.action=None
B=rig.data.bones
P=rig.pose.bones
names=[b.name for b in B if b.use_deform]
def x(a):return Q((1,0,0),radians(a))
def y(a):return Q((0,1,0),radians(a))
def z(a):return Q((0,0,1),radians(a))
def ease(t):
    t=min(1,max(0,t))
    return t*t*(3-2*t)
# hip yaw, lean, drop, lead shift, upper pitch/yaw, forearm pitch/yaw, wrist pitch, rear heel
box=(-10,6,.089,.00,-34,3,-137,-20,-132,4)
blade=(-8,5,.07,0,-24,-8,-85,6,-48,3)
# (duration in frames, side, wind-up, contact, follow-through)
keys={
 'BoxGuard':(48,0,box,box,box),
 'BoxBlock':(30,0,box,(-8,10,.119,0,-46,0,-157,-13,-158,6),box),
 'Jab':(11,1,(-7,6,.10,-.01,-30,7,-143,-16,-133,4),(-21,11,.09,.034,-86,-9,-95,-12,-94,9),(-18,9,.10,.022,-68,-6,-111,-12,-109,7)),
 'Cross':(14,-1,(-17,7,.115,-.05,-28,-13,-139,19,-136,0),(23,12,.11,.07,-85,10,-96,11,-94,28),(26,10,.10,.063,-71,15,-108,20,-105,23)),
 'Hook':(16,1,(9,10,.15,.06,-51,48,-102,0,-98,12),(-29,9,.103,-.04,-81,28,-94,-52,-93,2),(-34,10,.109,-.07,-76,-5,-100,-68,-100,1)),
 'Uppercut':(20,-1,(-21,15,.27,-.09,-5,-12,-84,12,-84,1),(21,4,.065,.055,-55,9,-142,14,-141,31),(25,2,.073,.066,-69,10,-151,22,-149,23)),
 'Haymaker':(24,-1,(-24,13,.19,-.11,-25,-46,-102,-12,-104,0),(32,15,.13,.11,-84,7,-104,31,-101,34),(36,13,.14,.08,-68,24,-115,56,-111,27)),
 'SwordReady':(48,0,blade,blade,blade),
 'SwordBlock':(30,-1,blade,(-10,12,.12,.01,-42,4,-117,8,-84,4),blade),
 'Cut':(17,-1,(-22,3,.11,-.04,-84,-48,-137,-32,-105,0),(14,10,.11,.04,-65,5,-83,15,-22,21),(27,12,.13,.046,-45,28,-71,48,-25,14)),
 'ReturnCut':(19,-1,(22,10,.15,.07,-32,26,-89,47,-42,22),(-9,6,.097,0,-77,-8,-101,5,-23,9),(-21,4,.101,-.05,-72,-43,-114,-41,-66,0)),
 'Thrust':(16,-1,(-21,8,.115,-.068,-10,-8,-85,18,-21,0),(18,15,.129,.091,-76,9,-89,12,-7,26),(19,14,.13,.084,-63,8,-91,10,-11,25)),
 'Cleave':(26,-1,(-25,-4,.11,-.07,-121,-46,-164,-41,-159,1),(12,14,.15,.09,-78,5,-93,11,-15,24),(20,21,.2,.09,-36,6,-56,13,3,14)),
 'Draw':(13,-1,(-16,5,.086,0,-11,-9,-17,-5,-4,0),(-8,8,.116,0,-15,-16,-58,-4,-25,5),blade),
 'Flinch':(11,0,box,(9,-10,.13,-.05,-16,16,-113,-14,-116,0),box),
 'Stagger':(20,0,box,(19,-15,.22,-.12,20,19,-61,-2,-60,0),box)
}
def mix(a,b,t):return tuple(l+(r-l)*ease(t) for l,r in zip(a,b))
def pose(kind,t,stride,stance):
    frames,active,wind,hit,follow=keys[kind]
    sword=kind in ['SwordReady','SwordBlock','Cut','ReturnCut','Thrust','Cleave','Draw']
    base=blade if sword else box
    prep=.11 if kind=='Jab' else .235
    if kind.endswith('Block'):data=hit
    elif t<prep:data=mix(base,wind,t/prep)
    elif t<.46:data=mix(wind,hit,(t-prep)/(.46-prep))
    elif t<.62:data=mix(hit,follow,(t-.46)/.16)
    else:data=mix(follow,base,(t-.62)/.38)
    twist,lean,drop,shift,ua,uy,fa,fy,ha,heel=data
    if kind.endswith(('Guard','Ready','Block')):
        lean+=sin(2*pi*t)*1.2
        drop+=.008*cos(2*pi*t)
    root=V((shift,-shift*.44,-drop))
    D={'Root':Q(),'Hips':z(twist)@y(shift*23),'Spine':x(.43*lean)@z(twist*1.12),
       'Chest':x(lean)@z(1.36*twist),'Neck':x(lean*.62)@z(.49*twist),'Head':x(4)@z(.13*twist)}
    hip=B['Hips'].head_local+root
    for prefix,s in [('Left',1),('Right',-1)]:
        def b(k):return B[prefix+k]
        def put(k,q):D[prefix+k]=q
        lead=s==1
        striking=active==s
        put('Shoulder',D['Chest']@y(-s*(5+4*striking*sin(t*pi))))
        if striking or active==0:
            u,az,f,bz,h=ua,uy,fa,fy,ha
            if not active and ((sword and lead) or (not sword and not lead)):
                az,bz=-az,-bz
        else:
            u,az,f,bz,h=(-33,14*s,-139,-17*s,-137)
        if lead and sword:u,az,f,bz,h=(-20,14,-78,-28,-73)
        put('UpperArm',z(az)@x(u)@y(s*18))
        put('LowerArm',z(bz)@x(f)@y(s*21))
        if sword and not lead:h=max(f-15,min(f+31,h-32))
        put('Hand',z(bz)@x(h)@y(s*18))
        for digit in ['Index','Middle','Ring','Little','Thumb']:
            for j in range(1,4):
                if digit=='Thumb':
                    q=x((38,93,124)[j-1])@y(s*(28,22,8)[j-1])
                else:
                    bend=((85,145,172) if sword and not lead else (100,162,192))[j-1]
                    gather={'Index':12,'Middle':4,'Ring':-4,'Little':-16}[digit]
                    q=z(-s*gather)@y(s*bend)
                put(digit+str(j),D[prefix+'Hand']@q)
        A=hip+D['Hips']@(b('UpperLeg').head_local-B['Hips'].head_local)
        roll=max(0,(-twist-13)*.9) if lead else heel
        yaw=(-6+roll*.65) if lead else (17-roll*.86)
        pivot=V((s*.38,-.288,.102))
        ankle=V((s*.34,-s*.195,.235))
        offset=b('Foot').head_local-pivot
        ankle+=z(yaw)@x(roll)@offset-offset
        axis=(ankle-A).normalized()
        L=b('UpperLeg').length
        M=b('LowerLeg').length
        d=min((ankle-A).length,L+M-.002)
        along=(L*L-M*M+d*d)/(2*d)
        pole=V((.29*s,-1,0))
        knee=A+axis*along+(pole-axis*pole.dot(axis)).normalized()*sqrt(max(0,L*L-along*along))
        for n,v in [('UpperLeg',knee-A),('LowerLeg',A+axis*d-knee)]:
            put(n,(b(n).tail_local-b(n).head_local).rotation_difference(v))
        put('Foot',z(yaw)@x(roll))
        put('Toes',z(yaw))
    return root,D
cycles=[(k,v[0],0,0) for k,v in keys.items()]
def unity(q):return (q.x,-q.y,-q.z,q.w)
import json
with open(out+'/timing.json','w') as f:json.dump(cycles,f,indent=2)
with open(out+'/DungeonCombat.bytes','wb') as file:
    def write(fmt,*data):file.write(struct.pack('<'+fmt,*data))
    write('iii',1,len(names),len(cycles))
    for n in names:
        write('B',len(n))
        file.write(n.encode())
    for kind,count,stride,stance in cycles:
        act=bpy.data.actions.new('AN_'+kind)
        act.use_fake_user=True
        rig.animation_data.action=act
        write('B',len(kind))
        file.write(kind.encode())
        # Preserve short contacts between presentation frames in the game sampler.
        density=4 if stride else 1
        write('iff',count*density,stride,stance)
        prev={}
        for i in range(count*density+1):
            offset,delta=pose(kind,i/(count*density),stride,stance)
            write('fff',-offset.x*.5,offset.z*.5,-offset.y*.5)
            for n in names:
                b=B[n]
                rot=b.matrix_local.to_quaternion()
                basis=rot.inverted()@delta[b.parent.name].inverted()@delta[n]@rot
                if n in prev:basis.make_compatible(prev[n])
                prev[n]=basis
                p=P[n]
                p.rotation_mode='QUATERNION'
                p.rotation_quaternion=basis
                p.keyframe_insert('rotation_quaternion',frame=i/density+1,group=n)
                if n=='Hips':
                    p.location=rot.inverted()@offset
                    p.keyframe_insert('location',frame=i/density+1,group=n)
                local=b.parent.matrix_local.to_quaternion().inverted()@rot@basis
                write('ffff',*unity(local))
        rig.animation_data.action=None
rig.animation_data.action=bpy.data.actions['AN_Jab']
sc.frame_end=12
sc.frame_set(6)
bpy.ops.wm.save_as_mainfile(filepath=out+'/DUNGEON_Combat.blend')
