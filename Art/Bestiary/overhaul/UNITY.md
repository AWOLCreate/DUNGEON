# From the new bodies into the game: state of the work

Nothing here has been opened in Unity. C# was compiled against stubs only.

## Done

- **Motion** (`forge/steady.py quiet`, `ground.py depth`, `whole.py`, `travel.py tread`, `beasts/{mimic,deepcrawler,lively,biped,arachnid,armored,trickster}.py`): no joint turns more than 40 degrees alone in one frame in any clip of the 19; Reveal and Settle stay above the floor; StrafeL/R close. Checks: `forge/jumps.py`, `forge/lands.py`.
- **Import** (`Assets/Editor/BestiaryImport.cs`): hair material, 3 or 6 renderers, one hide and one hair to each distance, texture sizes and packing. The six variants get `Resources/World/Bestiary/Own/<Id>.prefab` and `.asset` (`CreatureBody.cs`) and a pose bank beside them.
- **Variants** (`CreatureVariants.cs`): use their own body where there is one, the old way where there is none. `MonsterStrike.drawn`: a variant that rests longer after a blow no longer strikes late (Ancient's Sweep and Quake).
- **Fire** (`forge/fires.py`, `BeastFire.cs`): moved to the new bodies.
- **Hit areas** (`forge/hits.py`, `MonsterVolumes.cs`, `HollowdeepCreatures.cs`).
- **Pictures**: `forge/picture.py` is our own copy of `studio`.

## How to do the exports again

    python3 forge/run.py <kind> ship still     (all 19; two at once at most)
    python3 forge/flow.py <Name>               (Hound, Alpha, ...)
    python3 forge/hits.py ; python3 forge/fires.py
    python3 forge/ledger.py                    (the table in OVERHAUL.md)

Then in Unity: Dungeon > Bestiary > Import everything.

## State at hand-over

All 19 exported, read back in place, joining clips written, fires, hit areas and table done. REPORT.md is **not** written again (`python3 forge/report.py` does it; tried into another place, it runs).

Open:

- Sentinel's Turnabout misses a man on its right (needs its figure `side` = 1); Broodmother's Skitter ends 2 to 3 cm short of a standing man at 4 to 6 m.
- Far copies (LOD2) are 9 to 14 thousand triangles, not a tenth. Trickster, Armored and Crystalback have 14 thousand and still show small dark patches (hood, helmet, between the plates); the Mimic loses pieces of its fingers.
- Sentinel's middle copy is 79 % of the near one.
- Sheets of the old bodies that nothing loads any more: `{Bat,Broodmother,Burrower,Mimic,Scavenger,Spider}_{Skin,Far}_Glow.jpg`. The worn pieces under `Resources/World/Bestiary/Variants` serve only where an own body is missing.

## Before the last export (in work; everything here is prepared, nothing exported)

- Look: `Assets/Resources/Shaders/BeastHide.shader` (crystal, thin skin, smoke), chosen in `BestiaryImport.Look`; without it everything is URP Lit as before. The blue channel of `_Mask.png` says how much of a point is crystal, thin skin or smoke (`ship.other`).
- Middle copies `forge/afar.py` (half of the full mesh), far ones in `ship.far`; hit areas `forge/hits.py` (`over` moves a named region onto the flesh); check of torn limbs `forge/apart.py` and `BestiaryImport.Holds`.
- Creatures without a hair mesh are accepted by `ship.py` and the importer.
- `BESTIARY_OUT=/tmp/x` sends everything `ship.py` writes to a scratch folder.
