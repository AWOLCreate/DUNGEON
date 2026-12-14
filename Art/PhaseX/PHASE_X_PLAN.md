# Phase X | Plan

Conventions kept from earlier phases: tracking files live in `Art/PhaseX/`, Play Mode suites are editor scripts named `PhaseX*.cs` run in batch mode, checkpoints are zips (or commits, if git is initialised), art sources live under `Art/PhaseX/`.

## Order of work

The specification's milestone order (section 204) is kept, with three adjustments forced by the audit:

1. **A save system is built before anything persistent** (contracts, reputation, camp, bestiary). None exists, so "migration" (sections 172-175) becomes: design schema version 1 with a version field, atomic write (temp file then replace) and a backup, so later versions can migrate.
2. **Ability disciplines and mastery (milestones 20-21) wait for the Phase VIII+ ability and mana system.** Phase X will not create a second skill system. If the user wants them sooner, the base ability system is built first as its own milestone and recorded against Phase VIII+ M14-16.
3. **Boss variants (milestone 27) wait** for the Sovereign's second phase and the standard Colossus.

### What can be built now without missing foundations

| Milestone | Work | Existing files touched |
|---|---|---|
| 2 | Extend `DestinationDefinition` / `BiomeDefinition` / `GenerationProfile` to the section-8 field set; rank and difficulty gating; hide unfinished destinations; design definitions for Cathedral, Grove, Citadel, Abyss as non-selectable assets | the three definitions, `TravelButton`, `ExpeditionTable` |
| 3-4 | Hollowdeep module kit (Blender, Python-authored, four depth regions) and generation through the existing `KistaPlan` / `KistaWorld` / `KistaArchitecture` path, generalised by data rather than forked | `Kista*` (rename or generalise), `DungeonGenerationDirector` |
| 5 | Ladders, lifts, vertical sockets | new files, player controller hook |
| 6 | Overnight expansion for Hollowdeep | `KistaWorld`, `DungeonParty` |
| 7 | Mining, minerals, deposits, vibration events | new files, `Inventory`, `ItemDefinition`, `CreatureSenses` |
| 8 | Minecarts and cargo | new files, `PartyActions`, `PartySnapshots` |
| 9 | Machinery, instability, puzzles | new files |
| 17 | Expedition modifiers | new files, generation and spawn hooks |
| 18-19 | Contracts, reputation, ranks (after the save system) | new files, `RunManager`, guild scene |

Creatures (10-13) and the Colossus (14-16) follow once `MonsterBrain` and `CreatureSenses` are no longer being changed by the Phase IX session.

## Decisions taken

- Phase X writes nothing outside `Art/PhaseX/` until the coordination question in Known issues item 2 is answered.
- One generator. Hollowdeep is expressed as a biome definition plus a module kit, not a second generator.
- Camp ownership default (section 120): the host owns the settlement; character progression is per player. To be confirmed when the save schema is written.

## Next steps

1. User decision on coordination (item 2) and on scope order (item 3).
2. Checkpoint the current tree (git init, or a zip) before the first edit.
3. Milestone 2: destination framework.
