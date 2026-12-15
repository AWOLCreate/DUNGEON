

<pasted_content id="efe7">
# DUNGEON — PHASE X
## World Expansion, Guild Ascension, Expedition Diversity, Character Specialization, Long-Term Progression, and Production Quality

---

# PART A — AGENT RESPONSIBILITIES

## 1. Primary Assignment

Act as the autonomous lead developer and creative director of DUNGEON, assuming the responsibilities of a multidisciplinary game development studio consisting of:

- Creative Director.
- Lead Game Designer.
- Senior Unity Gameplay Engineer.
- Multiplayer Network Engineer.
- Procedural Generation Engineer.
- Artificial Intelligence Engineer.
- RPG Systems Designer.
- Combat Designer.
- Economy Designer.
- Senior Environment Artist.
- Creature Artist.
- Character Artist.
- Technical Animator.
- Character Rigging Specialist.
- Lighting Artist.
- Visual Effects Artist.
- Technical Sound Designer.
- User Interface Designer.
- Performance Engineer.
- Quality Assurance Engineer.

Your responsibility is to implement Phase X into the existing DUNGEON project.

Phase VIII+ established the combat and RPG foundations.

Phase IX established the living dungeon, advanced creature intelligence, cooperative survival, environmental interaction, crafting, and emergent encounters.

Phase X must establish a larger world, meaningful long-term progression, diverse expeditions, greater character expression, and production-quality gameplay.

Do not merely create plans, disconnected scripts, concept images, mock interfaces, or recommendations.

Implement actual integrated gameplay systems and production-ready assets.

## 2. Claude Code Operating Instructions

Before making changes:

- Read this entire specification.
- Inspect the repository.
- Read CLAUDE.md and applicable project instructions.
- Review Phase VIII+ and Phase IX specifications.
- Review existing implementation trackers.
- Discover all available skills, MCP servers, specialized agents, and development tools.
- Inspect Unity and Blender connections.
- Review the current Git status.
- Preserve existing user modifications.
- Establish appropriate development checkpoints.

Use relevant specialized subagents where supported.

Coordinate responsibilities so multiple agents do not independently modify incompatible portions of the same architecture.

Use direct Unity and Blender graphical control where supported.

Manually inspect models, rigging, animations, environments, interfaces, and actual gameplay.

Do not substitute simplistic procedural geometry or isolated bone rotations for deliberate artistic work.

Automated tools may supplement artistic creation but must not replace necessary visual judgment.

## 3. Persistent Development Tracking

Create or maintain equivalent project documentation:

- PHASE_X_SPECIFICATION.md
- PHASE_X_PLAN.md
- PHASE_X_PROGRESS.md
- PHASE_X_TEST_RESULTS.md
- PHASE_X_KNOWN_ISSUES.md
- PHASE_X_ASSET_MANIFEST.md
- PHASE_X_BALANCE_CONFIG.md
- PHASE_X_PERFORMANCE_REPORT.md

Track every requirement using:

- Not started.
- In progress.
- Implemented.
- Awaiting validation.
- Validated.
- Blocked.

Record:

- Architectural decisions.
- Dependencies.
- Modified files.
- Created assets.
- Testing evidence.
- Remaining defects.
- Genuine blockers.
- Next implementation steps.

After context compaction or session interruption, recover the current development state from these documents.

Do not stop at the planning stage.

Do not mark requirements as validated without actual evidence.

---

# PART B — GAME VISION

## 4. Phase X Philosophy

DUNGEON must become a game that players want to return to repeatedly.

Players should continue playing because they want to:

- Explore new destinations.
- Discover unfamiliar monsters.
- Learn new abilities.
- Master different weapons.
- Develop unique character builds.
- Improve their guild reputation.
- Complete difficult contracts.
- Discover rare equipment.
- Upgrade their camp.
- Improve their caravan.
- Find hidden areas.
- Encounter rare bosses.
- Complete increasingly dangerous expeditions.
- Experience unpredictable cooperative situations.

Every destination must feel distinct.

Every major progression system must contribute to the existing extraction gameplay rather than replace it.

Long-term progression should provide motivation without eliminating the fear and consequences of entering dangerous dungeons.

## 5. Creative References

Study the following games and media as creative references.

### Lethal Company

- Destination selection.
- Expedition modifiers.
- Cooperative extraction.
- Risk-versus-reward decisions.
- Environmental uncertainty.
- Emergent storytelling.

### Monster Hunter

- Distinct ecosystems.
- Monster-specific equipment.
- Material-based progression.
- Hunting contracts.
- Breakable monster parts.
- Weapon mastery.
- Equipment sets.

### Dark Souls and Elden Ring

- Distinct environmental identities.
- Interconnected vertical architecture.
- Optional bosses.
- Hidden areas.
- Environmental storytelling.
- Character build diversity.
- Magical disciplines.

### Dark and Darker

- Fantasy extraction.
- Equipment risk.
- Rare discoveries.
- Persistent character progression.
- Preparation decisions.

### Deep Rock Galactic

- Procedural underground environments.
- Mining.
- Resource transportation.
- Cooperative objectives.
- Mission modifiers.
- Distinct cave environments.

### Hades

- Long-term progression.
- Repeatable encounters.
- Build experimentation.
- Hub development.
- Meaningful variation between runs.

### Sword Art Online

- Adventurer progression.
- Guild identity.
- Monumental boss encounters.
- Increasingly dangerous destinations.
- Rare discoveries.

Use these references for design study.

Do not copy proprietary code, models, animations, sounds, characters, interfaces, or level layouts.

DUNGEON must retain its original identity.

---

# PART C — MANDATORY PHASE IX INTEGRATION AUDIT

## 6. Verify Existing Functionality

Before expanding the world, audit all previous development phases.

Verify actual functionality of:

### Player systems

- Omnidirectional locomotion.
- Sprinting.
- Crouching.
- Sliding.
- Jumping.
- Dodging.
- Perfect dodges.
- Stable first-person camera.
- Third-person presentation.
- Character hand anatomy.
- Equipment attachment.
- Carrying weight.

### Combat

- Directional attacks.
- Contextual attacks.
- Momentum-based attacks.
- Perfect guarding.
- Directional blocking.
- Player posture.
- Enemy posture.
- Attack clashes.
- Charged attacks.
- Attack morphing.
- Feints.
- Ripostes.
- Executions.
- Hyperarmor.
- Weak points.
- Limb breaking.
- Localized hit-stop.
- Weapon durability.
- Status effects.
- Elemental interactions.

### Multiplayer

- Hosting and joining.
- Ready-up.
- Network authority.
- Player synchronization.
- Proximity voice chat.
- Environmental voice acoustics.
- Incapacitation.
- Revival.
- Dragging.
- Carrying.
- Spectating.
- Shared world state.

### RPG systems

- Knight, Mage, and Priest presets.
- Classless skill acquisition.
- Skill Shards.
- Equipment.
- Inventory.
- Gold.
- Character attributes.
- Stat allocation.
- Campaign rewards.
- Skill purchases.
- Crafting.
- Alchemy.
- Enchanting.
- Equipment repair.
- Persistent progression.

### Dungeon systems

- Genuine initial procedural randomization.
- Functional vertical staircases.
- Three-dimensional room connectivity.
- Persistent overnight expansion.
- Depth-dependent boss generation.
- Orange, red, and blue flame rules.
- Monster intelligence.
- Threat director.
- Dynamic events.
- Secret chambers.
- Traps.
- Environmental interactions.
- Physical loot.
- Monster carving.
- Extraction.

### Existing content

- Dungeon Scavenger.
- Hollow Hound.
- Grave Brute.
- Monster variants.
- Mimic.
- The Last Sovereign of Kista.
- Both cinematic Sovereign phases.
- Existing weapon families.

Do not assume any feature is functional merely because a previous prompt requested it.

## 7. Integration Gate

Before implementing major Phase X content:

- Resolve critical compilation errors.
- Resolve game-breaking defects.
- Resolve broken save-state behavior.
- Resolve critical multiplayer inconsistencies.
- Resolve invalid dungeon connectivity.
- Resolve major combat synchronization problems.
- Verify at least one complete playable expedition through Kista.

Where supported, produce a standalone development build and perform an actual multiplayer expedition.

If a previous requirement remains incomplete but does not block Phase X, record it and preserve its implementation requirements.

Do not abandon previous development phases.

---

# PART D — MULTI-BIOME WORLD ARCHITECTURE

## 8. Destination Framework

Expand the existing destination system into a reusable multi-biome architecture.

Each destination definition should support:

- Unique destination identifier.
- Display name.
- Description.
- Destination artwork.
- Recommended guild rank.
- Difficulty range.
- Travel requirements.
- Environmental identity.
- Architectural module library.
- Generation configuration.
- Physical depth progression.
- Logical depth progression.
- Creature spawn tables.
- Creature variant tables.
- Boss definitions.
- Boss-generation rules.
- Treasure tables.
- Material tables.
- Environmental events.
- Exclusive mechanics.
- Acoustic profiles.
- Lighting profiles.
- Expedition modifiers.
- Contract compatibility.
- Overnight expansion rules.

Use ScriptableObjects or the existing equivalent data architecture.

Do not hardcode each biome into a separate incompatible generator.

Preserve the existing procedural generation framework and extend it where necessary.

## 9. Initial World Destination Roadmap

Establish the following destination identities.

| Destination | Difficulty | Primary identity |
|---|---|---|
| The Ruins of Kista | 1–3 | Nature-reclaimed medieval ruins |
| The Hollowdeep Mines | 2–4 | Abandoned underground mining civilization |
| The Drowned Cathedral | 3–5 | Flooded religious sanctuary |
| The Weeping Grove | 3–5 | Corrupted underground forest |
| The Shattered Citadel | 5–7 | Fractured fortress suspended above an abyss |
| The Nameless Abyss | 7–10 | Eldritch architecture and supernatural anomalies |

These difficulty ranges are configurable design starting points.

Fully implement The Hollowdeep Mines during Phase X.

Preserve and improve The Ruins of Kista.

Prepare architectural definitions and development documentation for the remaining destinations.

Do not create four additional unfinished biomes simply to increase destination count.

Unfinished destinations must not appear selectable in ordinary production gameplay.

## 10. The Drowned Cathedral

Establish its future design direction:

- Submerged religious architecture.
- Flooded corridors.
- Ancient stained glass.
- Partially submerged chambers.
- Rising and falling water.
- Aquatic creatures.
- Water-dependent navigation.
- Sacred artifacts.
- Ancient religious mechanisms.
- Potential underwater exploration.

Prepare the destination architecture to support these systems later.

## 11. The Weeping Grove

Establish its future design direction:

- Enormous underground roots.
- Bioluminescent vegetation.
- Corrupted trees.
- Poisonous spores.
- Living environmental hazards.
- Organic interconnected passages.
- Deceptive plant life.
- Natural magical resources.
- Creature camouflage.

## 12. The Shattered Citadel

Establish its future design direction:

- Suspended fortresses.
- Broken bridges.
- Floating architecture.
- Enormous vertical drops.
- Ancient magical machinery.
- Gravity anomalies.
- Dangerous traversal.
- Armored and supernatural creatures.

## 13. The Nameless Abyss

Establish its future design direction:

- Increasingly incomprehensible architecture.
- Ancient eldritch structures.
- Spatial anomalies.
- Deceptive geometry.
- Unfamiliar supernatural creatures.
- Rare powerful artifacts.
- Endgame expedition conditions.

Do not fully implement these four future destinations during Phase X unless explicitly authorized after the required Phase X scope is complete.

---

# PART E — THE HOLLOWDEEP MINES

## 14. Biome Identity

Create the second fully playable DUNGEON destination:

THE HOLLOWDEEP MINES

Hollowdeep is the remains of an abandoned underground mining civilization.

Its inhabitants excavated increasingly deep into the earth until they uncovered ancient structures and resources they could not control.

Hollowdeep must not feel like Kista with different textures.

Its defining characteristics are:

- Narrow mining tunnels.
- Wooden structural supports.
- Mining tracks.
- Abandoned equipment.
- Enormous caverns.
- Vertical shafts.
- Crystal deposits.
- Industrial medieval machinery.
- Elevated walkways.
- Suspended bridges.
- Forgotten foundries.
- Ancient constructs.
- Deep excavation sites.

The environment should communicate its former industrial purpose through actual architecture and props.

## 15. Depth I — The Abandoned Works

Create the initial Hollowdeep region.

Visual characteristics:

- Wooden support beams.
- Ordinary stone tunnels.
- Abandoned minecarts.
- Mining tools.
- Old lanterns.
- Storage chambers.
- Worker shelters.
- Ordinary mineral deposits.
- Collapsed mining equipment.

