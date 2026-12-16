"""Landed weapon hits by kind of weapon (Art/Sound audio pass 2).

Every landed weapon hit used to play the same blade-into-body cue (Slash/Heavy). Three more kinds, built
like recorded.py's Slash (real Kenney RPG Audio recordings, CC0, over the synthesized body models):
  Chop    an axe biting in: the real cleaver chop, lowered, over a heavy body and a short split of bone
  Thud    a maul or club: no cut at all, a deep body blow, a dull leather slap and crunch
  Pierce  a spear or dagger thrust: a short, tight slice that punches through, over a light body thump
Each new cue is matched to the loudness of the cue it sits beside (Slash, or Heavy for Thud).

Run with Blender's Python:  python -I Art/Sound/impacts.py
"""
import shutil
import sys
from pathlib import Path
import numpy as np

sys.path.insert(0, str(Path(__file__).parent))
from dsp import *  # noqa: F401,F403
import swords
from recorded import k, trim, pitch, fit, eq, mix

CONTACT = BANK / 'Contact'


def body(d, lo, decay, gain):
    t = clock(d)
    return lowpass(noise(len(t)), lo) * env(t, 0.0012, decay) * gain


def crunch(d, count, start=0.006, spread=0.05):
    t = clock(d)
    y = np.zeros(len(t))
    for _ in range(count):
        a = r(start, start + spread)
        y += highpass(noise(len(t)), 1500) * env(t, 0.0001, r(0.0008, 0.0022), start=a) * r(0.3, 1)
    return y


def chop(i):
    x = trim(pitch(k('chop'), [0.74, 0.8, 0.7][i]))
    split = crunch(0.4, int(r(12, 20)), start=0.004, spread=0.03)
    return mix((0, x, 1.0), (0, eq(swords.blade_hit(heavy=True), high=800), 0.7), (0, split, 0.35),
               (0, body(0.4, 140, 0.08, 1.0), 0.6))


def thud(i):
    slap = trim(pitch(k('dropLeather'), [0.55, 0.6, 0.5][i]))
    bones = crunch(0.5, int(r(8, 16)), start=0.01, spread=0.06)
    return mix((0, body(0.5, 110, 0.11, 1.0), 1.0), (0, eq(slap, high=1800), 0.7), (0.002, bones, 0.4),
               (0, bandnoise(int(0.5 * SR), 200, 1200) * env(clock(0.5), 0.0008, 0.02), 0.35))


def pierce(i):
    x = fit(trim(pitch(k(['knifeSlice2', 'knifeSlice', 'knifeSlice2'][i]), [1.12, 1.2, 1.05][i])), 0.24)
    t = clock(0.3)
    punch = bandnoise(len(t), 600, 2600) * env(t, 0.0004, 0.008)
    y = mix((0, x, 1.0), (0.012, eq(swords.blade_hit(), high=700), 0.4), (0.01, punch, 0.5))
    # The slice's first click is far above its body: round it off so the cue is loud without a clipping peak.
    y = y / (np.abs(y).max() + 1e-12)
    return np.tanh(2.2 * y) / np.tanh(2.2)


def make(key, beside, fn):
    # A new cue takes the loudness of the one it stands beside: seed the slot with that cue, then emit over it.
    for i in range(3):
        p = CONTACT / f'{key}_{i}.wav'
        if not p.exists():
            shutil.copy(CONTACT / f'{beside}_{i}.wav', p)
    emit('Contact', key, 3, fn)


if __name__ == '__main__':
    seed(53)
    make('Chop', 'Heavy', chop)
    make('Thud', 'Heavy', thud)
    make('Pierce', 'Slash', pierce)
    print('IMPACTS written: Chop, Thud, Pierce (3 takes each)')
