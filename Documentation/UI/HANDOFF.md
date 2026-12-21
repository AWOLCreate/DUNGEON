# DUNGEON UI | Resume here

Final verification is recorded in VERIFICATION.md. The populated progression review fixed Lore card overflow and captured all Camp subpages, all 15 talent branches and learned/eligible/locked states at 720p and 1600×1000. Title replacement and damaged-save notices were also visually reviewed. Use Art/UI/verify-rendered-player.ps1 for reproducible muted captures with actual-size and framebuffer validation, and Art/UI/verify-sound-bank.ps1 for the offline WAV audit. Later evidence in VERIFICATION.md supersedes the older limitations and next actions below. Hardware and subjective-review limits remain explicit.

## Main checkout update · 2026-12-20

Latest clarification from the owner defines phase transitions as camp, dungeon and guild travel. LoadingVeil now covers the validated RunManager travel commands and the guest scene-load path. It names the destination while loading, fades onto the live scene and shows a skippable arrival caption. GuildTravel remains the priority for successful overnight and return outcomes. -uiScript phases captures camp → dungeon → camp → guild → camp and checks that a direct dungeon → guild request is refused.

Integration evidence for commit 5d6b69b was built from an archive of committed Assets, Packages and ProjectSettings under Dungeon-polish/ui-integration-source, rather than the dirty main checkout. UICommittedBuild succeeded. Its phases run completed both motion modes with zero logged player errors. UICommittedInventory passed 76 checks. UICommittedRelease is the regular-player build log. The regular player is Dungeon-polish/GuildRelease/Dungeon.exe. The build uses an isolated DungeonUI/DungeonUiShots save profile. Developer screenshot drivers remain inactive in the regular build.

The briefly added boss-caption experiment was removed after this clarification. Existing boss animation, awakening effects and banner are retained. The Sovereign strike fixture and ecology fixture were corrected during full verification. See VERIFICATION.md for the later repeated passes, live two/four-player routes, audio checks, performance measurements and explicit hardware/environment limits. Earlier failed attempts remain in the logs.

Work is in the Dungeon checkout. Use the .SPM-c mirror for editor checks. The Windows development player is Dungeon-polish/GuildPreview/Dungeon.exe, product DungeonUI/DungeonUiShots. Launch normally for manual review. The -uishots driver uses a sandbox character. Its screenshots and append-only logs are in Dungeon-polish/GuildPreviewShots. Read the last run for each script.

- Inventory has keyboard and controller focus, comparison, paging and edge dwell while dragging. UiCheck.Inventory passed 76 checks. The pack2 script uses synthetic input and a staged staircase in a real player.
- The live gate has a left-side title menu. TitleCheck.Run passed 15 scratch-save checks. Both editor runs also logged a UnityEditor.Search.SearchDatabase exception outside the test assertions.
- GuildHud owns the resting HUD. HudTheme supplies shared menu styling. LoadingVeil keeps its original loading logic. Individually review other menu layouts before marking those rows complete.
- GuildTravel draws over the live view after successful caravan choices. It leaves movement and combat active. Backspace or controller View skips it. The recap waits for the return caption. The hud script exercises the real decision methods from a test scene. It does not walk to the wagon or validate multiplayer.
- The follow-up implemented station, settings, journal and character menus, world prompts, combat accents, and live travel camera inserts. The dedicated UI specialist Kierkegaard handled GuildTravel. Review the current UI_STATUS.md follow-up before the older audit. Use -uiScript sheets for menu captures, hud for travel, pack2 for inventory and title for the gate.
- Use UiCheck.Build with -uiRelease and a separate -uiOut directory for a standard Windows player with isolated save storage. Test results are in the sibling Dungeon-logs folder under GuildUI, GuildFinal, GuildRegression and GuildCampaignRetry. Real network play, physical controller testing, listening, performance comparison and an uninterrupted natural campaign remain outside the automated evidence.

## Earlier specialist handoff · 03:30 local

**Project root, branch, revision.** Worktree `C:\Users\Titan\Documents\Dungeon\.SP-ui`, branch `sp/ui` (see `git log -1` for the tip; master 7173d9b was merged in before work began). Unity copy for every run: `C:\Users\Titan\Documents\Dungeon\.SPM-c` (never the main checkout). Nothing relevant is uncommitted; test-run changes to `Assets/Resources/Art/Materials/*.mat`, wavs and review PNGs in the worktree are NOT mine and are not committed.

**Lead, specialist, ownership.** Lead: the session lead. Specialist: `dungeon-ui-art-director` (definition `.claude/agents/dungeon-ui-art-director.md`), launched as a subagent; reports through the handback only. Claimed in `C:\Users\Titan\Documents\Dungeon-claims.md` (sp-ui): `Documentation/UI/*`, `Assets/Scripts/Ui*.cs`, `Assets/Editor/UiCheck*.cs`, `Assets/Resources/UI/*`, `Art/UI/*`, `InventoryPanel.cs` + `InventoryPanelView.cs` (presentation), `GameSettings.cs` (one row only). Logs UI1 to UI14.

**Last verified screen.** C01 pack in a live Kista staircase, development player at 1920x1080 on monitor 2 (`Evidence/inventory/player/`, 12 PNGs, 10 looked at: 1, 2, 3, 7, 8b, 9, 10 from the last run; 4, 6 and 8 were looked at in the run before the last layout nudge and not again; 5 not looked at). Observed: two ink fields at the edges, middle open, no dim; camera position, rotation and field of view identical closed, open, dragging, rejected and closed again; cursor Locked/hidden before and after, free while open; 20 rapid toggles end closed with the menu released.

