# Everything the Sovereign does beyond standing and marching. Channels are explained in pose.py.
from clips import *

def g(az,reach,u):a=az*pi/180;return (reach*sin(a),reach*cos(a),u)
# Blade direction: azimuth (0 ahead, + to his right), elevation (past 90 = over his head and behind), and the plane the
# edge travels in (0 level cut, 90 downward cut).
def b(az,el,plane=0):
    a,e,q=az*pi/180,el*pi/180,plane*pi/180
    d=(cos(e)*sin(a),cos(e)*cos(a),sin(e));h=(cos(a),-sin(a),0);u=(-sin(e)*sin(a),-sin(e)*cos(a),cos(e))
    return (d,tuple(h[i]*cos(q)+u[i]*sin(q) for i in range(3)))
def step(*moves):
    """moves: (from second, to second, forward metres[, right metres]). The game applies the same table."""
    def f(t):
        R=F=0
        for m in moves:
            w=min(1,max(0,(t-m[0])/(m[1]-m[0])));w=w*w*(3-2*w);F+=m[2]*w;R+=m[3]*w if len(m)>3 else 0
        return R,F
    f.moves=moves;return f
def sh(pose,f,r=0):
    d=dict(pose)
    for k in('footR','footL'):x=d[k];d[k]=(x[0]+r,x[1]+f)+tuple(x[2:])
    return d
def ft(r,f,yaw=0,heel=0,lift=0):return (r,f,yaw,heel,lift)
def strike(name,startup,active,recovery,keys,moves=(),**k):
    assert abs(keys[-1][0]-(startup+active+recovery))<.02,(name,keys[-1][0],startup+active+recovery)
    clip(name,keys,mark=(startup,active,recovery),**({'travel':step(*moves)} if moves else {}),**k)
io,lin,out,hit,inn,snap='io','lin','out','hit','in','snap'

clip('Stride',gait(.92,STRIDE,.50,.46,.32,2.34,.10,p(waist=(24,0,-6),hipr=(10,0,0),head=(-4,0,0),G=(1.40,-.35,2.10),blade=b(150,-24,40),L=(-1.15,.55,2.55),palm=(-40,0,20)),twist=13,heelup=50),loop=.92,travel=lambda t:(0,STRIDE*t),wind=.7,cells=8)
clip('Sidestep',gait(1.10,SIDE,.62,.62,.14,2.52,.05,p(waist=(9,0,-4),hipr=(3,0,0)),twist=0,heelup=16,side=.55),loop=1.10,travel=lambda t:(SIDE*t*.55,SIDE*t*.45),wind=.1,cells=8)
clip('Backstep',lambda u:gait(1.10,1.9,.62,.52,.16,2.52,.08,p(waist=(5,0,-6),hipr=(1,0,0)),twist=6,heelup=22)(1-u),loop=1.10,travel=lambda t:(0,-1.9*t),wind=.05,cells=8)
def turn(sg):
    def fn(u):
        c=2*pi*u;d=p(hip=(.06*sin(c),0,2.54-.03*cos(2*c)),hipr=(3,2*sin(c),-6+sg*8),waist=(7,0,-8+sg*8),head=(5,0,sg*14))
        a=max(0,sin(c));e=max(0,-sin(c))
        d['footR']=(.76,-.32,-20+sg*16*cos(c),8*a,.16*a);d['footL']=(-.64,.34,6-sg*16*cos(c),8*e,.16*e);return d
    return fn
clip('Turn',turn(1),loop=1.0,cells=6);clip('TurnR',turn(-1),loop=1.0,cells=6)

# ---- Throne and arrival. The point stands in the dais by his right foot; the hand waits on the grip.
SEAT=p(hip=(0,-.95,1.72),hipr=(-3,0,0),waist=(5,0,0),head=(16,0,-3),G=(1.52,.28,3.02),blade=b(6,-63,20),L=(-1.30,-.02,2.36),
 footR=ft(.62,.42,-10),footL=ft(-.60,.16,9),elR=(.8,-.3,-.4),elL=(-.8,-.4,-.3),palm=(-55,0,0),seat=1.0,dig=.1)
clip('Throne',lambda u:dict(SEAT,waist=(5+.5*sin(2*pi*u),0,0)),loop=5.0,seat=True,cells=3)
clip('Rise',[(0,SEAT,io),
 (.55,dict(SEAT,head=(4,0,0)),io),
 (.95,dict(SEAT,head=(2,0,0),G=(1.46,.24,2.98),waist=(9,0,-3)),io),
 (1.45,dict(SEAT,hip=(.05,-.72,1.80),hipr=(16,0,-4),waist=(26,2,-8),head=(-6,0,0),G=(1.40,.34,2.94),blade=b(5,-61,20),L=(-1.18,.02,2.38),footR=ft(.66,-.02,-14),seat=1.0),io),
 (2.15,dict(SEAT,hip=(.08,-.10,2.42),hipr=(10,1,-4),waist=(20,2,-8),head=(0,0,0),G=(1.38,.62,3.02),blade=b(6,-64,20),L=(-1.18,.30,2.55),footR=ft(.70,-.02,-16),seat=.0),io),
 (2.55,p(hip=(0,.02,2.66),hipr=(1,0,-4),waist=(2,0,-6),head=(8,0,2),dig=.1,G=(1.36,.66,3.12),blade=b(8,-67,20),L=(-1.18,.22,2.5),footR=ft(.70,-.02,-16),footL=ft(-.60,.16,9)),io),
 (2.80,p(hip=(.03,0,2.62),waist=(5,0,-14),G=(1.40,.50,3.35),blade=b(20,-62,20),footR=ft(.70,-.02,-16),footL=ft(-.60,.16,9)),out),
 (3.25,p(hip=(.05,.05,2.56),waist=(7,0,-20),G=(1.50,.05,2.70),blade=b(110,-46,20),footR=ft(.70,-.02,-16,10),footL=ft(-.62,1.02,8)),io),
 (3.70,sh(p(hip=(-.05,.02,2.52)),.60),io),(4.10,sh(IDLE,.60),io)],seat=True,travel=step((2.75,3.55,.60)),cells=11)

