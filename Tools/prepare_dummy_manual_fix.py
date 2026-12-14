import bpy
import math
import os
import shutil
import sys


LEFT_UPPER = (-60.0, 40.0, 10.0)
LEFT_LOWER = (-20.0, 0.0, 0.0)
LEFT_HAND = (0.0, 0.0, 0.0)


def parse_args():
    argv = sys.argv
    if "--" in argv:
        argv = argv[argv.index("--") + 1 :]
    if len(argv) < 2:
        raise SystemExit(
            "Usage: blender --background --python prepare_dummy_manual_fix.py -- <input-blend> <output-blend>"
        )
    return os.path.abspath(argv[0]), os.path.abspath(argv[1])


def backup_file(path):
    if os.path.exists(path):
        shutil.copy2(path, path + ".bak")


def set_pose_euler(pose_bone, x_deg=0.0, y_deg=0.0, z_deg=0.0):
    pose_bone.rotation_mode = "XYZ"
    pose_bone.rotation_euler = (
        math.radians(x_deg),
        math.radians(y_deg),
        math.radians(z_deg),
    )


def clear_pose(armature):
    for pose_bone in armature.pose.bones:
        pose_bone.rotation_mode = "XYZ"
        pose_bone.rotation_euler = (0.0, 0.0, 0.0)
        pose_bone.location = (0.0, 0.0, 0.0)
        pose_bone.scale = (1.0, 1.0, 1.0)


def apply_neutral_arm_pose(armature):
    clear_pose(armature)

    left_upper = armature.pose.bones.get("LeftUpperArm")
    left_lower = armature.pose.bones.get("LeftLowerArm")
    left_hand = armature.pose.bones.get("LeftHand")
    right_upper = armature.pose.bones.get("RightUpperArm")
    right_lower = armature.pose.bones.get("RightLowerArm")
    right_hand = armature.pose.bones.get("RightHand")

    if None in (left_upper, left_lower, left_hand, right_upper, right_lower, right_hand):
        raise SystemExit("Expected humanoid arm bones were not found.")

    set_pose_euler(left_upper, *LEFT_UPPER)
    set_pose_euler(left_lower, *LEFT_LOWER)
    set_pose_euler(left_hand, *LEFT_HAND)

    set_pose_euler(right_upper, LEFT_UPPER[0], -LEFT_UPPER[1], -LEFT_UPPER[2])
    set_pose_euler(right_lower, LEFT_LOWER[0], -LEFT_LOWER[1], -LEFT_LOWER[2])
    set_pose_euler(right_hand, LEFT_HAND[0], -LEFT_HAND[1], -LEFT_HAND[2])


def add_note():
    note_name = "MANUAL_DUMMY_FIX_NOTES"
    if note_name in bpy.data.texts:
        text = bpy.data.texts[note_name]
        text.clear()
    else:
        text = bpy.data.texts.new(note_name)

    text.write(
        "Dummy manual fix start\n"
        "1. Open Armature in Pose Mode and inspect both arms from front and side.\n"
        "2. If the pose feels right, use Pose > Apply > Apply Pose as Rest Pose.\n"
        "3. Then clean weights at shoulders, elbows, hips, knees, and hands.\n"
        "4. Test with a simple idle pose before exporting FBX.\n"
    )


def main():
    input_blend, output_blend = parse_args()
    backup_file(output_blend)

    bpy.ops.wm.open_mainfile(filepath=input_blend)
    armature = next((obj for obj in bpy.data.objects if obj.type == "ARMATURE"), None)
    if armature is None:
        raise SystemExit("No armature found.")

    bpy.context.view_layer.objects.active = armature
    bpy.ops.object.mode_set(mode="POSE")
    apply_neutral_arm_pose(armature)
    bpy.context.view_layer.update()
    bpy.ops.pose.select_all(action="DESELECT")
    bpy.ops.object.mode_set(mode="OBJECT")

    add_note()
    bpy.ops.wm.save_as_mainfile(filepath=output_blend)
    print(f"Saved manual-fix start file: {output_blend}")


if __name__ == "__main__":
    main()
