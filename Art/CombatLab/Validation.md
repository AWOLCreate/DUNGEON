# DUNGEON | Combat and movement review

Playable Unity integration for the existing PlayerHumanoid. Tested in a separate Unity 6000.4.1f1 project, not a production sign-off. The open production scene was not switched, saved or put into Play Mode. Source path names below are relative to the project root unless linked.

## Try it

Open [CombatLab.unity](../../Assets/CharacterValidation/CombatLab.unity) and press Play. The lab uses the same player and character prefabs as the game. The pack opts out of run persistence. Test on a fresh Play session, not during a live run.

- WASD moves; Shift sprints when available. V toggles first/third person. Wheel adjusts chase distance.
- Start empty handed. Tap left mouse to strike, tap again during each motion for Jab, Cross, Hook, Uppercut. Hold for a heavy; hold right mouse for frontal guard. A clickable station under the reticle retains priority.
- Aim at the sword on the middle bench, press F. I opens the pack. Select Wayfarer, Equip, then close with I or Escape. Use the same attack input for Cut, ReturnCut, Thrust or hold for Cleave. Q stows/draws. Stowing or unequipping restores boxing.
- The left bench has five ore, the right bench has heavy cargo and the Ward charm. Try equipping Ward to Off Hand, then removing it. Move/merge uses two clicks; split halves a stack. G drops one unequipped unit. Drop stack needs free space. The pack does not pause the world.
- Walk around the benches to reach the three damageable dummies. Use the left ramp, right steps and wall to check travel and occlusion. F7 toggles diagnostics; enable Scene gizmos and select the player for sweeps. Blue = actual velocity, green = desired, yellow = forecast, white = facing, cyan = IK anchor.
- In generated dungeons the first guarded-parts spawn also places one Wayfarer. A layout with no guarded-parts spawn does not guarantee a sword. No new camp purchases or automatic gear on quota success.

## Evidence

[Unity combo recording](Combos.mp4) plays the two attack sequences from a fixed observation camera at 1x, 0.5x and 0.25x. They are concatenated, not a single continuous playthrough. The target in the recording is a pair of invisible test colliders. Slow motion repeats captured frames. Gameplay timing at reduced time scales was tested independently.

[Prior attack](Before/Attack90.png) | [New jab](Unity/Jab90.png) | [Hook](Unity/Hook140.png) | [Uppercut](Unity/Uppercut90.png) | [Sword](Unity/Cut140.png) | [First person](Unity/CleaveView.png) | [Chase camera](Unity/JabView.png) | [Ramp](Unity/Ramp.png) | [Steps](Unity/Steps.png). Prior and current captures differ in lighting, pose, camera and environment.

[Boxing](Poses0.png), [sword arm poses](Poses1.png), [guard and reactions](Poses2.png) show evaluated Blender meshes and bone overlays. Sword geometry is a Unity attachment, not embedded in Blender. [Editable rig and actions](DUNGEON_Combat.blend) is based on [the previously repaired rig](../MotionLab/Validation.md). No new mesh, UV, bind or skin-weight changes in this combat revision.

## Architecture

- Starter Assets FirstPersonController owns capsule travel. Movement responds to analog magnitude, load, attack allowances and impulses. It does not treat arbitrary displacement as movement input. In free third person the visual turns toward predicted travel; guard, attacks, drawn gear and first person retain directed facing.
- DungeonGait combines measured velocity, desired velocity, a short lookahead, acceleration, turn rate and contact phase with distance-paced cardinal gait samples. GroundedFeet estimates short planted intervals, samples ground normals and solves two leg segments with an anterior knee pole. The authored strike controls planted poses; movement retains a leg layer. No animation root translation drives the collider. This is phase-aligned directional blending, not database motion matching. No reference video was available for quantitative comparison.
- PlayerAttack keeps contextual interactions and dispatches input to one CombatController per player. AttackDefinition stores timing windows, strike source, reach, target mask, movement, turn and damage settings. A normalized clock and a single queued input control attack progression. Contact is evaluated after the gameplay pose. MeleeContact sweeps hand or sampled weapon positions between active frames, rejects self, tests obstruction and filters by Health once per move. EnemyAI and player hits share Health.ReceiveHit. Existing death and ragdoll logic retains authority.
- FirstPersonViewModel uses an arm crop of the same skinned character with camera-local pose proxies; it never performs damage. Third person shows the owning actor and attached item. Attack pose, turn and weight are computed once.
- Inventory is the only pack. Entries store unit value/weight, quantity, definition and equipment flags. Snapshots clone entries. Equipped entries are not copied into a second collection. Modifiers are recomputed, not accumulated; guild damage remains separate. Hooks cover weapon power/speed, bonus damage, defense and guard. The Ward is a stat charm without a second hand mesh.
- Edit [Boxing](../../Assets/Resources/Loadout/Boxing.asset), [Sword](../../Assets/Resources/Loadout/Sword.asset) or [Wayfarer](../../Assets/Resources/Loadout/Wayfarer.asset) through the Inspector. For variants duplicate the definition and pickup prefab, assign a unique id, link both directions, and assign the equipped model and a valid moveset. Clip names must exist in the baked bank. New choreography requires adding actions and rebaking that bank for this exact skeleton; item variants reusing clips do not require a controller rewrite.

