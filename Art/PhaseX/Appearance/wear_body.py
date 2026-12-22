"""The body the wardrobe is cut for, read from the game's own model, and the brows of the drawn face. Body space: Z up, -Y ahead, the
character's left is +x, 3.4 units tall (1 unit is 500 mm in the game)."""
import os,sys,math
import numpy as np
here=os.path.dirname(os.path.abspath(__file__));sys.path[:0]=[here,os.path.join(here,'../../PhaseXII')]
import bpy
import tailor as T
from mathutils import Vector
from mathutils.bvhtree import BVHTree
BODY=os.path.abspath(os.path.join(here,'../../../Assets/CharacterValidation/DungeonMotion.fbx'))
def load(path):
    """The body, its armature and mesh as Blender sees them, and as tailor.py wants them."""
    bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=path);sc=bpy.context.scene
    mesh=[o for o in sc.objects if o.type=='MESH'][0];rig=[o for o in sc.objects if o.type=='ARMATURE'][0];names=[g.name for g in mesh.vertex_groups];M=mesh.matrix_world.copy();me=mesh.data
    W=np.zeros((len(me.vertices),len(names)))
    for v in me.vertices:
        for g in v.groups:W[v.index,g.group]=g.weight
    J={}
    for b in rig.data.bones:m=rig.matrix_world@b.matrix_local;J[b.name]=np.array(m.to_translation());J[b.name+'>']=np.array(m.to_3x3().col[1].normalized())
    return T.Body([(M@v.co)[:] for v in me.vertices],[p.vertices[:] for p in me.polygons],W,names,J),mesh,rig
B,MESH,RIG=load(BODY)
def drawn_face():
    """Face_Drawn as it is modelled (the eyes and brows EyeRig reads)."""
    old=set(bpy.data.objects);bpy.ops.import_scene.fbx(filepath=os.path.join(here,'Face_Drawn.fbx'));return [o for o in bpy.data.objects if o not in old and o.type=='MESH'][0]
FACE=drawn_face()
def brow_mesh():
    """The two brows of the drawn face: (points, triangles)."""
    me=FACE.data;M=FACE.matrix_world;k=[i for i,m in enumerate(me.materials) if m.name.split('.')[0]=='Hair'][0];v=np.array([(M@p.co)[:] for p in me.vertices]);f=[]
    for p in me.polygons:
        if p.material_index==k:q=list(p.vertices);f+=[(q[0],q[i],q[i+1]) for i in range(1,len(q)-1)]
    return v,np.array(f)
