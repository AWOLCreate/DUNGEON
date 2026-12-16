# DUNGEON — Character Progression, Attribute Scaling, Skills, Talents, Professions & Starting Armory

## 1. Development Objective

Act as a senior RPG systems designer, Unity gameplay engineer, technical artist, and gameplay balancing specialist.

Expand DUNGEON into a comprehensive, classless RPG experience that encourages player-created builds, experimentation, specialization, hybrid builds, equipment discovery, and meaningful noncombat professions.

Develop and integrate the following systems:

- Seven-attribute character progression.
- Individual weapon attribute scaling.
- Universal active skill system.
- Universal passive talent system.
- Skill and talent acquisition.
- Advanced character masteries.
- Emergent professions.
- Starter weapon creation.
- Starter armor creation.
- Campaign Starting Armory.
- Character creation and equipment customization.
- Progression and equipment user interfaces.
- Save system integration.
- Multiplayer-compatible gameplay architecture.

Before implementation, thoroughly inspect the existing project, codebase, gameplay mechanics, assets, character rig, inventory, combat systems, upgrade stations, progression systems, and previous development phases.

Reuse existing functional systems wherever possible. Refactor conflicting implementations instead of creating redundant systems.

Do not remove functional mechanics from previous development phases without a legitimate technical reason.

Work autonomously, resolve non-destructive errors, test implementations continuously, and proceed through the development objectives systematically.

Do not consider a system complete simply because its data definitions, user interfaces, or placeholder assets exist. Systems must function during actual gameplay.

---

# PART I — CLASSLESS CHARACTER PROGRESSION

## 2. Fundamental Design Philosophy

DUNGEON must not follow a traditional class-based RPG structure.

Players should develop their own character identity through the attributes, equipment, skills, talents, and knowledge they acquire throughout a campaign.

Enforce the following rules:

- No class-exclusive skills.
- No class-exclusive talents.
- No class-exclusive weapons.
- No class-exclusive armor.
- No class-exclusive spells.
- No class-exclusive professions.
- No class-exclusive crafting recipes.
- No permanent restrictions based on character presets.
- No automatic assignment of professions based on attributes.
- No automatic acquisition of skills or talents through attribute investment.

Character presets are recommendations, not actual classes.

Presets may provide suggested:

- Starting attribute distributions.
- Starting equipment.
- Starting appearances.
- Initially learned abilities, if permitted by character creation rules.

Everything available through a preset must also be obtainable by characters who selected a different preset.

Players must be able to modify preset recommendations before beginning a campaign.

A player who starts as a warrior must be capable of eventually becoming an alchemist, mage, blacksmith, healer, archaeologist, treasure hunter, or any combination of these disciplines.

A character's profession should describe what they have become, not determine what they are allowed to become.

---

## 3. Primary Attribute System

Retain the existing seven primary attributes.

Preserve established attribute progression curves unless gameplay testing demonstrates a legitimate need for adjustment.

Attributes provide inherent statistical bonuses and determine eligibility for certain equipment, skills, talents, interactions, and advanced masteries.

Attributes do not automatically teach skills or talents.

### Strength (STR)

Strength represents physical power, force, and impact.

Statistical progression:

- Weapon damage scaling bonus: +2 / +5 / +8 / +10.
- Maximum weapon damage scaling bonus: +12.
- Martial ability effectiveness: +6% / +16% / +25% / +35%.
- Maximum martial ability effectiveness: +40%.

The weapon damage bonus is modified by each weapon's individual Strength scaling grade.

Strength primarily benefits power-oriented weapons, including:

- Standard swords.
- Broadswords.
- Greatswords.
- Axes.
- Warhammers.
- Maces.
- Heavy polearms.

Strength should also influence eligibility for physical skills and talents involving:

- Heavy attacks.
- Grappling.
- Environmental manipulation.
- Mining.
- Blacksmithing.
- Heavy lifting.
- Breaking guards.
- Physical stagger.
- Posture damage.

### Dexterity (DEX)

Dexterity represents precision, coordination, agility, and finesse.

Statistical progression:

- Weapon damage scaling bonus: +1 / +4 / +6 / +8.
- Maximum weapon damage scaling bonus: +8.
- Attack speed increases by up to +15%.
- Movement speed increases by up to +12%.

The weapon damage bonus is modified by each weapon's individual Dexterity scaling grade.

Dexterity primarily benefits finesse-oriented weapons, including:

- Curved swords.
- Katanas.
- Scimitars.
- Rapiers.
- Daggers.
- Sabres.
- Precision-oriented polearms.
- Bows.

Dexterity should also influence eligibility for skills and talents involving:

- Precision attacks.
- Critical strikes.
- Lockpicking.
- Trap disarming.
- Stealth.
- Monster carving.
- Surgical treatment.
- Evasion.
- Tool manipulation.

Remove any Thief-exclusive critical strike mechanics.

Convert those mechanics into universally obtainable Dexterity-based skills or talents.

Do not automatically grant critical strike talents through Dexterity investment.

Carefully evaluate Dexterity during combat balancing because its combination of damage, movement speed, and attack speed could make it disproportionately valuable.

### Vitality (VIT)

Vitality represents biological resilience and survivability.

Statistical progression:

- Base health: 100.
- Additional health: +12 / +31 / +51 / +69.
- Maximum additional health: +80.
- Maximum health from attribute investment alone: 180.

Vitality should influence eligibility for skills and talents involving:

- Injury resistance.
- Bleeding resistance.
- Survival.
- Emergency recovery.
- Pain tolerance.
- Disease resistance.
- Death prevention.
- Health-based abilities.

### Endurance (END)

Endurance represents sustained physical exertion.

Statistical progression:

- Stamina increases using the same proportional progression curve as Vitality.
- Maximum additional stamina: +60.

Endurance should influence eligibility for skills and talents involving:

- Sustained combat.
- Sprinting.
- Blocking efficiency.
- Climbing.
- Physical labor.
- Fatigue resistance.
- Resource gathering.
- Stamina recovery.

### Intelligence (INT)

Intelligence represents knowledge, analytical capability, magical understanding, and technical expertise.

Statistical progression:

- Mana increases using the same progression curve as Vitality.
- Maximum additional mana: +80.
- Arcane ability effectiveness increases by up to +60%.

Intelligence should influence eligibility for skills and talents involving:

- Arcane magic.
- Item identification.
- Item appraisal.
- Alchemy.
- Enchanting.
- Archaeology.
- Ancient languages.
- Medicine.
- Monster anatomy.
- Magical engineering.
- Research.
- Crafting knowledge.

Intelligence must provide meaningful value to players who do not intend to specialize in offensive magic.

### Faith (FTH)

Faith represents spiritual power, divine understanding, and religious knowledge.

Statistical progression:

- Divine ability effectiveness increases by up to +60%.
- Healing effectiveness increases by up to +60%.

Faith should influence eligibility for skills and talents involving:

- Divine magic.
- Healing.
- Purification.
- Blessings.
- Curse removal.
- Spiritual protection.
- Sacred rituals.
- Divine artifact research.
- Consecration.
- Undead-related abilities.

Faith should support offensive, defensive, supportive, and profession-oriented builds.

### Constitution (CON)

Constitution represents load-bearing capability and physical tolerance.

Statistical progression:

- Maximum additional carrying capacity: +30 lb.

With the established 50 lb base carrying capacity, maximum Constitution investment should provide 80 lb of carrying capacity before equipment, talents, or other modifiers.

Constitution should influence eligibility for skills and talents involving:

- Heavy equipment management.
- Loot transportation.
- Carrying incapacitated allies.
- Encumbrance management.
- Environmental tolerance.
- Expedition logistics.
- Cargo protection.
- Physical burden management.

### Attribute Distinctions

Maintain clear mechanical distinctions between Vitality, Endurance, and Constitution.

Vitality determines how much punishment a character can survive.

Endurance determines how long a character can sustain physical activity.

Constitution determines how effectively a character can manage physical burdens and transport equipment or loot.

Do not merge these attributes.

---

# PART II — INDIVIDUAL WEAPON ATTRIBUTE SCALING

## 4. Weapon Scaling Philosophy

Implement a flexible, data-driven weapon scaling system inspired by traditional action RPG attribute scaling.

Do not enforce a single scaling attribute across every weapon within a category.

Power-oriented weapons should generally favor Strength.

