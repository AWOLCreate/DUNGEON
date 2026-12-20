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
