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
Done-verified or Deviation-accepted.

## Status meanings (strict)

| Status | Meaning |
|---|---|
| Done-verified | On master, and a trial result line (or a committed capture/measurement) shows the behaviour. |
| Done-unverified | On master by code or audit text, but no trial, capture or measurement shows it. |
| Partial | Some of the row is on master; the gap column says what is missing. |
| Not started | Nothing on master for this row. Sections whose worker is still running (19-23, 24-25, 26-32, 38-43) are "Not started" until merged; the branch name is given. |
| Deviation-accepted | Differs from the spec text, but the spec itself allows it (named rule quoted) and the difference is documented. |
| Deviation-needs-decision | Differs from the spec and the spec does not clearly allow it: the lead or the person must decide. |
| Out of scope | Section 51D optional backlog (Decision rule 4). Not counted. |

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
| R0.1 | Light fades gradually on the way into Kista | lighting | Not started | QB22: one-frame step at 149.5 m (outer to crimson), seed 11 | lighting branch sp/lighting not merged; SuperCheck.Dark must pass |
| R0.2 | A monster's windup is readable | executions | Done-unverified | EX37 crimson glow from the true unblockable definition (0.28/0.59/1.00), blockable swipe never glows; GuardWarning carries no words | never looked at in dungeon light (capture on monitor 2 or a build sheet) |
| R0.3 | Player can switch grip | equipment | Done-verified | LEAD23 grip sequence lines | visual blend unverified (R8.14) |
| R0.4 | Cast fires on the first valid input | casting | Done-verified | CS38 100/100 at 30/60/120/240 fps; LEAD20 7/0 | key read itself not injectable in batch (QA note) |
| R0.5 | Break posture and recognize an execution opening without reading a sentence | executions | Done-unverified | EX40 break state; EX37 skull at the chest, no combat text; skull_sizes.png looked at | no in-game capture of a break with its skull |
| R0.6 | Teammate's whole-body spell visible while own view stays under control | rig | Partial | RG06 cast gather/drive, camera 0.0000 deg | school/channel/toggle gestures (R6.9-R6.22); network play unverified |
| R0.7 | Limping under a heavy load on the way out | injury | Partial | IJ33 2.890 m/s at 82 % load and 19 % health; near death under 96 % load still walks out | limp is a torso roll only (R27.11, R27.13); leg gait with rig2 |
| R0.8 | Hear own heartbeat | injury | Done-unverified | IJ33 BPM brackets, pause, death; synthesized takes (R28.1) | nobody has heard it (muted trials); MOSS or a CC0 recording not used (R28.1, R28.5) |
| R0.9 | Hear something behind me (creature audio readable over heartbeat) | injury | Done-unverified | no ducking or muffling in the injury code (R29.9) | never heard |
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
| RW.8 | Baseline with repeatable inputs, representative saves, seeds and performance captures | qa | Partial | QB01-QB17, seeds 1-10, 11, 300-seed plans | no performance capture; no representative save data baseline |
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
| RT.7 | Invoke registered type without overriding the model | lead | Deviation-accepted | batch 1 ran as general-purpose with model pinned on the call; spec "Create, check and launch" step 5 allows proceeding when delegation is unavailable; limitation recorded in progress lines 9-12 | |
| RT.8 | Batches of up to four workers | lead | Done-verified | batch 1 = qa, rig, equipment, casting | |
| RT.9 | Begin with read-only discovery and a QA baseline | qa | Done-verified | QB01-QB17 on 8d8e0ff before feature merges | |
| RT.10 | Checklist records agent, requested and observed model, sections, owned files, dependencies, status, evidence, next | lead | Partial | progress table | no owned-files or dependency columns; observed model blank for several rows |
| RT.11 | One writer per file including .meta | lead | Done-verified | Dungeon-claims.md | |
| RT.12 | Handoff: equipment publishes hand occupancy and cast context | equipment | Done-verified | CastingContext.cs:41 HandsOf, :52 mainEmpty/offEmpty; LEAD23 | |
| RT.13 | Handoff: casting and executions publish commitment and release events to animation | casting | Partial | CastStage enum CastRules.cs:7; RG06 cast drive | executions events not on master; no event list documented for animation |
| RT.14 | Handoff: injury publishes scent and damage attribution to ecology | injury | Partial | IJ33 scent records with owner/tile/time/intensity/expiry; "ScentLedger.Next follows the trail"; status attribution `StatusEffects.Cause`/`Source` | ecology has not consumed them yet; damage attribution for kills is section 37 (ecology) |
| RT.15 | Handoff: traps publish anchors and state to ambushes | traps | Not started | | |
| RT.16 | Handoff: ecology and ambushes agree on surviving actors and once-per-night update | ecology | Not started | | |
| RT.17 | Handoff: lighting consumes stable tile depth | lighting | Not started | | |
| RT.18 | Integrate in small batches, compile and run focused tests after each | lead | Done-verified | merge log + LEAD20-23 | RigCheck/CastCheck not re-run on master after later merges |
| RT.19 | QA returns reproducible failures to owners; combined project re-tested | qa | Partial | QA section 2 owners named | combined re-test after batch 2 pending |
| RT.20 | Ten-role status table attached to the final section 51 report | qa | Not started | | |
| RT.21 | Missing model access recorded with substitution disclosed | lead | Done-verified | progress table "fable (pinned on call)" | observed runtime model not recorded for casting |

## RD. Decision rules

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| RD.1 | Sections 1-51 required behaviour is the scope; preserve control, anatomy, input reliability, expedition loop | lead | Partial | this ledger | |
| RD.2 | Starting values are Inspector tuning proposals | lead | Partial | GripProfile authored data editable (ItemDefinitionEditor.cs) | many values are code constants: CastRules.cs:33 Buffer const, Grips table GripProfile.cs:121-140, lean targets; expose or document |
| RD.3 | Cover every applicable existing item, spell, enemy, tile; no invented content for named examples | lead | Partial | 37 hand items (LEAD23), 50 abilities (CS39) | enemies and tiles not yet |
| RD.4 | Tripwires, concealed spike floors, archway ambush built into normal generation | traps | Done-verified | QC160 SuperCheck.Traps 2/0: 30 tripwires, 20 pits over seeds 1-10 (day 1); QC158 AmbushCheck.Seeds 1/0 (Golden Bait archway through ordinary generation) |  |
| RD.5 | Timed reinforcements switchable, off by default until approved | ecology | Not started | no replenishment code | |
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
| R1.17 | Keep per-weapon exceptions and progression data; no silent rebalance | lead | Deviation-needs-decision | EA: held conduits lost their flat +20% arcane/divine (section 13 asks for it) | item descriptions still promise "a fifth stronger" (EA gap list); person to accept the rebalance and text fix |
| R1.18 | Preserve omnidirectional movement, sprint, crouch, slide, jump | lead | Done-unverified | RG06 lean cases move the real body | ThirdPersonLocomotionCheck after merges |
| R1.19 | Preserve unarmed combos | lead | Done-verified | LEAD22 CombatLab 149/0 | |
| R1.20 | Preserve timed guard and parry | lead | Done-verified | LEAD22 | |
| R1.21 | Preserve dodges and perfect dodges | lead | Done-unverified | QB02 Evasion 50/0 baseline | re-run Evasion on master |
| R1.22 | Preserve attack clashes, charged attacks, attack morphing | lead | Done-verified | LEAD22 | |
| R1.23 | Preserve localized hit-stop (no global Time.timeScale) | lead | Done-unverified | shared rule | ImpactCheck after merges |
| R1.24 | Preserve enemy hyperarmor, weak points, both posture systems, boss phases | lead | Done-unverified | QB01 Posture 10/0 baseline | executions changes posture: re-run after merge |
| R1.25 | Preserve equipment customization | lead | Done-unverified | | ArmoryCheck/EquipmentSetCheck after merges |
| R1.26 | Check low targets such as the Hollow Hound | qa | Partial | CS37 "a low target (the Hound, centre 0.54 m) ... is hit" | melee and executions on low targets not yet |

## R2. Protect the skeleton and joint limits (rig)

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R2.1 | Inspect bone axes, bind pose, hierarchy, import settings, clips, procedural adjustments, IK in first person and external | rig | Done-verified | RA "The rig", "Who writes which bone"; RG06 "valid Humanoid avatar" | |
| R2.2 | Capture neutral and grip poses before editing | rig | Partial | RG02/RG03 numbers; Art/Super/Rig/Compare_Sword_View_thumb.png | RA cites Art/Super/Rig/before but that folder is not on master; commit the before captures |
| R2.3 | Preserve proportions, bone lengths, joint positions | rig | Done-verified | RG06 "largest length change 0.0000 mm" in every case | |
| R2.4 | Preserve rigid palms, finger thickness, hand orientation | rig | Done-verified | RG11 HandWall 41714/0; RA "0 walls on both hands" | |
| R2.5 | No bone scaling or limb stretching | rig | Done-verified | RG06 "scale change 0.000000" | |
| R2.6 | No detached shoulders, wrist inversion, collapsed palms | rig | Done-unverified | RG11 covers hands only | no shoulder/wrist check |
| R2.7 | No hyperextended elbows or knees, implausible spine/neck rotation | rig | Done-unverified | RG06 elbow 156 deg open (free arm) | Avatar muscle limits are all default (RA); no joint-range trial over attacks |
| R2.8 | Use actual local axes and rig-specific ranges; mirrored hands not assumed identical | rig | Done-verified | RA line 9 (left/right hinge axes measured separately) | |
| R2.9 | Inspect Avatar muscle limits / HumanPoseHandler where useful | rig | Done-verified | RA line 8 | |
| R2.10 | Document which system writes each bone and when | rig | Done-verified | RA writer table | |
| R2.11 | Avoid competing LateUpdate, Animator and rig writes | rig | Done-unverified | RA order table; LimitTips once at end (LiveCharacterAnimation.cs:320) | no trial asserts single writer per bone |
| R2.12 | Unreachable grip: move weapon/stance/target, reduce IK, never stretch | rig | Done-unverified | | no case of unreachable grip tested |
| R2.13 | Keep original bind pose and hierarchy | rig | Done-verified | RG06 length/scale checks; RA DungeonHands diff "only thumbs changed" | |

## R3. Fix the empty off-hand and thumb (rig)

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R3.1 | Reproduce the invisible left-hand grip with affected one-handed items | rig | Done-verified | RA "Off hand ... what was wrong" (RG03); QB27 | |
| R3.2 | Trace stale IK, cached equip state, blend weights, hand poses, layer masks | rig | Done-verified | RA causes 1-3, case SwordAfterGreatsword | |
| R3.3 | Derive hand occupancy from active item, grip and action | rig | Partial | RG06 "contract reports the off hand free"; CastingContext.cs:41 | lead's offEmpty/mainEmpty (7253191) not yet consumed by rig (progress "corrective: use offEmpty") |
| R3.4 | Free hand relaxed, slightly curled | rig | Done-verified | RG06 "fingers 72 closed" | |
| R3.5 | Free hand swings naturally | rig | Done-verified | RG06 "swings with the run (0.364 m)" | |
| R3.6 | Free hand balances attacks | rig | Done-unverified | | no check |
| R3.7 | Free hand reacts to landing | rig | Not started | not in RA | add landing reaction and a check |
| R3.8 | Free hand assists casting only when available | rig | Done-verified | RG06 "casting with the free hand (CastHandReady)", "with a shield the cast leaves the shield hand alone" | |
| R3.9 | Shields, torches, conduits, secondary weapons, two-handed grips take priority | rig | Partial | RG06 shield 163, torch 163, two-handed haft 163; RG15 9/0 | conduit carried in the off hand only (free main hand) uses old pose (RA line 91) |
| R3.10 | A free main hand beside an occupied off hand is posed free | rig | Not started | RA line 91 | |
| R3.11 | Both empty hands move between relaxed traversal and unarmed stance | rig | Done-verified | RG06 "relaxed (50/50) to fists (166/166) and back" | |
| R3.12 | Crouch and slide with a free off hand | rig | Partial | RA line 92: follows armed low clips | |
| R3.13 | First-person view shows no empty fist held up | rig | Done-verified | RG06 "no empty fist held up"; Hands_Sword_View.png | |
| R3.14 | Preserve the thumb base | rig | Deviation-needs-decision | RA line 67: fist base moved 7 deg, middle 15 deg (other shapes unchanged) | person to accept the fist change |
| R3.15 | Isolate the distal upward bend and correct its source | rig | Partial | RA "Thumb tip" (source hand_wall.py/fist_pose.py fixed); RG06 tips 0 off hinge | QA metric still fails: RG14 "right thumb tip ... curl -0.18, IP 62.4 deg" in Wayfarer/Staff/Dagger grips; RA says QA reads muscle space. Resolve the metric with a joint capture both agree on |
| R3.16 | Tip continues the curve, opposes fingers, wraps handle without folding back or clipping | rig | Done-unverified | RG06 hinge numbers | no handle-clip check; QB27 pictures inconclusive |
| R3.17 | Weapon-grip thumb middle joint | rig | Deviation-needs-decision | RA line 93: 42-45 deg off its hinge, left to keep the base | decide whether it is part of the reported bend |
| R3.18 | Check each hand open | rig | Done-verified | RG06 Hand_OpenX 2/0 | |
| R3.19 | Check each hand clenched | rig | Done-verified | RG06 Hand_Fist 19/0 | |
| R3.20 | Check each hand gripping a thin wand | rig | Deviation-accepted | no wand item exists; Decision rule 2 (named example does not require new items) | |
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
| R4.7 | Hands stay aligned | rig | Done-unverified | | no hand-to-weapon alignment check during lean |
| R4.8 | Respect slopes and landing | rig | Done-unverified | | no slope/landing case |
| R4.9 | Respect injury | rig | Not started | injury not merged | lean under limp (R27) |
| R4.10 | Respect attacks, blocking, casting | rig | Partial | RG06 cast drive | attack/block lean interplay not checked |
| R4.11 | Respect sprinting | rig | Done-verified | RG06 sprint cases | |
| R4.12 | Respect crouching, sliding, airborne transitions | rig | Done-unverified | | no case |
| R4.13 | Idle: neutral with natural breathing | rig | Done-verified | RG06 "idle is neutral and still breathes (0.75)" | |
| R4.14 | Walk forward 3-6 deg | rig | Done-verified | RG06 4.6 bare, 4.0 sword | |
| R4.15 | Run 7-12 deg | rig | Done-verified | RG06 9.1 / 9.9 | |
| R4.16 | Sprint 15-22 deg | rig | Done-verified | RG06 18.2 / 18.9 | |
| R4.17 | Backpedal 3-7 deg back | rig | Done-verified | RG06 -4.3 / -4.8 | |
| R4.18 | Strafe 5-10 deg lateral | rig | Done-verified | RG06 7.1-7.3 both sides | |
| R4.19 | Sprint turn 8-15 deg lateral within combined limit | rig | Done-verified | RG06 10.8-11.0 | |
| R4.20 | Never apply the whole amount to several joints | rig | Done-verified | RA line 83 | |
| R4.21 | Blend Trees / additive / AnimationCurves / adjustable weights | rig | Done-unverified | DungeonGait.cs:311-333 procedural | show the tuning fields (Inspector location) |
| R4.22 | Reversal and stopping show momentum and recovery, no snapping or drift | rig | Done-verified | RG06 "never snaps (122 deg/s, limit 160)" | |

## R5. Camera independence (rig)

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R5.1 | Look input owns camera and aim | rig | Done-verified | RG06 sprint turn "yaw follows the look input alone" | |
| R5.2 | View pivot decoupled from head, neck, spine, lean, root motion, recoil | rig | Done-verified | RG06 "camera and its pivot are not parented to any animated bone" | |
| R5.3 | No shake, forced look-at, roll, bob, cuts, animation-driven aim during attacks/casts/executions/movement | rig | Done-verified | RG06 turn-away cast, sprint turn, heavy impact, execution: 0.0000 deg | |
| R5.4 | Same during injury and staggers | rig | Partial | RG06 heavy impact | injury reactions not merged; re-check after R26 |
| R5.5 | Physical knockback moves the player while keeping look control | rig | Done-verified | RG06 "throws the body (3.45 m) ... view not turned" | |
| R5.6 | Local arms show force without hiding the target | rig | Done-unverified | Hands_Sword_Run_View.png | no target-visibility measure |
| R5.7 | Separate presentation layers only where justified | rig | Done-verified | RA: FirstPersonViewModel proxy arms (order 11000) | |
| R5.8 | External observers see complete body movement | rig | Done-verified | Energy_Cast_*_Front/Left.png, Lean_* captures | network observer unverified |
| R5.9 | Both views share timing, occupancy, release, damage, recovery | rig | Done-unverified | | no trial compares first-person and body timing |
| R5.10 | Do not counter-rotate the visible neck to stabilise the view | rig | Done-unverified | | |
| R5.11 | Check: record pitch/yaw/roll/reticle through turn-away cast, sprint turn, heavy impact, execution | rig | Done-verified | RA "Camera"; View_*.csv in the rig copy | CSVs not committed |
| R5.12 | Capture the same actions from side and front | rig | Partial | cast gather front/left; lean front/left | no side/front captures of heavy impact or execution |

