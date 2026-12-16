"""Cues built from real recordings (see Art/Sound/LICENSES.md for every source).

Raw downloads stay outside the repo in C:/Users/Titan/Documents/Dungeon-audio-sources. This script
trims, pitch-varies, filters and layers them, and writes the game's cues at the loudness of the cue
each replaces. Where a recording alone lacks weight (a knife slice standing in for a sword hit),
a synthesized body layer from swords.py is mixed under it.

Run with Blender's Python:  python -I Art/Sound/recorded.py
(The sources are WAV conversions of the downloaded OGGs: see convert step in LICENSES.md.)
"""
import sys
from pathlib import Path
import numpy as np

sys.path.insert(0, str(Path(__file__).parent))
from dsp import *  # noqa: F401,F403
import dsp
import swords

SRC = Path('C:/Users/Titan/Documents/Dungeon-audio-sources')
KENNEY = SRC / 'kenney-rpg-audio/wav'


def load(path):
    x, sr = read(path)
    if sr != SR:
        n = int(len(x) * SR / sr)
        x = np.interp(np.arange(n) * sr / SR, np.arange(len(x)), x)
    return x


def k(name):
    return load(KENNEY / f'{name}.wav')


def trim(x, floor_db=-50, pre=0.003, tail=0.03):
    """Cut leading and trailing silence."""
    a = np.abs(x)
    th = a.max() * 10 ** (floor_db / 20)
    idx = np.nonzero(a > th)[0]
    if len(idx) == 0:
        return x
    s = max(0, idx[0] - int(pre * SR))
    e = min(len(x), idx[-1] + int(tail * SR))
    return x[s:e]


def pitch(x, ratio):
    """Varispeed: ratio > 1 is higher and shorter (like tape), which keeps transients natural."""
    n = int(len(x) / ratio)
    return np.interp(np.arange(n) * ratio, np.arange(len(x)), x)


def fit(x, d):
    """Pad or cut to d seconds with a short fade."""
    n = int(d * SR)
    if len(x) >= n:
        y = x[:n].copy()
        f = min(int(0.03 * SR), n // 4)
        y[-f:] *= np.linspace(1, 0, f)
        return y
    return np.concatenate([x, np.zeros(n - len(x))])


def eq(x, low=None, high=None, tilt_db_per_oct=0.0, pivot=1000):
    def g(f):
        m = np.ones_like(f)
        if low:
            m *= (f / low) ** 2 / np.sqrt(1 + (f / low) ** 4)
        if high:
            m *= 1 / np.sqrt(1 + (f / high) ** 4)
        if tilt_db_per_oct:
            m *= 10 ** (tilt_db_per_oct * np.log2(np.maximum(f, 20) / pivot) / 20)
        return m
    return spectral(x, g)


def mix(*parts, d=None):
    n = max(int(at * SR) + len(s) for at, s, g in parts)
    if d:
        n = max(n, int(d * SR))
    y = np.zeros(n)
    for at, s, g in parts:
        i = int(at * SR)
        y[i:i + len(s)] += g * s / (np.abs(s).max() + 1e-9)
    return y


def count(key):
    return len(sorted(BANK.rglob(f'{key}_*.wav')))


def cue(key, make):
    emit(None, key, count(key), make)


if __name__ == '__main__':
    seed(31)
    steps = [trim(k(f'footstep0{i}')) for i in range(10)]

    # Footsteps on wood: the recordings as they are (heel and toe of a boot on boards).
    cue('Wood', lambda i: fit(pitch(steps[i], r(0.95, 1.04)), 0.43))
    # Stone: the same boots, drier and brighter (less board resonance, harder contact).
    cue('Stone', lambda i: fit(eq(pitch(steps[4 + i], r(1.04, 1.1)), low=220, tilt_db_per_oct=2.5), 0.43))
    # Dirt: softened, low and dull, with a little grit from the synthesized surface model.
    cue('Dirt', lambda i: fit(mix((0, eq(pitch(steps[(i + 6) % 10], r(0.86, 0.92)), high=1600), 1.0),
                                  (0.004, bandnoise(int(0.2 * SR), 1200, 4000) * env(clock(0.2), 0.002, 0.04), 0.18)), 0.43))

    # Doors: real wooden doors with their latch and hinge.
    doors = [k('doorOpen_1'), k('doorOpen_2'), k('doorClose_3')]
    cue('Door', lambda i: trim(pitch(doors[i], r(0.94, 1.02))))
    latches = [k('metalLatch'), k('metalClick'), k('beltHandle1')]
    cue('Latch', lambda i: trim(pitch(latches[i], r(0.92, 1.05))))

    # A chest lid that is really a mimic: real wood creaks, slowed and lowered for a heavier lid.
    creaks = [k('creak1'), k('creak2'), k('creak3'), k('creak1')]
    cue('MimicCreak', lambda i: trim(pitch(creaks[i], [0.82, 0.86, 0.8, 0.74][i])))

    # Drawing a sword: a real blade drawn from a sheath, slowed for a longer, heavier blade, with the
    # modelled blade ring under the end.
    draws = [k('drawKnife1'), k('drawKnife2'), k('drawKnife3')]

    def draw(i):
        x = trim(pitch(draws[i], r(0.78, 0.86)))
        ring = swords.clash(d=0.7, ring=0.6, bright=1.3, grind=0, crack=0.1, two=False)
        return mix((0, x, 1.0), (max(0, len(x) / SR - 0.08), ring, 0.22))
    cue('Draw', draw)

    # A blade into a body: a real knife slice or chop over a synthesized dull body thump.
    cuts = [k('knifeSlice'), k('knifeSlice2'), k('chop')]

    def hit(i, heavy=False, fatal=False):
        x = trim(pitch(cuts[i], r(0.85, 0.95) if not heavy else r(0.72, 0.8)))
        body = swords.blade_hit(heavy=heavy, fatal=fatal)
        body = eq(body, high=900)
        return mix((0, x, 1.0), (0, body, 0.75 if heavy else 0.55))
    cue('Slash', lambda i: hit(i))
    cue('Heavy', lambda i: hit(i, heavy=True))
    cue('Fatal', lambda i: hit(i, heavy=True, fatal=True))

    # Cloth, belts, packs, coins: real handling sounds.
    cloth = [k('cloth1'), k('cloth2'), k('cloth3')]
    cue('Cloth', lambda i: trim(cloth[i]))
    equip = [k('clothBelt'), k('clothBelt2'), k('beltHandle2')]
    cue('Equip', lambda i: trim(equip[i]))
    unequip = [k('cloth4'), k('beltHandle1'), k('clothBelt')]
    cue('Unequip', lambda i: trim(pitch(unequip[i], r(0.9, 0.97))))
    cue('PackOpen', lambda i: trim(pitch(k('handleSmallLeather'), [1.0, 0.94, 1.06][i])))
    cue('PackClose', lambda i: trim(pitch(k('handleSmallLeather2'), [1.0, 0.94, 1.06][i])))
    cue('Drop', lambda i: trim(pitch(k('dropLeather'), [1.0, 0.92, 1.08][i])))
    coins = [k('handleCoins'), k('handleCoins2')]
    cue('Coin', lambda i: fit(trim(pitch(coins[i % 2], [1.0, 1.0, 1.08, 0.93][i])), 0.43))
    print('recorded cues written')
