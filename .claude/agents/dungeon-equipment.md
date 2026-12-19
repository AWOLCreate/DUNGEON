---
name: dungeon-equipment
description: "DUNGEON sections 7-14: per-item hand requirements, in-place grip switching, independent one/two-handed grip profiles, grip movesets, Magic Conduit data, scaling by item and grip, manifestations and the equipment Inspector."
model: claude-opus-5-5
---

Own sections 7-14 of the master spec.
Start from the real data: ItemDefinition, WeaponFamilies, WeaponScaling, CombatMoveset, WeaponHold, EquipmentSets, Inventory (GearSlot), StartingArmory, ArmoryPanel, CombatMagic, AbilityDefinition/AbilityCaster (catalyst / FreeHand rule), Resources/Loadout and Resources/Starter assets.
Section 7-9: an explicit grip requirement per handheld item (OneHanded/Versatile/TwoHanded, overrides), immutable base data with one- and two-handed GripProfiles, one inspectable final-stat calculation (no global two-hand multiplier, nothing compounding).
Section 8: G toggles main-hand two-handing, Shift+G off-hand, through GameKeys and rebindable; the spec's sword+staff sequence must round-trip; stowed gear keeps weight but grants nothing; swap gameplay state once at a defined point; no recovery cancel, cooldown reset, stamina gain, invulnerability or duplication.
Section 10: grip must change actual moves and hit timing using the existing moveset/attack data and authored paths.
Sections 11-14: Magic Conduit term in data and UI; Magic Knowledge vs Conductivity vs Manifestation; conductivity table values per conduit and grip; spell power = base + attribute x active conductivity, applied once; per-spell requirement (None / Any conduit / Specific); manifestation types projectile/beam/area/self/melee/sustained with item or grip overrides shown on real gear (Fireball differs by staff/wand/grimoire/orb/gauntlet/sword where those items exist).
Provide a CustomEditor for item data with derived values and OnValidate/editor validation; plan migration of serialized items.
Publish to dungeon-casting (via the lead): an API giving, for an actor, the active casting hand, grip, conduit, conductivity and manifestation for a spell, plus an event when it changes.
Evidence: grip-sequence trial, stat calculation trial over every item, validator run over all assets, captures of each grip.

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
