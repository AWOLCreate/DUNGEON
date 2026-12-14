import os
import shutil
import sys

import bpy
from mathutils import Vector


def parse_args():
    argv = sys.argv
    if "--" in argv:
        argv = argv[argv.index("--") + 1 :]
    if len(argv) < 3:
        raise SystemExit(
            "Usage: blender --background --python rebuild_segmented_test_rig.py -- <input_blend> <output_blend> <output_fbx>"
        )
    return [os.path.abspath(path) for path in argv[:3]]


def axis_value(vec, axis):
    return getattr(vec, axis.lower())


def infer_axes(mesh_obj):
    size = mesh_obj.dimensions
    dims = {"X": size.x, "Y": size.y, "Z": size.z}
    up_axis = max(dims, key=dims.get)
    other_axes = [axis for axis in ("X", "Y", "Z") if axis != up_axis]
    width_axis = max(other_axes, key=lambda axis: dims[axis])
    depth_axis = [axis for axis in other_axes if axis != width_axis][0]
    return width_axis, up_axis, depth_axis


def world_bounds(obj):
    points = [obj.matrix_world @ Vector(corner) for corner in obj.bound_box]
    min_corner = Vector(
        (
            min(point.x for point in points),
            min(point.y for point in points),
            min(point.z for point in points),
        )
    )
    max_corner = Vector(
        (
            max(point.x for point in points),
            max(point.y for point in points),
            max(point.z for point in points),
        )
    )
    return min_corner, max_corner


def lerp_axis(min_corner, max_corner, axis, factor):
    return axis_value(min_corner, axis) + (axis_value(max_corner, axis) - axis_value(min_corner, axis)) * factor


def make_vec(width_axis, up_axis, depth_axis, width_val, up_val, depth_val):
    values = {"X": 0.0, "Y": 0.0, "Z": 0.0}
    values[width_axis] = width_val
    values[up_axis] = up_val
    values[depth_axis] = depth_val
    return Vector((values["X"], values["Y"], values["Z"]))


def add_bone(edit_bones, name, head, tail, parent=None, use_connect=False):
    bone = edit_bones.new(name)
    bone.head = head
    bone.tail = tail
    if parent is not None:
        bone.parent = parent
        bone.use_connect = use_connect
    return bone


def find_mesh():
    meshes = [obj for obj in bpy.data.objects if obj.type == "MESH"]
    if not meshes:
        raise SystemExit("No mesh found in blend file.")
    return meshes[0]


def backup_file(path):
    if not os.path.exists(path):
        return
    backup_path = path + ".pre_cleanup"
    shutil.copy2(path, backup_path)
    print(f"Backed up {path} -> {backup_path}")


def clear_existing_rig(mesh_obj):
    for modifier in list(mesh_obj.modifiers):
        if modifier.type == "ARMATURE":
            mesh_obj.modifiers.remove(modifier)

    for vertex_group in list(mesh_obj.vertex_groups):
        mesh_obj.vertex_groups.remove(vertex_group)

    bpy.ops.object.select_all(action="DESELECT")
    for obj in list(bpy.data.objects):
        if obj.type == "ARMATURE":
            obj.select_set(True)
    if any(obj.select_get() for obj in bpy.data.objects):
        bpy.ops.object.delete()


