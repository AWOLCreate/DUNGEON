# Stonework for the throne hall of Kista: dressed stones with worn edges, mouldings cut from separate blocks, arches laid
# in voussoirs, turned and carved pieces. Everything is numbers until Yard.build() makes the Blender mesh.
# Room space in metres: x to the right as one walks in, y towards the throne, z up. The game's room is the same with y and z
# exchanged.
# What each point of a mesh carries: its normal, a texture coordinate in metres (every stone starts somewhere else on the
# texture), and a colour: red = edge worn bare, green = open to the light within two metres, blue = the tone of its stone,
# alpha = open to the light within a hand's breadth. Green and alpha are measured last (light.py).
import numpy as np,math
PI=math.pi;A=np.asarray
MATS=['Stone','Slab','Basalt','Bronze','Velvet','Glass','Iron','Coal','Thread','Banner','Carved','Web']
def unit(v,axis=-1):
    v=np.asarray(v,float);return v/np.maximum(np.linalg.norm(v,axis=axis,keepdims=True),1e-12)
def mix(a,b,t):return a+(b-a)*t
def smooth(x):x=np.clip(x,0,1);return x*x*(3-2*x)
def v3(x,y,z):return np.array([x,y,z],float)

class Yard:
    """A mesh in the making."""
    def __init__(s,name,seed=1):
        s.name=name;s.P=[];s.N=[];s.C=[];s.U=[];s.F=[];s.M=[];s.n=0;s.sink=.05;s.r=np.random.default_rng(seed)
    def add(s,P,N,U,C,F,mat):
        P=A(P,float).reshape(-1,3);n=len(P);s.P.append(P);s.N.append(unit(np.broadcast_to(A(N,float),(n,3))));s.U.append(np.broadcast_to(A(U,float),(n,2)))
        c=np.ones((n,4));C=A(C,float);C=np.broadcast_to(C,(n,2));c[:,0]=C[:,0];c[:,2]=C[:,1];s.C.append(c)
        F=A(F,int).reshape(-1,3);s.F.append(F+s.n);s.M.append(np.full(len(F),MATS.index(mat)));s.n+=n
    def tone(s,spread=1.):return float(np.clip(.5+s.r.normal(0,.19)*spread,0,1))
    def home(s):return s.r.uniform(0,40,2),int(s.r.integers(4))
    def take(s,o,at=None,turn=0,scale=1,tone=0,flip=False):
        """Another yard's work set down here, turned about the upright."""
        c,k=math.cos(turn),math.sin(turn);R=A([[c,-k,0],[k,c,0],[0,0,1.]]);P=np.concatenate(o.P);N=np.concatenate(o.N);C=np.concatenate(o.C).copy();F=np.concatenate(o.F)
        if flip:P=P*A([-1.,1,1]);N=N*A([-1.,1,1]);F=F[:,::-1]
        C[:,2]=np.clip(C[:,2]+tone,0,1)
        s.P.append(P*scale@R.T+(A(at,float) if at is not None else 0));s.N.append(N@R.T);s.U.append(np.concatenate(o.U)*scale);s.C.append(C);s.F.append(F+s.n);s.M.append(np.concatenate(o.M));s.n+=len(P)
    def tris(s):return sum(len(f) for f in s.F)
    def keep(s,good):
        """Only the faces that have a point for which good(points) holds."""
        P,N,U,C,F,M=(np.concatenate(x) for x in(s.P,s.N,s.U,s.C,s.F,s.M));k=good(P)[F].any(1);F=F[k];u=np.unique(F);to=np.full(len(P),-1);to[u]=np.arange(len(u))
        s.P,s.N,s.U,s.C,s.F,s.M,s.n=[P[u]],[N[u]],[U[u]],[C[u]],[to[F]],[M[k]],len(u);return s
    def build(s):
        import bpy
        P=np.concatenate(s.P);N=np.concatenate(s.N);U=np.concatenate(s.U);C=np.concatenate(s.C);F=np.concatenate(s.F);M=np.concatenate(s.M)
        # Slivers that closed to nothing are left out.
        a=np.linalg.norm(np.cross(P[F[:,1]]-P[F[:,0]],P[F[:,2]]-P[F[:,0]]),axis=1);k=a>1e-9;F=F[k];M=M[k]
        order=np.argsort(M,kind='stable');F=F[order];M=M[order]
        me=bpy.data.meshes.new(s.name);n=len(P);t=len(F);me.vertices.add(n);me.vertices.foreach_set('co',P.astype(np.float32).ravel())
        me.loops.add(t*3);me.loops.foreach_set('vertex_index',F.astype(np.int32).ravel());me.polygons.add(t);me.polygons.foreach_set('loop_start',np.arange(0,t*3,3,dtype=np.int32))
        used=sorted(set(M.tolist()));slot={m:i for i,m in enumerate(used)}
        for m in used:me.materials.append(material(MATS[m]))
        me.polygons.foreach_set('material_index',A([slot[x] for x in M.tolist()],np.int32));me.polygons.foreach_set('use_smooth',np.ones(t,bool))
        uv=me.uv_layers.new(name='UV');uv.data.foreach_set('uv',U[F.ravel()].astype(np.float32).ravel())
        me.update(calc_edges=True);ca=me.color_attributes.new('Wear','BYTE_COLOR','POINT');ca.data.foreach_set('color',C.astype(np.float32).ravel());me.color_attributes.active_color=ca
        me.normals_split_custom_set_from_vertices(N.astype(np.float32));o=bpy.data.objects.new(s.name,me);bpy.context.scene.collection.objects.link(o);return o
