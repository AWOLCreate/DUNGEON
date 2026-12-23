# First-person arms and gloves, made by our own geometry code

No Blender, no outside generator: `python3` with numpy, scipy, opencv, embreex (rays) and mitsuba (pictures only), and gcc for `kit.c`.

    python3 make.py LeatherArms                       plain gray pictures in /tmp
    python3 make.py --paint LeatherArms               textured pictures
    python3 make.py --export Arms LeatherArms ...     writes over the game's files
    python3 check.py                                  reads every file back and compares it with the one it replaced
    python3 review.py old_dir out_dir Name ...        before and after, from the finished files
    python3 review.py eye|fists out.jpg Name ...      by torchlight from the player's eyes; closed in a fist

| file | what |
|---|---|
| fbx.py | reads and writes FBX. The skeleton comes from the file at 891be35f and is not touched |
| rig.py | the joints, and the game's way of bending them (rest, grip, fist, wrist, elbow) |
| hand.py | the bare arm (measures of the player's body, from `../body.py` and `../armlib.py`), its weights, its texture layout, and the charts everything worn is laid on |
| kit.py | sheets with thickness and rounded edges, cords, turned parts, buckles, rivets, cut stones, the glove |
| gear.py | the thirteen pieces |
| stuff.py | leather, steel, cloth, mail, hide, fur, bone, crystal; stitches, seams, hems |
| bake.py | one mesh, one layout, colour / normal / mask maps |

`Arms.fbx`, the 13 gear files and their maps are written under their old names, so every .meta, material and reference stays. `Skin.mat` is as it was.
The Blender scripts beside this folder (`../build.py`, `../Gear/pieces.py` ...) no longer make these files. `../Gear/fists.py` and what it needs stay until the fist weapons are remade.

## Rules worth keeping
- Joints stay put, and finger thickness within 1 mm, or FirstPersonArms' girth table and grips are wrong. `check.py` prints both.
- A full glove is told by its little-finger tip weights; `*Arms` and `*Hands` need isReadable 1.
- Slot names are the materials' names. Wear and Trim are dyed, so their maps are pale.
- Skin follows a finger from its joint, not from behind it: that was the ridge at the little finger in a fist.
- Plates between two fingers are narrower: a fist presses the fingers together.
- Bandages are wound toward the hand, so their edges face the player.

## Not done
- Nothing has been opened in Unity. Run `FirstPersonCheck.Grips` and `FirstPersonFist.Run` there.
- 47,000 to 93,000 triangles a pair for the nine gloves, 21,000 to 55,000 for the four sleeves (gloves had 18,000 to 36,000 before; the old notes asked for 25,000). `thin()` in kit.py sets how much is left out.
- Fist weapons were fitted over the old gloves: look at them over the new ones.
