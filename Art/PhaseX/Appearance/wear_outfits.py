"""Plain clothes, so nobody has to stand about bare. Each outfit comes in up to four parts (Top, Arms, Legs, Feet); a part is put away while
armour is worn there."""
from wear_extras import *
from starter_armour import vest,sleeves,trousers,boots,cuffed,round_limb,skirt,flap,vee
sleeve,plate=T.sleeve,T.plate
def S_(p,a=60):p['smooth']=a;return p
def many(L,a=60):return [S_(p,a) for p in L]
neck_=lambda q:abs(q[:,0]).max()<.36 and q[:,2].min()>1.75
hem_=lambda q:q[:,2].max()<1.75
def front(zs,h,a=90.):return np.array([f_.on(z,a,h) for z in zs])
def buttons(zs,h,m='Trim',a=90.,r=.024):return [S_(stud(f_.on(z,a,h),f_.outw(a),r,.022,m,B.weights(f_.on(z,a,0)[None],['Chest','Spine','Hips'])[0:1].repeat(1,0) if False else ('Chest' if z>1.86 else 'Spine' if z>1.62 else 'Hips'),10),50) for z in zs]
def leg_cuff(z0,z1,h0,h1,m,thick=.028,rim=None):
    """A turned-down cuff between two heights on both legs."""
    u=lambda z:f_.leg.S[-1]*(1-(z-f_.leg.C[-1][2])/(f_.leg.C[0][2]-f_.leg.C[-1][2]));return both([S_(cuffed(f_,u(z1),u(z0),h1,h0,m,thick,rim=rim))],B)
def spiral(tube,u0,u1,turns,wide,h,m,w,thick=.018,start=40,n=None,ripple=.004):
    """A strip wound round a limb."""
    n=n or int(20*turns);q=np.linspace(0,1,n);u=mixed(u0,u1,q);A=q*360*turns+start;P=np.array([tube.at(a,b,h+ripple*math.sin(b/57)) for a,b in zip(u,A)]);c=np.array([tube.frame(a)[0] for a in u]);return S_(strap(P,unit(P-c),wide,thick,m,w if w is not None else tube.w(P)),40)
LEGS=['Hips','Spine','LeftHipHelp','RightHipHelp','LeftUpperLeg','RightUpperLeg','LeftLowerLeg','RightLowerLeg']
def skirts(z0,z1,m,flare,h0=.05,lap=6,rows=7,n=26,thick=.02,rim='Trim',edge=.05,clear=.044):
    """A skirt in two halves, the left lapping over the right before and behind; each half goes with its own thigh and stands clear of it."""
    out_=[]
    for s in(1,-1):
        P=[]
        for r in range(rows+1):
            t=r/rows;row_=[]
            for j in range(n+1):
                a=-90-lap+(180+2*lap)*j/n;z=mixed(z0,z1,t);b=f_.on(max(z,1.40),-a if s>0 else 180+a,h0,.12);q=max(0,z0-z);k=flare*q*(1+.25*max(0,math.cos(math.radians(a))))+(0 if s>0 else -.012*ease(t*4));d=unit(np.array([b[0],b[1]*1.25,0]));c=b+d*k;c[2]=z;row_.append(c)
            P.append(row_)
        v,g=grid(np.array(P));lo=v[:,2]<z0-.02;v[lo]=clear_of(v[lo],clear-(0 if s>0 else .010),LEGS,.02);p=part(v,T.facing(v,g,np.array([0,0,v[:,2].mean()])),m,'Hips');p=smoothed(p,1);p['w']=SA.falls(f_,p['v'],z0,z1,'LeftUpperLeg' if s>0 else 'RightUpperLeg');out_.append(S_(solid(p,thick,rim=rim),65))
        if rim:out_+=many(trim(p,edge,.014,rim,thick+.004))
    return out_
