# UI verification record

Verified on the local Windows machine on 2026-12-20. Reports are under Dungeon-polish and the sibling Dungeon-logs directory. Tests use an isolated profile. Production saves and system volume were preserved.

| Area | Result and evidence |
|---|---|
| Committed build | UICommittedBuild and UICommittedRelease succeeded from an archive without unrelated working-tree edits. Regular-player startup succeeded. |
| Game phases | UiShots-phases verified camp, dungeon, return, guild, camp, invalid direct dungeon-to-guild travel, skip and reduced motion, with zero player errors. |
| Inventory | UICommittedInventory passed 76 checks. Includes synthetic keyboard/controller inputs, comparisons, drag/drop and cursor restoration. Layout trials cover six resolutions at 100% and 160% text. |
| Campaign | PhaseHollowdeep passed 23 checks. The beginner campaign passed 28. Both use documented automated fixtures. |
| Stations and saves | Title 15, settings 37, journal 10, caravan 15, camp works 23, camp stations 45, guild 12, contract board 17, forge 16, death 13, saves 22 checks passed in the logs listed in UI_STATUS. |
| Audio | FullVerificationAudio passed 6 injury-audio checks. FullVerificationDevice passed 5 live audio-device checks, with output muted. This verifies playback behavior, not subjective mix quality. |
| Two players | NetHost and NetGuest each completed camp → dungeon → camp → guild over actual loopback TCP. Both logged zero errors. |
| Four players | FourHost and FourGuest1–3 each completed the same route over actual loopback TCP. All four logged zero errors. Readiness inputs are set by the development test driver. |
| Scene and loot performance | FullVerificationPerf exercised camp, Kista, Hollowdeep, 200 physical loot objects, tremors and repeated scene loads. Zero logged errors. Allocated memory was 427 MB after the repeated loads, compared with 440 MB before them. The initial dungeon samples contained no creatures, so they do not measure crowd combat. |
| HUD comparison | UiShots-hudperf alternated legacy and guild HUDs for three pairs of samples at the same frozen staircase and resolution. Legacy/guild median frame times were 2.39/2.49, 2.21/2.30 and 2.42/2.61 ms. Guild HUD p99 values were 8.02, 10.94 and 12.63 ms. Zero logged errors. These are whole-frame development-player timings, not isolated UI profiler costs. |
| Active boss performance | UiShots-combatperf exercised 6 phase-I and 5 phase-II attack starts, with zero logged errors. Median frame times were 2.88/3.45 ms and p99 12.21/17.60 ms. The controlled player is invulnerable and kept within melee range. This tests live boss simulation and rendering, rather than player skill or crowd combat. |
| Boss region contact | The old trial depended on an unarmed, un-aimed strike at a moving knee. The revised fixture equips a carried shortsword, waits for the equip action, aims a thrust at the torso and requires real region contact plus health loss. Fixture health and equipment are restored before the awakening checks. FullVerificationBossTorso passed 85 checks. FullVerificationBossTorsoRepeat2 also passed all 85 checks. |

## Follow-up fixes

The active encounter run exposed assumptions about initialized Health components in population and ambush readers. These readers now tolerate initialization delays. The screenshot driver's Quiet routine now disables the spawner component while keeping its hierarchy active, so explicitly spawned overnight actors receive Awake. These changes were verified on the clean source snapshot.

The first EcologyCheck.World run passed 29 of 30 checks. Its roaming fixture could choose a two-room suitable territory while requiring three distinct rooms. The revised fixture requires at least three connected suitable rooms within the configured territory. FullVerificationEcologyTerritory passed all 30 original assertions, including NavMesh movement, pack travel and territorial limits. No roaming AI rule was changed.

The boss fixture supplies an actual carried weapon, waits for equipment readiness and aims at a real body region. It restores fixture health and equipment before the awakening test. It preserves the actual health-loss and part-contact assertions. Earlier misses and failed setup attempts remain in the logs.

## Limits that must stay visible

- The owner confirmed that no physical controller is available. Controller inputs are synthetic. Physical-device connection and button delivery cannot be verified here.
- Multiplayer uses separate local processes and loopback sockets. It does not verify remote LAN or internet conditions, packet loss, high latency or remote-machine performance.
- Audio output remained muted. Subjective listening and sound-device quality are unverified.
- Automated campaign fixtures use invulnerability and controlled scene or item setup where documented. They are not an uninterrupted human playthrough.
- Visual review of the menu capture suite was at 1280×720. Inventory has the wider resolution matrix. That matrix does not establish every other page at every resolution.
- Existing Unity search-index exceptions occurred in several editor runs separately from their assertions. Runtime player error totals are reported separately.

A finite verification route cannot establish the absence of all possible bugs. Failed attempts remain in the logs. Do not replace these limits with a blanket completion claim.
The final actor-lifecycle and active-combat rerun used FullVerificationMeleeBuild and UiShots-combatperf after correcting the den fixture. The early failed benchmarks were rejected because they recorded no attacks or logged errors. FullVerificationBossTorso and FullVerificationBossTorsoRepeat2 each passed all 85 checks. The source changes fix test setup and delayed initialization. They do not enlarge combat volumes or change damage rules.

FullVerificationRelease succeeded after the initialization fixes. The final phases rerun logged zero errors in normal and reduced-motion mode. See VerifiedReleaseStartup.log for the regular-player startup check. The full-verification changes are limited to lifecycle null guards, meaningful test-fixture setup, development-only capture modes and this evidence record.



