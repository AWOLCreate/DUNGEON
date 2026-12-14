# QA regression matrix

Status: Pass / Fail / Not run. "Revision" is the time the mirror was refreshed from the main tree (there is no version control). Evidence paths are under `Art/QA/`. Responsible agent is who fixes a failure.

| Feature | Test case | Setup | Expected | Actual | Status | Revision | Evidence | Responsible |
|---|---|---|---|---|---|---|---|---|
| Project | Snapshot imports and compiles | `run QABoot.Compile` | exit 0 | exit 0 | Pass | 12-13 22:44 | `Logs/00-FirstImport.log` | S-Dungeon |
| Generation | No seed fails to generate | `run QAGeneration.Plans`, 10,004 seeds | 0 throws | 0 | Pass | 12-13 22:48 | `Logs/01-Plans.log` | S-Dungeon |
| Generation | Layout valid on days 1-3 | same | 0 invalid | 0 | Pass | 12-13 22:48 | same | S-Dungeon |
| Generation | Deterministic per seed | same | identical plans | identical | Pass | 12-13 22:48 | same | S-Dungeon |
| Overnight | Existing rooms unchanged by a night | same | 0 changed | 0 | Pass | 12-13 22:48 | same | S-Dungeon |
| Overnight | Every night adds joined rooms | same | >= 1 | min 3 | Pass | 12-13 22:48 | same | S-Dungeon |
| Generation | Curved "Bend" passages occur | same | > 0 | 0 of 246,957 | Fail (QA-004) | 12-13 22:48 | same | S-Dungeon |
| Vertical connections | Player capsule walks every passage both ways | `run QARunner.Walk`, seeds 101-200 | all | 4,750 of 4,750 | Pass | 12-13 22:54 | `Evidence/walk-101-200.csv` | S-Dungeon |
| Rooms | Player capsule crosses every room | same | all | 9,982 of 9,982 | Pass | 12-13 22:54 | same | S-Dungeon |
| Gallery | Loft stair walkable from its foot | same | all | 358 of 358 | Pass | 12-13 22:54 | same | S-Dungeon |
| Gallery | Vault reachable and leavable by the NavMesh route | same | all | 353 of 358 | Fail (QA-003) | 12-13 22:54 | seeds 114, 127, 158, 165, 178 | S-Dungeon |
| Navigation | NavMesh routes are walkable by the player | same | all | 0 of 179 loft routes | Fail (QA-003) | 12-13 22:54 | rows `loft-nav` | S-Dungeon |
| Overnight | Dungeon builds and grows twice in geometry | same | 100 of 100 | 100 of 100 | Pass | 12-13 22:54 | `Logs/04-Walk-101-200.log` | S-Dungeon |
| Inventory | Nothing created or destroyed by 1,500 random operations | `run QARunner.Economy` | 0 violations | 0 | Pass | 12-13 22:56 | `Logs/05-Economy.log` | S-Dungeon |
| Durability | Wear survives drop and pick-up | same | equal | 96 -> 0 | Fail (QA-001) | 12-13 22:56 | same | S-Dungeon |
| Audio | No clipping, DC offset or level outliers in source cues | `audio_audit.py` | none | none | Pass | 12-13 22:50 | `Evidence/audio_audit.csv` | S-Dungeon |
| Economy | Overnight bonus not farmable beside the caravan | `run QARunner.Overnight` | no gain on player-dropped items | 12 -> 14 | Fail (QA-002) | 12-13 23:00 | `Logs/06-Overnight.log` | S-Dungeon |
| Overnight | Night adds rooms, keeps room 0, collected loot stays collected | same | all true | 15 -> 18 rooms, true | Pass | 12-13 23:00 | same | S-Dungeon |
| Animation | Every cycle and hold loops cleanly | `run QAAnimation.Sheets` | first and last frame within 1 degree | max 0.7 | Pass | 12-13 23:11 | `Evidence/Anim/metrics.csv` | S-Dungeon |
| Animation | Every moveset clip exists in a pose bank | same | none missing | none missing | Pass | 12-13 23:11 | `Logs/07-Animation.log` | S-Dungeon |
| Animation | Crouched side-steps travel the right way | same, then `Tools\stride-check.ps1` | implied stride positive | -0.74 m | Fail (QA-008) | 12-13 23:11 | `Evidence/Anim/Tracks/LowLeft.csv` | S-Dungeon |
| Hands | Fist closes in boxing strikes | same | closure at impact <= 0.6 | 0.76, constant | Fail (QA-009) | 12-13 23:11 | `Evidence/Anim/Anatomy/Hands.png` | S-Dungeon |
| Hands | Fingers are not thin | same | length to thickness well under 4.5 | 2.0 to 2.4 | Pass | 12-13 23:11 | `Evidence/Anim/anatomy.txt` | S-Dungeon |
| Animation | Run has arm swing | same, by eye | arms alternate | both held forward | Fail (QA-010) | 12-13 23:11 | `Evidence/Anim/Sheets/Run.png` | S-Dungeon |
| Multiplayer | Two guests take one item in the same tick | two processes | one succeeds | not run | Not run | | | S-Dungeon |
| Multiplayer | Two players carve one corpse | two processes | one succeeds | not run | Not run | | | S-Dungeon |
| Multiplayer | Guest disconnects while carrying | two processes | items appear once | not run | Not run | | | S-Dungeon |
| Hit detection | No hit through wall, floor or shut door | lab | no contact | not run | Not run | | | S-Dungeon |
| Hit detection | Hound hit by an ordinary aimed strike | hunting ground | contact | not run | Not run | | | S-Dungeon |
| Perfect guard | Early / on time / late / wrong side / low stamina | lab | per rules | not run by QA | Not run | | development suites cover it | S-Dungeon |
| Dodge | No chained invulnerability | lab | gaps between windows | not run by QA | Not run | | development suites cover it | S-Dungeon |
| Camera | No animation-driven pitch, yaw or roll | all strikes | steady | not run | Not run | | | S-Dungeon |
| Performance | Frame time in a standalone build | camp, day-3 Kista, boss | to be set | not run | Not run | | | QA |
| Save | Anything | | | no save system exists | Blocked | | `Art/PhaseX/PHASE_X_PROGRESS.md` | S-Dungeon2 |

