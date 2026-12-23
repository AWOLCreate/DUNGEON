# The Drowned Cathedral (destination 3)

Order 2, guild rank C, difficulty 3 to 5 (PHASE_X_SPECIFICATION.md, sections 9 and 10). It goes on the expedition table by
itself once its kit and its creatures have been imported (`PhaseXWorld.CathedralCharted` keeps it off if set to false).

It was made without the editor and then brought into Unity on 2026-12-22 against current master: import, plans, growth over 40
dungeons, tide, creatures, traps, the whole boss fight, boss bar, way home, save and resume and shadows all have a trial that
passes in batch mode (see "What running it changed"). Nobody has played it by hand yet: pace, damage and sound are for ears and hands.

## First run

1. Dungeon > Drowned Cathedral > **Import everything**. It reports every check as `CATHEDRAL PASS` or `CATHEDRAL FAIL`.
2. Dungeon > Drowned Cathedral > **Check plans** (60 expeditions, no Play Mode).
3. **Check in play** (rooms, tide, sluices), **Try the boss**, **Try the creatures and traps**. Each enters Play Mode, runs by
   itself and leaves again; the last two save pictures.
4. **Walk on next Play**, open DungeonScene, press Play. A development build takes `-destination cathedral`. The developer pages
   (DevPages) wake the boss, take it to the molt and turn a wheel.
5. Then `PLAYTEST.md`, Part 4: what only somebody who plays it can judge.

From the command line (`-batchmode -executeMethod`): `CathedralBestiary.Everything` for step 1, `CathedralCheck.Plan` for step 2,
`CathedralCheck.Run` and `CathedralTrial.All` for step 3, and `CathedralSeaTrial.Run` for the gates, floating reliquaries, bells, rare creatures and set.

## How it plays

The sea fills the cut floors about four times a day. The day opens on the ebb; bells ring under the water about 20 seconds
before each flood; the flood stands for a little under two minutes and falls. Deep water soaks whoever stands in it (Wet: it
puts out fire and conducts lightning), slows players and creatures to as little as 55% of their pace, washes out blood
marks, and holds the lid of a drowned chest shut. Each wet room has a sluice wheel on dry floor that lets that one room
down, loudly. The dry floor always joins the doors, except in the Causeway, where one door stands across the water.
Past the first rooms the passages have a skin of water over their floors: it slows nobody, but feet sound in it and it keeps
no blood trail. Coloured light falls into the halls from every stained window (`VolumetricShafts`, kind 4).

**What the tide opens and shuts** (`CathedralWays.cs`). Some passages have a sea gate: one kind stands open only at the ebb, the
other only at the flood, and a float in the gauge beside each shows how near it is. Only passages that close a loop get one, so with
every gate shut every room can still be walked to. Reliquaries built like boats lie chained on the bottom at the ebb and float up to
the edge with the flood. As the sea climbs a low surge runs in over each basin near the player; walls it has left stay dark and dry
slowly, and light off the water moves over the stone (`Shaders/TideLight`, needs the depth texture, so not on the mobile renderer).

**The bells** (`ChoirBells.cs`). In the Fallen Belfry, a hand on the shrine makes the four bells sound a phrase. Ring it back in
order and the shrine opens: it always holds a piece of the Tidewarden set. A wrong bell puts the lamps out and is heard far off.

**The Tidewarden set** (`EquipmentSets.cs`): water slows you 60% less (2), a perfect guard rings, drenches and shakes whatever is
near (3), 15% more damage to anything wet (4). From the cathedral's reliquaries, caches, belfry and bishop, or cast at the guild
forge from bronze, rose glass and pearl, which also make two works for other gear.

In a co-op party the sea stays at the ebb, there are no sluices, sea gates, floating reliquaries or bells and none of the five traps, and no events: the day clock and
fixtures are not shared between machines yet (the same limit as DungeonFixtures). The boss's own water is shared.

## Rooms

All new: none is a Kista room form or a Hollowdeep module, and Kista's stair gallery is never generated here.