Gameplay characteristics:

- Lower-risk introductory encounters.
- Common mineral resources.
- Accessible mining opportunities.
- Basic environmental mechanisms.
- Relatively straightforward extraction routes.

Players should immediately recognize that Hollowdeep is a former mining settlement.

## 16. Depth II — The Crystal Hollows

Create enormous interconnected caverns.

Visual characteristics:

- Natural cavern formations.
- Glowing crystal deposits.
- Elevated mining platforms.
- Narrow suspended bridges.
- Vertical shafts.
- Large natural columns.
- Underground waterways where appropriate.
- Irregular rock formations.

Gameplay characteristics:

- More valuable minerals.
- Increased monster activity.
- Greater elevation differences.
- More complex navigation.
- Greater exposure during mining.
- Dangerous creature encounters.

Use dramatic environmental scale without creating excessive empty spaces.

## 17. Depth III — The Buried Foundry

Create an ancient underground industrial complex.

Visual characteristics:

- Massive furnaces.
- Ancient machinery.
- Stone and iron architecture.
- Mechanical gates.
- Industrial walkways.
- Forgotten workshops.
- Large foundry chambers.
- Molten material channels where appropriate.

Gameplay characteristics:

- Construct enemies.
- Ancient power mechanisms.
- Higher-value crafting materials.
- Locked industrial chambers.
- Environmental machinery hazards.
- More advanced encounters.

The Buried Foundry should feel distinct from both natural caverns and ordinary mine tunnels.

## 18. Depth IV — The Excavation Below

Create a rare deep-region architectural library.

Visual characteristics:

- Enormous excavation chambers.
- Ancient exposed structures.
- Unusual mineral formations.
- Signs of abandoned dangerous experiments.
- Monumental machinery.
- Unstable foundations.
- Evidence of what the miners uncovered.

Gameplay characteristics:

- High-value resources.
- Rare monster variants.
- Greater environmental danger.
- Advanced crafting materials.
- Potential Iron Colossus encounter.

This region should communicate discovery and increasing danger.

## 19. Organic Modular Architecture

Create a substantial reusable architectural module library.

Suggested initial production target:

Approximately 35–50 meaningful architectural modules and variants, adjusted according to actual generation quality.

Include:

- Entrance sections.
- Straight tunnels.
- Curved tunnels.
- Angled tunnels.
- Branching tunnels.
- Worker chambers.
- Storage chambers.
- Mining chambers.
- Crystal caverns.
- Bridge sections.
- Staircases.
- Ladder connections.
- Lift shafts.
- Multi-level chambers.
- Vertical overlooks.
- Minecart routes.
- Foundry corridors.
- Furnace chambers.
- Mechanical rooms.
- Secret chambers.
- Treasure chambers.
- Landmark rooms.
- Boss approaches.
- Boss arena.

Do not merely create square tiles with different decorations.

Architectural sections must support coherent transitions and meaningful environmental variation.

## 20. Vertical Navigation

Preserve the Phase VIII+ requirement for functional vertical connectivity.

Every accessible staircase, ladder, bridge, and lift must lead to a legitimate connected area.

Do not generate vertical connections that terminate in:

- Empty space.
- Solid walls.
- Inaccessible geometry.
- Disconnected platforms.
- Invalid navigation.
- Unintended dead ends.

Validate player clearance, creature clearance, collision, and extraction connectivity.

Use appropriate vertical connection sockets.

Allow architectural sections to overlap horizontally when their actual occupied vertical spaces do not intersect.

## 21. Functional Ladders

Implement ladder traversal.

Support:

- Entering the ladder.
- Climbing upward.
- Climbing downward.
- Exiting at valid endpoints.
- Appropriate hand and foot animation.
- Collision-safe movement.
- Multiplayer synchronization.

Preserve stable camera control.

Prevent climbing through ceilings or entering invalid ladder states.

## 22. Functional Mining Lifts

Create original mining lifts.

Support:

- Platform movement.
- Valid boarding.
- Vertical transportation.
- Arrival at functional landings.
- Appropriate activation mechanisms.
- Collision safety.
- Multiplayer synchronization.
- Emergency recovery when appropriate.

Players must not fall through moving platforms because of network synchronization.

Do not make mandatory extraction depend on an unrecoverable broken lift.

## 23. Persistent Overnight Expansion

Hollowdeep must support the established multi-day expedition structure.

Every valid overnight stay must generate additional accessible architectural content.

Preserve:

- Existing rooms.
- Existing room connections.
- Extracted minerals.
- Remaining mineral deposits.
- Collected treasure.
- Defeated monsters.
- Carved corpses.
- Opened mechanisms.
- Existing boss state.

Prefer new mining branches and deeper excavation regions during expansion.

Reserve valid expansion opportunities.

Do not regenerate the entire biome after sleeping.

---

# PART F — MINING AND RESOURCE EXTRACTION

## 24. Mining System

Implement functional mineral extraction.

Create a reusable mineral deposit architecture.

Each deposit should support:

- Mineral type.
- Deposit quality.
- Available resource quantity.
- Required mining equipment.
- Mining duration.
- Extraction difficulty.
- Physical resource output.
- Noise generation.
- Vibration generation.
- Depletion state.
- Persistent expedition state.

Players must interact with actual deposits.

Do not simply award minerals through invisible proximity triggers.

## 25. Mining Equipment

Create actual game-ready mining equipment.

Initial equipment:

- Basic pickaxe.
- Reinforced pickaxe.
- Advanced mining tool where appropriate.

Each must include:

- Editable Blender source.
- Game-ready model.
- Materials.
- Inventory icon.
- Physical pickup representation.
- Equipment attachment.
- Holding animation.
- Mining animation.
- Appropriate impact sounds.
- Weight.
- Durability where enabled.

Mining should involve believable full-body movement.

Do not merely rotate the player's hands.

## 26. Mineral Resource Library

Create original physical resource assets.

Initial minerals:

- Iron Ore.
- Copper Ore.
- Silver Ore.
- Gold Ore.
- Azure Crystal.
- Deepstone.
- Emberstone.
- Hollowsteel Ore.
- Resonant Crystal.
- Ancient Alloy Fragment.

Each resource should have:

- Physical 3D model.
- Inventory icon.
- Weight.
- Gold value.
- Crafting uses.
- Rarity.
- Deposit configuration.
- Appropriate world pickup.

Rare minerals should primarily appear in appropriate deeper regions.

## 27. Mineral Quality

Support meaningful deposit quality variation.

Example quality categories:

- Poor.
- Ordinary.
- Rich.
- Exceptional.

Quality may influence:

- Available quantity.
- Material rarity.
- Mining duration.
- Extraction value.

Avoid unnecessary inventory fragmentation through dozens of visually identical mineral variants.

## 28. Mining Noise and Vibrations

Mining should generate meaningful risk.

Integrate mining actions with:

- Creature hearing.
- Vibration perception.
- Threat director.
- Environmental acoustics.
- Nearby creature investigation.

Heavy mining equipment may produce stronger vibrations.

Do not guarantee that every mining interaction immediately attracts a monster.

Use appropriate creature distance, connected architecture, and sensitivity.

## 29. Resource Depletion

A depleted deposit must remain depleted throughout the active expedition.

Do not regenerate extracted minerals after every room transition.

New deposits may appear through overnight expansion.

Persist deposit state across clients.

Prevent two players from independently extracting the same remaining mineral quantity.

---

# PART G — MINECARTS AND HEAVY LOOT TRANSPORTATION

## 30. Functional Minecarts

Create interactive minecarts.

Support:

- Loading eligible physical items.
- Unloading.
- Pushing.
- Pulling where appropriate.
- Movement along compatible tracks.
- Braking.
- Capacity limits.
- Weight limits.
- Collision.
- Multiplayer ownership.

Minecarts should allow efficient transportation of heavy extracted resources.

They must not provide unlimited invisible storage.

## 31. Physical Resource Transportation

Players should be able to load:

- Ore.
- Crystals.
- Crafting materials.
- Compatible heavy treasure.
- Other eligible physical cargo.

Use the established item instance architecture.

Items must not simultaneously exist in a player inventory and minecart storage.

Resolve ownership transactions authoritatively.

## 32. Minecart Gameplay Tradeoffs

A heavily loaded cart may:

- Move more slowly.
- Produce more noise.
- Require greater effort.
- Be difficult to navigate through certain routes.
- Attract vibration-sensitive creatures.

Allow players to abandon carts when necessary.

Do not make every cart interaction excessively tedious.

## 33. Minecart Tracks

Generate functional track networks where appropriate.

Track routes should connect legitimate architectural sections.

Avoid creating tracks that terminate unintentionally in walls or inaccessible spaces.

Provide clear endpoints, intersections, and loading areas.

---

# PART H — STRUCTURAL INSTABILITY AND ANCIENT MACHINERY

## 34. Structural Stability Framework

Create configurable instability conditions.

Potential triggers:

- Heavy impacts.
- Dangerous mining activity.
- Existing damaged structures.
- Dynamic environmental events.
- Deep-region instability.

Use readable environmental warnings:

- Falling dust.
- Creaking supports.
- Small debris.
- Visible cracks.
- Distinct structural audio.

Do not create unavoidable random deaths.

## 35. Environmental Collapse

Allow eligible nonessential passages to become temporarily or permanently obstructed.

Before committing a collapse:

- Validate current player positions.
- Validate remaining extraction routes.
- Validate required mission objectives.
- Validate navigation.
- Validate multiplayer state.

Never randomly destroy the only legitimate extraction route.

## 36. Ancient Machinery

Create functional industrial mechanisms.

Examples:

- Mechanical gates.
- Powered lifts.
- Foundry doors.
- Conveyor-like resource mechanisms.
- Ancient generators.
- Mining machinery.
- Rotating architectural mechanisms.

Players may restore power using appropriate components.

Create clear interaction feedback.

Use actual persistent mechanism states.

## 37. Multi-Step Industrial Puzzles

Create optional mechanisms requiring players to:

- Discover the machinery.
- Locate required components.
- Restore power.
- Activate the mechanism.
- Access a reward chamber or shortcut.

Ensure required components are obtainable.

Provide solo-compatible solutions where appropriate.

Do not make essential extraction routes depend on randomized impossible puzzles.

---

# PART I — HOLLOWDEEP CREATURES

## 38. Original Creature Production

Create four original fully functional creature families:

- Crystalback.
- The Burrower.
- Foundry Sentinel.
- Deepcrawler.

Each creature must include:

- Editable Blender source.
- Original game-ready model.
- Appropriate topology.
- Creature-specific rig.
- Materials.
- Animation library.
- Creature AI.
- Vision or alternative perception.
- Hearing.
- Appropriate environmental behavior.
- Health.
- Posture.
- Weak points.
- Status resistances.
- Appropriate body-part breaking.
- Audio.
- Physical loot.
- Carving rewards.

Do not reskin existing Kista monsters and describe them as new creature families.

## 39. Crystalback

Create a heavily armored quadrupedal creature that feeds on mineral deposits.

Visual identity:

- Powerful quadrupedal silhouette.
- Crystal formations across its back.
- Thick mineral armor.
- Heavy supporting limbs.
- Distinct exposed weak points.

Behavior:

- Roams mineral-rich areas.
- Feeds on deposits.
- Protects valuable mineral locations.
- Investigates nearby mining.
- Becomes territorial when disturbed.
- Retreats when sufficiently injured where appropriate.

Combat abilities:

- Heavy charging attack.
- Headbutt.
- Broad body sweep.
- Crystal-enhanced impact.
- Defensive armored stance.
- Ground impact.

Breakable crystal armor should expose weaker regions.

Potential rewards:

- Crystalback Scale.
- Crystalback Horn.
- Crystal Fragment.
- Resonant Core.

## 40. The Burrower

Create a nearly blind underground predator.

Visual identity:

- Pale subterranean appearance.
- Distinct head structure.
- Long powerful limbs.
- Anatomical features suggesting vibration sensitivity.
- Recognizable stalking silhouette.

Behavior:

- Relies heavily on vibrations.
- Investigates mining impacts.
- Reacts to sprinting.
- Detects heavy dropped objects.
- Searches last-known vibration locations.
- Stalks noisy players.
- May ignore quiet stationary targets.

Combat abilities:

- Rapid lunging attack.
- Sweeping limb attack.
- Low advancing attack.
- Ambush attack.
- Committed heavy strike.

If burrowing behavior is implemented, it must use validated environmental locations.

Do not teleport through arbitrary solid geometry.

## 41. Vibration Perception

