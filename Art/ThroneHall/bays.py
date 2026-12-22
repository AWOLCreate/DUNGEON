# What stands between and over the piers: the arcade with its clerestory, the high vault, the vaults and outer walls of the
# aisles. One bay is ten metres; make_* give a bay whose middle is y=0, for the right-hand side of the hall.
import numpy as np,math
from masonry import *
from piers import SPRING,cluster,drums,ringed,capital,octagon,BASE
NAVE=12.4;HIGH=13.2;BAY=5.;AISLE=2.95;AX=16.6;LOW=6.7;WALL=19.655         # half widths, rises; the aisle's middle; the outer wall's face
Rn=(1+(HIGH/NAVE)**2)/2                                                     # radius of the pointed arch over a half width of one
def swell(u):
    """The one curve every arch of a vault follows: 0 at the springing (u=1), 1 at the crown (u=0)."""
    return np.sqrt(np.maximum(Rn*Rn-(np.abs(u)+Rn-1)**2,0))*NAVE/HIGH
def back(h):
    """Where on that curve a height lies."""
    return np.clip(np.sqrt(np.maximum(Rn*Rn-(np.clip(h,0,1)*HIGH/NAVE)**2,0))-(Rn-1),0,1)
def span(n):
    """Steps from one springing over the crown to the other, evenly along the curve."""
    u=np.linspace(-1,1,401);q=np.stack([u*NAVE,swell(u)*HIGH],1);L=np.concatenate([[0],np.cumsum(np.linalg.norm(np.diff(q,axis=0),axis=1))]);return np.interp(np.linspace(0,L[-1],n),L,u)
def webs(y,ax,by,rise,at=(0,0),n=15,m=9,tone=.42,skip=()):
    """The four webs of one bay of vault: each a piece of barrel, its courses running level."""
    u=span(2*n+1)[n:];h=swell(u)
    for k in range(4):
        if k in skip:continue
        V=np.zeros((len(u),2*m+1,3));s=np.linspace(-1,1,2*m+1)
        for i,(a,b) in enumerate(zip(u,h)):
            # from the groin (where both barrels meet) out to the arch on this side
            if k<2:x=np.sign(s)*(np.abs(s)*(1-a)+a) if False else None
            if k%2==0:V[i]=np.stack([(1 if k==0 else -1)*(a+(1-a)*np.abs(s)) if False else (1 if k==0 else -1)*(a+(1-a)*(s+1)/2),np.full(2*m+1,a),np.full(2*m+1,b)],1)
            else:V[i]=np.stack([np.full(2*m+1,a),(1 if k==1 else -1)*(a+(1-a)*(s+1)/2),np.full(2*m+1,b)],1)
        for mir in(1,-1):
            W=V.copy();W[...,1 if k%2==0 else 0]*=mir;P=np.stack([W[...,0]*ax+at[0],W[...,1]*by+at[1],SPRING+W[...,2]*rise],-1)
            du=np.gradient(P,axis=1);dv=np.gradient(P,axis=0);N=unit(np.cross(du,dv));c=np.array([at[0],at[1],SPRING]);f=np.sum(N*(P-c),-1).mean()>0
            L=np.concatenate([[0],np.cumsum(np.linalg.norm(np.diff(P[:,-1],axis=0),axis=1))]);uv=np.stack([P[...,0] if k%2==0 else P[...,1],np.broadcast_to(L[:,None],P.shape[:2])],-1)
            if f:N=-N
            F=np.cross(P[0,1]-P[0,0],P[1,0]-P[0,0])@N[0,0]
            grid(y,P,'Web',tone,.05,uv,flip=F<0,N=N)