| Region (bands) | Type | Floor | Deepest | Kept by (light / middling / heavy) |
|---|---|---|---|---|
| The Tide Steps (0-1) | Tide Porch (entrance) | tide pools in the four corners | 0.7 m | nobody |
| | Font Court | four small stepped basins, a font in each | 0.35 m | votives / penitents |
| | Tidal Crossing | two causeways cross; water in the quarters | 0.7 m | Relicback / eel / eel and votive |
| | Island Shrine | an island in a moat, two narrow bridges | 0.7 m | votives / eel and Relicbacks |
| | Bellfall | a round crater where the bell came down | 1.05 m | Relicbacks / eel and saint |
| | Drowned Library | ranks of book stacks with lanes | dry | Relicbacks / saint and Relicback |
| The Sunken Nave (2-4) | Sunken Nave | the whole nave under water, dry aisles behind piers | 1.4 m | votives / eels and votive |
| | Choir Stalls | two banks of stalls climbing from a middle aisle | dry | penitents |
| | Chapter House | eight sides, eight piers, a round pool | 1.05 m | Relicback / penitents / eel and saint |
| | Causeway | flooded floor, a dry quay down one side | 1.4 m | votive / eel / eels |
| | Glass Maze | leaded screens; the way winds between them | dry | votive / saint / saint and votive |
| | Runnels | two channels the length of the hall | 0.7 m | Relicback / eel / penitents and eel |
| The Reliquary Deep (5) | Moat Hall | a deep moat under all four walls | 1.4 m | Relicbacks / eel / eel and saint |
| | Spiral Vault | down round two squares to a chest | 1.4 m | Relicback / saint / saint and eel |
| | Tomb Rows | long tomb walls, narrow walks | dry | Relicbacks / saint |
| | Pillar Cistern | a forest of piers standing in water | 0.7 m | votives / eel / eels and votive |
| | Flooded Crypt | stone tombs on plinths standing out of the water | 0.7 m | see `CathedralDens.cs` |
| | Fallen Belfry | what came down with the tower: four hanging bells and a sealed shrine about a crater | 0.7 m | |
| | Organ Hall | ranks of organs with channels between them | 0.7 m | |
| | Rose Chapel | a round window over six petals of water | 0.7 m | |
| | (also Chapter House and Causeway) | | | |
| Boss only | Procession, High Altar | the way in, lined with statues; a sunken basin with eight piers | 0.7 m | the boss |

An expedition has about 30 creatures on its first day and 60 by the third, all five kinds in nearly every one.

## Creatures

| | What it does | Where it is weak |
|---|---|---|
| Votive | Drifts at the height of a face, comes to light, stings. Over water the sting runs through the whole basin; so does the last of it. | One blow. Burst it over an eel. |
| Relicback | A hermit crab in a sacred vessel. Takes what is left lying, passes for treasure when somebody comes near, shuts itself in when hurt. | Break the vessel off it. Bare, it climbs into the next thing of value it finds. |
| Drowned Penitent | Walks in file with a candle and wants nothing of anybody. Block one, run at one or strike one and all of them turn. Sings at the flood. | Let them by. Incense quiets them. Kill the first and the rest are lost for a while. |
| Sluice Eel | Has the pools while the sea is in and is gone at the ebb. Under the surface there is only its wake. Never leaves the water. | Song keeps it down. Open the sluice on it and it lies on the bare floor. |
| Vigil Saint | A statue for as long as anybody looks at it. Unseen it comes after you, without a sound, through any door and any water, and does not give up. | A candle lit at its feet holds it for two minutes. Never strike it. |
| The Immured | What is inside the saint, once somebody has struck it. On all fours, faster than a walk, and it does not care who is looking. | Its opened breast, whenever it stands up to strike. |

Two of them are rare (`CreatureVariants.cs`): **the Precentor** walks at the head of the penitents under a crown of candles; roused it
calls the whole file in, and when it falls they break. **The Drowned Elder** is an eel half as long again, and its torn sail shows
over the water before it does.

They answer each other: see the head of `CathedralCreatures.cs`.

### The Vigil Saint and what is in it

They are two creatures, one the gaoler of the other.

