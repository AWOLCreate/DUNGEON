# The Blender step for every creature whose motions are written with anatomy.py: body file in, FBX out, then read back and compared with the poses.
#   python3 toengine.py <folder of the creature> <body.npz> <out.fbx>       (the folder holds acts.py; needs the bpy module)
import sys, os, json, importlib.util, numpy as np
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
def load(name, path): s = importlib.util.spec_from_file_location(name, path); m = importlib.util.module_from_spec(s); s.loader.exec_module(m); return m
class Bag: pass
def main(folder, body, out, check=True):
    acts = load('creature_acts', os.path.join(HERE, folder, 'acts.py')); import anatomy; got = dict(anatomy.clips); loops = dict(anatomy.loops); model = load('bishop_model', os.path.join(HERE, 'bishop', 'model.py')); z = np.load(body); about = json.loads(str(z['about'])); B = {k: (np.array(a), np.array(t), up) for k, a, t, up in about['bones']}; names = [k for k in B if not k.startswith(('Sway', 'Guard'))]; clips = {}
    for n, (sec, tr) in got.items(): c = Bag(); c.seconds, c.loop, c.life = sec, loops.get(n, False), 1; clips[n] = c
    # Plain numbers before Blender is wiped: a turn and a place for every bone of every frame.
    poses = {n: [({k: np.array(b.turn[k].to_matrix()) for k in names}, {k: np.array(b.at[k]) for k in names}) for b in tr] for n, (sec, tr) in got.items()}
    def at(cn, f, n): p = Bag(); p.R, p.p = poses[cn][min(f, len(poses[cn]) - 1)]; return p
    model.build(body, out, clips, None, B, os.path.splitext(os.path.basename(out))[0], at, names)
    if not check: return
    import bpy; bpy.ops.wm.read_factory_settings(use_empty=True); bpy.context.scene.render.fps = 30; bpy.ops.import_scene.fbx(filepath=out); arm = next(o for o in bpy.data.objects if o.type == 'ARMATURE'); worst = (0, '', 0, '')
    for n in poses:
        act = next(a for a in bpy.data.actions if n in a.name.split('|')); arm.animation_data_create(); arm.animation_data.action = act; arm.animation_data.action_slot = act.slots[0]; N = len(poses[n]) - 1
        for f in {0, N // 3, N // 2, 2 * N // 3, N}:
            bpy.context.scene.frame_set(int(act.frame_range[0]) + f); p = poses[n][f][1]
            for k in names: e = float(np.linalg.norm(np.array(arm.matrix_world @ arm.pose.bones[k].matrix.translation) - p[k])); worst = max(worst, (e, n, f, k))
    print(f'read back: {len(poses)} clips, farthest bone {worst[0] * 1000:.1f} mm ({worst[1]} frame {worst[2]}, {worst[3]})')
if __name__ == '__main__': main(*sys.argv[1:4])
