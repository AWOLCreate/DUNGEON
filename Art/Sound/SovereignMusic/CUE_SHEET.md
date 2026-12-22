# The Last Sovereign of Kista: music cue sheet

For whoever writes the game code. The person approved the first piece (`Sovereign_first_piece.wav`); this is the full set in that sound. They have not heard the set yet. Numbers marked (start) are untested in the game.
Files are in `Stages/`: WAV, 48 kHz, 16-bit, stereo, each peaking at .82. Loops are seamless over the whole file, tails included.

## 1. What plays when

| Piece | File | Length | Bars | bpm | Key | Plays while | Volume (start) |
|---|---|---|---|---|---|---|---|
| Rise | Rise | 8.09 s | - | - | D minor | he gets up; stage 1 starts at 4.09 s | .57 |
| 1 | Stage1_ForgottenKing | 50.625 s, 2,430,000 samples | 18 | 64 | D minor | 100 to 75% | .65 |
| 2 | Stage2_OldBlade | 45 s, 2,160,000 samples | 16 | 64 | D minor | 75 to 50% | .72 |
| Turn | Awakening | 8.49 s | - | - | D minor | from his knee; stage 3 starts at 4.49 s | .80 |
| 3 | Stage3_Unbound | 45 s, 2,160,000 samples | 32 | 128 | D minor | 50 to 35% | .91 |
| 4 | Stage4_DeadGuard | 45 s, 2,160,000 samples | 32 | 128 | D minor; bars 17 to 24 in G minor | 35 to 18% | .99 |
| 5 | Stage5_Coronation | 45 s, 2,160,000 samples | 32 | 128 | D minor | 18% to death | 1.0 |
| Change | Switch_Old | 6 s | - | - | none (iron on D) | over 1 to 2 | .43 |
| Change | Switch_Unbound | 6 s | - | - | none (iron on D) | over 3 to 4 and 4 to 5 | .61 |
| Death | Death | 19 s | - | - | D minor | the moment he dies | .72 |

Multiply by `level` (start: the Colossus's value) and the player's music setting. The ratios hold after Unity's import "normalize", because every file has the same peak.
Three beats to the bar. A bar is exactly **135,000 samples (2.8125 s)** in stages 1 and 2, and **67,500 samples (1.40625 s)** in stages 3 to 5.

## 2. Changing stage
- Stages only go forward. After a big loss of health, go straight to the stage he is in now.
- Change on the next bar line, counted from the start of the current loop.
- The hit in a Switch file lands 1.0 s in: start it 1.0 s before the bar line. If less than 1.0 s is left, wait for the following bar.
- On the bar line, start the new loop from its first sample (fade in .03 s) and fade the old one out over .4 s. Use `dspTime` and `PlayScheduled`.
- Rise to stage 1, and Awakening to stage 3: start the loop at exactly 4.09 s / 4.49 s, no fade in, and let the one shot ring out over it.
- The turn: stop the loop where he drops to his knee (fade .12 s) and start Awakening at once. Cancel a waiting Switch. Do not dip during Awakening.
- Death: fade the loop over .3 s and play Death at once. If he dies during a Switch, cancel it.

Stage 5 opens with the menu theme, whole, for its first 22.5 s, so the player hears it even if he dies quickly.

## 3. Dips (start)
Taken from the levels that worked in the Colossus's recorded fight. One gain on all the music; if dips overlap, use the deepest.

| Trigger | Dip | Hold | Back in |
|---|---|---|---|
| Warning of a blow that cannot be blocked | -10 dB | .38 s | .25 s |
| Heavy blow or sword on stone | -6 dB | .12 s | .35 s |
| Light cuts, steps, blue fire | none | - | - |

The spec's warning is .7 to 1.4 s long. If its end gets buried, lengthen the hold before you deepen the dip. The Colossus's own steady sounds masked his warning as much as the music did, so also drop the blue fire to about half during a warning.

## 4. What was and was not checked
- Measured: loop lengths are whole bars; the step at each seam is smaller than ordinary steps inside the file; loudness rises from stage to stage (-19.3, -16.4, -13.4, -12.1, -10.8 LUFS at the volumes above).
- Not checked: anything against his sound effects, because the `King*.wav` files were not on the branch yet. Tell the music thread what is buried, in which stage and at what time in the loop.
- Bars 17 to 24 of stage 4 use E flat and C minor chords inside G minor. If the D and A bell or ghost choir sounds sour there, ask for that passage in D minor.
- Claude cannot hear the music; all checks are measurements.

## 5. Making them again
`source/kset.py <s1..s5|rise|turn|sw1|sw2|death>`, then `kpack.py`; `kdemo.py` makes the preview. Scratch paths assume `/root/w`.

## 6. As it plays in the game (2026-12-22)
- `Assets/Scripts/SovereignMusic.cs`; the ten files are in `Assets/Resources/Kista/Sovereign/Music`. His sounds come from `Art/Sound/king.py`.
- Level .55 (the Colossus's). Stages .65, .72, .86, .90, .90: a little under section 1, because in recorded fights the last three covered his horn. Rise .57, Awakening .80, Death .72, Switch .43 and .61.
- Dips: -10 dB for as long as his horn blows, so the music is whole again when the blow falls (`warning`); -6 dB, .27 s held, .35 s back, for a sword on stone (`blow`). None for light cuts, steps and fire. His fire falls to half while the horn blows.
- Checked in the game by `SovereignTrials.Run -only music`: changes land on the bar line to under a thousandth of a second, leaving and coming back, a paused game, a big loss of life, the turn cancelling a change that was waiting, his death and the player's.
- `fightmix.py` puts a recorded fight (`SovereignTrials.Run -only mix` or `film`) together again from the files and says how far each of his sounds stands clear of everything else; `-hear out.wav` saves it. `film.py` joins that to the pictures.
- `engine`, `brass`, `luth`, `mix` and `fight` are the Colossus's: they are kept once, in `Art/Sound/ColossusMusic`. Put that folder on `PYTHONPATH` to render these pieces again.
