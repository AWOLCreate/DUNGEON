# The king's greatsword. Its guard is his crown turned over: the same blades, the same hooks, the same cut stone. What lies
# in the right fist is t=0; t runs towards the point. x is across the blade, edge to edge; y is through it.
from head import *
SD=np.cross(BLADE,EDGE)
class Flat(Surface):
    """The sword's own plane: u across, v along."""
    def __init__(s,lift=0,face=1):s.l=lift;s.f=face;s.face(0.,1.,SD*face)
    def pt(s,u,v):u=np.asarray(u,float);v=np.asarray(v,float);return GRIP+EDGE*u[...,None]+BLADE*v[...,None]+SD*(s.l*s.f)
FL=Flat()
LONG=float(np.dot(TIP-GRIP,BLADE))
bw=curve([.34,.46,.60,.69,.77,.95,2.0,2.7,2.95,3.08,3.2,3.3,3.35,LONG],[.118,.118,.118,.124,.180,.173,.150,.132,.121,.107,.081,.045,.021,.0008])
bh=curve([.34,.8,2.0,3.0,3.3,LONG],[.037,.034,.028,.021,.012,.0015])
bf=curve([.50,.64,.85,2.05,2.32,2.46],[0,.040,.044,.033,.018,0])
NICKS=((1.37,1,.013),(1.93,-1,.017),(2.44,1,.010),(2.71,1,.015),(1.12,-1,.009))
def steel(m):
    m.new();ts=np.unique(np.concatenate([[.34,.46,.52,.58,.64,.69,.72,.75,.78,.85],np.linspace(.95,2.0,8),[2.1,2.2,2.3,2.38,2.46,2.6,2.75,2.9,3.0,3.08,3.15,3.21,3.26,3.305,3.34,3.362,LONG]]+[[t-.024,t-.006,t+.010,t+.030] for t,_,_ in NICKS]))
    rows=[]
    for t in ts:
        w=float(bw(t));h=float(bh(t));f=float(bf(t));d=.0155*min(1,f/.028);blunt=1-float(smooth((t-.70)/.10));e=mix(.0016,h*.72,blunt);g=lambda s,t=t,w=w:w-sum(k*max(0,1-abs((t-a)/(.022 if t<a else .028))) for a,q,k in NICKS if q==s)
        b=mix(.60,.86,blunt);c=min(.004,w*.1);half=lambda s:[(s*g(s),e),(s*(w*b+c),h-.0012),(s*(w*b-c),h),(s*(min(f+.011,w*b-2*c)),h),(s*min(f+.004,w*b-2.2*c),h-min(.003,d)),(s*f*.80,h-d)]
        R_=half(1);L_=half(-1);up=R_+[(0,h-d*1.04)]+L_[::-1];rows.append(up+[(x,-y) for x,y in up[::-1]])
    Q=A(rows);n=Q.shape[1];P=GRIP+BLADE*ts[:,None,None]+EDGE*Q[...,:1]+SD*Q[...,1:];wr=np.zeros((len(ts),n));wr[:,[0,12,13,25]]=1;wr[:,[1,11,14,24]]=.25
    I=m.verts(P.reshape(-1,3),'Sword',wr.reshape(-1),0).reshape(len(ts),n);U=np.stack([np.broadcast_to(np.concatenate([[0],np.cumsum(np.linalg.norm(np.diff(Q[8],axis=0),axis=1))]),(len(ts),n)),np.broadcast_to(ts[:,None],(len(ts),n))],-1)
    a=np.cross(P[8,1]-P[8,0],P[9,0]-P[8,0]);m.sheet(I,U,'Blade',True,np.dot(a,P[8,0]-P[8].mean(0))<0)