RIB=[(-.26,.34),(-.26,.10),(-.17,.05),(-.15,-.06)]+arc((0,-.15),.135,195,345,6)+[(.15,-.06),(.17,.05),(.26,.10),(.26,.34)]
def rib(y,P,side,scale=1.,length=1.25,drop=.0,mat='Stone',section=RIB):
    """A rib under a groin. side: the level direction across it. Its section hangs below the line it follows."""
    P=A(P,float);t=unit(np.gradient(P,axis=0));s=unit(A(side,float));s=np.broadcast_to(s,P.shape);n=np.cross(s,t);n=np.where(n[:,2:]<0,-n,n);c=A([0,0,SPRING]);
    up=n;mould(y,P-up*drop,s,up,A(section)*scale,length=length,bevel=.012,wear=.5,ends=False)
def boss(y,o,r,mat='Bronze'):
    """Where the ribs meet: a carved wheel with the crown on it, seen from below."""
    o=A(o,float);turned(y,o,[(0,-.02),(r*.42,-.02),(r*.50,.02),(r*.60,.02)]+[(r*.66,-.03),(r*.78,-.05),(r*.90,-.02),(r*1.0,.06),(r*1.0,.30)],20,mat,axis=(0,0,1),wear=.9)
def make_vault():
    y=Yard('Vault',31);webs(y,NAVE,BAY,HIGH,n=12,m=4);u=span(25)
    for s in(-1,1):
        P=np.stack([u*NAVE,s*u*BAY,SPRING+swell(u)*HIGH],1);d=unit(A([NAVE,s*BAY,0]));rib(y,P,(-d[1],d[0],0),1.0,drop=.16)
    boss(y,(0,0,SPRING+HIGH-.56),.62)
    # The rib along the clerestory wall, both sides.
    for s in(-1,1):
        u2=span(19);P=np.stack([np.full(19,s*(NAVE-.10)),u2*BAY,SPRING+swell(u2)*HIGH],1);rib(y,P,(1,0,0),.62,drop=.05)
    return y
def make_rib():
    """The great arch across the nave from pier to pier."""
    y=Yard('Crown',33);u=span(31);P=np.stack([u*NAVE,np.zeros(31),SPRING+swell(u)*HIGH],1)
    S=[(-.42,.50),(-.42,.10)]+arc((-.42,-.03),.13,90,10,3)[1:]+[(-.26,-.08)]+arc((-.13,-.20),.10,160,250,3)+arc((0,-.34),.155,205,335,6)+arc((.13,-.20),.10,-70,20,3)+[(.26,-.08)]+arc((.42,-.03),.13,170,90,3)[:-1]+[(.42,.10),(.42,.50)]
    rib(y,P,(0,1,0),1.,1.3,.22,section=S);return y
def lunette(half,rise,base=SPRING):
    """How high a wall is seen under its vault, across the bay."""
    return lambda q:base+swell(np.clip(np.abs(q)/half,0,1))*rise
def opening(half,sill,spring,apex,n=10):
    """An outline with a pointed head, counterclockwise from the lower right."""
    q=pointed(half,apex-spring,n,spring);return np.concatenate([A([(-half,sill),(half,sill)]),q])
def coarse(half,sill,spring,apex,grow=.12):
    """The same, a little larger and with few corners, to cut the stones behind a moulding."""
    q=pointed(half+grow,apex-spring+grow,4,spring);return np.concatenate([A([(-half-grow,sill-grow*.4),(half+grow,sill-grow*.4)]),q])
def frame(y,F,half,sill,spring,apex,section,length=.7,n=11,foot=True,mat='Stone',wear=.6,at=0.):
    """A moulding up one jamb, over the head and down the other: section (out of the wall, away from the opening)."""
    q=pointed(half,apex-spring,n,spring);q=np.concatenate([np.stack([np.full(3,half),np.linspace(sill,spring,4)[:-1]],1),q,np.stack([np.full(3,-half),np.linspace(spring,sill,4)[1:]],1)])+A([at,0.]);t=unit(np.gradient(q,axis=0));o=np.stack([t[:,1],-t[:,0]],1)
    mould(y,F.at(q),F.n,F.way(o),section,length=length,mat=mat,wear=wear,ends=False)
