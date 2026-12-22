# The Last Sovereign's helm and crown. The face is one plate with the eyes and breaths cut through it, hung on a skull that
# ends in two hoops at the nape; the jaw closes over the throat from below. The crown is a band and ten gilded blades.
from armour import *
EYE=5.092                                  # height of the eyes at the nose
ZC=5.29;DOME=.215                          # the skull's sides end here and its dome begins
ZZ=[4.60,4.70,4.80,4.90,5.00,5.10,5.20,5.29]
hw=curve(ZZ,[.216,.228,.242,.262,.288,.306,.307,.293])
hf=curve(ZZ,[.262,.283,.302,.316,.324,.326,.322,.308])
hb=curve(ZZ,[.226,.230,.238,.262,.308,.346,.356,.342])
kf=curve([4.60,4.70,4.80,4.90,4.965,5.04,5.12,5.22,5.29],[.012,.034,.066,.096,.104,.080,.056,.050,.046])
# The eyes climb steeply from the nose: whoever faces him stands a man's height lower, and from there the curve of the
# helm takes most of the slant away again.
SLANT=curve([0,.10,.22,.40,.60,.80,1.0,1.2,1.36,1.6],[0,.007,.026,.060,.092,.113,.125,.131,.134,.136])
def slit(u):return EYE-.012+SLANT(np.abs(u))
class Skull(Surface):
    """u round the head (0 the nose), v its height, and past ZC along the dome to the crown of the head."""
    def __init__(s,plain=False):s.plain=plain;s.face(0.3,5.0,(0,-1,0))
    def pt(s,u,v):
        u=np.asarray(u,float);v=np.asarray(v,float);a=np.clip((v-ZC)/DOME,0,PI/2);k=np.cos(a);z=np.where(v>ZC,ZC+DOME*np.sin(a),v);q=np.minimum(v,ZC)
        c=np.cos(u);n=np.sin(u);e=2/2.12;w=hw(q);x=w*np.sign(n)*np.abs(n)**e;y=np.where(c>0,hf(q),hb(q))*np.sign(c)*np.abs(c)**e
        if s.plain:return np.stack([x*k,-(y+.035*smooth(c/.3)*np.clip(1-np.abs(x)/w,0,1))*k,z],-1)
        t=np.abs(x)/w;f=smooth(c/.30);U=np.abs((u+PI)%(2*PI)-PI)
        # Two planes meet at the nose like a ship's bow.
        y=y+f*kf(q)*np.clip(1-(np.sqrt(x*x+.010**2)-.010)/(w*.86),0,1)**1.12
        # The brow stands over the eyes; the cheekbone swells and the cheek falls in beneath it.
        g=v-slit(U);d=.034*smooth(U/.14)*(1-smooth((U-.95)/.40))*smooth((g+.014)/(.028+.12*smooth((U-.74)/.34)))*(1-smooth((g-.03)/.15))
        d=d+.016*np.exp(-((U-.92)/.30)**2-((v-5.035)/.055)**2)-.024*np.exp(-((U-.66)/.26)**2-((v-4.885)/.075)**2)
        x=x+np.sin(u)*d*f;y=y+c*d*f
        return np.stack([x*k,-y*k,z],-1)
SK=Skull();FACE=Skull(True)          # the same head without its features: what lies behind the cuts
MX=.33                                    # metres of face to a radian
def face(S,lift=0):
    def place(x,y,h):
        x=np.asarray(x,float)/MX;y=np.asarray(y,float)+5.;return S.pt(x,y)+S.n(x,y)*(lift+np.asarray(h,float))[:,None]
    return place
def slot(c,length,width,lean,k=8):
    """A breath: a narrow leaf-shaped cut, leaning."""
    t=np.linspace(0,1,k*2+1);w=width*.5*np.sin(PI*t)**.62;y=(t-.5)*length;q=np.concatenate([np.stack([w,y],1),np.stack([-w,y],1)[::-1][1:-1]]);a=R(lean);return A(c)+q@A([[math.cos(a),-math.sin(a)],[math.sin(a),math.cos(a)]])
