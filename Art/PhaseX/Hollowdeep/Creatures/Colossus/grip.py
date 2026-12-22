# How he holds the hammer. The key poses hang it under a raised fist like an ice pick; here the arm is solved again so that he
# holds it as anyone holds a hammer, thumb toward the head and the shaft running on from the forearm. The head keeps the path the
# blows were measured on: the shaft is only rolled round the axis of the drum, and the fist slides along it. Where the hammer
# merely rests, REST puts the drum down somewhere the arm can hold it from.
#   blender -b ColossusForged.blend --python grip.py -- solve [clip,clip]      writes grip.npz ; build.py applies it after fix.py
import os,sys
import numpy as np
HERE=os.path.dirname(os.path.abspath(__file__));KEEP=os.path.join(HERE,'grip.npz')
if HERE not in sys.path:sys.path.insert(0,HERE)
U,F,H='ShoulderR','ForeR','HandR'
u=lambda v:v/np.maximum(1e-9,np.linalg.norm(v,axis=-1,keepdims=True))
def rodr(a,t):
    a=u(np.asarray(a,float));K=np.array([[0,-a[2],a[1]],[a[2],0,-a[0]],[-a[1],a[0],0]]);return np.eye(3)+np.sin(t)*K+(1-np.cos(t))*K@K
# Rest places of the drum, rig space: centre, axis from the nozzle to the cap.
REST=dict(cold=((-4.5,-3.5,1.12),(.98,-.12,0)),hot=((-4.3,-3.5,5.3),(0,-1,0)))
# How much of the rest place holds at each frame of a clip; clips not named keep their own path all through.
def S(*k):return k
from fix import LIVE
W={}
# Where a rest needs something of its own: shift of the drum, turn about the vertical, and when.
SOFT=('ColossusVault','Vent','ColossusFaultline')     # where a steep shaft for a moment is better than a wrung arm
EXTRA=dict(Walk=((-.7,0,0),0,((0,1),(9,0),(43,0),(50,1),(72,1))),ColossusSweep=((-.55,0,0),0,((0,0),(10,1),(20,0)),(0,-1.3,0),((61,0),(71,1),(80,0))),ColossusAdvance=((-1.5,0,0),20,((0,0),(16,1),(66,1),(90,0))),Breach=((0,0,0),-40,((0,0),(6,0),(24,1),(146,1),(162,0))))
BINS=[[0,1,2],[3,4,5],[6],[7,8,9],[10,11,12]]
for n in 'Idle Walk ColossusRake ColossusRakeJam ColossusStompL ColossusStompR TurnRight TurnLeft Recoil Flinch HeavyHit Dormant Stir Listen Rise'.split():W[n]=('cold',S((0,1)))
for n in 'BreachIdle BreachWalk Knock BreachTurnRight BreachTurnLeft BreachRecoil BreachFlinch BreachHeavyHit'.split():W[n]=('hot',S((0,1)))
W.update(ColossusHammer=('cold',S((0,1),(13,0),(68,0),(88,1))),ColossusSweep=('cold',S((0,1),(3,1),(15,0),(62,0),(80,1))),ColossusFaultline=('cold',S((0,1),(3,1),(16,0),(72,0),(94,1))),
 ColossusAdvance=('cold',S((0,1))),Breach=('cold+hot',S((0,1),(6,1),(26,0),(212,0),(238,1))),Recover=('cold',S((0,0),(12,0),(28,1))),BreachRecover=('hot',S((0,0),(10,0),(28,1))),Death=('cold',S((0,1),(2,1),(18,0))),
 ColossusCharge=('hot',S((0,1),(2,1),(16,0))),ColossusPiston=('hot',S((0,1),(4,1),(20,0),(70,0),(89,1))),ColossusCrosscutStep=('hot',S((0,1),(2,1),(14,0))),ColossusVault=('hot',S((0,1),(4,1),(20,0),(100,0),(120,1))),
 ColossusBackdraft=('hot',S((0,1),(6,0))),Vent=('hot',S((0,1),(2,1),(13,0),(47,0),(59,1))),Jam=('hot',S((0,0),(42,0),(62,1))))
