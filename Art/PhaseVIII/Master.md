# DUNGEON — PHASE VIII+
## Advanced Dynamic Combat, Cinematic Boss Encounters, Three-Dimensional Procedural Generation, Classless RPG Progression, Magic, and Cooperative Expedition Preparation

# PART A — AGENT RESPONSIBILITIES AND PROJECT VISION

## 1. Agent Role

Act as an experienced multidisciplinary game development team consisting of:

- Creative Director.
- Lead Game Designer.
- Senior Combat Designer.
- Senior Unity Gameplay Engineer.
- Multiplayer Network Engineer.
- Procedural Generation Engineer.
- Senior Environment Artist.
- Senior Character Artist.
- Creature Artist.
- Technical Animator.
- Character Rigging Specialist.
- RPG Systems Designer.
- Technical Sound Designer.
- Visual Effects Artist.
- User Interface Designer.
- Quality Assurance Engineer.

Your responsibility is to fundamentally expand DUNGEON into a cooperative fantasy extraction action RPG featuring expressive skill-based combat, randomized vertical dungeons, cinematic boss encounters, meaningful character progression, customizable abilities, and genuine risk-versus-reward exploration.

Use all relevant installed skills, Unity tools, Blender tools, MCP connections, available graphical interfaces, development resources, and existing project architecture.

Take direct control of Blender and Unity where supported.

Create actual game-ready models, authored animations, materials, prefabs, gameplay systems, menus, sound effects, visual effects, and functional implementations.

Do not simply produce technical documentation, disconnected scripts, rendered concepts, or recommendations.

Manually inspect, playtest, correct, and validate the actual implementation.

## 2. Core Game Identity

DUNGEON is a first-person cooperative fantasy extraction roguelite centered around:

- Dangerous dungeon expeditions.
- Skill-based melee and magical combat.
- Monster hunting.
- Monster carving.
- Physical loot collection.
- Inventory and carrying-weight management.
- Guild quotas.
- Equipment acquisition.
- Skill discovery.
- Character progression.
- Persistent dungeon exploration across multiple expedition days.
- Decisions concerning extraction and continued exploration.

Players should feel capable but never completely safe.

The game must reward combat mastery while preserving the fear, uncertainty, greed, and cooperative tension associated with dangerous expeditions.

## 3. Creative References

Study the following games and media as design references.

### Sekiro: Shadows Die Twice

- Perfectly timed guarding.
- Enemy posture.
- Player posture.
- Deflections.
- Weapon clashes.
- Counterattacks.
- Posture-breaking opportunities.
- Cinematic boss encounters.

### Sifu

- Expressive full-body martial arts.
- Contextual attacks.
- Evasive movements.
- Perfect dodges.
- Fluid combinations.
- Natural defensive transitions.

### For Honor

- Directional attacks.
- Directional guarding.
- Attack morphing.
- Feints.
- Attack commitment.
- Weapon-specific fighting styles.

### Mordhau and Chivalry 2

- First-person melee combat.
- Physical weapon trajectories.
- Directional attacks.
- Weapon clashes.
- Momentum and spacing.
- Environmental weapon collision.

### Elden Ring

- Charged attacks.
- Contextual attacks.
- Weapon-specific movesets.
- Magic and abilities.
- Character statistics.
- Distinct boss phases.
- Equipment customization.

### Monster Hunter

- Physical weapon weight.
- Monster weak points.
- Creature-specific reactions.
- Monster carving.
- Hyperarmor.
- Powerful attack animations.

### Lethal Company

- Cooperative preparation.
- Destination selection.
- Randomized expeditions.
- Uncertainty.
- Risk-versus-reward decisions.
- Extraction tension.

### Dark Souls

- Interconnected vertical architecture.
- Meaningful staircases.
- Medieval dark fantasy environments.
- Environmental storytelling.
- Recognizable landmarks.
- Atmospheric boss approaches.

### Sword Art Online

- Magnificent boss chambers.
- Boss discovery.
- Monumental architecture.
- Dramatic boss entrances.
- Coordinated party combat.

Study the Illfang encounter from Season 1, Episode 2, as a reference for the scale and significance of discovering a boss chamber.

Do not directly copy proprietary models, code, animations, sounds, interfaces, or level layouts.

DUNGEON must establish its own original identity.

## 4. Existing Project Audit

Before modifying major systems, inspect:

- Unity version.
- Rendering pipeline.
- Installed packages.
- Existing networking architecture.
- Player character mesh and rig.
- Hand geometry and finger rigging.
- Player movement.
- Omnidirectional locomotion.
- Motion matching or equivalent system.
- Combat.
- Existing attacks.
- Animation controllers.
- Equipment.
- Inventory.
- Stamina.
- Health.
- Enemy posture.
- Blocking.
- Parrying.
- Enemy AI.
- Damage resolution.
- Monster carving.
- Physical loot.
- Carrying weight.
- Guild economy.
- Character upgrades.
- Camp.
- Caravan.
- Expedition progression.
- The Ruins of Kista.
- Procedural generation.
- Existing boss systems.
- Environmental acoustics.
- Multiplayer synchronization.

Determine what is fully implemented, partially implemented, defective, or missing.

Do not assume that previous development requests were successfully completed.

Create version-control checkpoints or appropriate backups.

Extend existing working systems instead of creating incompatible replacements.

---

# PART B — ADVANCED COMBAT ARCHITECTURE

## 5. Complete Combat Expansion

Implement or complete all of the following:

- Directional attack selection.
- Sprinting rush attacks.
- Jumping attacks.
- Sliding attacks.
- Crouching attacks.
- Backpedaling attacks.
- Strafing attacks.
- Directional blocking.
- Guard-based perfect parries.
- Directional dodging.
- Perfect dodges.
- Evasive attacks.
- Feints.
- Attack morphing.
- Attack cancellations.
- Attack clashes.
- Charged attacks.
- Ripostes.
- Executions.
- Actual momentum-based damage.
- Weapon-specific advanced movesets.
- Attack-specific stamina costs.
- Player posture.
- Enemy posture.
- Enemy hyperarmor.
- Monster weak points.
- Localized hit-stop.
- Weapon durability.
- Contextual combo transitions.
- Multiplayer synchronization.

These must be functional gameplay mechanics rather than animations without corresponding systems.

Weapon durability must be configurable and capable of being disabled if playtesting demonstrates that it introduces unnecessary frustration.

## 6. Shared Combat Framework

Use a unified data-driven combat architecture.

Suggested responsibilities include:

- CombatController.
- CombatStateMachine.
- AttackDefinition.
- WeaponMovesetDefinition.
- ContextualAttackResolver.
- DirectionalAttackResolver.
- DirectionalGuardController.
- CombatMomentumController.
- AttackCancellationController.
- AttackClashResolver.
- AttackChargeController.
- DodgeController.
- StaminaController.
- PostureController.
- HyperarmorController.
- WeakPointController.
- RiposteController.
- ExecutionController.
- DurabilityController.
- CombatFeedbackController.

These are suggested responsibilities rather than mandatory component names.

Reuse existing equivalent systems.

Avoid multiple independent scripts competing for movement, animation, damage, or combat authority.

## 7. Data-Driven Attack Definitions

Every attack should support appropriate configurable properties:

- Unique attack identifier.
- Weapon family.
- Attack direction.
- Contextual movement state.
- Animation clip.
- Base health damage.
- Base posture damage.
- Stamina cost.
- Charge configuration.
- Startup duration.
- Active damage windows.
- Recovery duration.
- Combo continuation windows.
- Input buffering windows.
- Feint window.
- Morph window.
- Cancellation rules.
- Clash eligibility.
- Clash strength.
- Hyperarmor strength.
- Minimum movement velocity.
- Momentum scaling.
- Movement allowance.
- Maximum displacement.
- Rotation allowance.
- Vertical aim allowance.
- Hit detection configuration.
- Attack reach.
- Knockback.
- Stagger.
- Guard eligibility.
- Parry eligibility.
- Environmental collision.
- Weak-point modifiers.
- Durability consumption.
- Hit-stop configuration.
- Audio feedback.
- Visual feedback.
- Multiplayer synchronization requirements.

Use ScriptableObjects or the existing equivalent architecture.

Do not hardcode every attack into a single combat script.

## 8. Combat State Management

Support clearly defined states for:

- Neutral.
- Combat ready.
- Attack charging.
- Attack startup.
- Attack active.
- Attack recovery.
- Combo transition.
- Guarding.
- Perfect guard.
- Guard break.
- Dodging.
- Perfect dodge.
- Evasive recovery.
- Feinting.
- Attack morphing.
- Attack clash.
- Riposte available.
- Riposte active.
- Execution available.
- Execution active.
- Casting.
- Cast recovery.
- Staggered.
- Posture broken.
- Exhausted.
- Dead.

Define explicit transition and interruption rules.

Death and other terminal states must cancel incompatible gameplay actions.

Prevent stale hitboxes, delayed damage, duplicate resource consumption, and conflicting animation states.

---

# PART C — DIRECTIONAL AND CONTEXTUAL ATTACKS

## 9. Directional Attack Selection

Implement intentional directional melee attacks.

Support appropriate:

- Left horizontal attacks.
- Right horizontal attacks.
- Upper diagonal attacks.
- Lower diagonal attacks.
- Overhead attacks.
- Thrusts.
- Low attacks.

Available directions must depend on the equipped weapon.

Directional selection must change the actual authored animation and physical attack trajectory.

Evaluate configurable mouse gestures, movement input, directional modifiers, and gamepad input.

Do not force camera rotation to select an attack direction.

Capture the selected direction when the attack commits.

Use input dead zones, thresholds, and hysteresis to prevent unintended direction changes.

Provide an optional minimal directional combat indicator.

## 10. Contextual Attack Resolution

The same attack input must produce different actions depending on:

- Active equipment.
- Actual movement velocity.
- Movement direction.
- Grounded state.
- Sprinting.
- Crouching.
- Sliding.
- Airborne state.
- Recent dodge.
- Perfect guard opportunity.
- Existing combo.
- Available stamina.
- Aim direction.

Suggested attack resolution priority:

1. Explicitly requested execution.
2. Valid riposte.
3. Valid perfect-dodge counterattack.
4. Valid evasive counterattack.
5. Permitted existing combo continuation.
6. Sliding attack.
7. Airborne attack.
8. Crouched attack.
9. Sprinting attack.
10. Backpedaling attack.
11. Strafing attack.
12. Standard directional attack.

Make the priority configurable and deterministic.

Do not switch an accepted attack to another context every frame.

Holding sprint while stationary must not trigger a full-momentum rush attack.

An encumbered player must not automatically receive the same momentum benefits as a faster player.

## 11. Initial Complete Attack Library

Fully implement the unarmed and one-handed sword movesets.

| Player context | Unarmed | Sword |
|---|---|---|
| Standing attack | Boxing combinations | Standard slash combinations |
| Standing heavy | Power punch | Heavy overhead slash |
| Sprint attack | Superman punch | Running slash |
| Sprint heavy | Shoulder charge | Lunging thrust |
| Crouch attack | Rising uppercut | Low sweep |
| Crouch heavy | Rising power punch | Rising diagonal slash |
| Slide attack | Sliding kick | Sliding slash |
| Jump attack | Diving punch | Downward strike |
| Jump heavy | Committed aerial attack | Heavy aerial strike |
| Backpedal attack | Retreating jab | Retreating slash |
| Left strafe attack | Directional hook | Leftward sweep |
| Right strafe attack | Directional hook | Rightward sweep |
| Successful dodge | Evasive counterpunch | Evasive slash |
| Perfect dodge | Precision counter | Precision counter-slash |
| Perfect guard | Counterpunch | Riposte |
| Charged attack | Charged power punch | Charged heavy strike |
| Valid execution | Stylized finishing attack | Weapon-specific finishing attack |

Every attack must have its own appropriate animation, physical trajectory, timing, stamina consumption, damage, posture damage, recovery, audio, and multiplayer synchronization.

Do not simply reuse standing animations while applying additional movement.

## 12. Rush Attacks

Create expressive Superman punches, running slashes, shoulder charges, and lunging thrusts.

These attacks must transition naturally from sprinting into combat.

Inherit appropriate actual movement velocity.

Preserve believable full-body effort, supporting-foot movement, momentum, and recovery.

Shoulder charges should have dedicated shoulder or torso hit volumes.

Lunging thrusts must use actual weapon trajectories.

Do not teleport players toward enemies.

Do not apply unlimited movement acceleration.

## 13. Crouched, Sliding, and Aerial Attacks

Create dedicated low-profile and airborne animations.

Crouched attacks must respect overhead clearance.

Sliding attacks must preserve the actual sliding state and collider height.

Aerial attacks must respect gravity, collision, and landing recovery.

Prevent repeated airborne attacks from suspending the player indefinitely.

