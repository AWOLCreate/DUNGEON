import os
here=os.path.dirname(os.path.abspath(__file__))
exec(compile(open(os.path.join(here,'../PhaseIII/forge.py')).read(),'forge','exec'))
plate=mat('Slate','60657b')
edge=mat('Chisel','d1c6ad')
azure=mat('Azure','248cef')
dark=mat('Basalt','383952')
bone('Root',(0,0,2),(0,0,2.41))
bone('Spine',(0,0,2.41),(0,0,3.56),'Root')
bone('Mask',(0,0,3.56),(0,0,4.24),'Spine')
bone('Mantle',(0,.44,3.46),(0,.78,1.36),'Spine')
def band(j,m,z,r,h=.12,depth=.73):
    tube([(0,0,z,r,r*depth),(0,0,z+h,r*.99,r*depth)],m,j,12)
tube([(0,0,1.77,.63,.43),(0,0,2.34,.52,.36),(0,0,2.95,.69,.49),(0,0,3.41,.9,.57),(0,0,3.62,.44,.37)],dark,'Spine')
for i in range(4):
    z=2.33+i*.238;w=.57+i*.077
    tube([(0,0,z,w,w*.73),(0,0,z+.24,w+.135,w*.79)],plate,'Spine')
    band('Spine',gold,z+.22,w+.14,.038,.71)
band('Spine',gold,3.46,.75,.13)
band('Root',gold,2.12,.68,.14)
tube([(0,.47,3.5,.91,.2),(0,.68,2.84,.83,.17),(0,.9,1.02,1.14,.22),(0,1.03,.38,1.3,.14)],rust,'Mantle',16)
tube([(0,0,3.58,.28,.32),(0,-.06,3.87,.41,.44),(0,0,4.28,.43,.45),(0,0,4.47,.21,.24)],coal,'Mask')
band('Mask',gold,4.16,.485,.13,1)
for i in range(10):
    a=pi*i/5;x=.42*sin(a);y=-.42*cos(a)
    tube([(x,y,4.22,.129),(1.32*x,1.32*y,4.58+.17*(i%2),.018)],gold,'Mask',5)
for s,k in [(-1,'R'),(1,'L')]:
    ball((.16*s,-.485,4.03),(.148,.05,.045),azure,'Mask',-s*19)
    tube([(.35*s,-.25,4.17,.15),(.34*s,-.32,3.89,.14),(.25*s,-.35,3.59,.012)],plate,'Mask',6)
    tube([(.34*s,-.51,3.55,.16),(.16*s,-.61,3.15,.102),(0,-.59,2.78,.016)],gold,'Spine',5)
    hip=(s*.37,0,2);knee=(s*.47,-.07,1.13);ankle=(s*.47,.01,.32)
    thigh='Thigh'+k;shin='Shin'+k;foot='Foot'+k
    bone(thigh,hip,knee,'Root');bone(shin,knee,ankle,thigh);bone(foot,ankle,(s*.47,-.43,.16),shin)
    tube([(*hip,.35),(*knee,.26)],coal,thigh)
    for i in range(3):
        tube([(s*.46,0,2.16-i*.22,.371),(s*.51,0,1.91-i*.22,.43)],plate,thigh,8)
    ball(knee,(.31,.34,.31),gold,shin,n=8)
    tube([(*ankle,.23),(s*.47,0,.91,.34),(*knee,.26)],plate,shin,8)
    tube([(s*.47,-.14,.02,.29,.56),(s*.47,-.14,.21,.31,.55),(*ankle,.26)],dark,foot,8)
    arm1='Arm'+k;fore='Fore'+k;hand='Hand'+k
    a=(s*.9,0,3.36);e=(s*1.15,.05,2.63);f=(s*1.19,-.29,2.01)
    bone(arm1,a,e,'Spine');bone(fore,e,f,arm1);bone(hand,f,(s*1.19,-.29,1.78),fore)
    tube([(*a,.29),(*e,.21)],coal,arm1)
    for i,m in enumerate([gold,dark,plate]):
        tube([(s*.97,0,3.08+i*.14,.54-i*.04),(s*.97,0,3.31+i*.16,.49-i*.066),(s*.91,0,3.47+i*.18,.23)],m,arm1,8)
    tube([(*e,.26),(s*1.17,-.08,2.44,.32),(*f,.19)],plate,fore,8)
    ball(f,(.23,.27,.27),dark,hand,n=9)
    tube([(s*1.19,-.24,2.09,.24),(s*1.19,-.19,2.19,.244)],gold,fore,8)
