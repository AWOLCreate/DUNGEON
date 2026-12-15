# Phase VIII+ items 113/136: stylised effects kit, authored in Blender. Run:
#   blender -b --factory-startup -P vfx.py -- <output folder>
# Writes, beside Vfx.blend:
#   VfxKit.fbx    effect meshes with authored UVs: Disc, Shell, Tube, Funnel, Crescent, Crown, Helix
#   VfxMasks.png  seamless masks baked from the shader editor: R cloud noise, G cells (voronoi), B fine noise
#   Review_*.png  three moments of three sample effects, rendered with the same node technique
# Technique (after GoodGood's "Blender Effects with Geo Nodes & Shader Editor", and beyond it):
#   noise or voronoi -> greater-than for a hard mask; noise mixed into the mapping to roughen edges; the mapping
#   slides instead of animating W; mapping rotated about the centre, more toward the middle, for swirls;
#   emission with the mask as alpha and a contrasting colour on back faces; simple layers stacked.
#   Added here: seamless masks (4D noise wrapped on a torus) so tubes and funnels close, twist baked into
#   the funnel's and helix's UVs, a crescent whose width tapers in the mesh, and a crown of leaning shards.
import bpy as b, bmesh, math, os, sys
from mathutils import Vector as V
from math import sin,cos,pi
out=os.path.abspath(sys.argv[sys.argv.index('--')+1]) if '--' in sys.argv else os.path.join(os.path.dirname(os.path.abspath(__file__)),'Vfx')
os.makedirs(out,exist_ok=True)
b.ops.wm.read_factory_settings(use_empty=True)
sc=b.context.scene

def build(name,verts,uvs,faces):
    me=b.data.meshes.new(name)
    me.from_pydata([tuple(v) for v in verts],[],faces)
    me.update()
    layer=me.uv_layers.new(name='UVMap')
    for poly in me.polygons:
        for li in poly.loop_indices:
            layer.data[li].uv=uvs[me.loops[li].vertex_index]
        poly.use_smooth=True
    ob=b.data.objects.new(name,me)
    sc.collection.objects.link(ob)
    return ob
def grid(name,cols,rows,point,closed=False):
    # point(s,t) -> (position, uv) on a (cols+1) x (rows+1) lattice.
    verts=[];uvs=[];faces=[]
    for j in range(rows+1):
        for i in range(cols+1):
            p,uv=point(i/cols,j/rows)
            verts.append(p);uvs.append(uv)
    for j in range(rows):
        for i in range(cols):
            a=j*(cols+1)+i
            faces.append((a,a+1,a+cols+2,a+cols+1))
    return build(name,verts,uvs,faces)

# Disc: flat, radius 1, UV centred so a rotation of the mapping turns about the middle.
disc=grid('Disc',40,10,lambda s,t:((cos(s*2*pi)*(.002+t*.998),sin(s*2*pi)*(.002+t*.998),0),(.5+.5*cos(s*2*pi)*t,.5+.5*sin(s*2*pi)*t)))
# Shell: sphere, radius 1, UV looking down the axis (the "generated coordinates" trick for round objects).
def shell(s,t):
    lat=(t-.5)*pi;p=V((cos(s*2*pi)*cos(lat),sin(s*2*pi)*cos(lat),sin(lat)))
    return p,(.5+.5*p.x,.5+.5*p.y)
grid('Shell',32,16,shell)
# Tube: open wall, radius 1, one unit tall, U once around.
grid('Tube',40,6,lambda s,t:((cos(s*2*pi),sin(s*2*pi),t),(s,t)))
# Funnel: a whirl that opens upward; the twist is in the UVs, so a plain slide of the mapping reads as rotation.
def funnel(s,t):
    r=.12+.88*t**1.6
    a=s*2*pi+t*1.1
    return (cos(a)*r,sin(a)*r,t),(s+t*.75,t)
grid('Funnel',40,12,funnel)
# Crescent: a slash arc in the ground plane, 150 degrees, widest in the middle and pointed at both ends.
def crescent(s,t):
    a=(s-.5)*math.radians(150)
    width=.34*sin(s*pi)**.8
    r=1-width*(1-t)
    return (sin(a)*r,cos(a)*r,.0),(s,t)
grid('Crescent',36,4,crescent)
# Crown: nine shards leaning outward from a ring, for frost and stone.
verts=[];uvs=[];faces=[]
for k in range(9):
    a=k*2*pi/9+.13*((k*7)%3-1)
    lean=.55+.12*((k*5)%4)
    height=.7+.3*((k*3)%4)/3
    foot=V((cos(a)*.5,sin(a)*.5,0));tip=V((cos(a)*(.5+lean*.5),sin(a)*(.5+lean*.5),height))
    side=V((-sin(a),cos(a),0))*.11;out_=V((cos(a),sin(a),0))*.09
    base=len(verts)
    for q,(d,u) in enumerate([(side,0),(out_,.25),(-side,.5),(-out_,.75)]):
        verts.append(foot+d);uvs.append((k/9+u/9,0))
    verts.append(tip);uvs.append((k/9+.5/9,1))
    for q in range(4):faces.append((base+q,base+(q+1)%4,base+4))
