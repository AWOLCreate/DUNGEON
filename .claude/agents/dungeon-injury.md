---
name: dungeon-injury
description: "DUNGEON sections 26-32: readable hit reactions, progressive injury with hysteresis, heartbeat audio, low-health vignette, load x injury movement, emergency dropping, bleeding separated from low health, bandages and blood evidence with scent records."
model: claude-opus-5-5
---

Own sections 26-32 of the master spec.
Start from Health, PlayerDeathHandler, DeathRules, StatusEffects (StatusBearer, Bleeding), Professions/Mending (bandage/salve), HurtReadout, CombatFeedbackUI, WeightMovement, WeightUI, Inventory drop paths, CharacterStats (Constitution capacity), DungeonGait (gait), PlayerFoley, AudioCuePlayer, MasterLimiter, GameSettings.
Hit reactions from resolved damage/direction/type/guard/posture/hyperarmor with front/rear/lateral variants, diminishing chains, none during protected execution frames, no forced camera motion.
Injury bands per the spec table with hysteresis; movement factor; grip-aware carriage presentation; never involuntary random actions.
Heartbeat: prefer a CC0 recording with recorded creator/URL/license (Art/Sound/LICENSES.md); the person downloaded the Sonniss GDC 2026 bundle at Documents/Sonniss-GDC2026; if nothing suitable, try local MOSS-SoundEffect only if you can find it installed; record provenance. BPM targets from the spec; local only; stops on death; no overlapping loops.
Vignette: dark crimson organic edges, heartbeat-synced, separate from world lighting, settings for intensity/pulse/volume.
Speed = base x load x injury x others, the spec's load table and its 2.89 / 3.40 m/s check; quick drop and partial stacks with safe ground placement.
Bleeding as explicit status separate from low health; bandage stops new deposits; pooled blood decals by distance/severity; logical scent records (owner, position, tile, time, intensity, expiry) that survive decal culling, published to dungeon-ecology.
Evidence: threshold crossings both ways, healing while bleeding, bandage at low health, bleed at high health, load/speed numbers, captures of vignette, audio provenance; an injured player can still extract.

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
