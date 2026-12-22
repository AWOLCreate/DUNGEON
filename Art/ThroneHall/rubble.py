# The paving that the Sovereign's Thronebreaker heaves out of the floor: great slabs broken off at the crown, and the litter
# round their feet. Each is worked out as a solid (how far any point lies from its faces, its breaks and its chipped edges),
# drawn out at a centimetre, and thinned to what an eye at two metres can tell. They are not part of the hall: nothing here
# touches the light that was measured for its stones.
#   blender -b --factory-startup -P rubble.py [-- picture.png]
# writes Assets/Resources/Kista/Sovereign/Slabs.bytes (read by RoyalShapes.Slab and .Litter), y up, the worn face towards +z,
# the floor at y 0.
import bpy,sys,os,struct
import numpy as np
import openvdb
HERE=os.path.dirname(os.path.abspath(__file__))
ROOT=os.path.dirname(os.path.dirname(HERE))
OUT=os.environ.get("SLABS") or os.path.join(ROOT,"Assets","Resources","Kista","Sovereign","Slabs.bytes")

def lattice(seed):return np.random.default_rng(seed).random((32,32,32)).astype(np.float32)
nets={}
def noise(p,often,seed):
    """Smooth noise, -1 to 1, of points (…,3)."""
    if seed not in nets:nets[seed]=lattice(seed)
    q=p*often+np.array([seed*.37,seed*.73,seed*.19]);i=np.floor(q).astype(int);f=q-i;f=f*f*(3-2*f);n=nets[seed];i&=31;j=(i+1)&31
    x0,y0,z0=i[...,0],i[...,1],i[...,2];x1,y1,z1=j[...,0],j[...,1],j[...,2];u,v,w=f[...,0],f[...,1],f[...,2]
    a=(n[x0,y0,z0]*(1-u)+n[x1,y0,z0]*u)*(1-v)+(n[x0,y1,z0]*(1-u)+n[x1,y1,z0]*u)*v
    b=(n[x0,y0,z1]*(1-u)+n[x1,y0,z1]*u)*(1-v)+(n[x0,y1,z1]*(1-u)+n[x1,y1,z1]*u)*v
    return (a*(1-w)+b*w)*2-1
def ridge(p,often,seed):return 1-2*np.abs(noise(p,often,seed))
def broken(p,seed,k=1):
    """How a face of split stone rises and falls: broad scoops, the ledges it shears along, and grit."""
    broad=noise(p,2.3,seed)*.55+ridge(p,4.6,seed+1)*.30+noise(p,9.5,seed+2)*.16
    step=broad*2.6;f=step-np.floor(step);ledge=(np.floor(step)+np.clip((f-.30)/.40,0,1))/2.6
    return (.55*broad+.45*ledge+.10*noise(p,23,seed+3))*.052*k
def unit(v):v=np.asarray(v,float);return v/np.linalg.norm(v)

