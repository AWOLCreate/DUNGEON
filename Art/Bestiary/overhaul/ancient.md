# Ancient Brute

81,200 triangles. One 4096 skin. `beasts/ancient.py`, on the family's build in `beasts/stonefolk.py`.

It fell asleep against one of Kista's gates, and when the gate came down it went into the creature. It gets up in what is left of it.

## The faults
| Fault | Answer |
|---|---|
| Muscular humanoid with rock texture | Every part is a stone that bears on another. The trunk is laid in courses, with bond, like a wall. |
| Fragments randomly put in the back | Each has one place and one use there: the right arm hangs from a column (abacus, echinus, fluted drums), the chest is a relief slab, the back ends in a frieze and a thick arch stands on it whose piers run on down the back; it is broken off past the keystone, the left shin is a column's foot on its plinth. |
| Horns too smooth | Rings of growth, wear, moss in the grooves; the left one is broken off, hollow and weathered. |
| Cartoonish face | One eroded mask, as over a city gate: a band of bosses, deep square sockets, a long nose, a sill below with the strokes of a beard. Two sparks deep in the sockets. |
| Feet and hands lack weight | Fists of whole blocks; feet flat, a plinth each. |
| Moss artificial | It grows only where water stays and sun does not: under ledges, on shelves, in the relief's hollows. Never on edges. |
| Belt and pieces do not tell its age | Dark bronze plates with worn figures, green only in the runs, a small apron of the same; one lost plate is bridged by cord. |
| No geological variation | Two stones: Kista's pale limestone, with tool marks and arrises, and the creature's own dark boulders. Lichen, lime, damp. |

## What was asked for
| Asked | Done |
|---|---|
| Large irregular masses first | Yes. |
| Architecture embedded, fused, grown in | Roots hold it, moss closes the joints, the creature's own stones are cut to the pieces. |
| Meaningful asymmetry | Right arm column, left arm boulder and bricks; left horn broken; left shin a column's foot. |
| Larger hands, load-bearing feet | Yes. |
| Massive supported torso | Courses on two haunches, under one long lintel. |
| Horns with rings, erosion, breaks, attachment | Yes. |
| Moss in protected crevices, roots, deposits | Yes; roots come over the shoulder from behind and hang from the back. |
| Chains with thickness | Forged links wound round the right forearm; a manacle with three links at the left. |
| Headpiece with a recognisable purpose | A wall crown, as cities gave to their guardians: five merlons, two broken, over a band of bosses. |
| A guardian dormant for centuries | See above. |

## Second round: the faults of QA-1
| # | Fault | Answer |
|---|---|---|
| 1 | Toy blocks; a black gap under the chest slab in Crush | The masonry is cut crisp, with sharp arrises and struck corners; its own boulders (left shoulder, haunch, knee, shin) are round, so the two are told apart. Lime mortar with moss in every joint, small stones wedged in. A course of its own lies behind the slab, so nothing opens when it bends. |
| 2 | An old man with a moustache | The mask described above. No bar, no cheeks. |
| 3 | The arch a thin handle | Twice as thick, on piers that are part of the coursed back, broken past the keystone. |
| 4 | Belt orange and turquoise; lichen stamp | Dark bronze, green only in runs; lichen as merged crusts on upward faces. |
| 5 | Roots thin as hairs | Three as thick as a wrist go over the shoulder, across the back and into the joints; only their ends are thin. |
| 6 | Pebble hands | Unequal squared blocks, a slab for the thumb. |

## Movement
- Sweep and Quake never met a standing target. The reason: this one rests longer after a blow, the game draws the whole clip out to match, and so the drawn blow came late. Sweep now comes round earlier within its clip; Smash (and Quake, which is made of it) has both fists on the floor as the blow counts, and they stay there. No figure was touched.
- Crush and Smash: windups outside the shoulders and over the head.
- Death: on its knees, a moment, and then the whole wall comes forward. It used to hop half a metre so that the crown would clear the floor.

## Checks
`check`: nothing through the floor. `jumps.py`: none (most in one frame 50 degrees, Parried ArmR). `lands.py`: every blow lands, also with the clip drawn out by 1.25.

## What remains
- From 2.4 m, straight in front, the arch stands behind the crown and the two read as one tall headpiece. From the side and from nearer they part.
- The capital tilts with the arm when that goes overhead.
- For `forge/fires.py`: two small amber lights in the mask's sockets (`EYES` in `ancient.py`) and nothing else.
