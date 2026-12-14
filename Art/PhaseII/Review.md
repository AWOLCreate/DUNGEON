# DUNGEON | Phase II review

**Play Mode regression passed in an isolated Unity 6000.4.1f1 copy. Human acceptance still open.** The open editor session and production environments were not driven or saved. 62 main-project scripts, configuration, pose data and scene files were compared by SHA-256 with the test project without mismatches.

## Play

Open [CombatLab](../../Assets/CharacterValidation/CombatLab.unity). V changes view. Move with WASD and sprint with Shift. Hold Left Ctrl to crouch. Tap it during a fast grounded run to slide. Release to request standing; the player remains low under a ceiling. Input, toggle mode, speeds, recovery, and eye height are exposed on FirstPersonController. The low channel is on the left at x=-10, with the slide wall on the right at x=11. Existing ramp, steps, benches, targets and gear remain. F7 plus Scene gizmos on the selected player shows posture and contact guides.

Use F on the middle bench, I to equip, Q to stow or draw. Click to chain, hold for heavy, right mouse to guard. Standing strikes and guard are intentionally unavailable during low posture, including recovery. The player can carry or equip a sword while crouched. Sliding also locks interactions and gear changes. No new skill purchase or mandatory resource.

## Actual captures

[Combat](Combat.mp4) and [crouch and slide](LowII.mp4) are silent sequences of Unity observation-camera frames, then repeated at half and quarter speed. Cuts separate scenarios, not continuous playthroughs. Slow playback repeats frames. [Individual combat frames](Combat/Frames) and [movement frames](LowII/Film) permit stepping without modifying global game speed. [Blender source](DUNGEON_PhaseII.blend), [boxing overlays](Poses0.png), [sword overlays](Poses1.png), [lower-body poses](Poses2.png). The sword itself is an instanced Unity asset, not baked into the mesh.

[Grip before](BeforeII/Grip.png) | [Grip after](AfterII/Grip.png). Rows for each attack: three-quarter, front, rear, two profiles, live camera, second oblique. Six columns sample ready, windup, early travel, contact, follow-through, recovery. Compare relative phases, not pixel registration: framing widened for the revised sword arcs. Singles are isolated for review in the batch scene. The videos and gameplay tests exercise real chains.

| Move | Previous | Current | Camera row 6 |
|---|---|---|---|
|Jab|[Before](BeforeII/Jab.png)|[After](AfterII/Jab.png)|[First person](AfterII/JabFP.png)|
|Cross|[Before](BeforeII/Cross.png)|[After](AfterII/Cross.png)|[First person](AfterII/CrossFP.png)|
|Hook|[Before](BeforeII/Hook.png)|[After](AfterII/Hook.png)|[First person](AfterII/HookFP.png)|
|Uppercut|[Before](BeforeII/Uppercut.png)|[After](AfterII/Uppercut.png)|[First person](AfterII/UppercutFP.png)|
|Haymaker|[Before](BeforeII/Haymaker.png)|[After](AfterII/Haymaker.png)|[First person](AfterII/HaymakerFP.png)|
|Cut|[Before](BeforeII/Cut.png)|[After](AfterII/Cut.png)|[First person](AfterII/CutFP.png)|
|ReturnCut|[Before](BeforeII/ReturnCut.png)|[After](AfterII/ReturnCut.png)|[First person](AfterII/ReturnCutFP.png)|
|Sweep|[Before](BeforeII/Thrust.png)|[After](AfterII/Sweep.png)|[First person](AfterII/SweepFP.png)|
|Cleave|[Before](BeforeII/Cleave.png)|[After](AfterII/Cleave.png)|[First person](AfterII/CleaveFP.png)|

[Lower](LowII/Lower.png) | [Crouched walk](LowII/Sneak.png) | [Stand](LowII/Stand.png) | [Slide entry](LowII/SlideEntry.png) | [Loop](LowII/SlideLoop.png) | [Recovery](LowII/SlideExit.png). No previous low clips existed.

## Diagnosis and corrections

1. The old PlayerAttack wrote camera FOV on every frame and requested a 3.5 degree increase on each strike. Sampled peak change was 2.9167 degrees after interpolation. Attack-specific yaw input attenuation also altered control feel. Both paths were removed. The camera is a child of PlayerCameraRoot on the controller, not a bone. The prefab brain uses UpdateMethod 2 and BlendUpdateMethod 1 and yields to third person. No attack noise, impulse, animated camera track or rig-driven root motion was required to reproduce the kick. Third-person blockage retracts the boom immediately but extends it gradually. The camera target lowers once from gameplay posture. View-model framing moves the entire local preview, not the camera or actual hit volumes.
2. Wayfarer mesh length and handle run on local Y; edges lie on X, face normals along Z. The grip root is near the middle of the handle. RightGrip remains attached to the humanoid hand. Weapon-specific post-rotation of +90 about local Y leaves grip translation and length unchanged. At ready the old X edge vector was (-.99,0,-.11); new X is (.09,-.60,.80), with Y (.07,.80,.59). The same transform drives sampling. White = grip/socket, green = length, red = edge, cyan = history. The mean absolute dot of tip travel with the edge axis in sampled active frames was .97 Cut, .89 ReturnCut, .77 Sweep, .96 Cleave. This is a direction diagnostic, not a guarantee against clipping. Sweep alignment falls to .57 toward the end.
3. The moving combat layer previously gave all attacks only .16 lower-body weight at full movement. No Unity Avatar Mask edit was needed. Moving-body contribution now ranges from .42 on Jab to .94 on the heavy moves, with authored hip, foot, torso, free arm and hand changes. The next action eases out of the actual preceding pose. The old Thrust slot is now Sweep. A continuous tangent carries through impact instead of easing to zero there. Normalized active windows and durations are on the existing data assets. This uses original keyed/baked Blender motion, not imported mocap or true motion matching.
4. The motor is the only source of travel. Dedicated armed and unarmed low poses use forward, back, lateral and idle samples, phase-mixed diagonals and turns. Transitions blend into/out of low poses and the slide loop; no character scaling. Both the motor and auxiliary capsule lower with a fixed bottom. Stand requests check the additional overhead volume with a filtered overlap query. A .25 standing step probe clipped the lintel in the first trial. Capping the low step at .055 let the player slide inside. Toggle state no longer leaks from hold mode.
5. Slides require actual and motor horizontal speeds of at least 4.5, grounded state and a fresh input. Initial direction is measured travel, not look. Gravity projected on the sampled surface modifies drag. Defaults: crouch speed cap 2, .18 s transition, 5 drag, 2 exit speed, 7 speed limit, 1.2 s duration, 45 degrees/s steering and .35 s recovery. Existing load penalties are not applied twice. Wall stalls, lost ground, jump requests and conflicting states terminate slides.

