"""The Iron Colossus's new sounds (2026-12-22): heavy, dull and close, with nothing above about 4 kHz.

Struck metal is a handful of low inharmonic modes under a thud; steam, fire and scraping are filtered noise. Every take
is rolled off at LP (the person finds bright sounds hurtful), so the clicks read as dull ratchets, not as ticks.
Writes three takes of each cue to Assets/Resources/Resonance/Colossus.  Run: python -I Art/Sound/colossus.py
"""
import wave
from pathlib import Path
import numpy as np

SR, LP = 48000, 3600
OUT = Path(__file__).resolve().parents[2] / 'Assets/Resources/Resonance/Colossus'
rng = np.random.default_rng(0)


def clock(d):
    return np.arange(int(SR * d)) / SR


def filt(x, lo, hi, order=4):
    m = 1 << (2 * len(x) - 1).bit_length()
    f = np.fft.rfftfreq(m, 1 / SR)
    g = 1 / np.sqrt(1 + (f / hi) ** (2 * order))
    if lo:
        g = g * 1 / np.sqrt(1 + (lo / np.maximum(f, 1)) ** (2 * order))
    y = np.fft.irfft(np.fft.rfft(x, m) * g, m)[:len(x)]
    return y


def noise(d, lo, hi):
    y = filt(rng.normal(size=int(SR * d)), lo, hi)
    return y / (y.std() + 1e-9) * .3


def hit(d, f0, ring, at=0.0, modes=9, body=1.0):
    """A struck piece of heavy plate: a thud and a few low modes, each dying sooner the higher it is."""
    t = clock(d) - at
    on = t >= 0
    u = np.where(on, t, 0)
    y = np.zeros(len(t))
    for k in range(modes):
        f = f0 * (1 + k * rng.uniform(.62, .95)) ** 1.15
        if f > 3200:
            break
        y += np.sin(2 * np.pi * f * u + rng.uniform(0, 6)) * np.exp(-u * (1 + k * .9) / ring) / (1 + k * .7)
    thud = np.sin(2 * np.pi * (52 * u + 26 * (1 - np.exp(-u * 26)) / 26 * 3)) * np.exp(-u * 13) * 1.6 * body
    snap = noise(d, 120, 2200) * np.exp(-u * 70) * 1.3
    return (y * .5 + thud + snap) * on * np.minimum(1, u / .0015)


def swell(d, points):
    return np.interp(clock(d), [p[0] for p in points], [p[1] for p in points])


def gather():
    d = rng.uniform(.75, .95); t = clock(d)
    # Metal under load gives in small slips: low grunts at an uneven, rising rate.
    phase = np.cumsum(14 + 16 * t / d + 5 * np.interp(t, np.linspace(0, d, 9), rng.normal(size=9))) / SR
    slip = (np.mod(phase, 1) < .35).astype(float)
    y = filt(slip * noise(d, 70, 900) * 2 + noise(d, 50, 160), 45, 1100)
    return y * swell(d, [(0, 0), (.12, .7), (d * .7, 1), (d, 0)])


def scrape():
    d = rng.uniform(.8, 1.0); t = clock(d)
    rough = 1 + .6 * np.interp(t, np.linspace(0, d, 60), rng.normal(size=60))
    y = noise(d, 90, 1300) * rough + .6 * noise(d, 60, 260)
    return y * swell(d, [(0, 0), (.08, .9), (d * .6, 1), (d, 0)])


def chain():
    d = .75; y = np.zeros(int(SR * d))
    at = 0.0
    for k in range(rng.integers(5, 8)):
        y += hit(d, rng.uniform(420, 760), .05, at, 5, .12) * rng.uniform(.4, 1) * (1 - k * .09)
        at += rng.uniform(.035, .12)
    return y


