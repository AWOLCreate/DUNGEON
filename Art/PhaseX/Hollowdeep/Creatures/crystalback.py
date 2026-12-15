# Phase X milestone 10 (sections 38-39): the Crystalback, an original heavy quadruped that grazes on mineral seams.
# Run from the project root:
#   blender -b --factory-startup -P Art/PhaseX/Hollowdeep/Creatures/crystalback.py -- Crystalback
# Writes Crystalback/Crystalback.blend and .fbx beside this script. Nothing is written into Assets.
# Built with the Phase III creature forge (tube and ball sculpting, voxel fuse, distance skinning, pose keys),
# its own skeleton: a low, broad body on four column legs, a crystal ridge in five breakable clusters, a horn,
# a glowing throat gland (its weak point) and a heavy tail club.
import os,sys,math
here=os.path.dirname(os.path.abspath(__file__))
exec(compile(open(os.path.join(here,'../../../PhaseIII/forge.py')).read(),'forge','exec'))
folder=os.path.join(here,name);os.makedirs(folder,exist_ok=True)
hide=mat('Basalt','4c4852')
plate=mat('Slab','2c2d35')
belly=mat('Pumice','9d8f80')
quartz=mat('Quartz','7fe0d6')
gland=mat('Gland','62ffe9')
glint=mat('Glint','ffb347')
nail=mat('Horn','3a3530')
# Skeleton. Forward is -Y, up is +Z, metres.
bone('Croup',(0,.75,1.02),(0,.3,1.07))
bone('Spine',(0,.3,1.07),(0,-.2,1.12),'Croup')
bone('Withers',(0,-.2,1.12),(0,-.62,1.1),'Spine')
bone('Nape',(0,-.62,1.1),(0,-.9,1.0),'Withers')
bone('Skull',(0,-.9,1.0),(0,-1.35,.86),'Nape')
bone('Jaw',(0,-1.0,.78),(0,-1.45,.68),'Skull')
bone('Horn',(0,-1.38,1.0),(0,-1.64,1.16),'Skull')
bone('Tail',(0,.75,1.0),(0,1.3,.84),'Croup')
bone('Club',(0,1.3,.84),(0,1.78,.62),'Tail')
# Tip bones: strike sockets at the horn point and the club head (the forge exports no leaf bones).
bone('HornTip',(0,-1.66,1.18),(0,-1.74,1.22),'Horn')
bone('ClubTip',(0,1.74,.64),(0,1.86,.6),'Club')
# Body: broad and low.
tube([(0,1.0,.98,.2),(0,.72,1.0,.44,.42),(0,.35,1.06,.5,.47),(0,-.05,1.11,.52,.49),(0,-.45,1.1,.52,.5),(0,-.75,1.04,.42,.42),(0,-.92,.99,.32)],hide,'',16)
ball((0,-1.08,.92),(.3,.33,.27),hide)
tube([(0,-1.18,.88,.25,.23),(0,-1.4,.8,.18,.16),(0,-1.53,.76,.11,.1)],hide)
tube([(0,.85,1.0,.26,.24),(0,1.15,.9,.2,.18),(0,1.45,.76,.15,.13),(0,1.66,.66,.1)],hide)
ball((0,1.72,.64),(.2,.23,.17),hide)
for s,k in [(-1,'R'),(1,'L')]:
    x=.4*s
    bone('Shoulder'+k,(x*.85,-.55,1.05),(x,-.52,.55),'Withers');bone('Fore'+k,(x,-.52,.55),(x,-.56,.16),'Shoulder'+k);bone('Foot'+k,(x,-.56,.16),(x,-.78,.06),'Fore'+k)
    tube([(x*.8,-.55,1.0,.24),(x,-.53,.75,.22),(x,-.52,.55,.19),(x,-.54,.35,.17),(x,-.56,.16,.16),(x,-.6,.07,.17)],hide)
    ball((x,-.63,.08),(.2,.25,.09),hide)
    bone('Haunch'+k,(x*.85,.55,1.0),(x,.62,.55),'Croup');bone('Calf'+k,(x,.62,.55),(x,.66,.16),'Haunch'+k);bone('Heel'+k,(x,.66,.16),(x,.46,.06),'Calf'+k)
    tube([(x*.8,.55,1.0,.26),(x,.6,.75,.24),(x,.62,.55,.2),(x,.66,.35,.17),(x,.66,.16,.16),(x,.62,.07,.17)],hide)
    ball((x,.58,.08),(.2,.25,.09),hide)
