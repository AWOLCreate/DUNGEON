# Phase IX | Progress

States: Not started / In progress / Implemented / Awaiting validation / Validated / Blocked. "Validated" means the named test was actually run and passed.

## Phase VIII+ audit (Phase IX section 6)

Read from Art/PhaseVIII/Checklist.md and Evidence.md, which record what was run. 26 of 173 sections are checked.

| System | State | Basis |
|---|---|---|
| Solo gameplay, first person, third-person test view | Working | every Play Mode suite drives it |
| Multiplayer host-and-join | Working for 2 and 4 local processes | Phase VII/VIII rehearsals; internet play never tested |
| Camp ready-up, Knight / Mage / Priest presets | Missing | M12-13 not started; the camp is a bare platform |
| Classless abilities, mana, Skill Shards, statistics, campaign rewards | Missing | M14-17 not started |
| Inventory, equipment, carrying weight, physical loot, guild economy | Working | Expedition suite 23/23, rehearsals |
| Stamina, player posture, enemy posture | Working | Reserves, DefenseLab suites |
| Perfect guard, perfect dodge, directional and contextual attacks, feints, morphs, charged attacks | Working | M6-M8 suites |
| Clashes, hyperarmor, weak points, hit-stop, ripostes, executions, durability | Implemented, validated in the lab | M9 suites (below); network run pending |
| Hand anatomy, expressive animation | Incomplete | M10 not started; open hands on fists seen in captures |
| Stable camera | Working | checked in every combat suite |
| Monster carving | Working | rehearsal carve step |
| Random dungeon generation, stairs, overnight expansion, depth-dependent boss, flame colours | Working | M2-M4 (NavMesh validation, not a manual walk of every seed) |
| Last Sovereign, both phases | Incomplete | a boss exists and is fought in the rehearsal; M18-19 (model, phase II, transition) not started |
| Source-region acoustics | Partly | KistaAcoustics regions exist; M20 audio pass not started; no audio was ever listened to |

## Requirements