If jumping is missing, implement a minimal compatible jump and landing system.

Do not introduce an unrelated parkour system.

## 14. Directional Movement Attacks

Backpedaling and strafing attacks must support legitimate repositioning.

Use natural footwork and appropriate body rotation.

Support diagonal movement through appropriate authored variants or stable directional sector selection.

Do not blindly mirror sword animations if this changes the weapon hand or breaks weapon grip.

## 15. Combo Continuity

Contextual attacks must be capable of transitioning into appropriate standard combinations.

Examples:

- Running slash into a sword combination.
- Superman punch into a boxing combination.
- Sliding slash into crouched recovery.
- Retreating jab into guard.
- Perfect dodge into an evasive counter.
- Perfect guard into a riposte.

Avoid snapping into neutral idle between every action.

Preserve appropriate recovery and input buffering.

---

# PART D — ATTACK COMMITMENT, FEINTS, MORPHING, AND CHARGING

## 16. Attack Commitment

Create meaningful differences between quick attacks, heavy attacks, charged attacks, rushing attacks, evasive attacks, and magical abilities.

Each attack must define:

- Preparation.
- Commitment point.
- Active damage phase.
- Follow-through.
- Recovery.
- Permitted cancellation windows.

Do not allow players to repeatedly skip recovery and execute only damaging animation frames.

Combat should remain responsive without allowing unrestricted action cancellation.

## 17. Feints

Implement deliberate attack feinting.

Players should be able to:

- Begin an attack.
- Display a believable anticipation pose.
- Cancel before commitment.
- Return to guard.
- Select another direction.
- Begin another legitimate attack.

Suggested input: Q, provided it does not conflict with existing controls.

Feinting must consume appropriate stamina.

Cancelled attacks must never produce delayed damage.

Create authored feint recovery animations rather than snapping into idle.

Eligible enemies should react to observable preparation movements.

Do not make enemies automatically fall for every feint.

## 18. Attack Morphing

Implement attack morphing as a separate mechanic from ordinary feints.

Attack morphing allows a developing attack to transition directly into a different compatible attack before its commitment point.

Examples:

- Horizontal slash into thrust.
- Thrust into diagonal slash.
- Overhead preparation into low sweep.
- Jab preparation into hook.
- Heavy punch preparation into another supported strike.

Each attack definition must specify:

- Whether it can morph.
- Compatible destination attacks.
- Morph timing window.
- Additional stamina cost.
- Transition animation.
- Resulting attack timing.

Use natural transition poses.

Do not restart the entire combat state unnecessarily.

Prevent unlimited morph chains, repeated resource exploits, invisible damage windows, and animation snapping.

Suggested starting limit: one morph per accepted attack sequence.

## 19. Charged Attacks

Holding the appropriate heavy attack input should build a charge where supported by the weapon.

Create appropriate charge levels.

Suggested initial levels:

- Uncharged heavy attack.
- Partial charge.
- Full charge.

Use configurable charge thresholds, damage scaling, posture scaling, stamina costs, movement restrictions, and recovery.

Example starting multipliers relative to an ordinary heavy attack:

- Partial charge: 1.2 health damage and 1.25 posture damage.
- Full charge: 1.5 health damage and 1.75 posture damage.

Avoid unintended stacking with momentum and existing damage modifiers.

Create expressive preparation poses that communicate gathering physical or magical energy.

Charge progression must have readable visual and audio feedback.

Charging indefinitely must not create unlimited damage.

Define what happens when:

- The player releases the attack input.
- The player cancels.
- The player is interrupted.
- Maximum charge is reached.
- Stamina becomes insufficient.
- The equipped weapon changes.

## 20. Attack Cancellation

Create configurable cancellation categories:

- Feint.
- Morph.
- Combo continuation.
- Guard.
- Dodge.
- Movement.
- Spell interruption.
- Damage interruption.
- Equipment interruption.
- Death.

Different attacks should support different cancellation windows.

Committed heavy attacks should generally have stricter cancellation rules than quick strikes.

Prevent simultaneous incompatible states.

---

# PART E — PHYSICAL WEAPON CLASHES

## 21. Attack Clash System

Implement physical attack clashes.

When opposing active weapon trajectories legitimately intersect, evaluate whether a clash should occur.

Clashes must not be triggered merely because two characters are standing close together and attacking.

Validate:

- Both attacks are active.
- Both attacks are clash-eligible.
- Their relevant weapon or attack volumes intersect.
- Attack directions are compatible.
- Their respective clash strengths.
- Weapon characteristics.
- Momentum.
- Charge level.
- Character statistics where applicable.

## 22. Clash Outcomes

Support configurable outcomes such as:

### Equal clash

Both attacks are deflected, both characters experience brief recovery, and neither corresponding attack damages the other.

### Dominant clash

The stronger attack overwhelms the weaker attack according to configurable rules.

### Defensive deflection

An appropriate weapon or defensive action redirects the incoming attack.

### Heavy weapon interaction

A heavy committed attack may resist weaker clashes through configured clash strength or hyperarmor.

Not all attacks should be clash-compatible.

Creature bites, magical projectiles, ground shockwaves, and special attacks should have their own interaction rules.

## 23. Clash Feedback

Create:

- Authored weapon recoil animations.
- Appropriate sparks.
- Sharp material-specific collision audio.
- Brief localized hit-stop.
- Readable weapon deflection.
- Appropriate recovery transitions.

Prevent duplicate clash events caused by overlapping collision samples.

Resolve clashes authoritatively before applying incompatible damage outcomes.

The player camera must remain stable.

---

# PART F — GUARDING, PERFECT PARRIES, AND PLAYER POSTURE

## 24. Replace Dedicated Parry Input

IMPORTANT:

Replace the existing dedicated parry input with a guard-based perfect timing system.

Parrying must occur by initiating guard at the correct moment immediately before an incoming eligible attack contacts the player.

The same defensive input should produce:

- Ordinary guarding when held early.
- Perfect guard or parry when initiated at the correct moment.
- Failed defense when mistimed or otherwise invalid.

Suggested default input: Right Mouse Button.

Remove or reassign the previous dedicated parry key.

Do not retain two competing parry implementations.

## 25. Perfect Guard Timing

Suggested initial perfect guard window:

180 milliseconds.

Make the window configurable.

Measure timing against the actual authoritative incoming attack contact.

A successful perfect guard should:

- Negate eligible incoming health damage.
- Apply significant enemy posture damage.
- Interrupt or deflect the enemy attack where permitted.
- Produce a distinct parry reaction.
- Consume reduced stamina compared with an ordinary block.
- Open a brief riposte opportunity.
- Produce distinctive feedback.

Holding guard continuously must not grant permanent perfect guard protection.

Repeated guard tapping must not create uninterrupted parry windows.

Implement appropriate reactivation rules and timing validation.

## 26. Directional Guarding

Support:

- Left guard.
- Right guard.
- High guard.
- Low guard.
- Neutral frontal guard where appropriate.

Use a configurable directional input method.

Directional matching must account for actual incoming attack direction and appropriate tolerance.

Do not require mathematically perfect direction alignment.

Perfect guards may have more generous directional tolerance than ordinary blocks.

Preserve recognizable guard animations.

Unarmed guards, sword guards, shield guards, and staff guards should have distinct visual and gameplay identities.

## 27. Guard Outcomes

Resolve:

- Correct ordinary block.
- Incorrect directional block.
- Perfect guard.
- Guard break.
- Unblockable attack.
- Unparryable attack.
- Insufficient stamina.
- Invalid defensive state.

Do not treat all incoming attacks identically.

Large boss shockwaves and certain magical hazards may require dodging rather than guarding.

Use clear audiovisual warnings for attacks that cannot be blocked or parried.

## 28. Player Posture

Implement a player posture resource separate from health and stamina.

Player posture represents defensive stability.

Posture damage should accumulate when the player:

- Blocks powerful attacks.
- Repeatedly receives heavy defensive impacts.
- Suffers configured destabilizing attacks.
- Experiences other legitimate posture-damaging actions.

Perfect guarding should significantly reduce or avoid incoming posture damage according to configuration.

Ordinary guarding should remain useful but cannot provide unlimited protection.

Suggested starting configuration:

- Maximum player posture: 100.
- Recovery delay: 2 seconds.
- Recovery rate: 15 posture per second.
- Guard-break vulnerability: approximately 1 second.

These are initial balancing values.

## 29. Player Posture Break

When player posture reaches its maximum:

- Interrupt guarding.
- Play an appropriate full-body defensive stagger.
- Temporarily prevent incompatible actions.
- Create a brief vulnerability period.
- Provide distinct audio and interface feedback.
- Recover into a valid combat stance.

Do not create excessively long uncontrollable stun periods.

Prevent repeated attacks from indefinitely restarting the same posture-break state.

Keep stamina exhaustion and posture breaking related but mechanically distinct.

## 30. Enemy Posture

Preserve and improve the existing enemy posture framework.

Every enemy must maintain independent posture.

Successful perfect guards should remain one of the most effective methods of building enemy posture damage.

Heavy attacks, charged attacks, rush attacks, shield bashes, and certain magical abilities may also inflict posture damage.

When enemy posture breaks:

- Cancel incompatible hostile attacks.
- Disable active damage windows.
- Play a creature-specific full-body reaction.
- Provide a meaningful attack opportunity.
- Prevent immediate retaliation.
- Recover naturally if the enemy survives.

Do not automatically kill every posture-broken enemy.

Prevent infinite stun-locking.

Preserve the posture meter alongside enemy health.

---

# PART G — DODGING AND PERFECT DODGES

## 31. Directional Dodge System

Implement grounded evasive quicksteps.

Support:

- Forward.
- Backward.
- Left.
- Right.
- Diagonal directions.

Suggested input: Left Alt, if available.

Use controlled movement displacement through the existing movement controller.

Do not teleport players through walls, doors, enemies, or terrain.

Dodging must consume stamina.

Preserve natural foot placement, balance, and full-body movement.

## 32. Dodge Invulnerability

Evaluate a short configurable invulnerability window.

Suggested starting range:

0.10–0.16 seconds.

Dodging should primarily reward positioning and timing.

Do not grant invulnerability throughout the entire dodge and recovery.

Prevent unlimited dodge chaining.

## 33. Perfect Dodge System

Implement a distinct perfect-dodge event.

A perfect dodge should occur when a player legitimately avoids an incoming attack during a precisely timed evasive window.

Do not award a perfect dodge merely because the player pressed dodge while an enemy happened to be nearby.

Validate that:

- An actual eligible incoming attack existed.
- The player's dodge timing was appropriate.
- The attack would otherwise have threatened the player.
- The correct dodge state was active.
- The attack did not legitimately damage the player.

Suggested initial perfect-dodge window:

Approximately 120–180 milliseconds, tuned through gameplay.

## 34. Perfect Dodge Rewards

A successful perfect dodge may provide:

- A distinct audio cue.
- Subtle visual confirmation.
- A brief counterattack opportunity.
- Reduced counterattack stamina cost.
- Increased configured counterattack effectiveness.

Do not automatically perform the counterattack.

Do not slow down the entire multiplayer world.

Do not force camera movement.

## 35. Evasive Attacks

Create dedicated unarmed and weapon-specific evasive attacks.

Examples:

- Lateral slip into hook.
- Backstep into retreating slash.
- Sidestep into sword counter.
- Forward quickstep into thrust.

Ordinary evasive attacks and perfect-dodge counters must have distinguishable eligibility rules.

Prevent evasive attacks from inheriting unlimited invulnerability.

---

# PART H — RIPOSTES AND EXECUTIONS

## 36. Ripostes

After a successful perfect guard, open a configurable riposte window.

Suggested starting duration:

0.8 seconds.

Create:

- Unarmed counterpunch.
- Sword riposte.
- Appropriate shield counter where supported.
- Future weapon-specific counterattacks.

Ripostes must follow naturally from the defensive animation.

Require deliberate player input.

Do not automatically teleport players into attack range.

## 37. Execution Eligibility

Executions should be optional finishing opportunities.

Suggested ordinary-enemy requirements:

- Enemy posture is broken.
- Enemy has approximately 25–30% health remaining or less.
- Enemy supports an appropriate execution.
- Player is within legitimate range.
- Sufficient stamina exists.
- Appropriate environmental clearance exists.

Make these conditions configurable.

Use deliberate execution input.

Ordinary attacks must remain available.

## 38. Execution Presentation

Create original stylized creature-compatible execution animations.

Use appropriate paired animation alignment only where necessary.

Prevent:

- Large-distance teleportation.
- Wall clipping.
- Floor clipping.
- Invalid elevation alignment.
- Duplicate execution ownership.
- Repeated execution rewards.

Do not force camera movement.

Do not automatically grant complete execution invulnerability.