def bar(y,F,q,w=.07,d=.10,back=.10,length=9.,mat='Stone'):
    """A slender moulded bar along a line in the wall: mullions and tracery."""
    q=A(q,float);t=unit(np.gradient(q,axis=0));o=np.stack([t[:,1],-t[:,0]],1);mould(y,F.at(q),F.n,F.way(o),[(-back,-w),(0,-w),(d*.8,-w*.4),(d*.8,w*.4),(0,w),(-back,w)],length=length,mat=mat,bevel=.004,wear=.6,ends=False)
def window(y,F,half,sill,spring,apex,depth=.50,lights=2,at=0.,tracery=True):
    """A glazed window: splayed embrasure with a shaft in its angle, sill, mullions and tracery, leaded glass."""
    S=[(-depth,0),(-depth*.80,0),(-depth*.55,.07)]+arc((-depth*.38,.14),.075,-120,100,5)+[(-depth*.30,.235),(0,.35),(0,.40)]+arc((.045,.44),.045,-60,60,3)+[(.016,.485),(.016,.555),(-.03,.56)]
    G=Plane(F.at(A([at,0.])),F.x,F.y);frame(y,G,half,sill-.36,spring,apex,S,.95,n=8)
    # Sill: a weathered slope that throws the light into the hall.
    a=half+.34;P=[(-a,sill-.36),(a,sill-.36),(a,sill),(-a,sill)];V=A([G.at(A(P[0]),0.),G.at(A(P[1]),0.),G.at(A(P[2]),-depth),G.at(A(P[3]),-depth)]);n=unit(np.cross(V[1]-V[0],V[3]-V[0]));y.add(V,n,A(P)+y.home()[0],(.4,y.tone()),[(0,1,2),(0,2,3)],'Stone')
    mould(y,G.at(A([(-a-.22,sill-.36),(a+.22,sill-.36)])),G.n,G.y,[(-.1,-.20),(0,-.20)]+arc((.03,-.11),.05,-90,40,4)+[(.13,-.05),(.13,.0),(-.02,.03)],length=.9,step=.4,caps=(1,1))
    plain(y,opening(half+.01,sill-.05,spring,apex+.012,8),G,-depth*.90,'Glass',y.tone())   # its foot goes down behind the slope of the sill
    B=Plane(G.at(A([0.,0.]),-depth*.80),G.x,G.y);w=2*half/lights
    if lights>1:
        s=spring-half*.15;top=apex-half*.62 if tracery else apex
        for i in range(1,lights):
            x=-half+i*w;bar(y,B,[(x,sill-.02),(x,(sill+s)/2),(x,s+.04)],.06,.12)
        for e in(-1,1):bar(y,B,[(e*(half-.01),sill-.02),(e*(half-.01),s+.04)],.05,.10)
        for i in range(lights):
            c=-half+(i+.5)*w;q=pointed(w/2,w*.80,6,s)+A([c,0.]);bar(y,B,q,.055,.11)
        if tracery and lights==2:
            r=half*.40;t=np.linspace(0,2*PI,13);c=A([0.,min(apex-half*.98,s+w*.80+r*.62)]);bar(y,B,c+r*np.stack([np.cos(t),np.sin(t)],1),.05,.11)
            for k in range(4):
                e=k*PI/2+PI/4;z=c+r*.50*A([math.cos(e),math.sin(e)]);tt=np.linspace(e-2.2,e+2.2,6);bar(y,B,z+r*.40*np.stack([np.cos(tt),np.sin(tt)],1),.028,.07)
    for k in range(1,int((spring-sill)/.62)):
        z=sill+k*.62;mould(y,B.at(A([(-half,z),(half,z)]),-.02),B.n,B.y,[(-.03,-.018),(.02,-.018),(.02,.018),(-.03,.018)],length=9,bevel=.001,mat='Iron',step=None)
