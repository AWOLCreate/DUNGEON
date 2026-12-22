# The Blender step: his body from export.py's file, his bones, and every clip of acts.py, out as one FBX.
#   python3 model.py <body.npz> <out.fbx>        (needs the bpy module)
import bpy, sys, os, json, math, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from mathutils import Matrix, Quaternion, Vector


def levels(obs, about, z, link):
    # Every sheet a mesh of its own (the game shows a hide by itself while it is still coming out of the stone), each once more for further off and once more for
    # far away, thinned where it is flattest; and of the hide, at every distance, the faces that are molten a second time. Named as Unity wants its levels named.
    from scipy.spatial import cKDTree
    made = []
    for o, m in zip(obs, about['meshes']):
        me = o.data; n = len(me.vertices); v0 = np.empty(n * 3, np.float32); me.vertices.foreach_get('co', v0); q0 = np.empty(n * 3, np.float32); me.vertex_normals.foreach_get('vector', q0); cn = np.empty(len(me.loops) * 3, np.float32); me.corner_normals.foreach_get('vector', cn); li = np.empty(len(me.loops), np.int32); me.loops.foreach_get('vertex_index', li); nn = np.zeros((n, 3)); np.add.at(nn, li, cn.reshape(-1, 3)); nn /= np.maximum(np.linalg.norm(nn, axis=1, keepdims=True), 1e-9); tree = cKDTree(v0.reshape(-1, 3))
        for i, share in enumerate(about['split']):
            if not i: c = o
            else:
                c = o.copy(); c.data = me.copy(); link(c); t = c.modifiers.new('Thin', 'DECIMATE'); t.decimate_type = 'COLLAPSE'; t.ratio = share; t.use_collapse_triangulate = True; bpy.ops.object.select_all(action='DESELECT'); c.select_set(True); bpy.context.view_layer.objects.active = c; bpy.ops.object.modifier_apply(modifier='Thin'); d = c.data; k = len(d.vertices); v = np.empty(k * 3, np.float32); d.vertices.foreach_get('co', v); w = nn[tree.query(v.reshape(-1, 3), 3)[1]].mean(1); own = np.empty(k * 3, np.float32); d.vertex_normals.foreach_get('vector', own); own = own.reshape(-1, 3); w = np.where(((w * own).sum(1) < .2)[:, None], own, w); d.shade_smooth(); d.normals_split_custom_set_from_vertices((w / np.maximum(np.linalg.norm(w, axis=1, keepdims=True), 1e-9)).tolist())
            c.name = c.data.name = f"{m['name']}_LOD{i}"; made.append(c)
            if about.get('lava') == m['sheet']:
                # A face is molten when any of the picture under it is.
                h = z['heat'] > .02; S = np.pad(np.cumsum(np.cumsum(h, 0, dtype=np.int64), 1), ((1, 0), (1, 0))); N = h.shape[0]; d = c.data; uv = np.empty(len(d.loops) * 2, np.float32); d.uv_layers[0].data.foreach_get('uv', uv); uv = uv.reshape(-1, 2) * (1, -1) + (0, 1); st = np.empty(len(d.polygons), np.int32); d.polygons.foreach_get('loop_start', st); lo = np.floor(np.minimum.reduceat(uv, st) * N).astype(int).clip(0, N - 1); hi = (np.floor(np.maximum.reduceat(uv, st) * N).astype(int) + 1).clip(1, N); hot = S[hi[:, 1], hi[:, 0]] - S[lo[:, 1], hi[:, 0]] - S[hi[:, 1], lo[:, 0]] + S[lo[:, 1], lo[:, 0]] > 0
                import bmesh
                e = c.copy(); e.data = d.copy(); link(e); kn = np.empty(len(d.loops) * 3, np.float32); d.corner_normals.foreach_get('vector', kn); lv = np.empty(len(d.loops), np.int32); d.loops.foreach_get('vertex_index', lv); vn = np.zeros((len(d.vertices), 3)); vn[lv] = kn.reshape(-1, 3); b = bmesh.new(); b.from_mesh(e.data); b.faces.ensure_lookup_table(); tag = b.verts.layers.int.new('was'); [vt.__setitem__(tag, vt.index) for vt in b.verts]; bmesh.ops.delete(b, geom=[b.faces[j] for j in np.flatnonzero(~hot)], context='FACES'); was = [vt[tag] for vt in b.verts]; b.verts.layers.int.remove(tag); b.to_mesh(e.data); b.free(); e.data.shade_smooth(); e.data.normals_split_custom_set_from_vertices(vn[was].tolist()); e.data.materials.clear(); e.data.materials.append(bpy.data.materials.get('Lava') or bpy.data.materials.new('Lava')); e.name = e.data.name = f'Lava_LOD{i}'; made.append(e)
    print(', '.join(f'{o.name} {sum(len(p.vertices) - 2 for p in o.data.polygons)}' for o in made), flush=True); return made
