# Super-prompt pass: QA baseline and reproductions (section 51)

Worker: dungeon-qa. Branch `sp/qa` at master `8d8e0ff`. Unity copy `.QAMirror` (Unity 6000.4.1f1, batch mode).
Logs: `C:\Users\Titan\Documents\Dungeon-logs\QBnn.log` (not committed). Date: 2026-12-19.

Command used for every run:

```
powershell -NoProfile -ExecutionPolicy Bypass -File <tree>\Art\Super\sp.ps1 -Tree C:\Users\Titan\Documents\Dungeon\.SP-qa -Mirror C:\Users\Titan\Documents\Dungeon\.QAMirror -Method <Class.Method> -Log QBnn [-Extra ...]
```

Every log also contains one `ArgumentOutOfRangeException` from `UnityEditor.Search.SearchDatabase` (editor search
indexing at start-up). It is the editor's, not the game's, and it does not affect results.

## 1. Baseline on master 8d8e0ff

| Area | Method | Log | Result line | Notes |
| --- | --- | --- | --- | --- |
| Combat / posture | PhaseIIITest.Posture | QB01 | `III results 10 checks, 0 failures` | |
| Combat / evasion | PhaseIIITest.Evasion | QB02 | `III results 50 checks, 0 failures` | |
| Combat lab | CombatLabCheck.Run | QB03 | `COMBAT checks 149, failures 0` | |
| Grips | PhaseIIITest.Grips | QB04 | `III results 27 checks, 0 failures` | `.QAMirror\Art\PhaseIX\Logs` created first |
| Arms | ArmsCheck.Run | QB05 | `X results 21 checks, 0 failures` | |
| Casting | SkillsCheck.Casting | QB06 | `SK results 24 checks, 0 failures` | calls `TryCast` at 30 fps only |
| Skill rules | SkillsCheck.Rules | QB07 | `SK results 67 checks, 0 failures` | |
| Generation | ShapeCheck.Seeds | QB08 | `SEEDS results 15 checks, 0 failures` | 300 seeds, plans only |
| Lighting | MoodCheck.Run `-moodScene kista -shotFolder Logs/QAMood` | QB09 | `MOOD results 16 checks, 0 failures` | Kista seed 11 |
| Traps (fixtures) | PhaseIIITest.Traps | QB10 | `III results 14 checks, 0 failures` | runes/blades/plates, not tripwires or pits |
| Creatures / scent | PhaseIIITest.Hound | QB11 | `III results 1 checks, 0 failures` | |
| Factions / corpse | PhaseIIITest.Kin | QB12 | `III results 11 checks, 0 failures` | asserts a Brute-killed corpse IS carvable (contradicts section 37) |
| Generation, built | PhaseIIITest.Strata | QB13 | `III results 105 checks, 0 failures` | 100 seeds x 3 nights |
| Saves | SaveCheck.Run | QB14 | `SAVE results 22 checks, 0 failures` | editor saves in the mirror only |
| Campaign | CampaignCheck.Run `-destination hollowdeep` | QB15 | `CAMPAIGN results 23 checks, 0 failures` | |
| Darkness / light fixtures | PhaseIIITest.Dark | QB16, QB20 | `III results 11 checks, 1 failures` (both runs) | FAIL `looked at and E held, the hand kindles it` |
| Ecosystem / harvest | PhaseXEcosystem.Run | QB17 | `X results 10 checks, 0 failures` | asserts a monster kill is "carvable for the same spoils as one the player killed" |

Totals: 17 trials, 576 checks, 1 failure. No run exceeded 1.2 minutes; none was skipped.

**Failure that was already there.** `PhaseIIITest.Dark` failed the same check twice in a row (QB16, QB20), so it is
repeatable and not a one-off. Documentation.md section 13 records the whole suite passing at KB205 (2026-12-15), so
this broke after that run (inspection: commits 8215deb..8d8e0ff). The check (PhaseIXDark.cs:158-168) wants
`InteractionHands.Live.Focus` on the cold brazier, and the brazier kindled after E is held for 0.8 s. The test falls
back to `cold.Use(p)`, and every other brazier check passes. So the fault is in the focus/hold interaction path, not
in the brazier. Its owner has not been decided (lead).

**Trials that encode behaviour section 37 now forbids:** PhaseIIITest.Kin check 4 and PhaseXEcosystem.Run line 149.
They will need changing when the corpse rule lands. Their owners must change them; QA does not edit them.

