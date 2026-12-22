# How light really falls in the hall. Every stone is set in its place, and Cycles measures for each of its points:
#   wide, near    how open it is within two metres / a hand's breadth (hollows, joints, grime)
#   fire, fired   the braziers' light as it arrives, with what stands in its way / what comes back off the stone after that
#   sky           the glow of the windows, straight and off the stone
#   beam, beamed  the moonbeam through the end windows / what it gives back
#   candle        the small flames at the feet of the kings and on the iron crowns, straight and off the stone
# Braziers and windows are measured apart because the fires flicker and surge in play.
#   blender -b --factory-startup --python light.py -- <folder> [samples=512]
# writes raw.npz (points in the order of hall.PLACES), the beam's stencil and two views round the hall for its reflections.
import bpy,sys,os,time,math
import numpy as np
HERE=os.path.dirname(os.path.abspath(__file__));sys.path.insert(0,HERE);sys.dont_write_bytecode=True
from masonry import *
import hall,bays,ends,statues,dressing
FLAME=1.95                                         # the middle of a flame above the brazier's foot
MOON=(0.,90.,48.2);AIM=(0.,-1.0,0.)                # where the beam starts and what it falls on: down through the end windows
CONE=15.                                           # its full angle, degrees
LIGHTS=[(0.,1.55,9.6,17.4,21.),(-4.7,1.22,9.6,15.,18.),(4.7,1.22,9.6,15.,18.)]
GLASS=dict(North=1.,South=.16,Arcade=.16,Wall=.10) # how bright each window is beside the end windows
GRAY=dict(Stone=.36,Carved=.36,Web=.34,Slab=.28,Basalt=.055,Bronze=.26,Velvet=.035,Glass=.06,Iron=.05,Coal=.03,Thread=.45,Banner=.04)
SLIDE=4.1                                          # how far a door leaf runs into the wall (KistaWorld.Portal)
def gather(open_=False):
    """All pieces in their places, as one mesh, with the great doors shut or open; where the points of each begin."""
    made=hall.make();big=Yard('Hall');at=[]
    for n,p,t,f in hall.PLACES:
        if n not in made:continue
        s=big.n;big.take(made[n],(p[0]+math.copysign(SLIDE,p[0]),p[1],p[2]) if open_ and n=='Leaf' else p,t,flip=f);m=np.asarray(big.M[-1]).copy()
        if n in GLASS:m[m==MATS.index('Glass')]=100+list(GLASS).index(n)
        big.M[-1]=m;at.append((n,s,big.n))
    return made,big,at
def gather_apart():
    """The same in four lots: the hall, the great leaves shut, the same leaves open, and what lies behind them. Which lot each
    piece is in, and where its points begin there."""
    made=hall.make();lots={k:Yard(k) for k in('Hall','Shut','Open','Behind')};at=[]
    for n,p,t,f in hall.PLACES:
        if n not in made:continue
        k={'Leaf':'Shut','Doorway':'Behind'}.get(n,'Hall');big=lots[k];s=big.n;big.take(made[n],p,t,flip=f);m=np.asarray(big.M[-1]).copy()
        if n in GLASS:m[m==MATS.index('Glass')]=100+list(GLASS).index(n)
        big.M[-1]=m;at.append((n,k,s,big.n))
        if n=='Leaf':lots['Open'].take(made[n],(p[0]+math.copysign(SLIDE,p[0]),p[1],p[2]),t,flip=f)
    return made,lots,at
def candles():
    """Where the small flames burn: (x, y, z, how many). The kings' candles stand in two groups each, so a group is one lamp;
    of an iron crown's twelve, every third still burns."""
    out=[]
    for n,p,t,f in hall.PLACES:
        c,s=math.cos(t),math.sin(t);put=lambda q:(q[0]*c-q[1]*s+p[0],q[0]*s+q[1]*c+p[1],q[2]+p[2])
        if n in statues.TIPS:
            q=A(statues.TIPS[n],float)*(A([-1.,1,1]) if f else 1)
            for g in(q[:,0]<0,q[:,0]>=0):
                if g.any():out.append((*put(q[g].mean(0)+A([0,-.02,.05])),int(g.sum())))
        elif n=='Chandelier':
            for i,q in enumerate(dressing.LIGHTS[:12]):
                if i%3==0:out.append((*put(A(q)+A([0,0,.04])),1))
    return out
