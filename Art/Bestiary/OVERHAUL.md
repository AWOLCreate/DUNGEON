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

| Creature | Agent | Model | Textures | Rig | Animation | Unity | Performance | QA | Approved |
|---|---|---|---|---|---|---|---|---|---|
| Hollow Hound | 2 | to do | to do | to do | to do | to do | to do | to do | no |
| Alpha Hound | 2 | to do | to do | to do | to do | to do | to do | to do | no |
| Shadow Hound | 2 | to do | to do | to do | to do | to do | to do | to do | no |
| Burrower | 2 | to do | to do | to do | to do | to do | to do | to do | no |
| Gloom Bat | 2 | to do | to do | to do | to do | to do | to do | to do | no |
| Dungeon Scavenger | 3 | to do | to do | to do | to do | to do | to do | to do | no |
| Armored Scavenger | 3 | to do | to do | to do | to do | to do | to do | to do | no |
| Trickster Scavenger | 3 | to do | to do | to do | to do | to do | to do | to do | no |
| Crypt Skeleton | 3 | to do | to do | to do | to do | to do | to do | to do | no |
| Grave Knight | 3 | to do | to do | to do | to do | to do | to do | to do | no |
| Grave Brute | 4 | to do | to do | to do | to do | to do | to do | to do | no |
| Ancient Brute | 4 | to do | to do | to do | to do | to do | to do | to do | no |
| Cursed Brute | 4 | to do | to do | to do | to do | to do | to do | to do | no |
| Crystalback | 4 | to do | to do | to do | to do | to do | to do | to do | no |
| Foundry Sentinel | 4 | to do | to do | to do | to do | to do | to do | to do | no |
| Grave Spider | 5 | to do | to do | to do | to do | to do | to do | to do | no |
| Broodmother | 5 | to do | to do | to do | to do | to do | to do | to do | no |
| Deepcrawler | 5 | to do | to do | to do | to do | to do | to do | to do | no |
| Mimic | 5 | to do | to do | to do | to do | to do | to do | to do | no |

<!-- figures -->
## What each one costs

Written by `forge/ledger.py`. Bones: those the clips move, and those that only swing. Materials: near hide, far hide, hair. Draws: what one creature takes in the main picture at any one distance; each shadow-casting light and the depth pass take the hide and the hair again. Memory: all its sheets on the graphics card, reckoned from their size and packing, not measured.

| Creature | Thousand triangles, near / middle / far | Budget | Middle and far against near | Bones | Materials | Draws | Hide sheet | Sheets, MB of video memory | Model + joining clips, MB | Sheets on disk, MB |
|---|---|---|---|---|---|---|---|---|---|---|
| Hound | 53.4 / 25.7 / 11.1 | 40 to 60 | 48% / 21% | 37 + 111 | 3 | 2 + fire | 2048 | 23 | 8.1 + 4.4 | 9.6 |
| Alpha | 61.5 / 30.0 / 11.6 | 40 to 60, **over** | 49% / 19% | 37 + 126 | 3 | 2 + fire | 2048 | 23 | 8.7 + 4.4 | 9.6 |
| Shadow | 58.7 / 27.8 / 10.9 | 40 to 60 | 47% / 19% | 37 + 173 | 3 | 2 + fire | 2048 | 23 | 8.9 + 4.4 | 9.9 |
| Scavenger | 58.4 / 34.5 / 9.8 | 40 to 60 | 59% / 17% | 37 + 46 | 3 | 2 | 2048 | 18 | 7.5 + 2.8 | 8.5 |
| Armored | 57.8 / 33.1 / 13.8 | 40 to 60 | 57% / 24% | 37 + 42 | 3 | 2 | 2048 | 18 | 7.6 + 2.8 | 9.0 |
| Trickster | 57.3 / 33.5 / 14.0 | 40 to 60 | 59% / 24% | 37 + 50 | 3 | 2 | 2048 | 18 | 7.7 + 2.8 | 8.3 |
| Skeleton | 59.9 / 30.2 / 8.9 | 40 to 60 | 50% / 15% | 32 + 48 | 3 | 2 + fire | 2048 | 21 | 6.4 + 1.9 | 8.5 |
| Bat | 55.9 / 29.2 / 10.2 | 40 to 60 | 52% / 18% | 34 + 69 | 3 | 2 + fire | 2048 | 20 | 6.5 + 1.9 | 9.1 |
| Spider | 60.0 / 31.1 / 12.5 | 40 to 60, **over** | 52% / 21% | 45 + 0 | 3 | 2 | 2048 | 18 | 8.2 + 4.1 | 7.9 |
| Knight | 69.6 / 35.7 / 12.0 | 50 to 70 | 51% / 17% | 32 + 48 | 3 | 2 + fire | 2048 | 21 | 7.5 + 3.1 | 8.4 |
| Burrower | 54.0 / 26.9 / 10.9 | 50 to 70 | 50% / 20% | 28 + 8 | 3 | 2 + fire | 2048 | 20 | 6.5 + 2.5 | 9.0 |
| Mimic | 67.2 / 37.3 / 8.9 | 50 to 70 | 56% / 13% | 29 + 0 | 2 | 1 | 4096 | 49 | 7.4 + 3.5 | 15.3 |
| Deepcrawler | 69.9 / 37.9 / 9.5 | 50 to 70 | 54% / 14% | 122 + 0 | 3 | 2 + fire | 4096 | 52 | 16.6 + 9.9 | 13.7 |
| Brute | 83.9 / 47.6 / 8.9 | 60 to 90 | 57% / 11% | 35 + 54 | 2 | 1 + fire | 4096 | 52 | 8.2 + 2.9 | 14.9 |
| Ancient | 84.9 / 49.7 / 9.1 | 60 to 90 | 59% / 11% | 35 + 64 | 2 | 1 + fire | 4096 | 52 | 8.3 + 3.0 | 16.5 |
| Cursed | 77.1 / 49.1 / 12.6 | 60 to 90 | 64% / 16% | 35 + 52 | 2 | 1 + fire | 4096 | 52 | 8.2 + 3.0 | 16.6 |
| Crystalback | 70.7 / 41.4 / 14.3 | 60 to 90 | 59% / 20% | 30 + 0 | 2 | 1 + fire | 4096 | 52 | 7.3 + 2.3 | 17.8 |
| Sentinel | 89.9 / 70.6 / 10.7 | 60 to 90 | 79% / 12% | 47 + 0 | 2 | 1 + fire | 4096 | 52 | 10.8 + 3.6 | 20.5 |
| Broodmother | 85.7 / 48.1 / 12.2 | 60 to 90 | 56% / 14% | 46 + 0 | 3 | 2 | 4096 | 50 | 10.3 + 4.8 | 16.1 |

All nineteen loaded at once: 633 MB of video memory for sheets; 458 MB on disk.
<!-- end of figures -->