build('Crown',verts,uvs,faces)
# Helix: a ribbon that winds twice around the axis as it rises.
def helix(s,t):
    a=s*4*pi
    z=s*.86+t*.14
    r=1-.25*s
    return (cos(a)*r,sin(a)*r,z),(s*2,t)
grid('Helix',64,2,helix)
kit=[o for o in sc.collection.objects]

# ---- Seamless masks, baked from the shader editor.
size=512
img=b.data.images.new('VfxMasks',size,size,alpha=False)
img.colorspace_settings.name='Non-Color'
plane=build('BakePlane',[(0,0,0),(1,0,0),(1,1,0),(0,1,0)],[(0,0),(1,0),(1,1),(0,1)],[(0,1,2,3)])
mat=b.data.materials.new('MaskBake');mat.use_nodes=True
nt=mat.node_tree;nt.nodes.clear()
N=nt.nodes.new;L=nt.links.new
uv=N('ShaderNodeTexCoord');sep=N('ShaderNodeSeparateXYZ');L(uv.outputs['UV'],sep.inputs[0])
def wave(src,op):
    m=N('ShaderNodeMath');m.operation='MULTIPLY';m.inputs[1].default_value=2*pi;L(src,m.inputs[0])
    f=N('ShaderNodeMath');f.operation=op;L(m.outputs[0],f.inputs[0]);return f.outputs[0]
cu,su,cv,sv=wave(sep.outputs[0],'COSINE'),wave(sep.outputs[0],'SINE'),wave(sep.outputs[1],'COSINE'),wave(sep.outputs[1],'SINE')
def torus(tiles,shift):
    # A point on a torus in 4D: walking once across the image returns to the start, so the mask tiles.
    k=tiles/(2*pi)
    def scaled(x,add=0.0):
        m=N('ShaderNodeMath');m.operation='MULTIPLY_ADD';m.inputs[1].default_value=k;m.inputs[2].default_value=add;L(x,m.inputs[0]);return m.outputs[0]
    comb=N('ShaderNodeCombineXYZ');L(scaled(cu,shift),comb.inputs[0]);L(scaled(su,shift*.7),comb.inputs[1]);L(scaled(cv,-shift*.4),comb.inputs[2])
    return comb.outputs[0],scaled(sv,shift*1.3)
cloud=N('ShaderNodeTexNoise');cloud.noise_dimensions='4D';cloud.inputs['Scale'].default_value=1;cloud.inputs['Detail'].default_value=3;cloud.inputs['Roughness'].default_value=.55
vec,w=torus(4,3.1);L(vec,cloud.inputs['Vector']);L(w,cloud.inputs['W'])
cells=N('ShaderNodeTexVoronoi');cells.voronoi_dimensions='4D';cells.feature='F1';cells.inputs['Scale'].default_value=1
vec,w=torus(5,11.7);L(vec,cells.inputs['Vector']);L(w,cells.inputs['W'])
inv=N('ShaderNodeMath');inv.operation='SUBTRACT';inv.use_clamp=True;inv.inputs[0].default_value=1;L(cells.outputs['Distance'],inv.inputs[1])
fine=N('ShaderNodeTexNoise');fine.noise_dimensions='4D';fine.inputs['Scale'].default_value=1;fine.inputs['Detail'].default_value=1.5
vec,w=torus(11,23.9);L(vec,fine.inputs['Vector']);L(w,fine.inputs['W'])
rgb=N('ShaderNodeCombineColor');L(cloud.outputs[0],rgb.inputs[0]);L(inv.outputs[0],rgb.inputs[1]);L(fine.outputs[0],rgb.inputs[2])
emit=N('ShaderNodeEmission');L(rgb.outputs[0],emit.inputs['Color'])
outp=N('ShaderNodeOutputMaterial');L(emit.outputs[0],outp.inputs['Surface'])
target=N('ShaderNodeTexImage');target.image=img;nt.nodes.active=target
plane.data.materials.append(mat)
sc.render.engine='CYCLES';sc.cycles.samples=4;sc.cycles.device='CPU'
b.ops.object.select_all(action='DESELECT');plane.select_set(True);b.context.view_layer.objects.active=plane
b.ops.object.bake(type='EMIT')
img.filepath_raw=os.path.join(out,'VfxMasks.png');img.file_format='PNG';img.save()
px=list(img.pixels)
def stat(c):
    vals=px[c::4];return min(vals),sum(vals)/len(vals),max(vals)