def weight(keys,f):
    a=np.interp(f,[k[0] for k in keys],[k[1] for k in keys]);return a*a*(3-2*a)
def apply(clips,make):
    from mathutils import Quaternion,Vector
    if not os.path.exists(KEEP):return
    z=np.load(KEEP)
    for name,(poses,_) in clips.items():
        if name not in z:continue
        for p,r in zip(poses,z[name]):
            for b,v in zip((U,F,H,'Hammer'),r):p[b]=(Quaternion(v[:4]),Vector(v[4:]))
    # On his knees he used to hang on the shaft with both hands; now the claw lies on the drum instead.
    if 'Breach' in z:
        import rigmath as R
        from mathutils import Matrix
        rig=make.rig
        for f,p in enumerate(clips['Breach'][0]):
            k=weight(((14,0),(25,1),(98,1),(112,0)),f)
            if k<=0:continue
            w=rig.world(p);D=(w['HammerTip'].translation+w['HammerJet'].translation)/2;q=dict(p)
            turn=Vector((0,0,-1)).rotation_difference(Vector((-.45,-.45,-.75)))
            m=(turn@rig.rest['HandL'].to_quaternion()).to_matrix().to_4x4();m.translation=D+Vector((.75,.55,2.75))
            rig.reach(q,'ShoulderL','ForeL','HandL',m);mixed=R.mix({b:p[b] for b in('ShoulderL','ForeL','HandL') if b in p},{b:q[b] for b in('ShoulderL','ForeL','HandL')},k)
            p.update(mixed)
