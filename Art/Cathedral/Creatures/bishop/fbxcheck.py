# Opens an FBX the way a stranger would and compares it, frame by frame, with the poses it was written from.
#   python3 fbxcheck.py <file.fbx> <body.npz> <module with clips(), Actor> Clip:share,...
import bpy, sys, os, json, numpy as np, importlib
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
def main(fbx, body, clips, actor, wants):
    bpy.ops.wm.read_factory_settings(use_empty=True); bpy.context.scene.render.fps = 30; bpy.ops.import_scene.fbx(filepath=fbx, use_anim=True); arm = next(o for o in bpy.data.objects if o.type == 'ARMATURE'); mesh = next(o for o in bpy.data.objects if o.type == 'MESH'); sc = bpy.context.scene; print('materials', [m.name for m in mesh.data.materials], 'actions', len(bpy.data.actions), 'scale', tuple(round(x, 4) for x in arm.scale), 'uv', len(mesh.data.uv_layers), flush=True); worst = 0
    for w in wants:
        n, u = w.split(':'); c = clips[n]; f = round(float(u) * round(c.seconds * 30)); act = next(a for a in bpy.data.actions if a.name.split('|')[-1] == n or a.name.split('|')[1:2] == [n]); arm.animation_data_create(); arm.animation_data.action = act
        if act.slots: arm.animation_data.action_slot = act.slots[0]
        r0 = act.frame_range[0]; sc.frame_set(int(r0) + f); bpy.context.view_layer.update(); P = actor.pose(c.at(f / max(1, round(c.seconds * 30))), f / 30 if not c.loop else f / max(1, round(c.seconds * 30)) * 3.3 * max(1, round(c.seconds / 3.3)), c.life); d = {}
        for k in actor.names:
            b = arm.pose.bones.get(k)
            if b is None: d[k] = 9; continue
            p = np.array(arm.matrix_world @ b.matrix.translation); d[k] = float(np.linalg.norm(p - P.p[k]))
        k = max(d, key=d.get); worst = max(worst, d[k]); print(f'{w}: farthest bone {k} {d[k] * 1000:.1f} mm', flush=True)
    print('worst', round(worst * 1000, 2), 'mm'); return worst
if __name__ == '__main__':
    from acts import Actor, clips
    z = np.load(sys.argv[2]); about = json.loads(str(z['about'])); B = {k: (np.array(a), np.array(t), up) for k, a, t, up in about['bones']}; main(sys.argv[1], sys.argv[2], clips(), Actor(B), sys.argv[3].split(','))
