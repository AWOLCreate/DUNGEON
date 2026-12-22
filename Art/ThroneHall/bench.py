# The hall, or any part of it, in plain gray:
#   blender -b --factory-startup --python bench.py -- <folder> <view,view> <part,part|all> [w=1400 h=800]
# or free looks: name:from x_y_z:at x_y_z:lens
import bpy,sys,os,time
sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)));sys.dont_write_bytecode=True
from mathutils import Vector as V
a=sys.argv[sys.argv.index('--')+1:];out=a[0];os.makedirs(out,exist_ok=True);views=a[1];parts=a[2] if len(a)>2 else 'all';opt=dict(x.split('=') for x in a[3:] if '=' in x)
for o in list(bpy.data.objects):bpy.data.objects.remove(o)
import hall
t=time.time();n=0;seen={}
for name,yard in hall.make(None if parts=='all' else parts.split(',')).items():
    o=yard.build();k=yard.tris();seen[name]=o;print('TRIS %-12s %7d  %d points'%(name,k,yard.n))
total=0
for name,at,turn,flip in hall.PLACES:
    if name not in seen:continue
    o=seen[name];q=o.copy();bpy.context.scene.collection.objects.link(q);q.location=at;q.rotation_euler=(0,0,turn);q.scale=(-1 if flip else 1,1,1);total+=len(o.data.polygons)
for o in seen.values():o.hide_render=True
if parts!='all' and opt.get('alone'):
    for o in bpy.context.scene.objects:o.hide_render=o not in seen.values()
print('TRIS placed',total,'SECONDS %.1f'%(time.time()-t))
s=bpy.context.scene;s.render.engine='BLENDER_WORKBENCH';sh=s.display.shading
sh.light='STUDIO';sh.color_type='MATERIAL';sh.show_cavity=True;sh.cavity_type='BOTH';sh.show_shadows=True;sh.shadow_intensity=.4;sh.show_specular_highlight=True
s.display.render_aa='8';s.display.matcap_ssao_distance=1.2
import bench_views;bench_views.shoot(out,views,int(opt.get('w',1400)),int(opt.get('h',800)))
