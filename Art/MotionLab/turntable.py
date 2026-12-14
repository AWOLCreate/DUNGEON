"""Disposable multi-view inspector, separate from the export asset."""
import bpy,os,math
from mathutils import Euler
sc=bpy.context.scene
rig=bpy.data.objects['DUNGEON_Humanoid']
body=next(o for o in sc.objects if o.type=='MESH')
rig.animation_data.action=None
track=rig.animation_data.nla_tracks.new()
start=1
sc.timeline_markers.clear()
for slow in [1,2,4]:
    for key in ['Idle','Walk','Jog','Run','Back','StrafeLeft','StrafeRight','Jump','Land','Reach']:
        act=bpy.data.actions['AN_'+key]
        strip=track.strips.new(key,start,act)
        strip.scale=slow
        strip.repeat=2 if key in ('Walk','Jog','Run','Back','StrafeLeft','StrafeRight') else 1
        strip.extrapolation='NOTHING'
        sc.timeline_markers.new(f'{key} / {100//slow}%',frame=start)
        start=int(strip.frame_end)
sc.frame_end=start-1
sc.frame_set(1)
for row in range(2):
    for j,angle in enumerate([0,90,180,-90,40]):
        r=rig.copy()
        sc.collection.objects.link(r)
        r.location=((j-2)*2.64,0,1.8-row*3.61)
        r.rotation_euler.z=math.radians(angle)
        r.show_in_front=row==1
        r.hide_set(row==0)
        b=body.copy()
        sc.collection.objects.link(b)
        b.parent=r
        b.modifiers['Armature'].object=r
rig.hide_set(True)
body.hide_set(True)
sc.sync_mode='FRAME_DROP'
for area in bpy.context.screen.areas:
    if area.type=='VIEW_3D':
        sp=area.spaces.active
        sp.region_3d.view_location=(0,0,1.67)
        sp.region_3d.view_distance=11.2
        sp.region_3d.view_rotation=Euler((math.pi/2,0,0)).to_quaternion()
        sp.overlay.show_cursor=False
        sp.overlay.show_text=False
        sp.shading.show_cavity=True
        sp.shading.cavity_type='WORLD'
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(os.path.dirname(__file__),'KneeReview.blend'))
