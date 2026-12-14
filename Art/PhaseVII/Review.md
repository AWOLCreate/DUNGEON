# DUNGEON | Phase VII field test

**Status: local development build. Not release or Internet acceptance.** This is a checkpoint of the existing project, not a replacement game. The Before folder is a pre-change copy of the script, editor, scene, character, combat/loadout, package and project settings involved. It is not a complete project backup.

## Play together

1. Run Test/Dungeon.exe from its complete folder on Windows. In Unity start CampScene. Solo is the default. F2 opens the party panel; choose Play Solo to dismiss it. Return to Main Menu returns to that selection, not a separate title scene.
2. For testing on one computer, open two copies. At camp set different names in F2, choose Host Game on one, leave LAN off. On the others enter 127.0.0.1 and choose Join Game. Four players total including the host. Joining a running expedition is refused.
3. For a friend on a trusted private network, use the same build on both PCs. Only the host checks Allow trusted LAN connections before hosting. The guest enters the host's private IPv4 address. The LAN listener binds all IPv4 interfaces on TCP 27841. Use only with trusted peers and restricted private networking; no authentication, encryption or public exposure. Do not forward the port. No firewall settings were changed. Separate-device LAN has not been tested.
4. Everyone, including the host, selects Ready up in F2 and closes the panel. Host uses the physical planning table to confirm Kista. Wait for loading to clear. V switches cameras; F3 toggles the party debug display. X requests parry, Q toggles draw, F picks up, hold E to carve. Test movement on both clients, then have each hit the same creature. Compare health and posture. Race to take one drop and compare bags.
5. Gather inside the caravan. The host confirms overnight or return. Check day, old rooms, new paths, inventory and corpses before continuing. Anyone outside risks being left behind. The boss chamber stays accessible; other players can enter after the challenge. Back at the guild, put the item on the tray, sell and compare quota, seller gold and station stock. Use F2 to disconnect. No host migration.
6. Internet: there is no join-code service or Relay integration. Do not use public IPs with this build. A secure Internet test requires a protected transport or relay and two remote devices. With that in place repeat steps 3-5 using that connection, then disconnect during play and compare both logs. Local delay injection is not an Internet test.

## Audit and decisions

Unity 6000.4.1f1, URP 17.4. The project had Multiplayer Center 1.0.1, not an installed runtime replication framework. The offline loop already had controller-based locomotion, first/third person presentation, sampled character motion, combo and defensive timing, monster AI, carving, loadout and physical loot, camp, Kista, overnight growth, the sovereign, guild and spatial audio. They were written around one player. Their presence is not a claim that every original design requirement passed.

The new layer uses the included .NET TCP sockets, not a second game simulation. This kept offline operation and avoided converting runtime-generated scenes to a new prefab framework or requiring service accounts. It trades away managed matchmaking, Relay and unreliable movement datagrams. TCP stalls can affect movement. Use only the same build for all peers (protocol 702).

- DungeonParty persists across scenes. Epochs acknowledge scene and plan loads. Host sends accepted KistaPlan rooms, connections, elevations, ports, cells and boss branch on entry and expansion rather than trusting a seed. Clients reconstruct scenery. Movable objects have host session IDs, not persistent database identities.
- NetworkTraveller composes remote players from the shared animated character prefab at runtime. No remote camera, keyboard stack or listener. Players ignore each other's movement colliders. Remote presentation blends goals. Local motion uses position requests, host speed credit and character collision, with correction for large discrepancies. This isn't full input replay or anti-cheat. Friendly damage is off; there is no exposed policy switch.
- Host resolves attacks, AI, parry windows, posture, carving, pickups, inventory revisions, sales and station stock. No client damage reports. Players share expedition day, quota, world loot and station availability. Bags, equipment, upgrades and gold are personal; the seller receives the payout, not every player. The guild rate stays bounded to 40-50%. The camp return rules retain survivor healing and dead-player full revival with bonus loss. Guests have session slots, not durable profiles. Connected guest bags follow scene transitions; disconnection attempts to drop items from the active pawn. Recovery mid-load or after host loss is not guaranteed.
- Snapshots target 20 Hz with compact pose clocks, equipment, monsters, loot and positioned cues, not skeletons. Large host frames use bounded Deflate. Listeners evaluate sound locally; footsteps use motion. No voice chat. All active objects and inventory data are still in the snapshots; no interest management. No guest rewind or extension of parry windows.
- Combat playback samples the project's authored pose bank, not just the Animator. The revision changes pose timing, weight transfer, hip and chest motion, feet, counter-arm and recovery rather than adding camera motion. Existing contact sampling follows the animated rig. See Review/Cut, ReturnCut, Sweep, Cleave, Jab, Cross, Hook, Uppercut and Haymaker PNGs. Original above, revised below, seven samples through approximately 70% of the attack or combo handoff, not full recovery recordings.
- DungeonVII.blend is the editable source. The FBX keeps the existing avatar bindings, vertex layout, UVs and character prefab reference. Finger cross sections, rounded ends, palm volume, joint weights and thumb curl were revised without scaling bones. Open, Rest, Loose, Boxing, Grip, Support, Defend, Parry, Pickup, Carry and Interact are reusable poses. Not all have distinct gameplay triggers. HandChecks.txt in Review reports self-intersections at frame 1 in the hand regions, not contacts with equipment or all in-between poses. Compare HandsBefore.png and HandsAfter.png; Review/Palms.png is the Blender view.

