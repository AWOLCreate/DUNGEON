# The first-person view

Presentation only, but for the two ways fist weapons fight (end of this page). When a blow starts, when it can land, what it costs and what it reaches come from `CombatController` and
`MeleeContact`, exactly as before. These files say what it looks like through the player's own eyes.

## What was wrong (audit, 2026-12-22, master 0a58791b)

| # | Seen | Cause |
|---|---|---|
| 1 | Tube-like arms, no wrist, rubber hands | The view had no arms of its own. It cropped the body's skin (a short, broad, stylised figure) and shrank it to 61% |
| 2 | Forearms lying across the screen, elbows in the middle of the picture | Hands followed the body's hands, which are close to the chest and low; the upper arm was made up from the elbow and pushed behind the near plane |
| 3 | Everything near the eye swollen | One lens (40 degrees, near plane 0.2 m) for the world and for the hands |
| 4 | Weapons seen pommel first, blade a thin line, great weapons out of the frame | The hold was the body's, turned a little; nothing was composed for the eye. Handles are made for the body's fists (7 to 10 cm thick) |
| 5 | Fingers through or off the handle | Finger bends were fitted to the body's fist and copied |
| 6 | Bare arms in full plate | Hands and chest armour and outfit sleeves were never put on the view's arms |
| 7 | Sway, landing, impact missing | The view had only the lag of the body's hand |
| 8 | Spells and blade trails start beside the hand seen | They follow the body's hidden hand and weapon |

## How it works now

| File | Does |
|---|---|
| `FirstPersonViewModel.cs` | Lifecycle, lens, which pose is shown, puts hands and weapon together |
| `FirstPersonActions.cs` | Parry, dodge, feint, stagger, recoil, spells, bow, interactions, ladder, walls |
| `FirstPersonPoses.cs` | `ViewHandling`: a profile per weapon family (rest, ready, guard, sprint, hand spacing, slant, weight). `FirstPersonMove`: how each named blow is swung |
| `FirstPersonArms.cs` | The arms: shoulder, elbow, wrist and fingers solved from where the hand must be; fingers close on the surface |
| `FirstPersonGrip.cs` | Measures each weapon's handle and edge from its mesh, once; turns thick handles down for the view's copy |
| `FirstPersonMotion.cs` | Breath, step, lag, landing, jolts: damped springs |
| `FirstPersonWorn.cs` | Gloves, gauntlets and sleeves on the arms |

- **The lens.** Everything hangs from one transform squashed across the view by the ratio of the two lenses. That draws exactly what a
  second camera with its own field of view would draw, without a second camera: lamps, shadows and fog reach the arms, and it costs nothing.
- **The weapon leads.** A pose says where the weapon is and which way its edge faces; the hands are put on it; the arms are solved back
  from the hands. A hand can therefore not come off its weapon, and the edge always leads a cut.
- **A new weapon** needs nothing here if its moveset is in `ViewHandlings.byStyle`. A new blow needs its clip's name in `FirstPersonMove.Table`.
- **New gloves or sleeves**: a model on the arms' bones in `Resources/FirstPerson/Gear`, named for the worn model without "Model".
- **Settings**: field of view and arms view (Controls), weapon sway and arm bob (Accessibility). The camera itself never moves for effect.
- **What is worn on the fist** (cestus, gauntlet, claws) is pieces on the arms, `Gear/Fist_<Name>_Right` and `_Left`, not a copy of the weapon. On the body the left one is the item's `equippedLeft`.
- **The hands** are the same as the body's: same proportions, same plain skin, at three quarters of the size. Measured, they lie 1.3 mm apart on average. How they are made is in `Art/FirstPerson/STATUS.md`. `FirstPersonArms.FistHalf` and `Broad` are what the code knows of their size. A finger that would close past the handle looks for the bend that lays it on (`Lay`); the little finger's knuckle also comes in under the palm (`Cup`) and bends no further than 78 degrees, past which a ridge of skin stands on the back of the hand. Where no handle is left under it, it closes beside the ring finger.
- **The string hand** hooks the string in the last joint of its first two fingers (`InHook`), with the arrow between them.
- **Torch flames** are carried along with the torch's head, whatever moves it (`Cord`).
- **The wrist** has a bone of its own between forearm and hand (`WristHelp`) that takes half the bend, so the skin goes round it in a curve.
- **A cut runs out** with the edge turning down again (`ease` in `FirstPersonMove`). Held sideways to the end, the hand folds double.
- **A full glove hides the hand under it.** The glove's own mesh must be readable, or it is taken for a fingerless one.

## Looking at it and checking it

