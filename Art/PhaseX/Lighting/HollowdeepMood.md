# Hollowdeep lighting review and mood table (Phase X spec 167)

Tool: `Assets/Editor/LightingReview.cs` (`-executeMethod LightingReview.Run`). It builds a Hollowdeep, grows it until
every region has rooms, stands the player in two rooms per region and photographs each both ways at eye height.
Sheets: `works.png`, `hollows.png`, `foundry.png`, `below.png` (after) and `*_before.png` (before). Brightness is mean
luminance of the frame (0 to 1).

## What the review found (before)

| Region | Brightness | Mean colour (r,g,b) | What lights it |
|---|---|---|---|
| Works | .18 | .21,.18,.17 | 6-10 ember lanterns |
| Crystal Hollows | .15-.16 | .16,.15,.16 | 5-12 ember lanterns, crystal glow only in Cavern/CrystalSeam rooms |
| Foundry | .15 | .18,.15,.15 | 8 ember lanterns, furnace glow only beside furnaces |
| Excavation Below | .14-.16 | .16,.15,.16 | 3-4 ember lanterns |

1. Every region is lit the same way: the same warm ember lanterns (KistaArchitecture `Fire`, colour from
   `biome.flames[hue]`), the same Trilight ambient (sky .12,.17,.24) and the same two directional lights
   (Warm Key .55, Cool Fill .16). The four regions differ by under .04 in brightness and barely at all in colour.
2. Each region has a `light` colour in `HollowdeepBiome.asset`, but no code reads it.
3. Fog is off everywhere (`RenderSettings.fog` false).
4. Nothing moves: lanterns and glows are steady.
5. The PC renderer is Forward+, so 10-14 lights in one room are fine.

## What I changed (my files only)

`HollowdeepDressing.cs`: every Hollowdeep room now carries two lights of its region's own colour, high and wide
(works amber, hollows crystal blue, foundry furnace red, below cold white). The works read warmer (red .21 to .28),
the foundry redder (.19 to .23), the hollows cooler (blue now above red). It is a start; the ambient, lanterns and
fog decide most of the picture, and those belong to the lighting system.

## Mood table for the lighting system

| Region | Feel | Key light | Ambient (sky / equator / ground) | Fog | Lanterns | Movement |
|---|---|---|---|---|---|---|
| Works | worked, warm, safe-ish | amber 1,.69,.29 | .16,.13,.10 / .10,.08,.06 / .04,.03,.02 | dust, colour .22,.17,.12, density .02 | amber, as now | slow lantern flicker (5%) |
| Crystal Hollows | vibrant, cold wonder | crystal blue .32,.78,1 | .08,.16,.24 / .05,.10,.16 / .02,.04,.06 | blue haze, .10,.18,.26, density .015 | tint toward cyan .55,.85,1 | crystals pulse slowly (8 s, 15%) |
| Buried Foundry | hot, oppressive | ember red 1,.48,.11 | .20,.08,.04 / .12,.05,.02 / .05,.02,.01 | smoke, .20,.10,.06, density .03 | deep orange 1,.45,.12 | furnace flicker (fast, 20%) |
| Excavation Below | ominous, ancient | cold white .91,.96,1 at low strength | .05,.06,.08 / .03,.03,.05 / .01,.01,.02 | dark, .04,.05,.07, density .045 | few, pale 1,.94,.82 | rare stutter of the work lights |
| Boss (Eternal Foundry) | white-hot climax | amber-white 1,.86,.62 | .22,.10,.05 | heat haze .25,.12,.06, density .02 | as Foundry | furnace breathes with the Colossus |

Hooks the system needs:
- Region of a room: `KistaWorld.Live.plan.rooms[i].region`, room transforms `KistaWorld.Rooms`, region data
  `biome.regions[].light` (`DepthRegion.light`).
- Lantern tint per region: `KistaArchitecture.Fire` picks `biome.flames[hue]`; using the room's region `light` there
  (or a lerp) gives each region its own lanterns.
- My region lights and crystal/furnace glows are `Glow` objects with `NearLight` in `HollowdeepDressing`; a flicker or
  pulse component can be added to them by name.
