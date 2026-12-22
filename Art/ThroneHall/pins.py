# Pinholes: the hall drawn solid from many places, exactly as the game draws it (no smoothing, backs left out). Every dot of nothing is listed with the stones beside it.
#   blender -b --factory-startup --python pins.py -- <out> [open] [n=60] [w=1600] [h=900]
import bpy,sys,os,math,collections,time
import numpy as np
T=os.path.dirname(os.path.abspath(__file__));sys.path.insert(0,T);sys.dont_write_bytecode=True
from mathutils import Vector as V
from mathutils.bvhtree import BVHTree
from masonry import *
import light,hall
a=sys.argv[sys.argv.index('--')+1:];out=a[0];opt=dict(x.split('=') for x in a[1:] if '=' in x);n=int(opt.get('n',60));w=int(opt.get('w',1600));h=int(opt.get('h',900));os.makedirs(out,exist_ok=True)
for o in list(bpy.data.objects):bpy.data.objects.remove(o)
made,big,at=light.gather('open' in a);P=np.concatenate(big.P);F=np.concatenate(big.F);M=np.concatenate(big.M);N=np.concatenate(big.N)
G=np.cross(P[F[:,1]]-P[F[:,0]],P[F[:,2]]-P[F[:,0]]);k=np.linalg.norm(G,axis=1)>1e-9;F=F[k];M=M[k];G=G[k];flip=np.sum(G*N[F].mean(1),1)<0;F=F.copy();F[flip]=F[flip][:,::-1];print('PIN faces',len(F),'turned',int(flip.sum()))
me=bpy.data.meshes.new('m');me.vertices.add(len(P));me.vertices.foreach_set('co',P.astype(np.float32).ravel());me.loops.add(len(F)*3);me.loops.foreach_set('vertex_index',F.ravel().astype(np.int32));me.polygons.add(len(F));me.polygons.foreach_set('loop_start',np.arange(0,len(F)*3,3,dtype=np.int32));me.update(calc_edges=False)
o=bpy.data.objects.new('m',me);bpy.context.scene.collection.objects.link(o)
s=bpy.context.scene;s.render.engine='BLENDER_WORKBENCH';sh=s.display.shading;sh.light='FLAT';sh.color_type='SINGLE';sh.single_color=(0,0,0);sh.show_backface_culling=True;sh.show_shadows=False;sh.show_cavity=False;s.display.render_aa='OFF';s.render.film_transparent=True;s.render.resolution_x=w;s.render.resolution_y=h;s.render.image_settings.file_format='PNG';s.render.image_settings.color_mode='RGBA'
cam=bpy.data.objects.new('c',bpy.data.cameras.new('c'));s.collection.objects.link(cam);s.camera=cam;cam.data.clip_start=.05;cam.data.clip_end=300;cam.data.sensor_width=36
FINE=float(opt.get('fine',4))
tree=BVHTree.FromPolygons([tuple(x) for x in P.tolist()],[tuple(x) for x in F.tolist()],all_triangles=True);starts=np.array([q for _,q,_ in at]);names=[x[0] for x in at]
r=np.random.default_rng(int(opt.get('seed',3)));bad=collections.Counter();seen={};tot=0
fixed=[((-3.5,-17,1.65),(.6,-30,5),58),((3.5,-17,1.65),(-.6,-30,5),58)]
LOOK={}
for x in a[1:]:
    # see=<look>:<x>,<y>,<w>,<h>,<times> : that part of a look drawn large, in grays, what is missing in red
    if x.startswith('see='):i,b=x[4:].split(':');LOOK.setdefault(int(i),[]).append([int(v) for v in b.split(',')])
