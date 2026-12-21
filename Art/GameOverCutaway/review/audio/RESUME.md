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
