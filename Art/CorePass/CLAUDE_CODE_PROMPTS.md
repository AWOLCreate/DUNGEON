# DUNGEON: small camp, small guild, three stops each

Six prompts for Claude Code. Run them in order, one at a time. Prompt 1 holds the rules for all of them.
Unzip this package into the Unity project root first. It only adds files. **It replaces the earlier
DUNGEON_Core_Locations.zip and its five prompts: do not use those.**

Checked: every model was re-imported and measured, viewed with back faces hidden, and laid out at the positions in
LAYOUT.json with no overlaps. Not checked: nothing has been opened in Unity. Code names come from GitHub branch
`claude/project-thread-2urcu2` (21 Dec) and `master`. The local project may be newer, so confirm each name first.

---

## Prompt 1: rules, import and baseline

```text
You are rebuilding DUNGEON's camp and guild as two small places with three stops each. A package of models, icons and
layouts is unzipped in the project root. Read first:
- Art/CorePass/CLAUDE_CODE_PROMPTS.md (the whole job, six prompts)
- Art/CorePass/LAYOUT.json (every position, in world metres and Unity degrees)
- Art/CorePass/CORE_MANIFEST.json (every model: size, materials, origin notes)
- Art/CorePass/Review/*.png (the target look)
- Documentation/UI/BRIEF.md

THE DESIGN
Three themes, the same in both places. Each stop is one click, then a short menu, then the styled screen that exists today.
| Theme   | Guild                                                             | Camp                                          |
| Company | Guildmaster's counter: turn in, contracts, market, supplies, caravan | Map table: destination, ready, guild, charts, build |
| Gear    | The Smith: buy, repair, forge, craft                              | The caravan: pack, storage, dyes              |
| You     | The Mystic: abilities, attributes, body                           | The campfire: kit, skills, attributes, look   |

RULES FOR ALL SIX PROMPTS
1. Start from the newest local state. If another agent is still working (third dungeon, character customization), stop and
   tell me. Do not run beside it.
2. Commit a checkpoint, then work on branch feature/three-stops. Never reset, stash or discard anyone's work.
3. One code path for every action. The new menus CALL the existing methods. They never copy prices, rewards, turn-in, travel
   or save logic. No reward, purchase or turn-in may be able to happen twice.
4. Host and guest rules, save keys, network messages and prices stay as they are.
5. If a Core model is missing, build the old primitive so the game still runs.
6. Strip colliders from every model (ColliderStrip.StripAll) and add only the box colliders you need.
7. Never tint or edit a shared material asset. Use an instance.
8. Run Unity through the project's usual mirror and runner, never on the main project folder. Note claimed files in
   Dungeon-claims.md.
9. Report only checks you actually ran. After each prompt show me its results line and screenshots from the player's eye.

THIS PROMPT
a. In Assets/Editor/ArtPassBuild.cs add "Core" to Sets and run ArtPassBuild.Make. Every material already exists, so there
   must be no "has no material" warning.
b. Import Assets/Resources/UI/Guide/*.png like Assets/Resources/UI/Guild/seal.png, but with mipmaps, trilinear, clamp.
   They are white on clear and tinted in code.
c. Write Assets/Editor/CoreModelsCheck.cs in the style of the other checks. For each manifest entry: it loads, its bounds
   match within 2 cm, every material is a project material, it has no collider.
   This also proves the axes. z in the manifest is z in Unity. Art/ArtPass/kit.py mirrors z on import and core.py corrects
   that in its own copy. Do not "fix" kit.py, the camp already uses its models. If bounds come back mirrored, tell me.
d. Baseline before any scene change: run CampHubCheck, CampWorksCheck, CaravanCheck, GuildCheck, ForgeCheck, ContractCheck,
   ProfessionCheck, SkillsCheck, FirstStepsCheck, EconomyCheck, SaveCheck, UiCheck and TitleCheck. Write down what already fails.
Commit.
```

---

## Prompt 2: the stop menu

