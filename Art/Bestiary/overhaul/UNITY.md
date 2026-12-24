# From the new bodies into the game: state of the work

Nothing here has been opened in Unity. C# was compiled against stubs only; the two shaders (`BeastFlame`, `BeastHide`) were compiled nowhere.

## The export, one command

    python3 forge/export.py              all 19: model, sheets, blows, swings, reading back, pictures, joining clips, hit areas; then fires and the cost table
                                         stopped half way? the same again: what is done and unchanged is left alone
    python3 forge/export.py hound bat    only these          --again  also what is done          --state  who is done
    python3 forge/proof.py               does everything exported agree with itself
    python3 forge/report.py              REPORT.md

Four small creatures or two large ones run at a time (`turn.py`), each with two threads and 1 to 2 GB; all 19 took 19 minutes. It needs the painted bodies in `/tmp/<kind>.pkl` (`run.py <kind> paint`) or in the folder `BESTIARY_WORK`. Logs and marks of what is done lie in `/tmp/exported`. `BESTIARY_OUT=/tmp/x` sends everything to a scratch folder.

Other checks: `forge/jumps.py` (joints that leap), `forge/lands.py` (blows that touch), `forge/apart.py` (bodies that come away from each other).

## What the game side does

- **Materials.** `Resources/Shaders/BeastHide.shader`: crystal (Crystalback, Cursed), light through thin skin (Bat, Burrower), dithered smoke with a little light (the Shadow Hound's hair). One mesh, one material: the blue of `_Mask.png` says point by point how much is the other thing (`ship.other`, `ship.vapour`). Figures in `BestiaryImport.Look`. Opaque or cut out, never blended. Missing or broken shader: URP Lit, as all others wear.
- **Hair.** A creature may have none (Scavenger, Armored, Trickster, Skeleton, Knight, Mimic, all Brutes, Crystalback, Sentinel). Export takes its old hair sheets away, import the old material.
- **Distance models.** Middle: `forge/afar.py`, half of the near one: every closed body thinned by itself, small rigid parts built plainer, what is under 1.25 % of the size left out; crystals always stay and are set back on their seat. Far: `ship.far`.
- **Hit areas.** `forge/hits.py`; an old named area that stood in the air beside the body is moved onto it (`over` in flesh.json, `Flesh.over`, `MonsterVolumes.Bind`), its part and damage unchanged.
- **A limb torn off.** `BestiaryImport.Holds` bends every clip and fails if two parts that touch at rest come further apart than 14 % of the creature's size (worst in order: 10 %; a Bat's wing torn on purpose: 53 %).
- **Fires.** `forge/fires.py`, on the new bodies; eyes stand just in front of the socket, so that they are seen. `BeastFire`: nothing changes while time stands still (it used to go out for a held hit); after a jump of more than 2 m in a frame flames start afresh.
- **Variants without a body of their own** (only if `Own/<Id>.prefab` is missing): the origin tinted, with the old worn pieces, which do not fit the new bodies well. The repainted hides `Variants/*_Body_*` are for older layouts and no longer used. `beasts/worn.py` says so and stops if somebody wants to make the old pieces again.

The old question of the Spider's and the Burrower's fire (seen in 70 and 43 % of frames): those bodies had only fires that burn while they strike; that was the share of time they struck. No fault. The Sentinel's 1.8 m: a ribbon of smoke .7 m long on a flue half a metre above its topmost bone, measured from the bones. The flues are lower now and the smoke shorter.

How fast the Deepcrawler's feet go by was read from its first pair of legs, which it now carries in the air (.5 for 1.8 m/s walking, .9 for 4.0 running). `travel.pace` now asks the feet on the floor; its clips were made again. The other 18 are unaffected.

## The last export (24 December)

