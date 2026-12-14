from pathlib import Path
import bpy
path=Path(__file__).resolve().parent
stage=path.parents[1]/'.MotionTest/Logs/Combat/Hunt'
frames=sorted((stage/'KThrone').glob('*.png'))
scene=bpy.context.scene
seq=scene.sequence_editor_create()
rend=scene.render
rend.fps=15
rend.resolution_percentage=100
rend.resolution_x,rend.resolution_y=720,480
rend.use_sequencer=True
scene.view_settings.view_transform='Standard'
strip=seq.strips.new_image("Play mode",str(frames[0]),channel=1,frame_start=1)
for frame in frames[1:]:strip.elements.append(frame.name)
strip.frame_final_duration=len(frames)
seq.strips.new_sound("Unity",str(stage/'ThroneMix.wav'),channel=2,frame_start=1)
scene.frame_start=1
scene.frame_end=len(frames)
rend.image_settings.media_type='VIDEO'
rend.image_settings.file_format='FFMPEG'
rend.ffmpeg.format='MPEG4'
rend.ffmpeg.codec='H264'
rend.ffmpeg.audio_codec='AAC'
rend.ffmpeg.constant_rate_factor='HIGH'
rend.filepath=str(path/'Encounter.mp4')
bpy.ops.render.render(animation=True)