## Validation passes

- Technical: [original camera log](BeforeII.log), [before trace](BeforeII/Trace.csv), [after trace](AfterII/Trace.csv), [review log](IIFrames.log). 41 assertions passed including isolated poses, both views and no attack camera kick. Static attack trials showed zero measured position, angle and FOV change at logged precision.
- Visual: inspected Blender overlays and Unity contact sheets. Adjusted rear foot, free arm, wrist roll, curve continuity, first-person framing and camera framing for raised poses. The first reverse arc traveled almost perpendicular to the edge; corrected and resampled. Camera testing included misses, hits, obstructions, moving turns and view changes. [Travel log](IITravel.log): 54 assertions passed. Flat travel 3.161 m, uphill 2.214, downhill 4.164, wall stop 1.176. Passage travel 3.161 with clearance lock and automatic standing on exit. Heavy speed 2.197 did not start a slide.
- Integration: [147 passing assertions](IIRegression.log) including combo order at 1x/.5x/.25x, contact timing, occlusion, two targets, both cameras, equipment, upgrades, inventory, carrying weight, enemy death, carving, tray turn-in, ramp, steps and revival. [Gait](IIGait.log) measured [8,186 samples with no inverted knees](knees.txt) in the gait suite, not all slide or attack frames. Run PhaseReview.Low, PhaseReview.After, CombatLabCheck.Run and DungeonMotionCheck.Run separately via -executeMethod in an isolated Unity batch project without -quit. The Before capture is archival and requires the original project state.

## Scope and unresolved items

The measurements are automated Play Mode checks plus visual review of selected frames, not a complete manual review of every frame at every speed. No standalone build, physical keyboard/controller session, or full campaign playthrough was performed. Some extreme poses can take the hands or blade outside first-person view; no exhaustive mesh intersection or foot-slip proof. Stow/draw uses the shared clip in opposite directions with a socket swap rather than continuous hand-to-hip constraints. The low transitions are blends rather than separate one-off animations for every direction. The tested corridor is level; custom geometry, very fast spins and moving ceilings need additional review.

Unity reported an editor startup ArgumentOutOfRangeException in UnityEditor.Search.SearchDatabase, independent of the gameplay checks, as well as older editor warnings. Blender could not write a user thumbnail cache but saved the blend and rendered the review sheets. No claim of a clean editor console.

Reference access: the [YouTube video](https://youtu.be/dYOvsS_Cc-I?si=4AmPP4lHW-e8gxW6) and two kamitokatachi pages could not be opened. Academy/marketplace access was limited to public pages, not playable preview clips. Used the supplied illustrations, [Cosindra](https://cosindra.ai/motionsmith/free-animations/swords-melee-weapons), [Meshy](https://www.meshy.ai/pose-reference/sword/sword-slash), [Pose Reference](https://posereference.org/poses/action/), [Basic Motions](https://kevdev.itch.io/basic-motions) and [slide-to-crouch description](https://playermotion.games/animations/shooter-extras/unarmed-slide-to-crouch) for context. Technical references: Unity 6000.4 [controller](https://docs.unity3d.com/6000.4/Documentation/ScriptReference/CharacterController.html), [clearance](https://docs.unity3d.com/6000.4/Documentation/ScriptReference/Physics.CheckCapsule.html), [filtered capsule overlaps](https://docs.unity3d.com/6000.4/Documentation/ScriptReference/Physics.OverlapCapsuleNonAlloc.html). No licensed animation assets downloaded or purchased.

## Changes

- Assets/Scripts: ItemDefinition, MeleeContact, PlayerAttack, CombatController, CombatMoveset, DungeonGait, ThirdPersonAnimationTest, FirstPersonViewModel, InventoryPanel and new FirstPersonPosture partial class. StarterAssets/FirstPersonController/Scripts/FirstPersonController.cs remains the movement owner.
- Assets/Resources: Loadout/Wayfarer, Boxing, Sword and DungeonCombat.bytes. Assets/CharacterValidation/CombatLab.unity. Assets/Editor: CombatLabBuild, CombatLabCheck, PhaseReview.
- Art/PhaseII: author.py, plates.py, playback.py, timing, new Blender file, animation bank, evidence and [backups](Before). Original rig, weights, UVs, gameplay prefabs and old Blender master preserved.
