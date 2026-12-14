

<pasted_content id="daff">
# DUNGEON — PHASE IX
## The Living Dungeon, Cooperative Survival, Advanced Monster Intelligence, Environmental Interaction, Emergent Encounters, and Equipment Expansion

---

# PART A — AGENT RESPONSIBILITIES

## 1. Primary Assignment

Act as the autonomous lead developer and creative director of DUNGEON, assuming the responsibilities of an experienced multidisciplinary game development studio.

Your responsibilities include:

- Lead Game Design.
- Unity Gameplay Engineering.
- Artificial Intelligence Engineering.
- Multiplayer Networking.
- Procedural Generation.
- Environment Art.
- Character and Creature Modeling.
- Technical Animation.
- Combat Design.
- RPG Systems Design.
- Technical Audio.
- Lighting and Visual Effects.
- User Interface Design.
- Performance Optimization.
- Quality Assurance.

You are responsible for implementing the entirety of Phase IX into the existing DUNGEON project.

Do not merely provide implementation suggestions, architectural recommendations, disconnected scripts, or development plans.

Implement actual functional systems and integrate them into the game.

## 2. Claude Code Development Instructions

Before beginning development:

- Read the complete specification.
- Inspect the existing repository.
- Read CLAUDE.md and applicable project instruction files.
- Discover all available skills, MCP servers, development tools, and integrations.
- Inspect existing Unity and Blender connections.
- Review previous development specifications where available.
- Inspect current Git status.
- Preserve existing user modifications.
- Establish appropriate version-control checkpoints.
- Create a persistent Phase IX implementation tracker.

Use available specialized agents or subagents where supported.

Delegate independent responsibilities appropriately, but maintain consistent architectural ownership.

Do not allow multiple agents to modify the same core gameplay files without coordination.

Use actual Unity and Blender graphical interfaces through available MCP tools where supported.

For modeling, rigging, animation, environment construction, and visual refinement, use direct graphical interaction and manual visual inspection.

Do not substitute simplistic procedural geometry or bone-rotation scripts for professionally authored assets and animations.

Automated scripts may supplement development, testing, and repetitive operations, but must not replace necessary artistic judgment.

## 3. Persistent Development Tracking

Create and maintain:

- PHASE_IX_PLAN.md
- PHASE_IX_PROGRESS.md
- PHASE_IX_TEST_RESULTS.md
- PHASE_IX_KNOWN_ISSUES.md
- PHASE_IX_ASSET_MANIFEST.md

Use existing documentation conventions if equivalent files already exist.

Track every requirement as:

- Not started.
- In progress.
- Implemented.
- Awaiting validation.
- Validated.
- Blocked.

Never mark a requirement as validated unless the relevant test was actually performed.

Update these documents after each completed milestone.

If context compaction occurs, use the persistent documentation to resume development without forgetting previous decisions.

Do not stop after completing only the easiest requirements.

Continue through the implementation milestones until the acceptance criteria are satisfied or a genuine technical blocker prevents further progress.

---

# PART B — CREATIVE VISION

## 4. Phase IX Philosophy

Phase VIII+ establishes what players can do.

Phase IX establishes how the world responds.

DUNGEON must evolve beyond a collection of procedural rooms containing monsters waiting for combat.

The dungeon should feel like a dangerous living ecosystem that exists independently of the players.

Monsters should:

- Roam.
- Hunt.
- Investigate.
- Stalk.
- Retreat.
- Protect territory.
- Compete over resources.
- React to environmental changes.
- Interact with other monsters.
- Remember recent events.

Players should experience unpredictable situations generated naturally by interacting gameplay systems.

The game should create memorable stories without requiring every encounter to be manually scripted.

## 5. Creative References

Study the following games as design references:

### Lethal Company

- Proximity communication.
- Cooperative extraction.
- Environmental fear.
- Uncertainty.
- Party separation.
- Greed.
- Emergent multiplayer storytelling.

### Monster Hunter

- Creature ecosystems.
- Monster interactions.
- Territorial behavior.
- Limb breaking.
- Carving.
- Equipment crafting.
- Weapon identity.

### Alien: Isolation

- Stalking enemies.
- Investigative behavior.
- Last-known player locations.
- Suspense.
- Limited enemy knowledge.

### Left 4 Dead

- Encounter pacing.
- AI directors.
- Cooperative incapacitation.
- Teammate rescue.
- Alternating tension and relief.

### Dark and Darker

- Fantasy extraction.
- Handheld lighting.
- Equipment risk.
- Physical loot.
- Dungeon interaction.

### Dark Souls and Elden Ring

- Environmental storytelling.
- Secret passages.
- Traps.
- Rare equipment.
- Ancient mechanisms.
- Status effects.

### Divinity: Original Sin 2 and Baldur's Gate 3

- Elemental interactions.
- Environmental combat.
- Status-effect combinations.
- Cooperative abilities.

### Sifu, Sekiro, For Honor, and Monster Hunter

- Expressive combat.
- Weapon-specific movesets.
- Posture mechanics.
- Defensive timing.
- Physical impact.

These references are for design study.

Do not copy proprietary models, animations, code, sounds, interfaces, creatures, or level layouts.

---

# PART C — PHASE VIII+ VERIFICATION

## 6. Existing Project Audit

Before implementing new features, verify the actual functionality of Phase VIII+.

Inspect:

