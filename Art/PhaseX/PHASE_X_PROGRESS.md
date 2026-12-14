# Phase X | Progress

States: Not started / In progress / Implemented / Awaiting validation / Validated / Blocked.
"Validated" means a named test was actually run and passed. Nothing in Phase X is validated yet.

Last updated: 2026-12-13 22:45 (session start; inspection only, no game code changed).

## Recovery note (read first after compaction)

- Phase X specification was pasted into the session on 2026-12-13. Sections 1-213, Parts A-AN, complete (not truncated). A verbatim copy is NOT yet on disk: see PHASE_X_KNOWN_ISSUES.md item 1.
- A second Claude Code session ("S-Dungeon", Phase IX work) was live and editing this same folder when Phase X began. No git. Phase X has written only inside `Art/PhaseX/`.
- Phase X game-code work has not begun. It is waiting on the user's decision about how to coordinate with that session (see Known issues item 2).

## Environment found

| Item | Finding |
|---|---|
| Engine | Unity 6000.4.1f1, URP 17.4, Input System, AI Navigation 2.0.11, Cinemachine 3.1.6 |
| Version control | None. Checkpoints are zips in `Art/PhaseVIII` (M01-M08) made by the Phase IX session |
| CLAUDE.md | None |
| Unity / Blender MCP | None connected. Blender is installed (Steam) and a GUI instance was open on `Art/PhaseIX/Hands/DungeonHands.blend`; Unity runs in batch mode only |
| Test project | `.MotionTest` mirror (real copy, not a junction), used by the Phase IX session for every Play Mode suite |
| Networking | Custom host-authoritative TCP (`PartyLink`, `DungeonParty`, `PartySnapshots`, `PartyActions`). No Netcode package. Validated for 2 and 4 local processes; never over the internet |
| Save system | **None.** Only `PlayerPrefs` for audio mix. `JsonUtility` is used for network state and for carrying `RunManager` between scenes, not for disk |
| Voice | None installed |
| Game code | 80 runtime scripts, 49 editor scripts. Largest: `RunManager` 2414 lines, `DungeonGenerationDirector` 2168 |
| Destination data | `DestinationDefinition`, `BiomeDefinition`, `GenerationProfile` ScriptableObjects exist (Kista only). Thin: about 12 of the section-8 fields |

## Phase VIII+ / IX audit (section 6)

Basis: `Art/PhaseVIII/Checklist.md` (33 boxes checked, 165 open), `Art/PhaseIX/PHASE_IX_PROGRESS.md` (milestone 1 of 13 done), and the scripts on disk. Not re-tested by Phase X.

| Section 6 system | State on disk |
|---|---|
| Locomotion, sprint, crouch, dodge, perfect dodge, stable first-person camera | Present, lab-validated by earlier suites |
| Sliding, jumping | Not confirmed; no suite names them |
| Hand anatomy | Incomplete (open/clawed fingers on fists; Phase VIII+ M10 not started) |
| Directional/contextual attacks, perfect guard, posture, clashes, charged, morphs, feints, ripostes, executions, hyperarmor, weak points, hit-stop, durability | Present, lab-validated; network run of M9 was in progress in the other session |
| Limb breaking, status effects, elemental interactions | Missing |
| Hosting/joining, snapshots, shared world | Present, local processes only |
| Ready-up hub, proximity voice, voice acoustics, incapacitation, revival, dragging, carrying, spectating | Missing |
| Knight/Mage/Priest presets, classless skills, Skill Shards, attributes, stat allocation, campaign rewards, skill purchases | Missing |
| Crafting, alchemy, enchanting, repair | Missing |
| Persistent progression | Missing (no save system) |
| Inventory, equipment, gold, carrying weight, physical loot, guild selling, quota | Present |
| Random generation, stairs, 3D connectivity, overnight expansion, depth-dependent boss, flame colours | Present (NavMesh-validated, not walked by hand) |
| Monster perception (sight, hearing, memory, investigation) | Present, lab-validated |
| Threat director, dynamic events, secret chambers, environmental interaction | Missing or stub |
| Traps, carving, extraction | Present |
| Scavenger, Hound, Brute | Present; Phase IX behaviours in progress in the other session |
| Variants, Mimic | Missing |
| Last Sovereign | A boss exists (`KistaSovereign`, 239 lines); authored model, phase II and transition missing |
| Existing weapon families | Fists and sword only; sword incomplete |

## Integration gate (section 7)

| Gate item | State |
|---|---|
| Compiles | Yes as of the other session's 22:27 standalone build |
| One complete Kista expedition | A two-process rehearsal (join, enter, grow overnight, challenge, return, sell) ran at 22:28 in the other session and ended "rehearsal done". Not run by Phase X |
| Save-state behaviour | Not applicable: nothing is saved |
| Standalone multiplayer expedition by Phase X | Not started |

## Requirements

| § | Requirement | State | Note |
|---|---|---|---|
| 1-3 | Role, operating instructions, tracking | In progress | trackers created; specification copy pending |
| 6-7 | Audit and gate | In progress | read-only audit done; own gate run blocked on coordination |
| 8-13 | Destination framework and roadmap | Not started | can start now; touches `DestinationDefinition`, `BiomeDefinition`, `TravelButton`, `DungeonGenerationDirector` |
| 14-23 | Hollowdeep biome, modules, ladders, lifts, expansion | Not started | needs 8-9 |
| 24-29 | Mining | Not started | needs `Inventory`/`ItemDefinition` (present) |
| 30-33 | Minecarts | Not started | |
| 34-37 | Instability, machinery, puzzles | Not started | |
| 38-44 | Four creature families, vibration sense | Not started | builds on `MonsterBrain`/`CreatureSenses`, which the other session is editing |
| 45-68 | Iron Colossus | Not started | Kista's boss is itself unfinished |
| 69-72 | Expedition modifiers | Not started | |
| 73-82 | Contracts, reputation, ranks | Not started | needs a save system |
| 83-94 | Ability disciplines | Blocked | no ability, mana or skill system exists (Phase VIII+ M14-16) |
| 95-99 | Mastery | Blocked | needs 83-94 |
| 100-104 | Equipment sets | Not started | equipment exists; attributes do not |
| 105-110 | Character customization | Not started | hand anatomy pass open |
| 111-128 | Camp and caravan | Not started | camp is a bare platform; needs a save system |
| 129-132 | Boss variants | Blocked | standard bosses unfinished |
| 133-136 | Multi-day objectives | Not started | |
| 137-145 | Social and quality of life | Not started | voice missing |
| 146-150 | Recap, bestiary, archive | Not started | `Assets/Bestiary` folder exists |
| 151-160 | Difficulty, economy | Not started | |
| 161-167 | Art, animation, audio, lighting | Not started | |
| 168-175 | Authority, save, migration | Not started | no save system to migrate from: build version 1 |
| 176-186 | Performance, UI, accessibility, graphics settings | Not started | |
| 187-191 | Debug tools | Not started | |
| 192-203 | QA and acceptance | Not started | |

## Milestones

None of the 37 is complete. Milestone 1 (audit) is in progress.
