# Ecology audit: sections 33-37, 49 and 50

Owner: dungeon-ecology, branch `sp/ecology`. Trial: `Assets/Editor/EcologyCheck.cs` and `EcologyCheckWorld.cs`
(`EcologyCheck.Lab`, `EcologyCheck.World`, `EcologyCheck.Asset`). Result lines are in section 9.
Network play is unverified (multiplayer is on hold); everything here runs on the single authority and guests do nothing.

## 1. Root causes found

| Area | What was wrong | Where |
|---|---|---|
| Corpse rule (37) | `Carvable` had no attribution check and `Health.TakeDamage` carried no source, so every corpse was carvable (QB19: an untouched Scavenger killed by a Brute gave 3 items). | `Carvable.cs`, `Health.cs` |
| Scent (33) | `MonsterHound.Crumb/Scent` stored the quarry's own position every 0.4 s and walked those points 2.5 s behind: live coordinates, bleeding or not (commit c8f6c90). | `MonsterHound.cs` |
| Senses (34) | Perception numbers lived only on each `MonsterDefinition`; no species table, no smell, no per-species interest in kinds of stimulus, no confidence or search time as data. | `MonsterSenses.cs` |
| Roaming (35) | One `Origin` per creature, patrol radius about 3 m, leash 26 m. A creature changed room only when the director drew it toward the party or overnight. | `MonsterBrain.cs`, `MonsterKin.cs` |
| Factions (36) | Five relations (no fearful, no opportunistic) and nothing bounding a fight: no threat test, no retreat, no cooldown, no casualty limit. | `MonsterKin.cs` |
| Population (49, 50) | No record of who is alive, no fidelity tiers, no regional figures, no replenishment switch. Night arrivals were unbounded by any population target. | new |

## 2. Design

### Damage attribution and the corpse rule (37)

- `Health.Dealer` is the ambient dealer of the damage being applied. `Health.ReceiveHit` sets it to `CombatImpact.source`
  for the whole blow; status ticks set it to the status owner; a bare `TakeDamage` has no dealer (the environment).
- `Health.Lost(body, amount, dealer)` fires inside `TakeDamage` after health is reduced and **before** `Die()`, with the
  amount actually lost. A miss, a full block or an invulnerable frame loses nothing and raises nothing.
- `KillCredit` listens. `KillCredit.Owner(dealer)` is the player's own body or anything under it, or anything carrying
  `PlayerOwned` (summons, projectiles, placed things). Creatures, hazards and traps have no owner; while
  `TrapDamage.Current` is set the blow is never a player's, whoever tripped the trap (the traps worker's
  `TrapDamage.PlayerCredit` is always false: the two agree).
- `HarvestRight` (one per body) holds `life`, `playerDamage`, `otherDamage`, `firstBy`, `lastBy`, `playerKill`, `granted`.
  `Eligible` is `playerDamage > 0`: no minimum. Healing does not reduce it. `NewLife()` clears it when the body is revived
  after a death or a pooled body is re-enabled after a death.
- `StatusEffects`: a harmful status remembers who put it there (`StatusBearer.Owner` ambient, else the striker of the last
  second); each tick is dealt in that owner's name. `StatusZone.owner` does the same for a zone.
- Enforcement, twice: `Carvable.CanCarve` and `Carvable.Begin` refuse a body that is not entitled (the interaction), and the
  grant re-reads `HarvestRight` (eligible and not already granted) immediately before laying items, then marks it granted.
  A second request during or after a carve is refused.
- Persistence: the right lives on the body in the scene, and a copy (`playerDamage`, `harvested`) is on the creature's
  `ActorRecord`. Creatures are not written to disk in the middle of an expedition (existing save design: a load rebuilds the
  dungeon from the plan), so there is no save field to add; tier changes never touch it (trial below).
- Quota credit: `GuildContracts` already credited only player-struck kills; unchanged.

### Scent tracking (33)

The crumb trail is gone (lead decision on R33.6). A tracker now works only from `ScentLedger` records laid by the injury
system:

1. `Smell()` (no quarry): every `smellEvery` seconds it asks the ledger for deposits within the species' `smell` range,
   takes the strongest walkable one above its `scentFloor`, and walks to that record's position (bay: tracking sign).
2. At the deposit it sniffs (`sniffSeconds`), then `Fresher()` asks the ledger for a newer deposit of the **same bleeder**
   within `hop` metres that it can walk to, and goes there. Older to fresher only; one owner per trail, so a crossing
   trail is not taken.
3. No fresher deposit: it casts about within `castRadius` of the last one while `Confidence` falls by the species'
   `confidenceLoss` per second, then gives up (`TrailsLost`) and leaves that bleeder alone for `boredSeconds`.
4. Sight or hearing takes over at any point: a seen quarry ends the trail; a sound louder than the species' scent
   preference pulls it off.
5. With a quarry that has gone out of view, `Scent()` uses only the quarry's instance id to ask the ledger for that
   owner's deposits. No `Transform` of the quarry is read anywhere in `MonsterHound.cs`.
6. `packSearch`: packmates in call range adopt the trail. Species without `tracks` (the Scavenger) go to one deposit and
   look, but do not follow.

`MonsterBrain.TrailGoal(brain, goal, recordId)` reports every place a tracker decides to walk to; the trial uses it to
prove each goal is a record's own position or a cast point round the last record.

### Species senses and memory (34)

`EcologyTuning` (ScriptableObject, `Assets/Resources/Ecology/EcologyTuning.asset`; code defaults if the asset is missing)
holds one `SenseRow` per tribe. The spec's example species mapped to the project's:

| Spec | Project tribe | Row |
|---|---|---|
| Hollow Hound | Hound | smell 14 m, tracks, pack search, hearing 1.7 (asset), roams 3 rooms in a pack, pursuit x1.8 |
| Skeleton | Brute | basic sight and hearing, smell 0, no roaming |
| Scavenger | Scavenger | sight 15 m, smell 3.5 m without following, seeks allies within 45 m, roams 2 rooms |
| Spider | Deepcrawler | tremor sense (asset `groundSense`), no scent |
| Undead knight | Sentinel (and the Brute on its ground) | guarded post, returns after pursuit, no roaming |
| Blind predator | Burrower | sight 2.2 m, scent 9 m with tracking, tremor 2.6 |
| (others) | Crystalback, Mimic, Colossus | stationary or guardian rows, no roaming |

Per row: sight, hearing and vibration multipliers (all 1 today so nothing is rebalanced; the definitions already differ),
hearing threshold, smell range, tracks, scent floor, scent preference, curiosity, confidence loss, search seconds, pack
search, roam rooms, roam interval, pack roam, pursuit multiplier, seek-allies range and an interest weight for each of
the eight stimulus classes (blood, footsteps, combat, equipment, magic, traps, impact, voice; `EcologyTuning.ClassOf`
maps every `NoiseKind`). Hearing already respected distance, walls and doors (`Stimulus`); the row scales it.
Last known position, suspicion and search already existed per creature (`MonsterSenses`); the row now supplies
confidence loss and search time, and a creature that loses contact searches there and gives up (trial).
Unused today: `SenseRow.switching` (target switching is still the existing `Appeal` scoring).

### Roaming (35)

- `RoomGraph`: the generated plan as a graph (rooms, joins, bands, sizes), rebuilt when the plan grows.
- `MonsterRoam.Roam()`: an idle creature whose species roams picks a neighbouring room within `roamRooms` joins of its
  first den (its territory), weighted toward rooms nobody keeps, takes its own corner of it, and goes there through
  `Resettle`, which demands a **complete** NavMesh path. It walks; nothing is ever placed. It rests on arrival before
  thinking of moving again. A pack moves under one leader. A creature that makes no progress for 3 s settles where it is.
- Territorial and guardian species (`roamRooms` 0), bosses and everything with a quarry do not roam. The leash is now
  `leash x pursuit` per species (Hounds chase further, nobody chases across the map).
- A hurt, fleeing Scavenger makes for living kin within `seekAllies` metres (`SeekAllies`/`Rallying`).
- Overnight: `PopulationLedger.Night` re-checks every survivor's way to its den on the new mesh; a den that can no longer
  be reached is given up for the place the creature stands (`Strand`).

### Factions and bounded conflict (36)

Relations: allied, neutral, territorial, hostile, predator, prey, fearful, opportunistic (old serialized numbers kept).
New default rules: Scavenger opportunistic toward Burrower; Scavenger and Burrower fearful of the Crystalback.
Hostile is supported and unused by default. Bounds (`EcologyTuning.conflict`):

- threat and group size: a side does not start a fight when its strength (health of its kind within `sideRange`) is under
  `threatRatio` of the other's (its own ground is the exception: a territorial creature defends it whatever the odds, and
  home range is the limit there); an opportunist waits until the rival is under `opportunity` of its health;
- retreat: brought under `yieldAt` of its health by a rival, it breaks off and runs; the winner lets it go (`Spared`);
- pursuit limit: nobody follows a squabble beyond `pursuitShare` of its leash from its den;
- cooldown after a retreat, a sparing or a kill (not after a kill on its own ground) and a spacing between new fights anywhere;
- a day's casualty budget per dungeon (`casualtyShare` of the initial population, at least `casualtyFloor`): once it is
  spent no new fight starts and predators let prey go;
- no fights at the simple tier (far from every player).

Nothing in these rules reads a player's inventory, health or route.

### Fidelity tiers and records (49)