1. **The statue.** Nobody ever sees it move. While any living player has it on their screen it stands; looked away from, it walks, 3.8 to 5.4 m/s and
   silent, and stands in another way each time it is seen again: praying far off, pointing nearer, reaching nearer still. Two follow at once at most. If it
   stands behind somebody unseen for 4.4 seconds it strikes once and is a statue again for five. It wades at 72% of its pace, and it stays out of the High
   Altar. With an ear to the stone one can hear it breathe; a statue that is only a statue is silent.
2. **Getting away from it.** Hold the use key before it with a Penitent's candle in the pack (1.5 s): the candle keeps watch for you. It burns 120 s and is
   heard to gutter for the last 15; water at its foot puts it out sooner. Candles come off the iron stands (three on each, in the entrance hall and on the way
   to the boss) or from dead Penitents. Walking away does not shake it off, and neither does water.
3. **Striking it.** The first blow opens the cage, and there is no way back: it puts both arms round its own breast, something pounds from within, an arm comes
   out between its hands, everything above the waist flies apart, and the rest breaks as the thing climbs out over the front. About six seconds.
4. **The Immured** (260 health) rakes, rends, pounces from six paces and throws its own halo, which comes back. It hears further than it sees.

Numbers: `VigilSaint` and `SaintCandle` in the inspector of `VigilSaint.prefab`; the Immured's blows in `Creatures/moves.json`.

### Statues to set down

`Assets/Resources/World/Cathedral/Statues` (made by the import): `SaintBlessing`, `SaintPraying`, `SaintPointing`, `SaintReaching`, `SaintHushing`,
`SaintClutching`, `SaintHeadless`, `SaintOpened` (broken from inside, and empty), `SaintRubble`, `SaintColossus` (4.7 m) and `SaintHaloProp`. Drag any of them into
a scene. The whole ones and the headless one take three blows and then come down in about eighty pieces, loudly enough for everything within 70 m to come and look;
they take a candle too, so that nothing tells a player which saint is which. `CathedralRooms.cs` sets some of them down in every kind of room but the High Altar.

## Boss

**The Walking Chapel** sleeps in the basin before the High Altar and wakes when somebody walks in: eight blows of its own, legs
that break, a bell that can be knocked off its back, a charge that ends badly against a pier. At half its life comes **the
Molt**, a fourteen-second scene in seven shots (it can be skipped): the shell opens and **the Sea Bishop** climbs out of it
and draws his trident from its brow. Eight blows of his own; he owns the water, and two wheels let it out from under him. Two
rare variants, *undrained* and *gilded*. He leaves the Drowned Mitre and a Black Pearl always, and about one time in three
the Shepherd's Trident, a polearm.

What they leave is worth something at home too: eel skin counts as hide, a Relicback's claw as bone, a penitent's candle and a
votive's thread as soft parts at the guild's workbench (`Professions.Groups`).

Numbers to tune first: `Great()` in `CathedralBestiary.cs` (3000 health for both bodies together), `Creatures/moves.json` (every
blow: import the creatures again after changing it, and make the clip again if a time changes).

## Traps and events

Floodgate, toll wire, undertow, swinging censer, strained window: nine to twenty in a three-day expedition
(`CathedralSnares.cs` places them; what each one shows and how to undo it is at the head of its file). Two events of its own:
the sluice that fails, and the procession that goes from hall to hall (`DungeonEventsCathedral.cs`).

## Files

