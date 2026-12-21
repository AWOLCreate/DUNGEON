# Every movement of the Sovereign, in seconds. See pose.py for what each channel means.
from math import sin,cos,pi
BASE=dict(hip=(0,0,2.60),hipr=(3,0,-6),waist=(6,0,-8),head=(5,0,4),G=(1.42,-.10,2.42),blade=((.22,-.66,-.70),(0,.7,-.7)),
 L=(-1.22,.42,2.45),two=0.0,footR=(.78,-.42,-24,0,0),footL=(-.62,.42,8,0,0),wind=0.0,crown=(0,0,0),
 elR=(.7,-.5,-.5),elL=(-.7,-.5,-.4),palm=(-12,0,10),chin=0,seat=0.0,dig=0.0)
def p(base=BASE,**k):
    d=dict(base);d.update(k);return d
CLIPS={}
def clip(name,keys,**k):CLIPS[name]=dict(keys=keys,**k)

# ---- Standing guard: the point trails behind his sword foot.
IDLE=p()
clip('Idle',lambda u:p(hip=(.02*sin(2*pi*u),0,2.60+.018*sin(2*pi*u)),waist=(6-1.6*sin(2*pi*u),0,-8),
 G=(1.42,-.10,2.42+.03*sin(2*pi*u-.6)),L=(-1.22,.42,2.45+.035*sin(2*pi*u-.4)),head=(5+1.2*sin(2*pi*u-1),0,4)),loop=4.0,wind=.15,cells=4)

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
clip('March',gait(1.20,MARCH,.62,.52,.20,2.56,.10,p(waist=(8,0,-4),hipr=(3,0,0))),loop=1.20,travel=lambda t:(0,MARCH*t),wind=.1,cells=8)