# ================= Phase I =================
# 01 Royal Decree. The right heel turns and the blade goes past his hip; the left foot never moves.
CUTR=p(hip=(.18,-.12,2.44),hipr=(5,4,-30),waist=(10,3,-38),head=(7,0,8),G=g(118,1.25,2.42),blade=b(178,-12),L=(-.62,1.05,2.95),footR=ft(.80,-.50,-52,6))
HOLD=p(hip=(-.12,.10,2.42),hipr=(8,-4,33),waist=(12,-2,46),head=(8,0,-4),G=g(-38,1.24,2.48),blade=b(-135,-7),L=(-1.25,-.25,2.55),footR=ft(.72,-.30,-8,22),footL=ft(-.62,-.13,12),elR=(.5,.2,.5))
RET0=dict(HOLD,hip=(-.16,.02,2.38),hipr=(8,-4,38),waist=(12,-3,52),G=g(-42,1.20,2.52),blade=b(-150,-5))
strike('Reap',.78,.24,.62,[(0,IDLE,io),(.32,dict(CUTR,G=g(112,1.25,2.36),blade=b(160,-16),waist=(8,2,-24),hipr=(4,3,-20),hip=(.12,-.08,2.50)),io),(.66,CUTR,io),
 (.78,dict(CUTR,hip=(.05,.02,2.44),hipr=(6,1,-8),waist=(12,0,-12),G=g(88,1.38,2.28),blade=b(118,-22)),inn),
 (.86,sh(p(hipr=(8,-1,12),waist=(16,0,14),head=(8,0,0),G=g(50,1.5,2.10),blade=b(52,-31),L=(-1.1,.3,2.7),hip=(0,.1,2.42),footR=ft(.78,-.6,-40,14),footL=ft(-.62,.0,10)),.42),lin),
 (.94,sh(dict(HOLD,hipr=(8,-2,24),waist=(16,0,30),G=g(10,1.55,2.02),blade=b(-18,-32)),.55),lin),
 (1.02,sh(dict(HOLD,hipr=(8,-3,30),waist=(15,0,41),G=g(-20,1.48,2.12),blade=b(-82,-24)),.55),lin),
 (1.16,sh(HOLD,.55),out),(1.44,sh(dict(HOLD,hip=(-.13,.09,2.40),G=g(-39,1.22,2.52),blade=b(-140,-6)),.55),io),
 (1.64,sh(RET0,.55),io)],moves=((.70,1.0,.55),),cells=12)
LOWR=p(hip=(.10,.10,2.34),hipr=(9,3,-22),waist=(18,3,-30),head=(4,0,8),G=g(82,1.42,2.02),blade=b(118,-30),L=(-1.05,.75,2.6),footR=ft(.76,-.42,-20),footL=ft(-.62,.30,8))
strike('Return',.16,.24,1.10,[(0,RET0,io),(.16,dict(RET0,hipr=(8,-2,26),waist=(14,-1,34),G=g(-26,1.42,2.42),blade=b(-98,-14)),inn),
 (.24,sh(dict(HOLD,hipr=(9,0,10),waist=(17,0,12),G=g(8,1.52,2.06),blade=b(-30,-31),L=(-1.2,.2,2.6),footR=ft(.76,-.42,-14,12),footL=ft(-.62,-.5,10)),.40),lin),
 (.32,sh(dict(LOWR,hipr=(9,1,-6),waist=(18,1,-10),G=g(42,1.52,2.00),blade=b(38,-31)),.42),lin),
 (.40,sh(dict(LOWR,hipr=(9,2,-16),waist=(18,2,-22),G=g(66,1.48,2.12),blade=b(92,-25)),.42),lin),
 (.58,sh(LOWR,.42),out),(1.0,sh(dict(LOWR,hip=(.10,.08,2.30),waist=(21,3,-28)),.42),io),(1.50,sh(IDLE,.42),io)],moves=((.12,.45,.42),),cells=11)
# The first cut is caught: the steel is thrown back and he lets it carry him into the return.
clip('Rewind',[(0,p(hipr=(6,0,14),waist=(10,0,18),G=g(24,1.45,2.45),blade=b(6,-16),hip=(0,.05,2.44),footL=ft(-.62,-.13,12),footR=ft(.72,-.30,-8,22)),io),
 (.12,p(hipr=(0,2,4),waist=(-4,0,6),head=(0,0,0),G=g(48,1.25,2.75),blade=b(40,8),hip=(.06,-.1,2.46),footL=ft(-.62,-.13,12),footR=ft(.72,-.30,-8,10)),out),
 (.42,p(hipr=(3,0,16),waist=(2,0,24),G=g(0,1.15,3.3),blade=b(-20,58,40),hip=(-.05,-.02,2.44),footL=ft(-.62,-.13,12),footR=ft(.72,-.30,-8,14)),io),
 (.72,RET0,io)],cells=7)

# 02 King's Advance: the point goes to the stone, he leans over it, runs, and rips it upward.
DRAG=p(hip=(.12,-.10,2.18),hipr=(16,2,-24),waist=(24,2,-22),head=(-14,0,16),G=g(118,1.30,1.78),blade=b(152,-31,60),L=(-.75,1.0,2.45),footR=ft(.74,-.78,-30,18),footL=ft(-.58,.62,6))
clip('AdvanceDrag',[(0,IDLE,io),(.40,dict(DRAG,hip=(.12,-.16,2.24)),io),(.80,dict(DRAG,hip=(.14,-.24,2.10)),io),(.95,DRAG,inn)],cells=7)
clip('AdvanceRun',gait(.56,9.0,.36,.42,.42,2.14,.06,dict(DRAG,hipr=(18,0,-8),waist=(28,0,-14),hip=(.05,.05,2.14)),twist=11,heelup=62),loop=.56,travel=lambda t:(0,9.0*t),wind=1.1,cells=8)
RIP=p(hip=(-.10,.18,2.46),hipr=(0,-2,26),waist=(-4,-4,34),head=(4,0,-6),G=g(-18,1.05,4.55),blade=b(-62,42,60),L=(-1.2,-.2,2.6),footR=ft(.60,.62,2),footL=ft(-.60,-.42,16,20),elR=(.6,.4,.2))
strike('AdvanceCut',.20,.24,1.25,[(0,dict(DRAG,footR=ft(.70,-.60,-20,24)),io),
 (.20,sh(dict(DRAG,hip=(.05,.10,2.12),hipr=(14,1,-8),waist=(24,1,-8),G=g(82,1.45,1.72),blade=b(96,-28,40),footR=ft(.62,.10,-8,0,.10),footL=ft(-.58,.0,8)),.30),inn),
 (.28,sh(dict(DRAG,hip=(0,.15,2.22),hipr=(10,0,8),waist=(18,0,10),G=g(30,1.60,1.98),blade=b(18,-28,40),footR=ft(.60,.62,2),footL=ft(-.58,-.35,10,10)),.75),lin),
 (.36,sh(dict(RIP,hip=(-.05,.18,2.36),hipr=(5,-1,18),waist=(8,-2,24),G=g(4,1.55,2.18),blade=b(-24,-26,45)),1.0),lin),
 (.44,sh(dict(RIP,hipr=(2,-2,24),waist=(0,-3,32),G=g(-12,1.30,3.6),blade=b(-52,18,55)),1.1),lin),
 (.62,sh(RIP,1.1),out),(1.10,sh(dict(RIP,hip=(-.06,.12,2.40),G=g(-10,1.1,4.35)),1.1),io),
 (1.40,sh(p(hipr=(4,0,6),waist=(8,0,4),G=g(30,1.30,3.1),blade=b(28,16,30),footR=ft(.70,.30,-14),footL=ft(-.60,-.20,10)),1.1),io),(1.69,sh(IDLE,1.1),io)],moves=((.0,.46,1.1),),cells=12)