```text
Follow the rules in prompt 1. Build the front menu before moving anything, so it can be tested on the current maps.

1. HubStop: a component on a box collider with a list of options. PlayerAttack.Attack recognises it the way it does
   CampStation. Looking at it shows the normal prompt: "Click  The Smith" and one short line under it.
2. HubMenu: one small panel, drawn only with UiGuild and GuildSheet so it matches the other screens. It sits on the
   least useful side of the screen and leaves the stop in view (BRIEF: same place, same view, no new camera). It has the
   stop's name, then up to six rows: icon, name, one short line of live information (price, count, days left).
   Mouse, keyboard and gamepad all work. A locked row stays visible and says what unlocks it. A row that needs the host
   says so to guests.
3. Choosing a row opens the existing screen. Closing that screen returns to the stop's menu; Escape there leaves. Only one
   menu may hold CombatController.MenuOpen at a time, and the cursor must always be restored. Walking away, being hurt,
   dying or changing scene closes everything cleanly.
4. The menu is local. Several players can use one stop at once, each with their own.
5. Keep every shortcut key that works today (K, I, J, O and the rest).

OPTIONS AND WHAT THEY CALL (confirm each name in the local code)
GUILDMASTER'S COUNTER, in two groups
  This contract
    Turn in loot          the existing SellButton.Press path. Show items on the floor, value and what is still owed
    Contracts             ContractPanel.Open
    Market deals          TryPurchaseGuildStation("broker")
  Upgrades
    Supplies              TryPurchaseGuildStation for "quartermaster" and "provisioner", as two rows
    Caravan               ExpeditionJournal.Show(4)
THE SMITH
    Buy gear              GearShopPanel.Open
    Repair                TryPurchaseGuildStation(RunManager.Smith)
    Forge                 ForgePanel.Open
    Craft                 WorkbenchPanel
    Appraise              the ThiefPanel appraiser page, when there is something unknown to identify
THE MYSTIC
    Abilities and attributes   SkillsPanel.OpenAtMerchant. Trading must still work only here, at the guild
    Body                  TryPurchaseGuildStation("surgeon")
    Look                  AppearanceMirror.Live.Open
MAP TABLE
    Choose a dungeon      ExpeditionTable.Open. Its Confirm is still what departs
    Ready up              CampHub.Muster (only in a party)
    Go to the guild       RunManager.GoToGuild, with today's day 1 rule and its reason shown on the row
    Build at camp         ExpeditionJournal.Show(5), page Build. Building is allowed only at camp, so it lives here
    Charts and trophies   ExpeditionJournal.Show(5), pages Maps and Trophies
CAMPFIRE
    Starting kit          SkillsPanel.OpenAt(0). Gone once kit and gear are chosen
    Skills                SkillsPanel.OpenAt(0)
    Attributes            SkillsPanel.OpenAt(1)
    Look                  AppearanceMirror.Live.Open. If character customization has replaced it, open that instead
CARAVAN
    Pack and gear         InventoryPanel.Toggle
    Storage               ExpeditionJournal.Show(5), page Warehouse
    Dyes                  ExpeditionJournal.Show(5), page Workshop
Add a small way to open the journal at a given Camp page (campPage is private today).

HOW TO KEEP ONE CODE PATH: keep the old station objects as services. Their components stay in the scene as children of the
new stop, with renderers off and colliders off, and the menu calls them. Do not delete the classes; many checks find them.

Write HubMenuCheck.cs: each option opens the right screen; closing goes back; the cursor and MenuOpen are always freed;
locked rows explain themselves; a double click buys once; guest rules hold; Escape never gets stuck. Commit.
```

---

## Prompt 3: the small guild