- Solo gameplay.
- Multiplayer host-and-join.
- Camp ready-up.
- Knight, Mage, and Priest presets.
- Classless ability acquisition.
- Inventory and equipment.
- Character statistics.
- Campaign rewards.
- Guild economy.
- Skill Shards.
- Mana.
- Stamina.
- Player posture.
- Enemy posture.
- Perfect guarding.
- Perfect dodges.
- Directional combat.
- Contextual attacks.
- Attack clashes.
- Charged attacks.
- Attack morphing.
- Feints.
- Hyperarmor.
- Weak points.
- Localized hit-stop.
- Weapon durability.
- Character hand anatomy.
- Expressive animations.
- Stable camera.
- Monster carving.
- Carrying weight.
- Physical loot.
- Randomized dungeon generation.
- Functional ascending and descending staircases.
- Persistent overnight expansion.
- Depth-dependent boss generation.
- Orange, red, and blue flame rules.
- The Last Sovereign of Kista.
- Both Sovereign combat phases.
- Source-region environmental acoustics.

Determine which systems are complete, incomplete, defective, or missing.

Do not assume previous requirements were implemented successfully.

Resolve critical dependencies before expanding related systems.

## 7. Existing Gameplay Preservation

Preserve all working features.

Do not regress:

- First-person gameplay.
- Third-person testing.
- Remote multiplayer animations.
- Full-body attack coordination.
- Omnidirectional movement.
- Corrected fuller fingers.
- Sword orientation.
- Camera independence.
- Low-height enemy combat.
- Existing character progression.
- Inventory transactions.
- Physical loot.
- Procedural persistence.
- Boss mechanics.
- Environmental audio clarity.

---

# PART D — ADVANCED MONSTER PERCEPTION

## 8. Shared Monster Perception Architecture

Create a reusable perception framework for existing and future monsters.

Suggested responsibilities:

- CreaturePerception.
- VisionSensor.
- HearingSensor.
- StimulusManager.
- CreatureMemory.
- ThreatAssessment.
- InvestigationController.
- CreatureBehaviorController.

Reuse equivalent existing systems.

Avoid creating separate incompatible perception implementations for every monster.

## 9. Monster Vision

Implement configurable creature vision.

Evaluate:

- Field of view.
- Viewing distance.
- Peripheral vision.
- Line of sight.
- Physical obstruction.
- Environmental brightness.
- Player movement.
- Player crouching.
- Creature-specific awareness.
- Recent hostile activity.

Do not allow enemies to see through walls, ceilings, floors, or closed doors.

Monsters should react to actual observable information.

Allow creature-specific visual capabilities.

A Hollow Hound may rely more heavily on hearing.

A Dungeon Scavenger may rely primarily on ordinary vision.

A Grave Brute may have limited awareness outside its territory.

## 10. Monster Hearing

Implement a gameplay noise-event system.

Noise-producing actions should generate spatial stimuli.

Suggested initial normalized noise values:

| Action | Noise |
|---|---:|
| Standing still | 0 |
| Crouch walking | 5 |
| Walking | 15 |
| Whispering | 20 |
| Ordinary conversation | 35 |
| Sprinting | 45 |
| Dropping heavy loot | 55 |
| Shouting | 70 |
| Melee combat | 75 |
| Large magical impact | 90 |

These are gameplay tuning values, not decibel measurements.

Noise events should contain:

- Source position.
- Source entity.
- Noise category.
- Intensity.
- Duration.
- Originating acoustic region.
- Relevant environmental information.

Account for:

- Distance.
- Walls.
- Closed doors.
- Connected corridors.
- Staircases.
- Different elevations.
- Creature hearing sensitivity.

Monsters must not hear every sound equally.

Do not confuse audible game audio volume with AI perception strength.

## 11. Creature Memory

Monsters must maintain limited memory.

Track appropriate:

- Last seen player location.
- Last heard sound location.
- Time since contact.
- Recent attack direction.
- Recent hostile entity.
- Investigation target.
- Known territorial boundaries.

If a player disappears behind a wall, a monster should investigate the last known location.

Do not continuously give monsters the player's exact current coordinates.

Allow memory to decay.

Monsters may eventually abandon unsuccessful searches.

## 12. Investigation Behavior

When a monster detects suspicious activity without confirming a target, it should investigate.

Possible behavior:

- Turn toward a sound.
- Pause and listen.
- Move toward the last known source.
- Inspect nearby hiding locations.
- Search connected rooms.
- Become increasingly alert.
- Return to ordinary behavior after an unsuccessful search.

Use appropriate creature-specific animations and audio.

Do not make every sound trigger immediate combat.

---

# PART E — ADVANCED CREATURE INTELLIGENCE

## 13. Creature Behavioral Architecture

Support appropriate states including:

- Idle.
- Resting.
- Roaming.
- Patrolling.
- Scavenging.
- Investigating.
- Searching.
- Stalking.
- Ambushing.
- Hunting.
- Pursuing.
- Fighting.
- Fleeing.
- Recovering.
- Protecting territory.
- Interacting with other creatures.
- Returning to a den.

Not every monster requires every state.

Use behavior trees, hierarchical state machines, utility AI, or another suitable architecture.

Select an approach compatible with the existing project.

## 14. Dungeon Scavenger

Transform the Dungeon Scavenger into an opportunistic creature.

Required behavior:

