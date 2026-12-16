"""Humanoid creature voices: the Scavenger (small, quick, raspy) and the Brute (huge, slow, roaring).

Voices are irregular glottal pulses and breath through vowel formants scaled by body size (a bigger
throat lowers every formant), with the roughness of a strained or monstrous voice: jitter, shimmer,
period doubling and flutter. Steps are real boot recordings (Kenney, CC0) re-pitched for weight.
Attack cues pair an effort sound with the weapon's whoosh.

Run with Blender's Python:  python -I -B Art/Sound/creatures.py
"""
import sys
from pathlib import Path
import numpy as np

sys.path.insert(0, str(Path(__file__).parent))
from dsp import *  # noqa: F401,F403
from swords import swing
from recorded import k, trim, pitch, eq, mix, fit, count

VOWELS = {  # adult human formants (F1, F2, F3), Hz
    'a': (730, 1090, 2440), 'e': (530, 1840, 2480), 'i': (270, 2290, 3010),
    'o': (570, 840, 2410), 'u': (300, 870, 2240), '@': (500, 1500, 2500), 'r': (460, 1250, 1700),
}


def cue(key, make):
    emit(None, key, count(key), make)


def curve(t, pts):
    d = t[-1] if len(t) else 1
    return np.interp(t, [p[0] * d for p in pts], [p[1] for p in pts])


def vocal(d, f0, vowels, amp, size=1.0, jitter=0.03, shimmer=0.15, sub=0.0, breath=0.3,
          flutter=0.0, flutter_hz=26, rasp=0.0):
    """f0, amp: (fraction, value) lists; vowels: (fraction, vowel letter) list."""
    t = clock(d)
    F0 = curve(t, f0)
    A = curve(t, amp)
    xs = [p[0] * t[-1] for p in vowels]
    F = [np.interp(t, xs, [VOWELS[p[1]][j] for p in vowels]) / size for j in range(3)]
    src = pulses(t, F0, jitter=jitter, shimmer=shimmer, sub=sub)
    src /= np.abs(src).max() + 1e-9
    gate = np.abs(np.convolve(src, np.ones(64) / 64, 'same'))
    gate /= gate.max() + 1e-9
    air = highpass(noise(len(t)) * (0.3 + gate), 300)
    air /= np.abs(air).max() + 1e-9
    x = src + breath * air
    if rasp:   # a constricted, noisy throat: pulse-synchronous noise bursts
        x += rasp * highpass(noise(len(t)), 1500) * gate
    if flutter:
        fl = np.convolve(noise(len(t)), np.ones(max(1, int(SR / flutter_hz / 2))), 'same')
        x *= 1 + flutter * fl / (np.abs(fl).max() + 1e-9)

    def g(f, tt):
        i = min(len(t) - 1, max(0, int(tt * SR)))
        peaks = [(F[0][i], 90 * size ** -0.3, 1.0), (F[1][i], 120 * size ** -0.3, 0.6),
                 (F[2][i], 180, 0.35), (3500 / size, 260, 0.2), (4500 / size, 320, 0.12)]
        out = formants(f, peaks, floor=0.01) * np.clip(f / 80, 0, 1)
        return out / (1 + (f / 7000) ** 2)
    return shape(x, g) * A


# ---------------------------------------------------------------- Scavenger

SC = dict(size=0.78, jitter=0.05, shimmer=0.2, breath=0.5, rasp=0.5)


def sc_syll(d, f, v1, v2, loud=1.0):
    return vocal(d, [(0, f), (0.4, f * 1.12), (1, f * 0.85)], [(0, v1), (1, v2)],
                 [(0, 0), (0.12, loud), (0.75, loud * 0.8), (1, 0)], **SC)


def sc_alert(i):
    """A shriek, then a quick cackle."""
    parts = [(0, vocal(0.3, [(0, 380), (0.3, 560), (1, 420)], [(0, 'e'), (0.4, 'a'), (1, 'a')],
                       [(0, 0), (0.1, 1), (0.8, 0.9), (1, 0)], **{**SC, 'rasp': 0.8}), 1.0)]
    for j in range(4):
        parts.append((0.32 + j * 0.075 * r(0.9, 1.1), sc_syll(0.07, r(330, 420), 'e', '@'), 0.55))
    return mix(*parts, d=0.66)


