"""Render the evaluated skin in Blender with matching left and right palm views."""
import bpy as b, os, math
from mathutils import Vector as V, Matrix as M
out=os.path.dirname(os.path.abspath(__file__))
sc=b.context.scene
rig=b.data.objects['DUNGEON_Humanoid']
mesh=next(o for o in sc.objects if o.type=='MESH')
for obj in list(sc.objects):obj.hide_render=True
camera=b.data.cameras.new('Comparison')
camera.type='ORTHO'
camera.ortho_scale=2.55
sc.camera=b.data.objects.new('Comparison',camera);sc.collection.objects.link(sc.camera)
sc.camera.location=(0,0,5)
sc.render.engine='BLENDER_WORKBENCH'
sc.render.resolution_percentage=100
sc.render.resolution_x=1260;sc.render.resolution_y=672
sc.display.shading.light='STUDIO'
sc.display.shading.color_type='SINGLE'
sc.display.shading.single_color=(.7,.71,.76)
sc.display.shading.show_cavity=True
sc.display.shading.cavity_type='BOTH'
sc.display.shading.show_specular_highlight=True
sc.render.film_transparent=True
sc.render.image_settings.file_format='PNG'
sc.render.image_settings.color_mode='RGBA'
import bmesh
for i,kind in enumerate(['Open','Rest','Boxing','Grip']):
    rig.animation_data.action=b.data.actions['AN_Hand_'+kind]
    sc.frame_set(1)
    b.context.view_layer.update()
    geo=mesh.evaluated_get(b.context.evaluated_depsgraph_get())
    for j,side in enumerate(['Left','Right']):
        snapshot=b.data.meshes.new_from_object(geo)
        obj=b.data.objects.new(kind+side,snapshot)
        sc.collection.objects.link(obj)
        bm=bmesh.new()
        bm.from_mesh(snapshot)
        bm.verts.ensure_lookup_table()
        remove=[bm.verts[v.index] for v in mesh.data.vertices if v.co.z>1.535 or v.co.x*(1 if j==0 else -1)<.57 or v.co.z<.99]
        bmesh.ops.delete(bm,geom=remove,context='VERTS')
        bm.to_mesh(snapshot);bm.free()
        hand=side+'Hand'
        # Undo the wrist pose, keeping all finger articulation.
        undo=rig.data.bones[hand].matrix_local@rig.pose.bones[hand].matrix.inverted()
        orient=M.Rotation(math.radians(86 if j==0 else -86),4,'Y')
        orient=M.Rotation(math.radians(90 if j==0 else -90),4,'Z')@orient
        mid=V((.78*(1 if j==0 else -1),-.028,1.307))
        obj.matrix_world=M.Translation(V(((i-1.5)*.61,(.5-j)*.63,0)))@orient@M.Translation(-mid)@undo
sc.render.filepath=out+'/Review/Palms.png'
b.ops.render.render(write_still=True)
