# Hollowdeep dressing and machinery props (Phase X milestones 3, 5, 7, 8, 9).
# Run from the project root:  blender -b -P Art/PhaseX/Hollowdeep/props.py -- Props
# Writes HollowProps.blend, HollowProps.fbx and Props.png beside this file. Nothing is written into Assets.
# Every prop's pivot is at its floor centre. Blender X -> Unity X, Blender Y -> Unity Z, Blender Z -> Unity Y.
import os,random
here=os.path.dirname(os.path.abspath(__file__))
exec(compile(open(os.path.join(here,'../../PhaseIII/forge.py')).read(),'forge','exec'))
random.seed(5120)
R=random.uniform
rock=mat('Shale','4a4640')
seam=mat('Gritstone','6b6257')
pale=mat('Rubble','8a8072')
dark=mat('Soot','26231f')
timber=mat('Pitprop','6e4a2a')
old=mat('Greywood','584c3e')
iron=mat('Wrought','3b3d42')
ore=mat('Copper','b5673a')
lamp=mat('LampGlow','ffb04a')
molten=mat('Molten','ff5a12')
crystal=mat('Crystal','52c8ff')
ancient=mat('Ancient','c9c4b4')
rune=mat('Rune','6ff0e0')
vein=mat('Vein','d08a4a')
rope=mat('Hemp','a08a5a')
models=[]
def box(x,y,z,w,d,h,m,tilt=0,rot=0):
    q=Q((0,0,1),rot)@Q((0,1,0),tilt)
    verts=[V((x,y,z))+q@V((a*w*.5,b*d*.5,c*h*.5)) for c in (-1,1) for a,b in [(-1,-1),(1,-1),(1,1),(-1,1)]]
    return geo('Cut',verts,[(3,2,1,0),(4,5,6,7)]+[(i,(i+1)%4,4+(i+1)%4,i+4) for i in range(4)],m)
def lathe(x,y,path,m,n=10):
    tube([(x,y,z,r) for z,r in path],m,'',n)
