# The Last Sovereign's harness, part by part. Every plate is cut from the surface of what it covers (forge.py), so the
# overlaps are chosen numbers. Judge it in plain gray first: blender -b --python bench.py -- <folder> [views] [groups]
import math
import numpy as np
from forge import *
from joints import *
R=math.radians
def D(*p):return [(R(a),b) for a,b in p]
def DD(*p):return [(R(a),R(b)) for a,b in p]
def line(p,n=61,corners=(),tension=.5):return along(spline(p,n=n*3 if n%2 else n*3+1,tension=tension,corners=corners))
THD=unit(KNEE-HIP)
def lerpw(a,b,k):return {a:1-k,b:k} if 0<k<1 else ({a:1.} if k<=0 else {b:1.})
# Where hoops overlap, whatever lies at one place moves together, whichever hoop it belongs to: the bend is taken up by the bands
# that show, which close and open as sliding hoops do, and nothing comes through its neighbour.
def waist(P):
    z=P[:,2];a=1-smooth((z-3.225)/.115);c=smooth((z-3.345)/.115);return dict(Root=a,Spine=1-a-c,Chest=c)
def neck(P):
    k=smooth((P[:,2]-4.60)/.30);return dict(Chest=1-k,Mask=k)
def thigh(P):
    L=(P-HIP)@THD;a=1-smooth((L+.04)/.17);c=smooth((L-.13)/.25);return dict(Root=a,TassetL=1-a-c,ThighL=c)
def shoulder(P):
    k=smooth(((P-SHOULDER)@UP-.10)/.36);return dict(PauldL=1-k,ArmL=k)
def instep(P):
    k=.5*(1-smooth(((P-FBASE)@FDIR+.06)/.27))*smooth((P[:,2]-.10)/.20);return dict(ShinL=k,FootL=1-k)
def wrist(P):
    k=smooth(((P-WRIST)@FORE+.045)/.12);return dict(CuffL=1-k,HandL=k)

# ================================================================ the trunk
Z=[2.55,2.75,2.95,3.10,3.25,3.40,3.55,3.75,3.95,4.12,4.28,4.42,4.52,4.60,4.68,4.80]
TW=curve(Z,[.76,.74,.71,.685,.665,.660,.672,.715,.762,.785,.770,.700,.580,.430,.318,.280])
TF=curve(Z,[.60,.575,.550,.530,.515,.505,.505,.530,.562,.572,.548,.485,.410,.340,.290,.270])
TB=curve(Z,[.56,.54,.51,.490,.475,.470,.470,.490,.515,.525,.520,.480,.430,.375,.318,.290])
KEEL=curve([3.2,3.45,3.75,4.0,4.2,4.38,4.52],[0,.030,.085,.105,.090,.040,0])
class Trunk(Tube):
    """The breast comes to a keel, and either side of it the plate swells once, high, and hollows a little beneath."""
    def pt(s,u,v):
        u=np.asarray(u,float);v=np.asarray(v,float);P=super().pt(u,v);c=np.cos(u);x=np.abs(P[...,0])/s.w(v)
        g=lambda t,a,b:np.exp(-((t-a)/b)**2)
        y=.050*g(x,.52,.26)*g(v,4.13,.20)-.018*g(x,.60,.24)*g(v,3.80,.13)
        P[...,1]-=y*np.clip(c*2.2,0,1);return P
T=Trunk((0,0,0),(0,0,6),(0,-1,0),TW,TF,TB,pw=2.3,ridge=KEEL,span=.50)
W0=Tube((0,0,0),(0,0,6),(0,-1,0),TW,TF,TB,pw=2.12)     # the same trunk without the keel, for hoops
def ux(x,z):
    """The surface's u where the front of the trunk is x metres from the middle at height z."""
    return np.sign(x)*np.arcsin(np.clip(np.abs(x)/T.w(z),0,1)**(T.p/2))

def lame(m,S,zb,zt,lift,bone,dip=0,wide=.35,ns=64,nt=4,thick=.022,flare=0,close=True,edge=None,mat='Steel',**k):
    """A hoop of the trunk from zb up to zt, its lower edge dipping to a soft point in front."""
    u=lambda s:-PI+2*PI*s;v0=lambda s:zb-dip*np.exp(-np.abs(u(s)/wide)**1.6)
    base=Shift(S,lambda a,b:lift+flare*(1-np.clip((b-zb)/(zt-zb),0,1))) if flare else Shift(S,lift)
    return plate(m,base,lambda s,t:np.stack([u(s),mix(v0(s),zt,t)],-1),ns=ns,nt=nt,thick=thick,bone=bone,close=close,ends=('b',),edge=edge,mat=mat,**k)

def torso(m):
    # Breastplate: from under the plackart to under the collar, cut round the arms.
    side=[(R(92),3.60),(R(91),3.76),(R(82),3.90),(R(62),4.03),(R(50),4.18),(R(46),4.34),(R(46),4.52)]
    lf=line([(-a,b) for a,b in side]);rt=line(side)
    bot=line(D((-92,3.60),(-60,3.60),(-30,3.62),(0,3.66),(30,3.62),(60,3.60),(92,3.60)));top=line(D((-46,4.52),(-24,4.47),(0,4.44),(24,4.47),(46,4.52)))
    dom=coons(bot,top,lf,rt)
    b=plate(m,T,dom,ns=46,nt=22,thick=.024,bone='Chest',edge=rolled(.024,.014))
    m.breast=b
    # Backplate.
    bk=[(R(86),3.52),(R(88),3.80),(R(98),3.92),(R(120),4.05),(R(132),4.20),(R(136),4.36),(R(136),4.50)]
    lf=line(bk);rt=line([(2*PI-a,b) for a,b in bk])
    bot=line(D((86,3.52),(180,3.50),(274,3.52)));top=line(D((136,4.50),(180,4.46),(224,4.50)))
    plate(m,Shift(T,-.012),coons(bot,top,lf,rt),ns=34,nt=16,thick=.02,bone='Chest',edge=rolled(.02,.013))
    # Plackart: the lower half, rising to a point beneath the stone.
    P=Shift(T,.032)
    top=line(D((-88,3.69),(-62,3.685),(-38,3.695),(-20,3.715),(-8,3.745),(0,3.785),(8,3.745),(20,3.715),(38,3.695),(62,3.685),(88,3.69)),corners=(5,),tension=.5)
    bot=line(D((-88,3.505),(-50,3.50),(-20,3.48),(0,3.46),(20,3.48),(50,3.50),(88,3.505)))
    lf=line(D((-88,3.505),(-88,3.70)));rt=line(D((88,3.505),(88,3.70)))
    p=plate(m,P,coons(bot,top,lf,rt),ns=61,nt=9,thick=.026,bone='Chest',edge=plain(.026))
    m.plack=p
    border(m,p.loops[0],w=.042,h=.010,r=.011,bone='Chest')
    # One gilded spear climbs from the belt towards the stone; a leaf sweeps away to either side of it.
    leaf(m,P,np.stack([np.zeros(16),np.linspace(3.512,3.752,16)],1),lambda t:.030*np.clip((1-t)*1.35,0,1)**.8*np.clip(.55+t*3,0,1)+.0008,lambda t:.015*(1-t**3)+.002,bone='Chest')
    for s in(-1,1):leaf(m,P,spline(D((s*2.5,3.522),(s*14,3.548),(s*27,3.590),(s*38,3.640)),n=18),lambda t:.0205*(1-t**2.2)**.9*(.55+.45*np.clip(t*4,0,1))+.0008,lambda t:.011*(1-t**2.6)+.002,bone='Chest')
    # Three hoops at the waist, each showing the same height, then the belt.
    lame(m,W0,3.392,3.60,.012,waist,dip=.018)
    lame(m,W0,3.312,3.50,-.010,waist,dip=.018)
    lame(m,W0,3.232,3.42,-.032,waist,dip=.018)
    # Mail under the hoops, for when he bows and they part.
    plate(m,Shift(W0,-.066),lambda s,t:np.stack([-PI+2*PI*s,mix(3.02,3.74,t)],-1),ns=40,nt=11,thick=.004,bone=waist,close=True,mat='Mail',inner=False,edge=[(0,-.004)],under='Mail')
    # And at the armholes, for when an arm goes up.
    for a in(1,-1):plate(m,Shift(T,-.050),lambda s,t,a=a:np.stack([a*mix(R(30),R(150),s if a>0 else 1-s),mix(3.60,4.56,t)],-1),ns=16,nt=10,thick=.004,bone='Chest',mat='Mail',inner=False,edge=[(0,-.004)],under='Mail')
    # Straps where breast and back meet.
    for s in(-1,1):
        for z in(3.62,3.76):strap(m,T,s*R(89),z,.13,.05,'Chest',lift=.040 if z<3.7 else .012)

