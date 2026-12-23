"""The class chest pieces (Hauberk, Robe, Vestment, ThiefLeathers) and the three special sets (Sovereign, Hollowdeep, Hollow Hunter), made
for the player's body with the tools of starter_armour.py and of the wardrobe. They were blocks and balls that rode the torso; now each
is a fitted piece like the starter armour, skinned to the body's own bones. The names of the materials are those of the game's own.

Run:  blender -b -P Art/PhaseXII/special_armour.py          (or python with the bpy module)
Reads  the body (Assets/CharacterValidation/DungeonMotion.fbx) through Art/PhaseX/Appearance/wear_body.py.
Writes Assets/Resources/Loadout/SpecialArmour.fbx and SpecialArmour.json beside this file. SpecialArmourBuild.Build (Unity) puts the
pieces into the items' own prefabs, icons and pickups."""
import os,sys
HERE=os.path.dirname(os.path.abspath(__file__));sys.path[:0]=[HERE,os.path.join(HERE,'../PhaseX/Appearance')]
from wear_extras import *
import starter_armour as SA
from starter_armour import CHAIN,IRON,EDGE,PLATE,DARK,LEA
from tailor import disc,plate,trim,solid,shell,strap,cord,buckle,block,sleeve
f=F_
def dye(parts,to):
    """The same parts in other materials."""
    return [dict(p,m=to.get(p['m'],p['m']) if isinstance(p['m'],str) else [to.get(k,k) for k in p['m']]) for p in parts]
front_=lambda a:abs(((a-90)+180)%360-180)
back_=lambda a:abs(((a-270)+180)%360-180)
def sheet_(A,lo,hi,h,m,edge,w='Chest',rows=12,thick=.030,wide=.042,high=.018):
    """A plate over the trunk between lo(a) and hi(a), h(z,a) off the skin."""
    G=np.array([[f.on(mixed(lo(a),hi(a),t),a,h(mixed(lo(a),hi(a),t),a)) for a in A] for t in np.linspace(0,1,rows)]);v,g=T.grid(G);p=part(v,T.facing(v,g,np.array([0,0,1.95])),m,w);return [solid(p,thick,rim=edge)]+trim(p,wide,high,edge,thick+.004)
def rivet(z,a,h,m,w='Chest',r=.020,high=.016):return stud(f.on(z,a,h),f.outw(a),r,high,m,w,8)
def gem(at,out,r,m,setting,w='Chest',long_=1.25,deep=.55):
    """A cut stone in a setting."""
    o=unit(np.asarray(out,float));side=unit(np.cross((0,0,1.),o));up=np.cross(o,side);P=[]
    q=[T.turned([(r*1.28,-.030),(r*1.30,.004),(r*1.12,.016),(r*.98,.012)],at,o,setting,w,16,side=side,squash=long_)]
    n=8;A=np.arange(n)*2*math.pi/n;ring_=lambda k,h:[np.asarray(at)+(side*math.cos(a)*k+up*math.sin(a)*k*long_)*r+o*h for a in A];v=np.array(ring_(1.,.004)+ring_(.98,r*deep*.45)+ring_(.55,r*deep))
    F=[(j*n+i,j*n+(i+1)%n,(j+1)*n+(i+1)%n,(j+1)*n+i) for j in(0,1) for i in range(n)]+[(2*n,2*n+i,2*n+i+1) for i in range(1,n-1)]+[(0,i+1,i) for i in range(1,n-1)]
    c=part(v,T._signed(v,F),m,w);c['smooth']=12;return q+[c]
zig=lambda q,k,h:h*(1-abs(2*((q*k)%1)-1))
def mail(low=1.46,skirt=True,hem=1.15,sleeve_to=.25,lift=.040):
    """A mail shirt: body, short sleeves, a dagged skirt, and rows of loops where it shows."""
    c=SA.vest(f,CHAIN,lift,low=low,high=2.40);q=[solid(c,.022,inside=False)]+trim(c,.035,.014,IRON,.026,pick=lambda x:abs(x[:,0]).min()>.1);q.append(solid(SA.sleeves(f,CHAIN,.034,s0=.10,s1=sleeve_to),.014,inside=False))
    if skirt:
        sk=SA.drape(f,1.56,hem,CHAIN,.038,.095,rim=None,lap=7,rows=8,n=30,thick=.024,hem=lambda t:zig(t,5,.07)-.035,belt=1.478);q+=sk
        for s,leg,spans in ((sk[0],'LeftUpperLeg',((0,84),(276,360))),(sk[1],'RightUpperLeg',((96,264),))):
            for a0,a1 in spans:q.append(SA.hoops(SA.onto(s),(1.255,1.34,1.42),lambda u:3.0,.14,.036,IRON,lambda v,leg=leg:SA.hangs(f,v,leg,1.478),a0,a1))
    return q
def guards(lames,m,edge,wide=.034,high=.014,thick=.026):
    """Shoulder guards from the neck side down: the first goes half way with the arm, those lapped under it with the arm itself."""
    out=[]
    for i,(s0,s1,reach,h,rise,drop) in enumerate(lames):
        bone='LeftShoulderHelp' if i==0 else 'LeftArmTwist';p=SA.lame(f,s0,s1,reach,h,m,bone,rise=rise,drop=drop,rows=8,cols=21)
        if i==1:p=SA.between(f,p,'LeftShoulderHelp','LeftArmTwist',.5 if len(lames)>2 else .7)
        out+=[solid(p,thick,rim=edge)]+trim(p,wide,high,edge,thick+.002)
    return both(out[::-1] if 0 else out,B)
# ================================================================ the class chest pieces
def hauberk():
    """Breast and back plates over mail, two-lame shoulders, a broad belt."""
    S,G,H='GearSteel','GearBrass','GearHide';q=mail()
    keel=lambda z,a:.060*max(0,1-front_(a)/38)*(.25+.75*bump(z,1.90,.24))
    q+=sheet_(np.linspace(2,178,31),lambda a:1.665+.050*min(1,front_(a)/85),lambda a:2.275+.085*ease(front_(a)/42)-.30*ease((front_(a)-46)/44),lambda z,a:.074+keel(z,a),S,EDGE)
    q+=sheet_(np.linspace(196,344,25),lambda a:1.70+.03*back_(a)/80,lambda a:2.355-.02*ease(1-back_(a)/40)-.30*ease((back_(a)-46)/36),lambda z,a:.070+.02*max(0,1-back_(a)/25)*bump(z,1.95,.3),S,EDGE)
    # straps over the shoulders and at the sides hold the two together
    for s in(1,-1):
        bb=['Chest','Neck','LeftShoulder','RightShoulder','LeftShoulderHelp','RightShoulderHelp'];x=s*.292;hit=lambda o,d_:B.cast(np.array(o,float),np.array(d_,float),bb);P=[hit((x,-1.,z),(0,1,0)) for z in(2.185,2.255)]+[hit((x,y,3.),(0,0,-1)) for y in(-.100,-.030,.045,.120)]+[hit((x,1.,z),(0,-1,0)) for z in(2.290,2.215)];P=[h_[0] for h_ in P if h_ is not None]
        P=curve(P,14);k,n,d,_=B.near(P,['Chest','Neck','LeftShoulder','RightShoulder']);P=P+n*(.052+.046*ease((np.abs(np.linspace(-1,1,len(P)))-.35)/.35)-d)[:,None];n=unit(n*np.array([.25,1,1]));q.append(strap(P,n,.070,.024,H,'Chest'));q+=buckle(P[2]+n[2]*.014,n[2],unit(P[3]-P[1]),.085,.080,G,'Chest',.010)
    q.append(SA.belt(f,1.555,.070,.120,H,.036,w='Hips'));o=f.on(1.555,90,.096);q+=buckle(o,(0,-1,0),(0,0,1),.175,.155,G,'Hips',.016)
    for a in(30,55,125,150,210,240,300,330):q.append(rivet(1.555,a,.094,G,'Hips',.018))
    q+=guards([(-.236,.062,75,lambda u,t:.066+.012*ease((u+.05)/.1),.03,.05),(.0,.205,73,lambda u,t:.040+.040*ease(u/.18),.05,0.)],S,G)
    return q
