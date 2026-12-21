# Shared by kit.py and props.py (exec'd after Art/PhaseIII/forge.py). The finished-art layer over the blockout tools:
#  - materials come from palette.json (one source with Unity's importers) and carry the textures.py maps, so a
#    Blender render or a viewport looks like the game;
#  - every box and lathe part gets UVs in metres, divided by its material's "metres", so texel density is the same on
#    every piece and timber grain runs along each timber's length;
#  - done() exports each piece twice: <Name> (full detail) and <Name>_LOD1 (no bevels, decimated) for distance.
import json, os, random, bmesh
_here = os.path.dirname(os.path.abspath(__file__))
_root = os.path.abspath(os.path.join(_here, '../../..'))
PALETTE = {k: v for k, v in json.load(open(os.path.join(_here, 'palette.json'))).items() if not k.startswith('_')}
TEX = os.path.join(_root, 'Assets', 'Resources', 'World', 'Hollowdeep', 'Textures')

def pmat(label):
    """A palette material: viewport colour from the hex, and a node tree with the albedo/normal maps if it has them."""
    p = PALETTE[label]; h = p['hex']
    m = b.data.materials.new(label)
    lin = tuple((int(h[i:i + 2], 16) / 255) ** 2.2 for i in (0, 2, 4))
    m.diffuse_color = lin + (1,)
    m.use_nodes = True
    nt = m.node_tree; bsdf = nt.nodes.get('Principled BSDF')
    bsdf.inputs['Base Color'].default_value = lin + (1,)
    bsdf.inputs['Metallic'].default_value = p['metallic']
    bsdf.inputs['Roughness'].default_value = 1 - p['smoothness']
    if p['glow']:
        bsdf.inputs['Emission Color'].default_value = lin + (1,)
        bsdf.inputs['Emission Strength'].default_value = p['glow'] * 2
    alb = os.path.join(TEX, label + '.png')
    if p['texture'] and os.path.exists(alb):
        t = nt.nodes.new('ShaderNodeTexImage'); t.image = b.data.images.load(alb)
        nt.links.new(t.outputs['Color'], bsdf.inputs['Base Color'])
        n = nt.nodes.new('ShaderNodeTexImage'); n.image = b.data.images.load(os.path.join(TEX, label + '_N.png'))
        n.image.colorspace_settings.name = 'Non-Color'
        nm = nt.nodes.new('ShaderNodeNormalMap'); nm.inputs['Strength'].default_value = 1
        nt.links.new(n.outputs['Color'], nm.inputs['Color']); nt.links.new(nm.outputs['Normal'], bsdf.inputs['Normal'])
    palette[label] = m
    return m

def metres(m):
    return PALETTE.get(m.name.split('.')[0], {'metres': 1})['metres']

def uv_box(ob, frame=None, grain=None):
    """Box-project every face of ob in metres. frame is a (origin, rotation, extents) local frame for a box part: each face
    is projected on its two in-plane box axes, the longer one on v (the timber grain). Without a frame the projection
    is on world axes by face normal (lathed parts, rocks)."""
    me = ob.data
    if not me.uv_layers: me.uv_layers.new(name='UVMap')
    uv = me.uv_layers[0].data
    s = 1 / metres(me.materials[0])
    ox, oy = _uvr.random() * 7, _uvr.random() * 7     # each part starts at its own place in the texture (own RNG: the seeded shapes stay as they were)
    for poly in me.polygons:
        if frame:
            o, q, ext = frame
            qi = q.inverted()
            n = qi @ poly.normal; ax = max(range(3), key=lambda i: abs(n[i]))
            pl = [i for i in range(3) if i != ax]
            if ext[pl[0]] > ext[pl[1]]: pl.reverse()          # v along the longer in-plane edge
            for li in poly.loop_indices:
                p = qi @ (me.vertices[me.loops[li].vertex_index].co - o)
                uv[li].uv = (p[pl[0]] * s + ox, p[pl[1]] * s + oy)
        else:
            n = poly.normal; ax = max(range(3), key=lambda i: abs(n[i]))
            pl = [i for i in range(3) if i != ax]
            if ax != 2: pl = [pl[0], 2]                       # walls: v runs up
            for li in poly.loop_indices:
                p = me.vertices[me.loops[li].vertex_index].co
                uv[li].uv = (p[pl[0]] * s + ox, p[pl[1]] * s + oy)

def box(x, y, z, w, d, h, m, tilt=0, rot=0, rough=0):
    """An oriented box (centre, size), UV'd in its own frame. rough > 0 pushes its corners about (hewn rock)."""
    q = Q((0, 0, 1), rot) @ Q((0, 1, 0), tilt)
    corners = [(a, bb, c) for c in (-1, 1) for a, bb in [(-1, -1), (1, -1), (1, 1), (-1, 1)]]
    verts = []
    for a, bb, c in corners:
        j = V((random.uniform(-rough, rough), random.uniform(-rough, rough) * 1.5, random.uniform(-rough, rough))) if rough else V()
        verts.append(V((x, y, z)) + q @ (V((a * w * .5, bb * d * .5, c * h * .5)) + j))
    ob = geo('Cut', verts, [(3, 2, 1, 0), (4, 5, 6, 7)] + [(i, (i + 1) % 4, 4 + (i + 1) % 4, i + 4) for i in range(4)], m)
    uv_box(ob, (V((x, y, z)), q, (w, d, h)))
    return ob

