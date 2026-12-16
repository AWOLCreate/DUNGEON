"""Footsteps on every surface, and the camp, guild and dungeon ambience beds (camp, guild, Kista's halls, the open field outside, the mines).

Steps: the real boot recordings (Kenney, CC0) carry the heel-and-toe of each step; each surface adds
what the material itself does (grass blades, gravel stones, splash and bubbles, plate ring, bone
clatter, glass crunch).
Beds: built around silence. Quiet room tone, then sparse, real-world events (drips, draughts, far
groans in the dungeon; wind and a crackling fire at camp; a murmuring hall at the guild), each with
its own space. Loops are cross-faded so the seam is inaudible.

Run with Blender's Python:  python -I -B Art/Sound/world.py
"""
import sys
from pathlib import Path
import numpy as np

sys.path.insert(0, str(Path(__file__).parent))
from dsp import *  # noqa: F401,F403
from recorded import k, trim, pitch, eq, mix, fit, count
from creatures import vocal


def cue(key, make, edges=True):
    emit(None, key, count(key), make, edges=edges)


STEPS = None


def step(i, ratio=1.0, high=None, low=None):
    x = trim(STEPS[i % 10])
    x = pitch(x, ratio * r(0.96, 1.04))
    return eq(x, low=low, high=high)


def grains(d, count_, lo, hi, width=(0.0004, 0.002), span=(0.0, 0.12), decay=None):
    t = clock(d)
    y = np.zeros(len(t))
    for _ in range(count_):
        a = r(*span)
        if decay:
            a = span[0] + (span[1] - span[0]) * r(0, 1) ** decay
        y += env(t, 0.00005, r(*width), start=a) * r(0.2, 1.0) * noise(len(t))
    return spectral(y, lambda f: ((f > lo) & (f < hi)) * 1.0 + 0.05)


def bubble(d, f0, at):
    """A water bubble (Minnaert resonance): a short tone whose pitch rises as it decays."""
    t = clock(d)
    u = np.maximum(0, t - at)
    f = f0 * (1 + 3.5 * u)
    return np.sin(2 * np.pi * np.cumsum(f) / SR) * env(t, 0.0003, r(0.008, 0.02), start=at)


def surface(name, i):
    d = 0.43
    t = clock(d)
    n = len(t)
    if name == 'Grass':
        body = step(i, 0.92, high=1800)
        swish = grains(d, 90, 2500, 9000, span=(0.0, 0.14), decay=1.6)
        return fit(mix((0, body, 1.0), (0, swish, 0.55)), d)
    if name == 'Gravel':
        body = step(i, 0.9, high=1500)
        crunch = grains(d, 160, 900, 7000, width=(0.0003, 0.0015), span=(0.0, 0.16), decay=1.4)
        return fit(mix((0, body, 0.8), (0, crunch, 1.0)), d)
    if name == 'Sand':
        body = step(i, 0.85, high=900)
        hiss = grains(d, 220, 3000, 11000, width=(0.0002, 0.0008), span=(0.0, 0.18), decay=1.2)
        return fit(mix((0, body, 1.0), (0, hiss, 0.4)), d)
    if name == 'Water':
        body = step(i, 0.9, high=1200)
        splash = bandnoise(n, 500, 5000) * env(t, 0.002, 0.06)
        bub = sum(bubble(d, r(500, 1600), r(0.01, 0.15)) * r(0.2, 0.6) for _ in range(int(r(4, 9))))
        return fit(mix((0, body, 0.7), (0, splash, 0.8), (0, bub, 0.5)), d)
    if name == 'Metal':
        body = step(i, 1.0)
        ring = fftconv(exciter(400, width=0.002, hp=800), modal(n, plate_modes(r(280, 360), 50, ring=0.22)))[:n]
        return fit(mix((0, body, 1.0), (0.004, ring, 0.5)), d)
    if name == 'Bone':
        body = step(i, 1.05, high=3000)
        parts = [(0, body, 0.8)]
        for _ in range(int(r(3, 6))):
            c = fftconv(exciter(200, width=0.0008, hp=1200), modal(int(0.08 * SR), plate_modes(r(700, 1100), 12, ring=0.035)))
            parts.append((r(0.005, 0.12), c, r(0.3, 0.7)))
        return fit(mix(*parts), d)
    if name == 'Glass':
        body = step(i, 1.05, high=2500)
        parts = [(0, body, 0.7)]
        for _ in range(int(r(5, 10))):
            c = fftconv(exciter(100, width=0.0003, hp=4000), modal(int(0.12 * SR), plate_modes(r(2200, 4200), 10, ring=0.08)))
            parts.append((r(0.0, 0.08), c, r(0.2, 0.6)))
        return fit(mix(*parts), d)
    if name == 'Hide':
        return fit(step(i, 0.88, high=1300), d)
    raise KeyError(name)