TINT=dict(Stone=(.52,.52,.52),Carved=(.52,.52,.52),Web=(.52,.52,.52),Slab=(.46,.46,.47),Basalt=(.27,.27,.28),Bronze=(.60,.56,.48),Velvet=(.30,.32,.40),Glass=(.72,.78,.88),Iron=(.34,.34,.35),Coal=(.12,.12,.13),Thread=(.66,.62,.50),Banner=(.28,.31,.42))
def material(name):
    import bpy
    n='Hall '+name;m=bpy.data.materials.get(n)
    if not m:m=bpy.data.materials.new(n);m.diffuse_color=(*TINT[name],1)
    return m

# ---- Frames: where a flat piece of work lies. o, then right, up, and out of the wall.
class Plane:
    def __init__(s,o,right,up):s.o=A(o,float);s.x=unit(right);s.y=unit(up);s.n=unit(np.cross(s.x,s.y))
    def at(s,q,h=0):
        q=A(q,float);h=np.broadcast_to(np.asarray(h,float),q.shape[:-1]);return s.o+q[...,:1]*s.x+q[...,1:2]*s.y+h[...,None]*s.n
    def way(s,q,h=0):
        q=A(q,float);h=np.broadcast_to(np.asarray(h,float),q.shape[:-1]);return q[...,:1]*s.x+q[...,1:2]*s.y+h[...,None]*s.n
def ground(z=0.):return Plane((0,0,z),(1,0,0),(0,1,0))

# ---- One dressed stone showing one face.
def fine(poly,seg,r,keep=.18):
    """Points along an outline no further apart than seg, a little unevenly; marks the true corners."""
    out=[];cor=[];n=len(poly)
    for i in range(n):
        a,b=poly[i],poly[(i+1)%n];l=np.linalg.norm(b-a);k=max(1,int(math.ceil(l/seg)));t=np.arange(k)/k
        if k>1:t[1:]+=r.uniform(-.22,.22,k-1)/k
        out.append(a+(b-a)*t[:,None]);cor+=[True]+[False]*(k-1)
    return np.concatenate(out),A(cor)
def inward(Q):
    """For every point of an outline (counterclockwise): the way in, longer at a corner so the edge keeps its width."""
    d=unit(np.roll(Q,-1,0)-Q);p=np.roll(d,1,0);n0=np.stack([-p[:,1],p[:,0]],1);n1=np.stack([-d[:,1],d[:,0]],1);m=n0+n1;k=np.sum(m*m,1)/2;return m/np.maximum(k,.35)[:,None],unit(m)
def stone(y,poly,F,bevel=.02,lift=0.,sink=None,seg=.45,jag=.45,chip=.06,tilt=.003,dish=0.,mat='Stone',tone=None,rough=.0,soft=.62,wear=.7,slope=None,crack=0,mid=False,flat=None):
    """poly: its outline in the plane F, counterclockwise from the front. bevel: how far its edge is worn; sink: how deep the
    side runs back into the joint; chip: the share of edge points knocked off; dish: hollowed by feet or weather; slope: lets
    a face lean (rise per metre along x and y)."""
    r=y.r;sink=y.sink if sink is None else sink;Q=A(poly,float);E=None
    if flat is not None and any(flat):
        k=[max(1,int(math.ceil(np.linalg.norm(Q[(i+1)%len(Q)]-Q[i])/seg))) for i in range(len(Q))];E=np.concatenate([np.full(c,bool(f)) for c,f in zip(k,flat)])
    Q,cor=fine(Q,seg,r);n=len(Q);way,out=inward(Q);tone=y.tone() if tone is None else tone
    b=bevel*(1+jag*r.uniform(-1,1,n));d=b*r.uniform(.65,1.05,n);k=r.random(n)<chip;kb,kd=r.uniform(1.8,3.6,n),r.uniform(1.3,2.6,n)
    # On a long edge the next point is far away: a corner knocked off there would open the whole joint like a wedge.
    e=np.linalg.norm(np.roll(Q,-1,0)-Q,axis=1);far=np.maximum(e,np.roll(e,1))>.36;kb,kd=np.where(far,np.minimum(kb,1.35),kb),np.where(far,np.minimum(kd,1.3),kd);b=b*np.where(k,kb,1);d=d*np.where(k,kd,1)
    b=np.where(cor,b*1.15,b)
    if E is not None:
        # E: does the edge that leaves this point lie on a cut? P_: the one that arrives.
        P_=np.roll(E,1);t=unit(np.roll(Q,-1,0)-Q);s=np.roll(t,1,0);one=P_^E;both=P_&E;u=np.where(P_[:,None],-s,t);m=np.where(P_[:,None],np.stack([-t[:,1],t[:,0]],1),np.stack([-s[:,1],s[:,0]],1))
        w=u/np.maximum(np.sum(u*m,1),.35)[:,None];way=np.where(one[:,None],w,way);out=np.where(one[:,None],m,out);b=np.where(both,0.,b);d=np.where(both,0.,d)
    c=Q.mean(0);g=r.normal(0,tilt,2)+(A(slope,float) if slope is not None else 0);H=lambda q:lift+(q-c)@g
    I=Q+way*b[:,None];home,rot=y.home();cs=((1,0),(0,1),(-1,0),(0,-1))[rot];tex=lambda q:np.stack([q[:,0]*cs[0]-q[:,1]*cs[1],q[:,0]*cs[1]+q[:,1]*cs[0]],1)+home
    nz=unit(F.way(-g,1.)).reshape(3);hi=H(I)-r.uniform(0,rough,n) if rough else H(I);P=[F.at(I,hi)];N=[np.broadcast_to(nz,(n,3))];U=[tex(I)];W=[r.uniform(.12,.45,n)*wear]
    # The worn edge turns over: broad face, then the bend, then the side.
    P.append(F.at(Q,H(Q)-d));N.append(F.way(-out*soft,np.full(n,1-soft*.55)));U.append(tex(Q-way*b[:,None]*.4));W.append(r.uniform(.6,1.,n)*wear)
    f=[];i=np.arange(n);j=(i+1)%n;base=0
    if E is not None and not dish:mid=True
    broad=not dish and not mid and mat in('Stone','Slab','Basalt') and area(Q)>.09
    if dish or mid or broad:
        # One more ring inside, so that the hollow has a shape and the shade can fade across the stone.
        K=mix(I,c,.52) if E is None and not broad else I+(c-I)*np.minimum(.5,.15/np.maximum(np.linalg.norm(c-I,axis=1),1e-6))[:,None];P.append(F.at(K,H(K)-dish*.8));N.append(unit(F.way((K-c)*(-dish*2.2/np.maximum(np.linalg.norm(Q-c,axis=1).mean(),.1)),1.)));U.append(tex(K));W.append(np.zeros(n));q=2*n
        f+=[np.stack([q+i,i,j],1),np.stack([q+i,j,q+j],1)];top=q
    else:top=0
    m=sum(len(p) for p in P);P.append(F.at(c[None],H(c[None])-dish));N.append(nz[None]);U.append(tex(c[None]));W.append(np.zeros(1));f.append(np.stack([np.full(n,m),top+i,top+j],1))
    f+=[np.stack([i,n+i,n+j],1),np.stack([i,n+j,j],1)]
    if sink:
        q=m+1;P+=[F.at(Q,H(Q)-d),F.at(Q,H(Q)-d-sink)];N+=[F.way(-out,0.)]*2;t=np.concatenate([[0],np.cumsum(np.linalg.norm(np.roll(Q,-1,0)-Q,axis=1))])[:n];U+=[np.stack([t,np.zeros(n)],1)+home,np.stack([t,np.full(n,sink)],1)+home];W+=[r.uniform(.4,.8,n)*wear,np.zeros(n)]
        f+=[np.stack([q+i,q+n+i,q+n+j],1),np.stack([q+i,q+n+j,q+j],1)]
    y.add(np.concatenate(P),np.concatenate(N),np.concatenate(U),np.stack([np.concatenate(W),np.full(sum(len(p) for p in P),tone)],1),np.concatenate(f),mat)
