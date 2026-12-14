"""Bake in-place FK on the corrected bind. Blender X left, -Y forward, Z up."""
import bpy, math, os, struct
from mathutils import Vector as V, Quaternion as Q
from math import sin,cos,pi,radians,sqrt
out=os.path.dirname(os.path.abspath(__file__))
sc=bpy.context.scene
sc.render.fps=30
rig=bpy.data.objects['DUNGEON_Humanoid']
rig.animation_data_clear()
rig.animation_data_create()
B=rig.data.bones
P=rig.pose.bones
sides=[('Left',1),('Right',-1)]
names=[b.name for b in B if b.use_deform]
for bone in B:
    bone.hide=not bone.use_deform
def x(a):return Q((1,0,0),radians(a))
def y(a):return Q((0,1,0),radians(a))
def z(a):return Q((0,0,1),radians(a))
def ease(t):
    t=min(1,max(0,t))
    return t*t*(3-2*t)
def pose(kind,t,stride,stance):
    # contact, loading, mid-stance, heel lift and toe-off, then recovery
    idle=kind=='Idle'
    air=kind=='Jump'
    land=kind=='Land'
    sideway=kind.startswith('Strafe')
    sideways={'StrafeLeft':1,'StrafeRight':-1}.get(kind,0)
    back=kind=='Back'
    run={'Run':1,'Jog':.57}.get(kind,0)
    reach=kind=='Reach'
    gait=not (idle or land or air or reach)
    a=2*pi*t
    lean=2+run*14 if gait else 1.5
    load=sin(pi*t)**2 if land else 0
    tuck=sin(pi*t)**2 if air else 0
    step=cos(a-.23) if gait else 0
    lag=cos(a-.46) if gait else 0
    # Thigh lift is opposite upper arm drive. Keep head near world vertical.
    forward=-1 if back else .36 if sideway else 1
    twist=(6+4*run)*step*forward
    sway=(.045 if not sideway else .065)*sin(a+.1) if gait else .016*sin(a) if idle else 0
    down=-.005+.002*cos(a) if idle else .008+.31*load+.085*tuck
    if gait:
        down=.062+.061*cos(2*a-.15) if not run else .121+.065*cos(2*a-1.37)
        if back:down=.122+.026*cos(2*a+.4)
        if sideway:down=.139+.039*cos(2*a-1.42)
    lean+=load*19+tuck*9
    root=V((sway,0, -down))
    D={'Root':Q(),'Hips':z(-twist)@y(42*sway),'Spine':x(.49*lean)@z(-twist*.21),
       'Chest':x(lean+(1.2*sin(a) if idle else 0))@z(.75*twist)@y(-17*sway),
       'Neck':x(.48*lean)@z(.34*twist),'Head':x(.16*lean)@z(.12*twist)}
    wind=ease(t/.24)*(1-ease((t-.24)/.21)) if reach else 0
    extend=ease((t-.22)/.26)*(1-ease((t-.52)/.48)) if reach else 0
    if reach:
        D['Spine']=x(3+5*extend)@z(-8*wind+8*extend)
        D['Chest']=x(5+8*extend)@z(-16*wind+19*extend)
    hip=B['Hips'].head_local+root
    for prefix,s in sides:
        def b(k):return B[prefix+k]
        def setq(k,q):D[prefix+k]=q
        p=(t+(0 if s==1 else .5))%1
        pump=s*forward
        arm=(18+run*22)*pump*lag+6+run*5 + (2*sin(a)*s if idle else 0)
        elbow=16+run*53-(5+run*7)*pump*step
        arm+=-39*tuck-26*load
        elbow+=tuck*19+load*7
        if reach:
            arm+=(-42*wind-86*extend) if s<0 else (-20*wind+15*extend)
            elbow+=(75*wind+14*extend) if s<0 else 21*(wind+extend)
        setq('Shoulder',D['Chest']@z(twist*.25)@y(-s*(2*run+sin(a)*1.2 if gait or idle else 0)))
        # Hinge in the sagittal plane, not an arbitrary Euler axis of the A bind.
        setq('UpperArm',x(arm+2)@y(s*(7-3*run)))
        setq('LowerArm',x(arm-elbow+5)@y(s*16))
        setq('Hand',x(arm-elbow+8+4*s*sin(a)*gait)@y(s*22))
        if reach and s<0:
            for k in ['UpperArm','LowerArm','Hand']:
                setq(k,z(-24*wind+22*extend)@D[prefix+k])
        for digit in ['Index','Middle','Ring','Little','Thumb']:
            for j in range(1,4):
                curl=(4+12*run+(wind+extend)*15)*j if digit!='Thumb' else 0
                setq(digit+str(j),D[prefix+'Hand']@y(s*curl))
        A=hip+D['Hips']@(b('UpperLeg').head_local-B['Hips'].head_local)
        footX=s*.32
        f=0
        lift=0
        roll=0
        toe=0
        if gait:
            extent=stride*stance
            u=p/stance
            q=max(0,(p-stance)/(1-stance))
            # Swing Hermite tangents match ground travel at both ends.
            tangent=2*stride*(1-stance)*q*(1-q)*(1-2*q)
            f=extent*(1-2*u) if u<=1 else extent*(2*ease(q)-1)-tangent/(1+19*q*(1-q))
            if sideway:
                footX=s*.535+sideways*f
                f=.06
            else:
                footX=s*(.275+.034*sin(pi*q)**2)
                f-=.094*run
                if back:f=-f+.05
            if u<=1:
                roll=(-12+9*run)*(1-ease(u/.21))+(32+22*run)*ease((u-.57)/.43)
                if back:roll=19*(1-ease(u/.3))-8*ease((u-.78)/.22)
            else:
                roll=(32+22*run)*(1-ease((q-.16)/.63))+(-12+9*run)*ease((q-.69)/.31)
                if back:roll=-8+27*ease(q)
                lift=(.113+.285*run)*sin(pi*q)**2*(1+.38*cos(pi*q))
                if sideway:lift=.12*sin(pi*q)**2
            if sideway:roll=0
            toe=roll*ease(q/.29) if roll>0 else roll
            if back and roll>0:toe=0
        if air:
            f=(.29*s-.04)*tuck
            lift=(.22+.06*s)*tuck
            roll=(22-12*s)*tuck
            toe=roll
        pivot=V((0,-.288 if roll>0 else .05,.102 if roll>0 else .036))
        ankle=b('Foot').head_local.copy()
        ankle.x=footX
        ankle.y-=f
        ankle.z+=lift
        offset=b('Foot').head_local-pivot
        ankle+=x(roll)@offset-offset
        # Two-link geometry, fixed segment lengths and a slightly outward anterior pole.
        L=b('UpperLeg').length
        M=b('LowerLeg').length
        axis=(ankle-A).normalized()
        dist=min((ankle-A).length,L+M-.001)
        along=(L*L-M*M+dist*dist)/(2*dist)
        pole=V((.11*s,-1,0))
        pole=(pole-axis*pole.dot(axis)).normalized()
        knee=A+along*axis+sqrt(max(0,L*L-along*along))*pole
        def aim(k,v):
            setq(k,(b(k).tail_local-b(k).head_local).rotation_difference(v))
        aim('UpperLeg',knee-A)
        aim('LowerLeg',A+axis*dist-knee)
        setq('Foot',x(roll))
        setq('Toes',x(toe))
    return root,D
