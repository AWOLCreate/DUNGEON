# Phase IX | Asset manifest

No Phase IX art, audio or animation assets exist yet. IX-M1 is code and data only.

| Asset | Kind | Source | In game | Inspected |
|---|---|---|---|---|
| Assets/Scripts/CreatureSenses.cs | code | written | yes | Senses suite |
| Assets/Scripts/MonsterSenses.cs | code | written | yes | Senses suite |
| Assets/Resources/Hunt/{Scavenger,Hound,Brute}.asset | data: hearing, darkSight, peripheral, reachOut | edited | yes | Senses suite |
| Assets/Editor/PhaseIXSenses.cs | test | written | test only | run |
| Art/PhaseIX/Views/Senses_Search.png, Senses_Torch.png | captures | retaken, framed on the creature | no | Torch viewed; Search not |
| Assets/Scripts/DungeonDirector.cs | code | written | yes | Director suite |
| Assets/Scripts/MonsterScavenge.cs | code | written | yes | Scavenge suite |
| Assets/Scripts/MonsterTemper.cs | code | written | yes | Temper suite |
| Assets/Resources/Hunt/*.asset | data: thief, greed, callRange, fleeAt, stalk, territory, warn | edited | yes | Scavenge, Temper suites |
| Assets/Editor/PhaseIXDirector.cs, PhaseIXScavenge.cs, PhaseIXTemper.cs | tests | written | test only | run |
| Art/PhaseIX/Views/Scavenge_Carry.png, Scavenge_Flee.png, Temper_Stalk.png, Temper_Warn.png | captures | in-engine | no | Carry, Stalk, Warn viewed |
| Art/PhaseIX/Master.md | specification as received (ends inside section 88) | saved from the conversation | no | |
| Art/PhaseIX/Hands/DungeonHands.blend | working copy of the character for hand rework | copy of Art/PhaseVIII/DungeonClash.blend | no | fists viewed in Blender's viewport: fingers hooked, not closed |
| Art/PhaseIX/light.py, Art/PhaseIX/Light/Lights.blend | Blender source for torch, lantern, glowstone | authored (headless, Phase III toolkit) | source | renders viewed |
| Art/PhaseIX/Light/{Torch,Lantern,Glowstone}.fbx + .png | meshes (381, 362, 135 vertices) and icons | exported from Lights.blend | copied into Assets/Resources/Loadout | one render each viewed |
| Assets/Resources/Loadout/{Torch,Lantern,Glowstone}.asset | item definitions | built by PhaseIXLightBuild | yes | Kit suites |
| Assets/Resources/Loadout/{Torch,Lantern}Held.prefab, {Torch,Lantern,Glowstone}Pickup.prefab | held models and world objects | built | yes | Kit suites, captures |
| Assets/Resources/Loadout/Light*.mat | project-shader materials for the imported surfaces | built | yes | Kit_LanternClose |
| Assets/Scripts/LightSource.cs | code: light kinds, rules, flame, timing | written | yes | Lights, Kit suites |
| Assets/Editor/PhaseIXLightBuild.cs, PhaseIXLight.cs, PhaseIXKit.cs, PhaseIXReach.cs | builder and tests | written | editor only | run |
| Art/PhaseIX/Views/Kit_*.png, Lights_*.png, Reach_*.png | captures | in-engine | no | see test results |
| Art/PhaseIX/Hands/DungeonHands.blend (actions AN_HoldTorch, AN_HoldLantern) | off-arm carrying poses | authored in the Blender window via live link | source | viewed in viewport |
| Art/PhaseIX/Hands/bridge.py, hold_pose.py | live link and posing script | written | tools | used |
| Assets/Resources/DungeonHold.txt | exported pose rotations (19 bones x 2 poses) | exported from DungeonHands.blend | yes | Kit suites, captures |