Players should consider whether committing to an execution is safe when other monsters are nearby.

Boss execution rules must be separate.

A boss must not automatically die from an ordinary posture break.

---

# PART I — MOMENTUM, STAMINA, AND COMBAT BALANCE

## 39. Actual Momentum-Based Damage

Momentum bonuses must be calculated from legitimate movement velocity rather than assigned solely because a sprint attack animation is playing.

Use a bounded calculation based on:

- Actual movement velocity.
- Movement direction.
- Attack direction.
- Directional alignment.
- Eligible attack type.
- Existing movement penalties.
- Charge configuration.
- Configured maximum bonus.

A possible starting calculation:

Relevant Speed = Validated velocity projected onto the configured attack movement direction.

Normalized Speed = Clamp01((Relevant Speed - Minimum Speed) / (Reference Speed - Minimum Speed)).

Final Damage = Configured Attack Damage × (1 + Normalized Speed × Maximum Momentum Bonus).

Validate configuration ranges and avoid division by zero.

Airborne attacks may use an appropriately bounded descending-velocity component.

Do not grant artificial bonuses from network corrections, teleportation, falling indefinitely, or running into walls.

## 40. Initial Momentum Limits

Suggested maximum bonuses:

| Attack | Health bonus | Posture bonus |
|---|---:|---:|
| Running light | 25% | 35% |
| Heavy rush | 40% | 60% |
| Sliding attack | 15% | 30% |
| Aerial attack | 25% | 40% |

Prevent excessive stacking between charge, critical, weak-point, momentum, ability, and character-stat modifiers.

Document the final damage calculation order.

## 41. Stamina

Implement or extend independent player stamina.

Suggested starting values:

- Maximum stamina: 100.
- Recovery rate: 18 per second.
- Recovery delay following demanding combat actions: 0.8 seconds.
- Recovery delay following sprinting: 1 second.
- Sprint drain: approximately 8 per second.

Ordinary walking and crouched movement should not consume stamina.

Allow stamina recovery during appropriate ordinary movement.

Do not immobilize exhausted players.

## 42. Attack-Specific Stamina Costs

Use data-driven costs.

Suggested starting values:

| Action | Stamina |
|---|---:|
| Jab | 5 |
| Cross | 7 |
| Hook | 8 |
| Uppercut | 10 |
| Heavy punch | 16 |
| Superman punch | 14 |
| Shoulder charge | 22 |
| Sliding kick | 13 |
| Diving punch | 16 |
| Standard sword slash | 9 |
| Horizontal sweep | 11 |
| Heavy overhead slash | 22 |
| Running slash | 16 |
| Lunging thrust | 24 |
| Low sweep | 11 |
| Sliding slash | 17 |
| Aerial sword strike | 20 |
| Dodge | 15 |
| Riposte | 7 |
| Execution | 20 |
| Successful perfect guard | Approximately 2 |
| Feint | 4 additional |
| Morph | Configurable additional cost |

Ordinary blocks should consume stamina according to incoming attack strength.

Charged attacks should consume appropriately greater stamina.

Apply costs exactly once per accepted action.

Do not allow negative stamina or duplicate resource transactions.

## 43. Carrying Weight Integration

Preserve the existing carrying-weight system.

Encumbrance should affect movement-dependent attacks through actual movement limitations.

Do not automatically interpret carried loot as offensive mass.

Do not introduce duplicate weight penalties.

Preserve existing character upgrades that modify movement and carrying capacity.

---

# PART J — HIT-STOP, HYPERARMOR, WEAK POINTS, AND DURABILITY

## 44. Localized Hit-Stop

Implement controlled localized hit-stop to improve perceived combat impact.

Suggested initial presentation durations:

- Light hit: 20–35 milliseconds.
- Heavy hit: 40–70 milliseconds.
- Perfect guard: 40–60 milliseconds.
- Significant clash: 40–70 milliseconds.
- Posture break: 60–90 milliseconds.

Apply hit-stop selectively.

Do not globally modify Time.timeScale during cooperative gameplay.

Preserve:

- Camera control.
- Input buffering.
- Network timing.
- Authoritative attack windows.
- Physics consistency.
- Other players' movement.

The visual presentation may briefly pause or slow appropriate animation layers, but gameplay and collision timing must remain consistent.

Make the effect configurable.

Do not conceal weak animations using excessive hit-stop.

## 45. Enemy Hyperarmor

Implement configurable attack-specific hyperarmor.

Hyperarmor should allow certain committed enemy attacks to resist ordinary stagger.

Examples:

- Grave Brute ground smash.
- Sovereign heavy sword swing.
- Certain heavily committed boss attacks.

Hyperarmor must not mean complete invulnerability.

Distinguish:

- Health damage.
- Ordinary stagger.
- Posture damage.
- Complete posture break.
- Perfect guard interruption.
- Attack-specific interruption resistance.

Use configurable armor thresholds and interruption rules.

Provide recognizable animation, sound, or visual cues.

Do not allow enemies to ignore every legitimate player response.

## 46. Monster Weak Points

Create anatomically appropriate monster weak points.

Example initial regions:

### Dungeon Scavenger

- Head.
- Torso.
- Limbs.

### Hollow Hound

- Head.
- Shoulders.
- Torso.
- Hindquarters.

### Grave Brute

- Head.
- Exposed joints.
- Torso.
- Protected body regions.

### Last Sovereign

- Helmet.
- Armored torso.
- Exposed armor gaps.
- Phase II damaged armor regions.

Weak-point definitions may modify:

- Health damage.
- Posture damage.
- Hit reactions.
- Stagger.
- Material impact effects.

Use actual anatomical hurtboxes.

Do not create oversized invisible weak points.

If one attack intersects several hurtboxes belonging to the same monster, resolve the appropriate contact without duplicating damage.

## 47. Weapon Contact Quality

Prepare configurable weapon sweet spots where appropriate.

For example, different blade regions may have different effectiveness.

Only implement this if hit detection remains readable and consistent.

The player should understand why a successful physical contact produced reduced or increased damage.

Do not overcomplicate every attack unnecessarily.

## 48. Weapon Durability

Implement a configurable equipment durability framework.

Durability should represent equipment condition rather than act as a constant annoyance.

Support:

- Maximum durability.
- Current durability.
- Condition display.
- Weapon-specific wear.
- Armor wear where applicable.
- Repair costs.
- Guild repairs.
- Broken or damaged equipment behavior.

Durability may decrease through:

- Confirmed weapon impacts.
- Heavy environmental collisions.
- Weapon clashes.
- Guarding powerful attacks with appropriate equipment.

Avoid significant durability loss from missed attacks.

Normal equipment should remain usable through a reasonable expedition.

Players must receive clear warnings before equipment becomes unusable.

Broken weapons should have an understandable fallback, such as reduced performance or automatically reverting to unarmed combat where necessary.

Never silently delete a valuable weapon merely because durability reaches zero.

Allow durability to be disabled globally through gameplay configuration.

---

# PART K — WEAPON-SPECIFIC COMBAT

## 49. Advanced Moveset Architecture

Every weapon family must be able to define its own:

- Light combinations.
- Heavy combinations.
- Directional attacks.
- Rush attacks.
- Crouched attacks.
- Sliding attacks.
- Aerial attacks.
- Charged attacks.
- Clash properties.
- Guard poses.
- Perfect guard reactions.
- Feints.
- Morphs.
- Dodges.
- Ripostes.
- Executions.
- Stamina costs.
- Momentum scaling.
- Durability.
- Equipment requirements.

## 50. Required Initial Weapon Families

Fully polish:

- Unarmed combat.
- One-handed swords.

Additionally implement functional combat and ability compatibility for the starting preset equipment:

- Shields.
- Magic staves.
- One-handed maces.
- Holy symbols or compatible divine catalysts.

These additional starting weapons must not be purely decorative.

Staves should support a basic physical fallback or appropriate basic combat behavior in addition to magic casting.

Maces should have a distinct heavier impact identity.

Shields should support guarding, perfect guarding, and Shield Bash.

## 51. Future Weapons

Prepare the shared architecture for:

- Greatswords.
- Daggers.
- Spears.
- Axes.
- Warhammers.
- Gauntlets.
- Polearms.
- Dual wielding.

Do not create numerous incomplete weapon families merely to increase content count.

---

# PART L — EXPRESSIVE ANIMATION AND CHARACTER QUALITY

## 52. Animation Art Direction

The character's attack animations have previously appeared stiff, robotic, and insufficiently expressive.

Correct these issues at the actual animation-authoring level.

Use stylized realism combining:

- Believable anatomy.
- Natural biomechanics.
- Exaggerated but coherent action poses.
- Strong silhouettes.
- Physical momentum.
- Distinctive timing.
- Natural follow-through.
- Expressive asymmetry.
- Personality.

Every attack must visibly involve the entire body where physically appropriate.

Do not animate only the arms while leaving the pelvis and legs stationary.

## 53. Traditional Animation Principles

Apply:

- Anticipation.
- Staging.
- Arcs.
- Acceleration and deceleration.
- Follow-through.
- Overlapping action.
- Secondary action.
- Timing.
- Controlled exaggeration.
- Appeal.

The character must not move like a mechanical mannequin.

Different attacks should have distinct preparation and recovery poses.

## 54. Full-Body Animation

Inspect:

- Feet.
- Ankles.
- Knees.
- Thighs.
- Pelvis.
- Abdomen.
- Spine.
- Chest.
- Clavicles.
- Shoulders.
- Arms.
- Elbows.
- Wrists.
- Hands.
- Fingers.
- Head.

Use proper weight transfer.

Maintain appropriate supporting-foot placement.

Use believable torso and pelvis counterrotation.

Ensure weapon grip and motion arcs remain coherent.

Create strong transitions between locomotion, attacks, defensive actions, magic casting, and recovery.

## 55. Manual Key-Pose Authoring

For every major animation, establish and inspect:

1. Starting stance.
2. Anticipation.
3. Maximum preparation.
4. Execution.
5. Contact.
6. Follow-through.
7. Recovery.
8. Transition into the next valid state.

Review the silhouette of every key pose.

Use Blender's animation tools and manually inspect the resulting movement.

Do not substitute simplistic procedural bone rotations for convincing authored animation.

## 56. Character Hand Corrections

Preserve and complete the previously requested hand redesign.

The fingers must no longer look excessively thin or skeletal.

Ensure:

- Fuller rounded fingers.
- Natural finger length variation.
- Appropriate palm width.
- Appropriate palm volume.
- Believable thumb placement.
- Smooth wrist transitions.
- Clean topology.
- Correct finger articulation.
- Convincing fist formation.
- Correct weapon gripping.
- Appropriate casting gestures.

Suggested starting modeling experiments:

- Increase finger thickness by approximately 25–40%.
- Increase palm fullness by approximately 10–20% if necessary.

These are not mandatory uniform scaling values.

Inspect the actual mesh before deciding.

Do not hide poor anatomy using gloves.

Do not create LEGO-like or mitten-like hands.

## 57. Camera Independence

The camera must remain independently controlled.

Do not introduce:

- Attack camera shake.
- Forced camera pitch.
- Forced camera yaw.
- Camera roll.
- Forced zoom.
- Abrupt field-of-view changes.
- Animation-induced camera jerking.

This applies to melee attacks, magic, dodges, parries, executions, boss impacts, and posture breaks.

Physical player knockback may legitimately move the camera with the character's actual world position.

However, it must not introduce artificial rotational shaking.

Preserve first-person, third-person, and remote multiplayer presentation.

---

# PART M — ACCURATE PHYSICAL COMBAT

## 58. Weapon Hit Detection

Use actual or appropriately reconstructed attack trajectories.

Support:

- Swept sword blade volumes.
- Hand and forearm volumes.
- Shoulder and torso attack volumes.
- Foot and leg attack volumes.
- Shield impact volumes.
- Staff and mace trajectories.
- Magical projectiles.
- Configured magical area effects.

Do not use one fixed chest-height damage sphere for every attack.

Damage must correspond to the visible action.

## 59. Vertical Attack Adaptation

Preserve and improve combat against low-height monsters.

The Hollow Hound must be fully fightable using ordinary appropriately aimed attacks.

Support:

- Downward attacks.
- Upward attacks.
- Low sweeps.
- Aerial strikes.
- Attacks on stairs.
- Attacks on slopes.
- Combat across elevations.
- Attacks against posture-broken monsters.

Use suitable authored attack variations, limited pose adaptation, and IK where appropriate.

Do not artificially enlarge monster hurtboxes.

Do not require players to crouch merely to hit an ordinary low-height enemy.

## 60. Environmental Collision

Combat must respect:

- Walls.
- Floors.
- Ceilings.
- Pillars.
- Doors.
- Staircases.
- Bridges.
- Balconies.
- Ledges.
- Narrow passages.

