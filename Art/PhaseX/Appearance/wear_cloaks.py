"""Cloaks: cloth that hangs from the neck and shoulders and goes with the back, the hips and the legs."""
from wear_under import *
from tailor import smoothed
from mathutils import Vector
from mathutils.bvhtree import BVHTree
ID={n:i for i,n in enumerate(B.names)}
def row(tab,s):return np.stack([np.interp(s,(0,.5,1.),t) for t in tab],-1)
def hang_w(v,swing=.5,calf=.0,arm=.45,top=2.12):
    """Shoulders and chest above, hips at the waist, and a share of whichever arm or leg is in front of the cloth below."""
    n=len(B.names);z=v[:,2];x=v[:,0];w=B.weights(v,None);keep=[ID[b] for b in B.names if b in('Chest','Neck','Spine') or b.endswith(('Shoulder','ShoulderHelp','ArmTwist','UpperArm'))];a=np.zeros((len(v),n));a[:,keep]=w[:,keep];a[:,ID['Chest']]+=.20;a/=a.sum(1,keepdims=True)
    b=np.zeros((len(v),n));c=ease((z-1.62)/.45);h=ease((1.95-z)/.45);b[:,ID['Chest']]=c;b[:,ID['Spine']]=(1-c)*(1-h);b[:,ID['Hips']]=(1-c)*h
    e=arm*ease((np.abs(x)-.34)/.30)*ease((z-1.30)/.45)
    g=ease((1.50-z)/.75)*swing;k=ease((.95-z)/.55)*calf;l=ease((x+.17)/.34)
    b*=(1-g)[:,None]
    for s,q in(('Left',l),('Right',1-l)):b[:,ID[s+'UpperLeg']]+=g*q*(1-k);b[:,ID[s+'LowerLeg']]+=g*q*k
    b*=(1-e)[:,None]
    for s,q in(('Left',x>0),('Right',x<=0)):b[:,ID[s+'UpperArm']]+=e*q
    t=ease((z-top+.22)/.26)[:,None];return a*t+b*(1-t)
