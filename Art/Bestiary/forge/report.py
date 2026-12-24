# python3 report.py     writes ../REPORT.md: what was made, how it was looked at and what is still unproven.
# Figures are read from moves.json, flow.json, flesh.json, sway.json and Fires.json. What was wrong with each body, what was done and what is weak: overhaul/*.md.
import os, json
A = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..'); J = lambda n: json.load(open(f'{A}/{n}.json')); moves, flow, flesh, sway = map(J, 'moves flow flesh sway'.split())
fires = {b['name']: b for b in json.load(open(f'{A}/../../Assets/Resources/World/Bestiary/Fires.json'))['beasts']}
# name: title, what it is
K = {
 'Hound': ('Hollow Hound', 'A wolf that starved in the dark and went on hunting; its right flank has rotted through, and what moves it smoulders behind the ribs.'),
 'Scavenger': ('Dungeon Scavenger', 'Small, bent and clever, in a dead man\'s shirt, with everything it means to trade on its back and a blackthorn root for a club.'),
 'Skeleton': ('Crypt Skeleton', 'A warden of Kista\'s crypts, killed by a thrust under the left arm and buried with honour. Every bone is a bone of its own.'),
 'Knight': ('Grave Knight', 'Captain of the crypt guard, buried in his harness and still in it: plate over mail over padding, a winding cloak and a great sword.'),
 'Brute': ('Grave Brute', 'A cairn that got up: greywacke boulders round a packed core, bent under the coffin lid it was buried beneath.'),
 'Spider': ('Grave Spider', 'A hunter, not a weaver: long, low and black, with an ash-grey band of down over eyes and jaws.'),
 'Broodmother': ('Broodmother', 'A thick high shield on short strong legs round a swollen belly; her silk holds three egg sacs and somebody who came down here before you.'),
 'Bat': ('Gloom Bat', 'A spear-nosed hunter grown to the size of a hound, 1.65 m across: a heavy chest, the rest thin bone with skin drawn over it.'),
 'Mimic': ('Mimic', 'Shut, it is the dungeon\'s own coffer. Open, it is one animal that has grown into a box and holds it from inside.'),
 'Crystalback': ('Crystalback', 'A beast built to push, roofed in slate it grows itself; the mineral it eats stands along its spine in beds of crystal.'),
 'Burrower': ('Burrower', 'A wedge pushed from behind: a horny blind skull, two great shoulders, two spades, and a pair of ribbed membranes it listens with.'),
 'Sentinel': ('Foundry Sentinel', 'One of Kista\'s blast furnaces, set on legs when the gates were lost. Every ram and pipe runs from one part to the next.'),
 'Deepcrawler': ('Deepcrawler', 'A centipede of the cracks, nearly three metres long, with slate grown into its back.')}