# ---------------------------------------------------------------- beds

def room(x, rt60=1.0, bright=3000, wet=0.3, pre=0.012):
    """A room: convolution with decaying, darkening noise (a stand-in for a measured space)."""
    n = int(rt60 * 1.2 * SR)
    t = np.arange(n) / SR
    ir = noise(n) * np.exp(-6.91 * t / rt60)
    ir = shape(ir, lambda f, tt: 1 / (1 + (f / (bright * np.exp(-tt * 2) + 300)) ** 2))
    ir = np.concatenate([np.zeros(int(pre * SR)), ir])
    ir /= np.sqrt(np.sum(ir ** 2)) + 1e-9
    w = fftconv(x, ir)[:len(x)]
    return (1 - wet) * x + wet * w * (np.abs(x).max() / (np.abs(w).max() + 1e-9))


def loop(make, d=12.0, xf=1.5):
    """Render d + xf seconds and cross-fade the tail into the head for a seamless loop."""
    y = make(d + xf)
    n, m = int(d * SR), int(xf * SR)
    a = np.linspace(0, 1, m)
    out = y[:n].copy()
    out[:m] = out[:m] * np.sqrt(a) + y[n:n + m] * np.sqrt(1 - a)
    return out


def brown(n, lp=200):
    return lowpass(np.cumsum(noise(n)) * 0.02, lp)


def drift(n, hz=0.2):
    """A slow random 0..1 envelope."""
    k = max(4, int(n / SR * hz * 4))
    pts = rng.uniform(0, 1, k)
    return np.interp(np.arange(n), np.linspace(0, n, k), pts)


def bed_dungeon(d):
    n = int(d * SR)
    t = np.arange(n) / SR
    tone = brown(n, 160)
    tone /= np.abs(tone).max() + 1e-9
    draught = bandnoise(n, 180, 900) * (0.15 + 0.85 * drift(n, 0.15)) * 0.25
    y = 0.03 * tone + 0.03 * draught  # the floor sits well under the events: silence is the point
    events = np.zeros(n)
    for _ in range(int(r(5, 8))):                       # drips, each a bubble with a click
        a = r(0.2, d - 0.5)
        dd = bubble(0.3, r(900, 2200), 0.0) + 0.3 * highpass(noise(int(0.3 * SR)), 3000) * env(clock(0.3), 0.00005, 0.001)
        i = int(a * SR)
        events[i:i + len(dd)] += dd[:n - i] * r(0.15, 0.4)
    for _ in range(int(r(1, 3))):                       # a far groan of stone or something else
        a = r(0.5, d - 3)
        L = r(1.5, 2.8)
        g = lowpass(noise(int(L * SR)), r(120, 220)) * np.sin(np.pi * np.linspace(0, 1, int(L * SR))) ** 2
        i = int(a * SR)
        events[i:i + len(g)] += g[:n - i] * r(0.25, 0.45)
    return y + room(events, rt60=2.2, bright=2500, wet=0.6)


