# DUNGEON | Phase VIII+ documentation and evidence

Written 2026-12-15 for Master item 171. Every number here comes from a trial run named beside it; trials run in
Play Mode or Edit Mode in a mirror of the project, driven by script. **Nothing in this document was verified by a
person playing the game.** Where something was judged from still pictures, or not checked at all, it says so.

How to rerun a trial: `Art/PhaseX/x-mirror.ps1 sync`, then `Art/PhaseX/x-mirror.ps1 run <Class.Method> <LogName>`.
The log lands in `Art/PhaseX/Logs/<LogName>.log` and ends with a line such as `III results 105 checks, 0 failures`.

## 1. Created and modified files

Version control starts at commit 2bdf7c7 (2026-12-14, milestones 14 to 19); milestones 1 to 13 were made before the
repository existed and are recorded in `Art/PhaseVIII/Evidence.md` and the `M01` to `M09` archives beside it.
From that commit to this one: 2206 files changed. By folder: 1576 added under `Assets/Resources` (models, sounds,
definitions), 142 scripts added and 49 changed under `Assets/Scripts`, 136 editor tools and trials added and 9 changed
under `Assets/Editor`, the rest evidence and source art under `Art/`. The exact list: `git diff --name-status 2bdf7c7^ HEAD`.

## 2. Technical architecture

| Area | Where | Notes |
| --- | --- | --- |
| Dungeon plan | `KistaPlan.cs` | Pure data from a seed: rooms, doors, passages, bands, throne. `Extend` adds one night. `ValidLayout` checks it. |
| Room types | `KistaRooms.cs` | Catalogue of 40 types; `Room.form` names one. Floor plan plus furniture per type. |
| Dungeon building | `KistaWorld.cs`, `KistaArchitecture.cs` | Builds rooms and curved passages from the stone kit, bakes the NavMesh, checks every room is reachable, places dens and loot. |
| Combat | `CombatController.cs`, `PlayerAttack.cs`, `CombatTuning.cs` | Stamina, posture, guard, dodge, feint, clash, hyperarmor, weak points, durability. |
| Abilities | `AbilityDefinition.cs`, `AbilityCaster.cs`, `CharacterSkills.cs`, `SkillsPanel.cs` | 20 abilities, costs, cooldowns, requirements, slots, shards, the K menu. |
| Progression | `CharacterSkills.cs` (CharacterProgress), `CharacterStats.cs` | Attribute points from campaigns, allocation, respecialization, saving. |
| Boss | `KistaSovereign.cs`, `KistaUnbound.cs`, `BossDirector.cs` | Phase I moves, the awakening, Phase II director and hazards. |
| Creatures | `MonsterBrain.cs` and the Phase IX scripts | Senses, temper, kin, pressure, dens. Owned by the Phase IX work. |
| Sound | `AudioCuePlayer.cs` | Pooled voices, buses, room reflections decided by where the source stands. |
| Day and night | `DayClock.cs` and the camp scripts | Days start at 6 am; from 7 pm creatures appear outside in small numbers. |
| Multiplayer | `DungeonParty.cs` | Host and guests. **On hold** since 2026-12-15 at the owner's request; not maintained since. |

## 3. Controls

Read from the live bindings (`SkillsPanel.ControlRows`); the K menu shows the same table and lets ability keys be rebound.

| Action | Default |
| --- | --- |
| Move / look | W A S D / mouse |
| Sprint | Left Shift |
| Crouch (slide while sprinting) | Left Ctrl |
| Jump | Space |
| Attack (hold to charge) | Left mouse |
| Attack direction | Move the mouse as you attack (or the modifier keys, if switched on) |
| Guard (perfect guard on the hit) | Right mouse |
| Dodge | Left Alt |
| Feint (during a wind-up) | Q |
| Finishing strike | X |
| Draw / sheathe weapon | Q |
| Abilities | 1 2 3 4 |
| Pick up | F |
| Use, carve, open (hold for doors) | E |
| Drop last item | G |
| Inventory | I |
| Skills & Magic, character, controls | K |
| Party | F2 |

## 4. Multiplayer hosting and joining

At camp press F2. "Host Game" starts a session; a guest types the host's address and presses "Join Game".
Hosting and joining are only offered at camp. Multiplayer is on hold: the last two-process rehearsal that passed is
recorded in the checklist under item 146, and nothing since has been tested with two players.

## 5. Character presets

Chosen once at the Muster Roll in camp. All three start at 10 in every attribute, 100 health and 100 mana.
(SkillsCheck.Presets 50/0, SkillsCheck.StartingGear 29/0.)

