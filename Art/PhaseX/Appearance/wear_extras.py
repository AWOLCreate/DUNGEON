"""Things worn over the clothes, and on the face."""
from wear_cloaks import *
f_=F_
def trunk_w(P):return f_.trunkw(P)
def loop_(z,h,rx=.300,ry=.268,dip=.05,n=41,a0=0,twist=0.):
    """A ring round the neck resting on the shoulders."""
    A=np.linspace(0,2*math.pi,n,endpoint=False)+a0;return np.array([[rx*math.sin(a),.020+ry*math.cos(a),z-dip*(1-math.cos(a))/2+twist*math.sin(a)] for a in A])
def scarf(lift=0.):
    q=[];N_=['Chest','Neck','LeftShoulder','RightShoulder','Spine']
    for k,(z,rx,ry,r,tw,dip) in enumerate(((2.355,.335,.300,.074,.018,.085),(2.435,.305,.275,.068,-.020,.070))):
        P=clear_of(loop_(z,0,rx+lift*.6,ry+lift*.6,dip,44,.3*k,tw),r*.62+lift,['Chest','Neck','LeftShoulder','RightShoulder']);R_=r*(1+.07*np.sin(np.arange(44)*2*math.pi/44*5+k*2));q.append(dict(cord(P,R_,'Cloth',B.weights(P,N_),12,True),smooth=80))
    # the knot, and the two ends with a stripe and a fringe
    kn=clear_of(np.array([[.105,-.300,2.300]]),.055+lift,['Chest','Neck'])[0];q.append(ball(kn,.082,'Cloth','Chest',12,8,(1.05,.80,1.)))
    for (x,y,long_,w,lean) in((.055,.0,.60,.165,.035),(.120,.014,.44,.150,.115)):
        P=np.array([kn+np.array([x-.085,-.012+y*0,-.03]),kn+np.array([lean*.35+x*.2,-.030,-.12]),kn+np.array([lean*.7+x*.2,-.030,-long_*.55]),kn+np.array([lean+x*.2,-.020,-long_])]);P=clear_of(curve(P,15),.040+lift+(.03 if y else 0),['Chest','Spine','Hips']);U=np.repeat([[0,-1.,.05]],15,0);t=np.linspace(0,1,15);tp=.55+.45*ease(t*3.5);wt=B.weights(P,['Chest','Spine']);b=strap(P,U,w,.034,'Cloth',wt,taper=tp);b['smooth']=60;q.append(b)
        for s0,s1 in((.72,.80),(.86,.90)):i=np.linspace(s0*14,s1*14,4);Q=np.stack([np.interp(i,np.arange(15),P[:,j]) for j in range(3)],1);w2=np.stack([np.interp(i,np.arange(15),wt[:,j]) for j in range(wt.shape[1])],1);z=strap(Q,U[:4],w*1.02,.046,'Trim',w2);z['smooth']=60;q.append(z)
        e=P[-1];d=unit(P[-1]-P[-3])
        for j in np.linspace(-1,1,6):c=e+np.array([j*w*.42,0,0]);q.append(dict(cord([c-d*.01,c+d*.030,c+d*.062+np.array([j*.006,0,0])],[.013,.012,.006],'Trim',np.repeat(wt[-1:],3,0),5),smooth=70))
    return q
def pouch_(z,a,h,size,m='Leather',flap='Leather',w='Hips',lean=0.,knob=.020,at=.15):
    """lean: degrees its foot stands out from the belt, to lie on a skirt."""
    o_=f_.outw(a);x=np.cross((0,0,1.),o_);t=math.radians(lean);o=o_*math.cos(t)+np.array([0,0,math.sin(t)]);u=np.array([0,0,math.cos(t)])-o_*math.sin(t);c=f_.on(z,a,h)+o*size[1]*.42;R_=np.stack([x,o,u],1);p=[dict(block(size,min(size)*.34,c,R_,m,w,3),smooth=60),dict(block((size[0]*1.10,size[1]*1.14,size[2]*.46),min(size)*.18,c+u*size[2]*.33+o*.004,R_,flap,w,3),smooth=60)];p.append(stud(c+o*(size[1]*.57+.006)+u*size[2]*at,o,size[0]*.11,knob,'Trim',w,10));return p