def strap(m,S,u,v,length,width,bone,lift=0,vertical=False):
    """A leather strap across a seam, through a gilded buckle."""
    du=lambda d:d/np.linalg.norm(S.d(A([u]),A([v]))[0][0])
    dv=lambda d:d/np.linalg.norm(S.d(A([u]),A([v]))[1][0])
    a,b=(width,length) if vertical else (length,width)
    plate(m,Shift(S,lift+.010),rect(u-du(a/2),u+du(a/2),v-dv(b/2),v+dv(b/2),round_=.5),ns=8,nt=5,thick=.012,mat='Leather',bone=bone,inner=False,edge=[(.003,-.002),(.004,-.012)])
    F=Shift(S,lift+.018);w=.030
    q=[(-1,-1),(1,-1),(1,1),(-1,1)];aa,bb=(width*.62,width*.45) if not vertical else (width*.62,width*.45)
    p=A([(u+du(x*bb),v+dv(y*aa)) for x,y in q]);P=F.pt(p[:,0],p[:,1])
    path=resample(np.concatenate([P,P[:1]]),25)[:-1];r=.0075;sec=[(r*math.cos(t),r*math.sin(t)) for t in np.arange(6)*2*PI/6]
    sweep(m,path,sec,bone=bone,mat='Gold',closed=True,wear=.5)
    c=F.pt(A([u-du(bb),u+du(bb*.9)]),A([v,v]));sweep(m,c,[(x*.8,y*.8) for x,y in sec],bone=bone,mat='Gold',wear=.5)

# ================================================================ the stone in his breast
CORE=v3(0,-.70,4.085)
def lozenge(w,h,cut=.12,bow=0,k=5):
    """A diamond with its corners taken off; bow draws the sides in."""
    q=[(0,-h),(w,0),(0,h),(-w,0)];out=[]
    for i in range(4):
        a=A(q[i],float);b=A(q[(i+1)%4],float);c=cut if i%2==0 else cut*.75;d=cut*.75 if i%2==0 else cut
        t=np.linspace(c,1-d,k);n=unit(A((b[1]-a[1],-(b[0]-a[0]))));out+=[a+(b-a)*x-n*bow*math.sin(PI*(x-c)/(1-c-d)) for x in t]
    return A(out)
def heart(m):
    # A flange that lies on the breastplate all the way round, riveted down.
    o=on(T,0.,CORE[2],(1,0,0));fl=lozenge(.228,.306,.045,.004,9);pierced(m,[fl],o,w=.007,h=.008,thick=.004,step=.030,bone='Chest',mat='Gold',relief=lambda x,y,d:np.full(len(x),.013),spines=[np.stack([np.zeros(17),np.linspace(-.284,.284,17)],1)],back=None)
    # The mount climbs from it to a level rim and falls inside to the stone.
    out=lozenge(.178,.250,.06,.004,7);n=len(out);rim=CORE[1]-.026
    def level(p,y):return np.stack([p[:,0],np.full(len(p),y),CORE[2]+p[:,1]],1)
    foot=o(out[:,0],out[:,1],np.full(n,.008));rings=[(foot,.1)]
    for k,y,w in((.955,rim+.020,.3),(.93,rim+.004,.6),(.905,rim,.65),(.845,rim,.5),(.825,rim+.007,.5),(.80,rim+.004,.5),(.775,rim+.010,.3),(.755,rim+.036,0),(.75,rim+.060,0)):rings.append((level(out*k,y),w))
    m.new();I=np.stack([m.verts(p,'Chest',w,.0 if j<6 else .8) for j,(p,w) in enumerate(rings)]);P=np.stack([p for p,_ in rings]);m.sheet(I,metric(P),'Gold',True,False)
    # Four claws hold it.
    for a,b in((0,-1),(1,0),(0,1),(-1,0)):
        c=A((a*.178*.80,b*.250*.82));d=A((a,b),float);q=[(-.020,-.030),(.020,-.030),(.013,.022),(0,.034),(-.013,.022)]
        r=(1,0,0) if b else (0,0,1);pl=flat((c[0],rim-.001,CORE[2]+c[1]),(-b if b else 0,0,-a if a else 0) if False else ((-1,0,0) if b>0 else ((1,0,0) if b<0 else ((0,0,1) if a>0 else (0,0,-1)))),(-a,0,-b))
        stone(m,q,pl,(0,-.004),.016,thick=.012,bone='Chest')
    for x,y in((.100,.146),(-.100,.146),(.100,-.146),(-.100,-.146)):
        q=A([x]),A([y]);P=o(q[0],q[1],A([.013]));Q=o(q[0],q[1],A([.023]));rivet(m,P[0],Q[0]-P[0],.0105,bone='Chest')
    g=A([(0,-.188),(.0665,-.094),(.133,0),(.0665,.094),(0,.188),(-.0665,.094),(-.133,0),(-.0665,-.094)]);gem(part('Sapphire'),g,lambda x,y,h:np.stack([x,rim+.022-np.asarray(h),CORE[2]+y],1),.058,table=.42,mid=.78,midh=.64,bone='Core')
    # Three gilded blades a side, spread like a wing across the breast and ending on it.
    for i,q in enumerate((((.050,.160),(.180,.180),(.305,.236),(.415,.322)),((.100,.070),(.250,.074),(.385,.118),(.505,.200)),((.110,-.034),(.260,-.046),(.385,-.022),(.500,.046)))):
        for s in(-1,1):
            c=spline([(ux(x,CORE[2]+z),CORE[2]+z) for x,z in q],n=24);c[:,0]*=s;W=(.046,.043,.037)[i]
            leaf(m,T,c,lambda t,W=W:W*(1-t**2.4)**.9*(.72+.42*np.sin(PI*np.clip(t*1.05,0,1)))+.0012,lambda t:(.007+.015*smooth((t-.10)/.22))*(1-t**2.6)+.002,bone='Chest',row=(.5,.75))

# ================================================================ collar
def collar(m):
    # The gorget's skirt lies over breast and back; two hoops climb the throat inside the helm.
    G=Shift(T,lambda u,v:.030+.012*smooth((v-4.5)/.1))
    u=lambda s:-PI+2*PI*s
    low=lambda s:4.500-.070*np.exp(-np.abs(u(s)/.42)**1.8)+.058*np.exp(-((np.abs(u(s))-PI)/1.05)**2)
    g=plate(m,G,lambda s,t:np.stack([u(s),mix(low(s),4.662,t)],-1),ns=61,nt=9,thick=.022,bone='Chest',close=True,edge=plain(.022),ends=('b','t'))
    border(m,g.loops[0],w=.044,h=.010,r=.012,bone='Chest')
    border(m,g.loops[1],w=.020,h=.006,r=.009,bone='Chest',groove=False,mat='Steel')
    N=Tube((0,.012,4.40),(0,.012,4.95),(0,-1,0),curve([0,.20,.27,.34,.45,.55],[.336,.286,.252,.234,.222,.216]),curve([0,.20,.27,.34,.45,.55],[.306,.274,.250,.236,.222,.212]),pw=2.05)
    for i,(a,b,l,k) in enumerate(((.20,.325,.010,.25),(.262,.40,-.008,.55))):
        plate(m,Shift(N,l),lambda s,t,a=a,b=b:np.stack([u(s),mix(a,b-.03*np.exp(-np.abs(u(s)/.6)**2),t)],-1),ns=44,nt=4,thick=.016,bone=neck,close=True,ends=('t',))
    # What is under it all: mail at the throat, and a soft collar of it that closes the gap to the gorget.
    Q=Func(lambda a,t:mix(T.pt(a,np.full(np.shape(a),4.590))-T.n(a,np.full(np.shape(a),4.590))*.012,N.pt(a,np.full(np.shape(a),.275)),np.asarray(t,float)[...,None])+v3(0,0,1)*(.030*np.sin(PI*np.clip(t,0,1)))[...,None],(.1,.5),(0,-.5,1))
    plate(m,Q,lambda s,t:np.stack([u(s),t],-1),ns=36,nt=6,thick=.004,bone=neck,close=True,mat='Mail',inner=False,edge=[(0,-.004)],under='Mail')
    plate(m,Shift(N,-.03),lambda s,t:np.stack([u(s),mix(.16,.56,t)],-1),ns=32,nt=7,thick=.004,bone=neck,close=True,mat='Mail',inner=False,edge=[(0,-.004)],under='Mail')