All 19 written, read back within 0.1 mm in every clip; `proof.py`: all in order. No jumps in any joint; nothing more than 2.3 cm under the floor but Burrow, Erupt, Hang, Drop, Descend, which are meant to be. Middle copies 50 %, far ones 11 to 24 %. Hit areas reach 90 % (Cursed) to 97 % of the flesh. Damage, reach and times the same as before for all 19. 502 MB in all, the largest file 16 MB. Standing free in the far copies: 26 of the Sentinel's 646 small parts by up to 8 cm (a thousandth of its surface), three of the Mimic's, one stone each of the Ancient and the Cursed; no crystal of the Crystalback.

## In Unity, in this order

1. Dungeon > Bestiary > Import everything. All lines BESTIARY must pass; look first for "has the shader for what it is made of".
2. Shaders: Crystalback, Cursed, Bat, Burrower, Shadow Hound next to a torch: no pink; crystal dark inside with pale edges; wing glows with the torch behind it; smoke soft and without shimmer (no temporal smoothing is on: if the grain shows, raise `_Thin`, lower `_Turn.y`).
3. Bestiary trial: names of clips, hit areas, fires, flicker of joints, landing of blows.
4. Change of distance models while walking away from Sentinel, Trickster, Cursed, Mimic.
5. A fight with each: fires at the eyes, hit flash and death fade on the five with the new shader, variants in their own bodies.
6. Frame rate with six creatures and torches.

## Open

- Knight's Tempest now walks in later (`by=.95`, its old reach and advance kept) and lands, though not at every distance.
- The red warning shell (`UnblockableGlow`) leaves out `*_Hair_LOD*`, so that cards of hair and smoke are not painted red.
- Far copies are 9 to 14 thousand triangles, not a tenth; small dark patches remain on them close to.

Taken away on 24 December, used by nothing: `{Bat,Broodmother,Burrower,Mimic,Scavenger,Spider}_{Skin,Far}_Glow.jpg` and `Variants/{Alpha,Ancient,Cursed,Shadow}_Body_*`. Their `.meta` files in the project on the PC go too.

## Seen in Unity and merged (24 December, local master 387c694c)

Import 341 checks, none failed; eight enemies add 1.6 ms a frame. Changed there: the Shadow Hound's smoke (`_Thin` 1, `_Turn` .03, .12), `BestiaryImport.Holds` (leaves out loose cloth, hair and left with right), a `Close` trial in BestiaryTrial.
Left: joints that leap for one frame in play (FootR of Burrower, Crystalback, Armored, Trickster 40 to 51 degrees; the Shadow's haunches and hock in Retreat; the Deepcrawler's feelers 46; the Hound's left ear in Bite 40); hair of Alpha and Shadow 18 and 26 cm under the floor when dead; Sentinel: Turnabout never lands, smoke 1.27 m from the bones in Vault; dark straight rays where the smoke ribbon on the Shadow's back bends.

## Leftovers repaired (24 December, after the merge; to be seen in Unity)

- Joints: `forge/played.py` measures what turns too far in one picture as the game plays it (its pace, its squeezed starts and stops) and spreads the turn over the frames beside it, without dragging a foot that stands. Last step of `whole.body`. Everything listed above is cured. Still quick, not flagged by the trial so far: Spider StrafeL/R (second left leg), Burrower Walk (left foreleg), Deepcrawler Run (a back leg), Knight Parried (arms).
- Hair in the floor: `BeastSway.Press` lifts a lock whose outermost hairs (`far` in the sway data, written by `sway.reach`) would lie in the floor, `Over` gives the floor the last word over how far a lock may bend. Dead, measured here: Shadow 27 to 5 cm, Alpha 14 to 8 (neck fur that does not swing).
- Sentinel's Turnabout: `side` = 1, only for whoever is behind it on its left, where the arm goes. The trial had put its man on the right. Damage, reach and times as before.
- Smoke (`BeastFire`): a ribbon bends and turns by no more than its breadth allows, so its edge never runs back over itself (the dark rays); it is no longer drawn out longer than it is, which takes 7 cm off the Sentinel's.
