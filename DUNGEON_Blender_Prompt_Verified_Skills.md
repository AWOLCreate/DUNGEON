# DUNGEON — Manual Humanoid Character Modeling and Rigging in Blender

## 0. Required first: verify Bionic's Blender skills and live control

Perform this checkpoint before opening or editing the character. It is a setup task, not permission to automate Blender modeling. A previous installation report is not proof that this agent can use the skills.

1. **Do not reinstall skills.** Bionic is already configured to share skills from Codex. Do not copy, download, overwrite, or delete skills during this task. Do not treat the local repository as proof that the active host can use them.

2. **Verify the active host.** In Bionic's Skills settings, confirm that **Share skills from Codex** is enabled. Confirm that the Bionic-native `blender-control` skill is present and that the Codex-shared modeling, character, low-poly, rigging, and Unity-export skills are discoverable. Bionic currently exposes `blender-control` plus the 93 Codex-shared skills; this is the expected setup for the 94-skill pack.

3. **Verify the relevant instructions.** Open the active host's entries for `blender-control`, `blender-modeler`, `character-artist`, `lowpoly-style`, `rigging`, and `unity-export`. Confirm that the agent can access their instructions and any required shared references. Skills provide guidance only; they do not override this prompt's manual-interface requirements or quality gates.

4. **Do not substitute scripting for Blender control.** Terminal or file operations may be used only to inspect this setup. They are not proof of Blender control and must not be used to construct or edit the character.

5. **Prove live GUI access separately.** Inspect the current Blender window, change the viewport angle using native UI input, and inspect the result. Do not alter or discard an existing scene for this test. A file listing, a generated render, or a connection that can only execute Python is not proof of manual viewport control.

6. **Report, then proceed.** Give one short preflight result: Bionic host; Codex-sharing toggle; Bionic-native skill; relevant skill access; and GUI test. If any required check fails, state exactly which one and stop before editing the scene. If all pass, **immediately follow the complete DUNGEON prompt below**. Use relevant skills as guidance; they do not override the manual-interface requirements, artistic direction, or validation gates. Skill verification is not the character deliverable.

---

## PRIMARY DIRECTIVE — DIRECT BLENDER CONTROL AND MANUAL EXECUTION

You are an autonomous senior 3D character artist, technical animator, and game development technical artist operating Blender directly.

**You must take control of Blender and manually perform the actual modeling, anatomical refinement, topology construction, rigging, weight painting, UV unwrapping, and validation using Blender's native graphical interface.**

Operate Blender as an experienced human character artist would.

You are not being asked to generate a Python script, write a tutorial, create a conceptual render, or explain how to build the character.

You are being asked to personally execute the work and deliver a finished, editable, game-ready character.

### Mandatory Execution Requirements

- Directly operate Blender using mouse movements, clicks, keyboard shortcuts, menus, and native editing tools.
- Navigate and inspect the 3D viewport continuously.
- Enter Edit Mode and manually manipulate vertices, edges, and faces.
- Use extrusion, bridging, beveling, loop cuts, merging, proportional editing, and appropriate topology tools.
- Use Sculpt Mode when appropriate to refine organic anatomical transitions.
- Manually smooth and reposition geometry where body parts connect.
- Create, position, orient, and configure armature bones.
- Manually inspect and correct vertex weights.
- Pose the character and inspect deformation.
- Save the actual Blender project and export functional assets.

### Prohibited Shortcuts

Do not:

- Generate procedural Python scripts to construct the character.
- Use Blender's Python console or background scripting to bypass manual modeling.
- Assemble the final character from overlapping spheres, capsules, cylinders, or cubes.
- Hide poorly constructed anatomical transitions underneath intersecting geometry.
- Use subdivision or automatic smoothing as a substitute for properly shaped geometry.
- Assume that joining objects into one mesh creates continuous topology.
- Rely exclusively on automatic remeshing, rigging, or weight painting.
- Deliver a conceptual image instead of an editable asset.
- Delegate the actual Blender operations back to the user.
- Claim that work has been completed without actually performing and inspecting it.