seam=max(abs(px[(y*size)*4+c]-px[(y*size+size-1)*4+c]) for y in range(0,size,7) for c in range(3))
print('VFX masks R %.2f/%.2f/%.2f G %.2f/%.2f/%.2f B %.2f/%.2f/%.2f seam step %.3f'%(stat(0)+stat(1)+stat(2)+(seam,)))
b.data.objects.remove(plane)

# ---- Export the kit.
b.ops.object.select_all(action='DESELECT')
for o in kit:o.select_set(True)
b.context.view_layer.objects.active=kit[0]
b.ops.export_scene.fbx(filepath=os.path.join(out,'VfxKit.fbx'),use_selection=True,object_types={'MESH'},bake_space_transform=True,add_leaf_bones=False,bake_anim=False,apply_scale_options='FBX_SCALE_ALL')
print('VFX kit '+', '.join('%s %dv'%(o.name,len(o.data.vertices)) for o in kit))

# ---- The effect surface as a node material, and three sample effects, kept in the .blend and rendered for review.
def surface(name,tint,back,channel,scale,slide,swirl,cut,soft=.02,radial=False,vertical=False,frames=(1,24)):
    m=b.data.materials.new(name);m.use_nodes=True
    try:m.surface_render_method='BLENDED'
    except Exception:m.blend_method='BLEND'
    m.use_backface_culling=False
    t=m.node_tree;t.nodes.clear();N=t.nodes.new;L=t.links.new
    co=N('ShaderNodeTexCoord')
    centre=N('ShaderNodeVectorMath');centre.operation='SUBTRACT';centre.inputs[1].default_value=(.5,.5,0);L(co.outputs['UV'],centre.inputs[0])
    dist=N('ShaderNodeVectorMath');dist.operation='LENGTH';L(centre.outputs[0],dist.inputs[0])
    grad=N('ShaderNodeMath');grad.operation='MULTIPLY_ADD';grad.use_clamp=True;grad.inputs[1].default_value=-2;grad.inputs[2].default_value=1;L(dist.outputs['Value'],grad.inputs[0])
    ang=N('ShaderNodeMath');ang.operation='MULTIPLY';ang.inputs[1].default_value=swirl;L(grad.outputs[0],ang.inputs[0])
    rot=N('ShaderNodeVectorRotate');rot.rotation_type='Z_AXIS';L(centre.outputs[0],rot.inputs['Vector']);L(ang.outputs[0],rot.inputs['Angle'])
    mapping=N('ShaderNodeMapping');mapping.inputs['Scale'].default_value=(scale,scale,1);L(rot.outputs[0],mapping.inputs['Vector'])
    # The mapping slides; W is never animated.
    for f,k in ((frames[0],0),(frames[1],1)):
        mapping.inputs['Location'].default_value=(slide[0]*k,slide[1]*k,0)
        mapping.inputs['Location'].keyframe_insert('default_value',frame=f)
    rough=N('ShaderNodeTexImage');rough.image=img;L(mapping.outputs[0],rough.inputs[0])
    rsep=N('ShaderNodeSeparateColor');L(rough.outputs[0],rsep.inputs[0])
    mix=N('ShaderNodeVectorMath');mix.operation='MULTIPLY_ADD';mix.inputs[1].default_value=(.12,.12,0);L(rsep.outputs[2],mix.inputs[0]);L(mapping.outputs[0],mix.inputs[2])
    tex=N('ShaderNodeTexImage');tex.image=img;L(mix.outputs[0],tex.inputs[0])
    sep=N('ShaderNodeSeparateColor');L(tex.outputs[0],sep.inputs[0])
    value=sep.outputs[channel]
    if radial:
        shaped=N('ShaderNodeMath');shaped.operation='MULTIPLY';L(value,shaped.inputs[0]);L(grad.outputs[0],shaped.inputs[1]);value=shaped.outputs[0]
    if vertical:
        uvs=N('ShaderNodeSeparateXYZ');L(co.outputs['UV'],uvs.inputs[0])
        top=N('ShaderNodeMath');top.operation='SUBTRACT';top.inputs[0].default_value=1;L(uvs.outputs[1],top.inputs[1])
        shaped=N('ShaderNodeMath');shaped.operation='MULTIPLY';L(value,shaped.inputs[0]);L(top.outputs[0],shaped.inputs[1]);value=shaped.outputs[0]
    gate=N('ShaderNodeMath');gate.operation='GREATER_THAN';L(value,gate.inputs[0])
    # The threshold climbs with age on an eased curve: the shape burns in fast and dissolves slowly.
    for f,c in ((frames[0],cut[0]),(frames[1],cut[1])):
        gate.inputs[1].default_value=c
        gate.inputs[1].keyframe_insert('default_value',frame=f)
    geo=N('ShaderNodeNewGeometry')
    col=N('ShaderNodeMix');col.data_type='RGBA';col.inputs['A'].default_value=tint+(1,);col.inputs['B'].default_value=back+(1,);L(geo.outputs['Backfacing'],col.inputs['Factor'])
    em=N('ShaderNodeEmission');em.inputs['Strength'].default_value=3;L(col.outputs['Result'],em.inputs['Color'])
    clear=N('ShaderNodeBsdfTransparent')
    shader=N('ShaderNodeMixShader');L(gate.outputs[0],shader.inputs[0]);L(clear.outputs[0],shader.inputs[1]);L(em.outputs[0],shader.inputs[2])
    o=N('ShaderNodeOutputMaterial');L(shader.outputs[0],o.inputs['Surface'])
    if m.node_tree.animation_data and m.node_tree.animation_data.action:
        try:
            for fc in m.node_tree.animation_data.action.fcurves:
                for kp in fc.keyframe_points:kp.interpolation='BEZIER';kp.easing='EASE_OUT'
        except Exception:pass
    return m
