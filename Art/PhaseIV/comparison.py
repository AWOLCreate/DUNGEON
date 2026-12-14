"""Synchronized comparison of actual Unity observation-camera frames, no overlays on hits."""
import bpy
from pathlib import Path
path=Path(__file__).resolve().parent
scene=bpy.context.scene
seq=scene.sequence_editor_create()
renderer=scene.render
renderer.fps=30
renderer.resolution_percentage=100
renderer.resolution_x,renderer.resolution_y=1440,560
renderer.use_sequencer=True
scene.view_settings.view_transform='Standard'
pos=1
for hold in (1,4):
    for attack in ['Fist','Sword']:
        for i,folder in enumerate([path/'Before',path]):
            frames=sorted(folder.glob(attack+'*.png'))
            strip=seq.strips.new_image("Unity capture",str(frames[0]),channel=i+1,frame_start=pos)
            for j,frame in enumerate(frames):
                for _ in range(hold-int(j==0)):strip.elements.append(frame.name)
            strip.frame_final_duration=len(frames)*hold
            strip.transform.offset_x=(i*2-1)*360
            strip.blend_type='ALPHA_OVER'
        pos+=len(frames)*hold
for i,text in enumerate(['BEFORE    /    LEVEL SWING','AFTER    /    DOWNWARD AIM']):
    label=seq.strips.new_effect(name=text,type='TEXT',channel=i+3,frame_start=1,length=pos-1)
    label.text=text
    label.font_size=22
    label.location=(.25+i*.5,.956)
    label.color=(.72,.86,.94,1) if not i else (1,.77,.4,1)
scene.frame_start=1
scene.frame_end=pos-1
renderer.image_settings.media_type='VIDEO'
renderer.image_settings.file_format='FFMPEG'
renderer.ffmpeg.format='MPEG4'
renderer.ffmpeg.codec='H264'
renderer.ffmpeg.constant_rate_factor='HIGH'
renderer.filepath=str(path/'Hound.mp4')
bpy.ops.render.render(animation=True)