- Searches rooms for unattended valuables.
- Collects eligible physical items.
- Carries stolen objects.
- Hides behind architectural cover.
- Attempts to ambush distracted adventurers.
- Calls nearby Scavengers for assistance.
- Retreats when seriously injured.
- Searches for alternate approaches.
- Returns to a den or hiding area.

Create appropriate animations for:

- Searching.
- Crouched movement.
- Object pickup.
- Carrying objects.
- Alert reactions.
- Calling for assistance.
- Fleeing.
- Ambushing.
- Returning to idle behavior.

Stolen player items must remain recoverable through legitimate gameplay.

Do not permanently delete items merely because a Scavenger collected them.

## 15. Hollow Hound

The Hollow Hound should become a dangerous stalking predator.

Required behavior:

- Investigates footsteps.
- Investigates player voices.
- Tracks recent player locations.
- Stalks targets without immediately attacking.
- Circles defensive players.
- Retreats into nearby darkness.
- Uses alternative accessible routes.
- Coordinates with nearby Hounds.
- Performs appropriate pack attacks.
- Searches after losing visual contact.

Create animations for:

- Listening.
- Sniffing.
- Low stalking.
- Slow cautious movement.
- Alert posture.
- Growling.
- Circling.
- Lunging.
- Retreating.
- Pack coordination signals.

Preserve believable quadrupedal anatomy.

Do not force humanoid animation or defensive behavior onto the Hound.

Preserve legitimate low-height hit detection.

## 16. Grave Brute

The Grave Brute should behave like a powerful territorial creature.

Required behavior:

- Claims appropriate large chambers.
- Roams between compatible rooms.
- Investigates loud disturbances.
- Reacts to intruders.
- Protects territorial boundaries.
- Pursues players into previously explored areas.
- Attacks smaller hostile monsters where appropriate.
- Returns to its territory after unsuccessful pursuit.

Its presence should be communicated through:

- Heavy distant footsteps.
- Distinct vocalizations.
- Environmental impact sounds.
- Large silhouettes.
- Appropriate evidence of previous activity.

Do not spawn a Brute in areas it cannot physically navigate.

## 17. Creature Factions and Relationships

Create configurable creature relationship data.

Support relationships such as:

- Allied.
- Neutral.
- Territorial.
- Hostile.
- Predator.
- Prey.

Potential interactions:

- Scavengers assist other Scavengers.
- Hounds coordinate hunts.
- Grave Brutes attack smaller invading creatures.
- Monsters compete over unattended loot or territory.

Creature-versus-creature combat must use the existing authoritative damage architecture.

If a monster is killed by another creature, preserve its corpse and valid carving opportunities.

Do not generate duplicated loot.

## 18. Dynamic Creature Migration

Allow creatures to move between compatible regions.

Migration may occur:

- During ordinary roaming.
- Following suspicious sounds.
- After combat.
- During overnight expansion.
- Following environmental events.
- When territorial relationships change.

Previously explored rooms should not remain permanently safe simply because players visited them earlier.

However, defeated monsters must remain defeated.

Migration must move legitimate living creatures or explicitly generate new creatures through approved encounter rules.

Do not secretly respawn defeated enemies.

---

# PART F — PROXIMITY VOICE CHAT

## 19. Voice Communication Architecture

Implement functional multiplayer proximity voice chat.

Inspect the existing networking framework and available voice packages.

Evaluate appropriate supported solutions.

Do not introduce multiple competing voice frameworks.

Do not purchase services without authorization.

Support:

- Positional voice playback.
- Push-to-talk.
- Optional voice activation.
- Microphone selection.
- Input sensitivity.
- Output volume.
- Individual player mute.
- Master voice mute.
- Voice transmission indicators.
- Appropriate connection handling.

If credentials or external service configuration are required, implement everything possible and document the remaining configuration steps.

Do not falsely claim internet voice communication was tested if it was not.

## 20. Spatial Voice Communication

Voice audio should originate from the speaking character's actual world position.

Account for:

- Distance.
- Direction.
- Vertical elevation.
- Walls.
- Doors.
- Connected corridors.
- Environmental acoustics.

A teammate speaking directly beside the listener should sound clear.

A teammate speaking from another chamber should sound appropriately distant and obstructed.

A teammate speaking from a lower floor should sound as though they are below the listener.

Do not apply excessive muffling or artificial reverb.

Preserve voice intelligibility at legitimate nearby distances.

## 21. Source-Region Voice Acoustics

Integrate voice playback with the established acoustic region system.

A player speaking inside a large cavern should produce appropriate cavern reflections.

A player speaking inside a small corridor should have shorter reflections.

Do not determine every voice effect exclusively from the listener's current room.

Keep direct voice audio and reflected audio appropriately separated.

## 22. Voice-Based Monster Detection

Allow speaking to generate configurable gameplay noise stimuli.

Quiet speech should generally generate less noise than shouting.

Use amplitude-based or appropriate voice activity information.

Do not require speech transcription or semantic analysis.

Do not record or permanently store player conversations for monster detection.

Provide clear settings and disclosure explaining whether microphone activity influences enemy behavior.

Ensure muting another player's playback does not automatically alter that player's legitimate gameplay noise for the world.

Use authoritative validation and reasonable limits.

Do not allow fabricated client-side microphone intensity to become an unrestricted gameplay exploit.

## 23. Dead and Incapacitated Player Communication

