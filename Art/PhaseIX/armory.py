# Phase IX M9: the six weapon families. Run:
#   blender -b --factory-startup -P armory.py -- <output folder>
# Writes Armory.fbx (Greatsword, Spear, Warhammer, Dagger, Battleaxe, Longbow, Arrow), Armory.blend and a review
# render Armory.png. Weapons stand along +Z with the grip at the origin, edge toward +X.
import os,sys,math
here=os.path.dirname(os.path.abspath(__file__))
exec(compile(open(os.path.join(here,'../PhaseIII/forge.py')).read(),'forge','exec'))
out=os.path.abspath(sys.argv[sys.argv.index('--')+1]) if '--' in sys.argv else os.path.join(here,'Armory')
os.makedirs(out,exist_ok=True)
oak=mat('GearOak','5b3d24')
hide=mat('GearHide','3a2618')
steel=mat('GearSteel','8b8f9a')
brass=mat('GearBrass','c9953f')
dark=mat('ArmIron','4a4d55')
yew=mat('ArmYew','8a6a3c')
white=mat('GearLinen','d9d3c2')
models=[]
def box(x,y,z,w,d,h,m,tilt=0,rot=0):
    q=Q((0,0,1),rot)@Q((0,1,0),tilt)
    verts=[V((x,y,z))+q@V((a*w*.5,b*d*.5,c*h*.5)) for c in (-1,1) for a,b in [(-1,-1),(1,-1),(1,1),(-1,1)]]
    return geo('Cut',verts,[(3,2,1,0),(4,5,6,7)]+[(i,(i+1)%4,4+(i+1)%4,i+4) for i in range(4)],m)
def lathe(x,y,path,m,n=10):
    tube([(x,y,z,r) for z,r in path],m,'',n)
# A blade of diamond section: stations of (z, half width toward +X, half width toward -X, half thickness).
def blade(stations,m,x=0):
    verts=[];faces=[]
    for z,r,l,t in stations:
        verts+=[V((x+r,0,z)),V((x,t,z)),V((x-l,0,z)),V((x,-t,z))]
    for i in range(len(stations)-1):
        for k in range(4):
            a=i*4+k;c=i*4+(k+1)%4
            faces.append((a,c,c+4,a+4))
    faces.append((3,2,1,0));n=(len(stations)-1)*4;faces.append((n,n+1,n+2,n+3))
    return geo('Edge',verts,faces,m)
def done(label,bevel=.002):
    o=join();parts.clear();o.name=label;o.data.name=label
    if bevel:
        mod=o.modifiers.new('Hewn','BEVEL');mod.width=bevel;mod.segments=1;mod.use_clamp_overlap=False
    b.ops.object.mode_set(mode='EDIT');b.ops.mesh.select_all(action='SELECT')
    b.ops.mesh.normals_make_consistent(inside=False)
    b.ops.uv.cube_project(cube_size=2)
    b.ops.object.mode_set(mode='OBJECT')
    o.location=(len(models)*.9,0,0);models.append(o)

# Greatsword: a hand-and-a-half grip, a wide cross, a broad fullered blade as tall as a shoulder.
lathe(0,0,[(-.2,.0),(-.19,.03),(-.15,.034),(-.12,.02)],brass,8)
lathe(0,0,[(-.12,.017),(.0,.02),(.16,.017)],hide,8)
lathe(0,0,[(-.02,.023),(.0,.023)],brass,8)
box(0,0,.18,.34,.04,.04,steel)
box(-.17,0,.2,.035,.045,.07,steel);box(.17,0,.2,.035,.045,.07,steel)
blade([(.2,.05,.05,.012),(.3,.06,.06,.013),(1.2,.048,.048,.01),(1.36,.03,.03,.007),(1.45,.002,.002,.002)],steel)
box(0,0,.62,.018,.03,.72,dark)
done('Greatsword')
# Spear: an ash shaft taller than its bearer, a leaf head on a long socket, a butt spike.
lathe(0,0,[(-.72,.014),(-.6,.017),(1.24,.016)],oak,8)
lathe(0,0,[(-.82,.0),(-.76,.012),(-.7,.019),(-.66,.019)],dark,8)
lathe(0,0,[(-.1,.021),(.14,.021)],hide,8)
lathe(0,0,[(.52,.02),(.7,.02)],hide,8)
lathe(0,0,[(1.16,.02),(1.2,.024),(1.3,.017)],steel,8)
blade([(1.3,.012,.012,.012),(1.38,.046,.046,.011),(1.5,.036,.036,.008),(1.62,.002,.002,.002)],steel)
lathe(0,0,[(1.12,.022),(1.16,.022)],brass,8)
done('Spear')
# Warhammer: a long haft with langets, a square face one side and a beak the other, a top spike.
lathe(0,0,[(-.3,.0),(-.29,.022),(-.25,.022),(-.22,.016),(.88,.017)],oak,8)
lathe(0,0,[(-.14,.021),(.12,.021)],hide,8)
lathe(0,0,[(.4,.02),(.52,.02)],hide,8)
box(0,0,.72,.012,.04,.3,dark)
box(0,0,.95,.12,.09,.12,dark)
box(.1,0,.95,.09,.11,.11,steel)
box(.15,0,.95,.03,.125,.125,steel)
blade([(-.06,.0,.0,.0),(-.06,.03,.03,.03)],dark)
# The beak: a tapering spike toward -X.
geo('Beak',[V((-.06,.035,.99)),V((-.06,-.035,.99)),V((-.06,-.035,.91)),V((-.06,.035,.91)),V((-.24,0,.92))],[(0,1,2,3),(1,0,4),(2,1,4),(3,2,4),(0,3,4)],steel)
lathe(0,0,[(1.01,.03),(1.04,.02),(1.16,.0)],steel,6)
lathe(0,0,[(.86,.026),(.89,.026)],brass,8)
done('Warhammer')
# Dagger: one of a pair. A short leaf blade, a small cross, a wrapped grip.
lathe(0,0,[(-.075,.0),(-.07,.018),(-.05,.018),(-.045,.012)],brass,8)
lathe(0,0,[(-.045,.012),(.0,.015),(.06,.012)],hide,8)
box(0,0,.07,.11,.028,.02,steel)
blade([(.08,.022,.022,.006),(.14,.027,.027,.006),(.3,.016,.016,.004),(.37,.001,.001,.001)],steel)
done('Dagger',.001)
# Battleaxe: a long haft and one bearded blade, a small back spur. The edge faces +X.
lathe(0,0,[(-.28,.0),(-.27,.022),(-.23,.022),(-.2,.016),(.98,.017)],oak,8)
lathe(0,0,[(-.14,.021),(.12,.021)],hide,8)
lathe(0,0,[(.36,.02),(.48,.02)],hide,8)
box(0,0,.86,.05,.05,.2,dark)
# The blade as a flat wedge: thick at the eye, a long curved edge, a beard dropping below the eye.
edge=[(.02,.96),(.12,1.02),(.22,1.0),(.27,.9),(.27,.78),(.22,.64),(.14,.56),(.1,.66),(.02,.76)]
verts=[];faces=[]
for x,z in edge:
    t=.022 if x<.05 else .012 if x<.2 else .002
    verts+=[V((x,t,z)),V((x,-t,z))]
