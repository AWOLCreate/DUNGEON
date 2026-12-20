# Frame-count waits in editor trials (QA audit, master 9ca073d, 2026-12-19)

Owner: dungeon-qa (section 51). Inspection of all 209 files in `Assets/Editor`; no Unity run was made for this audit
(test copies busy). Shared helper added: `Assets/Editor/TrialWait.cs` (compiled outside Unity against the 6000.4.1f1
UnityEngine assemblies: `Build succeeded, 0 Warning(s), 0 Error(s)`).

## Why this matters

Batch mode does not cap the frame rate, and the game's own frame limit comes from each copy's saved settings
(GameSettings.Apply), so a frame is a different length on every copy and machine. A wait counted in frames that guards
something the game measures in seconds (a 0.32 s flinch, a 0.3 s swing, a heartbeat, a bout, a death-screen delay) passes
on a slow copy and fails on a fast one. InjuryCheck found this (IJ30 71/3; fixed in 4197eb0, IJ33 74/0).

Three facts decide whether a given wait is at risk:

1. **Time.captureFramerate set** (Tick or mode setup): Unity then advances `Time.time` by exactly 1/rate per frame whatever
   the machine does, so a frame count is a fixed amount of game time. Frame waits there are deterministic and are NOT at
   risk. Every PhaseIIITest partial (PhaseIIITest.Tick sets 30 every frame), SkillsCheck (30 in Tick), CombatLabCheck (60),
   PhaseReview (60), RigCheck (60 after setup), CastCheck/CastCheckRuns/CastCheckBounds (per run), ExecutionCheck (30),
   GripCheck (30), PhaseIXField* (30), every PhaseX* step machine (30 after setup), AnimAudit/ArmsCheck/BreakableCheck/
   BossVariantCheck (30 after setup), SuperCheck (30 per mode).
2. **No captureFramerate**: a frame count is wall-clock luck. These trials are at risk wherever the count guards game time.
3. **Async loads take real time in either case**: a scene load or spawn timeout counted in frames ends early on a fast
   copy (more frames per real second) even under captureFramerate, because frames before the load completes run as fast
   as the machine allows.

Replacement rules (TrialWait):

| Waiting for | Use | Why |
|---|---|---|
| Game behaviour in seconds (wind-up, flinch, swing landing, bout end, timers, beats, death-screen delay) | `TrialWait.Until(cond, seconds)` / `TrialWait.Seconds(s)` | game time (`Time.time`); deterministic under captureFramerate, equals real time when uncapped |
| Scene load, world generation, spawn after a load | `TrialWait.RealUntil(cond, 90f)` | wall clock; never for game behaviour |
| Awake/Start, physics sync after a teleport, 1-5 frames | `TrialWait.Frames(n)` or keep the loop | genuine frame semantics |
| Sampling a motion | `TrialWait.Sample(seconds, sample, whileTrue)` | samples a span of time, not N frames |

Note for trials that already wait on `Time.realtimeSinceStartup` for game behaviour (InjuryCheck and about 30 legacy
checks: `Wait(float s)` helpers): correct only while uncapped and while no frame exceeds `Time.maximumDeltaTime`
(0.333 s; first frames, shader compiles). Prefer game time for game behaviour.