`PopulationLedger` keeps an `ActorRecord` per creature (id, tribe, group, band, room, den, health, player damage, dead,
killed by a creature, harvested, addition, unique) and a `RegionRecord` per depth band. Tier by distance to the nearest
**player** (never the camera): Full under 40 m, Reduced to 80 m (perception scans at a third of the rate), Simple beyond
(scans at a sixth, walks its migration corner to corner along the NavMesh path, no quarrels), Abstract for a den that has
not been sent yet (a count in `Pending`). A creature away from its den, beside a shut door or beside another that is on the
move behaves in full whatever the distance. A blow, a quarry, a trail or a carried thing puts a creature back to Full at
once and for `linger` seconds. Changing tier changes nothing but the pace: same object, same health, same record.

### Replenishment experiment (50)

Off by default (`EcologyTuning.replenish.enabled`). Evaluated every `evaluateEvery` seconds whether on or off (the verdict
is recorded either way so the two can be compared). When on, per region: at target, day budget spent, cooling down,
recently cleared or no room under the cap all mean nothing is sent; otherwise one group of `groupMin`-`groupMax`
ordinary biome residents is placed as a den at an entrance (the last room, an Ossuary or Den, or a room with a way that
changes level) that is at least `playerDistance` from every player, in nobody's line of sight, away from the caravan,
not holding an encounter, with clear floor and a complete NavMesh path to the gate. Never a leader, a boss, a unique or
a respawning den. There are no per-room timers. Night arrivals (`DungeonPressure`) are capped by
`PopulationLedger.NightRoom` so new spawns, arrivals and reinforcements share one account.

Starting values (all Inspector fields on the asset): evaluate 75 s; region cooldown 600 s; group 1-3; player distance
38 m; cleared protection 300 s; day budget 25% of the region's initial population; living cap 105% of the day's target;
night targets 100/110/120/130%.

## 3. Older trials changed, with the reason

| Trial | Old expectation | New expectation | Reason |
|---|---|---|---|
| `PhaseIIITest.Kin` check 4 (`PhaseIXKin.cs`) | the corpse of a Scavenger killed by a Brute "can be carved exactly as if a player had killed it" | the corpse stays (`Ready`) but `CanCarve` is false | section 37: no player hurt it in that life |
| `PhaseXEcosystem.Run` (Deepcrawler kill) | "carvable for the same spoils as one the player killed" | left where it fell, gives no harvest | section 37 |
| `PhaseIIITest.Hound` (`HoundCheck.cs`) | an unwounded hidden player is followed by stored positions | the player in the trial bleeds; the Hound follows the blood | section 33 / R33.6: evidence, never the quarry's path |

## 4. Where to tune

`Assets/Resources/Ecology/EcologyTuning.asset`: `senses` (one row per tribe), tracking (`smellEvery`, `sniffSeconds`, `hop`,
`castRadius`, `signEvery`, `boredSeconds`), `conflict`, `tiers`, `replenish`. Relations: `KinTuning`.

## 5. Measurements

Filled from the runs quoted in section 9 (seed 11, day 1, Hollowdeep plan of 14 rooms).

- Scent: 25 records over 26 m of bleeding; a bandaged player adds 0 over 28 m more. The Hound worked the trail and gave it
  up in 19.5 s, 2.6 m from the last deposit, never nearer than 24.6 m to the player.
- Unattended, everything awake at full fidelity for 180 s with nobody there, two runs. Run A: 18 alive at the start, 18 at every 30 s
  sample; 11 fights begun, 7 declined, 2 retreats, 3 let go, 0 deaths (budget 2); 165 room moves. Run B: 12 alive, 11 from
  30 s to 180 s; 6 fights begun, 135 declined, 2 retreats, 2 let go, 1 death to a creature (budget 1); 122 room moves.
  The two runs used the same seed but counted a different initial population (13 and 7): the census is taken 4 s after
  every den is woken and not every den has sent by then. The trial shortens the roam interval (Hounds 5 s, Scavengers 12 s).
- Replenishment off, 30 simulated minutes after the player cleared most of a region: the region stayed at 3 of 4.
  On, 60 minutes: 'recently cleared' for the first 5 minutes, one group of 1 at 5.0 minutes, 610 m from the player, then
  'day budget spent'; the region never passed its cap.
- Night: applied once under `<expedition>:<day>`; rooms 14 to 19; 15 routes re-checked, 0 stranded; arrivals held back by
  the target: 1.

Not measured: a multi-day expedition played by a person (empty or crowded over days), Profiler/Memory Profiler captures.

## 6. API for the ambushes worker

- Groups: `PopulationLedger.Groups()` returns `GroupRecord` (`id` = the den, `name`, `tribe`, `band`, `room`, `living`, `dead`, `pending`, `members`, `Alive`);
  `PopulationLedger.GroupAlive(id)`; `PopulationLedger.Of(brain)` returns the `ActorRecord` (its `group`);
  `PopulationLedger.Survivors(tribe)`.
- Role hooks: `PopulationLedger.Reserve(brain, by)` (false if another squad holds it), `Release(brain, by)`, `ReservedBy(brain)`: one reservation per actor,
  kept on the record through tier changes.
- Night: `PopulationLedger.NightId(world)` ("<expedition>:<day>"), `Applied(id)`, `Night(world)` (true only the first
  time for an id), `NightApplied` event with `NightReport` (id, day, survivors, pending, dead, killedByPlayers,
  killedByCreatures, groupsAlive, groupsGone, revalidated, stranded), `LastNight`.
- Population: `Initial`, `Living`, `Pending`, `Dead`, `Region(band)`, `Regions`, `Target(initial, day)`,
  `NightRoom(world)` (how many more the night may add), `Census(now)`, `Summary()`.
- Spawning something of your own: mark the den `HuntSpawner.addition = true` so it is counted as an addition, and ask
  `NightRoom` first.

## 7. Known gaps

- A fire zone lit by a player's spell with no direct hit, and bleeding from a thief's placed trap, are not credited to the
  player: the callers do not say who owns them (change requests to casting and to the thief tools owner).
- The set of applied night ids is in memory only; it is rebuilt per play session. Persisting it belongs with the night
  preparation save (section 47).
