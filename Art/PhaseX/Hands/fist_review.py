"""Review of the fist (Art/PhaseVIII/fist.py) on the game's own body, before it goes to Unity.
Imports Assets/CharacterValidation/DungeonMotion.fbx, poses every finger as fist.py's D table says (an armature-space
turn of each bone's rest frame, which is what the exported clip holds), and photographs the right hand from six sides.
Run:  blender -b -P Art/PhaseX/Hands/fist_review.py -- <out.png> [fist module path]
"""
import bpy,sys,os,importlib.util
from mathutils import Quaternion as Q,Matrix,Vector as V
argv=sys.argv[sys.argv.index('--')+1:]
out=os.path.abspath(argv[0]);src=argv[1] if len(argv)>1 else os.path.join(os.path.dirname(__file__),'fist_pose.py')
here=os.path.dirname(os.path.abspath(__file__))
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=os.environ.get('FIST_BODY') or os.path.join(here,'../../../Assets/CharacterValidation/DungeonMotion.fbx'))
rig=[o for o in bpy.data.objects if o.type=='ARMATURE'][0];mesh=[o for o in bpy.data.objects if o.type=='MESH'][0]
spec=importlib.util.spec_from_file_location('pose',src);pose=importlib.util.module_from_spec(spec);spec.loader.exec_module(pose)
D=pose.table(rig.data.bones)
B=rig.data.bones
R={}
def arm(b):
    if b.name in R:return R[b.name]
    R[b.name]=D.get(b.name,Q())@b.matrix_local.to_quaternion()
    return R[b.name]
for pb in rig.pose.bones:
    b=pb.bone
    if b.name not in D and (not b.parent or b.parent.name not in D):continue
    rest=b.matrix_local.to_quaternion();prest=b.parent.matrix_local.to_quaternion() if b.parent else Q()
    rest_local=prest.inverted()@rest
    want=(arm(b.parent).inverted() if b.parent else Q())@arm(b)
    pb.rotation_mode='QUATERNION';pb.rotation_quaternion=rest_local.inverted()@want
bpy.context.view_layer.update()
sc=bpy.context.scene
sc.render.engine='BLENDER_WORKBENCH';sc.display.shading.light='STUDIO';sc.display.shading.color_type='SINGLE'
sc.display.shading.single_color=(.62,.68,.72);sc.display.shading.show_cavity=True
sc.render.resolution_x=360;sc.render.resolution_y=360
cam=bpy.data.cameras.new('C');cam.type='ORTHO';cam.ortho_scale=.5
co=bpy.data.objects.new('C',cam);sc.collection.objects.link(co);sc.camera=co
hm=rig.matrix_world@rig.pose.bones['RightHand'].matrix
ax=[hm.to_3x3().col[i].normalized() for i in range(3)]
pts=[rig.matrix_world@rig.pose.bones['Right'+d+str(j)].head for d in ('Index','Middle','Ring','Little','Thumb') for j in (1,2,3)]+[hm.translation]
c=sum(pts,V())/len(pts)
cam.clip_start=2.72;cam.clip_end=3.3
views={'back':ax[2],'palm':-ax[2],'knuckles':ax[1],'thumb side':ax[0],'little side':-ax[0],'wrist':-ax[1]}
shots=[]
for name,d in views.items():
    co.location=c+d*3
    co.rotation_euler=(-d).to_track_quat('-Z','Y' if abs(d.dot(ax[1]))<.9 else 'Z').to_euler()
    p=os.path.join(os.path.dirname(out),'_'+name+'.png');sc.render.filepath=p;bpy.ops.render.render(write_still=True);shots.append(p)
import numpy as np
imgs=[]
for p in shots:
    im=bpy.data.images.load(p);a=np.array(im.pixels[:]).reshape(im.size[1],im.size[0],4);imgs.append(a);os.remove(p)
top=np.concatenate(imgs[:3],1);bot=np.concatenate(imgs[3:],1);sheet=np.concatenate([bot,top],0)
img=bpy.data.images.new('S',sheet.shape[1],sheet.shape[0]);img.pixels[:]=sheet.ravel();img.filepath_raw=out;img.file_format='PNG';img.save()
print('FIST REVIEW',out)
# Gaps: how far each finger's last two segments stay from the palm, and the thumb from the fingers (deformed mesh).
dg=bpy.context.evaluated_depsgraph_get();ev=mesh.evaluated_get(dg);me=ev.to_mesh()
g={vg.index:vg.name for vg in mesh.vertex_groups}
def verts(name,w=.6):return np.array([tuple(mesh.matrix_world@me.vertices[v.index].co) for v in mesh.data.vertices if any(g[e.group]==name and e.weight>w for e in v.groups)])
palm=verts('RightHand',.8)
from math import inf
def gap(a,b):
    if len(a)==0 or len(b)==0:return inf
    d=np.sqrt(((a[:,None,:]-b[None,:,:])**2).sum(-1));return d.min()
res=[]
for d in ('Index','Middle','Ring','Little'):
    res.append(f"{d} tip-palm {gap(verts('Right'+d+'3'),palm):.3f} mid-palm {gap(verts('Right'+d+'2'),palm):.3f}")
res.append(f"Thumb tip-index {gap(verts('RightThumb3'),np.concatenate([verts('RightIndex2'),verts('RightMiddle2')])):.3f} thumb-palm {gap(verts('RightThumb3'),palm):.3f}")
print('FIST GAPS',' | '.join(res))