def robe():
    """A deep blue robe under a mantle, banded in brass, a blue stone at the throat, a hide belt."""
    C_,G,H,A_='GearCloth','GearBrass','GearHide','GearAzure'
    c=SA.vest(f,C_,.034,low=1.46,neck=SA.vee(2.40,.13,.13));q=[solid(c,.022,inside=False)];q.append(solid(SA.sleeves(f,C_,.026,s0=.10,s1=.22),.012,inside=False))
    q+=SA.drape(f,1.545,.80,C_,.036,.150,rim=G,lap=9,rows=13,n=26,thick=.020,edge=.05)
    # the band down the front
    P=np.array([f.on(z,90,.050) for z in np.linspace(2.27,1.60,16)]);q.append(strap(P,[(0,-1,0)]*16,.105,.026,G,f.trunkw(P)));P2=np.array([f.on(z,90,.060) for z in np.linspace(2.26,1.60,16)]);q.append(strap(P2,[(0,-1,0)]*16,.066,.026,C_,f.trunkw(P2)))
    # the mantle, cut to a point before and behind
    n=48;R_=[]
    for t in np.linspace(0,1,9):
        row=[]
        for a in np.arange(n)*2*math.pi/n:
            x,y=math.cos(a),-math.sin(a);w=mixed(.27,.600,ease(t*.95)**.8);dp=mixed(.245,.365,ease(t));z=mixed(2.430,2.020,t**1.3)-(.02+.16*(1-abs(x))**2)*t**2;row.append((x*w,y*dp-.005,z))
        R_.append(row)
    v,g=T.grid(np.array(R_),True);p=part(v,T.facing(v,g,np.array([0,0,1.9])),C_,'Chest')
    for _ in range(4):k,nn,d,w=B.near(p['v']);p['v']=p['v']+nn*np.maximum(.066+.034*ease((np.abs(p['v'][:,0])-.42)/.12)-d,0)[:,None];p['w']=w;p=T.smoothed(p,2)
    p['w']=B.weights(p['v']);q+=[solid(p,.024,inside=True)]+trim(p,.055,.016,G,.028)
    # a collar that stands
    n=34;R_=[]
    for t in np.linspace(0,1,5):R_.append([[(.268+.050*t)*math.cos(a),-(.240+.050*t)*math.sin(a),2.375+.125*t-.050*max(0,math.sin(a))-.02*t*max(0,math.sin(a))] for a in np.radians(np.linspace(108,432,n))])
    v,g=T.grid(np.array(R_));p=part(v,T.facing(v,g,np.array([0,0,2.4])),C_,'Chest');q+=[solid(p,.028,rim=G)]+trim(p,.036,.014,G,.032)
    o=np.array([0,-.292,2.270]);k,nn,d,_=B.near(o[None],['Chest','Neck']);q+=gem(k[0]+nn[0]*.098,(0,-1,.10),.056,A_,G)
    q.append(SA.belt(f,1.555,.060,.095,H,.032,w='Hips'));q+=buckle(f.on(1.555,90,.086),(0,-1,0),(0,0,1),.135,.125,G,'Hips',.014)
    return q
def panel(a0,a1,z0,z1,h,m,edge,rows=15,cols=13,thick=.022,wide=.036,belt=1.50,point=0.,off=0.):
    """One cloth panel from the breast (or the shoulder blades) down over the belt, hanging between and before both thighs."""
    P=[]
    for t in np.linspace(0,1,rows):
        row=[]
        for s in np.linspace(0,1,cols):
            a=mixed(a0,a1,s);z=mixed(z0,z1-point*(1-abs(2*s-1)),t);q=f.on(max(z,1.58),a,h);
            if z<1.62:o=f.over(z,a,mixed(h+.016,h+.066+off,ease((1.62-z)/.35)));q=mixed(q,o,ease((1.62-z)/.10));q[2]=z
            row.append(q)
        P.append(row)
    v,g=T.grid(np.array(P));p=part(v,T.facing(v,g,np.array([0,0,1.6])),m,'Hips');w=f.trunkw(v);k=ease((1.60-v[:,2])/.12)[:,None];L=SA.hangs(f,np.c_[np.abs(v[:,0]),v[:,1:]],'LeftUpperLeg',belt);R=SA.hangs(f,v,'RightUpperLeg',belt);s=ease((v[:,0]+.20)/.40)[:,None];p['w']=w*(1-k)+(L*s+R*(1-s))*k
    return [solid(p,SA.thins(v,thick))]+trim(p,wide,.012,edge,thick+.004)
