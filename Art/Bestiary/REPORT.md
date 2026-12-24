# Bestiary delivery report

Every ordinary enemy of the game remade: 13 creatures and 6 variants, each in a body of its own, 140 attacks, 532 links from one attack into the next and 70 movements that are not attacks. Bosses are not touched. All of it is on the branch `claude/bestiary-models` and none of it is merged.

## Where it stands

- **Completed:** models, textures, skeletons, animations, three levels of detail each, moving attacks, swinging hair and cloth, fire and light, materials for crystal, thin skin and smoke, hit areas, and the Unity import step.
- **Seen in pictures:** each creature from several sides, at game distance and in its attacks (`renders/<kind>/`). The pictures come from this project's own renderer, not from Unity.
- **Checked by measurement:** every exported body was read back with a second, independent reader and matched its source within 0.1 mm in every clip; clips, joining clips, blow times, textures and hit areas were compared with each other (`forge/proof.py`). Damage, reach and times of the thirteen are what they were.
- **Untested:** nothing has been opened in Unity. The game scripts were only checked for coding errors, and the two shaders (`BeastFlame`, `BeastHide`) could not be compiled here at all. Look in the game's light, feel, difficulty and frame rate are unproven.

| Creature | Triangles, near / middle / far | Attacks | Links | Swinging strands | Effects |
|---|---|---|---|---|---|
| Hollow Hound | 58,272 / 29,150 / 11,483 | 12 | 58 | 41 | flame, light |
| Dungeon Scavenger | 58,873 / 29,435 / 9,785 | 11 | 38 | 7 | none |
| Crypt Skeleton | 59,933 / 29,966 / 8,945 | 9 | 29 | 13 | flame, light |
| Grave Knight | 69,119 / 34,559 / 11,654 | 12 | 47 | 14 | flame, light |
| Grave Brute | 82,183 / 41,091 / 8,771 | 11 | 40 | 14 | light |
| Grave Spider | 59,470 / 29,820 / 12,111 | 11 | 44 | none | none |
| Broodmother | 84,116 / 42,413 / 12,089 | 12 | 48 | none | none |
| Gloom Bat | 59,882 / 29,956 / 11,007 | 8 | 27 | 22 | glint |
| Mimic | 69,808 / 34,904 / 9,591 | 12 | 48 | none | none |
| Crystalback | 75,591 / 37,795 / 13,744 | 10 | 36 | none | flame, glint, light |
| Burrower | 60,766 / 30,383 / 10,867 | 11 | 44 | 2 | glint, smoke |
| Foundry Sentinel | 81,755 / 40,877 / 11,846 | 10 | 35 | none | flame, light, smoke |
| Deepcrawler | 66,692 / 33,346 / 8,697 | 11 | 38 | none | light |
| Armored Scavenger | 59,829 / 29,914 / 13,578 | 11 | 38 | 13 | none |
| Scavenger Trickster | 58,286 / 29,143 / 13,758 | 11 | 38 | 10 | none |
| Alpha Hollow Hound | 59,664 / 29,858 / 11,512 | 12 | 58 | 47 | flame, light |
| Shadow Hound | 57,820 / 28,938 / 11,026 | 12 | 58 | 50 | flame, light, smoke |
| Ancient Grave Brute | 81,165 / 40,582 / 9,187 | 11 | 40 | 12 | light |
| Cursed Grave Brute | 79,167 / 39,583 / 10,438 | 11 | 40 | 13 | flame, glint, light |

## Creatures

### Hollow Hound

A wolf that starved in the dark and went on hunting; its right flank has rotted through, and what moves it smoulders behind the ribs.

- **Attacks:** Bite, Snap, Swipe, Rake, Lunge, Harry, HarryR, Rift, Zigzag, SpringL, SpringR, Pounce
- **Movements between attacks:** HopL, HopR, Prance, Bow, RoundL, RoundR, Away
- **Bones:** 161. **Hit areas added:** 34
- **What was done and what is still weak:** `overhaul/hound.md`
- **Files:** source `Art/Bestiary/beasts/hound.py`, model `Assets/Resources/World/Bestiary/Hound.fbx`, textures `Hound_Skin_*`, pictures `Art/Bestiary/renders/hound/`

### Dungeon Scavenger

Small, bent and clever, in a dead man's shirt, with everything it means to trade on its back and a blackthorn root for a club.

