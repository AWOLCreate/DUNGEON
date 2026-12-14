import bpy,math,os
from mathutils import Vector
sc=bpy.context.scene
body=next(o for o in sc.objects if o.type=='MESH')
rig=bpy.data.objects['DUNGEON_Humanoid']
rig.animation_data.action=None
sc.render.engine='BLENDER_WORKBENCH'
sc.display.shading.light='STUDIO'
sc.display.shading.color_type='OBJECT'
sc.display.shading.show_cavity=True
sc.display.shading.cavity_type='WORLD'
sc.render.film_transparent=False
sc.world.color=(.047,.066,.092)
cam=sc.camera
cam.data.type='ORTHO'
cam.data.ortho_scale=9.1
cam.location=(0,-10,1.63)
cam.rotation_euler=(math.pi/2,0,0)
def label(msg,x,z,size):
    font=bpy.data.curves.new('type','FONT')
    font.body=msg
    font.align_x='CENTER'
    font.size=size
    obj=bpy.data.objects.new(msg,font)
    sc.collection.objects.link(obj)
    obj.rotation_euler.x=math.pi/2
    obj.location=(x,0,z)
    obj.color=(.78,.87,.96,1)
label("D U N G E O N     /     M O T I O N    S T U D Y",0,3.72,.154)
for i,key in enumerate(['Walk','Jog','Run']):
    r=rig.copy()
    sc.collection.objects.link(r)
    r.rotation_euler.z=-math.pi/2
    r.location.x=(i-1)*2.94
    b=body.copy()
    sc.collection.objects.link(b)
    b.parent=r
    b.modifiers['Armature'].object=r
    b.color=(.55,.73,.85,1)
    label(key.upper(),r.location.x,-.34,.2)
    track=r.animation_data.nla_tracks.new()
    act=bpy.data.actions['AN_'+key]
    for speed,start in [(1,1),(2,91),(4,181)]:
        strip=track.strips.new(key,start,act)
        strip.scale=speed
        strip.repeat=90/((act.frame_range[1]-1)*speed)
        strip.extrapolation='NOTHING'
rig.hide_render=body.hide_render=True
bpy.ops.mesh.primitive_cube_add(location=(0,0,.017),scale=(4.2,.04,.009))
bpy.context.object.color=(.29,.58,.61,1)
sc.frame_start=1
sc.frame_end=270
sc.render.resolution_percentage=100
sc.render.resolution_x=1008
sc.render.resolution_y=560
sc.render.image_settings.media_type='VIDEO'
sc.render.image_settings.file_format='FFMPEG'
sc.render.ffmpeg.format='MPEG4'
sc.render.ffmpeg.codec='H264'
sc.render.ffmpeg.constant_rate_factor='HIGH'
sc.render.filepath=os.path.dirname(os.path.abspath(__file__))+'/Gait.mp4'
sc.render.use_file_extension=True
bpy.ops.render.render(animation=True)