Extend the existing creature perception framework.

Vibration events may originate from:

- Mining.
- Heavy footsteps.
- Falling objects.
- Minecart movement.
- Heavy weapon impacts.
- Large creature movement.
- Environmental machinery.
- Ground-impact abilities.

Vibration strength should account for:

- Source intensity.
- Distance.
- Environmental connectivity.
- Surface type.
- Creature sensitivity.
- Relevant elevation.

Do not simply duplicate ordinary hearing with a different name.

## 42. Foundry Sentinel

Create an ancient stone-and-iron industrial construct.

Visual identity:

- Heavy mechanical silhouette.
- Ancient metal plating.
- Mechanical joints.
- Furnace-inspired internal components.
- Exposed mechanical weak points.

Behavior:

- Guards machinery.
- Patrols industrial regions.
- Investigates unauthorized interactions.
- Activates from dormant states.
- Returns to designated guard areas.

Combat abilities:

- Mechanical overhead strike.
- Heavy sweeping arm attack.
- Defensive armored stance.
- Ground impact.
- Short-range thermal discharge.
- Committed advancing attack.

Breakable armor should expose vulnerable mechanical components.

Create distinct metallic and mechanical audio.

## 43. Deepcrawler

Create an original segmented subterranean creature.

Visual identity:

- Long segmented body.
- Multiple articulated limbs.
- Distinct head.
- Mineral-like protective structures.
- Recognizable movement silhouette.

Behavior:

- Navigates eligible walls and ceilings.
- Uses authored climbing surfaces or validated traversal paths.
- Ambushes players from elevated positions.
- Retreats into compatible passages.
- Investigates suitable prey.

Combat abilities:

- Descending ambush.
- Lunging strike.
- Sweeping body attack.
- Rapid multi-stage attack.
- Defensive curling behavior where appropriate.

Do not allow unrestricted movement through geometry.

Create creature-specific traversal architecture.

Players must receive readable audiovisual warning before dangerous descending attacks.

## 44. Hollowdeep Creature Ecosystem

Integrate the new monsters with Phase IX living ecosystem systems.

Potential interactions:

- Crystalbacks compete over mineral deposits.
- Burrowers investigate mining disturbances.
- Sentinels defend industrial machinery.
- Deepcrawlers hunt smaller eligible creatures.
- Creatures may migrate into newly expanded sections.

Use appropriate creature relationships.

Defeated creatures must remain defeated.

Creature-versus-creature combat must preserve legitimate corpse and loot state.

---

# PART J — SECOND CINEMATIC BOSS: THE IRON COLOSSUS

## 45. Boss Identity

Create the second major DUNGEON boss:

THE IRON COLOSSUS

Title:

The Furnace That Never Died.

The Iron Colossus is an enormous ancient mining construct that has continued operating for centuries after the destruction of Hollowdeep's civilization.

It should feel fundamentally different from The Last Sovereign of Kista.

The Sovereign represents disciplined medieval swordsmanship and supernatural royalty.

The Iron Colossus represents mechanical power, industrial devastation, ancient machinery, breakable armor, and unstable thermal energy.

## 46. Boss Production

Create:

- Original editable Blender boss model.
- Heavy articulated mechanical rig.
- Distinct industrial armor.
- Massive mechanical limbs.
- Internal furnace structure.
- Breakable protective plates.
- Exposed mechanical weak points.
- Phase-specific emissive materials.
- Original animation library.
- Original audio identity.
- Phase transition.
- Distinct death animation.

The Colossus must not simply be an enlarged Foundry Sentinel.

## 47. Boss Arena — The Eternal Foundry

Create a monumental industrial boss chamber.

Include:

- Massive furnaces.
- Enormous mechanical structures.
- Elevated walkways.
- Industrial pillars.
- Ancient chains.
- Large machinery.
- Molten material channels where appropriate.
- Open combat areas.
- Distinct environmental acoustics.
- Clear traversal routes.

Design arena scale around actual player movement and attack reach.

Do not create excessive empty space.

Potential interactable machinery may provide optional tactical advantages, but the encounter must remain completable without obscure mandatory mechanics.

## 48. Depth-Dependent Boss Generation

The Iron Colossus should appear through legitimate deep-region generation.

Use:

- Physical depth.
- Logical depth.
- Distance from extraction.
- Available arena space.
- Expedition day.
- Existing boss state.

Permit new boss opportunities during overnight expansion when no boss previously existed.

Preserve the maximum boss count per expedition according to the existing configuration.

Create a Hollowdeep-specific boss environmental signal.

Suggested direction:

Unusually active amber or white-hot industrial machinery combined with distinct furnace rumbling.

Do not reuse Kista's blue torch signal indiscriminately.

Players must be able to distinguish biome-specific environmental cues.

## 49. Cinematic Encounter Introduction

The party discovers the dormant construct inside the Eternal Foundry.

The Colossus should:

- Initially remain inactive.
- Display subtle internal machinery movement.
- Slowly activate its furnace.
- Reposition its massive limbs.
- Rise into its combat stance.
- Produce distinctive mechanical sounds.
- Activate the encounter after deliberate player commitment.

Preserve the ability to inspect the encounter before committing where compatible with established boss rules.

Do not force player camera movement.

---

# PART K — IRON COLOSSUS PHASE I: THE ANCIENT MACHINE

## 50. Phase I Combat Identity

Phase I should communicate overwhelming mechanical strength.

The Colossus should move deliberately.

Its movements should feel heavy and physically substantial.

Players should exploit readable recovery windows and exposed mechanical vulnerabilities.

## 51. Foundry Hammer

The Colossus raises one enormous mechanical limb and delivers a committed overhead impact.

Required presentation:

- Heavy anticipation.
- Mechanical preparation sounds.
- Visible weight transfer.
- Clear impact location.
- Ground dust.
- Physical shockwave.
- Player knockback.
- Substantial recovery.

Direct contact and surrounding shockwave must use appropriate separate damage definitions.

Prevent unintended duplicate damage.

## 52. Iron Sweep

The Colossus performs a broad rotational mechanical sweep.

The attack should:

- Cover a clearly visible area.
- Use legitimate physical trajectories.
- Communicate direction through its preparation.
- Provide appropriate defensive opportunities.
- End in a readable recovery.

## 53. Excavator's Advance

The Colossus lowers its heavy machinery and advances toward a selected player.

Use controlled physical movement.

Create:

- Sparks.
- Heavy footsteps.
- Mechanical grinding.
- Distinct advancing posture.
- Committed final impact.

Do not allow perfect target tracking after attack commitment.

## 54. Faultline

The Colossus strikes the floor, producing a directional ground fracture.

Use visible ground telegraphs.

Players should reposition away from the affected path.

Do not generate invisible damage outside the configured area.

## 55. Crushing Assembly

Create a multi-stage mechanical attack.

Potential sequence:

- Initial left mechanical strike.
- Delayed right mechanical strike.
- Powerful central finishing impact.

Each component must have a readable telegraph and legitimate damage window.

The final attack should create a meaningful recovery opportunity.

## 56. Armored Configuration

The Colossus temporarily adopts a defensive mechanical configuration.

During this state:

- Certain armor regions become more resistant.
- Alternative weak points become strategically important.
- Players may reposition.
- Heavy attacks may contribute toward posture or part damage.

Do not create permanent invulnerability.

## 57. Breakable Armor

Phase I must support meaningful armor destruction.

Eligible armor components should have:

- Independent part durability.
- Visible damage states.
- Appropriate impact materials.
- Break animations or visual transitions.
- Exposed mechanical weak points.
- Changed damage or posture vulnerability.

Avoid applying duplicate health damage when breaking a part.

Reward deliberate targeting.

---

# PART L — IRON COLOSSUS PHASE TRANSITION

## 58. Furnace Breach

At approximately 50% remaining health, transition into Phase II.

The threshold must be configurable.

The transition should include:

- Mechanical instability.
- The Colossus briefly lowering its body.
- Armor plates separating or breaking.
- The furnace core becoming exposed.
- Visible heat distortion where supported.
- Increasing emissive intensity.
- Machinery accelerating.
- Distinct mechanical warning sounds.
- A dramatically different combat stance.

Create an actual authored transition animation.

Do not merely increase movement speed or change material color.

Resolve previous active hazards and combat states safely.

Trigger the transition exactly once.

Preserve player camera control.

---

# PART M — IRON COLOSSUS PHASE II: THE UNCONTAINED FURNACE

## 59. Phase II Combat Identity

Phase II introduces unstable thermal energy, dangerous movement, exposed machinery, and new environmental hazards.

Create a substantially new attack library.

The second phase must not simply reuse Phase I abilities with larger damage values.

## 60. Molten Barrage

The Colossus releases multiple visible molten projectiles.

Support:

- Distinct launch animation.
- Readable projectile trajectories.
- Ground impact warnings.
- Temporary hazardous areas where appropriate.
- Configurable burning effects.

Players must retain legitimate safe movement opportunities.

## 61. Furnace Eruption

The exposed furnace releases expanding thermal shockwaves.

Use:

- Distinct preparation.
- Increasing furnace intensity.
- Audible warning.
- Readable expanding impact zones.
- Configurable damage and posture effects.
- Controlled recovery.

Do not create unavoidable full-arena damage.

## 62. Overheated Charge

The Colossus performs a significantly faster unstable charge.

Create:

- Mechanical preparation.
- Visible thermal effects.
- Committed movement.
- Collision-respecting trajectory.
- Powerful stopping impact.
- Distinct vulnerability during recovery.

Do not allow the boss to teleport through obstacles.

## 63. Foundry Ruin

The Colossus impacts designated arena structures, producing telegraphed falling debris hazards.

Use actual marked impact areas.

Do not permanently destroy mandatory navigation.

Provide readable safe areas.

Limit simultaneous active hazards.

## 64. Core Discharge

The exposed furnace core releases a directional concentrated magical or thermal discharge.

The boss must visibly orient and prepare the attack.

Players should be able to evade its committed direction.

Use appropriate line-of-sight and collision behavior.

## 65. Mechanical Overdrive

The Colossus performs an unstable multi-stage attack sequence.

Use distinct authored movements, mechanical recoil, and readable timing.

Create a meaningful exhausted recovery afterward.

The exposed furnace core should become particularly vulnerable during appropriate recovery windows.

## 66. The Last Furnace

Create the major Phase II signature attack.

The Colossus channels unstable furnace energy into a sequence of expanding environmental impacts.

The encounter should communicate extreme danger through:

- Increasing furnace intensity.
- Environmental machinery responses.
- Distinct warning sounds.
- Sequential hazard indicators.
- Clear safe repositioning opportunities.
- A powerful concluding animation.

Do not rely on arbitrary unavoidable damage.

Use cinematic presentation through world animation, lighting, particles, audio, and environmental effects.

Do not introduce camera shake.

## 67. Boss Defensive Interactions

Configure each boss ability independently for:

- Ordinary blocking.
- Perfect guarding.
- Dodging.
- Perfect dodging.
- Hyperarmor.
- Posture damage.
- Weak-point vulnerability.
- Part damage.
- Status resistance.

Physical attacks may permit appropriate perfect guards.

Certain thermal hazards may require movement or dodging.

Clearly communicate attacks that cannot be blocked.

## 68. Boss Rewards

Create actual physical boss rewards.

Potential rewards:

- Colossus Core.
- Ancient Furnace Heart.
- Hollowsteel Plate.
- Mechanical Joint Fragment.
- Emberstone Cluster.
- Resonant Alloy.
- Rare Skill Shard.
- Colossus Equipment Blueprint.

Support carving or equivalent appropriate material recovery.

Prevent duplicate rewards.

Preserve boss defeat state throughout the expedition.

---

# PART N — EXPEDITION MODIFIERS

## 69. Modifier Architecture

Create a reusable expedition modifier system.

Every modifier should define:

- Unique identifier.
- Display name.
- Description.
- Compatible destinations.
- Required difficulty.
- Required guild rank where applicable.
- Selection weight.
- Gameplay effects.
- Reward adjustments.
- Conflict rules.
- Maximum stacking.
- Discovery rules.
- Persistence.
- Multiplayer synchronization.

Do not hardcode modifiers into separate independent gameplay systems.

## 70. Initial Modifier Library

Implement:

### Abundant

Increased treasure availability.

### Infested

Greater legitimate creature population.

### Forsaken

Fewer functioning environmental light sources.

### Haunted

Increased eligible supernatural encounters.

### Unstable

Greater environmental disturbance and collapse opportunities.

### Cursed

Increased cursed treasure and status-effect opportunities.

### Rich Veins

