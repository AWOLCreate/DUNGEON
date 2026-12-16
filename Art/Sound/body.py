"""The player's body and hands, breakables, foley, and the interface.

Body sounds use real boot and cloth recordings (Kenney, CC0) with modelled thumps and a short human
grunt; breakables are wood and fired clay shattering through their own modes; the interface moves
from sine chimes to quiet, physical sounds: wood taps, plucked strings (a lute-like Karplus-Strong
string), small bells, coins and leather.

Run with Blender's Python:  python -I -B Art/Sound/body.py
"""
import sys
from pathlib import Path
import numpy as np

sys.path.insert(0, str(Path(__file__).parent))
from dsp import *  # noqa: F401,F403
from matter import at, rock_hit, wood_creak, ratchet, bell, stick_slip
from recorded import k, trim, pitch, eq, mix, fit, count
from creatures import vocal
from weapons import karplus, fist_clash
from swords import swing, blade_hit


def length(key):
    x, sr = read(sorted(BANK.rglob(f'{key}_0.wav'))[0])
    return len(x) / sr


def cue(key, make, keep_length=True):
    d = length(key)
    emit(None, key, count(key), lambda i: fit(np.asarray(make(d, i), float), d) if keep_length else make(d, i))


def thump(d, fc=160, decay=0.05):
    t = clock(d)
    return lowpass(noise(len(t)), fc) * env(t, 0.002, decay)


def grunt(d=0.22, f=120, v='@'):
    return vocal(d, [(0, f * 1.1), (0.3, f * 1.25), (1, f * 0.8)], [(0, v), (1, v)],
                 [(0, 0), (0.08, 1), (0.6, 0.6), (1, 0)], size=1.0, jitter=0.05, shimmer=0.2, breath=0.7)


def step(i, ratio=1.0, high=None):
    return eq(pitch(trim(k(f'footstep0{i % 10}')), ratio), high=high)


def wood_break(d):
    """A crate or barrel breaking: a cracking split, then boards and splinters falling."""
    n = int(d * SR)
    y = at(n, stick_slip(0.12, (60, 140), [(f, 0.06, 1) for f in np.exp(rng.uniform(np.log(300), np.log(3000), 25))]), 0, 0.7)
    for _ in range(int(r(8, 14))):
        c = fftconv(exciter(300, width=0.001, hp=600), modal(int(0.25 * SR), [(f, 0.08, 1) for f in np.exp(rng.uniform(np.log(180), np.log(2500), 20))]))
        y += at(n, c, r(0.0, d * 0.55) ** 1.0, r(0.3, 1.0))
    return y + at(n, thump(0.3, 200, 0.06), 0, 0.8)


def clay_break(d):
    """Fired clay shattering: a hard crack, then many bright, short-ringing shards."""
    n = int(d * SR)
    y = at(n, rock_hit(0.3, 0.6, 1.6), 0, 0.8)
    for _ in range(int(r(14, 24))):
        c = fftconv(exciter(150, width=0.0004, hp=2000), modal(int(0.15 * SR), [(f, r(0.03, 0.09), 1) for f in np.exp(rng.uniform(np.log(1500), np.log(7000), 10))]))
        y += at(n, c, r(0.0, d * 0.6) ** 1.3, r(0.2, 0.8))
    return y


def pluck(d, notes, gap=0.09, f_scale=1.0, damp=0.993):
    """Notes on a plucked gut string, like a small lute."""
    n = int(d * SR)
    y = np.zeros(n)
    for j, f in enumerate(notes):
        s = karplus(min(d, 0.9), f * f_scale, damp=damp, bright=0.45)
        y += at(n, s * np.exp(-clock(len(s) / SR) * 3), j * gap, 1.0 - 0.1 * j)
    return y


def tap(d, f0=900, ring=0.03):
    n = int(d * SR)
    return fftconv(exciter(200, width=0.0006, hp=500), modal(n, [(f0 * kk, ring / kk ** 0.3, 1 / kk) for kk in (1, 2.3, 3.9, 5.6)]))[:n]


# Notes (Hz) for the interface: D minor-ish, warm and low, so nothing reads as a game-show beep.
D3, F3, A3, C4, D4, F4, A4, D5 = 146.8, 174.6, 220.0, 261.6, 293.7, 349.2, 440.0, 587.3