# ================================================================ shoulders
class Dome(Surface):
    """The shoulder's shell: a sphere about the joint, drawn out where the plate wants to be. p runs front (+) to back,
    q outwards (+) and in over the shoulder to the neck (-), both in radians from the crown of the shoulder."""
    def __init__(s,o,pole,out,r):
        s.o=A_(o);s.k=unit(A_(pole));s.x=unit(A_(out)-s.k*np.dot(A_(out),s.k));s.y=np.cross(s.k,s.x)
        s.y=s.y if s.y[1]<0 else -s.y;s.r=r;s.face(0,.01,s.k)
    def pt(s,p,q):
        p=np.asarray(p,float);q=np.asarray(q,float);t=np.sqrt(p*p+q*q+1e-12);c=np.sin(t)/t
        d=s.k*np.cos(t)[...,None]+s.x*(q*c)[...,None]+s.y*(p*c)[...,None];return s.o+d*s.r(p,q)[...,None]
def A_(v):return np.asarray(v,float)
class Shell(Surface):
    """The shoulder as a capsule on the upper arm: an ellipsoid cap about the joint, then a sleeve that narrows down the arm.
    Polar: az 0 is straight out, + to the front; t is the angle from the crown, past 90 degrees it runs down the arm."""
    def __init__(s,polar=False):
        s.o=SHOULDER;s.k=-UP;s.x=unit(v3(1,0,0)-s.k*np.dot(v3(1,0,0),s.k));s.y=v3(0,-1,0);s.H=.405;s.polar=polar;s.drop=.62;s.flare=.085
        s.face(0.,R(60),s.x) if polar else s.face(0.,.3,s.k)
    def rad(s,az):
        c=np.cos(az);n=np.sin(az);return 1/np.sqrt((c/np.where(c>0,.53,.47))**2+(n/.485)**2)
    def at(s,az,t):
        cap=np.minimum(t,PI/2);d=np.maximum(t-PI/2,0)*.5;r=s.rad(az);k=1-s.drop*d
        w=s.x*np.cos(az)[...,None]+s.y*np.sin(az)[...,None]
        return s.o+s.k*(s.H*np.cos(cap)-d)[...,None]+w*(r*np.sin(cap)*k)[...,None]
    def pt(s,a,b):
        a=np.asarray(a,float);b=np.asarray(b,float)
        if s.polar:return s.at(a,b)
        t=np.sqrt(a*a+b*b+1e-12);P=s.at(np.arctan2(a,b),t)
        # The edge by the neck stands up, a guard against a cut that slides along the shoulder.
        up=smooth((-b-R(12))/R(30))*(1-.75*smooth((np.abs(a)-R(28))/R(45)));P=P.copy();P[...,2]+=s.flare*up;return P

def pauldron(m):
    S=Shell();c=lambda az,t:(t*math.sin(R(az)),t*math.cos(R(az)))
    low=line([(R(a),R(b)) for a,b in (c(-101,95),c(-80,107),c(-58,111),c(-30,112),c(0,114),c(30,112),c(58,111),c(80,107),c(101,95))])
    top=line(DD((-46,-37),(-23,-36),(0,-35),(23,-36),(46,-37)))
    a=c(101,95);rt=line(DD(a,(83,-22),(66,-31),(46,-37)));lf=line(DD((-a[0],a[1]),(-83,-22),(-66,-31),(-46,-37)))
    p=plate(m,S,coons(low,top,lf,rt),ns=45,nt=21,thick=.024,bone='PauldL',edge=plain(.024))
    m.dome=p
    border(m,p.loops[0].soften(2),w=.056,h=.011,r=.013,bone='PauldL')
    # A scallop: flutes that open from the neck to the rim.
    for az in(-62,-37,-12.5,12.5,37,62):
        e=c(az,98);b0=(az*.52,-25);q=np.stack([np.linspace(b0[0],e[0],26),np.linspace(b0[1],e[1],26)],1);q[:,0]+=az*.20*np.sin(np.linspace(0,PI,26));q=q*R(1)
        rib(m,S,q,.030,.012,bone='PauldL',taper=.3)
    K=Shell(True)
    for i in range(3):
        b=R(90)+(.285+.098*i)/.5;t0=b-(.17)/.5;w=R(116-7*i);l=-.026*(i+1)
        dom=rect(-w,w,t0,lambda s,b=b:b+.030*np.exp(-np.abs((2*s-1)*2.2)**1.5),round_=.42)
        q=plate(m,Shift(K,l),dom,ns=41,nt=7,thick=.018,bone=lerpw('PauldL','ArmL',(i+1)/4),edge=plain(.018) if i==2 else None)
        if i==2:border(m,q.loops[0],w=.036,h=.008,r=.010,bone=lerpw('PauldL','ArmL',(i+1)/4),groove=False)

# ================================================================ arms
def limb(m,path,rad,weights,mat='Mail',seg=14,step=.05,squash=None):
    """A sleeve along a jointed limb: soft where the bones meet."""
    m.new();P=resample(A(path,float),max(6,int(np.sum(np.linalg.norm(np.diff(A(path,float),axis=0),axis=1))/step)));n=len(P)
    T_=unit(np.gradient(P,axis=0));L=np.concatenate([[0],np.cumsum(np.linalg.norm(np.diff(P,axis=0),axis=1))]);x=unit(np.cross(T_[0],(0,-1,.2)));R_=[]
    th=np.arange(seg)*2*PI/seg
    for i in range(n):
        x=unit(x-T_[i]*np.dot(x,T_[i]));y=np.cross(T_[i],x);r=rad(L[i]);R_.append(P[i]+(x*np.cos(th)[:,None]+y*np.sin(th)[:,None]*(squash(L[i]) if squash else 1))*r)
    R_=np.stack(R_);w=weights(np.repeat(L,seg));I=m.verts(R_.reshape(-1,3),lambda _:w).reshape(n,seg)
    a=np.cross(R_[0,1]-R_[0,0],R_[1,0]-R_[0,0]);m.sheet(I,metric(R_),mat,True,np.dot(a,R_[0,0]-P[0])<0);return L
UPFRONT=unit(FORE-UP*np.dot(FORE,UP));FOREFRONT=unit(-UP+FORE*np.dot(UP,FORE))
AU=Tube(SHOULDER,ELBOW,UPFRONT,curve([0,.2,.4,.55,.702],[.225,.222,.210,.196,.182]),curve([0,.2,.4,.55,.702],[.225,.225,.212,.194,.176]),pw=2.0)
AF=Tube(ELBOW,WRIST,FOREFRONT,curve([0,.10,.22,.36,.50,.64,.753],[.182,.198,.200,.184,.162,.140,.126]),curve([0,.10,.22,.36,.50,.64,.753],[.174,.188,.190,.176,.156,.136,.124]),pw=2.0)
EO=unit(UP-FORE);ET=unit(UP+FORE);EH=np.cross(ET,EO);EH=EH if EH[0]>0 else -EH      # elbow: out of the bend, along the arm, hinge
class Cop(Surface):
    """A joint's cover: b runs from the middle towards the hinge pins, a round the hinge. It swells to a crest."""
    def __init__(s,c,o,t,h,ro,rt,rh,crest=0,wide=(.5,.5),keel=0,shift=0):
        s.c=np.asarray(c,float)+np.asarray(o)*shift;s.o=o;s.t=t;s.h=h;s.r=(ro,rt,rh);s.crest=crest;s.wide=wide;s.keel=keel;s.face(.05,.05,o)
    def pt(s,b,a):
        b=np.asarray(b,float);a=np.asarray(a,float);c=np.cos(b)
        k=1+s.crest*np.exp(-np.sqrt((b/s.wide[0])**2+(a/s.wide[1])**2+.012)*1.9)+s.keel*np.exp(-np.sqrt(b*b+.0009)/.16)*np.cos(np.clip(a,-1.5,1.5))
        return s.c+(s.o*(s.r[0]*np.cos(a)*c*k)[...,None]+s.t*(s.r[1]*np.sin(a)*c*(.5+.5*k))[...,None]+s.h*(s.r[2]*np.sin(b))[...,None])