def paint(name,make):
    m=bpy.data.materials.new(name);m.use_nodes=True;t=m.node_tree;t.nodes.clear();o=t.nodes.new('ShaderNodeOutputMaterial');s=make(t);t.links.new(s.outputs[0],o.inputs[0]);return m
def matte(c):
    def f(t):n=t.nodes.new('ShaderNodeBsdfDiffuse');n.inputs[0].default_value=(c,c,c,1);return n
    return f
def glow(v):
    def f(t):n=t.nodes.new('ShaderNodeEmission');n.inputs[1].default_value=v;return n
    return f
def clear(t):return t.nodes.new('ShaderNodeBsdfTransparent')
def mesh(big):
    P,N,F,M=(np.concatenate(x) for x in(big.P,big.N,big.F,big.M));a=np.linalg.norm(np.cross(P[F[:,1]]-P[F[:,0]],P[F[:,2]]-P[F[:,0]]),axis=1);k=a>1e-9;F=F[k];M=M[k]
    me=bpy.data.meshes.new('Hall');n,t=len(P),len(F);me.vertices.add(n);me.vertices.foreach_set('co',P.astype(np.float32).ravel());me.loops.add(t*3);me.loops.foreach_set('vertex_index',F.astype(np.int32).ravel());me.polygons.add(t);me.polygons.foreach_set('loop_start',np.arange(0,t*3,3,dtype=np.int32))
    used=sorted(set(M.tolist()));slot=np.zeros(200,np.int32)
    for i,m in enumerate(used):slot[m]=i;me.materials.append(paint('b%d'%m,matte(GRAY['Glass' if m>=100 else MATS[m]])))
    me.polygons.foreach_set('material_index',slot[M]);me.polygons.foreach_set('use_smooth',np.ones(t,bool));me.update(calc_edges=True);me.normals_split_custom_set_from_vertices(N.astype(np.float32));o=bpy.data.objects.new('Hall',me);bpy.context.scene.collection.objects.link(o);return o,used,P,N
def device():
    p=bpy.context.preferences.addons['cycles'].preferences
    for t in('OPTIX','CUDA','HIP','ONEAPI','METAL'):
        try:p.compute_device_type=t;p.get_devices()
        except Exception:continue
        d=[x for x in p.devices if x.type==t]
        if d:
            best=max(d,key=lambda x:('RX' in x.name or 'RTX' in x.name or 'GTX' in x.name,x.name))
            for x in p.devices:x.use=x==best
            return best.name
    return None
def bake(O,at,kind,samples,**k):
    """One measurement of every point, in the order of the places: the hall with its doors shut; the threshold and the wall behind
    the leaves with the doors open, and so the edge at which the leaves meet, for only then is it seen."""
    t=time.time();got={}
    for lot,open_ in(('Hall',0),('Shut',0),('Open',1),('Behind',1)):
        O['Shut'].hide_render=bool(open_);O['Open'].hide_render=not open_;got[lot]=bake_one(O[lot],kind,samples,**k)
    O['Shut'].hide_render=False;O['Open'].hide_render=True;q=O['Shut'].data;P=np.empty(len(q.vertices)*3,np.float32);q.vertices.foreach_get('co',P);P=P.reshape(-1,3);N=O['Shut']['turned'];meet=(np.abs(P[:,0])<.02)&(np.abs(np.asarray(N).reshape(-1,3)[:,0])>.7);got['Shut']=np.where(meet,got['Open'],got['Shut'])
    v=np.concatenate([got[l][i:j] for _,l,i,j in at]);print('BAKE %-16s %d samples %.0f s, mean %.4f'%(kind+str(sorted(k.get('pass_filter',[]))),samples,time.time()-t,v.mean()),flush=True);return v
def bake_one(o,kind,samples,**k):
    s=bpy.context.scene;s.cycles.samples=samples;me=o.data;a=me.color_attributes.new('Got','FLOAT_COLOR','POINT');me.color_attributes.active_color=a
    for x in s.objects:x.select_set(x==o)
    bpy.context.view_layer.objects.active=o;bpy.ops.object.bake(type=kind,target='VERTEX_COLORS',**k)
    v=np.empty(len(me.vertices)*4,np.float32);me.color_attributes['Got'].data.foreach_get('color',v);me.color_attributes.remove(me.color_attributes['Got']);v=v.reshape(-1,4)[:,0];bad=~np.isfinite(v);v[bad]=0
    if bad.any():print('BAKE',o.name,int(bad.sum()),'points not measured')
    return v
