# Phase VIII+ items 106-109: starting gear for the Knight, Mage and Priest presets. Run:
#   blender -b --factory-startup -P startgear.py -- <output folder>
# Writes StartGear.fbx (Staff, Mace, Symbol, Hauberk, Robe, Vestment) and StartGear.blend beside it.
# Weapons stand along +Z with the grip at the origin; body pieces have their origin at the chest and face -Y.
import os,sys
here=os.path.dirname(os.path.abspath(__file__))
exec(compile(open(os.path.join(here,'../PhaseIII/forge.py')).read(),'forge','exec'))
out=os.path.abspath(sys.argv[sys.argv.index('--')+1]) if '--' in sys.argv else os.path.join(here,'StartGear')
os.makedirs(out,exist_ok=True)
oak=mat('GearOak','5b3d24')
hide=mat('GearHide','3a2618')
steel=mat('GearSteel','8b8f9a')
brass=mat('GearBrass','c9953f')
azure=mat('GearAzure','3f8fe6')
blue=mat('GearCloth','27406f')
white=mat('GearLinen','d9d3c2')
models=[]
def box(x,y,z,w,d,h,m,tilt=0,rot=0):
    q=Q((0,0,1),rot)@Q((0,1,0),tilt)
    verts=[V((x,y,z))+q@V((a*w*.5,b*d*.5,c*h*.5)) for c in (-1,1) for a,b in [(-1,-1),(1,-1),(1,1),(-1,1)]]
    return geo('Cut',verts,[(3,2,1,0),(4,5,6,7)]+[(i,(i+1)%4,4+(i+1)%4,i+4) for i in range(4)],m)
def lathe(x,y,path,m,n=10):
    tube([(x,y,z,r) for z,r in path],m,'',n)
def done(label,bevel=.004):
    o=join();parts.clear();o.name=label;o.data.name=label
    if bevel:
        mod=o.modifiers.new('Hewn','BEVEL');mod.width=bevel;mod.segments=1;mod.use_clamp_overlap=False
    b.ops.object.mode_set(mode='EDIT');b.ops.mesh.select_all(action='SELECT')
    b.ops.mesh.normals_make_consistent(inside=False)
    b.ops.uv.cube_project(cube_size=2)
    b.ops.object.mode_set(mode='OBJECT')
    o.location=(len(models)*1.2,0,0);models.append(o)
import math
# Apprentice's Staff: an oak shaft shod in brass, a forked head holding a blue stone.
lathe(0,0,[(-.5,.016),(-.46,.024),(-.4,.021),(.2,.022),(.9,.02),(1.2,.024)],oak,8)
lathe(0,0,[(-.52,.012),(-.5,.026),(-.44,.026)],brass,8)
lathe(0,0,[(-.06,.026),(.12,.026)],hide,8)
for k in range(3):
    a=k*2.094
    box(math.cos(a)*.045,math.sin(a)*.045,1.27,.022,.022,.2,oak,0,a)
    box(math.cos(a)*.03,math.sin(a)*.03,1.39,.02,.02,.07,oak,0,a)
lathe(0,0,[(1.24,.0),(1.27,.04),(1.32,.05),(1.37,.04),(1.4,0)],azure,8)
lathe(0,0,[(1.18,.03),(1.21,.034),(1.24,.03)],brass,8)
done('Staff',.002)
# Pilgrim's Mace: a short hafted mace with six flanges.
lathe(0,0,[(-.13,.014),(-.1,.024),(-.07,.017),(.44,.016)],oak,8)
lathe(0,0,[(-.05,.021),(.1,.021)],hide,8)
lathe(0,0,[(-.15,.0),(-.14,.022),(-.11,.022)],steel,8)
lathe(0,0,[(.42,.022),(.46,.04),(.6,.04),(.64,.022),(.68,.012),(.7,0)],steel,8)
for k in range(6):
    a=k*1.0472
    box(math.cos(a)*.058,math.sin(a)*.058,.53,.05,.012,.15,steel,0,a)
