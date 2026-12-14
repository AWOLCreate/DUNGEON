# DUNGEON | The Weighing Hall

## Play

Open Assets/CharacterValidation/HuntingGround.unity and enter Play Mode. The first encounter starts automatically. This scene is for the Editor, not the startup scene. Its inventory does not persist into the run. Loot and equipment are not reissued when changing opponents. The sword is on the floor to the left; turn around for the valuables bench. A chest is scenery, not a collectible.

| Reset / start | Trial |
|---|---|
| F1 | One Dungeon Scavenger |
| F2 | Three Scavengers |
| F3 | One Hollow Hound |
| F4 | Two Hounds |
| F5 | One Grave Brute |
| F6 | Brute and two Scavengers |

- Left mouse: attack. Right mouse: hold guard. Tap X to try a parry. Holding X cannot renew it.
- F: take targeted loot. I: inventory and equipment. Q: draw or stow. G: drop. V: change view.
- Teal warning: eligible with current equipment. Orange: block or avoid as indicated. An orange Dodge warning cannot be blocked. X needs a fresh press from idle or ready. Release guard before parrying. Attacking, changing gear, being staggered, crouching, sliding, interacting with a door or using the menu are incompatible.
- After death settles, aim at the corpse near its hips and tap E. Stay close and still. Damage, attacking, opening the pack or leaving interrupts the transaction. Only a completed carve spawns physical items. Collect selectively with F.
- F7: player and engaged-monster diagnostics. Enable Scene gizmos for range, vision, navigation and active socket. F8: existing enemy toggle. Harvest results are in the Unity console.
- In normal play enter DungeonScene via the caravan. The generated dungeon uses the same definitions, excludes the caravan safe radius, places the Wayfarer near an early cache, and places the Brute deeper in. Extract to camp before visiting the guild. The usual day and quota restrictions still apply.

## Content and balance

| Creature | HP / speed | Attacks | Carve | Guaranteed / optional |
|---|---|---|---|---|
| Scavenger | 60 / 3.5 | Swing 10, Reverse 10, Overhead 18 | 1.55 s | Ear / Fang 65% (1-2), Hide 45% |
| Hound | 85 / 5 | Bite 12, Lunge 20, Swipe 12 | 2 s | Hollow Fang / Beast Hide 75%, Claw 45% (1-2) |
| Brute | 220 / 2.2 | Crush 25, Backhand 25, Smash 40, Drive 32 | 2.8 s | Horn / Thick Hide 85%, Bone 70% (1-2) |

Base values precede run scaling. Existing guild rules determine actual payment, not an item's displayed face value. All 14 portable goods use the brief's base weights and values. IDs are hunt.<asset key>. The chest has no item definition.

- Boxing deflects Swing, Reverse and Swipe. An active sword also parries Overhead, Bite, Crush, Backhand and Drive. Lunge and Smash are neither parryable nor blockable.
- CombatMoveset controls startup (0.05 s), window (0.18), miss (0.45), success (0.15), interval (0.60) and frontal arc (120 degrees). MonsterStrike.opening controls enemy stagger (1.2 s, Brute 0.7). Successful deflection consumes one hit before Health changes. The counter is not automatic.
- MonsterBrain selects a move based on distance, facing, available space, weights, prior choice, cooldown and shared commitment limit. NavMesh paths guide local capsule sweeps. The same normalized clock samples the Generic FBX clip and sweeps its socket. No passive contact damage. Do not rename a socket or the part after the vertical bar in a clip name without changing the definition.
- Edit Assets/Resources/Hunt/{Scavenger,Hound,Brute}.asset for tuning. Keep at least one valid guaranteed harvest entry. HuntSpawner defaults to one wave with no respawn. Production spawning comes from DungeonGenerationDirector; scene trials come from HuntArena. The legacy EnemyAI is retained as a fallback, not run alongside a pack.

## Asset map

