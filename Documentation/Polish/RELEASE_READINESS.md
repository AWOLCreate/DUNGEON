# DUNGEON | Release readiness dashboard

Owner: the Polish and Release Readiness director (a Claude worker that writes documentation only and changes no game code).
Work orders go to the coordinator, who assigns Agent 1 (progression, talents, professions, builds), Agent 2 (weapon scaling, Starting Armory, enemy combat) and Agent 3 (hands, weapon and armour models, animation).
A separate QA reviewer owns the bug list. This file is about player experience, polish and what stands between DUNGEON and a release.

Last cycle: **C2, 2026-12-16** (C1 was the baseline). Test build: rebuilt from master `76d3d5e` at 9:36 PM Central on 2026-12-15.

## Continuation checkpoint (read first)

- C1 (baseline) and C2 (first re-run on the `76d3d5e` build) are finished. See "Cycle log" below.
- Assignments (coordinator, 2026-12-16): Agent 1 has RR-001, 002, 004, 010, 011; Agent 2 has RR-008, 012; Agent 3 has RR-005, 006, 009 after its armour models; RR-003 waits for the person's company and product name. RR-007 is done and validated.
- Next cycle (C3): validate whichever RR order is reported done; otherwise audit areas not yet reached (inventory screen, guild stations and turn-in, journal, the death screen, Hollowdeep, the Sovereign fight). Use `Art\PhaseX\smoke.ps1` style save handling (below).
- The person's own save lives in `%USERPROFILE%\AppData\LocalLow\DefaultCompany\Dungeon\Saves`. Any test run of the build writes there. Before a run: copy that folder to `C:\Users\Titan\Documents\Dungeon-polish\save-backup-<time>` and rename `Saves` to `Saves.person-hold`; after: move the test `Saves` out and rename `Saves.person-hold` back, then compare `dungeon.save` with the backup. The C1 backup (with the person's play log from their session) is `Dungeon-polish\save-backup-20261216T0340`.
- Live input to the game window needs full-screen control, which takes over the person's screen. In C1 the person was using the computer, so it was handed back after one key press. Ask for it only when the person is away, or ask them to play a set route.

## How C1 was evaluated

| Source | What it is | Verification level |
|---|---|---|
| First launch of `Art\PhaseX\Test\Dungeon.exe` on an empty profile, window captured, one key (K) pressed | What a brand-new player sees | Directly observed |
| `Dungeon.exe -hudshot` and `-smoke` on an empty profile (`Evidence/C1/Hud`, `Evidence/C1/Smoke`) | Scripted play of camp, guild, Kista; photographs with HUD | Directly observed (scripted, not hand-played) |
| The person's `Player.log` from their last session (`Dungeon-polish\save-backup-20261216T0340\Player.log`) | Real hand-play: one Kista expedition | Log evidence |
| Source, trackers, `PLAYTEST.md`, `PHASE_X_*` reports, claims file, git history | Design intent and test claims | Static inspection |

Not done in C1: hand-played combat, inventory, guild trading, Hollowdeep, bosses, the death screen, settings menu, audio (no audio output is available to this worker).

The test build predates the newest merges (starter weapon models `faac1b5`, weapon scaling `6578592`, progression stages `1b194cb`, the Armory grant `2cb47d2`). Findings about first-person weapons and presets may already be partly addressed on master; they are rechecked on the next build.

## Scores

Scale: 0-19 missing or broken; 20-39 prototype; 40-59 functional but unfinished; 60-74 playable with noticeable deficiencies; 75-84 beta; 85-94 release candidate; 95-100 exceptional.

