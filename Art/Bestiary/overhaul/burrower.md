# Burrower

`beasts/burrower.py`. 48,590 triangles and 12,176 of hair, 60,766 together. Bone names, strike figures and clip names are the old ones; every blow covers the reach it is written with.

## What was wrong, and what was done

| The brief's fault | What is there now |
|---|---|
| Head like a separate bone plate | The skull is the wedge: broad at the neck, flat and wide at the lip. The armour is callus of its own hide, in scutes, thickening toward the lip into one plate worn smooth and scored lengthwise. One mesh with the head; it thins out over the nape and down the back, where the tunnel roof rubs. |
| Pink frills like artificial fins | A pair of hearing membranes at the ear slit. Seven ribs of gristle with knuckles come out of a muscular cuff behind the cheek; the skin between them sags, has vessels, a dry nicked edge and several tears in different places on each side. Pink-grey. They lie back along the neck and fold when it digs. Each still breaks off by itself. |
| Forelimbs without digging anatomy | A mole's arm: broad blade, packed shoulder, short thick upper arm, long point of the elbow for the three-headed muscle, forearm of four bellies, a wrist broader than the arm, a spade of a palm with a sixth false finger on its inner edge. |
| Claws too long, unsupported | A third shorter, much thicker, guttered beneath, ground blunt; one broken. Each grows out of a fold of skin on a knuckled finger. |
| Skin noisy | Three quiet materials: clay hide, horn, soft belly. Creases only at the neck rolls, elbows and flank. |
| Hindquarters underdeveloped | Hip, buttock, thigh and calf that can push; a flat foot with five toes. |
| No evolutionary purpose | See above: everything drives or serves the wedge. |
| Face lacks detail | Eyes grown shut to a bead under a fold; two layers of jaw muscle; lips that close behind the teeth; chisel teeth above and below; nostrils under the lip with ten short feelers round them; whisker pads. |

The rest of the list: thick ringed tail; belly soft, bare, pink-grey, seen when it rears (Maul) and when it dies; earth in the folds, caked and cracked on the hands; elbows and wrists rubbed raw; stiff whiskers in rows; short coarse hair brushed backward.

## Second round: the reviewer's faults (QA-1.md)

| Fault | Now |
|---|---|
| 1. CRITICAL. The jaw drags the nose feelers down | Cured. Everything before the lip belongs to the skull. In the windups of Bite, Rake and Scythe the mouth opens and the feelers stay round the nose. |
| 2. Fur of crumbs and shingles | Longer, narrower guard hair, denser and in fewer places: mantle, flank skirt, buttock, back of the arm. Bare elsewhere. |
| 3. Snout like a duck's bill | A thicker lip worn away unevenly, nostrils and raw flesh to be seen from in front. |
| 4. Brown on brown, no story, stiff frills | Dry pale clay on head, hands and back, dark damp belly. A corner of dressed stone has healed into the hump, dead roots are caught under the callus. The frills hang at their ends and are torn; thinner ribs. |
| 5. Scutes a cobble pattern of one size | Twenty-six are modelled as horn of their own, large on the crown, small toward cheek and shovel. They show in the clay. |
| 6. Folded frills push through the shoulder | They fold higher, along the nape. Looked at in Bite, Run, Burrow and Spring: clear of the shoulder. |

The claws have lost their grain of small cells and are plain worn horn.

Checks: `check` nothing under the floor but Erupt and Burrow, which are meant to be; `jumps.py` 0 jumps; `lands.py` every blow lands. The outline changes in the windup by 35 % (Bite) to 77 % (Maul); Weave is the weakest with 29 %.

## Still weak

- Seen from the front the forelegs still look a little like an ape's arms: they are as long as the clips need, and a mole's are shorter.
- 472 texels a metre, half of what the hounds have, because it is twice as large. The hide is a little soft from half a metre.
- Loose hairs at the edge of the coat still sparkle against a light background.
- The ribs of the frills are rather straight between their root and the drooping end.
- **RoundL, for whoever owns `lively.py`:** in its last two frames the right hand hops from 20 to 35 cm and comes down again, and turns 42 and then 50 degrees at the wrist. RoundR ends quietly. The cause is where the clip ends in the stride. Tried on a copy: with 1.18 s instead of 1.14 in the burrower's `Round` line no hand or foot turns more than 43 degrees either way, and RoundR stays quiet. Not changed here. `jumps.py` does not count it, because the frame before it turns nearly as far.
- The membranes glow by a hair's breadth to look thin; real light through them needs a material in Unity.
