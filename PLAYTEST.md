# DUNGEON | Manual playtest guide

Written 2026-12-15 for the first manual playtest after Phase X. Single player only (multiplayer is on hold).

## Starting the game

- **Build:** `C:\Users\Titan\Documents\Dungeon\Art\PhaseX\Test\Dungeon.exe` is the one build to play: a Windows development build made from master (`8105f43`) at 6:42 AM Central on 2026-12-16. Older builds under `.IXWork` and `.XWork` are out of date; do not play them. Its smoke run passed 16 of 16 with 0 errors. It opens on the title screen (Continue, New Game, Settings, Quit). It does not include anything merged after that commit.
  - The release build is `Art\PhaseX\Release\Dungeon.exe`: DUNGEON by Xero Studios, V0.1.0, without developer keys. It keeps its save under `Xero Studios\DUNGEON` and copies your existing save and settings there on its first launch, leaving the old ones as a backup.
  - To go straight to Hollowdeep without earning guild rank D first, start it from a shortcut or a terminal with `-destination hollowdeep`. You can also press **F6** at the expedition table, which works in development builds only.
- **Editor:** open the project in Unity 6000.4.1f1, open `Assets/Scenes/CampScene.unity` and press Play.
- **Saves:** progress saves itself to `dungeon.save`. The build keeps it in `%USERPROFILE%\AppData\LocalLow\DefaultCompany\Dungeon\Saves` and the editor keeps it in `Library\DungeonSaves`. To start from scratch, close the game and move that file aside. Settings are kept separately, per machine.

## Controls

The full list is in game under **K**, then the Controls tab. Every key marked *rebindable* can be changed there: click its button, then press the new key (a mouse button other than the left works too; Esc cancels). A key that another control already uses swaps with it, and a key held by attack, Escape, the menus below or the developer shortcuts is refused, so no key ever does two jobs. Changes are kept between sessions, work in camp, the guild and the dungeons, and **Reset all controls** brings back the layout below. The on-screen hints (Hold E, F Pick Up and the first-steps lines) follow your keys.

| Action | Key |
|---|---|
| Move / look | W A S D (each rebindable) / mouse |
| Sprint | Left Shift (rebindable) |
| Crouch (slides if you are sprinting) | Left Ctrl (rebindable) |
| Jump | Space (rebindable) |
| Attack (hold to charge) | Left mouse. Move the mouse as you swing to choose the direction |
| Guard (a guard timed on the hit is a perfect guard) | Right mouse (rebindable) |
| Dodge | Left Alt (rebindable) |
| Feint (during a wind-up) | Q (rebindable) |
| Draw / sheathe weapon | Q (rebindable) |
| Finishing strike | X (rebindable) |
| Abilities | 1 2 3 4 (rebindable) |
| Pick up | F (rebindable) |
| Use, carve, mine, open (hold for doors) | E (rebindable) |
| Drop last item | G (rebindable) |
| Inventory | I (rebindable) |
| Skills & Magic, character, controls | K (rebindable) |
| Expedition journal (recap, bestiary, archive, contracts, caravan) | J |
| Appearance mirror (at the mirror in camp) | O |
| Settings (graphics, audio, sensitivity, accessibility) | Escape |
| Third-person camera toggle | V |

**Feint and draw / sheathe.** By default both are on Q: a press during a strike's wind-up feints, any other press draws or sheathes. A late press (the strike has already committed, is recovering, you are reeling, or you were hit in the last half second) does nothing, so a mistimed feint never leaves you empty-handed. To split them, use **Give feint its own key** on the Controls tab (a side mouse button works well; the middle button is the thrust); Q is then draw and sheathe only. **Feint back on Q** joins them again.

**Development keys** (development build only):

| Key | What it does |
|---|---|
| F5 | Developer console pages (Combat, Dungeon, Boss, Hollowdeep, Creatures, Progression). Use **[** and **]** to choose an action and **Enter** to run it |
| F4 | Advance the clock one hour |
| F6 | At the expedition table: ignore rank requirements |
| F7 | Combat debug view |
| F8 | Switch enemies off and on |
| F11 | Generation debug overlay |
| Ctrl+1 / 2 / 3 | Jump to camp / dungeon / guild |
| N | Advance a day |

## Worth trying

1. **Camp:** walk the stations, try the appearance mirror (O), buy a camp facility, and fit a caravan upgrade (in the journal, J). Second and third caravan levels need minerals.
2. **Guild:** take a contract from the board, sell loot, check your reputation and rank, use the forge, and choose a destination at the table.
3. **Kista:** a full expedition through traps, carving, the threat director and the Last Sovereign. Its variants are Cursed, Broken and Ascended.
4. **Hollowdeep:**
   - Ladders, lifts and minecarts.
   - Mining copper, iron, azure, deepstone and hollowsteel with a pickaxe, then using the ore at the forge and caravan.
   - Collapses and machinery puzzles.
   - Creatures: Crystalbacks, Burrowers, Sentinels and Deepcrawlers, which hunt by vibration, so try sneaking.
   - The Iron Colossus in the Eternal Foundry: break its armour, and watch the Furnace Breach phase.
5. **Several nights in one expedition:** sleep, and the dungeon grows overnight without being regenerated. Depleted seams stay depleted.
6. **Abilities:**
   - 50 abilities in ten disciplines, bought at the guild or found as Skill Shards.
   - Mastery grows with real use.
   - Equipment sets give bonuses when you wear several pieces.
7. **Difficulty and modifiers:** the **[** and **]** keys at the expedition table, plus signed expedition modifiers.

## Please note while playing

- **Sound:** no one has listened to the audio yet. Every cue is synthesised and has only been confirmed to load. Too quiet, too loud or muffled sounds are useful findings.
- **By eye:** nothing has been watched live yet, including how the Sovereign fight reads (item 139), how hands and fists look in first person, and whether lighting moods differ by place and hour.
- **Anything a test cannot catch:** getting stuck on geometry, a ladder or lift that goes nowhere, a creature that sees through walls, or a reward paid twice.

Known limitations and open items are listed in `Art/PhaseX/PHASE_X_FINAL_REPORT.md`.
