import bpy, os, math, json, bmesh
from mathutils import Vector
root=os.path.dirname(__file__)
out=os.path.join(root,'SelectedCharacter');os.makedirs(out,exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=os.path.join(root,'Chibi08Hands','DUNGEON_Chibi08Hands.blend'))
body=next(o for o in bpy.data.objects if o.type=='MESH')
rig=bpy.data.objects['DUNGEON_Humanoid']
def smooth(a,b,x):
    t=max(0,min(1,(x-a)/(b-a)));return t*t*(3-2*t)
for v in body.data.vertices:
    x,y,z=v.co
    if z>.30:continue
    side=1 if x>0 else -1;u=abs(x)
    fade=1-smooth(.18,.30,z)
    front=1-smooth(-.41,-.33,y)
    grooves=sum(math.exp(-((u-g)/.016)**2) for g in [.275,.346,.417,.488])
    v.co.y+=.038*grooves*front*fade
    v.co.z-=.016*grooves*front*smooth(.055,.11,z)*fade
    # Round out five short toe pads rather than a single flat toe box.
    pads=max(math.exp(-((u-c)/w)**2) for c,w in [(.24,.03),(.311,.028),(.382,.027),(.453,.025),(.524,.023)])
    v.co.z+=.018*pads*front*smooth(.055,.105,z)*fade
    v.co.x=side*(.38+(u-.38)*(1+.06*front*fade))
    # Preserve heel/ball contact while keeping a shallow medial arch.
    v.co.z=max(.035,v.co.z)
adj=[[] for _ in body.data.vertices]
for e in body.data.edges:
    a,b=e.vertices;adj[a].append(b);adj[b].append(a)
for _ in range(9):
    coords=[v.co.copy() for v in body.data.vertices]
    for v in body.data.vertices:
        if v.co.z<.19 and v.co.y<-.30 and adj[v.index]:
            avg=sum((coords[j] for j in adj[v.index]),Vector())/len(adj[v.index])
            v.co=coords[v.index].lerp(avg,.4)
for p in body.data.polygons:p.use_smooth=True
scene=bpy.context.scene;cam=scene.camera
def render(name,pos,target,scale):
    cam.location=pos;cam.rotation_euler=(Vector(target)-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.ortho_scale=scale
    scene.render.filepath=os.path.join(out,name+'.png');bpy.ops.render.render(write_still=True)
for name,pos in [('Front',(0,-8,1.7)),('Side',(8,0,1.7)),('Back',(0,8,1.7)),('FullCharacter',(5,-8,3))]:
    render(name,pos,(0,0,1.7),3.95)
render('Feet',(2,-4,1.6),(0,-.15,.20),1.42)
bm=bmesh.new();bm.from_mesh(body.data)
seen=set();components=0
for v in bm.verts:
    if v in seen:continue
    components+=1;stack=[v];seen.add(v)
    while stack:
        a=stack.pop()
        for e in a.link_edges:
            b=e.other_vert(a)
            if b not in seen:seen.add(b);stack.append(b)
report={'vertices':len(bm.verts),'faces':len(bm.faces),'components':components,'nonmanifold_edges':sum(not e.is_manifold for e in bm.edges),'uv_layers':len(body.data.uv_layers),'max_influences':max(len(v.groups) for v in body.data.vertices),'remaining':['Hand and foot visual matching approval','Purpose-built deformation topology','Updated pose and weight checks','Unity Humanoid Avatar validation'],'notes':'Selected Chibi08 hand proportion pass and Feet01-inspired toe contour pass. Not an exact concept reconstruction or production-ready certification.'}
bm.free()
with open(os.path.join(out,'validation.json'),'w') as f:json.dump(report,f,indent=2)
cam.location=(5,-8,3);cam.rotation_euler=(Vector((0,0,1.7))-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.ortho_scale=3.95
for area in bpy.context.screen.areas:
    if area.type=='VIEW_3D':
        area.spaces.active.region_3d.view_location=(0,0,1.7)
        area.spaces.active.region_3d.view_distance=4.5
bpy.ops.object.select_all(action='DESELECT');body.select_set(True);rig.select_set(True)
bpy.context.view_layer.objects.active=body
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(out,'DUNGEON_SelectedCharacter.blend'))
bpy.ops.export_scene.fbx(filepath=os.path.join(out,'DUNGEON_SelectedCharacter.fbx'),use_selection=True,object_types={'MESH','ARMATURE'},use_armature_deform_only=True,add_leaf_bones=False,bake_anim=False,axis_forward='-Z',axis_up='Y')
print(json.dumps(report))
