# Anatomy and rig revision

Status: development asset, not production approved.

## Changes checked in rendered views
- Replaced overlapping upper/lower limb masses with continuous cross-section surfaces.
- Reduced calf bulges and smoothed ankle transitions.
- Reduced the shoulder ridge and thick neck transition.
- Reduced the upper-thigh flare and abrupt waist-to-pelvis narrowing.
- Added slight finger curvature and corrected test curl axes toward the palms.
- Replaced unwanted limb influence on the torso with blended spine/chest/hips weights.

## Checks performed
- Front, side, back and three-quarter neutral renders inspected.
- Bent elbow/knee, raised arms, crouch and finger curl renders inspected.
- Earlier diagonal torso deformation artifacts were visible and corrected in subsequent tests.
- One connected component; zero non-manifold edges.
- No unweighted vertices; at most four bone influences per vertex.
- FBX reimport preserved one mesh, one armature, 52 skeleton bones and one UV layer.
- Blender source has eight additional non-deforming IK target/pole controls.
- IK rest-pose joint drift measured below 0.001 model units on all four limbs.

## Controls
Select DUNGEON_Humanoid. Its custom properties LeftArm_IK, RightArm_IK,
LeftLeg_IK and RightLeg_IK blend between FK (0) and IK (1).
In Pose Mode, move CTRL_LeftArm, CTRL_RightArm, CTRL_LeftLeg or CTRL_RightLeg.
The corresponding POLE bones control the direction of the elbow/knee bend.
The FBX contains the deformation skeleton, not the later Blender control rig.

## Still not passed
- The dense voxel surface is not purpose-built animation topology. It has roughly 76k vertices.
- The UV map is an automatic initial unwrap, not a finished hand-laid character atlas.
- Full-range twists, extreme shoulder poses, hand contact and self-intersections require further checks.
- The model is an approximation of the supplied drawing, not an exact silhouette match.
- Unity Avatar creation, retargeting, in-game scale and controller placement have not been tested.
- No claim of manual weight painting or production-ready completion is made.
