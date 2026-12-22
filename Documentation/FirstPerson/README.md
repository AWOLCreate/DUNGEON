# The first-person view

Presentation only. When a blow starts, when it can land, what it costs and what it reaches come from `CombatController` and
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
- **What is worn on the fist** (cestus, gauntlet, claws) is a piece on the arms, `Gear/Fist_<Name>_Right`, not a copy of the weapon.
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
`Moves` (wrists, jumps, reach, what covers the picture), `Rates`, `Life`, `Scenes`, `Cost`, `Grips` (how far each finger is from the handle, through three blows).

## Known limits

- The second hand on a two-handed weapon slips round the handle to spare its wrist (`Slip`). A frame or two of a few fast cuts still reach
  76 to 84 degrees (they were up to 108, in over 400 frames of the check). In the spear's running cut it may go round either way,
  depending on the frame rate; both are sound grips.
- The little finger still stands off the rapier (14 mm), the wand (7 mm) and the one-handed spear (5 mm). The second hand's thumb
  is kept from sinking into the handle by its distance from the middle line (`Sunk`); the surface points alone are too far apart to tell. It
  still goes in as deep as before for moments of some blows.
- At 30 frames a second a hand may be a few centimetres (up to 7 in a running greatsword cut) from where it is at 144: the arm follows
  its elbow of the frame before.
- Taking up a weapon for the first time from empty hands closes the hand on it in one frame, about 20 ms on a busy machine.
- Fist weapons are shown on the right hand only, as the body wears them.
- The halberd only thrusts: that is its moveset, not the view's choice.
- The torch, the lantern and the pickaxes are the game's own models and are plainer than the hands beside them.
- Not tried in a built game, and not with two players.
- Results on the final version: `Combat` 20 of 20, `Life` 22 of 22, `Scenes` 7 of 7, `GuardBowCheck` 27 of 27, `Moves` 124 of 136 (the
  frames above, an arm's reach 1 to 6 cm past its limit with the spear, staff and fists, one or two frames at the end of a few cuts),
  `Grips` 20 of 23 (the three above), `Cost` 4 of 6 (first use of a weapon 28 ms, and up to two small pieces of garbage a frame during blows), `Rates` 4 of 10 (see above).