# Seventeen signs down the fuller: a name nobody can read any more. Each is a stave and its strokes, in a 1 x 2 cell.
SIGNS=['0,0 0,2;0,2 .7,1.4;0,1.3 .7,.7','0,0 0,2;0,1.6 .7,2;0,.9 .7,1.3','0,0 .7,2;0,2 .7,0','0,0 0,2;.7,0 .7,2;0,.7 .7,1.3','0,0 0,2;0,1.5 .7,1;.7,1 0,.5','0,0 .35,2;.35,2 .7,0','0,0 0,2;0,2 .7,1.6','0,0 0,2;-.35,1.4 .35,.8','0,1 .35,2;.35,2 .7,1;.7,1 .35,0;.35,0 0,1','0,0 0,2;0,1 .7,2;0,1 .7,0','0,0 0,2;.7,0 .7,2;0,2 .7,1.2;.7,2 0,1.2','.35,0 .35,2;0,1.3 .35,2;.35,2 .7,1.3']
ORDER=(0,4,8,2,7,10,3,5,1,9,11,6,0,8,4,2,10)
def signs(m,mat,lift,grow=1.0,h=.003):
    t=.80;size=.0325
    for k in ORDER:
        for a in SIGNS[k].split(';'):
            p,q=[A([float(z) for z in w.split(',')]) for w in a.split()];p=(p-A((.35,1)))*size*A((1.12,1));q=(q-A((.35,1)))*size*A((1.12,1));d=unit(q-p);n=A((-d[1],d[0]));r=.0034*grow;p=p-d*r;q=q+d*r
            for f in(1,-1):
                c=[p+n*r,p-n*r,q-n*r,q+n*r];z=float(bh(t))-.0155*1.04+lift
                lo=[GRIP+BLADE*(t+x[1])+EDGE*x[0]*f+SD*f*(z-.004) for x in c];hi=[GRIP+BLADE*(t+x[1])+EDGE*x[0]*f+SD*f*(z+h) for x in c];m.new();I=m.verts(hi,'Sword',.3,0);J=m.verts(lo,'Sword',0,0);F_=[(I[0],I[1],I[2],I[3])]+[(I[i],J[i],J[(i+1)%4],I[(i+1)%4]) for i in range(4)]
                V=np.concatenate(m.V);nrm=np.cross(V[I[1]]-V[I[0]],V[I[3]]-V[I[0]])
                if np.dot(nrm,SD*f)<0:F_=[x[::-1] for x in F_]
                m.faces(F_,np.zeros((5,4,2)),mat,True)
        t+=.0775
