# A quick look at any part of the harness in plain gray, without the king's file:
#   blender -b --python bench.py -- <folder> <view,view|all> <group,group|all>
import bpy,sys,os,math
sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
sys.dont_write_bytecode=True
from mathutils import Vector as V
import forge,armour,head,blade,cloth
a=sys.argv[sys.argv.index('--')+1:];out=a[0];os.makedirs(out,exist_ok=True);views=a[1];groups=a[2] if len(a)>2 else 'all'
for o in list(bpy.data.objects):bpy.data.objects.remove(o)
made=armour.make(None if groups=='all' else groups.split(','),skip=() if groups!='all' else ('edge','socket','ember'))
n=0
for o in made:
    forge.shade(o);o.data.calc_loop_triangles();k=len(o.data.loop_triangles);n+=k;print('TRIS %-14s %d'%(o.name,k))
print('TRIS all',n)
TINT=dict(Steel=(.52,.52,.52),Dark=(.40,.40,.40),Gold=(.62,.60,.55),Mail=(.36,.36,.36),Leather=(.34,.33,.32),Cloth=(.45,.43,.43),Visor=(.10,.10,.10),Gem=(.55,.60,.66),Gaze=(.9,.95,1),Blade=(.62,.62,.62),Lining=(.38,.37,.37),Fracture=(.7,.7,.7),Fire=(.3,.6,1))
for o in made:
    if o.name=='Sapphire' and any(x.name=='Ember' for x in made):o.hide_render=True
for m in bpy.data.materials:
    if m.name.startswith('Royal '):m.diffuse_color=(*TINT[m.name[6:]],1)
s=bpy.context.scene;s.render.engine='BLENDER_WORKBENCH';sh=s.display.shading
sh.light='STUDIO';sh.color_type='MATERIAL';sh.show_cavity=True;sh.cavity_type='BOTH';sh.show_shadows=True;sh.shadow_intensity=.35;sh.show_specular_highlight=True
s.display.render_aa='8'
cam=bpy.data.objects.new('c',bpy.data.cameras.new('c'));s.collection.objects.link(cam);s.camera=cam;cam.data.clip_start=.05
s.render.resolution_x=1000;s.render.resolution_y=1180
VIEWS=dict(toefront=((.55,-3.2,.75),(.78,-.62,.12),170),toetop=((1.5,-2.6,1.2),(.78,-.55,.12),150),slits=((.35,-3.0,5.0),(.13,-.3,5.12),260),slitslow=((.4,-2.6,3.4),(.13,-.3,5.12),240),player=((.5,-3.4,2.6),(0,-.3,5.06),105),crownleft=((-2.4,-2.2,5.9),(-.15,-.1,5.5),130),collar=((.9,-2.4,5.4),(0,-.25,4.60),110),stone=((.35,-2.4,4.35),(0,-.7,4.085),190),stoneside=((1.3,-1.9,4.3),(0,-.7,4.085),190),buckle=((.5,-2.6,2.7),(0,-.6,3.10),150),above=((.9,-2.6,7.4),(0,.05,4.5),90),capeback=((-1.5,9.5,3.2),(0,.5,2.5),62),capeside=((7.5,6.5,3.4),(0,.4,2.5),60),capetop=((-1.8,4.2,5.6),(0,.4,4.3),75),hem=((-1.2,5.6,1.4),(0,.9,.9),70),fall=((1.0,-5.2,2.4),(0,-.6,2.25),85),gem=((1.1,-3.4,4.45),(0,-.62,4.08),120),gemflat=((0,-4.2,4.1),(0,-.62,4.08),130),eyes=((.25,-2.4,5.05),(0,-.3,5.06),170),snap=((-2.6,-1.8,5.8),(-.25,0,5.5),130),elbow=((.2,-3.4,3.9),(1.08,0,3.68),140),neck=((1.6,-2.2,5.0),(0,0,4.68),110),front=((4.5,-11,3.0),(0,0,2.78),60),flat=((0,-13,2.9),(0,0,2.85),64),side=((12,-1.5,2.9),(0,.3,2.8),60),back=((-4,11.5,3.4),(0,.3,2.8),58),
 chest=((1.5,-5.2,4.3),(0,-.1,3.85),62),chestflat=((0,-6,4.0),(0,-.1,3.85),70),bust=((1.6,-5.2,4.8),(0,-.1,4.6),75),helm=((1.2,-2.9,5.15),(0,-.05,5.08),95),helmside=((3.2,-.3,5.1),(0,0,5.08),95),helmflat=((0,-3.4,5.02),(0,0,5.08),100),helmback=((-1.4,3.0,5.4),(0,0,5.08),95),
 shoulder=((2.9,-3.4,5.3),(.75,0,4.25),80),shoulderback=((2.9,3.4,5.0),(.75,0,4.25),80),arm=((4.6,-2.6,3.7),(1.1,-.1,3.6),80),armback=((3.4,3.6,3.8),(1.05,-.05,3.5),80),
 hand=((3.2,-2.2,3.3),(1.2,-.33,2.85),150),handin=((-.4,-2.6,2.9),(1.2,-.33,2.82),150),handtop=((2.1,-1.0,5.2),(1.2,-.33,2.85),150),
 waist=((1.8,-5.0,3.3),(0,-.1,3.05),75),hip=((3.4,-4.0,2.9),(.35,-.05,2.55),75),knee=((2.0,-3.8,2.2),(.565,-.1,1.8),95),kneeside=((4.4,-.6,2.0),(.565,-.1,1.8),95),leg=((2.6,-5.2,1.8),(.6,-.05,1.35),66),legback=((2.6,5.2,1.8),(.6,0,1.35),66),feet=((2.5,-3.2,1.3),(.73,-.18,.28),90),feetside=((4.2,-.4,.7),(.73,-.2,.28),90),
 swordflat=((-9.5,-2.0,2.8),(-1.23,-1.75,2.8),70),hilt=((-3.4,-1.6,3.5),(-1.23,-.45,2.8),100),hiltflat=((-4.2,-.45,2.8),(-1.23,-.45,2.8),110),pommel=((-2.6,.9,3.3),(-1.23,.25,2.8),130),blade=((-4.6,-3.4,3.8),(-1.23,-2.2,2.8),60))
for n in (VIEWS if views=='all' else views.split(',')):
    e,t,f=VIEWS[n];cam.location=e;cam.data.lens=f;cam.rotation_euler=(V(t)-V(e)).to_track_quat('-Z','Y').to_euler()
    s.render.filepath=out+'/'+n+'.png';bpy.ops.render.render(write_still=True)
