# Phase IX M12 (sections 86-88): the Mimic, an original creature that passes for a treasure chest.
#   blender -b --factory-startup -P Art/PhaseIX/mimic.py -- Mimic
# Writes Mimic/Mimic.blend and .fbx beside this script. Nothing is written into Assets.
# Shut and settled it has the measure of the dungeon's own chests (DungeonFixtures.Chest: a 1.1 x 0.6 x 0.7 box, two
# bronze bands, a lid 0.18 thick, a brass lock). What gives it away is small: its bands sit a little nearer the
# middle, its lock has a slit with an ember behind it where a keyhole would be, and two tooth tips show at the
# corners of the lid. Roused, the lid is an upper jaw, four splayed legs unfold from under it and a long barbed
# tongue uncoils. The legs and tongue are folded wholly inside the box while it is disguised.
import os,sys,math
here=os.path.dirname(os.path.abspath(__file__))
exec(compile(open(os.path.join(here,'../PhaseIII/forge.py')).read(),'forge','exec'))
folder=os.path.join(here,name);os.makedirs(folder,exist_ok=True)
wood=mat('Bark','613c30')
band=mat('Bronze','9a6a3a')
brass=mat('Brass','e89943')
ink=mat('Ink','251c2b')
ember=mat('Ember','fff05a')
gum=mat('MimicGum','7a1f2b')
tongue=mat('MimicTongue','a0354a')
tooth=mat('MimicTooth','eadfc4')
limb=mat('MimicLimb','3d2a22')
H=.34
def block(x,y,z,w,d,h,m,j):
    verts=[V((x+a*w*.5,y+c*d*.5,z+e*h*.5)) for e in (-1,1) for a,c in [(-1,-1),(1,-1),(1,1),(-1,1)]]
    return geo('Board',verts,[(3,2,1,0),(4,5,6,7)]+[(i,(i+1)%4,4+(i+1)%4,i+4) for i in range(4)],m,j)
def fang(p,d,length,r,j,m=tooth,n=5):
    axis=V(d).normalized();x=axis.orthogonal().normalized();y=axis.cross(x)
    verts=[V(p)+x*r*cos(k*2*pi/n)+y*r*sin(k*2*pi/n) for k in range(n)]+[V(p)+axis*length]
    return geo('Fang',verts,[(k,(k+1)%n,n) for k in range(n)]+[list(reversed(range(n)))],m,j)
bone('Body',(0,0,H),(0,0,H+.3))
bone('Lid',(0,.35,H+.6),(0,-.35,H+.6),'Body')
bone('LidTip',(0,-.36,H+.62),(0,-.44,H+.62),'Lid')
# The tongue lies in four folds along the floor of the box.
fold=[(0,.25,H+.26),(0,-.2,H+.3),(0,.25,H+.35),(0,-.2,H+.4),(0,.22,H+.45)]
for i in range(4):bone('Tongue%d'%(i+1),fold[i],fold[i+1],'Tongue%d'%i if i else 'Body')
bone('TongueTip',fold[4],(0,.3,H+.46),'Tongue4')
legs={}
for s,k in [(1,'L'),(-1,'R')]:
    for front,(a,c,e) in [(True,('Thigh','Shin','Foot')),(False,('Haunch','Calf','Heel'))]:
        f=-1 if front else 1
        hip=(s*.42,f*.2,H+.06);knee=(s*.72,f*.22,H-.04);ankle=(s*.76,f*.24,.05);toe=(s*.8,f*.3,.02)
        bone(a+k,hip,knee,'Body');bone(c+k,knee,ankle,a+k);bone(e+k,ankle,toe,c+k)
        legs[(k,front)]=(a+k,c+k,e+k,hip,knee,ankle,toe)
# --- The chest ---------------------------------------------------------------------------------------------------
block(0,0,H+.3,1.1,.7,.6,wood,'Body')
for s in (-1,1):block(s*.37,0,H+.3,.09,.72,.62,band,'Body')
block(0,0,H+.6,1.0,.6,.03,gum,'Body')
for i in range(7):fang((-.45+i*.15,-.3,H+.6),(0,-.15,1),.1 if i%2 else .13,.028,'Body')
for s in (-1,1):
    for y in (-.15,.05,.22):fang((s*.5,y,H+.6),(s*.1,0,1),.09,.026,'Body')
