# What hangs in the hall and what has fallen: banners on the piers, crowns of iron that carried the lights, broken stone.
import numpy as np,math
from masonry import *
from statues import candles,nets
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
def boulder(y,o,size,seed,cells=9,tone=None):
    """A dressed block that fell from the vault: it still has some of its faces, the rest is broken. Grown from the planes that
    bound it, so it is closed all round; its lowest point rests at o."""
    r=np.random.default_rng(seed);h=A(size,float)/2;s=float(h.min())*2;Q=np.linalg.qr(np.eye(3)+r.normal(size=(3,3))*.42)[0];Q=Q*np.sign(np.diag(Q))[None];Q=Q if np.linalg.det(Q)>0 else -Q
    n=[];d=[];k=[]
    for a in range(3):
        for e in(-1,1):q=np.eye(3)[a]*e+r.normal(0,.05,3);n.append(unit(q));d.append(h[a]);k.append(.0)
    # Corners and an edge or two are gone; there it is rough.
    for i in range(int(r.integers(4,8))):
        c=r.choice([-1,1],3)*h;c[int(r.integers(3))]*=r.uniform(.1,1);q=unit(c/h+r.normal(0,.35,3));n.append(q);d.append(float(np.abs(q)@h)*r.uniform(.62,.86));k.append(1.)
    n,d,k=A(n),A(d),A(k);waves=[(unit(r.normal(size=3))*(2.2*1.75**i)/s,r.uniform(0,6),.055/1.6**i) for i in range(5)]
    def solid(p):
        w=sum(np.sin(p@a+b)*c for a,b,c in waves)*s;g=p@n.T-d+(w[...,None]*(.12+k));m=g.max(-1);t=.022*s+.004;return m+t*np.log(np.exp((g-m[...,None])/t).sum(-1))
    cell=float(h.max())*2.2/cells;lo=-h*1.12-cell;N=np.ceil(h*2.24/cell).astype(int)+3;G=np.stack(np.meshgrid(*[np.arange(x)*cell+l for x,l in zip(N,lo)],indexing='ij'),-1);V,F=nets(solid(G),lo,cell);e=np.eye(3)*s*.012
    way=lambda p:unit(np.stack([solid(p+x)-solid(p-x) for x in e],-1))
    for _ in range(3):V=V-way(V)*np.clip(solid(V),-cell*.4,cell*.4)[:,None]*.9
    W=way(V);a=np.abs(W);j=np.argmax(a,1);U=np.where((j==0)[:,None],V[:,[1,2]],np.where((j==1)[:,None],V[:,[0,2]],V[:,[0,1]]));g=V@n.T-d;rough_=k[np.argmax(g,1)];tone=y.tone() if tone is None else tone
    T=np.concatenate([F[:,[0,1,2]],F[:,[0,2,3]]]);P=V@Q.T;M=W@Q.T;c=np.cross(P[T[:,1]]-P[T[:,0]],P[T[:,2]]-P[T[:,0]]);T=np.where((np.sum(c*M[T].mean(1),1)<0)[:,None],T[:,::-1],T);edge=np.clip(1.25-np.sort(g,1)[:,-1:]/(.05*s)+np.sort(g,1)[:,-2:-1]/(.05*s),0,1)[:,0]
    P[:,2]-=P[:,2].min();y.add(P+A(o,float),M,U+y.home()[0],np.stack([np.clip(.15+.75*edge+.25*rough_,0,1),np.full(len(P),tone+.0)],1),T,'Stone')