def lathe(x, y, path, m, n=10):
    ob = tube([(x, y, z, r) for z, r in path], m, '', n)
    uv_box(ob)
    return ob

def stone(x, y, z, w, d, h, m, rot=0):
    """A hewn block: a box whose corners are pushed about and whose face is cut into a few facets, so a course of them
    reads as blasted rock and not as bricks."""
    ob = box(x, y, z, w, d, h, m, 0, rot, rough=min(w, h) * .09)
    bm = bmesh.new(); bm.from_mesh(ob.data)
    front = [f for f in bm.faces if f.normal.y < -.7]
    bmesh.ops.subdivide_edges(bm, edges=list({e for f in front for e in f.edges}), cuts=1, use_grid_fill=True)
    for v in bm.verts:
        if v.co.y < y - d * .3:
            v.co.y += random.uniform(-.07, .05); v.co.x += random.uniform(-.03, .03); v.co.z += random.uniform(-.03, .03)
    bm.to_mesh(ob.data); bm.free()
    uv_box(ob, (V((x, y, z)), Q((0, 0, 1), rot), (w, d, h)))
    return ob

models = []
_uvr = random.Random(77)
def done(label, bevel=.023, spacing=(7, 8), lod_ratio=.35, clip=None, lod=True):
    for part in parts:
        if not part.data.uv_layers: uv_box(part)   # tube()/ball() parts made directly with forge
    o = join(); parts.clear(); o.name = label; o.data.name = label
    if clip:   # keep a roughened piece inside its slot: (xmin, xmax, ymin, ymax, zmin, zmax) in Blender axes
        for v in o.data.vertices:
            v.co = V((min(max(v.co.x, clip[0]), clip[1]), min(max(v.co.y, clip[2]), clip[3]), min(max(v.co.z, clip[4]), clip[5])))
    if bevel:
        mod = o.modifiers.new('Hewn', 'BEVEL'); mod.width = bevel; mod.segments = 1; mod.use_clamp_overlap = False
        mod.harden_normals = True
    select(o)
    b.ops.object.mode_set(mode='EDIT'); b.ops.mesh.select_all(action='SELECT')
    b.ops.mesh.normals_make_consistent(inside=False)
    b.ops.object.mode_set(mode='OBJECT')
    o.location = (len(models) % 6 * spacing[0], len(models) // 6 * spacing[1], 0); models.append(o)
    if not lod: return o
    # Distance version: the same parts without bevels, collapsed to about a third of the faces.
    lod = o.copy(); lod.data = o.data.copy(); lod.name = label + '_LOD1'; lod.data.name = label + '_LOD1'
    sc.collection.objects.link(lod)
    for m in list(lod.modifiers): lod.modifiers.remove(m)
    if len(lod.data.polygons) > 600:    # only heavy pieces are collapsed; a box-built piece just loses its bevels
        dec = lod.modifiers.new('Far', 'DECIMATE'); dec.ratio = lod_ratio
    lod.hide_render = True
    return o

def apply_all():
    """Apply every modifier, so the FBX carries the bevelled and decimated meshes."""
    for ob in list(sc.objects):
        if ob.type != 'MESH' or not ob.modifiers: continue
        select(ob)
        for m in list(ob.modifiers): b.ops.object.modifier_apply(modifier=m.name)

def export(stem):
    apply_all()
    b.ops.object.select_all(action='SELECT')
    b.ops.wm.save_as_mainfile(filepath=os.path.join(_here, stem + '.blend'))
    b.ops.export_scene.fbx(filepath=os.path.join(_here, stem + '.fbx'), object_types={'MESH'}, bake_space_transform=True,
                           add_leaf_bones=False, bake_anim=False, apply_scale_options='FBX_SCALE_ALL')
    print('HD', stem, [(o.name, [round(v, 2) for v in o.dimensions], len(o.data.polygons)) for o in sc.objects if o.type == 'MESH'])

def review(path, center, scale, eye):
    """Eevee review sheet of the full-detail pieces with their textures."""
    sc.render.engine = 'BLENDER_EEVEE' if 'BLENDER_EEVEE' in [e.identifier for e in b.types.RenderSettings.bl_rna.properties['engine'].enum_items] else 'BLENDER_EEVEE_NEXT'
    sc.render.film_transparent = False
    w = b.data.worlds.new('W'); w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.03, .03, .035, 1)
    sc.world = w
    for e, rot, en in [((10, -10, 14), (.9, 0, .8), 4), ((-12, -6, 8), (1.1, 0, -1.0), 1.5)]:
        ld = b.data.lights.new('Key', 'SUN'); ld.energy = en
        lo = b.data.objects.new('Key', ld); lo.rotation_euler = rot; sc.collection.objects.link(lo)
    cam = b.data.cameras.new('Review'); cam.type = 'ORTHO'; cam.ortho_scale = scale
    obj = b.data.objects.new('Review', cam); sc.collection.objects.link(obj); sc.camera = obj
    obj.location = eye; obj.rotation_euler = (V(center) - obj.location).to_track_quat('-Z', 'Y').to_euler()
    sc.render.resolution_x = 1600; sc.render.resolution_y = 1000; sc.render.filepath = path
    b.ops.render.render(write_still=True)
