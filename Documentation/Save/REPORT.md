# DUNGEON save system and company progression: implementation report

Branch `save/companies` (worktree `.SVWork`), 2026-12-21. Every result below comes from a trial that ran in batch-mode
Unity on a mirror copy (`.SPM-c`) against disposable save folders; the log name (SVnn) is in
`Documents/Dungeon-logs/`. Nothing here was run against the person's real save, and the release exe was not rebuilt.
Before any change, the real saves were copied and checked byte for byte:
`Documents/Dungeon-save-backups/pre-companies-20261221T191951Z/` (both save folders, the main project's
`Library/DungeonSaves`, the registry stores as .reg, and `SHA256SUMS.txt`).

Design rule throughout: **the player can leave whenever they want, but cannot undo what happened.**

## 1. Systems audited
SaveVault, SaveMigration, ExpeditionSave, CreatureSave, TrapSave/TrapLedger, AmbushLedger, PopulationLedger, RunManager
(campaign, overnight, death, stakes, camp return), DeathRules, TitleScreen, GameOver, the Settings/Escape menu, and every
PlayerPrefs store and static cache (CharacterSkills, ThiefLedger, StartingArmory, GuildStanding, GuildContracts,
CaravanWorks, CampWorks, BossVariants.Records, ExpeditionJournal, Appearance, FirstSteps, ExpeditionDifficulty,
ExpeditionModifiers, ExpeditionObjectives, AbilityMastery). Details: `ARCHITECTURE.md` section 1.

## 2. Existing issues discovered
1. Only one save: every progression store is a global PlayerPrefs key, so a second character would share it.
2. "New Game" was the only unload and missed several stores and every per-expedition key.
3. The save file missed the thief talents, the starting-armory claim (a second free kit after a restore) and the
   expedition's tier, modifiers and objective.
4. One backup, no revision number, nothing to stop an older write landing after a newer one.
5. A missed quota ended the whole character.
6. No company history, lifetime statistics or playtime.
7. The overnight was not a transaction: a crash after the dungeon grew could lose the night.
8. Quit to desktop saved only through `Application.quitting`; no save indicator; autosave every 120 s on the main thread.
9. Found while testing: the v2 checksum hashed a re-serialisation of the parsed file, which breaks as soon as a
   floating-point value does not print back the same (it did, with playtime). Version 3 hashes the written text.

## 3. Architecture implemented
Three layers: the account profile (`Saves/profile.json`: last company, imported legacy hashes, account counters;
settings, controls and audio stay account-wide in PlayerPrefs), the company (`Saves/Companies/<id>/company.save`),
and the active expedition inside the company file. The company file is authoritative; PlayerPrefs stores are the
working copy of whichever company is in play (owner key `Dungeon.Company.Owner`). Switching company unloads every store
and static cache in one place (`CompanyRuntime.Unload`) and builds a fresh RunManager.
Writes: temp file, flush, read back and validate, rotate `bak1-3`, move into place, then metadata; revisions are
monotonic and a write that is not newer is refused. Reads take the newest valid of primary, temp and the three backups;
damaged files are kept as `.corrupt-<stamp>`. One-time decisions (overnight, campaign result, campaign failure) are
transactions with ids, applied once per company. Full design: `ARCHITECTURE.md`.

## 4. Files created
- `Assets/Scripts/Save/CompanyStore.cs` (files, ids, names, atomic write, recovery, profile)
- `Assets/Scripts/Save/CompanyRuntime.cs` (unload/reload of every store and cache, playtime clock)
- `Assets/Scripts/Save/CompanyHistory.cs` (lifetime statistics and campaign log)
- `Assets/Scripts/Save/CampaignRules.cs` (what a failed campaign resets or keeps)
- `Assets/Scripts/Save/RunManagerCompany.cs` (campaign failure, history hooks, overnight commit, Abandon Expedition)
- `Assets/Scripts/Save/SaveIndicator.cs` (the guild-seal save mark)
- `Assets/Scripts/Save/ExpeditionPlayerSave.cs` (stamina, mana, statuses; the "Press any key to resume" gate)
- `Assets/Editor/CompanyCheck.cs`, `Assets/Editor/CampaignSaveCheck.cs` (trials)
- `Documentation/Save/ARCHITECTURE.md`, this report

## 5. Files modified
- `SaveVault.cs` rewritten behind the same public API (v3 file, companies, background autosave, sealing).
- `TitleScreen.cs` rewritten (Continue, New Company, Load Company with details, rename, delete, damaged entries).
- Narrow lines in `RunManager.cs` (history hook after a campaign resolves; overnight commit in both night paths),
  `GameOver.cs` (Start Over begins a new attempt of the same company), `GameSettings.cs` (Save & Return to Title,
  Save & Quit to Desktop, Abandon Expedition, a visible error when a save fails).