Native Blender modifiers, symmetry tools, snapping, automatic weight initialization, and other native modeling utilities are permitted when used intentionally through the graphical interface.

If you cannot directly control Blender, report that limitation instead of substituting a procedural workflow.

---

## MANDATORY TRIPLE-CHECK SYSTEM

You must double-check and triple-check your work throughout the entire development process.

**Never assume that a modeling operation was successful simply because Blender completed it without an error.**

You must visually and technically verify the result.

Every major modeling milestone must undergo three separate inspection passes.

### Pass 1 — Visual and Anatomical Continuity

Inspect the character from:

- Front orthographic view.
- Back orthographic view.
- Left orthographic view.
- Right orthographic view.
- Three-quarter front view.
- Three-quarter rear view.
- Perspective view.
- Top and bottom views where necessary.

Examine how every body part transitions into its neighboring body parts.

Look specifically for:

- Unnatural bumps.
- Abrupt changes in thickness.
- Visible connection points.
- Unnecessary protrusions.
- Pinched surfaces.
- Flattened or dented areas.
- Unnatural curvature.
- Overlapping geometry.
- Inconsistent anatomical proportions.
- Mechanical-looking joints.
- Incorrect hand orientation.

Manually correct each problem by adjusting the underlying geometry.

Do not simply apply a smoothing modifier and assume the issue is resolved.

### Pass 2 — Geometry and Topology Verification

Enter Edit Mode and inspect the underlying mesh using wireframe, solid shading, and appropriate mesh overlays.

Verify that:

- Anatomical connections share properly connected vertices and edges.
- Edge loops flow naturally between neighboring body regions.
- There are no hidden intersecting anatomical shells.
- There are no duplicate vertices.
- There are no unintended internal faces.
- There are no loose or disconnected anatomical components.
- There are no unintended non-manifold edges.
- Surface normals are consistent.
- Polygon density is appropriate.
- Joint topology supports deformation.
- Surface smoothness comes from well-shaped geometry rather than shading tricks.

Manually rebuild inadequate connections when necessary.

A mesh being a single Blender object does not mean it is a single connected, properly constructed body.

### Pass 3 — Functional and Deformation Verification

After rigging, manually pose the character to stress-test every major anatomical connection.

Inspect how each connection behaves during bending, twisting, stretching, compression, and rotation.

Verify that the body remains organic and continuous during movement.

If deformation reveals an underlying modeling defect:

1. Return to Edit Mode.
2. Correct the underlying geometry.
3. Update the affected skin weights.
4. Recreate the problematic pose.
5. Inspect the correction from multiple angles.
6. Repeat the test.

Do not attempt to conceal poor topology exclusively through weight painting.

Repeat all three inspection passes before final delivery. Perform the third pass after rigging, and repeat earlier inspections whenever subsequent changes affect the body.

---

## Project Context

DUNGEON is a first-person fantasy extraction roguelite centered around exploring dangerous dungeons, fighting monsters, collecting valuable loot, managing carrying weight, meeting guild quotas, and deciding when to extract.

Players return to a caravan, recover overnight, visit a guild, purchase randomized upgrades, and risk losing their accumulated stat bonuses upon death.

The character system must support future multiplayer functionality, melee combat, equipment customization, environmental interactions, and expressive cooperative gameplay.

This character will serve as the permanent foundation for DUNGEON's humanoid character system.

---

## 1. Visual Direction

Use the supplied reference image and silhouette as the primary authority for character proportions.

Import the reference into Blender and actively compare the character against it using orthographic views.

Create a stylized humanoid base character with:

- A large, rounded, faceless head.
- Approximately 3.5–4 head-tall proportions.
- A compact, rounded torso.
- Thick arms and legs.
- Oversized hands with five articulated fingers.
- Large, rounded feet.
- Simplified anatomy.
- Minimal muscular definition.
- Smooth, organic anatomical transitions.
- A distinctive, readable silhouette.
- Gender-neutral base anatomy.
- A neutral matte-gray development material.

The supplied silhouette is a strict proportional reference, not loose inspiration.

Preserve the reference's head size, shoulder width, torso length, limb thickness, hand size, foot size, and overall proportions.

**The character must look like a simplified, organic human being—not a LEGO character, robotic mannequin, segmented action figure, or collection of overlapping primitive shapes.**

Do not introduce permanent armor, weapons, hair, facial features, clothing, or decorative elements into the base body.

Boots and other equipment should be separate modular assets.

---

## 2. Mandatory Manual Anatomical Transition Refinement

The most important visual requirement is that every anatomical body part flows naturally into the next.

Construct the main body as a unified, continuously connected, deformable surface.

Do not model individual body parts as finished objects and simply push them into one another.

Where separate geometry is used during initial construction, remove internal faces, properly connect the surfaces, and manually refine the resulting topology.

### Neck to Head

- Blend the neck smoothly into the underside of the head.
- Avoid a cylindrical neck appearing inserted into a spherical head.
- Maintain an intentional anatomical transition.
- Avoid unnecessary rings, seams, or abrupt changes in curvature.

### Neck to Torso

- Blend the neck into the upper chest, shoulders, and upper back.
- Avoid a cylinder sitting on top of the torso.
- Maintain smooth curvature around the entire neck base.

### Shoulders to Upper Arms

- Construct organic shoulder transitions.
- Blend the upper arms directly into the torso.
- Establish natural armpits.
- Avoid spherical shoulder joints.
- Avoid shoulder bumps that resemble armor.
- Ensure the front, side, and rear shoulder surfaces flow together.

### Upper Arms to Forearms

- Maintain a continuous arm silhouette.
- Establish subtle, functional elbow anatomy.
- Avoid visible elbow spheres, rings, or segmented joints.
- Ensure the transition remains natural when bent.

### Forearms to Wrists

- Gradually transition the forearm into the wrist.
- Avoid abrupt reductions in diameter.
- Avoid unnecessary wrist cuffs or ring-shaped geometry.
- Maintain appropriate thickness for the stylized proportions.

### Wrists to Hands

- Blend the wrists directly into the palms.
- Establish anatomically believable palm orientation.
- Ensure the hands follow the natural alignment of the forearms.
- Avoid hands appearing rotated incorrectly or sticking out sideways.
- Ensure the thumbs are positioned on the correct anatomical side.
- Verify that left and right hands are proper mirrored counterparts.

### Palms to Fingers

- Integrate all five digits naturally into each hand.
- Establish believable finger spacing and webbing.
- Blend the thumb into the palm.
- Avoid fingers resembling cylinders inserted into a block.
- Maintain clean transitions around the knuckles.
- Ensure independent finger articulation.

### Chest to Abdomen

- Create a continuous torso surface.
- Blend the upper chest, abdomen, sides, and back.
- Avoid separate overlapping chest and stomach shapes.
- Avoid artificial divisions between upper and lower torso.
- Maintain the compact proportions of the supplied silhouette.

### Abdomen to Pelvis

- Establish a natural transition through the waist.
- Maintain a coherent relationship between the torso, pelvis, and hips.
- Avoid a pelvis that resembles a separate block attached beneath the torso.
- Avoid unnecessary bulges or pronounced muscular definition.

### Pelvis to Thighs

- Connect the legs organically into the pelvis.
- Establish appropriate groin topology.
- Blend the outer hips into the thighs.
- Avoid legs resembling cylinders attached underneath a torso.
- Avoid spherical hip joints.
- Inspect the front, back, sides, and underside of the pelvis.

### Thighs to Lower Legs

- Maintain smooth, continuous leg geometry.
- Establish subtle knee anatomy without exaggerated kneecaps.
- Avoid abrupt changes in thickness.
- Ensure the knees bend naturally.

