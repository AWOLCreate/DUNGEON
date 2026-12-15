"""Finds finger and thumb angles for a closed fist on the game's body: every fingertip comes to rest just against the
palm, the middle segments close over it, and the thumb lies across the index and middle fingers.
Run:  blender -b -P Art/PhaseX/Hands/fist_tune.py      (prints the chosen numbers for fist.py)
"""
import bpy,os,itertools
import numpy as np
from mathutils import Quaternion as Q
from math import radians
here=os.path.dirname(os.path.abspath(__file__))
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=os.path.join(here,'../../../Assets/CharacterValidation/DungeonMotion.fbx'))
rig=[o for o in bpy.data.objects if o.type=='ARMATURE'][0];mesh=[o for o in bpy.data.objects if o.type=='MESH'][0]
def x(a):return Q((1,0,0),radians(a))
def y(a):return Q((0,1,0),radians(a))
def z(a):return Q((0,0,1),radians(a))
s=-1  # right hand
# Flexion turns about the knuckle line (index knuckle to little knuckle), not a fixed axis, so every finger closes
# straight toward the palm; gather turns about the palm's normal.
BB=rig.data.bones
K=(BB['RightIndex1'].head_local-BB['RightLittle1'].head_local).normalized()
F=(BB['RightMiddle2'].head_local-BB['RightMiddle1'].head_local).normalized()
N=K.cross(F).normalized()
SIGN=1
def finger(d,cum,gather):
    return {f'Right{d}{j}':Q(N,radians(gather*min(.16,cum[j-1]/510)))@Q(K,radians(SIGN*cum[j-1])) for j in (1,2,3)}
def thumbq(a,t):
    return {f'RightThumb{j}':z(-s*a*t[0][j-1])@x(a*t[1][j-1])@y(s*a*t[2][j-1]) for j in (1,2,3)}
def apply(D):
    R={}
    def arm(b):
        if b.name not in R:R[b.name]=D.get(b.name,Q())@b.matrix_local.to_quaternion()
        return R[b.name]
    for pb in rig.pose.bones:
        b=pb.bone
        if not b.name.startswith('Right') or not any(k in b.name for k in ('Index','Middle','Ring','Little','Thumb')):continue
        rest=b.matrix_local.to_quaternion();prest=b.parent.matrix_local.to_quaternion()
        want=arm(b.parent).inverted()@arm(b)
        pb.rotation_mode='QUATERNION';pb.rotation_quaternion=(prest.inverted()@rest).inverted()@want
    bpy.context.view_layer.update()
g={vg.index:vg.name for vg in mesh.vertex_groups}
idx={}
for v in mesh.data.vertices:
    for e in v.groups:
        if e.weight>.6:idx.setdefault(g[e.group],[]).append(v.index)
palm_i=[v.index for v in mesh.data.vertices if any(g[e.group]=='RightHand' and e.weight>.4 for e in v.groups)]
def coords(names):
    dg=bpy.context.evaluated_depsgraph_get();me=mesh.evaluated_get(dg).to_mesh()
    co=np.empty(len(me.vertices)*3);me.vertices.foreach_get('co',co);co=co.reshape(-1,3)
    out={n:co[idx[n]] if n!='palm' else co[palm_i] for n in names}
    mesh.evaluated_get(dg).to_mesh_clear();return out
def gap(a,b):return float(np.sqrt(((a[:,None,:]-b[None,:,:])**2).sum(-1)).min())
# Which way round closes the hand: the middle fingertip must come to the palm.
for sg in (1,-1):
    SIGN=sg;apply(finger('Middle',(90,190,250),0));c=coords(['RightMiddle3','palm'])
    print('FIST sign',sg,f"{gap(c['RightMiddle3'],c['palm'][::3]):.3f}")
    if gap(c['RightMiddle3'],c['palm'][::3])<.05:break
apply({})
best={}
D={}
for d,cur,gat in [('Index',(84,182,238),12),('Middle',(88,182,238),4),('Ring',(89,183,239),-4),('Little',(90,184,240),-16)]:
    choice=None
    for j1,a2,a3,gg in itertools.product(range(80,126,5),range(90,121,6),range(45,86,10),(gat,gat*.5,0,-gat*.5)):
        cum=(j1,j1+a2,j1+a2+a3)
        apply({**D,**finger(d,cum,gg)})
        c=coords([f'Right{d}3',f'Right{d}2','palm']);p=c['palm'][::3]
        tip=gap(c[f'Right{d}3'],p);mid=gap(c[f'Right{d}2'],p)
        score=abs(tip-.014)*3+max(0,mid-.02)+(.05 if tip<.006 else 0)+.0004*abs(cum[2]-cur[2])/10
        if choice is None or score<choice[0]:choice=(score,cum,gg,tip,mid)
    print('FIST',d,'cum',choice[1],'gather',choice[2],f'tip {choice[3]:.3f} mid {choice[4]:.3f}')
    D.update(finger(d,choice[1],choice[2]));best[d]=choice
# Thumb across the index and middle middle segments.
tchoice=None
for a,f0,f1,f2 in itertools.product(range(40,76,5),(.8,1.0,1.2),(1.1,1.39,1.7),(.6,.9,1.2)):
    t=((f0,.13,0),(.9,f1,2.1),(.54,f2,.53))
    apply({**D,**thumbq(a,t)})
    c=coords(['RightThumb3','RightThumb2','RightIndex2','RightMiddle2','palm'])
    over=np.concatenate([c['RightIndex2'],c['RightMiddle2']])
    tip=gap(c['RightThumb3'],over);body=gap(c['RightThumb2'],c['palm'][::3])
    score=abs(tip-.012)*3+abs(body-.015)+(.05 if tip<.005 else 0)
    if tchoice is None or score<tchoice[0]:tchoice=(score,a,t,tip,body)
print('FIST thumb a',tchoice[1],'t',tchoice[2],f'tip-over-fingers {tchoice[3]:.3f} base-palm {tchoice[4]:.3f}')
