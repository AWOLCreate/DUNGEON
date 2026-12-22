# The dais: twelve worn steps under a runner of blue cloth, a carved front, and the paved platform the throne stands on.
# The steps keep the game's own measures: half a metre deep, a sixth of a metre high, twelve metres wide, from y=14 to y=20.
import numpy as np,math
from masonry import *
from bays import frame,opening
from floor import field,crown
TOP=2.;RISE=1/6;GO=.5;FOOT=14.;HALF=6.;WIDE=10.;Z=29.655
def steps(y):
    r=y.r;L=2*HALF;n=9;x=np.linspace(-HALF,HALF,25);worn=-.020*np.exp(-(x/1.7)**2)-.008*np.exp(-((np.abs(x)-3.4)/1.1)**2)
    for i in range(12):
        z=i*RISE;f=FOOT+i*GO;P=np.stack([x,np.full(25,f),z+worn],1);a=(1 if i%2 else .55)
        cut=np.linspace(0,L,8);cut[1:-1]+=r.uniform(-.22,.22,6)+(.45 if i%2 else -.45);h=RISE;d=GO+.05
        # Riser, a hollow under the nosing, the round nose, the tread.
        S=[(-.03,-.03),(-.03,h-.062)]+arc((-.012,h-.045),.018,180,90,3)+[(.018,h-.030)]+arc((.014,h-.014),.016,-70,90,4)+[(-.10,h+.001),(-d,h+.001)]
        mould(y,P,(0,-1,0),(0,0,1),S,length=1.6,cuts=cut,bevel=.010,mat='Slab',wear=1.,push=.003,sharp=40)
    # Closed sides, in courses that follow the steps.
    for s in(-1,1):
        F=Plane((s*HALF,0,0),(0,s,0),(0,0,1))
        for i in range(12):
            a,b=FOOT+i*GO+.012,20.02;plain(y,rect(*sorted((s*a,s*b)),i*RISE-.004,(i+1)*RISE-.002),F,-.016,'Stone',.12);m=max(1,int(round((b-a)/1.15)));e=np.linspace(a,b,m+1);e[1:-1]+=r.uniform(-.1,.1,m-1)
            for p,q in zip(e[:-1],e[1:]):
                u=sorted((s*p,s*q));stone(y,rect(u[0]+.004,u[1]-.004,i*RISE+.003,(i+1)*RISE-.004),F,bevel=.010,seg=.6,sink=0)
def front(y):
    r=y.r
    for s in(-1,1):
        X=A([(s*HALF,20.),(s*WIDE,20.),(s*WIDE,Z)]);X=X if s>0 else X[::-1]
        skirt(y,X,[(.16,0),(.16,.20),(.12,.24)]+arc((.09,.285),.045,-60,100,4)+[(.03,.35),(.0,.38),(0,1.60),(.03,1.63)]+arc((.05,1.70),.055,-90,70,4)+[(.13,1.78),(.17,1.80),(.17,1.94),(.14,1.99),(-.55,2.0)],close=False,blocks=1.25,wear=.9)
        # Small pointed panels round it, a quatrefoil over each.
        for F,a,b in((Plane((0,20.,0),(1,0,0),(0,0,1)),HALF+.18,WIDE-.12),(Plane((s*WIDE,0,0),(0,s,0),(0,0,1)),20.12,Z-.2)):
            m=int(round((b-a)/.86));w=(b-a)/m
            for i in range(m):
                c=(a+(i+.5)*w)*(s if True else 1);G=Plane(F.at(A([c,0.])),F.x,F.y);h=w*.36
                frame(y,G,h,.50,1.02,1.44,[(-.11,0),(-.05,.0),(-.015,.035),(.018,.045),(.018,.075),(0,.095)],1.2,n=4,wear=1.);plain(y,opening(h+.01,.49,1.02,1.452,4),G,-.085,'Basalt',.5)
