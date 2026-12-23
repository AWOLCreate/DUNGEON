# Foundry Sentinel

89,900 triangles. One 4096 skin, about 430 texels a metre. All of it in `beasts/sentinel.py`.

One of Kista's blast furnaces, set on legs when the gates were lost. The furnace came first and is still all there.

## The faults
| Fault | Answer |
|---|---|
| Generic steampunk robot | No body under armour any more. A round furnace with hearth, brick bosh, smoke box, two flues and a steam dome, on a cast bed and two pillars, with a forged yoke over its crown from which the arms hang. |
| Mechanical parts lack clarity | Ten rams, each from a pin on one part to a pin on the next. A gear on each shoulder with its pinion. Pipes run from flange to flange. |
| Forearms and hands oversized | The forearm is half as thick as it was: a steam cylinder with four tie bolts, whose ram ends in the fist. The palm is a quarter narrower, with three fingers for four. |
| Legs insufficient | Two cast pillars, ribbed and flanged, a third thicker than before, on bed plates 42 cm wide. |
| Exhausts are simple chimneys | A smoke box is bolted over a hole in the back of the barrel; two bends leave it, two stacks follow, held by clamps to the yoke. The left has a damper with its rod, the right was shot away and cut level. |
| No metal hierarchy | Cast iron black, matt and pocked: what carries. Forged steel grey, hammered, bright where it rubs: what moves. Rolled plate blue-black with rust: what covers. Brass: glands, bushes, dome, gauge. Copper with green in its corners: steam. |
| Joints lack engineering | Fork, eye, pin, washer, nut and brass bush at elbow, knee and ankle; pillow blocks at the shoulder; the trunk turns on a race with balls. |
| No historical link | Kista's mark, the broken ring over a downward nail: cut into the furnace door, on the brass maker's plate behind, and as the head itself, ring on the crown and nail down the face. |

## What was asked for
| Asked | Done |
|---|---|
| Coherent skeleton | Bed, pillars, two forged uprights, yoke, arms. Weight can be followed from the crown to the ground. |
| Load-bearing joints | See above. |
| Working pistons, hinges, gears, bearings, linkages | The rams have bones of their own (`LiftCylL` and so on) and are aimed anew in every frame, so the rod slides in its cylinder when the joint moves. |
| Every part has a purpose | Yes; the file says at each what it is for. |
| Shoulder armour permits movement | The plate is a guard over the shoulder wheel, on a hinge: as the arm goes up the guard lifts. |
| Stronger legs and feet | Yes. |
| Refined hands, articulated fingers | Three links to each finger on turned pins, drawn by a rod on the back. |
| Exhausts connected inside | See above. |
| Furnace chamber, vents, pressure, heat shielding | Barred hearth with coals, a door with five hooded louvres, ash pit with a grate under the bed, safety valve with weight and lever, a gauge. |
| Heat discoloration | Straw, brown and blue round the hearth; soot above the door and up the flues; brick glowing in its joints. |
| Differentiated metals, soot, corrosion | See above. |
| Engravings, maker's marks | See above. |
| Plates with real thickness | 18 to 34 mm, with turned rims. |
| Distinct weak points | Door, both shoulder guards (these come off, and there is a whole furnace behind them), the brick waist, the copper mains, the dome. |
| An ancient war construct | Riveted, cast and forged; nothing welded, nothing smooth. |

## Movement
In Vault both arms used to swing through 112 degrees in one frame, and a thigh leapt. The thigh no longer does; the arms now go over in an arc instead of past the shoulder: 62 at most. Slam and Hammerfall got the same path. Every reach is as listed once the step forward is counted, nothing goes through the floor, all clips are as long as before.

## What remains
- Landing from Vault a fist still turns 66 and a forearm 62 degrees in one frame; in Slam and Hammerfall fists about 55.
- With the hip or the knee folded all the way the tail of a ram's rod comes a few centimetres out behind its cylinder; in Turnabout the right waist ram is drawn to its very end.
- In Bulwark the fists are turned right round at the wrist, more than such a joint could.
- In Slam and Hammerfall the raised forearm passes close by the edge of the lifted guard.
- 8,300 pieces in the skin's layout: many small parts, each with little room.
- In `forge/fires.py` the smoke of the right flue should come from (-.35, .21, 2.52). The others fit.
- Whoever writes the far copy: the new ram bones may be left out of it.