Prevent attacks through solid geometry.

Prevent rush attacks, dodges, magical movement, and executions from bypassing collision.

## 61. Damage Deduplication

Every accepted attack should have a unique runtime identifier.

Track affected targets and resolved contacts.

Prevent duplicate:

- Health damage.
- Posture damage.
- Stamina consumption.
- Mana consumption.
- Clash resolution.
- Durability consumption.
- Execution outcomes.
- Network messages.
- Impact sounds.
- Loot rewards.

---

# PART N — THE RUINS OF KISTA: RANDOMIZED GENERATION VERIFICATION

## 62. Critical Procedural Generation Audit

Verify that The Ruins of Kista is genuinely randomized when a new expedition begins.

Do not assume the current tileset generator is functioning correctly.

Inspect the actual generator, modular assets, placement logic, random seeds, saved state, navigation, and multiplayer synchronization.

A new expedition must generate a genuinely different dungeon layout.

Variation should include:

- Room selection.
- Room connectivity.
- Corridor layout.
- Rotation.
- Elevation.
- Branches.
- Junctions.
- Landmark placement.
- Enemy placement.
- Loot placement.
- Optional treasure rooms.
- Potential boss placement.

Randomizing decorations alone is insufficient.

## 63. Seed Architecture

Use a stored expedition seed.

Separate random streams where practical for:

- Initial architecture.
- Room variants.
- Enemy spawning.
- Loot.
- Boss generation.
- Overnight expansion.

Persist the accepted room graph and actual module placements.

The same seed and generation version should produce reproducible results where deterministic generation is intended.

Different new expedition seeds must produce meaningful variation.

Do not depend exclusively on sharing a random seed across multiplayer clients.

Synchronize authoritative accepted generation results where necessary.

## 64. Procedural Stress Testing

Run automated generation validation across at least 100 distinct seeds.

Record:

- Successful generation.
- Failed generation.
- Room count.
- Branch count.
- Number of vertical connections.
- Maximum physical depth.
- Maximum logical depth.
- Reachable rooms.
- Invalid connections.
- Geometry intersections.
- Boss placement attempts.
- Boss placement success.
- Generation duration.

Compare normalized room graph signatures and architectural placements to verify actual variation.

Manually inspect representative seeds.

Do not falsely claim that visual variety has been validated solely through different random seed values.

---

# PART O — THREE-DIMENSIONAL DUNGEON ARCHITECTURE

## 65. Preserve Organic Architectural Modules

The dungeon must not resemble a flat collection of square tiles.

Use:

- Curved corridors.
- Angled passages.
- Irregular rooms.
- Natural cavern geometry.
- Multi-story halls.
- Bridges.
- Balconies.
- Elevated platforms.
- Descending staircases.
- Ascending staircases.
- Slopes.
- Vertical overlooks.
- Monumental chambers.

Retain the established nature-reclaimed to medieval dark fantasy progression.

Modularity may exist internally, but visible room boundaries should remain natural.

## 66. Functional Staircases

This is a critical requirement.

Every accessible staircase must lead somewhere meaningful.

A descending staircase must connect to an actual lower:

- Hallway.
- Room.
- Junction.
- Cavern.
- Landing.
- Bridge.
- Further descending passage.

Do not generate stairs that descend into:

- Empty space.
- Solid walls.
- The underside of another room.
- Unreachable decorative platforms.
- Disconnected geometry.
- Invalid navigation.
- Unintended dead ends.

If a staircase cannot connect to a valid module, reject its placement or replace it with a valid alternative.

Intentionally sealed future expansion passages must be clearly blocked and cannot appear as broken traversable staircases.

## 67. Vertical Connection Sockets

Every staircase module must contain appropriate entry and exit sockets.

Sockets should define:

- Position.
- Rotation.
- Floor elevation.
- Opening dimensions.
- Compatible connection types.
- Creature clearance.
- Occupancy.
- Required headroom.

When a staircase descends by a particular elevation difference, its connected exit module must occupy the corresponding lower elevation.

Validate geometry in three dimensions.

Allow rooms to overlap horizontally when their actual occupied vertical spaces do not intersect.

## 68. Navigation Validation

Verify continuous walkable connections across:

- Stairs.
- Ramps.
- Bridges.
- Landings.
- Vertical room transitions.

Validate actual player movement and collision clearance.

Use appropriate navigation architecture for different monster sizes.

Do not place Grave Brutes in spaces they cannot navigate.

Hollow Hounds must be able to traverse appropriate uneven environments.

All mandatory accessible rooms must have a legitimate route back to extraction before an encounter is activated.

## 69. Depth Classification

Use both physical elevation and logical progression.

Calculate appropriate depth information from:

- Elevation relative to the entrance.
- Number of meaningful descending transitions.
- Graph distance from extraction.
- Traversal distance.
- Authored region classification.

Do not classify an isolated basement near the entrance as the deepest dungeon region merely because its world Y coordinate is low.

Deeper regions should progressively become:

- More architecturally imposing.
- Less nature-reclaimed.
- More medieval dark fantasy.
- More dangerous.
- More rewarding.

---

# PART P — PERSISTENT OVERNIGHT EXPANSION

## 70. Mandatory Overnight Expansion

Every legitimate overnight stay must extend the active dungeon.

Players must return to the same existing dungeon with additional accessible exploration content.

Do not regenerate the entire dungeon.

Do not replace previously explored rooms.

Do not merely respawn enemies and describe that as expansion.

New architectural modules must be generated and connected to the existing dungeon.

## 71. Expansion Rules

During each overnight transition:

1. Preserve the active expedition state.
2. Identify valid expansion sockets.
3. Generate additional connected sections.
4. Prefer meaningful new exploration branches and deeper regions.
5. Validate collisions and navigation.
6. Generate appropriate new encounters.
7. Generate new loot.
8. Evaluate eligible boss-generation opportunities.
9. Persist the expanded layout.
10. Synchronize all clients.

Suggested starting growth:

- Day 2: Additional 25–40% of the original dungeon content.
- Day 3: Additional 30–50% of the original dungeon content.

If the expedition supports more nights in the future, continue applying configurable expansion rules.

Measure actual accessible exploration content, not solely raw prefab count.

Reserve valid expansion opportunities during initial generation.

Use bounded placement retries and appropriate fallback modules.

If expansion cannot be completed, preserve the previous state and do not silently consume the overnight transition as though new content successfully generated.

## 72. Persistent State

Preserve:

- Existing architecture.
- Room identifiers.
- Room transforms.
- Existing connections.
- Door states.
- Collected loot.
- Remaining loot.
- Defeated enemies.
- Carved corpses.
- Existing boss state.
- Boss defeat state.
- Previously discovered areas.

New enemies may populate new areas.

Existing living monsters may reposition through controlled gameplay rules.

Defeated enemies must not automatically respawn merely because the party slept.

## 73. Natural Expansion Presentation

Use appropriate environmental boundaries:

- Sealed stone doors.
- Closed gates.
- Collapsed passages.
- Forgotten stairs.
- Previously inaccessible entrances.

When players return after sleeping, these may now reveal additional sections.

Do not create conspicuous seams or visibly generate rooms around actively exploring players.

---

# PART Q — DEPTH-DEPENDENT BOSS GENERATION

## 74. Boss Placement Philosophy

The deeper players travel, the greater the likelihood of discovering a boss-associated region.

Bosses should not appear randomly beside the dungeon entrance.

Boss generation must account for:

- Physical elevation.
- Logical depth.
- Distance from extraction.
- Available boss chamber space.
- Valid approach connectivity.
- Expedition day.
- Existing boss state.

## 75. Initial Probability Configuration

Suggested conditional boss opportunity weights:

| Depth band | Boss opportunity |
|---|---:|
| Entrance | 0% |
| Shallow outer ruins | 0% |
| Buried ruins | 5% |
| Crimson Halls | 15% |
| Deep Crimson Halls | 30% |
| Deepest eligible regions | 50% |

These are proposed conditional depth-band values, not independent unrestricted rolls for every room.

Use a controlled expedition-level generation opportunity.

Select or evaluate suitable deep candidate regions, then perform an appropriately configured boss-generation roll.

Increasing depth should increase boss opportunity and placement preference without causing large dungeons to guarantee a boss through hundreds of independent room rolls.

Permit additional generation opportunities during overnight expansion.

Maintain a configurable maximum of one boss per expedition initially.

Do not generate another boss after an existing boss has been defeated.

## 76. Boss Generation Validation

A boss exists only after:

- A valid chamber has been placed.
- A valid approach has been connected.
- Required navigation is functional.
- The boss prefab is available.
- The encounter configuration is valid.
- Appropriate lighting and acoustic profiles are assigned.

Failed architectural placement must not generate false boss indicators.

## 77. Torch Color Language

Preserve the established rules.

Orange flames:

Nature-reclaimed outer ruins and ordinary exploration.

Red flames:

Deeper medieval dark fantasy regions.

Blue flames:

A successfully generated boss-associated region.

Blue flames must never appear as ordinary dungeon decoration when no boss exists.

When a boss generates, gradually introduce blue flames along its legitimate approach.

Do not reveal boss generation through the camp interface or a global notification.

Players should discover boss presence through environmental observation.

After boss defeat, use an appropriate distinct persistent lighting state.

---

# PART R — THE LAST SOVEREIGN OF KISTA

## 78. Boss Identity

Create or substantially improve the first boss:

The Last Sovereign of Kista.

Title:

Guardian of the Forgotten Throne.

The Sovereign is an enormous ancient armored king whose kingdom has long disappeared.

He sits motionless upon a monumental throne until adventurers deliberately activate his encounter.

The boss must not simply be an enlarged Grave Brute.

Create a distinctive:

- Character model.
- Armor.
- Helmet.
- Greatsword.
- Rig.
- Animation library.
- Movement identity.
- Sound identity.
- Combat architecture.
- Phase transition.
- Physical reward pool.

## 79. Boss Chamber

Preserve and improve the Throne of Kista.

The arena must have:

- Monumental medieval architecture.
- Enormous entrance doors.
- Tall vaulted ceilings.
- Massive pillars.
- Blue-flamed braziers.
- Elevated throne.
- Grand staircase.
- Large unobstructed combat space.
- Distinctive ceremonial details.
- Appropriate environmental acoustics.

Suggested starting dimensions:

- Length: 50–70 meters.
- Width: 35–50 meters.
- Ceiling: 20–30 meters.
- Entrance doors: 7–10 meters tall.

Adjust based on actual player scale and movement speed.

Do not create excessive empty space that makes combat tedious.

## 80. Cinematic Encounter Introduction

The player should be capable of opening the boss chamber doors and observing the dormant Sovereign.

Use delayed encounter commitment as the initial configurable design.

Before activation, players may retreat.

When deliberately activated:

- The boss raises his head.
- His armor begins moving.
- He retrieves or grips his greatsword.
- He rises from the throne.
- He adopts a powerful combat-ready stance.
- The appropriate boss interface appears.
- The encounter state activates.
- The doors seal if the configured encounter rule requires it.

Make the commitment boundary clear.

Do not trap players accidentally.

Do not force camera control during the introduction.

The spectacle must occur physically in the game world.

---

# PART S — BOSS PHASE I: THE FORGOTTEN KING

## 81. Phase I Combat Identity

Phase I should communicate discipline, authority, physical strength, and controlled medieval swordsmanship.

The Sovereign should move deliberately and fight with physically convincing full-body animations.

Players should be able to learn his attack patterns.

Create the following distinct abilities.

## 82. Sovereign's Descent

The boss performs a cinematic aerial greatsword slam.

Animation sequence:

- Lowers his center of mass.
- Prepares the greatsword.
- Launches into the air.
- Raises the sword into a dramatic overhead pose.
- Briefly reaches the apex of the jump.
- Descends toward a clearly communicated impact location.
- Slams the sword into the ground.
- Produces a radial shockwave.
- Recovers from the committed landing.

Required feedback:

- Heavy takeoff sound.
- Airborne weapon movement.
- Readable landing telegraph.
- Powerful impact sound.
- Dust.
- Stylized stone debris.
- Expanding shockwave.
- Player knockback.
- Boss landing recovery.

The direct sword strike and shockwave must have separate gameplay definitions.

Direct strike damage should exceed surrounding shockwave damage.

Prevent duplicate unintended damage if the player contacts both.

Knockback must respect collisions and terrain.

Do not use camera shake.

## 83. Royal Decree

A powerful horizontal greatsword sweep followed by a delayed reverse strike.

The delayed second strike should punish players who attack prematurely.

Each strike must have:

- Distinct preparation.
- Legitimate weapon trajectory.
- Separate timing.
- Appropriate defensive eligibility.
- Individual damage resolution.

## 84. King's Advance

The Sovereign lowers his weapon and drags it across the stone floor, creating sparks.