def rect(x0,x1,y0,y1):return A([(x0,y0),(x1,y0),(x1,y1),(x0,y1)],float)
def clip(poly,p,n):
    """What is left of a convex outline on the side of a line that n points to."""
    P=A(poly,float);d=(P-A(p,float))@A(n,float);out=[]
    for i in range(len(P)):
        a,b=P[i],P[(i+1)%len(P)];da,db=d[i],d[(i+1)%len(P)]
        if da>=0:out.append(a)
        if da*db<0:out.append(a+(b-a)*da/(da-db))
    if len(out)<3:return None
    q=A(out);keep=np.linalg.norm(q-np.roll(q,1,0),axis=1)>1e-6;q=q[keep];return q if len(q)>=3 else None
def area(q):return .5*float(np.sum(q[:,0]*np.roll(q[:,1],-1)-np.roll(q[:,0],-1)*q[:,1]))
def around(poly,hole):
    """The same, but the largest piece is always taken first: a stone beside an opening stays one stone, with small bits at most."""
    left=A(poly,float);got=[];todo=list(range(len(hole)))
    while todo and left is not None:
        best=(1e-5,None,None,None,None)
        for i in todo:
            a,b=A(hole[i],float),A(hole[(i+1)%len(hole)],float);w=A((b[1]-a[1],a[0]-b[0]));k=clip(left,a,w);s=0. if k is None else area(k)
            if s>best[0]*1.0001:best=(s,i,k,a,w)
        if best[1] is None:break
        got.append(best[2]);left=clip(left,best[3],-best[4]);todo.remove(best[1])
    return got
def outside(poly,hole):
    """A convex outline less a convex hole: the convex pieces round it (counterclockwise hole)."""
    left=A(poly,float);got=[];n=len(hole)
    for i in range(n):
        a,b=A(hole[i],float),A(hole[(i+1)%n],float);d=b-a;w=A((d[1],-d[0]))
        if left is None:break
        k=clip(left,a,w)
        if k is not None and area(k)>1e-5:got.append(k)
        left=clip(left,a,-w)
    return got
def cuts_of(u,holes):
    """Which edges of a piece lie on the outline of an opening (or on that line drawn on)."""
    u=A(u,float);v=np.roll(u,-1,0);f=np.zeros(len(u),bool)
    for h in holes:
        h=A(h,float);d=unit(np.roll(h,-1,0)-h);n=np.stack([-d[:,1],d[:,0]],1)
        a=np.abs((u[:,None]-h[None])@np.eye(2)@n.T[:,:]).diagonal(axis1=1,axis2=2) if False else np.abs(np.einsum('ijk,jk->ij',u[:,None]-h[None],n));b=np.abs(np.einsum('ijk,jk->ij',v[:,None]-h[None],n));f|=((a<1e-6)&(b<1e-6)).any(1)
    return f
