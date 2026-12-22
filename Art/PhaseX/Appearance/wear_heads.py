from wear_beards import *
import starter_armour as SA
F_=SA.Fit(B);SHO=['Chest','Neck','LeftShoulder','RightShoulder','LeftShoulderHelp','RightShoulderHelp','Spine']
def about_head(profile,n=40,m='Metal',at=(0,-.033),oval=(1.,.96),face=None):
    """Turned about the head's own upright axis: profile is (radius, z)."""
    A=np.arange(n)*2*math.pi/n;P=np.array([[[at[0]+r*oval[0]*math.sin(a),at[1]-r*oval[1]*math.cos(a),z] for a in A] for r,z in profile]);return P,A
def dome(prof,n=40,m='Metal',thick=.03,rim=None,cut=None,bend=None,smooth=60,oval=(1.,.96),top=True):
    """An open bowl standing on the head, from its rim up to its crown."""
    P,A=about_head(prof,n,oval=oval);v,f=grid(P,True);k=len(v)
    if top:r=len(prof)-1;v=np.vstack([v,P[-1].mean(0)+[0,0,.0]]);f+=[(r*n+i,r*n+(i+1)%n,k) for i in range(n)]
    f=T.facing(v,f,np.array([0,-.033,2.9]))
    if bend:v=bend(v)
    if cut is not None:v,f,_=T.cut(v,f,cut(v))
    p=solid(part(v,f,m,'Head'),thick,rim=rim);p['smooth']=smooth;return p
def bowl(r0,z0,top,k=9,p=2.2,r_top=.03):
    """Profile of a dome: straight sides rolling over to the crown."""
    t=np.linspace(0,1,k);return [(max(r_top,r0*(1-x**p)**(1/p)),mixed(z0,top,x)) for x in np.sin(t*math.pi/2)*.999]
def band_on(prof_r,z,n=44,wide=.09,thick=.03,m='Trim',oval=(1.,.96),h=0.,tilt=0.,w='Head'):
    A=np.arange(n)*2*math.pi/n;P=np.array([[prof_r*oval[0]*math.sin(a),-.033-prof_r*oval[1]*math.cos(a),z-tilt*math.cos(a)] for a in A]);U=np.array([[math.sin(a),-math.cos(a),0] for a in A]);p=strap(P,U,wide,thick,m,w,closed=True);p['smooth']=40;return p
# ---------------------------------------------------------------- hoods: soft, the head turns inside the drape on the shoulders
def clear_of(v,h,bones=SHO+['LeftUpperArm','RightUpperArm','LeftArmTwist','RightArmTwist'],soft=.02):
    """Moves points out until they stand at least h off the skin."""
    bones=[b for b in bones if b in B.names];q,n,d,_=B.near(v,bones);h=np.broadcast_to(np.asarray(h,float),d.shape);k=h-d;k=np.where(k>-soft,(k+soft)**2/(4*soft),0)*(k<soft)+np.where(k>=soft,k,0);return v+n*k[:,None]
def opening(v,grow=0.):
    """The hood's face: below 0 inside an egg-shaped opening that closes under the chin."""
    x,z=v[:,0],v[:,2];q=np.sqrt((x/(.372+grow))**2+((z-2.955)/np.where(z>2.955,.325+grow,.400+grow))**2);return np.where(v[:,1]<-.02,(q-1)*.35,1.)
