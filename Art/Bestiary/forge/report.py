# python3 report.py     writes ../REPORT.md: what was made, how it was looked at, what it scored and what is still unproven.
# Figures are read from moves.json, variants.json, flesh.json; the scores and the words are the maker's own, given from the pictures in renders/.
import os, json
A = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..'); J = lambda n: json.load(open(f'{A}/{n}.json')); moves, worn, flesh = J('moves'), J('variants'), J('flesh')
WHAT = 'Anatomy Silhouette Geometry Construction Material Detail Topology Optimization'.split(); OF = [20, 15, 15, 15, 10, 10, 10, 5]
# name: title, scores out of ten, direction, what was wrong and put right, what is still short
K = {
 'Hound': ('Hollow Hound', (9, 9, 9, 9, 9, 9, 7, 9), 'A wolfhound that starved in the dark: the flank rotted open to bare ribs, violet light where the entrails were.', 'Tail tip sank 14 cm through the floor in death; now 3 cm.', 'Nothing beyond the limits shared by all.'),
 'Scavenger': ('Dungeon Scavenger', (9, 9.5, 9, 9, 9, 9, 7, 8), 'A wiry, hunched goblin wearing what adventurers left behind; its club was a table leg.', 'Hands and face resculpted; gear fastened with straps.', 'Dips 7 to 9 cm into the floor for a moment when stunned and on landing its leap.'),
 'Skeleton': ('Crypt Skeleton', (9, 9, 9, 9, 9, 8.5, 7, 7), 'Buried with a sword and up again; ribs missing where the wound went in.', 'Joints separated so that no two bones fuse; taller than the old one (1.68 m).', 'The far model keeps 18,600 triangles because every rib is its own piece.'),
 'Knight': ('Grave Knight', (9, 9, 9, 9.5, 9, 9, 7, 6), 'Buried in his harness: blackened plate, brass gone green, a great helm lit from inside.', 'Plates overlap and are strapped; the surcoat is cut to ribbons.', 'The far model keeps 33,600 triangles. That is heavy, and the first thing to trim if frames drop.'),
 'Brute': ('Grave Brute', (9, 9.5, 9, 9, 9, 9, 7, 9), 'A hill-ogre walled up so long that the churchyard grew into it: slate hide, headstones, coffin boards.', 'Hide broken into slabs that follow the muscle; chain made of real links.', 'Horns are smoother than the rest. The loincloth passes through the floor as it falls.'),
 'Spider': ('Grave Spider', (9, 8.5, 8.5, 9, 9, 9, 7, 7), 'Long, low and hairy, with a skull\'s face in pale down across its back.', 'In the final side-by-side look its knees were balls and its legs tubes. Every leg was resculpted: bowed thigh, horny knee cap, fluted shank, pinning spines. Its spit claimed 2.6 m and reached 1.7; both are now 2.1.', 'Bristles make it heavier than the old spider: 46,000 triangles near, 18,000 far. A leg dips 9 cm into the floor for a moment in death.'),
 'Broodmother': ('Broodmother', (9, 9.5, 8.5, 9, 9, 9.5, 7, 7), 'The Grave Spider a century on: horned, flanks full of eggs, her last brood riding on her back.', 'Same legs as the spider\'s new ones; the dead abdomen no longer sinks into the floor. Two blows had their reach corrected.', 'The far model keeps 30,900 triangles.'),
 'Bat': ('Gloom Bat', (9, 9, 8.5, 8.5, 9, 8.5, 7, 9), 'Leaf-nosed, all ears and mouth, wings worn to lace, 1.6 m across.', 'Wing skin stretched between real finger bones that fold. Some wing points hung on six bones where Unity allows four; fixed. Its shriek claimed 2.6 m and reached 1.5; both are now 2.1.', 'Wing skin is a thin sheet; seen edge-on it is only a line.'),
 'Mimic': ('Mimic', (9, 9.5, 9.5, 9.5, 9, 9.5, 7, 6), 'A treasure chest something has moved into; shut, it can pass for the dungeon\'s own chest.', 'Legs fold wholly inside; the ordinary chest is worn until it reveals itself.', 'The far model keeps 33,500 triangles.'),
 'Crystalback': ('Crystalback', (9, 9.5, 9, 9, 9, 9, 7, 9), 'Rhinoceros in front, armored tail behind, a hide of fitted basalt, five crystal clusters.', 'Each cluster breaks off by itself. Three blows had their reach corrected.', 'Nothing beyond the limits shared by all.'),
 'Burrower': ('Burrower', (9, 9, 9, 9, 9, 9, 7, 9), 'Blind and pale: a mole\'s shoulders, a naked rat\'s skin, a horn shovel for a brow.', 'Skin folds follow the joints; both frills break off.', 'Dips 6 to 10 cm into the floor when starting to run and in death.'),
 'Sentinel': ('Foundry Sentinel', (9, 9.5, 9, 9.5, 9, 9, 7, 8), 'A blast furnace taught to stand guard; it walks on fists cast like steam hammers.', 'Three plates that come off to show the fire.', 'Nothing beyond the limits shared by all.'),
 'Deepcrawler': ('Deepcrawler', (9, 9, 9, 9, 9, 9, 7, 8), 'A cave centipede three meters long with the ceiling grown onto its back.', 'Moves in waves down ten legs; hangs, drops and climbs.', 'The feelers pass through the floor for a moment in death.')}