def courses(y,F,x0,x1,z0,z1,rise=.6,long=1.25,holes=(),joint=.012,bevel=.018,mat='Stone',lift=0.,push=.010,every=None,back=.06,small=.11,**k):
    """A wall face laid in courses. holes: convex outlines left open; stones are cut to them. push: how much stones stand proud
    of one another."""
    r=y.r;n=max(1,int(round((z1-z0)/rise)));cuts=z0+(z1-z0)*np.arange(n+1)/n
    if n>2:cuts[1:-1]+=r.uniform(-.10,.10,n-1)*(z1-z0)/n
    for i in range(n):
        a,b=cuts[i],cuts[i+1];w=x1-x0;m=max(1,int(round(w/(long*(b-a)/rise if every is None else every))));e=x0+w*(np.arange(m+1)+(.5 if i%2 else 0))/m;e=e[(e>x0+.12)&(e<x1-.12)];e=np.concatenate([[x0],e+r.uniform(-.12,.12,len(e))*w/m,[x1]])
        for p,q in zip(e[:-1],e[1:]):
            left=[rect(p+joint/2,q-joint/2,a+joint/2,b-joint/2)]
            for h in holes:
                h=A(h,float)
                if h[:,0].max()<p or h[:,0].min()>q or h[:,1].max()<a or h[:,1].min()>b:continue
                left=[c for u in left for c in outside(u,h)]
            t=y.tone();up=lift+r.uniform(-push,push)
            for u in left:
                if area(u)<small*small:
                    if area(u)>1e-4:plain(y,u,F,up-.003,mat,t,.1)
                    continue
                stone(y,u,F,bevel=bevel,lift=up,mat=mat,tone=t,**k)
    # The bed they lie in.
    parts=[rect(x0,x1,z0,z1)]
    for h in holes:parts=[c for u in parts for c in outside(u,A(h,float))]
    for u in parts:plain(y,u,F,lift-back*.55,mat,.12)
def plain(y,poly,F,lift=0.,mat='Stone',tone=.3,wear=0.,rim=0.):
    """A flat face without an edge of its own: mortar, glass, the back of something. rim: a narrow strip along its sides and foot,
    so that the shade of the moulding round it stays there."""
    q=A(poly,float);h,_=y.home();lo,hi=q.min(0),q.max(0);d=hi-lo;seg=99. if mat=='Glass' else .36 if d.max()<6 else 1.;k=np.maximum(1,np.ceil(d/seg-.01)).astype(int)
    if k.max()==1:n=len(q);y.add(F.at(q,lift),F.n,q+h,(wear,tone),np.stack([np.zeros(n-2,int),np.arange(1,n-1),np.arange(2,n)],1),mat);return
    # Cut small enough for the light to be measured across it.
    V=[];T=[];m=0;e=[(q[i],q[(i+1)%len(q)]) for i in range(len(q))];box=len(q)==4 and np.allclose(np.abs(np.roll(q,-1,0)-q).min(1),0)
    X,Y=(lo[i]+d[i]*np.arange(k[i]+1)/k[i] for i in(0,1))
    if rim:
        X=np.concatenate([[lo[0],lo[0]+rim],np.linspace(lo[0]+rim*3,hi[0]-rim*3,max(2,k[0])),[hi[0]-rim,hi[0]]]);Y=np.concatenate([[lo[1],lo[1]+rim],np.linspace(lo[1]+rim*3,hi[1],k[1]+1)]);k=(len(X)-1,len(Y)-1)
    for i in range(k[0]):
        for j in range(k[1]):
            c=rect(X[i],X[i+1],Y[j],Y[j+1])
            if not box:
                for a,b in e:
                    c=clip(c,a,A((a[1]-b[1],b[0]-a[0])))
                    if c is None:break
                if c is None or area(c)<1e-6:continue
            n=len(c);V.append(c);T.append(np.stack([np.full(n-2,m),m+np.arange(1,n-1),m+np.arange(2,n)],1));m+=n
    V=np.concatenate(V);T=np.concatenate(T);_,i,j=np.unique(np.round(V*2000).astype(np.int64)@A([1,10**7]),return_index=True,return_inverse=True);y.add(F.at(V[i],lift),F.n,V[i]+h,(wear,tone),j.reshape(-1)[T],mat)

# ---- Mouldings.
def prof(points,sharp=32):
    """A section as points with normals; it is cut in two where it turns sharply, so arrises stay crisp. points run so that the
    stone lies on the left hand (the outside on the right)."""
    q=A(points,float);q=q[np.concatenate([[True],np.linalg.norm(np.diff(q,axis=0),axis=1)>1e-6])];d=unit(np.diff(q,axis=0));n=np.stack([d[:,1],-d[:,0]],1);Q=[q[0]];N=[n[0]]
    for i in range(1,len(q)-1):
        c=float(np.clip(d[i-1]@d[i],-1,1))
        if math.degrees(math.acos(c))>sharp:Q+=[q[i],q[i]];N+=[n[i-1],n[i]]
        else:Q.append(q[i]);N.append(unit(n[i-1]+n[i]))
    Q.append(q[-1]);N.append(n[-1]);Q=A(Q);N=A(N);return Q,N
def arc(c,r,a0,a1,n=6):
    """Points of a round: centre, radius, from one angle to the other in degrees."""
    t=np.radians(np.linspace(a0,a1,n));return [(c[0]+r*math.cos(x),c[1]+r*math.sin(x)) for x in t]
