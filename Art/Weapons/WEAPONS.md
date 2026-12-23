# Every weapon, modelled again

62 weapons, the three first-person fist weapons and 61 inventory pictures, all made by the code in `forge/` in the cloud. No Blender, no outside generator, nothing run on anyone's own computer.

**Marks.** A reviewer that made none of the models judged pictures of the exported files. Average 82.8 of 100, lowest 76, highest 87. The target of 90 is **not reached by any weapon**. Weapons changed after their last mark are named below.

## What is done, what was looked at, what is untested
- **Done:** models with two levels of detail, textures, materials, prefabs and inventory pictures, written over the old files under their old ids.
- **Checked by reading the files back:** every link, triangle count, texture range, length, handle thickness and the side of the edge, against the weapon it replaces. The first-person files keep every bone, name and rest pose, and each point's weights sum to one.
- **Looked at:** whole, turned, plain gray, wires of both levels, close, and by torchlight, from the exported files. Preview pictures are ray traced, not the game.
- **Not tested:** nothing has been opened in Unity. Import, grips in motion, swings, light in the dungeon, frame rate and the level switch need a run there.

## Look at these first in Unity
1. Pale steel: in the gray studio some edges and axe sides burn out or melt into the ground. If it shows in the dungeon, lower `tone` in `forge/arms/`.
2. The gauntlet, cestus and claws on the body. They are built round the body's own closed fist (`bodyfist.py`, the game's Hand_Fist pose), with room for gloves; under a plate glove small bits of the finger plates still show through. Their marks below were given before this rebuild. The first-person fist weapons over every glove. They were fitted around the gloves of branch `claude/first-person-arms`. Flared plate cuffs hang over the winding on purpose.
3. Fingers on the relic's new stem, and where the relic and grimoire hang when stowed.
4. The halberd: its blade faces the way the old one did in the hand.

## First-person fist weapons
`Assets/Resources/FirstPerson/Gear/Fist_*`: right, left and both, on the same 52 bones, about 24,000 triangles a hand. The gauntlet's light is a picture of its own now, so `Ember_Fist_Gauntlet.mat` is no longer used.

| Piece | Mark | Reviewer |
|---|---|---|
| Gauntlet | 78 | Palm is clean, runes calm; finger plates still lift and curl like torn scales. |
| Cestus | 84 | Clean over the iron glove; only a tiny torn spot at the cuff on the palm side. |
| Claws | 79 | Good from the player's side; palm side has a glove sliver and a torn strap at the cuff. |

The gauntlet's finger plates and the claws' palm and cuff were corrected after those marks.

## All weapons
| Weapon | Triangles near / far | Texture | Size | Mark | |
|---|---|---|---|---|---|
| IronSword | 13,010 / 1,266 | 2048 | 19 x 89 x 4 cm | 82 |  |
| IronBattleaxe | 20,114 / 2,855 | 2048 | 38 x 136 x 8 cm | 82 |  |
| IronGreataxe | 24,336 / 3,410 | 2048 | 59 x 166 x 11 cm | 82 |  |
| Battleaxe | 24,076 / 3,377 | 2048 | 39 x 132 x 6 cm | 84 |  |
| WoodenBow | 25,970 / 2,652 | 2048 | 12 x 159 x 6 cm | 81 |  |
| Longbow | 22,626 / 2,145 | 2048 | 14 x 178 x 5 cm | 82 |  |
| HeavyCrossbow | 25,270 / 4,120 | 2048 | 78 x 58 x 13 cm | 83 |  |
| Orb | 16,140 / 1,649 | 1024 | 12 x 33 x 12 cm | 83 | changed since |
| Grimoire | 9,782 / 1,221 | 2048 | 6 x 20 x 16 cm | 80 |  |
| Symbol | 23,985 / 3,150 | 2048 | 21 x 44 x 6 cm | 86 | changed since |
| Chime | 11,332 / 1,422 | 1024 | 11 x 31 x 18 cm | 85 | changed since |
| Talisman | 24,425 / 3,344 | 1024 | 9 x 29 x 5 cm | 84 | changed since |
| Relic | 25,397 / 3,040 | 2048 | 8 x 35 x 8 cm | 86 | changed since |
| IronArrow | 2,955 / 261 | 1024 | 3 x 79 x 3 cm | 78 | changed since |
| Arrow | 4,398 / 377 | 1024 | 4 x 83 x 4 cm | 82 |  |
| Bolt | 4,049 / 441 | 1024 | 6 x 52 x 6 cm | 78 | changed since |
| IronDagger | 8,735 / 512 | 1024 | 13 x 59 x 3 cm | 81 | changed since |
| IronDirk | 17,233 / 837 | 1024 | 5 x 56 x 5 cm | 78 | changed since |
| Dagger | 14,221 / 1,384 | 1024 | 12 x 64 x 4 cm | 84 | changed since |
| Gauntlet | 23,894 / 4,128 | 2048 | 23 x 26 x 24 cm | 78 | changed since |
| Cestus | 25,296 / 3,262 | 2048 | 17 x 31 x 22 cm | 80 |  |
| Claws | 25,531 / 3,196 | 2048 | 19 x 42 x 20 cm | 84 |  |
| IronGreatsword | 22,208 / 2,008 | 2048 | 37 x 162 x 5 cm | 84 |  |
| Greatsword | 23,080 / 3,727 | 2048 | 37 x 167 x 6 cm | 83 |  |
| ColossalBlade | 25,056 / 3,667 | 2048 | 43 x 216 x 9 cm | 84 |  |
| Zweihander | 22,514 / 3,954 | 2048 | 46 x 202 x 15 cm | 84 |  |
| IronWarhammer | 22,646 / 1,944 | 2048 | 27 x 148 x 5 cm | 85 | changed since |
| Warhammer | 22,269 / 3,057 | 2048 | 43 x 149 x 22 cm | 84 | changed since |
| IronMace | 21,874 / 3,752 | 2048 | 13 x 100 x 13 cm | 79 | changed since |
| Mace | 24,065 / 3,712 | 2048 | 15 x 86 x 15 cm | 81 |  |
| PilgrimsScepter | 20,464 / 1,347 | 1024 | 10 x 84 x 9 cm | 84 | changed since |
| PickBasic | 12,224 / 1,459 | 2048 | 56 x 94 x 6 cm | 80 | changed since |
| PickReinforced | 19,662 / 2,166 | 2048 | 64 x 95 x 11 cm | 82 |  |
| PickAdvanced | 22,874 / 2,888 | 2048 | 49 x 106 x 8 cm | 85 |  |
| IronSpear | 20,733 / 2,528 | 2048 | 18 x 239 x 7 cm | 79 |  |
| IronGlaive | 22,086 / 2,222 | 2048 | 25 x 241 x 6 cm | 83 | changed since |
| IronHalberd | 24,613 / 2,397 | 2048 | 72 x 235 x 5 cm | 76 | changed since |
| Spear | 23,630 / 2,658 | 2048 | 11 x 244 x 6 cm | 83 | changed since |
| StormSpear | 24,962 / 2,975 | 2048 | 13 x 244 x 5 cm | 82 | changed since |
| BoneScythe | 23,689 / 3,041 | 2048 | 69 x 177 x 9 cm | 86 | changed since |
| ShepherdsTrident | 21,904 / 3,180 | 2048 | 50 x 234 x 8 cm | 86 |  |
| WoodenShield | 20,076 / 3,529 | 2048 | 55 x 55 x 16 cm | 87 | changed since |
| Ward | 24,392 / 4,068 | 2048 | 56 x 56 x 20 cm | 85 | changed since |
| Greatshield | 25,553 / 4,014 | 2048 | 72 x 124 x 16 cm | 82 | changed since |
| TowerShield | 16,789 / 4,165 | 2048 | 56 x 103 x 13 cm | 85 | changed since |
| MirroredBuckler | 24,156 / 3,258 | 2048 | 32 x 32 x 10 cm | 84 | changed since |
| ApprenticeStaff | 24,343 / 3,210 | 2048 | 12 x 194 x 7 cm | 85 |  |
| Staff | 24,937 / 3,109 | 2048 | 13 x 195 x 6 cm | 84 |  |
| OakheartStaff | 23,704 / 3,444 | 2048 | 11 x 194 x 10 cm | 86 |  |
| ArchmageStaff | 23,101 / 3,938 | 2048 | 41 x 224 x 25 cm | 85 |  |
| Greatstaff | 24,260 / 4,087 | 2048 | 17 x 256 x 17 cm | 84 |  |
| Wand | 22,619 / 909 | 1024 | 4 x 42 x 4 cm | 82 | changed since |
| IronShortsword | 9,060 / 722 | 2048 | 11 x 81 x 4 cm | 82 | changed since |
| IronBroadsword | 16,182 / 1,221 | 2048 | 12 x 93 x 4 cm | 83 |  |
| IronLongsword | 22,214 / 1,250 | 2048 | 25 x 120 x 5 cm | 82 | changed since |
| BastardSword | 22,519 / 3,614 | 2048 | 25 x 130 x 9 cm | 84 |  |
| IronRapier | 24,322 / 2,748 | 2048 | 21 x 119 x 7 cm | 84 | changed since |
| IronSabre | 10,601 / 1,111 | 2048 | 12 x 97 x 3 cm | 83 | changed since |
| IronScimitar | 8,375 / 903 | 2048 | 15 x 87 x 4 cm | 78 |  |
| IronKatana | 11,862 / 3,275 | 2048 | 8 x 102 x 7 cm | 83 | changed since |
| Wayfarer | 18,079 / 2,176 | 2048 | 21 x 108 x 5 cm | 84 | changed since |
| Emberbrand | 19,061 / 2,343 | 2048 | 23 x 88 x 5 cm | 86 |  |

