import bpy, math, os, json, bmesh
from mathutils import Vector
base=os.path.join(os.path.dirname(__file__),os.environ.get('DUNGEON_VARIANT','AnatomyRebuild'))
out=os.path.join(base,'FeetRefined'); os.makedirs(out,exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=os.path.join(base,'DUNGEON_DrawingMatch_Rigged.blend'))
body=next(o for o in bpy.data.objects if o.type=='MESH')
rig=bpy.data.objects['DUNGEON_Humanoid']
bpy.ops.object.select_all(action='DESELECT'); body.select_set(True); bpy.context.view_layer.objects.active=body
def smoothstep(a,b,v):
    t=max(0,min(1,(v-a)/(b-a))); return t*t*(3-2*t)
# Preserve vertex order, UVs, and skin groups; shape the existing foot surface.
for v in body.data.vertices:
    x,y,z=v.co
    if z>.32:continue
    s=1 if x>=0 else -1; local=s*x-.38
    foot=1-smoothstep(.20,.32,z)
    # Narrow the heel relative to the forefoot.
    heel=smoothstep(-.15,.10,y)
    v.co.x=s*(.38+local*(1-.12*heel*foot))
    # Subtle medial plantar arch, fading before heel and toe contact patches.
    arch=math.exp(-((y+.10)/.105)**2)
    medial=1-smoothstep(-.10,.04,local)
    sole=1-smoothstep(.07,.16,z)
    v.co.z+=.035*arch*medial*sole*foot
    # Ease the instep into the toe box rather than a flat shoe-like roof.
    if y<-.20:
        v.co.z-=.012*smoothstep(-.20,-.40,y)*smoothstep(.07,.16,z)*foot
def relax(name,weight,iterations,factor):
    group=body.vertex_groups.new(name=name)
    for v in body.data.vertices:
        w=weight(v.co)
        if w>0:group.add([v.index],w,'REPLACE')
    mod=body.modifiers.new(name,'SMOOTH'); mod.vertex_group=name; mod.factor=factor; mod.iterations=iterations
    bpy.ops.object.modifier_move_up(modifier=mod.name)
    bpy.ops.object.modifier_apply(modifier=mod.name)
    group=body.vertex_groups.get(name)
    if group:body.vertex_groups.remove(group)
relax('FootSurfacePolish',lambda p:1-smoothstep(.20,.35,p.z),10,.6)
relax('BodyLightPolish',lambda p:0 if abs(p.x)>.57 and 1.0<p.z<1.55 else .65,4,.3)
for p in body.data.polygons:p.use_smooth=True
bm=bmesh.new(); bm.from_mesh(body.data)
report={'vertices':len(bm.verts),'nonmanifold_edges':sum(not e.is_manifold for e in bm.edges),'max_influences':max(len(v.groups) for v in body.data.vertices),'uv_layers':len(body.data.uv_layers),'notes':'Existing vertex topology, UVs and rig retained; minor foot shaping and smoothing only.'}
bm.free()
with open(os.path.join(out,'validation.json'),'w') as f:json.dump(report,f,indent=2)
scene=bpy.context.scene; cam=scene.camera
def render(name,pos,target,scale):
    cam.location=pos; cam.rotation_euler=(Vector(target)-cam.location).to_track_quat('-Z','Y').to_euler(); cam.data.ortho_scale=scale
    scene.render.filepath=os.path.join(out,name+'.png'); bpy.ops.render.render(write_still=True)
render('FeetThreeQuarter',(3,-5,2),(.0,-.10,.20),1.25)
render('FeetSide',(5,-.1,.4),(0,-.1,.2),1.1)
render('FullBody',(5,-8,3),(0,0,1.7),3.95)
for area in bpy.context.screen.areas:
    if area.type=='VIEW_3D':
        area.spaces.active.region_3d.view_location=(0,0,1.7)
        area.spaces.active.region_3d.view_distance=4.5
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(out,'DUNGEON_FeetRefined_Rigged.blend'))
rig.select_set(True)
bpy.ops.export_scene.fbx(filepath=os.path.join(out,'DUNGEON_FeetRefined_Rigged.fbx'),use_selection=True,object_types={'ARMATURE','MESH'},add_leaf_bones=False,use_armature_deform_only=True,bake_anim=False,axis_forward='-Z',axis_up='Y')
