# Weapon scaling and Starting Armory: stage 1 audit

This audit covers Agent 2's share of the *Character Progression, Attribute Scaling, Skills, Talents, Professions and Starting Armory* spec:

- Part II (sections 4 to 10)
- Sections 30 to 37 and 42, 43, 46, 50 and 53 to 58
- Validation sections 60, 61 and 64

Agent 1 owns:

- the attributes themselves
- classless skills, talents and professions
- Identify

Agent 3 owns the models.

The audit was read from master at 4406626 on 2026-12-16.

## What exists and is reused

| Spec need | Today | Reuse / change |
|---|---|---|
| Seven attributes with diminishing curves | `CharacterStats` (STR, DEX, VIT, END, INT, FTH, CON). Each starts at 4, with 3 points to spend and 3 per campaign. Bonus = cap x (1 - e^(-points/6)). | Keep. Agent 1 owns it. The STR and DEX weapon damage bonuses (caps 12 and 9) are the "attribute damage bonus" that the spec multiplies by a grade. |
| Weapon damage | `CombatController.Apply`: power = weapon.damage + run bonus + gear bonus + `AttributeDamage`. `AttributeDamage` adds the full STR bonus to every weapon, plus the DEX bonus only for the Sword and Dagger classes. | **Conflict with section 7.** Replace it with a per-weapon grade formula, kept at full precision. Run and gear bonuses stay. |
| Scaling grades | None. | New central table (S 1.00, A .85, B .65, C .45, D .25, E .10, None 0), adjustable in one place. Each item gets STR, DEX, INT and FTH grades. |
| INT and FTH on weapons | Staff (+20% arcane) and Holy Symbol and Mace (+20% / +10% divine) multiply ability power. | Keep these as ability multipliers. INT and FTH weapon contributions get their own flat curve (section 9) and are never the ability percentage. |
| Item definition | `ItemDefinition`: id, name, rarity, slot, weight, value, weapon class, two-handed, damage, speed, reach, defense, blockBonus, durability, clash, moveset, arcane/divine. | Extend it with: four scaling grades, an enhancement field (section 10, data only), starting cost, Starting Armory eligibility, armor class, stamina and posture multipliers, and requirements. Stable ids are already used for saves. |
| Weapon handling | Per-attack data lives in `CombatMoveset` assets. There are 9 movesets: Sword (default), Dagger pair, Greatsword, Mace, Spear, Warhammer, Battleaxe, Longbow and Staff. | The 20 starter weapons reuse these 9 movesets through **tuned copies**: damage scale, posture scale, recovery, speed, reach, stamina and parry ability differ per weapon. No new animation is needed. |
| Weapon classes | None, Sword, Dagger, Greatsword, Mace, Polearm, Hammer, Axe, Bow. | Enough for families. Katana, rapier, scimitar and the other new swords are Sword-class items with their own data. |
| Armor | `GearSlot` has Head, Chest, Legs, Hands (= Arms) and Feet. Armor `defense` is a fraction; the sum is capped at 0.8. Durability and broken scaling exist. There are four chest garments (Hauberk, Robe, Vestment, Leathers) and three four-piece sets (Head, Chest, Hands, Feet). | Six starter sets become **pieces** (Head, Chest, Hands, Legs, Feet) that can be worn mixed. The Legs slot exists but nothing uses it yet. Armor class (Unarmored, Light, Medium, Heavy) adds stamina and mobility trade-offs. Heavy armor never blocks casting. |
| Carry weight | `Inventory.MaxWeight` = 50 base + Constitution + bonuses. Every carried item counts once, equipped or not. | Matches section 36 already. The Armory shows it. |
| Durability | Item `durability` and instance `wear`. A broken item is scaled by `brokenScale`. | Initialized at creation, saved with the item. |
| Character creation | `SkillsPanel` asks for a **preset** once (Knight, Mage, Priest, Thief). `CharacterSkills.ChoosePreset` grants that preset's fixed gear and ability. It refuses a second choice. | **Conflict with sections 30 and 37.** Gear and skill are tied to the preset. Replace the grant with the **Starting Armory**: a 75-credit budget, a free pick, an explicitly chosen starting skill, and a one-time grant guarded by a campaign token. Presets become suggestions that fill the Armory. The preset choice itself is Agent 1's. |
| Saves | Items save by id with quantity, wear and equipped state. `CharacterSkills` saves attributes, learned skills, loadout and preset. | Add an armory-claimed token and the chosen kit. Old characters who already have gear keep it and are never given a second kit (migration). |
| Death | `RunManager`: falling in the dungeon loses persistent run bonuses (carry, max health, payout) and returns you at full health. Attributes, skills and equipment are kept. | Make these rules configurable for each item in section 55, defaulting to today's behaviour. Starter gear can't be claimed again through death. |

## Gaps to build (in order)

1. **Scaling foundation:** the grade table, item grades, and `WeaponDamage(item, stats)` as the single calculation used by combat, tooltips and the Armory. Tests come with it.
2. **Equipment data:** 20 starter weapons, the Wooden Shield, arrows, and 6 armor sets as pieces, each with cost, weight, durability, handling and requirements. Starter weapons reuse existing models until Agent 3's are ready.
3. **Starting Armory:**
   - The screen at character creation, with the budget and weight.
   - Hand compatibility: a two-handed weapon can't take an off-hand item.
   - The optional starting skill from a short basic list.
   - A one-time grant.
   - A preset fills a suggestion.
4. **Tooltips:** base damage, grades, each contribution, total, weight and durability, all from the same calculation.
5. **Persistence and death:** configurable per-category rules, a migration for existing characters, and no duplication on reload, death, scene change or repeated confirmation.
6. **Balance:** a measured comparison of damage per hit, damage per second, stamina per hit, posture and reach across the 20 weapons and builds. Each weapon gets its own job.

## Shared with Agent 1

- I will **read** `CharacterStats` (the STR and DEX weapon bonus curves) and not change it.
- New INT and FTH weapon curves go in my `WeaponScaling` file.
- Starting skills: the Armory offers basic skills from `AbilityLibrary`. Skills from Agent 1's rework (Second Wind, Basic Identify, Quickstep) are added when they exist.
- The preset screen in `SkillsPanel` is shared. I'll ask before changing it.
