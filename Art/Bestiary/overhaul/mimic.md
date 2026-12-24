# Mimic

`beasts/mimic.py` (all of it).
67,194 triangles, no hair. Skin 4096. The 29 bones, strike figures and clip names are the old ones. The hoard of coins, the skeleton's skull and every glow are gone.

## Second round (answers to QA-1)

| Fault | What is there now |
|---|---|
| 1 The box stays square | The front has burst. The middle board is broken in two, one half hanging, one standing out; the board above is bent; the right strap has torn loose at the foot. Red muscle presses out behind them, and strings run from board to board. The sides bow like a full belly. All of it hangs on bones: it swells with the breath and before a blow, and when the thing hides it closes without a gap. |
| 2 Thighs as hoses, sockets unseen | The legs come out through the sides at the lower corners, where the lowest board has split into splinters that stand out. A lip of torn flesh round the bone, six cords from the wood to the thigh, a thigh with its big muscle on top. The four are four: left front heaviest, right hind stunted, badly healed, two toes. |
| 3 Lash not announced, posture break weak | `Lash`: the box tips back 27 degrees, the forefeet go wide, the boards spring open, the lid flies up, the tongue stands up over the rim. `Stunned`: one hinge has let go and the lid hangs aside and back; the box is down on its left corner, those legs slid away; the tongue hangs out to the floor. |
| 4 Teeth growing out of iron | Gum below the rim of the lid, a socket for each tooth. Lengths and angles differ, seven are missing or broken, blunt ones worn, roots brown. |
| 5 Grain one smear, iron blue | Each board has its own colour, width of years and cut (pointed arches or straight lines), knots, grey ends with checks. Iron black-brown. |
| 6 One stencil for the creepers | Three kinds: a thick one torn off in strips, a forked one, thin veins. |
| 7 Skin | 2048 (289 texels a metre). Set in `mimic.py` with `forge.BIG.discard('Mimic')`, because the list in `forge.py` is not mine. |

It wears the ordinary chest again: brass studs on corners and straps, a brass lock on an iron plate, two iron skids (measures from `Art/Cathedral/more.py`).
Something of those who opened it: four coins trodden into the gum, half a knife stuck among the upper teeth.
Motion: `Buck` swings 12 degrees farther to the right and lands there too; `Slam` comes down 8 cm farther. `Reveal` and `Settle`: the legs come out knee first through the boards; nothing goes through the floor any more. New bones: `BoardL/R/U`, `Band`, `Gut`, `SideL/R`, `FlapF/H L/R`, `FlapF2/H2 L/R`.
69,800 triangles. `check`: nothing through the floor. `jumps.py`: none (most 67 degrees). `lands.py`: every blow lands at every distance.
Still weak: while the legs unfold in `Reveal` and `Settle` the shin crosses the lowest board and its iron for two or three frames. At 2048 the finest grain is soft from less than half a metre. Shut, a pale scuff marks the crack in the front board.

## What was wrong, and what was done

| The brief's fault | What is there now |
|---|---|
| Chest and creature feel separate | The flesh is the lining of the box. It is seen between and behind the boards, runs into gums at the rim and has crept over it, holding the iron with rooted fingers. The box is its shell, not its seat. |
| Limbs attached outside | The boards of the floor are broken outward from within at four places. A thigh comes out of each hole, bound to the splintered edge by cords; hip, thigh, knee, shank and a clawed hand with tendons. Nothing is fixed to the sides. |
| Limbs could not come out or go in | They unfold through the floor in Reveal and fold back into the box in Settle: thigh first, shank after it. |
| Teeth without a jaw | Two bone arches inside the rim, seen at the corners, with a chewing muscle and cheek skin between them. Teeth sit in gums in rows, with smaller ones coming up behind; long ones where a hunter has them. |
| Tongue too exposed | It lies drawn back in the throat when shut, over the lip when open, and far out only in Lash and Thrash. Two muscle bellies with a furrow, horn hooks lying backward, one barb. |
| Mouth has no layers | Rim, gum, teeth, cheek, ridged palate, tongue, a throat that goes down. Behind it a membrane from box to lid that folds as it shuts. |
| Eyes random | Three, in the front edge of the lid under the iron, each with lids: two that judge the distance and a small young one coming in beside one of them. They look out at the player through the crack. Amber, unlit. |
| Wood and iron alike and flat | Oak with grain, rings, knots and splits that run in from the board ends, each board of its own tone; worn edges, dents, dirt under the bands. Black iron with rust in patches, hand-made nails, five-knuckle hinges on a pin, straps, a dark brass lock with a keyhole. |
| Disguise and anatomy do not go together | Shut (Dormant), everything is inside the measure of the box: an ordinary chest, no flesh, tooth or eye to be seen. |
| Slime | Two threads at one corner of the mouth and three at the other, that stretch and slacken with the lid. No drips elsewhere. |

Motion: Reveal and Settle were rewritten. Shiver opens the eyes a crack. The tongue is held out of the walls of the box in every clip.

## Still weak (first round)

- The feet pass at 1.6 m/s in Walk and 3.5 in Run: with the game's own pace (2.75 x and 1.25 x) that is 4.4, its speed. They hold the floor.
- In Thrash the tongue comes very near the side of the box.