def blocker():
    """The outer face of the end wall with only the three windows open: nothing else lets the moon in."""
    q=[rect(-24,24,-2,30)]
    for c,h,sill,sp,ap in LIGHTS:
        hole=bays.opening(h,sill,sp,ap,8)+A([c,0]);new=[]
        for p in q:
            g=outside(p,hole) if clip_any(p,hole) else [p];new+=g
        q=new
    V=[];F=[]
    for p in q:
        k=len(V);V+=[(x,ends.Z+.75,z) for x,z in p];F.append(tuple(range(k,k+len(p))))
    me=bpy.data.meshes.new('Blocker');me.from_pydata(V,[],F);me.update();b=bpy.data.objects.new('Blocker',me);bpy.context.scene.collection.objects.link(b);me.materials.append(paint('blk',matte(.02)));return b
def clip_any(p,hole):
    k=A(p,float)
    for i in range(len(hole)):
        a,b=hole[i],hole[(i+1)%len(hole)];d=b-a;k=clip(k,a,A((-d[1],d[0])))
        if k is None:return False
    return area(k)>1e-6
def plainly(P,N,lamps):
    """The same lamps with nothing in their way, each of strength 1: cosine over distance squared."""
    e=np.zeros(len(P))
    for l in lamps:
        d=l-P;q=np.maximum((d*d).sum(1),.05);e+=np.maximum((d*N).sum(1),0)/q**1.5
    return e
def scales(Z):
    """What turns Blender's figures into the game's: lamps of strength 1; windows whose glass has a brightness of 1; a beam that
    lights a stone it meets squarely with 1."""
    P,N=Z['P'].astype(float),Z['N'].astype(float);e=plainly(P,N,Z['at']);k=(e>.02)&(P[:,2]<1.);r=Z['fire'][k]/e[k];f=float(np.percentile(r,90));d=A(MOON)-P;L=np.linalg.norm(d,axis=1);c=(d*N).sum(1)/L;k=(c>.3)&(P[:,2]<.5)&(np.abs(P[:,0])<2)&(np.abs(P[:,1])<8);b=float(np.percentile(Z['beam'][k]/c[k],85))
    return dict(fire=1/f,sky=1.,beam=1/b,sight=e)
