# Deepcrawler

`beasts/deepcrawler.py` (all of it), joints, horn and eyes from `beasts/arachnid.py`.
Skin 4096. Bone names, strike figures and clip names are the old ones. New bones: seven more in the body (every segment has its own), legs 5 to 10, `Tars`, `Hook2`, `JawTipL/R`.

## Second round (answers to QA-1)

| Fault | What is there now |
|---|---|
| 1 Broken posture unseen (critical) | `Stunned`: the front third has fallen on its side, the pale belly turned to the player, the claws hang open; the legs of the fallen part work out of time, some in the air, some scraping. The hind part still stands. Length 1.9 s. `Parried` ends half way down, `Recover` gathers the legs one after another. |
| 2 Lies flat, head lowest, brown on brown | It carries its first four segments in an S, the head at 0.7 m, in `Guard`; less in `Walk`, half in `Run`, a third at rest. The legs of a lifted segment go with it. Edge of the head shield, mouth and claws are pale horn; the rest is darker. `Snip` and `Flurry` rear up before they strike. |
| 3 No sign of the place, feet slide | Lime and mortar dust in the grooves of the plates, long gouges across them where it has forced itself through cracks. The feet do not slide in the game: `MonsterLively.Footfall` plays Run at 1.25 x, so 4.0 x 1.25 = 5.0 m/s. The rounds are longer all the same (Walk .42 s, Run .31 s). |
| 4 The legs are one comb | Front pairs half as long, reaching forward; middle pairs wide; last ones trail. The fourth leg on its right is a stump, healed over at the knee. |
| 5 Same pale rim on every plate, slate as stripes | Wear only on the crests and the corners that scrape, different on each plate. Slate darker and in fewer, larger beds. |
| 6 Stray hair cards | Gone from the legs. 74 cards are left: tips of the feelers and a beard under the jaws. |

Also: `Curl` now throws itself half a metre farther and touches at every distance it is used from. `HeavyHit`: no feeler jumps any more. `BodySweep` to the right reaches 2 cm farther.
66,396 triangles and 296 of hair. `check`: nothing through the floor on it (the 7 to 9 cm in Hang, Drop and Descend are the clips from the ceiling). `jumps.py`: none, most 88 degrees (Sidewind). `lands.py`: every blow lands at every distance.
For the hit areas: the front is raised now, and the bones `Shin3R`, `Tars3R`, `Foot3R` carry no geometry.
Still weak: from 2.4 m in red torchlight body and floor are near in tone, the head alone stands out. The slate shows some straight cut edges from very near.

## What was wrong, and what was done

| The brief's fault | What is there now |
|---|---|
| Legs like repeated spider limbs | Eleven walking pairs, one to a segment, short and steep in front, longest in the middle, trailing at the back; each with hip, two thigh joints, shank and two foot joints, bells at the joints, paired spurs. A twelfth pair does not walk: two toothed hooks held out behind. |
| Segmentation lacks logic | Twelve segments, long and short in turn as in a real one. Each is one back plate, one belly plate, one pair of legs, one bone. |
| Stone growths random | Slate flakes in beds along the middle of the back, thickest where it scrapes the roof of a crack, all split the same way. The shell has grown up round the foot of each. |
| Overlapping armour | Each back plate lies over the front of the next; pale skin shows between them when it bends. |
| Cartoon head, bright simple eyes | A flat shield, wider than long, with a brow over four small black eyes on each side. They have no light. |
| Mandibles lack articulation | Venom claws hinge under the head and their black fangs hinge again on the claws. Behind them a gorget, mouth parts and teeth. |
| Sensory pits | Three on each side between eye and feeler, with a very faint blue-green at the bottom. The only light it has. |
| Feelers | Nineteen joints each, bending over four bones. |
| No vulnerable underside | Thin, soft belly plates the colour of parchment and pale flanks. Shows when it rears (Impale), curls, hangs and lies dead. |
| Could not bend | It bends over twelve joints: goes round in a ring in Curl, sways as it walks. |
| No predatory outline | A plated ribbon low to the floor with a wide killing head: 0.73 m to the knees. |

Motion: Death was rewritten. The legs fold in, it rolls over its own edge and lies on its back in a curve on the floor; the leap within one frame is gone. HeavyHit no longer whips the head half a metre in a frame.

## Still weak (first round)

- In Death the folding legs lift it 0.3 m off the floor for a quarter of a second before it turns over. It reads as a cramp.
- From straight in front the feelers cover part of the pits and eyes.