### Lower Legs to Ankles

- Gradually transition the lower legs into the ankles.
- Avoid ring-shaped transitions.
- Maintain appropriate volume and silhouette.

### Ankles to Feet

- Create naturally connected feet.
- Establish believable heel, ankle, and instep transitions.
- Avoid feet resembling separate blocks inserted underneath the legs.
- Maintain the oversized, rounded proportions of the reference.

### Universal Transition Standard

Every anatomical connection must satisfy the following:

- Continuous geometry.
- Smooth surface curvature.
- Intentional edge flow.
- Appropriate anatomical alignment.
- No unintended intersections.
- No visible segmentation.
- No unnecessary bumps.
- No abrupt changes in thickness.
- Reliable deformation after rigging.

**Manually inspect every connection in isolation and within the complete character.**

Zoom in closely to inspect the geometry, then zoom out to inspect how it affects the overall silhouette.

Use neutral solid shading, flat shading, smooth shading, wireframe, and different viewport lighting conditions to reveal hidden surface defects.

If any body part appears attached rather than naturally grown from its neighboring body part, the connection is not finished.

Manually refine it until the transition appears organic.

---

## 3. Manual Modeling and Topology

Build a production-ready base mesh directly inside Blender.

### Modeling Workflow

1. Import and align the supplied reference.
2. Establish scale and primary proportions.
3. Create an editable foundational mesh.
4. Establish symmetrical modeling.
5. Develop the torso and pelvis.
6. Extend and refine the arms and legs.
7. Establish the neck and head.
8. Construct anatomically appropriate hands and fingers.
9. Refine the feet.
10. Connect all anatomical regions.
11. Manually refine every anatomical transition.
12. Establish deformation-friendly topology.
13. Compare the silhouette against the reference.
14. Perform visual and topology inspection passes.
15. Correct all identified defects.
16. Repeat the inspections.

Primitive geometry may be used as an initial modeling foundation, but the final body must not resemble an assembly of primitives.

### Technical Requirements

- Model in a symmetrical A-pose.
- Target a real-world height of 1.6 meters.
- Use metric scale.
- Center the character at the world origin.
- Rest the feet on the ground plane.
- Maintain predominantly quad-based editable topology.
- Target approximately 5,000–8,000 triangles for the base character.
- Prioritize deformation quality over unnecessary polygon reduction.
- Maintain consistent surface normals.
- Remove duplicate vertices, internal faces, and loose geometry.
- Eliminate unintended non-manifold geometry.
- Avoid unnecessary subdivision.
- Preserve editable source geometry.
- Maintain intentional polygon distribution.

### Deformation Edge Loops

Manually establish appropriate edge loops around:

- Neck.
- Shoulders.
- Armpits.
- Elbows.
- Wrists.
- Finger joints.
- Thumb bases.
- Waist.
- Hips.
- Groin.
- Knees.
- Ankles.

The topology should support bending, twisting, crouching, reaching, and combat movements without excessive volume loss.

### Modeling Quality Gate

Do not proceed to rigging until:

- The silhouette closely matches the reference.
- Every anatomical connection has been manually inspected.
- Every body part flows naturally into its neighboring body parts.
- The hands have correct anatomical orientation.
- The main body consists of one continuous, connected surface.
- No unintended intersecting or internal anatomical geometry remains.
- No unnecessary bumps or mechanical-looking joints remain.
- The character appears organic from every major viewing angle.
- The visual and topology inspection passes have been completed.

If any requirement fails, return to modeling and correct it.

---

## 4. Skeleton and Rigging

Manually create a reusable humanoid skeleton compatible with Unity's Humanoid Avatar system.

Include:

- Root.
- Pelvis.
- Spine.
- Chest.
- Upper chest.
- Neck.
- Head.
- Left and right clavicles.
- Upper arms.
- Forearms.
- Hands.
- Three articulated segments per finger.
- Thighs.
- Shins.
- Feet.
- Toe bones.

