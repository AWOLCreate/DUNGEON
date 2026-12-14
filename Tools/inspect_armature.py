import bpy
import mathutils
import os
import sys


def parse_args():
    argv = sys.argv
    if "--" in argv:
        argv = argv[argv.index("--") + 1 :]
    if not argv:
        raise SystemExit("Usage: blender --background --python inspect_armature.py -- <blend-file>")
    return os.path.abspath(argv[0])


def main():
    blend_path = parse_args()
    bpy.ops.wm.open_mainfile(filepath=blend_path)

    armature = next((obj for obj in bpy.data.objects if obj.type == "ARMATURE"), None)
    if armature is None:
        raise SystemExit("No armature found.")

    mesh = next((obj for obj in bpy.data.objects if obj.type == "MESH"), None)
    print(f"Armature: {armature.name}")
    if mesh is not None:
        corners = [mesh.matrix_world @ mathutils.Vector(corner) for corner in mesh.bound_box]
        min_corner = mathutils.Vector((min(v.x for v in corners), min(v.y for v in corners), min(v.z for v in corners)))
        max_corner = mathutils.Vector((max(v.x for v in corners), max(v.y for v in corners), max(v.z for v in corners)))
        print(f"MeshBounds: min={tuple(round(v, 4) for v in min_corner)} max={tuple(round(v, 4) for v in max_corner)}")
    for bone_name in (
        "Hips",
        "Spine",
        "Chest",
        "LeftUpperArm",
        "LeftLowerArm",
        "LeftHand",
        "RightUpperArm",
        "RightLowerArm",
        "RightHand",
    ):
        bone = armature.data.bones.get(bone_name)
        if bone is None:
            print(f"{bone_name}: missing")
            continue
        print(f"{bone_name}: head={tuple(round(v, 4) for v in bone.head_local)} tail={tuple(round(v, 4) for v in bone.tail_local)}")


if __name__ == "__main__":
    main()