def mould(y,path,X,Y,section,length=1.1,joint=.010,bevel=.012,mat='Stone',close=False,sharp=32,push=.004,tones=None,ends=True,wear=.55,step=None,cuts=None,caps=None):
    """A moulding along a path, cut from separate blocks. X,Y: at every point of the path, the two directions of the section
    (out of the wall, up). The path is sampled finely enough for its curve; the joints fall between its points."""
    P=A(path,float);n=len(P);X=np.broadcast_to(A(X,float),(n,3));Y=np.broadcast_to(A(Y,float),(n,3));Q,N2=prof(section,sharp);k=len(Q)
    if close:P=np.concatenate([P,P[:1]]);X=np.concatenate([X,X[:1]]);Y=np.concatenate([Y,Y[:1]]);n+=1
    L=np.concatenate([[0],np.cumsum(np.linalg.norm(np.diff(P,axis=0),axis=1))]);T=L[-1];m=max(1,int(round(T/length))) if cuts is None else len(cuts)-1;at=np.linspace(0,T,m+1) if cuts is None else A(cuts,float)
    S=np.concatenate([[0],np.cumsum(np.linalg.norm(np.diff(Q,axis=0),axis=1))]);good=np.diff(S)>1e-7
    f=lambda v,s:np.stack([np.interp(s,L,v[:,i]) for i in range(3)],-1);high=Q@A([.0,1.]);edge=np.ones(k)*.10
    # An arris wears; a hollow does not.
    for i in range(1,k):
        if S[i]-S[i-1]<1e-7:edge[i-1]=edge[i]=1.
    # Both sides of an arris move together, or it would open.
    D2=N2.copy()
    for i in range(1,k):
        if S[i]-S[i-1]<1e-7:D2[i-1]=D2[i]=(N2[i-1]+N2[i])/max(.6,1+float(N2[i-1]@N2[i]))
    for i in range(m):
        a,b=at[i],at[i+1];e=min(bevel,(b-a)*.2);inn=L[(L>a+e*1.5)&(L<b-e*1.5)]
        if step:
            c=np.linspace(a+e,b-e,max(2,int((b-a)/step)+1))[1:-1];inn=np.unique(np.concatenate([inn,c]))
        s=np.concatenate([[a,a+e],inn,[b-e,b]]);p=f(P,s);x=f(X,s);z=f(Y,s);x=unit(x);t=unit(np.gradient(p,axis=0));r=y.r.uniform(-push,push)
        fall=np.full(len(s),r);fall[[0,-1]]=-bevel*.8;q=Q[None]+D2[None]*fall[:,None,None];V=p[:,None]+x[:,None]*q[...,:1]+z[:,None]*q[...,1:]
        W=x[:,None]*N2[None,:,:1]+z[:,None]*N2[None,:,1:];W=np.broadcast_to(W,V.shape).copy();W[0]-=t[0]*.9;W[-1]+=t[-1]*.9
        h,_=y.home();U=np.stack(np.meshgrid(S,s),-1)[...,::-1]+h;tone=y.tone() if tones is None else tones;w=np.broadcast_to(edge,(len(s),k)).copy()*y.r.uniform(.5,1,(len(s),k));w[[0,-1]]=np.maximum(w[[0,-1]],.8);w*=wear
        I=np.arange(len(s)*k).reshape(len(s),k);J=np.nonzero(good)[0];F=[]
        for c in range(len(s)-1):F+=[np.stack([I[c,J],I[c,J+1],I[c+1,J+1]],1),np.stack([I[c,J],I[c+1,J+1],I[c+1,J]],1)]
        F=np.concatenate(F);v=V.reshape(-1,3);nn=W.reshape(-1,3);g=np.cross(v[F[:,1]]-v[F[:,0]],v[F[:,2]]-v[F[:,0]])
        if np.sum(g*nn[F[:,0]])<0:F=F[:,::-1]
        y.add(v,nn,U.reshape(-1,2),np.stack([w.ravel(),np.full(w.size,tone)],1),F,mat)
    # Where it stops in the open its end is a face of its own: caps says at which end.
    for e,s,g in((0,0.,-1),(1,T,1)):
        if not caps or not caps[e]:continue
        i=[0]+[i for i in range(1,k) if S[i]-S[i-1]>1e-7];q=(Q-D2*bevel*.8)[i];q=np.concatenate([q,[[q[-1,0],q[0,1]]]]) if q[0,0]>q[-1,0]+.05 else q;s=A([s]);x=unit(f(X,s))[0];z=f(Y,s)[0];t=unit(P[1]-P[0] if e==0 else P[-1]-P[-2])*g;v=f(P,s)+x*q[:,:1]+z*q[:,1:];F=np.stack([np.zeros(len(q)-2,int),np.arange(1,len(q)-1),np.arange(2,len(q))],1)   # (a foot course is closed down to the ground)
        c=np.cross(v[F[:,1]]-v[0],v[F[:,2]]-v[0]).sum(0);y.add(v,np.broadcast_to(t,v.shape),q+y.home()[0],(.5*wear,y.tone()),F if c@t>0 else F[:,::-1],mat)
def turned(y,o,prof_,seg=24,mat='Stone',axis=(0,0,1),right=(1,0,0),tone=None,wear=.5,sharp=32,a0=0,a1=2*PI,shape=None,uv=1.):
    """A turned piece: the profile (radius, height) from the bottom up, stone on its left. shape(angle): how far out of round."""
    Q,N2=prof(prof_,sharp);k=len(Q);z=unit(axis);x=unit(A(right,float)-z*np.dot(A(right,float),z));w=np.cross(z,x);full=abs(a1-a0-2*PI)<1e-6;th=np.linspace(a0,a1,seg+1);c,s=np.cos(th),np.sin(th)
    k_=np.ones(seg+1) if shape is None else shape(th);R=(x*c[:,None]+w*s[:,None]);V=A(o,float)+R[:,None]*(Q[None,:,:1]*k_[:,None,None])+z*Q[None,:,1:];N=R[:,None]*N2[None,:,:1]+z*N2[None,:,1:]
    if shape is not None:
        dk=np.gradient(k_,th);N=N-(-x*s[:,None]+w*c[:,None])[:,None]*(dk[:,None,None]*np.maximum(N2[None,:,:1],0))
    S=np.concatenate([[0],np.cumsum(np.linalg.norm(np.diff(Q,axis=0),axis=1))]);good=np.nonzero(np.diff(S)>1e-7)[0];h,_=y.home();U=np.stack(np.meshgrid(S,th*max(.05,np.abs(Q[:,0]).max())),-1)[...,::-1]*uv+h
    e=np.full(k,.08)
    for i in range(1,k):
        if S[i]-S[i-1]<1e-7:e[i-1]=e[i]=1.
    W=np.broadcast_to(e,(seg+1,k))*y.r.uniform(.5,1,(seg+1,k))*wear;I=np.arange((seg+1)*k).reshape(seg+1,k);F=[]
    for i in range(seg):F+=[np.stack([I[i,good],I[i+1,good],I[i+1,good+1]],1),np.stack([I[i,good],I[i+1,good+1],I[i,good+1]],1)]
    F=np.concatenate(F);v=V.reshape(-1,3);nn=N.reshape(-1,3);g=np.cross(v[F[:,1]]-v[F[:,0]],v[F[:,2]]-v[F[:,0]])
    if np.sum(g*nn[F[:,0]])<0:F=F[:,::-1]
    y.add(v,nn,U.reshape(-1,2),np.stack([W.ravel(),np.full(W.size,y.tone() if tone is None else tone)],1),F,mat)