# The variants, with their origin's blows. name: title, whose blows, what it is
V = {'Armored': ('Armored Scavenger', 'Scavenger', 'A heavier build under looted plate.'), 'Trickster': ('Scavenger Trickster', 'Scavenger', 'Lean and quick, in a patched hood and mantle, with gaits of its own.'), 'Alpha': ('Alpha Hollow Hound', 'Hound', 'What a Hollow Hound becomes if it eats for thirty years: a third heavier before, its head low under a boss of horn.'), 'Shadow': ('Shadow Hound', 'Hound', 'Black-grey, its hind part going up in smoke, blue light deep in the chest and in the eyes.'), 'Ancient': ('Ancient Grave Brute', 'Brute', 'It fell asleep against one of Kista\'s gates and got up in what is left of it: pillar drums, a lintel, a mural crown.'), 'Cursed': ('Cursed Grave Brute', 'Brute', 'A Grave Brute that something has seeded: the left side has broken open in violet mineral.')}
T = lambda x: ' / '.join(f'{int(t):,}' for t in x); KIND = 'flame smoke light spark glint'.split()
def main():
    n = sum(len(moves[k]['strikes']) for k in K); links = sum(len(flow[k]['links']) for k in K); antics = sum(len(moves[k]['antics']) for k in K); tris = [moves[k]['triangles'] for k in [*K, *V]]
    chains = lambda k: len(sway.get(k, {}).get('chains', [])); ribbons = sum(len(b.get('ribbons', [])) for b in fires.values())
    fx = lambda k: ', '.join(sorted({KIND[r['kind']] for r in fires[k]['ribbons']})) if k in fires and fires[k].get('ribbons') else 'sparks' if k in fires else 'none'
    o = [f'''# Bestiary delivery report

Every ordinary enemy of the game remade: 13 creatures and 6 variants, each in a body of its own, {n} attacks, {links} links from one attack into the next and {antics} movements that are not attacks. Bosses are not touched. All of it is on the branch `claude/bestiary-models` and none of it is merged.

## Where it stands

- **Completed:** models, textures, skeletons, animations, three levels of detail each, moving attacks, swinging hair and cloth, fire and light, materials for crystal, thin skin and smoke, hit areas, and the Unity import step.
- **Seen in pictures:** each creature from several sides, at game distance and in its attacks (`renders/<kind>/`). The pictures come from this project's own renderer, not from Unity.
- **Checked by measurement:** every exported body was read back with a second, independent reader and matched its source within 0.1 mm in every clip; clips, joining clips, blow times, textures and hit areas were compared with each other (`forge/proof.py`). Damage, reach and times of the thirteen are what they were.
- **Untested:** nothing has been opened in Unity. The game scripts were only checked for coding errors, and the two shaders (`BeastFlame`, `BeastHide`) could not be compiled here at all. Look in the game's light, feel, difficulty and frame rate are unproven.

| Creature | Triangles, near / middle / far | Attacks | Links | Swinging strands | Effects |
|---|---|---|---|---|---|''']
    o += [f'| {x[0]} | {T(moves[k]["triangles"])} | {len(moves[k]["strikes"])} | {len(flow[k]["links"])} | {chains(k) or "none"} | {fx(k.lower())} |' for k, x in [*K.items(), *V.items()]]
    o += ['\n## Creatures\n']
    for k, (t, d) in K.items():
        m = moves[k]; o += [f'### {t}\n\n{d}\n', f'- **Attacks:** ' + ', '.join(q['id'] for q in m['strikes']), f'- **Movements between attacks:** ' + ', '.join(q['id'] for q in m['antics']), f'- **Bones:** {m["bones"]}. **Hit areas added:** {len(flesh[k]["flesh"])}', f'- **What was done and what is still weak:** `overhaul/{k.lower()}.md`'] + [f'- **Files:** source `Art/Bestiary/beasts/{k.lower()}.py`, model `Assets/Resources/World/Bestiary/{k}.fbx`, textures `{k}_Skin_*`, pictures `Art/Bestiary/renders/{k.lower()}/`\n']
    o += ['## Variants\n\nWhole creatures with a body, a skeleton and clips of their own. They have the blows, times and figures of the creature they come from; what sets them apart in a fight is their rule in `CreatureVariants`. Without their own prefab the game falls back to its origin\'s body, tinted and with the old worn pieces, which no longer fit well.\n']
    o += [f'- **{t}** (a {of}\'s blows): {d} Source `Art/Bestiary/beasts/{k.lower()}.py`, model `Assets/Resources/World/Bestiary/{k}.fbx`, prefab `Own/{k}` once imported.' for k, (t, of, d) in V.items()]
    o += [f'''
## Attacks that move

- Attacks carry the body: charges, leaps, springs to either side, spinning advances. The Knight has a running onslaught, the Hound zigzags in and pounces, the Brute stampedes.
- Between attacks a creature circles, hops, feints, backs off or shows off (the Hound prances and bows), and goes from there straight into a blow.
- One attack leads into the next from wherever it left the body, and what follows depends on whether you dodged, blocked, parried or were hit. Up to 4 in a string for the Knight, Broodmother, Burrower and Deepcrawler, 2 for the Bat, 3 for the rest.
- In a simulated fight, damage a minute is 5% to 19% lower than when they stood still between blows, because they spend time moving. If they feel too gentle, that is the first thing to raise.
- Four creatures of the Drowned Cathedral (Relicback, Penitent, Sluice Eel, Immured) also link their attacks, 18 links in all. Their models are not touched.

## Hair, cloth and fire

- **Hair and cloth:** short chains of bones that lag, swing and settle, driven by the creature's own motion and stopped by the body and the floor. {sum(chains(k) for k in K)} strands on the thirteen, {sum(chains(k) for k in V)} on the variants. Creatures with nothing loose on them have none (table above).
- **Fire and light:** drawn by one custom shader from layered noise, with no picture files: flames, smoke, cold light, sparks and crystal glints. {ribbons} ribbons on {len(fires)} creatures; they stream behind a creature that runs, flare in its attacks and die with it. The Scavenger, the Armored, the Trickster, the Mimic and the two spiders have none.

## Changes to the game's scripts

- `BeastSway` (new) swings the hair and cloth; `BeastFire` (new) and `BeastFlame.shader` (new) draw the fire; `FxBeast` lights it.
- `MonsterStrings` and `MonsterLively` (new) link the attacks and move the creatures between them; `MonsterBrain`, `MonsterMotion` and `MonsterDefinition` carry it.
- Hit areas cover the new bodies: 90% to 97% of each can be hit (`MonsterVolumes`); where an old named area stood in the air beside the new body it was moved onto it.
- `BeastHide.shader` (new): crystal on the Crystalback and the Cursed Brute, light through the Bat's wings and the Burrower's frills, dithered smoke on the Shadow Hound. Without it the import uses the ordinary shader.
- The Mimic shows the real chest until it reveals itself (`Mimic`); variants stand in bodies of their own (`CreatureBody`, `CreatureVariants`).

## Known limits shared by all

- Each creature uses one set of textures (2048, or 4096 for what is larger than a man), a small second one for the far copy, and one of 1024 for hair if it has any.
- Monster sounds are being made separately; until they are merged, new attacks borrow the closest existing sound.
- The old models stay in the project until you approve these.

## To bring it into Unity

Open the branch, then run **Dungeon > Bestiary > Import everything**. It logs a pass or fail for every creature.
''']; open(f'{A}/REPORT.md', 'w').write('\n'.join(o)); print(n, links, antics, ribbons, len(fires), sum(chains(k) for k in K))
if __name__ == '__main__': main()
