# Deepcrawler

`beasts/deepcrawler.py` (all of it), joints, horn and eyes from `beasts/arachnid.py`.
67,072 triangles and 2,784 of hair. Skin 4096. Bone names, strike figures and clip names are the old ones. New bones: seven more in the body (every segment has its own), legs 5 to 10, `Tars`, `Hook2`, `JawTipL/R`.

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

## Still weak

- In Sidewind, Coil and RoundR (`forge/travel.py`) single shanks turn 80 to 90 degrees in one frame.
- In Death the folding legs lift it 0.3 m off the floor for a quarter of a second before it turns over. It reads as a cramp.
- The feet pass at 1.8 m/s in Walk and 4.0 in Run; it moves at 5.0. The stride is as long as these legs allow.
- From straight in front the feelers cover part of the pits and eyes.