ARCH=[(-.60,.92),(-.70,.89),(-.73,.81),(-.60,.76),(-.60,.60)]+arc((-.50,.55),.095,170,290,4)+[(-.42,.38)]+arc((-.31,.30),.11,170,290,4)+[(-.22,.10)]+arc((0,.10),.17,185,355,6)
ARCH=ARCH+[(-a,b) for a,b in ARCH[::-1]]
def make_arcade():
    y=Yard('Arcade',41);n=11;q=pointed(3.72,5.35,n,0)[:,:]+A([0,SPRING]);t=unit(np.gradient(q,axis=0));o=np.stack([t[:,1],-t[:,0]],1);P=np.stack([np.full(len(q),13.),q[:,0],q[:,1]],1)
    mould(y,P,(-1,0,0),np.stack([np.zeros(len(q)),o[:,0],o[:,1]],1),ARCH,length=.86,bevel=.016,wear=.75,ends=False)
    hole=coarse(3.72+.70,SPRING-1,SPRING,SPRING+5.35+.72,0);top=lunette(BAY,HIGH);low=lunette(BAY,LOW)
    F=Plane((NAVE,0,0),(0,-1,0),(0,0,1));W=dict(half=1.30,sill=17.55,spring=20.2,apex=22.3);wall(y,F,-5,5,SPRING,23.4,[hole,coarse(W['half']+.30,W['sill']-.30,W['spring'],W['apex']+.32,.05)],top)
    window(y,F,**W,lights=2);string(y,F,-5,5,16.95)
    F=Plane((13.6,0,0),(0,1,0),(0,0,1));wall(y,F,-5,5,SPRING,SPRING+LOW,[hole],low,rise=.62,long=1.3)
    return y
def wall(y,F,x0,x1,z0,z1,holes,under=None,rise=.56,long=1.15,**k):
    """Ashlar, but only where it is seen under its vault."""
    r=y.r;n=max(1,int(round((z1-z0)/rise)));cuts=z0+(z1-z0)*np.arange(n+1)/n
    if n>2:cuts[1:-1]+=r.uniform(-.08,.08,n-1)*(z1-z0)/n
    for i in range(n):
        a,b=cuts[i],cuts[i+1];w=x1-x0;m=max(1,int(round(w/long)));e=x0+w*(np.arange(m+1)+(.5 if i%2 else 0))/m;e=e[(e>x0+.15)&(e<x1-.15)];e=np.concatenate([[x0],e+r.uniform(-.12,.12,len(e))*w/m,[x1]])
        for p,q in zip(e[:-1],e[1:]):
            if under is not None and a>max(under(p),under(q),under((p+q)/2) if p*q>0 else under(0))+.05:continue
            left=[rect(p+.006,q-.006,a+.006,b-.006)];met=[]
            for h in holes:
                h=A(h,float)
                if h[:,0].max()<p or h[:,0].min()>q or h[:,1].max()<a or h[:,1].min()>b:continue
                left=[c for u in left for c in around(u,h)];met.append(h)
            t=y.tone();up=r.uniform(-.010,.010)
            for u in left:
                if area(u)>.012:stone(y,u,F,bevel=.016,lift=up,tone=t,seg=.62,sink=0,flat=cuts_of(u,met) if met else None,tilt=0 if met else .003,**k)
                # What a frame leaves over of a stone is too small to have edges of its own.
                elif area(u)>1e-4:plain(y,u,F,up-.003,'Stone',t,.1)
    parts=[rect(x0,x1,z0,z1)]
    for h in holes:parts=[c for u in parts for c in outside(u,A(h,float))]
    for u in parts:
        if area(u)>1e-3:plain(y,u,F,-.022,'Stone',.12)
def string(y,F,x0,x1,z,size=1.):
    """A string course."""
    mould(y,F.at(A([(x0,z),(x1,z)])),F.n,F.y,A([(-.05,-.16),(.02,-.16),(.03,-.13)]+arc((.06,-.07),.06,-110,60,5)+[(.12,.0),(.15,.02),(.15,.07),(.02,.13),(-.05,.13)])*size,length=1.25,step=.6,wear=.8)
