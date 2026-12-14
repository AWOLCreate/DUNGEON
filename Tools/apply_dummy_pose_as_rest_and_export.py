import bpy
import os
import shutil
import sys


def parse_args():
    argv = sys.argv
    if "--" in argv:
        argv = argv[argv.index("--") + 1 :]
    if len(argv) < 2:
        raise SystemExit(
            "Usage: blender --background --python apply_dummy_pose_as_rest_and_export.py -- <input-blend> <output-fbx> [output-blend]"
        )
    input_blend = os.path.abspath(argv[0])
    output_fbx = os.path.abspath(argv[1])
    output_blend = os.path.abspath(argv[2]) if len(argv) > 2 else input_blend
    return input_blend, output_fbx, output_blend


def backup_file(path):
    if os.path.exists(path):
        shutil.copy2(path, path + ".bak")


def main():
    input_blend, output_fbx, output_blend = parse_args()
    backup_file(output_fbx)
    backup_file(output_blend)

    bpy.ops.wm.open_mainfile(filepath=input_blend)
    armature = next((obj for obj in bpy.data.objects if obj.type == "ARMATURE"), None)
    mesh = next((obj for obj in bpy.data.objects if obj.type == "MESH"), None)
    if armature is None or mesh is None:
        raise SystemExit("Blend must contain an armature and mesh.")

    bpy.context.view_layer.objects.active = armature
    bpy.ops.object.mode_set(mode="POSE")
    bpy.ops.pose.armature_apply(selected=False)
    bpy.ops.object.mode_set(mode="OBJECT")

    bpy.ops.object.select_all(action="DESELECT")
    mesh.select_set(True)
    armature.select_set(True)
    bpy.context.view_layer.objects.active = armature

    bpy.ops.export_scene.fbx(
        filepath=output_fbx,
        use_selection=True,
        object_types={"ARMATURE", "MESH"},
        add_leaf_bones=False,
        bake_anim=False,
        path_mode="AUTO",
        axis_forward="-Z",
        axis_up="Y",
        use_space_transform=True,
        bake_space_transform=True,
    )

    bpy.ops.wm.save_as_mainfile(filepath=output_blend)
    print(f"Applied current pose as rest pose and exported: {output_fbx}")
    print(f"Saved blend: {output_blend}")


if __name__ == "__main__":
    main()