## Seeds kept as regression cases

| Seed | Why |
|---|---|
| 114, 127, 158, 165, 178 | NavMesh route out of the gallery vault takes a 0.30 m lip (QA-003) |
| 2, 37, 84 | Stair captures used by the development session's Strata suite |
| 212 with `Kista.Force` 2 | The development Tour: sovereign on day two |
| 101-200 | QA walk baseline |
| 201-300 | Second walk range, first used after the fix round |

## When to re-run

- 01 Plans and 04 Walk: after any change to `KistaPlan`, `KistaWorld`, `KistaArchitecture`, `GenerationProfile`, the masonry kit or NavMesh settings.
- 05 Economy: after any change to `Inventory`, `LootItem`, `LootItemData`, `CaravanZone`, `PartyActions`.
- Audio audit: after any re-render of the cue library.
- After any change to `agentClimb`, the gallery vault stair or loft stair: 04 Walk. Watch three figures together: vault routes, spiral legs, and loft routes the player cannot follow (must be 0).
- After any regeneration of a pose bank or a new character FBX: `QAAnimation.Sheets`. Fixed-state figures to hold: fist closure 0.65 or lower, grip 0.69, support 0.71; `BoxRecoil` largest step 13 degrees; run hand travel -22 to +22 cm about the shoulder; vertex count 82,571. If the FBX was re-exported by another session, check `Work/Shoulder` renders again (QA-011).
- Sovereign schedule over the 10,004-seed plan fuzz must stay 2911/2054/2985/2054 unless a design change says otherwise.
