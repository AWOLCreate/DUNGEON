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
box=(-11,7,.121,.01,-35,4,-136,-20,-130,5)
blade=(-13,6,.107,-.02,-29,-9,-86,7,-67,4)
# Separate flight, driving shoulder and two right-hand blade arcs.
# Per move: frame count, side, preload time, wrist roll, then five full-body keys:
# anticipation, acceleration, contact, carry, settle. Neutral endpoints match VII.
tracks={
'Superman':(20,-1,.205,0,
 (-34,21,.295,-.128,-5,-36,-120,9,-115,9),
 (-6,15,.088,-.042,-42,-27,-126,4,-126,26),
 (31,18,-.028,.099,-85,9,-95,14,-95,39),
 (38,25,.079,.119,-76,17,-99,24,-99,41),
 (12,19,.28,.048,-37,-8,-134,27,-131,15)),
'Drive':(25,-1,.285,0,
 (-19,26,.354,-.12,-15,-17,-116,31,-120,0),
 (12,39,.307,.025,-22,2,-121,56,-123,21),
 (39,44,.231,.129,-23,20,-110,77,-115,36),
 (42,37,.213,.163,-18,24,-103,71,-108,32),
 (10,22,.224,.068,-29,1,-129,31,-125,14)),
'RunCut':(22,-1,.23,-51,
 (-42,7,.213,-.152,-101,-65,-142,-56,-114,4),
 (-12,18,.125,-.016,-91,-42,-108,-37,-68,19),
 (23,23,.167,.128,-72,3,-87,11,-47,28),
 (45,28,.311,.176,-44,52,-63,68,-25,34),
 (13,15,.247,.066,-18,18,-73,42,-45,16)),
'Lunge':(28,-1,.293,-8,
 (-34,10,.306,-.175,8,-13,-92,-2,-61,2),
 (3,19,.264,-.021,-29,-12,-87,10,-32,18),
 (32,24,.226,.148,-74,11,-81,14,-10,34),
 (36,28,.329,.18,-71,14,-82,16,-8,41),
 (12,18,.257,.071,-28,-6,-86,9,-63,26))}