def vestment():
    """A linen tunic under a tabard, a gold stole, and the sun on the breast."""
    L,G='GearLinen','GearBrass'
    c=SA.vest(f,L,.030,low=1.46,neck=SA.vee(2.395,.14,.13));q=[solid(c,.020,inside=False)];s=SA.sleeves(f,L,.033,s0=.10,s1=.27);q.append(solid(s,.012,inside=False));q+=trim(s,.040,.012,G,.016,pick=lambda x:abs(x[:,0]).min()>.45)
    q+=SA.drape(f,1.545,1.04,L,.034,.100,rim=None,lap=8,rows=9,n=26,thick=.018)
    for s_ in(1,-1):    # its hem is banded only where the tabard leaves it in sight
        A=np.linspace(-62,62,21);at=lambda h:np.array([f.over(1.056,a,h) for a in A])*(s_,1,1);P=at(.098);q.append(strap(P,unit(at(.2)-P),.034,.014,G,SA.hangs(f,P,'LeftUpperLeg' if s_>0 else 'RightUpperLeg',1.50)))
    q+=panel(56,124,2.275,.90,.066,L,G,point=.05)+panel(236,304,2.350,.92,.072,L,G,point=.05,off=.030)
    # the stole: round the neck and down both sides of the tabard, a cross and a fringe at each end
    for s in(1,-1):
        z=np.linspace(0,1,17);a=np.array([90-s*mixed(47,27,ease(t*1.6)) for t in z]);Z=mixed(2.300,1.16,z);P=[]
        for a_,b_ in zip(a,Z):
            u=f.on(max(b_,1.58),a_,.098)
            if b_<1.62:o=f.over(b_,a_,mixed(.112,.160,ease((1.62-b_)/.35)));u=mixed(u,o,ease((1.62-b_)/.10));u[2]=b_
            P.append(u)
        bk=[f.on(2.330,90-s*x,.100) for x in(178,140,105)];bk=[np.array([s*.0,.300,2.400]),np.array([s*.175,.250,2.420]),np.array([s*.285,.085,2.428]),np.array([s*.290,-.085,2.392])];k,nn,d,_=B.near(np.array(bk),['Chest','Neck','LeftShoulder','RightShoulder']);bk=np.array(bk)+nn*np.maximum(.076-d,0)[:,None]
        P=curve(list(bk)+P,38);k,nn,d,_=B.near(P,['Chest','Neck','Spine','LeftShoulder','RightShoulder','Hips']);U=np.where((P[:,2]<1.60)[:,None],np.array([[0,-1.,0]]),nn);w=f.trunkw(P);h=ease((1.60-P[:,2])/.12)[:,None];leg=SA.hangs(f,np.c_[np.abs(P[:,0]),P[:,1:]],'LeftUpperLeg',1.50);
        if s<0:
            m=np.zeros_like(leg)
            for i,b in enumerate(B.names):m[:,B.names.index(b.replace('Left','Right') if b.startswith('Left') else b)]+=leg[:,i]
            leg=m
        w=w*(1-h)+leg*h;q.append(strap(P,U,.098,.022,G,w));e=P[-1];W=np.repeat(w[-1:],3,0)
        for j in np.linspace(-1,1,5):c0=e+np.array([j*.040,0,0]);q.append(cord([c0+(0,0,.01),c0-(0,0,.030),c0-(0,0,.062)],[.012,.011,.006],L,W,5))
        c0=P[-5];W4=np.repeat(w[-5:-4],2,0);q+=[strap(np.array([c0+(0,-.012,.048),c0+(0,-.012,-.048)]),[(0,-1,0)]*2,.018,.010,L,W4),strap(np.array([c0+(-.034,-.012,.012),c0+(.034,-.012,.012)]),[(0,-1,0)]*2,.018,.010,L,W4)]
    # the sun
    o=f.on(2.035,90,.092);q+=disc(o,(0,-1,.06),.078,.030,G,'Chest',rim=None,thick=.02,n=20,boss=.0)
    for i in range(12):
        a=i*math.pi/6;d=np.array([math.sin(a),0,math.cos(a)]);r0,r1=.088,(.150 if i%2==0 else .125);c0=o+d*r0+(0,-.004,0);c1=o+d*r1+(0,-.004,0);sd=np.array([math.cos(a),0,-math.sin(a)])*.018;v=np.array([c0-sd,c0+sd,c1,c0-sd+(0,.022,0),c0+sd+(0,.022,0),c1+(0,.022,0),(c0*2+c1)/3+(0,-.014,0)]);F=[(0,1,6),(1,2,6),(2,0,6),(3,5,4),(0,3,4,1),(1,4,5,2),(2,5,3,0)];r=part(v,T._signed(v,F),G,'Chest');r['smooth']=15;q.append(r)
    for z,k in((1.565,0),(1.525,.004)):P,U=f.ring(lambda a:z+.010*math.sin(math.radians(a*2)),.092+k,44);q.append(cord(P,.024,G,'Hips',8,True))
    return q
def thief():
    """Close dark leathers laced down the front, a high collar, lapped shoulders, small knives on a strap across the breast."""
    D,H,S,G='ThiefShade','GearHide','GearSteel','GearBrass'
    c=SA.vest(f,D,.038,low=1.475,neck=SA.vee(2.41,.17,.12));q=[solid(c,.030,inside=False,rim=H)]+trim(c,.040,.014,H,.032,pick=lambda x:x[:,2].mean()>1.6);q.append(solid(SA.sleeves(f,H,.032,s0=.10,s1=.21),.012,inside=False))
    # lacing
    for i,z in enumerate(np.linspace(2.19,1.70,7)):
        for s in(1,-1):a,b=f.on(z,90-s*6.5,.054),f.on(z-.062,90+s*6.5,.054);q.append(cord([a,(a+b)/2+(0,-.010,0),b],.0095,H,f.trunkw(np.array([a,a,b])),6,up=(0,-1,0)))
    # collar
    n=32;R_=[]
    for t in np.linspace(0,1,5):R_.append([[(.282+.040*t)*math.cos(a),-(.236+.056*t)*math.sin(a),2.330+.165*t-.045*max(0,math.sin(a))] for a in np.radians(np.linspace(122,418,n))])
    v,g=T.grid(np.array(R_));p=part(v,T.facing(v,g,np.array([0,0,2.4])),D,'Chest');q+=[solid(p,.030,rim=H)]+trim(p,.030,.012,H,.034)
    q+=guards([(-.236,.070,72,lambda u,t:.058+.010*ease((u+.05)/.1),.03,.05),(.010,.195,71,lambda u,t:.036+.042*ease(u/.16),.05,0.)],D,H)
    # the strap, and the knives in it
    L_=[(-.262,.060,2.372),(-.250,-.130,2.300),(-.165,-.262,2.150),(-.030,-.300,1.985),(.120,-.292,1.815),(.250,-.225,1.680),(.330,-.080,1.590),(.330,.080,1.600),(.240,.225,1.720),(.060,.292,1.920),(-.110,.280,2.115),(-.225,.190,2.290)];P=curve(L_+[L_[0]],70)[:-1]
    for _ in range(2):k,nn,d,_w=B.near(P,['Chest','Spine','Neck','LeftShoulder','RightShoulder','Hips']);P=P+nn*(.058-d)[:,None]
    nn=unit(nn+.6*np.roll(nn,1,0)+.6*np.roll(nn,-1,0));q.append(strap(P,nn,.088,.026,H,f.trunkw(P),closed=True));tn=unit(np.roll(P,-1,0)-np.roll(P,1,0))
    for i in(13,17,21,25):
        o,t_,u=P[i]+nn[i]*.026,tn[i],nn[i];dn=unit(np.cross(u,t_));dn=dn if dn[2]<0 else -dn;R3=np.stack([unit(np.cross(u,-dn)),u,-dn],1);w='Chest' if o[2]>1.86 else 'Spine';q+=[block((.046,.022,.115),.008,o+dn*.030,R3,D,w,2),block((.052,.026,.020),.006,o-dn*.034,R3,G,w,1),cord([o-dn*.040,o-dn*.105],.013,H,w,7),stud(o-dn*.104,-dn,.017,.014,S,w,8)]
    o=P[8]+nn[8]*.018;q+=buckle(o,nn[8],tn[8],.105,.095,S,'Chest',.011)
    q.append(SA.belt(f,1.555,.060,.110,H,.034,w='Hips'));q+=buckle(f.on(1.555,90,.086),(0,-1,0),(0,0,1),.145,.135,S,'Hips',.015)
    q+=SA.pouch(f,1.45,-32,.106,(.19,.12,.19),D,H,lean=20);q[-1]=dict(q[-1],m=S)
    q+=SA.drape(f,1.545,1.29,H,.026,.050,rim=None,lap=8,rows=5,n=22,thick=.014)
    for a0,a1,z1,pt in((10,74,1.20,.045),(-76,-10,1.24,.03)):q+=both(SA.tasset(f,1.54,z1,a0,a1,.040,.074,D,H,point=pt,lift=.05 if a0>0 else 0,thick=.022,belt=1.49),B)
    return q