def cape(low,flare=1.,back=.44,folds=4.5,deep=.050,n=61,rows=26,hem=None,edge=0.,swing=.5,calf=0.,arm=.45,m='Cloth',thick=.026,rim=None,jag=None,off_=.075,wide=1.,open_=138,side=.60,hemw=.60,cut=''):
    """One sheet from the neck over the shoulders and down the back. low: the hem's height; open_: how far round the neck it reaches
    (degrees from the back); wide: how far out it lies on the shoulders."""
    plate=cut=='plate';hood=cut=='hood';open_=112 if plate else open_;U=np.linspace(-1,1,n);S=np.abs(U);sg=np.sign(U);th=np.radians(open_)*U;z_=low+(hem(U) if hem else 0*U)+edge*S**2.2
    P0=np.stack([.272*np.sin(th),.020+.240*np.cos(th),2.375-.075*(1-np.cos(th))/2],1)
    def L(x,y,z):q=np.stack([np.interp(S,(0,.33,.66,1.),t) for t in (x,y,z)],-1);q[:,0]*=sg;return q
    P1=L((0,.25,.43,.50*wide),(.265,.210,.030,-.135),(2.285,2.310,2.335,2.300))            # across the tops of the shoulders
    P2=L((0,.25,.52*wide,.665*wide),(.340,.320,.215,.045),(2.10,2.12,2.20,2.225))            # the shoulder blades and the caps of the shoulders
    P3=L((0,.38*side*wide,.75*side*wide,side*wide),(.385,.375,.330,.235),(1.78,1.79,1.84,1.90))
    P5=L((0,.38*hemw*flare,.75*hemw*flare,hemw*wide*flare),(back,back-.005,back-.035,back-.10),(0,0,0,0));P5[:,2]=z_
    if plate:   # between shoulder guards: from the neck straight down the back, spreading only below them
        P0=np.stack([.330*np.sin(th),.020+.295*np.cos(th),2.368-.060*(1-np.cos(th))/2],1);P1=L((0,.17,.28,.345),(.350,.325,.220,.060),(2.300,2.310,2.330,2.338));P2=L((0,.17,.28,.362),(.405,.395,.350,.250),(2.10,2.11,2.13,2.15));P3=L((0,.38*.47,.75*.47,.47),(.425,.415,.370,.290),(1.80,1.81,1.84,1.88));P5[:,1]+=.025
    P4=P3+(P5-P3)*.5;P4[:,1]+=.010;K=np.stack([P0,P1,P2,P3,P4,P5]);dist=np.r_[0,np.cumsum(np.linalg.norm(np.diff(K,axis=0),axis=2).mean(1))];dist/=dist[-1];t=np.linspace(0,1,rows+1)
    from scipy.interpolate import PchipInterpolator as Pc
    G=np.stack([Pc(dist,K[:,:,k],axis=0)(t) for k in range(3)],-1)
    ph=2*math.pi*folds*(U+.05*np.sin(U*5));f=np.cos(ph)*(1+.35*np.sin(U*3.1+1));amp=(ease((t-.12)/.88)**1.1*deep)[:,None]*(1-.30*S**3)[None];nx=np.sin(np.radians(80)*U);ny=np.cos(np.radians(80)*U);G[...,0]+=amp*f*nx;G[...,1]+=amp*f*ny;G[...,0]-=.35*amp*np.sin(ph)*ny
    v,F=grid(G);F=T.facing(v,F,np.array([0,-.2,1.9]));hi=v[:,2]>1.30;v[hi]=clear_of(v[hi],(.122 if plate else off_)*ease((2.40-v[hi,2])/.12)+.024,soft=.03,bones=['Chest','Spine','Neck','LeftShoulder','RightShoulder','LeftShoulderHelp','RightShoulderHelp']+([] if plate else ['LeftArmTwist','RightArmTwist','LeftUpperArm','RightUpperArm'])+['Hips','LeftHipHelp','RightHipHelp'])
    p=part(v,F,m,'Chest');p=smoothed(p,2);v=p['v']
    if hood:   # its top goes in under the drape of a hood: laid close to the back there, and cut off out of sight
        q,n_,d,_=B.near(v,SHO+['LeftArmTwist','RightArmTwist','LeftUpperArm','RightUpperArm','Hips']);most=.034+.34*np.maximum(0,2.15-v[:,2]);v=v-n_*(np.maximum(0,d-most)*(v[:,2]>1.72))[:,None];p=smoothed(dict(p,v=v),1);v=p['v']
    p['w']=hang_w(v,swing,calf,arm*(.4 if plate else 1))
    if hood:p=T.trimmed(p,2.175-p['v'][:,2])
    if jag is not None:p=T.trimmed(p,jag(v))
    p['smooth']=70;s=solid(p,thick,rim=rim);s['smooth']=70;return [s],p
def collar(r=.050,open_=139,z=2.392,m='Cloth',lean=.0,soft=.010,off_=0.):
    """A soft roll round the neck, open at the throat."""
    A=np.linspace(-open_,open_,31);P=np.array([[math.sin(math.radians(a))*(.285+lean),.022+math.cos(math.radians(a))*(.255+lean),z-.090*(1-math.cos(math.radians(a)))/2] for a in A]);P=clear_of(P,r*.75+off_,['Chest','Neck','LeftShoulder','RightShoulder']);R_=r*(1+soft*8*np.sin(np.arange(31)*1.3))*np.clip(1.15-np.abs(A)/open_*.35,.6,1.1);p=cord(P,R_,m,B.weights(P,['Chest','Neck','LeftShoulder','RightShoulder']),12);p['smooth']=70;return [p]
def clasp(x=.205,m='Trim',r=.050,chain=True):
    """Two brooches at the collarbones and the cord between them."""
    q=[]
    for s in(1,-1):
        c=clear_of(np.array([[s*x,-.190,2.298]]),.050,['Chest','Neck'])[0];d=unit(np.array([s*.35,-1,.25]));q+=[turned([(r,-.03),(r,.012),(r*.8,.026),(r*.42,.030),(r*.34,.044),(.004,.048)],c,d,m,'Chest',16)]
    a,b=[c['v'].mean(0) for c in q];mid=(a+b)/2+np.array([0,-.026,-.060]);w=clear_of(curve([a,(a+mid)/2+np.array([0,-.004,-.014]),mid,(b+mid)/2+np.array([0,-.004,-.014]),b],15),.022,['Chest','Neck'])
    if chain:q.append(cord(w,.015,m,'Chest',8))
    return q