| § | Requirement | State | Note |
|---|---|---|---|
| 1-3 | Role, instructions, tracking files | In progress | five files created; no git, no MCP, no CLAUDE.md found |
| 4-5 | Philosophy, references | Ongoing | design study only |
| 6 | Phase VIII+ audit | Implemented | table above |
| 7 | Preserve working features | Ongoing | full regression after each milestone |
| 8 | Shared perception architecture | Validated | Senses suite 9/9 |
| 9 | Monster vision | Validated (lab) | field of view, periphery, line of sight, light, crouch / still / running; doors block sight as colliders. Not yet tried in a generated dungeon |
| 10 | Monster hearing | Validated (lab) | table values, distance, stone, door, per-creature ears. Corner routing uses the NavMesh and the lab has none, so that branch is untested; elevation untested |
| 11 | Creature memory | Validated (lab) | last seen, last heard, decay, giving up. Attack direction is kept as the attacker (pre-existing) |
| 12 | Investigation | Validated (lab) | turn, listen, walk, look around, go home. Uses the existing Alert pose: no listening or sniffing clips yet |
| 13 | Behavioural architecture | Validated (lab) | One state machine per creature, extended with Listen, Search, Forage, Carry, Flee, Stalk and Warn; each behaviour is data on the creature definition. Ambush and den defence not yet |
| 14 | Dungeon Scavenger | In progress | Validated in the lab: steals only what a player put down, carries it to its den, drops it when staggered or killed, calls kin to the place it saw an intruder, breaks off once at 30% health. Not done: ambush, trap use, taunts, group roles. No carry pose: the item floats at chest height |
| 15 | Hollow Hound | In progress | Validated in the lab: shadows at 6.5 m, circles, commits after 5 s, early on a turned back, at once when swung at; calls its pack. Not done: flanking roles, scent trail, howls, retreat to regroup |
| 16 | Grave Brute | In progress | Validated in the lab: holds 10 m of ground, warns once (2.5 s) before charging, watches an intruder outside it, comes out only when hurt. Not done: environmental destruction, guarding a specific object, rage |
| 17-18 | Factions, migration | Validated (lab) | 2026-12-14. Relations are data (KinTuning): Hounds prey on Scavengers and are sated after a kill, a Brute attacks either inside its ground and lets go of one that leaves, a struck creature defends itself, a player in view always comes first; blows use the ordinary strike sweep and Health, the corpse stays carvable once. Resettle(): a living, unoccupied creature walks to a new den; the dead never move. Also: Scavenger ambush from cover (springs at 5 m), Hound pack takes opposite sides and a badly hurt Hound breaks off once. Kin 11/0, Roam 9/0. Not done: no new clips; untried in a generated dungeon and on a guest (a guest sees a feuding creature as targeting the host); who decides to migrate is IX-M3 |
| 19-23 | Proximity voice | Not started | no voice package installed; Whisper / Voice / Shout noise kinds are reserved |
| 24 | Lighting philosophy | Validated (generated dungeon, solo play) | Darkness shortens creature sight (IX-M1). 2026-12-15: about a quarter of eligible rooms have cold braziers, chosen from the seed (DungeonDarkness): never the entrance or a room off it, the boss hall, a vigil or an azure room, never two in a row, and the azure braziers always burn. A burning torch in the hand kindles a cold brazier (hold E) and it stays lit for the expedition. Blackout(room, seconds) puts a lit room out for a while, for IX-M6. Limit: Kista is open to the sky, so by day a cold room is only dimmer (about 0.6 against 0.95 on the light probe); under a night sky it reads 0.01 to 0.04 against 1.00. Real darkness therefore arrives with the day clock the first worker is building. Solo play only. |
| 25 | Handheld torch | Implemented (lab) | Blender model, mesh, icon, definition, off-hand attachment kept upright, flame particles, emissive wrap, point light, burns where dropped. Holding pose authored in the Blender window (AN_HoldTorch): the arm rises into it in 0.2 s on equip and sinks out on unequip, loosened to 45% during a strike. Not done: torch sound, two-handed weapon conflict (no two-handed weapon exists yet; the rule is in Equip) |
| 26 | Lantern | Implemented (lab) | Model, icon, definition, off hand, hangs upright, set down it stays a lit world object, picked up again. Holding pose AN_HoldLantern (fist held forward at the waist). Not done: belt attachment |
| 27 | Magical illumination | Validated (lab) | Glowstone done (2026-12-13). 2026-12-15: Mage's Light (arcane, 14 mana, an orb over the shoulder for 60 s, recasting renews it) and Divine Light (divine, 24 mana, 12 m for 20 s; a light-shy stalker such as the Hound does not run out its patience while standing in it, a Brute does not care) are abilities 19 and 20 in the one library, classless, each with a shard. Not done: casting animations and sounds of their own (they use the existing Palm and Draw poses and cues), orb left at a chosen spot. |
| 28 | Equipment trade-offs | In progress | A light takes the off hand, so it excludes the Ward. Mana cost waits for mana |
| 29 | Creature reactions to light | Validated (lab) | Scavenger: curious, walks to a light that appears in view. Hound: keeps 2 m further off once lit and will not use a turned back while inside a lantern's reach; it still attacks. Brute: indifferent |
| 30 | Light duration | Validated (lab) | Fuel switch, off by default: torch and lantern unlimited; glowstone and conjured lights timed |
| 31 | Flame language | Validated (rule) | No player light colour reads as the boss blue (checked by rule on the five colours). Not compared by eye inside a boss hall |
| 32-39 | Dynamic events | Validated (generated dungeon, solo play) | 2026-12-15. DungeonEvents.cs: definitions are data (EventTuning: weight, cooldown, most per expedition, duration, threat, depth, biome); the director waits 150 s, then every 45 s asks the threat director (EventReady), rolls, tries eligible events in weighted order, and rests 180 s after one. Counts and blocked ways persist for the expedition. Blackout: an ordinary lit room at or beside the party loses its braziers for 45 s (azure never), light-shy creatures next door walk in. Forgotten Passage: a mechanism gate or loose-stone cache at least 14 m from anyone opens by itself with a grinding heard by players and creatures. Hunt: an idle Hound or Brute two or more rooms off bays and comes room by room on foot. Collapse: a way whose loss cuts no room off is blocked with rubble; checked on the plan first and on the walkable floor after, withdrawn if the second check fails. Awakening: one shrine wakes, usable again, gives more (a shard from a fortune shrine), risk up to at most 50% and written on it. No notices: sound, light and voice only. Limits: solo play only; rubble is primitive stones; the section 38 extras (bells, merchants, cursed treasure) are not built; migration and territorial conflict already exist as director and faction behaviour. |
| 40-42 | Director, threat calculation, pacing | Validated (lab) | DungeonDirector: threat 0-100 from depth, day, time, recent noise and separation, each capped; moods Calm, Uneasy, Active, Hunting, Intense, Relief; relief after a real fight. Fed with supplied inputs in the test; reading a live generated dungeon is untested |
| 43 | Legitimate threat responses | Validated (generated dungeon) | Restless creatures wander sooner and hear better (IX-M1). 2026-12-14: while threat is Active or higher (not in relief or a fight) one idle creature at a time, at least 16 m from every player, moves its den one room nearer the party and walks there; into the party's own room only when Hunting. Dens must suit the creature (never gate or royal hall; Brute needs 12 m). The director also reads living population and party health (a nearly dead party scores up to 10 lower). Health, damage and speed are never touched. EventReady flag is there for IX-M6 |
| 44 | Overnight escalation | Validated (generated dungeon) | 2026-12-14: when the dungeon grows, 30% of living unoccupied creatures (plus 15% per further night) take a neighbouring den, and one arrival per night after the first (at most 3) dens in one of the deepest older rooms, 20 m or more from any player, by the same rank rule as ordinary dens. The dead stay dead. Not done: variants (IX-M11), extra treasure, events (IX-M6) |
| 45-54 | Cooperative survival | Not started | |
| 55-61 | Environmental interaction | Validated (lab and generated dungeon, solo play) | 2026-12-14. One framework (WorldFixtures.cs): hold E on whatever the crosshair rests on, with a prompt that names the verb and any need. Doors and portcullises (shut ones stop bodies and muffle sound through SoundBarrier; a Scavenger works a latch, a Hound or Brute gives up at one), levers, pressure plates (a body or a heavy enough item holds one down), rune traps (violet, hum 0.9 s, stepping out cancels, re-arm after 7 s), swinging blades, chests (some locked: the Ancient Key always lies nearer the entrance), loose-stone caches, shrines (mending, vigour, fortune; a cracked one may bite, never lethally). DungeonFixtures lays them from the plan seed: same expedition, same fixtures, state remembered for the expedition. Fixtures never alter the baked floor, so nightly growth still validates. Limits: solo play only (multiplayer is on hold; party dungeons get none), primitive-built visuals with no authored animation, the secret is a cache not a chamber, no bridges, lifts or movable blocks. |
| 62-67 | Status effects | Validated (lab; solo play) | 2026-12-15. StatusEffects.cs: fourteen statuses as data (StatusTuning: time, stacks, tick, damage or healing, move, dealt, taken, posture taken, stamina and mana drain, blocks magic, colour, mark); one StatusBearer for players and creatures. Burning, Poisoned, Bleeding tick; Frostbite slows (and a heavy blow shatters it for half as much posture again); Shocked costs 50% more posture; Cursed drains mana and stamina; Silenced refuses mana abilities; Weakened cuts a creature's blows to 70%; Fortified, Blessed, Regeneration, Haste help; Wet and Oiled are conditions. Reactions are data, one per application, never chained: wet+shock doubles the shock, oil+fire deepens the burn, water douses, fire thaws. Resistances by tribe (Brute halves bleed, poison, weakness; Hound shortens frost); a boss keeps 40% and cannot be silenced. Sources in play: Fireball, Frost Nova, Chain Lightning, Piercing Thrust, Shield Bash, Iron Guard, Purification (cleanses the harmful, keeps the helpful); a Scavenger's blow may poison, a Hound's bleed, a Brute's weaken; rune traps curse, blades bleed, a woken shrine blesses. Floors (StatusZone): puddles wet, spilt oil clings and catches from a fire spell or a burning body, burns 8 s and is gone; laid in some Barracks, Guard, Prison (oil) and Cloister, Ossuary, Den (water) rooms from the seed. Limits: a player's Weakened does not yet lower weapon damage and Cursed does not raise damage a player takes (PlayerAttack and Health untouched); status display is a coloured square with a two-letter mark, not drawn icons; no status audio of its own; chilled, electrified and corrupted ground not built. |
| 68-75 | Weapon families | Not started | waits for Phase VIII+ M10-11 |
| 76-78 | Rare equipment, enchantments | Not started | |
| 79-85 | Variants | Not started | |
| 86-88 | Mimic | Not started | specification text ends inside 88 |
| 89+ | not received | Blocked | paste was cut off |