hands={
'Open':(4,9,14,1,0),'Rest':(5,12,17,2,5),'Loose':(47,91,128,3,26),
'Boxing':(78,162,214,1,50),'Grip':(70,148,198,1,44),'Support':(62,134,182,1,38),
'Defend':(16,27,37,0,14),'Parry':(32,54,70,2,21),'Pickup':(28,69,106,4,30),
'Carry':(48,98,122,1,41),'Interact':(21,42,66,3,16)}
def mix(a,b,t):return tuple(l+(r-l)*ease(t) for l,r in zip(a,b))
def pose(kind,t,stride,stance):
    pitch=2 if kind.startswith('Deep_') else 1 if kind.startswith('Down_') else -1 if kind.startswith('High_') else 0
    if pitch:kind=kind[5:]
    frames,active,prep,rollTarget,load,launch,hit,carryKey,settle=tracks[kind]
    sword=kind in ('RunCut','Lunge')
    base=blade if sword else box
    def at(q):
        track=[(0,base),(.52*prep,mix(base,load,.48)),(prep,load),
               (prep+.51*(.46-prep),launch),(.46,hit),(.635,carryKey),(.836,settle),(1,base)]
        # Nonuniform cubic Hermite, with monotonic tangents at direction changes.
        q=max(0,min(1,q))
        i=next(j for j in range(7) if q<=track[j+1][0])
        a,l=track[i];b,r=track[i+1];v=(q-a)/(b-a)
        def slope(j,k):
            if j in (0,7):return 0
            h,p=track[j-1];m,c=track[j];n,f=track[j+1]
            x=(c[k]-p[k])/(m-h);y=(f[k]-c[k])/(n-m)
            return 0 if x*y<=0 else 2*x*y/(x+y)
        return tuple(left+(right-left)*ease(v)+(b-a)*v*(1-v)*((1-v)*slope(i,k)-v*slope(i+1,k)) for k,(left,right) in enumerate(zip(l,r)))
    # The pelvis leads by two samples, chest by one, while wrists trail.
    pulse=sin(pi*t)**2
    twist,lean,drop,shift=at(t+.048*pulse)[:4]
    ua,uy,fa,fy,ha,heel=at(t)[4:]
    turn=at(t+.024*pulse)[0]
    ha=at(t-.021*pulse)[8]
    heel=at(t+.039*pulse)[9]
    if pitch:
        amount=ease(t/.37)*ease((1-t)/.31)
        # Shift through the supporting legs before the arm accelerates.
        if pitch>0:
            drop+=.125*amount
            lean+=12*amount
            ua+=amount*(26 if sword else 37)
            fa+=amount*(33 if sword else 39)
            ha+=amount*(35 if sword else 39)
            if pitch==2:
                drop+=.085*amount
                lean+=8*amount
                ua+=10*amount
                fa+=14*amount
                ha+=17*amount
        else:
            drop-=.071*amount
            lean-=15*amount
            ua-=29*amount
            fa-=29*amount
            ha-=29*amount
    root=V((shift,-shift*.44,-drop))
    D={'Root':Q(),'Hips':z(twist)@y(shift*22),'Spine':x(.46*lean)@z(turn*1.1),
       'Chest':x(lean)@z(1.34*turn),'Neck':x(lean*.59)@z(.4*turn),'Head':x(5+lean*.12)@z(.12*turn)}
    hip=B['Hips'].head_local+root
    for prefix,s in [('Left',1),('Right',-1)]:
        def b(k):return B[prefix+k]
        def put(k,q):D[prefix+k]=q
        lead=s==1
        striking=active==s
        put('Shoulder',D['Chest']@y(-s*(4+6*striking*pulse)))
        u,az,f,bz,h=ua,uy,fa,fy,ha
        if not active and not lead:az,bz=-az,-bz
        if not striking and active:
            u,az,f,bz,h=(-33+twist*s*.27,14*s,-139+abs(twist)*.3,-17*s,-135)
        if lead and sword:
            carry=turn*.89
            u,az,f,bz,h=(-23+carry,20+abs(carry)*.62,-84+carry*1.63,-20+carry*1.72,-77+carry*1.66)
        if not striking:
            counter=at(t-.04*pulse)[0]-base[0]
            az+=.22*counter
            u+=.19*counter
            f-=.18*counter
            if kind=='Superman':
                u,az,f,bz,h=mix((u,az,f,bz,h),(35,31,-34,22,-32),pulse)
            if kind=='Drive':
                u,az,f,bz,h=mix((u,az,f,bz,h),(19,26,-44,17,-47),pulse)
        rollHand=rollTarget*pulse if not lead else 0
        put('UpperArm',z(az)@x(u)@y(s*18+rollHand*.21))
        put('LowerArm',z(bz)@x(f)@y(s*21+rollHand*.58))
        put('Hand',z(bz)@x(h)@y(s*18+rollHand))
        for digit in ['Index','Middle','Ring','Little','Thumb']:
            for j in range(1,4):
                style=kind[5:] if kind.startswith('Hand_') else ('Grip' if sword and not lead else 'Support' if sword else 'Boxing')
                curl=hands[style]
                if digit=='Thumb':
                    q=z(-s*curl[4]*(.61,.13,0)[j-1])@x(curl[4]*(-.11,1.39,2.1)[j-1])@y(s*curl[4]*(.54,.88,.53)[j-1])
                else:
                    bend=curl[j-1]+curl[3]*(['Index','Middle','Ring','Little'].index(digit)-1)
                    gather={'Index':12,'Middle':4,'Ring':-4,'Little':-16}[digit]
                    if style=='Boxing' and digit=='Index' and j==1:bend-=4
                    q=z(-s*gather*min(.16,bend/510))@y(s*bend)
                    if style in ('Open','Rest'):
                        q=y(s*bend)

                put(digit+str(j),D[prefix+'Hand']@q)
        A=hip+D['Hips']@(b('UpperLeg').head_local-B['Hips'].head_local)
        roll=max(0,(-twist-14)*.93) if lead else heel
        yaw=(-6+roll*.62) if lead else (17-roll*.86)
        pivot=V((s*.38,-.288,.102))
        ankle=V((s*.36,-s*.228,.235))
        # Heel comes up before contact. Trailing leg kicks back for the flight,
        # but the low drive and blade attacks plant their lead foot.
        plant=ease((t-.12)/.29)*ease((1-t)/.28)
        lift=ease((t-.07)/.16)*ease((.42-t)/.19)
        if kind=='Superman':
            flight=ease((t-.2)/.21)*ease((.72-t)/.21)
            ankle+=V((0,-.19*plant,.27*flight+.17*lift)) if lead else V((0,.62*flight,.54*flight))
        elif lead:
            ankle+=V((.04*plant,-(.37 if kind=='Lunge' else .24)*plant,.181*lift))
        else:
            ankle+=V((0,.17*plant,.11*ease((t-.6)/.13)*ease((1-t)/.19)))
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
cycles=[(direction+k,tracks[k][0],0,0) for direction in ['','Down_','High_','Deep_'] for k in tracks]
def unity(q):return (q.x,-q.y,-q.z,q.w)
import json
with open(out+'/timing.json','w') as f:json.dump(cycles,f,indent=2)
with open(out+'/DungeonRush.bytes','wb') as file:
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
        density=2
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
rig.animation_data.action=bpy.data.actions['AN_Superman']
rig.hide_set(False)
sc.frame_end=21
sc.frame_set(10)
bpy.ops.wm.save_as_mainfile(filepath=out+'/DungeonVIII.blend')
