"""Hair and beards."""
from wear_body import *
from tailor import part,both,solid,trim,strap,cord,stud,disc,turned,block,lock,curve,mixed,ease,bump,unit,grid,shell
C=np.array([0,-.033,2.939]);R=np.array([.4575,.439,.521])
def head(d,h=0.):
    d=unit(np.asarray(d,float));k=1/np.linalg.norm(d/R,axis=-1,keepdims=True) if d.ndim>1 else 1/np.linalg.norm(d/R);return C+d*(k+h)
def out(p):return unit((np.asarray(p,float)-C)/R**2)
def D(a,z):
    """Direction on the head: a degrees round from straight ahead (positive to the character's left), z the height of the unit vector."""
    a=math.radians(a);r=math.sqrt(max(0,1-z*z));return np.array([r*math.sin(a),-r*math.cos(a),z])
wrap=lambda a:(a+180)%360-180
def line(front=.745,temple=.66,ear=-.12,nape=-.50,ear_at=90,wide=26,flat=22):
    """The hairline: height of the unit vector for each way round the head."""
    def f(a):
        a=abs(wrap(a))
        if a<ear_at-wide:return mixed(front,temple,ease((a-flat)/max(ear_at-wide-flat,1)))
        if a<ear_at+4:return mixed(temple,ear,ease((a-ear_at+wide)/(wide+4)))
        return mixed(ear,nape,ease((a-ear_at-4)/45))
    return f
def tooth(x,k=1.):
    """0 at the seams between strands, 1 in the middle of each: rounded strands, sharp seams."""
    return abs(math.sin(math.pi*x))**(.55*k)
def cap(hair,h=.045,n=84,rows=13,m='Hair',crown=(150,.985),strand=None,deep=.016,swirl=0.,jag=0.,edge=1.,grow=None):
    """Hair as one closed shape: rows from the crown to the hairline, rolling under at the edge. h: thickness, a number or h(angle,
    0..1). strand: how many strands round the head (seams run from the crown); jag: how far each strand's tip hangs past the line."""
    top=unit(D(*crown));A=np.arange(n)*360/n-180;P=[]
    def s(a,t):return tooth((a+swirl*(1-t)**1.5)/360*strand) if strand else 1.
    tip=lambda a:hair(a)-(jag*s(a,1) if jag else 0)
    H=lambda a,t:(h(a,t) if callable(h) else h)-(deep*(1-s(a,t))*ease(t*2.2) if strand else 0)
    for j in range(rows+1):
        t=j/rows;row=[]
        for a in A:
            e=unit(D(a,np.clip(tip(a),-.985,.985)));th=math.acos(np.clip(top@e,-1,1));q=unit(top*math.sin((1-t)*th)+e*math.sin(t*th)) if th>1e-6 else top;row.append(head(q,H(a,t)))
        P.append(row)
    a1,a2=[],[]
    for i,a in enumerate(A):
        e=unit(D(a,np.clip(tip(a),-.985,.985)));dn=unit(np.array(P[-1][i])-np.array(P[-2][i]));hh=H(a,1);a1.append(head(e,hh*.5)+dn*min(.02,hh*.4)*edge);a2.append(head(e,-.014)+dn*.002)
    P=np.array(P[1:]+[a1,a2]);v,f=grid(P,True);k=len(v);v=np.vstack([v,head(top,(h(0,0) if callable(h) else h))]);f+=[(k,(i+1)%n,i) for i in range(n)];return part(v,T.facing(v,f,C),m,'Head',smooth=60)
def ball(at,r,m='Hair',w='Head',n=12,k=7,squash=(1,1,1),turn=None,strand=0,deep=.1):
    P=[];r_=np.asarray(squash,float)*r
    for j in range(1,k):
        t=math.pi*j/k;P.append([np.array([math.sin(t)*math.cos(a),math.sin(t)*math.sin(a),math.cos(t)])*(1-(deep*(1-tooth(a/(2*math.pi)*strand)) if strand else 0)) for a in np.arange(n)*2*math.pi/n])
    v,f=grid(np.array(P),True);v=np.vstack([v,[0,0,1],[0,0,-1]])*r_;v=v@(np.eye(3) if turn is None else np.asarray(turn)).T+np.asarray(at,float);q=len(v);f+=[((i+1)%n,i,q-2) for i in range(n)]+[((k-2)*n+i,(k-2)*n+(i+1)%n,q-1) for i in range(n)];return part(v,T._signed(v,f),m,w,smooth=60)
def look(d,up=(0,0,1)):
    """Turn that takes z to d."""
    d=unit(np.asarray(d,float));x=np.cross(up,d);x=unit(x if np.linalg.norm(x)>1e-3 else np.array([1,0,0.]));return np.stack([x,np.cross(d,x),d],1)
