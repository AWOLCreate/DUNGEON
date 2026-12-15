# Dynamic lighting (WorldMood, LightLife)

Photographs from the game's own player camera, taken by `-executeMethod MoodCheck.Run -moodScene camp|kista|hollowdeep`
in the test mirror (KB270, KB272, KB274). Perf.txt is the standalone 1080p build with the system on (KB275).

- **Outside** (camp, the road and caravan at each dungeon, the guild yard) follows the hour. The sun crosses the sky
  from east to west. Dawn is rose, midday is clear, the afternoon is golden, dusk is red and orange, twilight is violet,
  and the moon lights the night in pale blue. Camp keeps the hour the party came home at, and F4 in a development build
  moves it on an hour.
- **Kista**: the gate and outer halls are open to the sky and keep part of the hour's light. The buried halls are dusty
  ochre, the crimson deep is red and close, and the abyss and throne are cold and dark blue.
- **Hollowdeep** follows the region table in `../HollowdeepMood.md`. The works are amber, the crystal hollows blue,
  the foundry furnace red, the dig below pale and very dark, and the Eternal Foundry white-hot. Ember lanterns take
  their region's colour.
- **Living light**: flames flicker unevenly and now and then gutter, lava heaves slowly, crystals shimmer and magic
  pulses. White and pale lights stay steady.
- Each place has fog, ambient light from sky, horizon and ground, and a colour grade: bloom, exposure, saturation,
  contrast, tint and vignette. Settings, Graphics, **Atmosphere effects** turns the grade off. Fog and light stay.
- Underground, ambient light stays within the range creatures see by (CreatureSenses).

Not shown: the guild (its batch scene has no player view), and Kista's gate, buried, abyss and throne moods. A
first-day Kista has no rooms in those depth bands. All of them are set in code, and the trial checks them when present.

Frame rate with all of it on (1920x1080, RX 9070 XT): camp 595 fps, Kista tour 366, Hollowdeep tour 360. The
lowest 99th-percentile frame anywhere is 16.7 ms, in camp. No errors.

## Agent 3's Hollowdeep review, rerun with the system on (LightingReview.Run, KB279)

Sheets are in `Review/`. Before, the four regions differed by under .04 in brightness and barely at all in colour.

| Region | Brightness | Mean colour (r,g,b) |
|---|---|---|
| Works | .20 | .26,.18,.15 (warm amber) |
| Crystal Hollows | .14-.18 | .12,.17,.20 (blue) |
| Foundry | .15-.16 | .23,.14,.12 (furnace red) |
| Excavation Below | .17 | .18,.17,.17 (colourless, cold) |
