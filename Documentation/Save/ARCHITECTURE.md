# DUNGEON save system: architecture and data contracts

Lead: save-system worker (branch `save/companies`, worktree `.SVWork`). Started 2026-12-21.
Rule of the whole system: **the player can leave whenever they want, but cannot undo what happened.**

## 1. Audit summary (2026-12-21, master 6d3b20d9)

What already works and is kept:
- `SaveVault` (Phase X 31): one versioned file (v2) holding RunManager's campaign (items by name) plus a copy of every
  PlayerPrefs progression store; checksum; write to `.tmp`, read back, `File.Replace` with one `.bak`; damaged files set
  aside as `.corrupt-<stamp>`; stores are only filled from the file when missing (never rolls newer progress back).
- `ExpeditionSave` / `CreatureSave` / `TrapSave` / `AmbushLedger`: an expedition left in the middle is rebuilt from its
  seed day by day, checked against a room fingerprint, then loot, fixtures, carts, creatures (with harvest rights), traps
  and ambushes are laid back over it. This is the foundation for dungeon persistence; it is extended, not replaced.
- `RunManager` death path (RR-001): a solo death is written before the death screen; a relaunch applies it once.
- `RunManagerStakes`: game over on a missed quota is written before the cinematic and survives relaunch.
- `GuildStanding.Transaction`, `CharacterSkills.AwardCampaign(token)`: campaign rewards keyed by a cycle token.
- `SaveMigration` (RR-003): DefaultCompany -> Xero Studios folder copy with SHA-256 checks. Kept as is.

What is missing or vulnerable:
1. One save only. Every progression store is a global PlayerPrefs key, so a second character would share it.
2. `TitleScreen.NewGame` is the only "unload": it misses ThiefLedger/Armory/FirstSteps from the file, never clears
   the per-expedition keys `Dungeon.Difficulty|Modifiers|Objective.{dest}.{expedition}`, PopulationLedger.nights,
   ExpeditionSave.pending, AmbushLedger/TrapLedger books, DungeonParty.soloState, ContractTracker fields, DayClock.
3. `Stores()` misses `S.Thief`, `S.Armory`, `S.ArmoryLegacy`, `S.FirstSteps` and the per-expedition keys above, so
   a restored save loses thief talents, the starting-armory claim (=> a second free kit) and the expedition's tier,
   modifiers and objective.
4. One backup only; no revision number; nothing stops an older write landing after a newer one.
5. Missed quota = game over = `NewGame` (the whole character is set aside). The spec wants the company kept, a
   configurable reset, and history.
6. No company history, no lifetime statistics, no playtime.
7. Overnight (`StayOvernightAtCaravan`) is not a transaction: a crash between `Grow()` and the next save loses the
   night or (after resume) can grow again; no id.
8. Pause menu is the Settings panel with "Quit to title"/"Quit to desktop"; desktop quit saves only through
   `Application.quitting`. No save indicator. Autosave every 120 s, synchronous.
9. Multiplayer: host-owned. Guests never write (`DungeonParty.Guest` guards). On hold by the person since 2026-12-15.

## 2. Layers and where they live

```
<Saves root>                          SaveVault.Folder  (editor: <project>/Library/DungeonSaves, build: persistentDataPath/Saves)
  profile.json                        ACCOUNT  (CompanyStore.Profile): last company, legacy import record, lifetime account stats
  dungeon.save[.bak]                  LEGACY v2 single save: read once by migration, never written or deleted again
  migration-<stamp>/                  verified copy of every legacy file made before migration (SHA-256 listed)
  Companies/<companyId>/
    company.save                      PRIMARY (SaveFile v3)
    company.save.bak1 .bak2 .bak3     three rotating verified backups (bak1 newest)
    company.save.tmp                  staging file
    company.meta.json                 small header for the company list (rebuilt from the primary when missing)
    company.save.corrupt-<stamp>      damaged files set aside, never deleted
```
Account settings stay in PlayerPrefs exactly as today (GameSettings, Mix.*, FX.*, Controls.*, Hud.*, GameOver.Seen).

## 3. Contracts

### 3.1 SaveFile v3 (SaveVault.SaveFile)
Fields of v2 (`game, version, savedAt, scene, run, items, prefs, check`) plus:
- `companyId` (32 hex, `Guid.N`), `revision` (long, +1 per write, never reused), `meta` (CompanyMeta),
  `transactions` (committed transaction ids, newest last, bounded to 512), `history` (CompanyHistory).
