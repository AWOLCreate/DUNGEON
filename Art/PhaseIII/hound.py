import sys,os
sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from forge import *
fur=mat('Graphite','3f385a')
mist=mat('Mist','897bbe')
fire=mat('Rift','b550fa')
bone('Croup',(0,.32,.54),(0,.09,.55))
bone('Spine',(0,.09,.55),(0,-.112,.60),'Croup')
bone('Withers',(0,-.112,.60),(0,-.32,.63),'Spine')
bone('Nape',(0,-.32,.63),(0,-.47,.73),'Withers')
bone('Skull',(0,-.47,.73),(0,-.70,.63),'Nape')
bone('Muzzle',(0,-.832,.62),(0,-.882,.62),'Skull')
bone('Jaw',(0,-.55,.608),(0,-.834,.541),'Skull')
bone('Tail',(0,.386,.597),(0,.70,.691),'Croup')
bone('Plume',(0,.7,.691),(0,.894,.905),'Tail')
tube([(0,.49,.54,.075),(0,.39,.54,.179,.18),(0,.18,.56,.139,.148),(0,.065,.573,.128,.138),(0,-.115,.575,.17,.21),(0,-.268,.568,.222,.253),(0,-.395,.624,.167,.187),(0,-.5,.69,.15)],fur)
ball((0,-.567,.718),(.175,.198,.18),fur)
tube([(0,-.6,.703,.139),(0,-.719,.65,.121,.089),(0,-.856,.619,.093,.053)],fur)
tube([(0,.38,.598,.065),(0,.53,.65,.068),(0,.693,.671,.075),(0,.813,.752,.07),(0,.873,.845,.048),(0,.87,.99,.003)],fur)
for s,k in [(-1,'R'),(1,'L')]:
    x=.15*s
    tube([(x*.66,-.5,.781,.088),(x*1.03,-.456,.9,.062),(x*1.44,-.38,1.083,.002)],fur)
    a=(x,-.241,.598);t=(x*1.16,-.174,.32);f=(x*1.18,-.289,.105)
    bone('Shoulder'+k,a,t,'Withers');bone('Fore'+k,t,f,'Shoulder'+k);bone('Paw'+k,f,(x*1.18,-.425,.058),'Fore'+k)
    tube([(x*.75,-.267,.709,.09),(*a,.124),(x*1.12,-.213,.478,.101),(*t,.068),(x*1.2,-.23,.216,.068),(*f,.055),(x*1.18,-.32,.061,.07)],fur)
    ball((x*1.18,-.344,.063),(.103,.139,.069),fur)
    a=(x*.88,.32,.546);t=(x,.209,.345);f=(x,.427,.209);g=(x,.359,.077)
    bone('Haunch'+k,a,t,'Croup');bone('Calf'+k,t,f,'Haunch'+k);bone('Hock'+k,f,g,'Calf'+k);bone('Heel'+k,g,(x,.255,.051),'Hock'+k)
    tube([(x*.65,.343,.644,.071),(*a,.129),(x,.30,.444,.111),(*t,.078),(x,.301,.277,.073),(*f,.055),(*g,.046),(x,.329,.051,.05)],fur)
    ball((x,.308,.056),(.077,.099,.058),fur)
fuse(.014)
def zones(x,y,z):
    k='L' if x>0 else 'R'
    if y>.49:return ['Tail','Plume']+(['Croup'] if y<.59 else [])
    if y<-.44 and z>.4:return ['Nape','Skull'] if y>-.58 else ['Skull']
    if z<.5 or (abs(x)>.07 and z<.71):
        if y<0:return ['Shoulder'+k,'Fore'+k,'Paw'+k]+(['Withers','Nape','Spine'] if z>.33 else [])
        return ['Haunch'+k,'Calf'+k,'Hock'+k,'Heel'+k]+(['Croup','Spine'] if z>.34 else [])
    return ['Croup','Spine','Withers','Nape','Skull','Tail']
weigh(zones,.086)
ball((0,-.839,.634),(.09,.063,.053),coal,'Skull')
ball((0,-.71,.562),(.103,.145,.031),coal,'Jaw')
tube([(0,-.562,.55,.103,.058),(0,-.715,.527,.094,.036),(0,-.839,.529,.079,.022)],mist,'Jaw')
for s,k in [(-1,'R'),(1,'L')]:
    ball((s*.114,-.703,.743),(.073,.03,.044),coal,'Skull',-s*28)
    ball((s*.114,-.724,.741),(.058,.023,.019),eye,'Skull',-s*28)
    for i in range(3):
        u=-.807+i*.049
        tube([(s*.087,u,.596,.021),(s*.09,u-.014,.48+i*.037,.002)],ivory,'Skull',7)
        tube([(s*.177+(i-1)*.057,-.428,.074,.023),(s*.177+(i-1)*.057,-.502,.016,.004)],mist,'Paw'+k,7)
    for i in range(3):
        tube([(s*.14,-.26+.076*i,.65,.065),(s*.278,-.131+.083*i,.846-.06*i,.003)],mist,'Withers',6)
