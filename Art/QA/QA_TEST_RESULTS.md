# QA test results

Only runs that actually happened are listed. All Unity runs: batch mode, Unity 6000.4.1f1, project `.QAMirror` (a copy of the main tree, refreshed before most runs: 22:48 for suite 01, about 22:54 for suite 04, 22:56 for suite 05, all 2026-12-13), Ryzen 5 9600X, 63 GB, Radeon RX 9070 XT, below-normal process priority, with the development session running its own suites on the same machine at the same time. Logs are in `Art/QA/Logs/`, data in `Art/QA/Evidence/`.

## Summary

| # | Suite | What it does | Result |
|---|---|---|---|
| 00 | `QABoot.Compile` | Imports the snapshot and compiles it | Pass |
| 01 | `QAGeneration.Plans` | 10,004 seeds through `KistaPlan`, three days each | 5 of 5 checks pass |
| 04 | `QARunner.Walk` seeds 101-200 | Builds 100 dungeons over three days and walks a player-sized capsule over every passage, across every room, up every loft stair and down to every vault | 95 of 100 seeds clean; 5 flagged (QA-003) |
| 05 | `QARunner.Economy` | Wear across a drop; 1,500 random inventory operations | Conservation passes; wear check fails (QA-001) |
| 06 | `QARunner.Overnight` | One night in the real dungeon scene (mirror refreshed 23:00) | 3 of 4 checks pass; value check fails (QA-002) |
| 07 | `QAAnimation.Sheets` | Poses the shipped character from all 253 authored clips; measures and draws them (mirror refreshed 23:11) | Ran clean; six findings (QA-008 to QA-013) |
| - | `audio_audit.py` | Objective measurements of 349 sound cues | See QA-005 |

## 01 | Plan fuzz | 10,004 seeds

Seeds 1-5000, 5,000 random 32-bit seeds (fixed generator seed 20261213), and the four integer extremes. Run time 147 s.

| Check | Result |
|---|---|
| No seed throws during generation ("No valid spine") | pass, 0 of 10,004 |
| Every layout passes `ValidLayout` on each of its three days | pass |
| Same seed builds the same plan twice | pass |
| A night never moves or resizes an existing room | pass |
| Every night adds at least one room that is joined to the existing dungeon | pass; the smallest night added 3 rooms |

Distribution figures (rooms, passages, styles, themes, sovereign day) are in the log and in QA-004. Sovereign placement over the 10,004 expeditions: never 2,911, day one 2,054, day two 2,985, day three 2,054.

Not covered: geometry (that is suite 04); legacy generator (`Kista.Legacy`).

## 04 | Physical walk | seeds 101-200

The existing Strata suite covers seeds 1-100 with NavMesh queries. This suite uses different seeds and a different method: a `CharacterController` with the player prefab's own values (height 2, radius 0.5, step 0.25, slope 45) is moved at 4 m/s with gravity, never teleported mid-route.

| Leg | Walked | Passed |
|---|---|---|
| Passage, from inside one room to inside the next, both directions (stairs, grades, bridges, arcades) | 4,750 | **4,750** |
| Room, door to middle and door to door, both directions | 9,982 | **9,982** |
| Gallery loft stair, from its foot to the deck, both directions | 358 | **358** |
| Gallery vault, door to the vault floor by the spiral stair, both directions | 358 | 353 |
| NavMesh's own route to a gallery loft, walked by the player's capsule (information, not counted) | 179 | 0 |

- Every one of the 100 seeds built on day one and grew on both nights (0 nights that added nothing).
- Build plus walk: mean 352 ms per seed, worst 864 ms.
- The 5 vault failures and the 179 loft-route failures are the same cause, QA-003. No staircase, ramp or bridge led nowhere or could not be walked.
- Failing seeds, kept as regression cases: **114, 127, 158, 165, 178** (`walk-101-200-failing.txt`).

Not covered: loot and creatures were switched off for the walk, so nothing here says whether a spawned creature or a settled loot item can block a doorway; the sovereign's hall was crossed but the fight was not run; jumping, crouching and sliding were not used; no guest process.

## 05 | Inventory integrity | combat lab

| Check | Result |
|---|---|
| Wear on a sword survives a drop and a pick-up | **FAIL**: 96 before, 0 after (QA-001) |
| 1,500 random operations (split 88 accepted of 249 tried, move 236/265, drop 125/252, pick up 126/228, equip 0/265, draw 1/241) never change the total count of any item across pack plus world, never desynchronise carried weight, never overfill a stack or the pack, never equip two main-hand items | pass, 0 violations |

