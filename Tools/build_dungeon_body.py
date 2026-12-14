"""Author the approval cage directly as connected anatomical lofts."""
from math import cos, sin, pi, exp, copysign
from pathlib import Path

import bpy
import bmesh
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree


out = Path(__file__).resolve().parents[1] / "Art" / "UniversalBody" / "Blockout07_LowPoly"
out.mkdir(parents=True, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
verts, faces = [], []


def vertex(p):
    verts.append(Vector(p))
    return len(verts) - 1


def ellipse(x, y, z, rx, ry, n):
    return [vertex((x + rx*cos(2*pi*i/n), y + ry*sin(2*pi*i/n), z))
            for i in range(n)]


def join(a, b, align=False, skip=()):
    assert len(a) == len(b)
    if align:
        variants = [s[i:]+s[:i] for s in (b, b[::-1]) for i in range(len(b))]
        b = min(variants, key=lambda s: sum((verts[i]-verts[j]).length_squared
                                            for i, j in zip(a, s)))
    for i in range(len(a)):
        if i not in skip:
            j = (i+1) % len(a)
            faces.append((a[i], a[j], b[j], b[i]))


# The lowest ring divides at the crotch. Two lateral windows become armholes.
profile = [
    (1.24,.462,.222,.035),(1.33,.469,.251,.037),(1.46,.46,.257,.025),
    (1.58,.427,.228,.014),(1.70,.431,.243,.013),(1.82,.47,.265,.017),
    (1.95,.503,.285,.014),(2.08,.529,.287,.019),(2.23,.504,.236,.025),
    (2.28,.394,.192,.023),(2.31,.241,.157,.014),(2.335,.158,.139,.009),
    (2.375,.15,.14,.01),(2.415,.157,.144,0),
    (2.449,.26,.223,-.051),(2.52,.361,.307,-.052),(2.65,.434,.367,-.035),
    (2.84,.468,.405,-.012),(3.04,.465,.418,.009),(3.20,.42,.386,.022),
    (3.32,.318,.30,.025),(3.39,.177,.169,.022),(3.407,.061,.06,.018)]
rings = [ellipse(0,y,z,rx,ry,16) for z,rx,ry,y in profile]
def bell(value,center,width):
    return exp(-((value-center)/width)**2)

for row,(z,rx,ry,cy) in enumerate(profile):
    for i,index in enumerate(rings[row]):
        p=verts[index]
        c,s=cos(i*pi/8),sin(i*pi/8)
        a=abs(c)
        if row >= 14:
            p.x=1.17*rx*copysign(a**.94,c)
            p.y=cy+1.21*ry*copysign(abs(s)**.95,s)
            p.z+=.053*(1+s)*bell(z,2.51,.13)
            continue
        front,back=max(0,-s),max(0,s)
        # Sternum between paired chest planes; rib arch drops at the flanks.
        p.y-=front*(.087*bell(abs(p.x),.21,.139)*bell(z,2.045,.13)
                    +.024*bell(p.x,0,.16)*bell(z,1.64,.16))
        p.z-=front*.063*a*bell(z,1.86,.10)
        p.z+=front*(.037*bell(a,.56,.24)-.026)*bell(z,2.23,.07)
        # Lift the clavicles outward from the notch, with a soft hollow underneath.
        p.y+=front*(.042*bell(abs(p.x),.19,.11)*bell(z,2.23,.044)
                    -.041*bell(abs(p.x),.20,.14)*bell(z,2.28,.037)
                    +.034*bell(abs(p.x),.24,.15)*bell(z,1.94,.051)
                    -.044*bell(abs(p.x),.32,.10)*bell(z,1.46,.089)
                    -.036*bell(p.x,0,.17)*bell(z,1.53,.13))
        p.z+=front*(.065*a-.035)*bell(z,1.45,.12)
        # Paired scapulae and gluteal masses, separated by a shallow spinal plane.
        p.y+=back*(.065*bell(abs(p.x),.24,.14)*bell(z,2.08,.15)
                   +.099*bell(abs(p.x),.21,.16)*bell(z,1.30,.17)
                   -.025*bell(p.x,0,.10)*bell(z,1.75,.48))
        if row <= 2:
            p.z+=(.085*a*a-.054*front*(1-a))*[1,.81,.43][row]
        p.x*=1-.22*bell(z,1.83,.49)
for k,(a,b) in enumerate(zip(rings,rings[1:])):
    join(a,b,skip=(14,15,0,1,6,7,8,9) if k in (6,7) else ())
faces.append(rings[-1])
bottom = rings[0]
chord = [vertex((0,t*.222+.035,1.195-.039*(1-t*t))) for t in (.5,0,-.5)]


def leg(side):
    root = ([bottom[i%16] for i in range(-4,5)]+chord if side==1
            else [bottom[i] for i in range(4,13)]+chord[::-1])
    previous = root
    for x,y,z,rx,ry in [
        (.245,.013,1.168,.222,.255),(.263,.012,1.036,.227,.252),
        (.291,-.004,.853,.20,.216),(.309,-.024,.714,.163,.17),
        (.317,-.041,.647,.153,.166),(.32,-.029,.58,.156,.158),
        (.332,.023,.487,.179,.194),(.347,.038,.364,.168,.184),
        (.352,.025,.26,.127,.145),(.354,.015,.201,.117,.146),
        (.357,-.048,.179,.147,.217),(.363,-.140,.142,.183,.308),
        (.366,-.16,.108,.19,.326),
        (.367,-.165,.069,.196,.327),(.367,-.165,.022,.19,.323),
        (.367,-.165,.008,.169,.295)]:
        r = ellipse(x*side,y,z,rx,ry,12)
        # Turn the toe box outward slightly and narrow the heel.
        if z < .18:
            for i in r:
                p = verts[i]
                fore = (y-p.y)/ry
                offset=(p.x-x*side)*side/rx
                p.x=x*side+side*(rx*copysign(abs(offset)**.82,offset)*(1.01+.24*fore)+.05*fore)
                p.y=y-ry*copysign(abs(fore)**.79,fore)
                p.z+=.036*bell(fore,.1,.45)*max(0,-offset)-.026*max(0,fore)*bell(z,.145,.055)
                p.y+=.040*max(0,offset)*max(0,fore)
                p.z+=.024*max(0,-offset)*max(0,fore)*bell(z,.11,.045)
                p.x=x*side+(p.x-x*side)*1.13
                p.y=.02+(p.y-.02)*1.10
        else:
            for i in r:
                p=verts[i]
                a=(p.x*side-x)/rx
                f=(y-p.y)/ry
                p.y-=.029*max(0,f)**3*bell(z,.647,.05)
                p.z+=.037*a*bell(z,.51,.14)-.027*a*bell(z,.75,.18)
                p.y-=.038*max(0,f)*bell(a,.35,.54)*bell(z,.86,.19)
                p.x+=side*.022*bell(a,-.80,.29)*bell(z,.715,.072)*-1
        for i in r:
            verts[i].x+=side*.026*max(0,1-z/.65)
        join(previous,r,align=previous is root)
        previous=r
    faces.append(previous)


armframes=[]
def arm(side):
    center = 0 if side==1 else 8
    def at(row, offset):
        return rings[row][(center+offset)%16]
    rim = ([at(6,i) for i in range(-2,3)]+[at(7,2)]
           +[at(8,i) for i in range(2,-3,-1)]+[at(7,-2)])
    d = Vector((.54,-.09,-.837)).normalized()
    u = Vector((1,0,0))
    u = (u-d*u.dot(d)).normalized()
    v = u.cross(d).normalized()
    u,v = .866*u+.5*v,-.5*u+.866*v

    # The thumb is on the forward/radial edge. The fingers hang toward the
    # floor, rather than inheriting the old outward-sloping forearm axis.
    fall=Vector((.065,.025,-1)).normalized()
    width=Vector((0,1,0))
    width=(width-fall*width.dot(fall)).normalized()
    inward=width.cross(fall).normalized()
    def direction(root,tip):
        return (sum((verts[i] for i in tip),Vector())/len(tip)
                -sum((verts[i] for i in root),Vector())/len(root)).normalized()
    def p(c,a,b,length=0):
        q = Vector(c)+width*(1.18*a)+inward*(1.19*b)+fall*length
        return vertex((q.x*side,q.y,q.z))

    prev = rim
    for x,y,z,rx,ry in [
        (.475,.012,2.079,.148,.173),(.55,.017,1.982,.193,.201),
        (.581,.016,1.892,.184,.19),(.626,.024,1.776,.130,.134),
        (.672,.011,1.676,.140,.141),(.699,.002,1.588,.128,.123),
        (.732,-.014,1.499,.107,.106)]:
        shoulder=max(0,min(1,(.63-x)/.155))
        x+=.064*shoulder+.029*bell(z,1.943,.093)
        x-=.042*max(0,min(1,(1.96-z)/.42))
        z-=.022*bell(z,2.05,.055)
        pole = Vector((.22,.0,.976))
        cap=shoulder*max(0,min(1,(z-1.93)/.105))
        su=u.lerp(.866*pole+.5*Vector((0,1,0)),cap).normalized()
        sv=v.lerp(-.5*pole+.866*Vector((0,1,0)),cap).normalized()
        wrist=max(0,min(1,(1.76-z)/.24))
        turn=d.rotation_difference(fall)
        su=su.lerp(turn@u,wrist).normalized()
        sv=sv.lerp(turn@v,wrist).normalized()
        r=[]
        for i in range(12):
            q=Vector((x,y,z))+su*rx*cos(i*pi/6)+sv*ry*sin(i*pi/6)
            r.append(vertex((side*q.x,q.y,q.z)))
        join(prev,r,align=prev is rim)
        armframes.append((side,r))
        prev=r
    origin=(.695,-.016,1.477)
    grid=[(i,-1) for i in range(5)]+[(4,0)]+[(i,1) for i in range(4,-1,-1)]+[(0,0)]
    palm=[]
    for depth,span,thick in [(0,.109,.078),(.051,.15,.082),(.113,.178,.079),
                              (.17,.183,.07),(.218,.178,.062)]:
        r=[]
        for i,j in grid:
            lateral=(i-2)/2
            pad=0
            if j==1:
                # Thumb mound and heel support a shallow central palm hollow.
                pad=(.031*bell(lateral,-.53,.48)*bell(depth,.106,.069)
                     +.021*bell(lateral,.57,.48)*bell(depth,.099,.071)
                     +.012*bell(depth,.169,.033)*(1-.55*lateral*lateral))
            r.append(p(origin,lateral*span,j*thick*(1-.23*lateral*lateral)+pad,
                       depth-.015*lateral*lateral))
        join(prev,r,align=not palm,skip=(10,11) if len(palm)==2 else ())
        palm.append(r)
        prev=r
    # Each digit begins on a real perimeter of the palm, sharing its web vertices.
    tips=dict(zip(grid,prev))
    for i in (1,2,3):
        tips[i,0]=p(origin,(i-2)*.089,0,.208)
    for i,length in enumerate((.213,.235,.213,.171)):
        root=[tips[i,-1],tips[i+1,-1],tips[i+1,0],tips[i+1,1],tips[i,1],tips[i,0]]
        prev=root
        for t,rad in [(.14,1),(.48,.92),(.78,.86),(.94,.71),(1,.32)]:
            a=(i-1.5)*(.089+.015*t)+.008*t*t
            curl=(.048+.009*i)*t*t
            tilt=.52*t
            r=[p(origin,a+.044*rad*cos(j*pi/3),curl+.055*rad*sin(j*pi/3)*cos(tilt),
                 .217+length*(t-.045*t*t)-.055*rad*sin(j*pi/3)*sin(tilt)) for j in range(6)]
            join(prev,r,align=prev is root)
            prev=r
        faces.append(prev)
        assert direction(root,prev).z < -.87, "Finger no longer hangs down"
    root=[palm[1][i] for i in (10,11,0)]+[palm[2][i] for i in (0,11,10)]
    prev=root
    for t,rad in [(.12,1),(.50,.98),(.82,.95),(.94,.75),(1,.34)]:
        r=[p(origin,-.197-.133*t+(.022+.012*t)*rad*cos(j*pi/3),
             -.018*t+.054*rad*sin(j*pi/3),.08+.122*t+.032*rad*cos(j*pi/3))
           for j in range(6)]
        join(prev,r,align=prev is root)
        prev=r
    faces.append(prev)
    thumb=direction(root,prev)
    assert thumb.y < -.7 and abs(thumb.x)<.2, "Thumb should lead forward, not sideways"
    print("Thumb direction (forward is -Y):",tuple(round(v,3) for v in thumb))


limbs=[]
for side in (1,-1):
    start=len(verts)
    leg(side)
    limbs.append((range(start,len(verts)),Vector((side*.29,-.031,.62)),55))
    start=len(verts)
    arm(side)
    limbs.append((range(start,len(verts)),Vector((side*.626,.024,1.776)),-55))
def sample(value,keys):
    if value<=keys[0][0]:
        return keys[0][1]
    for (a,l),(b,r) in zip(keys,keys[1:]):
        if value<=b:
            return l+(r-l)*(value-a)/(b-a)
    return keys[-1][1]

# Crown and soles define the scale; all intermediate landmarks come from
# the drawn figure, not the head-count annotation.
heights=[(0,0),(.10,.13),(.20,.27),(.36,.46),(.49,.59),(.65,.73),
         (.85,.90),(1.16,1.115),(1.48,1.416),(1.70,1.54),(1.95,1.70),
         (2.08,1.93),(2.23,2.095),(2.335,2.215),(2.375,2.255),(2.415,2.278)]
widths=[(0,1),(.90,1),(1.16,.98),(1.46,.94),(1.70,.91),(1.95,.86),
        (2.08,.74),(2.23,.73),(2.28,.76),(2.31,.83),(2.335,1.13),(2.415,1.14)]
armids={i for indices,_,angle in limbs if angle<0 for i in indices}
legids={i for indices,_,angle in limbs if angle>0 for i in indices}
headids={i for ring in rings[14:] for i in ring}
armrings={i for _,loop in armframes for i in loop}
for i,pnt in enumerate(verts):
    if i in headids or i in armrings:
        continue
    z=pnt.z
    if i in armids:
        # Translate and gently incline the hand as a unit; do not compress
        # its knuckles or change thumb direction to imitate the drawn pose.
        side=1 if pnt.x>0 else -1
        pnt.x+=side*(.096+.17*(1.477-z))
        pnt.z+=.051
        continue
    pnt.x*=sample(z,widths)
    if i in legids:
        side=1 if pnt.x>0 else -1
        center=sample(z,[(0,.39),(.48,.34),(.85,.29),(1.2,.25)])
        pnt.x+=(pnt.x-side*center)*(.19*bell(z,.51,.22)+.13*bell(z,.23,.09))
        pnt.x-=side*.022*bell(z,.82,.26)
        pnt.y+=.042*bell(z,.55,.22)
    pnt.y-=.043*bell(z,1.71,.46)
    pnt.z=sample(z,heights) if z>=0 else z

# Front and side radii are independent: full cheeks, a nearly round crown,
# and a short neck under the skull instead of the previous flattened chin.
headrows=[(2.285,.205,.181,.025),(2.327,.298,.268,-.005),
          (2.435,.414,.378,-.027),(2.61,.536,.475,-.018),
          (2.83,.579,.547,.002),(3.055,.557,.512,.021),
          (3.235,.440,.43,.032),(3.367,.255,.246,.029),(3.408,.055,.054,.025)]
for ring,(z,rx,ry,cy) in zip(rings[14:],headrows,strict=True):
    for j,i in enumerate(ring):
        a=j*pi/8
        verts[i]=Vector((rx*cos(a),cy+ry*sin(a),z))
# Section centers follow the descending shoulder, elbow, and wrist in the
# drawing. Rotate section planes with the limb rather than flattening them.
sections=[(.362,.011,1.924,.163,.158,.05),(.424,.016,1.932,.153,.161,.31),
          (.487,.017,1.875,.148,.153,.59),(.559,.019,1.80,.122,.132,.72),
          (.633,.009,1.739,.128,.134,.76),(.725,-.004,1.628,.112,.115,.88),
          (.785,-.014,1.56,.104,.104,.997)]
for j,(side,loop) in enumerate(armframes):
    x,y,z,rx,ry,slope=sections[j%len(sections)]
    up=Vector((slope,0,(1-slope*slope)**.5))
    tangent=Vector((0,1,0))
    for k,i in enumerate(loop):
        a=k*pi/6
        q=Vector((x,y,z))+(up*.866+tangent*.5)*rx*cos(a)+(tangent*.866-up*.5)*ry*sin(a)
        verts[i]=Vector((q.x*side,q.y,q.z))
for indices,pivot,angle in limbs:
    if angle<0:
        pivot.xyz=(copysign(.559,pivot.x),.019,1.80)
    else:
        pivot.xyz=(copysign(.31,pivot.x),-.041,sample(.647,heights))
mesh=bpy.data.meshes.new("Universal body - deformation cage")
mesh.from_pydata(verts,[],faces)
# Preserve cage indices for the unsaved bend check when unused window vertices are removed.
bm=bmesh.new()
bm.from_mesh(mesh)
bmesh.ops.delete(bm,geom=[v for v in bm.verts if not v.link_edges],context="VERTS")
bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
assert all(e.is_manifold and e.is_contiguous for e in bm.edges)
assert len({tuple(v.co) for v in bm.verts})==len(bm.verts)
seen=set()
stack=[next(iter(bm.verts))]
while stack:
    vtx=stack.pop()
    if vtx not in seen:
        seen.add(vtx)
        stack.extend(e.other_vert(vtx) for e in vtx.link_edges)
assert len(seen)==len(bm.verts)
bm.to_mesh(mesh)
bm.free()
obj=bpy.data.objects.new("DUNGEON - Universal Body",mesh)
bpy.context.collection.objects.link(obj)
for poly in mesh.polygons:
    poly.use_smooth=False
bpy.context.view_layer.objects.active=obj
obj.select_set(True)
bpy.context.view_layer.update()
evaluated=obj.evaluated_get(bpy.context.evaluated_depsgraph_get()).data
def intersections(surface):
    surface.calc_loop_triangles()
    tris=[tuple(tri.vertices) for tri in surface.loop_triangles]
    tree=BVHTree.FromPolygons([v.co for v in surface.vertices],tris,all_triangles=True)
    return [(i,j) for i,j in tree.overlap(tree) if i<j and set(tris[i]).isdisjoint(tris[j])]
for surface in (mesh,evaluated):
    hits=intersections(surface)
    print("Nonadjacent triangle intersections:",len(hits),flush=True)
    if hits:
        print([tuple(round(c,3) for c in surface.vertices[surface.loop_triangles[i].vertices[0]].co) for i,j in hits[::max(1,len(hits)//12)]])
    assert not hits, hits[:12]
print("Cage:",len(verts),"vertices,",sum(len(f)==4 for f in faces),"quads /",len(faces),"faces",flush=True)
original=[v.co.copy() for v in mesh.vertices]
lookup={tuple(p):i for i,p in enumerate(original)}
for indices,pivot,angle in limbs:
    for old in indices:
        i=lookup[tuple(verts[old])]
        pt=original[i]
        reach=.22 if angle>0 else .145
        t=max(0,min(1,(pivot.z+reach-pt.z)/(2*reach)))
        rotation=Matrix.Rotation(angle*pi/180*t*t*(3-2*t),3,"X")
        mesh.vertices[i].co=pivot+rotation@(pt-pivot)
mesh.update()
bpy.context.view_layer.update()
test=obj.evaluated_get(bpy.context.evaluated_depsgraph_get()).data
bent_hits=intersections(test)
if bent_hits:
    print("Bend preview contacts:",[tuple(round(v,3) for v in original[test.loop_triangles[a].vertices[0]]) for a,b in bent_hits[:12]])
assert not bent_hits,"Bend preview intersects"
for v,pt in zip(mesh.vertices,original):
    v.co=pt
mesh.update()
bpy.context.view_layer.update()
print("Passed 55-degree temporary elbow and knee bend intersection check.")
mesh.calc_loop_triangles()
print("Low-poly deliverable:",len(mesh.polygons),"faces,",len(mesh.loop_triangles),"triangles")

scene=bpy.context.scene
scene.unit_settings.system="METRIC"
scene.unit_settings.scale_length=.5
mat=bpy.data.materials.new("Development clay | neutral gray")
mat.diffuse_color=(.55,.55,.55,1)
mat.roughness=.83
obj.data.materials.append(mat)
obj.location.z=-min(v.co.z for v in obj.evaluated_get(bpy.context.evaluated_depsgraph_get()).data.vertices)
scene.render.engine="BLENDER_WORKBENCH"
sh=scene.display.shading
sh.light="STUDIO"
sh.color_type="MATERIAL"
sh.show_shadows=False
sh.show_cavity=True
sh.cavity_type="WORLD"
sh.background_type="WORLD"
scene.world=bpy.data.worlds.new("Slate")
scene.world.color=(.052,.065,.085)
scene.render.engine="CYCLES"
scene.cycles.samples=12
scene.cycles.use_denoising=True
scene.world.use_nodes=True
scene.world.node_tree.nodes.get("Background").inputs[0].default_value=(.20,.23,.27,1)
scene.world.node_tree.nodes.get("Background").inputs[1].default_value=.48
mat.use_nodes=True
shader=mat.node_tree.nodes.get("Principled BSDF")
shader.inputs["Base Color"].default_value=(.48,.48,.48,1)
shader.inputs["Roughness"].default_value=.83
def softbox(name,position,power,size):
    data=bpy.data.lights.new(name,"AREA")
    data.energy=power
    data.shape="DISK"
    data.size=size
    ob=bpy.data.objects.new(name,data)
    scene.collection.objects.link(ob)
    ob.location=position
    ob.rotation_euler=(Vector((0,0,1.7))-ob.location).to_track_quat("-Z","Y").to_euler()
softbox("Key",(-3,-4,6),420,3.3)
softbox("Fill",(4,-2,3.7),165,3.8)
softbox("Rim",(1.3,3,5.2),325,3.0)
scene.render.resolution_x=640
scene.render.resolution_y=800
scene.render.resolution_percentage=100
target=Vector((0,0,1.69))
views=[("Front",(0,-1,0)),("Side",(1,0,0)),("Back",(0,1,0)),("Three-quarter",(.65,-1,.17))]
cam_data=bpy.data.cameras.new("Approval lens")
cam_data.type="ORTHO"
cam_data.ortho_scale=4.18
cam=bpy.data.objects.new("Approval camera",cam_data)
scene.collection.objects.link(cam)
scene.camera=cam
def view(direction):
    cam.location=target+8*Vector(direction).normalized()
    cam.rotation_euler=(target-cam.location).to_track_quat("-Z","Y").to_euler()
view(views[-1][1])
for area in bpy.context.screen.areas:
    if area.type=="VIEW_3D":
        space=area.spaces.active
        space.region_3d.view_rotation=cam.rotation_euler.to_quaternion()
        space.region_3d.view_location=target
        space.region_3d.view_distance=6
        space.region_3d.view_perspective="ORTHO"
        space.overlay.show_overlays=False
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(out/"Dungeon_Universal_Body.blend"))
for name,direction in views:
    view(direction)
    scene.render.filepath=str(out/(name+".png"))
    bpy.ops.render.render(write_still=True)
target=Vector((.72,-.04,1.33))
cam_data.ortho_scale=.94
view((1,-.48,.09))
scene.render.filepath=str(out/"Hand.png")
bpy.ops.render.render(write_still=True)
view((-.67,-1,-.09))
scene.render.filepath=str(out/"Palm.png")
bpy.ops.render.render(write_still=True)