for i in range(7):
    t=i/6
    j='Withers' if i<3 else 'Spine' if i<5 else 'Croup'
    tube([(0,-.346+.105*i,.717-t*.113,.077),(0,-.298+.105*i,.866-t*.134,.052),(0,-.178+.105*i,1.036-t*.256,.003)],fire if i%2==1 else mist,j,6)
rig()
def stance(pitch=0,jaw=0,dip=0,yaw=0,tail=0):
    return {'Spine':(pitch*.3,0,yaw*.35),'Withers':(pitch*.7,0,yaw*.65),'Nape':(-pitch*.24,0,-yaw*.2),'Skull':(-pitch*.43,0,-yaw*.43),
        'Jaw':(jaw,0,0),'Tail':(pitch*.3,0,tail),'Plume':(-pitch*.3,0,tail*.5),'move':(0,0,dip),
        'ShoulderL':(-pitch,0,0),'ShoulderR':(-pitch,0,0)}
idle=stance()
guard=stance(7,12,-.012,0,9)
action('Idle',60,idle,stance(-3,6,.007,3,-16),idle)
action('Alert',30,guard,stance(-9,12,0,9,12),guard)
action('Guard',34,guard,stance(4,5,0,2,-19),guard)
for label,side in [('TurnLeft',1),('TurnRight',-1)]:action(label,14,guard,stance(6,12,-.016,28*side,-24*side),guard)
action('Start',9,idle,stance(13,10,-.054),guard)
action('Stop',12,guard,stance(-5,7,0,-4,18),idle)
for quick in (False,True):
    seq=[]
    for i,phase in enumerate([1,.64,0,-.64,-1,-.61,0,.61,1]):
        u=stance((3 if quick else 1)*phase,10,.032*(i%2),4*phase,phase*14)
        for k,sign in [('L',1),('R',-1)]:
            a=phase*sign*(39 if quick else 25)
            lift=([0,3,4,2,0,17,32,18][(i+(4 if sign<0 else 0))%8])
            u['Shoulder'+k]=(-a+lift*.4,0,0);u['Fore'+k]=(lift,0,0);u['Paw'+k]=(a-lift*.6,0,0)
            u['Haunch'+k]=(a-lift*.26,0,0);u['Calf'+k]=(lift*.5,0,0);u['Hock'+k]=(-a-lift,0,0)
        seq.append(u)
    action('Run' if quick else 'Walk',13 if quick else 24,*seq)
draw=stance(-8,31,-.049,6,-28)
snap=stance(9,0,.006,0,9)
snap['Skull']=(-14,0,0)
action('Bite',24,guard,(.36,draw),(.53,snap),(.72,stance(11,4,.009,-14)),guard)
leap=stance(-7,28,.144,0,4)
for k in ['L','R']:
    leap['Shoulder'+k]=(-41,0,0);leap['Haunch'+k]=(52,0,0);leap['Hock'+k]=(22,0,0)
action('Lunge',36,guard,(.29,stance(12,21,-.068)),(.48,leap),(.6,snap),(.72,stance(14,3,-.028)),guard)
wind=stance(-6,25,-.035,-22,-24);wind['ShoulderR']=(-79,-36,0)
paw=stance(2,12,.015,16,23);paw['ShoulderR']=(-70,-9,0);paw['ForeR']=(-13,0,0)
action('Swipe',29,guard,(.35,wind),(.52,paw),(.69,stance(8,6,-.01,23)),guard)
hurt=stance(-14,24,-.032,21,-21);daze=stance(11,26,-.045,-18,19)
action('Flinch',10,guard,hurt,guard)
action('HeavyHit',16,guard,hurt,daze,guard)
action('Parried',12,snap,hurt,daze)
action('Stunned',24,daze,stance(14,21,-.038,-9),daze)
action('Recover',16,daze,stance(-5,4,-.025),guard)
down={'Croup':(0,87,0),'move':(.09,0,-.285),'Nape':(11,0,-9),'Jaw':(13,0,0),'Tail':(0,0,-4),'ShoulderL':(-28,0,0),'HaunchL':(-35,0,0)}
action('Death',29,guard,hurt,{'Croup':(0,42,0),'move':(.06,0,-.155)},down,down)
action('Dead',2,down,down)
finish()