def hood(peak=False,rim=.055,inside=False):
    """inside: it goes down into a collar instead of lying over the shoulders."""
    n=72;A=np.arange(n)*360/n-180;top=unit(D(180,.80 if peak else .999));low=-.50;rows=[];K=27 if peak else 13
    thick=lambda z,a:.078+.012*ease((.4-z)/.8)+.03*ease((abs(a)-90)/60)*ease((.5-abs(z-.1))/.5)
    for j in range(1,K+1):
        t=(j/K)**(1.22 if peak else 1.05);row=[]
        for a in A:e=unit(D(a,low));th=math.acos(np.clip(top@e,-1,1));q=unit(top*math.sin((1-t)*th)+e*math.sin(t*th));row.append(head(q,thick(q[2],math.degrees(math.atan2(q[0],-q[1])))))
        rows.append(row)
    def loop(z,rx,ry,y0,dip=0.):return [np.array([math.sin(math.radians(a))*rx,y0-math.cos(math.radians(a))*ry,z-dip*max(0,math.cos(math.radians(a)))]) for a in A]
    if inside:rows+=[loop(2.570,.352,.366,-.050),loop(2.505,.272,.262,-.026),loop(2.445,.236,.212,.002),loop(2.375,.240,.214,.010)]
    else:rows+=[loop(2.565,.400,.392,-.018),loop(2.485,.372,.352,.0),loop(2.42,.405,.350,.010,.01),loop(2.355,.49,.360,.015,.03),loop(2.28,.572,.374,.02,.05),loop(2.19,.628,.390,.022,.07),loop(2.10,.655,.405,.024,.09)]
    P=np.array(rows);v,f=grid(P,True);k=len(v);v=np.vstack([v,head(top,thick(top[2],180))]);f+=[((i+1)%n,i,k) for i in range(n)];f=T.facing(v,f,np.array([0,0,2.7]))
    # broad soft folds from the neck down, deeper toward the hem
    a=np.degrees(np.arctan2(v[:,0],-(v[:,1]-.02)));g=ease((2.44-v[:,2])/.30);fold=(np.sin(np.radians(a*8+20*np.sin(np.radians(a*2))))*.020+np.sin(np.radians(a*3+40))*.010)*g;o=unit(np.stack([v[:,0]/.6**2,(v[:,1]-.02)/.38**2,0*v[:,0]],1));v=v+o*fold[:,None]
    if inside:g=0*g;v=v-o*fold[:,None]
    else:dn=v[:,2]<2.46;v[dn]=clear_of(v[dn],.034+.044*ease((2.44-v[dn,2])/.10))
    if peak:
        # the crown runs back into a long soft point that hangs down behind
        ax=unit(np.array([0,.60,.80]));A0=60.;d=unit(v-C);ang=np.degrees(np.arccos(np.clip(d@ax,-1,1)));u=np.clip(1-ang/A0,0,1);r0=.53*math.sin(math.radians(A0));c0=C+ax*.53*math.cos(math.radians(A0))
        path=T.curve([c0,c0+ax*.20,C+np.array([0,.55,.49]),C+np.array([0,.76,.38]),C+np.array([0,.90,.14]),C+np.array([0,.95,-.12])],60);s=np.linspace(0,1,60);c=np.stack([np.interp(u**.9,s,path[:,i]) for i in range(3)],1);tn=unit(np.gradient(path,axis=0));t_=unit(np.stack([np.interp(u**.9,s,tn[:,i]) for i in range(3)],1))
        e=v-C;e=e-(e@ax)[:,None]*ax;e=unit(e+1e-9);x_=np.array([1.,0,0]);y_=np.cross(ax,x_);cx,cy=e@x_,e@y_;up=np.cross(t_,x_);q=c+(x_[None]*cx[:,None]+unit(up)*cy[:,None])*(r0*((1-u)**1.55*.86+.08*(1-u))+.030*np.sqrt(np.clip((1-u)/.09,0,1)))[:,None];w=ease(u/.50)[:,None]*(v[:,2]>2.6)[:,None];v=v*(1-w)+q*w
    v,f,_=T.cut(v,f,opening(v));p=part(v,f,'Cloth','Head');p['w']=drape(v);s=solid(p,.030,rim='Cloth');s['smooth']=70
    if peak:   # the lining stays inside where the tail is thinner than the cloth
        k=len(v);o=p['v'];m=np.linalg.norm(o[:,None]-path[None],axis=2);i=m.argmin(1);r=m[np.arange(k),i];t=(r<.075)&(i>18);s['v'][k:2*k][t]=o[t]+(path[i[t]]-o[t])*np.minimum(.62,.030/np.maximum(r[t],1e-4))[:,None]
    t=trim(p,rim,.020,'Trim',.034,pick=lambda q:q[:,2].max()>2.8)
    for q in t:q['smooth']=60
    h=[] if inside else trim(p,.045,.014,'Trim',.034,pick=lambda q:q[:,2].max()<2.4)
    for q in h:q['smooth']=60
    return [s]+t+h