## One by one

### IronSword
The guild's starting sword: plain steel, leather over cord, a wheel pommel.
- Made by: `forge/arms/iron_sword.py`. In the project: `Assets/WeaponArt/IronSword/`, prefab `Assets/Resources/Starter/IronSwordModel.prefab`, inventory picture `Assets/Resources/Starter/IronSwordIcon.asset`.
- Triangles 13,010 near and 1,266 far, 9 parts, one material (dark iron, leather, steel painted in one 2048 texture), 50 texels a centimetre, 19 x 89 x 4 cm.
- Reviewer: silhouette 8, construction 8.5, detail 8, materials 8, close to the eye 8: **82 of 100**. Honest starter sword; brushed lines step slightly below the tip.

### IronBattleaxe
The guild's war axe: one broad crescent bit cut away under a hooked heel, a square hammer poll behind, straps riveted down the haft.
- Made by: `forge/arms/axes.py`. In the project: `Assets/WeaponArt/IronBattleaxe/`, prefab `Assets/Resources/Starter/IronBattleaxeModel.prefab`, inventory picture `Assets/Resources/Starter/IronBattleaxeIcon.asset`.
- Triangles 20,114 near and 2,855 far, 22 parts, one material (bit, cord, iron, leather, wood painted in one 2048 texture), 22 texels a centimetre, 38 x 136 x 8 cm.
- Reviewer: silhouette 8.5, construction 8.5, detail 8, materials 7.5, close to the eye 8: **82 of 100**. Modelled edge and calmer steel; turned side still white.
- Note: Single bit now (the old one had two), so it reaches 16 cm less to the back.

### IronGreataxe
All weight: two unequal crescents on a bolted iron barrel, the forward one larger and notched by use, a spear-point above and a haft like a fence post.
- Made by: `forge/arms/axes.py`. In the project: `Assets/WeaponArt/IronGreataxe/`, prefab `Assets/Resources/Starter/IronGreataxeModel.prefab`, inventory picture `Assets/Resources/Starter/IronGreataxeIcon.asset`.
- Triangles 24,336 near and 3,410 far, 28 parts, one material (bit, iron, leather, rope, wood painted in one 2048 texture), 18 texels a centimetre, 59 x 166 x 11 cm.
- Reviewer: silhouette 8.5, construction 8.5, detail 8, materials 7.5, close to the eye 8: **82 of 100**. Best of the axe edges, catches light on one side; other edge and spike still see-through.

### Battleaxe
A raider's long axe: thin, wide-bearded bit that hooks shields, silver knotwork let into the cheek, a long dark haft with a carved bone foot.
- Made by: `forge/arms/axes.py`. In the project: `Assets/WeaponArt/Battleaxe/`, prefab `Assets/Resources/Loadout/BattleaxeModel.prefab`, inventory picture `Assets/Resources/Loadout/BattleaxeIcon.asset`.
- Triangles 24,076 near and 3,377 far, 16 parts, one material (bit, bone, iron, leather, silver, wood painted in one 2048 texture), 24 texels a centimetre, 39 x 132 x 6 cm.
- Reviewer: silhouette 9, construction 8.5, detail 8.5, materials 7.5, close to the eye 8: **84 of 100**. Ground edge now exists in clay; blotches softer; turned side still burns out to white.
- Note: Single long beard now (the old one had two bits), so it reaches 13 cm less to the back.

### WoodenBow
A hunter's flatbow in split ash: broad working limbs, a stiff carved grip with an arrow shelf, sinew bound where the limbs begin, horn tips.
- Made by: `forge/arms/bows.py`. In the project: `Assets/WeaponArt/WoodenBow/`, prefab `Assets/Resources/Starter/WoodenBowModel.prefab`, inventory picture `Assets/Resources/Starter/WoodenBowIcon.asset`.
- Triangles 25,970 near and 2,652 far, 13 parts, one material (cord, horn, leather, string, wood painted in one 2048 texture), 35 texels a centimetre, 12 x 159 x 6 cm.
- Reviewer: silhouette 8, construction 8.5, detail 8, materials 7.5, close to the eye 8: **81 of 100**. Grain now carries over; upper limb face still too pale.
- Note: The string is drawn by the game, not modelled.

### Longbow
A war bow of one yew stave, pale sapwood on its back and dark heart in its belly, tall as the archer; black horn nocks, oxblood grip between brass, a pearl arrow plate.
- Made by: `forge/arms/bows.py`. In the project: `Assets/WeaponArt/Longbow/`, prefab `Assets/Resources/Loadout/LongbowModel.prefab`, inventory picture `Assets/Resources/Loadout/LongbowIcon.asset`.
- Triangles 22,626 near and 2,145 far, 17 parts, one material (brass, cord, horn, leather, pearl, string, yew painted in one 2048 texture), 36 texels a centimetre, 14 x 178 x 5 cm.
- Reviewer: silhouette 8, construction 8.5, detail 8, materials 8, close to the eye 8: **82 of 100**. Pinned plaque and grain are better; pale wood still satin smooth.
- Note: The string is drawn by the game, not modelled.

### HeavyCrossbow
A siege arbalest cut down for the shoulder: forged steel prod lashed through a walnut tiller, bone nut, long iron tickler, toothed rack and hand crank to span it, stirrup at the nose.
- Made by: `forge/arms/bows.py`. In the project: `Assets/WeaponArt/HeavyCrossbow/`, prefab `Assets/Resources/Loadout/Ranged/HeavyCrossbowModel.prefab`, inventory picture `Assets/Resources/Loadout/Ranged/HeavyCrossbowIcon.asset`.
- Triangles 25,270 near and 4,120 far, 59 parts, one material (bone, brass, iron, leather, rope, steel, string, wood painted in one 2048 texture), 27 texels a centimetre, 78 x 58 x 13 cm.
- Reviewer: silhouette 8.5, construction 8.5, detail 8, materials 8, close to the eye 8: **83 of 100**. Working parts there; limbs still slim, no close view.