def sc_idle(i):
    """Muttering: quick syllables with shifting vowels, like nervous, wordless talk."""
    parts = []
    a = r(0, 0.05)
    while a < 0.7:
        dd = r(0.06, 0.12)
        parts.append((a, sc_syll(dd, r(190, 260), rng.choice(list('aeio@')), rng.choice(list('aeiu@')), r(0.4, 0.8)), r(0.4, 0.8)))
        a += dd + r(0.01, 0.06)
    return mix(*parts, d=0.82)


def sc_hurt(i):
    return vocal(0.26, [(0, 520), (0.2, 640), (1, 380)], [(0, 'a'), (1, 'e')],
                 [(0, 0), (0.08, 1), (0.6, 0.6), (1, 0)], **{**SC, 'rasp': 0.7})


def sc_death(i):
    return mix((0, sc_hurt(i), 1.0),
               (0.22, vocal(0.95, [(0, 360), (0.5, 260), (1, 160)], [(0, 'a'), (0.6, 'o'), (1, 'u')],
                            [(0, 0), (0.08, 0.9), (0.7, 0.5), (1, 0)], **{**SC, 'sub': 0.4, 'jitter': 0.09}), 0.8),
               d=1.27)


def sc_stun(i):
    return vocal(0.57, [(0, 300), (0.3, 340), (1, 220)], [(0, 'u'), (0.5, 'o'), (1, 'u')],
                 [(0, 0), (0.15, 0.9), (0.8, 0.6), (1, 0)], **{**SC, 'jitter': 0.07})


def sc_attack(startup, v='a'):
    """The cue starts with the wind-up (MonsterBrain.Launch): an effort that builds, and the club's
    whoosh peaking at the move's startup time, when it can hit (Assets/Resources/Hunt/Scavenger.asset)."""
    d = startup + 0.25
    grunt = vocal(startup + 0.08, [(0, 260), (0.8, 400), (1, 300)], [(0, '@'), (0.8, v), (1, v)],
                  [(0, 0), (0.5, 0.6), (0.85, 1), (1, 0)], **SC)
    whoosh = swing(d, 300, 1700, 1.2, whistle=0.05, peak_at=startup / d)
    return mix((0, grunt, 0.8), (0, whoosh, 1.0), d=d)


def sc_step(i):
    x = trim(k(f'footstep0{(i * 3) % 10}'))
    return fit(eq(pitch(x, r(1.2, 1.32)), high=4500), 0.33)


# ---------------------------------------------------------------- Brute

BR = dict(size=1.45, jitter=0.09, shimmer=0.3, sub=0.5, breath=0.55, flutter=0.4, flutter_hz=18, rasp=0.3)
# The bellow and the grumble (audio pass 2): with the roughness above, only 11-17% of these calls held a pitch and the
# roar read as noise. Same throat and size, rough enough to be a beast, voiced enough to be a voice.
BR_CALL = {**BR, 'jitter': 0.04, 'shimmer': 0.17, 'sub': 0.28, 'breath': 0.38, 'flutter': 0.22, 'rasp': 0.18}


def br_alert(i):
    """A roar: a deep, rough, open-throated bellow that swells and breaks."""
    return vocal(0.66 * r(0.95, 1.05), [(0, 82), (0.3, 125), (0.7, 112), (1, 74)],
                 [(0, 'o'), (0.3, 'a'), (0.8, 'a'), (1, 'o')],
                 [(0, 0), (0.15, 1), (0.75, 0.9), (1, 0)], **BR_CALL)