Define configurable voice rules for:

- Living players.
- Incapacitated players.
- Dead players.
- Spectating players.
- Extracted players.

Suggested default:

Living players use ordinary proximity voice.

Incapacitated players may communicate with nearby teammates.

Dead spectators may communicate with other spectators but cannot provide unrestricted information to surviving players.

Provide configurable options for less restrictive cooperative play.

Do not unintentionally reveal hidden information through spectator voice channels.

---

# PART G — DARKNESS AND FUNCTIONAL LIGHTING

## 24. Lighting Gameplay Philosophy

Darkness must become an actual gameplay mechanic.

Players should sometimes enter areas that require personal illumination.

Do not make every room permanently and uniformly illuminated.

Preserve visual readability for necessary gameplay.

Darkness should create uncertainty rather than hide unfair attacks.

## 25. Handheld Torch

Create functional medieval torches.

Required:

- Editable Blender model.
- Game-ready mesh.
- Inventory icon.
- Equipment definition.
- Hand attachment.
- Flame particles.
- Emissive material.
- Dynamic illumination.
- Appropriate sound.
- Holding animation.
- Equip and unequip animations.

Torches should occupy an appropriate hand.

Account for weapon and shield compatibility.

## 26. Lantern

Create a functional handheld lantern.

The lantern should provide:

- Reliable illumination.
- Distinct visual identity.
- Appropriate carrying weight.
- Physical pickup and drop behavior.
- Belt or equipment attachment where supported.
- Appropriate lighting.

Players should be able to place or drop a lantern to illuminate a combat area.

Dropped lanterns must remain actual world objects.

They should persist according to existing dungeon item rules.

## 27. Magical Illumination

Expand the universal ability library.

Create:

### Mage's Light

Produces a temporary magical light source.

Possible implementation:

An illuminating orb follows the caster or remains at a chosen location.

### Divine Light

Produces a warm divine illumination effect.

May provide limited deterrence against explicitly eligible darkness-sensitive creatures.

### Glowstone

A physical throwable consumable that provides temporary illumination.

Create actual models, particles, icons, item definitions, casting animations, and audio.

These abilities and items must remain classless.

Any eligible character may acquire and use them.

## 28. Light and Equipment Tradeoffs

Lighting should influence preparation decisions.

A player carrying a torch may be unable to use a two-handed weapon.

A player carrying a lantern may sacrifice offhand defensive equipment.

A magical light may consume mana or an ability slot.

Do not force a permanent traditional class composition.

Every character should have multiple viable lighting options.

## 29. Creature Reactions to Light

Add configurable creature-specific light behavior.

Potential responses:

- Avoidance of bright areas.
- Greater confidence in darkness.
- Investigation of newly appearing light.
- Reduced stalking effectiveness when illuminated.
- No response for creatures unaffected by light.

Do not make every monster afraid of torches.

Do not allow ordinary lighting equipment to permanently neutralize all monsters.

## 30. Light Source Duration

Prepare configurable fuel and duration mechanics.

Initially avoid excessively tedious fuel consumption.

Evaluate:

- Unlimited ordinary torches during testing.
- Long-duration lantern fuel.
- Temporary consumable lights.
- Mana-based magical illumination.

Only enable meaningful fuel limitations when gameplay testing demonstrates that they improve preparation and extraction tension.

## 31. Preserve Kista's Environmental Flame Language

Maintain:

- Orange flames in ordinary outer ruins.
- Red flames in deeper Crimson Halls.
- Blue flames in legitimate boss-associated regions.

Player-created magical blue illumination must be visually distinguishable from boss-associated architectural flames.

Do not confuse ordinary magical lighting with the established boss discovery signal.

---

# PART H — DYNAMIC DUNGEON EVENTS

## 32. Dynamic Event Framework

Create a reusable dungeon event architecture.

Suggested responsibilities:

- DungeonEventDefinition.
- DungeonEventDirector.
- DungeonEventInstance.
- EventEligibilityEvaluator.
- EventPersistenceState.

Events should define:

- Eligibility requirements.
- Compatible biome.
- Required depth.
- Required architectural modules.
- Threat requirements.
- Probability or selection weight.
- Cooldown.
- Maximum occurrences.
- Duration.
- Gameplay consequences.
- Persistence rules.
- Multiplayer synchronization.
- Recovery conditions.

Do not hardcode all events directly into the dungeon generator.

## 33. The Blackout

An eligible dungeon region temporarily loses ordinary architectural illumination.

Players must rely on personal light sources.

Implement:

- Torch extinguishing.
- Appropriate environmental sound.
- Gradual or immediate configurable darkness.
- Creature response.
- Restoration or relighting rules.

Do not permanently disable essential navigation.

Preserve special boss-associated lighting rules.

The event must not create false boss signals.

## 34. The Forgotten Passage

A previously sealed architectural boundary opens.

The revealed area may contain:

- Rare treasure.
- A Skill Shard.
- An ancient shrine.
- A forgotten chamber.
- An alternate route.

Use prevalidated hidden modules or safely generated connected architecture.

Do not generate geometry intersecting existing rooms.

Persist opened passages for the active expedition.

## 35. The Hunt

A dangerous roaming creature becomes active.

The creature should:

- Investigate noises.
- Traverse connected rooms.
- Search for players.
- Use its actual navigation capabilities.
- Follow appropriate creature-specific behavior.