# ================================================================ the three special sets
def opened(half,top,low,mouth,x,y,z):
    """A helm's face: wide at the eyes, drawn in below them to a narrow gap before the mouth, open at the chin. Above 0 where there is metal."""
    w=mixed(mouth,half,ease((z-2.560)/.150));up=np.maximum(0,(z-2.86)/(top-2.86));d=((np.abs(x)/w)**2.8+up**2.8)**(1/2.8)-1;return np.where(y<-.02,d*w,.3)
def sovereign():
    """Blackened steel edged with brass, a thin blue seam down the breast; a crowned and crested helm open at the eyes, broad shoulders."""
    K,G,A_='SetBlackSteel','SetBrass','SetAzure';d=SA.ironplate(f);to={PLATE:K,EDGE:G,CHAIN:'SetIron',DARK:'SetLeather',IRON:G};out={}
    # ---- the helm
    def keep(x,y,z):line=np.where(y<.05,2.505+.10*ease((y+.42)/.30)*0,2.60-.05*ease((y-.05)/.3));return np.minimum(opened(.375,3.105,2.5,.105,x,y,z),z-line)
    cap,_=SA.skull(f,.066,K,keep,n=72,rows=44);v=cap['v'];v[:,2]+=.030*ease((v[:,2]-3.15)/.35);cap['v']=v;q=[solid(cap,.034,rim=G)]+trim(cap,.045,.018,G,.036)
    # a low ridge over the eyes and a circlet of points above it
    n=60;A=np.arange(n)*360./n;zc=3.215;k=(zc-f.C[2])/f.R[2];r=math.sqrt(1-k*k);P=[];U=[]
    for a in A:t=math.radians(a);c=f.C+np.array([math.cos(t)*f.R[0]*r,-math.sin(t)*f.R[1]*r,zc-f.C[2]]);u=unit((c-f.C)/f.R**2);P.append(c+u*.078);U.append(u)
    q.append(strap(np.array(P),U,.070,.030,G,'Head',closed=True))
    for i in range(12):
        a=90+i*30;t=math.radians(a);big=i%2==0;h=.150 if i==0 else .115 if big else .070;o=np.array([math.cos(t),-math.sin(t),0]);b=f.C+np.array([math.cos(t)*f.R[0]*r,-math.sin(t)*f.R[1]*r,zc-f.C[2]]);u=unit((b-f.C)/f.R**2);b=b+u*.090;sd=np.array([-math.sin(t),-math.cos(t),0]);up=unit(np.array([0,0,1.])+o*-.10);w=.052 if big else .036
        F_v=np.array([b-sd*w,b+sd*w,b+sd*w*.55+up*h*.45,b+up*h,b-sd*w*.55+up*h*.45]);bk=F_v-o*.024;vv=np.vstack([F_v,bk]);F=[(0,1,2),(0,2,4),(2,3,4),(5,7,6),(5,9,7),(7,9,8)]+[(j,5+j,5+(j+1)%5,(j+1)%5) for j in range(5)];p=part(vv,T._signed(vv,F),G,'Head');p['smooth']=20;q.append(p)
        if big:q+=gem(b+o*.018,o,.022 if i else .034,A_,G,'Head',1.2,.6)
    # the crest: a blade of steel from the brow to the nape, edged in brass, with a blue line along it
    m=30;B_=np.linspace(40,200,m);lo=[];hi=[]
    for x in B_:t=math.radians(x);dv=np.array([0,-math.cos(t),math.sin(t)]);g=f.C+dv/np.linalg.norm(dv/f.R)*1.;u=unit((g-f.C)/f.R**2);s_=(x-40)/160;lo.append(g+u*(.040+.030*ease((g[2]-3.15)/.35)));hi.append(g+u*(.085+.030*ease((g[2]-3.15)/.35)+.175*math.sin(math.pi*min(1,s_*1.05+.02))**.55*(1-.35*s_)))
    lo,hi=np.array(lo),np.array(hi);V=[];cols=[(-.026,0),(-.017,.55),(-.012,1.),(.012,1.),(.017,.55),(.026,0)]
    for a_,b_ in zip(lo,hi):V.append([mixed(a_,b_,h)+np.array([x,0,0]) for x,h in cols])
    vv,F=T.grid(np.array(V));F=list(F)+[tuple(range(6))[::-1],tuple((m-1)*6+i for i in range(6))];F=[t for z in F for t in([z] if len(z)<5 else [(z[0],z[i],z[i+1]) for i in range(1,len(z)-1)])];q.append(dict(part(vv,T._signed(vv,F),K,'Head'),smooth=40))
    U=unit(hi-lo);q.append(strap(hi,U,.040,.026,G,'Head'));mid=mixed(lo,hi,.50)
    for sx in(1,-1):q.append(strap(mid[2:-2]+np.array([sx*.017,0,0]),np.repeat([[sx,0.,0.]],m-4,0),.020,.010,A_,'Head'))
    for sx in(1,-1):q.append(stud(f.head((sx,-.05,-.22),.095),(sx,0,0),.030,.022,G,'Head',10))
    out['Head']=q
    # ---- the breast: the plate set's, blackened, with the seam, a raised edge on each shoulder and a blue stone in each round guard
    c=dye(d['Chest'],to);keel=lambda z:.062+.075*(.25+.75*bump(z,1.86,.26))+.012*bump(z,2.10,.12);z=np.linspace(2.235,1.625,18);P=np.array([f.on(a,90,keel(a)+.010) for a in z]);c.append(strap(P,[(0,-1,0)]*18,.052,.020,G,'Chest'));P=np.array([f.on(a,90,keel(a)+.022) for a in z[1:-1]]);c.append(strap(P,[(0,-1,0)]*16,.024,.016,A_,'Chest'))
    c+=both(gem((.315-.006,-.318-.030,2.135+.004),(.30,-1,.16),.036,A_,G),B)
    A=np.linspace(-1,1,17);R0=[];R1=[]
    lam=lambda s_,h_:SA.lame(f,s_,s_+.001,66,h_,'x',rows=2,cols=17)['v'][:17]
    lo_,hi_=lam(-.190,.104),lam(-.205,.122);rise=np.cos(A*math.pi/2)**.7;hi_=hi_+np.outer(rise*.070,(.55,0,1.));G2=np.array([mixed(lo_,hi_,t) for t in np.linspace(0,1,5)]);vv,g=T.grid(G2);p=part(vv,T.facing(vv,g,np.array([.0,0,2.35])),K,'LeftShoulderHelp');p['f']=[t[::-1] for t in p['f']];c+=both([dict(solid(p,.024,rim=G),smooth=60)]+trim(p,.026,.014,G,.028),B)
    out['Chest']=c;out['Arms']=dye(d['Arms'],to)
    # ---- the boots: the plate set's sabatons and a greave of their own to below the knee
    ft=dye(d['Feet'],to);k,an=f.knee,f.ankle;s_=lambda u:(u-k-.16)/(an-.02-k-.16);p=sleeve(f.leg,np.linspace(k+.16,an-.02,10),lambda u,a:.060+.02*bump(s_(u),.25,.28)+.026*ease((s_(u)-.76)/.24)+.012*max(0,1-abs(a-90)/30),K,28,w='LeftLowerLeg',round_=.25);g_=[solid(p,.028,rim=G)]+trim(p,.040,.017,G,.03)
    for t in(.42,):u=mixed(k+.16,an-.02,t);g_.append(SA.round_limb(f.leg,u,.060+.02*bump(t,.25,.28)+.020,.040,G,'LeftLowerLeg',.018))
    out['Feet']=ft+both(g_,B);return out
