# Build queue item 5: fit a Pixal3D prop to the hand-built piece's slot, cut it to budget, make a distance LOD, export.
#   blender -b --factory-startup -P propfit.py -- <glb> <blend with the old piece> <Name> [tris] [lod tris] [yaw]
# The old piece (same name in Hollowdeep.blend or HollowProps.blend) gives the slot: the new mesh is turned to the
# quarter turn whose footprint best matches (or yaw degrees if given), scaled on each axis to the old bounds and set
# on the old pivot (floor centre), so the builder's layout and the import size checks do not change.
# Writes Art/PhaseX/Hollowdeep/Pixal3D/<Name>.fbx (objects <Name>, <Name>_LOD1), the textures
# Assets/Resources/World/Hollowdeep/Remade/<Name>_Base.png, _Mask.png (URP: metal R, occlusion G, smoothness A),
# _Normal.png, and a four-side review sheet Art/PhaseX/Hollowdeep/Pixal3D/<Name>_views.png (the back is Pixal3D's guess).
# Texture handling follows Art/Weapons/fit.py.
import bpy as b, os, sys, math
import numpy as np
from mathutils import Vector as V, Matrix

a = sys.argv[sys.argv.index('--') + 1:]
glb, blend, name = a[:3]
blend = os.path.abspath(blend)
tris = int(a[3]) if len(a) > 3 else 4000
lodtris = int(a[4]) if len(a) > 4 else 1000
yaw = a[5] if len(a) > 5 else ''
here = os.path.dirname(os.path.abspath(__file__))
root = os.path.abspath(os.path.join(here, '../../..'))
out = os.path.join(here, 'Pixal3D'); os.makedirs(out, exist_ok=True)
texout = os.path.join(root, 'Assets', 'Resources', 'World', 'Hollowdeep', 'Remade'); os.makedirs(texout, exist_ok=True)
TEX = 1024
b.ops.wm.read_factory_settings(use_empty=True)
sc = b.context.scene

with b.data.libraries.load(blend) as (src, dst):
    dst.objects = [n for n in src.objects if n == name]
if not dst.objects: raise SystemExit('FIT no %s in %s' % (name, blend))
old = dst.objects[0]; sc.collection.objects.link(old); old.name = name + "_Hand"; old.data.name = name + "_Hand"
old.location = (0, 0, 0); b.context.view_layer.update()
def box(o):
    m = o.matrix_world; P = np.array([tuple(m @ v.co) for v in o.data.vertices])
    return P.min(0), P.max(0)
olo, ohi = box(old)
osize = ohi - olo
print('FIT old', name, np.round(osize, 3), 'min', np.round(olo, 3))

b.ops.import_scene.gltf(filepath=glb)
meshes = [o for o in sc.objects if o.type == 'MESH' and o is not old]
b.ops.object.select_all(action='DESELECT')
for o in meshes: o.select_set(True)
b.context.view_layer.objects.active = meshes[0]
if len(meshes) > 1: b.ops.object.join()
new = b.context.view_layer.objects.active
b.ops.object.parent_clear(type='CLEAR_KEEP_TRANSFORM')
b.ops.object.transform_apply(location=True, rotation=True, scale=True)
for o in list(sc.objects):
    if o.type != 'MESH': b.data.objects.remove(o)
# glTF splits vertices along every UV seam, so the mesh is hundreds of loose charts; decimated as they are, the charts
# pull apart and the prop shows cracks (light shards). Weld them first (UVs are kept per face corner).
b.ops.object.select_all(action='DESELECT'); new.select_set(True); b.context.view_layer.objects.active = new
nv = len(new.data.vertices)
b.ops.object.mode_set(mode='EDIT'); b.ops.mesh.select_all(action='SELECT'); b.ops.mesh.remove_doubles(threshold=1e-5)
b.ops.object.mode_set(mode='OBJECT')
print('FIT welded %d -> %d vertices' % (nv, len(new.data.vertices)))

# straighten: Pixal3D poses the mesh as the reference camera saw it (three-quarter view from a little above), so the
# prop comes in yawed and tipped. The upright pose is the small rotation (tilt within 35 degrees) whose axis-aligned
# box is smallest: man-made props are box-like, and their box is smallest when they stand square.
def rot(rx, ry, rz):
    cx, sx, cy, sy, cz, sz = math.cos(rx), math.sin(rx), math.cos(ry), math.sin(ry), math.cos(rz), math.sin(rz)
    Rx = np.array([[1, 0, 0], [0, cx, -sx], [0, sx, cx]]); Ry = np.array([[cy, 0, sy], [0, 1, 0], [-sy, 0, cy]])
    Rz = np.array([[cz, -sz, 0], [sz, cz, 0], [0, 0, 1]])
    return Rz @ Ry @ Rx