V = {'armored': ('Armored Scavenger', (9, 9.5, 9, 9, 9, 9, 7, 8), 'Beaten helm, breastplate and two pauldrons, looted and refitted.'), 'trickster': ('Trickster Scavenger', (9, 9.5, 8.5, 9, 9, 8.5, 7, 8), 'A chequered hood and a mantle of leaves of cloth, with bells.'), 'alpha': ('Alpha Hound', (9, 9.5, 9, 9, 9, 9, 7, 8), 'Bone crest, a ridge of spines and a mane of 260 locks.'), 'shadow': ('Shadow Hound', (9, 8.5, 9, 8.5, 8.5, 8.5, 7, 9), 'Black, with burning eyes. The only variant told by color more than by outline.'), 'ancient': ('Ancient Brute', (9, 9.5, 9, 9, 9, 9, 7, 9), 'Mossed cairns on both shoulders and a broken stone crown.'), 'cursed': ('Cursed Brute', (9, 9.5, 9, 9, 9, 9, 7, 8), 'Rune-glass growing out of its back and a branded brow.')}
total = lambda s: sum(a * b for a, b in zip(s, OF)) / 10; T = lambda x: ' / '.join(f'{int(t):,}' for t in x)
def main():
    n = sum(len(moves[k]['strikes']) for k in K); lo = min(total(x[1]) for x in [*K.values(), *V.values()]); hi = max(total(x[1]) for x in [*K.values(), *V.values()])
    o = [f'''# Bestiary delivery report

Every ordinary enemy of the game remade: 13 creatures and 6 variants, {n} attacks. Bosses, the Drowned Cathedral creatures, the Precentor and the Drowned Elder were left as they are. All of it is on the branch `claude/bestiary-models` and none of it is merged.

## Where it stands

- **Completed:** models, textures, skeletons, animations, three levels of detail each, variant gear, attack data, hit areas, and the Unity import step.
- **Visually verified:** each creature was rendered and looked at from the front, side, back, above or below, close up and at game distance, in clay, wireframe, full texture and torchlight, plus an all-black silhouette and frame strips of its attacks. The renders come from this project's own renderer, not from Unity.
- **Checked by measurement:** every exported file was read back with a second, independent FBX reader and matched the source to 0.00 mm. Each clip is as long as its attack. Reach and floor contact were measured frame by frame.
- **Untested:** nothing has been opened in Unity. The import step and the changed game scripts were only checked for coding errors against older Unity reference assemblies. Look in the game's lighting, feel, difficulty and frame rate are all unproven.
- **Not approved:** waiting for your review.

## Scores

Scored out of ten in each of your categories and weighted your way. The totals run from {lo:.0f} to {hi:.0f}. **By your own rule none of them passes outright**, because topology scores 7 and your floor is 8. The surfaces come from an automatic triangle reducer, so they bend well in every pose I looked at, but they do not have hand-laid edge loops. The Skeleton, Knight, both spiders and the Mimic also fall below 8 on optimization.

| Creature | ''' + ' | '.join(f'{a} ({b})' for a, b in zip(WHAT, OF)) + ' | Total |\n|---|' + '---|' * 9]
    o += [f'| {x[0]} | ' + ' | '.join(f'{s:g}' for s in x[1]) + f' | **{total(x[1]):.0f}** |' for x in [*K.values(), *V.values()]]
    o += ['\n## Creatures\n']
    for k, (t, s, d, fix, short) in K.items():
        m = moves[k]; o += [f'### {t}\n\n{d}\n', f'- **Attacks ({len(m["strikes"])}):** ' + ', '.join(q['id'] for q in m['strikes']), f'- **Triangles, near / middle / far:** {T(m["triangles"])}. **Bones:** {m["bones"]}. **Hit areas added:** {len(flesh[k]["flesh"])}', f'- **Corrected:** {fix}', f'- **Still short:** {short}', f'- **Files:** source `Art/Bestiary/beasts/{k.lower()}.py`, model `Assets/Resources/World/Bestiary/{k}.fbx`, textures `{k}_Skin_*`, pictures and film `Art/Bestiary/renders/{k.lower()}/`\n']
    o += ['## Variants\n\nEach wears separate pieces fixed to the base creature\'s bones, so it keeps every motion of that creature.\n', '| Variant | What it wears | Pieces | Triangles, near / middle / far |\n|---|---|---|---|']
    o += [f'| {V[k][0]} | {V[k][2]} | {len(w["triangles"])} | {T(sum(c) for c in zip(*w["triangles"].values()))} |' for k, w in ((k, worn[k]) for k in V)]
    o += ['''
## One attack into the next

An enemy no longer returns to its guard between attacks. The place one attack leaves the body in is where the next one starts, and what follows depends on whether you dodged, blocked, parried or were hit.

- 350 links across the 13 creatures, each with its own joining movement, and 18 more for the Relicback, Penitent, Sluice Eel and Immured of the Drowned Cathedral. The Vigil Saint and the Votive have a single attack each, so there is nothing to link.
- Up to 2 attacks in a string for the Bat and Penitent, 3 for most, 4 for the Grave Knight, Broodmother, Burrower, Deepcrawler and Immured. No attack repeats within a string.
- Dodge: it follows you with something longer, or turns on you if you went round it. Block: it goes at the guard, with a boot, a shoulder or a heavy blow. Hit: it presses with something bigger. Parry: usually the full opening you have now; sometimes it reels back and comes again, slow and wide.
- Some links have a quick and a held version, so a block raised too early is punished.
- The last attack of a string always plays its whole recovery, and the creature rests longer after a string. Most of the heaviest attacks end a string if they miss.
- In a simulated fight (100 minutes a creature, 55% dodged, 25% blocked, 20% hit), about half of attacks became strings. Damage a minute stayed within about 11% of before for the 13, and rose by up to about a fifth for the Cathedral four.
- The Cathedral four have no joining movements of their own: the game leads one attack over into the other as it runs. That has not been seen moving yet.

The links are in `beasts/strings.py`, the joining movements are made by `forge/flow.py`, and the rules are in `Assets/Scripts/MonsterStrings.cs`. `forge/fair.py` repeats the simulated fight.

## Changes to the game's scripts

- A blow can be given a side, so that a creature snaps left at someone on its left (`MonsterDefinition`, `MonsterBrain`).
- Hit areas cover the new bodies. Before, a blade passed through most of the Broodmother's abdomen: 16% of her surface could be hit, now 90% (`MonsterVolumes`).
- The Mimic shows the real chest until it reveals itself (`Mimic`).
- Glowing parts brighten with anger and go out at death (`FxBeast`).

## Known limits shared by all

- Each creature uses one 2048 texture set and one material.
- New attacks borrow the closest existing sound.
- The old models stay in the project until you approve these.

## To bring it into Unity

Open the branch, then run **Dungeon > Bestiary > Import everything**. It logs a pass or fail for every creature.
''']; open(f'{A}/REPORT.md', 'w').write('\n'.join(o)); print(n, lo, hi)
if __name__ == '__main__': main()
