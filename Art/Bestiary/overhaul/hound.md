# Hollow Hound

`beasts/hound.py` (its joints, measures, coat), `beasts/canine.py` (skeleton, muscle, head, hide, hair and motion of all three hounds), `beasts/calm.py` (keeps a leg from leaping within a frame).
41,764 triangles and 11,624 of hair. Bone names, strike figures and clip names are the old ones.

## What was wrong, and what was done

| The brief's fault | What is there now |
|---|---|
| Muzzle too long and narrow | A short wedge: brain case, brow and stop, cheek arch, and a jaw muscle from the arch to the corner of the jaw that makes the back of the wedge wide. |
| Horse-like face | A wolf's skull: eyes set slanting and forward under the brow, a drop between brow and nose, lips drawn up in folds, nose leather, ears that are cupped triangles with torn edges. |
| Thin limbs | Upper arm, elbow with its point, forearm thick above and sinew below, a real wrist with the stopper pad; thigh, knee cap, shin, heel string standing off the bone, hock. |
| Shoulder | A blade with its ridge and two muscles lies on the ribs, its top edge above the backbone; a three-headed muscle fills the corner to the elbow. |
| Ribs decorative | Eleven ribs a side are one cage. Most lie under the hide and show as ridges; on the right the flank has rotted away and the same ribs run on, bare, through the hole. One is broken. |
| Fur like stiff feathers | About 2,000 strand cards in eight kinds (short coat, ruff, hackles, belly fringe, breeches, elbows, tail), laid the way hair lies on a dog, thinner where it is mangy. Roots are ragged so that no line shows. |
| Small paws | Broad paws of four arched toes with pads and blunt claws. |
| Corruption lacks depth | It is inside: a dark room behind the ribs, dead lungs in it, a dull violet in their cracks. No purple on the coat. |

The rest of the list: deep narrow chest, tucked loin, hip bones and backbone showing (muscle loss); a hem of dried hide and jerky between skin and bone; the left half of the muzzle worn to the skull (right side of the body); one eye gone to milk, the other with a small violet pupil; carnassials, fangs and incisors, tongue; a tail that is bone and brush.
It differs from the Alpha by being narrow, level and bare, and from the Shadow by being whole, dry and grey-brown.

Motion: the shoulders leapt 110 to 160 degrees within one frame in SpringL, SpringR, Bow and Zigzag. `calm.py` finds such a frame, lifts the trunk a little over the leg and solves the leg again. The most a shoulder now turns in one frame is 46 degrees in those four clips, 59 in StrafeL.

## Still weak

- The painted hair on the bare lower legs has a slight weave seen from a hand's breadth.
- From half a metre single cards can be told apart, most of all on the haunch.
- One lock at the right shoulder stands off a few centimetres in the resting pose.
- In Zigzag and Harry a forearm or thigh still turns 63 to 69 degrees in one frame, because the step is that short.
- Rift (the vomited fire) covers 2.13 m of its 2.20: the muzzle is shorter than it was. Its radius of 1 m makes up for it.
