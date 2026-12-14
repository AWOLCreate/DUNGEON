# Phase X | Known issues and blockers

1. **Specification not on disk.** The full Phase X text (sections 1-213) exists only in the session transcript. Save the source file as `Art/PhaseX/PHASE_X_SPECIFICATION.md` so later sessions can recover it. (Phase IX lost everything after its section 88 this way.)

2. **Shared folder (resolved for now, stays a risk).** Three sessions share this folder. On 2026-12-14 the user told Phase X to proceed once S-Dungeon went idle; Phase X then created git (baseline `8ffa272`), its own mirror `.PhaseXTest`, and announced itself in `Art/QA/AGENT_COORDINATION.md`. Phase X has edited four scripts that `FILE_OWNERSHIP.md` assigns to S-Dungeon (`DestinationDefinition`, `BiomeDefinition`, one line of `KistaWorld`, `ExpeditionTable`); all additive. `Art/PhaseIX/Hands/DungeonHands.blend` shows as modified in git and is not Phase X's: left uncommitted.

3. **Phase X assumes foundations that do not exist.** See the audit in PHASE_X_PROGRESS.md. Missing outright: save system, abilities and mana, Skill Shards, attributes, presets, crafting, status effects, voice, incapacitation and revival, threat director, variants, Mimic, Sovereign phase II. Sections 83-99 (disciplines, mastery) and 129-132 (boss variants) cannot be built until their base systems are.

4. **No Unity or Blender MCP.** Engine work is batch mode; art is authored through Blender's Python and reviewed as rendered sheets and in-engine captures. The specification's "direct graphical control" and "manual inspection" can only be met that way unless a bridge is installed. Computer-use control of the Blender or Unity window is possible but has not been requested or granted.

5. **Audio has never been listened to** (carried from Phase IX). Cues are synthesised and confirmed to load only.

6. **Internet multiplayer cannot be tested from one machine.** Only local multi-process runs are possible.

7. **Scale.** Phase X as written is 37 milestones including five rigged, animated creatures, a two-phase boss, 35-50 architectural modules, 30 abilities and a dozen meta systems. It will take many sessions; this tracker is the continuity between them.


8. **The machine clock is not a reliable stopwatch.** File times and process start times disagreed by about two hours during the first gate build. Do not derive durations or performance figures from timestamps across that run.


9. **Hollowdeep in engine (first look, 2026-12-14).** Roofless outer rooms under open sky; Moss slot (copper seam) used as the common wall; Sedge slot (fungus) over-scattered; rooms dressed by Kista themes. First import had every material the same pale grey because the FBX carries no colours; fixed by repeating the palette in `PhaseXWorld.ImportKit` (the palette now lives in two places: `kit.py` and that method).

10. **`PhaseVIBuild.Stress` and any editor method without an Exit call hang batch mode** under `x-mirror.ps1 run` (no `-quit`). Wrap such runs in a timeout, as the trackers' commands do.