def ring(at,axis,r,th,m,w,n=16):
    x=look(axis);P=[np.asarray(at,float)+x@np.array([r*math.cos(a),r*math.sin(a),0]) for a in np.arange(n)*2*math.pi/n];return cord(P,th,m,w,8,True,up=axis)
def fall(points,wide,thick,n=9,m='Hair',w='Head',tip=.10,root=.8,peak=.35,up=None,soft=None):
    """A lock along a smooth line, its flat side to the head."""
    P=curve(points,n);U=out(P) if up is None else np.broadcast_to(np.asarray(up,float),P.shape);p=lock(P,wide,thick,m,w,U,8,tip,root,peak);p['smooth']=60
    if soft:p['w']=soft(p['v'])
    return p
HAIR=B.names.index('Head');CH=B.names.index('Chest');NK=B.names.index('Neck')
def hang(v,top=2.62,low=2.30):
    """Long hair goes with the head above the neck and with the back below it."""
    t=ease((top-v[:,2])/(top-low));w=np.zeros((len(v),len(B.names)));w[:,HAIR]=1-t;w[:,CH]=t;return w
# ---------------------------------------------------------------- the styles
def crop():return [cap(line(nape=-.42),.036,strand=15,deep=.017,swirl=48,jag=.035)]
def topknot():
    c=cap(line(nape=-.40,temple=.68),.030,strand=22,deep=.010,crown=(180,.955));k=head(D(180,.955),.030);u=out(k);u=unit(u+np.array([0,.10,.25]))
    return [c,turned([(.060,-.03),(.085,-.015),(.090,.015),(.070,.035)],k,u,'Trim','Head',16),ball(k+u*.125,.135,n=20,k=9,squash=(1,1,.84),turn=look(u),strand=5,deep=.14),fall([k+u*.17+np.array([0,.06,0]),k+u*.27+np.array([.02,.13,0]),k+u*.29+np.array([.05,.22,-.03])],.085,.05,7,up=u,tip=.05),fall([k+u*.17+np.array([-.03,.05,0]),k+u*.25+np.array([-.07,.12,0]),k+u*.235+np.array([-.12,.18,-.05])],.075,.045,7,up=u,tip=.05)]
def long_():
    """The cap and what falls from it are one sheet: behind the ears the rows run on past the head and down the back."""
    L=line(nape=-.50,ear=-.34,ear_at=80,wide=20,temple=.64);n=76;A=np.arange(n)*360/n-180;top=unit(D(180,.985));sd=lambda a:tooth((a+180)/360*19);P=[]
    back=lambda a:ease((abs(wrap(a))-70)/16)                               # 0 in front of the ears, 1 behind
    for j in range(20):
        t=j/19;row=[]
        for a in A:
            b=back(a);k=min(1,t/mixed(1,.52,b));e=unit(D(a,mixed(L(a),-.30,b)));th=math.acos(np.clip(top@e,-1,1));q=unit(top*math.sin((1-k)*th)+e*math.sin(k*th));g=.015*(1-sd(a))*ease(t*3);p=head(q,.040+.020*b*ease(k*1.4-.4)-g)
            if b>0 and t>.52:
                u=(t-.52)/.48;x=math.radians(wrap(a));aim=np.array([math.sin(x)*.455,-math.cos(x)*.415+.055,0]);z1=2.245+.075*ease((130-abs(wrap(a)))/55)-.045*sd(a);z=mixed(p[2],z1,u);r=ease(u*1.25);w=1+.05*math.sin(u*math.pi);o=unit(np.array([math.sin(x),-math.cos(x),0]))
                p=np.array([mixed(p[0],aim[0]*w,r),mixed(p[1],aim[1]*w,r),0])-o*g*1.6*u;p[2]=z
                if b<1:p=mixed(head(e,.04),p,b)
            row.append(p)
        P.append(row)
    v,f=grid(np.array(P[1:]),True);f=T.facing(v,f,np.array([0,.1,2.75]));e=(0,1);up_=f[0].index(0)<f[0].index(1) if 0 in f[0] and 1 in f[0] else True;k=len(v);v=np.vstack([v,head(top,.040)]);fan=[(k,i,(i+1)%n) for i in range(n)];m=np.cross(v[0]-v[k],v[1]-v[k])@(v[k]-C);fan=fan if m>0 else [t[::-1] for t in fan]
    q=solid(part(v,list(f)+fan,'Hair','Head'),.040,bevel=.45);q['w']=hang(q['v']);q['smooth']=60;return [q]