Limits: equip and unequip were refused throughout (the lab's combat state did not allow a gear change while the test ran), so equip paths are not covered by this run. Single process: no guest orders, so the revision check in `PartyActions.Execute` was not exercised.

## 06 | One night at the caravan | dungeon scene, random seed

| Check | Result |
|---|---|
| The night is spent and the day advances | pass |
| The night adds rooms (15 to 18), the first room is the same object, nothing is unreachable | pass |
| A piece of dungeon loot collected before the night is not there after it | pass |
| An item the player put down 4.6 m outside the caravan zone does not gain value | **FAIL**: 12 before, 14 after (QA-002) |

Limits: one seed, one night, solo. Defeated creatures, carved corpses and boss state across a night were not checked here (the development Tour suite covers the boss).

## 07 | Animation and anatomy | edit mode, mirror refreshed 23:11

`run QAAnimation.Sheets 07-Animation`: 253 clips measured, 99 contact sheets and 4 anatomy sheets drawn, exit 0. Then `Tools\stride-check.ps1`.

- Loops: every cycle and hold closes within 0.7 degrees.
- Strikes: leg rotation 23 to 107 degrees, hip travel 8 to 34 cm; none has a static lower body in its authored data.
- Fist closure constant at 0.76 (boxing) and 0.79 / 0.83 (sword) through every strike: QA-009.
- `LowLeft` / `LowRight` planted feet move the wrong way: QA-008.
- Slower gaits under-travel by 12 to 24%: QA-012. Recoil and feint first-frame jumps: QA-013.
- By eye from 13 sheets: run without arm swing (QA-010), shoulder bulge (QA-011). Scores in `QA_ART_REVIEW.md`.
- Two earlier runs of this suite were invalid (mesh not re-skinned in off-screen renders, so every frame showed the standing pose) and were discarded.
- Authored clips only: not the blended result in play, not in motion, not first person.

## Fix round, 23:20 to 23:45 (suites 08 to 23)

All runs in `.QAMirror`, synced from the main tree at the time shown in each log. Logs in `Art/QA/Logs/`.

| Suite | Tree | Result |
|---|---|---|
| 08 Plans | first fixes | 5/5. Bend 9,990; graphs 3,190; but sovereign never/d1/d2/d3 moved to 3062/1555/3303/2084 (east wings blocked the hall). Not accepted |
| 09 Economy | first fixes | 2/2. Wear 96 to 96 across drop and pick-up |
| 10 Overnight | first fixes | 4/4. Dropped item 12 to 12 overnight |
| 11 Walk 101-200 | `agentClimb` 0.25, no landing | **85 of 100 seeds failed**: 123 galleries with no NavMesh route to the vault. Loft routes the player cannot follow: 0 of 179 |
| 12 Walk 101-103 | diagnostic | Break is between the floor and the first tread; the player's capsule walks all 21 treads both ways |
| 13 Plans | east wings only in shallow rooms | 5/5, sovereign schedule back to baseline, but graphs only 572. Not accepted |
| 14 Walk 101-200 | `agentClimb` 0.35 | 5 seeds failed (routes over a 0.23 m hull lip the capsule cannot take), 62 of 179 loft routes not followable. Rejected |
| 15 Animation | trial banks | 3/3; used to choose hand values |
| 16 Plans | final generator | 5/5. Graphs 4,112; west 47,390 / east 30,648; Bend 9,990; sovereign 2911/2054/2985/2054 (identical to suite 01) |
| 17 Walk 101-200 | 0.25 plus landing | **100/100**, 14,924 legs, 0 problems; loft 0 of 179 not followable; vault 358/358; spiral 358/358 |
| 18 Animation | fixed banks and model in the mirror | 3/3 |
| 19 Animation | main tree after install | 3/3. Fist closure 0.65, grip 0.69, support 0.71; recoil/feint steps 13.0/11.3/7.7/8.4 degrees |
| 20 Economy | main tree after install | 2/2 |
| 21 Overnight | main tree after install | 4/4 |
| 22 Plans | main tree after install | 5/5. Same figures as suite 16: graphs 4,112, sovereign 2911/2054/2985/2054 |
| 23 Walk 201-300 | main tree after install, seeds never walked before | **100/100**, 15,598 legs, 0 problems; loft routes the player cannot follow 0 of 181 |

| 26 FirstPerson | main tree 23:42 | 3/3. New suite `QARunner.FirstPerson` (dungeon scene, camera FOV 40). No weapon drawn: at rest both wrists 2.3 view-heights below centre (off the bottom); walking 1.8 m/s they stay out of view; running 5.6 m/s each wrist rises to y -0.72 in turn. Strips in `Evidence/FirstPerson/`. Stills only |

| 27 FirstPerson | main tree 23:43, hands shown at rest on the user's instruction | 3/3. At rest wrists at y -0.95 (low corners, palms in); walking they stay there; running each rises to -0.72 in turn |

| 29 FirstPerson | main tree 23:46, resting arms anchored to the body on the user's instruction | 6/6. Level gaze: neither hand in view. Pitch 45: not in view. Pitch 65: both in view at y -0.58. Pitch 85: both in view at x +/-0.72, y 0.39. Walk: out of view. Run: each wrist rises to -0.72 in turn |

| 30 FirstPerson | after S-Dungeon's edit to `FirstPersonViewModel.cs` | 6/6, empty-hand positions identical to suite 29 |
| 32 FirstPerson with lights | main tree 23:59 | 10/10. Torch held in view standing and running. Lantern: hand in view, lamp below the frame (S-5). The checks only test the wrist; the lantern finding is from looking at the strip |

Not re-run: the development session's own suites (QA does not run Unity on the main project or `.MotionTest`). S-Dungeon was asked to re-run them; `PhaseIIITest.Wear` was seen running in `.MotionTest` at 23:38.
## Audio measurements

Run with Blender's bundled Python (`5.3/python/bin/python.exe -I Art/QA/Tools/audio_audit.py`). Results in QA-005. This is not a listening test and no claim about how anything sounds is made.

## What has not been tested at all

Multiplayer (no two-process run by QA), latency, disconnects, save and reload (there is no save system), performance in a standalone build, any animation at any speed, camera stability, the boss fight, creature behaviour, UI, accessibility, voice. See `QA_AGENT_STATUS.md` for the order they will be taken in.
