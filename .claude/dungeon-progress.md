# DUNGEON super-prompt pass: lead checklist

Spec: `C:\Users\Titan\Downloads\DUNGEON_Claude_Super_Prompt.md` (51 sections, 7 phases). Lead: main session (Opus 5.5).
Project root verified: `C:\Users\Titan\Documents\Dungeon` (Unity 6000.4.1f1, URP 17.4, Input System 1.19, AI Navigation 2.0.11,
Test Framework 1.6, custom TCP/JSON netcode; multiplayer on hold by the person since 2026-12-15). Master at start: 0a787f8.

## Resume checkpoint
- 2026-12-19: agents defined in `.claude/agents/`; runner `Art/Super/sp.ps1`; worktrees `.SP-<role>` on branches `sp/<role>`.
- Delegation limitation (verified 2026-12-19): the ten definitions were written during this session; Claude Code only discovers
  project agent types at session start, so `subagent_type: dungeon-qa` returned "not found". Each role is therefore launched as a
  general-purpose agent whose brief is its role file, with the model pinned on the call (opus = claude-opus-5-5, fable =
  claude-fable-5-2). The definitions stay in place and will be invocable by type in the next session.
- Batch 1 launched 2026-12-19 ~23:20 UTC: qa (.SP-qa/.QAMirror), rig (.SP-rig/.ArtTest), equipment (.SP-equipment/.MotionTest),
  casting (.SP-casting/.PhaseXTest). Lead contract `Assets/Scripts/CastingContext.cs` on master 8d8e0ff.
- Next action: review batch 1 reports, merge, then batch 2 (executions, lighting, injury).

## How work is run
- Each worker: own git worktree `C:\Users\Titan\Documents\Dungeon\.SP-<role>` (branch `sp/<role>`) and its own Unity copy
  (mirror with an imported Library). Lead merges branches into master after review and a compile/test run.
- Unity copies: `.QAMirror` (qa), `.ArtTest`, `.MotionTest`, `.PhaseXTest` (rotated between batch workers). Never Unity on the main project.
- Claims: `C:\Users\Titan\Documents\Dungeon-claims.md` (prefix `sp-<role>`).
- Logs: `C:\Users\Titan\Documents\Dungeon-logs` (outside the repo).

## Ten roles

| Agent | Requested model | Observed | Sections | Branch / Unity copy | Status | Evidence | Next |
|---|---|---|---|---|---|---|---|
| lead (main) | claude-opus-5-5 | claude-opus-5-5 | 1, integration | master | active | | |
| dungeon-rig | claude-fable-5-2 | fable (pinned on call) | 2-6 | sp/rig .ArtTest | batch 1 done, merged dc70052 | RigCheck 176/0 (was 158/66), HandWall 41714/0, ArmsCheck 21/0, CastPose 12/0, Grips 27/0, Torch 9/0 | corrective: use offEmpty, free main hand, 2H staff visibility, weapon-grip thumb middle joint, sprint hunch, school gestures |
| dungeon-equipment | claude-opus-5-5 | opus (pinned on call) | 7-14 | sp/equipment .MotionTest | batch 1 done, merged 9bd59c8 | GripCheck 42/0, Grips 27/0, Scaling 14/0, Armory 30/0, Catalog 19/0, StartingGear 29/0, ArmsCheck 21/0 | casting must apply SpellPower/Delivery; 2H staff not visible in capture; migration not run |
| dungeon-casting | claude-fable-5-2 | | 15-18 | sp/casting .PhaseXTest | running (general-purpose, model pinned) | | |
| dungeon-executions | claude-opus-5-5 | registered type | 19-23 | sp/executions .SPM-b | running (invoked by type) | | |
| dungeon-lighting | claude-opus-5-5 | | 24-25 | sp/lighting .SPM-a | running | | |
| dungeon-injury | claude-opus-5-5 | registered type | 26-32 | sp/injury .ArtTest | running (invoked by type) | | |
| dungeon-ecology | claude-fable-5-2 | | 33-37, 49-50 | | defined | | |
| dungeon-traps | claude-opus-5-5 | | 38-43 | | defined | | |
| dungeon-ambushes | claude-opus-5-5 | | 44-48 | | defined | | |
| dungeon-qa | claude-opus-5-5 | opus (pinned on call) | 51 | sp/qa .QAMirror | batch 1 done, merged cc491a6 | baseline 17 trials 576 checks 1 fail (Dark brazier E-hold); repros: cast loss 60/120 fps + no buffer, darkness step at 149.5 m seed 11, 0 tripwires/pits over 20 states, untouched monster kill carvable | verify batches |