def see(i,cam,al):
    sh.light='STUDIO';sh.single_color=(.8,.8,.8);sh.show_cavity=True;sh.cavity_type='BOTH';f=out+'/see.png';s.render.filepath=f;bpy.ops.render.render(write_still=True);im=bpy.data.images.load(f);im.alpha_mode='CHANNEL_PACKED';q=np.empty(w*h*4,np.float32);im.pixels.foreach_get(q);bpy.data.images.remove(im);q=q.reshape(h,w,4)[::-1].copy();q[al[::-1]<.5]=(1,0,0,1);q[...,3]=1
    for x,y,ww,hh,k in LOOK[i]:
        c=np.repeat(np.repeat(q[max(0,y):y+hh,max(0,x):x+ww],k,0),k,1)[::-1];g=bpy.data.images.new('g',c.shape[1],c.shape[0],alpha=True);g.pixels.foreach_set(c.astype(np.float32).ravel());g.filepath_raw=out+'/see_%d_%d_%d.png'%(i,x,y);g.file_format='PNG';g.save()
    sh.light='FLAT';sh.single_color=(0,0,0);sh.show_cavity=False
for i in range(n):
    if i<len(fixed):e,t,f=fixed[i];e=A(e);d=A(t)-e
    else:
        while True:
            e=A([r.uniform(-17.5,17.5),r.uniform(-27.5,27.5),0.]);lift=2. if abs(e[0])<9.6 and e[1]>20.3 else 0
            if abs(e[0])<6.6 and 13.4<e[1]<20.6 or abs(abs(e[0])-13)<2.1 and abs(e[1]/10-round(e[1]/10))*10<2.1 or min(math.hypot(abs(e[0])-x,e[1]-q) for x,q,_ in hall.FIRES)<1.2 or abs(e[0])<2.6 and e[1]>22.5 or abs(e[0])<10.6 and e[1]>19.4 and lift==0:continue
            break
        e[2]=lift+1.65;u=r.uniform(0,2*PI);p=r.choice([-.25,.1,.25,.55,.9]);d=A([math.cos(u)*math.cos(p),math.sin(u)*math.cos(p),math.sin(p)]);f=60
    if LOOK and i not in LOOK:continue
    cam.location=e;cam.rotation_euler=V(d).to_track_quat('-Z','Y').to_euler();cam.data.sensor_fit='VERTICAL';cam.data.sensor_height=24;cam.data.lens=12/math.tan(math.radians(f)/2);bpy.context.view_layer.update()
    file=out+'/p%02d.png'%i;s.render.filepath=file;bpy.ops.render.render(write_still=True);im=bpy.data.images.load(file);im.alpha_mode='CHANNEL_PACKED';px=np.empty(w*h*4,np.float32);im.pixels.foreach_get(px);bpy.data.images.remove(im);al=px.reshape(h,w,4)[:,:,3];ys,xs=np.where(al<.5);tot+=len(ys)
    if i in LOOK:see(i,cam,al)
    m=cam.matrix_world.to_3x3();ty=math.tan(math.radians(f)/2);tx=ty*w/h
    if not len(ys):os.remove(file)
    for y,x in list(zip(ys,xs))[:4000]:
        best=None
        for dx,dy in((1,0),(-1,0),(0,1),(0,-1),(2,0),(-2,0),(0,2),(0,-2),(3,3),(-3,-3)):
            q=m@V((((x+dx+.5)/w*2-1)*tx,((y+dy+.5)/h*2-1)*ty,-1));hit,nn,fi,L=tree.ray_cast(V(e),q)
            if hit is not None and (best is None or L>best[0]):best=(L,hit,fi)
        if best is None:key=('open sky','',(0,0,0));where=None
        else:
            j=int(np.searchsorted(starts,F[best[2]][0],side='right')-1);mm=M[best[2]];key=(names[j],MATS[mm] if mm<100 else 'Glass',tuple(np.round(A(best[1])*FINE)/FINE))
        bad[key]+=1;seen.setdefault(key,(i,int(x),h-1-int(y)))
NEAR=float(opt.get('near',4))
print('PINHOLES %d in %d looks of %dx%d'%(tot,n,w,h))
by=collections.Counter()
for k,c in bad.items():by[k[:2]]+=c
for k,c in by.most_common(40):print('PIN %-14s %-8s %d'%(*k,c))
for k,c in bad.most_common(int(opt.get('list',40))):print('  at',k[0],k[1],[float(v) for v in k[2]],c,'in look',seen[k])
