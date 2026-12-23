# Armored Scavenger

57,400 triangles and 420 of thread cards. 2048 skin, 485 texels a metre. Anatomy in `beasts/goblin.py`, clothes in `beasts/clothes.py`, the creature in `beasts/armored.py`.

## The faults
| Fault | Answer |
|---|---|
| Head and ears exaggerated | The Scavenger's new skull, heavier in the jaw. The ears lie back and come out through slots in the helmet; the left one is a stump. |
| Armour like loose costume pieces | Three layers that hold each other: quilted coat, mail over the shoulders, plate. Every plate hangs on a strap, a rivet or a leather that can be followed to where it ends. |
| Rust painted at random | Rust begins in dents, at rivets, under straps and along lower edges; what rubs is bare metal. |
| Helmet ignores the anatomy | A man's sallet hacked open at the sides, leather sewn over the raw edges, quilted cap showing where the iron stops. |
| Limbs too thin | Half as broad again as the plain one across the shoulders; upper arm, forearm, thigh and calf to match. |
| Club simplistic | A flanged mace: ash haft, two langets, seven flanges, one bent over and one with a bite out of it. |
| No convincing attachment | Shoulder straps with buckles, flank straps, laced back, tassets on hangers, greave wired on. |
| Too like the standard one | Lower, broader, carries nothing but what mends its armour; no pack, no club. |

## What was asked for
| Asked | Done |
|---|---|
| Goblinoid anatomy, species kept | Same head and hands as the Scavenger, built from the same file. |
| Less cartoon in the face | Small eyes under the brow band, closed heavy mouth, few teeth. |
| Shoulders, forearms, wrists, hands, knees, feet | Yes; the feet are wound in rags with the toes free. |
| Believable medieval construction | Breastplate with a keel, rolled neck edge and two lames below; pauldron cop with three lames; elbow, vambrace, knee and greave on the left. |
| Straps, buckles, rivets, hinges, overlap | All modelled. |
| Openings for the ears | See above. |
| Padding beneath metal | The coat shows at neck, arms, skirt and through its splits. |
| Meaningful coverage | The left, which it turns to the enemy, is all iron; the mace arm is leather with splints. |
| Taken from the dead and refitted | Breastplate cut off with a chisel at the foot and hammered wider; the hole that killed its owner patched with a piece of a pan. |
| Asymmetrical repairs | Knight's shoulder left, boiled leather right; iron knee left, hide right. |
| Corrosion, dents, scratches, bare edges | Yes. |
| Wood grain, grip wrapping, reinforcement | Grain and wear on the haft, leather in the grip, langets and rings below the head. |
| Defensive, confident posture | Left shoulder forward, weight low, mace held back. |
| Visibly harder to kill | Broader and lower by outline, iron on the side it shows. |

## Movement
All blows as long as before, every reach covered, nothing through the floor. The mace arm no longer goes through the breastplate in Swing, Reverse, Ankles, Rush and Tumble (it went up to 12 cm in). Grip looked at in Idle, Guard, Walk, Swing, Reverse, Overhead, Jab, Leap.

## What remains
- The torn edges of the mail and the coat's collar are coarse from under half a metre: the steps of the mesh show.
- The rolled mail and the gauntlet on its back do not swing.
- In Reverse the whole body folds low over the arm; from the side the breastplate's lower edge meets the thigh.
- Jab, Leap and HitAndRun still have one frame in which the upper arm turns 70 to 76 degrees. That is the speed of the blow; I left it.