```text
Follow the rules in prompt 1. Positions are in LAYOUT.json under "guild". The room is 12 x 10 m inside, 3.6 m high.

1. Replace the hall that GuildHall.cs raises with GuildShop at its layout position. Leave out the old hall's seat, saints,
   bunks, second map table and fire cups. Box colliders for the four walls with a 3 m gap at the door, and a flat floor at
   y 0 (the old Plane's collider can stay, renderer off).
2. Move GuildCaravan as a whole by "caravan_prefab_offset". Its cargo is saved relative to the zone, so it must come
   with it. Dress it as prompt 5 item 1 describes, or do that part now and reuse it there.
   Around the wagon: Palisade pieces and invisible barriers per "yard", so nobody walks off. Use the camp's ground material.
3. The player starts at "player_start", looking into the room. In a party, spread players so nobody lands in a wall.
4. SellZone: move and scale it per the layout, hide its renderer, show TurnInFloor. KistaApproach.Planks dresses the old
   disc as a rug; keep that hidden. TEST that a full caravan haul for four players fits and counts. If it does not, make the
   floor and the zone bigger together, up to 4 x 2.9 m, and tell me.
5. SellButton: keep it working where the layout puts it, on the counter's front, renderer off. Clicking the desk there turns
   in at once, as now. The rest of the counter opens the menu.
6. GuildCounter, SmithSet and MysticSet with one HubStop each. Colliders: the counter's desk, the hearth, the anvil, the bench,
   the round table and the Mystic's posts. The old stations move under their stop as services (prompt 2).
7. The three figures. Each is one mesh, so give life with transforms only: breathing (scale y 1.0 to 1.012 over 3.5 s), a slow
   sway, and a turn of up to 25 degrees toward the nearest player within 4 m. The Smith strikes the anvil now and then with
   the existing metal sound, quietly. ReducedMotion: no sway. No collider beyond a thin capsule. They do not speak yet.
8. Quota chest. QuotaCoins sits at (0, .14, 0) in the chest; scale y = lerp(.05, 1, paid), where
   paid = clamp01(RunManager.CurrentQuotaValue / quotaTarget). QuotaMarker slides on the post at x 1.12 from y .35 to 2.05.
   Above 100% the marker stays at the top and the coins go to 1.12. After a turn-in animate both over 1.2 s with the coin
   sound, only once the turn-in has really been accepted. Hide loose coins when the heap is under .1.
9. Guillotine and GuillotineBlade outside by the door. Scenery only: no prompt, no blood, the blade never falls. On the
   last day with the quota unpaid, the rope creaks once when the party arrives. Leave the game over scene alone.
10. Light: ShopLamp at the three layout positions, each with a warm point light (range 7, no shadows), a flickering orange light
   in the hearth, a small cool one at the crystal ball. Dim the sun indoors as GuildHall does now. Check it by day and night.

Run GuildCheck, ForgeCheck, ContractCheck, ProfessionCheck, EconomyCheck and HubMenuCheck. Update a check only where it
asserts an old position. Then a full turn-in with two players: paid once, contracts credited once, everyone sees the chest
fill. Frame time at the door against the baseline. Screenshots matching the Review images. Commit.
```

---

## Prompt 4: the small camp

```text
Follow the rules in prompt 1. Positions are in LAYOUT.json under "camp". The camp is 14 x 6 m inside.

1. CampHub: shrink Centre and Extent to the layout, rebuild the palisade with the existing Palisade model per "fence", and keep
   four solid barriers. PenGate stands in the north side, CampGate is the whole east side. Scenery only: CampGate never opens.
2. Remove the three tents, the Lectern, the Muster Board, the Quartermaster chest and the Muster Bell as places. Their
   CampStation components stay as services under the stops.
3. Map table: ExpeditionTable.Place puts the table beside the player today. Give it the fixed layout position. CampBoard stands
   behind it; write the party roll on its slate (left panel) with the TextMesh the old bell board used. HubStop on the table.
4. Campfire: move CampHub.Fire to the layout, use the existing Campfire and Flame, and four LogSeat1. HubStop on the fire.
   GuildTravel films the return to camp toward CampHub.Fire; reframe it so the player, fire and wagon are in shot and
   nothing blocks the lens. If the wagon's cover does, hide CaravanCanopy for that camera only.
5. Caravan stop: CaravanStores beside the wagon's steps, with the HubStop.
6. Facilities: CampWorks.Show no longer builds coloured boxes on a 14 m ring. A bought facility shows its Up... model at the
   layout position. The warehouse shows one stack per level. For level 2 of medical and training, hang a small red pennant on
   the piece. Building one makes it appear at once with the existing fitting sound. Pieces must still count what is shown.
7. Training pen: outside the north side through PenGate. Move YardCentre, the rails, the dummy and the Sparring Bell per the
   layout. It must fit a Brute. Monsters must not get out or be fought from inside the camp. Rebuild the navmesh to match.
8. Four players must be able to move around. The lane north of the wagon is 1.45 m: if two players jam there, tell me
   the narrowest place and what you suggest.

Run CampHubCheck, CampWorksCheck, PresetCheck, DayClockCheck and HubMenuCheck. Update a check only where it asserts an old
position or that a station can be clicked directly. Screenshots matching the Review images, by day and night, with nothing
bought and with everything bought. Commit.
```

