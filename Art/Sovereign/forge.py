# The armourer's bench: how every plate of the Sovereign is made.
# A plate is never drawn on its own. It is a piece cut out of a surface (the torso, a limb, the helm), lifted a known
# distance off it, given thickness, a turned edge and, where it is gilded, a border swept along its own outline on the same
# surface. So neighbours that share a surface overlap by a chosen amount and cannot run through one another, and a border
# cannot leave its plate. Units are metres; the king faces -Y, his left is +X, up is +Z.
import bpy, math, sys, json
import numpy as np
from mathutils import geometry, Vector
PI=math.pi
A=np.array

# ---------------------------------------------------------------- small numbers
def unit(v,axis=-1):
    n=np.linalg.norm(v,axis=axis,keepdims=True);return v/np.maximum(n,1e-12)
def smooth(x):x=np.clip(x,0,1);return x*x*(3-2*x)
def mix(a,b,t):return a+(b-a)*t
def curve(xs,ys):
    """A monotone cubic through the points: no overshoot, flat outside."""
    x=A(xs,float);y=A(ys,float)
    if x[0]>x[-1]:x=x[::-1];y=y[::-1]
    h=np.diff(x);d=np.diff(y)/h;m=np.zeros(len(x))
    for i in range(1,len(x)-1):
        if d[i-1]*d[i]>0:
            a=2*h[i]+h[i-1];b=h[i]+2*h[i-1];m[i]=(a+b)/(a/d[i-1]+b/d[i])
    m[0]=d[0];m[-1]=d[-1]
    if len(x)>2:
        m[0]=((2*h[0]+h[1])*d[0]-h[0]*d[1])/(h[0]+h[1]);m[-1]=((2*h[-1]+h[-2])*d[-1]-h[-1]*d[-2])/(h[-1]+h[-2])
        for i,k in((0,0),(-1,-1)):
            if m[i]*d[k]<=0:m[i]=0
            elif abs(m[i])>3*abs(d[k]):m[i]=3*d[k]
    def f(q):
        q=np.clip(np.asarray(q,float),x[0],x[-1]);i=np.clip(np.searchsorted(x,q,side='right')-1,0,len(x)-2)
        t=(q-x[i])/h[i];t2=t*t;t3=t2*t
        return (2*t3-3*t2+1)*y[i]+(t3-2*t2+t)*h[i]*m[i]+(-2*t3+3*t2)*y[i+1]+(t3-t2)*h[i]*m[i+1]
    return f
def const(c):return lambda q:np.full(np.shape(q),float(c))
def spline(points,closed=False,n=200,tension=.5,corners=()):
    """A smooth line through points (any dimension), evenly spaced along its length. Indices in corners stay sharp."""
    p=A(points,float);N=len(p);out=[]
    rng=N if closed else N-1
    for i in range(rng):
        a=p[(i-1)%N] if closed or i>0 else p[0]*2-p[1];b=p[i];c=p[(i+1)%N];e=p[(i+2)%N] if closed or i+2<N else p[-1]*2-p[-2]
        if i in corners:a=b*2-c
        if (i+1)%N in corners:e=c*2-b
        # Centripetal knots keep the line from looping where points bunch.
        d1,d2,d3=[max(1e-6,np.linalg.norm(q)**tension) for q in(b-a,c-b,e-c)]
        m1=(c-b)-(c-a)*(d2/(d1+d2))+(b-a)*(d2/d1);m2=(c-b)-(e-b)*(d2/(d2+d3))+(e-c)*(d2/d3)
        t=np.linspace(0,1,40,endpoint=False)[:,None]
        out.append((2*t**3-3*t**2+1)*b+(t**3-2*t**2+t)*m1+(-2*t**3+3*t**2)*c+(t**3-t**2)*m2)
    q=np.concatenate(out+[p[:1] if closed else p[-1:]])
    return resample(q,n)
def resample(q,n,keep=()):
    L=np.concatenate([[0],np.cumsum(np.linalg.norm(np.diff(q,axis=0),axis=1))])
    s=np.linspace(0,L[-1],n)
    return np.stack([np.interp(s,L,q[:,k]) for k in range(q.shape[1])],1)
def along(q):
    """A polyline as a function of its share of length."""
    q=A(q,float);L=np.concatenate([[0],np.cumsum(np.linalg.norm(np.diff(q,axis=0),axis=1))]);L/=L[-1]
    return lambda t:np.stack([np.interp(t,L,q[:,k]) for k in range(q.shape[1])],-1)
def knots(n,edge=.0,a=0,b=1):
    """n even steps with one more line close inside each end, so a turned edge does not bend the plate's shading."""
    t=np.linspace(0,1,n)
    if edge>0:t=np.unique(np.concatenate([t,[edge,1-edge]]))
    return a+(b-a)*t

# ---------------------------------------------------------------- surfaces
class Surface:
    """pt(u,v) -> points. n(u,v) points away from the body."""
    sgn=1
    def d(s,u,v,e=1e-4):
        return (s.pt(u+e,v)-s.pt(u-e,v))/(2*e),(s.pt(u,v+e)-s.pt(u,v-e))/(2*e)
    def n(s,u,v):
        a,b=s.d(u,v);return unit(np.cross(a,b))*s.sgn
    def face(s,u,v,out):
        """Settle which way is out from one sample point and a direction that leaves the body there."""
        s.sgn=1;k=s.n(A([float(u)]),A([float(v)]))[0]
        s.sgn=1 if np.dot(k,A(out,float))>0 else -1;return s
    def slide(s,u,v,way,dist,steps=3):
        """Walk dist metres along the surface from (u,v), first in the direction of the 3D vector way."""
        u=np.asarray(u,float).copy();v=np.asarray(v,float).copy();way=unit(way);k=np.asarray(dist,float)/steps
        for _ in range(steps):
            a,b=s.d(u,v);n=unit(np.cross(a,b));w=unit(way-n*np.sum(way*n,-1,keepdims=True))
            aa=np.sum(a*a,-1);bb=np.sum(b*b,-1);ab=np.sum(a*b,-1);wa=np.sum(w*a,-1);wb=np.sum(w*b,-1);D=np.maximum(aa*bb-ab*ab,1e-12)
            u=u+(wa*bb-wb*ab)/D*k;v=v+(wb*aa-wa*ab)/D*k;way=w
        return u,v
class Tube(Surface):
    """A limb or a trunk. v runs in metres from A towards B, u round it (0 = front, + towards his left at the front of an
    upright trunk). w, f, b: half width, depth in front, depth behind, each a function of v. ridge: how far the front
    comes to a keel, and how wide that keel is. pw: 2 round, more is squarer."""
    def __init__(s,a,b,front=(0,-1,0),w=None,f=None,bk=None,pw=2.2,ridge=None,span=.5,ox=None,oy=None,bridge=None):
        s.A=A(a,float);s.B=A(b,float);s.ax=unit(s.B-s.A);s.L=float(np.linalg.norm(s.B-s.A))
        fr=A(front,float);s.fr=unit(fr-s.ax*np.dot(fr,s.ax));s.side=np.cross(s.ax,s.fr)
        if s.ax[2]>0:s.side=-s.side
        s.w=w;s.f=f;s.b=bk or f;s.p=pw;s.ridge=ridge;s.span=span;s.ox=ox;s.oy=oy;s.bridge=bridge
        s.side=-s.side if np.dot(s.side,(1,0,0))<0 else s.side
        s.face(0,s.L*.5,s.fr)
    def pt(s,u,v):
        u=np.asarray(u,float);v=np.asarray(v,float);c=np.cos(u);n=np.sin(u);w=s.w(v);q=2/s.p
        x=w*np.sign(n)*np.abs(n)**q;y=np.where(c>0,s.f(v),s.b(v))*np.sign(c)*np.abs(c)**q
        if s.ridge is not None:
            k=np.clip(1-(np.sqrt(x*x+.016**2)-.016)/(w*s.span),0,1);y=y+np.where(c>0,s.ridge(v)*(k**1.7*.6+k*.4),0)
        if s.bridge is not None:
            k=np.clip(1-np.abs(x)/(w*s.span),0,1);y=y-np.where(c<0,s.bridge(v)*(k**1.7*.6+k*.4),0)
        if s.ox is not None:x=x+s.ox(v)
        if s.oy is not None:y=y+s.oy(v)
        return s.A+s.ax*v[...,None]+s.side*x[...,None]+s.fr*y[...,None]
