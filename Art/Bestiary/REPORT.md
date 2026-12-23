# Bestiary delivery report

Every ordinary enemy of the game remade: 13 creatures and 6 variants, 140 attacks, 532 links from one attack into the next and 70 movements that are not attacks. Bosses are not touched. All of it is on the branch `claude/bestiary-models` and none of it is merged.

## Where it stands

- **Completed:** models, textures, skeletons, animations, three levels of detail each, variant gear, moving attacks, swinging hair and cloth, fire and light effects, hit areas, and the Unity import step.
- **Seen in pictures and film:** each creature from several sides, at game distance and in its attacks. The pictures come from this project's own renderer, not from Unity.
- **Checked by measurement:** every exported body was read back with a second, independent reader and matched the source to 0.00 mm. Reach and floor contact were measured frame by frame.
- **Untested:** nothing has been opened in Unity. The import step and the game scripts were only checked for coding errors. The fire shader could not be compiled here at all. Look in the game's light, feel, difficulty and frame rate are unproven.
- **Not approved:** waiting for your review.

## Scores

An independent reviewer scored all 19 against your standard. The totals ran from 74.5 to 86, so **none of them reached your 90**. The faults it named are listed under each creature, with what has been repaired since. Nobody has scored them again after those repairs.

What holds the marks down everywhere: the surfaces are made of an even net of triangles that follows the form, not of hand-laid loops, and some pieces have open edges that can be seen from inside.

| Creature | Reviewer's total | Triangles, near / middle / far | Attacks | Links | Swinging strands | Effects |
|---|---|---|---|---|---|---|
| Hollow Hound | 80 | 50,982 / 23,602 / 8,504 | 12 | 58 | 27 | flame, light |
| Dungeon Scavenger | 81.5 | 56,880 / 31,386 / 8,574 | 11 | 38 | 13 | none |
| Crypt Skeleton | 75.5 | 62,752 / 29,781 / 8,921 | 9 | 29 | 10 | flame, light |
| Grave Knight | 74.5 | 93,848 / 48,363 / 8,983 | 12 | 47 | 11 | flame, light |
| Grave Brute | 79 | 80,884 / 39,955 / 9,161 | 11 | 40 | 11 | flame, light |
| Grave Spider | 80 | 50,172 / 32,509 / 8,968 | 11 | 44 | none | smoke |
| Broodmother | 80 | 74,368 / 44,423 / 8,888 | 12 | 48 | none | light, smoke |
| Gloom Bat | 76.5 | 50,318 / 32,884 / 8,982 | 8 | 27 | 11 | flame |
| Mimic | 86 | 90,222 / 49,733 / 10,546 | 12 | 48 | none | glint, light, smoke |
| Crystalback | 80.5 | 79,734 / 47,628 / 10,904 | 10 | 36 | none | flame, glint, light |
| Burrower | 81.5 | 50,164 / 25,426 / 8,986 | 11 | 44 | 34 | smoke |
| Foundry Sentinel | 77.5 | 108,395 / 79,163 / 11,141 | 10 | 35 | none | flame, light, smoke |
| Deepcrawler | 77 | 72,820 / 42,334 / 8,975 | 11 | 38 | none | light |

## Creatures

### Hollow Hound

A wolfhound that starved in the dark: the flank rotted open to bare ribs, violet fire where the entrails were.

- **Attacks:** Bite, Snap, Swipe, Rake, Lunge, Harry, HarryR, Rift, Zigzag, SpringL, SpringR, Pounce
- **Movements between attacks:** HopL, HopR, Prance, Bow, RoundL, RoundR, Away
- **Bones:** 118. **Hit areas added:** 5
- **Repaired since the review:** Heel pads joined into the foot; mane and ruff swing.
- **Files:** source `Art/Bestiary/beasts/hound.py`, model `Assets/Resources/World/Bestiary/Hound.fbx`, textures `Hound_Skin_*`, pictures `Art/Bestiary/renders/hound/`

### Dungeon Scavenger

A wiry, hunched goblin wearing what adventurers left behind; its club was a table leg.