def pointed(a,rise,n=12,z=0.):
    """A pointed arch over 2a: from its right springing over the point to the left, in the plane (across, up)."""
    if rise>=a:
        R=(a*a+rise*rise)/(2*a);e=math.asin(min(1,rise/R)) if R>=a else PI/2;e=math.atan2(rise,R-a) if R>a else PI/2;t=np.linspace(0,e,n);q=np.stack([a-R+R*np.cos(t),R*np.sin(t)],1)
    else:
        # A low arch: quick at the springing, long and nearly straight to the point.
        s=np.linspace(0,1,600)**2.;q=even(np.stack([a*(1-s),rise*(1-(1-s)**2.1)**.62],1),n);q[0]=(a,0);q[-1]=(0,rise)
    q=q+A((0.,z));l=q[:-1][::-1]*A((-1.,1));return np.concatenate([q,l])
def even(q,n):
    """A line drawn again with n evenly spaced points."""
    q=A(q,float);L=np.concatenate([[0],np.cumsum(np.linalg.norm(np.diff(q,axis=0),axis=1))]);s=np.linspace(0,L[-1],n);return np.stack([np.interp(s,L,q[:,i]) for i in range(q.shape[1])],1)
def ring(y,q,F,width,depth,count,joint=.012,bevel=.02,mat='Stone',lift=0.,out=None,push=.008,**k):
    """Voussoirs round an opening: q is the line of the opening from right to left, the stones stand width outside it."""
    q=even(q,count*2+1);t=unit(np.gradient(q,axis=0));n=np.stack([t[:,1],-t[:,0]],1)
    for i in range(count):
        a=q[2*i:2*i+3];b=a+n[2*i:2*i+3]*(width if out is None else out[2*i:2*i+3,None]);u=unit(a[-1]-a[0])*joint/2
        s=np.concatenate([b[:1]+u,b[1:2],b[2:]-u,a[2:]-u,a[1:2],a[:1]+u])
        if area(s)<0:s=s[::-1]
        stone(y,s,F,bevel=bevel,lift=lift+y.r.uniform(-push,push),mat=mat,sink=depth,**k)
def box(y,o,size,turn=0.,bevel=.02,mat='Stone',tone=None,faces='nsewt',jag=.35,chip=.04,seg=.5,tilt=0.,wear=.7):
    """A block standing free: centre of its foot, (width, depth, height), turned about the upright. faces: north, south, east,
    west, top, bottom."""
    w,d,h=size;c,s=math.cos(turn),math.sin(turn);X=v3(c,s,0);Y=v3(-s,c,0);Z=v3(0,0,1.);o=A(o,float);t=y.tone() if tone is None else tone;m=o+Z*h/2
    for f in faces:
        n,x,u,a,b,e={'s':(-Y,X,Z,w,h,d),'n':(Y,-X,Z,w,h,d),'e':(X,Y,Z,d,h,w),'w':(-X,-Y,Z,d,h,w),'t':(Z,X,Y,w,d,h),'b':(-Z,X,-Y,w,d,h)}[f]
        stone(y,rect(-a/2,a/2,-b/2,b/2),Plane(m+n*e/2,x,u),bevel=bevel,mat=mat,tone=t,sink=0,jag=jag,chip=chip,seg=seg,tilt=tilt,wear=wear,soft=.5)