def braid():
    p=[cap(line(nape=-.50,temple=.68),.034,strand=22,deep=.012,crown=(0,.80),jag=.0)];path=curve([(0,.405,2.80),(0,.488,2.68),(0,.505,2.50),(0,.512,2.33),(0,.535,2.14),(0,.548,1.98)],60);T_,U,S=T.frames(path,(0,1,.2));n=9
    for k in range(n):
        i=int((k+.35)/n*59);c=path[i];w=mixed(.110,.074,k/(n-1));tw=T_[i]
        for s in (1,-1):
            q=c+S[i]*s*w*.42+tw*(.012*s);p.append(ball(q,w,n=10,k=6,squash=(.62,.60,1.02),turn=look(unit(tw+S[i]*s*-.62),U[i])));p[-1]['w']=hang(p[-1]['v'],2.60,2.35)
    e=path[-1];t=T_[-1];r=ring(e+t*.02,t,.050,.020,'Trim','Chest');p.append(r);p.append(fall([e+t*.01,e+t*.10,e+t*.20],.115,.085,8,up=(0,1,0),tip=.08,root=.55,peak=.4));p[-1]['w']='Chest';return p
def spikes():
    p=[cap(line(nape=-.42),.036,strand=16,deep=.012,crown=(180,.99),jag=.03)]
    for a,z,l,r,lean in ((0,.90,.34,.115,.10),(33,.84,.31,.110,.06),(-33,.84,.31,.110,.06),(72,.72,.30,.110,.08),(-72,.72,.30,.110,.08),(112,.74,.33,.118,.12),(-112,.74,.33,.118,.12),(150,.86,.36,.120,.12),(-150,.86,.36,.120,.12),(180,.60,.35,.120,.10),(92,.26,.25,.100,.10),(-92,.26,.25,.100,.10),(128,.22,.30,.112,.08),(-128,.22,.30,.112,.08),(160,.12,.29,.110,.04),(-160,.12,.29,.110,.04)):
        q=head(D(a,z),-.02);u=out(q);b=np.array([0,1.,.25]);b=unit(b-u*(b@u));k=np.linspace(0,1,7);path=np.array([q+u*l*x+b*lean*x*x for x in k]);p.append(dict(cord(path,r*(1-k)**.8+.006,'Hair','Head',9,flat=.8,up=u if abs(u[2])<.9 else (0,1,0)),smooth=60))
    return p
def bob():
    L=lambda a:mixed(.745,-.66,ease((abs(wrap(a))-50)/17)) if abs(wrap(a))<67 else mixed(-.66,-.72,ease((abs(wrap(a))-67)/60))
    return [cap(L,lambda a,t:.040+.058*bump(t,.72,.28)*ease((abs(wrap(a))-46)/30)-.018*ease((t-.86)/.14)*ease((abs(wrap(a))-60)/20),n=96,rows=17,strand=20,deep=.015,crown=(180,.99),jag=.012)]
def curls():
    p=[cap(line(nape=-.42),.030)];rng=np.random.default_rng(4);n=0
    for z,k,r in ((.99,1,.120),(.90,7,.118),(.70,11,.112),(.44,13,.108),(.16,13,.106),(-.12,12,.100),(-.36,10,.092)):
        for i in range(k):
            a=wrap(360*(i+.5*(n%2))/k+rng.uniform(-4,4)+180);L=line(nape=-.42)(a)
            if z<L+.06:
                if z<L-.10:continue
                zz=L+.07
            else:zz=z
            q=head(D(a,min(zz,.99)),.030);p.append(ball(q,r*rng.uniform(.92,1.08),n=8,k=6,squash=(1,1,.86),turn=look(out(q))))
        n+=1
    return p
def crest():
    p=[cap(line(nape=-.40,temple=.68),.012,rows=9,n=64)];Z=np.linspace(-6,196,10)
    for i,b in enumerate(np.linspace(54,198,10)):
        # b: degrees over the top from straight ahead (90 is the crown)
        r=math.radians(b);d=np.array([0,-math.cos(r),math.sin(r)]);q=head(d,.0);u=out(q);bk=unit(np.cross((1,0,0),u));bk=bk if bk[1]>0 or b>120 else -bk;bk=np.array([0,-u[2],u[1]])*-1;l=.30*(.62+.38*math.sin(math.pi*np.clip((b-20)/170,0,1)));p.append(fall([q-bk*.02,q+u*l*.55+bk*.05,q+u*l+bk*.17],.215,.105,7,up=(1,0,0),tip=.10,root=.95,peak=.2))
        p[-1]['v'][:,0]*=1.0
    return p
def swept():
    return [cap(line(nape=-.44,front=.76),lambda a,t:.036+.105*math.exp(-(wrap(a)/46)**2)*bump(t,.80,.36)+.02*ease((t-.3)/.4)*ease((abs(wrap(a))-60)/60),strand=20,deep=.018,crown=(180,.86),rows=16)]
HAIRS=dict(Hair_Crop=crop,Hair_Topknot=topknot,Hair_Long=long_,Hair_Braid=braid,Hair_Spikes=spikes,Hair_Bob=bob,Hair_Curls=curls,Hair_Crest=crest,Hair_Swept=swept)
