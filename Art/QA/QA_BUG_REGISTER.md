# QA bug register

Severity: P0 game-breaking or data loss / P1 major gameplay or multiplayer / P2 significant quality or function / P3 minor or polish / P4 future.

"Confirmed" means reproduced by a test that was run, with the log named. "By inspection" means the code path was read end to end and the outcome follows from it, but no test reproduced it. "Suspected" items are at the bottom and are not defects until someone reproduces them.

All tests ran in `.QAMirror`, a copy of the main project refreshed between 22:48 and 22:56 on 2026-12-13 (the time of each run is in `QA_TEST_RESULTS.md`).

| ID | Sev | Title | Status | Owner |
|---|---|---|---|---|
| QA-001 | P2 | Dropping an item and picking it up erases its wear (free repair) | **Fixed and verified** 23:37 (suite 20) | QA |
| QA-002 | P3 | Loot dropped beside the caravan gains 18% value overnight at no risk | **Fixed and verified** 23:37 (suite 21) | QA |
| QA-003 | P3 | Creatures can climb 0.75 m ledges, the player 0.25 m: NavMesh routes the player cannot follow | **Fixed and verified** (suites 17, 23) | QA |
| QA-004 | P3 | Kista layouts vary in detail but not in shape | **Fixed and verified** (suites 16, 22) | QA |
| QA-005 | P3 | Many sound cues carry almost no energy above 4 kHz; four combat cues start late | Late starts **fixed and measured**; brightness **still open, needs a listener** | QA / user |
| QA-006 | P3 | Rehearsal capture `crew-P0-returned.png` is a black frame | Fix applied, **not verified** (needs a two-process rehearsal) | QA / S-Dungeon |
| QA-007 | P4 | `Debug.Log` on every hit, gold change and pickup in runtime code | **Fixed** (compiles; by inspection) | QA |
| QA-008 | P3 | Crouched side-step clips travel the wrong way (`LowLeft`/`LowRight` swapped) | Fixed in code, **not seen in play** | QA |
| QA-009 | P3 | No hand shape is a closed fist; strikes and sword grips hold one half-closed shape throughout | **Fixed**, measured and rendered (suite 19) | QA |
| QA-010 | P3 | Run cycle holds both arms out in front; no arm swing | **Fixed**, measured and rendered (suite 19) | QA |
| QA-011 | P3 | Upper-back bulge behind the shoulder when an arm reaches forward | **Fixed** in the model, rendered in Blender; will be lost if a new hand export overwrites the FBX | QA / S-Dungeon |
| QA-012 | P4 | Walk, back, strafe and crouch cycles: feet cover 12-24% less ground than the body | **Withdrawn: QA measurement error.** One real part fixed (run and jog legs fell short of the ground by up to 3.7 cm) | QA |
| QA-014 | P1 | Seven scripts had no `.meta` in the main project; a carried torch or lantern gave no light outside the developer's test copy | **Fixed** by S-Dungeon, verified (suite 36) | S-Dungeon |
| QA-013 | P4 | First-frame jumps in `BoxRecoil`, `SwordRecoil` and the feints | **Fixed** and measured (suite 19); `SlideKick` left as authored | QA |

Re-checked 2026-12-13 23:03: QA-003 and QA-004 are **not fixed**. `KistaPlan.cs`, `KistaWorld.cs`, `KistaArchitecture.cs`, `GenerationProfile.cs` and `NavMeshAreas.asset` are byte-identical to the snapshot the suites ran on (`agentClimb: 0.75`; side rooms still placed at `pos.x=-41`; `Bend` still only reachable when `bow!=0`). QA-001 and QA-002 also unchanged (`LootItem.cs` has no wear field; `RunManager` has no `Loose` test).

No P0 or P1 defect has been confirmed so far.

---

## QA-014 | P1 | Scripts without a `.meta` in the main project: a carried torch or lantern gave no light on any fresh import

