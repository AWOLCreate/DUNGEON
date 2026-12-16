"""Other weapons: axe, maul, spear, dagger and fist swings; wood and fist clashes; the bow.

Run with Blender's Python:  python -I -B Art/Sound/weapons.py
"""
import sys
from pathlib import Path
import numpy as np

sys.path.insert(0, str(Path(__file__).parent))
from dsp import *  # noqa: F401,F403
from swords import swing


def count(key):
    return len(sorted(BANK.rglob(f'{key}_*.wav')))


def cue(key, make):
    emit(None, key, count(key), make)


def thrust(d, lo, hi, body=0.6):
    """A spear or dagger thrust: a fast rise and an abrupt stop, no follow-through."""
    return swing(d, lo, hi, body, whistle=0.2, peak_at=0.7, rustle=0.4)


def fist(d, lo=350, hi=1500):
    """A punch: a short, soft, low whoosh of arm and sleeve, mostly cloth."""
    t = clock(d)
    y = swing(d, lo, hi, body=0.9, whistle=0.0, peak_at=0.55, rustle=0.2)
    sleeve = bandnoise(len(t), 600, 5000) * np.sin(np.pi * t / d) ** 3
    return y + 0.45 * sleeve


def wood_clash():
    """Wood on wood or steel on a wooden haft: a dry, short knock with a few low modes."""
    d = 0.4
    n = int(SR * d)
    t = clock(d)
    ex = exciter(int(0.02 * SR), width=0.0012, hp=900)
    body = fftconv(ex, modal(n, plate_modes(r(160, 230), 40, ring=0.09, spread=(1, 14))))[:n]
    body /= np.abs(body).max() + 1e-9
    knock = lowpass(noise(n), 700) * env(t, 0.0004, 0.012) * 1.2
    return highpass(body + knock + 0.3 * bandnoise(n, 2000, 9000) * env(t, 0.0001, 0.003), 80)


def fist_clash():
    """Fist or forearm meeting a guard: a padded slap and a dull thump."""
    d = 0.32
    n = int(SR * d)
    t = clock(d)
    thump = lowpass(noise(n), 220) * env(t, 0.001, 0.035) * 2
    slap = bandnoise(n, 800, 6000) * env(t, 0.0003, 0.012)
    leather = bandnoise(n, 300, 2500) * env(t, 0.002, 0.04, start=0.004) * 0.4
    return highpass(thump + slap + leather, 50)


def karplus(d, f0, damp=0.996, bright=0.6):
    """A plucked string (Karplus-Strong): a noise burst circulating in a tuned, damped delay loop."""
    n = int(SR * d)
    L = int(SR / f0)
    buf = noise(L) * np.hanning(L) ** 0.3
    buf = lowpass(np.concatenate([buf, np.zeros(L)]), 2000 + 6000 * bright)[:L]
    y = np.zeros(n)
    y[:L] = buf
    for i in range(L, n):
        y[i] = damp * 0.5 * (y[i - L] + y[i - L - 1] if i - L - 1 >= 0 else y[i - L])
    return y


def bow_loose():
    """A bowstring released: the string's twang, the limbs' wooden thump, and the arrow leaving."""
    d = 0.6
    t = clock(d)
    n = len(t)
    string = karplus(d, r(95, 125), damp=0.992, bright=0.7)
    string /= np.abs(string).max() + 1e-9
    thump = lowpass(noise(n), 400) * env(t, 0.001, 0.03) * 1.3
    arrow = swing(0.25, 900, 3500, body=0.2, whistle=0.35, peak_at=0.15, rustle=0.0)
    y = string * env(t, 0.0005, 0.12) + thump
    y[:len(arrow)] += 0.5 * arrow / (np.abs(arrow).max() + 1e-9)
    return highpass(y, 60)


if __name__ == '__main__':
    seed(41)
    cue('AxeSwing', lambda i: swing(0.42 * r(0.93, 1.07), 260, 1500, 1.4, whistle=0.1, peak_at=0.5))
    cue('AxeHeavy', lambda i: swing(0.55 * r(0.93, 1.07), 210, 1200, 1.8, whistle=0.08, peak_at=0.55))
    cue('MaulSwing', lambda i: swing(0.5 * r(0.93, 1.07), 170, 900, 2.0, whistle=0.0, peak_at=0.55, rustle=0.4))
    cue('MaulHeavy', lambda i: swing(0.66 * r(0.93, 1.07), 140, 750, 2.4, whistle=0.0, peak_at=0.6, rustle=0.4))
    cue('SpearThrust', lambda i: thrust(0.26 * r(0.92, 1.08), 600, 3000))
    cue('SpearLunge', lambda i: thrust(0.36 * r(0.92, 1.08), 450, 2600, 0.9))
    cue('DaggerSlash', lambda i: swing(0.2 * r(0.9, 1.1), 900, 4200, 0.4, whistle=0.3, peak_at=0.45))
    cue('DaggerHeavy', lambda i: swing(0.28 * r(0.9, 1.1), 700, 3600, 0.6, whistle=0.3, peak_at=0.5))
    for key, d in [('Jab', 0.14), ('Cross', 0.16), ('Hook', 0.2), ('Uppercut', 0.21), ('Haymaker', 0.26)]:
        cue(key, lambda i, d=d: fist(d * r(0.9, 1.1), 300 * r(0.9, 1.1), 1500 * r(0.9, 1.1)))
    cue('ClashWood', lambda i: wood_clash())
    cue('ClashFist', lambda i: fist_clash())
    cue('BowLoose', lambda i: bow_loose())
    print('weapons written')