class Solver:
    def __init__(s,make,body,arm):
        s.make=make;s.rig=make.rig;s.rest={b.name:np.array(b.matrix_local) for b in arm.data.bones};r=s.rest
        s.inv={k:np.linalg.inv(v) for k,v in r.items()};s.parent={b.name:(b.parent.name if b.parent else None) for b in arm.data.bones}
        s.l1=np.linalg.norm(r[F][:3,3]-r[U][:3,3]);s.l2=np.linalg.norm(r[H][:3,3]-r[F][:3,3])
        D=(r['HammerTip']+r['HammerJet'])[:3,3]/2;G=r['Hammer'][:3,3];hi=s.inv[H]
        s.sh=hi[:3,:3]@u(D-G);s.q=(hi@np.r_[G,1])[:3];s.fe=hi[:3,:3]@u(r[H][:3,3]-r[F][:3,3])   # shaft, fist, forearm as the hand sees them
        s.p0=u(s.fe-s.sh*(s.fe@s.sh));s.n0=np.cross(s.sh,s.p0);s.D0=D;s.G0=G
        names=[g.name for g in body.vertex_groups];lead=np.array(names)[[max(v.groups,key=lambda g:g.weight).group for v in body.data.vertices]];co=np.array([v.co for v in body.data.vertices]);rng=np.random.default_rng(2)
        s.solid=[]
        for b,k in dict(Chest=60,PlateC=40,Waist=30,Pelvis=40,Head=30,GateL=15,GateR=15,ThighL=20,ThighR=25,ShinL=15,ShinR=20,CollarL=20,CollarR=20,FootL=40,FootR=50,PlateL=15,ForeL=15,HandL=10).items():
            i=np.nonzero(lead==b)[0]
            if len(i):s.solid.append((b,co[rng.choice(i,min(max(6,k//2),len(i)),replace=False)]))
        a=np.radians(np.arange(0,360,9));d=np.arange(1.75,4.01,.32);w=np.radians(np.arange(-150,151,25));s.grid=[x.ravel() for x in np.meshgrid(a,d,w,indexing='ij')];s.shape=(len(a),len(d),len(w))
    def world(s,p):return {k:np.array(m) for k,m in s.rig.world(p).items()}
    def scene(s,w):
        def G(b):
            while b not in w:b=s.parent[b]
            return w[b]@s.inv[b]
        s.boots=[(np.linalg.inv(G('Foot'+L)),2.08*(1 if L=='L' else -1)) for L in 'LR']
        return np.concatenate([v@(m:=G(b))[:3,:3].T+m[:3,3] for b,v in s.solid]).astype('f')
    def place(s,w,name,f,anchor):
        T,J=w['HammerTip'][:3,3],w['HammerJet'][:3,3];D=(T+J)/2;a=u(T-J);k=0
        if name in W:
            kind,keys=W[name];k=weight(keys,f)
            if '+' in kind:kind=kind.split('+')[0 if f<100 else 1]
            if k>0:
                D0,a0=anchor[kind];D1,a1=(np.array(x,float) for x in REST[kind]);a1=u(a1)
                # The move from his old rest to the new one, as a shift of the drum and a turn of its axis.
                ax=np.cross(a0,a1);t=np.arctan2(np.linalg.norm(ax),a0@a1);R=rodr(ax,t*k) if t>1e-4 else np.eye(3)
                h=np.linalg.norm(T-J)/2
                # In the limp it is the cap that stands still on the floor, so it is the cap that is moved.
                D=T+(D1+a1*h-D0-a0*h)*k-(R@a)*h if name=='Walk' else D+(D1-D0)*k;a=R@a
                if kind=='hot' and name not in SOFT:D=D+4*k*(1-k)*np.array((-.5,-1.0,0))   # round the shoulder plate, not through it
        if name in EXTRA:
            v,yaw,keys=EXTRA[name][:3];k=weight(keys,f);D=D+np.array(v,float)*k;
            if len(EXTRA[name])>3:D=D+np.array(EXTRA[name][3],float)*weight(EXTRA[name][4],f)
            a=rodr((0,0,1),np.radians(yaw)*k)@a
        return D,a
    def frame(s,D,a):
        # Zero roll: the shaft straight up from the drum, or as near as its axis allows (a fixed second choice when it stands on end).
        z=np.array([0,0,1.]);y=np.array([0,1.,0]);k=np.clip((abs(a[2])-.55)/.3,0,1);r=u(u(z-a*a[2])*(1-k)+k*u(y-a*a[1])) if k<1 else u(y-a*a[1]);return r,np.cross(a,r)
    def arm(s,Sh,D,a,phi,d,wv,fr=None,hold=None,bend=None):
        # fist Q on the shaft; the hand turned round the shaft until it lies along the forearm; the elbow by its swivel
        r,t=fr if fr is not None else s.frame(D,a);o=r*np.cos(phi)[:,None]+t*np.sin(phi)[:,None];Q=D+o*d[:,None];sd=-o
        e=u(Q-Sh)
        for _ in range(6):
            p=u(e-sd*(e*sd).sum(1,keepdims=True)) if hold is None else hold[None];n=np.cross(sd,p);
            hw=Q-(sd*(s.q@s.sh)+p*(s.q@s.p0)+n*(s.q@s.n0));v=hw-Sh;L=np.linalg.norm(v,axis=1);over=np.maximum(0,L-(s.l1+s.l2)*.995)+np.maximum(0,.9-L);Lc=np.clip(L,.9,(s.l1+s.l2)*.995);vd=v/L[:,None]
            pole=np.array([-.45,.35,-.8]);b=u(pole-vd*(vd@pole)[:,None]);c=np.cross(vd,b);el=b*np.cos(wv)[:,None]+c*np.sin(wv)[:,None] if bend is None else u(bend[None]-vd*(vd@bend)[:,None])
            x=(s.l1**2-s.l2**2+Lc**2)/(2*Lc);y=np.sqrt(np.maximum(0,s.l1**2-x*x));E=Sh+vd*x[:,None]+el*y[:,None];h2=Sh+vd*Lc[:,None];e=u(h2-E)
        return dict(gap=h2-hw,Q=Q,s=sd,p=p,n=n,H=h2,E=E,e=e,el=el,over=over)
    def sunk(s,v,fat):
        # How deep points are in either boot: a solid dome, fattened by whatever the point stands for.
        out=0
        for m,cx in s.boots:
            q=v@m[:3,:3].T+m[:3,3];R_=np.interp(q[...,2],[0,.35,1.14,1.85,2.0+fat*.6,2.0+fat],[1.7+fat,1.7+fat,1.5+fat,1.05+fat,.6*fat,0]);out=np.maximum(out,np.maximum(0,R_-np.hypot(q[...,0]-cx,q[...,1]+.22)))
        return out
    def cost(s,Sh,A,d,wv,pts,hot):
        e,sd,el=A['e'],A['s'],A['el'];c=60*A['over']**2+8*(A['over']>1e-3)
        dev=np.degrees(np.arccos(np.clip((e*(sd*(s.fe@s.sh)+A['p']*(s.fe@s.p0))).sum(1),-1,1)));c=c+(np.maximum(0,dev-18)/14)**2
        nt=u(-el-e*(-el*e).sum(1,keepdims=True));t=u(sd-e*(sd*e).sum(1,keepdims=True));psi=np.degrees(np.arctan2((np.cross(nt,t)*e).sum(1),(nt*t).sum(1)))
        A['psi']=psi;A['dev']=dev
        c=c+(np.maximum(0,np.abs(psi)-60)/22)**2+1.0*(1-np.cos(wv))
        hang=np.maximum(0,-sd[:,2]+np.minimum(0,e[:,2])*1.0-.12);c=c+(10 if s.name in SOFT else 45)*hang**2;A['hang']=hang     # head hanging under a level fist
        c=c+.25*(d-2.9)**2+4*np.maximum(0,.32+sd[:,2])**2*(sd[:,2]<=0)
        def seg(a,b,r,k):
            ab=b-a;L=(ab*ab).sum(1);a=a.astype('f');ab=ab.astype('f');q=pts[None]-a[:,None];h=np.clip((q*ab[:,None]).sum(2)/L[:,None],0,1);m=np.linalg.norm(q-h[:,:,None]*ab[:,None],axis=2).min(1);return k*np.maximum(0,r-m)**2
        Q=A['Q'];mid=A['E']*.45+A['H']*.55
        c=c+(30*s.sunk(Q,.62)**2+22*s.sunk(A['H'],.55)**2+14*s.sunk(mid,.5)**2 if s.name in SOFT else 34*s.sunk(Q,.72)**2+26*s.sunk(A['H'],.6)**2+16*s.sunk(mid,.55)**2)

        for k in (.35,.7,1.):c=c+9*s.sunk(Q-sd*((4.35-d)*k)[:,None],.25)**2
        for i in range(0,len(c),1500):
            j=slice(i,i+1500);Q=A['Q'][j];x=sd[j];c[j]+=seg(Q-x*(4.35-d[j])[:,None]*.8,Q+x*.6,.34,40)+seg(Q+x*.6,Q+x*np.maximum(.7,d[j]-1.1)[:,None],.3,40)+seg(A['E'][j]*.5+A['H'][j]*.5,Q,.75,16)
            c[j]+=20*np.maximum(0,.7-A['Q'][j][:,2])**2+6*np.maximum(0,.3-(Q-x*(4.35-d[j])[:,None])[:,2])**2
        return c
def ang(a,b):return (a-b+np.pi)%(2*np.pi)-np.pi
def solve(make,body,arm,clips,only=None):
    from mathutils import Matrix
    s=Solver(make,body,arm);A0={}
    for k,n in(('cold','Idle'),('hot','BreachIdle')):
        w=s.world(clips[n][0][0]);T,J=w['HammerTip'][:3,3],w['HammerJet'][:3,3];A0[k]=((T+J)/2,u(T-J))
    order=['Idle','BreachIdle']+[n for n in clips if n not in('Idle','BreachIdle')];done=[];out={};pa,pd,pw=s.grid
    for name in order:
        if only and name not in only and name not in('Idle','BreachIdle'):continue
        s.name=name;poses,loop=clips[name];n=len(poses);WW=[s.world(p) for p in poses];rows=[];info=[];low={}
        PL=[s.place(w,name,f,A0) for f,w in enumerate(WW)]
        # Zero roll is carried along with the axis from frame to frame, so that nothing flips where the drum stands on end.
        lo,hi=LIVE.get(name,(999,-1));lim=(s.l1+s.l2)*.97+2.6
        if name in W and hi>0 and name!='Breach':
            mv=np.zeros((n,3))
            for f,(D,a) in enumerate(PL):
                v=D-WW[f][U][:3,3];L=np.linalg.norm(v)
                if L>lim:mv[f]=-v/L*(L-lim)
            k=np.exp(-np.linspace(-2,2,9)**2);k/=k.sum();mv=np.stack([np.convolve(np.pad(mv[:,i],4,'edge'),k,'valid') for i in range(3)],1)
            for f in range(n):
                m_=np.clip(max(lo-2-f,f-hi-2)/5,0,1);PL[f]=(PL[f][0]+mv[f]*m_,PL[f][1])
        q=s.frame(*PL[0])[0];FR=[]
        for f,(D,a) in enumerate(PL):
            if f:
                a0=PL[f-1][1];ax=np.cross(a0,a);t=np.arctan2(np.linalg.norm(ax),a0@a);q=rodr(ax,t)@q if t>1e-6 else q
            q=u(q-a*(q@a));FR.append((q,np.cross(a,q)))
        step=(3 if n>40 else 2 if n>14 else 1) if name not in LIVE else 2;fs=list(range(0,n,step));fs+= [n-1] if fs[-1]!=n-1 else []
        for f in fs:
            w=WW[f];D,a=PL[f];Sh=w[U][:3,3];pts=s.scene(w);A=s.arm(Sh,D,a,pa,pd,pw,FR[f]);c=s.cost(Sh,A,pd,pw,pts,False).reshape(s.shape);ws=pw.reshape(s.shape)[0,0];cb=[];wb=[]
            for g_ in BINS:k=c[:,:,g_].argmin(2);cb.append(np.take_along_axis(c[:,:,g_],k[:,:,None],2)[:,:,0].ravel());wb.append(ws[g_][k].ravel())
            cb=np.concatenate(cb).astype('f');rows.append((cb,np.concatenate(wb).astype('f')));info.append((D,a,Sh));low[f]=float(cb.min())
        ga=np.tile(pa.reshape(s.shape)[:,:,0].ravel(),len(BINS)).astype('f');gd=np.tile(pd.reshape(s.shape)[:,:,0].ravel(),len(BINS)).astype('f');pin={}
        for i in(0,len(fs)-1):
            D,a,Sh=info[i]
            for D2,a2,S2,st in done:
                if np.linalg.norm(D-D2)<.04 and a@a2>.9995 and np.linalg.norm(Sh-S2)<.04:
                    r_,t_=FR[fs[i]];pin[i]=(np.arctan2(st[0]@t_,st[0]@r_)%(2*np.pi),st[1],st[2]);break
        def pinned(i,c,w_=None):
            if i not in pin:return c
            st=pin[i];return c*0+400*(1-np.cos(ga-st[0]))+80*(gd-st[1])**2+100*(1-np.cos(rows[i][1]-st[2]))
        ring=loop and not pin
        if ring:
            N=len(fs)-1;base=fs;fs=[f+k*(n-1) for k in range(3) for f in base[:-1]]+[3*(n-1)];rows=rows[:-1]*3+[rows[-1]]
        C=pinned(0,rows[0][0]);back=[];w0=rows[0][1]
        da=ang(ga[:,None],ga[None]);dd=gd[:,None]-gd[None]
        for i in range(1,len(fs)):
            st=fs[i]-fs[i-1];cw=ang(rows[i][1][:,None],rows[i-1][1][None])**2/2;T=C[None]+(da/st/.16)**2*.5+(dd/st/.12)**2*.3+(cw/st/st)/.16**2;k=T.argmin(1);back.append(k);C=T[np.arange(len(k)),k]+pinned(i,rows[i][0])
        j=int(C.argmin());path=[j]
        for k in back[::-1]:j=int(k[j]);path.append(j)
        path=path[::-1]
        if ring:path=path[N:2*N+1];path[-1]=path[0];rows=rows[N:2*N+1];fs=base
        A=np.unwrap(ga[path]);dg=gd[path];wv=np.unwrap(np.array([rows[i][1][q] for i,q in enumerate(path)]))
        for i,v in pin.items():A[i]=A[i]+ang(v[0],A[i]);dg[i]=v[1];wv[i]=wv[i]+ang(v[2],wv[i])
        x=np.stack([np.interp(np.arange(n),fs,v) for v in(A,dg,wv)],1)
        # A little local descent, then smoothing with the ends held.
        for sweep in range(9):
            y=x.copy()
            for f in range(n):
                if ring and f in(0,n-1):continue
                if (f in(0,n-1)) and (0 if f==0 else len(fs)-1) in pin:continue
                w=WW[f];D,a=PL[f];h=x[max(0,f-1)]*.5+x[min(n-1,f+1)]*.5
                off=np.array([(i,j,k) for i in(-1,0,1) for j in(-1,0,1) for k in(-1,0,1)])*np.array([.09,.12,.3])/(1+sweep*.35);q=x[f]+off;q[:,1]=np.clip(q[:,1],1.7,4.05)
                AA=s.arm(w[U][:3,3],D,a,q[:,0],q[:,1],q[:,2],FR[f]);c=s.cost(w[U][:3,3],AA,q[:,1],q[:,2],s.scene(w)[::2],False)+30*((q-h)**2*np.array([1,.6,.35])).sum(1);y[f]=q[c.argmin()]
            x=y
            for _ in range(3):
                x[1:-1]=.25*x[:-2]+.5*x[1:-1]+.25*x[2:]
                if ring:
                    k=np.round((x[-1]-x[0])/(2*np.pi))*2*np.pi*np.array([1,0,1]);m=(x[-2]-k+x[1])/2*.5+(x[0]+x[-1]-k)/4;x[0]=m;x[-1]=m+k
        if loop:
            e=x[-1]-x[0];e=np.array([ang(e[0],0),e[1],ang(e[2],0)])
            if 0 not in pin and len(fs)-1 not in pin:
                for f in range(n):x[f]=x[f]-e*(f/(n-1)-.5)
        x=calm(x,np.array([.42,.3,.42]))
        # Where the forearm runs along the shaft, which way round it the hand sits is anyone's guess: there it keeps what it had,
        # turning evenly from the last clear answer to the next.
        raw=[];wt=[];ss=[];tr=[];q=None
        for f in range(n):
            w=WW[f];D,a=PL[f];v=x[f:f+1];AA=s.arm(w[U][:3,3],D,a,v[:,0],v[:,1],v[:,2],FR[f]);S_=AA['s'][0];e_=AA['e'][0]
            if q is None:q=AA['p'][0]
            else:
                ax=np.cross(ss[-1],S_);t=np.arctan2(np.linalg.norm(ax),ss[-1]@S_);q=rodr(ax,t)@q if t>1e-6 else q
            q=u(q-S_*(q@S_));ss.append(S_);tr.append(q);P_=AA['p'][0];raw.append(np.arctan2(np.cross(q,P_)@S_,q@P_));wt.append(np.linalg.norm(e_-S_*(e_@S_))**4)
        raw=np.array(raw);wt=np.array(wt)
        for f in range(1,n):raw[f]=raw[f-1]+ang(raw[f],raw[f-1])
        for _ in range(6):
            K=np.diag(wt+1e-4)
            for f in (0,n-1):K[f,f]+=1e4
            b=K@raw
            for f in range(n-1):K[f:f+2,f:f+2]+=.06*np.array([[1,-1],[-1,1]])
            for f in range(1,n-1):v=np.array([1,-2,1.]);K[f-1:f+2,f-1:f+2]+=.10*np.outer(v,v)
            th=np.linalg.solve(K,b);raw=th+ang(raw,th)
        th=calm(th,.45)[:,0]
        hold=[q*np.cos(t)+np.cross(S_,q)*np.sin(t) for q,t,S_ in zip(tr,th,ss)]
        # The elbow likewise: its swivel is counted from a fixed direction, which means nothing when the arm points along it.
        bend=[None]*n
        for again in range(4):
            tr=[];raw=[];q=None;vv=[]
            for f in range(n):
                D,a=PL[f];v=x[f:f+1];Sh=WW[f][U][:3,3];AA=s.arm(Sh,D,a,v[:,0],v[:,1],v[:,2],FR[f],hold[f],bend[f]);d_=u(AA['H'][0]-Sh);el=AA['el'][0]
                if q is None:q=el
                else:
                    ax=np.cross(vv[-1],d_);t=np.arctan2(np.linalg.norm(ax),vv[-1]@d_);q=rodr(ax,t)@q if t>1e-6 else q
                q=u(q-d_*(q@d_));vv.append(d_);tr.append(q);raw.append(np.arctan2(np.cross(q,el)@d_,q@el))
            raw=np.array(raw)
            for f in range(1,n):raw[f]=raw[f-1]+ang(raw[f],raw[f-1])
            sw=calm(raw,.42)[:,0]
            if again and np.abs(sw-raw).max()<.02:break
            bend=[q*np.cos(t)+np.cross(d_,q)*np.sin(t) for q,t,d_ in zip(tr,sw,vv)]
        spin=np.degrees(np.abs(np.diff(th))).max() if n>1 else 0
        res=np.zeros((n,4,7),'f');bad=[];prev=None
        for f in range(n):
            w=WW[f];D,a=PL[f];v=x[f:f+1];AA=s.arm(w[U][:3,3],D,a,v[:,0],v[:,1],v[:,2],FR[f],hold[f],bend[f]);c=s.cost(w[U][:3,3],AA,v[:,1],v[:,2],s.scene(w),False)[0];g=lambda k:AA[k][0]
            if f in(0,n-1) or f%5==0:done.append((D,a,w[U][:3,3],(-g('s'),v[0,1],v[0,2])))
            bad.append((float(c),f,float(AA['psi'][0]),float(AA['dev'][0]),float(AA['over'][0]),float(AA['hang'][0])))
            def aim(m,old,new,at):
                ax=np.cross(old,new);t=np.arctan2(np.linalg.norm(ax),old@new);r=m.copy();r[:3,:3]=(rodr(ax,t) if t>1e-6 else np.eye(3))@m[:3,:3];r[:3,3]=at;return r
            wu=aim(w[U],u(w[F][:3,3]-w[U][:3,3]),u(g('E')-w[U][:3,3]),w[U][:3,3])
            # Turned about its own length so that the elbow hinge follows the bend.
            rel=np.linalg.inv(w[U])@w[F];wf=wu@rel;wf=aim(wf,u((wf@np.linalg.inv(w[F])@w[H])[:3,3]-wf[:3,3]),g('e'),g('E'))
            B=np.stack([s.sh,s.p0,s.n0],1);C1=np.stack([g('s'),g('p'),g('n')],1);wh=np.eye(4);wh[:3,:3]=C1@B.T;wh[:3,3]=g('H')
            # the forearm shares the roll of the wrist
            twist=wf[:3,:3]@s.rig_rel();
            y0=wh[:3,:3];yf=wf[:3,:3]@s.hf;d3=yf.T@y0;tw=2*np.arctan2(np.array([d3[2,1]-d3[1,2],d3[0,2]-d3[2,0],d3[1,0]-d3[0,1]])@s.fe/2,1+np.trace(d3)-1 if False else (1+np.trace(d3))/2)
            if prev is not None:tw=prev+ang(tw,prev)
            prev=tw;wf[:3,:3]=rodr(g('e'),tw*.6)@wf[:3,:3]
            m=w['Hammer'].copy();r0=s.frame(*s0(s,w))[0]
            # the hammer: axis and shaft as solved
            hx=np.stack([u(s.rest['HammerTip'][:3,3]-s.rest['HammerJet'][:3,3]),u(s.D0-s.G0)],1);hx=np.stack([hx[:,0],u(hx[:,1]-hx[:,0]*(hx[:,0]@hx[:,1])),np.cross(hx[:,0],u(hx[:,1]-hx[:,0]*(hx[:,0]@hx[:,1])))],1)
            y=np.stack([a,g('s'),np.cross(a,g('s'))],1);R=y@hx.T;m[:3,:3]=R@s.rest['Hammer'][:3,:3];m[:3,3]=D-R@(s.D0-s.G0)+g('gap')
            par=w[s.parent[U]];WN=dict(w);WN[U]=wu;WN[F]=wf;WN[H]=wh;WN['Hammer']=m
            for i,b in enumerate((U,F,H,'Hammer')):
                l,_t=s.rig.local({k:Matrix(v2.tolist()) for k,v2 in ((b,WN[b]),(s.parent[b],WN[s.parent[b]]))},b)[0:2]
                res[f,i]=(*l,*_t)
                if f and res[f,i,:4]@res[f-1,i,:4]<0:res[f,i,:4]*=-1
        out[name]=res;b=max(bad);peaks=sorted(bad)[::-1];pk=[];[pk.append(q) for q in peaks if all(abs(q[1]-z[1])>6 for z in pk)];pk=' '.join('%d:%.0f/%.0f'%(q[1],q[0],low.get(min(low,key=lambda k:abs(k-q[1])),-1)) for q in pk[:4]);jerk=np.abs(np.diff(x,2,axis=0)).max(0)
        print('GS',name,'fist turns on the shaft at most %.0f deg a frame, wrist up to %.0f'%(spin,max(q[3] for q in bad)));print('GR %-20s cost mean %.2f worst %.1f at %d (psi %.0f wrist %.0f over %.2f hang %.2f) | roll %s | grip %.1f-%.1f jerk %s peaks %s'%(name,np.mean([q[0] for q in bad]),*b,' '.join('%.0f'%np.degrees(q) for q in x[::max(1,n//6),0]),x[:,1].min(),x[:,1].max(),jerk.round(2),pk),flush=True)
    return out
def calm(x,limit,ends=True):
    # No part of the arm whips round between two frames: where a step is too long it is spread over its neighbours.
    x=np.array(x,float).reshape(len(x),-1);n=len(x)
    for _ in range(400):
        big=(np.abs(np.diff(x,axis=0))>limit).any(1)
        if not big.any():break
        m=np.zeros(n,bool)
        for i in np.nonzero(big)[0]:m[max(1,i-2):min(n-1,i+4)]=True
        y=.25*np.roll(x,1,0)+.5*x+.25*np.roll(x,-1,0);x[m]=y[m]
    return x
def s0(s,w):
    T,J=w['HammerTip'][:3,3],w['HammerJet'][:3,3];return (T+J)/2,u(T-J)
Solver.rig_rel=lambda s:np.eye(3)
if __name__=='__main__':
    import bpy
    sys.path.insert(0,HERE);import rigmath as R,clips as C,fix
    a=sys.argv[sys.argv.index('--')+1:]
    arm=next(o for o in bpy.data.objects if o.type=='ARMATURE');body=next(o for o in bpy.data.objects if o.type=='MESH')
    make=C.Maker(arm,R.load(os.path.join(HERE,'key_poses.json')));cl=make.everything();fix.apply(cl,make)
    Solver.hf=(np.linalg.inv(np.array(arm.data.bones[F].matrix_local))@np.array(arm.data.bones[H].matrix_local))[:3,:3]
    part=a[2] if len(a)>2 else ''
    z=solve(make,body,arm,cl,a[1].split(',') if len(a)>1 else None)
    if part:np.savez_compressed(os.path.join(HERE,'grip_part%s.npz'%part),**z)
    else:np.savez_compressed(KEEP,**z)