He advances into a committed rushing slash.

The attack must communicate momentum through animation and physical displacement.

Players can respond using legitimate guarding, perfect guarding, or dodging according to configuration.

## 85. Thronebreaker

The Sovereign drives his sword into the ground.

A clearly visible directional fracture effect travels outward across the arena.

Use appropriate ground-based damage zones.

Do not allow invisible damage outside the telegraphed area.

The ground hazard should generally require repositioning rather than ordinary blocking.

## 86. Royal Reprisal

The Sovereign assumes a distinctive defensive stance.

A reckless incoming attack may trigger an appropriate counterattack.

Use a readable defensive state.

Do not allow the boss to automatically counter every player attack regardless of timing.

## 87. Crownfall Combination

Create a distinct three-part combination involving:

- A committed diagonal strike.
- A repositioning sword movement.
- A powerful final overhead attack.

Vary timing between the strikes.

Allow legitimate defensive responses to individual components.

The final strike should provide a meaningful recovery opportunity.

## 88. Phase I Balance

The first phase should emphasize:

- Readable weapon combat.
- Proper attack timing.
- Perfect guards.
- Directional positioning.
- Controlled stamina management.
- Enemy posture accumulation.

Avoid constant unavoidable area attacks.

Provide meaningful offensive openings.

---

# PART T — CINEMATIC PHASE TRANSITION

## 89. The King's Awakening

At approximately 50% remaining health, transition into Phase II.

The threshold is configurable.

Trigger the transition exactly once.

Resolve existing posture and attack states safely.

The transition should include:

- The Sovereign dropping to one knee.
- His greatsword being driven into the floor.
- A moment of environmental quiet.
- Blue braziers increasing in intensity.
- Visible azure energy emerging through damaged armor.
- A distinctive change in his stance.
- A dramatic rise animation.
- A new combat posture.

Use appropriate lighting, sound effects, particles, and authored animation.

Create a visually recognizable Phase II appearance.

Do not merely increase attack speed and damage.

If the transition temporarily prevents damage, communicate this clearly.

Do not allow accidental repeated phase transitions or permanent invulnerability.

Players must retain camera control.

---

# PART U — BOSS PHASE II: THE UNBOUND SOVEREIGN

## 90. Phase II Combat Identity

Phase II must introduce a substantially new attack library.

The Sovereign becomes supernatural, aggressive, and less predictable.

His fighting style combines greatsword combat with azure magical abilities.

The second phase must not simply reuse Phase I attacks at increased playback speed.

Create new movement, new animation poses, new attack patterns, and new defensive opportunities.

## 91. Falling Kingdom

An evolved aerial ability.

The Sovereign performs a sequence of dramatic airborne sword descents.

Each landing has a clearly communicated impact location.

Use:

- Multiple authored jump and landing animations.
- Appropriate target selection.
- Distinct impact timing.
- Separate damage windows.
- Controlled shockwaves.
- Collision-respecting knockback.

Players must have legitimate opportunities to reposition between impacts.

Do not allow the boss to track targets perfectly after an attack has committed.

## 92. Azure Judgment

The Sovereign swings his sword and releases visible crescents of azure magical energy.

Create multiple authored projectile trajectories.

Potential variations:

- Horizontal magical wave.
- Low sweeping wave.
- Diagonal magical slash.

Use actual projectile collision.

Create readable preparation animations.

Allow appropriate dodging or configured defensive responses.

Do not spawn invisible damage directly at the player's position.

## 93. Blades of the Fallen

Spectral swords appear above marked locations within the arena.

After a readable delay, the swords descend.

Use:

- Clearly visible ground markers.
- Spectral sword models.
- Appropriate casting animation.
- Delayed impact events.
- Configurable hazard duration.
- Valid safe spaces.

Do not fill the entire arena with unavoidable hazards.

## 94. Phantom Procession

The Sovereign performs a sequence of supernatural advancing attacks.

Spectral afterimages reinforce the movement.

The afterimages must not all become independent damaging enemies unless explicitly configured.

Communicate the real attack through recognizable visual and audio cues.

Use collision-respecting movement.

Do not teleport the boss through walls or directly inside players.

## 95. The Final Coronation

The Sovereign channels magical energy into his greatsword.

He releases expanding rings of azure energy across the chamber.

Create distinguishable sequential waves with readable timing and safe repositioning opportunities.

Players should be able to respond through appropriate movement or dodging.

Do not create unavoidable full-arena damage without counterplay.

## 96. Echoes of Kista

Spectral remnants of former royal knights briefly appear.

They perform coordinated telegraphed attack patterns before disappearing.

Treat them as temporary encounter hazards rather than permanent additional monsters.

Create appropriate spectral models, animations, and effects.

Limit simultaneous hazards.

Ensure the player can distinguish the boss's actual attacks from temporary summoned hazards.

## 97. Shattered Throne

Create a cinematic Phase II attack that incorporates the ceremonial arena.

The Sovereign releases a powerful sword impact toward selected marked locations.

Temporary magical fractures or stylized debris effects emerge from those locations.

Do not destructively alter mandatory navigation unless the environment system safely supports it.

The arena should visually respond without becoming randomly inaccessible.

## 98. Phase II Encounter Director

Implement a reusable boss ability selection system.

Consider:

- Phase.
- Player distance.
- Available targets.
- Current cooldowns.
- Recent abilities.
- Existing active hazards.
- Available arena space.
- Appropriate recovery.
- Party size.

Prevent:

- Immediate repeated ultimate attacks.
- Excessive overlapping hazards.
- Unavoidable attack combinations.
- Constant targeting of the host.
- Endless attack sequences without recovery.

The boss should feel intimidating but fair.

## 99. Boss Posture and Hyperarmor

Integrate both phases with:

- Health.
- Posture.
- Perfect guarding.
- Directional guarding.
- Dodging.
- Perfect dodging.
- Hyperarmor.
- Weak points.
- Stagger.
- Ripostes.
- Configurable boss finishing opportunities.

The boss may resist ordinary stagger during committed attacks.

Successful posture breaks must still provide meaningful vulnerability.

Do not make the boss completely immune to the player's core combat systems.

Phase II may expose additional armor weak points.

## 100. Boss Death and Rewards

Create a memorable full-body death or defeat animation.

After legitimate defeat:

- Disable remaining hazards.
- Disable hostile damage windows.
- End the encounter.
- Restore appropriate exit access.
- Update environmental lighting.
- Preserve boss defeat state.
- Spawn configured physical rewards.
- Enable carving where appropriate.

Potential rewards:

- Sovereign Armor Fragment.
- Ancient Crown Fragment.
- Sovereign's Blade Fragment.
- Kista Royal Seal.
- Azure Relic.
- Rare Skill Shard.
- Boss-associated equipment.

Create actual 3D reward models and item definitions.

Prevent reward duplication.

---

# PART V — COOPERATIVE CAMP READY-UP HUB

## 101. Camp Redesign

Transform the existing camp into a functional multiplayer preparation and ready-up hub.

The camp should support:

- Hosting and joining.
- Connected player list.
- Player display names.
- Individual character previews.
- Preset selection.
- Equipment management.
- Skills and magic preparation.
- Character statistics.
- Training.
- Destination selection.
- Ready status.
- Expedition departure.

Support one to four players initially.

Preserve solo gameplay.

## 102. Physical Camp Stations

Create appropriate physical preparation areas:

### Expedition Planning Table

Used to select The Ruins of Kista and future destinations.

### Preset Selection Station

Used to inspect and choose starting presets for eligible new characters.

### Equipment Station

Used to inspect inventory, armor, weapons, and active equipment.

### Skills and Magic Station

Used to inspect learned abilities and configure equipped skills.

### Training Area

Used to practice melee attacks, guarding, dodging, magic, and ability targeting.

### Caravan Departure Area

Used to confirm readiness and begin the expedition.

Make these stations visually cohesive with the medieval fantasy camp.

Use functional menus where necessary.

## 103. Ready-Up Rules

Every connected player should have individual readiness.

Changing relevant equipment, preset selection, or ability loadout should invalidate readiness when appropriate.

The host can select or confirm the destination.

Use a consistent party readiness rule.

Suggested default:

All active connected players must be ready before departure.

The host then confirms expedition launch.

Prevent players from entering separate dungeon instances.

Synchronize selected destination, player preparation state, and scene transitions.

---

# PART W — CLASSLESS STARTING PRESETS

## 104. Preset Philosophy

Implement three starting presets:

- Knight.
- Mage.
- Priest.

These are starting templates, NOT permanent restrictive classes.

The selected preset determines initial gear, starting attributes where configured, and one starting ability.

Players must be capable of developing into hybrid builds.

Examples:

- A Knight learns Fireball.
- A Mage equips a sword and shield.
- A Priest learns offensive arcane magic.
- A Knight develops divine healing abilities.
- A Mage invests in physical strength and stamina.

Do not prevent a player from learning an ability solely because of their original preset.

Equipment and reasonable skill-specific requirements may affect whether an ability can currently be used.

## 105. Preset Selection Rules

Use once-per-character initial selection as the proposed default.

Allow new characters to select any available preset.

Provide an appropriate character reset or new-character flow if needed.

Do not allow repeatedly selecting a starting preset to generate unlimited starting gear or free abilities.

Returning characters should retain their learned skills, equipment ownership, and allocated statistics.

Changing a loadout must not reset character progression.

## 106. Knight Preset

Starting equipment:

- Iron one-handed sword.
- Wooden or iron-reinforced shield.
- Appropriate lightweight knight armor.
- Boots and basic clothing.

Starting ability:

Shield Bash.

Shield Bash should:

- Require a compatible shield.
- Use stamina.
- Have an appropriate cooldown.
- Use an authored full-body animation.
- Inflict significant posture damage.
- Potentially interrupt eligible enemies.
- Respect legitimate physical reach.

Knight identity:

Physical melee combat, defensive equipment, reliable guarding, and posture pressure.

## 107. Mage Preset

Starting equipment:

- Apprentice magic staff.
- Lightweight cloth robes.
- Appropriate boots.
- Compatible magical catalyst equipment.

Starting ability:

Arcane Bolt.

Arcane Bolt should:

- Consume mana.
- Use a visible magical projectile.
- Have an authored casting animation.
- Respect collision and legitimate targeting.
- Scale with appropriate attributes.
- Produce distinct audio and visual effects.

Mage identity:

Ranged magic, magical damage, positioning, and ability-focused combat.

## 108. Priest Preset

Starting equipment:

- Acolyte's mace.
- Holy symbol or compatible divine catalyst.
- Cloth vestments.
- Appropriate footwear.

Starting ability:

Healing Light.

Healing Light should:

- Consume mana.
- Support self-casting.
- Support legitimate nearby teammate targeting.
- Restore configurable health.
- Scale with appropriate divine attributes.
- Use an authored casting animation.
- Produce recognizable visual and audio confirmation.
- Prevent overhealing beyond maximum health.

Priest identity:

Healing, support, divine abilities, and cooperative survivability.

The Priest must remain viable during solo gameplay.

## 109. Starting Gear Production

Create actual editable Blender assets and game-ready models for the required starting gear.

Include:

- Sword.
- Shield.
- Staff.
- Mace.
- Holy symbol.
- Knight armor.
- Mage robes.
- Priest vestments.
- Boots.
- Associated equipment pieces.

Each item should include:

- Appropriate geometry.
- Materials.
- Attachment points.
- Inventory icon.
- Item definition.
- Weight.
- Equipment slot.
- Appropriate statistics.
- Durability where applicable.
- World pickup prefab where appropriate.

Ensure armor and clothing fit the existing rounded character proportions.

Avoid replacing the character's established visual identity.

---

# PART X — UNIVERSAL SKILL AND MAGIC SYSTEM

## 110. Skill Architecture

Create a universal data-driven ability framework.

Suggested responsibilities:

- AbilityDefinition.
- AbilityLibrary.
- CharacterSkillUnlocks.
- EquippedSkillLoadout.
- AbilityController.
- AbilityTargetingController.
- ManaController.
- SkillShardDefinition.
- SkillMerchant.
- SkillEquipmentUI.

Reuse existing compatible systems.

Every ability should define:

- Unique skill identifier.
- Display name.
- Description.
- Icon.
- Ability category.
- Resource cost.
- Cooldown.
- Cast or preparation time.
- Active duration.
- Recovery.
- Targeting rules.
- Required equipment.
- Attribute scaling.
- Damage or healing.
- Posture effects.
- Projectile configuration.
- Area configuration.
- Animation.
- Audio.
- Visual effects.
- Unlock requirements.
- Purchase price.
- Multiplayer authority.

## 111. Initial Ability Library

Build an initial library of 18 abilities.

Prioritize completing the three starting abilities first, then expand the library through validated milestones.

### Martial abilities