class Slab:
    def __init__(s,k):
        r=np.random.default_rng(900+k*31);s.k=k;R=lambda a,b:a+(b-a)*r.random()
        s.thick=R(.20,.29);s.half=R(.33,.46);s.top=R(1.08,1.42);s.tone=R(.15,.85);s.black=k%4==3
        # Which of its sides are still the mason's: one or both.
        s.split=[(k%2==1),(k%3==0)];s.tilt=[R(-.45,.45),R(-.45,.45)];s.flare=[R(-.02,.10),R(-.02,.10)]
        # The broken crown: a line of a few straight pieces, slanting through the thickness.
        n=int(R(4,6.99));s.cx=np.concatenate([[-1],np.sort(r.uniform(-.38,.38,n-2)),[1]]);rise=R(-.30,.30)
        s.cy=s.top*(.86+np.array([R(-.13,.13) for _ in range(n)]))+rise*s.cx*.6;s.cz=R(-.7,.7)
        s.bite=[(unit([R(-1,1),R(.2,1),R(-.4,1)]),R(.03,.075)) for _ in range(2)]
        s.lo=np.array([-s.half-.12,-.50,-s.thick*.5-.09]);s.hi=np.array([s.half+.12,s.top*1.16+.12,s.thick*.5+.05])
    def faces(s,p):
        x,y,z=p[...,0],p[...,1],p[...,2];sd=40+s.k*9
        worn=z-s.thick*.5+.0035*noise(p,3.1,sd)+.0016*noise(p,14,sd+1)
        under=-(z+s.thick*.5)-broken(p,sd+2,1.15)
        sides=[]
        for i,sign in enumerate((-1,1)):
            n=unit([sign,s.flare[i],s.tilt[i] if s.split[i] else .02]);d=p@n-s.half*n[0]*sign
            sides.append(d+(broken(p,sd+7+i*4,.9) if s.split[i] else .005*noise(p,5,sd+7+i)))
        crown=np.interp(x,s.cx,s.cy);above=(y-crown-z*s.cz)*.80+broken(p,sd+20,1.25)
        foot=-(y+.45);return worn,under,sides,above,foot
    def far(s,p,parts=False):
        worn,under,sides,above,foot=s.faces(p);sd=40+s.k*9
        rim=np.maximum(above,np.maximum(sides[0],sides[1]))
        # The edge of the worn face: rounded by feet for the most part, and knocked off in places.
        lost=np.clip(noise(p,5.5,sd+30)-.18,0,1)*.075+.006+np.clip(noise(p,17,sd+31)-.45,0,1)*.03
        chip=(worn+rim)*.70711+lost
        d=np.maximum.reduce([worn,under,rim,foot,chip,(under+rim)*.70711+.012+np.clip(noise(p,6,sd+33),0,1)*.04])
        for n,deep in s.bite:
            c=np.array([n[0]*s.half,s.top*(.55+.4*n[1]),n[2]*s.thick*.5]);d=np.maximum(d,(p-c)@n+deep+broken(p,sd+35,.7))
        return (d,worn,rim) if parts else d

class Bit:
    """One stone of the litter: a lump between a few planes, now and then with a piece of the worn face."""
    def __init__(s,r,size,at,turn):
        s.size=size;s.at=np.array(at);s.seed=int(r.integers(100,160));n=int(r.integers(7,11));s.off=r.uniform(-9,9,3)
        s.planes=[(unit(r.normal(size=3)*np.array([1,1.0,1])),r.uniform(.62,1.0)*size) for _ in range(n)]+[(np.array([a,0,0.]),size*r.uniform(.8,1.25)) for a in (-1,1)]+[(np.array([0,a,0.]),size*r.uniform(.45,.8)) for a in (-1,1)]+[(np.array([0,0,a]),size*r.uniform(.8,1.3)) for a in (-1,1)]
        s.up=r.random()<.35;c,q=np.cos(turn),np.sin(turn);s.turn=np.array([[c,0,q],[0,1,0],[-q,0,c]]);s.tone=r.uniform(.15,.85)
    def far(s,p):
        q=p/s.size;w=(noise(q+s.off,1.3,s.seed)*.10+ridge(q+s.off,2.9,s.seed+1)*.05)*s.size
        return np.maximum.reduce([p@n-d for n,d in s.planes])+w

def shape(far,lo,hi,h,tris,name):
    n=np.ceil((hi-lo)/h).astype(int)+1;ax=[lo[i]+np.arange(n[i])*h for i in range(3)];p=np.stack(np.meshgrid(*ax,indexing="ij"),-1)
    g=openvdb.FloatGrid(background=h*3);g.copyFromArray(np.clip(far(p),-h*3,h*3).astype(np.float32));v,t,q=g.convertToPolygons(isovalue=0,adaptivity=0)
    v=v*h+lo;f=[tuple(int(c) for c in a) for a in t]+[tuple(int(c) for c in a) for a in q];m=bpy.data.meshes.new(name);m.from_pydata(v.tolist(),[],f);m.validate();m.update()
    o=bpy.data.objects.new(name,m);bpy.context.scene.collection.objects.link(o)
    # openvdb turns its faces inward.
    import bmesh;b=bmesh.new();b.from_mesh(m);bmesh.ops.recalc_face_normals(b,faces=b.faces);bmesh.ops.triangulate(b,faces=b.faces);b.to_mesh(m);count=len(b.faces);b.free()
    d=o.modifiers.new("thin","DECIMATE");d.ratio=min(1,tris/count);d.use_collapse_triangulate=True
    e=o.evaluated_get(bpy.context.evaluated_depsgraph_get());r=bpy.data.meshes.new_from_object(e);bpy.data.objects.remove(o);return r

