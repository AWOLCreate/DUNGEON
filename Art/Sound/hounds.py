"""Hounds (the game's wolves): growls, snarls, barks, yelps, whines, panting, bites, paws.

A canid voice is an irregular glottal pulse train (jitter, shimmer, period doubling in growls)
plus breath noise, filtered by a vocal tract about 18 cm long: formants spaced roughly 950 Hz
apart, with the first formant rising as the jaw opens. The old cues were a smooth harmonic stack
through a tanh: a synth note, not an animal.

Run with Blender's Python:  python Art/Sound/hounds.py
"""
import sys
from pathlib import Path
import numpy as np

sys.path.insert(0, str(Path(__file__).parent))
from dsp import *  # noqa: F401,F403

DF = 950.0  # formant spacing of a wolf-sized vocal tract


def curve(t, pts):
    d = t[-1] if len(t) else 1
    xs = [p[0] * d for p in pts]
    return np.interp(t, xs, [p[1] for p in pts])


def tract(f, open_, size=1.0, nasal=0.0):
    """Formant envelope. open_ 0..1 jaw opening; size scales the tract (bigger = lower)."""
    peaks = []
    for k in range(1, 7):
        c = (2 * k - 1) * DF / 2 / size
        if k == 1:
            c = (380 + 520 * open_) / size
        elif k == 2:
            c *= 0.9 + 0.2 * open_
        bw = (90 + 60 * k) * (1 + nasal)
        peaks.append((c, bw, 1.0 / k ** 0.6))
    g = formants(f, peaks, floor=0.015)
    g *= np.clip(f / 150, 0, 1)                  # little below the fundamental region
    g *= 1 / (1 + (f / (5500 * (1 - 0.5 * nasal))) ** 2)  # lips and fur soften the top
    return g


def voice(d, f0, open_, amp, jitter=0.03, shimmer=0.15, sub=0.0, breath=0.25, size=1.0, nasal=0.0,
          flutter=0.0, flutter_hz=24):
    """f0, open_, amp: lists of (fraction of duration, value)."""
    t = clock(d)
    F0 = curve(t, f0)
    OP = curve(t, open_)
    A = curve(t, amp)
    src = pulses(t, F0, jitter=jitter, shimmer=shimmer, sub=sub)
    src /= np.abs(src).max() + 1e-9
    # Breath noise, partly gated by the pulses (aspiration) and partly steady (airflow).
    gate = np.abs(np.convolve(src, np.ones(64) / 64, 'same'))
    gate /= gate.max() + 1e-9
    air = noise(len(t)) * (0.35 + gate)
    air = highpass(air, 400)
    air /= np.abs(air).max() + 1e-9
    x = src + breath * air
    if flutter:
        fl = np.convolve(noise(len(t)), np.ones(int(SR / flutter_hz / 2)), 'same')
        fl = fl / (np.abs(fl).max() + 1e-9)
        x *= 1 + flutter * fl
    y = shape(x, lambda f, tt: tract(f, float(np.interp(tt, t, OP)), size, nasal))
    return y * A


def growl(d, base=95, rise=1.0, open_hi=0.3, flutter=0.5):
    return voice(d, [(0, base * 0.9), (0.4, base * rise), (1, base * 0.85)],
                 [(0, 0.1), (0.5, open_hi), (1, 0.15)],
                 [(0, 0), (0.12, 1), (0.8, 0.9), (1, 0)],
                 jitter=0.09, shimmer=0.35, sub=0.45, breath=0.45, flutter=flutter)


def bark(d=0.2, base=420):
    return voice(d, [(0, base * 0.85), (0.25, base * 1.15), (1, base * 0.6)],
                 [(0, 0.2), (0.3, 1.0), (1, 0.3)],
                 [(0, 0), (0.05, 1), (0.4, 0.7), (1, 0)],
                 jitter=0.05, shimmer=0.25, sub=0.25, breath=0.6)


def yelp(d=0.24, base=950):
    return voice(d, [(0, base * 0.9), (0.2, base * 1.3), (1, base * 0.7)],
                 [(0, 0.5), (0.25, 1.0), (1, 0.5)],
                 [(0, 0), (0.06, 1), (0.6, 0.6), (1, 0)],
                 jitter=0.015, shimmer=0.08, breath=0.2, size=1.1)


def whine(d=0.55, base=750, wobble=0.12):
    t = clock(d)
    pts = [(i / 12, base * (1 + wobble * np.sin(i * 1.9)) * (1 - 0.25 * i / 12)) for i in range(13)]
    return voice(d, pts, [(0, 0.15), (1, 0.1)], [(0, 0), (0.1, 1), (0.85, 0.7), (1, 0)],
                 jitter=0.012, shimmer=0.1, breath=0.25, nasal=0.8, size=1.1)


def pant(d=0.82, rate=3.6):
    t = clock(d)
    y = np.zeros(len(t))
    k = 0
    a = r(0, 0.04)
    while a < d - 0.08:
        L = r(0.09, 0.12) if k % 2 == 0 else r(0.07, 0.1)   # out, then in
        seg = clock(L)
        b = bandnoise(len(seg), 500, 6000) * np.sin(np.pi * seg / L) ** 1.5
        b = shape(b, lambda f, tt: tract(f, 0.8 if k % 2 == 0 else 0.6))
        b *= 1.0 if k % 2 == 0 else 0.6
        i = int(a * SR)
        y[i:i + len(b)] += b[:len(y) - i]
        a += 1 / rate * r(0.45, 0.55)
        k += 1
    return y