class Guard(Surface):
    """The cover of a knee or an elbow: a hoop about the limb that swells to a soft point where the joint is.
    u round the limb (0 out of the bend), v metres along it from the joint."""
    def __init__(s,c,o,t,h,r,swell,point):s.c=np.asarray(c,float);s.o=o;s.t=t;s.h=h;s.r=r;s.w=swell;s.q=point;s.face(0.,0.,o)
    def pt(s,u,v):
        u=np.asarray(u,float);v=np.asarray(v,float);r=s.r+s.w*np.exp(-(v/.12)**2)
        k=s.q*np.exp(-np.sqrt((u/.60)**2+(v/.105)**2+.010)*1.25)
        return s.c+s.o*(np.cos(u)*(r+k))[...,None]+s.h*(np.sin(u)*(r+k))[...,None]+s.t*v[...,None]
def disc(m,c,n,up,r,bone,lobes=0,dish=.03,ring=.028,seg=28,mat='Steel',lift=0,boss=1,oval=1,point=0):
    """A round guard on a hinge pin: dished, bordered, with a rosette where the pin is."""
    n=unit(np.asarray(n,float));x=unit(np.asarray(up,float)-n*np.dot(up,n));y=np.cross(n,x);c=np.asarray(c,float)
    f=lambda a:r*(1+(.055*np.cos(lobes*a) if lobes else 0))*(1+point*np.exp(-((np.abs(a))/.5)**2))
    S=Func(lambda a,k:c+n*(lift+dish*(1-np.clip(k,0,1.3)**2))[...,None]+(x*(np.cos(a)*oval)[...,None]+y*np.sin(a)[...,None])*(f(a)*k)[...,None],(.1,.5),n)
    p=plate(m,S,lambda s,t:np.stack([2*PI*s,1-t*.86],-1),ns=seg,nt=5,thick=.014,bone=bone,close=True,ends=('b',),edge=plain(.014),mat=mat,lip=.02)
    border(m,p.loops[0],w=ring,h=.007,r=.009,bone=bone,groove=False)
    if boss:
        lathe(m,c+n*(lift+dish*.93),n,[(a*r,z*boss) for a,z in((.40,-.004),(.38,.012),(.30,.018),(.27,.012),(.20,.013),(.15,.030),(.06,.037),(0,.038))],seg=16,bone=bone,right=x)
    return S
def arm(m):
    sh=SHOULDER;inside=v3(.50,.02,4.30)
    L0=np.linalg.norm(sh-inside);L1=L0+UPPER;L2=L1+LOWER
    def w(L):
        c=1-smooth((L-L0+.16)/.26);f=smooth((L-L1+.11)/.22);u=smooth((L-L2+.10)/.12)
        return dict(Chest=c,ArmL=(1-c)*(1-f),ForeL=(1-c)*f*(1-u),CuffL=(1-c)*f*u)
    limb(m,[inside,sh,ELBOW,WRIST],curve([0,L0,L0+.3,L1-.1,L1,L1+.12,L1+.4,L2-.09,L2],[.20,.208,.202,.176,.164,.174,.146,.112,.066]),w,seg=16)
    # Rerebrace, cut back in front so the arm can close.
    u=lambda s:-PI+2*PI*s;front=lambda s:np.exp(-(u(s)/.75)**2)
    p=plate(m,AU,lambda s,t:np.stack([u(s),mix(.24,.590-.075*front(s),t)],-1),ns=36,nt=7,thick=.018,bone='ArmL',close=True,ends=('t',),edge=plain(.018))
    border(m,p.loops[0],w=.030,h=.008,r=.010,bone='ArmL',groove=False)
    # Vambrace: two shells hinged along the outside, buckled within.
    p=plate(m,AF,lambda s,t:np.stack([u(s),mix(.135+.075*front(s),.70,t)],-1),ns=36,nt=11,thick=.018,bone='ForeL',close=True,ends=('b',),edge=turned(.018))
    for a in(-PI/2,PI/2):
        q=np.stack([np.full(14,a+.18*(1 if a>0 else -1)),np.linspace(.17,.56,14)],1);rib(m,AF,q,.016,.006,bone='ForeL',taper=.12)
    for a in(R(150),R(-150)):
        q=np.stack([np.full(18,a)-np.sign(a)*.25*np.linspace(0,1,18)**2,np.linspace(.17,.56,18)],1);rib(m,AF,q,.024,.010,bone='ForeL',taper=.35)
    for v in(.27,.40):strap(m,AF,R(-55),v,.12,.040,'ForeL',lift=0)
    # Elbow: a cop on a hinge, a hoop above and below that slide out as it closes, a round guard on each pin.
    C=Guard(ELBOW,EO,ET,EH,.222,.014,.080)
    hh=curve([0,.12,.40,.72,1],[.190,.158,.130,.092,.062]);dom=lambda s,t:np.stack([mix(R(-88),R(88),s),mix(-1,1,t)*hh(np.abs(2*s-1))],-1)
    p=plate(m,C,dom,ns=33,nt=13,thick=.020,bone='ElbowL',edge=plain(.020));border(m,p.loops[0],w=.030,h=.009,r=.011,bone='ElbowL')
    for a in(-1,1):
        for e in(-1,1):rib(m,C,np.stack([np.linspace(R(16),R(66),14)*a,e*np.linspace(.012,.050,14)],1),.018,.008,bone='ElbowL',taper=.5)
    for Sx,v0,v1,b in((AU,.490,.655,'ArmL'),(AF,.048,.195,'ForeL')):
        o=PI;dom=lambda s,t,v0=v0,v1=v1:np.stack([mix(o-R(98),o+R(98),s),mix(v0,v1,t)],-1)
        q=plate(m,Shift(Sx,.014),dom,ns=26,nt=4,thick=.015,bone={b:.5,'ElbowL':.5},edge=turned(.015,.006))
    for s in(1,-1):
        r=.112 if s>0 else .090;disc(m,ELBOW+EH*s*(.246),EH*s,-ET,r,'ElbowL',lobes=8 if s>0 else 0,dish=.022,ring=.020,seg=40 if s>0 else 20)

# ================================================================ hands
HX,HY,HZ,HF=hand()
def H(x,y,z):return GRASP+HX*np.asarray(x,float)[...,None]+HY*np.asarray(y,float)[...,None]+HZ*np.asarray(z,float)[...,None]
def h1(x,y,z):return GRASP+HX*x+HY*y+HZ*z
WR=v3(np.dot(WRIST-GRASP,HX),np.dot(WRIST-GRASP,HY),np.dot(WRIST-GRASP,HZ))      # the wrist in the hand's own frame
KNUCKLE=(.030,.098);BENDS=((.118,.020),(.065,-.078),(-.028,-.098))        # knuckle, second joint, third, tip (out, up) round a 58 mm handle
FINGERS=((.112,.98,'A'),(.037,1.02,'A'),(-.038,.99,'B'),(-.111,.90,'B'))  # place along the handle, size, which bones
THUMB=((-.130,.060,.048),(-.090,.156,-.030),(-.014,.192,-.106),(.058,.184,-.116))
def finger(m,y,k,g):
    pts=[KNUCKLE]+list(BENDS);P=[]
    for i,(x,z) in enumerate(pts):
        d=math.hypot(x,z);P.append(h1(x*(1+(k-1)*.5),y,z*(1+(k-1)*.5)))
    bone=['Fing%s1L'%g,'Fing%s2L'%g,'Fing%s2L'%g];r=[.0325*k,.0305*k,.0285*k,.024*k]
    for i in range(3):
        a,b=P[i],P[i+1];d=unit(b-a);back=np.cross(HY,d);back=back if np.dot(back,(a+b)/2-GRASP)>0 else -back
        ax=np.linalg.norm(b-a)
        lathe(m,a,d,[(0,-r[i]*.98),(r[i]*.7,-r[i]*.7),(r[i],0),(r[i+1],ax)]+([(r[i+1]*.72,ax+r[i+1]*.7),(0,ax+r[i+1])] if i<2 else [(r[i+1]*.80,ax+r[i+1]*.34),(r[i+1]*.42,ax+r[i+1]*.56),(0,ax+r[i+1]*.62)]),seg=8,bone=bone[i],mat='Leather',wear=0)
        S=Tube(a,b,back,const(r[i]+.0075) if i<2 else curve([0,ax,ax+.03],[r[i]+.0075,r[i+1]+.007,.010]),const(r[i]+.0045) if i<2 else curve([0,ax,ax+.03],[r[i]+.0045,r[i+1]+.0060,.008]),pw=2.3)
        e=[(.003,-.0015),(.004,-.008)]
        def shell(v0,v1,l,tip=0):
            plate(m,Shift(S,l),lambda s,t:np.stack([mix(R(-98),R(98),s)*(1-.35*tip*t**3),mix(v0,v1,t)],-1),ns=9,nt=4,thick=.008,bone=bone[i],edge=e,inner=False,edges=.08)
        if i==0:shell(-.012,ax*.52,.004);shell(ax*.42,ax*.86,0)
        elif i==1:shell(ax*.12,ax*.90,0)
        else:shell(ax*.10,ax+.026,0,1)
        if i<2:
            # A small cop over the joint.
            j=b;n=unit(back+np.cross(HY,unit(P[i+2]-b))*(1 if np.dot(np.cross(HY,unit(P[i+2]-b)),back)>0 else -1))
            K=Cop(j,n,unit(np.cross(HY,n)),HY,r[i+1]+.012,r[i+1]+.012,r[i+1]+.0045,crest=.30 if i==0 else .12,wide=(.7,.7))
            plate(m,K,rect(R(-72),R(72),R(-58),R(58),round_=.6),ns=9,nt=7,thick=.007,bone=bone[i+1],edge=e,inner=False,edges=.08)