def binding(p,wide=.045,high=.014,m='Trim',thick=.030,bare=lambda q:(np.hypot(q[:,0]/.33,(q[:,1]-.02)/.30)<1.10)&(q[:,2]>2.24)):
    """A binding round the edge of a cloak, but not under its collar."""
    v,f=p['v'],p['f'];N=T.normals(v,f);out_=[]
    for l in T.rims(f):
        q=np.array(l);k=bare(v[q])
        if k.any() and not k.all():
            i=int(np.argmax(k&~np.roll(k,-1)));q=np.roll(q,-(i+1));k=np.roll(k,-(i+1));e=int(np.argmax(k));q=q[:e+1] if k.any() else q;open_=True
        else:open_=False
        X=T.outward(v,N,l);X=X[[l.index(j) for j in q]];n=N[q];a=v[q];c=high*.45;g_=np.r_[0,np.cumsum(np.linalg.norm(np.diff(a,axis=0),axis=1))];wd=(wide*(.30+.70*ease(np.minimum(g_,g_[-1]-g_)/.16)) if open_ else np.full(len(q),wide))[:,None];rows=[a-X*wd-n*high*.6,a-X*wd+n*(high-c),a-X*(wd-c)+n*high,a+X*(.006-c)+n*high,a+X*.006+n*(high-c),a+X*.006-n*thick,a-X*(wd*.6)-n*(thick+.004)]
        P=np.array(rows)
        if open_:
            g,h=grid(np.swapaxes(P,0,1),True);h=list(h);r=len(rows);L_=(len(q)-1)*r;h+=[tuple(range(r))[::-1],tuple(L_+i for i in range(r))];h=[t for z in h for t in ([z] if len(z)<5 else [(z[0],z[i],z[i+1]) for i in range(1,len(z)-1)])];w=np.repeat(p['w'][q],len(rows),0);d=part(g,T._signed(g,h),m,w)
        else:g,h=grid(P,True);d=part(g,[t[::-1] for t in h],m,np.vstack([p['w'][q]]*len(rows)))
        d['smooth']=60;out_.append(d)
    return out_
def capelet(low=2.02,open_=140,off_=.105,folds=7,deep=.012,m='Cloth',n=61,rows=8,gap=0.,thick=.024,hem=None,wide=0.):
    """A small cape over the shoulders alone, open at the throat."""
    A=np.linspace(-open_,open_,n);Z=np.linspace(2.385,low,rows+1);rx=np.interp(Z,[1.95,2.10,2.19,2.28,2.355,2.40],[.700,.670,.632,.575,.480,.300])+wide;ry=np.interp(Z,[1.95,2.10,2.19,2.28,2.355,2.40],[.440,.415,.395,.376,.350,.262])+wide;P=[]
    for j,(z,x,y) in enumerate(zip(Z,rx,ry)):
        t=j/rows;row=[]
        for i,a in enumerate(A):
            r=math.radians(a-np.sign(a)*gap*t*ease(abs(a)/open_));f_=deep*math.cos(folds*r*2.)*ease(t*1.4);h=hem(a)*t if hem else 0;row.append([(x+f_)*math.sin(r),.022+(y+f_)*math.cos(r),z-.055*(1-math.cos(r))/2*(1+t)+h])
        P.append(row)
    v,f=grid(np.array(P));f=T.facing(v,f,np.array([0,0,2.2]));v=clear_of(v,off_*ease((2.40-v[:,2])/.10)+.030,soft=.03);p=smoothed(part(v,f,m,'Chest'),2);v=p['v'];w=B.weights(v,None);keep=[ID[b] for b in B.names if b in('Chest','Neck','Spine') or b.endswith(('Shoulder','ShoulderHelp','ArmTwist','UpperArm'))];q=np.zeros_like(w);q[:,keep]=w[:,keep];q[:,ID['Chest']]+=.22;p['w']=q/q.sum(1,keepdims=True);p['smooth']=70;s=solid(p,thick);s['smooth']=70;return [s],p
