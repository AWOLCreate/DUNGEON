# First-person arms: status

**All three milestones are in place (2026-12-22).** `Assets/Resources/FirstPerson/`: `Arms.fbx`, `Skin.mat`, `Skin_Albedo.png`, `Skin_Normal.png`, `Skin_Mask.png`, with metas (Read/Write on, `Skin` remapped to `Skin.mat`). The mesh and the three textures belong together: replace them together.

- Root, `Rig` and mesh nodes: identity rotation, scale 1. Generic rig, no animation. 24,256 triangles for both arms, 52 bones.
- Every bone: local **+Z runs along the limb**, local **+Y looks out of the back** of the hand/finger/thumb (up for the arm), so **`Quaternion.Euler(+deg, 0, 0)` bends any finger or thumb joint closed, on both hands**, and bends the wrist palmwards.
- Elbow: the pit looks up and inwards, 35 degrees off vertical (right arm: (-0.57, 0.82, 0)); the point looks down and outwards (0.57, -0.82, 0). Bend about (-0.82, -0.57, 0) on the right, (-0.82, 0.57, 0) on the left (rest axes, Unity).
- **New: `LeftWristHelp` / `RightWristHelp`** (second round, 2026-12-22): at the wrist joint, child of LowerArm, rest turn like Hand. The skin from 23 mm behind the wrist to 34 mm in front of it goes ForearmTwist -> WristHelp -> Hand. Set `help.localRotation = Slerp(twist.localRotation, hand.localRotation, .5)`: half of the bend, and its roll between the twist bone's and the hand's. **Left unturned, the wrist kinks.** No other bone, name or rest pose changed.
- Second round: the forearm surface is a calmed copy of the muscles (`Arm.calm_table`, cached in `forearm_table.npz`); `Arm(calm=False)` is the old one, `build_calm` returns the game mesh. The surface moved by about +1.8 / -4.5 mm at most between elbow and wrist and not at all from z = 36 mm outwards.
- `ElbowHelp` turns by **half** of LowerArm's bend; `ForearmTwist` by about half of the hand's roll about the forearm.
- Tip bones carry no weight. The upper arm is closed; mesh bounds reach back to z = -0.150 m.
- `Skin.mat` is URP Lit; `_BaseColor` is the player's skin colour (the albedo is near white, sRGB mean .89 .85 .83).

Rebuild: `sh b.sh build.py` (mesh, blend, fbx), `sh b.sh texture.py 2048` (10 to 20 minutes; `texture.py 2048 paint` only repaints from the cached bake; `texture.py 2048 limb` bakes the arm and keeps the hand, about 5 minutes), `sh b.sh lit.py rest close`, `sh r.sh hand high` (grey sheets: hand, web, arm, pose, elbow, wrist, wire).
`armlib.py` holds the anatomy as a distance function, the topology, bones and weights. If `build.py` runs, run `texture.py` after it.
