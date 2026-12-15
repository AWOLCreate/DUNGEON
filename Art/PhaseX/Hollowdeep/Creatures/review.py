# Renders a contact sheet of a creature's poses for review:
#   blender -b Art/PhaseX/Hollowdeep/Creatures/<Name>/<Name>.blend -P Art/PhaseX/Hollowdeep/Creatures/review.py -- out.png Idle:0 Charge:.5 ...
import bpy as b,sys,os,math
from mathutils import Vector as V
args=sys.argv[sys.argv.index('--')+1:]
out=os.path.abspath(args[0]);shots=[a.split(':') for a in args[1:]]
sc=b.context.scene
arm=next(o for o in sc.objects if o.type=='ARMATURE')
mesh=next(o for o in sc.objects if o.type=='MESH')
sc.render.resolution_x=sc.render.resolution_y=420
sc.render.engine='BLENDER_WORKBENCH'
sc.display.shading.light='STUDIO';sc.display.shading.color_type='MATERIAL';sc.render.film_transparent=False
sc.world=sc.world or b.data.worlds.new('W');sc.world.color=(.16,.16,.18)
cam=b.data.objects.new('Cam',b.data.cameras.new('Cam'));sc.collection.objects.link(cam);sc.camera=cam
size=max(mesh.dimensions)
files=[]
for i,(clip,at) in enumerate(shots):
    act=b.data.actions[clip];arm.animation_data.action=act
    f=1+round(float(at)*(act.frame_range.y-1));sc.frame_set(f)
    ang=math.radians(-35 if i%2==0 else 215)
    centre=V((0,0,max(size*.32,mesh.dimensions.z*.5)))
    cam.location=centre+V((math.cos(ang)*size*1.8,math.sin(ang)*size*1.8,size*.55))
    cam.rotation_euler=(centre-cam.location).to_track_quat('-Z','Y').to_euler()
    sc.render.filepath=out.replace('.png',f'_{i}.png');b.ops.render.render(write_still=True);files.append(sc.render.filepath)
print('rendered',files)
