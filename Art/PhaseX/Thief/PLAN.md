# Thief class plan (Agent 1, 2026-12-16)

Person's ask: "make a thief class too and fully elaborate on it". Builds on what exists: the Dagger (Loadout/Dagger,
MovesDagger), DEX ("sword and dagger damage"), Shadow Arts abilities (shadow_step, smoke_veil, ambush), sneak noise
(NoiseKind.Sneak), creature sight (MonsterSenses: light and AbilityCaster.Veiled), AbilityCaster.Unaware(m).

Steps, each committed:
1. Preset: StartingPreset.Thief (appended). Starts with Ambush; gear Dagger, Shadow Leathers (new garment), Lockpicks,
   Smoke Bombs. SkillsPanel preset card. MusterMenu/GuestTrade bounds.
2. ThiefArts (passives, Thief preset only): backstab x2.5 from behind or unaware with a dagger; crit chance 10% + 1%/DEX
   for x1.75 (always on backstab); evasion: 20% of blows only graze (25%) in light armour; stealth: crouched and still in
   shade, creatures see you at 55% range and your steps are half as loud. Hooks listed in Dungeon-claims.md.
3. ThiefTools: lockpicking minigame on locked chests/doors (no key spent), pickpocket an unaware creature from behind
   (gold or a material), throwable smoke bomb, caltrop trap (roots and bleeds), poison coat for the blade (damage over
   time). New Shadow Arts abilities where they fit (Vanish, Throwing Knives, Poisoned Blade).
4. Notoriety and talents: deeds (backstab kills, picks, locks) earn notoriety; every 10 is a talent point. Tree of three
   branches (Shadow, Blade, Larceny), 3 tiers each; ThiefPanel shows it (journal or skills tab), plus a stealth eye on
   the HUD (hidden, seen, hunted).
5. Guild and camp: a Fence at the guild (sells thief kit, buys valuables at a better rate for Thieves), Burglary
   contracts if GuildContracts allows; camp Thief's den tie-in (training facility discount?).
6. Balance trial against Knight/Mage/Priest (damage per stamina, survivability), ThiefCheck, photos, rebuild.
