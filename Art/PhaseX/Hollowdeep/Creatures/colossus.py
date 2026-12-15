# Phase X milestone 14 (sections 45-46): the Iron Colossus, "The Furnace That Never Died".
#   blender -b --factory-startup -P Art/PhaseX/Hollowdeep/Creatures/colossus.py -- Colossus
# Writes Colossus/Colossus.blend and .fbx beside this script. Nothing is written into Assets.
# An original mining construct, not an enlarged Sentinel: it stands upright on two piston legs with tracked feet,
# a riveted cage of a torso round a furnace that shows through the breast plate, a hooded operator's cab for a head
# with a single slit, two smoke stacks and a boiler on its back. Its left arm ends in a forging hammer, its right in
# an excavator's three-tined claw. Chains hang from its shoulders. About seven metres tall.
# Every part is rigid on its bone, as a machine's should be; only the waist is skinned.
import os,sys,math
here=os.path.dirname(os.path.abspath(__file__))
exec(compile(open(os.path.join(here,'../../../PhaseIII/forge.py')).read(),'forge','exec'))
folder=os.path.join(here,name);os.makedirs(folder,exist_ok=True)
iron=mat('Iron','4a4f55')
steel=mat('Steel','6b7079')
rust=mat('Rust','8a4a2a')
brass=mat('Fitting','b08a3c')
fire=mat('Furnace','ff6a1a')
soot=mat('Soot','1d1a18')
# ---- Skeleton: parents first ----
bone('Pelvis',(0,0,3.0),(0,0,3.4))
bone('Waist',(0,0,3.4),(0,0,3.8),'Pelvis')
bone('Chest',(0,0,3.8),(0,-.1,5.0),'Waist')
bone('Neck',(0,-.35,5.0),(0,-.55,5.35),'Chest')
bone('Head',(0,-.55,5.35),(0,-1.0,5.45),'Neck')
bone('Core',(0,-.6,4.25),(0,-.9,4.25),'Chest')
bone('PlateC',(0,-1.15,4.35),(0,-1.3,4.35),'Chest')
bone('PlateB',(0,.95,4.4),(0,1.15,4.4),'Chest')
for s,k in [(-1,'R'),(1,'L')]:
    bone('Stack'+k,(s*.65,.85,5.0),(s*.75,1.05,6.3),'Chest')
    bone('Shoulder'+k,(s*1.55,-.1,4.85),(s*1.95,-.25,3.6),'Chest')
    bone('Plate'+k,(s*1.6,-.1,5.25),(s*1.8,-.1,5.55),'Shoulder'+k)
    bone('Fore'+k,(s*1.95,-.25,3.6),(s*2.05,-.75,2.4),'Shoulder'+k)
    bone('Hand'+k,(s*2.05,-.75,2.4),(s*2.05,-.85,1.6),'Fore'+k)
    bone('Thigh'+k,(s*.85,0,3.0),(s*.95,-.25,1.65),'Pelvis')
    bone('Shin'+k,(s*.95,-.25,1.65),(s*.95,.1,.45),'Thigh'+k)
    bone('Foot'+k,(s*.95,.1,.45),(s*.95,-.55,.25),'Shin'+k)
bone('HammerTip',(2.05,-.9,1.15),(2.05,-.9,.95),'HandL')
bone('ClawTip',(-2.05,-1.25,1.2),(-2.05,-1.35,1.0),'HandR')
# ---- The skinned waist: a ribbed iron drum joining pelvis and chest ----
tube([(0,0,3.05,.75,.55),(0,0,3.35,.62,.48),(0,0,3.6,.66,.5),(0,-.05,3.9,.8,.6)],iron,'',14)
fuse(.05)
def zones(x,y,z):
    if z<3.3:return ['Pelvis','Waist']
    if z>3.75:return ['Chest','Waist']
    return ['Waist','Pelvis','Chest']