## Sections
Status: Not started / In progress / Implemented / Verified in Unity / Verified by other tests / Unverified / Deferred / Blocked.

| # | Title | Owner | Status | Evidence / notes |
|---|---|---|---|---|
| 1 | Preserve expedition and progression rules | lead | In progress | standing rule for every merge |
| 2 | Skeleton and joint limits | rig | Audited (RIG_AUDIT.md; thumb hinge limit) | HandWall 41714/0 |
| 3 | Empty off-hand and thumb | rig | Implemented | RigCheck 176/0 |
| 4 | Directional lean and weight transfer | rig | Implemented | RigCheck 176/0 |
| 5 | Camera independence | rig | Verified (camera 0.0000 deg pitch/roll through cast, sprint turn, heavy hit, execution) | RigCheck 176/0 |
| 6 | Full-body combat energy | rig | Implemented (11 school profiles, toggle/hold/charge, deflection, commitment; charge cast and VFX-off captures pending) | RigCheck |
| 7 | Hand requirements per item | equipment | Implemented | GripCheck 42/0 (merge 9bd59c8) |
| 8 | Grip switching in either hand | equipment | Implemented | GripCheck 42/0 (merge 9bd59c8) |
| 9 | Independent grip profiles | equipment | Implemented | GripCheck 42/0 (merge 9bd59c8) |
| 10 | Grip-specific movesets | equipment | Implemented (12 two-handed clips, 11 grip move lists; braced shield pending) | GripCheck 42/0 (merge 9bd59c8) |
| 11 | Magic Conduit term | equipment | Implemented | GripCheck 42/0 (merge 9bd59c8) |
| 12 | Compatible equipment requirements | equipment | Implemented | GripCheck 42/0 (merge 9bd59c8) |
| 13 | Magic scaling by item and grip | equipment | Implemented (casting must apply) | GripCheck 42/0 (merge 9bd59c8) |
| 14 | Manifestations and authoring tools | equipment | Implemented (data + Inspector) | GripCheck 42/0 (merge 9bd59c8) |
| 15 | Diagnose failed casts | casting | Implemented (merged c87ed7b) | CastCheck 16/0, 11/0, 50/0, 33/0; Library 80/0 |
| 16 | Standardize activation | casting | Implemented (merged c87ed7b) | CastCheck 16/0, 11/0, 50/0, 33/0; Library 80/0 |
| 17 | Reliable commitment | casting | Implemented (merged c87ed7b) | CastCheck 16/0, 11/0, 50/0, 33/0; Library 80/0 |
| 18 | Interruption and feedback | casting | Implemented (merged c87ed7b) | CastCheck 16/0, 11/0, 50/0, 33/0; Library 80/0 |
| 19 | Actionable posture breaks | executions | Implemented (merged 1a84847; EXEC 45/0) | |
| 20 | Execution choreography and immunity | executions | Implemented (merged 1a84847; EXEC 45/0) | |
| 21 | Weapon-specific executions | executions | Implemented (merged 1a84847; EXEC 45/0) | |
| 22 | Visual telegraphs instead of text | executions | Implemented (merged 1a84847; EXEC 45/0) | |
| 23 | Skull asset and UI | executions | Implemented (merged 1a84847; EXEC 45/0) | |
| 24 | Gradual darkness in Kista | lighting | In progress (worker running) | |
| 25 | Volumetric lighting | lighting | In progress (worker running) | |
| 26 | Hit reactions | injury | Implemented (merged da7f9b8; InjuryCheck 71/0) | |
| 27 | Progressive injury | injury | Implemented (merged da7f9b8; InjuryCheck 71/0) | |
| 28 | Heartbeat | injury | Implemented (merged da7f9b8; InjuryCheck 71/0) | |
| 29 | Low-health vignette | injury | Implemented (merged da7f9b8; InjuryCheck 71/0) | |
| 30 | Load, injury and dropping | injury | Implemented (merged da7f9b8; InjuryCheck 71/0) | |
| 31 | Bleeding separate from low health | injury | Implemented (merged da7f9b8; InjuryCheck 71/0) | |
| 32 | Physical evidence | injury | Implemented (merged da7f9b8; InjuryCheck 71/0) | |
| 33 | Predators follow evidence | ecology | Implemented (merged; ECO 50/0 + 30/0) | |
| 34 | Species senses and memory | ecology | Implemented (merged; ECO 50/0 + 30/0) | |
| 35 | Travel between rooms | ecology | Implemented (merged; ECO 50/0 + 30/0) | |
| 36 | Factions and conflict | ecology | Implemented (merged; ECO 50/0 + 30/0) | |
| 37 | Corpse rule | ecology | Implemented (merged; ECO 50/0 + 30/0) | |
| 38 | Recover prototype traps | traps | Implemented (merged 48c9a41; TRAP 49/0) | |
| 39 | Physical trap mechanisms | traps | Implemented (merged 48c9a41; TRAP 49/0) | |
| 40 | Tripwires and concealed floors | traps | Implemented (merged 48c9a41; TRAP 49/0) | |
| 41 | Recognition and disarming | traps | Implemented (merged 48c9a41; TRAP 49/0) | |
| 42 | Traps work on monsters | traps | Implemented (merged 48c9a41; TRAP 49/0) | |
| 43 | Placement anchors | traps | Implemented (merged 48c9a41; TRAP 49/0) | |
| 44 | Scavenger roles | ambushes | In progress (worker running) | |
| 45 | Golden Bait archway | ambushes | In progress (worker running) | |
| 46 | Other tactics | ambushes | In progress (worker running) | |
| 47 | Danger once per night | ambushes | In progress (worker running) | |
| 48 | Preparation budgets | ambushes | In progress (worker running) | |
| 49 | Population and distant simulation | ecology | Implemented (merged; ECO 50/0 + 30/0) | |
| 50 | Replenishment experiment | ecology | Implemented (merged; ECO 50/0 + 30/0) | off by default |
| 51 | Integrated verification | qa | Not started | |