Finesse-oriented weapons should generally favor Dexterity.

However, individual weapons may possess different scaling characteristics even when they belong to the same weapon family.

For example:

- A conventional broadsword primarily benefits from Strength.
- A katana primarily benefits from Dexterity.
- A longsword may benefit equally from Strength and Dexterity.
- A magical sword may benefit from Intelligence.
- A consecrated sword may benefit from Faith.

Weapon scaling should encourage equipment discovery and player experimentation.

A weapon's usefulness should depend on how effectively it complements the player's build rather than solely on its rarity or base damage.

## 5. Scaling Grades

Introduce the following configurable scaling grades:

| Grade | Attribute Bonus Applied |
|---|---:|
| S | 100% |
| A | 85% |
| B | 65% |
| C | 45% |
| D | 25% |
| E | 10% |
| None | 0% |

These coefficients are provisional balancing values.

Store scaling coefficients centrally so they can be adjusted without manually editing every weapon.

Individual weapons should reference these scaling grades through their item definitions.

## 6. Default Weapon Scaling Configurations

| Weapon | Strength | Dexterity |
|---|---|---|
| Standard Sword | A | D |
| Broadsword | A | E |
| Longsword | B | B |
| Greatsword | S | None |
| Claymore | A | D |
| Shortsword | C | A |
| Katana | D | A |
| Wakizashi | E | A |
| Scimitar | E | A |
| Rapier | None | S |
| Dagger | E | A |
| Sabre | D | A |
| Twinblade | D | A |
| Battleaxe | A | D |
| Greataxe | S | None |
| Warhammer | S | None |
| Mace | A | E |
| Spear | C | A |
| Halberd | A | D |
| Glaive | B | B |
| Bow | E | A |

These are default weapon family guidelines, not permanent restrictions.

Individual weapons may override these configurations.

## 7. Weapon Damage Calculation

Calculate weapon damage using:

Final Weapon Damage = Base Weapon Damage + Strength Contribution + Dexterity Contribution + Other Applicable Attribute Contributions.

Each physical attribute contribution is calculated by multiplying its current weapon damage bonus by the weapon's corresponding scaling coefficient.

Example:

A longsword has:

- Base damage: 30.
- Strength scaling: B.
- Dexterity scaling: B.

A character has:

- Strength damage bonus: +10.
- Dexterity damage bonus: +6.

The calculation is:

30 + (10 × 0.65) + (6 × 0.65) = 40.4 damage.

Keep internal damage calculations at sufficient numerical precision.

Round displayed damage consistently without introducing calculation inconsistencies.

Do not automatically apply the full Strength and Dexterity bonuses to every weapon.

Hybrid weapons should reward hybrid investment, but they must not automatically outperform specialized weapons.

Balance weapons using their overall performance, including:

- Base damage.
- Attribute scaling.
- Attack speed.
- Attack recovery.
- Stamina consumption.
- Reach.
- Stagger.
- Posture damage.
- Blocking capability.
- Weight.
- Durability.
- Attack commitment.

## 8. Strength and Dexterity Combat Identities

Strength-oriented weapons should generally reward:

- Higher individual attack damage.
- Greater posture pressure.
- Greater stagger potential.
- Powerful charged attacks.
- Stronger guard-breaking capabilities.
- Higher attack commitment.

Dexterity-oriented weapons should generally reward:

- Faster attacks.
- Shorter attack recovery.
- Precision.
- Mobility.
- Counterattacks.
- Exploiting enemy openings.
- Critical strike opportunities through acquired skills and talents.

Neither attribute should inherently be superior.

Avoid making every Dexterity weapon fast or every Strength weapon slow. Individual equipment characteristics should remain configurable.

## 9. Unique Weapon Scaling

Support weapons with unconventional attribute scaling.

Examples:

| Unique Weapon | STR | DEX | INT | FTH |
|---|---|---|---|---|
| Executioner's Sword | S | E | None | None |
| Duelist's Sword | E | S | None | None |
| Royal Knight's Sword | B | B | None | None |
| Arcane Runeblade | D | C | A | None |
| Saint's Judgment | B | None | None | A |
| Heretic's Blade | None | B | B | B |

Additional attributes may contribute to weapon damage or unique weapon effects when appropriate.

However, Intelligence and Faith currently provide percentage-based ability bonuses rather than flat weapon damage.

Define separate configurable weapon contribution curves before applying Intelligence or Faith to direct weapon damage.

Do not incorrectly apply a +60% ability effectiveness modifier as a flat +60 weapon damage bonus.

## 10. Weapon Enhancement Compatibility

Design the scaling architecture to support future blacksmithing and enchanting systems that modify weapon scaling.

Potential enhancement paths include:

- Heavy: Improve Strength scaling.
- Keen: Improve Dexterity scaling.
- Balanced: Improve hybrid physical scaling.
- Arcane: Introduce or improve Intelligence scaling.
- Sacred: Introduce or improve Faith scaling.

These enhancements must not be automatically unlocked through attribute investment.

They should require appropriate acquired skills, talents, materials, crafting knowledge, NPC services, or equipment modifications.

Do not implement enhancement systems as free, unrestricted changes that undermine item discovery.

---

# PART III — SKILLS, TALENTS, AND MASTERIES

## 11. Progression Categories

Maintain four distinct progression categories.

### Attributes

Represent inherent character capabilities and statistical bonuses.

### Skills

Active abilities or specialized actions deliberately performed by the player.

Examples:

- Identify.
- Shield Bash.
- Lockpicking.
- Heal.
- Brew Potion.
- Arcane Bolt.

### Talents

Passive modifications that improve existing mechanics, provide conditional bonuses, enhance learned skills, or enable specialized interactions.

Examples:

- Expert Carver.
- Critical Precision.
- Rapid Analysis.
- Efficient Packing.
- Master Repair.

### Masteries

Advanced specializations that require significant investment, relevant prerequisites, and potentially additional acquisition conditions.

Masteries represent exceptional expertise without introducing exclusive classes or professions.

## 12. Skill and Talent Acquisition — Critical Requirement

Skills, talents, and masteries MUST NOT automatically become learned when a character reaches a required attribute threshold.

Meeting an attribute requirement only establishes eligibility.

Eligibility is not ownership.

Ownership is not necessarily equipment or activation.

Implement distinct progression states where applicable:

1. Undiscovered.
2. Discovered.
3. Locked.
4. Eligible for acquisition.
5. Learned.
6. Equipped or activated.

Players must independently acquire access to skills, talents, and masteries through meaningful gameplay.

Potential acquisition sources include:

- Randomized physical guild upgrade stations.
- Skill trainers.
- Profession mentors.
- Merchants.
- Skill books.
- Training manuals.
- Ancient scrolls.
- Dungeon treasure.
- Rare exploration discoveries.
- Boss rewards.
- Quest rewards.
- Crafting discoveries.
- Guild progression milestones.
- Hidden shrines.
- Rare NPC encounters.
- Previously acquired skill masteries.

Prioritize DUNGEON's existing physical randomized upgrade stations and integrate additional acquisition methods where they provide meaningful gameplay.

Do not introduce every proposed acquisition method as a separate mandatory system.

A player must actively discover, purchase, obtain, unlock, or learn an ability before using it.

For example:

A player reaches the Intelligence requirement for Identify.

The player does not automatically receive Identify.

The player must discover an appropriate source, meet its requirements, satisfy its acquisition cost, and learn the ability.

Two characters with identical Intelligence may possess completely different skills.

One may specialize in offensive magic while another becomes an artifact researcher and alchemist.

This distinction is essential for meaningful build diversity.

## 13. Acquisition Requirements

Skills and talents may have configurable prerequisites involving:

- Minimum attribute values.
- Multiple attribute requirements.
- Previously learned skills.
- Previously learned talents.
- Character progression milestones.
- Guild progression.
- Gold.
- Materials.
- Training.
- Rare discoveries.
- Relevant gameplay achievements.

Support single-attribute and multi-attribute prerequisites.

Examples:

- Identify: Intelligence.
- Arcane Forging: Strength and Intelligence.
- Spellblade: Dexterity and Intelligence.
- Holy Strike: Strength and Faith.
- Heavy Transport: Constitution and Endurance.
- Surgical Precision: Dexterity and Intelligence.
- Divine Resilience: Vitality and Faith.
- Blood Magic: Vitality and Intelligence.

