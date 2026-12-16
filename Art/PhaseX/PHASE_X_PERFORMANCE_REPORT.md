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

## Long-session soak (section 182), 2026-12-16

**How to run it:**

```
Dungeon.exe -perf <folder> -soak <minutes>
```

Run it through `Art/PhaseX/smoke.ps1 -Extra '-perf',$folder,'-soak','30'` so the save and settings are set aside.

**What each cycle does:**
1. Loads camp.
2. Loads Kista and plays for 60 s: it tours room by room and swings at any creature within 3 m, with health topped up.
3. Does the same for Hollowdeep.
4. Runs a full collection and writes a memory line.

The soak turns off the novice grace, because a fresh profile would otherwise find most dens empty. It also counts every static collection in the game's code and names the ones that grew since cycle 1.

**Results, all on the development machine with a development build:**

| Run | Length | Problems logged | Loads | Allocated after collection | Managed after collection |
|---|---|---|---|---|---|
| Soak 1 (grace on) | 30 min, 14 cycles | 0 | 0.10 to 0.27 s (first camp 1.0 s) | +29 MB, flat from cycle 10 | +9 MB |
| Soak 2 | 30 min, 14 cycles | 0 | 0.10 to 0.2 s | +18 MB | +15 MB, about +1 MB a cycle at first, slowing |
| Soak 3 (names growing collections) | 12 min, 6 cycles | 0 | same | +6 to +35 MB, moving up and down | +7 MB |
| Soak 4 (2 hours, 01:04 to 03:05 Central) | 2 h, 55 cycles | 0 | same | 352 to 404 MB, within 368 to 387 MB for cycles 5 to 54 | 20 to 48 MB: +12 MB in the first 5 cycles, then about +0.3 MB a cycle, still rising slowly |

- **Frame rate while playing:** 260 to 560 fps average. The 99th percentile was under 16.7 ms whenever the window was focused.
- **Garbage collection:** about one collection every 75 to 90 frames.

**No unbounded static collection.** Every static list that grew follows the current scene and comes back down:
- creatures (`MonsterBrain.group`), interactables, burrows, carts and tracks, and the noise list.
- The rest are bounded caches: `MonsterPoseBank.cache` (5 to 9) and `CreatureVariants.made` (3 to 5).

**Leak fixed:** `LightLife.Skip` kept the destroyed lamps of every dungeon. It is now pruned on each scene load.

**Not settled:** whether the managed rise (about 15 MB over 30 minutes, slowing) levels off over several hours or is Mono heap fragmentation. A 2-hour soak would show it.

**Not covered:**
- Boss fights.
- Hand play.
- The release build. Its harnesses are off by design, so a soak of it needs a development build.