def main():
    a=sys.argv[sys.argv.index('--')+1:];out=a[0];opt=dict(x.split('=') for x in a[1:]);S=int(opt.get('samples',512));os.makedirs(out,exist_ok=True)
    for o in list(bpy.data.objects):bpy.data.objects.remove(o)
    s=bpy.context.scene;s.render.engine='CYCLES';c=s.cycles;d=device();c.device='GPU' if d else 'CPU';print('DEVICE',d);c.use_denoising=False;c.max_bounces=6;c.diffuse_bounces=6;c.transparent_max_bounces=8;c.caustics_reflective=c.caustics_refractive=False;c.sample_clamp_indirect=0;s.render.bake.margin=0;s.render.bake.use_selected_to_active=False
    w=bpy.data.worlds.new('w');s.world=w;w.use_nodes=True;w.node_tree.nodes['Background'].inputs[1].default_value=0
    made,lots,at=gather_apart();got={k:mesh(y) for k,y in lots.items()};O={k:x[0] for k,x in got.items()};o,used=got['Hall'][:2];me=o.data;P,N=(np.concatenate([got[l][c][i:j] for _,l,i,j in at]) for c in(2,3));O['Shut']['turned']=got['Shut'][3].astype(float).ravel().tolist();O['Open'].hide_render=True;ends_=np.cumsum([j-i for _,_,i,j in at]);spans=[(b-(j-i),b) for (_,_,i,j),b in zip(at,ends_)]
    print('HALL %d points, %d faces'%(len(P),sum(len(x.data.polygons) for k,x in O.items() if k!='Open')),flush=True)
    dark=[me.materials[i] for i in range(len(used))];R={}
    # Openness.
    w.light_settings.distance=2.0;R['wide']=bake(O,at,'AO',S//4);w.light_settings.distance=.10;R['near']=bake(O,at,'AO',S//4)
    # The fires.
    L=[]
    for x,y,z in hall.FIRES:
        for k in(-1,1):
            l=bpy.data.lights.new('f','POINT');l.energy=1000;l.shadow_soft_size=.27;q=bpy.data.objects.new('f',l);s.collection.objects.link(q);q.location=(k*x,y,z+FLAME);L.append(q)
    R['fire']=bake(O,at,'DIFFUSE',S//2,pass_filter={'DIRECT'});R['fired']=bake(O,at,'DIFFUSE',S*2,pass_filter={'INDIRECT'});R['at']=A([list(q.location) for q in L])
    pano(out+'/round_fire.exr',S)
    for q in L:bpy.data.objects.remove(q)
    # The small flames.
    for x,y,z,k in candles():
        l=bpy.data.lights.new('c','POINT');l.energy=1000*k/5;l.shadow_soft_size=.05;q=bpy.data.objects.new('c',l);s.collection.objects.link(q);q.location=(x,y,z)
    R['candle']=bake(O,at,'DIFFUSE',S*2,pass_filter={'DIRECT','INDIRECT'})
    for q in [x for x in s.objects if x.name.startswith('c') and x.type=='LIGHT']:bpy.data.objects.remove(q)
    # The windows.
    for i,m in enumerate(used):
        if m>=100:me.materials[i]=paint('g%d'%m,glow(list(GLASS.values())[m-100]))
    R['sky']=bake(O,at,'DIFFUSE',S*2,pass_filter={'DIRECT','INDIRECT'});pano(out+'/round_sky.exr',S)
    # The beam.
    for i,m in enumerate(used):
        if m>=100:me.materials[i]=paint('c%d'%m,clear) if m==100 else dark[i]
    b=blocker();l=bpy.data.lights.new('m','SPOT');l.energy=1e6;l.shadow_soft_size=.35;l.spot_size=math.radians(CONE);l.spot_blend=.1;q=bpy.data.objects.new('m',l);s.collection.objects.link(q);q.location=MOON
    from mathutils import Vector as V
    q.rotation_euler=(V(AIM)-V(MOON)).to_track_quat('-Z','Y').to_euler()
    R['beam']=bake(O,at,'DIFFUSE',S//2,pass_filter={'DIRECT'});R['beamed']=bake(O,at,'DIFFUSE',S*2,pass_filter={'INDIRECT'});pano(out+'/round_beam.exr',S)
    np.savez(out+'/raw.npz',names=np.array([x[0] for x in at]),spans=np.array(spans),P=P.astype(np.float32),N=N.astype(np.float32),**{k:v.astype(np.float32) for k,v in R.items()})
    stencil(out,o,b,q,used)
def pano(path,S):
    """The hall all round, from the middle of its floor, at the height of a man's eyes."""
    s=bpy.context.scene;k=bpy.data.objects.get('eye')
    if not k:
        k=bpy.data.objects.new('eye',bpy.data.cameras.new('eye'));s.collection.objects.link(k);k.data.type='PANO'
        try:k.data.panorama_type='EQUIRECTANGULAR'
        except Exception:k.data.cycles.panorama_type='EQUIRECTANGULAR'
        k.location=(0,-2.,2.4);k.rotation_euler=(math.pi/2,0,0)
    s.camera=k;r=s.render;r.resolution_x,r.resolution_y=1024,512;r.image_settings.file_format='OPEN_EXR';r.image_settings.color_mode='RGB';r.image_settings.color_depth='16';r.filepath=path;s.cycles.samples=S;s.cycles.use_denoising=True;s.view_settings.view_transform='Raw'
    t=time.time();bpy.ops.render.render(write_still=True);s.cycles.use_denoising=False;print('ROUND',os.path.basename(path),'%.0f s'%(time.time()-t),flush=True)
def stencil(out,o,b,q,used):
    """What the moon sees of the windows: white where it shines through."""
    s=bpy.context.scene;k=bpy.data.objects.new('moon eye',bpy.data.cameras.new('moon eye'));s.collection.objects.link(k);k.location=q.location;k.rotation_euler=q.rotation_euler;k.data.type='PERSP';k.data.sensor_fit='HORIZONTAL';k.data.angle=math.radians(CONE);k.data.clip_start=1;k.data.clip_end=200;s.camera=k
    me=o.data;black=paint('black',matte(0))
    for i,m in enumerate(used):me.materials[i]=paint('white%d'%i,glow(1.)) if m==100 else black
    b.data.materials[0]=black
    for x in list(bpy.data.lights):bpy.data.lights.remove(x)
    r=s.render;r.resolution_x=r.resolution_y=1024;r.image_settings.file_format='OPEN_EXR';r.filepath=out+'/stencil.exr';s.cycles.samples=64;bpy.ops.render.render(write_still=True);print('STENCIL',flush=True)
if __name__=='__main__':main()