# 03 Thronebreaker: both hands, point down, up over the crown and into the stone; then the long work of getting it out.
PLANT=p(dig=1.0,hip=(0,.05,2.02),hipr=(20,0,0),waist=(34,0,0),head=(-8,0,0),G=(.18,1.30,2.62),blade=b(0,-68,90),two=1.0,L=(-.4,1.2,2.8),footR=ft(.86,-.42,-20),footL=ft(-.78,.46,14),elR=(.9,-.1,-.2),elL=(-.9,-.1,-.2))
PRAY=p(hip=(0,-.10,2.62),hipr=(-6,0,0),waist=(-12,0,0),head=(10,0,0),G=(.22,.78,4.85),blade=b(0,-80,90),two=1.0,L=(-.3,.7,4.8),footR=ft(.86,-.42,-20,10),footL=ft(-.78,.46,14),elR=(1,.2,.2),elL=(-1,.2,.2))
strike('Thronebreaker',1.10,1.45,1.35,[(0,IDLE,io),(.38,p(hip=(0,-.05,2.50),waist=(4,0,-4),G=(.55,.85,3.3),blade=b(20,-70,90),two=.7,L=(-.2,.9,3.4),footR=ft(.86,-.42,-20),footL=ft(-.78,.46,14)),io),
 (.80,PRAY,io),(.98,dict(PRAY,hip=(0,-.10,2.64),hipr=(-7,0,0),waist=(-14,0,0),G=(.22,.74,4.95),blade=b(0,-82,90)),io),
 (1.10,PLANT,hit),(1.30,dict(PLANT,hip=(0,.05,1.96),waist=(37,0,0)),out),(2.55,dict(PLANT,hip=(0,.04,1.98)),io),
 (2.85,dict(PLANT,hip=(.05,-.25,2.10),waist=(26,0,8),G=(.20,1.20,2.68),blade=b(0,-66,90)),io),(3.10,dict(PLANT,hip=(-.05,-.05,2.02),waist=(33,0,-6)),io),
 (3.40,dict(PLANT,hip=(0,-.32,2.20),waist=(14,0,-4),G=(.30,.95,3.05),blade=b(4,-64,90)),io),(3.62,p(hip=(0,-.1,2.46),waist=(4,0,-10),G=(1.05,.62,3.0),blade=b(40,-50,50),footR=ft(.86,-.42,-20),footL=ft(-.78,.46,14)),out),(3.90,IDLE,io)],cells=13)

# 04 Royal Reprisal: square, blade across the breastplate, the left palm laid flat against it.
WARD=p(hip=(0,-.02,2.46),hipr=(0,0,0),waist=(4,0,0),head=(6,0,0),G=(1.12,1.02,3.25),blade=b(-86,10,90),L=(-1.05,1.12,3.42),footR=ft(.86,-.12,-22),footL=ft(-.86,.12,22),elR=(.6,-.3,-.8),elL=(-.6,-.3,-.8),palm=(-90,0,0))
clip('Reprisal',[(0,IDLE,io),(.35,WARD,out),(.75,dict(WARD,hip=(0,-.04,2.43)),io),(1.20,WARD,io),(1.70,IDLE,io)],cells=7)
CK=p(hip=(.14,-.18,2.38),hipr=(2,3,-30),waist=(2,3,-38),head=(8,0,8),G=g(98,1.05,4.40),blade=b(156,36,50),L=(-.5,1.1,3.1),footR=ft(.86,-.40,-40),footL=ft(-.70,.22,12))
CE=p(hip=(-.10,.12,2.20),hipr=(13,-2,28),waist=(26,-2,34),G=g(-26,1.30,1.95),blade=b(-92,-24,45),footR=ft(.80,-.55,-12,24),footL=ft(-.70,-.13,12))
strike('Counter',.85,.22,1.05,[(0,WARD,io),(.10,dict(WARD,hip=(0,-.16,2.40),waist=(-3,0,0),G=(1.05,.86,3.25),L=(-.95,.92,3.42)),out),(.28,dict(WARD,hip=(0,.05,2.42),waist=(10,0,4)),io),
 (.62,dict(CK,hipr=(2,3,-28),waist=(2,3,-34),G=g(96,1.05,4.35),blade=b(150,34,50)),io),(.76,CK,io),
 (.85,p(hip=(.05,0,2.40),hipr=(6,1,-6),waist=(12,0,-10),G=g(66,1.42,3.65),blade=b(82,20,45),L=(-.9,.6,2.9),footR=ft(.86,-.40,-40,10),footL=ft(-.70,.22,12)),inn),
 (.93,sh(dict(CE,hip=(0,.1,2.34),hipr=(10,0,12),waist=(22,0,12),G=g(30,1.62,2.75),blade=b(18,-14,45),L=(-1.1,.2,2.6),footR=ft(.80,-.5,-16,20)),.35),lin),
 (1.01,sh(dict(CE,hip=(-.05,.12,2.26),hipr=(12,-1,22),waist=(26,0,26),G=g(-2,1.52,2.10),blade=b(-42,-27,45)),.35),lin),
 (1.20,sh(CE,.35),out),(1.60,sh(dict(CE,hip=(-.10,.10,2.18),waist=(28,-2,32)),.35),io),(2.12,sh(IDLE,.35),io)],moves=((.76,1.0,.35),),cells=13)

# 05 Crownfall: cut, cut, hold, crash.
C1E=p(hip=(-.10,.12,2.24),hipr=(12,-2,26),waist=(24,-1,30),head=(2,0,-4),G=g(-24,1.32,2.05),blade=b(-88,-24,40),L=(-1.25,-.1,2.55),footR=ft(.72,.05,-8,16),footL=ft(-.70,-.35,14))
C2S=dict(C1E,hip=(-.14,.08,2.20),G=g(-32,1.25,2.05),blade=b(-108,-22,30))
strike('Crownfall1',.74,.22,.22,[(0,IDLE,io),(.36,p(hip=(.12,-.14,2.52),hipr=(-2,3,-22),waist=(-4,3,-26),head=(8,0,8),G=g(72,.92,4.70),blade=b(150,46,60),L=(-.6,1.0,2.9),footR=ft(.80,-.50,-40)),io),
 (.64,p(hip=(.15,-.18,2.48),hipr=(-3,4,-26),waist=(-6,4,-32),head=(9,0,8),G=g(76,.92,4.78),blade=b(160,46,60),L=(-.6,1.05,2.95),footR=ft(.80,-.50,-42)),io),
 (.74,p(hip=(.08,0,2.46),hipr=(4,1,-8),waist=(8,1,-10),G=g(56,1.35,4.0),blade=b(76,32,55),L=(-.9,.6,2.8),footR=ft(.80,-.50,-36,14)),inn),
 (.82,sh(dict(C1E,hip=(0,.1,2.38),hipr=(9,0,10),waist=(20,0,8),G=g(28,1.62,2.62),blade=b(22,-18,50),footR=ft(.74,-.1,-14,0,.12),footL=ft(-.70,-.05,14)),.45),lin),
 (.90,sh(dict(C1E,hip=(-.04,.12,2.30),hipr=(11,-1,20),waist=(24,0,22),G=g(2,1.52,2.04),blade=b(-34,-33,45)),.77),lin),
 (1.0,sh(C1E,.77),out),(1.18,sh(C2S,.77),io)],moves=((.66,.96,.77),),cells=11)