tube([(0,-.56,3.46,.016),(0,-.632,3.18,.174),(0,-.59,2.93,.013)],azure,'Spine',5)
tube([(-1.19,.43,2,.085),(-1.19,-.76,2,.083)],leather,'HandR')
tube([(-1.19,-.72,1.45,.028),(-1.19,-.72,2,.175),(-1.19,-.72,2.55,.028)],gold,'HandR',6)
tube([(-1.19,-.74,2,.09,.17),(-1.19,-1.08,2,.109,.275),(-1.19,-3.41,2,.072,.164),(-1.19,-3.94,2,.001)],edge,'HandR',4)
tube([(-1.19,-.74,2,.115),(-1.19,-3.61,2,.033)],azure,'HandR',5)
bone('Tip',(-1.19,-3.88,2),(-1.19,-3.94,2),'HandR')
rig()
def pose(lean=0,turn=0,swing=0,bend=0,spread=0,knee=0,low=0):
    return {'move':(0,0,-low),'Spine':(lean,0,turn),'Mask':(-lean*.57,0,-turn*.65),
     'ArmR':(swing,spread,0),'ForeR':(bend,0,0),'ArmL':(-14-swing*.37,-9,0),'ForeL':(-19,0,0),
     'ThighL':(-knee,0,0),'ThighR':(-knee,0,0),'ShinL':(knee,0,0),'ShinR':(knee,0,0),'Mantle':(-lean*.8+9,0,0)}
guard=pose(-5,-9,-9,-6,6)
sit=pose(6,0,8,-44,0,86,.79);sit['HandR']=(54,0,0);sit['ForeL']=(-52,0,0)
action('Idle',60,guard,pose(-3,-7,-13,-7,9),guard)
action('Throne',3,sit,sit)
action('Rise',72,sit,(.36,pose(-23,0,18,-36,8,72,.68)),(.81,pose(6,0,-21,-16,13)),guard)
def walk(s):
    p=pose(-7,9*s,-8+9*s,-10,5,0,.04)
    for k,a in [('L',s),('R',-s)]:
        p['Thigh'+k]=(-25*a,0,0);p['Shin'+k]=(13,0,0);p['Foot'+k]=(25*a-13,0,0)
    return p
action('March',34,walk(1),guard,walk(-1),guard,walk(1))
action('Turn',23,guard,pose(-6,28,4,-11,12),guard)
action('Sidestep',26,guard,walk(-1),guard)
a=pose(5,-69,-13,-8,27,22,.09);strike=pose(9,25,-8,13,5,26,.11);end=pose(9,83,0,5,17,21,.081)
action('Reap',49,guard,(.45,a),(.57,strike),(.69,end),guard)
action('Return',39,end,(.42,end),(.57,strike),(.72,a),guard)
up=pose(11,-8,-83,-19,6,11,.063)
action('Judgment',68,guard,(.39,up),(.51,up),(.59,pose(10,25,-7,10,-6,22,.12)),(.69,pose(16,26,1,6,-7,32,.19)),guard)
action('Edict',79,guard,(.42,pose(12,3,-62,-24,35)),(.57,pose(-32,0,17,11,9,48,.31)),guard)
# Phase VIII+ Phase I additions. Height of the leap and the advance are carried by gameplay, not the clip,
# because the export keeps the feet on the floor.
crouch=pose(18,0,-26,-14,12,64,.46)
raised=pose(4,0,-92,-22,8,30,.1)
slam=pose(36,0,24,8,10,70,.5)
action('Descent',75,guard,(.2,crouch),(.38,raised),(.6,raised),(.72,slam),(.86,slam),guard)
drag=pose(22,-34,26,12,32,36,.26)
rising=pose(8,62,-22,6,18,22,.1)
action('Advance',60,guard,(.3,drag),(.58,drag),(.68,rising),(.84,end),guard)
plunge=pose(42,0,36,16,6,66,.52)
action('Thronebreaker',70,guard,(.35,up),(.5,up),(.56,plunge),(.82,plunge),guard)
stance=pose(-8,-32,-42,-52,12,26,.16)
action('Reprisal',50,guard,(.3,stance),(.7,pose(-6,-28,-40,-50,12,27,.17)),stance)
action('Counter',36,stance,(.4,strike),(.7,end),guard)
high=pose(12,-52,-72,-20,20,16,.08);low=pose(14,42,10,10,5,30,.15);shift=pose(-5,-18,-30,-10,10,12,.05)
action('Crownfall',90,guard,(.22,high),(.31,low),(.44,low),(.58,shift),(.7,up),(.8,pose(16,26,1,6,-7,32,.19)),(.9,pose(16,26,1,6,-7,32,.19)),guard)
# Phase II: The Unbound Sovereign. Kneel and Awaken carry the transition; Unbound and Stride replace Idle and March.
def legs(p,front,back):
    p['ThighL']=(-front[0],0,0);p['ShinL']=(front[1],0,0);p['FootL']=(front[2],0,0)
    p['ThighR']=(-back[0],0,0);p['ShinR']=(back[1],0,0);p['FootR']=(back[2],0,0)
    return p