block(0,0,H+.69,1.12,.72,.18,wood,'Lid')
block(0,-.36,H+.69,.16,.05,.2,brass,'Lid')
# The tell on the lock: a slit, and something behind it.
block(0,-.387,H+.69,.022,.006,.1,ink,'Lid')
ball((0,-.386,H+.7),(.008,.004,.014),ember,'Lid',n=6)
block(0,0,H+.6,1.0,.6,.03,gum,'Lid')
for i in range(6):fang((-.375+i*.15,-.31,H+.6),(0,-.1,-1),.12 if i%2 else .1,.028,'Lid')
for s in (-1,1):
    for y in (-.05,.14):fang((s*.5,y,H+.6),(s*.1,0,-1),.09,.026,'Lid')
    # Two tooth tips that never quite sit inside the lid.
    fang((s*.535,-.335,H+.597),(s*.7,-1,-.1),.035,.012,'Lid')
    ball((s*.2,.12,H+.57),(.05,.05,.04),ember,'Lid',n=8)
    ball((s*.2,.12,H+.545),(.02,.02,.02),ink,'Lid',n=6)
# --- Tongue --------------------------------------------------------------------------------------------------------
for i in range(4):
    a=fold[i];c=fold[i+1];r0=.075-.008*i;r1=.07-.008*i
    tube([(*a,r0,r0*.6),(*c,r1,r1*.6)],tongue,'Tongue%d'%(i+1),8)
    ball(a,(r0,r0,r0*.6),tongue,'Tongue%d'%(i+1),n=8)
ball(fold[4],(.085,.085,.055),tongue,'Tongue4',n=8)
for s in (-1,1):fang((s*.05,.22,H+.45),(s*.9,.8,.1),.09,.022,'Tongue4')
fang((0,.25,H+.45),(0,1,.05),.1,.024,'Tongue4')
# --- Legs: splayed like a crab's, three joints each ---------------------------------------------------------------------
for (k,front),(a,c,e,hip,knee,ankle,toe) in legs.items():
    tube([(*hip,.075),(*knee,.065)],limb,a,7);ball(knee,(.075,.075,.075),limb,a,n=7)
    tube([(*knee,.06),(*ankle,.045)],limb,c,7);ball(ankle,(.052,.052,.052),limb,c,n=7)
    tube([(*ankle,.045),(*toe,.03)],limb,e,6)
    s=1 if k=='L' else -1
    for o in (-1,1):fang((toe[0]+o*.02,toe[1],toe[2]+.01),(s*.3,toe[1]-ankle[1],-.1),.07,.014,e)
rig()
# --- Motions -------------------------------------------------------------------------------------------------------
# lid: degrees open. crouch: knees lifted, which drops the body. reach: how far the tongue is unrolled, 0 to 1.
def leg(u,k,front,swing=0,lift=0,bend=0):
    a,c,e=legs[(k,front)][:3];s=1 if k=='L' else -1
    u[a]=(0,-s*lift,-s*swing);u[c]=(0,-s*bend,0)
def stance(lid=0,crouch=0,reach=0,aim=0,pitch=0,roll=0,yaw=0,curl=0,sway=0,dip=0):
    u={'Body':(pitch,roll,yaw),'Lid':(-lid,0,0),'move':(0,0,dip)}
    for k in 'LR':
        for front in (True,False):leg(u,k,front,0,crouch,-crouch*.6)
    f=180*reach
    u['Tongue1']=(-aim*reach,0,sway*reach);u['Tongue2']=(f+curl*reach,0,sway*reach);u['Tongue3']=(f+curl*reach,0,-sway*reach);u['Tongue4']=(f+curl*reach,0,-sway*reach)
    return u
shut=stance()
# Dormant: every leg turned up into the box. This is the chest.
dormant=stance()
for k in 'LR':
    s=1 if k=='L' else -1
    for front in (True,False):
        a,c,e=legs[(k,front)][:3];dormant[a]=(0,s*180,0)
action('Dormant',2,dormant,dormant)
# Shiver: the lid lifts a finger's width and settles. A sign for anyone watching.
peek=dict(dormant);peek['Lid']=(-4,0,0)
action('Shiver',12,dormant,peek,dormant,(.8,peek),dormant)
half=dict(stance(40,-10,.3,30));
for k in 'LR':
    s=1 if k=='L' else -1
    for front in (True,False):half[legs[(k,front)][0]]=(0,s*90,0)