def handL(m):
    g='HandL'
    # The glove: palm, the two pads that close on the handle, and the thumb's root.
    # It turns with the plates that lie over it, a third and then two thirds of the way, so that it stays under them.
    turn=curve([-.055,-.02,.02,.06,.10,.15],[.12,.36,.64,.72,.90,1]);a=h1(*WR);b=h1(.034,0,.094);P=Tube(a,b,-HZ,curve([0,.07,.15,.23],[.082,.088,.128,.150]),curve([0,.08,.16,.23],[.075,.060,.042,.040]),curve([0,.09,.23],[.046,.038,.038]),pw=2.6)
    n=np.linalg.norm(b-a);plate(m,P,lambda s,t:np.stack([-PI+2*PI*s,mix(-.03,n,t)],-1),ns=20,nt=10,thick=.01,bone=lambda Q:(lambda k:dict(HandL=k,CuffL=1-k))(turn(np.sum((Q-a)*P.ax,-1))),close=True,mat='Leather',inner=False,edge=[(.0,-.01),(-.04,-.02)],under='Leather')
    # The heel of the hand is one pad across the palm; it runs into the ball of the thumb.
    limb(m,[h1(-.080,-.118,.070),h1(-.092,-.100,.040),h1(-.100,-.055,.020),h1(-.104,.005,.020),h1(-.112,.056,.024),h1(-.114,.088,.020)],curve([0,.035,.08,.15,.21,.26],[.018,.042,.053,.052,.046,.020]),lambda L:{g:np.ones(len(L))},mat='Leather',seg=24,step=.012)
    for y,k,s in FINGERS:finger(m,y,k,s)
    T_=[h1(*p) for p in THUMB];r=[.050,.043,.034,.026];bone=['HandL','Thumb1L','Thumb2L'];e=[(.003,-.0015),(.004,-.008)]
    for i in range(3):
        a_,b_=T_[i],T_[i+1];d=unit(b_-a_);ax=np.linalg.norm(b_-a_);mid=(a_+b_)/2-GRASP;out=unit(mid-HY*np.dot(mid,HY)*.35)
        if i:lathe(m,a_,d,[(0,-r[i]*.95),(r[i]*.7,-r[i]*.7),(r[i],0),(r[i+1],ax)]+([(r[i+1]*.72,ax+r[i+1]*.7),(0,ax+r[i+1])] if i<2 else [(r[i+1]*.80,ax+r[i+1]*.34),(r[i+1]*.42,ax+r[i+1]*.56),(0,ax+r[i+1]*.62)]),seg=9,bone=bone[i],mat='Leather',wear=0)
        else:
            # The ball of the thumb grows out of the palm.
            limb(m,[h1(-.122,.016,.040),h1(-.124,.066,.014),h1(-.106,.118,-.008),b_,b_+d*.030],curve([0,.05,.10,.16,ax+.06,ax+.095],[.030,.048,.050,.046,.036,.012]),lambda L:{g:np.ones(len(L))},mat='Leather',seg=22,step=.012)
        S=Tube(a_,b_,out,curve([0,ax*.45,ax],[.073,.074,.053]),curve([0,ax*.45,ax],[.076,.077,.055]),pw=2.2) if i==0 else Tube(a_,b_,out,curve([0,ax,ax+.03],[r[i]+.008,r[i+1]+.008,.010 if i==2 else r[i+1]+.008]),curve([0,ax,ax+.03],[r[i]+.010,r[i+1]+.010,.008 if i==2 else r[i+1]+.010]),pw=2.2)
        plate(m,S,rect(R(-102),R(102),.004,ax*.95,round_=.62) if i==0 else (lambda s,t,i=i,ax=ax:np.stack([mix(R(-100),R(100),s)*(1-.35*(i==2)*t**3),mix(ax*.10,ax*.92 if i<2 else ax+.024,t)],-1)),ns=13 if i==0 else 9,nt=9 if i==0 else 5,thick=.008,bone=bone[i],edge=e+([(-.004,-.034)] if i==0 else []),inner=False,edges=.08)
        if i<2:
            K=Cop(b_,unit(out+unit(T_[i+1]-T_[i]-(T_[i+2]-T_[i+1]))*.8),d,unit(np.cross(out,d)),r[i+1]+.012,r[i+1]+.012,r[i+1]+.008,crest=.14,wide=(.7,.7));plate(m,K,rect(R(-66),R(66),R(-50),R(50),round_=.6),ns=9,nt=7,thick=.007,bone=bone[i+1],edge=e,inner=False,edges=.08)
    # The back of the hand: one plate, a knuckle plate with four crests, two hoops at the wrist.
    def back(a,b):
        a=np.asarray(a,float);b=np.asarray(b,float);k=np.clip(b,-.4,1.2)
        yw=WR[1]+a*.122;yk=a*.158;y=mix(yw,yk,smooth(k)*.6+k*.4);x=mix(WR[0],.036,k)-.020*np.abs(a)**2.2*k
        z=mix(WR[2]+.090,.148,np.clip(k,-.4,1))+.016*np.sin(np.clip(k,0,1)*PI)-(.070+.020*(1-k))*np.abs(a)**2.6;return H(x,y,z)
    B=Func(back,(.05,.5),HZ);e=turned(.014,.005)
    p=plate(m,B,lambda s,t:np.stack([mix(-1.0,1.0,s),mix(.20+.03*(2*s-1)**2,.83,t)],-1),ns=19,nt=9,thick=.012,bone=g,edge=e,lip=.02)
    rib(m,B,np.stack([np.zeros(14),np.linspace(.26,.76,14)],1),.020,.009,bone=g,taper=.4)
    for s in(-1,1):rib(m,B,np.stack([s*np.linspace(.22,.62,14),np.linspace(.26,.76,14)],1),.014,.007,bone=g,taper=.4)
    K=Func(lambda a,b:back(a,b)+HZ*(.012+.022*np.abs(np.cos(np.asarray(a,float)*2*PI))**1.0*smooth((np.asarray(b,float)-.66)/.25))[...,None],(.05,.9),HZ)
    p=plate(m,K,lambda s,t:np.stack([mix(-1.02,1.02,s),mix(.74,1.02+.05*np.abs(np.cos((2*s-1)*2*PI)),t)],-1),ns=33,nt=7,thick=.012,bone=g,edge=plain(.012),lip=.02)
    border(m,p.loops[0],w=.011,h=.003,r=.0055,bone=g,groove=False)
    for y in(-.75,-.25,.25,.75):
        q=K.pt(A([y]),A([.90]))[0];nn=K.n(A([y]),A([.90]))[0];rivet(m,q,nn,.013,.9,bone=g)
    for i,(b0,b1,l,k) in enumerate(((-.03,.27,-.011,.66),(-.24,.06,-.021,.33))):
        plate(m,Shift(B,l),lambda s,t:np.stack([mix(-1.05,1.05,s),mix(b0,b1,t)],-1),ns=15,nt=4,thick=.011,bone=wrist,edge=turned(.011,.005),lip=.02)
    # The cuff: a bell over the vambrace, its rim drawn to a point on the back of the arm.
    az=lambda n_:math.atan2(np.dot(n_,AF.side),np.dot(n_,AF.fr));mid=az(HZ)
    r_=curve([.44,.50,.56,.63,.70,.765],[.232,.212,.188,.158,.138,.130]);C=Tube(ELBOW,WRIST,FOREFRONT,r_,r_,pw=2.0)
    p=plate(m,C,lambda s,t:(lambda u:np.stack([u,mix(.505-.055*np.exp(-np.abs((u-mid)/.55)**1.7),.765,t)],-1))(mid-PI+2*PI*s),ns=41,nt=11,thick=.016,bone='CuffL',close=True,ends=('b','t'),edge=plain(.016))
    border(m,p.loops[0],w=.040,h=.010,r=.011,bone='CuffL');border(m,p.loops[1],w=.018,h=.006,r=.008,bone='CuffL',groove=False)
    for d in(-1.15,-.58,0,.58,1.15):
        rib(m,C,np.stack([mid+d*np.linspace(1,.75,16),np.linspace(.535,.735,16)],1),.020,.009,bone='CuffL',taper=.4)

