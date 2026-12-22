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

## The body, second pass (2026-12-22)

The model is kept; what was wrong with it is rebuilt by script.

- **Hammer face.** It was 144 triangles meeting at one point. Now a thick machined plate with a retaining ring, sunk bolts and clamps, a worn middle, dents and chipped edges, heat colours toward the nozzle.
- **Furnace.** Fire brick, separate coals with glowing cracks, slag moving under a grate, a sill, a wheel at the back.
- **Legs.** Segmented soles, toe and heel armour, and on each ankle a sliding collar on two springs, two side rams and a heel ram. The two boots differ.
- **Materials.** One for each kind of part (cast iron, forged and polished steel, brass, copper, oiled rod, brick, heat-stained and dusty iron), with wear where it belongs instead of rust everywhere. Three atlases: Body, Limbs, Forge.
- **Fire.** No particle cards. Flames are marched volumes (`ForgePlume.shader`) standing in the nozzle, both stacks and the furnace; soot, steam and heat haze (`ForgeSmoke`), embers that cool to ash (`ForgeEmber`), slag (`ForgeSlag`). A flash before it lights, smoke and slowly darkening iron after it goes out.
- **Machinery** (`IronColossusWorks.cs`). Struts aim and slide by themselves, collars sink on landings, wheel and governor turn, stacks shake, chains answer blows, steam escapes; in the second half the pressure builds and is let go in bursts, sooner the more he is hurt. Only for the eye.
- **Light.** A cold edge behind him and a weak fill, a furnace light that casts shadows, a glow off the floor, shade under the boots.
- **Clearance.** In the key poses his hands and hammer went up to 1.2 m into his own boots. `fix.py` turns the arms by the least that clears them and leaves the path of a live blow alone.

How to rebuild it, from this folder:

1. `blender -b IronColossus.blend --python forge.py -- <out> 4096` makes the new body and bakes its textures (originals in `source/`); copy `ColossusForged.blend` here and the textures to `Assets/Resources/World/Hollowdeep/Creatures/Colossus`.
2. Only if a clip or the body changed: `blender -b ColossusForged.blend --python fix.py -- <part> <of>`, then `-- join`. `clearance.py` measures what is left.
3. `blender -b -Y ColossusForged.blend --python build.py -- export`, then `PhaseXCreatures.BuildColossus` in Unity.

## Grip, sound and music (2026-12-22)

- **Grip.** He holds the hammer like a hammer: the shaft runs forward out of the fist, never down out of it. `grip.py` turns the shaft round the drum, slides the fist along it and bends the arm to follow, frame by frame, in 42 clips. The path of the drum in every live blow is untouched; only where the hammer rests between blows has moved (`REST`, `W`).
- **Running sounds** (`IronColossusSound.cs`, made by `Art/Sound/colossus_machine.py`, no recordings). A slow engine in the first half that dies as he goes to his knees; a fast one that misses more often the nearer he is to his end; furnace, hammer jet and governor, heard for as long as they are seen; vents, springs, leaks, ratchet; and new steps, impacts, ignitions, hits, plates and death.
- **Music** (`IronColossusMusic.cs`; files and scripts in `Art/Sound/ColossusMusic`). Six stages by his life, three at 60 beats a minute and three at 120, that only go forward. A change waits for a bar line on the sound card's clock, with a switch laid over it. The restart and his death have their own pieces. Silent while he sleeps and rises, for a dead player, and outside the hall. One count runs through each half for engine and music.
- **What the music gives way to.** His warnings (10 dB), his blows (6), the steam when he is open (5). Where these differ from the cue sheet it is because of a recorded fight: with the sheet's 6 dB the whine before a burn was under his own engine, fire and music (best band about -1 dB in stages 4 to 6). Now the whine is louder (.85), engine and fire draw in to half while he warns, and it stands about 6 to 9 dB clear. The dips are shorter than the sheet's, since longer ones had the music down for nearly 60% of the second half; it is now about 40%. Loose vents make no dip.
- The running sounds and cues are dark: under 1% of the energy of any file is above 4 kHz.

To rebuild the grip after a change to a clip: `grip.py -- solve <clips> <part>` for a few at a time (it takes about 20 minutes of processor time for all), join the parts into `grip.npz`, then `build.py`.

## Tests

`ColossusTrial.Run [-only moves,feet,...]`, `ColossusTrial.Look [-look Rush,...] [-frames 24]`.
On this tree: 609 checks, 0 failures; PhaseXColossus 30, executions 69, boss variants 30, boss resume 13, all passing. Ten-minute fights: first half 129 strings, second half 125 and 128, all passing.

## Known and unverified

- Nobody has played it, and nobody has listened to its sounds or music: they were checked only by measurement. Difficulty is measured only against a scripted runner.
- Turning is the brief's 40 and 75 degrees a second, so someone circling close can keep him turning for some seconds (longest seen 6.5 s).
- Two players were tried with a second body on one machine; network play is unverified.
- What still touches (clearance.py, in game metres; hands on a boot are measured from the floor up, which overstates a fist resting on top of one): his right fist brushes the top of his right boot at the end of the spinning hook (up to 0.9) and as the wide sweep returns (0.6); the hammer grazes his right pauldron up to 0.7 as it comes back to rest after Vault and 0.6 in Piston; his forearm meets his boot (0.6) as Piston lands. All of it is between blows or in the follow-through.
- During a burn a patch of the coal bed shows as pale speckle from low at his side. Dimming the coal and furnace glow does not change it; most likely the jet light at close range, not proven.
- No playable build has been made with this fight.