## Validation

1. Functionality: first trial had zero contacts. Instrumentation exposed movement feedback from external controller displacement. Fixed motor velocity ownership and adjusted test spacing to avoid initial overlap. Verified single-hit filtering with overlapping target colliders, wall occlusion, a sweep across two distinct targets, damage interruption, guard direction, switching restrictions, rapid repeated inputs and one buffered successor. Corrected an old missing hit-marker sprite reference.
2. Motion and anatomy: reviewed Blender poses with and without bone overlays and sampled Unity perspectives. Revised digit curl, thumb opposition and grip alignment. [Gait test](Gait/knees.txt) measured 8,186 knee samples across three playback speeds, none behind the visual-facing hip-to-ankle plane, minimum forward projection 12.311 mm. This covers the gait suite, not every combat or ragdoll frame. [Trace](Gait/trace.csv).
3. Integration: [Unity Play Mode log](CombatLabQA.log), 138 assertions passed, zero assertion failures. At 1x, 0.5x and 0.25x the unmodified four punches did 61 total damage and the three sword moves did 74. Heavy moves did 22 and 41; an obstructed jab did zero. Checked aimed pickup via the player handler, equip through inventory while open, stow/draw, split/merge, capacity and weight rejection, repeated equip, incompatible hands, snapshot restore, drop/recollect, heavy speed 4 to 1.6, eight directions, analog circle and figure eight with attacks, stopping, ramp and stair ascent, death/revival. Exercised EnemyAI death, Carvable, SellZone, RunManager payout and a funded combat upgrade in the lab. The training purchase was funded separately; this was not an economy balance test.

Run CombatLabCheck.Run and DungeonMotionCheck.Run separately via Unity batch -executeMethod in a disposable copy without -quit. They enter Play Mode, drive gameplay handlers and exit. CombatLabBuild.Build is a one-time generator guarded against rebuilding over the distributed data; not required to play.

## Limits

- Automated Play Mode input and selected visual frames do not substitute for a human playthrough. Not every frame, joint, UI pointer action, multiplayer case or complete camp/dungeon/guild trip was verified. No standalone build or network replication tested. Live campaign spawning and station selection still merit a playthrough.
- Short contact locks cannot guarantee zero sliding or exact toe clearance on every stair. Finger/handle intersection and guard clearance near the large head still merit close-up review. Draw/stow uses a shared transition and immediate socket swap, not continuous hand-to-hip constraint tracking. Extra weapon classes are extension points only. Scene ownership of inputs, existing HUD and run state is still local.
- Some Unity batch starts report an editor SearchDatabase index exception during startup and obsolete-API warnings in older validation tools. The assertions ran after startup; the count is not a claim that every editor message was clean.

## File inventory

New: Assets/Editor/CombatLabBuild.cs, CombatLabCheck.cs, Assets/CharacterValidation/CombatLab.unity, Assets/Resources/DungeonCombat.bytes, Assets/Resources/Loadout/ (definitions, icons, materials, model and pickups with metadata), Assets/Scripts/CombatController.cs, CombatMoveset.cs, MeleeContact.cs, ItemDefinition.cs, InventoryPanel.cs, GroundedFeet.cs. Art/CombatLab holds source, poses, recordings, logs, backups and the Blender authoring/preview helpers actions.py, plates.py and playback.py.

Updated: Assets/Editor/DungeonMotionCheck.cs, Assets/StarterAssets/FirstPersonController/Scripts/FirstPersonController.cs and Assets/Scripts/{CaravanZone, CombatFeedbackUI, DungeonGait, DungeonGenerationDirector, EnemyAI, FirstPersonViewModel, Health, InteractionPromptUI, Inventory, LiveCharacterAnimation, LootItem, LootItemData, LootLookUI, PlayerAttack, SellZone, ThirdPersonAnimationTest}.cs. Baselines in Before/ include gameplay scripts, motor, gait bank, rig and attack screenshot.