def belt(hung=False):
    """hung: the bags alone, on whatever belt is worn already."""
    q=[];o=f_.on(1.545,90,.070)
    if not hung:
        q=[dict(SA.belt(f_,1.545,.050,.105,'Leather',.034),smooth=40)];q+=[dict(x,smooth=40) for x in T.buckle(o,f_.outw(90),(0,0,1),.165,.150,'Trim','Hips',.016)]
        q.append(dict(strap(curve([f_.on(1.545,76,.080),f_.on(1.525,66,.086),f_.on(1.45,62,.092),f_.on(1.36,61,.098)],9),[f_.outw(66)]*9,.080,.022,'Leather','Hips'),smooth=40))
    # one ahead of the hanging hand and one behind it; hung, they lean out over whatever skirt there is, and the second goes inside the pouch
    # that the traveler's clothes and the thief's leathers have of their own in that place
    h=.055+.020*hung;a1,a2=(49,-32) if hung else (45,-32);lean,h1,h2=(20,.112,.110) if hung else (0,h,h);q+=pouch_(1.440,a1,h1,(.190,.120,.200),lean=lean)+pouch_(1.455,a2,h2,(.150,.100,.165),lean=lean,knob=.010,at=.20)
    if hung:   # the loops they hang by
        for a,w in((a1-6,.040),(a1+6,.040),(a2,.050)):q.append(dict(strap(np.array([f_.on(1.500,a,h+.030),f_.on(1.560,a,h+.052),f_.on(1.608,a,h+.030)]),[f_.outw(a)]*3,w,.018,'Leather','Hips'),smooth=40))
    # a corked bottle in a loop, on the other side
    c=f_.on(1.44,150,.095);q_=[turned([(.012,-.125),(.050,-.118),(.058,-.085),(.058,-.010),(.040,.030),(.024,.050),(.024,.085),(.034,.090),(.034,.102)],c,(0,0,1),'Metal','Hips',14),turned([(.022,.098),(.024,.128),(.010,.134)],c,(0,0,1),'Trim','Hips',10)]
    q_.append(dict(strap(np.array([c+np.array([math.cos(t)*.062,math.sin(t)*.062,-.045]) for t in np.linspace(0,2*math.pi,14,endpoint=False)]),np.array([[math.cos(t),math.sin(t),0] for t in np.linspace(0,2*math.pi,14,endpoint=False)]),.045,.016,'Leather','Hips',closed=True),smooth=40))
    if hung:   # its foot out on the skirt as well
        o=f_.outw(150);t=math.radians(20);top=c+np.array([0,0,.115]);R_=np.eye(3)*math.cos(t)+(1-math.cos(t))*np.outer(np.cross((0,0,1.),o),np.cross((0,0,1.),o));k=np.cross((0,0,1.),o);R_=R_+math.sin(t)*np.array([[0,-k[2],k[1]],[k[2],0,-k[0]],[-k[1],k[0],0]])*-1;q_=[dict(p,v=(p['v']-top)@R_.T+top+o*.016) for p in q_]
    return q+q_
