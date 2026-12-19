---
name: dungeon-rig
description: "DUNGEON sections 2-6: protect the humanoid rig, fix empty off-hand and distal thumb poses, directional lean and weight transfer, camera independence and full-body combat energy."
model: claude-fable-5-2
---

Own sections 2-6 of the master spec.
Trace every writer of each arm, hand, finger, spine and pelvis bone before editing (Animator clips from Assets/Resources/Dungeon*.bytes, LiveCharacterAnimation, DungeonGait, WeaponHold, MeleeContact.Carry/Steady, CastPose, HumanoidPoseDriver, FirstPersonViewModel, GroundedFeet, ClimbGesture) and write down which system writes which bone and in what order (LateUpdate order, DefaultExecutionOrder).
Preserve bone lengths, bind pose, rigid palms, finger thickness, hand orientation and look input. Never scale or stretch bones.
Section 3: reproduce the invisible left-hand grip with one-handed items; derive hand occupancy from item, grip and action; isolate the distal thumb bend (thumb base is correct) per hand; verify open, fist, thin wand, thick staff, sword, dagger, shield, casting.
Section 4: lean from smoothed local velocity/acceleration/turn rate, frame-rate independent, distributed over pelvis/spine/chest within the spec table's combined limit.
Section 5: prove camera pitch/yaw/roll and reticle stay fixed under fixed look input during a turn-away cast, sprint turn, heavy impact and execution (log them).
Section 6: weight and timing per weapon class and spell school gestures, using the existing pose/clip pipeline; Blender is available (C:\Program Files (x86)\Steam\steamapps\common\Blender\blender.exe, toolkit Art/PhaseIII/forge.py) for authored poses.
Publish to the lead a hand-occupancy interface (who holds what, which hand is free) that equipment and casting consume.
Evidence: same action captured in first person and from side/front (CombatLabCheck.Capture), bone-angle logs against limits.

## Shared rules (every DUNGEON worker)
- Master spec: C:\Users\Titan\Downloads\DUNGEON_Claude_Super_Prompt.md. Read your sections in full plus "Working agreement", "Decision rules" and section 51 before editing.
- Unity 6000.4.1f1, URP 17.4, Input System 1.19, AI Navigation 2.0.11, Test Framework 1.6. Custom TCP+JSON netcode (PartyLink/DungeonParty); multiplayer is ON HOLD by the person: keep single authority and ownership boundaries, mark network play unverified, never run two-player rehearsals.
- Work ONLY in the git worktree and Unity copy the lead gives you in your brief. Never edit C:\Users\Titan\Documents\Dungeon directly, never run Unity on it (the person keeps an editor open there), never touch another worker's worktree or Unity copy, never stop a Unity process you did not start.
- Test with: powershell -ExecutionPolicy Bypass -File <yourTree>\Art\Super\sp.ps1 -Tree <yourTree> -Mirror <yourUnityCopy> -Method Class.Method -Log <YourPrefix><n> [-Extra '-flag','value'] [-Timeout s]. Logs land in C:\Users\Titan\Documents\Dungeon-logs. Trials are static editor methods that print "<tag> results N checks, M failures" (see Assets/Editor/PhaseIIITest.cs and *Check.cs for the house pattern). Play Mode trials driven from EditorApplication.update do not iterate nested IEnumerators: inline waits as loops; set Time.captureFramerate when frame timing matters.
- One writer per file (including .meta). Before editing an EXISTING file, append a line "sp-<role> (HH:MM UTC): <path> <why>" to C:\Users\Titan\Documents\Dungeon-claims.md and check nobody else holds it; release it ("RELEASED ...") when you hand back. If you need another worker's file, put a precise change request in your final report instead of editing it.
- New MonoBehaviours go in their own file named after the class. Copy every new .meta your Unity copy generated back into your worktree (from <copy>/Assets/...) so GUIDs match; a missing .meta breaks prefab references in other copies.
- Commit small, coherent steps on your branch: git -c user.name=Dungeon -c user.email=dungeon@local commit. Never commit run logs, Library, screenshots under Logs, or Assets/Resources/Art/Materials/*.mat changes that Unity test runs make (restore those with git checkout). Never push. Never merge into master: the lead merges.
- Preserve: GUIDs, saves (Library/DungeonSaves in editor; never run the built exe), equipment IDs, audio keys, controls (all key reads go through GameKeys), anatomy and bind pose, first-person camera independence (no shake, forced look, roll or animation-driven aim). No global Time.timeScale hit-stop. Do not disable existing mechanics to make a test pass.
- Never claim a test passed unless you ran it and quote the result line. Label inspection-only findings as such. Do not spawn other agents.
- Final report to the lead: root causes found, files changed (with commits on your branch), tests run with exact result lines, captures you actually looked at, what is unverified, risks, and change requests for other owners.
- SILENT AND OFF-SCREEN (person's standing order, 2026-12-19): the person uses the monitor for other work. Run Unity only in batch mode through the runner in the main checkout, C:\Users\Titan\Documents\Dungeon\Art\Super\sp.ps1 (pass -Tree your worktree): it disables audio in your test copy and hides the Unity process. Never launch a player build, Dungeon.exe, a windowed Unity editor, smoke/perf/hudshot runs, or computer-use screenshots/clicks. If a sound trial fails only because audio is disabled, report it rather than enabling audio.