### Orb
A clear sphere with a night sky inside it, seated in a brass lotus cup on a turned handle; three claws keep it from rolling free.
- Made by: `forge/arms/relics.py`. In the project: `Assets/WeaponArt/Orb/`, prefab `Assets/Resources/Loadout/Conduits/OrbModel.prefab`, inventory picture `Assets/Resources/Loadout/Conduits/ConduitOrbIcon.asset`.
- Triangles 16,140 near and 1,649 far, 20 parts, one material (brass, crystal, silver, wood painted in one 1024 texture, with light), 23 texels a centimetre, 12 x 33 x 12 cm.
- Reviewer: silhouette 8, construction 8.5, detail 8, materials 8.5, close to the eye 8.5: **83 of 100**. Star field replaces the Earth; window-shaped reflections remain.
- Changed after that mark: handle longer and thicker, to fill the whole hand. Looked at by its maker only.

### Grimoire
A bound book in both senses: tooled hide over boards, iron corners, a clasped strap, and a lidless violet eye set in the cover that would rather you did not open it.
- Made by: `forge/arms/relics.py`. In the project: `Assets/WeaponArt/Grimoire/`, prefab `Assets/Resources/Loadout/Conduits/GrimoireModel.prefab`, inventory picture `Assets/Resources/Loadout/Conduits/ConduitGrimoireIcon.asset`.
- Triangles 9,782 near and 1,221 far, 36 parts, one material (cover, eye, gold, iron, page, ribbon, strap painted in one 2048 texture, with light), 29 texels a centimetre, 6 x 20 x 16 cm.
- Reviewer: silhouette 8, construction 8, detail 8, materials 8, close to the eye 8: **80 of 100**. Holes closed, leaves and ribbon work; leaves are plank thick with a toothed lower edge.
- Note: A ribbon hangs 3 cm under the book. Its box in StowSeat.cs follows.

### Symbol
A Sacred Seal: a hammered brass sun with twelve long and twelve short rays, a calm eye of amber at its heart, carried on a short bound handle.
- Made by: `forge/arms/relics.py`. In the project: `Assets/WeaponArt/Symbol/`, prefab `Assets/Resources/Loadout/SymbolModel.prefab`, inventory picture `Assets/Resources/Loadout/SymbolIcon.asset`.
- Triangles 23,985 near and 3,150 far, 75 parts, one material (brass, gold, leather, light painted in one 2048 texture, with light), 39 texels a centimetre, 21 x 44 x 6 cm.
- Reviewer: silhouette 9, construction 8.5, detail 8.5, materials 8.5, close to the eye 8: **86 of 100**. Glowing eye works; the eye lost its pupil.
- Changed after that mark: handle longer and thicker, to fill the whole hand. Looked at by its maker only.

### Chime
A temple bell on a crane-necked bracket, so it hangs true however the hand turns; a ring of scripture round its shoulder, a red cord on its clapper.
- Made by: `forge/arms/relics.py`. In the project: `Assets/WeaponArt/Chime/`, prefab `Assets/Resources/Loadout/Conduits/ChimeModel.prefab`, inventory picture `Assets/Resources/Loadout/Conduits/ConduitChimeIcon.asset`.
- Triangles 11,332 near and 1,422 far, 30 parts, one material (bell, brass, cord, iron, wood painted in one 1024 texture), 26 texels a centimetre, 11 x 31 x 18 cm.
- Reviewer: silhouette 8.5, construction 8.5, detail 8.5, materials 8.5, close to the eye 8.5: **85 of 100**. Engraved band and real tassel; band is smooth in clay.
- Changed after that mark: handle longer and thicker, to fill the whole hand. Looked at by its maker only.

### Talisman
A river stone cut with nine turning flames about an ember bead, held in the fork of a copper mount that is let into a bone grip and bound there with cord.
- Made by: `forge/arms/relics.py`. In the project: `Assets/WeaponArt/Talisman/`, prefab `Assets/Resources/Loadout/Conduits/TalismanModel.prefab`, inventory picture `Assets/Resources/Loadout/Conduits/ConduitTalismanIcon.asset`.
- Triangles 24,425 near and 3,344 far, 18 parts, one material (bone, copper, cord, disc, ember painted in one 1024 texture, with light), 35 texels a centimetre, 9 x 29 x 5 cm.
- Reviewer: silhouette 8.5, construction 8.5, detail 8, materials 8.5, close to the eye 8.5: **84 of 100**. Copper mount carries the disc, carving is in the mesh; groove edges are soft.
- Changed after that mark: handle longer and thicker, stone a fifth larger. Looked at by its maker only.

### Relic
A saint's finger in a shrine: a six-sided chapel of gilt brass open on every side, twisted columns and pointed arches round the bone, a blue scaled spire above; it is carried by its long gadrooned stem.
- Made by: `forge/arms/relics.py`. In the project: `Assets/WeaponArt/Relic/`, prefab `Assets/Resources/Loadout/Conduits/RelicModel.prefab`, inventory picture `Assets/Resources/Loadout/Conduits/ConduitRelicIcon.asset`.
- Triangles 25,397 near and 3,040 far, 202 parts, one material (bone, brass, enamel, garnet, gold, light, silver, velvet painted in one 2048 texture, with light), 42 texels a centimetre, 8 x 35 x 8 cm.
- Reviewer: silhouette 9, construction 8.5, detail 9, materials 8, close to the eye 8.5: **86 of 100**. Rebuilt as a real canopied reliquary; biggest gain. Silver columns blown white.
- Changed after that mark: texture of eight turned parts no longer squeezed; handle longer and thicker, to fill the whole hand. Looked at by its maker only.
- Note: Now a standing shrine carried by its knop: 26 cm tall, 9 cm lower at the foot than before. Its box in StowSeat.cs follows.

### IronArrow
The guild's issue: ash shaft, socketed bodkin, grey goose with one russet cock feather.
- Made by: `forge/arms/bows.py`. In the project: `Assets/WeaponArt/IronArrow/`, prefab `Assets/Resources/Starter/IronArrowModel.prefab`.
- Triangles 2,955 near and 261 far, 16 parts, one material (cock, grey, iron, quill, thread, wood painted in one 1024 texture), 28 texels a centimetre, 3 x 79 x 3 cm.
- Reviewer: silhouette 8, construction 8, detail 7.5, materials 7.5, close to the eye 7.5: **78 of 100**. Head is sound but very plain, blown white, abrupt seat on the socket.
- Changed after that mark: head redrawn in one swell and seated in a beaded socket. Looked at by its maker only.
- Note: No item shows it in the bag, so it has no inventory picture.

### Arrow
A broadhead: barbed, ground bright, its shaft crested in green under white goose.
- Made by: `forge/arms/bows.py`. In the project: `Assets/WeaponArt/Arrow/`, prefab `Assets/Resources/Loadout/ArrowModel.prefab`, inventory picture `Assets/Resources/Loadout/ArrowIcon.asset`.
- Triangles 4,398 near and 377 far, 19 parts, one material (cock, crest, quill, steel, thread, white, wood painted in one 1024 texture), 27 texels a centimetre, 4 x 83 x 4 cm.
- Reviewer: silhouette 8.5, construction 8.5, detail 8, materials 7.5, close to the eye 8: **82 of 100**. Good barbed head with a socket rib, first time seen close; barbs fade into the gray.

### Bolt
A quarrel for the arbalest: stubby oak, thick as a finger, stiff hide vanes and a square armour-breaking head.
- Made by: `forge/arms/bows.py`. In the project: `Assets/WeaponArt/Bolt/`, prefab `Assets/Resources/Loadout/Ranged/BoltModel.prefab`, inventory picture `Assets/Resources/Loadout/Ranged/BoltIcon.asset`.
- Triangles 4,049 near and 441 far, 11 parts, one material (brass, iron, thread, vane, wood painted in one 1024 texture), 39 texels a centimetre, 6 x 52 x 6 cm.
- Reviewer: silhouette 8, construction 8, detail 7.5, materials 7.5, close to the eye 7.5: **78 of 100**. Heavy head suits a crossbow; hard step across the face looks low-poly, ragged seat on the socket.
- Changed after that mark: head redrawn in one swell and seated in a beaded socket. Looked at by its maker only.