weigh(zones,.2)
# ---- Pelvis: a heavy cast girdle with brass hubs ----
ball((0,0,3.0),(1.05,.7,.38),steel,'Pelvis')
for s in (-1,1):ball((s*.85,0,3.0),(.3,.3,.3),brass,'Pelvis')
for x in (-.5,0,.5):ball((x,-.68,3.05),(.06,.04,.06),brass,'Pelvis')
# ---- Torso: the furnace cage ----
ball((0,-.05,4.45),(1.25,.95,.85),iron,'Chest')
for z in (3.9,4.45,5.0):tube([(-1.2,-.05,z,.07),(-.6,-.95,z,.07),(.6,-.95,z,.07),(1.2,-.05,z,.07)],soot,'Chest',6)
for x in (-.75,-.25,.25,.75):tube([(x,-.92,3.75,.06),(x,-.98,5.05,.06)],soot,'Chest',6)
# The furnace itself, glowing through the cage behind the breast plate.
ball((0,-.75,4.3),(.55,.25,.55),fire,'Core')
for x in (-.36,-.12,.12,.36):tube([(x,-1.0,3.85,.035),(x,-1.0,4.75,.035)],soot,'Core',5)
# The breast plate: the first armour to break, baring the furnace.
ball((0,-1.15,4.4),(.85,.12,.72),steel,'PlateC')
for x,z in [(-.6,4.0),(.6,4.0),(-.65,4.75),(.65,4.75),(0,5.0),(0,3.8)]:ball((x,-1.27,z),(.05,.03,.05),brass,'PlateC')
tube([(-.7,-1.25,4.4,.03),(.7,-1.25,4.4,.03)],rust,'PlateC',6)
# Back: the boiler plate and two smoke stacks.
ball((0,.95,4.45),(.8,.25,.65),rust,'PlateB')
for z in (4.1,4.75):tube([(-.75,1.15,z,.04),(.75,1.15,z,.04)],brass,'PlateB',6)
for s,k in [(-1,'R'),(1,'L')]:
    tube([(s*.65,.85,4.9,.2),(s*.7,.95,5.6,.18),(s*.75,1.05,6.3,.17)],rust,'Stack'+k,12)
    ball((s*.75,1.05,6.32),(.22,.22,.06),soot,'Stack'+k)
    ball((s*.75,1.05,6.36),(.12,.12,.03),fire,'Stack'+k)
# ---- Head: the hooded cab with one slit ----
ball((0,-.65,5.4),(.55,.5,.42),iron,'Head')
ball((0,-.75,5.72),(.62,.62,.12),steel,'Head')
ball((0,-1.12,5.42),(.34,.03,.05),fire,'Head')
tube([(-.55,-.9,5.3,.03),(0,-1.15,5.25,.03),(.55,-.9,5.3,.03)],brass,'Head',6)
ball((0,-.4,5.15),(.3,.3,.2),soot,'Neck')
for s,k in [(-1,'R'),(1,'L')]:
    # Pauldrons: two great riveted plates.
    ball((s*1.65,-.1,5.25),(.75,.7,.4),steel,'Plate'+k,s*18)
    for a in (-1,0,1):ball((s*1.7+a*.25,-.75,5.2),(.05,.03,.05),brass,'Plate'+k)
    # Hanging chains from the shoulders.
    for c in range(6):ball((s*2.15,.15,4.9-c*.32),(.06,.04,.16),iron,'Shoulder'+k,90*(c%2))
    # Upper arm: a box girder with a piston beside it.
    tube([(s*1.55,-.1,4.8,.34,.3),(s*1.95,-.25,3.6,.3,.28)],iron,'Shoulder'+k,8)
    tube([(s*1.4,-.45,4.6,.07),(s*1.85,-.55,3.75,.07)],brass,'Shoulder'+k,8)
    ball((s*1.95,-.25,3.6),(.32,.32,.32),brass,'Fore'+k)
    # Forearm: a heavy cylinder banded in iron.
    tube([(s*1.95,-.25,3.6,.32),(s*2.0,-.5,3.0,.38),(s*2.05,-.75,2.4,.36)],steel,'Fore'+k,12)
    for t in (.25,.7):tube([(s*1.7,-.3-t*.45,3.5-t*1.05,.05),(s*2.35,-.3-t*.45,3.5-t*1.05,.05)],soot,'Fore'+k,6)
    # Legs: piston thighs, cylinder shins, tracked feet.
    tube([(s*.85,0,3.0,.42),(s*.95,-.25,1.65,.36)],iron,'Thigh'+k,12)
    tube([(s*.6,-.35,2.85,.08),(s*.75,-.5,1.85,.08)],brass,'Thigh'+k,8)
    ball((s*.95,-.25,1.65),(.34,.34,.34),brass,'Shin'+k)
    tube([(s*.95,-.25,1.65,.34),(s*.95,-.05,1.0,.38),(s*.95,.1,.45,.4)],steel,'Shin'+k,12)
    ball((s*.95,-.2,.25),(.5,.9,.25),iron,'Foot'+k)
    for t in range(5):ball((s*.95,-.95+t*.4,.1),(.52,.08,.1),soot,'Foot'+k)