1. Shield Bash — Shield-based posture attack.
2. Whirlwind — Rotational melee attack with appropriate weapon requirements.
3. Power Strike — Committed enhanced physical attack.
4. Phantom Step — Controlled evasive movement ability.
5. Iron Guard — Temporary defensive improvement.
6. Piercing Thrust — Advancing precision weapon attack.

### Arcane abilities

7. Arcane Bolt — Basic ranged magical projectile.
8. Fireball — Explosive magical projectile with readable impact.
9. Frost Nova — Nearby magical effect that slows eligible targets.
10. Chain Lightning — Magical attack that jumps between valid nearby targets.
11. Gravity Well — Pulls eligible enemies toward a designated area.
12. Blink — Short collision-validated magical repositioning.

### Divine abilities

13. Healing Light — Targeted healing.
14. Consecration — Temporary divine area effect.
15. Divine Barrier — Temporary protection.
16. Mass Heal — Nearby party healing.
17. Purification — Removes supported negative effects.
18. Resurrection — Revives an eligible teammate according to the finalized death rules.

Resurrection must respect the existing consequences of death.

If no compatible incapacitation or revival architecture exists, implement the required minimal foundation or explicitly document the dependency rather than creating unrestricted revival.

## 112. Mana

Implement an independent mana resource.

Proposed defaults:

- Base maximum mana: 100 before attribute modifiers.
- Martial skills primarily consume stamina.
- Arcane and divine skills primarily consume mana.
- Slow passive mana recovery.
- Recovery through appropriate rest and consumables.
- Configurable casting recovery delay.

Mana must not automatically refill after every encounter unless explicitly configured.

Preserve the tension of resource management.

Avoid making magic unusable during ordinary expeditions.

## 113. Magic Casting

Magic must use actual authored character animations.

Create:

- Staff casting poses.
- Holy catalyst casting poses.
- Appropriate one-handed casting.
- Two-handed casting where required.
- Cast preparation.
- Cast release.
- Casting recovery.
- Interrupted casting.
- Appropriate hand and finger gestures.

Magic should not appear as projectiles spawning from an arbitrary invisible position.

Use appropriate casting sockets.

Allow players to cast with weapons equipped when the required hand or catalyst is available.

Validate equipment compatibility.

Do not require Mage or Priest class ownership to cast learned spells.

## 114. Magical Targeting

Support appropriate:

- First-person aim.
- Self-targeting.
- Teammate targeting.
- Directional projectiles.
- Ground-targeted areas.
- Nearby target selection.
- Valid multi-target selection.

Prevent:

- Healing dead or invalid targets without resurrection.
- Projectiles passing through solid walls.
- Blink through solid geometry.
- Gravity Well pulling enemies through floors.
- Duplicate chain damage.
- Unintended friendly damage.
- Invalid casting locations.

## 115. Skill Balance

Every skill must have a meaningful role.

Do not make magic universally stronger than physical combat.

Different abilities should provide:

- Offensive damage.
- Posture pressure.
- Defensive utility.
- Healing.
- Positioning.
- Crowd control.
- Cooperative support.

Avoid mandatory class compositions.

A party of four Knights, four Mages, four Priests, or hybrid characters should remain capable of participating, subject to ordinary difficulty and resource balance.

---

# PART Y — GUILD SKILL MERCHANT AND SKILL SHARDS

## 116. Guild Skill Merchant

Create a functional skill merchant at the guild.

Players may spend earned gold to unlock new abilities.

Provide:

- Available skill list.
- Skill category.
- Description.
- Icon.
- Resource cost.
- Cooldown.
- Equipment requirements.
- Attribute scaling information.
- Gold price.
- Purchase confirmation.
- Ownership indicator.

Prevent purchasing the same permanent skill repeatedly.

Use the existing gold and transaction architecture.

Do not create a separate incompatible currency.

## 117. Physical Skill Shards

Implement rare physical Skill Shards.

Skill Shards may be discovered:

- In dungeon treasure rooms.
- In secret areas.
- In deeper Crimson Halls.
- In rare monster reward tables.
- In boss-associated rewards.

Each shard should have:

- Physical 3D model.
- Recognizable magical appearance.
- Inventory icon.
- Item identifier.
- Associated skill identifier.
- Weight.
- Rarity.
- Appropriate audio.
- Appropriate visual feedback.

Use clean, readable magical effects.

Do not make every ordinary treasure glow like a rare skill shard.

## 118. Skill Shard Redemption

Proposed default:

Each shard unlocks a specific ability when successfully extracted and redeemed at the guild or appropriate preparation area.

Finding a shard inside the dungeon should not automatically guarantee permanent progression.

The player must successfully extract with it.

This makes rare ability discoveries meaningful risk-versus-reward decisions.

Handle duplicate learned-skill shards appropriately.

Potential duplicate outcomes:

- Trade.
- Sale.
- Configurable compensation.
- Transfer to another eligible player.

Do not silently consume a duplicate shard without explanation.

Prevent duplicated unlock transactions.

## 119. Permanent Learned Skills

Use permanent learned skills as the proposed initial progression rule.

Death should not automatically erase learned abilities.

However, unredeemed Skill Shards carried during an unsuccessful expedition may be lost according to the equipment and loot loss rules.

Make this distinction explicit.

---

# PART Z — SKILLS AND MAGIC MENU

## 120. Skill Equipment Interface

Create a functional Skills & Magic menu.

The menu should display:

- All learned abilities.
- Locked abilities where appropriate.
- Ability category.
- Description.
- Damage or healing information.
- Posture effects.
- Resource cost.
- Cooldown.
- Equipment requirements.
- Equipped ability slots.
- Attribute scaling.

Suggested initial active ability slots:

Four.

Players may equip any combination of learned martial, arcane, and divine abilities.

Example hybrid loadout:

- Shield Bash.
- Arcane Bolt.
- Healing Light.
- Gravity Well.

The player's original preset must not prevent this loadout.

## 121. Ability Input

Use the existing rebindable input architecture.

Evaluate an appropriate four-slot activation scheme.

Possible defaults:

- Number keys 1–4 where available.
- Ability selection followed by an activation key.
- Radial selection interface.
- Gamepad-compatible equivalent.

Resolve conflicts with equipment, inventory, movement, and interaction controls.

Do not arbitrarily overwrite existing bindings.

## 122. Skill Loadout Restrictions

Proposed initial default:

Players may freely change equipped skills at camp and the guild.

Allow configurable skill preparation at the caravan if desired.

Prevent unrestricted mid-combat swapping.

Learned abilities remain owned even when unequipped.

Equipment requirements affect ability usability, not ownership.

## 123. Combat Ability HUD

Create a readable HUD for equipped abilities.

Display:

- Ability icons.
- Input bindings.
- Cooldown progress.
- Insufficient resource state.
- Equipment incompatibility.
- Current casting state where appropriate.

Provide clear feedback when an ability cannot activate.

Avoid excessive interface clutter.

---

# PART AA — CHARACTER STATISTICS AND CAMPAIGN PROGRESSION

## 124. Primary Attributes

Create or extend a reusable character attribute framework.

Suggested attributes:

### Strength — STR

Physical damage scaling and heavy weapon effectiveness.

### Dexterity — DEX

Finesse weapon scaling and bounded attack-speed-related benefits.

### Vitality — VIT

Maximum health.

### Endurance — END

Maximum stamina and appropriate physical endurance benefits.

### Intelligence — INT

Arcane magic effectiveness and maximum mana.

### Faith — FTH

Divine magic and healing effectiveness.

### Constitution — CON

Carrying capacity and appropriate physical resistance.

These attributes must support hybrid character builds.

Use existing character statistics where compatible.

Do not create redundant attributes that provide conflicting calculations.

## 125. Attribute Scaling

Create configurable scaling curves.

Avoid unrestricted linear scaling that causes extreme damage or invulnerability.

Apply reasonable caps or diminishing returns where necessary.

Dexterity-related attack speed must preserve animation-synchronized damage windows, defensive timing, and multiplayer consistency.

Constitution must integrate with existing carrying capacity rather than introduce duplicate weight systems.

Clearly display how attribute allocation affects derived statistics.

## 126. Campaign Definition

Define a campaign as a complete quota-run cycle according to the existing game structure.

Distinguish:

- Individual dungeon visits.
- Expedition days.
- Expedition completion.
- Guild turn-in.
- Full quota campaign completion.

Do not reward campaign stat points simply because the player returns from one dungeon visit.

## 127. Campaign Completion Rewards

Award allocatable stat points after successful completion of a full quota campaign.

Suggested initial reward:

Five stat points per completed campaign.

Make reward quantity configurable.

Future difficulty tiers may provide different rewards.

Use authoritative campaign completion events.

Prevent:

- Repeatedly claiming the same campaign reward.
- Duplicating stat points through reconnecting.
- Replaying the same reward transaction.
- Rewarding unsuccessful campaigns as successful.

Each eligible participating character should receive its own progression reward.

## 128. Character Statistics Menu

Create a functional character progression menu.

Display:

- Character name.
- Original starting preset.
- Current attributes.
- Derived statistics.
- Available stat points.
- Current health capacity.
- Current stamina capacity.
- Current mana capacity.
- Carrying capacity.
- Physical damage modifiers.
- Arcane modifiers.
- Divine modifiers.

Allow:

- Selecting an attribute.
- Previewing the resulting stat changes.
- Allocating points.
- Cancelling unconfirmed changes.
- Confirming allocation.

Do not spend points twice.

Do not allow negative points.

## 129. Respecialization

Proposed default:

Players may redistribute allocated attributes at the guild for an appropriate gold cost.

The system must preserve the total number of legitimately earned stat points.

Do not allow respecialization to generate additional points.

## 130. Persistent Character Progression

Use the following proposed defaults:

Permanent across ordinary deaths:

- Learned abilities.
- Allocated stat points.
- Earned character progression.
- Original preset identity.

At risk during expeditions:

- Carried loot.
- Unredeemed Skill Shards.
- Acquired equipment according to configured death rules.
- Temporary expedition-specific bonuses.

Starting equipment should remain recoverable through an appropriate non-exploitable baseline loadout policy.

Reconcile these rules with existing character-upgrade loss mechanics.

Do not silently erase or invalidate existing progression.

## 131. Campaign and Personal Progression

Use shared party quota progression and individual character progression as the proposed default.

Each character should maintain independent:

- Inventory.
- Equipment.
- Learned abilities.
- Equipped skills.
- Attributes.
- Stat points.
- Personal gold according to the existing economy.

Shared resources should remain separate from individual resources.

---

# PART AB — GUILD ECONOMY EXPANSION

## 132. Functional Guild Services

The guild should provide appropriate access to:

- Loot turn-in.
- Quota progression.
- Gold rewards.
- Equipment purchases.
- Skill purchases.
- Skill Shard redemption.
- Equipment repair.
- Attribute allocation.
- Attribute respecialization.
- Existing randomized upgrades.

Preserve the established physical guild interaction design.

Create functional menus and merchant interfaces.

Do not replace every physical interaction with a generic unrelated menu.

## 133. Economy Balance

Ensure players have multiple meaningful uses for gold.

Examples:

- New weapons.
- Armor.
- New abilities.
- Equipment repairs.
- Consumables.
- Existing randomized upgrades.
- Respecialization.

Do not make one purchase category universally optimal.

Avoid unlimited free equipment generation through preset switching.

Create configurable prices and balance through actual gameplay testing.

---

# PART AC — ENEMY AI EXPANSION

## 134. Creature-Specific Combat Behavior

Preserve and improve the existing monsters.

### Dungeon Scavenger

- Basic directional attacks.
- Appropriate defensive reactions.
- Susceptibility to feints.
- Occasional repositioning.
- Vulnerability to posture pressure.

### Hollow Hound

- Low quadrupedal attack trajectories.
- Lunging attacks.
- Evasive movement.
- Noise and movement investigation where supported.
- Creature-specific weak points.
- Appropriate posture-break behavior.

### Grave Brute

- Heavy attack commitment.
- Hyperarmor during selected attacks.
- Strong guard pressure.
- Powerful posture damage.
- Readable recovery opportunities.

### Last Sovereign

- Phase-specific attack selection.
- Directional weapon attacks.
- Cinematic aerial attacks.
- Magic.
- Posture pressure.
- Hyperarmor.
- Weak points.
- Multiplayer targeting.
- Distinct phase transition.

Do not make enemies omniscient.

Enemies should react to observable gameplay cues rather than directly reading future player inputs.

## 135. Cooperative Enemy Targeting

Support multiple player targets.

Consider:

- Distance.
- Visibility.
- Recent aggression.
- Attack range.
- Creature-specific behavior.
- Current target.
- Target-switching cooldown.

Do not always target the host.

Avoid constant target switching.

Provide fair opportunities for cooperative combat.

---