def drape(v,top=2.60,low=2.40):
    """The head's above the neck, the shoulders' below it."""
    t=ease((top-v[:,2])/(top-low));w=B.weights(v,None);keep=[B.names.index(b) for b in SHO if b in B.names];q=np.zeros_like(w);q[:,keep]=w[:,keep];q[:,CH]+=.25;q/=q.sum(1,keepdims=True);q*=t[:,None];q[:,HAIR]+=1-t;return q
def cowl():return hood()
def peaked():return hood(True)
def cowl_in():return hood(inside=True)
def peaked_in():return hood(True,inside=True)
# ---------------------------------------------------------------- helmets
HX=.44  # brim heights: the rim stands just above the eyes
def rivets(r,z,n,oval=(1,.96),s=.018,skip=None,m='Trim'):
    o=[]
    for i in range(n):
        a=(i+.5)*2*math.pi/n;d=np.array([math.sin(a),-math.cos(a),0])
        if skip and skip(math.degrees(a)):continue
        o.append(stud(np.array([r*oval[0]*d[0],-.033+r*oval[1]*d[1],z]),d,s,s*.8,m,'Head',7))
    return o
def kettle():
    b=dome([(.70,3.045),(.655,3.075),(.60,3.10),(.555,3.13)]+bowl(.535,3.16,3.625,10,2.5)[0:],44,'Metal',.028);r=band_on(.548,3.185,wide=.065,thick=.030,m='Trim');q=[b,r]+rivets(.566,3.185,14)
    # the ridge over the crown, and the strap under the chin
    q.append(strap(curve([(0,-.555,3.22),(0,-.46,3.45),(0,-.25,3.605),(0,-.03,3.645),(0,.19,3.605),(0,.39,3.45),(0,.49,3.22)],22),unit(np.array([(0,-1,.2),(0,-.8,.6),(0,-.4,.9),(0,0,1),(0,.4,.9),(0,.8,.6),(0,1,.2)]))[np.clip(np.round(np.linspace(0,6,22)).astype(int),0,6)],.075,.030,'Metal','Head'))
    q[-1]['smooth']=40;return q+chin()
def chin():
    """A leather strap from both sides of a helmet, under the chin."""
    P=curve([(.485,-.05,3.02),(.482,-.09,2.86),(.440,-.14,2.70),(.33,-.21,2.545),(.17,-.275,2.458),(0,-.30,2.432),(-.17,-.275,2.458),(-.33,-.21,2.545),(-.440,-.14,2.70),(-.482,-.09,2.86),(-.485,-.05,3.02)],40);q,n,d,_=B.near(P,['Head']);P=P+n*(.016-d)[:,None];q,n,d,_=B.near(P,['Head']);P=P+n*(.016-d)[:,None];n=T.unit(n+.5*np.roll(n,1,0)+.5*np.roll(n,-1,0));p=strap(P,n,.050,.020,'Leather','Head');p['smooth']=40;return [p]
def nasal():
    prof=[(.548,3.04),(.550,3.10)]+[(r,z) for r,z in bowl(.545,3.16,3.72,11,1.75)];q=[dome(prof,44,'Metal',.028)];q.append(band_on(.556,3.095,wide=.105,thick=.030,m='Trim'));q+=rivets(.574,3.095,16,skip=lambda a:a<14 or a>346)
    # four ribs to the point
    for a in (0,90,180,270):
        r=math.radians(a);pr=[(.556,3.14)]+[(x+.010,z+.004) for x,z in bowl(.545,3.16,3.72,11,1.75)];P=np.array([[x*math.sin(r),-.033-x*.96*math.cos(r),z] for x,z in pr]);U=unit(np.gradient(P,axis=0));U=np.array([unit(np.cross(np.array([math.cos(r),math.sin(r),0]),u)) for u in U]);U=np.where((U@np.array([0,0,1.]))[:,None]<-.2,-U,U);U=np.where(((U*np.array([math.sin(r),-math.cos(r),.4])).sum(1)<0)[:,None],-U,U);p=strap(P,U,.062,.026,'Trim','Head');p['smooth']=40;q.append(p)
    q.append(turned([(.050,-.02),(.050,.015),(.030,.040),(.018,.075),(.004,.095)],(0,-.033,3.72),(0,0,1),'Trim','Head',12))
    # the nose bar, narrow enough to pass between the eyes
    P=np.array([[0,-.605,3.10],[0,-.600,2.99],[0,-.588,2.88],[0,-.575,2.79]]);p=strap(P,(0,-1,.05),.062,.034,'Metal','Head',taper=[1.5,.95,.90,1.25]);p['smooth']=40;q.append(p)
    # mail from the rim to the shoulders at the sides and back
    n=33;A=np.linspace(64,296,n);S=[]
    for z,rx,ry,y0 in ((3.055,.530,.515,-.033),(2.90,.520,.505,-.03),(2.74,.500,.480,-.02),(2.60,.475,.440,-.0),(2.50,.480,.420,.01),(2.42,.505,.415,.015)):S.append([(rx*math.sin(math.radians(a)),y0-ry*math.cos(math.radians(a)),z) for a in A])
    v,f=grid(np.array(S));p=part(v,T.facing(v,f,np.array([0,0,2.7])),'Metal','Head');p=solid(p,.022);p['smooth']=60;q.append(p);h=[]
    for j,z in enumerate(np.arange(2.98,2.44,-.075)):
        k=30;w=np.interp(z,[2.42,2.50,2.60,2.74,2.90,3.055],[.505,.480,.475,.500,.520,.530])
        for i in range(k):
            a=math.radians(66+(i+.5*(j%2))*228/k);d=np.array([math.sin(a),-math.cos(a),0]);u=np.array([math.cos(a),math.sin(a),0]);c=np.array([w*d[0],-.02+w*.955*d[1],z]);h.append(cord([c+u*.030*math.cos(t)+np.array([0,0,-.026*math.sin(t)])+d*.012 for t in np.linspace(0,math.pi,5)],.0075,'Ink','Head',4,ends=False))
    return q+h
