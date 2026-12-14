"""Run from the original selected .blend. Never overwrite the sculpt or bind source."""
import bpy, os, math, json, sys
from mathutils import Vector as V, Quaternion as Q
from math import sin,cos,pi,radians,sqrt
out=os.path.dirname(os.path.abspath(__file__))
scene=bpy.context.scene
rig=bpy.data.objects['DUNGEON_Humanoid']
mesh=next(o for o in scene.objects if o.type=='MESH')
sides=[('Left',1),('Right',-1)]
bpy.ops.object.select_all(action='DESELECT')
rig.hide_set(False)
rig.select_set(True)
bpy.context.view_layer.objects.active=rig
rig.animation_data_clear()
bpy.ops.object.mode_set(mode='EDIT')
bones=rig.data.edit_bones
for side,s in sides:
    def chain(names,points):
        for n,p,t in zip(names,points,points[1:]):
            b=bones[side+n]
            b.head=(s*p[0],*p[1:])
            b.tail=(s*t[0],*t[1:])
            if n not in ('Shoulder','Foot','Toes'):b.align_roll(V((0,1,0)))
    chain(['Shoulder','UpperArm','LowerArm','Hand'],[(.10,-.036,2.265),(.426,0,2.235),(.572,.014,1.923),(.734,-.025,1.48),(.80,-.025,1.27)])
    chain(['UpperLeg','LowerLeg','Foot','Toes'],[(.246,.022,1.465),(.34,-.031,.906),(.38,.006,.235),(.38,-.288,.102),(.38,-.441,.092)])
    # Keep the base pivot and pad width; shorten only the exposed part.
    for i,d in enumerate([0,.004,.014,.020],1):
        if i<=3:bones[side+'Thumb'+str(i)].head.z+=d
        if i>1:bones[side+'Thumb'+str(i-1)].tail.z+=d
bones['Neck'].tail.z=bones['Head'].head.z=2.515
bpy.ops.object.mode_set(mode='OBJECT')
rig.show_in_front=True
rig.data.display_type='STICK'
def smooth(a,b,x):
    t=min(1,max(0,(x-a)/(b-a)))
    return t*t*(3-2*t)
def mix(w,v,t):
    return {k:w.get(k,0)*(1-t)+v.get(k,0)*t for k in w.keys()|v.keys()}
def pair(a,b,t):return {a:1-t,b:t}
def weights(x,y,z,w):
    side='Left' if x>0 else 'Right'
    x=abs(x)
    if z<1.32 and x<.60:
        if z<.49:
            toe=smooth(.218,.365,-y)
            foot=pair(side+'Foot',side+'Toes',toe)
            shin=smooth(.125,.37,z)*(1-smooth(.112,.25,-y))
            return mix(foot,{side+'LowerLeg':1},shin)
        if z<1.16:
            return pair(side+'LowerLeg',side+'UpperLeg',smooth(.73,1.08,z+.022*y))
    if 1.16<=z<1.96 and x<.55 and (z<1.66 or x<.43):
        thigh=(1-smooth(1.235,1.684,z))*smooth(.012,.173,x)
        core=pair('Hips','Spine',smooth(1.5,1.8,z))
        blend=mix(core,{side+'UpperLeg':1},thigh)
        return mix(w,blend,1-smooth(1.69,1.88,z))
    if x>.60 and z<1.65:
        if z<1.30:return w
        thumb=sum(v for k,v in w.items() if 'Thumb' in k)
        target=pair(side+'Hand',side+'Thumb1',thumb*(1-smooth(1.36,1.45,z)))
        target=mix(target,{side+'LowerArm':1},smooth(1.395,1.568,z-.32*(x-.734)))
        return mix(w,target,smooth(1.30,1.39,z))
    if 1.60<z<2.29 and x>.385:
        # Partition along the armpit rather than by height alone.
        arm=smooth(.385,.461,x)*smooth(.40,.49,x+.12*(z-2))
        elbow=smooth(1.76,2.083,z-.39*(x-.572))
        return mix(w,pair(side+'LowerArm',side+'UpperArm',elbow),arm*smooth(1.60,1.70,z)*(1-smooth(2.06,2.27,z)))
    if z>2.32:
        return mix(w,pair('Neck','Head',smooth(2.426,2.58,z)),smooth(2.34,2.526,z))
    return w
groups=mesh.vertex_groups
import bmesh
bm=bmesh.new()
bm.from_mesh(mesh.data)
layer=bm.verts.layers.deform.active
names=[g.name for g in groups]
indices={k:i for i,k in enumerate(names)}
for v in bm.verts:
    data=v[layer]
    old={names[i]:val for i,val in data.items()}
    thumb=sum(w for k,w in old.items() if 'Thumb' in k)
    if thumb and v.co.y<-.15:
        v.co.z+=.020*smooth(.12,.92,thumb)*smooth(1.35,1.20,v.co.z)*smooth(-.15,-.186,v.co.y)
    new=weights(*v.co,old)
    best=sorted(new.items(),key=lambda p:(-p[1],p[0]))[:4]
    total=sum(w for k,w in best if w>.00001)
    assert total>.001
    data.clear()
    for k,w in best:
        if w>.00001:data[indices[k]]=w/total
# Surface-neighbour smoothing cannot transfer weight between separate digits/limbs.
for _ in range(3):
    changes=[]
    for v in bm.verts:
        x,y,z=v.co
        if z<.13 or (abs(x)>.605 and z<1.32) or z>2.67:continue
        if len(v[layer].keys())==1 and all(n.other_vert(v)[layer].keys()==v[layer].keys() for n in v.link_edges):continue
        d=dict(v[layer].items())
        for e in v.link_edges:
            for k,w in e.other_vert(v)[layer].items():d[k]=d.get(k,0)+w/len(v.link_edges)
        best=sorted(d.items(),key=lambda p:-p[1])[:4]
        changes.append((v,best,sum(w for k,w in best)))
    for v,best,total in changes:
        v[layer].clear()
        for k,w in best:v[layer][k]=w/total
assert not any(not e.is_manifold for e in bm.edges)
bm.to_mesh(mesh.data)
bm.free()
mesh.data.update()
mesh.select_set(True)
for pb in rig.pose.bones:pb.matrix_basis.identity()
bpy.context.view_layer.update()
bpy.ops.export_scene.fbx(filepath=out+'/DungeonMotion.fbx',use_selection=True,object_types={'MESH','ARMATURE'},use_armature_deform_only=True,add_leaf_bones=False,bake_anim=False,axis_forward='-Z',axis_up='Y')
bpy.ops.wm.save_as_mainfile(filepath=out+'/Bind.blend')