## Batches
1. qa baseline + rig + equipment + casting (read-only discovery first, then implementation).
2. executions + lighting + injury.
3. ecology + traps + ambushes.
4. Integration, two-day expedition, performance, corrective passes, final report.

## Completion rule (person, 2026-12-19: "complete everything IN THE MD")
- A section is closed only when every row for it in Art/QA/REQUIREMENTS_LEDGER.md is Done-verified or an accepted, documented deviation. Partial rows go to corrective passes before the final report.

## Lead decisions on ledger rows (2026-12-19)
- Follow the spec: battleaxes, warhammers, spears become Versatile with one-handed movesets; shields get a braced two-handed mode if feasible; a single one-handed dagger is added beside the pairs; longsword and katana get their own move lists (no reuse).
- Accepted: grip key C/Shift+C, Pilgrim Scepter 90/100, batch-1 general-purpose launch. Fix item text promising the removed +20%.
- Thumb: weapon-grip middle joint is part of the defect (fix); fist base change only if required.
- Earth gesture -> Gravity school; Wind N/A unless a wind spell exists.
- Hound crumb trail replaced by evidence (ecology).
- Starting values tunable in the Inspector for every owner (Decision rule 2).
- Ledger baseline 134191f: 258/969 rows closed; refreshed by QA after each merge.

## Merge log
- cc491a6 sp/qa: SuperCheck repro trials + Art/QA/SUPER_PASS_QA.md (editor only).

- 9bd59c8 sp/equipment: grip profiles, HandGrip (C / Shift+C; G is drop), EquipmentStats, MagicConduits, item Inspector, validator.

- dc70052 sp/rig: off hand, thumb tip hinge (DungeonHands rebuilt), lean, cast drive, RigCheck.
- 7253191 lead: CastingContext mainEmpty/offEmpty.
- lead: PhaseVIIReview writes into the running project's Logs (it wrote into the main checkout's Art/PhaseVII/Review from every test copy; a locked file there failed CombatLab LEAD13).