## R6. Full-body combat energy (rig)

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R6.1 | Anticipation, foot placement, centre of gravity, hip drive, delayed shoulder, follow-through, recovery | rig | Partial | RA line 94: attack clips measured, not changed | |
| R6.2 | Weight and timing distinguish dagger from hammer | rig | Done-verified | RG06 "sinks 9.1 against 11.6 cm; lasts 0.33 against 1.03 s" | |
| R6.3 | Light attacks: short preparation, sharp rotation, fast recovery | rig | Done-verified | RG06 "winds up 0.38 against 0.20 s" | |
| R6.4 | Heavy attacks plant feet and load hips | rig | Done-verified | RG06 "sinks 16.1 against 9.6 cm" | |
| R6.5 | Charged attacks build tension over the charge | rig | Not started | not in RA | |
| R6.6 | Parries redirect force with arm and torso | rig | Not started | progress "parry not done" | |
| R6.7 | Executions use the strongest readable poses | executions | Done-unverified | EX37 "15 distinct finishing poses ... every finishing pose is in the baked strike library" | no capture review of the poses |
| R6.8 | Powerful cast: lower stance, hips away, retract shoulder, gather, drive back, recoil, recovery | rig | Done-verified | RG06 "lowers 4.8 cm, hips 9.8 deg away, shoulder 18.5 ... drives back 13.9 ... 0.0 left over" | |
| R6.9 | Free arm balances a cast only if available | rig | Done-unverified | | |
| R6.10 | Never turn the camera away during a cast | rig | Done-verified | RG06 turn-away cast 0.0000 | |
| R6.11 | Compress anticipation for instant spells | rig | Done-verified | RG06 "instant cast sinks 1.8 cm; held 4.5 or more" | |
| R6.12 | Long windups only for charged or ritual actions | rig | Done-unverified | CA matrix wind-ups 0.05-2.5 s | no body check for ritual length |
| R6.13 | Channels sustain effort | rig | Not started | progress "channels not done" | |
| R6.14 | Toggles use a brief activation gesture | rig | Not started | | |
| R6.15 | A teammate distinguishes press/channel/toggle/charge without VFX | rig | Not started | | side-by-side external captures |
| R6.16 | Fire: sweeping releases | rig | Not started | RA "one profile for all" | |
| R6.17 | Lightning (Storm Magic): sharp snap | rig | Not started | | |
| R6.18 | Ice (Cryomancy): controlled extension | rig | Not started | | |
| R6.19 | Arcane: rotational gestures | rig | Not started | | |
| R6.20 | Divine: open postures | rig | Not started | | |
| R6.21 | Healing: gathering motions | rig | Not started | | |
| R6.22 | Dark (Necromancy, Shadow Arts): restrained tension | rig | Not started | | |
| R6.23 | Earth: grounded push | rig | Deviation-needs-decision | no Earth school in the catalogue (CA matrix); Gravity Magic is the nearest | map to Gravity or mark N/A |
| R6.24 | Wind: circular follow-through | rig | Deviation-needs-decision | no Wind school in the catalogue | map or N/A |
| R6.25 | Summoning: deliberate placement | rig | Not started | Summon Wraith exists | |
| R6.26 | Defence: braced guard | rig | Not started | barriers exist (Divine Barrier, Frozen Barrier, Bone Armor) | |
| R6.27 | Localized animation hit-stop only; never freeze camera, other actors, input or world | rig | Done-unverified | shared rule | ImpactCheck after merges |

## R7. Hand requirements per item (equipment)

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R7.1 | Every handheld item has an explicit grip requirement | equipment | Partial | ItemDefinition.handRule, GripProfile.cs:12; LEAD23 "37 hand items", "validator over all 214 item assets: 0 errors" | items are still `Auto` (derived at runtime, GripProfile.cs:88); migration that writes the rule into each asset not run (progress "migration not run") |
| R7.2 | Based on actual model, handle length, attachment points, function | equipment | Done-unverified | Grips.Derived: rapier and picks one-handed by id | rule keys on id/class, not measured handles |
| R7.3 | Items in one family may differ | equipment | Done-verified | LEAD23 "two swords of the same family have their own two-handed profiles (katana and longsword)" | |
| R7.4 | One-handed only: small wands | equipment | Deviation-accepted | no wand item; Decision rule 2 | |
| R7.5 | One-handed only: daggers | equipment | Deviation-needs-decision | EA line 102: paired daggers are one item taking both hands | decide whether a single dagger must exist or pairs count |
| R7.6 | One-handed only: rapiers | equipment | Done-verified | LEAD23 "rapier and torch one hand" | |
| R7.7 | One-handed only: claws, fist weapons, Runic Gauntlets, chimes | equipment | Deviation-accepted | none in the catalogue (EA line 96); Decision rule 2 | |
| R7.8 | One-handed only: Sacred Seals | equipment | Done-verified | LEAD23 "the seal cannot go beside" greatsword; Symbol is OneHanded | |
| R7.9 | One-handed only: bucklers | equipment | Done-verified | LEAD23 "Ward is held in one hand" | |
| R7.10 | One-handed only: torches, lanterns | equipment | Done-verified | LEAD23 "torch one hand" | |
| R7.11 | One-handed only: small throwables | equipment | Done-unverified | | throwables not classified in EA |
| R7.12 | Versatile: short, arming, broad, long, bastard, curved swords, katanas | equipment | Done-verified | LEAD23 "13/13 versatile items" | |
| R7.13 | Versatile: axes | equipment | Deviation-needs-decision | battleaxes authored two-handed only (EA line 100) | known deviation; one-handed moveset would be needed |
| R7.14 | Versatile: maces | equipment | Done-verified | LEAD23 mace + staff case | |
| R7.15 | Versatile: warhammers | equipment | Deviation-needs-decision | two-handed only (EA line 100) | known deviation |
| R7.16 | Versatile: spears | equipment | Deviation-needs-decision | two-handed only (EA line 100) | known deviation; conflicts with R10.5 "guarded thrusts beside a shield" |
| R7.17 | Versatile: quarterstaffs, staffs | equipment | Done-verified | LEAD23 "staff either" | |
| R7.18 | Versatile: grimoires, crystal orbs | equipment | Deviation-accepted | none exist; Decision rule 2 | |
| R7.19 | Versatile: medium shields and some tower shields | equipment | Deviation-needs-decision | EA line 101: shields stay one-handed (no braced moveset) | also R10.8 |
| R7.20 | Two-handed only: greatswords | equipment | Done-verified | LEAD23 "greatsword always takes both hands" | |
| R7.21 | Two-handed only: colossal swords, zweihanders | equipment | Deviation-accepted | none exist; Decision rule 2 | |
| R7.22 | Two-handed only: greataxes, great hammers | equipment | Done-verified | LEAD23 "15/15 two-handed-only items" | |
| R7.23 | Two-handed only: pikes, glaives, halberds | equipment | Done-verified | EA line 10 (glaive, halberd twoHanded) ; LEAD23 15/15 | |
| R7.24 | Two-handed only: greatstaffs, massive greatshields, heavy crossbows | equipment | Deviation-accepted | none exist; Decision rule 2 | |
| R7.25 | Two-handed only: bows | equipment | Done-verified | LEAD23 "bow two" | |
| R7.26 | Two-handed only: cumbersome tools or treasure | equipment | Not started | | carried treasure not classified |
| R7.27 | A small handle never forces overlapping hands | equipment | Done-verified | LEAD23 rapier one hand | |
| R7.28 | Support per-item overrides | equipment | Done-verified | handRule field; validator "impossible grips" check in LEAD23 | |
| R7.29 | Classify carrying separately from operating where mechanics require | equipment | Not started | | |

## R8. Grip switching in either hand (equipment)

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R8.1 | Two-hand the main-hand or off-hand item and return to the prior pair without inventory | equipment | Done-verified | LEAD23 sequence lines | |
| R8.2 | Suggested keys G / Shift+G | equipment | Deviation-accepted | C / Shift+C (HandGrip.cs:157); G already drops (EA line 39); spec says "if available" | |
| R8.3 | Controls rebindable | equipment | Done-unverified | GripBindings HandGrip.cs:154-183 (PlayerPrefs, refuses keys in use) | no trial rebinds the grip key |
| R8.4 | Prevent a chord firing both actions | equipment | Done-unverified | HandGrip.cs:40 shift check | no chord trial |
| R8.5 | Use the current input system (GameKeys) | equipment | Done-verified | HandGrip.cs:40 GameKeys.Held | |
| R8.6 | Respect controller bindings | equipment | Not started | no gamepad path in HandGrip.cs | |
| R8.7 | Test: sword + staff, 2H sword, pair, 2H staff, 2H sword, pair | equipment | Done-verified | LEAD23 exact sequence | |
| R8.8 | Mandatory two-handed item reserves both hands | equipment | Done-verified | LEAD23 greatsword lines | |
| R8.9 | Reject invalid grip without losing equipment | equipment | Done-verified | LEAD23 "grip refused (Ashen Greatsword always takes both hands)" | |
| R8.10 | On item removal restore only items still owned and available | equipment | Done-verified | LEAD23 "unequipping the stowed shield leaves the sword in one hand" | |
| R8.11 | Stow unused gear on its appropriate sheath, back, belt or attachment | equipment | Partial | EA: all stowed gear hangs at the left hip (MeleeContact.Stow) | per-item attachment points |
| R8.12 | Stowed gear still weighs | equipment | Done-verified | LEAD23 "6 stacks, 22.5 lb" across five switches | |
| R8.13 | Stowed gear cannot block, cast, attack or give grip bonuses | equipment | Done-verified | LEAD23 "stowed staff casts nothing", "stowed shield grants nothing: guard 12 % -> 0 %" | |
| R8.14 | Clear hand targets on release; blend visually between grips | equipment | Partial | EA: 0.31 s Switching phase | visual blend not captured; two-handed staff not visible in a capture (progress) |
| R8.15 | Swap gameplay state once at a defined point | equipment | Done-verified | LEAD23 "CastingContext.Changed raised on every switch (5)" | |
| R8.16 | A blend never grants both profiles together | equipment | Done-unverified | EA one swap point | no mid-blend stat probe |
| R8.17 | Allow compatible traversal transitions | equipment | Done-unverified | | no switch-while-moving trial (51A step 3) |
| R8.18 | Buffer briefly or reject during committed attacks | equipment | Done-verified | LEAD23 "during a strike the grip is buffered ... taken or dropped, never both" | |
| R8.19 | Buffer or reject during executions, significant stagger, incompatible casts | equipment | Done-unverified | EA: accepted only from a free body, no cast pending | no trial |
| R8.20 | Switching never cancels recovery | equipment | Done-verified | LEAD23 "strike runs to its end in the old grip (no recovery cancel)" | |
| R8.21 | Switching never resets cooldowns, regenerates stamina, grants invulnerability | equipment | Done-unverified | EA "never touched" | no trial |
| R8.22 | Switching never duplicates items | equipment | Done-verified | LEAD23 "no item gained, lost or duplicated" | |

## R9. Independent grip profiles (equipment)

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R9.1 | Equipment definition with one-handed and two-handed GripProfiles | equipment | Done-verified | GripProfile.cs:34; LEAD23 | |
| R9.2 | Base data immutable at runtime; runtime state on actor/instance | equipment | Done-unverified | EA (LootItemData.offHand/twoHands/sheathed) | no trial asserts the asset is untouched after play |
| R9.3 | No global two-hand modifier | equipment | Done-verified | EA line 19; LEAD23 per-item profiles | |
| R9.4 | Two-handed-only item gets its base performance once | equipment | Done-verified | LEAD23 "15/15" | |
| R9.5 | Fields: physical damage | equipment | Done-verified | LEAD23 damage x1.10 | |
| R9.6 | Fields: STR and DEX coefficients | equipment | Done-unverified | GripProfile grade override | no trial of a grip-specific grade |
| R9.7 | Fields: attack speed, stamina cost, posture damage, guard stability | equipment | Done-verified | LEAD23 Iron Sword two-handed line | |
| R9.8 | Fields: knockback, recovery, parry characteristics | equipment | Done-unverified | EA: CombatController reads Held for these | no trial |
| R9.9 | Fields: critical and execution coefficients, charge behaviour, hyperarmor | equipment | Partial | critical and execution read by CombatExecution.cs:197; hyperarmor read by HitReaction.cs:98 (inspection) | charge behaviour still data only |
| R9.10 | Fields: effective reach validated against actual weapon sweeps | equipment | Partial | reach field exists | no sweep validation |
| R9.11 | Fields: movement penalties | equipment | Done-unverified | field exists | not read by movement (verify with R30) |
| R9.12 | Fields: combo set and animation profile | equipment | Done-verified | LEAD23 "moves MovesGreatsword", hold path | |
| R9.13 | Power, scaling and final damage in one inspectable calculation | equipment | Done-verified | LEAD23 "one damage line: 22.0 = 22 base x1.00 grip + STR ..." | |
| R9.14 | Short sword +5/+5/+10/-5/+10 | equipment | Done-verified | GripProfile.cs Row (shortsword) | value read from code; LEAD23 asserts the arming row only |
| R9.15 | Arming sword +10/0/+15/0/+15 | equipment | Done-verified | LEAD23 "damage x1.10 ... guard x1.15" | |
| R9.16 | Broadsword +18/-5/+25/+10/+20 | equipment | Done-verified | GripProfile.cs Row (broadsword) | code inspection |
| R9.17 | Longsword +15/+5/+20/+5/+20 | equipment | Done-verified | GripProfile.cs Row (longsword) | code inspection |
| R9.18 | Bastard sword +25/0/+30/+10/+25 | equipment | Done-unverified | GripProfile.cs Row (bastard) | no bastard sword item in the catalogue |
| R9.19 | Katana +12/+8/+18/-5/+15 | equipment | Done-verified | GripProfile.cs Row (katana); LEAD23 katana profile | |
| R9.20 | Scimitar +8/+10/+10/-5/+5 | equipment | Done-verified | GripProfile.cs Row (scimitar, sabre) | |
| R9.21 | Battle axe +20/-5/+30/+15/+15 | equipment | Deviation-needs-decision | row in code, but battleaxes are two-handed only so it never applies | |
| R9.22 | Mace +15/0/+35/+10/+20 | equipment | Done-verified | GripProfile.cs Row (mace) | |
| R9.23 | Warhammer +25/-10/+40/+20/+25 | equipment | Deviation-needs-decision | two-handed only; row never applies | |
| R9.24 | Spear +12/+5/+20/-5/+15 | equipment | Deviation-needs-decision | two-handed only; row never applies | |
| R9.25 | Quarterstaff +15/+15/+25/-10/+30 | equipment | Done-verified | GripProfile.cs Row (staff) | |
| R9.26 | Benefits cannot compound accidentally | equipment | Done-verified | LEAD23 "13/13 versatile items: combo set ... folded back" | |

## R10. Grip-specific movesets (equipment)

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R10.1 | Each grip changes actual moves and hit timing | equipment | Partial | LEAD23 two-handed grips select another combo set | no new clips (known deviation R10.13) |
| R10.2 | Cover idle, traversal, light chain, heavy, charged, sprint and dodge attacks, guard, parry, clash, execution, casting, recovery | equipment | Partial | EA line 93: idle/traversal/dodge/execution/casting are the moveset's own | per-grip coverage table missing |
| R10.3 | Longsword one hand: horizontal cut, reverse cut, thrust, precise parry; two hands: descending diagonal, rising cut, overhead finish, reinforced deflection | equipment | Deviation-needs-decision | two hands reuse MovesGreatsword | |
| R10.4 | Katana: quick draw and precise cuts / flowing cuts with posture pressure | equipment | Deviation-needs-decision | reuses MovesGreatsword in two hands | |
| R10.5 | Spear: guarded thrusts beside a shield / extended lunges, sweeps, shaft strikes | equipment | Deviation-needs-decision | spears two-handed only | |
| R10.6 | Axe or mace: compact strikes / planted rotational cleaves or crushing blows | equipment | Partial | maces two-handed use MovesWarhammer | axes two-handed only |
| R10.7 | Staff: mobile casting and short strikes / braced casting and quarterstaff combinations | equipment | Partial | LEAD23 "braced staff: Fireball at 100 % as a bigger blast"; two hands use MovesSpear | two-handed staff not visible in a capture |
| R10.8 | Enchanted sword: quick magical melee / committed elemental cleaves | equipment | Deviation-accepted | no enchanted sword; blessed Mace mapped (EA line 99); Decision rule 2 | |
| R10.9 | Suitable shield: block and bash / braced defence and shield charge | equipment | Deviation-needs-decision | shields one-handed only (EA line 101) | |
| R10.10 | Use existing attack definitions, override controllers, clips, rig weights, procedural adjustments | equipment | Done-verified | EA "Grip movesets" | |
| R10.11 | Validate sword edge alignment through the moves | equipment | Done-unverified | WeaponHold authored paths | no trial |
| R10.12 | Validate hand contact throughout | equipment | Done-unverified | RG06 "off hand grips a two-handed haft" | not frame by frame |
| R10.13 | Author grip-specific content rather than reuse | equipment | Deviation-needs-decision | known: no new clips authored | person to accept reuse or order new clips |

