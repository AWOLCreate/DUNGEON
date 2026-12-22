# DUNGEON | Manual playtest guide

Written 2026-12-15 for the first manual playtest after Phase X. Single player only (multiplayer is on hold).

## Starting the game

- **Build:** `C:\Users\Titan\Documents\Dungeon\Art\PhaseX\Test\Dungeon.exe` is the one build to play: a Windows development build made from master (`8105f43`) at 6:42 AM Central on 2026-12-16. Older builds under `.IXWork` and `.XWork` are out of date; do not play them. Its smoke run passed 16 of 16 with 0 errors. It opens on the title screen (Continue, New Game, Settings, Quit). It does not include anything merged after that commit, which leaves out every real recording from 2026-12-16 onward, the heartbeat and the new Audio settings rows. Rebuild from current master before the boss and sound checklist below.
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
| Guard (a guard timed on the hit is a perfect guard; with a shield worn, the shield is raised) | Right mouse (rebindable) |
| Bow: aim (narrows the view; aimed arrows fly true). A bow cannot guard | Right mouse (rebindable) |
| Bow: draw arrow (hold to pull, longer for a harder shot; release to loose) | Left mouse (rebindable) |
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
   - The Iron Colossus in the Eternal Foundry: break its armour, and watch it go dark at half health and start again.
5. **The Drowned Cathedral** (after its import, see Part 4 below): a sea that comes and goes, statues that only stand still while you look at them, and a crab with a chapel on its back.
6. **Several nights in one expedition:** sleep, and the dungeon grows overnight without being regenerated. Depleted seams stay depleted.
7. **Abilities:**
   - 50 abilities in ten disciplines, bought at the guild or found as Skill Shards.
   - Mastery grows with real use.
   - Equipment sets give bonuses when you wear several pieces.
8. **Difficulty and modifiers:** the **[** and **]** keys at the expedition table, plus signed expedition modifiers.

## Please note while playing

