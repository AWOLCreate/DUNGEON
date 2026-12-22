# His mantle and the heraldic fall: heavy velvet with a lining, a thickness and a worked hem. The folds are drawn into the
# sheet (narrow pleats where it is gathered at the shoulders, a few deep ones where it falls), and the game's own cloth
# (SovereignCape.cs) moves the sheet. Centuries have eaten the hem: every tear has its own place, length and lean.
from blade import *
HALF=1.34;FALL=4.06                                        # half the width at the hem, and the length
cw=curve([0,.25,.7,1.5,2.6,FALL],[.41,.66,.88,1.05,1.20,HALF])
cb=curve([0,.12,.35,.7,1.3,2.2,3.2,FALL],[.500,.585,.655,.690,.715,.770,.870,.995])
cc=curve([0,.22,.5,1.5,FALL],[.30,.150,.170,.230,.17])
RP=[(-.415,.170,4.600),(-.375,.310,4.584),(-.23,.430,4.576),(0,.478,4.576),(.23,.430,4.576),(.375,.310,4.584),(.415,.170,4.600)]     # the roll across his shoulders
RL=spline(RP,n=121);rx,ry,rz=[(lambda q,k=k:np.interp((np.asarray(q,float)+1)/2,np.linspace(0,1,121),RL[:,k])) for k in range(3)]
def wob(x,seed,n=5,f=1.0):
    """A line that wanders: a handful of sines, the same every time."""
    g=np.random.RandomState(seed);x=np.asarray(x,float);return sum(g.uniform(.5,1)*np.sin(x*f*g.uniform(.6,2.4)*(k+1)+g.uniform(0,6.28))/(k+1)**.8 for k in range(n))/1.9
# The great folds: where each stands at the shoulders and at the hem (shares of the half width), how wide, how deep, and how far
# down it begins. Then the pleats of the gathering: each dies out at its own height or runs into the fold beside it.
FOLDS=((-.955,-.965,.085,.050,.3),(-.70,-.735,.105,.095,.2),(-.47,-.475,.072,.060,.9),(-.27,-.215,.120,.118,.05),(.02,.075,.088,.082,.5),(.24,.300,.070,.052,1.2),(.44,.525,.118,.110,.1),(.72,.785,.080,.074,.4),(.955,.965,.075,.045,.3))
PLEATS=((-.90,-.90,.050,.024,.75),(-.76,-.72,.040,.030,1.3),(-.61,-.66,.036,.026,.9),(-.49,-.47,.040,.032,1.5),(-.36,-.30,.034,.027,1.0),(-.25,-.24,.036,.033,1.4),(-.13,-.20,.032,.026,.8),(-.02,.04,.036,.033,1.6),(.09,.07,.032,.025,.9),(.20,.27,.036,.031,1.3),(.32,.31,.032,.025,.7),(.43,.47,.038,.034,1.5),(.55,.51,.034,.026,.9),(.67,.74,.040,.032,1.2),(.80,.77,.038,.026,.8),(.92,.92,.045,.022,.9))
def rear(x,z):
    """How far back the backplate, and the gorget above it, reach at x and z: the mantle lies on them."""
    k=np.clip(1-(np.abs(x)/T.w(z))**2.3,0,1)**(1/2.3);return T.b(z)*k+.045*smooth((z-4.44)/.08)*np.clip(k*3,0,1)
class Mantle(Surface):
    """X metres across at the hem's width (0 the spine, + his left), Y metres down from the shoulders."""
    def __init__(s,lift=0):s.l=lift;s.face(.1,1.,(0,1,0))
    def fold(s,q,y):
        q=np.asarray(q,float);y=np.asarray(y,float);d=np.zeros(np.broadcast(q,y).shape)-.045*smooth(y/1.2)
        # A fold is a rounded pipe: broad on its crown, falling steeply into the valley either side.
        pipe=lambda x:1/(1+np.abs(x)**2.6*1.1)
        for a,b,w,h,y0 in FOLDS:
            t=smooth(y/2.6);c=mix(a,b,t)+.010*np.sin(1.7*y+9*a);d=d+1.32*h*smooth((y-y0+.35)/1.5)*(.82+.18*np.sin(1.1*y+7*b))*pipe((q-c)/(w*(1+.18*t)))
        for a,b,w,h,y1 in PLEATS:
            t=smooth(y/y1);c=mix(a,b,t);d=d+h*(.55+.45*smooth(y/.22))*(1-smooth((y-.18)/(y1-.10)))*pipe((q-c)/(w*(1+.55*t)))
        # Between the clasps it sags: two shallow swags over the shoulder blades.
        for v,a in((.30,.020),(.52,.026)):d=d+a*np.exp(-((y-v-.16*(1-q*q))/.050)**2)*np.clip(1-q*q*1.25,0,1)*(1-smooth((y-.75)/.3))
        return d
    def pt(s,x,y):
        x=np.asarray(x,float);y=np.asarray(y,float);q=x/HALF;d=s.fold(q,y)+s.l;t=smooth(y/.30);w=cw(y)/cw(0.)
        back=mix(ry(q),cb(y)-cc(y)*np.abs(q)**2.1,t);z=mix(rz(q),4.500-.075*q*q,t)-y*.985
        X=mix(rx(q)*w,q*cw(y),t);b=rear(X,z)+.040;back=.5*(back+b+np.sqrt((back-b)**2+.0016))
        # Straight back in the middle, a little outward at the sides.
        return np.stack([X+.35*q*d,back+d*(.25+.75*smooth(y/.12)),z],-1)