---

## Prompt 5: the wagon, the journal and the seat

```text
Follow the rules in prompt 1. Three parts. Commit after each.

A. THE WAGON, in all three scenes (one component, CaravanDressing)
1. CaravanWagon and CaravanCanopy at CaravanFloor's x and z, unrotated, y = top of the floor's collider minus .325. Hide the
   floor's renderer and keep its collider. Never rename or delete CaravanFloor or CaravanZone; many scripts find them by name.
2. CaravanLantern at wagon-local (-1.93, 2.98, 0) with a small warm light. Sway 2 degrees at most, none with ReducedMotion.
3. Colliders: four wheels (x +-1.45, y .46, z +-1.7; size .9 x .9 x .12), the headboard (x 1.97, y .325 to 1.3, z +-1.5)
   and one step at the back (x -2.3, top y .17, z -1.2 to .1, .5 deep). The deck is .32 high and the player's step is .25.
   Both long sides stay open. Thrown loot and the spawn on the deck must work as before.
4. Travel posts. At camp the map table replaces both, so hide them and switch off their colliders. At the guild keep the one that
   goes back to camp, shown as TravelPost.
5. In the dungeon, one LeaveStand replaces the three stands, at the middle one's place. It opens a HubMenu with "Return to camp"
   and "Stay overnight", each with its consequences and the cargo value. Choosing calls SelectCaravanDecision, then
   ExecuteSelectedCaravanDecision, with the same rules: inside the caravan, host only, days left. Ask once more only when
   leaving with the quota unpaid would end the run.
6. CaravanZone.Racks: stand the racks on the foredeck, wagon-local x 2.35, deck height, z -1.18, -.60, -.02. Keep three
   objects named "Crate" each; CaravanCheck counts them.
7. Field Clinic and Sharpening Stone cut into the wagon's ends. Move them out to x +-3.2 unless a check pins them.
Run CaravanCheck and DayClockCheck. Test cargo value, weight, reload, overnight and return with two players.

B. SITTING AT THE FIRE
When a player opens the campfire's menu:
1. They walk or slide to the nearest free seat and sit (about .5 s). With no seat free, the menu opens standing.
2. They take out the journal and quill: JournalRight on the lap, JournalLeft swinging open about its spine (z axis, 180 to 0
   degrees), Quill in the main hand, nib at the origin, InkPot on the seat beside them. Weapons are stowed first.
3. The menu is usable at once. It never waits for the animation. Any input skips to the seated pose. The whole thing takes
   about a second.
4. The player's own camera lowers with them and keeps their view direction. No cut, no blur, no new camera. The fire and friends
   stay in view, with the book low in the frame.
5. While idle: small writing strokes now and then. On a confirmed choice: one quick written line. Changing page in the menu turns
   JournalPage (0 to 180 degrees).
6. Closing the menu shuts the book and stands them up in under .6 s. Damage, death, a scene change or the host departing
   clears it instantly, with nothing left in the hands and weapons back as they were.
7. Other players see it all. Send only "seated at seat N", "wrote" and "stood up"; each machine plays it locally. Two
   players can never take the same seat, the host decides.
8. ReducedMotion: seated with the book open, no strokes, no page turns.
9. K still opens Skills anywhere, instantly, with no book.
The hands are the hard part. Use the project's own pose banks and joint limits (Art/PhaseVIII, RigCheck, HandWall). Build ONE still
seated pose first and show it to me in first person and from a friend's view before animating. If it is not good after two
tries, ship the menu standing, leave the seats as scenery and tell me.

C. FIRST VISIT
FirstSteps runs the mirror, then kits, then the Armory on a new character. Do the same with the player already seated at the
fire. Nothing about what is offered or granted changes.
Write CampfireCheck.cs: seat claim and release, two players on one seat, every way of interrupting, weapons restored, skipping,
reduced motion. Run it with FirstStepsCheck, PresetCheck, RigCheck and GripCheck.
```