def make_aisle():
    y=Yard('Aisle',51);webs(y,AISLE,BAY,LOW,(0,0),n=9,m=3);u=span(17)
    for s in(-1,1):
        P=np.stack([u*AISLE,s*u*BAY,SPRING+swell(u)*LOW],1);d=unit(A([AISLE,s*BAY,0]));rib(y,P,(-d[1],d[0],0),.72,drop=.10,length=1.1)
    P=np.stack([u*AISLE,np.full(17,-BAY),SPRING+swell(u)*LOW],1);rib(y,P,(0,1,0),.95,drop=.12,length=1.);boss(y,(0,0,SPRING+LOW-.40),.36)
    for s in(-1,1):
        P=np.stack([np.full(17,s*(AISLE-.03)),u*BAY,SPRING+swell(u)*LOW],1);rib(y,P,(1,0,0),.60,drop=.03,length=1.4)   # its shoulder goes into the wall
    return y
FOOT=[(.25,0),(.25,.05)]+arc((.205,.115),.085,-20,130,4)+[(.12,.20),(.11,.30)]+arc((.075,.378),.045,-55,100,4)+[(.03,.46),(0,.475),(-.08,.478)]
RESPOND=[(.0,90,.26),(.27,90+62,.17),(.27,90-62,.17)]
def respond(y,o,turn,z0,z1):
    """A bundle of three shafts against a wall, base to capital. turn: which way it faces (degrees)."""
    o=A(o,float);arcs=cluster(.12,[(.16,turn,.22),(.30,turn+68,.14),(.30,turn-68,.14)],.15);d=v3(math.cos(math.radians(turn)),math.sin(math.radians(turn)),0);s=v3(-d[1],d[0],0)
    a=.66;f=[o-s*a-d*.25,o+s*a-d*.25,o+s*a+d*.10,o+s*(a-.28)+d*.50,o-s*(a-.28)+d*.50,o-s*a+d*.10];f=A(f)[:,:2]
    if np.sum(f[:,0]*np.roll(f[:,1],-1)-np.roll(f[:,0],-1)*f[:,1])<0:f=f[::-1]
    skirt(y,f,[(0,0),(0,.62),(-.03,.66),(-.06,.70),(-.06,.76),(-.09,.79),(-.4,.79)],z0,blocks=1.2,wear=.8);ringed(y,o,arcs,A(FOOT)*A([.62,.70]),z0+.79,wear=.8)
    n=int(round((z1-z0-1.6)/1.0));drums(y,o,arcs,np.linspace(z0+1.12,z1-.86,n+1));ringed(y,o,arcs,[(-.05,-.001),(0,0),(.02,.01)]+arc((.03,.05),.04,-80,80,5)+[(.02,.09),(0,.10)],z1-.86,wear=.8)
    # A small capital: the bell swells to a slab.
    t=np.linspace(0,1,6)
    for p,m in arcs:
        V=np.stack([np.concatenate([p+m*(.02+.17*v**2.4),np.full((len(p),1),z1-.76+.46*v)],1) for v in t])+A([o[0],o[1],0]);grid(y,V,'Stone',.55,.15)
    for i in range(7):
        e=math.radians(turn-84+i*28);q=v3(math.cos(e),math.sin(e),0);r=max(np.max((p@q[:2])) for p,_ in arcs);leaf(y,A([o[0],o[1],0])+q*(r*.92)+v3(0,0,z1-.74),q,q*.10+v3(0,0,.4),.42,.085,mat='Stone',n=7,curl=.4,tone=.55)
    g=[o-s*.60-d*.25,o+s*.60-d*.25,o+s*.60+d*.24,o+s*.34+d*.56,o-s*.34+d*.56,o-s*.60+d*.24];g=A(g)[:,:2]
    if np.sum(g[:,0]*np.roll(g[:,1],-1)-np.roll(g[:,0],-1)*g[:,1])<0:g=g[::-1]
    skirt(y,g,[(-.3,-.30),(0,-.30),(.05,-.24),(.05,-.20),(.10,-.20),(.10,-.05),(.07,-.02),(-.4,-.02)],z1,blocks=1.6,wear=.8)