- **Attacks:** Swing, Reverse, Overhead, Jab, Ankles, Leap, Kick, Whirl, Rush, Tumble, HitAndRun
- **Movements between attacks:** HopL, HopR, Away, RollL, RollR, Jig, Feint
- **Bones:** 64. **Hit areas added:** 18
- **What was done and what is still weak:** `overhaul/scavenger.md`
- **Files:** source `Art/Bestiary/beasts/scavenger.py`, model `Assets/Resources/World/Bestiary/Scavenger.fbx`, textures `Scavenger_Skin_*`, pictures `Art/Bestiary/renders/scavenger/`

### Crypt Skeleton

A warden of Kista's crypts, killed by a thrust under the left arm and buried with honour. Every bone is a bone of its own.

- **Attacks:** Swing, Reverse, Overhead, Thrust, Reap, Lurch, Whirl, Reel, Dervish
- **Movements between attacks:** ReelL, ReelR, Rattle, Away, Feint
- **Bones:** 84. **Hit areas added:** 31
- **What was done and what is still weak:** `overhaul/skeleton.md`
- **Files:** source `Art/Bestiary/beasts/skeleton.py`, model `Assets/Resources/World/Bestiary/Skeleton.fbx`, textures `Skeleton_Skin_*`, pictures `Art/Bestiary/renders/skeleton/`

### Grave Knight

Captain of the crypt guard, buried in his harness and still in it: plate over mail over padding, a winding cloak and a great sword.

- **Attacks:** Swing, Reverse, Overhead, Thrust, Reap, Judgement, Boot, Whirl, Onslaught, CrossL, CrossR, Tempest
- **Movements between attacks:** CircleL, CircleR, Away, Feint, Beckon
- **Bones:** 92. **Hit areas added:** 32
- **What was done and what is still weak:** `overhaul/knight.md`
- **Files:** source `Art/Bestiary/beasts/knight.py`, model `Assets/Resources/World/Bestiary/Knight.fbx`, textures `Knight_Skin_*`, pictures `Art/Bestiary/renders/knight/`

### Grave Brute

A cairn that got up: greywacke boulders round a packed core, bent under the coffin lid it was buried beneath.

- **Attacks:** Crush, Backhand, Hook, Smash, Drive, Gore, Stomp, Sweep, Stampede, Haymaker, Quake
- **Movements between attacks:** Beat, Feint, SideL, SideR
- **Bones:** 89. **Hit areas added:** 64
- **What was done and what is still weak:** `overhaul/brute.md`
- **Files:** source `Art/Bestiary/beasts/brute.py`, model `Assets/Resources/World/Bestiary/Brute.fbx`, textures `Brute_Skin_*`, pictures `Art/Bestiary/renders/brute/`

### Grave Spider

A hunter, not a weaver: long, low and black, with an ash-grey band of down over eyes and jaws.

- **Attacks:** Bite, Stab, Lash, Flurry, Slam, Venom, Whirl, Skitter, SpringL, SpringR, Drop
- **Movements between attacks:** SkitL, SkitR, Threat, Away, RoundL, RoundR
- **Bones:** 45. **Hit areas added:** 82
- **What was done and what is still weak:** `overhaul/spider.md`
- **Files:** source `Art/Bestiary/beasts/spider.py`, model `Assets/Resources/World/Bestiary/Spider.fbx`, textures `Spider_Skin_*`, pictures `Art/Bestiary/renders/spider/`

### Broodmother

A thick high shield on short strong legs round a swollen belly; her silk holds three egg sacs and somebody who came down here before you.

- **Attacks:** Bite, Stab, Lash, Flurry, Slam, Venom, Whirl, Brood, Skitter, SpringL, SpringR, Drop
- **Movements between attacks:** SkitL, SkitR, Threat, Away, RoundL, RoundR
- **Bones:** 46. **Hit areas added:** 72
- **What was done and what is still weak:** `overhaul/broodmother.md`
- **Files:** source `Art/Bestiary/beasts/broodmother.py`, model `Assets/Resources/World/Bestiary/Broodmother.fbx`, textures `Broodmother_Skin_*`, pictures `Art/Bestiary/renders/broodmother/`

### Gloom Bat

A spear-nosed hunter grown to the size of a hound, 1.65 m across: a heavy chest, the rest thin bone with skin drawn over it.