| Preset | Starting gear | Starting ability | Gear bonus |
| --- | --- | --- | --- |
| Knight | Wayfarer (sword), Ward (shield), Knight's Hauberk | Shield Bash (martial) | none: gear never changes martial power |
| Mage | Apprentice's Staff, Apprentice's Robe | Arcane Bolt (arcane) | x1.30 to arcane abilities |
| Priest | Pilgrim's Mace, Holy Symbol, Pilgrim's Vestments | Healing Light (divine) | x1.40 to divine abilities |

A preset is a starting point, not a class: any character can learn any ability (a Mage with Shield Bash and
Healing Light is tested). Each preset beats a Scavenger alone with its starting kit in the trial.

## 6. Skill library

Full list with costs and cooldowns: `Art/PhaseVIII/SKILLS_AND_MAGIC.md`. Twenty abilities: six martial (stamina),
seven arcane and seven divine (mana). Three are starting abilities; the other seventeen are bought at the
Spellwright's Lectern or learned from Skill Shards found in the dungeon and redeemed at the guild. What an ability
needs in the hands: Shield Bash a shield, weapon abilities a drawn weapon, spells a free or casting hand.
(SkillsCheck: Rules 65/0, Library 76/0, Casting 24/0, Guild 12/0, Dungeon 6/0.)

## 7. Combat balance configuration

- Combat rules and key bindings: `CombatTuning` (a ScriptableObject read through `CombatTuning.Live`).
- Ability numbers: the table in `AbilityDefinition.cs`.
- Attribute curves (diminishing returns, caps): `CharacterStats.cs`; five points per completed campaign, 150 gold to redistribute.
- Boss timings: `Resources/Kista/Regent.asset` and `BossDirector` options in `KistaUnbound.cs`.
- Generation: `Resources/Kista/Strata.asset` (rooms per night, boss chance per depth band).

All numbers are first-pass. None has been tuned from play.

## 8. Dungeon generation statistics

ShapeCheck.Seeds (300 seeds, three nights each, plans only; run KB196, 15/0):

- 300 of 300 build and pass validation; the same seed always gives the same dungeon; a new night never moves an old room.
- 6841 of 7866 rooms (87%) stand off the square grid; 6233 of 7864 passages (79%) curve.
- 300 different outlines among 300 dungeons; the deepest room lies anywhere across 179 degrees of bearing from the gate.
- 193 of 300 dungeons hold a loop.
- All 40 room types turn up; the commonest (Gallery) is 7.6% of rooms; a three-day dungeon holds 15.3 different types,
  3.8 rooms with a second storey and 7.5 with a sunken or raised floor on average.

PhaseVIIIValidate.Generation (400 seeds; run KB195, 22/0): 400 distinct first-day layouts; stairs descend in 400 of 400;
every expedition spans 8 m or more of height; depth bands never fall along the route.

PhaseIIITest.Strata (100 seeds built in full over three nights; run KB194, 105/0): every room of all 300 dungeon states
reachable both ways, 0 overlaps, 0 bad routes (`Evidence/Worlds.csv`); 21.3 rooms on average.

## 9. Overnight expansion

Generation trial: every night adds rooms; no existing room moves, turns or changes; a placed throne stays where it is;
a defeated boss stays defeated. RetestCheck 15/0 (run KB198): the edge of the explored dungeon is a sealed stone door,
the dungeon grows while the party sleeps (15 to 21 rooms in the trial), the old door opens and a new one closes the new edge.
A failed night is rolled back whole (PhaseIIITest, "failed night rolled back").

## 10. Boss generation

Generation trial, 400 expeditions of three nights (`Evidence/Probability.csv`): the throne appeared on night 1, 2 or 3
in 92, 154 and 77 expeditions and not at all in 77. Observed placement rate when offered, by depth band: 0.105 in band 2
(configured 0.05, 19 offers), 0.163 in band 3 (0.15), 0.266 in band 4 (0.30), 0.517 in band 5 (0.50); all within sampling
error. Never in the entrance or outer ruins, never more than one, blue light only with a placed boss.
A forced throne found room in 60 of 60 dungeons.

## 11. Pictures

| What | Where |
| --- | --- |
| All 40 room types, two views each | `Evidence/RoomTypes1.jpg` to `RoomTypes4.jpg` |
| Six dungeon plans side by side, curved stair and slope, dungeon from above | `Evidence/ShapeSixDungeons.png`, `ShapeCurvedStair.png`, `ShapeCurvedSlope.png`, `ShapeFromAbove.png` |
| Camp | `Evidence/ArtCampOverview.png`, `ArtCampStations.png`, `ArtCampYard.png` |
| Interface | `Evidence/HudCamp.png`, `HudCombat.png`, `HudDusk.png` |
| Casting poses and effects | `Evidence/CastReady.png`, `CastRelease.png`, `VfxMoment.png`, `VfxStanding.png`, `VfxStandingLate.png` |
| Attack contact sheets (unarmed and sword) | `Art/PhaseVII/Review/*.png`, `Art/PhaseVIII/RushViews`, `ContextViews`, `EvasionViews`, `ClashViews` |
| Hand anatomy | `Art/PhaseVII/Review/Palms.png`, `HandChecks.txt` |
| Boss contact sheets | made by `PhaseIIITest.BossSheet` (25/0) into the mirror's `Logs` folder; every Phase I and II move and the awakening from six views |
| Before-and-after character pictures | not gathered into one place; the Phase VII and Phase X folders hold the stages |