def build(body, out, clips, actor, B, name, poses=None, names_=None):
    bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene; sc.render.fps = 30; z = np.load(body); about = json.loads(str(z['about'])); data = bpy.data.armatures.new(name + ' bones'); arm = bpy.data.objects.new('Rig', data); sc.collection.objects.link(arm); bpy.context.view_layer.objects.active = arm; arm.select_set(True); bpy.ops.object.mode_set(mode='EDIT')
    for k, (a, t, up) in B.items(): e = data.edit_bones.new(k); e.head = a; e.tail = t if np.linalg.norm(np.asarray(t) - a) > 1e-3 else np.asarray(a) + (0, 0, .05); e.parent = data.edit_bones[up] if up else None
    bpy.ops.object.mode_set(mode='OBJECT'); rest = {k: data.bones[k].matrix_local.to_quaternion() for k in B}; obs = []
    for i, m in enumerate(about['meshes']):
        v, n, f, t, ft, wi, wv = (z[f'{k}{i}'] for k in ('v', 'n', 'f', 't', 'ft', 'wi', 'wv')); u = np.unique(f); r = np.full(len(v), -1); r[u] = np.arange(len(u)); v, n, wi, wv, f = v[u], n[u], wi[u], wv[u], r[f]; me = bpy.data.meshes.new(m['name']); c = len(f); me.vertices.add(len(v)); me.vertices.foreach_set('co', v.ravel()); whole = np.ones((c, 4), bool); whole[:, 3] = f[:, 2] != f[:, 3]; cnt = whole.sum(1); me.loops.add(int(cnt.sum())); me.loops.foreach_set('vertex_index', f.astype(np.int32)[whole]); me.polygons.add(c); me.polygons.foreach_set('loop_start', np.concatenate([[0], np.cumsum(cnt)[:-1]]).astype(np.int32)); me.update(calc_edges=True); uv = me.uv_layers.new(name='UVMap'); uv.data.foreach_set('uv', t[ft[whole]].astype(np.float32).ravel()); me.shade_smooth(); me.normals_split_custom_set_from_vertices(n.tolist()); me.materials.append(bpy.data.materials.get(m['sheet']) or bpy.data.materials.new(m['sheet'])); o = bpy.data.objects.new(m['name'], me); sc.collection.objects.link(o); names = about['names']; g = {}
        for j in np.unique(wi[wv > .004]): g[j] = o.vertex_groups.new(name=names[j])
        for j, vg in g.items():
            for s in range(4):
                k = np.flatnonzero((wi[:, s] == j) & (wv[:, s] > .004)); q = np.round(wv[k, s], 3)
                for w in np.unique(q): vg.add(k[q == w].tolist(), float(w), 'REPLACE')
        obs.append(o)
    if about.get('split'): obs = levels(obs, about, z, sc.collection.objects.link); apart = obs[1:]; obs = obs[:1]
    else: apart = [o for o, m in zip(obs, about['meshes']) if m.get('apart')]; obs = [o for o in obs if o not in apart]
    bpy.ops.object.select_all(action='DESELECT'); bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in obs]; bpy.context.view_layer.objects.active = obs[0]; bpy.ops.object.join() if len(obs) > 1 else None; mesh = bpy.context.object; mesh.name = mesh.data.name = mesh.name if about.get('split') else name + ' skin'; mesh.parent = arm; mesh.modifiers.new('Skin', 'ARMATURE').object = arm; [(setattr(o, 'parent', arm), setattr(o.modifiers.new('Skin', 'ARMATURE'), 'object', arm)) for o in apart]; loose = sum(not v.groups for v in mesh.data.vertices); print(name, len(mesh.data.vertices), 'points', sum(len(p.vertices) - 2 for p in mesh.data.polygons), 'triangles', len(B), 'bones', loose, 'untied', max(len(v.groups) for v in mesh.data.vertices), 'influences', flush=True); assert not loose
    arm.animation_data_create()
    for p in arm.pose.bones: p.rotation_mode = 'QUATERNION'
    move = names_ or actor.names; R0 = {k: np.array(rest[k].to_matrix()) for k in move}; made = []
    for cn, c in clips.items():
        n = max(1, round(c.seconds * 30)); seen = []; q = {k: np.empty((n + 1, 4)) for k in move}; mv = {k: np.empty((n + 1, 3)) for k in move}; held = {}; loose_ = set()
        for f_ in range(n + 1):
            P = poses(cn, f_, n) if poses else actor.pose(c.at(f_ / n), f_ / 30 if not c.loop else f_ / n * 3.3 * max(1, round(c.seconds / 3.3)), c.life); seen.append(P)
            for k in move:
                up = B[k][2]; D = (P.R[up].T @ P.R[k]) if up else P.R[k]; m = R0[k].T @ D @ R0[k]; w = Matrix(m.tolist()).to_quaternion(); w = -w if k in held and held[k].dot(w) < 0 else w; held[k] = w; q[k][f_] = w; want = P.p[k]; have = (P.p[up] + P.R[up] @ (np.asarray(B[k][0]) - B[up][0])) if up else np.asarray(B[k][0]); d = (P.R[up].T @ (want - have)) if up else want - have; mv[k][f_] = R0[k].T @ d
        # A hand that lets go of the haft and takes it again turns over in a frame or two: let it take four.
        for k in move:
            if not k.startswith(('UpperArm', 'Forearm', 'ForeTwist', 'Hand')): continue
            turn = np.degrees(2 * np.arccos(np.clip(np.abs((q[k][1:] * q[k][:-1]).sum(1)), 0, 1))); lim = 110 if poses else 42; hot = np.zeros(n + 1); hot[1:] = np.maximum(hot[1:], turn > lim); hot[:-1] = np.maximum(hot[:-1], turn > lim)
            if not hot.any(): continue
            for _ in range(2): hot = np.maximum(hot, np.maximum(np.concatenate([[0], hot[:-1]]), np.concatenate([hot[1:], [0]])) * .8)
            hot[0] = hot[-1] = 0; hot = hot[:, None]
            for _ in range(4): a = np.concatenate([q[k][:1], q[k][:-1]]); b = np.concatenate([q[k][1:], q[k][-1:]]); a = a * np.sign((a * q[k]).sum(1, keepdims=True) + 1e-9); b = b * np.sign((b * q[k]).sum(1, keepdims=True) + 1e-9); m = (a + 2 * q[k] + b) / 4; q[k] = q[k] * (1 - hot) + m * hot; q[k] /= np.linalg.norm(q[k], axis=1, keepdims=True)
        if 'Trident' in q:
            # What the hand carries goes where it was meant to go, however the hand was smoothed.
            line = ('UpperArmR', 'ForearmR', 'ForeTwistR', 'HandR'); K = R0['Trident']
            for f_ in range(n + 1):
                P = seen[f_]; R, at = P.R['ShoulderR'], P.p['ShoulderR']; last = 'ShoulderR'
                for k in line: at = at + R @ (np.asarray(B[k][0]) - B[last][0]); R = R @ R0[k] @ np.array(Quaternion(q[k][f_]).to_matrix()) @ R0[k].T; last = k
                w = Matrix((K.T @ R.T @ P.R['Trident'] @ K).tolist()).to_quaternion(); w = -w if f_ and Quaternion(q['Trident'][f_ - 1]).dot(w) < 0 else w; q['Trident'][f_] = w; mv['Trident'][f_] = K.T @ (R.T @ (P.p['Trident'] - at - R @ (np.asarray(B['Trident'][0]) - B['HandR'][0])))
        act = bpy.data.actions.new(cn); act.use_fake_user = True; slot = act.slots.new(id_type='OBJECT', name='Rig'); bag = act.layers.new('Layer').strips.new(type='KEYFRAME').channelbag(slot, ensure=True); x = np.arange(1, n + 2, dtype=float)
        def curve(path, i, y): a = bag.fcurves.new(path, index=i); a.keyframe_points.add(n + 1); a.keyframe_points.foreach_set('co', np.stack([x, y], 1).ravel().astype(np.float32)); a.keyframe_points.foreach_set('interpolation', np.full(n + 1, 1, np.int32)); a.update()
        for k in move:
            for i in range(4): curve(f'pose.bones["{k}"].rotation_quaternion', i, q[k][:, i])
            if k == 'Root' or abs(mv[k]).max() > .0015:
                for i in range(3): curve(f'pose.bones["{k}"].location', i, mv[k][:, i])
                loose_.add(k)
        act.use_frame_range = True; act.frame_start, act.frame_end = 1, n + 1; made.append(f'{cn} {c.seconds:.2f}'); 
    print(len(made), 'clips:', ', '.join(made), flush=True); act = bpy.data.actions['Idle']; arm.animation_data.action = act; arm.animation_data.action_slot = act.slots[0]; sc.frame_set(1); bpy.ops.object.select_all(action='DESELECT'); arm.select_set(True); mesh.select_set(True); [o.select_set(True) for o in apart]; bpy.context.view_layer.objects.active = arm
    bpy.ops.export_scene.fbx(filepath=out, use_selection=True, add_leaf_bones=False, bake_anim_use_nla_strips=False, bake_anim_use_all_actions=True, bake_anim_use_all_bones=True, bake_anim_force_startend_keying=True, bake_anim_simplify_factor=float(os.environ.get("SIMPLIFY", ".05")), use_mesh_modifiers=False, mesh_smooth_type='OFF', use_tspace=False, path_mode='STRIP', axis_forward='-Z', axis_up='Y'); print(out, round(os.path.getsize(out) / 1e6, 1), 'MB')


if __name__ == '__main__':
    from acts import Actor, clips
    z = np.load(sys.argv[1]); about = json.loads(str(z['about'])); B = {k: (np.array(a), np.array(t), up) for k, a, t, up in about['bones']}; build(sys.argv[1], sys.argv[2], clips(), Actor(B), B, 'SeaBishop')
