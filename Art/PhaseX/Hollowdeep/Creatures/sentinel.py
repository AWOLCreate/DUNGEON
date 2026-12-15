# Phase X milestone 12 (section 42): the Foundry Sentinel, an original stone-and-iron guardian of the old works.
#   blender -b --factory-startup -P Art/PhaseX/Hollowdeep/Creatures/sentinel.py -- Sentinel
# Writes Sentinel/Sentinel.blend and .fbx beside this script. Nothing is written into Assets.
# Silhouette: a hunched knuckle-walking construct, a furnace barrel for a chest behind a riveted breast plate,
# great hammer forearms, two smoke stacks on its back, a small head with one furnace slit for an eye.
# Every part is rigid on its bone, as a machine's should be; only the waist is skinned.
import os,sys,math
here=os.path.dirname(os.path.abspath(__file__))
exec(compile(open(os.path.join(here,'../../../PhaseIII/forge.py')).read(),'forge','exec'))
folder=os.path.join(here,name);os.makedirs(folder,exist_ok=True)
iron=mat('Iron','4a4f55')
rust=mat('Rust','8a4a2a')
stone=mat('Stone','7b7468')
brass=mat('Fitting','b08a3c')
fire=mat('Furnace','ff6a1a')
soot=mat('Soot','1d1a18')
bone('Croup',(0,.1,1.15),(0,0,1.4))
bone('Spine',(0,0,1.4),(0,-.1,1.75),'Croup')
bone('Withers',(0,-.1,1.75),(0,-.15,2.15),'Spine')
bone('Nape',(0,-.2,2.15),(0,-.3,2.35),'Withers')
bone('Skull',(0,-.3,2.35),(0,-.55,2.4),'Nape')
bone('Core',(0,-.3,1.85),(0,-.45,1.85),'Withers')
bone('Vent',(0,-.62,1.85),(0,-.75,1.85),'Withers')
bone('PlateC',(0,-.58,1.95),(0,-.68,1.95),'Withers')
for s,k in [(-1,'R'),(1,'L')]:
    bone('Shoulder'+k,(s*.55,-.15,2.05),(s*.75,-.25,1.45),'Withers')
    bone('Fore'+k,(s*.75,-.25,1.45),(s*.8,-.45,.75),'Shoulder'+k)
    bone('Foot'+k,(s*.8,-.45,.75),(s*.8,-.5,.35),'Fore'+k)
    bone('FistTip'+k,(s*.8,-.5,.28),(s*.8,-.5,.18),'Foot'+k)
    bone('Plate'+k,(s*.62,-.15,2.25),(s*.72,-.15,2.42),'Shoulder'+k)
    bone('Haunch'+k,(s*.3,.1,1.15),(s*.35,.05,.6),'Croup')
    bone('Calf'+k,(s*.35,.05,.6),(s*.35,.15,.12),'Haunch'+k)
    bone('Heel'+k,(s*.35,.15,.12),(s*.35,-.15,.04),'Calf'+k)
# The skinned waist joining hips to chest.
tube([(0,.12,1.08,.3,.24),(0,.02,1.35,.28,.22),(0,-.06,1.62,.32,.26),(0,-.1,1.75,.36)],iron,'',12)
fuse(.03)
def zones(x,y,z):
    if z<1.3:return ['Croup','Spine']
    if z>1.6:return ['Withers','Spine']
    return ['Spine','Croup','Withers']
weigh(zones,.12)
# Hips: a heavy stone girdle.
ball((0,.08,1.15),(.42,.3,.2),stone,'Croup')
# Chest: the furnace barrel, banded in iron.
ball((0,-.15,1.85),(.55,.45,.5),stone,'Withers')
for z in (1.6,2.1):tube([(-.5,-.15,z,.04),(0,-.62,z,.04),(.5,-.15,z,.04)],iron,'Withers',6)
# The furnace glows through a grate under the breast plate; the plate covers it until it is broken off.
ball((0,-.5,1.85),(.24,.08,.24),fire,'Core')
for x in (-.15,-.05,.05,.15):tube([(x,-.58,1.64,.018),(x,-.58,2.06,.018)],soot,'Core',5)
ball((0,-.66,1.95),(.42,.08,.36),iron,'PlateC')
for x,z in [(-.3,1.7),(.3,1.7),(-.32,2.15),(.32,2.15),(0,2.25)]:ball((x,-.73,z),(.03,.02,.03),brass,'PlateC')
# Thermal vent: a brass mouth low on the chest.
tube([(0,-.6,1.55,.1),(0,-.74,1.52,.09),(0,-.78,1.5,.11)],brass,'Vent',10)
ball((0,-.79,1.5),(.07,.02,.07),fire,'Vent')
# Head: a small stone block with one furnace slit.
ball((0,-.42,2.38),(.2,.22,.16),stone,'Skull')
ball((0,-.6,2.42),(.12,.02,.025),fire,'Skull')
ball((0,-.4,2.52),(.14,.16,.05),iron,'Skull')
# Smoke stacks.
for s in (-1,1):
    tube([(s*.22,.22,2.0,.08),(s*.25,.32,2.4,.075),(s*.26,.36,2.6,.07)],rust,'Withers',10)
    ball((s*.26,.36,2.62),(.09,.09,.03),soot,'Withers')
