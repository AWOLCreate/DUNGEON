import bpy, os
from mathutils import Vector

root=os.path.dirname(__file__)
source=os.path.join(root,'HandPhotoRebuild','FeetRefined','FullerFingers','RelaxedThumbs','LowerJunction','BackRefined','DUNGEON_HandBackRefined.blend')
out=os.path.join(root,'Chibi08Hands');os.makedirs(out,exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=source)
body=next(o for o in bpy.data.objects if o.type=='MESH')
rig=bpy.data.objects['DUNGEON_Humanoid']
digits=['Index','Middle','Ring','Little','Thumb']
roots={s+d:rig.data.bones[s+d+'1'].head_local.copy() for s in ['Left','Right'] for d in digits}
segments={s+d:[(rig.data.bones[s+d+str(j)].head_local.copy(),rig.data.bones[s+d+str(j)].tail_local.copy()) for j in range(1,4)] for s in ['Left','Right'] for d in digits}
def nearest(p,segs):
    candidates=[]
    for a,b in segs:
        v=b-a;t=max(0,min(1,(p-a).dot(v)/v.length_squared))
        q=a+t*v;candidates.append(((p-q).length,q))
    return min(candidates,key=lambda x:x[0])[1]
for v in body.data.vertices:
    p=v.co.copy();delta=Vector()
    for side in ['Left','Right']:
        for digit in digits:
            key=side+digit
            w=sum(g.weight for g in v.groups if body.vertex_groups[g.group].name.startswith(key))
            if w<.001:continue
            r=roots[key];q=nearest(p,segments[key])
            factor=.83 if digit=='Thumb' else .64
            target=r+(p-r)*Vector((1,1,factor))
            if digit!='Thumb':
                radial=p-q
                target.x+=radial.x*.12
                target.y+=radial.y*.12
            delta+=(target-p)*w
    v.co=p+delta
adj=[[] for _ in body.data.vertices]
for e in body.data.edges:
    a,b=e.vertices;adj[a].append(b);adj[b].append(a)
for _ in range(14):
    coords=[v.co.copy() for v in body.data.vertices]
    for v in body.data.vertices:
        if abs(v.co.x)>.70 and 1.12<v.co.z<1.39 and adj[v.index]:
            avg=sum((coords[j] for j in adj[v.index]),Vector())/len(adj[v.index])
            v.co=coords[v.index].lerp(avg,.35)
bpy.context.view_layer.objects.active=rig
bpy.ops.object.mode_set(mode='EDIT')
for bone in rig.data.edit_bones:
    for key,r in roots.items():
        if bone.name.startswith(key):
            f=.83 if 'Thumb' in key else .64
            h,t=bone.head.copy(),bone.tail.copy()
            h.z=r.z+(h.z-r.z)*f;t.z=r.z+(t.z-r.z)*f
            bone.head=h;bone.tail=t
bpy.ops.object.mode_set(mode='OBJECT')
scene=bpy.context.scene;cam=scene.camera
for name,loc in [('HandBack',(4,1.4,1.65)),('HandThreeQuarter',(4,-2,1.36))]:
    cam.location=loc
    cam.rotation_euler=(Vector((.79,-.04,1.33))-cam.location).to_track_quat('-Z','Y').to_euler()
    cam.data.ortho_scale=.65
    scene.render.filepath=os.path.join(out,name+'.png');bpy.ops.render.render(write_still=True)
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(out,'DUNGEON_Chibi08Hands.blend'))
bpy.ops.object.select_all(action='DESELECT');body.select_set(True);rig.select_set(True)
bpy.ops.export_scene.fbx(filepath=os.path.join(out,'DUNGEON_Chibi08Hands.fbx'),use_selection=True,object_types={'MESH','ARMATURE'},use_armature_deform_only=True,add_leaf_bones=False,bake_anim=False,axis_forward='-Z',axis_up='Y')