- **Status:** Fixed by S-Dungeon 2026-12-14 00:12, verified by QA 00:13 (suite 36).
- **Found by:** QA's first-person capture showing a torch with no flame while S-Dungeon's own lab showed one.
- **Cause:** `Assets/Scripts/LightSource.cs` (and six other scripts: DungeonDirector, CombatClash, CreatureSenses, MonsterSenses, MonsterScavenge, MonsterTemper) had no `.meta` file in the main project. Each Unity project that imported them invented its own GUID. The light prefabs reference `LightSource` by the GUID from S-Dungeon's `.MotionTest`, so in any other copy of the project, including the main one on first import and QA's mirror, the component was a missing script: no light, no flame, nothing for creatures to react to.
- **Fix:** the seven `.meta` files copied from `.MotionTest` into `Assets/Scripts/`.
- **Evidence:** before, suite 35: no `LightSource` and no particle system under the carried model. After, suite 36: carried light lit, first-person copy lit, 13 live particles; `Evidence/FirstPerson/carry-torch.png`.
- **Consequence for earlier QA results:** every QA dungeon-scene run before 00:12 ran with no working player light. The walk, overnight and economy suites do not depend on light, so their results stand; nothing QA has reported about light, dropped lights or creatures reacting to light exists yet.
- **Closed 00:16:** S-Dungeon copied the remaining 33 `.meta` files; QA checked every file and folder under `Assets` and none is without one. What they were, for the record (33 files, checked 00:13): ten editor test scripts under `Assets/Editor` (PhaseIX*, PhaseVIIIClash, PhaseVIIIMeet), 21 combat cues under `Assets/Resources/Resonance/Combat` (Armor, ClashFist, ClashSteel, ClashWood, Execute, Glance, Weak), `Assets/Resources/DungeonClash.bytes` and `DungeonHold.txt`. These are loaded by name, not referenced by GUID from a prefab or scene as far as QA can tell, so they work in every copy; their import settings (the cues especially) are whatever each project defaults to. Owner: S-Dungeon.
## Fix round, 2026-12-13 23:20 to 23:45

The user instructed: "I want every issue fixed, even if it requires reprogramming or remodeling". What was done, per issue. "Verified" means a QA suite that failed or measured the defect before now passes on the main tree as synced at 23:36. Files are listed in `FILE_OWNERSHIP.md`; originals of replaced binaries are in `Art/QA/Work/Backup-2026-12-13`.