knelt=legs(pose(16,4,34,-6,8,0,1.02),(92,88,-6),(-8,112,-30));knelt['HandR']=(78,0,0);knelt['ArmL']=(-40,-18,0);knelt['ForeL']=(-60,0,0)
bowed=dict(knelt);bowed['Spine']=(28,4,0);bowed['Mask']=(-4,0,0)
action('Kneel',54,guard,(.3,pose(10,0,10,-20,10,40,.4)),(.62,knelt),bowed)
opened=legs(pose(-18,0,30,-6,22,0,1.0),(90,86,-4),(-6,110,-28));opened['HandR']=(78,0,0);opened['ArmL']=(-80,-70,0);opened['ForeL']=(-10,0,0)
unbound=pose(14,-24,24,-32,30,26,.2);unbound['HandR']=(28,0,0);unbound['ArmL']=(-58,-42,0);unbound['ForeL']=(-28,0,0)
action('Awaken',84,bowed,(.25,opened),(.5,opened),(.68,pose(-26,0,-40,-30,24,30,.3)),(.85,pose(-8,-10,0,-30,30,22,.16)),unbound)
breath=dict(unbound);breath['Spine']=(17,0,-22);breath['ArmL']=(-64,-48,0)
action('Unbound',48,unbound,breath,unbound)
def stride(s):
    p=dict(unbound);p['move']=(0,0,-.16)
    for k,a in [('L',s),('R',-s)]:
        p['Thigh'+k]=(-32*a-12,0,0);p['Shin'+k]=(24,0,0);p['Foot'+k]=(28*a-10,0,0)
    return p
action('Stride',26,stride(1),unbound,stride(-1),unbound,stride(1))
# Azure Judgment: three swings that release crescents. High flat, low sweep, rising diagonal.
wind=pose(6,-70,-30,-12,40,24,.12);wind['ArmL']=(-30,-60,0)
action('WaveHigh',46,unbound,(.42,wind),(.56,pose(10,70,-34,-6,40,24,.12)),(.72,pose(10,80,-30,-6,36,24,.12)),unbound)
lowind=pose(22,-62,24,4,30,56,.42);lowfin=pose(26,72,26,4,30,56,.42)
action('WaveLow',46,unbound,(.42,lowind),(.56,lowfin),(.74,lowfin),unbound)
action('WaveRise',46,unbound,(.42,pose(18,-40,40,6,22,40,.3)),(.56,pose(-6,52,-84,-10,20,20,.08)),(.74,pose(-8,58,-86,-8,18,20,.08)),unbound)
# Casting: sword raised and planted to call blades, waves or knights.
lifted=pose(-14,0,-96,-12,8,10,.04);lifted['ArmL']=(-150,-20,0);lifted['ForeL']=(0,0,0)
plant=legs(pose(24,0,40,2,6,0,.55),(60,60,0),(-6,62,-14));plant['HandR']=(80,0,0);plant['ArmL']=(-90,-80,0)
action('Summon',60,unbound,(.38,lifted),(.58,lifted),(.7,plant),(.88,plant),unbound)
hold=pose(-4,0,-58,-70,4,20,.12);hold['HandR']=(-30,0,0);hold['ArmL']=(-60,30,0);hold['ForeL']=(-80,0,0)
action('Channel',80,unbound,(.3,hold),(.62,hold),(.7,plant),(.9,plant),unbound)
# Falling Kingdom uses two different leaps so a chain of three does not look repeated.
action('FallA',60,unbound,(.22,crouch),(.42,pose(-4,30,-90,-24,10,26,.08)),(.62,slam),(.82,slam),unbound)
action('FallB',60,unbound,(.22,pose(16,-30,10,-10,30,60,.42)),(.42,pose(0,-60,-40,-20,40,20,.06)),(.62,pose(34,40,20,6,20,70,.5)),(.82,pose(34,40,20,6,20,70,.5)),unbound)
# Phantom Procession: a gliding thrust.
action('Procession',40,unbound,(.3,pose(2,-30,-20,-40,20,30,.2)),(.55,pose(26,10,-4,0,10,46,.3)),(.75,pose(26,14,0,0,10,46,.3)),unbound)
hurt=pose(12,22,8,-34,17)
down=pose(31,0,-27,-3,18,63,.52)
action('Hit',12,guard,hurt,guard)
action('Recoil',24,guard,hurt,guard)
action('Break',19,guard,hurt,down)
action('Broken',40,down,pose(26,3,-24,0,16,62,.52),down)
action('Recover',32,down,pose(-14,4,7,1,8,35,.16),guard)
dead={'Root':(88,0,0),'ArmR':(5,51,0),'ArmL':(9,-43,0),'HandR':(-91,0,0)}
action('Death',64,guard,down,(.73,dead),dead)
finish()
cam=b.data.cameras.new('Review');cam.type='ORTHO';cam.ortho_scale=7.3
o=b.data.objects.new('Review',cam);sc.collection.objects.link(o);sc.camera=o
o.location=(6,-12,6);o.rotation_euler=(V((0,0,2.3))-o.location).to_track_quat('-Z','Y').to_euler()
for label,t in [('Throne',1),('Idle',1),('Reap',27),('Judgment',32),('Broken',2),('Death',62)]:
    arm.animation_data.action=b.data.actions[label];sc.frame_set(t)
    sc.render.filepath=folder+'/'+label+'.png';b.ops.render.render(write_still=True)