idle=stance(14,6,0)
guard=stance(30,18,.12,40)
# Reveal: the lid flies up, the legs drive down and out, the tongue comes over the teeth.
action('Reveal',30,dormant,(.2,peek),(.5,half),(.75,stance(70,-6,.9,25,-10)),guard)
action('Settle',36,guard,(.3,stance(20,10,0)),(.6,half),(.85,peek),dormant)
action('Idle',64,idle,stance(18,8,.05,30,2,0,4),stance(10,5,0,0,0,0,-3),idle)
action('Alert',30,guard,stance(48,10,.5,35,-8,0,0,-20),stance(44,12,.5,35,-6,0,0,-10,12),guard)
action('Guard',40,guard,stance(34,20,.15,40,2,2),guard)
for label,side in [('TurnLeft',1),('TurnRight',-1)]:
    t=stance(30,14,.12,40,0,4*side,26*side)
    action(label,14,guard,t,guard)
action('Start',8,idle,stance(22,22,.05,30,6),guard)
action('Stop',10,guard,stance(20,10,0,0,-3),idle)
def gait(quick):
    keys=[]
    A=30 if quick else 20
    for i in range(9):
        t=i/8
        u=stance(26+(10 if quick else 4)*math.sin(4*math.pi*t),12,.12,40,(5 if quick else 2)*math.sin(4*math.pi*t),4*math.sin(2*math.pi*t))
        for k,off in [('L',0),('R',.5)]:
            for front,o in [(True,off),(False,off+.5)]:
                ph=2*math.pi*(t+o)
                leg(u,k,front,A*math.sin(ph),12+max(0,-math.cos(ph))*(34 if quick else 24),-8)
        keys.append(u)
    action('Run' if quick else 'Walk',14 if quick else 24,*keys)
gait(False);gait(True)
# Chomp: the lid thrown back, a short hop, and shut.
gape=stance(95,26,.1,30,-14)
snap=stance(2,4,0,0,16)
action('Chomp',26,guard,(.42,gape),(.56,snap),(.72,stance(12,14,0,0,6)),guard)
# Lash: the tongue thrown out to its full length, low and flat.
coil=stance(70,22,.35,60,-8,0,-14,30)
whip=stance(60,10,1,8,6,0,10,-6,6)
action('Lash',30,guard,(.4,coil),(.54,whip),(.66,stance(58,12,1,4,4,0,4,6,-8)),(.84,stance(40,16,.4,40)),guard)
# Gulp: what it does to a hand in its mouth. Wide, forward, and it closes on whatever is there.
wide=stance(118,30,.2,30,-22)
action('Gulp',34,guard,(.5,wide),(.62,stance(0,0,0,0,22)),(.8,stance(6,10,0,0,10)),guard)
# Crash: gathers itself, leaves the floor and comes down flat.
squat=stance(16,44,0,0,4)
up=stance(40,-16,.1,30,-10)
flat=stance(4,50,0,0,2)
action('Crash',34,guard,(.36,squat),(.52,up),(.64,flat),(.82,stance(18,30,0,0,0)),guard)
hurt=stance(60,8,.5,20,-12,10,0,40);daze=stance(50,30,.9,-10,10,-8,0,10,10)
action('Flinch',10,guard,hurt,guard)
action('HeavyHit',16,guard,hurt,daze,guard)
action('Parried',12,snap,hurt,daze)
action('Stunned',24,daze,stance(56,34,.95,-14,12,6,0,14,-10),daze)
action('Recover',14,daze,stance(30,24,.3,30),guard)
down=stance(112,62,1,-16,0,16,0,6,14)
action('Death',30,guard,hurt,stance(100,40,.9,-6,-6,10),down,down)
action('Dead',2,down,down)
# What the disguise must be: nothing outside the chest.
import numpy as np
def extent(label,frame=1):
    arm.animation_data.action=b.data.actions[label];sc.frame_set(frame)
    surface=mesh.evaluated_get(b.context.evaluated_depsgraph_get()).data
    co=np.empty(len(surface.vertices)*3,dtype=np.float32);surface.vertices.foreach_get('co',co);co=co.reshape(-1,3)
    return co.min(axis=0),co.max(axis=0)
lo,hi=extent('Dormant')
print('MIMIC dormant x %.3f..%.3f y %.3f..%.3f z %.3f..%.3f (height %.3f)'%(lo[0],hi[0],lo[1],hi[1],lo[2]-H,hi[2]-H,hi[2]-lo[2]))
lo,hi=extent('Lash',17)
print('MIMIC lash reaches y %.2f; stands z %.2f..%.2f'%(lo[1],lo[2],hi[2]))
lo,hi=extent('Chomp',12)
print('MIMIC gape top z %.2f'%hi[2])
lo,hi=extent('Guard')
print('MIMIC guard x %.2f..%.2f z %.2f..%.2f'%(lo[0],hi[0],lo[2],hi[2]))
print('MIMIC faces',len(mesh.data.polygons),'bones',len(bones))
finish()