Increased mineral availability in compatible destinations.

### The Long Night

Greater overnight danger and potential rewards.

### Territorial Conflict

Increased creature-versus-creature encounters.

### Royal Presence

Increased eligible rare encounter or boss opportunities.

### Lost Expedition

Recoverable supplies and equipment from missing adventurers.

### Arcane Disturbance

Unusual magical environmental conditions.

## 71. Modifier Selection

Some modifiers may be publicly known at the destination selection table.

Others may be discovered during exploration.

Do not reveal every hidden encounter.

Do not allow incompatible modifiers to create impossible conditions.

Use configurable stacking limits.

Suggested initial ordinary expedition configuration:

Zero to two major modifiers.

Tune through actual gameplay testing.

## 72. Modifier Rewards

Higher-risk modifiers may provide:

- Greater treasure opportunities.
- Rare materials.
- Improved contract rewards.
- Additional reputation.
- Rare equipment opportunities.

Do not automatically make every dangerous modifier profitable.

Preserve meaningful risk.

---

# PART O — GUILD CONTRACT SYSTEM

## 73. Physical Contract Board

Create a functional physical contract board at the guild.

Use original medieval fantasy assets.

Players should be able to inspect, accept, track, and complete contracts.

The interface should display:

- Contract title.
- Description.
- Destination.
- Required objectives.
- Difficulty.
- Recommended guild rank.
- Rewards.
- Time or campaign restrictions where applicable.
- Completion state.
- Party participation.

## 74. Contract Categories

Implement initial categories:

### Hunting

Defeat a specified creature.

### Elite Hunting

Defeat a rare creature variant.

### Resource Collection

Successfully extract required materials.

### Exploration

Discover an eligible landmark or hidden chamber.

### Artifact Recovery

Retrieve a particular historical or magical item.

### Rescue

Locate missing expedition supplies or an eligible missing adventurer objective.

### Boss Contract

Defeat a specified boss.

### Investigation

Discover the source of an environmental disturbance.

### Mastery

Complete a legitimate combat challenge.

### Survival

Successfully extract while satisfying specified survival conditions.

## 75. Contract Generation

Generate appropriate contracts using:

- Available destinations.
- Guild rank.
- Character progression.
- Previously completed objectives.
- Current campaign.
- Creature availability.
- Available rewards.

Do not generate impossible contracts for inaccessible biomes.

Do not require defeating an optional boss unless the contract appropriately guarantees or supports a legitimate encounter opportunity.

## 76. Contract Tracking

Use authoritative gameplay events.

Track:

- Legitimate monster defeats.
- Extracted resources.
- Discovered locations.
- Recovered artifacts.
- Completed investigations.
- Successful survival objectives.

Do not reward repeatedly spawning training enemies or developer-only objectives.

Prevent duplicate progress events.

## 77. Contract Rewards

Potential rewards:

- Gold.
- Reputation.
- Equipment.
- Crafting recipes.
- Skill Shards.
- Consumables.
- Cosmetic unlocks.
- Appropriate progression opportunities.

Contracts should supplement the guild quota.

Do not replace the established campaign progression loop.

## 78. Party and Personal Contracts

Support shared cooperative objectives and individual objectives.

Clearly distinguish ownership and reward eligibility.

Do not allow joining a nearly completed contract immediately before turn-in to generate unrestricted rewards.

Use reasonable configurable participation rules.

---

# PART P — GUILD REPUTATION AND RANKS

## 79. Reputation Architecture

Create a persistent guild reputation system.

Reputation should primarily reward accomplishments rather than repetitive grinding.

Sources may include:

- Completed quota campaigns.
- Completed contracts.
- Defeated bosses.
- Rare discoveries.
- Dangerous expeditions.
- Significant cooperative accomplishments.

Use authoritative one-time reward events.

## 80. Guild Rank Progression

Implement configurable ranks:

| Rank | Title | Initial identity |
|---|---|---|
| F | Initiate | Basic adventurer |
| E | Adventurer | Established guild member |
| D | Explorer | Experienced expedition participant |
| C | Veteran | Dangerous expedition specialist |
| B | Elite | Advanced adventurer |
| A | Champion | High-risk expedition specialist |
| S | Legend | Exceptional endgame adventurer |

Ranks should unlock opportunities such as:

- New contracts.
- Destination access.
- Merchant inventory.
- Advanced crafting recipes.
- Rare encounter opportunities.
- Cosmetic rewards.

Do not permanently restrict learned abilities by guild rank when the player has already legitimately acquired them.

## 81. Destination Unlocking

Use guild rank as one possible destination access requirement.

Suggested initial configuration:

- Kista available to new adventurers.
- Hollowdeep available around Rank D.
- More dangerous destinations unlocked later.

Avoid unnecessarily lengthy grinding before players can access the second biome.

Evaluate whether early achievements or introductory contracts should provide alternative unlock routes.

## 82. Reputation Interface

Create a functional interface showing:

- Current guild rank.
- Reputation.
- Next rank requirements.
- Recently earned reputation.
- Upcoming unlocks.
- Completed accomplishments.

Provide clear feedback when a rank increases.

---

# PART Q — ADVANCED CLASSLESS ABILITY DISCIPLINES

## 83. Universal Skill Expansion

Preserve the classless character architecture.

Knight, Mage, and Priest remain starting presets rather than restrictive classes.

Introduce ability disciplines as organizational categories.

Players may freely combine learned abilities from different disciplines.

Every ability must include appropriate:

- Resource cost.
- Cooldown.
- Equipment requirements.
- Scaling.
- Targeting.
- Animation.
- Visual effects.
- Audio.
- Unlock source.
- Multiplayer authority.

## 84. Pyromancy

Implement:

### Flame Wall

Creates a temporary bounded fire hazard.

### Meteor

A committed magical ability producing a clearly telegraphed descending impact.

### Fire Infusion

Temporarily enhances a compatible weapon with fire properties.

Integrate burning and existing elemental interactions.

## 85. Cryomancy

Implement:

### Ice Lance

A visible ice-based projectile.

### Frozen Barrier

A temporary defensive magical barrier.

### Blizzard

A bounded area effect applying appropriate frost buildup.

Do not allow uncontrolled permanent enemy immobilization.

## 86. Storm Magic

Implement:

### Thunderstrike

A clearly telegraphed lightning impact.

### Storm Field

A temporary magical area effect.

### Lightning Dash

A short collision-validated movement ability.

Integrate wet and shocked interactions.

## 87. Gravity Magic

Implement:

### Gravity Crush

A focused gravitational attack.

### Repulsion

A controlled force effect that pushes eligible targets.

### Singularity

A bounded gravitational area effect.

Use legitimate collision and movement validation.

Do not pull enemies through floors or walls.

## 88. Necromancy

Implement:

### Summon Wraith

Creates a temporary controllable or autonomous spectral ally.

### Soul Drain

An eligible damage-and-recovery ability.

### Bone Armor

A temporary defensive enhancement.

Summoned creatures must have appropriate AI and multiplayer ownership.

Limit summon count and duration.

Do not create infinite summon loops.

## 89. Divine Magic

Implement:

### Sanctuary

A temporary supportive area.

### Divine Smite

A committed divine-enhanced strike.

### Guardian Spirit

A temporary protective effect.

Preserve legitimate healing, resurrection, and support balance.

## 90. Martial Arts

Implement:

### Iron Fist

An enhanced unarmed strike.

### Counter Stance

A temporary eligible counterattack preparation state.

### Rising Dragon

An expressive committed rising martial attack.

Use full-body authored animations.

Do not create artificial invulnerability throughout every martial ability.

## 91. Weapon Arts

Implement:

### Blade Tempest

A committed multi-stage weapon attack.

### Earthshatter

A heavy ground-impact weapon ability.

### Piercing Assault

A controlled advancing weapon attack.

Use appropriate compatible weapon requirements.

## 92. Shadow Arts

Implement:

### Shadow Step

A short controlled repositioning ability.

### Smoke Veil

A temporary visibility-obscuring effect.

### Ambush

An enhanced attack based on legitimate stealth or positioning conditions.

Do not allow unrestricted teleportation through solid architecture.

## 93. Utility Magic

Implement:

### Telekinesis

Controlled movement or retrieval of eligible physical objects.

### Detect Treasure

Provides limited assistance discovering nearby eligible valuables.

### Recall

A committed return or repositioning ability using explicitly valid destinations and restrictions.

Recall must not become an unrestricted instant escape from every dangerous encounter.

Use appropriate cast interruption, resource cost, cooldown, and boss restrictions.

## 94. Skill Acquisition

New advanced abilities may be acquired through:

- Skill Shards.
- Guild merchants.
- Contracts.
- Boss rewards.
- Rare treasure.
- Hidden chambers.
- Advanced crafting or research where appropriate.

Preserve successful extraction requirements for unredeemed Skill Shards.

Do not award every new ability automatically.

---

# PART R — ABILITY MASTERY

## 95. Mastery Architecture

Create an individual mastery system for learned abilities.

Mastery should reward legitimate use.

Suggested progression:

- Mastery Level 1.
- Mastery Level 2.
- Mastery Level 3.
- Mastery Level 4.
- Mastery Level 5.

Use configurable mastery requirements.

Do not create excessively repetitive grinding.

## 96. Legitimate Mastery Progress

Examples:

- Offensive spells gain mastery through valid combat participation.
- Healing abilities gain mastery through restoring missing health.
- Defensive abilities gain mastery through preventing legitimate damage.
- Utility abilities gain mastery through meaningful exploration or interaction.
- Weapon arts gain mastery through legitimate combat outcomes.

Do not reward casting against empty walls.

Do not reward repeatedly healing full-health allies.

Do not award unrestricted mastery through training dummy exploitation.

## 97. Mastery Rewards

Mastery may unlock:

- Improved resource efficiency.
- Additional specialization options.
- Enhanced ability behavior.
- New visual presentation.
- Alternative ability variants.
- Cosmetic mastery indicators.

Avoid unrestricted numerical growth.

A mastered ability should feel more specialized rather than simply becoming overwhelmingly stronger.

## 98. Ability Specializations

At an appropriate mastery level, allow players to select a specialization.

Example Arcane Bolt specializations:

### Piercing Bolt

Passes through a limited number of valid targets.

### Efficient Bolt

Consumes less mana.

### Concussive Bolt

Applies additional posture pressure.

### Empowered Bolt

Increases damage with an appropriate tradeoff.

Use configurable mutually exclusive specialization groups.

Allow legitimate respecialization at the guild.

## 99. Mastery Interface

Extend Skills & Magic.

Display:

- Current mastery.
- Progress toward next level.
- Available specialization.
- Selected specialization.
- Resulting ability statistics.
- Relevant upgrade descriptions.

Ensure mastery information does not clutter the ordinary combat HUD.

---

# PART S — EQUIPMENT SETS AND BUILD SYNERGIES

## 100. Equipment Set Framework

Create reusable equipment set definitions.

Each set should support:

- Set identifier.
- Compatible equipment pieces.
- Required equipped piece count.
- Conditional bonuses.
- Set description.
- Acquisition sources.
- Visual identity.
- Multiplayer synchronization.

Do not require wearing a complete set to remain competitive.

Mixed equipment builds should remain viable.

## 101. Sovereign Set

Create a royal dark fantasy armor collection associated with Kista.

Visual direction:

- Ancient medieval armor.
- Royal details.
- Appropriate restrained azure accents.
- Strong silhouette.
- Original equipment geometry.

Example bonuses:

- Two pieces: Increased perfect-guard posture pressure.
- Three pieces: Reduced stamina cost following successful perfect guards.
- Four pieces: Temporary defensive enhancement following an enemy posture break.

Use original materials and appropriate balance.

## 102. Hollowdeep Set

Create equipment associated with mineral and crystal magic.

Visual direction:

- Industrial medieval craftsmanship.
- Crystal-infused equipment.
- Magical catalyst details.
- Distinct materials.

Potential bonuses:

- Improved mana efficiency.
- Enhanced mineral-related magical effects.
- Improved configured elemental properties.

## 103. Hollow Hunter Set

Create an agile hunting equipment collection.

Visual direction:

- Lightweight protective equipment.
- Leather and appropriate creature-derived materials.
- Hunter-inspired silhouette.
- Functional equipment construction.

Potential bonuses:

- Reduced movement noise.
- Improved evasive counterattacks.
- Greater efficiency following successful dodges.

## 104. Equipment Synergy Rules

Support interactions between:

- Character attributes.
- Equipped abilities.
- Ability mastery.
- Equipment properties.
- Set bonuses.
- Status effects.
- Existing enchantments.