Counts: 279 single-line `for(...)yield return null` frame loops plus 18 step-machine frame counters and 46 unbounded
`while(!x)yield return null` waits (no frame count; the runner's timeout catches a hang). Of these, about 220 are in
captureFramerate trials (deterministic) or are 1-6 frame settles; the rest are listed below by owner.

## QA (owns SuperCheck*.cs)

SuperCheck runs each mode at captureFramerate 30, so its waits are deterministic, but they are converted anyway so a
change of rate (Cast mode sets several) cannot change their meaning. **Not applied yet**: sp-ecology holds a claim on
`Assets/Editor/SuperCheck.cs` ("CorpseRun only if needed", claims file 00:50 UTC), and the rule is one writer per file.
The conversion is ready as `Art/QA/Work/supercheck-trialwait.patch` (`git apply --check` clean on 9ca073d; the patched
file compiled outside Unity against .QAMirror's Assembly-CSharp(-Editor).dll: `Build succeeded`). Apply after ecology
releases the file, then run SuperCheck.Hands and SuperCheck.Traps.

| File:line | Waits for | Was | Becomes |
|---|---|---|---|
| SuperCheck.cs:69 | player and Kista world after the scene load (before captureFramerate is set) | 1800 frames | `TrialWait.RealUntil(..., 90f)` |
| SuperCheck.cs:210, :219, :324, :342 | `CanChangeGear` after sheathing/drawing (animation time) | 150 frames | `TrialWait.Until(()=>c.CanChangeGear, 5f)` (150 frames at 30 fps) |
| SuperCheck.cs:232 | left/right hand samples over one second | 30 frames | `TrialWait.Sample(1f, ...)` |
| SuperCheck.cs:315 | left wrist in view during a light strike | 40 frames while attacking | `TrialWait.Sample(4f/3f, ..., ()=>c.Attack!=null)` |
| SuperCheck.cs:557, :561 | settle after RegenerateDungeon / Grow | Frames(20) | kept (frame semantics, deterministic at 30 fps) |

## injury

| File:line | Waits for | Risk | Replacement |
|---|---|---|---|
| InjuryCheck.cs:61 | local player after the scene load (uncapped) | medium (load timeout in frames) | `TrialWait.RealUntil(()=>DungeonParty.Local<PlayerAttack>(), 90f)` |
| InjuryCheck.cs:56 `Wait` | flinch, beats, bandage time on `realtimeSinceStartup` | low | `TrialWait.Seconds` (game time) so a hitch frame over 0.333 s cannot shorten the game-time wait |
| InjuryCheck.cs:341-343 | BPM measured over a 3 s window | low (resolution) | 20 BPM resolution: 115 BPM read as 100, 130 as 120 (IJ33). Use 6 s or the mean inter-beat interval |
| InjuryCheck.cs:76, 105, 122, 149, 164, 168, 174, 206, 231 | Frames(2-3) after a state change | none | keep |

## executions

| File:line | Waits for | Risk | Replacement |
|---|---|---|---|
| ExecutionCheck.cs (9 loops) | captureFramerate 30 (line 58) | none | keep |
| GuardWarningCheck.cs:38 | 20 frames to settle after the world loads (uncapped) | low | `TrialWait.Seconds(.7f)` |

## rig

| File:line | Waits for | Risk | Replacement |
|---|---|---|---|
| CastPoseCheck.cs:89 | the furthest hand reach during the release pose, sampled for 12 frames (uncapped) | **high**: at 600 fps 12 frames is 20 ms of a timed release, so the reach can read short | `TrialWait.Sample(.4f, ()=>reach=Mathf.Max(...), ()=>g.Showing.EndsWith("Release") && g.Weight>.99f)` |
| CastPoseCheck.cs:40 | 30 frames to settle after the player appears | low | `TrialWait.Seconds(1f)` |
| TorchCheck.cs:46 | 20 frames to settle after the world loads | low | `TrialWait.Seconds(.7f)` |
| RigCheck.cs (Frames 5-40) | captureFramerate 60 except the first Frames(40) at line 66, before it is set | low | line 66: `TrialWait.Seconds(.7f)` |

## casting, equipment

No action: CastCheck, CastCheckRuns, CastCheckBounds, SkillsCheck and GripCheck run under captureFramerate. SkillsCheck.cs:259
(600 frames for the skill station to spawn) is a game spawn, deterministic at 30 fps.

## lead (legacy suites without a section owner; pass to whoever re-runs them)

High: the count guards game behaviour in an uncapped trial.

| File:line | Waits for | Replacement |
|---|---|---|
| DeathCheck.cs:51 | the death screen after a fatal blow (300 frames) | `TrialWait.Until(()=>DeathScreen.Showing, 4f)` |
| DeathCheck.cs:58 | the death screen "within 3 s" (600 frames: at 600 fps the loop gives up after 1 s and the check fails though 3 s is allowed) | `TrialWait.Until(()=>DeathScreen.Showing, 4f)` |
| CampHubCheck.cs:115 | a real strike landing on the dummy (60 frames) | `TrialWait.Until(()=>dummy.Hits>0, 2f)` |
| CampHubCheck.cs:120 | strike recovery before the next shot (40 frames) | `TrialWait.Seconds(1.3f)` |
| CampHubCheck.cs:163 | the beaten partner's death to register (20 frames) | `TrialWait.Seconds(.7f)` |
| CampHubCheck.cs:165 | the bout ending after the partner dies (150 frames) | `TrialWait.Until(()=>!hub.BoutActive, 5f)` |
| CampHubCheck.cs:232 | the weapon draw (40 frames) | `TrialWait.Until(()=>fight.Weapon && fight.CanInteract, 2f)` |
| CampHubCheck.cs:239 | a preset weapon's swing landing (70 frames) | `TrialWait.Until(()=>hub.Dummy.Hits>hits, 2.5f)` |
| CampHubCheck.cs:241 | swing recovery (50 frames) | `TrialWait.Seconds(1.7f)` |
| PresetCheck.cs:76 | the weapon draw (40 frames) | `TrialWait.Until(()=>fight.Weapon && fight.CanInteract, 2f)` |
| PresetCheck.cs:137, :140 | the bout ending after the fight (200 frames) | `TrialWait.Until(()=>!hub.BoutActive, 7f)` |
| DayClockCheck.cs:126 | "the clock holds at midnight" proved over 30 frames (at 600 fps 0.05 s of clock time) | `TrialWait.Seconds(1f)` |
| ModifierCheck.cs:129 | Arcane motes appearing (10 frames) | `TrialWait.Until(()=>ModifierSigns.Motes>0, 2f)` |
| RetestCheck.cs:108 | overnight growth after StayOvernightAtCaravan (10 frames) | `TrialWait.Until(()=>KistaWorld.Live && run.currentDay==day+1, 5f)` |

Medium: scene-load or spawn timeouts counted in frames (end early on a fast copy). Replace each with
`TrialWait.RealUntil(<same condition>, 90f)`.

| File:lines | Waits for |
|---|---|
| BeginnerCampaignCheck.cs:66, 88, 100, 135 | scene, local inventory, Kista world |
| CampaignCheck.cs:62, 94, 128, 139, 144 | local inventory, DungeonScene, Kista world, CampScene, GuildScene |
| CampWorksCheck.cs:53 | camp hub and player |
| DeathCheck.cs:45, 65 | local health; CampScene after confirming |
| DestinationShot.cs:43, DevPagesCheck.cs:62, DifficultyCheck.cs:91, GuildShot.cs:41, ServiceShot.cs:41 | world and player |
| LedgerCheck.cs:51, MenuKeysCheck.cs:38, MoodCheck.cs:65, ProfessionCheck.cs:49, SaveCheck.cs:57, SettingsCheck.cs:44, ThiefCheck.cs:45 | local player components |
| ObjectiveCheck.cs:80, 83, 100 | player, DungeonScene, the day's objective site |
| GenerationQA.cs:103 (1500 frames) | world and player |
| Step machines before captureFramerate is set: AnimAudit.cs:39, ArmsCheck.cs:52, BossVariantCheck.cs:94, BreakableCheck.cs:39 (900-frame minimum and 2400 cap), BreakableCheck.cs:86, PhaseXBurrower.cs:43, PhaseXCarts.cs:37, PhaseXColossus.cs:41, PhaseXColossusOne.cs:43, PhaseXColossusTwo.cs:44, PhaseXCrystalback.cs:41, PhaseXDeepcrawler.cs:44, PhaseXEcosystem.cs:52, PhaseXMachinery.cs:36, PhaseXMining.cs:34, PhaseXSentinel.cs:43, PhaseXVertical.cs:48 | "no world or player" after 600-1200 frames; use a real-time cap (`Time.realtimeSinceStartup`) in the step |

Low: 20-30 frame settles after a load in uncapped trials (anything that eases in over time, such as WorldMood blends,
torch flicker, NavMesh placement, may not have settled at high frame rates). Replace with `TrialWait.Seconds(.7f)`:
BossAudit.cs:46, CampHubCheck.cs:38, CastPoseCheck.cs:40 (rig), DayClockCheck.cs:52, ModifierCheck.cs:107,
PresetCheck.cs:39, :171, ProwlCheck.cs:38, RetestCheck.cs:52, SaveCheck.cs:58, ShapeCheck.cs:149, VfxReview.cs:53.

No action (frame semantics on purpose): AllocHunt.cs:33/53 (allocation per frame), PhaseReview.cs:159-181 (slide frames
under captureFramerate 60), VfxReview.cs:86/102 and ZoneReview.cs:92/142 (3-4 frames before a capture), and every 1-6
frame settle.

## Unverified

No trial was run for this audit. The SuperCheck patch and TrialWait compile outside Unity; neither has run in Unity.
"High" means the wait can end before the behaviour it guards on a fast copy; it does not mean a failure has been seen.

## Applied (dungeon-qa, 2026-12-19, branch sp/qa; Unity runs in .PhaseXTest, muted batch mode)

Correction to the audit above: CampHubCheck and PresetCheck are partials of SkillsCheck, whose Tick sets
captureFramerate 30, so their waits were already deterministic. They are converted anyway, each length the old frame
count / 30, so the waits are unchanged at 30 fps and survive a change of rate.

TrialWait compiles in Unity: QC01 recompiled Assembly-CSharp-Editor.dll with the TrialWait type; the hand-written .meta
kept GUID 33d71507e38348c382dba2505781ce02 (file not rewritten, no rename). New helper `TrialWait.Overdue(key, seconds)`
for step machines (real-time give-up, keyed on the first call).

| Suite (log before / after) | Before | After | What changed |
|---|---|---|---|
| DeathCheck (QC01/QC40) | 13/0 | 13/0 | death screen `Until(...,4f,scaled:false)` x2; loads `RealUntil` x2 |
| SkillsCheck.CampStations (QC02/QC41) | 45/0 | 45/0 | dummy strike, recovery, partner death, bout end, settle |
| SkillsCheck.StartingGear (QC03/QC42) | 29/0 | 29/0 | draw, swing landing, recovery |
| SkillsCheck.Presets (QC04/QC43) | 50/0 | 50/0 | draw, bout end x2, settles x2 |
| DayClockCheck (QC05/QC44) | 30/1 | 30/1 | midnight hold over 1 s; settle. The failing check differs (dawn hp line before, prowler cap after): the world is unseeded (16 vs 15 rooms), see reruns QC111/QC112 |
| ModifierCheck.World none (QC06/QC45), arcane (QC09/QC46) | 3/0, 5/0 | 3/0, 5/0 | motes `Until`; settle |
| RetestCheck (QC08/QC47) | 15/1 | 15/0 | settle. Overnight wait kept as `Frames(10)`: Grow() and the day change are synchronous. Before-run failure was "two sounds keep their own tails (Garden 1.05 s, Cave 1.05 s)", seed-dependent |
| BeginnerCampaignCheck (QC10/QC48) | 28/1 | 28/0 | 4 load timeouts. Before failure "caravan's load arrives at the guild (881 of 993)", unseeded run |
| CampaignCheck hollowdeep (QC11/QC49) | 23/0 | 23/0 | 5 load timeouts |
| CampWorksCheck (QC12/QC50) | 23/0 | 23/0 | load timeout |
| DevPagesCheck hollowdeep (QC13/QC51) | 18/0 | 18/0 | load timeout |
| DifficultyCheck (QC14/QC52) | 16/0 | 16/0 | load timeout |
| LedgerCheck (QC15/QC53) | 8/0 | 8/0 | load timeout |
| MenuKeysCheck (QC16/QC54) | 13/0 | 13/0 | load timeout |
| MoodCheck kista (QC17/QC55) | 16/0 | 16/0 | load timeout |
| ProfessionCheck (QC18/QC56) | 43/0 | 43/0 | load timeout |
| SaveCheck (QC19/QC57) | 22/0 | 22/0 | load timeout, settle |
| SettingsCheck (QC20/QC58) | 26/1 | 26/1 | load timeout. Standing failure "the creature volume reaches the mixer (0.0 dB)": audio is disabled in test copies |
| ThiefCheck (QC21/QC59) | 47/0 | 47/0 | load timeout (spawn wait at :103 left) |
| ObjectiveCheck (QC22/QC60) | 20/0 | 20/0 | 3 load timeouts |
| GenerationQA (QC23/QC61) | 18/0 | 18/0 | `Overdue` give-up |
| BossVariantCheck (QC24/QC62) | 30/0 | 30/0 | `Overdue` give-up |
| BreakableCheck (QC25/QC63) | 18/0 | 18/0 | `Overdue` give-ups; 900-frame minimum kept, cap starts after it |
| AnimAudit (QC26/QC64), ArmsCheck (QC27/QC65) | 8/0, 21/0 | 8/0, 21/0 | `Overdue` give-up |
| PhaseX Burrower/Carts/Colossus/Crystalback/Deepcrawler/Machinery/Mining/Sentinel (QC28-35/QC66-73) | 25,23,29,23,26,23,23,26 /0 | same /0 | `Overdue` give-up |
| PhaseXVertical (QC36/QC74) | 17/4 | 17/4 | `Overdue` give-up. Same 4 standing lift failures before and after ("call from the floor timed out", ...) |
| BossAudit (QC37/QC75) | 22/1 | 22/1 | settle. Standing failure: boss sound cues (audio disabled) |
| ProwlCheck (QC38/QC76), ShapeCheck (QC39/QC77) | 4/0, 13/0 | 4/0, 13/0 | settle |
| SuperCheck.Hands (QC78/QC80), .Traps (QC79/QC81) | 78/4, 2/2 | 90/0, 2/2 | patch applied (sp-ecology released it); Hands also gives its scratch character the STR/DEX every one-handed weapon needs (the 4 Armory blades now covered). Traps 2/2 is the known missing-trap finding |

Converted, not run (shot tools that write captures): DestinationShot, GuildShot, ServiceShot, VfxReview (compile
only; they compiled in every run above). PhaseXColossusOne/Two compiled, not run. Not touched: PhaseXEcosystem
(ecology), CastPoseCheck/TorchCheck/RigCheck (rig), InjuryCheck (injury), ExecutionCheck (executions).
