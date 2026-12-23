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
