# Broodmother

`beasts/broodmother.py`, a build of its own; leg, joint, eye, hair and gait code shared with the Grave Spider in `beasts/arachnid.py`.
73,934 triangles and 10,182 of hair and silk sheets. Skins 4096. Strike figures, clip and bone names are the old ones; new bones: `Belly` (the sagging part, lags behind), `ClawL/R`, `Palp2L/R`, `Tars0-3L/R`.

## Second round (answers to QA-1)

| Fault | What is there now |
|---|---|
| 1 Broken posture unseen, Lash not announced (critical) | `Stunned`: both raised forelegs have come down and lie slipped out in front, the head hangs between the knees, the sack is on the floor; one leg drags itself in twice and slips. `Lash`: she draws back, lifts her belly high behind and throws the forelegs wide, then pounces. `Bite`: she stands up in front, both forelegs over her head. |
| 2 Face lost, skull on her back brighter | Ochre bristles on jaws, brow and round the eyes, the only warm light colour on her. Shell black-brown, belly darker. The dead man's skull (a copy of the skeleton's new one, kept in this file so that changes there do not reach her) is brown with dust and old threads. |
| 3 Silk scraps as grey cut-outs, net on the sacs, polka dots | Silk and sacs are a felt of single painted fibres lying every way. Sheets are open thread. Rags below are bunches of thin threads. Eight threads run from the shield over the waist to sac and plates and stretch with her. Eggs show through the skin in heaps, half of them dim. |
| 4 Orange comb hair | As the Spider: painted down on the shell, few narrow dark cards, none at the joints. |
| 5 Feet slide at 1.25 / 2.71 m/s against 3.4 | They do not slide in the game: `MonsterLively.Footfall` plays Walk at 2.75 x and Run at 1.25 x the share of full speed, so 2.72 x 1.25 = 3.4 m/s and 1.24 x 2.75 = 3.4. The stride itself is 14 and 12 % longer now (Walk .66 s, Run .47 s a round), so the steps are slower and heavier. |

Also: Skitter ended 2 to 3 cm short at 4 to 6 m; Bite now throws her 6 cm farther, and it lands. 74,000 triangles and 10,200 of hair.
At the far edge of their range four blows still miss a target that stands still: Whirl to the left (2.04 m, 9 cm), Venom (2.9 m, 16 cm), SpringL and SpringR (2.8 m, 14 to 20 cm), as in the first round. At the other distances they land, but for SpringR at 2.3 m (6 cm).
Still weak: from very near the open silk sheets are visibly flat cards; the hatched young are all one shape.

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

Motion: legs no longer leap in Whirl. (The feet: see the second round above.) Slam now reaches the floor from the raised stance. Dead, she lies on her flank with the legs folded in.

## Still weak

- The bristles on the legs are sparse cards; within half a metre they can be told apart.
- The silk weave on the sacs is rather regular, close to a net.
- In Death the belly swings high for a moment while she rolls over.