---

## Prompt 6: guide markers, final check and merge

```text
Follow the rules in prompt 1.

A. MARKERS INSTEAD OF INSTRUCTION BOXES
The styled interface stays. Only boxes that TELL the player what to do next go: FirstSteps.OnGUI (both lines), the "do this
next" sentence in CampGuildSummaryUI's footer, and CaravanStatusUI's instructions if that panel is live anywhere. GuildHud's
contract line stays, and so do refusals after a wrong press.

GuideMarker.cs: one marker at a time, local, no collider.
- Art in Resources/UI/Guide: guide_shadow (UiGuild.Ink, 80%), guide_plate (Ink, 92%), guide_rim (UiGuild.Sun), then the glyph
  (UiGuild.Bone) at 41% of the plate's width, centred 40% down. The point sits .25 m above the target.
- A quad in the world, always facing the camera and upright, 40 to 110 px tall at 1080p, times GameSettings.Scale.
- 35% strength behind walls. Bobs 6 cm over 1.6 s, only fades with ReducedMotion. Gone inside 2.5 m.
- Off screen: guide_edge in Sun, on an ellipse inside the HUD's margins, turned toward the target.
- Hidden in menus, travel, loading, title, death, game over and executions, and for 4 s after giving or taking damage.

Drive it from FirstSteps with a new pure function Target(). Leave Objective() and Hint() alone.
| Step                              | Marker on                                    | Glyph            |
| No kit, or first gear not chosen  | the campfire                                 | glyph_journal    |
| Set out                           | the map table                                | glyph_expedition |
| Carve                             | nearest uncarved body within 12 m, in sight  | glyph_carve      |
| Leaving, indoors, stuck for 45 s  | the way out                                  | glyph_leave      |
| Leaving, outdoors                 | the caravan                                  | glyph_caravan    |
| Leaving, inside the caravan       | the LeaveStand                               | glyph_bell       |
| Camp, guild open                  | the map table                                | glyph_guild      |
| Camp, day 1                       | the map table                                | glyph_expedition |
| Guild, floor empty, loot carried  | the turn-in floor                            | glyph_deliver    |
| Guild, loot on the floor          | the counter                                  | glyph_pay        |
glyph_smith, glyph_mystic, glyph_journal, glyph_pay, glyph_expedition and glyph_caravan are also the icons at the top of
each stop's menu.
After the first turn-in it shows only when a player has stalled for 30 s at camp or guild, or when no days are left and the quota
is unpaid. Then it points at the way to the guild at once.

Controls: when the boxes go, so do the key reminders. Show each as a small keycap (UI/Guild/keycap) near the crosshair, ONCE per
character, the first time it is needed: move, attack, guard, dodge, carve, pick up. Use the player's own bindings. Each goes away
when the key is pressed.

Setting: "First-expedition objective line" becomes "Guidance": Markers (default), Markers and words, Off. Someone who had it
off keeps it off.
GuideCheck.cs: right target and glyph for every row, one marker at most, nothing in menus or at the title, no box in Markers mode,
each keycap once.

B. FINAL CHECK
1. Merge the newest main line into feature/three-stops. Keep both sides' behaviour. The third dungeon's caravan and exit must
   work with the wagon, LeaveStand and markers.
2. Run every check from the baseline plus CoreModelsCheck, HubMenuCheck, CampfireCheck, GuideCheck and CampaignCheck.
   Everything that passed before must pass.
3. Make a build. Play a fresh character from the title to the first turn-in using only the markers. Then a full campaign solo and
   one with two players. Then let one quota fail and confirm the game over scene is untouched. Load a save made before
   this work: cargo, gold, warehouse, facilities and kit must all be there.
4. Rename Assets/Resources/Core for a moment: the game must still run. Put it back.
5. Show me checks before and after, frame time in the three scenes, screenshots, and anything unfinished. Wait for my yes, then
   merge to the main line. Do not push unless I say so.
```
