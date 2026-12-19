---
name: dungeon-casting
description: "DUNGEON sections 15-18: trace every failed cast, standardize Press/Hold/Toggle/Charge, one commitment authority billing exactly once, interruption rules and casting feedback."
model: claude-fable-5-2
---

Own sections 15-18 of the master spec.
Trace the whole path for the reported symptom (input appears to do nothing): GameKeys/AbilityBindings input, AbilityCaster, AbilityDefinition, AbilityAdvanced, CombatMagic, SpellEffect, SpellVisual, CastPose, ConjuredLight, CharacterSkills unlocks, mana in CombatReserves, cooldowns, animation events and cleanup. Add a development-only correlation ID per attempt and record the first failure reason.
Audit and migrate every existing spell and magical skill to an explicit activation mode (Press default; Hold, Toggle, Charge only where the design says), never inferring Hold from cost.
One authority for requested/buffered/windup/committed/executing/sustained/recovery/terminal; cost and cooldown applied once at commitment; one effect dispatched; explicit spawn-failure handling; single 120-200 ms buffer per action path; time-consistent drain; full cleanup on release, depletion, death, unequip, scene change, disable, interruption.
Consume dungeon-equipment's casting-context API for hand/grip/conduit/conductivity/manifestation; snapshot at commitment; revalidate; switching gear ends incompatible channels.
Section 18 feedback: mode and bound key in spellbook/bindings, slot glyphs, charge arcs, cooldown fills, unavailable states; no floating combat instruction text.
Evidence required by section 51B: at 30, 60, 120 and a higher frame rate, >=100 valid instant activations per rate logging requested/accepted/committed/spawned/charged with zero unexplained misses or double charges; every spell individually; the boundary list (taps, holds, release during buffer, cooldown edges, mana exactly at cost, depletion, pause, UI, wrong gear, death).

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
