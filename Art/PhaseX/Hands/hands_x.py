"""Fuller hands for the player body (person's playtest: the hands looked wrong, fists read as claws).

  blender -b <copy of Art/PhaseVII/KistaHands.blend> --python Art/QA/Tools/shoulder_probe.py -- <out> fix
  ... then this script in the same session (see build_body.py), which exports <out>/DungeonMotion.fbx.

The fingers were thin, short and set apart, so a closed hand showed four separate knobs with gaps. Bones, weights,
UVs and topology stay as they are; only finger and thumb skin moves:
  - each finger is widened across the palm until it meets its neighbours, and thickened a little;
  - each finger tip is drawn out past the last joint, so the closed fingers reach into the palm;
  - the thumb is made fuller and a little longer.
"""
import bpy,bmesh,math,os,sys
from mathutils import Vector as V
def ease(x):
    x=max(0,min(1,x));return x*x*(3-2*x)
WIDE={'Index':1.46,'Middle':1.44,'Ring':1.44,'Little':1.4,'Thumb':1.2}
THICK={'Index':1.16,'Middle':1.16,'Ring':1.16,'Little':1.14,'Thumb':1.16}
LONG={'Index':.026,'Middle':.026,'Ring':.026,'Little':.022,'Thumb':.016}
def reshape(rig,mesh):
    groups=[g.name for g in mesh.vertex_groups]
    bm=bmesh.new();bm.from_mesh(mesh.data);layer=bm.verts.layers.deform.active
    moves=[]
    for side in ('Left','Right'):
        hand=rig.data.bones[side+'Hand']
        palm_up=(hand.head_local-hand.tail_local).normalized()
        K=(rig.data.bones[side+'Index1'].head_local-rig.data.bones[side+'Little1'].head_local).normalized()
        for v in bm.verts:
            inf={groups[i]:a for i,a in v[layer].items()}
            # Every digit that pulls on this vertex moves it by its own share, so the webs between digits stay smooth.
            shift=V();hit=False
            for d in WIDE:
                a=sum(inf.get(side+d+str(j),0) for j in (1,2,3))
                if a<.02:continue
                J=[rig.data.bones[side+d+str(j)] for j in (1,2,3)]
                axis=(J[2].tail_local-J[0].head_local).normalized()
                u=(v.co-J[0].head_local).dot(axis)
                if u<-.015:continue
                c=V()
                for b in J:
                    k=b.vector.normalized();t=max(0,min(b.length,(v.co-b.head_local).dot(k)));c+=(b.head_local+t*k)*inf.get(b.name,0)
                c/=a
                r=v.co-c;along=axis*r.dot(axis);r-=along
                if r.length>.08:continue
                across=K if d!='Thumb' else axis.cross(palm_up).normalized()
                ra=across*r.dot(across);rb=r-ra
                f=ease((u+.015)/.05)
                tip=ease((u-(J[2].head_local-J[0].head_local).dot(axis))/.03)
                shift+=a*(ra*(WIDE[d]-1)*f+rb*(THICK[d]-1)*f+axis*LONG[d]*tip);hit=True
            if hit:moves.append((v,v.co+shift))
    for v,co in moves:v.co=co
    bm.normal_update();bm.to_mesh(mesh.data);bm.free();mesh.data.update()
    return len(moves)
