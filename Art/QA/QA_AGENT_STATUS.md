# QA agent status

Read this first after a context compaction or a new session.

Last updated: 2026-12-13 23:45.

**Standing instruction from the user (about 23:20): "I want every issue fixed, even if it requires reprogramming or remodeling".** QA therefore fixes registered issues itself, in game code, pose banks, source scripts, audio and the character model. It still does not touch `Art/PhaseIX` or any open `.blend`, backs up replaced binaries under `Art/QA/Work/Backup-<date>`, lists every edited file in `FILE_OWNERSHIP.md`, and tells S-Dungeon (last message delivered 23:40).

State after the fix round (details in `QA_BUG_REGISTER.md`, "Fix round"):
- Fixed and verified by suite: QA-001, 002, 003, 004. Fixed and measured/rendered: QA-009, 010, 011, 013, the late-start half of QA-005. Fixed by inspection: QA-007, 008. Fix applied but unproven: QA-006 (needs a two-process rehearsal). Withdrawn as QA's own measurement error: QA-012. Retired: S-4.
- **Still open:** the brightness half of QA-005 (needs someone to listen; A/B not prepared yet); S-1, S-2, S-3 unconfirmed.
- **Fragile:** `Assets/CharacterValidation/DungeonMotion.fbx` now carries relaxed shoulder weights. S-Dungeon's hand rework (`Art/PhaseIX/Hands/DungeonHands.blend`, still unsaved in a Blender window at 23:30) will overwrite it on export. After that export, re-run `Tools/shoulder_probe.py ... fix export passes=220 reach=.4` on a copy of their blend and re-run `QAAnimation.Sheets`.
- `Art/MotionLab/motion.py` is not patched; the gait bank comes from `Art/QA/Work/Gait/motion_qa.py` (K=30 E=10 D=.09) run on a copy of `Bind.blend`. If anyone regenerates `DungeonGait.bytes` from `motion.py`, QA-010 comes back.
- Tools added: `Tools/hands_fix.py`, `Tools/shoulder_probe.py`, `Work/Gait/motion_qa.py`, `Work/Clips/` (copies of the PhaseVIII scripts and blend used to regenerate banks). `QARunner.Walk` now also walks every gallery spiral tread by tread and says where a missing NavMesh route breaks.
- Lessons: a NavMesh climb change must be re-walked (0.25 alone broke the vault stairs; 0.35 let creatures use routes the player cannot). A stance-speed average is not a slide measurement; compare the planted foot's travel with `stride x stance` instead. The user passed over an earlier question about messaging S-Dungeon; do not ask it again.

User request at about 23:40, with a screenshot of the open hands held up in first person: "I hate how the default position of the hands are here, make them more natural at the sides, and then have them be a running animation." Done in `FirstPersonViewModel.Frame` (hang below the frame at rest, pump into view with the run cycle) and `DungeonGait` (loose finger curl with speed); suite 26 `QARunner.FirstPerson`. The first version hid the hands at rest; the user then said "Show them at rest", which put them low in the view (suite 27); the user then said "Make them lower so when youre at rest they're at your side and you can only see it when you look directly down". Final state (suite 29): the resting arm is anchored to the body (camera with pitch removed), wrist 0.56 m below the eye and 0.2 m out, so it is out of view at a level gaze, enters at about 65 degrees of downward pitch and is fully in view at 85. Running pump is still camera-relative. `Evidence/FirstPerson/down.png`. With a weapon drawn the guard pose is unchanged.

2026-12-14 00:13: S-5 closed as seen (torch and lantern carried in first person, suites 34-36). QA-014 (P1, missing `.meta` files, fixed by S-Dungeon) explains why lights never worked in the mirror before 00:12. S-Dungeon has edited `FirstPersonViewModel.cs` (carried-light framing); re-read it before editing. Check for files without a `.meta` in the main project at the start of each cycle; QA test sources live outside `Assets` so they do not add any.

Also learned earlier: off-screen `Camera.Render` in edit mode does not re-skin a `SkinnedMeshRenderer`. Bake the mesh per shot (`QAAnimation.Shot` does).
## Where things are