## R11. Magic Conduit term (equipment)

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R11.1 | "Magic Conduit" used consistently in code, data, spellbook, inventory, tooltips, notes | equipment | Partial | ConduitKind, Inspector label, refusal reasons "Needs a Magic Conduit in hand" (LEAD23) | inventory tooltips and item descriptions not updated ("a fifth stronger" text, EA line 104) |
| R11.2 | Magic Knowledge comes from unlocking; equipping never grants spells | equipment | Done-verified | CS46 Rules 67/0; LEAD23 "empty hands: Arcane Bolt casts unaided, Fireball ... do not" | |
| R11.3 | Magic Conductivity from active item and grip | equipment | Done-verified | LEAD23 "Off 85 % Projectile", braced 100 % | |
| R11.4 | Spell Manifestation from item and grip | equipment | Done-verified | LEAD23 manifestation lines | |
| R11.5 | Dedicated conduits: staffs | equipment | Done-verified | LEAD23 "both apprentice staffs 85/100%" | |
| R11.6 | Dedicated conduits: wands, grimoires, orbs | equipment | Deviation-accepted | none exist; data supports them (ConduitKind GripProfile.cs:15); Decision rule 2 | |
| R11.7 | Hybrid conduits: enchanted blades | equipment | Done-verified | LEAD23 "blessed mace ... fiery arc at 60 %" | |
| R11.8 | Hybrid conduits: spears, Runic Gauntlets | equipment | Deviation-accepted | none exist; Decision rule 2 | |
| R11.9 | Specialized conduits: seals | equipment | Done-verified | LEAD23 "seal 100%" | |
| R11.10 | Specialized conduits: chimes, talismans, relics | equipment | Deviation-accepted | none exist; Decision rule 2 | |
| R11.11 | Explicit item data grants the capability | equipment | Partial | ItemDefinition.conduit | derived from the catalogue for unmigrated items (EA line 76); run migration |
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
| R12.7 | No spells locked to class presets | equipment | Done-unverified | | no trial casts a spell from another preset's conduit |
| R12.8 | Validate learned spell, requirements, resources, cooldown, state, target, hand, grip, item | casting | Done-verified | CS37 boundary lines | |
| R12.9 | Inventory or stowed items cannot qualify | equipment | Done-verified | LEAD23 stowed staff; CS37 "with the staff in the pack Fireball is refused" | |
| R12.10 | Explicit casting hand first, then a predictable compatible hand | equipment | Partial | EA: best conduit in hand, equal footing -> off hand | no explicit casting-hand input exists |
| R12.11 | Never stack conductivity from both hands | equipment | Done-verified | LEAD23 "mace + staff: Fireball takes the staff's 85%, not the mace's added on" | |
| R12.12 | Revalidate at commitment | casting | Done-verified | CS37 "the conduit leaves the hand during the wind-up: at commitment the cast is cancelled" | |
| R12.13 | Switching equipment ends an incompatible channel | casting | Done-verified | CS37 "conduit leaves the hand during a channel: the channel ends on the next frame" | |
| R12.14 | Switching invalidates stale requests | casting | Done-verified | CS37 wind-up cancel line | |
| R12.15 | Respect each toggle's declared persistence rule | casting | Done-unverified | CA section 5 ("non-persistent toggle") | no trial with a persistent toggle |
| R12.16 | Already launched projectiles remain valid | casting | Done-verified | CS37 "changed to 0.25 after the bolt left the hand -> still 28" | |

## R13. Magic scaling by item and grip (equipment)

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R13.1 | Absolute values replace older flat family multipliers | equipment | Done-verified | LEAD23 "the staff's old flat +20% gone" | see R1.17 (rebalance decision) |
| R13.2 | Apprentice staff 85% / 100% | equipment | Done-verified | LEAD23 "both apprentice staffs 85/100%" | |
| R13.3 | Standard staff 100% / 120% | equipment | Deviation-accepted | no item (EA line 96); Decision rule 2 | |
| R13.4 | Archmage staff 115% / 140% | equipment | Deviation-accepted | no item | |
| R13.5 | Greatstaff - / 145% | equipment | Deviation-accepted | no item | |
| R13.6 | Wand 100% / - | equipment | Deviation-accepted | no item | |
| R13.7 | Grimoire 100% / 115% | equipment | Deviation-accepted | no item | |
| R13.8 | Crystal orb 95% / 115% | equipment | Deviation-accepted | no item | |
| R13.9 | Sacred seal 100% / - | equipment | Done-verified | LEAD23 "seal 100%" | |
| R13.10 | Enchanted sword 75% / 85% | equipment | Done-verified | blessed Mace mapped (EA line 99); LEAD23 60 % = 75 % x 0.8 off-affinity | |
| R13.11 | Enchanted spear 80% / 90% | equipment | Deviation-accepted | no item | |
| R13.12 | Runic Gauntlet 85% / - | equipment | Deviation-accepted | no item | |
| R13.13 | Pilgrim Scepter (no table row) given 90% / 100% | equipment | Deviation-needs-decision | EA line 98 | confirm values |
| R13.14 | Tune affinity, power, mana cost, cast/recovery speed, projectile speed/range, area, channel efficiency, charge, healing, duration, magical posture, delivery independently; a few advantages per item | equipment | Partial | conductivity + delivery scales (radius, speed, range, linger) | no per-conduit mana cost, cast speed, channel efficiency, healing or duration fields |
| R13.15 | Formula base + attribute x conductivity; base 60 + 40 gives 108 (120%) and 90 (75%) | equipment | Done-verified | LEAD23 "base 60 + 40 x 120% = 108, x 75% = 90"; EquipmentStats.cs:101 | |
| R13.16 | Apply conductivity once; effective values inspectable | equipment | Done-verified | LEAD23 "conductivity once"; CS37 "only what Intelligence adds is doubled" | |
| R13.17 | Do not stack old flat and new grip multipliers | equipment | Done-verified | LEAD23 x1.34 line | |
| R13.18 | Physical and magical components roll through their own scaling and defences | equipment | Done-unverified | | no trial for a hybrid blow |
| R13.19 | No unpriced full melee hit plus full spell hit from one input | casting | Done-unverified | | add a trial on Fire Infusion / melee manifestation |

## R14. Manifestations and authoring tools (equipment)

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R14.1 | Delivery type projectile | equipment | Done-verified | CS37 one-handed staff "Projectile ... it flies" | |
| R14.2 | Delivery type beam | casting | Done-verified | CS37 "delivered as a beam ... no missile and one bill" | stand-in beam (CA section 8) |
| R14.3 | Delivery type area | equipment | Done-verified | CS37 braced staff "Area ... set down at once" | |
| R14.4 | Delivery type self | equipment | Done-unverified | Manifestation.Self (CastingContext.cs:7) | no self-manifestation trial |
| R14.5 | Delivery type melee | equipment | Done-verified | LEAD23 blessed mace "fiery arc" (resolver) | runtime cast not exercised (CA section 8) |
| R14.6 | Delivery type sustained | equipment | Done-unverified | Manifestation.Sustained; linger patch (CA section 5) | no trial |
| R14.7 | Default per spell with item or grip overrides | equipment | Done-verified | ManifestationOverride GripProfile.cs:22; LEAD23 | |
| R14.8 | Fireball: staff larger blast | equipment | Done-verified | LEAD23 "Area r x1.5" | |
| R14.9 | Fireball: wand fast projectile | equipment | Deviation-accepted | no wand; seal gives a quick spark (LEAD23); Decision rule 2 | |
| R14.10 | Fireball: grimoire lingering patch | equipment | Deviation-accepted | no grimoire; Scepter gives a 3 s linger (EA line 89) | |
| R14.11 | Fireball: orb limited steering | equipment | Deviation-accepted | no orb | |
| R14.12 | Fireball: gauntlet short explosive punch | equipment | Deviation-accepted | no gauntlet | |
| R14.13 | Fireball: sword fiery arc | equipment | Done-verified | LEAD23 blessed mace line | |
| R14.14 | Materially different manifestations demonstrated on existing gear | equipment | Partial | resolver output for staff, seal, mace, scepter (LEAD23); runtime only staff (CS37) | CA section 8: other manifestations not cast in play |
| R14.15 | Unlocks, activation type, accepted cast identity consistent; no duplicate learned spells | equipment | Done-verified | one Fireball entry across manifestations (LEAD23, CS37) | |
| R14.16 | Book: one hand holds, other turns pages | equipment | Deviation-accepted | no grimoire | |
| R14.17 | Both hands can frame an orb | equipment | Deviation-accepted | no orb | |
| R14.18 | Staff has usable grip anchors | equipment | Partial | validator checks anchors | two-handed staff not visible in a capture |
| R14.19 | Primary/secondary grips, 1H/2H poses, stow points, cast origins, weapon tips | equipment | Partial | validator "missing anchors" | stow point is one left-hip point for all |
| R14.20 | Side-by-side CustomEditor with serialized properties | equipment | Done-unverified | ItemDefinitionEditor.cs:10, PropertyField lines 35-86 | no Inspector screenshot |
| R14.21 | Undo and prefab override support | equipment | Done-unverified | Undo.RecordObject ItemDefinitionEditor.cs:51 | prefab override not checked |
| R14.22 | Show grip stats, derived values, movesets, animation refs, hand targets, conductivity, manifestation overrides | equipment | Done-unverified | ItemDefinitionEditor.cs:35-86 | no capture |
| R14.23 | Validation: impossible grips, missing clips, invalid modifiers, incompatible spells, missing anchors, duplicate IDs, references | equipment | Done-verified | LEAD23 "validator reports impossible grips, duplicate ids, invalid modifiers, unknown spells, stray conductivity and missing references: 10" | |
| R14.24 | Shared ScriptableObjects free of runtime actor data | equipment | Done-unverified | EA runtime on LootItemData | |
| R14.25 | Safe migration for serialized items and spells | equipment | Partial | derived profiles (LEAD23 "migration: 22/22 ... keep their base numbers") | migration that writes the assets not run |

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
| R16.8 | Use explicit Input Action transitions where available | casting | Deviation-accepted | project reads keys through GameKeys (shared rule; "where available") | |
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
| R17.13 | Scene change releases everything | casting | Done-unverified | Cleanup on disable (CA) | no scene-change trial |
| R17.14 | Snapshot spell, grip, origin, scaling at commitment | casting | Done-verified | CS37 conductivity change after release | |
| R17.15 | Reticle and trajectory aligned; check camera-to-origin path; exclude caster | casting | Done-verified | CS37 wall 0.10 m case | |
| R17.16 | Close walls and low targets | casting | Done-verified | CS37 wall and Hound lines | |
| R17.17 | Corners, moving enemies, muzzle obstruction | casting | Done-unverified | | no trial |
| R17.18 | Single input buffer 120-200 ms (150 ms used) | casting | Done-verified | CastRules.cs:33 Buffer=.15f; CS37 "last 120 ms ... kept", "83 ms before it ends ... kept" | value is a const, not Inspector-tunable (RD.2) |
| R17.19 | Queue only through brief recovery/cooldown; revalidate at dispatch; expire stale input | casting | Done-verified | CS37 "dropped after 150 ms and costs nothing" | |
| R17.20 | Clear the buffer on incompatible changes | casting | Done-unverified | | no trial |
| R17.21 | Never start a released channel | casting | Done-verified | CS37 "key let go while its press waited in the buffer never starts the channel" | |
| R17.22 | No repeated fire from a single press | casting | Done-verified | CS38 held key casts once | |

## R18. Interruption and feedback (casting)

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R18.1 | Walking, strafing, backpedalling allow most instant spells | casting | Done-unverified | | no cast-while-moving trial |
| R18.2 | Minor hits allow most instant spells | casting | Done-verified | CS37 "a light blow during a short wind-up ... is ridden out" | |
| R18.3 | Transition out of sprint smoothly when required | casting | Done-unverified | | |
| R18.4 | Define jump, crouch, slide, dodge, guard, melee, swap, silence, stun, hyperarmor, damage policies per action | casting | Partial | CA matrix "Broken by"; silence and stagger in CS37 | jump/crouch/slide/dodge/guard/melee/hyperarmor policies not listed |
| R18.5 | A legitimate stumble interrupts a vulnerable windup | casting | Done-verified | CS37 "the same blow breaks a long wind-up (Fireball, 0.55 s)" | |
| R18.6 | An already committed projectile continues | casting | Done-verified | CS37 conductivity line | |
| R18.7 | Toggle compatibility explicit | casting | Done-unverified | | not listed in the matrix |
| R18.8 | Distinguish spell interruption from actor animation blending | casting | Done-verified | CA section 2 cause 1 and fix; CS40 | |
| R18.9 | Spellbook and binding text show Press/Hold/Toggle/Charge and the actual bound control | casting | Done-unverified | CA section 4 | no capture of the spellbook |
| R18.10 | Slot glyphs, charge arcs, active indicators, cooldown fills, mana feedback, unavailable states | casting | Done-unverified | CA section 4 | CA section 8: no visual run |
| R18.11 | Appropriate hand gestures | rig | Partial | RG06 cast drive (one profile) | R6.16-R6.26 |
| R18.12 | Localized light and concise sound in combat | casting | Done-unverified | | audio disabled in trials |
| R18.13 | Missing conduit or invalid target recognisable | casting | Done-unverified | red pulse and reason mark (CA section 4) | no capture |
| R18.14 | Detailed reasons in equipment/spell menus and dev diagnostics | casting | Done-verified | CS37 reasons; CastTrace | |
| R18.15 | Remove floating combat instructions and repeated error text | casting | Partial | floating notice removed, refusal sound rate-limited (CA section 4); GuardWarning words removed (EX42); `combat.Announce` now shows only in DebugView (CombatController.cs:652) | "Press K to choose a starting kit" label left (AbilityCaster.cs:584) |
| R18.16 | Gameplay legible with sound muted | casting | Done-unverified | | no muted visual review |

## R19. Actionable posture breaks (executions; merged 1a84847)

Evidence on master code: IJ36 `EXEC results 45 checks, 0 failures` ran on sp/injury2 fa91aba, whose code is identical to master 9ca073d (the merge only changed .claude/dungeon-progress.md); EX37 is the same 45/0 on sp/executions 1a84847. EX38-EX40 are PhaseIIITest finisher/posture trials on 1a84847.

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R19.1 | Integrate with existing enemy posture | executions | Done-verified | EX40 Posture 10/0 "the break opened a finishing opening at that health that closed with the break" | |
| R19.2 | At break threshold enter a distinct vulnerable state: loss of balance | executions | Done-verified | EX40 "helpless for 2.5 s (Stagger)"; "Scavenger, Hound and Brute each have their own Parried, Stunned and Recover motions" | |
| R19.3 | Break has a sound | executions | Done-unverified | EnemyPosture.cs:47 plays "Fracture" (inspection) | trials are muted; no audio check |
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
| R20.4 | Grounded positioning, IK, root motion where supported, collision checks, short alignment blends | executions | Partial | grounded CharacterController step with a capsule-cast clearance (CombatExecution.cs:131-160); EX38 "starts from where the player stands" | no IK, no root motion |
| R20.5 | Consider Animator.MatchTarget on compatible rigs | executions | Deviation-accepted | spec says "Consider"; EX43 avatar "root motion off", alignment is through the CharacterController, so MatchTarget has nothing to match | not documented by executions in code or audit; recorded here by QA |
| R20.6 | No teleporting, wall clipping, forced camera, excessive reach | executions | Done-verified | EX43 RigCheck.View execution "no forced look, cut, roll or shake (pitch moved 0.0000 ...)"; EX38 "the creature is never pulled in"; EX31 Bounds "not through the wall"; EX27/EX28 Reach "0.12 m beyond reach plus approach the strike is not offered" | |
| R20.7 | Valid close-range variant when space is tight | executions | Done-unverified | CombatExecution.cs:100-106: without room only a strike already in reach is allowed (no lunge) | no trial line for a tight space |
| R20.8 | Release the reservation if alignment fails | executions | Done-verified | EX37 "exit Misaligned: ... reservation and immunity released (True)" | |
| R20.9 | Scoped invincibility from commitment through the sequence | executions | Done-verified | EX37 "immunity lasted 0.93s from commitment to completion" | |
| R20.10 | Prevent incoming damage, stagger, knockback, ordinary interruption in that window | executions | Done-verified | EX37 "no hit reaction or stagger inside the protected frames"; EX38 "a hit during the finishing strike is refused: no damage, no flinch, the strike carries on" | |
| R20.11 | Use the existing damage resolver | executions | Done-verified | EX37 "hits land before (True), are refused during (True) and land again after (True)"; Health.ReceiveHit (CombatExecution.cs:204) | |
| R20.12 | Do not clear unrelated status effects or other invulnerability | executions | Done-verified | EX37 "a status tick during the strike still counts ... (other effects untouched)" | |
| R20.13 | Critical damage applied once at impact | executions | Done-verified | EX37 "87 critical damage, once, at impact"; EX38 "deals its damage once (18 against 18)" | |
| R20.14 | Synchronised attacker/target reactions and local hit-stop | executions | Done-unverified | CombatExecution.cs:212-215 Stop(hold) on the player and Stun(hold) on the creature (local, no timeScale) | no trial line for execution hit-stop |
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
| R21.4 | Adaptations for low targets | executions | Done-unverified | ExecutionShape.Low path (ExecutionVariants.cs:62, 88) | no low (non-quadruped, under 1.05 m) creature in the trial |
| R21.5 | Adaptations for large targets | executions | Done-verified | EX37 "Brute (height 3.07 m, Large): ... pose FinishRise" | |
| R21.6 | Adaptations for quadruped targets | executions | Done-verified | EX37 "Hound (height 1.08 m, Quadruped): ... pose FinishPlunge" | |
| R21.7 | Adaptations for nonhumanoid targets | executions | Partial | ExecutionShape has Humanoid, Low, Quadruped, Large only | no nonhumanoid build shape (Crystalback, Burrower, Deepcrawler, Mimic fall into the height bins) |
| R21.8 | Arming sword, rapier: displacement into a precision thrust | executions | Done-verified | EX37 Blade=FinishThrust "Displacing thrust" | no rapier item (Decision rule 2) |
| R21.9 | Broadsword, longsword, greatsword: rotational or planted overhead finish | executions | Done-verified | EX37 Longblade=FinishOverhead, Greatblade=FinishRotation | |
| R21.10 | Katana, curved sword: quick draw or fluid rotational cut | executions | Partial | katana exists as an item (LEAD23 "katana and longsword") but has no WeaponClass of its own, so it gets the Sword family (thrust/overhead) | needs a katana family or a unique item override in ExecutionRules |
| R21.11 | Dagger, dual daggers: close precision sequence or crossing finish | executions | Done-verified | EX37 Dagger=FinishStab, Paired=FinishCross | |
| R21.12 | Spear, glaive, polearm: step-in extension or shaft rotation into a sweep | executions | Done-verified | EX37 Spear=FinishExtend, Polearm=FinishShaft | |
| R21.13 | Axe, greataxe: compact cleave or weighted rotational arc | executions | Done-verified | EX37 Axe=FinishCleave, Greataxe=FinishArc | |
| R21.14 | Mace, warhammer: planted crushing strike with distinct recovery | executions | Done-verified | EX37 15-pose line (Mace FinishCrush, Hammer FinishHammer); Hammer recovery 1.3 (ExecutionVariants.cs:49) | |
| R21.15 | Staff, wand, tome: discharge, focused burst or magical construct | executions | Deviation-accepted | Focus=FinishDischarge (EX37 15-pose line); wand and tome do not exist: Decision rule 2 "A named example alone does not require inventing a new weapon" | lead listed this row as open ("staff/focus only") |
| R21.16 | Unarmed, shield, gauntlet: guard displacement, combination or shield follow-up | executions | Done-verified | EX37 Unarmed=FinishCombination, Shield=FinishShield | no gauntlet item (Decision rule 2) |