def tunic():
    c=vest(f_,'Wear',.036,low=1.47,neck=vee(2.390,.17,.115),hole=.24);top=[S_(solid(c,.022,inside=False),65)]+many(trim(c,.050,.014,'Trim',pick=neck_))
    # a laced slit at the neck
    for z in(2.215,2.262):
        w=.030+(z-2.18)*.30
        for s in(1,-1):a,b=f_.on(z,90-s*w*120,.060),f_.on(z+.042,90+s*(w+.012)*120,.060);top.append(S_(cord([a,(a+b)/2+(0,-.010,0),b],.0085,'Leather','Chest',6,up=(0,-1,0)),80))
    sl=sleeve(f_.arm,np.linspace(-.075,.315,10),lambda u,a:.027+.034*ease(u/.30)-.020*ease(-u/.07),'Wear',26);top+=both([S_(solid(sl,.018),65)]+many(trim(sl,.042,.014,'Trim',.022,pick=lambda q:np.linalg.norm(q.mean(0)-f_.ua)>.18)),B)
    # the skirt; a short one for wear over padded or plated legs, which would stand through the long one (Short)
    long_=skirts(1.545,1.10,'Wear',.20,h0=.050);short=skirts(1.535,1.335,'Wear',.42,h0=.054,lap=3,rows=4,n=22,thick=.024,edge=.036,clear=.055)
    top.append(S_(SA.belt(f_,1.553,.056,.082,'Leather',.030),40));o=f_.on(1.553,90,.074);top+=many(T.buckle(o,f_.outw(90),(0,0,1),.125,.115,'Trim','Hips',.013),40);top.append(S_(strap(curve([f_.on(1.553,78,.082),f_.on(1.535,70,.088),f_.on(1.47,67,.094),f_.on(1.40,66,.100)],8),[f_.outw(68)]*8,.060,.020,'Leather','Hips'),40))
    legs=[S_(solid(trousers(f_,'Wool',.017,foot=.24),.014,inside=False),65)]
    sh=boots(f_,'Leather',.027,.33,sole='LeatherDark');up=shell(B,lambda P,W:np.minimum(.33-P[:,2],(f_.share(W,'LowerLeg','Foot','Toes')-.5)*.5),lambda P:.031,m='Leather',soft=8,level=0);return dict(Top=top+long_,Short=top+short,Legs=legs,Feet=many(sh,70)+many(trim(up,.050,.018,'LeatherDark',.030,pick=lambda q:q[:,2].mean()>.2)))
def shirt():
    c=vest(f_,'Linen',.030,low=1.45,neck=vee(2.395,.20,.125));top=[S_(solid(c,.020,inside=False),65)]
    # the collar: it stands a little at the neck and lies open on the waistcoat, ending in two points
    A=np.linspace(-157,157,49);P=[]
    for t in np.linspace(0,1,6):
        row=[]
        for a in A:
            r=math.radians(a);k=abs(a)/157;d=np.array([math.sin(r)*1.05,math.cos(r)*.92,0]);base=np.array([.262*math.sin(r),.014+.236*math.cos(r),2.402-.066*(1-math.cos(r))/2]);long_=mixed(.054,.150,ease((k-.50)/.50));up=.042*math.sin(math.pi*min(1,t*2.0))*(t<.5)*(1-.6*k);row.append(base+d*(.010+long_*t*.80)+np.array([0,-.030*t*ease((k-.7)/.3),up-long_*.85*t*t]))
        P.append(row)
    v,g=grid(np.array(P));v=clear_of(v,.074+.012*ease((v[:,2]-2.30)/-.08),['Chest','Neck','LeftShoulder','RightShoulder'],.02);v[:len(A)]=np.array(P[0]);p=part(v,T.facing(v,g,np.array([0,0,2.20])),'Linen','Chest');p=smoothed(p,1);p['w']=B.weights(p['v'],['Chest','Neck','LeftShoulder','RightShoulder']);top.append(S_(solid(p,.018),60))
    # sleeves: full, gathered into a roll above the elbow
    e=f_.elbow;sl=sleeve(f_.arm,np.linspace(-.075,e-.090,12),lambda u,a:.024+.046*math.sin(math.pi*min(1,max(0,(u-.01)/(e-.105))))**.75-.018*ease(-u/.07),'Linen',26);roll=sleeve(f_.arm,np.linspace(e-.155,e-.060,6),lambda u,a:.036+.026*math.sin(math.pi*np.clip((u-e+.155)/.095,0,1)),'Linen',26);top+=both([S_(solid(sl,.016,inside=False),70),S_(solid(roll,.028),70)],B)
    # the waistcoat, buttoned below an open breast
    low=lambda P:1.435-.085*np.exp(-((np.abs(P[:,0])-.085)/.055)**2)*(P[:,1]<0)
    w=vest(f_,'Wear',.056,low=low,neck=lambda P:2.385-np.where(P[:,1]<.0,np.maximum(0,1-np.abs(P[:,0])/.235),0)*.50*ease(-P[:,1]/.12),hole=.52);top+=[S_(solid(w,.024,inside=False,rim='Trim'),65)]+many(trim(w,.040,.013,'Trim',.026))
    zs=np.linspace(1.80,1.47,5);P=front(np.linspace(1.885,1.40,9),.062);top.append(S_(strap(P,[(0,-1,0)]*9,.050,.020,'Wear',f_.trunkw(P)),40));top+=buttons(zs,.076)
    for s in(1,-1):   # a pocket flap each side
        o=f_.on(1.60,90-s*38,.066);n=f_.outw(90-s*38);x=np.cross((0,0,1.),n);top.append(S_(block((.150,.022,.050),.010,o,np.stack([x,n,(0,0,1.)],1),'Trim','Spine',2),50))
    legs=[S_(solid(trousers(f_,'Wool',.024,foot=.40,bag=.030),.016,inside=False),65)]
    bt=boots(f_,'Leather',.037,.60,sole='LeatherDark')
    for p in bt:   # a wider top, for padded or mailed legs inside it
        k=ease((p['v'][:,2]-.40)/.07);_,n,_d,_w=B.near(p['v']);p['v']=p['v']+n*(.012*k)[:,None]
    feet=many(bt,70)+leg_cuff(.515,.630,.070,.060,'LeatherDark')+both([S_(round_limb(f_.leg,f_.ankle-.09,.044,.048,'LeatherDark','LeftLowerLeg',.022),40)]+many(T.buckle(f_.leg.at(f_.ankle-.09,20,.062),f_.leg.at(f_.ankle-.09,20,1)-f_.leg.at(f_.ankle-.09,20,0),(0,0,1),.075,.078,'Metal','LeftLowerLeg',.009),40),B)
    return dict(Top=top,Legs=legs,Feet=feet)