| Category | Score | Evidence (C1) |
|---|---|---|
| Core gameplay loop | **45** | Smoke run loads camp, guild and Kista with a player and 0 errors; every stage of the loop exists in code. A solo death has no player-facing way out except a debug key (RR-001); there is no title screen or quit (RR-002). |
| Combat feel | Unverified | Not hand-played by this worker. The person's one session: 7 deaths in one Kista run, mostly to Hounds (RR-008). Damage numbers show (HudCombat.png). |
| Character progression | Unverified | In active rework (Agents 1 and 2: classless stages, weapon scaling, Armory). Score after it lands. |
| Economy and extraction | Unverified (static 50) | EconomyCheck and LedgerCheck pass per the trackers; quota, tray, payout exist. Never played through to a turn-in by hand. |
| User experience | **30** | New player lands in camp with a text panel and a small "Press K to choose a starting preset"; the choice sits inside "Skills & Magic"; no guided first expedition (RR-004). Debug-style text in the HUD (RR-005). |
| User interface | **35** | Readable, consistent dark panels and preset cards (02-preset-screen.jpg). Clock box covers the health bar in every dungeon shot; world labels show through the camp panel; developer strings on screen (RR-005). |
| Visual presentation | **35** | Camp has a finished look (01-first-launch-camp.jpg). Kista's entrance stands on a flat grey plane with floating green quads; guild hall reads as a grey void; inside, untextured orange blocks (RR-006). First-person sword in this build is coloured cubes (RR-007). |
| Animation quality | Unverified | Hand rig rebuilt and audited by test (HandWall 41,714 poses). Hands in the build are untextured grey-blue. Not watched in motion. |
| Audio quality | Unverified | Every cue is synthesised and has only been confirmed to load. No one has listened (RR-009). |
| Content completeness | **55** (static) | Two biomes (Kista, Hollowdeep), ten creatures, two bosses with variants, 20 starter weapons, 50 abilities, professions, contracts. Breadth is good; depth and finish are the gap. |
| Performance | **70** (high-end only) | KB264: 99% of frames under 16.7 ms at 1080p on a Ryzen 5 9600X and RX 9070 XT; memory flat over 8 scene loads. GC 4-6 per second; shadow-atlas warnings in the person's log. No low-end target or measurement (RR-010). |
| Multiplayer | Out of scope (unverified) | On hold by the person's decision. The F2 "Muster, host or join" hint still shows on the solo HUD (RR-005). |
| Stability | **70** | Smoke 15 of 16 on an empty profile ("guild mirror opens" failed, RR-012), 0 errors heard; perf run 0 errors; the person's session log shows no exceptions. |
| Accessibility | **40** (static) | Settings for graphics, sensitivity, audio, hit-stop, captions, text size, brightness and ability rebinds exist in code (`GameSettings.cs`). Not opened in C1. Movement keys are not shown as rebindable in `PLAYTEST.md`. |
| Release readiness | **15** | Only development builds exist; developer keys, "Development Build" watermark and a debug revive are live; no front door or quit; product and company names are Unity defaults (`DefaultCompany`, `Dungeon`) (RR-002, RR-003). |

## Open release blockers (P0)

- RR-001 Solo death resolution
- RR-002 Title screen, new game, continue and quit
- RR-003 Release build profile and developer-only content

## Work orders

Format per the director brief. All are **open, sent to the coordinator in C1**, not yet assigned.

### RR-001 | A solo death needs a real ending

- **Priority:** P0 | **Category:** Game Design / Programming | **Recommended specialist:** Agent 1 (run loop, RunManager, death handler)
- **Observed problem:** When a solo player dies, the only message is "You died. If the party returns to camp with you dead, you revive at full health but lose purchased stat bonuses. Press Y to debug-revive." A solo player has no party to carry them back. The Y revive is not limited to development builds (`PlayerDeathHandler.cs` line 57 checks only `allowDebugReviveInput`, not `Debug.isDebugBuild`).
- **Evidence:** `Assets/Scripts/PlayerDeathHandler.cs` lines 6, 57, 74. The person's play log: 7 deaths in one expedition, each followed by "Player revived; controls restored."
- **Verification:** statically inspected plus log evidence; the death screen was not reached by this worker.
- **Player impact:** death, the moment that gives an extraction game its tension, either soft-locks the player or is undone by a debug key. The core risk of the genre is missing.
- **Root cause:** the death flow was written for a party (multiplayer), and the solo case was left to a debug revive.
- **Desired outcome:** a solo death ends the expedition with a clear screen: what was lost (carried loot, purchased stat bonuses or whatever the design says), what was kept, and one button back to camp. The debug revive exists only in development builds and is never named in player text.
- **Implementation requirements:** keep the existing penalty rules (lose purchased stat bonuses, revive at full health at camp); do not touch multiplayer paths beyond leaving them working; the save must record the death so quitting during the death screen cannot dodge it.
- **Dependencies:** RR-003 (debug gating). Agent 1 owns PlayerDeathHandler and RunManager areas.
- **Acceptance criteria:** in a release-configured build, dying solo in Kista shows a death screen within 3 s; it lists losses; confirming loads camp; Y does nothing; quitting on the death screen and relaunching still shows the expedition as lost.
- **Validation procedure:** development build with a scratch profile: enter Kista, let a Hound kill the player, read the screen, confirm, check camp state and the save; relaunch mid-screen once.
- **Regression risks:** party revival (on hold), caravan cargo restore, quota and day counter, stat bonus resets.
- **Estimated complexity:** Medium | **Release necessity:** Required