def points(m,paint,place=None,sharp=21):
    """Corner by corner: place, normal, paint; what is the same is written once."""
    m.shade_smooth() if hasattr(m,"shade_smooth") else None
    m.set_sharp_from_angle(angle=np.radians(sharp));n=len(m.loops);v=np.empty(len(m.vertices)*3);m.vertices.foreach_get("co",v);v=v.reshape(-1,3)
    li=np.empty(n,int);m.loops.foreach_get("vertex_index",li);cn=np.empty(n*3);m.corner_normals.foreach_get("vector",cn);cn=cn.reshape(-1,3)
    tri=li.reshape(-1,3);c=v[tri].mean(1);fn=np.cross(v[tri[:,1]]-v[tri[:,0]],v[tri[:,2]]-v[tri[:,0]]);fn/=np.linalg.norm(fn,axis=1,keepdims=True)+1e-12
    ink=paint(v[li],cn,np.repeat(c,3,0),np.repeat(fn,3,0));pos=v[li]
    if place:pos,cn=place(pos,cn)
    return pos,cn,ink
def pack(pos,cn,ink):
    key=np.concatenate([np.round(pos*20000),np.round(cn*200),np.round(ink*255)],1).astype(np.int64);u,first,back=np.unique(key,axis=0,return_index=True,return_inverse=True)
    return pos[first],cn[first],ink[first],back.reshape(-1)

def openness(far,p,n):
    """How much of the sky a point sees between its own ledges."""
    a=0;w=0
    for t in (.012,.03,.07):a=a+np.clip(far(p+n*t)/t,0,1);w+=1
    return a/w

def slab(k):
    s=Slab(k);m=shape(s.far,s.lo,s.hi,.0125,1150,f"Slab {k}")
    def paint(p,n,c,fn):
        d,worn,rim=s.far(p,True);flat=(fn[:,2]>.90)&(np.abs(s.far(c,True)[1])<.012)
        rub=np.clip(1-np.abs(worn)/.02,0,1)*np.clip(1-np.abs(rim)/.055,0,1);face=1. if s.black else .5
        low=np.clip((p[:,1]+.2)/.5,0,1);return np.stack([np.clip(rub*1.2,0,1),np.where(flat,face,0),np.full(len(p),s.tone),(.45+.55*low)*(.35+.65*openness(s.far,p,n))],1)
    return points(m,paint)
def litter(k):
    r=np.random.default_rng(70+k);parts=[];laid=[]
    for i in range(23):
        size=.045+.085*r.random()**3.2 if i>3 else r.uniform(.09,.15)
        for _ in range(60):
            at=np.array([r.normal()*.34,0,r.normal()*.30]);
            if abs(at[0])<.62 and abs(at[2])<.62 and all(np.hypot(*(at-b)[[0,2]])>(size+z)*.8 for b,z in laid):break
        laid.append((at,size));b=Bit(r,size,at,r.uniform(0,6.28));m=shape(b.far,np.full(3,-size*1.45),np.full(3,size*1.45),size/9,84 if size>.08 else 44,"Bit")
        lean=r.uniform(-.35,.35,2)
        def paint(p,n,c,fn):
            flat=(fn[:,1]>.93)&b.up;top=np.clip((p[:,1]/size+.5),0,1);return np.stack([np.where(flat,.25,0),np.where(flat,.5,0),np.full(len(p),b.tone),(.40+.60*top)*(.5+.5*openness(b.far,p,n))],1)
        def place(p,n):
            cx,sx=np.cos(lean[0]),np.sin(lean[0]);cz,sz=np.cos(lean[1]),np.sin(lean[1]);t=np.array([[1,0,0],[0,cx,-sx],[0,sx,cx]])@np.array([[cz,-sz,0],[sz,cz,0],[0,0,1]])@b.turn
            q=p@t.T;q=q+b.at;q[:,1]-=q[:,1].min()+size*.16;return q,n@t.T
        parts.append(points(m,paint,place))
    return tuple(np.concatenate([a[i] for a in parts]) for i in range(3))

