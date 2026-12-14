import bpy
import math
import os
import sys


def parse_args():
    argv = sys.argv
    if "--" in argv:
        argv = argv[argv.index("--") + 1 :]
    if len(argv) < 2:
        raise SystemExit("Usage: blender --background --python build_dev_mannequin.py -- <output_blend> <output_fbx>")
    return os.path.abspath(argv[0]), os.path.abspath(argv[1])


def clear_scene():
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete(use_global=False)


def add_capsule_like(name, location, scale, rotation=(0.0, 0.0, 0.0), segments=16):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=segments, ring_count=8, location=location, rotation=rotation)
    obj = bpy.context.active_object
    obj.name = name
    obj.scale = scale
    return obj


def add_box(name, location, scale, rotation=(0.0, 0.0, 0.0)):
    bpy.ops.mesh.primitive_cube_add(location=location, rotation=rotation)
    obj = bpy.context.active_object
    obj.name = name
    obj.scale = scale
    return obj


def parent_to_bone(obj, armature, bone_name):
    obj.parent = armature
    obj.parent_type = "BONE"
    obj.parent_bone = bone_name
    obj.matrix_parent_inverse = armature.matrix_world.inverted()


def create_armature():
    bpy.ops.object.armature_add(enter_editmode=True, location=(0.0, 0.0, 0.0))
    armature = bpy.context.active_object
    armature.name = "DevMannequinRig"
    armature.data.name = "DevMannequinRigData"
    edit_bones = armature.data.edit_bones
    edit_bones.remove(edit_bones[0])

    def bone(name, head, tail, parent=None, use_connect=False):
        eb = edit_bones.new(name)
        eb.head = head
        eb.tail = tail
        if parent is not None:
            eb.parent = parent
            eb.use_connect = use_connect
        return eb

    hips = bone("Hips", (0.0, 0.95, 0.0), (0.0, 1.10, 0.0))
    spine = bone("Spine", hips.tail.copy(), (0.0, 1.30, 0.0), parent=hips, use_connect=True)
    chest = bone("Chest", spine.tail.copy(), (0.0, 1.52, 0.0), parent=spine, use_connect=True)
    neck = bone("Neck", chest.tail.copy(), (0.0, 1.67, 0.0), parent=chest, use_connect=True)
    head = bone("Head", neck.tail.copy(), (0.0, 1.95, 0.0), parent=neck, use_connect=True)

    for side, sign in (("Left", 1.0), ("Right", -1.0)):
        upper_arm = bone(
            f"{side}UpperArm",
            (0.16 * sign, 1.48, 0.0),
            (0.43 * sign, 1.34, 0.0),
            parent=chest,
            use_connect=False,
        )
        lower_arm = bone(
            f"{side}LowerArm",
            upper_arm.tail.copy(),
            (0.66 * sign, 1.11, 0.0),
            parent=upper_arm,
            use_connect=True,
        )
        bone(
            f"{side}Hand",
            lower_arm.tail.copy(),
            (0.77 * sign, 0.98, 0.02),
            parent=lower_arm,
            use_connect=True,
        )

        upper_leg = bone(
            f"{side}UpperLeg",
            (0.10 * sign, 0.92, 0.0),
            (0.12 * sign, 0.50, 0.0),
            parent=hips,
            use_connect=False,
        )
        lower_leg = bone(
            f"{side}LowerLeg",
            upper_leg.tail.copy(),
            (0.12 * sign, 0.12, 0.02),
            parent=upper_leg,
            use_connect=True,
        )
        bone(
            f"{side}Foot",
            lower_leg.tail.copy(),
            (0.12 * sign, 0.03, 0.20),
            parent=lower_leg,
            use_connect=True,
        )

    bpy.ops.object.mode_set(mode="OBJECT")
    return armature


def build_meshes(armature):
    meshes = []

    meshes.append(add_capsule_like("HeadMesh", (0.0, 1.80, 0.03), (0.20, 0.22, 0.20)))
    meshes.append(add_capsule_like("TorsoMesh", (0.0, 1.30, 0.0), (0.18, 0.33, 0.12)))
    meshes.append(add_capsule_like("HipsMesh", (0.0, 0.98, 0.0), (0.17, 0.12, 0.10)))

    for side, sign in (("Left", 1.0), ("Right", -1.0)):
        meshes.append(add_capsule_like(f"{side}UpperArmMesh", (0.30 * sign, 1.40, 0.0), (0.06, 0.17, 0.06), rotation=(0.0, 0.0, math.radians(58 * sign))))
        meshes.append(add_capsule_like(f"{side}LowerArmMesh", (0.55 * sign, 1.20, 0.0), (0.055, 0.16, 0.055), rotation=(0.0, 0.0, math.radians(42 * sign))))
        meshes.append(add_box(f"{side}HandMesh", (0.73 * sign, 1.00, 0.02), (0.06, 0.09, 0.03), rotation=(0.0, 0.0, math.radians(12 * sign))))

        meshes.append(add_capsule_like(f"{side}UpperLegMesh", (0.11 * sign, 0.70, 0.0), (0.08, 0.22, 0.08)))
        meshes.append(add_capsule_like(f"{side}LowerLegMesh", (0.12 * sign, 0.28, 0.02), (0.07, 0.21, 0.07)))
        meshes.append(add_box(f"{side}FootMesh", (0.12 * sign, 0.04, 0.17), (0.09, 0.04, 0.16)))

    bone_map = {
        "HeadMesh": "Head",
        "TorsoMesh": "Chest",
        "HipsMesh": "Hips",
        "LeftUpperArmMesh": "LeftUpperArm",
        "LeftLowerArmMesh": "LeftLowerArm",
        "LeftHandMesh": "LeftHand",
        "RightUpperArmMesh": "RightUpperArm",
        "RightLowerArmMesh": "RightLowerArm",
        "RightHandMesh": "RightHand",
        "LeftUpperLegMesh": "LeftUpperLeg",
        "LeftLowerLegMesh": "LeftLowerLeg",
        "LeftFootMesh": "LeftFoot",
        "RightUpperLegMesh": "RightUpperLeg",
        "RightLowerLegMesh": "RightLowerLeg",
        "RightFootMesh": "RightFoot",
    }

    for mesh in meshes:
        parent_to_bone(mesh, armature, bone_map[mesh.name])

    return meshes


def export_assets(armature, meshes, output_blend, output_fbx):
    bpy.ops.object.select_all(action="DESELECT")
    armature.select_set(True)
    for mesh in meshes:
        mesh.select_set(True)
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


def main():
    output_blend, output_fbx = parse_args()
    clear_scene()
    armature = create_armature()
    meshes = build_meshes(armature)
    export_assets(armature, meshes, output_blend, output_fbx)
    print(f"Saved mannequin blend: {output_blend}")
    print(f"Saved mannequin fbx: {output_fbx}")


if __name__ == "__main__":
    main()
