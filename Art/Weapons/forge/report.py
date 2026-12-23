"""python3 report.py <ship notes folder> <review 2> <review 3> : writes ../WEAPONS.md, one entry for each weapon, from the maker's notes, the file checks and the reviewer's marks."""
import sys, json, glob, os, re; import make, held, icons
MADE, R2, R3 = sys.argv[1:4]; A = make.every(); P = icons.paths()
def marks(p):
    out = {}
    for l in open(p):
        c = [x.strip().strip('*') for x in l.strip().strip('|').split('|')]
        if l.startswith('|') and len(c) >= 9 and re.fullmatch(r'[\d.]+', c[1]): out[c[0]] = c
    return out
a, b = marks(R2), marks(R3); S = {**a, **b}; AFTER = {'Gauntlet': 'finger plates laid flatter', 'IronHalberd': 'wider ground edge, darker rougher steel', 'IronArrow': 'head redrawn in one swell and seated in a beaded socket', 'Bolt': 'head redrawn in one swell and seated in a beaded socket', 'IronGlaive': 'the edge given a real bevel', 'Spear': 'the lugs given a real bevel', 'StormSpear': 'the side blades given a real bevel', 'IronWarhammer': 'texture of four turned parts no longer squeezed; handle 2.5 cm longer for the second hand', 'Relic': 'texture of eight turned parts no longer squeezed; handle longer and thicker, to fill the whole hand', 'IronDagger': 'handle longer and thicker, to fill the whole hand; blade 16 cm longer and a quarter wider', 'IronDirk': 'handle longer and thicker, to fill the whole hand; blade 15 cm longer and a quarter wider', 'Dagger': 'handle longer and thicker, to fill the whole hand; blade 16 cm longer and a fifth wider', 'Wand': 'handle longer and thicker, to fill the whole hand', 'Orb': 'handle longer and thicker, to fill the whole hand', 'Symbol': 'handle longer and thicker, to fill the whole hand', 'Chime': 'handle longer and thicker, to fill the whole hand', 'Talisman': 'handle longer and thicker, stone a fifth larger', 'PilgrimsScepter': 'shaft thicker where the hand closes; 16 cm longer, crown a little larger', 'WoodenShield': 'grip bar longer and thicker, board further from it so the knuckles clear', 'MirroredBuckler': 'grip bar longer and thicker, board further from it so the knuckles clear', 'IronKatana': 'handle 4 cm longer for the second hand', 'Warhammer': 'handle 4.5 cm longer for the second hand', 'IronLongsword': 'handle 2.5 cm longer for the second hand', 'IronMace': 'handle 2.5 cm longer for the second hand; head 14 cm further out and a little larger', 'BoneScythe': 'handle 2.5 cm longer for the second hand', 'Wayfarer': 'handle 2.5 cm longer for the second hand', 'Ward': 'grip bar longer and thicker', 'Greatshield': 'grip bar longer and thicker, board further from it so the knuckles clear', 'TowerShield': 'grip bar longer and thicker, board further from it so the knuckles clear', 'IronShortsword': 'blade 12 cm longer and wider, handle longer for the little finger', 'PickBasic': 'haft 12 cm longer, so the head is where it hits', 'IronRapier': 'hand guard wider and grip longer, clear of the knuckles in steel gloves too', 'IronSabre': 'hand guard wider and grip longer, clear of the knuckles'}
NOTE = {'IronBattleaxe': 'Single bit now (the old one had two), so it reaches 16 cm less to the back.', 'Battleaxe': 'Single long beard now (the old one had two bits), so it reaches 13 cm less to the back.', 'Relic': 'Now a standing shrine carried by its knop: 26 cm tall, 9 cm lower at the foot than before. Its box in StowSeat.cs follows.', 'Grimoire': 'A ribbon hangs 3 cm under the book. Its box in StowSeat.cs follows.', 'WoodenBow': 'The string is drawn by the game, not modelled.', 'Longbow': 'The string is drawn by the game, not modelled.', 'IronDirk': 'Had no model of its own before; WeaponHold.cs has a line for it.', 'IronArrow': 'No item shows it in the bag, so it has no inventory picture.', 'Gauntlet': 'Weakest spot: the plate over the first finger still curls when seen from the thumb side.', 'IronSabre': 'Under 1 in 100 of its texture area is shared by two small faces.'}
rows, full = [], []
for f in sorted(glob.glob(MADE + '/*.json'), key=lambda f: list(A).index(os.path.basename(f)[:-5])):
    j = json.load(open(f)); n = j['name']; m = S[n]; now = m[7]; size = '%.0f x %.0f x %.0f cm' % tuple(100 * (h - l) for l, h in zip(j['lo'], j['hi'])); doc = (A[n]['build'].__doc__ or 'The guild\'s starting sword: plain steel, leather over cord, a wheel pommel.').strip().split('\n')[0]
    rows.append(f'| {n} | {j["tris"][0]:,} / {j["tris"][1]:,} | {j["size"]} | {size} | {now} | {"changed since" if n in AFTER else ""} |')
    e = [f'### {n}', doc, f'- Made by: `forge/{os.path.relpath(A[n]["build"].__code__.co_filename, make.HERE)}`. In the project: `Assets/WeaponArt/{n}/`, prefab `Assets/Resources/{held.PREFABS[n]}.prefab`' + (f', inventory picture `{os.path.relpath(P[n], held.ROOT)}`' if n in P else '') + '.', f'- Triangles {j["tris"][0]:,} near and {j["tris"][1]:,} far, {j["parts"]} parts, one material ({", ".join(j["materials"])} painted in one {j["size"]} texture{", with light" if j["glow"] else ""}), {j["density"] / 100:.0f} texels a centimetre, {size}.', f'- Reviewer: silhouette {m[1]}, construction {m[2]}, detail {m[3]}, materials {m[4]}, close to the eye {m[5]}: **{now} of 100**. {m[8]}']
    if n in AFTER: e.append(f'- Changed after that mark: {AFTER[n]}. Looked at by its maker only.')
    if n in NOTE: e.append(f'- Note: {NOTE[n]}')
    full.append('\n'.join(e))
