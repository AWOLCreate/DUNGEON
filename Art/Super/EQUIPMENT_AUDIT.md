# Equipment audit and design (sections 7-14) - sp-equipment

## 1. What existed (master 8d8e0ff)

**Item data.** `ItemDefinition` (ScriptableObject). Hand items: 37 assets under `Resources/Armory` (21), `Resources/Loadout` (13),
`Resources/World/Hollowdeep/Tools` (3 picks). 214 item assets in total; the rest are armour, loot, shards, materials.
- Main hand (`slot MainHand`, `category Weapon`): every weapon. Off hand (`slot OffHand`): Symbol, Ward, Wooden Shield
  (category Armor) and Torch, Lantern (category Light). A main-hand item could never be carried in the off hand.
- Hand rule: a single `bool twoHanded` (true for greatswords, glaive, halberd, greataxe, battleaxes, warhammers, spears,
  bows, and the paired daggers). `paired` daggers put a twin in the left hand (`WeaponArts`).
- Inventory rule (`Inventory.Equip`): a `twoHanded` main weapon refuses any off-hand item and vice versa. Nothing else.

**Existing two-hand logic.**
- `WeaponHold` (phase-x): authored two-hand paths per moveset name (`MovesGreatsword`, `MovesSpear`, `MovesWarhammer`,
  `MovesBattleaxe`), the dagger pair and the bow. `WeaponHold.For` keys on `CombatController.Style.name`; `Joined` tells
  the first-person view the off hand is on the haft.
- `WeaponScaling`: grades S-E per attribute, family guideline when unset; Int/Faith use a flat curve. No grip term.
- `CombatMoveset`: one moveset per item (`Sword`, `MovesStaff`, `MovesMace`, `MovesGreatsword`, ...). No grip variants.
- **No global two-hand multiplier exists.** A two-handed item's numbers were simply its own numbers.

**Damage and handling (CombatController.Apply / Begin).**
`power = item.damage + run bonus + gear bonusDamage + AttributeDamage(item grades)`, then x strike `damageScale` x
bounded momentum x charge x region x contact quality x condition. Stamina `strike.stamina x item.stamina`; speed
`attack.duration / (item.speed x SwingSpeed)`; posture `item.posture`; recovery `item.recovery`; block mitigation
`Style.mitigation + bag.BlockBonus`. One calculation, no stacking, but no grip.

**Catalysts today.** `arcane`/`divine` > 0 on: Staff (Loadout, "Apprentice's Staff", arcane .2), Armory Apprentice Staff
(arcane .2), Pilgrim Scepter (divine .2), Mace (Loadout, divine .1), Symbol (off hand, divine .2), plus worn robes and
vestments (chest .1). `CastPose.Catalyst` = any arcane/divine > 0.

**Magic power today (AbilityCaster.Power).** `amount x CharacterStats.Power(school) x GearPower(bag, school)` where
`GearPower = 1 + sum of arcane (or divine) over every equipped item`, held or worn. That is a flat family multiplier on top of
the attribute curve: the double multiplier section 13 asks to replace.

**How spells checked equipment.** `AbilityRequirement` {None, Shield, MeleeWeapon, FreeHand, Unarmed}.
`FreeHand` used `CastPose.HandFree(weapon, offHand) = !weapon || Catalyst(weapon) || Catalyst(offHand) || !weapon.twoHanded && !offHand`.
No spell asked for a conduit; any catalyst counted as a free hand; a stowed or sheathed item was not considered at all.

**Keys.** G is already "drop one item" (`PlayerAttack`, `PartyActions`, listed in `AbilityBindings.Reserved`), so the spec's
suggested G / Shift+G is not available. C is free in game code (the unused template `InputSystem_Actions` lists it for Crouch;
crouch is LeftControl).

## 2. Design

**Hand rule (section 7).** `ItemDefinition.handRule` {Auto, OneHanded, Versatile, TwoHanded}; Auto derives
(`Grips.Derived`): `twoHanded`, `paired` or bow -> TwoHanded; rapier and mining picks -> OneHanded (small handles); other
swords, maces, axes, polearm-class one-handers (staffs, scepter) -> Versatile; off-hand pieces and lights -> OneHanded.

