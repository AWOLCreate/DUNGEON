# Grave Brute

82,200 triangles. One 4096 skin. The creature is `beasts/brute.py`; the family's build, joints and movement are `beasts/stonefolk.py`; the stones themselves are cut by `beasts/rocks.py`.

The plain one, from which the other two depart: a dry wall that has stood up out of a churchyard.

## The faults
| Fault | Answer |
|---|---|
| Muscular human with cracked texture | There is no body under it. It is about ninety separate stones, each cut by planes, each rigid on its own bone, bearing on one another, with a dark packed core in the joints. |
| Horns too smooth | Rings of growth, wear along the outer curve, chips, a cracked and blunted end, a rough root seated in the skull. |
| Cartoonish face | A small head built of a brow lintel, two cheeks, a nose block and a jaw. The eyes are two deep sockets with almost no light. |
| Debris not integrated | The burial slab is its back and carries the shoulders; the grave marker grows from between the slab and the shoulder and has settled at an angle. |
| Hands and feet lack weight | Hands like mauls, a palm block with stub fingers; feet like plinths, wider than the shin, flat on the ground. |
| Shares its identity with the others | Own palette (slate, lichen, iron), own outline: low, square, plain. No crystal, no masonry, no light. |

## What was asked for
| Asked | Done |
|---|---|
| Foundational species | Everything the family shares (joints, order of stones, movement) was settled here first. |
| Stone anatomy, larger irregular masses | Thirty big stones make the outline; the small ones only fill joints. |
| Less bodybuilder | No breast, belly or biceps. Courses, haunches and lintels. |
| Believable articulation | Gaps at every joint; the stones turn against one another and never bend. |
| Refined face | See above. |
| Funerary elements | Slab with a worn border and rubbed-out letters, the marker with Kista's broken ring and nail, nearly gone. |
| Rebuilt chains, restraints, leather | Chain of real links round the waist, one forged manacle with hinge, pin and three links left, a torn shroud cloth hung from the chain. |
| Dust, deposits, staining | Dust above, damp below, broad lime runs under the joints, lichen in merged crusts on what faces up. |
| Simpler outline than Ancient and Cursed | Yes: see `renders/brute/review_4_shape.jpg`. |

## Second round: the faults of QA-1
| # | Fault | Answer |
|---|---|---|
| 1 | The stones do not bear on each other | `rocks.fit` cuts neighbours along a common plane; `rocks.pins` drives 34 small stones into the joints that show at the surface; `rocks.mortar` fills what is left with packed earth and root threads to 3 cm under the faces. Trunk and arms have an earth of their own each, meeting in the shoulder joint: a raised arm opens the joint, nothing is stretched. |
| 2 | Loaves, not slate | Stones are planes with thin arrises, split along one bedding for the whole stone (ledges and fine lines), shell-shaped chips on edges that get struck; only what rubs (fists, soles) is rounded. |
| 3 | Comic face | One pale skull of stone, split by a crack from crown to nose; deep sockets, embers far inside. The horn ends whole on its left and broken on its right. |
| 4 | Lichen stamp | Crusts that merge, three sizes, only on upward faces, grey-green and a little yellow. |
| 5 | Pebbles for fists; arms in one heap | Finger blocks of three quite unequal sizes and a slab for the thumb; forearms and fists pale against a dark trunk. |
| 6 | Belt an orange hoop | Black leather with soil in it, sagging and bearing on the hips; the shroud ends in threads, not in zigzags. |

## Movement
- Crush and Smash draw their fists well outside the shoulders and over the head, so the outline changes from the front as well.
- Death: it goes on its knees, stands a moment and falls forward as one. Shroud and boards are drawn back between its legs; before, they went through the floor and the whole body was lifted 22 cm for them.
- Blows, times, reach and damage are untouched.

## Checks
`check`: nothing through the floor. `jumps.py`: none (most in one frame 49 degrees, Parried ArmR). `lands.py`: every blow lands.

## What remains
- The earth at wrist and waist still stretches a little when the hand is bent far back (Crush, Quake); at play distance it does not show.
- In Quake the shoulder boulder turns with the arm and hangs below it for a moment.
- For `forge/fires.py`: eyes at (+-.08, -.58, 2.16), hardly any light.
