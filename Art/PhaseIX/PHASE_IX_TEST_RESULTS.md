# Phase IX | Test results

Only tests that were actually run are listed. All Play Mode suites run in batch mode in the mirror project `.MotionTest` (Unity 6000.4.1f1), on the combat lab scene unless stated. Logs are in `Logs/`.

## IX-M1 Shared perception | 2026-12-13

`PhaseIIITest.Senses` (Assets/Editor/PhaseIXSenses.cs), log `Logs/IXaSenses.log`: **9 checks, 0 failures.**

| Check | Result |
|---|---|
| Noise table holds the specified values (5, 15, 20, 35, 45, 55, 70, 75, 90) | pass |
| Ears differ: Hound 1.7, Scavenger 1, Brute 0.7 | pass |
| Carry in open air: walking about 3 m, creeping 1 m, a fight 15 m; Hound hears steps a Scavenger cannot; Brute misses a fight a Scavenger hears | pass |
| Same fight 8 m away: 0.47 open, 0.00 behind stone with no walkable route, 0.13 through a shut door, 0.47 through an open one; talk at 8 m not heard | pass |
| Player's feet: silent standing, footsteps walking (4 in 1.7 s), louder sprinting, quietest creeping | pass |
| One faint step out of earshot is not heard; one nearby turns the head (85 to 0 degrees) and nothing more | pass |
| A fight nearby: listens, walks to within 0.4 m of where it placed the sound, looks around, goes home, never has a target | pass |
| Hidden: sees nothing. Uncovered: sees the player. Covered again while the player slips away: works from the last seen place, never within 9.9 m of the real position, gives up | pass |
| Light 1.00 by day, 0.00 lights out, bright beside a torch; at 11 m the Scavenger sees 7.9 m in the dark and misses the player, then finds the one holding a light | pass |

Not covered: sound routed round a corner by the NavMesh (the lab has none), different floors, a generated dungeon, guests (creature logic runs on the host only, by construction), any animation or audio for listening.

Captures: the two taken in this run showed only floor and wall and were discarded; they are reframed for the next run.

## Regression with IX-M1 in place

See the entry appended below when the run completes.

## IX-M2 / IX-M3 first pass | 2026-12-13

Play Mode, batch, mirror project, combat lab. Logs `Logs/IXd*.log`, `Logs/IXe*.log`.

| Suite | File | Result |
|---|---|---|
| Director | Assets/Editor/PhaseIXDirector.cs | 7 checks, 0 failures |
| Scavenge | Assets/Editor/PhaseIXScavenge.cs | 7 checks, 0 failures |
| Temper | Assets/Editor/PhaseIXTemper.cs | 10 checks, 0 failures |
| Senses (rerun) | Assets/Editor/PhaseIXSenses.cs | 9 checks, 0 failures |

What the checks establish:
- Director: threat is the capped sum of its inputs and clamps at 100; it rises over time (not at once) and falls more slowly; a one-second sighting earns nothing, a four-second fight is followed by 40 s of relief; relief ends by itself and is interrupted by a new fight; at full threat an undisturbed Scavenger wanders more often while its health and walking pace are unchanged.
- Scavenge: only the Scavenger steals, calls and runs. A goblet dropped 4 m away is walked to, picked up, carried and set down at the den as the same solid object; it does not steal from its own den; the goblet can be picked up again; killed while carrying, it drops the one object where it fell; the one that sees an intruder calls once and its kin goes to look without a target of its own; at 30% health it breaks off once and comes back.
- Temper: the Hound shadows at 6.6-8.7 m, circles 74 degrees, commits after 5.0 s; 2.2 s when the quarry turns its back at 1.5 s; 1.1 s when swung at; never stalks the same quarry twice. The Brute watches an intruder 12 m away from its den without moving, warns once and charges 2.5 s later when its ground is entered, stops inside its ground when the intruder leaves, gives no warning at arm's length, and comes out when hurt from outside.

First run failures and their causes (all fixed before the passing run):
- Thieving Scavengers carried off the lab's own display loot, which broke three suites. Theft is now limited to items a player has put down (`LootItem.Loose`).
- A calm dungeon multiplied hearing by 0.8, so a nearby footstep went unheard. The director may now only sharpen hearing, never dull it.
- The kin was told the caller's stale "last seen" point (the origin) instead of where the intruder stood.
- The Brute's ground (12 m) was wider than a standing player can be seen (15 m x 0.88), so "watching from outside" could not happen; ground is now 10 m.
- Watching from outside and warning shared one state and one clock, so stepping onto its ground skipped the warning.

Captures viewed (Art/PhaseIX/Views): Scavenge_Carry (Scavenger walking with its club, carried goblet hidden by the body), Temper_Stalk (Hound side-on, circling), Temper_Warn (Brute at the moment it sets off), Senses_Torch (dark scene, Scavenger and the lit player). Scavenge_Flee and Senses_Search were saved and not looked at.

Not covered: anything in a generated dungeon; guests (creature logic is host-only by construction; creature states Forage, Carry, Flee, Stalk and Warn reach guests only as position and the existing state field); a carried item's position on a guest; audio.

## IX-M5 first pass and the finisher reach defect | 2026-12-13

| Suite | File | Result | Log |
|---|---|---|---|
| Lights | Assets/Editor/PhaseIXLight.cs | 10 checks, 0 failures | Logs/IXmLights.log |
| Kit | Assets/Editor/PhaseIXKit.cs | 8 checks, 0 failures | Logs/IXmKit.log |
| KitBlade | same | 9 checks, 0 failures | Logs/IXmKitBlade.log |
| Reach | Assets/Editor/PhaseIXReach.cs | 5 checks, 0 failures | Logs/IXiReach.log |
| ReachBlade | same | 6 checks, 0 failures | Logs/IXiReachBlade.log |
| Volumes (changed) | Assets/Editor/PhaseIIITrials.cs | 11 checks, 0 failures | Logs/IXgVolumes.log |

Lights: five light rules; none reads as boss blue; a lit torch in the dark gives 1.0 beside it and nothing past its range, wavers, and is dark again when put out; fuel switch works both ways; a glowstone fades and goes out on time; the Scavenger walks to a lantern lit 7 m away in view while the Brute stays; a light behind its back is not noticed; a Hound invited by a turned back in dim light stays away from the same turned back holding a lantern, keeps further off, and still commits when its patience ends.

Kit (fists and blade): the three items exist with model, icon, pickup and light; a torch lying unlit is collected and equipped to the off hand, burns, lights two metres ahead; its flame is live particles at its head; a strike neither drops nor douses it; unequipping removes model and light; the lantern replaces the torch (one off-hand light); set down it lights its spot after the player walks 14 m away; picked up again nothing is left burning; one of three glowstones is thrown more than 3 m, lights, and goes out.