def crested():
    prof=[(.540,3.045),(.545,3.10)]+[(r,z) for r,z in bowl(.540,3.16,3.62,10,2.35)];q=[dome(prof,44,'Metal',.028)];q.append(band_on(.553,3.075,wide=.070,thick=.030,m='Trim'))
    # cheek plates and a neck guard, one sheet open at the face
    n=35;A=np.linspace(58,302,n);S=[]
    low=lambda a:2.60-.10*bump(min(abs(a-72),abs(a-288)),0,20)+.10*bump(a,180,60)
    for t in np.linspace(0,1,6):S.append([(lambda d,z:(mixed(.535,.490+.075*bump(a,180,52),t)*d[0],-.033+mixed(.516,.470+.10*bump(a,180,52),t)*d[1],z))(np.array([math.sin(math.radians(a+(6*t if a<180 else -6*t)*bump(min(abs(a-58),abs(a-302)),0,20))),-math.cos(math.radians(a))]),mixed(3.06,low(a),t)) for a in A])
    v,f=grid(np.array(S));p=part(v,T.facing(v,f,np.array([0,0,2.8])),'Metal','Head');s=solid(p,.026);s['smooth']=60;q+=[s];tr=trim(p,.040,.018,'Trim',.028)
    for x in tr:x['smooth']=50
    q+=tr
    # the crest: a holder over the crown and a brush of dyed hair in it
    b=np.linspace(28,206,24);cy,cz=-.033,3.06;ln=lambda r:np.array([[0,cy-math.cos(math.radians(x))*.545*r,cz+math.sin(math.radians(x))*.565*r] if x<=180 else [0,cy-math.cos(math.radians(x))*.545*r,cz+math.sin(math.radians(x))*.565*r] for x in b]);U=unit(ln(1)-np.array([0,cy,cz]));q.append(dict(strap(ln(1.02),U,.085,.045,'Trim','Head'),smooth=40))
    hh=lambda x:.13+.11*math.sin(math.pi*np.clip((x-20)/200,0,1))**.7;m=61;bb=np.linspace(30,204,m);R0=[];R1=[]
    side=[];prof_=[(-.034,0),(-.050,.45),(-.040,.85),(0,1.),(.040,.85),(.050,.45),(.034,0)];S=[]
    for i,x in enumerate(bb):
        r=math.radians(x);d=np.array([0,-math.cos(r)*.545,math.sin(r)*.565]);u=unit(np.array([0,-math.cos(r)/.545,math.sin(r)/.565]));o=np.array([0,cy,cz])+d*1.03;k=hh(x)*(1-.13*(1-tooth(i/4)));S.append([o+np.array([a,0,0])*(1-.18*(1-tooth(i/4)))+u*(h*k+.012) for a,h in prof_])
    v,f=grid(np.array(S));n_=len(prof_);f+=[(0,2,1),(0,3,2),(0,4,3),(0,5,4),(0,6,5)]+[((m-1)*n_,(m-1)*n_+i,(m-1)*n_+i+1) for i in range(1,6)];p=part(v,T._signed(v,f+[(i*n_,(i+1)*n_,(i+1)*n_+n_-1,i*n_+n_-1) for i in range(m-1)]),'Cloth','Head');p['smooth']=60;q.append(p);return q
