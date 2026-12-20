# DUNGEON UI | Decisions

Dated, newest last. Each entry: what was decided, why, where it lives, what is still open.

## 2026-12-20 | Graphic language (guild seal)
- Palette, exactly as the brief: Ink #10121C, Bone #FFF0CF, Lapis #1555F5, Sun #FFCC12, Silver #C4CCDC, Malachite #51E2A0, Ember #FF8966. Two derived wells for slot floors: Well #1D2233, WellHot #2B3350 (`UiGuild.cs`). No pale wash over ink: in a linear frame a 4% bone wash reads as mud (seen in the first render, corrected).
- Roles: Sun = focus and selection only (pennant, corners). Lapis = heading slash, equipped mark, active tab rule. Ember = refusal, disposal, worn/broken, always with a glyph or words. Malachite = gain. Silver = secondary text and edges.
- Shapes: field with cut corners (9-slice), lance rule, painted pennant behind the focused row (one focus at a time; it glides between rows), four cut corner brackets for a selected slot (never a full box), filled bone keycaps with ink letters, split diamond for grade.
- Routine menus are two compact fields at the screen edges with the middle open; no full-screen dim, no blur, no camera or light change.

## 2026-12-20 | Shared code
- `Assets/Scripts/UiGuild.cs`: swatches, unscaled presentation clock (`Now`, freezable for trials), `ReducedMotion` (reads `GameSettings.ReducedMotion`), easing and `Glide`, unit scale (`Unit(w,h,needs)` = screen height / 1080 times the existing text-size setting, capped at screen width / needs so both fields always fit), drawing with two backends (IMGUI in play; GL quads into a render texture for batch-mode trial renders), lettering, pointer, `Click` (press and release on the same control).
- `Assets/Scripts/UiGuildParts.cs`: Field, Rule, Heading, Label, Pennant, Corners, Stamp, Action row, Tab, Stepper, Meter (with after-preview and marks), IconSlot (+ state flags), Price, Change, Compare, Key, ScrollCue, Pager, Tooltip, Notice, Confirm.
- Only Field, Rule, Heading, Label, Pennant, Corners, Stamp, Action, Meter, IconSlot, Price, Key, Pager, Tooltip and Notice have been seen on screen (in the pack). Tab, Stepper, Change, Compare, ScrollCue and Confirm are written and compile but are UNSEEN: treat them as drafts until the first surface that uses them is captured.
- Player quirks found by capture and handled in `UiGuild.Text` (IMGUI path only): a label's colour arrives linearised in the player (ember went blood red, bone yellow) while `GUI.color` tints do not, so label colours are passed in gamma; a label sits about 0.15 of its size higher than hand-laid glyphs, so it is brought down. Three-slice strokes lap one pixel to avoid a hairline under rotation.

## 2026-12-20 | Art
- Authored marks: `Art/UI/guild_marks.py`, run with Blender's bundled Python (`blender.exe -b --python Art/UI/guild_marks.py -- Assets/Resources/UI/Guild [-sheet out.png]`). 44 white-on-clear PNG masks in `Assets/Resources/UI/Guild/`, tinted in code. After adding a mark run `UiCheck.ImportArt` in the Unity copy and copy the new `.meta` files back (settings live in the .meta: uncompressed, no mips, clamp, alpha is transparency).
- Items without a picture of their own (or with an entirely clear one) show a glyph for where they are worn or held (`gear_head/chest/hands/legs/feet/trinket`, `icon_main`, `icon_off`); only a thing with no catalogue entry shows the blank lozenge (`icon_unknown`) and its name. Never a first letter, never a question mark.
- Weak marks to redraw when next in the generator: `mark_worn`, `mark_broken` (read as generic shards at 20 px), `icon_pack` (frill is crown-like).

## 2026-12-20 | Lettering (OPEN, needs the lead/owner)
- The project carries only TextMesh Pro sample faces. The guild lettering currently asks the operating system for "Palatino Linotype", then "Book Antiqua", "Georgia", "Times New Roman" (`Font.CreateDynamicFontFromOSFont`), nothing is bundled and nothing was downloaded. On this machine the player shows a Palatino-like serif.
- Risk: another machine falls back to a different face and metrics. A bundled, licensed serif (and a display face for the DUNGEON wordmark) needs the owner's go-ahead before the title (A01). Until then the wordmark plan is: carved capitals drawn as authored shapes in `guild_marks.py` (stair-cut counter in the D and the O), not a font.

## 2026-12-20 | Motion and sound
- Open 160 ms (fade from 40% plus a 14-unit slide from each owner edge, usable on the first frame), close 110 ms fade (input already released), focus glide 90 ms, press squeeze 70 ms, equip stamp 220 ms. Reduced motion (Settings > Accessibility > "Reduced interface motion", `GameSettings.ReducedMotion`, default off, included in Restore defaults): movement arrives at once, fades keep a third of their time.
- Sound hooks reuse existing cues through `AudioCuePlayer.UI`: PackOpen, PackClose, Select, Hover (quiet), Denied. No new audio assets.

## 2026-12-20 | Evidence method
- IMGUI and uGUI are not drawn in the editor's batch mode. Real captures come from a development player with its own company/product name ("DungeonUI"/"DungeonUiShots", so the person's save folder is never opened), built by `UiCheck.Build` and started only through `Art/Super/screen2.ps1` (muted, windowed, monitor 2) with `-uishots <folder> -uiScript baseline|inventory`. Driver: `Assets/Scripts/UiShots*.cs` (inert without the flag and outside development builds).
- The same fixed pose for before and after: Kista seed 3, hour 13, staircase way p1 step 4/9, yaw 248, pitch -8, Knight preset. The Knight's Ward shield fills much of that view; it is the real first-person kit, kept so before and after match.
- `UiCheck.Inventory` (batch, play mode) asserts logic and also paints the pack over the player's camera into PNGs through the GL backend. Those are design-iteration renders ("offscreen" in Evidence), not proof of the IMGUI path.
- Pointer proof in the player: made IMGUI events (MouseDown/Drag/Up) delivered inside a real OnGUI pass with the pointer staged; the person's mouse is never moved. This proves the panel's press/drag/release code, not the operating system's delivery of a physical click.

## 2026-12-20 | Integration agreements
- `InventoryPanel` keeps its public surface (`IsOpen`, `Toggle()`, `Close()`) and the literal strings other trials read from its source ("Expedition pack", "EQUIPMENT", "Draw / sheathe", "Two hands"). `Inventory.cs` is untouched: the panel only calls it and mirrors its refusal conditions in words (`WhyNotEquip/Split/Drop`), checked against the Inventory over 60+ attempts by the trial.
- `GameSettings.cs`: one property, one Accessibility row, one key in ResetAll. Nothing else.
- Legacy `HudTheme` skin is still used by every other IMGUI view; it is replaced view by view, not globally.
