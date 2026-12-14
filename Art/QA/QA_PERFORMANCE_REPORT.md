# QA performance report

State: **no runtime performance baseline exists yet.** No frame rate, frame time, memory or network figure has been measured by QA. The figures below are the only timings taken, and they are editor batch-mode timings of generation, not gameplay.

## Hardware

AMD Ryzen 5 9600X (6 cores, 12 threads), 63 GB RAM, Radeon RX 9070 XT, Windows 11. Unity 6000.4.1f1, URP 17.4.

## Measured so far (editor, batch mode, below-normal priority, another Unity instance running)

| What | Figure | Source |
|---|---|---|
| Plan generation, three days, per seed | 14.7 ms mean (147 s for 10,004 seeds, each built twice for the determinism check) | `Logs/01-Plans.log` |
| Build geometry, bake NavMesh, grow twice, and walk about 150 legs | 352 ms mean per seed, 864 ms worst | `Logs/04-Walk-101-200.log` |

The second figure bounds the hitch a player sees when a night passes: the whole three-day build and bake fits in under a second in the editor, so one night's growth is a fraction of that. It is not a substitute for measuring the hitch in a standalone build.

## Read from the code, not profiled

- Logging on every hit, gold change and pickup (QA-007).
- `KistaWorld.Portal` searches the scene for `NetworkTraveller` every frame on a host until the throne doors open (suspected item S-3).
- `RunManager` contains 23 scene-search calls and `DungeonGenerationDirector` 18; whether any run per frame has not been checked.
- Every room carries two to four point lights without shadows and a 34-per-second particle emitter per fire; `KistaWorld.Update` already switches lamps off beyond 33 m and hides sectors beyond 110 m.

None of these is a finding until a profile says so.

## Plan

1. Standalone development build from `.QAMirror` into `Art/QA/Build/`.
2. Scripted captures of frame-time distribution (mean, 95th and 99th percentile, worst), managed memory and GC count over 60 s in: camp; Kista day one at the gate; Kista day three in the deepest room; the throne hall with the sovereign awake; a day-three dungeon with every nest triggered.
3. Repeat with a second process joined.
4. Ten consecutive expeditions in one process, recording memory after each return to camp.
