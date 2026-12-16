# Stage 1 audit: classless progression (spec Art/PhaseX/CharacterProgressionSpec.md)

Agent 1 (phase-viii) owns spec Parts I, III, IV, V, VI and section 44; stages 1, 2 (attributes only), 4, 5, 6.
Agent 2 owns weapon scaling (Part II), starter weapon/armour data and the Starting Armory; Agent 3 visual assets.

## What exists (2026-12-16, master 4406626)

| System | Where | State against the spec |
|---|---|---|
| Attributes | `CharacterStats.cs` | Seven attributes, base 4, 3 points at start, 3 per campaign. Curves cap*(1-e^(-p/6)). The spec's tiers match points 1/3/6/12 exactly: STR +2/+5/+8/+10 (cap 12), martial +6/16/25/35% (cap 40), VIT +12/31/51/69 (cap 80), END cap 60, INT mana cap 80 and arcane 60%, FTH divine 60%, CON +30 lb. **Gap:** DEX finesse tiers +1/+4/+6/+8 need cap 8 (cap 9 curve, clamped at 8). Dex attack +15% / move +12% already. Healing from Faith: divine power applies to healing abilities (check). |
| Presets | `CharacterSkills.ChoosePreset`, `StartingPreset {Knight, Mage, Priest, Thief}` | Give gear + one ability + 3 points. Nothing else is exclusive since a457679. **Gap:** presets cannot be modified before starting (Agent 2's Starting Armory covers that); the Thief name reads as a class (card text says it is a starting kit). |
| Active skills (abilities) | `AbilityLibrary` (50: 20 base + 30 advanced), `AbilityCaster`, `CharacterSkills` (4 hotbar slots) | Acquired by purchase at the guild Spellwright lectern (`SkillMerchantStation`) or by Skill Shards found in the dungeon (`SkillShards`), not by attributes. This already satisfies section 12 for abilities. **Gap:** no attribute prerequisites on abilities; utility skills (Identify, Lockpicking, Appraise) would take hotbar slots. |
| Talents | `ThiefLedger.cs` (32 talents, 10 branches), `ThiefArts.cs` effects, `ThiefPanel.cs` (U) | Every talent has an attribute requirement, but **any eligible talent can be learned with a point at once: violates section 12** (eligibility is not ownership). No discovery state, no acquisition source, single attribute only. Ten talents teach an ability at last rank (allowed: previously acquired talent as a source). |
| Identify | `ItemLore.cs` | A talent; identifies every unknown item at once from the Talents screen. **Gap (section 26):** must be an acquired active utility skill, a deliberate act per item with duration and mana cost, difficulty by item, partial identification, and a paid guild alternative. |
| Unknown items | `LootItemData.unknown/hiddenEnchant/hiddenName`, chest forged loot | Hides name and enchantment. No rarity/curse system to conceal beyond that. |
| Acquisition stations | `GuildUpgradeStation` + `GuildStationStockState` (per-cycle random stock), `SkillMerchantStation`, `Shrine`, chests, `SkillShards` | Reusable: per-cycle stock and chests are the sources for talents (section 12 asks to prioritise existing randomized upgrade stations). |
| Professions | none as objects | Talents already group into branches; professions should be descriptions computed from learned talents. |

## Conflicts and decisions

1. Talents gain states: Undiscovered, Discovered (locked or eligible by attributes), Learned. A point is spent only on a discovered, eligible talent.
2. Sources (no new mandatory systems): the guild's mentors offer a few talents each cycle for gold (reusing the per-cycle stock idea); dungeon chests sometimes hold a manual that discovers one; a preset discovers two suggested talents at the start (anyone can discover them elsewhere); a talent at its last rank may teach an ability.
3. Prerequisites become configurable lists: one or more attribute minimums, plus optional prior talents.
4. Utility skills (Identify, Appraise, and later others) are learned like talents but used from the Skills and Talents screen, not the 4 combat slots (section 29).
5. Identify becomes such a skill: pick an unknown item, 3 s study, mana cost, success by INT against the item's difficulty, partial result possible; the guild appraiser identifies for gold.
6. Professions are shown as a summary of learned talents (for example "Smith 2, Healer 1"); never a choice.
7. Talents with no working mechanic behind them are not added; the catalog is extended only where a hook exists, and the doc lists what is not done.

## Stages 2, 4, 5, 6 as built (Agent 1)

- Stage 2: attributes kept; Dexterity finesse damage capped at +8 (spec tiers). Weapon scaling is Agent 2's (6578592).
- Stage 4: `ThiefLedger` talents have states Undiscovered, Locked, Eligible, Learned (`StateOf`). Prerequisites are lists of
  attribute minimums plus earlier talents (`needs`, `after`). Spending a point needs discovery and every prerequisite.
- Stage 5: sources are the guild's mentors (three talents a campaign, seeded by cycle, for gold, only at the guild),
  a manual in about one dungeon chest in four (discovers one undiscovered talent, for the local opener), two suggested
  talents per preset (discovered, not learned), and talents that teach an ability at their last rank.
- Stage 6: 44 entries in 11 branches, 13 needing two attributes. Identify and Appraise are utility skills used from
  the U screen (no hotbar slot). Identify studies one find: 15 mana, 3 s (Rapid Analysis shortens), broken by a hit,
  chance from INT, Artifact Expertise and Relic Identification against the item's grade; a near miss names it but leaves
  the enchantment hidden. The guild appraiser identifies for 25 + 15 per grade gold. Critical hits: everyone 4%;
  Dexterity adds only with Critical Precision. Professions are a summary of learned talents by branch.
- Not built (no mechanic to hook yet): blacksmithing, alchemy, medicine supplies, cursed items, deciphering, cargo damage,
  most of the section 14 active skill list. These need those systems first.

## Profession systems (Agent 1, after the coordinator asked for the skipped ones)

- Guild Workbench (`Professions.cs`, beside the forge): Medicine (bandages, salves: anyone), Alchemy (healing draught,
  stamina tonic, mana philter, antidote, blade venom: needs the Brew Potion skill), Salvage (unworn weapon or armour
  into iron), Chaplain (lifts a known curse for 60 gold). Ingredients are carved parts by kind (hide, bone, soft part,
  crystal); crystal is Hollowdeep's.
- Remedies are used anywhere with H; Shift+H picks which. Bottom right shows the chosen one and any venom left.
- Curses: 3 in 10 veiled chest finds carry one (dull, frail, leaden). They act while worn, known or not; a clear
  identification (or Curse Detection, or the guild appraiser) reveals it; Curse Removal (FTH 6) or the chaplain lifts it.
- Ancient tablets: about one chest in four. Decipher (INT 6) reads one (4 s, 10 mana): it tells of an undiscovered
  talent and becomes a Translated Tablet worth three times as much.
- Smithing talents act on Agent 2's forge (Efficient Forging, Precision Forging), on mending (Master Repair) and on
  wear (Reinforced Craft); Metal Recovery on salvage.
- 63 talents and skills in 14 branches. Trial: ProfessionCheck.Run (guild, in play) 41/0.
