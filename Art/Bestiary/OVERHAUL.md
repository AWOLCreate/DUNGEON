# Monster overhaul

All 19 ordinary creatures, rebuilt from the forms up. "Before" is commit `be280ab9`; its pictures are in the project files under `bestiary/photos`.
Everything here is made by the geometry code in this folder. No modelling program, no bought or downloaded models. Editable sources are `beasts/<kind>.py`.

## What was wrong everywhere

1. **One body, several hats.** Six variants wore extras on a shared body, so they shared its silhouette. Each now has a body, a rig and clips of its own (`beasts/alpha.py`, `shadow.py`, `armored.py`, `trickster.py`, `ancient.py`, `cursed.py`, with `BASE` naming the creature whose blows it has).
2. **Hair made of solid spikes.** Hair, silk, threads and torn edges are now cards with strands and gaps (`forge/pelt.py`).
3. **Noise instead of form.** The same wrinkle, crack and scratch at the same strength everywhere. See the rules below.
4. **Things stuck on.** Horns, ribs, crystals, armour and masonry without roots, seats, straps or sockets.

## Art direction

**The world.** Kista was a stone-and-iron kingdom with a burial cult and a foundry. It fell, flooded, and lay in the dark for centuries. What lives there now is starved, crusted, repaired, or fused with the place. Kista's mark is **a broken ring over a downward nail**; it may be found on the Knight, the Skeleton, the Ancient and Grave Brutes and the Sentinel, worn nearly away, never as a bright logo.

**Order of work.** Silhouette, then masses, then planes, then details. A sculpt that does not convince in plain clay is not painted.

**Three sizes of form, about 70 / 25 / 5.** Large masses read at 6 m, plates and muscle groups at 2 m, pores and scratches only at arm's length. At least a third of every surface is quiet. Detail gathers where something happens: joints, edges, wounds, straps, mouths.

**Asymmetry has a cause.** A healed break, a dominant hand, a side that lay in water.

**Colour.** Base colours stay between about 0.02 and 0.55 linear, low in saturation, with one accent for each family. Values separate head, body and limbs, so that a creature reads in one torch. Light of its own only where something burns inside: small, deep, uneven, never outlines or painted veins.

| Family | Shape language | Palette | Own light |
|---|---|---|---|
| Hounds | Wedge head, deep chest, drawn loin | Ash, umber, old bone | Hollow: dull violet deep in the ribs. Alpha: ember violet under skin and in the mane's roots. Shadow: cold blue, in the smoke |
| Scavengers | Hunched triangle, long hands, load on the back | Ochre skin, tar leather, faded cloth | None but the eye's wet glint |
| Skeleton, Knight | Vertical, narrow, disciplined | Stained bone, blackened steel, dead red | A small cold point in the socket |
| Brutes | Boulders in an arch, arms to the knee | Grave slate, lichen, iron | Grave: none to speak of. Ancient: dim amber in the deepest joints. Cursed: violet in its fractures |
| Crystalback | Low dome, wedge head, pillars | Basalt, chalk veins, sea-green mineral | Inside the crystals' roots and the throat |
| Sentinel | Furnace on pillars, a yoke of arms | Cast iron, forged steel, brass, copper, soot | Coal orange behind grates |
| Spiders | Low star. Spider: long, flat, forward. Broodmother: a hill on props | Dry brown and black, ochre joints, grey silk | None; eyes reflect |
| Deepcrawler | A plated ribbon with a wide killing head | Umber chitin, pale membranes, slate crust | Faint, in the sensory pits |
| Burrower | A wedge pushed from behind | Clay, worn horn, pink-grey membrane | None |
| Bat | A cross with a heavy chest | Soot brown, wet leather membrane | None; eyes reflect |
| Mimic | A chest. Then a mouth | Oak, black iron, raw red | None |

**Materials.** What each must say in close-up:
- *Skin:* thick over muscle, thin over bone; folds only where it folds; oil on brow and nose, dust on shins.
- *Fur:* strands in clumps, short on face and legs, longer at neck and tail, lighter at the tips, thin or bare where it is worn.
- *Bone:* dry, ivory to brown, stained from the ground up, porous at the ends, polished only where it rubs.
- *Horn and claw:* rings of growth, fibres along the length, chipped and pale at the tip, dark and rough at the root, seated in a collar of skin.
- *Chitin:* a hard dark shell with a soft broad gleam; pale matt skin in the joints.
- *Stone:* broken planes and rounded arrises, chips on edges, grain only up close, dust above, damp below. Cracks are few and go somewhere.
- *Metal:* metallic 1 where bare. Edges bright, faces dull, scratches along the use. Rust starts in seams, under rivets and where water sits, runs down, and is rough and not metallic.
- *Leather:* thickness at the cut edge, creases at bends, dark with grease where held. *Cloth:* weave, seams, weight, wet hem, holes with threads.
- *Crystal:* six-sided, uneven, broken points, cloudy root and clear tip, flaws inside, growing out of a crust of small ones.