def wraps():
    top=[]
    for i,(z,t) in enumerate(((1.760,.018),(1.835,-.016),(1.905,.014),(1.975,-.012))):top.append(S_(SA.belt(f_,z,.022+.004*(i%2),.098,'Linen',.018,tilt=t),50))
    # one band over the shoulder
    for L_ in([(-.300,.030,2.335),(-.275,-.140,2.285),(-.200,-.245,2.170),(-.080,-.285,2.040),(.080,-.285,1.920),(.230,-.225,1.830)],[(-.300,.030,2.335),(-.275,.180,2.285),(-.200,.265,2.160),(-.080,.285,2.030),(.080,.275,1.910),(.230,.215,1.830)]):
        P=curve(L_,24)
        for _ in range(2):q_,n,d,_w=B.near(P,['Chest','Spine','Neck','LeftShoulder','RightShoulder']);P=P+n*(.026-d)[:,None]
        n=T.unit(n+.6*np.roll(n,1,0)+.6*np.roll(n,-1,0));top.append(S_(strap(P,n,.105,.018,'Linen',B.weights(P,['Chest','Spine','Neck','LeftShoulder','RightShoulder'])),50))
    # the breeches; the sash and its ends (left off under armour, which has a belt: Slim)
    slim=[S_(solid(trousers(f_,'Wear',.040,top=1.56,foot=.50,bag=.055),.018,inside=False),70)];legs=list(slim)
    for z,h,t in((1.575,.050,.016),(1.520,.058,-.014)):legs.append(S_(SA.belt(f_,z,h,.100,'Cloth',.034,tilt=t),50))
    k=f_.on(1.545,38,.110);legs.append(ball(k,.068,'Cloth','Hips',12,8,(1.1,.8,1.)))
    for dx,l,w in((.040,.42,.120),(-.035,.31,.105)):
        o=f_.outw(38);x=np.cross((0,0,1.),o);P=curve([k,k+x*dx+o*.030+np.array([0,0,-.08]),k+x*dx*1.6+o*.034+np.array([0,0,-l*.55]),k+x*dx*2.0+o*.026+np.array([0,0,-l])],11);t=np.linspace(0,1,11);p=strap(P,np.repeat(o[None],11,0),w,.026,'Cloth','Hips',taper=.5+.5*ease(t*3));W=np.zeros((len(p['v']),len(B.names)));g=ease((k[2]-.04-p['v'][:,2])/.30)*.75;W[:,ID['Hips']]=1-g;W[:,ID['LeftUpperLeg']]=g;p['w']=W;legs.append(S_(p,50))
    u=lambda z:f_.leg.S[-1]*(1-(z-f_.leg.C[-1][2])/(f_.leg.C[0][2]-f_.leg.C[-1][2]))
    calf=[spiral(f_.leg,u(.56),u(.215),4.6,.088,.024,'Linen','LeftLowerLeg',.018,30)]      # with the feet, so that boots take their place
    # and a turn over the instep, from one side of the ankle to the other
    at=lambda z,a:f_.leg.at(u(z),a,.04)*(1,1,0)+np.array([0,0,z]);P=curve([at(.120,-25),at(.165,20),at(.226,66),at(.226,114),at(.165,160),at(.120,205)],20);q_,n,d,_w=B.near(P,['LeftFoot','LeftLowerLeg']);n=T.unit(n+.7*np.roll(n,1,0)*(np.arange(20)>0)[:,None]+.7*np.roll(n,-1,0)*(np.arange(20)<19)[:,None]);P=q_+n*(.016+.022*np.sin(np.linspace(0,math.pi,20))**.6)[:,None];calf=both(calf+[S_(strap(P,n,.105,.018,'Linen',B.weights(P,['LeftFoot','LeftLowerLeg'])),50)],B)
    L=f_.arm;arms=both([spiral(L,f_.elbow+.115,f_.wrist-.020,4.2,.080,.016,'Linen','LeftLowerArm',.018,60)],B)
    fl=lambda P,n:(.016+.007*np.abs(np.sin((P[:,1]*1.0+P[:,2]*.35)*34)))*(1-.55*np.clip(-n[:,2],0,1))
    ft=shell(B,lambda P,W:np.minimum(np.minimum(.255-P[:,2],P[:,1]+.235),(f_.share(W,'LowerLeg','Foot','Toes')-.5)*.5),fl,m='Linen',soft=8,relax=1);ft['v'][:,2]=np.maximum(ft['v'][:,2],-.012);return dict(Top=top,Arms=arms,Legs=legs,Slim=slim,Feet=[S_(solid(ft,.016,inside=False),45)]+calf)
