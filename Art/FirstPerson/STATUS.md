# First-person arms: status

**Milestone 1 is in place (2026-12-22): `Assets/Resources/FirstPerson/Arms.fbx`, final skeleton, sizes, rest pose and weights, checked in Unity. The mesh is still being refined and will be overwritten in place; bones will not move.**

- Import: root, `Rig` and mesh nodes are all identity rotation, scale 1. Generic rig, no animation. Read/Write is an import setting (Unity's default is OFF), so turn it on in the .meta / your postprocessor; no .meta was written here.
- Every bone: local **+Z runs along the limb**, local **+Y looks out of the back** of the hand/finger/thumb (up for the arm), so **`Quaternion.Euler(+deg, 0, 0)` bends any finger or thumb joint closed, on both hands**, and bends the wrist palmwards.
- Elbow: the pit of the elbow looks up and inwards, 35 degrees off vertical (right arm: direction (-0.57, 0.82, 0)); the point of the elbow looks down and outwards (0.57, -0.82, 0). The hinge is perpendicular to that, axis (-0.82, -0.57, 0) for the right arm in rest space, mirrored on the left.
- `ElbowHelp` should turn by **half** of LowerArm's bend, `ForearmTwist` by about half of the hand's roll about the forearm's axis.
- Tip bones carry no weight. Material slot: one, `Skin`.

**Milestone 2 (final grey shape) and a first full pass of milestone 3 (textures, `Skin.mat`, metas with Read/Write on) are in place.** A second texture pass (quieter veins, softer nail edges, no crease line between the knuckles) is baking and will overwrite the same files.
- Upper arm now runs back to z = -0.128 m and is closed.
- `Skin.mat` is URP Lit; `_BaseColor` is the player's skin colour (the albedo is near white).
- `Assets/Resources/FirstPerson/Arms.fbx` carries the `Skin` remap in its .meta.
- Rebuild: `sh b.sh build.py`, then `sh b.sh texture.py 2048` (about 10 minutes; `texture.py 2048 paint` repaints from the cached bake), then `sh b.sh lit.py rest close`.