**First person.** The eye is at 1.62 m. The head must be the strongest contrast. A blow is announced by a change of outline, not by light. Weak points look soft or lit. Low creatures lift their heads.

**Budgets** (triangles at the nearest distance, hair cards included; then about 45 % and a tenth). Hounds, Scavengers, Skeleton, Bat, Spider: 40 to 60 thousand. Knight, Burrower, Mimic, Deepcrawler: 50 to 70. Brutes, Crystalback, Sentinel, Broodmother: 60 to 90. One skin and at most one hair material. Skins 2048; 4096 only for what is larger than a man. Hair sheet at most 1024.

**What may not change.** Bone names, the ids and figures of the blows, clip names, damage, health, spoils, identifiers, GUIDs. A creature keeps its size within a tenth, unless the brief asks for more.

## Who does what

Lead and art direction: Agent 1. Organic: Agent 2. Humanoid: Agent 3. Heavy: Agent 4. Invertebrate and horror: Agent 5. Technical and Unity: Agent 6. Final quality: Agent 7. All of them Claude Opus 5.6 in the cloud.

## Tracking

Each specialist keeps `overhaul/<kind>.md`: the original faults one by one, what was done about each, what remains. This table is the summary.

On 23 December the person saw the second versions of all 19 and said: "I like these models, ignore the grading". The second review was stopped half way (`overhaul/QA-2a.md`, `QA-2b.md`); 90 was not awarded to anything by a reviewer.

| Creature | Agent | Model | Textures | Rig | Animation | Unity | Performance | QA | Approved |
|---|---|---|---|---|---|---|---|---|---|
| Hollow Hound | 2 | done | done | done | done | merged, 387c694c | in budget, 8 enemies 1.6 ms a frame | first round 64, then reworked | yes, 23 Dec |
| Alpha Hound | 2 | done | done | done | done | merged, 387c694c | in budget, 8 enemies 1.6 ms a frame | first round 69, then reworked | yes, 23 Dec |
| Shadow Hound | 2 | done | done | done | done | merged, 387c694c | in budget, 8 enemies 1.6 ms a frame | first round 68, then reworked | yes, 23 Dec |
| Burrower | 2 | done | done | done | done | merged, 387c694c | in budget, 8 enemies 1.6 ms a frame | first round 69, then reworked | yes, 23 Dec |
| Gloom Bat | 2 | done | done | done | done | merged, 387c694c | in budget, 8 enemies 1.6 ms a frame | first round 64, then reworked | yes, 23 Dec |
| Dungeon Scavenger | 3 | done | done | done | done | merged, 387c694c | in budget, 8 enemies 1.6 ms a frame | first round 73, then reworked | yes, 23 Dec |
| Armored Scavenger | 3 | done | done | done | done | merged, 387c694c | in budget, 8 enemies 1.6 ms a frame | first round 78, then reworked | yes, 23 Dec |
| Trickster Scavenger | 3 | done | done | done | done | merged, 387c694c | in budget, 8 enemies 1.6 ms a frame | first round 74, then reworked | yes, 23 Dec |
| Crypt Skeleton | 3 | done | done | done | done | merged, 387c694c | in budget, 8 enemies 1.6 ms a frame | first round 71, then reworked | yes, 23 Dec |
| Grave Knight | 3 | done | done | done | done | merged, 387c694c | in budget, 8 enemies 1.6 ms a frame | first round 72, then reworked | yes, 23 Dec |
| Grave Brute | 4 | done | done | done | done | merged, 387c694c | in budget, 8 enemies 1.6 ms a frame | first round 73, then reworked | yes, 23 Dec |
| Ancient Brute | 4 | done | done | done | done | merged, 387c694c | in budget, 8 enemies 1.6 ms a frame | first round 77, then reworked | yes, 23 Dec |
| Cursed Brute | 4 | done | done | done | done | merged, 387c694c | in budget, 8 enemies 1.6 ms a frame | first round 66, then reworked | yes, 23 Dec |
| Crystalback | 4 | done | done | done | done | merged, 387c694c | in budget, 8 enemies 1.6 ms a frame | first round 78, then reworked | yes, 23 Dec |
| Foundry Sentinel | 4 | done | done | done | done | merged, 387c694c | in budget, 8 enemies 1.6 ms a frame | first round 79, then reworked | yes, 23 Dec |
| Grave Spider | 5 | done | done | done | done | merged, 387c694c | in budget, 8 enemies 1.6 ms a frame | first round 73, then reworked | yes, 23 Dec |
| Broodmother | 5 | done | done | done | done | merged, 387c694c | in budget, 8 enemies 1.6 ms a frame | first round 78, then reworked | yes, 23 Dec |
| Deepcrawler | 5 | done | done | done | done | merged, 387c694c | in budget, 8 enemies 1.6 ms a frame | first round 73, then reworked | yes, 23 Dec |
| Mimic | 5 | done | done | done | done | merged, 387c694c | in budget, 8 enemies 1.6 ms a frame | first round 77, then reworked | yes, 23 Dec |

