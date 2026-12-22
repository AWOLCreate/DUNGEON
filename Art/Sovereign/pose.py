# Pose engine for the Sovereign. A clip is a list of (seconds, pose, ease); a pose says where the hips, feet, grip and
# blade are, in the king's own frame: r = his right, f = forward, u = up (metres). Limbs are solved, so planted feet
# stay planted and the blade goes where it is told. Everything is solved per frame at 45 fps (the pose bank's rate).
# What the body needs that a pose does not say is found here: how far the shoulder rides up or forward with the arm, where
# the elbow may go without breaking the wrist or the ribs, how the plates share a joint's bend, what the fingers do.
import bpy, math
import numpy as np
from math import sin,cos,pi,radians,degrees
from mathutils import Vector as V, Matrix as M, Quaternion as Q
from rig import TIP,GRIP,GUARD,POMMEL
import joints as J

FPS=45
LIFT=.17                     # he stands this much taller than the figure the poses were first written for
def K(r,f,u):return V((-r,-f,u))
def unK(v):return (-v.x,-v.y,v.z)
def rot(p=0,r=0,y=0):return Q((0,0,1),radians(y))@Q((1,0,0),radians(p))@Q((0,1,0),radians(-r))
def frame(a,b):
    a=a.normalized();c=a.cross(b)
    if c.length<1e-5:c=a.orthogonal()
    c.normalize();d=c.cross(a)
    return M((a,d,c)).transposed().to_quaternion()
def smooth(t):return t*t*(3-2*t)
def clamp(t,a=0.,b=1.):return max(a,min(b,t))
def ease(t):return smooth(clamp(t))
def un(v):v=np.asarray(v,float);return v/np.maximum(np.linalg.norm(v,axis=-1,keepdims=True),1e-9)
def N_(v):return np.array(v[:],float)
EASE={'io':smooth,'lin':lambda t:t,'in':lambda t:t**2.4,'out':lambda t:1-(1-t)**2.4,'hit':lambda t:t**1.35,'hold':lambda t:smooth(min(1,t*1.6)),'snap':lambda t:1-(1-t)**4}
# Channel -> how far ahead of the clock it runs: hips first, then the trunk, then the hand, the blade last.
LEAD={'hip':.05,'hipr':.07,'waist':.035,'head':.09,'G':0,'blade':-.02,'L':-.02,'two':0,'footR':0,'footL':0,'wind':0,'crown':0,'elR':0,'elL':0,'chin':0,'seat':0,'dig':0,
 'lh':0,'wrist':0,'open':0,'loose':0,'aim':0,'rev':0,'revL':0}