if __name__ == '__main__':
    seed(97)
    # Combat body sounds
    cue('Punch', lambda d, i: fist_clash())
    cue('Hurt', lambda d, i: mix((0, thump(0.3, 180, 0.05), 1.0), (0, bandnoise(int(0.2 * SR), 600, 4000) * env(clock(0.2), 0.001, 0.02), 0.4),
                                 (0.02, grunt(0.22, r(105, 135), rng.choice(['@', 'u', 'a'])), 0.7), d=d))
    cue('Execute', lambda d, i: mix((0, blade_hit(heavy=True, fatal=True), 1.0), (0, rock_hit(0.4, 1.0), 0.4), d=d))
    cue('Weak', lambda d, i: mix((0, thump(0.25, 300, 0.02), 1.0), (0, bandnoise(int(0.1 * SR), 1000, 5000) * env(clock(0.1), 0.0005, 0.01), 0.5), d=d))
    cue('Palm', lambda d, i: fist_clash())
    cue('Feint', lambda d, i: swing(max(0.15, d), 400, 2000, 0.6, whistle=0.0, peak_at=0.4, rustle=0.8))
    for key in ('Dodge', 'Evade'):
        cue(key, lambda d, i: mix((0, swing(max(0.2, d * 0.8), 300, 1500, 0.8, whistle=0.0, rustle=1.0), 0.8),
                                  (max(0.0, d - 0.18), step(i * 3, 0.9, 3000), 0.7), d=d))
    cue('Brace', lambda d, i: mix((0, trim(k('handleSmallLeather')), 0.8), (0.02, trim(k('beltHandle2')), 0.5), d=d))
    cue('Release', lambda d, i: mix((0, trim(k('cloth2')), 0.7), (0.0, trim(k('handleSmallLeather2')), 0.5), d=d))
    cue('Break', lambda d, i: mix((0, rock_hit(0.5, 1.2, 1.2), 1.0), (0, thump(0.4, 120, 0.08), 0.9), (0.01, grunt(0.25, 115, 'a'), 0.5), d=d))
    cue('Jump', lambda d, i: mix((0, step(i, 1.0, 2500), 0.6), (0.0, trim(k('cloth1')), 0.4), (0.0, grunt(0.12, 140, 'u') * 0.5, 0.25), d=d))
    cue('Land', lambda d, i: mix((0, step(i + 4, 0.8), 1.0), (0, thump(0.3, 140, 0.05), 0.8), (0.01, trim(k('clothBelt')), 0.3), d=d))
    cue('Fall', lambda d, i: mix((0, thump(0.4, 110, 0.09), 1.0), (0, step(i + 2, 0.7), 0.7), (0.02, trim(k('cloth3')), 0.6),
                                 (0.04, trim(k('beltHandle1')), 0.4), d=d))
    cue('Scuff', lambda d, i: fit(eq(step(i + 5, 1.0), high=2000), d))
    cue('Trap', lambda d, i: mix((0, ratchet(0.12, 3, 0.8), 0.7), (0.05, rock_hit(0.3, 0.7, 1.4), 0.6),
                                 (0.05, fftconv(exciter(300, width=0.0005, hp=2000), modal(int(0.4 * SR), [(f, 0.25, 1) for f in (840, 2310, 4520)])), 0.4), d=d))
    cue('Cancel', lambda d, i: trim(k('handleSmallLeather2')))
    cue('Full', lambda d, i: mix((0, trim(k('dropLeather')), 1.0), (0.05, trim(k('beltHandle1')), 0.5), d=d))
    # Breakables
    cue('WoodBreak', lambda d, i: wood_break(d))
    cue('ClayBreak', lambda d, i: clay_break(d))
    # Foley
    cue('Scrape', lambda d, i: stick_slip(d, (70, 110), [(f, 0.05, 1) for f in np.exp(rng.uniform(np.log(200), np.log(4000), 30))], rough=1.0))
    cue('Slide', lambda d, i: stick_slip(d, (90, 130), [(f, 0.04, 1) for f in np.exp(rng.uniform(np.log(150), np.log(2500), 30))], rough=1.4))
    cue('Harvest', lambda d, i: mix((0, trim(k('cloth4')), 0.6), (0, bandnoise(int(d * SR), 1500, 7000) * np.abs(np.convolve(noise(int(d * SR)), np.ones(300) / 300, 'same')) * 6, 0.6), d=d))
    cue('CarveStart', lambda d, i: trim(pitch(k('knifeSlice2'), r(0.9, 1.0))))
    cue('Move', lambda d, i: trim(pitch(k('handleSmallLeather'), r(1.05, 1.2))))
    cue('Split', lambda d, i: trim(pitch(k('cloth1'), r(1.1, 1.25))))
    cue('Merge', lambda d, i: trim(pitch(k('handleSmallLeather2'), r(1.0, 1.15))))
    # Interface: quiet, physical, warm
    cue('Hover', lambda d, i: tap(max(d, 0.08), r(1700, 1900), 0.012) * 0.6, keep_length=False)
    cue('Select', lambda d, i: tap(max(d, 0.12), r(900, 1000), 0.025), keep_length=False)
    cue('Confirm', lambda d, i: pluck(0.6, [D4, A4], 0.07))
    cue('Denied', lambda d, i: lowpass(mix((0, tap(0.15, 260, 0.03), 1.0), (0.09, tap(0.15, 230, 0.03), 0.8), d=0.3), 1200), keep_length=False)
    cue('Pickup', lambda d, i: mix((0, trim(k('handleSmallLeather')), 0.8), (0.03, tap(0.1, 1200, 0.02), 0.3), d=d))
    cue('Buy', lambda d, i: trim(k('handleCoins')))
    cue('Sale', lambda d, i: trim(k('handleCoins2')))
    cue('Rare', lambda d, i: mix((0, pluck(0.8, [D4, F4, A4, D5], 0.08), 1.0), (0.24, bell(0.9, 440) * 0.4, 0.35), d=d))
    cue('Quota', lambda d, i: mix((0, pluck(1.0, [D3, A3, D4, F4], 0.1), 1.0), (0.3, bell(0.9, 293.7), 0.4), d=d))
    cue('ContractSealed', lambda d, i: mix((0, trim(k('bookClose')), 0.8), (0.12, pluck(0.6, [A3, D4], 0.08), 0.7), d=d))
    cue('Promotion', lambda d, i: mix((0, pluck(1.0, [D3, F3, A3, D4, F4, A4], 0.07), 1.0), (0.4, bell(0.9, 220), 0.4), d=d))
    cue('Mastery', lambda d, i: mix((0, pluck(0.9, [A3, D4, F4, A4], 0.09), 1.0), (0.3, bell(0.8, 440), 0.3), d=d))
    cue('Threshold', lambda d, i: bell(d, 293.7))
    cue('Warning', lambda d, i: mix((0, bell(0.6, 180), 1.0), (0.29, bell(0.6, 180), 0.8), d=d))
    cue('Rest', lambda d, i: pluck(d, [D3, F3, A3], 0.18, damp=0.995))
    cue('Revive', lambda d, i: mix((0, bell(d, 220), 0.7), (0.1, pluck(d * 0.8, [D3, A3, D4], 0.14), 0.8), d=d))
    cue('Lost', lambda d, i: pluck(d, [A3, F3, D3], 0.22, damp=0.994))
    cue('Travel', lambda d, i: mix((0, step(1, 1.0), 0.6), (0.28, step(4, 1.0), 0.5), (0.5, wood_creak(0.4, 1.0), 0.4), d=d))
    cue('Enter', lambda d, i: trim(k('doorOpen_2')))
    cue('Leave', lambda d, i: trim(k('doorClose_1')))
    cue('Fitting', lambda d, i: mix((0, trim(k(['clothBelt', 'clothBelt2', 'beltHandle2'][i % 3])), 1.0), (0.1, trim(k('metalClick')), 0.4), d=d))
    # Charging a heavy blow: a drawn breath and a rising rush of air (Gather), then the held,
    # tightened grip and a low ring of the blade at full charge (Primed). No tones beyond the blade's.
    cue('Gather', lambda d, i: mix((0, vocal(d, [(0, 110), (1, 110)], [(0, 'u'), (1, 'a')], [(0, 0), (0.7, 1), (1, 0)], size=1.0, breath=3.0, jitter=0.0), 0.6),
                                   (0, swing(d, 200, 1400, 0.6, whistle=0.0, peak_at=0.85, rustle=0.6), 0.8), d=d))
    # Primed is both a heavy blow at full charge and the cast of an Arcane ability (AbilityDefinition), so it is
    # neither a blade nor a beep: a short in-drawn rush of air that settles into a struck crystal's shimmer.
    def primed(d, i):
        n = int(d * SR)
        t = clock(d)
        rush = bandnoise(n, 1200, 9000) * np.interp(t, [0, d * 0.35, d * 0.5, d], [0, 1, 0.25, 0])
        from matter import crystal
        return mix((0, rush, 0.7), (d * 0.3, crystal(d * 0.7, r(1500, 1700), 3), 0.45), d=d)
    cue('Primed', primed)
    print('body written')
