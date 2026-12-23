**2026-12-23:** the arms are now made by `forge/` (no Blender); see `forge/STATUS.md`. `body.py` and `armlib.py` still give their measures.

# First-person arms: status

**The hands are the body's own (2026-12-22, asked for by the person: "make the first person hands match the third person hands").** `body.py` (`BodyArm`) is the shape: the player body's hand and forearm at 3/4 of their size, broad palm, short round fingers, no nails, creases or tendons. It lies 1.3 mm from the body's surface on average, 7 mm at worst (in the web of the thumb). `sh b.sh build.py` builds it. Topology, weights and the cut of the skin are still `armlib.py`'s, so everything below about bones holds.

- `Skin.mat` is plain, like the body's `CharacterClay.mat`: skin colour, smoothness .5, no maps. The three `Skin_*.png` and `texture.py`'s output are no longer used. It carries the keyword `_SURFACE_TYPE_TRANSPARENT` on an opaque material on purpose: with it URP's screen-space occlusion leaves the skin alone, which this close is only grain. If the material is edited in the Inspector, Unity may take the keyword off: put it back.
- Gloves and fist weapons are still made on `armlib`'s hand and carried over by `Gear/piece.py: carry()` (`body.Warp`, then kept clear of the skin). `sh Gear/run.sh <name> nomaps` re-exports one without repainting it.
- `body_look.py` measures the hand against the body and pictures both. `Art/PhaseX/Hands/hand_points.py` makes its input from `DungeonMotion.fbx`.
- `Art/PhaseX/Hands/little_tip.py` took the spike of skin off the body's little fingers: six stray points a hand.

What follows was written for the hand before it; sizes and textures in it are the old ones.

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
