"""Makes every creature's sounds.      python3 make.py [name ...] [--out folder]
Needs numpy, scipy and numba. Writes <Creature><Call>_<take>.wav and, for each attack, <Creature><Attack>_<take>.wav (the wind-up, as long as the attack's own)
and <Creature><Attack>Hit_<take>.wav (the blow) into Assets/Resources/Resonance/Beasts, with the .meta Unity needs. The levels are set here, so they are imported as they are."""
import json, os, sys, time, uuid, wave, zlib
from multiprocessing import Pool
import numpy as np
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.abspath(os.path.join(HERE, '../../..')); BANK = os.path.join(ROOT, 'Assets/Resources/Resonance')
sys.path.insert(0, HERE)
import kit, beasts, iron
from beasts import KINDS, VARIANTS, CALLS, NAMED

# How loud each is to the ear, dB below full (the sounds they replace, as the game played them, were at these levels).
LOUD = dict(Idle=-19., Alert=-14., Hurt=-14.5, Stun=-15.5, Death=-13.5, Step=-20., wind=-18.5, blow=-15., antic=-17., Dodge=-20., named=-17.)
MOVES = json.load(open(os.path.join(ROOT, 'Art/Bestiary/moves.json')))
META = open(os.path.join(HERE, 'wav.meta')).read()

def jobs():
    out = []
    for name in KINDS:
        for c in CALLS: out.append((name, 'call', c, name + c, 3, LOUD[c], 0))
        out.append((name, 'call', 'Step', name + 'Step', KINDS[name].steps + 1, KINDS[name].loud.get('Step', LOUD['Step']), 0)); out.append((name, 'call', 'Dodge', name + 'Dodge', 3, LOUD['Dodge'], 0))
        for a in MOVES[name]['antics']:
            if hasattr(KINDS[name], a['id']): out.append((name, 'call', a['id'], name + a['id'], 2, LOUD['antic'], a['seconds']))
        for m in MOVES[name]['strikes']:
            out.append((name, 'wind', m['id'], name + m['id'], 2, LOUD['wind'], m['startup'])); out.append((name, 'blow', m['id'], name + m['id'] + 'Hit', 3, LOUD['blow'], m['active']))
        for cue, c in NAMED.get(name, {}).items(): out.append((name, 'named', c, cue, 3, LOUD['named'], 0))
    for name in VARIANTS:
        for c in CALLS: out.append((name, 'call', c, name + c, 3, LOUD[c], 0))
        for m in [m for k in KINDS if issubclass(VARIANTS[name], KINDS[k]) for m in MOVES[k]['strikes']]:
            if VARIANTS[name].winds or m['id'] in VARIANTS[name].own: out.append((name, 'wind', m['id'], name + m['id'], 2, LOUD['wind'], m['startup']))
            if m['id'] in VARIANTS[name].own: out.append((name, 'blow', m['id'], name + m['id'] + 'Hit', 3, LOUD['blow'], m['active']))
    for cue, (make, takes, loud) in iron.CUES.items(): out.append(('Colossus', 'iron', None, cue, takes, loud, 0))
    return out

def render(job, take):
    name, what, k, cue, takes, loud, sec = job
    kit.seed(zlib.crc32(f'{cue}{take}'.encode()))
    if what == 'iron': return kit.finish(iron.CUES[cue][0](), loud, down=9, wet=.05, low=28, b=.05)
    b = {**KINDS, **VARIANTS}[name]()
    x = b.wind(k, sec) if what == 'wind' else b.blow(k, sec) if what == 'blow' else getattr(b, k)()
    return kit.finish(x, loud, b=.05 if what != 'blow' else .08)

def folder(path):
    os.makedirs(path, exist_ok=True); m = path + '.meta'
    if not os.path.exists(m): open(m, 'w', newline='\n').write(f'fileFormatVersion: 2\nguid: {uuid.uuid5(uuid.NAMESPACE_URL, "dungeon/" + os.path.relpath(path, ROOT)).hex}\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {{}}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n')

def one(a):
    job, out = a; lines = []; name, what, k, cue, takes, loud, sec = job
    where = os.path.join(BANK, name) if what in ('named', 'iron') else os.path.join(BANK, 'Beasts', name)
    # What the creature already had by this name is replaced where it lies: two files of one name would both be drawn on.
    if os.path.exists(os.path.join(BANK, name, cue + '_0.wav')): where = os.path.join(BANK, name)
    if out: where = os.path.join(out, name)
    os.makedirs(where, exist_ok=True)
    for t in range(takes, 9):
        for end in ('.wav', '.wav.meta'):
            if not out and os.path.exists(os.path.join(where, f'{cue}_{t}{end}')): os.remove(os.path.join(where, f'{cue}_{t}{end}'))
    for t in range(takes):
        x = render(job, t); s = np.abs(np.fft.rfft(x)) ** 2; f = np.fft.rfftfreq(len(x), 1 / kit.SR); p = os.path.join(where, f'{cue}_{t}.wav')
        assert np.isfinite(x).all() and np.abs(x).max() < .985, f'{cue}: not a sound'
        with wave.open(p, 'wb') as w: w.setparams((1, 2, kit.SR, 0, 'NONE', 'not compressed')); w.writeframes((x * 32767).round().astype('<i2').tobytes())
        if not out:
            m = p + '.meta'; guid = open(m).read().split('guid: ')[1].split()[0] if os.path.exists(m) else uuid.uuid5(uuid.NAMESPACE_URL, f'dungeon/beasts/{cue}_{t}').hex
            open(m, 'w', newline='\n').write(META.replace('GUID', guid))
        lines.append(dict(cue=cue, take=t, kind=what, who=name, seconds=round(len(x) / kit.SR, 3), centre=int((s * f).sum() / s.sum()), above4k=round(float(s[f > 4000].sum() / s.sum()), 4), loud=round(float(kit.heard(x)), 1), peak=round(float(np.abs(x).max()), 2), path=p))
    return lines

if __name__ == '__main__':
    a = sys.argv[1:]; out = a[a.index('--out') + 1] if '--out' in a else None; want = [w for w in a if not w.startswith('--') and w != out]; t = time.time()
    todo = [j for j in jobs() if not want or j[0] in want or j[3] in want]
    if not out:
        folder(os.path.join(BANK, 'Beasts')); [folder(os.path.join(BANK, 'Beasts', n)) for n in list(KINDS) + list(VARIANTS)]
    with Pool(4) as p: rows = [r for ls in p.imap_unordered(one, [(j, out) for j in todo], 4) for r in ls]
    rows.sort(key=lambda r: (r['who'], r['cue'], r['take'])); print(f'{len(rows)} files, {len(todo)} sounds, {sum(r["seconds"] for r in rows):.0f} s of sound in {time.time() - t:.0f} s')
    if not out:
        # Trims even out takes Unity raises to full peak on import. These are not raised, so theirs are taken out.
        ours = {f'{r["cue"]}_{r["take"]}' for r in rows} | {f'{r["cue"]}_{t}' for r in rows for t in range(9)}; p = os.path.join(BANK, 'Trims.txt'); s = open(p, newline='').read().splitlines(True); open(p, 'w', newline='').writelines(l for l in s if l.split(' ')[0] not in ours)
    if not want: [r.pop('path') for r in rows]; open(os.path.join(HERE, 'made.json'), 'w', newline='\n').write('[\n' + ',\n'.join(json.dumps(r) for r in rows) + '\n]\n')
    json.dump(rows, open('/tmp/rows.json', 'w'))
