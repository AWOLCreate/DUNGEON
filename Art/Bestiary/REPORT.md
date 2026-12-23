# Bestiary delivery report

Every ordinary enemy of the game remade: 13 creatures and 6 variants, 102 attacks. Bosses, the Drowned Cathedral creatures, the Precentor and the Drowned Elder were left as they are. All of it is on the branch `claude/bestiary-models` and none of it is merged.

## Where it stands

- **Completed:** models, textures, skeletons, animations, three levels of detail each, variant gear, attack data, hit areas, and the Unity import step.
- **Visually verified:** each creature was rendered and looked at from the front, side, back, above or below, close up and at game distance, in clay, wireframe, full texture and torchlight, plus an all-black silhouette and frame strips of its attacks. The renders come from this project's own renderer, not from Unity.
- **Checked by measurement:** every exported file was read back with a second, independent FBX reader and matched the source to 0.00 mm. Each clip is as long as its attack. Reach and floor contact were measured frame by frame.
- **Untested:** nothing has been opened in Unity. The import step and the changed game scripts were only checked for coding errors against older Unity reference assemblies. Look in the game's lighting, feel, difficulty and frame rate are all unproven.
- **Not approved:** waiting for your review.

## Scores

Scored out of ten in each of your categories and weighted your way. The totals run from 86 to 89. **By your own rule none of them passes outright**, because topology scores 7 and your floor is 8. The surfaces come from an automatic triangle reducer, so they bend well in every pose I looked at, but they do not have hand-laid edge loops. The Skeleton, Knight, both spiders and the Mimic also fall below 8 on optimization.

| Creature | Anatomy (20) | Silhouette (15) | Geometry (15) | Construction (15) | Material (10) | Detail (10) | Topology (10) | Optimization (5) | Total |
|---|---|---|---|---|---|---|---|---|---|
| Hollow Hound | 9 | 9 | 9 | 9 | 9 | 9 | 7 | 9 | **88** |
| Dungeon Scavenger | 9 | 9.5 | 9 | 9 | 9 | 9 | 7 | 8 | **88** |
| Crypt Skeleton | 9 | 9 | 9 | 9 | 9 | 8.5 | 7 | 7 | **86** |
| Grave Knight | 9 | 9 | 9 | 9.5 | 9 | 9 | 7 | 6 | **87** |
| Grave Brute | 9 | 9.5 | 9 | 9 | 9 | 9 | 7 | 9 | **89** |
| Grave Spider | 9 | 8.5 | 8.5 | 9 | 9 | 9 | 7 | 7 | **86** |
| Broodmother | 9 | 9.5 | 8.5 | 9 | 9 | 9.5 | 7 | 7 | **88** |
| Gloom Bat | 9 | 9 | 8.5 | 8.5 | 9 | 8.5 | 7 | 9 | **86** |
| Mimic | 9 | 9.5 | 9.5 | 9.5 | 9 | 9.5 | 7 | 6 | **89** |
| Crystalback | 9 | 9.5 | 9 | 9 | 9 | 9 | 7 | 9 | **89** |
| Burrower | 9 | 9 | 9 | 9 | 9 | 9 | 7 | 9 | **88** |
| Foundry Sentinel | 9 | 9.5 | 9 | 9.5 | 9 | 9 | 7 | 8 | **89** |
| Deepcrawler | 9 | 9 | 9 | 9 | 9 | 9 | 7 | 8 | **88** |
| Armored Scavenger | 9 | 9.5 | 9 | 9 | 9 | 9 | 7 | 8 | **88** |
| Trickster Scavenger | 9 | 9.5 | 8.5 | 9 | 9 | 8.5 | 7 | 8 | **87** |
| Alpha Hound | 9 | 9.5 | 9 | 9 | 9 | 9 | 7 | 8 | **88** |
| Shadow Hound | 9 | 8.5 | 9 | 8.5 | 8.5 | 8.5 | 7 | 9 | **86** |
| Ancient Brute | 9 | 9.5 | 9 | 9 | 9 | 9 | 7 | 9 | **89** |
| Cursed Brute | 9 | 9.5 | 9 | 9 | 9 | 9 | 7 | 8 | **88** |

## Creatures

### Hollow Hound

A wolfhound that starved in the dark: the flank rotted open to bare ribs, violet light where the entrails were.