# Left hand: the forging hammer, a great anvil-faced head on a short haft.
tube([(2.05,-.75,2.4,.2),(2.05,-.85,1.6,.2)],soot,'HandL',10)
ball((2.05,-.85,1.25),(.75,.55,.45),iron,'HandL')
for z in (1.0,1.5):tube([(1.35,-.85,z,.05),(2.75,-.85,z,.05)],brass,'HandL',6)
ball((2.05,-.88,.85),(.55,.42,.08),steel,'HandL')
# Right hand: the excavator's claw, three tines curling forward.
ball((-2.05,-.85,1.85),(.5,.45,.4),iron,'HandR')
for a in (-1,0,1):
    tube([(-2.05+a*.3,-.95,1.6,.12),(-2.05+a*.33,-1.25,1.2,.1),(-2.05+a*.35,-1.5,1.05,.06),(-2.05+a*.35,-1.55,1.2,.03)],steel,'HandR',8)
rig()
# ---- Poses ----
def stance(pitch=0,yaw=0,dip=0,arms=0,head=0,knee=0):
    p={'Waist':(pitch*.4,0,yaw*.4),'Chest':(pitch*.6,0,yaw*.6),'Neck':(-pitch*.5+head,0,-yaw*.3),'Head':(-pitch*.3,0,-yaw*.2),'move':(0,0,dip),
        'ShoulderL':(-arms,0,0),'ShoulderR':(-arms,0,0)}
    for k in 'LR':p['Thigh'+k]=(-knee,0,0);p['Shin'+k]=(knee*1.6,0,0);p['Foot'+k]=(-knee*.6,0,0)
    return p
idle=stance(4,0,-.05,4,0,4)
guard=stance(10,0,-.15,14,-4,10)
action('Idle',90,idle,stance(5,3,-.08,6,-3,5),stance(3,-3,-.05,2,3,4),idle)
action('Alert',36,idle,stance(-6,0,.02,-6,-10,2),guard)
action('Guard',48,guard,stance(12,4,-.18,16,0,12),guard)
for label,side in [('TurnLeft',1),('TurnRight',-1)]:action(label,30,guard,stance(10,30*side,-.2,14,0,14),guard)
action('Start',18,idle,stance(14,0,-.2,18,0,14),guard)
action('Stop',20,guard,stance(2,0,-.08,4,0,6),idle)
# Dormant: knelt, slumped over its arms, furnace banked. Stir: the machinery inside still turning over.
sleep=stance(34,0,-1.2,-20,30,0)
for k in 'LR':sleep['Thigh'+k]=(-80,0,0);sleep['Shin'+k]=(110,0,0);sleep['Foot'+k]=(-30,0,0);sleep['Fore'+k]=(-30,0,0)
action('Dormant',60,sleep,sleep)
stir=dict(sleep);stir['Chest']=(sleep['Chest'][0]-3,2,0);stir['ShoulderL']=(18,0,4);stir['HandR']=(10,0,0);stir['Head']=(sleep['Head'][0]+6,6,0)
action('Stir',72,sleep,(.3,stir),(.55,sleep),(.8,dict(stir,ShoulderL=(22,0,-3))),sleep)
# Rise: the furnace lights, the limbs reposition one by one, and it stands into its stance.
kneel=stance(20,0,-.9,0,10,0)
for k in 'LR':kneel['Thigh'+k]=(-70,0,0);kneel['Shin'+k]=(80,0,0);kneel['Foot'+k]=(-10,0,0)
kneel['ThighR']=(-10,0,0);kneel['ShinR']=(100,0,0)
plant=dict(kneel);plant['ShoulderL']=(-40,0,10);plant['ForeL']=(-20,0,0)
rear=stance(-10,0,.05,-20,-16,0);rear['ShoulderL']=(-120,0,20);rear['ShoulderR']=(-120,0,-20)
action('Rise',150,sleep,(.2,stir),(.4,kneel),(.55,plant),(.72,stance(6,0,-.4,10,0,30)),(.86,rear),guard)
def gait(quick):
    keys=[]
    A=22 if quick else 16
    for i in range(9):
        t=i/8
        u=stance((12 if quick else 8)+2*math.sin(4*math.pi*t),4*math.sin(2*math.pi*t),-.15-.08*abs(math.sin(2*math.pi*t)),12,0,8)
        for k,off in [('L',0),('R',.5)]:
            ph=2*math.pi*(t+off)
            a=A*math.sin(ph);lift=max(0,-math.cos(ph))
            u['Thigh'+k]=(-8-a-lift*18,0,0);u['Shin'+k]=(12+lift*36,0,0);u['Foot'+k]=(-lift*14,0,0)
            u['Shoulder'+k]=(-12+a*.6,0,0)
        keys.append(u)
    action('Run' if quick else 'Walk',36 if quick else 54,*keys)