def build_armature(mesh_obj):
    min_corner, max_corner = world_bounds(mesh_obj)
    width_axis, up_axis, depth_axis = infer_axes(mesh_obj)
    center_width = (axis_value(min_corner, width_axis) + axis_value(max_corner, width_axis)) * 0.5
    center_depth = (axis_value(min_corner, depth_axis) + axis_value(max_corner, depth_axis)) * 0.5
    width_size = axis_value(max_corner, width_axis) - axis_value(min_corner, width_axis)
    depth_size = axis_value(max_corner, depth_axis) - axis_value(min_corner, depth_axis)

    arm_data = bpy.data.armatures.new("HumanoidRigData")
    arm_obj = bpy.data.objects.new("HumanoidRig", arm_data)
    bpy.context.collection.objects.link(arm_obj)
    bpy.context.view_layer.objects.active = arm_obj
    arm_obj.show_in_front = True

    bpy.ops.object.mode_set(mode="EDIT")
    edit_bones = arm_data.edit_bones

    hips = add_bone(
        edit_bones,
        "Hips",
        make_vec(width_axis, up_axis, depth_axis, center_width, lerp_axis(min_corner, max_corner, up_axis, 0.31), center_depth),
        make_vec(width_axis, up_axis, depth_axis, center_width, lerp_axis(min_corner, max_corner, up_axis, 0.40), center_depth),
    )
    spine = add_bone(
        edit_bones,
        "Spine",
        hips.tail.copy(),
        make_vec(width_axis, up_axis, depth_axis, center_width, lerp_axis(min_corner, max_corner, up_axis, 0.52), center_depth),
        parent=hips,
        use_connect=True,
    )
    chest = add_bone(
        edit_bones,
        "Chest",
        spine.tail.copy(),
        make_vec(width_axis, up_axis, depth_axis, center_width, lerp_axis(min_corner, max_corner, up_axis, 0.66), center_depth),
        parent=spine,
        use_connect=True,
    )
    neck = add_bone(
        edit_bones,
        "Neck",
        chest.tail.copy(),
        make_vec(width_axis, up_axis, depth_axis, center_width, lerp_axis(min_corner, max_corner, up_axis, 0.76), center_depth),
        parent=chest,
        use_connect=True,
    )
    add_bone(
        edit_bones,
        "Head",
        neck.tail.copy(),
        make_vec(width_axis, up_axis, depth_axis, center_width, lerp_axis(min_corner, max_corner, up_axis, 0.93), center_depth),
        parent=neck,
        use_connect=True,
    )

    leg_offset = width_size * 0.12
    foot_depth = center_depth + depth_size * 0.18
    for side, sign in (("Left", 1.0), ("Right", -1.0)):
        width_val = center_width + leg_offset * sign
        upper_leg = add_bone(
            edit_bones,
            f"{side}UpperLeg",
            make_vec(width_axis, up_axis, depth_axis, width_val, lerp_axis(min_corner, max_corner, up_axis, 0.29), center_depth),
            make_vec(width_axis, up_axis, depth_axis, width_val, lerp_axis(min_corner, max_corner, up_axis, 0.15), center_depth),
            parent=hips,
        )
        lower_leg = add_bone(
            edit_bones,
            f"{side}LowerLeg",
            upper_leg.tail.copy(),
            make_vec(width_axis, up_axis, depth_axis, width_val, lerp_axis(min_corner, max_corner, up_axis, 0.04), center_depth),
            parent=upper_leg,
            use_connect=True,
        )
        add_bone(
            edit_bones,
            f"{side}Foot",
            lower_leg.tail.copy(),
            make_vec(width_axis, up_axis, depth_axis, width_val, lerp_axis(min_corner, max_corner, up_axis, 0.02), foot_depth),
            parent=lower_leg,
            use_connect=True,
        )

    shoulder_offset = width_size * 0.18
    elbow_offset = width_size * 0.34
    hand_offset = width_size * 0.47
    shoulder_height = lerp_axis(min_corner, max_corner, up_axis, 0.74)
    elbow_height = lerp_axis(min_corner, max_corner, up_axis, 0.69)
    hand_height = lerp_axis(min_corner, max_corner, up_axis, 0.65)
    arm_depth = center_depth + depth_size * 0.03

    for side, sign in (("Left", 1.0), ("Right", -1.0)):
        upper_arm = add_bone(
            edit_bones,
            f"{side}UpperArm",
            make_vec(width_axis, up_axis, depth_axis, center_width + shoulder_offset * sign, shoulder_height, arm_depth),
            make_vec(width_axis, up_axis, depth_axis, center_width + elbow_offset * sign, elbow_height, arm_depth),
            parent=chest,
        )
        lower_arm = add_bone(
            edit_bones,
            f"{side}LowerArm",
            upper_arm.tail.copy(),
            make_vec(width_axis, up_axis, depth_axis, center_width + hand_offset * sign, hand_height, arm_depth),
            parent=upper_arm,
            use_connect=True,
        )
        add_bone(
            edit_bones,
            f"{side}Hand",
            lower_arm.tail.copy(),
            make_vec(width_axis, up_axis, depth_axis, center_width + (hand_offset + width_size * 0.07) * sign, hand_height, arm_depth),
            parent=lower_arm,
            use_connect=True,
        )

    bpy.ops.object.mode_set(mode="OBJECT")
    return arm_obj, {
        "width_axis": width_axis,
        "up_axis": up_axis,
        "depth_axis": depth_axis,
        "min_corner": min_corner,
        "max_corner": max_corner,
        "center_width": center_width,
        "width_size": width_size,
    }


def point_segment_distance_sq(point, start, end):
    segment = end - start
    length_sq = segment.length_squared
    if length_sq == 0.0:
        return (point - start).length_squared
    factor = max(0.0, min(1.0, (point - start).dot(segment) / length_sq))
    closest = start + segment * factor
    return (point - closest).length_squared