Gameplay recordings: none. The trials run without a display that could be recorded, and nobody has played a session to record.

## 12. Audio

678 clips under `Assets/Resources/Resonance`, all 48 kHz mono 16-bit, all synthesised by this project's own scripts
(`Art/PhaseVIII/audio.py`, `arms_audio.py`, `signals_audio.py`, `sovereign_audio.py`). No recorded or third-party audio
is used, so there is nothing to license. Quality report: `Art/PhaseVIII/SoundQuality.txt` (no clipped samples, no clicks,
every one of the 100 keys the code asks for has a clip). The only third-party package in the project is Unity's
Starter Assets (Unity Companion License, `Assets/StarterAssets/license.txt`).

## 13. Test results at this commit

| Trial | Result |
| --- | --- |
| ShapeCheck.Seeds / ShapeCheck.Run | 15/0, 13/0 |
| PhaseVIIIValidate.Generation | 22/0 |
| PhaseIIITest.Strata / Tour | 105/0, 30/0 |
| PhaseIIITest.Sovereign / Unbound / BossSheet | 82/0, 91/0, 25/0 |
| BossAudit / RetestCheck / TorchCheck / DayClockCheck | 22/0, 15/0, 9/0, 30/0 |
| SkillsCheck Rules / Library / Casting / Guild / Camp / Dungeon | 65/0, 76/0, 24/0, 12/0, 10/0, 6/0 |
| SkillsCheck CampStations / StartingGear / Presets / Campaign | 45/0, 29/0, 50/0, 15/0 |
| PhaseIXField Pressure / Events / Lay / Gloom / Lurk / Dens | 10/0, 11/0, 12/0, 10/0, 3/0, 2/0 |

| Full combat and creature suite, run KB205 (2026-12-15) | 61 trials, all pass: 59 PhaseIIITest and check trials with 981 checks and 0 failures (proof, rush, reserves, defence lab, arenas, volumes, elevation, expedition, sound, angles, balance, beasts, bounds, clash, finish, context, evasion, commit, grips, guards, heights, meet, wear, moves, posture, lengths, starting arms, kit, reach, kin, roam, fixtures, traps, dark, status, arms, gear, variants, mimics, director, lights, scavenge, senses, temper, guard warning, hunt target, prowl, arms, animation audit), CombatLabCheck 147/0, DungeonMotionCheck (8186 live knee samples, none inverted) |

Not run in this pass: multiplayer trials (on hold) and the Phase X mine trials (their own worker's; last passed before the room types went in).


Two trials are known to fail once and pass when run again: `PhaseIXField.Lay` after any change to the generator
(it compares with its own previous run), and one sound check in `RetestCheck` (the same cue asked for twice within
0.05 s is dropped by design). The Phase X mine trials were last run before the 40 room types went in; the mine keeps
its own rooms and was not touched by them.

## 14. Performance

Measured: a plan for three nights takes about 16 ms (300 plans in 4.8 s); building a night's rooms, baking the NavMesh
and checking reachability takes 208 ms on average and 548 ms at worst (300 builds, `Evidence/Worlds.csv`).
Not measured: frame rate, CPU and GPU frame time, memory. The trials run in batch mode, which says nothing useful
about them; they need a built player on the target machine.

## 15. Known limitations

- Nothing has been hand-played. Feel, pacing, difficulty and every balance number are untested by a person.
- Animation, casting poses and effects are judged from stills, not in motion.
- The 40 room types are built from one small stone kit, so some differ by layout more than by new props.
  They apply to the Kista ruin only; the mine has its own modules.
- The "natural cavern" in the ruin is a rock chamber with cut-off corners, not a free-form cave.
- The boss introduction, phase change and death are staged in the world with sound and light; there are no camera cuts.
- Multiplayer is on hold; items 141, 145, 146 and 163 are open and the netcode has not been exercised since.
- About four in five full expeditions meet the King by night 3; whether that is too often is an open question for the owner.

## 16. Outstanding blockers

- A person at the keyboard is needed for milestone 23 (manual gameplay and animation validation) and for frame-rate figures.
- Multiplayer items wait on the owner lifting the hold.