- **Attacks (8):** Bite, Snap, Swipe, Rake, Lunge, Harry, HarryR, Rift
- **Triangles, near / middle / far:** 36,008 / 17,996 / 9,328. **Bones:** 37. **Hit areas added:** 5
- **Corrected:** Tail tip sank 14 cm through the floor in death; now 3 cm.
- **Still short:** Nothing beyond the limits shared by all.
- **Files:** source `Art/Bestiary/beasts/hound.py`, model `Assets/Resources/World/Bestiary/Hound.fbx`, textures `Hound_Skin_*`, pictures and film `Art/Bestiary/renders/hound/`

### Dungeon Scavenger

A wiry, hunched goblin wearing what adventurers left behind; its club was a table leg.

- **Attacks (8):** Swing, Reverse, Overhead, Jab, Ankles, Leap, Kick, Whirl
- **Triangles, near / middle / far:** 50,174 / 25,036 / 15,681. **Bones:** 37. **Hit areas added:** 5
- **Corrected:** Hands and face resculpted; gear fastened with straps.
- **Still short:** Dips 7 to 9 cm into the floor for a moment when stunned and on landing its leap.
- **Files:** source `Art/Bestiary/beasts/scavenger.py`, model `Assets/Resources/World/Bestiary/Scavenger.fbx`, textures `Scavenger_Skin_*`, pictures and film `Art/Bestiary/renders/scavenger/`

### Crypt Skeleton

Buried with a sword and up again; ribs missing where the wound went in.

- **Attacks (7):** Swing, Reverse, Overhead, Thrust, Reap, Lurch, Whirl
- **Triangles, near / middle / far:** 45,700 / 22,832 / 18,612. **Bones:** 32. **Hit areas added:** 6
- **Corrected:** Joints separated so that no two bones fuse; taller than the old one (1.68 m).
- **Still short:** The far model keeps 18,600 triangles because every rib is its own piece.
- **Files:** source `Art/Bestiary/beasts/skeleton.py`, model `Assets/Resources/World/Bestiary/Skeleton.fbx`, textures `Skeleton_Skin_*`, pictures and film `Art/Bestiary/renders/skeleton/`

### Grave Knight

Buried in his harness: blackened plate, brass gone green, a great helm lit from inside.

- **Attacks (8):** Swing, Reverse, Overhead, Thrust, Reap, Judgement, Boot, Whirl
- **Triangles, near / middle / far:** 76,472 / 38,107 / 33,591. **Bones:** 32. **Hit areas added:** 35
- **Corrected:** Plates overlap and are strapped; the surcoat is cut to ribbons.
- **Still short:** The far model keeps 33,600 triangles. That is heavy, and the first thing to trim if frames drop.
- **Files:** source `Art/Bestiary/beasts/knight.py`, model `Assets/Resources/World/Bestiary/Knight.fbx`, textures `Knight_Skin_*`, pictures and film `Art/Bestiary/renders/knight/`

### Grave Brute

A hill-ogre walled up so long that the churchyard grew into it: slate hide, headstones, coffin boards.

- **Attacks (8):** Crush, Backhand, Hook, Smash, Drive, Gore, Stomp, Sweep
- **Triangles, near / middle / far:** 70,088 / 35,051 / 15,925. **Bones:** 35. **Hit areas added:** 40
- **Corrected:** Hide broken into slabs that follow the muscle; chain made of real links.
- **Still short:** Horns are smoother than the rest. The loincloth passes through the floor as it falls.
- **Files:** source `Art/Bestiary/beasts/brute.py`, model `Assets/Resources/World/Bestiary/Brute.fbx`, textures `Brute_Skin_*`, pictures and film `Art/Bestiary/renders/brute/`

### Grave Spider

Long, low and hairy, with a skull's face in pale down across its back.

- **Attacks (7):** Bite, Stab, Lash, Flurry, Slam, Venom, Whirl
- **Triangles, near / middle / far:** 46,216 / 30,940 / 18,195. **Bones:** 45. **Hit areas added:** 35
- **Corrected:** In the final side-by-side look its knees were balls and its legs tubes. Every leg was resculpted: bowed thigh, horny knee cap, fluted shank, pinning spines. Its spit claimed 2.6 m and reached 1.7; both are now 2.1.
- **Still short:** Bristles make it heavier than the old spider: 46,000 triangles near, 18,000 far. A leg dips 9 cm into the floor for a moment in death.
- **Files:** source `Art/Bestiary/beasts/spider.py`, model `Assets/Resources/World/Bestiary/Spider.fbx`, textures `Spider_Skin_*`, pictures and film `Art/Bestiary/renders/spider/`