Warn players through environmental cues rather than an obligatory global notification.

Do not spawn the creature directly in a player's immediate view or on top of them.

## 36. The Collapse

A nonessential route becomes obstructed.

Use appropriate:

- Rubble models.
- Environmental particles.
- Audio.
- Collision changes.
- Navigation updates.

Before committing the event, verify that a valid extraction route remains available.

Do not permanently trap players through random generation.

Do not collapse geometry through active player positions.

## 37. The Awakening

A dormant shrine or ancient mechanism becomes active.

Potential outcomes:

- Temporary blessing.
- Rare treasure.
- Skill Shard discovery.
- Optional dangerous encounter.
- Temporary curse.
- Environmental transformation.

Communicate meaningful interaction choices.

Do not make every shrine a random unavoidable punishment.

## 38. Additional Dynamic Events

Prepare and implement appropriate variations for:

- Monster migration.
- Distant bells.
- Monster territorial conflict.
- Cursed treasure.
- Rare wandering merchants.
- Dormant creature awakening.
- Unexpected treasure discoveries.
- Environmental disturbances.

Prioritize fully functional events over numerous shallow prototypes.

## 39. Event Fairness

Events must never:

- Make extraction permanently impossible.
- Spawn unavoidable lethal damage.
- Delete valuable items without legitimate gameplay interaction.
- Duplicate boss rewards.
- Reset previously completed encounters.
- Corrupt persistent dungeon state.
- Create different world geometry for different multiplayer clients.

Validate events before committing their gameplay consequences.

---

# PART I — EXPEDITION THREAT DIRECTOR

## 40. Living Dungeon Director

Create a reusable threat and encounter pacing system.

The director should evaluate:

- Expedition day.
- Dungeon depth.
- Time spent exploring.
- Recent combat.
- Recent noise.
- Party separation.
- Active monster population.
- Player health distribution where appropriate.
- Recent high-intensity encounters.
- Existing dynamic events.
- Available encounter locations.

The director should influence encounter opportunities without directly cheating.

## 41. Threat Calculation

Use a configurable threat score.

An illustrative starting calculation:

Threat = Depth contribution + Expedition day contribution + Time contribution + Recent noise contribution.

Clamp the resulting threat to a valid range.

Do not treat the proposed calculation as final balancing.

Use curves, weighted contributions, and decay where appropriate.

The director should not simply increase threat forever without relief.

## 42. Encounter Pacing

Support periods of:

- Ordinary exploration.
- Uneasiness.
- Increased creature activity.
- Hunting pressure.
- Intense encounters.
- Recovery and relief.

After significant combat, provide opportunities for players to regroup.

Avoid constant nonstop encounters.

Fear should originate partly from uncertainty about when the next encounter will occur.

## 43. Legitimate Threat Responses

Possible responses:

- Increased roaming activity.
- More frequent investigation.
- Eligible creature migration.
- Additional approved encounters.
- Increased event eligibility.
- More dangerous deep-region activity.

Do not increase damage, health, or movement speed arbitrarily while an existing monster is fighting unless that behavior is an explicitly authored mechanic.

Do not spawn enemies merely because a player is looking away.

Use legitimate spawn locations and environmental constraints.

## 44. Overnight Escalation

Each additional expedition day should increase potential danger.

Integrate with persistent overnight dungeon expansion.

Later days may introduce:

- Deeper accessible regions.
- Greater roaming activity.
- More dangerous creature combinations.
- Rare monster variants.
- Additional treasure opportunities.
- Greater boss eligibility.
- Rare dynamic events.

Preserve existing architecture and defeated enemy state.

Reward players for taking additional risks without guaranteeing that staying overnight is always optimal.

---

# PART J — COOPERATIVE SURVIVAL

## 45. Incapacitation

Introduce an incapacitated state before ordinary multiplayer death.

When an eligible player reaches zero health:

- Interrupt incompatible actions.
- Disable ordinary attacks.
- Enter an incapacitation animation.
- Display appropriate teammate indicators.
- Begin a configurable survival timer.
- Allow limited interaction and communication.

Suggested initial survival timer:

60 seconds.

Make this configurable.

Some explicitly communicated severe encounter outcomes may bypass incapacitation if consistent with the game's finalized death rules.

Preserve solo viability.

Do not leave solo players trapped indefinitely in an incapacitated state.

## 46. Incapacitated Movement

Allow limited crawling where appropriate.

Create:

- Downed idle animation.
- Crawling animation.
- Directional crawling.
- Injured breathing.
- Requests for assistance.
- Death transition.
- Revival transition.

Crawling must respect collision.

Do not permit ordinary attacks or unlimited movement.

The camera must remain stable.

## 47. Teammate Revival

Living teammates should be able to revive eligible incapacitated players.

Revival may require:

- Appropriate interaction distance.
- A short committed interaction duration.
- Medical supplies or an eligible ability.
- Sufficient resources.
- Safe interruption rules.

Suggested initial revival interaction:

Approximately 5 seconds.

Make revival interruptible by legitimate combat events.

Prevent duplicate revival transactions.

Restore a configurable portion of health.

Do not automatically restore every resource to maximum.

## 48. Priest and Divine Support

Integrate:

- Healing Light.
- Stabilization.
- Divine Barrier.
- Mass Heal.
- Resurrection.

Add a new universal ability where appropriate:

### Stabilize