def make_wall():
    """The outer wall of an aisle, one bay: a niche for a dead king between two blind lancets, a window over them."""
    y=Yard('Wall',61);F=Plane((WALL,0,0),(0,-1,0),(0,0,1));low=lunette(BAY,LOW)
    N=dict(half=1.42,sill=0,spring=5.0,apex=7.05);side=[dict(half=.62,sill=1.25,spring=4.75,apex=5.75,at=s*3.12) for s in(-1,1)]
    shift=lambda q,a:q+A([a,0.])
    holes=[coarse(N['half']+.42,-1,N['spring'],N['apex']+.40,0)]+[shift(coarse(b['half']+.10,b['sill']-.05,b['spring'],b['apex']+.10,0),b['at']) for b in side]
    # Foot: a bench course that runs round the shafts.
    wall(y,F,-5,5,.98,7.55,holes,rise=.60,long=1.2)
    for a,b in((-4.64,-1.90),(1.90,4.64)):mould(y,F.at(A([(a,0.),(b,0.)])),F.n,F.y,[(.30,0),(.30,.50)]+arc((.26,.50),.04,0,90,3)+[(.16,.56),(.13,.62),(.13,.86)]+[(.10,.90),(.05,.95),(-.07,1.02)],length=1.25,step=.5,wear=.9,caps=(a>0,a<0))
    # The niche: a shallow half-octagon with a moulded head.
    S=[(-1.33,0),(-.30,0)]+arc((-.22,.06),.09,-140,80,5)+[(-.15,.16),(-.08,.20)]+arc((.0,.27),.085,-120,100,5)+[(.0,.36),(.0,.42)]+arc((.05,.47),.05,-60,60,3)+[(.016,.52),(.016,.595),(-.03,.60)]
    frame(y,F,N['half'],.0,N['spring'],N['apex'],S,.80,n=9);B=Plane((WALL+1.25,0,0),(0,-1,0),(0,0,1))
    
    for i in range(3):stone(y,rect(WALL+.01,WALL+1.27,-1.45+i*.967+.006,-1.45+(i+1)*.967-.006),ground(.0),mat='Slab',bevel=.014,seg=.5,chip=.1)
    plain(y,rect(WALL-.1,WALL+1.3,-1.5,1.5),ground(-.019),0,'Slab',.12)
    wall(y,B,-1.42,1.42,-.05,7.24,[],lambda q:N['spring']+.14+max(0,1-abs(q)/1.42)**.6*2.1,rise=.6,long=.95)
    for b in side:
        S2=[(-.22,0),(-.14,0)]+arc((-.08,.05),.06,-130,90,6)+[(-.05,.12),(.015,.135),(.015,.215),(-.03,.22)];G=Plane(F.at(A([b['at'],0.])),F.x,F.y);frame(y,G,b['half'],b['sill'],b['spring'],b['apex'],S2,.62)
        plain(y,opening(b['half']+.015,b['sill']-.02,b['spring'],b['apex']+.02,11),G,-.18,'Stone',.45,rim=.06);mould(y,G.at(A([(-.80,b['sill']),(.80,b['sill'])])),G.n,G.y,[(-.2,-.14),(0,-.14)]+arc((.03,-.07),.045,-90,40,4)+[(.10,-.02),(.10,.02),(-.2,.05)],length=1.7,step=.5,caps=(1,1))
    string(y,F,-5,5,7.70,1.1);W=dict(half=1.12,sill=8.75,spring=12.55,apex=14.75);wall(y,F,-5,5,7.80,SPRING+LOW,[coarse(W['half']+.32,W['sill']-.30,W['spring'],W['apex']+.34,.05)],low,rise=.58,long=1.15);window(y,F,**W,lights=2)
    respond(y,(WALL-.02,-5,0),180,0,SPRING);return y
