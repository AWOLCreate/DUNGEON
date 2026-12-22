"""Textured review with the game mesh, its normal map and a skin colour. blender -b -P lit.py  -> Review/lit_*.png"""
import bpy, sys, os
import numpy as np
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
import review as rv
from review import *
TX = os.path.normpath(os.path.join(HERE, '..', '..', 'Assets', 'Resources', 'FirstPerson'))
SKIN = (.80, .60, .47)       # sRGB, a middling player skin

def skin_mat():
    m = bpy.data.materials.new('lit'); m.use_nodes = True; nt = m.node_tree; b = nt.nodes['Principled BSDF']
    def tex(n, cs):
        t = nt.nodes.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(os.path.join(TX, n + '.png')); t.image.colorspace_settings.name = cs; t.image.alpha_mode = 'CHANNEL_PACKED'; return t
    a, n, k = tex('Skin_Albedo', 'sRGB'), tex('Skin_Normal', 'Non-Color'), tex('Skin_Mask', 'Non-Color')
    mx = nt.nodes.new('ShaderNodeMix'); mx.data_type = 'RGBA'; mx.blend_type = 'MULTIPLY'; mx.inputs[0].default_value = 1; nt.links.new(a.outputs[0], mx.inputs[6]); mx.inputs[7].default_value = (*[c ** 2.2 for c in SKIN], 1)
    nt.links.new(mx.outputs[2], b.inputs['Base Color'])
    nm = nt.nodes.new('ShaderNodeNormalMap'); nt.links.new(n.outputs[0], nm.inputs['Color']); nt.links.new(nm.outputs[0], b.inputs['Normal'])
    iv = nt.nodes.new('ShaderNodeInvert'); nt.links.new(k.outputs[1], iv.inputs[1]); nt.links.new(iv.outputs[0], b.inputs['Roughness']); return m

def main():
    s = setup(samples=64); arm = Arm(); V, F, tags, V0 = build_calm(arm); names, W = weights(arm, V, tags)
    with bpy.data.libraries.load(os.path.join(HERE, 'Arms.blend')) as (src, dst): dst.meshes = ['Arms']
    me0 = dst.meshes[0]; nv = len(me0.vertices) // 2; assert nv == len(V)
    import bmesh
    bm = bmesh.new(); bm.from_mesh(me0); bmesh.ops.delete(bm, geom=[v for v in bm.verts if v.index >= nv], context='VERTS'); me = bpy.data.meshes.new('half'); bm.to_mesh(me); bm.free()
    mat = skin_mat(); me.materials.clear(); me.materials.append(mat)
    def shoot(P, views, tag, grey=False):
        q = me.copy(); q.vertices.foreach_set('co', to_bl(P).ravel()); q.update()
        # file space is a mirror of this one, so turn the faces over to keep them outward
        o = bpy.data.objects.new('m', q); s.collection.objects.link(o); ps = []
        for i, v in enumerate(views):
            p = os.path.join(HERE, 'Review', '_%s%d.png' % (tag, i)); view(v[0], v[1], v[2], v[3], p, v[4] if len(v) > 4 else None); ps.append(p)
        bpy.data.objects.remove(o); return ps
    from mathutils import Vector
    cr = np.cross
    s.render.resolution_x, s.render.resolution_y = 1000, 1000
    a = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else ['rest', 'grip', 'fp']
    if 'rest' in a: sheet(shoot(V, [((-4, 0, 88), d, (0, 0, 1), 205) for d in ((0, 1, 0), (0, -1, 0), (-.65, .75, .35), (.6, .8, .4))], 'l'), 2, os.path.join(HERE, 'Review', 'lit_hand.png'))
    if 'close' in a: sheet(shoot(V, [((-10, 0, 150), (-.1, 1, .25), (0, 0, 1), 85), ((-8, 0, 85), (-.2, 1, .2), (0, 0, 1), 85), ((5, 5, -40), (0, 1, 0), (0, 0, 1), 130), ((-60, -25, 85), (-.75, .6, .2), (0, 0, 1), 70)], 'c'), 2, os.path.join(HERE, 'Review', 'lit_close.png'))
    if 'arm' in a:
        s.render.resolution_x, s.render.resolution_y = 1600, 520
        sheet(shoot(V, [((0, 0, -80), d, (0, 1, 0) if abs(d[1]) < .5 else (-1, 0, 0), 560) for d in ((0, 1, 0), (0, -1, 0), (-1, .1, 0))], 'b'), 1, os.path.join(HERE, 'Review', 'lit_arm.png'))
    if 'bend' in a:         # hand 75 degrees back and 75 to the palm, helper at half, hard light from the side
        s.render.resolution_x, s.render.resolution_y = 1000, 700; p = []
        for fx in (-75, 75):
            H = rot((1, 0, 0), fx); r = curl(arm, 56, 72, 36); r.update(thumb(arm, r, (10, -22, 40), (20, 34))); r.update({'Hand': H, 'WristHelp': half(np.eye(3), H)})
            p += shoot(pose(arm, V, names, W, r), [((0, 0, -40), (-1, .35, 0), (0, 1, 0), 300), ((0, 0, -40), (-.3, 1, -.5), (0, 0, 1), 300)], 'n%d' % (fx > 0))
        sheet(p, 2, os.path.join(HERE, 'Review', 'lit_bend.png'))
    if 'grip' in a:
        s.render.resolution_x, s.render.resolution_y = 1000, 1000
        Q = pose(arm, V, names, W, thumb(arm, curl(arm, 56, 72, 36), (10, -22, 40), (20, 34)))
        fist = pose(arm, V, names, W, thumb(arm, curl(arm, 78, 92, 58), (18, -30, 42), (25, 45)))
        cyl = cylinder((0, -30, 76), (1, .05, -.1), 15, 190)
        p = shoot(Q, [((0, -5, 40), (-.35, .85, -.45), (0, .5, 1), 240, .42), ((0, -10, 50), (-.9, .3, .25), (0, 1, 0), 180)], 'g'); bpy.data.objects.remove(cyl)
        p += shoot(fist, [((0, -5, 40), (-.35, .85, -.45), (0, .5, 1), 240, .42), ((0, -10, 60), (-.2, .5, .85), (0, 1, 0), 170)], 'k')
        sheet(p, 2, os.path.join(HERE, 'Review', 'lit_grip.png'))
main()