def standing(low=2.345,high=2.530,r0=(.300,.262),r1=(.392,.352),open_=132,m='Trim',lining='Cloth',thick=.026):
    """A stiff collar that stands up behind the head and opens at the throat."""
    A=np.linspace(-open_,open_,37);P=[]
    for t in np.linspace(0,1,5):P.append([[mixed(r0[0],r1[0],t**1.2)*math.sin(math.radians(a)),.026+mixed(r0[1],r1[1],t**1.2)*math.cos(math.radians(a)),mixed(low-.085*(1-math.cos(math.radians(a)))/2,high-.150*(1-math.cos(math.radians(a)))/2+.012*math.cos(math.radians(3*a)),t)] for a in A])
    v,f=grid(np.array(P));p=part(v,T.facing(v,f,np.array([0,0,2.44])),m,'Chest');s=solid(p,thick);k=len(p['f']);s['m']=[m]*k+[lining]*k+[m]*(len(s['f'])-2*k);s['w']='Chest';s['smooth']=60;return [s]+[dict(x,smooth=50) for x in trim(p,.022,.012,m,thick+.004)]
def tuft(at,d,n,long_,wide,m='Fur',w='Chest',thick=.055):
    """One tuft of fur: it leaves the hide along n and lies over along d."""
    d,n=unit(np.asarray(d,float)),unit(np.asarray(n,float));P=[at-n*.020,at+n*.032+d*long_*.36,at+n*.018+d*long_*.72,at-n*.018+d*long_];p=lock(curve(P,6),wide,thick,m,w,n,6,.03,.80,.30);p['smooth']=180;return p
def ruff(rows=((.330,.290,2.385,30),(.395,.335,2.345,30),(.475,.375,2.300,28)),open_=136,m='Fur',long_=.205,wide=.150,lift=0.):
    """A thick collar of fur round the shoulders."""
    q=[];A=np.linspace(-open_,open_,33);P=np.array([[.330*math.sin(math.radians(a)),.024+.285*math.cos(math.radians(a)),2.392-.085*(1-math.cos(math.radians(a)))/2] for a in A]);P=clear_of(P,.085+lift,['Chest','Neck','LeftShoulder','RightShoulder']);w=B.weights(P,['Chest','Neck','LeftShoulder','RightShoulder']);q.append(dict(cord(P,.095*np.clip(1.25-np.abs(A)/open_*.6,.6,1),m,w,10),smooth=70));rng=np.random.default_rng(4)
    for j,(x,y,z,n) in enumerate(rows):
        for i in range(n):
            a=math.radians(-open_+2*open_*(i+.5*(j%2)+.25)/n+rng.uniform(-2,2));o=np.array([math.sin(a)/x,math.cos(a)/y,.0]);o=unit(o);c=np.array([[x*math.sin(a),.024+y*math.cos(a),z-.085*(1-math.cos(a))/2]]);c=clear_of(c,.075+lift+.012*(2-j),['Chest','Neck','LeftShoulder','RightShoulder','LeftShoulderHelp','RightShoulderHelp'])[0];k=1-.30*abs(a)/math.radians(open_);dn=unit(o*.75+np.array([0,0,-.80]));nn=unit(o*.6+np.array([0,0,.8]));wt=B.weights(c[None],['Chest','Neck','LeftShoulder','RightShoulder','LeftShoulderHelp','RightShoulderHelp'])
            t=tuft(c,dn+np.array([rng.uniform(-.12,.12),0,0]),nn,long_*k*rng.uniform(.88,1.12),wide*k,m);t['w']=np.repeat(wt,len(t['v']),0);q.append(t)
    return q