# ================================================================ hips and legs
def hips(m):
    u=lambda s:-PI+2*PI*s
    # Two bell-shaped hoops under the belt; the lower one is cut up over each thigh.
    arch=lambda s:.055*(np.exp(-((np.abs(u(s))-R(38))/R(24))**2))
    for i,(zb,zt) in enumerate(((3.005,3.19),(2.90,3.06))):
        F=Shift(W0,lambda a,b,zb=zb,zt=zt,i=i:-.012*i+.046*(1-smooth((b-zb)/(zt-zb))))
        p=plate(m,F,lambda s,t:np.stack([u(s),mix(zb+arch(s)*i,zt,t)],-1),ns=60,nt=5,thick=.020,bone='Root',close=True,ends=('b',),edge=turned(.020) if i==0 else plain(.020))
        if i:border(m,p.loops[0],w=.036,h=.009,r=.011,bone='Root',groove=False)
    # The belt, its gilded plaques and the great buckle.
    B=Shift(W0,.028);dv=.053;z0=3.176
    plate(m,B,lambda s,t:np.stack([u(s),mix(z0-dv,z0+dv,t)],-1),ns=56,nt=3,thick=.018,mat='Leather',bone='Root',close=True,ends=('b','t'),edge=turned(.018,.006),inner=False)
    for a in range(28,360-27,19):
        a=R(a-360 if a>180 else a);o=on(Shift(W0,.028),a,z0,(1,0,0) if abs(a)<PI/2 else (-1,0,0),0)
        q=[(-.040,-.040),(.040,-.040),(.040,.040),(-.040,.040)];crisp(m,bevel2(q,.012),o,.009,.010,bone='Root')
        q=[(0,-.029),(.021,0),(0,.029),(-.021,0)];stone(m,q,lambda x,y,h,o=o:o(x,y,np.asarray(h)+.010),(0,0),.013,bone='Root')
    o=on(Shift(W0,.046),0,z0-.005,(1,0,0),0)
    sh=mirror2([(0,-.132),(.058,-.100),(.116,-.068),(.132,-.010),(.118,.062),(.074,.080),(.040,.072),(0,.108)])
    o0=o;o=lambda x,y,h:o0(x,y,np.asarray(h,float)+.050*smooth((-np.asarray(y,float)-.02)/.10))
    sh=spline(sh,True,56,corners=(0,6,7,8));pierced(m,[sh],lambda x,y,h:o(x,y,np.asarray(h)+.018),w=.011,h=.018,thick=.048,step=.030,bone='Root',mat='Gold',back=None)
    o1=lambda x,y,h:o(x,y,np.asarray(h)+.018);pierced(m,[inset(sh,.030)],lambda x,y,h:o1(x,y,np.asarray(h)+.008),w=.007,h=.008,thick=.010,step=.030,bone='Root',mat='Gold',back=None)
    q=[(0,-.074),(.048,0),(0,.074),(-.048,0)];stone(m,q,lambda x,y,h:o(x,y,np.asarray(h)+.024),(0,0),.030,bone='Root')
    for x,y in((.074,.036),(-.074,.036),(.070,-.052),(-.070,-.052)):
        P=o(A([x]),A([y]),A([.024]));Q=o(A([x]),A([y]),A([.034]));rivet(m,P[0],Q[0]-P[0],.010,bone='Root')
    # Mail hangs from under it all, between and over the thighs.
    K=Tube((0,0,3.15),(0,0,2.0),(0,-1,0),curve([0,.2,.5,.9],[.665,.665,.650,.655]),curve([0,.2,.5,.9],[.490,.425,.335,.300]),curve([0,.2,.5,.9],[.470,.430,.370,.340]),pw=2.7)
    def w(P):
        l=smooth((P[:,0]+.11)/.22);a=thigh(P);b=thigh(P*v3(-1,1,1));return dict(Root=a['Root']*l+b['Root']*(1-l),TassetL=a['TassetL']*l,ThighL=a['ThighL']*l,TassetR=b['TassetL']*(1-l),ThighR=b['ThighL']*(1-l))
    plate(m,K,lambda s,t:np.stack([u(s),mix(0,.80+.05*np.cos(u(s)*2),t)],-1),ns=48,nt=12,thick=.012,mat='Mail',bone=w,close=True,ends=('b','t'),edge=[(.004,-.004),(.0,-.012)],inner=False,under='Mail')
def crowned(k,o=(0,0),fine=1):
    """His mark, k metres to a metre: a band, and a crown of five points standing on it."""
    b=resample(A([(-.232,.0),(.232,.0),(.243,.058),(-.243,.058),(-.232,.0)]),int(40*fine))[:-1]
    c=mirror2([(0,.085),(.232,.085),(.300,.325),(.218,.228),(.186,.186),(.150,.230),(.124,.352),(.092,.230),(.066,.190),(.040,.245),(0,.470)]);c=spline(c,True,int(120*fine),corners=(1,2,4,6,8,10,12,14,16,18,19));return[b*k+A(o),c*k+A(o)]
def bevel2(q,c):
    """Cut the corners off a flat shape."""
    q=A(q,float);n=len(q);out=[]
    for i in range(n):
        a=q[i]-q[i-1];b=q[(i+1)%n]-q[i];out+=[q[i]-a/np.linalg.norm(a)*c,q[i]+b/np.linalg.norm(b)*c]
    return A(out)
def shrink(p,d):
    p=A(p,float);t=unit(np.roll(p,-1,0)-np.roll(p,1,0));return p+np.stack([-t[:,1],t[:,0]],1)*d
SHD=unit(ANKLE-KNEE);THL=float(np.linalg.norm(KNEE-HIP));SHL=float(np.linalg.norm(ANKLE-KNEE))
TH=Tube(HIP,KNEE,(0,-1,0),curve([0,.2,.5,.8,1.0,1.25],[.300,.312,.290,.254,.226,.196]),curve([0,.2,.5,.8,1.0,1.25],[.300,.316,.298,.260,.228,.194]),pw=2.0,ridge=curve([0,.5,1.25],[0,.016,.010]),span=.5)
SH=Tube(KNEE,ANKLE,(0,-1,0),curve([0,.12,.30,.50,.80,1.10,1.30,1.47],[.194,.212,.232,.226,.192,.160,.150,.156]),curve([0,.12,.30,.50,.80,1.10,1.30,1.47],[.186,.192,.198,.192,.170,.148,.142,.154]),
 curve([0,.12,.30,.50,.80,1.10,1.30,1.47],[.186,.226,.272,.268,.208,.164,.154,.166]),pw=2.0,ridge=curve([0,.2,.8,1.3,1.47],[.0,.034,.034,.018,0]),span=.62)