### RR-002 | A front door: title screen, new game, continue, quit

- **Priority:** P0 | **Category:** UX / Release | **Recommended specialist:** Agent 1
- **Observed problem:** the game boots straight into camp (first scene in the build list is `SampleScene`, then camp). There is no title screen, no new game or continue choice, and no quit anywhere a player can reach: the only `Application.Quit` calls are in the test harnesses (`BuildPerf`, `BuildSmoke`, `HudShotRuntime`, `PartyRehearsal`). To start over, `PLAYTEST.md` tells the player to move the save file by hand.
- **Evidence:** `Evidence/C1/01-first-launch-camp.jpg`; `ProjectSettings/EditorBuildSettings.asset`; grep for `Application.Quit`.
- **Verification:** directly observed (first launch) and statically inspected.
- **Player impact:** a player cannot start a second character, recover from a bad run, or leave the game without Alt+F4. It reads as a tech demo.
- **Desired outcome:** a title screen with Continue (when a save exists), New Game (with a confirmation that it replaces the save, or save slots if cheap), Settings and Quit; Quit to Title and Quit to Desktop in the Escape menu.
- **Implementation requirements:** reuse the existing Escape settings panel; New Game leads into the character setup of RR-004; the title is the first scene in the build list; a corrupt save shows a message and offers New Game instead of failing.
- **Dependencies:** RR-004 (character setup), SaveVault.
- **Acceptance criteria:** a fresh install shows the title; Continue is absent with no save and present with one; New Game asks before replacing; Quit exits from the title and from the Escape menu; a deliberately corrupted `dungeon.save` gives a readable message.
- **Validation procedure:** build; launch with no save, with a save, with a corrupted copy; use each button.
- **Regression risks:** smoke, hudshot and perf harnesses assume the game starts at camp; save migration.
- **Estimated complexity:** Medium | **Release necessity:** Required

### RR-003 | A release build profile without developer content

