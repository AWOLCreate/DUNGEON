# What hangs in the hall and what has fallen: banners on the piers, crowns of iron that carried the lights, broken stone.
import numpy as np,math
from masonry import *
from statues import candles
from throne import sword
def banner(seed,torn):
    """Heavy cloth on a bronze rod, facing -y, its top at 0; 1.5 m wide. The emblem is drawn by the material: the cloth's own
    coordinate runs 0..1 across and 0..1 from the rod to a full hem 5.4 m down."""
    y=Yard('Banner',seed);r=y.r;W,H=.76,5.4;n,m=21,34;u=np.linspace(-1,1,n);t=np.linspace(0,1,m);ph=r.uniform(0,6,5)
    # It hangs in a few long folds that gather towards the rod's hooks and open below.
    hem=np.interp(u,np.linspace(-1,1,17),r.uniform(-.05,.05,17)+(np.abs(np.linspace(-1,1,17))**1.5)*-.10)
    if torn:hem=np.interp(u,[-1,-.72,-.55,-.30,-.12,.05,.22,.40,.62,.80,1.],[-.10,-.16,-.42,-.30,-.52,-.46,-.22,-.30,-.12,-.20,-.06])+r.uniform(-.03,.03,n)
    L=1+hem;V=np.zeros((m,n,3));T=t[:,None]*L[None]
    fold=lambda a:(.055*np.sin(a*5.2+ph[0]+.5*T)+.028*np.sin(a*9.7+ph[1]-.9*T))*(.35+.65*np.minimum(1,T*3))+.02*np.sin(T*7+ph[2]+a*2)
    V[...,0]=u[None]*W*(1-.035*np.sin(np.minimum(1,T*1.4)*PI)*(.6+.4*np.cos(u*3+ph[3]))[None]);V[...,1]=-fold(u[None]*1.);V[...,2]=-T*H;uv=np.stack([np.broadcast_to((u[None]+1)/2,T.shape),T],-1);e=np.where(np.abs(u)[None]>.93,.5,.05)*np.ones((m,1));e[-3:]=np.maximum(e[-3:],A([.4,.7,1.])[:,None])
    tone=np.broadcast_to(.5+.2*T,T.shape);grid(y,V,'Banner',tone,e,uv,flip=True)
    B=V+A([0,.012,0]);grid(y,B,'Banner',tone*.6,e,uv+A([2.,0]),flip=False)
    # Rod, finials, hooks and the bracket that reaches back to the pier.
    turned(y,(-W-.14,0,.03),[(0,0),(.022,0),(.022,2*W+.28),(0,2*W+.28)],8,'Bronze',axis=(1,0,0),right=(0,0,1),wear=1)
    for s in(-1,1):turned(y,(s*(W+.14),0,.03),[(.022,0),(.045,.015),(.05,.045),(.03,.08),(.014,.10),(.03,.13),(0,.20)],8,'Bronze',axis=(s,0,0),right=(0,0,1),wear=1)
    for x in(-.42,.42):mould(y,A([(x,.02,.05),(x,.10,.13),(x,.24,.17),(x,.40,.12)]),(1,0,0),A([(0,.6,.8),(0,-.3,1),(0,0,1),(0,.4,1)]),[(-.018,-.02),(.018,-.02),(.018,.02),(-.018,.02),(-.018,-.02)],length=9,bevel=.002,mat='Bronze',wear=1)
    for x in np.linspace(-W+.04,W-.04,7):turned(y,(x-.022,0,.03),[(.030,0),(.036,.006),(.036,.038),(.030,.044)],8,'Bronze',axis=(1,0,0),right=(0,0,1),wear=1)
    return y
