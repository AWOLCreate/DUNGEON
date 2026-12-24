# Dungeon Scavenger

58,900 triangles, one mesh, one draw (hair and threads are part of the body's mesh). 2048 skin, 582 texels a metre. Anatomy in `beasts/goblin.py`, clothes in `beasts/clothes.py`, the creature in `beasts/scavenger.py`.

## The faults
| Fault | Answer |
|---|---|
| Face reads as cartoonish | New skull with brow ridge, cheekbones, temples, masseter and lean cheeks; lids half over the eye; nasolabial and brow folds only where the muscles pull. |
| Nose and ears dominate | A long drooping nose of its own, its tip over the lip. The ears lie back along the skull; the right one is a healed, notched stump. |
| Limbs too thin | Upper arm and forearm have their own muscles; the forearm is the heavier. Thigh, two-bellied calf, shin edge, tendon. |
| Hands and feet lack refinement | Three bones to a finger with knuckles, cords and pads; four-toed foot with arch, heel and ankle bones. |
| Clothing generic | A man's shirt with one sleeve gone, a jerkin cut down from a larger one, breeches out at the knee, each mended with a different patch. |
| Backpack and accessories lack a story | A frame of sticks with a mended sack, bedroll, a dead man's kettle hat, a sword hilt without its blade, a lantern, a coil of rope. |
| Club simplistic | A blackthorn root with cut side shoots, bound with a stolen door hinge, nails, rawhide over the splits. |

## What was asked for
| Asked | Done |
|---|---|
| Grounded goblinoid | Hunched to about 1.1 m at the crown; head a sixth to a seventh of standing height. |
| Skull, jaw, nose, brow, ears, face muscles | See above. |
| Hand anatomy and grip | The right hand closes round the club; looked at close in Idle, Guard, Walk, Swing, Overhead, Jab. |
| Stronger forearms and calves | Yes. |
| Believable hunched posture | Pelvis, bent spine with its processes, shoulder blades standing off, neck craned forward. |
| Asymmetrical repairs | Knee patch, side patch, sack patch, bark splint on one shin, rag on the other. |
| Stitching, patches, worn seams, fastenings | Real stitches, crooked lacing through eyelets, toggles, buckles on belt, straps and bracer. |
| Leather thickness and variation | Four leathers of different age, cut edges 5 to 8 mm thick. |
| Pack and pouches around real scavenging | Four pouches made of different things, a ring of keys. |
| Trophies, salvage | Necklace of rings, buckle and a tooth; earring. |
| Better club | See above. |
| Scars, torn ear, broken teeth, wear, used sparingly | One stitched scar over the dome, torn right ear, crooked and missing teeth. |
| Intelligent, opportunistic, not heroic | Watches from under the brow; weight low; carries more than it wears. |

## Movement
Elbows and knees no longer leap in Whirl (124 degrees in one frame before, 51 now, which is the blow itself). The arm no longer goes through the breast in Swing, Reverse and Rush. All blows as long as before; every reach covered.

## Second round
| Fault | Answer |
|---|---|
| 1 Weave too coarse | Real threads, a third of the size, another for shirt, sack and wool (`forge/mats.py`). |
| 2 Ear like a cut box, blank dome, flat orange eyes | Torn ear tapers, notched and healed. Lank locks of real hair behind the ears, a stitched scar, veins, spots. Eyes sit under a wet, reddened lid with its shadow on them; darker amber, smaller pupil field. Its face is its own: the Armored and the Trickster have others. |
| 3 Wasp waist, jerkin like a dress form | Thicker waist, a slack belly under a lower belt, creases where the leather folds. |
| 4 Hilt, hat and patches outshine the face | Dulled; the skin is the lightest thing on it. |
| 5 Straps end in the air | They run over the shoulders and are lashed round the poles of the frame, the loose end under a keeper. They move with the jerkin. |
| 6 Hems and scarf in steps, club a ball with a nipple | Threads and unequal tears; the club's head is a root burl with sawn-off shoots. |

Checks: every reach covered (Kick 1.06 of 1.05), all clip lengths as before, 0 jumps (most 48 degrees, an arm in Parried), every blow lands at every distance. No blow's motion changed.

## What remains
- Seen from the player's eye the pack's bedroll stands as high as the head and takes some of the contrast from the face.
- The fingers of the left hand do not move on their own.
- In Death the pack stays rigid on the back; nothing falls out of it.
- Without the game's cloth moving them, the end of the scarf lies 5 cm in the floor in Dead, and the apron touches 7 cm into it for a moment in Tumble and Jig.
