# The sealed mechanism

A free-standing round vault for the "Sealed mechanism" objective (`ObjectiveSite` in `Assets/Scripts/ExpeditionObjectives.cs`), made to replace the plain cylinder and the plain brass cog. The geometry is written by our own Python code (`solid.py`, `sealed.py`): no Blender, no modelling program, nothing downloaded. `SealedVaultBuild.Run` brings it into Unity (`Assets/Resources/Objectives/Vault`), `SealedVault.cs` moves it, `SealedVaultTrial.Run` tries and photographs it. `sound.py` makes its sounds.

- Closed: 0.94 m radius, 2.10 m high. Origin at the floor's centre. The face with the cog spindles looks to Unity +z.
- Near model 53,700 triangles with all three cogs in place, far model (`<part>_LOD1`) 15,800. Both are over the brief's 40,000 and 12,000. Triangles that nobody could see in any pose are already left out.
- Five materials, one per entry of `palette.json`: VaultStone, VaultBronze, VaultIron, VaultBrass, VaultSteel.

## Files
- `SealedMechanism.obj` and `.mtl`: 34 parts and their `_LOD1` twins. See the format below.
- `motion.json`: every part's kind, pivot, axis, ratio or range, in the script's axes and in Unity's, and the six-second opening.
- `Textures/`: `<material>.png` colour, `_N` normal, `_M` metallic in red and smoothness in alpha (URP Lit's metallic map). Import `_N` as a normal map and `_M` with sRGB off. All tile.
- `Pictures/`: gray and colour views, `opening.gif` and `opening-sheet.jpg`.
- `textures.py`, `sealed.py`, `check.py`, `preview.py`: run in that order with Python, `numpy`, `shapely`, `Pillow` and `g++`. `preview.py` also needs `pyoidn`. `solid.py` is the geometry kit, `tracer.cpp` finds hidden and crossing triangles and draws the pictures.

## The OBJ's format
- One `o <part>` object per part. Points are metres from the part's own pivot, unrotated. Place the part at `pivotUnity`.
- Axes are Unity's as they stand: left-handed, y up, cog face toward +z. **Unity's own OBJ importer mirrors x**, so read it with a script that takes the numbers as written, or negate x and reverse each triangle first.
- Corners run so that `cross(b - a, c - a)` is the outward normal, as in a Unity `Mesh`. Normals (`vn`) and texture places (`vt`) are per corner: keep them, do not recalculate.
- `usemtl` groups are the five material names. Vertex numbers run on through the whole file, as OBJ requires.

## Parts
| Part | What it does |
|---|---|
| Base | Stands still. Three bare steel spindles, each inside a thin brass circle the size of the missing cog |
| Cog | One mesh, used at all three spindles and as the floor pickup (0.41 m across) |
| GearA to GearD | On the face. A drives cog 1, B sits between cogs 1 and 2, C between 2 and 3, D takes the drive inside. With any cog missing the train is really broken |
| GearE to GearM | Inside: E behind the pendulum, F round the core's shaft, the rest on upright shafts behind the windows. G turns both dials |
| Escapement, Pendulum | One tick a second. The only motion before repair |
| RingOuter, RingInner | Dials that turn opposite ways, both driven by G |
| Bolt1 to Bolt6 | Slide out 95 mm |
| Petal1 to Petal8 | Hinge out 104 degrees |
| Core | Rises 0.28 m. `relicSeat` is the centre of a 0.25 m relic while closed; parent the relic to Core |

## Bringing it into Unity
1. Turn a part about its own pivot with `Quaternion.AngleAxis(angle, axisUnity)`; slide it along `axisUnity`. The minus signs are already in the file.
2. A wheel's angle is `drive * ratio`. `drive` is GearA's angle; it runs from 0 to `drive.degrees` between the times in `timeline`, eased with smoothstep.
3. Place a copy of Cog at each `sockets[i].pivotUnity`, turned by `restAngle` first. Without `restAngle` its teeth will not fit its neighbours.
4. The game asks for two or three cogs, and there are always three spindles. When it asks for two, show one cog already in place from the start.
5. Shade it with a lit material so it takes the room's light and shadow. The old cylinder used `ExpeditionUnlit`.

## Checks (`check.py`)
17 meshing pairs share one 19 mm module and stand at their exact centre distances. Sixteen were measured flat at 48 phases of a tooth: 0 mm2 overlap, closest gap 0.5 to 1.2 mm. The bevel pair E and F is covered by the 3D test. Every pair of parts was tested in 3D at 61 steps through the opening, 81 through a pendulum swing and 25 fine steps at full speed: no two parts touch or cross, in the near or the far model. The cogs' slide onto their spindles is included. The same test passes with the hidden triangles left in. `check.py file` reads the OBJ back: 68 objects, all 34 parts with their twins, every triangle facing outward, pivots and axes matching `motion.json`. The far model leaves out the hidden dial teeth, and some shapes have no back face where it is buried in another part.