### Broodmother

The Grave Spider a century on: horned, flanks full of eggs, her last brood riding on her back.

- **Attacks (8):** Bite, Stab, Lash, Flurry, Slam, Venom, Whirl, Brood
- **Triangles, near / middle / far:** 67,968 / 39,862 / 30,924. **Bones:** 45. **Hit areas added:** 40
- **Corrected:** Same legs as the spider's new ones; the dead abdomen no longer sinks into the floor. Two blows had their reach corrected.
- **Still short:** The far model keeps 30,900 triangles.
- **Files:** source `Art/Bestiary/beasts/broodmother.py`, model `Assets/Resources/World/Bestiary/Broodmother.fbx`, textures `Broodmother_Skin_*`, pictures and film `Art/Bestiary/renders/broodmother/`

### Gloom Bat

Leaf-nosed, all ears and mouth, wings worn to lace, 1.6 m across.

- **Attacks (6):** Bite, Rake, Lunge, Buffet, Shriek, Wheel
- **Triangles, near / middle / far:** 31,954 / 15,969 / 7,021. **Bones:** 34. **Hit areas added:** 2
- **Corrected:** Wing skin stretched between real finger bones that fold. Some wing points hung on six bones where Unity allows four; fixed. Its shriek claimed 2.6 m and reached 1.5; both are now 2.1.
- **Still short:** Wing skin is a thin sheet; seen edge-on it is only a line.
- **Files:** source `Art/Bestiary/beasts/bat.py`, model `Assets/Resources/World/Bestiary/Bat.fbx`, textures `Bat_Skin_*`, pictures and film `Art/Bestiary/renders/bat/`

### Mimic

A treasure chest something has moved into; shut, it can pass for the dungeon's own chest.

- **Attacks (9):** Chomp, Gnash, Rake, Lash, Thrash, Slam, Buck, Gulp, Crash
- **Triangles, near / middle / far:** 94,742 / 47,548 / 33,538. **Bones:** 24. **Hit areas added:** 40
- **Corrected:** Legs fold wholly inside; the ordinary chest is worn until it reveals itself.
- **Still short:** The far model keeps 33,500 triangles.
- **Files:** source `Art/Bestiary/beasts/mimic.py`, model `Assets/Resources/World/Bestiary/Mimic.fbx`, textures `Mimic_Skin_*`, pictures and film `Art/Bestiary/renders/mimic/`

### Crystalback

Rhinoceros in front, armored tail behind, a hide of fitted basalt, five crystal clusters.

- **Attacks (8):** Headbutt, Gore, Charge, Tailsweep, Stomp, Trample, Quake, Bristle
- **Triangles, near / middle / far:** 59,204 / 29,580 / 13,770. **Bones:** 30. **Hit areas added:** 14
- **Corrected:** Each cluster breaks off by itself. Three blows had their reach corrected.
- **Still short:** Nothing beyond the limits shared by all.
- **Files:** source `Art/Bestiary/beasts/crystalback.py`, model `Assets/Resources/World/Bestiary/Crystalback.fbx`, textures `Crystalback_Skin_*`, pictures and film `Art/Bestiary/renders/crystalback/`

### Burrower

Blind and pale: a mole's shoulders, a naked rat's skin, a horn shovel for a brow.

- **Attacks (8):** Rake, Creep, Bite, Scythe, Spring, Maul, Tailwhip, Erupt
- **Triangles, near / middle / far:** 41,718 / 20,852 / 9,882. **Bones:** 28. **Hit areas added:** 31
- **Corrected:** Skin folds follow the joints; both frills break off.
- **Still short:** Dips 6 to 10 cm into the floor when starting to run and in death.
- **Files:** source `Art/Bestiary/beasts/burrower.py`, model `Assets/Resources/World/Bestiary/Burrower.fbx`, textures `Burrower_Skin_*`, pictures and film `Art/Bestiary/renders/burrower/`

### Foundry Sentinel

A blast furnace taught to stand guard; it walks on fists cast like steam hammers.

- **Attacks (8):** Piston, Hammerfall, ArmSweep, Bulwark, Slam, Vent, Advance, Turnabout
- **Triangles, near / middle / far:** 91,491 / 45,612 / 19,995. **Bones:** 27. **Hit areas added:** 40
- **Corrected:** Three plates that come off to show the fire.
- **Still short:** Nothing beyond the limits shared by all.
- **Files:** source `Art/Bestiary/beasts/sentinel.py`, model `Assets/Resources/World/Bestiary/Sentinel.fbx`, textures `Sentinel_Skin_*`, pictures and film `Art/Bestiary/renders/sentinel/`