def huff(d=0.5):
    """A sniff-sniff and a short nasal huff."""
    t = clock(d)
    y = np.zeros(len(t))
    for a in (0.02, 0.13):
        L = 0.07
        seg = clock(L)
        b = bandnoise(len(seg), 1500, 8000) * np.sin(np.pi * seg / L) ** 2 * 0.5
        i = int(a * SR)
        y[i:i + len(b)] += b
    h = voice(0.2, [(0, 160), (1, 120)], [(0, 0.05), (1, 0.05)], [(0, 0), (0.1, 1), (1, 0)],
              jitter=0.06, shimmer=0.3, breath=1.4, nasal=1.0)
    i = int(0.27 * SR)
    y[i:i + len(h)] += h[:len(y) - i] * 0.8
    return y


def snap(n, at):
    """Teeth meeting: a hard, very short click with a dull knock under it."""
    t = np.arange(n) / SR
    return (highpass(noise(n), 2500) * env(t, 0.00005, 0.0012, start=at) * 2.5
            + lowpass(noise(n), 500) * env(t, 0.0003, 0.012, start=at) * 1.2)


def paw(d=0.33, scrape=False):
    t = clock(d)
    n = len(t)
    y = lowpass(noise(n), 260) * env(t, 0.002, 0.018) * 1.5           # pad
    for _ in range(int(r(2, 5))):                                       # claws on stone
        a = r(0.004, 0.05)
        y += highpass(noise(n), 3500) * env(t, 0.00005, r(0.0006, 0.0015), start=a) * r(0.5, 1.2)
    if scrape:
        y += bandnoise(n, 2000, 9000) * env(t, 0.005, 0.06, start=0.02) * 0.35
    return y


def place(total, parts):
    y = np.zeros(int(total * SR))
    for at, s, g in parts:
        i = int(at * SR)
        s = s[:len(y) - i]
        y[i:i + len(s)] += g * s / (np.abs(s).max() + 1e-9)
    return y


def alert(i):
    if i == 0:   # growl that breaks into a bark
        return place(0.66, [(0, growl(0.38, 100, 1.15, 0.35), 0.8), (0.4, bark(0.22, 400), 1.0)])
    if i == 1:   # two barks
        return place(0.66, [(0, bark(0.2, 430), 1.0), (0.3, bark(0.22, 390), 0.9)])
    return growl(0.66, 105, 1.3, 0.55, flutter=0.6)   # a rising snarl


def hurt(i):
    return yelp(r(0.2, 0.26), r(850, 1100))


def death(i):
    y = place(1.27, [(0, yelp(0.22, r(900, 1050)), 1.0),
                     (0.2, whine(0.7, r(620, 720), 0.18), 0.55),
                     (0.85, voice(0.4, [(0, 140), (1, 90)], [(0, 0.3), (1, 0.05)], [(0, 0), (0.15, 1), (1, 0)],
                                  jitter=0.1, shimmer=0.4, sub=0.5, breath=1.2), 0.45)])
    return y


def idle(i):
    if i == 0:
        return pant(0.82)
    if i == 1:
        return growl(0.82, 85, 1.05, 0.12, flutter=0.4) * 0.7
    return huff(0.82)


def stun(i):
    return place(0.57, [(0, yelp(0.12, 900), 0.8), (0.1, whine(0.45, r(650, 800), 0.2), 0.9)])


# Attack cues play when the hound starts its wind-up (MonsterBrain.Launch); the bite lands at the
# move's startup time (Assets/Resources/Hunt/Hound.asset). The growl is the tell, the snap is the hit.
BITE, LUNGE, SWIPE = 0.319, 0.5, 0.401


def bite(i):
    s = growl(BITE + 0.02, 130, 1.5, 0.8, flutter=0.7)
    return place(BITE + 0.2, [(0, s, 0.9), (BITE * r(0.97, 1.03), snap(int(0.1 * SR), 0), 1.0)])


def lunge(i):
    d = LUNGE + 0.12
    s = voice(d, [(0, 140), (0.75, 240), (1, 180)], [(0, 0.3), (0.75, 1.0), (1, 0.5)],
              [(0, 0), (0.2, 0.7), (0.75, 1), (1, 0)], jitter=0.08, shimmer=0.35, sub=0.4, breath=0.7, flutter=0.5)
    return place(d + 0.15, [(0, s, 1.0), (LUNGE - 0.1, paw(0.2, True), 0.5), (LUNGE, snap(int(0.1 * SR), 0), 0.8)])


def swipe(i):
    s = growl(SWIPE + 0.05, 125, 1.3, 0.7, flutter=0.6)
    t = clock(0.3)
    claw = bandnoise(len(t), 1500, 7000) * np.sin(np.pi * t / 0.3) ** 2
    return place(SWIPE + 0.25, [(0, s, 1.0), (SWIPE - 0.15, claw, 0.4), (SWIPE + 0.03, snap(int(0.15 * SR), 0), 0.5)])


if __name__ == '__main__':
    seed(23)
    emit('Hound', 'HoundAlert', 3, alert)
    emit('Hound', 'HoundHurt', 3, hurt)
    emit('Hound', 'HoundDeath', 3, death)
    emit('Hound', 'HoundIdle', 3, idle)
    emit('Hound', 'HoundStun', 3, stun)
    emit('Hound', 'HoundStep', 3, lambda i: paw())
    emit('Hound', 'Bite', 3, bite)
    emit('Hound', 'Lunge', 3, lunge)
    emit('Hound', 'Swipe', 3, swipe)
    print('hounds written')