## R22. Visual telegraphs instead of text (executions)

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R22.1 | Remove BLOCKABLE / UNBLOCKABLE text | executions | Done-verified | EX37 "the guard warning carries no words"; EX42 GuardWarning 11/0 | |
| R22.2 | Remove HEAVY ATTACK, PARRY, DODGE text | executions | Done-verified | EX37 "no combat instruction text in the HUD and in-world labels" | |
| R22.3 | Remove EXECUTE, CRITICAL OPPORTUNITY or equivalent | executions | Done-verified | EX37 same line; combat Signal text shows only in DebugView (CombatController.cs:652) | |
| R22.4 | Preserve normal non-combat UI, inventory and settings | executions | Done-unverified | IJ11 Profession 43/0, IJ35 Save 22/0 run after the merge | no trial of the non-combat HUD; IJ19 SettingsCheck 26/1 is the pre-existing muted-audio failure |
| R22.5 | No execution text, keycap prompt or broken heart over the enemy | executions | Done-verified | EX37 text line; ExecutionMark draws the emblem only | |
| R22.6 | Crimson body glow driven by the true unblockable attack definition | executions | Done-verified | EX37 "the Hound's lunge is unblockable by definition, its swipe is not"; glow from MonsterStrike.blockable | |
| R22.7 | Glow begins in anticipation, builds, pulses before release | executions | Done-verified | EX37 "glows crimson from the wind-up (0.28), builds (0.59), pulses before release and peaks (1.00)" | |
| R22.8 | Accent the attacking limb or weapon; dissipate after danger | executions | Done-unverified | dissipation verified (EX37 "after the danger the glow dissipates"); limb accent UnblockableGlow.cs:121 (inspection) | limb accent not in a result line |
| R22.9 | Cancel the glow if the attack cancels | executions | Done-verified | EX37 "a lunge cut short ... takes its glow with it" | |
| R22.10 | Heavy but blockable swings show no warning | executions | Done-verified | EX37 "the blockable swipe never glows"; EX42 "its swipe can be guarded either way: no warning" | |
| R22.11 | Preserve dodge, parry and hit rules | executions | Done-verified | EX42 GUARD 11/0; EX30 Evasion 50/0; EX41 CombatLab 149/0 | |
| R22.12 | Secondary cues: silhouette, pulse pattern, audio | executions | Done-unverified | pulse verified (EX37); silhouette brightening and alarm voice by inspection (UnblockableGlow.cs:9) | no muted visual review |
| R22.13 | Tell distinct from torchlight, injury vignette and execution mark | executions | Done-unverified | inspection only | no capture in dungeon light |
| R22.14 | Shader Graph / emission / Fresnel rim / material overrides / particles / curves | executions | Done-verified | EX37 "one shared glow material for the whole run (1); intensity by property block" (Resources/Shaders/DangerRim.shader, hand-written rim) | |
| R22.15 | No per-frame material instantiation | executions | Done-verified | EX37 same line | |
| R22.16 | Verify batching and real pipeline cost | executions | Partial | shared material plus property blocks (design for batching) | pipeline cost not measured (needs a build capture) |

## R23. Skull asset and UI (executions)

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R23.1 | Make multiple original skull variations with image generation | executions | Deviation-accepted | image generation unavailable; spec allows "author an original scalable skull if possible and flag the missing generation step"; three procedural variations (EX36 SKULL 2/0) | generation step flagged |
| R23.2 | Select the strongest at small sizes | executions | Done-verified | EX36 "the strongest at small sizes is A angular, broken circle (score 0.712)" | |
| R23.3 | Original emblem per the art brief (angular sockets, bone-white planes, crimson brush accents, broken circle, no lettering) | executions | Done-verified | capture looked at by QA: Art/Super/Executions/skull_sizes.png (angular sockets, bone-white, crimson broken ring and slash, no lettering) | |
| R23.4 | Transparent 1024 x 1024 master PNG | executions | Done-verified | EX06 "master imported as a 1024 x 1024 Sprite", "corners transparent, centre opaque" | |
| R23.5 | Imported as a Unity Sprite | executions | Done-verified | EX06 same | |
| R23.6 | Alpha edge and compression checked on dark and bright at 32 px | executions | Done-verified | EX06 "review sheet written (32/48/64/96 px on dark, bright and torchlit grounds)"; QA looked at skull_sizes.png: reads at 32 px on all three grounds | |
| R23.7 | Same at 48 px | executions | Done-verified | same | |
| R23.8 | Same at 64 px | executions | Done-verified | same | |
| R23.9 | Same at 96 px | executions | Done-verified | same | |
| R23.10 | Glow or decorative layers separable | executions | Done-verified | EX06 "bone and crimson ink layers imported separately" | |
| R23.11 | No emoji or placeholder as final art; flag missing generation | executions | Deviation-accepted | procedural original art, missing generation flagged (commit 1a84847, progress line 132) | |
| R23.12 | Anchored to chest or core | executions | Done-verified | EX37 "skull at ... (chest)" | |
| R23.13 | Pooled world-space canvas, billboard or projected marker | executions | Done-verified | EX37 "returns to its pool (4 pooled)" | |
| R23.14 | Visibility, distance, occlusion, near-plane and overlap checks | executions | Done-verified | EX37 "behind a wall the skull is cleared", smaller out of reach; near-plane ExecutionMark.cs:151-158 (inspection) | near-plane and overlap not in a result line |
| R23.15 | Scale overshoot and ink accents on appearance | executions | Done-unverified | ExecutionMark.cs:128-141 (inspection) | no result line |
| R23.16 | Subtle pulse while valid; stronger emphasis in range | executions | Done-verified | EX37 "0.93 vs 1.16 in reach"; pulse ExecutionMark.cs:131 | |
| R23.17 | Dissolve on use | executions | Done-verified | EX37 "the skull dissolves on use" | |
| R23.18 | Clear on timeout, invalidation, death or visibility loss | executions | Done-verified | EX37 timeout 1.8 s, behind a wall; EX38 "nothing is left to finish" | |
| R23.19 | Out of the way of the attack silhouette | executions | Done-unverified | fades up close (ExecutionMark.cs:151-158, inspection) | no capture |

## R24. Gradual darkness in Kista (lighting; branch sp/lighting running, not merged)

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R24.1 | Reproduce the sudden darkness at a slow walk | qa | Done-verified | QB22 walk 1.6 m/s: 149.5 m outer to crimson, ambient 0.2843 to 0.0682 in one frame | |
| R24.2 | Reproduce it at a sprint | qa | Done-verified | QB22 sprint back 6 m/s: 0.0353 to 0.1475 in one frame | |
| R24.3 | Record positions; inspect Volumes, blend weights, exposure, ambient, fog, culling, streaming, triggers | lighting | Partial | QA section (d) inspection: WorldMood.Apply switches `outside` at once (WorldMood.cs:184-187, 218-235) | lighting's own trace not on master |
| R24.4 | Resolve the actual discontinuity | lighting | Not started | SuperCheck.Dark 4 failures (QB22) on master | must pass SuperCheck.Dark seed 11 and more seeds |
| R24.5 | No dark screen overlay as a substitute | lighting | Not started | | |
| R24.6 | Stable depth from the entrance using connection graph, travel distance, stairs, deeper layers | lighting | Not started | | |
| R24.7 | Blend between adjacent spaces and across doorways | lighting | Not started | | |
| R24.8 | Handle branching, reconnecting paths, loops, elevation, fast backtracking | lighting | Not started | | |
| R24.9 | Handle overnight extensions and optional bosses | lighting | Not started | | |
| R24.10 | A deep room directly below the entrance stays deep | lighting | Not started | | |
| R24.11 | Appending tiles never relights visited rooms | lighting | Not started | | |
| R24.12 | Spatial lighting local for players in different rooms | lighting | Not started | | network unverified |
| R24.13 | Zone: reclaimed ruins (daylight, moss, readable stone, warm torches) | lighting | Not started | MoodCheck QB09 16/0 baseline | |
| R24.14 | Zone: intermediate halls (less daylight, deeper shadow, lamps and fire) | lighting | Not started | | QB22: route skips band 2 (`buried`) |
| R24.15 | Zone: deep chambers (isolated pools, dark recesses, carried light matters) | lighting | Not started | | |
| R24.16 | Zone: boss approach (warm to colder blue, silhouettes, atmosphere) | lighting | Not started | | |
| R24.17 | Keep room diversity and local contrast | lighting | Not started | | |
| R24.18 | Nearby targets, loot and trap clues readable | lighting | Not started | | |
| R24.19 | No exposure pumping or sudden reversals | lighting | Not started | | |
| R24.20 | Pre-existing failure PhaseIIITest.Dark brazier "looked at and E held, the hand kindles it" | lighting | Not started | QB16, QB20, CS51 `III results 11 checks, 1 failures` | assigned to lighting (progress "Known test conflicts") |

## R25. Volumetric lighting (lighting)

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R25.1 | Inspect pipeline capabilities; prefer native volumetrics | lighting | Not started | | |
| R25.2 | URP: renderer feature/pass with reduced-resolution depth-aware scattering, shafts and fog volumes | lighting | Not started | no volumetric code on master | |
| R25.3 | Fallbacks on lower quality tiers | lighting | Not started | | |
| R25.4 | Occlusion through solid walls preserved | lighting | Not started | | |
| R25.5 | No pipeline migration | lighting | Not started | | |
| R25.6 | Light shafts through windows and damaged ceilings | lighting | Not started | | |
| R25.7 | Restrained illuminated dust | lighting | Not started | | |
| R25.8 | Localized fire and magic scattering | lighting | Not started | | |
| R25.9 | Cast shadows where affordable | lighting | Not started | | |
| R25.10 | Enclosed corridors clearer than shafts; no uniform dense fog | lighting | Not started | | |
| R25.11 | Expose resolution, samples, scattering, view distance, local density, participating lights, shadow quality, particle density | lighting | Not started | | |
| R25.12 | Profile full scenes and spell lights: GPU cost, flicker, overdraw, ghosting, leakage | lighting | Not started | | needs a build capture (BuildPerf) |
| R25.13 | Compare frame cost and visibility on a repeatable route | lighting | Not started | | |

## R26. Hit reactions (injury; merged da7f9b8, corrective 9ca073d)

Evidence on master code: IJ33 `INJURY results 74 checks, 0 failures` on sp/injury2 fa91aba (code identical to master 9ca073d); IJ34 CombatLab 149/0, IJ35 SaveCheck 22/0, IJ36 ExecutionCheck 45/0 on the same code. Captures looked at by QA: Dungeon-logs/injury/vignette_neardeath.png.

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R26.1 | Reactions use resolved damage, force, direction, type, armour, guard, health, posture, hyperarmor | injury | Done-verified | IJ33 outcomes, directions, "at 20% health the same 0.8 blow staggers"; HitReaction.Judge reads taken/max/stagger/guard/hyperarmor (HitReaction.cs:93-108) | damage type and armour by inspection only |
| R26.2 | Distinguish blocked, parried, absorbed, glancing, moderate, heavy, devastating, fatal | injury | Done-verified | IJ33 "outcomes: glancing, moderate, heavy, devastating, blocked, absorbed, fatal" | Parried exists (HitReaction.cs:118) but is not in the result line |
| R26.3 | Minor hits: immediate impact sound and restrained directional feedback | injury | Done-unverified | HitReaction adds a Thud only for heavy/devastating (HitReaction.cs:135); minor hits rely on the existing hurt cue | trials are muted |
| R26.4 | Heavy hits: torso compression, weapon displacement, recovery step, stagger or knockback | injury | Partial | IJ33 "Devastating from the Rear, phase Stagger", "the body folds forward ... (torso pitch 1.7 deg)"; EX43 "the heavy blow lands and throws the body (3.45 m)" | no weapon displacement or recovery step found in HitReaction/InjuryPosture |
| R26.5 | Front, rear and lateral reactions differ | injury | Done-verified | IJ33 "front, rear, left and right variants by the blow's direction" | |
| R26.6 | Low health increases stagger susceptibility | injury | Done-verified | IJ33 "at 20% health the same 0.8 blow staggers" | |
| R26.7 | Chained stagger limited (recovery protection or diminishing reactions) | injury | Done-verified | IJ33 "inside the recovery guard does not stagger again", "a chained blow needs more (threshold 1.60)" | |
| R26.8 | No stun loops; chip damage does not interrupt constantly | injury | Done-verified | IJ33 "(no stun loop)", "chip damage flinches once per gap" | |
| R26.9 | No reactions during protected execution frames | injury | Done-verified | IJ33 "inside protected execution frames nothing staggers, flinches or shows"; EX37 HitReaction.Protected | |
| R26.10 | Blood/status ticks distinct from physical blows | injury | Done-verified | IJ33 "bleeding ticks hurt without flinching (2 ticks suppressed, 0 flinches)" | |
| R26.11 | No forced camera motion | injury | Done-verified | IJ33 "the camera does not move with the hit (0.000 deg)"; EX43 RigCheck.View (injury code present) "heavy impact: ... pitch moved 0.0000, yaw 0.0000, roll 0.0000" | lead listed as open: QA closes it on these two lines |
| R26.12 | Visible reactions for observers and readable local indicators | injury | Partial | IJ33 torso fold "for observers"; "a landed blow adds a brief accent even at 80 % health" | no directional local indicator |

## R27. Progressive injury (injury)

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R27.1 | Normalized health with tunable curves | injury | Done-verified | IJ33 "InjuryTuning.asset ... is what gameplay reads", "the optional health curve gives 0.795 at 22%" | |
| R27.2 | Threshold hysteresis; healing reverses without flicker | injury | Done-verified | IJ33 "twenty heal/damage swings across 30% (29<->32) cause no flicker (0 crossings)" | |
| R27.3 | Protect death and respawn logic | injury | Done-verified | IJ33 "death leaves no dressing in progress, no bleeding and no injury factor", "revived at 20%"; IJ35 Save 22/0 | |
| R27.4 | Above 70%: Healthy, movement factor 1.00 | injury | Done-verified | IJ33 band edges and "movement factors 1.00 1.00 0.95 0.85 0.75" | |
| R27.5 | Healthy presentation neutral | injury | Done-verified | IJ33 "vignette strength by band: healthy 0.00"; InjuryState targets 0 (InjuryState.cs:55) | |
| R27.6 | Over 50% to 70%: Wounded, factor 1.00 | injury | Done-verified | IJ33 band edges, factors | |
| R27.7 | Wounded: heavier breathing and shoulder tension | injury | Done-unverified | InjuryPosture.cs:54-56 breathing on the chest, guard 0.15 at Wounded (inspection) | no result line or capture |
| R27.8 | Over 30% to 50%: Injured, factor 0.95 | injury | Done-verified | IJ33 | |
| R27.9 | Injured: shorter steps, guarded torso, mild peripheral red | injury | Partial | mild red verified (IJ33 "injured 0.25"); guarded torso by inspection (InjuryPosture.cs:53) | no shorter steps: the gait is not changed (rig2 pass) |
| R27.10 | Over 15% to 30%: Critical, factor 0.85 | injury | Done-verified | IJ33 "19% health is Critical with movement factor 0.85" | |
| R27.11 | Critical: noticeable limp, laboured breathing, strong heartbeat | injury | Partial | heartbeat verified (IJ33 95/115 BPM brackets); limp is a torso roll timed to the gait (InjuryPosture.cs:57-64, inspection) | no leg-level limp; no result line for limp or breathing |
| R27.12 | Above 0 to 15%: Near death, factor 0.75 | injury | Done-verified | IJ33 | |
| R27.13 | Near death: pronounced playable limp, strained recovery, dark red edges | injury | Partial | dark red verified (IJ33 "near death uses the darkest, widest ring"; QA looked at vignette_neardeath.png); playable verified ("still walks out ... 2.25 m/s") | limp torso-only; strained recovery not found |
| R27.14 | Lower-body locomotion blended independently of active attacks | injury | Partial | InjuryPosture touches spine and chest only, legs keep the gait (InjuryPosture.cs:3-5) | no lower-body injury gait; rig2 owns DungeonGait |
| R27.15 | Gait speed and footfalls match actual velocity | injury | Not started | | rig2 pass |
| R27.16 | A free hand may protect the torso | injury | Not started | | rig2 pass |
| R27.17 | Dagger stays close | injury | Not started | | |
| R27.18 | Sword lowers during traversal | injury | Not started | | |
| R27.19 | Greatsword or hammer takes visible effort | injury | Partial | two-handed carry adds effort to the hunch (InjuryPosture.cs:10, 53) | no capture; arms unchanged |
| R27.20 | Shields droop during rest | injury | Not started | | |
| R27.21 | Grimoire comes closer to the chest | injury | Deviation-accepted | no grimoire; Decision rule 2 | |
| R27.22 | A compatible staff can briefly support a step | injury | Not started | | |
| R27.23 | Keep grip contact, aim, active guard, valid casting and control | injury | Partial | arms ride the chest rigidly (InjuryPosture.cs:5); IJ16 Grips 27/0 and IJ15 Casting 24/0 ran with the injury code | no grip-contact measurement while hurt |
| R27.24 | No random involuntary actions | injury | Done-unverified | InjuryPosture.cs:8-9 "standing still shows no limp, and nothing ever plays by itself" (inspection) | no result line |

