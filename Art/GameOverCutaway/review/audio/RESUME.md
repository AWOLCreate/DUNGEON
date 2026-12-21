# Game over cutaway sounds: paused 2026-12-21 18:21 UTC (person: "pause everything now")

Done (MOSS-SoundEffect-v2.0, quality settings): GoWalkOut 1-3, GoPanelSlam 1-3, GoHeadsmanCreak 1, GoShatter 1.
Remaining (22 takes): GoHeadsmanCreak 2-3, GoStageBed 1-3, GoBladeRelease 1-3, GoShatter 2-3, GoBandSlam 1-3,
GoDrone 1-3, GoUiSlam 1-3, GoTick 1-3.

Resume (skips takes whose raw file exists; GPU, one take at a time, OOM waits 60 s and retries; ~2.3 min a take):

    cd C:\Users\Titan\Documents\Dungeon\.GOWork
    C:\Users\Titan\MOSS-DUNGEON-Test\venv\Scripts\python.exe -u Art\Sound\moss_gameover.py --takes 3 > C:\Users\Titan\Documents\Dungeon-logs\GO-moss-batch.log 2>&1

Settings (in the script): 50 steps, the model's full 30 s internal generation (no max_inference_seconds), CFG 4,
sigma shift 5, at least 3 s asked for, seeds 7100+cue*10+take, VAE on the CPU (ROCm), cudnn off.
Raw takes: raw/. Fitted takes: here and Assets/Resources/Resonance/GameOver.

After it: pick the best take per cue with Art/Sound/moss_gameover_check.py (measures + sheet()), delete the other
takes from Resonance/GameOver except the slams (keep 3 as variants), run GameOverCheck.Run in .SPM-f
(its "MOSS sound cues are in the bank" check fails until every cue exists), commit, report clips for listening.
GameOver.cs sound hooks are already wired (IntroSound, CutSound, ScreenSound); not yet run in a trial.

## Paused 2026-12-21 ~19:27 UTC (the person is playing a game: GPU freed)

Done and on master (eafdfb81): batch A and batch B. In the bank: GoWalkOut_2, GoPanelSlam_1/_3, GoHeadsmanCreak_2,
GoStageBed_1, GoBladeRelease_2, GoShatter_2, GoBandSlam_1, GoDrone_1, GoUiSlam_2, GoTick_1 (GameOverCheck.Run 38/0, GO09).

Remaining: the two background rerenders with the new prompts (the person chose MOSS over Sonniss), takes 4-6, take 6 at CFG 5.5.
Made before the pause: GoWalkOut_4 (fitted, review only, not in the bank) and raw GoWalkOut_5. Skips takes whose raw exists, so
delete raw/GoWalkOut_5.wav first if it may be cut short, then:

    cd .GOWork; C:\Users\Titan\MOSS-DUNGEON-Test\venv\Scripts\python.exe -u Art\Sound\moss_gameover.py --beds-v2 --takes 3

Pick by energy above 1 kHz and visible crackles/steps, compare with GoWalkOut_2 / GoStageBed_1, swap only if better, trial, merge.
