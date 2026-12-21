# Pose engine for the Sovereign. A clip is a list of (seconds, pose, ease); a pose says where the hips, feet, grip and
# blade are, in the king's own frame: r = his right, f = forward, u = up (metres). Limbs are solved, so planted feet
# stay planted and the blade goes where it is told. Everything is solved per frame at 45 fps (the pose bank's rate).
import bpy, math
from math import sin,cos,pi,radians,degrees
from mathutils import Vector as V, Matrix as M, Quaternion as Q
from rig import TIP,GRIP,GUARD,POMMEL

FPS=45
def K(r,f,u):return V((-r,-f,u))
def unK(v):return (-v.x,-v.y,v.z)
def rot(p=0,r=0,y=0):return Q((0,0,1),radians(y))@Q((1,0,0),radians(p))@Q((0,1,0),radians(-r))
def frame(a,b):
    a=a.normalized();c=a.cross(b)
    if c.length<1e-5:c=a.orthogonal()
    c.normalize();d=c.cross(a)
    return M((a,d,c)).transposed().to_quaternion()
def smooth(t):return t*t*(3-2*t)
EASE={'io':smooth,'lin':lambda t:t,'in':lambda t:t**2.4,'out':lambda t:1-(1-t)**2.4,'hit':lambda t:t**1.35,'hold':lambda t:smooth(min(1,t*1.6)),'snap':lambda t:1-(1-t)**4}
# Channel -> how far ahead of the clock it runs: hips first, then the trunk, then the hand, the blade last.
LEAD={'hip':.05,'hipr':.07,'waist':.035,'head':.09,'G':0,'blade':-.02,'L':-.02,'two':0,'footR':0,'footL':0,'wind':0,'crown':0,'elR':0,'elL':0,'palm':0,'chin':0,'seat':0,'dig':0}

