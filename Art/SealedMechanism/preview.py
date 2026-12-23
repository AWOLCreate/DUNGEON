# Pictures of the sealed mechanism:  python preview.py [gray] [lod1] [draft] [only=front,open,...] [out=folder]
import os, sys
here = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, here)
from sealed import *
import sealed as S
A = sys.argv[1:]; gray = 'gray' in A; draft = 'draft' in A
want = next((a[5:].split(',') for a in A if a.startswith('only=')), None); OUT = next((a[4:] for a in A if a.startswith('out=')), os.path.join(here, 'Pictures')); os.makedirs(OUT, exist_ok=True)
objs = fresh(1 if 'lod1' in A else 0); sc = bpy.context.scene; inst = {}
if gray:
    g = bpy.data.materials.new('Clay'); g.use_nodes = True; b = g.node_tree.nodes['Principled BSDF']; b.inputs['Base Color'].default_value = (.20, .20, .20, 1); b.inputs['Roughness'].default_value = .5
    for o in objs.values():
        for i in range(len(o.data.materials)): o.data.materials[i] = g
for n, (part, m) in pose(0).items(): inst[n] = bpy.data.objects.new('i_' + n, objs[part].data); sc.collection.objects.link(inst[n])
base_ = objs['Base']
for k, o in objs.items(): o.hide_render = k != 'Base'
relic = bpy.data.meshes.new('Relic'); bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=4, radius=.125); bm.to_mesh(relic); relic.polygons.foreach_set('use_smooth', [True] * len(relic.polygons)); ro = bpy.data.objects.new('Relic', relic); sc.collection.objects.link(ro)
rm = bpy.data.materials.new('Relic'); rm.use_nodes = True; b = rm.node_tree.nodes['Principled BSDF']; b.inputs['Base Color'].default_value = (.20, .20, .20, 1) if gray else (.10, .30, .34, 1); b.inputs['Roughness'].default_value = .3; relic.materials.append(rm)
def show(t=None, cogs=True):
    P = pose(t or 0)
    for n, (part, m) in P.items(): inst[n].matrix_world = m; inst[n].hide_render = n.startswith('Cog') and not cogs
    ro.location = V(RELIC) + V((0, 0, P['Core'][1].translation.z - PIVOT['Core'][2])); ro.hide_render = (t or 0) < 3.9
me = bpy.data.meshes.new('Floor'); me.from_pydata([(-900, -900, 0), (900, -900, 0), (900, 900, 0), (-900, 900, 0)], [], [(0, 1, 2, 3)]); fl = bpy.data.objects.new('Floor', me); sc.collection.objects.link(fl)
fm = bpy.data.materials.new('Floor'); fm.use_nodes = True; fm.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (.16, .165, .17, 1); fm.node_tree.nodes['Principled BSDF'].inputs['Roughness'].default_value = .9; me.materials.append(fm)
bpy.ops.preferences.addon_enable(module='cycles'); sc.render.engine = 'CYCLES'; sc.cycles.device = 'CPU'; sc.cycles.samples = 12 if draft else 18; sc.cycles.use_denoising = True; sc.cycles.max_bounces = 5
sc.view_settings.view_transform = 'AgX'; sc.view_settings.look = 'AgX - Medium High Contrast'; sc.view_settings.exposure = .55; sc.render.threads_mode = 'AUTO'; sc.render.use_persistent_data = True
w = bpy.data.worlds.new('W'); w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.20, .22, .25, 1); w.node_tree.nodes['Background'].inputs[1].default_value = .9; sc.world = w
def light(at, to, size, power, col=(1, 1, 1)):
    l = bpy.data.lights.new('L', 'AREA'); l.size = size; l.energy = power; l.color = col; o = bpy.data.objects.new('L', l); o.location = at; o.rotation_euler = (V(to) - V(at)).to_track_quat('-Z', 'Y').to_euler(); sc.collection.objects.link(o)
light((-2.8, -3.2, 3.8), (0, 0, 1), 1.2, 260, (1, .95, .88)); light((3.4, -2.2, 1.8), (0, 0, 1), 1.8, 75, (.85, .92, 1)); light((1.8, 3.4, 3.2), (0, 0, 1.2), 1.0, 230, (.9, .95, 1)); light((-3, 2.4, 2), (0, 0, 1), 1.5, 90)
cam = bpy.data.objects.new('Cam', bpy.data.cameras.new('Cam')); sc.collection.objects.link(cam); sc.camera = cam
SHOTS = {  # time (None: before repair), cogs, camera, aim, lens, width, height
 'closed-empty': (None, 0, (-1.5, -4.1, 1.9), (0, 0, 1.0), 50, 800, 1000), 'closed': (1.05, 1, (-1.5, -4.1, 1.9), (0, 0, 1.0), 50, 800, 1000),
 'half': (4.45, 1, (-1.5, -4.1, 2.3), (0, 0, 1.08), 47, 800, 1000), 'open': (6, 1, (-1.5, -4.1, 2.5), (0, 0, 1.12), 45, 800, 1000),
 'front': (None, 0, (0, -5, 1.25), (0, 0, 1.05), 60, 800, 1000), 'side': (None, 0, (5, 0, 1.25), (0, 0, 1.05), 60, 800, 1000), 'back': (1.05, 1, (1.6, 4.3, 1.8), (0, 0, 1.03), 52, 800, 1000),
 'above': (None, 0, (0, -.9, 5.4), (0, 0, 1.4), 70, 900, 900), 'above-open': (6, 1, (0, -2.2, 5.0), (0, 0, 1.6), 62, 900, 900),
 'spindles': (None, 0, (-.55, -2.1, 1.25), (0, -.6, .86), 52, 1000, 1000), 'gears': (2.0, 1, (-.55, -2.1, 1.25), (0, -.6, .86), 52, 1000, 1000),
 'window': (2.0, 1, (.55, 2.0, 1.15), (.05, .4, .85), 50, 900, 1000), 'dials': (None, 0, (-.6, -1.75, 2.5), (0, -.25, 1.68), 48, 1100, 900), 'relic': (6, 1, (-.7, -2.1, 2.75), (0, 0, 1.85), 50, 1000, 900)}
def snap(name, t, cogs, eye, at, lens, x, y, scale=2):
    show(t, cogs); cam.location = eye; cam.rotation_euler = (V(at) - V(eye)).to_track_quat('-Z', 'Y').to_euler(); cam.data.lens = lens; k = 1 if draft else scale
    sc.render.resolution_x, sc.render.resolution_y = int(x * k), int(y * k); sc.render.filepath = os.path.join(OUT, name + '.png'); bpy.ops.render.render(write_still=True)
if __name__ == '__main__':
    for k, v in SHOTS.items():
        if want is None or k in want: snap(('gray-' if gray else 'colour-') + k, *v)
    if want and 'film' in want:
        for i in range(int(next((a[7:] for a in A if a.startswith('frames=')), 49))): t = i * 6.6 / 48; snap('film-%02d' % i, min(t, 6), True, (-1.35, -4.0, 2.35), (0, 0, 1.08), 45, 400, 500, 1)
