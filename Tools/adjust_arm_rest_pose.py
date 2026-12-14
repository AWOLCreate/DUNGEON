import bpy
import mathutils
import os
import shutil
import sys


def parse_args():
    argv = sys.argv
    if "--" in argv:
        argv = argv[argv.index("--") + 1 :]
    if len(argv) < 2:
        raise SystemExit("Usage: blender --background --python adjust_arm_rest_pose.py -- <blend-file> <fbx-file>")
    return os.path.abspath(argv[0]), os.path.abspath(argv[1])


def backup_file(path, suffix):
    if os.path.exists(path):
        shutil.copy2(path, path + suffix)


def get_bounds_in_armature_space(mesh_obj, arm_obj):
    to_armature = arm_obj.matrix_world.inverted() @ mesh_obj.matrix_world
    corners = [to_armature @ mathutils.Vector(corner) for corner in mesh_obj.bound_box]
    min_corner = mathutils.Vector((min(v.x for v in corners), min(v.y for v in corners), min(v.z for v in corners)))
    max_corner = mathutils.Vector((max(v.x for v in corners), max(v.y for v in corners), max(v.z for v in corners)))
    return min_corner, max_corner


def lerp(min_value, max_value, factor):
    return min_value + (max_value - min_value) * factor


def adjust_arm_chain(edit_bones, side, sign, center_x, width_size, min_corner, max_corner, arm_depth):
    shoulder = edit_bones[f"{side}UpperArm"]
    forearm = edit_bones[f"{side}LowerArm"]
    hand = edit_bones[f"{side}Hand"]

    shoulder_offset = width_size * 0.16
    elbow_offset = width_size * 0.30
    hand_offset = width_size * 0.40
    hand_tail_offset = width_size * 0.07

    shoulder_y = lerp(min_corner.y, max_corner.y, 0.63)
    elbow_y = lerp(min_corner.y, max_corner.y, 0.54)
    hand_y = lerp(min_corner.y, max_corner.y, 0.46)

    shoulder.head = mathutils.Vector((center_x + shoulder_offset * sign, shoulder_y, arm_depth))
    shoulder.tail = mathutils.Vector((center_x + elbow_offset * sign, elbow_y, arm_depth))

    forearm.head = shoulder.tail.copy()
    forearm.tail = mathutils.Vector((center_x + hand_offset * sign, hand_y, arm_depth))

    hand.head = forearm.tail.copy()
    hand.tail = mathutils.Vector((center_x + (hand_offset + hand_tail_offset) * sign, hand_y, arm_depth))


def main():
    blend_path, fbx_path = parse_args()
    backup_file(blend_path, ".pre_arm_pose_fix")
    backup_file(fbx_path, ".pre_arm_pose_fix")

    bpy.ops.wm.open_mainfile(filepath=blend_path)

    arm_obj = next((obj for obj in bpy.data.objects if obj.type == "ARMATURE"), None)
    mesh_obj = next((obj for obj in bpy.data.objects if obj.type == "MESH"), None)
    if arm_obj is None or mesh_obj is None:
        raise SystemExit("Blend must contain an armature and mesh.")

    min_corner, max_corner = get_bounds_in_armature_space(mesh_obj, arm_obj)
    center_x = (min_corner.x + max_corner.x) * 0.5
    width_size = max_corner.x - min_corner.x
    arm_depth = arm_obj.data.bones["LeftUpperArm"].head_local.z

    bpy.context.view_layer.objects.active = arm_obj
    bpy.ops.object.mode_set(mode="EDIT")
    edit_bones = arm_obj.data.edit_bones
    adjust_arm_chain(edit_bones, "Left", 1.0, center_x, width_size, min_corner, max_corner, arm_depth)
    adjust_arm_chain(edit_bones, "Right", -1.0, center_x, width_size, min_corner, max_corner, arm_depth)
    bpy.ops.object.mode_set(mode="OBJECT")

    bpy.ops.object.select_all(action="DESELECT")
    mesh_obj.select_set(True)
    arm_obj.select_set(True)
    bpy.context.view_layer.objects.active = arm_obj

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

    print(f"Adjusted arm rest pose in {blend_path}")
    print(f"Exported {fbx_path}")


if __name__ == "__main__":
    main()