Prerequisites should encourage meaningful investment without creating rigid classes.

## 14. Universal Active Skill Catalog

Create a diverse, expandable pool of active abilities covering combat and noncombat gameplay.

Evaluate existing talents and abilities to determine whether they should be converted into active skills, retained as passive talents, or redesigned.

### Strength Skills

- Power Strike: Deliver a powerful physical attack.
- Shield Bash: Stagger an enemy using a shield.
- Grapple: Restrain an eligible target.
- Force Open: Attempt to forcibly open eligible doors or containers.
- Ground Slam: Deliver an area-based impact.
- Throw Object: Throw eligible environmental objects.
- Break Guard: Apply additional pressure to enemy posture.
- Advanced Mining: Use specialized mineral extraction techniques.
- Heavy Swing: Deliver an attack with increased impact.
- Unbreakable Stance: Temporarily resist applicable stagger effects.

### Dexterity Skills

- Quickstep: Perform a rapid evasive movement.
- Riposte: Deliver a precision counterattack.
- Precision Strike: Execute a carefully aimed attack.
- Lockpicking: Open eligible locked containers and doors.
- Disarm Trap: Disable detected traps.
- Field Dressing: Treat injuries using available supplies.
- Precision Carving: Extract delicate monster components.
- Feint: Manipulate an enemy's defensive reaction.
- Backstab: Execute an attack against a vulnerable enemy from behind.
- Blade Flurry: Deliver a sequence of rapid attacks.
- Silent Step: Temporarily reduce movement-generated noise.

### Vitality Skills

- Last Stand: Improve survival under critical health conditions.
- Adrenaline Rush: Temporarily overcome applicable physical penalties.
- Stabilize Self: Reduce or stop eligible worsening injury conditions.
- Pain Suppression: Temporarily suppress applicable injury penalties.
- Blood Offering: Sacrifice health to empower an eligible learned ability.
- Emergency Recovery: Recover from an eligible incapacitating condition.

### Endurance Skills

- Second Wind: Recover a portion of stamina.
- Controlled Breathing: Improve recovery through deliberate action.
- Sustained Sprint: Temporarily improve sprint efficiency.
- Defensive Stance: Improve sustained defensive performance.
- Battle Meditation: Recover resources through uninterrupted concentration.
- Relentless Assault: Temporarily improve sustained offensive performance.

### Intelligence Skills

- Identify: Reveal unknown item properties.
- Appraise: Estimate an item's economic value.
- Arcane Bolt: Launch a magical projectile.
- Detect Magic: Detect nearby magical objects or effects.
- Enchant: Apply eligible magical modifications to equipment.
- Brew Potion: Produce potions using ingredients.
- Decipher: Interpret ancient inscriptions and writings.
- Analyze Creature: Reveal information about a monster.
- Arcane Barrier: Create magical protection.
- Dispel Magic: Remove eligible magical effects.
- Advanced Salvage: Recover additional materials from equipment.
- Research Artifact: Investigate unusual or ancient objects.
- Arcane Trap: Create a magical trap.
- Spell Infusion: Apply magical energy to an eligible weapon.

### Faith Skills

- Heal: Restore health to eligible targets.
- Purify: Remove eligible negative conditions.
- Bless Equipment: Apply a divine enhancement.
- Consecrate: Create a sanctified area.
- Exorcise: Remove or weaken eligible spiritual effects.
- Divine Barrier: Protect allies.
- Divine Strike: Deliver a divine attack.
- Sacred Ritual: Interact with eligible religious objects.
- Curse Removal: Remove eligible cursed effects.
- Divine Sacrifice: Exchange personal resources for ally protection or healing.
- Holy Light: Illuminate an area using divine energy.
- Sanctify Relic: Perform an eligible divine artifact interaction.

### Constitution Skills

- Brace: Prepare against physical impact.
- Carry Ally: Improve the transportation of an incapacitated teammate.
- Drag Heavy Object: Move eligible heavy environmental objects.
- Redistribute Load: Temporarily improve load management.
- Secure Cargo: Protect eligible carried materials from damage or loss.
- Heavy Transport: Improve movement efficiency under significant physical burden.

These lists are starting content targets.

Do not claim abilities are fully functional if their required gameplay mechanics are not implemented.

Preserve essential basic gameplay interactions.

Ordinary attacking, blocking, movement, monster carving, item pickup, and other fundamental mechanics should not become unnecessarily restricted by the skill system.

Advanced learned skills should expand or improve these mechanics rather than remove basic functionality.

---

# PART IV — PROFESSIONS AND PASSIVE TALENTS

## 15. Emergent Professions

Professions must emerge naturally through acquired skills and talents.

Do not implement professions as exclusive classes, permanent selections, or restrictions.

Players may combine multiple professions.

A character may specialize in blacksmithing, alchemy, medicine, archaeology, monster harvesting, commerce, logistics, combat, or magic simultaneously if their progression investments permit it.

Professions are organizational categories and descriptions of player specialization.

They are not permanent character identities.

## 16. Blacksmithing Talents

Potential attributes: Strength, Intelligence, Dexterity, and Endurance.

- Efficient Forging: Reduce eligible crafting material consumption.
- Master Repair: Improve equipment repair effectiveness.
- Metal Recovery: Recover additional salvage materials.
- Reinforced Craft: Improve crafted equipment durability.
- Precision Forging: Improve eligible equipment crafting outcomes.
- Weapon Restoration: Improve restoration of damaged weapons.
- Armor Reinforcement: Improve eligible armor modifications.
- Material Recognition: Recognize useful metals and alloys.
- Arcane Forging Expertise: Improve advanced magical forging.
- Efficient Smithing: Reduce applicable forging resource costs.

## 17. Alchemy Talents

Potential attributes: Intelligence and Dexterity.

- Potent Mixtures: Increase potion effectiveness.
- Resourceful Brewer: Reduce ingredient consumption.
- Toxicologist: Improve crafted poison effectiveness.
- Extended Formula: Increase eligible consumable duration.
- Experimental Chemistry: Improve recipe discovery opportunities.
- Ingredient Recognition: Improve identification of alchemical materials.
- Antidote Specialist: Improve crafted antidotes.
- Stable Mixtures: Improve applicable potion reliability.
- Efficient Distillation: Improve alchemical resource efficiency.

## 18. Archaeology and Treasure Hunting Talents

Potential attributes: Intelligence, Dexterity, and Faith.

- Keen Eye: Improve detection of subtle treasure clues.
- Artifact Expertise: Improve identification capabilities.
- Historical Knowledge: Reveal additional artifact lore.
- Curse Detection: Reveal eligible hidden cursed properties.
- Rapid Analysis: Reduce identification duration.
- Careful Extraction: Reduce the risk of damaging fragile artifacts.
- Master Appraiser: Improve item valuation accuracy.
- Ancient Scholar: Improve deciphering capabilities.
- Relic Preservation: Protect eligible artifacts from damage.
- Arcane Recognition: Improve recognition of magical anomalies.

## 19. Monster Harvesting Talents

Potential attributes: Dexterity, Intelligence, Strength, and Endurance.

- Expert Carver: Improve harvesting yield.
- Anatomical Knowledge: Improve carving efficiency.
- Trophy Hunter: Improve rare material acquisition opportunities.
- Precision Extraction: Improve recovery of delicate monster components.
- Preservation: Reduce deterioration where applicable.
- Monster Researcher: Improve creature analysis information.
- Efficient Butchery: Reduce carving-related resource costs.
- Material Expertise: Improve recognition of valuable monster parts.
- Specialized Harvesting: Improve harvesting of selected monster categories.

Monster harvesting talents must integrate with the existing carving and loot systems.

## 20. Medicine Talents

Potential attributes: Dexterity, Intelligence, Faith, and Vitality.

- Steady Hands: Improve eligible ally revival speed.
- Field Physician: Improve medical treatment effectiveness.
- Efficient Treatment: Reduce medical supply consumption.
- Emergency Response: Improve critical injury treatment.
- Surgical Precision: Improve advanced medical interactions.
- Recovery Specialist: Improve eligible camp recovery benefits.
- Herbal Medicine: Improve plant-based remedies.
- Disease Specialist: Improve applicable disease treatment.
- Trauma Specialist: Improve eligible severe injury treatment.

Medicine should remain a viable profession without requiring divine magic.