def hollowdeep():
    """Riveted iron over dark leather, with blue crystals at the brow, the breast, the cuffs and the boots."""
    L,I,C_,D='SetLeather','SetIron','SetCrystal','SetHound';d=SA.leather(f);to={LEA:L,DARK:D,IRON:I};out={}
    # ---- a miner's cap: iron over leather, a short brim, a neck flap
    cap,_=SA.skull(f,.050,I,lambda x,y,z:SA.capline(x,y,z,front=3.150,ear=3.020,nape=2.960),n=64,rows=40);q=[solid(cap,.032)]
    n=56;A=np.arange(n)*360./n;R_=[]
    line=lambda a:SA.capline(np.array([math.cos(math.radians(a))*.45]),np.array([-math.sin(math.radians(a))*.45-.033]),np.array([0.]),front=3.150,ear=3.020,nape=2.960)[0]*-1
    for t in np.linspace(0,1,4):
        row=[]
        for a in A:
            z=line(a)+.022;r=math.radians(a);k=np.clip((z-f.C[2])/f.R[2],-.98,.98);s_=math.sqrt(1-k*k);b=f.C+np.array([math.cos(r)*f.R[0]*s_,-math.sin(r)*f.R[1]*s_,z-f.C[2]]);o=np.array([math.cos(r),-math.sin(r),0.]);w=.120+.035*max(0,math.sin(r))**2;row.append(b+o*(.058+w*t)+np.array([0,0,-.030*t+.012*t*t]))
        R_.append(row)
    v,g=T.grid(np.array(R_),True);p=part(v,T.facing(v,g,np.array([0,0,2.7])),I,'Head');q+=[dict(solid(p,.026),smooth=60)]+trim(p,.034,.016,D,.030,pick=lambda x:np.hypot(x[:,0],x[:,1]+.033).mean()>.55)
    for a in np.arange(12)*30.+15:
        z=line(a)+.085;r=math.radians(a);k=(z-f.C[2])/f.R[2];s_=math.sqrt(max(0,1-k*k));b=f.C+np.array([math.cos(r)*f.R[0]*s_,-math.sin(r)*f.R[1]*s_,z-f.C[2]]);u=unit((b-f.C)/f.R**2);q.append(stud(b+u*.054,u,.024,.018,D,'Head',8))
    for ax in(0,1):   # two iron bands over the crown
        P=[];U=[]
        for a in np.linspace(16,164,21):
            dv=np.array([math.cos(math.radians(a)),0,math.sin(math.radians(a))]) if ax==0 else np.array([0,-math.cos(math.radians(a)),math.sin(math.radians(a))]);x=f.head(dv,.054)
            if x[2]<(3.16 if (ax==1 and x[1]<0) else 3.06):continue
            P.append(x);U.append(unit((x-f.C)/f.R**2))
        q.append(strap(P,U,.070,.026,D,'Head'))
    q+=gem(f.head((0,-1,.62),.074),(0,-1,.45),.074,C_,D,'Head',1.30,.85)
    n=25;R_=[]
    for t in np.linspace(0,1,7):
        row=[]
        for a in np.linspace(196,344,n):r=math.radians(a);z=mixed(2.985,2.520,t);k=np.clip((z-f.C[2])/f.R[2],-.98,.98);s_=math.sqrt(1-k*k);b=f.C+np.array([math.cos(r)*f.R[0]*s_,-math.sin(r)*f.R[1]*s_,z-f.C[2]]);u=unit((b-f.C)/f.R**2);row.append(b+u*.034+np.array([math.cos(r),-math.sin(r),0])*.060*ease((t-.55)/.45))
        R_.append(row)
    v,g=T.grid(np.array(R_));p=part(v,T.facing(v,g,f.C),L,'Head');q+=[dict(solid(p,.024),smooth=60)]+trim(p,.036,.012,D,.028)
    out['Head']=q
    # ---- the breast: the leather set's jerkin without its buckles, two bands of riveted iron across it, iron on the shoulders
    c=[p for p in dye(d['Chest'],to)];c=[p for p in c if not (isinstance(p['m'],str) and p['m']==I and p['v'][:,2].mean()>1.66 and p['v'][:,1].mean()<-.2)]
    for z0,z1,h in((1.985,2.185,.066),(1.700,1.850,.064)):
        c+=sheet_(np.linspace(22,158,25),lambda a,z0=z0:z0-.030*(1-min(1,front_(a)/60)),lambda a,z1=z1:z1-.025*(1-min(1,front_(a)/60)),lambda z,a,h=h:h+.018*max(0,1-front_(a)/30),I,D,rows=5,wide=.030,high=.014)
        for a in(34,52,128,146):c.append(rivet((z0+z1)/2,a,h+.028,D,r=.024,high=.020))
    c+=gem(f.on(2.070,90,.122),(0,-1,.06),.080,C_,D,'Chest',1.30,.85)
    for s_ in(1,-1):c+=gem(f.on(1.768,90-s_*20,.098),f.outw(90-s_*20),.042,C_,D,'Chest',1.2,.8)
    c+=SA.drape(f,1.545,1.27,D,.026,.050,rim=None,lap=8,rows=5,n=22,thick=.014)
    c=[dict(p,m=I) if isinstance(p['m'],str) and p['m']==L and p['v'][:,2].mean()>2.12 and np.abs(p['v'][:,0]).min()>.40 and len(p['v'])>60 else dict(p,m=[I if k==L else k for k in p['m']]) if not isinstance(p['m'],str) and np.abs(p['v'][:,0]).min()>.40 and p['v'][:,2].mean()>2.12 else p for p in c]
    out['Chest']=c
    # ---- gloves with crystal cuffs
    a_=dye(d['Arms'],to);e,w_=f.elbow,f.wrist;ex=[]
    ex.append(dict(solid(sleeve(f.arm,np.linspace(w_-.125,w_-.018,4),lambda u,a:.052+.010*ease((u-w_+.125)/.1),I,26,w='LeftLowerArm'),.026,rim=D),smooth=50))
    for a in(0,72,144,216,288):ex+=gem(f.arm.at(w_-.072,a,.078),f.arm.at(w_-.072,a,1)-f.arm.at(w_-.072,a,0),.026,C_,D,'LeftLowerArm',1.2,.8)
    ex+=[solid(plate(f.arm,np.linspace(w_+.015,w_+.135,5),np.linspace(-52,52,9),.030,I,'LeftHand',round_=.1),.020,rim=D)]
    out['Arms']=a_+both(ex,B)+[SA.gloves(f,L)]
    # ---- boots with iron toes
    b=dye(d['Feet'],to);cp=shell(B,lambda P,W:np.minimum(-.285-P[:,1],.4+0*P[:,0])-.25*np.maximum(0,P[:,2]-.13),lambda P,n:.058*(1-.8*np.clip(-n[:,2],0,1)),m=I,soft=8);cp['v'][:,2]=np.maximum(cp['v'][:,2],-.014);b+=[solid(cp,.026,inside=False,rim=D)]+trim(cp,.035,.014,D,.03)
    b+=both(gem(f.leg.at(f.knee+.275,90,.112),f.leg.at(f.knee+.275,90,1)-f.leg.at(f.knee+.275,90,0),.040,C_,D,'LeftLowerLeg',1.25,.85),B);out['Feet']=b;return out