### IronDagger
The guild's pair of parrying daggers: long leaf blades as wide as two fingers, up-swept cross with ball tips, wrapped grip. Light, and quick to turn over.
- Made by: `forge/arms/daggers.py`. In the project: `Assets/WeaponArt/IronDagger/`, prefab `Assets/Resources/Starter/IronDaggerModel.prefab`, inventory picture `Assets/Resources/Starter/IronDaggerIcon.asset`.
- Triangles 8,735 near and 512 far, 7 parts, one material (brass, iron, leather, steel painted in one 1024 texture), 35 texels a centimetre, 13 x 59 x 3 cm.
- Reviewer: silhouette 8, construction 8.5, detail 8, materials 7.5, close to the eye 8: **81 of 100**. Clean and slightly generic; leaf blade goes glassy.
- Changed after that mark: handle longer and thicker, to fill the whole hand; blade 16 cm longer and a quarter wider. Looked at by its maker only.

### IronDirk
One dagger, made to go through mail: a stiff single-edged spike with a thick back, held between two iron discs on a carved bog-oak grip.
- Made by: `forge/arms/daggers.py`. In the project: `Assets/WeaponArt/IronDirk/`, prefab `Assets/Resources/Starter/IronDirkModel.prefab`, inventory picture `Assets/Resources/Loadout/DirkIcon.asset`.
- Triangles 17,233 near and 837 far, 7 parts, one material (brass, iron, steel, wood painted in one 1024 texture), 35 texels a centimetre, 5 x 56 x 5 cm.
- Reviewer: silhouette 8, construction 8, detail 8, materials 7.5, close to the eye 7.5: **78 of 100**. Handle and discs read better; half of the blade still fades into the gray.
- Changed after that mark: handle longer and thicker, to fill the whole hand; blade 15 cm longer and a quarter wider. Looked at by its maker only.
- Note: Had no model of its own before; WeaponHold.cs has a line for it.

### Dagger
Twin Fangs: a matched pair shaped as a serpent's teeth. Deep-rooted blades sweep to a needle, scale-etched near the gum, held in jaws of dark iron over carved bone.
- Made by: `forge/arms/daggers.py`. In the project: `Assets/WeaponArt/Dagger/`, prefab `Assets/Resources/Loadout/DaggerModel.prefab`, inventory picture `Assets/Resources/Loadout/DaggerIcon.asset`.
- Triangles 14,221 near and 1,384 far, 14 parts, one material (bone, cord, eye, iron, steel painted in one 1024 texture, with light), 28 texels a centimetre, 12 x 64 x 4 cm.
- Reviewer: silhouette 9, construction 8.5, detail 8.5, materials 8, close to the eye 8: **84 of 100**. Distinct; upper blade glassy.
- Changed after that mark: handle longer and thicker, to fill the whole hand; blade 16 cm longer and a fifth wider. Looked at by its maker only.

### Gauntlet
A conduit worn, not held: a war gauntlet of dark iron, plate lapping plate from cuff to knuckle. Six runes are cut across the back of the hand, and they are lit.
- Made by: `forge/arms/fists.py`. In the project: `Assets/WeaponArt/Gauntlet/`, prefab `Assets/Resources/Loadout/Conduits/GauntletModel.prefab`, inventory picture `Assets/Resources/Loadout/Conduits/ConduitGauntletIcon.asset`.
- Triangles 23,894 near and 4,128 far, 81 parts, one material (edge, iron, leather, lining, runed, silver, stone painted in one 2048 texture, with light), 22 texels a centimetre, 23 x 26 x 24 cm.
- Reviewer: silhouette 8, construction 7.5, detail 8, materials 8, close to the eye 7.5: **78 of 100**. Runes now sit calmly on the steel; finger plates are separate but still crumpled.
- Changed after that mark: finger plates laid flatter. Looked at by its maker only.
- Note: Weakest spot: the plate over the first finger still curls when seen from the thumb side.

### Cestus
A pit fighter's hand: yards of greasy ox hide wound from wrist to knuckle, a rolled pad across the fist, and over it a bar of iron set with four studs.
- Made by: `forge/arms/fists.py`. In the project: `Assets/WeaponArt/Cestus/`, prefab `Assets/Resources/Loadout/Fist/CestusModel.prefab`, inventory picture `Assets/Resources/Loadout/Fist/CestusIcon.asset`.
- Triangles 25,296 near and 3,262 far, 26 parts, one material (blood, hide, iron, pad, steel, thread painted in one 2048 texture), 22 texels a centimetre, 17 x 31 x 22 cm.
- Reviewer: silhouette 8, construction 8, detail 8, materials 8, close to the eye 8: **80 of 100**. Clear studs and wraps; dark open thumb hole.

### Claws
Three hooked blades riveted to a plate over the back of the hand, strapped at palm and wrist. They go where the knuckles go.
- Made by: `forge/arms/fists.py`. In the project: `Assets/WeaponArt/Claws/`, prefab `Assets/Resources/Loadout/Fist/ClawsModel.prefab`, inventory picture `Assets/Resources/Loadout/Fist/ClawsIcon.asset`.
- Triangles 25,531 near and 3,196 far, 35 parts, one material (brass, iron, leather, steel, strap, thread painted in one 2048 texture), 22 texels a centimetre, 19 x 42 x 20 cm.
- Reviewer: silhouette 8.5, construction 8.5, detail 8.5, materials 8, close to the eye 8: **84 of 100**. Believable; near blade ghosts into the gray.

### IronGreatsword
The guild's two-hander: broad hexagonal blade with a long root fuller, angled cross ending in pierced four-lobed rings, a waisted grip for two spread hands and a wheel pommel.
- Made by: `forge/arms/greatswords.py`. In the project: `Assets/WeaponArt/IronGreatsword/`, prefab `Assets/Resources/Starter/IronGreatswordModel.prefab`, inventory picture `Assets/Resources/Starter/IronGreatswordIcon.asset`.
- Triangles 22,208 near and 2,008 far, 21 parts, one material (dark, iron, leather, steel painted in one 2048 texture), 34 texels a centimetre, 37 x 162 x 5 cm.
- Reviewer: silhouette 9, construction 8.5, detail 8, materials 8, close to the eye 8: **84 of 100**. Fine shape; faint square patches on the blade.

### Greatsword
Flame-bladed: the edges ripple like the fire it was pulled from, thickest at the root and dying to a plain point. Gray crust still clings, with a few live cracks near the hilt.
- Made by: `forge/arms/greatswords.py`. In the project: `Assets/WeaponArt/Greatsword/`, prefab `Assets/Resources/Loadout/GreatswordModel.prefab`, inventory picture `Assets/Resources/Loadout/GreatswordIcon.asset`.
- Triangles 23,080 near and 3,727 far, 18 parts, one material (ash, blade, char, iron, leather painted in one 2048 texture, with light), 29 texels a centimetre, 37 x 167 x 6 cm.
- Reviewer: silhouette 9, construction 8.5, detail 8, materials 7.5, close to the eye 8: **83 of 100**. Crackle is gone; pale smears on the flats remain.

### ColossalBlade
Less a sword than a forged wall: a stacked slab with a chisel point and a lifting hole, a riveted mend across an old crack, a bolted beam for a cross and a haft-thick grip roped at both ends.
- Made by: `forge/arms/greatswords.py`. In the project: `Assets/WeaponArt/ColossalBlade/`, prefab `Assets/Resources/Loadout/Greatswords/ColossalBladeModel.prefab`, inventory picture `Assets/Resources/Loadout/Greatswords/ColossalBladeIcon.asset`.
- Triangles 25,056 near and 3,667 far, 30 parts, one material (blade, iron, leather, rope painted in one 2048 texture), 18 texels a centimetre, 43 x 216 x 9 cm.
- Reviewer: silhouette 8.5, construction 8.5, detail 8.5, materials 8, close to the eye 8: **84 of 100**. Good hammered steel and nicks; edge band see-through, pommel still light.

