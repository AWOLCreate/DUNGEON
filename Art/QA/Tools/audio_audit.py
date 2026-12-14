"""QA: objective measurements of every .wav under Assets/Resources/Resonance. Read-only on the game files.

This measures what can be measured without ears: format, level, clipping, DC offset, silence before the
onset, how long the tail rings, and how much of the energy is above 4 kHz. It is not a listening test.

Run:  <blender python> Art/QA/Tools/audio_audit.py
Writes Art/QA/Evidence/audio_audit.csv and prints a summary.
"""
import wave, sys, csv
from pathlib import Path
import numpy as np

root = Path(__file__).resolve().parents[3]
src = root / 'Assets' / 'Resources' / 'Resonance'
out = root / 'Art' / 'QA' / 'Evidence'
out.mkdir(parents=True, exist_ok=True)

def db(x):
    return -120.0 if x <= 1e-6 else 20 * np.log10(x)

rows = []
for path in sorted(src.rglob('*.wav')):
    try:
        with wave.open(str(path), 'rb') as w:
            ch, width, sr, n = w.getnchannels(), w.getsampwidth(), w.getframerate(), w.getnframes()
            raw = w.readframes(n)
    except Exception as e:  # float or extensible wav headers are reported, not guessed at
        rows.append(dict(folder=path.parent.name, file=path.name, error=str(e)))
        continue
    if width == 2:
        x = np.frombuffer(raw, '<i2').astype(np.float64) / 32768
    elif width == 3:
        b = np.frombuffer(raw, np.uint8).reshape(-1, 3)
        x = ((b[:, 0].astype(np.int32) | (b[:, 1].astype(np.int32) << 8) | (b[:, 2].astype(np.int8).astype(np.int32) << 16))).astype(np.float64) / 8388608
    elif width == 1:
        x = (np.frombuffer(raw, np.uint8).astype(np.float64) - 128) / 128
    else:
        rows.append(dict(folder=path.parent.name, file=path.name, error=f'{width*8}-bit'))
        continue
    x = x.reshape(-1, ch).mean(axis=1) if ch > 1 else x
    if len(x) == 0:
        rows.append(dict(folder=path.parent.name, file=path.name, error='empty'))
        continue
    peak = float(np.abs(x).max())
    rms = float(np.sqrt((x ** 2).mean()))
    clipped = int((np.abs(x) >= 0.999).sum())
    dc = float(x.mean())
    # 5 ms envelope
    hop = max(1, sr // 200)
    env = np.sqrt(np.convolve(x ** 2, np.ones(hop) / hop, 'same'))
    top = env.max()
    onset = int(np.argmax(env > top * 0.1)) if top > 0 else 0
    loud = int(np.argmax(env))
    # time from the loudest point until the envelope stays 30 dB below it: a long value on a short hit means a baked tail
    below = np.nonzero(env[loud:] > top * 10 ** (-30 / 20))[0]
    ring = (below[-1] if len(below) else 0) / sr
    # level in the last 10 ms: a cue that stops while still loud clicks
    tail = float(np.abs(x[-max(1, sr // 100):]).max())
    spec = np.abs(np.fft.rfft(x)) ** 2
    hz = np.fft.rfftfreq(len(x), 1 / sr)
    total = spec.sum() or 1
    centroid = float((spec * hz).sum() / total)
    high = float(spec[hz >= 4000].sum() / total)
    low = float(spec[hz < 120].sum() / total)
    rows.append(dict(folder=path.parent.name, file=path.name, error='', sr=sr, ch=ch, bits=width * 8,
                     seconds=round(len(x) / sr, 3), peak_db=round(db(peak), 1), rms_db=round(db(rms), 1),
                     crest_db=round(db(peak) - db(rms), 1), clipped=clipped, dc=round(dc, 4),
                     lead_ms=round(onset / sr * 1000, 1), ring_s=round(ring, 3), end_db=round(db(tail), 1),
                     centroid_hz=round(centroid), above4k=round(high, 3), below120=round(low, 3)))

fields = ['folder', 'file', 'error', 'sr', 'ch', 'bits', 'seconds', 'peak_db', 'rms_db', 'crest_db', 'clipped', 'dc',
          'lead_ms', 'ring_s', 'end_db', 'centroid_hz', 'above4k', 'below120']
with open(out / 'audio_audit.csv', 'w', newline='') as f:
    w = csv.DictWriter(f, fieldnames=fields)
    w.writeheader()
    w.writerows(rows)

good = [r for r in rows if not r.get('error')]
print(f'files {len(rows)}  unreadable {len(rows) - len(good)}')
def show(title, items, fmt):
    items = list(items)
    print(f'\n{title}: {len(items)}')
    for r in items[:25]:
        print('   ' + fmt(r))
print('formats:', sorted({(r["sr"], r["ch"], r["bits"]) for r in good}))
show('unreadable', (r for r in rows if r.get('error')), lambda r: f'{r["folder"]}/{r["file"]} {r["error"]}')
show('clipped samples', (r for r in good if r['clipped'] > 0), lambda r: f'{r["folder"]}/{r["file"]} {r["clipped"]} samples, peak {r["peak_db"]} dB')
show('DC offset over 0.01', (r for r in good if abs(r['dc']) > 0.01), lambda r: f'{r["folder"]}/{r["file"]} {r["dc"]}')
show('silence before onset over 30 ms', (r for r in good if r['lead_ms'] > 30), lambda r: f'{r["folder"]}/{r["file"]} {r["lead_ms"]} ms')
show('ends louder than -40 dB (possible click)', (r for r in good if r['end_db'] > -40), lambda r: f'{r["folder"]}/{r["file"]} {r["end_db"]} dB')
show('peak below -12 dB (quiet source)', (r for r in good if r['peak_db'] < -12), lambda r: f'{r["folder"]}/{r["file"]} {r["peak_db"]} dB')
show('less than 1% of energy above 4 kHz (dull)', (r for r in good if r['above4k'] < 0.01), lambda r: f'{r["folder"]}/{r["file"]} centroid {r["centroid_hz"]} Hz')
print('\nper folder: count, median peak dB, median rms dB, median seconds, median ring s, median centroid Hz')
for folder in sorted({r['folder'] for r in good}):
    g = [r for r in good if r['folder'] == folder]
    med = lambda k: float(np.median([r[k] for r in g]))
    print(f'   {folder:10} {len(g):3}  {med("peak_db"):6.1f} {med("rms_db"):6.1f} {med("seconds"):6.2f} {med("ring_s"):6.2f} {med("centroid_hz"):7.0f}')
# loudness spread between variations of the same cue
print('\nvariation groups whose rms differs by more than 6 dB:')
groups = {}
for r in good:
    groups.setdefault((r['folder'], r['file'].rsplit('_', 1)[0]), []).append(r['rms_db'])
n = 0
for (folder, cue), v in sorted(groups.items()):
    if len(v) > 1 and max(v) - min(v) > 6:
        n += 1
        print(f'   {folder}/{cue} {min(v)} to {max(v)} dB')
print(f'   {n} of {len(groups)} cue groups')
