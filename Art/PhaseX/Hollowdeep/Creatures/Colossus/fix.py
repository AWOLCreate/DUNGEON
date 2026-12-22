# Keeps iron out of iron. The key poses let his hammer, hands and claws pass through his own boots and shoulders; this turns
# the two arms, frame by frame, by the least that clears them. A blow that is moving fast keeps the path of its head.
#   blender -b ColossusForged.blend --python fix.py -- <part> <of>      writes clear/<clip>.npz ; build.py applies them
import os,sys,glob
import numpy as np
from mathutils import Matrix,Quaternion,Vector
HERE=os.path.dirname(os.path.abspath(__file__));KEEP=os.path.join(HERE,'clear.npz')
ARMS=dict(R=('ShoulderR','ForeR','HandR'),L=('ShoulderL','ForeL','HandL'))
# Frames in which a blow is live: there the head of the hammer, or the claw, keeps its path.
LIVE=dict(ColossusHammer=(24,38),ColossusSweep=(22,52),ColossusRake=(16,31),ColossusRakeJam=(4,10),ColossusFaultline=(20,54),ColossusAdvance=(36,62),ColossusCharge=(22,50),ColossusHook=(19,50),ColossusPiston=(28,38),ColossusCrosscutStep=(14,35),ColossusCrosscut=(0,26),ColossusVault=(22,62),ColossusBackdraft=(14,36),Breach=(172,204))
# Frames in which the hammer bears his weight on the floor, or his body is pulling it: it does not move from its place at all.
# In the limp it is planted a little farther out than the pack has it, clear of his boot.
HOLD=dict(Walk=(14,49),ColossusHammer=(6,40));ASIDE=dict(Walk=(-.55,0,0))
def rot(v):
    a=np.linalg.norm(v)
    if a<1e-9:return np.eye(3)
    k=v/a;K=np.array([[0,-k[2],k[1]],[k[2],0,-k[0]],[-k[1],k[0],0]]);return np.eye(3)+np.sin(a)*K+(1-np.cos(a))*K@K
def apply(clips,make):
    if not os.path.exists(KEEP):return
    z=np.load(KEEP)
    for name,(poses,_) in clips.items():
        if name not in z:continue
        x=z[name]
        for f,p in enumerate(poses):
            for s,arm in enumerate('RL'):
                for j,b in enumerate(ARMS[arm]):
                    v=Vector(x[f,s,j])
                    if v.length>1e-5:q,l=p.get(b,(Quaternion(),Vector()));p[b]=(q@Quaternion(v.normalized(),v.length),l)