C2E=p(hip=(.12,.08,2.28),hipr=(9,3,-20),waist=(16,3,-28),head=(4,0,8),G=g(84,1.36,2.30),blade=b(118,-20,10),L=(-.9,.7,2.6),footR=ft(.86,-.30,-26),footL=ft(-.66,.36,8))
strike('Crownfall2',.48,.22,.20,[(0,C2S,io),(.20,sh(dict(C2S,hip=(-.24,.0,2.22),hipr=(9,-4,32),waist=(18,-3,44),G=g(-46,1.2,2.18),blade=b(-138,-14,10),footR=ft(.72,.05,-8,10),footL=ft(-1.02,-.20,18)),0,-.25),io),
 (.38,sh(dict(C2S,hip=(-.22,-.02,2.18),hipr=(9,-4,36),waist=(18,-3,48),G=g(-48,1.2,2.16),blade=b(-150,-12,10),footR=ft(.72,.05,-8,14),footL=ft(-.82,-.20,18)),0,-.45),io),
 (.48,sh(dict(C2S,hip=(-.10,.02,2.20),hipr=(9,-1,22),waist=(18,0,30),G=g(-22,1.42,2.14),blade=b(-92,-16,8),footR=ft(.72,.05,-8,14),footL=ft(-.82,-.20,18)),0,-.45),inn),
 (.56,sh(dict(C2E,hipr=(9,0,8),waist=(18,0,8),G=g(12,1.52,2.00),blade=b(-24,-28,8),footR=ft(.80,-.25,-14,8),footL=ft(-.82,-.4,14)),.2,-.45),lin),
 (.64,sh(dict(C2E,hipr=(9,1,-8),waist=(17,1,-12),G=g(48,1.50,2.02),blade=b(48,-29,8),footL=ft(-.82,-.4,14)),.2,-.45),lin),(.74,sh(dict(C2E,footL=ft(-.82,-.4,14)),.2,-.45),out),(.90,sh(C2E,.2,-.45),io)],moves=((.05,.38,0,-.45),(.44,.66,.20)),cells=10)
HIGH=p(hip=(0,-.16,2.52),hipr=(-8,0,0),waist=(-14,0,0),head=(12,0,0),G=(.20,.22,5.28),blade=b(0,128,90),two=1.0,L=(-.4,.2,5.0),footR=ft(.82,-.55,-22),footL=ft(-.66,.52,6,-10,.04),elR=(1,.3,.1),elL=(-1,.3,.1))
CRASH=p(dig=1.0,hip=(0,.28,1.98),hipr=(24,0,0),waist=(38,0,0),head=(-10,0,0),G=(.12,1.72,1.72),blade=b(0,-30,90),two=1.0,L=(-.4,1.4,1.9),footR=ft(.80,-1.0,-24,34),footL=ft(-.66,.42,6),elR=(.9,-.1,-.3),elL=(-.9,-.1,-.3))
strike('Crownfall3',1.15,.16,1.70,[(0,C2E,io),(.40,dict(HIGH,hip=(0,-.05,2.46),hipr=(-2,0,-6),waist=(-4,0,-8),G=(.45,.55,4.75),blade=b(20,100,90),two=.7,footL=ft(-.66,.40,8)),io),(.72,HIGH,io),
 (1.05,dict(HIGH,hip=(0,-.22,2.46),hipr=(-10,0,0),waist=(-17,0,0),blade=b(0,138,90),footL=ft(-.66,.62,6,0,.14)),io),
 (1.15,sh(dict(HIGH,hip=(0,.0,2.44),hipr=(0,0,0),waist=(2,0,0),head=(4,0,0),G=(.18,.95,4.95),blade=b(0,88,90),footR=ft(.82,-.75,-22,14),footL=ft(-.66,.60,6,0,.10)),.25),inn),
 (1.22,sh(dict(CRASH,hip=(0,.2,2.26),hipr=(14,0,0),waist=(24,0,0),G=(.14,1.72,3.3),blade=b(0,26,90)),.62),lin),
 (1.29,sh(CRASH,.70),lin),(1.40,sh(dict(CRASH,hip=(0,.26,1.92),waist=(41,0,0)),.70),out),(2.30,sh(dict(CRASH,hip=(0,.24,1.95),waist=(38,0,0)),.70),io),
 (2.62,sh(dict(CRASH,hip=(0,0,2.20),waist=(20,0,-6),hipr=(12,0,-4),G=(.60,1.30,2.15),blade=b(16,-34,70),two=.3),.70),io),(3.01,sh(IDLE,.70),io)],moves=((1.0,1.27,.70),),cells=13)