## Milestones

- [x] IX-M1 Shared perception (2026-12-13)
- [x] IX-M2 Creature behaviour (2026-12-13 theft, den, calls, flight, stalking, territory; 2026-12-14 factions, migration walk, ambush, pack flanking and regroup). Open under M2: authored clips, scent trails, Brute environmental destruction
- [x] IX-M3 Threat director (core 2026-12-13; responses and overnight escalation 2026-12-14, PhaseIXField.Pressure 10/0)
- [x] IX-M4 Interaction framework (2026-12-14, solo play: Fixtures 12/0, Traps 13/0, PhaseIXField.Lay 12/0, 11/0, 11/0 on seeds 7, 11, 23)
- [x] IX-M5 Darkness and light (items and creature reactions 2026-12-13; conjured lights, cold braziers and blackout 2026-12-15: Dark 11/0, PhaseIXField.Gloom 10/0 on seeds 7, 11, 23. Open: authored casting animations, real darkness by day)
- [x] IX-M6 Dynamic events (2026-12-15, solo play: PhaseIXField.Events 11/0, 10/0, 11/0 on seeds 7, 11, 23)
- [ ] IX-M7 Cooperative survival
- [x] IX-M8 Status effects and reactions (2026-12-15, solo play: Status 11/0, Traps 14/0)
- [ ] IX-M9 Weapon families
- [ ] IX-M10 Rare equipment
- [ ] IX-M11 Variants
- [ ] IX-M12 Mimic
- [ ] IX-M13 Voice