# ---- Sections taken round a plan.
def skirt(y,corners,section,z=0.,blocks=1.2,joint=.010,bevel=.012,mat='Stone',close=True,sharp=32,wear=.6,tones=None,push=.003,step=None):
    """A section (out, up) taken round a plan with mitred corners (counterclockwise from above; the stone inside). blocks: how
    long its stones are. An open plan keeps its first and last edge square."""
    c=A(corners,float);n=len(c);Q,N2=prof(section,sharp);k=len(Q);d=unit(np.roll(c,-1,0)-c);o=np.stack([d[:,1],-d[:,0]],1);p=np.roll(o,1,0);m=(p+o)/np.maximum(1+np.sum(p*o,1),.25)[:,None]
    if not close:m[0]=o[0];m[-1]=o[-2]
    S=np.concatenate([[0],np.cumsum(np.linalg.norm(np.diff(Q,axis=0),axis=1))]);good=np.nonzero(np.diff(S)>1e-7)[0];edge=np.full(k,.08)
    for i in range(1,k):
        if S[i]-S[i-1]<1e-7:edge[i-1]=edge[i]=1.
    D2=N2.copy()
    for i in range(1,k):
        if S[i]-S[i-1]<1e-7:D2[i-1]=D2[i]=(N2[i-1]+N2[i])/max(.6,1+float(N2[i-1]@N2[i]))
    for e in range(n if close else n-1):
        a,b=c[e],c[(e+1)%n];L=np.linalg.norm(b-a);w=max(1,int(round(L/blocks)));at=np.linspace(0,1,w+1);at[1:-1]+=y.r.uniform(-.12,.12,w-1)/w
        for i in range(w):
            t=[at[i],at[i+1]];g=min(bevel/L,.2/w);s=[t[0]]+([t[0]+g] if i else [])
            if step:s+=list(np.linspace(t[0]+g,t[1]-g,max(2,int((t[1]-t[0])*L/step)+1))[1:-1])
            s+=([t[1]-g] if i<w-1 else [])+[t[1]];s=A(s);low=np.full(len(s),y.r.uniform(-push,push) if w>1 else 0.)
            if i:low[0]=-bevel*.8
            else:low[0]=0
            if i<w-1:low[-1]=-bevel*.8
            else:low[-1]=0
            q=Q[None]+D2[None]*low[:,None,None]
            A0=a+m[e]*q[...,:1];B0=b+m[(e+1)%n]*q[...,:1];xy=A0+(B0-A0)*s[:,None,None];V=np.concatenate([xy,q[...,1:]+z],-1)
            W=np.concatenate([np.broadcast_to(o[e],(k,2))*N2[:,:1],N2[:,1:]],1);W=np.broadcast_to(W[None],V.shape).copy();t2=A([*d[e],0.])
            if i:W[0]-=t2*.9
            if i<w-1:W[-1]+=t2*.9
            h,_=y.home();U=np.stack(np.meshgrid(S,s*L),-1)[...,::-1]+h;q0=np.broadcast_to(edge,(len(s),k)).copy()*y.r.uniform(.5,1,(len(s),k));q0[[0,-1]]=np.maximum(q0[[0,-1]],.8)
            I=np.arange(len(s)*k).reshape(len(s),k);F=[]
            for x in range(len(s)-1):F+=[np.stack([I[x,good],I[x+1,good],I[x+1,good+1]],1),np.stack([I[x,good],I[x+1,good+1],I[x,good+1]],1)]
            y.add(V,W.reshape(-1,3),U.reshape(-1,2),np.stack([q0.ravel()*wear,np.full(q0.size,y.tone() if tones is None else tones)],1),np.concatenate(F),mat)
def cluster(core,shafts,each=.16):
    """The plan of a clustered pier: which shaft stands furthest out in every direction. Arcs of points and normals; where two
    meet the arris stays sharp. shafts: (distance, direction in degrees, radius)."""
    th=np.arange(7200)*2*PI/7200;R=[np.full(7200,core)]
    for d,f,r in shafts:
        a=th-math.radians(f);q=r*r-(d*np.sin(a))**2;R.append(np.where((q>0)&(np.cos(a)>0),d*np.cos(a)+np.sqrt(np.maximum(q,0)),0))
    R=A(R);w=np.argmax(R,0);cut=np.nonzero(w!=np.roll(w,1))[0]
    if not len(cut):t=np.arange(33)*2*PI/32;n=np.stack([np.cos(t),np.sin(t)],1);return [(n*core,n)]
    arcs=[]
    for i,a in enumerate(cut):
        b=cut[(i+1)%len(cut)];b=b+7200 if b<=a else b;k=w[a%7200];c=np.zeros(2);r=core
        if k:d,f,r=shafts[k-1];c=d*A([math.cos(math.radians(f)),math.sin(math.radians(f))])
        p=lambda j:R[k][(j%7200)]*A([math.cos(th[j%7200]),math.sin(th[j%7200])]);u,v=p(a)-c,p(b-1)-c;x=math.atan2(u[1],u[0]);z=math.atan2(v[1],v[0]);z=z+2*PI if z<x else z
        t=np.linspace(x,z,max(2,int(math.ceil((z-x)*r/each))+1));n=np.stack([np.cos(t),np.sin(t)],1);arcs.append((c+r*n,n))
    for i in range(len(arcs)):
        p,q=arcs[i][0],arcs[(i+1)%len(arcs)][0];p[-1]=q[0]=(p[-1]+q[0])/2                   # no slit where two shafts meet
    return arcs
def drums(y,o,arcs,zs,joint=.010,bevel=.014,mat='Stone',wear=.6,push=.004,grow=None):
    """A clustered shaft laid in courses. grow(z): how far the plan swells at a height."""
    o=A(o,float);L=[np.concatenate([[0],np.cumsum(np.linalg.norm(np.diff(p,axis=0),axis=1))]) for p,_ in arcs];D=[n.copy() for _,n in arcs]
    for i in range(len(arcs)):
        j=(i+1)%len(arcs)
        if np.linalg.norm(arcs[i][0][-1]-arcs[j][0][0])<.004:a,b=arcs[i][1][-1],arcs[j][1][0];D[i][-1]=D[j][0]=(a+b)/max(.6,1+float(a@b))
    for z0,z1 in zip(zs[:-1],zs[1:]):
        z=A([z0,z0+bevel,z1-bevel,z1]);r=y.r.uniform(-push,push);off=A([-bevel*.8,r,r,-bevel*.8])+(A([grow(v) for v in z]) if grow else 0);tone=y.tone();h,_=y.home();run=0
        for (p,n),l,d in zip(arcs,L,D):
            m=len(p);V=np.concatenate([p[None]+d[None]*off[:,None,None],np.broadcast_to(z[:,None,None],(4,m,1))],-1)+o;W=np.concatenate([np.broadcast_to(n[None],(4,m,2)),np.zeros((4,m,1))],-1).copy();W[0,:,2]=-.9;W[3,:,2]=.9
            U=np.stack(np.meshgrid(l+run,z),-1)+h;run+=l[-1];w=np.full((4,m),.14);w[:,[0,-1]]=.05;w[[0,3]]=.9;w=w*y.r.uniform(.5,1,(4,m))*wear;I=np.arange(4*m).reshape(4,m);F=[]
            for i in range(3):F+=[np.stack([I[i,:-1],I[i,1:],I[i+1,1:]],1),np.stack([I[i,:-1],I[i+1,1:],I[i+1,:-1]],1)]
            y.add(V,W.reshape(-1,3),U.reshape(-1,2),np.stack([w.ravel(),np.full(w.size,tone)],1),np.concatenate(F),mat)