## 2. Reproduction trials (Assets/Editor/SuperCheck.cs, new)

Class `SuperCheck`, modes `Hands`, `Cast`, `Dark`, `Traps`, `Corpse`. Lines start `SUPER PASS` / `SUPER FAIL` /
`SUPER data`, and each run ends with `SUPER results N checks, M failures`. A FAIL means the reported defect or a spec rule
was reproduced. Pictures and CSV files go to `.QAMirror\Logs\SuperCheck` (not committed).

### (c) Cast reliability: CONFIRMED (two defects)

`SuperCheck.Cast`, QB24 and QB26 (both runs gave the same numbers). Scene: CombatLab, unarmed, `arcane_bolt` (Press, castTime 0.35 s,
recovery 0.25, cooldown 1.20 s, 12 mana, FreeHand). The target is a Scavenger with its brain off and 9,000,000 HP, so
nothing hits the caster. Mana is refilled before every press. Each press calls `AbilityCaster.TryCast(0)`, which is
exactly what `AbilityCaster.Update` does on a key-down frame. Legacy `Input.GetKeyDown` cannot be injected in batch
mode, so the key read itself is not covered.

| Frame rate | Press timing | requested | accepted | committed | spawned | hit | billed | interrupted | duplicates |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 30 | when ready | 100 | 100 | 100 | 100 | 100 | 100 | 0 | 0 |
| 60 | when ready | 100 | 100 | **42** | 42 | 42 | 100 | **58** | 0 |
| 120 | when ready | 100 | 100 | **40** | 40 | 40 | 100 | **60** | 0 |
| 144 | when ready | 100 | 100 | 100 | 100 | 100 | 100 | 0 | 0 |
| 30 | up to 150 ms before the cooldown ends | 100 | **20** | 20 | 20 | 20 | 20 | 0 | 0 (refused "Recovering" x80) |
| 60 | up to 150 ms before the cooldown ends | 100 | **11** | 11 | 11 | 11 | 11 | 0 | 0 (refused "Recovering" x89) |

1. **Accepted casts end as "Cast interrupted" with nothing interrupting them, at 60 and 120 fps.** The mana is charged,
   half is refunded, and no bolt is fired. Diagnostic lines (QB26): `combat cast state gone after 0.3500 s (21 frames) while
   the ability still waited to release at +0.35 s; phase Ready` (60 fps; 42 frames at 120 fps).
   Inspection only, not verified: two timers run the same cast. `CombatController` counts `remaining -= Time.deltaTime`
   for the Switching phase (CombatController.cs:491-494), and `AbilityCaster` resolves when `Time.time >= releaseAt`
   (AbilityCaster.cs:75). AbilityCaster runs first (DefaultExecutionOrder -140). On the frame both should expire, a
   float rounding of `Time.time` can leave AbilityCaster one frame short while CombatController ends the phase. Next
   frame `Resolve()` sees `!combat.Casting` and treats the cast as interrupted (AbilityCaster.cs:171-178). Whether it
   happens depends on the frame rate: 30 and 144 fps were clean.
   Owner: dungeon-casting (sections 15 and 17).
2. **No input buffer.** A press made up to 150 ms before the cooldown ends is refused ("Recovering") and lost. Spec 17
   asks for a 120-200 ms buffer. Owner: dungeon-casting.

### (d) Darkness: CONFIRMED

`SuperCheck.Dark`, QB22. Kista seed 11 (14 rooms, no boss). Route: NavMesh path from room 0 to the deepest reachable
room (room 13, band 4), 344.7 m, 21 corners, passing rooms 0(b0) 3(b1) 7(b3) 11(b4) 13(b4). Driven at 1.6 m/s walking
out, then 6 m/s sprinting back, capture 30 fps. `WorldMood.BlendSeconds` was left at its default of 2.2 s.

- At 149.5 m the place changes from `outer` to `crimson`, and **in one frame** ambient sky drops 0.2843 to 0.0682,
  key light 0.637 to 0.076, reflection 1.00 to 0.12, and fog density rises 0.0158 to 0.0285. Rendered mean brightness
  falls 0.193 to 0.106 within 1 m. Sprinting back gives the reverse step (0.0353 to 0.1475 in one frame).