def br_idle(i):
    """Heavy breathing through a big chest, with a low grumble voiced under it."""
    if i == 2:
        return vocal(0.82, [(0, 72), (1, 66)], [(0, 'u'), (1, 'o')], [(0, 0), (0.3, 0.7), (0.8, 0.6), (1, 0)],
                     **{**BR_CALL, 'breath': 0.6})
    grumble = vocal(0.82, [(0, 70), (0.5, 78), (1, 64)], [(0, 'u'), (1, 'o')], [(0, 0), (0.25, 0.6), (0.85, 0.5), (1, 0)], **BR_CALL)
    t = clock(0.82)
    y = np.zeros(len(t))
    for a, L, g in [(0.02, 0.34, 1.0), (0.42, 0.36, 0.7)]:
        seg = clock(L)
        b = bandnoise(len(seg), 150, 2500, tilt=0.8) * np.sin(np.pi * seg / L) ** 1.3
        b = shape(b, lambda f, tt: formants(f, [(380, 200, 1), (900, 300, 0.5)], 0.05))
        y[int(a * SR):int(a * SR) + len(b)] += g * b / (np.abs(b).max() + 1e-9)
    return y + 0.8 * grumble[:len(y)] / (np.abs(grumble).max() + 1e-9)


def br_hurt(i):
    return vocal(0.26, [(0, 120), (0.2, 145), (1, 80)], [(0, 'a'), (1, '@')],
                 [(0, 0), (0.07, 1), (0.6, 0.7), (1, 0)], **BR)


def br_death(i):
    return vocal(1.27, [(0, 110), (0.15, 125), (0.6, 70), (1, 45)], [(0, 'a'), (0.5, 'o'), (1, 'u')],
                 [(0, 0), (0.06, 1), (0.5, 0.7), (0.85, 0.35), (1, 0)], **{**BR, 'jitter': 0.12})


def br_stun(i):
    return vocal(0.57, [(0, 85), (0.4, 95), (1, 70)], [(0, 'u'), (0.5, 'o'), (1, 'u')],
                 [(0, 0), (0.15, 0.9), (0.8, 0.6), (1, 0)], **BR)


def br_attack(startup, v='a'):
    """A roar that builds through the wind-up, and the swing peaking at startup (Brute.asset)."""
    d = startup + 0.3
    roar = vocal(startup + 0.15, [(0, 70), (0.8, 120), (1, 90)], [(0, 'o'), (0.8, v), (1, v)],
                 [(0, 0), (0.4, 0.6), (0.85, 1), (1, 0)], **BR)
    whoosh = swing(d, 140, 800, 2.4, whistle=0.0, peak_at=startup / d, rustle=0.5)
    return mix((0, roar, 0.9), (0, whoosh, 1.0), d=d)


def br_step(i):
    """A huge bare foot: the boot recording slowed down hard, with a sub-heavy thump under it."""
    x = trim(k(f'footstep0{(i * 3 + 1) % 10}'))
    t = clock(0.33)
    sub = lowpass(noise(len(t)), 90) * env(t, 0.004, 0.06) * 2.5
    return fit(mix((0, eq(pitch(x, r(0.55, 0.62)), high=2500), 1.0), (0, sub, 0.9)), 0.33)


if __name__ == '__main__':
    seed(53)
    cue('ScavengerAlert', sc_alert)
    cue('ScavengerIdle', sc_idle)
    cue('ScavengerHurt', sc_hurt)
    cue('ScavengerDeath', sc_death)
    cue('ScavengerStun', sc_stun)
    cue('ScavengerStep', sc_step)
    # 'Swing' is also the cast cue of the player's martial abilities, so it stays a plain whoosh.
    cue('Swing', lambda i: swing(0.6 * r(0.97, 1.03), 320, 1800, 1.2, whistle=0.08, peak_at=0.445 / 0.6))
    cue('Reverse', lambda i: sc_attack(0.38, 'e'))
    cue('Overhead', lambda i: sc_attack(0.93, 'a'))
    cue('BruteAlert', br_alert)
    cue('BruteIdle', br_idle)
    cue('BruteHurt', br_hurt)
    cue('BruteDeath', br_death)
    cue('BruteStun', br_stun)
    cue('BruteStep', br_step)
    cue('Crush', lambda i: br_attack(0.746, 'a'))
    cue('Backhand', lambda i: br_attack(0.65, 'o'))
    cue('Smash', lambda i: br_attack(1.253, 'a'))
    cue('Drive', lambda i: br_attack(0.79, 'u'))
    print('creatures written')
