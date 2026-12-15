# Phase X milestone 11 (sections 38, 40): the Burrower, an original pale, nearly blind tunnel predator.
#   blender -b --factory-startup -P Art/PhaseX/Hollowdeep/Creatures/burrower.py -- Burrower
# Writes Burrower/Burrower.blend and .fbx beside this script. Nothing is written into Assets.
# Silhouette: long digging forelimbs with three hooked claws, short hind legs, a flat shovel head with two pink
# sensory frills that read the ground, rows of sensory pits on the snout, milk-white vestigial eyes.
import os,sys,math
here=os.path.dirname(os.path.abspath(__file__))
exec(compile(open(os.path.join(here,'../../../PhaseIII/forge.py')).read(),'forge','exec'))
folder=os.path.join(here,name);os.makedirs(folder,exist_ok=True)
pale=mat('Pallor','d8cfc4')
membrane=mat('Membrane','c97c86')
pit=mat('Pit','3a2a30')
tooth=mat('Ivory','e8dcc0')
claw=mat('Nail','4a4038')
milk=mat('Milk','eef3f2')
bone('Croup',(0,.55,.85),(0,.15,.95))
bone('Spine',(0,.15,.95),(0,-.25,1.05),'Croup')
bone('Withers',(0,-.25,1.05),(0,-.55,1.1),'Spine')
bone('Nape',(0,-.55,1.1),(0,-.85,1.05),'Withers')
bone('Skull',(0,-.85,1.05),(0,-1.25,.92),'Nape')
bone('Jaw',(0,-.92,.92),(0,-1.3,.84),'Skull')
bone('MuzzleTip',(0,-1.36,.9),(0,-1.44,.9),'Skull')
bone('Tail',(0,.55,.85),(0,1.05,.6),'Croup')
bone('TailTip',(0,1.05,.6),(0,1.45,.45),'Tail')
tube([(0,.75,.82,.12),(0,.5,.86,.27,.25),(0,.15,.95,.3,.28),(0,-.25,1.03,.31,.29),(0,-.55,1.07,.25,.25),(0,-.8,1.05,.16)],pale,'',14)
ball((0,-1.0,1.0),(.23,.27,.15),pale)
tube([(0,-1.1,.98,.2,.12),(0,-1.3,.93,.14,.08),(0,-1.42,.9,.06)],pale)
tube([(0,.6,.85,.13),(0,1.0,.66,.08),(0,1.42,.46,.025)],pale)
for s,k in [(-1,'R'),(1,'L')]:
    x=.32*s
    bone('Shoulder'+k,(x*.8,-.45,1.0),(x*1.15,-.62,.55),'Withers');bone('Fore'+k,(x*1.15,-.62,.55),(x*1.1,-.82,.12),'Shoulder'+k)
    bone('Foot'+k,(x*1.1,-.82,.12),(x*1.1,-1.02,.04),'Fore'+k);bone('Claw'+k,(x*1.1,-1.1,.04),(x*1.1,-1.2,.03),'Foot'+k)
    tube([(x*.8,-.45,1.0,.13),(x*1.0,-.55,.75,.12),(x*1.15,-.62,.55,.1),(x*1.12,-.75,.3,.08),(x*1.1,-.82,.12,.07),(x*1.1,-.95,.05,.07)],pale)
    bone('Haunch'+k,(x*.8,.45,.85),(x,.62,.45),'Croup');bone('Calf'+k,(x,.62,.45),(x,.48,.14),'Haunch'+k);bone('Heel'+k,(x,.48,.14),(x,.3,.04),'Calf'+k)
    tube([(x*.8,.45,.85,.15),(x,.6,.55,.12),(x,.62,.45,.1),(x,.5,.22,.07),(x,.48,.14,.06),(x,.36,.05,.06)],pale)
    bone('Frill'+k,(s*.14,-.9,1.12),(s*.42,-.82,1.3),'Skull')
fuse(.022)
def zones(x,y,z):
    k='L' if x>0 else 'R'
    if y>.7 and z>.3:return ['Tail','TailTip']+(['Croup'] if y<.8 else [])
    if y<-.8 and z>.72:return ['Skull','Jaw','Nape'] if y>-.95 else ['Skull','Jaw']
    if y<-.3 and (z<.85 or abs(x)>.24):return ['Shoulder'+k,'Fore'+k,'Foot'+k]+(['Withers'] if z>.8 else [])
    if y>.25 and (z<.7 or abs(x)>.24):return ['Haunch'+k,'Calf'+k,'Heel'+k]+(['Croup'] if z>.65 else [])
    return ['Croup','Spine','Withers','Nape']
