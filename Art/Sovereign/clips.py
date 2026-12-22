# Every movement of the Sovereign, in seconds. See pose.py for what each channel means.
from math import sin,cos,pi,sqrt,hypot
BASE=dict(hip=(.08,-.02,2.62),hipr=(5,-3,-9),waist=(10,5,-13),head=(13,2,2),G=(1.24,-.22,2.64),blade=((.72,.24,-.65),(.6,-.3,.7)),
 L=(-1.07,.70,2.80),two=0.0,footR=(.70,-.30,-20,0,0),footL=(-.62,.46,14,0,0),wind=0.0,crown=(0,0,0),
 elR=(.5,-.8,-.3),elL=(-.6,-.7,-.3),chin=0,seat=0.0,dig=0.0,wrist=(0,8,0),open=.42,loose=0.0,aim=None,rev=0.0,revL=0.0,lh=-.33)
def p(base=BASE,**k):
    d=dict(base);d.update(k);return d
CLIPS={}
def clip(name,keys,**k):CLIPS[name]=dict(keys=keys,**k)

# ---- Standing. The weight is on his sword leg, the point of the blade rests on the stone, the helm hangs a little. Two slow
# breaths, a shift of the hip between them, and once in a while the fingers find the grip again, one pair after the other.
REST=(3.10,.62)                                    # where the point stands (his right, forward)
def lay(G,at=REST,up=.025):
    """The blade from the hand to a point on the floor."""
    x,y,z=at[0]-G[0],at[1]-G[1],up-G[2];L=sqrt(x*x+y*y+z*z);h=hypot(x,y);return ((x/L,y/L,z/L),(-z*x/h/L,-z*y/h/L,h/L))
def rested(r,f,at=REST,long=3.376,up=.025):
    """How high the hand is when the point rests at that place."""
    return up+sqrt(max(.04,long*long-(at[0]-r)**2-(at[1]-f)**2))
def bump(u,a,b):return sin(pi*(u-a)/(b-a))**2 if a<u<b else 0
GR=(1.22,-.20);IDLE=p(G=GR+(rested(*GR),));IDLE['blade']=lay(IDLE['G'])
def idle(u):
    a=2*pi*u;br=sin(2*a);sl=sin(a-.6);sag=.5-.5*cos(2*a-.5)
    g=(GR[0]+.012*sl,GR[1]+.014*br);G=g+(rested(*g),)
    return p(hip=(.08+.028*sl,-.02,2.62+.010*br),hipr=(5,-3-1.3*sl,-9),waist=(10-2.6*br,5+1.2*sl,-13-.8*sl),head=(13+2.4*sin(2*a-1.1)-3.5*bump(u,.55,.80),2-1.2*sl,2),G=G,blade=lay(G),
     L=(-1.07-.012*br,.70+.02*sl,2.80+.030*sin(2*a-.4)),open=(.42+.16*bump(u,.12,.24)-.10*bump(u,.60,.76),.46+.18*bump(u,.16,.29)-.12*bump(u,.63,.79)),
     loose=(.13*bump(u,.34,.44)+.10*bump(u,.84,.92),.16*bump(u,.38,.49)+.10*bump(u,.86,.95)))
clip('Idle',idle,loop=8.0,wind=.10,cells=6)

# ---- Walks. Feet slide back at the speed the game moves him, so they stay planted.
def gait(T,speed,duty,width,lift,hipu,sway,base,twist=9,heelup=38,side=0):
    def foot(ph,sg,yaw):
        ph%=1;D=speed*T
        if ph<duty:
            f=(duty/2-ph)*D;h=-14*max(0,1-ph/.10) if ph<.1 else heelup*max(0,(ph-duty*.68)/(duty*.32))**1.5
            l=0
        else:
            q=(ph-duty)/(1-duty);w=q*q*(3-2*q);f=(-duty/2+duty*w)*D
            h=heelup*max(0,1-q*1.6)-14*max(0,q*2-1);l=lift*sin(pi*q)
        return (sg*width+(f*side),f*(1-abs(side)) if side else f,yaw,h,l)
    def fn(u):
        c=2*pi*u
        d=dict(base)
        R=foot(u,1,-16);Lf=foot(u+.5,-1,8)
        # Right heel lands at u=0.
        bob=-.055*cos(2*c-.5)
        b=base
        d.update(footR=R,footL=Lf,
         hip=(b['hip'][0]+sway*sin(c-.25),b['hip'][1],hipu+bob),
         hipr=(b['hipr'][0]+1.5*cos(2*c),2.6*sin(c-.25),b['hipr'][2]+twist*cos(c)),
         waist=(b['waist'][0]+2*cos(2*c-.8),-2*sin(c-.25),b['waist'][2]-twist*1.5*cos(c)),
         head=(b['head'][0],0,b['head'][2]),
         G=(b['G'][0]+.03*sin(c),b['G'][1]-.13*cos(c),b['G'][2]+.04*cos(2*c-1)),
         L=(b['L'][0],b['L'][1]+.40*cos(c),b['L'][2]+.10*abs(cos(c))))
        return d
    return fn
MARCH=2.6;STRIDE=4.3;SIDE=1.7
clip('March',gait(1.20,MARCH,.62,.52,.20,2.56,.10,p(waist=(11,0,-6),hipr=(4,0,-2),head=(11,0,2),G=(1.26,-.12,2.74),blade=((.74,.25,-.62),(.6,-.3,.7)),footR=(.7,0,0,0,0))),loop=1.20,travel=lambda t:(0,MARCH*t),wind=.1,cells=8)
