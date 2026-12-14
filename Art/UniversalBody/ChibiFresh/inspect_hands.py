import bpy, os
from mathutils import Vector
out=os.path.join(os.path.dirname(__file__),'AnatomyRebuild','FeetRefined')
bpy.ops.wm.open_mainfile(filepath=os.path.join(out,'DUNGEON_FeetRefined_Rigged.blend'))
scene=bpy.context.scene; cam=scene.camera
cam.location=(4,-2,1.36)
cam.rotation_euler=(Vector((.79,-.03,1.30))-cam.location).to_track_quat('-Z','Y').to_euler()
cam.data.ortho_scale=.68
scene.render.filepath=os.path.join(out,'HandInspection.png')
bpy.ops.render.render(write_still=True)