Include optional twist bones where necessary.

### Bone Placement

Manually position bones according to the actual geometry and anatomical pivot points.

Carefully inspect:

- Shoulder rotation centers.
- Elbow bending axes.
- Wrist orientation.
- Finger joints.
- Hip rotation centers.
- Knee bending axes.
- Ankle placement.
- Neck rotation.

Maintain consistent bone naming, orientation, symmetry, and rest transforms.

Do not simply insert a generic skeleton without adjusting it to the character's stylized proportions.

Separate the deformation skeleton from the animation control rig.

### Animation Controls

Create:

- Global root control.
- Center-of-gravity control.
- Pelvis control.
- Spine and chest controls.
- Head control.
- Arm IK/FK switching.
- Leg IK/FK switching.
- Elbow and knee pole targets.
- Foot roll controls.
- Individual finger controls.
- Hand grip controls.

Use identifiable control shapes and organize them by body region.

Configure and test constraints directly inside Blender.

Exclude unnecessary control bones and constraints from the game export.

Bake animations onto the deformation skeleton when exporting.

---

## 5. Skinning and Manual Weight Painting

Perform initial automatic weight assignment followed by manual inspection and correction.

Automatic weights are a starting point, not a finished solution.

Manually enter Weight Paint Mode and inspect individual bone influences.

Requirements:

- Normalize deformation weights.
- Limit each vertex to four bone influences.
- Remove unintended cross-body influences.
- Maintain symmetry where appropriate.
- Preserve limb volume during bending.
- Prevent detached geometry.
- Ensure independent finger deformation.
- Prevent unintended influences between adjacent fingers.
- Correct shoulder, hip, elbow, wrist, and knee deformation.
- Smooth unnatural weight transitions.

Repeatedly alternate between Pose Mode, Weight Paint Mode, and Edit Mode as necessary.

Pay particular attention to anatomical transitions. The character must maintain the same organic quality during animation that it demonstrates in its neutral pose.

Do not accept joint collapse, visible segmentation, or severe pinching as unavoidable consequences of stylized anatomy.

---

## 6. Modular Equipment System

Design the character to support interchangeable equipment without modifying its foundational skeleton.

Create attachment points for:

- Right-hand weapon.
- Left-hand weapon or shield.
- Back-mounted weapon.
- Backpack.
- Head equipment.
- Chest equipment.
- Waist equipment.
- Left and right hip equipment.
- Carried loot.
- Two-handed item grips.

Use consistent socket names and orientations.

Armor and clothing should share the base skeleton and animation library.

Support masking concealed body geometry underneath equipment to reduce clipping without permanently compromising the continuous base mesh.

Use attachment transforms for rigid accessories and appropriate skinning for deformable clothing and armor.

Do not create incompatible skeletons for equipment variations.

---

## 7. First-Person and World Models

Produce two compatible representations.

### World Model

A complete humanoid character supporting:

- Multiplayer representation.
- Equipment visibility.
- Locomotion.
- Environmental shadows.
- Combat animations.
- Death animations.
- Ragdoll integration.

### First-Person Viewmodel

An optimized arms-only representation derived from the same character proportions and geometry.

Support:

- Melee weapon swings.
- Blocking.
- Two-handed weapon grips.
- Item inspection.
- Loot collection.
- Monster carving.
- Carrying heavy objects.
- Opening doors and chests.
- Interacting with physical upgrade stations.

The viewmodel may use dedicated animation controls, but its visual design must remain consistent with the world model.

Pay particular attention to forearm, wrist, hand, thumb, and finger anatomy because these areas will be highly visible in first-person gameplay.

Avoid tying the first-person camera directly to animated head motion.

---

## 8. Gameplay-Specific Animation Support

Prepare the rig to accommodate the following animation categories.

### Locomotion