## R28. Heartbeat (injury)

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R28.1 | Prefer a clean human heartbeat recording from a free repository | injury | Deviation-needs-decision | synthesized by HeartbeatForge (IJ01); Art/Sound/LICENSES.md:95-102: a download needs the person's go-ahead | person to approve a CC0 download, or accept the synthesized take |
| R28.2 | Verify commercial use, modification, distribution, attribution on the asset page | injury | Not started | | conditional on R28.1 |
| R28.3 | Prefer CC0 | injury | Not started | | conditional on R28.1 |
| R28.4 | Record creator, URL, licence, credit text | injury | Done-unverified | LICENSES.md:95-106 records the generated provenance | no third-party asset yet |
| R28.5 | Fallback: local MOSS-SoundEffect (locate install and working launch) | injury | Not started | LICENSES.md:100 says "MOSS-SoundEffect is not installed on this machine" | WRONG: QA found C:\Users\Titan\MOSS-DUNGEON-Test (app, venv, "Open MOSS SoundEffect.cmd" launch, outputs\DUNGEON-Stone-Door.wav). Injury must use it |
| R28.6 | MOSS: 50 inference steps | injury | Not started | | conditional on R28.5 |
| R28.7 | MOSS: 30 s internal generation | injury | Not started | | conditional |
| R28.8 | MOSS: requested length at least 3 s, several cycles | injury | Not started | | conditional |
| R28.9 | MOSS: CFG 4.0 | injury | Not started | | conditional |
| R28.10 | MOSS: sigma shift 5.0 | injury | Not started | | conditional |
| R28.11 | MOSS prompt as given | injury | Not started | | conditional |
| R28.12 | Audition; reject harsh electronic artefacts | injury | Not started | IJ33 "peaks at -1 dBFS ... starts and ends silent (no clicks)" (data only) | nobody has listened (muted trials) |
| R28.13 | Clean double-pulse samples or loops with AudioSource, AudioMixer, DSP scheduling or crossfades | injury | Done-verified | IJ33 "3 takes of 0.440 s ... two alternating voices, no loop" | |
| R28.14 | A double pulse counts as one beat | injury | Done-verified | IJ33 same (one take is one lub-dub) | |
| R28.15 | 80 BPM faint at 31-40% health | injury | Done-verified | IJ33 "35%:80bpm(measured 80)" | |
| R28.16 | 95 BPM at 21-30% | injury | Done-verified | IJ33 "25%:95bpm(measured 100)" | measured over a 3 s window: 20 BPM resolution |
| R28.17 | 115 BPM at 11-20% | injury | Done-verified | IJ33 "15%:115bpm(measured 100)" | set rate exact; the measured rate is 13 % low because of the 3 s window (20 % tolerance). Ask injury for a 6 s window or an inter-beat interval check |
| R28.18 | 130 BPM at 1-10% | injury | Done-verified | IJ33 "5%:130bpm(measured 120)" | same |
| R28.19 | Fade out above 40% | injury | Done-verified | IJ33 "above 40% health: Silent" | |
| R28.20 | Local to the injured player | injury | Done-verified | IJ33 "a change of watched body (scene load) silences it at once" | network unverified |
| R28.21 | Stop on death; recover smoothly | injury | Done-verified | IJ33 "death stops it at once", "revived at 20%: beating again" | |
| R28.22 | Handle pause; no overlapping loops | injury | Done-verified | IJ33 "paused game: Paused, no beats scheduled (0)", "no two beats overlapped (0)" | |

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
| R29.9 | Footsteps, windups, trap sounds and speech audible; no global muffling | injury | Done-unverified | no ducking, snapshot or low-pass in the injury code (Heartbeat.cs:11, inspection) | muted trials; nobody has listened |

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
| R30.15 | Inventory shows weight and movement changes | injury | Done-unverified | WeightUI.cs / InventoryPanel.cs changes in 5fdb3c3 (inspection) | no capture |
| R30.16 | Drops land on reachable ground, never through floors | injury | Done-verified | IJ33 "lies on the floor near the dropper's feet (y 0.09 vs feet 0.09)", "a drop aimed into a wall lands on open floor" | |
| R30.17 | Dropped loot persists per expedition rules | injury | Partial | IJ33 "the saved pack holds the 25 kept" | the dropped pile itself is not shown to persist (injury pass 3) |
| R30.18 | An eligible teammate can pick it up | injury | Not started | | network unverified (on hold) |
| R30.19 | Dropping an equipped item recomputes grip, conduit, status, speed | injury | Done-unverified | IJ33 "the hand is empty afterwards (held True, dropped True)" | conduit, status and speed recompute not in the line |

## R31. Bleeding separate from low health (injury)

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R31.1 | Low health controls injury presentation; Bleeding controls blood loss and evidence | injury | Done-verified | IJ33 "critically hurt (19%) without Bleeding: ... no blood and no scent"; "at 100 % health a minor bleed leaves 3 drops" | |
| R31.2 | Critically injured without Bleeding leaves no trail | injury | Done-verified | IJ33 "(0 drops, 0 records)" | |
| R31.3 | Bleeding player leaves evidence before critical health | injury | Done-verified | IJ33 "at 100 % health a minor bleed leaves 3 drops over 12 m" | |
| R31.4 | Combined state particularly readable | injury | Partial | bleeding darkens the edge 12 % (InjuryVignette.cs:88, inspection) | no trial or capture (injury pass 3) |
| R31.5 | Explicit application from slashes, punctures, bites, claws, traps, abilities | injury | Done-unverified | creature strikes and abilities apply with attribution (StatusEffects.cs, 5fdb3c3, inspection) | no trap source seen; no result line |
| R31.6 | Respect armour or status resistance | injury | Done-unverified | worn defence shortens a wound (StatusEffects.cs, InjuryTuning.armourBleed, inspection) | no result line |
| R31.7 | Configure build-up, severity, duration or treatment, tick rate, attribution | injury | Done-unverified | InjuryTuning asset (IJ33 line 1); attribution `StatusEffects.Cause` | no result line for build-up or tick rate |
| R31.8 | Bandaging: short deliberate action, stops the wound and new deposits | injury | Done-verified | IJ33 "a bandage takes 1.6 s ... stops the wound using exactly one bandage"; "after bandaging: 10 m walked, no new drops" | |
| R31.9 | Existing marks persist until they expire | injury | Done-verified | IJ33 "the 11 older scent records remain" | |
| R31.10 | Ordinary healing restores health while an active wound still bleeds | injury | Done-verified | IJ33 "ordinary healing restores health (60) while the wound keeps bleeding" | |
| R31.11 | Explicit curatives may treat both | injury | Done-unverified | inspection | no result line |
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
| R32.8 | Stairs, slopes, moving surfaces, water, tile unloading | injury | Partial | tile unloading releases the mark, not the scent (BloodDecals.cs:6, inspection) | stairs, moving surfaces, water not handled or shown (injury pass 3) |
| R32.9 | Separate scent records: owner, position, tile, time, intensity, expiry | injury | Done-verified | IJ33 "each drop is a scent record: owner PlayerHumanoid, tile (1, 0), intensity 0.33, expires in 240 s" | |
| R32.10 | Decal culling never erases AI memory | injury | Done-verified | IJ33 "every visible mark culled (0 live) while the scent trail stays in AI memory (11 records)" | |
| R32.11 | Scent and visible freshness plausibly related | injury | Done-unverified | records decay (IJ33 "freshest strength 0.93") | the link between decal age and scent strength is not shown |

## R33. Predators follow evidence (ecology; not started)

Pre-existing on master: MonsterHound.cs crumbs (commit c8f6c90): out of sight, a Hound walks the path its quarry took 2.5 s behind for up to 12 s (PhaseIIITest.Hound QB11 1/0). That trail is the player's live path, not deposited evidence.

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R33.1 | Hollow Hound has a strong sense of smell | ecology | Partial | MonsterHound.cs:16-20 crumbs | not tied to blood evidence |
| R33.2 | Nearby Hound discovers a deposit and approaches it | ecology | Not started | | needs R32.9 records |
| R33.3 | Sniffs, finds a fresher reachable deposit, searches along the trail | ecology | Not started | | |
| R33.4 | Then tries to acquire the player by sight or hearing | ecology | Not started | | |
| R33.5 | At the last reliable evidence searches locally, loses confidence, gives up | ecology | Not started | | |
| R33.6 | Bleeding never gives a monster live player coordinates | ecology | Deviation-needs-decision | the existing crumb trail follows the live path regardless of bleeding (c8f6c90) | replace or justify the crumbs |
| R33.7 | Stale trails, interruptions, doors, multiple bleeders, alternate routes, distractions | ecology | Not started | | |
| R33.8 | Test two trails crossing; following stays coherent | ecology | Not started | | |
| R33.9 | A bandaged player who changes route can escape | ecology | Not started | | |
| R33.10 | Audible or visible sign that the Hound is tracking | ecology | Not started | | |

## R34. Species senses and memory (ecology)

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R34.1 | Shared stimulus data: blood, footsteps, combat, equipment, magic, traps, environment | ecology | Not started | | |
| R34.2 | Source identity/faction only where inferable | ecology | Not started | | |
| R34.3 | Staggered queries of nearby tiles or buckets | ecology | Not started | | |
| R34.4 | Respect distance, occlusion, doors, freshness, propagation | ecology | Not started | | |
| R34.5 | Hollow Hound: strong smell and hearing, pack search, blood tracking | ecology | Not started | | |
| R34.6 | Skeleton: basic sight and hearing, no scent tracking | ecology | Not started | | map to actual species |
| R34.7 | Scavenger: good vision, hearing, reasoning, limited direct tracking | ecology | Not started | | |
| R34.8 | Spider: strong movement/vibration response | ecology | Not started | | map (Deepcrawler/Burrower?) or N/A |
| R34.9 | Undead knight: guarded territory, predictable patrol and investigation | ecology | Not started | | map (Sentinel?) |
| R34.10 | Blind predator: strong sound and scent, no sight | ecology | Not started | | map or N/A |
| R34.11 | Data: curiosity, confidence, last known position, search time, hearing thresholds, scent preference, target switching | ecology | Not started | | |
| R34.12 | Monsters lose track of a player who breaks contact | ecology | Not started | | |

## R35. Travel between rooms (ecology)

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R35.1 | Replace unintended single-room tethering with species territories | ecology | Not started | commit c8f6c90 mentions "Roam 9/0" (existing roam trial) | audit current tethering |
| R35.2 | Preserve stationary guardians and boss boundaries | ecology | Not started | | |
| R35.3 | Roaming, patrol, hunting, ambush, scavenging, pack pursuit, retreat, migration, rest | ecology | Not started | | |
| R35.4 | Example: Hounds cross several connected rooms | ecology | Not started | | |
| R35.5 | Example: a knight returns to its route after pursuit | ecology | Not started | | |
| R35.6 | Example: a wounded Scavenger seeks allies | ecology | Not started | | |
| R35.7 | Use AI Navigation (NavMeshSurface, Agent, Link, areas, path status) and the tile graph | ecology | Not started | | |
| R35.8 | Movement through joins, corridors, stairs, accessible doors | ecology | Not started | | |
| R35.9 | Respect barriers, pitfalls, changing tiles, safe zones, inaccessible floors | ecology | Not started | | |
| R35.10 | Partial paths resolved without teleporting visible enemies | ecology | Not started | | |
| R35.11 | Revalidate routes after overnight extension | ecology | Not started | | |
| R35.12 | Behaviour sequence rest/roam, perceive, investigate, track, fight/retreat/regroup, search, return | ecology | Not started | | |
| R35.13 | Varied delays and routes; no common target point; no map-wide chases | ecology | Not started | | |

## R36. Factions and conflict (ecology)

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R36.1 | Relations allied, neutral, territorial, hostile, predator, fearful, opportunistic | ecology | Partial | PhaseIIITest.Kin QB12 11/0 (kin relations exist) | relation set not audited against the seven |
| R36.2 | Threat, group size, home range, pursuit limits, retreat, cooldown, encounter frequency limit conflict | ecology | Not started | | |
| R36.3 | Intelligent monsters change plans after evidence or losses | ecology | Not started | | |
| R36.4 | No reading inventory, health percentage or intended route | ecology | Not started | | |
| R36.5 | Run unattended simulations | ecology | Not started | | |
| R36.6 | Monsters do not wipe out most encounters before the player arrives | ecology | Not started | | |
| R36.7 | Preserve meaningful fights, not a scavenging tour | ecology | Not started | | |

## R37. Corpse rule at the reward source (ecology)

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R37.1 | Harvestable only if that monster lost health to valid player-attributed damage this life | ecology | Done-verified | QC163 SuperCheck.Corpse 2/0: untouched Scavenger killed by a Brute: CanCarve False, harvest none; after player damage 3: carvable, 2 items |  |
| R37.2 | No minimum beyond positive applied damage | ecology | Not started | | |
| R37.3 | Miss, zero-damage block, proximity, aggro, witnessing do not count | ecology | Not started | | |
| R37.4 | Attribution tracked before death processing, including lethal hits | ecology | Not started | | |
| R37.5 | Player deals lethal damage: eligible | ecology | Not started | | |
| R37.6 | Player damages it, another monster kills it: eligible | ecology | Done-verified | QC163 SuperCheck.Corpse 2/0: player damage 3 then the Brute kills it: carvable, Scavenger Ear x1, Tattered Hide x1 |  |
| R37.7 | Player damages it, environment kills it: eligible | ecology | Not started | | |
| R37.8 | Player-owned summon, spell, projectile or DoT dealing damage: eligible | ecology | Not started | | |
| R37.9 | Monsters kill an untouched monster: ineligible | ecology | Done-verified | QC163 SuperCheck.Corpse 2/0 (CanCarve False, harvest none) |  |
| R37.10 | Untouched monster falls into an existing trap, even if lured: ineligible | ecology | Not started | | |
| R37.11 | Ownership resolved through the actual damage source | ecology | Not started | | |
| R37.12 | Expedition-level eligible corpse under existing party permissions and anti-duplication | ecology | Not started | | |
| R37.13 | Attribution persists through simulation changes and save/load | ecology | Not started | | |
| R37.14 | Cleared on a genuine new life or pooled reuse | ecology | Not started | | |
| R37.15 | Ineligible corpses give no harvest, automatic loot or quota credit | ecology | Not started | | |
| R37.16 | Enforced at interaction and at reward grant, including repeated or concurrent carves | ecology | Not started | | |
| R37.17 | Update trials that assert the old rule: PhaseIIITest.Kin check 4, PhaseXEcosystem.Run line ~149 | ecology | Not started | QB12, QB17 pass with the old rule | owners of those trials change them with the rule |

## R38. Recover the prototype traps (traps; branch running, not merged)

Pre-existing on master: CreateSpikeTrap/CreateTripwireTrap/CreatePitTrap at DungeonGenerationDirector.cs:1553/1591/1631, reached only by BuildPropsAndTraps (line 235) on the legacy path; the Kista path returns after KistaWorld.Create (line 220). DungeonFixtures places runes, blades, plates (PhaseIIITest.Traps QB10 14/0).

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R38.1 | Search scenes, prefabs, scripts and history for the original tripwires and false floors | traps | Partial | QA section (e) inspection located the builders | traps worker's own search not on master |
| R38.2 | Determine lost placement hooks, references, layers, triggers, colliders, navigation | traps | Partial | QA: Kista path returns before BuildPropsAndTraps | |
| R38.3 | Restore working parts keeping the new tile geometry and generation | traps | Not started | | |
| R38.4 | Do not revert the dungeon redesign | traps | Not started | | |
| R38.5 | Functioning tripwires in generated runs | traps | Done-verified | QC160 SuperCheck.Traps 2/0: 30 tripwires over seeds 1-10, day 1 (TRAP place lines in the log) |  |
| R38.6 | Functioning concealed spike pits in generated runs | traps | Done-verified | QC160 SuperCheck.Traps 2/0: 20 concealed spike pits over seeds 1-10, day 1 |  |
| R38.7 | Each has a perceptible clue | traps | Not started | | |
| R38.8 | Each has a countermeasure | traps | Not started | | |
| R38.9 | Each has a convincing physical response | traps | Not started | | |
| R38.10 | Each has persistent state | traps | Not started | | |
| R38.11 | Tested in both travel directions | traps | Not started | | |
| R38.12 | Tested solo and cooperative | traps | Not started | | cooperative unverified (multiplayer on hold) |
| R38.13 | Tested across nighttime changes | traps | Not started | | |