def doublet():
    c=vest(f_,'Wear',.042,low=1.47,neck=lambda P:2.400+0*P[:,0]);top=[S_(solid(c,.024,inside=False),65)]
    # raised seams that run from the shoulders to a point at the waist, and the buttons
    for s in(1,-1):
        for a0,a1 in((62,80),(24,58)):
            z=np.linspace(2.20,1.50,14);A=np.array([90-s*(90-mixed(a0,a1,ease(q))) for q in np.linspace(0,1,14)]);P=np.array([f_.on(b,a,.046) for b,a in zip(z,A)]);top.append(S_(cord(P,.0135,'Trim',f_.trunkw(P),7),80))
    P=front(np.linspace(2.335,1.49,16),.048);top.append(S_(strap(P,[(0,-1,0)]*16,.066,.022,'Wear',f_.trunkw(P)),40));top+=buttons(np.linspace(2.285,1.62,8),.064,r=.022)
    # a frill that stands up round the neck, inside whatever is worn over the shoulders
    n=120;R_=[]
    for t in np.linspace(0,1,4):R_.append([[(.262+.036*t+.013*t*math.sin(a*20))*math.sin(a),.012+(.236+.034*t+.013*t*math.sin(a*20))*math.cos(a),2.415+.062*t-.050*(1-math.cos(a))/2] for a in np.arange(n)*2*math.pi/n])
    v,g=grid(np.array(R_),True);p=part(v,T.facing(v,g,np.array([0,0,2.43])),'Linen','Chest');top.append(S_(solid(p,.012),60));top.append(S_(cord(np.array([[.268*math.sin(a),.012+.241*math.cos(a),2.405-.048*(1-math.cos(a))/2] for a in np.arange(40)*2*math.pi/40]),.026,'Wear','Chest',8,True),80))
    top+=skirts(1.535,1.335,'Wear',.42,h0=.054,lap=3,rows=4,n=22,thick=.024,edge=.036,clear=.055)
    top.append(S_(SA.belt(f_,1.545,.064,.070,'LeatherDark',.028),40));top+=many(T.buckle(f_.on(1.545,90,.082),f_.outw(90),(0,0,1),.115,.105,'Trim','Hips',.012),40)
    # puffed and slashed at the shoulder
    e=f_.elbow;hp=lambda u,a:.022+(.058-.024*max(0,-math.sin(math.radians(a))))*max(0,math.sin(math.pi*min(1,max(0,(u-.005)/.310))))**.80;pf=sleeve(f_.arm,np.linspace(-.01,.315,10),hp,'Linen',28);A_=[S_(solid(pf,.016,inside=False),70)]
    for i in range(9):
        a=i*40+20;us=np.linspace(-.005,.312,10);P=np.array([f_.arm.at(u,a,hp(u,a)+.006) for u in us]);c_=np.array([f_.arm.frame(u)[0] for u in us]);A_.append(S_(strap(P,unit(P-c_),.112,.020,'Wear',f_.arm.w(P),taper=.62+.38*np.sin(np.linspace(0,math.pi,10))),40))
    A_.append(S_(solid(sleeve(f_.arm,np.linspace(.300,.352,4),lambda u,a:.034,'Trim',26),.022),50));top+=both(A_,B)
    lo=sleeve(f_.arm,np.linspace(.325,f_.wrist-.028,10),lambda u,a:.018+.010*bump(u,e,.07),'Wear',24);cf=sleeve(f_.arm,np.linspace(f_.wrist-.130,f_.wrist-.022,5),lambda u,a:.030+.022*ease((f_.wrist-.03-u)/.10),'Trim',24);arms=both([S_(solid(lo,.014,inside=False),70),S_(solid(cf,.022),60)],B)
    # trunk hose: short, round, paned; plain hose below
    tk=lambda P:.022+.072*np.sin(math.pi*np.clip((1.52-P[:,2])/.50,0,1))**.7
    th=shell(B,lambda P,W:np.minimum(np.minimum(1.53-P[:,2],P[:,2]-1.03),(f_.share(W,'Hips','Spine','UpperLeg')-.5)*.5),tk,m='Linen',soft=20);legs=[S_(solid(trousers(f_,'Wool',.014,foot=.20),.012,inside=False),65),S_(solid(th,.020,inside=False),70)]
    pn=[]
    for i in range(9):
        a=i*40;us=np.linspace(.075,f_.leg.S[1]*0+.445,9);P=[]
        for u in us:q=f_.leg.at(u,a,.05);P.append(q)
        P=np.array(P);k=P[:,0]>.045;P=P[k]
        if len(P)<5:continue
        n,_o,_x,w=nearest(th,P);nn=np.array(_o);Q=n+nn*.010;pn.append(S_(strap(Q,nn,.098,.020,'Wear',w,taper=.62+.38*np.sin(np.linspace(.15,math.pi-.1,len(Q)))),40))
    legs+=both(pn,B);cu=lambda z:f_.leg.S[-1]*(1-(z-f_.leg.C[-1][2])/(f_.leg.C[0][2]-f_.leg.C[-1][2]));kn=both([S_(solid(sleeve(f_.leg,np.linspace(cu(1.075),cu(1.015),4),lambda u,a:.032,'Trim',28),.022),50)],B);legs+=kn
    toe=lambda P:.030*ease((-.30-P[:,1])/.18);feet=boots(f_,'LeatherDark',.024,.235,sole='LeatherDark',toe=toe)
    for p in feet:q=p['v'];t=ease((-.34-q[:,1])/.20);q[:,1]-=.055*t
    for s in(1,):
        q_,n,d,_w=B.near(np.array([[.205,-.215,.30]]),['LeftFoot']);feet+=both(many(T.buckle(q_[0]+n[0]*.040,n[0],(0,-.6,.8),.090,.082,'Trim','LeftFoot',.010),40),B)
    # under armour: close breeches to the same band above the knee, for its skirts would not lie over the round ones
    slim=[legs[0],S_(solid(trousers(f_,'Wear',.026,top=1.53,foot=1.030),.012,inside=False),65)]+kn;return dict(Top=top,Arms=arms,Legs=legs,Slim=slim,Feet=many(feet,70))
OUTFITS=dict(Outfit_Tunic=tunic,Outfit_Shirt=shirt,Outfit_Wraps=wraps,Outfit_Doublet=doublet)
