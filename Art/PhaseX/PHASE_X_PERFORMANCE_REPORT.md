# Phase X | Performance report

First measurements, 2026-12-15, by phase-viii. Sections 176-182.

## How it was measured

- **Command:** `Dungeon.exe -perf <folder> -screen-fullscreen 0 -screen-width 1920 -screen-height 1080`. It is `Assets/Scripts/BuildPerf.cs` and runs only in development builds. Output goes to `Perf.txt`.
- **Build:** Windows development build 0.1.0, Unity 6000.4.1f1, built with `PhaseXBuild.Windows`. Development builds keep profiler hooks on, so a release build should run at least this fast.
- **Machine:** AMD Ryzen 5 9600X (6 cores, 12 threads), 63 GB RAM, AMD Radeon RX 9070 XT (16 GB), Windows 11.
- **Settings:** 1920x1080 windowed, PC quality, render scale 100%, Medium shadows, MSAA 2x. Vertical sync was off and there was no frame limit.
- **Frame times:** wall clock between frames. `runInBackground` was on, because the player pauses itself when its window loses focus. Earlier runs counted those pauses as 10 to 55 second stalls.
- **Focus caveat:** for most samples the window was not in focus, because the machine was being used. Rendering while unfocused may differ slightly from play in focus.
- **Play:** solo, with the player teleported through every room or hall every 0.75 s.

## Results (run KB264)

| Scenario | Average | Median | 99th percentile | Worst | Frames over 16.7 ms |
|---|---:|---:|---:|---:|---:|
| Camp, standing | 597 fps | 1.1 ms | 16.7 ms | 23.4 ms | 1% |
| Kista, at the entrance | 560 fps | 1.6 ms | 3.4 ms | 15.5 ms | 0% |
| Kista, touring every room (13 rooms) | 322 fps | 2.6 ms | 14.8 ms | 49.6 ms | 1% |
| Kista, 200 physical loot objects | 210 fps | 4.6 ms | 6.5 ms | 20.6 ms | 0% |
| Hollowdeep, touring every hall (16 halls) | 329 fps | 2.6 ms | 9.8 ms | 35.6 ms | 0% |
| Hollowdeep, heavy tremor every 2 s | 476 fps | 2.0 ms | 3.9 ms | 25.1 ms | 0% |

**Generation and loading:**
- A Kista dungeon loads and generates in 0.10 to 0.18 s. A Hollowdeep mine takes 0.09 to 0.17 s. Camp takes 0.10 to 0.13 s (0.62 s cold).
- These figures are on top of the scene change.

**Long-session stability, after 8 more scene loads alternating camp, Kista and Hollowdeep:**
- Allocated memory went from 323 MB to 309 MB. It did not grow.
- Reserved memory was 537 MB.
- 32 audio sources were alive at the end, the same as in a fresh scene.
- No errors or exceptions were logged.

**Garbage collection:** frequent, about 4 to 6 collections a second while touring. The managed heap stays small (16 to 24 MB), and no collection showed up as a frame spike above 50 ms. This allocation churn is the first thing to reduce if frame pacing matters.

## Against the target (section 177)

The target is a stable 60 FPS at 1080p on this machine. In the scenarios measured, 99% of frames took less than 16.7 ms. The worst single frame was 49.6 ms, during a room-to-room teleport. **The target is met for these scenarios only.**

Not measured yet:
- Both cinematic bosses.
- Large creature fights. The runs met at most 2 creatures awake at once.
- Foundry environments under load.
- Two- and four-player sessions, and network bandwidth. Multiplayer is on hold.

## Defect found and fixed

The first run (KB260) logged **43,526 errors**. In player builds, the Hollowdeep creatures and the Mimic had no baked pose banks. Builds cannot sample generic animation clips, so those creatures stood frozen and logged an error every frame.

The fix:
- `MonsterPoseBake` now bakes all ten creatures.
- `MonsterPoseBank` finds each bank beside its definition.
- A missing bank now warns once instead of every frame.

The next run (KB262) logged 0 errors.

## Sections 178-182: what this run does not cover

- **AI scheduling (178):** not profiled separately, because too few creatures were awake to load the AI.
- **Environment optimisation (179):** not audited. Draw calls, shadow-casting lights and LODs need a profiler capture.
- **Network performance (181):** multiplayer is on hold.
