import bpy, math, os, json
from mathutils import Vector
OUT=os.path.join(os.path.dirname(os.path.abspath(__file__)), 'HandPhotoRebuild')
os.makedirs(OUT,exist_ok=True)
bpy.ops.object.select_all(action='SELECT')
bpy.ops.object.delete(use_global=False)
parts=[]
def ell(name, p, s):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=32, ring_count=20, location=p)
    o=bpy.context.object; o.name=name; o.scale=s
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    parts.append(o); return o
def limb(name,a,b,r1,r2):
    a,b=Vector(a),Vector(b)
    for i in range(33):
        t=i/32; p=a.lerp(b,t); r=r1*(1-t)+r2*t
        ell(name,p,(r,r*.9,r))
def loft(name, sections):
    vs=[]; fs=[]; n=32
    for x,y,z,rx,ry in sections:
        for j in range(n):
            a=2*math.pi*j/n; vs.append((x+rx*math.cos(a),y+ry*math.sin(a),z))
    for i in range(len(sections)-1):
        for j in range(n):
            a=i*n+j; b=i*n+(j+1)%n; fs.append((a,b,b+n,a+n))
    fs.extend([tuple(reversed(range(n))),tuple((len(sections)-1)*n+j for j in range(n))])
    me=bpy.data.meshes.new(name); me.from_pydata(vs,[],fs); me.update()
    ob=bpy.data.objects.new(name,me); bpy.context.collection.objects.link(ob); parts.append(ob)
    bpy.context.view_layer.objects.active=ob
    su=ob.modifiers.new('Contour interpolation','SUBSURF'); su.levels=2
    bpy.ops.object.modifier_apply(modifier=su.name)
    return ob
# Z up, front faces -Y. Total height 3.4, head height 1.0.
ell('Cranium',(0,-.035,2.94),(.435,.425,.44))
limb('Neck',(0,0,2.30),(0,0,2.60),.145,.145)
# A single loft establishes the chest-waist-pelvis contour without stacked lobes.
profiles=[(1.28,.13,.16),(1.36,.29,.23),(1.48,.40,.26),
          (1.62,.395,.255),(1.78,.38,.245),(1.94,.39,.25),
          (2.10,.425,.26),(2.24,.43,.245),(2.34,.39,.21),
          (2.39,.29,.18),(2.44,.17,.15)]
verts=[]; faces=[]; N=40
for z,rx,ry in profiles:
    for j in range(N):
        a=2*math.pi*j/N
        offset=.025*math.exp(-((z-1.50)/.20)**2)-.018*math.exp(-((z-2.10)/.20)**2)
        verts.append((rx*math.cos(a),offset+ry*math.sin(a),z))
for i in range(len(profiles)-1):
    for j in range(N):
        a=i*N+j; b=i*N+(j+1)%N; faces.append((a,b,b+N,a+N))
faces.extend([tuple(reversed(range(N))),tuple((len(profiles)-1)*N+j for j in range(N))])
mesh=bpy.data.meshes.new('TorsoLoft'); mesh.from_pydata(verts,[],faces); mesh.update()
o=bpy.data.objects.new('Torso',mesh); bpy.context.collection.objects.link(o); parts.append(o)
bpy.context.view_layer.objects.active=o
sub=o.modifiers.new('Anatomical contour','SUBSURF'); sub.levels=2
bpy.ops.object.modifier_apply(modifier=sub.name)
hand_paths={}
for side in (-1,1):
    def P(x,y,z): return (side*x,y,z)
    limb('Trapezius',P(.12,.045,2.40),P(.36,.035,2.30),.085,.10)
    loft('ContinuousLeg',[(side*x,y,z,rx,ry) for x,y,z,rx,ry in [
        (.38,0,.12,.13,.15),(.38,0,.24,.135,.145),
        (.375,.015,.38,.145,.15),(.365,.035,.56,.18,.18),
        (.355,.025,.72,.185,.18),(.345,-.015,.88,.155,.16),
        (.33,-.025,1.00,.17,.175),(.30,0,1.18,.205,.21),
        (.26,.01,1.38,.215,.23),(.23,.015,1.55,.195,.22),
        (.23,.015,1.65,.16,.17)]])
    ell('BareFoot',P(.38,-.12,.15),(.195,.285,.15))
    ell('Forefoot',P(.38,-.285,.115),(.205,.18,.10))
    for toe in range(5):
        tx=.24+toe*.071
        ell('Toe',P(tx,-.40+toe*.018,.095),(.047-toe*.004,.085-toe*.007,.062-toe*.004))
    # Clearance is needed for remeshing and independent arm deformation.
    def P(x,y,z): return (side*(x+max(0,2.35-z)*.20),y,z)
    loft('ContinuousArm',[(*P(x,y,z),rx,ry) for x,y,z,rx,ry in [
        (.56,-.025,1.43,.085,.09),(.56,-.025,1.50,.095,.10),
        (.54,-.015,1.65,.13,.12),(.51,0,1.80,.15,.135),
        (.48,0,1.93,.125,.125),(.44,0,2.08,.16,.15),
        (.38,0,2.25,.18,.17),(.36,0,2.34,.14,.14)]])
    loft('Palm',[(*P(x,y,z),rx,ry) for x,y,z,rx,ry in [
        (.58,0,1.24,.06,.16),(.58,0,1.29,.075,.175),
        (.575,0,1.38,.085,.16),(.565,-.015,1.46,.07,.105),
        (.56,-.025,1.50,.065,.085)]])
    hand_paths[side]={}
    for i in range(4):
        y=-.14+i*.095; z=[1.275,1.29,1.275,1.245][i]
        length=[.22,.255,.235,.175][i]
        path=[P(.59,y,z),P(.59,y,z-length*.45),P(.575,y-.008,z-length*.76),P(.55,y-.016,z-length)]
        hand_paths[side][['Index','Middle','Ring','Little'][i]]=path
        for j in range(3):limb('Finger',path[j],path[j+1],.038-j*.003,.035-j*.003)
    path=[P(.555,-.105,1.43),P(.53,-.215,1.365),P(.515,-.285,1.285),P(.50,-.305,1.215)]
    hand_paths[side]['Thumb']=path
    for j in range(3):limb('Thumb',path[j],path[j+1],.055-j*.006,.049-j*.006)