- `gate` to `outer` at 19.1 m blends smoothly (ambient 0.3154 to 0.3148).
- Inspection only: `WorldMood.LateUpdate` blends the mood colours over time, but `Apply(now, OpenSky(place))` switches
  the `outside` flag at once. That flag swaps the underground darkness factor (1 to `WorldMood.Darkness` = 0.24), the
  key-light, fog and reflection multipliers, and the NearSight light (WorldMood.cs:184-187, 218-235). The route also
  goes straight from band 1 (`outer`, open sky) into band 3 (`crimson`), skipping `buried`.
- The other drops in rendered brightness (12 walking, 5 sprinting, all inside `crimson`) come from passing individual
  fires. They are listed in the log, but they are not clearly defects.
- Owner: dungeon-lighting (section 24).

Rows from the half-metre table (`.QAMirror\Logs\SuperCheck\Dark-seed11.csv`):

```
pass,metre,place,outside,ambSky,ambEq,fogDensity,fogLum,keyIntensity,reflection,nearLight,nearRange,nearIntensity,seen
walk,149.0,outer,True,0.2843,0.2551,0.0158,0.3065,0.637,1.00,3.9,10.0,4.91,0.193
walk,149.5,crimson,False,0.0681,0.0611,0.0285,0.0587,0.076,0.12,3.5,10.0,4.39,-1.000
walk,150.0,crimson,False,0.0678,0.0607,0.0287,0.0583,0.076,0.12,3.1,10.0,4.55,0.106
```

### (e) Traps in generation: CONFIRMED (none generated)

`SuperCheck.Traps`, QB21. DungeonScene, seeds 1-10 via `Kista.Seed` + `DungeonGenerationDirector.RegenerateDungeon()`,
counted on day 1 and again after `KistaWorld.Grow()` (day 2).

- Tripwires 0, spike floors 0, pits 0 in all 20 dungeon states, and no object named tripwire/spike/falsefloor.
- Present: rune traps 1-4 per run, swing blades 0-3, pressure plates 0-1. Example: `TRAPS seed 4 day 1: 20 rooms;
  tripwires 0, spike floors 0, pits 0; rune traps 3, swing blades 1, pressure plates 0`.
- Inspection only: the prototype tripwire, spike and pit builders (`CreateTripwireTrap`, `CreateSpikeTrap` and
  `CreatePitTrap` in DungeonGenerationDirector.cs) are reached only through `BuildPropsAndTraps` on the legacy path.
  When a destination with a biome kit is active, `GenerateDungeonInternal` builds `KistaWorld` and returns at line 229
  before that call. `DungeonFixtures` (the Kista path) places runes, blades, plates, chests and caches only.
- Owner: dungeon-traps (sections 38-40).

### (f) Corpse rule: CONFIRMED (untouched monster kill is harvestable)

`SuperCheck.Corpse`, QB19. CombatLab: a Brute and a Scavenger (24 HP) behind a wall, Random seed 11, as in
PhaseIIITest.Kin. The carve is done through the real interaction (`Carvable.Begin(player)`, then hold until it finishes).

| Case | Player damage | Killed by | CanCarve | Items dropped | Harvest | Spec 37 | Verdict |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Untouched Scavenger, Brute kills it | 0 | Brute's own strikes | True | 3 | Scavenger Ear x1, Crude Fang x2, Tattered Hide x1 | ineligible | **FAIL** |
| Player hits it for 3, then the Brute kills it | 3 | Brute's own strikes | True | 2 | Scavenger Ear x1, Tattered Hide x1 | eligible | PASS |

Inspection only: `Carvable` (Begin, Update, HarvestItems) has no attribution check at all. Every dead monster is
carvable. The trap-kill and environment-kill cases are not covered yet. Owner: dungeon-ecology (section 37).

### (b) Thumb distal bend: REPRODUCED IN NUMBERS, PICTURES INCONCLUSIVE

`SuperCheck.Hands`, QB25 and QB27. The palm side of each hand is taken from the curled index, middle and ring fingers in
the fist pose. Finger curl magnitude was 1.02, and it agreed with the knuckle cross product at +0.85. `curl` is how far
the distal thumb tip has moved toward the palm side compared with its bind-relative direction (+ = flexed, - = bent
back). The rig has no thumb-tip bone, so the tip direction is the distal bone carrying the chain axis (bind IP angle 0).

| Pose | Left IP / curl | Right IP / curl |
| --- | --- | --- |
| Fist (unarmed guard) | 62.6 deg / **-0.75** | 62.6 deg / **-0.75** |
| Open (unarmed idle) | 62.5 deg / **-0.75** | 62.6 deg / **-0.75** |
| Wayfarer, Staff, Dagger grip (rest and guard; right hand holds) | 34.8 deg / +0.42 | 69.3 deg / +0.02 |
| Ward on the left, right hand empty | 26.0 deg / +0.17 | 62.6 deg / -0.75 (QB27); 3.5 deg / +0.00 (QB25) |

