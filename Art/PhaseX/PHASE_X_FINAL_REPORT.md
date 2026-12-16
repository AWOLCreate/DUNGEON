# Phase X | Final documentation (milestone 37)

Written 2026-12-15 at the playtest wrap-up, from what is merged to master. "Validated" means a named test was run and passed. No manual playthrough has been done yet, and nothing here claims one. The playtest guide is `PLAYTEST.md` at the project root.

## Where the section 213 deliverables are

| Deliverable | Where |
|---|---|
| Implementation tracker | `Art/PhaseX/PHASE_X_PROGRESS.md` (sections and milestones, with the evidence beside each) |
| Created and modified file inventory | `Art/PhaseX/PHASE_X_FILE_INVENTORY.md` (from git, Phase X baseline `8ffa272` to master) |
| Asset manifest | `Art/PhaseX/PHASE_X_ASSET_MANIFEST.md`, with `Art/PhaseIX/PHASE_IX_ASSET_MANIFEST.md` for older assets |
| Biome architecture | Tracker rows 8-13 and milestone 2. Data lives in `Assets/Resources/World` (`DestinationDefinition`, `BiomeDefinition`, `GenerationProfile`): one generator, one profile per destination |
| Hollowdeep generation report | Tracker rows 14-23 and milestones 3-6. Section 192 sweep in `Art/PhaseIX/PHASE_IX_TEST_RESULTS.md`. Engine captures in `Art/PhaseX/Hollowdeep/` |
| Minerals and resources | Tracker rows 24-29. Prices and yields in `Art/PhaseX/PHASE_X_BALANCE_CONFIG.md`. Economy audit (156-160) in `PHASE_IX_TEST_RESULTS.md` |
| Creature behaviour | Tracker rows 38-44 (Crystalback, Burrower, Sentinel, Deepcrawler, vibration sense, ecosystem). Model and animation sheets in `Art/PhaseX/Hollowdeep/Creatures/` |
| Boss abilities | Tracker rows 45-68 (Iron Colossus phases, armour, Furnace Breach) and 129-132 (variants). The Sovereign is covered by `Art/PhaseVIII/Documentation.md` |
| Contracts, reputation configuration | Tracker rows 73-82; `GuildContracts.cs`, `GuildStanding.cs` (rank thresholds F 0, E 40, D 100, C 220 and up) |
| Mastery configuration | Tracker rows 95-99; `AbilityMastery.cs` |
| Equipment sets | Tracker rows 100-104; `EquipmentSets.cs` |
| Camp and caravan upgrades | Tracker rows 111-128; `CampWorks.cs`, `CaravanWorks.cs` (mineral costs on second and third levels) |
| Save migration report | Tracker rows 168-175 (`SaveVault`: versioned file, checksum, backup of the old format). SaveCheck 22/0 |
| Performance report | `Art/PhaseX/PHASE_X_PERFORMANCE_REPORT.md` (first standalone measurement) |
| Multiplayer validation | **Not done.** Multiplayer was put on hold on 2026-12-15. Only the earlier local two-process rehearsals exist (milestones 1, 2, 4). Internet play has never been tested |
| Animation contact sheets | `Art/PhaseX/Hollowdeep/Creatures/`, `Art/PhaseVIII/Evidence/`, `Art/PhaseX/Appearance/Review/`, `Logs/Appearance/Looks.png` |
| Environment screenshots | `Art/PhaseX/Hollowdeep/Engine*.png`, `Art/PhaseX/Lighting/` |
| Gameplay recordings | None. Batch-mode Unity cannot record video. Captures are stills |
| Test results | `Art/PhaseX/PHASE_X_TEST_RESULTS.md`, `Art/PhaseIX/PHASE_IX_TEST_RESULTS.md`, `Art/PhaseX/CAMPAIGN_TEST.md` |
| Known limitations and blockers | Below, and `Art/PhaseX/PHASE_X_KNOWN_ISSUES.md` |

## State at wrap-up

Milestones 1 to 27 and 29 to 31 have been validated by tests. In addition:

- **Milestone 34:** the standalone build is done.
- **Milestone 35:** the solo half of the campaign test passed.
- **Milestone 36:** this round of refinement is done.
- **QA:** the solo parts of sections 192-200 passed. Every suite in the final sweep passes with no failures, as listed in `PHASE_IX_TEST_RESULTS.md`.

Milestones 28 and 33 are multiplayer work (pings, gestures, trading, reconnection, multiplayer integration) and were not started, because multiplayer is on hold.

What is not finished:

| Item | State |
|---|---|
| Milestone 32, art, animation, audio and lighting polish (161-167) | **In progress (phase-x).** Lighting moods are merged. The rest was still being worked on at wrap-up |
| Sections 137-145, social and quality of life | Not started. Mostly voice and party features, so on hold with multiplayer |
| Sections 168-171, 201-203 and 211, authority, cooperative QA, multiplayer deliverables | On hold with multiplayer |
| Item 139, the boss presentation | The new sword is merged and tests pass. Nobody has watched a live fight |
| Phase VIII+ checklist | Many boxes still open in `Art/PhaseVIII/Checklist.md` that need watching by eye |

## Known limitations

1. **Audio has never been listened to.** Every cue is synthesised and has only been confirmed to load. Acoustic profiles are part of the unfinished milestone 32.
2. **Nothing has been played by hand.** All validation is automated Play Mode, edit mode or build smoke runs. Feel, readability and fun are untested.
3. **Art is blockout quality in places.** Hollowdeep modules and props are authored through Blender's Python and reviewed as stills.
4. **No video evidence.** The batch tooling only produces stills.
5. **Single player only.** Multiplayer code exists and was rehearsed locally earlier, but it is on hold and was not regression-tested this phase.
6. **Only one copy.** Nothing is pushed to a remote. The project lives only on this PC, with git history in the main folder.

## Genuine unresolved blockers

- **Multiplayer validation** needs a decision to resume multiplayer, and then a second machine for internet play.
- **Manual acceptance (Pass Three)** needs a person to play. That is the playtest now starting.
