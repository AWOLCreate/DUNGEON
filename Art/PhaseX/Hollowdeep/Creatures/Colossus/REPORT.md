# Iron Colossus: measured against the brief

Seconds from the start of each move, read from the running game at 30 frames a second (so up to 0.03 late). "Brief" is the tables in sections 6 and 8.

| # | Move | Lock (brief) | Lands (brief) | Opening (brief) |
|---|---|---|---|---|
| 1 | Dead Weight | 0.80 (0.80) | 1.20 (1.15) | free at 3.00 (3.00) |
| 2 | Rail Sweep | 0.73 (0.70) | 1.27, as the cap reaches the victim (0.95 to 1.60) | free at 2.73 (2.70) |
| 3 | Ore Rake | 0.43 (0.40) | 0.70 (0.65) | free at 2.00 (2.00) |
| 4 | Seized Joint | 0.50 (0.50) | 0.90 (0.85) | free at 2.00 (2.00) |
| 5 | Fault Line | 0.80 (0.80) | seam runs from 1.75 (1.75) | free at 3.20 (3.20) |
| 6 | Broken Haul | 1.00 (1.00) | 1.57, by distance (1.30 to 2.05) | free at 3.43 (3.40) |
| 7 | Foundry Rush | 0.57 (0.55) | burn 0.87, lands 1.00 (0.85) | vent 1.70 (1.70) |
| 8 | Hook Turn | 0.33 (0.30) | burn 0.70, lands 1.07 (0.80 to 1.60) | vent 1.73 (1.70) |
| 9 | Piston Drop | 0.83 (0.80) | 1.17 (1.10) | free at 3.00 (3.00) |
| 10 | Crosscut | jump, then 0.30 into the blow (0.30) | 0.50 after its lock (0.30 to 0.80) | vent 1.70 (1.70) |
| 11 | Furnace Vault | 1.07 (1.05) | 2.03 (2.00) | free at 4.03 (4.02) |
| 12 | Backdraft | 0.50 (0.50) | 0.93 (0.75 to 1.15) | vent 1.70 (1.70) |
| 13 | Last Shift | three knocks, then each beat as above | as above | vent 2.60 set (2.60) |

Damage, guard rules, ranges, weights and cooldowns are the brief's own numbers. They live in `ColossusMoves.asset` and `Colossus.asset`, written by `ColossusBuild`.

## Changed from the brief or the pack

- The supplied Rise barely moved. He now sleeps slumped over the haft and heaves himself up in two efforts, in the same 5 s.
- Backdraft stays live 0.15 s longer than first built, so that it answers someone at his left boot, as section 11 asks.
- Someone who has walked in under his arms does not turn the Fault Line round on themselves: the seam stays within 35 degrees of his front.
- Six caged work lamps hang on the pillars: without a fire in him the first half was too dark to read.

## Tests

`ColossusTrial.Run [-only moves,feet,...]`, `ColossusTrial.Look [-look Rush,...] [-frames 24]`.
On merged master: 578 checks, 0 failures. Ten-minute fights: first half 129 strings, second half 125 and 128, all passing.

## Known and unverified

- Nobody has played it or listened to it. Difficulty is measured only against a scripted runner.
- Turning is the brief's 40 and 75 degrees a second, so someone circling close can keep him turning for some seconds (longest seen 6.5 s).
- Two players were tried with a second body on one machine; network play is unverified.
- Small overshoots remain in a few claw poses: Piston at frame 34, the jam at frame 2, and the claw dips just under the floor in the Rake and Vault.
- No playable build has been made with this fight.