# PART AD — AUDIO, VISUAL FEEDBACK, AND ATMOSPHERE

## 136. Complete Action Feedback

Every meaningful implemented action must have appropriate feedback.

Audit all new and existing actions.

Include:

- Movement.
- Attacks.
- Charge progression.
- Feints.
- Morphs.
- Weapon clashes.
- Ordinary blocks.
- Perfect guards.
- Guard breaks.
- Player posture breaks.
- Enemy posture breaks.
- Dodges.
- Perfect dodges.
- Ripostes.
- Executions.
- Spellcasting.
- Magical impacts.
- Healing.
- Skill unlocking.
- Skill purchases.
- Equipment repair.
- Durability warnings.
- Stat allocation.
- Campaign completion.
- Boss activation.
- Boss phase transition.
- Boss abilities.
- Boss defeat.
- Ready-up.
- Expedition departure.

Trigger success feedback only after legitimate gameplay resolution.

A missed attack must not sound like a successful hit.

## 137. Sound Quality

Preserve the comprehensive audio clarity requirements.

All ordinary world sound effects should begin with appropriately clean, dry source recordings.

Avoid:

- Muffled source audio.
- Excessive baked-in reverb.
- Artificial distant sound.
- Poor compression.
- Excessive pitch modification.
- Duplicate playback.
- Excessive filtering.

Use appropriate sound variations and material-specific impacts.

Verify asset licensing.

Do not purchase assets without authorization.

## 138. Source-Tile Environmental Acoustics

Preserve and validate the source-region acoustic architecture.

Environmental effects must depend primarily on the actual originating location of each world sound.

The listener's position, distance, and intervening geometry determine how the sound is received.

Do not apply one global reverb setting based solely on the player's current room.

Support:

- Irregular architectural regions.
- Multiple floors.
- Staircases.
- Large chambers.
- Caverns.
- Boss rooms.
- Outdoor camp.

Maintain separate clean direct sound and controlled environmental reflections.

Interface sounds should generally remain dry.

## 139. Boss Presentation

Create high-quality original or appropriately licensed audio for:

- Throne movement.
- Heavy armor movement.
- Boss footsteps.
- Greatsword movement.
- Aerial takeoff.
- Landing.
- Stone impacts.
- Shockwaves.
- Spectral swords.
- Magical projectiles.
- Phase transition.
- Posture breaks.
- Boss defeat.

Use appropriate particles, trails, emissive materials, lighting, and environmental reactions.

Boss abilities must feel cinematic without relying on forced camera movement.

## 140. Extraction Tension

Preserve the combination of satisfying combat and Lethal Company-inspired tension.

Use:

- Distant creature sounds.
- Limited visibility.
- Environmental isolation.
- Meaningful depth progression.
- Increasing danger.
- Valuable loot.
- Rare Skill Shards.
- Limited combat resources.
- Valuable equipment.
- Difficult extraction decisions.

Players should regularly question whether continuing is worth the risk.

Do not turn the game into a consequence-free arena fighting experience.

---

# PART AE — MULTIPLAYER AUTHORITY AND SYNCHRONIZATION

## 141. Authoritative Gameplay

Use the existing host-authoritative architecture or the appropriate established networking equivalent.

The host must validate:

- Accepted attacks.
- Attack direction.
- Contextual attack selection.
- Momentum.
- Charging.
- Feints.
- Morphing.
- Clashes.
- Damage.
- Stamina.
- Mana.
- Player posture.
- Enemy posture.
- Perfect guards.
- Perfect dodges.
- Executions.
- Weak-point hits.
- Durability.
- Equipment ownership.
- Skill activation.
- Skill unlocks.
- Gold transactions.
- Stat allocation.
- Campaign rewards.
- Dungeon generation.
- Overnight expansion.
- Boss phase transitions.
- Boss rewards.

Clients may predict appropriate local presentation.

Clients must not independently determine authoritative outcomes.

## 142. Multiplayer Procedural Generation

Every client must receive the same accepted:

- Expedition identifier.
- Destination.
- Dungeon graph.
- Module identifiers.
- Module transforms.
- Elevations.
- Connections.
- Door states.
- Enemy spawns.
- Loot state.
- Acoustic region metadata.
- Boss state.
- Expedition day.

Do not create a separate random dungeon for each client.

Synchronize overnight expansion before allowing players to enter the new layout.

## 143. Networked Magic

Synchronize:

- Casting initiation.
- Cast timing.
- Ability identifier.
- Projectile state.
- Valid targets.
- Area hazards.
- Damage.
- Healing.
- Resource consumption.
- Cooldowns.
- Interrupted casts.

Prevent duplicate projectiles and repeated damage events.

Do not allow one client to heal another without authoritative validation.

## 144. Networked Boss Encounters

The host must control:

- Boss existence.
- Encounter activation.
- Phase.
- Health.
- Posture.
- Attack selection.
- Target selection.
- Active hazards.
- Door states.
- Boss death.
- Rewards.

All players must observe the same encounter state.

Define how players outside the arena are handled when activation occurs.

Prevent inconsistent boss phases across clients.

## 145. Latency and Defensive Timing

Test timing-sensitive mechanics under reasonable simulated latency.

Suggested tests:

- 30 ms.
- 80 ms.
- 150 ms.

Evaluate bounded latency compensation for:

- Perfect guards.
- Perfect dodges.
- Weapon clashes.
- Fast melee attacks.
- Projectile impacts.

Do not make defensive timing meaningless through excessively generous compensation.

## 146. Multiplayer Testing

Test actual multiple connected instances.

Do not rely exclusively on single-player Play Mode.

Validate at least two players where supported.

Test four players where practical.

Document whether internet-based multiplayer was actually tested.

Do not claim remote internet connectivity is complete solely because local multiplayer functions.

---

# PART AF — USER INTERFACE AND ACCESSIBILITY

## 147. Combat HUD

Create a cohesive fantasy-themed HUD.

Display appropriate:

- Health.
- Stamina.
- Mana.
- Player posture.
- Enemy health.
- Enemy posture.
- Equipped ability slots.
- Ability cooldowns.
- Current equipment condition.
- Carrying weight.
- Directional combat information where enabled.

Do not permanently clutter the screen with debug-style information.

Use consistent visual hierarchy.

Do not rely exclusively on color to communicate important gameplay states.

## 148. Boss HUD

Create a distinctive boss presentation.

Include:

- Boss name.
- Boss health.
- Boss posture.
- Current phase indication where appropriate.

The boss interface must appear only when the encounter activates.

Do not reveal boss existence through a premature interface.

## 149. Required Menus

Create or update:

- Camp ready-up menu.
- Preset selection menu.
- Character statistics menu.
- Inventory menu.
- Equipment menu.
- Skills & Magic menu.
- Guild skill merchant.
- Equipment merchant.
- Repair menu.
- Stat allocation menu.
- Respecialization interface.
- Destination selection menu.
- Combat control reference.

Menus must operate on actual gameplay data.

Do not create decorative mockups without functional transactions.

---

# PART AG — DEBUGGING AND DEVELOPMENT TOOLS

## 150. Combat Debugging

Provide optional developer-only information showing:

- Current combat state.
- Selected attack.
- Attack direction.
- Actual movement velocity.
- Momentum multiplier.
- Charge level.
- Clash eligibility.
- Clash resolution.
- Attack active window.
- Feint window.
- Morph window.
- Guard direction.
- Perfect guard timing.
- Perfect dodge timing.
- Player stamina.
- Player mana.
- Player posture.
- Enemy posture.
- Hyperarmor.
- Weak-point contacts.
- Durability.
- Network authority.

Provide hitbox and weapon trajectory visualization.

## 151. Dungeon Debugging

Provide:

- Expedition seed.
- Room graph.
- Module identifiers.
- Room transforms.
- Physical depth.
- Logical depth.
- Staircase connections.
- Occupancy volumes.
- Navigation connectivity.
- Expansion sockets.
- Current expedition day.
- Added rooms per night.
- Boss candidate locations.
- Boss generation opportunities.
- Boss placement results.

Keep hidden boss information out of normal gameplay UI.

## 152. Boss Debugging

Provide developer-only controls for:

- Force boss generation.
- Force no boss.
- Force boss during overnight expansion.
- Reset boss encounter.
- Trigger individual abilities.
- Trigger Phase II.
- Reset boss health.
- Reset boss posture.
- Test boss death.
- Test knockback.
- Test arena hazards.

Debug controls must not affect ordinary production probabilities.

## 153. Skill and Progression Debugging

Provide developer-only support for:

- Unlocking individual abilities.
- Resetting cooldowns.
- Refilling resources.
- Spawning Skill Shards.
- Testing skill purchases.
- Testing equipment requirements.
- Granting test stat points.
- Simulating campaign completion.
- Testing reward deduplication.

Keep developer-granted resources separate from production character progression.

---

# PART AH — MANDATORY QUALITY ASSURANCE

## 154. Combat Validation

Test every implemented attack and defensive action.

Verify:

- Correct contextual selection.
- Correct directional selection.
- Expressive full-body animation.
- Correct physical trajectory.
- Correct health damage.
- Correct posture damage.
- Correct resource costs.
- Valid timing.
- Valid recovery.
- Accurate collision.
- Correct audio.
- Correct visual effects.
- Correct multiplayer synchronization.

Specifically test:

- Attack clashes.
- Charged attacks.
- Attack morphing.
- Feints.
- Perfect guards.
- Ordinary guards.
- Perfect dodges.
- Evasive counters.
- Player posture breaks.
- Enemy posture breaks.
- Hyperarmor.
- Weak-point damage.
- Durability.
- Ripostes.
- Executions.

Verify that incompatible actions cannot generate duplicate damage.

## 155. Animation Validation

Manually inspect major animations in Blender and Unity.

Review at:

- Normal speed.
- Half speed.
- Quarter speed.
- Individual frames.

Inspect from:

- Front.
- Rear.
- Both sides.
- Three-quarter view.
- First-person view.
- Remote multiplayer view.

Generate animation contact sheets for major attacks, spells, defensive actions, and boss abilities.

Evaluate:

- Expressiveness.
- Silhouette.
- Weight transfer.
- Joint articulation.
- Foot placement.
- Timing.
- Follow-through.
- Recovery.
- Hand geometry.
- Finger articulation.
- Weapon grips.
- Natural transitions.

Correct discovered problems.

Do not accept animations solely because they play without errors.

## 156. Dungeon Generation Validation

Test at least 100 distinct initial seeds.

Verify:

- Genuine layout variation.
- Functional entrance.
- Connected mandatory rooms.
- No unintended geometry intersections.
- Functional ascending and descending staircases.
- Accessible lower hallways.
- Meaningful elevation changes.
- Valid navigation.
- Appropriate depth progression.
- Valid extraction routes.
- Appropriate enemy placement.
- Appropriate loot placement.
- Correct torch colors.

Manually explore representative generated layouts.

## 157. Overnight Validation

Test complete multi-day expeditions.

Verify:

- Initial randomization.
- Day 2 expansion.
- Day 3 expansion.
- Additional accessible sections after every overnight stay.
- Preserved existing room transforms.
- Preserved loot state.
- Preserved defeated monsters.
- Correct boss persistence.
- New eligible boss-generation opportunities.
- Correct multiplayer synchronization.

Do not accept visual decoration changes as proof of dungeon expansion.

## 158. Boss Probability Validation

Collect actual generation statistics by depth band.

Verify that:

- Bosses cannot generate in excluded shallow areas.
- Deeper eligible areas receive greater placement preference or configured opportunity.
- Boss probability is not accidentally guaranteed through excessive independent rolls.
- Boss chambers connect legitimately.
- Blue flames appear only after successful boss placement.
- Boss defeat persists overnight.
- A previously boss-free expedition may generate a boss during expansion.

Report observed generation behavior separately from configured probabilities.

## 159. Boss Combat Validation

Test every Phase I and Phase II ability individually.

Verify:

- Appropriate telegraphs.
- Full-body animation.
- Legitimate damage.
- Correct defensive eligibility.
- Physical knockback.
- No wall penetration.
- No unintended floor penetration.
- Appropriate recovery.
- Readable arena hazards.
- Valid target selection.
- Fair multiplayer behavior.

Specifically verify the Sovereign's aerial sword slam.

It must include a convincing jump, airborne pose, descent, sword impact, shockwave, knockback, and recovery.

Test the complete phase transition.

Verify Phase II actually uses its own substantially new attack library.

## 160. Preset Validation

Create new characters using:

- Knight.
- Mage.
- Priest.

Verify:

- Correct starting equipment.
- Correct initial ability.
- Appropriate initial attributes.
- Functional character model and equipment.
- Independent inventory ownership.
- No duplicate preset rewards.
- Appropriate solo viability.

Verify that each preset can later learn and equip abilities from other categories.

