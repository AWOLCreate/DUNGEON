# Injury audit (sections 26-32, dungeon-injury)

Owner: dungeon-injury. Code: `HitReaction`, `InjuryState`, `InjuryPosture`, `InjuryVignette`, `Heartbeat`, `BloodTrail`,
`BloodDecals`, `ScentLedger`, `BandageAction`, `WeightMovement`, `InjuryTuning` (asset `Resources/Injury/InjuryTuning.asset`).

## Trials

| Trial | What it shows | Last result |
|---|---|---|
| `InjuryCheck.Run` | bands and hysteresis, load x injury speed, drops, bleeding and evidence, hit reactions, heartbeat (BPM, pause, overlap, death), vignette | 95/0 audio disabled (IJ98); 96/0 with `-AudioMuted` (IJ89) |
| `InjuryCarriageCheck.Run` | section 27 carriage and strained recovery (R27.13, R27.16-R27.22) | 14/0 (IJ110) |
| `InjuryCarriageCheck.View` | first-person captures (grimoire, free hand, staff; healthy and hurt) and an 8-frame strip of a limping staff step | captures in `Dungeon-logs/injury/carriage` (IJ109) |
| `InjuryAudioCheck.Run` (`-AudioMuted`) | no ducking or muffling, per-band masking estimate, creature behind is placed behind, heartbeat volume 0 | 6/0 (IJ97) |
| `InjuryMixCheck.Run` (`-AudioMuted`) | every mixer fader at game start equals its stored level or the default | 2/0 (IJ105) |
| `EvidenceCheck.Run` | blood evidence, scent records, drop persistence | 28/0 (IJ100) |

## Needs the person's ear

The masking estimate (InjuryAudioCheck) finds every vital cue at least 10 dB clear of the heartbeat in some critical band,
but three cues put almost all their energy below 200 Hz, where the heartbeat lives. They should be listened to against the
130 BPM heartbeat in game:

1. **Trap** (trap hit, `Contact/Trap_N`): only 4 % of its energy clear of the heartbeat.
2. **Collapse** (`Mine/Collapse_N`, at 6 m): 2 % clear; its best band is +13 dB, the lowest of all cues.
3. **BruteStep** (`Brute/BruteStep_N`, at 8 m): 5 % clear.

Nobody else has listened to any injury audio. The heartbeat takes themselves were auditioned and approved by the person.

## Tuning notes

- Staff support (R27.22): while limping the staff is carried as a walking stick (`staffCarry` 0.75 of the support held
  steadily); only the rest comes and goes with each hurt step. The first version put the whole 45 degree swing and 18 cm
  dip into each step, which read as busy in the side strip; now a stride varies the swing by about 20 degrees and the hand
  by about 3 cm, and the first-person view of the staff is steady.
- First person: the view model copies the posed arms. The grimoire drawn in reads in view (lower and nearer the centre);
  the free hand guarding the torso and the staff foot stay below the view. The camera is never moved.

## Movement fader at -80 dB (test copies)

Not a game bug. `AudioCuePlayer` reads each bus level from PlayerPrefs `Mix.<Bus>`. The editor's PlayerPrefs store
(`HKCU\Software\Unity\UnityEditor\DefaultCompany\Dungeon`, shared by the main editor and every Unity copy, same company
and product) holds `Mix.Movement = 0`, written at some point through the F9 cue board (at the time the only writer of that key: the
settings menu has no Movement slider). InjuryMixCheck shows the fader is exactly that stored level (-80 dB) and every
other fader its stored level or default. The built player's store (`HKCU\Software\DefaultCompany\Dungeon`) holds no
`Mix.*` key, so a real game starts Movement at the default level 1 (0 dB). In the editor, though, the player's own
footsteps, jumps, landings and cloth are silent until the level is raised again.

Since sp/injury7 the settings Audio page (Escape, Audio) lists Movement (your gear), Footfalls, Attacks and Creature
voices beside the old rows, shows a zero as "0% (silent)", and has a "Reset audio levels" button (every bus back to
Master 80%, the rest 100%). Picture: `Dungeon-logs/injury/settings/AudioPage_silentMovement.png`. The trials put the
stored levels back afterwards, so the editor store still holds `Mix.Movement = 0` until the person presses the button.

## Unverified

- Network play (multiplayer on hold).
- The three cues above by ear.