class Shift(Surface):
    """The same surface, lifted: what lies over another plate is cut from the plate's own shape."""
    def __init__(s,base,h):s.base=base;s.h=h if callable(h) else (lambda u,v:np.full(np.shape(u),float(h)));s.sgn=1;s.settle()
    def pt(s,u,v):return s.base.pt(u,v)+s.base.n(u,v)*s.h(u,v)[...,None]
    def settle(s):s.sgn=s.base.sgn
class Func(Surface):
    def __init__(s,f,at,out):s.pt=f;s.face(at[0],at[1],out)

# ---------------------------------------------------------------- what is made
MATS=['Steel','Dark','Gold','Mail','Leather','Cloth','Visor','Gem','Gaze','Blade','Lining','Fracture','Fire']
class Piece:
    """Everything that ends up in one mesh."""
    def __init__(s,name):
        s.name=name;s.V=[];s.F=[];s.UV=[];s.M=[];s.C=[];s.W=[];s.N=0;s.S=[];s.G=[];s.group=0;s.kind={}
    def verts(s,P,bone,wear=0,dirt=0):
        P=np.asarray(P,float).reshape(-1,3);n=len(P);i=np.arange(s.N,s.N+n);s.N+=n;s.V.append(P)
        c=np.zeros((n,3));c[:,0]=np.broadcast_to(np.asarray(wear,float).reshape(-1) if np.ndim(wear) else wear,n);c[:,2]=np.broadcast_to(np.asarray(dirt,float).reshape(-1) if np.ndim(dirt) else dirt,n);c[:,1]=1;s.C.append(c)
        if callable(bone):w={k:np.broadcast_to(np.asarray(x,float),n).copy() for k,x in bone(P).items()}
        elif isinstance(bone,dict):w={k:np.full(n,float(x)) for k,x in bone.items()}
        else:w={bone:np.ones(n)}
        s.W.append((i[0] if n else 0,n,w));s.G.append(np.full(n,s.group));return i
    def faces(s,F,UV,mat,sharp=False):
        F=np.asarray(F,int).reshape(-1,4);s.F.append(F);s.UV.append(np.asarray(UV,float).reshape(-1,4,2));s.M.append(np.full(len(F),MATS.index(mat)));s.S.append(np.full(len(F),sharp))
    def tris(s,T,UV,mat,sharp=False):
        T=np.asarray(T,int).reshape(-1,3);UV=np.asarray(UV,float).reshape(-1,3,2)
        s.faces(np.concatenate([T,np.full((len(T),1),-1)],1),np.concatenate([UV,UV[:,:1]],1),mat,sharp)
    def new(s):
        # Which plate this is, for the clipping audit: what made it, and where from.
        s.group+=1;f=sys._getframe(1);s.kind[s.group]=f.f_code.co_name+' '+f.f_back.f_code.co_name+':'+str(f.f_back.f_lineno);return s.group
    # A sheet of points (rows t, columns s) into quads. close: the last column meets the first.
    def sheet(s,I,uv,mat,close=False,flip=False,skip=None,sharp=False):
        nt,ns=I.shape;js=np.arange(ns if close else ns-1);it=np.arange(nt-1);J,K=np.meshgrid(js,it);J=J.ravel();K=K.ravel();J1=(J+1)%ns
        if skip is not None:
            k=~skip(K,J);J=J[k];K=K[k];J1=J1[k]
        F=np.stack([I[K,J],I[K,J1],I[K+1,J1],I[K+1,J]],1)
        uvx=uv if not close else np.concatenate([uv,uv[:,:1]+np.stack([close_len(uv),np.zeros(nt)],-1)[:,None]],1)
        U=np.stack([uvx[K,J],uvx[K,J+1],uvx[K+1,J+1],uvx[K+1,J]],1)
        if flip:F=F[:,::-1];U=U[:,::-1]
        s.faces(F,U,mat,sharp);return F
def close_len(uv):
    d=np.linalg.norm(np.diff(uv,axis=1),axis=2);return d.mean(1)*(uv.shape[1])
def metric(P,close=False):
    """Texture coordinates in metres for a sheet of points: straight, even, no stretch along the rows."""
    nt,ns=P.shape[:2]
    du=np.linalg.norm(np.diff(P,axis=1),axis=2).mean(0);dv=np.linalg.norm(np.diff(P,axis=0),axis=2).mean(1)
    U=np.concatenate([[0],np.cumsum(du)]);W=np.concatenate([[0],np.cumsum(dv)])
    return np.stack(np.meshgrid(U-U[-1]/2,W),-1)

def coons(bottom,top,left,right):
    """Fill the outline made by four lines in the surface's own (u,v): bottom and top run left to right, left and right run
    bottom to top. Each is a function of its share of length."""
    def f(s,t):
        s=np.asarray(s,float);t=np.asarray(t,float);B=bottom(s);T=top(s);L=left(t);R=right(t);S=s[...,None];Q=t[...,None]
        c00=bottom(A(0.));c10=bottom(A(1.));c01=top(A(0.));c11=top(A(1.))
        return (1-Q)*B+Q*T+(1-S)*L+S*R-((1-S)*(1-Q)*c00+S*(1-Q)*c10+(1-S)*Q*c01+S*Q*c11)
    return f
def rect(u0,u1,v0,v1,round_=0):
    """A plain field of the surface. u0,u1 may bend with v (functions of t), v0,v1 with u (functions of s)."""
    fu0,fu1,fv0,fv1=[x if callable(x) else const(x) for x in(u0,u1,v0,v1)]
    def f(s,t):
        s=np.asarray(s,float);t=np.asarray(t,float)
        if round_:
            # The four corners are eased off so the outline is one smooth line.
            a=2*s-1;b=2*t-1;k=round_;a,b=a*np.sqrt(1-k*b*b/2),b*np.sqrt(1-k*a*a/2);s=(a+1)/2;t=(b+1)/2
        return np.stack([mix(fu0(t),fu1(t),s),mix(fv0(s),fv1(s),t)],-1)
    return f

# How an edge is finished: steps (out from the edge, up off the face) from the face to the underside.
def turned(thick,r=.007):
    """A filed edge: rounded over, straight down the thickness."""
    q=[(r*math.sin(a),-r+r*math.cos(a)) for a in(.75,PI/2)]
    return q+[(r*.8,-thick)]
def plain(thick):
    """Under a border: just the thickness."""
    return [(.003,-.002),(.003,-thick)]
def rolled(thick,r=.013):
    """A rolled edge: the plate's rim turned outward over a wire, as an armourer stops an edge from cutting."""
    return [(r*.25,r*.10),(r*.6,r*.55)]+[(r*(1.35+.95*math.cos(a)),r*(.20+.95*math.sin(a))) for a in(1.9,.7,-.5,-1.5)]+[(r*.5,-thick)]
def band(w,h=.012,r=.013,groove=True):
    """The section of a gilded border: from inside the plate (first) out over its edge and under it. (inset, height)."""
    q=[(w+.003,-.004),(w,h*.55),(w-.006,h)]
    if groove and w>.03:q+=[(w*.72,h*1.02),(w*.655,h*.55),(w*.59,h*1.02)]
    q+=[(r*1.15,h*1.0),(r*.45,h+r*.58),(-r*.62,h+r*.42),(-r*1.02,h*.2),(-r*.35,-r*1.0)]
    return q

class Plate:
    """What plate() hands back, so that borders, rivets and ribs can find their way on it."""
    pass