- **Attacks:** Bite, Rake, Lunge, Buffet, Shriek, Wheel, Swoop, Flyby
- **Movements between attacks:** DartL, DartR, Loop, WheelL, WheelR
- **Bones:** 100. **Hit areas added:** 23
- **What was done and what is still weak:** `overhaul/bat.md`
- **Files:** source `Art/Bestiary/beasts/bat.py`, model `Assets/Resources/World/Bestiary/Bat.fbx`, textures `Bat_Skin_*`, pictures `Art/Bestiary/renders/bat/`

### Mimic

Shut, it is the dungeon's own coffer. Open, it is one animal that has grown into a box and holds it from inside.

- **Attacks:** Chomp, Gnash, Rake, Lash, Thrash, Slam, Buck, Gulp, Crash, Bounding, SpringL, SpringR
- **Movements between attacks:** HopL, HopR, Clatter, Away, Round
- **Bones:** 44. **Hit areas added:** 69
- **What was done and what is still weak:** `overhaul/mimic.md`
- **Files:** source `Art/Bestiary/beasts/mimic.py`, model `Assets/Resources/World/Bestiary/Mimic.fbx`, textures `Mimic_Skin_*`, pictures `Art/Bestiary/renders/mimic/`

### Crystalback

A beast built to push, roofed in slate it grows itself; the mineral it eats stands along its spine in beds of crystal.

- **Attacks:** Headbutt, Gore, Charge, Tailsweep, Stomp, Trample, Quake, Bristle, Swerve, Pounce
- **Movements between attacks:** Paw, SideL, SideR, Buck
- **Bones:** 30. **Hit areas added:** 30
- **What was done and what is still weak:** `overhaul/crystalback.md`
- **Files:** source `Art/Bestiary/beasts/crystalback.py`, model `Assets/Resources/World/Bestiary/Crystalback.fbx`, textures `Crystalback_Skin_*`, pictures `Art/Bestiary/renders/crystalback/`

### Burrower

A wedge pushed from behind: a horny blind skull, two great shoulders, two spades, and a pair of ribbed membranes it listens with.

- **Attacks:** Rake, Creep, Bite, Scythe, Spring, Maul, Tailwhip, Erupt, Weave, SpringL, SpringR
- **Movements between attacks:** DartL, DartR, Sniff, Away, RoundL, RoundR
- **Bones:** 34. **Hit areas added:** 54
- **What was done and what is still weak:** `overhaul/burrower.md`
- **Files:** source `Art/Bestiary/beasts/burrower.py`, model `Assets/Resources/World/Bestiary/Burrower.fbx`, textures `Burrower_Skin_*`, pictures `Art/Bestiary/renders/burrower/`

### Foundry Sentinel

One of Kista's blast furnaces, set on legs when the gates were lost. Every ram and pipe runs from one part to the next.

- **Attacks:** Piston, Hammerfall, ArmSweep, Bulwark, Slam, Vent, Advance, Turnabout, Haul, Vault
- **Movements between attacks:** Pound, SideL, SideR, Away
- **Bones:** 47. **Hit areas added:** 68
- **What was done and what is still weak:** `overhaul/sentinel.md`
- **Files:** source `Art/Bestiary/beasts/sentinel.py`, model `Assets/Resources/World/Bestiary/Sentinel.fbx`, textures `Sentinel_Skin_*`, pictures `Art/Bestiary/renders/sentinel/`

### Deepcrawler

A centipede of the cracks, nearly three metres long, with slate grown into its back.

- **Attacks:** Lash, Snip, Flurry, Impale, Scythe, Scuttle, BodySweep, Curl, Descend, Sidewind, Coil
- **Movements between attacks:** SnakeL, SnakeR, Rise, Away, RoundL, RoundR
- **Bones:** 122. **Hit areas added:** 131
- **What was done and what is still weak:** `overhaul/deepcrawler.md`
- **Files:** source `Art/Bestiary/beasts/deepcrawler.py`, model `Assets/Resources/World/Bestiary/Deepcrawler.fbx`, textures `Deepcrawler_Skin_*`, pictures `Art/Bestiary/renders/deepcrawler/`

## Variants

Whole creatures with a body, a skeleton and clips of their own. They have the blows, times and figures of the creature they come from; what sets them apart in a fight is their rule in `CreatureVariants`. Without their own prefab the game falls back to its origin's body, tinted and with the old worn pieces, which no longer fit well.

