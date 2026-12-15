# Phase X milestone 7 (section 25): mining equipment. Run from the project root:
#   blender -b --factory-startup -P Art/PhaseX/Hollowdeep/tools.py -- Art/PhaseX/Hollowdeep/Tools
# Writes MiningTools.blend, MiningTools.fbx and MiningTools.png into that folder. Nothing is written into Assets.
# Same convention as the starting gear: each tool stands along +Z with the grip at the origin, head toward +Z,
# the striking point toward +X, so the held pose of the mace fits it.
import os,sys,math
here=os.path.dirname(os.path.abspath(__file__))
exec(compile(open(os.path.join(here,'../../PhaseIII/forge.py')).read(),'forge','exec'))
out=os.path.abspath(sys.argv[sys.argv.index('--')+1]) if '--' in sys.argv else os.path.join(here,'Tools')
os.makedirs(out,exist_ok=True)
ash=mat('ToolAsh','7a5634')
grip=mat('ToolWrap','3a2618')
iron=mat('ToolIron','5c6068')
steel=mat('ToolSteel','9aa0aa')
brass=mat('ToolBrass','c9953f')
hollow=mat('ToolHollowsteel','3c5a70')
glow=mat('ToolCore','52c8ff')
models=[]
def box(x,y,z,w,d,h,m,tilt=0,rot=0):
    q=Q((0,0,1),rot)@Q((0,1,0),tilt)
    verts=[V((x,y,z))+q@V((a*w*.5,b*d*.5,c*h*.5)) for c in (-1,1) for a,b in [(-1,-1),(1,-1),(1,1),(-1,1)]]
    return geo('Cut',verts,[(3,2,1,0),(4,5,6,7)]+[(i,(i+1)%4,4+(i+1)%4,i+4) for i in range(4)],m)
def lathe(x,y,path,m,n=10):
    tube([(x,y,z,r) for z,r in path],m,'',n)
def done(label,bevel=.003):
    o=join();parts.clear();o.name=label;o.data.name=label
    if bevel:
        mod=o.modifiers.new('Hewn','BEVEL');mod.width=bevel;mod.segments=1;mod.use_clamp_overlap=False
    b.ops.object.mode_set(mode='EDIT');b.ops.mesh.select_all(action='SELECT')
    b.ops.mesh.normals_make_consistent(inside=False)
    b.ops.uv.cube_project(cube_size=2)
    b.ops.object.mode_set(mode='OBJECT')
    o.location=(len(models)*1.2,0,0);models.append(o)
def pickhead(z,span,thick,m,curve=.06):
    # A curved pick: a pointed arm toward +X and a chisel arm toward -X, built from short tapering segments.
    for side in (1,-1):
        n=5
        for k in range(n):
            t0=k/n;t1=(k+1)/n
            x0=side*(.03+span*t0);x1=side*(.03+span*t1)
            z0=z-curve*t0*t0;z1=z-curve*t1*t1
            w=thick*(1-.55*t1) if side>0 else thick*(1-.25*t1)
            box((x0+x1)/2,0,(z0+z1)/2,abs(x1-x0)+.012,w*.8 if side>0 else w*1.1,w,m,side*math.atan2(z0-z1,abs(x1-x0)))
# Basic pickaxe: an ash haft and a forged iron head on a wedge collar.
lathe(0,0,[(-.16,.016),(-.12,.022),(-.06,.019),(.5,.018),(.58,.02)],ash,8)
lathe(0,0,[(-.1,.022),(.08,.022)],grip,8)
box(0,0,.6,.07,.05,.09,iron)
pickhead(.6,.24,.045,iron)
done('PickBasic')
# Reinforced pickaxe: steel head with brass langets riveted down the haft, a longer reach.
lathe(0,0,[(-.18,.017),(-.13,.024),(-.07,.02),(.6,.019),(.68,.021)],ash,8)
lathe(0,0,[(-.12,.023),(.1,.023)],grip,8)
for s in (1,-1):box(0,s*.021,.56,.03,.006,.2,brass)
for z in (.5,.58):lathe(0,0,[(z,.023),(z+.012,.023)],brass,8)
box(0,0,.7,.08,.058,.1,steel)
pickhead(.7,.28,.052,steel,.08)
done('PickReinforced')
# Advanced mining tool: a hollowsteel rock breaker, a heavy hammer face behind a long spike, a crystal core in the cheek.
lathe(0,0,[(-.2,.018),(-.15,.026),(-.08,.021),(.66,.021),(.74,.024)],ash,8)
lathe(0,0,[(-.14,.025),(.12,.025)],grip,8)
for s in (1,-1):box(0,s*.023,.6,.032,.007,.26,hollow)
box(0,0,.78,.12,.08,.13,hollow)
box(-.11,0,.78,.1,.1,.11,hollow)
box(-.17,0,.78,.025,.115,.125,steel)
pickhead(.78,.3,.058,steel,.05)
for s in (1,-1):lathe(0,s*.041,[(.75,.0),(.77,.018),(.8,.018),(.82,0)],glow,6)
done('PickAdvanced')
b.ops.object.select_all(action='SELECT')
b.ops.wm.save_as_mainfile(filepath=out+'/MiningTools.blend')
b.ops.export_scene.fbx(filepath=out+'/MiningTools.fbx',object_types={'MESH'},bake_space_transform=True,add_leaf_bones=False,bake_anim=False,apply_scale_options='FBX_SCALE_ALL')
cam=b.data.cameras.new('Review');cam.type='ORTHO';cam.ortho_scale=3.4
obj=b.data.objects.new('Review',cam);sc.collection.objects.link(obj);sc.camera=obj
obj.location=(1.2,-4,.4);obj.rotation_euler=(V((1.2,0,.35))-obj.location).to_track_quat('-Z','Y').to_euler()
sun=b.data.objects.new('Sun',b.data.lights.new('Sun','SUN'));sc.collection.objects.link(sun);sun.rotation_euler=(.9,.1,.5);sun.data.energy=4
sc.render.resolution_x=1200;sc.render.resolution_y=600;sc.render.filepath=out+'/MiningTools.png'
try:
    sc.render.engine='BLENDER_EEVEE_NEXT'
except Exception:
    try:sc.render.engine='BLENDER_EEVEE'
    except Exception:pass
b.ops.render.render(write_still=True)