def plate(m,S,dom,ns=24,nt=16,lift=0,thick=.02,edge=None,lip=.05,mat='Steel',bone='Chest',close=False,edges=.03,wear=.0,dirt=0,uvshift=(0,0),ks=None,kt=None,skip=None,inner=True,ends=('b','t'),under='Dark'):
    """Cut a plate. dom(s,t) -> (u,v). close: it goes all the way round (then only its top and bottom are edges)."""
    m.new()
    s=np.linspace(0,1,ns,endpoint=False) if close else (ks if ks is not None else knots(ns,edges));t=kt if kt is not None else knots(nt,edges)
    G,T=np.meshgrid(s,t);D=dom(G,T);u=D[...,0];v=D[...,1]
    P0=S.pt(u,v);N=S.n(u,v);P=P0+N*lift
    uv=metric(P)+A(uvshift)
    I=m.verts(P,bone,wear,dirt).reshape(u.shape)
    a=P[1,1]-P[0,0] if not close else None
    mid=(len(t)//2,len(s)//2);q=np.cross(P[mid[0],mid[1]+1]-P[mid],P[mid[0]+1,mid[1]]-P[mid]);flip=np.dot(q,N[mid])<0
    m.sheet(I,uv,mat,close,flip,skip)
    out=Plate();out.S=S;out.lift=lift;out.u=u;out.v=v;out.P=P;out.N=N;out.I=I;out.close=close;out.loops=[];out.bone=bone;out.m=m;out.thick=thick;out.group=m.group
    edge=edge if edge is not None else turned(thick)
    def loop(ix,uvl,name):
        """ix: grid indices (rows, cols) of one closed or open run of edge."""
        out.loops.append(Loop(S,u[ix],v[ix],lift,True))
    nr,nc=u.shape
    if close:
        runs=[(np.zeros(nc,int),np.arange(nc),'b'),(np.full(nc,nr-1),np.arange(nc),'t')]
    else:
        r=np.concatenate([np.zeros(nc-1,int),np.arange(nr-1),np.full(nc-1,nr-1),np.arange(nr-1,0,-1)])
        c=np.concatenate([np.arange(nc-1),np.full(nr-1,nc-1),np.arange(nc-1,0,-1),np.zeros(nr-1,int)])
        runs=[(r,c,'all')]
    for r,c,name in runs:
        if close and name not in ends:continue
        L=Loop(S,u[r,c],v[r,c],lift,True);L.away(P[np.clip(r,1,nr-2),c if close else np.clip(c,1,nc-2)])
        out.loops.append(L)
        ring=[I[r,c]];w0=.75
        for k,(d,h) in enumerate(edge):
            ring.append(m.verts(L.at(-d,h),bone,w0,dirt))
        if inner:
            ring.append(m.verts(L.at(lip,-thick),bone,0,dirt))
        R=np.stack(ring);U=np.concatenate([[0],np.cumsum(np.linalg.norm(np.diff(L.P,axis=0),axis=1))])
        prof=np.concatenate([[(0,0)],edge,[(-lip,-thick)] if inner else np.zeros((0,2))]);Vv=np.concatenate([[0],np.cumsum(np.linalg.norm(np.diff(prof,axis=0),axis=1))])
        g=np.stack(np.meshgrid(U,Vv),-1)
        n_out=len(edge)+1
        fl=L.ccw>0
        m.sheet(R[:n_out],g[:n_out],mat,True,fl)
        if inner:m.sheet(R[n_out-1:],g[n_out-1:],under,True,fl)
    return out
class Loop:
    """A line on a surface, with the way out of the plate, at every point of it."""
    def __init__(s,S,u,v,lift,closed):
        s.S=S;s.u=u;s.v=v;s.lift=lift;s.closed=closed;s.P=S.pt(u,v);s.N=S.n(u,v)
        P=s.P
        if closed:t=np.roll(P,-1,0)-np.roll(P,1,0)
        else:t=np.gradient(P,axis=0)
        s.T=unit(t);s.X=unit(np.cross(s.T,s.N));s.ccw=1
        # Round a corner the border keeps its width.
        a=unit(P-np.roll(P,1,0));b=unit(np.roll(P,-1,0)-P);c=np.sum(a*b,-1);s.M=1/np.sqrt(np.clip((1+c)/2,.30,1))
        if not closed:s.M[0]=s.M[-1]=1
    def away(s,inside):
        """X must leave the plate: inside are points a little within it."""
        if np.sum(np.sum((s.P-inside)*s.X,-1))<0:s.X=-s.X;s.ccw=-1
        # Smoothed, so that corners turn instead of folding.
        return s
    def knit(s,u,v):
        """Where the line turns tighter than the inset, the inner line would cross itself: those points become one corner."""
        n=len(u);u=u.copy();v=v.copy();tag=np.arange(n);d0=np.roll(s.P,-1,0)-s.P;last=n if s.closed else n-1
        for _ in range(14):
            Q=s.S.pt(u,v);d=np.roll(Q,-1,0)-Q;bad=[i for i in range(last) if np.dot(d[i],d0[i])<-1e-12 and tag[i]!=tag[(i+1)%n]]
            if not bad:break
            for i in bad:
                j=(i+1)%n;g=(tag==tag[i])|(tag==tag[j]);k=np.nonzero(g)[0]
                # Angles that wrap round the body are averaged as steps from the first.
                du=(u[k]-u[i]+PI)%(2*PI)-PI if np.ptp(u[k])>PI else u[k]-u[i]
                u[k]=u[i]+du.mean();v[k]=v[k].mean();tag[k]=tag[i]
        return u,v
    def soften(s,k=1):
        for _ in range(k):
            if s.closed:s.X=unit(np.roll(s.X,1,0)+2*s.X+np.roll(s.X,-1,0))
        return s
    def at(s,inset,height):
        """Points inset metres inside the line (negative: outside it) and height above the plate's face."""
        inset=np.asarray(inset,float)
        if np.ndim(inset)==0 and inset<=0:return s.P+s.X*(-inset*s.M)[:,None]+s.N*(s.lift+height)
        u,v=s.S.slide(s.u,s.v,-s.X,np.broadcast_to(inset,s.u.shape)*s.M);u,v=s.knit(u,v)
        return s.S.pt(u,v)+s.S.n(u,v)*(s.lift+np.broadcast_to(np.asarray(height,float),s.u.shape))[...,None]
def part_of(L,a,b,n=None):
    """Part of a loop, by share of its length (a may be negative: it runs through the start)."""
    k=len(L.u);per=np.concatenate([[0],np.cumsum(np.linalg.norm(np.diff(np.concatenate([L.P,L.P[:1]]),axis=0),axis=1))]);tot=per[-1];per/=tot
    u=np.concatenate([L.u,L.u[:1]]);v=np.concatenate([L.v,L.v[:1]]);X=np.concatenate([L.X,L.X[:1]])
    q=np.linspace(a,b,n or max(8,int(k*(b-a)*1.2)))%1.0
    M=Loop(L.S,np.interp(q,per,u),np.interp(q,per,v),L.lift,False)
    X=np.stack([np.interp(q,per,X[:,i]) for i in range(3)],1)
    if np.sum(X*M.X)<0:M.X=-M.X;M.ccw=-1
    return M

def border(m,L,w=.05,h=.012,r=.013,bone=None,mat='Gold',section=None,tile=.30,row=(0,.25),wear=.0,taper=0,groove=True):
    """A gilded border along a loop. row: the strip of the trim sheet it is engraved from."""
    m.new();q=section or band(w,h,r,groove);n=len(L.u);k=np.ones(n)
    if taper and not L.closed:
        s=np.linspace(0,1,n);k=np.clip(np.minimum(s,1-s)/taper,0,1)**.6
    rings=[];wr=[]
    for d,z in q:
        dd=d*(k if d>0 else 1);rings.append(m.verts(L.at(dd if np.ndim(dd) and taper else d,z*(k if taper else 1)),bone or 'Chest',.55 if d<=r*1.05 else (.35 if z>h*.95 else 0),0))
    R=np.stack(rings)
    P=np.concatenate([L.P,L.P[:1]]) if L.closed else L.P
    U=np.concatenate([[0],np.cumsum(np.linalg.norm(np.diff(P,axis=0),axis=1))]);tot=U[-1];reps=max(1,round(tot/tile)) if L.closed else tot/tile
    U=U/tot*reps
    prof=A(q);V=np.concatenate([[0],np.cumsum(np.linalg.norm(np.diff(prof,axis=0),axis=1))])
    face=np.searchsorted(-prof[:,0],-r*1.05);V=np.clip(V/max(1e-6,V[min(face,len(V)-1)]),0,1);V=row[0]+(row[1]-row[0])*(.04+.92*V)
    if L.closed:
        uv=np.stack(np.meshgrid(U,V),-1);nt=len(q);J,K=np.meshgrid(np.arange(n),np.arange(nt-1));J=J.ravel();K=K.ravel();J1=(J+1)%n
        F=np.stack([R[K,J],R[K,J1],R[K+1,J1],R[K+1,J]],1);UVq=np.stack([uv[K,J],uv[K,J+1],uv[K+1,J+1],uv[K+1,J]],1)
        if L.ccw<0:F=F[:,::-1];UVq=UVq[:,::-1]
        # From the inside of the plate outwards the section climbs: its face looks along N.
        F=F[:,::-1];UVq=UVq[:,::-1];m.faces(orient(m,F,L),flipuv(m,F,UVq,L),mat)
    else:
        uv=np.stack(np.meshgrid(U,V),-1);J,K=np.meshgrid(np.arange(n-1),np.arange(len(q)-1));J=J.ravel();K=K.ravel()
        F=np.stack([R[K,J],R[K,J+1],R[K+1,J+1],R[K+1,J]],1);UVq=np.stack([uv[K,J],uv[K,J+1],uv[K+1,J+1],uv[K+1,J]],1)
        m.faces(orient(m,F,L),flipuv(m,F,UVq,L),mat)
        for e,o in((0,0),(-1,1)):cap(m,R[:,e],L.T[e]*(-1 if e==0 else 1),mat)
def _wrong(m,F,L):
    """Do these faces look into the plate? Judged on the quads that lie on its face."""
    V=np.concatenate(m.V);q=np.cross(V[F[:,1]]-V[F[:,0]],V[F[:,3]]-V[F[:,0]]);c=V[F].mean(1)
    i=np.linalg.norm(c[:,None,:]-L.P[None,::max(1,len(L.P)//24)],axis=2).argmin(1)*max(1,len(L.P)//24)
    return np.sum(q*L.N[i])<0
def orient(m,F,L):return F[:,::-1] if _wrong(m,F,L) else F
def flipuv(m,F,U,L):return U[:,::-1] if _wrong(m,F,L) else U
def cap(m,ring,out,mat):
    """Close the open end of a swept section."""
    V=np.concatenate(m.V)[ring];n=len(ring);T=[(ring[0],ring[i],ring[i+1]) for i in range(1,n-1)]
    q=sum(np.cross(V[i]-V[0],V[i+1]-V[0]) for i in range(1,n-1))
    if np.dot(q,out)<0:T=[t[::-1] for t in T]
    m.tris(T,np.zeros((len(T),3,2)),mat)

def rib(m,S,uv,w,h,lift=0,bone='Chest',mat='Steel',section=None,taper=.25,wear=.35,tile=.3,row=(.5,.75)):
    """A raised line that follows the surface: flutes, stop-ribs, gilded tracery. uv: (n,2) points in the surface's own terms."""
    m.new();uv=np.asarray(uv,float);n=len(uv);u,v=uv[:,0],uv[:,1];P=S.pt(u,v);T=unit(np.gradient(P,axis=0));N=S.n(u,v);X=unit(np.cross(T,N))
    s=np.linspace(0,1,n);k=np.ones(n) if not taper else np.clip(np.minimum(s,1-s)/taper,0.02,1)**.7
    q=section or [(-1,-.25),(-.8,.35),(-.45,.85),(0,1),(.45,.85),(.8,.35),(1,-.25)]
    R=[]
    for a,z in q:
        uu,vv=S.slide(u,v,X,a*w*.5*k,2);R.append(m.verts(S.pt(uu,vv)+S.n(uu,vv)*(lift+z*h*np.maximum(k,.15))[:,None],bone,wear*max(0,z),0))
    R=np.stack(R);L=np.concatenate([[0],np.cumsum(np.linalg.norm(np.diff(P,axis=0),axis=1))])/tile;V=np.linspace(row[0],row[1],len(q))
    g=np.stack(np.meshgrid(L,V),-1);J,K=np.meshgrid(np.arange(n-1),np.arange(len(q)-1));J=J.ravel();K=K.ravel()
    F=np.stack([R[K,J],R[K,J+1],R[K+1,J+1],R[K+1,J]],1);U=np.stack([g[K,J],g[K,J+1],g[K+1,J+1],g[K+1,J]],1)
    W=np.concatenate(m.V);qn=np.cross(W[F[:,1]]-W[F[:,0]],W[F[:,3]]-W[F[:,0]])
    if np.sum(qn*N[np.clip(J,0,n-1)])<0:F=F[:,::-1];U=U[:,::-1]
    m.faces(F,U,mat)

def rivet(m,p,n,r=.014,h=.6,bone='Chest',mat='Gold',seg=8):
    """A domed rivet with a small seat."""
    m.new();n=unit(A(n,float));a=unit(np.cross(n,A((0,0,1.)) if abs(n[2])<.9 else A((1.,0,0))));b=np.cross(n,a)
    q=[(1.0,-.15),(.94,.22*h/.6),(.58,.50*h/.6)];R=[]
    th=np.arange(seg)*2*PI/seg
    for k,z in q:R.append(m.verts(A(p)+(a*np.cos(th)[:,None]+b*np.sin(th)[:,None])*r*k+n*r*z,bone,.5 if z>0 else 0,0))
    top=m.verts(A(p)+n*r*h,bone,.6,0)[0];R=np.stack(R)
    m.sheet(R,np.stack(np.meshgrid(np.arange(seg)/seg*.05,np.linspace(0,.05,len(q))),-1),mat,True)
    m.tris([(R[-1][i],R[-1][(i+1)%seg],top) for i in range(seg)],np.zeros((seg,3,2)),mat)
def rivets(m,L,inset,count,r=.014,a=0,b=1,bone=None,mat='Gold',h=0):
    q=part_of(L,a,b,count) if L.closed else L
    if not L.closed:
        s=np.linspace(0,1,len(L.u));t=np.linspace(a,b,count);q=Loop(L.S,np.interp(t,s,L.u),np.interp(t,s,L.v),L.lift,False);X=np.stack([np.interp(t,s,L.X[:,i]) for i in range(3)],1)
        if np.sum(X*q.X)<0:q.X=-q.X
    P=q.at(inset,h)
    for p,n in zip(P,q.N):rivet(m,p,n,r,bone=bone or 'Chest',mat=mat)

# ---------------------------------------------------------------- forged shapes: leaves, insignia, guards
def inside(poly,q):
    x,y=q[:,0],q[:,1];c=np.zeros(len(q),bool);n=len(poly)
    for i in range(n):
        a=poly[i];b=poly[(i+1)%n]
        with np.errstate(divide='ignore',invalid='ignore'):
            k=((a[1]>y)!=(b[1]>y))&(x<(b[0]-a[0])*(y-a[1])/(b[1]-a[1]+1e-30)+a[0])
        c^=k
    return c
def edge_dist(poly,q):
    a=np.asarray(poly);b=np.roll(a,-1,0);d=b-a;L=np.maximum(np.sum(d*d,1),1e-18);best=np.full(len(q),1e9)
    for i in range(len(a)):
        t=np.clip(((q-a[i])@d[i])/L[i],0,1);best=np.minimum(best,np.linalg.norm(q-a[i]-t[:,None]*d[i],axis=1))
    return best
def fill(polys,step,rim=None):
    """Triangulate shapes with holes: polys[0] outside, the rest holes. rim: a second line this far inside the edge."""
    pts=[];edges=[]
    for p in polys:
        k=len(pts);n=len(p);pts+=[tuple(x) for x in p];edges+=[(k+i,k+(i+1)%n) for i in range(n)]
    o=np.asarray(polys[0]);lo=o.min(0);hi=o.max(0)
    xs=np.arange(lo[0]+step*.5,hi[0],step);ys=np.arange(lo[1]+step*.5,hi[1],step*.866);g=[]
    for j,y in enumerate(ys):g.append(np.stack([xs+(step*.5 if j%2 else 0),np.full(len(xs),y)],1))
    g=np.concatenate(g) if g else np.zeros((0,2));k=inside(o,g)
    for h in polys[1:]:k&=~inside(np.asarray(h),g)
    g=g[k];d=np.min([edge_dist(p,g) for p in polys],0) if len(g) else np.zeros(0);g=g[d>step*.45]
    nb=len(pts);pts+=[tuple(x) for x in g]
    co,_,tri,ov,_,_=geometry.delaunay_2d_cdt([Vector(x) for x in pts],edges,[],1 if len(polys)==1 else 3,1e-7)
    P=A([tuple(c) for c in co]);T=[t for t in tri if len(t)==3]
    c=P[A(T)].mean(1);k=inside(o,c)
    for h in polys[1:]:k&=~inside(np.asarray(h),c)
    T=A(T)[k];q=P[T];a=(q[:,1,0]-q[:,0,0])*(q[:,2,1]-q[:,0,1])-(q[:,2,0]-q[:,0,0])*(q[:,1,1]-q[:,0,1]);T[a<0]=T[a<0][:,::-1];T=T[np.abs(a)>1e-9]
    return P,T
def outline_edges(T):
    e={}
    for t in T:
        for i in range(3):
            a,b=int(t[i]),int(t[(i+1)%3]);e[(a,b)]=1
    return [(a,b) for (a,b) in e if (b,a) not in e]
def inset(p,d):
    """The outline drawn d further in, corners kept sharp."""
    p=np.asarray(p,float);n=len(p);out=[];kept=[]
    a=unit(np.roll(p,-1,0)-p);nr=np.stack([-a[:,1],a[:,0]],1)
    if np.sum(p[:,0]*np.roll(p[:,1],-1)-np.roll(p[:,0],-1)*p[:,1])<0:nr=-nr
    for i in range(n):
        m0,m1=nr[i-1],nr[i];b=m0+m1;k=np.dot(b,m1);out.append(p[i]+b*(d/max(k,.28)))
    q=A(out)
    # Points that crossed over at a tight turn are let go.
    for _ in range(30):
        e=np.roll(q,-1,0)-q;ok=np.ones(len(q),bool);D=edge_dist(p,q);bad=np.nonzero((D<d*.93)|~inside(p,q))[0]
        if not len(bad):break
        ok[bad]=False;q=q[ok]
        if len(q)<4:return None
    return q
def outset(p,d):
    """The outline of a hole drawn d further out, its corners blunted."""
    p=np.asarray(p,float);n=len(p);a=unit(np.roll(p,-1,0)-p);nr=np.stack([a[:,1],-a[:,0]],1)
    if np.sum(p[:,0]*np.roll(p[:,1],-1)-np.roll(p[:,0],-1)*p[:,1])<0:nr=-nr
    b=np.roll(nr,1,0)+nr;k=np.sum(b*nr,1);return p+b*(d/np.maximum(k,.55))[:,None]
def pierced(m,polys,place,w=.006,h=.004,thick=.016,step=.03,bone='Mask',mat='Steel',relief=None,spines=(),wear=.45,rimwear=.75,uvscale=1,uvat=(0,0),back='Dark',grain=1):
    """A plate drawn flat, with openings cut through it, and laid on a surface: every edge is filed round, and the
    openings show the plate's thickness. polys[0] is the outline, the rest are holes; spines are creases kept as lines.
    grain < 1: cloth that falls in folds along y. Its points stand in columns, and its triangles are drawn out along them."""
    m.new();pts=[];E=[];rim=[];n0=0
    def orient(p,ccw):
        p=np.asarray(p,float);a=np.sum(p[:,0]*np.roll(p[:,1],-1)-np.roll(p[:,0],-1)*p[:,1]);return p if (a>0)==ccw else p[::-1]
    polys=[orient(p,True) for p in polys];rings=[(polys[0],inset(polys[0],w))]+[(q,outset(q,w)) for q in polys[1:]]
    for p,q in rings:
        for r in(p,q):
            k=len(pts);pts+=[tuple(x) for x in r];E+=[(k+i,k+(i+1)%len(r)) for i in range(len(r))]
    for sp in spines:
        k=len(pts);pts+=[tuple(x) for x in sp];E+=[(k+i,k+i+1) for i in range(len(sp)-1)]
    G=A((1.,grain));o=polys[0];lo=o.min(0);hi=o.max(0);hexa=grain==1;xs=np.arange(lo[0]+step*.5,hi[0],step);ys=np.arange(lo[1]+step*.5/grain,hi[1],step*(.866 if hexa else 1/grain))
    g=np.concatenate([np.stack([xs+(step*.5 if j%2 and hexa else 0),np.full(len(xs),y)],1) for j,y in enumerate(ys)]);g=g[inside(rings[0][1],g)]
    for p,q in rings[1:]:g=g[~inside(q,g)]
    d=np.min([edge_dist(q*G,g*G) for _,q in rings]+[np.min(np.linalg.norm(g[:,None]-np.asarray(sp)[None],axis=2),1) for sp in spines],0);g=g[d>step*.42];pts+=[tuple(x) for x in g]
    co,_,tri,_,_,_=geometry.delaunay_2d_cdt([Vector((x[0],x[1]*grain)) for x in pts],E,[],1,1e-8);P=A([tuple(c) for c in co])/G;T=A([t for t in tri if len(t)==3]);c=P[T].mean(1);k=inside(polys[0],c)
    for p in polys[1:]:k&=~inside(p,c)
    T=T[k];q=P[T];a=(q[:,1,0]-q[:,0,0])*(q[:,2,1]-q[:,0,1])-(q[:,2,0]-q[:,0,0])*(q[:,1,1]-q[:,0,1]);T[a<0]=T[a<0][:,::-1];T=T[np.abs(a)>1e-10]
    d=np.min([edge_dist(p,P) for p in polys],0);H=h*np.clip(d/w,0,1)-h;H=H+(relief(P[:,0],P[:,1],d) if relief else 0)
    # The drawing may be laid either way round: its face is the side that stands off the surface.
    top=place(P[:,0],P[:,1],H);q=top[T];off=(top-place(P[:,0],P[:,1],np.full(len(P),-thick)))[T].mean(1)
    if np.sum(np.cross(q[:,1]-q[:,0],q[:,2]-q[:,0])*off)<0:T=T[:,::-1]
    I=m.verts(top,bone,np.where(d<w*.5,rimwear,np.where(d<w*1.2,wear,0)),0);uv=P*uvscale+A(uvat);m.tris(I[T],uv[T],mat)
    B=outline_edges(T);W=sorted({x for e in B for x in e});ix={x:i for i,x in enumerate(W)};Q=P[W];J=m.verts(place(Q[:,0],Q[:,1],np.full(len(Q),-thick)),bone,.35,0)
    L=np.linalg.norm(P[[b for a,b in B]]-P[[a for a,b in B]],axis=1);m.faces([(I[a],J[ix[a]],J[ix[b]],I[b]) for a,b in B],A([[(0,0),(0,thick),(l,thick),(l,0)] for l in L])*uvscale,mat)
    if back:
        K=m.verts(place(P[:,0],P[:,1],np.full(len(P),-thick)),bone,0,0);m.tris(K[T][:,::-1],uv[T][:,::-1],back)
def leaf(m,S,uv,w,h,lift=0,bone='Chest',mat='Gold',edge=.22,sink=-.006,wear=.6,flat_=.07,tile=.3,row=(.5,.75)):
    """A forged blade laid on a surface, creased along its middle. w, h: half width and height of the crease at each point of uv."""
    m.new();uv=np.asarray(uv,float);n=len(uv);u,v=uv[:,0],uv[:,1];P=S.pt(u,v);T=unit(np.gradient(P,axis=0));N=S.n(u,v);X=unit(np.cross(T,N));s=np.linspace(0,1,n)
    w=np.asarray(w(s) if callable(w) else np.broadcast_to(w,n),float);h=np.asarray(h(s) if callable(h) else np.broadcast_to(h,n),float);R=[]
    for a,z,wr in((-1,None,.2),(-1,edge,.35),(-flat_,1,wear),(flat_,1,wear),(1,edge,.35),(1,None,.2)):
        uu,vv=S.slide(u,v,X,a*w,2);hh=np.full(n,sink) if z is None else np.maximum(h*z,.0015 if z<1 else .002);R.append(m.verts(S.pt(uu,vv)+S.n(uu,vv)*(lift+hh)[:,None],bone,wr,0))
    R=np.stack(R);L=np.concatenate([[0],np.cumsum(np.linalg.norm(np.diff(P,axis=0),axis=1))])/tile;V=np.linspace(row[0],row[1],6);g=np.stack(np.meshgrid(L,V),-1)
    J,K=np.meshgrid(np.arange(n-1),np.arange(5));J=J.ravel();K=K.ravel();F=np.stack([R[K,J],R[K,J+1],R[K+1,J+1],R[K+1,J]],1);U=np.stack([g[K,J],g[K,J+1],g[K+1,J+1],g[K+1,J]],1)
    W=np.concatenate(m.V);q=np.cross(W[F[:,1]]-W[F[:,0]],W[F[:,3]]-W[F[:,0]])
    if np.sum(q*N[np.clip(J,0,n-1)])<0:F=F[:,::-1];U=U[:,::-1]
    m.faces(F,U,mat)
def blade(m,S,uv,w,h,e=.004,bev=.0045,hole=None,bone='Crown',mat='Gold',lift=0,crest=.0016,end=None,wear=.6,tile=.3,row=(.5,.75)):
    """A blade forged on both faces: a thin filed edge, a flat either side, a crease down the middle. hole: half width, along
    the blade, of an eye the crease parts round. end: how unevenly it broke off, for the twelve points of the last section."""
    m.new();uv=np.asarray(uv,float);n=len(uv);u,v=uv[:,0],uv[:,1];P=S.pt(u,v);T=unit(np.gradient(P,axis=0));N=S.n(u,v);X=unit(np.cross(T,N));s=np.linspace(0,1,n)
    get=lambda f:np.asarray(f(s) if callable(f) else np.broadcast_to(f,n),float)
    W=np.maximum(get(w),.0006);H=get(h);O=get(hole) if hole is not None else np.zeros(n);q=np.minimum(np.maximum(crest,O),W*.8);B=np.minimum(bev,W*.35);E=np.minimum(e,np.maximum(W,.001));top=np.maximum(H*(1-np.where(O>crest,q/W,0)),E*1.15);mid=E+(top-E)*.25*np.minimum(1,B/np.maximum(W-q,1e-5)*4)
    sec=[(-W,E,.7),(-(W-B),mid,.35),(-q,top,wear),(q,top,wear),(W-B,mid,.35),(W,E,.7)];sec=sec+[(a,-z,c) for a,z,c in sec[::-1]];R=[]
    off=np.zeros((12,n)) 
    if end is not None:off[:,-1]=end
    for k,(a,z,c) in enumerate(sec):
        uu,vv=S.slide(u,v,X,a,3);Q=S.pt(uu,vv)+S.n(uu,vv)*(lift+z)[:,None];Q=Q+T*off[k][:,None];R.append(m.verts(Q,bone,c,0))
    R=np.stack(R);L=np.concatenate([[0],np.cumsum(np.linalg.norm(np.diff(P,axis=0),axis=1))])/tile;V=np.linspace(row[0],row[1],13);op=O>crest;Fs=[];Us=[]
    for k in range(12):
        j=(k+1)%12
        for i in range(n-1):
            if k in(2,8) and (op[i] or op[i+1]):continue
            Fs.append((R[k,i],R[k,i+1],R[j,i+1],R[j,i]));Us.append([(L[i],V[k]),(L[i+1],V[k]),(L[i+1],V[k+1]),(L[i],V[k+1])])
    for i in range(n-1):
        if op[i] or op[i+1]:
            for a,b in((2,9),(8,3)):Fs.append((R[a,i],R[a,i+1],R[b,i+1],R[b,i]));Us.append([(0,0),(.01,0),(.01,.01),(0,.01)])
    for i,o in((0,1),(n-1,0)):
        for a,b,c,d in((0,1,10,11),(1,2,9,10),(2,3,8,9),(3,4,7,8),(4,5,6,7)):
            f=(R[a,i],R[b,i],R[c,i],R[d,i]);Fs.append(f if o else f[::-1]);Us.append([(0,0),(.01,0),(.01,.01),(0,.01)])
    Fs=A(Fs);Us=A(Us,dtype=float);Q=np.concatenate(m.V);k=np.nonzero(Fs[:,0]==R[1,0])[0][0];f=Fs[k]
    if np.dot(np.cross(Q[f[1]]-Q[f[0]],Q[f[3]]-Q[f[0]]),N[0])<0:Fs=Fs[:,::-1];Us=Us[:,::-1]
    m.faces(Fs,Us,mat)
def gem(m,poly,place,h,table=.46,mid=.80,midh=.62,bone='Core',mat='Gem',sink=.012,centre=(0,0)):
    """A cut stone: a table, kites off each corner of it, and a ring of facets down to the girdle. Every facet is flat, and
    where two of them meet the ridge is polished off, a hair wide, so that it takes a light of its own."""
    m.new();p=np.asarray(poly,float);n=len(p);c=A(centre,float)
    if np.sum(p[:,0]*np.roll(p[:,1],-1)-np.roll(p[:,0],-1)*p[:,1])<0:p=p[::-1]
    e=(p+np.roll(p,-1,0))/2;M=c+(e-c)*mid;Tb=c+(p-c)*table;at=lambda q,z:place(A([q[0]]),A([q[1]]),A([z]))[0]
    G=[at(x,0) for x in p];K=[at(x,h*midh) for x in M];O=[at(x,h) for x in Tb];B=[at(x,-sink) for x in p]
    import bmesh
    bm=bmesh.new();v=[[bm.verts.new(x) for x in r] for r in(G,K,O,B)];G,K,O,B=v
    for i in range(n):
        j=(i+1)%n
        for f in((G[i],G[j],K[i]),(G[j],K[j],O[j],K[i]),(K[i],O[j],O[i]),(B[i],B[j],G[j],G[i])):bm.faces.new(f)
    bm.faces.new(O);size=np.linalg.norm(p.max(0)-p.min(0));low=set(B)
    bmesh.ops.bevel(bm,geom=[e for e in bm.edges if not(e.verts[0] in low or e.verts[1] in low)],offset=size*.0085,offset_type='OFFSET',segments=1,profile=.5,affect='EDGES',material=1)
    for f in bm.faces:
        q=[x.co[:] for x in f.verts]
        for i in range(1,len(q)-1):
            I=m.verts([q[0],q[i],q[i+1]],bone,float(f.material_index),0);m.tris([I],[[(0,0),(.1,0),(.1,.1)]],mat,True)
    bm.free()
def crisp(m,poly,place,w,h,step=.05,thick=.004,bone='Chest',mat='Gold',top=None,wear=.45,uvscale=1,uvat=(0,0)):
    """A forged shape with a clean chamfer: walls, a bevel w wide up to h, and a face. top(x,y) lets the face swell."""
    m.new();p=np.asarray(poly,float)
    if np.sum(p[:,0]*np.roll(p[:,1],-1)-np.roll(p[:,0],-1)*p[:,1])<0:p=p[::-1]
    nb=len(p);f=lambda x,y:(top(x,y) if top else np.zeros(len(x)));kept=follow(p,w);q=kept[0]
    # Foot of the wall, foot of the bevel, and the bevel itself with a narrow line at either end so that it stays flat.
    steps=[(0,-thick,.4),(0,0,.75),(.10,.10,.75),(.90,.90,wear),(1,1,wear)] if h>.012 else [(0,-thick,.4),(0,0,.75),(1,1,wear)];R=[]
    for a,z,c in steps:
        x=p+(q-p)*a;R.append(m.verts(place(x[:,0],x[:,1],np.full(nb,z*h if z>=0 else z)+(f(x[:,0],x[:,1]) if a>=1 else 0)),bone,c,0))
    for a,b in zip(R[:-1],R[1:]):m.faces([(a[i],a[(i+1)%nb],b[(i+1)%nb],b[i]) for i in range(nb)],A([[p[i],p[(i+1)%nb],q[(i+1)%nb],q[i]] for i in range(nb)])*uvscale+A(uvat),mat)
    P,T,ix=flat_fill(q,step);H=h+f(P[:,0],P[:,1]);k=len(ix);I=np.empty(len(P),int);I[:k]=R[-1][ix]
    if len(P)>k:I[k:]=m.verts(place(P[k:,0],P[k:,1],H[k:]),bone,0,0)
    uv=P*uvscale+A(uvat);m.tris(I[T],uv[T],mat)
def follow(p,d):
    """The outline drawn d further in with as many points as it had: where it would cross itself the points gather."""
    p=np.asarray(p,float);n=len(p);a=unit(np.roll(p,-1,0)-p);nr=np.stack([-a[:,1],a[:,0]],1);b=np.roll(nr,1,0)+nr;k=np.sum(b*nr,1);q=p+b*(d/np.maximum(k,.28))[:,None]
    ok=(edge_dist(p,q)>d*.93)&inside(p,q);good=np.nonzero(ok)[0]
    if len(good)<3:c=p.mean(0);return np.repeat(c[None],n,0),good
    per=np.concatenate([[0],np.cumsum(np.linalg.norm(np.diff(np.concatenate([p,p[:1]]),axis=0),axis=1))]);tot=per[-1]
    for i in np.nonzero(~ok)[0]:
        g=np.abs(per[good]-per[i]);g=np.minimum(g,tot-g);q[i]=q[good[int(np.argmin(g))]]
    return q,good
def flat_fill(q,step):
    """Triangles for the inside of a closed line whose points may coincide. Returns points, triangles, and which of q the first ones are."""
    ix=[0]
    for i in range(1,len(q)):
        if np.linalg.norm(q[i]-q[ix[-1]])>1e-7:ix.append(i)
    if len(ix)>1 and np.linalg.norm(q[ix[-1]]-q[ix[0]])<1e-7:ix.pop()
    r=q[ix];k=len(r)
    if k<3:return r,np.zeros((0,3),int),ix
    lo=r.min(0);hi=r.max(0);xs=np.arange(lo[0]+step*.5,hi[0],step);ys=np.arange(lo[1]+step*.5,hi[1],step*.866)
    g=[np.stack([xs+(step*.5 if j%2 else 0),np.full(len(xs),y)],1) for j,y in enumerate(ys)];g=np.concatenate(g) if g else np.zeros((0,2))
    if len(g):g=g[inside(r,g)]
    if len(g):g=g[edge_dist(r,g)>step*.45]
    pts=[tuple(x) for x in r]+[tuple(x) for x in g];co,_,tri,_,_,_=geometry.delaunay_2d_cdt([Vector(x) for x in pts],[(i,(i+1)%k) for i in range(k)],[],1,1e-9);P=A([tuple(c) for c in co])
    if len(P)!=len(pts):raise Exception('a line crosses itself')
    T=A([t for t in tri if len(t)==3]);T=T[inside(r,P[T].mean(1))];a=P[T];s=(a[:,1,0]-a[:,0,0])*(a[:,2,1]-a[:,0,1])-(a[:,2,0]-a[:,0,0])*(a[:,1,1]-a[:,0,1]);T[s<0]=T[s<0][:,::-1];return P,T[np.abs(s)>1e-11],ix
def stone(m,poly,place,peak,h,thick=.004,bone='Chest',mat='Gold',split=1,wear=.6):
    """A shape cut in flat facets up to one point (or along a line of points): each side of the outline is its own facet."""
    m.new();p=np.asarray(poly,float);n=len(p)
    if np.sum(p[:,0]*np.roll(p[:,1],-1)-np.roll(p[:,0],-1)*p[:,1])<0:p=p[::-1]
    peak=np.atleast_2d(np.asarray(peak,float));tip=[];
    for i in range(n):
        mid=(p[i]+p[(i+1)%n])/2;tip.append(int(np.argmin(np.linalg.norm(peak-mid,axis=1))))
    def f(q,hh):
        P=place(q[:,0],q[:,1],hh);J_=m.verts(P,bone,[0 if x>h*.5 else wear for x in hh],0);return J_
    for i in range(n):
        j=(i+1)%n;a=peak[tip[i]];b=peak[tip[j]];q=[p[i],p[j]]+([b] if tip[i]!=tip[j] else [])+[a];hh=[0,0]+[h]*(len(q)-2);J_=f(A(q),A(hh,float));uv=A(q)
        if len(q)==3:m.tris([J_],[uv],mat,True)
        else:m.faces([J_],[uv],mat,True)
        k=f(A([p[i],p[j],p[j],p[i]]),A([-thick,-thick,0,0]));m.faces([k],[A([p[i],p[j],p[j],p[i]])],mat,True)
def forged(m,polys,place,height,step=.012,back=None,thick=.012,bone='Chest',mat='Gold',wear=.45,rimwear=.7,uvscale=1,uvat=(0,0),bothsides=False,sharp=False):
    """A flat shape beaten into relief. place(x,y,h) puts a point of the drawing, h off the face, in the world.
    height(d,x,y): how high the metal stands d from its edge. back: the same for the rear (bothsides) or it is closed flat."""
    m.new();polys=[np.asarray(p,float) for p in polys];P,T=fill(polys,step);d=np.min([edge_dist(p,P) for p in polys],0);d[d<1e-6]=0
    H=height(d,P[:,0],P[:,1]);I=m.verts(place(P[:,0],P[:,1],H),bone,np.where(d<step*.6,rimwear,wear*np.clip(H/max(1e-6,H.max()),0,1)**2),0)
    uv=P*uvscale+A(uvat);m.tris(I[T],uv[T],mat,sharp)
    if bothsides:Hb=-(back or height)(d,P[:,0],P[:,1])-thick
    else:Hb=np.full(len(P),-thick)
    J=m.verts(place(P[:,0],P[:,1],Hb),bone,np.where(d<step*.6,rimwear,0),0)
    if bothsides:m.tris(J[T][:,::-1],uv[T][:,::-1],mat,sharp)
    E=outline_edges(T);F=A([(I[a],J[a],J[b],I[b]) for a,b in E]);L=np.linalg.norm(P[[b for a,b in E]]-P[[a for a,b in E]],axis=1)
    m.faces(F,A([[(0,0),(0,thick),(l,thick),(l,0)] for l in L])*uvscale,mat,sharp)
    return I
def chamfer(w,h,flat=None):
    """Edge bevel of width w up to height h, then level (or on up a gentle crown)."""
    return lambda d,x,y:h*np.clip(d/w,0,1)**.8+(0 if flat is None else flat*np.clip((d-w)/w,0,3))
def ridge(slope,most=1,soft=0):
    """Rises all the way to a ridge along the middle of the shape, like a forged leaf or a blade."""
    return lambda d,x,y:np.minimum(d*slope,most)
def on(S,u0,v0,right,lift=0):
    """Lay a drawing on a surface, its origin at (u0,v0), its x along right."""
    def place(x,y,h):
        x=np.asarray(x,float);y=np.asarray(y,float);n0=S.n(A([float(u0)]),A([float(v0)]))[0];r=unit(A(right,float)-n0*np.dot(A(right,float),n0));up=np.cross(n0,r)
        way=r*x[:,None]+up*y[:,None];d=np.hypot(x,y);uu,vv=S.slide(np.full(len(x),float(u0)),np.full(len(x),float(v0)),np.where(d[:,None]<1e-9,r,way),d,4)
        return S.pt(uu,vv)+S.n(uu,vv)*(lift+np.asarray(h,float))[:,None]
    return place
def flat(o,right,up):
    """Lay a drawing on a plane."""
    o=A(o,float);r=unit(A(right,float));f=np.cross(r,A(up,float));f=unit(f);u=np.cross(f,r)
    return lambda x,y,h:o+r*np.asarray(x)[:,None]+u*np.asarray(y)[:,None]+f*np.asarray(h)[:,None]
def mirror2(p):
    """Complete a drawing given its right half, from the bottom middle to the top middle."""
    p=A(p,float);q=p[::-1]*A((-1,1.));k=np.abs(q[:,0])>1e-9;return np.concatenate([p,q[k]])

def sweep(m,path,section,frame=None,scale=None,bone='Chest',mat='Steel',closed=False,caps=True,twist=0,wear=0,uvtile=1,up=(0,0,1)):
    """Draw a section along a path in space. section: closed list of (x,y)."""
    m.new();P=A(path,float);n=len(P);T=unit(np.gradient(P,axis=0)) if not closed else unit(np.roll(P,-1,0)-np.roll(P,1,0));q=A(section,float);k=len(q)
    X=np.zeros((n,3));x=np.cross(T[0],A(up,float));x=unit(x) if np.linalg.norm(x)>1e-6 else unit(np.cross(T[0],A((1.,0,0))))
    for i in range(n):
        x=unit(x-T[i]*np.dot(x,T[i]));X[i]=x
    Y=np.cross(T,X)
    if closed:
        # What the frame has turned by when it comes home is spread along the way.
        a=math.atan2(np.dot(np.cross(X[-1],X[0]),T[0]),np.dot(X[-1],X[0]))
        for i in range(n):
            c,s_=math.cos(a*i/n),math.sin(a*i/n);X[i]=X[i]*c+Y[i]*s_
        Y=np.cross(T,X)
    sc=np.ones(n) if scale is None else np.asarray(scale,float);tw=np.linspace(0,twist,n)
    R=np.zeros((n,k,3))
    for i in range(n):
        c,s_=math.cos(tw[i]),math.sin(tw[i]);xx=(q[:,0]*c-q[:,1]*s_)*sc[i];yy=(q[:,0]*s_+q[:,1]*c)*sc[i];R[i]=P[i]+X[i]*xx[:,None]+Y[i]*yy[:,None]
    I=m.verts(R.reshape(-1,3),bone,wear,0).reshape(n,k)
    if closed:I=np.concatenate([I,I[:1]])
    U=np.concatenate([[0],np.cumsum(np.linalg.norm(np.diff(q[np.r_[0:k,0]],axis=0),axis=1))])[:k];Lp=np.concatenate([[0],np.cumsum(np.linalg.norm(np.diff(P,axis=0),axis=1))])
    if closed:Lp=np.append(Lp,Lp[-1]+np.linalg.norm(P[0]-P[-1]))
    g=np.stack(np.meshgrid(U,Lp),-1)/uvtile
    a=np.cross(R[0,1]-R[0,0],R[1,0]-R[0,0]);c0=R[0].mean(0);flip=np.dot(a,(R[0,0]+R[0,1])/2-c0)<0
    m.sheet(I,g,mat,True,flip)
    if caps and not closed:cap(m,I[0],-T[0],mat);cap(m,I[-1],T[-1],mat)
    return P,X,Y
def lathe(m,o,axis,prof,seg=20,bone='Chest',mat='Gold',wear=.3,right=None,oval=(1,1),uvtile=1,a0=0,a1=2*PI):
    """Turn a profile (radius, height) round an axis."""
    m.new();o=A(o,float);z=unit(A(axis,float));x=A(right,float) if right is not None else (A((1.,0,0)) if abs(z[0])<.9 else A((0,1.,0)));x=unit(x-z*np.dot(x,z));y=np.cross(z,x)
    full=abs(a1-a0-2*PI)<1e-6;th=a0+(a1-a0)*np.arange(seg)/(seg if full else seg-1);R=[]
    for r,h in prof:R.append(m.verts(o+(x*np.cos(th)[:,None]*oval[0]+y*np.sin(th)[:,None]*oval[1])*r+z*h,bone,wear,0))
    R=np.stack(R);q=A(prof,float);L=np.concatenate([[0],np.cumsum(np.linalg.norm(np.diff(q,axis=0),axis=1))]);g=np.stack(np.meshgrid(th/(2*PI)*max(.05,2*PI*q[:,0].max()),L),-1)/uvtile
    V=np.concatenate(m.V);i=len(prof)//2;j=max(0,i-1);nrm=np.cross(V[R[j,1]]-V[R[j,0]],V[R[j+1,0]]-V[R[j,0]]);want=V[R[j,0]]-(o+z*np.dot(V[R[j,0]]-o,z));flip=np.dot(nrm,want)<0
    if np.linalg.norm(want)<1e-6:flip=False
    m.sheet(R,g,mat,full,flip)
def ball(m,o,r,bone,mat,seg=16,rings=10,squash=(1,1,1),wear=0):
    th=np.arange(seg)*2*PI/seg;ph=np.linspace(0,PI,rings);m.new()
    P=A([[ (math.sin(p)*math.cos(t)*r*squash[0],math.sin(p)*math.sin(t)*r*squash[1],math.cos(p)*r*squash[2]) for t in th] for p in ph])+A(o,float)
    I=m.verts(P.reshape(-1,3),bone,wear,0).reshape(rings,seg);m.sheet(I,metric(P),mat,True,True)

# ---------------------------------------------------------------- into Blender
def mirrored(m,src,swap=lambda n:n[:-1]+('R' if n.endswith('L') else 'L') if n[-1:] in 'LR' and n not in('Shell',) else n,since=0,flip_uv=False):
    """Append the other side of everything in src."""
    base=m.N;V=np.concatenate(src.V)*A((-1.,1,1));n=len(V);m.V.append(V);m.C.append(np.concatenate(src.C));g=np.concatenate(src.G);m.G.append(g+m.group+1);m.kind.update({k+m.group+1:v+' R' for k,v in src.kind.items()});m.group+=int(g.max())+2;m.N+=n
    for at,k,w in src.W:m.W.append((base+at,k,{swap(b):x for b,x in w.items()}))
    for F,U,M,S in zip(src.F,src.UV,src.M,src.S):
        tri=F[:,3]<0;G=F+base;G[tri,3]=-1;Q=G.copy();Q[~tri]=G[~tri][:,::-1];Q[tri]=G[tri][:,[2,1,0,3]]
        W=U.copy();W[~tri]=U[~tri][:,::-1];W[tri]=U[tri][:,[2,1,0,0]];m.F.append(Q);m.UV.append(W);m.M.append(M);m.S.append(S)
def join(m,src):
    base=m.N;m.V+=src.V;m.C+=src.C;g=np.concatenate(src.G);m.G.append(g+m.group+1);m.kind.update({k+m.group+1:v+' L' for k,v in src.kind.items()});m.group+=int(g.max())+2;m.N+=src.N
    for at,k,w in src.W:m.W.append((base+at,k,w))
    for F,U,M,S in zip(src.F,src.UV,src.M,src.S):
        G=F+base;G[F[:,3]<0,3]=-1;m.F.append(G);m.UV.append(U);m.M.append(M);m.S.append(S)
def material(name):
    n='Royal '+name;return bpy.data.materials.get(n) or bpy.data.materials.new(n)
def build(m,arm=None):
    """The finished mesh as a Blender object, weighted, its plates shaded by their broad faces so that edges read crisp."""
    V=np.concatenate(m.V);F=np.concatenate(m.F);U=np.concatenate(m.UV);M=np.concatenate(m.M);C=np.concatenate(m.C);S=np.concatenate(m.S);tri=F[:,3]<0
    # Quads that closed to nothing are triangles.
    d=np.linalg.norm(V[F]-V[np.roll(F,-1,1)],axis=2);d[tri]=1
    faces=[];uvs=[];keep=[]
    for i in range(len(F)):
        f=list(F[i][:3] if tri[i] else F[i]);u=list(U[i][:3] if tri[i] else U[i])
        if not tri[i]:
            bad=[k for k in range(4) if d[i][k]<1e-7]
            for k in sorted(bad,reverse=True)[:1]:f.pop(k);u.pop(k)
            if len(bad)>1:continue
        if len(set(f))<3:continue
        faces.append(f);uvs+=u;keep.append(i)
    me=bpy.data.meshes.new(m.name);me.from_pydata(V.tolist(),[],faces);keep=A(keep)
    used=sorted(set(M[keep].tolist()));slot={k:i for i,k in enumerate(used)}
    for k in used:me.materials.append(material(MATS[k]))
    me.polygons.foreach_set('material_index',[slot[x] for x in M[keep].tolist()])
    lay=me.uv_layers.new(name='UV');lay.data.foreach_set('uv',A(uvs,dtype=np.float32).ravel())
    ca=me.color_attributes.new('Wear','BYTE_COLOR','POINT');ca.data.foreach_set('color',np.concatenate([C,np.ones((len(C),1))],1).astype(np.float32).ravel())
    ga=me.attributes.new('plate','INT','POINT');ga.data.foreach_set('value',np.concatenate(m.G).astype(np.int32))
    me['plates']=json.dumps(m.kind)
    me.polygons.foreach_set('use_smooth',[not x for x in S[keep].tolist()])
    me.update();me.validate()
    o=bpy.data.objects.new(m.name,me);bpy.context.scene.collection.objects.link(o)
    bones=sorted({b for _,_,w in m.W for b in w})
    for b in bones:
        g=o.vertex_groups.new(name=b);full={}
        for at,n,w in m.W:
            if b not in w:continue
            x=np.round(w[b],3)
            for val in np.unique(x):
                if val<=0:continue
                full.setdefault(float(val),[]).extend((np.nonzero(x==val)[0]+at).tolist())
        for val,ix in full.items():g.add(ix,val,'REPLACE')
    if arm:
        o.parent=arm;k=o.modifiers.new('Harness','ARMATURE');k.object=arm
    return o
def shade(o,angle=50):
    """Normals weighted by area: a broad face stays flat to its very edge and the turned edge takes the bend."""
    for x in bpy.context.selected_objects:x.select_set(False)
    bpy.context.view_layer.objects.active=o;o.select_set(True)
    w=o.modifiers.new('Weighted','WEIGHTED_NORMAL');w.weight=70;w.mode='FACE_AREA';w.keep_sharp=True
    while o.modifiers[0]!=w:bpy.ops.object.modifier_move_up(modifier=w.name)
    bpy.ops.object.modifier_apply(modifier=w.name)
