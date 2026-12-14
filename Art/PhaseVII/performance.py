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
# Keys in seconds-independent authored pose space. Wind, impact, carry-through.
keys={
 'SwordParry':(19,-1,(-16,9,.137,-.035,-38,0,-105,14,-94,6),(7,13,.218,.055,-65,-17,-112,-18,-94,18),(15,14,.205,.063,-63,-38,-109,-28,-89,20)),
 'BoxParry':(19,1,(-10,9,.15,-.014,-42,8,-129,-23,-132,7),(-26,12,.194,.035,-73,24,-121,25,-127,10),(-31,14,.203,.052,-69,40,-115,36,-116,15)),
 'SwordReady':(48,0,blade,blade,blade),
 'SwordBlock':(30,-1,blade,(-16,13,.205,-.04,-47,11,-108,24,-92,9),blade),
 'Cut':(18,-1,(-31,4,.181,-.135,-88,-53,-136,-41,-110,0),
        (16,14,.172,.089,-74,-4,-89,12,-51,22),(36,22,.265,.142,-48,39,-65,53,-23,32)),
 'ReturnCut':(20,-1,(32,17,.274,.12,-34,32,-82,49,-44,32),
        (-12,10,.15,-.058,-72,6,-90,4,-51,7),(-34,6,.158,-.12,-84,-44,-111,-52,-79,0)),
 'Sweep':(22,-1,(-39,11,.252,-.15,-58,-62,-93,-69,-49,0),
        (21,14,.184,.1,-78,7,-84,18,-43,24),(43,11,.222,.13,-75,46,-91,74,-55,35)),
 'Cleave':(30,-1,(-23,-8,.09,-.11,-136,-28,-166,-21,-156,0),
        (14,19,.22,.08,-81,5,-104,9,-72,27),(29,31,.387,.177,-43,12,-61,18,-18,30)),
 'Draw':(16,-1,(-18,6,.109,-.02,-6,-8,-18,-12,-14,3),(-16,10,.174,-.04,-29,-25,-77,-22,-54,7),blade),
 'BoxGuard':(48,0,box,box,box),
 'BoxBlock':(30,0,box,(-8,11,.197,-.02,-46,2,-152,-11,-152,6),box),
 'Jab':(11,1,(-4,6,.155,-.042,-32,9,-141,-19,-133,2),
        (-24,13,.109,.057,-86,-8,-97,-11,-94,13),(-27,11,.129,.056,-76,-10,-108,-16,-105,10)),
 'Cross':(14,-1,(-21,8,.185,-.086,-27,-15,-139,21,-136,0),
        (25,14,.135,.106,-85,12,-96,14,-94,31),(32,15,.157,.118,-73,24,-109,29,-106,29)),
 'Hook':(17,1,(17,12,.235,.098,-57,43,-104,4,-98,17),
        (-31,12,.162,-.07,-81,30,-94,-49,-93,3),(-42,9,.169,-.116,-78,-14,-98,-76,-99,0)),
 'Uppercut':(21,-1,(-25,18,.337,-.126,-8,-14,-85,11,-85,1),
        (24,6,.103,.082,-59,12,-137,14,-136,34),(31,1,.084,.092,-74,16,-149,22,-147,30)),
 'Haymaker':(25,-1,(-29,14,.253,-.136,-26,-46,-109,-17,-103,0),
        (32,16,.154,.13,-84,7,-104,31,-101,34),(40,17,.184,.128,-68,32,-114,62,-111,29)),
 'Flinch':(11,0,box,(9,-10,.173,-.05,-16,16,-113,-14,-116,0),box),
 'Stagger':(20,0,box,(19,-15,.261,-.12,20,19,-61,-2,-60,0),box)
}
# Separate early action and settle keys keep the limbs from reversing together.
# World-space hip yaw, inclination, compression, translation, upper arm, forearm, hand, heel.
phrases={
'Jab': ((3,8,.181,-.047,-23,12,-147,-23,-140,1),(-17,13,.154,.029,-61,-4,-111,-11,-105,10),(-32,16,.143,.084,-82,-14,-103,-19,-105,14),(-17,9,.157,.026,-36,-2,-146,-18,-130,6)),
'Cross':((-27,11,.228,-.116,-19,-22,-146,27,-134,0),(9,16,.192,.052,-59,0,-113,21,-108,22),(38,18,.173,.149,-76,31,-108,36,-110,35),(9,12,.185,.038,-43,8,-142,22,-143,13)),
'Hook':((24,17,.289,.116,-65,59,-98,14,-101,21),(-6,18,.227,.025,-84,54,-92,-18,-93,11),(-46,14,.211,-.142,-74,-21,-113,-81,-116,1),(-23,14,.198,-.072,-43,-9,-127,-36,-134,4)),
'Uppercut':((-31,23,.39,-.157,-2,-19,-68,8,-71,0),(1,15,.282,.008,-35,-3,-98,14,-103,22),(36,-3,.072,.117,-82,25,-153,29,-149,36),(9,7,.163,.044,-46,-5,-146,20,-144,17)),
'Haymaker':((-37,18,.315,-.164,-31,-62,-116,-34,-109,0),(-3,19,.259,.033,-73,-39,-101,-7,-104,17),(46,24,.246,.176,-64,42,-107,68,-112,35),(17,15,.227,.067,-28,9,-122,35,-115,19)),
'Cut':((-37,2,.212,-.169,-100,-61,-147,-52,-115,0),(-6,11,.18,.007,-91,-38,-113,-23,-75,11),(42,24,.304,.174,-38,47,-58,61,-15,36),(7,16,.236,.058,-17,5,-69,43,-47,17)),
'ReturnCut':((39,21,.312,.146,-26,43,-68,57,-24,37),(12,15,.239,.028,-51,28,-81,34,-43,22),(-41,4,.189,-.142,-97,-55,-124,-63,-94,1),(-24,9,.177,-.085,-53,-29,-109,-32,-82,0)),
'Sweep':((-44,15,.293,-.174,-66,-73,-95,-79,-48,0),(-9,19,.258,-.042,-76,-42,-87,-34,-44,12),(49,16,.266,.167,-73,57,-89,82,-64,39),(17,12,.196,.048,-44,14,-77,48,-46,22)),
'Cleave':((-29,-11,.078,-.135,-144,-31,-171,-26,-165,0),(-5,4,.132,.004,-124,-14,-143,-8,-122,14),(32,35,.429,.189,-34,14,-52,21,-9,34),(6,23,.322,.074,-13,-19,-59,4,-32,21))}
# Progressively close the little finger first. Values describe cumulative flexion.
# QA-009: the fist and both sword grips used to stop at 150/132/112 degrees, an open claw. A closed hand needs over 200.
hands={
'Open':(4,9,14,1,0),'Rest':(5,12,17,2,5),'Loose':(47,91,128,3,26),
'Boxing':(78,162,214,1,50),'Grip':(70,148,198,1,44),'Support':(62,134,182,1,38),
'Defend':(16,27,37,0,14),'Parry':(32,54,70,2,21),'Pickup':(28,69,106,4,30),
'Carry':(48,98,122,1,41),'Interact':(21,42,66,3,16)}
low={'LowIdle':(0,0),'LowForward':(0,1),'LowBack':(0,-1),'LowLeft':(-1,0),'LowRight':(1,0)}
def mix(a,b,t):return tuple(l+(r-l)*ease(t) for l,r in zip(a,b))
def pose(kind,t,stride,stance):
    pitch=2 if kind.startswith('Deep_') else 1 if kind.startswith('Down_') else -1 if kind.startswith('High_') else 0
    if pitch:kind=kind[5:]
    armed=kind.startswith('Armed')
    if armed:kind=kind[5:]
    crouch=kind in low or kind in ('Slide','Lower')
    slide=kind=='Slide'
    sword=kind in ('SwordParry','SwordReady','SwordBlock','Cut','ReturnCut','Sweep','Cleave','Draw')
    frames,active,wind,hit,follow=keys.get(kind,keys['BoxGuard'])
    base=blade if sword else box
    prep={'Jab':.121,'Cross':.18,'Hook':.205,'Uppercut':.26,'Cleave':.294,'Sweep':.237}.get(kind,.22)
    def at(q):
        if kind in phrases:
            load,launch,carry,settle=phrases[kind]
            track=[(0,base),(.52*prep,mix(base,wind,.62)),(prep,load),
                   (prep+.51*(.46-prep),launch),(.46,hit),(.635,carry),(.836,settle),(1,base)]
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
        if kind.endswith('Block'):return hit
        if q<prep:return mix(base,wind,q/prep)
        if q<.645:
            # Continuous tangent through contact, with extremities clamped at reversals.
            a,b,duration,u=(wind,hit,.46-prep,(q-prep)/(.46-prep)) if q<.46 else (hit,follow,.185,(q-.46)/.185)
            tangent=tuple((r-l)/(.645-prep)*1.46 if (r-m)*(m-l)>0 else 0 for l,m,r in zip(wind,hit,follow))
            factor=u*(u-1)*(u if q<.46 else u-1)*duration
            return tuple(v+factor*g for v,g in zip(mix(a,b,u),tangent))
        return mix(follow,base,(q-.645)/.355)
    # The pelvis leads by two samples, chest by one, while wrists trail.
    pulse=sin(pi*t)**2
    twist,lean,drop,shift=at(t+.048*pulse)[:4]
    ua,uy,fa,fy,ha,heel=at(t)[4:]
    turn=at(t+.024*pulse)[0]
    if kind in phrases:
        ha=at(t-.021*pulse)[8]
        heel=at(t+.039*pulse)[9]
    if pitch:
        amount=ease(t/.37)*ease((1-t)/.31)
        # Shift through the supporting legs before the arm accelerates.
        if pitch>0:
            drop+=.256*amount
            lean+=21*amount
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
    if kind.endswith(('Guard','Ready','Block')):
        lean+=sin(2*pi*t)*1.27
        drop+=.011*cos(2*pi*t)
        shift+=.012*sin(2*pi*t)
    if crouch:
        dx,dy=low.get(kind,(0,0))
        moving=bool(dx or dy)
        amount=ease(t) if kind=='Lower' else 1
        swing=sin(2*pi*t)*moving
        lean=amount*(26+dy*4+cos(2*pi*t)*1.3)
        turn=twist=7*swing
        shift=.062*cos(2*pi*t)*moving
        drop=amount*(.537+.024*cos(4*pi*t))
        if slide:
            lean=-23+4*sin(2*pi*t)
            twist,turn,shift,drop=-18,-14,-.105,.902+.018*sin(2*pi*t)
    root=V((shift,-shift*.44 if not crouch else (.109 if slide else .176*amount),-drop))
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
        if crouch:
            u,az=-2+s*swing*21,18*s
            f,bz=-60+s*swing*28,-7*s
            if slide:u,az,f,bz=(26,42,8,33) if lead else (-34,-17,-89,12)
            h=f+5
            if armed and not lead:
                u,az,f,bz,h=(-29,-18,-59,-8,-21) if not slide else (-37,-31,-63,-14,-24)
        if kind in phrases and not striking:
            counter=at(t-.04*pulse)[0]-base[0]
            az+=.22*counter
            u+=.19*counter
            f-=.18*counter
        rollHand=0
        if sword and not lead:
            rollHand={'Cut':-39,'ReturnCut':-54,'Sweep':-70,'Cleave':0}.get(kind,0)*pulse
        put('UpperArm',z(az)@x(u)@y(s*18+rollHand*.21))
        put('LowerArm',z(bz)@x(f)@y(s*21+rollHand*.58))
        put('Hand',z(bz)@x(h)@y(s*18+rollHand))
        for digit in ['Index','Middle','Ring','Little','Thumb']:
            for j in range(1,4):
                style=kind[5:] if kind.startswith('Hand_') else ('Grip' if sword and not lead else 'Support' if sword else 'Boxing')
                if crouch and not (armed and not lead):style='Rest'
                if kind=='BoxParry' and striking:style='Parry'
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
        if crouch:
            roll,yaw=0,s*8
            phase=(t+(0 if lead else .5))%1
            # Constant-speed stance, lifted return.
            reach=.425-phase*1.7 if phase<.5 else -.425+.85*ease(2*phase-1)
            lift=.133*sin(pi*(2*phase-1))**2 if phase>.5 and moving else 0
            ankle=V((s*.385+dx*reach,-dy*reach-.046*s*amount,.235+lift))
            if slide:
                ankle=V((.39,-1.022,.224)) if lead else V((-.67,.24,.322))
                roll,yaw=(-19,-6) if lead else (23,30)
        offset=b('Foot').head_local-pivot
        if not slide:ankle+=z(yaw)@x(roll)@offset-offset
        axis=(ankle-A).normalized()
        L=b('UpperLeg').length
        M=b('LowerLeg').length
        d=min((ankle-A).length,L+M-.002)
        along=(L*L-M*M+d*d)/(2*d)
        pole=V((.29*s,-1,0)) if not slide or lead else V((-.85,-1,.3))
        knee=A+axis*along+(pole-axis*pole.dot(axis)).normalized()*sqrt(max(0,L*L-along*along))
        for n,v in [('UpperLeg',knee-A),('LowerLeg',A+axis*d-knee)]:
            put(n,(b(n).tail_local-b(n).head_local).rotation_difference(v))
        put('Foot',z(yaw)@x(roll))
        put('Toes',z(yaw))
    return root,D
cycles=[(k,v[0],0,0) for k,v in keys.items()]
cycles.extend((name,32 if name!='LowIdle' else 72,1.05,0) for name in low)
cycles.extend((name,20,0,0) for name in ['Slide','Lower'])
cycles.extend(('Armed'+name,32,0,0) for name in list(low)+['Slide'])
cycles.extend((direction+k,keys[k][0],0,0) for direction in ['Down_','High_','Deep_']
              for k in ['Jab','Cross','Hook','Uppercut','Haymaker','Cut','ReturnCut','Sweep','Cleave'])
cycles.extend(('Hand_'+n,2,0,0) for n in hands)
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
rig.animation_data.action=bpy.data.actions['AN_Cut']
rig.hide_set(False)
sc.frame_end=19
sc.frame_set(6)
bpy.ops.wm.save_as_mainfile(filepath=out+'/DungeonVII.blend')