fuse(.03)
def zones(x,y,z):
    k='L' if x>0 else 'R'
    if y>.95 and z>.4:return ['Tail','Club']+(['Croup'] if y<1.1 else [])
    if y<-.88 and z>.5:return ['Skull','Jaw','Nape'] if y>-1.02 else ['Skull','Jaw']
    if z<.62 or (abs(x)>.33 and z<.84):
        if y<0:return ['Shoulder'+k,'Fore'+k,'Foot'+k]+(['Withers','Spine'] if z>.58 else [])
        return ['Haunch'+k,'Calf'+k,'Heel'+k]+(['Croup','Spine'] if z>.58 else [])
    return ['Croup','Spine','Withers','Nape','Skull','Tail']
weigh(zones,.13)
# Rigid details on the skinned hull.
for s,k in [(-1,'R'),(1,'L')]:
    ball((s*.2,-1.27,.98),(.06,.045,.045),plate,'Skull',-s*20)
    ball((s*.205,-1.295,.985),(.04,.025,.03),glint,'Skull',-s*20)
    # Brow crystals and tusks.
    tube([(s*.17,-1.2,1.1,.05),(s*.24,-1.22,1.22,.035),(s*.27,-1.18,1.3,.003)],quartz,'Skull',6)
    tube([(s*.12,-1.46,.72,.035),(s*.16,-1.58,.82,.003)],nail,'Jaw',6)
    # Armour slabs down each flank, over shoulder and haunch.
    for i,(y,j) in enumerate([(-.62,'Withers'),(-.3,'Withers'),(.05,'Spine'),(.4,'Croup')]):
        ball((s*.5,y,1.06),(.08,.19,.27),plate,j,s*12)
    ball((s*.44,-.55,.82),(.09,.2,.2),plate,'Shoulder'+k,s*8)
    ball((s*.46,.58,.82),(.09,.22,.22),plate,'Haunch'+k,s*8)
    for y,j in [(-.62,'Foot'+k),(.58,'Heel'+k)]:
        for c in (-1,0,1):tube([(s*.4+c*.09,y-.22,.06,.035),(s*.4+c*.1,y-.29,.02,.003)],nail,j,6)
# The pale underside and the glowing throat gland: what armour does not cover.
ball((0,-.1,.66),(.34,.62,.07),belly,'Spine')
ball((0,-.87,.74),(.15,.11,.13),gland,'Nape')
# Horn.
tube([(0,-1.33,1.02,.1),(0,-1.47,1.08,.075),(0,-1.6,1.15,.04),(0,-1.68,1.2,.004)],quartz,'Horn',7)
# Crystal ridge: five clusters, each on its own bone so it can be broken off.
ridge=[(-.58,'Withers',.55),(-.27,'Withers',.7),(.05,'Spine',.78),(.36,'Croup',.66),(.66,'Croup',.48)]
for i,(y,parent,h) in enumerate(ridge):
    z=1.1+.47*(1-abs(y)*.4)
    bone('Crystal'+str(i),(0,y,z-.08),(0,y,z+.25),parent)
    for dx,dy,lean,size in [(0,0,0,1),(-.16,.08,-18,.7),(.16,-.06,18,.72),(-.08,-.12,-8,.55),(.1,.13,10,.5)]:
        hh=h*size;r=.11*size
        tx=dx+math.sin(math.radians(lean))*hh;ty=dy+.08*hh
        tube([(dx,y+dy,z-.12,r),(dx+(tx-dx)*.55,y+(dy+ty)*.5,z+hh*.55,r*.82),(tx,y+ty,z+hh,.004)],quartz,'Crystal'+str(i),6)
tube([(0,1.62,.8,.07),(0,1.7,.92,.003)],quartz,'Club',6)
for s in (-1,1):tube([(s*.14,1.74,.72,.06),(s*.24,1.8,.8,.003)],quartz,'Club',6)
rig()
def stance(pitch=0,jaw=0,dip=0,yaw=0,tail=0,roll=0):
    return {'Spine':(pitch*.3,roll*.3,yaw*.35),'Withers':(pitch*.7,roll*.5,yaw*.65),'Nape':(-pitch*.3,0,-yaw*.25),'Skull':(-pitch*.4,0,-yaw*.4),
        'Jaw':(jaw,0,0),'Tail':(pitch*.2,0,tail),'Club':(0,0,tail*.6),'move':(0,0,dip),
        'ShoulderL':(-pitch,0,0),'ShoulderR':(-pitch,0,0)}