def choose_candidates(point, info):
    width_axis = info["width_axis"]
    up_axis = info["up_axis"]
    min_corner = info["min_corner"]
    max_corner = info["max_corner"]
    center_width = info["center_width"]
    width_size = info["width_size"]

    up_factor = (axis_value(point, up_axis) - axis_value(min_corner, up_axis)) / max(
        0.0001, axis_value(max_corner, up_axis) - axis_value(min_corner, up_axis)
    )
    width_delta = axis_value(point, width_axis) - center_width
    width_norm = abs(width_delta) / max(0.0001, width_size)
    side = "Left" if width_delta >= 0.0 else "Right"

    if up_factor >= 0.82:
        if width_norm < 0.16:
            return ["Head", "Neck", "Chest"]
        if width_norm >= 0.46:
            return [f"{side}Hand"]
        return [f"{side}Hand", f"{side}LowerArm", f"{side}UpperArm", "Head"]

    if up_factor >= 0.68:
        if width_norm < 0.12:
            return ["Neck", "Chest", "Head", "Spine"]
        if width_norm >= 0.42:
            return [f"{side}Hand"]
        if width_norm < 0.25:
            return [f"{side}UpperArm", f"{side}LowerArm", "Chest"]
        return [f"{side}LowerArm", f"{side}Hand", f"{side}UpperArm"]

    if up_factor >= 0.50:
        if width_norm < 0.12:
            return ["Chest", "Spine", "Hips"]
        if width_norm >= 0.38:
            return [f"{side}Hand", f"{side}LowerArm"]
        if width_norm < 0.22:
            return [f"{side}UpperArm", "Chest", f"{side}LowerArm"]
        return [f"{side}LowerArm", f"{side}UpperArm", f"{side}Hand"]

    if up_factor >= 0.34:
        if width_norm < 0.10:
            return ["Hips", "Spine", "Chest"]
        return [f"{side}UpperLeg", "Hips"]

    if up_factor >= 0.14:
        return [f"{side}UpperLeg", f"{side}LowerLeg", "Hips"]

    if up_factor >= 0.04:
        return [f"{side}LowerLeg", f"{side}Foot", f"{side}UpperLeg"]

    return [f"{side}Foot", f"{side}LowerLeg"]


def assign_clean_weights(mesh_obj, arm_obj, info):
    bones = {}
    for bone in arm_obj.data.bones:
        bones[bone.name] = (
            arm_obj.matrix_world @ bone.head_local,
            arm_obj.matrix_world @ bone.tail_local,
        )
        if bone.name not in mesh_obj.vertex_groups:
            mesh_obj.vertex_groups.new(name=bone.name)

    for vertex_group in mesh_obj.vertex_groups:
        vertex_group.remove(range(len(mesh_obj.data.vertices)))

    counts = {name: 0 for name in bones}
    mesh_matrix = mesh_obj.matrix_world
    for vertex in mesh_obj.data.vertices:
        point = mesh_matrix @ vertex.co
        candidate_names = choose_candidates(point, info)
        best_name = None
        best_distance = None
        for bone_name in candidate_names:
            head, tail = bones[bone_name]
            distance = point_segment_distance_sq(point, head, tail)
            if best_distance is None or distance < best_distance:
                best_distance = distance
                best_name = bone_name
        mesh_obj.vertex_groups[best_name].add([vertex.index], 1.0, "REPLACE")
        counts[best_name] += 1

    print("Weight counts:", counts)


def add_armature_modifier(mesh_obj, arm_obj):
    modifier = mesh_obj.modifiers.new(name="Armature", type="ARMATURE")
    modifier.object = arm_obj


def export_files(mesh_obj, arm_obj, output_blend, output_fbx):
    bpy.ops.object.select_all(action="DESELECT")
    mesh_obj.select_set(True)
    arm_obj.select_set(True)
    bpy.context.view_layer.objects.active = arm_obj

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


def main():
    input_blend, output_blend, output_fbx = parse_args()
    backup_file(output_blend)
    backup_file(output_fbx)

    bpy.ops.wm.open_mainfile(filepath=input_blend)
    mesh_obj = find_mesh()
    clear_existing_rig(mesh_obj)
    arm_obj, info = build_armature(mesh_obj)
    assign_clean_weights(mesh_obj, arm_obj, info)
    add_armature_modifier(mesh_obj, arm_obj)
    export_files(mesh_obj, arm_obj, output_blend, output_fbx)
    print(f"Saved cleaned rig blend: {output_blend}")
    print(f"Saved cleaned rig fbx: {output_fbx}")


if __name__ == "__main__":
    main()