## Technical evidence

Unity batch Play Mode tests used a separate .MotionTest copy, Windows development players used real local processes. See project Logs/VIIFinalLab.log (147 combat checks), VIIFinalAngles.log (38 angle checks), VIIFinalSolo.log (25 expedition checks), VIIFinalTour.log (29 Kista checks). Zero reported assertion failures; the tour logged a Judgment parry. Unity Search database exceptions also appeared in editor logs and are not counted as passing tests. The development build starts the rehearsal only when explicitly given -crewTest <index> <total> [-crewLatency <added roundtrip ms>]. Start index 0 and the remaining indexes together in separate processes. Logs and frame captures are not general-purpose benchmarks.

| Players | Added delay | Seed | Rooms, days 1 to 2 | Shared quota after sale | Host bytes per guest at sale |
|---|---:|---:|---|---:|---:|
| 2 | 30 ms | -1810243095 | 12 to 17 | 135 | 1,453,815 |
| 4 | 80 ms | -237147146 | 11 to 16 | 135 | 1,381,983 to 1,382,700 |
| 2 | 150 ms | 1086181893 | 15 to 20 | 135 | 1,540,574 |

Review/Delay*.log contains the compressed runs. Each reported one listener, matching room-center checksums at both stages, the same final quota and no guests left after the test. A room-center checksum is not a full geometry comparison. The 150 ms test showed a 225 ms guest echo at sale including game update latency. The earlier Review/Player*.log runs used uncompressed frames; four players sent about 7.8 MB per guest versus 1.38 MB compressed over roughly 44 s, with different seeds. These are application bytes, not wire traffic or a controlled benchmark.

The rehearsal uses scripted input, positions players, spawns a test monster and forces a boss branch. It calls caravan decisions, forces boss death after observing attacks, and scripts the sale. Both host and guest damaged the same monster and built posture; competing carve starts gave true then false. The first pickup test was two same-frame host calls, not concurrent network input. An initial host-only multiplayer parry attempt missed; see the follow-up below. These are not human playthroughs.

## Standalone correction and retest

The first Windows player advanced the Sovereign's action clock without moving its hand or tip. At 2.42 units, with clear sight and a visibly active defense window, both contact points stayed constant through Reap and Judgment. This was an animation sampling defect, not evidence for a wider parry window. The new Assets/Editor/MonsterPoseBake.cs samples all 74 imported creature clips at 45 Hz into Assets/Resources/Hunt/{Scavenger,Hound,Brute}Motion.bytes and Assets/Resources/Kista/RegentMotion.bytes (about 2.3 MB total). Rebuild these from DUNGEON > Animation > Rebuild creature poses after clip or skeleton edits. PhaseVIIBuild also rebakes them. MonsterMotion interpolates shared local-space samples for both host and replica; roots stay under gameplay control. No collider or parry window expansion.

The development test now reacquires its controller after scene changes, approaches the boss on a guest, reacts to received animation phases with parry requests, and presents the actual Heart drop at eye level for simultaneous guest attempts. An earlier version held a stale controller and aimed at the bottom of the loot collider; these were test fixture defects. Clock delay simulates queued messages, not a network emulator. The boss's scripted final damage is still used.