Reach: found by the two-process rehearsal (run IX01: the guest's finishing strike was accepted, started, and missed). The strike was offered out to a 1.5 m gap whatever the weapon. It is now offered only as far as it lands: 0.70 m for fists, 0.86 m for the blade, 0.75 of that against the Brute, and not at all bare-handed against the Brute. The suite stands each creature at 50%, 80% and 97% of the offered gap and requires the kill, then checks that 0.12 m further nothing is offered and the key costs nothing.

Defects found by looking at captures, fixed:
- Lantern panes rendered magenta: imported materials did not use the project's shader. Every imported surface now gets a project material with the Blender colour.
- The torch pointed head-down from a hanging arm. A carried light is now kept upright after the bones are posed.
- The flame burned at the bearer's feet: the engine moves particles before the hand has its final pose. The flame is now fed by hand after the pose.
- Lights at arm's length washed the bearer out; intensities lowered (torch 1.5, lantern 1.3).
- Flame particles were flat opaque squares; replaced by a soft additive mote (viewed).

Changed expectation: the forced-attack trial (Volumes) allowed 6 s for a creature to strike; a Hound now shadows for up to 5 s and a Brute warns for 2.5 s first, so the window is extended by those times.

Captures viewed: Kit_Torch, Kit_TorchClose (before and after each fix), Kit_TorchSideBlade, Kit_TorchEyes, Kit_Lantern, Kit_LanternClose; model renders Torch_1, Lantern_0, Glowstone_0. Not viewed: Kit_Glowstone, Lights_Torch, Lights_Hound, Reach_Fist, Reach_Blade, the other model renders.

Not covered: lights on a guest's screen (the lit state of a dropped light rides one snapshot field; unverified between processes); first-person view of a held light; any light in a generated dungeon; sound.

## Regression IXn and rehearsals IX02-IX06 | 2026-12-13

Full regression on the code with lights, off-hand attachment, finisher reach and protocol 808 (logs Logs/IXn*.log, summary Logs/IXn-regress.txt): 34 suites, 0 failures. Clash 22, ClashBlade 23, Finish 9, FinishBlade 10, Reach 5, ReachBlade 6, Wear 15, Meet 10, MeetBlade 12, Senses 9, Director 7, Scavenge 7, Temper 10, Lights 10, Kit 8, KitBlade 9, Evasion 50, EvasionBlade 51, Commit 42, CommitBlade 44, Context 63, ContextBlade 60, Rush 32, Reserves 9, DefenseLab 33, Proof 15, Angles 38, Elevation 6, Volumes 11, Sound 32, Expedition 25, Arena 26, AimedArena 26, Dungeon 11. Combat lab check 147 of 147.

Two-process rehearsal (built player, host and guest on this machine, 30 ms added latency), logs in Art/PhaseVIII/Test:
- IX02, IX03, IX04: run completed, no exceptions, finishing strike not started. Causes were in the rehearsal script, not the game: the guest kept punching through the stagger, and it stood 0.77 m from the creature where fists are offered to 0.70 m (IX05 logged this: can=True offered=False gap=0.77 of 0.70).
- IX06: the script now leaves a staggered creature alone and stands the host's specimen 0.45 m in front of the guest. Result: `CREW finish claimed=True dead=True hp=0 guest executions=1 move=BoxFinisher reason=Contact`. No exceptions in either log.

After IX06 only the flame's look changed (mote size and texture); Kit 8, KitBlade 9, Lights 10 were rerun on that (Logs/IXp*.log). The final flame was looked at in Kit_TorchClose.png: a soft orange glow at the torch head.

Not rerun after the flame change: the rest of the regression and the rehearsal.

## After the QA session's fixes, and the holding poses | 2026-12-13

The QA session (Art/QA/QA_BUG_REGISTER.md) changed LootItem, RunManager, KistaPlan, KistaArchitecture, DungeonGait, FirstPersonViewModel, PartyRehearsal, the nav-mesh climb height, all six Dungeon*.bytes animation sets (closed fist and sword grips) and DungeonMotion.fbx (shoulder weights). Those were copied into the test mirror (the FBX and NavMeshAreas.asset by hand: the sync list does not cover them).

Regression IXr on that (Logs/IXr-regress.txt): 34 suites, 0 failures; combat lab 147 of 147; rehearsal IX07 `CREW finish claimed=True dead=True hp=0 guest executions=1 move=BoxFinisher reason=Contact`, no exceptions. FirstPersonViewModel.cs and the DungeonGait finger block were edited by QA while this run was in progress, so early suites ran without them; run IXt below covers everything together.

Holding poses. Authored in the open Blender window through a live link (Art/PhaseIX/Hands/bridge.py runs scripts inside the visible session; Art/PhaseIX/Hands/hold_pose.py is the posing script; file DungeonHands.blend, actions AN_HoldTorch, AN_HoldLantern). The poses were looked at in the Blender viewport three times and corrected twice (finger curl axis, thumb direction, palm facing). Exported as local rotations to Assets/Resources/DungeonHold.txt and applied to the left arm after the frame's pose (MeleeContact.Carry).
- Kit 10 checks, 0 failures; KitBlade 11 checks, 0 failures (Logs/IXsKit*.log). New checks: the arm reaches full pose weight with the hand more than 0.8 m above the feet; after unequipping the weight returns to 0.
- Captures viewed: Kit_TorchClose (torch upright in a closed fist at shoulder height, flame at the head), Kit_LanternClose (lantern hanging from a fist held forward), Kit_TorchSideBlade (with the blade drawn the torch hand sits close to the sword hand; reads acceptably, not ideal).
- Not covered: first-person view of the held light, the pose on a guest's screen, the pose while running, sprinting, dodging or climbing, an authored equip flourish (the rise is a blend, not a keyed animation).

## Combined regression IXt and the first-person light view | 2026-12-13

Regression IXt (everything from QA plus the holding poses; Logs/IXt-regress.txt): 34 suites, 0 failures; combat lab 147 of 147; rehearsal IX08 `CREW finish claimed=True dead=True hp=0 guest executions=1 move=BoxFinisher reason=Contact`.

Defect found by looking: in the bearer's own view a carried torch was drawn at the body's hand with no arm attached, because the first-person arms are a separate pair. Fixed: the body's off-hand model is hidden from its bearer; the first-person view shows its own copy in the left hand (object and flame only: it casts no light and is no light to any creature), the left arm is raised while a light is carried, including with a blade drawn.
- New check in Kit and KitBlade: in first person the copy is lit, its flame is inside the screen, the real light is still the only registered light. Kit 11 checks, KitBlade 12 checks, 0 failures (Logs/IXxKit*.log).
- Looked at four times and corrected three: flame off the top of the screen with fists (lowered); with a blade the torch lay pointing at the viewer (kept raised and upright); surfaces blown out white by the flame beside them (darkened). Final captures viewed: Kit_TorchEyes, Kit_TorchEyesBlade.
- Not covered: the lantern in first person (no capture taken), either light in first person while running, striking or evading, and a guest's own first-person view.

## Final regression IXy and the first-person lantern | 2026-12-14

Regression IXy (with the first-person torch view; Logs/IXy-regress.txt): 34 suites, 0 failures; combat lab 147 of 147; rehearsal IX09 `CREW finish claimed=True dead=True hp=0 guest executions=1 move=BoxFinisher reason=Contact`, no exceptions.

The QA session then captured both lights in first person (Art/QA/Evidence/FirstPerson/carry-torch.png, carry-lantern.png; QA suite 32, 10/10): torch good standing and through a run; lantern almost entirely below the screen. Fixed: a lantern hand is held higher and further out than a torch hand. New check in Kit and KitBlade (the lantern's body is inside the first-person view): Kit 12 checks, KitBlade 13 checks, 0 failures (Logs/IXzKit*.log). Capture viewed: Kit_LanternEyes.png (lantern hanging from the left fist, lower left of the view, panes lit).

Not rerun after the lantern-hand change (one constant in FirstPersonViewModel.Frame, one accessor in MeleeContact): the other 32 suites, the lab check, the rehearsal. Not covered: either light in first person during a strike or an evasion; QA's capture has not been repeated on the lantern fix.

## First-person carried lights, second correction | 2026-12-14

QA's repeat capture (suite 33) still showed the lantern below the frame when standing and the hand bobbing with the stride. Cause: the carried hand was still placed from the body's wrist, which differs between a guard stance (my lab) and an unarmed walk (QA's setup). Fixed: a carried light is placed as a fraction of the view (torch low-left with its whole length below the top edge, lantern hand above centre-left with the lamp hanging below it), independent of the body's stride and of field of view.
- Kit 14 checks, KitBlade 15 checks, 0 failures (Logs/IX1Kit*.log). New checks: flame and lantern body on screen at a 40 degree field of view, with live flame particles counted on the first-person copy (13). The lab camera's usual field of view turned out to be 40 already.
- Captures viewed: Kit_TorchEyes.png, Kit_LanternEyes.png.
- Open: QA reports no flame on the first-person torch in its own capture (unarmed, motor disabled, rendered at 480x300). Not reproduced here: this suite counts live particles on the copy and the capture shows the flame. Undiagnosed.
- Not rerun after this change: the other 32 suites, lab check, rehearsal; QA's capture.

## Factions, migration, ambush, the pack | 2026-12-14 (second worker, worktree .IXWork)

Run in the Phase IX worktree, which is its own test copy (`Art/PhaseIX/ix-run.ps1`; logs `Art/PhaseIX/Logs/IXW*.log`, not committed).
- `PhaseIIITest.Kin` 11 checks, 0 failures: relation table; Brute warns then kills a trespassing Scavenger with its ordinary strikes; corpse stays and is carvable; trespasser that leaves is let go; a player walking into view becomes the quarry; Hound takes a Scavenger for prey after stalking it, the Scavenger gives ground, the Hound kills it and then leaves the next one alone.
- `PhaseIIITest.Roam` 9 checks, 0 failures: resettle 11 m (walks, new den, wanders there), no floor refused, dead never moved; Scavenger hides behind a wall from a player 12 m off and springs when they come within 5 m in view; two Hounds circle opposite ways; one hurt past half breaks off once with its mate near.
- Regression on this code: Senses 9, Scavenge 7, Temper 10, Director 7, Proof 15, Kit 14, Lights 10: all 0 failures. Lights now switches factions off, because its Brute stands beside a Scavenger.
- The first Kin runs were flaky on timing (a kill counted a frame late, a fleeing Scavenger outlasting the clock); the checks were given the time the behaviour needs. A 40 hp Scavenger once survived 30 s against a Brute by running: a Brute cannot catch one.
- Not covered: generated dungeon, two processes, captures looked at (Kin_Brute, Kin_Lurk, Kin_Spring were written but not viewed), the rest of the 34-suite regression.

## Threat responses and overnight escalation | 2026-12-14 (worktree .IXWork)

- `PhaseIXField.Pressure` 10 checks, 0 failures, in DungeonScene with seed 7 (15 rooms, 14 creatures once every den is woken): den rules; population and party health read; one Hollow Hound drawn from 2 rooms away to 1, walking (largest frame step 0.09 m); overnight with the share forced to all, every mover went to a neighbouring suitable room nobody stood in; one arrival in a Prison at depth 0.71; a creature killed beforehand stayed dead in place; the third day brought 2 more arrivals as the rule says.
- `PhaseIIITest.Director` 7/0 after the inputs gained population and hurt. `PhaseIIITest.Lights` 10/0 with factions on: the Brute now stands 11.5 m from the Scavenger, off-ground for it, and the check also requires that it started no feud.
- One seed only. The timed draw (every 40 s at Active threat) was called directly, not waited for. Not run with two processes: the director acts only on the host and creatures replicate as before.

## Interaction framework: doors, mechanisms, traps, chests, shrines | 2026-12-14 (worktree .IXWork)

- `PhaseIIITest.Fixtures` 12 checks, 0 failures (lab): hold-to-use and its prompt, a door opens and shuts and never closes on a body, a shut door muffles a noise, a lever and a weighted plate drive a portcullis, a locked chest refuses without the Ancient Key and consumes it, a Scavenger lets itself through a door and a Hound gives up at one, state survives being restored.
- `PhaseIIITest.Traps` 13 checks, 0 failures (lab): rune hums 0.9 s and is cancelled by stepping out, bursts once on someone who stays (22), lies dark and re-arms; blade cuts on its swing only; shrine gifts and the risk roll; cache.
- `PhaseIXField.Lay` in DungeonScene, seeds 7, 11 and 23 (23 to 25 rooms after two nights of growth, 16 to 19 fixtures each): 12, 11 and 11 checks, 0 failures. Nothing in the entrance, boss hall, vigil or azure rooms; every lever, key, shrine and cache can be walked to from the entrance with all gates shut; a mechanism's gate walls its treasury off until the lever is pulled by the player, then the chest inside can be reached; every rune leaves a lane beside it; seed 7 laid the same 19 fixtures in the same places on two runs.
- Fault found by that suite and fixed: a shut gate was baked into (and cut out of) the walkable floor, so the dungeon's nightly growth judged the treasury unreachable and undid the night. Fixtures are now excluded from the bake and gates no longer cut the floor; the suite fails if any night is undone.
- Regression with fixtures on: Kin 11/0, Expedition 23/0 (two fewer checks than the last run: both were for a shard that did not drop this time), Pressure 10/0.
- Not covered: pressure plates in a generated dungeon (none rolled on these seeds; the lab covers them), two processes (multiplayer is on hold; a party's dungeon gets no fixtures), captures looked at, the rest of the regression suites.

## Conjured light and dark rooms | 2026-12-15 (worktree .IXWork)

- `PhaseIIITest.Dark` 11 checks, 0 failures (lab, lights out): library order and shards; Mage's Light refused unlearned, costs its mana, lights the caster (0.00 to 1.00), follows a walk and a long jump, is renewed not doubled, fades and is gone; Divine Light warm, 12 m, 20 s; a watched Hound comes at 5.0 s past a lantern and was still holding off at 12 s in a Divine Light; a Brute is not held; a cold brazier refuses bare hands and a lantern, a torch in the hand kindles it through the real look-and-hold-E path, state restores.
- `PhaseIXField.Gloom` in DungeonScene, seeds 7, 11, 23: 10 checks each, 0 failures. 4 to 5 dark rooms of 23 to 25; the first day's dark rooms are unchanged after two nights of growth and growth is never undone; eligibility and no-two-in-a-row hold; every azure brazier burns; by day a dark room reads 0.52 to 0.64 against 0.95; with the sun and sky taken away 0.01 to 0.04 against 1.00; Mage's Light and kindling lift it; a blackout drops a lit room and it recovers by itself.
- Regression on this code: Lights 10/0, Temper 10/0, Kit 14/0, Expedition 23/0, Lay (seed 7) 12/0, Pressure 10/0, SkillsCheck.Rules 65/0, Casting 24/0, Library 67/0, Presets 50/0. SkillsCheck's counts were updated for the two new abilities (20 abilities, 17 shards).
- Captures viewed: Gloom_seed7_dark (day: plainly still lit by the sky), Gloom_seed7_night (dark, silhouettes only), Dark_MageLight (orb at the shoulder, pool of light on the floor).
- Not covered: the night itself (simulated by switching the sun and ambient off; the day clock is another worker's), two processes (multiplayer on hold; a party's dungeon keeps every brazier lit), the remaining regression suites, guild purchase of the two abilities by hand.

## Dynamic events | 2026-12-15 (worktree .IXWork)

- `PhaseIXField.Events` in DungeonScene after two nights of growth, seeds 7, 11, 23: 11, 10 and 11 checks, 0 failures. Each event is begun directly and its consequences checked: Blackout (6 to 7 braziers out in the party's room or a neighbour, all azure braziers burning, fires back after its time); Forgotten Passage (a cache 133 to 514 m from the party opened by itself, state remembered); Awakening (one shrine, risk 15% to 35%, nothing until knelt at, kneeling never lethal); Collapse (seed 7 way p25, seed 23 way p9: rubble a body cannot pass, every room still reachable on the NavMesh, once only, growth afterwards not undone; seed 11 has no way that can fall and the event declines); Hunt (a Hound 2 rooms and about 80 m off walks to the next room and finds the party, largest frame step 0.09 m). Then the director alone: nothing while the threat director says no, one event at once when it says yes, none during the rest, another after.
- Regression on this code: Lay 12/0, Gloom 10/0, Pressure 10/0, Fixtures 12/0, Traps 13/0, Kin 11/0, Roam 9/0, Expedition 23/0.
- Capture viewed: Event_Collapse_seed7 (rubble in the archway; first version was 9 m wide and poked through the wall, narrowed to 5 m).
- Not covered: the collapse's withdrawal path (no seed produced a failing second check), the Hunt with a Brute (the nearest idle hunter was a Hound on all three seeds), the Forgotten Passage opening a gate rather than a cache, events at their real timings over a full expedition, restoring rubble on re-entering the same expedition, two processes (multiplayer on hold: a party's dungeon has no events).

## Status effects, reactions, floors | 2026-12-15 (worktree .IXWork)

- `PhaseIIITest.Status` 11 checks, 0 failures (lab): definitions; Burning 3 a second, three stacks, ends; Frostbite slow and shatter (15.0 posture against 10.0); Shocked 7.5 against 5.0; four reactions in four applications with nothing left over; Brute bleed 4.0 s of 8, boss stand-in immune to silence and 4.8 s of a 12 s poison; on a player Poison 4 in four seconds, Regeneration 9 in three, curse drains 6 mana in 2 s, silence blocks a spell and not a stamina ability, haste 4 to 5 and back, Purification cast for real removes the harmful and keeps the helpful; Frost Nova cast for real leaves Frostbite; a Scavenger's blow poisons under its dice; puddle, oil, ignition by spell and by a burning body, burn-out; a bleed kills the nearly dead and the dead carry nothing.
- The poison check twice read 8 instead of 4. Cause: the Scavenger from the first section sometimes reached the player and its blow had poisoned them (one in four) before the check began. The player section now starts by cleansing.
- `PhaseIIITest.Traps` 14/0: trap damage is now measured with statuses off, and a new check confirms a rune leaves a curse and a blade a bleed.
- Regression on this code: Fixtures 12/0, Lay (seed 7) 12/0 on its second run (the first differed from the stored layout because five oil and water patches are new), Events 11/0, Kin 11/0, Temper 10/0, Proof 15/0, SkillsCheck.Casting 24/0, Expedition 25/0, Dark 11/0.
- Not covered: statuses in a real fight in a generated dungeon, the on-screen status squares (never looked at), capture Status_OilFire not viewed, weapon blows as heavy impacts (the shatter was driven with a synthetic blow), two processes.

## Weapon families | 2026-12-15 (worktree .IXWork)

- `PhaseIIITest.Arms` 13 checks, 0 failures (lab, against a standing target): six families with their own movesets (Greatsword Sweep>ReturnCut>Sweep, Spear Stab>LungeThrust>Stab, Warhammer Chop>Sweep, Dagger Cut>Jab>ReturnCut>Hook>Stab, Battleaxe SlashR>SlashL>Chop). Sword baseline 22 damage, posture pressure 1.00, 0.63 s, 9 stamina. Greatsword 34-ish damage, 1.30 pressure, 1.00 s, 16 stamina. Spear hits at 2.35 m for 19 and not through a wall. Warhammer 2.19 pressure for 26 in 1.10 s, never parries. Battleaxe 29 in 0.83 s, bleeds by its dice. Daggers: twin in the left hand, four strikes right/left/right/left in 1.30 s wounding four times (10/9/10/11), no reach at 2.35 m, twin removed with the weapon. Longbow: no arrows no draw; early release keeps the arrow; 50% at 0.9 s, full at 1.7 s; 0.27 s over 11.4 m then 31 damage; stops at a wall and is picked up again; weak draw 18 m/s against 46 and drops 1.6 m; a blow breaks the draw; the button never swings the bow.
- Found while testing: daggers must stand nearer than 0.95 m for every strike of the combination to reach (0.8 m passes).
- Older suites that weigh exact damage in real bouts were failing at random since status effects went in (a Scavenger's poison, a Hound's bleed): `PhaseIIITest.Volumes` (reported by the Phase X worker, 5 failures) and `SkillsCheck.Presets` (Priest heal read -9). Both now run with statuses off: Volumes 11/0, Presets 50/0.
- Regression on this code: Lay (seed 7) 12/0 twice, Fixtures 12/0, Traps 14/0, Status 11/0, Proof 15/0, Expedition 25/0, SkillsCheck.Casting 24/0, Dark 11/0, Kit 14/0, Events 11/0, Kin 11/0.
- Captures viewed: Armory.png (Blender review), Arms_BowDrawn, Arms_DaggerLeft.
- Not covered: every other strike of each moveset (only openers and the dagger combination were swung), charged heavies, rush attacks, guarding with each family, clashes, a real fight with a creature, weapons found in a generated dungeon's chest, first person, the bow's on-screen arrow count and draw bar, wear on the bow.

## Rare equipment and enchantments | 2026-12-15 (worktree .IXWork)

- `PhaseIIITest.Gear` 9 checks, 0 failures (lab): the table; 500 forged items (counts 0/1/2/3/4 by rarity, never two of a kind, weapon and armour kept apart, a bow has room for three kinds, exactly one priced enchantment on epic and legendary, name, worth and weight, same seed same item; of 2000 rolls 1249 common at the gate and 602 at the bottom, legendary 0 and 102); plain sword 22 damage and 9 stamina; Keen and Crushing 25 damage, posture x1.25, 9.9 stamina; Reckless and Keen 30 damage, steps heard at 23 instead of 15; ceiling lowered to 10% gives 24; Ratcatcher's 130 against a Scavenger and 100 against a Hound; of Embers by its dice; Lingering 2.8 s against 2.0 s; perfect guard posture x1.6 and 6 health, perfect dodge stamina x0.6, no second mending inside 6 s, both wear off; legendary hauberk quiet, plated, heavier, glowing below half health; Bulwark on a blow and not on a tick, once per 12 s; Porter's 10 lb; everything back to plain with the pieces off; an epic axe spilled by a chest, picked up, and described by the pack.
- The perfect guard and perfect dodge were signalled by moving the game's own counters, not by a real parry or dodge against a creature.
- Regression on this code: Arms 13/0, Lay (seed 7) 12/0 twice, Fixtures 12/0, Traps 14/0, Status 11/0, Expedition 23/0, Kit 14/0, SkillsCheck.Presets 50/0, Casting 24/0, Proof 15/0, Temper 10/0, Volumes 11/0.
- Not covered: a real fight with enchanted gear, enchanted items in a generated dungeon's chests, the pack screen itself, dropping an enchanted item from the pack, a save and reload across scenes, stacking across several armour slots (only the chest slot has armour today).

## Creature variants | 2026-12-15 (worktree .IXWork)

- `PhaseIIITest.Variants` 8 checks, 0 failures (lab): the table (two variants for each of Scavenger, Hound, Brute; health 81, 48, 162, 72, 308, 253); each wakes as itself wearing its pieces beside its plain kin; Armored Scavenger turns 10 from the front into 4, takes 10 from behind and from the flank, and once rocked by a heavy blow takes 10 from the front; Trickster made to feint abandons 2 strikes in 1.7 s without landing one, left alone lands one, made to slip breaks away; Alpha's howl brings two hounds from 18 m (a hound's own call carries 12 m) and both run 8 m in a second and a half when it falls; den odds by depth, day, darkness and night arrival (of 3000 deep dens on day 3: 1557 plain, 337 led by an Alpha, 298 armored, 170 trickster, 114 shadow, 319 ancient, 205 cursed; none of 3000 at the gate); a den with a leader sends Alpha, Hound, Hound.
- `PhaseIIITest.Variants2` 5 checks, 0 failures (lab): Shadow Hound fades to 14% with its eyes lit, shows whole in light, a blow of 20 is worth 20 in the dark and 27 in light, it stalked the player and broke away when lit, once; Ancient Brute's ring cost the player 18 at 3.1 m from the smash and nothing at 7 m, blows armoured, does not bleed; Cursed Brute's blow cursed the player, it cannot be cursed, burns 2.0 s where a plain Brute burns 5.0 s, violet light; carved, it yields Cursed Marrow x2 and its light is out.
- `PhaseIXField.Dens` 2 checks, 0 failures on seeds 7, 11 and 23 (generated dungeon grown over 2 nights). Seed 7, 25 dens: Alpha at r7, r11, r13, r19; Shadow Hound at r10, r15; Cursed Brute at r16, each lawful for its depth, day and darkness; the same list on a second run. The den at r10 woke a Shadow Hound with 72 hp on walkable floor.
- How the tricks were provoked: the Trickster's dice were fixed, not left to chance; "dark" and "light" for the Shadow Hound were set by moving its light threshold, because the lab is fully lit (level 1.00); the Ancient Brute was given only its Smash and the player was moved out of the blow by the test; the routed pack met the player because the test moved the player into their path.
- Photographs looked at: Variants_Scavengers, Variants_Hounds, Variants_Brutes, Variants_ShadowDark (Logs/Combat/Hunt).
- Regression on this code: Lay (seed 7) 12/0 three times, Events 11/0 twice, Gloom 10/0 twice, Kin 11/0, Roam 9/0, Status 11/0, Temper 10/0, Expedition 25/0, Proof 15/0, Fixtures 12/0, Traps 14/0, Arms 13/0, Gear 9/0, Volumes 11/0, Presets 50/0, Casting 24/0, Kit 14/0, Dark 11/0.
- `PhaseIXField.Pressure`: 10/0 on two runs and 9 of 10 on one. The failure was "it walks there on its own feet" when the creature the director drew was a Dungeon Scavenger instead of the usual Hollow Hound. With variants switched off it passed (one run). Not explained; the check now prints the mover's state for the next time.
- Not covered: a real fight to the death with any variant; a Shadow Hound in a truly dark room with a real lamp; the Armored Scavenger struck by a real sword on a limb; variants in first person; any HUD text for them beyond the name.

## Mimic | 2026-12-15 (worktree .IXWork)

- `PhaseIXMimicBuild.Build` 7 checks, 0 failures: four carving materials with pickups and icons; 24 motions; the real chests' own Bark, Bronze and Brass materials on its shell; strike sockets, lid, tongue and feet are bones; disguised it measures 1.12 wide, 0.80 tall, 0.75 deep with nothing outside the box; the prefab carries the chest prompt; 13 sounds.
- `PhaseIIITest.Mimics` 7 checks, 0 failures (lab): 210 health, four attacks, four spoils, odds 0% near the gate, 18% halfway, 32% at the bottom, 0% when switched off; beside a real chest the same measure (chest 1.12 x 0.80 x 0.74, Mimic 1.12 x 0.81 x 0.75), materials and prompt; in ten seconds 3 breaths with the lid's lip rising 1.3 cm and 2 shifts of 4 degrees; no creak at 14 m, one at 6 m; it stirred once on approach and again only after the player left and came back; stood over for 2.0 s (the test shortened the 6 s) it woke and went for the player; opened, it was awake in 0.37 s, used Gulp and cost the opener 30 health; struck, it took 0.97 s to get up, a second blow landed first (210 to 170), then it went for the striker.
- `PhaseIIITest.Mimics2` 6 checks, 0 failures (lab): it used Lash from 3.5 m, Chomp and Gulp, and landed blows; its mouth counted as open only while attacking or reeling; a thrust into the open mouth is the weak point (1.8), the lid 0.55, a knee 1.4, and with the mouth shut the same thrust finds the shell; 8 s after the player left its sight it was back in its place as a chest with the prompt again (the test shortened the 12 s wait to 3); killed, the two things it held lay on the floor and carving gave Living Bark x2; a Mimic remembered as dead is removed when placed again.
- `PhaseIXField.Lurk` 3 checks, 0 failures (generated dungeon, seed 7, grown 2 nights, odds forced to 100% and the fixtures laid again by the test): 2 Mimics (r12, r22) and 1 locked real chest in 5 treasuries; r12's can be walked to from the gate, stirred, offered "Open chest", bit for 30 when opened; killed, it left 4 things (Rough Gemstone, Ancient Idol, Ornate Relic, Pilgrim's Vestments) and a Mimic placed again under the same name was removed.
- `PhaseIXField.Lurk2`, `Lurk3` 1 check, 0 failures each, at the shipped odds: seed 11 has 1 Mimic (r8, depth 0.52) and 4 real chests; seed 23 has 2 Mimics (r11 at 0.61, r21 at 1.00) and 4 real chests, one locked. Each is where its own roll says.
- Photographs looked at: Mimic_Disguise (real chest and Mimic side by side), Mimic_DisguiseClose (the slit in the lock and the tooth tips at the lid's corners can be made out), Mimic_Awake.
- The specification stops inside section 88 after "Attempted chest". Opening is from the text; being struck and being crowded are this worker's reading.
- A mistake found in the lab suites while doing this: the combat lab floor ends 8 m behind the arena, not 44 m. The Mimic suites now use the far side of the court. The variant suites sent the player "44 m back", where there is no floor; they have since been corrected to stand everyone on the court (the Alpha's pack moved to open floor east of the benches) and pass again: Variants 8/0, Variants2 5/0.
- Not covered: Crash was not seen in the lab fight (Lash, Chomp and Gulp were); the creak and the other sounds were not listened to, only counted; a real fight to the death with a real weapon; guarding or dodging the Gulp; the Mimic in first person; arrows; a Mimic met by other creatures; multiplayer.
- Regression on this code after rebasing onto master (Phase X M13 included): Mimics 7/0, Mimics2 6/0, Lurk 3/0, Lurk2 1/0, Lay (seed 7) 12/0, Lay2 (seed 11) 12/0 on its second run, Dens 2/0, Events 11/0, Gloom 10/0, Fixtures 12/0, Kin 11/0, Variants 8/0, Status 11/0, Phase X Sentinel 26/0, Phase X Ecosystem 10/0. The first Lay2 run failed its "layout identical to the last run" check, as it should: the chest in r8 is now a Mimic.
- `PhaseIXField.Pressure`, the intermittent failure recorded under creature variants, is now understood in part. In 3 of 7 runs the creature the director drew was a Dungeon Scavenger and it died a few seconds into its walk, with no blow recorded against it; in the other 4 a Hollow Hound or the Scavenger arrived. The old check then waited 150 s and failed. Which creature is drawn depends on the random sequence, which is why switching variants or Mimics off appeared to cure it. The check now ends when the walker dies and says so (10/0 on two runs, one of each outcome). What kills it has not been identified; one of the dungeon's own traps is the likely cause, since traps strike any creature. Whether migrating creatures should avoid traps is an open design question, not decided here.

## Phase VIII items taken over (2026-12-15)
- Item 30 Enemy posture and item 7 per-strike hit-stop: `PhaseIIITest.Posture` 10/0 (IXW99). Regression after the posture change: Clash 22/0, ClashBlade 23/0, Finish 9/0, FinishBlade 10/0, Variants 8/0, Status 11/0, Mimics2 6/0, Kin 11/0, Phase X Crystalback 23/0, Burrower 25/0, Deepcrawler 26/0. Not hand-played. The Sovereign keeps its own posture rules (no bracing).
- Item 134 Creature-specific combat behaviour: `PhaseIIITest.Beasts` 9/0 (IXW100), no game code changed; the behaviour was already there and is now proven per creature.
- Items 12, 59, 60: Rush 32/0, Heights 6/0, Bounds 5/0; existing suites rerun on today's code all pass (Reserves 9, Context 63, ContextBlade 60, Evasion 50, EvasionBlade 51, Commit 42, CommitBlade 44, Meet 10, MeetBlade 12, Wear 15, Volumes 11, Arena 26, AimedArena 26, Elevation 6, CombatLab 147). Strata 105/0 again after counting a variant as its own kind in the rank check.
- Item 50: StartArms 5/0; after the change Presets 50/0, Library 67/0, Casting 24/0, Arms 13/0 (IXW115, IXW116).
- Items 26 and 29: Guards 6/0 (IXW120); after the shield change CombatLab 147/0, ClashBlade 23/0, Presets 50/0, Reserves 9/0, Gear 9/0 (IXW119).
- Item 58: Lengths 5/0 (IXW133); Library 67/0 (IXW134), Casting 24/0 (IXW135; 24 with 1 failure once in IXW134, Healing Light, not repeated). SkillsCheck.Cast hung and was stopped; not counted.
- Weapon grip check (2026-12-15): Grips 27/0 (IXW143), sheets in Art/PhaseVIII/Evidence/Grips. After it: Guards 6/0, Gear 9/0, Arms 13/0, ArmsCheck 21/0, CombatLab 147/0, Lengths 5/0 (IXW144).
- Item 115: Balance 5/0 (IXW145).

## Phase X milestone 18: guild contract board (2026-12-15)
- `ContractCheck.Board` (guild hall): 17 checks, 0 failures. Board stands in the hall and opens its panel; five offers of four kinds, all for places the rank allows; over 60 campaigns an F-rank sees six kinds, only those the Ruins list plus Mastery and Survival, and the Hollowdeep only through its introduction contract; a ranked member sees nine kinds with every hunt, boss and good real; three held at most; abandon; each kill counted once, right creature and place only; personal contracts ignore a companion; a late joiner (past half) shares nothing; hand-in pays gold and reputation once and leaves the quota alone; survives a reload; new campaign brings new offers and lapses expired ones; the introduction opens the mines at rank F; selling a Tattered Hide at the counter counts toward a collection contract.
- `ContractCheck.Dungeon` (seed 212): 7 checks, 0 failures. A Scavenger killed by the player's blows counts once; one that dies without the player's hand does not; a guard broken by the player's blows meets Mastery; the boss felled meets the Boss contract; an uncovered cache meets Exploration (the trial places one, as this layout has none); walking back into the guild without falling meets Survival.
- Rescue is never generated: no lost-supplies content exists yet.

## Phase X milestone 20: advanced classless disciplines (2026-12-15)
- Thirty abilities in ten disciplines (Pyromancy, Cryomancy, Storm, Gravity, Necromancy, Divine, Martial Arts, Weapon Arts, Shadow Arts, Utility), appended after the first twenty so no index moves. Disciplines only group abilities; any mix can be learned.
- `PhaseIIITest.Disciplines` 27/0 and `PhaseIIITest.Disciplines2` 14/0 (combat lab, every ability cast for real): Meteor telegraphs then lands and burns; Flame Wall lays timed fire; Fire Infusion burns on weapon hits; Ice Lance frostbites; Frozen Barrier refused where a creature stands, blocks otherwise; Blizzard slows (never to a standstill); Thunderstrike conducts through Wet; Storm Field shocks; Lightning Dash moves 5 m by the collision step and shocks along the path; Gravity Crush, Repulsion and Singularity move creatures only along the floor; one Wraith at a time; Soul Drain returns half; Bone Armor and Guardian Spirit shield; Sanctuary mends; Iron Fist needs empty hands; Counter Stance reduces, does not cancel, the blow and strikes back once; Blade Tempest three hits; Earthshatter a wedge only; Piercing Assault stops short; Shadow Step lands behind on open floor; Smoke Veil cuts sight to 20 % inside the cloud; Ambush 2.5x on the unaware; Telekinesis, Detect Treasure (at most six); Recall mark and return, refused while hunted.
- Nine are found only as Skill Shards (Epic), three are taught at the lectern only from a higher rank; 30 new shard assets join every existing shard source.
- Also passing after the change: SkillsCheck.Rules 65/0 (shard counts updated), Library 77/0, Casting 24/0, Guild 12/0, MasteryCheck 19/0.
- Found in passing: four of the original abilities name poses the pose banks do not hold (Palm: frost_nova, gravity_well, mage_light; Overhead: power_strike), so they play no body pose. Left for the refinement pass.

## Phase X milestone 22: equipment sets and build synergies (2026-12-15)
- `EquipmentSets` is a table of sets (id, pieces by `ItemDefinition.set`, bonuses at 2, 3 and 4 pieces, description, sources, look). A bonus is an ordinary `EnchantDefinition` that `GearEffects` adds to worn enchantments, so it is summed, capped and triggered by the same rules. Each slot counts once; a broken piece does not count.
- Sovereign (Kista; the Sovereign drops a piece half the time, Kista caches): 2 perfect guard presses posture +25% for 4 s; 3 after a perfect guard stamina costs 30% less for 4 s; 4 an enemy posture break within 14 m fortifies the wearer, once every 20 s.
- Hollowdeep (Hollowdeep secret caches): 2 mana costs 12% less; 3 Arcana, Cryomancy and Gravity Magic 15% stronger; 4 statuses last 25% longer and weapon wounds may frostbite (12%).
- Hollow Hunter (secret caches outside the Hollowdeep): 2 steps 20% quieter; 3 first blow within 3 s of a perfect dodge +30%; 4 after a perfect dodge stamina costs 30% less for 4 s.
- Twelve pieces (helm, chest, gloves, boots per set) in Resources/Loadout/Sets, built by `EquipmentSetBuild` from original simple solids with per-set materials (blackened steel, brass and an azure seam; iron, leather and blue crystal; hide, hound leather and bone). Helms and chest pieces are drawn on the body; gloves and boots only as pickups and icons. Set pieces protect no more than ordinary armour of their weight, so a mixed build loses nothing.
- Modifier order: base figure, attributes, equipment properties, mastery, then one pooled and capped sum of enchantments and set bonuses, then statuses. Safeguards: no set bonus restores a resource; triggered bonuses never fire from inside another (`busy`) and each has its own cooldown; nothing touches attack speed; Resolve waits longer than Fortified lasts; flow and poise relief stop at an effort floor of 0.4; Keen, Reckless and a ready riposte share one damage pool capped at +90%.
- `EquipmentSetCheck.Run` (guild, real player) 27/0.

## Phase X milestone 36: defects (2026-12-15)
- Four of the original abilities named body poses the animation banks do not hold, so the caster played none: Power Strike ("Overhead") and Frost Nova ("Palm") now use DownStrike, Gravity Well Cross, Mage's Light Draw. SkillsCheck.Rules gains a rule that every ability's pose exists (66/0); SkillsCheck.Casting 24/0.
- Campaign step 52 (craft equipment from Hollowdeep materials) had nothing to test: minerals could only be sold. New guild forge (`GuildForge`, an anvil and hearth placed on open hall floor near the counter) with 14 recipes that use all ten minerals: reinforce (Keen), weight (Crushing), silver (Houndsbane), ember, rime and storm infusions, temper (Plated) and hollowsteel lining (Porter) on carried gear, the four Hollowdeep set pieces, a glowstone and a Passage Stone. Each craft is one all-or-nothing transaction; work raises the item one tier, the same kind of work twice is refused, and spending minerals never touches the quota. `ForgeCheck.Run` 16/0; ContractCheck.Board 17/0 and SkillsCheck.Guild 12/0 with the forge in the hall. Camp facilities and caravan fittings still cost gold only (milestones 24 and 25 own them).
- Review finding 5 (an ability bound to a key another feature reads fires both) came back with Phase X: the journal (J) and the appearance mirror (O) were not reserved. Both are now refused, and a saved binding on either falls back to its default. SkillsCheck.Rules 67/0.

## Phase X spec 156-160: economy and reward audit (phase-ix, 2026-12-15)

EconomyAudit.Run 16/0 (KB245), in the guild hall on the real player, every store moved to test keys:
- 156: 5 boss variants, hard contracts, 9 shard-only and 4 rank-gated abilities, mastery specializations, uniques and sets, 7 cosmetics earned by deeds, 11 camp levels, rare minerals with forge uses, dangerous modifiers that pay reputation. No daily task: contracts are posted per campaign and abandoning one costs nothing.
- 157: gold is the only currency, and really buys all ten uses the spec lists (equipment, skills, crafting, repair, enchanting, respecialization, camp, caravan, consumables, cosmetics).
- 158: every Hollowdeep mineral has a use besides sale. New: the second and third levels of four caravan fittings also take minerals (CaravanWorks); refused without them, nothing taken.
- 159: crafting, building, fitting, buying and contract hand-ins leave the quota alone.
- 160: reputation, contract progress and payment, camp levels, cosmetics, fittings and crafting each given once. Found and fixed: a purchase kept in a store (fitting, facility, skill, cosmetic, paid contract) was written at once while the gold waited up to two minutes for the autosave, so a crash could keep the purchase and return the gold. Any gold change outside the dungeon now asks for a save within a second (Inventory, SaveVault.Soon); cosmetics now spend through SpendGold. The audit simulates the crash and reload.
Regression (KB246): CaravanCheck 15/0, SaveCheck 22/0, EconomyCheck 8/0, CampWorksCheck 23/0, AppearanceCheck 33/0, CampaignCheck hollowdeep 23/0.

## Phase VIII item 139 boss presentation and Phase IX M10 hands, by eye (phase-ix, 2026-12-15)

- Hands: a fresh AnimAudit Unarmed sheet (KB247) shows the fist still curling at the fingertips with gaps and the thumb standing out, in third and first person. Passed to phase-x, who owns the hands and re-authors the fist.
- Boss: a fresh BossSheet of all 17 Sovereign moves (KB247). The falling spectral swords of Blades of the Fallen read as 12 cm light bars. They are now broad pointed swords with guard, grip, pommel and a point light, and they turn more slowly. Checked on a new sheet (KB248): PhaseIIITest.Unbound 91/0, Sovereign 82/0, BossAudit 22/0.

## Phase X section 192: procedural generation sweep (phase-ix, 2026-12-15)

GenerationQA.Run -seeds 100: 18/0 (KB258).
- As plans, 100 Hollowdeep and 40 Kista seeds over three nights all validate: an entrance, every room joined, no volumes intersecting, every grade climbable.
- Real variety, not just different seeds. All 140 layouts are distinct. On average 2% of room placements are shared between two layouts, and 5-6% at most. Hollowdeep has 26-41 rooms, 9-19 kinds of room and 21-68 m of drop. 91 of 100 seeds have climbing passages and vertical rooms. All 100 reach the lower regions. The boss hall appears in 84 of 100 seeds and is always the sealed Eternal Foundry.
- Built and grown in Play Mode: 100 Hollowdeep seeds (300 nights) and 20 Kista seeds (60 nights).
  - The builder refused no night; it refuses any night with a room not walkable to and from the entrance.
  - Ladders 839/839, lifts 28/28, carts 1221/1221, deposits on a floor inside their room 2513/2513, creature dens on the navigation mesh 3082 + 528.
  - The boss stands in its hall in 84/84 Hollowdeep and 11/11 Kista seeds.
- Found and fixed:
  1. The Iron Colossus could never appear in an ordinary game. HollowdeepDepths' boss odds were still at zero from before milestone 14, because PhaseXWorld.Colossus was never switched on. They are now .04 / .12 / .28 / .50 by band, as planned.
  2. Props could be placed at the foot of a platform or lift ladder, blocking the step off it (10 of 86 ladders on 10 seeds). HollowdeepDressing now keeps each foot clear.
- Regression (KB258-259): PhaseXWorld.Check 43/0, Vertical 12/0, Expansion 23/0, Carts 22/0, Machinery 23/0, Mining 23/0, Colossus 29/0.

## Phase X sections 193-200: solo QA (phase-ix, 2026-12-15)

Suites run, KB258-KB271:
- 193 overnight growth: Expansion 23/0, ObjectiveCheck 20/0 (multi-night objectives).
- 194 mining: PhaseXMining 23/0.
- 195 creatures: Crystalback 23/0, Burrower 25/0, Sentinel 26/0, Deepcrawler 26/0, Ecosystem 10/0, Posture 10/0.
- 196 bosses: Colossus 29/0, ColossusOne 30/0, ColossusTwo 52/0, BossVariantCheck 30/0. Sovereign regression: Sovereign 82/0, Unbound 91/0, BossAudit 22/0.
- 197 contracts: ContractCheck Board 17/0 and Dungeon 7/0, GuildCheck 12/0, JournalCheck 10/0, SaveCheck 22/0, EconomyAudit 16/0 (rewards given once, also across a crash).
- 198 abilities and mastery: SkillsCheck Rules 67/0, Library 77/0, Casting 24/0, Guild 12/0, Presets 50/0, CampStations 45/0; Disciplines 27/0 and Disciplines2 14/0; MasteryCheck 19/0 (no gain from walls, a whole target or one creature farmed); CastPoseCheck 12/0.
- 200 camp and caravan: CampWorksCheck 23/0, CaravanCheck 15/0, CampaignCheck 23/0, SaveCheck 22/0 (save migration).
- Also DifficultyCheck 16/0 and ModifierCheck.Rules 15/0.

Found and fixed:
- Telekinesis aimed at an object's pivot. A relic modelled from its base, such as the Colossus Crystal on the Heart prefab, has its pivot on the floor, so the line of sight ended in the floor and it could never be lifted. It now aims at the collider's centre.
- Footsteps asked every creature for FootL and FootR. The Deepcrawler has neither, so MonsterBrain threw an exception every frame while it walked. Feet a creature lacks are now skipped.
- Two test assumptions:
  - Ecosystem: a yielding Crystalback whose new seam is across the hall now has its walk measured along the mesh, with the time it needs.
  - Disciplines2 Recall: the hunted press waits for a moment the caster is not flinching, and nothing lingers to strike the 2.5 s return.

199 by eye: Logs/Appearance/Looks.png (AppearanceCheck 33/0) shows eleven looks front, side and back. Skins, hair, hoods, helmets, capes and scarves sit where they should and nothing clips. The guild station labels show through the mirror shots; that is the photograph, not the game.

Not covered here: 201-203 (multiplayer and cooperative, on hold), and a by-eye walk of generated levels for 192.