- Editable source: Scavenger/Scavenger.blend, Hound/Hound.blend, Brute/Brute.blend, Loot/Spoils.blend, DUNGEON_Parry.blend. Select Rig and use the Action Editor to inspect clips. Blender authoring, export, review and measurement tools are in this directory. Before/ holds a pre-change backup.
- Assets/Bestiary: 3 animated FBXs, 15 static FBXs and 15 transparent icon renders. Assets/Resources/Hunt: creature, item and chest prefabs, definitions, lit materials. Assets/Resources/DungeonCombat.bytes: previous bank extended with BoxParry and SwordParry. No changes to the player skeleton or player prefab.
- Runtime additions: MonsterDefinition, MonsterBrain, MonsterMotion, HuntCue, HuntSpawner, HuntArena. Extended CombatController, CombatMoveset, PlayerAttack, Health, Carvable, DungeonGenerationDirector, DungeonTrap, RunManager. Inventory, SellZone and CaravanZone remain the owners of their existing transactions.
- Assets/Editor/PhaseIII*: batch build, import probe and Play Mode test harnesses. Run builders only in a disposable project as they regenerate assets and overwrite tuning. Re-test with Unity batch mode -executeMethod PhaseIIITest.Arena, .Volumes, .Movie, .DefenseLab or .Dungeon, one method per launch without -quit. Each exits at completion.
- [Unity capture](Hunt.mp4) is a silent observation-camera recording of the Scavenger trial, then half and quarter speed, not a first-person HUD recording. Unity/ contains capture stills. Attack sheets: [Scavenger](Scavenger/Review.png), [Hound](Hound/Review.png), [Brute](Brute/Review.png). Rows: six views, attacks in table order, run, death.

## QA

Unity 6000.4.1f1 in .MotionTest, not the user's active scene. Automated Play Mode scenarios use the player prefab and live components. They invoke input methods directly, place participants and exercise sections of the loop separately. No claim of an uninterrupted manual playthrough.

1. Technical: tested each attack alone against the live player. All ten telegraphed, made one contact, and applied expected damage. A two-unit Dense Bone stack survived a CaravanZone snapshot and repeated restore call without duplication. Fixes included 100x collider scaling, early placement before physics synchronization, range oscillation, and mixed-pack deadlock.
2. Visual: reviewed Blender multi-angle sheets and Unity captures. Corrected Scavenger foot/arm influence leakage and collar, Hound shoulder and lunge, Brute body pitch and resting height. Per-species Checks.json measures every integer action frame (485 + 427 + 630), not every possible blended runtime pose. All rigs have UVs, no unweighted vertices, maximum four influences, normalized to within 0.000001. The lowest point in all three dead poses is zero at four decimal places.
3. Integrated: six packs spawned with reset and contact checks. The three single opponents died from real sword contacts, settled, and yielded guaranteed materials. Ear + Hollow Fang + Brute Horn + Ornate Relic yielded 154 quota and 69 gold at default rates; remaining carried weight was 4 lb. The Scavenger replay exercised both parry types, jab, equipment switch, kill, interrupted carve, claim exclusion, pickup, drop and sale. Separately, a generated dungeon's Gold Coin Pouch survived CampScene and GuildScene and sold for 15 face value on the scene tray. That test uses manager travel, advances the day if necessary, and positions the player at the tray.
4. Regression: CombatLabCheck reported 147 checks with no failures. PhaseReview.Low reported zero failures. The defense lab checks line of sight, pursuit memory, eligibility, wrong timing, direction, second hit, gear changes, recovery locks, camera angle/FOV, capacity and stacking.

## Remaining limitations

- Prototype animation, not final art sign-off. The strongest local edge stretch is still in the Hound swipe. Small edges at maximum shoulder flexion and some stance changes need further polish. Local steering uses forward gait clips for some lateral movement; no runtime paw locking. No mesh self-intersection certification or full manual all-speed, all-angle playback of every clip.
- A shared NavMesh plus creature-sized clearance checks prevents taking tight openings but does not bake independent large-agent paths. Complex layouts can need alternate routes. This is not exhaustive seed, deadlock, performance or multiplayer validation.
- Play Mode from a copied project, not a packaged build or hardware input test. No full caravan-door-to-guild run using only keyboard and mouse. Editor logs also contain an unrelated UnityEditor.Search.SearchDatabase indexing exception during startup and existing deprecated API warnings. Blender reported restricted thumbnail/extension cache writes; source saves and FBX exports succeeded.