lathe(0,0,[(.4,.026),(.43,.026)],brass,8)
done('Mace',.002)
# Holy Symbol: a sunburst on a short grip, carried in the off hand.
lathe(0,0,[(-.07,.012),(-.05,.018),(.08,.015)],oak,8)
lathe(0,0,[(.08,.02),(.1,.02)],brass,8)
box(0,0,.2,.15,.018,.15,brass)
box(0,0,.2,.15,.018,.15,brass,.7854)
box(0,0,.2,.075,.026,.075,white,.7854)
for k in range(8):
    a=k*.7854+.3927
    box(math.sin(a)*.115,0,.2+math.cos(a)*.115,.016,.012,.06,brass,a)
done('Symbol',.002)
# Knight's Hauberk: breast and back plates over mail, pauldrons, a belt. Worn on the chest.
box(0,-.115,.02,.34,.05,.36,steel)
box(0,-.14,.06,.24,.03,.2,steel)
box(0,.115,.02,.34,.05,.38,steel)
box(-.18,0,.0,.04,.2,.34,steel)
box(.18,0,.0,.04,.2,.34,steel)
box(0,0,-.2,.38,.27,.05,hide)
box(0,-.14,-.2,.06,.02,.06,brass)
box(0,0,-.3,.37,.26,.16,steel)
for s in (-1,1):
    box(s*.245,0,.2,.16,.22,.05,steel,s*.35)
    box(s*.27,0,.15,.13,.2,.05,steel,s*.6)
    box(s*.245,-.1,.2,.14,.02,.03,brass,s*.35)
box(0,0,.235,.2,.2,.04,steel)
done('Hauberk',.006)
# Apprentice's Robe: a blue mantle over the shoulders with a long front and back panel.
box(0,-.12,-.06,.33,.035,.52,blue)
box(0,.12,-.06,.33,.035,.54,blue)
box(-.175,0,-.02,.035,.22,.42,blue)
box(.175,0,-.02,.035,.22,.42,blue)
for s in (-1,1):
    box(s*.23,0,.19,.2,.26,.04,blue,s*.42)
box(0,0,.235,.22,.22,.05,blue)
box(0,-.14,-.06,.05,.012,.5,brass)
box(0,0,-.2,.37,.27,.045,hide)
box(0,-.145,.12,.07,.012,.07,azure,.7854)
done('Robe',.006)
# Pilgrim's Vestments: a linen tabard with a gold stole and the sun on the breast.
box(0,-.12,-.08,.3,.03,.56,white)
box(0,.12,-.08,.3,.03,.56,white)
for s in (-1,1):
    box(s*.19,0,.2,.14,.24,.035,white,s*.38)
    box(s*.09,-.14,-.02,.05,.012,.5,brass)
box(0,0,.232,.2,.2,.04,white)
box(0,0,-.19,.34,.27,.04,brass)
box(0,-.142,.1,.08,.012,.08,brass)
box(0,-.142,.1,.08,.012,.08,brass,.7854)
done('Vestment',.006)
b.ops.object.select_all(action='SELECT')
b.ops.wm.save_as_mainfile(filepath=out+'/StartGear.blend')
b.ops.export_scene.fbx(filepath=out+'/StartGear.fbx',object_types={'MESH'},bake_space_transform=True,add_leaf_bones=False,bake_anim=False,apply_scale_options='FBX_SCALE_ALL')
# Review render.
cam=b.data.cameras.new('Review');cam.type='ORTHO';cam.ortho_scale=7.2
obj=b.data.objects.new('Review',cam);sc.collection.objects.link(obj);sc.camera=obj
obj.location=(3,-6,2.2);obj.rotation_euler=(V((3,0,.35))-obj.location).to_track_quat('-Z','Y').to_euler()
sun=b.data.objects.new('Sun',b.data.lights.new('Sun','SUN'));sc.collection.objects.link(sun);sun.rotation_euler=(.9,.1,.5);sun.data.energy=4
sc.render.resolution_x=1600;sc.render.resolution_y=560;sc.render.filepath=out+'/StartGear.png'
try:
    sc.render.engine='BLENDER_EEVEE_NEXT'
except Exception:
    try:sc.render.engine='BLENDER_EEVEE'
    except Exception:pass
b.ops.render.render(write_still=True)