`FirstPersonSheet.Run` takes pictures of any weapon in any state (`-only`, `-group key|all`, `-states idle walk sprint crouch guard light
light2 light3 heavy charge air parry draw aim sheathe lookdown lookup acts casts dodge suits special hurt`, `-armour`, `-outside` (with `-close`: at every moment, close about both hands), `-fov`, `-size`,
`-outside`, `-measure`, `-singles`). `FirstPersonCheck` measures: `Combat` (the fight is the same with the view on, off and absent),
`Moves` (wrists, jumps, reach, what covers the picture), `Rates`, `Life`, `Scenes`, `Cost`, `Grips` (how far each finger is from the handle, through three blows, and whether the
hand is a closed fist: each knuckle bent 45 degrees or more, all within 40 of each other, no gap over 4 mm between fingers).
`FirstPersonFist.Run` photographs a grip from five sides in about twenty seconds.

## The fist

The hand closes as one fist, not finger by finger (`FirstPersonArms.Closed`). Each finger is laid on a circle round the handle, the
knuckles are drawn together (`Gather`), the short little finger's knuckle comes in under the palm until it reaches (`under`), and the
thumb is searched for so that it lies over the forefinger. The handle lies deep in the palm (`Deep`, `PalmAt`) and square across it: hardly
slanted at rest, more in a blow, most in a thrust (`Lay`). A diagonal handle opens the forefinger and spreads the hand, and the fingers then
look like tentacles however well they touch. An empty fist (`FirstPersonArms.Fist`) is
not searched for: its fingers fold by the angles the skin was made for (`Folded`, the same as FIST in Art/FirstPerson/forge/rig.py) with the
four knuckles set in one row (`Row`), and only the thumb is laid over them. `FirstPersonFist.Run -only bare` photographs it from five sides. So blades are carried more upright at rest than they were. Handles are shown 11 to 14 mm in half
thickness, and a knuckle bow is turned to the knuckles and set out over them (`FirstPersonGrip.Bow`). That is done to the view's own copy
while the game runs: no model file is changed.

## Known limits

- The second hand on a two-handed weapon slips round the handle to spare its wrist (`Slip`) and tips on it by up to 36 degrees for a moment. How far
  a wrist may bend is under "Wrists".
- Each frame is gone through in one to six short steps (`LateUpdate`), so the hands are within 2 cm of the same place at 30, 60 and 144
  frames a second. That doubles the view's own cost to 0.11 to 0.16 ms a frame.
- A weapon is measured, and the fingers closed on it, beside the game (`FirstPersonGrip.Ready`, `Fingers`). A weapon never held before
  comes up a few frames later than a known one, and a hand keeps its nearest known shape until the exact one is ready.
- About one small piece of garbage every five frames is left while a blow recovers. Which step leaves it was not found.
- A fist weapon is worn on both hands, in both views. The left one is hidden while that hand holds something else (shield, torch, conduit). Which fists strike follows from it (below).
- The halberd only thrusts: that is its moveset, not the view's choice.
- The torch, the lantern and the pickaxes are the game's own models and are plainer than the hands beside them.
- Only started in a built game (camp, guild and dungeon load, no errors), not fought with by hand there, and not tried with two players.
- Results on 2026-12-23, with the wrists held to what is easy: `Moves` 131 of 145 (single frames of staff, one-handed spear, dirk, sword and rapier just past a limit, the last three as a run starts, and the claws' picture), `Grips` 49 of 50 (the longsword's left little finger 9 mm off for one frame). `Rates` 7 of 10 (greatsword 8 cm apart for a moment as its heavy blow runs out, spear guard 3.5, staff 2.7). Before that: `Combat` 20 of 20, `Life` 22 of 22, `Scenes` 7 of 7,
  `GuardBowCheck` 27 of 27, `Cost` 5 of 6 (the garbage above; first use of a weapon 11 ms at most). `Moves`, `Rates` and `Grips` were run in parts.
- Two checks were changed along the way: the edge of a blade is not judged for 0.12 s after it strikes the floor, and `Rates` leaves out the
  jolt of striking the floor, whose moment is the strike's to say. `Grips` now also measures the second hand's thumb from the middle line.

## Bigger small blades (2026-12-23)

The daggers, dirks and the shortsword were made longer so that the player need not stand against a foe. `BladeReachCheck.Run` measures from how far
off each still strikes, now and with the old numbers: light blow of the iron dagger 0.86 m (was 0.79), dirk 0.86 (0.79), dagger 0.89 (0.81),
shortsword 1.04 (0.97), iron sword 1.09; heavy blows 7 to 11 cm further. It also notes how far off every blow of a string lands: a dagger's jab
and hook are still short (0.66 and 0.50 m), its last thrust long (1.06 m).

## The body's hands on its weapons (2026-12-23)

- `Resources/GripFingers.txt` holds how far each finger is bent on each weapon model (`L`, `R`, and `R2` for the right hand of two). It is
  measured, not written by hand: `FingerFit.Run -fit` (`-look Name` for one weapon) writes `Logs/GripFingers.txt` in the copy it runs in;
  copy that over, then run it once more without `-fit`. The count printed during a fit is still against the old table.
- A fit may curl a finger that has no handle under it right into the palm (shares of -0.3) or split two neighbours. Look at the pictures of
  `HoldSheet.Run -hands` and even such a finger out with its neighbour by hand.
