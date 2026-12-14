import os,random
here=os.path.dirname(os.path.abspath(__file__))
exec(compile(open(os.path.join(here,'../PhaseIII/forge.py')).read(),'forge','exec'))
random.seed(772)
R=random.uniform
out=os.path.abspath('.MotionTest/Assets/Resources/Kista')
os.makedirs(out,exist_ok=True)
slate=mat('Slate','54566a')
stone=mat('Lime','958f86')
pale=mat('Chisel','bfb6a1')
dark=mat('Basalt','313244')
grass=mat('Fern','94ae50')
green=mat('Ivy','547536')
blue=mat('Azure','2c9dea')
wax=mat('GoldLight','ffd870')
models=[]
def box(x,y,z,w,d,h,m,tilt=0,rot=0):
    q=Q((0,0,1),rot)@Q((0,1,0),tilt)
    verts=[V((x,y,z))+q@V((a*w*.5,b*d*.5,c*h*.5)) for c in (-1,1) for a,b in [(-1,-1),(1,-1),(1,1),(-1,1)]]
    return geo('Cut',verts,[(3,2,1,0),(4,5,6,7)]+[(i,(i+1)%4,4+(i+1)%4,i+4) for i in range(4)],m)
def lathe(x,y,path,m,n=10):
    tube([(x,y,z,r) for z,r in path],m,'',n)