# ---------------------------------------------------------------- hats that leave the brows free: they perch above them
def tipped(v,deg,at=(0,-.0,3.33),ax=(1,0,0)):return (v-np.asarray(at))@T.about(np.asarray(ax,float),math.radians(deg)).T+np.asarray(at)
def pointed():
    def bend(v):
        t=np.clip((v[:,2]-3.45)/.80,0,1);v=v.copy();v[:,1]+=.34*t**2;v[:,2]-=.10*t**3;v[:,0]+=.10*t**2;return v
    rim=lambda a:.0
    cone=[(.80,3.335),(.70,3.350),(.60,3.352),(.50,3.350),(.425,3.365),(.395,3.42),(.365,3.52),(.325,3.63),(.272,3.75),(.225,3.87),(.165,3.99),(.105,4.10),(.045,4.19)];P,A=about_head(cone,48);v,f=grid(P,True);k=len(v);n=48;r=len(cone)-1;v=np.vstack([v,[0,-.033,4.215]]);f+=[(r*n+i,r*n+(i+1)%n,k) for i in range(n)];f=T.facing(v,f,np.array([0,0,3.3]))
    a=np.arctan2(v[:,0],-(v[:,1]+.033));rr=np.hypot(v[:,0],v[:,1]+.033);wv=ease((rr-.45)/.35);v[:,2]+=wv*(.040*np.sin(a*3+.6)-.030);t=np.clip((v[:,2]-3.45)/.8,0,1);v[:,2]+=0;cr=1+.05*np.sin((v[:,2]-3.4)*26)*ease((v[:,2]-3.55)/.1)*(1-t);v[:,0]*=cr;v[:,1]=(v[:,1]+.033)*cr-.033;v=bend(v);p=part(v,f,'Cloth','Head');s=solid(p,.030);s['smooth']=65;q=[s]+[dict(x,smooth=60) for x in trim(p,.045,.016,'Trim',.034)]
    b=band_on(.418,3.415,wide=.085,thick=.026,m='Leather');q.append(b);q+=[dict(x,smooth=50) for x in T.buckle(np.array([0,-.033-.405*.96-.022,3.415]),(0,-1,.12),(0,0,1),.135,.125,'Trim','Head',.014)]
    for x in q:x['v']=tipped(x['v'],7)
    return q
def wide():
    prof=[(.86,3.36),(.76,3.345),(.64,3.335),(.52,3.335),(.440,3.350),(.418,3.40),(.405,3.49),(.385,3.57),(.33,3.625),(.24,3.63),(.12,3.61)];P,A=about_head(prof,48);v,f=grid(P,True);k=len(v);n=48;r=len(prof)-1;v=np.vstack([v,[0,-.033,3.60]]);f+=[(r*n+i,r*n+(i+1)%n,k) for i in range(n)];f=T.facing(v,f,np.array([0,0,3.3]))
    a=np.arctan2(v[:,0],-(v[:,1]+.033));rr=np.hypot(v[:,0],v[:,1]+.033);wv=ease((rr-.46)/.40);v[:,2]+=wv*(.115*np.abs(np.sin(a))**2.2-.055*np.abs(np.cos(a)));c=ease((v[:,2]-3.52)/.08)*(rr<.40);v[:,2]-=c*.075*np.exp(-(v[:,0]/.10)**2);v[:,0]*=1-.10*c*np.exp(-((v[:,1]+.40)/.16)**2)
    p=part(v,f,'Cloth','Head');s=solid(p,.030);s['smooth']=65;q=[s]+[dict(x,smooth=60) for x in trim(p,.038,.014,'Leather',.034)];q.append(band_on(.428,3.405,wide=.085,thick=.026,m='Leather'))
    # a feather in the band
    base=np.array([.40,.02,3.42]);sp=curve([base,base+(.05,.10,.16),base+(.05,.27,.30),base+(-.0,.47,.36)],17);T_,U,S_=T.frames(sp,(1,0,.2));L,Rr=[],[]
    w_=.075*np.sin(np.linspace(.12,math.pi,17))**.7*(1-.0*np.linspace(0,1,17));up=[p_+np.cross(t,(1,0,.0))*w for p_,t,w in zip(sp,T_,w_)];dn=[p_-np.cross(t,(1,0,.0))*w for p_,t,w in zip(sp,T_,w_)];S=np.array([dn,[p_+np.array([.014,0,0]) for p_ in sp],up]);g=np.array([dn,[p_-np.array([.014,0,0]) for p_ in sp],up]);v1,f1=grid(S);v2,f2=grid(g);vv=np.vstack([v1,v2]);ff=f1+[tuple(i+len(v1) for i in t[::-1]) for t in f2];q.append(dict(part(vv,T._signed(vv,ff),'Trim','Head'),smooth=30))
    for x in q:x['v']=tipped(x['v'],5)
    return q