- In both unarmed poses, both thumbs have the same distal rotation, 62 degrees off bind, toward the back of the hand.
  The fist and the open hand do not differ, so a fixed procedural thumb pose is likely (inspection hint:
  LiveCharacterAnimation.cs:187 `CoverDigit(...ThumbIntermediate...)`).
- In the weapon grip the right thumb's IP joint bends 69 degrees, almost entirely sideways (curl +0.02). That is
  neither flexed nor bent back.
- I looked at the close-up pictures (`Thumb00..04-*.png`). They are hard to read at this framing. The open-hand
  left close-up shows torn or spiky finger geometry. They neither confirm nor rule out the defect. Owner: dungeon-rig
  (section 3).

### (a) Left hand with one-handed weapons and an empty off hand: NOT REPRODUCED (rest, guard, light strike)

`SuperCheck.Hands`, QB27. 14 one-handed weapons found (Loadout + Armory). 10 were tested: Apprentice Staff, Iron
Broadsword, Iron Mace, Iron Sabre, Iron Shortsword, Iron Sword, Pilgrim's Scepter, Mace, Staff, Wayfarer. Not tested:
Iron Katana, Longsword, Rapier, Scimitar, which the test character lacks the STR/DEX for (`Inventory.MeetsNeeds`).

- For every tested weapon, `CastingContext.HandsOf` reports `free O`. In third person the left wrist sits about
  (-0.10, +0.86, +0.34) m in the body frame, 0.33 m clear of the torso. It moves 0.6-0.9 cm per second with breathing,
  so it is not frozen. Switching from the Greatsword returns it to within 0.5-1.3 cm of its fresh pose, so nothing
  stale is carried over. Bone scale is unchanged, and the skin and first-person arms renderers are on.
- First person, level gaze: the left wrist is in view (viewport 0.18, 0.18) for every weapon, and on 17-25 of 17-25
  frames of a light strike. I looked at `Hands-Wayfarer-first.png`: the left hand is visible at the lower left as a
  loose fist. `Hands-Wayfarer-third.png` (from behind) shows the left hand in front of the body.
- Observation: the first-person left wrist sits at exactly the same viewport point (0.180, 0.180, depth 0.360) for
  every weapon. Those are FirstPersonViewModel's clamp limits (FirstPersonViewModel.cs:130-134), so its place comes
  from the clamp, not the body.
- Not covered: walking, running, after a grip switch, inside the dungeon, other FOVs. The defect may live there.

## 3. Rerun commands

```
sp.ps1 ... -Method SuperCheck.Cast   -Log QBnn [-Extra '-superSpell','fireball','-superPresses','100']
sp.ps1 ... -Method SuperCheck.Dark   -Log QBnn [-Extra '-superSeed','11']
sp.ps1 ... -Method SuperCheck.Traps  -Log QBnn
sp.ps1 ... -Method SuperCheck.Corpse -Log QBnn
sp.ps1 ... -Method SuperCheck.Hands  -Log QBnn [-Extra '-superWeapons','Wayfarer,Mace']
```

Not run in this batch: performance captures (BuildPerf needs a build, and the exe is never run on a real save),
multiplayer (on hold), and the section 51A two-day expedition.

## 4. Regression set and trial upkeep (2026-12-19, branch sp/qa on master 4c68211)

Regression set (rerun after each merged batch; muted batch runs in the QA copy):