| Id | What was changed | Evidence after the change | What is not proven |
|---|---|---|---|
| QA-001 | `LootItem` keeps `wear` through `GetData`/`SetData` | Suite 20: wear 96 before drop, 96 after pick-up; 1,500 random inventory operations, 0 violations | A guest's pick-up over the network (no two-process run by QA) |
| QA-002 | `AmplifyLooseDungeonLootValues` skips loot marked `Loose` (put down by a player) | Suite 21: value 12 before the night, 12 after | - |
| QA-003 | `agentClimb` 0.25. That alone cut creatures off from 123 of 179 gallery vaults (the spiral met the floor along one tread's width), so a floor-level landing was added beside the first tread. 0.35 was tried and rejected: 62 of 179 loft routes the player could not follow | Suite 17 (seeds 101-200) and suite 23 (seeds 201-300): see results; loft routes the player cannot follow 0 of 179; vault 358 of 358 legs and the spiral tread by tread 358 of 358 | The landing has been walked and baked, not looked at in a lit scene |
| QA-004 | Wings open on either flank from their own random stream; every other level crossing is a Bend; the sovereign's hall mirrors to the west when a wing holds the east | Suite 16/22, 10,004 seeds: distinct connection graphs 308 to 4,112; side rooms west 47,390, east 30,648; Bend 0 to 9,990; sovereign never/day1/day2/day3 2911/2054/2985/2054, identical to before; 0 invalid layouts, 0 non-deterministic | A west-facing throne has not been looked at or fought in. Existing seeds now produce different dungeons from before |
| QA-005 | `Evade` and `Primed` regenerated with a faster swell (`Art/PhaseVIII/audio.py`); the other 57 combat cues came out byte-identical | Lead before 25-44 ms, after 4-19 ms | **Not listened to.** The low high-frequency energy of 187 cues is a taste question QA cannot settle without ears; nothing was changed for it |
| QA-006 | `PartyRehearsal.CaptureView` reads the render target back in the frame it rendered instead of one frame later, when the host's next scene load had already begun | Compiles | Cause is inferred from the code (only the host's "returned" stage starts a load right after the capture). Needs one two-process rehearsal to confirm |
| QA-007 | Seven `Debug.Log` calls behind `Debug.isDebugBuild` | Compiles; no test parses those strings | - |
| QA-008 | `DungeonGait.cs:300` samples the clip named for the other side, with a comment | Clip data: `LowLeft` planted foot moves as if the body travels right | Not seen in play |
| QA-009 | Fist 53/118/150 to 78/162/214 degrees cumulative, sword grip 51/105/132 to 70/148/198, support hand 42/90/112 to 62/134/182. Context, Evasion and Clash banks regenerated from the patched scripts (which first reproduced the shipped banks byte for byte); Combat and Rush rewritten by `Tools/hands_fix.py`, which matched every finger value to a known shape (0 unmatched) | Suite 19: fist closure 0.76 to 0.65, grip 0.79 to 0.69, support 0.83 to 0.71; `Evidence/Anim/Anatomy/Hands.png` shows knuckles closed and fingers round the hilt | Seen in stills only. The fingers are short and thick (length to thickness 2.0-2.4), so 0.65 is about as closed as this mesh goes without the tips passing into the palm; proper fists depend on the hand remodel S-Dungeon has open |
| QA-010 | Run and jog arm carriage moved back 30 degrees and the elbow folded 10 more, scaled by how much of a run the gait is; run fingers close to a loose fist (`Work/Gait/motion_qa.py`; unpatched, the script reproduced the shipped bank byte for byte) | Hand travel relative to the shoulder: run -11..+29 cm to -22..+22 cm, jog -12..+28 to -20..+21; `Sheets/Run.png` shows one arm behind the body each stride. Walk, back and strafe unchanged | Seen in stills only |
| QA-011 | Skin weights within 20 cm of each shoulder joint relaxed (220 neighbour-averaging passes, faded to nothing at the edge), FBX re-exported with the original export call | Blender renders before/after in `Work/Shoulder/`: the two crease lines on the back and the ridge behind the shoulder are gone. Unity: 82,571 vertices as before, suite 19 passes | Rendered in Blender on an 85 degree forward raise only. S-Dungeon's next hand export will overwrite this file unless the same relaxation is applied there (they were told) |
| QA-012 | See below | | |
| QA-013 | Recoil and feint clips open on their first key instead of the guard (`thrown=True`) | Largest one-sample step: BoxRecoil 96.0 to 13.0, SwordRecoil 86.1 to 11.3, BoxFeint 38.5 to 7.7, SwordFeint 36.6 to 8.4 degrees | `SlideKick`'s 41.8 degree knee step is a kick extending and was left alone |

**QA-012 withdrawn.** The "implied stride" figure averaged the foot's speed over every frame the sole was within a few millimetres of the floor, which includes frames at each end of the stance where the foot is already lifting or still landing. Checked against the source: the scripts move the planted foot exactly `stride x stance` per cycle (walk 1.09 x 0.54 = 0.59 m, measured heel range 0.60 m; crouch 0.425 m per half cycle = 0.85 m, the constant the game uses). There is no 12-24% slide. One real defect was found while checking: at full stride the run and jog ankle targets were 3.7 cm and 2.2 cm beyond a straight leg, so the foot stopped short. The pelvis now rides 4.5 cm lower in a run (scaled for the jog) and the leg reaches in every sample.

**Suspected items.** S-4 is retired: aerial poses are applied only while airborne (`aloft` in `DungeonGait`) and grounded soles are corrected afterwards, so legs below the standing floor in the clip data are legs hanging in the air. S-1, S-2 and S-3 are still unconfirmed and unchanged; none was reproduced, so none was "fixed".

## QA-001 | P2 | Wear is erased when an item leaves the pack