TUCK=lambda q:q[:,2]>2.150      # the edge under a hood's drape gets no binding
OPEN=lambda q:(q[:,2]>2.27)&(np.hypot(q[:,0]/.40,(q[:,1]-.02)/.36)<1.10)
def bound(p,wide,cut,**k):return binding(p,wide,**k) if not cut else binding(p,wide,bare=TUCK if cut=='hood' else OPEN,**k)
def fixed(r=.052):
    """Over armour a cloak hangs from two brooches beside the neck."""
    q=[]
    for s in(1,-1):c=clear_of(np.array([[s*.318,-.090,2.330]]),.128,['Chest','Neck','LeftShoulder','RightShoulder'])[0];d=unit(np.array([s*.45,-.75,.55]));q.append(turned([(r,-.04),(r,.012),(r*.8,.026),(r*.42,.030),(r*.34,.044),(.004,.048)],c,d,'Trim','Chest',16))
    return q
def neck(cut,r=.050,**k):return [] if cut=='hood' else collar(r,112,2.388,lean=.062,off_=.055,**k)+fixed() if cut else collar(r,**k)+clasp()
def short(cut=''):s,p=cape(1.40,1.0,.46,5,.040,rows=16,edge=.06,swing=.15,arm=.50,side=.58,hemw=.56,cut=cut);return s+bound(p,.045,cut)+neck(cut)
def long__(cut=''):s,p=cape(.80,1.08,.59,5,.060,rows=24,edge=.07,swing=.42,calf=.4,arm=.55,side=.58,hemw=.60,cut=cut);return s+bound(p,.055,cut)+neck(cut,.058)
def mantle(cut=''):
    s,p=cape(1.12,1.04,.52,5,.052,rows=20,edge=.06,swing=.30,arm=.52,side=.58,hemw=.58,cut=cut if cut=='plate' else '')
    if cut=='plate':return s+bound(p,.050,cut)+standing(2.350,2.520,(.385,.345),(.480,.430),112)+fixed(.056)      # the armour's own shoulders take the place of the small cape
    if not cut:c,q=capelet(2.03);return s+binding(p,.050)+c+binding(q,.050)+standing()+clasp(.215)
    c,q=capelet(2.02,off_=.140,wide=.050);return s+binding(p,.050)+c+binding(q,.050)+standing(2.350,2.520,(.445,.395),(.520,.470),128)      # the hood comes up out of a wider collar
def ragged(cut=''):
    rng=np.random.default_rng(11);h=np.zeros(61);h[1::2]=rng.uniform(.05,.13,30);h[::2]=rng.uniform(0,.05,31);
    for i,d in((9,.30),(10,.13),(23,.20),(38,.36),(39,.18),(51,.24)):h[i]+=d
    s,p=cape(.92,1.02,.56,4.5,.058,rows=20,hem=lambda U:h,edge=.04,swing=.38,calf=.3,arm=.52,side=.57,hemw=.58,thick=.022,cut=cut);q=list(s)
    # two patches with their stitches
    t=BVHTree.FromPolygons([Vector(x) for x in p['v']],p['f'])
    for (x,z,wx,wz,rot) in((-.17,1.46,.12,.11,.25),(.19,1.70,.10,.12,-.3)):
        R_=np.array([[math.cos(rot),-math.sin(rot)],[math.sin(rot),math.cos(rot)]]);G=[]
        for b_ in np.linspace(-1,1,7):
            row_=[]
            for a_ in np.linspace(-1,1,7):
                u=R_@np.array([a_*wx,b_*wz]);h_=t.ray_cast(Vector((x+u[0],2.,z+u[1])),Vector((0,-1,0)));row_.append(np.array(h_[0]))
            G.append(row_)
        G=np.array(G);y0=G[...,1].copy();y_=y0.copy()
        for _ in range(6):e_=np.pad(y_,1,mode='edge');y_=np.maximum(.4*y_+.15*(e_[2:,1:-1]+e_[:-2,1:-1]+e_[1:-1,2:]+e_[1:-1,:-2]),y0)
        G[...,1]=y_+.032;flat=G;v,f=grid(G);f=T.facing(v,f,np.array([x,0,z]));d=part(v,f,'Leather','Chest');n_,o_,_,w=nearest(p,v);d['w']=w;d=solid(d,.020);d['smooth']=50;q.append(d)
        for a_,b_ in((-1,-.5),(-1,.5),(1,-.5),(1,.5),(-.5,-1),(.5,-1),(-.5,1),(.5,1)):
            u0=R_@np.array([a_*wx*(.80 if abs(a_)==1 else 1),b_*wz*(.80 if abs(b_)==1 else 1)]);u1=R_@np.array([a_*wx*(1.22 if abs(a_)==1 else 1),b_*wz*(1.22 if abs(b_)==1 else 1)]);c=[]
            for j_,u in enumerate((u0,(u0+u1)/2,u1)):h_=t.ray_cast(Vector((x+u[0],2.,z+u[1])),Vector((0,-1,0)));i_=np.argmin(((flat[...,0]-x-u[0])**2+(flat[...,2]-z-u[1])**2).ravel());y1=flat[...,1].ravel()[i_];c.append(np.array([x+u[0],(max(y1,h_[0][1])+.010) if j_<2 else h_[0][1]+.012,z+u[1]]))
            e=cord(np.array(c),.009,'Ink','Chest',5);e['w']=nearest(p,e['v'])[3];q.append(e)
    return q if cut=='hood' else q+(collar(.078,112,2.388,lean=.062,soft=.022,off_=.045)+fixed(.046) if cut else collar(.078,soft=.022)+rope())