| Trial | Latest | Log | Notes |
|---|---|---|---|
| AmbushCheck.Run | 56/0 | QC107 | added (ambushes merged at f5f807b) |
| AmbushCheck.Seeds | 1/0 | QC108 | added |
| SuperCheck.Hands | 90/0 | QC109 | was 78/4: the scratch character now earns and allocates the Strength/Dexterity every one-handed weapon needs (log line "test character: STR 5 DEX 6; needs unmet: none"), so ArmoryIronKatana/Longsword/Rapier/Scimitar are covered |
| SuperCheck.Traps | 2/0 | QC113 | was 2/2 after traps merged: the trial counted only the old DungeonTrap types; it now also counts section 39 Tripwire and SpikePit mechanisms (30 tripwires, 20 pits over seeds 1-10, day 1). Finding (e) is fixed on master |
| GuardWarningCheck.Run | 11/0 x5 | QC102-QC106 | seeds 1068993312 and 1437423671 (the two failing runs EX21, EX65) now pass; see below |
| DayClockCheck.Run | 30/1, 30/0 | QC111, QC112 | flaky by seed (unseeded world): one run fails "at dawn, with no recovery", another "before 7 PM nothing prowls" (cap depends on the expedition's modifiers), another passes. Owner of DayClock/NightProwlers: seed the trial or assert the cap through `NightProwlers.Cap` with the live modifiers |

GuardWarningCheck intermittent (lead request): reproduced deterministically with `-guardSeed` (new trial argument):
both seeds gave "GUARD note: Hound state Pursue, target PlayerHumanoid, 4.0 m away" with the Hound still on its
spawn point after 70 s (QC88, QC89: 11/3 each). The spawn spot passed a NavMesh raycast but the Hound could not move
off it (Free() blocked; on seed 1437423671 the spot was 0.48 m above the player's floor). Trial fix only: a spawn spot
now needs the same floor height (0.25 m), a complete NavMesh path and no physics hit at 0.35/0.9/1.4 m along the line;
and a watchdog moves a Hound that has wound up nothing and not left its spot after 6 s to the next open spot (logged as
"GUARD note: Hound stuck ..."). Seed 1068993312 still needed one move (QC90 log), which suggests a creature-motion
issue at that spot: inspection only, not diagnosed further; the creature owner may want the spot from QC88's note.

Frame-count waits: see Art/QA/FRAME_WAITS.md, section "Applied" (43 trials converted, before/after QC01-QC77).

## 5. QA pass 2: standing failures cleared (2026-12-19, branch sp/qa2 on master 9db8638)

**Runner: `-AudioMuted`** (Art/Super/sp.ps1). The copy keeps its audio device on (m_DisableAudio 0) and Unity gets
`-mute`. QuietLaunch's BeforeSceneLoad hook does run in editor play mode (the log shows "QuietLaunch: -mute,
AudioListener.volume 0"). The new editor script QuietPlay (Assets/Editor/QuietPlay.cs) keeps the editor master mute on
and pins AudioListener.volume to 0 every editor tick in play mode. It logs "QUIET AudioListener.volume == 0 (...)" at the
start of each play session, and the runner prints a WARNING if that line is missing. Runs without the switch still
disable audio, as before. **SettingsCheck.Run and BossAudit.Run need `-AudioMuted`.** Without it their mixer check and
cue check cannot pass. With it: SettingsCheck 26/0 (QC123, QC169) and BossAudit 22/0 (QC124, QC170), each with the
QUIET line, and no trial change was needed.

**DayClockCheck flip:** two separate trial faults. The cap logic is correct: `NightProwlers.Cap` already multiplies by
the live modifiers.
- Prowler-cap check: it asserted the plain caps (2 and 4). Seed 167600692 rolls The Long Night (night danger 1.8, caps 4
  and 7), which failed QC44. It now asserts the caps times the live night danger and names the modifiers.
- Dawn check: at the test rate of 120 the new dawn ran on by about a game hour per real second. One hitch frame after
  the night's growth moved the clock past 6:12 (QC05, QC111, seed 1832310723). The trial now sets the rate back to 1 the
  moment the player is carried out.
- Seed 212 (the new default, `-clockSeed N`): Forsaken's discovery line overwrote the "dark" warning before the check
  read it. The trial now watches for the dark warning throughout the wait.
Result: 30/0 on seeds 212, 167600692, 1832310723 (QC125, QC121, QC122) and again in QC165.

**PhaseXVertical lift timeouts: production fix in MineLift.** A diagnostic note on timeouts (old code, QC127) showed
"position 0.289 target 0 moving True ... under the cage: Cage, Hound(Clone)[monster]". A Hound idling in the shaft
stopped the sinking cage (never crush). After 3 s blocked, the lift "returned to the floor", which was the direction it
was already going, so it hung mid-shaft for good. A blocked lift now goes back to the landing it left. The trial now
clears creatures from the shaft before the ride checks, and adds a check of its own: a Hound under the cage stops it
0.36 of the way down and it returns to the top with the rider on the deck. Result: 15/0 (QC128, QC166). On master the
seed-27 layout changed and no longer put a Hound there (QC126 14/0), which is why the failure seemed to vanish.

**Stranded creature (GuardWarningCheck seed 1068993312): production fix in MonsterBrain.Free.** The note (QC129):
the body cast hit "Cube (BoxCollider, d 0.000, top +0.46 m)". The Hound had spawned into a low box the NavMesh does not
know about. A cast that starts inside a collider cannot tell which way is out, so every direction read as a wall. A
step that leads out of such an overlap (judged from the collider's closest point, or its centre for a non-convex
mesh) is now allowed, and a step deeper still is not. Seed 1068993312 now engages from the first spot with no watchdog
move (QC134 11/0). PhaseXEcosystem went 10/1 -> 10/0 ("walks off toward it" failed before, QC133/QC138). EcologyCheck.Lab
50/0, EcologyCheck.World 30/0 and PhaseIIITest.Hound 1/0 are unchanged.

**Full regression (QC140-QC170, master 9db8638 + these fixes): 31 trials, 923 checks, 5 failures.**

| Trial | Log | Result |
|---|---|---|
| PhaseIIITest.Posture / Evasion | QC140 / QC141 | 10/0, 50/0 |
| CombatLabCheck.Run | QC142 | `COMBAT checks 149, failures 0` |
| PhaseIIITest.Grips | QC143 | 27/0 |
| ArmsCheck.Run | QC144 | 21/0 |
| SkillsCheck.Casting / Rules | QC145 / QC146 | 24/0, 67/0 |
| ShapeCheck.Seeds | QC147 | 15/0 |
| MoodCheck.Run -moodScene kista | QC148 | 16/0 |
| PhaseIIITest.Traps / Hound / Kin / Strata | QC149-QC152 | 14/0, 1/0, 11/0, 105/0 |
| SaveCheck.Run | QC153 | 22/0 |
| CampaignCheck.Run -destination hollowdeep | QC154 | 23/0 |
| PhaseIIITest.Dark | QC155 | **11/1** "looked at and E held, the hand kindles it" (standing since QB16; owner undecided) |
| PhaseXEcosystem.Run | QC156 | 10/0 |
| AmbushCheck.Run / Seeds | QC157 / QC158 | 56/0, 1/0 |
| SuperCheck.Hands / Traps / Cast / Corpse | QC159 / QC160 / QC161 / QC163 | 90/0, 2/0, 7/0, 2/0 |
| SuperCheck.Dark | QC162 | **5/4**: one-frame ambient steps and sudden darkening on the walk and the sprint (sp/lighting not merged) |
| GuardWarningCheck.Run | QC164 | 11/0 |
| DayClockCheck.Run | QC165 | 30/0 |
| PhaseXVertical.Run | QC166 | 15/0 |
| EcologyCheck.Lab / World | QC167 / QC168 | 50/0, 30/0 |
| SettingsCheck.Run, BossAudit.Run (`-AudioMuted`) | QC169 / QC170 | 26/0, 22/0 |

## 6. QA pass 3: ledger re-audit (2026-12-19, branch sp/qa3 on master d5b1c13, then b8484f7, ecology on 604e5fd)

Scope: every REQUIREMENTS_LEDGER.md row of ecology (33-37, 49-50), traps (passes 1-3, 38-43), ambushes (44-48, including
sp/ambushes2 merged as b8484f7), rig (passes 4-8, 2-6), equipment 4 (7-14), injury 4 (26-32) and executions 2 (19-23),
plus the cross-section rows those owners hold. Each open row was read against its audit and set from a result line of a
QA rerun below (or left open with the gap named). Counts were recomputed by script.

The person then gave a standing order, relayed by the lead: no accepted deviations and no "not applicable"; missing
content gets built; only multiplayer stays on hold. So the ledger no longer uses Deviation-accepted,
Deviation-needs-decision or Out of scope. The 45 + 1 + 4 such rows were reopened with what must be built, or promoted
where the content now exists (the new conduits, QC190 `GRIP results 66 checks, 0 failures`). The three multiplayer rows
are On hold. The heartbeat rows R28.1-R28.3, R28.12 and R0.8 are Done-verified on the person's audition and approval.
R28.22 stays Partial because of the overlap failure below. No other audio has been heard by the person.

Result: **717 of 970 rows not on hold are Done-verified (74 %)**. The rest are 78 Done-unverified, 86 Partial,
89 Not started and 3 On hold. Before the order, 743 of 969 were counted closed (77 %), with Deviation-accepted rows
included.

Open rows by owner: lead 47, rig 21, equipment 27, casting 19, executions 12, lighting 34, injury 13, ecology 11,
traps 13, ambushes 12, qa 47.

The corrective-pass input is in the ledger under three headings: "New content that must be built", "Prioritized gap list
by owner", and every row not Done-verified, generated from the status column.

All runs batch mode through Art/Super/sp.ps1 in .PhaseXTest, hidden; audio disabled unless marked muted (`-AudioMuted`:
audio device on, `QUIET AudioListener.volume == 0` logged). Logs in Documents/Dungeon-logs.

| Trial | Log | Result line |
|---|---|---|
| EcologyCheck.Lab | QC171 | `ECO results 50 checks, 0 failures` |
| EcologyCheck.World | QC172 / QC210 / QC211 | `ECO results 30 checks, 1 failures` / `30 checks, 1 failures` / `30 checks, 0 failures` |
| PhaseXEcosystem.Run | QC173 / QC212 | `X results 12 checks, 4 failures` / `X results 10 checks, 0 failures` |
| PhaseIIITest.Hound | QC174 | `III results 1 checks, 0 failures` |
| SuperCheck.Corpse / Traps | QC175 / QC183 | `SUPER results 2 checks, 0 failures` (both) |
| TrapCheck.Run / Seeds / Mechanisms | QC176 / QC177 / QC178 | `TRAP results 49 checks, 0 failures` / `8 checks, 0 failures` / `41 checks, 0 failures` |
| TrapVariantCheck.Run / Kinds / Seeds | QC179 / QC180 / QC181 | `TRAPV results 113 checks, 0 failures` / `89 checks, 0 failures` / `16 checks, 0 failures` |
| TrapVariantCheck.Avoid | QC182 / QC213 / QC214 | `TRAPV results 7 checks, 2 failures` / `7 checks, 0 failures` / `7 checks, 0 failures` |
| AmbushCheck.Run / Seeds (before b8484f7) | QC184 / QC185 | `AMBUSH results 56 checks, 0 failures` / `1 checks, 0 failures` |
| AmbushCheck.Run / Seeds (master b8484f7) | QC208 / QC209 | `AMBUSH results 73 checks, 0 failures` / `AMBUSH results 2 checks, 0 failures` |
| InjuryCheck.Run, muted | QC186 / QC216 | `INJURY results 91 checks, 1 failures` (both: "no two beats overlapped (1)") |
| InjuryCheck.Run, audio disabled | QC215 | `INJURY results 91 checks, 0 failures` |
| EvidenceCheck.Run | QC187 | `EVIDENCE results 28 checks, 0 failures` |
| ExecutionCheck.Run | QC188 | `EXEC results 56 checks, 0 failures` |
| PhaseIIITest.Posture | QC189 | `III results 10 checks, 0 failures` |
| GripCheck.Run / BraceCheck.Run | QC190 / QC191 | `GRIP results 66 checks, 0 failures` / `BRACE results 22 checks, 0 failures` |
| RigCheck.Run | QC192 | `RIG results 229 checks, 0 failures` |
| RigCheck stages alone: More, Clips, Two, Feet, Props, Stride, Late, Hands, View, Energy | QC193-QC200, QC202, QC203 | 41/0, 6/0, 8/0, 7/0, 4/0, 3/0, 17/0, 93/0, 9/0, 8/0 |
| RigCheck.Lean alone | QC201 | `RIG results 72 checks, 1 failures` |
| SuperCheck.Hands / PhaseIIITest.Grips | QC204 / QC205 | `SUPER results 90 checks, 0 failures` / `III results 27 checks, 0 failures` |
| HandWall.Run / SkullForge.Run | QC206 / QC207 | `WALL results 70530 checks, 0 failures` / `SKULL results 5 checks, 0 failures` |
| EcologyCheck.Lab / World x2 (master 604e5fd, after sp/ecology2) | QC217 / QC218 / QC219 | `ECO results 50 checks, 0 failures` / `30 checks, 0 failures` / `30 checks, 0 failures` |
| PhaseXEcosystem.Run x2 (604e5fd) | QC220 / QC221 | `X results 10 checks, 1 failures` ("and walks off toward it (39.8 m left to walk of 39.1)") / `X results 10 checks, 0 failures` |
| EcologyCheck.More / Paths / Days (604e5fd) | QC222 / QC223 / QC224 | `ECO results 22 checks, 0 failures` / `6 checks, 0 failures` / `6 checks, 0 failures` |

Failures and what they are (precise reports for the owners, through the lead):

1. **injury, Heartbeat overlap (new, P1).** InjuryCheck fails "no two beats overlapped (1)" whenever the audio device is
   live (QC186, QC216, both muted through `-AudioMuted`), and passes with audio disabled (QC215). `Heartbeat.cs:128` counts
   an overlap only while the other AudioSource `isPlaying` with time left, which never holds when audio is disabled, so
   every earlier pass (IJ33, injury 4, QC215) could not have seen one. The check sits right after the pause/resume step
   (InjuryCheck.cs:513-521), so the overlap is most likely a beat scheduled on resume over the paused take (inspection,
   not traced). Repro: `sp.ps1 -Method InjuryCheck.Run -AudioMuted`.
2. **ecology, EcologyCheck.World simple-tier travel (P1).** 30/1 in QC172 and QC210, 30/0 in QC211 (and in QC168 on
   pass 2): "far from every player it still travels room to room, corner to corner along the mesh (15 simple steps,
   longest 0.16 m, arrived in r11)" / "(8 simple steps, longest 0.14 m, arrived in r11)". It did move, step and arrive, so
   the failing term is `h1.Tier==SimTier.Simple` or unchanged health at arrival (EcologyCheckWorld.cs:280). In the failing
   runs the unattended phase also differs (QC172: feuds 12, declined 0, spared 4; QC168: feuds 5, declined 170). Rerun
   with `-Method EcologyCheck.World`; adding the tier and health to the message would name the term. After sp/ecology2
   (master 604e5fd, which changed the World trial's region clearing) it passed twice (QC218, QC219): watch, not open.
3. **ecology, PhaseXEcosystem Deepcrawler drop (intermittent).** QC173 12/4: "kill timed out", "carve timed out", "and
   killed", "the kill is left where it fell ... (section 37)" after "a Scavenger wandering under its perch is dropped on
   (1 drops)"; QC212 10/0. Fixed by ecology2 900a784 (a predator follows blooded prey to its full leash); on 604e5fd QC221
   10/0 and QC220 10/1 on another row, "and walks off toward it (39.8 m left to walk of 39.1)", which ECOLOGY_AUDIT 10 lists as
   still intermittent with no cause established.
4. **traps, TrapVariantCheck.Avoid run alone (intermittent).** QC182 7/2: "covering r1.pit, the Scavenger group takes it
   over: its floor becomes area "Trap Scavenger" on the rebaked mesh" and "a Scavenger plans round its own pit (5.9 m, not
   over the cover) while a Hound, unaware, plans straight over it (5.9 m)" (background rebuilds 8, against 32 in QC179
   where the stage passed); QC213 and QC214 7/0. The area check likely reads the mesh before the background rebake that
   carries the new area has finished.
5. **rig, lean at 30 fps.** RigCheck.Lean alone, QC201 72/1: "the lean is the same at 30 and 120 frames a second (16.65
   against 18.13 degrees ...)". Across QC192, QC201 and EC97Rig the 30 fps sprint lean reads 17.05-17.23 and 16.65 against
   18.0-18.1 at 120 fps: a steady shortfall of 0.9-1.5 degrees against the 1 degree tolerance, so the pass inside
   RigCheck.Run is marginal, not a fix.