### Deepcrawler

A cave centipede three meters long with the ceiling grown onto its back.

- **Attacks (9):** Lash, Snip, Flurry, Impale, Scythe, Scuttle, BodySweep, Curl, Descend
- **Triangles, near / middle / far:** 65,943 / 32,967 / 20,126. **Bones:** 66. **Hit areas added:** 40
- **Corrected:** Moves in waves down ten legs; hangs, drops and climbs.
- **Still short:** The feelers pass through the floor for a moment in death.
- **Files:** source `Art/Bestiary/beasts/deepcrawler.py`, model `Assets/Resources/World/Bestiary/Deepcrawler.fbx`, textures `Deepcrawler_Skin_*`, pictures and film `Art/Bestiary/renders/deepcrawler/`

## Variants

Each wears separate pieces fixed to the base creature's bones, so it keeps every motion of that creature.

| Variant | What it wears | Pieces | Triangles, near / middle / far |
|---|---|---|---|
| Armored Scavenger | Beaten helm, breastplate and two pauldrons, looted and refitted. | 4 | 33,176 / 16,615 / 7,325 |
| Trickster Scavenger | A chequered hood and a mantle of leaves of cloth, with bells. | 2 | 20,338 / 10,789 / 10,789 |
| Alpha Hound | Bone crest, a ridge of spines and a mane of 260 locks. | 3 | 22,470 / 11,234 / 4,942 |
| Shadow Hound | Black, with burning eyes. The only variant told by color more than by outline. | 1 | 2,488 / 1,500 / 546 |
| Ancient Brute | Mossed cairns on both shoulders and a broken stone crown. | 4 | 28,420 / 14,206 / 6,248 |
| Cursed Brute | Rune-glass growing out of its back and a branded brow. | 2 | 10,048 / 6,826 / 6,326 |

## One attack into the next

An enemy no longer returns to its guard between attacks. The place one attack leaves the body in is where the next one starts, and what follows depends on whether you dodged, blocked, parried or were hit.

- 350 links across the 13 creatures, each with its own joining movement, and 18 more for the Relicback, Penitent, Sluice Eel and Immured of the Drowned Cathedral. The Vigil Saint and the Votive have a single attack each, so there is nothing to link.
- Up to 2 attacks in a string for the Bat and Penitent, 3 for most, 4 for the Grave Knight, Broodmother, Burrower, Deepcrawler and Immured. No attack repeats within a string.
- Dodge: it follows you with something longer, or turns on you if you went round it. Block: it goes at the guard, with a boot, a shoulder or a heavy blow. Hit: it presses with something bigger. Parry: usually the full opening you have now; sometimes it reels back and comes again, slow and wide.
- Some links have a quick and a held version, so a block raised too early is punished.
- The last attack of a string always plays its whole recovery, and the creature rests longer after a string. Most of the heaviest attacks end a string if they miss.
- In a simulated fight (100 minutes a creature, 55% dodged, 25% blocked, 20% hit), about half of attacks became strings. Damage a minute stayed within about 11% of before for the 13, and rose by up to about a fifth for the Cathedral four.
- The Cathedral four have no joining movements of their own: the game leads one attack over into the other as it runs. That has not been seen moving yet.

The links are in `beasts/strings.py`, the joining movements are made by `forge/flow.py`, and the rules are in `Assets/Scripts/MonsterStrings.cs`. `forge/fair.py` repeats the simulated fight.

## Changes to the game's scripts

- A blow can be given a side, so that a creature snaps left at someone on its left (`MonsterDefinition`, `MonsterBrain`).
- Hit areas cover the new bodies. Before, a blade passed through most of the Broodmother's abdomen: 16% of her surface could be hit, now 90% (`MonsterVolumes`).
- The Mimic shows the real chest until it reveals itself (`Mimic`).
- Glowing parts brighten with anger and go out at death (`FxBeast`).

## Known limits shared by all

- Each creature uses one 2048 texture set and one material.
- New attacks borrow the closest existing sound.
- The old models stay in the project until you approve these.

## To bring it into Unity

Open the branch, then run **Dungeon > Bestiary > Import everything**. It logs a pass or fail for every creature.
