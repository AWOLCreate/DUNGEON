# Game over cutaway: 2D art direction (concepts for pick)

Where it plays: between leaving the guild with the quota unpaid and the 3D guillotine stage (GameOver.cs), then again at the drop, replacing the plain cut to black. The 3D stage stays as it is; the 2D frames bracket it.

## Shared timing (all three directions)
| Beat | Length | What happens | Cut in / out |
|---|---|---|---|
| 0. Freeze | 0.3 s | Gameplay frame freezes, desaturates, HUD drops | hard cut in from play |
| 1. 2D frame one | 1.6 s | The "why" (ledger / walk out / card dealt) | slow push-in, 3% scale |
| 2. 2D frame two | 1.4 s | The "who" (rope / headsman / card turns) | quick wipe or edge-on flip |
| 3. 3D stage | existing FadeIn 1.2 s + Hold 3.6 s | blades raised, quota caption | 2D frame opens into the 3D render (no black) |
| 4. Drop cut | 0.15 s | the 2D slash/shutter/split frame lands at the cut line, before any blade nears a player | replaces the hard cut to black |
| 5. Game over | as now | title, quota line, Enter | slash/shutter resolves into the screen |
Total added: about 3.5 s. Skip rules stay as now (Enter after first full watch).

## A · Guild Ledger
Ink-and-parchment woodcut. Palette: parchment #E8D6B2, iron-gall ink #10121C, wax red #961618, bone #FFF0CF. Hatching at 30°, no gradients except paper vignette. Sound: quill scratch, wax stamp thud.

## B · Ember Silhouette
Cut-paper layers (3 to 4 depth planes, slight parallax) in the stage's own torch orange #E86E28 to night #0E1426. Slanted comic gutters in pure black. Strongest link to the 3D scene's lighting.

## C · The Unpaid card
Gold-leaf tarot card in the guild UI's lapis #1555F5 and sun #FFCC12, bone text. Card flip is the bridge into 3D: it turns edge-on and the 3D stage is behind it. At the drop, the card is sliced in two.

## D · Arcana Cut-in (Persona 3 Reload inspired)
Borrowed principles only, all art and words our own: a two-tone base (deep lapis #06103E to guild lapis #1555F5) with bone #FFF0CF and one hot accent (red #D61E2E); huge slanted heavy italic type, repeated as an outlined wall; a diagonal letterbox band for the eye cut-in; hard split panels with a coloured seam; the 3D frame duotoned in lapis and shattered into glass shards at the cut line; motion is snappy (each panel slams in over 4 to 6 frames with a slight overshoot, holds still, then cuts hard; no slow fades).
Beats: 1. eye cut-in band over "QUOTA UNPAID" wall, "400g OWED" slams in. 2. split: guillotine vs the headsman, "BY ORDER OF THE GUILD". 3. 3D stage plays, duotoned; at the cut line it shatters and the GAME OVER band slams in.

## Build notes (after pick)
- Frames are flat layered PNGs (2560x1440, separate planes for parallax), drawn in OnGUI over the stage like the current fade.
- No new exe build until the weapons worker is done.
- Concept files: A1..C3.png and concepts-board.png in this folder; copies on the PC in Art/GameOverCutaway.