## 161. Skill and Magic Validation

Test every implemented skill.

Verify:

- Correct resource cost.
- Correct cooldown.
- Correct animation.
- Correct targeting.
- Correct projectile behavior.
- Correct collision.
- Appropriate damage or healing.
- Correct attribute scaling.
- Correct equipment requirements.
- Correct audio.
- Correct visual effects.
- Correct multiplayer outcomes.

Test skill purchases, shard discovery, extraction, redemption, duplicate shards, skill equipping, and hybrid loadouts.

## 162. Campaign Progression Validation

Complete a legitimate quota campaign.

Verify:

- Correct completion recognition.
- Correct stat point reward.
- One-time reward issuance.
- Individual player eligibility.
- Stat allocation.
- Derived statistic updates.
- Persistence.
- Death handling.
- Respecialization.
- Save and reload where supported.

Do not award duplicate stat points.

## 163. Complete Cooperative Acceptance Scenario

Two or more players connect at camp.

One selects Knight.

Another selects Mage or Priest.

They receive appropriate starting equipment and one starting ability each.

They prepare equipment and skills.

They ready up.

The host selects The Ruins of Kista.

A randomized dungeon generates.

Both players enter the same layout.

They explore nature-reclaimed ruins.

They fight monsters using directional melee attacks, magic, dodges, perfect guards, posture pressure, and contextual combat.

A player successfully performs an attack clash.

A player performs a charged attack.

A player uses an attack morph or feint.

A player performs a perfect dodge and counterattack.

The players encounter a Hollow Hound and legitimately hit it using appropriate attack trajectories.

They collect physical monster materials.

They discover a Skill Shard.

They descend functional staircases into legitimate lower medieval hallways.

Red-flamed torches indicate increasing depth.

They decide to return to the caravan and stay overnight.

The dungeon expands.

Previously explored architecture remains unchanged.

New connected sections become accessible.

A valid boss may generate in an eligible deeper region.

Blue-flamed torches reveal the boss-associated approach.

The party discovers the Throne of Kista.

The Last Sovereign rises from his throne.

The party fights the first phase.

The boss performs a cinematic aerial sword slam with physical knockback.

The party reduces the boss to its phase transition threshold.

The Sovereign awakens.

The second phase introduces new supernatural abilities.

The players defeat the boss or legitimately fail the encounter.

If victorious, they collect physical rewards and extract.

They return to the guild.

They turn in loot.

They purchase new skills or redeem extracted Skill Shards.

A Knight successfully learns and equips an arcane or divine ability.

The party completes the full quota campaign.

Eligible characters receive stat points.

Players allocate points into their desired attributes.

They prepare for the next campaign.

Every part of this sequence must operate through actual gameplay systems.

---

# PART AI — IMPLEMENTATION ORDER AND WORK DISCIPLINE

## 164. Required Milestones

Milestone 1:

Audit the existing project, identify dependencies, establish checkpoints, and document current defects.

Milestone 2:

Verify randomized dungeon generation and repair invalid vertical connections.

Milestone 3:

Guarantee persistent overnight expansion and validate multi-day generation.

Milestone 4:

Implement depth-dependent boss placement and verify environmental lighting rules.

Milestone 5:

Establish the shared advanced combat architecture, stamina, player posture, and accurate damage resolution.

Milestone 6:

Replace dedicated parrying with guard-based perfect timing.

Milestone 7:

Implement directional attacks, contextual attacks, and momentum calculations.

Milestone 8:

Implement dodging, perfect dodges, evasive attacks, feints, morphing, cancellations, and charged attacks.

Milestone 9:

Implement attack clashes, localized hit-stop, hyperarmor, weak points, ripostes, executions, and durability.

Milestone 10:

Create expressive full-body animations and correct hand anatomy.

Milestone 11:

Complete and validate advanced unarmed and sword combat.

Milestone 12:

Create the camp ready-up hub and functional preset selection.

Milestone 13:

Create Knight, Mage, and Priest equipment models and their starting abilities.

Milestone 14:

Implement the universal skill system, mana, magic targeting, casting, and ability HUD.

Milestone 15:

Implement the broader ability library.

Milestone 16:

Implement guild skill purchases, physical Skill Shards, and skill redemption.

Milestone 17:

Implement character statistics, campaign rewards, stat allocation, and persistent progression.

Milestone 18:

Complete the Sovereign's Phase I model, animations, attacks, and encounter behavior.

Milestone 19:

Create the cinematic phase transition and complete Phase II ability library.

Milestone 20:

Integrate environmental feedback, clean sound effects, tile-based acoustics, and visual effects.

Milestone 21:

Complete multiplayer synchronization and authoritative transactions.

Milestone 22:

Run automated generation, combat, progression, and multiplayer tests.

Milestone 23:

Perform manual gameplay and animation validation.

Milestone 24:

Correct discovered defects and repeat affected tests.

Milestone 25:

Produce final documentation and validation evidence.

## 165. Checkpoint Discipline

This is a substantial development phase.

Do not attempt to create every system simultaneously as a collection of unfinished prototypes.

Complete stable milestones before implementing dependent features.

For each milestone:

- Inspect existing functionality.
- Identify necessary changes.
- Implement.
- Compile.
- Resolve errors.
- Enter Play Mode.
- Manually inspect.
- Validate actual gameplay.
- Record results.
- Correct discovered issues.
- Create an appropriate checkpoint.

Maintain an implementation checklist.

If a genuine blocker prevents one task, continue with independent tasks where practical.

Do not repeatedly execute the same failed operation without changing the approach.

## 166. Mandatory Triple-Pass Quality Assurance

### Pass One — Technical Functionality

Validate architecture, state transitions, resource consumption, generation, collision, navigation, transactions, networking, persistence, and authoritative resolution.

### Pass Two — Visual and Audio Quality

Manually inspect models, hands, animations, environmental architecture, cinematic boss abilities, magic effects, interface presentation, sound clarity, and acoustic behavior.

### Pass Three — Integrated Gameplay

Play complete solo and cooperative campaigns.

Evaluate:

- Combat satisfaction.
- Exploration variety.
- Extraction tension.
- Boss fairness.
- Character customization.
- Hybrid builds.
- Resource management.
- Skill acquisition.
- Stat progression.
- Multiplayer reliability.

Correct discovered issues and repeat relevant tests.

Do not mark tests as passed unless actually performed.

---

# PART AJ — FINAL DELIVERABLES

## 167. Combat Deliverables

Produce:

- Unified advanced combat architecture.
- Directional attacks.
- Complete contextual attack library.
- Sprint rush attacks.
- Sliding attacks.
- Crouched attacks.
- Airborne attacks.
- Directional blocking.
- Guard-based perfect parries.
- Directional dodging.
- Perfect dodges.
- Evasive attacks.
- Feints.
- Attack morphing.
- Attack cancellations.
- Charged attacks.
- Attack clashes.
- Ripostes.
- Executions.
- Momentum-based damage.
- Player posture.
- Enemy posture.
- Stamina.
- Hyperarmor.
- Weak points.
- Localized hit-stop.
- Configurable weapon durability.
- Complete polished unarmed and sword movesets.
- Functional starting equipment combat.
- Corrected hand anatomy.
- Expressive authored animations.
- Accurate physical hit detection.

## 168. Dungeon Deliverables

Produce:

- Verified randomized initial dungeon generation.
- Meaningfully different layouts across seeds.
- Functional three-dimensional architectural modules.
- Correct vertical socket connections.
- Functional descending staircases.
- Accessible lower hallways.
- Depth-based environmental progression.
- Persistent overnight expansion.
- Preserved expedition state.
- Depth-dependent boss generation.
- Correct orange, red, and blue lighting rules.
- Generation debugger.
- Generation stress-test report.

## 169. Boss Deliverables

Produce:

- Original Sovereign boss model.
- Appropriate armor and greatsword.
- Boss rig.
- Monumental boss chamber.
- Cinematic encounter introduction.
- Full Phase I attack library.
- Aerial sword slam.
- Physical shockwave and knockback.
- Cinematic phase transition.
- Distinct Phase II appearance.
- Full Phase II ability library.
- Magical hazards.
- Boss health and posture.
- Boss weak points.
- Boss hyperarmor.
- Boss audio.
- Boss visual effects.
- Boss death animation.
- Physical boss rewards.

## 170. Camp and RPG Deliverables

Produce:

- Cooperative ready-up camp.
- Functional preset selection.
- Knight preset.
- Mage preset.
- Priest preset.
- Starting gear models.
- Equipment definitions.
- Starting abilities.
- Universal classless skill system.
- Mana.
- Casting animations.
- Magical projectile models.
- Initial ability library.
- Guild skill merchant.
- Physical Skill Shards.
- Skill redemption.
- Skills & Magic menu.
- Configurable equipped ability slots.
- Character attribute system.
- Campaign completion rewards.
- Stat allocation menu.
- Attribute respecialization.
- Persistent character progression.
- Equipment repair and merchant integration.

## 171. Documentation and Evidence

Provide:

- Created and modified file list.
- Technical architecture documentation.
- Controls reference.
- Multiplayer hosting and joining instructions.
- Character preset guide.
- Skill library documentation.
- Combat balance configuration.
- Dungeon generation statistics.
- Overnight expansion test results.
- Boss-generation statistics.
- Before-and-after character screenshots.
- Hand anatomy comparisons.
- Attack animation contact sheets.
- Boss animation contact sheets.
- Environment screenshots.
- Gameplay recordings where supported.
- Audio licensing documentation.
- Completed test results.
- Performance findings.
- Known limitations.
- Outstanding technical blockers.

---

# PART AK — NON-NEGOTIABLE REQUIREMENTS

## 172. Restrictions

Do not merely create additional animations without corresponding gameplay mechanics.

Do not create stiff, robotic, or unnatural attacks.

Do not leave the character's fingers excessively thin.

Do not conceal poor hand anatomy using gloves.

Do not use camera shake to simulate physical power.

Do not use excessive visual effects to conceal weak animations.

Do not allow attack trajectories to ignore actual physical contact.

Do not artificially enlarge the Hollow Hound's hurtboxes.

Do not require a separate parry button when perfectly timed guarding is intended.

Do not permit unlimited attack cancellation.

Do not permit infinite feints or morph chains.

Do not permit unlimited charge damage.

Do not permit permanent dodge invulnerability.

Do not permit unlimited momentum acceleration.

Do not permit permanent blocking without defensive consequences.

Do not allow infinite stun-locking.

Do not allow attacks or movement through solid geometry.

Do not use global multiplayer time freezes for hit-stop.

Do not implement weapon durability as unavoidable excessive equipment punishment.

Do not generate another flat square dungeon.

Do not generate descending stairs that lead nowhere.

Do not disguise decoration randomization as architectural generation.

Do not regenerate the entire dungeon when the players sleep.

Do not silently skip required overnight expansion.

Do not spawn bosses beside the entrance without legitimate configured exceptions.

Do not display blue boss flames unless a valid boss region exists.

Do not create a Phase II that merely increases Phase I attack speed.

Do not make cinematic boss attacks unavoidable.

Do not restrict skills permanently by starting preset.

Do not allow repeated preset selection to duplicate gear.

Do not create magic without actual casting animations and feedback.

Do not automatically permanently unlock unredeemed Skill Shards that were lost during an expedition.

Do not duplicate campaign stat point rewards.

Do not create incompatible duplicate inventories, progression systems, combat frameworks, or networking frameworks.

Do not permanently erase existing player progression without an explicitly configured gameplay rule.

Do not reintroduce muffled or excessively reverberated audio.

Do not break source-tile environmental acoustics.

Do not purchase assets or external services without authorization.

Do not copy proprietary game assets.

Do not falsely claim that gameplay, audio, animations, or multiplayer were tested when they were not.

Do not consider the project complete merely because it compiles.

Use available Blender and Unity tools to manually inspect actual results.

Continue implementing, inspecting, correcting, testing, and validating through the staged milestones until the acceptance criteria are satisfied or a genuine documented technical blocker prevents further progress.

## 173. Ultimate Objective

Transform DUNGEON into a deeply expressive cooperative fantasy extraction action RPG.

Players must be capable of developing their own fighting styles, discovering rare skills, building hybrid characters, mastering physical and magical combat, exploring randomized vertical dungeons, confronting cinematic multi-phase bosses, and making meaningful risk-versus-reward decisions.

The Ruins of Kista should feel like an increasingly dangerous living place rather than a disposable collection of procedural rooms.

Combat should feel physically believable, responsive, expressive, satisfying, and rewarding to master.

Character progression should provide long-term motivation.

Extraction should remain tense because valuable equipment, loot, and undiscovered abilities are at stake.

Multiplayer should allow friends to experience this world together reliably.

Every implemented system should contribute toward a cohesive, enjoyable, replayable game.