def done(label,bevel=.023):
    o=join();parts.clear();o.name=label;o.data.name=label
    if bevel:
        mod=o.modifiers.new('Hewn','BEVEL');mod.width=bevel;mod.segments=1;mod.use_clamp_overlap=False
    b.ops.object.mode_set(mode='EDIT');b.ops.mesh.select_all(action='SELECT')
    b.ops.mesh.normals_make_consistent(inside=False)
    b.ops.uv.cube_project(cube_size=2)
    b.ops.object.mode_set(mode='OBJECT')
    o.location=(len(models)%6*7,len(models)//6*8,0);models.append(o)
for label,m in [('Court',stone),('Vault',slate),('Moss',teal)]:
    box(0,0,2.5,4,.44,5,dark)
    for j in range(8):
        points=[-2]+[i-2+.5*(j%2) for i in range(1-j%2,4)]+[2]
        for a,c in zip(points,points[1:]):
            box((a+c)/2,0,j*.625+.3125,c-a-.014,R(.49,.65),.61,random.choice([m,m,m,slate]))
    for z in [.14,4.81]:box(0,0,z,4,.84,.28,pale if m==stone else stone)
    done(label)
for label,m in [('Flags',stone),('Crypt',slate)]:
    for j in range(4):
        for i in range(4):box(i-1.5,j-1.5,-.125,1,1,.25,random.choice([stone,m,m,m,slate]))
    done(label,.012)
for label,m in [('Rib',pale),('Crown',gold)]:
    for s in [-1,1]:
        box(s*2.37,0,1.46,.72,.84,2.92,stone)
        for z in [.18,2.83]:box(s*2.37,0,z,.93,1,.32,m)
        for i in range(9):
            a=i*pi/22;b1=(i+1)*pi/22
            vs=[(s*(2.82-r*cos(t)),y,2.94+r*sin(t)) for y in (-.42,.42) for t,r in [(a,2.83),(a,3.46),(b1,3.46),(b1,2.83)]]
            # Mirror each half around its own spring.
            vs=[(s*2.0-x,y,z) for x,y,z in vs]
            geo('Rib',vs,[(0,1,2,3),(7,6,5,4)]+[(k,k+4,4+(k+1)%4,(k+1)%4) for k in range(4)],m if i%3==2 else stone)
    box(0,0,5.88,.57,1,.57,m,.7854)
    done(label)
for name1,height in [('Pier',6),('Ruin',2.35)]:
    lathe(0,0,[(0,.88),(.36,.88),(.53,.61),(height-.45,.5),(height-.26,.88),(height,.88)],slate,8)
    for i in range(8):
        a=i*pi/4;lathe(.49*cos(a),.49*sin(a),[(.45,.14),(height-.31,.1)],stone,6)
    for z in [.55,height-.52]:lathe(0,0,[(z,.7),(z+.12,.7)],gold)
    done(name1,.014)
for i in range(7):
    x,y=R(-1,1),R(-.55,.55);h=R(.28,1.6)
    lathe(x,y,[(-.35,h*.6),(.25*h,h*.63),(.74*h,h*.49),(h,h*.25)],random.choice([slate,stone,teal]),5)
done('Talus',0)
for i in range(32):
    x,y=R(-1,1),R(-.45,.45);h=R(.23,.8)
    tube([(x,y,0,.04),(x+h*.18,y,h*.53,.065),(x+R(-.45,.48),y+.12,h,.003)],random.choice([green,grass]),'',3)
done('Sedge',0)
for i in range(5):
    x=R(-1.7,1.7);h=R(1.2,4.3)
    points=[(x+.24*sin(j*.9+i),-.38+j*.037,5-j*h/9,.1-.01*j) for j in range(10)]
    tube(points,leather,'',6)
    for x,y,z,r in points:
        box(x-.11,y-.1,z,.23,.1,.34,green,.85)
        box(x+.12,y-.1,z,.21,.1,.29,grass,-.85)
done('Vines',0)
for i in (-1,1):
    for j in (-1,1):box(i*.81,j*.43,.43,.14,.14,.86,leather)
    box(0,i*.45,.72,1.92,.1,.18,leather)
for i in range(6):box(0,(i-2.5)*.19,.9,2,.187,.12,leather)
box(0,0,.97,1.31,.84,.02,ivory,0,.12)
for i in range(19):
    x=i*.059-.54;y=.23*sin(i*.52)
    box(x,y,.984,.046,.038,.01,rust,0,.35)
    if i%6==0:lathe(x,y,[(.99,.055),(1.07,.024),(1.13,.047)],gold,6)
for x,y in [(-.82,-.3),(.83,.34),(.74,.09)]:
    lathe(x,y,[(.96,.096),(1,.11),(1.02,.059)],gold)
    lathe(x,y,[(1,.052),(1.22,.052)],ivory)
    lathe(x,y,[(1.22,.01),(1.25,.035),(1.34,.002)],wax)
done('MapTable',.003)
lathe(0,0,[(0,.53),(.16,.53),(.3,.23),(1,.16),(1.28,.59),(1.42,.64)],dark)
for z,r in [(1.26,.61),(.32,.26)]:lathe(0,0,[(z,r),(z+.09,r)],gold)
for i in range(8):
    a=i*pi/4;lathe(.59*cos(a),.59*sin(a),[(1.38,.08),(1.75,.003)],gold,5)
done('FireCup',.008)
for s in [-1,1]:
    box(s*.86,0,1.5,.26,1.7,3,stone)
    box(s*.83,0,2.94,.5,2,.18,gold)
box(0,0,.98,1.6,1.6,1.96,slate)
box(0,.8,2.85,2,.46,5.7,dark)
for i in range(-3,4):
    h=5-abs(i)*.65
    lathe(i*.32,.56,[(2,.17),(h+.8,.16),(h+1.65,.002)],gold,5)
box(0,.32,4,.74,.16,.74,blue,.7854)
done('Seat',.016)
for i in range(10):box((i-4.5)*.4,0,2.75,.396,.35,5.5,leather)
for i in range(5):box(0,0,i*1.23+.3,4,.48,.17,dark)
for s in [-1,1]:
    box(s*.92,0,2.75,.11,.55,5.5,gold)
    box(s*.48,0,2.77,.65,.6,.65,gold,.7854)
done('Seal')
for j in range(2):
    box(0,0,.56+j*1.17,2.25,1,.19,leather)
    box(0,0,.74+j*1.17,2.16,.91,.21,ivory)
    box(-.65,0,.89+j*1.17,.48,.83,.18,stone)
    for i in (-1,1):box(i*1.04,(j-.5)*.95,1.16,.12,.12,2.32,leather)
done('Bunks')
for i in range(-5,6):box(i*.36,0,1.7,.09,.09,3.4,dark)
for z in [.27,2.88]:box(0,0,z,3.9,.12,.13,gold)
done('Bars')
lathe(0,0,[(0,.98),(.62,.92),(.87,.77),(2.91,.51),(3.51,.93),(3.88,.31)],stone)
ball((0,0,4.16),(.47,.51,.62),pale)
for s in (-1,1):
    tube([(s*.7,0,3.58,.33),(s*.69,-.37,2.73,.24),(s*.11,-.69,3.02,.16)],pale)
    box(s*.48,.22,3.98,.12,.12,1.31,gold,s*.24)
box(0,-.74,2.96,.39,.17,.39,gold,.7854)
done('Saint',0)
for i in range(5):box((i-2)*.16,0,.26-abs(i)*.053,.16,.09,.53-abs(i)*.1,gold)
box(0,-.063,.24,.16,.08,.16,blue,.7854)
done('Diadem',.009)
lathe(0,0,[(0,.06),(.11,.17),(.24,.15),(.47,.012)],blue,6)
lathe(0,0,[(.1,.18),(.16,.18)],gold,6)
done('Heart',.007)
b.ops.object.select_all(action='SELECT')
b.ops.wm.save_as_mainfile(filepath=here+'/Kista.blend')
b.ops.export_scene.fbx(filepath=out+'/Masonry.fbx',object_types={'MESH'},bake_space_transform=True,add_leaf_bones=False,bake_anim=False,apply_scale_options='FBX_SCALE_ALL')
cam=b.data.cameras.new('Review');cam.type='ORTHO';cam.ortho_scale=47
obj=b.data.objects.new('Review',cam);sc.collection.objects.link(obj);sc.camera=obj
obj.location=(23,-50,45);obj.rotation_euler=(V((17,12,1))-obj.location).to_track_quat('-Z','Y').to_euler()
sc.render.resolution_x=1100;sc.render.resolution_y=890;sc.render.filepath=here+'/Kit.png'
b.ops.render.render(write_still=True)
