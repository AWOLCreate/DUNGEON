# DUNGEON | Player motion validation

**Verdict: knee direction corrected in the tested locomotion. Partial validation, not a production sign-off.**

## Open these files

- [DungeonMotion_v2.blend](DungeonMotion_v2.blend): single skinned character, editable actions. Walk selected. The older DungeonMotion.blend and MotionReview.blend are intermediate files, not the release.
- [KneeReview.blend](KneeReview.blend): separate 5-angle NLA review, skin above, bones below. Play from 1, 401 or 1201 for full, half or quarter speed. No helper duplicates in the game.
- [Gait.mp4](Gait.mp4): parallel walk, jog and run. Three seconds each at 1x, 0.5x and 0.25x; speed changes restart cycles. In-place by design.
- [Before walk](Before/ThirdPersonWalk.png), [before run](Before/ThirdPersonRun.png), [new walk](Unity/WalkGame.png), [new jog](Unity/JogGame.png), [new run](Unity/RunGame.png). Baseline from prior logs; not identical camera, load or scene. Failed intermediate inverted-knee render was rejected, not shipped.
- [Pivots](Joints.png), [leg profiles](KneeProfile.png), [thumb detail](Thumbs.png) (before above, after below; the wrist crop is only in the comparison). [Forward](Phases0.png), [back and lateral](Phases1.png), [idle and air](Phases2.png).
- Original Blender, Unity validation assets, resource prefab and changed pre-existing scripts are preserved under Before/. Original art and validation FBX were not overwritten.

## Pass 1: anatomy and skin

Measured rest sections and group extents. Previous normalization was already good, but the shin reached the sole, fingers influenced the wrist, the upper thigh reached the torso, and shoulder influence extended into the head. The old bind used a near-straight arm and arbitrary roll. Adjusted the chain centers and elbow pre-bend, shoulder, neck, femur, ankle and ball pivots, aligned hinge roll and repainted transitions in mesh space with neighbour smoothing. Shortened exposed thumb tips up to 10 mm at game scale with matching bone edits. No remeshing, arm/leg scaling or UV regeneration.

Blender: 76,588 vertices, original UV layer, manifold edges checked, 4 influences maximum. Unity import: valid Humanoid, 51 mapped, 82,571 split vertices, max 4 influences, normalization error 1.44e-7 or less. Same half-scale FBX import; nondeforming controls do not ship. Manual IK helpers retained but inactive; motion uses baked FK with an anterior knee pole. Not a validated live IK/FK switch.

The failed first bake used a parent-space bone vector for an armature-space target. Fixed using tail_local minus head_local. Rechecked evaluated joints independently, including 4 samples per frame. Both knees must project toward anatomical front relative to the hip-ankle line. [Raw Blender results](Knees.txt): no inversions. Walk flexion changed from 24-99 to 8-70 degrees after reducing crouch and heel over-lift; run peak about 131 degrees. This tests direction, not every possible skin intersection or the ragdoll.

## Pass 2: timing and deformation

