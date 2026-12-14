import os
import sys

import bpy
from mathutils import Vector


def parse_args():
    argv = sys.argv
    if "--" in argv:
        argv = argv[argv.index("--") + 1 :]
    if len(argv) < 2:
        raise SystemExit("Usage: blender --background --python rig_humanoid_dev.py -- <input> <output_fbx> [output_blend]")
    input_path = os.path.abspath(argv[0])
    output_fbx = os.path.abspath(argv[1])
    output_blend = os.path.abspath(argv[2]) if len(argv) > 2 else None
    return input_path, output_fbx, output_blend


def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def import_model(path):
    ext = os.path.splitext(path)[1].lower()
    if ext == ".fbx":
        bpy.ops.import_scene.fbx(filepath=path)
    elif ext in {".glb", ".gltf"}:
        bpy.ops.import_scene.gltf(filepath=path)
    elif ext == ".obj":
        bpy.ops.wm.obj_import(filepath=path)
    else:
        raise SystemExit(f"Unsupported input format: {ext}")

    meshes = [obj for obj in bpy.context.scene.objects if obj.type == "MESH"]
    if not meshes:
        raise SystemExit("No mesh objects were imported.")

    bpy.ops.object.select_all(action="DESELECT")
    for mesh in meshes:
        mesh.select_set(True)
        bpy.context.view_layer.objects.active = mesh

    if len(meshes) > 1:
        bpy.ops.object.join()
        mesh_obj = bpy.context.view_layer.objects.active
    else:
        mesh_obj = meshes[0]

    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    return mesh_obj


def decimate_for_test_rig(mesh_obj, target_vertex_count=60000):
    vertex_count = len(mesh_obj.data.vertices)
    if vertex_count <= target_vertex_count:
        return mesh_obj

    ratio = max(0.01, min(1.0, target_vertex_count / vertex_count))
    modifier = mesh_obj.modifiers.new(name="DevRigDecimate", type="DECIMATE")
    modifier.ratio = ratio
    modifier.use_symmetry = True
    modifier.symmetry_axis = "X"

    bpy.ops.object.select_all(action="DESELECT")
    mesh_obj.select_set(True)
    bpy.context.view_layer.objects.active = mesh_obj
    bpy.ops.object.modifier_apply(modifier=modifier.name)
    return mesh_obj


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


def axis_value(vec, axis):
    return getattr(vec, axis.lower())


def infer_axes(min_corner, max_corner):
    size = max_corner - min_corner
    dims = {"X": size.x, "Y": size.y, "Z": size.z}
    up_axis = max(dims, key=dims.get)
    other_axes = [axis for axis in ("X", "Y", "Z") if axis != up_axis]
    depth_axis = min(other_axes, key=lambda axis: dims[axis])
    width_axis = [axis for axis in other_axes if axis != depth_axis][0]
    return width_axis, up_axis, depth_axis


def midpoint(min_corner, max_corner, axis):
    return (axis_value(min_corner, axis) + axis_value(max_corner, axis)) * 0.5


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