- **Attacks:** Swing, Reverse, Overhead, Jab, Ankles, Leap, Kick, Whirl, Rush, Tumble, HitAndRun
- **Movements between attacks:** HopL, HopR, Away, RollL, RollR, Jig, Feint
- **Bones:** 76. **Hit areas added:** 5
- **Repaired since the review:** Hair, scarf and rags swing.
- **Still short:** The vest's armhole looks ragged when both arms are overhead.
- **Files:** source `Art/Bestiary/beasts/scavenger.py`, model `Assets/Resources/World/Bestiary/Scavenger.fbx`, textures `Scavenger_Skin_*`, pictures `Art/Bestiary/renders/scavenger/`

### Crypt Skeleton

Buried with a sword and up again; ribs missing where the wound went in, a cold green fire behind the rest.

- **Attacks:** Swing, Reverse, Overhead, Thrust, Reap, Lurch, Whirl, Reel, Dervish
- **Movements between attacks:** ReelL, ReelR, Rattle, Away, Feint
- **Bones:** 71. **Hit areas added:** 6
- **Repaired since the review:** Cloth now hangs from the belt, folded over it, and swings.
- **Files:** source `Art/Bestiary/beasts/skeleton.py`, model `Assets/Resources/World/Bestiary/Skeleton.fbx`, textures `Skeleton_Skin_*`, pictures `Art/Bestiary/renders/skeleton/`

### Grave Knight

Buried in his harness: blackened plate, brass gone green, a great helm lit from inside.

- **Attacks:** Swing, Reverse, Overhead, Thrust, Reap, Judgement, Boot, Whirl, Onslaught, CrossL, CrossR, Tempest
- **Movements between attacks:** CircleL, CircleR, Away, Feint, Beckon
- **Bones:** 80. **Hit areas added:** 34
- **Repaired since the review:** Thigh plates and rivets no longer come away from the leg; cloak and tabards fly.
- **Files:** source `Art/Bestiary/beasts/knight.py`, model `Assets/Resources/World/Bestiary/Knight.fbx`, textures `Knight_Skin_*`, pictures `Art/Bestiary/renders/knight/`

### Grave Brute

A hill-ogre walled up so long that the churchyard grew into it: slate hide, headstones, coffin boards.

- **Attacks:** Crush, Backhand, Hook, Smash, Drive, Gore, Stomp, Sweep, Stampede, Haymaker, Quake
- **Movements between attacks:** Beat, Feint, SideL, SideR
- **Bones:** 79. **Hit areas added:** 40
- **Repaired since the review:** Belt, bosses and chain give way where the thigh rises.
- **Files:** source `Art/Bestiary/beasts/brute.py`, model `Assets/Resources/World/Bestiary/Brute.fbx`, textures `Brute_Skin_*`, pictures `Art/Bestiary/renders/brute/`

### Grave Spider

Long, low and hairy, with a skull's face in pale down across its back.

- **Attacks:** Bite, Stab, Lash, Flurry, Slam, Venom, Whirl, Skitter, SpringL, SpringR, Drop
- **Movements between attacks:** SkitL, SkitR, Threat, Away, RoundL, RoundR
- **Bones:** 45. **Hit areas added:** 29
- **Repaired since the review:** Bristles hold to the skin in every pose.
- **Still short:** The knees are plain.
- **Files:** source `Art/Bestiary/beasts/spider.py`, model `Assets/Resources/World/Bestiary/Spider.fbx`, textures `Spider_Skin_*`, pictures `Art/Bestiary/renders/spider/`

### Broodmother

The Grave Spider a century on: horned, flanks full of eggs, her last brood riding on her back.

- **Attacks:** Bite, Stab, Lash, Flurry, Slam, Venom, Whirl, Brood, Skitter, SpringL, SpringR, Drop
- **Movements between attacks:** SkitL, SkitR, Threat, Away, RoundL, RoundR
- **Bones:** 45. **Hit areas added:** 40
- **Repaired since the review:** Bristles hold to the skin in every pose.
- **Still short:** Her face is too like the spider's.
- **Files:** source `Art/Bestiary/beasts/broodmother.py`, model `Assets/Resources/World/Bestiary/Broodmother.fbx`, textures `Broodmother_Skin_*`, pictures `Art/Bestiary/renders/broodmother/`