for s,k in [(-1,'R'),(1,'L')]:
    # Pauldron plate, riveted.
    ball((s*.68,-.15,2.25),(.3,.3,.2),iron,'Plate'+k,s*15)
    for a in (-1,0,1):ball((s*.7+a*.12,-.38,2.25),(.025,.02,.025),brass,'Plate'+k)
    # Upper arm, elbow, and the hammer forearm.
    tube([(s*.58,-.17,1.98,.16),(s*.75,-.25,1.45,.14)],iron,'Shoulder'+k,10)
    tube([(s*.62,-.32,1.9,.03),(s*.76,-.36,1.4,.03)],brass,'Shoulder'+k,6)
    ball((s*.75,-.25,1.45),(.15,.15,.15),brass,'Fore'+k)
    tube([(s*.75,-.25,1.45,.16),(s*.78,-.35,1.1,.2),(s*.8,-.45,.75,.22)],stone,'Fore'+k,12)
    for t in (.2,.55):tube([(s*.6,-.3+t*-.15,1.42-t*.6,.03),(s*.98,-.3+t*-.15,1.42-t*.6,.03)],iron,'Fore'+k,6)
    ball((s*.8,-.48,.5),(.26,.26,.28),iron,'Foot'+k)
    for a in (-1,0,1):tube([(s*.8+a*.1,-.66,.62,.05),(s*.8+a*.1,-.72,.42,.045)],soot,'Foot'+k,6)
    # Legs: short pillars with brass knees and iron feet.
    tube([(s*.3,.1,1.12,.18),(s*.35,.05,.6,.16)],iron,'Haunch'+k,10)
    ball((s*.35,.05,.6),(.14,.14,.14),brass,'Calf'+k)
    tube([(s*.35,.05,.6,.15),(s*.35,.15,.12,.15)],stone,'Calf'+k,10)
    ball((s*.35,-.02,.08),(.19,.3,.09),iron,'Heel'+k)
rig()
def stance(pitch=0,yaw=0,dip=0,arms=0,head=0):
    return {'Spine':(pitch*.4,0,yaw*.4),'Withers':(pitch*.6,0,yaw*.6),'Nape':(-pitch*.5+head,0,-yaw*.3),'Skull':(-pitch*.3,0,-yaw*.3),'move':(0,0,dip),
        'ShoulderL':(-arms,0,0),'ShoulderR':(-arms,0,0)}
idle=stance(4,0,-.02)
guard=stance(10,0,-.06,8)
action('Idle',80,idle,stance(5,3,-.03,2,-3),stance(3,-3,-.02,-2,3),idle)
action('Alert',30,idle,stance(12,0,-.06,10,-8),guard)
action('Guard',40,guard,stance(12,4,-.07,10),guard)
for label,side in [('TurnLeft',1),('TurnRight',-1)]:action(label,18,guard,stance(10,26*side,-.07,8),guard)
action('Start',12,idle,stance(14,0,-.08,12),guard)
action('Stop',14,guard,stance(2,0,-.03),idle)
# Dormant: slumped forward over its fists, furnace banked, head down.
sleep=stance(28,0,-.3,-6,26)
for k in 'LR':sleep['Haunch'+k]=(-30,0,0);sleep['Calf'+k]=(-40,0,0);sleep['Heel'+k]=(20,0,0)
action('Dormant',60,sleep,sleep)
half=stance(16,0,-.15,4,12)
action('Wake',40,sleep,(.35,half),(.6,stance(-8,0,.02,-10,-10)),guard)
def gait(quick):
    keys=[]
    A=26 if quick else 18
    for i in range(9):
        t=i/8
        u=stance((14 if quick else 9)+3*math.sin(4*math.pi*t),5*math.sin(2*math.pi*t),-.06+.04*abs(math.sin(2*math.pi*t)))
        for k,off in [('L',0),('R',.5)]:
            for limb,o in [('front',off+.5),('hind',off)]:
                ph=2*math.pi*(t+o)
                a=A*math.sin(ph);lift=max(0,-math.cos(ph))
                if limb=='front':u['Shoulder'+k]=(a-lift*12,0,0);u['Fore'+k]=(lift*20,0,0)
                else:u['Haunch'+k]=(a-lift*20,0,0);u['Calf'+k]=(lift*34,0,0);u['Heel'+k]=(-lift*16,0,0)
        keys.append(u)
    action('Run' if quick else 'Walk',22 if quick else 34,*keys)