Temporarily pauses or extends an incapacitated player's survival timer.

### Resurrection

May restore an eligible defeated teammate only according to configured death rules.

Use meaningful costs, cooldowns, restrictions, and cast animations.

Do not allow infinite revival loops.

These abilities must not be permanently restricted to the Priest preset.

## 49. Dragging Teammates

Implement the ability to drag an incapacitated teammate.

Dragging should:

- Occupy appropriate hands.
- Reduce movement speed.
- Limit combat actions.
- Respect carrying capacity.
- Preserve collision.
- Allow the rescuer to release the teammate.

Create synchronized paired animations.

Do not teleport the injured player behind the rescuer.

Validate stairs, slopes, doors, and narrow corridors.

## 50. Carrying Teammates

Implement a shoulder-carry or suitable full-body rescue mechanic.

Create authored animations for:

- Approaching an incapacitated teammate.
- Lifting the teammate.
- Carrying idle.
- Carrying walking.
- Carrying turning.
- Carefully lowering the teammate.
- Dropping the teammate when interrupted.

The carried character must appear naturally positioned.

Do not allow arms, legs, or bodies to intersect excessively.

Use appropriate IK and attachment constraints.

## 51. Rescue Weight

Carrying another player should meaningfully affect mobility.

Account for:

- Rescuer carrying capacity.
- Existing carried equipment.
- Injured player's body-weight approximation.
- Injured player's carried items where appropriate.
- Existing movement penalties.

Use a manageable gameplay approximation.

Do not automatically make every rescue impossible because realistic combined body weight exceeds ordinary inventory capacity.

Create configurable rescue-specific movement penalties.

## 52. Rescue and Extraction

Players should be able to extract with eligible injured teammates.

Successfully rescued players should receive appropriate recovery at the caravan or camp.

Define legitimate reward eligibility and progression consequences.

Do not duplicate a player's equipment when carrying or extracting them.

## 53. Death and Spectating

When a player legitimately dies:

- Resolve equipment and loot consequences.
- Preserve permanent learned abilities and attributes according to established rules.
- Spawn or preserve recoverable equipment where appropriate.
- Disable ordinary gameplay control.
- Enter an appropriate spectator mode.

Allow spectating surviving teammates.

Do not reveal unexplored rooms through unrestricted spectator movement by default.

## 54. Multiplayer Rescue Ownership

The host must validate:

- Incapacitation state.
- Revival eligibility.
- Carry ownership.
- Drag ownership.
- Survival timer.
- Medical item consumption.
- Ability costs.
- Extraction.
- Death.

Prevent two players from simultaneously claiming incompatible rescue interactions.

---

# PART K — ENVIRONMENTAL INTERACTIONS

## 55. Shared Environmental Interaction Framework

Create reusable interaction definitions.

Support:

- Doors.
- Gates.
- Levers.
- Pressure plates.
- Treasure chests.
- Keys.
- Hidden passages.
- Shrines.
- Bridges.
- Movable objects.
- Ancient mechanisms.

Use the existing interaction system.

Do not create incompatible input frameworks for every object.

Each interaction should support:

- Valid range.
- Interaction duration.
- Required item or skill.
- Animation.
- Audio.
- Visual feedback.
- State persistence.
- Multiplayer authority.

## 56. Doors and Gates

Create functional architectural doors and gates.

Support:

- Opening.
- Closing.
- Locking.
- Unlocking.
- Appropriate collision changes.
- Navigation changes.
- Acoustic obstruction.

Monsters should react appropriately to doors.

Some creatures may open eligible doors.

Others may investigate or search for alternate routes.

Do not allow every monster to pass through closed doors.

## 57. Pressure Plates and Traps

Create original fantasy dungeon traps.

Possible types:

- Pressure-activated mechanisms.
- Falling architectural hazards.
- Magical rune traps.
- Swinging obstacles.
- Timed environmental hazards.

Every trap must have:

- A discoverable or readable warning.
- Legitimate activation conditions.
- Appropriate animation.
- Sound effects.
- Collision.
- Configurable damage.
- Reset or persistence rules.

Do not create unavoidable random damage.

Allow observant players to identify and avoid traps.

## 58. Levers and Mechanisms

Implement mechanisms that can:

- Open gates.
- Lower bridges.
- Activate lifts.
- Reveal shortcuts.
- Disable traps.
- Open treasure chambers.

Ensure generated mechanisms connect to valid targets.

Do not generate a locked mandatory route with an inaccessible required lever.

## 59. Secret Passages

Create discoverable hidden architectural areas.

Potential discovery methods:

- Interacting with suspicious walls.
- Finding ancient keys.
- Activating concealed mechanisms.
- Solving optional environmental puzzles.
- Discovering unusual architectural details.

Secret chambers may contain:

- Rare artifacts.
- Skill Shards.
- Crafting materials.
- Lore.
- Rare equipment.
- Optional encounters.

Reward curiosity and observation.

Do not make secret discovery depend entirely on random invisible interaction prompts.

## 60. Cooperative Puzzles

Create optional cooperative mechanisms.

Examples:

- One player holds a gate open while another crosses.
- Multiple switches activate a treasure chamber.
- One player operates a bridge while another explores.
- Players coordinate ancient rune mechanisms.

Provide viable solo alternatives where appropriate.

Do not make mandatory campaign progression impossible for solo players.

## 61. Shrines