idle=stance()
guard=stance(6,4,-.03,0,8)
action('Idle',72,idle,stance(-2,3,.01,4,-10),stance(1,0,0,-3,6),idle)
action('Alert',30,guard,stance(-8,10,0,6,14),guard)
action('Guard',40,guard,stance(3,3,-.02,2,-14),guard)
for label,side in [('TurnLeft',1),('TurnRight',-1)]:action(label,18,guard,stance(5,4,-.03,26*side,-22*side),guard)
action('Start',10,idle,stance(10,2,-.05),guard)
action('Stop',12,guard,stance(-4,3,0,-3,14),idle)
def gait(quick):
    keys=[]
    A=26 if quick else 17
    for i in range(9):
        t=i/8
        u=stance((4 if quick else 2)*math.sin(2*math.pi*t*2),3,.035*abs(math.sin(2*math.pi*t)),3*math.sin(2*math.pi*t),12*math.sin(2*math.pi*t))
        for k,off in [('L',0),('R',.5)]:
            for limb,o in [('front',off),('hind',off+.5)]:
                ph=2*math.pi*(t+o)
                a=A*math.sin(ph);lift=max(0,-math.cos(ph))
                if limb=='front':u['Shoulder'+k]=(a-lift*10,0,0);u['Fore'+k]=(lift*55,0,0);u['Foot'+k]=(-lift*25,0,0)
                else:u['Haunch'+k]=(a-lift*14,0,0);u['Calf'+k]=(lift*40,0,0);u['Heel'+k]=(-lift*30,0,0)
        keys.append(u)
    action('Run' if quick else 'Walk',22 if quick else 36,*keys)
gait(False);gait(True)
# Headbutt: head drawn up and back, then driven down and forward.
up=stance(-10,8,.01,0,-10);up['Skull']=(-22,0,0);up['Nape']=(-14,0,0)
butt=stance(14,0,-.06,0,12);butt['Skull']=(24,0,0);butt['Nape']=(12,0,0)
action('Headbutt',34,guard,(.4,up),(.56,butt),(.74,stance(8,2,-.04,0,6)),guard)
# Charge: head dropped, a hard drive on all four legs.
low=stance(16,0,-.09,0,4);low['Skull']=(18,0,0);low['Nape']=(14,0,0)
for k in 'LR':low['Haunch'+k]=(-18,0,0);low['Calf'+k]=(14,0,0)
drive=dict(low);drive['move']=(0,0,-.04)
for k,sg in [('L',1),('R',-1)]:drive['Shoulder'+k]=(-16+sg*22,0,0);drive['Haunch'+k]=(-20-sg*18,0,0)
drive2=dict(drive)
for k,sg in [('L',-1),('R',1)]:drive2['Shoulder'+k]=(-16+sg*22,0,0);drive2['Haunch'+k]=(-20-sg*18,0,0)
action('Charge',48,guard,(.3,low),(.45,drive),(.55,drive2),(.65,drive),(.78,stance(4,6,-.04,0,10)),guard)
# Tail sweep: body coils one way, the club whips round the other.
coil=stance(2,4,-.04,-24,-40,6)
whip=stance(4,2,-.05,26,70,-6)
action('Tailsweep',40,guard,(.38,coil),(.55,whip),(.72,stance(3,2,-.03,12,30)),guard)
# Quake: rears on the hind legs and brings both forefeet down; the ridge crystals ring.
rear=stance(-34,14,.05,0,-16);rear['Croup']=(-20,0,0)
for k in 'LR':rear['Shoulder'+k]=(-40,0,0);rear['Fore'+k]=(70,0,0);rear['Haunch'+k]=(18,0,0)
slam=stance(12,4,-.08,0,14)
for k in 'LR':slam['Shoulder'+k]=(-18,0,0);slam['Fore'+k]=(-6,0,0)
action('Quake',52,guard,(.42,rear),(.56,slam),(.72,stance(9,2,-.06,0,8)),guard)
# Bristle: braces low, tail curled in, ridge presented.
brace=stance(10,0,-.12,0,-30,0);brace['Skull']=(24,0,0)
for k in 'LR':brace['Haunch'+k]=(-10,0,0);brace['Calf'+k]=(18,0,0);brace['Fore'+k]=(14,0,0)
action('Bristle',44,guard,(.25,brace),(.7,brace),(.82,stance(-6,10,.0,0,20)),guard)
# Feeding: head down at the rock, jaw working.
graze=stance(12,0,-.05,0,6);graze['Nape']=(34,0,0);graze['Skull']=(22,0,0)
chew=dict(graze);chew['Jaw']=(16,0,0);chew['Skull']=(26,0,0)
action('Feed',48,graze,chew,graze,chew,graze)
hurt=stance(-12,14,-.03,16,-18,4);daze=stance(10,16,-.06,-14,16,-4)
action('Flinch',12,guard,hurt,guard)
action('HeavyHit',18,guard,hurt,daze,guard)
action('Parried',12,butt,hurt,daze)
action('Stunned',26,daze,stance(13,12,-.07,-8,-10,3),daze)
action('Recover',16,daze,stance(-4,3,-.03),guard)
down={'Croup':(0,80,0),'move':(.25,0,-.45),'Nape':(10,0,-10),'Jaw':(14,0,0),'Tail':(0,0,-6),'ShoulderL':(-24,0,0),'HaunchL':(-26,0,0)}
action('Death',36,guard,hurt,{'Croup':(0,38,0),'move':(.12,0,-.2)},down,down)
action('Dead',2,down,down)
finish()