def done(label,bevel=.012):
    o=join();parts.clear();o.name=label;o.data.name=label
    if bevel:
        mod=o.modifiers.new('Hewn','BEVEL');mod.width=bevel;mod.segments=1;mod.use_clamp_overlap=False
    b.ops.object.mode_set(mode='EDIT');b.ops.mesh.select_all(action='SELECT')
    b.ops.mesh.normals_make_consistent(inside=False)
    b.ops.uv.cube_project(cube_size=2)
    b.ops.object.mode_set(mode='OBJECT')
    o.location=(len(models)%6*8,len(models)//6*9,0);models.append(o)

# Rail: 4 m of cart track along Y, gauge 1.1 m, rail top at 0.2 m.
for i in range(8):box(0,(i-3.5)*.5,.06,1.7,.22,.12,random.choice([timber,old]))
for s in (-1,1):
    box(s*.55,0,.15,.08,4,.1,iron);box(s*.55,0,.19,.14,4,.03,iron)
done('Rail',0)
# Cart: an iron-banded ore tub on four wheels, 1.6 long (Y) x 1.15 wide, rim at 1.15 m.
box(0,0,.42,1.0,1.5,.1,old)
for s in (-1,1):
    box(s*.56,0,.78,.08,1.6,.72,timber,s*-.12)
    box(0,s*.78,.78,1.15,.08,.72,timber)
    for z in (.5,1.08):box(s*.6,0,z,.04,1.62,.06,iron);box(0,s*.8,z,1.2,.04,.06,iron)
    for t in (-1,1):tube([(s*.6,t*.5,.24,.22),(s*.66,t*.5,.24,.22)],iron,'',12)
for t in (-1,1):box(0,t*.5,.24,1.3,.08,.08,iron)
box(0,.9,.62,.3,.12,.12,iron)
done('Cart',.008)
# Crate and barrel.
box(0,0,.5,1,1,1,timber)
for s in (-1,1):box(0,s*.51,.5,1.02,.04,.14,old);box(s*.51,0,.5,.04,1.02,.14,old)
done('Crate',.01)
lathe(0,0,[(0,.36),(.15,.41),(.5,.45),(.85,.41),(1.0,.36),(1.0,.001)],old,14)
for z in (.12,.5,.88):lathe(0,0,[(z-.03,.43+(.02 if z==.5 else 0)),(z+.03,.43+(.02 if z==.5 else 0))],iron,14)
done('Barrel',0)
# Ladder: 0.9 m wide, 4 m tall, rungs every 0.3 m. Stands against a wall at its back (Y +0.1).
for s in (-1,1):box(s*.42,0,2,.09,.09,4,timber)
for k in range(13):box(0,0,.3+k*.3,.84,.06,.06,old)
for s in (-1,1):box(s*.42,.08,3.9,.12,.12,.12,iron)
done('Ladder',.004)
# Lift cage: 3 x 3 m deck, 0.2 thick, posts 2.6 m, side rails on X, open on Y.
for i in range(6):box(0,(i-2.5)*.5,.1,3,.48,.2,random.choice([timber,old]))
for s in (-1,1):box(s*1.45,0,.12,.1,3,.24,iron)
for sx in (-1,1):
    for sy in (-1,1):box(sx*1.42,sy*1.42,1.4,.14,.14,2.6,iron)
    box(sx*1.42,0,1.05,.07,2.9,.07,iron);box(sx*1.42,0,.6,.07,2.9,.07,iron)
for sy in (-1,1):box(0,sy*1.42,2.66,2.98,.12,.12,iron)
for sx in (-1,1):box(sx*1.42,0,2.66,.12,2.98,.12,iron)
box(0,0,2.75,.2,.2,.3,iron)
done('LiftCage',.006)
# Headframe: the winding tower over a shaft, 4.4 x 4.4 x 9 m, with its sheave wheel.
for sx in (-1,1):
    for sy in (-1,1):box(sx*2,sy*2,4.5,.32,.32,9,timber,sx*.04,0)
    box(sx*2,0,8.8,.32,4.3,.3,old);box(0,sx*2,8.8,4.3,.32,.3,old)
    box(sx*2,0,4.5,.22,4.2,.22,old)
tube([(0,-.12,9.6,1.15),(0,.12,9.6,1.15)],iron,'',18)
tube([(0,-.2,9.6,.18),(0,.2,9.6,.18)],ore,'',10)
done('Headframe',.01)
# Crystal cluster: tilted hexagonal prisms, about 1.6 m across and 2.2 m tall.
for i in range(9):
    a=R(0,2*pi);d=R(0,.45);h=R(.7,2.2);r=R(.1,.24)
    x,y=d*cos(a),d*sin(a);lean=R(.1,.5)
    tx,ty=x+lean*cos(a)*h*.5,y+lean*sin(a)*h*.5
    tube([(x,y,-.1,r),(x+(tx-x)*.8,y+(ty-y)*.8,h*.8,r),(tx,ty,h,.01)],crystal,'',6)
for i in range(5):
    a=R(0,2*pi);lathe(.55*cos(a),.55*sin(a),[(-.1,R(.25,.4)),(R(.15,.35),.04)],rock,5)
done('Crystal',0)
# Lode: an ore-bearing boulder, 1.6 x 1.3 x 1.2, its veins in their own material so each mineral can tint them.
ball((0,0,.55),(.82,.66,.62),rock,'',0,9)
for i in range(11):
    a=R(0,2*pi);z=R(.25,.95)
    rr=.8*(1-((z-.55)/.7)**2)**.5
    box(rr*cos(a)*1.0,rr*sin(a)*.82,z,R(.16,.34),R(.16,.3),R(.08,.16),vein,R(-.5,.5),a)
done('Lode',0)
# Furnace: stone hearth with a glowing mouth and a chimney, 2.8 x 2.6 x 6 m.
box(0,0,1.25,2.8,2.6,2.5,seam)
box(0,0,2.7,2.4,2.2,.4,dark)
box(0,0,4.4,1.2,1.2,3.2,rock)
box(0,-1.31,1.05,1.3,.06,1.1,molten)
for s in (-1,1):box(s*.85,-1.33,1.2,.2,.1,1.6,iron)
box(0,-1.33,1.92,1.9,.1,.2,iron)
done('Furnace',.01)
# Anvil on a block.
box(0,0,.35,.6,.6,.7,old)
box(0,0,.78,.38,.24,.16,iron);box(0,0,.92,.8,.3,.14,iron);box(.48,0,.94,.2,.18,.1,iron)
done('Anvil',.006)
# Gear: a 3 m cog standing in the XZ plane, axle along Y, hub 1.5 m up from its lowest point.
for k in range(16):
    a=k*2*pi/16
    box(1.38*cos(a),0,1.5+1.38*sin(a),.36,.28,.3,iron,-a)
tube([(0,-.14,1.5,1.25),(0,.14,1.5,1.25)],iron,'',24)
tube([(0,-.16,1.5,.32),(0,.16,1.5,.32)],ore,'',12)
tube([(0,-.4,1.5,.1),(0,.4,1.5,.1)],iron,'',8)
done('Gear',.006)
# Lever: a pull lever on an iron post, handle up (0.0) at rest.
box(0,0,.5,.3,.3,1.0,iron)
box(0,0,1.05,.4,.18,.1,ore)
done('LeverBase',.004)
box(0,0,.45,.07,.07,.9,iron);lathe(0,0,[(.88,.07),(1.0,.08),(1.04,.001)],ore,8)
done('LeverArm',.003)
# Scaffold: a timber deck 4 x 4 at 3 m on four posts with braces.
for i in range(8):box(0,(i-3.5)*.5,2.9,4,.48,.2,random.choice([timber,old]))
for sx in (-1,1):
    for sy in (-1,1):box(sx*1.8,sy*1.8,1.4,.22,.22,2.8,timber)
    box(sx*1.8,0,1.5,.12,3.8,.12,old,0,0)
    box(sx*1.8,0,1.4,.1,.1,3.4,old,.72*sx,pi/2)
done('Scaffold',.008)
# Plank bridge: 4 m deck (Y) x 2.6 m, rope rails at 1.1 m.
for i in range(10):box(R(-.03,.03),(i-4.5)*.4,-.06,2.6,.37,.12,random.choice([timber,old]),0,R(-.02,.02))
for s in (-1,1):
    box(s*1.2,0,-.16,.12,4,.1,old)
    for t in (-1,1):box(s*1.25,t*1.9,.55,.1,.1,1.2,timber)
    box(s*1.25,0,1.1,.04,4,.04,rope);box(s*1.25,0,.6,.03,4,.03,rope)
done('Plank',.004)
# Molten channel: a 4 m stone trough with glowing metal, 1.8 wide, rim 0.4 m.
box(0,0,.1,1.8,4,.2,seam)
for s in (-1,1):box(s*.75,0,.3,.3,4,.4,rock)
box(0,0,.3,1.2,4,.06,molten)
done('Channel',.01)
# Monolith: a carved pillar of the older structure, 1.6 x 1.6 x 7 m, with rune bands.
box(0,0,3.5,1.6,1.6,7,ancient)
for z in (1.2,3.4,5.6):
    for s in (-1,1):box(s*.81,0,z,.04,1.0,.12,rune);box(0,s*.81,z,1.0,.04,.12,rune)
box(0,0,7.1,1.9,1.9,.2,ancient)
done('Monolith',.02)
# Pick: a miner's pick, handle along Z (0.95 m), head at the top.
lathe(0,0,[(0,.025),(.95,.03)],timber,8)
box(0,0,.9,.62,.06,.07,iron,0,0);box(.33,0,.88,.12,.04,.04,iron,.4);box(-.33,0,.88,.12,.04,.04,iron,-.4)
done('Pick',.003)
# Ore heap: a loose pile of broken ore, 2 m across.
for i in range(26):
    a=R(0,2*pi);d=R(0,.9);s=R(.12,.3)*(1.2-d*.6)
    box(d*cos(a),d*sin(a),s*.5+(.9-d)*.35,s,s*R(.7,1.2),s*R(.6,1),random.choice([rock,seam,vein,vein]),R(-.6,.6),R(0,3))
done('Heap',0)
# Pipe: a 4 m iron pipe along Y with flanges, centre 0.3 m up.
tube([(0,-2,.3,.22),(0,2,.3,.22)],iron,'',12)
for t in (-1.95,0,1.95):tube([(0,t-.05,.3,.3),(0,t+.05,.3,.3)],ore,'',12)
done('Pipe',.004)
# Strut: a ceiling support set, two posts and a cap beam, 4.4 wide x 4.8 tall (an old timbered tunnel set).
for s in (-1,1):box(s*2.05,0,2.3,.3,.3,4.6,timber,s*.05)
box(0,0,4.7,4.6,.32,.32,old)
done('Strut',.01)
# World pickups for the mineral library (section 26). Each mineral tints the Vein or Crystal material.
# Nugget: a fist-sized lump of host rock with the mineral showing, about 0.34 m.
ball((0,0,.15),(.17,.14,.15),rock,'',0,7)
for i in range(9):
    a=i*2*pi/9+R(-.2,.2);z=R(.08,.24)
    box(.17*cos(a),.14*sin(a),z,R(.09,.14),R(.08,.12),R(.05,.09),vein,R(-.6,.6),a)
box(0,0,.29,.12,.1,.05,vein,.2,.4)
done('Nugget',0)
# Gem: a hand-sized crystal growth on a little rock, about 0.4 m tall.
lathe(0,0,[(0,.12),(.08,.1)],rock,6)
for i in range(4):
    a=R(0,2*pi);lean=R(.05,.25);h=R(.2,.4);r=R(.035,.06)
    tube([(0,0,.04,r),(lean*cos(a)*h,lean*sin(a)*h,h*.8,r),(lean*cos(a)*h*1.2,lean*sin(a)*h*1.2,h,.004)],crystal,'',6)
done('Gem',0)
# Fragment: a broken plate of the old alloy, rune-lined.
box(0,0,.04,.42,.3,.08,ancient,.1,.3)
box(.02,0,.09,.3,.03,.02,rune,.1,.3)
box(-.12,.08,.07,.14,.12,.06,ancient,-.2,.9)
done('Fragment',.004)
b.ops.object.select_all(action='SELECT')
b.ops.wm.save_as_mainfile(filepath=here+'/HollowProps.blend')
b.ops.export_scene.fbx(filepath=here+'/HollowProps.fbx',object_types={'MESH'},bake_space_transform=True,add_leaf_bones=False,bake_anim=False,apply_scale_options='FBX_SCALE_ALL')
print('X props',len(models),[(o.name,[round(v,2) for v in o.dimensions],len(o.data.polygons)) for o in models])
cam=b.data.cameras.new('Review');cam.type='ORTHO';cam.ortho_scale=56
obj=b.data.objects.new('Review',cam);sc.collection.objects.link(obj);sc.camera=obj
obj.location=(20,-55,48);obj.rotation_euler=(V((20,13,1))-obj.location).to_track_quat('-Z','Y').to_euler()
sc.render.resolution_x=1400;sc.render.resolution_y=900;sc.render.filepath=here+'/Props.png'
b.ops.render.render(write_still=True)