### Zweihander
A pike-breaker's sword: leather-bound ricasso under a pair of parrying hooks, a very wide scrolled cross with guard rings, a two-stage grip and a fluted pear pommel.
- Made by: `forge/arms/greatswords.py`. In the project: `Assets/WeaponArt/Zweihander/`, prefab `Assets/Resources/Loadout/Greatswords/ZweihanderModel.prefab`, inventory picture `Assets/Resources/Loadout/Greatswords/ZweihanderIcon.asset`.
- Triangles 22,514 near and 3,954 far, 27 parts, one material (brass, iron, leather, red, steel painted in one 2048 texture), 26 texels a centimetre, 46 x 202 x 15 cm.
- Reviewer: silhouette 9, construction 8.5, detail 8.5, materials 8, close to the eye 8: **84 of 100**. Correct and clear; blade end plain.

### IronWarhammer
An armour-breaker's long hammer: small toothed face, a down-curved beak behind it, a square top spike, and steel straps running far down a slim haft.
- Made by: `forge/arms/hammers.py`. In the project: `Assets/WeaponArt/IronWarhammer/`, prefab `Assets/Resources/Starter/IronWarhammerModel.prefab`, inventory picture `Assets/Resources/Starter/IronWarhammerIcon.asset`.
- Triangles 22,646 near and 1,944 far, 41 parts, one material (iron, leather, steel, wood painted in one 2048 texture), 30 texels a centimetre, 27 x 148 x 5 cm.
- Reviewer: silhouette 8.5, construction 8.5, detail 8.5, materials 8.5, close to the eye 8.5: **85 of 100**. Convincing bec de corbin with toothed face and riveted langets.
- Changed after that mark: texture of four turned parts no longer squeezed; handle 2.5 cm longer for the second hand. Looked at by its maker only.

### Warhammer
Gravel Maul: a boulder cut to two striking faces and caged in forged straps, wedged onto a bent black haft. It is meant to break the ground.
- Made by: `forge/arms/hammers.py`. In the project: `Assets/WeaponArt/Warhammer/`, prefab `Assets/Resources/Loadout/WarhammerModel.prefab`, inventory picture `Assets/Resources/Loadout/WarhammerIcon.asset`.
- Triangles 22,269 near and 3,057 far, 25 parts, one material (hide, iron, rope, stone, wood painted in one 2048 texture), 17 texels a centimetre, 43 x 149 x 22 cm.
- Reviewer: silhouette 8.5, construction 8.5, detail 8.5, materials 8.5, close to the eye 8: **84 of 100**. Convincing weight; right strap still catches a white rim at the top.
- Changed after that mark: handle 4.5 cm longer for the second hand. Looked at by its maker only.

### IronMace
A foot soldier's studded mace: an iron barrel set with three rings of filed studs, all-iron shaft with a hand stop, grip wrapped tight.
- Made by: `forge/arms/hammers.py`. In the project: `Assets/WeaponArt/IronMace/`, prefab `Assets/Resources/Starter/IronMaceModel.prefab`, inventory picture `Assets/Resources/Starter/IronMaceIcon.asset`.
- Triangles 21,874 near and 3,752 far, 59 parts, one material (iron, leather, steel painted in one 2048 texture), 32 texels a centimetre, 13 x 100 x 13 cm.
- Reviewer: silhouette 8, construction 8, detail 8, materials 7.5, close to the eye 8: **79 of 100**. Collared studs and forged bands, a real gain; stud tips look like glass.
- Changed after that mark: handle 2.5 cm longer for the second hand; head 14 cm further out and a little larger. Looked at by its maker only.

### Mace
A blessed flanged mace: seven swept wings like the rays of a sun round a caged core of light, gilt collars, a white hide grip polished by prayer.
- Made by: `forge/arms/hammers.py`. In the project: `Assets/WeaponArt/Mace/`, prefab `Assets/Resources/Loadout/MaceModel.prefab`, inventory picture `Assets/Resources/Loadout/MaceIcon.asset`.
- Triangles 24,065 near and 3,712 far, 26 parts, one material (flange, gold, iron, leather, light painted in one 2048 texture, with light), 30 texels a centimetre, 15 x 86 x 15 cm.
- Reviewer: silhouette 8.5, construction 8.5, detail 8, materials 7.5, close to the eye 7.5: **81 of 100**. The pair of eyes is gone, one slim light in the core; flanges still look like lamp glass, and the light vanishes by torchlight.

### PilgrimsScepter
A travelling cleric's rod: walnut banded in brass, swelling to a full grip, topped by an open crown of leaves about a pale stone, a red prayer cord knotted below the hand.
- Made by: `forge/arms/hammers.py`. In the project: `Assets/WeaponArt/PilgrimsScepter/`, prefab `Assets/Resources/Starter/PilgrimsScepterModel.prefab`, inventory picture `Assets/Resources/Starter/PilgrimsScepterIcon.asset`.
- Triangles 20,464 near and 1,347 far, 18 parts, one material (brass, cord, stone, wood painted in one 1024 texture, with light), 23 texels a centimetre, 10 x 84 x 9 cm.
- Reviewer: silhouette 8.5, construction 8.5, detail 8.5, materials 8.5, close to the eye 8: **84 of 100**. Crown and finial solve the fault; one bar still crosses the stone.
- Changed after that mark: shaft thicker where the hand closes; 16 cm longer, crown a little larger. Looked at by its maker only.

### PickBasic
A miner's own tool: bowed iron head with a point and a chisel end, eye wedged onto an ash haft swelling at the foot.
- Made by: `forge/arms/picks.py`. In the project: `Assets/WeaponArt/PickBasic/`, prefab `Assets/Resources/World/Hollowdeep/Tools/PickBasicModel.prefab`, inventory picture `Assets/Resources/World/Hollowdeep/Tools/PickBasicIcon.png`.
- Triangles 12,224 near and 1,459 far, 10 parts, one material (iron, leather, wood painted in one 2048 texture), 35 texels a centimetre, 56 x 94 x 6 cm.
- Reviewer: silhouette 8, construction 8, detail 8, materials 8, close to the eye 8: **80 of 100**. Honest tool.
- Changed after that mark: haft 12 cm longer, so the head is where it hits. Looked at by its maker only.

### PickReinforced
Steel for hard seams: a heavier ridged head with a diamond point, side cheeks, and long brass langets bolted down a walnut haft.
- Made by: `forge/arms/picks.py`. In the project: `Assets/WeaponArt/PickReinforced/`, prefab `Assets/Resources/World/Hollowdeep/Tools/PickReinforcedModel.prefab`, inventory picture `Assets/Resources/World/Hollowdeep/Tools/PickReinforcedIcon.png`.
- Triangles 19,662 near and 2,166 far, 24 parts, one material (brass, leather, steel, wood painted in one 2048 texture), 30 texels a centimetre, 64 x 95 x 11 cm.
- Reviewer: silhouette 8, construction 8.5, detail 8, materials 8, close to the eye 8.5: **82 of 100**. Broad adze blade now sets it apart.

### PickAdvanced
Rare. Hollowsteel hammer and spike clamped about a crystal core that hums when stone is near: the only tool here that breaks deep rock.
- Made by: `forge/arms/picks.py`. In the project: `Assets/WeaponArt/PickAdvanced/`, prefab `Assets/Resources/World/Hollowdeep/Tools/PickAdvancedModel.prefab`, inventory picture `Assets/Resources/World/Hollowdeep/Tools/PickAdvancedIcon.png`.
- Triangles 22,874 near and 2,888 far, 30 parts, one material (bright, crystal, hollow, leather, silver, wood painted in one 2048 texture, with light), 28 texels a centimetre, 49 x 106 x 8 cm.
- Reviewer: silhouette 8.5, construction 8.5, detail 8.5, materials 8.5, close to the eye 8.5: **85 of 100**. Mineral veins replace the circuit lines; fits the world.

### IronSpear
The guild's line spear: a broad leaf head with a strong midrib and two stop-lugs on the socket, riveted to a stout ash pole, iron shoe at the foot.
- Made by: `forge/arms/polearms.py`. In the project: `Assets/WeaponArt/IronSpear/`, prefab `Assets/Resources/Starter/IronSpearModel.prefab`, inventory picture `Assets/Resources/Starter/IronSpearIcon.asset`.
- Triangles 20,733 near and 2,528 far, 16 parts, one material (cord, iron, leather, steel, wood painted in one 2048 texture), 25 texels a centimetre, 18 x 239 x 7 cm.
- Reviewer: silhouette 8, construction 8, detail 8, materials 7.5, close to the eye 8: **79 of 100**. Collar solves the step; maker mark still sits on the rib, lugs still plain.

