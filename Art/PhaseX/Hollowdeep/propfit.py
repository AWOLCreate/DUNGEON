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

# quarter turn: the one whose footprint aspect is nearest the old piece's (ties keep the generated facing)
nlo, nhi = box(new); ns = nhi - nlo
if yaw: turn = math.radians(float(yaw))
else:
    oa = osize[0] / max(osize[1], 1e-3); na = ns[0] / max(ns[1], 1e-3)
    turn = 0 if abs(math.log(na / oa)) <= abs(math.log((1 / na) / oa)) + .05 else math.pi / 2
new.data.transform(Matrix.Rotation(turn, 4, 'Z'))
nlo, nhi = box(new); ns = nhi - nlo
s = np.where(ns > 1e-4, osize / np.maximum(ns, 1e-4), 1)
print('FIT turn %.0f scale %s (uniform would be %.3f)' % (math.degrees(turn), np.round(s, 3), s[2]))
new.data.transform(Matrix.Translation(-V(nlo)))
new.data.transform(Matrix.Diagonal(V(tuple(s))).to_4x4())
new.data.transform(Matrix.Translation(V(olo)))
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
def cut(o, target):
    b.ops.object.select_all(action='DESELECT'); o.select_set(True); b.context.view_layer.objects.active = o
    b.ops.object.mode_set(mode='EDIT'); b.ops.mesh.select_all(action='SELECT'); b.ops.mesh.quads_convert_to_tris()
    b.ops.object.mode_set(mode='OBJECT')
    n = len(o.data.polygons)
    if n > target:
        d = o.modifiers.new('cut', 'DECIMATE'); d.ratio = target / n; d.use_collapse_triangulate = True
        b.ops.object.modifier_apply(modifier='cut')
    return len(o.data.polygons)
faces0 = len(new.data.polygons)
new.name = name; new.data.name = name
lod = new.copy(); lod.data = new.data.copy(); lod.name = name + '_LOD1'; lod.data.name = name + '_LOD1'
sc.collection.objects.link(lod)
t0 = cut(new, tris); t1 = cut(lod, lodtris)
for o in (new, lod):
    for p in o.data.polygons: p.use_smooth = True
    # decimation can push a few vertices out past the slot: keep both meshes inside the hand-built piece's box
    for v in o.data.vertices:
        v.co = V(tuple(np.clip(np.array(v.co), olo, ohi)))
lo, hi = box(new)
print('FIT tris %d -> LOD0 %d, LOD1 %d; size %s min %s' % (faces0, t0, t1, np.round(hi - lo, 3), np.round(lo, 3)))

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

for o in sc.objects: o.select_set(o in (new, lod))
for o in (new, lod): o.data.materials.clear()
m = b.data.materials.new('Remade_' + name); new.data.materials.append(m); lod.data.materials.append(m)
b.ops.export_scene.fbx(filepath=os.path.join(out, name + '.fbx'), use_selection=True, object_types={'MESH'},
                       bake_space_transform=True, add_leaf_bones=False, bake_anim=False,
                       apply_scale_options='FBX_SCALE_ALL', mesh_smooth_type='FACE', path_mode='STRIP')
print('FIT wrote', os.path.join(out, name + '.fbx'))