MT=Mantle()
TEARS=((-1.10,.40,.02,.075,3),(-.62,1.38,.10,.150,4),(-.14,.33,-.03,.060,5),(.36,.92,-.07,.115,6),(.83,.55,.03,.085,7))     # where at the hem, how long, how it leans, how wide it gapes
HEM=curve([-1.34,-1.12,-1.08,-.72,-.54,-.18,-.10,.30,.42,.80,.88,1.20,1.34],[3.70,3.98,4.03,3.93,4.05,4.01,3.94,4.06,3.98,4.03,3.91,3.99,3.84])
def ragged():
    """The outline of the mantle."""
    side=np.linspace(0,1,30);L=[(-HALF+.006*wob(t*6,21),t*3.70) for t in side];Rr=[(HALF+.006*wob(t*6,22),t*3.84) for t in side[::-1]]
    xs=np.arange(-HALF+.03,HALF-.02,.036);hem=[];cut=sorted(TEARS)
    for x in xs:
        for c in list(cut):
            X,long,lean,gape,seed=c
            if x>=X-gape/2:
                base=float(HEM(X));n=max(6,int(long/.055));t=np.linspace(0,1,n);y=base-long*t+.0
                wide=gape*.5*(1-t)**1.25+.002;mid=X+lean*t**1.4+.022*wob(t*4,seed)*np.sin(PI*t)
                l=np.stack([mid-wide+.007*wob(t*30,seed+40)*(1-t*.6),y],1);r=np.stack([mid+wide+.007*wob(t*30,seed+60)*(1-t*.6),y],1)
                hem+=[tuple(p) for p in l]+[tuple(p) for p in r[::-1][1:]];cut.remove(c)
        if any(abs(x-c[0])<c[3]/2+.012 for c in TEARS):continue
        hem.append((x,float(HEM(x))+.020*float(wob(x*9,31))+.012*float(wob(x*34,32))))
    return A(L+hem+Rr[:-1]+[(HALF,0)])
def cape(m):
    ol=ragged();w=lambda P:(lambda a,b,c:dict(Chest=1-a,Mantle=a*(1-b),Mantle2=a*b*(1-c),Mantle3=a*b*c))(smooth((4.52-P[:,2])/.35),smooth((3.5-P[:,2])/.9),smooth((2.1-P[:,2])/1.0))
    # Thin where it is pleated hard, a finger thick where it hangs free.
    thin=lambda y,h:np.where(h<0,h*(.30+.70*smooth((np.asarray(y)-.25)/.9)),h)
    def place(S):return lambda x,y,h:S.pt(x,y)+S.n(x,y)*thin(y,np.asarray(h,float))[:,None]
    top=[(x,0) for x in np.linspace(HALF,-HALF,60)[1:-1]];ol=np.concatenate([ol,A(top)])
    pierced(m,[ol],place(MT),w=.012,h=.009,thick=.028,step=.0268,grain=.30,bone=w,mat='Cloth',back='Lining',wear=.0,rimwear=.8)
    # The worked hem: two cords and a row of stones between them, broken wherever the cloth is.
    G=Mantle(.001);far=lambda p:edge_dist(ol,p);ok=lambda p,d:inside(ol,p)&(far(p)>d)
    cord=lambda p,wd,h:cords(m,G,ol,w,p,wd,h,.016)
    x=np.linspace(-HALF+.075,HALF-.075,150);base=np.interp(x,np.linspace(-HALF,HALF,300),np.convolve(np.pad(HEM(np.linspace(-HALF,HALF,300)),30,mode='edge'),np.ones(61)/61,'valid'))
    for off in(.085,.255):cord(np.stack([x,base-off],1),.021,.0085)
    xx=np.linspace(-HALF+.09,HALF-.09,230);bb=np.interp(xx,x,base)
    for s in(1,-1):cord(np.stack([xx,bb-.170+s*.062*np.cos(PI*(xx+1.17)/.156)],1),.013,.0065)
    for s in(1,-1):cord(np.stack([np.full(110,s*(HALF-.075)),np.linspace(.10,3.72,110)],1),.021,.0085)
    pl=place(Mantle(.002))
    for i,xx in enumerate(np.arange(-1.17,1.2,.156)):
        yy=float(np.interp(xx,x,base))-.170;a=.040 if i%2 else .030;b=.056 if i%2 else .040;q=A([(xx,yy-b),(xx+a,yy),(xx,yy+b),(xx-a,yy)])
        if ok(q,.012).all():crisp(m,q,pl,.009,.009,step=.1,thick=.004,bone=w)
    # His device between the shoulders: the crown over the stone, laid on in gold thread.
    dev=lambda pts,o:[(x+o[0],-y+o[1]) for x,y in pts];O=(0,1.36)
    def lay(polys,h=.0095,wd=.008):pierced(m,[A(dev(p,O)) for p in polys],pl,w=wd,h=h,thick=.004,step=.045,bone=w,mat='Gold',relief=lambda x,y,d:np.full(len(x),h),back=None,wear=.3,rimwear=.4)
    big=lozenge(.300,.430,.03,0,6);lay([big+A((0,-.36)),lozenge(.243,.350,.03,0,6)+A((0,-.36))]);sm=lozenge(.150,.215,.03,0,5);lay([sm+A((0,-.36)),lozenge(.103,.150,.03,0,4)+A((0,-.36))])
    lay([lozenge(.050,.072,.05,0,3)+A((0,-.36))])
    for p in crowned(1.0,(0,.165)):lay([p])