- `Assets/Scripts/CathedralRooms.cs` the room types as data; `CathedralBuilder.cs` raises them; `CathedralTide.cs` the tide, sluices and wading.
- `CathedralDens.cs` who keeps which room; `CathedralCreatures.cs` anatomy and what they are to each other; `Votive.cs`, `Relicback.cs`, `Penitent.cs`, `SluiceEel.cs`, `VigilSaint.cs` (the statue that walks), `SaintFigure.cs` (its figures, faces and pieces), `SaintCandle.cs`, `Immured.cs`, `MarbleStatue.cs` (the ones that only stand).
- `SeaBishop*.cs` the boss (the frame, the hall, the Chapel, the Molt, the Rite, the music); `TideSway.cs` everything that hangs and swings; `SeaFoam.cs` water in the air.
- `CathedralSnares.cs`, `TrapDirectorCathedral.cs`, `Floodgate.cs`, `TollWire.cs`, `Undertow.cs`, `SwingingCenser.cs`, `Shatterglass.cs` the traps.
- `WorldMood.cs` holds its four moods (narthex, nave, crypt, altar); `KistaAcoustics.cs` its reverberation.
- `BuildPerf` (`Dungeon.exe -perf <folder>`, a development build) tours it at the ebb and at the flood once it is on the table; `DestinationShot -destination cathedral` takes pictures of its halls; `CathedralPreview.png` is one of them.
- `Assets/Editor/CathedralBuild.cs` kit import; `CathedralBestiary.cs` creatures, spoils and charting; `CathedralSaints.cs` the saint, the Immured and the statues; `CathedralCheck.cs` and `CathedralTrial.cs` the trials.
- `CathedralWays.cs` gates, floating reliquaries and the surge; `ChoirBells.cs` the belfry's riddle; `CathedralSeaTrial.Run` tries and photographs all of it.
- `more.py` makes the second kit (`Additions.fbx`): what the tide works, the belfry, the round window, what the two rare creatures wear, and the chest, Mimic's lock and rune stone that every destination uses.
- Here: `palette.json`, `textures.py`, `kit.py` make the kit; `preview.py` its pictures; `rooms.json` the plans it draws.
- `Creatures/`: `maker.py`, `anatomy.py`, `robed.py` and one folder to each creature (`build.py` the body, `acts.py` the clips); `toengine.py` writes the FBX and reads it back; `see.py` shows any clip; `spoils.py` the spoils; `views.py` the inspection every model has to pass (clay, wire, outline, plain light, torchlight). `DELIVERY.md` reports on the saint, the Immured and the statues. The bodies of the Sea Bishop, the Penitent, the saint and the Immured start from MakeHuman's base mesh, which is CC0.
- `Sound/`: `cues.py` every effect, `music.py` the two pieces of music and the air of the place. All of it is worked out from arithmetic; There are no recordings. `soften.py` takes the edge off the sharpest of them (run it once after `cues.py`). Nobody has listened to it yet: it was checked by measurement and by its spectrograms.

## Known limits

1. Nobody has played it by hand. Numbers for damage, health and pace are a first guess from the other two destinations.
2. The tide, sluices, traps and events are not shared across a co-op party.
3. Only the saint, the Immured and the statues have levels of detail (three each). The Sea Bishop has 96,000 triangles, the crab 58,000, the others 9,000 to 32,000.
4. The saint's files are large: 47 MB of figures and pieces, 19 MB of prop pieces, 48 MB for the Immured. A hall with several statues broken at once is the first thing to profile.

## What running it changed

- Growth: the inner stair of the Spiral Vault was so narrow that the walkable floor broke at some angles, and Unity gave up on very long ways through a third-day dungeon. Both took the night's rooms back. The stair is 2 m wide now, and each room is tried from the room it joins (`KistaWorld.cs`, for every destination).
- The Immured had lost its fire: a component that is saved into a prefab needs a file of its own name (`LavaGlow.cs`). It breaks out with whole health.
- The Relicback hides at 13 m, further than it can see; at 9 it had always noticed you first.
- Spray, mist and drips take their light from what is near (`Shaders/SeaMist`); the trapped window glows less and has splinters under it; the back of the Penitent's hood is closed.
- New trials: `CathedralTrial.Growth -seeds N`, `BossBarCheck.Run -boss bishop`, `FiveFixesCheck.Run -fix way -boss bishop`, `ShadowCheck.Run -place cathedral`, `BossResumeCheck.Quit -destination cathedral`.
- The statue's stone keeps its `_EMISSION` keyword only with a glow just above black and the RealtimeEmissive flag (`CathedralSaints.Cold`); without them Unity strips it and the cracks stay dark as it breaks.
- Open: in 1 of 7 late runs of `CathedralTrial.Beasts` a Relicback killed after moving house left no cup within 3 m. Not reproduced since the check prints why.