def ringed(y,o,arcs,section,z=0.,mat='Stone',wear=.6,sharp=32,tone=None):
    """A section (out, up) taken round the plan of a clustered pier."""
    Q,N2=prof(section,sharp);k=len(Q);o=A(o,float);S=np.concatenate([[0],np.cumsum(np.linalg.norm(np.diff(Q,axis=0),axis=1))]);good=np.nonzero(np.diff(S)>1e-7)[0];edge=np.full(k,.08);tone=y.tone() if tone is None else tone;h,_=y.home();run=0
    for i in range(1,k):
        if S[i]-S[i-1]<1e-7:edge[i-1]=edge[i]=1.
    for p,n in arcs:
        m=len(p);V=np.concatenate([p[:,None]+n[:,None]*Q[None,:,:1],np.broadcast_to(Q[None,:,1:]+z,(m,k,1))],-1)+o;W=np.concatenate([n[:,None]*N2[None,:,:1],np.broadcast_to(N2[None,:,1:],(m,k,1))],-1)
        l=np.concatenate([[0],np.cumsum(np.linalg.norm(np.diff(p,axis=0),axis=1))]);U=np.stack(np.meshgrid(S,l+run),-1)[...,::-1]+h;run+=l[-1];w=np.broadcast_to(edge,(m,k))*y.r.uniform(.5,1,(m,k))*wear;I=np.arange(m*k).reshape(m,k);F=[]
        for i in range(m-1):F+=[np.stack([I[i,good],I[i+1,good],I[i+1,good+1]],1),np.stack([I[i,good],I[i+1,good+1],I[i,good+1]],1)]
        y.add(V,W.reshape(-1,3),U.reshape(-1,2),np.stack([w.ravel(),np.full(w.size,tone)],1),np.concatenate(F),mat)
def grid(y,V,mat='Stone',tone=.5,wear=.15,uv=None,flip=False,N=None):
    """A sheet of points (rows, columns, 3) with smooth normals of its own."""
    V=A(V,float);n,m=V.shape[:2];du=np.gradient(V,axis=1);dv=np.gradient(V,axis=0);W=unit(np.cross(du,dv)) if N is None else N
    if flip and N is None:W=-W
    if uv is None:
        a=np.concatenate([np.zeros((n,1)),np.cumsum(np.linalg.norm(np.diff(V,axis=1),axis=2),1)],1);b=np.concatenate([np.zeros((1,m)),np.cumsum(np.linalg.norm(np.diff(V,axis=0),axis=2),0)],0);uv=np.stack([a,b],-1)+y.home()[0]
    I=np.arange(n*m).reshape(n,m);a,b,c,d=I[:-1,:-1].ravel(),I[:-1,1:].ravel(),I[1:,1:].ravel(),I[1:,:-1].ravel();F=np.concatenate([np.stack([a,b,c],1),np.stack([a,c,d],1)]);F=F[:,::-1] if flip else F
    w=np.broadcast_to(A(wear,float),(n,m));t=np.broadcast_to(A(tone,float),(n,m));y.add(V,W.reshape(-1,3),A(uv,float).reshape(-1,2),np.stack([w.ravel(),t.ravel()],1),F,mat)
def leaf(y,o,out,up,h,w,curl=.5,lean=.12,mat='Stone',n=8,tone=.5,lobes=2,wear=.9):
    """A carved leaf that climbs a bell and rolls over at its tip: o its foot, out and up its two directions, h its height."""
    o=A(o,float);x=unit(out);z=unit(up);s=np.cross(z,x);t=np.linspace(0,1,n);k=.68
    # Up along the bell first, then the tip turns outward and down.
    a=np.where(t<k,lean*t/k,lean+(t-k)/(1-k)*PI*(.55+curl));ds=h*np.where(t<k,1.,.62)/(n-1);px=np.concatenate([[0],np.cumsum(np.sin((a[1:]+a[:-1])/2)*ds[1:])]);pz=np.concatenate([[0],np.cumsum(np.cos((a[1:]+a[:-1])/2)*ds[1:])])
    b=w*np.interp(t,[0,.3,.55,.72,.88,1.],[.50,.72,1.,.86,.58,.26])*(1+.10*np.sin(t*lobes*2*PI));u=A([-1,-.62,-.12,.12,.62,1.]);rib=A([-.16,.02,.10,.10,.02,-.16])*w
    nx=np.cos(a);nz=-np.sin(a);V=o+s*(u[None,:,None]*b[:,None,None])+x*(px[:,None]+rib[None]*nx[:,None])[...,None]+z*(pz[:,None]+rib[None]*nz[:,None])[...,None]
    e=np.broadcast_to(A([1,.35,.7,.7,.35,1.])*wear,(n,6)).copy();e[-1]=wear;grid(y,V,mat,tone,e)
    # Its underside where the tip hangs free.
    j=max(0,int(k*n)-1);grid(y,(V-(x*nx[:,None]+z*nz[:,None])[:,None]*.035*h)[j:],mat,tone,.1,flip=True)