- **Armored Scavenger** (a Scavenger's blows): A heavier build under looted plate. Source `Art/Bestiary/beasts/armored.py`, model `Assets/Resources/World/Bestiary/Armored.fbx`, prefab `Own/Armored` once imported.
- **Scavenger Trickster** (a Scavenger's blows): Lean and quick, in a patched hood and mantle, with gaits of its own. Source `Art/Bestiary/beasts/trickster.py`, model `Assets/Resources/World/Bestiary/Trickster.fbx`, prefab `Own/Trickster` once imported.
- **Alpha Hollow Hound** (a Hound's blows): What a Hollow Hound becomes if it eats for thirty years: a third heavier before, its head low under a boss of horn. Source `Art/Bestiary/beasts/alpha.py`, model `Assets/Resources/World/Bestiary/Alpha.fbx`, prefab `Own/Alpha` once imported.
- **Shadow Hound** (a Hound's blows): Black-grey, its hind part going up in smoke, blue light deep in the chest and in the eyes. Source `Art/Bestiary/beasts/shadow.py`, model `Assets/Resources/World/Bestiary/Shadow.fbx`, prefab `Own/Shadow` once imported.
- **Ancient Grave Brute** (a Brute's blows): It fell asleep against one of Kista's gates and got up in what is left of it: pillar drums, a lintel, a mural crown. Source `Art/Bestiary/beasts/ancient.py`, model `Assets/Resources/World/Bestiary/Ancient.fbx`, prefab `Own/Ancient` once imported.
- **Cursed Grave Brute** (a Brute's blows): A Grave Brute that something has seeded: the left side has broken open in violet mineral. Source `Art/Bestiary/beasts/cursed.py`, model `Assets/Resources/World/Bestiary/Cursed.fbx`, prefab `Own/Cursed` once imported.

## Attacks that move

- Attacks carry the body: charges, leaps, springs to either side, spinning advances. The Knight has a running onslaught, the Hound zigzags in and pounces, the Brute stampedes.
- Between attacks a creature circles, hops, feints, backs off or shows off (the Hound prances and bows), and goes from there straight into a blow.
- One attack leads into the next from wherever it left the body, and what follows depends on whether you dodged, blocked, parried or were hit. Up to 4 in a string for the Knight, Broodmother, Burrower and Deepcrawler, 2 for the Bat, 3 for the rest.
- In a simulated fight, damage a minute is 5% to 19% lower than when they stood still between blows, because they spend time moving. If they feel too gentle, that is the first thing to raise.
- Four creatures of the Drowned Cathedral (Relicback, Penitent, Sluice Eel, Immured) also link their attacks, 18 links in all. Their models are not touched.

## Hair, cloth and fire

- **Hair and cloth:** short chains of bones that lag, swing and settle, driven by the creature's own motion and stopped by the body and the floor. 113 strands on the thirteen, 145 on the variants. Creatures with nothing loose on them have none (table above).
- **Fire and light:** drawn by one custom shader from layered noise, with no picture files: flames, smoke, cold light, sparks and crystal glints. 86 ribbons on 13 creatures; they stream behind a creature that runs, flare in its attacks and die with it. The Scavenger, the Armored, the Trickster, the Mimic and the two spiders have none.

## Changes to the game's scripts

- `BeastSway` (new) swings the hair and cloth; `BeastFire` (new) and `BeastFlame.shader` (new) draw the fire; `FxBeast` lights it.
- `MonsterStrings` and `MonsterLively` (new) link the attacks and move the creatures between them; `MonsterBrain`, `MonsterMotion` and `MonsterDefinition` carry it.
- Hit areas cover the new bodies: 90% to 97% of each can be hit (`MonsterVolumes`); where an old named area stood in the air beside the new body it was moved onto it.
- `BeastHide.shader` (new): crystal on the Crystalback and the Cursed Brute, light through the Bat's wings and the Burrower's frills, dithered smoke on the Shadow Hound. Without it the import uses the ordinary shader.
- The Mimic shows the real chest until it reveals itself (`Mimic`); variants stand in bodies of their own (`CreatureBody`, `CreatureVariants`).

## Known limits shared by all

- Each creature uses one set of textures (2048, or 4096 for what is larger than a man), a small second one for the far copy, and one of 1024 for hair if it has any.
- Monster sounds are being made separately; until they are merged, new attacks borrow the closest existing sound.
- The old models stay in the project until you approve these.

## To bring it into Unity

Open the branch, then run **Dungeon > Bestiary > Import everything**. It logs a pass or fail for every creature.
