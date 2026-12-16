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

## Names (chosen by the person, 2026-12-16)

- **Product:** DUNGEON. **Company:** Xero Studios. **Version:** 0.1.0, shown as V0.1.0 on the title.
- `PhaseXBuild.Release` sets them for the release build only and puts the old ones back after, so development builds
  (and every worker's save-safety routine) keep using `DefaultCompany\Dungeon` for now.
- **Save migration:** the new names move the save folder to `%USERPROFILE%\AppData\LocalLow\Xero Studios\DUNGEON` and the
  settings to `HKCU\Software\Xero Studios\DUNGEON`. On the first launch `SaveMigration` copies the old `Saves` folder and
  the old settings key there, checks each file by SHA-256 and every setting by name, and writes
  `migrated-from-DefaultCompany.txt`. It copies, never moves: the old save and settings stay as a backup. If the new
  folder already holds a save, nothing is copied over it. MigrationCheck 8/0.
- **Checked 2026-12-16, 6:33 AM:** a release smoke run migrated the person's real save (3 files, all hashes matched)
  and 247 settings, loaded the campaign, 0 errors. The smoke script then set the run's copy aside and removed the new
  folder and key, so the person's own first launch still migrates; the old save and settings were unchanged.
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