Create ancient interactable shrines.

Potential effects:

- Temporary blessings.
- Resource recovery.
- Rare loot.
- Temporary curses.
- Optional challenges.
- Skill discoveries.

Provide readable interaction descriptions or environmental clues.

Use configurable probability and risk.

---

# PART L — STATUS EFFECTS AND ELEMENTAL COMBAT

## 62. Shared Status Effect Architecture

Create a reusable data-driven status system.

Each status definition should support:

- Unique identifier.
- Display name.
- Duration.
- Intensity.
- Stack rules.
- Tick interval.
- Damage or healing.
- Attribute modifiers.
- Movement modifiers.
- Stamina modifiers.
- Mana modifiers.
- Posture modifiers.
- Resistance.
- Immunity.
- Removal rules.
- Visual effects.
- Audio.
- Interface presentation.

Prevent conflicting permanent modifiers and duplicate application.

## 63. Required Status Effects

Implement:

### Burning

Applies configurable damage over time.

### Frostbite

Reduces appropriate movement and stamina recovery.

### Shocked

Increases configured posture vulnerability.

### Poisoned

Applies persistent health damage.

### Bleeding

Applies physical damage over time.

### Cursed

Temporarily reduces configured attributes or resources.

### Silenced

Temporarily prevents eligible magical abilities.

### Weakened

Reduces damage output.

### Fortified

Increases appropriate defensive resistance.

### Blessed

Provides configurable beneficial modifiers.

### Regeneration

Gradually restores health.

### Haste

Temporarily improves appropriate movement characteristics.

Create distinct icons and readable feedback.

Do not make multiple status effects visually indistinguishable.

## 64. Environmental Conditions

Support relevant environmental conditions such as:

- Wet.
- Oiled.
- Chilled.
- Electrified.
- Burning surfaces.
- Magical corruption.

Environmental conditions should have clearly defined gameplay consequences.

Do not unnecessarily simulate every environmental detail.

Prioritize understandable interactions.

## 65. Elemental Reactions

Implement initial interactions:

### Wet + Lightning

Increases configured shock buildup.

### Frostbite + Heavy Impact

Applies additional posture damage where eligible.

### Oil + Fire

Creates an appropriate ignition interaction.

### Curse + Purification

Removes eligible curse effects.

Support additional reactions through data definitions.

Prevent uncontrolled chain reactions and infinite recursive status events.

## 66. Cooperative Ability Combinations

Allow players to intentionally combine abilities.

Examples:

- One player slows a monster with frost.
- Another uses a warhammer to apply enhanced posture damage.
- A Mage creates a Gravity Well.
- A Knight uses an appropriate area attack.
- A Priest removes a dangerous curse.

All combinations must remain available to hybrid classless characters.

Do not impose artificial starting-preset restrictions.

## 67. Resistance and Immunity

Create creature-specific resistances.

Examples:

- Armored creatures may resist certain physical effects.
- Spectral creatures may respond differently to poison or bleeding.
- Certain monsters may resist their own elemental affinity.

Avoid making all bosses immune to every status effect.

Use reduced buildup, shortened duration, or partial resistance where appropriate.

Provide readable feedback.

---

# PART M — NEW WEAPON FAMILIES

## 68. Weapon Expansion Scope

Create the following complete weapon families:

- Greatsword.
- Spear.
- Warhammer.
- Dual daggers.
- Battleaxe.
- Longbow.

Use the established classless equipment architecture.

Every weapon family must have a distinctive gameplay identity.

Do not simply change the model and damage values of an existing sword.

## 69. Greatsword

Primary identity:

Heavy commitment and sweeping attacks.

Required:

- Two-handed grip.
- Distinct idle stance.
- Light combinations.
- Heavy combinations.
- Charged attacks.
- Running attacks.
- Crouched attacks.
- Sliding attacks where appropriate.
- Aerial attacks.
- Defensive poses.
- Perfect guard reactions.
- Feints.
- Morphs.
- Ripostes.
- Appropriate clash strength.

The weapon must communicate substantial physical weight.

Use full-body animations.

## 70. Spear

Primary identity:

Reach and spacing.

Required:

- Thrust combinations.
- Directional thrusts.
- Advancing attacks.
- Retreating attacks.
- Sweeping attacks where appropriate.
- Charged thrust.
- Appropriate guarding.
- Evasive counters.
- Ripostes.

Use correct long-weapon collision.

Do not permit spear attacks through walls simply because of weapon length.

## 71. Warhammer

Primary identity:

Posture destruction and committed impact.

Required:

- Heavy swings.
- Overhead strikes.
- Charged impacts.
- Appropriate short combinations.
- Momentum-based rush attacks.
- Significant posture pressure.
- Meaningful recovery.
- Distinct impact audio.

Do not make the warhammer universally superior to every weapon.

## 72. Dual Daggers

Primary identity:

Speed, mobility, and evasive combat.

Required:

- Independent left and right weapon handling.
- Rapid combinations.
- Directional attacks.
- Evasive strikes.
- Perfect-dodge counters.
- Feints.
- Morphs.
- Ripostes.
- Appropriate defensive limitations.

Create believable paired hand animations.

Do not duplicate damage through both weapon colliders unless the attack is explicitly defined as a multi-hit action.

## 73. Battleaxe

Primary identity:

Powerful committed physical strikes.

Required:

