# Iron Colossus music by stage: cue sheet (version 3 sound)

For whoever writes the game code. This replaces the cue sheet and files in `Stages/` (rejected sound). The person liked the version 3 sound and asked for more energy late; they have not heard these loops yet. Numbers marked (start) are starting points nobody has heard in the game.
All files: WAV, 48 kHz, 16-bit, stereo. Loops are seamless over the whole file.

## 1. What plays when
`b` is `breachAt` (normally .50, .65 for the overheated variant). Health is his share of life.

| Stage | File | Length | bpm | Plays while | Volume (start) |
|---|---|---|---|---|---|
| 1 | Stage1_ColdIron | 48 s, 12 bars | 60 | Fighting, from 1.0 down to b + (1-b) x 2/3 (.83) | .52 |
| 2 | Stage2_TheMen | 48 s, 12 bars | 60 | down to b + (1-b) x 1/3 (.67) | .56 |
| 3 | Stage3_FullMarch | 48 s, 12 bars | 60 | down to b | .76 |
| - | Restart (one shot) | 9 s | - | starts with Breaching | .69 |
| 4 | Stage4_FurnaceLit | 48 s, 24 bars | 120 | boots land, down to b x .72 (.36) | .92 |
| 5 | Stage5_Overrun | 48 s, 24 bars | 120 | down to b x .44 (.22) | .94 |
| 6 | Stage6_LastHeat (choir included) | 48 s, 24 bars | 120 | until he dies | 1.0 |
| - | Death (one shot) | 14 s | - | the moment he dies, not on a beat | .87 |
| - | Switch_Cold / Switch_Hot (one shots) | 6 s | - | over a stage change | .28 / .55 |

Multiply by `level` and the player's music setting. Set `level` to .55 (start; it is .42 now). Every file peaks at .82, so Unity's import "normalize" raises them all equally and these ratios hold.
The old `Last` layer is no longer used.
Keys rise with the stages: 1 to 4 in D minor, 5 in E minor, 6 and Death in F minor. Switch files have no key, so they fit between any two.

## 2. Changing stage
- Stages only go forward. If he loses a lot of health at once, go straight to the stage he is in now.
- Change on the next bar line: every 4 s in stages 1 to 3, every 2 s in stages 4 to 6, counted from the start of the current loop.
- The hit in a Switch file lands exactly 1.0 s in. Start it 1.0 s before the bar line. If less than 1.0 s is left, wait for the following bar.
- At the bar line start the new loop from its first sample (fade in .03 s) and fade the old one out over .4 s. Use `AudioSettings.dspTime` and `PlayScheduled`, not Update.
- Stage 3 to Restart: at once, fade stage 3 over .5 s. If a Switch is waiting, cancel it.
- Restart to stage 4: at 6.8 s, when both boots land, no fade in. Restart's rise peaks at 6.8 s; let its tail ring.
- Death: fade the loop over .3 s and play Death at once.

## 3. Engine and beat (this one breaks if missed)
`SoundLate` sets his engine to `tune.timeSamples % engine length`. With stages, a loop can start in the middle of the engine's 8 s or 6 s, so that line would make the engine jump at a stage change.
Use one music clock instead: samples since the first half began, and again since the boots landed. Compare the engine with that clock. Bar lines keep the beat, so the clock never needs a reset at a stage change.

## 4. Dipping the music for his attacks
One gain on all the music. If dips overlap, use the deepest; do not add them.

| Trigger (cue as it is played now) | Dip (start) | Down in | Hold | Back in |
|---|---|---|---|---|
| ColossusWhine: warning, .3 s before each hammer burn | -6 dB | .06 s | until the burn's blow, at most .9 s | .40 s |
| ColossusImpact: blow lands | -6 dB | .015 s | .12 s | .45 s |
| ColossusSteam, ColossusVent: he is open | -3 dB | .10 s | .80 s | .60 s |
| ColossusDeath | -3 dB | .02 s | .50 s | 1.0 s |

No dip for footsteps, the engine, coughs or clanks. The music already leaves room for those. During Restart, do not dip.

## 5. Room in the mix
The second half is now dense, so the dips in section 4 matter more than before: do not leave them out. In a simulated second half, his blows were 2 to 5 dB quieter than the music between 500 and 4,000 Hz without the dip, and 1 to 3 dB louder with it.
Everything below about 38 Hz is cut, with small cuts around 95 and 720 Hz. Restart keeps drums out until its last 1.5 s.

## 6. Checks after wiring
- `ColossusTrial.Run -only sound,cost` will need new names and stages.
- Listen for: the engine jumping at a stage change, music pumping during stage 4 to 6 strings of blows (raise the "back in" times if so), and whether each warning is easy to hear.