Pall = np.array([tuple(v.co) for v in new.data.vertices])
Ps = Pall[np.random.default_rng(1).choice(len(Pall), min(4000, len(Pall)), replace=False)]
Ps = Ps - Ps.mean(0)
def vol(r):
    Q = Ps @ r.T; e = np.percentile(Q, 99.5, 0) - np.percentile(Q, .5, 0); return e[0] * e[1] * e[2]
best = (1e18, 0, 0, 0)
for rx in np.radians(np.arange(-35, 36, 5)):
    for ry in np.radians(np.arange(-35, 36, 5)):
        for rz in np.radians(np.arange(0, 90, 5)):
            v = vol(rot(rx, ry, rz))
            if v < best[0]: best = (v, rx, ry, rz)
for step in (1.5, .5):
    _, bx, by, bz = best
    for rx in bx + np.radians(np.arange(-4, 4.1, step)):
        for ry in by + np.radians(np.arange(-4, 4.1, step)):
            for rz in bz + np.radians(np.arange(-4, 4.1, step)):
                v = vol(rot(rx, ry, rz))
                if v < best[0]: best = (v, rx, ry, rz)
_, bx, by, bz = best
R = rot(bx, by, bz)
print('FIT straighten tilt x %.1f y %.1f, yaw %.1f degrees' % tuple(math.degrees(t) for t in (bx, by, bz)))
new.data.transform(Matrix([list(R[0]) + [0], list(R[1]) + [0], list(R[2]) + [0], [0, 0, 0, 1]]))
new.data.update()

# Per-prop corrections for shapes Pixal3D got wrong against the reference image.
# Pick: the smallest box leans the long handle; stand the handle (lower half of the mesh) upright on its own axis.
if name == 'Pick':
    # the generated handle is slightly bent: stand up the line from its foot to its middle (twice, as the bands move)
    for it in range(3):
        P = np.array([tuple(v.co) for v in new.data.vertices]); z = P[:, 2]
        foot = P[z < np.percentile(z, 6)].mean(0); midb = P[(z > np.percentile(z, 45)) & (z < np.percentile(z, 55))].mean(0)
        ax = midb - foot; ax = ax / np.linalg.norm(ax)
        q = V(tuple(ax)).rotation_difference(V((0, 0, 1)))
        new.data.transform(q.to_matrix().to_4x4()); new.data.update()
        print('FIT pick handle stood upright (was %.1f degrees off vertical)' % math.degrees(math.acos(min(1, ax[2]))))
# LeverArm: came out as two thin parallel plates instead of one bar; keep the fuller plate and square it into a bar.
if name == 'LeverArm':
    P = np.array([tuple(v.co) for v in new.data.vertices]); lo_, hi_ = P.min(0), P.max(0); ext = hi_ - lo_
    d = int(np.argmax(ext[:2])); w = int(1 - d); mid = (lo_[d] + hi_[d]) / 2
    side = (P[:, d] < mid).sum() >= (P[:, d] >= mid).sum()
    import bmesh
    bm = bmesh.new(); bm.from_mesh(new.data)
    drop = [f for f in bm.faces if all(((v.co[d] < mid) != side) for v in f.verts)]
    bmesh.ops.delete(bm, geom=drop, context='FACES'); bm.to_mesh(new.data); bm.free()
    P = np.array([tuple(v.co) for v in new.data.vertices]); c = (P.min(0) + P.max(0)) / 2; e = P.max(0) - P.min(0)
    k = e[w] / max(e[d], 1e-4)
    m = Matrix.Identity(4); m[d][d] = k
    new.data.transform(Matrix.Translation(V(tuple(c))) @ m @ Matrix.Translation(-V(tuple(c)))); new.data.update()
    print('FIT lever arm: kept one plate, %.3f deep squared to %.3f' % (e[d], e[w]))
