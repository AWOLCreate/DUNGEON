# Phase X | Progress

States: Not started / In progress / Implemented / Awaiting validation / Validated / Blocked.
"Validated" means a named test was actually run and passed; the log is named beside it.

Last updated: 2026-12-15 (Phase X worker in worktree .XWork, branch phase-x; milestones 3-16 validated and merged into master). Previously 2026-12-14 02:52 (milestones 1-2 validated; 3 and 4 in progress; session ended at the user's 27-minute limit, nothing left running).

## Recovery note (read first after compaction)

- Phase X specification was pasted into the session on 2026-12-13. Sections 1-213, Parts A-AN, complete (not truncated). A verbatim copy is NOT yet on disk: see PHASE_X_KNOWN_ISSUES.md item 1.
- Three sessions share this folder (S-Dungeon: Phase VIII+/IX; S-DungeonQA1: QA; this one: Phase X). Git now exists: baseline `8ffa272`, milestone 2 `a281b16`. Never reset, clean or rewrite history.
- Phase X runs every Unity job in its own mirror `.PhaseXTest` through `Art/PhaseX/x-mirror.ps1` (sync / run / crew). Generated assets are copied back from the mirror with `robocopy .PhaseXTest\Assets Assets /E /XO`.
- Editor methods run without `-quit`: each must call `EditorApplication.Exit` itself or Unity hangs (the first gate build did, for two hours).
- Next: milestone 3 (author the Hollowdeep kit in Blender through Python: one prefab per module name listed in `Resources/World/HollowdeepBiome.asset`), then finish milestone 4 by making `KistaWorld.Stage`/`KistaArchitecture` build from `room.module` when `biome.architecture` is set, give Hollowdeep a `GenerationProfile`, rebuild and rehearse, and only then set `playable=true`.

## Environment found

| Item | Finding |
|---|---|
| Engine | Unity 6000.4.1f1, URP 17.4, Input System, AI Navigation 2.0.11, Cinemachine 3.1.6 |
| Version control | Git, created by Phase X on 2026-12-14 (baseline `8ffa272`). Older checkpoints are zips in `Art/PhaseVIII` |
| CLAUDE.md | None |
| Unity / Blender MCP | None connected. Blender is installed (Steam) and a GUI instance was open on `Art/PhaseIX/Hands/DungeonHands.blend`; Unity runs in batch mode only |
| Test project | `.MotionTest` mirror (real copy, not a junction), used by the Phase IX session for every Play Mode suite |
| Networking | Custom host-authoritative TCP (`PartyLink`, `DungeonParty`, `PartySnapshots`, `PartyActions`). No Netcode package. Validated for 2 and 4 local processes; never over the internet |
| Save system | **None.** Only `PlayerPrefs` for audio mix. `JsonUtility` is used for network state and for carrying `RunManager` between scenes, not for disk |
| Voice | None installed |
| Game code | 80 runtime scripts, 49 editor scripts. Largest: `RunManager` 2414 lines, `DungeonGenerationDirector` 2168 |
| Destination data | `DestinationDefinition`, `BiomeDefinition`, `GenerationProfile` ScriptableObjects exist (Kista only). Thin: about 12 of the section-8 fields |

## Phase VIII+ / IX audit (section 6)

Basis: `Art/PhaseVIII/Checklist.md` (33 boxes checked, 165 open), `Art/PhaseIX/PHASE_IX_PROGRESS.md` (milestone 1 of 13 done), and the scripts on disk. Not re-tested by Phase X.

| Section 6 system | State on disk |
|---|---|
| Locomotion, sprint, crouch, dodge, perfect dodge, stable first-person camera | Present, lab-validated by earlier suites |
| Sliding, jumping | Not confirmed; no suite names them |
| Hand anatomy | Incomplete (open/clawed fingers on fists; Phase VIII+ M10 not started) |
| Directional/contextual attacks, perfect guard, posture, clashes, charged, morphs, feints, ripostes, executions, hyperarmor, weak points, hit-stop, durability | Present, lab-validated; network run of M9 was in progress in the other session |
| Limb breaking, status effects, elemental interactions | Missing |
| Hosting/joining, snapshots, shared world | Present, local processes only |
| Ready-up hub, proximity voice, voice acoustics, incapacitation, revival, dragging, carrying, spectating | Missing |
| Knight/Mage/Priest presets, classless skills, Skill Shards, attributes, stat allocation, campaign rewards, skill purchases | Missing |
| Crafting, alchemy, enchanting, repair | Missing |
| Persistent progression | Missing (no save system) |
| Inventory, equipment, gold, carrying weight, physical loot, guild selling, quota | Present |
| Random generation, stairs, 3D connectivity, overnight expansion, depth-dependent boss, flame colours | Present (NavMesh-validated, not walked by hand) |
| Monster perception (sight, hearing, memory, investigation) | Present, lab-validated |
| Threat director, dynamic events, secret chambers, environmental interaction | Missing or stub |
| Traps, carving, extraction | Present |
| Scavenger, Hound, Brute | Present; Phase IX behaviours in progress in the other session |
| Variants, Mimic | Missing |
| Last Sovereign | A boss exists (`KistaSovereign`, 239 lines); authored model, phase II and transition missing |
| Existing weapon families | Fists and sword only; sword incomplete |

## Integration gate (section 7)

| Gate item | State |
|---|---|
| Compiles | **Validated.** Phase X standalone development build of the baseline, `Logs/X00-Build.log`: "Build Finished, Result: Success" |
| One complete Kista expedition | **Validated** in editor Play Mode: `PhaseIIITest.Expedition`, 23 checks, 0 failures (`Logs/X02-Expedition.log`, run on milestone 2 code) |
| Save-state behaviour | Not applicable: nothing is saved |
| Standalone multiplayer expedition by Phase X | **Validated, two local processes, 30 ms simulated latency** (`Logs/X00-Crew-P0.log`, `-P1.log`): joined, entered (same seed 268810451, 12 rooms, same hash), grew overnight (17 rooms, same hash), challenge, returned, guild, sale (quota 135 on both); both exit 0. Baseline code. Not an internet test |

## Requirements

| Â§ | Requirement | State | Note |
|---|---|---|---|
| 1-3 | Role, operating instructions, tracking | In progress | trackers created; specification copy pending |
| 6-7 | Audit and gate | Validated | see gate table; save-state item not applicable (no save system) |
| 8-13 | Destination framework and roadmap | Validated (data and table gating) | `PhaseXWorld.Check` 30/0 (`Logs/X02-World.log`). Six definitions in `Resources/World` + Kista; four future destinations uncharted and hidden; rank/contract gate hooks exist but reputation itself is milestone 19. Generation does not yet read `architecture` (milestone 4) |
| 14-23 | Hollowdeep biome, modules, ladders, lifts, expansion | Validated (M3-M6) | M3/M4 see above. M5: `PhaseXVertical.Run` 12/0 (`Art/PhaseX/Logs/XW05-VerticalR.log`): climb up/down, let go, lift ride up, call down, ride down. Regression `PhaseXWorld.Check` 43/0, `PhaseXTour.Hollow` 11/0, `PhaseIIITest.Expedition` 23/0. Single player only (multiplayer paused 2026-12-15); lift state has `IWorldSynced` but is not wired to the party channel. M6: `PhaseXExpansion.Run` 23/0 for seeds 7 and 11 (`XW06-ExpansionR.log`, `XW06-Expansion11.log`): two nights add reachable, deeper rooms; day-1 rooms keep every piece; worked deposits, taken treasure, cleared watches and lift position persist; a rejected night leaves nothing dangling. Mineral depletion itself arrives with M7 |
| 24-29 | Mining | Validated | `PhaseXTools.Build` 5/0 (three pickaxes from `Art/PhaseX/Hollowdeep/tools.py`: held model, pickup, icon, weight, durability, mace swing). `PhaseXMining.Run` 23/0 (`XW07-MiningR.log`): deposits rolled by depth and quality; hold E with a pickaxe equipped, each stroke is the held tool's full-body swing, a Mechanism noise and a `Tremor`, and wears the tool; pieces break out as physical pickups; exact quantity, worked out stays worked out overnight, one worker per face, tool tiers enforced. Creatures do not listen for `Tremor` yet (M10-13). Mining-specific animation clip not authored: the stroke reuses the weapon swing |
| 30-33 | Minecarts | Validated | `PhaseXCarts.Run` 22/0 (`XW08-CartsR.log`): track lines with buffer stops in mining modules of every region (between corner piers and wall, never into a wall); load from pack at the tailgate or by dropping into the bed, unload to pack or floor, item in exactly one place; 12 slots / 150 kg; tow on rails, push by walking into an end, brake when left, stop at obstacles; dragged off the rails and back on; load slows the tower and makes rumble noise and tremor; cargo kept overnight. Tracks are per room (loading lines), not a network between rooms |
| 34-37 | Instability, machinery, puzzles | Validated | `PhaseXMachinery.Run` 23/0 (`XW09-Machinery2.log`): one engine puzzle per night on a deep dead-end side chamber (never on the way out): foundry door with no handle, dead engine and lever in the outer room, Drive Cog (new item, icon, pickup) laid in an open earlier room; fit the cog (or a Resonant Crystal), pull the lever, door opens, reward chest; state kept overnight. Tremors strain the room's rock (deeper and damaged rooms faster, quiet settles it); dust, creaks and harmless grit warn; at the top a passage comes down only if every room stays connected and nobody is in it, else grit only; rubble carves the floor and dulls sound; rooms stay reachable. No visible crack decals yet |
| 38-44 | Four creature families, vibration sense, ecosystem | Validated (M10-M13) | `PhaseXCrystalback.Run` 23/0 (`XW10-CrystalbackR.log`). Vibration (`GroundShake`, `GroundSense`, `MonsterBrain.FeelGround`): ground-borne only (mining, footfalls, running, landing, drops, carts, machinery, rockfalls, creature tread), ignores walls, weakened per room crossed, by height difference, by surface (timber and iron carry, rubble swallows), per-creature `groundSense`. Crystalback: Blender source `Art/PhaseX/Hollowdeep/Creatures/crystalback.py`, own rig, 22 clips, 13 synthesised cues, five breakable ridge clusters (shed a Crystal Fragment, expose a Gap region), throat gland weak point, headbutt, armoured charge, tail sweep, unblockable quake (shakes the rock), armoured bristle, grazes its home seam, territorial warning, flees at 22%, status resistances, carving spoils (Scale, Horn, Fragment, Resonant Core). Dens by seams with two or more deposits. Burrower: `PhaseXBurrower.Run` 25/0 (`XW11-BurrowerR.log`). Blender source `burrower.py`, 23 clips, 12 cues; nearly blind (sight 2.2), hunts by feel: a running player is taken as quarry unseen, a still one is lost; burrow networks of 3+ mouths in its chamber and the chambers one passage away, every mouth open floor and walkable from every other; it digs down when something shakes the rock far off and comes up at the mouth nearest it after dust, digging and a tremor warn of it, never through a body; invulnerable and hidden underground; eruption ambush only on surfacing, spring, rake, creep, maul; two breakable sensory frills (each halves its ground sense, drops a Sensory Frill); spoils hide, claw, frill; preys on Scavengers. Foundry Sentinel: `PhaseXSentinel.Run` 26/0 (`XW12-Sentinel4.log`). Blender source `sentinel.py`, rigid iron-and-stone construct, 24 clips, 14 cues; one dormant at the post of each engine puzzle; wakes when the engine, lever, door or chest it guards is worked, at machinery, combat or shouting nearby, when struck, or when walked up to; investigates the machine that was touched and takes whoever is there; walks a round of what it guards, then returns to its post and goes dormant; hammerfall, arm sweep, armoured bulwark, unblockable slam and fire vent (sets the player burning), armoured advance; three breakable plates (the breast plate bares the furnace core, a Gap region at 2.2x); immune to bleeding and poison, weak to lightning and frost; spoils brass fittings, plate, furnace core. Deepcrawler (`PhaseXDeepcrawler.Run` 26/0, `XW13-Crawler7.log`): 3 m segmented ten-legged ambusher, 24 clips, 13 cues; nests of 2-4 ceiling perches per tall room (two rooms a night), each checked for a roof 4-10 m up, a clear drop column, a seam of solid wall floor to ceiling and a walkable landing spot, and drawn on the wall as a dark vein with amber glints; hangs upside down, follows prey across the level ceiling to a nearer perch, drops on a player or Scavenger under it after a 1 s hiss and falling grit, lands on its feet and opens with an unblockable landing strike; lash, body sweep, three-snap flurry, armoured curl (five times likelier below half health); badly hurt it runs to the nearest seam, climbs out of reach and rests 25 s; killed overhead it falls and is carved below; resists poison, weak to frost; spoils mandible, carapace, lamp eye. Ecosystem (`PhaseXEcosystem.Run` 10/0 twice, `XW13-Eco6.log`, `XW13-Eco7.log`): dens move into newly grown sections, no den sends a creature twice, two Crystalbacks on one seam square off and the weaker takes another free deposit it can walk to (`CrystalRivalry`), Deepcrawlers drop on Scavengers and fight them as a feud (a creature taken by `Quarry` is now a feud, so blows land), and the kill is carvable, a slain den beast stays slain through growth; Burrowers answering mining tremors and Sentinels guarding machinery are covered by their own suites |
| 45-49 | Eternal Foundry and Iron Colossus | Validated (M14) | Blender model (about 7 m, furnace core, hammer arm, excavator claw, plates, stacks, 25 motions) and original audio; the Kista throne hall becomes the Eternal Foundry in Hollowdeep (great and side furnaces, six pillars, chains, raised walkways reached by ramps, molten channels that set you burning, machinery, rumble). Dormant until a player walks in; looking from the doorway does not wake it; walking in seals the hall with white-hot bars, it rises over 5 s and fights; leaving is refused; when it falls the hall opens and it can be carved. PhaseXColossus 29/0; Sovereign 82/0, Unbound 88/0, World 43/0, Tour 11/0, Expansion 23/0, Sentinel 26/0, Kin 11/0, Creatures 27/0 |
| 50-57 | Colossus phase I and breakable armour | Validated (M15) | Foundry Hammer with a separate floor shockwave (no one takes both; it throws you back), Iron Sweep trailing sparks, Excavator's Advance that grinds 6 m and turns at most a few degrees once committed, Faultline drawn on the floor before it ruptures and clipped at the walls (only the drawn path hurts), Crushing Assembly in three announced stages, Armoured Configuration where plates barely wear but a blow to a joint or its back breaks the stance; four plates wear independently, crack with furnace-light seams at half, break off as loot, bare a weak point and cost 15% poise each, with no extra health damage. It keeps to the open floor between the pillars and picks blows by range and pressure. PhaseXColossusOne 30/0; Colossus 29/0, World 43/0, Kin 11/0 |
| 58-68 | Furnace Breach, phase II and rewards | Validated (M16) | At a configurable 50%, once, on the blow that crosses it: the blow under way stops, hazards and drawings clear, it is invulnerable through an authored 6 s Breach (shudder, sag, plates forced off, core bared, furnace 4 to 10, foundry rumble and lights surge), then a lower, wider stance and seven new blows: Molten Barrage (three volleys of three, landings marked 1.1 s ahead, pools burn 5 s), Furnace Eruption (two rings to 12 m), Overheated Charge (stops at pillars, punishable sag), Foundry Ruin (hammer into a named Pillar, five spaced debris marks, cleared), Core Discharge (aimed then fixed beam, stopped by colliders), Mechanical Overdrive (four blows, 2.45 s exhausted recovery, core takes +50%), The Last Furnace (three marked patterns with a safe place, hall flares). Thermal blows unblockable (guard warning), physical ones blockable and parryable, all with hyperarmour; at most 10 hazards at once. Rewards: Colossus Core and Furnace Heart certain, Hollowsteel Plate, Joint Fragment, Emberstone Cluster, Resonant Alloy; carved once; defeat holds. PhaseXColossusTwo 52/0 (and after rebase); ColossusOne 30/0, Colossus 29/0, World 43/0, Tour 11/0, Kin 11/0 |
| 69-72 | Expedition modifiers | Validated (M17, phase-viii) | ExpeditionModifiers, ModifierSigns; ModifierCheck Rules 15/0, World 9/0 and 8/0 (KB211-KB213) |
| 73-82 | Contracts, reputation, ranks | Reputation and ranks validated (M19, phase-viii; GuildStanding, GuildCheck 12/0); contract board (M18) with phase-x |
| 83-94 | Ability disciplines | Blocked | no ability, mana or skill system exists (Phase VIII+ M14-16) |
| 95-99 | Mastery | Validated (M21, phase-viii) | AbilityMastery; MasteryCheck 19/0, SkillsCheck.Library 77/0 with live mastery growth (KB219) |
| 100-104 | Equipment sets | Not started | equipment exists; attributes do not |
| 105-110 | Character customization | Validated (M23, phase-x) | 19 pieces modelled on the body (Art/PhaseX/Appearance/cosmetics.py): 5 hairstyles, 3 faces, 2 hoods, 3 helmets, 3 cloaks, 3 accessories, each riding the bone its skin is weighted to (WornLook); 6 skin tones, 6 hair colours, 8 cloth dyes, 4 trims; hoods and helmets tuck the hair away; the guild or camp mirror (O) previews on the real body with turn and zoom, saves, cancels, keeps 3 presets; unlocks by guild rank, contracts, first boss kill, bestiary and gold, shown in the mirror, cosmetic only. AppearanceCheck 33/0 (KB233), Art/PhaseX/Appearance/MirrorLooks.png. Not done: body-shape variations (bone scaling would fight the animation set), crafted cosmetics (no crafting system), photographs in every combat motion (only turning and moving checked) |
| 111-128 | Camp and caravan | Caravan side validated (M25, phase-viii); camp upgrades are M24 | CaravanWorks: six fittings bought at the guild, daily use at the caravan, capacity enforced, supplies packed; CaravanCheck 14/0 (KB231) |
| 129-132 | Boss variants | Validated (M27, phase-viii) | BossVariants: Cursed, Broken, Ascended Sovereign; Overheated, Crystal Colossus; rewards; boss records in the journal; BossVariantCheck 30/0 (KB236); standard boss trials unchanged (KB237) |
| 133-136 | Multi-day objectives | Not started | |
| 137-145 | Social and quality of life | Not started | voice missing |
| 146-150 | Recap, bestiary, archive | Validated (M29, phase-viii) | ExpeditionJournal on J; JournalCheck 10/0 (KB222) |
| 151-160 | Difficulty, economy | Not started | |
| 161-167 | Art, animation, audio, lighting | Not started | |
| 168-175 | Authority, save, migration | Not started | no save system to migrate from: build version 1 |
| 176-186 | Performance, UI, accessibility, graphics settings | Not started | |
| 187-191 | Debug tools | Not started | |
| 192-203 | QA and acceptance | Not started | |

## Milestones

| # | Milestone | State | Evidence |
|---|---|---|---|
| 1 | Audit, gate, standalone slice | Validated | X00-Build, X00-Crew (2 processes), X02-Expedition 23/0 |
| 2 | Multi-biome destination architecture | Validated (edit mode, Kista Play Mode regression, two-process rehearsal on this code) | X02-World 30/0, X02-Expedition 23/0, X02-Build, X02-Crew-P0/P1 (seed -337536608, 13 then 18 rooms, hashes equal on both, both exit 0) |
| 3 | Hollowdeep modules and assets | Validated (blockout art) | 2026-12-15, worktree `.XWork`: 22 dressing and machinery props (`props.py`), every room furnished by its module (`HollowdeepDressing.cs`), mineral library of 10 with pickups and icons. XW03-Props 8/0, XW04-Tour 11/0 (captures `Logs/Combat/X/Dress-*.png`). Earlier notes: | Blockout shell kit, all 19 builder slots, authored in Blender, imported as prefabs (`X03-ImportKit` 14/0). **Seen in engine once**: `PhaseXTour.Hollow` built a three-day Hollowdeep-skinned level through the shared generator from a test-only copy of the destination (17, 22, 31 rooms; 0 unreachable on the NavMesh each day; `X03-Tour` 7/0; captures `Art/PhaseX/Hollowdeep/Engine*.png`). Step 4c then roofed every room of a biome with an architecture key, chose walls by module and band, and confined fungus to Grotto and Cavern (`X04c-Tour` 7/0, Kista regression `X04c-Expedition` 23/0; one capture looked at: a roofed, lamp-lit seam chamber). Still Kista's furniture switch inside the rooms: the 23 module dressings do not exist. No residents, spoils, boss or sound of its own |
| 4 | Randomized Hollowdeep generation | Validated | 2026-12-15: Hollowdeep charted (rank D; F6 developer bypass; `-destination hollowdeep` for builds). XW04-World 43/0, XW04-Tour 11/0, XW04-Build, XW04-Crew and XW04-Guest (two processes, guest without the argument follows the host; seeds and hashes equal), Kista regression XW04-Expedition 23/0. Hollowdeep has no boss site and uses Kista residents until milestones 10-14. Earlier notes: | Step a done and validated: `KistaPlan.Extend(profile,force,biome)` now dresses each room with `region` and `module` from the biome's depth regions on its own stream (7); layout proven identical with and without a biome. X04a-Dress 37/0, X04a-Expedition 25/0, X04a-Stress (110 seeds x 3 days x 2, no exception; that method does not exit by itself and was stopped after its result line). **Nothing builds Hollowdeep geometry yet**: `KistaWorld`/`KistaArchitecture` still ignore `module` and `architecture`, and Hollowdeep stays `playable=false`. Step b: Hollowdeep has its own profile `HollowdeepDepths`; 60 seeds lay out and validate over 3 days (24-30 rooms, all reach the foundry or below), X04b-Profile 40/0. Kista over the network after steps a-c: X04c-Build and X04c-Crew, two processes, layouts identical on both |
| 5-37 | | Not started | |

## Milestone 34: standalone development build (phase-x, 2026-12-15)

PhaseXBuild.Windows builds Art/PhaseX/Test/Dungeon.exe (Windows 64, development, 255 MB, Unity 6000.4.1f1), KB237. `Dungeon.exe -smoke <folder>` (BuildSmoke.cs) plays the build solo through camp, guild and a dungeon: SMOKE 16/0, 0 errors heard, over 600 frames a second in each scene at 1280x720 (RX 9070 XT), guild mirror dresses the body, 13 rooms, 28 breakable props, creatures present. Evidence in Art/PhaseX/Smoke (Smoke.txt and photographs). Multiplayer builds are left out while multiplayer is set aside.