**Latest Windows evidence:** Review/Baked*.log, build Logs/VIIBank.log. All three runs had matching room counts and room-center hashes, host and guest hit confirmations, exactly one accepted carve start out of two host-side attempts, one network Heart owner, quota 135 on every process, and zero remaining peers after disconnect. Guest parry counts below refer to the active guest and matched the host. The other guests were observers.

| Players | Added RTT | Seed | Rooms | Guest parries | Boss posture | Host bytes per guest |
|---|---:|---:|---|---:|---:|---:|
| 2 | 30 ms | -1273530077 | 14 to 19 | 2 | 110 | 1,499,727 |
| 4 | 80 ms | 1241755872 | 13 to 18 | 3 | 165 | 1,452,671 to 1,453,346 |
| 2 | 150 ms | -2044342858 | 11 to 16 | 2 | 110 | 1,449,358 |

In Baked80 all three guests requested the same physical Heart (-43508). Only slot 1 received it. The host sold the separate crown; slot 1 retained its Heart through the guild sale and the other two guest bags stayed empty. This validates this specific conflict, not every item transaction. Updated Play Mode regression logs VIIBakedAngles, VIIBakedExpedition and VIIBakedTour reported 38, 23 and 29 checks respectively with zero assertion failures. Counts vary by encounter. The 147-check combat lab preceded this creature-only correction.

## Outstanding acceptance work

The rig and poses were inspected in Blender, including a manual timeline spot check on the final file. The Unity contact sheets and game-camera captures are samples, not every angle, speed or frame. The palms are visibly fuller, but the resting spread and thumb opposition in a tight fist still warrant art review. Mesh self-contact does not validate grip against props. Not all parry, equip or traversal transitions have an individually reviewed clip. Not delivered: a dedicated interactive hand review scene, full before/after movies or verified four-person animation smoothness. A separate manual Windows launch reached camp in the log, but two live window captures failed with "unknown or expired node_repl continuation"; the party buttons were not manually verified.

Remaining: a human-driven end-to-end route, shared posture break from alternating players, remote gear and station coverage, contested network carving and sales, disconnect during transitions, movement and audio quality at real network distances, sustained performance/GC profiling, jitter/loss, separate hardware and Internet. No public matchmaking, cloud sign-in or security changes. The scripted tests are sufficient for an internal local test build, not full Phase VII sign-off.

## File inventory

- New Assets/Scripts: DungeonParty, PartyLink, PartyActions, PartySnapshots, PartyRehearsal (development only), NetworkTraveller.
- Changed Assets/Scripts: AudioCuePlayer, CampGuildSummaryUI, CaravanZone, Carvable, CombatController, DungeonGait, ExpeditionTable, GoldUI, Health, HuntSpawner, InteractionPromptUI, Inventory, InventoryPanel, KistaSovereign, KistaWorld, LiveCharacterAnimation, LootLookUI, MeleeContact, MonsterBrain, MonsterMotion, PlayerAttack, PlayerDeathHandler, PlayerFoley, RunManager, WeightUI.
- Assets/Editor: CombatLabCheck, PhaseVIIBuild and PhaseVIIReview. CharacterValidation/DungeonMotion.fbx, Resources/DungeonCombat.bytes and Resources/ExpeditionUnlit.mat under Assets, plus Unity metadata. Build tooling assumes the sibling test-project layout. No paid assets or new network packages.
- Art/PhaseVII: hands.py, performance.py, timing.json, inspection.py, check.py, intermediate KistaHands.blend, final DungeonVII.blend, exported FBX and combat data, comparisons, Review evidence and Test build. KistaPerformance.blend is an earlier draft.

## Documentation consulted

[Unity 6000.4 .NET](https://docs.unity3d.com/6000.4/Documentation/Manual/overview-of-dot-net-in-unity.html), [TCP clients and listeners](https://learn.microsoft.com/en-us/dotnet/fundamentals/networking/sockets/tcp-classes), [Multiplayer Center 1.0](https://docs.unity3d.com/Packages/com.unity.multiplayer.center@1.0/manual/index.html), [Unity services](https://docs.unity.com/). Multiplayer Play Mode and Animation Rigging were not installed runtime dependencies. The legacy multiplayer documentation host and latest Blender animation, armatures and weight paint pages were not accessible during the audit. No third-party motion files were imported.
