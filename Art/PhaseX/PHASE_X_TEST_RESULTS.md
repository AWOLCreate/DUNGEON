# Phase X | Test results

Only tests actually run by Phase X are listed.

**None yet.** As of 2026-12-13 Phase X has run no build, no Play Mode suite and no multiplayer session.

Observed, not run by Phase X: the Phase IX session's standalone build (`Logs/IXbBuild.log`, 22:27) and two-process rehearsal (`Logs/IXb-regress.txt`, ends "rehearsal done"; captures `Art/PhaseVIII/Test/crew-P0-*.png`, `crew-P1-*.png`). These are that session's evidence, not Phase X validation.

## 2026-12-14 runs (Phase X mirror `.PhaseXTest`)

| Log | What | Result |
|---|---|---|
| X00-Build | Standalone development build, baseline 8ffa272 | Success. Unity then hung (no Exit call) and was killed; fixed in `PhaseXBuild` |
| X00-Crew-P0/P1 | Two-process scripted expedition, 30 ms latency, baseline build | Both exit 0; all stages logged; seed, room counts and layout hashes equal on host and client |
| X02-World | `PhaseXWorld.Check` (edit mode) | 30 checks, 0 failures |
| X02-Expedition | `PhaseIIITest.Expedition` (Play Mode, Kista regression on milestone 2 code) | 23 checks, 0 failures |
| X02-Build / X02-Crew-P0/P1 | Rebuild and two-process rehearsal on milestone 2 code | Build success; both processes exit 0; entered seed -337536608 13 rooms hash -1997085128, grew 18 rooms hash -1381431876, identical on host and client; sale quota 135 on both |
| X04a-Dress | `PhaseXWorld.Check` with dressing checks (40 seeds x 3 days, 914 rooms, 35 arenas, 23 distinct modules) | 37 checks, 0 failures |
| X04a-Expedition | Kista Play Mode regression after the `KistaPlan` change | 25 checks, 0 failures |
| X04a-Stress | `PhaseVIBuild.Stress` | Logged its result line with no exception (17/21/37/25 boss days, 36 rejections); process stopped by hand because the method never exits |

Not run: any manual play, any internet session, any performance capture, the other suites (Clash, Finish, Wear, Meet, QA walk).
| X04b-Profile | `PhaseXWorld.Check` with Hollowdeep profile checks | 40 checks, 0 failures |
| X03-KitSizes | `PhaseXWorld.Measure` | 19 Kista pieces measured |
| X03-ImportKit | `PhaseXWorld.ImportKit` (slot coverage, sizes against Kista, materials) | 13 checks, 0 failures |
| X03-WorldAfterKit | `PhaseXWorld.Check` with the kit assigned | 40 checks, 0 failures |
| X03-ImportKit (rerun) | Kit import after the colour fix | 14 checks, 0 failures |
| X03-Tour | `PhaseXTour.Hollow`: Play Mode, seed 7, Hollowdeep kit and profile through `KistaWorld` on a test-only destination copy borrowing Kista's residents, spoils and boss | 7 checks, 0 failures; 17 / 22 / 31 rooms over three days, 0 unreachable. Four captures looked at (two closely). Proves the kit stands and is walkable by NavMesh, not that it looks like a mine or plays well |
| X04c-Tour | Tour after roofing and wall-by-module change in `KistaArchitecture` | 7 checks, 0 failures |
| X04c-Expedition | Kista Play Mode regression after the same change | 23 checks, 0 failures |

| X04c-Build / X04c-Crew-P0/P1 | Standalone rebuild and two-process rehearsal (30 ms latency) on commit 0d087b1 | Build success; all stages on both processes; seed 21469111, 14 then 19 rooms, hashes -429935352 and 340684344 equal on host and client; sale quota 135 on both |

Still not done: the QA walk suite, a network run that enters Hollowdeep (it is not charted), any hand play, any internet session, any performance capture, listening to any sound.