Captures looked at by QA this pass: Art/Super/Rig/pass3/School_Fire_Front.png and School_Divine_Front.png (both gather
frames hold the free hand at the chest; differences are small, so R6.16-R6.26 stay Partial); Dungeon-logs/AM-captures/
am_hider_on_beam_from_room.png (Scavenger seated on the beam, legs hanging) and am_foot_from_passage.png (two feet show under
the beam from the passage). Not looked at: every other capture cited by owners.

Ambushes after the b8484f7 merge: the 67 rows written "Done" were checked against QC208/QC209 and promoted to Done-verified
where the rerun's lines hold; R44.1 (no loot guard), R44.6 (wounded Retreat), R45.14 (interrupt the drop), R46.9 (light
reveal) are Partial; R47.16 Done-unverified (day 5 accepted 0 changes); R46.4/6/10/11/12 Deviation-accepted pending the
lead's confirmation (R46.3 met three times).

PhaseIIITest.Dark brazier E-hold: left with lighting as instructed (not rerun this pass; QC155 11/1 in pass 2).

Unverified: network play (on hold), anything audible (the person's listening pass), build-only measurements (R22.16,
R49.9), the two-day expedition by a person. The test copy's AudioManager.asset was set back to `m_DisableAudio: 1` after
the muted runs.