gait(False);gait(True)
# Overhead: both fists raised high and brought down together.
up=stance(-14,0,.02,160,-10)
for k in 'LR':up['Fore'+k]=(-30,0,0)
down=stance(26,0,-.16,40,8)
for k in 'LR':down['Fore'+k]=(10,0,0)
action('Hammerfall',50,guard,(.48,up),(.6,down),(.8,stance(20,0,-.12,30)),guard)
# Sweep: the right arm swung wide across the front.
wind=stance(8,-40,-.08,8);wind['ShoulderR']=(-70,-60,30)
swing=stance(12,40,-.1,8);swing['ShoulderR']=(-80,50,-40);swing['ForeR']=(-10,0,0)
action('ArmSweep',40,guard,(.42,wind),(.58,swing),(.76,stance(10,20,-.08,8)),guard)
# Brace: arms crossed in front of the plate, planted low.
brace=stance(18,0,-.18,0,6)
brace['ShoulderL']=(-60,0,-40);brace['ShoulderR']=(-60,0,40);brace['ForeL']=(-60,0,0);brace['ForeR']=(-60,0,0)
for k in 'LR':brace['Haunch'+k]=(-18,0,0);brace['Calf'+k]=(-22,0,0)
action('Bulwark',36,guard,(.25,brace),(.8,brace),guard)
# Slam: one fist hammered into the ground.
lift=stance(-6,-10,-.02,0);lift['ShoulderL']=(-150,0,0);lift['ForeL']=(-20,0,0)
pound=stance(30,6,-.22,0);pound['ShoulderL']=(-20,0,0);pound['ForeL']=(10,0,0)
action('Slam',46,guard,(.45,lift),(.56,pound),(.78,stance(24,4,-.18)),guard)
# Vent: chest thrust out, arms flung back, the furnace breathing out.
vent=stance(-18,0,-.04,-50,-14)
for k in 'LR':vent['Fore'+k]=(20,0,0)
action('Vent',44,guard,(.4,stance(14,0,-.1,30,6)),(.55,vent),(.85,vent),guard)
# Advance: a committed march with both fists driving forward.
push1=stance(20,8,-.1,0);push1['ShoulderL']=(-80,0,0);push1['ShoulderR']=(-20,0,0)
push2=stance(20,-8,-.1,0);push2['ShoulderR']=(-80,0,0);push2['ShoulderL']=(-20,0,0)
for p,k in [(push1,'L'),(push2,'R')]:p['Haunch'+k]=(-24,0,0);p['Calf'+k]=(20,0,0)
action('Advance',54,guard,(.3,stance(16,0,-.1,20)),(.45,push1),(.6,push2),(.75,push1),(.88,stance(14,0,-.08)),guard)
hurt=stance(-10,14,-.04,-6,-8);daze=stance(22,-10,-.16,-12,14)
action('Flinch',12,guard,hurt,guard)
action('HeavyHit',18,guard,hurt,daze,guard)
action('Parried',14,down,hurt,daze)
action('Stunned',30,daze,stance(26,-4,-.2,-14,18),daze)
action('Recover',18,daze,stance(8,0,-.06),guard)
fall={'Croup':(-70,0,0),'move':(0,.3,-.8),'Withers':(-10,0,10),'Nape':(-20,0,0),'ShoulderL':(-90,0,20),'ShoulderR':(-90,0,-20),'HaunchL':(-60,0,0),'HaunchR':(-50,0,0)}
action('Death',40,guard,hurt,{'Croup':(-30,0,0),'move':(0,.1,-.4)},fall,fall)
action('Dead',2,fall,fall)
finish()
