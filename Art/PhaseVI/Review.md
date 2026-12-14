# Ruins of Kista | playable integration and QA

**Scope.** This is a first playable destination, not a final production sign-off. Development used the existing Dungeon project and isolated Unity 6000.4.1f1 Play Mode copy (.MotionTest). No open scene was saved over. Camp and dungeon content is instantiated at runtime. Before/ contains the pre-change CampScene, DungeonScene, Scripts, Editor, Hunt and Resonance snapshot.

## Try it

1. Open CampScene and press Play. Approach the candlelit table a little forward and right of spawn. Click it or the existing dungeon travel control, select The Ruins of Kista and confirm. Cancel or Escape closes the map. The current destination has no fare.
2. From the caravan, head forward to the paired statues and hold E on the gate. Take the Wayfarer in the court. Follow orange flames, explore the upper walk and the spiral cache, then look for red halls. Use X for a timed parry. Amber fills on confirmed hits and successful parries; a broken enemy cannot attack.
3. Return through the gate. Inside the caravan, select the overnight option and confirm. This adds rooms without replacing existing architecture or actors. The old terminal gate is unsealed. Return to camp to end that expedition. Carry and sell physical loot through the existing guild loop.
4. Blue marks an optional branch, not a guaranteed spawn. The doors slide open on approach. Walk into the central aisle beyond the room midpoint. E at the challenge prompt awakens the seated Sovereign. You can leave before committing; the room does not lock. Edict is unblockable. The boss drops two physical items on death rather than requiring carving.

## Test controls

Tools > Dungeon > Kista inspector (editor only): choose seed and throne mode before entering DungeonScene. Restore natural generation afterwards. Seed 212 with day two forced reproduces the tour. The inspector shows room IDs, sockets and elevations, exports the layout to Logs and has play-mode-only reset, challenge and defeat controls. Reset discards the test layout, not the run clock. F11 in development enables graph diagnostics and Scene gizmos. F12 toggles dry playback of subsequent sources with diagnostics enabled. F9 keeps the existing sound panel.

## Review and corrections

- [x] Technical pass. Fixed table lookup before PlayerAttack.Start, a disabled read/write flag on the adjustable masonry FBX, and a clearance regression on seed 11 after adding the vault. Gallery width now reserves a path past the parapet. Rebuilt the kit and reran stress tests.
- [x] Visual/audio pass on rendered evidence. Reviewed Blender kit and selected Sovereign poses, Unity observation frames and samples of actual Unity audio. Corrected the throne orientation, duplicate gate renderers, segmented sloping roofs, overly high sweep and parry timing. Replaced square flame billboards with mesh particles. Checked the replacement gatehouse, spiral, throne, movement and posture-break views. This was not a manual interactive editor walkthrough or an exhaustive audition.
- [x] Gameplay pass in automated Play Mode. Used the existing combat, pickup, inventory, carving, caravan and guild systems. The test driver positions players at selected points, calls interaction methods and simulates combat timing; it is not a controller-only, uninterrupted human playthrough.

## Measured results

Logs are under project Logs/. The test method names below run with Unity -batchmode -executeMethod on a separate project copy; Play Mode methods exit themselves.

| Test | Evidence | Outcome |
|---|---|---|
| PhaseIIITest.Strata | VIStrata.log | Deterministic plan comparisons across 110 seeds, three days, twice. Of the 100 natural seeds 38 had no throne, 20 first got it on day one, 22 on day two, 20 on day three. Also forced scenarios. |
| Same test, physical build | VIStrata.log | 100/100 seeds (1 through 100) with complete entrance paths checked after each growth. Final layouts: 2,139 room paths, 179 lofts with two-way vault access, 2,015 nest space checks and 4,584 drop positions. Mean 142 ms, max 200 ms per three-stage construction on this editor run; not frame-rate or device benchmarks. |
| PhaseIIITest.Tour | VIFinalTour.log | 29/29. Camp map, door, multi-level acoustics and dry bypass, throne on day two, safe observation, challenge, contact, successful Judgment parry, break, no stun extension, recovery, two drops and no respawn. Also day one, day three, never and rejected placement. Break and death are driven with test damage; this is not a measured player kill time. |
| PhaseIIITest.Expedition | VIFinalLoop.log | 23/23. Camp selection, arming, kill with one successful parry, interrupt/resume carving, pickup, inner gate, overnight, extraction, sale, quota credited once (275 value, purse 124), purchase and repeat denial. Peak absolute sample 0.5503. |
| PhaseIIITest.Angles | VIHound.log | 38/38. Existing low target, obstruction, misses, heavy, combo, elevation, ramp and camera tests with empty hands and sword in the combat test environment, not every Kista stair. |

The Unity editor logs still include the pre-existing UnityEditor.Search.SearchDatabase startup exception and licensing warnings. No gameplay failure was counted as a pass. No standalone build, multiplayer synchronization, interactive hardware profiling or save/reload across application restarts was tested.

## Assets and modification inventory

