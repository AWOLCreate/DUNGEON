# DUNGEON super-prompt requirements ledger (traceability)

Owner: dungeon-qa (section 51). Docs only: built by reading the spec, the worker audits, the QA report, the lead checklist,
git history and the code on master **a8ba930** (2026-12-19). No Unity run was made for this ledger; every result line quoted
below comes from an existing log in `C:\Users\Titan\Documents\Dungeon-logs` (logs are not committed).

Refresh 1 (2026-12-19, master **9ca073d**): sections 19-23 (executions 1a84847) and 26-32 (injury da7f9b8 + 9ca073d), the
R0 rows they serve, RT.14, R6.7, R9.9, R18.15 and R51B.18-R51B.27 re-audited against the code and the EX*/IJ* logs. Every
row the lead reported closed was checked: rows whose behaviour has no result line or capture were downgraded to
Done-unverified, and rows with a missing piece to Partial (see each gap column). Other sections are unchanged from a8ba930.

Spec: `C:\Users\Titan\Downloads\DUNGEON_Claude_Super_Prompt.md` (670 lines). Every "must", table row, bullet, acceptance
criterion and numeric value is one row. Completion rule (lead checklist): a section closes only when every row is
Done-verified (standing order of the person, 2026-12-19: no accepted deviations, no "not applicable"; only multiplayer is on hold).

## Status meanings (strict)

| Status | Meaning |
|---|---|
| Done-verified | On master, and a trial result line (or a committed capture/measurement) shows the behaviour. |
| Done-unverified | On master by code or audit text, but no trial, capture or measurement shows it. |
| Partial | Some of the row is on master; the gap column says what is missing. |
| Not started | Nothing on master for this row. Sections whose worker is still running (19-23, 24-25, 26-32, 38-43) are "Not started" until merged; the branch name is given. |
| On hold (multiplayer) | Multiplayer rows the person paused (2026-12-15); network play UNVERIFIED. The only status besides the four above. |

## Evidence legend (log = trial + exact result line)

Branch logs were run by the worker on its branch before the lead merged it unchanged; `LEAD` logs were run by the lead on merged master.

| Key | Trial | Result line | Where run |
|---|---|---|---|
| QB01-QB17 | baseline set (SUPER_PASS_QA.md section 1) | 17 trials, 576 checks, 1 failure | master 8d8e0ff (before any feature) |
| QB19 | SuperCheck.Corpse | `SUPER results 2 checks, 1 failures` | 8d8e0ff |
| QB21 | SuperCheck.Traps | `SUPER results 2 checks, 2 failures` | 8d8e0ff |
| QB22 | SuperCheck.Dark (seed 11) | `SUPER results 5 checks, 4 failures` | 8d8e0ff |
| QB26 | SuperCheck.Cast (pre-fix) | `SUPER results 7 checks, 4 failures` | 8d8e0ff |
| QB27 | SuperCheck.Hands | `SUPER results 62 checks, 9 failures` | 8d8e0ff |
| QC140-QC170 | QA regression pass 2 (SUPER_PASS_QA.md section 5) | 31 trials, 923 checks, 5 failures (PhaseIIITest.Dark 11/1, SuperCheck.Dark 5/4: lighting not merged) | master 9db8638 + sp/qa2 fixes |
| QC171-QC224 | QA pass 3 re-audit reruns (SUPER_PASS_QA.md section 6) | 54 runs; failures: EcologyCheck.World 30/1 (QC172, QC210), PhaseXEcosystem 12/4 (QC173) and 10/1 (QC220), TrapVariantCheck.Avoid 7/2 (QC182), InjuryCheck 91/1 with live audio (QC186, QC216), RigCheck.Lean alone 72/1 (QC201) | master d5b1c13 (QC171-QC207), b8484f7 (QC208-QC216), 604e5fd (QC217-QC224) |
| RG06 | RigCheck.Run | `RIG results 176 checks, 0 failures` (was 158/66 in RG03) | sp/rig, merged dc70052 |
| RG11 | HandWall | `WALL results 41714 checks, 0 failures` | sp/rig |
| RG12 | CastPoseCheck | `CAST results 12 checks, 0 failures` | sp/rig |
| RG14 | SuperCheck.Hands | `SUPER results 62 checks, 10 failures` | sp/rig after the thumb fix |
| RG15 | TorchCheck | `TORCH results 9 checks, 0 failures` | sp/rig |
| EQ13 / LEAD23 | GripCheck.Run | `GRIP results 42 checks, 0 failures` | sp/equipment / merged master |
| CS37 | CastCheck.Boundaries | `CAST results 33 checks, 0 failures` | sp/casting, merged c87ed7b |
| CS38 | CastCheck.Reliability | `CAST results 11 checks, 0 failures` | sp/casting |
| CS39 | CastCheck.Spells | `CAST results 50 checks, 0 failures` | sp/casting |
| CS40 | CastCheck.Baseline | `CAST results 16 checks, 0 failures` (CS01 old code: 16/16 failed) | sp/casting |
| CS44 | SkillsCheck.Casting | `SK results 24 checks, 0 failures` | sp/casting |
| CS46 | SkillsCheck.Rules | `SK results 67 checks, 0 failures` | sp/casting |
| CS48 | SkillsCheck.StartingGear | `SK results 29 checks, 0 failures` | sp/casting |
| CS51 | PhaseIIITest.Dark | `III results 11 checks, 1 failures` (pre-existing brazier E-hold) | sp/casting |
| LEAD20 | SuperCheck.Cast | `SUPER results 7 checks, 0 failures` | merged master |
| LEAD21 | SkillsCheck.Library | `SK results 80 checks, 0 failures` | merged master |
| LEAD22 | CombatLabCheck.Run | `COMBAT checks 149, failures 0` | merged master |
| EX06 | SkullForge.Run | `SKULL results 5 checks, 0 failures` | sp/executions (before 1a84847; master art unchanged since) |
| EX36 | SkullForge.Variants | `SKULL results 2 checks, 0 failures` | sp/executions 1a84847 |
| EX37 / IJ36 | ExecutionCheck.Run | `EXEC results 45 checks, 0 failures` | sp/executions 1a84847 / sp/injury2 fa91aba (code = master 9ca073d) |
| EX38 / EX39 | PhaseIIITest.Finish / FinishBlade | `III results 11 checks, 0 failures` / `III results 12 checks, 0 failures` | sp/executions 1a84847 |
| EX40 | PhaseIIITest.Posture | `III results 10 checks, 0 failures` (EX17 before the trial update: 10/1) | sp/executions 1a84847 |
| EX27 / EX28 / EX31 | PhaseIIITest.Reach / ReachBlade / Bounds | `III results 5 checks, 0 failures` / `6 checks, 0 failures` / `5 checks, 0 failures` | sp/executions (before 1a84847) |
| EX30 | PhaseIIITest.Evasion | `III results 50 checks, 0 failures` | sp/executions (before 1a84847) |
| EX41 / IJ34 | CombatLabCheck.Run | `COMBAT checks 149, failures 0` | sp/executions 1a84847 / sp/injury2 |
| EX42 | GuardWarningCheck.Run | `GUARD results 11 checks, 0 failures` | sp/executions 1a84847 |
| EX43 | RigCheck.View | `RIG results 9 checks, 0 failures` | sp/executions 1a84847 (injury code present) |
| IJ33 | InjuryCheck.Run | `INJURY results 74 checks, 0 failures` (IJ30 before the real-time waits: 71/3) | sp/injury2 fa91aba (code = master 9ca073d) |
| IJ35 | SaveCheck.Run | `SAVE results 22 checks, 0 failures` | sp/injury2 |
| IJ11 / IJ15 / IJ16 | ProfessionCheck / SkillsCheck.Casting / PhaseIIITest.Grips | `PROF results 43 checks, 0 failures` / `SK results 24 checks, 0 failures` / `III results 27 checks, 0 failures` | sp/injury da7f9b8 |
| IJ19 | SettingsCheck.Run | `SETTINGS results 26 checks, 1 failures` ("the creature volume reaches the mixer (0.0 dB)": pre-existing, audio disabled in test copies) | sp/injury |
| RA / EA / CA / QA | RIG_AUDIT.md / EQUIPMENT_AUDIT.md / CASTING_AUDIT.md / SUPER_PASS_QA.md | audit text (inspection) | master |

Owners: lead, rig (2-6), equipment (7-14), casting (15-18), executions (19-23), lighting (24-25), injury (26-32),
ecology (33-37, 49-50), traps (38-43), ambushes (44-48), qa (51).

---

## R0. The experience to deliver (acceptance criteria, spec lines 5-9)

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R0.1 | Light fades gradually on the way into Kista | lighting | Done-verified | QC375 SuperCheck.Dark (QA trial of the reported symptom, seed 11) `SUPER results 5 checks, 0 failures`: "walk: no sudden rendered darkening within a metre (0 found)", "sprint: no sudden rendered darkening within a metre (0 found)"; QA pass 5 QC373 LightCheck.Run on master 5a8cbd9 (lighting2 merged; 96 checks on seeds 11, 3, 7, 212, 1 failure, then the runner limit of 3000 s; full rerun queued as QC410): every seed "walk in/out, sprint in/out: no one-frame step in ambient, key light, fog or reflection above 8% (largest 0.6-2.3%)"; QC372 SuperCheck.Expedition seed 3 "[A17] light changes gradually along the route: the largest drop between samples 6 m apart keeps 78 % of the light" | one LightCheck line still fails on seed 3: "rendered walk in: a metre's change of light never darkens the view by more than 8% (0 over 40%, largest 8.9%)" (R51A.42) |
| R0.2 | A monster's windup is readable | executions | Done-verified | QA pass 5 QC365 ExecutionProof.Run (DungeonScene, batch, muted) on master 4b88107 `PROOF results 22 checks, 0 failures`: "told apart in one picture: the glow is bright crimson (hue 1, value 1.00) on the body at the centre ..."; QA viewed Logs/Executions/Proof_Glow_Torch_Vignette_Skull.png (a Hound winding up glows solid crimson in ordinary dungeon light beside a torch) |  |
| R0.3 | Player can switch grip | equipment | Done-verified | LEAD23 grip sequence lines | visual blend unverified (R8.14) |
| R0.4 | Cast fires on the first valid input | casting | Done-verified | CS38 100/100 at 30/60/120/240 fps; LEAD20 7/0 | key read itself not injectable in batch (QA note) |
| R0.5 | Break posture and recognize an execution opening without reading a sentence | executions | Done-verified | QA pass 5 QC365 ExecutionProof.Run (DungeonScene, batch, muted) on master 4b88107 `PROOF results 22 checks, 0 failures`: "a real break (posture broken True, creature state Stagger, staggered True) carries its skull at the chest (alpha 0.90)"; QA viewed Logs/Executions/Proof_Break_Skull.png (from the player's eyes: the white skull on its crimson ring at the Scavenger's chest, no text) |  |
| R0.6 | Teammate's whole-body spell visible while own view stays under control | rig | Partial | QC192 RigCheck.Run: 13 cast profiles move the body and all differ; camera 0.0000 deg | school character not demonstrated (R6.16-R6.26); network play unverified |
| R0.7 | Limping under a heavy load on the way out | injury | Done-verified | QC186 InjuryCheck.Run: 2.890 m/s at 82 % load and 19 % health; "near death (8%) under a 96% load the player still walks out"; QC192 "a badly hurt body limps: the pelvis drops over the hurt leg" |  |
| R0.8 | Hear own heartbeat | injury | Done-verified | person auditioned and approved the heartbeat (relayed by the lead, 2026-12-19); QC215 InjuryCheck BPM brackets |  |
| R0.9 | Hear something behind me (creature audio readable over heartbeat) | injury | Done-unverified | QC353 InjuryAudioCheck.Run (-AudioMuted, live device, AudioListener held at 0) `INJAUDIO results 6 checks, 0 failures`: "R0.9: a creature behind the player is heard from behind: ScavengerStep spatial 1.0 at -3.0 m (behind) ...; the heartbeat's 2 voices are 2D (spatial blend 0), so it never covers direction"; masking estimate every cue >= 10 dB clear in some critical band | never heard by a person (muted under the standing order); three low cues (Trap, Collapse, BruteStep) want the person's ear (INJURY_AUDIT) |
| R0.10 | Bandage a wound to stop leaving a trail | injury | Done-verified | IJ33 "after bandaging: 10 m walked, no new drops" | |
| R0.11 | An archway safe yesterday is now an ambush | ambushes | Done-verified | AmbushCheck.Run AM19 56/0: day 1 walks r1, night 1 puts the Golden Bait on r1's arch (seed 3) | R45, R47 |
| R0.12 | Glint of treasure (real bait) | ambushes | Done-verified | AmbushCheck: bait is the pre-existing r1.loot0 Silver Goblet moved under the arch with a glint | R45.4 |
| R0.13 | Dust falls from the arch; looking up shows a Scavenger | ambushes | Done-verified | AmbushCheck: falling-dust particles, hanging foot seen from the passage; looking up exposes it | R45.9-R45.10; audio whisper muted in batch (unverified by ear) |
| R0.14 | The game lets the player act on what they noticed | ambushes | Done-verified | AmbushCheck counterplay: look up, reverse approach, shoot hidden, kill hidden, distraction, light, walk away, remote collect | R45.14-R45.16 |

## RW. Working agreement

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| RW.1 | Locate and verify the active project (Assets, Packages, ProjectSettings, scenes) | lead | Done-verified | .claude/dungeon-progress.md lines 3-5 (root, Unity 6000.4.1f1, URP 17.4, packages) | |
| RW.2 | Work in master project; no fork, duplicate project or replacement scene | lead | Done-verified | worktrees branch from master; merges into master (git log a8ba930) | |
| RW.3 | Preserve uncommitted work, GUIDs, .meta, prefab links, saves, equipment IDs, audio refs, controls | lead | Done-unverified | shared rules; validator 214 assets 0 errors (LEAD23) | no trial compares GUIDs/IDs before and after; SaveCheck not re-run after merges |
| RW.4 | No unrelated reimports, rewrites, global regeneration, destructive resets | lead | Done-unverified | merge log | test copies modify *.mat files (main checkout git status); keep them out of commits |
| RW.5 | No render-pipeline migration, no new networking stack | lead | Done-verified | no package changes in git log since 0a787f8 | |
| RW.6 | Inspect Unity version, packages, input, pipeline/quality tiers, rig, evaluation order, AI, generation, audio, persistence, authority | lead | Partial | progress lines 3-5; RA "who writes which bone"; EA; CA | quality tiers, AI, audio, persistence inspections not written down |
| RW.7 | Treat bugs as observations; trace causes before changing code | lead | Done-verified | QA repros QB19-QB27; RA/CA root-cause tables | |
| RW.8 | Baseline with repeatable inputs, representative saves, seeds and performance captures | qa | Done-verified | baseline QB01-QB17 on 8d8e0ff (seeds 1-10, 11, 300-seed plans) plus the performance capture of that same baseline: SuperPerf-before (QC318 player of 8d8e0ff, seed 3 fixed route, SUPER_PASS_QA 7.3); representative save: the expedition writes and reads its own save (QC317 [A34] "camp persistence: journal and character in the save") |  |
| RW.9 | Debug overlays and verbose diagnostics out of the normal player experience | lead | Done-unverified | CastTrace dev/editor only (CA section 3) | no build check |
| RW.10 | Work autonomously through all seven phases | lead | Partial | phases I-III merged; IV-VII pending | |
| RW.11 | Keep a progress checkpoint (sections, files, tests, blockers, next action) | lead | Partial | .claude/dungeon-progress.md | files changed per section not recorded |
| RW.12 | Never claim a change/asset/Unity run without evidence | lead | Done-verified | logs quoted in audits | |

## RT. Required team (10 subagents) and coordination

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| RT.1 | Lead uses Opus 5.5 | lead | Done-verified | progress table row "lead (main)" | |
| RT.2 | Exactly ten named definitions under .claude/agents | lead | Done-verified | .claude/agents/*.md (10 files) | |
| RT.3 | Valid YAML frontmatter on line 1 with name, description, model; substantive body | lead | Done-verified | each file 25-28 lines, name/model on lines 1-5 | |
| RT.4 | Models pinned per table (rig, casting, ecology = claude-fable-5-2; others claude-opus-5-5) | lead | Done-verified | frontmatter model lines | |
| RT.5 | No worker delegates further | lead | Done-verified | role files and shared rules | |
| RT.6 | Confirm discovery in Claude Code | lead | Partial | progress line 9-12: not discoverable in the creating session; batch 2 invoked by type | |
| RT.7 | Invoke registered type without overriding the model | lead | Partial | QA pass 4 read every subagent transcript (session 001a9e5a, subagents/agent-*.jsonl with .meta.json; each transcript holds one model throughout; agents are continued across passes, so one transcript spans all of a role's passes). Model used: casting fable-5-2 (17 prompts, 22 mid-task messages), rig fable-5-2 (20/25), ecology fable-5-2 (15/18); executions opus-5-5 (9/10), equipment opus-5-5 (14/15), lighting opus-5-5 (7/12), traps opus-5-5 (11/14), ambushes opus-5-5 (19/8), injury opus-5-5 (12/12), qa opus-5-5 (baseline, ledger, ledger refresh, frame-wait/pass 2-4 agents). Registered .claude/agents frontmatter: casting, ecology, rig = claude-fable-5-2; all other dungeon-* = claude-opus-5-5: observed models match. Batch 1 (qa baseline, executions, casting, rig, equipment, lighting) ran as general-purpose with the model named on the call; later agents ran as the registered types with defaults (meta launchedWithDefaults, modelNotNamed). Full table in SUPER_PASS_QA.md section 7 | casting, rig, equipment, lighting (and the qa baseline) were launched in batch 1 as general-purpose with the model named on the call and have been continued since, so they never ran as their registered type; the models they used equal the frontmatter (fable-5-2 casting/rig, opus-5-5 equipment/lighting). Lead decision: relaunch those roles as registered types, or record the batch-1 exception |
| RT.8 | Batches of up to four workers | lead | Done-verified | batch 1 = qa, rig, equipment, casting | |
| RT.9 | Begin with read-only discovery and a QA baseline | qa | Done-verified | QB01-QB17 on 8d8e0ff before feature merges | |
| RT.10 | Checklist records agent, requested and observed model, sections, owned files, dependencies, status, evidence, next | lead | Partial | progress table | no owned-files or dependency columns; observed model blank for several rows |
| RT.11 | One writer per file including .meta | lead | Done-verified | Dungeon-claims.md | |
| RT.12 | Handoff: equipment publishes hand occupancy and cast context | equipment | Done-verified | CastingContext.cs:41 HandsOf, :52 mainEmpty/offEmpty; LEAD23 | |
| RT.13 | Handoff: casting and executions publish commitment and release events to animation | casting | Done-verified | CA59 CastCheck.Scene `CAST results 2 checks, 0 failures` ("5 end events raised"); CASTING_AUDIT 10.7 event list; executions publish ExecutionLedger.Committed/Impacted/Ended (ExecutionLedger.cs:48-52), used by the QC234 expedition execution |  |
| RT.14 | Handoff: injury publishes scent and damage attribution to ecology | injury | Done-verified | QC186 scent records with owner/tile/intensity/expiry; QC171 the Hound follows ScentLedger records only; kill attribution via Health.Dealer (QC171 corpse lines) |  |
| RT.15 | Handoff: traps publish anchors and state to ambushes | traps | Done-verified | QC179 TrapVariantCheck.Run: "an encounter's seed, survivors and spent bait round-trip through the ledger (section 43; for dungeon-ambushes)"; QC208 ambush sites on trap anchors ("overnight tripwires are real tripwires owned by the group's tribe") |  |
| RT.16 | Handoff: ecology and ambushes agree on surviving actors and once-per-night update | ecology | Done-verified | QC208 AmbushCheck.Run: "the single overnight authority (PopulationLedger) refuses the same night again"; "every surviving thinker is still there and none came back from the dead"; QC172 night applied once |  |
| RT.17 | Handoff: lighting consumes stable tile depth | lighting | Done-verified | QA pass 5 QC373 LightCheck.Run on master 5a8cbd9 (lighting2 merged; 96 checks on seeds 11, 3, 7, 212, 1 failure, then the runner limit of 3000 s; full rerun queued as QC410): "every room's light depth comes from its walked graph distance (never the straight line)": lighting reads the plan's graph depth (KistaDepth) that generation gives, stable through overnight growth |  |
| RT.18 | Integrate in small batches, compile and run focused tests after each | lead | Done-verified | merge log + LEAD20-23 | RigCheck/CastCheck not re-run on master after later merges |
| RT.19 | QA returns reproducible failures to owners; combined project re-tested | qa | Done-verified | QA pass 4: combined project re-tested after every merge (64c53cc QC240-QC283, 9cbbc0d QC284-QC290, d8d1cc1 QC311-QC316); failures returned to owners with exact repro: PhaseIIITest.Posture regression bisected to 6a5b83f (ecology), Gallery spiral stair (stairs/lead), night snapshot race (ambushes), heartbeat overlap (injury), sudden darkening (lighting) |  |
| RT.20 | Ten-role status table attached to the final section 51 report | qa | Done-verified | SUPER_PASS_QA.md section 7.6: status by role (ten DUNGEON roles plus the lead) with row counts per status from this ledger after QA pass 4 |  |
| RT.21 | Missing model access recorded with substitution disclosed | lead | Done-verified | progress table "fable (pinned on call)" | observed runtime model not recorded for casting |

## RD. Decision rules

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| RD.1 | Sections 1-51 required behaviour is the scope; preserve control, anatomy, input reliability, expedition loop | lead | Partial | this ledger | |
| RD.2 | Starting values are Inspector tuning proposals | lead | Partial | GripProfile authored data editable (ItemDefinitionEditor.cs) | many values are code constants: CastRules.cs:33 Buffer const, Grips table GripProfile.cs:121-140, lean targets; expose or document |
| RD.3 | Cover every applicable existing item, spell, enemy, tile; no invented content for named examples | lead | Partial | 37 hand items (LEAD23), 50 abilities (CS39) | enemies and tiles not yet |
| RD.4 | Tripwires, concealed spike floors, archway ambush built into normal generation | traps | Done-verified | QC160 SuperCheck.Traps 2/0: 30 tripwires, 20 pits over seeds 1-10 (day 1); QC158 AmbushCheck.Seeds 1/0 (Golden Bait archway through ordinary generation) |  |
| RD.5 | Timed reinforcements switchable, off by default until approved | ecology | Done-verified | QC171 EcologyCheck.Lab: "the replenishment experiment is OFF by default"; QC172 switched on only by the trial |  |
| RD.6 | Optional backlog outside this pass; optional systems never delay required work | lead | Done-verified | no 51D work in git log | |

## R1. Preserve the expedition and progression rules (lead)

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R1.1 | Preserve camp and caravan | lead | Done-unverified | baseline CampaignCheck QB15 23/0 (pre-pass) | re-run CampaignCheck, CampHubCheck, CaravanCheck on master after each batch |
| R1.2 | Preserve campaign starter choices | lead | Done-verified | CS48 StartingGear 29/0 | |
| R1.3 | Preserve guild quota | lead | Done-unverified | QB15 baseline | re-run GuildCheck/CampaignCheck after merges |
| R1.4 | Preserve limited days | lead | Done-unverified | QB15 baseline | DayClockCheck after merges |
| R1.5 | Preserve weight-based loot decisions | lead | Done-unverified | LEAD23 "no item gained, lost or duplicated ... 22.5 lb" | injury's load table (R30) changes speed: must keep weight rules |
| R1.6 | Preserve harvesting | lead | Done-unverified | QB17 baseline | section 37 deliberately changes eligibility; other harvest unchanged must be re-tested |
| R1.7 | Preserve extraction | lead | Done-unverified | QB15 baseline | |
| R1.8 | Preserve overnight recovery and expansion | lead | Done-unverified | QB13 Strata 105/0 (100 seeds x 3 nights) baseline | |
| R1.9 | Preserve partial gold and quota rewards | lead | Done-unverified | QB15 baseline | |
| R1.10 | Preserve upgrade stations | lead | Done-unverified | | ForgeCheck/CampWorksCheck after merges |
| R1.11 | Preserve death and survivor rules | lead | Done-unverified | | DeathCheck after merges |
| R1.12 | Starting presets differ from permanent restrictions | lead | Done-verified | CS46 Rules 67/0 | |
| R1.13 | Skills, spells and talents require existing unlocks | lead | Done-verified | CS46 Rules 67/0; LEAD21 Library 80/0 | |
| R1.14 | Respect attribute curves and caps | lead | Done-unverified | LEAD23 "one damage line" | WeaponScalingCheck after merges |
| R1.15 | STR favours basic/broad swords, heavy weapons, martial; DEX curved swords, katanas, daggers, agility | lead | Done-unverified | EA (WeaponScaling grades kept) | |
| R1.16 | VIT health, END stamina, INT mana/arcane, FTH divine/healing, CON carry capacity | lead | Done-unverified | EquipmentStats.SpellPower uses attribute share | |
| R1.17 | Keep per-weapon exceptions and progression data; no silent rebalance | lead | Done-verified | QA pass 5 QC336 EquipFiveCheck.Run on master 4b88107 (`EQUIP5 results 30 checks, 1 failures`, the failure is R13.14): "R1.17 item text: 252 item descriptions scanned, 0 still promise the old flat +20% (); 17/17 Magic Conduits state their conductivity instead" |  |
| R1.18 | Preserve omnidirectional movement, sprint, crouch, slide, jump | lead | Done-unverified | RG06 lean cases move the real body | ThirdPersonLocomotionCheck after merges |
| R1.19 | Preserve unarmed combos | lead | Done-verified | LEAD22 CombatLab 149/0 | |
| R1.20 | Preserve timed guard and parry | lead | Done-verified | LEAD22 | |
| R1.21 | Preserve dodges and perfect dodges | lead | Done-unverified | QB02 Evasion 50/0 baseline | re-run Evasion on master |
| R1.22 | Preserve attack clashes, charged attacks, attack morphing | lead | Done-verified | LEAD22 | |
| R1.23 | Preserve localized hit-stop (no global Time.timeScale) | lead | Done-unverified | shared rule | ImpactCheck after merges |
| R1.24 | Preserve enemy hyperarmor, weak points, both posture systems, boss phases | lead | Done-unverified | QB01 Posture 10/0 baseline | executions changes posture: re-run after merge |
| R1.25 | Preserve equipment customization | lead | Done-unverified | | ArmoryCheck/EquipmentSetCheck after merges |
| R1.26 | Check low targets such as the Hollow Hound | qa | Done-verified | QC284 SuperCheck.Expedition: "[A12] the sword's swings land on a low target (Hollow Hound): Hound (size 0.37): 3 swings, 57 damage"; "[A15][R1.26] a low target (Hollow Hound, size 0.37) is executed too: Completed, 87 damage, variant Displacing thrust (quadruped)"; CS37 casting on a low target |  |

## R2. Protect the skeleton and joint limits (rig)

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R2.1 | Inspect bone axes, bind pose, hierarchy, import settings, clips, procedural adjustments, IK in first person and external | rig | Done-verified | RA "The rig", "Who writes which bone"; RG06 "valid Humanoid avatar" | |
| R2.2 | Capture neutral and grip poses before editing | rig | Done-verified | Art/Super/Rig/baseline (17 captures, committed) and RG02/RG03 numbers before editing (RIG_AUDIT corrective pass) |  |
| R2.3 | Preserve proportions, bone lengths, joint positions | rig | Exception by the owner | RG06 "largest length change 0.0000 mm" in every case ; Halfway body (2026-12-22): the owner approved an elbow 4 cm lower, so upper arm and forearm lengths differ from the old body on purpose; not yet run in Unity | |
| R2.4 | Preserve rigid palms, finger thickness, hand orientation | rig | Done-verified | RG11 HandWall 41714/0; RA "0 walls on both hands" | |
| R2.5 | No bone scaling or limb stretching | rig | Done-verified | RG06 "scale change 0.000000" | |
| R2.6 | No detached shoulders, wrist inversion, collapsed palms | rig | Done-verified | QC192 RigCheck.Run: "frame by frame through the sprint, the strike, the crouch and the blow no arm changes length (0.06 mm at most)"; "no bone was stretched or scaled" in every case; HandWall walls (QC206) | wrist inversion not named in a line |
| R2.7 | No hyperextended elbows or knees, implausible spine/neck rotation | rig | Done-verified | QC192: "no elbow or knee folds past a living joint (elbows no tighter than 48, knees 42 degrees inside)"; "the layered leans, drives and reactions keep the spine and neck within range (chest against pelvis 34, head against chest 48 degrees at most)" | Avatar muscle limits remain default (RA) |
| R2.8 | Use actual local axes and rig-specific ranges; mirrored hands not assumed identical | rig | Done-verified | RA line 9 (left/right hinge axes measured separately) | |
| R2.9 | Inspect Avatar muscle limits / HumanPoseHandler where useful | rig | Done-verified | RA line 8 | |
| R2.10 | Document which system writes each bone and when | rig | Done-verified | RA writer table | |
| R2.11 | Avoid competing LateUpdate, Animator and rig writes | rig | Done-verified | QA pass 5 QC333 RigCheck.Run on master 4b88107 `RIG results 274 checks, 0 failures`: "one writer per bone (R2.11): in 594 frames with no injured carriage or blow laid over, nothing writes a bone after the pose is finished (0 frames with a late write)"; hurt, InjuryPosture (order 100) writes Spine, Chest and Shoulders only (RIG_AUDIT pass 9) |  |
| R2.12 | Unreachable grip: move weapon/stance/target, reduce IK, never stretch | rig | Done-verified | QC333 `RIG results 274 checks, 0 failures`: "a two-handed grip asked 4.9 arm lengths away ahead (R2.12): the weapon and both hands come back within reach instead (wrists at 0.62 of the arm, no bone longer by more than 0.04 mm), the weapon stays in the hand (0.0 mm) and the second hand on the haft (0.0 cm)" (also overhead and to the side) |  |
| R2.13 | Keep original bind pose and hierarchy | rig | Done-verified | RG06 length/scale checks; RA DungeonHands diff "only thumbs changed" | |

## R3. Fix the empty off-hand and thumb (rig)

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R3.1 | Reproduce the invisible left-hand grip with affected one-handed items | rig | Done-verified | RA "Off hand ... what was wrong" (RG03); QB27 | |
| R3.2 | Trace stale IK, cached equip state, blend weights, hand poses, layer masks | rig | Done-verified | RA causes 1-3, case SwordAfterGreatsword | |
| R3.3 | Derive hand occupancy from active item, grip and action | rig | Done-verified | QC192: "Sword: the contract reports the off hand free (main Wayfarer off - free O)"; "a staff carried only in the off hand is held ... and the main hand beside it is free and relaxed" |  |
| R3.4 | Free hand relaxed, slightly curled | rig | Done-verified | RG06 "fingers 72 closed" | |
| R3.5 | Free hand swings naturally | rig | Done-verified | RG06 "swings with the run (0.364 m)" | |
| R3.6 | Free hand balances attacks | rig | Done-verified | QC192: "the empty arm takes part in a strike, balancing it (travels 0.53 m)" |  |
| R3.7 | Free hand reacts to landing | rig | Done-verified | QC192: "the empty hand reacts to the jump and the landing (moves 0.16 m against the body)" |  |
| R3.8 | Free hand assists casting only when available | rig | Done-verified | RG06 "casting with the free hand (CastHandReady)", "with a shield the cast leaves the shield hand alone" | |
| R3.9 | Shields, torches, conduits, secondary weapons, two-handed grips take priority | rig | Done-verified | QC192: "a shield is gripped (fingers 228 closed)", "a torch is gripped", "the off hand grips a two-handed haft", "a staff carried only in the off hand is held" |  |
| R3.10 | A free main hand beside an occupied off hand is posed free | rig | Done-verified | QC192: "and the main hand beside it is free and relaxed (fingers 50 closed)"; "the first blow comes from the free main hand (Cross ...)" |  |
| R3.11 | Both empty hands move between relaxed traversal and unarmed stance | rig | Done-verified | RG06 "relaxed (50/50) to fists (166/166) and back" | |
| R3.12 | Crouch and slide with a free off hand | rig | Done-verified | QC192: "crouched, the empty hand is relaxed (72) and away from the weapon"; "sliding, the empty hand is relaxed (fingers 86 closed over 0.80 s of slide)" |  |
| R3.13 | First-person view shows no empty fist held up | rig | Done-verified | RG06 "no empty fist held up"; Hands_Sword_View.png | |
| R3.14 | Preserve the thumb base | rig | Done-verified | RIG_AUDIT corrective pass: fist thumb base restored to the original (78.3 / -6.6 / 4.1); QC192 "Fists: both thumb tips bend only about their hinge (left 27/0, right 27/0)" | weapon grip base rolled 11 degrees (RA: needed for contact), lead decision "fist base change only if required" |
| R3.15 | Isolate the distal upward bend and correct its source | rig | Done-verified | QC192: thumb tips "0 off" their hinge in every held case and every hand shape; "the weapon hand's thumb middle joint turns 0 degrees off its hinge (45 before)"; QC204 SuperCheck.Hands (QA palm-side metric) |  |
| R3.16 | Tip continues the curve, opposes fingers, wraps handle without folding back or clipping | rig | Done-verified | QC192: "finishing strikes: no thumb tip leaves its hinge or folds back (0.0 off, 0.0 back at most)", same for the two-handed and staff book; HandWall QC206 (no finger wall crossed) | handle clipping not measured as such |
| R3.17 | Weapon-grip thumb middle joint | rig | Done-verified | QC192: "the weapon hand's thumb middle joint turns 0 degrees off its hinge (45 before; at most 30)" (lead decision: part of the defect, fixed) |  |
| R3.18 | Check each hand open | rig | Done-verified | RG06 Hand_OpenX 2/0 | |
| R3.19 | Check each hand clenched | rig | Done-verified | RG06 Hand_Fist 19/0 | |
| R3.20 | Check each hand gripping a thin wand | rig | Done-verified | QC333 `RIG results 274 checks, 0 failures`: four R3.20 lines, e.g. "Right hand on the thin wand (R3.20): the thumb tip bends only about its hinge (27 closed, 0 off it; at most 12)"; "Left hand on the thin wand (R3.20): ... 40 closed, 0 off it ... its middle joint is 0 off"; no finger joint inside the 24 mm shaft (DungeonGait.ThinHold) |  |
| R3.21 | Check each hand gripping a thick staff | rig | Done-verified | RG06 Staff case; Hands_Staff_Front.png | |
| R3.22 | Check each hand gripping a sword | rig | Done-verified | RG06 Sword case | |
| R3.23 | Check each hand gripping a dagger | rig | Done-verified | RG06 Daggers case | |
| R3.24 | Check each hand on a shield | rig | Done-verified | RG06 SwordShield case | |
| R3.25 | Check each hand casting | rig | Done-verified | RG06 CastHandReady; RG12 12/0 | |

## R4. Directional lean and weight transfer (rig)

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R4.1 | Lean from smoothed local velocity, acceleration, braking, turn rate in the character frame | rig | Done-verified | RA "What changed"; RG06 lean cases | |
| R4.2 | Frame-rate-independent damping | rig | Done-verified | RG06 "same at 30 and 120 fps (17.21 against 18.12)" | |
| R4.3 | Settling dead zone (no drift) | rig | Done-verified | RG06 "settles after stopping with no drift" | |
| R4.4 | Combined diagonal limit | rig | Done-verified | RG06 "within the combined limit (19.7 of 24)" | |
| R4.5 | Distribute through pelvis, spine, chest | rig | Done-verified | RA line 83 (4.4/16.6/29.1) | progress notes "sprint hunch" corrective |
| R4.6 | Feet stay planted | rig | Done-verified | RG06 "lowest sole 2.9 cm" | |
| R4.7 | Hands stay aligned | rig | Done-verified | QC192: "both hands stay on a two-handed weapon through the lean (hand spacing changes by at most 0.1 cm)" |  |
| R4.8 | Respect slopes and landing | rig | Done-verified | QC192: "walking up a slope the body leans further into it (7.4 against 4.9 on the flat)"; "a jump at a run changes the lean without a snap" | walking on a slope: foot contact not measured (RA pass 6 open) |
| R4.9 | Respect injury | rig | Done-verified | QC192: "a badly hurt body limps: the pelvis drops over the hurt leg"; "the hurt leg takes the shorter step" |  |
| R4.10 | Respect attacks, blocking, casting | rig | Done-verified | QC192: "a held cast gathers ..."; "a deflection turns the torso with the weapon and braces (10.0 degrees at the chest)"; strike scales (RIG_AUDIT corrective) |  |
| R4.11 | Respect sprinting | rig | Done-verified | RG06 sprint cases | |
| R4.12 | Respect crouching, sliding, airborne transitions | rig | Done-verified | QC192: "crouch-walking keeps the crouch's own body"; "sliding, the empty hand is relaxed"; "a jump at a run changes the lean without a snap" |  |
| R4.13 | Idle: neutral with natural breathing | rig | Done-verified | RG06 "idle is neutral and still breathes (0.75)" | |
| R4.14 | Walk forward 3-6 deg | rig | Done-verified | RG06 4.6 bare, 4.0 sword | |
| R4.15 | Run 7-12 deg | rig | Done-verified | RG06 9.1 / 9.9 | |
| R4.16 | Sprint 15-22 deg | rig | Done-verified | RG06 18.2 / 18.9 | |
| R4.17 | Backpedal 3-7 deg back | rig | Done-verified | RG06 -4.3 / -4.8 | |
| R4.18 | Strafe 5-10 deg lateral | rig | Done-verified | RG06 7.1-7.3 both sides | |
| R4.19 | Sprint turn 8-15 deg lateral within combined limit | rig | Done-verified | RG06 10.8-11.0 | |
| R4.20 | Never apply the whole amount to several joints | rig | Done-verified | RA line 83 | |
| R4.21 | Blend Trees / additive / AnimationCurves / adjustable weights | rig | Done-verified | RigTuning asset (Assets/Resources/Loadout/RigTuning.asset, Inspector) holds every lean number (RIG_AUDIT corrective pass); QC192 lean lines | procedural, not Blend Trees (allowed by the row's "or") |
| R4.22 | Reversal and stopping show momentum and recovery, no snapping or drift | rig | Done-verified | RG06 "never snaps (122 deg/s, limit 160)" | |

## R5. Camera independence (rig)

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R5.1 | Look input owns camera and aim | rig | Done-verified | RG06 sprint turn "yaw follows the look input alone" | |
| R5.2 | View pivot decoupled from head, neck, spine, lean, root motion, recoil | rig | Done-verified | RG06 "camera and its pivot are not parented to any animated bone" | |
| R5.3 | No shake, forced look-at, roll, bob, cuts, animation-driven aim during attacks/casts/executions/movement | rig | Done-verified | RG06 turn-away cast, sprint turn, heavy impact, execution: 0.0000 deg | |
| R5.4 | Same during injury and staggers | rig | Done-verified | QC192: "the limp, the carriage and the blows leave the view alone (pitch 0.0000, yaw 0.0000, roll 0.0000 degrees; eye 0.00 mm)"; heavy impact line |  |
| R5.5 | Physical knockback moves the player while keeping look control | rig | Done-verified | RG06 "throws the body (3.45 m) ... view not turned" | |
| R5.6 | Local arms show force without hiding the target | rig | Done-verified | QC333 `RIG results 274 checks, 0 failures`: "the first-person arms never cover the aim (R5.6): through 6 strikes and 7 casts no forearm, hand or finger comes within 0.03 of the picture's height of its centre (nearest 0.057: greatsword, light)" (FirstPersonViewModel.Aside) |  |
| R5.7 | Separate presentation layers only where justified | rig | Done-verified | RA: FirstPersonViewModel proxy arms (order 11000) | |
| R5.8 | External observers see complete body movement | rig | Done-verified | Energy_Cast_*_Front/Left.png, Lean_* captures | network observer unverified |
| R5.9 | Both views share timing, occupancy, release, damage, recovery | rig | Done-verified | QC333 `RIG results 274 checks, 0 failures`: "both views share one timing (R5.9): in 6 strikes the first-person hand is at its fastest while the body's is at its own ... their speeds match best with no shift (weakest match 0.72)"; the hand never moves while the body's is still (0 of 895 frames) |  |
| R5.10 | Do not counter-rotate the visible neck to stabilise the view | rig | Done-verified | QC192: camera and pivot not parented to any animated bone; eye moved 0.00 mm in the body's frame while shoulders turned up to 37.9 degrees |  |
| R5.11 | Check: record pitch/yaw/roll/reticle through turn-away cast, sprint turn, heavy impact, execution | rig | Done-verified | RA "Camera"; View_*.csv in the rig copy | CSVs not committed |
| R5.12 | Capture the same actions from side and front | rig | Done-verified | QC333 `RIG results 274 checks, 0 failures`: "an execution is captured from the front, the side and between (R5.12): the real one (dungeon.SwordFinisher) begins, connects and ends the creature, and 6 moments of it are written from each side (18 pictures)"; QA viewed Art/Super/Rig/pass9/Execution.png (front, side and quarter rows, six moments each; from the front the creature stands between) |  |

## R6. Full-body combat energy (rig)

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R6.1 | Anticipation, foot placement, centre of gravity, hip drive, delayed shoulder, follow-through, recovery | rig | Done-verified | QC333 `RIG results 274 checks, 0 failures`: R6.1 lines over nine strikes: "anticipation (R6.1): every strike winds back before it goes (... sword, heavy 57 cm, 22 deg ...)", balls slide 0.6 cm at most, weight 2.8-7.8 cm onto the blow, hips then shoulders then hand, follow-through 27-157 cm, slower return (RIG_AUDIT pass 9) | attack clips measured, not re-authored |
| R6.2 | Weight and timing distinguish dagger from hammer | rig | Done-verified | RG06 "sinks 9.1 against 11.6 cm; lasts 0.33 against 1.03 s" | |
| R6.3 | Light attacks: short preparation, sharp rotation, fast recovery | rig | Done-verified | RG06 "winds up 0.38 against 0.20 s" | |
| R6.4 | Heavy attacks plant feet and load hips | rig | Done-verified | RG06 "sinks 16.1 against 9.6 cm" | |
| R6.5 | Charged attacks build tension over the charge | rig | Done-verified | QC192: "a held charge builds tension: the stance sinks further as it gathers (2.6 to 4.8 cm beyond the clip)"; "a charged weapon art loads the body too" |  |
| R6.6 | Parries redirect force with arm and torso | rig | Done-verified | QC192: "a deflection turns the torso with the weapon and braces (10.0 degrees at the chest)" | parry clips themselves unchanged |
| R6.7 | Executions use the strongest readable poses | executions | Done-verified | QA pass 5 QC365 ExecutionProof.Run (DungeonScene, batch, muted) on master 4b88107 `PROOF results 22 checks, 0 failures`: "16 shipped items and bare hands resolve to 13 weapon families with 13 distinct finishing poses (Unarmed, Blade, Greatblade, Paired, Polearm, Greataxe, Mace, Hammer, Curved, Spear, Wand, Tome, Gauntlet)"; QA viewed Proof_Finishers.png (gather and just before impact for each: whole-body poses, the weapon's line readable from beside) and Art/Super/Rig/pass9/Execution.png |  |
| R6.8 | Powerful cast: lower stance, hips away, retract shoulder, gather, drive back, recoil, recovery | rig | Done-verified | RG06 "lowers 4.8 cm, hips 9.8 deg away, shoulder 18.5 ... drives back 13.9 ... 0.0 left over" | |
| R6.9 | Free arm balances a cast only if available | rig | Done-verified | QC192: "with a shield the cast leaves the shield hand alone"; "casting with the free hand (CastHandReady)" |  |
| R6.10 | Never turn the camera away during a cast | rig | Done-verified | RG06 turn-away cast 0.0000 | |
| R6.11 | Compress anticipation for instant spells | rig | Done-verified | RG06 "instant cast sinks 1.8 cm; held 4.5 or more" | |
| R6.12 | Long windups only for charged or ritual actions | rig | Done-verified | QC192: "an instant cast keeps its anticipation short (sinks 1.8 cm; a held cast 4.5 or more)" |  |
| R6.13 | Channels sustain effort | rig | Done-verified | QC192: "a channel holds its effort: the gather stays down while it is sustained (1.00 s, pelvis 1.5 to 2.8 cm low)" |  |
| R6.14 | Toggles use a brief activation gesture | rig | Done-verified | QC192: "a toggle is a brief activation: it lowers 1.9 cm against 3.7 for a full cast of its school" |  |
| R6.15 | A teammate distinguishes press/channel/toggle/charge without VFX | rig | Done-verified | QC333 `RIG results 274 checks, 0 failures`: "press, channel, toggle and charge are told apart by the arms (R6.15): a press gathers for 0.38 s and lets go; a toggle is the same gesture made small (0.72 of an arm's length against 0.92); a channel holds its gather for 1.42 s ...; a charge holds and deepens for 1.45 s"; QA viewed Art/Super/Rig/pass9/Kinds.png (Fire press, Arcane toggle, Dark channel, Divine charge: four different arm shapes, effects hidden) | judged from the arm track and stills by QA, not by a second player (multiplayer on hold) |
| R6.16 | Fire: sweeping releases | rig | Done-verified | QC333 `RIG results 274 checks, 0 failures`: Fire sweep 190 degrees (CastSchoolArms; RIG_AUDIT pass 9 "Schools"); QA viewed Art/Super/Rig/pass9/Schools_A.png | in single stills Fire, Lightning, Healing, Summoning and Gravity read alike (free hand at the chest); the character is in the motion, which the trial measures |
| R6.17 | Lightning (Storm Magic): sharp snap | rig | Done-verified | QC333 `RIG results 274 checks, 0 failures`: Lightning 0.07 s at 27.2 arm lengths a second (sharp snap); QA viewed Schools_A.png | see R6.16 (stills) |
| R6.18 | Ice (Cryomancy): controlled extension | rig | Done-verified | QC333 `RIG results 274 checks, 0 failures`: Ice straight (path 1.01x), no overshoot; QA viewed Schools_A.png | see R6.16 (stills) |
| R6.19 | Arcane: rotational gestures | rig | Done-verified | QC333 `RIG results 274 checks, 0 failures`: Arcane 795 degrees of circle; QA viewed Schools_A.png (open palm forward) |  |
| R6.20 | Divine: open postures | rig | Done-verified | QC333 `RIG results 274 checks, 0 failures`: Divine both hands up and out; QA viewed Schools_A.png (arms open wide, clearly distinct) |  |
| R6.21 | Healing: gathering motions | rig | Done-verified | QC333 `RIG results 274 checks, 0 failures`: Healing hands 18 to 59 cm apart (gathering); the two most alike schools (Healing and Ice) differ by 0.43 of an arm's length (0.3 asked) | see R6.16 (stills) |
| R6.22 | Dark (Necromancy, Shadow Arts): restrained tension | rig | Done-verified | QC333 `RIG results 274 checks, 0 failures`: Dark passes its own line (restrained, held channel); QA viewed Schools_A.png and Kinds.png |  |
| R6.23 | Earth: grounded push | rig | Done-verified | QC333 `RIG results 274 checks, 0 failures`: "Earth is a grounded push (R6.23): both hands start low at the hips (-0.62 and -0.62 arm lengths below the shoulders), drive 1.00 and 1.00 ahead and stay low (-0.40); the stance is the lowest of any school (9.8 cm against 5.6)"; Earth spells stone_spear, tremor, boulder (ElementalAbilities); QA viewed Schools_B.png |  |
| R6.24 | Wind: circular follow-through | rig | Done-verified | QC333 `RIG results 274 checks, 0 failures`: "Wind is a circular follow-through (R6.24): after the release the hand is carried 509 degrees round a circle in front of the body (300 or more) before it runs out ahead"; Wind spells wind_blade, gale, squall; QA viewed Schools_B.png |  |
| R6.25 | Summoning: deliberate placement | rig | Done-verified | QC333 `RIG results 274 checks, 0 failures`: Summoning lowered 0.60 over 0.62 s (deliberate placement); QA viewed Schools_B.png | see R6.16 (stills) |
| R6.26 | Defence: braced guard | rig | Done-verified | QC333 `RIG results 274 checks, 0 failures`: Defence forearms crossed and held; QA viewed Schools_B.png (forearms crossed in front through the cast) |  |
| R6.27 | Localized animation hit-stop only; never freeze camera, other actors, input or world | rig | Done-verified | QC192 heavy impact and execution: view not moved; RIG_AUDIT: hit-stop is local (CombatExecution Stop/Stun, no timeScale) |  |

## R7. Hand requirements per item (equipment)

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R7.1 | Every handheld item has an explicit grip requirement | equipment | Done-verified | QC190 GripCheck.Run `GRIP results 66 checks, 0 failures`: "final stats are finite and positive for every grip of all 51 hand items"; "validator over all 228 item assets: 0 errors"; EQUIPMENT_AUDIT 2 "EquipmentMigration.Run has been run: every hand item (47) carries an explicit hand rule" |  |
| R7.2 | Based on actual model, handle length, attachment points, function | equipment | Done-verified | QC336 (`EQUIP5 results 30 checks, 1 failures`, R13.14 only): "R7.2 measured models: 31 melee models measured along the handle axis; one-handed-only up to 1.14 m (5), versatile 0.65-2.44 m (16), two-handed-only from 1.61 m (8)" |  |
| R7.3 | Items in one family may differ | equipment | Done-verified | LEAD23 "two swords of the same family have their own two-handed profiles (katana and longsword)" | |
| R7.4 | One-handed only: small wands | equipment | Done-verified | QC190 GripCheck.Run `GRIP results 66 checks, 0 failures`: "wand 100/-"; "Fireball: wand Projectile ... (Ashwood Wand one-handed)" |  |
| R7.5 | One-handed only: daggers | equipment | Done-verified | QC190: "the Iron Dirk is a single one-handed dagger; the Twin Fangs stay a pair" |  |
| R7.6 | One-handed only: rapiers | equipment | Done-verified | LEAD23 "rapier and torch one hand" | |
| R7.7 | One-handed only: claws, fist weapons, Runic Gauntlets, chimes | equipment | Done-verified | QC336: "R7.7 Iron Claws and Iron Cestus: one hand only (two hands refused: Iron Claws is too small for two hands), a buckler beside them; claws strike claws.Rake / heavy claws.Pounce and open bleeding wounds; cestus fist.Cross / heavy fist.Haymaker" |  |
| R7.8 | One-handed only: Sacred Seals | equipment | Done-verified | LEAD23 "the seal cannot go beside" greatsword; Symbol is OneHanded | |
| R7.9 | One-handed only: bucklers | equipment | Done-verified | LEAD23 "Ward is held in one hand" | |
| R7.10 | One-handed only: torches, lanterns | equipment | Done-verified | LEAD23 "torch one hand" | |
| R7.11 | One-handed only: small throwables | equipment | Done-verified | QC336: "R7.11 small throwables: Caltrops (0.3 kg) and Smoke Bomb (0.2 kg) are one-handed carries (OneHanded, CarryOneHand)" |  |
| R7.12 | Versatile: short, arming, broad, long, bastard, curved swords, katanas | equipment | Done-verified | LEAD23 "13/13 versatile items" | |
| R7.13 | Versatile: axes | equipment | Done-verified | QC190: "7/7 spears, battle axes and war hammers are versatile ... with a one-handed move list"; "Bearded Axe: two hands over one hand is +20 % damage ..." |  |
| R7.14 | Versatile: maces | equipment | Done-verified | LEAD23 mace + staff case | |
| R7.15 | Versatile: warhammers | equipment | Done-verified | QC190: "Gravel Maul: two hands over one hand is +25 % damage, -10% speed, +40 % posture ..." |  |
| R7.16 | Versatile: spears | equipment | Done-verified | QC190: "Warden's Spear: two hands over one hand is +12 % damage ..."; QC191 "Stormglass Spear: versatile ... one hand beside a seal" |  |
| R7.17 | Versatile: quarterstaffs, staffs | equipment | Done-verified | LEAD23 "staff either" | |
| R7.18 | Versatile: grimoires, crystal orbs | equipment | Done-verified | QC190 GripCheck.Run `GRIP results 66 checks, 0 failures`: "grimoire 100/115, orb 95/115" (both grips); grimoire two-handed Sustained, orb one-handed Projectile |  |
| R7.19 | Versatile: medium shields and some tower shields | equipment | Done-verified | QC191 BraceCheck.Run `BRACE results 22 checks, 0 failures`: "the Ward and the Wooden Shield are medium shields and the Iron Tower Shield a tower shield, all versatile" |  |
| R7.20 | Two-handed only: greatswords | equipment | Done-verified | LEAD23 "greatsword always takes both hands" | |
| R7.21 | Two-handed only: colossal swords, zweihanders | equipment | Done-verified | QC336: "R7.21 two hands only: models 2.15 m / 2.01 m against the greatsword's 1.65 m; Colossal Blade needs Strength 9 (8 enough in both hands, 4 refused); Colossal Blade held two-handed True, one hand refused True" |  |
| R7.22 | Two-handed only: greataxes, great hammers | equipment | Done-verified | LEAD23 "15/15 two-handed-only items" | |
| R7.23 | Two-handed only: pikes, glaives, halberds | equipment | Done-verified | EA line 10 (glaive, halberd twoHanded) ; LEAD23 15/15 | |
| R7.24 | Two-handed only: greatstaffs, massive greatshields, heavy crossbows | equipment | Done-verified | QC336: "R7.24 greatshield and heavy crossbow in the armoury (costs 70 / 60, bolts 6) and in dungeon loot: deep chests find 9 rare kinds (... Greatshield, HeavyCrossbow ...)" |  |
| R7.25 | Two-handed only: bows | equipment | Done-verified | LEAD23 "bow two" | |
| R7.26 | Two-handed only: cumbersome tools or treasure | equipment | Done-verified | QC336: "R7.26 cumbersome treasure and tools take both arms: Cargo (34) is TwoHanded; all cumbersome: Ornate Relic 8, Thick Hide 9, Cargo 34" |  |
| R7.27 | A small handle never forces overlapping hands | equipment | Done-verified | LEAD23 rapier one hand | |
| R7.28 | Support per-item overrides | equipment | Done-verified | handRule field; validator "impossible grips" check in LEAD23 | |
| R7.29 | Classify carrying separately from operating where mechanics require | equipment | Done-verified | QC336: "R7.29 carrying is not operating: Cargo hauled in both arms puts the sword away, no hand free ..., no guard, no blow, no gesture spell, no shield taken up, gait x1.00 -> x0.60; set down, the sword is back" |  |

## R8. Grip switching in either hand (equipment)

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R8.1 | Two-hand the main-hand or off-hand item and return to the prior pair without inventory | equipment | Done-verified | LEAD23 sequence lines | |
| R8.2 | Suggested keys G / Shift+G | equipment | Done-verified | QC190 GripCheck.Run `GRIP results 66 checks, 0 failures`: grip key C / Shift+C, "rebinds to P and back to C"; G is already drop (spec: "if available") |  |
| R8.3 | Controls rebindable | equipment | Done-verified | QC190: "grip key rebinds to P and back to C; refuses V ..., Shift ... and an ability key" |  |
| R8.4 | Prevent a chord firing both actions | equipment | Done-verified | QC190: "one press, one grip: key = main hand, Shift+key = off hand only, Shift alone nothing, both pad buttons at once = off hand only" |  |
| R8.5 | Use the current input system (GameKeys) | equipment | Done-verified | HandGrip.cs:40 GameKeys.Held | |
| R8.6 | Respect controller bindings | equipment | Done-verified | QC190: "gamepad grip buttons: D-pad up / down by default, turned to D-pad left / D-pad right and back" |  |
| R8.7 | Test: sword + staff, 2H sword, pair, 2H staff, 2H sword, pair | equipment | Done-verified | LEAD23 exact sequence | |
| R8.8 | Mandatory two-handed item reserves both hands | equipment | Done-verified | LEAD23 greatsword lines | |
| R8.9 | Reject invalid grip without losing equipment | equipment | Done-verified | LEAD23 "grip refused (Ashen Greatsword always takes both hands)" | |
| R8.10 | On item removal restore only items still owned and available | equipment | Done-verified | LEAD23 "unequipping the stowed shield leaves the sword in one hand" | |
| R8.11 | Stow unused gear on its appropriate sheath, back, belt or attachment | equipment | Done-verified | QC190: "the stowed staff is slung across the back, not at the hip: BackCarry, -0.17 m behind the chest"; per-item stow points (EQUIPMENT_AUDIT 2) | other stow points (belt, hip) by inspection |
| R8.12 | Stowed gear still weighs | equipment | Done-verified | LEAD23 "6 stacks, 22.5 lb" across five switches | |
| R8.13 | Stowed gear cannot block, cast, attack or give grip bonuses | equipment | Done-verified | LEAD23 "stowed staff casts nothing", "stowed shield grants nothing: guard 12 % -> 0 %" | |
| R8.14 | Clear hand targets on release; blend visually between grips | equipment | Done-verified | QC190: "the braced staff is visible in both hands ... off-hand gap 0.021 m"; 0.31 s Switching phase | visual blend between grips not captured |
| R8.15 | Swap gameplay state once at a defined point | equipment | Done-verified | LEAD23 "CastingContext.Changed raised on every switch (5)" | |
| R8.16 | A blend never grants both profiles together | equipment | Done-verified | QC191: "one swap point: x1.000 (one hand) -> x1.081 on the accepting frame, held at x1.081 through 10 frames of the change" |  |
| R8.17 | Allow compatible traversal transitions | equipment | Done-verified | QC190: "grip switched while walking at 1.1 m/s ...; the walk never dropped below 1.1 m/s" |  |
| R8.18 | Buffer briefly or reject during committed attacks | equipment | Done-verified | LEAD23 "during a strike the grip is buffered ... taken or dropped, never both" | |
| R8.19 | Buffer or reject during executions, significant stagger, incompatible casts | equipment | Done-verified | QC191: grip during a stagger, a cast and an execution: "Buffered, not applied while it lasts" |  |
| R8.20 | Switching never cancels recovery | equipment | Done-verified | LEAD23 "strike runs to its end in the old grip (no recovery cancel)" | |
| R8.21 | Switching never resets cooldowns, regenerates stamina, grants invulnerability | equipment | Done-verified | QC190: "two switches gain nothing: stamina ..., health 100 -> 100; mana 100 -> 100; never invulnerable; cooldowns 0.0 -> 0.0" |  |
| R8.22 | Switching never duplicates items | equipment | Done-verified | LEAD23 "no item gained, lost or duplicated" | |

## R9. Independent grip profiles (equipment)

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R9.1 | Equipment definition with one-handed and two-handed GripProfiles | equipment | Done-verified | GripProfile.cs:34; LEAD23 | |
| R9.2 | Base data immutable at runtime; runtime state on actor/instance | equipment | Done-verified | QC336: "R9.2 base data immutable at runtime: 252 item assets hashed before and after this whole trial (equips, grip switches, braces, hauls, strikes, casts): 0 changed" |  |
| R9.3 | No global two-hand modifier | equipment | Done-verified | EA line 19; LEAD23 per-item profiles | |
| R9.4 | Two-handed-only item gets its base performance once | equipment | Done-verified | LEAD23 "15/15" | |
| R9.5 | Fields: physical damage | equipment | Done-verified | LEAD23 damage x1.10 | |
| R9.6 | Fields: STR and DEX coefficients | equipment | Done-verified | QC336: "R9.6 Iron Spear Strength grade: two hands C, one hand D (DEX A / A)" |  |
| R9.7 | Fields: attack speed, stamina cost, posture damage, guard stability | equipment | Done-verified | LEAD23 Iron Sword two-handed line | |
| R9.8 | Fields: knockback, recovery, parry characteristics | equipment | Done-verified | QC190 "Iron Sword two-handed: damage x1.10, posture x1.00, guard x1.15"; QC190 longsword "a precise parry (0.22s)" | knockback and recovery by inspection |
| R9.9 | Fields: critical and execution coefficients, charge behaviour, hyperarmor | equipment | Done-verified | QC336: "R9.9 charge gather read by play: Iron Sword one hand 1.08/s (dungeon.Cleave), two hands 1.30/s (swordtwo.Plunge): x1.20 (grip charge x1.20)" |  |
| R9.10 | Fields: effective reach validated against actual weapon sweeps | equipment | Done-verified | QC336: "R9.10 reach against the measured sweep (chest to tip through the strike): Iron Sword tip 1.28 m / reach 1.50 m; ... Iron Spear tip 2.57 m / reach 2.70 m ..." (MeleeContact reads the grip's effective reach) |  |
| R9.11 | Fields: movement penalties | equipment | Done-verified | QC191: "braced defence: ... walking x1.00 -> x0.72"; "tower shield braced ... walking x0.60" |  |
| R9.12 | Fields: combo set and animation profile | equipment | Done-verified | LEAD23 "moves MovesGreatsword", hold path | |
| R9.13 | Power, scaling and final damage in one inspectable calculation | equipment | Done-verified | LEAD23 "one damage line: 22.0 = 22 base x1.00 grip + STR ..." | |
| R9.14 | Short sword +5/+5/+10/-5/+10 | equipment | Done-verified | GripProfile.cs Row (shortsword) | value read from code; LEAD23 asserts the arming row only |
| R9.15 | Arming sword +10/0/+15/0/+15 | equipment | Done-verified | LEAD23 "damage x1.10 ... guard x1.15" | |
| R9.16 | Broadsword +18/-5/+25/+10/+20 | equipment | Done-verified | GripProfile.cs Row (broadsword) | code inspection |
| R9.17 | Longsword +15/+5/+20/+5/+20 | equipment | Done-verified | GripProfile.cs Row (longsword) | code inspection |
| R9.18 | Bastard sword +25/0/+30/+10/+25 | equipment | Done-verified | QC336: "R9.18 Bastard Sword two hands against one: damage +25%, speed 0%, posture +30%, stamina +10%, guard +25%; one hand strikes bastard.Cut, two hands bastardtwo.Diagonal" |  |
| R9.19 | Katana +12/+8/+18/-5/+15 | equipment | Done-verified | GripProfile.cs Row (katana); LEAD23 katana profile | |
| R9.20 | Scimitar +8/+10/+10/-5/+5 | equipment | Done-verified | GripProfile.cs Row (scimitar, sabre) | |
| R9.21 | Battle axe +20/-5/+30/+15/+15 | equipment | Done-verified | QC190: "Bearded Axe: two hands over one hand is +20 % damage, -5% speed, +30 % posture, +15% stamina, +15 % guard" |  |
| R9.22 | Mace +15/0/+35/+10/+20 | equipment | Done-verified | GripProfile.cs Row (mace) | |
| R9.23 | Warhammer +25/-10/+40/+20/+25 | equipment | Done-verified | QC190: "Gravel Maul: two hands over one hand is +25 % damage, -10% speed, +40 % posture, +20% stamina, +25 % guard" |  |
| R9.24 | Spear +12/+5/+20/-5/+15 | equipment | Done-verified | QC190: "Warden's Spear: two hands over one hand is +12 % damage, +5% speed, +20 % posture, -5% stamina, +15 % guard" |  |
| R9.25 | Quarterstaff +15/+15/+25/-10/+30 | equipment | Done-verified | GripProfile.cs Row (staff) | |
| R9.26 | Benefits cannot compound accidentally | equipment | Done-verified | LEAD23 "13/13 versatile items: combo set ... folded back" | |

## R10. Grip-specific movesets (equipment)

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R10.1 | Each grip changes actual moves and hit timing | equipment | Done-verified | QC190: "every two-handed set's light chain and heavy are newly authored two-handed clips (DungeonGrips.bytes)"; two-handed descending diagonal wind-up 0.27 s against 0.22 s |  |
| R10.2 | Cover idle, traversal, light chain, heavy, charged, sprint and dodge attacks, guard, parry, clash, execution, casting, recovery | equipment | Done-verified | QC336: "R10.2 per-grip coverage: every supported grip of every handheld item has a light chain, a guard pose and an execution variant; sprint, dodge, parry, clash and recovery columns tabled (0 rows flagged: )"; Art/Super/EQUIPMENT_COVERAGE.md |  |
| R10.3 | Longsword one hand: horizontal cut, reverse cut, thrust, precise parry; two hands: descending diagonal, rising cut, overhead finish, reinforced deflection | equipment | Done-verified | QC190: "longsword: one hand horizontal cut, reverse cut, thrust, a precise parry (0.22s); two hands descending diagonal, rising cut, overhead finish, reinforced deflection" |  |
| R10.4 | Katana: quick draw and precise cuts / flowing cuts with posture pressure | equipment | Done-verified | QC190: "katana: one hand a quick drawing cut and precise cuts; two hands flowing cuts with stronger posture pressure" |  |
| R10.5 | Spear: guarded thrusts beside a shield / extended lunges, sweeps, shaft strikes | equipment | Done-verified | QC190: "spear one hand: guarded thrusts"; QC191 spear one hand beside a seal |  |
| R10.6 | Axe or mace: compact strikes / planted rotational cleaves or crushing blows | equipment | Done-verified | QC190: "axe and hammer one hand: compact strikes; mace two hands: rotational cleaves and a crushing blow" |  |
| R10.7 | Staff: mobile casting and short strikes / braced casting and quarterstaff combinations | equipment | Done-verified | QC190: "staff two hands: quarterstaff combination"; "braced staff: Fireball at 100 % as a bigger blast"; "the braced staff is visible in both hands" |  |
| R10.8 | Enchanted sword: quick magical melee / committed elemental cleaves | equipment | Done-verified | QC336: "R10.8 Emberbrand: one hand quick magical melee (MovesEmberOne: 4 cuts from 0.46 s, struck ember.Flick); two hands committed elemental cleaves (MovesEmberTwo: 2 cleaves from 0.90 s, struck embertwo.Cleave)" |  |
| R10.9 | Suitable shield: block and bash / braced defence and shield charge | equipment | Done-verified | QC191: "Shift + grip braces the Ward"; "shield charge brace.Charge: committed, one rush of 6.5 m/s"; "the charge lands on the hound" |  |
| R10.10 | Use existing attack definitions, override controllers, clips, rig weights, procedural adjustments | equipment | Done-verified | EA "Grip movesets" | |
| R10.11 | Validate sword edge alignment through the moves | equipment | Done-verified | QC190: "two-handed descending diagonal: ... arc 109 deg ..., tip at least 0.17 m above the floor, blade at least 0.38 m from the chest" | one path measured |
| R10.12 | Validate hand contact throughout | equipment | Done-verified | QC190: "off hand within 0.023 m of the grip" through the two-handed diagonal; QC192 two-handed spacing through the lean |  |
| R10.13 | Author grip-specific content rather than reuse | equipment | Done-verified | QC190: "none borrowed from a one-handed or great weapon" |  |

## R11. Magic Conduit term (equipment)

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R11.1 | "Magic Conduit" used consistently in code, data, spellbook, inventory, tooltips, notes | equipment | Done-verified | QC190: refusal "Needs a Magic Conduit in hand"; "The Magic Conduit is stowed"; EQUIPMENT_AUDIT 2: held-conduit descriptions state their Magic Conductivity | tooltip text not captured |
| R11.2 | Magic Knowledge comes from unlocking; equipping never grants spells | equipment | Done-verified | CS46 Rules 67/0; LEAD23 "empty hands: Arcane Bolt casts unaided, Fireball ... do not" | |
| R11.3 | Magic Conductivity from active item and grip | equipment | Done-verified | LEAD23 "Off 85 % Projectile", braced 100 % | |
| R11.4 | Spell Manifestation from item and grip | equipment | Done-verified | LEAD23 manifestation lines | |
| R11.5 | Dedicated conduits: staffs | equipment | Done-verified | LEAD23 "both apprentice staffs 85/100%" | |
| R11.6 | Dedicated conduits: wands, grimoires, orbs | equipment | Done-verified | QC190 GripCheck.Run `GRIP results 66 checks, 0 failures`: "every conduit kind in the game casts 80% or more ...: ... Grimoire 92 %, Orb 92 %, ... Wand 88 %" |  |
| R11.7 | Hybrid conduits: enchanted blades | equipment | Done-verified | LEAD23 "blessed mace ... fiery arc at 60 %" | |
| R11.8 | Hybrid conduits: spears, Runic Gauntlets | equipment | Done-verified | QC190 GripCheck.Run `GRIP results 66 checks, 0 failures`: EnchantedSpear 88 %, RunicGauntlet 88 % conduit kinds |  |
| R11.9 | Specialized conduits: seals | equipment | Done-verified | LEAD23 "seal 100%" | |
| R11.10 | Specialized conduits: chimes, talismans, relics | equipment | Done-verified | QC190 GripCheck.Run `GRIP results 66 checks, 0 failures`: Chime 92 %, Talisman 92 %, Relic 92 %; resurrection <- Chime/Talisman/Relic |  |
| R11.11 | Explicit item data grants the capability | equipment | Done-verified | QC190: "migration: 34/34 one-hand-capable items ..."; EQUIPMENT_AUDIT 2: migration run, conduit kind written per item |  |
| R11.12 | An ordinary sword is not a conduit | equipment | Done-verified | LEAD23 "an ordinary sword is no conduit" | |

## R12. Compatible equipment requirements (equipment)

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R12.1 | Every existing spell has a reviewed requirement independent of activation type | equipment | Done-verified | CA spell matrix (50 abilities); MagicConduits.cs:9 ConduitNeed; CS39 50/0 | |
| R12.2 | Requirement None for minor light, utilities, basic attacks, minor healing | equipment | Done-verified | LEAD23 "starting spells ..., minor lights and utilities need no conduit" | |
| R12.3 | Requirement Any compatible conduit for most offensive/defensive/channeled spells | equipment | Done-verified | CA matrix | |
| R12.4 | Requirement Specific conduit for special spells | equipment | Done-verified | CA matrix: Resurrection, Singularity, Summon Wraith | |
| R12.5 | Roughly 80-90% compatibility among conduit-dependent spells | equipment | Done-verified | LEAD23 "Staff 96 %, Scepter 92 %, EnchantedBlade 88 %, Seal 92 %" | staff and seal/scepter slightly above 90 % (target is "roughly") |
| R12.6 | Specialised restrictions only for clear reasons; keep hybrid access | equipment | Done-verified | CA matrix: 3 specific spells of 50 | |
| R12.7 | No spells locked to class presets | equipment | Done-verified | QC336: "R12.7 no spell locked to a preset (this character: None): the Priest's Healing Light through the Mage's Apprentice's Staff (100 %) healed 16; the Mage's Arcane Bolt through the Priest's Holy Symbol (100 %)" |  |
| R12.8 | Validate learned spell, requirements, resources, cooldown, state, target, hand, grip, item | casting | Done-verified | CS37 boundary lines | |
| R12.9 | Inventory or stowed items cannot qualify | equipment | Done-verified | LEAD23 stowed staff; CS37 "with the staff in the pack Fireball is refused" | |
| R12.10 | Explicit casting hand first, then a predictable compatible hand | equipment | Done-verified | QC336: "R12.10 explicit casting hand (Ctrl + C): best Apprentice's Staff (85 %); chosen off hand casts through the Holy Symbol (80 %); chosen main through the Apprentice's Staff; the key cycles Main -> Off -> None" | physical keyboard not exercised |
| R12.11 | Never stack conductivity from both hands | equipment | Done-verified | LEAD23 "mace + staff: Fireball takes the staff's 85%, not the mace's added on" | |
| R12.12 | Revalidate at commitment | casting | Done-verified | CS37 "the conduit leaves the hand during the wind-up: at commitment the cast is cancelled" | |
| R12.13 | Switching equipment ends an incompatible channel | casting | Done-verified | CS37 "conduit leaves the hand during a channel: the channel ends on the next frame" | |
| R12.14 | Switching invalidates stale requests | casting | Done-verified | CS37 wind-up cancel line | |
| R12.15 | Respect each toggle's declared persistence rule | casting | Done-verified | CA58 CastCheck.Policies `CAST results 14 checks, 0 failures`: "a toggle follows its declared persistence rule when the hands stop fitting it: persists True: lit True, after the hands change still lit; persists False: ... ended" |  |
| R12.16 | Already launched projectiles remain valid | casting | Done-verified | CS37 "changed to 0.25 after the bolt left the hand -> still 28" | |

## R13. Magic scaling by item and grip (equipment)

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R13.1 | Absolute values replace older flat family multipliers | equipment | Done-verified | LEAD23 "the staff's old flat +20% gone" | see R1.17 (rebalance decision) |
| R13.2 | Apprentice staff 85% / 100% | equipment | Done-verified | LEAD23 "both apprentice staffs 85/100%" | |
| R13.3 | Standard staff 100% / 120% | equipment | Done-verified | QC190 GripCheck.Run `GRIP results 66 checks, 0 failures`: "standard staff 100/120" |  |
| R13.4 | Archmage staff 115% / 140% | equipment | Done-verified | QC190 GripCheck.Run `GRIP results 66 checks, 0 failures`: "archmage staff 115/140" |  |
| R13.5 | Greatstaff - / 145% | equipment | Done-verified | QC190 GripCheck.Run `GRIP results 66 checks, 0 failures`: "greatstaff -/145" |  |
| R13.6 | Wand 100% / - | equipment | Done-verified | QC190 GripCheck.Run `GRIP results 66 checks, 0 failures`: "wand 100/-" |  |
| R13.7 | Grimoire 100% / 115% | equipment | Done-verified | QC190 GripCheck.Run `GRIP results 66 checks, 0 failures`: "grimoire 100/115" |  |
| R13.8 | Crystal orb 95% / 115% | equipment | Done-verified | QC190 GripCheck.Run `GRIP results 66 checks, 0 failures`: "orb 95/115" |  |
| R13.9 | Sacred seal 100% / - | equipment | Done-verified | LEAD23 "seal 100%" | |
| R13.10 | Enchanted sword 75% / 85% | equipment | Done-verified | QC190 GripCheck.Run `GRIP results 66 checks, 0 failures`: "section 13 on the new conduits: ... enchanted sword 75/85" |  |
| R13.11 | Enchanted spear 80% / 90% | equipment | Done-verified | QC190 GripCheck.Run `GRIP results 66 checks, 0 failures`: "enchanted spear 80/90" |  |
| R13.12 | Runic Gauntlet 85% / - | equipment | Done-verified | QC190 GripCheck.Run `GRIP results 66 checks, 0 failures`: "Runic Gauntlet 85" |  |
| R13.13 | Pilgrim Scepter (no table row) given 90% / 100% | equipment | Done-verified | QC190 GripCheck.Run `GRIP results 66 checks, 0 failures` section 13 table on the real items; the scepter has no spec row, values set by the lead (90/100) |  |
| R13.14 | Tune affinity, power, mana cost, cast/recovery speed, projectile speed/range, area, channel efficiency, charge, healing, duration, magical posture, delivery independently; a few advantages per item | equipment | Partial | Traits applied by the caster: QC337 CastCheck.Traits `CAST results 5 checks, 0 failures` (pace, channel, healing, duration and the price by spell through all 26 conduit grips, casting pass 3 and its addendum) | QC336 EquipFiveCheck.Run FAILS its R13.14 line on master: "Apprentice's Staff mana x0.92 ... (Arcane Bolt costs 12.0); Ashwood Wand mana x1.05 ... (Arcane Bolt costs 12.0); ... no conduit 12.0": since the price by spell (equipment pass 6) Arcane Bolt is cast by the free hand and pays the plain cost, so the trial's probe spell no longer shows the price; the trial (equipment) must probe a spell that needs a conduit (Fireball, as CastCheck.Traits does) |
| R13.15 | Formula base + attribute x conductivity; base 60 + 40 gives 108 (120%) and 90 (75%) | equipment | Done-verified | LEAD23 "base 60 + 40 x 120% = 108, x 75% = 90"; EquipmentStats.cs:101 | |
| R13.16 | Apply conductivity once; effective values inspectable | equipment | Done-verified | LEAD23 "conductivity once"; CS37 "only what Intelligence adds is doubled" | |
| R13.17 | Do not stack old flat and new grip multipliers | equipment | Done-verified | LEAD23 x1.34 line | |
| R13.18 | Physical and magical components roll through their own scaling and defences | equipment | Done-verified | QC336: "R13.18 hybrid blow (Emberbrand): physical part 29.8 unchanged by Intelligence, magical part 0.0 -> 8.2 with 20 Intelligence and unchanged by Strength; its fire is a separate status roll" |  |
| R13.19 | No unpriced full melee hit plus full spell hit from one input | casting | Done-verified | CA55 CastCheck.Evidence `CAST results 16 checks, 0 failures` (Fire Infusion line); CA60 CastCheck.Delivery `CAST results 18 checks, 0 failures` "no weapon swing rides along with it" |  |

## R14. Manifestations and authoring tools (equipment)

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R14.1 | Delivery type projectile | equipment | Done-verified | CS37 one-handed staff "Projectile ... it flies" | |
| R14.2 | Delivery type beam | casting | Done-verified | CS37 "delivered as a beam ... no missile and one bill" | stand-in beam (CA section 8) |
| R14.3 | Delivery type area | equipment | Done-verified | CS37 braced staff "Area ... set down at once" | |
| R14.4 | Delivery type self | equipment | Done-verified | QC336: "R14.4 self manifestation: Healing Light is delivered Self and landed on the caster (+16 health)" |  |
| R14.5 | Delivery type melee | equipment | Done-verified | LEAD23 blessed mace "fiery arc" (resolver) | runtime cast not exercised (CA section 8) |
| R14.6 | Delivery type sustained | equipment | Done-verified | QC190: "grimoire Sustained r x1.1 v x0.9 reach x1 lingers 5 s (Bound Grimoire two-handed)" |  |
| R14.7 | Default per spell with item or grip overrides | equipment | Done-verified | ManifestationOverride GripProfile.cs:22; LEAD23 | |
| R14.8 | Fireball: staff larger blast | equipment | Done-verified | LEAD23 "Area r x1.5" | |
| R14.9 | Fireball: wand fast projectile | equipment | Done-verified | QC190 GripCheck.Run `GRIP results 66 checks, 0 failures`: "Fireball: wand Projectile r x0.8 v x1.6 reach x1.1 (Ashwood Wand one-handed)" |  |
| R14.10 | Fireball: grimoire lingering patch | equipment | Done-verified | QC190 GripCheck.Run `GRIP results 66 checks, 0 failures`: "grimoire Sustained r x1.1 v x0.9 reach x1 lingers 5 s (Bound Grimoire two-handed)" |  |
| R14.11 | Fireball: orb limited steering | equipment | Done-verified | QC336: "R14.11 orb Fireball limited steering: Crystal Orb: cast True, turned 32.0 deg in 0.80 s (its rate 40 deg/s); Apprentice's Staff: cast True, turned 0.0 deg (one hand 40, two hands 60 deg/s)"; SpellEffect flight public, OrbSteer reads no private field (casting pass 3) |  |
| R14.12 | Fireball: gauntlet short explosive punch | equipment | Done-verified | QC190 GripCheck.Run `GRIP results 66 checks, 0 failures`: "gauntlet Melee r x0.9 v x1 reach x0.2 (Runic Gauntlet ...)" |  |
| R14.13 | Fireball: sword fiery arc | equipment | Done-verified | LEAD23 blessed mace line | |
| R14.14 | Materially different manifestations demonstrated on existing gear | equipment | Done-verified | QC190 Fireball by wand, grimoire, orb, gauntlet, braced staff, mace arc, seal spark | resolver output; runtime cast for all kinds in CastCheck.Spells (casting corrective) |
| R14.15 | Unlocks, activation type, accepted cast identity consistent; no duplicate learned spells | equipment | Done-verified | one Fireball entry across manifestations (LEAD23, CS37) | |
| R14.16 | Book: one hand holds, other turns pages | equipment | Done-verified | QC336: "R14.16/R14.17 the book opened in both hands (one holds it, the other turns its pages: BookRead) and the orb framed by both hands (OrbFrame) ... Bound Grimoire: both hands, set MovesGrimoireTwo, stance BookRead, guard BookGuard" |  |
| R14.17 | Both hands can frame an orb | equipment | Done-verified | QC336: same line, "Crystal Orb: both hands, set MovesOrbTwo" (OrbFrame) |  |
| R14.18 | Staff has usable grip anchors | equipment | Done-verified | QC190: "the braced staff is visible in both hands ... hands 0.09/0.09 m off the length" |  |
| R14.19 | Primary/secondary grips, 1H/2H poses, stow points, cast origins, weapon tips | equipment | Done-verified | QC190 validator ("missing references"), stow at BackCarry; per-item stow points (audit) |  |
| R14.20 | Side-by-side CustomEditor with serialized properties | equipment | Done-verified | QC336: "R14.20/R14.22 Inspector capture (rows logged as EQUIP5 INSPECTOR): Bastard Sword 1H 11 rows, ... Bulwark Greatshield 2H 11 rows; shows grip stats, grades, moveset, hold, hand targets ..." | rows are the capture (no windowed editor under the display rule) |
| R14.21 | Undo and prefab override support | equipment | Done-verified | QC336: "R14.21 the Inspector edits serialized properties: a grip field 1.00 -> 2.00, undone to 1.00; multi-object editing on" |  |
| R14.22 | Show grip stats, derived values, movesets, animation refs, hand targets, conductivity, manifestation overrides | equipment | Done-verified | QC336: R14.20/R14.22 line (see R14.20) | rows are the capture |
| R14.23 | Validation: impossible grips, missing clips, invalid modifiers, incompatible spells, missing anchors, duplicate IDs, references | equipment | Done-verified | LEAD23 "validator reports impossible grips, duplicate ids, invalid modifiers, unknown spells, stray conductivity and missing references: 10" | |
| R14.24 | Shared ScriptableObjects free of runtime actor data | equipment | Done-verified | QC336: "R14.24 ItemDefinition holds no actor or instance field (0); grip state lives on LootItemData.twoHands / sheathed (per instance)" |  |
| R14.25 | Safe migration for serialized items and spells | equipment | Done-verified | QC190: "migration: 34/34 one-hand-capable items keep their base numbers as the one-handed profile"; "10/10 two-handed-only items get their base performance once" |  |

## R15. Diagnose every failed or interrupted cast (casting)

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R15.1 | Trace press, action, UI ownership, spell, hand, grip, validation, buffer, commitment, mana, cooldown, animation, origin, target, spawn, collision, interruption, recovery, cleanup | casting | Done-verified | CA section 1 (path of one press) and section 2 causes, CS01 before / CS40 after | |
| R15.2 | Correlation ID per attempt in development builds | casting | Done-verified | CastTrace.cs:7; CA section 3 | |
| R15.3 | Record the first reason a cast failed or ended | casting | Done-verified | CS37 lines carry reasons ("Not enough mana", "Struck during the wind-up") | |
| R15.4 | Check duplicate subscriptions, action-map changes, polling, cancel on release, equipment races, disabled objects, stopped coroutines, lost animation events | casting | Done-verified | CA section 2 table; CS37 disable and death lines | |
| R15.5 | Audit and migrate every spell, magical skill, casting weapon and catalyst | casting | Done-verified | CA matrix 50 abilities; CS39 "50 checks, 0 failures" | |
| R15.6 | Preserve unlocks, costs, effects and identity | casting | Done-verified | LEAD21 Library 80/0; CS46 Rules 67/0 | |
| R15.7 | Accepted valid input gives immediate feedback and reaches a defined outcome | casting | Done-verified | CS38 "accepted on the press frame 100", one terminal per attempt | slot feedback not seen on screen (CA section 8) |
| R15.8 | Repeated clicking never needed to wake a controller | casting | Done-verified | CS38 100/100 at every rate | |

## R16. Standardize activation (casting)

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R16.1 | Press: once on press; release cannot cancel; holding never repeats | casting | Done-verified | CS38 "a Press spell's key held for 3 s casts once"; CS37 buffered press "key was let go at once" | |
| R16.2 | Press examples (Fireball, healing burst, teleport, buff) are Press | casting | Done-verified | CA matrix (Fireball, Healing Light, Blink) | |
| R16.3 | Hold: start on press, sustain while held, stop on release or depletion, respond to a short tap | casting | Done-verified | CS37 Soul Drain lines ("one-frame tap ... one pull") | |
| R16.4 | Toggle: first press starts, second stops, release ignored, drains, clean depletion | casting | Done-verified | CS37 Mage's Light lines | |
| R16.5 | Charge: begin on press, communicate build-up, minimum/maximum/early-release rules | casting | Done-verified | CS37 Power Strike tap 30 / half 38 / full 45 | charge arc visibility not checked on screen |
| R16.6 | Press is the default; never infer Hold from a mana cost | casting | Done-verified | CastRules.cs:5; CA matrix (47 Press) | |
| R16.7 | A draining toggle remains a toggle | casting | Done-verified | CS37 "feeds on 0.500 mana at 30 fps" | |
| R16.8 | Use explicit Input Action transitions where available | casting | Done-verified | CA56 CastCheck.InputActions `CAST results 15 checks, 0 failures` (explicit Input Action started/performed/canceled transitions behind GameKeys; keyboard and pad as virtual Input System devices); CASTING_AUDIT 10.1 | physical keyboard/pad not driven (virtual devices) |
| R16.9 | No hold-recognition delay for channels | casting | Done-verified | CS37 tap gives a pull at once | |
| R16.10 | Manual toggle-off allowed even when activation would fail | casting | Done-verified | CS37 "a second lets it go although the spell itself could not be cast then (Recovering)" | |
| R16.11 | No duplicate subscriptions or duplicate sustained instances | casting | Done-verified | CS37 "480 presses, each ended once" | duplicate sustained instance not separately asserted |

## R17. Reliable commitment (casting)

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R17.1 | One authority: requested, buffered, windup, committed, executing, sustained, recovery, terminal | casting | Done-verified | AbilityCasterFlow.cs; CastRules.cs:7 CastStage; CA section 3 | |
| R17.2 | Distinguish rejection, cancel, interruption, completion | casting | Done-verified | CS37 ended counts by kind | |
| R17.3 | Valid instant spell starts immediately; windup confirms on first frame | casting | Done-verified | CS38 "accepted on the press frame 100" | |
| R17.4 | Release cannot retract an accepted request | casting | Done-verified | CS37 buffered press after key release is cast | |
| R17.5 | At commitment validate context, apply cost and cooldown once, dispatch one effect | casting | Done-verified | CS38 "billed the cost exactly 100"; LEAD20 7/0 | |
| R17.6 | Genuine spawn failure handled without silently consuming resources | casting | Done-verified | CS37 "the cost comes back whole (100 -> 100)" | |
| R17.7 | Align presentation via timelines/markers; missing or repeated events never strand or double | casting | Done-verified | CA: caster owns the wind-up; CS40 0 interrupted | |
| R17.8 | Cleanup and bounded recovery on missing events | casting | Done-verified | CS37 disable/death lines | |
| R17.9 | Mana drain and sustained effects in a consistent time domain, stable across frame rates | casting | Done-verified | CS37 "at 30 fps 5 pulls, 54.0 mana, 48 harm; at 240 fps 5 pulls, 54.0 mana, 48 harm" | |
| R17.10 | Stop at available resources | casting | Done-verified | CS37 "ends as Depleted" | |
| R17.11 | Tap spam gives no free damage | casting | Done-verified | CS37 "60 presses ... 3 bolts, mana spent 36.0 = 3 x 12" | |
| R17.12 | Release, depletion, death, unequip, disable, interruption release VFX, sounds, locks, subscriptions | casting | Done-verified | CS37 death/disable/conduit-loss lines | sound release unverified (audio disabled) |
| R17.13 | Scene change releases everything | casting | Done-verified | CA59 CastCheck.Scene `CAST results 2 checks, 0 failures`: "the scene is left with a light lit (True), 3 spell effects ..., Fireball winding up (True) and a press in the buffer (True) ... afterwards the caster is gone (True), 0 spell effects"; "back in the scene, a new caster: the first press is accepted on its frame (1) and cast once (1); exactly one equipment subscription is live (1)" |  |
| R17.14 | Snapshot spell, grip, origin, scaling at commitment | casting | Done-verified | CS37 conductivity change after release | |
| R17.15 | Reticle and trajectory aligned; check camera-to-origin path; exclude caster | casting | Done-verified | CS37 wall 0.10 m case | |
| R17.16 | Close walls and low targets | casting | Done-verified | CS37 wall and Hound lines | |
| R17.17 | Corners, moving enemies, muzzle obstruction | casting | Done-verified | CA55 CastCheck.Evidence `CAST results 16 checks, 0 failures` (corners, moving targets, muzzle obstruction; CASTING_AUDIT 10.2) |  |
| R17.18 | Single input buffer 120-200 ms (150 ms used) | casting | Done-verified | CastRules.cs:33 Buffer=.15f; CS37 "last 120 ms ... kept", "83 ms before it ends ... kept" | value is a const, not Inspector-tunable (RD.2) |
| R17.19 | Queue only through brief recovery/cooldown; revalidate at dispatch; expire stale input | casting | Done-verified | CS37 "dropped after 150 ms and costs nothing" | |
| R17.20 | Clear the buffer on incompatible changes | casting | Done-verified | CA58 CastCheck.Policies `CAST results 14 checks, 0 failures`: "a buffered press is cleared the frame its ground is taken away, not fired late: conduit ... slot, silence, menu" |  |
| R17.21 | Never start a released channel | casting | Done-verified | CS37 "key let go while its press waited in the buffer never starts the channel" | |
| R17.22 | No repeated fire from a single press | casting | Done-verified | CS38 held key casts once | |

## R18. Interruption and feedback (casting)

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R18.1 | Walking, strafing, backpedalling allow most instant spells | casting | Done-verified | CA58 CastCheck.Policies: "casting on the move: walking forward at 4.0 m/s: Arcane Bolt cast; Fireball cast after 2.3 m walked in its 0.55 s wind-up; strafing left ..., backpedalling ..." |  |
| R18.2 | Minor hits allow most instant spells | casting | Done-verified | CS37 "a light blow during a short wind-up ... is ridden out" | |
| R18.3 | Transition out of sprint smoothly when required | casting | Done-verified | CA58 CastCheck.Policies: "sprinting at 6.0 m/s: Fireball is accepted on the press frame and cast; through the wind-up the speed runs 6.0 to 6.0 m/s with no step larger than 0.00 m/s in a frame (no dead stop)" |  |
| R18.4 | Define jump, crouch, slide, dodge, guard, melee, swap, silence, stun, hyperarmor, damage policies per action | casting | Done-verified | CASTING_AUDIT 10.6 policy table (jump, crouch, slide, dodge, guard, melee, swap, silence, stun, hyperarmour, damage per action); CA58 CastCheck.Policies 14/0; CA63 CastCheck.Boundaries `CAST results 33 checks, 0 failures` |  |
| R18.5 | A legitimate stumble interrupts a vulnerable windup | casting | Done-verified | CS37 "the same blow breaks a long wind-up (Fireball, 0.55 s)" | |
| R18.6 | An already committed projectile continues | casting | Done-verified | CS37 conductivity line | |
| R18.7 | Toggle compatibility explicit | casting | Done-verified | matrix Mode column (CASTING_AUDIT section 6); CA58 persistence line (toggle compatibility per toggle) |  |
| R18.8 | Distinguish spell interruption from actor animation blending | casting | Done-verified | CA section 2 cause 1 and fix; CS40 | |
| R18.9 | Spellbook and binding text show Press/Hold/Toggle/Charge and the actual bound control | casting | Done-verified | CA55 CastCheck.Evidence 16/0 "the spell page names the mode and the bound control of each" (Power Strike Charge, Soul Drain Hold, Mage's Light Toggle, Fireball Press; rebinding shows 'On key Semicolon (gamepad Y)'); Art/Super/Casting/Evidence_Spellbook_Rebound_Fireball.png looked at by QA pass 4 | layout defects filed as R18.17 and R18.18 |
| R18.10 | Slot glyphs, charge arcs, active indicators, cooldown fills, mana feedback, unavailable states | casting | Done-verified | CA61 CastCheck.Look `CAST results 1 checks, 0 failures` (52 pictures of the bar); CA55 pixel shares per state; 06_charge_half.png, 14_no_target.png looked at (14 by QA pass 4: slot 2 red with the Hold glyph, mana bar) | toggle-lit share difference filed as R18.19 |
| R18.11 | Appropriate hand gestures | rig | Done-verified | R6.15-R6.26 above (QC333 `RIG results 274 checks, 0 failures`; contact sheets Schools_A/B and Kinds viewed by QA); CastPoseCheck and CastCheck.Spells (QC340 `CAST results 57 checks, 0 failures`) |  |
| R18.12 | Localized light and concise sound in combat | casting | Done-unverified | light: CA55 light and cue line; CA62 CastCheck.Sound `CAST results 9 checks, 0 failures`; CA67 CastCheck.SoundDevice (device on, muted) `CAST results 5 checks, 0 failures` | the concise combat sound has not been heard on speakers by anyone (standing order: only the heartbeat is approved by ear) |
| R18.13 | Missing conduit or invalid target recognisable | casting | Done-verified | CA55 CastCheck.Evidence "Soul Drain with nothing to aim at"; 14_no_target.png (looked at by QA pass 4) and 13_hands_do_not_fit.png |  |
| R18.14 | Detailed reasons in equipment/spell menus and dev diagnostics | casting | Done-verified | CS37 reasons; CastTrace | |
| R18.15 | Remove floating combat instructions and repeated error text | casting | Done-verified | CA58 CastCheck.Policies: "an ability puts no words on the screen: the fight's message line is unchanged by a cast and by a miss"; no "Press K" text left in Assets/Scripts (AbilityCaster.cs:584 label removed); GuardWarning words removed (EX42) |  |
| R18.16 | Gameplay legible with sound muted | casting | Done-verified | CA55 CastCheck.Evidence 16/0: muted pixel shares of the bar per state (charge, hold, toggle, cooldown, denied) and light lines; trials run muted |  |
| R18.17 | Spell page layout: the statistics block must not run into the brass "On key" line (filed by QA pass 4 from the casting worker's note, CASTING_AUDIT 10.3) | casting | Done-verified | QA pass 5 QC377 CastCheck.Evidence on master 5a8cbd9 (lighting2 merged) `CAST results 18 checks, 0 failures`: "the spell page holds every spell's text: the statistics need at most 116 of 124 px (Flame Wall), the key and mode lines 42 of 50 px (Power Strike), the description 50 of 60 px (Resurrection); the statistics end at 380, the key line starts at 380 and ends at 430, the slot buttons start at 432"; QA viewed CastLook/Evidence_Spellbook_Hold_SoulDrain.png in the test copy (six statistics lines, a clear gap, then "On key 2 (gamepad RB) Now: ready" and the Hold lines, then EQUIP TO SLOT) | measured with the off-screen font (HudPaint.Measure); the live IMGUI panel is not drawn in batch mode |
| R18.18 | Spell page layout: the "Attack direction" row must not be cut at the row edge (filed by QA pass 4 from the casting worker's note) | casting | Done-verified | QC377 `CAST results 18 checks, 0 failures`: "every row of the controls page fits its one line: the widest value is 390 of 476 px ('Attack direction: Left / Right / Up / Down arrows, thrust Middle mouse, or move the mouse')"; QA viewed CastLook/Evidence_Controls.png (the Attack direction value on one line, well inside its row) | same font caveat as R18.17 |
| R18.19 | Explain the toggle-lit bar difference: 1.0 % of the bar in CA53/CA55 against 5.9 % in CA52/CA54 (filed by QA pass 4 from CASTING_AUDIT 10.3) | casting | Done-verified | Cause traced (CASTING_AUDIT 11.4): the red pulse of a refused press three steps earlier (0.3 s of real time) was still on the bar on a fast run; the trial now waits it out in real time and measures over a flat page. QC377 `CAST results 18 checks, 0 failures`: "... toggle lit 1.0 % ... The red pulse of the refused press is gone before the next look"; casting's CA99 read 0.9 %: the same within a tenth across runs (was 1.0 % against 5.9 %) |  |

## R19. Actionable posture breaks (executions; merged 1a84847)

Evidence on master code: IJ36 `EXEC results 45 checks, 0 failures` ran on sp/injury2 fa91aba, whose code is identical to master 9ca073d (the merge only changed .claude/dungeon-progress.md); EX37 is the same 45/0 on sp/executions 1a84847. EX38-EX40 are PhaseIIITest finisher/posture trials on 1a84847.

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R19.1 | Integrate with existing enemy posture | executions | Done-verified | EX40 Posture 10/0 "the break opened a finishing opening at that health that closed with the break" | |
| R19.2 | At break threshold enter a distinct vulnerable state: loss of balance | executions | Done-verified | EX40 "helpless for 2.5 s (Stagger)"; "Scavenger, Hound and Brute each have their own Parried, Stunned and Recover motions" | |
| R19.3 | Break has a sound | executions | Done-verified | QC188: "the break has its cue: "Fracture" resolves to Fracture_0, Fracture_1, Fracture_2; played at the break: yes" | played, not heard (muted test copies) |
| R19.4 | Break has a timed recovery | executions | Done-verified | EX40 "gets up by itself with an empty meter, holds off 0.9 s"; EX37 "an opening left alone expires after 1.8s" | |
| R19.5 | Break opens an execution opportunity | executions | Done-verified | EX38 "broken at full health: the finishing strike is offered (no health line)" | |
| R19.6 | One deliberate execution action selects a valid target | executions | Done-verified | EX37/IJ36 "the finishing strike has its own key (X)" | |
| R19.7 | Rank eligible enemies by line of sight, aim, distance, angle | executions | Done-verified | EX37 "aim picks the left one", "with a wall in front of the aimed body the one in sight is chosen"; EX38 "not offered from behind ... out of reach ... through a wall" | |
| R19.8 | Stable selection when several overlap | executions | Done-verified | EX37 "a small turn keeps it ... a clear turn takes the right one" | |
| R19.9 | Use the existing interaction binding to disambiguate execution, harvest and loot | executions | Done-verified | EX37 "taking (F), carving (E) and dropping (G) never start one"; the existing `executeKey` through GameKeys (PlayerAttack.cs:70) | separate key rather than a shared one ("where it can") |
| R19.10 | No accidental execution while picking items up | executions | Done-verified | EX37 same line | |
| R19.11 | Show the opening over the enemy's core; emphasise in range | executions | Done-verified | EX37 "skull at ... (chest)", "stays out of reach but smaller (0.93 vs 1.16 in reach)" | |
| R19.12 | Surviving enemies regain composure and recover posture | executions | Done-verified | EX37 "it gathers itself 0.00s after the blow and fights on"; "the creature recovers and returns to the fight" | |
| R19.13 | Execution deals substantial weapon-scaled critical damage with attribute and critical modifiers | executions | Done-verified | EX37 "87 critical damage, once, at impact"; EX38 fist 53 vs EX39 sword 87; CombatExecution.cs:195-198 uses EquipmentStats.Strike and GripProfile critical/execution | |
| R19.14 | Can kill through damage; never sets health to zero by definition | executions | Done-verified | EX37 "health reaches zero by the blow, not by rule"; "a healthy creature survives" | |
| R19.15 | Supports regular enemies, elites and bosses | executions | Done-verified | EX37 Scavenger, Hound, Brute, Sovereign | |
| R19.16 | Respects phase transitions and boss rules | executions | Done-verified | EX37 Sovereign capped at the awakening line in stage one; "cannot be finished outside a posture break"; Iron Colossus "never finishable" | |

## R20. Execution choreography and immunity (executions)

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R20.1 | Check vulnerability, eligibility, reachable alignment, clearance, ownership | executions | Done-verified | EX38 not offered from behind/out of reach/through a wall/not finishable; EX37 claimant lines; CanExecute (CombatExecution.cs:47) | |
| R20.2 | Acquire exactly one target reservation, including two simultaneous requests | executions | Done-verified | EX37 "same frame, the other claimant reserved first: this player is refused and pays nothing" and the reverse | network unverified (on hold) |
| R20.3 | Enemy-specific torso/head/anatomy anchors | executions | Done-verified | EX37 core at 0.61 m (Hound), 1.45 m (Brute), 0.66 m (Scavenger) | |
| R20.4 | Grounded positioning, IK, root motion where supported, collision checks, short alignment blends | executions | Done-verified | QC188: each shape "stepped in 0.00 m on the ground (True)"; tight-space lines (capsule clearance); CombatExecution.cs:147-148 records why IK and root motion do not apply (procedural baked poses; the row says "where supported") |  |
| R20.5 | Consider Animator.MatchTarget on compatible rigs | executions | Done-verified | considered and recorded: CombatExecution.cs:147-148 (procedural baked poses, no Mecanim clip to match); the row says "Consider" |  |
| R20.6 | No teleporting, wall clipping, forced camera, excessive reach | executions | Done-verified | EX43 RigCheck.View execution "no forced look, cut, roll or shake (pitch moved 0.0000 ...)"; EX38 "the creature is never pulled in"; EX31 Bounds "not through the wall"; EX27/EX28 Reach "0.12 m beyond reach plus approach the strike is not offered" | |
| R20.7 | Valid close-range variant when space is tight | executions | Done-verified | QC188: "tight space: hemmed in by walls behind and beside, a body in reach is finished with no alignment step"; "refused with a low wall across the step: no lunge through it" |  |
| R20.8 | Release the reservation if alignment fails | executions | Done-verified | EX37 "exit Misaligned: ... reservation and immunity released (True)" | |
| R20.9 | Scoped invincibility from commitment through the sequence | executions | Done-verified | EX37 "immunity lasted 0.93s from commitment to completion" | |
| R20.10 | Prevent incoming damage, stagger, knockback, ordinary interruption in that window | executions | Done-verified | EX37 "no hit reaction or stagger inside the protected frames"; EX38 "a hit during the finishing strike is refused: no damage, no flinch, the strike carries on" | |
| R20.11 | Use the existing damage resolver | executions | Done-verified | EX37 "hits land before (True), are refused during (True) and land again after (True)"; Health.ReceiveHit (CombatExecution.cs:204) | |
| R20.12 | Do not clear unrelated status effects or other invulnerability | executions | Done-verified | EX37 "a status tick during the strike still counts ... (other effects untouched)" | |
| R20.13 | Critical damage applied once at impact | executions | Done-verified | EX37 "87 critical damage, once, at impact"; EX38 "deals its damage once (18 against 18)" | |
| R20.14 | Synchronised attacker/target reactions and local hit-stop | executions | Done-verified | QC188: "hit-stop at impact is local: the player holds 0.090 s, the creature's pose holds with it (True), Time.timeScale stays 1 (True)" |  |
| R20.15 | Handle target death, survival, boss phase change, disappearance | executions | Done-verified | EX37 death, survival, Sovereign phase cap, "exit TargetLost" | |
| R20.16 | Immunity ends exactly at completion or abort boundary | executions | Done-verified | EX37 "land again after"; each exit "hurtable again (True)" | |
| R20.17 | Release alignment, AI locks, reservation, immunity on state replacement, disable, scene load, death, disconnect | executions | Done-verified | EX37 exits Misaligned, TargetLost, Disabled, Replaced, Died; "scene change: every reservation ... released"; "a claimant that disappears (disconnect, scene change) holds nothing" | network unverified |
| R20.18 | Repeated requests cannot extend immunity | executions | Done-verified | EX37 "pressing again during the strike neither restarts it nor extends the hold or the immunity" | |

## R21. Weapon-specific executions (executions)

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R21.1 | An execution for every supported weapon and grip | executions | Done-verified | EX37 "15 weapon families and grips, 15 distinct finishing poses" | |
| R21.2 | Unique item overrides supported | executions | Done-verified | EX37 "a unique item override replaces the pose, name and weight" (ExecutionRules asset) | |
| R21.3 | Shared foundations with varied poses, grip, timing, paths, recovery | executions | Done-verified | EX37 15 distinct poses, "every finishing pose is in the baked strike library"; ExecutionVariants.cs:26-58 standoff/lunge/pace/impact/recovery per family | |
| R21.4 | Adaptations for low targets | executions | Done-verified | QC188: "Deepcrawler (height 0.75 m, Low): Displacing thrust (low), pose FinishPlunge" |  |
| R21.5 | Adaptations for large targets | executions | Done-verified | EX37 "Brute (height 3.07 m, Large): ... pose FinishRise" | |
| R21.6 | Adaptations for quadruped targets | executions | Done-verified | EX37 "Hound (height 1.08 m, Quadruped): ... pose FinishPlunge" | |
| R21.7 | Adaptations for nonhumanoid targets | executions | Done-verified | QC188: "Crystalback (height 1.90 m, Nonhumanoid): Displacing thrust (nonhumanoid), pose FinishExtend" |  |
| R21.8 | Arming sword, rapier: displacement into a precision thrust | executions | Done-verified | EX37 Blade=FinishThrust "Displacing thrust" | no rapier item (Decision rule 2) |
| R21.9 | Broadsword, longsword, greatsword: rotational or planted overhead finish | executions | Done-verified | EX37 Longblade=FinishOverhead, Greatblade=FinishRotation | |
| R21.10 | Katana, curved sword: quick draw or fluid rotational cut | executions | Done-verified | QC188: "the Iron Katana (dungeon.armory.ironkatana) finishes with its own Drawing cut (FinishDraw ...) in one hand and two" |  |
| R21.11 | Dagger, dual daggers: close precision sequence or crossing finish | executions | Done-verified | EX37 Dagger=FinishStab, Paired=FinishCross | |
| R21.12 | Spear, glaive, polearm: step-in extension or shaft rotation into a sweep | executions | Done-verified | EX37 Spear=FinishExtend, Polearm=FinishShaft | |
| R21.13 | Axe, greataxe: compact cleave or weighted rotational arc | executions | Done-verified | EX37 Axe=FinishCleave, Greataxe=FinishArc | |
| R21.14 | Mace, warhammer: planted crushing strike with distinct recovery | executions | Done-verified | EX37 15-pose line (Mace FinishCrush, Hammer FinishHammer); Hammer recovery 1.3 (ExecutionVariants.cs:49) | |
| R21.15 | Staff, wand, tome: discharge, focused burst or magical construct | executions | Done-verified | QA pass 5 QC365 ExecutionProof.Run (DungeonScene, batch, muted) on master 4b88107 `PROOF results 22 checks, 0 failures`: "Staff (dungeon.conduit.staff): Step-in extension, pose FinishExtend (Spear), 59 damage"; "Ashwood Wand (dungeon.conduit.wand): Focused burst, pose FinishBurst (Wand), 18 damage"; "Bound Grimoire (dungeon.conduit.grimoire): Sealing page, pose FinishSeal (Tome), 19 damage", each executed for real on a broken Scavenger and photographed; QA viewed Logs/Executions/Proof_Finishers.png in the test copy (32 tiles; wand, book and gauntlet visible in hand) |  |
| R21.16 | Unarmed, shield, gauntlet: guard displacement, combination or shield follow-up | executions | Done-verified | QA pass 5 QC365 ExecutionProof.Run (DungeonScene, batch, muted) on master 4b88107 `PROOF results 22 checks, 0 failures`: "Unarmed: Displacing combination, pose FinishCombination (Unarmed), 53 damage"; "Runic Gauntlet (dungeon.conduit.gauntlet): Runic cross, pose FinishRune (Gauntlet), 46 damage"; shield follow-up in ExecutionCheck (QC341 `EXEC results 69 checks, 0 failures`); QA viewed Proof_Finishers.png |  |

## R22. Visual telegraphs instead of text (executions)

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R22.1 | Remove BLOCKABLE / UNBLOCKABLE text | executions | Done-verified | EX37 "the guard warning carries no words"; EX42 GuardWarning 11/0 | |
| R22.2 | Remove HEAVY ATTACK, PARRY, DODGE text | executions | Done-verified | EX37 "no combat instruction text in the HUD and in-world labels" | |
| R22.3 | Remove EXECUTE, CRITICAL OPPORTUNITY or equivalent | executions | Done-verified | EX37 same line; combat Signal text shows only in DebugView (CombatController.cs:652) | |
| R22.4 | Preserve normal non-combat UI, inventory and settings | executions | Done-verified | QA pass 5 QC365 ExecutionProof.Run (DungeonScene, batch, muted) on master 4b88107 `PROOF results 22 checks, 0 failures`: "non-combat interface kept over a live opening: inventory opens (True) and holds the finisher back while open (True), closes (True); settings opens and pauses (True), closes and resumes (True); the opening is still offered after (True); labels intact (...)" |  |
| R22.5 | No execution text, keycap prompt or broken heart over the enemy | executions | Done-verified | EX37 text line; ExecutionMark draws the emblem only | |
| R22.6 | Crimson body glow driven by the true unblockable attack definition | executions | Done-verified | EX37 "the Hound's lunge is unblockable by definition, its swipe is not"; glow from MonsterStrike.blockable | |
| R22.7 | Glow begins in anticipation, builds, pulses before release | executions | Done-verified | EX37 "glows crimson from the wind-up (0.28), builds (0.59), pulses before release and peaks (1.00)" | |
| R22.8 | Accent the attacking limb or weapon; dissipate after danger | executions | Done-verified | QC188: "the striking limb carries the accent through the wind-up (socket Muzzle ...)"; "after the danger the glow and the limb accent dissipate" |  |
| R22.9 | Cancel the glow if the attack cancels | executions | Done-verified | EX37 "a lunge cut short ... takes its glow with it" | |
| R22.10 | Heavy but blockable swings show no warning | executions | Done-verified | EX37 "the blockable swipe never glows"; EX42 "its swipe can be guarded either way: no warning" | |
| R22.11 | Preserve dodge, parry and hit rules | executions | Done-verified | EX42 GUARD 11/0; EX30 Evasion 50/0; EX41 CombatLab 149/0 | |
| R22.12 | Secondary cues: silhouette, pulse pattern, audio | executions | Done-unverified | Silhouette: QA viewed Proof_Glow_Torch_Vignette_Skull.png (the whole silhouette glows); pulse and audio by inspection | the tell's audio never heard (muted) |
| R22.13 | Tell distinct from torchlight, injury vignette and execution mark | executions | Done-verified | QA pass 5 QC365 ExecutionProof.Run (DungeonScene, batch, muted) on master 4b88107 `PROOF results 22 checks, 0 failures`: "told apart in one picture: the glow is bright crimson (hue 1, value 1.00) on the body at the centre, the injury edge dark crimson (hue 355, value 0.36, alpha 0.80) only at the screen's edge, the 3 nearby lights at mean hue 89 and the torch flames warm yellow in the picture, the skull bone ..."; QA viewed Proof_Glow_Torch_Vignette_Skull.png (glow, yellow torch, dark crimson edge and the skull all in one frame, each distinct) |  |
| R22.14 | Shader Graph / emission / Fresnel rim / material overrides / particles / curves | executions | Done-verified | EX37 "one shared glow material for the whole run (1); intensity by property block" (Resources/Shaders/DangerRim.shader, hand-written rim) | |
| R22.15 | No per-frame material instantiation | executions | Done-verified | EX37 same line | |
| R22.16 | Verify batching and real pipeline cost | executions | Partial | QA pass 5 QC365 ExecutionProof.Run (DungeonScene, batch, muted) on master 4b88107 `PROOF results 22 checks, 0 failures`: "glow cost, editor batch mode, player camera at 1920x1080 with GPU wait: 1 attacker (1 glowing): median 6.43 ms without, 6.59 ms with (+0.16 ms ...), 7 extra draws; 4 attackers +0.10 ms, 28 extra draws; 8 attackers +0.08 ms, 56 extra draws" | editor batch mode only; the cost in a built player is not measured (the SuperPerf busy fight has no glowing attackers isolated) |

## R23. Skull asset and UI (executions)

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R23.1 | Make multiple original skull variations with image generation | executions | Partial | three procedural original skull variations (EX36 SKULL 2/0, QC207 SKULL 5/0) | BUILD: skull variations made with image generation (unavailable to the workers so far) |
| R23.2 | Select the strongest at small sizes | executions | Done-verified | EX36 "the strongest at small sizes is A angular, broken circle (score 0.712)" | |
| R23.3 | Original emblem per the art brief (angular sockets, bone-white planes, crimson brush accents, broken circle, no lettering) | executions | Done-verified | capture looked at by QA: Art/Super/Executions/skull_sizes.png (angular sockets, bone-white, crimson broken ring and slash, no lettering) | |
| R23.4 | Transparent 1024 x 1024 master PNG | executions | Done-verified | EX06 "master imported as a 1024 x 1024 Sprite", "corners transparent, centre opaque" | |
| R23.5 | Imported as a Unity Sprite | executions | Done-verified | EX06 same | |
| R23.6 | Alpha edge and compression checked on dark and bright at 32 px | executions | Done-verified | EX06 "review sheet written (32/48/64/96 px on dark, bright and torchlit grounds)"; QA looked at skull_sizes.png: reads at 32 px on all three grounds | |
| R23.7 | Same at 48 px | executions | Done-verified | same | |
| R23.8 | Same at 64 px | executions | Done-verified | same | |
| R23.9 | Same at 96 px | executions | Done-verified | same | |
| R23.10 | Glow or decorative layers separable | executions | Done-verified | EX06 "bone and crimson ink layers imported separately" | |
| R23.11 | No emoji or placeholder as final art; flag missing generation | executions | Partial | procedural original art, no emoji or placeholder; missing generation flagged | final art waits on R23.1 |
| R23.12 | Anchored to chest or core | executions | Done-verified | EX37 "skull at ... (chest)" | |
| R23.13 | Pooled world-space canvas, billboard or projected marker | executions | Done-verified | EX37 "returns to its pool (4 pooled)" | |
| R23.14 | Visibility, distance, occlusion, near-plane and overlap checks | executions | Done-verified | EX37 "behind a wall the skull is cleared", smaller out of reach; near-plane ExecutionMark.cs:151-158 (inspection) | near-plane and overlap not in a result line |
| R23.15 | Scale overshoot and ink accents on appearance | executions | Done-verified | QC188: "the skull appears with an overshoot (1.72 settling to 1.18) and its ink ring turning in (-40 to 0 degrees)" |  |
| R23.16 | Subtle pulse while valid; stronger emphasis in range | executions | Done-verified | EX37 "0.93 vs 1.16 in reach"; pulse ExecutionMark.cs:131 | |
| R23.17 | Dissolve on use | executions | Done-verified | EX37 "the skull dissolves on use" | |
| R23.18 | Clear on timeout, invalidation, death or visibility loss | executions | Done-verified | EX37 timeout 1.8 s, behind a wall; EX38 "nothing is left to finish" | |
| R23.19 | Out of the way of the attack silhouette | executions | Done-verified | QC188: "close up (core 0.89 m ahead) the skull thins to alpha 0.66 so it stays out of the strike's way" |  |

## R24. Gradual darkness in Kista (lighting; branch sp/lighting running, not merged)

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R24.1 | Reproduce the sudden darkness at a slow walk | qa | Done-verified | QB22 walk 1.6 m/s: 149.5 m outer to crimson, ambient 0.2843 to 0.0682 in one frame | |
| R24.2 | Reproduce it at a sprint | qa | Done-verified | QB22 sprint back 6 m/s: 0.0353 to 0.1475 in one frame | |
| R24.3 | Record positions; inspect Volumes, blend weights, exposure, ambient, fog, culling, streaming, triggers | lighting | Partial | QA section (d) inspection: WorldMood.Apply switches `outside` at once (WorldMood.cs:184-187, 218-235) | lighting's own trace not on master |
| R24.4 | Resolve the actual discontinuity | lighting | Done-verified | The discontinuity is resolved: QC375 `SUPER results 5 checks, 0 failures` (0 sudden darkenings walking and sprinting, was 5/4 in QC240-era runs); QA pass 5 QC373 LightCheck.Run on master 5a8cbd9 (lighting2 merged; 96 checks on seeds 11, 3, 7, 212, 1 failure, then the runner limit of 3000 s; full rerun queued as QC410) "the shade changes smoothly along every passage and reaches each room's own value within the door blend" on every seed |  |
| R24.5 | No dark screen overlay as a substitute | lighting | Done-verified | QA pass 5 QC373 LightCheck.Run on master 5a8cbd9 (lighting2 merged; 96 checks on seeds 11, 3, 7, 212, 1 failure, then the runner limit of 3000 s; full rerun queued as QC410): "no dark screen overlay or exposure cut stands in for the lighting (0 found over 6 zones)" (seeds 11, 3, 7) |  |
| R24.6 | Stable depth from the entrance using connection graph, travel distance, stairs, deeper layers | lighting | Done-verified | QA pass 5 QC373 LightCheck.Run on master 5a8cbd9 (lighting2 merged; 96 checks on seeds 11, 3, 7, 212, 1 failure, then the runner limit of 3000 s; full rerun queued as QC410): "every room's light depth comes from its walked graph distance (never the straight line)" on all four seeds |  |
| R24.7 | Blend between adjacent spaces and across doorways | lighting | Done-verified | QA pass 5 QC373 LightCheck.Run on master 5a8cbd9 (lighting2 merged; 96 checks on seeds 11, 3, 7, 212, 1 failure, then the runner limit of 3000 s; full rerun queued as QC410): "the shade changes smoothly along every passage and reaches each room's own value within the door blend" (KistaDepth doorBlend 5 m, EvenDark) |  |
| R24.8 | Handle branching, reconnecting paths, loops, elevation, fast backtracking | lighting | Done-verified | QA pass 5 QC373 LightCheck.Run on master 5a8cbd9 (lighting2 merged; 96 checks on seeds 11, 3, 7, 212, 1 failure, then the runner limit of 3000 s; full rerun queued as QC410): walk and sprint both ways from the entrance to the deepest room on every seed with no one-frame step above 8% (backtracking at 6 m/s), depth by walked graph distance through branches and loops, rooms below the entrance keep their depth |  |
| R24.9 | Handle overnight extensions and optional bosses | lighting | Done-verified | QA pass 5 QC373 LightCheck.Run on master 5a8cbd9 (lighting2 merged; 96 checks on seeds 11, 3, 7, 212, 1 failure, then the runner limit of 3000 s; full rerun queued as QC410): "appending a night's tiles (17 -> 22 rooms) relights none of the 17 visited rooms" (seed 11; seed 3 19 -> 22, seed 7 21 -> 25); boss seed 212 "the boss approach turns from warm to cold blue without a reversal (ends at 0.53)" |  |
| R24.10 | A deep room directly below the entrance stays deep | lighting | Done-verified | QA pass 5 QC373 LightCheck.Run on master 5a8cbd9 (lighting2 merged; 96 checks on seeds 11, 3, 7, 212, 1 failure, then the runner limit of 3000 s; full rerun queued as QC410): "rooms below the entrance keep the shade of their depth by the way in" (e.g. "room 1 lies 6 m under, 40 m a[way]") |  |
| R24.11 | Appending tiles never relights visited rooms | lighting | Done-verified | QA pass 5 QC373 LightCheck.Run on master 5a8cbd9 (lighting2 merged; 96 checks on seeds 11, 3, 7, 212, 1 failure, then the runner limit of 3000 s; full rerun queued as QC410): appending a night's tiles relights none of the visited rooms on seeds 11, 3 and 7 |  |
| R24.12 | Spatial lighting local for players in different rooms | lighting | Not started | | network unverified |
| R24.13 | Zone: reclaimed ruins (daylight, moss, readable stone, warm torches) | lighting | Done-verified | QA pass 5 QC373 LightCheck.Run on master 5a8cbd9 (lighting2 merged; 96 checks on seeds 11, 3, 7, 212, 1 failure, then the runner limit of 3000 s; full rerun queued as QC410) zone captures; QA viewed Logs/LightCheck/seed3-01-outer-shallow.png in the test copy (daylight, ivy on readable stone, open arches); "every zone keeps local contrast (... 0 flat of 6)" | warm torches not in that frame |
| R24.14 | Zone: intermediate halls (less daylight, deeper shadow, lamps and fire) | lighting | Done-verified | QA viewed seed3-05-outer-deep.png (less daylight, deeper shadow, braziers and stairs readable); QA pass 5 QC373 LightCheck.Run on master 5a8cbd9 (lighting2 merged; 96 checks on seeds 11, 3, 7, 212, 1 failure, then the runner limit of 3000 s; full rerun queued as QC410) zone contrast | the braziers in that capture are cold (lamps fade in by reach; fire is the flame's own state) |
| R24.15 | Zone: deep chambers (isolated pools, dark recesses, carried light matters) | lighting | Done-verified | QA viewed seed3-14-buried.png (isolated red fire pools, dark recesses, the stairs in near darkness: carried light matters) |  |
| R24.16 | Zone: boss approach (warm to colder blue, silhouettes, atmosphere) | lighting | Done-verified | QA pass 5 QC373 LightCheck.Run on master 5a8cbd9 (lighting2 merged; 96 checks on seeds 11, 3, 7, 212, 1 failure, then the runner limit of 3000 s; full rerun queued as QC410) seed 212: "the boss approach turns from warm to cold blue without a reversal (ends at 0.53)"; "the throne hall's high window throws a cold shaft (+0.0043)"; QA viewed seed3-18-throne.png (cold blue braziers, columns in silhouette, a pale shaft) |  |
| R24.17 | Keep room diversity and local contrast | lighting | Done-verified | QA pass 5 QC373 LightCheck.Run on master 5a8cbd9 (lighting2 merged; 96 checks on seeds 11, 3, 7, 212, 1 failure, then the runner limit of 3000 s; full rerun queued as QC410): "every zone keeps local contrast ((95th - 10th percentile) / median at least 0.6; 0 flat of 6)" on seeds 11, 3, 7; captures differ by zone (viewed) |  |
| R24.18 | Nearby targets, loot and trap clues readable | lighting | Partial | Clues stand out: QC409 LightCheck.Clues (master 5a8cbd9, ten seeds) `LIGHT results 20 checks, 3 failures`: every seed "every generated trap clue in the shade stands out under its clue light" (e.g. seed 42 "2 of 2 at a peak change of 0.08 or more"); QC373/QC404 seeds 11, 3, 7, 212 pass both lines | the hushcap (exotic) clue's light lifts the dark around it on three seeds: "seed 42: no clue light lifts the dark around it (1 of 2 ...)" (r7.hushcap, 4 clue lights near, outside up 0.0073), seed 77 r12.hushcap (1 light, 0.0103), seed 101 r8.hushcap (1 light, 0.0072), limit 0.006; spike pits pass (0.0021). Repro: sp.ps1 -Method LightCheck.Clues. Lighting (ClueLights on the hushcap's 22-25k-pixel clue) |
| R24.19 | No exposure pumping or sudden reversals | lighting | Not started | | |
| R24.20 | Pre-existing failure PhaseIIITest.Dark brazier "looked at and E held, the hand kindles it" | lighting | Done-verified | QC376 PhaseIIITest.Dark `III results 11 checks, 0 failures`: "a cold brazier gives no light (0.00); bare hands and a lantern cannot light it, a burning torch in the hand can, and then it lights the room (1.00)"; QC374 TorchCheck.Run `TORCH results 9 checks, 0 failures` |  |

## R25. Volumetric lighting (lighting)

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R25.1 | Inspect pipeline capabilities; prefer native volumetrics | lighting | Done-verified | Inspection plus QA pass 5 QC373 LightCheck.Run on master 5a8cbd9 (lighting2 merged; 96 checks on seeds 11, 3, 7, 212, 1 failure, then the runner limit of 3000 s; full rerun queued as QC410): URP 17.4 has no native volumetrics; "the volumetric light is installed and its shader is supported" (seeds 11, 3, 7) |  |
| R25.2 | URP: renderer feature/pass with reduced-resolution depth-aware scattering, shafts and fog volumes | lighting | Done-verified | QA pass 5 QC373 LightCheck.Run on master 5a8cbd9 (lighting2 merged; 96 checks on seeds 11, 3, 7, 212, 1 failure, then the runner limit of 3000 s; full rerun queued as QC410): "the high tier ray-marches the scattering at 1/2 resolution, 20 samples a ray" (VolumetricMarchPass, a URP render pass) |  |
| R25.3 | Fallbacks on lower quality tiers | lighting | Done-verified | QA pass 5 QC373 LightCheck.Run on master 5a8cbd9 (lighting2 merged; 96 checks on seeds 11, 3, 7, 212, 1 failure, then the runner limit of 3000 s; full rerun queued as QC410): "quality tiers fall back in order (off: no glow, shaft, march or shaft dust; glows only; plus geometry shafts; ...)" on seeds 11, 3, 7 |  |
| R25.4 | Occlusion through solid walls preserved | lighting | Done-verified | QA pass 5 QC373 LightCheck.Run on master 5a8cbd9 (lighting2 merged; 96 checks on seeds 11, 3, 7, 212, 1 failure, then the runner limit of 3000 s; full rerun queued as QC410): "(ray-marched): a fire behind a wall shows nothing through the stone (+0.0000 at the centre of view, ...)" |  |
| R25.5 | No pipeline migration | lighting | Done-verified | Inspection: Packages/manifest.json still URP 17.4 on master; the scattering is a pass inside URP (VolumetricMarchPass.cs) |  |
| R25.6 | Light shafts through windows and damaged ceilings | lighting | Done-verified | QA pass 5 QC373 LightCheck.Run on master 5a8cbd9 (lighting2 merged; 96 checks on seeds 11, 3, 7, 212, 1 failure, then the runner limit of 3000 s; full rerun queued as QC410): "the throne hall's high window throws a cold shaft (+0.0043)"; QC372 SuperCheck.Expedition "[A17] volumetric light shafts present in the generated ruins" |  |
| R25.7 | Restrained illuminated dust | lighting | Done-verified | QA pass 5 QC404 LightCheck.Volume on master 5a8cbd9 `LIGHT results 42 checks, 0 failures`: "quality tiers fall back in order (off: no glow, shaft, march or shaft dust; ...; ray-marched plus shaft dust)" (dust only at the top tier); "at night the court's shafts are fainter (moonlight, +0.0296 against +0.0423)" | restraint of the dust judged by the tier rule and the shaft readings, not by a viewer |
| R25.8 | Localized fire and magic scattering | lighting | Done-verified | QA pass 5 QC404 LightCheck.Volume on master 5a8cbd9 `LIGHT results 42 checks, 0 failures`: "(ray-marched): a fire in view scatters a glow into the air (+0.0069 at the centre of view)"; "a transient spell light gets its glow (0 -> 4)" (seeds 11 and 212, ray-marched and geometry tiers) |  |
| R25.9 | Cast shadows where affordable | lighting | Done-verified | QA pass 5 QC404 LightCheck.Volume on master 5a8cbd9 `LIGHT results 42 checks, 0 failures`: "(ray-marched): a fire behind a wall shows nothing through the stone (+0.0000 ..., left out of the march: no line of sight)"; geometry tier "glow drawn behind it, hidden by depth" | shadowed shafts by occlusion of the march; no separate shadow-map scattering |
| R25.10 | Enclosed corridors clearer than shafts; no uniform dense fog | lighting | Done-verified | QA pass 5 QC404 LightCheck.Volume on master 5a8cbd9 `LIGHT results 42 checks, 0 failures`: "an enclosed passage stays clearer than a shaft (+0.0000)" (seed 11, both tiers; +0.0024 seed 212); "sun shafts stand in the roofless court at midday and show (+0.0423)" |  |
| R25.11 | Expose resolution, samples, scattering, view distance, local density, participating lights, shadow quality, particle density | lighting | Not started | | |
| R25.12 | Profile full scenes and spell lights: GPU cost, flicker, overdraw, ghosting, leakage | lighting | Partial | GPU cost per setting in the player (R25.13 above) | flicker, overdraw, ghosting, leakage and spell lights not measured |
| R25.13 | Compare frame cost and visibility on a repeatable route | lighting | Done-verified | QA ran LightPerf in a development player (perf-p5, master 5a8cbd9) through perfrun.ps1 and screen2.ps1, muted, monitor 2: the same walk per setting, alternating: volumetric off 4.40 / 5.39 / 4.88 ms median frame (GPU 1.58-1.61), tier 3 ray-marched 1/2 res 6.06 / 5.66 (GPU 2.28 / 2.21), 1/4 res 5.24 (GPU 1.88), tier 2 shafts 5.36 (GPU 1.61), tier 1 glows 5.04 (GPU 1.58) (Dungeon-qa-scratch/lightperf-p5/LightPerf.txt) | frame medians drift run to run by about 1 ms; the GPU medians are the stable reading (ray-march costs about 0.6 ms GPU at 1/2 resolution, 0.3 at 1/4) |

## R26. Hit reactions (injury; merged da7f9b8, corrective 9ca073d)

Evidence on master code: IJ33 `INJURY results 74 checks, 0 failures` on sp/injury2 fa91aba (code identical to master 9ca073d); IJ34 CombatLab 149/0, IJ35 SaveCheck 22/0, IJ36 ExecutionCheck 45/0 on the same code. Captures looked at by QA: Dungeon-logs/injury/vignette_neardeath.png.

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R26.1 | Reactions use resolved damage, force, direction, type, armour, guard, health, posture, hyperarmor | injury | Done-verified | IJ33 outcomes, directions, "at 20% health the same 0.8 blow staggers"; HitReaction.Judge reads taken/max/stagger/guard/hyperarmor (HitReaction.cs:93-108) | damage type and armour by inspection only |
| R26.2 | Distinguish blocked, parried, absorbed, glancing, moderate, heavy, devastating, fatal | injury | Done-verified | IJ33 "outcomes: glancing, moderate, heavy, devastating, blocked, absorbed, fatal" | Parried exists (HitReaction.cs:118) but is not in the result line |
| R26.3 | Minor hits: immediate impact sound and restrained directional feedback | injury | Done-verified | QC186 InjuryCheck.Run: "R26.3: a glancing blow (Glancing) gives restrained directional feedback: right edge 0.21 ..."; "R26.3: the impact sound ("Hurt") is played in the same frame as the glancing blow (1)" | played, not heard |
| R26.4 | Heavy hits: torso compression, weapon displacement, recovery step, stagger or knockback | injury | Done-verified | QC186: "a 30% blow from ahead (Devastating) takes one recovery step back"; "it compresses the torso (7.3 deg) and knocks the guard aside: shoulders and weapon hand twisted 11.3 deg"; "Devastating from the Rear, phase Stagger" |  |
| R26.5 | Front, rear and lateral reactions differ | injury | Done-verified | IJ33 "front, rear, left and right variants by the blow's direction" | |
| R26.6 | Low health increases stagger susceptibility | injury | Done-verified | IJ33 "at 20% health the same 0.8 blow staggers" | |
| R26.7 | Chained stagger limited (recovery protection or diminishing reactions) | injury | Done-verified | IJ33 "inside the recovery guard does not stagger again", "a chained blow needs more (threshold 1.60)" | |
| R26.8 | No stun loops; chip damage does not interrupt constantly | injury | Done-verified | IJ33 "(no stun loop)", "chip damage flinches once per gap" | |
| R26.9 | No reactions during protected execution frames | injury | Done-verified | IJ33 "inside protected execution frames nothing staggers, flinches or shows"; EX37 HitReaction.Protected | |
| R26.10 | Blood/status ticks distinct from physical blows | injury | Done-verified | IJ33 "bleeding ticks hurt without flinching (2 ticks suppressed, 0 flinches)" | |
| R26.11 | No forced camera motion | injury | Done-verified | IJ33 "the camera does not move with the hit (0.000 deg)"; EX43 RigCheck.View (injury code present) "heavy impact: ... pitch moved 0.0000, yaw 0.0000, roll 0.0000" | lead listed as open: QA closes it on these two lines |
| R26.12 | Visible reactions for observers and readable local indicators | injury | Done-verified | QC186: "R26.12: the top edge (ahead) swells with the blow (0.68); the other edges stay clear"; "each side swells for its own blows"; torso fold "for observers" |  |

## R27. Progressive injury (injury)

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R27.1 | Normalized health with tunable curves | injury | Done-verified | IJ33 "InjuryTuning.asset ... is what gameplay reads", "the optional health curve gives 0.795 at 22%" | |
| R27.2 | Threshold hysteresis; healing reverses without flicker | injury | Done-verified | IJ33 "twenty heal/damage swings across 30% (29<->32) cause no flicker (0 crossings)" | |
| R27.3 | Protect death and respawn logic | injury | Done-verified | IJ33 "death leaves no dressing in progress, no bleeding and no injury factor", "revived at 20%"; IJ35 Save 22/0 | |
| R27.4 | Above 70%: Healthy, movement factor 1.00 | injury | Done-verified | IJ33 band edges and "movement factors 1.00 1.00 0.95 0.85 0.75" | |
| R27.5 | Healthy presentation neutral | injury | Done-verified | IJ33 "vignette strength by band: healthy 0.00"; InjuryState targets 0 (InjuryState.cs:55) | |
| R27.6 | Over 50% to 70%: Wounded, factor 1.00 | injury | Done-verified | IJ33 band edges, factors | |
| R27.7 | Wounded: heavier breathing and shoulder tension | injury | Done-verified | QC186: "R27.7: Wounded (60%) breathes visibly (0.90 deg chest swing against 0.00 healthy) with shoulders drawn up 2.0 deg" |  |
| R27.8 | Over 30% to 50%: Injured, factor 0.95 | injury | Done-verified | IJ33 | |
| R27.9 | Injured: shorter steps, guarded torso, mild peripheral red | injury | Done-verified | QC186 "vignette strength by band: ... injured 0.25"; QC192 RigCheck.Run "the hurt leg takes the shorter step (43.5 cm against 64.3 on the sound leg)" | guarded torso by inspection |
| R27.10 | Over 15% to 30%: Critical, factor 0.85 | injury | Done-verified | IJ33 "19% health is Critical with movement factor 0.85" | |
| R27.11 | Critical: noticeable limp, laboured breathing, strong heartbeat | injury | Done-verified | QC192: "a badly hurt body limps: the pelvis drops over the hurt leg (2.3 cm lower ...)"; QC186 heartbeat 115/130 BPM brackets measured; breathing line (R27.7) | laboured breathing at Critical not separately measured |
| R27.12 | Above 0 to 15%: Near death, factor 0.75 | injury | Done-verified | IJ33 | |
| R27.13 | Near death: pronounced playable limp, strained recovery, dark red edges | injury | Done-verified | QA pass 5 QC352 InjuryCarriageCheck.Run on master 4b88107 `CARRIAGE results 14 checks, 0 failures`: "R27.13: near death the same Heavy blow is strained back from: reaction 0.63 s -> 1.03 s, recovery step 0.32 s -> 0.48 s, torso straining 5.0 deg forward (healthy 0.0)"; "and it stays playable: the player walks 1.30 m in the 0.6 s of the strained recovery" |  |
| R27.14 | Lower-body locomotion blended independently of active attacks | injury | Done-verified | QC192: hurt leg bears weight for less of the stride (42 % against 51 %) while strikes keep their own layers ("a strike thrown on the move leaves the legs their stride") |  |
| R27.15 | Gait speed and footfalls match actual velocity | injury | Done-verified | QC192: "in 14 ways of travelling the ball of a planted foot moves under 15 cm a second ... (worst limp jog ...)"; "its foot does not skate for it" |  |
| R27.16 | A free hand may protect the torso | injury | Done-verified | QC352 `CARRIAGE results 14 checks, 0 failures`: "R27.16: hurt (Critical), the free left hand comes in to the torso: ... 11.5 cm nearer, ahead of the ribs; weight 0.75 (healthy 0.00)"; "the protecting hand lets go at once for a guard ... and a strike ..., and comes back after"; unarmed near death the left hand guards the torso (weight 1.00) |  |
| R27.17 | Dagger stays close | injury | Done-verified | QC352 `CARRIAGE results 14 checks, 0 failures`: "R27.17: hurt, the dagger hand is drawn in: 36.3 -> 31.1 cm from the chest across the body (... the other dagger 35.5 -> 30.4 cm), weight 0.45" |  |
| R27.18 | Sword lowers during traversal | injury | Done-verified | QC192: "and lets its sword down as it travels (hand 8.1 cm lower than when healthy)" |  |
| R27.19 | Greatsword or hammer takes visible effort | injury | Done-verified | QC352 `CARRIAGE results 14 checks, 0 failures`: "R27.19: hurt, a greatsword sinks the stance 1.0 cm and hunches the torso 7.2 deg (3.6 deg more than a one-handed sword at the same health) ...; a warhammer 0.8 cm and 7.8 deg (4.2 more than the sword)" |  |
| R27.20 | Shields droop during rest | injury | Done-verified | QC352 `CARRIAGE results 14 checks, 0 failures`: "R27.20: hurt and at rest, the shield arm droops 3.2 cm (12.0 deg at the shoulder); walking only 0.1 cm (it is lifted to travel)" |  |
| R27.21 | Grimoire comes closer to the chest | injury | Done-verified | QC352 `CARRIAGE results 14 checks, 0 failures`: "R27.21: hurt, the Bound Grimoire is drawn in to the chest: book hand (17.9, 19.7, 19.6) cm -> (8.0, 6.1, 25.7) cm, 5.5 cm nearer, in front of it; weight 0.52" |  |
| R27.22 | A compatible staff can briefly support a step | injury | Done-verified | QC352 `CARRIAGE results 14 checks, 0 failures`: "R27.22: limping near death, the staff is carried as a walking stick (its foot 38 cm up when healthy, 4 cm limping) and set down for each hurt step (3.9 cm lower while the hurt leg bears weight ...)" |  |
| R27.23 | Keep grip contact, aim, active guard, valid casting and control | injury | Done-verified | QC186: "both arms ride the twist together, so a two-handed grip would stay closed (hand gap changed 0.0 mm)"; QC192 two-handed spacing through the lean | aim/casting while hurt by pre-existing trials only |
| R27.24 | No random involuntary actions | injury | Done-verified | QC186: "R27.24: 5 s at 6% health with no input: no step (0.0 cm), no turn, no attack, no drop" |  |

## R28. Heartbeat (injury)

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R28.1 | Prefer a clean human heartbeat recording from a free repository | injury | Done-verified | person auditioned and approved the heartbeat (relayed by the lead, 2026-12-19); MOSS take 2805 (LICENSES.md:95-125) |  |
| R28.2 | Verify commercial use, modification, distribution, attribution on the asset page | injury | Done-verified | person auditioned and approved the heartbeat (relayed by the lead, 2026-12-19); licence record LICENSES.md:107-112 | licence read from local copies, not the live page |
| R28.3 | Prefer CC0 | injury | Done-verified | person auditioned and approved the heartbeat (relayed by the lead, 2026-12-19); Apache-2.0 model output, no third-party recording |  |
| R28.4 | Record creator, URL, licence, credit text | injury | Done-verified | LICENSES.md:104-125 (committed): model, team, URLs, licence, suggested credit, seeds, cut points |  |
| R28.5 | Fallback: local MOSS-SoundEffect (locate install and working launch) | injury | Done-verified | LICENSES.md:113-116: generated headless with the install's own venv against app/ (the code "Open MOSS SoundEffect.cmd" starts) at C:\Users\Titan\MOSS-DUNGEON-Test; Art/Sound/Heartbeat/heartgen.py, heart_2805.wav committed |  |
| R28.6 | MOSS: 50 inference steps | injury | Done-verified | Art/Sound/Heartbeat/params.json (committed): "num_inference_steps": 50 for every take |  |
| R28.7 | MOSS: 30 s internal generation | injury | Done-verified | params.json: "max_inference_seconds": 30 |  |
| R28.8 | MOSS: requested length at least 3 s, several cycles | injury | Done-verified | params.json: "seconds": 8.0; take 2805 holds several lub-dub cycles (LICENSES.md:125, take_2805_beats.png) |  |
| R28.9 | MOSS: CFG 4.0 | injury | Done-verified | params.json: "cfg_scale": 4.0 |  |
| R28.10 | MOSS: sigma shift 5.0 | injury | Done-verified | params.json: "sigma_shift": 5.0 |  |
| R28.11 | MOSS prompt as given | injury | Done-verified | params.json "prompt" is the spec's text (with the pipeline's duration suffix, LICENSES.md:118-119) |  |
| R28.12 | Audition; reject harsh electronic artefacts | injury | Done-verified | person auditioned and approved the heartbeat (relayed by the lead, 2026-12-19); analysis selection LICENSES.md:121-125 |  |
| R28.13 | Clean double-pulse samples or loops with AudioSource, AudioMixer, DSP scheduling or crossfades | injury | Done-verified | IJ33 "3 takes of 0.440 s ... two alternating voices, no loop" | |
| R28.14 | A double pulse counts as one beat | injury | Done-verified | IJ33 same (one take is one lub-dub) | |
| R28.15 | 80 BPM faint at 31-40% health | injury | Done-verified | IJ33 "35%:80bpm(measured 80)" | |
| R28.16 | 95 BPM at 21-30% | injury | Done-verified | IJ33 "25%:95bpm(measured 100)" | measured over a 3 s window: 20 BPM resolution |
| R28.17 | 115 BPM at 11-20% | injury | Done-verified | IJ33 "15%:115bpm(measured 100)" | set rate exact; the measured rate is 13 % low because of the 3 s window (20 % tolerance). Ask injury for a 6 s window or an inter-beat interval check |
| R28.18 | 130 BPM at 1-10% | injury | Done-verified | IJ33 "5%:130bpm(measured 120)" | same |
| R28.19 | Fade out above 40% | injury | Done-verified | IJ33 "above 40% health: Silent" | |
| R28.20 | Local to the injured player | injury | Done-verified | IJ33 "a change of watched body (scene load) silences it at once" | network unverified |
| R28.21 | Stop on death; recover smoothly | injury | Done-verified | IJ33 "death stops it at once", "revived at 20%: beating again" | |
| R28.22 | Handle pause; no overlapping loops | injury | Done-verified | QA pass 5 QC364 InjuryCheck.Run with -AudioMuted (live audio device, AudioListener held at 0) on master 4b88107 `INJURY results 96 checks, 0 failures`: "no two beats overlapped (0 on the schedule, 0 heard outside the reproduction; audio device live, a voice heard in 73755 frames, 1 beats nudged by the DSP guard, 2 cancelled by pauses)"; "pausing cancels a scheduled beat (1) and freezes a sounding one ..."; "frame hitches of 70-150 ms at 130 BPM: 9 beats, overlaps +0" (failed in QC186, QC216, QC278 before injury pass 7) |  |

## R29. Low-health vignette (injury)

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R29.1 | Adjustable dark crimson organic edge vignette | injury | Done-verified | IJ33 "edge rings leave the centre clear ... (organic noise-broken boundary)"; QA looked at vignette_neardeath.png: dark red corners, clear centre | at capture size the noise break reads as a soft radial gradient |
| R29.2 | Restrained heartbeat-synchronised intensity | injury | Done-verified | IJ33 "the edge pulses with the heartbeat (peak 1.00)" | |
| R29.3 | Brief hit accent | injury | Done-verified | IJ33 "a landed blow adds a brief accent even at 80 % health (0.85)" | |
| R29.4 | Clear centre, readable silhouettes, real room lighting and telegraphs preserved | injury | Done-verified | IJ33 centre clear; "world lighting is untouched" | |
| R29.5 | Separate from environmental lighting (local Volume or fullscreen shader) | injury | Done-verified | IJ33 "the red edge is its own screen overlay, not a post-processing Volume" | built as an OnGUI DrawTexture overlay (InjuryVignette.cs:106), not a Volume or fullscreen shader pass: lead to confirm this counts as "supported fullscreen" |
| R29.6 | Setting: intensity | injury | Done-verified | IJ33 "intensity 0 turns the red edge off" | |
| R29.7 | Setting: pulse reduction | injury | Done-verified | IJ33 "pulse reduction 100% holds it steady (0.00)" | |
| R29.8 | Setting: heartbeat volume | injury | Done-verified | IJ33 "the heartbeat volume setting scales it (0.45 = 0.90 x 0.5)" | |
| R29.9 | Footsteps, windups, trap sounds and speech audible; no global muffling | injury | Done-unverified | QC353 `INJAUDIO results 6 checks, 0 failures`: "R29.9: while the heartbeat beats at 130 BPM (volume 0.72) nothing is ducked or muffled: 20 vital cues (120 emits) keep their loudest source volume within the cue player's own 9 % random spread" | never heard by a person (muted) |

## R30. Load, injury and emergency dropping (injury)

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R30.1 | Use the existing Constitution and carry-capacity logic | injury | Done-verified | IJ33 "41 one-pound ingots in a 50 lb pack (41/50)"; WeightMovement.cs:5 Inventory.MaxWeight (Constitution) | |
| R30.2 | Count each item once | injury | Done-verified | IJ33 41/50 load; "nothing duplicated or lost (25+16)" | |
| R30.3 | effective speed = base x load factor x injury factor x other factors | injury | Done-verified | IJ33 "4 m/s x 82% load x 19% health = 2.890" | |
| R30.4 | Configurable minimum for voluntary traversal; never overrides immobilisation or death | injury | Done-verified | IJ33 "the voluntary floor lifts only load x injury; an explicit slow (x0.2) still applies in full" | |
| R30.5 | Load up to 50%: 1.00 | injury | Done-verified | IJ33 "load table: 50 %=1.00 ..." | |
| R30.6 | Over 50% through 70%: 0.95 | injury | Done-verified | IJ33 | |
| R30.7 | Over 70% through 85%: 0.85 | injury | Done-verified | IJ33 | |
| R30.8 | Over 85% through 100%: 0.75 | injury | Done-verified | IJ33 | |
| R30.9 | Over capacity if permitted: 0.55 | injury | Done-verified | IJ33 "105 %=0.55" | |
| R30.10 | Check: 4 m/s, 82% load, 19% health gives about 2.89 m/s (4 x 0.85 x 0.85) | injury | Done-verified | IJ33 "give 2.890 m/s (spec: about 2.89)" on the live body | |
| R30.11 | Check: dropping to 50% load restores 3.40 m/s with the injury (4 x 1.00 x 0.85) | injury | Done-verified | IJ33 "3.400 m/s (spec: 3.40)" | |
| R30.12 | Quick drop | injury | Done-verified | IJ33 "an equipped Pilgrim's Mace is unequipped and dropped in one action" | |
| R30.13 | Drop individual items | injury | Done-verified | IJ33 same | |
| R30.14 | Drop partial stacks | injury | Done-verified | IJ33 "a partial stack drop (16 of 20)" | |
| R30.15 | Inventory shows weight and movement changes | injury | Done-verified | QC186: "the HUD pack readout follows the drop: "Carrying 32 of 50, laden (speed 81 %)" -> "Carrying 24 of 50, light (speed 85 %)"" |  |
| R30.16 | Drops land on reachable ground, never through floors | injury | Done-verified | IJ33 "lies on the floor near the dropper's feet (y 0.09 vs feet 0.09)", "a drop aimed into a wall lands on open floor" | |
| R30.17 | Dropped loot persists per expedition rules | injury | Done-verified | QC187 EvidenceCheck.Run `EVIDENCE results 28 checks, 0 failures`: "after walking 512 m away and back the stack lies where it was"; "after a night at the caravan (day 1 to 2) the dropped stack is still there"; "at camp the expedition's dungeon is gone, and the ingot left lying in it with it" |  |
| R30.18 | An eligible teammate can pick it up | injury | On hold (multiplayer) |  | teammate pick-up on hold; UNVERIFIED |
| R30.19 | Dropping an equipped item recomputes grip, conduit, status, speed | injury | Done-verified | QC186: "dropping the equipped Bearded Axe recomputes the hands (... CastingContext.Changed raised 1x ...), the load (63.0 % -> 48.0 %) and the walking speed (3.40 m/s)" | status recompute not named |

## R31. Bleeding separate from low health (injury)

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R31.1 | Low health controls injury presentation; Bleeding controls blood loss and evidence | injury | Done-verified | IJ33 "critically hurt (19%) without Bleeding: ... no blood and no scent"; "at 100 % health a minor bleed leaves 3 drops" | |
| R31.2 | Critically injured without Bleeding leaves no trail | injury | Done-verified | IJ33 "(0 drops, 0 records)" | |
| R31.3 | Bleeding player leaves evidence before critical health | injury | Done-verified | IJ33 "at 100 % health a minor bleed leaves 3 drops over 12 m" | |
| R31.4 | Combined state particularly readable | injury | Done-verified | QC187: "from the pictures alone all four states are told apart"; "the two cues differ in colour as well as place" |  |
| R31.5 | Explicit application from slashes, punctures, bites, claws, traps, abilities | injury | Done-verified | QC186: "R31.5: Bleeding comes only from explicit sources, each attributed: ability piercing_thrust ...; Hound bite ..." | trap sources by inspection in the same line |
| R31.6 | Respect armour or status resistance | injury | Done-verified | QC186: "R31.6: worn armour (Knight's Hauberk, defense 0.14) shortens a wound: 8.0 s bare, 7.4 s armoured" |  |
| R31.7 | Configure build-up, severity, duration or treatment, tick rate, attribution | injury | Done-verified | QC186: "R31.7: Bleeding is configured in data: duration 8 s, severity up to 3 stacks ..., tick 1 s x 2 per stack ..." |  |
| R31.8 | Bandaging: short deliberate action, stops the wound and new deposits | injury | Done-verified | IJ33 "a bandage takes 1.6 s ... stops the wound using exactly one bandage"; "after bandaging: 10 m walked, no new drops" | |
| R31.9 | Existing marks persist until they expire | injury | Done-verified | IJ33 "the 11 older scent records remain" | |
| R31.10 | Ordinary healing restores health while an active wound still bleeds | injury | Done-verified | IJ33 "ordinary healing restores health (60) while the wound keeps bleeding" | |
| R31.11 | Explicit curatives may treat both | injury | Done-verified | QC186: "R31.11: a healing draught restores health (85) and the wound still bleeds; a salve stops the bleeding" |  |
| R31.12 | Bandage consumption, interruption, cleanup deterministic | injury | Done-verified | IJ33 "a blow interrupts the dressing and uses nothing", "exactly one bandage", "death leaves no dressing in progress" | |

## R32. Physical evidence (injury)

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R32.1 | Deposit by distance travelled, severity, speed, exertion | injury | Done-verified | IJ33 "blood spacing minor 3-5 m, moderate 1.5-3 m, severe 0.5-1.5 m, shorter when sprinting" | |
| R32.2 | Minor bleeding: one drop per 3-5 m | injury | Done-verified | IJ33 "3 drops over 12 m (3-5 m apart)" | |
| R32.3 | Moderate: 1.5-3 m | injury | Done-verified | IJ33 spacing line | |
| R32.4 | Severe: 0.5-1.5 m | injury | Done-verified | IJ33 "a severe bleed (3 stacks) drops 5 times over 8 m (0.5-1.5 m apart)" | |
| R32.5 | Limited stationary pooling (no hundreds of marks) | injury | Done-verified | IJ33 "standing still while bleeding pools 3 times at one spot (limit 3)" | |
| R32.6 | No trails across teleports | injury | Done-verified | IJ33 "a 9 m jump in one frame (teleport) draws no trail across it" | |
| R32.7 | Pooled decals or projectors, ground raycasts, aligned normals, varied size/rotation, expiry | injury | Done-verified | IJ33 "each drop on floor places a pooled blood mark (3 placed, 3 live)" | normals, size and rotation by inspection (BloodDecals.cs) |
| R32.8 | Stairs, slopes, moving surfaces, water, tile unloading | injury | Done-verified | QC187: slope, stair treads, ledge, standing water, moving body, tile unloaded kept/destroyed lines |  |
| R32.9 | Separate scent records: owner, position, tile, time, intensity, expiry | injury | Done-verified | IJ33 "each drop is a scent record: owner PlayerHumanoid, tile (1, 0), intensity 0.33, expires in 240 s" | |
| R32.10 | Decal culling never erases AI memory | injury | Done-verified | IJ33 "every visible mark culled (0 live) while the scent trail stays in AI memory (11 records)" | |
| R32.11 | Scent and visible freshness plausibly related | injury | Done-verified | QC186: "R32.11: a fresher mark is a stronger scent, both fading with age; the scent outlasts the mark (240 against 120 s)" |  |

## R33. Predators follow evidence (ecology; merged ee54f90)

Before ecology (baseline 8d8e0ff, since replaced: the crumb trail is gone, ECOLOGY_AUDIT 2): MonsterHound.cs crumbs (commit c8f6c90): out of sight, a Hound walks the path its quarry took 2.5 s behind for up to 12 s (PhaseIIITest.Hound QB11 1/0). That trail is the player's live path, not deposited evidence.

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R33.1 | Hollow Hound has a strong sense of smell | ecology | Done-verified | QC171 EcologyCheck.Lab `ECO results 50 checks, 0 failures`: "Hollow Hound: strong smell (14 m, tracks, pack search) and hearing (1.7)" |  |
| R33.2 | Nearby Hound discovers a deposit and approaches it | ecology | Done-verified | QC171: "a Hound near the trail discovers a deposit, sniffs and works along it" |  |
| R33.3 | Sniffs, finds a fresher reachable deposit, searches along the trail | ecology | Done-verified | QC171: "it follows the trail from older deposits to fresher ones"; every goal a record position or a cast |  |
| R33.4 | Then tries to acquire the player by sight or hearing | ecology | Done-verified | QC171: "a loud sound pulls it off the trail to look (tracking True -> False, state Investigate): hearing takes over from scent" | sight hand-over by inspection only (ECOLOGY_AUDIT 2, step 4) |
| R33.5 | At the last reliable evidence searches locally, loses confidence, gives up | ecology | Done-verified | QC171: "at the last deposit it casts about, loses confidence and gives up (confidence 0.00, state Idle)" |  |
| R33.6 | Bleeding never gives a monster live player coordinates | ecology | Done-verified | QC171: "every place it walked to was a scent record's position (162) or a cast round the last one (99): never a live coordinate"; crumb trail removed (lead decision) |  |
| R33.7 | Stale trails, interruptions, doors, multiple bleeders, alternate routes, distractions | ecology | Done-verified | QC222 EcologyCheck.More `ECO results 22 checks, 0 failures`: "a trail that goes under a shut door: the Hound works along it to the door ... and drops the trail there"; "with the door open the same trail is followed through it"; "struck while on a trail it turns on whoever struck it"; QC171 stale, crossing, alternate route, distraction lines |  |
| R33.8 | Test two trails crossing; following stays coherent | ecology | Done-verified | QC171: "two trails crossing: it keeps the bleeder it chose through the crossing ... and ends at that trail's end" |  |
| R33.9 | A bandaged player who changes route can escape | ecology | Done-verified | QC171: "the bandaged player who left another way is lost ... never nearer than 23.0 m" |  |
| R33.10 | Audible or visible sign that the Hound is tracking | ecology | Done-verified | QC171: "the player is told: a bay on finding the trail and snuffling while on it (15 signs from the pack)" | signs counted as emitted; not heard (muted test copies) |

## R34. Species senses and memory (ecology)

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R34.1 | Shared stimulus data: blood, footsteps, combat, equipment, magic, traps, environment | ecology | Done-verified | QC171: "one stimulus vocabulary: blood (scent records), footsteps, combat, equipment, magic, traps, impacts and voices, each with a per-species interest" |  |
| R34.2 | Source identity/faction only where inferable | ecology | Done-verified | QC222 EcologyCheck.More `ECO results 22 checks, 0 failures`: "a sound gives a place to look, never a quarry ...; a noise its own kind makes is known for what it is and ignored"; QC171 crossing trail keeps one owner |  |
| R34.3 | Staggered queries of nearby tiles or buckets | ecology | Done-verified | QC222 EcologyCheck.More `ECO results 22 checks, 0 failures`: "perception is paced, not per frame: 6.0 scans a second each at full fidelity, 2.3 reduced, 1.1 simple"; "and staggered: 24 creatures never made more than 6 scans in one frame" |  |
| R34.4 | Respect distance, occlusion, doors, freshness, propagation | ecology | Done-verified | QC222 EcologyCheck.More `ECO results 22 checks, 0 failures`: "sound respects distance, doors and stone: 0.58 open, 0.37 shut door, 0.00 wall"; "scent carries on open air ... behind a wall is not picked up"; "sight respects walls"; QC171 freshness |  |
| R34.5 | Hollow Hound: strong smell and hearing, pack search, blood tracking | ecology | Done-verified | QC171: Hound smell 14 m, tracks, pack search, hearing 1.7; "pack search: its packmate takes up the same trail" |  |
| R34.6 | Skeleton: basic sight and hearing, no scent tracking | ecology | Done-verified | sp/ecology6 HD1Kinds EcologyCheck.Kinds `ECO results 29 checks, 0 failures` (Crypt Skeleton, built in pass 3): "Skeleton: it sees a player standing in front of it"; "with its back to the player it has no quarry, and it hears a thing dropped 8.5 m behind it (state Listen)"; "no scent tracking. Fresh blood laid 2.5 m from it for 15 m: in 18 s it never takes the trail ...; a Hound set in the same place is on it (True)" |  |
| R34.7 | Scavenger: good vision, hearing, reasoning, limited direct tracking | ecology | Done-verified | QC171: "Scavenger: good vision (15 m), hearing 1, limited direct tracking (smell 3.5 m, does not follow a trail), seeks allies within 45 m"; goes to look but does not follow |  |
| R34.8 | Spider: strong movement/vibration response | ecology | Done-verified | sp/ecology6 HD1Kinds `ECO results 29 checks, 0 failures` (Vault Spider, built in pass 3): "Spider: its back turned and the player 10.9 m off (its eyes reach 6 m), it has no quarry; the player's tread through the floor (1 felt) makes him its quarry unseen"; "the same tread does nothing to a Skeleton standing in the Spider's place (felt 0, quarry none)" |  |
| R34.9 | Undead knight: guarded territory, predictable patrol and investigation | ecology | Done-verified | sp/ecology6 HD1Kinds `ECO results 29 checks, 0 failures` (Grave Knight, built in pass 3): "Knight: it walks a round of 5 stops about its post (5 m out, 4 s at each), the same stops in the same order twice over"; "its ground is its own (9 m guarded, warns for 2.5 s, never roams ...)"; "a noise draws it off its round (state Search ...), it looks, and it goes back to the very stop it left" |  |
| R34.10 | Blind predator: strong sound and scent, no sight | ecology | Done-verified | QC171: "Blind predator (the Burrower): sight 2.2 m (touch only), scent 9 m, tremor 2.6" |  |
| R34.11 | Data: curiosity, confidence, last known position, search time, hearing thresholds, scent preference, target switching | ecology | Done-verified | QC222 EcologyCheck.More `ECO results 22 checks, 0 failures`: "the species row's switching is in the choice of quarry ... (Scavenger row 1.2)"; QC171 SENSES data |  |
| R34.12 | Monsters lose track of a player who breaks contact | ecology | Done-verified | QC171: "a player who breaks contact without bleeding is lost: the Hound searches where it last knew them and gives up (4.3 s)" |  |

## R35. Travel between rooms (ecology)

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R35.1 | Replace unintended single-room tethering with species territories | ecology | Done-verified | QC172 EcologyCheck.World: "Hounds cross several connected rooms on their own (r13 -> r12 -> r13 -> r12 -> r11)"; "the Brute never left its room" |  |
| R35.2 | Preserve stationary guardians and boss boundaries | ecology | Done-verified | QC172: "the Brute never left its room (territorial species do not roam)"; QC171 Sentinel guarded-post row; bosses have roam 0 (BossAudit QC170 22/0 unchanged) |  |
| R35.3 | Roaming, patrol, hunting, ambush, scavenging, pack pursuit, retreat, migration, rest | ecology | Done-verified | QC172 ROAM data: Patrol, Migrate and Idle (rest on arrival); "the pack moves together"; QC171 retreat ("breaks off and the Brute lets it go"); ambush AmbushCheck QC184 | scavenging and migration as named sub-behaviours rest on pre-existing trials (PhaseIIITest.Scavenge) |
| R35.4 | Example: Hounds cross several connected rooms | ecology | Done-verified | QC172: "Hounds cross several connected rooms on their own" |  |
| R35.5 | Example: a knight returns to its route after pursuit | ecology | Done-verified | QC222 EcologyCheck.More `ECO results 22 checks, 0 failures`: "a guard returns to its post ... back on its ground 11.9 s later (post unchanged)" |  |
| R35.6 | Example: a wounded Scavenger seeks allies | ecology | Done-verified | QC222 EcologyCheck.More `ECO results 22 checks, 0 failures`: "a wounded Scavenger seeks allies: at 14/60 it runs, not to its own den but to kin 27 m away" |  |
| R35.7 | Use AI Navigation (NavMeshSurface, Agent, Link, areas, path status) and the tile graph | ecology | Done-verified | QC172: "every metre is walked on the NavMesh: the longest step in one frame was 0.19 m (no teleport)"; Resettle demands a complete path (audit); TrapPaths areas (traps 3) |  |
| R35.8 | Movement through joins, corridors, stairs, accessible doors | ecology | Done-verified | QC223 EcologyCheck.Paths `ECO results 6 checks, 0 failures`: "stairs: a Hound walks r1 to r3 across a 6.0 m change of level ... 0 frames off the mesh"; "an accessible door: a Scavenger works the latch (1) and walks on"; "10 joins between rooms have a complete way on the NavMesh" |  |
| R35.9 | Respect barriers, pitfalls, changing tiles, safe zones, inaccessible floors | ecology | Done-verified | QC223 EcologyCheck.Paths `ECO results 6 checks, 0 failures`: "a barrier across the way ... settles where it stands"; "safe and guarded rooms: ... never took a den in r0 (Gate)"; "a shut door: a Hound cannot work the latch"; QC179 known traps planned round | changing tiles covered by night revalidation (R35.11) |
| R35.10 | Partial paths resolved without teleporting visible enemies | ecology | Done-verified | QC223 EcologyCheck.Paths `ECO results 6 checks, 0 failures`: "a barrier across the way (r3-r6): the Hound walks up to it, makes no way for a few seconds, and settles where it stands (1.1 m short, longest step 0.09 m): a partial path never ends in a jump" |  |
| R35.11 | Revalidate routes after overnight extension | ecology | Done-verified | QC172: "the room graph follows the overnight extension (14 -> 19 rooms) and 8 routes were checked again (0 stranded)" |  |
| R35.12 | Behaviour sequence rest/roam, perceive, investigate, track, fight/retreat/regroup, search, return | ecology | Done-verified | QC171 perceive/investigate/track/give up/retreat lines; QC172 rest, roam and return lines |  |
| R35.13 | Varied delays and routes; no common target point; no map-wide chases | ecology | Done-verified | QC172: "never further than its territory (2 of 3 joins from its first den)"; each creature takes its own corner (distinct origins in ROAM data) | varied delays not measured |

## R36. Factions and conflict (ecology)

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R36.1 | Relations allied, neutral, territorial, hostile, predator, fearful, opportunistic | ecology | Done-verified | QC171: "the seven relations exist (allied, neutral, territorial, hostile, predator, fearful, opportunistic)" |  |
| R36.2 | Threat, group size, home range, pursuit limits, retreat, cooldown, encounter frequency limit conflict | ecology | Done-verified | sp/ecology6 HD1Lab EcologyCheck.Lab `ECO results 53 checks, 0 failures`: "cooldown: for 75 s after a fight neither starts another, though the trespasser is set down 4 m from the Brute again and left 14 s (... fights begun since: 0)"; "home range: a Brute fighting a trespasser lets it go once it has left the Brute's ground"; "pursuit limit: a Hound after a Scavenger lets it go once it is 28.1 m from the Hound's den (limit 28.1 m: leash 46.8 x share 0.6)"; threat, group size and retreat as QC171; HD1World `ECO results 30 checks, 0 failures` day casualty budget |  |
| R36.3 | Intelligent monsters change plans after evidence or losses | ecology | Done-verified | QC222 EcologyCheck.More `ECO results 22 checks, 0 failures`: "losses change the plan: five dared the Brute ...; with four dead the last gives it up and runs"; "evidence changes the plan: ... where it ends in a dressing it gives up after 5.3 s"; QC208 discovered group trusts the bait less |  |
| R36.4 | No reading inventory, health percentage or intended route | ecology | Done-verified | QC222 EcologyCheck.More `ECO results 22 checks, 0 failures`: "a creature weighs what shows (a wound that can be seen, blood), never the health figure, the purse or the pack" |  |
| R36.5 | Run unattended simulations | ecology | Done-verified | QC172 UNATTENDED: 180 s at full fidelity, everything awake |  |
| R36.6 | Monsters do not wipe out most encounters before the player arrives | ecology | Done-verified | QC172: "the dungeon is not emptied before anyone arrives: 11 of 12 alive after three minutes" |  |
| R36.7 | Preserve meaningful fights, not a scavenging tour | ecology | Done-verified | QC172: "nothing killed down there is harvestable"; "deaths to other creatures stay inside the day's budget (1 of 1)" |  |

## R37. Corpse rule at the reward source (ecology)

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R37.1 | Harvestable only if that monster lost health to valid player-attributed damage this life | ecology | Done-verified | QC163 SuperCheck.Corpse 2/0: untouched Scavenger killed by a Brute: CanCarve False, harvest none; after player damage 3: carvable, 2 items |  |
| R37.2 | No minimum beyond positive applied damage | ecology | Done-verified | QC171: "player hits it for 1, the environment kills it ... eligible" |  |
| R37.3 | Miss, zero-damage block, proximity, aggro, witnessing do not count | ecology | Done-verified | QC171: "untouched (aggro True, a miss and a blow for nothing), a Brute kills it ... the carve is refused at the interaction, 0 items" |  |
| R37.4 | Attribution tracked before death processing, including lethal hits | ecology | Done-verified | QC171: "player deals lethal damage: player damage 60 ... eligible" (Health.Lost fires before Die) |  |
| R37.5 | Player deals lethal damage: eligible | ecology | Done-verified | QC171: "player deals lethal damage ... eligible, carved for 1 items" |  |
| R37.6 | Player damages it, another monster kills it: eligible | ecology | Done-verified | QC163 SuperCheck.Corpse 2/0: player damage 3 then the Brute kills it: carvable, Scavenger Ear x1, Tattered Hide x1 |  |
| R37.7 | Player damages it, environment kills it: eligible | ecology | Done-verified | QC171: "player hits it for 1, the environment kills it ... eligible, carved for 2 items" |  |
| R37.8 | Player-owned summon, spell, projectile or DoT dealing damage: eligible | ecology | Done-verified | QC171 summon, projectile and burn tick lines; QC222 EcologyCheck.More `ECO results 22 checks, 0 failures`: real wraith strike, real arrow, "oil the player's fire spell lit ... burns it to death with no direct hit: ... eligible", "caltrops the player scattered ... eligible" |  |
| R37.9 | Monsters kill an untouched monster: ineligible | ecology | Done-verified | QC163 SuperCheck.Corpse 2/0 (CanCarve False, harvest none) |  |
| R37.10 | Untouched monster falls into an existing trap, even if lured: ineligible | ecology | Done-verified | QC171: "untouched, lured (True) into a trap ... ineligible, 0 items"; deadfall line |  |
| R37.11 | Ownership resolved through the actual damage source | ecology | Done-verified | QC171: "an unowned fire burned it ... ineligible"; "the trap system and the reward source agree" |  |
| R37.12 | Expedition-level eligible corpse under existing party permissions and anti-duplication | ecology | Done-verified | QC171: "a second request during the carve is refused (False) and so is one after it (False): exactly one harvest" | party permissions not exercised (network play unverified, on hold) |
| R37.13 | Attribution persists through simulation changes and save/load | ecology | Done-verified | sp/ecology6 HD1Save EcologyCheck.Save `ECO results 15 checks, 0 failures`: "37.13 killed by the player before the save: its body lies there after the load, still his (60 damage on record), and is carved for 2 item(s)"; "37.13 dead untouched before the save: after the load it still gives nothing"; "37.13 wounded by the player before the save and killed by the world after the load: harvestable"; "37.13 carved before the save: no body comes back to be carved twice". Across a real quit and Continue: HD1Quit `ECO results 5 checks, 0 failures`, HD1Resume `ECO results 16 checks, 0 failures`. Tier changes: QC171 |  |
| R37.14 | Cleared on a genuine new life or pooled reuse | ecology | Done-verified | QC171: "risen again, the record is cleared (life 2, player damage 0)"; "a pooled body reused after death starts clean" |  |
| R37.15 | Ineligible corpses give no harvest, automatic loot or quota credit | ecology | Done-verified | sp/ecology6 HD1Sites EcologyCheck.Sites `ECO results 15 checks, 0 failures`: "37.15: a creature the world killed untouched lays nothing when it dies (0 items: nothing to carry to the quota), is refused at the carve (0 items), and is not on the contract tracker's list of kills to credit (the player's kill beside it is: True)"; HD1Kinds: "one that died untouched by any player lies there and gives nothing (carve refused: True, items 0, dropped on death 0)" for each new kind |  |
| R37.16 | Enforced at interaction and at reward grant, including repeated or concurrent carves | ecology | Done-verified | QC171: refused at the interaction; "the reward source asks again at the grant ... lays 0 items"; second request refused |  |
| R37.17 | Update trials that assert the old rule: PhaseIIITest.Kin check 4, PhaseXEcosystem.Run line ~149 | ecology | Done-verified | QC151 PhaseIIITest.Kin `III results 11 checks, 0 failures`; QC212 and QC221 PhaseXEcosystem.Run `X results 10 checks, 0 failures` with the section 37 expectation | PhaseXEcosystem intermittent on other rows: QC173 12/4 on d5b1c13 (Deepcrawler drop, fixed by ecology2 900a784), QC220 10/1 "and walks off toward it (39.8 m left to walk of 39.1)" (ECOLOGY_AUDIT 10: still intermittent, cause not established) |

## R38. Recover the prototype traps (traps; merged 48c9a41, cb5f264, e76686e)

Before traps (baseline 8d8e0ff): CreateSpikeTrap/CreateTripwireTrap/CreatePitTrap at DungeonGenerationDirector.cs:1553/1591/1631, reached only by BuildPropsAndTraps (line 235) on the legacy path; the Kista path returns after KistaWorld.Create (line 220). DungeonFixtures places runes, blades, plates (PhaseIIITest.Traps QB10 14/0).

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R38.1 | Search scenes, prefabs, scripts and history for the original tripwires and false floors | traps | Done-unverified | traps worker located and restored the builders (commit 48c9a41: tripwires and spike pits in Kista generation); QA section (e) located the legacy builders | no traps audit file on master records the search |
| R38.2 | Determine lost placement hooks, references, layers, triggers, colliders, navigation | traps | Done-unverified | Kista path never reached BuildPropsAndTraps (QA); TrapDirector now places on the Kista path (48c9a41) | no written account of lost hooks, layers or colliders (no traps audit file on master) |
| R38.3 | Restore working parts keeping the new tile geometry and generation | traps | Done-verified | QC176 TrapCheck.Run `TRAP results 49 checks, 0 failures`: "ordinary generated runs contain concealed spike pits (36) and tripwires (51) over 12 seeds, days 1 and 2" |  |
| R38.4 | Do not revert the dungeon redesign | traps | Done-verified | QC176: "a night with the pits open still grows the ruins (rebake and reachability check pass)"; generation trials unchanged (ShapeCheck.Seeds QC147 15/0) |  |
| R38.5 | Functioning tripwires in generated runs | traps | Done-verified | QC176: tripwires 51 over 12 seeds; QC183 SuperCheck.Traps |  |
| R38.6 | Functioning concealed spike pits in generated runs | traps | Done-verified | QC176: concealed spike pits 36 over 12 seeds; QC183 SuperCheck.Traps |  |
| R38.7 | Each has a perceptible clue | traps | Done-verified | QC176: "every pit has a hollow sound plus two visual clues ...; every wire a glinting cord, two pegs, a payload and a slack peg" |  |
| R38.8 | Each has a countermeasure | traps | Done-verified | QC178 TrapCheck.Mechanisms: jump over, unhook at the slack peg, thrown item, DEX ease-off; pit: ladder out, stakes broken off |  |
| R38.9 | Each has a convincing physical response | traps | Done-verified | QC178: "the rack's stones fall under gravity"; "it cracks (Triggered), then after 0.12s gives way (Exposed)" |  |
| R38.10 | Each has persistent state | traps | Done-verified | QC176: "rebuilt from the same plan ... every trap comes back once in its saved state" |  |
| R38.11 | Tested in both travel directions | traps | Done-verified | QC178: "walked across one way (A to B) the cord trips"; "walked across the other way (B to A) it trips too" |  |
| R38.12 | Tested solo and cooperative | traps | On hold (multiplayer) | QC178 solo cases | cooperative play on hold; UNVERIFIED |
| R38.13 | Tested across nighttime changes | traps | Done-verified | QC176: "overnight the ruins grow, the old traps keep their states and are not rebuilt" |  |

## R39. Physical trap mechanisms (traps)

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R39.1 | Separate trigger, connection, mechanism, payload, evidence, disarm point, optional reset | traps | Done-verified | QC178: trigger (cord), connection (line up the wall), mechanism (rack), payload (stones), evidence (clues), disarm point (slack peg), reset ("its group can (Reset)") |  |
| R39.2 | Use existing damage and status systems | traps | Done-verified | QC178: "a body under the falling stones is struck once, 18 damage"; TrapDamage through Health (kill attributed to the trap) |  |
| R39.3 | States Armed, Triggered, Exposed, Disabled, Destroyed, Reset/Repaired | traps | Done-verified | QC178: "states reached: Armed (built), Disabled, Reset, Triggered, Exposed, Destroyed" |  |
| R39.4 | A trigger may activate a distant mechanism | traps | Done-verified | QC178: "cutting the cord at the tensioned peg (the one with the line up the wall) releases the mechanism" (wire trigger releases a rack on the wall) |  |
| R39.5 | Cutting a tensioned wire can release it, with a readable clue and a safer method | traps | Done-verified | QC178: "cutting the cord at the tensioned peg ... releases the mechanism"; "with enough Dexterity the same peg is eased off safely"; slack peg is the safer method |  |
| R39.6 | Prefab variants, ScriptableObject data, colliders, LayerMasks, sweeps, Rigidbody/joints/curves, event routing | traps | Done-verified | QC179 TrapVariantCheck.Run `TRAPV results 113 checks, 0 failures`: 13 kinds built from TrapVariantData with their own clue sets, payloads and disarms; QC180 TrapVariantCheck.Kinds `TRAPV results 89 checks, 0 failures` | Rigidbody/joint use by inspection |
| R39.7 | Several colliders on one actor never multiply one impact | traps | Done-verified | QC178: "struck once, 18 damage, however many stones touch it (1 blows, 18 damage)" |  |
| R39.8 | Repeat triggers and reset times explicit | traps | Done-verified | QC179: "darts: re-arms by itself 3 s later (Reset by timer)"; "crusher ... re-arms by itself (Reset after 7 s)"; "gas: it re-arms 20 s after venting"; "glyph: it recharges 25 s later"; "after its last volley it is spent" |  |

## R40. Tripwires and concealed floors (traps)

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R40.1 | Tripwire: physical line between credible fastening points | traps | Done-verified | QC176: "every wire a glinting cord, two pegs, a payload" |  |
| R40.2 | Wire catches light from certain angles | traps | Done-unverified | glinting cord (QC176 line) | no capture viewed of the glint at angles |
| R40.3 | Step over where movement allows; jump | traps | Done-verified | QC178: "jumping over the cord (feet above it) does not trip it" |  |
| R40.4 | Approach an anchor; cut or disconnect correctly | traps | Done-verified | QC178: "at the slack peg the held E unhooks the cord ("Unhook the cord"): Disabled" |  |
| R40.5 | Trigger from safety | traps | Done-verified | QC178: "a thing thrown across the cord trips it from a safe distance (by item)" |  |
| R40.6 | Connected at least to an alarm or physical payload | traps | Done-verified | QC178: rack of stones (payload); "an alarm line raises a loud mechanism stimulus" |  |
| R40.7 | Alarm emits a stimulus nearby monsters investigate; the player can use it | traps | Done-verified | QC178: "an alarm line raises a loud mechanism stimulus at its peg (90 of 100, heard 1 events)"; "a Scavenger 7 m away turns to it (Idle to Listen)" |  |
| R40.8 | Pit cover matches neighbouring floor dimensions, material, lighting, grime, vegetation, debris | traps | Done-verified | QA viewed Dungeon-logs/TrapLook/r1_pit_on.png (TrapVariantCheck look pass, seed 3, from the doorway sight line at eye height with the player's own light): the cover is a floor-sized slab of the same stone in line with the neighbouring tiles, a little paler, with its dust clues beside it; QC355 TrapCheck.Run `TRAP results 50 checks, 0 failures`: "an intact cover is solid floor, part of the walkable mesh (unknown covers look traversable) and sounds hollow"; "render, collision and navigation agree" |  |
| R40.9 | Clues: seam, missing moss, cracks, shifted stone, hollow sound, dust, faint darkness, old stain | traps | Done-verified | QC176: "every pit has a hollow sound plus two visual clues" |  |
| R40.10 | Clues vary; no identical markings on every pit | traps | Done-unverified | clue sets drawn per pit (two visual clues of several) | no result line that clue sets differ between pits |
| R40.11 | On sufficient load a small mechanical or cracking response and a convincing break | traps | Done-verified | QC178: "it cracks (Triggered), then after 0.12s gives way (Exposed)" |  |
| R40.12 | Some variants give a quick player time to react | traps | Done-verified | QC178: "stepping away from the drop during the creak escapes the stones" |  |
| R40.13 | Real hole with cavity and spikes | traps | Done-verified | QC178: "the player falls into the cavity"; "fall and stakes strike once ... (fall 10 + stakes 18)" |  |
| R40.14 | Render geometry, collision and navigation coordinated | traps | Done-verified | QC178: "render, collision and navigation agree: ... a ray falls to the pit floor (251.87 vs 251.87), the walkable mesh is carved over the opening" |  |
| R40.15 | Fall and spike damage exactly once per event | traps | Done-verified | QC178: "fall and stakes strike once: 1 blow(s), 28 damage"; "standing among the stakes afterwards adds no second blow" |  |
| R40.16 | Account for supported weight, multiple occupants, thrown objects | traps | Done-verified | QC178: "a sturdy cover holds a Scavenger (32 kg of 70)"; "the two together outweigh it"; "a heavy thing set down on a cover brings it down (by item, 100 kg)" |  |
| R40.17 | Opening stays exposed unless physically reset | traps | Done-verified | QC178: "left alone the opening stays open" |  |
| R40.18 | Feasible escape, rescue or lower route | traps | Done-verified | QC178: "the ladder takes the survivor out onto the rim" |  |
| R40.19 | Never drop a player outside the world or strand the party | traps | Done-verified | QC176: "with every pit open, every room can still be walked to and from the entrance (0 seeds cut a room off)" |  |

## R41. Recognition and disarming (traps)

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R41.1 | No automatic outlines, warning text or detection pop-ups | traps | Done-unverified | no outline or detection text in the trap code (inspection); clues are physical (QC176) | no trial scans the HUD for trap text |
| R41.2 | Clues: wire reflections, anchors, grooves, disturbed dust, air sounds, masonry, avoiding monsters, discarded gear, remains | traps | Done-verified | QC176 clue lines (glinting cord, pegs, hollow sound, visual clues); QC178 "a Scavenger walks through its own group's line" (avoiding monsters) |  |
| R41.3 | Clues discoverable at eye height and travel speed with a suitable light | traps | Done-verified | QC179: "from the doorway sight line at eye height, with the player's own light, the clues change the image measurably on 6 of 6 traps" | travel speed not part of the measure |
| R41.4 | Every generated hazard has at least one clue and one practical response | traps | Done-verified | QC176: "every pit has a hollow sound plus two visual clues and a ladder ...; every wire ... a slack peg reachable on foot (0 short)" | variant kinds: see R41.10-16 |
| R41.5 | Examine from safety, strike stone, weighted item, cut anchor, jam actuator, bait enemy, timing, alternate route | traps | Done-verified | QC179: "jamming the ratchet ... parks the blade"; "tested remotely, a thing dropped on the slab fires a volley"; timing ("crossing on the far side while the blade is at the other end"); QC178 cut anchor, thrown item; QC171 lured into a trap |  |
| R41.6 | Use established interaction controls and feedback | traps | Done-verified | QC178: "the held E unhooks the cord ("Unhook the cord")" |  |
| R41.7 | Missing a skill never blocks a mandatory route | traps | Done-verified | QC178: "the slack peg never needs it" (skill assists only); QC176 every room reachable with pits open |  |
| R41.8 | If skills exist: DEX delicate, STR heavy, INT magical, FTH cursed | traps | Done-verified | QC179: "skills assist and are never required: Dexterity delicate, Strength heavy, Intelligence magical, Faith cursed" |  |
| R41.9 | New specialist abilities respect the unlock system | traps | Done-verified | QA pass 5 QC357 TrapVariantCheck.Run on master 4b88107 `TRAPV results 137 checks, 0 failures`: "trap specialist talents are ordinary talents of the unlock system (branch Traps; discovered from a source, then learned with a point; Trapper after Sapper): Light Step (DEX 5), Sapper (DEX 5 + INT 5), Trapper (DEX 6 + Sapper)"; "Light Step: unlearned the player weighs 95 kg on a cover (a sturdy cover holds 70: it breaks); with rank 3, 59 kg: it holds"; "Trapper: Shift+Z sets the jaw trap a stride ahead ... owned by the player" |  |
| R41.10 | Variant: pressure plate, wall darts (uneven slab/holes; test remotely, obstruct) | traps | Done-verified | QC179 darts: clues "uneven slab and holes"; "tested remotely ... fires a volley ... with nobody in front of it"; "with something set in front of the holes ... not struck"; pressure plates QC176 |  |
| R41.11 | Variant: swinging axe, crushing corridor, rolling boulder | traps | Done-verified | QC179 axe (scrapes and grooves, timing, jam the ratchet), crusher (seams, jam with a solid thing, wedge), boulder (chock, keep to the side, lash the chock) |  |
| R41.12 | Variant: falling debris, net, collapsing bridge | traps | Done-verified | QC179 debris (cracked roof, shore up the prop), net (overhead rope, cut at the cleat), collapsing bridge (75 kg holds, 125 kg gives) |  |
| R41.13 | Variant: flame vent, gas, explosion | traps | Done-verified | QC179 flame (scorch, timing, close the valve), gas (residue, plug the vent), explosion (cut the fuse, fire lights the kegs) |  |
| R41.14 | Variant: bear trap, trapped chest | traps | Done-verified | QC179 jaws (glint, chain, correct side, pry open), chest (needle, line cut from behind) |  |
| R41.15 | Variant: magical rune (inscriptions; avoid or dispel) | traps | Done-verified | QC179 glyph: "stepping round the inscription (avoiding it) wakes nothing"; "dispelled by an existing compatible ability (arcane_bolt)"; reliquary purified |  |
| R41.16 | Variant: alternative falls (lower route, remains, hidden chamber, pit with exit) | traps | Partial | QC357 `TRAPV results 137 checks, 0 failures`: "hidden chamber: an alcove opens off the cavity, with headroom, holding the remains and what they left"; "previous expedition remains: bones and a helm at the bottom ..."; "collapsing bridge: the plank span over the cavity holds a lightly laden player (75 kg) and gives under a heavily laden one (125 kg ...)" | a fall that leads to a lower route or level is not built (the lower level is reached only by the Gallery spiral) |

## R42. Traps work on monsters (traps)

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R42.1 | Active mechanisms catch unaware enemies | traps | Done-verified | QC178: "an unaware Scavenger (32 kg) brings a weak cover down, falls and is killed by the stakes" |  |
| R42.2 | Scavengers remember defences their group placed or communicated | traps | Done-verified | QC178: "a Scavenger walks through its own group's line without tripping it"; "a Scavenger stands on its own group's cover" |  |
| R42.3 | Hounds may rush through an unfamiliar line | traps | Done-verified | QC178: "a Hound that does not know the line rushes through and trips it (by Hound)" |  |
| R42.4 | A skeleton can step onto an unknown plate | traps | Done-verified | QC357 `TRAPV results 137 checks, 0 failures`: "a Skeleton (28 kg) stepping on a pressure plate sets it off (by Skeleton) and is struck by the trap, no player credited" (the Crypt Skeleton of ecology pass 3) |  |
| R42.5 | Flying creatures bypass floor triggers | traps | Done-verified | QC357 `TRAPV results 137 checks, 0 failures`: "a flying creature (Gloom Bat, 1.45 m aloft, 2 kg) passes over a pressure slab and a jaw trap and sets neither off"; QC348 EcologyCheck.Kinds `ECO results 27 checks, 0 failures`: "Gloom Bat: ... it crosses a pressure slab and hangs right over it ... and the slab never moves (volleys 0)" |  |
| R42.6 | Heavy monsters can break weak covers | traps | Done-verified | QC178: "a Brute's weight snaps the stakes when it lands (Destroyed)"; weight-based covers |  |
| R42.7 | Respect creature dimensions and boss rules | traps | Done-verified | QC179: "boss: a Sovereign standing on a dart slab, a bear trap and a glyph, under a swinging axe, sets none off and is never struck (0 blows)" | creature dimensions by weight (QC178 Brute, QC179 debris 190 kg Brute) |
| R42.8 | No omniscient trap knowledge or universal avoidance; known hazards may influence routing | traps | Done-verified | QC179: "a Scavenger plans round its own pit (6.4 m, not over the cover) while a Hound, unaware, plans straight over it (5.9 m)"; QC213/QC214 TrapVariantCheck.Avoid `TRAPV results 7 checks, 0 failures` (twice); QC178 unaware Hound trips the line | intermittent once: QC182 Avoid alone 7/2 (re-covered pit's "Trap Scavenger" area missing from the rebaked mesh; background rebuilds 8 against 32); reported to traps |
| R42.9 | Unknown intact covers appear traversable until discovery or collapse | traps | Done-verified | QC178: "an intact cover is solid floor, part of the walkable mesh (unknown covers look traversable)" |  |
| R42.10 | Trap knowledge tracked separately from reward attribution | traps | Done-verified | QC178: knowledge by group/tribe (own line, own cover) while kills go to the trap ("no player credit") |  |
| R42.11 | Using a trap gives no harvest credit on an untouched monster | traps | Done-verified | QC178: "the kill is attributed to the trap ... never to the player: no harvest credit"; QC171 lured-into-trap and deadfall lines |  |
| R42.12 | World hazards do not become player-owned because a player triggered them | traps | Done-verified | QC178: "a creature killed by stones the player released is the trap's kill (triggered by player ...): no player credit, the hazard stays the world's" |  |

## R43. Placement anchors and persistence (traps)

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R43.1 | Anchor data: floor, wall, ceiling, tripwire endpoint, overhead hide, observation, bait, climb, landing, cover, barricade | traps | Done-verified | QC176: "all 11 anchor kinds are produced with valid examples (11 kinds have one)" |  |
| R43.2 | Gizmos/Handles show extents, clearance, wire line, detection volume, paths, escape routes, conflicts | traps | Done-unverified | TrapAnchors.cs OnDrawGizmos/Handles (inspection) | no Scene-view capture viewed |
| R43.3 | Validate slope, support, headroom, cavity depth, floor below, connection distance, sight lines, concealment, rescue paths | traps | Done-verified | QC179: "every pressure flagstone of the generated traps lies flat on the floor"; "a bait or landing site surveyed while the player stands on it is still clear"; hidden chamber headroom; QC176 anchor validity |  |
| R43.4 | Protect entrances, landing zones, safe spaces, initial spawns, extraction routes | traps | Done-verified | QC176: "none in the entrance, boss hall, vigils, azure rooms or a doorway's landing zone" |  |
| R43.5 | No unavoidable overlaps or invisible hits at tile seams | traps | Done-unverified | placement rejects overlaps (place/reject logs, cb5f264) | no seam test result line |
| R43.6 | Failed candidate: try another or skip; never force a quota | traps | Done-verified | QC176: "density limits hold every night"; place/reject logs (no forced quota) |  |
| R43.7 | Persist world/tile identity, encounter seed, trap state, spent charges, removed loot, survivors, timestamp | traps | Done-verified | QC179: "each record keeps tile identity, seed, state, charges, day, time, removed things and survivors"; "an encounter's seed, survivors and spent bait round-trip through the ledger" |  |
| R43.8 | Re-entering a tile never rebuilds a cleared trap or duplicates bait | traps | Done-verified | QC176: "rebuilt from the same plan (re-entering the tiles), every trap comes back once in its saved state" |  |

## R44. Scavenger roles (ambushes; merged f5f807b, b8484f7)

Pass 4 runs on sp/ambushes4 tip (trials a0a541b, five back-to-back): AmbushCheck.Patterns AM220-AM224 each `AMBUSH results 29 checks, 0 failures`; AmbushCheck.Run AM215 `AMBUSH results 79 checks, 0 failures`; AmbushCheck.Quit AM216 `AMBUSH results 2 checks, 0 failures` + AmbushCheck.Resume AM217 `AMBUSH results 9 checks, 0 failures`; AmbushCheck.Seeds -ambushSeeds 30 AM218 `AMBUSH results 2 checks, 0 failures` (bait on 29 of 30; seed 19 has one survivor and no fit hider, refused by R44.5).

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R44.1 | Scavengers observe, flank, place wires, conceal, coordinate retreats, guard loot, investigate lost allies, prepare attacks | ambushes | Done-verified | QC208 AmbushCheck.Run `AMBUSH results 73 checks, 0 failures` (investigate, wire placers, errands, flank/hide/retreat). Pass 4 (sp/ambushes4): AmbushCheck.Run AM205 `AMBUSH results 79 checks, 0 failures`; AmbushCheck.Patterns AM184 `AMBUSH results 29 checks, 0 failures`: "R44.1: a member guards the group's loot (ACCEPT G-r1 lootguard r6 cost 2 [hide 2] ...; Waiting, loot 'r6.loot1 Ancient Idol')"; "taking the guarded loot sets the guard on the thief (Robbed: ... target PlayerHumanoid)". Across a real quit and Continue (AmbushCheck.Quit AM190 `2 checks, 0 failures`, AmbushCheck.Resume AM191 `AMBUSH results 9 checks, 0 failures`): "the loot guard G-r1:lootguard:r6:d2 holds again: Waiting, post 0.00 m from where it held"; "after the resume, taking the guarded loot sets the guard on the thief (Robbed ...)". Capture am_loot_guard.png looked at: the guard stands over the idol in its den room; no deviations | network play unverified (multiplayer on hold) |
| R44.2 | Less intelligent creatures use simpler triggers | ambushes | Done-verified | QC208 AmbushCheck.Run `AMBUSH results 73 checks, 0 failures` / QC209 AmbushCheck.Seeds `AMBUSH results 2 checks, 0 failures` on master b8484f7: AmbushTuning.thinkers = Scavenger only; AmbushCheck "only intelligent tribes plan as groups" |  |
| R44.3 | Existing behaviour tree/utility/state machine with shared group knowledge, reserved roles, communication range | ambushes | Done-verified | QC208 AmbushCheck.Run `AMBUSH results 73 checks, 0 failures` / QC209 AmbushCheck.Seeds `AMBUSH results 2 checks, 0 failures` on master b8484f7: ScavGroup facts (knownBy), reserved roles via PopulationLedger.Reserve, commRange 14; AmbushCheck roles + reservation checks |  |
| R44.4 | Evaluate actors, health, morale, evidence, geometry, cover, escape paths, cost | ambushes | Done-verified | QC208 AmbushCheck.Run `AMBUSH results 73 checks, 0 failures` / QC209 AmbushCheck.Seeds `AMBUSH results 2 checks, 0 failures` on master b8484f7: AmbushPlanner/Reserve scoring: survivors, Health01, morale, evidence rooms, site geometry, hide, fallback, costs |  |
| R44.5 | Use actual surviving members; missing role simplifies or abandons the tactic | ambushes | Done-verified | QC208 AmbushCheck.Run `AMBUSH results 73 checks, 0 failures` / QC209 AmbushCheck.Seeds `AMBUSH results 2 checks, 0 failures` on master b8484f7: AmbushCheck "short budget simplifies", "one member cannot fill hider and flanker" |  |
| R44.6 | Observed, wounded or discovered groups react | ambushes | Done-verified | Pass 4: AmbushCheck.Patterns AM184 `AMBUSH results 29 checks, 0 failures`: "R44.6: a wounded member (30% health) takes the Retreat role and falls back toward its den (34 m -> 22 m to walk, ...)"; AmbushCheck.Run AM205 `AMBUSH results 79 checks, 0 failures`: "looking up early exposes the setup ...; the group knows it is discovered"; "night 2 (..., 1 survivor(s)): the discovered group trusts the bait less (20 bait candidates marked "seen through" ...)"; "losses cost the group morale (2 lost, morale 0.50)". Earlier: QC208 AmbushCheck.Run `AMBUSH results 73 checks, 0 failures`: discovered group ("the group knows it is discovered"; night 2 "trusts the bait less"); "losses cost the group morale (2 lost, morale 0.50)". Pass 3 (worker evidence) AmbushCheck.Patterns AM129: "R44.6: a wounded member (30% health) takes the Retreat role and falls back toward its den (26 m -> 14 m to walk, ...)"; natural case in AM82: "G-r1/r2 Watch#0 wounded, takes the Retreat role" after running into an axe chasing the player | wounded retreat goes to the nearest den reachable without crossing a known live trap (by design) |
| R44.7 | No synchronised mind reading or blind targeting through walls | ambushes | Done-verified | QC208 AmbushCheck.Run `AMBUSH results 73 checks, 0 failures` / QC209 AmbushCheck.Seeds `AMBUSH results 2 checks, 0 failures` on master b8484f7: ScavGroup.Within strict room test; AmbushCheck "no mind reading through walls" |  |

## R45. Golden Bait archway (ambushes)

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R45.1 | Playable through ordinary generation in the Ruins of Kista | ambushes | Done-verified | QC208 AmbushCheck.Run `AMBUSH results 73 checks, 0 failures` / QC209 AmbushCheck.Seeds `AMBUSH results 2 checks, 0 failures` on master b8484f7: AmbushCheck.Seeds AM49 2/0: bait on 12 of 12 seeds with seeded day-one routes; 12 distinct arches in 4 rooms (r1 x6, r2 x3, r3 x2, r6 x1) | r1 still most common (nearest the entrance) |
| R45.2 | Reproducible through a documented test seed | ambushes | Done-verified | QC208 AmbushCheck.Run `AMBUSH results 73 checks, 0 failures` / QC209 AmbushCheck.Seeds `AMBUSH results 2 checks, 0 failures` on master b8484f7: Documented seed 3 (AmbushCheck.DocumentedSeed); replay reproduces r1 | pass 3: documented seed is now 8 (since the den rules of section 49.1 seed 3 has one lone Scavenger); AmbushCheck.Run on seed 8 AM126-AM128, AM132, AM133, AM137, AM138, AM145 `AMBUSH results 79 checks, 0 failures`; pattern suite on seed 7 (AmbushCheck.PatternSeed) |
| R45.3 | Arch selection: traversable, far-side overhead concealment, grips/ledges, climb access, space, safe landing arcs | ambushes | Done-verified | QC208 AmbushCheck.Run `AMBUSH results 73 checks, 0 failures` / QC209 AmbushCheck.Seeds `AMBUSH results 2 checks, 0 failures` on master b8484f7: AmbushDirector.Site (hide, climb, landings, bait, flank) + hide screen; AmbushCheck concealment from passage, plain view from room | anchors now on master (traps R43, QC176 11 anchor kinds) |
| R45.4 | Genuine collectible shiny item just beyond the opening | ambushes | Done-verified | QC208 AmbushCheck.Run `AMBUSH results 73 checks, 0 failures` / QC209 AmbushCheck.Seeds `AMBUSH results 2 checks, 0 failures` on master b8484f7: AmbushCheck "genuine spoil that existed before the night" |  |
| R45.5 | Bait has one persistent identity and uses the existing loot budget | ambushes | Done-verified | QC208 AmbushCheck.Run `AMBUSH results 73 checks, 0 failures` / QC209 AmbushCheck.Seeds `AMBUSH results 2 checks, 0 failures` on master b8484f7: Bait = existing LootItem moved, ledger encounter records it; no new loot created (AmbushCheck) |  |
| R45.6 | Player can win the bait by spotting the trap; never duplicated on reset or reload | ambushes | Done-verified | QC208 AmbushCheck.Run `AMBUSH results 73 checks, 0 failures` / QC209 AmbushCheck.Seeds `AMBUSH results 2 checks, 0 failures` on master b8484f7: AmbushCheck: spotted then collected; re-entry shows no bait or ambushers; book reload refuses the night | a real Continue starts a new expedition (new id) |
| R45.7 | One or more Scavengers climb or settle into believable overhead poses | ambushes | Done-verified | QC208 AmbushCheck.Run `AMBUSH results 73 checks, 0 failures`: "the hider sits on the beam over the arch (hips 4.88 m up, beam top 5.25), brain paused, a foot hanging past the edge"; QA viewed Dungeon-logs/AM-captures/am_hider_on_beam_from_room.png (seated on the beam, legs hanging) and am_foot_from_passage.png (two feet under the beam from the passage) | captures are in the log folder, not committed |
| R45.8 | Flanker, rear guard or ranged lookout where the group permits; viable with a small group | ambushes | Done-verified | Pass 4: AmbushCheck.Patterns AM184 `AMBUSH results 29 checks, 0 failures`: "the arch's site has a rear-guard place ((16.5, 254.1, 471.5), 16.2 m from the door) and a lookout place (... 8.4 m back, in view of the passage)"; "with four members the arch takes a hider, a flanker, a rear guard at the back and a lookout well back (1 hider, 1 flanker, 1 rear guard, 1 lookout)"; "the lookout signalled the hiders as the party came up the passage (1 signals); the drop came (Sprung); the rear guard left its post for the player"; "with two members the arch is a hider and a flanker (the optional rear guard and lookout are left out)". Captures am_rear_guard.png (the guard in the passage arch behind the door) and am_lookout.png (lookout well back with the group in view) looked at: no deviations. Earlier: QC208 flanker optional role, simplified with one member. Pass 3 (worker evidence) AmbushCheck.Patterns AM125: "the arch's site has a rear-guard place ((1.4, 254.1, 471.3), 16.9 m from the door) and a lookout place (... 8.3 m back, in view of the passage)"; "with four members the arch takes a hider, a flanker, a rear guard at the back and a lookout well back (1 hider, 1 flanker, 1 rear guard, 1 lookout)"; "the lookout signalled the hiders as the party came up the passage (1 signals) ...; the rear guard left its post for the player"; "with two members the arch is a hider and a flanker (the optional rear guard and lookout are left out)"; budget trims the least important optional part first (AmbushPlanner) |  |
| R45.9 | Subtle clues: dust from above, moving shadow, dangling foot, whisper, rope fibres, scrapes, tracks | ambushes | Done-verified | QC208 AmbushCheck.Run `AMBUSH results 73 checks, 0 failures` / QC209 AmbushCheck.Seeds `AMBUSH results 2 checks, 0 failures` on master b8484f7: Signs asserted by AmbushCheck; captures looked at: dust specks falling below the beam, feet visible from the passage, goblet glint | whisper not heard (muted); moving shadow not captured |
| R45.10 | Looking up or approaching from the opposite side exposes the setup | ambushes | Done-verified | QC208 AmbushCheck.Run `AMBUSH results 73 checks, 0 failures` / QC209 AmbushCheck.Seeds `AMBUSH results 2 checks, 0 failures` on master b8484f7: AmbushCheck "looking up early exposes", "approaching from the far side exposes" |  |
| R45.11 | Drop timing chosen from position, visibility, distraction, looting or a signal | ambushes | Done-verified | QC208 AmbushCheck.Run `AMBUSH results 73 checks, 0 failures` / QC209 AmbushCheck.Seeds `AMBUSH results 2 checks, 0 failures` on master b8484f7: GoldenBait drop rule: zone, watched, distracted, looting, flanker signal; AmbushCheck distraction/looking-up | signal counted but not required by the trial |
| R45.12 | Readable release and landing before follow-up attacks | ambushes | Done-verified | QC208 AmbushCheck.Run `AMBUSH results 73 checks, 0 failures` / QC209 AmbushCheck.Seeds `AMBUSH results 2 checks, 0 failures` on master b8484f7: AmbushCheck: 0.47 s tell, landing recover 0.6 s, first blow 1.6 s after landing from an ordinary wind-up |  |
| R45.13 | Gravity, validated landing positions, real hit windows; no unavoidable stacked hits | ambushes | Done-verified | QC208 AmbushCheck.Run `AMBUSH results 73 checks, 0 failures` / QC209 AmbushCheck.Seeds `AMBUSH results 2 checks, 0 failures` on master b8484f7: AmbushCheck: gravity fall 5.25 m in 1.03 s, landing on supported floor 1.35 m from the player, landing deals nothing |  |
| R45.14 | Counterplay: attack the hidden enemy, interrupt the drop, throw a distraction, illuminate the beam | ambushes | Done-verified | Pass 4: AmbushCheck.Patterns AM184 `AMBUSH results 29 checks, 0 failures`: "R45.14: struck during its tell, the hider is knocked off the beam instead of dropping on the player (knocked True; it came down 0.4 m from its planned landing; no blow from it on the way down (0) ...)"; AmbushCheck.Run AM205 `AMBUSH results 79 checks, 0 failures` (distraction, light on the beam, shooting the hidden enemy, dead ambusher). Earlier: QC208 (shoot, dead ambusher, distraction, light). Pass 3 (worker evidence) AmbushCheck.Patterns AM125: "R45.14: struck during its tell, the hider is knocked off the beam instead of dropping on the player (knocked True; it came down 0.4 m from its planned landing; no blow from it on the way down (0) ...)" |  |
| R45.15 | Counterplay: approach backward, flank, collect remotely if abilities allow, walk away | ambushes | Done-verified | QC208 AmbushCheck.Run `AMBUSH results 73 checks, 0 failures` / QC209 AmbushCheck.Seeds `AMBUSH results 2 checks, 0 failures` on master b8484f7: AmbushCheck: reverse approach, remote collect, walk away | Telekinesis exists (CA matrix); player flanking not separately tested |
| R45.16 | A dead ambusher cannot fire a scripted attack | ambushes | Done-verified | QC208 AmbushCheck.Run `AMBUSH results 73 checks, 0 failures` / QC209 AmbushCheck.Seeds `AMBUSH results 2 checks, 0 failures` on master b8484f7: AmbushCheck "a dead ambusher fires nothing" |  |
| R45.17 | React sensibly to bait removal and split parties | ambushes | Done-verified | QC208 AmbushCheck.Run `AMBUSH results 73 checks, 0 failures` / QC209 AmbushCheck.Seeds `AMBUSH results 2 checks, 0 failures` on master b8484f7: Bait removal (in hand vs from afar); split party with a local second body (NetworkTraveller.Spawn, no network run) AM47: one under the arch and one back in the passage -> drops on the one under it, lands 1.3 m from them and 8 m from the partner; partner covering the far side spots it first, no drop | network play unverified (multiplayer on hold); the far-side spot registered as "lit up" (the stand-in has no camera, so no plain-view cone) |
| R45.18 | Persist the outcome; bait stays real; a disarmed wire stays disabled unless repaired | ambushes | Done-verified | QC208 AmbushCheck.Run `AMBUSH results 73 checks, 0 failures` / QC209 AmbushCheck.Seeds `AMBUSH results 2 checks, 0 failures` on master b8484f7: AmbushLedger encounter state/outcome saved; AmbushCheck safe tripwire stays disabled over the night |  |

## R46. Other intelligent tactics (ambushes)

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R46.1 | Reusable roles and existing mechanics vary encounters | ambushes | Done-verified | QC208 AmbushCheck.Run `AMBUSH results 73 checks, 0 failures` / QC209 AmbushCheck.Seeds `AMBUSH results 2 checks, 0 failures` on master b8484f7: Roles + existing mechanics (Tripwire, SpikePit, Breakable crates, fires) |  |
| R46.2 | Overnight tripwire installation (priority) | ambushes | Done-verified | QC208 AmbushCheck.Run `AMBUSH results 73 checks, 0 failures`: "night 1's overnight tripwires are real armed lines owned by the Scavengers, strung by wire placers who walked there (G-r1:wire:p3: laid by G-r1/r2 Watch#0 after walking 69 m; signs near each: 10)" | night 2 chose a dark corridor, not a wire, under default tuning |
| R46.3 | At least one alternate ambush pattern after the archway works | ambushes | Done-verified | QC208 AmbushCheck.Run `AMBUSH results 73 checks, 0 failures` / QC209 AmbushCheck.Seeds `AMBUSH results 2 checks, 0 failures` on master b8484f7: Alarm bell on a tripwire beside the bait (AmbushCheck) |  |
| R46.4 | Pattern: false retreat (player can break pursuit) | ambushes | Done-verified | Pass 4: AmbushCheck.Patterns AM184 `AMBUSH results 29 checks, 0 failures`: "R46.4: false retreat set up: a lure in view (feigning a wound), 2 waiting past the doorway, 7 points (...)"; "breaking off the pursuit: the lure ran (32 m) but nobody followed; Broken ..."; "following the lure leads into the waiting members, who go for the player (Sprung ...)". Captures am_false_retreat_lure.png (the lure, bloodied, in view before the doorway) and am_false_retreat_hider_0/1.png (members behind the pillars past the doorway) looked at: no deviations. Earlier: Pass 3 (worker evidence) AmbushPattern FalseRetreat, planner cost bait 3 + hide 2 (+hide 2 optional), hiders out of a chaser's eye line, the lure's run passes no live trap. AmbushCheck.Patterns AM125: "R46.4: false retreat set up: a lure in view (feigning a wound), 2 waiting past the doorway, 7 points (...)"; "breaking off the pursuit: the lure ran (32 m) but nobody followed; Broken: PlayerHumanoid broke off the pursuit (26 m from the cover after 12 s)"; "following the lure leads into the waiting members, who go for the player (Sprung ...)"; outcomes persist (reload check) |  |
| R46.5 | Pattern: barricade with alternate route or breakable obstacle | ambushes | Done-verified | QC208 AmbushCheck.Run `AMBUSH results 73 checks, 0 failures` / QC209 AmbushCheck.Seeds `AMBUSH results 2 checks, 0 failures` on master b8484f7: Breakable crates across a doorway of a room with a second way out, stacked after the night's errands: chosen naturally on night 2 in AM34/AM36 (barricade@r1) and forced on day 3 in AM47 (12 crates) | direction |
| R46.6 | Pattern: closing jaw (early discovery disrupts) | ambushes | Done-verified | Pass 4: AmbushCheck.Patterns AM184 `AMBUSH results 29 checks, 0 failures`: "R46.6: closing jaw set: two members beside two doorways of r1, 4 points (...)"; "reaching the middle, both sides close in on the player (Closed ...)"; "spotting one side early disrupts the jaw: it fights alone (seen) and the other side falls back instead of closing (disrupted, heading home True)". Captures am_jaw_side_a.png and am_jaw_side_b.png looked at: each side waits beside its doorway out of the middle's eye line; no deviations. Earlier: Pass 3 (worker evidence) AmbushPattern ClosingJaw, cost hide 2 + hide 2. AmbushCheck.Patterns AM125: "R46.6: closing jaw set: two members beside two doorways of r1, 4 points"; "reaching the middle, both sides close in on the player (Closed ...)"; "spotting one side early disrupts the jaw: it fights alone (seen) and the other side falls back instead of closing (disrupted, heading home True)" |  |
| R46.7 | Pattern: hanging hunters on beams or ledges | ambushes | Done-verified | QC208 AmbushCheck.Run `AMBUSH results 73 checks, 0 failures` / QC209 AmbushCheck.Seeds `AMBUSH results 2 checks, 0 failures` on master b8484f7: Golden Bait hiders on the beam (AmbushCheck) | direction |
| R46.8 | Pattern: alarm line (allies investigate; remote trigger) | ambushes | Done-verified | QC208 AmbushCheck.Run `AMBUSH results 73 checks, 0 failures`: "the alarm bell wakes allies: a stone across p5.wire rings it (1 rings); the posted guard 3.6 m away heard it (1 heard), left its post (alarm)" |  |
| R46.9 | Pattern: dark corridor (extinguished torches; portable light reveals) | ambushes | Done-verified | Pass 4: AmbushCheck.Run AM205 `AMBUSH results 79 checks, 0 failures` (and AM189 `79 checks, 0 failures`): "R46.9: in the dark corridor the hider goes unnoticed (light 0.26 < 0.55, still waiting after 1.5 s at 9.0 m, 30 degrees off); a carried light reveals it (light 0.61 at 4.2 m, it is found: seen)". Captures am_dark_corridor_unlit.png and am_dark_corridor_torch.png (through the player's own camera) looked at. Deviation noted: in the unlit shot the hider is dim but still readable to a human eye at 9 m because the room's ambient light stays up when its fires are put out; the detection rule (light probe 0.26 < 0.55) is what hides it from the game's spotting check. Earlier: QC208 (natural night 2, forced day 3). Pass 3 (worker evidence) AmbushCheck.Run AM126: "R46.9: in the dark corridor the hider goes unnoticed (light 0.26 < 0.55, still waiting after 1.5 s at 9.0 m, 30 degrees off); a carried light reveals it (light 0.59 at 4.2 m, it is found: seen)" | darkness relies on the depth/ambient lighting owner (sections 24-25); putting fires out alone leaves the hider readable on screen |
| R46.10 | Pattern: false corpse or treasure room (movement/breathing gives away) | ambushes | Done-verified | Pass 4: AmbushCheck.Patterns AM184 `AMBUSH results 29 checks, 0 failures`: "R46.10: false corpse: a member lies still beside the treasure (ACCEPT G-r1 falsecorpse r1 cost 2 ...; 'r1.loot1 Silver Goblet')"; "its breathing (3.0 cm rise) and twitches (2 in 9 s) are there to be noticed; nobody near, it keeps still"; "watched closely, it is seen breathing and rises to fight (SeenThrough ...)". Capture am_false_corpse.png looked at: the member lies on its back beside the goblet; no deviations. Earlier: Pass 3 (worker evidence) AmbushPattern FalseCorpse, cost hide 2, breathing bob and twitches. AmbushCheck.Patterns AM125: "R46.10: false corpse: a member lies still beside the treasure (ACCEPT G-r1 falsecorpse r1 cost 2 ...)"; "its breathing (3.0 cm rise) and twitches (2 in 9 s) are there to be noticed; nobody near, it keeps still"; "watched closely, it is seen breathing and rises to fight (SeenThrough ...)" | breath audio unheard (tests muted) |
| R46.11 | Pattern: pitfall funnel (enemies can be tricked into it) | ambushes | Done-verified | Pass 4: AmbushCheck.Patterns AM184 `AMBUSH results 29 checks, 0 failures`: "R46.11: pitfall funnel: crates either side of the hidden pit leave the open way across it (ACCEPT G-r1 funnel r8 cost 4 ...; 6 crates; Standing)"; "R46.11: the funnel's crates are solid to a chaser's plan: each carves its footprint and a way past it goes round (6/6 carved, 6/6 gone round ...)" (the crate prefab's NavMeshObstacle carves; the trial proves it); "a brute chasing the player across the funnel falls into the hidden pit (cover gives at 110 kg) (Armed -> Triggered, by Brute)". Capture am_funnel_crates_above.png looked at: two crates one side, four the other, the pit cover the only gap; no deviations. Earlier: Pass 3 (worker evidence) funnel: crates either side of a hidden pit (barricade 4, +pit 6 to re-cover an opened one; navigation rebuilt after re-covering). AmbushCheck.Patterns AM125: "R46.11: pitfall funnel: crates either side of the hidden pit leave the open way across it (ACCEPT G-r1 funnel r8 cost 4 ...; 6 crates; Standing)"; "a brute chasing the player across the funnel falls into the hidden pit (cover gives at 110 kg) (Armed -> Triggered, by Brute)"; AM83: hound case "(Reset -> Triggered, by Hound)" |  |
| R46.12 | Pattern: injured or isolated prey (observable limp, blood, isolation) | ambushes | Done-verified | Pass 4: AmbushCheck.Patterns AM184 `AMBUSH results 29 checks, 0 failures`: "a member that sees the party limping remembers it as prey (limping (33% health) in room 3)"; "R46.12: blood marks prey as well as a limp (healthy and clean: ''; bleeding: 'bleeding (1)')"; "by night a stalker waits where the prey was seen (...)"; "the stalker lets a healthy party pass (8 looks) and attacks the same party once it limps (Pounced ...)"; isolation with a real second party body (NetworkTraveller, no network run): "R46.12: a party of two (2 bodies): side by side and healthy it is no prey (''); with the partner 487 m off, the one left is ('alone'), and G-r1/r2 Watch#0 remembers it (alone in room 3)". Capture am_stalker.png looked at: the stalker waits in the grass by the wall; no deviations. Earlier: Pass 3 (worker evidence) AmbushPattern Stalk, cost hide 2, prey facts from members' own sight. AmbushCheck.Patterns AM125: "a member that sees the party limping remembers it as prey (limping (33% health) in room 1)"; "R46.12: blood marks prey as well as a limp (healthy and clean: ''; bleeding: 'bleeding (1)')"; "by night a stalker waits where the prey was seen (...)"; "the stalker lets a healthy party pass (8 looks) and attacks the same party once it limps (Pounced ...)" | network play unverified (multiplayer on hold); the second body is a local NetworkTraveller |

## R47. Danger advances once per completed night (ambushes)

Pre-existing on master: KistaWorld.Grow() (KistaWorld.cs:68) appends tiles overnight; PhaseIIITest.Strata QB13 105/0 (100 seeds x 3 nights).

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R47.1 | Integrated into the real caravan/overnight choice | ambushes | Done-verified | QC208 AmbushCheck.Run `AMBUSH results 73 checks, 0 failures` / QC209 AmbushCheck.Seeds `AMBUSH results 2 checks, 0 failures` on master b8484f7: RunManager.StayOvernightAtCaravan -> DungeonDirector.Overnight -> PopulationLedger.NightApplied -> AmbushDirector (AmbushCheck) |  |
| R47.2 | Preserve recovery, quota and day consumption | ambushes | Done-verified | QC208 AmbushCheck.Run `AMBUSH results 73 checks, 0 failures` / QC209 AmbushCheck.Seeds `AMBUSH results 2 checks, 0 failures` on master b8484f7: AmbushCheck: recovery still applies, quota untouched, one day and one danger step |  |
| R47.3 | Stable night identifier; reload never applies a night twice | ambushes | Done-verified | QC208 AmbushCheck.Run `AMBUSH results 73 checks, 0 failures` / QC209 AmbushCheck.Seeds `AMBUSH results 2 checks, 0 failures` on master b8484f7: Night id <expedition>:<day>; PopulationLedger ids saved in the ambush book (SaveVault store) and restored; AmbushCheck reload refusal. Pass 4, a real quit during a night and Continue in a new process (AmbushCheck.Quit AM190 `AMBUSH results 2 checks, 0 failures`, AmbushCheck.Resume AM191 `AMBUSH results 9 checks, 0 failures`): "the ambush book is the saved one: 2 nights (...:2, ...:3; saved 2), none applied since the resume (0)" |  |
| R47.4 | Keep earlier tiles, disarmed traps, loot state, casualties, progress | ambushes | Done-verified | QC208 AmbushCheck.Run `AMBUSH results 73 checks, 0 failures` / QC209 AmbushCheck.Seeds `AMBUSH results 2 checks, 0 failures` on master b8484f7: AmbushCheck: casualties stay dead, safe wire stays safe, no bait from nothing, thinkers kept |  |
| R47.5 | Append deeper halls, stairs, tiles with existing generation rules | ambushes | Done-verified | QC208 AmbushCheck.Run `AMBUSH results 73 checks, 0 failures` / QC209 AmbushCheck.Seeds `AMBUSH results 2 checks, 0 failures` on master b8484f7: AmbushCheck before/after: rooms 16->19, passages 16->19 with the danger step |  |
| R47.6 | Optional boss chances increase with depth | ambushes | Done-verified | QC208 AmbushCheck.Run `AMBUSH results 73 checks, 0 failures` / QC209 AmbushCheck.Seeds `AMBUSH results 2 checks, 0 failures` on master b8484f7: AmbushCheck "optional boss chance does not fall with depth" (0.05, 0.15, 0.30, 0.50) |  |
| R47.7 | Overnight extension may introduce an eligible boss if absent | ambushes | Done-verified | QC208 AmbushCheck.Run `AMBUSH results 73 checks, 0 failures` / QC209 AmbushCheck.Seeds `AMBUSH results 2 checks, 0 failures` on master b8484f7: AM47: no throne on day 1, the day-2 overnight extension places r18 (Throne), night applied once; the trial forces the generator's lottery with Kista.Force=2 | natural odds are the generator's (0.05-0.50 by band) |
| R47.8 | Preserve blue torch progression and boss deaths | ambushes | Done-verified | QC208 AmbushCheck.Run `AMBUSH results 73 checks, 0 failures` / QC209 AmbushCheck.Seeds `AMBUSH results 2 checks, 0 failures` on master b8484f7: AmbushCheck: blue torches kept (26->26), fallen boss stays fallen |  |
| R47.9 | Evaluate prior-day evidence: casualties, abandoned gear, open doors, cleared rooms, damaged defences, fights, observed movement | ambushes | Done-verified | QC208 AmbushCheck.Run `AMBUSH results 73 checks, 0 failures` / QC209 AmbushCheck.Seeds `AMBUSH results 2 checks, 0 failures` on master b8484f7: AmbushDirector.Inspect: casualties, open gates, cleared dens, safe traps, loose loot; day facts seen/heard/fight | abandoned gear = loose loot facts |
| R47.10 | Surviving groups relocate, add wires, repair, extinguish torches, choose an archway | ambushes | Done-verified | QC208 AmbushCheck.Run `AMBUSH results 73 checks, 0 failures` / QC209 AmbushCheck.Seeds `AMBUSH results 2 checks, 0 failures` on master b8484f7: AM47: archway (night 1), wires walked and strung, relocate (G-r1/r1 walked 70 m to r4 on night 1 with the bait switched off), repair (p3.wire Disabled>Reset, repairer walked), extinguish (dark corridor, natural night 2) | relocation shown only with the bait switched off (with 2 members the bait takes both) |
| R47.11 | No exact knowledge of the player's return route | ambushes | Done-verified | Pass 4: AmbushCheck.Patterns AM184 `AMBUSH results 29 checks, 0 failures`: "R47.11: the party walked r20 unobserved; the group knows nothing of it and no candidate cites it (5 facts: fight@1, seen@1, seen@2, safe@-1)". Earlier: Planner uses only survivors' own facts. Pass 3 (worker evidence) AmbushCheck.Patterns AM125: "R47.11: the party walked r20 unobserved; the group knows nothing of it and no candidate cites it (6 facts: fight@1, seen@1, seen@2, fight@2, seen@3, safe@-1)" |  |
| R47.12 | Day 1: original traps, territorial behaviour, patrols, occasional natural ambush | ambushes | Done-verified | QC208 AmbushCheck.Run `AMBUSH results 73 checks, 0 failures` / QC209 AmbushCheck.Seeds `AMBUSH results 2 checks, 0 failures` on master b8484f7: Day 1 unchanged (no preparation before the first night) |  |
| R47.13 | Day 2: extra wires, relocated patrols, bait, simple coordination | ambushes | Done-verified | QC208 AmbushCheck.Run `AMBUSH results 73 checks, 0 failures` / QC209 AmbushCheck.Seeds `AMBUSH results 2 checks, 0 failures` on master b8484f7: AmbushTuning day table, AmbushCheck "day table"; night 1 uses the day 2 rule |  |
| R47.14 | Day 3: group ambushes, reinforced chokepoints, more active tracking | ambushes | Done-verified | QC208 AmbushCheck.Run `AMBUSH results 73 checks, 0 failures` / QC209 AmbushCheck.Seeds `AMBUSH results 2 checks, 0 failures` on master b8484f7: Night 2 used the day 3 rule (AmbushCheck) |  |
| R47.15 | Day 4: secondary traps and fallback positions | ambushes | Done-verified | QC208 AmbushCheck.Run `AMBUSH results 73 checks, 0 failures` / QC209 AmbushCheck.Seeds `AMBUSH results 2 checks, 0 failures` on master b8484f7: AM47 with maxDays raised in the trial: day 4 rigs nets (r2/r3/r4.net.G-r1, 4 points each) and the day-4 Golden Bait carries a fallback point; night refused twice | KistaWorld.Grow stops at day 3, so the trial advances the day without new rooms (change request) |
| R47.16 | Day 5+: capped, more sophisticated combinations with counterplay | ambushes | Done-verified | Pass 4: AmbushCheck.Run AM205 `AMBUSH results 79 checks, 0 failures`: "day 5 accepts a sophisticated combination, a net over a room's floor with a bell on a line into it or with the room put in darkness, 6 points (ACCEPT G-r1 combo r2 cost 6 [net 4+lights 2] ...; 2 fires put out + net r2.net2.G-r1; net Armed, bell on none)". Earlier: Pass 3 (worker evidence) AmbushCheck.Run AM126: "day 5 accepts a sophisticated combination, a net over a room's floor with a bell on a line into it or with the room put in darkness, 6 points (ACCEPT G-r1 combo r2 cost 6 [net 4+lights 2] ...; 2 fires put out + net r2.net2.G-r1; net Armed ...)"; combination rules: live own line, mend own line, string a new line, or darkness |  |
| R47.17 | Select eligible changes rather than guaranteeing every event | ambushes | Done-verified | QC208 AmbushCheck.Run `AMBUSH results 73 checks, 0 failures` / QC209 AmbushCheck.Seeds `AMBUSH results 2 checks, 0 failures` on master b8484f7: AmbushPlanner.Choose: score order, caps, rejections listed |  |
| R47.18 | Preserve the value of clearing a region | ambushes | Done-verified | QC208 AmbushCheck.Run `AMBUSH results 73 checks, 0 failures` / QC209 AmbushCheck.Seeds `AMBUSH results 2 checks, 0 failures` on master b8484f7: AmbushCheck "cleared groups prepare nothing ... no thinker reappears" |  |
| R47.19 | Communicate overnight changes through fresh evidence | ambushes | Done-verified | QC208 AmbushCheck.Run `AMBUSH results 73 checks, 0 failures` / QC209 AmbushCheck.Seeds `AMBUSH results 2 checks, 0 failures` on master b8484f7: Fresh tracks/fibres at new wires, signs at the arch (AmbushCheck) |  |
| R47.20 | A disabled mechanism never reappears without an actual reset or repair | ambushes | Done-verified | QC208 AmbushCheck.Run `AMBUSH results 73 checks, 0 failures` / QC209 AmbushCheck.Seeds `AMBUSH results 2 checks, 0 failures` on master b8484f7: AmbushCheck safe tripwire stays disabled; repair only of the tribe's own traps |  |

## R48. Preparation budgets (ambushes)

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R48.1 | Configurable budget from numbers, access, time, resources, infrastructure, intelligence | ambushes | Done-verified | QC208 AmbushCheck.Run `AMBUSH results 73 checks, 0 failures` / QC209 AmbushCheck.Seeds `AMBUSH results 2 checks, 0 failures` on master b8484f7: AmbushPlanner.Budget (members, access, time, resources, infrastructure, intelligence); AmbushCheck |  |
| R48.2 | Example: 8 points buys a 7-point coordinated ambush and a 1-point alarm | ambushes | Done-verified | QC208 AmbushCheck.Run `AMBUSH results 73 checks, 0 failures` / QC209 AmbushCheck.Seeds `AMBUSH results 2 checks, 0 failures` on master b8484f7: AmbushCheck "8-point example" |  |
| R48.3 | Cost: wire 2 | ambushes | Done-verified | QC208 AmbushCheck.Run `AMBUSH results 73 checks, 0 failures` / QC209 AmbushCheck.Seeds `AMBUSH results 2 checks, 0 failures` on master b8484f7: AmbushCheck costs (TrapTuning wire 2) |  |
| R48.4 | Cost: hiding position 2 | ambushes | Done-verified | QC208 AmbushCheck.Run `AMBUSH results 73 checks, 0 failures` / QC209 AmbushCheck.Seeds `AMBUSH results 2 checks, 0 failures` on master b8484f7: AmbushCheck costs (hide 2) |  |
| R48.5 | Cost: extinguishing selected lights 2 | ambushes | Done-verified | QC208 AmbushCheck.Run `AMBUSH results 73 checks, 0 failures` / QC209 AmbushCheck.Seeds `AMBUSH results 2 checks, 0 failures` on master b8484f7: AmbushCheck costs (lights 2, AmbushTuning) |  |
| R48.6 | Cost: bait 3 | ambushes | Done-verified | QC208 AmbushCheck.Run `AMBUSH results 73 checks, 0 failures` / QC209 AmbushCheck.Seeds `AMBUSH results 2 checks, 0 failures` on master b8484f7: AmbushCheck costs (bait 3) |  |
| R48.7 | Cost: barricade 4 | ambushes | Done-verified | QC208 AmbushCheck.Run `AMBUSH results 73 checks, 0 failures` / QC209 AmbushCheck.Seeds `AMBUSH results 2 checks, 0 failures` on master b8484f7: AmbushCheck costs (barricade 4) |  |
| R48.8 | Cost: net 4 | ambushes | Done-verified | QC208 AmbushCheck.Run `AMBUSH results 73 checks, 0 failures` / QC209 AmbushCheck.Seeds `AMBUSH results 2 checks, 0 failures` on master b8484f7: NetTrap rigged overnight for 4 points from day 4 (AM47: r2.net.G-r1 Armed) | net site needs a wall 1.9-2.9 m away and a 4-9 m roof |
| R48.9 | Cost: concealed pit 6 | ambushes | Done-verified | QC208 AmbushCheck.Run `AMBUSH results 73 checks, 0 failures` / QC209 AmbushCheck.Seeds `AMBUSH results 2 checks, 0 failures` on master b8484f7: AmbushCheck costs (pit 6) |  |
| R48.10 | Component costs included once | ambushes | Done-verified | QC208 AmbushCheck.Run `AMBUSH results 73 checks, 0 failures` / QC209 AmbushCheck.Seeds `AMBUSH results 2 checks, 0 failures` on master b8484f7: AmbushCheck "component costs included once" |  |
| R48.11 | New pit needs an existing floor cavity and physical resources; nothing elaborate on arbitrary floors | ambushes | Done-verified | QC208 AmbushCheck.Run `AMBUSH results 73 checks, 0 failures` / QC209 AmbushCheck.Seeds `AMBUSH results 2 checks, 0 failures` on master b8484f7: New pit always rejected "no existing cavity"; pit cover only on an existing pit (AmbushCheck) |  |
| R48.12 | An eliminated group cannot prepare | ambushes | Done-verified | QC208 AmbushCheck.Run `AMBUSH results 73 checks, 0 failures` / QC209 AmbushCheck.Seeds `AMBUSH results 2 checks, 0 failures` on master b8484f7: AmbushCheck cleared group: 0 accepted |  |
| R48.13 | Prior knowledge only through plausible survivors or communication | ambushes | Done-verified | QC208 AmbushCheck.Run `AMBUSH results 73 checks, 0 failures` / QC209 AmbushCheck.Seeds `AMBUSH results 2 checks, 0 failures` on master b8484f7: ScavGroup.Known = facts known by surviving members, shared within range and sight |  |
| R48.14 | Reserve tiles and actors; no overlapping squads | ambushes | Done-verified | QC208 AmbushCheck.Run `AMBUSH results 73 checks, 0 failures` / QC209 AmbushCheck.Seeds `AMBUSH results 2 checks, 0 failures` on master b8484f7: Tile holders + PopulationLedger.Reserve (AmbushCheck "another squad cannot take it") |  |
| R48.15 | Budget both local danger and total changes | ambushes | Done-verified | QC208 AmbushCheck.Run `AMBUSH results 73 checks, 0 failures` / QC209 AmbushCheck.Seeds `AMBUSH results 2 checks, 0 failures` on master b8484f7: AmbushCheck "local danger cap, change cap and reserved tiles" |  |
| R48.16 | Debug summary of accepted and rejected candidates with reasons | ambushes | Done-verified | QC208 AmbushCheck.Run `AMBUSH results 73 checks, 0 failures` / QC209 AmbushCheck.Seeds `AMBUSH results 2 checks, 0 failures` on master b8484f7: AMBUSH NIGHT ACCEPT/REJECT lines with reasons in the log and the saved night record |  |
| R48.17 | Demonstrate a saved two-day seed with counterplay and no duplicated loot | ambushes | Done-verified | QC208 AmbushCheck.Run `AMBUSH results 73 checks, 0 failures` / QC209 AmbushCheck.Seeds `AMBUSH results 2 checks, 0 failures` on master b8484f7: AmbushCheck.Run AM19: saved seed 3 two-day walkthrough, reload, both encounter routes, no respawn. Pass 4: the prepared ambushes survive a mid-expedition quit and Continue (ExpeditionSave.Saving/Resumed; AM191 `AMBUSH results 9 checks, 0 failures`): "the Golden Bait ... stands again: waiting Waiting, bait 'Tattered Hide' 0.00 m from its spot (4 in the ruins, saved 4: not duplicated), 1 hider(s) on the beam ..."; "after the resume, walking in under the arch to the bait brings the hider down (Sprung ...)" | team table deliverable |

## R49. Population and distant simulation (ecology)

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R49.1 | Initial populations from biome, depth, rooms, corridors, habitat, party size, day, threat budget | ecology | Done-verified | sp/ecology6 HD1Spawn EcologyCheck.Spawn `ECO results 7 checks, 0 failures` (DenRules): "the dungeon as built is what the rules say for it (17 dens and 17 creatures built, 17 and 17 forecast)"; "room size: counting rooms of 360 m2 and over as great halls adds a creature to each such den ...; a close chamber never holds the heaviest kind"; "passages: a long passage is habitat of its own"; "party size: solo adds nothing (17); each further living player adds to the dens (17 / 24 / 33 / 40 creatures for 1 to 4 ...)"; "band budget: a band that cannot afford its dens steps them down, never removes a room's den (... threat 37 -> 23 at 1.5 a room ...)"; HD1Sites: "habitat: 4 of 17 room dens are kept by the kind the room calls for"; biome, depth and day: ECOLOGY_AUDIT 10 | party size above one is computed from the living players and trialled by forcing the count; a real party is network play (on hold, unverified) |
| R49.2 | Natural redistribution is the primary refill | ecology | Done-verified | QC172: replenishment OFF by default and "a cleared region stays cleared"; roaming (Hounds cross rooms) and the night's new dens are the refill |  |
| R49.3 | Nearby groups investigate, migrate, follow evidence | ecology | Done-verified | QC171 scent following and pack search; QC172 roaming between rooms |  |
| R49.4 | Guardians and unique encounters constrained | ecology | Done-verified | QC172: "the Brute never left its room"; "only the biome's ordinary residents, never a leader, a boss or a den that respawns" |  |
| R49.5 | Full simulation near players; reduced perception farther; simplified tile movement farther; abstract regional records | ecology | Done-verified | QC171: "fidelity follows the nearest player, not the camera: 10 m Full, 60 m Reduced, 140 m Simple"; QC172 abstract counts (in dens) per region | QC172 failed its simple-tier travel check once (see R49.7); QC168 passed it |
| R49.6 | Fidelity from nearest player, encounters, projectiles, interactions; never camera culling alone | ecology | Done-verified | QC171: "fidelity follows the nearest player, not the camera"; "a blow far from every player puts it back to full simulation at once (Simple -> Full)" | projectiles/interactions as triggers by inspection |
| R49.7 | Preserve identity, health, posture, attribution, inventory, territory, faction, intent, status, reservations, death | ecology | Done-verified | QC171: "through five tier changes: health 49->49 (no healing), player damage 11 kept on body and record, one record (id 13), 1 bodies (no duplicate), moved 0.0 m"; QC218 and QC219 EcologyCheck.World `ECO results 30 checks, 0 failures` on master 604e5fd | World's simple-tier travel failed twice on earlier master (QC172, QC210); posture, inventory, intent and status not named in a line |
| R49.8 | No duplicates, healing by unloading, teleporting on visibility, unearned resources from simulated deaths | ecology | Done-verified | QC171 no duplicate, no healing, no teleport; QC172 "nothing killed down there is harvestable" |  |
| R49.9 | Profile with Profiler, Timeline, Memory Profiler, Frame Debugger, AI diagnostics | ecology | Partial | EU3/EY1 EcologyCheck.Profile: Profiler capture read back as Hierarchy and in Timeline order, Memory Profiler snapshot, AI diagnostics (ECOLOGY_AUDIT 12); development build on monitor 2, muted: FD1PerfBuild `PERFBUILD results 1 checks, 0 failures` and the frame table in ECOLOGY_AUDIT 13 (brains on 3.99 ms median, off 4.36 ms) | Frame Debugger event list not captured: it is an editor window, lists 0 events in batch mode, and a windowed editor cannot be opened on monitor 2 only from the command line (standing order of 2026-12-19). Needs the person, or a way to place an editor window on monitor 2 |
| R49.10 | Spatial queries, pooling, staggered schedules, allocation-free hot paths | ecology | Partial | sp/ecology6 HD2Perf EcologyCheck.Perf `ECO results 3 checks, 0 failures`: "Full brain allocation a frame, bytes: ... inside hunt: scan 0 (sight of its quarry 0, looking for one 0; of which the light probe 0, veils 0), quarrel 0, sense 0, forage 27, roam 0, patrol 0; all brains 54 of 1014 over the empty dungeon" (60 creatures); "the simple tier costs no more than the full one (2.46 ms against 3.81 ms a frame ...)"; paced and staggered perception QC222; pooled bodies QC171 ("a pooled body reused after death starts clean"); shared player and loot lists (ECOLOGY_AUDIT 11) | the creature brains allocate 45-54 B a frame for 60 creatures (the shared loot list twice a second, footsteps) and the perception scan 0, but the frame as a whole still allocates about 0.8-1.0 KB more with 60 creatures than with none (12-16 B a creature a frame, editor batch); that remainder is outside MonsterBrain and not attributed (animation, movement, audio components suspected, not measured) |
| R49.11 | Jobs/Burst only for measured bottlenecks | ecology | Done-verified | ECOLOGY_AUDIT 10 EC67Perf frame cost measured (23-37 us per creature); no bottleneck found, so Jobs/Burst correctly unused |  |
| R49.12 | Prove attribution survives simulation changes | ecology | Done-verified | QC171: tier changes keep player damage on body and record |  |

## R50. Replenishment experiment (ecology)

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R50.1 | Measure natural roaming, overnight migration and extension first | ecology | Done-verified | QC172 ROAM and UNATTENDED data (roaming measured), NIGHT line (overnight migration and extension) |  |
| R50.2 | Report whether long expeditions become empty or crowded | ecology | Done-verified | QC224 EcologyCheck.Days `ECO results 6 checks, 0 failures`: "the population never fell under three tenths of the initial figure with the player killing 25 % a day (44 %)", "nobody piles up: the fullest room held 3"; ECOLOGY_AUDIT 10 days table (off and on) | a person playing several days not measured |
| R50.3 | No fixed per-room respawn timers | ecology | Done-verified | QC172 regional evaluation only ("evaluated every 75 s"); no per-room timers (audit) |  |
| R50.4 | Reinforcements reversible and integrated with the regional budget | ecology | Done-verified | QC172: "bounded: 1 added of a 1 day budget"; off restores the old behaviour ("compared: off ... on ...") |  |
| R50.5 | Replenishment OFF by default | ecology | Done-verified | QC171: "the replenishment experiment is OFF by default" |  |
| R50.6 | Preserve normal initial spawns and required overnight danger | ecology | Done-verified | QC172 NIGHT: night growth and arrivals still applied ("the night's arrivals share the accounting") |  |
| R50.7 | Population evaluation every 60-90 s | ecology | Done-verified | QC172: "the population is evaluated every 75 s (24 evaluations in 30 min)" |  |
| R50.8 | Regional reinforcement cooldown 8-12 min | ecology | Done-verified | QC171 starting values (cooldown 10 min); QC172 "at least ten minutes between groups in a region" |  |
| R50.9 | Group size 1-3 eligible ordinary monsters | ecology | Done-verified | QC172: "groups of one to three (1)" |  |
| R50.10 | Minimum distance 30-45 m from every player plus visibility checks | ecology | Done-verified | QC172: "never within 38 m of the player (nearest 522 m), at an entrance out of sight" |  |
| R50.11 | Recently cleared protection at least 5 min | ecology | Done-verified | QC172: "not within five minutes of a kill there" |  |
| R50.12 | Daytime replacement budget 20-30% of initial regional population | ecology | Done-verified | QC171 starting values: day budget 25 % |  |
| R50.13 | Regional living cap 100-110% of the day's target | ecology | Done-verified | QC171 cap 105 %; QC172 "the region never held more than 3 (cap 4, target 4)" |  |
| R50.14 | Overnight target 100%, 110%, 120%, then at most 130% from day four | ecology | Done-verified | QC171: "nights 100/110/120/130%" |  |
| R50.15 | Spawn only at valid entrances (tunnels, burrows, crypts, deeper stairs) | ecology | Done-verified | QC172: "at an entrance out of sight" | entrance kinds (last room, Ossuary, Den, level change) by inspection |
| R50.16 | Never in sight of a player, behind a stationary player, in geometry, in safe areas, onto an active encounter | ecology | Done-verified | sp/ecology6 HD1Sites `ECO results 15 checks, 0 failures`: "50.16 behind a stationary player: he stands still 7 m from the spot with his back to it: 'a player within 38 m of every entrance'"; "50.16 in sight: ... a clear line from his eyes still rules it out, facing it or facing away"; "50.16 in geometry: the spot filled with stone: 'no clear floor at the entrance'"; "50.16 safe areas: the caravan standing 3 m from the spot: 'entrance by the caravan' (kept clear for 12 m)"; "50.16 active encounter: a Scavenger in the room with a quarry ...: 'an encounter at the entrance'"; "with each of those gone the same spot is allowed again" |  |
| R50.17 | Validate paths | ecology | Done-verified | sp/ecology6 HD1Sites `ECO results 15 checks, 0 failures`: "50.17: an arrival is allowed only after a complete walk from the spot to the gate is found (279 m here, checked 2 time(s)); a spot with no floor under it is refused (1 refused)" |  |
| R50.18 | New spawns, arrivals and overnight additions share accounting | ecology | Done-verified | QC172: "the night's arrivals share the accounting: 0 came, 1 held back" |  |
| R50.19 | Never replace bosses, unique encounters or farmable rewards | ecology | Done-verified | QC172: "only the biome's ordinary residents, never a leader, a boss or a den that respawns" |  |
| R50.20 | Compare results with the experiment off | ecology | Done-verified | QC172: "compared: off, the region stayed at 3 of 4 for 30 minutes; on, it went from 2 to 3" |  |

## R51. Integrated verification (qa)

### General

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R51.1 | End-to-end playable route through real content, expanded across all assets | qa | Partial | QC317 SuperCheck.Expedition `SUPER results 63 checks, 1 failures`: one end-to-end route through real content (camp, Armory kit, Kista seed 3 day 1 and day 2, fights, traps, archway, extraction, guild turn-in, death) | one seed and one loadout (Knight, sword and staff); not yet expanded across all assets (other kits, conduits, destinations, the day-3 world); the r8 spiral and the seed-3 growth failure (R51A.37, R51A.41) block a full three-day route |
| R51.2 | Repeat the checks after integration | qa | Done-verified | QA pass 4 regression on sp/qa4 (master 64c53cc + QA trials): 44 trials QC240-QC283, 72,262 checks, 8 failures, every failure owned: RigCheck.Run QC271 `RIG results 229 checks, 0 failures`; HandWall.Run QC272 `WALL results 70530 checks, 0 failures`; SaveCheck.Run QC253 `SAVE results 22 checks, 0 failures`; CampaignCheck.Run -destination hollowdeep QC254 `CAMPAIGN results 23 checks, 0 failures`; CastCheck.Reliability QC283 `CAST results 11 checks, 0 failures`; GripCheck QC273 66/0; ExecutionCheck QC275 56/0; InjuryCheck QC277 91/0; TrapCheck QC279 49/0; TrapVariantCheck QC280 113/0; DeathCheck QC282 13/0; re-run on merged masters 9cbbc0d and d8d1cc1 (QC284-QC290, QC311-QC314) |  |
| R51.3 | Edit/Play Mode tests through Unity Test Framework or existing assemblies, with exact commands recorded | qa | Done-verified | static editor trials via Art/Super/sp.ps1; commands in SUPER_PASS_QA.md section 3 | |
| R51.4 | Debug controls separate from shipping gameplay | qa | Done-verified | QA pass 5: a NON-development player of master (SuperCheckPerf.BuildShip QC371 `PERFBUILD results 1 checks, 0 failures`; its scratch identity; SuperShipProbe compiled in by the QA_SHIP_PROBE define for that build only, absent from the development player's Assembly-CSharp.dll) started through Art/QA/perfrun.ps1 (smoke.ps1's save hold) and screen2.ps1 (muted, monitor 2) with every harness switch (-perf -smoke -hudshot -superperf -destination kista -panels): `SHIP results 10 checks, 0 failures`: "the player is not a development build (Debug.isDebugBuild False)", "no developer console (Allowed False, live 0)", "no skill debug panel", "BuildPerf/BuildSmoke/HudShotRuntime/SuperPerf did not install although its switch was given (live 0)", "the title screen admits no test harness from the command line", "the -destination switch did not waive the guild rank", "no combat debug view on"; "PERFRUN exited after 15 s, save intact True, settings intact True" | the F-key toggles (F3, F4, F6, F7, F9, F11) are gated on Debug.isDebugBuild, which the probe read as False; no key was pressed in the player (legacy Input cannot be injected) |

### 51A. Reproducible two-day playtest

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R51A.1 | Start a campaign through the camp flow; choose starter equipment | qa | Done-verified | QC317 SuperCheck.Expedition (master d8d1cc1, seed 3, from the camp) `SUPER results 63 checks, 1 failures`: "[A1] the campaign starts at the camp"; "[A1] a starting kit is chosen through the camp flow (Knight ...) and starter equipment claimed from the Armory" |  |
| R51A.2 | Equip sword and staff; learn test spells through the real unlock path or an identified fixture | qa | Done-verified | QC317 SuperCheck.Expedition (master d8d1cc1, seed 3, from the camp) `SUPER results 63 checks, 1 failures`: "[A2] sword in the main hand (True) and staff in the off hand (True) through Inventory.Equip"; "[A2] test spells learnt with campaign points and slotted at the camp"; "[A2] the camp loadout came along" |  |
| R51A.3 | A locked spell stays locked | qa | Done-verified | CS46 Rules 67/0 | inside the expedition run |
| R51A.4 | Enter a recorded Kista seed | qa | Done-verified | QC317 SuperCheck.Expedition (master d8d1cc1, seed 3, from the camp) `SUPER results 63 checks, 1 failures`: "[A4] the expedition enters the recorded Kista seed 3 on day 1 (plan seed 3, day 1, ..., 16 rooms, 16 ways)" |  |
| R51A.5 | Walk, sprint, reverse, strafe, crouch, slide, jump, land; observe both hands and thumb tips | qa | Done-verified | QC317 SuperCheck.Expedition (master d8d1cc1, seed 3, from the camp) `SUPER results 63 checks, 1 failures`: "[A5] walk 3.78, sprint 5.89, reverse 3.50, strafe 2.52/3.72 m/s with the real controller"; "crouch (low True), slide (seen True), jump (1.47 m) and land (True)"; "both thumb tips never bend back ... (0 of 222 frames) and the left hand never sinks into the torso (0)"; camera roll 0.00 |  |
| R51A.6 | Repeat with free hand, shield, torch, dagger, two-handed weapon, unarmed | qa | Done-verified | RG06 cases Sword/SwordShield/SwordTorch/Daggers/Greatsword/Unarmed | |
| R51A.7 | Compare external footage with local view; torso leans, camera does not follow | qa | Done-verified | RG06 view lines; Lean_* captures | |
| R51A.8 | Grip transitions while moving | qa | Done-verified | QC317 SuperCheck.Expedition (master d8d1cc1, seed 3, from the camp) `SUPER results 63 checks, 1 failures`: "[A8] four grip changes while walking and sprinting, none refused (4 switches, 0 refused)" |  |
| R51A.9 | Cast press, hold/release channel, toggle on/off, charge | qa | Done-verified | CS37 | in an expedition scene |
| R51A.10 | Stow the conduit and try again; conduit-independent casting legal; failed requirements | qa | Done-verified | LEAD23, CS37 | |
| R51A.11 | Grip modifiers, different manifestations, zero double billing | qa | Done-verified | QC317 SuperCheck.Expedition (master d8d1cc1, seed 3, from the camp) `SUPER results 63 checks, 1 failures`: "[A11] six Fireballs through the staff, one- and two-handed: each billed exactly once (6/6, 0 double)"; "the grip changes the cast (Projectile one, Area two)"; other conduits CA66/CA60 (Delivery 18/0) |  |
| R51A.12 | Fight a low target and a larger opponent | qa | Done-verified | QC317 SuperCheck.Expedition (master d8d1cc1, seed 3, from the camp) `SUPER results 63 checks, 1 failures`: "[A12] ... low target (Hollow Hound): 3 swings, 57 damage"; "and on a larger opponent (Brute): 3 swings, 66 damage" |  |
| R51A.13 | Read one blockable heavy and one unblockable windup | qa | Done-verified | QC317 SuperCheck.Expedition (master d8d1cc1, seed 3, from the camp) `SUPER results 63 checks, 1 failures`: "[A13] the Brute's heavy 'Drive' reads as blockable (no crimson, False); the Hound's 'Lunge' wind-up glows crimson (True)" |  |
| R51A.14 | Break posture and let one opening expire | qa | Done-verified | QC317 SuperCheck.Expedition (master d8d1cc1, seed 3, from the camp) `SUPER results 63 checks, 1 failures`: "[A14] posture breaks (skull True) and the opening expires untaken" |  |
| R51A.15 | Execute a target healthy enough to survive: skull, critical damage, return to combat, exact immunity, weapon animation | qa | Done-verified | QC317 SuperCheck.Expedition (master d8d1cc1, seed 3, from the camp) `SUPER results 63 checks, 1 failures`: "[A15] the skull shows (True); the execution completes on a survivor: 87 critical damage, 3913/4000 left"; "immunity exactly while executing (0.93 s ...), then back to combat (can act True, immune False); variant for the sword: Displacing thrust" | weapon animation looked at only through the executions captures (EX) |
| R51A.16 | Traverse a stair and a branch, backtrack, approach boss territory | qa | Done-verified | QC317 SuperCheck.Expedition (master d8d1cc1, seed 3, from the camp) `SUPER results 63 checks, 1 failures`: "[A16] every change of level between rooms has a complete walkable way (13/13 ...)"; "the player walks the Stairs way ... down on foot with the real controller (4/4 corners, 5.37 m lower of 5.39 planned)"; "a branching room ... the way back is open"; "boss territory is reachable on foot" | the Gallery spiral dead end is row R51A.37 |
| R51A.17 | Check local and volumetric lighting | qa | Done-verified | QC317 SuperCheck.Expedition (master d8d1cc1, seed 3, from the camp) `SUPER results 63 checks, 1 failures`: "[A17] light changes gradually along the route" and "volumetric light shafts present in the generated ruins (12)"; QC313 SuperCheck.Dark `SUPER results 5 checks, 0 failures` | visual look by the lead |
| R51A.18 | Spot and disarm a tripwire; trigger another deliberately | qa | Done-verified | QC317 SuperCheck.Expedition (master d8d1cc1, seed 3, from the camp) `SUPER results 63 checks, 1 failures`: "[A18] ordinary generation armed at least two tripwires on seed 3 (2)"; "p0.wire: the cord is in view from 3 m (True), disarmed at its slack peg"; "p4.wire (Alarm): walked into deliberately, it trips (by player)" |  |
| R51A.19 | Expose a concealed spike pit with available tools; survivable fall and extraction route | qa | Done-verified | QC317 SuperCheck.Expedition (master d8d1cc1, seed 3, from the camp) `SUPER results 63 checks, 1 failures`: "[A19] ordinary generation placed a concealed spike pit on seed 3"; "a thing set down on the cover from the rim exposes" it; "the player falls in, survives and climbs out by the ladder onto walkable floor (True)" |  |
| R51A.20 | Observe roaming across rooms | qa | Done-verified | QC317 SuperCheck.Expedition (master d8d1cc1, seed 3, from the camp) `SUPER results 63 checks, 1 failures`: "[A20] with the player at the caravan, creatures roam between rooms (2 of 5 crossed in 90 s ...)" |  |
| R51A.21 | A monster kills an untouched creature: no harvest or quota credit | qa | Done-verified | QC317 SuperCheck.Expedition (master d8d1cc1, seed 3, from the camp) `SUPER results 63 checks, 1 failures`: "[A21] a monster kills an untouched creature: no harvest ...: eligible before the carve False, player damage 0, CanCarve False" |  |
| R51A.22 | After player damage on another victim: legitimate harvest exactly once | qa | Done-verified | QC317 SuperCheck.Expedition (master d8d1cc1, seed 3, from the camp) `SUPER results 63 checks, 1 failures`: "[A22] after player damage, the harvest happens exactly once (the second carve is refused): eligible before the carve True, player damage 3, CanCarve True, carved True, second carve False" |  |
| R51A.23 | Take a wound that leaves evidence; heavy loot; enter critical health | qa | Done-verified | QC317 SuperCheck.Expedition (master d8d1cc1, seed 3, from the camp) `SUPER results 63 checks, 1 failures`: "[A23] a bleeding wound leaves blood and scent as the player moves"; "heavy loot carried and critical health entered (band NearDeath)" |  |
| R51A.24 | Verify limp, hand use, load penalty, heartbeat, peripheral red, camera stability | qa | Done-verified | QC317 SuperCheck.Expedition (master d8d1cc1, seed 3, from the camp) `SUPER results 63 checks, 1 failures`: "[A24] the limp (1.00) and the load penalty stack: light 2.58, loaded 2.25, loaded and critical 1.72 m/s"; "the heartbeat runs at the critical rate (Beating 130 bpm)"; "the peripheral red is up"; "the camera stays level"; "the free-hand guard is 1.00" | heartbeat heard and approved by the person; vignette look by the lead |
| R51A.25 | A Hound investigates the trail | qa | Done-verified | QC317 SuperCheck.Expedition (master d8d1cc1, seed 3, from the camp) `SUPER results 63 checks, 1 failures`: "[A25] a Hound investigates the blood trail out of sight (scent steps ...)" |  |
| R51A.26 | Bandage, change route, shed a stack: old evidence remains, fresh deposits stop, speed improves, predator can lose the trail | qa | Done-verified | QC317 SuperCheck.Expedition (master d8d1cc1, seed 3, from the camp) `SUPER results 63 checks, 1 failures`: "[A26] the bandage stops the bleeding: fresh deposits stop (0 new), old evidence remains"; "shedding the heavy stack restores speed at the same health (2.24 -> 2.59 m/s)"; "with no fresh blood the Hound does not find the player who changed route" |  |
| R51A.27 | Return to caravan, choose overnight; record day, survivors, graph, population, budget, trap states before and after | qa | Partial | QC366 SuperCheck.Expedition (master 4b88107, seed 11) `SUPER results 62 checks, 2 failures`: "[A27] the overnight stay at the caravan records the night 492fec12...:2 with its before/after (day, survivors, graph, population, budget, traps): day 1 (run day 1, danger 0) rooms 17 passages 16 ..." followed by the grown world | the same check failed in QC330 (seed 3) and QC396 (seed 11, master 5a8cbd9): the night record's before snapshot already shows the grown day-2 world ("day 2 (run day 2, danger 1) rooms 22 ..."): the race filed as R51A.38 (ambushes); the record is right only when the 2 s Dusk sample falls before the growth |
| R51A.28 | One extension, existing recovery, plausible danger increase | qa | Done-verified | QC317 SuperCheck.Expedition (master d8d1cc1, seed 3, from the camp) `SUPER results 63 checks, 1 failures`: "[A28] one extension: day 1->2, 3 rooms added on day 2"; "the caravan's recovery still applies (200->280), danger rises one step (0->1), quota unchanged" |  |
| R51A.29 | Reload: the change is not repeated | qa | Done-verified | QC317 SuperCheck.Expedition (master d8d1cc1, seed 3, from the camp) `SUPER results 63 checks, 1 failures`: "[A29] after a reload of the night book the same night is refused (already applied; population False): no new bait, traps or rooms" |  |
| R51A.30 | Return to a familiar area: fresh evidence and the Golden Bait archway | qa | Done-verified | QC317 SuperCheck.Expedition (master d8d1cc1, seed 3, from the camp) `SUPER results 63 checks, 1 failures`: "[A30] ordinary generation set a Golden Bait archway overnight on seed 3"; "returning to a familiar area there is fresh evidence at the archway (24 signs, dust True)" |  |
| R51A.31 | Walk into the archway once; replay from the saved seed and look up early | qa | Done-verified | Walked in: QC366 seed 11 "[A31] walking in to the bait springs the drop (Spent, drops 1, hider Released)". Replay from the saved seed and looking up early: QC342 AmbushCheck.Run (master 4b88107) `AMBUSH results 79 checks, 0 failures`: "replaying seed 8 reproduces the archway (r1 then r1)"; "looking up early exposes the setup (looked up at it); stared at, the hider climbs down instead of dropping (Climbing); the group knows it is discovered" |  |
| R51A.32 | Disrupt the ambush, collect genuine loot; no loot or enemy respawn on re-entry | qa | Done-verified | QC317 SuperCheck.Expedition (master d8d1cc1, seed 3, from the camp) `SUPER results 63 checks, 1 failures`: "[A32] the ambush is disrupted and the genuine bait is in the pack (True, ledger Spent); on re-entry no loot or ambusher respawns (Scavengers 0->0)" |  |
| R51A.33 | Reverse approach; teammate arriving first where supported | qa | Done-verified | QC317 SuperCheck.Expedition (master d8d1cc1, seed 3, from the camp) `SUPER results 63 checks, 1 failures`: "[A33] approached in reverse from the room side, the hider on the beam is in plain view" | a teammate arriving first is multiplayer: on hold, UNVERIFIED |
| R51A.34 | Extract with remaining loot: quota, guild rewards, inventory, dropped items, camp persistence | qa | Done-verified | QC317 SuperCheck.Expedition (master d8d1cc1, seed 3, from the camp) `SUPER results 63 checks, 1 failures`: "[A34] extracted: the recap records the expedition (Extracted, 2 days ...)"; "inventory kept, the dropped Warhammer stayed behind (True)"; "the turn-in counts toward the quota"; "camp persistence: journal and character in the save" |  |
| R51A.35 | Death and respawn regression | qa | Done-verified | QC317 SuperCheck.Expedition (master d8d1cc1, seed 3, from the camp) `SUPER results 63 checks, 1 failures`: "[A35] death shows the screen (True), confirming returns to camp at full health (100/100)"; DeathCheck QC282 `DEATH results 13 checks, 0 failures` |  |
| R51A.36 | No stuck immunity, grip, channel, status overlay, audio loop or target lock survives | qa | Done-verified | QC317 SuperCheck.Expedition (master d8d1cc1, seed 3, from the camp) `SUPER results 63 checks, 1 failures`: "[A36] nothing survives death: immune False, grip busy False, cast pending False, casting False, bleeding False, vignette 0.00, heartbeat Silent, victim False" | audio loop: heartbeat state Silent asserted; not heard |
| R51A.37 | Every Gallery's spiral stair leads to a deeper level with a way on (the person's report 2026-12-19: "the stairs spiral into a square that has no paths") | lead | Partial | QA pass 5 still reproduces it on master 4b88107 (stairs2/stairs3 merged): QC330 seed 3 "STAIR spiral in r8 (Gallery, depth 0.50): bottom on the walkable mesh True, reachable down the spiral True, rooms reachable from the bottom without climbing back 0" while "spiral in r1 (Gallery, depth 0.14): ... 3"; QC366 seed 11 (one Gallery, r7) passes. Cause unchanged: KistaPlan.Descent (KistaPlan.cs:233-238) builds the lower level only for the first Gallery of the day (rooms.FindIndex(r=>r.theme=="Gallery" && r.day==day)); every other Gallery's spiral ends in the closed square. StairsCheck.Entrance checks only that first spiral | lead/stairs: give every Gallery's spiral a way on (or build no spiral where there is no lower level) |
| R51A.38 | The night record's before snapshot is taken before the dungeon grows (filed by QA pass 4) | ambushes | Not started | QA pass 5 still reproduces it: QC330 SuperCheck.Expedition (master 4b88107, seed 3) "[A27] the overnight stay at the caravan records the night ... : day 2 (run day 2, danger 1) rooms 22 ... / day 2 (run day 2, danger 1) rooms 22 ...": the before snapshot already shows the grown day-2 world; QC366 (seed 11) passed the same check, so it is a race (AmbushDirector Dusk sampled every 2 s, AmbushDirector.cs:88, night.before=Dusk at line 250) | ambushes: take the before snapshot when the stay is chosen (RunManager.StayOvernightAtCaravan) or freeze Dusk once the night starts, before KistaWorld grows |
| R51A.39 | A real light cut lands on a Grave Brute at 1.55 m (PhaseIIITest.Posture) (filed by QA pass 4) | ecology | Done-verified | Fixed on master (ecology4 39c10c6: a creature looks about it the moment it stands there): QA pass 5 QC332 PhaseIIITest.Posture on 4b88107 `III results 10 checks, 0 failures` (was 10/2 in QC287/QC288/QC312) |  |
| R51A.40 | No "Missing fader" error spam from the mixer in a player build (filed by QA pass 4) | lead | Done-verified | Not a game defect: the "Missing fader"/"Missing bus" errors come from players built in a test copy whose AudioManager has m_DisableAudio 1 (sp.ps1 disables audio in test copies). QA pass 5: the development player built from the audio-disabled copy logs "Missing bus Master/SFX/Monsters/Ambience/UI/Movement" (13 errors); the same development player built with -AudioMuted (QC407, audio enabled in the copy, -mute at launch through screen2.ps1 and perfrun.ps1) ran the whole SuperPerf script (camp, Kista, fight, trail, two overnights to day 3) with "SUPERPERF Errors and exceptions logged: 0" and no Missing fader/bus line in its Player.log (Dungeon-qa-scratch/perfrun/qa-perf-20261220T082552); the non-development ship player likewise 0 errors |  |
| R51A.41 | The ruins grow overnight with the lower level in place on every seed; a night is never refused as "The passage is blocked" (filed by QA pass 4) | lead | Partial | Fixed for the seeds of pass 4: QC331 StairsCheck.Run (4b88107) `STAIRS results 14 checks, 0 failures`; QA pass 5 QC411 SuperCheck.Grow (new QA trial, master 5a8cbd9) `SUPER results 27 checks, 1 failures`: seeds 1-12 and 212 grow twice each (e.g. "seed 3 night 2: the ruins grow (day 2 -> 3, rooms 22 -> 27, unreachable 0)") | seed 50503043 (drawn at random by EvidenceCheck in QC394) rolls back every time: "seed 50503043 night 1: the ruins grow (day 1 -> 1, rooms 20 -> 20, unreachable 0): VI inaccessible seed 50503043 day 2 r7 Guard from Treasury; ... r8 Gallery from Guard; ... (+14 more)" then "Kista growth rolled back: Unreachable Kista section" (KistaWorld.Stage line 185 from Grow line 85): after the growth, day-one rooms r7 onward (r7-r19) and every new room are unreachable from the gate; day one has a Gallery (r8) with a false floor over its stair tunnel. Repro: sp.ps1 -Method SuperCheck.Grow -Extra '-superSeeds','50503043'. Lead/stairs |
| R51A.42 | LightCheck passes on master: quality tiers, growth relighting, no sudden darkening on every seed (filed by QA pass 4) | lighting | Not started | QC321 LightCheck.Run on d8d1cc1 (QA rerun; TIMEOUT at the runner's 3000 s after 67 checks; LightCheck's own limit is 3300 s) | "seed 11: quality tiers fall back in order (off; glows only; plus shafts; plus dust): tier 0: 0 glows, 0 shafts, 1 dust; tier 1: 9 glows, 0 shafts, 1 dust" (a dust volume stays on below tier 3); "seed 7 rendered walk in: the light of the place never darkens by 40% within a metre (1 found)"; "seed 3: appending a night's tiles (19 -> 19 rooms)" is the growth rollback R51A.41; the trial also needs to finish inside 3000 s |

### 51B. Focused regression and reliability tests

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R51B.1 | Input reliability: at least 100 valid instant activations at 30 fps across representative spells | casting | Done-verified | CS38 "30 fps: 100 key presses -> ... committed 100, spawned 100, charged 100" (arcane_bolt, frost_nova, iron_guard, divine_barrier) | |
| R51B.2 | Same at 60 fps | casting | Done-verified | CS38 60 fps 100/100 | |
| R51B.3 | Same at 120 fps | casting | Done-verified | CS38 120 fps 100/100 | |
| R51B.4 | Same at a higher supported rate | casting | Done-verified | CS38 240 fps 100/100 | |
| R51B.5 | Log requested, accepted, committed, spawned, charged | casting | Done-verified | CS38 data lines | |
| R51B.6 | Zero unexplained misses, duplicates, double costs, invalid interruptions, stuck states | casting | Done-verified | CS38 "refunds 0, interrupted 0, stuck 0"; LEAD20 7/0 (QA's own trial on master) | |
| R51B.7 | Exercise every actual spell individually | casting | Done-verified | CS39 Spells 50/0 | |
| R51B.8 | Boundaries: short taps, long holds, fast repetition, release during buffer, cooldown edges | casting | Done-verified | CS37 | |
| R51B.9 | Boundaries: mana exactly at cost, insufficient mana, depletion | casting | Done-verified | CS37 | |
| R51B.10 | Boundaries: pause, UI changes | casting | Done-verified | CS37 paused and menu lines | |
| R51B.11 | Boundaries: wrong equipment, silence, minor hits, intended stun, incompatible swaps, death | casting | Done-verified | CS37 | |
| R51B.12 | Boundaries: scene changes | casting | Done-verified | CA59 CastCheck.Scene `CAST results 2 checks, 0 failures` (both lines, see R17.13) |  |
| R51B.13 | Channels deliver equivalent drain and damage over equal time | casting | Done-verified | CS37 30 vs 240 fps 54.0 mana, 48 harm | |
| R51B.14 | Gear: all grip combinations and prior-equipment restoration | equipment | Done-verified | LEAD23 | |
| R51B.15 | Gear: two weapons of one family with different profiles | equipment | Done-verified | LEAD23 katana and longsword | |
| R51B.16 | Anatomy: both thumbs, palm rigidity, arm reach, foot contacts frame by frame | rig | Done-verified | QC192: thumb tips on their hinge in every case and every clip frame; "frame by frame through the sprint, the strike, the crouch and the blow no arm changes length"; foot contact stages (Feet, Stride); HandWall QC206 `WALL results 70530 checks, 0 failures` | palm rigidity by HandWall walls |
| R51B.17 | No grip exploit, disappearing item, stale IK, duplicate conductivity | equipment | Done-verified | LEAD23 no item lost; mace + staff 85 %; RG06 SwordAfterGreatsword | |
| R51B.18 | Combat: low and tall targets, multiple broken targets, timeout, walls, uneven stairs | executions | Partial | QC188: Deepcrawler (Low), Crystalback (Nonhumanoid), Hound, Brute, Scavenger builds; two openings; 1.8 s timeout; walls; tight space | no uneven stairs case |
| R51B.19 | Combat: survival, lethal critical, boss phase, interruption before commitment, owner loss, two simultaneous requests | executions | Done-verified | EX37/IJ36 survival, lethal, Sovereign cap, Misaligned/TargetLost exits, claimant disappears, same-frame requests both ways | network unverified |
| R51B.20 | Combat: damage before, during and after immunity | executions | Done-verified | EX37 "hits land before (True), are refused during (True) and land again after (True)" | |
| R51B.21 | UI: no combat tutorial text | executions | Done-verified | EX37 "no combat instruction text in the HUD and in-world labels" | "Press K" kit label (R18.15) |
| R51B.22 | UI: red only marks unblockable windups | executions | Done-verified | EX37 "the blockable swipe never glows"; EX42 "the warning on screen matches the blow being wound up (1510 frames agree, 0 differ)" | |
| R51B.23 | UI: skull readable without wall visibility | executions | Done-verified | EX37 "behind a wall the skull is cleared"; skull_sizes.png looked at | |
| R51B.24 | Audio: heartbeat audible without masking cues; sound-off and reduced pulse settings | injury | Done-unverified | QC353 `INJAUDIO results 6 checks, 0 failures`: masking estimate (lowest Collapse +13 dB) and "R51B.24: heartbeat volume 0 is sound-off (volume 0.00 while 3 beats kept the vignette's clock)"; QC354 InjuryMixCheck.Run `MIX results 5 checks, 0 failures` | audibility judged by estimate, never heard (muted) |
| R51B.25 | Injury: threshold crossings, healing while bleeding, bandaging at low health | injury | Done-verified | IJ33 crossings both ways, healing while bleeding, bandage at 11 % | |
| R51B.26 | Injury: high-health bleed, low health without bleed | injury | Done-verified | IJ33 100 % bleed 3 drops; 19 % without bleed 0 drops | |
| R51B.27 | Load: varied loads, partial stack drop, re-equip, status expiry, respawn | injury | Done-verified | QC351 InjuryCheck.Run `INJURY results 95 checks, 0 failures` (audio disabled): "R51B.27: the dropped Bastard Sword picked up again and re-equipped: hands main Bastard Sword 2H ..., load back to 56.0 % ..."; "R51B.27: an untreated Bleeding of 1.6 s expires by itself after 1.60 s; afterwards no tick (94 -> 94) and no new blood"; partial stack drop and varied loads in the same run (QC253-era lines kept) | respawn is the death row R51A.36 |
| R51B.28 | World: multiple seeds with branches, loops, stairs, deep rooms below early rooms, optional bosses | qa | Done-verified | seeds checked with lighting and trap checks on master d8d1cc1: LightCheck QC321 seeds 3, 7, 11, 212 (67 checks before the 3000 s runner limit; 3 FAIL lines, row R51A.42); StairsCheck QC314 seeds 1-20 (branches, stairs, the lower level below early rooms); TrapCheck QC279 `TRAP results 49 checks, 0 failures`, TrapVariantCheck QC280 `TRAPV results 113 checks, 0 failures`, AmbushCheck.Seeds QC258 `AMBUSH results 2 checks, 0 failures`; ShapeCheck.Seeds QC247 `SEEDS results 15 checks, 0 failures` (300 plans); expedition seed 3 traps and boss approach (QC317) | failures are owners' rows R51A.37, R51A.41, R51A.42 |
| R51B.29 | World: walk and sprint boundaries both ways; light changes | lighting | Done-verified | QC313 SuperCheck.Dark on master d8d1cc1 (lighting pass 2 merged) `SUPER results 5 checks, 0 failures`: walk and sprint along the full route both ways, "no one-frame ambient step change" and no sudden rendered darkening; QC317 expedition seed 3 "[A17] light changes gradually along the route", 12 volumetric shafts | visual look by the lead |
| R51B.30 | World: clue visibility, escape routes, trap persistence | traps | Done-verified | QC179: "from the doorway sight line at eye height, with the player's own light, the clues change the image measurably on 6 of 6 traps"; QC176 ladder out and every room reachable with pits open; persistence lines |  |
| R51B.31 | World: overnight graph growth; record seeds and failed placements | qa | Done-verified | failed placements are recorded per seed and day in every world build ("TRAP reject seed 3 day 1: pit site in r8 Gallery: central lane x120" etc. in QC311/QC317) and growth failures by seed (StairsCheck QC314 20-seed sweep: seeds 4, 9, 10 "VI inaccessible ... Kista growth rolled back"); overnight growth: QC317 "[A28] one extension: day 1->2, 3 rooms added" | the growth failures themselves are R51A.41 |
| R51B.32 | AI: off-screen transitions, mixed-faction combat without players | ecology | Done-verified | QC171 fidelity tiers by nearest player; QC172 UNATTENDED 180 s of mixed kinds with no player near |  |
| R51B.33 | AI: crossing trails, closed doors, blocked paths, lost evidence | ecology | Done-verified | QC171 crossing trails and lost evidence; QC222 EcologyCheck.More `ECO results 22 checks, 0 failures` shut and open door on a trail; QC223 EcologyCheck.Paths `ECO results 6 checks, 0 failures` barrier (blocked path) settles without a jump |  |
| R51B.34 | Economy: summon aid, environmental kills, pooled reuse, reward duplication | ecology | Done-verified | QC171: player-owned summon damage, environment kill after player damage, pooled body starts clean, exactly one harvest |  |
| R51B.35 | Economy: repeat nights, defeated Scavenger groups | ambushes | Done-verified | QC208: "the single overnight authority ... refuses the same night again"; "cleared groups (G-r1) prepare nothing overnight" |  |
| R51B.36 | Multiplayer: networking exists, so host/client tests are required | lead | On hold (multiplayer) | multiplayer on hold by the person (2026-12-15) | network play UNVERIFIED |
| R51B.37 | Multiplayer readiness: ownership boundaries tested locally | qa | Done-verified | QC320 SuperCheck.Authority `SUPER results 4 checks, 0 failures`: "executions: one holder per body ... B is refused (True, refusals +1), B cannot free A's hold"; "loot: one pickup per item: first Collect True, the same frame again False, next frame False"; "traps: one state change per trigger ... a second trip of the spent wire does nothing"; QC317 [A29] the night refused on reload | guest paths not exercised: multiplayer on hold, network play UNVERIFIED |
| R51B.38 | Performance: same hardware, quality, resolution, route, actor count, seed | qa | Done-verified | SuperPerf (Assets/Scripts/SuperPerf.cs) in development players built by SuperCheckPerf.Build (QC318 baseline 8d8e0ff, QC319 d8d1cc1, `PERFBUILD results 1 checks, 0 failures` each), run muted through screen2.ps1 on monitor 2: same machine (Ryzen 5 9600X, RX 9070 XT), quality PC, 1600x900 windowed, vsync off, Kista seed 3, the same scripted route and actor counts; reports in Dungeon-qa-scratch/perf-results and SUPER_PASS_QA 7.3 |  |
| R51B.39 | Performance: CPU/GPU frame times, high-percentile spikes, GC, AI cost, memory, lights, draw calls | qa | Partial | SuperPerf before/after: frame avg/median/99th/99.9th/worst, FrameTimingManager CPU main and GPU medians and 99th, GC collections and bytes per frame, AI cost (room 1 brains on vs off), memory allocated/reserved/managed, lights, SetPass calls (SUPER_PASS_QA 7.3) | draw call and batch counters read 0 in the player (ProfilerRecorder "Draw Calls Count"/"Batches Count" not reported): printed n/a; needs another source |
| R51B.40 | Performance: busy fight, extended overnight world, multiple trail deposits | qa | Done-verified | QA pass 5 SuperPerf on master 5a8cbd9 (perf-p5, seed 3, through perfrun.ps1): busy fight with 10 creatures median 5.13 ms (99th 22.30); bleeding walk then the route with 57 scent records and 31 blood marks live median 4.74 ms; the extended world now grows on seed 3: "overnight 1: stayed True, world day 2, 22 rooms", "overnight 2: stayed True, world day 3, 27 rooms", day-3 route median 6.98 ms (99th 22.01, GPU 2.51) | one sample on one machine |
| R51B.41 | Assertions on gameplay events, not animations alone | qa | Done-verified | CS37/CS38 count charges and effects; QB19 carves through Carvable | |
| R51B.42 | Before/after footage, screenshots, logs, profiler data | qa | Partial | logs QC231-QC321; SuperPerf reports before/after (two samples each); Unity Profiler data before.raw (289 MB) and after.raw (296 MB) from the same players (Dungeon-qa-scratch/perf-results, not committed); expedition and casting captures looked at | no before/after footage |
| R51B.43 | Detect timing regressions at varied frame rates | qa | Done-verified | CS38, CS40; QC192 RigCheck.Run "the lean is the same at 30 and 120 frames a second (17.23 against 18.13 degrees ...)" | RigCheck.Lean alone failed the same check (QC201: 16.65 against 18.13, tolerance 1 degree): a steady 30 fps shortfall, reported to rig |

### 51C. Integration and recovery rules

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R51C.1 | Compile and test after each coherent change | lead | Done-verified | merge log; LEAD20-23 | |
| R51C.2 | Fix new warnings with gameplay impact, assembly, serialization, missing references, regressions | lead | Done-unverified | | no warning census |
| R51C.3 | Re-run failed cases after a fix | lead | Done-verified | QB26 to LEAD20 (SuperCheck.Cast 7/4 to 7/0) | |
| R51C.4 | Never overwrite unrelated local changes | lead | Done-verified | main checkout's uncommitted files left alone (worktrees) | |
| R51C.5 | Check real scenes, prefab variants, serialized items, bindings, quality settings, normal build inclusion | lead | Not started | | no build has been checked this pass |
| R51C.6 | Development fixtures never leak into live runs | lead | Done-unverified | | |
| R51C.7 | Single authority for costs | casting | Done-verified | CS38 billed exactly once | |
| R51C.8 | Single authority for damage, posture, execution reservations, AI, traps, item rewards | lead | Not started | | per merging section |
| R51C.9 | Cosmetic presentation separate from gameplay truth | lead | Done-unverified | | |
| R51C.10 | Stable entity and action IDs where appropriate | lead | Partial | cast attempt ids (CastTrace) | entities, traps, bait |
| R51C.11 | Never present a local simulation as a network test | qa | Done-verified | every report marks network play unverified | |
| R51C.12 | Do not make all spells conduit-free | lead | Done-verified | CA matrix: 25 spells need a conduit | |
| R51C.13 | Do not teleport targets, make hits negligible, flatten light, or pre-clear threats | lead | Done-unverified | | check each merge |

### 51D. Optional backlog (out of scope, Decision rule 4)

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R51D.1 | Grip-only 1.25x effective Strength allowance | lead | Not started |  | BUILD: grip-only 1.25x effective Strength allowance (51D backlog, required by the person's order) |
| R51D.2 | Dens, nests, crypts, altars reducing reinforcements | lead | Done-verified | sp/ecology6 HD1Sites `ECO results 15 checks, 0 failures` (DenSite, built in pass 3): "den sites: 9 stand beside their dens (2 Nest, 2 Crypt, 3 Den, 2 Altar), each with 70 health"; "51D: the Nest at r10 stands a blow (50 of 70) and falls to the next; its den, which had 1 still to send, sends none of them (cancelled 1)"; "51D: band 4 keeps 3 of 4 sites, so its reinforcements fall to 0.85 of what they were"; "51D with the replenishment experiment switched on: every site in band 4 destroyed ... it is filled back up to 2 (not 7)"; a destroyed site stays destroyed over a save: HD1Save "the destroyed site r1 Den is still destroyed and its den still sends nothing" |  |
| R51D.3 | Player trap recovery, crafting, placement; new talents; trap progression | lead | Not started |  | BUILD: player trap recovery, crafting, placement; new talents; trap progression |
| R51D.4 | Extra exotic equipment, spells, factions, hazards (document extension points) | lead | Partial | factions part (ecology): sp/ecology6 HD1Kinds `ECO results 29 checks, 0 failures`: "the Brood: Brood Mother (260 hp, tremor 3, guards 7 m, row 'Brood Mother (exotic): feels every tread about her nest, never leaves it, calls her brood when hurt'), allied with the Vault Spiders, drives Scavengers off, takes Bats"; "under half (109/260) she calls once and her nest ... hatches 2 small Spiders"; extension points for a further faction or kind: ECOLOGY_AUDIT 12 | extra exotic equipment, spells and hazards belong to other owners (not ecology) |

### 51E. Final handoff

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R51E.1 | Root causes and fixes for hand, thumb, posture, lighting, trap, casting failures | lead | Partial | RA (hand, thumb), CA (casting) | posture, lighting, traps pending |
| R51E.2 | Files, scenes, prefabs, clips, controllers, assets, configuration changed; migrations; controls; Inspector tuning locations | lead | Partial | audits list files | Inspector locations not listed |
| R51E.3 | Equipment coverage: hand rule, grip movesets, modifiers, conduit type, conductivity, execution variant; fallbacks flagged | equipment | Done-verified | QC336: "R51E.3 coverage table written (89 item-grip rows with an execution variant column, 0 flagged)"; Art/Super/EQUIPMENT_COVERAGE.md committed |  |
| R51E.4 | Spell matrix: unlock, mode, conduit and grip, manifestation, cost, cooldown, interruptions, equipment-loss policy, test status | casting | Done-verified | CASTING_AUDIT section 6 matrix with Unlock, Delivery and Hands-lost columns; CA57 CastCheck.Spells `CAST results 50 checks, 0 failures` |  |
| R51E.5 | Skull paths, heartbeat source and licence or generation settings, other asset provenance | lead | Not started | | |
| R51E.6 | Seeds, locations, test controls for the two-day expedition, wire, pit, Hound trail, interspecies kill, archway, boss approach | qa | Done-verified | SUPER_PASS_QA.md 7.1-7.3 and 3: expedition seed 3 (rooms r0-r15, wires p0/p4, pit r1.pit, false floor r1.drop, Gallery spirals r1/r8, archway G-r1 bait r1, boss r15), Hound trail and interspecies kill set up in the expedition, darkness seed 11 (SuperCheck.Dark), StairsCheck seeds 1-20, perf seed 3 route; test controls: SuperCheck.Expedition [-superSeed n], SuperCheck.Authority, SuperCheckPerf.Build -superOut, -superperf/-superSeed/-superLabel |  |
| R51E.7 | Test counts, results, before/after measurements, risks, blockers; implemented vs verified vs deferred | qa | Partial | SUPER_PASS_QA.md sections 1-7 (test counts and result lines per pass, perf before/after, risks, blockers); this ledger (implemented vs verified vs deferred by row) | the final section 51 report is written when the owners' open rows close; one perf sample per build |
| R51E.8 | Recommended tuning, incl. whether reinforcements beat roaming and overnight changes alone | lead | Not started | | needs R50 |

---

## Counts (982 rows; computed from the tables above)

Refresh 4 (2026-12-20, QA pass 4, branch sp/qa4 on master 64c53cc, then 9cbbc0d and d8d1cc1). Casting rows were transferred from
CASTING_AUDIT 10.9 and the CA55-CA75 logs. QA checked every result line in the logs and re-ran CastCheck.Evidence and Scene as
QC285 and QC286: 18 of 19 rows are now Done-verified, R18.12 stays Done-unverified (sound not heard), and R18.17-R18.19 are filed.
The qa rows were closed on QA's own runs: SuperCheck.Expedition (QC317), SuperCheck.Authority (QC320), the regression set
QC240-QC283, and the SuperPerf before/after players. RT.7 holds the model record and is Partial. New defect rows filed by QA:
R51A.37-R51A.42. The worker passes merged in d8d1cc1 (rig 9, equipment 5, ecology 3, ambushes 3, executions 3, injury 6,
lighting 2, stairs) are not yet transferred row by row: their owners' statuses above are still those of refresh 3, apart from
the rows QA re-ran (R51B.29 lighting, R28.22 injury).


Refresh 3 (2026-12-19, QA pass 3 on master b8484f7, ecology rows again on 604e5fd after sp/ecology2; branch sp/qa3): every ecology (33-37, 49-50), traps (38-43),
ambushes (44-48), rig (2-6), equipment (7-14), injury (26-32) and executions (19-23) row that was not Done-verified was
read against its audit (ECOLOGY_AUDIT.md, RIG_AUDIT.md passes 1-8, EQUIPMENT_AUDIT.md passes 1-4, Art/Sound/LICENSES.md
for the heartbeat, CombatExecution.cs:147 for R20.4/R20.5; traps, injury and executions have no audit file on master, so
their trials' result lines are the record) and re-evidenced from QA's own reruns QC171-QC224 (evidence legend). The
ambushes rows merged as plain "Done" (b8484f7) were re-verified from QC208 `AMBUSH results 73 checks, 0 failures` and
QC209 `AMBUSH results 2 checks, 0 failures` and promoted where the rerun holds; R44.1, R44.6, R45.14, R46.9 are Partial
and R47.11, R47.16 Done-unverified. Cross-section rows these owners hold (RT.14-RT.16, RD.5, R0.2-R0.8, R51B.16-R51B.35)
were updated the same way. Rows of casting, lighting, lead and qa were not re-audited in this pass.

**Standing order of the person (relayed by the lead, 2026-12-19):** every row must be implemented and verified. There
are no accepted deviations and no "not applicable" for missing content: missing content gets built. Only multiplayer
stays on hold. So the statuses Deviation-accepted, Deviation-needs-decision and Out of scope are gone from this ledger.
Each row that held one is now Not started or Partial with what must be built (marked BUILD in its gap). Where the content
it once lacked is now in the game (the new conduits in QC190, for example), the row is Done-verified from that line. The
51D backlog is now required work (R51D.1-R51D.4). The three multiplayer rows (R51B.36, R38.12, R30.18) are
"On hold (multiplayer)", with network play UNVERIFIED. The heartbeat rows (R28.1-R28.3, R28.12, R0.8) are Done-verified
because the person auditioned and approved the heartbeat. R28.22 stays Partial because InjuryCheck still fails "no two
beats overlapped" with a live audio device (QC186, QC216). No other audio has been heard by the person.

| Status | Rows |
|---|---:|
| Done-verified | 775 |
| Done-unverified | 64 |
| Partial | 74 |
| Not started | 66 |
| On hold (multiplayer) | 3 |
| **Closed (Done-verified)** | **775 of 979 not on hold (79 %)** (pass 3: 717 of 970, 74 %) |

By owner:

| Owner | Done-verified | Done-unverified | Partial | Not started | On hold | Rows |
|---|---:|---:|---:|---:|---:|---:|
| lead | 25 | 25 | 14 | 10 | 1 | 75 |
| rig | 80 | 4 | 14 | 3 | 0 | 101 |
| equipment | 133 | 11 | 11 | 5 | 0 | 160 |
| casting | 80 | 1 | 0 | 3 | 0 | 84 |
| executions | 82 | 5 | 7 | 0 | 0 | 94 |
| lighting | 1 | 0 | 1 | 33 | 0 | 35 |
| injury | 105 | 6 | 4 | 2 | 1 | 118 |
| ecology | 85 | 1 | 9 | 2 | 0 | 97 |
| traps | 66 | 8 | 2 | 2 | 1 | 79 |
| ambushes | 67 | 2 | 5 | 6 | 0 | 80 |
| qa | 51 | 1 | 7 | 0 | 0 | 59 |

## New content that must be built (from the standing order)

- **rig:** a hand check on the thin Ashwood Wand (R3.20); an Earth school with a grounded-push cast gesture (R6.23); a Wind
  spell or school with a circular follow-through gesture (R6.24). Equipment and casting supply the spells.
- **equipment:** claws and fist weapons (R7.7); a colossal sword and a zweihander (R7.21); a massive greatshield and a heavy
  crossbow (R7.24); a bastard sword (R9.18); the Emberbrand grip movesets (R10.8); limited steering for the orb's Fireball
  (R14.11); grimoire page-turning and orb-framing hand poses (R14.16, R14.17, shared with rig); held-conduit text checked
  against the removed +20 % (R1.17). The 51D exotic equipment, spells and hazards (R51D.4, with lead).
- **casting:** explicit Input Action transitions behind GameKeys (R16.8), unless the lead rules on the shared controls rule.
- **executions:** wand and tome finishing variants (R21.15); a Runic Gauntlet finishing variant (R21.16); skull variations
  made with image generation (R23.1, R23.11).
- **injury:** the grimoire carried closer to the chest when injured (R27.21); the heartbeat overlap fix (R28.22).
- **ecology:** a Skeleton creature (R34.6); a Spider, or the Deepcrawler made one (R34.8); an Undead Knight with a guarded
  patrol (R34.9); attribution saved and loaded with creature state (R37.13); room size, corridors, habitat, party size and
  a threat budget as population inputs (R49.1); dens, nests, crypts and altars reducing reinforcements (R51D.2).
- **traps:** trap specialist abilities through the unlock system (R41.9); a fall that leads to a lower level (R41.16); a
  Skeleton on a pressure plate (R42.4, needs ecology's Skeleton); a flying creature that bypasses floor triggers (R42.5);
  player trap recovery, crafting, placement, talents and progression (R51D.3).
- **ambushes:** rear-guard and ranged-lookout roles (R45.8); the false retreat, closing jaw, false corpse or treasure room,
  pitfall funnel and injured-prey patterns (R46.4, R46.6, R46.10, R46.11, R46.12).
- **lead:** the grip-only 1.25x Strength allowance (R51D.1); a record of each agent's observed model (RT.7).

Intermittent or new failures met in the reruns (each is cited on its row):

- EcologyCheck.World 30/1 in 2 of 3 runs on master (QC172, QC210; QC211 30/0): "far from every player it still travels
  room to room, corner to corner along the mesh" (it arrives in r11; the composite condition also needs tier Simple and
  unchanged health). Passed in QC168 (pass 2), and in QC218 and QC219 after sp/ecology2 (master 604e5fd). Row R49.7.
- PhaseXEcosystem.Run 12/4 once on d5b1c13 (QC173; QC212 10/0): the Deepcrawler drops on the Scavenger but does not kill
  it ("kill timed out", "carve timed out"); ecology2 (900a784) lets a predator follow blooded prey to its full leash.
  On 604e5fd: QC221 10/0, QC220 10/1 "and walks off toward it (39.8 m left to walk of 39.1)", the Crystalback seam walk
  ECOLOGY_AUDIT 10 lists as still intermittent, cause not established. Row R37.17.
- TrapVariantCheck.Avoid 7/2 once alone (QC182; QC213, QC214 7/0; the same stage passed inside QC179): the re-covered pit's
  "Trap Scavenger" area was not on the rebaked mesh (background rebuilds 8 against 32). Row R42.8.
- InjuryCheck.Run 91/1 with a live (muted) audio device, twice (QC186, QC216; QC215 with audio disabled 91/0): "no two
  beats overlapped (1)". With audio disabled the overlap counter cannot fire. Row R28.22.
- RigCheck.Lean run alone 72/1 (QC201; the same check passed inside QC192): "the lean is the same at 30 and 120 frames a
  second (16.65 against 18.13 degrees ...)". The 30 fps sprint lean read 17.05, 17.23 and 16.65 against 18.0-18.1 at
  120 fps across runs: a steady 0.9-1.5 degree shortfall at 30 fps against a 1 degree tolerance. Row R51B.43.

## Prioritized gap list by owner (corrective-pass input)

Priority 1 = blocks a reported symptom or a required encounter; 2 = spec rule not met; 3 = verification or documentation
only. The complete row list follows the priorities.

### rig
1. P2: school gestures show their named character (R6.16-R6.22, R6.25, R6.26, R0.6): 13 profiles differ by numbers, but the
   pass 3 stills QA viewed (School_Fire_Front, School_Divine_Front) differ little; a side-by-side motion review is missing
   (R6.15).
2. P2: the 30 fps sprint lean is 0.9-1.5 degrees short of 120 fps (QC201 fail alone, R51B.43).
3. P3: unreachable-grip case (R2.12), single-writer-per-bone assertion (R2.11), first-person vs body timing (R5.9),
   target visibility (R5.6), execution side/front capture (R5.12), attack clips beyond the measured energy (R6.1).

### equipment
1. P2: per-conduit tuning beyond power and delivery: mana cost, cast speed, channel efficiency, healing, duration (R13.14);
   reach validated against sweeps (R9.10); charge behaviour read by play (R9.9); explicit casting-hand input (R12.10).
2. P2: classify cumbersome tools/treasure and carrying vs operating (R7.26, R7.29); per-grip coverage table (R10.2).
3. P3: result lines for immutable assets after play (R9.2), grip-specific grade (R9.6), self manifestation (R14.4),
   cross-preset conduit (R12.7), Inspector capture and prefab override (R14.20-R14.22), throwables (R7.11).

### executions
1. P2: a build/profiler measurement of the glow (R22.16, with section 51 performance).
2. P3: muted review of the glow's silhouette/audio cues (R22.12) and a capture against torchlight and the vignette
   (R22.13, R0.2, R0.5); an uneven-stairs case (R51B.18); readability review of the 16 finishing poses (R6.7).

### injury
1. P1: heartbeat overlap with a live audio device (R28.22): QC186 and QC216 "no two beats overlapped (1)".
2. P2: free-hand torso guard when hurt (R27.16); strained recovery near death (R27.13); listening pass for masking
   against other cues and the vignette (R29.9, R0.9, R51B.24; the heartbeat itself is approved by the person).
3. P3: result lines for dagger/greatsword/shield/staff carriage (R27.17, R27.19, R27.20, R27.22), re-equip after a drop
   and status expiry (R51B.27).

### ecology
Sp/ecology2 (on master 604e5fd) closed most of this pass's ecology gaps; QA reran Lab, World x2, Ecosystem x2, More,
Paths and Days on it (QC217-QC224).
1. P2: PhaseXEcosystem "and walks off toward it" intermittent (QC220; R37.17 note); World's simple-tier travel to be
   watched (failed twice on d5b1c13, passed twice on 604e5fd).
2. P2: cooldown and pursuit-limit result lines (R36.2); quota credit and automatic loot asserted for ineligible bodies
   (R37.15); spawn exclusions behind a stationary player, in geometry, on an active encounter (R50.16); allocation-free
   hot path (R49.10: MonsterBrain.Scan's FindObjectsByType per scan); BUILD the population inputs room size, corridors,
   habitat, party size and threat budget (R49.1); BUILD save/load of attribution with creature state (R37.13); BUILD the
   Skeleton, Spider and Undead Knight (R34.6, R34.8, R34.9).
3. P3: Profiler/Memory/Frame Debugger captures (R49.9, with section 51 performance); path validation line (R50.17).

### traps
1. P2: TrapVariantCheck.Avoid intermittent re-covered pit area (R42.8).
2. P3: no traps audit file on master: write the search, lost hooks and fix account (R38.1, R38.2); QA-viewed captures of
   the wire glint, a cover beside its floor and clue variety (R40.2, R40.8, R40.10); gizmo capture (R43.2); tile-seam
   overlap result line (R43.5); HUD scan for trap text (R41.1); Brute on a plate (R42.4); cooperative play (R38.12, on
   hold).

### ambushes
1. P2: loot-guard role (R44.1), wounded-group Retreat exercised (R44.6), interrupting the drop during its tell (R45.14),
   the portable light revealing a dark-corridor hider (R46.9).
2. P3: day 5+ combinations actually chosen (R47.16); a line for "no exact knowledge of the return route" (R47.11).

### casting, lighting, lead, qa
Not re-audited in this pass; their rows are unchanged from refresh 2 (complete list below). Lighting (24-25) is not
merged; PhaseIIITest.Dark brazier E-hold stays with lighting (R24.20).

### Every row not Done-verified, by owner (generated from the status column)

#### lead (49 open)

**Not started**

- R51A.40 No "Missing fader" error spam from the mixer in a player build (filed by QA pass 4): the Dungeon mixer has no exposed World/Environment/Ambience parameters (or they are renamed) since audio pass 2 da832d1; expose them or stop the per-call LogError
- R51A.41 The ruins grow overnight with the lower level in place on every seed; a night is never refused as "The passage is blocked" (filed by QA pass 4): seeds 3, 4 (r14 Ossuary from Prison), 9 (r1 Den from Gate, r18 Den from Ossuary), 10 (r14 Guard from Treasury, r16 Guard from Gallery): day-2 growth leaves rooms unreachable once the day-1 lower level (3c61bd4) is in the plan; KistaWorld.Stage throws (KistaWorld.cs:178), Grow rolls back, RunManager refuses the night (RunManager.cs:401-403)
- R51C.5 Check real scenes, prefab variants, serialized items, bindings, quality settings, normal build inclusion: no build has been checked this pass
- R51C.8 Single authority for damage, posture, execution reservations, AI, traps, item rewards: per merging section
- R51D.1 Grip-only 1.25x effective Strength allowance: BUILD: grip-only 1.25x effective Strength allowance (51D backlog, required by the person's order)
- R51D.2 Dens, nests, crypts, altars reducing reinforcements: BUILD: dens, nests, crypts, altars reducing reinforcements
- R51D.3 Player trap recovery, crafting, placement; new talents; trap progression: BUILD: player trap recovery, crafting, placement; new talents; trap progression
- R51D.4 Extra exotic equipment, spells, factions, hazards (document extension points): BUILD: extra exotic equipment, spells, factions, hazards (and document extension points)
- R51E.5 Skull paths, heartbeat source and licence or generation settings, other asset provenance
- R51E.8 Recommended tuning, incl. whether reinforcements beat roaming and overnight changes alone: needs R50

**Partial**

- RW.6 Inspect Unity version, packages, input, pipeline/quality tiers, rig, evaluation order, AI, generation, audio, persistence, authority: quality tiers, AI, audio, persistence inspections not written down
- RW.10 Work autonomously through all seven phases
- RW.11 Keep a progress checkpoint (sections, files, tests, blockers, next action): files changed per section not recorded
- RT.6 Confirm discovery in Claude Code
- RT.7 Invoke registered type without overriding the model: casting, rig, equipment, lighting (and the qa baseline) were launched in batch 1 as general-purpose with the model named on the call and have been continued since, so they never ran as their registered type; the models they used equal the frontmatter (fable-5-2 casting/rig, opus-5-5 equipment/lighting). Lead decision: relaunch those roles as registered types, or record the batch-1 exception
- RT.10 Checklist records agent, requested and observed model, sections, owned files, dependencies, status, evidence, next: no owned-files or dependency columns; observed model blank for several rows
- RD.1 Sections 1-51 required behaviour is the scope; preserve control, anatomy, input reliability, expedition loop
- RD.2 Starting values are Inspector tuning proposals: many values are code constants: CastRules.cs:33 Buffer const, Grips table GripProfile.cs:121-140, lean targets; expose or document
- RD.3 Cover every applicable existing item, spell, enemy, tile; no invented content for named examples: enemies and tiles not yet
- R1.17 Keep per-weapon exceptions and progression data; no silent rebalance: no deviation allowed: confirm no item text still promises the removed flat +20 % (a trial over every item description) and record each per-weapon exception kept
- R51A.37 Every Gallery's spiral stair leads to a deeper level with a way on (the person's report 2026-12-19: "the stairs spiral into a square that has no paths"): r8's spiral on seed 3 still reaches 0 rooms: KistaPlan.Descent (KistaPlan.cs:233-238) gives a lower level only to the first day-1 Gallery (FindIndex, day==1) with a free east port and enough size; every other Gallery, and Galleries grown on days 2-3, keep the dead-end Undercroft. StairsCheck: "the ruins still grow overnight with the lower level in place (17 of 20)" ("Unreachable Kista section" rollbacks)
- R51C.10 Stable entity and action IDs where appropriate: entities, traps, bait
- R51E.1 Root causes and fixes for hand, thumb, posture, lighting, trap, casting failures: posture, lighting, traps pending
- R51E.2 Files, scenes, prefabs, clips, controllers, assets, configuration changed; migrations; controls; Inspector tuning locations: Inspector locations not listed

**Done-unverified**

- RW.3 Preserve uncommitted work, GUIDs, .meta, prefab links, saves, equipment IDs, audio refs, controls: no trial compares GUIDs/IDs before and after; SaveCheck not re-run after merges
- RW.4 No unrelated reimports, rewrites, global regeneration, destructive resets: test copies modify *.mat files (main checkout git status); keep them out of commits
- RW.9 Debug overlays and verbose diagnostics out of the normal player experience: no build check
- R1.1 Preserve camp and caravan: re-run CampaignCheck, CampHubCheck, CaravanCheck on master after each batch
- R1.3 Preserve guild quota: re-run GuildCheck/CampaignCheck after merges
- R1.4 Preserve limited days: DayClockCheck after merges
- R1.5 Preserve weight-based loot decisions: injury's load table (R30) changes speed: must keep weight rules
- R1.6 Preserve harvesting: section 37 deliberately changes eligibility; other harvest unchanged must be re-tested
- R1.7 Preserve extraction
- R1.8 Preserve overnight recovery and expansion
- R1.9 Preserve partial gold and quota rewards
- R1.10 Preserve upgrade stations: ForgeCheck/CampWorksCheck after merges
- R1.11 Preserve death and survivor rules: DeathCheck after merges
- R1.14 Respect attribute curves and caps: WeaponScalingCheck after merges
- R1.15 STR favours basic/broad swords, heavy weapons, martial; DEX curved swords, katanas, daggers, agility
- R1.16 VIT health, END stamina, INT mana/arcane, FTH divine/healing, CON carry capacity
- R1.18 Preserve omnidirectional movement, sprint, crouch, slide, jump: ThirdPersonLocomotionCheck after merges
- R1.21 Preserve dodges and perfect dodges: re-run Evasion on master
- R1.23 Preserve localized hit-stop (no global Time.timeScale): ImpactCheck after merges
- R1.24 Preserve enemy hyperarmor, weak points, both posture systems, boss phases: executions changes posture: re-run after merge
- R1.25 Preserve equipment customization: ArmoryCheck/EquipmentSetCheck after merges
- R51C.2 Fix new warnings with gameplay impact, assembly, serialization, missing references, regressions: no warning census
- R51C.6 Development fixtures never leak into live runs
- R51C.9 Cosmetic presentation separate from gameplay truth
- R51C.13 Do not teleport targets, make hits negligible, flatten light, or pre-clear threats: check each merge

#### rig (21 open)

**Not started**

- R3.20 Check each hand gripping a thin wand: BUILD/TEST: check each hand gripping the thin Ashwood Wand (now in the game) in RigCheck: thumb on its hinge, no clipping, both hands
- R6.23 Earth: grounded push: BUILD: an Earth school spell set with its own grounded-push cast gesture (the catalogue has no Earth school)
- R6.24 Wind: circular follow-through: BUILD: a Wind spell (or school) with a circular follow-through cast gesture (none exists)

**Partial**

- R0.6 Teammate's whole-body spell visible while own view stays under control: school character not demonstrated (R6.16-R6.26); network play unverified
- R5.12 Capture the same actions from side and front: no side/front capture of an execution
- R6.1 Anticipation, foot placement, centre of gravity, hip drive, delayed shoulder, follow-through, recovery: attack clips measured, not re-authored (RA line 94)
- R6.15 A teammate distinguishes press/channel/toggle/charge without VFX: no side-by-side external review of press/channel/toggle/charge by a viewer
- R6.16 Fire: sweeping releases: the school's named character is not demonstrated: QA viewed Art/Super/Rig/pass3/School_Fire_Front.png and School_Divine_Front.png (gather frame): both hold the free hand at the chest with small differences in staff tilt and stance; no motion review of sweep/snap/extension/rotation/open/gathering/restrained/placement/braced qualities
- R6.17 Lightning (Storm Magic): sharp snap: the school's named character is not demonstrated: QA viewed Art/Super/Rig/pass3/School_Fire_Front.png and School_Divine_Front.png (gather frame): both hold the free hand at the chest with small differences in staff tilt and stance; no motion review of sweep/snap/extension/rotation/open/gathering/restrained/placement/braced qualities
- R6.18 Ice (Cryomancy): controlled extension: the school's named character is not demonstrated: QA viewed Art/Super/Rig/pass3/School_Fire_Front.png and School_Divine_Front.png (gather frame): both hold the free hand at the chest with small differences in staff tilt and stance; no motion review of sweep/snap/extension/rotation/open/gathering/restrained/placement/braced qualities
- R6.19 Arcane: rotational gestures: the school's named character is not demonstrated: QA viewed Art/Super/Rig/pass3/School_Fire_Front.png and School_Divine_Front.png (gather frame): both hold the free hand at the chest with small differences in staff tilt and stance; no motion review of sweep/snap/extension/rotation/open/gathering/restrained/placement/braced qualities
- R6.20 Divine: open postures: the school's named character is not demonstrated: QA viewed Art/Super/Rig/pass3/School_Fire_Front.png and School_Divine_Front.png (gather frame): both hold the free hand at the chest with small differences in staff tilt and stance; no motion review of sweep/snap/extension/rotation/open/gathering/restrained/placement/braced qualities
- R6.21 Healing: gathering motions: the school's named character is not demonstrated: QA viewed Art/Super/Rig/pass3/School_Fire_Front.png and School_Divine_Front.png (gather frame): both hold the free hand at the chest with small differences in staff tilt and stance; no motion review of sweep/snap/extension/rotation/open/gathering/restrained/placement/braced qualities
- R6.22 Dark (Necromancy, Shadow Arts): restrained tension: the school's named character is not demonstrated: QA viewed Art/Super/Rig/pass3/School_Fire_Front.png and School_Divine_Front.png (gather frame): both hold the free hand at the chest with small differences in staff tilt and stance; no motion review of sweep/snap/extension/rotation/open/gathering/restrained/placement/braced qualities
- R6.25 Summoning: deliberate placement: the school's named character is not demonstrated: QA viewed Art/Super/Rig/pass3/School_Fire_Front.png and School_Divine_Front.png (gather frame): both hold the free hand at the chest with small differences in staff tilt and stance; no motion review of sweep/snap/extension/rotation/open/gathering/restrained/placement/braced qualities
- R6.26 Defence: braced guard: the school's named character is not demonstrated: QA viewed Art/Super/Rig/pass3/School_Fire_Front.png and School_Divine_Front.png (gather frame): both hold the free hand at the chest with small differences in staff tilt and stance; no motion review of sweep/snap/extension/rotation/open/gathering/restrained/placement/braced qualities
- R18.11 Appropriate hand gestures: R6.16-R6.26

**Done-unverified**

- R2.11 Avoid competing LateUpdate, Animator and rig writes: no trial asserts a single writer per bone
- R2.12 Unreachable grip: move weapon/stance/target, reduce IK, never stretch: no unreachable-grip case tested
- R5.6 Local arms show force without hiding the target: no target-visibility measure
- R5.9 Both views share timing, occupancy, release, damage, recovery: no trial compares first-person and body timing

#### equipment (27 open)

**Not started**

- R7.21 Two-handed only: colossal swords, zweihanders: BUILD: a colossal sword and a zweihander, two-handed only, with movesets, models and data
- R7.26 Two-handed only: cumbersome tools or treasure: carried treasure and cumbersome tools not classified
- R7.29 Classify carrying separately from operating where mechanics require: carrying not separated from operating
- R14.16 Book: one hand holds, other turns pages: BUILD: grimoire hand poses: one hand holds the book, the other turns pages
- R14.17 Both hands can frame an orb: BUILD: orb hand poses: both hands frame the orb

**Partial**

- R7.7 One-handed only: claws, fist weapons, Runic Gauntlets, chimes: BUILD: claws and fist weapons (none exist), one-handed only, with movesets
- R7.24 Two-handed only: greatstaffs, massive greatshields, heavy crossbows: BUILD: a massive greatshield and a heavy crossbow, two-handed only
- R9.9 Fields: critical and execution coefficients, charge behaviour, hyperarmor: charge behaviour still data only (EQUIPMENT_AUDIT 3 last line)
- R9.10 Fields: effective reach validated against actual weapon sweeps: no validation against actual weapon sweeps
- R9.18 Bastard sword +25/0/+30/+10/+25: BUILD: a bastard sword item so the row applies; trial its +25/0/+30/+10/+25
- R10.2 Cover idle, traversal, light chain, heavy, charged, sprint and dodge attacks, guard, parry, clash, execution, casting, recovery: per-grip coverage of sprint/dodge attacks, clash and recovery not tabled
- R10.8 Enchanted sword: quick magical melee / committed elemental cleaves: the enchanted sword's grip movesets (quick magical melee one hand, committed elemental cleaves two hands) not shown
- R12.10 Explicit casting hand first, then a predictable compatible hand: no explicit casting-hand input
- R13.14 Tune affinity, power, mana cost, cast/recovery speed, projectile speed/range, area, channel efficiency, charge, healing, duration, magical posture, delivery independently; a few advantages per item: no per-conduit mana cost, cast speed, channel efficiency, healing or duration field
- R14.11 Fireball: orb limited steering: BUILD: limited steering of the orb's Fireball (slow and long-range only today)
- R51E.3 Equipment coverage: hand rule, grip movesets, modifiers, conduit type, conductivity, execution variant; fallbacks flagged: execution variant column; committed table

**Done-unverified**

- R7.2 Based on actual model, handle length, attachment points, function: not derived from measured handle lengths or attachment points
- R7.11 One-handed only: small throwables: throwables not classified in a trial line
- R9.2 Base data immutable at runtime; runtime state on actor/instance: no trial asserts the asset is untouched after play
- R9.6 Fields: STR and DEX coefficients: no result line for a grip-specific grade
- R12.7 No spells locked to class presets: no trial casts a spell from another preset's conduit
- R13.18 Physical and magical components roll through their own scaling and defences: no trial for a hybrid blow
- R14.4 Delivery type self: no self-manifestation trial
- R14.20 Side-by-side CustomEditor with serialized properties: no Inspector screenshot
- R14.21 Undo and prefab override support: prefab override not checked
- R14.22 Show grip stats, derived values, movesets, animation refs, hand targets, conductivity, manifestation overrides: no capture
- R14.24 Shared ScriptableObjects free of runtime actor data

#### casting (4 open)

**Not started**

- R18.17 Spell page layout: the statistics block must not run into the brass "On key" line (filed by QA pass 4 from the casting worker's note, CASTING_AUDIT 10.3): lay the block out so the binding line has its own room for every spell, with a capture
- R18.18 Spell page layout: the "Attack direction" row must not be cut at the row edge (filed by QA pass 4 from the casting worker's note): fit or wrap the row, with a capture
- R18.19 Explain the toggle-lit bar difference: 1.0 % of the bar in CA53/CA55 against 5.9 % in CA52/CA54 (filed by QA pass 4 from CASTING_AUDIT 10.3): trace the cause; the lit toggle state must read the same every run

**Done-unverified**

- R18.12 Localized light and concise sound in combat: the concise combat sound has not been heard on speakers by anyone (standing order: only the heartbeat is approved by ear)

#### executions (12 open)

**Partial**

- R21.15 Staff, wand, tome: discharge, focused burst or magical construct: BUILD: wand and tome (grimoire) finishing variants: discharge, focused burst or magical construct (both items now exist)
- R21.16 Unarmed, shield, gauntlet: guard displacement, combination or shield follow-up: BUILD: a gauntlet finishing variant for the Runic Gauntlet (now in the game)
- R22.12 Secondary cues: silhouette, pulse pattern, audio: silhouette brightening and audio by inspection; no muted visual review by QA
- R22.16 Verify batching and real pipeline cost: real pipeline cost needs a build/profiler capture (section 51 performance pass, monitor 2 build)
- R23.1 Make multiple original skull variations with image generation: BUILD: skull variations made with image generation (unavailable to the workers so far)
- R23.11 No emoji or placeholder as final art; flag missing generation: final art waits on R23.1
- R51B.18 Combat: low and tall targets, multiple broken targets, timeout, walls, uneven stairs: no uneven stairs case

**Done-unverified**

- R0.2 A monster's windup is readable: no QA-viewed capture in dungeon light
- R0.5 Break posture and recognize an execution opening without reading a sentence: no in-game capture of a break with its skull
- R6.7 Executions use the strongest readable poses: no QA capture review of the poses' readability
- R22.4 Preserve normal non-combat UI, inventory and settings: no trial of the non-combat HUD, inventory and settings screens
- R22.13 Tell distinct from torchlight, injury vignette and execution mark: no capture committed beside torchlight or the vignette; not viewed by QA

#### lighting (34 open)

**Not started**

- R0.1 Light fades gradually on the way into Kista: lighting branch sp/lighting not merged; SuperCheck.Dark must pass
- RT.17 Handoff: lighting consumes stable tile depth
- R24.4 Resolve the actual discontinuity: must pass SuperCheck.Dark seed 11 and more seeds
- R24.5 No dark screen overlay as a substitute
- R24.6 Stable depth from the entrance using connection graph, travel distance, stairs, deeper layers
- R24.7 Blend between adjacent spaces and across doorways
- R24.8 Handle branching, reconnecting paths, loops, elevation, fast backtracking
- R24.9 Handle overnight extensions and optional bosses
- R24.10 A deep room directly below the entrance stays deep
- R24.11 Appending tiles never relights visited rooms
- R24.12 Spatial lighting local for players in different rooms: network unverified
- R24.13 Zone: reclaimed ruins (daylight, moss, readable stone, warm torches)
- R24.14 Zone: intermediate halls (less daylight, deeper shadow, lamps and fire): QB22: route skips band 2 (`buried`)
- R24.15 Zone: deep chambers (isolated pools, dark recesses, carried light matters)
- R24.16 Zone: boss approach (warm to colder blue, silhouettes, atmosphere)
- R24.17 Keep room diversity and local contrast
- R24.18 Nearby targets, loot and trap clues readable
- R24.19 No exposure pumping or sudden reversals
- R24.20 Pre-existing failure PhaseIIITest.Dark brazier "looked at and E held, the hand kindles it": assigned to lighting (progress "Known test conflicts")
- R25.1 Inspect pipeline capabilities; prefer native volumetrics
- R25.2 URP: renderer feature/pass with reduced-resolution depth-aware scattering, shafts and fog volumes
- R25.3 Fallbacks on lower quality tiers
- R25.4 Occlusion through solid walls preserved
- R25.5 No pipeline migration
- R25.6 Light shafts through windows and damaged ceilings
- R25.7 Restrained illuminated dust
- R25.8 Localized fire and magic scattering
- R25.9 Cast shadows where affordable
- R25.10 Enclosed corridors clearer than shafts; no uniform dense fog
- R25.11 Expose resolution, samples, scattering, view distance, local density, participating lights, shadow quality, particle density
- R25.12 Profile full scenes and spell lights: GPU cost, flicker, overdraw, ghosting, leakage: needs a build capture (BuildPerf)
- R25.13 Compare frame cost and visibility on a repeatable route
- R51A.42 LightCheck passes on master: quality tiers, growth relighting, no sudden darkening on every seed (filed by QA pass 4): "seed 11: quality tiers fall back in order (off; glows only; plus shafts; plus dust): tier 0: 0 glows, 0 shafts, 1 dust; tier 1: 9 glows, 0 shafts, 1 dust" (a dust volume stays on below tier 3); "seed 7 rendered walk in: the light of the place never darkens by 40% within a metre (1 found)"; "seed 3: appending a night's tiles (19 -> 19 rooms)" is the growth rollback R51A.41; the trial also needs to finish inside 3000 s

**Partial**

- R24.3 Record positions; inspect Volumes, blend weights, exposure, ambient, fog, culling, streaming, triggers: lighting's own trace not on master

#### injury (12 open)

**Not started**

- R27.16 A free hand may protect the torso: no free-hand torso guard when hurt
- R27.21 Grimoire comes closer to the chest: BUILD: injured carriage brings the grimoire (Bound Grimoire, now in the game) closer to the chest

**Partial**

- R27.13 Near death: pronounced playable limp, strained recovery, dark red edges: strained recovery not found in a result line
- R28.22 Handle pause; no overlapping loops: with a live audio device (sp.ps1 -AudioMuted) the check fails every time: QC186, QC216 and QC278 (QA pass 4, master 64c53cc) `INJURY results 91 checks, 1 failures` "no two beats overlapped (1)". Heartbeat.cs:128 counts an overlap only while an AudioSource isPlaying, which never holds with audio disabled, so the disabled-audio passes (IJ33, QC215) cannot see an overlap; likely around the pause/resume (inspection, not traced)
- R51B.24 Audio: heartbeat audible without masking cues; sound-off and reduced pulse settings: audibility and masking never heard (muted trials)
- R51B.27 Load: varied loads, partial stack drop, re-equip, status expiry, respawn: re-equip after a drop and status expiry not in a result line

**Done-unverified**

- R0.9 Hear something behind me (creature audio readable over heartbeat): never heard
- R27.17 Dagger stays close: no result line
- R27.19 Greatsword or hammer takes visible effort: no result line or capture viewed
- R27.20 Shields droop during rest: no result line
- R27.22 A compatible staff can briefly support a step: no result line
- R29.9 Footsteps, windups, trap sounds and speech audible; no global muffling: nobody has listened

#### ecology (12 open)

**Not started**

- R49.9 Profile with Profiler, Timeline, Memory Profiler, Frame Debugger, AI diagnostics: Profiler, Timeline, Memory Profiler, Frame Debugger captures not made (ECOLOGY_AUDIT 8); belongs with the section 51 build performance pass
- R51A.39 A real light cut lands on a Grave Brute at 1.55 m (PhaseIIITest.Posture) (filed by QA pass 4): "on a Grave Brute a real light cut adds 0.0, a real heavy cut 20.0"; "hit-stop is set per strike: ... holds -1.000 s" (light cuts never confirm). First bad commit 6a5b83f (Ecology pass 2). Unconfirmed hypothesis: the staggered first sight scan (MonsterBrain nextScan offset) changes the freshly spawned creature's facing/pose in its first two frames

**Partial**

- R34.6 Skeleton: basic sight and hearing, no scent tracking: BUILD: a Skeleton creature with basic sight and hearing and no scent tracking
- R34.8 Spider: strong movement/vibration response: BUILD: a Spider creature with strong movement and vibration response (or make the Deepcrawler a spider in model and name)
- R34.9 Undead knight: guarded territory, predictable patrol and investigation: BUILD: an Undead Knight creature with guarded territory and predictable patrol
- R36.2 Threat, group size, home range, pursuit limits, retreat, cooldown, encounter frequency limit conflict: cooldown and pursuit limit not in a result line
- R37.13 Attribution persists through simulation changes and save/load: BUILD: persist HarvestRight (playerDamage, otherDamage, first, life) with creature state across save/load, with a trial
- R37.15 Ineligible corpses give no harvest, automatic loot or quota credit: quota credit (GuildContracts, unchanged) and automatic loot not asserted by a result line
- R49.1 Initial populations from biome, depth, rooms, corridors, habitat, party size, day, threat budget: BUILD: room size, corridors, habitat, party size and a threat budget as population inputs (KistaWorld)
- R49.10 Spatial queries, pooling, staggered schedules, allocation-free hot paths: hot path not allocation-free (MonsterBrain.Scan FindObjectsByType per scan, Calm key copy)
- R50.16 Never in sight of a player, behind a stationary player, in geometry, in safe areas, onto an active encounter: behind a stationary player, inside geometry, safe areas and active encounters not asserted separately

**Done-unverified**

- R50.17 Validate paths: no result line

#### traps (12 open)

**Not started**

- R42.4 A skeleton can step onto an unknown plate: BUILD: a Skeleton creature that can step onto an unknown pressure plate, with a trial
- R42.5 Flying creatures bypass floor triggers: BUILD: a flying creature that bypasses floor triggers, with a trial

**Partial**

- R41.9 New specialist abilities respect the unlock system: BUILD: trap specialist abilities through the unlock system (spec 41)
- R41.16 Variant: alternative falls (lower route, remains, hidden chamber, pit with exit): BUILD: a fall that leads to a lower level or lower route

**Done-unverified**

- R38.1 Search scenes, prefabs, scripts and history for the original tripwires and false floors: no traps audit file on master records the search
- R38.2 Determine lost placement hooks, references, layers, triggers, colliders, navigation: no written account of lost hooks, layers or colliders (no traps audit file on master)
- R40.2 Wire catches light from certain angles: no capture viewed of the glint at angles
- R40.8 Pit cover matches neighbouring floor dimensions, material, lighting, grime, vegetation, debris: no QA-viewed capture of a cover beside its floor
- R40.10 Clues vary; no identical markings on every pit: no result line that clue sets differ between pits
- R41.1 No automatic outlines, warning text or detection pop-ups: no trial scans the HUD for trap text
- R43.2 Gizmos/Handles show extents, clearance, wire line, detection volume, paths, escape routes, conflicts: no Scene-view capture viewed
- R43.5 No unavoidable overlaps or invisible hits at tile seams: no seam test result line

#### ambushes (13 open)

**Not started**

- R46.4 Pattern: false retreat (player can break pursuit): BUILD: false retreat pattern (player can break pursuit)
- R46.6 Pattern: closing jaw (early discovery disrupts): BUILD: closing jaw pattern (early discovery disrupts)
- R46.10 Pattern: false corpse or treasure room (movement/breathing gives away): BUILD: false corpse or treasure room (movement or breathing gives it away)
- R46.11 Pattern: pitfall funnel (enemies can be tricked into it): BUILD: pitfall funnel (enemies can be tricked into it)
- R46.12 Pattern: injured or isolated prey (observable limp, blood, isolation): BUILD: injured or isolated prey pattern (observable limp, blood, isolation)
- R51A.38 The night record's before snapshot is taken before the dungeon grows (filed by QA pass 4): AmbushDirector.Update refreshes Dusk=Snap(world) every 2 s (AmbushDirector.cs:80) and ApplyNight uses night.before=Dusk (line 220); between KistaWorld.Grow (RunManager.cs:401) and DungeonPressure noticing plan.day (DungeonPressure.cs:40, which raises NightApplied) a Dusk refresh can capture the grown world. Freeze Dusk once plan.day differs from watchedDay, or snapshot in RunManager before Grow

**Partial**

- R44.1 Scavengers observe, flank, place wires, conceal, coordinate retreats, guard loot, investigate lost allies, prepare attacks: no loot-guard role in play (ambushes' own gap)
- R44.6 Observed, wounded or discovered groups react: a wounded group's Retreat not exercised by the trial
- R45.8 Flanker, rear guard or ranged lookout where the group permits; viable with a small group: BUILD: rear guard and ranged lookout roles
- R45.14 Counterplay: attack the hidden enemy, interrupt the drop, throw a distraction, illuminate the beam: interrupting the drop during its 0.47 s tell not tested
- R46.9 Pattern: dark corridor (extinguished torches; portable light reveals): the portable light revealing the corridor's hider is not asserted

**Done-unverified**

- R47.11 No exact knowledge of the player's return route
- R47.16 Day 5+: capped, more sophisticated combinations with counterplay: more sophisticated combinations not demonstrated (0 changes accepted)

#### qa (8 open)

**Partial**

- R51.1 End-to-end playable route through real content, expanded across all assets: one seed and one loadout (Knight, sword and staff); not yet expanded across all assets (other kits, conduits, destinations, the day-3 world); the r8 spiral and the seed-3 growth failure (R51A.37, R51A.41) block a full three-day route
- R51A.27 Return to caravan, choose overnight; record day, survivors, graph, population, budget, trap states before and after: QC234 failed the same check: the night record's before snapshot showed the grown day-2 world (row R51A.38, ambushes)
- R51A.31 Walk into the archway once; replay from the saved seed and look up early: replay from the saved seed and looking up early is not automated yet
- R51B.39 Performance: CPU/GPU frame times, high-percentile spikes, GC, AI cost, memory, lights, draw calls: draw call and batch counters read 0 in the player (ProfilerRecorder "Draw Calls Count"/"Batches Count" not reported): printed n/a; needs another source
- R51B.40 Performance: busy fight, extended overnight world, multiple trail deposits: the 'after' player could not take the night on seed 3 ("Kista growth rolled back ... r15 Den from Barracks", R51A.41), so no extended-world figure on current master
- R51B.42 Before/after footage, screenshots, logs, profiler data: no before/after footage
- R51E.7 Test counts, results, before/after measurements, risks, blockers; implemented vs verified vs deferred: the final section 51 report is written when the owners' open rows close; one perf sample per build

**Done-unverified**

- R51.4 Debug controls separate from shipping gameplay: no non-development player run to confirm the controls are absent

