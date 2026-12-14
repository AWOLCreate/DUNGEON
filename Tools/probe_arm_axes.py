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
        raise SystemExit("Usage: blender --background --python probe_arm_axes.py -- <blend-file>")
    return os.path.abspath(argv[0])


def get_objects():
    armature = next((obj for obj in bpy.data.objects if obj.type == "ARMATURE"), None)
    mesh = next((obj for obj in bpy.data.objects if obj.type == "MESH"), None)
    if armature is None or mesh is None:
        raise SystemExit("Blend must contain an armature and mesh.")
    return armature, mesh


def get_group_indices(mesh_obj, group_names):
    name_to_index = {group.name: group.index for group in mesh_obj.vertex_groups}
    return {name: name_to_index[name] for name in group_names if name in name_to_index}


def weighted_group_center(mesh_obj, depsgraph, group_name):
    evaluated_mesh_obj = mesh_obj.evaluated_get(depsgraph)
    mesh_data = evaluated_mesh_obj.to_mesh()
    group_indices = get_group_indices(mesh_obj, [group_name])
    group_index = group_indices[group_name]

    weighted_sum = mathutils.Vector((0.0, 0.0, 0.0))
    total_weight = 0.0

    for vertex in mesh_data.vertices:
        for vertex_group in vertex.groups:
            if vertex_group.group == group_index and vertex_group.weight > 0.01:
                world_point = evaluated_mesh_obj.matrix_world @ vertex.co
                weighted_sum += world_point * vertex_group.weight
                total_weight += vertex_group.weight
                break

    evaluated_mesh_obj.to_mesh_clear()
    if total_weight <= 0.0:
        return None
    return weighted_sum / total_weight


def set_pose_bone_euler(pose_bone, x_deg=0.0, y_deg=0.0, z_deg=0.0):
    pose_bone.rotation_mode = "XYZ"
    pose_bone.rotation_euler = (
        math.radians(x_deg),
        math.radians(y_deg),
        math.radians(z_deg),
    )


def clear_arm_pose(armature):
    for bone_name in ("LeftUpperArm", "LeftLowerArm", "LeftHand", "RightUpperArm", "RightLowerArm", "RightHand"):
        bone = armature.pose.bones.get(bone_name)
        if bone is None:
            continue
        bone.rotation_mode = "XYZ"
        bone.rotation_euler = (0.0, 0.0, 0.0)


def main():
    blend_path = parse_args()
    bpy.ops.wm.open_mainfile(filepath=blend_path)
    armature, mesh = get_objects()

    depsgraph = bpy.context.evaluated_depsgraph_get()
    clear_arm_pose(armature)
    bpy.context.view_layer.update()

    baseline = weighted_group_center(mesh, depsgraph, "LeftHand")
    print(f"Baseline LeftHand center: {tuple(round(v, 4) for v in baseline)}")

    left_upper = armature.pose.bones["LeftUpperArm"]
    left_lower = armature.pose.bones["LeftLowerArm"]

    for axis in ("x", "y", "z"):
        for angle in (-90, -60, -30, 30, 60, 90):
            clear_arm_pose(armature)
            kwargs = {"x_deg": 0.0, "y_deg": 0.0, "z_deg": 0.0}
            kwargs[f"{axis}_deg"] = angle
            set_pose_bone_euler(left_upper, **kwargs)
            bpy.context.view_layer.update()
            center = weighted_group_center(mesh, depsgraph, "LeftHand")
            print(f"Upper {axis} {angle:+}: {tuple(round(v, 4) for v in center)}")

    for axis in ("x", "y", "z"):
        for angle in (-90, -60, -30, 30, 60, 90):
            clear_arm_pose(armature)
            kwargs = {"x_deg": 0.0, "y_deg": 0.0, "z_deg": 0.0}
            kwargs[f"{axis}_deg"] = angle
            set_pose_bone_euler(left_lower, **kwargs)
            bpy.context.view_layer.update()
            center = weighted_group_center(mesh, depsgraph, "LeftHand")
            print(f"Lower {axis} {angle:+}: {tuple(round(v, 4) for v in center)}")


if __name__ == "__main__":
    main()
