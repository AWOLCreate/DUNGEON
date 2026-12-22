# Delivery report: the Vigil Saint, the Immured, the statues

Made to the project's modeling standards (section 20). Pictures: `Art/Cathedral/Inspection/` (clay, wire, outline, plain light,
above, below, close, and by torchlight at 2.5, 6 and 12 m) and `Art/Cathedral/Creatures.jpg`.

## Where each of them stands

| | Vigil Saint (statue) | The Immured (creature) | Statues to set down |
|---|---|---|---|
| Made and exported | yes | yes | yes |
| Looked at, outside Unity | all 10 poses, the shell, the pieces | all 22 clips, at three distances | all 10 kinds |
| Code compiles | game and editor code, no errors | same | same |
| Tried on 300 generated dungeons, outside Unity | yes, all pass | comes with the saint | yes, all pass |
| **Seen in Unity** | **no** | **no** | **no** |
| **Approved** | **not before a run in Unity** | **not before a run in Unity** | **not before a run in Unity** |

## 1. Vigil Saint

- **Purpose.** Stalks whoever looks away, stands still for whoever looks. Struck, it breaks and lets out what is in it.
- **Direction.** A marble saint of the drowned cathedral, once broken and mended with gold; three faces, from peace to a howl with a living eye behind it.
- **Source.** `saint/figure.py` (body, poses, cloth), `saint/head.py` (faces, hair, halo), `saint/build.py` (figures, pieces, export), `drape.py` and `sculpt/cloth.c` (the cloth is let fall over the body in every pose), `broken.py` (breaking).
- **Exported.** `Assets/Resources/World/Cathedral/Creatures/`: `Saint.fbx`, `Saint.json`, `VigilSaint.fbx` (54 bones, for blades to find), `Saint_*` textures.
- **Triangles.** A figure with its head: 77,000 to 87,000 near, 27,000 to 31,000 at mid distance, about 8,000 far. It breaks into 75 pieces above the waist, 29 below, 7 where the arm comes through.
- **Textures.** One 4096 sheet of marble for every figure, one 2048 for the heads, and a 1024 sheet of dirt for each pose, laid over it.
- **Rig.** None on the marble: one figure for every pose, changed only while nobody looks. The head turns to face its prey, and the eye follows it.

## 2. The Immured

- **Purpose.** What was inside: a fast hunter on all fours with four attacks.
- **Direction.** Somebody walled up alive, nailed and ironed, the gold he was sealed with still molten in him, half the statue's face still on his.
- **Source.** `immured/build.py`, `flesh_of_it.py`, `cloth_of_it.py`, `hair_of_it.py`, `acts.py` (motions), `Assets/Resources/Shaders/Lava.shader`.
- **Exported.** `Immured.fbx` and `Immured_*` textures (hide 4096; linen and relics 4096 x 2048; hair 2048; heat 2048).
- **Triangles.** 149,900 near (5,300 of them the lava drawn over the hide), 52,200 at mid distance, 15,500 far.
- **Rig.** 315 bones, 240 of them for hair, linen and chains, which `TideSway` moves. 22 clips. Read back from the FBX, no bone is more than 0.1 mm from its pose.

## 3. Statues to set down

- **Purpose.** Dressing for the third dungeon, and cover for the one that walks: nothing tells them apart by eye.
- **Kinds.** Blessing, Praying, Pointing, Reaching, Hushing, Clutching, headless, opened from inside, fallen in a heap, colossus, and the halo by itself.
- **Exported.** `SaintProps.fbx`; the import makes the prefabs in `Assets/Resources/World/Cathedral/Statues/`.
- **Breaking.** Three blows; about 80 pieces with a carved front, a white broken edge and a dark inside. The heap was made by letting one fall in Blender's physics.

## Scores

My own, from the pictures above; nobody else has reviewed them. **Unity integration (5%) is not scored**, because it has not been seen; the rest is taken as 100%.
For the props anatomy counts 10, geometry and construction 20 each, materials 15, topology 5.

| | Saint | Immured | Statues |
|---|---|---|---|
| Anatomy and proportions | 9 | 9.5 | 9 |
| Silhouette | 9 | 9.5 | 9 |
| Geometry and form | 9 | 9 | 9 |
| Construction | 9.5 | 9 | 9.5 |
| Materials | 9 | 9 | 9 |
| Detail | 9 | 9.5 | 9 |
| Topology and animation | 8.5 | 8.5 | 8.5 |
| **Weighted** | **90%** | **92%** | **91%** |

## Found while looking, and corrected

1. Wrists wrung to a point where a hand was turned over: a forearm bone now shares the turn (saint, Immured, Penitent). Wrists that folded back on themselves are limited.
2. The Immured's hands pointed away from the breast they were to clutch as it died.
3. The pointing saint's forearm ended in the air before its sleeve.
4. Sleeves caught in themselves at the elbow: laid on again close to the arm and let out.
5. Cords that stood out stiffly before a bowed figure: now hung by simulation.
6. Hands, feet and the fallen head were hollow where they broke: now solid, with a broken face.
7. The broken shell had crumbs hanging in the air beside it, and the outside's texture on its inside.
8. The heap was a tower of balanced shards: now a real collapse.
9. Hair seen from behind was lit flat grey: it has a back of its own now.

## What is left

1. **Run it in Unity:** Dungeon > Drowned Cathedral > Import everything, then Try the creatures and traps. That run decides about all three.
2. Folds of the gown pass through each other where they are pressed together at the floor and under the mantle. Nothing of it shows in the pictures.
3. Weight: 47 MB, 19 MB and 48 MB of FBX. Several statues broken in one hall is the first thing to profile.
4. The hair, linen and chains were tried in a copy of `TideSway` written in Python, not in the game.
5. The sounds were measured, and nobody has listened to them.