def eyecut(side):
    u=np.linspace(.085,.98,17);h=curve([.085,.13,.20,.42,.70,.98],[.004,.017,.028,.030,.020,.002])(u);z=slit(u);up=np.stack([u*MX,z+h*.42-5],1);lo=np.stack([u*MX,z-h*.58-5],1)
    q=np.concatenate([lo,up[::-1]]);q[:,0]*=side;return q
JAW=curve([0,.20,.40,.70,1.0,1.25,1.42],[4.762,4.822,4.880,4.956,5.014,5.046,5.062])       # where the face ends and the jaw shows
def helm(m):
    # The face.
    rt=[(0,4.762),(.20,4.822),(.40,4.880),(.70,4.956),(1.0,5.014),(1.25,5.046),(1.42,5.066),(1.50,5.11),(1.47,5.19),(1.44,5.276),(.72,5.276),(0,5.276)]
    p=mirror2([(u*MX,z-5) for u,z in rt]);n=len(rt);p=spline(p,True,110,corners=(0,9,10,11,12,13))
    cuts=[eyecut(1),eyecut(-1)]
    for x,z,l,w,a in((.056,4.931,.140,.0165,7),(.099,4.936,.112,.0165,11),(.141,4.941,.082,.0155,16),(.181,4.945,.052,.013,22)):
        for s in(1,-1):
            q=slot((x,z-5),l,w,a);q[:,0]*=s;cuts.append(q)
    pierced(m,[p]+cuts,face(SK),w=.0042,h=.0042,thick=.020,step=.0185,bone='Mask',mat='Steel',back='Visor',spines=[np.stack([np.zeros(9),np.linspace(4.785,5.262,9)-5],1)])
    # Gilded brows, one line with the ridge of the nose, and a rim along the jaw.
    for s in(1,-1):
        u=np.linspace(.03,1.36,30);q=np.stack([s*u,slit(u)+.046+.012*np.exp(-(u/.12)**2)],1);leaf(m,SK,q,lambda t:.021*(1-t**3)**.7*(.75+.25*smooth(t*5))+.002,lambda t:.013*(1-t**4)+.002,bone='Mask')
    q=np.stack([np.zeros(26),np.linspace(5.215,4.796,26)],1);leaf(m,SK,q,lambda t:.0165*(1-.35*t)*np.clip(t*6,.05,1)**.6*np.clip((1-t)*5,.05,1)**.8,lambda t:.012+.004*np.sin(PI*t),bone='Mask')
    r=[(u,z) for u,z in rt[:6]]+[(1.33,5.055)];q=spline([(-u,z) for u,z in r[::-1]]+r[1:],n=61,corners=(6,));L=Loop(SK,q[:,0],q[:,1],0,False);L.away(SK.pt(q[:,0]*.93,q[:,1]+.02));border(m,L,w=.026,h=.007,r=.009,bone='Mask',groove=False)
    # The jaw, closing under the face from hinge to hinge.
    J=Shift(SK,lambda u,v:-.020+.024*smooth((4.80-v)/.10)*(.45+.55*smooth((np.abs(u)-.2)/.6))-.010*smooth((np.abs(u)-1.30)/.40)*smooth((5.04-v)/.12));WJ=lambda t:1.56+.24*np.sqrt(np.clip(1-t*t,0,1));a=lambda s:np.abs(2*s-1)
    low=lambda s:4.702+.016*smooth((a(s)-.15)/.7)+.050*smooth((a(s)-.86)/.14)**1.5;top=lambda s:JAW(np.minimum(a(s)*1.62,1.42))+.030+.060*smooth((a(s)-.55)/.3)
    p=plate(m,J,lambda s,t:np.stack([(2*s-1)*WJ(t),mix(low(s),top(s),t)],-1),ns=45,nt=11,thick=.016,bone='Mask',edge=plain(.016))
    L=p.loops[0].soften(1);per=np.cumsum(np.linalg.norm(np.diff(np.concatenate([L.P,L.P[:1]]),axis=0),axis=1));nc,nr=p.u.shape[1],p.u.shape[0];side=(per[nc+nr-3]-per[nc-2])/per[-1];border(m,part_of(L,-side,(per[nc-2]/per[-1])+side,110),w=.028,h=.008,r=.010,bone='Mask')
    for s in(1,-1):
        for k,(u0,u1) in enumerate(((.16,1.24),(.34,1.18))):
            u=np.linspace(u0,u1,22);rib(m,J,np.stack([s*u,JAW(u)-.040-.036*k-.012*k*u],1),.015,.008,bone='Mask',taper=.3)
    # The skull, its comb, and the nape.
    B=Shift(SK,-.024);W0_=1.34;b=lambda s:W0_+(2*PI-2*W0_)*s
    plate(m,B,lambda s,t:np.stack([b(s),mix(4.93+.045*np.abs(2*s-1)**2,5.292,t)],-1),ns=31,nt=9,thick=.016,bone='Mask',edge=turned(.016),under='Visor')
    dome=plate(m,B,lambda s,t:np.stack([-PI+2*PI*s,mix(5.286,ZC+DOME*PI/2*.985,t)],-1),ns=36,nt=9,thick=.010,bone='Mask',close=True,ends=(),under='Visor')
    f=B.pt(np.zeros(14),np.linspace(5.30,ZC+DOME*PI/2*.98,14));g=B.pt(np.full(24,PI),np.linspace(ZC+DOME*PI/2*.98,4.945,24));path=resample(np.concatenate([f,g[1:]]),34);t=np.linspace(0,1,34)
    sweep(m,path,[(-.019,.004),(-.015,-.012),(-.005,-.030),(.005,-.030),(.015,-.012),(.019,.004)],scale=np.clip(np.minimum(t,1-t)/.12,.25,1)**.6,bone='Mask',mat='Steel',up=(0,-1,0),wear=.35)
    c=lambda s:1.50+(2*PI-3.0)*s;back=lambda u:smooth((np.abs((np.asarray(u)+PI)%(2*PI)-PI)-1.72)/.70)
    nape=lambda P:neck(HEAD_AT+(P-HEAD_AT)*HEAD)
    for i,(zb,zt,l,fl) in enumerate(((4.822,4.985,-.041,.074),(4.722,4.890,-.047,.122))):
        F=Shift(SK,lambda u,v,zb=zb,zt=zt,l=l,fl=fl:l-.022*(1-smooth((np.abs((np.asarray(u)+PI)%(2*PI)-PI)-1.62)/.30))+fl*back(u)*np.clip((zt-v)/(zt-zb),0,1)**1.7)
        p=plate(m,F,lambda s,t:np.stack([c(s),mix(zb+.012*np.abs(2*s-1)**2,zt,t)],-1),ns=27,nt=6,thick=.014,bone=nape,edge=plain(.014) if i else turned(.014,.006))
        if i:border(m,p.loops[0],w=.026,h=.007,r=.009,bone=nape,groove=False)
    for s in(1,-1):
        for a0,a1 in((2.62,2.30),(2.12,1.86)):rib(m,B,np.stack([s*np.linspace(a0,a1,18),np.linspace(5.255,4.985,18)],1),.018,.008,bone='Mask',taper=.3)
    # A flat rosette covers each hinge.
    for s in(1,-1):
        P=SK.pt(A([s*1.41]),A([5.105]))[0];N_=SK.n(A([s*1.41]),A([5.105]))[0];disc(m,P+N_*.002,N_,(0,0,1),.054,'Mask',lobes=8,dish=.009,ring=.011,seg=32,mat='Gold',boss=.42)
    # Behind the cuts: the dark, and what is left of him.
    plate(m,Shift(FACE,-.075),rect(-1.60,1.60,4.76,5.25),ns=26,nt=10,thick=.004,bone='Mask',mat='Visor',inner=False,edge=[(0,-.004)])
    # The eyes burn close behind the cut, so that they are met from below as well as from in front.
    def deep(u,v,k=.031):
        u=np.asarray(u,float);p=SK.pt(u,slit(u)-.006);r=np.hypot(p[...,0],p[...,1]);return np.stack([p[...,0]*(1-k/r),p[...,1]*(1-k/r),np.asarray(v,float)+0*u],-1)
    BACK=Func(deep,(.3,5.1),(0,-1,0))
    for s in(1,-1):
        u=np.linspace(.135,.70,15);q=np.stack([s*u,slit(u)+.004],1);leaf(part('Gaze'),BACK,q,lambda t:.0105*np.sin(PI*np.clip(t*.95+.04,0,1))**.7*(1-.35*t)+.0006,lambda t:.005*np.sin(PI*t)+.001,bone='Mask',mat='Gaze',sink=-.003)

