# Phase X milestone 13 (section 43): the Deepcrawler, an original segmented ceiling hunter.
#   blender -b --factory-startup -P Art/PhaseX/Hollowdeep/Creatures/deepcrawler.py -- Deepcrawler
# Writes Deepcrawler/Deepcrawler.blend and .fbx beside this script. Nothing is written into Assets.
# Silhouette: a long low body of seven segments, ten splayed legs, a wedge head with hooked mandibles and four
# teal eyes, and dark mineral plates grown over its back. The game hangs it from ceilings and walks it up walls by
# turning the whole body; the clips only move the legs, body wave and jaws.
import os,sys,math
here=os.path.dirname(os.path.abspath(__file__))
exec(compile(open(os.path.join(here,'../../../PhaseIII/forge.py')).read(),'forge','exec'))
folder=os.path.join(here,name);os.makedirs(folder,exist_ok=True)
chitin=mat('Chitin','3b3330')
belly=mat('Underside','8c7a63')
plate=mat('Mineral','262a33')
glint=mat('Amber','e0a040')
eyes=mat('Lamp','5ff2d8')
fang=mat('Fang','d9ccb0')
H=.42
chain=[('Withers',-.78,-1.12,'Spine'),('Spine',-.32,-.78,'Croup'),('Croup',.12,-.32,''),('Tail',.12,.56,'Croup'),('Tail2',.56,1.0,'Tail'),('Tail3',1.0,1.4,'Tail2')]
for k,a,t,p in sorted(chain,key=lambda c:['Croup','Spine','Withers','Tail','Tail2','Tail3'].index(c[0])):bone(k,(0,a,H),(0,t,H),p)
bone('Skull',(0,-1.12,H),(0,-1.42,H-.04),'Withers')
bone('MawTip',(0,-1.6,H-.08),(0,-1.7,H-.08),'Skull')
bone('TailTip',(0,1.4,H-.02),(0,1.6,H-.06),'Tail3')
for s,k in [(-1,'R'),(1,'L')]:bone('Jaw'+k,(s*.09,-1.38,H-.06),(s*.05,-1.6,H-.08),'Skull')
legs=[('Withers',-.95),('Spine',-.55),('Croup',-.1),('Tail',.35),('Tail2',.8)]
for n,(seg,y) in enumerate(legs):
    for s,k in [(-1,'R'),(1,'L')]:
        bone('Leg%d%s'%(n,k),(s*.2,y,H),(s*.58,y-.04,H+.28),seg)
        bone('Shin%d%s'%(n,k),(s*.58,y-.04,H+.28),(s*.84,y-.08,0),'Leg%d%s'%(n,k))
# The skinned body: one long tube, banded at each segment joint.
pts=[(0,-1.18,H,.14,.11),(0,-.95,H,.2,.15),(0,-.78,H,.17,.13),(0,-.55,H,.22,.16),(0,-.32,H,.19,.14),(0,-.1,H,.23,.17),(0,.12,H,.2,.15),(0,.35,H,.22,.16),(0,.56,H,.18,.13),(0,.8,H,.19,.14),(0,1.0,H,.15,.11),(0,1.2,H-.01,.14,.1),(0,1.42,H-.02,.08),(0,1.58,H-.05,.02)]
tube(pts,chitin,'',12)
fuse(.02)
def zones(x,y,z):
    out=[]
    for k,a,t,p in chain:
        lo,hi=min(a,t),max(a,t)
        if lo-.12<=y<=hi+.12:out.append(k)
    if y<-1.05:out=['Withers','Skull']
    if y>1.35:out=['Tail3','TailTip']
    return out or ['Croup']
weigh(zones,.1)
# Underside plates and back armour.
segs={'Withers':-.95,'Spine':-.55,'Croup':-.1,'Tail':.35,'Tail2':.8,'Tail3':1.2}
for k,y in segs.items():
    ball((0,y,H-.12),(.17,.15,.05),belly,k)
    ball((0,y,H+.13),(.21,.19,.07),plate,k)
    for s in (-1,1):tube([(s*.08,y-.04,H+.17,.05),(s*.12,y+.02,H+.3,.03),(s*.13,y+.06,H+.36,.004)],plate,k,6)
    ball((0,y-.08,H+.2),(.03,.03,.02),glint,k)
# Head: a wedge with four lamp eyes and hooked mandibles.
ball((0,-1.3,H),(.17,.22,.11),chitin,'Skull')
ball((0,-1.32,H+.09),(.15,.18,.04),plate,'Skull')
for s in (-1,1):
    for e in (0,1):ball((s*(.06+.05*e),-1.46+.06*e,H+.06),(.025,.025,.025),eyes,'Skull')
for s,k in [(-1,'R'),(1,'L')]:
    tube([(s*.09,-1.38,H-.06,.035),(s*.12,-1.52,H-.07,.025),(s*.06,-1.64,H-.09,.006)],fang,'Jaw'+k,6)
for n,(seg,y) in enumerate(legs):
    for s,k in [(-1,'R'),(1,'L')]:
        tube([(s*.2,y,H,.05),(s*.58,y-.04,H+.28,.04)],chitin,'Leg%d%s'%(n,k),7)
        ball((s*.58,y-.04,H+.28),(.045,.045,.045),plate,'Shin%d%s'%(n,k))
        tube([(s*.58,y-.04,H+.28,.035),(s*.74,y-.06,H*.4,.025),(s*.84,y-.08,0,.006)],chitin,'Shin%d%s'%(n,k),6)