def fang(at,down,l,r,m,w):
    P=curve([at,np.asarray(at)+np.asarray(down)*l*.5+(0,-.010,0),np.asarray(at)+np.asarray(down)*l],6);return cord(P,r*(1-np.linspace(0,1,6))**.7+.003,m,w,7)
def hunter():
    """Close hide with ragged edges, hound-leather straps and bone toggles; a cowl that leaves the face free; no plate at all."""
    H,D,N='SetHide','SetHound','SetBone';out={}
    c=hood(inside=True);c=dye(c,dict(Cloth=H,Trim=D))
    # a tuft of hound's fur round the face of the cowl, and two ears of hide
    edge_=max((p for p in c if p['m']==D),key=lambda p:p['v'][:,2].max())['v'];m_=edge_.mean(0);ang=np.arctan2(edge_[:,0]-m_[0],edge_[:,2]-m_[2]);ed=[]
    for i in range(38):
        t=2*math.pi*(i+.5)/38-math.pi
        if abs(abs(t)-math.pi)<.16:continue      # open under the chin
        near=np.abs((ang-t+math.pi)%(2*math.pi)-math.pi)<.10;q=edge_[near].mean(0);o=unit(np.array([math.sin(t)*.35,-.95,math.cos(t)*.35]));dn=unit(np.array([math.sin(t),.30,math.cos(t)]));p=lock(curve([q-o*.02,q+o*.045+dn*.030,q+dn*.125+o*.010],5),.088,.045,D,'Head',o,6,.04,.8,.35);p['smooth']=70;ed.append(p)
    c+=ed
    for s in(1,-1):
        b=f.head((s*.62,.05,.95),.075);P=curve([b-unit(b-f.C)*.05,b+np.array([s*.05,.01,.085]),b+np.array([s*.075,.02,.190])],6);p=lock(P,.150,.050,H,'Head',np.array([s*.35,-1,.1]),8,.06,.85,.30);p['smooth']=60;c.append(p)
    out['Head']=c
    v_=SA.vest(f,H,.036,low=lambda P:1.46,neck=SA.vee(2.395,.10,.10));q=[solid(v_,.026,inside=False,rim=D)]+trim(v_,.034,.012,D,.028,pick=lambda x:x[:,2].mean()>1.6);q.append(solid(SA.sleeves(f,H,.026,s0=.10,s1=.235),.014,inside=False))
    # a mantle of hound's fur on the shoulders
    rng=np.random.default_rng(8)
    for j,(x,y,z,n) in enumerate(((.360,.300,2.360,24),(.450,.340,2.315,28),(.545,.372,2.255,30))):
        for i in range(n):
            a=2*math.pi*(i+.5*(j%2))/n+rng.uniform(-.05,.05);o=unit(np.array([math.sin(a)/x,math.cos(a)/y,0]));c0=clear_of(np.array([[x*math.sin(a),.012+y*math.cos(a),z-.055*(1-math.cos(a))/2]]),.048+.010*(2-j),SHO)[0];wt=B.weights(c0[None],SHO);t=tuft(c0,unit(o*.80+np.array([rng.uniform(-.1,.1),0,-.75])),unit(o*.6+np.array([0,0,.8])),.165*rng.uniform(.88,1.12),.135,D);t['w']=np.repeat(wt,len(t['v']),0);q.append(t)
    # straps across, bone toggles down the front
    P=np.array([f.on(z,90+44*(z-1.90)/.42,.052) for z in np.linspace(2.27,1.60,16)]);q.append(strap(P,[f.outw(90+44*(z-1.90)/.42) for z in np.linspace(2.27,1.60,16)],.075,.024,D,f.trunkw(P)))
    for z in(2.09,1.95,1.81,1.68):
        o=f.on(z,86,.080);W=f.trunkw(np.array([o,o]));q.append(T.turned([(.004,-.072),(.018,-.066),(.021,-.030),(.014,0),(.021,.030),(.018,.066),(.004,.072)],o,(1,-.10,.18),N,'Chest' if z>1.86 else 'Spine',9))
        for s in(1,-1):A_=np.linspace(86,86+s*20,6);Q=np.array([f.on(z+.012*abs(a-86)/20,a,.058) for a in A_]);q.append(cord(Q,.011,D,f.trunkw(Q),6))
    q.append(SA.belt(f,1.555,.056,.100,D,.032,w='Hips'));q.append(T.turned([(.004,-.095),(.024,-.088),(.028,-.040),(.018,0),(.028,.040),(.024,.088),(.004,.095)],f.on(1.555,90,.100),(1,0,.10),N,'Hips',10))
    q+=SA.drape(f,1.545,1.20,H,.034,.090,rim=None,lap=9,rows=8,n=34,thick=.020,hem=lambda t:zig(t,7,.085)+.035*math.sin(t*19)-.04,belt=1.49)
    for a in(38,52,130,146):q.append(fang(f.on(1.500,a,.096),(0,0,-1),.115,.018,N,'Hips'))
    # a string of teeth at the throat
    A_=np.linspace(38,142,9);Q=np.array([f.on(2.250-.085*math.cos(math.radians(a-90)*1.6),a,.062) for a in np.linspace(30,150,19)]);q.append(cord(Q,.010,D,f.trunkw(Q),6))
    for a in np.linspace(58,122,5):o=f.on(2.250-.085*math.cos(math.radians(a-90)*1.6),a,.070);q.append(fang(o,(0,-.1,-1),.070,.014,N,'Chest'))
    out['Chest']=q
    # ---- grips: wrapped forearms, thin gloves, bone on the knuckles
    e,w_=f.elbow,f.wrist;a_=[]
    for i,u in enumerate(np.linspace(e+.155,w_-.045,5)):a_.append(SA.round_limb(f.arm,u,.016+.005*(i%2),.082,H if i%2 else D,'LeftLowerArm',.020,skew=.012,phase=50*i))
    p=sleeve(f.arm,np.linspace(e+.085,e+.175,4),lambda u,a:.040+.020*ease((e+.175-u)/.09),D,24,w='LeftLowerArm');a_+=[solid(p,.024)]
    for i in range(9):
        a=i*40;o=f.arm.at(e+.100,a,.050);u=unit(f.arm.at(e+.1,a,1)-f.arm.at(e+.1,a,0));dn=unit(-f.arm.frame(e+.1)[1]+u*.45);t=tuft(o,dn,u,.115,.115,D,'LeftLowerArm',.045);a_.append(t)
    for t in(-.030,.0,.030):pass
    J=B.J
    for k in('Index','Middle','Ring','Little'):
        h_=J['Left%s1'%k];o=unit(f.arm.at(w_+.1,0,1)-f.arm.at(w_+.1,0,0));hit=B.cast(h_+o*.2,-o,None);c0=hit[0] if hit else h_+o*.03;a_.append(stud(c0+o*.010,o,.021,.022,N,'LeftHand',8))
    out['Arms']=both(a_,B)+[SA.gloves(f,H)]
    # ---- treads: soft boots, crossed straps, fur at the top, a toggle at the side
    b=SA.boots(f,H,.030,.56,sole=D,soles=.012);k,an=f.knee,f.ankle;s_=[]
    for q0,sg in((0,1),(180,-1)):
        x=np.linspace(0,1,40);u=mixed(an-.035,an-.330,x);A_=q0+sg*x*360*1.25;P=np.array([f.leg.at(a,b_,.044) for a,b_ in zip(u,A_)]);C0=np.array([f.leg.frame(a)[0] for a in u]);s_.append(strap(P,unit(P-C0),.045,.018,D,'LeftLowerLeg'))
    for i in range(12):
        a=i*30;top=an-.375;o=f.leg.at(top,a,.046);u=unit(f.leg.at(top,a,1)-f.leg.at(top,a,0));t=tuft(o,unit(np.array([0,0,-1.])+u*.40),u,.125,.115,D,'LeftLowerLeg',.045);s_.append(t)
    s_.append(T.turned([(.004,-.060),(.017,-.054),(.020,-.024),(.013,0),(.020,.024),(.017,.054),(.004,.060)],f.leg.at(an-.190,0,.078),(0,1,.15),N,'LeftLowerLeg',9));out['Feet']=b+both(s_,B);return out