def solve(clips,make,body,arm,part,of):
    rig=make.rig;K=.84;me=body.data;names=[g.name for g in body.vertex_groups]
    lead=np.array([max(v.groups,key=lambda g:g.weight).group for v in me.vertices]);co=np.array([v.co for v in me.vertices]);bone=np.array(names)[lead];rng=np.random.default_rng(1)
    rest={b.name:np.array(b.matrix_local) for b in arm.data.bones};inv={k:np.linalg.inv(v) for k,v in rest.items()}
    T=rest['HammerTip'][:3,3];J=rest['HammerJet'][:3,3];A=(T-J)/np.linalg.norm(T-J)
    def pick(bs,n):
        out={}
        for b in bs:
            i=np.nonzero(bone==b)[0]
            if len(i):out[b]=co[rng.choice(i,min(len(i),n),replace=False)]
        return out
    parent={b.name:(b.parent.name if b.parent else None) for b in arm.data.bones}
    solid=pick(['Chest','PlateC','PlateB','Waist','Pelvis','GateL','GateR','Head','StackL','StackR','ThighL','ThighR','ShinL','ShinR','CollarL','CollarR','PlateL','PlateR'],110);boots=pick(['FootL','FootR'],220)
    hand={'R':pick(['HandR','ForeR'],90),'L':pick(['HandL','ForeL']+['Claw%d%s'%(i,j) for i in range(4) for j in 'ABC'],45)}
    def depthH(v):
        d=v-T;a=d@A;r=np.sqrt(np.maximum(1e-9,(d*d).sum(1)-a*a));return np.minimum(1.10-r,np.minimum(.12-a,a+3.4))
    def depthB(v,cx):
        r=np.hypot(v[:,0]-cx,v[:,1]+.22);return np.minimum(np.interp(v[:,2],[0,.35,1.14,1.85,2.05],[1.82,1.82,1.62,1.2,0])-r,v[:,2]+.1)
    for name in list(clips)[part::of]:
        poses,loop=clips[name];n=len(poses);W=[{k:np.array(m) for k,m in rig.world(p).items()} for p in poses];X=np.zeros((n,2,3,3));DT=1/30
        for s,side in enumerate('RL'):
            U,F,H=ARMS[side];ends=['HammerTip','HammerJet'] if side=='R' else ['ClawTip']
            data=[]
            for f in range(n):
                w=W[f];G=lambda b:w[b if b in w else parent[b]]@inv[b if b in w else parent[b]]
                par=w[parent[U]];lu=np.linalg.inv(par)@w[U];lf=np.linalg.inv(w[U])@w[F];lh=np.linalg.inv(w[F])@w[H]
                hinv=np.linalg.inv(w[H]);on={}
                for b,v in hand[side].items():
                    base={U:w[U],F:w[F]}.get(b,w[H]);g=F if b==F else H;m=np.linalg.inv(w[g])@G(b);on.setdefault(g,[]).append(v@m[:3,:3].T+m[:3,3])
                on={k:np.concatenate(v) for k,v in on.items()};obst=[];Hloc=None
                if side=='R':
                    for b,v in list(solid.items())+list(boots.items())+list(hand['L'].items()):
                        m=G(b);q=v@m[:3,:3].T+m[:3,3]
                        if b in hand['L'] and X[f,1].any():pass
                        obst.append(q)
                    obst=np.concatenate(obst);Hloc=hinv@w['Hammer']@inv['Hammer']
                fb=[(np.linalg.inv(G('Foot'+L)),2.08 if L=='L' else -2.08) for L in 'LR']
                tips=[(hinv@w[e])[:3,3] for e in ends];t0=[w[e][:3,3]+(np.array(ASIDE.get(name,(0,0,0))) if side=='R' and HOLD.get(name,(0,-1))[0]<=f<=HOLD.get(name,(0,-1))[1] else 0) for e in ends]
                HG=None
                if side=='L':
                    m=np.eye(4)
                    w2=arm_world(W[f],'R',X[f,0]);HG=np.linalg.inv(w2@hinvR(W[f]))
                data.append((par,lu,lf,lh,on,obst,Hloc,fb,tips,t0,HG))
            v=np.array([np.linalg.norm(np.array(data[min(n-1,f+1)][9][0])-data[max(0,f-1)][9][0])/(DT*2)*K for f in range(n)])
            v=np.array([v[max(0,f-3):f+4].max() for f in range(n)]);lo,hi=LIVE.get(name,(0,-1));keepw=np.array([.12+(1.7*min(1,max(0,(v[f]-4)/6)) if lo<=f<=hi else .12*max(0,1-v[f]/3)) for f in range(n)]);a_,b_=HOLD.get(name,(0,-1)) if side=='R' else (0,-1);keepw[a_:b_+1]=9;keepw=np.convolve(np.pad(keepw,2,'edge'),np.ones(5)/5,'valid')
            def chain(d,x):
                a=d[0]@d[1];a=a.copy();a[:3,:3]=a[:3,:3]@rot(x[0]);b=a@d[2];b[:3,:3]=b[:3,:3]@rot(x[1]);c=b@d[3];c[:3,:3]=c[:3,:3]@rot(x[2]);return b,c
            def res(d,x,pull,wt,wp):
                x=x.reshape(3,3);b,c=chain(d,x);r=[]
                M={F:b,H:c}
                for g,p in d[4].items():
                    q=p@M[g][:3,:3].T+M[g][:3,3]
                    for m,cx in d[7]:u=q@m[:3,:3].T+m[:3,3];r.append(.45*np.maximum(0,depthB(u,cx)))
                    if d[10] is not None:u=q@d[10][:3,:3].T+d[10][:3,3];r.append(.45*np.maximum(0,depthH(u)))
                    r.append(.3*np.maximum(0,-q[:,2]-.12))
                if side=='R':
                    m=np.linalg.inv(c@d[6]);u=d[5]@m[:3,:3].T+m[:3,3];r.append(.45*np.maximum(0,depthH(u)))
                for p,o in zip(d[8],d[9]):
                    q=c[:3,:3]@p+c[:3,3];r.append(wt*(q-o));r.append(np.array([1.5*max(0,min(o[2],.95 if side=='R' else .1)-q[2])]))
                r.append((.10*x*np.array([[1],[1],[1.3]])).ravel());r.append((wp*(x-pull)).ravel());return np.concatenate(r)
            def step(d,x,pull,wt,wp,it):
                x=x.ravel().copy();lam=.02;r=res(d,x,pull,wt,wp);c=r@r
                for _ in range(it):
                    Jm=np.stack([(res(d,x+e,pull,wt,wp)-r)/1e-3 for e in np.eye(9)*1e-3],1);g=Jm.T@r;Hs=Jm.T@Jm
                    dx=np.linalg.solve(Hs+lam*np.eye(9),-g);k=np.linalg.norm(dx)
                    if k>.5:dx*=.5/k
                    r2=res(d,x+dx,pull,wt,wp);c2=r2@r2
                    if c2<c:x=x+dx;done=c-c2<1e-5;r,c=r2,c2;lam*=.4
                    else:lam*=6;done=lam>50
                    if done:break
                return x.reshape(3,3)
            def bad(d,x):
                r=res(d,x,x,0,0);return (r[:-18-(8 if side=='R' else 4)]).max()/.45
            x=np.zeros((n,3,3));z=np.zeros((3,3))
            # The two ends are solved by themselves, so that two clips that share a pose still share it.
            hit=[bad(data[f],z)>.03 or side=='R' and name in ASIDE and HOLD[name][0]<=f<=HOLD[name][1] for f in range(n)]
            if not any(hit):continue
            for f in(0,n-1):
                if hit[f]:x[f]=step(data[f],z,z,.22,0,14)
            for f in range(1,n-1):
                if hit[f]:x[f]=step(data[f],x[f-1]*.9,x[f-1],keepw[f],.08,16)
                else:x[f]=x[f-1]*.75
            for f in range(n-2,0,-1):
                q=(x[f-1]+x[f+1])/2;x[f]=step(data[f],(x[f]+x[f+1])/2,q,keepw[f],.45,6) if np.abs(q).max()>.002 or hit[f] else q
            for sweep in range(9):
                y=x.copy()
                for f in range(1,n-1):
                    q=(x[f-1]+x[f+1])/2
                    if sweep%2:y[f]=(x[f]+q)/2
                    elif np.abs(q).max()>.002 or hit[f]:y[f]=step(data[f],q,q,keepw[f],.7,4)
                x=y
            for _ in range(2):x[1:-1]=.25*x[:-2]+.5*x[1:-1]+.25*x[2:]
            X[:,s]=x
            b0=max(bad(data[f],z) for f in range(n));b1=max(bad(data[f],x[f]) for f in range(n));drift=max((np.linalg.norm(chain(data[f],x[f])[1][:3,:3]@data[f][8][0]+chain(data[f],x[f])[1][:3,3]-data[f][9][0])*K,f,round(v[f],1)) for f in range(n));jerk=np.abs(np.diff(x,2,axis=0)).max()
            print('FX %-22s %s deepest %.2f > %.2f m, head moved %.2f m at frame %d (%.0f m/s), jerk %.3f'%(name,side,b0*K,b1*K,*drift,jerk),flush=True)
        if X.any():os.makedirs(os.path.join(HERE,'clear'),exist_ok=True);np.savez_compressed(os.path.join(HERE,'clear',name+'.npz'),x=X.astype('f'))