- Sweeping combinations.
- Heavy overhead attacks.
- Charged attacks.
- Momentum attacks.
- Distinct posture damage.
- Appropriate environmental collision.
- Meaningful recovery.
- Distinct guard and clash properties.

The weapon must feel different from both a greatsword and a warhammer.

## 74. Longbow

Primary identity:

Physical ranged combat.

Required:

- Editable bow model.
- Arrow models.
- Bowstring animation.
- Drawing animation.
- Release animation.
- Charge progression.
- Projectile simulation.
- Ammunition management.
- Appropriate reload or nocking.
- Damage scaling.
- Movement restrictions while drawing.
- Multiplayer synchronization.

Arrows must use legitimate projectile collision.

Do not create invisible hitscan damage if the visible projectile behaves differently.

Use appropriate ranged combat balancing.

Do not make ordinary ranged combat eliminate all danger from melee enemies.

## 75. Weapon Asset Quality

Every new weapon must include:

- Editable Blender source.
- Game-ready mesh.
- Materials.
- Correct proportions.
- Collision where needed.
- Inventory icon.
- World pickup.
- Equipment attachment.
- Correct hand gripping.
- Weapon-specific animations.
- Appropriate sound effects.
- Appropriate statistics.
- Weight.
- Durability.
- Crafting or acquisition information.

Manually inspect every weapon in first person, third person, and remote multiplayer presentation.

---

# PART N — RARE EQUIPMENT AND UNIQUE PROPERTIES

## 76. Equipment Identity

Rare equipment should provide interesting properties rather than only larger damage numbers.

Examples:

- Increased posture damage after perfect guards.
- Reduced stamina cost following perfect dodges.
- Improved healing after successful defensive actions.
- Increased damage against specific creature types.
- Enhanced magical status buildup.
- Reduced movement noise.
- Improved carrying efficiency.
- Conditional light generation.

Use data-driven equipment modifiers.

Do not create separate hardcoded scripts for every individual item when a reusable modifier architecture is appropriate.

## 77. Equipment Rarity

Support configurable rarity categories.

Possible initial categories:

- Common.
- Uncommon.
- Rare.
- Epic.
- Legendary.
- Unique.

Rarity should reflect meaningful item identity.

Do not make every higher-rarity item automatically superior in every circumstance.

Preserve interesting tradeoffs.

## 78. Enchantments

Create a configurable enchantment system.

Support:

- Physical modifiers.
- Elemental modifiers.
- Posture modifiers.
- Resource modifiers.
- Defensive triggers.
- Conditional combat effects.
- Exploration utility.

Prevent excessive stacking and recursive triggered effects.

Use clear item descriptions.

---

# PART O — MONSTER VARIANTS

## 79. Creature Variant Architecture

Create reusable creature variants.

Variants should differ through meaningful:

- Visual characteristics.
- Materials.
- Armor.
- Behavior.
- Attacks.
- Resistances.
- Loot.
- Weak points.
- Encounter roles.

Do not rely exclusively on increased health or changed colors.

## 80. Armored Scavenger

Create a Scavenger equipped with appropriate improvised armor.

Characteristics:

- Greater defensive capabilities.
- Different weak points.
- Improved guard behavior.
- Distinct equipment drops.

## 81. Scavenger Trickster

Characteristics:

- More evasive movement.
- Feints.
- Opportunistic attacks.
- More frequent retreating behavior.
- Distinct ambush tactics.

## 82. Alpha Hollow Hound

Characteristics:

- Larger recognizable silhouette.
- Pack coordination.
- Distinct vocal signals.
- More advanced hunting behavior.
- Greater territorial importance.

## 83. Shadow Hound

Characteristics:

- Greater stalking capability.
- Preference for darkness.
- Distinct appearance.
- Appropriate light sensitivity.
- Unpredictable retreating behavior.

Do not make it completely invisible without readable counterplay.

## 84. Ancient Grave Brute

Characteristics:

- Distinct aged appearance.
- Greater attack commitment.
- Increased selected hyperarmor.
- Additional area attacks.
- Appropriate valuable materials.

## 85. Cursed Grave Brute

Characteristics:

- Visible magical corruption.
- Curse-inflicting attacks.
- Appropriate elemental resistance.
- Distinct audio.
- Unique carving materials.

Variants should spawn through appropriate depth, event, and expedition-day rules.

---

# PART P — THE MIMIC

## 86. New Creature

Create an entirely original Mimic creature.

The Mimic disguises itself as a treasure chest.

Its gameplay purpose is to exploit player curiosity and greed.

Create:

- Editable Blender model.
- Treasure chest disguise.
- Creature transformation.
- Anatomically coherent rig.
- Appropriate materials.
- Animation library.
- Creature AI.
- Health.
- Posture.
- Weak points.
- Audio.
- Physical loot.
- Carving materials.

The model must match DUNGEON's stylized dark fantasy aesthetic.

## 87. Mimic Disguise

While disguised, the Mimic should appear similar to legitimate treasure containers.

However, attentive players should have opportunities to identify it.

Potential warning signs:

- Subtle breathing.
- Small irregular movements.
- Unusual creaking.
- Distinctive markings.
- Brief movement when approached.
- Inconsistent chest details.

Do not make every warning obvious.

Do not make Mimics completely undetectable.

## 88. Mimic Activation

The Mimic may activate through:

- Attempted chest
</pasted_content id="daff">
