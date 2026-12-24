# Crypt Skeleton

59,933 triangles, everything in one mesh (no hair mesh any more: one draw less). 2048 skin, 639 texels a metre. All of it in `beasts/skeleton.py`.

A warden of the crypts of Kista, killed by a thrust under the left arm and buried with honour by those who were left.

## The faults
| Fault | Answer |
|---|---|
| Anatomy needs refinement | Built bone by bone: 24 vertebrae, 12 pairs of ribs with their gristle, breast bone, collar bones, shoulder blades with spine and hook, pelvis with sacrum, two bones in forearm and shin, kneecaps, ankle, heel and arch. |
| Bones smooth and uniform | Swollen, porous ends, long checks down the shafts, chipped edges, each bone stained by what lay on it. |
| Shoulder armour poorly defined | Three lames on rotten leathers, buckled to the gorget. |
| Clothing stiff | Tabard, shroud and mail are thick, folded, torn, and hang from belt, pins and yoke. |
| Sword like a damaged rod | A flat-diamond blade with a fuller, two edges with nicks, point, straight guard bent at one end, leather grip, wheel pommel. |
| Hands do not grip | Each finger bone now lies against the grip, the thumb over the first finger (second round; the first version stood open). |
| Little storytelling | Two ribs cut through and one lost, a sword cut in the brow, burial band round the jaw, shroud pins, the keys. |
| No historical identity | The broken ring over the nail on gorget, tabard and pommel, nearly worn away. |

## What was asked for
| Asked | Done |
|---|---|
| Correct skull, jaw, teeth, sockets, sutures | 14.5 by 18.5 cm; free cheek arches, nasal opening with its septum, sutures, each tooth its own, some lost. |
| Rib cage, clavicles, scapulae, spine, pelvis | Yes. |
| Elbow, knee, ankle, wrist | Pulley and hook at the elbow, two condyles and kneecap, eight wrist bones. |
| Individual finger bones | Five metacarpals, fourteen phalanges to a hand. |
| Rigid segments | No bone bends: each hangs whole on one joint. Dried sinew spans the gaps. |
| Discolouration and mineral stain | Ivory, brown, rust and copper; the shins stood in flood water. |
| Cracks, damaged edges | Yes. |
| Better armour fragments and clothing | Gorget, left shoulder, mail, vambrace, greave, belt with an empty scabbard. |
| Cloth thickness, folds, tears, gravity | Yes. |
| Sword with blade, edge, fuller, guard, grip, pommel | Yes. |
| Held correctly | Looked at in Idle, Guard, Walk, Swing, Reverse, Overhead, Thrust. |
| Occupation and allegiance | The keys of the crypt; the kingdom's mark. |
| The remains of an actual person | See above. |

## Second round: the reviewer's faults
| Fault | Answer |
|---|---|
| 1 The sword hand does not close, no thumb round it | Laid anew: hilt deeper in the hand, each of the three bones of a finger touches it all the way round, the thumb closes over the first finger. Looked at in Idle and Guard from both sides. |
| 2 Breastplate's collar stands in the air; shoulder bone through the mail | The collar is gone. The upper half of a breastplate lies on ribs and breast bone, slipped 11 degrees, broken below, on one strap over the left collar bone. The mail lies on a form of the shoulder that is wider than the bone and turns with the arm. |
| 3 Ribs kinked, some stop short; loins a twisted rope | Every rib is one smooth bow with its gristle to the breast bone (two cut and one lost on purpose), broader in front, flatter behind. Loins: waisted bodies, a dark disc between each two, processes. |
| 4 No threat at rest | Weight on its right leg, left foot set out, hips and shoulders tilted against each other, sword half raised out to its side. |
| 5 Cloth flat boards, coarse weave, pixel hems | Two or three heavy folds from the pins and the belt, a flat field between, hems uneven with one deep tear and real threads; weave is thread by thread irregular and no longer beats. |
| 6 Eye points hexagons, off centre | Round points of 3 mm, deep in the middle of the sockets. |

## Movement
Every reach covered (Thrust 2.07 of 2.05), all clips as long as before, `lands`: every blow lands, `jumps`: none. No blow was changed; only Idle. For one frame of the fall (Death, 0.7 s) the longest tip of the tabard goes 4 cm into the floor. The sword arm no longer goes through the ribs in Swing, Reverse, Reap and Reel (it went up to 9 cm in).

## What remains
- The mark on the tabard is so far worn that it reads as two loose stitches; only gorget and pommel say it.
- The pelvis with the belt round it looks like a bowl from the front and above.
- The game's skeleton has no joint for every vertebra: neck, chest and loins turn as blocks, and in the deepest bends the gap between two blocks opens.
- The fire that the game lights in its rib cage (`forge/fires.py`) belongs to the old body.
