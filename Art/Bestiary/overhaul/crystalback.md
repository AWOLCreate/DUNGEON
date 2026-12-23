# Crystalback

70,700 triangles. One 4096 skin. All of it in `beasts/crystalback.py`; the crystals are cut by `beasts/rocks.py`.

A beast built to push. It eats ore, grinds it in its throat, and what it cannot use grows out along its spine.

## The faults
| Fault | Answer |
|---|---|
| Plates like randomly scattered rocks | Four rows a side that run from the neck to the tail, each half a plate behind the one above, each plate's hind edge over the front of the next. Largest over the withers, smaller to the rear. Three great shields ride on each shoulder and hip, three greaves on each leg. |
| Crystals inserted in the back | They stand in five beds of crust that lie between the two rows of the spine; the plates part round them. |
| Crystals uniform | Fourteen large ones, from 15 to 60 cm, whole, chisel-ended and broken; some thirty of a second size, a hundred small. |
| Generic rhinoceros proportions | High withers, low croup, neck lower than the back, a clubbed tail, a wedge of a head carried level. |
| Legs not load-bearing | Straight piers, bone over bone, ringed with folded skin, on round feet with three nails. |
| Throat glow attached | The organ is a separate body of two lobes inside the lower neck. Four slits between the folds of hide on each side let it be seen. |
| Face lacks identity | One great horn, the second broken to a stump, heavy brows, a frill of slate, thick lips that hang over the jaw. |
| Skin, stone, crystal not told apart | Brown cracked hide, grey slate in stepped sheets, dark sea-green crystal, pale crust. |

## What was asked for
| Asked | Done |
|---|---|
| Believable quadruped, rhinoceros and armoured beast of old | Yes. |
| Stronger shoulders, hips, legs | Yes. |
| Better head and jaw | Cheek muscle, closed lips, square nose, small sunk eyes with lids. Teeth only show when it opens its mouth. |
| Naturally overlapping plates, deliberate sizes | See above. Each plate is made of four sheets, each smaller than the one below. |
| Crystals in growth beds, small round large | Yes. |
| Vary size, direction, clearness, breaks; no perfect points | Yes. |
| Veins that connect | Pale threads run over the plates, thicker toward the beds. |
| Throat as an inner organ | See above. |
| Horn wear | Rings, chips, a worn tip. |
| Vulnerable underside and weak points | No plate below the flank: paler, softer belly, the throat, the inside of the legs, the bare rump beside the tail. |
| Mass at rest | The belly hangs, the skin slides down the legs into rings. |

## Movement
The blows, the joints and the way it moves are the old ones. Nothing goes under the floor, every reach is covered (Headbutt, Gore, Tailsweep 2.63 of 2.60, Quake 2.85 of 2.85) except Stomp (1.72 of 1.80), all clips are as long as before.

## What remains
- Landing from Pounce a forefoot turns 80 degrees in one frame, in Quake and Bristle about 60. `biped.Steady` is in use and keeps knees and elbows from flipping, but this is the foot itself being laid flat on the floor.
- When it rears, the plates of the shoulder lift clear of those of the back and a dark gap opens.
- The rump behind the hip has only small plates; it is a weak point by intent, but from behind it looks bare.
- The crystals are not transparent: depth is painted.
- The lights at `Crystal0` to `Crystal4` in `forge/fires.py` still fit. The one in the throat should sit at (0, -.785, .855) on `Nape`, and be weaker.