v2 files migrate to v3 by `SaveVault.Migrate` (fills id/meta/revision from the run). Unknown future versions are refused.

### 3.2 Company identity and the working stores
- The company file is **authoritative**. PlayerPrefs company stores are the **working copy of one company at a
  time**, tagged by `Dungeon.Company.Owner = <companyId>` (an ACCOUNT key).
- Activate(company): if the owner tag already names it, the old rule holds (stores newer than the file are kept, as
  after a crash between a store write and the file write). Otherwise `CompanyRuntime.Unload()` wipes every company
  store and static cache, then the file's stores are written verbatim and the tag is set.
- `CompanyRuntime.Unload()` is the single list of everything company-scoped in memory. New systems that keep
  company or expedition state in statics must add their reset there (or expose one it can call).
- Per-expedition dynamic keys (`Dungeon.Difficulty.{d}.{e}`, `Dungeon.Modifiers.{d}.{e}[.set|.<mod>]`,
  `Dungeon.Objective.{d}.{e}`) are carried in the file for the current expedition only (SaveVault.ExpeditionKeys).

### 3.3 Atomic write (CompanyStore.Write)
capture on the main thread -> revision = last+1 -> serialize -> write `.tmp` with `Flush(true)` -> read back and
`Valid()` -> rotate `bak2->bak3, bak1->bak2, primary->bak1` -> `File.Move(tmp, primary)` -> meta.json -> done.
A write whose revision is not above the last written revision of that company is dropped (stale snapshot).
Failures are classified (`storage` for disk full, `io`, `invalid`) and never reported as success.

### 3.4 Load and recovery (CompanyStore.Read)
Candidates: primary, `.tmp` (only if valid and newer: an interrupted swap), bak1..3. The newest **valid** revision wins.
Every invalid candidate is set aside as `.corrupt-<stamp>`. If nothing valid remains the company is listed as
**Damaged** and is never silently replaced by an empty company. The player is told in one sentence what happened.

### 3.5 Transactions (SaveVault.Commit)
`Commit(id, apply)`: if `id` is in the file's committed set, nothing happens; otherwise `apply()` runs, the id is
recorded and the company is written immediately. Ids: `night:<expedition>:<day>`, `death:<expedition>:<n>`,
`campaign:<cycleToken>`, `fail:<cycleToken>`, `return:<expedition>`. Existing tokens (`cycleToken`,
`GuildStanding.Transaction`, `CharacterSkills.AwardCampaign`) remain and are honoured.

### 3.6 Campaign failure rules (CampaignRules.cs, one table, separate from DeathRules)
Reset / Kept per category, defaults as in the spec section 15. Categories the spec does not name (camp facilities,
warehouse, caravan fittings, guild reputation/rank, contracts, appearance purchases) are **Kept** (established
behaviour: none of them were reset by the old campaign reset) and listed for review in REPORT.md.

## 4. Ownership (who edits what)
| Area | Files | Owner |
|---|---|---|
| Core vault, file format, store list | SaveVault.cs, Save/CompanyStore.cs | lead |
| Company switching, unload list | Save/CompanyRuntime.cs | lead |
| Title, company list, creation | TitleScreen.cs, Save/CompanyMenu.cs | lead (UI) |
| Campaign rules, history | Save/CampaignRules.cs, Save/CompanyHistory.cs; narrow lines in RunManager.cs | lead |
| Expedition transactions | narrow lines in RunManager.cs (overnight), ExpeditionSave.cs | lead, announced in claims |
| Save indicator, pause menu | Save/SaveIndicator.cs; narrow lines in GameSettings.cs SettingsMenu | lead |
| Game over hand-off | GameOver.StartOver (one line) | gameover worker informed |
Other workers' files are touched only through narrow claims in `Dungeon-claims.md`.

## 5. Multiplayer (designed, not exercised: multiplayer is on hold)
The host owns the company file. Guests never write a company (existing `DungeonParty.Guest` guards stay). Per-guest
character records will live in the host's company under `characters[]` keyed by a stable player id (platform id when
one exists, otherwise a generated id stored in the guest's own profile.json), never by display name or connection id.
No two-player test is run in this work; the report says so.

## 6. Cloud (not implemented)
CompanyStore is the only class that touches disk; a cloud layer would sit beside it and compare `revision` and
`companyId` before replacing anything. Nothing claims cloud sync works.
