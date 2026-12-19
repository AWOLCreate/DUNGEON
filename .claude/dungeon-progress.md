# DUNGEON super-prompt pass: lead checklist

Spec: `C:\Users\Titan\Downloads\DUNGEON_Claude_Super_Prompt.md` (51 sections, 7 phases). Lead: main session (Opus 5.5).
Project root verified: `C:\Users\Titan\Documents\Dungeon` (Unity 6000.4.1f1, URP 17.4, Input System 1.19, AI Navigation 2.0.11,
Test Framework 1.6, custom TCP/JSON netcode; multiplayer on hold by the person since 2026-12-15). Master at start: 0a787f8.

## Resume checkpoint
- 2026-12-19: agents defined in `.claude/agents/`; runner `Art/Super/sp.ps1`; worktrees `.SP-<role>` on branches `sp/<role>`.
- Next action: see the Batches section.

## How work is run
- Each worker: own git worktree `C:\Users\Titan\Documents\Dungeon\.SP-<role>` (branch `sp/<role>`) and its own Unity copy
  (mirror with an imported Library). Lead merges branches into master after review and a compile/test run.
- Unity copies: `.QAMirror` (qa), `.ArtTest`, `.MotionTest`, `.PhaseXTest` (rotated between batch workers). Never Unity on the main project.
- Claims: `C:\Users\Titan\Documents\Dungeon-claims.md` (prefix `sp-<role>`).
- Logs: `C:\Users\Titan\Documents\Dungeon-logs` (outside the repo).

## Ten roles

| Agent | Requested model | Observed | Sections | Branch / Unity copy | Status | Evidence | Next |
|---|---|---|---|---|---|---|---|
| lead (main) | claude-opus-5-5 | claude-opus-5-5 | 1, integration | master | active | | |
| dungeon-rig | claude-fable-5-2 | | 2-6 | | defined | | |
| dungeon-equipment | claude-opus-5-5 | | 7-14 | | defined | | |
| dungeon-casting | claude-fable-5-2 | | 15-18 | | defined | | |
| dungeon-executions | claude-opus-5-5 | | 19-23 | | defined | | |
| dungeon-lighting | claude-opus-5-5 | | 24-25 | | defined | | |
| dungeon-injury | claude-opus-5-5 | | 26-32 | | defined | | |
| dungeon-ecology | claude-fable-5-2 | | 33-37, 49-50 | | defined | | |
| dungeon-traps | claude-opus-5-5 | | 38-43 | | defined | | |
| dungeon-ambushes | claude-opus-5-5 | | 44-48 | | defined | | |
| dungeon-qa | claude-opus-5-5 | | 51 | | defined | | |

## Sections
Status: Not started / In progress / Implemented / Verified in Unity / Verified by other tests / Unverified / Deferred / Blocked.

| # | Title | Owner | Status | Evidence / notes |
|---|---|---|---|---|
| 1 | Preserve expedition and progression rules | lead | In progress | standing rule for every merge |
| 2 | Skeleton and joint limits | rig | Not started | |
| 3 | Empty off-hand and thumb | rig | Not started | |
| 4 | Directional lean and weight transfer | rig | Not started | |
| 5 | Camera independence | rig | Not started | |
| 6 | Full-body combat energy | rig | Not started | |
| 7 | Hand requirements per item | equipment | Not started | |
| 8 | Grip switching in either hand | equipment | Not started | |
| 9 | Independent grip profiles | equipment | Not started | |
| 10 | Grip-specific movesets | equipment | Not started | |
| 11 | Magic Conduit term | equipment | Not started | |
| 12 | Compatible equipment requirements | equipment | Not started | |
| 13 | Magic scaling by item and grip | equipment | Not started | |
| 14 | Manifestations and authoring tools | equipment | Not started | |
| 15 | Diagnose failed casts | casting | Not started | |
| 16 | Standardize activation | casting | Not started | |
| 17 | Reliable commitment | casting | Not started | |
| 18 | Interruption and feedback | casting | Not started | |
| 19 | Actionable posture breaks | executions | Not started | |
| 20 | Execution choreography and immunity | executions | Not started | |
| 21 | Weapon-specific executions | executions | Not started | |
| 22 | Visual telegraphs instead of text | executions | Not started | |
| 23 | Skull asset and UI | executions | Not started | |
| 24 | Gradual darkness in Kista | lighting | Not started | |
| 25 | Volumetric lighting | lighting | Not started | |
| 26 | Hit reactions | injury | Not started | |
| 27 | Progressive injury | injury | Not started | |
| 28 | Heartbeat | injury | Not started | |
| 29 | Low-health vignette | injury | Not started | |
| 30 | Load, injury and dropping | injury | Not started | |
| 31 | Bleeding separate from low health | injury | Not started | |
| 32 | Physical evidence | injury | Not started | |
| 33 | Predators follow evidence | ecology | Not started | |
| 34 | Species senses and memory | ecology | Not started | |
| 35 | Travel between rooms | ecology | Not started | |
| 36 | Factions and conflict | ecology | Not started | |
| 37 | Corpse rule | ecology | Not started | |
| 38 | Recover prototype traps | traps | Not started | |
| 39 | Physical trap mechanisms | traps | Not started | |
| 40 | Tripwires and concealed floors | traps | Not started | |
| 41 | Recognition and disarming | traps | Not started | |
| 42 | Traps work on monsters | traps | Not started | |
| 43 | Placement anchors | traps | Not started | |
| 44 | Scavenger roles | ambushes | Not started | |
| 45 | Golden Bait archway | ambushes | Not started | |
| 46 | Other tactics | ambushes | Not started | |
| 47 | Danger once per night | ambushes | Not started | |
| 48 | Preparation budgets | ambushes | Not started | |
| 49 | Population and distant simulation | ecology | Not started | |
| 50 | Replenishment experiment | ecology | Not started | off by default |
| 51 | Integrated verification | qa | Not started | |

## Batches
1. qa baseline + rig + equipment + casting (read-only discovery first, then implementation).
2. executions + lighting + injury.
3. ecology + traps + ambushes.
4. Integration, two-day expedition, performance, corrective passes, final report.

## Merge log