def satchel(hung=False):
    """A bag at the left hip on a strap over the right shoulder. hung: from the belt, its strap out of sight under a breastplate or a robe."""
    q=[];hz,ha=1.36,8;hip=f_.on(hz+.15,ha,.055)
    front=[(-.300,.030,2.335),(-.285,-.130,2.290),(-.215,-.245,2.170),(-.105,-.290,2.030),(.045,-.300,1.870),(.200,-.265,1.710),(.330,-.160,1.590),(hip[0],hip[1]-.055,1.500)];back=[(-.300,.030,2.335),(-.280,.180,2.290),(-.200,.270,2.150),(-.080,.285,1.990),(.080,.275,1.820),(.230,.235,1.680),(.335,.150,1.580),(hip[0],hip[1]+.055,1.500)]
    for L_ in(() if hung else (front,back)):
        P=curve(L_,30)
        for _ in range(2):q_,n,d,_w=B.near(P,['Chest','Spine','Neck','Hips','LeftShoulder','RightShoulder']);P=P+n*(.066-d)[:,None]*np.where(np.arange(30)>26,0,1)[:,None]
        n=T.unit(n+.6*np.roll(n,1,0)+.6*np.roll(n,-1,0));q.append(dict(strap(P,n,.070,.022,'Leather',B.weights(P,['Chest','Spine','Neck','Hips','LeftShoulder','RightShoulder'])),smooth=40))
    i=8;q_,n,d,_w=B.near(np.array([[-.03,-.33,1.95]]),['Chest','Spine']);c=q_[0]+n[0]*.083;q+=[] if hung else [dict(x,smooth=40) for x in T.buckle(c,n[0],unit(np.array([-.62,0,.78])),.115,.100,'Trim',B.weights(c[None],['Chest','Spine'])[0:1] if False else 'Chest',.013)]
    o=f_.outw(ha);x=np.cross((0,0,1.),o);R_=np.stack([x,o,(0,0,1.)],1);c=f_.on(hz,ha,.055+.070+.030*hung);q+=[dict(block((.300,.135,.270),.050,c,R_,'Leather','Hips',3),smooth=60),dict(block((.322,.155,.150),.040,c+np.array([0,0,.080])+o*.004,R_,'Leather','Hips',3),smooth=60)]
    for s in(1,-1):q.append(dict(block((.034,.022,.170),.008,c+x*s*.080+o*.084+np.array([0,0,.015]),R_,'Trim','Hips',2),smooth=40));q.append(stud(c+x*s*.080+o*.096+np.array([0,0,-.040]),o,.018,.016,'Metal','Hips',8))
    if hung:
        for s in(1,-1):q.append(dict(strap(np.array([c+x*s*.085+np.array([0,0,.10])-o*.055,c+x*s*.085+np.array([0,0,.215])-o*.045,c+x*s*.085+np.array([0,0,.290])-o*.080]),[o]*3,.050,.020,'Leather','Hips'),smooth=40))
    r=c+np.array([0,0,.185]);q.append(dict(cord([r-x*.150,r+x*.150],.050,'Linen','Hips',10),smooth=70));q+= [dict(cord([r+x*s*.075-x*.012,r+x*s*.075+x*.012],.054,'Leather','Hips',10),smooth=40) for s in(1,-1)];return q