gait(False);gait(True)
# Foundry Hammer: the hammer arm raised high behind the head, weight shifted back, then driven into the floor.
raise_=stance(-16,-14,.05,0,-14,4);raise_['ShoulderL']=(-175,0,-10);raise_['ForeL']=(-40,0,0);raise_['ShoulderR']=(-30,0,0)
smash=stance(34,10,-.5,0,10,26);smash['ShoulderL']=(-55,0,0);smash['ForeL']=(-5,0,0);smash['ShoulderR']=(-10,0,0)
action('ColossusHammer',84,guard,(.35,raise_),(.5,dict(raise_,ChestL=None) if False else raise_),(.6,smash),(.86,stance(28,8,-.45,10,8,22)),guard)
# Iron Sweep: the claw drawn back across the body, then swung round through the front in a wide arc.
wind=stance(8,-48,-.25,10,0,14);wind['ShoulderR']=(-80,-70,40);wind['ForeR']=(-20,0,0)
swing=stance(14,52,-.3,10,0,16);swing['ShoulderR']=(-85,60,-50);swing['ForeR']=(-10,0,0)
action('ColossusSweep',66,guard,(.42,wind),(.6,swing),(.82,stance(12,30,-.25,10,0,14)),guard)
# Excavator's Advance: lowered over its claw like a dozer blade, grinding forward, ending in a heave.
low=stance(30,0,-.6,0,10,30);low['ShoulderR']=(-70,0,10);low['ForeR']=(10,0,0);low['ShoulderL']=(-30,0,0)
step1=dict(low);step1['ThighL']=(-50,0,0);step1['ShinL']=(60,0,0)
step2=dict(low);step2['ThighR']=(-50,0,0);step2['ShinR']=(60,0,0)
heave=stance(-6,0,-.1,0,-8,6);heave['ShoulderR']=(-130,0,10);heave['ForeR']=(-30,0,0)
action('ColossusAdvance',96,guard,(.18,low),(.33,step1),(.48,step2),(.63,step1),(.76,low),(.84,heave),(.94,stance(14,0,-.25,10,0,14)),guard)
# Faultline: both arms brought down together into the floor ahead, splitting it.
both=stance(-12,0,0,170,-16,6)
for k in 'LR':both['Fore'+k]=(-30,0,0)
cleave=stance(40,0,-.7,40,14,34)
for k in 'LR':cleave['Fore'+k]=(0,0,0)
action('ColossusFaultline',90,guard,(.4,both),(.56,cleave),(.84,cleave),guard)
# Crushing Assembly: left strike, delayed right strike, then the two brought together in the centre.
left=stance(18,24,-.3,10,0,16);left['ShoulderL']=(-110,0,30);left['ForeL']=(-10,0,0)
right=stance(18,-24,-.3,10,0,16);right['ShoulderR']=(-110,0,-30);right['ForeR']=(-10,0,0)
lift=stance(-14,0,.02,165,-12,4)
for k in 'LR':lift['Fore'+k]=(-35,0,0)
crush=stance(38,0,-.65,35,12,32)
action('ColossusAssembly',132,guard,(.16,stance(4,-20,-.15,10,0,10)),(.24,left),(.36,stance(4,20,-.15,10,0,10)),(.48,right),(.62,lift),(.72,crush),(.9,crush),guard)
# Armoured Configuration: arms folded over the breast plate, head lowered into the shoulders, planted.
shut=stance(22,0,-.45,0,22,22)
shut['ShoulderL']=(-70,0,-45);shut['ShoulderR']=(-70,0,45);shut['ForeL']=(-70,0,0);shut['ForeR']=(-70,0,0)
action('ColossusArmor',60,guard,(.25,shut),(.85,shut),guard)
hurt=stance(-12,14,-.1,-6,-10,6);daze=stance(24,-10,-.5,-10,16,22)
action('Flinch',16,guard,hurt,guard)
action('HeavyHit',26,guard,hurt,daze,guard)
action('Parried',20,smash,hurt,daze)
action('Stunned',48,daze,stance(28,-4,-.6,-14,20,26),daze)
action('Recover',30,daze,stance(8,0,-.15,6,0,8),guard)
# Death: the furnace gutters, it sags to its knees and topples forward onto its arms.
knees=stance(20,0,-1.1,-10,20,0)
for k in 'LR':knees['Thigh'+k]=(-75,0,0);knees['Shin'+k]=(100,0,0)
fall={'Pelvis':(-60,0,0),'move':(0,-1.2,-2.0),'Chest':(-20,0,8),'Neck':(-20,0,0),'ShoulderL':(-120,0,20),'ShoulderR':(-120,0,-20),'ThighL':(-90,0,0),'ThighR':(-80,0,0),'ShinL':(100,0,0),'ShinR':(90,0,0)}
action('Death',120,guard,(.12,hurt),(.3,stance(14,6,-.4,-14,14,24)),(.55,knees),(.82,fall),fall)
action('Dead',2,fall,fall)
# ---- Phase II: the Uncontained Furnace ----
# Its new stance: lower and wider, chest thrust open with the breast plate hinged away from the core, pauldrons
# flared, arms held out from the body like a furnace venting through its own frame.
def hot(pitch=16,yaw=0,dip=-.4,knee=20,tremble=0):
    p=stance(pitch,yaw,dip,-20,6,knee)
    p['ShoulderL']=(-30,0,-30+tremble);p['ShoulderR']=(-30,0,30-tremble);p['ForeL']=(-25,0,0);p['ForeR']=(-25,0,0)
    p['PlateC']=(-62,0,0);p['PlateL']=(0,-10,-28);p['PlateR']=(0,10,28);p['PlateB']=(30,0,0)
    return p