- **Priority:** P0 (schedule after RR-001/002) | **Category:** Release | **Recommended specialist:** Agent 1 (build owner)
- **Observed problem:** only development builds have ever been made. In them, F4 to F11, Ctrl+1/2/3, N and Y change the game; the corner says "Development Build"; the product is `DefaultCompany/Dungeon` 0.1.0. 21 places check `Debug.isDebugBuild`, but the debug revive does not.
- **Evidence:** `PLAYTEST.md` development keys; `ProjectSettings.asset` lines 15-16, 146; screenshots in `Evidence/C1`.
- **Verification:** statically inspected; release build never made.
- **Player impact:** players can skip the game with debug keys; the save folder name is a placeholder; the build ships Burst debug information (`Dungeon_BurstDebugInformation_DoNotShip` is beside the exe).
- **Desired outcome:** a scripted non-development build into its own folder, with every developer key and harness off, the real company and product name chosen by the person, and a smoke-equivalent check that runs on it.
- **Implementation requirements:** do not rename the save folder without a migration (changing companyName moves `persistentDataPath`; the person's save must carry over); keep development builds for the agents.
- **Dependencies:** a decision from the person on the company and product name. RR-001.
- **Acceptance criteria:** release build starts, none of the development keys do anything, no watermark, no `DoNotShip` folder in the output, the person's existing save loads.
- **Validation procedure:** press each development key in the release build; compare folder contents; load a copied save.
- **Regression risks:** save location, harness flags that only run in development builds (intended).
- **Estimated complexity:** Medium | **Release necessity:** Required

### RR-004 | First launch: character setup and a guided first expedition

- **Priority:** P1 | **Category:** UX / Game Design | **Recommended specialist:** Agent 1, with Agent 2 for the Armory step
- **Observed problem:** a new player lands in camp facing a panel of text ("Head to the dungeon to start the cycle. The guild stays locked on day 1…") and a small orange line "Press K to choose a starting preset". The choice is inside "Skills & Magic", offered once, and presented as four classes (Knight, Mage, Priest, Thief) in a game that is classless. Nothing then points to the expedition table.
- **Evidence:** `Evidence/C1/01-first-launch-camp.jpg`, `02-preset-screen.jpg`; HUD shots show the prompt is still on screen in the guild and the dungeon.
- **Verification:** directly observed.
- **Player impact:** the first five minutes decide whether a player continues. Today they must already know the controls (the list is behind K, Controls tab) and the loop.
- **Desired outcome:** New Game runs a short setup: appearance (existing mirror), starting direction (the four presets reframed as "starting kits", keeping the "not a class" line), the Starting Armory budget pick, then camp with a one-line objective tracker for the first loop: expedition table, enter Kista, carve and loot, extract, turn in at the guild. The tracker hides after the first turn-in and can be turned off in settings.
- **Implementation requirements:** reuse AppearanceMirror, the preset cards and ArmoryPanel; contextual prompts over walls of text; keep the existing camp panel but shorten it.
- **Dependencies:** RR-002; Agent 2's Armory step (already merged as `2cb47d2`).
- **Acceptance criteria:** a tester who has never seen the game reaches the dungeon and returns to the guild without opening the controls list; no panel over 3 lines on first arrival; the objective line always names the next step.
- **Validation procedure:** fresh profile, follow only on-screen text, record every point where the next step is unclear.
- **Regression risks:** preset checks (PresetCheck, SkillsCheck), Armory tests, multiplayer muster (on hold).
- **Estimated complexity:** Medium | **Release necessity:** Required

### RR-005 | HUD clean-up: developer text, overlaps, contradictions

- **Priority:** P1 | **Category:** UI | **Recommended specialist:** Agent 3 (holds the interface review of milestone 32) or whoever the coordinator frees
- **Observed problem:** in every scene the HUD shows developer-style text and overlaps:
  1. Top line "C1 D1/3 | Caravan 0 | Choice Return" and "C1 | Quota 0/100 | Tray 0 / 0v / 0g | Need 100".
  2. A permanent banner "Dungeon services Field Clinic +22 hp/day | Sharpening Stone +6 dmg/visit | Overnight buffs loose loot by 18% Buffs: No temp buffs".
  3. The clock box ("6:00 AM", "1:00 PM") covers the health bar in all dungeon shots; "The Long Night" label under it is tiny and low-contrast.
  4. World labels ("Training Yard", "Sparring Ball") draw through the camp text panel.
  5. "Night falls in half an hour. Get outside." while the player is standing outside Kista.
  6. Guild panel lists internal names: "Quartermaster: Broker's Cut | Surgeon: Broker's Cut / Broker: Caravan Tonic | Provisioner: Vitality Training".
  7. "F2 / Muster, host or join" shows on the solo HUD while multiplayer is on hold.
  8. "Press K to choose a starting preset" stays on screen everywhere until chosen.
- **Evidence:** `Evidence/C1/Hud/HudDay.png`, `HudDusk.png`, `HudCombat.png`, `Smoke/SmokeGuildScene.png`, `Smoke/SmokeDungeonScene.png`, `01-first-launch-camp.jpg`.
- **Verification:** directly observed (scripted captures).
- **Player impact:** the screen tells the player about the code, not the game; the health bar, the most important number, is hidden.
- **Desired outcome:** one HUD language: health, stamina, mana, weight and time always readable and never overlapping; day and quota in plain words; services and buffs shown only where they apply (a tooltip or the journal); no internal ids; warnings that match the situation.
- **Implementation requirements:** keep the information, move it; check at 1280x720, 1920x1080 and 2560x1440 and at the largest text size setting.
- **Dependencies:** none blocking; RR-004 for the objective line.
- **Acceptance criteria:** `-hudshot` set at three resolutions shows no overlaps and none of the strings listed above; the dusk warning appears only when the player is inside.
- **Validation procedure:** run `Dungeon.exe -hudshot <folder>` at each resolution and compare with C1's set.
- **Regression risks:** HudShotRuntime, guild flow text that tests read.
- **Estimated complexity:** Medium | **Release necessity:** Required

### RR-006 | Finish the outdoor and guild spaces

- **Priority:** P1 | **Category:** Technical Art | **Recommended specialist:** Agent 3
- **Observed problem:** Kista's entrance stands on a flat, untextured grey plane with flat green quads floating above it and two isolated trees; at dusk it is a void. The guild hall in the smoke shot is a grey void behind the player. Inside Kista, the sample shot shows untextured orange blocks with a "Field Clinic" sign.
- **Evidence:** `Evidence/C1/Hud/HudDay.png`, `HudCombat.png`, `Smoke/SmokeGuildScene.png`, `Smoke/SmokeDungeonScene.png`.
- **Verification:** directly observed (scripted captures; camera positions are the harness's, so a hand look may find better angles).
- **Player impact:** the camp looks finished (01-first-launch-camp.jpg), so the drop in quality on the way to the dungeon is jarring and reads as unfinished.
- **Desired outcome:** the Kista approach has ground, edges and a horizon (terrain or a walled ravine, fog to hide the edge); the guild interior has walls, light and the stations dressed; dungeon service props use the same kit as the rooms.
- **Implementation requirements:** reuse the existing Kista and camp kits; keep the lighting system's moods (WorldMood) working; measure frame time before and after.
- **Dependencies:** none.
- **Acceptance criteria:** no visible untextured primitives or floating quads from the player's spawn points in camp, guild, the Kista approach and the first Kista room; screenshots at dawn, noon and dusk.
- **Validation procedure:** `-hudshot` plus a hand look from each spawn.
- **Regression risks:** NavMesh on the approach, breakable prop placement, performance.
- **Estimated complexity:** Large (suggest splitting: Kista approach, guild interior, service props) | **Release necessity:** Required

### RR-007 | Refresh the one integrated build

- **Priority:** P1 | **Category:** Release / QA | **Recommended specialist:** Agent 1 (build owner)
- **Observed problem:** the build the person plays predates the starter models, weapon scaling, the progression stages and the Armory grant. In it the first-person sword is coloured cubes and shields are flat discs.
- **Evidence:** `Evidence/C1/Hud/HudCombat.png`, `Smoke/SmokeGuildScene.png`; git log after the build.
- **Verification:** directly observed.
- **Player impact:** the person (and this worker) judge an old game; validation of every recent order waits on this.
- **Desired outcome:** a new build from master once the current in-flight work (professions edits in the working tree) is merged, with the smoke run attached.
- **Acceptance criteria:** build from a named commit at or after `76d3d5e`; smoke 16/16; `PLAYTEST.md` names the commit.
- **Estimated complexity:** Small | **Release necessity:** Required (process)

### RR-008 | First-expedition difficulty and readable damage

- **Priority:** P1 | **Category:** Game Design / Combat | **Recommended specialist:** Agent 2
- **Observed problem:** in the person's one hand-played expedition, the player died 7 times in Kista, mostly against Hounds. The log shows long runs of 2-damage hits between larger ones (12, 19, 21, 24), which suggests an over-time effect the player may not see the source of.
- **Evidence:** the person's `Player.log` (backup folder above): "PlayerHumanoid took damage: 2" appears 16 times; 7 deaths.
- **Verification:** log evidence only; not reproduced.
- **Player impact:** a first expedition that kills seven times teaches frustration, not the loop; if the 2-point ticks are bleed or poison with no clear icon, the player cannot learn from them.
- **Desired outcome:** the first Kista day is survivable by a new player who blocks and dodges imperfectly; every damage source shows (status icon with remaining time, direction of the hit).
- **Implementation requirements:** measure before tuning: a scripted run of day-1 Kista with a passive-guard player; do not change the parry windows just set in `1a84aa7`; tune encounter count and Hound pressure first.
- **Dependencies:** ExpeditionDifficulty tiers (Agent 1's milestone 30).
- **Acceptance criteria:** identify the 2-damage source; it has an on-screen indicator; a scripted novice profile survives day 1 in at least 7 of 10 seeds.
- **Validation procedure:** the scripted run, plus the person's next playtest.
- **Regression risks:** enemy combat audit suites (PhaseIIITest.Enemies), difficulty tiers.
- **Estimated complexity:** Medium | **Release necessity:** Required

### RR-009 | A listening pass for audio (needs the person)

- **Priority:** P1 | **Category:** Audio | **Recommended specialist:** the person, with Agent 3 (audio, milestone 32) fixing what they hear
- **Observed problem:** every cue is synthesised and has only been confirmed to load. No agent can hear.
- **Desired outcome:** a 10-minute listening checklist (footsteps, each weapon swing and impact, guard and parry, hurt, death, UI, ambience in camp, guild, Kista, Hollowdeep, the Sovereign) that the person fills with "fine / too loud / too quiet / wrong / missing".
- **Acceptance criteria:** checklist filled; every "wrong" or "missing" becomes a work order.
- **Estimated complexity:** Small for the agents, 10 minutes for the person | **Release necessity:** Required

### RR-010 | Hardware targets and graphics presets

- **Priority:** P2 | **Category:** Optimization | **Recommended specialist:** Agent 1 (owns BuildPerf)
- **Observed problem:** performance is measured only on a high-end machine (RX 9070 XT). Garbage collection runs 4-6 times a second; the person's log warns that the shadow atlas is being cut to fit 6-7 shadow maps. No minimum or recommended specification is set.
- **Evidence:** `Art/PhaseX/PHASE_X_PERFORMANCE_REPORT.md`; the person's log ("Reduced additional punctual light shadows resolution").
- **Desired outcome:** proposed minimum and recommended targets for the person to approve; Low/Medium/High presets that change shadows, render scale and light counts; the per-frame allocations behind the GC rate found and reduced.
- **Acceptance criteria:** `-perf` at render scale 50% and Low shadows reports its numbers; GC under 1 per second while touring; no shadow-atlas warnings at Medium.
- **Estimated complexity:** Medium | **Release necessity:** Recommended

### RR-011 | Presets in a classless game (monitor, not new work)

- **Priority:** P2 | **Category:** Game Design | **Recommended specialist:** Agents 1 and 2 (already in this area)
- **Observed problem:** the preset screen sells four classes. The "not a class" sentence is right; the card layout (big names, half-empty cards) works against it.
- **Desired outcome:** fold into RR-004's setup: call them starting kits, show the abilities and Armory budget each suggests, fill the cards or shrink them.
- **Acceptance criteria:** validated with RR-004.
- **Estimated complexity:** Small | **Release necessity:** Recommended

### RR-012 | Smoke "guild mirror opens" fails on an empty profile

- **Priority:** P2 | **Category:** QA | **Recommended specialist:** whoever owns AppearanceMirror (Agent 3); hand to the QA reviewer if they own the bug list
- **Observed problem:** `Dungeon.exe -smoke` on an empty profile: 15 of 16, failing "the guild mirror opens". The same build passed 16 of 16 earlier with an existing profile.
- **Evidence:** `Evidence/C1/Smoke/Smoke.txt`; `Art/PhaseX/Smoke/Smoke.txt`.
- **Verification:** directly observed once; not repeated.
- **Desired outcome:** find whether it is a first-launch defect (mirror needs a preset or a save) or the harness's.
- **Acceptance criteria:** smoke 16/16 on an empty profile, twice.
- **Estimated complexity:** Small | **Release necessity:** Required if it is a real first-launch defect

## Active work orders

| Order | Owner | State (C2) |
|---|---|---|
| RR-001 solo death | Agent 1 | Assigned |
| RR-002 front door | Agent 1 | Assigned |
| RR-003 release build | waits on the person | Blocked: company and product name |
| RR-004 first launch | Agent 1 | Assigned |
| RR-005 HUD | Agent 3 | Assigned, after armour models. C2 adds item 9 below |
| RR-006 spaces | Agent 3 | Assigned, after armour models |
| RR-008 difficulty | Agent 2 | Assigned |
| RR-009 audio listen | Agent 3 + the person | Assigned |
| RR-010 targets | Agent 1 | Assigned |
| RR-011 starting kits | Agent 1 | Assigned |
| RR-012 smoke mirror | Agent 2 | Assigned. C2: smoke 16/16 on an empty profile once (see cycle log); one more clean run closes it |

RR-005 item 9 (C2): "Night falls in half an hour. Get outside." now shows at 1:00 PM while the player stands outside Kista (`Evidence/C2/Hud/HudCombat.png`). In C1 it appeared only at dusk. The permanent "Dungeon services" banner from C1 is gone in the same shot.

## Completed and validated work orders

- **RR-007 rebuild** (Agent 1, build from `76d3d5e` at 9:36 PM): validated in C2. Data files in `Art\PhaseX\Test\Dungeon_Data` dated 21:36:53; `-smoke` 16/16, 0 errors heard, on an empty profile. Note: the HUD harness runs with the Armory off (`8b74586`), so its first-person shots still show the old cube-guard sword; the new starter models must be checked through the Armory by hand (C3).

## Reopened work orders

None yet.

## Outstanding dependencies and decisions for the person

- Company and product name for release builds (RR-003).
- A 10-minute listening pass (RR-009).
- Minimum and recommended hardware (RR-010), once proposed.

## Performance benchmarks

| Date | Build | Scenario | Median | 99th pct | Worst | Source |
|---|---|---|---:|---:|---:|---|
| 2026-12-15 | KB264 dev | Kista room tour | 2.6 ms | 14.8 ms | 49.6 ms | PHASE_X_PERFORMANCE_REPORT.md |
| 2026-12-15 | KB264 dev | Hollowdeep hall tour | 2.6 ms | 9.8 ms | 35.6 ms | same |
| 2026-12-16 | test build | Smoke: camp / guild / dungeon, 1600x900 | 119 / 120 / 120 fps (one sample each, looks capped near 120) | | | Evidence/C1/Smoke/Smoke.txt |

Note: the earlier smoke run at 1280x720 (`Art/PhaseX/Smoke/Smoke.txt`) gave 602 / 112 / 86 fps uncapped. A single-sample smoke rate is not a benchmark; use `-perf` for RR-010.

## Regression history

- C2: dusk warning "Get outside" shown at 1:00 PM outdoors (was dusk-only in C1). Added to RR-005.

## Recent improvements (from git, before C1)

Hand rig rebuilt with joint limits; starter weapon models; weapon scaling grades; classless progression stages; parry sparks and enemy combat audit; darker underground with a brightness setting; Escape menu pauses the game.

## Save-handling incident (2026-12-15 evening)

Agent 1's smoke runs at about 9:07 PM and 9:36 PM ran the build against the person's real save without setting it aside; the person's last real play was about 8:22 PM. The newest surviving copy is the 9:08 PM save (from the 9:07 run), which is what sits in the live `Saves` folder now (md5 `4404743c…`, also in `Dungeon-polish\save-backup-20261216T0340`). The 9:36 run's save is kept in `Dungeon-polish\save-backup-C2`. No copy from before 9:07 PM was found except `dungeon.v1-backup.json` (4:24 PM), so the 8:22 PM state may be lost. Agent 1 now uses `Art\PhaseX\smoke.ps1`, which backs up, holds and restores the save. RR-003's release build should also stop test harnesses from touching a player's save at all.

## Known limitations of this evaluation

- No audio output: audio can only be judged by the person.
- Live hand-play needs full-screen control of the person's computer; C1 had one key press.
- Multiplayer is on hold and was not evaluated.

## Cycle log

- **C1** (baseline): first launch, `-hudshot`, `-smoke`, the person's play log. Smoke 15/16 (mirror). Possibly ran while the 9:36 PM rebuild was being written, so C1 screenshots may mix builds.
- **C2**: same runs on the `76d3d5e` build (`Evidence/C2`). Smoke 16/16. RR-007 validated. One regression (dusk warning). Scores unchanged: nothing assigned has landed yet.

## Next evaluation priorities (C3)

1. Re-run the C1 evidence set on the next integrated build (RR-007) and compare.
2. Inventory, guild trading and turn-in, journal, death screen: by hand if the person is away and allows it.
3. Hollowdeep and the two bosses: presentation and readability.
4. Settings menu: every option does what it says and persists.