- Art/PhaseVI: Kista.blend, Sovereign/Sovereign.blend, editable construction sources kit.py and king.py using Art/PhaseIII/forge.py, audio.py and film.py. Blender thumbnail/cache writes outside the project were denied; source and FBX exports succeeded. The kit is PC URP, meters, stylized masonry and brass. The raw Blender sources contain an arranged library and separate rig, not a baked dungeon layout.
- Assets/Resources/Kista: Masonry and Sovereign FBXs, URP materials, modular prefabs, Ruins, Fortress, Strata, Regent, physical RoyalDiadem and RoyalHeart data and prefabs, preview. The FBX library uses shared authored components. Generated floors have physics hulls and walkable stair grades. Geometry is edited only for inclined or offset strips. Layout, side branches, population, boss eligibility and furnishing use deterministic streams.
- New runtime scripts: BiomeDefinition, DestinationDefinition, GenerationProfile, ExpeditionTable, KistaPlan, KistaWorld, KistaArchitecture, KistaAcoustics, KistaSovereign, EnemyPosture. Existing integrations: AudioCuePlayer, CombatController, DungeonGenerationDirector, Health, InteractionPromptUI, InventoryPanel, MonsterBrain, PlayerAttack, RunManager, TravelButton.
- Editor: PhaseVIBuild, PhaseVIDiagnostics, PhaseVIStress, PhaseVITour, PhaseIIITest, PhaseIVExpedition. The old dungeon path remains available when the destination kit is absent; the tour samples that path for comparison.
- Media: [legacy](KBefore.png), [table](KCamp.png), [gate](KGate.png), [court](KRoom0.png), [gallery](KRoom1.png), [spiral](KSpiral.png), [red halls](KRoom2.png), [throne](KHall.png), [dormant boss](KSeat.png), [broken](KBreak.png), [encounter](Encounter.mp4), [expedition audio](Expedition.wav), [boss audio](ThroneMix.wav). Video uses 225 Unity observation frames at 15 fps and Unity audio, not a capture of the player's HUD.

## Audio provenance

Assets/Resources/Resonance contains 313 original synthesized mono WAVs at 48 kHz, generated with the project's Phase IV sound design and the Phase VI remaster. 289 replacements keep their prior names and existing Unity GUIDs. 24 new Kista cues include stone movement, posture, air, distant debris, bells and boss signals. No outside recordings, purchased packs or ripped game assets were imported. No third-party sample license or attribution is claimed. These are synthetic masters, not a library of field recordings. Audio is routed through the existing mixer with up to 32 pooled voices. Each spatial voice receives room treatment at emission; listener obstruction is separate. UI stays dry.

## Remaining work

The current design uses a constrained main route with linked wings and a curated set of reusable room roles rather than 41 individually authored modules. Architectural detail, irregular natural spaces and the synthetic voices still need art and listening review. No baked lightmaps, custom LOD chain or network replication. Layout export is diagnostic; the scene retains live object identity overnight, not an independent full save file. Paid destinations are not enabled. The boss uses a dedicated rig and current interaction systems, but its balance needs human playtesting. Navigation results are sampled, not a guarantee for every seed, altered profile or mesh. No dedicated third-party assets were used.

## Supplied reference access

The initial reference pass attempted the supplied pages. Some yielded only titles or text; the direct image hosts, Fab, fandom galleries and some unversioned Unity pages could not be fully inspected. No visual fidelity claim is made for inaccessible examples. These were research leads, not imported source assets.

- [Ruins essay](https://jasonstcyr.com/2024/02/24/beneath-the-ruins/)
- [Ruins image](https://i0.wp.com/jasonstcyr.com/wp-content/uploads/2024/02/underground-ruins.jpg)
- [Fab listing](https://www.fab.com/listings/65ac8aad-1e7e-49b3-b3bf-263301cb90be)
- [Dark fantasy gallery](https://darksouls.fandom.com/wiki/Category:Dark_Souls:_Screenshots)
- [Lighting image](https://i.pinimg.com/736x/29/bf/da/29bfdabcfc9cd4ef93336011e7d17532.jpg)
- [Vigil](https://avalan.itch.io/vigil)
- [Vigil image](https://img.itch.zone/aW1hZ2UvNDIwNTQ5LzIxMDYyOTEucG5n/original/2i2Ab0.png)
- [Vertical architecture](https://howardcoates.artstation.com/projects/EvEGK4)
- [Kit reference A](https://www.artstation.com/artwork/1NQAao)
- [Kit reference B](https://www.artstation.com/artwork/Zekr1G)
- [Chamber gallery](https://swordartonline.fandom.com/wiki/Category:S1E02_Screenshots)
- [Throne-room writing](https://www.worldanvil.com/w/someone-s-in-our-dungeon-loopywolf/a/plicati-throne-room-landmark)
- [Chamber listing](https://promptbase.com/prompt/dark-tribal-kingdom-architects)
- [Expedition reference](https://store.steampowered.com/app/1966720/Lethal_Company/)
- [Posture reference](https://support.activision.com/sekiro/articles/sekiro-shadows-die-twice-game-mechanics)
- [Generation documentation](https://dungen-docs.aegongames.com/latest/)
- [Doorways](https://dungen-docs.aegongames.com/latest/getting-started/2-doorways/)
- [Attached layouts](https://dungen-docs.aegongames.com/latest/advanced-features/attached-dungeons/)
- [Mixer](https://docs.unity3d.com/Manual/AudioMixer.html)
- [Navigation](https://docs.unity.cn/Packages/com.unity.ai.navigation@2.0/manual/NavMeshSurface.html)
- [Box check](https://docs.unity3d.com/ScriptReference/Physics.CheckBox.html)
- [Penetration check](https://docs.unity3d.com/ScriptReference/Physics.ComputePenetration.html)