## 21. Logistics Talents

Potential attributes: Constitution, Endurance, and Strength.

- Pack Mule: Increase carrying capacity.
- Weight Distribution: Reduce applicable encumbrance penalties.
- Efficient Packing: Reduce the effective weight of eligible supplies.
- Endurance Carrier: Reduce stamina penalties while carrying loot.
- Heavy Transport Expertise: Improve overloaded movement efficiency.
- Rescue Specialist: Improve incapacitated ally transportation.
- Cargo Protection: Reduce applicable damage to fragile carried items.
- Equipment Organization: Improve eligible inventory management.
- Expedition Quartermaster: Improve applicable supply efficiency.

Logistics must have genuine value because DUNGEON is fundamentally an extraction and quota-based game.

## 22. Mining and Resource Gathering Talents

Potential attributes: Strength, Endurance, and Intelligence.

- Efficient Mining: Improve mineral extraction speed.
- Mineral Knowledge: Improve recognition of valuable deposits.
- Resource Extraction: Improve eligible gathering yields.
- Rare Ore Detection: Reveal subtle mineral-related clues.
- Tireless Worker: Reduce stamina consumption during gathering.
- Tool Preservation: Reduce eligible tool durability consumption.
- Material Sorting: Improve recognition of valuable gathered materials.

## 23. Commerce Talents

Potential attributes: Intelligence and other appropriate attributes.

Do not introduce an unnecessary eighth primary attribute simply to accommodate commerce.

- Market Knowledge: Improve awareness of item value.
- Skilled Negotiator: Improve eligible merchant transactions.
- Wholesale: Improve eligible bulk purchasing prices.
- Guild Reputation: Improve eligible guild transaction benefits.
- Trade Specialist: Improve transactions involving selected item categories.
- Salvage Appraisal: Improve valuation of damaged equipment.
- Artifact Merchant: Improve eligible artifact transactions.

Prevent economic talents from creating infinite purchasing, selling, or resource duplication exploits.

## 24. Combat Talents

Develop universal passive combat talents, including:

- Critical Precision.
- Armor Breaking.
- Two-Handed Mastery.
- One-Handed Mastery.
- Efficient Blocking.
- Counterattack Specialist.
- Charged Attack Mastery.
- Weapon Preservation.
- Perfect Dodge Recovery.
- Stagger Resistance.
- Posture Recovery.
- Opportunistic Strike.
- Shield Mastery.
- Attack Clash Specialist.
- Guard Break Specialist.
- Heavy Weapon Handling.
- Finesse Weapon Handling.

Assign appropriate attribute requirements and acquisition sources.

Do not automatically grant weapon mastery talents when equipping weapons.

## 25. Magic Talents

Develop universal magical talents, including:

- Efficient Casting.
- Runic Knowledge.
- Arcane Concentration.
- Mana Recovery.
- Spell Potency.
- Divine Protection.
- Efficient Healing.
- Curse Resistance.
- Ritual Expertise.
- Elemental Specialization.
- Arcane Research.
- Divine Research.
- Magical Preservation.
- Spell Infusion Expertise.

Talents should introduce meaningful specialization rather than simply adding insignificant statistical bonuses.

---

# PART V — DETAILED SKILL EXAMPLE: IDENTIFY

## 26. Identify Skill

Implement Identify as an Intelligence-based active utility skill.

Identify allows a character to reveal concealed information about unknown items discovered during dungeon expeditions.

Unknown items may conceal:

- Item name.
- Item rarity.
- Actual weapon damage.
- Attribute scaling.
- Magical properties.
- Passive effects.
- Enchantments.
- Cursed properties.
- Estimated economic value.
- Historical significance.
- Special interactions.

Different items should have different identification difficulties.

Higher Intelligence may improve identification capability, but Intelligence alone must not grant Identify.

The player must first acquire the skill through an eligible gameplay source.

Identification effectiveness may improve through:

- Intelligence investment.
- Skill upgrades.
- Artifact Expertise.
- Rapid Analysis.
- Curse Detection.
- Historical Knowledge.
- Master Appraiser.
- Legendary Identification mastery.

Support partial identification where appropriate.

A character may successfully identify a weapon's basic properties without possessing the expertise to reveal its hidden curse.

Identification should involve deliberate player interaction rather than automatic inventory tooltip revelation.

Potential gameplay considerations include:

- Identification duration.
- Mana cost, where appropriate.
- Required tools, where appropriate.
- Identification difficulty.
- Interruption conditions.
- Item ownership.
- Cooperative identification.

Players without Identify must have alternative solutions, including paying an NPC at the guild or requesting help from another player.

Identification should make knowledge-oriented players valuable expedition members.

---

# PART VI — HYBRID BUILDS AND PROGRESSION BALANCE

## 27. Emergent Character Builds

Encourage combinations such as:

| Build | Attribute Investment | Specialization |
|---|---|---|
| Arcane Blacksmith | STR + INT | Forging and melee combat |
| Spellblade | DEX + INT | Precision combat and magic |
| Holy Warrior | STR + FTH | Melee combat and divine abilities |
| Combat Medic | DEX + INT + FTH | Treatment and combat support |
| Treasure Scholar | INT + DEX | Identification and exploration |
| Expedition Carrier | CON + END | Loot transportation |
| Monster Butcher | DEX + INT | Harvesting and anatomy |
| Blood Mage | VIT + INT | Health-powered magic |
| Divine Guardian | VIT + FTH | Protection and healing |
| Survivalist | VIT + END + CON | Expedition endurance |
| Heavy Weapon Alchemist | STR + INT | Combat and consumables |
| Relic Hunter | INT + FTH | Artifact research |
| Armored Mage | INT + CON | Magic and heavy equipment |
| Dungeon Quartermaster | CON + INT | Logistics and resource management |
| Duelist Physician | DEX + INT | Precision combat and medicine |

These are examples of possible player-created builds.

They must not become actual exclusive classes.

Players must be capable of creating combinations that were never explicitly anticipated by developers.

## 28. Multi-Attribute Abilities

Support skills and talents requiring multiple attributes.

Examples:

- Arcane Forging: STR + INT.
- Spellblade: DEX + INT.
- Holy Strike: STR + FTH.
- Surgical Precision: DEX + INT.
- Heavy Transport: CON + END.
- Divine Resilience: VIT + FTH.
- Battle Meditation: END + INT.
- Emergency Evacuation: STR + CON.
- Poison Crafting: DEX + INT.
- Relic Identification: INT + FTH.
- Unbreakable Stance: STR + END.
- Blood Magic: VIT + INT.
- Divine Sacrifice: VIT + FTH.

Allow configurable prerequisite combinations rather than hardcoded attribute pairings.

## 29. Opportunity Cost

Players should not be capable of immediately acquiring every powerful skill and talent.

Balance progression through:

- Attribute investment.
- Progression resources.
- Acquisition costs.
- Gold.
- Limited combat ability slots.
- Cooldowns.
- Mana consumption.
- Stamina consumption.
- Equipment requirements.
- Training opportunities.
- Material requirements.
- Specialized tools.
- Expedition risks.
- Advanced prerequisites.

Avoid artificial class restrictions as a balancing mechanism.

Specialized and hybrid builds should both have meaningful advantages and disadvantages.

Separate learned utility abilities from equipped combat abilities where appropriate.

A player should not necessarily have to remove a combat ability from their hotbar just to identify an artifact, repair equipment, brew a potion, or perform a learned profession interaction.

Their opportunity cost should primarily come from acquisition resources, prerequisites, and specialization investments.

Avoid mandatory universal talents that every competitive character must acquire.

---

# PART VII — STARTING ARMORY AND CAMPAIGN CREATION

## 30. Starting Armory Objective

Implement a universal Starting Armory during new campaign character creation.

Players must be able to independently configure:

- Character attributes.
- Primary weapon.
- Secondary weapon.
- Off-hand equipment.
- Starting armor.
- Starting supplies.
- Initial learned skill, if permitted by existing character creation rules.

Do not tie equipment selection to character presets.

Presets may suggest equipment combinations, but players must be able to change them freely.

For example:

- A warrior preset may select an Apprentice Staff.
- A mage preset may select a greatsword and heavy armor.
- A light-armored character may select a warhammer.
- A heavily armored character may select a katana.
- An Intelligence-focused character may select a bow.