# 06 Sovereign's Descent. Feet leave the floor after the crouch; the game carries him along the arc to the locked mark.
SQUAT=p(hip=(0,-.22,1.62),hipr=(26,0,-6),waist=(30,0,-10),head=(-22,0,6),G=g(104,1.28,1.72),blade=b(158,-22,60),L=(-1.05,.95,1.75),footR=ft(.74,-.36,-20),footL=ft(-.66,.36,8))
AIR=p(hip=(0,0,2.62),hipr=(-12,0,0),waist=(-20,0,0),head=(26,0,0),G=(.18,.15,5.35),blade=b(0,132,90),two=1.0,L=(-.4,.1,5.1),footR=ft(.52,-.75,-10,48,.75),footL=ft(-.46,-.10,4,30,1.10),elR=(1,.3,.1),elL=(-1,.3,.1))
BURIED=p(dig=1.0,hip=(0,.10,1.72),hipr=(26,0,0),waist=(36,0,0),head=(-12,0,0),G=(.10,1.62,1.95),blade=b(0,-44,90),two=1.0,L=(-.4,1.4,2.0),footR=ft(.78,-.85,-20,38),footL=ft(-.70,.55,8),elR=(.9,-.1,-.3),elL=(-.9,-.1,-.3))
def leap(name,crouch,air,rec,hang,tail,first=IDLE,cells=13):
    T=crouch+air
    k=[(0,first,io),(crouch*.72,SQUAT,io),(crouch*.92,dict(SQUAT,hip=(0,-.20,1.56)),io),
     (crouch+.06,p(hip=(0,.12,2.78),hipr=(12,0,-2),waist=(8,0,-4),head=(-6,0,0),G=(.75,.75,3.9),blade=b(60,40,70),two=.3,L=(-.8,.8,3.9),footR=ft(.60,-.30,-12,50,.10),footL=ft(-.54,.0,6,50,.10)),out),
     (crouch+air*.38,AIR,out),(crouch+air*hang,dict(AIR,hip=(0,-.05,2.60),hipr=(-15,0,0),waist=(-24,0,0),blade=b(0,142,90)),io),
     (T-.07,dict(AIR,hipr=(10,0,0),waist=(14,0,0),head=(0,0,0),G=(.14,1.35,4.4),blade=b(0,48,90),footR=ft(.70,-.70,-16,30,.30),footL=ft(-.66,.45,6,-8,.36)),inn),
     (T,BURIED,lin),(T+.12,dict(BURIED,hip=(0,.10,1.60),waist=(40,0,0)),out)]
    strike(name,T,.12,rec,k+tail,air=(crouch,T),cells=cells)
FREE=p(hip=(0,-.15,2.25),hipr=(10,0,-4),waist=(8,0,-8),G=(.70,.95,2.70),blade=b(20,-42,70),two=.2,footR=ft(.76,-.60,-22),footL=ft(-.66,.45,8))
leap('Descent',.60,.95,2.35,.72,[(3.05,BURIED,io),(3.30,dict(BURIED,hip=(0,-.20,1.85),waist=(26,0,4),G=(.12,1.52,2.05)),io),(3.55,dict(BURIED,hip=(0,-.05,1.80),waist=(30,0,-4)),io),(3.75,FREE,io),(4.02,IDLE,io)])

# ---- Reactions.
clip('Recoil',[(0,p(hipr=(4,0,8),waist=(8,0,8),G=g(24,1.45,2.6),blade=b(8,-8),hip=(0,.05,2.46)),io),(.14,p(hip=(.05,-.30,2.42),hipr=(-6,2,-14),waist=(-14,2,-16),head=(-4,0,0),G=g(80,1.15,3.7),blade=b(108,34,30),L=(-1.3,.2,3.0),footR=ft(.86,-.66,-30),footL=ft(-.62,.30,8,-14)),out),
 (.55,p(hip=(.05,-.25,2.40),hipr=(0,2,-12),waist=(0,2,-12),G=g(88,1.25,3.0),blade=b(125,4,20),footR=ft(.86,-.66,-30),footL=ft(-.62,.30,8)),io),(1.0,IDLE,io)],cells=6)
clip('Hit',[(0,IDLE,io),(.10,p(hip=(.03,-.10,2.56),waist=(-2,2,-14),head=(-6,0,-6),L=(-1.25,.20,2.6)),out),(.45,IDLE,io)],cells=4)
# Posture broken: the sword slips sideways, the free hand finds the floor, the chest comes down.
BROKEN=p(hip=(0,-.15,1.42),hipr=(24,4,6),waist=(40,6,10),head=(16,4,0),G=(1.45,.55,.85),blade=b(62,-10,0),L=(-.78,1.62,.42),footR=ft(.66,-1.15,-12,62),footL=ft(-.62,.40,10),elR=(.7,-.4,.4),elL=(-.8,-.2,.3),palm=(-75,0,0),crown=(4,3,0))
clip('Break',[(0,IDLE,io),(.16,p(hip=(.04,-.28,2.40),hipr=(-6,3,-10),waist=(-12,4,-8),head=(-10,0,0),G=g(78,1.3,2.9),blade=b(95,18,20),L=(-1.3,.4,3.0),footR=ft(.80,-.70,-26),footL=ft(-.62,.40,10)),out),
 (.50,dict(BROKEN,hip=(0,-.10,1.62),waist=(26,5,8),G=(1.45,.60,1.35),blade=b(50,-18,0),L=(-.85,1.35,1.1)),inn),(.62,dict(BROKEN,hip=(0,-.12,1.36),waist=(46,7,10),L=(-.78,1.62,.36)),lin),(.85,BROKEN,out)],cells=8)
clip('Broken',lambda u:dict(BROKEN,waist=(40+2.4*sin(2*pi*u),6,10),head=(16+3*sin(2*pi*u-.6),4,0)),loop=1.8,cells=3)
clip('Pierced',[(0,BROKEN,io),(.10,dict(BROKEN,hip=(0,-.32,1.46),waist=(24,4,6),head=(-14,0,0)),snap),(.55,dict(BROKEN,hip=(0,-.28,1.44),waist=(28,4,6),head=(-6,0,0)),io),(1.0,dict(BROKEN,waist=(44,7,10),head=(22,6,0)),io),(1.3,BROKEN,io)],cells=6)
clip('Recover',[(0,BROKEN,io),(.35,dict(BROKEN,hip=(0,-.05,1.70),waist=(28,2,2),G=(1.42,.62,1.55),blade=b(48,-24,20),L=(-.95,1.0,1.5)),io),(.95,IDLE,io)],cells=5)

# ================= The King's Awakening =================
KNEEL=p(dig=1.0,hip=(0,-.10,1.50),hipr=(10,0,0),waist=(20,0,0),head=(30,0,0),G=(.42,1.12,3.02),blade=b(4,-72,90),two=.85,L=(-.3,1.1,3.2),footR=ft(.62,-1.10,-10,62),footL=ft(-.62,.62,10),elR=(.9,-.3,-.4),elL=(-.9,-.3,-.4))
clip('Kneel',[(0,IDLE,io),(.35,p(hip=(.05,-.05,2.40),hipr=(8,4,-6),waist=(20,6,-10),head=(18,6,0),G=(1.38,.10,2.05),blade=b(80,-34,20),L=(-.9,.6,2.6)),io),
 (.85,dict(KNEEL,hip=(0,-.05,1.95),waist=(6,0,-4),G=(.55,.98,3.72),blade=b(6,-74,90),two=.6),io),(1.02,dict(KNEEL,hip=(0,-.06,1.42),waist=(26,0,0)),hit),(1.30,KNEEL,out)],cells=7)
