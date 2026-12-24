# Alpha Hound

`beasts/alpha.py` (a creature of its own now, no longer gear on the Hollow Hound), on `beasts/canine.py`. 59,664 triangles with its hair, under the budget of 60,000. Drawn 1.32 times larger in the game, as before.

## What was wrong, and what was done

| The brief's fault | What is there now |
|---|---|
| Muzzle too long and narrow | A third shorter than the Hollow Hound's, with a thick bridge, flews over the fangs and a chin; the skull itself is larger. |
| Horns attached, not grown | A boss of bone lies over the brow like bark over a nail; both horns come out of it, and the skin rises round their roots in a rolled collar. Growth rings, wide at the root and close toward the tip. |
| Asymmetrical horn damage | The left horn is whole. The right one is broken off half way: a slant of splinters, long dull. |
| Mane of rigid sticks | Three layers: an under-mane, long locks over it, a crest along the neck, and a beard under the throat. They swing. |
| Forelegs too thin | A third thicker bone, muscle on the forearm. |
| Paws lack mass | A quarter larger than the Hollow Hound's. |
| Shoulder underdeveloped | Chest half as wide again, blade and upper arm in proportion, neck as deep as the chest. |
| Ribs separate objects | The wound is small and high; the ribs in it are those of the cage. |
| Purple painted on | Gone. A faint ember violet lies under the thin skin beside the wound, and in the cavity. |
| Tail like feathers | A short brush on real tail bones. |
| Too like the Hollow Hound | Back slopes like a hyena's, the weight is all in front, the head hangs low and forward, colour is dark umber, three old claw scars on the right shoulder, amber eyes. |

It carries its head 9 degrees lower than the other hounds in every clip (`rig`, `post`).

## Second round: the reviewer's faults (QA-1.md)

| Fault | Now |
|---|---|
| 1. Bald, waxy, mild head | Pale haired face against a dark mane, heavy brow over an amber eye with a black pupil, lip torn open over the teeth, scars across the bridge. The ears can be seen behind the horns. |
| 2. Mane of flat ribbons, shoulder hidden | Narrower tips in mixed widths, more of them at the root; the mane is open over the shoulder, where the scars show. |
| 3. Ribs four sticks in a rectangle | Slanting, tapered, unequal ribs in a ragged wound, with dark depth and broken strips of hide. |
| 4. Violet bruise on the hip | Vessels under the skin that run out from the wound. |
| 5. Head under the horns, weak windups | The head goes up and aside before the blow. The outline changes by 47 % in Bite (was 31) and 53 in Lunge (was 26). |
| 6. Over budget, clay collars | 59,664 triangles. The collars are creased bark-like bone. |

Checks: `check` nothing under the floor; `jumps.py` 0 jumps, most in one frame 46 degrees; `lands.py` every blow lands, Zigzag and SpringL only at some distances.

## Still weak

- The mane hides the shoulder that was modelled: blade and muscle can be read only in the clay without hair, and in the movement.
- Dead, it lies on one horn and its neck, so the head is a little propped up. That is where the horn holds it.
- Rift covers 2.11 m of its 2.20.
