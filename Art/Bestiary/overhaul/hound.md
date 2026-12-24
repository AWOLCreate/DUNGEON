# Hollow Hound

`beasts/hound.py` (its joints, measures, coat), `beasts/canine.py` (skeleton, muscle, head, hide, hair and motion of all three hounds), `beasts/calm.py` (keeps a leg from leaping within a frame).
44,716 triangles and 13,556 of hair, 58,272 together. Bone names, strike figures and clip names are the old ones.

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

The rest of the list: deep narrow chest, tucked loin, hip bones and backbone showing (muscle loss); a hem of dried hide and jerky between skin and bone; the left half of the muzzle worn to the skull (right side of the body); one eye gone to milk, the other a dull violet; carnassials, fangs and incisors, tongue; a tail that is bone and brush.
It differs from the Alpha by being narrow, level and bare, and from the Shadow by being whole, dry and grey-brown.

Motion: the shoulders leapt 110 to 160 degrees within one frame in SpringL, SpringR, Bow and Zigzag. `calm.py` finds such a frame, lifts the trunk a little over the leg and solves the leg again. The most a shoulder now turns in one frame is 46 degrees in those four clips, 59 in StrafeL.

## Second round: the reviewer's faults (QA-1.md)

| Fault | Now |
|---|---|
| 1. CRITICAL. Not to be found, blows not announced | Cured. Pale ash on head and back over dark legs, so it stands out on the floor in both torches. In the windups the head goes up or aside with open jaws and the forelegs spread or lift; in Lunge it goes down between spread legs; the blows keep their times. The outline changes by 58 % in Bite, 50 in Snap, 46 in Swipe, 77 in Rake, 57 in Lunge. |
| 2. Head a bald mask | Short hair, painted and in cards, over cheek, brow and throat, thinning toward the muzzle; deeper stop and folds of the lip. |
| 3. Bone and ribs like cut-outs | The muzzle bone lies below a rim of dried hide. The ribs slant backward, taper, and differ in length; one is broken; torn strips cross them. |
| 4. Fur like feathers, corduroy legs | Several lengths and narrower tips, clumps that lie differently; the legs are quiet. Locks that stood straight up are dropped. |
| 5. Says nothing of where it lived | A kennel collar with its buckle and a length of broken chain. |
| 6. Eye loose in its hole | Modelled lids lie on the ball. |

Tongues do not jump in Pounce, Rake or HeavyHit any more.

Checks: `check` nothing under the floor; `jumps.py` 0 jumps, most in one frame 66 degrees (Bite, EarL, its neighbours turn too); `lands.py` every blow lands.

## Still weak

- From half a metre single cards can be told apart, most of all on the haunch.
- Rift (the vomited fire) covers 2.13 m of its 2.20: the muzzle is shorter than it was. Its radius of 1 m makes up for it.
