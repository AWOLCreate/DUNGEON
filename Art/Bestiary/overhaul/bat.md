# Gloom Bat

`beasts/bat.py`. 48,366 triangles and 7,508 of hair. Bone names, strike figures and clip names are the old ones.

## What was wrong, and what was done

| The brief's fault | What is there now |
|---|---|
| Wings are rigid sheets | The six skins a side of a real bat: before the arm, between second and third finger, third and fourth, fourth and fifth, the great one to flank and ankle, and the tail skin (half on each side). Each sags between its bones, has folds that run the way it is pulled, and ends in a bow. |
| Wing anatomy | Upper arm with its muscles, a long thin forearm with a sinew, wrist, clawed thumb, four fingers with a knuckle at every joint. |
| Cartoon face | A spear-nosed hunter: broad skull, short muzzle, horseshoe and leaf on the nose, small deep brown eyes, folds of a snarl, split lip, fangs, shearing cheek teeth, warts on the chin. |
| Fur of coarse spikes | About 1,600 fine cards: short down on trunk and crown, a fuller ruff on neck and shoulders, lighter below. The face, the arms and the skins are bare. |
| No flight anatomy | A keel with the two great breast muscles on it, blade and back muscles, a small drawn-in belly. |
| Noise on the wings | Dark dry leather along the bones, thinner and browner between; fine elastic threads across, vessels from the arm outward, folds from wrist and elbow, wear at the edge. No blotches. |
| Claws and ears unrefined | Ears are cupped gristle, ribbed across, with the inner spear, a notch and old nicks. Curved claws on toes and thumb. |

The rest of the list: different wounds on each wing (three torn bays and three holes on the right, two small nicks and three pin-holes on the left); legs trail in flight instead of dangling; the eyes have no light of their own.

Level: it hung 16 to 20 cm below its own origin in Idle and Run. The body is now held more level, the legs trail, and all living clips are lifted 4.5 cm. The body (without wings) lies from 10 cm below to 20 cm above the origin in Idle, from 8 below to 16 above in Run. It is not lifted further, since the origin is meant to be its middle. `run.py check` still lists all its clips as "through the floor": it measures from 0, not from the 1.45 m at which the bat flies.

## Still weak

- Light does not come through the wings; that needs a material in Unity.
- On the breast some locks lie across one another when it hangs still.
- At full upstroke the skin at the armpit is tightly bunched.
- There is no clip in which it hangs folded at rest; the brief asks for better folding, and what there is is the folded wing in Lunge and Death.