- **System:** inventory, durability, guild smith economy.
- **Steps:** carry a Wayfarer sword with wear on it. Drop it (G, or the pack's drop). Pick it up (F).
- **Expected:** the sword comes back as worn as it left.
- **Actual:** wear is 0. Measured: durability 160, wear 96 before the drop, 0 after pick-up; the smith's price for that sword went from 11g to 0g. A broken sword (half damage) is fully restored the same way.
- **Evidence:** `Art/QA/Logs/05-Economy.log`: `QA FAIL economy: wear survives drop and pick-up (was 96, now 0)`. Test source `Art/QA/Editor/QAEconomy.cs`.
- **Root cause:** `LootItem` has no wear field. `Inventory.DropHost` clones the stack with its wear and calls `LootItem.SetData`, which copies name, definition, quantity, value and weight only. `LootItem.GetData` then builds a fresh `LootItemData` with wear 0.
- **Same path, by inspection (not separately tested):** caravan cargo (`CaravanZone.CreateSnapshot` / `SpawnCargoItem` go through `LootItem`), and the items a disconnecting guest leaves behind (`DungeonParty.Drop`).
- **Recommended correction:** add `public float wear;` to `LootItem`; copy it in `SetData`; return it from `GetData` (`new LootItemData(...){definition=definition,quantity=quantity,wear=wear}`). Check whether the world-object record in `PartySnapshots` needs the field so guests see the right condition after picking up.
- **Relevant files:** `Assets/Scripts/LootItem.cs`, `Assets/Scripts/Inventory.cs`, `Assets/Scripts/CaravanZone.cs`, `Assets/Scripts/PartySnapshots.cs`.
- **Validation:** `qa-mirror.ps1 run QARunner.Economy` must report the wear check as PASS. The existing `PhaseIIITest.Wear` suite should gain a drop-and-pick-up line.

## QA-002 | P3 | Overnight value bonus can be farmed without risk

- **System:** economy, overnight stay.
- **Steps:** in the dungeon, stand just outside the caravan's cargo zone, drop everything you carry, sleep, pick it all up. Repeat the second night.
- **Reproduced:** `Art/QA/Logs/06-Overnight.log`. A Tattered Hide worth 12 was dropped by the player 4.6 m from the caravan zone (flagged `Loose`), the night was spent, and it was worth 14 when picked up again.
- **Expected:** the bonus the game advertises ("Overnight buffs loose loot by 18%") rewards leaving loot in the ruins and coming back for it.
- **Actual (from the code):** `RunManager.AmplifyLooseDungeonLootValues` raises the value of every active `LootItem` that is not inside the caravan zone, including items the player put down a step from the caravan a moment earlier. Two nights compound to +39% on the whole haul, and it also applies to weapons and armour lying on the ground.
- **Root cause:** `RunManager.cs` lines 2024-2062 test only `caravanZone.ContainsLoot(loot)`.
- **Recommended correction:** skip items a player has put down. `LootItem.Loose` already marks exactly those (it was added for the thieving Scavenger): `if(loot.Loose) continue;`. Optionally also require the item to be more than some distance from the caravan.
- **Validation:** `qa-mirror.ps1 run QARunner.Overnight` must report the value check as PASS. Only one night and one item were tested; the two-night compounding figure is arithmetic, not a measurement.

## QA-003 | P3 | NavMesh agent can climb three times what the player can

- **System:** creature navigation, Kista geometry.
- **Measured:** `ProjectSettings/NavMeshAreas.asset` has `agentClimb: 0.75`. The player's `CharacterController` has `m_StepOffset: 0.25`.
- **Steps:** `qa-mirror.ps1 run QARunner.Walk` (seeds 101-200). The suite asks the NavMesh for a route from a Gallery's door to its loft, then walks a capsule with the player's dimensions along that route.
- **Expected:** a route the NavMesh offers is one a person could walk.
- **Actual:** in 179 of 179 galleries the route mounts the flank of the loft stair at a tread 0.43 m above the floor, which the player's capsule cannot do. In 5 of 179 the route up out of the vault skips the top spiral tread and takes a 0.30 m lip. The stairs themselves are fine: walked from the foot, all 179 loft stairs pass in both directions.
- **Consequence:** creatures will glide up the side of the loft stair and over lips a player must walk around. It also means "the NavMesh reaches it" (the basis of the existing Strata suite) is a weaker statement than "a player can reach it".
- **Evidence:** `Art/QA/Evidence/walk-101-200.csv`, rows with kind `loft-nav` and the five `vault` rows marked FAIL; `Art/QA/Logs/04-Walk-101-200.log`.
- **Recommended correction:** bake Kista's `NavMeshSurface` with a step height of 0.25-0.3 m (an agent type of its own, or `NavMeshBuildSettings.agentClimb`), then re-run Strata. Some grades may need their collision checked again after the change; the QA walk suite will show any that do.
- **Relevant files:** `Assets/Scripts/KistaWorld.cs` (surface set-up in `Create`), `ProjectSettings/NavMeshAreas.asset`.

## QA-004 | P3 | Kista layouts: every seed differs, the shape does not

- **System:** procedural generation, exploration quality.
- **Measured over 10,004 seeds, three days each** (`Art/QA/Logs/01-Plans.log`, `Art/QA/Evidence/plans.csv`):
  - 10,004 distinct footprints, but only **308 distinct connection graphs**.
  - The spine always runs toward +Z and stays within 10 m of the centre line.
  - **All 78,038 side rooms sit at x = -41 m** (always to the west). The sovereign's wing is always to the east.
  - Every room is an axis-aligned rectangle; only side rooms are ever rotated.
  - 19 to 25 rooms after three days; a night adds at least 3.
  - Passage styles: Stairs 132,822, Grade 69,385, Arcade 25,965, Bridge 18,785, **Bend 0**. The curved "Bend" passage is unreachable: it needs a level link with a bow, and every level spine link that gets a bow is also flagged as a bridge (`spine%3==1` and `spine%4==0` never produce a level, non-bridge link).
- **Why it matters:** the brief's standard is that the dungeon should not read as square boxes in a row. Vertical variety is good (20 of 25 passages change height, floors reach 46 m down). Plan variety is not: after two or three expeditions a player will know that the route is "north, with a room on the left".
- **Recommendations, smallest first:** let side rooms fall on either side; let the spine turn (rotate the frame every few rooms rather than clamping x); fix the Bend condition so the curved passage appears; add one or two non-rectangular room shapes (L, apse, split level) to the module kit. The last two belong with the Phase X generator work, which plans to generalise this code.
- **Relevant files:** `Assets/Scripts/KistaPlan.cs` (`Extend`, `Link`), `Assets/Scripts/KistaArchitecture.cs`.

## QA-005 | P3 | Sound cues: measurements that need ears

- **System:** audio.
- **Measured** by `Art/QA/Tools/audio_audit.py` over all 349 cues (`Art/QA/Evidence/audio_audit.csv`). No listening was done.
  - Format is uniform (48 kHz mono 16-bit). No clipping, no DC offset, no cue quieter than -12 dB peak, and no variation group differs by more than 6 dB. That part is clean.
  - **187 of 349 cues have less than 1% of their energy above 4 kHz.** Medians by set: Brute 579 Hz, Hound 733 Hz, Kista 502 Hz, Signals 818 Hz. Low centroids are right for a Brute's footfall; they are a warning sign for alerts, hurts and UI signals, which need to cut through. This is the measurable form of "muffled".
  - Four combat feedback cues start late: `Evade_0` 34 ms, `Evade_1` 32 ms, `Primed_0` 44 ms, `Primed_2` 33 ms. The Evade cue is the perfect-dodge confirmation; the delay is by design in the synthesis script ("a bright edge that arrives late") but it is added to whatever latency the game already has.
  - 153 cues end above -40 dB. Whether that clicks depends on the player; `AudioCuePlayer` does not appear to fade one-shots. Needs a listen.
- **Recommended correction:** a listening pass by a person, starting with the creature alert/hurt sets and the Signals folder. Trim the lead on the four cues if the confirmation feels late.

## QA-006 | P3 | Black frame in the two-process rehearsal evidence

- `Art/PhaseVIII/Test/crew-P0-returned.png` (written 22:52:44 by the M09b rehearsal) is 4,855 bytes and entirely black; the guest's `crew-P1-returned.png` from the same moment shows a picture. Either the host's view really is black for a time after returning to camp, or the capture fires during the scene change. Worth one look by the session that owns the rehearsal, because a black screen on return is something a player would report.

## QA-007 | P4 | Logging in hot paths

- `Health.TakeDamage` logs every hit and `Die`; `Inventory.AddGold` / `SpendGold` log twice each; `LootItem.Pickup`, `Carvable` and `RunManager` cargo functions log as well. In a development build each call formats a string and captures a stack trace. Recommend wrapping them in a `[Conditional("UNITY_EDITOR")]` helper before any performance measurement is taken seriously.

---

## QA-008 | P3 | Crouched side-steps travel the wrong way

- System: player animation, `DungeonCombat.bytes` clips `LowLeft`, `LowRight`, `ArmedLowLeft`, `ArmedLowRight`; chosen at `Assets/Scripts/DungeonGait.cs:300`.
- Reproduce: `qa-mirror.ps1 run QAAnimation.Sheets 07-Animation`, then `Tools\stride-check.ps1`.
- Expected: while a foot is on the floor it moves, relative to the body, opposite to travel (as `StrafeLeft` and `StrafeRight` do: +1.12 to +1.23 m per cycle).
- Actual: in all four low side clips the planted foot moves with the direction of travel: -0.74 m per cycle at a 3 mm stance threshold, -0.62 at 10 mm, -0.56 at 20 mm. The sign does not depend on the threshold.
- Evidence: `Evidence/Anim/Tracks/LowLeft.csv`, `LowRight.csv`; `Evidence/Anim/Sheets/LowLeft.png`.
- Root cause (likely): the two clips are exported under each other's names, or the game's left/right test is the reverse of the exporter's for these clips.
- Recommended correction: swap `"LowLeft"` and `"LowRight"` in the lookup at `DungeonGait.cs:300`, or rename at export; then re-run the check.
- Limits: measured on the authored clip. Not watched in play, where foot planting and the pivot blend also act.
- Validation: `stride-check.ps1` prints a positive implied stride for both.

## QA-009 | P3 | Hands never close

- System: `Hand_*` shapes and every strike clip in the pose banks.
- Expected: a fist for punches, fingers closed on the hilt for sword work, some change through a strike.
- Actual: the tightest shape (`Hand_Boxing`) brings the last finger joint 24% closer to the wrist than an open hand (closure 0.76; `Hand_Grip` 0.79, off-hand 0.83). All 25 boxing moves hold 0.76 in both hands from first frame to last; all 26 sword moves hold 0.79 / 0.83. Rendered, the punch is a hooked claw with gaps between the fingers and the sword grip leaves fingertips off the hilt.
- Evidence: `Evidence/Anim/anatomy.txt` (hand shapes), `metrics.csv` columns `closeL_*`, `closeR_*`, `Anatomy/Hands.png` rows 4 to 9.
- Recommended correction: a true fist and a closed grip shape, and at least a tighten-on-impact key in the strikes. The hand rework open in `Art/PhaseIX/Hands/DungeonHands.blend` is the place; this register entry is the measurement to beat.
- Validation: closure at impact at or below about 0.6 for fists; fingers touching the hilt in `Hands.png` row 8.

## QA-010 | P3 | Run has no arm swing

- System: `DungeonGait.bytes` clip `Run`.
- Actual: both arms are held forward of the chest for all eight sampled frames; neither hand passes behind the hip. Legs and stride are sound (implied 2.80 m against 2.86 m used).
- Evidence: `Evidence/Anim/Sheets/Run.png`.
- Recommended correction: opposite-arm swing with bent elbows, hands relaxed or loosely closed.
- Limits: this is the unarmed clip on its own. With a stance active the upper body is overlaid by the stance pose.

## QA-011 | P3 | Shoulder deformation on a forward reach

- System: character skin weights around the shoulder blade (`DUNGEON_SelectedCharacter.fbx` / `DungeonMotion.fbx`).
- Actual: a pointed lump stands out of the upper back behind the reaching shoulder at full extension.
- Evidence: side view, frames 4 to 6 of `Evidence/Anim/Sheets/Cross.png`, `Haymaker.png`, `Cut.png`, `Stab.png`.
- Recommended correction: smooth the shoulder and chest weights, or limit shoulder-bone travel in the reach poses.
- Limits: seen from the side in a neutral light. In first person the player's own back is never visible; other players and the death camera would see it.

## QA-012 | P4 | Slower gaits: feet travel less than the body

- Measured distance per cycle at which planted feet would not slide, against the distance `DungeonGait` advances per cycle: Walk 0.89 / 1.09 m, Back 1.44 / 1.63, Strafe 1.12-1.23 / 1.48, crouch 0.74 / 0.85 (the bank says 1.05 for the crouch cycles; the code uses 0.85). Jog 1.96 / 2.10 and Run 2.80 / 2.86 are close.
- The figure depends on what counts as "planted" (3 mm quoted; at 20 mm Walk reads 0.57). `GroundedFeet` pins planted feet at runtime. Treat as a pointer for a motion check, not as a visible defect.
- Evidence: `Tools/stride-check.ps1` output, `Evidence/Anim/Tracks/`.

## QA-013 | P4 | First-frame jumps

- `BoxRecoil` 96 degrees and `SwordRecoil` 86 degrees at `RightLowerArm` between frames 0 and 1; `BoxFeint` 38.5 and `SwordFeint` 36.6. Every other clip stays under 28 degrees per frame apart from `SlideKick` (42, the kick itself).
- `DungeonGait` layers recoil and feint with a weight that starts at zero, so the first frame may never be seen. Worth a look only if recoil or a feint is seen to snap.
- Evidence: `metrics.csv` columns `maxStep_deg`, `maxStepJoint`, `maxStepFrame`.

## Suspected, not confirmed

| Ref | What | Why it is only suspected |
|---|---|---|
| S-1 | A creature damaged in the frame it is spawned dies at once: `Health.currentHealth` is 0 until `Start`, and `TakeDamage` does not initialise it | Read from `Health.cs`; needs a spawn inside an active trap or strike to matter. Not reproduced |
| S-2 | The throne's double doors are scenery only (no collider on the `Seal` leaves), so they do not hold anything back before they slide open | Inferred from `KistaArchitecture.Build`; the walk suite passed through hall-to-throne passages, which is consistent with it. Not looked at in a render |
| S-4 | Aerial strikes may show legs under the floor on landing: `AirSmash` and `AirCleave` put the soles 17 cm and 12 cm below the standing floor in their own data, and rely on the runtime handing the legs to the landing in time (`aloft` blend, `DungeonGait.cs:309`) | Measured in the clip (`Evidence/Anim/metrics.csv`, `Sheets/AirSmash.png`). Not run in play |
| S-3 | Per-frame scene search on the host: `KistaWorld.Portal` calls `FindObjectsByType<NetworkTraveller>()` every frame until the throne doors open | Read from `KistaWorld.cs`; cost not profiled |

| S-5 | A torch or lantern carried in the off hand is probably not shown correctly in first person: `FirstPersonViewModel` replicates only the right-hand blade and, while `combat.Blend` is 0, ignores the body's arm pose, so the new `HoldTorch`/`HoldLantern` pose cannot reach the owner's view. Since 23:46 the empty-hand arms also hang out of view at a level gaze | Read from `FirstPersonViewModel.cs` and S-Dungeon's description of `MeleeContact` at 23:50. S-Dungeon added an off-hand replica and carried-arm framing at about 23:55. **Seen by QA 2026-12-14 00:00, suite 32** (`Evidence/FirstPerson/carry-torch.png`, `carry-lantern.png`): torch is held in view standing and through a run; **lantern is almost entirely below the bottom edge of the view** (nothing visible standing, a sliver while running). **Lantern fixed, seen 00:11 (suite 34):** after S-Dungeon's second change the whole lamp is in view standing and through a run, hand steady. **Torch flame fixed, seen 00:13 (suite 36: carried light lit, 13 particles on the first-person copy, flame visible in every frame; see QA-014 for the cause).** Earlier note, now explained: no flame on the carried torch in QA's capture (suite 35: no `LightSource` and no particle system found under `Contact.OffModel` or the view model in the dungeon scene; S-Dungeon's own lab check shows a flame, so the difference is unexplained). Not covered: lights during a strike or with a blade drawn | S-Dungeon (told 00:12) |

## Not defects, recorded so nobody chases them

- Every batch-mode log contains `ArgumentOutOfRangeException ... UnityEditor.Search.SearchDatabase.GetDefaultSearchDatabase`. It is thrown inside the Unity editor's search index, appears in QA's logs and in the development session's, and has no connection to game code.
- An earlier QA walk run reported 4,010 blocked routes. That was the test's own fault (loot hovering 0.4 m up before physics had run, in the walker's path) and was corrected before anything was registered. The log is kept as `02-Walk-101-200.log`.
