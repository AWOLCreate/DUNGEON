# Gloom Bat

`beasts/bat.py`. 47,882 triangles and 12,000 of hair, 59,882 together. Bone names, strike figures and clip names are the old ones.

## What was wrong, and what was done

| The brief's fault | What is there now |
|---|---|
| Wings are rigid sheets | The six skins a side of a real bat: before the arm, between second and third finger, third and fourth, fourth and fifth, the great one to flank and ankle, and the tail skin (half on each side). Each sags between its bones, has folds that run the way it is pulled, and ends in a bow. |
| Wing anatomy | Upper arm with its muscles, a long thin forearm with a sinew, wrist, clawed thumb, four fingers with a knuckle at every joint. |
| Cartoon face | A spear-nosed hunter: broad skull, short muzzle, horseshoe and leaf on the nose, round black wet eyes, folds of a snarl, split lip, fangs, shearing cheek teeth, warts on the chin. |
| Fur of coarse spikes | Fine cards in several sizes: short down on trunk and crown, a fuller ruff on neck and shoulders, lighter below; pale down on cheeks and brow. Arms and skins are bare. |
| No flight anatomy | A keel with the two great breast muscles on it, blade and back muscles, a small drawn-in belly. |
| Noise on the wings | Dark dry leather along the bones, thinner and browner between; fine elastic threads across, vessels from the arm outward, folds from wrist and elbow, wear at the edge. No blotches. |
| Claws and ears unrefined | Ears are cupped gristle, ribbed across, with the inner spear, a notch and old nicks. Curved claws on toes and thumb. |

The rest of the list: each wing is worn in its own places, with torn bays along the edge and a few small holes; legs trail in flight instead of dangling; the eyes have no light of their own.

Level: it hung 16 to 20 cm below its own origin in Idle and Run. The body is now held more level, the legs trail, and all living clips are lifted 4.5 cm. The body (without wings) lies from 10 cm below to 20 cm above the origin in Idle, from 8 below to 16 above in Run. It is not lifted further, since the origin is meant to be its middle. `run.py check` still lists all its clips as "through the floor": it measures from 0, not from the 1.45 m at which the bat flies.

## Second round: the reviewer's faults (QA-1.md)

| Fault | Now |
|---|---|
| 1. CRITICAL. Wing skin not joined to the arm | Cured. The skin is rooted along the whole upper arm and forearm and shares the arm's own weights there. Measured over every clip, every second frame, on some 1,390 skin points a side that lie on the arm at rest: 99 of 100 stay within 3.0 cm of the place they lay on, 6.4 cm in Buffet. No slit is seen in the sheets. |
| 2. Face of an old man, waxy | Round black eye in a wet lid, shorter snout, lip drawn up over long fangs, damp nose, pale down on brow and cheek. |
| 3. Stunned near normal flight, Bite weak, all one brown | Stunned drops about half a metre and flutters on one side. The outline changes by 73 % in Bite's windup. Face and ears are the lightest parts. |
| 4. Worm squiggles for vessels, opaque wings | Vessels branch from the arm to the edge and are never thinner than a texel; none on the ears. The wings are still opaque: see below. |
| 5. Fur of flat ribbons, bald patches, white cards | Smaller cards laid along the coat over a darker painted mat; no white squares. |
| 6. Holes with square corners | Rounded rims, stretched along the pull. The one large hole in the right arm's skin was taken out: it lay on the fold and bent into a chevron. |

`review_5_first` is drawn at the 1.45 m the bat flies at. In Lunge no wing jumps any more.

Checks: `jumps.py` 0 jumps, most in one frame 62 degrees (Flyby, WingR, its neighbours turn as fast); `lands.py` every blow lands.
**None of the three checks sees a wing that leaves its arm.** Once, while this was being made, the whole right skin tore 40 to 65 cm away and all three still passed. Whoever changes `wing()`, `even_()` or the weights must look at `review_1_turn` from in front.

## Still weak

- Light does not come through the wings; that needs a material in Unity.
- The skin before the arm ends in a dark point on the shoulder beside the neck, seen from in front and from the side.
- Buffet stretches the join more than any other clip (6.4 cm at the worst point).
- At full upstroke the skin at the armpit is tightly bunched.
- There is no clip in which it hangs folded at rest; the brief asks for better folding, and what there is is the folded wing in Lunge and Death.