KH=unit(v3(.991,0,.133));KT=unit(THD+SHD);KT=unit(KT-KH*np.dot(KT,KH));KO=np.cross(KT,KH);KO=KO if KO[1]<0 else -KO
def leg(m):
    L1=THL;L2=THL+SHL
    def w(L):
        a=1-smooth((L+.04)/.17);c=smooth((L-.13)/.25);f=smooth((L-L1+.13)/.26);g=smooth((L-L2+.08)/.10);return dict(Root=a,TassetL=1-a-c,ThighL=c*(1-f),ShinL=c*f*(1-g),FootL=c*f*g)
    limb(m,[HIP+v3(0,0,.03),KNEE,ANKLE,ANKLE-v3(0,0,.12)],curve([0,.3,.8,L1-.1,L1,L1+.12,L1+.4,L1+.9,L2-.1,L2+.1],[.28,.285,.236,.190,.174,.186,.190,.150,.126,.115]),w,seg=16)
    # Cuisse.
    out=lambda s:2*s-1
    p=plate(m,TH,lambda s,t:np.stack([mix(R(-122),R(122),s),mix(.44-.07*out(s)+.05*out(s)**2,1.12-.10*np.abs(out(s))**3,t)],-1),ns=33,nt=13,thick=.020,bone='ThighL',edge=turned(.020))
    for a in(-34,34):rib(m,TH,np.stack([np.full(20,R(a))*np.linspace(1.15,.55,20),np.linspace(.47,1.06,20)],1),.022,.010,bone='ThighL',taper=.3)
    for v in(.62,.86):strap(m,TH,R(180),v,.46,.050,'ThighL',lift=-.012)
    # Knee. Two hoops above and two below slide from under the cop as it bends.
    for Sx,v0,v1,l,wt,sg in((TH,.985,1.130,.012,{'ThighL':.67,'KneeL':.33},-1),(TH,1.050,1.225,.027,{'ThighL':.33,'KneeL':.67},-1),(SH,.215,.345,.012,{'ShinL':.67,'KneeL':.33},1),(SH,.085,.255,.027,{'ShinL':.33,'KneeL':.67},1)):
        pt=lambda s:.042*np.exp(-np.abs(out(s)/.30)**1.5)
        dom=(lambda s,t,v0=v0,v1=v1:np.stack([mix(R(-112),R(112),s),mix(v0-pt(s)+.03*out(s)**4,v1,t)],-1)) if sg<0 else (lambda s,t,v0=v0,v1=v1:np.stack([mix(R(-112),R(112),s),mix(v0,v1+pt(s)-.03*out(s)**4,t)],-1))
        q=plate(m,Shift(Sx,l),dom,ns=31,nt=4,thick=.016,bone=wt,edge=turned(.016,.006))
        for a in(-94,94):
            e=Shift(Sx,l);vv=mix(v0,v1,.5);P=e.pt(A([R(a)]),A([vv]))[0];N_=e.n(A([R(a)]),A([vv]))[0];rivet(m,P,N_,.013,bone=wt)
    C=Guard(KNEE,KO,KT,KH,.246,.014,.050)
    hh=curve([0,.10,.38,.72,1],[.215,.178,.146,.100,.070]);dom=lambda s,t:np.stack([mix(R(-88),R(88),s),mix(-1,1,t)*hh(np.abs(out(s)))-.012*(1-np.abs(out(s)))],-1)
    p=plate(m,C,dom,ns=37,nt=15,thick=.022,bone='KneeL',edge=plain(.022));border(m,p.loops[0],w=.034,h=.010,r=.012,bone='KneeL')
    # The reinforce, a second plate riveted over the first, and the king's mark raised on it: a crown over a stone.
    X=Shift(C,.018);sh=mirror2([(0,-.172),(.052,-.128),(.098,-.060),(.110,.018),(.090,.088),(.046,.112),(0,.150)]);sh=spline(sh,True,44,corners=(0,6))
    o=on(X,0.,0.,KH,0);o_=on(Shift(C,.003),0.,0.,KH,0)
    crisp(m,sh,o_,.010,.015,step=.028,thick=.006,bone='KneeL',mat='Steel')
    for p in crowned(.215,(0,.004),.5):crisp(m,p,o,.0035,.010,step=.03,thick=.003,bone='KneeL')
    stone(m,[(0,-.130),(.036,-.066),(0,-.002),(-.036,-.066)],o,(0,-.066),.022,bone='KneeL')
    for x,y in((.078,.050),(-.078,.050),(.070,-.066),(-.070,-.066)):
        P=o(A([x]),A([y]),A([0.]));Q=o(A([x]),A([y]),A([.01]));rivet(m,P[0],Q[0]-P[0],.011,bone='KneeL')
    for s in(1,-1):disc(m,KNEE+KH*s*.270,KH*s,-KT,.122 if s>0 else .098,'KneeL',lobes=8 if s>0 else 0,dish=.024,ring=.022,seg=40 if s>0 else 20)
    # Greave: two shells, a keel down the shin, hinges outside and buckles within.
    u=lambda s:-PI+2*PI*s
    p=plate(m,SH,lambda s,t:np.stack([u(s),mix(.215+.05*np.exp(-((np.abs(u(s))-PI)/.9)**2),1.315+.035*np.exp(-(u(s)/.7)**2),t)],-1),ns=45,nt=17,thick=.020,bone='ShinL',close=True,ends=('b','t'),edge=plain(.020))
    border(m,p.loops[1],w=.044,h=.010,r=.012,bone='ShinL');border(m,p.loops[0],w=.020,h=.006,r=.009,bone='ShinL',groove=False,mat='Steel')
    for a in(-PI/2,PI/2):rib(m,SH,np.stack([np.full(22,a),np.linspace(.30,1.26,22)],1),.016,.007,bone='ShinL',taper=.06)
    for a in(-24,24):rib(m,SH,np.stack([R(a)*np.linspace(1.6,.7,22),np.linspace(.36,1.20,22)],1),.024,.010,bone='ShinL',taper=.35)
    for v in(.48,.86,1.16):
        P=SH.pt(A([PI/2]),A([v]))[0];N_=SH.n(A([PI/2]),A([v]))[0];ax=SHD
        for k in(-1,0,1):lathe(m,P+N_*.010+ax*(k*.030-.0145),ax,[(0,0),(.013,0),(.013,.029),(0,.029)],seg=8,bone='ShinL')
        q=on(SH,PI/2,v,(0,-1,0),0)
        forged(m,[bevel2([(-.052,-.034),(.052,-.034),(.052,.034),(-.052,.034)],.014)],q,chamfer(.006,.007),step=.03,thick=.004,bone='ShinL')
    for v in(.52,.90):strap(m,SH,R(-112),v,.13,.044,'ShinL')
FDIR=unit(v3(BALL[0]-ANKLE[0],BALL[1]-ANKLE[1],0));FSIDE=unit(v3(-FDIR[1],FDIR[0],0));FBASE=v3(ANKLE[0],ANKLE[1],0)
FH=curve([-.32,-.24,-.12,0,.10,.20,.30,.42,.55,.66,.73,.765],[.26,.34,.40,.40,.355,.292,.236,.184,.150,.124,.098,.075])
FW=lambda v:np.where(v<-.09,.172*np.sqrt(np.clip(1-((-.09-v)/.235)**2,0,1)),np.where(v<.42,curve([-.09,.05,.20,.32,.42],[.172,.172,.184,.206,.216])(v),.216*np.clip(1-(np.clip(v-.42,0,1)/.390)**2.2,0,1)**.60))
class Boot(Surface):
    """The top of the foot. u 0 along the ridge, 90 degrees either side at the sole; v from the heel to the toe."""
    def __init__(s,lift=0):s.l=lift;s.face(0.,.2,(0,0,1))
    def pt(s,u,v):
        u=np.asarray(u,float);v=np.asarray(v,float);c=np.cos(u);n=np.sin(u);w=FW(v)+s.l;h=FH(v)-.045+s.l
        h=h*np.sqrt(np.clip(1-(np.clip(v-.60,0,1)/.206)**2,0,1));x=w*np.sign(n)*np.abs(n)**.86;z=.045+h*np.sign(c)*np.abs(c)**.80;k=np.clip(1-np.sqrt(x*x+.0002)/(np.maximum(w,.02)*.5),0,1);z=z+.016*k*np.clip(c,0,1)*(1-smooth((v-.62)/.15))
        return FBASE+FDIR*v[...,None]+FSIDE*(x+.018*smooth((v-.2)/.3))[...,None]+v3(0,0,1)*z[...,None]
