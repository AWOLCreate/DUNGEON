import bpy,os,bmesh,math
from mathutils import Vector,Euler
sc=bpy.context.scene
out=os.path.dirname(os.path.abspath(__file__))
sc.render.engine='BLENDER_WORKBENCH'
sc.display.shading.light='STUDIO'
sc.display.shading.color_type='OBJECT'
sc.display.shading.show_cavity=True
sc.display.shading.cavity_type='WORLD'
sc.render.film_transparent=False
sc.world.color=(.10,.12,.15)
sc.render.resolution_percentage=100
sc.render.resolution_x=1080
sc.render.resolution_y=716
cam=sc.camera
cam.data.type='ORTHO'
cam.data.ortho_scale=1.58
cam.location=(0,-4,0)
cam.rotation_euler=(math.pi/2,0,0)
m=next(o for o in sc.objects if o.type=='MESH')
m.hide_render=True
with bpy.data.libraries.load(out+'/Before/DUNGEON_SelectedCharacter.blend') as (a,b):
    b.meshes=[m.data.name]
for r,source in enumerate([b.meshes[0],m.data]):
    bm=bmesh.new()
    bm.from_mesh(source)
    bmesh.ops.delete(bm,geom=[v for v in bm.verts if v.co.x<.60 or v.co.z>1.555],context='VERTS')
    data=bpy.data.meshes.new('detail')
    bm.to_mesh(data)
    bm.free()
    for j,angle in enumerate([-90,-25,90]):
        obj=bpy.data.objects.new('Hand',data)
        sc.collection.objects.link(obj)
        obj.color=(.59,.69,.78,1)
        obj.rotation_euler.z=math.radians(angle)
        obj.location=Vector(((j-1)*.52,0,(.5-r)*.515))-obj.rotation_euler.to_matrix()@Vector((.766,-.047,1.34))
sc.render.filepath=out+'/Thumbs.png'
bpy.ops.render.render(write_still=True)
