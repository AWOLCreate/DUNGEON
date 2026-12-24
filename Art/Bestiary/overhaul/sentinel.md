# Foundry Sentinel

81,800 triangles. One 4096 skin, about 430 texels a metre. All of it in `beasts/sentinel.py`.

One of Kista's blast furnaces, set on legs when the gates were lost. The furnace came first and is still all there.

## The faults
| Fault | Answer |
|---|---|
| Generic steampunk robot | No body under armour any more. A round furnace with hearth, brick bosh, smoke box, two flues and a steam dome, on a cast bed and two pillars, with a forged yoke over its crown from which the arms hang. |
| Mechanical parts lack clarity | Ten rams, each from a pin on one part to a pin on the next. A gear on each shoulder with its pinion. Pipes run from flange to flange. |
| Forearms and hands oversized | The forearm is half as thick as it was: a steam cylinder with four tie bolts, whose ram ends in the fist. The palm is a quarter narrower, with three fingers for four. |
| Legs insufficient | Two cast pillars, ribbed and flanged, a third thicker than before, on bed plates 42 cm wide. |
| Exhausts are simple chimneys | A smoke box is bolted to the back of the barrel; two square brick stacks stand on it, banded with iron and stayed to the yoke. The right one was shot away. |
| No metal hierarchy | Cast iron black, matt and pocked: what carries. Forged steel grey, hammered, bright where it rubs: what moves. Rolled plate blue-black with rust: what covers. Brass: glands, bushes, dome, gauge. Copper with green in its corners: steam. |
| Joints lack engineering | Fork, eye, pin, washer, nut and brass bush at elbow, knee and ankle; pillow blocks at the shoulder; the trunk turns on a race with balls. |
| No historical link | Kista's mark, the broken ring over a downward nail: cut into the furnace door, on the brass maker's plate behind, and as the head itself, ring on the ridge of its hood and nail down the face. |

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

## Second round: the faults of QA-1
| # | Fault | Answer |
|---|---|---|
| 1 | Rust, soot and iron one camouflage | Four metals told apart by value: black pocked castings, bright hammered forgings, blue rolled plate drawn one way, brass and copper. Soot licks up from every opening; rust runs straight down from under bolts and out of laps; dust lies thin and even on what is level, thicker in the laps. |
| 2 | Plates wavy like wax | True planes and circles. Damage is a few clear dents, each in its own place. |
| 3 | Steampunk robot | The head is a hooded iron box with a gabled roof, sunk into the yoke; square brick stacks for funnels; the gauge small, cracked, its hand fallen. |
| 4 | Thin wrists, box fists, slab feet | A turned sleeve as thick as the forearm, a bevelled palm, three-link fingers half closed and clear of the floor; deep sole castings with separate toes. |
| 5 | Piston low; 89,906 triangles | The fist now goes out straight from the shoulder with the arm stretched, 1.2 m high, half a metre before its old place. 81,755 triangles; the first distance model has 59,700 (73 %), before 70,600 (79 %). |
| 6 | Guards carried by nothing | Bracket, ribs and hinge can be seen from below. |

## Movement
Piston as above: the body leans less and the arm does the work. All times, reaches and damage are unchanged. Turnabout was left as it is (it needs a figure).

## Checks
`check`: nothing through the floor. `jumps.py`: none (most in one frame 58 degrees: the rod of the arm's ram as Piston shoots out). `lands.py`: every blow lands but Turnabout to the right, the known one that needs a figure.

## What remains
- The first distance model is still heavy: bolts, pins, lugs and flanges are some hundreds of closed bodies with hard edges, which `ship.lighter` cannot thin (each that loses an eighth of its surface is put back whole). A larger smallest size (.02 for .012) changes nothing. It would take a second, plainer build of those parts.
- The fingers do not close for the blow; they are half closed always.
- Landing from Vault a fist turns 64 and in Slam 56 degrees in one frame, within the fast part of the swing.
- For `forge/fires.py`: the eyes sit 4.5 cm lower than before; smoke from the whole stack at (.215, .43, 2.72) and from the broken one at (-.17, .43, 2.40).
