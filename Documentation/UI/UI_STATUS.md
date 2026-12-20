# DUNGEON UI | Surface register

Updated 2026-12-20 (specialist `dungeon-ui-art-director`, branch `sp/ui`). Statuses: Unreviewed, Audited, In progress, Implemented / unverified, Needs correction, Blocked, Verified, Dormant / excluded with reason.
"Audited" here means: the source was read and the entry, owner and drawing method are known; nothing was changed. "Baseline seen" means a capture of the old state exists under `Evidence/baseline/` and was looked at.

Project facts checked 2026-12-20: Unity 6000.4.1f1, URP 17.4, Input System 1.19, linear colour. Build scenes: TitleScene, SampleScene, CampScene, DungeonScene, GuildScene. No UI Toolkit. Scenes hold no canvases of their own; `Assets/Prefabs/BaseUI.prefab` (DayText, WeightText) is referenced by Camp, Dungeon and Guild. Everything else is IMGUI (`OnGUI`), uGUI built at runtime, or world-space TextMesh.

## Register

| ID | Screen and state | Entry and owner | 3D content to preserve | Status | Changed paths | Evidence and actual result | Remaining work / next action |
|---|---|---|---|---|---|---|---|
| A01 | Title | TitleScene / TitleScreen, TitleBackdrop (OnGUI) | Live Kista gate, braziers, drift | Audited, baseline seen | none | `Evidence/baseline/title.png`: stock grey buttons centred over the gate, product name as plain text | Next group. Needs the lettering decision (DECISIONS: Lettering) |
| A02 | New game, save states, replace confirm | TitleScreen / SaveVault, SaveMigration | Gate stays behind | Audited | none | Not captured | With A01; throwaway saves only |
| A03 | Loading veil, arrival name | LoadingVeil (OnGUI) | none | Audited | none | Not captured | With A01 |
| A04-A07 | Settings: Graphics, Audio, Controls, Accessibility, leave | Esc / GameSettings (OnGUI, GUI.Window on HudTheme skin) | World behind | Audited | `GameSettings.cs` (one row: Reduced interface motion) | Row compiles; SettingsCheck result in HANDOFF. The row itself was NOT seen on screen | Capture the Accessibility tab; restyle with A01 |
| B01 | Camp walk, first steps, guild summary box | CampScene / CampHub, FirstSteps, CampGuildSummaryUI | Camp, fire, yard, signs | Audited, baseline seen | none | `Evidence/baseline/camp.png`: FirstSteps panel and a "Camp Caravan" summary box over the camp | Group B |
| B02 | Muster roll (kit choice) | CampHub station / SkillsPanel.Presets, MusterMenu | Live character | Audited | none | Not captured | Group B |
| B03 | Starting armory | CampHub station / ArmoryPanel, StartingArmory, GearPreview | Item and character previews | Audited | none | Not captured | Group B |
| B04 | Mirror | AppearanceMirror (OnGUI, cursor owner) | Live body, tent | Audited | none | Not captured | Group B |
| B05 | Quartermaster's chest, tome, bells, dummy | CampHub (borrows InventoryPanel / SkillsPanel) | Physical props | Audited | none | Chest opens the new pack through the same `Toggle()` (CampStations trial result in HANDOFF); not captured at camp | Capture the chest path at camp |
| C01.01 | Pack, occupied grid, open | I / InventoryPanel | Current view, hands, weapon | Verified | `InventoryPanel.cs`, `InventoryPanelView.cs`, `UiGuild*.cs`, `Resources/UI/Guild/*` | Player: `Evidence/inventory/player/pack_3_open.png` (looked at). Middle of the screen untouched (UI trial pixel check), no dim. View identical closed/open/closed (same pos, rot, fov in `UiShots-inventory.txt`) | none |
| C01.02 | Pack closed before and after, 20 rapid toggles | I | same | Verified | same | Player: `pack_1_closed.png`, `pack_10_closed_again.png` (both looked at; same view); log line "opened 20, ends open False, menu False, cursor Locked" | none |
| C01.03 | Empty pack | I | same | Implemented / unverified | same | Offscreen render `Evidence/inventory/offscreen/empty.png` (looked at); trial: no action offered, commands do nothing | Player capture |
| C01.04 | One item; last item removed | I | same | Implemented / unverified | same | Trial passes (only Drop offered; after the drop nothing chosen, focus on the grid). No image kept | Player capture |
| C01.05 | Full page, second page, carry across pages | I, pager, PageUp/Down | same | Implemented / unverified | same | Offscreen `full_page.png`, `second_page.png` (looked at); trial passes | Player capture; dwell-to-turn while dragging is untested |
| C01.06 | Long name, large text 160%, 1280x720 to 3440x1440 | Settings text size | same | Implemented / unverified | same | Offscreen `large_text_160_1280x720.png`, `open_3440x1440.png` (looked at); trial: 12 size/scale pairs keep both fields on screen with at least 20% open middle | Player capture at a second resolution |
| C01.07 | Unknown thing (no catalogue entry), items with empty pictures | I | same | Verified (empty pictures), Implemented / unverified (unknown) | same | Player `pack_3_open.png`: the three armour pieces with empty pictures show gear glyphs. Offscreen `unknown_item.png` (looked at) | Player capture of a true unknown |
| C01.08 | Worn and broken gear | I | same | Implemented / unverified | same | Offscreen `worn_broken.png` (looked at): ember mark in the slot, "Broken: half strength" beside the item | Player capture; marks are weak at slot size (DECISIONS: Art) |
| C01.09 | Odd stack: split, merge, drop with load preview | Action rows | same | Verified | same | Player `pack_4_stack_drop_preview.png` (looked at): "37.3 -> 37.2 / 50 lb", "3 + 2". Trial: split 3+2, merge back, drop leaves exactly the previewed load | none |
| C01.10 | Dragging to a hand, valid and invalid | Mouse drag | same | Verified | same | Player `pack_6_dragging.png` (looked at): main hand marked as a target, off hand refused under the pointer with the reason on its row | Real mouse not used (made events; see DECISIONS) |
| C01.11 | Rejected action keeps the selection | Any refusal | same | Verified | same | Player `pack_7_rejected.png` (looked at): "Arrow cannot be worn or wielded.", selection kept, pack unchanged (log) | none |
| C01.12 | Drop refused by the world | Drop on a stair | same | Verified (UI); game finding | same | Player `pack_8_drop_on_stair.png` (looked at): "No room to put it down here..."; the legacy top banner also says "Make room to drop this item." | See Findings 1 and 4 |
| C01.13 | Move / merge mode, cancel | Action row, right mouse, Esc | same | Verified (click path) | same | Player `pack_8b_moving.png` (looked at) and log: click starts the move, click on slot 0 swaps once (revision +1), press released over the world does nothing | Esc and right-mouse cancel untested in play |
| C01.14 | Equipped, stowed, two hands, hands rows, worn strip | I | same | Verified (equipped, two hands), Implemented / unverified (stowed) | same | Player `pack_3_open.png`; trial covers Sheathe/Draw | Player capture of a stowed weapon |
| C01.15 | Keyboard and gamepad navigation | Arrows, Enter/Space, Tab, PageUp/Down, d-pad, south, north, shoulders (GameKeys) | same | Implemented / unverified | `InventoryPanel.cs` (`Keys()`) | Compiles; MenuKeysCheck result in HANDOFF. No key or pad press was sent in any test | Drive `Keys()` from a trial or play it by hand |
| C01.16 | Opening and closing motion, reduced motion | I | same | Implemented / unverified | `UiGuild.cs` | `pack_2_opening_50ms.png` (looked at) shows the settled state, not a mid frame; `pack_9_closing_50ms.png` (looked at) is a real mid-fade frame: both fields fade together, the empty wells fade unevenly against the field for those few frames. Trial checks the reduced-motion arithmetic only | Capture a mid-open frame; even out the well fade; see it with the reduced-motion setting on |
| C02 | Comparison with the equipped item | Inspect | same | Unreviewed | `UiGuildParts.cs` (Compare primitive, unseen) | Not built into the pack | Decide with the lead: the pack shows scaling text from WeaponScaling but no side-by-side comparison yet |
| C03 | Grip display (one hand, two hands, occupied) | C / Shift+C, HandGrip | Hands | Implemented / unverified | pack view | "two hands" and "with the main hand" shown from real state; GripCheck result in HANDOFF | Capture a grip change with the pack open |
| C04-C07 | Skills, conduits/mastery, character, controls | K, stations / SkillsPanel (OnGUI) | World behind | Audited | none | Not captured | Group C continues |
| C08 | Talents | U / ThiefPanel, Professions | World | Audited | none | Not captured | Group C |
| D01-D04 | Journal | J / ExpeditionJournal (OnGUI) | World | Audited | none | Not captured | Group D |
| D05 | Caravan page and services | CaravanWorks, CaravanStatusUI | Racks, props | Audited | none | Not captured | Group D |
| D06-D10 | Camp works | CampWorks (uGUI built at runtime) | Facilities | Audited | none | Not captured | Group D |
| E01 | Guild hall, contract board | GuildScene / GuildContracts (OnGUI + uGUI) | Hall, board | Audited, baseline seen | none | `Evidence/baseline/guild.png`: overlapping top-centre text and a "Guild Hall" box | Group E |
| E02 | Armourer | ArmourerStation (OnGUI + uGUI) | Rack | Audited | none | Not captured | Group E |
| E03 | Spellwright | SkillMerchantStation | Lectern | Audited | none | Not captured | Group E |
| E04 | Forge | GuildForge (OnGUI + uGUI) | Anvil | Audited | none | Not captured | Group E |
| E05-E07 | Sell tray, quota, repairs, upgrades | RunManager, SellZone, WorldFixtures | Tray, stations | Audited | none | Not captured | Group E |
| F01 | Expedition table | ExpeditionTable (OnGUI) | 3D table | Audited | none | Not captured | Group F |
| F02 | Party / muster (F2, F3) | DungeonParty, MusterMenu, PartySnapshots | n/a | Dormant / excluded with reason | none | Multiplayer is on hold by the owner (2026-12-15); gates stay as they are | Style only when the hold is lifted |
| F03 | Travel signs, caravan status | TravelButton, CaravanStatusUI | Signs, wagon | Audited | none | Not captured | Group F, with H01/H02 |
| F04 | Death, results | DeathScreen, PlayerDeathHandler | n/a | Audited | none | Not captured | Group F |
| G01 | Resting HUD: day, time, quota, load, gold, health | BaseUI.prefab (DayUI, WeightUI), HealthBarUI, QuotaUI, GoldUI, RunStatusUI, DayClock, HudTheme | Whole view | Audited, baseline seen | none | `Evidence/baseline/corridor_closed.png`; load appears twice (top right text and the banner), top-right text runs off the screen edge at 1920 | Group G |
| G02 | Combat HUD | CombatController, CombatReserves, AbilityCaster, HurtReadout, InjuryVignette, DamageNumbers, StatusEffects | Centre | Audited, baseline seen | none | `Evidence/baseline/corridor_combat.png` | Group G |
| G03 | Enemy, execution, boss cues | EnemyPosture, ExecutionMark, IronColossus, KistaBanner | Threat silhouette | Audited | none | Not captured | Group G |
| G04 | Prompts and loot look | InteractionPromptUI, LootLookUI, Carvable, LadderClimb, MineLift, MineralDeposit | World | Audited | none | Not captured | Group G |
| G05 | Notices, captions, hints | Inventory.PostInventoryNotice banner, GameSettings captions, FirstSteps, KistaSeal/Fall | World | Audited | none | Banner seen in the pack captures | Group G; see Finding 4 |
| G06.1 | Developer surfaces | DevConsole, SkillDebugPanel, ThirdPersonAnimationTest, HuntArena, WeaponFamilies debug, InventoryPanel debug box (F-keys) | n/a | Dormant / excluded with reason | none | Developer only; not restyled. Not checked that each is absent from a release build | Verify exclusion in a non-development build |
| G06.2 | Capture driver | `UiShots*.cs` | n/a | Dormant / excluded with reason | new | Inert unless a development build is started with `-uishots` | none |
| H01, H02 | Overnight and return cinematics | TravelButton flow | Wagon, camp | Unreviewed | none | none | After F03 |

