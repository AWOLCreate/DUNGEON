"""The fist's thumb, found by measurement (the person: "the thumb is going through the fingers").
Poses the game body's right hand in the Fist style of fist_pose.py, then searches the thumb's three joints (swing z,
fold x, roll y each, as fist_pose builds them) for the pose whose skin goes least into the fingers and palm while the
thumb pad rests on the front of the index and middle fingers. Prints "THUMB best ..." with the table to paste.
  blender -b -P Art/PhaseX/Hands/thumb_tune.py
"""
import bpy,os,sys,random,importlib.util,numpy as np
from mathutils import Vector as V,Quaternion as Q
from mathutils.bvhtree import BVHTree
from math import radians
here=os.path.dirname(os.path.abspath(__file__))
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=os.environ.get('FIST_BODY') or os.path.join(here,'../../../Assets/CharacterValidation/DungeonMotion.fbx'))
rig=[o for o in bpy.data.objects if o.type=='ARMATURE'][0];mesh=[o for o in bpy.data.objects if o.type=='MESH'][0]
spec=importlib.util.spec_from_file_location('pose',os.path.join(here,'fist_pose.py'));pose=importlib.util.module_from_spec(spec);spec.loader.exec_module(pose)
B=rig.data.bones
def x(a):return Q((1,0,0),radians(a))
def y(a):return Q((0,1,0),radians(a))
def z(a):return Q((0,0,1),radians(a))
D=pose.table(B,'Fist')
def apply(D):
    R={}
    def arm(b):
        if b.name not in R:R[b.name]=D.get(b.name,Q())@b.matrix_local.to_quaternion()
        return R[b.name]
    for pb in rig.pose.bones:
        b=pb.bone
        if not b.name.startswith('Right') or (b.name not in D and (not b.parent or b.parent.name not in D)):continue
        rest=b.matrix_local.to_quaternion();prest=b.parent.matrix_local.to_quaternion() if b.parent else Q()
        pb.rotation_mode='QUATERNION';pb.rotation_quaternion=(prest.inverted()@rest).inverted()@((arm(b.parent).inverted() if b.parent else Q())@arm(b))
    bpy.context.view_layer.update()
g={vg.index:vg.name for vg in mesh.vertex_groups}
W={}
for v in mesh.data.vertices:
    for e in v.groups:W.setdefault(g[e.group],{})[v.index]=e.weight
def ids(names,w):
    s=set()
    for n in names:s|={i for i,a in W.get(n,{}).items() if a>w}
    return s
thumb=sorted(ids(['RightThumb2','RightThumb3'],.5))
pad=sorted(ids(['RightThumb3'],.5))
others=ids(['Right'+d+str(j) for d in ('Index','Middle','Ring','Little') for j in (1,2,3)]+['RightHand'],.5)-ids(['RightThumb1','RightThumb2','RightThumb3'],.15)
front=sorted(ids(['RightIndex2','RightMiddle2','RightIndex3','RightMiddle3'],.5))
polys=[p.vertices[:] for p in mesh.data.polygons if all(i in others for i in p.vertices)]
def measure():
    dg=bpy.context.evaluated_depsgraph_get();me=mesh.evaluated_get(dg).to_mesh()
    co=np.array([tuple(v.co) for v in me.vertices])
    tree=BVHTree.FromPolygons([V(c) for c in co],polys)
    deep=0;count=0
    for i in thumb:
        p,n,_,d=tree.find_nearest(V(co[i]))
        if p is None:continue
        if (V(co[i])-p).dot(n)<0:deep=max(deep,d);count+=1
    f=co[front];t=co[pad]
    rest=np.sqrt(((t[:,None,:]-f[None,:,:])**2).sum(-1)).min()
    mesh.evaluated_get(dg).to_mesh_clear()
    return deep,count,rest
def thumb_table(P):
    T={}
    for j in range(3):
        sw,fo,ro=P[j]
        T['RightThumb'+str(j+1)]=z(sw)@x(fo)@y(-ro)
    return T
a,t=pose.STYLES['Fist']['thumb']
start=[(a*t[0][j],a*t[1][j],a*t[2][j]) for j in range(3)]
def score(P):
    D2=dict(D);D2.update(thumb_table(P));apply(D2)
    deep,count,rest=measure()
    return deep*40+count*.002+max(0,rest-.004)*8,deep,count,rest
best=start;bs=score(start)
print('THUMB start',[tuple(round(v,1) for v in j) for j in start],'depth %.4f inside %d rest %.4f'%bs[1:])
random.seed(3)
span=[(25,30,25),(30,35,25),(25,35,25)]
# What a thumb can do: (swing, fold, roll) ranges per joint, base to tip.
LIM=[((0,110),(-10,70),(-40,40)),((-20,30),(0,90),(-30,40)),((-15,15),(0,80),(-20,30))]
for it in range(int(os.environ.get('THUMB_ITER','500'))):
    k=1 if it<200 else .45 if it<380 else .2
    P=[tuple(min(LIM[j][m][1],max(LIM[j][m][0],best[j][m]+random.uniform(-1,1)*span[j][m]*k)) for m in range(3)) for j in range(3)]
    s=score(P)
    if s[0]<bs[0]:best,bs=P,s;print('THUMB better',it,'depth %.4f inside %d rest %.4f'%bs[1:])
print('THUMB best',[tuple(round(v,1) for v in j) for j in best],'depth %.4f inside %d rest %.4f'%bs[1:])
