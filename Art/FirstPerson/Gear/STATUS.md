**2026-12-23:** the 13 gloves and sleeves are now made by `../forge` (no Blender); see `../forge/STATUS.md`. What follows holds for the fist weapons only.

**2026-12-22:** the hand under these is now the player body's (`../body.py`). Pieces are still made on `armlib`'s hand; `piece.py: carry()` takes them over at export. `run.sh <name> nomaps` re-exports without repainting.

# What the player wears on the first-person arms

Built by script, right arm in armlib's axes (mm, wrist at 0, +z fingers, +y back of the hand, -x thumb), mirrored on export.

    ./run.sh IronPlateArms              build, paint, bake, export, two picture sheets
    ./run.sh Fist_Claws grey            plain grey sheet only, nothing exported
    ./run.sh Fist_Claws_over_IronPlateArms grey     a fist weapon over a glove
    ./run.sh all                        the 13 gloves and sleeves

| file | what |
|---|---|
| gearlib.py | plates, straps, cords, lathe parts, the glove, finger lames |
| paint.py | leather, iron, cloth, mail, quilt, hide, crystal; stitches, grooves |
| piece.py | one mesh, UV, maps, AO, export (`side=` for one hand), pictures |
| pieces.py | the gloves and sleeves |
| fists.py | the fist weapons |
| material.txt, *.meta.txt | templates of what Unity reads |
| Review/ | the picture sheets, `_grey` is plain grey |

Exports go to Assets/Resources/FirstPerson/Gear (fbx) and Gear/Maps (textures, materials). Do not hand edit those.

## Done
- TravelerArms, LeatherArms, PaddedArms, ApprenticeArms, ChainmailArms, IronPlateArms, HollowHunterHands, HollowdeepHands, SovereignHands
- Outfit_Tunic, Outfit_Shirt (both end at the elbow, as on the body), Outfit_Doublet, Outfit_Wraps
- Fist_Cestus, Fist_Gauntlet, Fist_Claws, each also as _Right and _Left
- No chest piece has a sleeve below the elbow, so there are none here.

## Rules worth keeping
- A plate on the back of the hand goes on `at_back` / `yb` (the skin's own height), never on the radial cover `B.r`.
- A rigid plate has one bone. Cloth and leather take the arm's weights.
- Materials are drawn from both sides, so a plate that can be seen from behind needs `lining`.
- Export material names must be exactly the slot's name, or Unity shows white.
- A glove under a plate needs `stiff=`: it then goes with the hand as the plate does. Otherwise it swells through the plate when the wrist bends (WristHelp).
- The game draws no hand skin under a full glove (FirstPersonWorn.Cover), and reads the gloves for that: `*Arms` and `*Hands` are written with isReadable 1. A full glove is told by its little-finger tip weights.
- Change armlib.py and every piece has to be exported again, to take the new shape and weights.

## Next
- Over the budget of 25k triangles: IronPlate, Sovereign, Hollowdeep, Hunter, Chainmail, Gauntlet. The mail and quilted sleeves above the elbow are the first place to save.
- The Gauntlet runes glow yellow in Unity, not ember orange: lower `_EmissionColor` for Ember in piece.py (`material`) and in Maps/Ember_Fist_Gauntlet.mat.
- The edge of the leather palm on Padded and Chainmail is ragged at the thumb web.
- Hollowdeep crystals may stand 2 to 3 mm out of the Gauntlet cuff; that pair was measured, not looked at.