### IronGlaive
A long single-edged cleaver on a pole: swelling belly, clipped point and a small parrying horn on the back, seated in a crescent guard.
- Made by: `forge/arms/polearms.py`. In the project: `Assets/WeaponArt/IronGlaive/`, prefab `Assets/Resources/Starter/IronGlaiveModel.prefab`, inventory picture `Assets/Resources/Starter/IronGlaiveIcon.asset`.
- Triangles 22,086 near and 2,222 far, 30 parts, one material (cloth, iron, leather, steel, wood painted in one 2048 texture), 26 texels a centimetre, 25 x 241 x 6 cm.
- Reviewer: silhouette 8.5, construction 8.5, detail 8, materials 8, close to the eye 8.5: **83 of 100**. Elegant head, now seen close and holding up.
- Changed after that mark: the edge given a real bevel. Looked at by its maker only.

### IronHalberd
The gate guard's weapon, three tools in one: a slanted axe blade pierced with a cross, a hooked beak to drag riders down, and a long stiff spike.
- Made by: `forge/arms/polearms.py`. In the project: `Assets/WeaponArt/IronHalberd/`, prefab `Assets/Resources/Starter/IronHalberdModel.prefab`, inventory picture `Assets/Resources/Starter/IronHalberdIcon.asset`.
- Triangles 24,613 near and 2,397 far, 34 parts, one material (iron, leather, steel, wood painted in one 2048 texture), 20 texels a centimetre, 72 x 235 x 5 cm.
- Reviewer: silhouette 8.5, construction 7.5, detail 7.5, materials 7, close to the eye 7.5: **76 of 100**. No visible change where it matters: head still flat in clay and white when lit.
- Changed after that mark: wider ground edge, darker rougher steel. Looked at by its maker only.

### Spear
Warden's Spear: a long hollow-ground sword-like head with shoulders swept back into barbs, brass-shod, green leather hand zones and a warden's pennon cord.
- Made by: `forge/arms/polearms.py`. In the project: `Assets/WeaponArt/Spear/`, prefab `Assets/Resources/Loadout/SpearModel.prefab`, inventory picture `Assets/Resources/Loadout/SpearIcon.asset`.
- Triangles 23,630 near and 2,658 far, 22 parts, one material (brass, cloth, iron, leather, steel, wood painted in one 2048 texture), 25 texels a centimetre, 11 x 244 x 6 cm.
- Reviewer: silhouette 8.5, construction 8.5, detail 8, materials 8, close to the eye 8: **83 of 100**. Good head; pale smudge in the middle of the blade.
- Changed after that mark: the lugs given a real bevel. Looked at by its maker only.

### StormSpear
Stormglass Spear: a splinter of storm-struck glass held in a forked steel head like a caught lightning bolt, with bands of the same glass let into the socket.
- Made by: `forge/arms/polearms.py`. In the project: `Assets/WeaponArt/StormSpear/`, prefab `Assets/Resources/Loadout/Conduits/StormSpearModel.prefab`, inventory picture `Assets/Resources/Loadout/Conduits/ConduitStormSpearIcon.asset`.
- Triangles 24,962 near and 2,975 far, 33 parts, one material (dim, glass, iron, leather, silver, steel, wood painted in one 2048 texture, with light), 27 texels a centimetre, 13 x 244 x 5 cm.
- Reviewer: silhouette 8.5, construction 8.5, detail 8.5, materials 7.5, close to the eye 8: **82 of 100**. One clean lightning vein; side blades look see-through.
- Changed after that mark: the side blades given a real bevel. Looked at by its maker only.

### BoneScythe
An exotic reaper: one great rib ground to an edge, bound with sinew into a jaw of black iron, on a crooked charred pole hung with rags and knucklebones.
- Made by: `forge/arms/polearms.py`. In the project: `Assets/WeaponArt/BoneScythe/`, prefab `Assets/Resources/Loadout/Exotic/BoneScytheModel.prefab`, inventory picture `Assets/Resources/Loadout/Exotic/BoneScytheIcon.asset`.
- Triangles 23,689 near and 3,041 far, 30 parts, one material (bone, cloth, iron, knuckle, sinew, wood painted in one 2048 texture), 19 texels a centimetre, 69 x 177 x 9 cm.
- Reviewer: silhouette 9, construction 8.5, detail 8.5, materials 8.5, close to the eye 8.5: **86 of 100**. Grain, stain and nicked edge; head now seen close and good.
- Changed after that mark: handle 2.5 cm longer for the second hand. Looked at by its maker only.

### ShepherdsTrident
Legendary. The three horns of the Walking Chapel, still growing: ridged horn tines barbed like hooks, rooted in a drowned bronze shrine that holds a single sea-lit pearl; barnacles climb the pole.
- Made by: `forge/arms/polearms.py`. In the project: `Assets/WeaponArt/ShepherdsTrident/`, prefab `Assets/Resources/World/Cathedral/Creatures/ShepherdsTridentModel.prefab`, inventory picture `Assets/Resources/World/Cathedral/Creatures/ShepherdsTridentIcon.png`.
- Triangles 21,904 near and 3,180 far, 52 parts, one material (barn, bronze, cord, gold, horn, pearl, wood painted in one 2048 texture, with light), 23 texels a centimetre, 50 x 234 x 8 cm.
- Reviewer: silhouette 9, construction 8.5, detail 8.5, materials 8.5, close to the eye 8.5: **86 of 100**. Strong silhouette, aged bronze and coral.

### WoodenShield
What a new hand is given: seven split boards butted edge to edge, rawhide laced round the rim, a hammered boss over the fist, one long bar behind.
- Made by: `forge/arms/shields.py`. In the project: `Assets/WeaponArt/WoodenShield/`, prefab `Assets/Resources/Starter/WoodenShieldModel.prefab`, inventory picture `Assets/Resources/Starter/WoodenShieldIcon.asset`.
- Triangles 20,076 near and 3,529 far, 89 parts, one material (bar, hide, iron, leather, thong, wood painted in one 2048 texture), 19 texels a centimetre, 55 x 55 x 16 cm.
- Reviewer: silhouette 8.5, construction 9, detail 8.5, materials 8.5, close to the eye 8.5: **87 of 100**. Still one of the best.
- Changed after that mark: grip bar longer and thicker, board further from it so the knuckles clear. Looked at by its maker only.

### Ward
A sworn guard's round shield: domed oak under quartered paint, iron rim and four riveted arms, a peaked boss that has turned a great many blades.
- Made by: `forge/arms/shields.py`. In the project: `Assets/WeaponArt/Ward/`, prefab `Assets/Resources/Loadout/WardModel.prefab`, inventory picture `Assets/Resources/Loadout/WardIcon.asset`.
- Triangles 24,392 near and 4,068 far, 82 parts, one material (brass, iron, leather, pad, steel, strap, wood painted in one 2048 texture), 16 texels a centimetre, 56 x 56 x 20 cm.
- Reviewer: silhouette 8.5, construction 8.5, detail 8.5, materials 8.5, close to the eye 8.5: **85 of 100**. Rings are true circles now; rich and used.
- Changed after that mark: grip bar longer and thicker. Looked at by its maker only.

### Greatshield
A gate that is carried. Five oak beams strapped in black iron, a keel down the middle to split a charge, shod with two spikes so it can be planted and stood behind.
- Made by: `forge/arms/shields.py`. In the project: `Assets/WeaponArt/Greatshield/`, prefab `Assets/Resources/Loadout/Shields/GreatshieldModel.prefab`, inventory picture `Assets/Resources/Loadout/Shields/GreatshieldIcon.asset`.
- Triangles 25,553 near and 4,014 far, 137 parts, one material (iron, leather, pad, strap, stud, wood painted in one 2048 texture), 10 texels a centimetre, 72 x 124 x 16 cm.
- Reviewer: silhouette 8, construction 8.5, detail 8.5, materials 8, close to the eye 8: **82 of 100**. Well built; centre rib still pale from the front.
- Changed after that mark: grip bar longer and thicker, board further from it so the knuckles clear. Looked at by its maker only.

