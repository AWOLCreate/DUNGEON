import bpy
import math
import mathutils
import os
import sys


def parse_args():
    argv = sys.argv
    if "--" in argv:
        argv = argv[argv.index("--") + 1 :]
    if not argv:
        raise SystemExit("Usage: blender --background --python search_relaxed_arm_pose_fast.py -- <blend-file>")
    return os.path.abspath(argv[0])


def get_objects():
    armature = next((obj for obj in bpy.data.objects if obj.type == "ARMATURE"), None)
    mesh = next((obj for obj in bpy.data.objects if obj.type == "MESH"), None)
    if armature is None or mesh is None:
        raise SystemExit("Blend must contain an armature and mesh.")
    return armature, mesh


def group_index(mesh_obj, name):
    group = mesh_obj.vertex_groups.get(name)
    if group is None:
        raise SystemExit(f"Missing vertex group {name}")
    return group.index


def weighted_group_center(mesh_obj, depsgraph, group_name):
    evaluated_mesh_obj = mesh_obj.evaluated_get(depsgraph)
    mesh_data = evaluated_mesh_obj.to_mesh()
    target_group = group_index(mesh_obj, group_name)

    weighted_sum = mathutils.Vector((0.0, 0.0, 0.0))
    total_weight = 0.0
    for vertex in mesh_data.vertices:
        for vertex_group in vertex.groups:
            if vertex_group.group == target_group and vertex_group.weight > 0.01:
                point = evaluated_mesh_obj.matrix_world @ vertex.co
                weighted_sum += point * vertex_group.weight
                total_weight += vertex_group.weight
                break

    evaluated_mesh_obj.to_mesh_clear()
    return weighted_sum / max(0.0001, total_weight)


def set_pose_euler(pose_bone, x_deg=0.0, y_deg=0.0, z_deg=0.0):
    pose_bone.rotation_mode = "XYZ"
    pose_bone.rotation_euler = (
        math.radians(x_deg),
        math.radians(y_deg),
        math.radians(z_deg),
    )


def clear_arm_pose(armature):
    for bone_name in ("LeftUpperArm", "LeftLowerArm", "LeftHand"):
        pose_bone = armature.pose.bones.get(bone_name)
        if pose_bone is None:
            continue
        pose_bone.rotation_mode = "XYZ"
        pose_bone.rotation_euler = (0.0, 0.0, 0.0)


def main():
    blend_path = parse_args()
    bpy.ops.wm.open_mainfile(filepath=blend_path)
    armature, mesh = get_objects()
    depsgraph = bpy.context.evaluated_depsgraph_get()

    upper = armature.pose.bones["LeftUpperArm"]
    lower = armature.pose.bones["LeftLowerArm"]
    hand = armature.pose.bones["LeftHand"]

    target = mathutils.Vector((0.34, -0.12, 0.12))
    best = None

    for upper_x in (-105, -90, -75, -60):
        for upper_y in (0, 20, 40, 60):
            for upper_z in (-20, 0, 20, 40):
                for lower_x in (-20, 0, 20, 40):
                    for lower_z in (-15, 0, 15):
                        for hand_x in (-15, 0, 15):
                            clear_arm_pose(armature)
                            set_pose_euler(upper, x_deg=upper_x, y_deg=upper_y, z_deg=upper_z)
                            set_pose_euler(lower, x_deg=lower_x, z_deg=lower_z)
                            set_pose_euler(hand, x_deg=hand_x)
                            bpy.context.view_layer.update()
                            center = weighted_group_center(mesh, depsgraph, "LeftHand")
                            score = (center - target).length_squared
                            if best is None or score < best[0]:
                                best = (score, upper_x, upper_y, upper_z, lower_x, lower_z, hand_x, center.copy())

    score, upper_x, upper_y, upper_z, lower_x, lower_z, hand_x, center = best
    print(
        "BestFast:",
        {
            "score": round(score, 4),
            "upper_x": upper_x,
            "upper_y": upper_y,
            "upper_z": upper_z,
            "lower_x": lower_x,
            "lower_z": lower_z,
            "hand_x": hand_x,
            "center": tuple(round(v, 4) for v in center),
        },
    )


if __name__ == "__main__":
    main()