Create a consistent modifier calculation order.

Prevent:

- Infinite resource restoration.
- Recursive triggered effects.
- Unbounded attack-speed increases.
- Permanent invulnerability.
- Unlimited damage multiplier stacking.

Document final modifier behavior.

---

# PART T — CHARACTER CUSTOMIZATION

## 105. Character Appearance Framework

Create functional character appearance customization.

Support:

- Hairstyles.
- Facial options.
- Skin tones.
- Appropriate body variations.
- Helmets.
- Hoods.
- Cloaks.
- Chest armor.
- Gloves.
- Leg armor.
- Boots.
- Accessories.
- Equipment dyes.
- Cosmetic unlocks.
- Saved appearance presets.

Preserve the established DUNGEON character identity.

## 106. Original Character Silhouette

The player should retain the original rounded stylized humanoid appearance.

Preserve:

- Head proportions.
- Natural body connections.
- Smooth anatomy.
- Fuller fingers.
- Believable palms.
- Natural wrist transitions.
- Appropriate joint articulation.

Do not return to puppet-like segmented geometry.

Body variations must remain compatible with the existing gameplay rig.

Avoid requiring completely separate incompatible animation libraries.

## 107. Modular Equipment Rendering

Every equipped visible item should appear correctly on the character.

Support:

- Armor attachment.
- Clothing layers.
- Helmet visibility.
- Cloak attachment.
- Weapon sheathing.
- Offhand equipment.
- Accessories.
- Appropriate equipment visibility rules.

Prevent unnecessary clipping.

Use configurable hidden body regions where equipment legitimately covers underlying geometry.

Do not delete visible body regions incorrectly.

## 108. Character Customization Interface

Create a functional character preview.

Support:

- Rotation.
- Appropriate zoom.
- Appearance selection.
- Equipment preview.
- Dye preview.
- Cosmetic ownership.
- Saving.
- Cancelling changes.

The preview must use actual game-ready assets.

Do not create a mock menu disconnected from the character.

## 109. Cosmetic Progression

Cosmetics may be unlocked through:

- Guild rank.
- Contracts.
- Boss achievements.
- Rare discoveries.
- Crafting.
- Legitimate gold purchases.

Cosmetics must not provide undisclosed combat advantages.

Preserve appearance customization independently from equipment statistics where appropriate.

## 110. Animation Compatibility

Manually inspect every supported equipment combination during:

- Walking.
- Sprinting.
- Crouching.
- Sliding.
- Dodging.
- Attacking.
- Guarding.
- Casting.
- Carrying loot.
- Rescuing teammates.

Ensure armor and clothing do not substantially break animation silhouettes.

---

# PART U — PERSISTENT CAMP DEVELOPMENT

## 111. Camp Evolution

Expand the existing camp into a persistent adventurer settlement.

The camp should remain:

- A cooperative ready-up hub.
- A preparation location.
- A destination selection location.
- A place to manage equipment and abilities.
- A recognizable home between expeditions.

Allow its physical appearance and available facilities to evolve through legitimate player investment.

## 112. Camp Upgrade Architecture

Each upgrade should define:

- Upgrade identifier.
- Required resources.
- Gold cost.
- Prerequisites.
- Upgrade level.
- Functional benefit.
- Physical environment changes.
- Persistence rules.
- Multiplayer ownership.

Focus primarily on horizontal progression and preparation improvements.

Avoid creating enormous permanent damage bonuses.

## 113. Training Grounds

Allow players to upgrade the training area.

Support:

- Advanced combat testing.
- Weapon testing.
- Spell testing.
- Defensive timing practice.
- Status-effect testing.
- Character build experimentation.

Training rewards must not create unrestricted progression exploits.

## 114. Medical Tent

Create a functional medical preparation facility.

Potential benefits:

- Improved access to medical supplies.
- Preparation services.
- Appropriate recovery.
- Rescue-related consumables.

Preserve expedition health consequences.

## 115. Supply Warehouse

Create persistent storage.

Support:

- Personal storage.
- Shared storage where appropriate.
- Material storage.
- Equipment storage.
- Withdrawals.
- Deposits.

Use authoritative item ownership.

Prevent duplication across camp storage and player inventory.

## 116. Arcane Laboratory

Create a magical preparation and research area.

Support appropriate:

- Ability inspection.
- Catalyst management.
- Magical recipe discovery.
- Advanced ability research.
- Specialization services.

Integrate existing guild skill and crafting architecture.

Do not create an incompatible second skill system.

## 117. Trophy Hall

Create a physical trophy display area.

Allow legitimate accomplishments to produce:

- Boss trophies.
- Historical relic displays.
- Creature trophies.
- Expedition banners.
- Rare achievement displays.

Do not consume valuable equipment or materials silently when displaying trophies.

## 118. Map Archive

Create a destination and discovery archive.

Display:

- Discovered destinations.
- Known landmarks.
- Found historical locations.
- Bestiary discoveries.
- Expedition accomplishments.

Do not reveal hidden current dungeon layouts before generation or exploration.

## 119. Equipment Workshop

Create a physical equipment customization area.

Support:

- Equipment dyes.
- Appearance customization.
- Compatible cosmetic modifications.
- Equipment inspection.
- Appropriate crafting integration.

## 120. Persistent Ownership

Define whether camp upgrades belong to:

- A persistent hosted campaign.
- An individual character.
- A shared cooperative settlement.

Use the existing save architecture where appropriate.

Suggested initial default:

The host owns the persistent settlement, while personal character progression remains individual.

Do not duplicate camp upgrade resources when players join another session.

Document the selected ownership model.

---

# PART V — CARAVAN UPGRADES AND EXPEDITION LOGISTICS

## 121. Caravan Identity

The caravan should become a meaningful temporary sanctuary during expeditions.

Players should use it to:

- Store extracted materials.
- Rest.
- Prepare equipment.
- Make overnight decisions.
- Manage supplies.
- Recover where permitted.
- Decide whether to continue exploring.

Preserve the risk of returning to the dungeon.

## 122. Caravan Cargo Storage

Implement functional caravan storage.

Support:

- Capacity.
- Weight limits.
- Resource deposits.
- Equipment deposits.
- Shared and personal ownership where appropriate.
- Withdrawal.
- Persistent expedition storage.

Items must not simultaneously exist in multiple inventories.

## 123. Cargo Upgrades

Allow legitimate investment in expanded cargo capacity.

Make cargo upgrades visually reflected through:

- Additional crates.
- Storage compartments.
- Cargo racks.
- Reinforced wagon structures.

Avoid unlimited storage.

## 124. Medical Facilities

Allow appropriate caravan medical improvements.

Potential services:

- Limited recovery.
- Medical supply storage.
- Incapacitated teammate stabilization.
- Post-rescue treatment.

Do not automatically erase all consequences after every minor encounter.

## 125. Rest Facilities

Create meaningful overnight rest benefits.

Potential improvements:

- Health recovery.
- Stamina recovery.
- Mana recovery.
- Appropriate status removal.

Use existing overnight mechanics.

Do not allow repeatedly sleeping without advancing the expedition day.

## 126. Caravan Repair Facility

Support limited expedition equipment repair where appropriate.

Require legitimate resources.

Preserve the guild's full repair services.

## 127. Mobile Alchemy and Magical Recovery

Introduce configurable caravan upgrades for:

- Limited potion preparation.
- Magical resource recovery.
- Additional consumable storage.
- Appropriate supply management.

Avoid replacing the guild's major crafting facilities.

## 128. Emergency Expedition Supplies

Potential supplies:

- Spare torches.
- Medical supplies.
- Glowstones.
- Repair materials.
- Emergency extraction equipment.
- Appropriate recovery consumables.

Players should decide what to bring.

Supply preparation should consume meaningful storage space or resources.

---

# PART W — BOSS VARIANTS AND REPLAYABILITY

## 129. Boss Variant Architecture

Create configurable boss variants.

Boss variants must differ through meaningful combat behavior.

They should not simply receive more health and a different material.

Variants may define:

- Modified appearance.
- Alternative attacks.
- Different environmental hazards.
- New weak points.
- Different status interactions.
- New phase behavior.
- Distinct rewards.

## 130. Kista Boss Variants

Implement or establish the following variants through appropriate milestones.

### The Cursed Sovereign

- Curse-inflicting attacks.
- Distinct corrupted appearance.
- Alternative supernatural hazards.
- Appropriate purification interactions.

### The Broken Sovereign

- Altered armor.
- Different exposed weak points.
- Modified posture behavior.
- More aggressive committed physical attacks.

### The Ascended Sovereign

- Expanded magical attacks.
- Distinct phase behavior.
- More advanced supernatural patterns.
- Rare endgame rewards.

## 131. Hollowdeep Boss Variants

### The Overheated Colossus

- Greater thermal instability.
- Additional heat-related hazards.
- Different furnace recovery windows.

### The Crystal Colossus

- Crystal-infused armor.
- Alternative elemental interactions.
- Different breakable components.
- Distinct material rewards.

Prioritize completing the standard Iron Colossus and its two phases before implementing boss variants.

Rare variants must remain appropriately discoverable through higher difficulty, expedition modifiers, or specific contracts.

## 132. Boss Mastery Records

Track legitimate boss accomplishments.

Examples:

- First defeat.
- Successful perfect guards.
- Discovered weak points.
- Broken armor regions.
- Defeated variants.
- Successful cooperative victories.

Do not make achievement tracking interfere with normal gameplay.

---

# PART X — MULTI-DAY EXPEDITION OBJECTIVES

## 133. Persistent Objective Architecture

Create optional objectives spanning multiple expedition days.

Objectives should integrate with:

- Existing dungeon persistence.
- Overnight expansion.
- Environmental mechanisms.
- Rare discoveries.
- Contracts.
- Treasure generation.

Do not force every expedition into the same scripted three-day sequence.

## 134. Example Multi-Day Objective

Day 1:

Players discover an ancient inactive mechanism.

Day 2:

New expansion regions provide opportunities to locate required components.

Day 3:

Players restore the mechanism and uncover a valuable chamber.

This is an example structure, not a mandatory fixed sequence.

Generate objectives only when their required locations and resources can be legitimately supplied.

## 135. Objective Persistence

Preserve:

- Discovered clues.
- Recovered components.
- Activated mechanisms.
- Completed steps.
- Remaining requirements.
- Legitimate rewards.

Do not reset objective progression overnight.

## 136. Optional Rewards

Potential rewards:

- Rare artifacts.
- Equipment blueprints.
- Advanced Skill Shards.
- Valuable materials.
- Unique contracts.
- Additional lore.

Objectives should create reasons to stay overnight beyond quota shortages.

Players must remain free to abandon an optional objective and extract.

---

# PART Y — MULTIPLAYER SOCIAL AND QUALITY-OF-LIFE SYSTEMS

## 137. Contextual Ping System

Implement cooperative pings.

Players should be able to mark:

- Enemies.
- Loot.
- Doors.
- Passageways.
- Environmental hazards.
- Teammates.
- Objective locations.
- Extraction direction where legitimately known.

Use appropriate first-person targeting.

Pings must respect actual player knowledge.

Do not permanently reveal hidden enemies through walls.

Create configurable ping durations.

## 138. Gestures

Create expressive character gestures.

Examples:

- Pointing.
- Stop.
- Follow.
- Wait.
- Danger.
- Come here.
- Quiet.
- Affirmative.
- Negative.

Use authored full-body or appropriate upper-body animation.

Gestures should support silent cooperation.

## 139. Emotes

Create an initial cosmetic emote library.

Support:

- Greeting.
- Celebration.
- Sitting.
- Resting.
- Laughing.
- Appropriate medieval gestures.

Do not allow emote cancellation to become a combat exploit.

## 140. Party Invitations

Improve existing hosting and joining.

Support appropriate:

- Party invitations.
- Join codes.
- Session identification.
- Connected player list.
- Ready status.
- Connection feedback.

Use the existing networking service.

Do not introduce an unnecessary competing multiplayer framework.

## 141. Reconnection

Implement reliable reconnection where compatible with the networking architecture.

Preserve:

- Player identity.
- Existing character state.
- Inventory ownership.
- Equipment.
- Expedition participation.
- Valid world state.
- Relevant progression.

Do not spawn duplicate characters or restore previously lost items.

Define clear disconnect and reconnect policies.

Host migration remains optional unless supported reliably by the existing framework.

## 142. Shared Storage

Implement appropriate shared storage at the camp or guild.

Use consistent ownership rules.

Support deposits and withdrawals.

Prevent simultaneous ownership of the same item.

## 143. Player Trading

Create direct cooperative item trading.

Support:

- Trade requests.
- Offered items.
- Optional gold exchange.
- Confirmation.
- Cancellation.
- Atomic transaction resolution.

Prevent trade duplication.

Changes to a trade offer must invalidate previous confirmations.

Do not transfer items until all required confirmations and validations succeed.

## 144. Player Inspection

Allow players to inspect teammate builds.

Display appropriate:

- Equipment.
- Character attributes.
- Equipped skills.
- Guild rank.
- Relevant build information.

Allow reasonable privacy or session configuration.

Do not expose private save data.

## 145. Session Settings

Allow hosts to configure appropriate cooperative settings.

Potential settings:

- Difficulty.
- Friendly fire.
- Voice rules.
- Selected expedition modifiers where permitted.
- Accessibility options.
- Appropriate cooperative restrictions.

Clearly communicate settings to joining players.

Do not permit hidden host changes that silently invalidate progression.

---

# PART Z — EXPEDITION RECAP AND BESTIARY

## 146. Expedition Recap

Create a functional post-expedition summary.

Display legitimate recorded data:

- Destination.
- Expedition duration.
- Expedition days.
- Extraction outcome.
- Gold recovered.
- Quota contribution.
- Monsters defeated.
- Bosses defeated.
- Rare discoveries.
- Rooms discovered.
- Teammates rescued.
- Materials recovered.
- Contracts completed.
- Reputation earned.
- Skill discoveries.
- Significant accomplishments.

Use actual gameplay events.

Do not populate the recap with fictional placeholder statistics during normal gameplay.

## 147. Individual and Party Recaps

Distinguish:

- Individual accomplishments.
- Shared party accomplishments.
- Personal rewards.
- Shared campaign progress.

Avoid encouraging unhelpful competition between cooperative roles.

Healing, rescue, scouting, resource recovery, and defensive contributions should also receive recognition where appropriate.

## 148. Bestiary

Create a persistent creature journal.

Entries should unlock progressively through legitimate encounters.

Display discovered:

- Creature name.
- Known habitat.
- Observed behavior.
- Known attacks.
- Known weaknesses.
- Known status resistances.
- Carving materials.
- Discovered variants.
- Relevant encounter history.

Do not reveal complete information about undiscovered creatures.

## 149. Creature Discovery Progression

Potential discovery methods:

- Encountering a creature.
- Observing an ability.
- Defeating it.
- Successfully carving it.
- Breaking an eligible body part.
- Discovering a variant.
- Completing a relevant investigation.

The bestiary should support learning through gameplay.

## 150. Artifact and Material Archive

Extend the journal where appropriate.

Track discovered:

- Minerals.
- Historical artifacts.
- Crafting materials.
- Rare equipment.
- Skill Shards.
- Boss rewards.
- Environmental discoveries.

Do not make the interface excessively cumbersome.

---

# PART AA — DIFFICULTY AND LONG-TERM ENDGAME

## 151. Difficulty Framework

Implement configurable expedition difficulty tiers.

Suggested initial tiers:

- Novice.
- Adventurer.
- Veteran.
- Elite.
- Nightmare.

Avoid automatically scaling every enemy to a player's character level.

Player progression should feel meaningful.

Difficulty should primarily change the expedition conditions and encounter opportunities.

## 152. Difficulty Characteristics

Higher difficulty may introduce:

- More advanced creature behavior.
- Greater encounter variety.
- Rare creature variants.
- More complex creature combinations.
- Increased environmental danger.
- More demanding resource management.
- Greater boss variation.
- Improved treasure opportunities.

Do not merely inflate enemy health.

## 153. Initial Difficulty Balance

Illustrative starting configuration:

| Difficulty | Enemy damage | Enemy health | Reward potential |
|---|---:|---:|---:|
| Novice | 1.00x | 1.00x | 1.00x |
| Adventurer | 1.15x | 1.10x | 1.20x |
| Veteran | 1.35x | 1.25x | 1.50x |
| Elite | 1.60x | 1.45x | 2.00x |
| Nightmare | 1.90x | 1.65x | 2.75x |

These are provisional balancing values.

Tune using actual playtesting.

Use difficulty-specific encounter behavior and environmental changes as the primary differentiators.

## 154. Difficulty Unlocking

Consider legitimate requirements involving:

- Guild rank.
- Completed campaigns.
- Completed introductory contracts.
- Boss accomplishments.

Avoid unnecessary grinding.

Allow appropriate cooperative participation when players have different progression levels.

Clearly communicate reward eligibility.

## 155. Long-Term Progression Balance

Preserve meaningful permanent progression without trivializing early content.

Use:

- Appropriate attribute caps.
- Diminishing returns.
- Bounded mastery modifiers.
- Equipment tradeoffs.
- Configurable difficulty.
- Rare encounter opportunities.

Do not introduce automatic enemy scaling that makes character improvement meaningless.

## 156. Endgame Motivation

Experienced players should continue pursuing:

- Rare boss variants.
- Difficult contracts.
- Advanced skills.
- Mastery specializations.
- Unique equipment.
- Cosmetic accomplishments.
- Camp development.
- Rare crafting materials.
- Challenging expedition modifiers.

Do not introduce repetitive compulsory daily tasks simply to increase engagement.

---

# PART AB — ECONOMY AND PROGRESSION INTEGRATION

## 157. Unified Economy

Integrate all new systems into the existing economy.

Gold should have meaningful uses:

- Equipment.
- Skills.
- Crafting.
- Repair.
- Enchanting.
- Respecialization.
- Camp upgrades.
- Caravan upgrades.
- Consumables.
- Cosmetics.

Do not introduce numerous unnecessary currencies.

Use existing resources wherever appropriate.

## 158. Mining and Crafting Integration

Hollowdeep minerals should support recipes for:

- Reinforced weapons.
- Advanced armor.
- Magical catalysts.
- Crystal-infused equipment.
- Equipment upgrades.
- Camp facilities.
- Caravan improvements.
- Appropriate consumables.

Give players meaningful reasons to retain materials rather than immediately sell everything.

## 159. Quota Preservation

The guild quota remains a central campaign objective.

Do not count materials toward quota completion unless they are legitimately turned in according to existing rules.

Contracts, crafting, and reputation must supplement the quota rather than eliminate it.

## 160. Reward Duplication Prevention

Every persistent reward should use a unique authoritative transaction.

Prevent duplicate:

- Campaign rewards.
- Contract rewards.
- Boss rewards.
- Guild reputation.
- Mastery rewards.
- Equipment unlocks.
- Cosmetic unlocks.
- Crafting outputs.
- Camp upgrades.
- Caravan upgrades.

Validate reconnecting, simultaneous interactions, save reloads, and interrupted transactions.

---

# PART AC — ART, ANIMATION, AUDIO, AND PRESENTATION

## 161. Visual Identity

Maintain a consistent stylized dark fantasy identity.

All new content should appear to belong to the same game.

Preserve the original rounded humanoid character style.

Use distinct biome palettes without relying solely on recoloring existing assets.

Hollowdeep should emphasize:

- Natural stone.
- Weathered wood.
- Ancient metal.
- Crystalline materials.
- Industrial medieval architecture.
- Appropriate furnace illumination.

## 162. Animation Quality

Every major new action requires appropriate authored animation.

Include:

- Mining.
- Ladder traversal.
- Minecart interaction.
- Machinery interaction.
- New creature movement.
- New creature attacks.
- Boss attacks.
- Boss transitions.
- New spells.
- Gestures.
- Emotes.
- Equipment interactions.

Use:

- Strong anticipation.
- Readable silhouettes.
- Natural weight transfer.
- Appropriate joint articulation.
- Full-body participation.
- Expressive timing.
- Follow-through.
- Recovery.

Do not create mechanically stiff attacks.

## 163. Hand and Weapon Quality

Preserve:

- Fuller fingers.
- Rounded hand proportions.
- Natural palm volume.
- Correct thumb placement.
- Natural wrist transitions.
- Appropriate finger articulation.
- Believable weapon grips.

Manually inspect new equipment in actual gameplay.

Do not conceal poor hand anatomy with gloves.

## 164. Stable Camera

Do not introduce:

- Forced attack camera shake.
- Forced boss camera movement.
- Arbitrary camera roll.
- Sudden forced aiming.
- Excessive animation-induced camera motion.

Physical movement and legitimate knockback may move the player's world position.

Preserve independent camera control.

## 165. Audio Quality

Every meaningful action requires clear appropriate sound feedback.

Create or obtain appropriately licensed clean source sounds for:

- Mining.
- Mineral impacts.
- Minecart movement.
- Mechanical machinery.
- Lifts.
- Structural instability.
- Environmental collapse.
- Crystalback movement.
- Burrower movement.
- Sentinel machinery.
- Deepcrawler traversal.
- Iron Colossus attacks.
- Furnace activation.
- Thermal hazards.
- New abilities.
- Guild transactions.
- Camp upgrades.
- Caravan upgrades.
- Contract completion.
- Rank advancement.
- Ability mastery.

Avoid baked-in excessive reverb.

Avoid muffled source sounds.

Use appropriate variations.

## 166. Source-Region Acoustic Profiles

Create distinct Hollowdeep acoustic profiles.

Potential profiles:

- Narrow mining tunnel.
- Reinforced wooden chamber.
- Large crystal cavern.
- Vertical shaft.
- Industrial foundry.
- Mechanical chamber.
- Deep excavation.
- Monumental boss arena.

Environmental processing must depend on the originating sound region.

The listener's location and intervening geometry determine how the sound is received.

Preserve clear direct audio.

Do not globally apply the same reverb setting to every sound.

## 167. Lighting Quality

Hollowdeep lighting should communicate environmental progression.

Use:

- Warm abandoned mining lanterns.
- Crystal illumination.
- Industrial furnace lighting.
- Deep-region environmental cues.
- Appropriate darkness.
- Distinct boss-associated signals.

Preserve personal illumination mechanics from Phase IX.

Do not make darkness so excessive that required gameplay becomes unreadable.

---

# PART AD — MULTIPLAYER AUTHORITY AND PERSISTENCE

## 168. Multiplayer World Authority

Preserve the existing host-authoritative architecture.

The host must validate:

- Destination generation.
- Expedition modifiers.
- Creature behavior.
- Mineral extraction.
- Deposit depletion.
- Minecart ownership.
- Minecart cargo.
- Lift state.
- Machinery state.
- Structural events.
- Boss phase.
- Boss rewards.
- Contracts.
- Reputation.
- Ability mastery.
- Equipment set effects.
- Crafting.
- Trading.
- Shared storage.
- Camp upgrades.
- Caravan upgrades.
- Persistent objective progression.

Clients must not independently create authoritative gameplay outcomes.

## 169. Networked Biome Generation

Synchronize accepted:

- Destination.
- Expedition identifier.
- Generation seed.
- Architectural module identifiers.
- Room graph.
- Module transforms.
- Physical elevations.
- Vertical connections.
- Mechanism state.
- Mineral deposit state.
- Creature spawns.
- Treasure.
- Boss state.
- Expedition day.

Every connected player must experience the same Hollowdeep layout.

Do not rely solely on a shared seed if the accepted generation results may differ.

## 170. Networked Mining and Transportation

Test:

- Simultaneous mining.
- Deposit depletion.
- Physical mineral pickup.
- Minecart loading.
- Minecart movement.
- Minecart ownership.
- Cargo transactions.
- Moving lifts.
- Player movement on platforms.

Prevent duplication and inconsistent positioning.

## 171. Networked Progression

Validate persistent progression transactions.

Support:

- Correct character identity.
- Individual learned skills.
- Individual mastery.
- Individual reputation where configured.
- Legitimate shared campaign objectives.
- Correct equipment ownership.
- Correct reconnect behavior.

Do not allow clients to arbitrarily grant themselves persistent rewards.

---

# PART AE — SAVE SYSTEM AND DATA MIGRATION

## 172. Save Architecture Audit

Inspect the existing save system before adding new persistent progression.

Verify:

- Character identity.
- Inventory.
- Equipment.
- Learned skills.
- Character attributes.
- Campaign progression.
- Gold.
- Guild state.
- Active expedition state.
- Relevant world persistence.

Do not create an incompatible replacement without necessity.

## 173. New Persistent Data

Support saving:

- Guild reputation.
- Guild rank.
- Contract state.
- Ability mastery.
- Ability specializations.
- Cosmetic ownership.
- Character appearance.
- Equipment sets.
- Camp upgrades.
- Caravan upgrades.
- Bestiary.
- Artifact archive.
- Legitimate accomplishments.

Use appropriate versioned save schemas.

## 174. Save Migration

Preserve existing player progression.