## Legacy visual sources (the old boxes) and who emits them
- `HudTheme.cs` installs a slate/bronze 16 px framed skin on GUI.skin box, window, button and textField. Every `OnGUI` view below inherits it until it is moved to `UiGuild`.
- Runtime scripts with their own `OnGUI` (41): AbilityCaster, AppearanceMirror, ArmourerStation, AudioCuePlayer, BandageAction, Carvable, CombatController, DamageNumbers, DayClock, DeathScreen, DevConsole, DungeonParty, ExpeditionJournal, ExpeditionTable, FirstSteps, GameSettings, GuildContracts, GuildForge, HandGrip, HudTheme, HuntArena, HurtReadout, InjuryVignette, InventoryPanel (now guild-seal; one developer GUI.Box left behind the debug view), IronColossus, KistaWorld, LadderClimb, LoadingVeil, MineLift, MineralDeposit, MonsterBrain, Professions, SkillDebugPanel, SkillsPanel, StatusEffects, ThiefPanel, ThirdPersonAnimationTest, TitleBackdrop, TitleScreen, WeaponFamilies, WorldFixtures.
- Drawn from another script's `OnGUI`: ArmoryPanel, CombatContext, CombatEvasion, CombatReserves, EnemyPosture, GearPreview, GuildStanding, HudPaint, Inventory.DrawCondition, KistaBanner, KistaFall, KistaSeal, MusterMenu, PartySnapshots.
- uGUI/TMP built at runtime: ArmourerStation, CampHub, CampWorks, DungeonGenerationDirector, GuildContracts, GuildForge, LootLookUI, Professions, RunManager, SkillMerchantStation, TravelButton.
- Text components: CampGuildSummaryUI, CaravanStatusUI, CombatFeedbackUI, DayUI, ExecutionMark, GoldUI, HealthBarUI, InteractionPromptUI, KistaApproach, QuotaUI, ReadableText, RunStatusUI, WeightUI.
- Cursor owners: AppearanceMirror, ArmourerStation, DeathScreen, DungeonParty, ExpeditionJournal, GameSettings, GuildContracts, GuildForge, InventoryPanel, PlayerDeathHandler, Professions, SkillDebugPanel, SkillsPanel, ThiefPanel, TitleScreen.
- Keys: I pack, K skills, U talents, J journal, H remedy, F2/F3 party, Esc settings; developer F4-F12 and [ ].