- Trials adjusted to companies: `SaveCheck.cs`, `TitleCheck.cs`; save-overhaul checks added to `EcologyCheckResume.cs`.

## 6. Save data structure
`company.save` (JSON, version 3): game, version, savedAt, scene, run (RunManager fields), items (by name), prefs (every
company store as key/kind/value), companyId, revision, meta (name, leader, created, last played, location, status,
campaign/day/quota, highest campaign, playtime, damaged flag), transactions (bounded at 512), history, check (hash of
the file's own text with the check left empty). `company.meta.json` repeats the meta for the menu so the list never
parses whole saves.

## 7. Migration behaviour
A legacy `dungeon.save` (v1 or v2) is imported once into a company named "The First Company". First a copy of every
legacy file is written to `Saves/migration-<stamp>/` and checked by SHA-256 (`SHA256SUMS.txt`); the original is never
modified; its hash goes into the profile so importing again does nothing (CompanyCheck, SV25: "importing again changes
nothing", "the original save is untouched", "a verified copy of every old file was made first").
Not yet done: the person's real save has not been migrated by a game run, because the exe was not rebuilt.

## 8. Company isolation verification (Test A)
CompanyCheck (SV25, 45 checks, 0 failures): two companies with different campaign, gold, reputation, camp level,
character name, appearance and expedition records, switched back and forth three times with nothing crossing; a new
company starts with nothing of the other; every unload step was found; transactions are per company; rename, delete
(moved to `.deleted`, not erased) and duplicate-name refusal; account settings never enter a company. TitleCheck (SV21,
16/0): New Company makes a second company and keeps the first; Save & Return to Title writes before leaving.

## 9. Campaign success and failure verification (Tests F, G)
CampaignSaveCheck (SV22, 26/0): three campaigns won in a row, each reward paid once although the verdict is asked three
times and survives a relaunch; each next campaign starts on day 1 of 3 with the quota from the existing formula
(100, 140, 196, 274). Failure at campaign 4: quitting on the Game Over screen does not undo it; Start Over keeps the
company, resets per CampaignRules (gold, purchased stat bonuses, pack, worn gear with a new starting kit, cargo,
temporary effects) and keeps guild standing, camp, adventurer and history (3 won, 1 failed, attempt 2, highest 4); a
second press and a relaunch apply nothing. DeathCheck (SV26, 13/0) and StakesCheck (SV27, 22/0) still pass.

## 10. Expedition restoration verification (Tests B, C, D)
EcologyCheck.Quit / .Resume (SV23 7/0, SV24 19/0), two separate Unity processes: the night is committed and written the
moment it is spent; the game is closed at night on day 2 inside the dungeon; after relaunch, Continue opens the same
dungeon (same seed, rooms fingerprint, day, hour, position), creatures alive/dead/wounded as left with their harvest
rights, picked-up loot not back, broken props still broken, dropped and chest-spilled things lying where they were,
stamina 40 and mana 30 restored (not refilled), a status back with only its remaining time, the resume pause raised
once and released. Death is applied once (DeathCheck). Traps and ambushes across a resume are covered by TrapCheck and
AmbushCheck.Quit/Resume (see section 14 for what ran).

## 11. Multiplayer verification
Not tested. Multiplayer is on hold by the person's decision (2026-12-15). The design is host-owned: guests never write
company files (every write path checks `DungeonParty.Guest`), the resume pause does not hold a party session. No
two-player run was made.

## 12. Recovery verification (Tests H, I)
CompanyCheck (SV25): a write cut at each of five points (temp file, half-written file, validation, rotation,
replacement) is never reported as saved and the company still loads at a consistent day; a damaged primary falls back
to the newest backup and the player is told; with the primary and two backups damaged the third is used; with every
copy damaged nothing is replaced, the company is listed as damaged and every damaged file is kept; an interrupted
creation leaves nothing behind; an older snapshot can never overwrite a newer save. SaveCheck (SV20, 22/0).

## 13. Performance measurements (Test K)
A large company (200 campaigns, 400 species, 300 items, 500 transactions, 255 KB): capture on the main thread 10-11 ms,
write and verify 26-30 ms (on a worker thread for ordinary and periodic saves), a whole synchronous save 42-44 ms, load
17-21 ms (SV19, SV25). An ordinary company file is about 90 KB (93 KB in the Ecology trial, mid-expedition).
Periodic autosave every 30 s and batched saves write in the background; critical saves (overnight, death, campaign,
leaving) are written at once.

## 14. Tests passed
SV25 CompanyCheck 45/0, SV20 SaveCheck 22/0, SV21 TitleCheck 16/0, SV22 CampaignSaveCheck 26/0, SV23 EcologyCheck.Quit
7/0, SV24 EcologyCheck.Resume 19/0, SV26 DeathCheck 13/0, SV27 StakesCheck 22/0. (Final regression list after the merge
with master is added at the end of this report.)

## 15. Tests failed or blocked
- CampaignCheck (SV28): 3 failures, all about Hollowdeep contracts and the Hollowdeep destination ("the board offers
  Hollowdeep work", "the expedition is the Hollowdeep Mines", "mineral deposits are there to be found"). The same three
  fail on master without this work (SV29, master ba031ae1, 22 checks, 3 failures), so they are not caused by it; the
  other 19 checks, including "everything the campaign earned is in the save", pass on both.
- Multiplayer (Test L's two-player part): blocked by the on-hold decision.
- Boss persistence (Test E): not implemented, see 16.

## 16. Remaining limitations
- (Fixed 2026-12-21, BossSave.cs, trial BossResumeCheck.) A felled boss was not kept across a mid-expedition resume: the dungeon is rebuilt from its seed and the boss's
  `plan.defeated` is not in the expedition record, so after Continue the throne's boss can stand again (and a mid-fight
  boss comes back at full health). Fixing it needs boss-side changes (KistaSovereign, IronColossus) to accept a
  "fallen" state after the rooms are rebuilt; setting the flag before the rebuild would change the room layout.
- Company difficulty: difficulty in DUNGEON is chosen per expedition at the camp's expedition table, so a company
  records "Standard" and the new-company page says so.
- The company page shows the leader's name, not a live character preview.
- Abandon Expedition is in the pause menu (solo, in the dungeon, two presses) and ends the expedition as a fall by the
  same DeathRules (trial: AbandonCheck, 22/0, 2026-12-21).
- Cloud saves are not implemented; the folder layout (one folder per company, a revision and a hash per file) is meant
  to make it possible later.
- The release exe has not been rebuilt, so none of this is in the playable build yet.

## 17. Recommended future improvements
1. Boss state in the expedition record (defeated, phase, health), applied after the rebuild.
2. A trial for Abandon Expedition and for Save & Quit to Desktop from the dungeon in a built player.
3. Migrate the person's real save once the exe is rebuilt, from the verified backup, and check the result in the
   company list.
4. Two-player persistence trials when multiplayer is resumed.
5. Cloud sync on top of the per-company folders (newest revision wins, conflicts shown to the player).

## Addendum: final regression after merging master (ba031ae1) into save/companies
SV30 CompanyCheck 45/0, SV31 SaveCheck 22/0, SV32 TitleCheck 16/0, SV33 CampaignSaveCheck 26/0, SV34 DeathCheck 13/0,
SV35 StakesCheck 22/0, SV36 TrapCheck 50/0 (includes traps kept across a creature-save resume), SV37/SV38
AmbushCheck.Quit/Resume 2/0 and 9/0, SV39/SV40 EcologyCheck.Quit/Resume 7/0 and 19/0. CampaignCheck: the same three
Hollowdeep failures as master (SV28 on the branch, SV29 on master).

## Addendum 2: the boss across a resume (test E), 2026-12-21
`Assets/Scripts/BossSave.cs` keeps, in the expedition's record: whether the boss fell, where the body lies, whether its
rewards (and a variant's) were laid, the harvest record of the body and which variant it was. It is laid back after every
day has been grown again, so it cannot change the plan. Rewards not yet laid when the game closed are laid once after the
resume. A fight that was not finished starts over at full health, as when the hall is left empty.
BossResumeCheck (Quit and Resume in two Unity processes): the Sovereign fallen (CF01/02), carved (CF03/04), closed while
falling (CF05/06), closed mid-fight (CF07/08); the Iron Colossus fallen (CF11/12) and carved (CF13/14). Resumes 9/0 each
(mid-fight 3/0). Regression: EcologyCheck.Quit/Resume 7/0 and 19/0, BossVariantCheck 30/0, PhaseXColossus 29/0, TorchCheck 9/0.
CampaignCheck's three Hollowdeep failures were the trial's: it only chose the Hollowdeep when started with
`-destination hollowdeep`. It now chooses it itself: 23/0 (CF15).

## Addendum 3: Abandon Expedition and a fall left on the screen, 2026-12-21
AbandonCheck (22/0) covers the two presses, the cost by DeathRules, high stakes, and a game closed half way. It found two
faults, both fixed: (1) Continue took up the stored expedition even when a fall was pending, so closing the game on the
death screen and pressing Continue undid the death (`ExpeditionSave.Scene` now ends that expedition and the camp applies the
fall); (2) abandoning again while the camp was loading spent a second day. The warning now names the pack at high stakes.