def sword(m):
    steel(m);signs(m,'Gold',0)
    b='Sword'
    # Two spurs stand off the blade where its edge begins.
    for s in(1,-1):
        q=spline([(s*.085,.640),(s*.165,.690),(s*.232,.775),(s*.262,.900)],n=14);blade(m,FL,q,lambda t:.036*(1-t**1.7)**.8+.0005,lambda t:.030*(1-t)**.55+.0015,e=.006,bev=.004,bone=b,mat='Blade')
    # The guard: arms that sweep towards the point and end as his crown's blades do, hooks and all.
    for s in(1,-1):
        q=spline([(s*.050,.318),(s*.180,.312),(s*.310,.322),(s*.430,.362),(s*.520,.440),(s*.560,.555)],n=30)
        blade(m,FL,q,lambda t:np.interp(t,[0,.12,.40,.60,.70,.80,.90,1],[.052,.044,.031,.027,.039,.041,.026,.0005]),lambda t:np.interp(t,[0,.12,.40,.60,.72,.85,1],[.050,.044,.032,.026,.030,.021,.001]),e=.009,bev=.005,bone=b)
        q=spline([(s*.345,.330),(s*.405,.306),(s*.455,.262),(s*.478,.196)],n=14);blade(m,FL,q,lambda t:.024*(1-t**1.8)**.75+.0005,lambda t:.022*(1-t)**.6+.0012,e=.005,bev=.004,bone=b)
        q=spline([(s*.300,.338),(s*.330,.392),(s*.322,.452),(s*.280,.502)],n=14);blade(m,FL,q,lambda t:.020*(1-t**1.8)**.75+.0005,lambda t:.019*(1-t)**.6+.0012,e=.005,bev=.004,bone=b)
        # A ring round the arm where they spring from it.
        c=FL.pt(A([s*.318]),A([.3235]))[0];lathe(m,c-EDGE*s*.013,EDGE*s+BLADE*.14,[(.030,0),(.040,.004),(.043,.013),(.040,.022),(.030,.026)],seg=16,bone=b,oval=(1,1.08),right=SD)
    # The heart of the guard, one long tongue up the blade, and a stone in either face.
    sh=mirror2([(0,.222),(.052,.232),(.088,.268),(.098,.318),(.088,.372),(.066,.430),(.034,.520),(0,.640)]);sh=spline(sh,True,52,corners=(0,7))
    for f in(1,-1):
        pl=lambda x,y,h,f=f:GRIP+EDGE*(np.asarray(x,float)*f)[:,None]+BLADE*np.asarray(y,float)[:,None]+SD*f*(np.asarray(h,float)+.030)[:,None]
        crisp(m,sh,pl,.010,.028,step=.05,thick=.032,bone=b);leaf(m,Flat(.057,f),np.stack([np.zeros(10),np.linspace(.440,.612,10)],1),lambda t:.012*(1-t)**.7*np.clip(t*7,.02,1)**.7+.0005,lambda t:.009*(1-t)**.6*np.clip(t*7,.1,1)+.001,bone=b)
        setting(m,lambda x,y,h,f=f:GRIP+EDGE*(np.asarray(x,float)*f)[:,None]+BLADE*(np.asarray(y,float)+.330)[:,None]+SD*f*(np.asarray(h,float)+.058)[:,None],.056,.086,.018,b)
    # The grip: leather over wood, bound with wire, a ring between the two hands.
    r=curve([-.530,-.40,-.17,0,.12,.225],[.0445,.050,.0525,.0545,.0525,.0480]);t=np.linspace(-.530,.225,16);lathe(m,GRIP,BLADE,[(float(r(x)),x) for x in t],seg=18,bone=b,mat='Leather',wear=0,right=EDGE,oval=(1.06,.96))
    for a,z in((-.512,-.182),(-.148,.208)):
        n=int((z-a)/.0275)*12;k=np.linspace(0,1,n);tt=mix(a,z,k);th=k*2*PI*(z-a)/.0275;P=GRIP+BLADE*tt[:,None]+(EDGE*(np.cos(th)*1.06)[:,None]+SD*(np.sin(th)*.96)[:,None])*(r(tt)+.0015)[:,None];sweep(m,P,[(.0042*math.cos(q),.0042*math.sin(q)) for q in np.arange(4)*PI/2],bone=b,mat='Gold',caps=False,wear=.4,up=tuple(BLADE))
    for c,k in((.226,1.0),(-.165,.84),(-.526,.92)):lathe(m,GRIP+BLADE*(c-.017),BLADE,[(.048*k,-.002),(.066*k,.003),(.072*k,.010),(.066*k,.0165),(.071*k,.024),(.066*k,.031),(.048*k,.036)],seg=20,bone=b,right=EDGE)
    # The pommel: a small closed crown round a stone.
    o=GRIP-BLADE*.548;d=-BLADE;lathe(m,o,d,[(.046,-.004),(.066,.004),(.078,.018),(.080,.030),(.070,.038),(.058,.040)],seg=24,bone=b,right=EDGE)
    prof=[(.050,.034),(.066,.062),(.068,.088),(.054,.122),(.026,.150),(0,.158)];m.new();th=np.arange(8)*2*PI/8;R_=[A([o+d*z+(EDGE*math.cos(x+PI/8*(i%2))+SD*math.sin(x+PI/8*(i%2)))*q for x in th]) for i,(q,z) in enumerate(prof)]
    for i in range(len(prof)-1):
        for j in range(8):
            j1=(j+1)%8;a,b_,c,e=R_[i][j],R_[i][j1],R_[i+1][j1],R_[i+1][j]
            for q in(((a,b_,e),(b_,c,e)) if i%2==0 else ((a,b_,c),(a,c,e))):
                q=A(q);nn=np.cross(q[1]-q[0],q[2]-q[0])
                if np.linalg.norm(nn)<1e-9:continue
                if np.dot(nn,q.mean(0)-(o+d*.09))<0:q=q[::-1]
                I=m.verts(q,b,0,0);m.tris([I],[[(0,0),(.1,0),(.1,.1)]],'Gem',True)
    pr=curve([.012,.030,.050,.080,.115,.150,.180],[.058,.074,.086,.090,.079,.050,.012]);Cg=Func(lambda a,z:o+d*np.asarray(z,float)[...,None]+(EDGE*np.cos(a)[...,None]+SD*np.sin(a)[...,None])*pr(z)[...,None],(.1,.08),EDGE)
    for i in range(6):
        a=i*PI/3;q=np.stack([np.full(12,a),np.linspace(.014,.178,12)],1);blade(m,Cg,q,lambda t:.0125*(1-.55*t)+.0*t,lambda t:.0095*(1-.4*t),e=.004,bev=.003,bone=b)
    lathe(m,o+d*.166,d,[(.010,-.004),(.026,.002),(.030,.012),(.022,.022),(.012,.028),(.015,.036),(.010,.050),(0,.070)],seg=16,bone=b,right=EDGE)