## R39. Physical trap mechanisms (traps)

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R39.1 | Separate trigger, connection, mechanism, payload, evidence, disarm point, optional reset | traps | Not started | DungeonTrap.cs exists | |
| R39.2 | Use existing damage and status systems | traps | Not started | | |
| R39.3 | States Armed, Triggered, Exposed, Disabled, Destroyed, Reset/Repaired | traps | Not started | | |
| R39.4 | A trigger may activate a distant mechanism | traps | Not started | | |
| R39.5 | Cutting a tensioned wire can release it, with a readable clue and a safer method | traps | Not started | | |
| R39.6 | Prefab variants, ScriptableObject data, colliders, LayerMasks, sweeps, Rigidbody/joints/curves, event routing | traps | Not started | | |
| R39.7 | Several colliders on one actor never multiply one impact | traps | Not started | | |
| R39.8 | Repeat triggers and reset times explicit | traps | Not started | | |

## R40. Tripwires and concealed floors (traps)

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R40.1 | Tripwire: physical line between credible fastening points | traps | Not started | | |
| R40.2 | Wire catches light from certain angles | traps | Not started | | |
| R40.3 | Step over where movement allows; jump | traps | Not started | | |
| R40.4 | Approach an anchor; cut or disconnect correctly | traps | Not started | | |
| R40.5 | Trigger from safety | traps | Not started | | |
| R40.6 | Connected at least to an alarm or physical payload | traps | Not started | | |
| R40.7 | Alarm emits a stimulus nearby monsters investigate; the player can use it | traps | Not started | | needs R34.1 |
| R40.8 | Pit cover matches neighbouring floor dimensions, material, lighting, grime, vegetation, debris | traps | Not started | | |
| R40.9 | Clues: seam, missing moss, cracks, shifted stone, hollow sound, dust, faint darkness, old stain | traps | Not started | | |
| R40.10 | Clues vary; no identical markings on every pit | traps | Not started | | |
| R40.11 | On sufficient load a small mechanical or cracking response and a convincing break | traps | Not started | | |
| R40.12 | Some variants give a quick player time to react | traps | Not started | | |
| R40.13 | Real hole with cavity and spikes | traps | Not started | | |
| R40.14 | Render geometry, collision and navigation coordinated | traps | Not started | | |
| R40.15 | Fall and spike damage exactly once per event | traps | Not started | | |
| R40.16 | Account for supported weight, multiple occupants, thrown objects | traps | Not started | | |
| R40.17 | Opening stays exposed unless physically reset | traps | Not started | | |
| R40.18 | Feasible escape, rescue or lower route | traps | Not started | | |
| R40.19 | Never drop a player outside the world or strand the party | traps | Not started | | |

## R41. Recognition and disarming (traps)

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R41.1 | No automatic outlines, warning text or detection pop-ups | traps | Not started | | |
| R41.2 | Clues: wire reflections, anchors, grooves, disturbed dust, air sounds, masonry, avoiding monsters, discarded gear, remains | traps | Not started | | |
| R41.3 | Clues discoverable at eye height and travel speed with a suitable light | traps | Not started | | |
| R41.4 | Every generated hazard has at least one clue and one practical response | traps | Not started | | |
| R41.5 | Examine from safety, strike stone, weighted item, cut anchor, jam actuator, bait enemy, timing, alternate route | traps | Not started | | |
| R41.6 | Use established interaction controls and feedback | traps | Not started | | |
| R41.7 | Missing a skill never blocks a mandatory route | traps | Not started | | |
| R41.8 | If skills exist: DEX delicate, STR heavy, INT magical, FTH cursed | traps | Not started | | |
| R41.9 | New specialist abilities respect the unlock system | traps | Not started | | |
| R41.10 | Variant: pressure plate, wall darts (uneven slab/holes; test remotely, obstruct) | traps | Partial | pressure plates exist (QB10, QB21 0-1 per run) | clue and response unverified; extended direction (Decision rule 3) |
| R41.11 | Variant: swinging axe, crushing corridor, rolling boulder | traps | Partial | swing blades exist (QB21 0-3 per run) | clue/response unverified |
| R41.12 | Variant: falling debris, net, collapsing bridge | traps | Not started | | extended direction |
| R41.13 | Variant: flame vent, gas, explosion | traps | Not started | | extended direction |
| R41.14 | Variant: bear trap, trapped chest | traps | Not started | | extended direction |
| R41.15 | Variant: magical rune (inscriptions; avoid or dispel) | traps | Partial | rune traps exist (QB21 1-4 per run) | dispel path unverified |
| R41.16 | Variant: alternative falls (lower route, remains, hidden chamber, pit with exit) | traps | Not started | | |

## R42. Traps work on monsters (traps)

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R42.1 | Active mechanisms catch unaware enemies | traps | Not started | | |
| R42.2 | Scavengers remember defences their group placed or communicated | traps | Not started | | |
| R42.3 | Hounds may rush through an unfamiliar line | traps | Not started | | |
| R42.4 | A skeleton can step onto an unknown plate | traps | Not started | | |
| R42.5 | Flying creatures bypass floor triggers | traps | Not started | | |
| R42.6 | Heavy monsters can break weak covers | traps | Not started | | |
| R42.7 | Respect creature dimensions and boss rules | traps | Not started | | |
| R42.8 | No omniscient trap knowledge or universal avoidance; known hazards may influence routing | traps | Not started | | |
| R42.9 | Unknown intact covers appear traversable until discovery or collapse | traps | Not started | | |
| R42.10 | Trap knowledge tracked separately from reward attribution | traps | Not started | | |
| R42.11 | Using a trap gives no harvest credit on an untouched monster | traps | Not started | | ties to R37.10 |
| R42.12 | World hazards do not become player-owned because a player triggered them | traps | Not started | | |

## R43. Placement anchors and persistence (traps)

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R43.1 | Anchor data: floor, wall, ceiling, tripwire endpoint, overhead hide, observation, bait, climb, landing, cover, barricade | traps | Not started | | |
| R43.2 | Gizmos/Handles show extents, clearance, wire line, detection volume, paths, escape routes, conflicts | traps | Not started | | |
| R43.3 | Validate slope, support, headroom, cavity depth, floor below, connection distance, sight lines, concealment, rescue paths | traps | Not started | | |
| R43.4 | Protect entrances, landing zones, safe spaces, initial spawns, extraction routes | traps | Not started | | |
| R43.5 | No unavoidable overlaps or invisible hits at tile seams | traps | Not started | | |
| R43.6 | Failed candidate: try another or skip; never force a quota | traps | Not started | | |
| R43.7 | Persist world/tile identity, encounter seed, trap state, spent charges, removed loot, survivors, timestamp | traps | Not started | | |
| R43.8 | Re-entering a tile never rebuilds a cleared trap or duplicates bait | traps | Not started | | |