SIDE_={'L':1,'R':-1}
class King:
    def __init__(s,arm):
        s.arm=arm;s.rest={b.name:b.matrix_local.copy() for b in arm.data.bones}
        s.par={b.name:b.parent.name if b.parent else None for b in arm.data.bones}
        s.head={k:m.translation.copy() for k,m in s.rest.items()}
        s.order=[b.name for b in arm.data.bones]
        h=s.head
        s.d0=V(J.BLADE.tolist());s.g0=V(J.EDGE.tolist());s.F0=frame(s.d0,s.g0)
        s.reach=(TIP-GRIP).length;s.report=[];s.numbers={}
        s.capelen=[(h['Mantle2']-h['Mantle']).length,(h['Mantle3']-h['Mantle2']).length,1.15]
        s.l1=(h['ForeL']-h['ArmL']).length;s.l2=(h['HandL']-h['ForeL']).length
        # The hand on a grip: from the wrist, so far across the handle and so far along it.
        off=V(J.GRASP.tolist())-h['HandL'];s.along=off.dot(s.d0);s.across=(off-s.d0*s.along).length
        s.side={}
        for k,sg in SIDE_.items():
            m=lambda v:V((v[0]*sg,v[1],v[2]));up,fo=m(J.UP),m(J.FORE);n0=up.cross(fo).normalized();fp=(fo-s.d0*fo.dot(s.d0)).normalized()
            hx,hy,hz=m(J.HX_),m(J.HY_),m(J.HZ_);b=(s.d0-fo*s.d0.dot(fo)).normalized()
            s.side[k]=dict(sg=sg,up=up,fo=fo,n0=n0,hold=frame(fp,s.d0).inverted(),hx=hx,hy=hy,hz=hz,flat=frame(hx,hz).inverted(),t0=math.atan2(fo.dot(n0.cross(b)),n0.dot(b)))
        import armour as A
        s.A=A;S=A.Shell();q=[(A.R(a),A.R(b)) for a,b in((-46,-37),(-23,-36),(0,-35),(23,-36),(46,-37),(66,-31),(83,-22),(-66,-31),(-83,-22))]+[(math.radians(t)*math.sin(math.radians(az)),math.radians(t)*math.cos(math.radians(az))) for az,t in((101,95),(-101,95),(80,107),(-80,107))]
        s.rim=S.pt(np.array([x[0] for x in q]),np.array([x[1] for x in q]))-J.SHOULDER
        s.last={};s.why=False
        from detours import NUDGES;s.nudges=NUDGES
    # ---------------------------------------------------------------- what is in the way
    def trunk(s,p,clear=0.):
        """How far points (in the chest's rest frame) stand off breast, back and gorget, and which way is out."""
        A=s.A;p=np.atleast_2d(p);x,y,z=p[:,0],p[:,1],np.clip(p[:,2],3.45,4.66);c=clear+.03+.02*np.clip((z-4.45)/.1,0,1)
        w=A.TW(z)+c;f=np.where(y<0,A.TF(z)+.35*A.KEEL(z),A.TB(z))+c;q=2.3;a=np.abs(x)/w;b=np.abs(y)/f;k=np.maximum((a**q+b**q)**(1/q),1e-6)
        g=np.stack([np.sign(x)*a**(q-1)/w,np.sign(y)*b**(q-1)/f],1);g/=np.maximum(np.linalg.norm(g,axis=1,keepdims=True),1e-9)
        d=(1-1/k)*np.hypot(x,y);over=np.clip(p[:,2]-4.66,0,None);return np.where(over>0,np.hypot(np.maximum(d,0),over)*np.where(d>0,1,1)+np.minimum(d,0)*0,d),g
    # ---------------------------------------------------------------- limbs
    def solve(s,root,goal,l1,l2,pole):
        d=goal-root;L=d.length;reach=(l1+l2)*.998
        short=max(0,L-reach)
        if L<1e-4:d=V((0,0,-1));L=.01
        dirn=d.normalized();D=min(max(L,abs(l1-l2)+.02),reach)
        p=pole-dirn*pole.dot(dirn)
        if p.length<1e-3:p=dirn.orthogonal()
        p.normalize()
        a=(l1*l1-l2*l2+D*D)/(2*D);b=math.sqrt(max(0,l1*l1-a*a))
        return root+dirn*a+p*b,root+dirn*D,-(dirn.cross(p)),short
    def limb(s,W,P,a,b,c,root,mid,end,n):
        h=s.head;u0=h[b]-h[a];f0=h[c]-h[b];n0=u0.cross(f0)
        W[a]=frame(mid-root,n)@frame(u0,n0).inverted();P[a]=root
        W[b]=frame(end-mid,n)@frame(f0,n0).inverted();P[b]=mid
    def body(s,p):
        """Hips, legs, trunk, helm and sword of one pose: world rotation (applied to the rest pose) and place of each bone."""
        h=s.head;W={};P={};W['Base']=Q();P['Base']=V((0,0,0))
        r_,f_,u_=p['hip'];hip=K(r_,f_,u_+LIFT*ease((u_-2.3)/.40)*(1-p['seat']));Rh=rot(*p['hipr'])
        feet={};ball=h['ToeL']-h['FootL']
        for k,sg in SIDE_.items():
            r,f,yaw,heel,lift=p['foot'+k];rest=h['Foot'+k];Rf=rot(0,0,yaw);ankle=K(r,f,rest.z)
            piv=V((ball.x*sg,ball.y,ball.z)) if heel>0 else V((0,.25,-rest.z));Rt=Rf@Q((1,0,0),radians(heel))
            feet[k]=(ankle+Rf@piv-Rt@piv+V((0,0,lift)),Rt,Rf@Q((1,0,0),radians(min(0,heel)+max(0,heel)*.45*ease((lift-.03)/.14))))
        LT=(h['ShinL']-h['ThighL']).length;LS=(h['FootL']-h['ShinL']).length
        # The hips come down until planted legs reach.
        for _ in range(12):
            worst=0
            for k in 'RL':
                if p['foot'+k][4]>.06:continue
                worst=max(worst,(feet[k][0]-hip-Rh@(h['Thigh'+k]-h['Root'])).length-(LT+LS)*.995)
            if worst<=0:break
            hip.z-=worst*1.05
        W['Root']=Rh;P['Root']=hip
        wp,wr,wy=p['waist'];half=rot(wp*.5,wr*.5,wy*.5)
        W['Spine']=Rh@half;P['Spine']=hip+Rh@(h['Spine']-h['Root'])
        W['Chest']=W['Spine']@half;P['Chest']=P['Spine']+W['Spine']@(h['Chest']-h['Spine'])
        C=W['Chest'];cp=P['Chest'];on=lambda b:cp+C@(h[b]-h['Chest'])
        # A neck of many bones: as the helm bows it also goes forward, and to whichever side it leans.
        W['Mask']=C.slerp(rot(*p['head']),.8);lean=(C.inverted()@W['Mask'])@V((0,0,1));P['Mask']=on('Mask')+C@V((lean.x*.05,lean.y*.10,.012*math.hypot(lean.x,lean.y)))
        W['Crown']=W['Mask']@rot(*p['crown'])
        for b in('Crown','Visor'):
            W.setdefault(b,W['Mask']);P[b]=P['Mask']+W['Mask']@(h[b]-h['Mask'])
        W['Core']=C;P['Core']=on('Core');P['Mantle']=on('Mantle')
        for k,sg in SIDE_.items():
            H=hip+Rh@(h['Thigh'+k]-h['Root']);yaw=p['foot'+k][2]
            pl=(rot(0,0,yaw)@V((0,-1,0))).lerp(Rh@V((0,-1,0)),.4)+V((sg*.12,0,0));ank,Rf,Rtoe=feet[k]
            mid,end,n,_=s.solve(H,ank,LT,LS,pl);s.limb(W,P,'Thigh'+k,'Shin'+k,'Foot'+k,H,mid,end,n)
            W['Foot'+k]=Rf;P['Foot'+k]=end;W['Toe'+k]=Rtoe;P['Toe'+k]=end+Rf@(h['Toe'+k]-h['Foot'+k])
            W['Knee'+k]=W['Thigh'+k].slerp(W['Shin'+k],.5);P['Knee'+k]=mid
            # The tassets hang from the belt and are carried by the thigh: they turn about the same joint, half as far.
            t=Rh.slerp(W['Thigh'+k],.5);W['Tasset'+k]=t;P['Tasset'+k]=H+t@(h['Tasset'+k]-h['Thigh'+k])
        # The sword. The point only goes into the stone when a pose says it digs.
        Rs=p['F']@s.F0.inverted();d=Rs@s.d0;G=K(*p['G']);floor=.02-1.6*p['dig'];low=(floor-G.z)/s.reach
        if d.z<low<1:
            flat=V((d.x,d.y,0));axis=flat.cross(V((0,0,1))) if flat.length>.05 else V((1,0,0))
            Rs=Q(axis.normalized(),math.asin(clamp(low,-1,1))-math.asin(clamp(d.z,-1,1)))@Rs;d=Rs@s.d0
        # Tabard: hangs, pushed forward by whichever thigh is higher.
        a=0
        for k in 'RL':
            t_=Rh.inverted()@(P['Shin'+k]-P['Thigh'+k]).normalized();a=max(a,degrees(math.atan2(-t_.y,-t_.z)))
        s.tab=a;g=degrees(math.atan2((Rh@V((0,0,1))).y,(Rh@V((0,0,1))).z))
        W['Tabard']=Rh@Q((1,0,0),radians(-min(80,max(0,a-14)*.90)));P['Tabard']=hip+Rh@(h['Tabard']-h['Root'])
        W['Hem']=Q((0,0,1),radians(p['hipr'][2]))@Q((1,0,0),radians(-min(16,a*.2)));P['Hem']=P['Tabard']+W['Tabard']@(h['Hem']-h['Tabard'])
        return dict(W=W,P=P,C=C,cp=cp,Rs=Rs,d=d,G=G)
    def shoulder(s,b,k,goal,reach):
        """Where the joint itself goes: up with a raised arm, forward with a reaching one, and a little after what it cannot reach."""
        C=b['C'];sg=SIDE_[k];S=b['cp']+C@(s.head['Arm'+k]-s.head['Chest']);v=C.inverted()@(goal-S);L=max(v.length,1e-3);d=v/L;far=ease((L-.6)/.9)
        S=S+C@V((-sg*.05*clamp(-d.x*sg)*far,-.13*clamp(-d.y)*far+.05*clamp(d.y)*far,.17*ease((d.z+.25)/1.15)))
        over=(goal-S).length-reach
        if over>0:S=S+(goal-S).normalized()*min(over,.10)
        return S
    def clear(s,b,p):
        """Keep the grip out of the helm and off the shoulder itself: an arm in armour folds only so far."""
        G=b['G'].copy();d=b['d'];M_=b['W']['Mask'];Mi=M_.inverted();mo=b['P']['Mask'];m0=s.head['Mask'];t=p['two']
        for _ in range(2):
            best=V((0,0,0))
            for at,w in((G,1.),(G+d*p['lh'],t)):
                if w<=0:continue
                x=Mi@(at-mo)+m0;c=V((x.x,x.y+.04,0));r=max(c.length,1e-3);R=.56;tall=ease((x.z-4.55)/.25)*(1-ease((x.z-5.95)/.30))
                if r<R*1.3 and tall>0:
                    q=(r**7+R**7)**(1/7);o=M_@(c*((q-r)/r))*tall*w
                    if o.length>best.length:best=o
            G=G+best
        S=s.shoulder(b,'R',G,9);v=G-S;L=v.length;G=S+v*((L**8+.76**8)**(1/8)/L);b['G']=G
        if t<1:
            w=K(*p['L']);S=s.shoulder(b,'L',w,9);v=w-S;L=v.length;w=S+v*((L**8+.60**8)**(1/8)/L);p['L']=unK(w)
        return b
    def far(s,b,p,full):
        """How much further than his arms the grip (and with two hands the other hand's place) is."""
        x=max(0,(b['G']-s.shoulder(b,'R',b['G'],full+.15)).length-full-.15);t=p['two']
        if t>.5:at=b['G']+b['d']*p['lh'];x+=max(0,(at-s.shoulder(b,'L',at,full+.15)).length-full-.15)
        return x
    def lean(s,p,full):
        """What the arms cannot reach, the back does: he bends, turns and sinks towards it."""
        b=s.body(p);x=s.far(b,p,full)
        if x<=.004:return b,p
        q=dict(p)
        for _ in range(3):
            g=[]
            for i in range(3):
                w=list(q['waist']);w[i]+=2;g.append((s.far(s.body(dict(q,waist=tuple(w))),p,full)-x)/2)
            n=sum(a*a for a in g)
            if n<1e-9:break
            k=min(x/n,9/math.sqrt(n));w=[clamp(q['waist'][i]-g[i]*k,p['waist'][i]-m,p['waist'][i]+m) for i,m in enumerate((20,12,20))]
            h=q['hip'];q=dict(q,waist=tuple(w),hip=(h[0],h[1],max(h[2]-.25*x,p['hip'][2]-.10)));b=s.body(q);x=s.far(b,p,full)
            if x<=.004:break
        return b,q
    # Every way the elbow could stand for one frame (a ring of 36), and what each would cost him.
    def ring(s,b,p,k,S,t):
        i=s.side[k];C=b['C'];rv=p['rev'] if k=='R' else p['revL'];G=N_(b['G'] if k=='R' else b['G']+b['d']*p['lh']);d=N_(b['d']);S=N_(S);pole=un(N_(C@K(*p['el'+k])));l1,l2=s.l1,s.l2;n=36
        a=np.arange(n)*2*pi/n;c,s_=np.cos(a)[:,None],np.sin(a)[:,None];f=np.repeat(un(G-S)[None],n,0);free=N_(K(*p['L']))
        for _ in range(4):
            hd=un(f-d*(f@d)[:,None]);w=G-hd*s.across-d*s.along*(1-2*rv)
            if t<1:w=free+(w-free)*t
            ax=w-S;L=np.linalg.norm(ax,axis=1);ax=ax/L[:,None];D=np.clip(L,abs(l1-l2)+.02,(l1+l2)*.998);e=pole-ax*(ax@pole)[:,None];m=np.linalg.norm(e,axis=1)
            e=np.where(m[:,None]>.05,e,np.cross(ax,(0,0,1.)));e=un(e);q=np.cross(ax,e);pp=e*c+q*s_
            x=(l1*l1-l2*l2+D*D)/(2*D);y=np.sqrt(np.maximum(0,l1*l1-x*x));mid=S+ax*x[:,None]+pp*y[:,None];end=S+ax*D[:,None];f=un(end-mid)
        cost=.30*np.clip(m*1.6,.1,1)*(np.minimum(a,2*pi-a)/radians(45))**2
        th=None;log=[('pole',cost.copy())]
        def mark(n):
            if s.why:log.append((n,cost-sum(x for _,x in log)))
        if t>.5:e_=d if rv<.5 else -d;th=np.repeat(e_[None],n,0);swing=np.degrees(np.arccos(np.clip(f@e_,-1,1)));cost=cost+(np.clip(40-swing,0,None)/11)**2+(np.clip(swing-108,0,None)/11)**2
        elif p.get('aimq') is not None and p['aim']>.3:
            Hq=p['aimq'];th=np.repeat(N_(Hq@s.d0)[None],n,0);swing=np.degrees(np.arccos(np.clip(f@N_(Hq@i['fo']),-1,1)));cost=cost+p['aim']*(np.clip(swing-40,0,None)/16)**2
        mark('wrist')
        if th is not None:
            nn=-np.cross(ax,pp);bp=un(th-f*np.sum(th*f,1)[:,None]);tw=np.arctan2(np.sum(f*np.cross(nn,bp),1),np.sum(nn*bp,1))-i['t0'];tw=np.degrees((tw+pi)%(2*pi)-pi);cost=cost+(np.clip(np.abs(tw)-65,0,None)/22)**2
        mark('twist');Ci=np.array(C.to_matrix());o=N_(b['cp']);r0=N_(s.head['Chest'])
        for q,r,w_ in((mid,.17,1),((mid+end)/2,.16,.8),(end,.12,.6)):
            dist,_=s.trunk((q-o)@Ci+r0,r);cost=cost+w_*(np.clip(-dist,0,None)/.05)**2
        mark('trunk')
        # Nor may arm or hand go through the helm.
        Mi=np.array(b['W']['Mask'].to_matrix());m0=N_(s.head['Mask']);mo=N_(b['P']['Mask'])
        for q,r,w_ in((mid,.17,1),((mid+end)/2,.16,1),(end,.14,1)):
            x=(q-mo)@Mi+m0;dz=np.maximum(np.maximum(4.72-x[:,2],x[:,2]-5.85),0);h_=np.hypot(np.maximum(np.hypot(x[:,0],x[:,1])-.33,0),dz);cost=cost+w_*(np.clip(r-h_,0,None)/.05)**2
        mark('helm')
        return cost,pp,hd,log
    def choose(s,rows,loop):
        """The cheapest run of elbows through the whole clip that never jumps."""
        n=len(rows);idx=list(range(n-1))*3 if loop else list(range(n));T=None;back=[];prev=None
        for i in idx:
            c,pp=rows[i][:2]
            if T is None:T=c.copy()
            else:
                step=2.2*np.sum((pp[:,None]-prev[None])**2,-1)/.17**2*.16;tot=T[None]+step;j=np.argmin(tot,1);back.append(j);T=tot[np.arange(len(c)),j]+c
            prev=pp
        k=int(np.argmin(T));path=[k]
        for j in back[::-1]:k=int(j[k]);path.append(k)
        path=path[::-1]
        if loop:path=path[n-1:2*(n-1)]+[path[2*(n-1)]]
        if s.why:s.logs.append([(k*10,{a:float(v[k]) for a,v in rows[i][3]}) for i,k in enumerate(path)])
        return np.array([rows[i][1][k] for i,k in enumerate(path)]),np.array([rows[i][2][k] for i,k in enumerate(path)]),np.array([rows[i][0][k] for i,k in enumerate(path)])
    def even(s,v,loop,k=4):
        """Take the grain out of a run of directions."""
        n=len(v);out=np.zeros_like(v)
        for j in range(-k,k+1):
            i=np.arange(n)+j;i=i%(n-1) if loop else np.clip(i,0,n-1);out+=v[i]*math.exp(-j*j/6)
        return un(out)
    def dress(s,b,p,S,pole,hd):
        """Arms, hands, fingers and pauldrons, once every shoulder, elbow and grip direction is settled."""
        W,P,C,cp,d,G=b['W'],b['P'],b['C'],b['cp'],b['d'],b['G'];h=s.head;Ci=C.inverted()
        W['Sword']=b['Rs'];m=s.stat
        for k in 'RL':
            i=s.side[k];sg=i['sg'];rv=p['rev'] if k=='R' else p['revL'];t=1. if k=='R' else p['two'];at=G if k=='R' else G2+d*p['lh'];H=V(hd[k]);H=(H-d*H.dot(d)).normalized()
            w=at-H*s.across-d*s.along*(1-2*rv)
            if t<1:w=K(*p['L']).lerp(w,t)
            mid,end,n,short=s.solve(S[k],w,s.l1,s.l2,V(pole[k]));s.limb(W,P,'Arm'+k,'Fore'+k,'Hand'+k,S[k],mid,end,n)
            f=(end-mid).normalized();Wf=W['Fore'+k];hold=frame(H,d)@i['hold'] if t>0 else None;e_=d if rv<.5 else -d
            if hold is not None and rv>0:hr=frame(H,-d)@i['hold'];hold=hold.slerp(hr if hold.dot(hr)>=0 else -hr,rv)
            if t<1:
                # A free hand: carried by the forearm, or shown the way its palm should face as far as a wrist allows.
                tw,fl,dv=p['wrist'];rel=Wf@Q(i['fo'],radians(tw*sg))@Q(i['hy'],radians(-fl*sg))@Q(i['hz'],radians(dv*sg))
                if p.get('aimq') is not None and p['aim']>0:
                    q=Wf.inverted()@p['aimq'];a=q@i['fo'];sw=i['fo'].rotation_difference(a);tq=sw.inverted()@q;an=2*math.atan2(tq.x*i['fo'].x+tq.y*i['fo'].y+tq.z*i['fo'].z,tq.w);an=(an+pi)%(2*pi)-pi
                    if sw.angle>radians(62):sw=Q(sw.axis,radians(62))
                    rel=rel.slerp(Wf@sw@Q(i['fo'],clamp(an,-1.5,1.5)),p['aim'])
                W['Hand'+k]=rel if t<=0 else rel.slerp(hold,t)
            else:W['Hand'+k]=hold
            P['Hand'+k]=end;Wh=W['Hand'+k]
            if k=='R':G2=end+H*s.across+d*s.along*(1-2*rv);P['Sword']=G2
            W['Elbow'+k]=W['Arm'+k].slerp(Wf,.5);P['Elbow'+k]=mid
            # The cuff turns with the hand but lies along the forearm.
            W['Cuff'+k]=(Wh@i['fo']).rotation_difference(f)@Wh;P['Cuff'+k]=end
            # Fingers: closed on the grip, or opened by so much.
            two_=lambda o:o if hasattr(o,'__len__') else (o,o);lo,op=two_(p['loose']),two_(p['open']);oo=[max(x,1.1*sin(pi*rv)) for x in lo] if k=='R' else [max(x*(1-t),y*t) for x,y in zip(op,lo)]
            for z,g_ in zip('AB',oo):
                a1=Wh@Q(i['hy'],radians(-38*g_*sg));n1='Fing%s1%s'%(z,k);n2='Fing%s2%s'%(z,k);P[n1]=end+Wh@(h[n1]-h['Hand'+k]);W[n1]=a1;P[n2]=P[n1]+a1@(h[n2]-h[n1]);W[n2]=a1@Q(i['hy'],radians(-72*g_*sg))
            g_=oo[0];n1,n2='Thumb1'+k,'Thumb2'+k;t0=(h[n2]-h[n1]).normalized();t1=(i['hx']*.42+i['hy']*.80+i['hz']*-.25).normalized();a1=Wh@Q().slerp(t0.rotation_difference(t1),clamp(g_));P[n1]=end+Wh@(h[n1]-h['Hand'+k]);W[n1]=a1;P[n2]=P[n1]+a1@(h[n2]-h[n1]);W[n2]=a1@Q().slerp(Q(t0.cross(i['hx']).normalized(),radians(26)),clamp(g_))
            s.pauldron(W,P,C,cp,S[k],k)
            # What to look at: elbow and wrist angles, forearm twist, what the arm could not reach.
            m['bend'+k].append(degrees((mid-S[k]).angle(end-mid)));m['short'+k].append(short if t>.5 or k=='R' else 0)
            if t>.5:
                nn=n.normalized();bp=(e_-f*e_.dot(f)).normalized();m['wrist'+k].append(degrees(f.angle(e_)));x=math.atan2(f.dot(nn.cross(bp)),nn.dot(bp))-i['t0'];m['twist'+k].append(degrees((x+pi)%(2*pi)-pi)*sg)
        for x in('Guard','Tip'):W[x]=b['Rs'];P[x]=P['Sword']+b['Rs']@(h[x]-h['Sword'])
        for k in 'RL':m['knee'].append(degrees((P['Shin'+k]-P['Thigh'+k]).angle(P['Foot'+k]-P['Shin'+k])));m['floor'].append(P['Knee'+k].z)
        return W,P
    def pauldron(s,W,P,C,cp,S,k):
        """It hangs from the collar by its strap: a rising arm pushes it up and over, and it never enters breast, back or collar."""
        sg=SIDE_[k];h=s.head;i=s.side[k];Ci=C.inverted();up=(Ci@W['Arm'+k])@i['up'];sw=i['up'].rotation_difference(up);q=Q().slerp(sw,.42)
        j=h['Arm'+k];strap=V((sg*.50,0,4.60));s0=Ci@(S-cp)+h['Chest'];give=(s0-j)*.5;c=strap+give+q@(j-strap);gap=s0-c
        if gap.length>.16:c=c+gap*(1-.16/gap.length)
        R=np.array(q.to_matrix());rim=s.rim*np.array((sg,1,1.));total=0
        for _ in range(4):
            x=rim@R.T+N_(c);dist,g=s.trunk(x,.012);deep=np.clip(-dist,0,None);j_=int(np.argmax(deep))
            if deep[j_]<.004 or total>.16:break
            g_=np.array((g[j_,0],g[j_,1],.55));g_/=np.linalg.norm(g_);step=min(deep[j_],.16-total);c=c+V((g_*step).tolist());total+=step
        s.stat['push'].append(total);W['Pauld'+k]=C@q;P['Pauld'+k]=cp+C@(c-h['Chest'])
    # Interpolated channels at time t (seconds).
    def sample(s,keys,t,T=None):
        out={};wrap=(lambda x:x%T) if T else (lambda x:x)
        for ch,lead in LEAD.items():
            if ch in('blade','chin','aim'):continue
            out[ch]=s.lerp(keys,wrap(t+lead),ch)
        i,w=s.seg(keys,wrap(t));a,b=keys[i][1],keys[min(i+1,len(keys)-1)][1]
        if a['aimq'] is None and b['aimq'] is None:out['aim']=0;out['aimq']=None
        else:out['aim']=a['aimw']+(b['aimw']-a['aimw'])*w;out['aimq']=a['aimq'].slerp(b['aimq'],w) if a['aimq'] is not None and b['aimq'] is not None else (a['aimq'] or b['aimq'])
        # Feet that travel between keys lift on the way.
        if not T:
            for ch in('footR','footL'):
                a_=a[ch];b_=b[ch];d=math.hypot(a_[0]-b_[0],a_[1]-b_[1])
                if d>.12 and a_[4]<.06 and b_[4]<.06:
                    x=out[ch];out[ch]=x[:4]+(x[4]+min(.24,.10+.12*d)*sin(pi*w),)
        out['F']=s.blade(keys,wrap(t+LEAD['blade']))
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
        if not hasattr(a,'__len__') and not hasattr(b,'__len__'):return a+(b-a)*w
        if not hasattr(a,'__len__'):a=(a,)*len(b)
        if not hasattr(b,'__len__'):b=(b,)*len(a)
        if ch in'GL':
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
        ks=[];prev=None;pa=None
        for n,(t,p,e) in enumerate(keys):
            p=dict(p);d=K(*p['blade'][0]).normalized();g=Q(d,radians(p.get('roll',0)))@K(*p['blade'][1]);A=frame(d,g);B=frame(d,-g)
            if prev is None or n==len(keys)-1:F=A
            else:F=A if abs(prev.dot(A))>=abs(prev.dot(B)) else B
            if prev is not None and prev.dot(F)<0:F=-F
            p['F']=F;prev=F;a=p['aim']
            # aim: which way the free palm faces, and which way its fingers point.
            if a:
                q=frame(K(*a[1]),-K(*a[0]))@s.side['L']['flat']
                if pa is not None and pa.dot(q)<0:q=-q
                p['aimq']=pa=q;p['aimw']=1.
            else:p['aimq']=None;p['aimw']=0.
            ks.append((t,p,e))
        return ks
    def nudge(s,name,p,t):
        """Small detours of grip and blade between the keys, where the straight way would ask too much of a wrist (ease.py finds them)."""
        for at,half,turn,move in s.nudges.get(name,()):
            if abs(t-at)>=half:continue
            w=cos((t-at)/half*pi/2)**2;v=K(*turn);a=v.length
            if a:p['F']=Q(v/a,radians(a*w))@p['F']
            p['G']=tuple(x+y*w for x,y in zip(p['G'],move))
        return p
    def run(s,name,keys,loop=False,travel=None,wind=0,cape=True):
        """travel(t) -> (r,f) metres the game moves him by; feet are authored in the ground's frame, the rest in his own.
        Loops are authored in place (feet slide back under him); travel only drags the cloth."""
        if callable(keys):
            N=max(2,round(loop*FPS));keys=[(i*loop/N,keys(i/N),'lin') for i in range(N+1)]
        ks=s.prepare(keys);T=ks[-1][0];n=max(2,round(T*FPS));poses=[]
        for i in range(n+1):
            t=i*T/n;p=s.nudge(name,s.sample(ks,t%T if loop else t,T if loop else None),t)
            if travel and not loop:
                r,f=travel(t)
                for ch in('footR','footL'):x=p[ch];p[ch]=(x[0]-r,x[1]-f)+tuple(x[2:])
            poses.append(p)
        s.stat={k:[] for k in('bendR','bendL','shortR','shortL','wristR','wristL','twistR','twistL','knee','floor','push')}
        full=(s.l1+s.l2)*.985;both=[s.lean(p,full) for p in poses];poses=[dict(x[1]) for x in both];bodies=[s.clear(x[0],p) for x,p in zip(both,poses)];S={'R':[],'L':[]};rows={'R':[],'L':[]}
        for b,p in zip(bodies,poses):
            S['R'].append(s.shoulder(b,'R',b['G'],full+.15));at=(b['G']+b['d']*p['lh']) if p['two']>0 else None;w=K(*p['L']) if at is None else K(*p['L']).lerp(at,p['two']);S['L'].append(s.shoulder(b,'L',w,full+.15*p['two']))
        for k in 'RL':
            sh=np.array([N_(x) for x in S[k]]);rel=np.array([N_(b['C'].inverted()@(x-b['cp'])) for b,x in zip(bodies,S[k])]);L=np.linalg.norm(rel,axis=1,keepdims=True)
            rel=s.even(rel,loop,3)*L;S[k]=[b['cp']+b['C']@V(x.tolist()) for b,x in zip(bodies,rel)]
            rows[k]=[s.ring(b,p,k,x,1. if k=='R' else p['two']) for b,p,x in zip(bodies,poses,S[k])]
        s.logs=[];got={k:s.choose(rows[k],loop) for k in 'RL'};poles={k:s.even(got[k][0],loop) for k in 'RL'};hds={k:s.even(got[k][1],loop) for k in 'RL'}
        s.cost={k:got[k][2] for k in 'RL'}
        if s.why:
            for k,l in zip('RL',s.logs):
                c=s.cost[k];i=0
                while i<len(c):
                    if c[i]>4:
                        j=i
                        while j+1<len(c) and c[j+1]>4:j+=1
                        m=i+int(np.argmax(c[i:j+1]));s.report.append('   %s %s %.2f-%.2f worst %.2f: elbow at %d, '%(name,k,i/FPS,j/FPS,m/FPS,l[m][0])+', '.join('%s %.1f'%(a,v) for a,v in l[m][1].items() if v>.3));i=j
                    i+=1
        sol=[s.dress(b,p,{k:S[k][i] for k in 'RL'},{k:poles[k][i].tolist() for k in 'RL'},{k:hds[k][i].tolist() for k in 'RL'}) for i,(b,p) in enumerate(zip(bodies,poses))]
        if cape:s.cloth(sol,poses,T,n,loop,travel,wind)
        q=s.stat;rng=lambda k:'%4d..%-4d'%(min(q[k]),max(q[k])) if q[k] else '    -     ';when=lambda k:'%.2f@%.2f'%(max(q[k]),q[k].index(max(q[k]))/FPS)
        s.numbers[name]=dict(q);low=min(P['Tip'].z for W,P in sol)
        s.report.append(f"{name:14s}{T:5.2f}s elbow {max(q['bendR']):3.0f}/{max(q['bendL']):3.0f} wristR {rng('wristR')} twistR {rng('twistR')} wristL {rng('wristL')} twistL {rng('twistL')} short {when('shortR')} {when('shortL')} knee {max(q['knee']):3.0f} low {min(q['floor']):.2f} tip {low:.2f} pauldron {max(q['push']):.2f} cost {s.cost['R'].max():.1f}@{s.cost['R'].argmax()/FPS:.2f} {s.cost['L'].max():.1f}@{s.cost['L'].argmax()/FPS:.2f}")
        return sol,T
    # The mantle: three links on springs, dragged by the body, kept behind it and off the floor.
    def cloth(s,sol,poses,T,n,loop,travel,wind):
        h=s.head;dt=1/FPS;L=s.capelen;d1,d2=h['Mantle2']-h['Mantle'],h['Mantle3']-h['Mantle2'];d3=V((0,.16,-1.14))
        def off(i):
            if not travel:return V((0,0,0))
            r,f=travel(i*T/n);return K(r,f,0)
        def anchors(i):
            W,P=sol[i];return P['Mantle']+off(i),W['Chest'],W['Root'],P['Root']+off(i)
        a,C,R,H=anchors(0);rest=[C@d1,d2,d3]
        pts=[a+rest[0]];pts.append(pts[0]+rest[1]);pts.append(pts[1]+rest[2].normalized()*L[2])
        old=[x.copy() for x in pts];passes=4 if loop else 1;out=[];settle=60
        seq=[(0,False)]*settle+[(i,q==passes-1) for q in range(passes) for i in range(0 if q==0 else 1,n+1)]
        if passes>1:out=[None]*(n+1)
        total=off(n) if loop else V((0,0,0));lap=V((0,0,0));last=-1;clock=0
        for i,rec in seq:
            if loop and i<last:lap=lap+total
            last=i;clock+=dt
            a,C,R,H=anchors(i);a=a+lap;H=H+lap
            back=R@V((0,1,0));back.z=0;back.normalize();side=V((0,0,1)).cross(back)
            w=wind if not callable(wind) else wind(i*T/n);w_=w if loop else w*.4
            gust=(back*(3.2+1.6*sin(clock*2*pi/T*3 if loop else clock*7))+V((0,0,3.4+2*sin(clock*2*pi/T*2 if loop else clock*5))))*w
            for k in range(3):
                x=pts[k];v=(x-old[k])*.90;old[k]=x.copy();pts[k]=x+v+(V((0,0,-11))+gust*(1+k*.7))*dt*dt
            seat=poses[i]['seat']
            for _ in range(8):
                prev=a
                for k in range(3):
                    d=pts[k]-prev;pts[k]=prev+d.normalized()*L[k]
                    # Behind the back and legs, above the floor. Measured from the spine at that height, so a bowed king's mantle still falls.
                    w=clamp((pts[k].z-H.z)/max(.2,a.z-H.z));q=pts[k]-H.lerp(a,w);need=[.62,.72,.66][k]*(1-.4*w);b=q.dot(back)
                    if seat>.5 and b>.80:pts[k]-=back*(b-.80)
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
            if rec or passes==1:
                row=[(p-lap-off(i)) for p in pts]
                if passes>1:out[i]=row
                else:out.append(row)
        if passes>1:
            out[0]=out[0] or out[n]
            m=max(3,n//4)
            for j in range(m+1):
                w=smooth(j/m);i=n-m+j;out[i]=[p.lerp(q,w) for p,q in zip(out[i],out[0])]
        else:out=out[-(n+1):]
        for (W,P),row in zip(sol,out):
            prev=P['Mantle'];C=W['Chest'];R=W['Root'];x=C@V((1,0,0))
            for k,(b,d0) in enumerate(zip(('Mantle','Mantle2','Mantle3'),(d1,d2,d3))):
                d=(row[k]-prev).normalized();xx=x.lerp(R@V((1,0,0)),k*.4)
                W[b]=frame(d,xx)@frame(d0,V((1,0,0))).inverted();P[b]=prev;prev=prev+d*L[k]
    def local(s,W,P):
        """Each bone's own location and rotation for one frame, as Blender keys them."""
        mats={};out={}
        for b in s.order:
            m=(W[b].to_matrix()@s.rest[b].to_3x3()).to_4x4();m.translation=P[b];mats[b]=m
        for b in s.order:
            par=s.par[b];basis=(s.rest[b].inverted()@mats[b]) if not par else ((mats[par]@s.rest[par].inverted()@s.rest[b]).inverted()@mats[b])
            loc,q,_=basis.decompose();last=s.last.get(b)
            if last is not None and last.dot(q)<0:q=-q
            s.last[b]=q.copy();out[b]=(loc,q)
        return out
    def show(s,W,P):
        for b,(loc,q) in s.local(W,P).items():
            pb=s.arm.pose.bones[b];pb.location=loc;pb.rotation_quaternion=q
    def bake(s,name,sol):
        """One action, a key on every frame, written straight into its curves."""
        s.last={};n=len(sol);rows=[s.local(W,P) for W,P in sol];act=bpy.data.actions.new(name);act.use_fake_user=True
        slot=act.slots.new('OBJECT',s.arm.name);bag=act.layers.new('Layer').strips.new(type='KEYFRAME').channelbag(slot,ensure=True)
        t=np.arange(1,n+1,dtype=np.float32)
        for b in s.order:
            L=np.array([r[b][0][:] for r in rows],np.float32);R=np.array([r[b][1][:] for r in rows],np.float32)
            for path,data in(('location',L),('rotation_quaternion',R)):
                for c in range(data.shape[1]):
                    f=bag.fcurves.new('pose.bones["%s"].%s'%(b,path),index=c);f.keyframe_points.add(n);co=np.empty(n*2,np.float32);co[0::2]=t;co[1::2]=data[:,c];f.keyframe_points.foreach_set('co',co)
                    f.keyframe_points.foreach_set('interpolation',np.ones(n,np.int32));f.update()
        s.arm.animation_data_create();s.arm.animation_data.action=act;s.arm.animation_data.action_slot=slot
        return act
