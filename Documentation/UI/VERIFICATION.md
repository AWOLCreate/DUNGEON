# UI verification record

Verified on the local Windows machine on 2026-12-20. Reports are under Dungeon-polish and the sibling Dungeon-logs directory. Tests use an isolated profile. Production saves and system volume were preserved.

| Area | Result and evidence |
|---|---|
| Committed build | UICommittedBuild and UICommittedRelease succeeded from an archive without unrelated working-tree edits. Regular-player startup succeeded. |
| Game phases | UiShots-phases verified camp, dungeon, return, guild, camp, invalid direct dungeon-to-guild travel, skip and reduced motion, with zero player errors. |
| Inventory | UICommittedInventory passed 76 checks. Includes synthetic keyboard/controller inputs, comparisons, drag/drop and cursor restoration. Layout trials cover six resolutions at 100% and 160% text. |
| Campaign | PhaseHollowdeep passed 23 checks. The beginner campaign passed 28. Both use documented automated fixtures. |
| Stations and saves | Title 15, settings 37, journal 10, caravan 15, camp works 23, camp stations 45, guild 12, contract board 17, forge 16, death 13, saves 22 checks passed in the logs listed in UI_STATUS. |
| Sound bank data | Art/UI/verify-sound-bank.ps1 decoded all 734 shipped Resonance WAV files, totaling about 784.6 seconds. No malformed, nonfinite or silent files were found. Twenty-four files have isolated full-scale samples, flagged in AudioBankAudit/files.json for listening review. Numeric peaks alone do not classify audible distortion. |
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
- The full menu suite has 25 captures per run at 1280×720, 1920×1080, 1600×1000 and 1920×810. The last two runs used the restored secondary-display render window, enforced actual dimensions, nonblank-frame checks and zero-error reports. Representative layouts were visually reviewed. Inventory also has its wider offscreen resolution matrix.
- Live 2560×1440 capture remains unverified on this two-1080p-display setup. The rejected probes clamped, returned transparent frames or failed framebuffer readback, including the DirectX 11 probe. They are excluded from visual passes.
- Existing Unity search-index exceptions occurred in several editor runs separately from their assertions. Runtime player error totals are reported separately.

A finite verification route cannot establish the absence of all possible bugs. Failed attempts remain in the logs. Do not replace these limits with a blanket completion claim.
The final actor-lifecycle and active-combat rerun used FullVerificationMeleeBuild and UiShots-combatperf after correcting the den fixture. The early failed benchmarks were rejected because they recorded no attacks or logged errors. FullVerificationBossTorso and FullVerificationBossTorsoRepeat2 each passed all 85 checks. The source changes fix test setup and delayed initialization. They do not enlarge combat volumes or change damage rules.

FullVerificationRelease succeeded after the initialization fixes. The final phases rerun logged zero errors in normal and reduced-motion mode. See VerifiedReleaseStartup.log for the regular-player startup check. The full-verification changes are limited to lifecycle null guards, meaningful test-fixture setup, development-only capture modes and this evidence record.

## Reproducing rendered captures

Run Art/UI/verify-rendered-player.ps1 with the development player. For example, use -Width 1600 -Height 1000 -Mode sheets. The runner identifies only its own process's render window, places it on the secondary display without activation, keeps system volume unchanged, waits for completion and cleans up its own test player on timeout. The driver checks the actual viewport dimensions and framebuffer content, and exits nonzero when errors are logged.

The earlier VerifiedMenus2560x1080 and VerifiedMenus1600x1000 runs had transparent framebuffers despite zero-error logs. They are rejected. Valid replacements are Renderedsheets1600x1000 and Renderedsheets1920x810, each with 25 new captures and zero errors. Menus1920x1080 contains the earlier valid 1080p suite. The saved PowerShell runner was also tested with a 1600×1000 title capture.

No microphone or unrelated application audio was recorded. The WAV audit is an offline data check. Subjective live-mix listening remains outside the evidence.

## Populated progression review

Renderedadvanced1280x720 and Renderedadvanced1600x1000 each passed with 28 nonblank captures, enforced viewport dimensions and zero player errors. They cover all five Camp subpages both before construction and after building, all 15 talent branches, and locked, eligible and learned Lore cards. The fixture uses scratch progression stores and real build, deposit, discovery and spend APIs. It waits for the starting equipment action and asserts the journal is open for every Camp capture. The earlier world-only locked-Camp images were rejected and replaced.

This review found a real layout defect: Lore's ten discovered cards extended into the mentor and identification controls. ThiefPanel now scrolls the cards within a bounded region, keeps those controls outside it, centers the panel and resets scroll when switching branches. Both bottom-of-list captures show the later cards clear of the footer. FinalTalentRegression passed 47 checks. Its editor log also contains the previously observed Unity search-index exception outside the assertions.

Renderedtitle1280x720 passed four nonblank title captures with zero player errors. The replacement confirmation, recovered-save warning and unreadable-save warning were visually reviewed over the live gate. This is a presentation fixture that restores private display fields and diagnostic counters in finally. It does not replace, corrupt or delete save files. Save behavior remains covered by the separate TitleCheck and SaveCheck results above.

FinalUiRelease rebuilt the standard Windows player after the Lore layout fix with zero build errors. FinalUiReleaseStartup.log records its muted startup check. The player remained running through the check without logged startup exceptions and was then closed. The verified source snapshot matches the six final source/meta files, ignoring trailing whitespace normalization.