bpy.ops.object.select_all(action='DESELECT')
for o in parts: o.select_set(True)
bpy.context.view_layer.objects.active=parts[0]
bpy.ops.object.join(); body=bpy.context.object; body.name='DUNGEON_Chibi_SculptBase'
bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
mod=body.modifiers.new('Continuous surface','REMESH'); mod.mode='VOXEL'; mod.voxel_size=.014; mod.use_smooth_shade=True
bpy.ops.object.modifier_apply(modifier=mod.name)
mod=body.modifiers.new('Surface relaxation','SMOOTH'); mod.factor=1.0; mod.iterations=24
bpy.ops.object.modifier_apply(modifier=mod.name)
for p in body.data.polygons: p.use_smooth=True
# Relax the loft intersections locally without thinning fingers and toes.
vg=body.vertex_groups.new(name='SurfaceRefine')
for v in body.data.vertices:
    w=math.exp(-((v.co.z-2.34)/.13)**2)
    if w>.01: vg.add([v.index],w,'REPLACE')
sm=body.modifiers.new('Shoulder transition cleanup','SMOOTH'); sm.factor=1; sm.iterations=35; sm.vertex_group=vg.name
bpy.ops.object.modifier_apply(modifier=sm.name)
vg=body.vertex_groups.get('SurfaceRefine')
if vg: body.vertex_groups.remove(vg)
# Give the bare feet a stable sole, retaining the rounded upper silhouette.
for v in body.data.vertices:
    if v.co.z < .09:
        v.co.z=.035+.055*(max(0,v.co.z)/.09)**3
mat=bpy.data.materials.new('MAT_Clay'); mat.diffuse_color=(.46,.52,.56,1); mat.use_nodes=True
mat.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value=(.46,.52,.56,1)
mat.node_tree.nodes['Principled BSDF'].inputs['Roughness'].default_value=.72
body.data.materials.append(mat)
# Measure connected components and manifold edges, without assuming join equals fusion.
import bmesh
bm=bmesh.new(); bm.from_mesh(body.data)
seen=set(); sizes=[]
for v in bm.verts:
    if v in seen: continue
    todo=[v]; seen.add(v); count=0
    while todo:
        q=todo.pop(); count+=1
        for e in q.link_edges:
            w=e.other_vert(q)
            if w not in seen: seen.add(w); todo.append(w)
    sizes.append(count)
report={'stage':'Sculpt base; not production rigged','components':len(sizes),'component_sizes':sizes,'nonmanifold_edges':sum(not e.is_manifold for e in bm.edges),'vertices':len(bm.verts),'faces':len(bm.faces),'remaining':['Visual approval','Deformation retopology','UVs','Full humanoid rig and skinning','Unity import validation']}
bm.free()
with open(os.path.join(OUT,'validation.json'),'w') as f: json.dump(report,f,indent=2)
scene=bpy.context.scene; scene.render.engine='CYCLES'; scene.cycles.samples=24
scene.render.resolution_x=900; scene.render.resolution_y=1000; scene.render.resolution_percentage=100
scene.world.color=(.24,.24,.24)
def aim(o,p): o.rotation_euler=(Vector(p)-o.location).to_track_quat('-Z','Y').to_euler()
for name,pos,power,size in [('Key',(-3,-4,6),450,4),('Fill',(4,-2,3),300,3),('Rim',(1,3,5),500,3)]:
    bpy.ops.object.light_add(type='AREA',location=pos); o=bpy.context.object; o.name=name; o.data.energy=power; o.data.shape='DISK'; o.data.size=size; aim(o,(0,0,1.7))
bpy.ops.object.camera_add(location=(0,-8,1.7)); cam=bpy.context.object; cam.data.type='ORTHO'; cam.data.ortho_scale=3.95; scene.camera=cam
views={'Front':(0,-8,1.7),'Side':(8,0,1.7),'Back':(0,8,1.7),'ThreeQuarter':(5,-8,3.0)}
bpy.ops.object.select_all(action='DESELECT'); body.select_set(True); bpy.context.view_layer.objects.active=body
for area in bpy.context.screen.areas:
    if area.type=='VIEW_3D': area.spaces.active.region_3d.view_distance=5
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT,'DUNGEON_Chibi_SculptBase.blend'))
for name,pos in views.items():
    cam.location=pos; aim(cam,(0,0,1.7)); scene.render.filepath=os.path.join(OUT,name+'.png'); bpy.ops.render.render(write_still=True)
exec(compile(open(os.path.join(os.path.dirname(__file__),'rig.py')).read(),'rig.py','exec'))