# quarter turn: the one whose footprint aspect is nearest the old piece's (ties keep the generated facing)
nlo, nhi = box(new); ns = nhi - nlo
if yaw: turn = math.radians(float(yaw))
else:
    oa = osize[0] / max(osize[1], 1e-3); na = ns[0] / max(ns[1], 1e-3)
    turn = 0 if abs(math.log(na / oa)) <= abs(math.log((1 / na) / oa)) + .05 else math.pi / 2
new.data.transform(Matrix.Rotation(turn, 4, 'Z'))
nlo, nhi = box(new); ns = nhi - nlo
s = np.where(ns > 1e-4, osize / np.maximum(ns, 1e-4), 1)
# Structural pieces fill their slot exactly (the import checks the pier and gate to 6 cm; struts span the tunnel,
# the cage, scaffold and ladder carry the player). Everything else keeps the proportions it was designed with: one
# scale that fits it inside the slot, each axis allowed at most 15% more toward the slot, centred on the footprint.
EXACT = {'Pier', 'Seal', 'Strut', 'LiftCage', 'Scaffold', 'Ladder'}
if name not in EXACT:
    u = float(s.min()); s = np.minimum(s, u * 1.15)
print('FIT turn %.0f scale %s (%s)' % (math.degrees(turn), np.round(s, 3), 'exact slot' if name in EXACT else 'proportions kept'))
new.data.transform(Matrix.Translation(-V(nlo)))
new.data.transform(Matrix.Diagonal(V(tuple(s))).to_4x4())
fitted = ns * s
place = np.array(olo, dtype=float); place[:2] = (olo[:2] + ohi[:2]) / 2 - fitted[:2] / 2
new.data.transform(Matrix.Translation(V(tuple(place))))
new.data.update()

