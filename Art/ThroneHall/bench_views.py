# The places the hall is looked at from. A free look is name:from x_y_z:at x_y_z:lens.
import bpy
from mathutils import Vector as V
VIEWS=dict(enter=((0,-28.5,2.2),(0,20,6),22),mid=((0,-6,2.0),(0,24,6),24),floor=((0,-14,3.0),(0,-1.5,0),24),floorclose=((2.5,-9.5,1.7),(1.0,-4,0),35),floorside=((7,-7,1.8),(15,2,0),24),top=((0,-1.5,40),(0,-1.4,0),30),
 left=((4,0,1.9),(-19,4,6),20),back=((0,16,3.8),(0,-30,7),22),throne=((4,13,3.2),(0,25,5),28),up=((0,-8,1.8),(0,4,23),18),aisle=((16,-27,1.8),(16.5,10,3.5),22),door=((0,-20,3),(0,-29.4,4.4),24),statue=((15.2,-6.5,2.1),(19.8,-5,3.4),24))
def shoot(out,views,w,h):
    s=bpy.context.scene;cam=bpy.data.objects.new('c',bpy.data.cameras.new('c'));s.collection.objects.link(cam);s.camera=cam;cam.data.clip_start=.05;cam.data.clip_end=300;s.render.resolution_x=w;s.render.resolution_y=h;s.render.image_settings.file_format='PNG'
    for n in views.split(','):
        if ':' in n:
            n,e,t,f=n.split(':');e=tuple(map(float,e.split('_')));t=tuple(map(float,t.split('_')));f=float(f)
        else:e,t,f=VIEWS[n]
        cam.location=e;cam.data.lens=f;cam.rotation_euler=(V(t)-V(e)).to_track_quat('-Z','Y').to_euler();s.render.filepath=out+'/'+n+'.png';bpy.ops.render.render(write_still=True)