def cords(m,G,ol,w,p,wd,h,gap=.012):
    """A cord laid along p, broken wherever the cloth under it is gone."""
    k=inside(ol,p)&(edge_dist(ol,p)>gap);i=0
    while i<len(p):
        if not k[i]:i+=1;continue
        j=i
        while j<len(p) and k[j]:j+=1
        if j-i>5:rib(m,G,p[i:j],wd,h,bone=w,mat='Gold',taper=.0,wear=.4,section=[(-1,-.3),(-.7,.6),(0,1),(.7,.6),(1,-.3)],row=(.5,.62))
        i=j
CREASE=((.35,1.15,2.9,.30,.26,.2),(1.45,-.75,3.7,.24,.22,1.4),(2.35,.95,2.3,.32,.27,2.6),(3.35,-.60,4.1,.22,.22,.9),(4.30,1.05,3.1,.28,.26,2.0),(5.35,-.95,2.6,.25,.24,3.1))
def roll(m):
    """What holds it: the velvet turned over on itself in one heavy cowl across the shoulder blades, between two brooches."""
    p=resample(RL,66);n=len(p);T_=unit(np.gradient(p,axis=0));s=np.linspace(-1,1,n);k=44;th=np.arange(k)*2*PI/k
    up=v3(0,0,1);X=unit(np.cross(T_,up));Y=np.cross(X,T_);r=.036+.050*np.cos(s*PI/2)**.60;R_=[]
    for i in range(n):
        # Folded, not turned on a lathe: creases run along it, drift across it, deepen towards the brooches and close up in the middle.
        t=s[i];f=np.full(k,1.06)
        for a,dr,wb,dp,sg,ph in CREASE:
            c=a+dr*t+.16*math.sin(wb*t+ph);q=(th-c+PI)%(2*PI)-PI;f=f-dp*(.45+.55*abs(math.sin(1.7*t+ph))**.7)*np.exp(-(np.abs(q)/sg)**1.25)
        R_.append(p[i]+(X[i]*np.cos(th)[:,None]*1.04+Y[i]*np.sin(th)[:,None]*.94)*(r[i]*f)[:,None])
    R_=np.stack(R_);m.new();I=m.verts(R_.reshape(-1,3),'Chest',0,0).reshape(n,k);a=np.cross(R_[5,1]-R_[5,0],R_[6,0]-R_[5,0]);m.sheet(I,metric(R_),'Cloth',True,np.dot(a,R_[5,0]-p[5])<0)
    for s_ in(1,-1):
        c=v3(s_*.385,.125,4.600);n_=unit(v3(s_*.62,.10,.78));disc(m,c+n_*.038,n_,(0,0,1),.070,'Chest',lobes=8,dish=.016,ring=.014,seg=32,mat='Gold',boss=0);setting(m,flat(c+n_*.054,unit(np.cross((0,0,1),n_)),np.cross(n_,unit(np.cross((0,0,1),n_)))),.030,.030,.014,'Chest')