# ================================================================ the crown
CZ=5.262
class Ring(Surface):
    """x metres round the brow (0 in front, + to his left), y up from the crown's lower edge."""
    RR=.345
    def __init__(s,lift=0):s.l=lift;s.face(0.,.05,(0,-1,0))
    def pt(s,x,y):
        x=np.asarray(x,float);y=np.asarray(y,float);a=x/s.RR;c=np.cos(a);n=np.sin(a);up=np.maximum(y-.10,0);k=.62+.38*smooth((1-c)/1.2)
        o=.008*smooth(y/.10)+k*(.17*up+.12*up*up)+s.l;w=.326+o;d=np.where(c>0,.392,.352)+o;return np.stack([w*n,-d*c,CZ+y],-1)
TW_=curve([.108,.114,.119,.126,.138,.158,.185,.215,.250,.290,.330,.370,.410,.460,.510,.555,.600],[.132,.1285,.113,.092,.069,.048,.035,.027,.0235,.025,.034,.040,.0385,.0315,.0225,.0125,.0004])
SW_=curve([.108,.114,.119,.126,.138,.156,.172,.190,.210,.230,.250,.268],[.092,.0888,.075,.058,.041,.028,.0245,.030,.0325,.027,.0155,.0004])
def crown(m):
    B=Ring();RL=2*PI*Ring.RR;b='Crown'
    band_=plate(m,B,lambda s,t:np.stack([RL*(s-.5),mix(0,.112,t)],-1),ns=60,nt=4,thick=.014,mat='Gold',bone=b,close=True,edge=turned(.014,.004),lip=.02,under='Gold')
    for y,r in((.010,.0125),(.108,.0125),(.026,.0045),(.092,.0045)):
        x=RL*(np.arange(64)/64-.5);sweep(m,B.pt(x,np.full(64,y))+B.n(x,np.full(64,y))*.002,[(r*math.cos(t),r*math.sin(t)) for t in np.arange(8 if r>.01 else 5)*2*PI/(8 if r>.01 else 5)],bone=b,mat='Gold',closed=True,wear=.5)
    # It is seated on the helm by a dark ring.
    inner=lambda s,t:np.stack([RL*(s-.5),t],-1)
    seat=Func(lambda x,t:mix(B.pt(x,np.full(np.shape(x),.006))-B.n(x,np.full(np.shape(x),.006))*.010,SK.pt(np.asarray(x)/Ring.RR,np.full(np.shape(x),5.264)),np.asarray(t)[...,None]),(.1,.5),(0,0,-1));plate(m,seat,inner,ns=60,nt=3,thick=.004,mat='Dark',bone=b,close=True,ends=(),inner=False)
    # Ten blades: five tall, five short between them. The one over his right temple is broken off.
    step=RL/10;hs=[.625,.268,.475,.262,.425,.256,.425,.262,.475,.268]
    for i in range(10):
        tall=i%2==0;x0=((i*step+RL/2)%RL)-RL/2;brk=i==8;top0=.600 if tall else .268;k=(hs[i]-.118)/(top0-.118);lean=(0,.004,-.006,0,.010,0,-.004,.003,.012,-.003)[i]
        W=TW_ if tall else SW_;un=lambda y,k=k:np.where(y>.118,.118+(y-.118)/k,y);top=hs[i]
        if brk:top=.305
        y=np.concatenate([[.106,.114,.1185,.123,.130,.140,.153,.170],np.linspace(.190,top,17 if tall and not brk else (8 if brk else 9))]);x=x0+lean*np.maximum(y-.12,0)/.3
        thick=(.0225 if tall else .0165);hh=lambda y,thick=thick:thick*smooth((y-.095)/.12)*np.clip(un(top-y+.118)*0+1,0,1)*(1 if brk else np.clip((top-y)/.05+.12,0,1)**.7)
        eye=(lambda s,y=y,k=k,tall=tall:np.interp(y,A([.130,.146,.165,.186,.208] if tall else [.126,.137,.150,.165,.178]),A([0,.0105,.0145,.0095,0] if tall else [0,.0075,.0105,.007,0]))) if i else None
        end=A([.030,.034,.052,.012,.004,-.012,-.034,-.026,-.040,-.012,-.050,-.058]) if brk else None
        blade(m,B,np.stack([x,y],1),W(un(y)),hh(y),hole=eye,bone=b,end=end)
        if tall:
            f=lambda v,k=k:.118+(np.asarray(v)-.118)*min(k,1.)
            for s in(1,-1):
                q=spline([(s*.012,float(f(.196))),(s*.046,float(f(.214))),(s*.079,float(f(.256))),(s*.088,float(f(.306)))],n=12);q[:,0]+=x0;blade(m,B,q,lambda t:.0150*(1-t**1.8)**.75+.0004,lambda t:.0105*(1-t)**.6+.001,e=.003,bev=.003,bone=b)
            yk=float(f(.262));q=np.stack([x0+np.linspace(-1,1,7)*(float(W(un(A(yk))))+.010),np.full(7,yk)],1);blade(m,B,q,lambda t:.0095*np.clip(np.minimum(t,1-t)*6,.25,1)**.5,.0215,e=.012,bev=.003,bone=b,crest=.004)
        # What is set in the band below it.
        pt=lambda x,y,h,x0=x0:B.pt(np.asarray(x,float)+x0,np.asarray(y,float)+.059)+B.n(np.asarray(x,float)+x0,np.asarray(y,float)+.059)*np.asarray(h,float)[:,None]
        if i==0:
            c=B.pt(A([0.]),A([.118]))[0];n_=unit(v3(0,-1,-.02));setting(m,flat(c+n_*.006,(1,0,0),(0,0,1)),.062,.104,.026,b)
        elif tall:setting(m,pt,.036,.034,.013,b)
        else:
            c=B.pt(A([x0]),A([.059]))[0];n_=B.n(A([x0]),A([.059]))[0];lathe(m,c,n_,[(.024,-.004),(.0235,.006),(.019,.010),(.0165,.006),(.015,.010),(.010,.018),(.004,.021),(0,.0215)],seg=14,bone=b)
