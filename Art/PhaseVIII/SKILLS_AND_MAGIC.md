# Skills & Magic (Phase VIII+ Parts W, X, Y, Z)

Status as of 2026-12-14. "Tested" means a named suite ran and passed; the log is named.

## How to play it

- Skill Shards are violet crystals found in deep treasury rooms. Carry one out, then open the menu at the guild to redeem it (or sell it if you already know the ability).
- **K** opens the Skills & Magic menu. A new character chooses Knight, Mage or Priest once.
- **1, 2, 3, 4** cast the four equipped abilities. Abilities work in the dungeon only.
- Loadouts change at camp or the guild, not in the dungeon. Abilities are bought in the guild, from the same menu, with gold.
- The old debug travel keys moved from 1/2/3 to **Ctrl+1/2/3** so they no longer collide with the ability slots.

## Code

| File | Role |
|---|---|
| `Scripts/AbilityDefinition.cs` | `AbilityDefinition` data and `AbilityLibrary` with all 18 abilities and their numbers |
| `Scripts/CharacterSkills.cs` | Preset, learned abilities, four slots. Saved in PlayerPrefs until a save system exists |
| `Scripts/CombatMagic.cs` | Mana, cast windows, Iron Guard and Divine Barrier on `CombatController` |
| `Scripts/AbilityCaster.cs` | Input, requirements, casting, every ability's effect, the ability HUD |
| `Scripts/SpellEffect.cs` | Projectiles, lingering areas (Gravity Well, Consecration), lightning arcs, flashes |
| `Scripts/MonsterMagic.cs` | Slow and collision-checked drag on `MonsterBrain` |
| `Scripts/SkillsPanel.cs` | The menu |
| `Scripts/SkillShards.cs` | Shard lookup, placement pick, redeem and duplicate sale at the guild |
| `Editor/SkillShardBuild.cs` | Builds the 14 shard items, crystal pickup, icons (`Resources/Loadout/Shards`) |
| `Editor/SkillsCheck.cs` | `SkillsCheck.Rules` (edit mode) and `SkillsCheck.Casting` (Play Mode, combat lab) |

Edits to existing files: `CombatController.ResolveIncoming` passes damage through the ability protections; `MonsterBrain.Go` multiplies speed by `Chill`; `PlayerAttack` adds the caster and menu; `InventoryPanel` stays shut while the skills menu is open; `RunManager` debug travel needs Ctrl.

## Tests

- `Art/PhaseX/Logs/SK01-Rules.log`: 23 checks, 0 failures. Library shape, preset once only, hybrid learning, slot swap, no duplicates, no buying outside the guild, save and reload.
- `Art/PhaseX/Logs/SK02-Casting.log`: 18 checks, 0 failures. Shield Bash (damage, posture 48 on a Scavenger, stamina, cooldown), Arcane Bolt (mana, hit, stopped by a wall), Frost Nova slow, Healing Light (refused at full, heals without overheal), interrupted cast refunds half, mana recovery waits then is slow.
- `SK07-ShardPlacement.log`: 4 checks, 0 failures. 40 seeds x 3 days: 94 shards in 219 deep treasuries, all learnable, all from the treasury roll.
- SK01 now also covers shards: redeem only at the guild, duplicates refused and sellable, purchase rules (34 checks).
- Regression after the change: `SK03-RegressionProof.log` (PhaseIIITest.Proof 15/0), `SK04-RegressionReserves.log` (PhaseIIITest.Reserves 9/0). Also `SK06-RegressionStrata.log` (PhaseIIITest.Strata, 100 seeds, 101/0) after shards were added to generation.

## Not done, and why

- **Resurrection** is listed but cannot be learned: there is no incapacitation or revival system to build on.
- **Purification** only clears slowing, because there are no status effects yet.
- **Networked magic**: guests cannot cast. Abilities resolve on solo and host only. Healing a guest from the host has not been rehearsed across processes.
- **Animation**: casts borrow existing clips (Cross, Haymaker, Draw, BoxGuard). No authored casting poses.
- **Starting gear**: only the Knight gets items (Wayfarer, Ward). Staff, mace, holy symbol, robes, vestments and armour are not modelled.
- **Attributes**: each ability names the attribute it will scale with, but attributes do not exist yet (Part AA).
- **Skill Shards**: only deep treasuries hold them so far (not secret rooms, monsters or bosses). The crystal is a generated mesh, not a Blender asset.
- **Guild merchant**: buying works from the menu inside GuildScene; there is no merchant character or station yet.
- Not yet exercised by a test: Whirlwind, Power Strike, Phantom Step, Iron Guard, Piercing Thrust, Fireball, Chain Lightning, Gravity Well, Blink, Consecration, Divine Barrier, Mass Heal, Purification. Not played by hand.

