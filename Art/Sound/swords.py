"""Swords: swings, steel on steel, parries, blade hits on flesh and armour, draw and sheathe.

Run with Blender's Python (has NumPy):  python Art/Sound/swords.py
Replaces the WAV data of existing cues under the same names, at the same loudness.
"""
import sys
from pathlib import Path
import numpy as np

sys.path.insert(0, str(Path(__file__).parent))
from dsp import *  # noqa: F401,F403


# ---------------------------------------------------------------- swings

def swing(d, lo, hi, body=1.0, whistle=0.25, peak_at=0.45, rustle=0.3):
    """A blade through air. Real whooshes are broadband noise whose loudness follows blade speed
    squared and whose centre rises with speed; there is no steady tone, only a faint edge whistle."""
    t = clock(d)
    p = t / d
    a = peak_at * r(0.9, 1.1)
    # Blade speed: a skewed bell (fast rise, longer follow-through).
    sp = np.where(p < a, np.sin(0.5 * np.pi * p / a) ** 2, np.cos(0.5 * np.pi * np.clip((p - a) / (1 - a), 0, 1)) ** 1.4)
    loud = sp ** 2

    def gain(f, tt):
        s = float(np.interp(tt, t, sp))
        fc = lo + (hi - lo) * s
        bw = fc * 1.1
        g = 1 / (1 + ((f - fc) / (bw / 2)) ** 2)
        g += whistle * s / (1 + ((f - 2.3 * fc) / (fc * 0.05)) ** 2)  # thin edge tone, noise-born
        g *= np.clip(f / 120, 0, 1)
        return g
    air = shape(noise(len(t)), gain) * loud
    # The displaced air: low, soft, wide.
    low = bandnoise(len(t), 160, 600) * sp ** 1.5 * 0.35 * body
    # Cloth and grip before the swing.
    rus = bandnoise(len(t), 1800, 7000) * env(t, 0.004, 0.03, start=r(0, 0.03)) * rustle * 0.4
    y = air + low + rus
    return highpass(y, 70)


SWINGS = {
    # key: (duration, low centre, high centre, body)
    'Cut': (0.30, 500, 2600, 0.8),
    'ReturnCut': (0.32, 450, 2400, 0.8),
    'Sweep': (0.40, 380, 2000, 1.0),
    'Cleave': (0.42, 300, 1800, 1.2),
}


# ---------------------------------------------------------------- steel

def ring_of(n, f0, ring=1.0, bright=1.0, length=1.0):
    return modal(n, blade_modes(f0, length=length, bright=bright, ring=ring))


def clash(d=1.1, ring=1.0, bright=1.0, grind=0.25, crack=0.6, two=True):
    """Blade on blade: two blades ringing in their own inharmonic modes, struck by a short hard
    contact, with a short grind as the edges slide, and a broadband crack at the moment of impact."""
    n = int(SR * d)
    t = clock(d)
    ex = exciter(int(0.02 * SR), width=r(0.0008, 0.0018), hp=2500, hardness=1.2)
    y = fftconv(ex, ring_of(n, r(380, 560), ring, bright))[:n]
    if two:
        ex2 = exciter(int(0.02 * SR), width=r(0.001, 0.002), hp=2000)
        y += 0.7 * fftconv(ex2, ring_of(n, r(330, 620), ring * 0.8, bright))[:n]
    if grind:
        g = int(r(0.05, 0.12) * SR)
        rough = noise(g) * (0.4 + np.abs(np.convolve(noise(g), np.ones(40) / 40, 'same')) * 3)
        rough *= np.linspace(1, 0.2, g)
        y += grind * 0.3 * fftconv(rough, ring_of(n, r(400, 700), 0.25, bright))[:n]
    y = y / (np.abs(y).max() + 1e-9)
    y += crack * bandnoise(n, 2500, 16000) * env(t, 0.0002, 0.004)
    return highpass(y, 150)


def blade_hit(heavy=False, fatal=False):
    """A blade into flesh: a dull body thump (no pitch), a bright tearing cut, and wet grains.
    Heavy hits add bone crunch."""
    d = 0.5 if fatal else 0.42
    t = clock(d)
    n = len(t)
    body = lowpass(noise(n), 160 if heavy else 220) * env(t, 0.0015, 0.07 if heavy else 0.045) * (2.2 if heavy else 1.5)
    tear = bandnoise(n, 900, 6500) * env(t, 0.0008, 0.05)
    grain = np.abs(np.convolve(noise(n), np.ones(60) / 60, 'same')) * 3
    tear *= 0.4 + grain
    wet = np.zeros(n)
    for _ in range(int(r(3, 6)) + (4 if fatal else 0)):
        a = r(0.004, 0.09 if fatal else 0.05)
        c0 = r(900, 1800)

        def g(f, tt, a=a, c0=c0):
            u = max(0.0, tt - a)
            c = c0 * np.exp(-u * 30) + 300
            return 1 / (1 + ((f - c) / (c * 0.3)) ** 2)
        wet += shape(noise(n), g, frame=512, hop=128) * env(t, 0.001, 0.018, start=a) * r(0.4, 0.9)
    y = body + 0.55 * tear + 0.7 * wet
    if heavy or fatal:
        crunch = np.zeros(n)
        for _ in range(int(r(10, 22))):
            a = r(0.006, 0.05)
            crunch += highpass(noise(n), 1500) * env(t, 0.0001, r(0.0008, 0.002), start=a) * r(0.3, 1)
        y += 0.8 * crunch
        # A strike through cloth or leather on the way in.
        y += 0.3 * bandnoise(n, 300, 2500) * env(t, 0.0005, 0.015)
    return highpass(y, 45)