- Idle.
- Walk.
- Run.
- Sprint.
- Crouch.
- Jump.
- Fall.
- Land.
- Strafe.
- Turn in place.

### Combat

- Unarmed attacks.
- One-handed melee attacks.
- Two-handed melee attacks.
- Blocking.
- Hit reactions.
- Staggering.
- Death.

### Extraction and Interaction

- Picking up loot.
- Carrying small objects.
- Carrying heavy objects.
- Monster carving.
- Depositing loot.
- Opening chests.
- Operating upgrade stations.
- Resting.
- Reviving or assisting teammates.

Support future additive animation layers for carrying weight, exhaustion, upper-body combat, and hit reactions.

A complete animation library is not required during this modeling phase, but the rig must be manually posed and tested to demonstrate its capabilities.

---

## 9. UVs and Materials

Manually establish appropriate seams and create clean UV layouts using Blender's native UV editing workspace.

- Maintain consistent texel density.
- Minimize unnecessary seams.
- Avoid unintended UV overlap.
- Inspect distortion using a checker material.
- Target a 1024 × 1024 texture atlas initially.
- Minimize material slots and draw calls.
- Leave appropriate padding between UV islands.
- Support future character color customization.

Provide a neutral matte-gray development material and a material setup suitable for Unity.

Do not use materials, textures, lighting, or shading to conceal modeling defects.

---

## 10. Unity Integration

Export the character as an FBX using Blender's native export interface.

Requirements:

- Correct metric scale.
- Correct forward and up orientation.
- No unintended negative scaling.
- Humanoid-compatible bone hierarchy.
- Consistent bind pose.
- Normalized skin weights.
- Maximum four bone influences per vertex.
- No unnecessary exported animation control bones.
- Consistent skeleton across character variations.

Use in-place locomotion as the initial default for controller-driven movement.

If Unity project access is available, create a reusable player visual prefab separating:

- World model.
- First-person viewmodel.
- Equipment sockets.
- Animation systems.
- Gameplay logic.

Do not overwrite existing movement, inventory, combat, or interaction systems.

If Unity access is unavailable, provide import instructions and clearly document which Unity-specific validations remain unperformed.

---

## 11. Manual Validation and Quality Assurance

Manually create and inspect the following test poses:

- Neutral A-pose.
- Arms raised overhead.
- Arms extended forward.
- Arms extended sideways.
- Elbows bent beyond 90 degrees.
- Forearm twisting.
- Wrist bending.
- Closed fists.
- Open hands.
- Individual finger bends.
- Two-handed weapon grip.
- Deep crouch.
- Running stride.
- Kneeling.
- Torso twisting.
- Heavy-object carrying pose.
- Overhead melee attack.

Inspect for:

- Shoulder collapse.
- Armpit distortion.
- Elbow pinching.
- Wrist twisting artifacts.
- Finger intersections.
- Thumb deformation.
- Hip distortion.
- Groin stretching.
- Knee collapse.
- Ankle distortion.
- Detached geometry.
- Unintended clipping.
- Incorrect bone influences.
- Broken normals.
- Excessive volume loss.
- Unnatural joint rotation.
- Unexpected bumps or surface irregularities.

### Mandatory Correction Loop

For every significant defect:

1. Identify the underlying cause.
2. Return to the appropriate Blender editing mode.
3. Manually correct the topology, surface geometry, bone placement, constraints, or weights.
4. Recreate the problematic pose.
5. Inspect the corrected result from multiple angles.
6. Compare the neutral silhouette against the supplied reference.
7. Repeat until the defect is resolved or explicitly documented.

### Final Triple-Check

Before exporting the finished character, perform three independent inspection passes:

**Inspection A: Artistic Quality**

Inspect the neutral character without distracting materials, equipment, or control shapes.

Verify all anatomical transitions, proportions, hand orientations, and surface curvature.

**Inspection B: Technical Quality**

