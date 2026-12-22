# The model in one plain gray, before any material: silhouette, construction, bevels, joints.
#   blender -b <file.blend> --python gray.py -- <out folder> [view ...]
import bpy,sys,os
from mathutils import Vector as V
a=sys.argv[sys.argv.index('--')+1:];out=a[0];os.makedirs(out,exist_ok=True)
s=bpy.context.scene;s.render.engine='BLENDER_WORKBENCH';sh=s.display.shading
sh.light='STUDIO';sh.color_type='SINGLE';sh.single_color=(.52,.52,.52);sh.show_cavity=True;sh.cavity_type='BOTH';sh.show_shadows=True;sh.shadow_intensity=.35
s.display.render_aa='8'
for o in bpy.data.objects:
    if o.type=='MESH' and o.name in('Slate floor','Socket','Ember','Edge'):o.hide_render=True
cam=bpy.data.objects.new('c',bpy.data.cameras.new('c'));s.collection.objects.link(cam);s.camera=cam
s.render.resolution_x=1100;s.render.resolution_y=1300
VIEWS=dict(front=((4.5,-11,2.9),(0,0,2.6),62),flat=((0,-13,2.7),(0,0,2.7),66),side=((12,-1.5,2.7),(0,.3,2.6),62),back=((-4,11.5,3.2),(0,.3,2.6),60),
 bust=((1.6,-5.2,4.5),(0,-.1,4.25),75),helm=((1.1,-2.9,4.95),(0,-.05,4.85),110),helmside=((3,-.4,4.9),(0,0,4.85),110),shoulder=((3.2,-3.6,5.2),(.7,0,4.1),85),
 hand=((-3.4,-3.2,3.6),(-1.3,-.7,3.3),120),handin=((.6,-4.0,3.3),(-1.3,-.8,3.3),120),knee=((1.6,-4.2,2.0),(.55,-.1,1.7),100),feet=((2.6,-3.6,1.3),(.4,-.1,.35),85),sword=((-5.5,-6.5,1.9),(-1.4,-.95,1.9),75))
for n in a[1:] or VIEWS:
    e,t,f=VIEWS[n];cam.location=e;cam.data.lens=f;cam.rotation_euler=(V(t)-V(e)).to_track_quat('-Z','Y').to_euler()
    s.render.filepath=out+'/'+n+'.png';bpy.ops.render.render(write_still=True)
import numpy as np