- c87ed7b sp/casting: one cast authority, 150 ms buffer, Press/Hold/Toggle/Charge, cost once at commitment, refunds, CastTrace; fixtures given conduit kits.
- lead: SuperCheck.Cast reads the debit across the cast (section 17 bills at commitment).

- da7f9b8 sp/injury: bands, load x injury speed (2.890/3.400 verified), hit reactions, synthesized heartbeat (unheard), crimson OnGUI edge, blood decals + ScentLedger, timed bandage, drop placement.
- Running corrective passes (person, 2026-12-19): equipment (2H movesets, missing conduit items, 2H staff visibility) on sp/equipment; casting (HUD visuals, audio short of hearing, all delivery styles) on sp/casting; rig (sp/rig2, .SPM-c: section 6 remainder, thumb, free main hand, injury limp/carriage/reactions).

- 134191f sp/qa: Art/QA/REQUIREMENTS_LEDGER.md (973 rows).

- 1a84847 sp/executions: ExecutionLedger (one reservation, scoped immunity, all exits), 15 family variants (DungeonFinish poses), crimson UnblockableGlow, procedural skull (image generation unavailable), all combat text removed, ExecutionRules asset. Open: R20.4 no IK, R22.16 pipeline cost unmeasured, glow/skull not seen in dungeon light.

- 9ca073d sp/injury2: InjuryCheck real-time waits, InjuryTuning ScriptableObject asset, execution hook preserved. Injury pass 3 running (R32.8, R30.17, R31.4).

- 491fd8d sp/equipment corrective: DungeonGrips clips, grip move lists, spears/axes/hammers versatile, Iron Dirk, 9 conduit items, GripTuning asset, stow points, gamepad grip, migration run. GRIP 66/0.
- 691ccf0 sp/rig2: offEmpty/mainEmpty, weapon-grip thumb hinge fixed (fist base restored), sprint 16.6 deg, school cast profiles, limp, directional blow poses, RigTuning asset. RIG 202/0.

- 48c9a41 sp/traps: tripwires (deadfall/alarm) and spike pits in Kista generation (36 pits, 51 wires over seeds 1-12), states, clues, monsters caught, anchors + gizmos, TrapLedger persistence (in-scene), TrapTuning asset. Open: R41.9-15 extended variants, R41.5 jamming, R39.6 prefab variants, R39.8 timed reset, R42.7 boss test, R43.7 bait/loot fields, SaveVault hook.

- bf0e724 sp/injury3: blood per surface (stairs/water/moving/unload), separate injured vs bleeding cues (EVIDENCE 28/0), dropped-loot persistence tested.
- 4d161a0 sp/qa: ledger refresh 404/969 closed (42%), FRAME_WAITS.md, TrialWait helper. MOSS is installed locally (C:\Users\Titan\MOSS-DUNGEON-Test): heartbeat to be generated with it.
- a580e35 sp/casting corrective: HUD slot visuals reviewed (40 captures), audio verified short of hearing (device run silenced), all delivery styles incl. 9 new conduits, Sustained branch, CastTuning asset, Announce/Press K removed, Start renamed BeginAttempt. Open: R17.17, R18.9, R18.16 monitor-2 build review.

- 8c2cbbf sp/equipment3: braced shields (medium/tower) + shield charge, Iron Tower Shield, Oakheart Staff, Archmage's Staff, Emberbrand, Changed raised on every hand change, BraceCheck 21/0 (R8.16, R8.19). Pass 4 running: brace captures, loot placement.
- QA converting legacy frame-count waits (sp/qa, .PhaseXTest).

- 8e4ba23 sp/rig3: MeleeContact carry-bone lookup bug (off-hand items now posed in every load order), thumb middle joint hinged in Support, limp step length, VFX-off school captures, FP two-handed second hand. RIG 219/0, WALL 67778/0. Pass 4 running.
- sp/executions2: Curved family + katana FinishDraw, Nonhumanoid shape, R20.4/20.5 decision documented, hit-stop/tight space/skull/accent result lines, glow and skull in real Kista light (viewed). EXEC 56/0. R22.16 needs a build/profiler measurement: do it in the section 51 performance pass (monitor 2 build).