def rock(y,o,size,seed,mat='Stone',tone=None,bevel=.03):
    """A block that has fallen: turned every way, its corners knocked off."""
    r=np.random.default_rng(seed);Q=np.linalg.qr(r.normal(size=(3,3)))[0];Q=Q if np.linalg.det(Q)>0 else -Q;Q=np.linalg.qr(np.eye(3)+(Q-np.eye(3))*.55)[0];w,d,h=size;tone=y.tone() if tone is None else tone;o=A(o,float);jig=r.uniform(-.12,.12,(8,3))*min(size)
    C=A([(x,yy,z) for x in(-.5,.5) for yy in(-.5,.5) for z in(-.5,.5)])*A(size)+jig;C=C@Q.T
    for f in((0,4,6,2),(5,1,3,7),(4,5,7,6),(1,0,2,3),(2,6,7,3),(1,5,4,0)):
        q=C[list(f)];n=unit(np.cross(q[2]-q[0],q[3]-q[1]));m=q.mean(0);n=n if n@m>0 else -n;x=unit(q[1]-q[0]);yy=np.cross(n,x);F=Plane(o+m,x,yy);u=np.stack([(q-m)@F.x,(q-m)@F.y],1);u=u if area(u)>0 else u[::-1];stone(y,u,F,mat=mat,bevel=bevel,sink=0,seg=.25,tilt=.0,jag=.6,chip=.25,tone=tone,wear=1.,soft=.5)
    return C[:,2].min()
def rubble(name,seed,n,spread,swords=0):
    """Broken stone heaped towards +y (the wall): what is large lies at the back and under."""
    y=Yard(name,seed);r=y.r;laid=[]
    for i in range(n):
        # Large ones first, against the wall; what comes later finds its place on or beside them.
        s=(.66 if i<2 else .42 if i<6 else .19)*r.uniform(.75,1.2)
        for _ in range(30):
            a=r.normal(0,.5)*spread[0];b=min(.12,-abs(r.normal(0,.6))*spread[1]*(1.7 if s<.3 else .75)+.2)
            if all(math.hypot(a-p,b-q)>(s+w)*.44 for p,q,w,_ in laid if w>.3 or s>.3):break
        up=max([0.]+[h*.72*(1-math.hypot(a-p,b-q)/(w*.62)) for p,q,w,h in laid if math.hypot(a-p,b-q)<w*.62]);t=(s,s*r.uniform(.62,.95),s*r.uniform(.45,.75));boulder(y,(a,b,up-.02*s-.004),t,seed*100+i,cells=11 if i<2 else 9 if i<6 else 6);laid.append((a,b,s,t[2]))
    # Dust and chips.
    for i in range(n*3):
        a,b=r.normal(0,.62)*spread[0],-abs(r.normal(0,.8))*spread[1]+.2;s=r.uniform(.022,.07);Q=np.linalg.qr(np.eye(3)+r.normal(size=(3,3))*.35)[0];Q=Q*np.sign(np.diag(Q))[None];c,k=math.cos(i*2.4),math.sin(i*2.4)
        # A flake: a flat lump with six uneven sides.
        D=A([(x,yy,z) for x in(-1,1) for yy in(-1,1) for z in(-1,1)])*A([1,r.uniform(.5,.9),r.uniform(.22,.5)])*s*r.uniform(.45,1.1,(8,3));D=D@Q.T@A([[c,k,0],[-k,c,0],[0,0,1]]);D[:,2]-=D[:,2].min()+.12*s;D+=A([a,b,0]);t=r.uniform(.4,.6)
        for f in((0,2,6,4),(1,5,7,3),(0,4,5,1),(2,3,7,6),(0,1,3,2),(4,6,7,5)):
            q=D[list(f)];nn=unit(np.cross(q[2]-q[0],q[3]-q[1]));m=q.mean(0)-D.mean(0);q,nn=(q,nn) if nn@m>0 else (q[::-1],-nn)
            if nn[2]>-.6:y.add(q,np.broadcast_to(nn,(4,3)),q[:,:2]*2+i,(.35,t),[(0,1,2),(0,2,3)],'Stone')
    for i in range(swords):
        a=r.uniform(-.7,.7)*spread[0];d=unit(v3(r.uniform(-.5,.5),r.uniform(-.3,.5),1));sword(y,v3(a,-.35-.3*i,-.55),d*-1 if False else d,1.3,.06)
    return y
def make_rubble():return rubble('Rubble',131,16,(1.15,.95))
def make_rubblesmall():return rubble('RubbleSmall',137,9,(.75,.60),0)