action('BreachIdle',40,hot(),hot(18,3,-.44,22,4),hot(15,-3,-.38,19,-3),hot())
def hotgait(quick):
    keys=[]
    A=26 if quick else 18
    for i in range(9):
        t=i/8
        u=hot(18+3*math.sin(4*math.pi*t),5*math.sin(2*math.pi*t),-.42-.1*abs(math.sin(2*math.pi*t)),20)
        for k,off in [('L',0),('R',.5)]:
            ph=2*math.pi*(t+off)
            a=A*math.sin(ph);lift=max(0,-math.cos(ph))
            u['Thigh'+k]=(-14-a-lift*22,0,0);u['Shin'+k]=(20+lift*40,0,0);u['Foot'+k]=(-lift*16,0,0)
        keys.append(u)
    action('BreachRun' if quick else 'BreachWalk',28 if quick else 40,*keys)
hotgait(False);hotgait(True)
# Furnace Breach: instability (shudders left and right), it sags low onto bent knees, the plates are forced open
# one by one as the core floods with heat, it rears back with arms thrown wide, then settles into the new stance.
shudderL=dict(guard,Chest=(14,6,8),ShoulderL=(-24,0,10));shudderR=dict(guard,Chest=(12,-6,-8),ShoulderR=(-24,0,-10))
sag=stance(30,0,-1.0,10,20,46);sag['ShoulderL']=(-20,0,-10);sag['ShoulderR']=(-20,0,10)
burstC=dict(sag,PlateC=(-75,0,0),Chest=(18,0,0))
burstS=dict(burstC,PlateL=(0,-20,-45),PlateR=(0,20,45),PlateB=(45,0,0))
roar=stance(-28,0,.1,-60,-24,0);roar['ShoulderL']=(-150,0,-40);roar['ShoulderR']=(-150,0,40)
roar.update(PlateC=(-80,0,0),PlateL=(0,-20,-40),PlateR=(0,20,40),PlateB=(40,0,0))
action('Breach',180,guard,(.08,shudderL),(.14,shudderR),(.2,shudderL),(.26,shudderR),(.38,sag),(.48,burstC),(.56,burstS),
    (.62,dict(burstS,Chest=(24,4,0))),(.76,roar),(.86,roar),hot())