HUNT=p(hip=(.02,-.05,2.24),hipr=(12,0,-14),waist=(26,0,-14),head=(-14,0,14),G=(1.44,-.28,2.02),blade=b(148,-22,50),L=(-1.05,1.02,2.85),palm=(-60,0,15),footR=ft(.86,-.62,-30),footL=ft(-.70,.56,8),wind=1.0)
clip('Awaken',[(0,KNEEL,io),(1.05,dict(KNEEL,hip=(0,-.12,1.47),waist=(24,0,0),head=(34,0,0)),io),
 (1.25,dict(KNEEL,hip=(0,-.22,1.60),hipr=(0,0,0),waist=(-14,0,0),head=(-24,0,0),two=.4,L=(-1.2,.6,2.9)),snap),
 (1.95,dict(KNEEL,hip=(0,-.20,1.62),hipr=(0,0,0),waist=(-10,0,0),head=(-16,0,0),two=0,L=(-1.5,.7,3.0),palm=(-70,0,10)),io),
 (2.15,dict(KNEEL,hip=(0,-.02,1.75),waist=(16,0,-4),head=(0,0,0),two=0,L=(-1.4,.7,2.7)),io),
 (2.38,p(hip=(.05,-.12,2.10),hipr=(4,0,-10),waist=(6,0,-22),head=(0,0,8),G=(1.45,.55,3.55),blade=b(50,-10,40),L=(-1.35,.85,3.0),palm=(-60,0,10),footR=ft(.80,-.80,-22,20),footL=ft(-.62,.62,10)),out),
 (2.80,dict(HUNT,hip=(.02,-.05,2.34),G=(1.50,.0,2.6),blade=b(120,-14,50)),io),(3.20,HUNT,io)],wind=lambda t:min(1,max(0,(t-1.2)*2)),cells=11)
clip('Unbound',lambda u:dict(HUNT,hip=(.02+.03*sin(2*pi*u),-.05,2.24+.025*sin(4*pi*u)),waist=(26+1.5*sin(2*pi*u),0,-14),L=(-1.05,1.02+.05*sin(2*pi*u),2.85+.06*sin(2*pi*u-.8)),G=(1.44,-.28,2.02+.04*sin(2*pi*u-.5))),loop=2.8,wind=1.0,cells=3)

# ================= Phase II =================
# 07 Falling Kingdom: two short cuts, then the long one.
for n in('FallA','FallB'):leap(n,.46,.62,.78,.66,[(1.50,dict(BURIED,hip=(0,.05,1.76)),io),(1.98,HUNT,io)],first=HUNT,cells=10)
leap('FallC',.62,1.35,2.75,.82,[(4.05,dict(BURIED,hip=(0,.04,1.58),waist=(38,0,0),head=(6,0,0)),io),(4.30,dict(BURIED,hip=(0,-.20,1.82),waist=(24,0,4)),io),(4.50,FREE,io),(4.84,HUNT,io)],first=HUNT)
# 08 Azure Judgment: a level draw, a scraping draw, a shoulder draw.
FR,FL=ft(.86,-.62,-22),ft(-.70,.56,10)
LV=p(hip=(-.12,-.1,2.40),hipr=(4,-3,34),waist=(6,-3,50),head=(7,0,8),G=g(-52,1.12,3.25),blade=b(-150,4),L=(-1.3,-.3,2.6),elR=(.4,.4,.6),footR=FR,footL=FL)
strike('WaveHigh',.95,.20,1.0,[(0,HUNT,io),(.45,LV,io),(.83,dict(LV,hip=(-.16,-.14,2.36),hipr=(4,-3,38),waist=(6,-3,56),G=g(-56,1.12,3.30),blade=b(-165,5)),io),
 (.95,p(hip=(-.02,.05,2.36),hipr=(8,0,14),waist=(12,0,18),G=g(-6,1.5,3.0),blade=b(-52,-2),footR=FR,footL=FL),inn),(1.04,p(hip=(.05,.12,2.34),hipr=(9,1,-4),waist=(13,1,-8),G=g(44,1.55,2.9),blade=b(40,-4),L=(-1.1,.5,2.7),footR=FR,footL=FL),lin),
 (1.13,p(hip=(.10,.12,2.34),hipr=(9,2,-16),waist=(12,2,-26),G=g(82,1.42,2.8),blade=b(108,-4),L=(-.9,.8,2.7),footR=FR,footL=FL),lin),(1.32,p(hip=(.12,.10,2.32),hipr=(9,2,-20),waist=(12,2,-32),G=g(94,1.35,2.7),blade=b(136,-6),L=(-.85,.85,2.7),footR=FR,footL=FL),out),(2.15,HUNT,io)],cells=11)
SCR=dict(DRAG,footR=FR,footL=FL,wind=1.0)
strike('WaveLow',.95,.20,1.0,[(0,HUNT,io),(.45,dict(SCR,hip=(.14,-.22,1.95)),io),(.83,dict(SCR,hip=(.16,-.28,1.88),G=g(122,1.32,1.62),blade=b(160,-28,20)),io),
 (.95,dict(SCR,hip=(.05,.05,1.90),hipr=(18,0,-6),waist=(30,0,-6),G=g(70,1.50,1.42),blade=b(78,-23,10)),inn),(1.04,dict(SCR,hip=(0,.15,1.92),hipr=(18,0,12),waist=(30,0,14),G=g(26,1.62,1.45),blade=b(4,-23,10),L=(-1.2,.2,2.2)),lin),
 (1.13,dict(SCR,hip=(-.05,.15,1.95),hipr=(16,0,24),waist=(28,0,30),G=g(-8,1.50,1.55),blade=b(-62,-22,15),L=(-1.3,-.1,2.3)),lin),(1.32,dict(SCR,hip=(-.10,.12,2.0),hipr=(14,0,28),waist=(26,0,38),G=g(-30,1.32,1.85),blade=b(-100,-14,20),L=(-1.3,-.2,2.4)),out),(2.15,HUNT,io)],cells=11)
strike('WaveRise',.95,.20,1.0,[(0,HUNT,io),(.45,dict(CK,hip=(.12,-.16,2.44),G=g(74,.92,4.62),blade=b(150,44,60),L=(-.7,1.1,3.2),footR=FR,footL=FL),io),
 (.83,dict(CK,hip=(.15,-.22,2.40),hipr=(-3,4,-28),waist=(-7,4,-36),G=g(80,.92,4.68),blade=b(164,46,60),L=(-.7,1.15,3.25),footR=FR,footL=FL),io),
 (.95,p(hip=(.06,0,2.40),hipr=(4,1,-6),waist=(10,1,-8),G=g(54,1.4,3.95),blade=b(66,28,50),footR=FR,footL=FL),inn),(1.04,p(hip=(0,.12,2.32),hipr=(10,0,10),waist=(22,0,10),G=g(24,1.64,2.95),blade=b(12,-6,48),footR=FR,footL=FL),lin),
 (1.13,p(hip=(-.05,.14,2.24),hipr=(12,-1,20),waist=(26,0,24),G=g(-2,1.52,2.22),blade=b(-42,-26,45),footR=FR,footL=FL),lin),(1.32,p(hip=(-.08,.14,2.20),hipr=(13,-2,26),waist=(26,-1,34),G=g(-24,1.32,2.02),blade=b(-90,-24,45),footR=FR,footL=FL),out),(2.15,HUNT,io)],cells=11)