def fan(at,out,up,r,spread,ribs,m,edge,w,hollow=.18,dish=.10,thick=.020,deep=.10,wide=.022):
    """A scallop standing at a point: ribs from its foot to a scalloped rim, a little dished. out: the way its face looks."""
    at=np.asarray(at,float);o=unit(np.asarray(out,float));u=np.asarray(up,float);u=unit(u-o*(u@o));s=np.cross(u,o);n=ribs*4+1;A=np.linspace(-spread,spread,n);G=[]
    for t in np.linspace(0,1,5):
        row=[]
        for i,a in enumerate(A):
            q=abs(math.sin(math.pi*ribs*i/(n-1)));rr=r*mixed(hollow,1.,t)*(1-.055*t*(1-q))*(1-.10*(a/spread)**2*t);row.append(at+(s*math.sin(a)+u*math.cos(a))*rr+o*(dish*r*t*t+deep*r*.55*q**.8*t))
        G.append(row)
    v,g=T.grid(np.array(G));p=part(v,T.facing(v,g,at-o*3),m,w);p['f']=[k[::-1] for k in p['f']];q=[dict(solid(p,thick,rim=edge),smooth=50)]
    rim=np.array(G[-1]);return q+[strap(rim,np.repeat([o],n,0),wide,.012,edge,w)]+[T.turned([(0,-.01),(r*hollow*1.15,-.01),(r*hollow*1.15,.018),(r*hollow*.8,.034),(0,.038)],at+u*r*hollow*.35,o,edge,w,14)]
def tidewarden():
    """The sluice-keepers' harness: sea-green bronze fluted like a scallop, silver at the edges, rose glass, one black pearl."""
    K,G,R_,N,W_='SetVerdigris','SetSeaSilver','SetRose','SetPearl','SetKelp';d=SA.ironplate(f);to={PLATE:K,EDGE:G,CHAIN:'SetIron',DARK:'SetLeather',IRON:G};out={}
    flute=lambda q:abs(math.sin(q))**.75
    # ---- the helm: one shell, its flutes running back from the brow over the crown; open at the eyes, a fin at each ear
    def keep(x,y,z):line=np.where(y<.05,2.505,2.58-.04*ease((y-.05)/.3));return np.minimum(opened(.365,3.085,2.5,.120,x,y,z),z-line)
    cap,_=SA.skull(f,.058,K,keep,n=104,rows=52);v=cap['v'];c0=np.array([0,-.43,3.06]);x=v-c0;ph=np.arctan2(x[:,0],np.maximum(x[:,2]+.42*np.maximum(0,x[:,1]),-.6)+.0001);nn=unit((v-f.C)/f.R**2);k=ease((np.linalg.norm(x,axis=1)-.17)/.30)*ease((v[:,2]-2.86)/.20);v=v+nn*(k*.036*(.5-.5*np.cos(ph*13)))[:,None];cap['v']=v;q=[dict(solid(cap,.032,rim=G),smooth=60)]+trim(cap,.042,.018,G,.034)
    b=f.head((0,-1,.66),.080);q+=fan(b,(0,-1,.20),(0,.10,1),.265,1.02,7,K,G,'Head',dish=.03,deep=.09);q+=gem(b+np.array([0,-.050,.035]),(0,-1,.25),.040,R_,G,'Head',1.15,.75)
    for s in(1,-1):e=f.head((s,.12,-.02),.100);q+=fan(e,(s,-.18,0),(0,.75,.62),.250,.62,5,K,G,'Head',dish=.18,deep=.07)
    out['Head']=q
    # ---- the breast: a shell of bronze over mail, the flutes rising from the belt; a pearl where they meet
    c=dye(mail(low=1.46,skirt=True),{CHAIN:'SetIron',IRON:G});A=np.linspace(2,178,69);keel=lambda z,a:.034*max(0,1-front_(a)/70)*(.3+.7*bump(z,1.92,.26))
    def ribs_(z,a,z0,k,mid):t=math.atan2(math.radians(a-mid)*.52,z-z0);return .026*flute(t*k+math.pi/2)*ease((z-z0-.10)/.16)
    c+=sheet_(A,lambda a:1.650+.060*min(1,front_(a)/85),lambda a:2.270+.085*ease(front_(a)/42)-.30*ease((front_(a)-46)/44),lambda z,a:.070+keel(z,a)+ribs_(z,a,1.50,9.5,90),K,G,rows=14,wide=.040)
    c+=sheet_(np.linspace(196,344,47),lambda a:1.70+.03*back_(a)/80,lambda a:2.350-.02*ease(1-back_(a)/40)-.30*ease((back_(a)-46)/36),lambda z,a:.066+ribs_(z,a,1.52,8.5,270)*.8,K,G,rows=11,wide=.038)
    o=f.on(1.755,90,.112);c+=disc(o,(0,-1,.02),.098,.026,G,'Chest',rim=None,thick=.03,n=28,boss=.0);P=[(.060*math.cos(t),.060*math.sin(t)) for t in np.linspace(-1.2,math.pi/2,9)];c.append(dict(T.turned([(max(.0005,a_),b_+.028) for a_,b_ in P],o,(0,-1,.02),N,'Chest',22),smooth=80))
    for i in range(10):t=i*math.pi/5;c.append(stud(o+np.array([math.cos(t)*.080,-.024,math.sin(t)*.080]),(0,-1,.02),.0085,.008,G,'Chest',8))
    for s in(1,-1):
        bb=['Chest','Neck','LeftShoulder','RightShoulder','LeftShoulderHelp','RightShoulderHelp'];x_=s*.292;hit=lambda o_,d_:B.cast(np.array(o_,float),np.array(d_,float),bb);P=[hit((x_,-1.,z),(0,1,0)) for z in(2.185,2.255)]+[hit((x_,y,3.),(0,0,-1)) for y in(-.100,-.030,.045,.120)]+[hit((x_,1.,z),(0,-1,0)) for z in(2.290,2.215)];P=[h_[0] for h_ in P if h_ is not None]
        P=curve(P,14);k,n_,dd,_=B.near(P,['Chest','Neck','LeftShoulder','RightShoulder']);P=P+n_*(.056+.046*ease((np.abs(np.linspace(-1,1,len(P)))-.35)/.35)-dd)[:,None];n_=unit(n_*np.array([.25,1,1]));c.append(strap(P,n_,.074,.024,'SetLeather','Chest'));c+=gem(P[2]+n_[2]*.022,n_[2],.034,R_,G,'Chest',1.2,.8)
    c.append(SA.belt(f,1.555,.070,.115,'SetLeather',.036,w='Hips'));c+=fan(f.on(1.500,90,.104),(0,-1,0),(0,0,1),.150,1.05,7,K,G,'Hips',dish=.02,deep=.09)
    for a in(32,54,126,148,210,240,300,330):c.append(rivet(1.555,a,.094,G,'Hips',.018))
    c+=SA.drape(f,1.545,1.02,W_,.046,.120,rim=None,lap=9,rows=10,n=34,thick=.020,hem=lambda t:zig(t,6,.11)+.040*math.sin(t*17)-.05,belt=1.49)
    c+=both(SA.tasset(f,1.500,1.17,16,84,.074,.170,K,G,point=.05,lift=.06,thick=.028,rows=9,edge=.044,trimh=.017,bulge=.014,belt=1.46),B)
    c+=guards([(-.236,.030,75,lambda u,t:.074+.012*ease((u+.05)/.1),.04,.05),(-.030,.115,75,lambda u,t:.060+.036*ease(u/.12),.05,.02),(.075,.225,73,lambda u,t:.048+.044*ease((u-.07)/.15),.05,0.)],K,G)
    out['Chest']=c
    # ---- gauntlets: the plate set's, rose glass in the cuffs
    a_=dye(d['Arms'],to);w_=f.wrist;ex=[]
    ex+=gem(f.arm.at(w_-.135,0,.112),f.arm.at(w_-.135,0,1)-f.arm.at(w_-.135,0,0),.036,R_,G,'LeftLowerArm',1.3,.8);out['Arms']=a_+both(ex,B)
    # ---- the boots: sabatons under a fluted greave, a small shell at the knee
    ft=dye(d['Feet'],to);k,an=f.knee,f.ankle;s_=lambda u:(u-k-.16)/(an-.02-k-.16);p=sleeve(f.leg,np.linspace(k+.16,an-.02,12),lambda u,a:.058+.02*bump(s_(u),.25,.28)+.026*ease((s_(u)-.76)/.24)+.014*flute(math.radians(a)*6)*bump(s_(u),.45,.45),K,60,w='LeftLowerLeg',round_=.25);g_=[dict(solid(p,.028,rim=G),smooth=60)]+trim(p,.040,.017,G,.03)
    u=k+.215;o=f.leg.at(u,90,.105);y=unit(f.leg.at(u,90,1)-f.leg.at(u,90,0));g_+=fan(o,y,(0,0,1),.155,.95,5,K,G,'LeftLowerLeg',dish=.02,deep=.09);out['Feet']=ft+both(g_,B);return out