### TowerShield
A curved wall of iron sheet over oak, panelled like a door, with a barred sight at the eyes and a red pale worn down its middle.
- Made by: `forge/arms/shields.py`. In the project: `Assets/WeaponArt/TowerShield/`, prefab `Assets/Resources/Loadout/Shields/TowerShieldModel.prefab`, inventory picture `Assets/Resources/Loadout/Shields/TowerShieldIcon.asset`.
- Triangles 16,789 near and 4,165 far, 121 parts, one material (dark, enamel, face, iron, leather, pad, strap, stud, wood painted in one 2048 texture), 10 texels a centimetre, 56 x 103 x 13 cm.
- Reviewer: silhouette 8.5, construction 8.5, detail 8.5, materials 8.5, close to the eye 8.5: **85 of 100**. Boss has a rim and dirt, seam closed.
- Changed after that mark: grip bar longer and thicker, board further from it so the knuckles clear. Looked at by its maker only.

### MirroredBuckler
Rare. An iron dish faced with one great crystal, ground to twenty-four planes like a rose and silvered from behind. What looks into it is looked back at.
- Made by: `forge/arms/shields.py`. In the project: `Assets/WeaponArt/MirroredBuckler/`, prefab `Assets/Resources/Loadout/Exotic/MirroredBucklerModel.prefab`, inventory picture `Assets/Resources/Loadout/Exotic/MirroredBucklerIcon.asset`.
- Triangles 24,156 near and 3,258 far, 115 parts, one material (back, iron, leather, mirror, silver, stone painted in one 2048 texture, with light), 20 texels a centimetre, 32 x 32 x 10 cm.
- Reviewer: silhouette 8.5, construction 8.5, detail 8.5, materials 8, close to the eye 8: **84 of 100**. Silver facets with fine blue joints; the pool-tile look is gone. Mirror is still a bit cloudy.
- Changed after that mark: grip bar longer and thicker, board further from it so the knuckles clear. Looked at by its maker only.

### ApprenticeStaff
A first staff, cut from the hedge: a forked ash limb with a rough blue stone wedged in the fork and lashed there by an unsure hand.
- Made by: `forge/arms/staves.py`. In the project: `Assets/WeaponArt/ApprenticeStaff/`, prefab `Assets/Resources/Starter/ApprenticeStaffModel.prefab`, inventory picture `Assets/Resources/Starter/ApprenticeStaffIcon.asset`.
- Triangles 24,343 near and 3,210 far, 25 parts, one material (cord, iron, stone, thong, wood painted in one 2048 texture, with light), 29 texels a centimetre, 12 x 194 x 7 cm.
- Reviewer: silhouette 8.5, construction 8.5, detail 8.5, materials 8.5, close to the eye 8.5: **85 of 100**. Clearly better: branches grow out of the split shaft and the stone is lashed in.

### Staff
An academy staff: turned oak whose head is steamed into a crook, with a polished blue stone hung in the curl by an iron claw.
- Made by: `forge/arms/staves.py`. In the project: `Assets/WeaponArt/Staff/`, prefab `Assets/Resources/Loadout/StaffModel.prefab`, inventory picture `Assets/Resources/Loadout/StaffIcon.asset`.
- Triangles 24,937 near and 3,109 far, 24 parts, one material (brass, iron, leather, stone, wood painted in one 2048 texture, with light), 27 texels a centimetre, 13 x 195 x 6 cm.
- Reviewer: silhouette 8.5, construction 8.5, detail 8, materials 8.5, close to the eye 8.5: **84 of 100**. Good crook and stone; odd grain patch at the top of the bend.

### OakheartStaff
A journeyman's staff of seasoned oak: at its head the roots grew closed round a knot of amber heartwood, and brass was bound on where the wood would not hold.
- Made by: `forge/arms/staves.py`. In the project: `Assets/WeaponArt/OakheartStaff/`, prefab `Assets/Resources/Loadout/Conduits/OakheartStaffModel.prefab`, inventory picture `Assets/Resources/Loadout/Conduits/ConduitStaffIcon.asset`.
- Triangles 23,704 near and 3,444 far, 32 parts, one material (bark, brass, heart, leaf, leather, wood painted in one 2048 texture, with light), 21 texels a centimetre, 11 x 194 x 10 cm.
- Reviewer: silhouette 9, construction 8.5, detail 8.5, materials 8.5, close to the eye 9: **86 of 100**. Woven branches round a glowing amber, bronze oak leaves; excellent.

### ArchmageStaff
Rare. An orrery on a staff: three graduated brass rings turning about a violet crystal, small stars riding them, held up by a horned yoke over an inlaid ebony shaft.
- Made by: `forge/arms/staves.py`. In the project: `Assets/WeaponArt/ArchmageStaff/`, prefab `Assets/Resources/Loadout/Conduits/ArchmageStaffModel.prefab`, inventory picture `Assets/Resources/Loadout/Conduits/ConduitArchmageStaffIcon.asset`.
- Triangles 23,101 near and 3,938 far, 46 parts, one material (brass, crystal, grad, silver, stars, velvet, wood painted in one 2048 texture, with light), 22 texels a centimetre, 41 x 224 x 25 cm.
- Reviewer: silhouette 9, construction 8.5, detail 8.5, materials 8, close to the eye 8.5: **85 of 100**. Crystal now has light inside; best staff outline.

### Greatstaff
Ironbound: a beam of bog oak too heavy to lift one-handed, strapped and banded in black iron, crowned by raw sea-green crystal bursting from a four-horned iron crown.
- Made by: `forge/arms/staves.py`. In the project: `Assets/WeaponArt/Greatstaff/`, prefab `Assets/Resources/Loadout/Conduits/GreatstaffModel.prefab`, inventory picture `Assets/Resources/Loadout/Conduits/ConduitGreatstaffIcon.asset`.
- Triangles 24,260 near and 4,087 far, 78 parts, one material (chain, crystal, iron, leather, wood painted in one 2048 texture, with light), 17 texels a centimetre, 17 x 256 x 17 cm.
- Reviewer: silhouette 8.5, construction 8.5, detail 8.5, materials 8, close to the eye 8.5: **84 of 100**. Light rises from the base, facets show, prong feet taper into the ferrule.

### Wand
A twist of ash carved to a spiral above a corded grip, silver-capped, ending in a drop of blue glass drawn out to a point.
- Made by: `forge/arms/staves.py`. In the project: `Assets/WeaponArt/Wand/`, prefab `Assets/Resources/Loadout/Conduits/WandModel.prefab`, inventory picture `Assets/Resources/Loadout/Conduits/ConduitWandIcon.asset`.
- Triangles 22,619 near and 909 far, 13 parts, one material (glass, silver, thread, wood painted in one 1024 texture, with light), 35 texels a centimetre, 4 x 42 x 4 cm.
- Reviewer: silhouette 8, construction 8.5, detail 8, materials 8, close to the eye 8.5: **82 of 100**. Tulip claws give it an identity.
- Changed after that mark: handle longer and thicker, to fill the whole hand. Looked at by its maker only.

### IronShortsword
A close-quarters sword: waisted blade with a stiff middle ridge, and an H-shaped hilt whose two crescents lock the hand in.
- Made by: `forge/arms/swords.py`. In the project: `Assets/WeaponArt/IronShortsword/`, prefab `Assets/Resources/Starter/IronShortswordModel.prefab`, inventory picture `Assets/Resources/Starter/IronShortswordIcon.asset`.
- Triangles 9,060 near and 722 far, 9 parts, one material (iron, steel, wood painted in one 2048 texture), 55 texels a centimetre, 11 x 81 x 4 cm.
- Reviewer: silhouette 8, construction 8.5, detail 8, materials 8, close to the eye 8: **82 of 100**. Grip wood fixed; small corners at the widest part of the leaf.
- Changed after that mark: blade 12 cm longer and wider, handle longer for the little finger. Looked at by its maker only.