### Gloom Bat

Leaf-nosed, all ears and mouth, wings worn to lace, 1.6 m across.

- **Attacks:** Bite, Rake, Lunge, Buffet, Shriek, Wheel, Swoop, Flyby
- **Movements between attacks:** DartL, DartR, Loop, WheelL, WheelR
- **Bones:** 67. **Hit areas added:** 2
- **Repaired since the review:** New coat of 820 broad, flat tufts lying close to the body; the ruff stirs.
- **Files:** source `Art/Bestiary/beasts/bat.py`, model `Assets/Resources/World/Bestiary/Bat.fbx`, textures `Bat_Skin_*`, pictures `Art/Bestiary/renders/bat/`

### Mimic

A treasure chest something has moved into; shut, it can pass for the dungeon's own chest.

- **Attacks:** Chomp, Gnash, Rake, Lash, Thrash, Slam, Buck, Gulp, Crash, Bounding, SpringL, SpringR
- **Movements between attacks:** HopL, HopR, Clatter, Away, Round
- **Bones:** 29. **Hit areas added:** 40
- **Repaired since the review:** Threads of spit and glints added.
- **Still short:** A few plank slivers. One eye stalk shifts about 5 cm in its slam.
- **Files:** source `Art/Bestiary/beasts/mimic.py`, model `Assets/Resources/World/Bestiary/Mimic.fbx`, textures `Mimic_Skin_*`, pictures `Art/Bestiary/renders/mimic/`

### Crystalback

Rhinoceros in front, armored tail behind, a hide of fitted basalt, five crystal clusters.

- **Attacks:** Headbutt, Gore, Charge, Tailsweep, Stomp, Trample, Quake, Bristle, Swerve, Pounce
- **Movements between attacks:** Paw, SideL, SideR, Buck
- **Bones:** 30. **Hit areas added:** 8
- **Repaired since the review:** Crystals no longer float in the middle and far copies, where thinning had eaten their feet; they were also repainted with cloudy bases.
- **Files:** source `Art/Bestiary/beasts/crystalback.py`, model `Assets/Resources/World/Bestiary/Crystalback.fbx`, textures `Crystalback_Skin_*`, pictures `Art/Bestiary/renders/crystalback/`

### Burrower

Blind and pale: a mole's shoulders, a naked rat's skin, a horn shovel for a brow.

- **Attacks:** Rake, Creep, Bite, Scythe, Spring, Maul, Tailwhip, Erupt, Weave, SpringL, SpringR
- **Movements between attacks:** DartL, DartR, Sniff, Away, RoundL, RoundR
- **Bones:** 132. **Hit areas added:** 29
- **Repaired since the review:** Frills and feelers swing.
- **Still short:** The brow shield is rather like a board.
- **Files:** source `Art/Bestiary/beasts/burrower.py`, model `Assets/Resources/World/Bestiary/Burrower.fbx`, textures `Burrower_Skin_*`, pictures `Art/Bestiary/renders/burrower/`

### Foundry Sentinel

A blast furnace taught to stand guard; it walks on fists cast like steam hammers.

- **Attacks:** Piston, Hammerfall, ArmSweep, Bulwark, Slam, Vent, Advance, Turnabout, Haul, Vault
- **Movements between attacks:** Pound, SideL, SideR, Away
- **Bones:** 27. **Hit areas added:** 40
- **Repaired since the review:** Far copy made solid again; real furnace fire and smoke.
- **Still short:** The heaviest near copy of all.
- **Files:** source `Art/Bestiary/beasts/sentinel.py`, model `Assets/Resources/World/Bestiary/Sentinel.fbx`, textures `Sentinel_Skin_*`, pictures `Art/Bestiary/renders/sentinel/`

### Deepcrawler

A cave centipede three meters long with the ceiling grown onto its back.

- **Attacks:** Lash, Snip, Flurry, Impale, Scythe, Scuttle, BodySweep, Curl, Descend, Sidewind, Coil
- **Movements between attacks:** SnakeL, SnakeR, Rise, Away, RoundL, RoundR
- **Bones:** 66. **Hit areas added:** 34
- **Repaired since the review:** Side spurs set into the plate.
- **Files:** source `Art/Bestiary/beasts/deepcrawler.py`, model `Assets/Resources/World/Bestiary/Deepcrawler.fbx`, textures `Deepcrawler_Skin_*`, pictures `Art/Bestiary/renders/deepcrawler/`