def build_armature(mesh_obj):
    min_corner, max_corner = world_bounds(mesh_obj)
    width_axis, up_axis, depth_axis = infer_axes(min_corner, max_corner)
    object_origin = mesh_obj.matrix_world.translation

    width_min = axis_value(min_corner, width_axis)
    width_max = axis_value(max_corner, width_axis)
    width_size = width_max - width_min
    center_width = axis_value(object_origin, width_axis)

    depth_min = axis_value(min_corner, depth_axis)
    depth_max = axis_value(max_corner, depth_axis)
    depth_size = depth_max - depth_min
    center_depth = axis_value(object_origin, depth_axis)

    front_depth = center_depth + depth_size * 0.08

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
        make_vec(width_axis, up_axis, depth_axis, center_width, lerp_axis(min_corner, max_corner, up_axis, 0.47), center_depth),
        make_vec(width_axis, up_axis, depth_axis, center_width, lerp_axis(min_corner, max_corner, up_axis, 0.56), center_depth),
    )
    spine = add_bone(
        edit_bones,
        "Spine",
        hips.tail.copy(),
        make_vec(width_axis, up_axis, depth_axis, center_width, lerp_axis(min_corner, max_corner, up_axis, 0.66), center_depth),
        parent=hips,
        use_connect=True,
    )
    chest = add_bone(
        edit_bones,
        "Chest",
        spine.tail.copy(),
        make_vec(width_axis, up_axis, depth_axis, center_width, lerp_axis(min_corner, max_corner, up_axis, 0.77), center_depth),
        parent=spine,
        use_connect=True,
    )
    neck = add_bone(
        edit_bones,
        "Neck",
        chest.tail.copy(),
        make_vec(width_axis, up_axis, depth_axis, center_width, lerp_axis(min_corner, max_corner, up_axis, 0.86), center_depth),
        parent=chest,
        use_connect=True,
    )
    add_bone(
        edit_bones,
        "Head",
        neck.tail.copy(),
        make_vec(width_axis, up_axis, depth_axis, center_width, lerp_axis(min_corner, max_corner, up_axis, 0.98), center_depth),
        parent=neck,
        use_connect=True,
    )

    leg_offset = width_size * 0.11
    for side, sign in (("Left", 1.0), ("Right", -1.0)):
        x_val = center_width + leg_offset * sign
        upper_leg = add_bone(
            edit_bones,
            f"{side}UpperLeg",
            make_vec(width_axis, up_axis, depth_axis, x_val, lerp_axis(min_corner, max_corner, up_axis, 0.49), center_depth),
            make_vec(width_axis, up_axis, depth_axis, x_val, lerp_axis(min_corner, max_corner, up_axis, 0.28), center_depth),
            parent=hips,
            use_connect=False,
        )
        lower_leg = add_bone(
            edit_bones,
            f"{side}LowerLeg",
            upper_leg.tail.copy(),
            make_vec(width_axis, up_axis, depth_axis, x_val, lerp_axis(min_corner, max_corner, up_axis, 0.08), center_depth),
            parent=upper_leg,
            use_connect=True,
        )
        add_bone(
            edit_bones,
            f"{side}Foot",
            lower_leg.tail.copy(),
            make_vec(width_axis, up_axis, depth_axis, x_val, lerp_axis(min_corner, max_corner, up_axis, 0.02), front_depth),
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
        shoulder = add_bone(
            edit_bones,
            f"{side}UpperArm",
            make_vec(width_axis, up_axis, depth_axis, center_width + shoulder_offset * sign, shoulder_height, arm_depth),
            make_vec(width_axis, up_axis, depth_axis, center_width + elbow_offset * sign, elbow_height, arm_depth),
            parent=chest,
            use_connect=False,
        )
        forearm = add_bone(
            edit_bones,
            f"{side}LowerArm",
            shoulder.tail.copy(),
            make_vec(width_axis, up_axis, depth_axis, center_width + hand_offset * sign, hand_height, arm_depth),
            parent=shoulder,
            use_connect=True,
        )
        add_bone(
            edit_bones,
            f"{side}Hand",
            forearm.tail.copy(),
            make_vec(width_axis, up_axis, depth_axis, center_width + (hand_offset + width_size * 0.06) * sign, hand_height, arm_depth),
            parent=forearm,
            use_connect=True,
        )

    bpy.ops.object.mode_set(mode="OBJECT")
    return arm_obj, {
        "width_axis": width_axis,
        "up_axis": up_axis,
        "depth_axis": depth_axis,
        "width_size": width_size,
        "depth_size": depth_size,
    }


def mesh_has_any_weights(mesh_obj):
    return any(vertex.groups for vertex in mesh_obj.data.vertices)


def point_segment_distance_sq(point, start, end):
    segment = end - start
    length_sq = segment.length_squared
    if length_sq == 0.0:
        return (point - start).length_squared
    factor = max(0.0, min(1.0, (point - start).dot(segment) / length_sq))
    closest = start + segment * factor
    return (point - closest).length_squared


def assign_nearest_bone_weights(mesh_obj, arm_obj):
    armature_bones = []
    for bone in arm_obj.data.bones:
        armature_bones.append(
            (
                bone.name,
                arm_obj.matrix_world @ bone.head_local,
                arm_obj.matrix_world @ bone.tail_local,
            )
        )
        if bone.name not in mesh_obj.vertex_groups:
            mesh_obj.vertex_groups.new(name=bone.name)

    assignments = {bone_name: [] for bone_name, _, _ in armature_bones}
    mesh_matrix = mesh_obj.matrix_world

    for index, vertex in enumerate(mesh_obj.data.vertices):
        point = mesh_matrix @ vertex.co
        best_name = None
        best_distance = None
        for bone_name, head, tail in armature_bones:
            distance = point_segment_distance_sq(point, head, tail)
            if best_distance is None or distance < best_distance:
                best_distance = distance
                best_name = bone_name
        assignments[best_name].append(index)

    for group in mesh_obj.vertex_groups:
        group.remove(range(len(mesh_obj.data.vertices)))

    for bone_name, indices in assignments.items():
        if indices:
            mesh_obj.vertex_groups[bone_name].add(indices, 1.0, "REPLACE")


def assign_region_weights(mesh_obj, arm_obj, axes_info):
    min_corner, max_corner = world_bounds(mesh_obj)
    width_axis = axes_info["width_axis"]
    up_axis = axes_info["up_axis"]
    object_origin = mesh_obj.matrix_world.translation

    center_width = axis_value(object_origin, width_axis)
    min_up = axis_value(min_corner, up_axis)
    max_up = axis_value(max_corner, up_axis)
    height = max_up - min_up
    width_size = axes_info["width_size"]

    torso_half_width = width_size * 0.10
    lower_arm_width = width_size * 0.22
    hand_width = width_size * 0.33

    assignments = {group.name: [] for group in mesh_obj.vertex_groups}
    mesh_matrix = mesh_obj.matrix_world

    for vertex in mesh_obj.data.vertices:
        point = mesh_matrix @ vertex.co
        up_factor = (axis_value(point, up_axis) - min_up) / height
        width_delta = axis_value(point, width_axis) - center_width
        abs_width = abs(width_delta)
        side = "Left" if width_delta >= 0.0 else "Right"

        if up_factor >= 0.84:
            bone_name = "Head"
        elif up_factor >= 0.78:
            bone_name = "Neck"
        elif up_factor >= 0.63:
            if abs_width > hand_width:
                bone_name = f"{side}Hand"
            elif abs_width > lower_arm_width:
                bone_name = f"{side}LowerArm"
            elif abs_width > torso_half_width:
                bone_name = f"{side}UpperArm"
            else:
                bone_name = "Chest"
        elif up_factor >= 0.50:
            if abs_width > hand_width:
                bone_name = f"{side}Hand"
            elif abs_width > lower_arm_width:
                bone_name = f"{side}LowerArm"
            elif abs_width > torso_half_width:
                bone_name = f"{side}UpperArm"
            else:
                bone_name = "Spine"
        elif up_factor >= 0.42:
            if abs_width > torso_half_width * 0.85:
                bone_name = f"{side}UpperLeg"
            else:
                bone_name = "Hips"
        elif up_factor >= 0.20:
            bone_name = f"{side}UpperLeg"
        elif up_factor >= 0.06:
            bone_name = f"{side}LowerLeg"
        else:
            bone_name = f"{side}Foot"

        assignments[bone_name].append(vertex.index)

    for group in mesh_obj.vertex_groups:
        group.remove(range(len(mesh_obj.data.vertices)))

    for bone_name, indices in assignments.items():
        if indices:
            mesh_obj.vertex_groups[bone_name].add(indices, 1.0, "REPLACE")


def bind_mesh(mesh_obj, arm_obj, axes_info):
    bpy.ops.object.select_all(action="DESELECT")
    mesh_obj.select_set(True)
    arm_obj.select_set(True)
    bpy.context.view_layer.objects.active = arm_obj
    bpy.ops.object.parent_set(type="ARMATURE_AUTO")
    if not mesh_has_any_weights(mesh_obj):
        assign_region_weights(mesh_obj, arm_obj, axes_info)


def export_scene(mesh_obj, arm_obj, output_fbx, output_blend=None):
    os.makedirs(os.path.dirname(output_fbx), exist_ok=True)
    if output_blend:
        os.makedirs(os.path.dirname(output_blend), exist_ok=True)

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
    )

    if output_blend:
        bpy.ops.wm.save_as_mainfile(filepath=output_blend)


def main():
    input_path, output_fbx, output_blend = parse_args()
    clear_scene()
    mesh_obj = import_model(input_path)
    mesh_obj = decimate_for_test_rig(mesh_obj)
    arm_obj, debug_info = build_armature(mesh_obj)
    bind_mesh(mesh_obj, arm_obj, debug_info)
    export_scene(mesh_obj, arm_obj, output_fbx, output_blend)
    print(f"Imported: {input_path}")
    print(f"Exported FBX: {output_fbx}")
    if output_blend:
        print(f"Saved Blend: {output_blend}")
    print(f"Rig axes: {debug_info}")


if __name__ == "__main__":
    main()
