---
name: dungeon-executions
description: "DUNGEON sections 19-23: actionable posture breaks, single-reservation executions with scoped immunity, weapon-specific execution variants, crimson unblockable telegraph replacing combat text, and the original skull marker."
model: claude-opus-5-5
---

Own sections 19-23 of the master spec.
Start from EnemyPosture, CombatClash (finishers, ExecuteReach, Finishable), CombatController, MeleeContact, MonsterBrain/MonsterVolumes, GuardWarning, CombatFeedbackUI, DamageNumbers, HurtReadout, KistaSovereign/IronColossus/boss phase rules.
Posture break -> distinct vulnerable state with sound, timed recovery and opening; target ranking by line of sight, aim, distance, angle with stable selection; disambiguate from loot/harvest interaction.
Execution: eligibility, alignment without teleport or forced camera, one reservation per target (two simultaneous claimants), scoped invincibility from commitment to completion through the existing damage resolver, critical damage once at impact, can kill but never sets health to zero by definition, every exit releases reservation/immunity/AI locks; bosses respect phases.
Section 21: an execution per supported weapon family and grip (reuse foundations), adaptations for low/large/quadruped targets.
Section 22: remove BLOCKABLE/UNBLOCKABLE/HEAVY/PARRY/DODGE/EXECUTE style combat text; crimson body glow driven by the true unblockable attack definition (build, pulse before release, accent limb, cancel with the attack), never on a blockable heavy; MaterialPropertyBlock, no per-frame material instantiation.
Section 23: original skull emblem, transparent 1024x1024 master PNG imported as Sprite, checked at 32/48/64/96 px on dark and bright backgrounds; image generation may be unavailable: if so author it procedurally or in Blender and say so. Anchored at chest, pooled, occlusion/near-plane handled, appear/pulse/in-range/dissolve behaviour.
Evidence: trials for two claimants, every immunity exit, damage before/during/after immunity, low and tall targets, boss phase; captures of glow and skull.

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