**Grip profiles (section 9).** `GripProfile` (oneHand, twoHand on the item; immutable data) with every section 9 field:
damage, Str/Dex grade override, attack speed, stamina, posture, guard, knockback, critical, execution, charge, recovery,
reach, hyperarmor, parry, movement, combo set (moveset), animation (WeaponHold hold), conductivity, manifestation overrides.
Until `profilesAuthored` is set, profiles are derived (`Grips.Default`): the one-handed profile is all 1 (today's numbers);
the two-handed profile takes the section 9 table row for the item; a two-handed-only item's base is its two-handed profile,
applied once. Runtime state is per item instance (`LootItemData.offHand`, `twoHands`, `sheathed`), never on the asset.

**One calculation (EquipmentStats).** `HeldStats` = item base x profile, once. When a grip brings another combo set the
set's average strike scale, duration, stamina, posture scale and the moveset's mitigation are folded back, so the
profile's percentages are what the player gets on average while each strike keeps its own timing.
`EquipmentStats.Strike` writes the blow out: `base x grip + STR + DEX + INT + FTH + run + gear`. CombatController reads
`Held` for damage, stamina, speed, recovery, posture, knockback, guard and parry.

**Grip switching (section 8).** `HandGrip` (on every CombatController). Key C (main) / Shift+C (off); gamepad D-pad up (main) /
down (off), turnable to left/right (`GripBindings.RebindPad`); rebindable
(`GripBindings`, PlayerPrefs, refuses keys in use). The shifted chord only ever fires the off hand.
- Pair -> main two-handed: off-hand item stowed (sheathed). Again -> pair.
- Pair -> off two-handed (only an off-hand *weapon*, i.e. a staff carried there): main stowed, the staff becomes the
  active weapon. From there main grip -> main two-handed (staff stowed).
- One swap point: flags change once, then `Inventory.GripCommit` (one Refresh). The body then gets the usual change-of-gear
  moment (`CombatPhase.Switching`, 0.31 s) during which nothing strikes, guards or casts.
- Accepted only from a free body (`CanInteract && CanChangeGear`, no cast pending, not casting); otherwise buffered 0.35 s
  then dropped. Cooldowns, stamina, health and items are never touched.
- Stowed gear keeps its weight and hangs at its own stow point (`ItemDefinition.stow`, Auto = `Stows.Point`): staffs, spears,
  bows, great weapons and shields across the back (`BackCarry` socket), daggers, picks, wands, books, orbs, gauntlets and lights
  on the belt, swords, maces and axes at the hip (`MeleeContact.PlaceStowed`). Lights out, colliders off; `Inventory.Refresh`
  already skips sheathed items for defence/guard/damage; `Shielded` now ignores a stowed shield.
- Equip/unequip in either hand returns both hands to the pair (`Inventory.Regrip`), restoring only what is still equipped.
- A two-handed-only item refuses the grip and still refuses any off-hand item.

**Magic Conduit (sections 11-13).** `ItemDefinition.conduit` (`ConduitKind`); derived for unmigrated items from the catalogue.
Conductivity is absolute per grip on the profile. Affinity comes from the old arcane/divine values; off-affinity casting
uses 80% of the conductivity. Spell power multiplier (for casting to apply): `1 + attributeShare x conductivity + worn
gear flat bonus` (`EquipmentStats.SpellPower`). Held conduits no longer add their flat arcane/divine.

**Spell requirement (section 12).** `SpellConduits.Need`: None / AnyConduit / Specific (independent of `AbilityRequirement`,
which still describes the hands). Resolver (`EquipmentCasting.Resolve` behind `CastingContext.Resolve`): hand requirement
first, then the best compatible conduit actually in hand (never both hands summed; equal footing -> off hand), then
manifestation. None-spells use the better of unaided (100%) and a held conduit. Stowed conduits are named as the reason.

**Manifestation (section 14).** Spell default from targeting; item+grip overrides (`ManifestationOverride` with radius,
speed, range, linger) on the profile. Fireball today: apprentice staff one hand = projectile; braced (two hands) = area,
1.5x blast, 0.85x speed; blessed Mace = melee arc at 0.15x range; Holy Symbol = projectile 0.7x blast, 1.5x speed;
Pilgrim Scepter = area 1.2x with a 3 s linger. `EquipmentCasting.Delivery(actor, spell)` gives the scales.

**Grip movesets (section 10).** Every grip has its own move list; two-handed sets run on newly authored clips
(`Art/PhaseVIII/grips.py` -> `DungeonGrips.bytes`, registered in `DungeonGait`'s bank list) with WeaponHold two-hand paths:
- Sword family two hands (`MovesSwordTwo`): descending diagonal, rising cut, overhead finish, heavy plunge thrust.
- Longsword: one hand (`MovesLongsword`) horizontal cut, reverse cut, thrust, parry window x1.2; two hands
  (`MovesLongswordTwo`) diagonal, rising, overhead, crown heavy, guard x1.25 (reinforced deflection).
- Katana: one hand (`MovesKatana`) drawing cut, return cut, thrust, iai heavy; two hands (`MovesKatanaTwo`) flowing cuts with
  posture x1.25.
- Mace / scepter two hands (`MovesMaceTwo`): planted rotational cleave, back wheel, crushing blow.
- Staff two hands (`MovesStaffTwo`): jab, right and left swings, sweep (quarterstaff), hands 0.46 m apart on the haft.
- One hand: spear (`MovesSpearOne`, guarded thrusts, reach x0.85), battle axe (`MovesAxeOne`), war hammer (`MovesHammerOne`),
  single dagger (`MovesDaggerOne`).
A grip's set never adds a hidden bonus: averages fold back to the profile (GripCheck "22/22 grip combo sets").
Fallbacks: idle/traversal/dodge/execution/casting poses are the moveset's own.

**Starting values (Decision rule 2).** The section 9 table and section 13 conductivities are `Resources/GripTuning.asset`
(`GripTuning`, Inspector-editable). Derived profiles read it live; migrated items carry their own editable profiles.

**Migration.** `EquipmentMigration.Run` has been run: every hand item (47) carries an explicit hand rule, conduit kind,
stow point and both profiles; held-conduit descriptions now state their Magic Conductivity (no flat bonus).

## 3. Decisions applied and remaining deviations
- Spears, battle axes and war hammers are Versatile (lead decision): two hands is their authored base, once; one hand is the
  section 9 row taken back off (1/(1+x)), STR grade -1, with its own one-handed move list. Glaive, halberd, greataxe stay
  two-handed. A spear in one hand goes beside a shield.
- New Magic Conduit items (Resources/Loadout/Conduits, sold by the guild shop by value): Ashwood Wand (wand 100/-), Bound
  Grimoire (100/115, Fireball sustained), Crystal Orb (95/115, slow long-range orb), Ironbound Greatstaff (-/145, area 1.8x),
  Temple Chime (100), Carved Talisman (90), Saint's Relic (105), Runic Gauntlet (85, melee burst), Stormglass Spear (enchanted
  spear 80/90). Every Specific requirement is now met: summon_wraith <- grimoire/staff/greatstaff; singularity <- staff/
  greatstaff/orb; resurrection <- seal/scepter/chime/talisman/relic. Models are kitbashed from the shared materials.
- Iron Dirk: a single one-handed dagger beside the paired Twin Fangs.
- Pilgrim Scepter 90/100 accepted. Blessed Mace mapped to the enchanted sword row (75/85).
- Braced shields (pass 3, R7.19/R10.9): shields with a block share of at least GripTuning.braceFrom (0.08: the Ward, the
  Wooden Shield) are medium shields and versatile; from towerFrom (0.18) a tower shield (new Iron Tower Shield,
  Loadout/Shields). Shift + the grip key braces the shield in both hands through HandGrip's off-hand path (the main
  weapon is stowed and given back on return). While braced CombatController takes the shield's two-handed profile:
  its set (MovesShieldBrace / MovesTowerBrace: held BraceStance and BraceGuard poses from DungeonGrips, no parry, guard
  arc 150/170, block effort and pressure lowered for a steadier guard), its guard factor on the shield's block share
  (x1.3 / x1.45) and its gait (x0.72 / x0.6). The set's strikes are the shield charge (ShieldCharge clip): a committed
  strike from the shield arm, one forward rush (ShieldBrace, 6.5 / 5.2 m/s, decaying with the body's impulses), posture
  pressure x3 (x the profile's charge factor), light damage, and the shield covers the front until recovery. All brace
  numbers are GripTuning brace rows (Inspector) seeded into each shield's two-handed profile. Hands are full while braced.
- Pass 3 items: Oakheart Staff (standard staff 100/120), Archmage's Staff (115/140, INT grade up, Rare), Emberbrand
  (enchanted sword 75/85). Sold by the guild shop by value; the dungeon's random arms list (DungeonFixtures.Armory) is
  unchanged; pass 4 puts them in deeper chests (below).
- Pass 4 (sp/equipment4): dungeon loot. DungeonFixtures.Arcana lists the nine conduit items, the Oakheart Staff, the
  Archmage's Staff and Emberbrand, each opening from a room depth: Ashwood Wand and Carved Talisman from the gate, Temple
  Chime 0.1, Bound Grimoire and Crystal Orb 0.25, Saint's Relic and Oakheart Staff 0.3, Emberbrand 0.35, Runic Gauntlet
  0.5, Stormglass Spear 0.55, Ironbound Greatstaff 0.6, Archmage's Staff 0.8. A chest that rolled no weapon holds one
  of those open to its depth with chance 6% rising to 20% at the deepest (ArcanaChance), forged and veiled like any
  chest find. The roll runs on its own stream seeded from the chest's existing rolls, so the Armory/Wardrobe rolls,
  every room's other contents and the saved-seed layout are unchanged; ArmsCheck, PhaseIXArms and PhaseIIITest.Gear
  encode the six-family Armory list, which is unchanged, so no expectation needed a reason line. BraceCheck measures it
  (3000 rolls each at depth 0.05 and 0.95). Massive greatshields: not applicable - no greatshield item exists.
- Pass 4 captures (BraceCheck, Logs/Combat/Brace in the Unity copy; viewed): braced Ward stance and guard, braced tower
  guard (front, side, first person) and the shield charge (wind-up, drive, contact; side, and first person at contact).
  Fixed from them: the tower shield was the round Ward scaled 1.4 (now a tall iron-rimmed board, about 0.55 x 1.03 m, on
  the Ward's strap and boss); first person showed the braced shield edge-on in the lower-left corner with the other fist
  closed on nothing (FirstPersonViewModel now holds it face-on, low and left, centre of view clear, the weapon hand
  pressed in beside the shield hand); the charge's rush now ends when the shield's contact lands. Remaining: the trial
  hound is frozen with its snout at the shield, so at contact its head still passes into the shield (no knockback
  while frozen; the head lies outside its collider) - live-play look unverified.
- CastingContext.Changed is raised from CombatController's gear refresh whenever what the hands hold or how changes
  (equip, unequip, drop, break, grip, brace), exactly once; HandGrip no longer raises it itself.
- Critical, execution, charge and hyperarmor profile values are data only until executions/charge read them.
- Pass 5 replaces the last line above: the charge rate is read by the charge gather (R9.9); critical and execution by
  CombatExecution, hyperarmor by HitReaction (inspection).

## 4. Pass 5 (sp/equipment5): content built and rows closed

Trial: `EquipFiveCheck.Run` (Assets/Editor/EquipFiveCheck.cs), one result line per ledger row, all prefixed `EQUIP5`.
Builder: `GripArmsBuild.BuildFive` (Assets/Editor/GripArmsFive.cs); asset GUIDs and existing equipment ids are kept.

Built:
- One hand only (R7.7): Iron Claws `dungeon.fist.claws` (raking blows, bleeding) and Iron Cestus `dungeon.fist.cestus`,
  with the sets MovesClaws / MovesFist (boxing clips, the right hand's blows sweep the weapon).
- Two hands only (R7.21): Colossal Blade `dungeon.colossal.blade` (MovesColossal, Strength 9) and Zweihander
  `dungeon.zweihander` (MovesZweihander, Strength 7). Both take the greatsword's authored hold (WeaponHold aliases).
- Two hands only (R7.24): Bulwark Greatshield `dungeon.shield.greatshield` (blockBonus .32 >= GripTuning.greatFrom .28:
  always braced, MovesGreatBrace, guard x1.60, gait x0.50, Strength 7) and Heavy Crossbow `dungeon.crossbow.heavy`
  (spanned at its own pace, holds without stamina, shoots Crossbow Bolt `dungeon.Bolt`, Strength 6). Both in the
  starting armoury (starterCost) and in dungeon chests (DungeonFixtures.Rarities, depth-gated, own random stream; a
  crossbow comes with two bundles of bolts). The Armory loot array is unchanged.
- Versatile (R9.18): Bastard Sword `dungeon.sword.bastard`, MovesBastard / MovesBastardTwo; the bastard row is what a
  blow comes out at (+25/0/+30/+10/+25, measured through the sets with the fold-back).
- Enchanted sword (R10.8): the Emberbrand's one-handed set MovesEmberOne (quick magical cuts) and two-handed set
  MovesEmberTwo (committed elemental cleaves); its edge now burns (Burning, 20 %).
- Book and orb in both hands (R14.16/R14.17): grip-book clips BookRead (one hand holds the book, the other turns its
  pages, a 48-frame loop), BookGuard and OrbFrame (Art/PhaseVIII/grips.py, sheets in Art/PhaseVIII/GripsViews);
  sets MovesGrimoireTwo / MovesOrbTwo written into the authored two-handed profiles. DungeonHands.bytes is not edited.
- Orb steering (R14.11): ManifestationOverride.steer (deg/s); the Crystal Orb's Fireball steers 40 deg/s in one hand,
  60 in two (GripTuning.orbSteer). OrbSteer (own MonoBehaviour, added by CombatShield.NoteHands while a steering conduit
  is held) turns the caster's own projectiles toward the camera's aim point. It reads SpellEffect's private
  direction/caster/ability/power/mode fields by reflection: casting is asked to expose them (see requests).
- Explicit casting hand (R12.10): Ctrl + grip key cycles best / main / off (EquipmentCasting.Choose/CycleHand); the
  chosen hand wins when its conduit accepts the spell.
- 51D grip-only Strength allowance (R51D.1): Grips.StrongEnough / AllowanceOnly / Reserves, GripTuning.twoHandStrength
  1.25. A weapon whose need is met only by Strength x 1.25 may be equipped in both hands and is kept so (one hand and an
  off-hand item refused); no stat, scaling or unlock comes of it.
- Per-conduit casting traits (R13.14): GripProfile manaCost, castSpeed, channel, healing, duration per grip, defaults per
  conduit kind (Grips.TraitDefault), written into the authored conduits. The mana price is paid (GearEffects.Mana x
  EquipmentCasting.ManaPrice). Cast pace, channel efficiency, healing and duration are exposed by
  EquipmentCasting.Traits(actor, spell) for casting to apply in AbilityCaster (casting-owned; requested).
- Carrying vs operating (R7.26/R7.29): Handling classifies Operate / CarryOneHand (small throwables) / CarryBothArms
  (unslotted things of 8 weight or more: Cargo, Thick Hide, Ornate Relic) / Packed; Grips.Rule reads it for unslotted
  items. Hauling (own MonoBehaviour): the grip key with both hands empty takes up the heaviest cumbersome thing, again
  sets it down; while hauled the hands are not free (no cast), no blow, no guard, no hand item may be equipped, the
  gait is x0.6, the stance is MovesHaul (OrbFrame arms) and a crate is shown in the arms.
- Reach (R9.10): MeleeContact's reach cap reads the grip's effective reach (Held.reach) instead of the raw item reach.
- Charge (R9.9): the charge gather runs at the grip's charge rate; versatile weapons gather 1.2x faster in two hands
  (GripTuning.twoHandCharge, written into authored versatile weapons).
- Inspector (R14.20-22): the grip columns are built by ItemDefinitionEditor.Rows (also logged by the check as
  `EQUIP5 INSPECTOR`), now with hand targets (authored path or stance, sweep span, stow point), charge/poise and the
  casting traits. No screenshot: the person's display rule forbids a windowed editor; the rows are the capture.
- Coverage (R10.2, R51E.3): Art/Super/EQUIPMENT_COVERAGE.md, generated by the check, one row per handheld item and
  grip with the set, what it covers, modifiers, conduit and the execution variant; fallbacks flagged.
- Exotic equipment (R51D.4): Bone Scythe `dungeon.exotic.bonescythe` (two hands, wide reaping sweeps, bleeding) and
  Mirrored Buckler `dungeon.exotic.buckler` (one hand only, never braced).

### 51D.4 extension points (spells, factions, hazards are owned by other workers)
- Exotic equipment: add an ItemDefinition under Resources/Loadout (copy a neighbour in GripArmsFive's `Like`), give it a
  moveset (GripArmsBuild.Moves / Rename), a hand rule (or leave Auto: Grips.Derived), a GripTuning row if versatile, and
  an entry in DungeonFixtures.Rarities with the depth it opens from. A WeaponHold alias gives it an authored hold.
- Exotic conduit deliveries: a ManifestationOverride on the conduit's grip profile (spell id or empty for all) changes
  delivery, radius, speed, reach, linger and steering without code; GripProfile trait fields tune price and pace.
- Exotic spells (casting): AbilityLibrary entry plus SpellConduits.specific (which conduit kinds may cast it) and a
  SpellConduits.Default delivery; an item can teach it through ItemDefinition.teaches.
- Factions (ecology): MonsterDefinition.tribe plus StatusTuning.resist rows (per-tribe status defence; claws and the
  scythe's bleeding already meet the Brute's half-time hide).
- Hazards (traps): a trap mechanism with states; equipment hooks are StatusBearer.Apply (status from a hazard) and
  Hauling (a hazard may make a hauled load fall: Hauling.SetDown).