## Variants

Each wears separate pieces fixed to the base creature's bones, so it keeps every motion of that creature. Alpha, Shadow, Ancient and Cursed also have their own repaint of the body.

| Variant | Reviewer's total | What it wears | Pieces | Triangles of the pieces, near / middle / far | Effects |
|---|---|---|---|---|---|
| Armored Scavenger | 77 | Beaten helm, breastplate and two pauldrons, looted and refitted. | 4 | 33,176 / 19,408 / 3,594 | none |
| Trickster Scavenger | 78.5 | A chequered hood and a mantle of leaves of cloth, with bells. The mantle swings. | 4 | 29,516 / 15,820 / 2,852 | none |
| Alpha Hound | 81 | Bone crest, a ridge of spines and a mane of 260 locks that swings. The horns sit close against the ears. | 3 | 37,782 / 18,890 / 3,734 | flame, light |
| Shadow Hound | 79 | Black, with burning eyes and smoke. Repainted since the review: duller fur, paler bone, no stray eyes. | 6 | 25,888 / 13,008 / 3,900 | flame, light, smoke |
| Ancient Brute | 80 | Mossed cairns on both shoulders and a broken stone crown. The pegs on its back look scattered. | 4 | 32,784 / 16,436 / 2,884 | flame, light |
| Cursed Brute | 80 | Rune-glass growing out of its back and a branded brow, now burning. | 2 | 10,050 / 7,440 / 2,936 | flame, glint, light |

## Attacks that move

- Attacks carry the body: charges, leaps, springs to either side, spinning advances. The Knight has a running onslaught, the Hound zigzags in and pounces, the Brute stampedes.
- Between attacks a creature circles, hops, feints, backs off or shows off (the Hound prances and bows), and goes from there straight into a blow.
- One attack leads into the next from wherever it left the body, and what follows depends on whether you dodged, blocked, parried or were hit. Up to 4 in a string for the Knight, Broodmother, Burrower and Deepcrawler, 2 for the Bat, 3 for the rest.
- In a simulated fight, damage a minute is 5% to 19% lower than when they stood still between blows, because they spend time moving. If they feel too gentle, that is the first thing to raise.
- Four creatures of the Drowned Cathedral (Relicback, Penitent, Sluice Eel, Immured) also link their attacks, 18 links in all. Their models are not touched.

## Hair, cloth and fire

- **Hair and cloth:** short chains of bones that lag, swing and settle, driven by the creature's own motion and stopped by the body and the floor. 117 strands on the bodies, more on the variants' gear. Creatures with nothing loose on them (Spider, Broodmother, Mimic, Crystalback, Sentinel, Deepcrawler) have none.
- **Fire and light:** drawn by one custom shader from layered noise, with no picture files: flames, smoke, cold light, sparks and crystal glints. 91 ribbons on 16 creatures; they stream behind a creature that runs, flare in its attacks and die with it. The Scavenger and its two variants have none.

## Changes to the game's scripts

- `BeastSway` (new) swings the hair and cloth; `BeastFire` (new) and `BeastFlame.shader` (new) draw the fire; `FxBeast` lights it.
- `MonsterStrings` and `MonsterLively` (new) link the attacks and move the creatures between them; `MonsterBrain`, `MonsterMotion` and `MonsterDefinition` carry it.
- Hit areas cover the new bodies: 87% to 100% of each can be hit (`MonsterVolumes`).
- The Mimic shows the real chest until it reveals itself (`Mimic`); variants tuck hair under their headgear (`CreatureVariants`).

## Known limits shared by all

- Each creature uses one 2048 texture set, and a second small one for the far copy.
- Monster sounds are being made separately; until they are merged, new attacks borrow the closest existing sound.
- The old models stay in the project until you approve these.

## To bring it into Unity

Open the branch, then run **Dungeon > Bestiary > Import everything**. It logs a pass or fail for every creature.