Reference checks: [PM&R gait phases](https://now.aapmr.org/biomechanics-normal-gait/) and [measured knee kinematics](https://pmc.ncbi.nlm.nih.gov/articles/PMC7477710/). The walk covers about 62 degrees of knee excursion versus the study's 67.3-degree mean. It uses a brisk 54% stance, shorter than a normal-speed adult walk. This is not a motion-capture match.

The speed-only blend lacked direction, stance or stride synchronization. Rebuilt idle, walk, jog, run, backpedal, lateral steps, jump, landing and forward reach. Hip loading, shoulder counterrotation, relaxed wrist/finger follow, foot roll and toe travel are authored in Blender. The first sprint foot floated 21 mm; reverse toe contact cut 16 mm through the floor. Changed touchdown placement and pivot height. [Blender contact and loop checks](contact.txt) measure sampled supporting foot heights at integer frames, not continuous slip.

## Pass 3: Unity integration

The player still uses CharacterController, not root motion. The prefab's Humanoid Animator retains action events and the original controller as fallback. DungeonGait evaluates the selected rig's exact local quaternion tracks after Animator evaluation, masks upper-body actions, uses a dedicated timed forward reach for Attack and keeps gait on the lower body. It is not a generic retargetable clip library. Do not swap in another bind with the same names. Play Mode, not the old controller preview alone, shows the result. The jump responds to vertical velocity; no artificial input delay for a pre-jump crouch.

The 4 m/s light move is a jog, 6 m/s a run, 1.6 m/s heavy travel a walk. Load changes lean, cadence and gait; speeds and inventory thresholds unchanged. Ground offset now accounts for controller skin width rather than adding 15 mm to it. Denser baked samples reduced sprint interpolation penetration. Sole probes lift only the visual hips on blended poses, never the camera, controller or an airborne foot. No terrain-specific foot IK. Third-person center rays previously hit the player's capsule; reach now starts at player depth, excludes self and leaves first-person targeting intact.

Unity 6000.4.1f1 Play Mode, isolated copy, actual PlayerHumanoid prefab and controller on a flat floor. StarterAssets inputs injected, inventory weight set to 0%, 55% and 85%, attack method invoked. Tested starts, stops, turns, reversal, walking, jogging, sprinting, both strafes, backing up, jump, landing, attack, V-mode camera API, death and revival. Simulation at 1x, 0.5x, 0.25x; death and revival at 1x only. [Trace](Unity/trace.csv), [knee test](Unity/knees.txt). Recompute summary with `node Art/MotionLab/check.cjs Art/MotionLab/Unity/trace.csv`. Height is a sampled minimum over the skinned mesh, not per-foot pressure. Toe displacement is left-side only; rolling and rapid transitions are not a zero-slip guarantee.

### Final run measurements

- Both knees: 8,186 samples total outside death/revival, no backward folds; minimum forward projection 12.312 mm. This is a geometric check of actual Unity bone positions after blending, not a claim about perceived quality.
- Selected steady-phase sole samples across three speeds of playback: walk 1.52-3.41 mm, jog 1.35-3.42 mm, run 0.76-2.53 mm above the plane. Idle and stop 2 mm. The timing filter starts after 0.65 seconds. Toe, heel and ankle travel differ during rolling; not a full two-foot slip measurement.
- Rapid changes: 79 degrees of heading change per playback. Sampled minimum mesh height -0.8 to +30.37 mm, including airborne phases. Upper-body action observed, first-person and third-person switched, no self-hit reported in the final empty test arena. This did not test damage delivery on an enemy.
- Ragdoll: tightened knee and elbow limits, widened the body colliders to reflect the mesh, added palm/finger coverage and skipped own-capsule collisions after activation. The [final fall](Unity/DeathGame.png) stayed in view; [revival](Unity/ReviveGame.png) restored the standing body. **Unresolved:** approximately 15-21 mm of contact penetration at the lower leg in late fall samples. Not certified for all impacts.
- Gameplay build assets matched the isolated run by hash for the player resource, gait bank, live driver and FBX. The open Unity scene was not forced to reload. Stop and re-enter Play Mode after Unity finishes importing. Press V for third-person.

## Limits

Inspected Blender viewport, evaluated poses, cycle plates and Unity Play Mode camera captures. Desktop was in use, so no uninterrupted manual playback of every angle, frame and speed in both editors. The tests do not certify all deformations, equipment grips, slopes, stairs, diagonal sprint cadence, networking, enemy contact, item use or every interaction in the authored Guild, Camp and Dungeon scenes. The original gameplay scenes were not saved or replaced. The Unity editor intermittently logged a SearchDatabase indexing exception at startup, outside the gameplay stack. The test still ran. Blender background saves reported an external thumbnail cache write failure; reopening and rendering the saved files worked.