def pauldron(lift=0.,strapped=True):
    """One shoulder guard: a domed cap over two lames, on a strap across the chest."""
    q=[];w='LeftShoulderHelp';TW='LeftArmTwist' if 'LeftArmTwist' in B.names else 'LeftUpperArm'
    def lame(u0,u1,h0,h1,wide,bone,k=5,puff=0.,th=.028):
        A=np.linspace(-wide,wide,23);d=T.plate(f_.arm,np.linspace(u0,u1,k),A,lambda u,a:mixed(h0,h1,(u-u0)/(u1-u0))+lift+puff*math.sin(math.pi*(u-u0)/(u1-u0))-.030*ease((abs((a+180)%360-180)-wide*.62)/(wide*.38))*0,'Metal',bone,.55);s_=solid(d,th);s_['smooth']=60;return [s_]+[dict(x,smooth=50) for x in trim(d,.030,.015,'Trim',th+.004)]
    q+=lame(.250,.370,.052,.044,100,TW)+lame(.165,.300,.070,.058,108,TW)+lame(-.085,.225,.052,.088,116,w,9,.030,.030)
    o=f_.arm.at(.075,0,.118+lift);n=unit(o-f_.arm.at(.075,0,0));q.append(stud(o-n*.006,n,.052,.030,'Trim',w,14))
    for a in(-52,52):o=f_.arm.at(.150,a,.104+lift);n=unit(o-f_.arm.at(.150,a,0));q.append(stud(o-n*.006,n,.022,.018,'Trim',w,9))
    # the raised edge that turns a blow from the neck
    A=np.linspace(-62,62,15);R0=[f_.arm.at(-.060,a,.066+lift) for a in A];R1=[f_.arm.at(-.085,a,.085+lift+.105*math.cos(math.radians(a*1.30))) for a in A];G=np.array([[mixed(x_,y_,t) for x_,y_ in zip(R0,R1)] for t in np.linspace(0,1,5)]);v,f=grid(G);p=part(v,T.facing(v,f,np.array([.0,0,2.35])),'Metal',w);p['f']=[t[::-1] for t in p['f']];d=solid(p,.024);d['smooth']=60;q.append(d);q+=[dict(x,smooth=50) for x in trim(p,.018,.012,'Trim',.028)]
    if not strapped:return q
    # the strap: from the guard across the chest and under the other arm to the back
    S_=['Chest','Spine','Neck','LeftShoulder','RightShoulder']
    for L_ in([(.340,-.070,2.300),(.250,-.190,2.220),(.060,-.275,2.080),(-.150,-.262,1.945),(-.310,-.130,1.860),(-.352,.020,1.840)],[(.340,.090,2.300),(.240,.215,2.210),(.050,.285,2.070),(-.160,.265,1.940),(-.310,.150,1.860),(-.352,.020,1.840)]):
        P=curve(L_,26)
        for _ in range(2):q_,n,d,_w=B.near(P,S_);P=P+n*(.066-d)[:,None]
        n=T.unit(n+.6*np.roll(n,1,0)+.6*np.roll(n,-1,0));q.append(dict(strap(P,n,.066,.022,'Leather',B.weights(P,S_)),smooth=40))
    q_,n,d,_w=B.near(np.array([[-.03,-.34,2.02]]),['Chest','Spine']);q+=[dict(x,smooth=40) for x in T.buckle(q_[0]+n[0]*.082,n[0],unit(np.array([.80,0,.58])),.110,.095,'Trim','Chest',.012)];return q
# ---------------------------------------------------------------- the face
EYE=np.array([.172,-.500,2.869])
def spectacles():
    q=[]
    for s in(1,-1):
        yaw=math.radians(19)*s;fx=np.array([math.cos(yaw),math.sin(yaw)*1.,0])*s;c=np.array([s*.174,-.462,2.869]);A=np.linspace(0,2*math.pi,32,endpoint=False);P=np.array([c+fx*math.cos(a)*.166+np.array([0,0,1.])*math.sin(a)*.166 for a in A]);q.append(dict(cord(P,.0135,'Trim','Head',8,True,up=unit(np.cross(fx,(0,0,1.)))),smooth=80))
        e=c+fx*.166+np.array([0,0,.055]);P=curve([e,(s*.405,-.310,2.945),(s*.462,-.170,2.950),(s*.478,-.020,2.940),(s*.470,.075,2.905),(s*.455,.105,2.850)],20);h,n,_=off(P);P=P+n*np.maximum(0,.016-h)[:,None];q.append(dict(cord(P,.0115,'Trim','Head',7),smooth=80));q.append(stud(e+np.array([s*.004,-.006,0]),unit(np.array([s*.3,-1,0])),.020,.012,'Trim','Head',8))
    q.append(dict(cord(curve([np.array([.066,-.500,2.985]),np.array([0,-.528,3.004]),np.array([-.066,-.500,2.985])],7),.0125,'Trim','Head',7),smooth=80));return q