H=hot()
# Molten Barrage: leans back and heaves its chest up three times, flinging gouts of slag from the open core.
heaveU=dict(H,Chest=(-26,0,0),Waist=(-10,0,0),Neck=(10,0,0))
heaveD=dict(H,Chest=(8,0,0))
action('ColossusBarrage',90,H,(.2,heaveD),(.32,heaveU),(.44,heaveD),(.56,heaveU),(.68,heaveD),(.8,heaveU),(.92,H),H)
# Furnace Eruption: draws its arms tight around the core, crouching, then throws them open as the wave goes out.
coil=hot(26,0,-.8,36);coil['ShoulderL']=(-60,0,40);coil['ShoulderR']=(-60,0,-40);coil['ForeL']=(-80,0,0);coil['ForeR']=(-80,0,0)
burst=hot(-18,0,0,4);burst['ShoulderL']=(-90,0,-70);burst['ShoulderR']=(-90,0,70);burst['ForeL']=(0,0,0);burst['ForeR']=(0,0,0)
action('ColossusEruption',96,H,(.45,coil),(.6,coil),(.66,burst),(.84,burst),H)
# Overheated Charge: a deep hunch, then a lurching run with the claw low, ending in a braced stop and a sag.
hunch=hot(34,0,-.7,34);hunch['ShoulderR']=(-80,0,20)
dashA=dict(hunch,ThighL=(-60,0,0),ShinL=(50,0,0),ThighR=(20,0,0));dashB=dict(hunch,ThighR=(-60,0,0),ShinR=(50,0,0),ThighL=(20,0,0))
stop=hot(-6,0,-.2,10);stop['ShoulderR']=(-120,0,0)
slump=hot(36,0,-.9,40);slump['ShoulderL']=(-5,0,-10);slump['ShoulderR']=(-5,0,10)
action('ColossusCharge',84,H,(.22,hunch),(.32,dashA),(.42,dashB),(.52,dashA),(.62,dashB),(.7,stop),(.78,slump),(.94,slump),H)
# Foundry Ruin: turns and swings the hammer sideways, high, into a pillar or the machinery on the wall.
ruinW=hot(4,40,-.3,16);ruinW['ShoulderL']=(-120,40,-60);ruinW['ForeL']=(-30,0,0)
ruinS=hot(14,-50,-.4,22);ruinS['ShoulderL']=(-100,-50,40);ruinS['ForeL']=(-5,0,0)
action('ColossusRuin',90,H,(.42,ruinW),(.58,ruinS),(.8,ruinS),H)
# Core Discharge: plants its feet wide, drags its arms back to bare the core, and aims its whole chest.
aim=hot(4,0,-.55,30);aim['ShoulderL']=(-10,0,-80);aim['ShoulderR']=(-10,0,80);aim['Neck']=(10,0,0)
recoil=dict(aim,Chest=(-16,0,0),move=(0,.3,-.5))
action('ColossusDischarge',108,H,(.3,aim),(.42,aim),(.48,recoil),(.82,recoil),(.9,H),H)
# Mechanical Overdrive: hammer, claw, hammer, claw, each faster, the frame recoiling, then it collapses exhausted.
oh1=hot(30,14,-.5,26);oh1['ShoulderL']=(-60,0,0)
oh2=hot(30,-14,-.5,26);oh2['ShoulderR']=(-60,0,0)
up1=hot(-14,-10,-.2,10);up1['ShoulderL']=(-170,0,0)
up2=hot(-14,10,-.2,10);up2['ShoulderR']=(-170,0,0)
spent=stance(40,0,-1.1,-30,30,52)
for k in 'LR':spent['Shoulder'+k]=(0,0,0);spent['Fore'+k]=(-10,0,0)
spent.update(PlateC=(-70,0,0))
action('ColossusOverdrive',168,H,(.1,up1),(.18,oh1),(.26,up2),(.33,oh2),(.39,up1),(.45,oh1),(.5,up2),(.55,oh2),(.62,spent),(.92,spent),H)
# The Last Furnace: it rises to full height with arms raised, the core blazing, and drives the floor three times,
# then a final kneeling slam with both fists.
crown=hot(-30,0,.15,0);crown['ShoulderL']=(-175,0,-20);crown['ShoulderR']=(-175,0,20)
drive=hot(30,0,-.7,32);drive['ShoulderL']=(-40,0,0);drive['ShoulderR']=(-40,0,0)
final=stance(44,0,-1.2,40,20,60)
for k in 'LR':final['Fore'+k]=(0,0,0)
final.update(PlateC=(-75,0,0))
action('ColossusLastFurnace',240,H,(.14,crown),(.24,crown),(.3,drive),(.38,crown),(.46,drive),(.54,crown),(.62,drive),(.72,crown),(.8,final),(.92,final),H)

finish()
