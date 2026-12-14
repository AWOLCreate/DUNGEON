"""Encode the observation camera's Unity Play Mode captures at 1x, .5x and .25x."""
import bpy
from pathlib import Path

out=Path(__file__).resolve().parent
import sys
part=sys.argv[-1]
capture=out.parents[1]/'.MotionTest'/'Logs'/'Combat'/'Hunt'
frames=[capture/('Film' if part=='LowII' else 'Frames')/f'{i:04}.png' for i in range(int((capture/'FrameCount.txt').read_text()))]
scene=bpy.context.scene
seq=scene.sequence_editor_create()
pos=1
for hold in (1,2,4):
    strip=seq.strips.new_image("Unity capture",str(frames[0]),channel=1,frame_start=pos)
    for i,path in enumerate(frames):
        for _ in range(hold-int(i==0)):
            strip.elements.append(path.name)
    strip.frame_final_duration=hold*len(frames)
    pos+=hold*len(frames)
scene.frame_start=1
scene.frame_end=pos-1
r=scene.render
r.fps=30
r.resolution_percentage=100
r.resolution_x,r.resolution_y=720,480
r.use_sequencer=True
scene.view_settings.view_transform='Standard'
r.image_settings.media_type='VIDEO'
r.image_settings.file_format='FFMPEG'
r.ffmpeg.format='MPEG4'
r.ffmpeg.codec='H264'
r.ffmpeg.constant_rate_factor='HIGH'
r.filepath=str(out/(part+'.mp4'))
bpy.ops.render.render(animation=True)