SPECIAL=dict(Sovereign=sovereign,Hollowdeep=hollowdeep,HollowHunter=hunter,Tidewarden=tidewarden)
CLASS=dict(Hauberk=hauberk,Robe=robe,Vestment=vestment,ThiefLeathers=thief)
# ================================================================ the file for the game
# Colours for looking at the file in Blender only: in the game each name is the material of that name (SpecialArmourBuild.cs).
COLOURS=dict(GearSteel='8b8f9a',GearBrass='c9953f',GearHide='3a2618',GearCloth='27406f',GearAzure='3f8fe6',GearLinen='d9d3c2',ThiefShade='26282e',SetBlackSteel='2b2d33',SetBrass='b98a3a',SetAzure='3f8fe6',SetIron='5d5f63',SetLeather='3b2a1e',SetCrystal='62b6ff',SetHide='4a3a2a',SetBone='d8ccb0',SetHound='26211c',SetVerdigris='3d7566',SetSeaSilver='a7b0ab',SetRose='d4486a',SetPearl='14151f',SetKelp='1f302b')
COLOURS.update({k:v[0] for k,v in SA.COLOURS.items()})
def everything():
    """Every piece by the name of its item: {'Hauberk': parts, 'SovereignHead': parts, ...}."""
    out={k:make() for k,make in CLASS.items()}
    for k,make in SPECIAL.items():
        for part_,p in make().items():out[k+dict(Arms='Hands').get(part_,part_)]=p
    return out
def laid(parts):
    """A pair of gloves laid down side by side, palms down and fingers ahead, for the ground: the same parts, no longer on the arms."""
    u=f.ud;p=np.array([u[2],0,-u[0]]);R=np.array([[0,-1,0],[0,0,-1],[1,0,0.]]).T@np.stack([u,p,np.cross(u,p)]);side=[np.sign(q['v'][:,:1]) for q in parts];v=[(q['v']*np.hstack([s,s*0+1,s*0+1]))@R.T for q,s in zip(parts,side)]
    a=np.vstack(v);lo,hi=a.min(0),a.max(0);mid=np.array([lo[0]-.03,(lo[1]+hi[1])/2,lo[2]]);return [dict(q,v=(x-mid)*np.hstack([s,s*0+1,s*0+1]),w='Hips') for q,x,s in zip(parts,v,side)]
def build(out):
    """Each piece as one mesh in the body mesh's own space, skinned to the body's bones, as starter_armour.py writes its own; and the
    gloves once more as plain meshes, laid down (<name>_Ground)."""
    import json,bpy,cosmetics as CO
    from wear_body import MESH,RIG
    CO.COLOURS.clear();CO.COLOURS.update(COLOURS);sc=bpy.context.scene;MW=MESH.matrix_world.copy();MWI=MW.inverted();made=[];about={}
    for name,parts in everything().items():
        if name.endswith('Hands'):me,_,_,_=CO.mesh_of(name+'_Ground',laid(parts));o=bpy.data.objects.new(name+'_Ground',me);sc.collection.objects.link(o);made.append(o)
        me,w,order,n=CO.mesh_of(name,parts,MWI);w=T.few(w);o=bpy.data.objects.new(name,me);sc.collection.objects.link(o)
        for g in B.names:o.vertex_groups.new(name=g)
        for i,j in zip(*np.nonzero(w)):o.vertex_groups[B.names[j]].add([int(i)],float(w[i,j]),'REPLACE')
        o.parent=RIG;o.matrix_parent_inverse=RIG.matrix_world.inverted();o.matrix_world=MW;o.modifiers.new('Armature','ARMATURE').object=RIG;made.append(o);about[name]=dict(tris=n,materials=order);print('SPECIAL',name,json.dumps(about[name]),flush=True)
    os.makedirs(out,exist_ok=True);bpy.ops.object.select_all(action='DESELECT')
    for o in [RIG]+made:o.select_set(True)
    bpy.context.view_layer.objects.active=RIG;bpy.ops.export_scene.fbx(filepath=os.path.join(out,'SpecialArmour.fbx'),use_selection=True,object_types={'MESH','ARMATURE'},use_armature_deform_only=True,add_leaf_bones=False,bake_anim=False,axis_forward='-Z',axis_up='Y')
    json.dump(about,open(os.path.join(HERE,'SpecialArmour.json'),'w'),indent=1);print('SPECIAL done',len(about),'pieces,',sum(a['tris'] for a in about.values()),'triangles')
if __name__=='__main__':build(os.path.abspath(os.path.join(HERE,'../../Assets/Resources/Loadout')))