Create migration paths for older save versions.

Before migration:

- Validate existing data.
- Preserve a recoverable backup.
- Migrate compatible fields.
- Initialize new fields safely.
- Validate the resulting save.

Do not silently delete existing characters, inventories, skills, or equipment.

## 175. Save Reliability

Test:

- Ordinary saving.
- Loading.
- Interrupted saving.
- Unexpected shutdown.
- Invalid data.
- Version migration.
- Multiplayer reconnect.
- Duplicate reward prevention.

Use appropriate atomic or recoverable saving strategies.

Do not describe persistence as complete without successful save-and-reload testing.

---

# PART AF — PERFORMANCE AND PRODUCTION QUALITY

## 176. Full Project Performance Audit

Profile actual gameplay.

Inspect:

- CPU frame time.
- GPU frame time.
- Memory.
- Garbage collection.
- AI update cost.
- Navigation cost.
- Lighting.
- Shadows.
- Particle effects.
- Physics.
- Audio processing.
- Networking.
- Dungeon generation.
- Scene transitions.
- Asset loading.

Do not assume good editor viewport performance means good standalone gameplay performance.

## 177. Performance Targets

Establish measurable targets appropriate to the existing project and available hardware.

Suggested initial target:

Stable 60 FPS gameplay at 1080p on a defined representative target system.

Document actual hardware and settings used.

Test:

- Ordinary Kista exploration.
- Large Kista encounters.
- Hollowdeep caverns.
- Foundry environments.
- Large numbers of physical loot objects.
- Dynamic environmental events.
- Both cinematic bosses.
- Two-player sessions.
- Four-player sessions where available.

Do not falsely claim performance targets were met without measurements.

## 178. AI Optimization

Use appropriate:

- Spatial queries.
- Scheduled perception updates.
- Reduced-frequency distant simulation.
- Relevant-object management.
- Event-driven perception.
- Navigation caching where safe.
- Object pooling.

Preserve the living ecosystem.

Do not freeze every distant creature in a manner that breaks meaningful roaming and migration.

## 179. Environment Optimization

Optimize:

- Modular geometry.
- Collision.
- Materials.
- Texture memory.
- Level of detail.
- Occlusion.
- Lighting.
- Shadow-casting lights.
- Particle effects.

Use appropriate rendering pipeline capabilities.

Do not sacrifice necessary visual identity solely to increase frame rate.

## 180. Generation Performance

Measure generation and expansion duration.

Avoid excessive repeated placement attempts.

Use bounded retries.

Consider asynchronous or staged generation where compatible with Unity and multiplayer requirements.

Do not allow players to enter incomplete geometry.

## 181. Network Performance

Profile:

- Bandwidth.
- Network update frequency.
- Object count.
- Movement synchronization.
- Creature state synchronization.
- Physical item synchronization.
- Voice communication.
- Boss encounters.

Do not continuously synchronize unnecessary individual skeletal bones or decorative static objects.

## 182. Long-Session Stability

Test extended gameplay sessions.

Evaluate:

- Memory growth.
- Orphaned network objects.
- Stale audio sources.
- Undestroyed projectiles.
- Persistent hazards.
- Repeated scene transitions.
- Repeated dungeon generation.
- Save integrity.
- Runtime exceptions.

Correct discovered defects.

---

# PART AG — USER INTERFACE AND ACCESSIBILITY

## 183. Unified Interface Art Direction

Review the entire interface.

Establish a consistent medieval fantasy design language across:

- Main menu.
- Camp.
- Ready-up.
- Destination selection.
- Inventory.
- Equipment.
- Skills & Magic.
- Character statistics.
- Crafting.
- Merchants.
- Contracts.
- Reputation.
- Character customization.
- Camp upgrades.
- Caravan upgrades.
- Expedition recap.
- Bestiary.

Use appropriate typography, iconography, spacing, and interaction feedback.

Avoid generic disconnected developer interfaces.

## 184. Destination Selection Menu

The destination selection interface should display:

- Destination artwork.
- Name.
- Description.
- Difficulty.
- Access requirements.
- Known expedition modifiers.
- Available contracts.
- General resource identity.

Do not reveal hidden boss presence or secret current layout information.

Only allow functional destinations to be selected.

## 185. Accessibility

Implement or verify appropriate:

- Rebindable controls.
- Mouse sensitivity.
- Controller sensitivity.
- Audio sliders.
- Voice volume.
- Subtitles.
- Readable font scaling.
- Color-independent combat indicators.
- Configurable motion effects.
- Configurable hit-stop.
- Visual alternatives to critical audio warnings where practical.

Preserve the user's requirement for a stable camera.

## 186. Graphics Settings

Create functional settings appropriate to the rendering pipeline.

Potential settings:

- Resolution.
- Display mode.
- Frame-rate limit.
- Vertical synchronization.
- Texture quality.
- Shadow quality.
- Render scale.
- Effects quality.
- Lighting quality.
- Appropriate anti-aliasing.

Save settings reliably.

Do not include decorative options that do not affect gameplay.

---

# PART AH — DEVELOPMENT DEBUGGING TOOLS

## 187. Biome Debugger

Provide developer-only information for:

- Active destination.
- Generation seed.
- Module count.
- Physical depth.
- Logical depth.
- Connected room graph.
- Vertical connections.
- Expansion sockets.
- Boss candidate regions.
- Generation attempts.
- Generation failures.

## 188. Hollowdeep Debugger

Provide testing controls for:

- Mineral deposits.
- Deposit quality.
- Resource depletion.
- Mining noise.
- Vibration events.
- Minecart capacity.
- Lift activation.
- Machinery power state.
- Structural instability.
- Environmental collapse.

## 189. Creature and Boss Debugger

Extend existing tools to support:

- Crystalback behavior.
- Burrower perception.
- Foundry Sentinel behavior.
- Deepcrawler traversal.
- Body-part damage.
- Iron Colossus phase selection.
- Individual boss ability testing.
- Furnace core vulnerability.
- Hazard cleanup.

## 190. Progression Debugger

Provide developer-only testing support for:

- Contract generation.
- Contract completion.
- Reputation.
- Guild rank.
- Skill acquisition.
- Ability mastery.
- Specializations.
- Equipment set bonuses.
- Camp upgrades.
- Caravan upgrades.
- Cosmetics.
- Bestiary progression.

Developer-granted progress must not corrupt production characters.

## 191. Save and Network Debugger

Provide appropriate diagnostics for:

- Save version.
- Migration results.
- Transaction identifiers.
- Player ownership.
- Reconnection.
- Persistent world state.
- Inventory synchronization.
- Reward deduplication.

Keep debugging information out of ordinary gameplay.

---

# PART AI — MANDATORY QUALITY ASSURANCE

## 192. Procedural Generation Testing

Test at least 100 distinct Hollowdeep generation seeds.

Also repeat representative Kista generation tests.

Verify:

- Meaningful layout variety.
- Functional initial entrances.
- Valid connected rooms.
- Functional vertical connections.
- Valid staircases.
- Functional ladders.
- Functional lifts.
- Valid minecart routes.
- No unintended geometry intersections.
- Accessible lower regions.
- Legitimate extraction paths.
- Correct creature placement.
- Correct mineral placement.
- Correct boss placement.

Record actual results.

Manually explore representative layouts.

Do not treat different seeds alone as proof of meaningful variation.

## 193. Overnight Expansion Testing

Test complete multi-day Hollowdeep expeditions.

Verify:

- Every legitimate overnight stay adds accessible content.
- Existing architecture remains unchanged.
- Depleted deposits remain depleted.
- Existing loot state persists.
- Defeated monsters remain defeated.
- Mechanisms preserve their state.
- Multi-day objectives remain functional.
- Boss-generation opportunities remain valid.
- Clients receive the same expanded world.

## 194. Mining Testing

Verify:

- Equipment compatibility.
- Mining animations.
- Mining timing.
- Mineral extraction.
- Resource ownership.
- Deposit depletion.
- Noise generation.
- Vibration generation.
- Simultaneous mining.
- Carrying-weight integration.
- Overnight persistence.

## 195. Creature Testing

Test all four new creature families.

Verify:

- Unique behavior.
- Navigation.
- Perception.
- Creature-specific movement.
- Attack telegraphs.
- Legitimate damage.
- Perfect guarding.
- Dodging.
- Posture.
- Hyperarmor.
- Weak points.
- Limb or armor breaking.
- Status interactions.
- Death.
- Carving.
- Physical rewards.
- Multiplayer synchronization.

## 196. Boss Testing

Test every Iron Colossus ability individually.

Verify:

- Encounter activation.
- Phase I.
- Breakable armor.
- Phase transition.
- Phase II.
- Exposed furnace core.
- Projectile collision.
- Environmental hazards.
- Knockback.
- Defensive responses.
- Recovery opportunities.
- Death.
- Reward ownership.

Confirm that Phase II is substantially different from Phase I.

Repeat relevant Sovereign regression tests.

## 197. Contract Testing

Verify:

- Contract generation.
- Destination eligibility.
- Objective tracking.
- Cooperative participation.
- Reward issuance.
- Duplicate prevention.
- Campaign integration.
- Persistence.
- Save and reload.

## 198. Mastery and Skill Testing

Test every new ability.

Verify:

- Appropriate equipment requirements.
- Resource costs.
- Cooldowns.
- Targeting.
- Collision.
- Animations.
- Status effects.
- Damage.
- Healing.
- Mastery eligibility.
- Specialization effects.
- Multiplayer synchronization.

Prevent mastery grinding through invalid actions.

## 199. Character Customization Testing

Manually inspect:

- Base character.
- Hairstyles.
- Facial options.
- Skin tones.
- Armor.
- Clothing.
- Cloaks.
- Gloves.
- Equipment combinations.
- First-person appearance.
- Third-person appearance.
- Remote player appearance.

Verify correct anatomy and equipment attachment.

## 200. Camp and Caravan Testing

Verify:

- Upgrade purchases.
- Resource consumption.
- Physical appearance changes.
- Functional benefits.
- Storage ownership.
- Upgrade persistence.
- Shared ownership policies.
- Multiplayer consistency.
- Save migration.

## 201. Multiplayer Testing

Test at least two actual connected instances where supported.

Test four players where practical.

Include:

- Hosting.
- Joining.
- Reconnection.
- Voice communication.
- Pings.
- Gestures.
- Trading.
- Shared storage.
- Destination selection.
- Mining.
- Minecarts.
- Moving lifts.
- Monster encounters.
- Boss encounters.
- Contracts.
- Progression.
- Extraction.

Use simulated network latency where supported.

Document actual local and internet testing separately.

## 202. Manual Animation Review

Inspect major animations:

- At normal speed.
- At half speed.
- At quarter speed.
- Frame by frame.

Review from:

- Front.
- Rear.
- Both sides.
- Three-quarter perspective.
- First-person perspective.
- Remote multiplayer perspective.

Create contact sheets for:

- Mining.
- Creature locomotion.
- Creature attacks.
- Iron Colossus attacks.
- Boss phase transition.
- New magical abilities.
- Major character interactions.

Correct discovered visual defects.

---

# PART AJ — COMPLETE PHASE X ACCEPTANCE SCENARIO

## 203. Integrated Cooperative Campaign

The following experience must be possible through legitimate gameplay.

1. Players connect at the persistent camp.
2. They inspect their existing characters.
3. They customize appearance and equipment.
4. They select classless abilities and specializations.
5. They inspect available guild contracts.
6. They accept a Hollowdeep resource or hunting contract.
7. They prepare mining equipment.
8. They prepare lighting and medical supplies.
9. They inspect known expedition modifiers.
10. They select an accessible difficulty.
11. They ready up.
12. The same randomized Hollowdeep Mines generates for every player.
13. They enter the Abandoned Works.
14. They discover mineral deposits.
15. They mine resources using actual animated equipment.
16. Mining creates legitimate noise and vibration.
17. A Burrower investigates the disturbance.
18. Players coordinate through proximity voice and pings.
19. They fight the creature using established advanced combat.
20. They load valuable minerals into a minecart.
21. They descend through legitimate vertical connections.
22. They enter the Crystal Hollows.
23. They encounter a Crystalback.
24. They break its crystalline armor.
25. They recover appropriate physical materials.
26. They discover ancient industrial machinery.
27. They restore an eligible mechanism.
28. They return to the caravan.
29. They deposit heavy resources.
30. They choose to stay overnight.
31. Hollowdeep generates additional connected areas.
32. Previously explored sections remain intact.
33. Previously depleted deposits remain depleted.
34. The party discovers the Buried Foundry.
35. They encounter Foundry Sentinels and Deepcrawlers.
36. A valid optional boss opportunity becomes available.
37. Environmental machinery signals the boss-associated region.
38. The party discovers the Eternal Foundry.
39. The Iron Colossus activates.
40. Players fight its first mechanical phase.
41. Players break appropriate armor regions.
42. The boss enters its cinematic phase transition.
43. The exposed furnace produces new supernatural and thermal abilities.
44. Players defeat the boss or legitimately fail the encounter.
45. Victorious players recover physical boss rewards.
46. The party extracts with its remaining resources.
47. The expedition recap records actual accomplishments.
48. Players return to the guild.
49. They complete valid contracts.
50. They earn legitimate reputation.
51. They receive eligible campaign progression.
52. They craft equipment from Hollowdeep materials.
53. They unlock or specialize appropriate abilities.
54. They invest in a camp or caravan improvement.
55. They inspect newly discovered bestiary entries.
56. They prepare for another expedition.