<!-- figures -->
## What each one costs

Written by `forge/ledger.py`. Bones: those the clips move, and those that only swing. Materials: near hide, far hide, hair. Draws: what one creature takes in the main picture at any one distance; each shadow-casting light and the depth pass take the hide and the hair again. Memory: all its sheets on the graphics card, reckoned from their size and packing, not measured.

| Creature | Thousand triangles, near / middle / far | Budget | Middle and far against near | Bones | Materials | Draws | Hide sheet | Sheets, MB of video memory | Model + joining clips, MB | Sheets on disk, MB |
|---|---|---|---|---|---|---|---|---|---|---|
| Hound | 58.3 / 29.1 / 11.5 | 40 to 60 | 50% / 20% | 37 + 124 | 3 | 2 + fire | 2048 | 23 | 8.6 + 4.4 | 9.3 |
| Alpha | 59.7 / 29.9 / 11.5 | 40 to 60 | 50% / 19% | 37 + 141 | 3 | 2 + fire | 2048 | 23 | 8.6 + 4.4 | 8.9 |
| Shadow | 57.8 / 28.9 / 11.0 | 40 to 60 | 50% / 19% | 37 + 164 | 3 | 2 + fire | 2048 | 23 | 8.8 + 4.4 | 10.1 |
| Scavenger | 58.9 / 29.4 / 9.8 | 40 to 60 | 50% / 17% | 37 + 27 | 2 | 1 | 2048 | 17 | 7.4 + 2.8 | 8.2 |
| Armored | 59.8 / 29.9 / 13.6 | 40 to 60 | 50% / 23% | 37 + 38 | 2 | 1 | 2048 | 17 | 7.7 + 2.8 | 8.7 |
| Trickster | 58.3 / 29.1 / 13.8 | 40 to 60 | 50% / 24% | 37 + 32 | 2 | 1 | 2048 | 17 | 7.6 + 2.8 | 8.0 |
| Skeleton | 59.9 / 30.0 / 8.9 | 40 to 60 | 50% / 15% | 32 + 52 | 2 | 1 + fire | 2048 | 20 | 6.6 + 1.9 | 8.5 |
| Bat | 59.9 / 30.0 / 11.0 | 40 to 60 | 50% / 18% | 34 + 66 | 3 | 2 + fire | 2048 | 20 | 6.8 + 1.9 | 8.0 |
| Spider | 59.5 / 29.8 / 12.1 | 40 to 60 | 50% / 20% | 45 + 0 | 3 | 2 | 2048 | 18 | 8.0 + 4.1 | 8.2 |
| Knight | 69.1 / 34.6 / 11.7 | 50 to 70 | 50% / 17% | 32 + 60 | 2 | 1 + fire | 2048 | 20 | 7.6 + 3.1 | 8.2 |
| Burrower | 60.8 / 30.4 / 10.9 | 50 to 70 | 50% / 18% | 28 + 6 | 3 | 2 + fire | 2048 | 20 | 7.0 + 2.5 | 8.2 |
| Mimic | 69.8 / 34.9 / 9.6 | 50 to 70 | 50% / 14% | 44 + 0 | 2 | 1 | 2048 | 17 | 8.6 + 4.8 | 8.9 |
| Deepcrawler | 66.7 / 33.3 / 8.7 | 50 to 70 | 50% / 13% | 122 + 0 | 3 | 2 + fire | 4096 | 52 | 16.2 + 9.9 | 14.0 |
| Brute | 82.2 / 41.1 / 8.8 | 60 to 90 | 50% / 11% | 35 + 54 | 2 | 1 + fire | 4096 | 52 | 8.0 + 2.9 | 16.5 |
| Ancient | 81.2 / 40.6 / 9.2 | 60 to 90 | 50% / 11% | 35 + 46 | 2 | 1 + fire | 4096 | 52 | 7.9 + 3.0 | 18.0 |
| Cursed | 79.2 / 39.6 / 10.4 | 60 to 90 | 50% / 13% | 35 + 52 | 2 | 1 + fire | 4096 | 52 | 8.0 + 3.0 | 19.8 |
| Crystalback | 75.6 / 37.8 / 13.7 | 60 to 90 | 50% / 18% | 30 + 0 | 2 | 1 + fire | 4096 | 52 | 7.4 + 2.3 | 18.7 |
| Sentinel | 81.8 / 40.9 / 11.8 | 60 to 90 | 50% / 14% | 47 + 0 | 2 | 1 + fire | 4096 | 52 | 9.5 + 3.6 | 21.2 |
| Broodmother | 84.1 / 42.4 / 12.1 | 60 to 90 | 50% / 14% | 46 + 0 | 3 | 2 | 4096 | 50 | 10.0 + 4.8 | 16.3 |

All nineteen loaded at once: 596 MB of video memory for sheets; 457 MB on disk.
<!-- end of figures -->