def foot(m):
    B=Boot();e=turned(.014,.006);W=R(89)
    def lm(v0,v1,l,bone,point=.03,ns=21,nt=4,**k):
        return plate(m,Shift(B,l),lambda s,t:np.stack([mix(-W,W,s),mix(v0(s) if callable(v0) else v0,v1+point*np.exp(-np.abs((2*s-1)/.45)**1.6),t)],-1),ns=ns,nt=nt,thick=.014,bone=bone,edge=k.pop('edge',e),**k)
    # Heel, then hoops from the ankle to the ball of the foot, then the toe.
    kz=curve([.04,.09,.16,.24,.35],[1.045,1.075,1.02,.91,.80]);Hc=Func(lambda a,z:FBASE+FDIR*(-.09-np.where(np.cos(a)>0,.243,.30)*np.cos(a)*kz(z))[...,None]+FSIDE*(.180*np.sin(a)*kz(z))[...,None]+v3(0,0,1)*np.asarray(z,float)[...,None],(0.,.15),-FDIR)
    h=plate(m,Hc,lambda s,t:np.stack([mix(R(-112),R(112),s),mix(.052,.345-.095*np.abs(2*s-1)**2.2,t)],-1),ns=31,nt=8,thick=.014,bone='FootL',edge=plain(.014));border(m,h.loops[0],w=.022,h=.006,r=.008,bone='FootL',groove=False,mat='Steel')
    for s in(1,-1):rib(m,Hc,np.stack([np.linspace(s*R(18),s*R(46),14),np.linspace(.075,.225,14)],1),.016,.007,bone='FootL',taper=.4)
    # The shoe opens over the ankle and is closed down its sides: the leg goes in at the opening, not through a plate. A rolled rim runs round it.
    op=curve([0,20,33,46,55,60,64,89],[.142,.132,.110,.080,.040,-.010,-.075,-.075]);n1=45
    h=lm(lambda s:op(np.abs(2*s-1)*89),.165,.040,instep,ns=n1)
    L=h.loops[0];per=np.cumsum(np.linalg.norm(np.diff(np.concatenate([L.P,L.P[:1]]),axis=0),axis=1));border(m,part_of(L,.002,per[n1]/per[-1]-.002,60),w=.022,h=.006,r=.008,bone=instep,groove=False,mat='Steel')
    lm(lambda s:np.maximum(op(np.abs(2*s-1)*89)+.012,.075),.245,.030,instep,ns=31);lm(.180,.335,.020,'FootL');lm(.275,.425,.010,'FootL')
    lm(.365,.505,-.002,{'FootL':.5,'ToeL':.5},point=.02)
    t=plate(m,Shift(B,.010),lambda s,t:np.stack([mix(-W,W,s),mix(.470-.045*np.exp(-np.abs((2*s-1)/.40)**1.6),.8055,1-(1-t)**1.35)],-1),ns=25,nt=14,thick=.010,bone='ToeL',edge=turned(.010,.004),lip=.02)
    L=t.loops[0];k=len(L.u);per=np.cumsum(np.linalg.norm(np.diff(np.concatenate([L.P,L.P[:1]]),axis=0),axis=1));q=per[26-1]/per[-1];border(m,part_of(L,.002,q-.002,34),w=.028,h=.007,r=.009,bone='ToeL',groove=False)
    for a in(-1,1):rib(m,Shift(B,.010),np.stack([a*np.linspace(R(30),R(16),14),np.linspace(.50,.70,14)],1),.016,.007,bone='ToeL',taper=.4)
    # Mail from under the greave down into the shoe, all the way round: it closes the heel when he leans on the foot, and when he kneels.
    a=-PI+2*PI*np.arange(28)/28;c=np.cos(a);n_=np.sin(a)      # 0 at the heel
    low=FBASE+FDIR*(-.09-np.where(c>0,.180,.190)*c)[:,None]+FSIDE*(.136*n_)[:,None]+v3(0,0,1)*(.305-.095*np.clip(np.abs(a)/R(112),0,1)**2.2)[:,None]
    d=FSIDE*n_[:,None]-FDIR*c[:,None];d=unit(d-SHD*(d@SHD)[:,None]);top=ANKLE-SHD*.205+d*.135
    q=np.linspace(0,1,8);Q=np.stack([mix(low,top,k)+d*.014*np.sin(PI*k) for k in q]);g=np.repeat(smooth((q-.1)/.8),28)
    m.new();I=m.verts(Q.reshape(-1,3),lambda _:dict(FootL=1-g,ShinL=g)).reshape(Q.shape[:2]);f=np.cross(Q[0,1]-Q[0,0],Q[1,0]-Q[0,0]);m.sheet(I,metric(Q),'Mail',True,np.dot(f,d[0])<0)
    # The sole.
    v=np.concatenate([np.linspace(-.322,-.10,9),np.linspace(-.04,.42,8),np.append(.48+.3295*np.sin(np.linspace(0,.985,15)*PI/2),.8099)]);w=np.maximum(FW(v),.0)+.022*np.where(v>.7,np.sqrt(np.clip(1-((v-.7)/.1125)**2,0,1)),1);m.new()
    P=FBASE+FDIR*(v*1.012+.012*smooth((v-.6)/.2))[:,None];off=.018*smooth((v-.2)/.3);R_=[]
    for z,k in((.056,.90),(.050,1.0),(.012,1.0),(.0,.93)):
        a=P+FSIDE*(w*k+off)[:,None]+v3(0,0,z);b=P-FSIDE*(w*k-off)[:,None]+v3(0,0,z);R_.append(np.concatenate([a,b[::-1]]))
    R_=np.stack(R_);wt=lambda Q:(lambda k:dict(FootL=1-k,ToeL=k))(smooth((np.sum((Q-FBASE)*FDIR,-1)-.36)/.12))
    I=m.verts(R_.reshape(-1,3),wt,0,.6).reshape(R_.shape[:2]);m.sheet(I,metric(R_),'Leather',True,False)
    n=len(v);bot=I[-1];top=I[0]
    for ring,fl in((bot,False),(top,True)):
        F=[(ring[i],ring[i+1],ring[2*n-2-i],ring[2*n-1-i]) for i in range(n-1)];F=[f[::-1] for f in F] if not fl else F
        m.faces(F,np.zeros((len(F),4,2)),'Leather')
def tasset(m):
    """Three hoops and a long plate, each lying over the one above it, so a rising thigh gathers them up outside each other.
    The long plate clears belt and hoops until the knee is almost at his chest."""
    S=Tube(HIP+v3(.012,-.02,.10),KNEE+v3(.01,-.01,.0),(0,-1,0),curve([0,.10,.24,.385,.5,.9],[.292,.314,.324,.316,.303,.290]),curve([0,.10,.24,.385,.5,.9],[.310,.330,.338,.322,.303,.290]),pw=2.0,ridge=curve([0,.9],[.018,.018]),span=.5)
    mid=R(16);o=lambda s:np.abs(2*s-1)
    for i,(t0,t1,w) in enumerate(((.02,.345,78),(.272,.455,77),(.388,.570,75),(.508,.850,71))):
        F=Shift(S,.017*i);w=R(w);last=i==3
        top=(lambda s,t0=t0:t0+.022*o(s)**2+.030*o(s)**7) if i else (lambda s,t0=t0:np.full(np.shape(s),t0))
        low=(lambda s,t1=t1:t1+.022*np.exp(-(o(s)/.42)**1.6)-.040*o(s)**7) if not last else (lambda s,t1=t1:t1+.082*np.exp(-(o(s)/.40)**1.5)-.050*o(s)**5)
        p=plate(m,F,lambda s,t:np.stack([mix(mid-w,mid+w,s),mix(low(s),top(s),t)],-1),ns=31,nt=11 if last else 6,thick=.014,bone='ThighL' if last else thigh,edge=plain(.014) if last else turned(.014,.006))
        if last:border(m,p.loops[0],w=.036,h=.009,r=.011,bone='ThighL')
        if i:
            for a in(-.86,.86):
                P=F.pt(A([mid+w*a]),A([t0+(.075 if last else .062)]));N_=F.n(A([mid+w*a]),A([t0+(.075 if last else .062)]));rivet(m,P[0],N_[0],.013,bone='ThighL' if last else thigh)

GROUPS=dict(torso=(torso,'B'),heart=(heart,'B'),collar=(collar,'B'),pauldron=(pauldron,'L'),arm=(arm,'L'),hand=(handL,'L'),hips=(hips,'B'),leg=(leg,'L'),foot=(foot,'L'),tasset=(tasset,'L'))

PARTS={};BIGGER={}          # what is drawn at one size and worn a little larger: name -> (how much, about what point)
def part(name):
    """A mesh of its own, for what is lit, hidden or moved apart from the harness."""
    if name not in PARTS:PARTS[name]=Piece(name)
    return PARTS[name]
def make(names=None,arm=None,skip=()):
    """Everything as finished Blender meshes. Limbs are made on his left and mirrored."""
    PARTS.clear();body=part('Harness');left=Piece('Left')
    for n,(f,where) in GROUPS.items():
        if (names is None or n in names) and n not in skip:
            had={id(p):len(p.V) for p in[left,*PARTS.values()]};f(left if where=='L' else body if where=='B' else part(where))
            if n in BIGGER:
                k,o=BIGGER[n]
                for p in[left,*PARTS.values()]:
                    for i in range(had.get(id(p),0),len(p.V)):p.V[i]=o+(p.V[i]-o)*k
    if left.N:join(body,left);mirrored(body,left)
    return [build(p,arm) for p in PARTS.values() if p.N]