- `Mimic.Die` spills what it swallowed whatever the attribution (that is the player's own property, not a harvest).
- Dev console and rehearsal kills that call `TakeDamage` directly are unattributed, so those corpses are not carvable.
- Hostile relation and `SenseRow.switching` exist as data but nothing uses them by default.
- Jobs/Burst: not used; nothing measured calls for them.

## 8. Unverified

Network play (guests), Profiler/Timeline/Memory Profiler/Frame Debugger captures (R49.9), a person playing several days.

## 9. Runs (batch mode, muted, `Art/Super/sp.ps1`, logs in `Documents/Dungeon-logs`)

Final state of the branch unless marked otherwise.

| Trial | Log | Result line |
|---|---|---|
| EcologyCheck.Asset | EC03 | `ECO results 1 checks, 0 failures` |
| EcologyCheck.Lab | EC6EcologyCheckLab | `ECO results 50 checks, 0 failures` |
| EcologyCheck.World | EC6EcologyCheckWorld | `ECO results 30 checks, 0 failures` |
| SuperCheck.Corpse | EC6SuperCheckCorpse | `SUPER results 2 checks, 0 failures` |
| PhaseIIITest.Hound | EC6PhaseIIITestHound | `III results 1 checks, 0 failures` |
| PhaseIIITest.Kin | EC6PhaseIIITestKin | `III results 11 checks, 0 failures` |
| PhaseXEcosystem.Run | EC51 | `X results 10 checks, 0 failures` |
| CampaignCheck.Run -destination hollowdeep | EC53 | `CAMPAIGN results 23 checks, 0 failures` |
| PhaseIIITest.Status | EC6PhaseIIITestStatus | `III results 11 checks, 0 failures` |
| PhaseIIITest.Rage | EC6PhaseIIITestRage | `III results 8 checks, 0 failures` |
| ExecutionCheck.Run | EC6ExecutionCheckRun | `EXEC results 45 checks, 0 failures` |
| PhaseIIITest.Roam | EC44 (before the last two small roam edits) | `III results 9 checks, 0 failures` |
| PhaseIIITest.Director | EC45 (same) | `III results 7 checks, 0 failures` |
| PhaseIXField.Pressure | EC46 (same) | `IXF results 10 checks, 0 failures` |
| PhaseIIITest.Strata | EC25 (before the roam, kin and tier fixes of the last hour) | `III results 105 checks, 0 failures` |
| PhaseIIITest.Senses | EC26 (same) | `III results 9 checks, 0 failures` |
| PhaseIIITest.Scavenge | EC27 (same) | `III results 7 checks, 0 failures` |
| PhaseIIITest.Temper | EC28 (same) | `III results 10 checks, 0 failures` |
| TrapCheck.Run | EC32 (same) | `TRAP results 49 checks, 0 failures` |
| InjuryCheck.Run | EC33 (same) | `INJURY results 74 checks, 0 failures` |
| SaveCheck.Run | EC34 (same) | `SAVE results 22 checks, 0 failures` |

Failures met on the way and what they were:

- `PhaseIIITest.Kin` 11/2 (EC23): the new threat test and post-kill rest stopped a Brute defending its own ground. Fixed:
  territorial defence is exempt from both.
- `PhaseXEcosystem.Run` 10/1 (EC31, EC41): a Crystalback far from every player stood still at the simple tier and blocked
  the loser's way to its new seam. Fixed: a creature beside one that is on the move, or away from its den, behaves in full.
- `CampaignCheck.Run` 23/1 (EC52) "known expedition modifiers can be inspected (0: )": `ExpeditionModifiers.Offered` rolls
  from a fresh Guid and can roll none. Not touched by this branch; the next run (EC53) passed. Reported to the lead.
- `CampaignCheck.Run` 22/3 (EC47): the `-destination` flag was mangled by my own nested PowerShell call; not a game fault.

## 10. Pass 2 (branch `sp/ecology2`)

### Decisions carried out
- **Player-placed tools are the player's damage.** `ThiefTools` keeps who scattered each caltrop patch (`setters`, parallel to `traps`) and applies the bleed inside a `StatusBearer.Owner` scope, so the bleed's damage is credited to that player through `Health.Lost`. Dungeon traps are unchanged: `TrapDamage.Current` still blanks the owner.
- **Player-lit zones are the player's.** `StatusZone.Kindle(at, reach, by)` sets `owner` on every oil zone it lights; the flame wall sets `zone.owner`. All four call sites in `AbilityAdvanced.cs` / `AbilityCaster.cs` pass the caster. Oil lit by nobody (a torch falling, a creature) stays unowned and gives no right.
- **Summons and missiles needed no mark.** By inspection and by trial: `WraithAlly` strikes through `AbilityCaster.WraithStrike` -> `Hurt` with the caster as the `CombatImpact` source, and `Arrow` carries `owner` (the archer) as its source. `PlayerOwned.Mark` remains for anything later that is neither parented to nor sourced from the player; nothing in the project needs it today.
- **`ExpeditionModifiers.Offered()` never returns an empty offer.** It rerolls (at most 24 times) while the roll is empty. `Roll` itself is untouched, so an expedition begun without the table still gets 0, 1 or 2. Consequence: an expedition begun at the table no longer has the old chance of no modifier at all. This was the source of the intermittent CampaignCheck failure (the trial inspects the offered list).

### What changed in behaviour
| Area | Change | Where to tune |
|---|---|---|
| Scent (33.7, 34.2) | A deposit with stone or a shut door between it and the nose counts at `scentThroughWalls` (0.4) of its strength; a trail that runs under a shut door is followed to the door, worried at, and dropped (Hounds cannot work a latch). With the door open the same trail is followed through. | `EcologyTuning.scentThroughWalls` |
| Evidence (33, 36.3) | A trail that ends in a used dressing cuts the Hound's confidence to 40 %: it gives up sooner than where a trail merely ends. `MonsterBrain.DressingsFound` counts them. | in code (`MonsterHound`), one constant |
| Interruption (33.7) | A Hound struck while on a trail turns on the striker; the trail is dropped for the fight. (Existing behaviour, now with a trial.) | |
| Target choice (34.11) | The species row's `switching` multiplies `fickle`. Scavenger 1.2 is now live: Scavengers change quarry a little more readily than before. | `SenseRow.switching` |
| Appeal (34.12) | A creature weighs what shows: the injury band (`InjuryState`) and bleeding, not the health number. Gold and pack never entered and still do not. | `MonsterDefinition.preyOnWounded` |
| Perception budget (34.3, 49.10) | First scan staggered by instance id over the 0.14 s period; scent queries paced by the fidelity tier like sight scans. | `tiers.reducedPace`, `tiers.simplePace`, `smellEvery` |
| Losses (36.3) | A side that is not a predator and not defending ground, and whose strength has fallen under `threatRatio * lossShare` of the other side's, gives the fight up and runs (`MonsterBrain.Outmatched`). | `conflict.lossShare` (0.5) |
| Census (50) | `PopulationLedger.Initial` is a fixed baseline: each den counts once, when first seen, at its full size. It no longer depends on when the first census happened or on how many dens had already sent. | |

### The 7-against-13 initial count
Root cause: not the census. `NoviceGrace.Active` (read from the save in the test copy) leaves every other den empty on a new character's first day, so the same seed produced 7 creatures with grace and 13 without. The world trials (World, Paths, Days, Perf) now switch `NoviceGrace.Enabled` and `EarlyRamp` off in the harness before the scene loads, and the census baseline no longer moves. Seed 11 is 13 on every run since.

### R37.13: attribution through simulation changes and save/load
- Simulation changes: the right lives on `HarvestRight` on the body, so a tier change, a den move or a roam does not touch it (EcologyCheck.Lab row "through five tier changes: ... player damage 11 kept on body and record").
- Save/load: **there is no mid-expedition creature save in this project.** Saves hold the character, the inventory and the expedition plan; living and dead creatures are rebuilt from the plan when a dungeon is entered. A corpse therefore never crosses a save boundary, and there is nothing to persist. If creature state is ever saved, `HarvestRight.playerDamage/otherDamage/first/life` are the four fields to write. Documented, not tested.

### R49.1: where initial populations come from (inspection)
`KistaWorld` (around line 306) puts one den at the centre of every ordinary room (not the gate, lit camp rooms, azure or boss rooms). The species comes from the biome's `residents` by rank: the first three rooms take the lightest, deep even-numbered rooms (depth over 0.68) the heaviest, the rest the middle one. `CreatureVariants.Pick` then chooses the variant and leader from depth, expedition day and darkness. `NoviceGrace` thins the first day (every other den empty, no heaviest rank) and ramps days two and three. An expedition modifier (`creatures` over 1) can add a second den. **Not inputs today:** room size, corridors, habitat tags, party size, a threat budget. The population is one den a room whatever the room. The census reads the result; it does not decide it. R49.1 is therefore met for biome, depth, rooms and day, and not for the rest; changing it is a spawning decision for the lead (KistaWorld is not mine).

### Measurements (pass 2)
Perception, 24 creatures, 30 frames a second (EC64More):
| Tier | sight scans / creature / s | scent queries / creature / s | most scans in one frame |
|---|---|---|---|
| Full | 6.00 | 3.95 | 9 of 24 |
| Reduced | 2.27 | 1.38 | 9 |
| Simple | 1.13 | 0.00 | 9 |

Frame cost, 60 creatures (28 Hounds, 23 Scavengers, 9 Brutes, one kind to a room) in the generated dungeon, seed 11 (EC67Perf). **Indicative only: editor in batch mode, no rendering, not a build.**
| | mean ms | median | p95 | GC KB / frame | per creature over empty |
|---|---|---|---|---|---|
| no creatures | 1.02 | 0.97 | 1.34 | 5.6 | |
| all Full | 3.26 | 3.12 | 4.66 | 19.0 | 37 us, 228 B |
| all Reduced | 3.02 | 2.85 | 4.30 | 12.9 | 33 us, 124 B |
| all Simple | 2.40 | 2.31 | 3.13 | 11.3 | 23 us, 96 B |
| as the game runs them (1 Full, 59 Simple) | 2.90 | 2.73 | 4.31 | 10.8 | |

The hot path is **not allocation-free**. By inspection the largest share is `MonsterBrain.Scan` calling `FindObjectsByType<PlayerAttack>` on every scan (an array each time) and `Calm` copying the anger keys; both predate this work. Scans scale with the tier (12.0, 4.6, 2.3 a frame for 60 creatures), and so do the bytes. A cached list of living players would remove most of it; it is left alone here because the lookup is shared with the party code that is on hold.

Days without a player nearby, seed 11, the player killing whole rooms a quarter of the way into each day, ledger clock x10 (EC66Days off, EC67DaysOn). The game has three days, so two nights is every night there is.
| | day 1 | night | day 2 | night | day 3 |
|---|---|---|---|---|---|
| rooms | 14 | | 19 | | 24 |
| initial (baseline) | 13 | | 16 | | 21 |
| off: start / killed / end | 13 / 5 / 8 (62 %) | 8 survive, 3 in dens | 12 / 6 / 6 (38 %) | 6 survive, 5 in dens | 13 / 5 / 8 (38 %) |
| on: start / killed / end | 13 / 4 / 11 (85 %) | 11 survive, 3 in dens | 17 / 7 / 11 (69 %) | 11 survive, 5 in dens | 20 / 5 / 17 (81 %) |
| on: reinforcements | 2 | | 1 | | 2 (9 creatures over the run) |

Reading: with replenishment off and a player who empties two or three rooms a day, the dungeon thins to about two fifths of its baseline by day 2 and holds there, because each night's extension brings new dens. It does not empty and never crowds (fullest room 3). With it on, it holds between 69 % and 85 %, the fullest room 4, nothing above the cap. Deaths to other creatures were 0 on every day in both runs: with nobody near, everything is at the simple tier and factions do not make war. Rooms the player emptied were rarely re-held the same day by walking alone (1 of 8 off, 1 of 7 on): natural redistribution is slow against a four-minute day, and the night is what refills. That is the argument for leaving the experiment off by default and letting the night do the work; turning it on is a difficulty choice, not a repair.

### Trials added (pass 2)
`EcologyCheck.More` (lab, 20 checks): real wraith strike, real arrow, player-lit oil burn with no direct hit, unowned oil, caltrops; shut door and open door on a trail; blow interruption; dressing evidence; scent and wall; sound against door and stone; stimulus gives a place, kin noise ignored; sight and wall; perception budget and stagger; switching; appeal from visible state; guard returns to post; wounded Scavenger seeks kin; losses change the plan.
`EcologyCheck.Paths` (generated dungeon, 6): joins on the mesh; a 6 m change of level walked with no frame off the mesh; a shut door (Hound stops, Scavenger works the latch); a barrier the mesh does not know (stall, settle, no jump); the gate room never taken as a den.
`EcologyCheck.Days` (6, `-ecoRepl on|off`, `-ecoDays`, `-ecoDaySeconds`, `-ecoKill`), `EcologyCheck.Perf` (3, `-ecoN`).

Note on the wraith row: the cast through `AbilityCaster.CastFor` is refused in the lab (no conduit in hand), so the trial falls back to `WraithAlly.Make` with the real caster and the real ability, and the strike itself goes through the real `WraithStrike`. The cast-to-summon step is not what the row tests.

### Alert hook for ambushes
`public bool MonsterBrain.Alert(Transform target, Vector3 seenAt)` (in `MonsterSenses.cs`); `public int Alerts`.
The creature takes `target`'s `Health` for its quarry as if it had glimpsed it at `seenAt`: `Target` is set, `last = seenAt`, its memory clock starts, it enters `HuntState.Alert`, and from there the ordinary pursuit carries it on its own feet. It is given no sight (`Seen` stays false) and does not call its kin. If its own senses do not pick the quarry up before `MonsterDefinition.memory` runs out it loses it and returns or searches like any other. Returns false and changes nothing when it is dead, on a guest's machine, mid-blow, flinching or staggered, when the target has no living `Health`, or when it already has a different living quarry. Calling it again for the same quarry only refreshes the place and the memory. Trial (EcologyCheck.More): a Brute 18 m off and facing away is told, walks 18.0 m -> 12.3 m toward the place (longest step 0.13 m), never sees the intruder, and drops the quarry 4.0 s later (its memory is 4.0 s); told with the intruder still 9 m behind it, it turns, sees for itself, and fights.

### Unattended deaths to the ruins (after traps pass 2 was merged)
Report from the lead: EcologyCheck.World 30/1 on merged master, "8 of 12 alive", 3 deaths not to creatures.
- **Cause.** Roaming creatures walking the passages into the new traps. With per-cause logging and wariness off (`-ecoGrace forced -ecoWary off`, the same thinned first-day dungeon the lead's copy produced): EC76WorldOff "creature 1, other 2" (a Scavenger and a Hound, both on the road near r3, dealer none) and EC80WorldOff "creature 1, trap:axe (after) 1 ... (p2.axe)"; an earlier run had "trap:tripwire 1 (p2.wire)". The "other" deaths were creatures a trap had already struck that died afterwards with `TrapDamage.Current` no longer set (a fall or what the trap left on them); they are now logged as `trap:<kind> (after)`. Killers seen: the swinging axe and the tripwire in passage 2.
- **Logging.** `ActorRecord.cause` ("player", "creature", "trap:<kind>", "trap:<kind> (after)", "other") and `diedIn` (room, on the road or not, state). World prints `DEATHS by cause`.
- **Bound 1: the daily budget.** Deaths to a trap (at the blow or after it) of a creature no player had hurt (`PopulationLedger.OtherDeaths`) spend the same daily budget as feud deaths: `CasualtiesLeft` is `feudDeaths + otherDeaths < CasualtyCap`. Once it is spent no feud starts and nothing sets out to roam until the night. The trap still kills whatever walks into it; what stops is the walking.
- **Bound 2: roamers know some traps.** `MonsterBrain.KnowsTrap(t)`: a live trap its own kind set (`TrapMechanism.Knows`), any within `EcologyTuning.homeGround` (45 m) of its first den, or one that has struck one of its kind this expedition (`TrapDamage.Struck`, per tribe). When choosing where to roam, a route that passes within `trapBerth` (2.5 m) of a known trap is refused (`RoutesRefused`). Pursuit, investigation and flight are untouched: a creature chasing a player still runs into traps, and so does one roaming far from home into a trap none of its kind has met.
- **Result** on the thinned dungeon (12 living, cap 1): EC75WorldG 11 of 12, EC80WorldG1 30/0 with 15 routes refused and no death to the ruins. The 75 % floor is unchanged.
- **Switch for comparison:** `MonsterBrain.TrapWary` (static, on in the game); harness `-ecoWary off`, `-ecoGrace forced`.
- **For traps pass 3:** roam routes are planned in `MonsterRoam.cs` (`TrapOnWay`, and `Resettle` in `MonsterKin.cs`) with `NavMesh.AllAreas`. When the Trap area cost exists these two calls should use it; `KnowsTrap` can then feed which tiles a group knows. No trap file was edited.

### TrapPaths in the brain's planning (after traps pass 3 was merged)
- Every `NavMesh.CalculatePath(..., NavMesh.AllAreas, ...)` a brain makes now goes through `TrapPaths.Path(this, a, b, path)`: `MonsterBrain.Go`, the far-tier road and the roam route check in `MonsterRoam.cs`, the Hound's scent path in `MonsterHound.cs`, and `Resettle` in `MonsterKin.cs`. A creature therefore plans round the floor of traps its own tribe laid (area "Trap <tribe>", cost `TrapTuning.knownTrapCost`).
- The area cost only covers a tribe's own traps. Traps of the ruins that a creature knows because they lie on its home ground, or because one of its kind was struck, are kept clear of by the roam route check (`KnowsTrap`, `TrapOnWay`), which refuses the route instead of costing it.
- `TrapMechanism.Knows(m)` narrowed: its own tribe's traps never catch it; home-ground traps are safe only while `MonsterBrain.AtAWalk` (no quarry, not tracking, not pursuing or fleeing, not flinching, staggered or being knocked about). A resident chasing a player through its own room can now be caught by the room's trap.

### Late additions
- **World, replenishment rows.** On the thinned first-day dungeon the region began above its target (5 of 4) because strays and the trial's extra Hounds had wandered into it, and the old step killed 70 % of the den-born only. The trial now clears the region to two under its target, choosing victims the way the census counts a region (a den's own on its home books, a stray where it stands). The assertions are unchanged.
- **ColliderStrip.** The four placeholder colliders I hold are now removed with `ColliderStrip.Strip` (disabled at once, then destroyed): falling rock and wraith body in `AbilityAdvanced.cs`, caltrop pieces in `ThiefTools.cs`, the zone disc in `StatusEffects.cs`.
- **A hunter and wounded prey.** PhaseXEcosystem failed intermittently ("kill timed out": the Deepcrawler let its Scavenger go at about 10 m), on master as well as here. Cause: the squabble pursuit limit (`conflict.pursuitShare` of the leash) applied to a predator whose prey had already been bitten and was running. A predator whose prey is under half its health now follows to its full leash (`MonsterKin.Bounded`, `blooded`). Four runs after the change: 10/0 each.
- **Still intermittent, not resolved:** PhaseXEcosystem "and walks off toward it (65.3 m left to walk of 65.0)" was seen once in eight runs (EC97X2): the beaten Crystalback had not started for a seam 65 m away within 20 s. Not reproduced since; cause not established.

### Runs on the final code (branch tip, master merged)
See the hand-back report for the full list with log names; logs are EC95*, EC97*, EC98*, EC99* in `Documents/Dungeon-logs`.

## 11. Pass 3 (branch `sp/ecology3`)

### R49.1: what decides a den (`DenRules.cs`, called from `KistaWorld.Populate` and the new `KistaWorld.PassageDen`)
Numbers are `EcologyTuning.spawn` (Inspector, `Assets/Resources/Ecology/EcologyTuning.asset`). `spawn.enabled = false` gives the dungeon as it was.
| Input | Rule | Default |
|---|---|---|
| Biome, depth, day, darkness | unchanged: kind by depth (`DenRules.BaseRank`, the old formula moved, with NoviceGrace and the early ramp), variant by `CreatureVariants.Pick` | |
| Room size | floor area at or over `greatHall`: the den keeps one more; at or under `closeChamber`: never the heaviest kind | 1000 m2, 250 m2 |
| Passages (habitat) | a passage at least `passageLength` long, away from the gate and the boss, holds a den of the lightest kind in `passageChance` of cases (by the plan's seed) | 20 m, 0.12 |
| Party size | every living player beyond the first adds `perExtraPlayer` of a creature to each den (the fraction by seed); solo adds nothing. Counted by `LivingPlayers.Count` when the room is populated | 0.5 |
| Band threat budget | each depth band may hold `budgetBase + budgetPerRoom x rooms`, widened by `budgetPerExtraPlayer` a further player; threat is `rankThreat[kind] x count`. A den that would overspend loses its extra creatures first, then steps down a kind. A room's den is never removed; a passage den, being an extra, is refused | 2, 3.5, 0.5, {1,2,4} |

Solo, seed 11, day 1 (EcologyCheck.Spawn): 13 creatures before the rules, 14 with them (one passage den; the same single den of the heaviest kind). Room areas in that plan run 256 to 576 m2 and passages 13 to 23 m, so the great-hall rule only touches the plan's occasional great rooms. With the budget out of the way a party of 1 / 2 / 3 / 4 gives 14 / 20 / 27 / 33 creatures in the same number of dens.
Not covered: the party is counted once, when a room is populated (a player who joins later does not change dens already made); multiplayer is on hold, so the party rows are forecasts from `DenRules.PartyOverride`, not a played session. The "infested" second den an expedition modifier adds is outside the budget, as before.
The first passage-den and party rolls used `plan.Stream(i + k)`: neighbouring `System.Random` seeds begin alike, and every den got the same answer (13 -> 26 for two players). `DenRules.Chance` is a hash of seed, index and question instead.

### R49.10: the hot path
Measured with an editor-only probe in `MonsterBrain.Update` (`MonsterBrain.Probe`, `ProbeBytes`; managed heap growth per section, 450 frames, 60 creatures). EcologyCheck.Perf prints it.
What was allocating, 60 creatures at full fidelity, bytes a frame:
| Where | Before | After | Cause and change |
|---|---|---|---|
| scan: light probe | 6289 | 0 | `LightProbe.Shadowed` asked `GetComponentInParent<Health/LootItem>` for every collider a ray crossed; in the editor a "no" answer allocates. Now `Parented<T>.Has` (a kept list). Also `Visible` returns before weighing the light when the body is beyond any range the creature could see at |
| scan: veils | 1601 | 0 | same early return (the veil and concealment test is not reached for a body out of range) |
| pose | 2830 | 0 | `AnimationClip.name` read every frame by every creature (a new string each time, in a build too). `MonsterMotion` keeps the name per clip |
| forage | 446 | not separately remeasured | `FindObjectsByType<LootItem>` by each Scavenger; now one search shared for half a second |
| players | (inside scan) | 0 | `FindObjectsByType<PlayerAttack>` per scan, per weigh, per kin check: `LivingPlayers.Bodies`, refreshed four times a second |
| trap path filter | per path | 0 | `TrapPaths.Filter` built 32 costs and a string per call: kept per tribe, rebuilt when the cost changes |

Whole frame, GC a frame over the empty dungeon (indicative: editor, batch, no rendering):
| | pass 2 (EC95Perf) | pass 3 (EP06Perf) |
|---|---|---|
| all Full | 20.4 KB (240 B a creature) | 7.5 KB (19 B a creature) |
| all Reduced | 14.3 KB (135 B) | 7.4 KB (18 B) |
| all Simple | 11.5 KB (87 B) | 7.0 KB (11 B) |
| empty dungeon | 6.4 KB | 6.4 KB |
My pass-2 guess that the player search was the main allocator was wrong: caching it alone moved 20.4 to 18.7 KB. Part of what was removed (the "no" answers of `GetComponentInParent`) exists only in the editor; the clip names, the player and loot searches and the path filter are real in a build.

### R49.2 / R49.3: same-day redistribution
- Added: when a creature dies, creatures keeping a neighbouring room think of moving after `vacancyDelay` (60 s, x0.8 to 1.6) instead of at the end of their own rest, and an emptied room draws `vacancyPull` (3) times as strongly. `MonsterBrain.Vacated`, called from the population ledger. EcologyCheck.Vacancy: a Hound that would have rested 900 s set out 9.3 s after the death next door (delay set to 10 s) and had taken the room 25.3 s after it, on foot.
- It does not change the multi-day figure: with a player who clears rooms in a row from the shallowest, rooms re-held the same day were 1 of 9 without it and 0 of 10 with it (EP14DaysNoPull, EP14Days). The neighbours of a cleared room are mostly dead themselves, Brutes do not roam, and routes past known traps are refused. **Within a day redistribution fills the gap beside a living neighbour; refilling a cleared wing is the night's work.** That is the documented position for R49.2.

### Trap-route refusal (EcologyCheck.TrapRoute, 6 checks)
On seed 11 the tripwire p4.wire lies 1.2 m from the walk r5 to r4, and r5 has no other way out.
- Home ground: 20 m from its first den, the Hound knows it and `RouteClear` is false; with home ground 0 it knows nothing and the route is clear.
- Own kind: owner "Hound" known anywhere; owner "Scavenger" not.
- Learned: one Hound struck through `TrapDamage.Deal`; every Hound knows it, a Scavenger does not.
- On its feet: 120 s of roaming, 20 refusals, never nearer than 17.7 m, trap untouched.
- Control (wariness off): the same Hound walks to within 0.2 m, the wire fires, it reaches r4.
Changes that came out of writing it: the berth is measured from the trap's floor footprint (`TrapPaths.Footprint`), not from the post a wire hangs from; a creature's home ground is fixed when it first idles whether or not its kind roams.
Consequence to know: that Hound never leaves r5 while the wire is live. A room whose only way out is trapped keeps its resident.

### PhaseIXKin
`Assets/Editor/PhaseIXKin.cs` is a part of `PhaseIIITest`; its entries are `PhaseIIITest.Kin`, `.Roam` and `.Fixtures`. Kin and Roam have been in every list since pass 1.

## 12. Pass 3 additions (creatures, habitat, den sites, creature save, the Brood)

### Root causes found
- **No Vault Spider den ever sent a creature.** `HuntSpawner.Space` tested a capsule from `radius+0.06` to `height-radius`
  above the floor. A body wider than it is tall (Spider: height 0.7, radius 0.5) put the upper sphere below the lower
  one and into the floor, so every probe failed. The upper point is now never below the lower one. Found by
  `EcologyCheck.Sites` ("beside a den whose site stands, its creatures come").
- **QC220 (PhaseXEcosystem "walks off toward it", 6 failures in 27 logged runs).** In every failing log the loser of the
  rivalry is in Return and has moved slightly away from the crystal. `CrystalRivalry` makes a Voice noise where the loser
  stands when it yields; the winner comes to look, and two creatures with no quarry pushed each other straight back along
  the walker's way (`Go` peer push), so the walker was held or backed off. With no quarry a walker now steps round a peer
  in its way (`PeerSlide`). The isolated pair in `EcologyCheck.Kinds` did not reproduce the hold with the old push (data
  line "the old push did not stop the walker here"), so the mechanism is inferred from the logs, not reproduced; the
  evidence for the fix is the repeated PhaseXEcosystem runs in section 12 "Runs".
- **Lab "pursuit limit" failure on master d8d1cc1 (lead's LEADB4).** The check was new in this pass and wrong, not the
  rules: a Brute is Territorial and lets an unhurt intruder go at the edge of its own ground (territory 10 m x 1.15),
  which is inside the squabble's share of its leash (26 x 0.6 = 15.6 m), and that path does not count as "spared". The
  check is now two: home range (Brute) and pursuit share (a Hound after a Scavenger, which has no ground of its own).
- **Save trial:** a panel (the journal) is left open over the player when the trial loads the scene a second time, which
  holds any carve; and PlayerPrefs is one store for every Unity copy of the project on the machine, so another worker's
  trial can overwrite `Dungeon.Creatures` while this one saves. Both are trial conditions; the trial clears the flag and
  writes again until the file holds its own dungeon's book.

### Creatures (R34.6, R34.8, R34.9; for R42.4 and R42.5)
Built by `Assets/Editor/EcologyCreatures.cs` (`-executeMethod EcologyCreatures.Build`, prints `KINDS results`), which
writes `Assets/Resources/Hunt/<Kind>.asset/.prefab`, figure meshes, materials, items and the motion bank. All go through
`MonsterDefinition` (new fields `borrowed`, `frame`, `aloft`, `pitch`, `voice`), the `Tribe` enum (appended only), the
senses table in `EcologyTuning` and the relations table in `KinTuning`.

| Kind | Tribe | Body | Senses row | Behaviour | Spoils | Den |
|---|---|---|---|---|---|---|
| Crypt Skeleton | Skeleton | own bone figure on the humanoid frame | sight and hearing, no scent, no tremor | calls allied Knights | Brittle Bone | Ossuary rooms |
| Vault Spider | Spider | own eight-legged body, 18 generated motions | short sight, feels treads through the floor | takes Bats | Spider Fang, Spider Chitin | Den rooms, rank 1+ |
| Grave Knight | Knight | armoured bone figure | sight and hearing | `GraveKnight`: a fixed round of stops about its post, guarded ground, warns, returns to the stop it left | Grave Plate | Chapel rooms rank 2+; leads Ossuary dens rank 2+ |
| Gloom Bat | Bat | own winged body, flies (`aloft`) | hearing first | `GloomBat`: hangs 1.45 m up, does not press floor triggers | Bat Wing | Gallery rooms, rank 0 |
| Brood Mother | Broodmother | large pale spider | strongest tremor sense | `BroodMother` (below) | Silk Gland, Chitin, Fang | leads Den rooms rank 2+ |

Capture sheets looked at (front, side, back of each): Skeleton, Knight, Spider and Brood Mother read as what they are;
the Bat reads as a bat in silhouette, its eyes are not visible at those angles.

### The Brood (R51D.4, faction part)
A Brood Mother keeps a den of Vault Spiders beside a Nest (a den site). Allied with Spiders, Territorial toward
Scavengers, Predator of Bats. She never leaves her ground (7 m). Brought to half her health she calls once and the
nearest standing Nest within 14 m hatches two small Spiders (22 health, 0.55 scale) that belong to the nest's den on the
population books and go for whoever she is fighting. A Nest destroyed first hatches nothing, so it is worth breaking
before she is woken. Hatchlings fall under the corpse rule like any creature.

**Extension points for a further faction or kind:** (1) append to `Tribe`; (2) a `MonsterDefinition` asset under
`Resources/Hunt` (add a builder to `EcologyCreatures`); (3) a senses row in `EcologyTuning.asset`; (4) relation rows in
`KinTuning` (`MonsterKin.cs`); (5) a habitat line in `DenRules.HabitatKind` and, if it keeps a site, `DenRules.SiteTheme`
and `DenKind`; (6) any behaviour of its own as one component beside `MonsterBrain` (as `GraveKnight`, `GloomBat`,
`BroodMother`); (7) a section in `EcologyCheck.Kinds`. `StatusTuning.resist` and `MonsterFinish.Physique` still key on
the old tribes (change requests to equipment and executions).

### Habitat and den sites (R49.1 habitat, R51D.2)
`DenRules.Habitat` (one line in `KistaWorld.Populate`) gives a room's den to the kind the room calls for and, in themed
rooms, stands a den site beside it: `DenSite` of kind Den, Nest, Crypt or Altar, 70 health, solid (collider and carving
NavMesh obstacle). Destroying it closes its den (what it had yet to send is cancelled, not counted as killed), removes the
room as a way in for reinforcements, and cuts the band's replenishment target by `replenish.siteShare` (0.6) in
proportion to the sites lost. Tunables: `spawn.habitats`, `spawn.sites`, `spawn.siteHealth`, `replenish.siteShare`.

### Creature save (R37.13)
`CreatureSave` writes one book (JSON, PlayerPrefs key `Dungeon.Creatures`, listed in `SaveVault.Stores()` so it goes in
the save file): per den its count, sent and closed; per site its health and destroyed; per creature its kind, den,
place, home, health, dead, harvested, and the harvest right (life, player damage, other damage, first and last blood,
player kill, granted); the nights applied and the day's casualty counters. It is written on each creature death, each
carve and each night. `Restore` refuses a book of another dungeon (seed, day, destination), resumes dens without making
their creatures twice, lays the dead where they lay and the living where they stood with their homes, and puts the
rights back so a body killed by the player before the save is still his after it, and an untouched one still gives
nothing. **Limit:** the game has no mid-expedition resume (Continue loads the camp and a new expedition gets a new
seed), so nothing calls `CreatureSave.Load` in play yet; the trial tears the dungeon down, rebuilds it from the same
seed and lays the save over it. Trap state (`TrapLedger`) and ambush state are not in the book (notes to their owners in
the claims file).

### Arrival refusals split out (R50.16, R50.17), contract credit (R37.15)
`PopulationLedger.Refusal` names why a spot is refused (distance, sight facing either way, geometry, safe area, active
encounter) and `Walkable` requires a complete walk from the spot to the gate; both are in result lines of
`EcologyCheck.Sites`, with R37.15 (an untouched death lays nothing, is refused at the carve and is not on the contract
tracker's list).

### Profile captures (R49.9)
`EcologyCheck.Profile` writes, with 40 creatures out: `ecology.raw` (Profiler, read back as Hierarchy totals and in
Timeline order), `ecology.snap` (Memory Profiler), `ecology.txt` (both readings plus the AI diagnostics) and
`ecology_frame.png` with a render census. **The Frame Debugger is not captured:** batch mode draws no Game view, the
Frame Debugger lists only what a view draws (0 events), and the engine's render counters read 0 for the same reason. A
windowed editor is not allowed on the person's screen, so this part of R49.9 is open; the census (renderers drawn,
materials, lights, shadow casters) and the frame image stand in for it and are labelled as such.

### Overnight growth rolled back (found by ambushes, bisected to this branch)
Day-2 growth failed with "Unreachable Kista section" and the player could not sleep ("The passage is blocked. No day
spent."): 9 of 30 seeds in `AmbushCheck.Seeds` (log EX0Before). A den site carves a hole in the walkable floor. In sunken
rooms it stood 1.7 m off the den on each axis, and when its corner spot was taken it fell back toward the den, so the
hole reached the middle of the room, which is the point `KistaWorld` measures its room-to-room routes to. Day 1 passed
because the check runs before the sites are placed; day 2 checked the day-1 rooms again with the holes in them. Keeping
the box out of the bake alone changed nothing (same 9); an "unbroken floor all round" rule alone made it worse (15 of
30) because it drew sites into the open middle. The fix is all three together: a site stands at least 3.2 m from its
den, only where unbroken floor runs all round it at 2.6 m, and is left out of the floor bake (`NavMeshModifier`).
After: 5 loads x 30 seeds, 0 rolled back, 0 inaccessible in each (EX1After..EX5After); sites stand 3.8 to 5.0 m from
their dens.

### Runs on the final code
| Trial | Log | Result line |
|---|---|---|
| EcologyCreatures.Build | ER09Kinds | `KINDS results 13 checks, 0 failures` |
| EcologyCheck.Kinds | EY3Kinds | `ECO results 27 checks, 0 failures` |
| EcologyCheck.Save | EY1Save | `ECO results 15 checks, 0 failures` |
| EcologyCheck.Sites | EY1Sites | `ECO results 15 checks, 0 failures` |
| EcologyCheck.Profile | EY1Profile | `ECO results 5 checks, 0 failures` |
| EcologyCheck.Lab | EY1Lab | `ECO results 53 checks, 0 failures` |
| EcologyCheck.World | EY1World | `ECO results 30 checks, 0 failures` |
| EcologyCheck.Days (off / on) | EY1Days, EY1DaysOn | `ECO results 6 checks, 0 failures` each |
| EcologyCheck.Spawn | EY1Spawn | `ECO results 7 checks, 0 failures` |
| PhaseXEcosystem.Run x5 | ES1X1-3, EY1X1-2 | `X results 10 checks, 0 failures` each |
| PhaseIIITest.Kin | EY1Kin | `III results 11 checks, 0 failures` |
| SuperCheck.Corpse | EY1Corpse | `SUPER results 2 checks, 0 failures` |
| CampaignCheck.Run (hollowdeep) | EY1Campaign | `CAMPAIGN results 23 checks, 0 failures` |
| AmbushCheck.Seeds x30, 5 loads | EX1After-EX5After | `AMBUSH results 2 checks, 0 failures` each, 0 rolled back |
| TorchCheck.Run | EY1Torch | `TORCH results 9 checks, 1 failures` (blue braziers brightness 0 to 0; same line in the stairs worker's ST59) |
| TrapCheck.Run | EY1Trap | `TRAP results 49 checks, 1 failures` (falling stones 0 blows; same line in ST79; the "night with the pits open still grows the ruins" line passes) |
| AmbushCheck.Run | EY1Ambush | `AMBUSH results 78 checks, 6 failures` (trials tied to seed 3's old group; ambushes are moving them) |

Not rerun on the final code: More, Paths, Perf, TrapRoute, Vacancy, PhaseIIITest Hound/Roam/Senses/Scavenge/Temper/
Status/Rage, TrapVariantCheck.Avoid, ExecutionCheck, InjuryCheck, RigCheck (last green on dcea9cf, logs EQ1*).

## 13. Pass 4 (branch `sp/ecology4`)

### R37.13 in play: an expedition left in the middle is taken up again (`ExpeditionSave.cs`)
Before this, Continue always opened the camp and the next descent was a new dungeon, so the creature store had nothing
to be laid over outside a trial. Now:
- **Kept** (store `Dungeon.Expedition`, in the save file with the others, written whenever the save file is: closing,
  every two minutes, scene changes): destination, seed, expedition name, days grown, a fingerprint of the rooms, the
  hour, the run's day, where the player stood, and for loot: which of the dungeon's own things still lay there, which
  chests stood open, which crates and urns still stood. Away from the dungeon the record (and the creature store) is
  cleared: a return to camp ends the expedition.
- **Continue** (`TitleScreen.Continue` asks `ExpeditionSave.Scene`) opens the dungeon when a record exists.
  `KistaWorld.Create` asks for the saved seed and name before the plan is made, builds day one, and the later days are
  grown one at a time over the next frames, each left to be furnished first. (Fixtures and traps furnish a day's rooms on
  the frame after it is built and read the plan's day as they do: grown all at once, day-one rooms were furnished with
  day-two rolls and a chest stood in another room. Found by the trial.)
- The rebuilt dungeon is checked against the fingerprint. Then `CreatureSave.Load` (dens, den sites, bodies, harvest
  rights; it calls `TrapSave.Load`), the hour, the run's day, the player's place (if there is floor there, else the
  caravan), and the loot side: a thing already taken is removed, one that lay elsewhere is put where it lay, an opened
  chest is left open and empty, a broken prop is cleared. `ExpeditionSave.Saving` / `Resumed` are there for other owners.
- **If anything does not match** (another destination, a day that cannot be built, another fingerprint) nothing is
  half-applied: the record and the creature store are dropped and the player is in a fresh dungeon, with a warning in
  the log.
- While a resume is in progress neither `CreatureSave.Store`, `TrapSave.Store` nor `ExpeditionSave.Store` writes: the
  rebuilt dungeon carries the saved expedition's own name from the start, so a write from it would replace the very
  book about to be read. (This answers whether the creature store could be overwritten by a rebuild as the trap store
  was: it could, by any death, carve or night before the load; it cannot now.)
- **Not kept (lost on a resume):** things the player put down, a carved body's spoils left lying, an opened chest's
  contents not yet picked up; a fight in progress resumes with creatures standing where they stood but without their
  quarry. Keeping loose items would need each item's data written (definition, quantity, wear, enchantment, hidden
  lore, grade, value) and its pickup made again on load: about 80 lines in `ExpeditionSave` and a trial; not done.
- **Limits:** the creature store is written at each death, the expedition record only with the save file, so after a
  crash the two can be up to two minutes apart; a creature book of another day is refused and the creatures are then
  the dungeon's fresh ones. Solo only (a guest never stores or resumes). `savedDungeonVisitCounter` counts the resume
  as a visit.

Trial: `EcologyCheck.Quit` then `EcologyCheck.Resume`, two runs of the editor so the game really closes between them.
The first plays day one (a kill, a wound, an untouched death, a thing picked up, a chest opened and emptied, a prop
broken, a den site destroyed), spends the night at the caravan by `RunManager.StayOvernightAtCaravan`, and closes the
game at 11:15 PM on day two through `SaveVault.Quit`. The second starts at the title screen under another seed with the
stores wiped, loads the save as at start-up (`SaveVault.Load`) and calls `TitleScreen.Continue`. It then also spends a
further night (day three grows) and returns to camp (nothing left to resume).

### PhaseIIITest.Posture regression (from pass 2)
Pass 2 gave each creature its own beat for sight scans, starting with its first. A creature set down facing someone
then noticed him up to 0.14 s late; the posture trial freezes a Brute two frames after setting it 1.55 m from the
player, so it was frozen unaware, and a light cut does not reach an unaware Brute at that distance ("No overlap"). With
the stagger removed the trial passed (FB2Posture), with it it failed (FB1Posture). Now the first look is immediate and
the beat starts with the second, so rooms still never scan all in one frame (EcologyCheck.Perf unchanged).
**Open finding for executions/rig:** an unaware (Idle) Brute 1.55 m in front of the player is not reached by a light
cut with a held reach of 1.50 m, while an alerted one is. That is independent of this fix.

### PlayerPrefs per Unity copy (`Art/Super/sp.ps1`)
The editor files PlayerPrefs under company\product, so every copy of the project shared one set. The runner now gives
the copy (never the worktree or the main project) the product name `Dungeon-<copy folder>`; `-SharedPrefs` opts out.
A player build made through the runner would carry that name unless the build sets its own (SuperCheckPerf does).

### R49.9 on a development build (monitor 2, muted)

A development build made from the test copy with `SuperCheckPerf.Build` (FD1PerfBuild: `PERFBUILD results 1 checks,
0 failures`) was started through `Art\Super\screen2.ps1` (windowed 1600x900, muted, placed on `\\.\DISPLAY24`, the
secondary monitor; its own company/product name, so the real save is not read) with QA's fixed script
`-superperf <out> -superSeed 3 -superLabel ecology`. It ran to `SUPERPERF done` and closed itself. Frame statistics
from the build's frame timing (vsync off, Ryzen 5 9600X, RX 9070 XT):

| Scenario | frame avg | median | 99th | CPU main median | GPU median | SetPass |
|---|---|---|---|---|---|---|
| Kista, entrance standing | 4.55 ms | 3.75 | 20.88 | 3.73 | 2.10 | 112 |
| Kista day 1, fixed route | 3.85 ms | 3.66 | 12.26 | 3.67 | 1.57 | 94 |
| Kista room 1, creatures thinking | 4.11 ms | 3.99 | 5.99 | 3.98 | 1.90 | 105 |
| Kista room 1, creature brains off | 4.43 ms | 4.36 | 6.36 | 4.38 | 1.90 | 107 |
| busy fight, 10 creatures on the player | 3.95 ms | 3.69 | 12.32 | 3.69 | 1.08 | 98 |
| bleeding walk (laying trail deposits) | 4.09 ms | 3.73 | 14.17 | 3.73 | 1.36 | 108 |
| route with trail deposits live (56 scent records, 30 blood marks) | 4.27 ms | 3.90 | 16.48 | 3.91 | 1.91 | 120 |

Reading: creature thinking is not measurable against the frame in a built player (brains on 3.99 ms median, brains off
4.36 ms: the difference is inside run-to-run noise and has the wrong sign), ten creatures fighting hold 3.69 ms, and
the scent and blood records add about 0.2 ms median on the same route. GC runs 40-54 KB a frame in every dungeon
scenario including "brains off", so it is not the creatures' doing.

What this capture does not give:
- Draw calls and batches read 0 in the file: the harness's counters for those return nothing in this player; only
  SetPass calls came through. The editor-side census in section 12 remains the draw-count evidence.
- The two "overnight" lines read `stayed False`: the build's own save (QA's product folder) had no days left
  ("No days remain. Head to the Guild"), so the game refused the stay and the "day 3" route is day 1 again. Not an
  ecology fault; the scenario needs a fresh save folder.
- `Errors and exceptions logged: 13`: read in the player log. Eleven are "Missing fader ..." from AudioCuePlayer
  (the test copy has audio disabled, and the build was made from it), one "referenced script on this Behaviour
  (Game Object 'Knight') is missing" during Resources.LoadAll, one "Failed to create agent because there is no valid
  NavMesh". None comes from ecology code; the last two are reported to the lead.
- The Frame Debugger event list itself. It is an editor window: it lists nothing in batch mode (tried, 0 events), a
  built player cannot list its frame's events without an editor attached to it, and an editor window cannot be put
  on monitor 2 from the command line without first appearing wherever Windows opens it, which may be the primary
  monitor; screen2.ps1 only handles a built player. So that one capture stays open under the standing order.

## 14. Pass 5 (branch `sp/ecology5`)

### What lies about survives a resume
`ExpeditionSave` now keeps every thing lying in the dungeon with what it is (kind, count, wear, enchantment, hidden
lore, the "put down by a player" mark), not only where the dungeon's own things lay:
- **The dungeon's own** (under the world, not put down, not set out by a fixture): matched by name and place against
  what the rebuilt dungeon lays out, as before; one that the rebuild does not lay out again is made from what was kept.
- **Everything else** (put down by the player, a carved body's spoils, what an opened chest, a found cache or a shrine
  set out, anything a creature dropped): made again once, where it lay, from its kept data.
- **Fixtures**: every fixture that has a state (`Interactable.State`: caches, shrines, gates, levers, braziers; chests as
  before) is set as it was through its own `Restore`, before any loot is matched, so a found cache does not set its
  things out twice. Trap handles follow their traps (TrapSave).
- **Not kept twice**: what stands in the caravan is the run's cargo (`RunManager.savedCaravanCargo`) and is left to it.
Old records (pass 4) have no such lists and behave as they did.

Trial (two editor processes, `EcologyCheck.Quit` then `EcologyCheck.Resume`): a chest is opened and its four things
left, a Scavenger is killed and carved and its spoil left, the idol picked up earlier is put down again elsewhere with
wear 3.5 through `Inventory.Drop`. After Continue each of the six lies there once, 0.00 m off, with its count, wear and
loose mark; the count of everything lying is the same (51); a save taken straight away records the same lists; the
idol goes back into the pack with its wear.

Still not kept across a resume: a thing a creature is carrying at the moment of the save is laid where it was held;
mineral deposits (Hollowdeep) keep their state only through `Interactable.State`; a Mimic's lure is set through its own
`Restore`. Network play is not covered (on hold).

### Errors in the build log
- **"The referenced script on this Behaviour (Game Object 'Knight') is missing"**: mine. The Grave Knight's builder put
  a `CreatureVariant` on the prefab for its frontal guard; that class lives in `CreatureVariants.cs`, has no script file
  of its own, and so could not be saved: the prefab held an empty script reference and the Knight had no guard in play.
  The guard is now `GraveKnight`'s own (half of what comes at its front 110 degrees, unless it is striking or reeling),
  the dead component is out of the prefab and the builder. Kinds trial: 40 at its back costs 40, at its front 20, no
  missing component.
- **"Failed to create agent because there is no valid NavMesh"**: not from the creatures. `DungeonScene` has held, since
  the baseline, the first game's `Enemy` object with an enabled NavMeshAgent; it is the template the old generator
  clones, and the ruins rename it "Legacy hunt template" and switch it off at once. It wakes before any NavMesh exists.
  The person's own build log of 18 December (before the Knight existed) has the same line twice. Fix: the template's
  agent is off in the scene (one line), and the old generator switches an agent on when it really sends an enemy out
  (`DungeonGenerationDirector.SpawnEnemy`, one line), so the old path keeps its behaviour.
- **"Missing fader ..." (AudioCuePlayer)**: only in a build made from a test copy with audio disabled
  (`m_DisableAudio: 1`: the mixer takes no values). The person's normal build log has none; both logs from
  audio-disabled copies have twelve. Not a fault of the game.

### A light cut and a Brute at 1.55 m
Measured in the combat lab (`PhaseIIITest.Posture` with a probe, log GB1Probe; Wayfarer sword, blade 0.10-0.87 m, held
reach 1.50 m):

| Brute | distance | nearest the blade came to a hit volume | result |
|---|---|---|---|
| idle (has not seen the player) | 1.55 m | 0.11 m short of the upper torso | miss |
| alert | 1.55 m | 0.09 m from the forearm plate | hit (3.5 posture) |
| idle | 1.38 m (as close as one can stand) | 0.03 m inside the torso | hit (5.0) |
| alert | 1.38 m | 0.05 m inside the forearm plate | hit (5.0) |

There is no rule about awareness in the contact code (`MeleeContact.Sample` sweeps the blade against the creature's
hit volumes and nothing else). The difference is the pose: alert, the Brute's forearm stands 5-7 cm further forward.
The numbers behind it: in a light cut the sword's point travels at most 1.13 m in front of the player's centre (at
1.3-1.4 m height); "held reach 1.50 m" is a cap on how far from the chest a contact may be, not how far the cut goes.
The Brute's torso volumes begin 0.42 m in front of its centre, but its blocking radius is 0.86 m, so the player cannot
stand nearer than 1.38 m and the whole band in which a light cut lands on an idle Brute is 1.38-1.53 m.
**Verdict: not intended by any rule, and not a fault of the cut.** The blade does reach what it reaches; the Brute
keeps the player further out than its body is. A drawn blade at 1.55 m is 2 cm short of an idle Brute. What should
change is the Brute's blocking radius against its hit volumes (about 0.6 m would give a 0.4 m band), or its torso
volumes; that is the creature's and combat's ground (Phase III definition, executions/rig), not ecology's, and it
touches navigation, spawn spacing and every Brute fight, so it is reported, not changed here. The trial's 1.55 m
placement sits on the edge of that band, which is why a 0.14 s difference in when the Brute first looked decided it.

### Found while checking the fixes in a build (GF1PerfBuild, run muted on monitor 2)
- **"Unknown sound: BatIdle", "Unknown sound: SkeletonIdle"**: mine by omission. `DistantCalls` named a far creature's
  call by its tribe; the kinds added in pass 3 have another kind's voice (Skeleton and Knight the Scavenger's, Spider
  and Brood Mother the Deepcrawler's, Bat the Burrower's), so their distant call was an error and silence. It now asks
  the kind's definition for its voice and stays quiet if the bank has no such sound. Kinds trial: every kind in
  `Resources/Hunt` has an idle and a roused voice in the bank.
- After the fixes the build log has no "Failed to create agent", no missing script, no unknown sound; what is left are
  the 12 "Missing bus" and 12 "Missing fader" lines of an audio-disabled copy.
- The Kinds trial's "pursuit limit: the Knight" check failed in 2 runs of 5: the Knight had not left its ground (12.7 m
  of a 20 m leash) but was read in `Investigate`, which the check did not accept. The Knight is meant to go and look
  and come back; the check now watches it 12 s longer and fails only if it leaves its ground. No game code changed.

## 15. Pass 6 (branch `sp/ecology6`)

### The Grave Brute's blocking capsule (0.86 m -> 0.6 m)
Root cause of the light cut that missed an idle Brute at 1.55 m (section 14): the Brute's `CapsuleCollider` was as wide
as its `MonsterDefinition.radius` (0.86 m), but its drawn body below a man's shoulder reaches 0.62-0.71 m forward (its
fists; its belly less). A player (capsule 0.5 m) was stopped 1.38 m from its middle, and the sword only reaches the
torso volumes to about 1.48 m: a band of 0.10 m in which a cut lands.

Change: the prefab's capsule and the builder (`PhaseIIIBuild.BruteBlock` in `PhaseIIICourt.cs`) are 0.6 m.
`Brute.asset` radius stays 0.86 m, so spacing, reach, movement, spell sizes and spawn spacing (`MonsterBrain.Size`) are
as before. Hit volumes are unchanged.

`EcologyCheck.Brute` (CombatLab scene; measures the baked drawn body by height band, the hit volumes, the capsule, how
close the player's controller can stand, then makes real light cuts every 5 cm outward):

| | capsule | player stands at | air to its drawn front below 1.8 m | a light cut lands | band |
|---|---|---|---|---|---|
| before (HA3Brute, `ECO results 2 checks, 1 failures`) | 0.86 m | 1.38 m | 0.26 m | 1.38-1.48 m | 0.10 m |
| after (HD1Brute, `ECO results 2 checks, 0 failures`) | 0.60 m | 1.12 m | 0.00 m | 1.12-1.52 m | 0.40 m |
| Scavenger, for comparison | | | | 0.81-1.31 m | 0.50 m |
| Hound, for comparison | | | | 0.89-1.29 m | 0.40 m |

Captures looked at (scratch, not committed): before, side and first-person style view: the player stands well short of
the Brute with air between his hand and its belly; after, side and view: he stands at its fists, his head at its belt,
no part of him inside it.

What follows from a thinner capsule (not changed, stated as risk): its arms hang 1.09-1.17 m out to the side, so from
the side a player can stand under an arm; rays and projectiles that test the capsule (not the hit volumes) see 0.6 m.

Regression runs on the branch after the change: `COMBAT checks 149, failures 0` (HD1CombatLab), `III results 10 checks,
0 failures` (HD1Posture), Lab `ECO results 53 checks, 0 failures`, World `ECO results 30 checks, 0 failures`, Spawn
`ECO results 7 checks, 0 failures`, `EXEC results 69 checks, 0 failures`, `TRAP results 50 checks, 0 failures`,
`AMBUSH results 79 checks, 0 failures`, Temper `III results 10 checks, 0 failures`, Rage `III results 8 checks, 0
failures`, `INJURY results 95 checks, 0 failures`, `CAMPAIGN results 23 checks, 0 failures`.

### Fixtures across a quit (`EcologyCheck.FixQuit` / `FixResume`)
The trial sets one fixture of each kind the dungeon has to another state by the fixture's own action (a mimic by killing
it as the player, a deposit by working two pieces out of it), closes the game through `SaveVault.Quit`, and in a second
process presses Continue and reads each one, then saves again and compares all states.

| Run | Fixtures set and read back | Result lines |
|---|---|---|
| Kista seed 7 | brazier, shrine, gate (open), lever, cache | HD1FixQuit7 `ECO results 2 checks, 0 failures`, HD1FixResume7 `ECO results 3 checks, 0 failures` |
| Kista seed 4 (first seed whose plan rolls a mimic on day 1) | brazier, shrine, cache, mimic lure, gate | HD1FixQuitM 2/0, HD1FixResumeM `ECO results 3 checks, 0 failures` |
| Hollowdeep seed 11 | brazier, mineral deposit (6 of 8 left), cache, shrine, works door, mine engine, mine lever; minecart read only | HD1FixQuitH 2/0, HD1FixResumeH `ECO results 3 checks, 0 failures` |

Three faults found by it and fixed:
- **A Hollowdeep save could not be continued after a restart.** Nothing is selected at the title screen in a new
  process, so the ruins of Kista were built and the save refused as another dungeon. `ExpeditionSave.Scene` now selects
  the saved destination before the dungeon is made (and gives the save up if that destination is no longer built).
- **A fixture left in its resting state was not written.** Only non-zero states were kept, so a deposit worked out to
  0 pieces, or a lever pushed back, came back as built. Every named fixture's state is written now.
- **A mimic the player killed was built again alive.** `CreatureSave` skipped every one-of-a-kind creature. A dead
  mimic's body is restored with the player's harvest right; its lure removes the rebuilt one; and the lure's state is
  carried forward on later saves although the fixture itself is gone ("r8.mimic: not there (left at 2, built at 0), a
  mimic alive there False, its body there True, the player's to carve True").

Not persisted (by inspection, `Minecart` has no `Restore`): where a minecart stands and what is loaded in it.

### The old generator (`EcologyCheck.Legacy`, `PhaseIIITest.Tour`)
`DungeonGenerationDirector.SpawnEnemy` (the only user of the scene's Enemy template, whose agent pass 5 turned off)
cannot be reached: the old generator also puts the template away and sets dens whenever the Scavenger, Hound and Brute
definitions exist, which is always. The old generator itself runs only under the editor batch switch `Kista.Legacy`;
in play `DestinationDefinition.Active` always gives a destination with a kit. HD9Legacy `ECO results 2 checks, 0
failures`: "sends out none of the first game's enemies ...: 1 EnemyAI in the scene, the template 'Legacy hunt template'
put away (active False) with its agent off (True); 5 dens set instead"; no agent error in sixty seconds.
Found and not fixed (not reachable in play, and the same with the scene and generator from before pass 5, HD8LegacyOld):
the old generator's NavMesh stops short of its dungeon (mesh spans y 0-6, the dungeon is at y 260), so what its dens
send stands still. `PhaseIIITest.Tour` (the Phase VI tour, which uses the switch) gives `III results 30 checks, 3
failures` on the branch (HC2Tour) and the same three on master without this pass's changes (HC3TourMaster): "parallel
upper/lower profiles and dry UI", "royal parry", "safe posture recovery". None concerns creatures or the generator.

### RigCheck on current master
Not 0 failures every run. On the branch: HD1Rig and HD4Rig `RIG results 274 checks, 1 failures` ("a blow moves the body
away from where it came from": the blow from the left moves the pelvis -0.1 to 0.4 cm where 0.5 is asked), HD2Rig
`RIG results 274 checks, 0 failures`, HD3Rig 1 failure (the greatstaff two-hand cast, "11.4 cm from its line at most").
On plain master 87b13f5 with none of this pass's changes: HE1RigMaster and HE2RigMaster 1 failure each (the same blow
check), HE3RigMaster 0 failures. Both are the player's rig and belong to its owner.

### Ledger rows (sections 33-37, 49, 50, R51D)
Closed in this pass with result lines from the branch (rows were built in passes 3-5 but still read Partial): R34.6,
R34.8, R34.9, R36.2, R37.13, R37.15, R49.1, R50.16, R50.17, R51D.2. Still open:
- **R49.9** Partial: the Frame Debugger event list. An editor window; lists nothing in batch mode; cannot be opened on
  monitor 2 only from the command line.
- **R49.10** Partial: the brains' scan allocates 0 and all brains 45-54 B a frame for 60 creatures, but the frame with
  60 creatures allocates 0.8-1.0 KB more than the empty dungeon (editor batch); the remainder is outside `MonsterBrain`
  and not attributed.
- **R51D.4** Partial (lead's row): the faction part is done (the Brood); equipment, spells and hazards are not ecology's.
- Rows marked Done-verified with a stated limit: R33.10 (signs counted, not heard: muted copies), R37.12 and R49.1
  party size (network play on hold, unverified), R50.2 (no person has played several days).
