"""Makes the sounds of the Last Sovereign, the Sea Bishop and the Drowned Cathedral.      python3 make_bosses.py [cue ...] [--words]
Every take replaces the file of the same name where it lies, with the same length, so nothing in the game has to change. --words only writes ACTIONS.md,
what happens in every one of them, from the descriptions the sounds are written under. Levels are set here: Unity is told not to raise them."""
import glob, json, os, re, sys, time, wave, zlib
from multiprocessing import Pool
import numpy as np
import kit, deep, sovereign, bishop, cathedral
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.abspath(os.path.join(HERE, '../../..')); BANK = os.path.join(ROOT, 'Assets/Resources/Resonance'); LOOPS = ('KingFire', 'KingDrag')
def where(k, t):
    if k in LOOPS: return os.path.join(ROOT, 'Assets/Resources/Kista/Sovereign/Sound', k + '.wav')
    return os.path.join(BANK, 'Kista' if k.startswith('King') else 'Cathedral', f'{k}_{t}.wav')
def level(k):
    c = deep.CUES[k]; return c['loud'] if c['loud'] is not None else float(np.clip(deep.SPEC[k]['loud'], -24, -12))
def one(a):
    k, t = a; c, s = deep.CUES[k], deep.SPEC[k]; kit.seed(zlib.crc32(f'{k}{t}'.encode())); x = np.asarray(c['make'](s['seconds'])); n = kit.N(s['seconds']); x = np.pad(x, (0, max(0, n - len(x))))[:n]
    if k in LOOPS:                                                                   # nothing that would show at the seam: shelf on a circle, and one gain
        f = np.fft.rfftfreq(n, 1 / kit.SR); x = np.fft.irfft(np.fft.rfft(x) * 10 ** (-.45 / (1 + (3400 / np.maximum(f, 1)) ** 3)) * (f > 28) / np.sqrt(1 + (f / 9500) ** 6), n); x *= 10 ** ((level(k) - kit.heard(x)) / 20); x = .9 * np.tanh(x / .9)
    else:
        quick = s['seconds'] < 1.4                                                    # a swing or a step must be over when it is over: the game's own hall rings after it
        if c['wet']: x = np.asarray(deep.hall(x / (np.abs(x).max() + 1e-9), min(c['room'], .9) if quick else c['room'], min(c['wet'], .08) if quick else c['wet']))
        x = kit.finish(x, level(k), down=c['down'], wet=.04, low=28, b=min(c['end'], s['seconds'] * .3))
    assert np.isfinite(x).all() and .02 < np.abs(x).max() < .985, k
    p = where(k, t); assert os.path.exists(p + '.meta'), p
    with wave.open(p, 'wb') as w: w.setparams((1, 2, kit.SR, 0, 'NONE', 'not compressed')); w.writeframes((x * 32767).round().astype('<i2').tobytes())
    m = open(p + '.meta', newline='').read(); q = re.sub(r'normalize: 1', 'normalize: 0', m)
    if q != m: open(p + '.meta', 'w', newline='').write(q)
    P = np.abs(np.fft.rfft(x)) ** 2; f = np.fft.rfftfreq(len(x), 1 / kit.SR); return dict(cue=k, take=t, seconds=round(len(x) / kit.SR, 3), loud=round(float(kit.heard(x)), 1), want=round(level(k), 1), peak=round(float(np.abs(x).max()), 2), centre=int((P * f).sum() / P.sum()), above4k=round(float(P[f > 4000].sum() / P.sum()), 4))
def words():
    out = ['# What happens in every sound of the Sovereign, the Sea Bishop and the Drowned Cathedral', '', 'Written by `make_bosses.py` from the descriptions in `sovereign.py`, `bishop.py` and `cathedral.py`. Each sound is made to its description.', '']; last = None
    for k, c in deep.CUES.items():
        if c['who'] != last: last = c['who']; out += ['', f'## {last}', '', '| Sound | What happens | Seconds | Takes |', '|---|---|---|---|']
        out.append(f"| {k} | {c['what']} | {deep.SPEC[k]['seconds']:g} | {deep.SPEC[k]['takes']} |")
    open(os.path.join(HERE, 'ACTIONS.md'), 'w', newline='\n').write('\n'.join(out) + '\n')
if __name__ == '__main__':
    words(); a = sys.argv[1:]; want = [k for k in deep.CUES if not a or k in a]; t = time.time()
    if '--words' in a: sys.exit()
    with Pool(4) as p: rows = p.map(one, [(k, i) for k in want for i in range(deep.SPEC[k]['takes'])], 1)
    print(len(rows), 'files,', len(want), 'sounds in', round(time.time() - t), 's'); json.dump(rows, open('/tmp/boss_rows.json', 'w'))
    p = os.path.join(BANK, 'Trims.txt'); s = open(p, newline='').read().splitlines(True); open(p, 'w', newline='').writelines(l for l in s if re.sub(r'_\d+$', '', l.split(' ')[0]) not in deep.CUES)