- sp/ecology: kill attribution (Health.Dealer, KillCredit, HarvestRight at Carvable grant), Hound follows ScentLedger only (crumb trail removed), EcologyTuning senses per tribe, RoomGraph roaming, Fearful/Opportunistic factions with bounds, population tiers, replenishment off by default (8 params), single night authority. Decision: player-placed tools (ThiefTools) count as player damage.

- 92b8137 sp/equipment4: tower shield model, braced first-person view, charge stops on contact, 12 arcana items in depth-gated chest loot. Equipment section complete.
- sp/injury4: MOSS heartbeat (take 2805, Apache-2.0, recorded/synth switch; unheard), BPM exact, recovery step + weapon twist, directional hit edge, result lines for downgraded rows.
- lead: removed the duplicate CastingContext.RaiseChanged in Inventory.DropAny (NoteHands already raises once): INJURY 91/0, BRACE 22/0, EVIDENCE 28/0, GRIP 66/0, SK Casting 24/0.

- cb5f264 sp/traps2: 12 trap variants on TrapVariantData, pit styles, prefabs, placement in generation (11 of 13 kinds in 10 seeds), INT/Faith assists, boss and persistence tests. TRAPV 106/0, TRAP 49/0. Pass 3: crusher/net placement, monsters avoid known traps, clutter rebuild, Bait headroom.
- 1d58141 sp/rig4: thumb middle hinge, free-hand opener, power_strike charge, FP two-handed, foot hold. RIG 222/0, WALL 70530/0. Pass 5: re-author Haymaker/Cut/GreatswordSweep.
- f5f807b sp/ambushes: Scavenger groups and roles, Golden Bait, overnight wires and alarm bell, single night authority with saved night ids, budget and caps. AMBUSH 56/0. Pass 2 running.
- lead: CampaignCheck hollowdeep on master f5f807b- in clean .MotionTest: 23/0 then 23/1 (modifier flake only). The 4-fail result in .QAMirror/.SPM-b is copy state, not a regression.

- e76686e sp/traps3: all 13 kinds in generation (30 seeds), NavMesh trap areas + TrapPaths, home-ground knowledge, identical clutter on rebuild, Bait headroom. TRAPV 113/0.
- rig5-8 (e602c84, 2c08d98, 26ec3dd, d41478f): foot contact at the ball, gait lock (14 cycles 0-3 cm/s), moving strikes, ConjuredLight shove fix, cast gestures upper body only, ColliderStrip at 46 sites + RigCheck.Props. RIG 229/0. R51B.16 closed except slope walking.
- d5b1c13 sp/qa (frame waits, Hands 90/0, GuardWarning) + sp/qa2: MineLift blocked-return fix, MonsterBrain.Free step-out-of-overlap fix, DayClockCheck seeded, sp.ps1 -AudioMuted + QuietPlay. Regression 31 trials 923/5 (Dark x2 = lighting). Ledger 470/969.
- lead verify after qa2: COMBAT 149/0, VARIANT 30/0, EXEC 56/0, RIG 229/0, ECO Lab 50/0, Kin 11/0.

## Known test conflicts
- CampaignCheck "known expedition modifiers" flakes when ExpeditionModifiers.Offered rolls none (fresh Guid).
- GuardWarningCheck intermittent (Hound sometimes never engages; 2 of 7 runs); a GUARD note line now logs its state.
- CampaignCheck hollowdeep 22/3 in .QAMirror on base c87ed7b too (no Hollowdeep work offered): test-copy save/contract state suspected; QB15 passed 23/0 earlier. Lead to re-run in a clean copy.
- InjuryCheck 71/3 was a frame-count wait in the trial (fixed 9ca073d: INJURY 74/0). QA auditing other frame-count waits.
- SettingsCheck.Run 26/1 "creature volume reaches the mixer" identical on master before injury: audio disabled in test copies.
- Spec deviations by equipment: grip key C/Shift+C because G already drops; spears, battleaxes, warhammers stay two-handed only (no one-handed moveset exists); no wand/grimoire/orb/gauntlet items exist (data supports them).
- PhaseIIITest.Kin check 4 and PhaseXEcosystem.Run (~line 149) assert a monster-only kill is carvable: must change with section 37.
- PhaseIIITest.Dark brazier E-hold fails since 2026-12-15 (given to lighting).