# textures: glTF metallicRoughness (G rough, B metal) -> URP mask (R metal, G occlusion, A smoothness)
mat = new.data.materials[0] if new.data.materials else None
imgs = {}
if mat and mat.use_nodes:
    bsdf = next((n for n in mat.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'), None)
    def src(sock):
        if not sock.is_linked: return None
        n = sock.links[0].from_node
        while n.type != 'TEX_IMAGE' and n.inputs and any(i.is_linked for i in n.inputs):
            n = next(i for i in n.inputs if i.is_linked).links[0].from_node
        return n.image if n.type == 'TEX_IMAGE' else None
    if bsdf:
        imgs['base'] = src(bsdf.inputs['Base Color'])
        imgs['mr'] = src(bsdf.inputs['Metallic']) or src(bsdf.inputs['Roughness'])
        imgs['normal'] = src(bsdf.inputs['Normal'])
    occ = next((n for n in mat.node_tree.nodes if n.type == 'GROUP' and 'glTF' in (n.node_tree.name if n.node_tree else '')), None)
    if occ and occ.inputs and occ.inputs[0].is_linked: imgs['occ'] = src(occ.inputs[0])
print('FIT textures', {k: (v.name if v else None) for k, v in imgs.items()})
def pixels(img):
    if img is None: return None
    img = img.copy(); img.scale(TEX, TEX)
    return np.array(img.pixels[:], dtype=np.float32).reshape(TEX, TEX, 4)
def save(arr, fn, colour):
    im = b.data.images.new(fn, TEX, TEX, alpha=True)
    im.colorspace_settings.name = 'sRGB' if colour else 'Non-Color'
    im.pixels[:] = arr.ravel(); im.filepath_raw = os.path.join(texout, fn + '.png'); im.file_format = 'PNG'; im.save()
base = pixels(imgs.get('base'))
if base is not None: save(base, name + '_Base', True)
mr = pixels(imgs.get('mr')); oc = pixels(imgs.get('occ'))
mask = np.zeros((TEX, TEX, 4), np.float32)
mask[..., 0] = mr[..., 2] if mr is not None else 0
mask[..., 1] = oc[..., 0] if oc is not None else 1
mask[..., 3] = 1 - (mr[..., 1] if mr is not None else .6)
save(mask, name + '_Mask', False)
nm = pixels(imgs.get('normal'))
if nm is not None: save(nm, name + '_Normal', False)

# budget and distance LOD
# The full Pixal3D mesh (about 200k faces) is kept as `high`. LOD0 is cut from it, then checked: its silhouette from
# sixteen directions must cover the same pixels as the full mesh (IoU, 256 px masks); if it does not, the budget grows
# (x1.5, up to CAP). Hard edges are kept sharp (smooth by angle + weighted normals) so flat panels stay flat and
# curves stay round instead of the faceted, crystal look of an all-smooth or all-flat decimated mesh. Then the
# full mesh's surface (its own normal map included) and colour are baked onto LOD0 so the cut detail comes back.
CAP = 12000; IOU = .965
def cut(o, target, keepuv=False):
    # the copies get new UVs afterwards. Dropping Pixal3D's atlas lets the decimator merge across its charts; on some
    # props (the bunks' thin posts) the chart seams are what hold the shape, so both ways are tried and scored.
    if not keepuv:
        while o.data.uv_layers: o.data.uv_layers.remove(o.data.uv_layers[0])
    # crumbs: loose pieces under 2% of the prop's size (straw, grit) cannot collapse below a few triangles each, so
    # thousands of them stall the cut; they are dropped from the cut meshes and come back as baked surface detail
    import bmesh
    bm = bmesh.new(); bm.from_mesh(o.data); bm.faces.ensure_lookup_table(); seen = set(); drop = []
    lim = float(np.linalg.norm(osize)) * .02
    for f0 in bm.faces:
        if f0.index in seen: continue
        comp = []; stack = [f0]; seen.add(f0.index)
        while stack:
            f = stack.pop(); comp.append(f)
            for e in f.edges:
                for g in e.link_faces:
                    if g.index not in seen: seen.add(g.index); stack.append(g)
        if len(comp) < 400:
            P = np.array([tuple(v.co) for f in comp for v in f.verts])
            if np.linalg.norm(P.max(0) - P.min(0)) < lim: drop.extend(comp)
    if drop:
        bmesh.ops.delete(bm, geom=drop, context='FACES'); bm.to_mesh(o.data)
        print('FIT %s: dropped %d crumb faces' % (o.name, len(drop)))
    bm.free()
    b.ops.object.select_all(action='DESELECT'); o.select_set(True); b.context.view_layer.objects.active = o
    b.ops.object.mode_set(mode='EDIT'); b.ops.mesh.select_all(action='SELECT'); b.ops.mesh.quads_convert_to_tris()
    b.ops.object.mode_set(mode='OBJECT')
    # in halving steps: one deep collapse (ratio ~0.02) can stall and drop whole thin parts (the bunks lost a deck)
    n = len(o.data.polygons)
    for _ in range(12):
        if n <= target * 1.02: break
        d = o.modifiers.new('cut', 'DECIMATE'); d.ratio = max(target / n, .5); d.use_collapse_triangulate = True
        b.ops.object.modifier_apply(modifier='cut')
        m = len(o.data.polygons)
        if m >= n * .98: break
        n = m
    if len(o.data.polygons) > target * 1.3:
        # stalled (masses of tiny loose shells, like the bunks' straw): rebuild the surface as one closed skin, then cut
        r = o.modifiers.new('skin', 'REMESH'); r.mode = 'VOXEL'; r.voxel_size = float(np.linalg.norm(osize)) / 260; r.use_smooth_shade = True
        b.ops.object.modifier_apply(modifier='skin')
        print('FIT %s: decimation stalled, voxel remesh to %d faces' % (o.name, len(o.data.polygons)))
        b.ops.object.mode_set(mode='EDIT'); b.ops.mesh.select_all(action='SELECT'); b.ops.mesh.quads_convert_to_tris(); b.ops.object.mode_set(mode='OBJECT')
        n = len(o.data.polygons)
        for _ in range(14):
            if n <= target * 1.02: break
            d = o.modifiers.new('cut', 'DECIMATE'); d.ratio = max(target / n, .5); d.use_collapse_triangulate = True
            b.ops.object.modifier_apply(modifier='cut'); n = len(o.data.polygons)
    return len(o.data.polygons)
def shade(o):
    b.ops.object.select_all(action='DESELECT'); o.select_set(True); b.context.view_layer.objects.active = o
    mode = os.environ.get('HD_SHADE', 'wn')
    if mode == 'flat': b.ops.object.shade_flat()
    elif mode == 'smooth': b.ops.object.shade_smooth()
    else:
        b.ops.object.shade_smooth_by_angle(angle=math.radians(40), keep_sharp_edges=True)
        if mode == 'wn':
            w = o.modifiers.new('wn', 'WEIGHTED_NORMAL'); w.keep_sharp = True; w.weight = 50
            b.ops.object.modifier_apply(modifier='wn')
    for v in o.data.vertices:   # decimation can push a few vertices out past the slot
        v.co = V(tuple(np.clip(np.array(v.co), olo, ohi)))
faces0 = len(new.data.polygons)
high = new.copy(); high.data = new.data.copy(); high.name = name + '_High'; sc.collection.objects.link(high)
for p in high.data.polygons: p.use_smooth = True
old.hide_render = True
mcam = b.data.objects.new('mcam', b.data.cameras.new('mcam')); sc.collection.objects.link(mcam); mcam.data.type = 'ORTHO'
def masks(o):
    keep = sc.camera; sc.camera = mcam
    sc.render.engine = 'BLENDER_WORKBENCH'; sc.display.shading.light = 'FLAT'; sc.display.shading.color_type = 'SINGLE'
    sc.display.shading.single_color = (1, 1, 1); sc.render.film_transparent = True
    sc.render.resolution_x = sc.render.resolution_y = 256
    hlo, hhi = box(high); c = V(((hlo + hhi) / 2).tolist()); mcam.data.ortho_scale = float(np.linalg.norm(hhi - hlo)) * 1.05
    shown = {x: x.hide_render for x in sc.objects}
    for x in sc.objects: x.hide_render = x is not o
    out_ = []
    for el in (.15, .8):
        for k in range(8):
            az = k * math.pi / 4; d = V((math.cos(az), math.sin(az), el)).normalized()
            mcam.location = c + d * 30; mcam.rotation_euler = (-d).to_track_quat('-Z', 'Y').to_euler()
            fn = os.path.join(out, '_m_%s.png' % name); sc.render.filepath = fn; b.ops.render.render(write_still=True)
            im = b.data.images.load(fn); a_ = np.array(im.pixels[:], dtype=np.float32).reshape(256, 256, 4)[..., 3] > .5
            b.data.images.remove(im); os.remove(fn); out_.append(a_)
    for x, h in shown.items(): x.hide_render = h
    sc.render.film_transparent = False; sc.camera = keep
    return out_
H = masks(high)
def iou(o):
    L = masks(o); r = [np.logical_and(a_, b_).sum() / max(np.logical_or(a_, b_).sum(), 1) for a_, b_ in zip(H, L)]
    if os.environ.get('HD_DEBUGMASK'):
        k = int(np.argmin(r)); img = np.zeros((256, 256, 4), np.float32); img[..., 3] = 1
        img[..., 0] = H[k] & ~L[k]; img[..., 1] = H[k] & L[k]; img[..., 2] = L[k] & ~H[k]
        im = b.data.images.new('dbg', 256, 256, alpha=True); im.pixels[:] = img.ravel()
        im.filepath_raw = os.path.join(out, '_dbg_%s_%d_view%d.png' % (name, len(o.data.polygons), k)); im.file_format = 'PNG'; im.save()
    return min(r), float(np.mean(r))
budget = tris
def attempt(target):
    best_ = None
    for keepuv in (False, True):
        t_ = high.copy(); t_.data = high.data.copy(); sc.collection.objects.link(t_)
        n_ = cut(t_, target, keepuv); shade(t_); w_, m_ = iou(t_)
        ok_ = n_ <= target * 1.1
        print('FIT   %s seams: %d tris, worst %.3f mean %.3f' % ('kept' if keepuv else 'dropped', n_, w_, m_))
        if best_ is None or (ok_, w_) > (best_[4], best_[2]):
            if best_: b.data.objects.remove(best_[0])
            best_ = (t_, n_, w_, m_, ok_)
        else: b.data.objects.remove(t_)
        if ok_ and w_ >= IOU: break
    return best_
while True:
    trial, t0, worst, mean, _ = attempt(budget); trial.name = name + '_Try'
    print('FIT silhouette budget %d -> %d tris: worst view IoU %.3f, mean %.3f' % (budget, t0, worst, mean))
    if worst >= IOU or budget >= CAP: break
    b.data.objects.remove(trial); budget = min(CAP, int(budget * 1.5))
b.data.objects.remove(new); new = trial; new.name = name; new.data.name = name
# fresh UVs: decimation scrambles Pixal3D's atlas of tiny charts (textures came out as light shards), so LOD0 is
# unwrapped again (large angle-based islands) and everything is baked from the full mesh onto that layout.
# The distance LOD is cut from LOD0, so it keeps the same layout and shares the textures.
b.ops.object.select_all(action='DESELECT'); new.select_set(True); b.context.view_layer.objects.active = new
while new.data.uv_layers: new.data.uv_layers.remove(new.data.uv_layers[0])
new.data.uv_layers.new(name='UVMap')
b.ops.object.mode_set(mode='EDIT'); b.ops.mesh.select_all(action='SELECT')
b.ops.uv.smart_project(angle_limit=math.radians(60), island_margin=.004, area_weight=0, correct_aspect=True, scale_to_bounds=False)
b.ops.uv.pack_islands(margin=.004, rotate=True)
b.ops.object.mode_set(mode='OBJECT')
lodtris = max(lodtris, budget // 4)
# the distance LOD is seen small, so a looser match (IoU 0.88) is enough, but it must keep the prop's shape
while True:
    # cut from the full mesh (cutting LOD0 stalls on its UV seams), then take LOD0's UV layout by nearest surface
    lod, t1, _, _, _ = attempt(lodtris)
    while lod.data.uv_layers: lod.data.uv_layers.remove(lod.data.uv_layers[0])
    lod.data.uv_layers.new(name='UVMap')
    b.ops.object.select_all(action='DESELECT'); lod.select_set(True); b.context.view_layer.objects.active = lod
    dt = lod.modifiers.new('uv', 'DATA_TRANSFER'); dt.object = new; dt.use_loop_data = True; dt.data_types_loops = {'UV'}
    dt.loop_mapping = 'POLYINTERP_NEAREST'; b.ops.object.modifier_apply(modifier='uv')
    lw, lm = iou(lod)
    print('FIT distance LOD budget %d: worst view IoU %.3f' % (lodtris, lw))
    if lw >= .88 or lodtris >= budget // 2: break
    b.data.objects.remove(lod); lodtris = min(budget // 2, int(lodtris * 1.5))
if lw < .8:
    # no cut keeps the shape (the bunks' thin posts vanish below LOD0's count): the distance LOD is LOD0 itself
    b.data.objects.remove(lod); lod = new.copy(); lod.data = new.data.copy(); sc.collection.objects.link(lod)
    t1 = len(lod.data.polygons); lw, lm = worst, mean
    print('FIT distance LOD: no cut keeps the shape, using LOD0 (%d tris)' % t1)
lod.name = name + '_LOD1'; lod.data.name = name + '_LOD1'
print('FIT LOD1 %d tris: worst view IoU %.3f, mean %.3f' % (t1, lw, lm))

# bake the full mesh onto LOD0: tangent-space normals (geometry + its normal map) and base colour
sc.render.engine = 'CYCLES'; sc.cycles.device = 'CPU'; sc.cycles.samples = 1
bk = b.data.materials.new('bake'); bk.use_nodes = True
tn = bk.node_tree.nodes.new('ShaderNodeTexImage')
new.data.materials.clear(); new.data.materials.append(bk)
diag = float(np.linalg.norm(osize))
def bake(kind, fn, colour, save_=True):
    img = b.data.images.new(fn, TEX, TEX, alpha=False); img.colorspace_settings.name = 'sRGB' if colour else 'Non-Color'
    tn.image = img; bk.node_tree.nodes.active = tn
    b.ops.object.select_all(action='DESELECT'); high.select_set(True); new.select_set(True); b.context.view_layer.objects.active = new
    b.ops.object.bake(type=kind, use_selected_to_active=True, cage_extrusion=diag * .01, max_ray_distance=diag * .03, margin=8)
    if save_: img.filepath_raw = os.path.join(texout, fn + '.png'); img.file_format = 'PNG'; img.save()
    return np.array(img.pixels[:], dtype=np.float32).reshape(TEX, TEX, 4)
# colour, metal, roughness and occlusion go through an emission shader, so the bake is the texture value itself
# (a DIFFUSE colour bake would come out multiplied by 1 - metallic)
hm = high.data.materials[0] if high.data.materials else None
def emit_bake(sock_out, fn, colour, save_=True):
    if hm is None or sock_out is None: return None
    nt = hm.node_tree; outn = next(n for n in nt.nodes if n.type == 'OUTPUT_MATERIAL')
    keep = outn.inputs['Surface'].links[0].from_socket if outn.inputs['Surface'].is_linked else None
    em = nt.nodes.new('ShaderNodeEmission'); nt.links.new(sock_out, em.inputs['Color']); nt.links.new(em.outputs[0], outn.inputs['Surface'])
    r = bake('EMIT', fn, colour, save_)
    nt.nodes.remove(em)
    if keep: nt.links.new(keep, outn.inputs['Surface'])
    return r
def feed(name_):
    if hm is None: return None
    bs_ = next((n for n in hm.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'), None)
    i = bs_.inputs[name_] if bs_ else None
    return i.links[0].from_socket if i is not None and i.is_linked else None
if feed('Base Color') is not None: emit_bake(feed('Base Color'), name + '_Base', True)
met = emit_bake(feed('Metallic'), name + '_Met', False, False); rgh = emit_bake(feed('Roughness'), name + '_Rgh', False, False)
occsock = None
if hm is not None:
    og = next((n for n in hm.node_tree.nodes if n.type == 'GROUP' and 'glTF' in (n.node_tree.name if n.node_tree else '')), None)
    if og and og.inputs and og.inputs[0].is_linked: occsock = og.inputs[0].links[0].from_socket
occ_ = emit_bake(occsock, name + '_Occ', False, False)
mask = np.zeros((TEX, TEX, 4), np.float32)
mask[..., 0] = met[..., 0] if met is not None else 0
mask[..., 1] = occ_[..., 0] if occ_ is not None else 1
mask[..., 3] = 1 - (rgh[..., 0] if rgh is not None else .6)
save(mask, name + '_Mask', False)
sc.render.bake.use_selected_to_active = True
bake('NORMAL', name + '_Normal', False)
lo, hi = box(new)
print('FIT tris %d -> LOD0 %d, LOD1 %d; size %s min %s' % (faces0, len(new.data.polygons), t1, np.round(hi - lo, 3), np.round(lo, 3)))
print('FIT check %s LOD0 %d worst %.3f mean %.3f LOD1 %d worst %.3f' % (name, len(new.data.polygons), worst, mean, t1, lw))
# check sheet: the reference image, the full Pixal3D mesh, and LOD0 with its baked maps, lit the same, three-quarter view
def check():
    lm = b.data.materials.new('baked'); lm.use_nodes = True; nt = lm.node_tree; bs = nt.nodes['Principled BSDF']
    def tex(fn, colour):
        f = os.path.join(texout, fn + '.png')
        if not os.path.exists(f): return None
        t = nt.nodes.new('ShaderNodeTexImage'); t.image = b.data.images.load(f); t.image.colorspace_settings.name = 'sRGB' if colour else 'Non-Color'; return t
    t = tex(name + '_Base', True); basenode = t
    if t: nt.links.new(t.outputs[0], bs.inputs['Base Color'])
    t = tex(name + '_Normal', False)
    if t:
        nm_ = nt.nodes.new('ShaderNodeNormalMap'); nt.links.new(t.outputs[0], nm_.inputs['Color']); nt.links.new(nm_.outputs[0], bs.inputs['Normal'])
    t = tex(name + '_Mask', False)
    if t:
        sp = nt.nodes.new('ShaderNodeSeparateColor'); nt.links.new(t.outputs[0], sp.inputs[0]); nt.links.new(sp.outputs[0], bs.inputs['Metallic'])
        inv = nt.nodes.new('ShaderNodeMath'); inv.operation = 'SUBTRACT'; inv.inputs[0].default_value = 1
        nt.links.new(t.outputs[1], inv.inputs[1]); nt.links.new(inv.outputs[0], bs.inputs['Roughness'])
    low = new.copy(); low.data = new.data.copy(); sc.collection.objects.link(low); low.data.materials.clear(); low.data.materials.append(lm)
    shown = {x: x.hide_render for x in sc.objects}
    sc.render.engine = 'BLENDER_EEVEE'; sc.render.resolution_x = sc.render.resolution_y = 512; sc.render.film_transparent = False
    w = b.data.worlds.new('cw'); w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.32, .32, .34, 1); w.node_tree.nodes['Background'].inputs[1].default_value = .8; sc.world = w
    sun = b.data.objects.new('sun', b.data.lights.new('sun', 'SUN')); sun.data.energy = 3.5; sun.rotation_euler = (math.radians(50), 0, math.radians(30)); sc.collection.objects.link(sun)
    cm = b.data.objects.new('ccam', b.data.cameras.new('ccam')); sc.collection.objects.link(cm); sc.camera = cm; cm.data.type = 'ORTHO'
    hlo, hhi = box(high); c = V(((hlo + hhi) / 2).tolist()); cm.data.ortho_scale = float(max(hhi - hlo)) * 1.25
    d = V((.75, -1, .55)).normalized(); cm.location = c + d * 30; cm.rotation_euler = (-d).to_track_quat('-Z', 'Y').to_euler()
    tiles = []
    nolink = [l for l in nt.links if l.to_socket == bs.inputs['Normal']]
    for o, flat in ((high, False), (low, True), (low, False)):
        for x in sc.objects: x.hide_render = x.type == 'MESH' and x is not o
        if o is low and flat:
            for l in nolink: nt.links.remove(l)
        elif o is low and nolink: nt.links.new(nm_.outputs[0], bs.inputs['Normal'])
        fn = os.path.join(out, '_c_%s.png' % name); sc.render.filepath = fn; b.ops.render.render(write_still=True)
        im = b.data.images.load(fn); tiles.append(np.array(im.pixels[:], dtype=np.float32).reshape(512, 512, 4)); b.data.images.remove(im); os.remove(fn)
    ref = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(glb))), 'ref', name + '.png')
    if os.path.exists(ref):
        im = b.data.images.load(ref); im.scale(512, 512); tiles.insert(0, np.array(im.pixels[:], dtype=np.float32).reshape(512, 512, 4)); b.data.images.remove(im)
    sheet = np.concatenate(tiles, axis=1); im = b.data.images.new(name + '_check', sheet.shape[1], 512, alpha=True); im.pixels[:] = sheet.ravel()
    im.filepath_raw = os.path.join(out, name + '_check.png'); im.file_format = 'PNG'; im.save()
    for x, h in shown.items(): x.hide_render = h
    b.data.objects.remove(low); b.data.objects.remove(sun); b.data.objects.remove(cm)
    if basenode: nt.nodes.active = basenode
    return lm
lm = check()
high.hide_render = True
new.data.materials.clear(); new.data.materials.append(lm)   # the review sheet shows the baked maps
# review: front, right, back (the guessed side), left, beside the old piece
lod.hide_render = True; old.hide_render = False
old.location = (osize[0] * 1.6 + 1, 0, 0)
sc.render.engine = 'BLENDER_WORKBENCH'; sc.display.shading.light = 'STUDIO'; sc.display.shading.color_type = 'TEXTURE'
w = b.data.worlds.new('w'); sc.world = w; w.color = (.18, .18, .19)
sc.render.resolution_x, sc.render.resolution_y = 640, 640
cam = b.data.objects.new('cam', b.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam
cam.data.type = 'ORTHO'
strip = []
mid = V(((lo + hi) / 2).tolist())
for tag, d in [('front', (0, -1, .35)), ('right', (1, 0, .35)), ('back', (0, 1, .35)), ('left', (-1, 0, .35))]:
    old.hide_render = True
    cam.data.ortho_scale = float(max(hi - lo)) * 1.35
    d = V(d).normalized(); cam.location = mid + d * 20; cam.rotation_euler = (-d).to_track_quat('-Z', 'Y').to_euler()
    fn = os.path.join(out, '_%s_%s.png' % (name, tag)); sc.render.filepath = fn; b.ops.render.render(write_still=True)
    im = b.data.images.load(fn); strip.append(np.array(im.pixels[:], dtype=np.float32).reshape(640, 640, 4)); b.data.images.remove(im); os.remove(fn)
sheet = np.concatenate(strip, axis=1)
im = b.data.images.new(name + '_views', sheet.shape[1], sheet.shape[0], alpha=True); im.pixels[:] = sheet.ravel()
im.filepath_raw = os.path.join(out, name + '_views.png'); im.file_format = 'PNG'; im.save()

b.data.objects.remove(high)
for o in sc.objects: o.select_set(o in (new, lod))
for o in (new, lod): o.data.materials.clear()
m = b.data.materials.new('Remade_' + name); new.data.materials.append(m); lod.data.materials.append(m)
b.ops.export_scene.fbx(filepath=os.path.join(out, name + '.fbx'), use_selection=True, object_types={'MESH'},
                       bake_space_transform=True, add_leaf_bones=False, bake_anim=False,
                       apply_scale_options='FBX_SCALE_ALL', mesh_smooth_type='OFF', path_mode='STRIP')
print('FIT wrote', os.path.join(out, name + '.fbx'))
