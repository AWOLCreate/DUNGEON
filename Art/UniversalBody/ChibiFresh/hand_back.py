import bpy, os, math
from mathutils import Vector
base=os.path.join(os.path.dirname(__file__),'HandPhotoRebuild','FeetRefined','FullerFingers','RelaxedThumbs','LowerJunction')
out=os.path.join(base,'BackRefined');os.makedirs(out,exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=os.path.join(base,'DUNGEON_ThumbJunction.blend'))
body=next(o for o in bpy.data.objects if o.type=='MESH')
rig=bpy.data.objects['DUNGEON_Humanoid']
scene=bpy.context.scene;cam=scene.camera
cam.location=(4,1.4,1.65)
cam.rotation_euler=(Vector((.79,0,1.30))-cam.location).to_track_quat('-Z','Y').to_euler()
cam.data.ortho_scale=.72
scene.render.filepath=os.path.join(out,'Before.png');bpy.ops.render.render(write_still=True)
mesh=body.data
adj=[[] for _ in mesh.vertices]
for edge in mesh.edges:
    a,b=edge.vertices;adj[a].append(b);adj[b].append(a)
weights=[]
for v in mesh.vertices:
    hand=sum(g.weight for g in v.groups if any(s in body.vertex_groups[g.group].name for s in ['Hand','Index','Middle','Ring','Little','Thumb']))
    center=.58+max(0,2.35-v.co.z)*.20
    dorsal=max(0,min(1,(abs(v.co.x)-center+.01)/.045))
    weights.append(hand*dorsal)
    if 1.27<v.co.z<1.47 and hand>.2:
        taper=math.sin(math.pi*(v.co.z-1.27)/.20)**2
        excess=max(0,abs(v.co.x)-center-.035)
        v.co.x-= (1 if v.co.x>0 else -1)*excess*.32*taper*hand
for _ in range(10):
    coords=[v.co.copy() for v in mesh.vertices]
    for v,w,neighbors in zip(mesh.vertices,weights,adj):
        if w>.01 and neighbors:
            avg=sum((coords[j] for j in neighbors),Vector())/len(neighbors)
            v.co=coords[v.index].lerp(avg,.38*w)
scene.render.filepath=os.path.join(out,'HandBack.png');bpy.ops.render.render(write_still=True)
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(out,'DUNGEON_HandBackRefined.blend'))
bpy.ops.object.select_all(action='DESELECT');body.select_set(True);rig.select_set(True)
bpy.ops.export_scene.fbx(filepath=os.path.join(out,'DUNGEON_HandBackRefined.fbx'),use_selection=True,object_types={'MESH','ARMATURE'},use_armature_deform_only=True,add_leaf_bones=False,bake_anim=False,axis_forward='-Z',axis_up='Y')