- The body's little finger stands off its hand. `DungeonGait.Tuck` brings it in: 16 mm back in an empty or armed fist, beside the ring
  finger on a handle (`LittleTuck`, `LittleOnHandle`). Change either and the table must be fitted again.
- `GripSeat` in `WeaponHold.cs` says how thick each model is where it is held. A new model needs its row.
- `Moves` fails one line for the claws at rest: it counts what is worn on the fist as arm, and the claws' tips reach into the outer part of
  the picture's middle fifth. The very middle stays clear (looked at).

## Fist weapons fight two ways (2026-12-23)

- Left hand empty: both fists in turn (`MovesFistBoth`, `MovesClawsBoth`; bare hands and the gauntlet: `Boxing`). Something in the left hand:
  the right fist alone (`MovesFist`, `MovesClaws`, `BoxingRight`). `CombatMoveset.both` and `one` tie the pairs together, and
  `CombatController.RefreshGear` picks. Damage for the time and for the stamina is the same both ways.
- A left blow lands with, trails from and wears the weapon on the left fist (`MeleeContact.Arm`).
- `GripArmsBuild.FistStyles` builds the sets. `FistStyleCheck.Run` tries them with a torch, a shield and a talisman; `FistStyleCheck.Pictures`
  photographs the body in each blow. In the view: `FirstPersonSheet -kits 'Claws,Claws+ArmoryWoodenShield'` with `light` to `light4`.
- The claws at rest are held out in front while the other fist strikes (`WeaponHold`, `carryL`): the clips alone hold them against the eye.

## Handles, shields and what hangs on the back (2026-12-23)

- 22 things (17 weapons and conduits, 5 shields) were made longer, thicker or deeper so that the fist fits. A shield's boards stand 6 cm before its bar, or the knuckles
  come through the front.
- `FingerFit.Run` and `HoldSheet.Run` now also take what lies under `Resources/World` (picks, trident); `-item 'Pick,Dagger'` picks by name.
- The seat's thickness is not simply the handle's: where a finger stays off the handle, try the seat a few millimetres thinner, fit, and look.
- `StowBoxes.Run` measures every held model beside its box in `StowSeat`. Shields have no box of their own any more: the old ones left them up to
  19 cm off the back.
- Results: `Moves` 135 of 136 (the claws' tips at rest, above), `Combat` 20 of 20, `Life` 22 of 22, `GripCheck` 66 of 66, `GuardBowCheck` 27 of 27,
  `EquipFiveCheck` 30 of 30, `FistStyleCheck` 45 of 45, `Grips` 50 of 50, `FingerFit` 106 of 113. What `FingerFit` still counts: the little finger 1 to 3 mm over
  its 4 mm on the iron dagger and the dirk, about as little on the great hammer and one Wayfarer finger, the Wayfarer's left little finger over
  the narrow neck of its lantern, the torch's middle finger in the thick of its head, and the grimoire, which lies open on the hand.

## Wrists (2026-12-23)
A wrist is not judged by one angle. It bends easily about 48 degrees to the palm, 55 back, 45 toward the little finger and only 25 toward the
thumb. `FirstPersonArms.Strain` measures a hand against those four: 1 is the end of what is easy. Before this, resting swords stood at 46 to
53 degrees toward the little finger and most blows, sprints and thrusts at 60 to 75.

- **The elbow** (`Lay`) goes where the wrist is straightest, not only where it is out of the picture, and is quicker about it near the limit.
- **The weapon gives way** (`Relax`). What the wrist cannot do, the weapon does not do: it turns back with the hand. The limit is 1 at rest,
  1.35 to 1.5 while a blow lands (`bears`), 1.45 in a thrust. It gives way at a wrist's speed and stays on the side it is on.
- **The forearm rolls over** (`RollOver`). Before a cut lands and after it, the weapon turns about its own length to where the wrist is
  straight: a cut carried through turns its knuckles up. While it can land the edge leads, so there is no roll at all then.
- **The hands are carried on** with a cut as it lands (`FirstPersonPoses`, Kind.Cut), and the point goes a little less far past them.
- **Two hands**: what the second asks for (`Yield`) is never paid for with the first one's wrist.
- `FirstPersonCheck.Moves` fails above 1.1 at rest, 1.3 in the first moments of a guard or step that breaks a blow off, and 1.6 in a blow
  (about 70 degrees to the little finger, for the frame or two in which a cut lands). It writes `FPTRACE` lines for every frame in which an
  edge does not lead, a wrist is past its limit or a weapon turns more than 45 degrees.
- `FirstPersonSheet.Wrists` goes through every movement of every kind of weapon and photographs the worst moment of each.

A knuckle guard that stands off a handle all along it (the rapier) was once measured as the handle itself, so the hand did not close and the
edge was lost. `FirstPersonGrip.Measure` now leaves out what is beyond a gap of air.