if __name__=="__main__":
    bpy.ops.wm.read_factory_settings(use_empty=True);made=[]
    for k in range(8):made.append((f"Slab {k}",)+pack(*slab(k)))
    for k in range(4):made.append((f"Litter {k}",)+pack(*litter(k)))
    b=bytearray(struct.pack("<i",len(made)))
    for name,p,n,c,i in made:
        assert len(p)<65536;b+=name.encode().ljust(16,b"\0")+struct.pack("<ii",len(p),len(i))
        rec=np.empty(len(p),np.dtype([("p","<f4",3),("n","<f4",3),("c","u1",4)]));rec["p"]=p;rec["n"]=n;rec["c"]=np.clip(np.round(c*255),0,255)
        b+=rec.tobytes()+i.astype("<u2").tobytes()
        print(f"RUBBLE {name}: {len(i)//3} triangles on {len(p)} points, {np.ptp(p,0).round(2)} m, worn {np.mean(c[:,1]>.2):.2f}")
    open(OUT,"wb").write(b);print("RUBBLE written",OUT,len(b)//1024,"KB")
    if "--" in sys.argv:
        from mathutils import Vector,Matrix
        sc=bpy.context.scene;sc.render.engine="CYCLES";sc.cycles.samples=48;sc.cycles.use_denoising=True;sc.render.resolution_x=1800;sc.render.resolution_y=1000
        g=bpy.data.materials.new("gray");g.use_nodes=True;nt=g.node_tree;bs=next(x for x in nt.nodes if x.type=="BSDF_PRINCIPLED");bs.inputs["Roughness"].default_value=.7
        at=nt.nodes.new("ShaderNodeAttribute");at.attribute_name="ink";mix=nt.nodes.new("ShaderNodeSeparateColor");nt.links.new(at.outputs["Color"],mix.inputs[0]);bs.inputs["Base Color"].default_value=(.35,.35,.35,1)
        for q,(name,p,n,c,i) in enumerate(made):
            m=bpy.data.meshes.new(name);w=np.stack([p[:,0],-p[:,2],p[:,1]],1);m.from_pydata(w.tolist(),[],i.reshape(-1,3).tolist());m.normals_split_custom_set_from_vertices(np.stack([n[:,0],-n[:,2],n[:,1]],1).tolist());m.materials.append(g)
            row,col=divmod(q,4)
            for back in (0,1):
                if q>=8 and back:continue
                o=bpy.data.objects.new(name,m);sc.collection.objects.link(o);o.location=(col*2.4-3.6+back*1.05-.5,row*2.6,0);o.rotation_euler=(np.radians(-20 if q<8 else 0),0,np.radians(180-25 if back else 25) if q<8 else 0)
        fl=bpy.data.meshes.new("floor");fl.from_pydata([(-20,-20,0),(20,-20,0),(20,20,0),(-20,20,0)],[],[(0,1,2,3)]);fl.materials.append(g);sc.collection.objects.link(bpy.data.objects.new("floor",fl))
        su=bpy.data.objects.new("sun",bpy.data.lights.new("sun","SUN"));su.data.energy=3.2;su.data.angle=.05;su.rotation_euler=(np.radians(52),np.radians(-18),np.radians(-38));sc.collection.objects.link(su)
        wd=bpy.data.worlds.new("w");sc.world=wd;wd.use_nodes=True;wd.node_tree.nodes["Background"].inputs[0].default_value=(.35,.42,.55,1);wd.node_tree.nodes["Background"].inputs[1].default_value=.5
        cam=bpy.data.objects.new("cam",bpy.data.cameras.new("cam"));sc.collection.objects.link(cam);sc.camera=cam;cam.location=(-1.9,-4.2,2.5);cam.rotation_euler=(Vector((-1.6,.6,.55))-cam.location).to_track_quat("-Z","Y").to_euler();cam.data.lens=30
        sc.view_settings.view_transform="Standard";sc.render.filepath=sys.argv[sys.argv.index("--")+1];bpy.ops.render.render(write_still=True)
