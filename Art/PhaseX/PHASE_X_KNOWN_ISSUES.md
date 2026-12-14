# Phase X | Known issues and blockers

1. **Specification not on disk.** The full Phase X text (sections 1-213) exists only in the session transcript. Save the source file as `Art/PhaseX/PHASE_X_SPECIFICATION.md` so later sessions can recover it. (Phase IX lost everything after its section 88 this way.)

2. **Two sessions, one folder, no version control.** Session "S-Dungeon" was working on Phase IX in this folder when Phase X started (scripts edited at 22:24, standalone build and two-process rehearsal at 22:27-22:28 on 2026-12-13). Phase X needs to edit files that session owns or builds: `RunManager`, `DungeonGenerationDirector`, `Inventory`, `MonsterBrain`, `CreatureSenses`, `DungeonParty`, `TravelButton`. Any half-finished Phase X edit would enter its builds and test runs, and Unity cannot run two batch instances on the same mirror project. Phase X has therefore written only to `Art/PhaseX/`. Needs the user's decision.

3. **Phase X assumes foundations that do not exist.** See the audit in PHASE_X_PROGRESS.md. Missing outright: save system, abilities and mana, Skill Shards, attributes, presets, crafting, status effects, voice, incapacitation and revival, threat director, variants, Mimic, Sovereign phase II. Sections 83-99 (disciplines, mastery) and 129-132 (boss variants) cannot be built until their base systems are.

4. **No Unity or Blender MCP.** Engine work is batch mode; art is authored through Blender's Python and reviewed as rendered sheets and in-engine captures. The specification's "direct graphical control" and "manual inspection" can only be met that way unless a bridge is installed. Computer-use control of the Blender or Unity window is possible but has not been requested or granted.

5. **Audio has never been listened to** (carried from Phase IX). Cues are synthesised and confirmed to load only.

6. **Internet multiplayer cannot be tested from one machine.** Only local multi-process runs are possible.

7. **Scale.** Phase X as written is 37 milestones including five rigged, animated creatures, a two-phase boss, 35-50 architectural modules, 30 abilities and a dozen meta systems. It will take many sessions; this tracker is the continuity between them.