**Implemented but unverified (what remains for each).** C01.03/04/05/06/08 and the true-unknown case: seen only as offscreen renders, need player captures. C01.15 keyboard and gamepad navigation: no key or pad press was sent by any test. C01.16: no mid-open frame; reduced motion never seen on screen. Stowed weapon: trial only. The Accessibility row "Reduced interface motion": never seen on screen. Primitives Tab, Stepper, Change, Compare, ScrollCue, Confirm: compiled, never drawn.

**Trials (all in .SPM-c, logs in `C:\Users\Titan\Documents\Dungeon-logs\`).**
- `UiCheck.Inventory` : `UI results 62 checks, 0 failures` (UI12.log; first green in UI9.log; again after merging master, UI15.log). The other suites and the player capture were NOT rerun after that merge.
- `UiCheck.Build` : `UIBUILD results 1 checks, 0 failures` (UI13.log). `UiCheck.ImportArt` : `UIART results 44 checks, 0 failures` (UI11a.log).
- Regressions on the final code (UI14-*.log): `GRIP results 66 checks, 0 failures`; `BRACE results 22 checks, 0 failures`; `SK results 67 checks, 0 failures` (SkillsCheck.Rules); `SAVE results 22 checks, 0 failures`; `COMBAT checks 149, failures 0` (CombatLabCheck prints this form); `MENUS results 13 checks, 0 failures`; `PROOF results 22 checks, 0 failures`; `SK results 45 checks, 0 failures` (SkillsCheck.CampStations); `SETTINGS results 37 checks, 7 failures`.
- The 7 SettingsCheck failures are all "reaches the mixer / fader / Reset audio levels ... 0.0 dB" rows. The test copy runs with audio disabled and `.claude/dungeon-progress.md` already records this family failing on master there. I did NOT run SettingsCheck on master in this session, so "same as master" is not proven.
- The person's real save was hashed before the first run and after the last: identical (5 files).

**Known defects (mine).**
1. Closing fade: empty wells fade unevenly against the field for a few frames (`pack_9_closing_50ms.png`). Expected: one even fade.
2. `mark_worn` / `mark_broken` are weak at slot size; `icon_pack` frill reads crown-like.
3. Lettering depends on an operating-system serif (DECISIONS: Lettering).
4. The pack has no side-by-side comparison with the equipped item (C02).
5. Dev-build capture logs 13 errors per run; the baseline run logged the same 13 before any UI change (audio-disabled mixer errors). I did not diff the two lists line by line.

**Findings for other owners.** UI_STATUS.md, "Findings for the lead" (drop refused on slopes and stairs for larger items; 28 empty armoury pictures and 14 missing; placeholder supply pictures; duplicate refusal banner).

**Blocked.** Nothing. Open question for the lead/owner: a bundled licensed serif and display face (needed before A01).

**Outstanding surfaces.** Everything in UI_STATUS.md not marked Verified: groups A, B, C04-C08, D, E, F, G, H.

**First next action.** Wait for the lead to merge and name the next group (the assignment says not to go past the pack proof). Recommended: Group A (A01 title, then A04-A07 settings), because the title is the first impression, the settings window is the largest remaining user of the legacy skin, and it forces the lettering decision early. Pass condition for A01: player capture of the title at the baseline pose showing the gate with a clean sightline, wordmark, Continue/New Game focus by the real save state, first input accepted during the reveal.

**Next two actions.** (1) Finish the pack's unverified states with a second `-uiScript` pass (empty, full page, unknown, worn, stowed, 1280x720, keys through `Keys()`), fix the closing fade. (2) G01 resting HUD, since it shares the frame with every routine menu (load is stated twice; top-right text runs off screen).

**How to run.**
```
$p=@{Tree='C:\Users\Titan\Documents\Dungeon\.SP-ui';Mirror='C:\Users\Titan\Documents\Dungeon\.SPM-c';Method='UiCheck.Inventory';Log='UI15';Timeout=1500;Extra=@('-uiShots','C:\Users\Titan\Documents\Dungeon-logs\UI\pack15')}
& 'C:\Users\Titan\Documents\Dungeon\.SP-ui\Art\Super\sp.ps1' @p          # logic + offscreen renders
# player: Method='UiCheck.Build', Extra=@('-uiOut','C:\Users\Titan\Documents\Dungeon-ui-build\pack'), then
& 'C:\Users\Titan\Documents\Dungeon\.SP-ui\Art\Super\screen2.ps1' -Exe 'C:\Users\Titan\Documents\Dungeon-ui-build\pack\Dungeon.exe' -Extra '-uishots','<out folder>','-uiScript','inventory' -Width 1920 -Height 1080
```
A sync copies the worktree's `.meta` files over the Unity copy: after `UiCheck.ImportArt`, copy `Assets/Resources/UI/Guild/*.meta` back to the worktree BEFORE the next synced run, or the import settings are lost. Another worker's player may be running under the process name `Dungeon` (seen: window "DungeonLightPerf"): never stop it, and do not wait on the process name.

**Preserve.** DECISIONS.md in full. `Inventory.cs` untouched. `InventoryPanel` public surface and the four literal strings. Multiplayer gates. Other workers' files.