cycles=[('Idle',90,0,0),('Walk',30,1.09,.54),('Jog',18,2.10,.31),('Run',15,2.86,.25),
        ('Back',22,1.63,.35),('StrafeLeft',20,1.48,.192),('StrafeRight',20,1.48,.192),
        ('Jump',24,0,0),('Land',12,0,0),('Reach',24,0,0)]
def unity(q):return (q.x,-q.y,-q.z,q.w)
import json
with open(out+'/timing.json','w') as f:json.dump(cycles,f,indent=2)
with open(out+'/DungeonGait.bytes','wb') as file:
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
rig.animation_data.action=bpy.data.actions['AN_Walk']
sc.frame_start=1
sc.frame_end=30
sc.frame_set(1)
from mathutils import Euler
for area in bpy.context.screen.areas:
    if area.type=='VIEW_3D':
        sp=area.spaces.active
        sp.overlay.show_floor=False
        sp.overlay.show_extras=False
        sp.overlay.show_relationship_lines=False
        sp.overlay.show_axis_x=sp.overlay.show_axis_y=False
        sp.region_3d.view_location=(0,0,1.67)
        sp.region_3d.view_distance=5.2
        sp.region_3d.view_rotation=Euler((1.52,0,.62)).to_quaternion()
        sp.region_3d.view_perspective='ORTHO'
        sp.shading.type='SOLID'
mesh=next(o for o in sc.objects if o.type=='MESH')
mesh.select_set(False)
rig.select_set(False)
bpy.ops.wm.save_as_mainfile(filepath=out+'/DungeonMotion_v2.blend')
