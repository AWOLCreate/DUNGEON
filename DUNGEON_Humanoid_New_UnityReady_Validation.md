# DUNGEON Humanoid New Asset

## Blender checkpoint

- Source: `C:\Users\Titan\Documents\Dungeon\Art\UniversalBody\Blockout07_LowPoly\DUNGEON_Humanoid_New_UnityReady_v00.blend`
- Created manually in Blender through the visible application UI.
- Old failed model/rig was not modified.

## Completed

- New low-poly humanoid blockout created from scratch.
- Mesh parts joined into one named body object: `DUNGEON_Humanoid_Base_New`.
- Smart UV Project unwrap created.
- New armature created and bound with automatic weights.
- Central bone chain added and named `Hips`, `Spine`, `Chest`, `Neck`, and `Head`.
- Blender source saved successfully.

## Not yet complete

- The body remains a blockout made from joined forms; it is not yet a continuous manifold retopologized character mesh.
- The armature is not yet a full Unity Humanoid skeleton. Limbs, clavicles, hands, fingers, feet, and IK controls still need to be added and weighted.
- FBX export was opened but not confirmed because Blender's native export dialog did not accept the final confirmation reliably.

## Next manual pass

1. Add mirrored upper/lower limb, hand/finger, and foot/toe bones.
2. Rename bones to Unity Humanoid conventions and verify mapping in Unity.
3. Rebind or manually weight-paint the mesh after the full skeleton exists.
4. Validate deformation in pose mode, then export FBX with Blender's Unity axis settings.
