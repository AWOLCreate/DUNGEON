# DUNGEON: 49 items with newer models than the Halfway package

The Halfway package was built from commit 3728eda. These 49 weapons, shields and carried items were remodelled after that. All of them are on GitHub `master` (checked at commit b09acffb): https://github.com/AWOLCreate/DUNGEON

**What is needed:** the hold (ready, guard, strikes, first person) and the put-away place of each item, checked and retuned on the newer model and the Halfway body. Please send back only settings and code (`WeaponHold.cs`, `StowSeat.cs`, `gripOffset`, `gripEuler`, `gripRoll` in the item's `.asset`), as a patch against b09acffb plus the Halfway package. Please do not send back weapon models or prefabs: the ones on `master` stay.

**About the models**
- Each held prefab now shows the mesh in `Assets/WeaponArt/<Name>/<Name>.fbx` (`<Name>`, and `<Name>_LOD1` for distance).
- They were fitted to the old models: length within 3%, same grip point. Thickness and the shape of heads, guards and hilts can differ.
- Iron Dirk and Iron Daggers share one model.
- **Iron Claws** is the only item both sides changed. On `master` its blades are spread along the model's X axis. The package turned the claw so they spread along Z. On the PC the newer mesh has been turned 90 degrees about Y, moved by (0.008, 0.01, 0.012) and scaled (1.35, 1, 1.08) to suit the package's hold. This is a calculation and has not been looked at in Unity.
- On the PC, `WeaponHold.cs`, `WeaponFamilies.cs` and `FirstPersonViewModel.cs` also have newer code than 3728eda: a raised shield guard, bow aiming, and arrow spread without aiming. It is on `master` too, and must be kept.

| Item | Newer model | Held prefab | Item settings |
|---|---|---|---|
| Apprentice Staff | `ApprenticeStaff/ApprenticeStaff.fbx` | `Starter/ApprenticeStaffModel.prefab` | `Armory/ArmoryApprenticeStaff.asset` |
| Apprentice's Staff | `Staff/Staff.fbx` | `Loadout/StaffModel.prefab` | `Loadout/Staff.asset` |
| Archmage's Staff | `ArchmageStaff/ArchmageStaff.fbx` | `Loadout/Conduits/ArchmageStaffModel.prefab` | `Loadout/Conduits/ConduitArchmageStaff.asset` |
| Ashen Greatsword | `Greatsword/Greatsword.fbx` | `Loadout/GreatswordModel.prefab` | `Loadout/Greatsword.asset` |
| Ashwood Wand | `Wand/Wand.fbx` | `Loadout/Conduits/WandModel.prefab` | `Loadout/Conduits/ConduitWand.asset` |
| Bastard Sword | `BastardSword/BastardSword.fbx` | `Loadout/BastardSwordModel.prefab` | `Loadout/BastardSword.asset` |
| Bearded Axe | `Battleaxe/Battleaxe.fbx` | `Loadout/BattleaxeModel.prefab` | `Loadout/Battleaxe.asset` |
| Bone Scythe | `BoneScythe/BoneScythe.fbx` | `Loadout/Exotic/BoneScytheModel.prefab` | `Loadout/Exotic/BoneScythe.asset` |
| Bound Grimoire | `Grimoire/Grimoire.fbx` | `Loadout/Conduits/GrimoireModel.prefab` | `Loadout/Conduits/ConduitGrimoire.asset` |
| Bulwark Greatshield | `Greatshield/Greatshield.fbx` | `Loadout/Shields/GreatshieldModel.prefab` | `Loadout/Shields/Greatshield.asset` |
| Carved Talisman | `Talisman/Talisman.fbx` | `Loadout/Conduits/TalismanModel.prefab` | `Loadout/Conduits/ConduitTalisman.asset` |
| Colossal Blade | `ColossalBlade/ColossalBlade.fbx` | `Loadout/Greatswords/ColossalBladeModel.prefab` | `Loadout/Greatswords/ColossalBlade.asset` |
| Crystal Orb | `Orb/Orb.fbx` | `Loadout/Conduits/OrbModel.prefab` | `Loadout/Conduits/ConduitOrb.asset` |
| Emberbrand | `Emberbrand/Emberbrand.fbx` | `Loadout/Conduits/EmberbrandModel.prefab` | `Loadout/Conduits/ConduitEmberbrand.asset` |
| Gravel Maul | `Warhammer/Warhammer.fbx` | `Loadout/WarhammerModel.prefab` | `Loadout/Warhammer.asset` |
| Holy Symbol | `Symbol/Symbol.fbx` | `Loadout/SymbolModel.prefab` | `Loadout/Symbol.asset` |
| Iron Battleaxe | `IronBattleaxe/IronBattleaxe.fbx` | `Starter/IronBattleaxeModel.prefab` | `Armory/ArmoryIronBattleaxe.asset` |
| Iron Broadsword | `IronBroadsword/IronBroadsword.fbx` | `Starter/IronBroadswordModel.prefab` | `Armory/ArmoryIronBroadsword.asset` |
| Iron Claws | `Claws/Claws.fbx` | `Loadout/Fist/ClawsModel.prefab` | `Loadout/Fist/Claws.asset` |
| Iron Daggers | `IronDagger/IronDagger.fbx` | `Starter/IronDaggerModel.prefab` | `Armory/ArmoryIronDagger.asset` |
| Iron Dirk | `IronDagger/IronDagger.fbx` | `Starter/IronDaggerModel.prefab` | `Loadout/Dirk.asset` |
| Iron Glaive | `IronGlaive/IronGlaive.fbx` | `Starter/IronGlaiveModel.prefab` | `Armory/ArmoryIronGlaive.asset` |
| Iron Greataxe | `IronGreataxe/IronGreataxe.fbx` | `Starter/IronGreataxeModel.prefab` | `Armory/ArmoryIronGreataxe.asset` |
| Iron Greatsword | `IronGreatsword/IronGreatsword.fbx` | `Starter/IronGreatswordModel.prefab` | `Armory/ArmoryIronGreatsword.asset` |
| Iron Halberd | `IronHalberd/IronHalberd.fbx` | `Starter/IronHalberdModel.prefab` | `Armory/ArmoryIronHalberd.asset` |
| Iron Katana | `IronKatana/IronKatana.fbx` | `Starter/IronKatanaModel.prefab` | `Armory/ArmoryIronKatana.asset` |
| Iron Longsword | `IronLongsword/IronLongsword.fbx` | `Starter/IronLongswordModel.prefab` | `Armory/ArmoryIronLongsword.asset` |
| Iron Mace | `IronMace/IronMace.fbx` | `Starter/IronMaceModel.prefab` | `Armory/ArmoryIronMace.asset` |
| Iron Rapier | `IronRapier/IronRapier.fbx` | `Starter/IronRapierModel.prefab` | `Armory/ArmoryIronRapier.asset` |
| Iron Sabre | `IronSabre/IronSabre.fbx` | `Starter/IronSabreModel.prefab` | `Armory/ArmoryIronSabre.asset` |
| Iron Scimitar | `IronScimitar/IronScimitar.fbx` | `Starter/IronScimitarModel.prefab` | `Armory/ArmoryIronScimitar.asset` |
| Iron Shortsword | `IronShortsword/IronShortsword.fbx` | `Starter/IronShortswordModel.prefab` | `Armory/ArmoryIronShortsword.asset` |
| Iron Spear | `IronSpear/IronSpear.fbx` | `Starter/IronSpearModel.prefab` | `Armory/ArmoryIronSpear.asset` |
| Iron Sword | `IronSword/IronSword.fbx` | `Starter/IronSwordModel.prefab` | `Armory/ArmoryIronSword.asset` |
| Iron Tower Shield | `TowerShield/TowerShield.fbx` | `Loadout/Shields/TowerShieldModel.prefab` | `Loadout/Shields/TowerShield.asset` |
| Iron Warhammer | `IronWarhammer/IronWarhammer.fbx` | `Starter/IronWarhammerModel.prefab` | `Armory/ArmoryIronWarhammer.asset` |
| Ironbound Greatstaff | `Greatstaff/Greatstaff.fbx` | `Loadout/Conduits/GreatstaffModel.prefab` | `Loadout/Conduits/ConduitGreatstaff.asset` |
| Mirrored Buckler | `MirroredBuckler/MirroredBuckler.fbx` | `Loadout/Exotic/MirroredBucklerModel.prefab` | `Loadout/Exotic/MirroredBuckler.asset` |
| Oakheart Staff | `OakheartStaff/OakheartStaff.fbx` | `Loadout/Conduits/OakheartStaffModel.prefab` | `Loadout/Conduits/ConduitStaff.asset` |
| Pilgrim's Mace | `Mace/Mace.fbx` | `Loadout/MaceModel.prefab` | `Loadout/Mace.asset` |
| Pilgrim's Scepter | `PilgrimsScepter/PilgrimsScepter.fbx` | `Starter/PilgrimsScepterModel.prefab` | `Armory/ArmoryPilgrimScepter.asset` |
| Saint's Relic | `Relic/Relic.fbx` | `Loadout/Conduits/RelicModel.prefab` | `Loadout/Conduits/ConduitRelic.asset` |
| Stormglass Spear | `StormSpear/StormSpear.fbx` | `Loadout/Conduits/StormSpearModel.prefab` | `Loadout/Conduits/ConduitStormSpear.asset` |
| Temple Chime | `Chime/Chime.fbx` | `Loadout/Conduits/ChimeModel.prefab` | `Loadout/Conduits/ConduitChime.asset` |
| Twin Fangs | `Dagger/Dagger.fbx` | `Loadout/DaggerModel.prefab` | `Loadout/Dagger.asset` |
| Warden's Spear | `Spear/Spear.fbx` | `Loadout/SpearModel.prefab` | `Loadout/Spear.asset` |
| Ward | `Ward/Ward.fbx` | `Loadout/WardModel.prefab` | `Loadout/Ward.asset` |
| Wooden Shield | `WoodenShield/WoodenShield.fbx` | `Starter/WoodenShieldModel.prefab` | `Armory/ArmoryWoodenShield.asset` |
| Zweihander | `Zweihander/Zweihander.fbx` | `Loadout/Greatswords/ZweihanderModel.prefab` | `Loadout/Greatswords/Zweihander.asset` |

Model paths are under `Assets/WeaponArt/`, the others under `Assets/Resources/`.

**Not on this list, because the model has not changed since 3728eda:** Runic Gauntlet, Iron Cestus and Heavy Crossbow (the package's new models are used), Yew Longbow, Wooden Bow, Miner's Pickaxe, Reinforced Pickaxe, Hollowsteel Rock Breaker, Wayfarer, Horn Lantern, Pitch Torch.
