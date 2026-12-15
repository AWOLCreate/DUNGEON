# Phase VIII+ item 100: the Sovereign's physical rewards. Run:
#   blender -b --factory-startup -P regalia.py -- <output folder>
# Writes Regalia.fbx (Plate, Blade, Signet) and Regalia.blend beside it.
import os,sys
here=os.path.dirname(os.path.abspath(__file__))
exec(compile(open(os.path.join(here,'../PhaseIII/forge.py')).read(),'forge','exec'))
out=os.path.abspath(sys.argv[sys.argv.index('--')+1]) if '--' in sys.argv else os.path.join(here,'Regalia')
os.makedirs(out,exist_ok=True)
dark=mat('Basalt','313244')
steel=mat('Slate','54566a')
gold=mat('Brass','cd9444')
blue=mat('Azure','2c9dea')
models=[]
def box(x,y,z,w,d,h,m,tilt=0,rot=0):
    q=Q((0,0,1),rot)@Q((0,1,0),tilt)
    verts=[V((x,y,z))+q@V((a*w*.5,b*d*.5,c*h*.5)) for c in (-1,1) for a,b in [(-1,-1),(1,-1),(1,1),(-1,1)]]
    return geo('Cut',verts,[(3,2,1,0),(4,5,6,7)]+[(i,(i+1)%4,4+(i+1)%4,i+4) for i in range(4)],m)
def lathe(x,y,path,m,n=10):
    tube([(x,y,z,r) for z,r in path],m,'',n)
def done(label,bevel=.008):
    o=join();parts.clear();o.name=label;o.data.name=label
    if bevel:
        mod=o.modifiers.new('Hewn','BEVEL');mod.width=bevel;mod.segments=1;mod.use_clamp_overlap=False
    b.ops.object.mode_set(mode='EDIT');b.ops.mesh.select_all(action='SELECT')
    b.ops.mesh.normals_make_consistent(inside=False)
    b.ops.uv.cube_project(cube_size=2)
    b.ops.object.mode_set(mode='OBJECT')
    o.location=(len(models)*1.5,0,0);models.append(o)
# Sovereign Armor Fragment: three lames of a pauldron, torn at one side, the azure still in the crack.
for i in range(3):
    box(0,0,.05+i*.075,.46-i*.07,.3-i*.03,.05,dark,.16-i*.05,i*.09)
    box(0,-.14+i*.015,.05+i*.075,.44-i*.07,.035,.058,gold,.16-i*.05,i*.09)
box(.12,.03,.2,.05,.24,.03,blue,.3,.5)
done('Plate')
# Sovereign's Blade Fragment: the last hand and a half of the greatsword, snapped on a slant.
box(0,0,.03,.15,.52,.035,steel,0,.04)
box(0,.33,.03,.11,.2,.03,steel,0,.04)
box(0,.47,.03,.06,.12,.024,steel,0,.04)
box(0,.02,.034,.035,.66,.04,blue,0,.04)
box(.03,-.27,.03,.12,.06,.04,steel,0,.6)
done('Blade',.005)
# Kista Royal Seal: a heavy signet disc, gold, with the azure lozenge of the house.
lathe(0,0,[(0,.1),(.012,.115),(.04,.115),(.052,.095)],gold,12)
lathe(0,0,[(.052,.075),(.062,.07)],dark,12)
box(0,0,.066,.075,.075,.016,blue,0,.7854)
for k in range(4):
    box(.082*(1 if k%2==0 else 0)*(1 if k<2 else -1),.082*(1 if k%2 else 0)*(1 if k<2 else -1),.06,.02,.02,.014,gold)
done('Signet',.004)
b.ops.object.select_all(action='SELECT')
b.ops.wm.save_as_mainfile(filepath=out+'/Regalia.blend')
b.ops.export_scene.fbx(filepath=out+'/Regalia.fbx',object_types={'MESH'},bake_space_transform=True,add_leaf_bones=False,bake_anim=False,apply_scale_options='FBX_SCALE_ALL')
# Review render.
cam=b.data.cameras.new('Review');cam.type='ORTHO';cam.ortho_scale=4.2
obj=b.data.objects.new('Review',cam);sc.collection.objects.link(obj);sc.camera=obj
obj.location=(1.5,-4,3);obj.rotation_euler=(V((1.5,0,.1))-obj.location).to_track_quat('-Z','Y').to_euler()
sun=b.data.objects.new('Sun',b.data.lights.new('Sun','SUN'));sc.collection.objects.link(sun);sun.rotation_euler=(.7,.2,.4);sun.data.energy=4
sc.render.resolution_x=1200;sc.render.resolution_y=500;sc.render.filepath=out+'/Regalia.png'
try:
    sc.render.engine='BLENDER_EEVEE_NEXT'
except Exception:
    pass
b.ops.render.render(write_still=True)
