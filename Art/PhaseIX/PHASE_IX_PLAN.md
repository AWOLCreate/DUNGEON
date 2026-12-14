# Phase IX | Plan

Source: the Phase IX specification pasted into the session on 2026-12-13. **The paste ended mid-sentence in section 88 (Mimic Activation).** Sections 89 onward, the milestone list and the acceptance criteria were not received; this plan covers 1-88 and has to be extended when the rest arrives.

Conventions carried over from Phase VIII+: no git repository (checkpoints are zips in Art/PhaseVIII and Art/PhaseIX made by the checkpoint script), all Play Mode tests run in the mirror project `.MotionTest` in batch mode, no Unity or Blender MCP connection exists (batch and CLI only), no CLAUDE.md exists.

## Standing on Phase VIII+

Phase IX section 6 asks for Phase VIII+ to be verified first. It is not finished: milestones 1-4 and 6-9 are done, 5 is open, 10-25 are not started (see PHASE_IX_PROGRESS.md, "Phase VIII+ audit"). Phase IX work is therefore ordered so that nothing is built on a system that does not exist:

| Phase IX block | Needs from Phase VIII+ | Can start now |
|---|---|---|
| D Perception (8-12) | nothing missing | yes: done first |
| E Creature intelligence (13-18) | perception | yes |
| I Threat director (40-44) | perception, overnight expansion (M3, done) | yes |
| H Dynamic events (32-39) | lighting (G), doors (K) | partly |
| G Darkness and light (24-31) | ability library for Mage's Light / Divine Light (M14-15) | torch, lantern, glowstone yes; spells after M14 |
| K Environmental interaction (55-61) | nothing missing | yes |
| J Cooperative survival (45-54) | abilities for Stabilize / Resurrection (M14-15); camp hub (M12) for recovery | incapacitation, revive, drag, carry yes |
| L Status effects (62-67) | mana and abilities (M14) for most sources | framework yes |
| M Weapon families (68-75) | hand anatomy and animation pass (M10), sword completion (M11) | after M10-11 |
| N Rare equipment (76-78) | statistics (M17) | modifiers framework yes |
| O Variants (79-85), P Mimic (86-88+) | creature intelligence (E) | after E |
| F Voice (19-23) | a voice transport; none is installed and none may be bought | local capture/playback and noise hook only; internet voice cannot be tested here |

## Order of work

1. IX-M1 Shared perception: noise events, hearing, light-dependent sight, memory, investigation. **Done, validated in the lab** (see test results).
2. IX-M2 Creature behaviour: Scavenger theft and dens, Hound stalking and packs, Brute territory; factions; migration.
3. IX-M3 Threat director and pacing, overnight escalation.
4. IX-M4 Interaction framework: doors and gates (with sound and navigation), levers, plates and traps, chests, secrets, shrines.
5. IX-M5 Darkness: torch, lantern, glowstone, creature reactions to light, blackout-ready architectural lights.
6. IX-M6 Dynamic events: blackout, forgotten passage, hunt, collapse, awakening.
7. IX-M7 Cooperative survival: incapacitation, crawl, revive, drag, carry, extraction, death and spectating.
8. IX-M8 Status effects and elemental reactions.
9. Phase VIII+ M10-M17 as they become prerequisites (hands and animation, sword completion, camp hub, presets, abilities and mana, shards, statistics).
10. IX-M9 Weapon families; IX-M10 rare equipment and enchantments; IX-M11 variants; IX-M12 Mimic; IX-M13 voice.
11. Phase VIII+ M18-M25 (Sovereign phases, audio pass, multiplayer pass, final validation).

Every milestone ends with: its own Play Mode suite, the full regression list, a two-process network run where the feature is networked, a checkpoint zip, and updates to the five tracking files.

## Decisions taken

- Perception lives in three files: `CreatureSenses.cs` (NoiseEvent, Stimulus, SenseTuning, LightProbe, SoundBarrier), `MonsterSenses.cs` (partial MonsterBrain: hearing, suspicion, listen/investigate/search, sight range), and per-creature fields on MonsterDefinition. One implementation for all creatures.
- Noise is emitted only on the host; guests never run creature logic.
- Sound that cannot travel straight uses the NavMesh path length (corridors, stairs) with a small loss; with no path it is treated as solid stone. Doors will carry a `SoundBarrier`.
- A creature is given a target only by seeing it or being hit by it. Hearing gives a place, blurred by how faint the sound was.