# What the blade becomes when he is unbound: the signs awake in it, and fire along both edges. The fire is three ribbons off
# each edge, one in the blade's plane and one leaning to either side; the game's shader eats tongues out of them.
def edge(m):
    b='Sword';ts=np.concatenate([np.linspace(.72,3.05,30),np.linspace(3.10,LONG,9)]);rows=np.array((0,.22,.55,1.));n=len(ts)
    tall=curve([.72,.95,1.6,2.6,3.2,LONG],[.05,.17,.215,.22,.24,.27]);fan=np.radians(np.interp(ts,[.72,2.9,3.2,LONG],[24,20,38,80]))
    for s in(1,-1):
        for tilt,w in((0,1.),(34,.6),(-34,.6)):
            q=math.radians(tilt);m.new();out=(EDGE*s*math.cos(q)+SD*math.sin(q))[None]*np.cos(fan)[:,None]+BLADE[None]*np.sin(fan)[:,None]
            O=GRIP+BLADE*ts[:,None]+EDGE*(s*np.array([float(bw(t)) for t in ts])*.93)[:,None];P=O[:,None]+out[:,None]*(rows[None]*tall(ts)[:,None])[...,None]
            I=m.verts(P.reshape(-1,3),b,w,0).reshape(n,4);m.sheet(I,np.stack([np.broadcast_to(ts[:,None],(n,4)),np.broadcast_to(rows[None],(n,4))],-1),'Fire',False,False)
    signs(m,'Gaze',.0045,1.25,.002)
# Behind the stone in his breast: a dark seat, and what is left of the stone once it has burst: its girdle still held by the
# claws, broken off in steps all the way round, splinters standing in the seat, and one long crystal that goes on burning.
def socket(m):
    y=CORE[1]+.004;g=lozenge(.136,.192,.10,0,2);n=len(g);m.new();R_=[]
    for k,z in((1,0),(.7,.003),(.0001,.004)):R_.append(np.stack([g[:,0]*k,np.full(n,y+z),CORE[2]+g[:,1]*k],1))
    P=np.stack(R_);I=m.verts(P.reshape(-1,3),'Chest',0,1).reshape(3,n);a=np.cross(P[0,1]-P[0,0],P[1,0]-P[0,0]);m.sheet(I,metric(P),'Visor',True,a[1]>0)