## Findings for the lead (not UI defects; not changed)
1. Dropping on a slope. `DropPlacement.Find` refuses larger items on ramps and stairs: on way 0 ("Grade") of seed 3 Arrow, Ore, ColossusCrystal, Beast, Bone and Claw were refused twice each while Crude and Ear dropped; on the level bridge all eight dropped (log UI8 and UI9, "UI DATA dropping one of a stack"). The player capture on the stair shows the same refusal. Owner: section 30 (injury).
2. Empty item pictures. 28 armoury definitions (ArmoryApprentice*, ArmoryChainmail*, ArmoryIronPlate*, ArmoryLeather*, ArmoryPadded*, ArmoryTraveler*) carry a 128 px icon asset whose pixels are all clear (`Assets/Resources/Starter/*Icon.asset`); 14 more definitions have no icon at all (AscendantStar, BlackenedSeal, ColossusCrystal, MoltenHeartstone, PrismHeart, SunderedCrest, RoyalBlade, RoyalDiadem, RoyalHeart, RoyalPlate, RoyalSignet, AncientRelic, SurveyStone, VaultCog). The pack shows a slot glyph instead; real pictures are still owed.
3. Placeholder pictures. Some supplies use programmer pictures (Antidote is a yellow bar on a black square, a crate is three lines): `Evidence/inventory/offscreen/full_page.png`.
4. Two voices for one refusal. `Inventory.PostInventoryNotice` raises the legacy top banner while the pack states its own reason. Fold into G05.
