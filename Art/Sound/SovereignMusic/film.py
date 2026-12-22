"""Joins the pictures of a recorded fight (SovereignTrials.Run -only film) and its sound (fightmix.py -log film.txt -hear) into a film.

usage: blender -b --factory-startup -P film.py -- <pictures folder> <sound.wav> <out.mp4> [-from s] [-to s] [-rate kbit/s] [-size w,h]
The folder holds f00000.jpg ... and times.txt, when each was taken; the film runs at an even thirty a second. The last second fades.
"""
import bpy, sys, os, bisect
a = sys.argv[sys.argv.index('--') + 1:]; folder, sound, out = a[:3]
arg = lambda n, d: a[a.index(n) + 1] if n in a else d
fps = 30; times = [float(l) for l in open(folder + '/times.txt').read().split()]
start, end = float(arg('-from', 0)), float(arg('-to', times[-1])); n = int((end - start) * fps); w, h = map(int, arg('-size', '1280,720').split(','))
def nearest(t):
    i = bisect.bisect(times, t); return min((j for j in (i - 1, i) if 0 <= j < len(times)), key=lambda j: abs(times[j] - t))
files = ['f%05d.jpg' % nearest(start + k / fps) for k in range(n)]
s = bpy.context.scene; r = s.render; r.fps = fps; r.resolution_x, r.resolution_y, r.resolution_percentage = w, h, 100; s.frame_start, s.frame_end = 1, n
s.view_settings.view_transform = 'Standard'; e = s.sequence_editor_create(); strips = e.strips if hasattr(e, 'strips') else e.sequences
im = strips.new_image('fight', os.path.join(folder, files[0]), 1, 1)
for f in files[1:]: im.elements.append(f)
im.frame_final_duration = n
so = strips.new_sound('sound', sound, 2, 1 - int(round(start * fps))); so.frame_final_start = 1; so.frame_final_end = n + 1
for strip, name in ((im, 'blend_alpha'), (so, 'volume')):
    for k, v in ((n - fps, 1), (n, 0)): setattr(strip, name, v); strip.keyframe_insert(name, frame=k)
i = r.image_settings
if hasattr(i, 'media_type'): i.media_type = 'VIDEO'
i.file_format = 'FFMPEG'; f = r.ffmpeg; f.format = 'MPEG4'; f.codec = 'H264'; f.constant_rate_factor = 'NONE'; f.video_bitrate = int(arg('-rate', 1500)); f.maxrate = int(f.video_bitrate * 1.6); f.minrate = 0; f.buffersize = f.video_bitrate * 3; f.gopsize = 60; f.ffmpeg_preset = 'GOOD'
f.audio_codec = 'AAC'; f.audio_bitrate = 192; f.audio_mixrate = 48000; f.audio_channels = 'STEREO'
r.use_sequencer = True; r.use_compositing = False; r.filepath = out; r.use_file_extension = False
bpy.ops.render.render(animation=True); print('film', out, n / fps, 's', os.path.getsize(out) // 1024, 'KB')