bandana_line=lambda a:mixed(.755,mixed(.30,-.30,ease((abs(wrap(a))-95)/70)),ease((abs(wrap(a))-28)/62))
def bandana():
    L=bandana_line;c=cap(L,.040,m='Cloth',crown=(180,.97),n=72,rows=11);v=c['v'];a=np.degrees(np.arctan2(v[:,0],-(v[:,1]+.033)));o=out(v);t=ease((abs(a)-70)/80);c['v']=v+o*(np.sin(np.radians(abs(a)*0+v[:,2]*0+(a*0)))*.0+.012*np.sin((v[:,2]*1.0+np.abs(v[:,0])*.9)*34)*t)[:,None]
    n=60;A=np.arange(n)*360/n-180;P=np.array([head(D(x,L(x)+.035),.046) for x in A]);b=dict(strap(P,out(P),.085,.026,'Trim','Head',closed=True),smooth=50);k=head(D(180,L(180)+.03),.075);q=[c,b,ball(k,.070,m='Trim',squash=(1.1,.8,.9),n=10,k=6)]
    for s in (1,-1):q.append(fall([k,k+(s*.07,.05,-.09),k+(s*.12,.045,-.21),k+(s*.10,.07,-.33)],.135,.024,10,m='Trim',up=(0,1,.2),tip=.55,root=.35,peak=.55))
    return q
def crown():
    n=8;k=6;N=n*k;A=np.arange(N)*2*math.pi/N;r0=.352;z0=3.338;tip=lambda i:(1-abs((i%k)/k*2-1))**1.0;P=[]
    for t in (0,.35,1.):P.append([(lambda r,z:(r*math.sin(a),-.018-r*.97*math.cos(a),z))(r0+.052*t,z0+t*(.090+.130*tip(i))) for i,a in enumerate(A)])
    v,f=grid(np.array(P),True);p=part(v,T.facing(v,f,np.array([0,0,3.4])),'Trim','Head');s=dict(solid(p,.030),smooth=35);q=[s]
    for i in range(n):a=A[i*k+k//2];d=np.array([math.sin(a),-math.cos(a),0]);q.append(ball(np.array([(r0+.056)*d[0],-.018+(r0+.056)*.97*d[1],z0+.232]),.026,m='Trim',n=8,k=6));a=A[i*k];d=np.array([math.sin(a),-math.cos(a),0]);q.append(ball(np.array([(r0+.022)*d[0],-.018+(r0+.022)*.97*d[1],z0+.050]),.026,m='Cloth',n=8,k=6,squash=(1,1,1.2)))
    q.append(dict(band_on(r0+.006,z0+.010,wide=.036,thick=.034,m='Trim',oval=(1,.97))));q[-1]['v'][:,1]+=.015
    for x in q:x['v'][:,1]+=.0
    return q
HATS=dict(Hood_Cowl=cowl,Hood_Peaked=peaked,Helm_Kettle=kettle,Helm_Nasal=nasal,Helm_Crested=crested,Hat_Pointed=pointed,Hat_Wide=wide,Hat_Bandana=bandana,Hat_Crown=crown)
CUTS_IN=dict(Hood_Cowl_In=cowl_in,Hood_Peaked_In=peaked_in)
