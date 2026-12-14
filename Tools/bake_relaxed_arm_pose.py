import bpy
import math
import os
import shutil
import sys


def parse_args():
    argv = sys.argv
    if "--" in argv:
        argv = argv[argv.index("--") + 1 :]
    if len(argv) < 2:
        raise SystemExit("Usage: blender --background --python bake_relaxed_arm_pose.py -- <blend-file> <fbx-file>")
    return os.path.abspath(argv[0]), os.path.abspath(argv[1])


def backup_file(path, suffix):
    if os.path.exists(path):
        shutil.copy2(path, path + suffix)


def set_pose_euler(pose_bone, x_deg=0.0, y_deg=0.0, z_deg=0.0):
    pose_bone.rotation_mode = "XYZ"
    pose_bone.rotation_euler = (
        math.radians(x_deg),
        math.radians(y_deg),
        math.radians(z_deg),
    )


def apply_relaxed_pose(armature):
    left_upper = armature.pose.bones["LeftUpperArm"]
    left_lower = armature.pose.bones["LeftLowerArm"]
    left_hand = armature.pose.bones["LeftHand"]
    right_upper = armature.pose.bones["RightUpperArm"]
    right_lower = armature.pose.bones["RightLowerArm"]
    right_hand = armature.pose.bones["RightHand"]

    set_pose_euler(left_upper, x_deg=-75, z_deg=-40)
    set_pose_euler(left_lower, x_deg=15)
    set_pose_euler(left_hand, x_deg=15)

    set_pose_euler(right_upper, x_deg=-75, z_deg=40)
    set_pose_euler(right_lower, x_deg=15)
    set_pose_euler(right_hand, x_deg=15)


def export_files(mesh_obj, armature, blend_path, fbx_path):
    bpy.ops.object.select_all(action="DESELECT")
    mesh_obj.select_set(True)
    armature.select_set(True)
    bpy.context.view_layer.objects.active = armature

    bpy.ops.export_scene.fbx(
        filepath=fbx_path,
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
    bpy.ops.wm.save_as_mainfile(filepath=blend_path)


def main():
    blend_path, fbx_path = parse_args()
    backup_file(blend_path, ".pre_relaxed_pose_bake")
    backup_file(fbx_path, ".pre_relaxed_pose_bake")

    bpy.ops.wm.open_mainfile(filepath=blend_path)
    armature = next((obj for obj in bpy.data.objects if obj.type == "ARMATURE"), None)
    mesh_obj = next((obj for obj in bpy.data.objects if obj.type == "MESH"), None)
    if armature is None or mesh_obj is None:
        raise SystemExit("Blend must contain an armature and mesh.")

    bpy.context.view_layer.objects.active = armature
    bpy.ops.object.mode_set(mode="POSE")
    apply_relaxed_pose(armature)
    bpy.context.view_layer.update()
    bpy.ops.pose.armature_apply(selected=False)
    bpy.ops.object.mode_set(mode="OBJECT")

    export_files(mesh_obj, armature, blend_path, fbx_path)
    print(f"Baked relaxed arm pose into {blend_path}")
    print(f"Exported {fbx_path}")


if __name__ == "__main__":
    main()