### IronBroadsword
Built to hit hard: a wide blade with one broad fuller running nearly to a round point, short heavy guard, and a three-lobed pommel to carry the weight.
- Made by: `forge/arms/swords.py`. In the project: `Assets/WeaponArt/IronBroadsword/`, prefab `Assets/Resources/Starter/IronBroadswordModel.prefab`, inventory picture `Assets/Resources/Starter/IronBroadswordIcon.asset`.
- Triangles 16,182 near and 1,221 far, 11 parts, one material (bright, iron, leather, steel painted in one 2048 texture), 46 texels a centimetre, 12 x 93 x 4 cm.
- Reviewer: silhouette 8.5, construction 8.5, detail 8, materials 8, close to the eye 8: **83 of 100**. Good fuller and tip; hilt not shown close.

### IronLongsword
Reach first: a long, narrow, hollow-ground thrusting blade that never stops tapering, a wide plain cross, and a hand-and-a-half grip swelling at its ring.
- Made by: `forge/arms/swords.py`. In the project: `Assets/WeaponArt/IronLongsword/`, prefab `Assets/Resources/Starter/IronLongswordModel.prefab`, inventory picture `Assets/Resources/Starter/IronLongswordIcon.asset`.
- Triangles 22,214 near and 1,250 far, 9 parts, one material (cord, iron, leather, steel painted in one 2048 texture), 45 texels a centimetre, 25 x 120 x 5 cm.
- Reviewer: silhouette 8, construction 8.5, detail 8, materials 8, close to the eye 8: **82 of 100**. Well made; the blade is plain gray at the end.
- Changed after that mark: handle 2.5 cm longer for the second hand. Looked at by its maker only.

### BastardSword
A knight's sword of better make: triple-fullered blade etched at the root, blued cross with guard rings on both faces, fishtail pommel, oxblood grip bound in brass wire.
- Made by: `forge/arms/swords.py`. In the project: `Assets/WeaponArt/BastardSword/`, prefab `Assets/Resources/Loadout/BastardSwordModel.prefab`, inventory picture `Assets/Resources/Loadout/BastardSwordIcon.asset`.
- Triangles 22,519 near and 3,614 far, 17 parts, one material (brass, iron, leather, steel painted in one 2048 texture), 36 texels a centimetre, 25 x 130 x 9 cm.
- Reviewer: silhouette 8.5, construction 8.5, detail 8, materials 8.5, close to the eye 8: **84 of 100**. Good blued guard and wired grip.

### IronRapier
All point: a stiff needle of a blade behind a swept cage of forged bars that wraps the fingers, wire-bound grip, long pommel to bring the balance back to the hand.
- Made by: `forge/arms/swords.py`. In the project: `Assets/WeaponArt/IronRapier/`, prefab `Assets/Resources/Starter/IronRapierModel.prefab`, inventory picture `Assets/Resources/Starter/IronRapierIcon.asset`.
- Triangles 24,322 near and 2,748 far, 18 parts, one material (iron, leather, steel, wire painted in one 2048 texture), 52 texels a centimetre, 21 x 119 x 7 cm.
- Reviewer: silhouette 9, construction 8.5, detail 8.5, materials 8, close to the eye 8: **84 of 100**. Strong hilt and fine blade.
- Changed after that mark: hand guard wider and grip longer, clear of the knuckles in steel gloves too. Looked at by its maker only.

### IronSabre
A rider's sabre: long shallow curve, broad fuller under a thick back, stirrup guard sweeping into a knuckle bow, ribbed grip under a backstrap.
- Made by: `forge/arms/swords.py`. In the project: `Assets/WeaponArt/IronSabre/`, prefab `Assets/Resources/Starter/IronSabreModel.prefab`, inventory picture `Assets/Resources/Starter/IronSabreIcon.asset`.
- Triangles 10,601 near and 1,111 far, 16 parts, one material (brass, iron, leather, steel painted in one 2048 texture), 51 texels a centimetre, 12 x 97 x 3 cm.
- Reviewer: silhouette 8.5, construction 8.5, detail 8, materials 8, close to the eye 8: **83 of 100**. Clean closed point.
- Changed after that mark: hand guard wider and grip longer, clear of the knuckles. Looked at by its maker only.
- Note: Under 1 in 100 of its texture area is shared by two small faces.

### IronScimitar
Deep curve for the draw cut: slim forte, blade that swells at the last third before its point, drooping cross with long tongues, hooked grip of dark horn.
- Made by: `forge/arms/swords.py`. In the project: `Assets/WeaponArt/IronScimitar/`, prefab `Assets/Resources/Starter/IronScimitarModel.prefab`, inventory picture `Assets/Resources/Starter/IronScimitarIcon.asset`.
- Triangles 8,375 near and 903 far, 20 parts, one material (brass, horn, iron, steel painted in one 2048 texture), 43 texels a centimetre, 15 x 87 x 4 cm.
- Reviewer: silhouette 8.5, construction 8, detail 7.5, materials 7, close to the eye 7.5: **78 of 100**. Good curve; upper blade has no visible edge and slight corners in the outline.

### IronKatana
A clean, exact cutter: ridged blade with a tempered edge line and a squared point, pierced iron disc guard, long grip in ray skin under a crossed braid.
- Made by: `forge/arms/swords.py`. In the project: `Assets/WeaponArt/IronKatana/`, prefab `Assets/Resources/Starter/IronKatanaModel.prefab`, inventory picture `Assets/Resources/Starter/IronKatanaIcon.asset`.
- Triangles 11,862 near and 3,275 far, 14 parts, one material (copper, iron, silk, skin, steel painted in one 2048 texture), 42 texels a centimetre, 8 x 102 x 7 cm.
- Reviewer: silhouette 8.5, construction 8.5, detail 8, materials 8, close to the eye 8: **83 of 100**. Good temper line and tip; hilt not shown close.
- Changed after that mark: handle 4 cm longer for the second hand. Looked at by its maker only.

### Wayfarer
The guild's own sword, given to those who come back: brass-inlaid road running up the blade, lantern-hook cross, blue grip, and a small caged lantern for a pommel.
- Made by: `forge/arms/swords.py`. In the project: `Assets/WeaponArt/Wayfarer/`, prefab `Assets/Resources/Loadout/Wayfarer.prefab`, inventory picture `Assets/Resources/Loadout/WayfarerIcon.asset`.
- Triangles 18,079 near and 2,176 far, 19 parts, one material (brass, iron, leather, light, steel, wire painted in one 2048 texture, with light), 41 texels a centimetre, 21 x 108 x 5 cm.
- Reviewer: silhouette 8.5, construction 8.5, detail 8.5, materials 8, close to the eye 8.5: **84 of 100**. Lantern pommel reads as lit glass; blade plain.
- Changed after that mark: handle 2.5 cm longer for the second hand. Looked at by its maker only.

### Emberbrand
A blade that was quenched before the fire left it: scorched steel split by an ember seam, brazier-horn cross curling toward the point, a live coal gripped in the pommel.
- Made by: `forge/arms/swords.py`. In the project: `Assets/WeaponArt/Emberbrand/`, prefab `Assets/Resources/Loadout/Conduits/EmberbrandModel.prefab`, inventory picture `Assets/Resources/Loadout/Conduits/ConduitEmberbrandIcon.asset`.
- Triangles 19,061 near and 2,343 far, 23 parts, one material (blade, coal, copper, iron, leather painted in one 2048 texture, with light), 45 texels a centimetre, 23 x 88 x 5 cm.
- Reviewer: silhouette 9, construction 8.5, detail 8.5, materials 8.5, close to the eye 9: **86 of 100**. The ember idea finally carries the sword; best blade in the set.

## Making them again
`python3 make.py line out Name` draws one, `ship.py Name` writes it into the project, `check.py Name` reads it back, `review.py Name` draws the judging strip, `icons.py Name` the bag's picture, `fp.py ship Name` the first-person fist weapons. Previews need mitsuba; the models need only numpy, scipy, opencv and embreex.
