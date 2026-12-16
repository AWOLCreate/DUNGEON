# Starter weapons: grip numbers for the item assets

Every model in `Assets/Resources/Starter/<Name>Model.prefab` follows the game's held-item convention: length along the
model's +Y, the middle of the main grip at the origin, grip radius 15 to 19 mm. So the standard numbers fit all of them;
checked in game by `HandSweep` with each model in the hand (sheets in `Art/PhaseXII/Grips`, columns: right hand
outside, right palm side, left hand outside, left palm side, first person; rows: idle, walk, run, guard, light strike at
three moments, heavy, dodge, hurt).

| Model | gripOffset | gripEuler | gripRoll | sweepStart | sweepEnd | Checked with moveset |
|---|---|---|---|---|---|---|
| IronSword | (-.029,.082,.003) | (77,180,0) | 90 | .08 | .79 | Sword |
| IronBroadsword | same | same | 90 | .08 | .83 | Sword |
| IronLongsword | same | same | 90 | .13 | 1.02 | Sword |
| IronShortsword | same | same | 90 | .07 | .57 | Sword |
| IronGreatsword | same | same | 90 | .19 | 1.39 | Greatsword |
| IronKatana | same | same | 90 | .15 | .85 | Sword |
| IronScimitar | same | same | 90 | .08 | .77 | Sword |
| IronSabre | same | same | 90 | .08 | .83 | Sword |
| IronRapier | same | same | 90 | .07 | 1.04 | Sword |
| IronDagger | same | same | 90 | .06 | .29 | Dagger (pair) |
| IronBattleaxe | same | same | 270 (bit leads) | .76 | 1.0 | Battleaxe |
| IronGreataxe | same | same | 270 | .88 | 1.17 | Battleaxe |
| IronWarhammer | same | same | 270 (face leads) | .9 | 1.05 | Warhammer |
| IronMace | same | same | 90 | .38 | .57 | Mace |
| IronSpear | same | same | 90 | 1.3 | 1.58 | Spear |
| IronHalberd | same | same | 90 | 1.3 | 1.7 | Spear |
| IronGlaive | same | same | 90 | 1.24 | 1.78 | Spear |
| WoodenBow | same | same | 90 | .1 | .8 | Longbow |
| ApprenticeStaff | same | same | 90 | .45 | 1.08 | Staff |
| PilgrimsScepter | same | same | 90 | .3 | .49 | Mace |
| WoodenShield (off hand) | (-.01,.05,.06) | (308,-312,-44) | 0 | | | Ward |
| IronArrow | as the Arrow item | | | | | |

Icons: `Assets/Resources/Starter/<Name>Icon.asset` (128 px). Pickups are made from the model by the item builder.
Rebuild: `blender -b --factory-startup -P Art/PhaseXII/starter_arms.py -- <out>`, copy StarterArms.fbx to
Assets/Resources/Starter, then `-executeMethod StarterArtBuild.Arms`.