def arm_world(w,side,x):
    U,F,H=ARMS[side];a=w[U].copy();lf=np.linalg.inv(w[U])@w[F];lh=np.linalg.inv(w[F])@w[H];a[:3,:3]=a[:3,:3]@rot(x[0]);b=a@lf;b[:3,:3]=b[:3,:3]@rot(x[1]);c=b@lh;c[:3,:3]=c[:3,:3]@rot(x[2]);return c
_inv={}
def hinvR(w):return np.linalg.inv(w['HandR'])@w['Hammer']@_inv['Hammer']
if __name__=='__main__':
    import bpy
    sys.path.insert(0,HERE);import rigmath as R,clips as C
    a=sys.argv[sys.argv.index('--')+1:]
    if a[0]=='join':
        z={os.path.basename(f)[:-4]:np.load(f)['x'] for f in glob.glob(os.path.join(HERE,'clear','*.npz'))};np.savez_compressed(KEEP,**z);print('FX joined',len(z));sys.exit()
    arm=next(o for o in bpy.data.objects if o.type=='ARMATURE');body=next(o for o in bpy.data.objects if o.type=='MESH')
    _inv.update({b.name:np.linalg.inv(np.array(b.matrix_local)) for b in arm.data.bones})
    make=C.Maker(arm,R.load(os.path.join(HERE,'key_poses.json')));cl=make.everything()
    if len(a)>2:cl={k:cl[k] for k in a[2].split(',')}
    solve(cl,make,body,arm,int(a[0]),int(a[1]))
