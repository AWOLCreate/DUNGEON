# The effect book

Base: `b09acffb` (2026-12-22). Looks only: no damage, save, collision or random roll was changed.

**530 effects**: Ambience 50, Dungeon 76, Character 86, Enemy 83, Weapon 87, Magic 148. All of them are listed in `EFFECTS.md`, and each is played by something in the game.

## Where they come from
| Area | What has an effect of its own | Played by |
|---|---|---|
| Magic | every ability as it is cast; what lands on a foe; what lasts; six missiles in flight; a cast that fails or is broken | `FxCast` |
| Weapon | edge, point and weight on eight materials; ground and walls; weak points, glances, clashes, blocks, broken guards; charging, drawing, a weapon breaking; arrows; a finish for each of 19 weapon families | `FxArms` |
| Enemy | 13 creatures: seeing you, the blow let go, the death; footfalls; bodies left lying; six variants; howl, rage, stagger, carving, dens | `FxBeast` |
| Character | running and landing on eight grounds; slides; 14 statuses taking hold and lasting; six reactions; dodge, hurt, mended, winded, breath in the cold; six rarities picked up; skills, mastery, promotion | `FxBody` |
| Dungeon | 18 traps going off, made safe or smashed; crates, barrels, urns, jars; doors, levers, chests, caches; shrines; ten ores; torches; lava, lifts, carts, engines; cave-ins and events; forge and shop | `FxWorks` |
| Ambience | drips that land, falling dust and sand, leaves, moths, spores, glyphs, sparks: by place, and by day or night | `FxAir`, from the book |

To see them in the game: a development build or the editor, F5 to the page EFFECTS, `[` and `]` to choose, Enter to play. `DevPagesCheck` now expects five pages.

## What was found
| Where | What it drew | Now |
|---|---|---|
| `HuntCue.Burst`, about 100 call sites (hits, dust, blood, stone, magic) | the same small flat squares, only the colour differed | `Fx.Cue` reads the colour as a material: stone, steel, wood, blood, sparks, magic |
| Every spell shell (`SpellVisual`) | tints went to HDR shader properties without conversion, so all spells came out pale (fire 1/.45/.15 drew as 248/184/112) | converted to linear and lifted for the bloom |
| `SpellVisual`, opacity | `_Opacity` set by an effect was overwritten each frame | kept on its layer |
| Fireball | opaque cream dome, flat white tail | fire, soot, embers, torn tail, cooling scorch |
| Frost nova | large white triangles across the view | ice spikes, shards, frost on the floor |
| Lightning and beams | one straight white bar | forking bolts; drains and lifts are swaying threads |
| Braziers, title, guild hall | stretched spheres | baked flame film, embers, smoke |
| Campfire | a still cone | a burning fire |
| Torch | round dots | flame |
| Flame vent, gas, spores, smoulder, falling grit | untextured squares | jet, lit billows, grains |
| Weapon trail | a thin line at the tip | a sheet along the real swing of the blade |
| Hit flash | the whole creature flat red for .12 s | a flush that fades in three steps |
| The air | dust only inside light shafts | dust, ash, embers, mist, fireflies by region |

## Creatures (`FxBeast.cs`)
It only watches `MonsterBrain`. `MonsterBrain.Start` attaches it and `Steps` reports each footfall; no rule of the fight changed.

| Creature | While it hunts | Its blows | Its end |
|---|---|---|---|
| Scavenger | lit eyes, breath at a run | arc of the club | blood |
| Hound | lit eyes, breath, drool, claw sparks | claw arc, spit | blood |
| Brute | lit eyes, steaming breath; enraged: red eyes, flames | arc, dust, broken floor | stone dust |
| Skeleton | green fire in the skull, soul motes | blade arc | falls to bones, the soul leaves |
| Knight | violet fire in the helm, cold mist | blade arc, sparks | armour and bones scatter, souls |
| Spider, Brood Mother | red eyes, dripping venom | spit | green ichor |
| Gloom Bat | bright eyes, wing gusts | spit | dust of the wings |
| Crystalback | bright eyes, falling shards | crystal spikes and glowing cracks on Quake | crystal bursts twice |
| Burrower | crumbling earth | claw arc | erupts and sinks in earth; blood |
| Sentinel | embers and smoke from the vent | sparks and hot cracks | wakes in steam; smokes when it falls |
| Deepcrawler | lit lamps, drips | dust where it drops | amber ichor |
| Mimic | lit eyes, drool | tongue arc | splinters |

Fairness rules it keeps: a creature that hides, sleeps, stalks or lies in wait shows nothing. Nothing is drawn over a wind-up. An arc that is crimson is a blow no guard stops, as `UnblockableGlow` already says. Eyes now tell the player that a creature is hunting: this is new information, so judge it in play.

## Files
- `Assets/Scripts/Fx.cs` plays effects; `FxFire`, `FxMagic`, `FxBlade`, `FxMarks`, `FxAir`, `FxBeast`, `FxCast`, `FxArms`, `FxBody`, `FxWorks` use it; `FxGallery` is the developer page.
- `Assets/Resources/Fx/FxBook.json` holds the effects. Edit `recipes.py` (the first 66 and the tools) or `areas.py` (the rest) and run `recipes.py`; do not edit the JSON.
- `bake.c`, `pack.py`, `bits.py` and `signs.py` make the six sheets.
- Layers with the same settings share one particle system: at most 337, made when first needed and switched off three seconds after they empty.
- Play one from code: `Fx.Play("burst_fire", point, colour)`.

## Safe to turn off
The Effects switch turns all of it off. The Lighting setting thins it. If the shader or the book is missing, every caller draws what it drew before.

## Checked, and not checked
- Checked: all game scripts type-check against Unity 6000.4.1f1's own libraries with no new errors. URP and other package types were stand-ins. Shaders compile outside Unity against a stand-in for the URP headers, and run in the browser preview.
- Checked: a script confirms that every effect is asked for by the game's code and that nothing asks for one that is missing.
- NOT checked: Unity has not opened this. No in-game capture, frame time or regression trial has been run. Do those first: LightCheck, CastCheck, RigCheck, CombatLabCheck, then a build. For creatures also EnemyCombatAudit, GuardWarningCheck, EcologyCheck and AmbushCheck. Then TrapVariantCheck, InjuryCheck, DevPagesCheck and the PhaseIX status trials.

## Left alone on purpose
- Loot has no new glint: in this game a glint marks Golden Bait.
- No camera shake, and no effect over an enemy's wind-up.
- The Iron Colossus and Last Sovereign keep their own new fire.
