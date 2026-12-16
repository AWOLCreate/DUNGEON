"""Even out the takes of every cue as the game actually plays them (audio pass 2, mix levels).

Unity imports every bank clip with 'normalize' on: each take is raised to full peak, so in game a take's level is
set by its crest factor, not by the loudness the generators matched. Takes of one cue could differ by up to 8 dB
(a latch, a sword draw, a hound's alert), so the same action came out loud one time and quiet the next.
This measures each take after peak normalisation (100 ms windowed loudness) and writes a trim that brings it to the
median of its cue's takes: at most 3 dB up, 6 dB down, and only where it is 1 dB or more. The cue's own level, and
so the balance between cues, is unchanged. AudioCuePlayer applies the trim when it plays the take.

Run with Blender's Python:  python -I Art/Sound/trim.py     writes Assets/Resources/Resonance/Trims.txt
"""
import re
import sys
from collections import defaultdict
from pathlib import Path
import numpy as np

sys.path.insert(0, str(Path(__file__).parent))
from dsp import BANK, read


def played(path):
    x, sr = read(path)
    x = x / (np.abs(x).max() + 1e-9)
    w = int(0.1 * sr)
    if len(x) <= w:
        return 10 * np.log10((x ** 2).mean() + 1e-12)
    return 10 * np.log10(np.convolve(x ** 2, np.ones(w) / w, 'valid').max() + 1e-12)


if __name__ == '__main__':
    takes = defaultdict(list)
    for p in sorted(BANK.rglob('*.wav')):
        m = re.match(r'(.+)_(\d+)$', p.stem)
        if m:
            takes[m.group(1)].append((p.stem, played(p)))
    lines, worst = [], 0.0
    for key, ts in sorted(takes.items()):
        if len(ts) < 2:
            continue
        mid = float(np.median([l for _, l in ts]))
        for name, l in ts:
            t = float(np.clip(mid - l, -6, 3))
            if abs(t) >= 1:
                lines.append(f'{name} {t:.1f}')
                worst = max(worst, abs(mid - l))
    out = BANK / 'Trims.txt'
    out.write_text('\n'.join(lines) + '\n')
    print(f'TRIM {len(lines)} takes trimmed across {len(takes)} cues; largest correction {worst:.1f} dB -> {out}')