# 09 Blades of the Fallen: the empty hand goes up, waits, and closes.
CALL=dict(HUNT,hip=(0,-.05,2.46),hipr=(0,0,4),waist=(-4,0,6),head=(0,0,0),L=(-.95,.62,5.15),palm=(150,0,0),elL=(-.9,.1,-.3))
strike('Summon',1.0,1.5,1.0,[(0,HUNT,io),(.55,CALL,io),(1.0,dict(CALL,hip=(0,-.08,2.48),waist=(-7,0,6)),io),(1.25,dict(CALL,waist=(-6,0,6),L=(-.98,.70,5.02)),io),(1.45,dict(CALL,hip=(0,.05,2.36),waist=(12,0,8),L=(-.95,1.10,3.75),palm=(-20,0,0)),hit),(2.50,dict(CALL,hip=(0,.04,2.34),waist=(13,0,8),L=(-.95,1.08,3.65),palm=(-20,0,0)),io),(3.50,HUNT,io)],cells=9)
# 12 Echoes of Kista: the blade upright in salute, then the left hand sends them.
SAL=p(hip=(0,-.02,2.56),hipr=(0,0,0),waist=(-2,0,0),head=(8,0,0),G=(.42,.92,3.25),blade=b(0,88,0),L=(-1.1,.45,2.6),footR=ft(.60,-.16,-16),footL=ft(-.60,.16,12),wind=1.0)
SEND=dict(SAL,hipr=(2,0,-10),waist=(4,0,-12),L=(-.62,1.72,3.65),palm=(-90,0,0))
strike('Salute',1.0,3.1,.95,[(0,HUNT,io),(.55,SAL,io),(1.0,SAL,io),(1.30,SEND,out),(4.10,dict(SEND,waist=(5,0,-12),L=(-.62,1.70,3.60)),io),(5.05,HUNT,io)],cells=8)
# 10 Phantom Procession: slash, nothing, thrust.
P2S=p(hip=(-.12,.10,2.20),hipr=(10,-2,28),waist=(18,-2,40),G=g(-36,1.28,2.40),blade=b(-128,-8),footR=ft(.72,.32,-6),footL=ft(-.62,-.70,12,26))
LOW=dict(CUTR,hip=(.12,.0,2.16),hipr=(12,2,-26),waist=(22,2,-30),head=(-10,0,14),G=g(112,1.3,2.15),blade=b(166,-14),L=(-.7,1.05,2.7),footR=ft(.86,-.62,-30),footL=ft(-.62,.62,8))
strike('Procession1',.78,.16,.40,[(0,HUNT,io),(.40,LOW,io),
 (.60,sh(dict(LOW,hip=(.10,.05,2.14),hipr=(12,1,-22),waist=(22,1,-26),G=g(108,1.32,2.12),blade=b(158,-15),footR=ft(.80,-.8,-30,30)),1.3),io),
 (.72,sh(p(hip=(.02,.15,2.16),hipr=(12,0,-4),waist=(22,0,-8),head=(-8,0,6),G=g(82,1.42,2.12),blade=b(104,-19),footR=ft(.74,.0,-10,10,.12),footL=ft(-.62,-.2,8)),2.2),lin),
 (.80,sh(p(hip=(0,.18,2.18),hipr=(12,0,10),waist=(22,0,12),G=g(42,1.60,2.16),blade=b(34,-22),footR=ft(.72,.42,-6),footL=ft(-.62,-.6,12,20)),2.6),lin),(.88,sh(p(hip=(-.04,.18,2.18),hipr=(12,-1,20),waist=(22,0,26),G=g(6,1.58,2.18),blade=b(-34,-21),footR=ft(.72,.36,-6),footL=ft(-.62,-.66,12,24)),2.66),lin),
 (.96,sh(p(hip=(-.08,.16,2.18),hipr=(12,-2,26),waist=(20,-1,36),G=g(-20,1.46,2.22),blade=b(-92,-15),footR=ft(.72,.32,-6),footL=ft(-.62,-.70,12,26)),2.7),lin),(1.34,sh(P2S,2.7),out)],moves=((.42,.86,2.7),),cells=11)
P3S=p(hip=(.14,-.14,2.10),hipr=(12,2,-34),waist=(20,2,-40),head=(-8,0,22),G=(1.32,-.55,2.75),blade=b(-8,-9,0),L=(-.35,1.35,2.75),palm=(-70,0,0),footR=ft(.84,-.72,-46),footL=ft(-.62,.66,4),elR=(.7,-.6,.2))
strike('Procession2',.30,.0,.42,[(0,P2S,io),(.18,sh(dict(P2S,hip=(-.05,.12,2.16),hipr=(12,0,14),waist=(20,0,16),G=g(6,1.35,2.6),blade=b(-60,2),footR=ft(.72,-.3,-6,16),footL=ft(-.62,.2,8,0,.16)),.7),io),
 (.38,sh(dict(P2S,hip=(.0,.12,2.14),hipr=(12,0,2),waist=(18,0,0),G=g(48,1.35,2.6),blade=b(6,0),footR=ft(.76,-.9,-14,30),footL=ft(-.62,.62,6)),1.3),io),(.72,sh(P3S,1.6),io)],moves=((.0,.50,1.6),),cells=7)
THR=p(hip=(-.04,.42,2.02),hipr=(16,0,26),waist=(26,0,30),head=(-6,0,-6),G=(.30,2.00,2.28),blade=b(-3,-24,0),L=(-1.1,-.35,2.5),footR=ft(.60,-.98,-6,40),footL=ft(-.62,.86,4))
strike('Procession3',.80,.16,1.40,[(0,P3S,io),(.40,dict(P3S,hip=(.16,-.26,2.04),waist=(20,2,-48),G=(1.28,-.78,2.80)),io),(.70,dict(P3S,hip=(.16,-.30,2.02),waist=(20,2,-50),G=(1.26,-.82,2.82),footL=ft(-.62,.70,4)),io),
 (.80,sh(dict(P3S,hip=(.05,.15,2.04),hipr=(14,0,-4),waist=(22,0,-6),G=(.80,.85,2.55),blade=b(-5,-19,0),footL=ft(-.62,.5,4,0,.14),footR=ft(.84,-1.2,-30,20)),.9),inn),(.88,sh(THR,1.9),lin),(1.0,sh(dict(THR,hip=(-.04,.46,1.98),G=(.28,2.06,2.22)),1.9),out),
 (1.90,sh(dict(THR,hip=(-.02,.36,2.02),G=(.32,1.95,2.2),blade=b(-3,-24,0)),1.9),io),(2.36,sh(HUNT,1.9),io)],moves=((.70,.92,1.9),),cells=12)