weigh(zones,.09)
for s,k in [(-1,'R'),(1,'L')]:
    x=.32*s
    # Sensory frills: two thin pink fans swept back from the skull.
    for i in range(4):
        a=math.radians(-30+20*i)
        tube([(s*.16,-.9,1.12,.03),(s*(.2+.17*math.cos(a)),-.86+.05*i,1.16+.17*math.sin(a)+.08,.025),(s*(.24+.26*math.cos(a)),-.8+.07*i,1.2+.24*math.sin(a)+.1,.004)],membrane,'Frill'+k,5)
    ball((s*.3,-.84,1.24),(.16,.03,.1),membrane,'Frill'+k,-s*35)
    # Sensory pits along the snout, milky vestigial eyes.
    for i in range(4):ball((s*.13,-1.12-.07*i,1.0-.02*i),(.02,.02,.012),pit,'Skull')
    ball((s*.17,-1.02,1.07),(.035,.03,.025),milk,'Skull',-s*20)
    for i in range(4):tube([(s*.09,-1.15-.05*i,.88,.018),(s*.09,-1.17-.05*i,.8,.002)],tooth,'Jaw',6)
    # Three hooked digging claws per hand.
    for c in (-1,0,1):tube([(x*1.1+c*.05,-.98,.06,.03),(x*1.1+c*.06,-1.12,.06,.024),(x*1.1+c*.065,-1.22,.02,.003)],claw,'Foot'+k,6)
    for c in (-1,1):tube([(x+c*.04,.32,.05,.02),(x+c*.045,.24,.02,.002)],claw,'Heel'+k,5)
# Bony ridge plates down the spine.
for i in range(6):
    y=-.6+.22*i;j='Withers' if i<2 else 'Spine' if i<4 else 'Croup'
    tube([(0,y,1.1-.03*i+.2,.05),(0,y+.05,1.1-.03*i+.3,.003)],tooth,j,5)
rig()
def stance(pitch=0,jaw=0,dip=0,yaw=0,tail=0,frill=0):
    return {'Spine':(pitch*.3,0,yaw*.35),'Withers':(pitch*.7,0,yaw*.65),'Nape':(-pitch*.3,0,-yaw*.25),'Skull':(-pitch*.4,0,-yaw*.4),
        'Jaw':(jaw,0,0),'Tail':(pitch*.2,0,tail),'TailTip':(0,0,tail*.6),'move':(0,0,dip),
        'FrillL':(0,frill,0),'FrillR':(0,-frill,0),'ShoulderL':(-pitch,0,0),'ShoulderR':(-pitch,0,0)}
idle=stance(4,2,-.03,0,0,0)
guard=stance(10,6,-.08,0,8,14)
action('Idle',64,idle,stance(6,4,-.04,6,-10,8),stance(2,1,-.02,-5,8,-4),idle)
# Alert: head pressed toward the floor, frills flared to read the rock.
listen=stance(18,2,-.1,0,0,26);listen['Nape']=(14,0,0);listen['Skull']=(10,0,0)
action('Alert',34,guard,listen,listen,guard)
action('Guard',40,guard,stance(12,8,-.09,3,-12,18),guard)
for label,side in [('TurnLeft',1),('TurnRight',-1)]:action(label,14,guard,stance(10,6,-.08,28*side,-24*side,14),guard)
action('Start',8,idle,stance(16,4,-.1),guard)
action('Stop',10,guard,stance(2,3,-.03,-3,14),idle)
def gait(quick):
    keys=[]
    A=34 if quick else 22
    for i in range(9):
        t=i/8
        u=stance((10 if quick else 6)+(5 if quick else 3)*math.sin(4*math.pi*t),4,-.05+.03*abs(math.sin(2*math.pi*t)),4*math.sin(2*math.pi*t),16*math.sin(2*math.pi*t),10)
        for k,off in [('L',0),('R',.5)]:
            for limb,o in [('front',off),('hind',off+(.25 if quick else .5))]:
                ph=2*math.pi*(t+o)
                a=A*math.sin(ph);lift=max(0,-math.cos(ph))
                if limb=='front':u['Shoulder'+k]=(a-lift*15,0,0);u['Fore'+k]=(lift*45,0,0);u['Foot'+k]=(-lift*30,0,0)
                else:u['Haunch'+k]=(a-lift*16,0,0);u['Calf'+k]=(-lift*40,0,0);u['Heel'+k]=(lift*30,0,0)
        keys.append(u)
    action('Run' if quick else 'Walk',16 if quick else 28,*keys)
