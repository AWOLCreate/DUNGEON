# python3 report.py     writes ../REPORT.md: what was made, how it was looked at, what it scored and what is still unproven.
# Figures are read from moves.json, flow.json, flesh.json, sway.json and Fires.json. The totals are an independent reviewer's, given to the bodies
# before the overhaul (overhaul/OVERHAUL.md, or overhaul/*.md for what each is now).
import os, json
A = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..'); J = lambda n: json.load(open(f'{A}/{n}.json')); moves, flow, flesh, sway = map(J, 'moves flow flesh sway'.split())
fires = {b['name']: b for b in json.load(open(f'{A}/../../Assets/Resources/World/Bestiary/Fires.json'))['beasts']}
# name: title, the reviewer's total before the last repairs, direction, put right since that review, still short
K = {
 'Hound': ('Hollow Hound', 80, 'A wolfhound that starved in the dark: the flank rotted open to bare ribs, violet fire where the entrails were.', 'Heel pads joined into the foot; mane and ruff swing.', ''),
 'Scavenger': ('Dungeon Scavenger', 81.5, 'A wiry, hunched goblin wearing what adventurers left behind; its club was a table leg.', 'Hair, scarf and rags swing.', 'The vest\'s armhole looks ragged when both arms are overhead.'),
 'Skeleton': ('Crypt Skeleton', 75.5, 'Buried with a sword and up again; ribs missing where the wound went in, a cold green fire behind the rest.', 'Cloth now hangs from the belt, folded over it, and swings.', ''),
 'Knight': ('Grave Knight', 74.5, 'Buried in his harness: blackened plate, brass gone green, a great helm lit from inside.', 'Thigh plates and rivets no longer come away from the leg; cloak and tabards fly.', ''),
 'Brute': ('Grave Brute', 79, 'A hill-ogre walled up so long that the churchyard grew into it: slate hide, headstones, coffin boards.', 'Belt, bosses and chain give way where the thigh rises.', ''),
 'Spider': ('Grave Spider', 80, 'Long, low and hairy, with a skull\'s face in pale down across its back.', 'Bristles hold to the skin in every pose.', 'The knees are plain.'),
 'Broodmother': ('Broodmother', 80, 'The Grave Spider a century on: horned, flanks full of eggs, her last brood riding on her back.', 'Bristles hold to the skin in every pose.', 'Her face is too like the spider\'s.'),
 'Bat': ('Gloom Bat', 76.5, 'Leaf-nosed, all ears and mouth, wings worn to lace, 1.6 m across.', 'New coat of 820 broad, flat tufts lying close to the body; the ruff stirs.', ''),
 'Mimic': ('Mimic', 86, 'A treasure chest something has moved into; shut, it can pass for the dungeon\'s own chest.', 'Threads of spit and glints added.', 'A few plank slivers. One eye stalk shifts about 5 cm in its slam.'),
 'Crystalback': ('Crystalback', 80.5, 'Rhinoceros in front, armored tail behind, a hide of fitted basalt, five crystal clusters.', 'Crystals no longer float in the middle and far copies, where thinning had eaten their feet; they were also repainted with cloudy bases.', ''),
 'Burrower': ('Burrower', 81.5, 'Blind and pale: a mole\'s shoulders, a naked rat\'s skin, a horn shovel for a brow.', 'Frills and feelers swing.', 'The brow shield is rather like a board.'),
 'Sentinel': ('Foundry Sentinel', 77.5, 'A blast furnace taught to stand guard; it walks on fists cast like steam hammers.', 'Far copy made solid again; real furnace fire and smoke.', 'The heaviest near copy of all.'),
 'Deepcrawler': ('Deepcrawler', 77, 'A cave centipede three meters long with the ceiling grown onto its back.', 'Side spurs set into the plate.', '')}
