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

## Next
- Over the budget of 25k triangles: IronPlate, Sovereign, Hollowdeep, Hunter, Chainmail, Gauntlet. The mail and quilted sleeves above the elbow are the first place to save.
- In a fully clenched fist a speck of skin shows at one fingertip inside the palm on full gloves.