# ================================================================ the heraldic fall
class Fall(Surface):
    def __init__(s,lift=0):s.l=lift;s.face(0.,1.,(0,-1,0))
    def pt(s,x,y):
        x=np.asarray(x,float);y=np.asarray(y,float);w=1+.10*smooth(y/1.4);q=x/.27
        f=(.026*smooth((y-.03)/1.2))*(np.cos(PI*2.3*q+.5+.5*np.sin(y*1.1))+.25*np.cos(PI*4.6*q+1.))+.012*np.sin(1.9*y+.4)*smooth(y/.8)
        d=curve([0,.03,.07,.13,.24,.5,1.1,2.0],[.538,.550,.588,.626,.650,.660,.670,.674])(y)-.075*np.abs(q)**2.2*(.5+.5*smooth(y/.3))+f+s.l;return np.stack([x*w,-d,3.150-y],-1)
def tabard(m):
    S=Fall();w=lambda P:(lambda a,b:dict(Root=1-a,Tabard=a*(1-b),Hem=a*b))(smooth((3.050-P[:,2])/.13),smooth((2.62-P[:,2])/.62))
    e=.27;y1=1.80;tear=((-.115,.42,.03,.050,11),(.150,.26,-.02,.036,12));sd=np.linspace(0,1,16);hy=curve([-.27,-.16,-.12,.02,.13,.17,.27],[1.66,1.80,1.77,1.86,1.82,1.76,1.72]);hem=[];cut=sorted(tear)
    for x in np.arange(-e+.015,e-.005,.022):
        for c in list(cut):
            X,long,lean,gape,seed=c
            if x>=X-gape/2:
                t=np.linspace(0,1,max(6,int(long/.045)));y=float(hy(X))-long*t;wide=gape*.5*(1-t)**1.2+.0015;mid=X+lean*t+.010*wob(t*4,seed)*np.sin(PI*t);hem+=[(a-b,c_) for a,b,c_ in zip(mid,wide,y)]+[(a+b,c_) for a,b,c_ in zip(mid,wide,y)][::-1][1:];cut.remove(c)
        if any(abs(x-c[0])<c[3]/2+.008 for c in tear):continue
        hem.append((x,float(hy(x))+.012*float(wob(x*20,14))))
    ol=A([(-e+.003*float(wob(t*7,15)),t*1.66) for t in sd]+hem+[(e+.003*float(wob(t*7,16)),t*1.72) for t in sd[::-1]]+[(x,0) for x in np.linspace(e,-e,10)[1:-1]])
    place=lambda S_:lambda x,y,h:S_.pt(x,y)+S_.n(x,y)*np.asarray(h,float)[:,None]
    pierced(m,[ol],lambda x,y,h:S.pt(x,y)+S.n(x,y)*np.where(np.asarray(h)<0,np.asarray(h)*(.35+.65*smooth((np.asarray(y)-.05)/.15)),h)[:,None],w=.009,h=.007,thick=.020,step=.0216,grain=.36,bone=w,mat='Cloth',back='Lining',wear=0,rimwear=.8)
    G=Fall(.001);ok=lambda p,d:inside(ol,p)&(edge_dist(ol,p)>d)
    for s in(1,-1):
        for off,wd in((.034,.015),(.062,.010)):cords(m,G,ol,w,np.stack([np.full(80,s*(e-off)),np.linspace(.045,1.80,80)],1),wd,.0065)
    x=np.linspace(-e+.03,e-.03,70)
    for off,wd in((.060,.015),(.088,.010)):cords(m,G,ol,w,np.stack([x,hy(x)-off],1),wd,.0065)
    pl=place(Fall(.002))
    def lay(polys,o,h=.0085,wd=.006):pierced(m,[A([(x+o[0],-y+o[1]) for x,y in p]) for p in polys],pl,w=wd,h=h,thick=.003,step=.018,bone=w,mat='Gold',relief=lambda x,y,d:np.full(len(x),h),back=None,wear=.3,rimwear=.4)
    O=(0,.92);lay([lozenge(.128,.205,.03,0,6),lozenge(.099,.160,.03,0,6)],O);lay([lozenge(.066,.107,.03,0,4),lozenge(.043,.071,.03,0,4)],O);lay([lozenge(.020,.034,.05,0,2)],O)
    for p in crowned(.41,(0,.218)):lay([p],O)
    for yy in(1.22,1.33,1.43):
        q=lozenge(.030,.044,.05,0,2)*(1.3-(yy-1.22)*1.4);p=A([(x,-y+yy) for x,y in q])
        if ok(p,.01).all():lay([q],(0,yy))
GROUPS.update(cape=(cape,'Cape'),roll=(roll,'B'),tabard=(tabard,'Cloth'))
