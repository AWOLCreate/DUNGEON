# Broodmother

`beasts/broodmother.py`, a build of its own; leg, joint, eye, hair and gait code shared with the Grave Spider in `beasts/arachnid.py`.
72,904 triangles and 12,758 of hair and silk sheets. Skins 4096. Strike figures, clip and bone names are the old ones; new bones: `Belly` (the sagging part, lags behind), `ClawL/R`, `Palp2L/R`, `Tars0-3L/R`.

## What was wrong, and what was done

| The brief's fault | What is there now |
|---|---|
| Skull and bones placed on the abdomen as decoration | A whole body is wound into the silk on the right flank: shoulders, arm, drawn-up knees. Only its skull and one dried hand are outside. |
| Legs repetitive | Short and stout, drawn in round the belly. The first pair longest and carried raised, the third shortest. Segments differ in girth; skin sleeves in every joint; spines under the shanks. All eight from under the shield. |
| Abdomen lacks biological structure | Swollen with eggs: the old shell has come apart into six plates on the back and seven on each side, which lie in hollows of the stretched skin; the skin bellies out in rings between them. Vessels under the skin, eggs showing through low down, folds at the root and round the vents, spinnerets, lung lids. |
| Egg clusters randomly attached | Four paper sacs in one bed of silk felt on the left flank, tied by threads to the plates and spinnerets. One has hatched: torn open, eggs inside, young climbing out and over her back. |
| Fangs oversized, no support | Shorter, strongly curved, each hinged under a deep swollen jaw block, striking straight down (the hunter's close sideways). Folded against the jaw at rest. |
| Surface detail uniform | Shell, plate, stretched skin, joint skin, silk, sac paper, egg, bone, dried hand: nine materials. The belly between plates and vents is left quiet. |
| Too similar to the Grave Spider | Other proportions, other shield (high, with a deep bowed slit and knobs), eyes crowded on one knob, other jaws, other stance. |
| Asymmetrical webbing, old prey, damaged sacs | Sacs left, prey right; sheets of torn silk of different size on each side; a dent and scar in the shield. |
| Abdomen visibly heavy | Hangs to a hand's breadth from the floor; `Belly` stays behind when its root is raised. |
| Maternal defensive posture | In guard she sits back over the brood, both forelegs up, jaws lifted. At ease the feet are down. |

Motion: legs no longer leap in Whirl. Planted feet go by at 1.25 m/s in Walk and 2.71 in Run, against a speed of 3.4 (the old figures of 2.1 and 5.2 could not be reproduced with `forge/travel.py`'s own measure). Slam now reaches the floor from the raised stance. Dead, she lies on her flank with the legs folded in.

## Still weak

- The bristles on the legs are sparse cards; within half a metre they can be told apart.
- The silk weave on the sacs is rather regular, close to a net.
- In Death the belly swings high for a moment while she rolls over.
- Skitter (`forge/travel.py`'s quick footfalls) still turns one shank 90 degrees in a frame.
