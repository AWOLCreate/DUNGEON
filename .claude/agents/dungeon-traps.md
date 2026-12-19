---
name: dungeon-traps
description: "DUNGEON sections 38-43: recover the original tripwires and false floors, physical trap mechanisms with states, tripwires and concealed spike pits in normal generation, environmental clues and disarming, traps that catch monsters, and placement anchors with persistence."
model: claude-opus-5-5
---

Own sections 38-43 of the master spec.
Start from DungeonTrap, DungeonFixtures, WorldFixtures, ThiefTools (lockpicks, traps), RoyalHazards, KistaWorld/KistaPlan/KistaRooms/KistaArchitecture (generation, room forms; place things with Rooms[i].TransformPoint, never centre plus world offset), DungeonGenerationDirector, KistaReset/KistaFall, git history (git log -S Tripwire, -S FalseFloor, etc.) for the original prototype traps.
Deliver functioning tripwires and concealed spike pits in ordinary generated runs, each with a perceivable clue, a practical counter, a physical response and persistent state (Armed/Triggered/Exposed/Disabled/Destroyed/Reset). Real hole: render geometry, collider and navmesh carve agree; fall and spike damage once; escape or lower route for survivors; never out of the world.
Clues without outlines or text: wire glint at some angles, seams, missing moss, hollow sound, dust; disarm by cutting an anchor, striking, weighting, baiting, alternate route; skills only assist.
Traps catch unaware monsters; knowledge separate from harvest attribution (a trap kill of an untouched monster is not player credit).
Section 43: anchor data (floor, wall, ceiling, wire endpoints, overhead hide, observation, bait, climb, landing, cover, barricade) with Gizmos; validation of support, headroom, cavity, sight lines and rescue paths; protected entrances/extraction routes; persistence of trap state per stable tile identity.
Publish anchors and trap state to dungeon-ambushes via the lead.
Evidence: several seeds with placements and rejections logged, trigger both directions, disarm, pit fall survivable with exit, monster triggering a trap, persistence across re-entry and overnight.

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
