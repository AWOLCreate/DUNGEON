Original mesh path:
`Assets/TestHumanoid/Hitem3d_TestRig.fbx`

What changed overnight:
- `Assets/Editor/TestHumanoidSetup.cs` points back to the original rigged mesh, not the mannequin.
- `Assets/Prefabs/PlayerHumanoid.prefab` and `Assets/Prefabs/HumanoidRigPreview.prefab` point back to the original mesh GUID.
- `Assets/Scripts/HumanoidPoseDriver.cs` now exposes separate weights for arm relax, arm swing, attack pose, and leg swing.
- Current arm defaults are tuned for the original mesh:
  - `relaxedArmPitch = -100`
  - `relaxedArmRoll = 60`
  - `relaxedForearmBend = 0`
  - `relaxedForearmRoll = 15`
  - `relaxedHandPitch = 30`
  - `armSwingWeight = 0.15`
  - `attackPoseWeight = 0`

Morning manual steps:
1. In Unity, reimport `Assets/TestHumanoid/Hitem3d_TestRig.fbx`.
2. Let scripts compile.
3. Delete the current player instance in Camp Scene.
4. Drag in a fresh `Assets/Prefabs/PlayerHumanoid.prefab`.
5. If the arms are still too high, inspect `HumanoidVisual > HumanoidPoseDriver` and adjust only these first:
   - lower `armRelaxWeight`
   - lower `armSwingWeight`
   - lower `attackPoseWeight`
6. If the silhouette is close but not right, tweak these next:
   - `relaxedArmPitch`
   - `relaxedArmRoll`
   - `relaxedForearmBend`
   - `relaxedForearmRoll`
   - `relaxedHandPitch`

Gameplay/UI smoke tests:
1. In Camp Scene, confirm the camp summary panel shows:
   - current health
   - gold
   - carried weight
   - permanent bonuses
   - next success reward
2. In Dungeon Scene:
   - look at loot you cannot carry and confirm the prompt shows `(Too Heavy)`
   - pick up and drop at least one item and confirm notice toasts queue instead of instantly overwriting each other
   - cross medium/heavy weight thresholds and confirm movement burden notices appear
   - enter and leave a slow zone and confirm you get environment slow / clear-footing notices
   - check the caravan status text for either reward preview or overnight-heal guidance
   - drop loot into and out of the caravan and confirm the notice explains current haul value / quota impact
3. In Guild Scene:
   - verify the summary panel shows projected quota after tray sale
   - verify the sell/leave messaging clearly tells you whether the cycle will pass or fail
   - drop loot onto and off of the guild tray and confirm the notice explains tray value / remaining quota after sale
4. Watch the top-center notice panel:
   - longer notices should wrap instead of clipping
   - turn-in/pickup/travel messages should appear in sequence
5. Check passive HUD readability:
   - health bar should show numeric health plus `STABLE` / `HURT` / `CRITICAL`
   - weight HUD should show `Light` / `Burdened` / `Heavy`
   - gold HUD should show current cycle number beside gold

Code build check run tonight:
- `dotnet build Dungeon.sln`
- result: build succeeded with warnings only

Backups/tools kept:
- `Assets/TestHumanoid/Hitem3d_TestRig.blend.pre_relaxed_pose_bake`
- `Assets/TestHumanoid/Hitem3d_TestRig.fbx.pre_relaxed_pose_bake`
- Blender helper scripts live in `Tools/`
