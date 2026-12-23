# Grave Spider

`beasts/spider.py` (body, coat, blows' figures), `beasts/arachnid.py` (leg, joints, eyes, hair, motion: shared with the Broodmother only).
44,414 triangles and 15,628 of hair. Bone names, strike figures and clip names are the old ones; new bones: `ClawL/R` (fangs), `Palp2L/R`, `Tars0-3L/R`.

## What was wrong, and what was done

| The brief's fault | What is there now |
|---|---|
| Leg shapes repetitive | Four different legs: the first longest and thickest and held forward, the third short, the fourth long and thrown back. Coxa, trochanter, thigh, knee segment, shank and two foot joints each with its own profile. One right leg was lost and has grown again: thinner and paler from the knee down. |
| Leg attachment | All eight come from under the edge of the shield, each from its own coxa seated between the shield and the breastplate. None from the abdomen or waist. |
| Abdomen lacks biological detail | Flattened and long. Four pairs of pits where muscles pull on the skin, folds behind them, a furrow and lung lids below, two pairs of jointed spinnerets, a waist of skin. |
| Eyes simple glowing dots | Eight eyes in sockets in the shell: two large in front, four small below, two set back. Black with a mirror far down. They give back a torch and have no light. |
| Fangs lack articulation | Each chelicera hinges at the brow; its fang hinges at the end of it, lies folded in at rest and swings out before the bite. |
| Surfaces uniform | Shell (dark, one soft gleam), joint skin (pale, matt), belly skin under down, fang horn, eye: five materials. Bands follow the segments. Wear sits on edges and knees, dust on what faces up. |
| Hard and flexible not told apart | A folded skin sleeve in every joint, with weights shared across it. |
| Pedipalps and chelicerae | Rebuilt: palps of three jointed parts with a claw; chelicerae with a bristled edge. |
| Hair | Short down on the abdomen, a fringe round the shield, longer hair on thighs and shanks, brushes under the feet, paired spines under the shanks of the front legs. The face, the grooves and the knee caps are bare. |
| Too near the Broodmother | Long, flat, forward; stands 0.54 m high. |

Motion: the legs no longer leap in Whirl (it goes round in two short hops, the feet carried with it). Dead, it rolls on its side and back and its legs fold in over the breastplate.

## Still weak

- The coat on the legs is sparse; from less than half a metre single cards can be told apart.
- In the quick evasions made by `forge/travel.py` (Skitter, RoundL/R) one shank still turns 70 to 100 degrees in one frame, because the step is that short.
- The scar on the shield is painted and in low relief only.