def ember(m):
    r=np.random.RandomState(41);y=CORE[1]-.004;at=lambda x,z,h:A((x,y-h,CORE[2]+z));m.new()
    def tri(a,b,c,front,w=0):
        q=A((a,b,c));N_=np.cross(q[1]-q[0],q[2]-q[0])
        if np.dot(N_,front)<0:q=q[::-1]
        m.tris([m.verts(q,'Core',w,0)],[[(0,0),(.1,0),(.1,.1)]],'Gem',True)
    g=lozenge(.133,.188,.10,0,2);p=resample(np.concatenate([g,g[:1]]),33)[:-1];n=len(p);k=.70+.13*r.rand(n)*np.where(np.arange(n)%2,1,-1)-.05*np.cos(np.arange(n)*2.1);h=lambda k:np.interp(k,[.46,.8,1],[.050,.031,0])
    top=[at(*(p[i]*k[i]),h(k[i])*(.82+.16*r.rand())) for i in range(n)];rim=[at(*p[i],0) for i in range(n)];foot=[at(*(p[i]*(k[i]-.05-.07*r.rand())),-.020) for i in range(n)];mid=[(top[i]+foot[i])/2+at(*(p[i]*(.035*r.normal())),0)-at(0,0,0) for i in range(n)]
    for i in range(n):
        j=(i+1)%n;f=A((p[i][0]*.9,-.12,p[i][1]*.9));q=-A((p[i][0],.05,p[i][1]))
        tri(rim[i],rim[j],top[i],f);tri(rim[j],top[j],top[i],f)
        # A sliver of bright edge along the break, then the broken wall in two steps.
        a,b=top[i],top[j];c,d=a+unit(foot[i]-a)*.0045,b+unit(foot[j]-b)*.0045;tri(a,b,c,f+q,1);tri(b,d,c,f+q,1)
        tri(c,d,mid[i],q);tri(d,mid[j],mid[i],q);tri(mid[i],mid[j],foot[i],q);tri(mid[j],foot[j],foot[i],q)
    def splint(o,way,long,wide,sides=5):
        way=unit(A(way,float));x=unit(np.cross(way,A((.3,.2,1.))));z=np.cross(way,x);t0=r.rand()*6;ring=lambda s,q:[o+way*(long*s)+(x*math.cos(t0+a)+z*math.sin(t0+a))*wide*q*(.8+.4*r.rand()) for a in np.arange(sides)*2*PI/sides]
        R0,R1=ring(0,.75),ring(.52,1.);tip=o+way*long+x*wide*.3*r.normal();c=o+way*long*.4
        for i in range(sides):
            j=(i+1)%sides;f=lambda *v:np.mean(v,0)-c;tri(R0[i],R0[j],R1[i],f(R0[i],R0[j],R1[i]));tri(R0[j],R1[j],R1[i],f(R0[j],R1[j],R1[i]));tri(R1[i],R1[j],tip,f(R1[i],R1[j],tip))
    for a,d,l,w in((.35,.60,.060,.012),(1.35,.58,.048,.010),(2.25,.60,.066,.011),(3.6,.58,.052,.012),(4.35,.62,.072,.010),(5.5,.58,.050,.013)):
        c=A((math.cos(a)*.133,math.sin(a)*.188))*d;splint(at(*c,-.018),(-c[0]*2.2,-.6,-c[1]*2.2),l,w)
    splint(at(.004,-.066,.004),(.05,-.16,1),.140,.021,6);splint(at(-.012,-.040,.000),(-.32,-.20,.9),.072,.011);splint(at(.016,-.034,.002),(.40,-.26,.8),.060,.010)
GROUPS.update(sword=(sword,'Greatsword'),edge=(edge,'Edge'),socket=(socket,'Socket'),ember=(ember,'Ember'))
