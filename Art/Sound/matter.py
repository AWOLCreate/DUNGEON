"""Material sounds: rock, iron, wood, chain, crystal, bells, fire and steam, built physically
(impacts through each material's modes, friction as stick-slip pulses, falls as many small impacts)."""
import sys
from pathlib import Path
import numpy as np

sys.path.insert(0, str(Path(__file__).parent))
from dsp import *  # noqa: F401,F403


def at(n, sig, start, gain=1.0):
    y = np.zeros(n)
    i = int(start * SR)
    if i >= n:
        return y
    s = sig[:n - i]
    y[i:i + len(s)] = gain * s / (np.abs(sig).max() + 1e-9)
    return y


def rock_hit(d=0.5, size=1.0, hard=1.0):
    """Stone struck: a dull, heavily damped knock (rock rings little) with gritty crackle."""
    n = int(d * SR)
    t = clock(d)
    ex = exciter(int(0.02 * SR), width=0.0015 * size, hp=700 / size, hardness=hard)
    body = fftconv(ex, modal(n, plate_modes(r(120, 200) / size, 45, ring=0.05 * size, spread=(1, 25))))[:n]
    body /= np.abs(body).max() + 1e-9
    thump = lowpass(noise(n), 160 / size) * env(t, 0.002, 0.04 * size) * 1.5
    grit = highpass(noise(n), 2000) * env(t, 0.0005, 0.012) * 0.2
    return body + thump + grit


def rock_fall(d=1.5, rocks=30, size=1.0, spread=1.0):
    """A slide or fall of stones: many small impacts, thinning out, over a low rumble."""
    n = int(d * SR)
    t = clock(d)
    y = lowpass(noise(n), 120) * np.interp(t, [0, 0.1 * d, d], [0, 1, 0]) * 0.8 * size
    for _ in range(rocks):
        a = d * spread * r(0, 1) ** 1.8 * 0.8
        s = r(0.3, 1.0) * size
        y += at(n, rock_hit(0.25, s), a, r(0.2, 0.9) * s)
    # Many stones together are darker than one close knock: the air and the pile soak up the highs.
    return lowpass(y, 3500 / max(size, 0.3) ** 0.5)


def iron_hit(d=1.2, size=1.0, ring=0.5):
    """Heavy iron struck: a dense, low clang with a long, beating tail."""
    n = int(d * SR)
    ex = exciter(int(0.02 * SR), width=0.002 * size, hp=600, hardness=1.0)
    y = fftconv(ex, modal(n, plate_modes(r(90, 140) / size, 80, ring=ring * size, spread=(1, 40))))[:n]
    y /= np.abs(y).max() + 1e-9
    t = clock(d)
    return y + lowpass(noise(n), 150 / size) * env(t, 0.002, 0.05 * size) * 1.2


def stick_slip(d, rate=(25, 60), modes=None, rough=0.3):
    """Friction: a train of irregular slips (a creak or a groan) exciting the material's modes."""
    n = int(d * SR)
    t = clock(d)
    f = np.interp(t, [0, d * 0.4, d], [rate[0], rate[1], rate[0] * 1.1])
    p = pulses(t, f, jitter=0.12, shimmer=0.4)
    p += rough * noise(n) * 0.05
    return fftconv(p, modal(int(0.3 * SR), modes))[:n]


def wood_creak(d=0.8, size=1.0):
    return stick_slip(d, (18 / size, 45 / size), plate_modes(r(300, 450) / size, 30, ring=0.12, spread=(1, 12)))


def metal_groan(d=1.5, size=1.0):
    return stick_slip(d, (12 / size, 30 / size), plate_modes(r(90, 150) / size, 60, ring=0.6, spread=(1, 30)), rough=0.6)


def chain(d=1.0, links=30, size=1.0):
    """Chain links knocking: many tiny, bright metal impacts."""
    n = int(d * SR)
    y = np.zeros(n)
    for _ in range(links):
        a = r(0, d - 0.05)
        c = fftconv(exciter(200, width=0.0004, hp=2500), modal(int(0.12 * SR), plate_modes(r(1500, 2600) / size, 8, ring=0.06)))
        y += at(n, c, a, r(0.2, 1.0))
    return y


def ratchet(d=0.6, clicks=12, size=1.0):
    n = int(d * SR)
    y = np.zeros(n)
    for j in range(clicks):
        a = j * (d - 0.05) / clicks * r(0.9, 1.1)
        c = fftconv(exciter(200, width=0.0005, hp=1500), modal(int(0.08 * SR), plate_modes(r(900, 1400) / size, 10, ring=0.04)))
        y += at(n, c, a, r(0.6, 1.0))
    return y


def crystal(d=0.8, f0=1300, count=4):
    """Crystal struck: glassy, high, very long-ringing partials."""
    n = int(d * SR)
    ex = exciter(200, width=0.0004, hp=3000)
    return fftconv(ex, modal(n, plate_modes(f0, 18 * count, ring=d * 0.7, spread=(1, 6))))[:n]


def bell(d=2.6, f0=220):
    """A cast bronze bell: hum, prime, minor-third tierce, quint, nominal and upper partials."""
    n = int(d * SR)
    ratios = [(0.5, 1.0), (1.0, 0.8), (1.183, 0.7), (1.506, 0.45), (2.0, 0.6), (2.514, 0.3),
              (2.662, 0.25), (3.011, 0.2), (4.166, 0.15), (5.433, 0.08)]
    modes = []
    for k, a in ratios:
        modes.append((f0 * k * r(0.998, 1.002), d * 1.1 / k ** 0.4, a))
        modes.append((f0 * k * r(1.002, 1.006), d * 1.0 / k ** 0.4, a * 0.6))  # warble of a real casting
    ex = exciter(int(0.02 * SR), width=0.002, hp=400)
    return fftconv(ex, modal(n, modes))[:n]


def fire_roar(d, size=1.0):
    n = int(d * SR)
    return bandnoise(n, 60, 900 / size) * (0.6 + 0.4 * np.abs(np.convolve(noise(n), np.ones(2000) / 2000, 'same')) * 20)


def steam(d, start=0.0, decay=0.6):
    n = int(d * SR)
    t = clock(d)
    return bandnoise(n, 2500, 12000) * env(t, 0.01, decay, start=start)


def whoosh(d, lo, hi, peak_at=0.5, body=1.0):
    from swords import swing
    return swing(d, lo, hi, body, whistle=0.0, peak_at=peak_at, rustle=0.2)


def hiss(d, lo=2000, hi=9000):
    t = clock(d)
    return bandnoise(len(t), lo, hi) * np.sin(np.pi * t / d) ** 0.7


def clicks(d, n_clicks=20, lo=1500, hi=7000, size=1.0):
    """Chitin: dry, sharp clicks, like a large insect's mouthparts or legs."""
    n = int(d * SR)
    y = np.zeros(n)
    for _ in range(n_clicks):
        a = r(0, d - 0.02)
        c = fftconv(exciter(150, width=0.0003, hp=lo), modal(int(0.03 * SR), plate_modes(r(lo, hi) / size, 6, ring=0.012)))
        y += at(n, c, a, r(0.3, 1.0))
    return y