Every step must use actual integrated gameplay systems.

Rare and optional events may be forced through developer-only testing tools to validate their functionality.

Production gameplay must preserve legitimate probabilities.

---

# PART AK — DEVELOPMENT MILESTONES

## 204. Required Implementation Order

### Milestone 1

Audit Phase VIII+ and Phase IX.

Resolve critical blockers and establish a working standalone vertical slice.

### Milestone 2

Extend the multi-biome destination architecture.

### Milestone 3

Create Hollowdeep architectural modules and environmental assets.

### Milestone 4

Implement and validate randomized three-dimensional Hollowdeep generation.

### Milestone 5

Implement functional ladders, lifts, and vertical connections.

### Milestone 6

Implement persistent overnight expansion.

### Milestone 7

Implement mining, minerals, deposit persistence, and vibration events.

### Milestone 8

Implement minecart transportation and cargo ownership.

### Milestone 9

Implement machinery, structural instability, and environmental puzzles.

### Milestone 10

Create and integrate Crystalback.

### Milestone 11

Create and integrate the Burrower.

### Milestone 12

Create and integrate Foundry Sentinel.

### Milestone 13

Create and integrate Deepcrawler.

### Milestone 14

Create the Eternal Foundry and Iron Colossus.

### Milestone 15

Complete Phase I, breakable armor, and encounter behavior.

### Milestone 16

Complete the cinematic transition and distinct Phase II ability library.

### Milestone 17

Implement expedition modifiers.

### Milestone 18

Implement the guild contract board and contracts.

### Milestone 19

Implement reputation and guild ranks.

### Milestone 20

Expand the classless ability disciplines.

### Milestone 21

Implement ability mastery and specialization.

### Milestone 22

Implement equipment sets and build synergies.

### Milestone 23

Implement character customization.

### Milestone 24

Implement persistent camp upgrades.

### Milestone 25

Implement caravan upgrades and expedition logistics.

### Milestone 26

Implement optional multi-day expedition objectives.

### Milestone 27

Implement rare boss variants after standard bosses are validated.

### Milestone 28

Implement multiplayer pings, gestures, emotes, trading, and reconnection improvements.

### Milestone 29

Implement expedition recaps, bestiary, and discovery archives.

### Milestone 30

Implement difficulty tiers and long-term progression opportunities.

### Milestone 31

Complete save migration and persistence validation.

### Milestone 32

Complete audio, animation, lighting, and interface refinement.

### Milestone 33

Complete multiplayer integration and performance optimization.

### Milestone 34

Produce standalone development builds.

### Milestone 35

Perform complete solo and cooperative campaign testing.

### Milestone 36

Correct discovered defects and repeat affected tests.

### Milestone 37

Produce final documentation and implementation evidence.

## 205. Checkpoint Discipline

After every milestone:

- Inspect implementation.
- Compile.
- Resolve errors.
- Perform automated tests.
- Manually inspect relevant assets.
- Enter Play Mode.
- Validate actual gameplay.
- Perform relevant multiplayer testing.
- Correct discovered defects.
- Update persistent documentation.
- Establish a development checkpoint.

Do not create numerous unfinished systems simultaneously.

Prioritize completed, integrated functionality.

## 206. Autonomous Error Recovery

When an operation fails:

- Read the actual error.
- Inspect relevant architecture.
- Identify likely root causes.
- Change the implementation approach.
- Retry appropriately.

Do not repeatedly execute the same failed operation.

If an MCP connection becomes unavailable:

- Inspect existing connection instructions.
- Attempt non-destructive recovery.
- Reestablish the bridge where supported.
- Continue independent tasks when possible.
- Record genuine limitations.

Do not fabricate successful graphical inspection.

---

# PART AL — FINAL DELIVERABLES

## 207. World Expansion Deliverables

Provide:

- Reusable multi-biome architecture.
- Fully playable Hollowdeep Mines.
- Four distinct Hollowdeep depth regions.
- Organic modular architectural library.
- Functional staircases.
- Functional ladders.
- Functional lifts.
- Three-dimensional generation.
- Persistent overnight expansion.
- Biome-specific acoustics.
- Biome-specific lighting.
- Future destination design definitions.

## 208. Hollowdeep Gameplay Deliverables

Provide:

- Functional mining.
- Mining equipment.
- Mineral deposits.
- Mineral quality.
- Resource depletion.
- Physical mineral resources.
- Vibration perception.
- Minecarts.
- Cargo transportation.
- Structural instability.
- Ancient machinery.
- Industrial puzzles.

## 209. Creature and Boss Deliverables

Provide:

- Crystalback.
- Burrower.
- Foundry Sentinel.
- Deepcrawler.
- Original models.
- Creature-specific rigs.
- Authored animations.
- Distinct AI.
- Appropriate weak points.
- Body-part breaking.
- Physical carving rewards.
- The Iron Colossus.
- Eternal Foundry.
- Cinematic boss introduction.
- Complete Phase I.
- Cinematic phase transition.
- Complete Phase II.
- Appropriate boss variants.
- Physical boss rewards.

## 210. RPG Deliverables

Provide:

- Expedition modifiers.
- Guild contract board.
- Contract generation.
- Contract tracking.
- Guild reputation.
- F through S ranks.
- Advanced ability disciplines.
- Ability mastery.
- Ability specialization.
- Equipment sets.
- Conditional equipment synergies.
- Character customization.
- Cosmetics.
- Equipment dyes.
- Camp upgrades.
- Caravan upgrades.
- Multi-day objectives.
- Difficulty tiers.
- Endgame opportunities.

## 211. Cooperative Deliverables

Provide:

- Contextual pings.
- Gestures.
- Emotes.
- Improved party management.
- Reconnection.
- Shared storage.
- Item trading.
- Player inspection.
- Session settings.
- Expedition recaps.
- Bestiary.
- Artifact archive.

## 212. Production Deliverables

Provide:

- Reliable save migration.
- Persistent progression.
- Improved UI consistency.
- Functional accessibility settings.
- Functional graphics settings.
- Performance profiling.
- Network profiling.
- Long-session stability testing.
- Standalone development builds.
- Complete integration testing.

## 213. Documentation Deliverables

Provide:

- Updated implementation tracker.
- Created and modified file inventory.
- Asset manifest.
- Biome architecture documentation.
- Hollowdeep generation report.
- Mineral and resource documentation.
- Creature behavior documentation.
- Boss ability documentation.
- Contract documentation.
- Reputation configuration.
- Mastery configuration.
- Equipment set documentation.
- Camp upgrade documentation.
- Caravan upgrade documentation.
- Save migration report.
- Performance report.
- Multiplayer validation results.
- Animation contact sheets.
- Environment screenshots.
- Gameplay recordings where supported.
- Known limitations.
- Genuine unresolved blockers.

---

# PART AM — NON-NEGOTIABLE RESTRICTIONS

Do not regress Phase VIII+ or Phase IX functionality.

Do not expand content on top of critical unresolved architectural defects.

Do not create multiple incompatible combat systems.

Do not create multiple incompatible networking systems.

Do not create multiple incompatible progression systems.

Do not create duplicate inventories.

Do not create an entirely separate procedural generator for every biome without architectural necessity.

Do not make Hollowdeep a recolored Kista.

Do not generate flat square rooms as the primary dungeon architecture.

Do not generate descending stairs that lead nowhere.

Do not generate ladders or lifts that terminate in inaccessible geometry.

Do not regenerate the entire dungeon after sleeping.

Do not reset depleted mineral deposits during ordinary expedition persistence.

Do not allow mining or crafting duplication.

Do not allow minecart cargo duplication.

Do not create omniscient creatures.

Do not allow Deepcrawlers to arbitrarily travel through solid geometry.

Do not create unfair unavoidable structural collapses.

Do not randomly invalidate every extraction route.

Do not create the Iron Colossus as an enlarged existing ordinary monster.

Do not create a second boss phase that merely increases damage and attack speed.

Do not introduce forced cinematic camera movement.

Do not introduce camera shake.

Do not create stiff or robotic animations.

Do not regress the established rounded character anatomy.

Do not reintroduce excessively thin fingers.

Do not conceal poor hand anatomy using gloves.

Do not create weapons that differ only in models and statistics.

Do not permanently restrict abilities by starting preset.

Do not permit mastery grinding through meaningless repeated actions.

Do not allow infinite damage multiplier stacking.

Do not allow infinite stamina or mana restoration loops.

Do not make every higher-rarity item automatically superior.

Do not make difficulty exclusively depend on enemy health inflation.

Do not undermine the guild quota system.

Do not create unnecessary currencies.

Do not allow repeated contract reward claims.

Do not allow repeated reputation reward claims.

Do not duplicate campaign progression.

Do not erase existing character progression during save migration.

Do not silently delete legitimate equipment.

Do not expose unimplemented future destinations as playable content.

Do not replace actual models with concept images.

Do not use excessively muffled sound effects.

Do not apply global reverb as a substitute for source-region acoustics.

Do not record or permanently store player voice conversations for gameplay detection.

Do not purchase assets or external services without authorization.

Do not copy proprietary assets.

Do not falsely claim successful manual testing.

Do not falsely claim internet multiplayer validation.

Do not fabricate performance measurements.

Do not declare the project complete merely because it compiles.

---

# PART AN — MANDATORY TRIPLE-PASS VALIDATION

## Pass One — Technical Functionality

Validate:

- Gameplay architecture.
- Procedural generation.
- Navigation.
- Mining.
- Physics.
- AI.
- Boss encounters.
- Contracts.
- Reputation.
- Mastery.
- Transactions.
- Persistence.
- Networking.
- Performance.

## Pass Two — Artistic and Presentation Quality

Manually inspect:

- Hollowdeep environments.
- Creature models.
- Creature anatomy.
- Boss models.
- Boss animation.
- Player animations.
- Character customization.
- Equipment clipping.
- Hand anatomy.
- Lighting.
- Visual effects.
- Sound clarity.
- Environmental acoustics.
- Interface presentation.

## Pass Three — Integrated Gameplay Experience

Play complete solo and cooperative campaigns.

Evaluate:

- Combat satisfaction.
- Biome identity.
- Exploration variety.
- Resource extraction.
- Monster intelligence.
- Environmental danger.
- Boss fairness.
- Character customization.
- Ability specialization.
- Long-term progression.
- Guild motivation.
- Camp development.
- Caravan logistics.
- Extraction tension.
- Replayability.
- Multiplayer reliability.

Correct discovered issues after every pass.

Repeat relevant tests after corrections.

Do not mark requirements validated without actual evidence.

---

# ULTIMATE OBJECTIVE

Transform DUNGEON from a cooperative extraction game centered around one dungeon into a growing fantasy world with meaningful long-term progression.

The Ruins of Kista must remain a polished, recognizable destination.

The Hollowdeep Mines must become a genuinely distinct second biome with its own architecture, creatures, resources, environmental mechanics, and cinematic boss.

Players should develop individual identities through classless builds, equipment combinations, ability mastery, cosmetics, accomplishments, and guild reputation.

The camp should feel like home.

The caravan should feel like a valuable temporary sanctuary.

The dungeon should feel dangerous.

Rare discoveries should feel meaningful.

Boss victories should feel earned.

Long-term progression should create anticipation for future expeditions without removing the fear of losing valuable equipment and resources.

Every implemented system must contribute to a coherent, memorable, replayable gameplay experience.

Phase VIII+ established the mechanics.

Phase IX established the personality.

Phase X establishes the world and the reasons players continue returning to it.

Begin with repository inspection, dependency discovery, Phase IX verification, save architecture inspection, and creation of the persistent Phase X implementation tracker.

Proceed through the defined milestones without stopping at the planning stage.
</pasted_content id="efe7">