def nearest(p,v):
    """The spot on a sheet nearest each point, with the sheet's weights there."""
    t=BVHTree.FromPolygons([Vector(x) for x in p['v']],p['f']);Q,N,W=[],[],[]
    for x in v:q,n,i,d=t.find_nearest(Vector(x));f=list(p['f'][i]);k=1/np.maximum(np.linalg.norm(p['v'][f]-np.array(q),axis=1),1e-4)**2;Q.append(q);N.append(n);W.append((k/k.sum())@p['w'][f])
    return np.array(Q),np.array(N),None,np.array(W)
def rope(m='Leather'):
    """A knotted cord at the throat."""
    a,b=np.array([.20,-.215,2.300]),np.array([-.20,-.215,2.300]);mid=np.array([0,-.255,2.225]);w=clear_of(curve([a,(a+mid)/2+np.array([0,-.004,-.012]),mid,(b+mid)/2+np.array([0,-.004,-.012]),b],13),.026,['Chest','Neck']);k=w[6];q=[cord(w,.018,m,'Chest',8),ball(k,.036,m,'Chest',10,6)]
    for s in(1,-1):e=clear_of(np.array([k,k+np.array([s*.030,-.020,-.07]),k+np.array([s*.045,-.010,-.16])]),.024,['Chest']);q.append(cord(curve(e,7),.013,m,'Chest',6))
    return q
def fur(cut=''):
    s,p=cape(.86,1.06,.58,4.5,.055,rows=22,edge=.07,swing=.40,calf=.35,arm=.55,side=.58,hemw=.60,cut=cut);q=s+bound(p,.075,cut,high=.020,m='Fur')+(ruff(((.375,.335,2.385,30),(.430,.370,2.345,30),(.490,.400,2.300,28)),118,lift=.045) if cut=='plate' else ruff())
    if cut=='hood':return q
    if cut:return q+fixed(.056)
    c=clear_of(np.array([[.0,-.22,2.262]]),.052,['Chest','Neck'])[0]
    a,b=np.array([.21,-.235,2.315]),np.array([-.21,-.235,2.315]);w=clear_of(curve([a,(a+c)/2,c,(b+c)/2,b],13),.030,['Chest','Neck']);q.append(dict(strap(w,(0,-1,.25),.055,.022,'Leather','Chest'),smooth=40));q.append(turned([(.060,-.02),(.060,.012),(.050,.024),(.030,.026),(.026,.040),(.004,.046)],w[6]+np.array([0,-.012,0]),(0,-1,.2),'Trim','Chest',18));return q
CLOAKS=dict(Cloak_Short=short,Cloak_Long=long__,Cloak_Mantle=mantle,Cloak_Ragged=ragged,Cloak_Fur=fur)
TUCKED={k+'_Hood':(lambda f=f:f('hood')) for k,f in CLOAKS.items()};PLATED={k+'_Plate':(lambda f=f:f('plate')) for k,f in CLOAKS.items()}