n=len(edge)
for i in range(n):
    j=(i+1)%n
    faces.append((i*2,j*2,j*2+1,i*2+1))
faces.append(tuple(i*2 for i in range(n-1,-1,-1)));faces.append(tuple(i*2+1 for i in range(n)))
geo('Bit',verts,faces,steel)
geo('Spur',[V((-.025,.02,.92)),V((-.025,-.02,.92)),V((-.025,-.02,.8)),V((-.025,.02,.8)),V((-.12,0,.86))],[(0,1,2,3),(1,0,4),(2,1,4),(3,2,4),(0,3,4)],steel)
lathe(0,0,[(.98,.02),(1.0,.024),(1.02,.0)],brass,8)
done('Battleaxe')
# Longbow: a yew stave as tall as a man, bowed toward +X (away from the string), horn nocks, a wrapped grip.
# The string is drawn in the game between the nocks (z = +-0.86, x = -0.05) so it can be pulled.
stave=[]
for i in range(-12,13):
    z=i/12*.86
    stave.append((.11*(1-(z/.86)**2)-.05, z, .019-.009*abs(i)/12))
for (x0,z0,r0),(x1,z1,r1) in zip(stave,stave[1:]):
    tube([(x0,0,z0,r0),(x1,0,z1,r1)],yew,'',8)
lathe(.06,0,[(-.09,.023),(.09,.023)],hide,8)
for s in (-1,1):
    box(-.05,0,s*.865,.03,.02,.03,white)
done('Longbow',0)
# Arrow: an ash shaft, a bodkin head, three fletchings. Flies along +Z; the origin is its middle.
lathe(0,0,[(-.38,.005),(.34,.005)],oak,6)
lathe(0,0,[(.34,.008),(.36,.012),(.44,.0)],steel,6)
for k in range(3):
    a=k*2.094
    box(math.cos(a)*.017,math.sin(a)*.017,-.3,.026,.003,.12,white,0,a)
lathe(0,0,[(-.39,.007),(-.37,.007)],dark,6)
done('Arrow',0)

b.ops.object.select_all(action='SELECT')
b.ops.wm.save_as_mainfile(filepath=out+'/Armory.blend')
b.ops.export_scene.fbx(filepath=out+'/Armory.fbx',object_types={'MESH'},bake_space_transform=True,add_leaf_bones=False,bake_anim=False,apply_scale_options='FBX_SCALE_ALL')
for o in models:
    bb=[o.matrix_world@V(c) for c in o.bound_box]
    print('ARMORY',o.name,'z %.2f to %.2f'%(min(v.z for v in bb),max(v.z for v in bb)),'x %.2f to %.2f'%(min(v.x for v in bb)-o.location.x,max(v.x for v in bb)-o.location.x),len(o.data.polygons),'faces')
cam=b.data.cameras.new('Review');cam.type='ORTHO';cam.ortho_scale=6.4
obj=b.data.objects.new('Review',cam);sc.collection.objects.link(obj);sc.camera=obj
obj.location=(2.7,-6,.6);obj.rotation_euler=(V((2.7,0,.4))-obj.location).to_track_quat('-Z','Y').to_euler()
sun=b.data.objects.new('Sun',b.data.lights.new('Sun','SUN'));sc.collection.objects.link(sun);sun.rotation_euler=(.9,.1,.5);sun.data.energy=4
sc.render.resolution_x=1800;sc.render.resolution_y=800;sc.render.filepath=out+'/Armory.png'
try:
    sc.render.engine='BLENDER_EEVEE_NEXT'
except Exception:
    try:sc.render.engine='BLENDER_EEVEE'
    except Exception:pass
b.ops.render.render(write_still=True)
