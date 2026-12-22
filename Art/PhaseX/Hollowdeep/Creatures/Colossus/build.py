# blender -b -Y IronColossus.blend --python build.py -- <what> [arguments]
#   sheet <folder> <views> <steps> Clip,Clip,...   contact sheets to look at
#   measure                                        speeds, seams and the order of force
#   export                                         Colossus.fbx beside this file
import bpy,sys,os,math
import numpy as np
HERE=os.path.dirname(os.path.abspath(__file__));sys.path.insert(0,HERE)
import rigmath as R,clips as C
from mathutils import Vector,Matrix
args=sys.argv[sys.argv.index('--')+1:]
arm=next(o for o in bpy.data.objects if o.type=='ARMATURE');body=next(o for o in bpy.data.objects if o.type=='MESH')
book=R.load(os.path.join(HERE,'key_poses.json'));make=C.Maker(arm,book);clips=make.everything();rig=make.rig
import fix,grip;fix.apply(clips,make);print('MADE',len(clips));grip.apply(clips,make);print('MADE',len(clips))
for pb in arm.pose.bones:pb.rotation_mode='QUATERNION'

def write(name,poses):
    old=bpy.data.actions.get(name)
    if old:bpy.data.actions.remove(old)
    a=bpy.data.actions.new(name);a.use_fake_user=True;arm.animation_data.action=a
    n=len(poses);x=np.arange(n,dtype=np.float32)
    for b in rig.names:
        q=np.array([tuple(p[b][0]) if b in p else (1,0,0,0) for p in poses],dtype=np.float32);v=np.array([tuple(p[b][1]) if b in p else (0,0,0) for p in poses],dtype=np.float32)
        for i in range(1,n):
            if np.dot(q[i],q[i-1])<0:q[i]=-q[i]
        for path,data in(('rotation_quaternion',q),('location',v)):
            if path=='location' and not data.any():continue
            for k in range(data.shape[1]):
                c=a.fcurve_ensure_for_datablock(arm,f'pose.bones["{b}"].{path}',index=k);c.keyframe_points.add(n)
                co=np.empty(2*n,dtype=np.float32);co[0::2]=x;co[1::2]=data[:,k];c.keyframe_points.foreach_set('co',co)
                c.keyframe_points.foreach_set('interpolation',np.ones(n,dtype=np.int32));c.update()
    return a

def sheet(out,views,steps,names):
    s=bpy.context.scene;s.render.engine='BLENDER_WORKBENCH';s.display.shading.color_type='TEXTURE';s.display.shading.light='STUDIO';W=300
    s.render.resolution_x=s.render.resolution_y=W;s.render.image_settings.file_format='PNG'
    cam=next(o for o in bpy.data.objects if o.type=='CAMERA');s.camera=cam;cam.data.lens=30;arm.animation_data.action=None
    floor=bpy.data.meshes.new('f');floor.from_pydata([(-20,-20,0),(20,-20,0),(20,20,0),(-20,20,0)],[],[(0,1,2,3)]);s.collection.objects.link(bpy.data.objects.new('f',floor))
    at=dict(side=((-15,-8,3.5),(0,-1.5,3.8)),left=((15,-8,3.5),(0,-1.5,3.8)),front=((3,-17,2.0),(0,0,4)),player=((0,-8.5,1.9),(0,-1,4.4)),back=((-6,16,5),(0,0,3.5)))
    tmp=os.path.join(out,'_one.png')
    for name in names:
        poses=clips[name][0];page=np.ones((W*len(views),W*steps,4),dtype=np.float32)
        for i in range(steps):
            p=poses[round((len(poses)-1)*i/(steps-1))]
            for b,(q,v) in p.items():arm.pose.bones[b].rotation_quaternion=q;arm.pose.bones[b].location=v
            for j,view in enumerate(views):
                a,b=map(Vector,at[view]);cam.location=a;cam.rotation_euler=(b-a).to_track_quat('-Z','Y').to_euler();s.render.filepath=tmp;bpy.ops.render.render(write_still=True)
                im=bpy.data.images.load(tmp);px=np.empty(W*W*4,dtype=np.float32);im.pixels.foreach_get(px);bpy.data.images.remove(im)
                y=(len(views)-1-j)*W;page[y:y+W,i*W:(i+1)*W]=px.reshape(W,W,4)
        im=bpy.data.images.new(name,W*steps,W*len(views));im.pixels.foreach_set(page.ravel());im.filepath_raw=os.path.join(out,name+'.png');im.file_format='PNG';im.save();print('SHEET',name)
    os.remove(tmp)

def measure():
    for name,(poses,loop) in clips.items():
        n=len(poses)-1;g=[make.ground(name,f) if name in book else Matrix() for f in range(n+1)];w=[rig.world(p) for p in poses]
        pts=lambda b:[(g[i]@w[i][b].to_translation())*C.K for i in range(n+1)]
        row=[]
        for b in('HammerTip','ShoulderR','Pelvis','FootR','FootL','ClawTip'):
            p=pts(b);v=[(p[i+1]-p[i]).length*30 for i in range(n)];m=max(v);row.append(f'{b} {m:.1f}@{v.index(m)}')
        seam=max((w[0][b].to_translation()-w[-1][b].to_translation()).length for b in('HammerTip','Head','ClawTip','FootL','FootR'))*C.K
        low=min(min(x[b].to_translation().z for b in('HammerTip','ClawTip','Claw1C','Claw2C')) for x in w)*C.K
        print('ME',f'{name:22s}',' | '.join(row),f'| seam {seam:.2f} low {low:.2f} core {w[0]["Core"].to_translation().z*C.K:.2f}>{w[-1]["Core"].to_translation().z*C.K:.2f}')
    for name,lo,hi,mark in(('ColossusCharge',22,40,8),('ColossusHammer',4,28,0)):
        n=len(clips[name][0])-1;w=[rig.world(p) for p in clips[name][0]];g=[make.ground(name,f) for f in range(n+1)];row=[]
        for b in('HammerTip','ShoulderR','Pelvis','FootR'):
            p=[(g[i]@w[i][b].to_translation())*C.K for i in range(n+1)];v=[(p[i+1]-p[i]).length*30 for i in range(lo,hi)];row.append(b+' '+' '.join(f'{x:.1f}' for x in v))
        print('OR',name);[print('OR   ',r) for r in row]
if args[0]=='sheet':sheet(args[1],args[2].split(','),int(args[3]),list(clips) if args[4]=='all' else args[4].split(','))
if args[0]=='measure':measure()
if args[0]=='geometry':import geometry;geometry.table(make,clips,C.K)
if args[0]=='export':
    # What the game has to know about each clip and cannot read from the FBX: how the root travels beside it.
    import json,export
    data=[dict(name=n,length=(len(p)-1)/30,loop=bool(l),root=[dict(r,curve={'ease':0,'burn':1,'brake':2,'burst':3}[r['curve']]) for r in (book[n]['root'] if n in book else make.turns(n) if n in make.TURNS else [])]) for n,(p,l) in clips.items()]
    json.dump(dict(clips=data),open(os.path.join(HERE,'clips.json'),'w'),indent=1)
    export.run(arm,body,clips,write,HERE)