## Standing order 2026-12-19 (person)
Every ledger row must be implemented and verified. No accepted deviations, no 'not applicable' for missing content (build skeleton/flying tribes, greatshields, ranged lookout, lower level, remaining tactic patterns, creature save, etc). Heartbeat takes auditioned and approved by the person (recorded set stays default; synth fallback kept). Only multiplayer remains on hold.

## UI overhaul (2026-12-20)
Owner brief: Documentation/UI/BRIEF.md (verbatim) with image notes in Documentation/UI/REFERENCES.md. Specialist definition: .claude/agents/dungeon-ui-art-director.md (the session registry could not load it live, so the specialist runs as a general-purpose worker given the same definition; report separately). Worktree .SP-ui, branch sp/ui, Unity copy .SPM-c. Status lives in Documentation/UI/UI_STATUS.md / HANDOFF.md (written by the specialist on sp/ui). Order: audit, shared primitives plus compact inventory proof, title, camp/armory/mirror, remaining surfaces, HUD, the two travel moments. The earlier ledger work (sections 1-51) continues in parallel; multiplayer stays on hold.

## FINAL STAGE: dungeon-release-polisher  —  WAITING FOR TEAM (recorded 2026-12-20)
Brief saved at Documentation/Polish/RELEASE_POLISH_BRIEF.md (Part I lead gate, Part II polisher). NOT launched. No agent definition exists for it yet (create only after the gate passes; fresh lead authorization per run). Nobody may start it proactively; the earlier docs-only Polish director is a separate historical role.
Run ID: DUNGEON-2026-12-20-A. Directed scope: super prompt sections 1-51 (all ledger rows Done-verified, multiplayer on hold excluded by the owner), the UI overhaul (Documentation/UI), then release polish. Checkout: C:\Users\Titan\Documents\Dungeon, master.

Roster (field order: worker | assignment | result | integrated | open work | acceptance). Updated whenever a worker reports.
- rig (a96f1655, then none) | sections 2-6 | pass 9 merged 508c552; RigCheck 274/0 | yes | Open rows R? partial (staff-hand FP view, dagger Cut end) in ledger | pending final audit
- equipment (ab7868e8) | 7-14 | passes 1-6 merged | yes | Healing Light free-hand rule (equipment rule) | pending
- casting (a2411de1) | 15-18 | pass 3 + addendum merged | yes | controls page Q shared by Feint and Draw/sheathe; heard audio unverified | pending
- executions (aa5d0702) | 19-23 | pass 3 merged 38fb69b | yes | real-build glow measurement | pending
- injury (a5358565) | 26-32 | pass 7 merged | yes | optional | accepted for its passes
- lighting: first agent af9c9252 STOPPED by lead 2026-12-20 (replaced); lighting3 on Fable ad460f55 | 24-25 | sp/lighting2 merged b6d83a3; lighting3 RUNNING | no | LightCheck.Run full, entrance cost, draw counters | not accepted
- traps (a17b9ea6) STOPPED, replaced by stairs3 on Fable a2d1c700 | 38-43 + stairs | stairs2 merged 91bbf61; stairs3 RUNNING | no | every Gallery leads down | not accepted
- ecology (a85d7640) | 33-37, 49-50 | passes 1-5 merged 87b13f5; ecology6 RUNNING | no | Brute radius, fixture restore trial, ledger rows | not accepted
- ambushes (a5275017) | 44-48 | pass 3 merged e106fc3; ambushes4 RUNNING | no | resume of ambush state, verified rows, funnel crates | not accepted
- QA (a7e11af8) | 51 | pass 4 merged; qa5 RUNNING | no | row transfer, expedition rerun, perf attribution, RT.7 decision (owner) | not accepted
- UI art director (a6db10fd, Fable) | UI overhaul brief | RUNNING, first assignment (audit + shared primitives + inventory proof) | no | everything after the inventory proof | not accepted
Gate (Part I section 2) is CLOSED: workers running, upstream fixes not yet integrated, QA not complete, UI not complete. Do not launch until every box passes and the roster is reconciled with live task state.