def make_banner():return banner(111,False)
def make_bannertorn():return banner(117,True)
LIGHTS=[]
def make_chandelier():
    """A crown of iron and bronze a man could lie in, hung on four chains; most of its candles still have a stump."""
    y=Yard('Chandelier',121);R=1.55;c=48;t=np.arange(c)*2*PI/c;d=np.stack([np.cos(t),np.sin(t),0*t],1)
    mould(y,d*R,d,(0,0,1),[(-.03,-.13),(.03,-.13),(.045,-.10),(.045,-.075),(.022,-.05),(.022,.05),(.045,.075),(.045,.10),(.03,.13),(-.03,.13),(-.03,-.13)],length=9,bevel=.002,mat='Bronze',close=True,wear=1)
    for i in range(12):
        a=i*PI/6;e=v3(math.cos(a),math.sin(a),0);s=v3(-e[1],e[0],0);h=.52 if i%3==0 else .34;w=.13 if i%3==0 else .10;o=e*R+v3(0,0,.12);P=[o-s*w,o+s*w,o+s*w*.35+v3(0,0,h*.62),o+v3(0,0,h),o-s*w*.35+v3(0,0,h*.62)]
        F=Plane(o,s,(0,0,1));q=A([(-w,0),(w,0),(w*.42,h*.55),(w*.55,h*.70),(0,h),(-w*.55,h*.70),(-w*.42,h*.55)])
        for f in(1,-1):
            G=Plane(o+e*f*.012,s*f,(0,0,1));stone(y,q if f>0 else (q*A([-1,1]))[::-1],G,mat='Bronze',bevel=.012,sink=.014,seg=.5,tilt=0,jag=.1,chip=0,wear=1)
        # An arm with a pan and a candle.
        b=a+PI/12;g=v3(math.cos(b),math.sin(b),0);z=np.linspace(0,1,6);P=g*(R+.02+.26*np.sin(z*PI/2))[:,None]+v3(0,0,1)*(-.05-.10*np.sin(z*PI)+.13*z)[:,None];tt=unit(np.gradient(P,axis=0));x=np.cross(g,v3(0,0,1.));mould(y,P,x,np.cross(x,tt),[(-.013,-.013),(.013,-.013),(.013,.013),(-.013,.013),(-.013,-.013)],length=9,bevel=.001,mat='Iron',wear=1)
        turned(y,P[-1]+v3(0,0,-.01),[(.02,0),(.075,.02),(.095,.045),(.085,.045),(.03,.028),(0,.028)],9,'Bronze',wear=1);q=y.r.uniform(.05,.19);turned(y,P[-1]+v3(0,0,.018),[(.052,0),(.036,.012),(.033,.03),(.033,.03+q),(.020,.036+q),(0,.030+q)],7,'Thread',tone=.9,wear=.2);LIGHTS.append(P[-1]+v3(0,0,.05+q))
    for k in range(4):
        a=PI/4+k*PI/2;e=v3(math.cos(a),math.sin(a),0);p,q=e*R+v3(0,0,.12),e*.10+v3(0,0,2.55);n=13;D=(q-p)/n;l=np.linalg.norm(D);ax=D/l;x=unit(np.cross(ax,v3(-e[1],e[0],0)));z=np.cross(ax,x)
        for i in range(n):
            o=p+D*(i+.5);u,v=(x,z) if i%2 else (z,x);th=np.linspace(0,2*PI,9);P=o+ax*(np.sin(th)*l*.62)[:,None]+u*(np.cos(th)*.038)[:,None];mould(y,P,v,unit(P-o+ax*0),[(-.010,-.010),(.010,-.010),(.010,.010),(-.010,.010),(-.010,-.010)],length=9,bevel=.0005,mat='Iron',wear=1)
    turned(y,(0,0,2.45),[(0,0),(.05,.02),(.13,.10),(.15,.16),(.10,.21),(.035,.25),(.022,.30),(.022,6.2)],10,'Bronze',wear=1);return y
def rock(y,o,size,seed,mat='Stone',tone=None,bevel=.03):
    """A block that has fallen: turned every way, its corners knocked off."""
    r=np.random.default_rng(seed);Q=np.linalg.qr(r.normal(size=(3,3)))[0];Q=Q if np.linalg.det(Q)>0 else -Q;Q=np.linalg.qr(np.eye(3)+(Q-np.eye(3))*.55)[0];w,d,h=size;tone=y.tone() if tone is None else tone;o=A(o,float);jig=r.uniform(-.12,.12,(8,3))*min(size)
    C=A([(x,yy,z) for x in(-.5,.5) for yy in(-.5,.5) for z in(-.5,.5)])*A(size)+jig;C=C@Q.T
    for f in((0,4,6,2),(5,1,3,7),(4,5,7,6),(1,0,2,3),(2,6,7,3),(1,5,4,0)):
        q=C[list(f)];n=unit(np.cross(q[2]-q[0],q[3]-q[1]));m=q.mean(0);n=n if n@m>0 else -n;x=unit(q[1]-q[0]);yy=np.cross(n,x);F=Plane(o+m,x,yy);u=np.stack([(q-m)@F.x,(q-m)@F.y],1);u=u if area(u)>0 else u[::-1];stone(y,u,F,mat=mat,bevel=bevel,sink=0,seg=.25,tilt=.0,jag=.6,chip=.25,tone=tone,wear=1.,soft=.5)
    return C[:,2].min()
def rubble(name,seed,n,spread,swords=0):
    """Broken stone heaped towards +y (the wall): what is large lies at the back and under."""
    y=Yard(name,seed);r=y.r
    for i in range(n):
        s=(.62 if i<2 else .40 if i<6 else .17)*r.uniform(.75,1.25);a=r.normal(0,.5)*spread[0];b=min(.10,-abs(r.normal(0,.55))*spread[1]*(1.6 if s<.3 else .7)+.2);t=(s,s*r.uniform(.6,.95),s*r.uniform(.45,.75));z=t[2]*.42+(.26*max(0,1-abs(b)/.6)*max(0,1-abs(a)/spread[0]) if i>5 else 0);rock(y,(a,b,z),t,seed*100+i,bevel=.05*s+.006)
    # Dust and chips.
    for i in range(n*3):
        a,b=r.normal(0,.62)*spread[0],-abs(r.normal(0,.8))*spread[1]+.2;s=r.uniform(.03,.085);D=A([(1,0,-.2),(-.5,.87,-.2),(-.5,-.87,-.2),(0,0,.8)])*s*r.uniform(.6,1.3,(4,1));c,k=math.cos(i),math.sin(i);D=D@A([[c,k,0],[-k,c,0],[0,0,1]])+A([a,b,.2*s])
        for f in((0,1,3),(1,2,3),(2,0,3)):q=D[list(f)];nn=unit(np.cross(q[1]-q[0],q[2]-q[0]));y.add(q,nn,q[:,:2]*3+i,(.5,.6),[(0,1,2)],'Stone')
    for i in range(swords):
        a=r.uniform(-.7,.7)*spread[0];d=unit(v3(r.uniform(-.5,.5),r.uniform(-.3,.5),1));sword(y,v3(a,-.35-.3*i,-.55),d*-1 if False else d,1.3,.06)
    return y
def make_rubble():return rubble('Rubble',131,16,(1.15,.95))
def make_rubblesmall():return rubble('RubbleSmall',137,9,(.75,.60),0)