def eyepatch():
    q=[];c=EYE*np.array([-1,1,1]);n0=unit(np.array([-.30,-1,.02]));x=unit(np.cross((0,0,1.),n0));z=np.cross(n0,x);P=[]
    prof=[(.000,.036),(.050,.035),(.095,.029),(.128,.016),(.150,-.006),(.162,-.038),(.166,-.080)]
    for r,h in prof[1:]:P.append([c+x*math.cos(a)*r+z*(math.sin(a)*r*(1.02 if math.sin(a)<0 else .97))+n0*h for a in np.linspace(0,2*math.pi,30,endpoint=False)])
    v,f=grid(np.array(P),True);v=np.vstack([v,c+n0*prof[0][1]]);k=len(v)-1;f+=[((i+1)%30,i,k) for i in range(30)];d=part(v,T.facing(v,f,c-n0*.3),'Leather','Head');s=solid(d,.018);s['smooth']=70;q.append(s);q+=[dict(t,smooth=60) for t in trim(d,.018,.010,'Leather',.022)]
    # the strap round the head, over one ear and under the other
    ax=unit(np.array([-.60,-.05,1.]));x_=unit(np.cross(ax,(0,1.,0)));y_=np.cross(ax,x_);o=c+n0*-.02;m=C+ax*((o-C)@ax);W=[]
    for t in np.linspace(0,2*math.pi,60,endpoint=False):
        d=x_*math.cos(t)+y_*math.sin(t);p=m+d*.30
        for _ in range(12):h=np.linalg.norm((p-C)/R)-1;p=p-d*h*.40
        W.append(p)
    W=np.array(W);h,n,_=off(W);W=W+n*(.013-h)[:,None];q.append(dict(strap(W,n,.040,.014,'Leather','Head',closed=True),smooth=40));return q
def kerchief():
    """A cloth tied over the nose and mouth, hanging to a point on the chest."""
    n=60;A=np.arange(n)*360/n-180;top=lambda a:mixed(-.475,-.24,ease((abs(a)-22)/70));rows=[];K=11
    for j in range(K+1):
        t=j/K;row=[]
        for a in A:
            b=1-ease((abs(a)-20)/75);z0=top(a);z1=mixed(-.60,-1.,b);h=mixed(.026,.050,ease(t*2.2))+.05*b*t;e=mixed(z0,max(z1,-.93),min(1,t*1.4));p=head(D(a,e),h)
            if t>.55 and b>0:u=(t-.55)/.45;p=p+np.array([-p[0]*.55*u*b,-.045*u*b,-.30*u*b*(1-min(1,abs(a)/70)**1.2)])
            row.append(p)
        rows.append(row)
    v,f=grid(np.array(rows),True);v=v+out(v)*(.006*np.sin(v[:,0]*46+v[:,2]*20))[:,None]*(v[:,1]<.1)[:,None];p=part(v,T.facing(v,f,C),'Cloth','Head');p['smooth']=65;s=solid(p,.024);s['smooth']=65;q=[s]+[dict(x,smooth=60) for x in trim(p,.034,.012,'Trim',.028,pick=lambda x:x[:,2].min()>2.55)]
    k=head(D(180,-.27),.062);q.append(ball(k,.058,'Cloth','Head',10,6,(1.1,.8,.9)))
    for s in(1,-1):q.append(fall([k,k+(s*.05,.05,-.08),k+(s*.10,.05,-.18),k+(s*.09,.06,-.28)],.115,.022,9,m='Cloth',up=(0,1,.2),tip=.5,root=.35,peak=.55))
    return q
EXTRAS=dict(Acc_Scarf=scarf,Acc_Pouch=belt,Acc_Pauldron=pauldron,Acc_Satchel=satchel);CUTS=dict(Acc_Scarf_Plate=lambda:scarf(.080),Acc_Pouch_Hung=lambda:belt(True),Acc_Satchel_Hung=lambda:satchel(True),Acc_Pauldron_Cloak=lambda:pauldron(.045),Acc_Pauldron_Mantle=lambda:pauldron(.090),Acc_Pauldron_Robe=lambda:pauldron(.045,False),Wear_Kerchief_Hood=lambda:under(kerchief(),'Hood'),Wear_Kerchief_Helm=lambda:under(kerchief(),'Front'));FACEWEAR=dict(Wear_Spectacles=spectacles,Wear_Eyepatch=eyepatch,Wear_Kerchief=kerchief)