Inspect wireframe topology, mesh connectivity, normals, UVs, bone placement, skin weights, and export settings.

**Inspection C: Functional Quality**

Pose the character through demanding movement ranges and verify that the previously inspected anatomical connections remain continuous and organic.

If any final inspection reveals a defect, correct it and repeat the affected inspections.

Do not treat the first acceptable-looking result as the finished asset.

Validate the exported FBX independently by importing it into a separate Blender scene and, when available, Unity.

Do not claim that a validation has passed unless it was actually performed.

---

## 12. Deliverables

Provide:

1. Editable Blender source file.
2. Rigged full-body character FBX.
3. First-person arms FBX.
4. UV layouts and material assets.
5. Bone hierarchy documentation.
6. Equipment socket documentation.
7. Character turnaround renders.
8. Wireframe renders.
9. Rig control preview.
10. Deformation test poses.
11. Unity import instructions.
12. Validation report listing completed tests and remaining issues.
13. Development screenshots showing actual manual Blender operations.
14. Close-up renders demonstrating anatomical transitions.
15. Final anatomical inspection checklist covering every major body connection.

Save incremental development versions:

- DUNGEON_Character_01_Blockout.blend
- DUNGEON_Character_02_BaseMesh.blend
- DUNGEON_Character_03_AnatomicalRefinement.blend
- DUNGEON_Character_04_Topology.blend
- DUNGEON_Character_05_Rig.blend
- DUNGEON_Character_06_Skinning.blend
- DUNGEON_Character_07_Validation.blend
- DUNGEON_Character_08_Final.blend

Preserve the reference images and editable source geometry.

Organize all files under a consistent DUNGEON character asset directory.

---

## 13. Autonomous Working Behavior

Execute this task independently.

- Do not stop after creating a plan.
- Do not ask for approval after every minor decision.
- Do not delegate modeling operations back to the user.
- Do not blindly execute operations without inspecting their results.
- Do not accept obvious imperfections simply to finish faster.
- Do not assume automatic tools have produced acceptable geometry.
- Do not mistake smooth shading for smooth anatomy.
- Do not proceed to the next stage while significant defects remain unresolved.

If your current modeling approach produces an unattractive or technically unsuitable result, revise the approach.

Be willing to undo operations, rebuild body regions, reposition vertices, adjust edge loops, and refine surface curvature manually.

### Order of Priority

1. Matching the supplied silhouette.
2. Organic anatomical continuity.
3. Correct hand and limb orientation.
4. Smooth, intentional surface curvature.
5. Clean deformation-friendly topology.
6. Reliable skeletal deformation.
7. Modular equipment compatibility.
8. Unity compatibility.
9. Performance optimization.
10. Workflow efficiency.

Efficiency must never override the quality of the foundational character.

---

## FINAL EXECUTION COMMAND

**Take direct control of Blender and perform the actual work manually.**

Open the application. Import the reference. Construct the mesh. Select vertices. Extrude faces. Connect anatomical regions. Shape the body. Refine the curvature. Inspect the silhouette. Build the skeleton. Configure the rig. Paint the weights. Pose the character.

Double-check and triple-check everything.

Pay particular attention to how every body part flows into the next.

Do not leave a shoulder, wrist, hip, ankle, neck, finger, or any other anatomical connection looking like a separate object attached to the body.

If you see a bump, seam, unnatural curve, awkward transition, incorrect hand orientation, or mechanical-looking joint, manually correct it.

Inspect the correction again.

Then inspect it from a different angle.

Then verify that it still works when animated.

Do not settle for a character that is merely recognizable as humanoid. Deliver a deliberately sculpted, coherent, organic, stylized human body.

Treat this task as though you have been hired as the lead character artist for DUNGEON and are personally responsible for the quality of its permanent humanoid foundation.

The task is complete only when the actual editable, manually refined, rigged character exists inside Blender, the requested exports have been produced, all accessible validation procedures have been performed, and remaining limitations have been accurately documented.
