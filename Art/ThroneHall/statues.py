# The kings who sat here before him, in stone. His own harness is posed, everything on it is gathered into one solid three
# centimetres thick at the least (so what is thin on armour is stout in stone), and that solid is thinned to some twenty
# thousand faces. What the thinning loses comes back as a picture for each figure: which way the harness itself faces at every
# point of the stone, and how deep that point lies. Shapes are kept in statues.npz; the pictures belong to them.
#   blender -b --factory-startup --python statues.py -- <folder>    makes statues.npz and Statue_*.png (about three minutes)
import numpy as np,math,os,sys
HERE=os.path.dirname(os.path.abspath(__file__));sys.path.insert(0,HERE);sys.dont_write_bytecode=True;CELL=.016;SCALE=.80;WORN=1.1
def samples(P,F,step):
    """Points spread over triangles no further apart than step."""
    a,b,c=P[F[:,0]],P[F[:,1]],P[F[:,2]];l=np.maximum.reduce([np.linalg.norm(a-b,axis=1),np.linalg.norm(b-c,axis=1),np.linalg.norm(c-a,axis=1)]);k=np.maximum(1,np.ceil(l/step)).astype(int);out=[]
    for n in np.unique(k):
        i,j=np.meshgrid(np.arange(n+1),np.arange(n+1));m=i+j<=n;u=(i[m]/n)[None,:,None];v=(j[m]/n)[None,:,None];t=np.nonzero(k==n)[0]
        for q in np.array_split(t,max(1,len(t)*m.sum()//400000)):out.append((a[q][:,None]*(1-u-v)+b[q][:,None]*u+c[q][:,None]*v).reshape(-1,3))
    return np.concatenate(out)
def field(P,r,grid=None):
    """Distance to the nearest point, exact within r."""
    lo,n=grid or (P.min(0)-r*3-CELL,None);n=np.ceil((P.max(0)+r*3+CELL-lo)/CELL).astype(int)+1 if n is None else np.array(n);D=np.full(n.prod(),9.,np.float32);q=(P-lo)/CELL;b=np.round(q).astype(int);k=int(math.ceil(r/CELL))+1
    # One point per tenth of a cell is enough.
    _,i=np.unique(np.round(q*3).astype(np.int64)@np.array([1,10**4,10**8]),return_index=True);q=q[i];b=b[i]
    for x in range(-k,k+1):
        for y in range(-k,k+1):
            for z in range(-k,k+1):
                c=b+(x,y,z);d=np.linalg.norm(q-c,axis=1)*CELL;m=d<r+CELL*1.8
                if m.any():np.minimum.at(D,np.ravel_multi_index(c[m].T,n),d[m].astype(np.float32))
    return D.reshape(n),lo
def aired(solid):
    """Everything the air outside can reach."""
    free=~solid;air=np.zeros_like(free);air[0]=air[-1]=True;air[:,0]=air[:,-1]=True;air[:,:,0]=air[:,:,-1]=True;air&=free;last=0
    while True:
        for ax in range(3):
            for s in(1,-1):
                # A sweep along an axis carries the air as far as it goes.
                a=np.moveaxis(air,ax,0);f=np.moveaxis(free,ax,0);r=range(1,a.shape[0]) if s>0 else range(a.shape[0]-2,-1,-1)
                for i in r:a[i]|=a[i-s]&f[i]
        n=int(air.sum())
        if n==last:return air
        last=n
def nets(S,lo,cell=CELL):
    """Surface of S<0: one point in every cell the surface crosses."""
    n=np.array(S.shape);I=S<0;c=np.zeros(n-1,int)
    for d in np.ndindex(2,2,2):c+=I[d[0]:n[0]-1+d[0],d[1]:n[1]-1+d[1],d[2]:n[2]-1+d[2]]
    act=(c>0)&(c<8);ids=np.full(n-1,-1);w=np.argwhere(act);ids[act]=np.arange(len(w));A_=np.zeros((len(w),3));m=np.zeros(len(w))
    for ax in range(3):
        o=[x for x in range(3) if x!=ax];e=np.eye(3,dtype=int)[ax]
        for d in np.ndindex(2,2):
            s=np.zeros(3,int);s[o]=d;p=w+s;a=S[tuple(p.T)];b=S[tuple((p+e).T)];k=(a<0)!=(b<0);t=np.where(k,a/np.where(k,a-b,1),0);A_+=np.where(k[:,None],p+e*t[:,None],0);m+=k
    V=A_/m[:,None]*cell+lo;F=[]
    for ax in range(3):
        u,v=[x for x in range(3) if x!=ax];e=np.eye(3,dtype=int);a=np.moveaxis(I,ax,0);k=np.argwhere(a[:-1]!=a[1:]);g=np.zeros_like(k);g[:,ax]=k[:,0];g[:,[u,v]]=k[:,1:];k=g;k=k[(k[:,u]>0)&(k[:,v]>0)&(k[:,u]<n[u]-1)&(k[:,v]<n[v]-1)]
        q=[ids[tuple((k-e[u]*i-e[v]*j).T)] for i,j in((0,0),(1,0),(1,1),(0,1))];s=I[tuple(k.T)];s=s if ax!=1 else ~s;q=np.stack(q,1);q=np.where(s[:,None],q,q[:,::-1]);q=q[(q>=0).all(1)];F.append(q)
    return V,np.concatenate(F)
def carve(P,F,cut=None,r=.018,R=.044):
    # Swollen until every gap a chisel could not have reached has closed, then taken back to a skin's breadth.
    p=samples(P,F,CELL*.8);D,lo=field(p,R);air=aired(D<R);S=np.where(air,D-R,-np.maximum(np.abs(D-R),.002)).astype(np.float32);skin,_=nets(S,lo);E,_=field(skin,R-r+CELL,(lo,S.shape));S=np.where(S<0,R-r-E,R-r+E).astype(np.float32)
    # The chisel rounds what the smith had made sharp.
    for ax in range(3):S=(np.roll(S,1,ax)+10*S+np.roll(S,-1,ax))/12
    if cut is not None:
        g=np.stack(np.meshgrid(*[np.arange(k)*CELL+l for k,l in zip(S.shape,lo)],indexing='ij'),-1);S=np.maximum(S,cut(g).astype(np.float32))
    S[0]=S[-1]=S[:,0]=S[:,-1]=1;S[:,:,0]=S[:,:,-1]=1;return nets(S,lo)
def rough(g,s=1.,seed=3):
    """Broken stone: a few waves of different lengths."""
    r=np.random.default_rng(seed);v=0
    for k in range(7):
        d=r.normal(size=3);d/=np.linalg.norm(d);f=(2.1*1.7**k)*s;v=v+np.sin(g@d*f+r.uniform(0,6))*(.10/1.55**k)
    return v
def gather(obs,name):
    """Meshes as one object of one plain stuff."""
    import bpy
    for o in obs:
        bpy.context.scene.collection.objects.link(o);o.data.materials.clear()
    for o in bpy.context.scene.objects:o.select_set(False)
    for o in obs:o.select_set(True)
    bpy.context.view_layer.objects.active=obs[0]
    if len(obs)>1:bpy.ops.object.join()
    obs[0].name=name;return obs[0]
SIZE=2048
def picture(low,solid,harness,path):
    """The harness seen from every point of the thinned stone: red, green, blue which way it faces (x, up, y of the figure),
    alpha how open it lies within a hand's breadth. Where no harness lies under the stone (a break) the solid is asked."""
    import bpy
    s=bpy.context.scene;s.render.engine='CYCLES';s.cycles.use_denoising=False;w=s.world or bpy.data.worlds.new('w');s.world=w;w.light_settings.distance=.16
    im=bpy.data.images.new('bake',SIZE,SIZE,alpha=False,float_buffer=True);im.colorspace_settings.name='Non-Color'
    m=bpy.data.materials.new('low');m.use_nodes=True;t=m.node_tree;n=t.nodes.new('ShaderNodeTexImage');n.image=im;t.nodes.active=n;low.data.materials.clear();low.data.materials.append(m)
    e=bpy.data.materials.new('lit');e.use_nodes=True;t=e.node_tree;t.nodes.clear();a=t.nodes.new('ShaderNodeEmission');b=t.nodes.new('ShaderNodeOutputMaterial');t.links.new(a.outputs[0],b.inputs[0])
    for o in(solid,harness):o.data.materials.clear();o.data.materials.append(e)
    def shoot(src,kind,samples,**k):
        for o in s.objects:o.hide_render=o not in(low,src);o.select_set(o in(low,src))
        low.hide_render=False;bpy.context.view_layer.objects.active=low;s.cycles.samples=samples
        bpy.ops.object.bake(type=kind,use_selected_to_active=True,cage_extrusion=.04,max_ray_distance=.15,margin=12,margin_type='EXTEND',**k);q=np.empty(SIZE*SIZE*4,np.float32);im.pixels.foreach_get(q);return q.reshape(SIZE,SIZE,4)[...,:3].copy()
    un=lambda q:q*2-1
    A1=un(shoot(harness,'NORMAL',8,normal_space='OBJECT'));H=shoot(harness,'EMIT',4)[...,0];O1=shoot(harness,'AO',64)[...,0];B1=un(shoot(solid,'NORMAL',4,normal_space='OBJECT'));O2=shoot(solid,'AO',32)[...,0]
    u=lambda q:q/np.maximum(np.linalg.norm(q,axis=-1,keepdims=True),1e-6);A1,B1=u(A1),u(B1);ok=(H>.6)&((A1*B1).sum(-1)>.15);N=np.where(ok[...,None],u(A1*.92+B1*.08),B1);O=np.where(ok,O1,O2)
    print('PICTURE %s: harness under %.0f %% of it'%(os.path.basename(path),100*ok[np.abs(B1+3**-.5).max(-1)>.01].mean()),flush=True)
    from skin import save
    save(path,np.concatenate([(N[...,[0,2,1]]*.5+.5),np.clip(O,.05,1)[...,None]],-1));bpy.data.images.remove(im)
def main():
    import bpy
    folder=sys.argv[sys.argv.index('--')+1] if '--' in sys.argv else None
    sys.path.insert(0,os.path.join(HERE,'..','Sovereign'));sys.dont_write_bytecode=True;import rig,pose;from moves import p,b,ft,SAL
    arm=rig.build(skip=('edge','socket','ember'),shaded=False);king=pose.King(arm);import mathutils
    WARD=p(hip=(0,.0,2.80),hipr=(0,0,0),waist=(2,0,0),head=(20,0,0),G=(.0,1.34,3.10),blade=b(0,-88.5,90),two=1.0,rev=1,revL=1,L=(-.4,1.0,3.2),footR=ft(.55,-.05,-24),footL=ft(-.55,.05,22),elR=(1,-.1,.1),elL=(-1,-.1,.1))
    JUDGE=dict(SAL,hip=(0,0,2.80),hipr=(0,0,0),waist=(0,0,0),head=(10,0,0),G=(.0,1.06,3.62),blade=b(0,88,90),two=1.,L=(-.4,1.,3.3),footR=ft(.50,-.10,-20),footL=ft(-.50,.10,16),elR=(1,-.2,-.35),elL=(-1,-.2,-.35),wind=0)
    out={};own={}
    for name,P0 in(('Ward',WARD),('Judge',JUDGE)):
        own[name]=[]
        sol,_=king.run(name,[(0,P0,'io'),(.4,P0,'io')]);king.last={};king.show(*sol[0]);bpy.context.view_layer.update();dg=bpy.context.evaluated_depsgraph_get();V=[];F=[];n=0
        for o in bpy.context.scene.objects:
            if o.type!='MESH' or o.name in('Ember','Socket','Edge'):continue
            e=o.evaluated_get(dg);m=e.to_mesh();m.calc_loop_triangles();q=np.empty(len(m.vertices)*3,np.float32);m.vertices.foreach_get('co',q);q=q.reshape(-1,3)@np.array(e.matrix_world.to_3x3()).T+np.array(e.matrix_world.translation);t=np.empty(len(m.loop_triangles)*3,np.int32);m.loop_triangles.foreach_get('vertices',t);V.append(q);F.append(t.reshape(-1,3)+n);n+=len(q);e.to_mesh_clear();c=bpy.data.objects.new('own',bpy.data.meshes.new_from_object(e,depsgraph=dg));c.matrix_world=e.matrix_world.copy();own[name].append(c)
        out[name]=(np.concatenate(V),np.concatenate(F))
    done={}
    if folder:
        for o in list(bpy.context.scene.objects):bpy.data.objects.remove(o)
        import light;light.device();bpy.context.scene.render.engine='CYCLES';bpy.context.scene.cycles.device='GPU';own={k:gather(v,k+' harness') for k,v in own.items()};c=own['Ward'].copy();c.data=c.data.copy();bpy.context.scene.collection.objects.link(c);own['Broken']=c
    # The third has lost his head and his sword arm, and the blade is broken short.
    def lost(g):
        a=(g-np.array([.05,0,4.42]))@np.array([.35,.05,.93])+rough(g,1.4);b_=(g-np.array([-.92,0,3.55]))@np.array([-.96,.1,.24])+rough(g,1.6,9);c=(g-np.array([0.,-1.0,1.55]))@np.array([.2,0,-.97])+rough(g,2.2,5)*.6;return np.maximum(np.maximum(a,b_),np.where((g[...,1]<-.62),c,-1.)*0+np.where((g[...,1]<-.80)&(g[...,2]<2.2),np.minimum(c,1.),-1.))
    for name,(P,F),cut,want in(('Ward',out['Ward'],None,24000),("Judge",out["Judge"],None,24000),("Broken",out["Ward"],lost,21000)):
        V,Q=carve(P,F,cut);me=bpy.data.meshes.new(name);me.from_pydata(V.tolist(),[],Q.tolist());me.update();o=bpy.data.objects.new(name,me);bpy.context.scene.collection.objects.link(o)
        # Loose crumbs go.
        import bmesh
        bm=bmesh.new();bm.from_mesh(me);bm.verts.ensure_lookup_table();seen=set();parts=[]
        for v in bm.verts:
            if v.index in seen:continue
            st=[v];seen.add(v.index);g=[]
            while st:
                x=st.pop();g.append(x)
                for ed in x.link_edges:
                    y=ed.other_vert(x)
                    if y.index not in seen:seen.add(y.index);st.append(y)
            parts.append(g)
        big=max(len(g) for g in parts);bmesh.ops.delete(bm,geom=[v for g in parts if len(g)<big*.02 for v in g],context='VERTS');bmesh.ops.recalc_face_normals(bm,faces=bm.faces);bm.to_mesh(me);bm.free()
        full=len(me.polygons)*2;mod=o.modifiers.new('d','DECIMATE');mod.ratio=min(1,want/full);mod.use_collapse_triangulate=True;s=bpy.context.evaluated_depsgraph_get();e=o.evaluated_get(s);m=e.to_mesh();m.calc_loop_triangles();q=np.empty(len(m.vertices)*3,np.float32);m.vertices.foreach_get('co',q);q=q.reshape(-1,3);t=np.empty(len(m.loop_triangles)*3,np.int32);m.loop_triangles.foreach_get('vertices',t);t=t.reshape(-1,3);uv=np.zeros((len(q),2),np.float32)
        if folder:
            # Unwrapped, pictured; then a point for every corner that lies elsewhere on the picture.
            low=bpy.data.objects.new(name+' low',bpy.data.meshes.new_from_object(e,depsgraph=s));bpy.context.scene.collection.objects.link(low)
            for x in bpy.context.scene.objects:x.select_set(x==low)
            bpy.context.view_layer.objects.active=low;bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.uv.smart_project(angle_limit=math.radians(66),island_margin=.0018,area_weight=.2);bpy.ops.object.mode_set(mode='OBJECT')
            low.data.polygons.foreach_set('use_smooth',np.ones(len(low.data.polygons),bool));solid=bpy.data.objects.new(name+' solid',me);bpy.context.scene.collection.objects.link(solid);me.polygons.foreach_set('use_smooth',np.ones(len(me.polygons),bool))
            if cut is not None:
                bm=bmesh.new();bm.from_mesh(own[name].data);c=np.array([own[name].matrix_world@f.calc_center_median() for f in bm.faces]);gone=cut(c)>-.02;bm.faces.ensure_lookup_table();bmesh.ops.delete(bm,geom=[bm.faces[i] for i in np.nonzero(gone)[0]],context='FACES');bm.to_mesh(own[name].data);bm.free()
            picture(low,solid,own[name],os.path.join(folder,'Statue_%s.png'%name));lm=low.data;L=np.empty(len(lm.loops)*2,np.float32);lm.uv_layers.active.data.foreach_get('uv',L);L=L.reshape(-1,2);k=np.empty(len(lm.loops),np.int32);lm.loops.foreach_get('vertex_index',k);lm.calc_loop_triangles();w=np.empty(len(lm.loop_triangles)*3,np.int32);lm.loop_triangles.foreach_get('loops',w);z=L[w].reshape(-1,3,2);print('UNWRAPPED %s: %.0f %% of the picture is used'%(name,50*np.abs((z[:,1,0]-z[:,0,0])*(z[:,2,1]-z[:,0,1])-(z[:,1,1]-z[:,0,1])*(z[:,2,0]-z[:,0,0])).sum()))
            key=np.concatenate([k[:,None].astype(np.int64),np.round(L*16384).astype(np.int64)],1);_,i,j=np.unique(key,axis=0,return_index=True,return_inverse=True);q0=np.empty(len(lm.vertices)*3,np.float32);lm.vertices.foreach_get('co',q0);q=q0.reshape(-1,3)[k[i]];uv=L[i];t=j.reshape(-1)[w].reshape(-1,3).astype(np.int32)
            for x in(low,solid):bpy.data.objects.remove(x)
        # Its shading comes from the full solid.
        N0=np.empty(len(me.vertices)*3,np.float32);me.vertices.foreach_get('normal',N0);N0=N0.reshape(-1,3);kd=mathutils.kdtree.KDTree(len(me.vertices))
        for i,v in enumerate(me.vertices):kd.insert(v.co,i)
        kd.balance();N=np.array([np.mean([N0[k] for _,k,_ in kd.find_n(v,5)],axis=0) for v in q]);N/=np.maximum(np.linalg.norm(N,axis=1,keepdims=True),1e-6)
        # How far each point stands out from what is round it: arrises and folds, which hands and weather have rubbed pale.
        VV=np.empty(len(me.vertices)*3,np.float32);me.vertices.foreach_get('co',VV);VV=VV.reshape(-1,3);ee=np.empty(len(me.edges)*2,np.int32);me.edges.foreach_get('vertices',ee);ee=ee.reshape(-1,2);M0=VV.copy()
        for _ in range(7):
            s0=np.zeros_like(M0);c0=np.bincount(ee.ravel(),minlength=len(M0)).astype(np.float32)
            for x in range(3):s0[:,x]=np.bincount(ee[:,0],M0[ee[:,1],x],len(M0))+np.bincount(ee[:,1],M0[ee[:,0],x],len(M0))
            M0=.35*M0+.65*s0/np.maximum(c0,1)[:,None]
        out0=np.sum((VV-M0)*N0,1)/CELL;C=np.array([np.mean([out0[k] for _,k,_ in kd.find_n(v,4)]) for v in q])
        done[name+'P']=q;done[name+'N']=N.astype(np.float32);done[name+'F']=t;done[name+'C']=C.astype(np.float32);done[name+'U']=uv;print('OUT',np.percentile(C,[1,10,50,90,99]).round(3));print('STATUE %-7s %d faces from %d, %.2f m high'%(name,len(t),full,q[:,2].max()-q[:,2].min()),len(q),'points',flush=True);bpy.data.objects.remove(o)
    np.savez_compressed(os.path.join(HERE,'statues.npz'),**done)

# ---- What the hall uses.
from masonry import *
def plinth(y,w=.92,d=.86,h=1.22):
    """The foot of a statue: base, die with a name cut in it, cap."""
    c=[(-w,-d),(w,-d),(w,d),(-w,d)];skirt(y,c,[(.10,0),(.10,.20),(.06,.25)]+arc((.03,.29),.04,-60,100,4)+[(-.02,.35),(-.02,.94),(.0,.97)]+arc((.02,1.02),.045,-90,60,4)+[(.08,1.08),(.10,1.10),(.10,1.18),(.07,h),(-.3,h)],0,blocks=2.2,wear=1.);stone(y,rect(-w+.02,w-.02,-d+.02,d-.02),ground(h),bevel=.012,sink=0,seg=.6,tilt=0,mat='Stone')
    G=Plane((0,-d+.02,0),(1,0,0),(0,0,1));mould(y,G.at(A([(-.62,.46),(.62,.46),(.62,.84),(-.62,.84),(-.62,.46)])),G.n,G.way(unit(A([(-1,-1),(1,-1),(1,1),(-1,1),(-1,-1)],float))),[(-.0,-.02),(.022,-.012),(.022,.012),(.0,.03)],length=99,bevel=.001,mat='Bronze',wear=1)
    # A bronze plate with his name and deeds in raised letters nobody reads any more.
    X,Z=np.meshgrid([-.612,-.585,-.30,0,.30,.585,.612],[.468,.495,.65,.805,.832]);grid(y,G.at(np.stack([X.ravel(),Z.ravel()],1),.004).reshape(5,7,3),'Bronze',.42,.12,flip=False);r=np.random.default_rng(int(y.r.integers(1<<30)));runes(y,G,-.50,.50,.735,.062,r);runes(y,G,-.545,.545,.625,.045,r);runes(y,G,-.545,r.uniform(.2,.5),.535,.045,r)
def runes(y,G,x0,x1,z,h,r,lift=.004):
    """A line of the old letters: a stave and one or two strokes each, standing a few millimetres proud."""
    x=x0;w=h*.17
    def stroke(a,b):
        a,b=A(a,float),A(b,float);d=unit(b-a);s=A([-d[1],d[0]])*w/2;e=d*w*.35
        for k in(1,-1):
            q=A([a-e+s*k,b+e+s*k,b-e*.6,a+e*.6]);P=G.at(q,A([lift,lift,lift+w*.55,lift+w*.55]));P=P if k<0 else P[::-1];n=unit(np.cross(P[1]-P[0],P[2]-P[0]));y.add(P,np.broadcast_to(n,(4,3)),q if k<0 else q[::-1],(.9,.62),[(0,1,2),(0,2,3)],'Bronze')
    while x<x1-h*.4:
        if r.random()<.14:x+=h*.75;continue
        k=int(r.integers(8));m=h*r.uniform(.46,.6);stroke((x,z),(x,z+h))
        for a,b in(((0,1),(1,.62)),((0,.62),(1,.24))) if k==0 else (((0,.95),(1,.5)),((1,.5),(0,.12))) if k==1 else (((0,.5),(1,1.)),) if k==2 else (((0,.35),(1,.8)),((1,0),(1,1.))) if k==3 else (((0,1.),(1,.7)),((1,0),(1,.7))) if k==4 else (((0,.55),(1,1.)),((0,.55),(1,0.))) if k==5 else (((-.5,.7),(.5,.7)),) if k==6 else (((0,0.),(1,.35)),((0,.65),(1,1.))):stroke((x+a[0]*m,z+a[1]*h),(x+b[0]*m,z+b[1]*h))
        x+=(h*.42 if k==6 else m)+h*.36
def candles(y,at,n,spread,seed_=0,low=.05,high=.22):
    """Wax: burnt down to different heights, run together at the foot. Returns the tips, where a flame may stand."""
    r=y.r;tips=[]
    for i in range(n):
        o=A(at,float)+v3(r.normal(0,spread[0]),r.normal(0,spread[1]),0);h=r.uniform(low,high);w=r.uniform(.020,.034);turned(y,o,[(w*1.9,0),(w*1.5,.006),(w*1.05,.018),(w,.035),(w,h-.012),(w*.86,h),(w*.45,h-.006),(0,h-.008)],7,'Thread',tone=.9,wear=.2);tips.append(o+v3(0,0,h))
    return tips
TIPS={}
def statue(name,seed):
    y=Yard(name,seed);y.sink=0;plinth(y);Z=np.load(os.path.join(HERE,'statues.npz'));P,N,F=Z[name+'P'].astype(float),Z[name+'N'].astype(float),Z[name+'F'];P=P*SCALE;P[:,2]+=1.22-P[:,2].min();P[:,1]+=.12;U=Z[name+'U']+A((2.*('Ward','Judge','Broken').index(name),0.))                         # which picture, and where on it
    # Where the figure turns outward it is worn paler.
    y.add(P,N,U,np.stack([np.clip(.10+Z[name+'C']*WORN,0,.95),np.full(len(P),.62)],1),F,'Carved')
    TIPS[name]=candles(y,(-.62,-.74,1.225),5,(.12,.05))+candles(y,(.58,-.72,1.225),4,(.13,.05));return y
def make_ward():return statue('Ward',101)
def make_judge():return statue('Judge',102)
def make_broken():return statue('Broken',103)
if __name__=='__main__':main()