def runner(y):
    """The cloth on the steps: thick, tacked with rods of bronze, worn through where it lies on the edges, torn at its foot."""
    r=y.r;w=1.62;n=17;u=np.linspace(-1,1,n);path=[]
    for i in range(12):
        z=i*RISE;f=FOOT+i*GO;path+=[(f-.055,z+.02),(f-.052,z+RISE-.05),(f-.030,z+RISE+.004),(f+.03,z+RISE+.022),(f+GO*.55,z+RISE+.018),(f+GO-.075,z+RISE+.018)]
    path=[(12.55,.016),(12.9,.022),(13.3,.018),(13.7,.020)]+path+[(20.1,2.022),(20.8,2.020),(21.6,2.018),(22.3,2.020)];p=A(path);m=len(p);V=np.zeros((m,n,3));L=np.concatenate([[0],np.cumsum(np.linalg.norm(np.diff(p,axis=0),axis=1))])
    lie=np.sin(L[:,None]*1.7+u[None]*2.1)*.006+np.sin(L[:,None]*4.1-u[None]*3.)*.003
    V[...,0]=u[None]*w*(1+.012*np.sin(L[:,None]*1.3+(u[None]>0)*2));V[...,1]=p[:,None,0];V[...,2]=p[:,None,1]+np.abs(lie)-.020*np.exp(-(u[None]*w/1.7)**2)*np.clip((p[:,None,0]-13.9)*4,0,1)*np.clip((20-p[:,None,0])*4,0,1)
    V[0,:,1]+=np.abs(np.sin(u*9.3+.4))*.22+np.abs(np.sin(u*23))*.10;edge=np.zeros((m,n));edge[:,[0,-1]]=.8;edge[0]=1;uv=np.stack(np.broadcast_arrays(u[None]*w,L[:,None]),-1)
    grid(y,V,'Velvet',.5,edge,uv)
    # Its thickness at the sides and the foot, and the gold border sewn along it.
    for s,c in((-1,0),(1,n-1)):
        E=V[:,c];D=E-A([0,0,.022]);grid(y,np.stack([E,D],1),'Velvet',.4,.6,np.stack(np.broadcast_arrays(A([0,.02])[None]+20,L[:,None]),-1),flip=s<0,N=np.broadcast_to(v3(s,0,0),(m,2,3)))
        i=(n-1)//2;a,b=(.90,.965);k=lambda t:np.stack([np.interp(s*t,u,V[j,:,q]) for j in range(m) for q in range(3)]).reshape(m,3);A0,A1=k(a),k(b);up=A([0,-.35,1.])*.006;T=np.stack([A0+up*.2,A0+up,A1+up,A1+up*.2],1);T=T if s>0 else T[:,::-1];grid(y,T[1:],'Thread',.5,A([0,.6,.6,0.])[None],np.stack(np.broadcast_arrays(A([0,.01,.11,.12])[None],L[1:,None]),-1))
    E=V[0];grid(y,np.stack([E-A([0,0,.02]),E],0),'Velvet',.4,.8,N=np.broadcast_to(v3(0,-1,0),(2,n,3)))
    for i in range(1,12):
        f=FOOT+i*GO;z=i*RISE;turned(y,(-w-.10,f-.075,z+.030),[(0,0),(.014,0),(.014,2*w+.20),(0,2*w+.20)],8,'Bronze',axis=(1,0,0),right=(0,0,1),wear=1)
        for s in(-1,1):turned(y,(s*(w+.10),f-.075,z+.030),[(0,-.03),(.028,-.02),(.034,0),(.028,.02),(0,.03)],8,'Bronze',axis=(s,0,0),right=(0,0,1),wear=1)
def make():
    y=Yard('Dais',81);y.sink=0;steps(y);front(y);F=ground(TOP)
    # Platform: a border of dark slabs, a pale line, and large flags inside.
    n=12
    for i in range(n):
        a=-WIDE+.05+i*(2*WIDE-.1)/n;stone(y,rect(a+.008,a+(2*WIDE-.1)/n-.008,20.03,20.74),F,mat='Basalt',bevel=.014,seg=.5,chip=.08)
    for s in(-1,1):
        for i in range(7):
            a=20.76+i*(Z-20.8)/7;stone(y,rect(*sorted((s*(WIDE-.05),s*(WIDE-.74))),a+.008,a+(Z-20.8)/7-.008),F,mat='Basalt',bevel=.014,seg=.5,chip=.08)
    for i in range(16):
        a=-9.24+i*18.48/16;stone(y,rect(a+.007,a+18.48/16-.007,20.76,21.02),F,mat='Stone',bevel=.012,seg=.5)
    field(y,F,-9.24,9.24,21.03,Z-.1,.98,1.24,crack=.06);plain(y,rect(-WIDE,WIDE,20,Z),F,-.019,'Slab',.12);runner(y);return y
