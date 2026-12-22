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