class King:
    def __init__(s,arm):
        s.arm=arm;s.rest={b.name:b.matrix_local.copy() for b in arm.data.bones}
        s.par={b.name:b.parent.name if b.parent else None for b in arm.data.bones}
        s.head={k:m.translation.copy() for k,m in s.rest.items()}
        s.order=[b.name for b in arm.data.bones]
        h=s.head
        s.d0=(TIP-GUARD).normalized();g=V((1,0,0));s.g0=(g-s.d0*g.dot(s.d0)).normalized()
        s.F0=frame(s.d0,s.g0)
        s.reach=(TIP-GRIP).length
        s.report=[]
        s.capelen=[(h['Mantle2']-h['Mantle']).length,(h['Mantle3']-h['Mantle2']).length,1.51]
    def solve(s,root,goal,l1,l2,pole):
        d=goal-root;L=d.length;reach=(l1+l2)*.998
        short=max(0,L-reach)
        if L<1e-4:d=V((0,0,-1));L=.01
        dirn=d.normalized();D=min(max(L,abs(l1-l2)+.02),reach)
        p=pole-dirn*pole.dot(dirn)
        if p.length<1e-3:p=dirn.orthogonal()
        p.normalize()
        a=(l1*l1-l2*l2+D*D)/(2*D);b=math.sqrt(max(0,l1*l1-a*a))
        mid=root+dirn*a+p*b
        return mid,root+dirn*D,-(dirn.cross(p)),short
    def limb(s,W,P,a,b,c,root,mid,end,n):
        h=s.head
        u0=h[b]-h[a];f0=h[c]-h[b];n0=u0.cross(f0)
        if a.startswith('Thigh'):n0=-(h[c]-h[a]).cross(V((0,-1,0)))
        W[a]=frame(mid-root,n)@frame(u0,n0).inverted();P[a]=root
        W[b]=frame(end-mid,n)@frame(f0,n0).inverted();P[b]=mid
    # World rotation (applied to the rest pose) and head position of every bone for one evaluated pose.
    def place(s,p,phi=None):
        h=s.head;W={};P={}
        W['Base']=Q();P['Base']=V((0,0,0))
        hip=V(K(*p['hip']));Rh=rot(*p['hipr'])
        # Feet: (r, f, yaw, heel, lift). heel > 0 rises on the toes, < 0 on the heel.
        feet={}
        for k,sg in(('R',1),('L',-1)):
            r,f,yaw,heel,lift=p['foot'+k]
            rest=h['Foot'+k];Rf=rot(0,0,yaw)
            ankle=K(r,f,rest.z)
            piv=V((rest.x*0,-.42,.03-rest.z)) if heel>0 else V((0,.22,.03-rest.z))
            Rt=Rf@Q((1,0,0),radians(heel))
            ankle=ankle+Rf@piv-Rt@piv+V((0,0,lift))
            feet[k]=(ankle,Rt)
        # The hips come down until planted legs reach.
        for _ in range(12):
            worst=0
            for k in 'RL':
                if p['foot'+k][4]>.06:continue
                H=hip+Rh@(h['Thigh'+k]-h['Root'])
                l=(h['Shin'+k]-h['Thigh'+k]).length+(h['Foot'+k]-h['Shin'+k]).length
                worst=max(worst,(feet[k][0]-H).length-l*.992)
            if worst<=0:break
            hip.z-=worst*1.05
        W['Root']=Rh;P['Root']=hip
        wp,wr,wy=p['waist']
        half=rot(wp*.5,wr*.5,wy*.5)
        W['Spine']=Rh@half;P['Spine']=hip+Rh@(h['Spine']-h['Root'])
        W['Chest']=W['Spine']@half;P['Chest']=P['Spine']+W['Spine']@(h['Chest']-h['Spine'])
        C=W['Chest'];cp=P['Chest']
        def on(b):return cp+C@(h[b]-h['Chest'])
        W['Mask']=C.slerp(rot(*p['head']),.8);P['Mask']=on('Mask')
        cr=p['crown'];W['Crown']=W['Mask']@rot(cr[0],cr[1],cr[2]);P['Crown']=P['Mask']+W['Mask']@(h['Crown']-h['Mask'])
        for b in('Core',):W[b]=C;P[b]=on(b)
        W['Visor']=W['Mask'];P['Visor']=P['Mask']+W['Mask']@(h['Visor']-h['Mask'])
        # Right arm and sword.
        F=p['F'];Rs=F@s.F0.inverted();d=Rs@s.d0
        G=K(*p['G']);S=on('ArmR')
        # The point only goes into the stone when a pose says it digs.
        floor=.03-1.6*p['dig'];low=(floor-G.z)/s.reach
        if d.z<low<1:
            flat=V((d.x,d.y,0));axis=flat.cross(V((0,0,1))) if flat.length>.05 else V((1,0,0))
            Rs=Q(axis.normalized(),math.asin(max(-1,low))-math.asin(max(-1,d.z)))@Rs;d=Rs@s.d0
        l1=(h['ForeR']-h['ArmR']).length;l2=(h['HandR']-h['ForeR']).length
        off0=GRIP-h['HandR']
        pole=C@K(*p['elR'])
        reach=l1+l2+.12
        over=(G-S).length-reach
        if over>0:S=S+(G-S).normalized()*min(over,.30)
        fdir=(G-S).normalized()
        ph=0
        for i in range(5):
            h0=Rs@off0;a=h0-d*h0.dot(d);b=fdir-d*fdir.dot(d)
            if b.length>.08:
                ph=math.atan2(d.dot(a.cross(b)),a.dot(b))
            if phi is not None:ph=phi
            Rhand=Q(d,ph)@Rs
            wrist=G-Rhand@off0
            mid,end,n,short=s.solve(S,wrist,l1,l2,pole)
            fdir=(end-mid).normalized()
            if phi is not None and i>1:break
        s.phi=ph;s.short=short
        G2=end+Rhand@off0
        s.limb(W,P,'ArmR','ForeR','HandR',S,mid,end,n)
        W['HandR']=Rhand;P['HandR']=end
        W['Sword']=Rs;P['Sword']=G2
        for b in('Guard','Tip'):W[b]=Rs;P[b]=G2+Rs@(h[b]-h['Sword'])
        W['PauldR']=C.slerp(W['ArmR']@s.armrest('R').inverted(),.5);P['PauldR']=S
        # Left arm: free, or on the grip above the right hand.
        S=on('ArmL');l1=(h['ForeL']-h['ArmL']).length;l2=(h['HandL']-h['ForeL']).length
        t=p['two'];free=K(*p['L']);grip=G2-d*.33
        for i in range(3):
            if t>0:
                fd=(grip-S) if i==0 else fdL
                hd=(fd-d*fd.dot(d))
                hd=hd.normalized() if hd.length>1e-3 else d.orthogonal()
                tgt=free.lerp(grip-hd*.21,t)
            else:tgt=free
            S2=S;over=(tgt-S).length-(l1+l2)*.985
            if over>0:S2=S+(tgt-S).normalized()*min(over,.36)
            mid,end,n,shortL=s.solve(S2,tgt,l1,l2,C@K(*p['elL']))
            fdL=(end-mid).normalized()
        s.shortL=shortL if t>.5 else 0
        s.limb(W,P,'ArmL','ForeL','HandL',S2,mid,end,n)
        hrest=(h['HandL']*0+V((.0098,-.0563,-.2366))).normalized()
        rel=W['ForeL']@rot(*p['palm'])
        if t>0:
            hold=frame(hd,d)@frame(hrest,V((0,-1,0))).inverted()
            rel=rel.slerp(hold,t)
        W['HandL']=rel;P['HandL']=end
        W['PauldL']=C.slerp(W['ArmL']@s.armrest('L').inverted(),.5);P['PauldL']=S2
        for k,sg in(('R',1),('L',-1)):
            H=hip+Rh@(h['Thigh'+k]-h['Root']);yaw=p['foot'+k][2]
            pl=(rot(0,0,yaw)@V((0,-1,0))).lerp(Rh@V((0,-1,0)),.4)+K(sg*.12,0,0)
            ank,Rf=feet[k]
            mid,end,n,_=s.solve(H,ank,(h['Shin'+k]-h['Thigh'+k]).length,(h['Foot'+k]-h['Shin'+k]).length,pl)
            s.limb(W,P,'Thigh'+k,'Shin'+k,'Foot'+k,H,mid,end,n)
            W['Foot'+k]=Rf;P['Foot'+k]=end
        # Tabard: hangs, pushed forward by whichever thigh is higher.
        a=0
        for k in 'RL':
            t_=(P['Shin'+k]-P['Thigh'+k]).normalized();t_=Rh.inverted()@t_
            a=max(a,degrees(math.atan2(-t_.y,-t_.z)))
        s.tab=a
        W['Tabard']=Rh@Q((1,0,0),radians(-min(80,max(0,a-6)*.86)));P['Tabard']=hip+Rh@(h['Tabard']-h['Root'])
        W['Hem']=Q((0,0,1),radians(p['hipr'][2]))@Q((1,0,0),radians(-min(16,a*.2)));P['Hem']=P['Tabard']+W['Tabard']@(h['Hem']-h['Tabard'])
        P['Mantle']=on('Mantle')
        return W,P
    def armrest(s,k):return Q()
    # Interpolated channels at time t (seconds).
    def sample(s,keys,t):
        out={}
        for ch,lead in LEAD.items():
            if ch in('blade','chin'):continue
            out[ch]=s.lerp(keys,t+lead,ch)
        # Feet that travel between keys lift on the way.
        for ch in('footR','footL'):
            i,w=s.seg(keys,t);a=keys[i][1][ch];b=keys[min(i+1,len(keys)-1)][1][ch];d=math.hypot(a[0]-b[0],a[1]-b[1])
            if d>.12 and a[4]<.06 and b[4]<.06:
                x=out[ch];out[ch]=x[:4]+(x[4]+min(.24,.10+.12*d)*sin(pi*w),)
        out['F']=s.blade(keys,t+LEAD['blade'])
        return out
    def seg(s,keys,t):
        if t<=keys[0][0]:return 0,0
        for i in range(len(keys)-1):
            if t<=keys[i+1][0]:
                a,b=keys[i][0],keys[i+1][0]
                return i,EASE[keys[i+1][2]]((t-a)/max(1e-6,b-a))
        return len(keys)-2,1
    def lerp(s,keys,t,ch):
        i,w=s.seg(keys,t);a=keys[i][1][ch];b=keys[i+1][1][ch] if len(keys)>1 else a
        if not hasattr(a,'__len__'):return a+(b-a)*w
        if ch=='G':
            ra,rb=math.hypot(a[0],a[1]),math.hypot(b[0],b[1])
            if ra>.6 and rb>.6:
                A,B=math.atan2(a[0],a[1]),math.atan2(b[0],b[1])
                if abs(A-B)<pi*1.02:
                    an=A+(B-A)*w;r=ra+(rb-ra)*w
                    return (r*sin(an),r*cos(an),a[2]+(b[2]-a[2])*w)
        return tuple(x+(y-x)*w for x,y in zip(a,b))
    def blade(s,keys,t):
        i,w=s.seg(keys,t);a=keys[i][1]['F'];b=keys[min(i+1,len(keys)-1)][1]['F']
        return a.slerp(b,w)
    def prepare(s,keys):
        ks=[]
        prev=None
        for n,(t,p,e) in enumerate(keys):
            p=dict(p);d=K(*p['blade'][0]).normalized();g=K(*p['blade'][1])
            A=frame(d,g);B=frame(d,-g)
            if prev is None or n==len(keys)-1:F=A
            else:F=A if abs(prev.dot(A))>=abs(prev.dot(B)) else B
            if prev is not None and prev.dot(F)<0:F=-F
            p['F']=F;prev=F;ks.append((t,p,e))
        return ks

    def bake(s,name,keys,loop=False,travel=None,wind=0,preroll=None):
        """travel(t) -> (r,f) metres the game moves him by; feet are authored in the ground's frame, the rest in his own."""
        if callable(keys):
            N=max(2,round(loop*FPS));keys=[(i*loop/N,keys(i/N),'lin') for i in range(N+1)]
        ks=s.prepare(keys);T=ks[-1][0];n=max(2,round(T*FPS))
        act=bpy.data.actions.new(name);act.use_fake_user=True
        s.arm.animation_data_create();s.arm.animation_data.action=act
        frames=[];phis=[]
        def at(t):
            p=s.sample(ks,t)
            if travel:
                r,f=travel(t);
                for ch in('footR','footL'):x=p[ch];p[ch]=(x[0]-r,x[1]-f)+tuple(x[2:])
            return p
        def ts(t):return t%T if loop else min(max(t,0),T)
        def ls(t):
            # A loop's leads wrap round.
            return t
        poses=[at(ts(i*T/n)) for i in range(n+1)] if not loop else [s.loopsample(ks,i*T/n,T,travel) for i in range(n+1)]
        worstS=0;worstL=0;when=0
        for p in poses:
            s.place(p);phis.append(s.phi)
            if s.short>worstS:worstS=s.short;when=len(phis)/FPS
            worstS=max(worstS,s.short);worstL=max(worstL,s.shortL)
        for i in range(1,len(phis)):
            while phis[i]-phis[i-1]>pi:phis[i]-=2*pi
            while phis[i]-phis[i-1]<-pi:phis[i]+=2*pi
        k=4;sm=[]
        for i in range(len(phis)):
            a=0;w=0
            for j in range(-k,k+1):
                q=i+j
                if loop:x=phis[q%n]
                else:x=phis[min(max(q,0),len(phis)-1)]
                g=math.exp(-j*j/6);a+=x*g;w+=g
            sm.append(a/w)
        base=min(range(-2,3),key=lambda c:abs(sm[0]+c*2*pi))*2*pi
        sm=[x+base for x in sm]
        sol=[s.place(p,ph) for p,ph in zip(poses,sm)]
        s.cloth(sol,poses,T,n,loop,travel,wind)
        low=9
        for i,(W,P) in enumerate(sol):
            s.key(W,P,i+1);low=min(low,P['Tip'].z)
        act.frame_range  # keeps the action's own range
        s.report.append(f"{name:14s} {T:5.2f}s  arm short {worstS:.2f}@{when:.2f}/{worstL:.2f}  tip low {low:.2f}  spin {max(sm)-min(sm):.1f}")
        return act,sol
    # Loops are authored in place (feet slide back under him); travel only drags the cloth.
    def loopsample(s,ks,t,T,travel):
        p={}
        for ch,lead in LEAD.items():
            if ch in('blade','chin'):continue
            p[ch]=s.lerp(ks,(t+lead)%T,ch)
        p['F']=s.blade(ks,(t+LEAD['blade'])%T)
        return p
    # The mantle: three links on springs, dragged by the body, kept behind it and off the floor.
    def cloth(s,sol,poses,T,n,loop,travel,wind):
        h=s.head;dt=1/FPS;L=s.capelen
        def off(i):
            if not travel:return V((0,0,0))
            r,f=travel(i*T/n);return K(r,f,0)
        def anchors(i):
            W,P=sol[i];return P['Mantle']+off(i),W['Chest'],W['Root'],P['Root']+off(i)
        a,C,R,H=anchors(0)
        rest=[C@(h['Mantle2']-h['Mantle']),V((0,.301,-1.371)),V((0,.639,-1.365))]
        pts=[a+rest[0]];pts.append(pts[0]+rest[1]);pts.append(pts[1]+rest[2].normalized()*L[2])
        old=[x.copy() for x in pts]
        passes=4 if loop else 1
        out=[]
        settle=60
        seq=[(0,False)]*settle+[(i,q==passes-1) for q in range(passes) for i in range(0 if q==0 else 1,n+1)]
        if passes>1:out=[None]*(n+1)
        prevoff=off(0)
        total=off(n) if loop else V((0,0,0))
        lap=V((0,0,0));last=-1;clock=0
        for i,rec in seq:
            if loop and i<last:lap=lap+total
            last=i;clock+=dt
            a,C,R,H=anchors(i);a=a+lap;H=H+lap
            back=R@V((0,1,0));back.z=0;back.normalize();side=V((0,0,1)).cross(back)
            w=wind if not callable(wind) else wind(i*T/n)
            w_=w if loop else w*.4
            gust=(back*(3.2+1.6*sin(clock*2*pi/T*3 if loop else clock*7))+V((0,0,3.4+2*sin(clock*2*pi/T*2 if loop else clock*5))))*w
            for k in range(3):
                x=pts[k];v=(x-old[k])*.90
                old[k]=x.copy();pts[k]=x+v+(V((0,0,-11))+gust*(1+k*.7))*dt*dt
            seat=poses[i]['seat']
            for _ in range(8):
                prev=a
                for k in range(3):
                    d=pts[k]-prev;pts[k]=prev+d.normalized()*L[k]
                    # Behind the back and legs, above the floor.
                    # Measured from the spine at that height, so a bowed king's mantle still falls.
                    w=min(1,max(0,(pts[k].z-H.z)/max(.2,a.z-H.z)));q=pts[k]-H.lerp(a,w);need=[.40,.58,.55][k]*(1-.6*w)
                    b=q.dot(back)
                    if seat>.5 and b>.62:pts[k]-=back*(b-.62)
                    if b<need:pts[k]+=back*(need-b)
                    sd=q.dot(side);lim=.5
                    if abs(sd)>lim:pts[k]-=side*(sd-math.copysign(lim,sd))*.5
                    # Trails: never folds back under itself, never rises above where it hangs from.
                    lead=(pts[k]-prev).dot(back)
                    if k and lead<.12:pts[k]+=back*(.12-lead)
                    top=prev.z-L[k]*(.45-.42*min(1,w_))
                    if pts[k].z>top:pts[k].z=top
                    lo=[.34,.26,.20][k]
                    if pts[k].z<lo:pts[k].z=lo
                    prev=pts[k]
            if rec or passes==1 and seq.index((i,rec))>=0:
                row=[(p-lap-off(i)) for p in pts]
                if passes>1:out[i]=row
                elif i<=n:out.append(row)
        if passes>1:
            out[0]=out[0] or out[n]
            # Close the loop.
            m=max(3,n//4)
            for j in range(m+1):
                w=smooth(j/m);i=n-m+j
                out[i]=[p.lerp(q,w) for p,q in zip(out[i],out[0])]
        else:out=out[-(n+1):]
        for (W,P),row in zip(sol,out):
            prev=P['Mantle'];C=W['Chest'];R=W['Root']
            x=C@V((1,0,0))
            for k,b in enumerate(('Mantle','Mantle2','Mantle3')):
                d=(row[k]-prev).normalized()
                d0=[h['Mantle2']-h['Mantle'],h['Mantle3']-h['Mantle2'],V((0,.639,-1.365))][k]
                xx=x.lerp(R@V((1,0,0)),k*.4)
                W[b]=frame(d,xx)@frame(d0,V((1,0,0))).inverted()
                P[b]=prev;prev=prev+d*L[k]
    def key(s,W,P,f):
        mats={}
        for b in s.order:
            m=(W[b].to_matrix()@s.rest[b].to_3x3()).to_4x4();m.translation=P[b];mats[b]=m
        for b in s.order:
            pb=s.arm.pose.bones[b];par=s.par[b]
            basis=(s.rest[b].inverted()@mats[b]) if not par else ((mats[par]@s.rest[par].inverted()@s.rest[b]).inverted()@mats[b])
            loc,q,_=basis.decompose()
            last=s.last.get(b) if f>1 else None
            if last is not None and last.dot(q)<0:q=-q
            s.last[b]=q.copy()
            pb.rotation_quaternion=q;pb.keyframe_insert('rotation_quaternion',frame=f)
            pb.location=loc;pb.keyframe_insert('location',frame=f)
    last={}
