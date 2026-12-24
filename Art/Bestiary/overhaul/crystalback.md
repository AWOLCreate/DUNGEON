# Crystalback

75,600 triangles. One 4096 skin. All of it in `beasts/crystalback.py`; the crystals are cut by `beasts/rocks.py`.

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
| Face lacks identity | One great horn, the second broken to a stump, a pale shield of old bone over brow and nose, a frill of slate, thick lips that hang over the jaw. |
| Skin, stone, crystal not told apart | Calm grey hide that folds only at the joints, grey slate in stepped sheets, dark sea-green crystal, pale crust. |

## What was asked for
| Asked | Done |
|---|---|
| Believable quadruped, rhinoceros and armoured beast of old | Yes. |
| Stronger shoulders, hips, legs | Yes. |
| Better head and jaw | Cheek muscle, closed lips, square nose, small sunk eyes with lids. Teeth only show when it opens its mouth. |
| Naturally overlapping plates, deliberate sizes | See above. Each plate is made of four sheets, each smaller than the one below. |
| Crystals in growth beds, small round large | Yes. |
| Vary size, direction, clearness, breaks; no perfect points | Yes. |
| Veins that connect | Veins run from bed to bed only, thick where they leave the crust and thin between. |
| Throat as an inner organ | See above. |
| Horn wear | Rings, chips, a worn tip. |
| Vulnerable underside and weak points | No plate below the flank: paler, softer belly, the throat, the inside of the legs, the bare rump beside the tail. |
| Mass at rest | The belly hangs, the skin slides down the legs into rings. |

## Second round: the faults of QA-1
| # | Fault | Answer |
|---|---|---|
| 1 | Crystals are painted green stone | New `rocks.glass`: dark clear body, bright edges, a few planes inside, light at the root only, scum at the foot. Every crystal stands deeper and has a crust of its own round its foot; the first distance model keeps every bed and every crystal whole, and in the last one they still stand in their crust. |
| 2 | Veins one width everywhere, hide one mud net | Veins follow a course from bed to bed, thick to thin. The hide is calm; small scale and folds only at joints and neck. |
| 3 | Head low-key and brown; two blows begin alike | The bone shield is the lightest thing on it, much heavier jaw muscle, grey hide. Headbutt draws the head up and back with the mouth open and shows the throat; Charge lifts it, paws three times, then drops the horn. |
| 4 | Plates soft as dough, shin plates like coins | Thin broken rims with steps; the greaves are bent round the leg. |
| 5 | Throat cannot be seen from the front | The slits run round to the front of the neck, the organ is brighter and lights the lips of the folds. It shows from the front as soon as the head comes up (Headbutt, Bristle, roar) and from every side view; with the head carried low it is covered, which is the beast guarding it. |
| 6 | Not yet one of Kista | A miner's pick grown fast between the plates of the back, a bolt broken off in the shoulder, a mine shackle with two links on the right hind leg. |

The disc under the chin that looked painted on is gone since the first round; the organ is a body behind the slits.

## Movement
- Headbutt and Charge as above; times, reach and damage unchanged.
- On its guard it stands 4.5 cm lower, legs a little bent. That takes the whip out of the sidestep: the foreleg that turned 49 degrees in one frame now turns 41.

## Checks
`check`: nothing through the floor. `jumps.py`: none (most in one frame 48 degrees, Headbutt FootL). `lands.py`: every blow lands; Tailsweep and Pounce only at some distances, as before.

## Crystals in Unity
The sheet is painted to hold without refraction. If a material is wanted: pieces `crystal`, `crystallet`, `shard`, `crust`, `scale` (this one and the Cursed Brute); smoothness .85, metallic 0, a specular of .04 to .06, base map kept, emission from the emission map, a rim of 1.5 to 2 power in the edge colour; transparency not above 15 %, or the foot in the crust shows through.

## What remains
- When it rears, a dark gap opens between the plates of shoulder and back.
- The crown crystals are seen from 2.4 m as two or three dark shapes with bright edges; the inner planes only from nearer.
- For `forge/fires.py`: `Crystal0` to `Crystal4` still fit; the throat light at (0, -.785, .855) on `Nape`, weak.