gait(False);gait(True)
# Spring: a coiled crouch, then a long low leap with the jaws open.
coil=stance(22,20,-.16,0,-20,20)
for k in 'LR':coil['Haunch'+k]=(-30,0,0);coil['Calf'+k]=(-30,0,0);coil['Shoulder'+k]=(-36,0,0);coil['Fore'+k]=(40,0,0)
leap=stance(-6,34,.08,0,10,24)
for k in 'LR':leap['Shoulder'+k]=(-70,0,0);leap['Fore'+k]=(-20,0,0);leap['Haunch'+k]=(50,0,0);leap['Heel'+k]=(20,0,0)
snap=stance(12,0,-.06,0,12,12)
action('Spring',36,guard,(.3,coil),(.5,leap),(.62,snap),(.78,stance(14,4,-.08)),guard)
# Rake: the right claw hooks across.
wind=stance(6,6,-.06,-22,-20,10);wind['ShoulderR']=(-80,-40,20)
rake=stance(10,4,-.08,24,24,10);rake['ShoulderR']=(-50,30,-30);rake['ForeR']=(20,0,0)
action('Rake',28,guard,(.35,wind),(.52,rake),(.7,stance(10,4,-.08,12)),guard)
# Creep: belly to the floor, both claws scything low as it advances.
low=stance(24,4,-.22,0,0,22)
for k in 'LR':low['Haunch'+k]=(-24,0,0);low['Calf'+k]=(-26,0,0)
cut1=dict(low);cut1['ShoulderL']=(-55,-30,0);cut1['ShoulderR']=(-10,20,0)
cut2=dict(low);cut2['ShoulderR']=(-55,30,0);cut2['ShoulderL']=(-10,-20,0)
action('Creep',40,guard,(.3,low),(.48,cut1),(.62,cut2),(.78,low),guard)
# Erupt: up out of a crouch, both claws thrown upward.
under=stance(28,10,-.24,0,0,26)
for k in 'LR':under['Shoulder'+k]=(-20,0,0);under['Fore'+k]=(60,0,0)
up=stance(-30,30,.08,0,-20,30)
for k in 'LR':up['Shoulder'+k]=(-120,0,0);up['Fore'+k]=(-30,0,0)
action('Erupt',30,under,(.35,under),(.55,up),(.75,stance(6,8,-.06)),guard)
# Maul: rears, both claws high, brought down together.
rear=stance(-34,20,.05,0,-16,30);rear['Croup']=(-14,0,0)
for k in 'LR':rear['Shoulder'+k]=(-140,0,0);rear['Fore'+k]=(-30,0,0);rear['Haunch'+k]=(20,0,0)
drop=stance(20,4,-.14,0,14,10)
for k in 'LR':drop['Shoulder'+k]=(-30,0,0);drop['Fore'+k]=(10,0,0)
action('Maul',46,guard,(.45,rear),(.58,drop),(.76,stance(16,4,-.12,0,8)),guard)
# Burrow and Emerge: the claws dig; the body sinks and rises in the game, not in the clip.
dig1=stance(30,6,-.2,0,10,24);dig1['ShoulderL']=(-70,0,0);dig1['ShoulderR']=(10,0,0);dig1['ForeL']=(30,0,0)
dig2=stance(30,6,-.2,0,-10,24);dig2['ShoulderR']=(-70,0,0);dig2['ShoulderL']=(10,0,0);dig2['ForeR']=(30,0,0)
action('Burrow',30,dig1,dig2,dig1,dig2,dig1)
rise1=stance(-10,10,-.1,0,0,20);rise1['ShoulderL']=(-100,0,0);rise1['ShoulderR']=(-40,0,0)
rise2=dict(rise1);rise2['ShoulderR']=(-100,0,0);rise2['ShoulderL']=(-40,0,0)
action('Emerge',30,rise1,rise2,rise1,guard)
hurt=stance(-8,24,-.05,18,-20,-10);daze=stance(18,18,-.12,-14,16,-16)
action('Flinch',10,guard,hurt,guard)
action('HeavyHit',16,guard,hurt,daze,guard)
action('Parried',12,snap,hurt,daze)
action('Stunned',24,daze,stance(22,14,-.14,-8,-10,-20),daze)
action('Recover',14,daze,stance(4,3,-.05),guard)
down={'Croup':(0,-84,0),'move':(-.2,0,-.36),'Nape':(14,0,8),'Jaw':(18,0,0),'Tail':(0,0,6),'ShoulderR':(-40,0,0),'HaunchR':(-30,0,0),'FrillL':(0,-20,0)}
action('Death',32,guard,hurt,{'Croup':(0,-40,0),'move':(-.1,0,-.18)},down,down)
action('Dead',2,down,down)
finish()