def armour_hit():
    """A blade on plate armour: a short, dense, clangy plate ring and a dull thump through it."""
    d = 0.6
    n = int(SR * d)
    t = clock(d)
    ex = exciter(int(0.02 * SR), width=0.0015, hp=1800)
    plate = fftconv(ex, modal(n, plate_modes(r(260, 340), 70, ring=0.45)))[:n]
    blade = fftconv(ex, ring_of(n, r(420, 560), ring=0.35))[:n]
    plate /= np.abs(plate).max() + 1e-9
    blade /= np.abs(blade).max() + 1e-9
    thump = lowpass(noise(n), 200) * env(t, 0.001, 0.05) * 1.6
    return highpass(plate + 0.5 * blade + thump + 0.4 * bandnoise(n, 3000, 15000) * env(t, 0.0002, 0.003), 90)


def glance():
    """A blade skidding off armour or a guard: a scrape through the blade's own modes."""
    d = 0.36
    n = int(SR * d)
    t = clock(d)
    g = int(r(0.12, 0.2) * SR)
    rough = noise(g) * (0.3 + np.abs(np.convolve(noise(g), np.ones(30) / 30, 'same')) * 4)
    rough *= np.sin(np.pi * np.linspace(0, 1, g)) ** 0.5
    y = fftconv(rough, ring_of(n, r(450, 650), ring=0.3, bright=1.2))[:n]
    y /= np.abs(y).max() + 1e-9
    y += 0.25 * highpass(noise(n), 4000) * np.interp(t, [0, g / SR, d], [1, 0.6, 0])
    return highpass(y, 200)


def block():
    """A blade caught on a guard: a hard, short contact with less ring than a clash, plus the jolt."""
    y = clash(d=0.5, ring=0.35, bright=0.8, grind=0.1, crack=0.8, two=True)
    t = clock(0.5)
    y += lowpass(noise(len(t)), 180) * env(t, 0.001, 0.04) * 1.5
    return y


def draw(sheathe=False):
    """Steel sliding against a scabbard throat: friction through the blade modes, rising for a draw
    (ending in a free ring), falling for a sheathe (ending in a soft knock at the guard)."""
    d = 0.6 if not sheathe else 0.55
    n = int(SR * d)
    t = clock(d)
    L = int((0.36 if not sheathe else 0.4) * SR)
    rough = noise(L) * (0.35 + np.abs(np.convolve(noise(L), np.ones(80) / 80, 'same')) * 3)
    ramp = np.linspace(0.3, 1, L) if not sheathe else np.linspace(1, 0.5, L)
    rough *= ramp
    slide = fftconv(rough, ring_of(n, r(500, 700), ring=0.18, bright=1.0))[:n]
    slide /= np.abs(slide).max() + 1e-9
    leather = bandnoise(n, 600, 4000) * np.concatenate([ramp, np.zeros(n - L)]) * 0.35
    y = slide + leather
    if not sheathe:
        ex = exciter(int(0.02 * SR), width=0.001, hp=3000)
        tail = fftconv(ex, ring_of(n, r(480, 620), ring=0.5, bright=1.5))[:n]
        y += 0.5 * np.roll(tail / (np.abs(tail).max() + 1e-9), L)
    else:
        knock = lowpass(noise(n), 400) * env(t, 0.0005, 0.02, start=L / SR) * 1.4
        y += knock + 0.3 * np.roll(fftconv(exciter(400), ring_of(n, 900, ring=0.08))[:n], L)
    return highpass(y, 120)


if __name__ == '__main__':
    seed(11)
    for key, (d, lo, hi, body) in SWINGS.items():
        emit('Combat', key, 3, lambda i: swing(d * r(0.92, 1.08), lo * r(0.9, 1.1), hi * r(0.9, 1.1), body))
    emit('Arms', 'GreatswordSwing', 3, lambda i: swing(0.5 * r(0.92, 1.08), 260, 1500, 1.5, whistle=0.18, peak_at=0.5))
    emit('Arms', 'GreatswordHeavy', 3, lambda i: swing(0.62 * r(0.92, 1.08), 200, 1300, 1.9, whistle=0.15, peak_at=0.55))
    emit('Contact', 'ClashSteel', 3, lambda i: clash())
    emit('Contact', 'Steel', 3, lambda i: clash(d=1.31, ring=1.4, bright=1.2, grind=0.15, crack=0.5))
    emit('Contact', 'Block', 3, lambda i: block())
    emit('Contact', 'Glance', 3, lambda i: glance())
    emit('Contact', 'Armor', 3, lambda i: armour_hit())
    emit('Contact', 'Slash', 3, lambda i: blade_hit())
    emit('Contact', 'Heavy', 3, lambda i: blade_hit(heavy=True))
    emit('Contact', 'Fatal', 3, lambda i: blade_hit(heavy=True, fatal=True))
    emit('Contact', 'Draw', 3, lambda i: draw())
    emit('Contact', 'Sheathe', 3, lambda i: draw(sheathe=True))
    print('swords written')