def crackle(n):
    """A wood fire: a soft roar, frequent small ticks and occasional sharp pops."""
    roar = bandnoise(n, 80, 600) * (0.5 + 0.5 * drift(n, 1.5)) * 0.3
    y = roar
    ticks = np.zeros(n)
    for _ in range(int(n / SR * 25)):
        i = int(r(0, n - 400))
        L = int(r(20, 120))
        ticks[i:i + L] += noise(L) * np.exp(-np.arange(L) / (L / 4)) * r(0.1, 0.5)
    for _ in range(int(n / SR * 1.2)):
        i = int(r(0, n - 2000))
        L = int(r(200, 900))
        ticks[i:i + L] += noise(L) * np.exp(-np.arange(L) / (L / 6)) * r(0.6, 1.2)
    return y + highpass(ticks, 900)


def bed_camp(d):
    n = int(d * SR)
    wind = shape(noise(n), lambda f, tt: formants(f, [(400 + 300 * np.sin(tt * 0.5), 600, 1), (1800, 2000, 0.25)], 0.02))
    wind *= 0.3 + 0.7 * drift(n, 0.12)
    leaves = grains(d, int(d * 40), 3000, 10000, width=(0.001, 0.006), span=(0, d)) * (0.2 + drift(n, 0.2))
    fire = crackle(n)
    return 0.25 * wind / (np.abs(wind).max() + 1e-9) + 0.08 * leaves + 0.35 * fire / (np.abs(fire).max() + 1e-9)


def bed_guild(d):
    n = int(d * SR)
    tone = brown(n, 250)
    tone /= np.abs(tone).max() + 1e-9
    talk = np.zeros(n)
    for _ in range(int(d * 5)):                        # far, wordless murmur of a few people
        a = r(0, d - 0.4)
        dd = r(0.08, 0.2)
        v = vocal(dd, [(0, r(100, 220)), (1, r(90, 200))], [(0, rng.choice(list('aeiou@'))), (1, rng.choice(list('aeiou@')))],
                  [(0, 0), (0.2, 1), (0.8, 0.8), (1, 0)], size=r(0.9, 1.15), breath=0.3)
        i = int(a * SR)
        talk[i:i + len(v)] += v[:n - i] * r(0.2, 0.6)
    talk = lowpass(talk, 1800)
    events = np.zeros(n)
    for _ in range(int(r(3, 5))):                      # boots on boards somewhere in the hall
        s = eq(pitch(trim(STEPS[int(r(0, 10))]), r(0.9, 1.0)), high=2500)
        i = int(r(0.2, d - 0.6) * SR)
        events[i:i + len(s)] += s[:n - i] * r(0.15, 0.3)
    for _ in range(int(r(1, 3))):                      # a coin or two on a counter
        s = trim(k('handleCoins2'))
        i = int(r(0.5, d - 1.5) * SR)
        events[i:i + len(s)] += s[:n - i] * 0.15
    hall = room(talk / (np.abs(talk).max() + 1e-9) * 0.5 + events, rt60=1.3, bright=3500, wet=0.5)
    return 0.06 * tone + hall


def chirp(d, f0, f1, wob=0.0):
    """One bird note: a fast pitch sweep with a little warble, softly enveloped."""
    t = clock(d)
    f = np.interp(t, [0, d], [f0, f1]) * (1 + wob * np.sin(2 * np.pi * 38 * t))
    return np.sin(2 * np.pi * np.cumsum(f) / SR) * np.sin(np.pi * t / d) ** 2