## R44. Scavenger roles (ambushes; not started)

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R44.1 | Scavengers observe, flank, place wires, conceal, coordinate retreats, guard loot, investigate lost allies, prepare attacks | ambushes | Done | AmbushErrand: members walk the navmesh for every errand (AmbushCheck.Run AM47 73/0: wire placer walked 70 m and strung p3.wire; a survivor walked 6.1 m to a fallen ally's body; repairer, dark-corridor hider and den move walk too; killed on the way, the work is never done); sight/heard facts, Flanker, Hider perch, Retreat role | no loot-guard role in play; errands refuse a way through a live blade, pit or plate (known tripwires stepped over) |
| R44.2 | Less intelligent creatures use simpler triggers | ambushes | Done | AmbushTuning.thinkers = Scavenger only; AmbushCheck "only intelligent tribes plan as groups" |  |
| R44.3 | Existing behaviour tree/utility/state machine with shared group knowledge, reserved roles, communication range | ambushes | Done | ScavGroup facts (knownBy), reserved roles via PopulationLedger.Reserve, commRange 14; AmbushCheck roles + reservation checks |  |
| R44.4 | Evaluate actors, health, morale, evidence, geometry, cover, escape paths, cost | ambushes | Done | AmbushPlanner/Reserve scoring: survivors, Health01, morale, evidence rooms, site geometry, hide, fallback, costs |  |
| R44.5 | Use actual surviving members; missing role simplifies or abandons the tactic | ambushes | Done | AmbushCheck "short budget simplifies", "one member cannot fill hider and flanker" |  |
| R44.6 | Observed, wounded or discovered groups react | ambushes | Done | GoldenBait.Exposed (climb down or fall back when weak), night 2 bait score x0.3 when discovered (AmbushCheck), Retreat role when wounded | wounded Retreat not exercised by the trial |
| R44.7 | No synchronised mind reading or blind targeting through walls | ambushes | Done | ScavGroup.Within strict room test; AmbushCheck "no mind reading through walls" |  |

## R45. Golden Bait archway (ambushes)

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R45.1 | Playable through ordinary generation in the Ruins of Kista | ambushes | Done | AmbushCheck.Seeds AM49 2/0: bait on 12 of 12 seeds with seeded day-one routes; 12 distinct arches in 4 rooms (r1 x6, r2 x3, r3 x2, r6 x1) | r1 still most common (nearest the entrance) |
| R45.2 | Reproducible through a documented test seed | ambushes | Done | Documented seed 3 (AmbushCheck.DocumentedSeed); replay reproduces r1 |  |
| R45.3 | Arch selection: traversable, far-side overhead concealment, grips/ledges, climb access, space, safe landing arcs | ambushes | Done | AmbushDirector.Site (hide, climb, landings, bait, flank) + hide screen; AmbushCheck concealment from passage, plain view from room | needs R43 anchors |
| R45.4 | Genuine collectible shiny item just beyond the opening | ambushes | Done | AmbushCheck "genuine spoil that existed before the night" |  |
| R45.5 | Bait has one persistent identity and uses the existing loot budget | ambushes | Done | Bait = existing LootItem moved, ledger encounter records it; no new loot created (AmbushCheck) |  |
| R45.6 | Player can win the bait by spotting the trap; never duplicated on reset or reload | ambushes | Done | AmbushCheck: spotted then collected; re-entry shows no bait or ambushers; book reload refuses the night | a real Continue starts a new expedition (new id) |
| R45.7 | One or more Scavengers climb or settle into believable overhead poses | ambushes | Done | AmbushPerch seated on the beam, legs hanging; batch-rendered captures looked at (Dungeon-logs/AM-captures, AM47): hider on the beam from the room, two feet showing under the beam from the passage, glint on the goblet, falling dust | captures are editor-camera renders with culled sectors switched on for the shot; audio whisper unheard (muted) |
| R45.8 | Flanker, rear guard or ranged lookout where the group permits; viable with a small group | ambushes | Done | Flanker optional role (AmbushPost); simplified with one member (AmbushCheck) | ranged lookout not built |
| R45.9 | Subtle clues: dust from above, moving shadow, dangling foot, whisper, rope fibres, scrapes, tracks | ambushes | Done | Signs asserted by AmbushCheck; captures looked at: dust specks falling below the beam, feet visible from the passage, goblet glint | whisper not heard (muted); moving shadow not captured |
| R45.10 | Looking up or approaching from the opposite side exposes the setup | ambushes | Done | AmbushCheck "looking up early exposes", "approaching from the far side exposes" |  |
| R45.11 | Drop timing chosen from position, visibility, distraction, looting or a signal | ambushes | Done | GoldenBait drop rule: zone, watched, distracted, looting, flanker signal; AmbushCheck distraction/looking-up | signal counted but not required by the trial |
| R45.12 | Readable release and landing before follow-up attacks | ambushes | Done | AmbushCheck: 0.47 s tell, landing recover 0.6 s, first blow 1.6 s after landing from an ordinary wind-up |  |
| R45.13 | Gravity, validated landing positions, real hit windows; no unavoidable stacked hits | ambushes | Done | AmbushCheck: gravity fall 5.25 m in 1.03 s, landing on supported floor 1.35 m from the player, landing deals nothing |  |
| R45.14 | Counterplay: attack the hidden enemy, interrupt the drop, throw a distraction, illuminate the beam | ambushes | Done | AmbushCheck: shot while hidden (knocked down, stunned), killed while hidden, distraction, lamp on the beam | interrupting during the tell not separately tested |
| R45.15 | Counterplay: approach backward, flank, collect remotely if abilities allow, walk away | ambushes | Done | AmbushCheck: reverse approach, remote collect, walk away | Telekinesis exists (CA matrix); player flanking not separately tested |
| R45.16 | A dead ambusher cannot fire a scripted attack | ambushes | Done | AmbushCheck "a dead ambusher fires nothing" |  |
| R45.17 | React sensibly to bait removal and split parties | ambushes | Done | Bait removal (in hand vs from afar); split party with a local second body (NetworkTraveller.Spawn, no network run) AM47: one under the arch and one back in the passage -> drops on the one under it, lands 1.3 m from them and 8 m from the partner; partner covering the far side spots it first, no drop | network play unverified (multiplayer on hold); the far-side spot registered as "lit up" (the stand-in has no camera, so no plain-view cone) |
| R45.18 | Persist the outcome; bait stays real; a disarmed wire stays disabled unless repaired | ambushes | Done | AmbushLedger encounter state/outcome saved; AmbushCheck safe tripwire stays disabled over the night |  |

## R46. Other intelligent tactics (ambushes)

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R46.1 | Reusable roles and existing mechanics vary encounters | ambushes | Done | Roles + existing mechanics (Tripwire, SpikePit, Breakable crates, fires) |  |
| R46.2 | Overnight tripwire installation (priority) | ambushes | Done | AmbushCheck AM47 forced run night 1: p3.wire strung by a placer who walked 70 m, armed, owner Scavenger, 10 fresh tracks/fibres near it; passages already holding a live trap get no line | walkthrough night 2 chose the dark corridor over a wire (1 survivor) |
| R46.3 | At least one alternate ambush pattern after the archway works | ambushes | Done | Alarm bell on a tripwire beside the bait (AmbushCheck) |  |
| R46.4 | Pattern: false retreat (player can break pursuit) | ambushes | Not started | | content direction; one of R46.4-R46.12 satisfies R46.3 |
| R46.5 | Pattern: barricade with alternate route or breakable obstacle | ambushes | Done | Breakable crates across a doorway of a room with a second way out, stacked after the night's errands: chosen naturally on night 2 in AM34/AM36 (barricade@r1) and forced on day 3 in AM47 (12 crates) | direction |
| R46.6 | Pattern: closing jaw (early discovery disrupts) | ambushes | Not started | | direction |
| R46.7 | Pattern: hanging hunters on beams or ledges | ambushes | Done | Golden Bait hiders on the beam (AmbushCheck) | direction |
| R46.8 | Pattern: alarm line (allies investigate; remote trigger) | ambushes | Done | AM47: a stone across the line rings the bell; a posted guard 2.8 m away hears it, leaves its post (WokeBy alarm), group learns where; a Hound crossing p4/p3 rang it in play (remote trigger) | the trial hangs a test bell when the night's bell already rang |
| R46.9 | Pattern: dark corridor (extinguished torches; portable light reveals) | ambushes | Done | Chosen naturally on night 2 (AM47: darkcorridor@r3, 2 fires put out, hider walked 38 m and waits) and forced on day 3 (r2); fallback corner when no cover anchor | portable-light reveal relies on AmbushPost light reveal (not re-asserted this pass) |
| R46.10 | Pattern: false corpse or treasure room (movement/breathing gives away) | ambushes | Not started | | direction |
| R46.11 | Pattern: pitfall funnel (enemies can be tricked into it) | ambushes | Not started | | direction |
| R46.12 | Pattern: injured or isolated prey (observable limp, blood, isolation) | ambushes | Not started | | direction |

## R47. Danger advances once per completed night (ambushes)

Pre-existing on master: KistaWorld.Grow() (KistaWorld.cs:68) appends tiles overnight; PhaseIIITest.Strata QB13 105/0 (100 seeds x 3 nights).

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R47.1 | Integrated into the real caravan/overnight choice | ambushes | Done | RunManager.StayOvernightAtCaravan -> DungeonDirector.Overnight -> PopulationLedger.NightApplied -> AmbushDirector (AmbushCheck) |  |
| R47.2 | Preserve recovery, quota and day consumption | ambushes | Done | AmbushCheck: recovery still applies, quota untouched, one day and one danger step |  |
| R47.3 | Stable night identifier; reload never applies a night twice | ambushes | Done | Night id <expedition>:<day>; PopulationLedger ids saved in the ambush book (SaveVault store) and restored; AmbushCheck reload refusal |  |
| R47.4 | Keep earlier tiles, disarmed traps, loot state, casualties, progress | ambushes | Done | AmbushCheck: casualties stay dead, safe wire stays safe, no bait from nothing, thinkers kept |  |
| R47.5 | Append deeper halls, stairs, tiles with existing generation rules | ambushes | Done | AmbushCheck before/after: rooms 16->19, passages 16->19 with the danger step |  |
| R47.6 | Optional boss chances increase with depth | ambushes | Done | AmbushCheck "optional boss chance does not fall with depth" (0.05, 0.15, 0.30, 0.50) |  |
| R47.7 | Overnight extension may introduce an eligible boss if absent | ambushes | Done | AM47: no throne on day 1, the day-2 overnight extension places r18 (Throne), night applied once; the trial forces the generator's lottery with Kista.Force=2 | natural odds are the generator's (0.05-0.50 by band) |
| R47.8 | Preserve blue torch progression and boss deaths | ambushes | Done | AmbushCheck: blue torches kept (26->26), fallen boss stays fallen |  |
| R47.9 | Evaluate prior-day evidence: casualties, abandoned gear, open doors, cleared rooms, damaged defences, fights, observed movement | ambushes | Done | AmbushDirector.Inspect: casualties, open gates, cleared dens, safe traps, loose loot; day facts seen/heard/fight | abandoned gear = loose loot facts |
| R47.10 | Surviving groups relocate, add wires, repair, extinguish torches, choose an archway | ambushes | Done | AM47: archway (night 1), wires walked and strung, relocate (G-r1/r1 walked 70 m to r4 on night 1 with the bait switched off), repair (p3.wire Disabled>Reset, repairer walked), extinguish (dark corridor, natural night 2) | relocation shown only with the bait switched off (with 2 members the bait takes both) |
| R47.11 | No exact knowledge of the player's return route | ambushes | Done-unverified | Planner uses only survivors' own facts; "way out" inferred from deepest sighting |  |
| R47.12 | Day 1: original traps, territorial behaviour, patrols, occasional natural ambush | ambushes | Done | Day 1 unchanged (no preparation before the first night) |  |
| R47.13 | Day 2: extra wires, relocated patrols, bait, simple coordination | ambushes | Done | AmbushTuning day table, AmbushCheck "day table"; night 1 uses the day 2 rule |  |
| R47.14 | Day 3: group ambushes, reinforced chokepoints, more active tracking | ambushes | Done | Night 2 used the day 3 rule (AmbushCheck) |  |
| R47.15 | Day 4: secondary traps and fallback positions | ambushes | Done | AM47 with maxDays raised in the trial: day 4 rigs nets (r2/r3/r4.net.G-r1, 4 points each) and the day-4 Golden Bait carries a fallback point; night refused twice | KistaWorld.Grow stops at day 3, so the trial advances the day without new rooms (change request) |
| R47.16 | Day 5+: capped, more sophisticated combinations with counterplay | ambushes | Done-unverified | AM47 day 5 night applied within the cap 5; day 9 reuses day 5's rule | day 5 accepted 0 changes under the trial's switches; "more sophisticated combinations" not demonstrated |
| R47.17 | Select eligible changes rather than guaranteeing every event | ambushes | Done | AmbushPlanner.Choose: score order, caps, rejections listed |  |
| R47.18 | Preserve the value of clearing a region | ambushes | Done | AmbushCheck "cleared groups prepare nothing ... no thinker reappears" |  |
| R47.19 | Communicate overnight changes through fresh evidence | ambushes | Done | Fresh tracks/fibres at new wires, signs at the arch (AmbushCheck) |  |
| R47.20 | A disabled mechanism never reappears without an actual reset or repair | ambushes | Done | AmbushCheck safe tripwire stays disabled; repair only of the tribe's own traps |  |

## R48. Preparation budgets (ambushes)

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R48.1 | Configurable budget from numbers, access, time, resources, infrastructure, intelligence | ambushes | Done | AmbushPlanner.Budget (members, access, time, resources, infrastructure, intelligence); AmbushCheck |  |
| R48.2 | Example: 8 points buys a 7-point coordinated ambush and a 1-point alarm | ambushes | Done | AmbushCheck "8-point example" |  |
| R48.3 | Cost: wire 2 | ambushes | Done | AmbushCheck costs (TrapTuning wire 2) |  |
| R48.4 | Cost: hiding position 2 | ambushes | Done | AmbushCheck costs (hide 2) |  |
| R48.5 | Cost: extinguishing selected lights 2 | ambushes | Done | AmbushCheck costs (lights 2, AmbushTuning) |  |
| R48.6 | Cost: bait 3 | ambushes | Done | AmbushCheck costs (bait 3) |  |
| R48.7 | Cost: barricade 4 | ambushes | Done | AmbushCheck costs (barricade 4) |  |
| R48.8 | Cost: net 4 | ambushes | Done | NetTrap rigged overnight for 4 points from day 4 (AM47: r2.net.G-r1 Armed) | net site needs a wall 1.9-2.9 m away and a 4-9 m roof |
| R48.9 | Cost: concealed pit 6 | ambushes | Done | AmbushCheck costs (pit 6) |  |
| R48.10 | Component costs included once | ambushes | Done | AmbushCheck "component costs included once" |  |
| R48.11 | New pit needs an existing floor cavity and physical resources; nothing elaborate on arbitrary floors | ambushes | Done | New pit always rejected "no existing cavity"; pit cover only on an existing pit (AmbushCheck) |  |
| R48.12 | An eliminated group cannot prepare | ambushes | Done | AmbushCheck cleared group: 0 accepted |  |
| R48.13 | Prior knowledge only through plausible survivors or communication | ambushes | Done | ScavGroup.Known = facts known by surviving members, shared within range and sight |  |
| R48.14 | Reserve tiles and actors; no overlapping squads | ambushes | Done | Tile holders + PopulationLedger.Reserve (AmbushCheck "another squad cannot take it") |  |
| R48.15 | Budget both local danger and total changes | ambushes | Done | AmbushCheck "local danger cap, change cap and reserved tiles" |  |
| R48.16 | Debug summary of accepted and rejected candidates with reasons | ambushes | Done | AMBUSH NIGHT ACCEPT/REJECT lines with reasons in the log and the saved night record |  |
| R48.17 | Demonstrate a saved two-day seed with counterplay and no duplicated loot | ambushes | Done | AmbushCheck.Run AM19: saved seed 3 two-day walkthrough, reload, both encounter routes, no respawn | team table deliverable |

## R49. Population and distant simulation (ecology)

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R49.1 | Initial populations from biome, depth, rooms, corridors, habitat, party size, day, threat budget | ecology | Not started | | audit existing spawn rules |
| R49.2 | Natural redistribution is the primary refill | ecology | Not started | | |
| R49.3 | Nearby groups investigate, migrate, follow evidence | ecology | Not started | | |
| R49.4 | Guardians and unique encounters constrained | ecology | Not started | | |
| R49.5 | Full simulation near players; reduced perception farther; simplified tile movement farther; abstract regional records | ecology | Not started | | |
| R49.6 | Fidelity from nearest player, encounters, projectiles, interactions; never camera culling alone | ecology | Not started | | |
| R49.7 | Preserve identity, health, posture, attribution, inventory, territory, faction, intent, status, reservations, death | ecology | Not started | | |
| R49.8 | No duplicates, healing by unloading, teleporting on visibility, unearned resources from simulated deaths | ecology | Not started | | |
| R49.9 | Profile with Profiler, Timeline, Memory Profiler, Frame Debugger, AI diagnostics | ecology | Not started | | |
| R49.10 | Spatial queries, pooling, staggered schedules, allocation-free hot paths | ecology | Not started | | |
| R49.11 | Jobs/Burst only for measured bottlenecks | ecology | Not started | | |
| R49.12 | Prove attribution survives simulation changes | ecology | Not started | | team table deliverable |

## R50. Replenishment experiment (ecology)

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R50.1 | Measure natural roaming, overnight migration and extension first | ecology | Not started | | |
| R50.2 | Report whether long expeditions become empty or crowded | ecology | Not started | | |
| R50.3 | No fixed per-room respawn timers | ecology | Not started | | |
| R50.4 | Reinforcements reversible and integrated with the regional budget | ecology | Not started | | |
| R50.5 | Replenishment OFF by default | ecology | Not started | no replenishment code on master | must be a switch defaulting off |
| R50.6 | Preserve normal initial spawns and required overnight danger | ecology | Not started | | |
| R50.7 | Population evaluation every 60-90 s | ecology | Not started | | |
| R50.8 | Regional reinforcement cooldown 8-12 min | ecology | Not started | | |
| R50.9 | Group size 1-3 eligible ordinary monsters | ecology | Not started | | |
| R50.10 | Minimum distance 30-45 m from every player plus visibility checks | ecology | Not started | | |
| R50.11 | Recently cleared protection at least 5 min | ecology | Not started | | |
| R50.12 | Daytime replacement budget 20-30% of initial regional population | ecology | Not started | | |
| R50.13 | Regional living cap 100-110% of the day's target | ecology | Not started | | |
| R50.14 | Overnight target 100%, 110%, 120%, then at most 130% from day four | ecology | Not started | | |
| R50.15 | Spawn only at valid entrances (tunnels, burrows, crypts, deeper stairs) | ecology | Not started | | |
| R50.16 | Never in sight of a player, behind a stationary player, in geometry, in safe areas, onto an active encounter | ecology | Not started | | |
| R50.17 | Validate paths | ecology | Not started | | |
| R50.18 | New spawns, arrivals and overnight additions share accounting | ecology | Not started | | |
| R50.19 | Never replace bosses, unique encounters or farmable rewards | ecology | Not started | | |
| R50.20 | Compare results with the experiment off | ecology | Not started | | |

## R51. Integrated verification (qa)

### General

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R51.1 | End-to-end playable route through real content, expanded across all assets | qa | Not started | | |
| R51.2 | Repeat the checks after integration | qa | Partial | LEAD20-23 after casting merge | RigCheck, CastCheck, HandWall, SaveCheck, CampaignCheck not re-run on master a8ba930 |
| R51.3 | Edit/Play Mode tests through Unity Test Framework or existing assemblies, with exact commands recorded | qa | Done-verified | static editor trials via Art/Super/sp.ps1; commands in SUPER_PASS_QA.md section 3 | |
| R51.4 | Debug controls separate from shipping gameplay | qa | Done-unverified | CastTrace dev only | no build check |

### 51A. Reproducible two-day playtest

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R51A.1 | Start a campaign through the camp flow; choose starter equipment | qa | Not started | CampaignCheck QB15 covers parts (baseline) | scripted expedition trial |
| R51A.2 | Equip sword and staff; learn test spells through the real unlock path or an identified fixture | qa | Partial | LEAD23 sword + staff in CombatLab | not through the camp flow |
| R51A.3 | A locked spell stays locked | qa | Done-verified | CS46 Rules 67/0 | inside the expedition run |
| R51A.4 | Enter a recorded Kista seed | qa | Not started | | |
| R51A.5 | Walk, sprint, reverse, strafe, crouch, slide, jump, land; observe both hands and thumb tips | qa | Partial | RG06 walk/run/sprint/backpedal/strafe/turn | crouch/slide/jump/land not covered |
| R51A.6 | Repeat with free hand, shield, torch, dagger, two-handed weapon, unarmed | qa | Done-verified | RG06 cases Sword/SwordShield/SwordTorch/Daggers/Greatsword/Unarmed | |
| R51A.7 | Compare external footage with local view; torso leans, camera does not follow | qa | Done-verified | RG06 view lines; Lean_* captures | |
| R51A.8 | Grip transitions while moving | qa | Not started | | GripCheck switches standing |
| R51A.9 | Cast press, hold/release channel, toggle on/off, charge | qa | Done-verified | CS37 | in an expedition scene |
| R51A.10 | Stow the conduit and try again; conduit-independent casting legal; failed requirements | qa | Done-verified | LEAD23, CS37 | |
| R51A.11 | Grip modifiers, different manifestations, zero double billing | qa | Partial | CS37 staff 1H/2H; LEAD20 | other conduits in play (R14.14) |
| R51A.12 | Fight a low target and a larger opponent | qa | Not started | | |
| R51A.13 | Read one blockable heavy and one unblockable windup | qa | Not started | | R22 |
| R51A.14 | Break posture and let one opening expire | qa | Not started | | R19 |
| R51A.15 | Execute a target healthy enough to survive: skull, critical damage, return to combat, exact immunity, weapon animation | qa | Not started | | R20-R23 |
| R51A.16 | Traverse a stair and a branch, backtrack, approach boss territory | qa | Not started | QB22 route seed 11 | |
| R51A.17 | Check local and volumetric lighting | qa | Not started | | R24-R25 |
| R51A.18 | Spot and disarm a tripwire; trigger another deliberately | qa | Not started | | R40 |
| R51A.19 | Expose a concealed spike pit with available tools; survivable fall and extraction route | qa | Not started | | R40 |
| R51A.20 | Observe roaming across rooms | qa | Not started | | R35 |
| R51A.21 | A monster kills an untouched creature: no harvest or quota credit | qa | Partial | QC163 SuperCheck.Corpse 2/0 (no harvest) | quota credit not asserted separately |
| R51A.22 | After player damage on another victim: legitimate harvest exactly once | qa | Partial | QB19 PASS case 2 | exactly-once and quota not asserted |
| R51A.23 | Take a wound that leaves evidence; heavy loot; enter critical health | qa | Not started | | R27-R32 |
| R51A.24 | Verify limp, hand use, load penalty, heartbeat, peripheral red, camera stability | qa | Not started | | |
| R51A.25 | A Hound investigates the trail | qa | Not started | | R33 |
| R51A.26 | Bandage, change route, shed a stack: old evidence remains, fresh deposits stop, speed improves, predator can lose the trail | qa | Not started | | |
| R51A.27 | Return to caravan, choose overnight; record day, survivors, graph, population, budget, trap states before and after | qa | Not started | | |
| R51A.28 | One extension, existing recovery, plausible danger increase | qa | Not started | | |
| R51A.29 | Reload: the change is not repeated | qa | Not started | | |
| R51A.30 | Return to a familiar area: fresh evidence and the Golden Bait archway | qa | Not started | | |
| R51A.31 | Walk into the archway once; replay from the saved seed and look up early | qa | Not started | | |
| R51A.32 | Disrupt the ambush, collect genuine loot; no loot or enemy respawn on re-entry | qa | Not started | | |
| R51A.33 | Reverse approach; teammate arriving first where supported | qa | Not started | | teammate unverified (multiplayer on hold) |
| R51A.34 | Extract with remaining loot: quota, guild rewards, inventory, dropped items, camp persistence | qa | Not started | | |
| R51A.35 | Death and respawn regression | qa | Not started | | |
| R51A.36 | No stuck immunity, grip, channel, status overlay, audio loop or target lock survives | qa | Partial | CS37 death clears cast and toggle | immunity/overlay/audio/target lock not yet |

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
| R51B.12 | Boundaries: scene changes | casting | Done-unverified | | no scene-change case |
| R51B.13 | Channels deliver equivalent drain and damage over equal time | casting | Done-verified | CS37 30 vs 240 fps 54.0 mana, 48 harm | |
| R51B.14 | Gear: all grip combinations and prior-equipment restoration | equipment | Done-verified | LEAD23 | |
| R51B.15 | Gear: two weapons of one family with different profiles | equipment | Done-verified | LEAD23 katana and longsword | |
| R51B.16 | Anatomy: both thumbs, palm rigidity, arm reach, foot contacts frame by frame | rig | Partial | RG06 per case, RG11 walls | frame-by-frame through attacks not covered; QA metric dispute (R3.15) |
| R51B.17 | No grip exploit, disappearing item, stale IK, duplicate conductivity | equipment | Done-verified | LEAD23 no item lost; mace + staff 85 %; RG06 SwordAfterGreatsword | |
| R51B.18 | Combat: low and tall targets, multiple broken targets, timeout, walls, uneven stairs | executions | Partial | EX37 Hound/Brute/Scavenger builds, two overlapping openings, 1.8 s timeout, wall selection; EX31 Bounds | no low (non-quadruped) target, no uneven stairs case |
| R51B.19 | Combat: survival, lethal critical, boss phase, interruption before commitment, owner loss, two simultaneous requests | executions | Done-verified | EX37/IJ36 survival, lethal, Sovereign cap, Misaligned/TargetLost exits, claimant disappears, same-frame requests both ways | network unverified |
| R51B.20 | Combat: damage before, during and after immunity | executions | Done-verified | EX37 "hits land before (True), are refused during (True) and land again after (True)" | |
| R51B.21 | UI: no combat tutorial text | executions | Done-verified | EX37 "no combat instruction text in the HUD and in-world labels" | "Press K" kit label (R18.15) |
| R51B.22 | UI: red only marks unblockable windups | executions | Done-verified | EX37 "the blockable swipe never glows"; EX42 "the warning on screen matches the blow being wound up (1510 frames agree, 0 differ)" | |
| R51B.23 | UI: skull readable without wall visibility | executions | Done-verified | EX37 "behind a wall the skull is cleared"; skull_sizes.png looked at | |
| R51B.24 | Audio: heartbeat audible without masking cues; sound-off and reduced pulse settings | injury | Partial | IJ33 volume setting, pulse reduction, intensity 0 (data) | audibility and masking never heard (muted trials) |
| R51B.25 | Injury: threshold crossings, healing while bleeding, bandaging at low health | injury | Done-verified | IJ33 crossings both ways, healing while bleeding, bandage at 11 % | |
| R51B.26 | Injury: high-health bleed, low health without bleed | injury | Done-verified | IJ33 100 % bleed 3 drops; 19 % without bleed 0 drops | |
| R51B.27 | Load: varied loads, partial stack drop, re-equip, status expiry, respawn | injury | Partial | IJ33 load table, partial stack drop, revive at 20 % | re-equip after drop and status expiry not in a result line |
| R51B.28 | World: multiple seeds with branches, loops, stairs, deep rooms below early rooms, optional bosses | qa | Partial | QB08 ShapeCheck.Seeds 300 plans; QB13 Strata 100 x 3 | lighting/trap checks per seed |
| R51B.29 | World: walk and sprint boundaries both ways; light changes | lighting | Partial | QB22 seed 11 both ways (fails) | more seeds after lighting merges |
| R51B.30 | World: clue visibility, escape routes, trap persistence | traps | Not started | QB21 | |
| R51B.31 | World: overnight graph growth; record seeds and failed placements | qa | Partial | QB21 day 1/day 2 seeds 1-10; QB13 | failed placements not logged |
| R51B.32 | AI: off-screen transitions, mixed-faction combat without players | ecology | Not started | | |
| R51B.33 | AI: crossing trails, closed doors, blocked paths, lost evidence | ecology | Not started | | |
| R51B.34 | Economy: summon aid, environmental kills, pooled reuse, reward duplication | ecology | Not started | | |
| R51B.35 | Economy: repeat nights, defeated Scavenger groups | ambushes | Not started | | |
| R51B.36 | Multiplayer: networking exists, so host/client tests are required | lead | Deviation-accepted | multiplayer on hold by the person (2026-12-15); spec allows "Otherwise ... explicitly mark network play unverified" | network play UNVERIFIED |
| R51B.37 | Multiplayer readiness: ownership boundaries tested locally | qa | Not started | | single-authority checks for executions, loot, traps |
| R51B.38 | Performance: same hardware, quality, resolution, route, actor count, seed | qa | Not started | | BuildPerf through a build only, real save protected |
| R51B.39 | Performance: CPU/GPU frame times, high-percentile spikes, GC, AI cost, memory, lights, draw calls | qa | Not started | | |
| R51B.40 | Performance: busy fight, extended overnight world, multiple trail deposits | qa | Not started | | |
| R51B.41 | Assertions on gameplay events, not animations alone | qa | Done-verified | CS37/CS38 count charges and effects; QB19 carves through Carvable | |
| R51B.42 | Before/after footage, screenshots, logs, profiler data | qa | Partial | rig captures; logs | no footage or profiler data |
| R51B.43 | Detect timing regressions at varied frame rates | qa | Done-verified | CS38, CS40, RG06 30 vs 120 | other systems as they merge |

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
| R51D.1 | Grip-only 1.25x effective Strength allowance | lead | Out of scope | | |
| R51D.2 | Dens, nests, crypts, altars reducing reinforcements | lead | Out of scope | | |
| R51D.3 | Player trap recovery, crafting, placement; new talents; trap progression | lead | Out of scope | | |
| R51D.4 | Extra exotic equipment, spells, factions, hazards (document extension points) | lead | Out of scope | | |

### 51E. Final handoff

| ID | Requirement | Owner | Status | Evidence | Gap |
|---|---|---|---|---|---|
| R51E.1 | Root causes and fixes for hand, thumb, posture, lighting, trap, casting failures | lead | Partial | RA (hand, thumb), CA (casting) | posture, lighting, traps pending |
| R51E.2 | Files, scenes, prefabs, clips, controllers, assets, configuration changed; migrations; controls; Inspector tuning locations | lead | Partial | audits list files | Inspector locations not listed |
| R51E.3 | Equipment coverage: hand rule, grip movesets, modifiers, conduit type, conductivity, execution variant; fallbacks flagged | equipment | Partial | GRIP ITEM lines in LEAD23 log; EA | execution variant column; committed table |
| R51E.4 | Spell matrix: unlock, mode, conduit and grip, manifestation, cost, cooldown, interruptions, equipment-loss policy, test status | casting | Partial | CA section 6 | unlock and manifestation columns missing |
| R51E.5 | Skull paths, heartbeat source and licence or generation settings, other asset provenance | lead | Not started | | |
| R51E.6 | Seeds, locations, test controls for the two-day expedition, wire, pit, Hound trail, interspecies kill, archway, boss approach | qa | Partial | seed 11 darkness, seeds 1-10 traps, CombatLab Random seed 11 corpse | expedition seeds pending |
| R51E.7 | Test counts, results, before/after measurements, risks, blockers; implemented vs verified vs deferred | qa | Partial | SUPER_PASS_QA.md; this ledger | final report |
| R51E.8 | Recommended tuning, incl. whether reinforcements beat roaming and overnight changes alone | lead | Not started | | needs R50 |

---

## Counts (973 rows; computed from the tables above)

Refresh 2 (2026-12-19, QA pass 2 on master 9db8638 + sp/qa2): recounted by script from the status column. The 61
ambushes rows written as "Done" (3f721c7) are counted as Done-verified: each quotes AmbushCheck, rerun by QA as QC157
`AMBUSH results 56 checks, 0 failures` and QC158 `AMBUSH results 1 checks, 0 failures`. Rows re-evidenced by the QA
regression run (QC140-QC170): RD.4, R37.1, R37.6, R37.9, R38.5, R38.6 Done-verified; R51A.21 Partial (no harvest shown,
quota credit not asserted). **Stale, needs a section re-audit:** ecology (33-37, 49-50), traps (38-43) and ambushes rows
still read "Not started" for much that is merged (ecology ee54f90, traps 2 bec0f88); lighting (24-25) is not merged.

| Status | Rows |
|---|---:|
| Done-verified | 437 |
| Done-unverified | 113 |
| Partial | 94 |
| Not started | 271 |
| Deviation-accepted | 33 |
| Deviation-needs-decision | 21 |
| Out of scope (51D) | 4 |
| **Closed (Done-verified + Deviation-accepted)** | **470 of 969 in scope (49%)** (was 404, 42 %, at refresh 1; 258, 27 %, at a8ba930) |

By owner:

| Owner | Done-verified | Done-unverified | Partial | Not started | Dev-accepted | Dev-decision | Rows |
|---|---:|---:|---:|---:|---:|---:|---:|
| lead | 25 | 25 | 11 | 4 | 2 | 1 | 68 (+4 out of scope) |
| rig | 51 | 16 | 12 | 17 | 1 | 4 | 101 |
| equipment | 78 | 23 | 18 | 3 | 24 | 14 | 160 |
| casting | 62 | 14 | 4 | 0 | 1 | 0 | 81 |
| executions | 72 | 13 | 5 | 0 | 4 | 0 | 94 |
| lighting | 0 | 0 | 2 | 32 | 0 | 0 | 34 |
| injury | 70 | 14 | 15 | 17 | 1 | 1 | 118 |
| ecology | 3 | 0 | 2 | 90 | 0 | 1 | 96 |
| traps | 3 | 0 | 5 | 71 | 0 | 0 | 79 |
| ambushes | 61 | 7 | 5 | 6 | 0 | 0 | 79 |
| qa | 12 | 1 | 15 | 31 | 0 | 0 | 59 |

## Decisions the lead or the person must take (21 Deviation-needs-decision rows)

1. Spears, battleaxes, warhammers two-handed only (R7.13, R7.15, R7.16, R9.21, R9.23, R9.24, R10.5): accept, or order one-handed movesets.
2. Shields one-handed only (R7.19, R10.9): accept, or order a braced shield grip.
3. Paired daggers take both hands (R7.5).
4. No new grip clips; two-handed grips reuse other movesets (R10.3, R10.4, R10.13).
5. Pilgrim Scepter 90/100 % with no spec row (R13.13).
6. Held conduits lost the flat +20 % (spec-driven rebalance) while item text still promises it (R1.17).
7. Thumb: fist base moved 7 deg against "preserve the base" (R3.14); weapon-grip middle joint left 42-45 deg off hinge (R3.17).
8. Earth and Wind gestures have no school in the catalogue (R6.23, R6.24).
9. Existing Hound crumb trail follows the live path, against "bleeding never gives live coordinates" (R33.6).
10. Heartbeat source (R28.1): the takes are synthesized (HeartbeatForge). Approve downloading a CC0 recording (licence checked on the asset page), or have injury run the local MOSS-SoundEffect install QA found at C:\Users\Titan\MOSS-DUNGEON-Test (R28.5; LICENSES.md wrongly says it is not installed), or accept the synthesized take.
11. Not a Deviation-needs-decision row, but the lead should confirm: the injury edge is an OnGUI DrawTexture overlay, not a local Volume or fullscreen shader pass (R29.5); and the lead listed R21.15 (staff/focus only), R23.1 and R23.11 (procedural skull) as open, while QA records them Deviation-accepted under Decision rule 2 and the section 23 fallback clause.

## Prioritized gap list by owner

Priority 1 = blocks a reported symptom or a required encounter; 2 = spec rule not met; 3 = verification or documentation only.

### lead
1. Take the ten decisions above (and confirm item 11); record each outcome here (Deviation-accepted or a corrective task).
2. P2: expose starting values as Inspector tuning (RD.2): cast buffer, grip table, lean targets are code constants.
3. P2: build-inclusion check for every merged feature (R51C.5) and a warning census (R51C.2).
4. P3: after each batch re-run the preservation set on master: SaveCheck, CampaignCheck, DeathCheck, DayClockCheck, Evasion, Posture, ImpactCheck, ArmoryCheck, WeaponScalingCheck (R1.x Done-unverified rows).
5. P3: add owned-files and dependency columns to the checklist (RT.10); record observed models.
6. P3: final handoff items R51E.1-R51E.8.

### rig (corrective pass)
1. P1: settle the thumb-tip metric with QA (R3.15): RG14 still reports curl -0.18 in Wayfarer/Staff/Dagger grips; produce a joint capture both trials accept.
2. P1: consume CastingContext mainEmpty/offEmpty; pose a free main hand beside an occupied off hand (R3.3, R3.9, R3.10).
3. P2: school gestures (R6.16-R6.26), channel sustain (R6.13), toggle gesture (R6.14), charged-attack tension (R6.5), parry redirection (R6.6), external comparison without VFX (R6.15).
4. P2: free hand reacts to landing and balances attacks (R3.6, R3.7); crouch/slide free hand (R3.12); lean on slopes, landing, crouch, slide, airborne, attacks/blocking (R4.8, R4.10, R4.12); sprint hunch (progress note).
5. P3: commit the "before" captures (R2.2); side/front captures of heavy impact and execution (R5.12); joint-range trial for elbows/knees/spine/neck (R2.6, R2.7); hand alignment during lean (R4.7).

### equipment (corrective pass)
1. P1: two-handed staff visible and gripped in a capture (R8.14, R10.7, R14.18).
2. P2: run the migration so every hand item carries an explicit hand rule and conduit (R7.1, R11.11, R14.25).
3. P2: controller binding for the grip switch (R8.6); per-item stow attachments (R8.11, R14.19).
4. P2: per-conduit tuning beyond power and delivery (mana cost, cast speed, channel efficiency, healing, duration) (R13.14); reach validated against sweeps (R9.10).
5. P2: update item descriptions and tooltips to the Magic Conduit wording (R11.1, R1.17).
6. P3: trials for grip rebinding and chord (R8.3, R8.4), switch while moving (R8.17), switch during execution/stagger/cast (R8.19), no cooldown/stamina/invulnerability gain (R8.21), immutable assets after play (R9.2), Inspector capture (R14.20-R14.22), carry vs operate (R7.26, R7.29).
7. Critical, execution and hyperarmor are now read (CombatExecution.cs:197, HitReaction.cs:98); charge behaviour is still data only (R9.9).

### casting (corrective pass)
1. P2: remove the remaining "Press K to choose a starting kit" label (AbilityCaster.cs:584); `combat.Announce` is now DebugView-only (R18.15).
2. P2: per-action interruption policies for jump, crouch, slide, dodge, guard, melee, hyperarmor; toggle compatibility (R18.4, R18.7).
3. P3: trials for cast while walking/strafing/out of sprint (R18.1, R18.3), corners/moving targets/muzzle (R17.17), buffer cleared on incompatible change (R17.20), scene change cleanup (R17.13, R51B.12), persistent toggle rule (R12.15), melee plus spell from one input (R13.19), runtime casts through seal, mace and scepter (R14.14), self and sustained manifestations (R14.4, R14.6).
4. P3: a muted visual review of slot glyphs, charge arc and refusal mark on monitor 2 (R18.9-R18.13, R18.16); add unlock and manifestation columns to the spell matrix (R51E.4).

### executions (merged 1a84847; 94 rows, 72 Done-verified)
1. P2: katana/curved sword finish (R21.10): give the katana a family or an ExecutionRules unique item override with a quick-draw or fluid rotational cut.
2. P2: nonhumanoid build shape (R21.7) and a low (non-quadruped) target in ExecutionCheck (R21.4, R51B.18); uneven stairs case (R51B.18).
3. P2: IK or root motion in the alignment, or a documented reason (R20.4); record the MatchTarget decision in code or audit (R20.5).
4. P3: result lines for tight-space close-range strike (R20.7), execution hit-stop (R20.14), limb accent (R22.8), skull overshoot/ink (R23.15), fade-near (R23.19); a muted capture of the glow and skull in dungeon light on monitor 2 (R0.2, R0.5, R22.12, R22.13); pipeline cost from a build (R22.16).

### lighting (running; 34 rows)
1. P1: fix the outer to crimson step (`outside` flag switched at once) and pass SuperCheck.Dark seed 11 walking and sprinting (R24.4).
2. P1: stable graph depth with doorway blending, loops, backtracking, overnight growth (R24.6-R24.11); zone table (R24.13-R24.16).
3. P2: volumetrics R25.1-R25.13 with tier fallbacks and exposed parameters; profile on a fixed route.
4. Pre-existing PhaseIIITest.Dark brazier E-hold failure (R24.20).

### injury (merged da7f9b8 + 9ca073d; 118 rows, 70 Done-verified; pass 3 running on R32.8, R30.17, R31.4)
1. P1: heartbeat source (R28.1-R28.12): MOSS-SoundEffect IS installed (C:\Users\Titan\MOSS-DUNGEON-Test, launch "Open MOSS SoundEffect.cmd", earlier output outputs\DUNGEON-Stone-Door.wav); generate with the spec settings (50 steps, 30 s, >= 3 s, CFG 4.0, sigma 5.0, the given prompt), or get the person's go-ahead for a CC0 download. Correct Art/Sound/LICENSES.md line 100.
2. P2: carriage and limp with rig2 (R27.9, R27.11, R27.13-R27.23): shorter steps and a leg-level limp; dagger/sword/greatsword/shield/staff carriage.
3. P2: heavy-hit weapon displacement and recovery step (R26.4); a directional local hit indicator (R26.12).
4. P2: pass 3 rows: dropped pile persistence (R30.17), combined bleeding+injury readability (R31.4), stairs/moving surfaces/water for blood (R32.8).
5. P3: InjuryCheck BPM measurement uses a 3 s window (20 BPM resolution): 115 BPM measured as 100, 130 as 120, within the 20 % tolerance; use a 6 s window or the inter-beat interval (R28.16-R28.18).
6. P3: result lines for breathing (R27.7), no involuntary actions (R27.24), conduit/status recompute on dropping an equipped conduit (R30.19), inventory weight display (R30.15), bleed sources incl. traps, armour and tick rate (R31.5-R31.7, R31.11), scent vs decal freshness (R32.11).

### ecology (not started; 96 rows)
1. P1: corpse rule at Carvable and at reward grant; attribution before death, persists through save/load and simulation; change PhaseIIITest.Kin check 4 and PhaseXEcosystem ~line 149 (R37). Must turn QB19 case 1 to PASS.
2. P1: Hounds follow deposited evidence, not the live path (R33, decision R33.6).
3. P2: species senses and memory (R34), roaming with NavMesh and revalidation after growth (R35), factions with unattended simulations (R36).
4. P2: population and fidelity tiers (R49); replenishment experiment OFF by default with the eight parameters (R50).

### traps (running; 79 rows)
1. P1: tripwires and concealed spike pits in normal Kista generation (QB21 0 of 20 states) without reverting the redesign (R38.3-R38.6).
2. P1: physical states, clues and countermeasures, exact-once damage, escape routes (R39, R40, R41.1-R41.9).
3. P2: traps on monsters without harvest credit (R42); anchors with gizmos, validation and persistence for ambushes (R43, RT.15).

### ambushes (not started; 79 rows)
1. P1: Golden Bait archway through ordinary generation with a documented seed, real bait with one identity, clues, counterplay, persistence (R45).
2. P1: once-per-night danger with a stable night id and reload safety (R47.1-R47.4); preparation budgets with the listed costs (R48).
3. P2: Scavenger roles (R44), overnight tripwire installation and one alternate pattern (R46.2, R46.3), day table (R47.12-R47.16).

### qa (this role)
1. P1: re-run on master a8ba930 and after each merge: RigCheck.Run, HandWall, CastCheck (Baseline, Reliability, Spells, Boundaries), GripCheck, SuperCheck (all modes), SkillsCheck, CombatLab, SaveCheck, CampaignCheck; update this ledger's evidence keys to master runs.
2. P1: SuperCheck additions for each merged batch (executions two-claimant, darkness multi-seed, traps generation and persistence, corpse cases R37.5-R37.10).
3. P2: scripted two-day expedition (R51A.1-R51A.36) as far as automation allows; ownership-boundary checks (R51B.37).
4. P2: performance on a fixed seed and route through BuildPerf builds only, with the real save protected (R51B.38-R51B.40).
5. P3: ten-role status table and final report (RT.20, R51E.6, R51E.7).