def whine():
    d = .42; t = clock(d)
    f = 170 + 420 * (t / .34) ** 1.6
    p = 2 * np.pi * np.cumsum(f) / SR
    y = np.sin(p) + .45 * np.sin(2 * p + .4) + .2 * np.sin(3 * p) + .5 * noise(d, 200, 1400)
    return y * swell(d, [(0, 0), (.3, 1), (.36, .8), (d, 0)])


def ignite():
    d = 1.1; t = clock(d)
    boom = np.sin(2 * np.pi * (44 * t + 1.6 * (1 - np.exp(-t * 18)))) * np.exp(-t * 6) * 1.7
    roar = noise(d, 60, 900) * swell(d, [(0, 0), (.03, 2.2), (.35, 1.4), (.65, .5), (d, 0)])
    hiss = noise(d, 500, 2600) * swell(d, [(0, 0), (.02, .7), (.3, .3), (d, 0)])
    return boom + roar + hiss


def steam():
    # A great kettle giving way: breath first, then two low whistles sliding up and settling. Not a voice.
    d = 2.2; t = clock(d)
    f = 300 + 230 * (1 - np.exp(-t * 3.2)) + 5 * np.sin(2 * np.pi * 5 * t)
    p = 2 * np.pi * np.cumsum(f) / SR
    tone = np.sin(p) + .6 * np.sin(1.26 * p) + .22 * np.sin(2 * p)
    y = tone * swell(d, [(0, 0), (.25, .7), (1.2, .8), (d, 0)]) + noise(d, 200, 2600) * swell(d, [(0, 0), (.04, 2), (.6, 1.1), (d, 0)])
    return y


def spark():
    d = .4; y = np.zeros(int(SR * d))
    for at in (0, rng.uniform(.13, .17)):
        y += hit(d, 900, .02, at, 4, .05) + hit(d, 180, .04, at, 3, .2) * .5
    return y


CUES = {
    'Gather': gather, 'Scrape': scrape, 'Chain': chain, 'Whine': whine, 'Ignite': ignite, 'Steam': steam, 'Spark': spark,
    'Clunk': lambda: hit(.8, rng.uniform(95, 115), .16),
    'Click': lambda: hit(.25, rng.uniform(330, 380), .035, body=.35),
    'Slap': lambda: hit(.6, rng.uniform(140, 165), .09, body=1.2) + .5 * chain()[:int(SR * .6)],
    'Impact': lambda: hit(1.6, rng.uniform(58, 68), .38, modes=12, body=1.6) + noise(1.6, 40, 700) * np.exp(-clock(1.6) * 4) * 1.2,
    'Snap': lambda: sum(hit(.5, f, .06, a, 7, .5) for f, a in ((240, 0), (300, .018), (270, .04))),
    'Shutter': lambda: hit(.3, rng.uniform(250, 290), .05, body=.4),
    'Slam': lambda: sum(hit(.7, f, .1, a, 8, .9) for f, a in ((150, 0), (170, .03), (140, .055), (160, .085))),
    'Knock': lambda: hit(1.1, rng.uniform(72, 80), .3, body=1.7),
}
OUT.mkdir(parents=True, exist_ok=True)
for n, (name, make) in enumerate(CUES.items()):
    for take in range(3):
        rng = np.random.default_rng(7000 + n * 10 + take)
        y = filt(make(), 32, LP)
        y[-int(SR * .02):] *= np.linspace(1, 0, int(SR * .02))
        y = y / np.abs(y).max() * .86
        s = np.abs(np.fft.rfft(y)) ** 2; f = np.fft.rfftfreq(len(y), 1 / SR)
        if take == 0:
            print(f'{name:8s} {len(y)/SR:4.2f} s  centroid {(s*f).sum()/s.sum():5.0f} Hz  above 4 kHz {s[f>4000].sum()/s.sum():.4f}')
        with wave.open(str(OUT / f'Colossus{name}_{take}.wav'), 'wb') as w:
            w.setparams((1, 2, SR, 0, 'NONE', 'not compressed'))
            w.writeframes((y * 32767).astype('<i2').tobytes())
