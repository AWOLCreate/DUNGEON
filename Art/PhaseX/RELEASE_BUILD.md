# Release build (RR-003) and hardware targets (RR-010)

## Making a release build

Run `-executeMethod PhaseXBuild.Release` (in the mirror: `.\Art\PhaseX\x-mirror.ps1 run PhaseXBuild.Release <log>`).

- **Output:** `Art/PhaseX/Release/Dungeon.exe`. Development builds stay at `Art/PhaseX/Test`.
- **Build type:** not a development build, so there is no "Development Build" watermark.
- **Turned off in release:** everything that checks `Debug.isDebugBuild`:
  - the developer console (F5), the skill debug panel (F6) and the combat debug view (F7);
  - the travel and cycle keys (Ctrl+1/2/3, N, R, F8) and the camp hour (F4);
  - Kista's debug overlay (F11/F12), the party debug line (F3) and the sound cue board (F9/F10);
  - the Y revive;
  - the test harnesses `-smoke`, `-perf` and `-hudshot`. The title screen ignores those arguments too.
- **Removed after the build:** the `*_BurstDebugInformation_DoNotShip` folder.
- **Checked on 2026-12-15 at 10:40 PM:** the release build boots to the title with 0 errors in the log. Your save and settings were set aside for the run and came back intact.

## Waiting on the person

- **Product name:** still `Dungeon`. It is shown on the title screen through `Application.productName`, so a new name appears there automatically.
- **Company name:** still `DefaultCompany`. Changing it moves the save folder, from `%USERPROFILE%\AppData\LocalLow\DefaultCompany\Dungeon` to a new folder, and moves the settings registry key. Existing saves would seem to vanish. Rename it only together with a one-time migration that copies `Saves` and the registry key to the new place on first launch.
- **Version:** still `0.1.0`.
- **F2 (party menu):** still reachable, because multiplayer is on hold rather than removed. The F2 hint on the solo HUD belongs to RR-005.

## Proposed hardware targets (RR-010, for approval)

Measured only on the development machine:

- **CPU / GPU / RAM:** Ryzen 5 9600X, RX 9070 XT, 64 GB.
- **Kista tour at Medium, 1080p, no frame cap:** 416 fps average, 14.6 ms at the 99th percentile.

The targets below are proposals, not measurements. They are inferred from that headroom and from the Low preset's savings:

| | Minimum (Low preset, 1080p, 30-60 fps) | Recommended (Medium, 1080p, 60+ fps) |
|---|---|---|
| CPU | 4 cores, 2017 era (Ryzen 3 1300X / Core i5-7400) | 6 cores (Ryzen 5 3600 / Core i5-10400) |
| GPU | GTX 1050 Ti / RX 570, 4 GB | GTX 1660 Super / RX 5600 XT, 6 GB |
| RAM | 8 GB | 16 GB |
| Disk | 1 GB free | 1 GB free, SSD |

**Presets:**

| Setting | Low | Medium (default) | High |
|---|---|---|---|
| Shadows | Low | Medium | High |
| Render scale | 75% | 100% | 100% |
| Lights | 2 | 8 | 8 |
| Anti-aliasing | off | MSAA 4x | MSAA 8x |
| Textures | half | full | full |
| Point lights casting shadows | 1 | 2 | 4 |

**Still to do:**

- Measure Low on a low-end machine with `-perf`, or at least at 50% render scale on this one.
- Garbage collection is about one GC per 70 to 90 frames: under 1 a second at 60 fps, but more often when uncapped.
- One perf tour showed a single 2.5 s hitch entering Hollowdeep with the window unfocused. It has not been reproduced.