Attribute requirements, equipment compatibility, and starting budget limitations may still apply.

No equipment should be permanently restricted by character identity.

## 31. Starter Weapon Catalog

Create a collection of actual functional, common-rarity starter weapons.

| Weapon | STR | DEX | INT | FTH |
|---|---|---|---|---|
| Iron Sword | A | D | None | None |
| Iron Broadsword | A | E | None | None |
| Iron Longsword | B | B | None | None |
| Iron Greatsword | S | None | None | None |
| Iron Shortsword | C | A | None | None |
| Iron Katana | D | A | None | None |
| Iron Scimitar | E | A | None | None |
| Iron Rapier | None | S | None | None |
| Iron Dagger | E | A | None | None |
| Iron Sabre | D | A | None | None |
| Iron Battleaxe | A | D | None | None |
| Iron Greataxe | S | None | None | None |
| Iron Warhammer | S | None | None | None |
| Iron Mace | A | E | None | None |
| Iron Spear | C | A | None | None |
| Iron Halberd | A | D | None | None |
| Iron Glaive | B | B | None | None |
| Wooden Bow | E | A | None | None |
| Apprentice Staff | None | None | A | None |
| Pilgrim's Scepter | None | None | None | A |

Additionally create:

- Wooden Shield.
- Basic ammunition appropriate for ranged weapons.
- Appropriate basic casting equipment.
- Other essential starting equipment supported by existing systems.

Magic catalysts must use appropriate spell and ability scaling mechanics.

Do not incorrectly apply arcane or divine percentage bonuses as flat weapon damage.

## 32. Starter Weapon Identity

Every starter weapon must have meaningful mechanical characteristics.

### Iron Sword

A dependable, conventional weapon emphasizing Strength with moderate handling characteristics.

### Iron Broadsword

A power-oriented sword with reliable damage and greater physical impact.

### Iron Longsword

A versatile weapon designed for balanced Strength and Dexterity investment.

### Iron Greatsword

A heavy two-handed weapon emphasizing powerful attacks, sweeping strikes, and posture pressure.

### Iron Katana

A finesse-oriented weapon emphasizing controlled movement, precision, and attack recovery.

### Iron Scimitar

A curved sword emphasizing mobile slashing attacks and lower attack commitment.

### Iron Rapier

A precision thrusting weapon emphasizing Dexterity and exploiting enemy openings.

### Iron Dagger

A short-range, rapidly attacking weapon with limited reach and posture damage.

### Iron Battleaxe

A forceful weapon emphasizing damage and impact with greater attack commitment.

### Iron Greataxe

A heavy weapon emphasizing powerful individual attacks and sweeping impact.

### Iron Warhammer

A weapon emphasizing stagger, posture damage, and physical impact.

### Iron Mace

A dependable impact weapon with strong Strength scaling.

### Iron Spear

A reach-oriented weapon emphasizing controlled thrusting attacks.

### Iron Halberd

A power-oriented polearm combining reach and significant attack commitment.

### Iron Glaive

A versatile polearm rewarding hybrid physical investment.

### Wooden Bow

A basic ranged weapon requiring appropriate ammunition and ranged combat mechanics.

### Apprentice Staff

A basic arcane catalyst supporting learned magical abilities.

### Pilgrim's Scepter

A basic divine catalyst supporting learned divine abilities.

### Wooden Shield

A defensive off-hand item supporting blocking and eligible shield-related abilities.

Every weapon must have configurable:

- Base damage.
- Attribute scaling grades.
- Weight.
- Attack speed.
- Attack recovery.
- Attack range.
- Stamina consumption.
- Posture damage.
- Stagger potential.
- Durability.
- Blocking capability.
- Hand requirements.
- Attack animations.
- Equipment requirements.
- Starting equipment cost.

Do not create weapons that are merely cosmetic variations of the same underlying gameplay behavior.

Where shared animations are appropriate, reuse them without sacrificing weapon identity.

---

## 33. Starter Armor Catalog

Create the following starter armor sets.

| Armor | Classification | Proposed Weight |
|---|---|---:|
| Traveler's Clothing | Unarmored | 3 lb |
| Apprentice Robes | Unarmored | 4 lb |
| Leather Armor | Light | 8 lb |
| Padded Armor | Light | 12 lb |
| Chainmail Armor | Medium | 20 lb |
| Iron Plate Armor | Heavy | 30 lb |

These weights are initial balancing suggestions and must remain configurable.

### Traveler's Clothing

- Minimal protection.
- Minimal equipment burden.
- Maximum available loot capacity.
- Suitable for resource-oriented or highly mobile builds.

### Apprentice Robes

- Lightweight clothing.
- Minimal physical protection.
- Suitable for players who prioritize carrying capacity and mobility.
- No exclusive magical casting privileges.

### Leather Armor

- Light physical protection.
- Low weight.
- Minimal mobility interference.

### Padded Armor

- Moderate protection for its category.
- Greater weight than leather.
- Useful for players seeking economical defensive equipment.

### Chainmail Armor

- Medium protection.
- Moderate equipment weight.
- Balanced survivability and expedition utility.

### Iron Plate Armor

- High physical protection.
- Significant equipment weight.
- Greater defensive potential at the expense of available loot capacity.

Armor must create meaningful trade-offs involving:

- Protection.
- Weight.
- Mobility.
- Stamina consumption.
- Durability.
- Equipment compatibility.
- Available carrying capacity.

Avoid excessive overlapping penalties that make heavy armor unnecessarily undesirable.

Do not introduce class-exclusive armor bonuses.

Robes must not be required to cast magic.

Heavy armor must not automatically prevent magical or divine abilities.

If a specific equipment piece interferes with an ability, communicate that restriction clearly and justify it mechanically.

## 34. Modular Armor

Where compatible with the existing character model and equipment system, support separate armor slots:

- Head.
- Chest.
- Arms.
- Legs.
- Feet.

Starter armor sets should be coordinated equipment bundles rather than permanently inseparable outfits.

Players should eventually be capable of mixing armor pieces from different sets.

For example:

- Iron helmet.
- Leather chest armor.
- Chainmail leggings.
- Traveler's boots.

Individual armor pieces should possess their own configurable:

- Protection.
- Weight.
- Durability.
- Equipment slot.
- Requirements.
- Visual representation.
- Additional applicable properties.

Armor combinations must not compromise the underlying character rig or produce unacceptable visual clipping.

## 35. Starting Equipment Budget

Implement a configurable starting equipment budget.

Use 75 starting equipment credits as a provisional balancing target.

Starting equipment credits should be separate from normal campaign gold unless existing economy rules explicitly support conversion.

Assign costs to:

- Starter weapons.
- Armor sets.
- Individual armor pieces.
- Off-hand items.
- Secondary weapons.
- Ammunition.
- Additional supplies.

Illustrative starting costs:

| Equipment | Cost |
|---|---:|
| Iron Sword | 20 |
| Iron Broadsword | 25 |
| Iron Longsword | 30 |
| Iron Greatsword | 40 |
| Iron Katana | 30 |
| Iron Scimitar | 25 |
| Iron Rapier | 25 |
| Iron Dagger | 10 |
| Iron Battleaxe | 30 |
| Iron Warhammer | 40 |
| Iron Spear | 20 |
| Wooden Bow | 25 |
| Apprentice Staff | 20 |
| Pilgrim's Scepter | 20 |
| Wooden Shield | 15 |
| Traveler's Clothing | 0 |
| Apprentice Robes | 5 |
| Leather Armor | 20 |
| Padded Armor | 15 |
| Chainmail Armor | 35 |
| Iron Plate Armor | 50 |

Assign additional starter equipment costs based on comparable equipment performance.

More powerful or protective equipment may consume a greater portion of the starting budget.

Prevent players from exceeding the budget.

Prevent invalid equipment combinations.

Do not automatically convert unused equipment credits into spendable campaign gold.

Do not require players to spend their entire starting budget.

Players should be able to deliberately begin with minimal equipment if they prefer a lightweight, loot-oriented build.

The budget must allow multiple viable starting configurations rather than funneling players into predetermined presets.

## 36. Equipment Weight and Carrying Capacity

Integrate starter equipment with the existing carrying weight system.

Equipped weapons, armor, supplies, and other applicable items must contribute to total carried weight according to established inventory rules.

Ensure that equipped items are counted only once.

With a base carrying capacity of 50 lb:

- Traveler's Clothing weighing 3 lb leaves 47 lb before additional equipment.
- Leather Armor weighing 8 lb leaves 42 lb.
- Chainmail Armor weighing 20 lb leaves 30 lb.
- Iron Plate Armor weighing 30 lb leaves 20 lb.

Additional weapons, shields, ammunition, tools, and supplies further consume available carrying capacity.

Constitution investment increases the available capacity.

This creates meaningful decisions between defensive equipment, combat effectiveness, mobility, and expedition profitability.

Do not allow the Starting Armory to produce invalid or unintentionally unusable loadouts without clearly communicating the consequences.

## 37. Starting Skill Selection

Equipment ownership must not automatically grant unrelated skills or talents.

Examples:

- Selecting a staff does not automatically teach advanced arcane spells.
- Selecting a dagger does not automatically grant critical strike talents.
- Selecting heavy armor does not automatically grant defensive talents.
- Selecting robes does not automatically grant magical abilities.
- Selecting a shield does not automatically teach Shield Bash.

If character creation permits initial learned skills, provide a limited selection of basic, appropriately balanced skills from the universal skill pool.

Players must explicitly select those abilities.

Suggested initial options may include:

- Power Strike.
- Quickstep.
- Shield Bash.
- Arcane Bolt.
- Minor Heal.
- Second Wind.
- Basic Identify.
- Other appropriately balanced foundational abilities.

These are provisional examples.

Advanced skills and talents must still be acquired through normal gameplay progression.

If a starting weapon depends on a learned ability to function effectively, ensure that its starting configuration provides a valid basic gameplay option or an explicitly selected compatible starter ability.

No character should begin a campaign with unusable equipment because of an undisclosed skill requirement.

---

# PART VIII — VISUAL ASSETS AND CHARACTER EQUIPMENT

## 38. Actual Game-Ready Assets

Create actual game-ready starter weapon and armor assets.

Do not merely create:

- Inventory icons.
- Item descriptions.
- Placeholder data.
- Generic primitive models.
- Nonfunctional equipment previews.

Maintain DUNGEON's established stylized medieval fantasy visual direction and humanoid character proportions.

Starter equipment should appear:

- Common.
- Practical.
- Relatively inexpensive.
- Used but functional.
- Visually recognizable.
- Consistent with the game's visual identity.

Avoid excessive ornamentation, legendary decorations, unnecessary glowing effects, and visually extravagant designs.

Reserve exceptional visual characteristics for rarer equipment discovered during campaigns.

## 39. Weapon Modeling Requirements

Ensure every weapon has appropriate:

- Game-world scale.
- Grip dimensions.
- Grip placement.
- Pivot orientation.
- First-person positioning.
- Third-person positioning.
- Equipment attachment points.
- Collision configuration.
- Hit detection configuration.
- Appropriate material assignments.
- Mesh optimization.
- Sheathing or storage attachment points, where supported.

Weapons must fit naturally into the character's hands.

Verify that the palm grips the handle correctly.

Avoid:

- Handles passing through palms.
- Thumb intersections.
- Fingers wrapping in unnatural directions.
- Excessively bent finger joints.
- Floating weapons.
- Misaligned weapon pivots.
- Incorrect attack orientations.

Validate gripping poses for both one-handed and two-handed weapons.

Do not compensate for broken hand anatomy by positioning equipment unnaturally.

## 40. Armor Modeling and Rigging Requirements

Armor meshes must conform naturally to the existing humanoid character model and rig.

Validate deformation during:

- Idle.
- Walking.
- Sprinting.
- Crouching.
- Attacking.
- Blocking.
- Dodging.
- Charged attacks.
- Hit reactions.
- Other supported animations.

Avoid:

- Floating armor.
- Disconnected armor pieces.
- Excessive clipping.
- Distorted limbs.
- Broken silhouettes.
- Overlapping geometry.
- Unnatural deformation.
- Rigid armor bending like soft cloth.
- Incorrect armor attachment points.

Ensure modular armor pieces can be exchanged without damaging or replacing the underlying character rig.

Preserve the established smooth humanoid appearance rather than making the character resemble a segmented toy or mannequin.

Inspect assets from multiple angles and manually validate visual quality wherever supported.

---

# PART IX — USER INTERFACE

## 41. Character Creation Interface

Extend the existing character creation interface to support:

- Character appearance.
- Recommended presets.
- Manual attribute allocation.
- Starting weapon selection.
- Starting armor selection.
- Secondary equipment.
- Off-hand equipment.
- Starting supplies.
- Explicit starting skill selection, where applicable.

Character presets should populate recommended configurations without permanently locking any selection.

Provide clear feedback when changing attributes or equipment.

## 42. Starting Armory Interface

Display:

- Equipment names.
- Equipment icons.
- Model previews.
- Base weapon damage.
- Strength scaling grade.
- Dexterity scaling grade.
- Other applicable scaling grades.
- Calculated attribute damage contributions.
- Final weapon damage.
- Attack characteristics.
- Armor protection.
- Equipment weight.
- Durability.
- Equipment cost.
- Remaining equipment budget.
- Total equipped weight.
- Available carrying capacity.
- Missing requirements.
- Invalid equipment combinations.

Where possible, provide a live character preview that updates when equipment changes.

The preview should use the actual equipped character assets.

Allow players to inspect the effect of changing attributes and equipment before confirming character creation.

## 43. Equipment Tooltips

Equipment tooltips should communicate useful mechanical information.

Example:

IRON LONGSWORD

Common Weapon

Base Damage: 30

Strength Scaling: B

Dexterity Scaling: B

Strength Contribution: +6.5

Dexterity Contribution: +3.9

Total Damage: 40.4

Weight: 6 lb

Durability: 100/100

The displayed values must reflect the actual character's current attributes and equipment state.

Do not hardcode tooltip values separately from gameplay calculations.

## 44. Skill and Talent Interface

Provide clear interfaces for:

- Current attributes.
- Current statistical bonuses.
- Discovered skills.
- Learned skills.
- Learned talents.
- Available masteries.
- Equipped combat abilities.
- Learned utility abilities.
- Acquisition requirements.
- Acquisition costs.
- Missing prerequisites.
- Known acquisition sources.
- Ability descriptions.
- Upgrade opportunities.

Clearly distinguish between:

- Meeting the requirements.
- Discovering an acquisition opportunity.
- Purchasing or learning an ability.
- Owning an ability.
- Equipping an ability.
- Activating an ability.

Do not display an eligible but unlearned skill as usable.

Organize skills and talents by attributes, mechanics, professions, or other useful categories without implying that these categories represent exclusive classes.

Avoid revealing every undiscovered rare ability if doing so undermines exploration and discovery.

---

# PART X — INTEGRATION WITH EXISTING GAMEPLAY

## 45. DUNGEON Gameplay Integration

Integrate all new systems with DUNGEON's established extraction roguelite gameplay.

DUNGEON revolves around:

- Dangerous dungeon expeditions.
- Fighting monsters.
- Monster carving.
- Resource collection.
- Valuable loot.
- Carrying capacity.
- Guild quotas.
- Limited expedition days.
- Caravan recovery.
- Camp returns.
- Randomized physical upgrade stations.
- Equipment improvement.
- Expedition risk.
- Death penalties.

New character progression systems must reinforce this gameplay loop rather than replace it with disconnected menus.

A noncombat specialist must provide meaningful benefits toward:

- Completing guild quotas.
- Increasing expedition profitability.
- Recovering rare materials.
- Identifying valuable equipment.
- Supporting teammates.
- Surviving longer expeditions.
- Managing equipment.
- Improving resource efficiency.

Do not make any particular profession mandatory for completing ordinary expeditions.

Provide reasonable alternative solutions for solo players.

## 46. Combat Integration

Maintain compatibility with existing combat development phases, including:

- Attack clashes.
- Charged attacks.
- Hit-stop.
- Perfect dodges.
- Player posture.
- Enemy posture.
- Stagger.
- Blocking.
- Weapon durability.
- Existing movement mechanics.
- Existing resource management.
- Existing weapon interactions.

Skills and talents should interact with these systems through reusable modifiers and gameplay events rather than replacing their underlying implementations.

For example:

- Charged Attack Mastery modifies existing charged attack behavior.
- Perfect Dodge Recovery modifies an existing successful dodge event.
- Armor Breaking modifies applicable posture or armor interactions.
- Weapon Preservation modifies existing durability consumption.
- Counterattack Specialist modifies eligible counterattack conditions.

Avoid creating a separate combat implementation for every ability.

## 47. Cooperative Gameplay

Ensure players with different builds can contribute meaningfully to a shared expedition.

Examples:

- A warrior protects the party while a scholar identifies a discovered artifact.
- A monster butcher recovers valuable materials after combat.
- A porter transports heavy loot.
- A physician treats injured teammates.
- A blacksmith maintains equipment.
- An alchemist prepares useful consumables.
- A treasure hunter discovers hidden opportunities.

These are voluntary player-created roles rather than required party compositions.

Support cooperative interactions where technically appropriate.

Design these systems with future multiplayer compatibility in mind.

---

# PART XI — TECHNICAL ARCHITECTURE

## 48. Data-Driven Definitions

Implement the progression and equipment systems through modular, data-driven architecture appropriate for the existing Unity project.

Use ScriptableObjects or equivalent existing data definitions where appropriate.

Create or extend definitions for:

- Attributes.
- Attribute progression curves.
- Weapon scaling grades.
- Weapons.
- Armor.
- Equipment sets.
- Shields.
- Skills.
- Talents.
- Masteries.
- Acquisition sources.
- Prerequisites.
- Ability effects.
- Status effects.
- Profession interactions.
- Starter equipment costs.
- Campaign creation configurations.

Avoid hardcoding individual classes or character-specific skill pools.

## 49. Ability Definitions

Relevant ability definition fields should include:

- Unique identifier.
- Display name.
- Description.
- Icon.
- Category.
- Required attributes.
- Required attribute thresholds.
- Prerequisite skills.
- Prerequisite talents.
- Acquisition sources.
- Acquisition costs.
- Resource costs.
- Cooldown.
- Activation method.
- Scaling coefficients.
- Applicable targets.
- Equipment requirements.
- Tool requirements.
- Effect definitions.
- Upgrade information.
- Persistence rules.

Separate shared ability definitions from runtime character ownership and progression state.

Support reusable systems for:

- Registering abilities.
- Discovering abilities.
- Evaluating prerequisites.
- Acquiring abilities.
- Learning abilities.
- Equipping abilities.
- Activating abilities.
- Upgrading abilities.
- Removing abilities.
- Applying effects.
- Validating ownership.

## 50. Equipment Definitions

Relevant equipment definition fields should include:

- Unique identifier.
- Display name.
- Equipment category.
- Equipment slot.
- Rarity.
- Base damage.
- Attribute scaling grades.
- Weight.
- Protection.
- Durability.
- Stamina consumption.
- Posture damage.
- Stagger potential.
- Attack range.
- Attack speed.
- Hand requirements.
- Animation references.
- Model references.
- Attachment points.
- Equipment requirements.
- Economic value.
- Starting equipment cost.
- Starting Armory eligibility.

Not every field applies to every equipment category.

Use shared definitions and appropriately specialized components rather than forcing irrelevant data into every item.

## 51. Reusable Effects and Prerequisites

Implement reusable effect handlers for appropriate gameplay operations, including:

- Damage modifiers.
- Healing modifiers.
- Resource restoration.
- Resource consumption.
- Movement modifiers.
- Attack speed modifiers.
- Posture modifiers.
- Stagger modifiers.
- Carrying capacity modifiers.
- Encumbrance modifiers.
- Harvesting modifiers.
- Crafting modifiers.
- Economic modifiers.
- Durability modifiers.
- Identification modifiers.
- Status effects.

Implement reusable prerequisite evaluators supporting configurable conditions.

Avoid duplicating the same logic across multiple skills and talents.

Prevent unintended modifier stacking, recursive effects, and repeated event registration.

## 52. Multiplayer Compatibility

Structure multiplayer-relevant systems for authoritative validation.

Validate:

- Character attributes.
- Equipment ownership.
- Ability ownership.
- Acquisition requirements.
- Acquisition costs.
- Ability activation.
- Cooldowns.
- Resource consumption.
- Equipment compatibility.
- Item transfers.
- Crafting transactions.
- Inventory state.
- Identification state.
- Applied gameplay effects.

Do not rely solely on client-side interface restrictions.

Prevent duplication and unauthorized ability activation through repeated requests, reconnection, or invalid state transitions.

Do not claim full multiplayer functionality if networking implementation or validation is incomplete.

---

# PART XII — CAMPAIGN INITIALIZATION AND PERSISTENCE

## 53. Campaign Initialization

When a player confirms new campaign character creation:

1. Validate the selected attributes.
2. Validate the selected equipment.
3. Validate the starting equipment budget.
4. Validate equipment requirements.
5. Validate hand and equipment-slot compatibility.
6. Validate selected starting abilities.
7. Create the character.
8. Grant only selected equipment and approved supplies.
9. Equip the appropriate items.
10. Initialize durability.
11. Initialize inventory.
12. Calculate carried weight.
13. Grant explicitly selected starting skills.
14. Initialize runtime progression state.
15. Save the character configuration.

Starting equipment must be granted only at the intended campaign initialization event.

Prevent duplication through:

- Repeated character initialization.
- Scene transitions.
- Save loading.
- Reconnection.
- Character previewing.
- Repeated confirmation.
- Campaign reloads.

Do not provide unrestricted access to free starter equipment during an existing campaign.

## 54. Save and Load

Persist all relevant character state, including:

- Attribute investments.
- Learned skills.
- Learned talents.
- Acquired masteries.
- Discovered abilities.
- Equipped abilities.
- Inventory.
- Equipment.
- Equipment durability.
- Equipment modifications.
- Item identification state.
- Relevant acquisition state.
- Campaign initialization state.

Ensure changes to data definitions do not unnecessarily corrupt existing saves.

Use stable identifiers rather than relying entirely on display names.

Implement appropriate save migration where existing data structures require changes.

## 55. Death and Expedition Failure

Review how the new progression system interacts with DUNGEON's established death penalties.

DUNGEON's existing philosophy includes meaningful expedition risk and the potential loss of accumulated stat bonuses upon death.

Do not silently replace that philosophy with permanent unrestricted character progression.

Evaluate persistence separately for:

- Attribute bonuses.
- Learned skills.
- Learned talents.
- Masteries.
- Equipment.
- Loot.
- Crafting knowledge.
- Identified item information.
- Profession progression.

Keep persistence rules configurable where final design decisions have not yet been established.

Do not arbitrarily decide that every skill is permanently retained or permanently lost.

Ensure death, respawn, and campaign failure cannot be exploited to duplicate starting equipment or reset acquisition costs.

---

# PART XIII — BALANCING AND QUALITY ASSURANCE

## 56. Combat Balance

Evaluate Strength and Dexterity through actual gameplay testing.

Compare:

- Damage per hit.
- Sustained damage output.
- Burst damage.
- Attack recovery.
- Stamina efficiency.
- Mobility.
- Posture damage.
- Stagger.
- Critical strike opportunities.
- Enemy behavior.
- Attack commitment.
- Equipment weight.

Do not balance weapons solely around displayed damage.

A Dexterity weapon with lower displayed damage may outperform a Strength weapon because of attack speed and mobility.

A Strength weapon may outperform a Dexterity weapon against heavily defended enemies because of posture damage and stagger.

Preserve meaningful distinctions without creating universally superior attributes or equipment.

## 57. Progression Balance

Evaluate whether:

- Specialized builds are viable.
- Hybrid builds are viable.
- Noncombat specialists are useful.
- Solo characters remain functional.
- Cooperative characters have meaningful complementary abilities.
- Acquisition costs create meaningful choices.
- Attribute requirements encourage investment.
- Skill slots encourage intentional combat configurations.
- Randomized acquisition does not make important progression excessively frustrating.
- Essential gameplay remains accessible.
- No preset creates permanent advantages through exclusive content.

Build diversity must result from actual mechanical differences, not merely different names or cosmetic choices.

## 58. Equipment Balance

Every starter weapon should have a legitimate purpose.

Every starter armor category should support a viable playstyle.

Ensure:

- Lightweight equipment improves mobility, loot capacity, or applicable stamina efficiency.
- Heavy equipment improves protection and survivability.
- Hybrid-scaling weapons reward balanced attribute investment.
- Specialized weapons reward focused investment.
- Magic-oriented characters can participate from the beginning.
- Starter weapons remain useful without eliminating excitement around discovering superior equipment.
- Starting equipment costs provide meaningful decisions.
- The Starting Armory supports a wide variety of valid configurations.

---

# PART XIV — VALIDATION AND ACCEPTANCE CRITERIA

## 59. Classless Progression Validation

Verify:

1. A warrior preset can acquire Identify.
2. A mage preset can equip a greatsword.
3. A heavily armored character can acquire arcane skills.
4. A Dexterity-focused character can learn blacksmithing.
5. Increasing Intelligence does not automatically grant Identify.
6. Meeting a talent requirement does not automatically grant the talent.
7. An eligible but unlearned ability cannot be activated.
8. A character can learn skills from multiple professions.
9. Two characters with identical attributes can possess completely different learned abilities.
10. Presets contain no permanently exclusive equipment or abilities.
11. Players can freely modify preset recommendations.
12. No profession requires permanent class selection.
13. Acquisition costs are correctly enforced.
14. Multi-attribute prerequisites function correctly.
15. Learned utility skills and equipped combat abilities are correctly distinguished.

## 60. Weapon Scaling Validation

Verify:

1. Strength-oriented weapons correctly benefit from Strength.
2. Dexterity-oriented weapons correctly benefit from Dexterity.
3. Hybrid weapons correctly benefit from multiple attributes.
4. S–E grades produce the expected contributions.
5. Weapons with no scaling receive no contribution from that attribute.
6. A Strength-oriented sword and Dexterity-oriented sword produce meaningfully different results.
7. A longsword correctly supports hybrid builds.
8. Hybrid scaling does not automatically outperform specialized scaling.
9. Equipment tooltips accurately reflect calculated damage.
10. Changing attributes correctly updates equipment damage.
11. Changing equipment correctly updates scaling.
12. Magical scaling does not incorrectly apply percentage bonuses as flat damage.
13. Existing combat systems continue functioning.

## 61. Starting Armory Validation

Verify:

1. Every starter weapon is selectable when requirements are satisfied.
2. Every starter armor category is selectable.
3. Presets do not restrict equipment access.
4. Starting equipment costs are correctly calculated.
5. Players cannot exceed the starting budget.
6. Two-handed weapons cannot be incorrectly equipped with incompatible off-hand items.
7. Equipment weights are correctly calculated.
8. Constitution modifies available carrying capacity.
9. Character previews accurately represent selected equipment.
10. Starting skills are only granted when explicitly selected.
11. Campaign initialization grants the correct equipment.
12. Equipment is not duplicated through repeated initialization.
13. Ranged weapons receive appropriate starting ammunition where applicable.
14. Magic catalysts have valid basic gameplay functionality.
15. Supported starting configurations provide a functional gameplay experience.

## 62. Visual Asset Validation

Inspect every starter weapon and armor asset.

Verify:

- Correct scale.
- Correct proportions.
- Appropriate material assignments.
- Weapon grip positioning.
- Finger alignment.
- Palm contact.
- Thumb placement.
- Natural joint deformation.
- First-person appearance.
- Third-person appearance.
- Weapon attachment points.
- Armor attachment points.
- Armor deformation.
- Animation compatibility.
- Acceptable clipping.
- Correct collision.
- Correct hit detection.
- Consistent visual direction.

Inspect models from multiple angles.

Test actual gameplay animations rather than only inspecting static character previews.

Correct discovered visual defects before marking assets complete.

## 63. Profession Validation

Verify:

- Identify reveals appropriate unknown item information.
- Players without Identify have alternative solutions.
- Harvesting talents interact with the existing carving system.
- Logistics talents interact with the carrying weight system.
- Medical abilities interact with supported health and injury mechanics.
- Blacksmithing interacts with supported equipment mechanics.
- Commerce talents do not introduce infinite resource exploits.
- Noncombat specialists provide measurable expedition benefits.
- Profession abilities are not automatically granted through attributes.

## 64. Persistence and Regression Validation

Verify:

- Attributes persist correctly.
- Learned skills persist according to configured rules.
- Learned talents persist according to configured rules.
- Equipment persists correctly.
- Durability persists correctly.
- Identification state persists correctly.
- Death follows configured progression-loss rules.
- Campaign initialization cannot be exploited.
- Existing saves remain functional or receive appropriate migration.
- Existing expedition systems continue functioning.
- Existing combat systems continue functioning.
- Existing inventory systems continue functioning.
- Existing guild quota systems continue functioning.
- Existing caravan systems continue functioning.
- Multiplayer-relevant operations support authoritative validation.

---

# PART XV — EXECUTION AND FINAL DELIVERABLES

## 65. Implementation Order

Execute development in a logical dependency order.

### Stage 1: Existing System Audit

Inspect current project architecture, prior development phases, character data, equipment systems, combat systems, assets, and save behavior.

Identify conflicts and opportunities for reuse.

### Stage 2: Attribute and Scaling Foundation

Implement or refactor the seven attributes, progression curves, weapon scaling grades, and damage calculations.

Validate calculations before proceeding.

### Stage 3: Equipment Architecture

Implement or extend weapon, armor, equipment slot, weight, durability, and compatibility definitions.

### Stage 4: Skill and Talent Framework

Implement universal ability definitions, runtime ownership, prerequisites, acquisition states, activation validation, and reusable effects.

### Stage 5: Acquisition Integration

Integrate skills and talents with existing upgrade stations and appropriate acquisition opportunities.

### Stage 6: Functional Skills and Professions

Implement functional combat and noncombat abilities, prioritizing systems that integrate with existing gameplay.

Implement Identify as a representative profession-oriented skill.

### Stage 7: Starter Equipment Assets

Create and integrate actual starter weapons, armor, shields, and relevant equipment.

Validate models, grips, rig compatibility, and combat behavior.

### Stage 8: Starting Armory

Implement character creation equipment selection, budget validation, equipment compatibility, character previews, and starting skill selection.

### Stage 9: Campaign Persistence

Integrate character initialization, save and load, death persistence, and duplication prevention.

### Stage 10: Comprehensive Validation

Perform gameplay testing, visual inspection, regression testing, and balancing.

Correct discovered issues.

Do not proceed blindly if a dependency is missing. Resolve it, reuse a compatible existing system, or clearly document the limitation.

## 66. Quality Requirements

Do not artificially increase the number of implemented features by creating nonfunctional placeholders.

Prioritize reusable, complete gameplay systems over superficial content quantity.

Clearly distinguish:

- Fully functional content.
- Partially implemented content.
- Content dependent on missing gameplay systems.
- Future proposed content.

Do not claim a skill, talent, profession, weapon, or armor set is finished unless it has been appropriately validated.

Preserve prior development work.

Avoid unnecessary dependencies.

Keep numerical balancing parameters configurable.

Maintain consistent naming conventions.

Document significant architectural decisions.

## 67. Final Development Report

Provide a comprehensive final report containing:

- Systems implemented.
- Existing systems refactored.
- Modified project files.
- Newly created assets.
- Functional starter weapons.
- Functional starter armor.
- Implemented weapon scaling.
- Implemented skills.
- Implemented talents.
- Implemented professions.
- Acquisition mechanisms.
- Starting Armory functionality.
- Character creation changes.
- Save and load integration.
- Death persistence decisions.
- Multiplayer compatibility considerations.
- Balance adjustments.
- Gameplay test results.
- Visual validation results.
- Regression test results.
- Discovered and corrected defects.
- Unresolved dependencies.
- Remaining limitations.
- Recommended next development steps.

Report actual implementation results rather than describing intended functionality as completed work.

---

# FINAL DESIGN PRINCIPLE

Attributes determine what a character is capable of learning.

Acquisition determines what a character actually knows.

Equipment determines how a character approaches combat and expeditions.

Talents determine how a character specializes.

Player decisions determine what a character becomes.

Character presets establish an initial recommendation, not a permanent identity.

Professions describe acquired expertise, not exclusive gameplay privileges.

Weapon scaling rewards complementary character builds rather than enforcing rigid weapon restrictions.

The Starting Armory establishes a character's initial equipment without determining their eventual playstyle.

DUNGEON must give players the tools to create their own identity rather than forcing them to choose one.

A player who never specializes in combat should still be someone their teammates genuinely want to bring into a dungeon.