rig()
def body(wave=0,yaw=0,pitch=0,jaw=0,dip=0,phase=0,lift=0,step=0,grip=0):
    u={'move':(0,0,dip)}
    for i,(k,a,t,p) in enumerate(chain):u[k]=(pitch*(1 if i<2 else 0),0,wave*math.sin(phase+i*1.1)+(yaw if i<2 else -yaw*.3))
    u['Skull']=(-pitch*.6,0,-yaw*.4);u['JawL']=(0,0,-jaw);u['JawR']=(0,0,jaw)
    for n in range(len(legs)):
        for s,k in [(-1,'R'),(1,'L')]:
            ph=phase+n*1.3+(0 if k=='L' else math.pi)
            sw=step*math.sin(ph);up=max(0,math.cos(ph))*lift
            u['Leg%d%s'%(n,k)]=(0,s*(up*25+grip),sw)
            u['Shin%d%s'%(n,k)]=(0,s*(-up*20-grip*1.4),0)
    return u
idle=body(wave=3)
guard=body(wave=5,pitch=-6,jaw=10,dip=.04)
action('Idle',60,idle,body(wave=4,phase=1.5,jaw=4),body(wave=3,phase=3,jaw=2),idle)
action('Alert',24,idle,body(pitch=-16,jaw=20,dip=.06),guard)
action('Guard',30,guard,body(wave=7,phase=2,pitch=-8,jaw=14,dip=.04),guard)
for label,side in [('TurnLeft',1),('TurnRight',-1)]:action(label,14,guard,body(wave=6,yaw=26*side,jaw=10,lift=1,step=14),guard)
action('Start',8,idle,body(pitch=-10,jaw=10,lift=1,step=14),guard)
action('Stop',10,guard,body(wave=4),idle)
def walk(label,frames,step,lift,wave):action(label,frames,*[body(wave=wave,phase=2*math.pi*i/8,step=step,lift=lift,jaw=6) for i in range(9)])
walk('Walk',24,20,1,8);walk('Run',14,28,1.3,12)
# Hang: legs drawn in tight to grip a ceiling; the game turns the body over.
hang=body(wave=2,grip=24,jaw=6)
action('Hang',60,hang,body(wave=3,phase=2,grip=26,jaw=10),hang)
action('Climb',16,*[body(wave=6,phase=2*math.pi*i/8,step=24,lift=1.2,grip=10) for i in range(9)])
# Drop: legs flung wide and jaws open as it falls.
fallp=body(pitch=-24,jaw=34,grip=-30)
action('Drop',20,hang,(.3,body(pitch=-30,jaw=30,grip=10)),fallp)
# Descend: the landing strike, head driven down into whatever is under it.
action('Descend',30,fallp,(.25,body(pitch=26,jaw=4,dip=-.1)),(.6,body(pitch=10,jaw=16,dip=-.06)),guard)
# Lash: coiled back, then the whole front half shot forward.
coil=body(wave=10,pitch=-14,jaw=30,dip=.02)
action('Lash',30,guard,(.35,coil),(.5,body(pitch=18,jaw=2,dip=-.08)),(.72,body(pitch=8,jaw=12)),guard)
# BodySweep: the tail end flung round in an arc.
sweep1=body(yaw=-30,wave=4);sweep1.update({'Tail':(0,0,-40),'Tail2':(0,0,-40),'Tail3':(0,0,-30)})
sweep2=body(yaw=30,wave=4);sweep2.update({'Tail':(0,0,50),'Tail2':(0,0,45),'Tail3':(0,0,35)})
action('BodySweep',32,guard,(.38,sweep1),(.55,sweep2),(.75,body(yaw=10)),guard)
# Flurry: three quick snaps.
snap=body(pitch=14,jaw=0,dip=-.04);open_=body(pitch=-8,jaw=30)
action('Flurry',42,guard,(.2,open_),(.32,snap),(.46,open_),(.58,snap),(.72,open_),(.84,snap),guard)
# Curl: rolled tight with the mineral back outward.
curl={'move':(0,0,-.05),'Withers':(-40,0,0),'Spine':(-35,0,0),'Skull':(-30,0,0),'Tail':(40,0,0),'Tail2':(45,0,0),'Tail3':(40,0,0)}
for n in range(len(legs)):
    for s,k in [(-1,'R'),(1,'L')]:curl['Leg%d%s'%(n,k)]=(0,s*30,0);curl['Shin%d%s'%(n,k)]=(0,-s*50,0)
action('Curl',40,guard,(.2,curl),(.85,curl),guard)
hurt=body(pitch=-14,yaw=16,jaw=30,wave=12);daze=body(pitch=10,yaw=-12,jaw=20,wave=6,dip=-.05)
action('Flinch',10,guard,hurt,guard)
action('HeavyHit',16,guard,hurt,daze,guard)
action('Parried',12,snap,hurt,daze)
action('Stunned',24,daze,body(pitch=14,jaw=24,wave=10,phase=2,dip=-.06),daze)
action('Recover',14,daze,body(wave=4),guard)
dead=body(wave=14,jaw=36,grip=-34);dead['Croup']=(0,-160,0);dead['move']=(0,0,.06)
action('Death',36,guard,hurt,{'Croup':(0,-80,0),'move':(0,0,.04)},dead,dead)
action('Dead',2,dead,dead)
finish()
