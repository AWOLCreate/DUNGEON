"""The hands are the player body's own (body.py). Builds both arms with their skeleton and writes Assets/Resources/FirstPerson/Arms.fbx.
blender -b -P build.py            (mesh, skin, UVs, blend, fbx)
The data is kept in the FBX file's own axes (y up, z forward, x = minus Unity's x) and the objects carry the inverse of the
exporter's axis change, so Unity gets identity rotation and scale 1 on the root."""
import bpy, sys, os
import numpy as np
from mathutils import Matrix, Vector
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
from armlib import *
import body as HAND
from bpy_extras.io_utils import axis_conversion
OUT = os.path.normpath(os.path.join(HERE, '..', '..', 'Assets', 'Resources', 'FirstPerson'))
SHOULDER_X, WRIST_Z = .18, .54

def unity(V, side):
    """right-arm millimetres -> Unity metres (side +1 right, -1 left)"""
    V = np.asarray(V, float) / 1000.0
    return np.stack([(V[..., 0] + SHOULDER_X) * side, V[..., 1], V[..., 2] + WRIST_Z], -1)

def fbx(U): U = np.array(U, float); U[..., 0] *= -1; return U

def seams(me, tags, V, arm):
    pass

def build(uv=True):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene; sc.unit_settings.scale_length = 1.0
    G = axis_conversion(to_forward='-Z', to_up='Y').to_4x4()
    old, arm, F, tags, Vo, V, V0 = HAND.pair(); names, W = weights(old, Vo, tags)      # the weights go with the points, so gloves made for the old hand bend as the skin does
    n = len(V)
    # Unity right arm is wound one way, the FBX mirror and the left arm's mirror each turn it over
    R = fbx(unity(V, 1)); L = fbx(unity(V, -1))
    a, b, c = R[F[:, 0]], R[F[:, 1]], R[F[:, 2]]
    out = np.cross(b - a, c - a); g = fbx(arm.grad(V[F].mean(1), 1)[1])
    FR = F if (out * g).sum() > 0 else F[:, ::-1]
    FL = FR[:, ::-1] + n
    me = bpy.data.meshes.new('Arms'); me.from_pydata(np.vstack([R, L]).tolist(), [], np.vstack([FR, FL]).tolist()); me.update(); me.shade_smooth()
    ob = bpy.data.objects.new('Arms', me); sc.collection.objects.link(ob)
    mat = bpy.data.materials.new('Skin'); me.materials.append(mat)
    # skeleton
    ad = bpy.data.armatures.new('Rig'); ao = bpy.data.objects.new('Rig', ad); sc.collection.objects.link(ao)
    ao.matrix_world = G.inverted()
    bpy.context.view_layer.objects.active = ao; ao.select_set(True)
    bpy.ops.object.mode_set(mode='EDIT')
    B = bones(arm)
    for pre, sd in (('Right', 1), ('Left', -1)):
        for nme, (h, t, up, par) in B.items():
            e = ad.edit_bones.new(pre + nme)
            e.head = Vector(fbx(unity(h, sd))); e.tail = Vector(fbx(unity(t, sd)))
            u = fbx(np.array(up, float) * np.array([sd, 1, 1]))
            e.align_roll(Vector(u).cross(e.tail - e.head))   # in Unity: bone Z runs along the limb, bone Y looks out of its back, +X turns = bending
            if par: e.parent = ad.edit_bones[pre + par]
            e.use_deform = not nme.endswith('Tip')
    bpy.ops.object.mode_set(mode='OBJECT')
    for off, pre in ((0, 'Right'), (n, 'Left')):
        for i, nme in enumerate(names):
            w = W[:, i]; nz = np.nonzero(w)[0]
            if nme.endswith('Tip'): continue
            vg = ob.vertex_groups.new(name=pre + nme)
            for k in nz: vg.add([int(k) + off], float(w[k]), 'REPLACE')
    ob.parent = ao; md = ob.modifiers.new('Rig', 'ARMATURE'); md.object = ao
    ob.matrix_world = G.inverted()
    if uv: unwrap(ob, F, FR, FL, V0, tags, old, n)
    import bmesh
    bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.triangulate(bm, faces=bm.faces, quad_method='SHORT_EDGE'); bm.to_mesh(me); bm.free()   # baked and exported with the same diagonals
    return arm, V, F, tags, ob, ao

def unwrap(ob, F, FR, FL, V, tags, arm, n):
    """One arm is cut and flattened, the other takes the same layout."""
    import bmesh
    me = ob.data
    if not me.uv_layers: me.uv_layers.new(name='UVMap')
    half = bpy.data.meshes.new('half'); half.from_pydata(V.tolist(), [], F.tolist()); half.uv_layers.new(name='UVMap')
    ho = bpy.data.objects.new('half', half); bpy.context.scene.collection.objects.link(ho)
    from uvcut import cut
    uv = cut(ho, V, F, tags, arm)            # (faces, 4, 2) in F's own corner order
    bpy.data.objects.remove(ho)
    data = np.zeros((len(me.loops), 2)); nf = len(F)
    same = (FR[0] == F[0]).all()
    r = uv if same else uv[:, ::-1]
    data[:nf * 4] = r.reshape(-1, 2); data[nf * 4:] = r[:, ::-1].reshape(-1, 2)
    me.uv_layers[0].data.foreach_set('uv', data.ravel())

def export(ob, ao, path):
    for o in bpy.context.scene.objects: o.select_set(o in (ob, ao))
    bpy.context.view_layer.objects.active = ao
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={'ARMATURE', 'MESH'}, apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL',
                             axis_forward='-Z', axis_up='Y', use_space_transform=True, bake_space_transform=False, add_leaf_bones=False, bake_anim=False,
                             primary_bone_axis='Z', secondary_bone_axis='Y', mesh_smooth_type='OFF', use_tspace=bool(ob.data.uv_layers), use_armature_deform_only=False, path_mode='STRIP')

if __name__ == '__main__':
    arm, V, F, tags, ob, ao = build(uv='nouv' not in sys.argv)
    os.makedirs(OUT, exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(HERE, 'Arms.blend'))
    export(ob, ao, os.path.join(OUT, 'Arms.fbx'))
    print('BUILT', len(V) * 2, 'verts', len(F) * 4, 'tris both arms')