def bed_field(d):
    """Open air before the dungeon gates: wind across the grass, leaves in the treeline, distant birds."""
    n = int(d * SR)
    wind = shape(noise(n), lambda f, tt: formants(f, [(250 + 150 * np.sin(tt * 0.4), 500, 1), (1200, 1800, 0.35)], 0.02))
    wind *= 0.35 + 0.65 * drift(n, 0.1)
    grass = bandnoise(n, 2500, 9000) * (0.2 + 0.8 * drift(n, 0.25)) * 0.25
    leaves = grains(d, int(d * 30), 3000, 10000, width=(0.001, 0.006), span=(0, d)) * (0.15 + drift(n, 0.18))
    birds = np.zeros(n)
    for _ in range(int(r(3, 5))):                      # a far song: a few notes, then quiet
        a = r(0.3, d - 2)
        f = r(2600, 4200)
        for j in range(int(r(3, 7))):
            dd = r(0.06, 0.16)
            c = chirp(dd, f * r(0.9, 1.15), f * r(0.7, 1.3), r(0, 0.04))
            i = int((a + j * r(0.12, 0.22)) * SR)
            birds[i:i + len(c)] += c[:n - i] * r(0.3, 0.7)
    birds = lowpass(birds, 6000)
    birds = room(birds, rt60=0.9, bright=5000, wet=0.5)
    return 0.22 * wind / (np.abs(wind).max() + 1e-9) + 0.03 * grass + 0.05 * leaves + 0.3 * birds / (np.abs(birds).max() + 1e-9)


def bed_mines(d):
    """The Hollowdeep: dripping water, timbers taking the weight, loose rock trickling, a far pick at work."""
    n = int(d * SR)
    tone = brown(n, 120)
    tone /= np.abs(tone).max() + 1e-9
    events = np.zeros(n)
    for _ in range(int(r(8, 12))):                      # drips, quicker than Kista's
        a = r(0.2, d - 0.5)
        dd = bubble(0.25, r(1100, 2600), 0.0)
        i = int(a * SR)
        events[i:i + len(dd)] += dd[:n - i] / (np.abs(dd).max() + 1e-9) * r(0.15, 0.35)
    for _ in range(int(r(1, 3))):                      # a timber prop creaks under load
        from matter import wood_creak
        c = wood_creak(r(0.6, 1.1), r(1.2, 1.8))
        i = int(r(0.5, d - 1.5) * SR)
        events[i:i + len(c)] += c[:n - i] / (np.abs(c).max() + 1e-9) * r(0.2, 0.3)
    for _ in range(int(r(1, 3))):                      # pebbles trickle down a face
        from matter import rock_fall
        c = rock_fall(r(0.6, 1.2), int(r(6, 14)), 0.25)
        i = int(r(0.5, d - 1.5) * SR)
        events[i:i + len(c)] += c[:n - i] / (np.abs(c).max() + 1e-9) * r(0.12, 0.2)
    a = r(1, d - 4)
    for j in range(int(r(3, 5))):                      # a far pick, a few strokes
        from matter import rock_hit
        c = lowpass(rock_hit(0.3, 0.8, 1.6), 2000)
        i = int((a + j * r(0.9, 1.2)) * SR)
        events[i:i + len(c)] += c[:n - i] / (np.abs(c).max() + 1e-9) * 0.18
    return 0.035 * tone + room(events, rt60=2.6, bright=2200, wet=0.7)


if __name__ == '__main__':
    seed(67)
    STEPS = [k(f'footstep0{i}') for i in range(10)]
    if sys.argv[1:] == ['places']:              # only the field and mine beds
        cue('Field', lambda i: loop(bed_field), edges=False)
        cue('Mines', lambda i: loop(bed_mines), edges=False)
        sys.exit(0)
    for s in 'Grass Gravel Sand Water Metal Bone Glass Hide'.split():
        cue(s, lambda i, s=s: surface(s, i))
    cue('Dungeon', lambda i: loop(bed_dungeon), edges=False)
    cue('Camp', lambda i: loop(bed_camp), edges=False)
    cue('Guild', lambda i: loop(bed_guild), edges=False)
    cue('Field', lambda i: loop(bed_field), edges=False)
    cue('Mines', lambda i: loop(bed_mines), edges=False)
    print('world written')
