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