- **Sound:** no one has listened to the audio in a build yet. Since 2026-12-16 many cues are real recordings (the Sonniss GDC 2026 bundle and Kenney's RPG Audio): wolves, weapon swings and hits, the Brute, Scavengers, Crystalbacks, Burrowers, Deepcrawlers, Sentinels, the mimic, the Iron Colossus, the citadel's bell and portcullis, the mine works, punches, traps, footsteps on wood, stone and dirt, doors, cloth and the camp fire. Since 2026-12-19 the heartbeat comes from MOSS-SoundEffect. Everything else (menu sounds, most ambience, some Colossus cues) is still generated in code. The full list is in `Art/Sound/LICENSES.md`. Use the sound part of the checklist below; too quiet, too loud, wrong or missing are all useful findings.
- **By eye:** nothing has been watched live yet, including how the Sovereign fight reads (item 139), how hands and fists look in first person, and whether lighting moods differ by place and hour.
- **Anything a test cannot catch:** getting stuck on geometry, a ladder or lift that goes nowhere, a creature that sees through walls, or a reward paid twice.

## Boss and sound checklist

Written 2026-12-21. These are the things no automated test can judge: every boss fight and every sound so far has been checked by scripts only. One session with each boss is enough. Write an answer after each question. Anything marked **wrong** or **missing** becomes its own item in the build queue.

**Before you start**

- [ ] A test build rebuilt from current master (the 2026-12-16 build above has none of the new recordings).
- [ ] Your save copied somewhere safe, if you want to keep it as it is.
- [ ] Settings, Audio: every level at its default (**Reset audio levels**), on headphones or speakers you know well.

### Part 1: the Last Sovereign (Kista)

Reach the throne hall at the end of a Kista expedition. In a development build, the **Boss** page of the F5 console can help you get there. Walking into the hall wakes him and seals it.

- [ ] **The wake-up:** walk in and stand still. Does the chain jumping, and the claw going still, tell you it has heard you? Can you still back out? Does your next step waking it feel fair? ______
- [ ] **First half, he carries the hammer:** does he read as old, heavy and lame? Can you see each blow coming from his body (the knee giving way, the head grinding back, the boot hanging)? ______
- [ ] **Under the arms:** does stepping in close, by his left boot, feel like a real answer to the big blows, and do the rake and the stomp stop you living there? ______
- [ ] **Guard or dodge:** he glows with a thin crimson rim for blows you cannot guard. Easy to tell from the ones you can? ______
- [ ] **Armour:** when you hit a plate, can you tell it is cracking and breaking off? ______
- [ ] **The restart (half health):** he dies, the hall goes quiet, and the furnace lights. Did you think he was dead? Is it clear you cannot hurt him, and that he cannot hurt you, while it lasts? ______
- [ ] **Second half, the hammer carries him:** does he look dragged by the jet instead of flying? Is the snap of the shutters enough warning to dodge the Rush? ______
- [ ] **Spent:** after each string he vents with the furnace open. Is that long enough to get blows in or use a bandage? ______
- [ ] **Pillars:** can you make him ram one, and does the opening feel like a reward? ______
- [ ] **The Last Shift (under a quarter health):** three knocks, then three burns. Did you notice the knocks? ______
- [ ] **Finishing him:** when his posture breaks, is the finishing blow offered, and does it look right on something this big? ______
- [ ] **Breakage:** any freezes, stutters, clipping through pillars or walkways, or him standing about doing nothing? ______
- [ ] **Result:** did you win, after how many tries, and roughly how long was each fight? Could you carve it afterwards? ______

### Part 3: sound

Mark each line **fine**, **too loud**, **too quiet**, **wrong** (it does not fit what made it) or **missing** (nothing plays), with a word on what you heard.

| Area | What to listen for | Fine / loud / quiet / wrong / missing |
|---|---|---|
| Footsteps | Wood, stone and dirt underfoot; sprinting, crouching, landing | |
| Swords and daggers | Swing, heavy swing, hit | |
| Axes and mauls | Swing, heavy swing, hit | |
| Fists | Punches and palm strikes landing | |
| Guard and parry | Steel on steel, on wood, on fists; a perfect guard | |
| Your own hurt and death | Taking a hit, low health, the heartbeat, dying | |
| Wolves | Alert, bite, hurt, death | |
| Brute | Alert, idle, hurt, death | |
| Scavengers | Alert, idle, hurt, death | |
| Mimic | Opening, chomp, lash, death | |
| Last Sovereign | Footsteps, armour, warnings, phase change | |
| Crystalbacks | Calls, crystals breaking | |
| Burrowers | Calls, digging | |
| Deepcrawlers | The hiss before the drop, calls | |
| Sentinels | Waking, calls, hits on iron | |
| Iron Colossus | Limp and hammer scrape, plates breaking, the silence before the restart, shutters snapping, the jet, foundry rumble | |
| Drowned Cathedral: Vigil Saint | Breathing behind the stone when you stand close; candle lit, guttering, going out; the knocks from inside and the break | |
| Drowned Cathedral: the Immured | Steps on all fours, calls, blows, the thrown halo, hissing in water | |
| Drowned Cathedral: other creatures | Penitents singing, eel in the water, Relicback's vessel, Votive's sting | |
| Drowned Cathedral: Walking Chapel and Sea Bishop | Legs, bell, the molt, trident, waves, both pieces of music | |
| Drowned Cathedral: water | The bells before the flood, the flood itself, wheels, wading | |
| Traps | Tripwires, false floors, spikes; in the Cathedral the floodgate, toll wire, undertow, censer and window | |
| Mine works | Pickaxe, levers, lifts, minecarts, collapses | |
| Doors and items | Doors, picking up, dropping, opening the pack, equipping | |
| Kista bells and gate | The toll, the distant bell, the portcullis | |
| Menus | Hover, select, buy, sell, contract sealed, warnings | |
| Ambience: camp | The camp air and the fire | |
| Ambience: guild | | |
| Ambience: Kista | | |
| Ambience: Hollowdeep | | |
| Ambience: Drowned Cathedral | | |

### Part 4: the Drowned Cathedral

Its models, clips and sounds have to be imported once before it can be played: in the Unity editor, **Dungeon > Drowned Cathedral > Import everything**, then make the test build. Start the build with `-destination cathedral`, or choose it at the expedition table (guild rank C; F6 ignores the rank in a development build). `Art/Cathedral/README.md` says how each thing is meant to work: read it after your first visit, so that the first questions below stay honest.

- [ ] **The tide:** do the bells under the water tell you in time that it is coming in? Is wading slow enough to matter without being a chore? ______
- [ ] **The saint that walks:** did you work out by yourself that it moves when nobody looks? Did you ever see it move, or hear it? ______
- [ ] **Being caught:** it strikes after standing behind you unseen for about four seconds. Fair, too soon, too late? ______
- [ ] **The candle:** did you find out that a candle lit at its feet holds it? Did you have one when you needed it? Are two minutes right, and did you hear it gutter? ______
- [ ] **The break:** when it is struck, does it look like something getting out, and not like the statue changing? Are six seconds too long? ______
- [ ] **The Immured:** can you see each blow coming? In motion, do the hair, the cloth and the glow of the cracks look right? ______
- [ ] **Statues that are only statues:** did they make you nervous? Is it right that nothing tells them apart from the one that walks? ______
- [ ] **The other four:** did you learn to let the Penitents by, to open a wheel on an eel, to break the vessel off a Relicback, to keep a Votive away from the water? ______
- [ ] **Traps:** which of the five caught you without a sign you could have seen? ______
- [ ] **The Walking Chapel:** is it clear what its legs and its bell are for, and when to come in close? ______
- [ ] **The molt (half health):** does it read as somebody climbing out of the shell? Too long, too short? ______
- [ ] **The Sea Bishop:** can you tell his waves from his thrusts in time, and did you use the two wheels? ______
- [ ] **Breakage:** anything stuck, clipping or floating? Does it stutter when several statues break at once, or when the hall floods? ______
- [ ] **Result:** how far did you get, what killed you, and roughly how long was each boss fight? ______

**Anything else you noticed:** ______

Known limitations and open items are listed in `Art/PhaseX/PHASE_X_FINAL_REPORT.md`.