v = [float(S[json.load(open(f))['name']][7]) for f in glob.glob(MADE + '/*.json')]; fp = [x for x in S if x.startswith('First-person')]
open(os.path.join(make.HERE, '..', 'WEAPONS.md'), 'w').write(f'''# Every weapon, modelled again

62 weapons, the three first-person fist weapons and 61 inventory pictures, all made by the code in `forge/` in the cloud. No Blender, no outside generator, nothing run on anyone's own computer.

**Marks.** A reviewer that made none of the models judged pictures of the exported files. Average {sum(v) / len(v):.1f} of 100, lowest {min(v):.0f}, highest {max(v):.0f}. The target of 90 is **not reached by any weapon**. Weapons changed after their last mark are named below.

## What is done, what was looked at, what is untested
- **Done:** models with two levels of detail, textures, materials, prefabs and inventory pictures, written over the old files under their old ids.
- **Checked by reading the files back:** every link, triangle count, texture range, length, handle thickness and the side of the edge, against the weapon it replaces. The first-person files keep every bone, name and rest pose, and each point's weights sum to one.
- **Looked at:** whole, turned, plain gray, wires of both levels, close, and by torchlight, from the exported files. Preview pictures are ray traced, not the game.
- **Not tested:** nothing has been opened in Unity. Import, grips in motion, swings, light in the dungeon, frame rate and the level switch need a run there.

## Look at these first in Unity
1. Pale steel: in the gray studio some edges and axe sides burn out or melt into the ground. If it shows in the dungeon, lower `tone` in `forge/arms/`.
2. The gauntlet, cestus and claws on the body. They are built round the body's own closed fist (`bodyfist.py`, the game's Hand_Fist pose), with room for gloves; under a plate glove small bits of the finger plates still show through. Their marks below were given before this rebuild. The first-person fist weapons over every glove. They were fitted around the gloves of branch `claude/first-person-arms`. Flared plate cuffs hang over the winding on purpose.
3. Fingers on the relic's new stem, and where the relic and grimoire hang when stowed.
4. The halberd: its blade faces the way the old one did in the hand.

## First-person fist weapons
`Assets/Resources/FirstPerson/Gear/Fist_*`: right, left and both, on the same 52 bones, about 24,000 triangles a hand. The gauntlet's light is a picture of its own now, so `Ember_Fist_Gauntlet.mat` is no longer used.

| Piece | Mark | Reviewer |
|---|---|---|
''' + '\n'.join(f'| {x[13:]} | {S[x][7]} | {S[x][8]} |' for x in fp if len(S[x]) > 8) + '''

The gauntlet's finger plates and the claws' palm and cuff were corrected after those marks.

## All weapons
| Weapon | Triangles near / far | Texture | Size | Mark | |
|---|---|---|---|---|---|
''' + '\n'.join(rows) + '\n\n## One by one\n\n' + '\n\n'.join(full) + '''

## Making them again
`python3 make.py line out Name` draws one, `ship.py Name` writes it into the project, `check.py Name` reads it back, `review.py Name` draws the judging strip, `icons.py Name` the bag's picture, `fp.py ship Name` the first-person fist weapons. Previews need mitsuba; the models need only numpy, scipy, opencv and embreex.
''')