# 11 The Final Coronation: the sword raised like a crown, held still while the rings go out, and then nothing left.
CROWN=p(hip=(0,-.05,2.60),hipr=(-4,0,0),waist=(-8,0,0),head=(-10,0,0),G=(.16,.30,5.30),blade=b(0,90,0),two=1.0,L=(-.3,.3,5.1),footR=ft(.84,-.20,-22),footL=ft(-.84,.20,20),elR=(1,.3,.1),elL=(-1,.3,.1),wind=1.0)
SPENT=p(hip=(0,-.12,1.56),hipr=(12,0,0),waist=(26,0,0),head=(26,0,0),G=(1.10,.95,2.35),blade=b(26,-44,60),L=(-.95,.95,1.75),footR=ft(.70,-1.08,-14,60),footL=ft(-.70,.55,12),elL=(-.8,-.4,.1),palm=(-40,0,0))
strike('Channel',1.70,3.80,2.70,[(0,HUNT,io),(.70,dict(CROWN,hip=(0,0,2.44),waist=(6,0,0),head=(4,0,0),G=(.30,1.0,3.9),blade=b(4,80,0),two=.8),io),(1.45,CROWN,io),(1.70,dict(CROWN,hip=(0,-.05,2.66)),io),
 (1.85,dict(CROWN,hip=(0,0,2.48),waist=(-3,0,0)),out),(2.70,CROWN,io),(2.95,dict(CROWN,hip=(0,0,2.48),waist=(-3,0,0)),io),(4.55,dict(CROWN,hip=(0,-.05,2.66),waist=(-12,0,0)),io),(4.85,dict(CROWN,hip=(0,.05,2.42),waist=(2,0,0)),hit),
 (5.50,dict(CROWN,hip=(0,0,2.40),waist=(4,0,0),head=(6,0,0),G=(.24,.65,4.8),blade=b(4,76,0)),io),(6.0,SPENT,io),(7.45,dict(SPENT,hip=(0,-.12,1.53),waist=(29,0,0)),io),(8.20,HUNT,io)],cells=13)
# 13 Shattered Throne: he turns the blade in his hand and brings it down into the inlay.
DEEP=dict(PLANT,hip=(0,.10,1.74),footR=ft(.80,-.95,-18,40),G=(.16,1.32,2.42),wind=1.0)
strike('Shatter',1.20,3.0,2.0,[(0,HUNT,io),(.45,p(hip=(0,-.05,2.46),hipr=(0,0,-10),waist=(0,0,-20),head=(4,0,4),G=(.95,.95,3.6),blade=b(150,-30,60),L=(-1.0,.9,2.9),footR=ft(.86,-.42,-24),footL=ft(-.78,.46,14),wind=1.0),io),
 (1.05,dict(PRAY,hip=(0,-.12,2.60),waist=(-14,0,0),G=(.24,.70,4.95)),io),(1.20,DEEP,hit),(4.20,dict(DEEP,hip=(0,.08,1.78),head=(10,0,0)),io),
 (5.0,dict(DEEP,hip=(0,-.10,1.84),waist=(28,0,0),head=(16,0,0),G=(.16,1.24,2.44)),io),(5.45,dict(PLANT,hip=(0,-.30,2.12),waist=(14,0,-4),G=(.30,.95,2.95),blade=b(4,-62,90)),io),(6.20,HUNT,io)],cells=11)

# ================= The end =================
FOLD=p(hip=(0,-.42,1.02),hipr=(16,2,4),waist=(44,5,6),head=(52,8,0),G=(1.50,.62,.42),blade=b(58,-2,0),L=(-.92,1.12,.42),footR=ft(.60,-1.35,-8,75),footL=ft(-.56,-1.20,8,75),elR=(.7,-.4,.4),elL=(-.8,-.2,.3),palm=(-80,0,0),crown=(16,14,6))
clip('Death',[(0,BROKEN,io),(.55,p(hip=(0,-.30,1.68),hipr=(2,2,-2),waist=(4,3,-4),head=(-16,0,0),G=(1.45,.60,1.70),blade=b(50,-26,20),L=(-.45,.95,2.75),palm=(-90,0,0),footR=ft(.72,-.80,-20,20),footL=ft(-.62,.40,10)),out),
 (1.25,p(hip=(.05,-.28,1.62),hipr=(4,3,-4),waist=(8,4,-6),head=(6,0,0),G=(1.48,.58,1.60),blade=b(48,-28,20),L=(-.35,.95,2.80),palm=(-90,0,0),footR=ft(.70,-1.0,-14,40),footL=ft(-.62,.40,10),crown=(2,3,0)),io),
 (1.80,p(hip=(0,-.40,1.28),hipr=(8,2,0),waist=(14,3,0),head=(20,4,0),G=(1.52,.60,1.10),blade=b(54,-15,0),L=(-.75,.85,1.85),palm=(-60,0,0),footR=ft(.62,-1.30,-8,70),footL=ft(-.58,-.70,8,55),crown=(5,6,2)),inn),
 (2.20,dict(FOLD,hip=(0,-.42,1.06),waist=(24,4,2),head=(30,6,0),G=(1.52,.62,.50),crown=(8,8,3)),io),(3.10,FOLD,io),(3.60,dict(FOLD,waist=(46,5,6),head=(56,8,0),crown=(18,16,6)),io),(4.0,dict(FOLD,waist=(45,5,6),head=(55,8,0),crown=(18,16,6)),io)],cells=9)

# ================= The royal guard (same bones, a lance where the greatsword was) =================
LANCE=p(hip=(0,-.05,2.30),hipr=(10,0,-24),waist=(16,0,-20),head=(-4,0,18),G=(.92,.42,2.42),blade=b(-3,-7,0),two=1.0,L=(.2,1.2,2.5),footR=ft(.80,-.72,-34),footL=ft(-.62,.66,6),wind=.5)
clip('LanceReady',[(0,dict(LANCE,hip=(0,0,2.56),hipr=(0,0,0),waist=(0,0,0),head=(4,0,0),G=(.95,.62,2.7),blade=b(0,86,0),two=0,footR=ft(.62,-.2,-16),footL=ft(-.60,.2,10)),io),(.55,dict(LANCE,hip=(0,-.05,2.44),blade=b(-2,30,0),two=.6),io),(.85,LANCE,out),(1.3,dict(LANCE,hip=(0,-.16,2.24)),io)],cells=6)
clip('LanceCharge',gait(.60,8.0,.38,.42,.40,2.22,.06,LANCE,twist=5,heelup=60),loop=.60,travel=lambda t:(0,8.0*t),wind=1.0,cells=6)