def place(src,name,at,scale,material,grow=None):
    o=src.copy();o.data=src.data.copy();o.name=name;sc.collection.objects.link(o)
    o.location=at;o.scale=scale;o.data.materials.append(material)
    if grow:
        o.keyframe_insert('scale',frame=1);o.scale=grow;o.keyframe_insert('scale',frame=24)
    return o
try:
    by={o.name:o for o in kit}
    fire=(1,.42,.08);ice=(.35,.8,1);holy=(1,.86,.4)
    # Burst (fire): shell that swells and burns away, ring across the ground.
    place(by['Shell'],'Burst.Shell',(-3,0,.9),(.3,.3,.3),surface('Burst.Shell',fire,(.25,.05,.4),1,2.2,(0,.6),2.4,(.15,.95)),(1,1,1))
    place(by['Disc'],'Burst.Ring',(-3,0,.02),(.4,.4,.4),surface('Burst.Ring',fire,(.25,.05,.4),0,3,(.2,.2),1.2,(.1,.5),radial=True),(1.6,1.6,1.6))
    # Zone (frost): swirl on the floor, crown of shards, low wall of wisps.
    place(by['Disc'],'Zone.Floor',(0,0,.02),(1.4,1.4,1.4),surface('Zone.Floor',ice,(.5,.2,.7),1,2.6,(.15,0),5,(.75,.2),radial=True))
    place(by['Crown'],'Zone.Crown',(0,0,0),(.9,.9,.2),surface('Zone.Crown',ice,(.5,.2,.7),0,2,(0,-.4),0,(.8,.05)),(1.1,1.1,1.1))
    place(by['Tube'],'Zone.Wall',(0,0,0),(1.4,1.4,.9),surface('Zone.Wall',ice,(.5,.2,.7),0,2,(.3,-1.2),0,(.75,.3),vertical=True))
    # Pillar (holy): helix ribbon and funnel rising.
    place(by['Helix'],'Pillar.Helix',(3,0,0),(.6,.6,.6),surface('Pillar.Helix',holy,(.3,.25,.8),2,3,(-1.5,0),0,(.7,.1)),(.6,.6,2.2))
    place(by['Funnel'],'Pillar.Funnel',(3,0,0),(.5,.5,.5),surface('Pillar.Funnel',holy,(.3,.25,.8),1,2,(.8,-1.4),0,(.2,.85),vertical=True),(.7,.7,2))
    for o in kit:o.location=(o.location.x,6,0)
    world=b.data.worlds.new('Dark');world.use_nodes=True;world.node_tree.nodes['Background'].inputs[0].default_value=(.012,.012,.02,1);sc.world=world
    cam=b.data.cameras.new('Review');camo=b.data.objects.new('Review',cam);sc.collection.objects.link(camo);sc.camera=camo
    camo.location=(0,-9.5,3.4);camo.rotation_euler=(V((0,0,.9))-camo.location).to_track_quat('-Z','Y').to_euler()
    sc.frame_start=1;sc.frame_end=24
    b.ops.wm.save_as_mainfile(filepath=os.path.join(out,'Vfx.blend'))
    try:sc.render.engine='BLENDER_EEVEE_NEXT'
    except Exception:sc.render.engine='BLENDER_EEVEE'
    sc.render.resolution_x=1280;sc.render.resolution_y=460
    for f in (4,11,20):
        sc.frame_set(f);sc.render.filepath=os.path.join(out,'Review_%02d.png'%f);b.ops.render.render(write_still=True)
    print('VFX review rendered')
except Exception as e:
    import traceback;traceback.print_exc();print('VFX review failed: %s'%e)
    b.ops.wm.save_as_mainfile(filepath=os.path.join(out,'Vfx.blend'))