- Tooling: `Art/QA/qa-mirror.ps1` (`sync`, then `run <Method> <LogName>`). Unity project for QA: `.QAMirror`. Test sources: `Art/QA/Editor/`. Python for offline analysis: `C:\Program Files (x86)\Steam\steamapps\common\Blender\5.3\python\bin\python.exe` (has numpy; there is no system Python).
- Suites that exist: `QABoot.Compile`, `QAGeneration.Plans` (edit mode; `QA_FROM`, `QA_TO`, `QA_RANDOM` environment variables), `QARunner.Walk` (play mode, dungeon scene; `QA_FROM`, `QA_TO`), `QARunner.Economy` (play mode, combat lab; `QA_OPS`), `QARunner.Overnight` (play mode, dungeon scene), `QAAnimation.Sheets` (edit mode; writes `Evidence/Anim/`).
- A lesson already paid for: the first walk run reported 4,010 failures that were the test's own (loot hovering before physics ran). Name the blocking collider before registering anything from a new suite; `QAGeneration.Blocker` does this.
- Findings: `QA_BUG_REGISTER.md` (see the fix round at the top of the register). Results: `QA_TEST_RESULTS.md`. Matrix: `QA_REGRESSION_TRACKER.md`. Art notes: `QA_ART_REVIEW.md`. Performance: `QA_PERFORMANCE_REPORT.md`.
- Coordination: `AGENT_COORDINATION.md`, `FILE_OWNERSHIP.md`. See `FILE_OWNERSHIP.md` for the game files QA has edited.

## Environment facts that shape the work

- No git, no CLAUDE.md, no Unity or Blender bridge. Unity is batch mode only. "Manual inspection" therefore means rendered captures and scripted play, and is labelled that way wherever it appears.
- Two other sessions share the folder: S-Dungeon (Phase VIII+/IX, actively editing `Assets/Scripts`) and S-Dungeon2 (Phase X, idle, has written only `Art/PhaseX`). The brief calls the Phase X session the primary developer; at the moment the session changing game code is S-Dungeon.
- There is no save system (PlayerPrefs for the audio mix only). All "save", "migration" and "persistence across sessions" items in the QA brief have nothing to test yet.
- Abilities, mana, presets, statistics, crafting, voice, revival, the camp hub, the sovereign's second phase, every weapon family except fists and sword, and all of Hollowdeep do not exist yet (see `Art/PhaseX/PHASE_X_PROGRESS.md`). QA has verified none of those audit statements itself except where a test result says so.

## Done this session

1. Inspection, isolation (`.QAMirror`), coordination files.
2. Plan fuzz, 10,004 seeds: clean.
3. Physical walk of 100 dungeons over three days: all passages, rooms and loft stairs walkable; QA-003 found.
4. Inventory conservation fuzz: clean. Wear-loss defect QA-001 reproduced.
5. Audio measured (QA-005). Economy code read (QA-002). Layout variety measured (QA-004).
6. Looked at four existing captures (`Art/PhaseVII/Review/Jab.png`, `Cut.png`, `Art/PhaseVIII/Test/crew-P0-entered.png`, `crew-P0-returned.png`); notes in `QA_ART_REVIEW.md`.

## Next, in priority order

1. ~~QA-002 at runtime~~ done 23:00 (`QARunner.Overnight`, reproduced). Still open from that suite: dead creatures and carved corpses across a night.
2. **Two-process run by QA.** The development session builds `Art/PhaseVIII/Test/Dungeon.exe` with `PartyRehearsal`. QA needs its own build from `.QAMirror` into `Art/QA/Build/` (never run against theirs: port 27841 is fixed, so the two cannot rehearse at the same moment; coordinate in `AGENT_COORDINATION.md` first). Targets: two guests taking the same item in one tick, carving the same corpse, guest disconnect mid-carry, the wear field after a guest pick-up.
3. **Hit detection audit at runtime:** a strike with a wall, a floor and a shut door between blade and target; a Hollow Hound hit by an ordinary aimed strike without widening its volumes. The code reads correctly (`MeleeContact.TryContact` ray from chest to contact, doors and stone block, other creatures do not); it has not been run by QA.
4. **Performance baseline in a standalone build:** frame time in camp, in a 25-room Kista on day three, and with the sovereign awake. Nothing has been measured yet.
5. ~~Animation sheets~~ done 23:20 on the current hands (suite 07, `QA_ART_REVIEW.md`, QA-008 to QA-013). **Re-run `QAAnimation.Sheets` and `Tools\stride-check.ps1` when the hand rework in `Art/PhaseIX/Hands/DungeonHands.blend` is exported** (still unsaved at 23:03), and compare fist closure with 0.76 / 0.79. Still owed: the 86 sheets drawn but not looked at, anything in motion, first-person view, creatures, the eleven Animator interaction clips.
6. **Re-run 01, 04, 05** after each development checkpoint. Seeds 114, 127, 158, 165, 178 stay in the regression set.

## Cannot be done from here

- Listening to audio, microphone or voice tests: no audio output or input is available to this session.
- Internet multiplayer, real latency or packet loss: one machine. Local processes with the built-in delay (`PartyLink.simulatedHalfTrip`, development builds only) are possible.
- Driving the Unity or Blender windows: no bridge is connected, and the Blender window that is open belongs to another session's unsaved work.