# Attributes and campaign progression (Part AA)

- The **Character** tab in the K menu shows the seven attributes (base 10 each), points to spend, and the derived numbers. Plan with + and -, see the preview, then Confirm or Cancel. Closing the menu discards an unconfirmed plan.
- Every **successful quota campaign** (resolved at the guild) grants 5 points, once per campaign. Failed campaigns grant nothing; replaying the same resolution grants nothing.
- At the guild, all points can be redistributed for 150 gold. It returns exactly the points allocated.
- Bonuses follow capped curves (`CharacterStats.cs`): VIT up to +80 health, END up to +60 stamina, INT up to +80 mana and +60% arcane, FTH up to +60% divine and healing, STR up to +12 weapon damage and +40% martial abilities, DEX up to +9 sword or dagger damage (never attack speed), CON up to +30 lb carry.
- Attribute bonuses sit beside the existing guild upgrades (vitality, carry, combat): neither overwrites the other. Guild upgrades still reset on death as before; attributes do not.
- Code edits: `Health.SetAttributeHealth`, `CombatController.StaminaBonus/ManaBonus/PhysicalBonus/FinesseBonus`, `Inventory.attributeMaxWeight`, and a campaign token in `RunManager` that rewards each campaign once.
- Tests: SK01 51/0 (adds award once, failure gives none, over-allocation and negatives refused, respec cost and conservation, caps, the real `RunManager` resolution path); SK02 24/0 (allocated points raise live health, stamina, mana and carry; reset removes them). Regression: PhaseIIITest.Expedition 25/0 (`SK08`), Proof 15/0.
- Not done: character name; guests in multiplayer are not rewarded on their own machines yet; no save system beyond PlayerPrefs.

# Guild station (Part AB)

- The **Spellwright's Lectern** stands with the other guild stations (built by `SkillMerchantStation.Ensure` on entering the guild). Clicking it opens the Skills & Magic menu in trading mode: buy abilities, redeem or sell Skill Shards, redistribute attributes. Opened with K, the menu can equip and allocate but not trade.
- Test: `SK09-Lectern.log` (SkillsCheck.Guild, Play Mode in GuildScene) 5/0.

# Networked magic (Part AE, item 143)

- A guest presses 1–4 as usual. Its own machine checks what it can (learned, mana, weapon, cooldown) and sends a `cast` order. The host carries it out with that guest's pawn: same checks, same targeting from the guest's reported view, same damage and healing.
- Mana now travels in the snapshot, and each guest's attribute points travel with its input, so the pawn's health, stamina, mana, carry and ability power match the guest's character.
- Fix: a guest's maximum health no longer counts its Vitality bonus twice when the host's value arrives.
- Test: two-process crew rehearsal `SK11-Crew-P0.log` and `-P1.log`. The guest allocates INT+5 (max mana 123 on its screen, matching the host), casts Arcane Bolt, and sees its mana drop 100 → 88. The host logs the cast as accepted. The rest of the rehearsal (combat, boss, return, guild sale) still passes.
- Gaps: the host trusts which abilities a guest has learned; a refusal on the host is not sent back (the guest only sees its mana unchanged); the guest sees no cast flash of its own.

# Developer tools and full-library test (items 153, 161)

- **F6** (editor and development builds only) opens the skill and progression debug panel. It works only on a sandbox character kept in its own save slot (`Dungeon.Character.Skills.Sandbox`), so nothing granted there reaches the real character. It can learn abilities, reset cooldowns, refill stamina and mana, spawn the next Skill Shard, grant 5 points, simulate a campaign and repeat it (to check deduplication), and shows whether each equipped ability's requirement is met.
- `SkillsCheck.Library` (`SK12-Library.log`, 50/0) casts every ability that SK02 does not cover on a fresh Scavenger: Whirlwind, Power Strike, Piercing Thrust, Fireball, Chain Lightning, Gravity Well, Consecration, Iron Guard, Divine Barrier, Mass Heal, Purification, Phantom Step and Blink. Each is checked for exact cost, cooldown and effect. It also checks that 10 INT raises Arcane Bolt from 14 to 18 damage, and runs the F6 tools.
- Not checked: Purification's effect (no slow source in the lab); animation, sound and visuals by eye.