# The variants: whole creatures of their own since the overhaul, with their origin's blows. name: title, total before, whose blows, what it is
V = {'Armored': ('Armored Scavenger', 77, 'Scavenger', 'A heavier build under looted plate: helm, breastplate, pauldrons.'), 'Trickster': ('Scavenger Trickster', 78.5, 'Scavenger', 'Lean and quick, hood and mantle, gaits of its own.'), 'Alpha': ('Alpha Hollow Hound', 81, 'Hound', 'All shoulder, horned, a mane down its back, amber eyes.'), 'Shadow': ('Shadow Hound', 79, 'Hound', 'Long and black, its hind part going up in rags of smoke, blue light in the ribs.'), 'Ancient': ('Ancient Grave Brute', 80, 'Brute', 'Dressed masonry with an arch over its back; two dim eyes.'), 'Cursed': ('Cursed Grave Brute', 80, 'Brute', 'A Grave Brute that rune-glass has broken open from the left.')}
T = lambda x: ' / '.join(f'{int(t):,}' for t in x); KIND = 'flame smoke light spark glint'.split()
def main():
    n = sum(len(moves[k]['strikes']) for k in K); links = sum(len(flow[k]['links']) for k in K); antics = sum(len(moves[k]['antics']) for k in K); marks = [x[1] for x in [*K.values(), *V.values()]]
    chains = lambda k: len(sway.get(k, {}).get('chains', [])); ribbons = sum(len(b.get('ribbons', [])) for b in fires.values())
    fx = lambda k: ', '.join(sorted({KIND[r['kind']] for r in fires[k]['ribbons']})) if k in fires and fires[k].get('ribbons') else 'sparks' if k in fires else 'none'
    o = [f'''# Bestiary delivery report

Every ordinary enemy of the game remade: 13 creatures and 6 variants, each in a body of its own, {n} attacks, {links} links from one attack into the next and {antics} movements that are not attacks. Bosses are not touched. All of it is on the branch `claude/bestiary-models` and none of it is merged.

## Where it stands

- **Completed:** models, textures, skeletons, animations, three levels of detail each, moving attacks, swinging hair and cloth, fire and light effects, hit areas, and the Unity import step.
- **Seen in pictures and film:** each creature from several sides, at game distance and in its attacks. The pictures come from this project's own renderer, not from Unity.
- **Checked by measurement:** every exported body was read back with a second, independent reader and matched the source to 0.00 mm. Reach and floor contact were measured frame by frame.
- **Untested:** nothing has been opened in Unity. The import step and the game scripts were only checked for coding errors. The fire shader could not be compiled here at all. Look in the game's light, feel, difficulty and frame rate are unproven.
- **Not approved:** waiting for your review.

## Scores

An independent reviewer scored all 19 against your standard before the overhaul. The totals ran from {min(marks):g} to {max(marks):g}, so **none of them reached your 90**. The faults it named are listed under each creature, with what has been repaired since. Nobody has scored them again after those repairs.

What holds the marks down everywhere: the surfaces are made of an even net of triangles that follows the form, not of hand-laid loops, and some pieces have open edges that can be seen from inside.

| Creature | Total before the overhaul | Triangles, near / middle / far | Attacks | Links | Swinging strands | Effects |
|---|---|---|---|---|---|---|''']
    o += [f'| {x[0]} | {x[1]:g} | {T(moves[k]["triangles"])} | {len(moves[k]["strikes"])} | {len(flow[k]["links"])} | {chains(k) or "none"} | {fx(k.lower())} |' for k, x in [*K.items(), *V.items()]]
    o += ['\n## Creatures\n']
    for k, (t, s, d, fix, short) in K.items():
        m = moves[k]; o += [f'### {t}\n\n{d}\n', f'- **Attacks:** ' + ', '.join(q['id'] for q in m['strikes']), f'- **Movements between attacks:** ' + ', '.join(q['id'] for q in m['antics']), f'- **Bones:** {m["bones"]}. **Hit areas added:** {len(flesh[k]["flesh"])}', f'- **Repaired since the review:** {fix}'] + ([f'- **Still short:** {short}'] if short else []) + [f'- **Files:** source `Art/Bestiary/beasts/{k.lower()}.py`, model `Assets/Resources/World/Bestiary/{k}.fbx`, textures `{k}_Skin_*`, pictures `Art/Bestiary/renders/{k.lower()}/`\n']
    o += ['## Variants\n\nWhole creatures with a body, a skeleton and clips of their own. They have the blows, times and figures of the creature they come from; what sets them apart in a fight is their rule in `CreatureVariants`. Without their own prefab the game falls back to the old way: the origin\'s body, dressed and tinted.\n']
    o += [f'- **{t}** (a {of}\'s blows): {d} Source `Art/Bestiary/beasts/{k.lower()}.py`, model `Assets/Resources/World/Bestiary/{k}.fbx`, prefab `Own/{k}` once imported.' for k, (t, _, of, d) in V.items()]
    o += [f'''
## Attacks that move

- Attacks carry the body: charges, leaps, springs to either side, spinning advances. The Knight has a running onslaught, the Hound zigzags in and pounces, the Brute stampedes.
- Between attacks a creature circles, hops, feints, backs off or shows off (the Hound prances and bows), and goes from there straight into a blow.
- One attack leads into the next from wherever it left the body, and what follows depends on whether you dodged, blocked, parried or were hit. Up to 4 in a string for the Knight, Broodmother, Burrower and Deepcrawler, 2 for the Bat, 3 for the rest.
- In a simulated fight, damage a minute is 5% to 19% lower than when they stood still between blows, because they spend time moving. If they feel too gentle, that is the first thing to raise.
- Four creatures of the Drowned Cathedral (Relicback, Penitent, Sluice Eel, Immured) also link their attacks, 18 links in all. Their models are not touched.

## Hair, cloth and fire

- **Hair and cloth:** short chains of bones that lag, swing and settle, driven by the creature's own motion and stopped by the body and the floor. {sum(chains(k) for k in K)} strands on the thirteen, {sum(chains(k) for k in V)} on the variants. Creatures with nothing loose on them (Spider, Broodmother, Mimic, Crystalback, Sentinel, Deepcrawler) have none.
- **Fire and light:** drawn by one custom shader from layered noise, with no picture files: flames, smoke, cold light, sparks and crystal glints. {ribbons} ribbons on {len(fires)} creatures; they stream behind a creature that runs, flare in its attacks and die with it. The Scavengers, the Mimic and the two spiders have none.

## Changes to the game's scripts

- `BeastSway` (new) swings the hair and cloth; `BeastFire` (new) and `BeastFlame.shader` (new) draw the fire; `FxBeast` lights it.
- `MonsterStrings` and `MonsterLively` (new) link the attacks and move the creatures between them; `MonsterBrain`, `MonsterMotion` and `MonsterDefinition` carry it.
- Hit areas cover the new bodies: 87% to 100% of each can be hit (`MonsterVolumes`).
- The Mimic shows the real chest until it reveals itself (`Mimic`); variants stand in bodies of their own (`CreatureBody`, `CreatureVariants`).

## Known limits shared by all

- Each creature uses one set of textures (2048, or 4096 for what is larger than a man), a small second one for the far copy, and one of 1024 for hair if it has any.
- Monster sounds are being made separately; until they are merged, new attacks borrow the closest existing sound.
- The old models stay in the project until you approve these.

## To bring it into Unity

Open the branch, then run **Dungeon > Bestiary > Import everything**. It logs a pass or fail for every creature.
''']; open(f'{A}/REPORT.md', 'w').write('\n'.join(o)); print(n, links, antics, ribbons, len(fires), sum(chains(k) for k in K))
if __name__ == '__main__': main()