def setting(m,pl,w,h,rise,bone,rim=.24):
    """A cut stone in its mount: a skirt, a level rim, the stone inside."""
    o=lozenge(w,h,.07,0,3);n=len(o);m.new();Rn=[];P=[]
    for k,z,wr in((1.05,-.008,0),(1.0,rise*.55,.3),(.95,rise,.65),(1-rim*.72,rise,.5),(1-rim,rise*.72,.2),(1-rim,0,0)):
        q=pl(o[:,0]*k,o[:,1]*k,np.full(n,z));P.append(q);Rn.append(m.verts(q,bone,wr,0))
    I=np.stack(Rn);P=np.stack(P);c=P[0].mean(0);a=np.cross(P[1,1]-P[1,0],P[2,0]-P[1,0]);m.sheet(I,metric(P),'Gold',True,np.dot(a,P[1,0]-c)<0)
    g=lozenge(w*(1-rim)*.99,h*(1-rim)*.99,.10,0,2);gem(m,g,lambda x,y,z:pl(x,y,np.asarray(z)+rise*.45),rise*1.15,bone=bone)
GROUPS.update(helm=(helm,'B'),crown=(crown,'B'))
BIGGER.update(helm=(HEAD,HEAD_AT),crown=(HEAD,HEAD_AT))
