"""The Iron Colossus as a running machine (2026-12-22), made from nothing but arithmetic: no recordings, no samples.

Loops (seamless, one file each) for what never stops while he is awake, and three takes of each struck or blown sound.
Everything is dark on purpose: each file is rolled off and must keep under 1 % of its energy above 4 kHz.
Run:  python -I Art/Sound/colossus_machine.py          (Blender's Python will do; it has numpy)
Loops go to  Assets/Resources/World/Hollowdeep/Creatures/Colossus/Sound, takes to  Assets/Resources/Resonance/Colossus.
"""
import sys
import wave
from pathlib import Path
import numpy as np

SR = 48000
ROOT = Path(sys.argv[1]) if len(sys.argv) > 1 else Path(__file__).resolve().parents[2]
LOOPS = ROOT / 'Assets/Resources/World/Hollowdeep/Creatures/Colossus/Sound'
TAKES = ROOT / 'Assets/Resources/Resonance/Colossus'
rng = np.random.default_rng(0)
N = lambda d: int(SR * d)
clock = lambda d: np.arange(N(d)) / SR


def shape(x, lo, hi, order=2, wrap=False):
    """Band-limit. On a circle for loops, padded for takes."""
    m = len(x) if wrap else 1 << (2 * len(x) - 1).bit_length()
    f = np.fft.rfftfreq(m, 1 / SR)
    g = 1 / np.sqrt(1 + (f / hi) ** (2 * order))
    if lo:
        g = g / np.sqrt(1 + (lo / np.maximum(f, .5)) ** (2 * order))
    return np.fft.irfft(np.fft.rfft(x, m) * g, m)[:len(x)]


def air(n, lo, hi, wrap=False, order=2):
    y = shape(rng.standard_normal(n), lo, hi, order, wrap)
    return y / y.std()


def line(n, *points):
    d = n / SR
    return np.interp(np.arange(n) / SR, [p[0] * d for p in points], [p[1] for p in points])


def wander(n, rate, wrap=True):
    """Slow unevenness, mean 0, spread 1."""
    k = max(3, int(n / SR * rate))
    v = rng.standard_normal(k)
    x = np.arange(n) / n * k
    i = x.astype(int)
    u = x - i
    u = u * u * (3 - 2 * u)
    return v[i % k] * (1 - u) + v[(i + 1) % k] * u


def iron(d, f0, ring, modes=14, thud=1.0, dull=1500, grit=.5):
    """Heavy plate under a blow: bending modes of a bar (not a bell), each a close pair that beats, over a thud."""
    t = clock(d)
    y = np.zeros(len(t))
    for k in range(modes):
        f = f0 * ((k + 1.5) / 1.5) ** 1.62 * rng.uniform(.95, 1.05)
        if f > 3000:
            break
        a = 1 / (1 + (f / dull) ** 2) / (1 + .25 * k)
        fall = ring / (1 + (f / 520) ** 1.1)
        for twin in (1, 1 + rng.uniform(.002, .009)):
            y += a * rng.uniform(.5, 1) * np.sin(2 * np.pi * f * twin * t + rng.uniform(0, 6.28)) * np.exp(-t / fall)
    y /= np.abs(y).max()
    low = np.sin(2 * np.pi * (43 * t + 1.7 * (1 - np.exp(-t * 24)))) * np.exp(-t * 9)
    crush = air(len(t), 90, 1300) * np.exp(-t * 34) * .30
    return (y * .55 + thud * low + grit * crush) * np.minimum(1, t / .002)


def hall(x, seconds, amount, dark=1100):
    """The foundry round it: a long dark tail, always well under the blow itself."""
    n = len(x)
    t = np.arange(n) / SR
    g = shape(rng.standard_normal(n) * np.exp(-t * 6.9 / seconds) * (1 - np.exp(-t * 45)), 110, dark)
    g /= np.sqrt((g ** 2).sum())
    m = 1 << (2 * n - 1).bit_length()
    far = np.fft.irfft(np.fft.rfft(x, m) * np.fft.rfft(g, m), m)[:n]
    return x + far * (.32 * amount * np.abs(x).max() / np.abs(far).max())


def put(y, x, at, gain=1.0):
    """Lay x into y; on loops the tail comes round to the front."""
    i = (np.arange(len(x)) + int(at * SR)) % len(y)
    np.add.at(y, i, x * gain)


def lay(d, *parts):
    y = np.zeros(N(d))
    for x, at, gain in parts:
        a = int(at * SR)
        k = min(len(x), len(y) - a)
        y[a:a + k] += x[:k] * gain
    return y


def breath(d, lo, hi, peak=.2):
    t = clock(d)
    return air(len(t), lo, hi) * np.clip(t / (d * peak), 0, 1) ** 1.5 * np.clip((d - t) / (d * (1 - peak)), 0, 1) ** 2


# ---- What never stops ------------------------------------------------------------------------------------------------
def engine_cold():
    """An old beam engine: a heavy stroke, the breath back in, the valve gear dropping. One stroke in four drags."""
    beat, strokes = 1.0, 8
    n = N(beat * strokes)
    y = np.zeros(n)
    for k in range(strokes):
        at = k * beat + rng.uniform(-.02, .02) + (.07 if k % 4 == 3 else 0)
        t = clock(.9)
        put(y, (np.sin(2 * np.pi * (38 * t + 1.1 * (1 - np.exp(-t * 20)))) + .35 * np.sin(2 * np.pi * 79 * t)) * np.exp(-t * 7) * np.minimum(1, t / .012), at, 1.0)
        put(y, breath(.42, 80, 620, .15), at + .03, .16)
        put(y, breath(.40, 60, 380, .55), at + .50, .10)
        put(y, iron(.5, rng.uniform(150, 170), .07, thud=.3, dull=700), at + .46, .26 if k % 4 != 3 else .40)
        put(y, iron(.3, rng.uniform(260, 290), .035, thud=.05, dull=700), at + .58, .13)
    # The flywheel's own weight going round, and dry bearings.
    turn = np.arange(n) / n * strokes
    y += shape(rng.standard_normal(n), 40, 170, wrap=True) * 1.1 * (.55 + .45 * np.cos(2 * np.pi * turn - 1.2))
    y += shape(rng.standard_normal(n), 220, 620, wrap=True) * .22 * np.clip(np.cos(2 * np.pi * turn + 1.0), 0, 1) ** 3
    return y


def engine_hot():
    """The same engine overdriven: four strokes a second, exhaust in every one, no two alike, plates rattling on them."""
    rate, seconds = 4, 6
    n = N(seconds)
    y = np.zeros(n)
    for k in range(rate * seconds):
        at = k / rate + rng.uniform(-.014, .014)
        hard = rng.uniform(.72, 1.0) * (1.18 if k % 4 == 0 else 1) * (.45 if k % 12 == 7 else 1)
        t = clock(.42)
        boom = np.sin(2 * np.pi * (47 * t + .9 * (1 - np.exp(-t * 32)))) + .5 * np.sin(2 * np.pi * 93 * t + 1)
        put(y, np.tanh(boom * 1.6) * np.exp(-t * 11) * np.minimum(1, t / .006), at, hard)
        put(y, air(N(.2), 110, 900) * np.exp(-clock(.2) * 19), at + .008, .24 * hard)
        put(y, iron(.28, rng.uniform(180, 240), .045, thud=.1, dull=800), at + rng.uniform(.10, .14), .20 * hard)
    p = 2 * np.pi * np.arange(n) / SR
    growl = sum(np.sin(p * round(56 * h * seconds) / seconds + h) / h for h in range(1, 9))
    y += .14 * growl * (1 + .5 * wander(n, 5))
    return np.tanh(y * .9)


def furnace():
    """Fire behind iron doors: a deep draught that gutters, and coals giving way."""
    n = N(7)
    y = air(n, 35, 190, True) * (1 + .28 * wander(n, 2.2)) + .42 * air(n, 150, 640, True) * np.clip(.75 + .4 * wander(n, 7), .1, 2)
    y += .5 * air(n, 28, 85, True) * np.clip(1 + .5 * wander(n, 9), 0, 2)
    for _ in range(46):
        t = clock(.07)
        put(y, air(len(t), 220, 1500) * np.exp(-t * rng.uniform(60, 140)), rng.uniform(0, 7), rng.uniform(.25, 1.0))
    return y


def jet():
    """The hammer burning: a blast with a floor under it, torn, not hissing."""
    n = N(4)
    torn = np.clip(1 + .34 * wander(n, 38) + .22 * wander(n, 90), .2, 2)
    y = air(n, 38, 260, True) * 1.0 * torn + .62 * air(n, 180, 1150, True) * np.clip(1 + .3 * wander(n, 60), .2, 2)
    p = 2 * np.pi * np.arange(n) / SR
    for f, a in ((61.25, .5), (92, .32), (122.75, .2), (184.25, .1)):
        y += a * np.sin(p * f + 1.2 * wander(n, 6))
    return np.tanh(y * .55)


def governor():
    """The iron weights going round behind his head. The game turns it faster by pitch."""
    n = N(4)
    turns = np.arange(n) / SR * 3
    y = shape(rng.standard_normal(n), 90, 420, wrap=True) * 2 * (.35 + .65 * (.5 + .5 * np.cos(2 * np.pi * turns)) ** 2)
    y += .05 * np.sin(2 * np.pi * 96 * np.arange(n) / SR + 2 * np.sin(2 * np.pi * turns)) * (1 + .5 * np.cos(2 * np.pi * turns))
    for k in range(12):
        put(y, iron(.16, rng.uniform(300, 340), .02, thud=.05, dull=700), k / 3 + rng.uniform(0, .01), .20)
    return y


# ---- Struck and blown ------------------------------------------------------------------------------------------------
def step():
    # Two tons of boot: the sole, the stone under it, then the leg settling on its springs.
    return hall(lay(1.5, (iron(1.4, rng.uniform(56, 64), .24, thud=1.5, dull=520, grit=1), 0, 1), (breath(.5, 60, 420, .08), .02, .22),
                    (iron(.6, rng.uniform(150, 175), .08, thud=.1, dull=700), rng.uniform(.13, .17), .30), (iron(.5, rng.uniform(190, 215), .06, thud=.05, dull=700), rng.uniform(.24, .29), .15)), 1.5, .5)


def impact():
    # The hammer coming down: a floor's worth of low end, the head ringing dully, rubble after.
    d = 2.8
    t = clock(d)
    floor = np.sin(2 * np.pi * (33 * t + 2.6 * (1 - np.exp(-t * 15)))) * np.exp(-t * 3.6)
    y = lay(d, (floor, 0, 1.5), (iron(d, rng.uniform(66, 74), .50, 18, 1.1, 620, 1.6), 0, 1.0), (breath(1.6, 45, 520, .04), .01, .30))
    for _ in range(16):
        a = .12 + rng.exponential(.38)
        if a < 2.2:
            y += lay(d, (iron(.3, rng.uniform(170, 420), .03, thud=.25, dull=600), a, .16 * np.exp(-a)))
    return hall(np.tanh(y * .9), 2.6, .7)


def ignite():
    # Fuel lights a moment before the blast is let through.
    d = 1.5
    t = clock(d)
    whump = np.sin(2 * np.pi * (36 * t + 2.2 * (1 - np.exp(-t * 14)))) * np.exp(-t * 5.2)
    roar = air(len(t), 50, 760) * line(len(t), (0, 0), (.02, 1), (.3, .55), (.6, .16), (1, 0))
    return hall(np.tanh(lay(d, (whump, .05, 1.7), (roar, .05, .50), (iron(.3, 230, .04, thud=.2, dull=700), 0, .4))), 1.7, .4)


def vent():
    # Pressure let go through both doors: a dull burst that sinks as it empties.
    d = 1.9
    n = N(d)
    k = line(n, (0, 0), (.02, 1), (.18, .7), (.6, .22), (1, 0))
    y = air(n, 70, 420) * k + .62 * air(n, 260, 1300) * k ** 1.6 + .3 * air(n, 30, 110) * line(n, (0, 0), (.01, 1.6), (.3, .3), (1, 0))
    return hall(lay(d, (y, .03, 1), (iron(.6, 130, .10, thud=.7, dull=600), 0, .8)), 1.6, .35)


def leak():
    d = rng.uniform(.55, .85)
    n = N(d)
    return air(n, 160, 1050) * line(n, (0, 0), (.08, 1), (.35, .6), (1, 0)) * np.clip(1 + .3 * wander(n, 24), .2, 2)


def cough():
    # The engine misses: a stroke that does not fire, a knock, and it catches again.
    return hall(lay(1.3, (iron(.6, 88, .12, thud=1, dull=520, grit=1), 0, .8), (breath(.35, 70, 640, .1), .05, .35), (iron(.4, 140, .07, thud=.5, dull=600), .27, .5),
                    (iron(.5, 78, .12, thud=1.4, dull=500, grit=1), .52, 1), (breath(.5, 50, 700, .08), .53, .42)), 1.4, .35)


def spring():
    # A leg's five struts taking his weight: a short groan of steel sliding in its barrel.
    d = .8
    n = N(d)
    f = line(n, (0, 96), (.25, 72), (1, 60)) * (1 + .03 * wander(n, 14))
    p = 2 * np.pi * np.cumsum(f) / SR
    slip = np.maximum(0, np.sin(p)) ** 6
    y = shape(slip * (1 + .5 * air(n, 60, 500)), 60, 700) * line(n, (0, 0), (.05, 1), (.4, .5), (1, 0))
    return lay(d, (y / np.abs(y).max(), 0, 1), (iron(.5, 170, .06, thud=.2, dull=700), .02, .35))


def ratchet():
    return lay(.4, (iron(.35, rng.uniform(205, 235), .045, thud=.35, dull=620), 0, 1), (iron(.3, 300, .03, thud=.1, dull=600), .06, .35))


def engine_stop():
    # The last six strokes, each later and weaker than the one before, and the wheel running down.
    d = 4.6
    y = np.zeros(N(d))
    at = 0
    for k in range(6):
        t = clock(.8)
        s = np.sin(2 * np.pi * ((40 - 2 * k) * t + (1 - np.exp(-t * 18)))) * np.exp(-t * 7)
        y += lay(d, (s, at, 1 - .13 * k), (iron(.5, 150 - 8 * k, .07, thud=.3, dull=600), at + .16 + .05 * k, .4 - .04 * k), (breath(.5, 60, 420, .2), at + .05, .18))
        at += .30 + .13 * k
    n = N(d)
    y += air(n, 40, 210) * line(n, (0, .20), (.7, .08), (1, 0))
    return hall(y, 2.2, .4)


def engine_start():
    # It turns over three times, and then it does not stop.
    d = 3.2
    y = np.zeros(N(d))
    for at, g in ((0, .5), (.52, .6), (.96, .8), (1.32, 1.1), (1.58, .8), (1.83, .9), (2.08, .8), (2.33, .6), (2.58, .4)):
        t = clock(.5)
        y += lay(d, (np.tanh(1.7 * np.sin(2 * np.pi * (45 * t + 1.2 * (1 - np.exp(-t * 25))))) * np.exp(-t * 9), at, g), (breath(.28, 80, 800, .08), at, .28 * g), (iron(.35, 175, .05, thud=.3, dull=700), at + .12, .3 * g))
    n = N(d)
    y += air(n, 45, 420) * line(n, (0, 0), (.41, .05), (.44, .5), (.7, .3), (1, 0))
    return hall(np.tanh(y), 1.8, .4)


def hurt():
    return hall(lay(1.0, (iron(.9, rng.uniform(120, 150), .17, thud=.9, dull=760, grit=1), 0, 1), (iron(.4, rng.uniform(240, 280), .05, thud=.1, dull=700), rng.uniform(.06, .10), .25)), 1.2, .25)


def armor():
    # A blade that got nowhere: shorter, higher, no weight under it.
    return hall(lay(.8, (iron(.7, rng.uniform(210, 250), .12, thud=.35, dull=900, grit=1), 0, 1)), 1.0, .22)


def plate_break():
    d = 2.6
    parts = [(iron(1.8, 82, .34, 16, 1.3, 700, 1.6), 0, 1.1), (iron(1.2, 128, .22, thud=.6, dull=800, grit=1), .05, .7)]
    at = .42
    for k in range(6):
        parts.append((iron(.8, rng.uniform(110, 135), .18 - .02 * k, thud=.6, dull=700), at, .62 * .72 ** k))
        at += .36 * .74 ** k
    return hall(np.tanh(lay(d, *parts)), 2.0, .5)


def groan(d, a, b):
    """Iron under load, giving in small slips. Not a voice: the pitch never holds."""
    n = N(d)
    f = np.interp(np.linspace(0, 1, n), np.linspace(0, 1, 9), np.linspace(a, b, 9) * rng.uniform(.86, 1.16, 9))
    p = np.cumsum(f) / SR
    y = shape((np.mod(p, 1) < .22) * (1 + .4 * air(n, 60, 600)), 45, 560)
    return y / np.abs(y).max() * line(n, (0, 0), (.2, 1), (.7, .8), (1, 0))


def idle():
    return hall(lay(2.4, (groan(1.8, 46, 34), 0, .8), (iron(.6, 160, .08, thud=.3, dull=600), 1.5, .4), (breath(.8, 60, 480, .2), 1.5, .16)), 1.8, .35)


def stir():
    return hall(lay(3.0, (groan(2.2, 30, 48), 0, .9), (iron(.8, 118, .12, thud=.8, dull=560), 1.9, .7), (iron(.5, 180, .06, thud=.2, dull=600), 2.15, .3)), 2.4, .45)


def death():
    # The groan of the whole frame, one last vent, and all of it coming down.
    d = 5.5
    return hall(np.tanh(lay(d, (groan(2.6, 58, 26), 0, .9), (breath(1.6, 50, 620, .1), .5, .30), (iron(2.4, 60, .5, 16, 1.7, 560, 1.6), 2.3, 1.2), (iron(1.6, 84, .3, thud=1.1, dull=600, grit=1), 2.75, .8),
                            (iron(1.2, 120, .2, thud=.6, dull=620), 3.25, .5), (iron(.9, 150, .12, thud=.4, dull=600), 3.7, .3), (breath(2.2, 40, 420, .1), 2.35, .32))), 3.0, .6)


def tell(y, name, top=.01):
    s = np.abs(np.fft.rfft(y)) ** 2
    f = np.fft.rfftfreq(len(y), 1 / SR)
    share = [10 * np.log10(s[f > e].sum() / s.sum() + 1e-12) for e in (100, 400, 1000, 2000, 4000)]
    print(f'{name:24s} {len(y) / SR:4.1f} s  centre {(s * f).sum() / s.sum():4.0f} Hz  peak/rms {20 * np.log10(np.abs(y).max() / y.std()):4.1f} dB  above 100/400/1k/2k/4k: ' + ' '.join(f'{v:4.0f}' for v in share))
    assert s[f > 4000].sum() / s.sum() < top, name


def save(y, path):
    with wave.open(str(path), 'wb') as w:
        w.setparams((1, 2, SR, 0, 'NONE', 'not compressed'))
        w.writeframes((np.clip(y, -1, 1) * 32767).astype('<i2').tobytes())


if __name__ == '__main__':
    LOOPS.mkdir(parents=True, exist_ok=True)
    TAKES.mkdir(parents=True, exist_ok=True)
    for n, (name, make) in enumerate(dict(EngineCold=engine_cold, EngineHot=engine_hot, Furnace=furnace, Jet=jet, Governor=governor).items()):
        rng = np.random.default_rng(8100 + n)
        y = shape(make(), 28, 2600, wrap=True)
        y = y - y.mean()
        y = y / np.abs(y).max() * .86
        seam = abs(y[0] - y[-1]) / (np.abs(np.diff(y)).max() + 1e-9)
        tell(y, name)
        assert seam <= 1, f'{name}: a click at the seam ({seam:.2f})'
        save(y, LOOPS / f'Colossus{name}.wav')
    for n, (name, make) in enumerate(dict(Step=step, Impact=impact, Ignite=ignite, Vent=vent, Leak=leak, Cough=cough, Spring=spring, Ratchet=ratchet, EngineStop=engine_stop, EngineStart=engine_start,
                                          Hurt=hurt, Armor=armor, PlateBreak=plate_break, Idle=idle, Stir=stir, Death=death).items()):
        for take in range(3):
            rng = np.random.default_rng(8200 + n * 10 + take)
            y = shape(make(), 28, 2800)
            k = N(.03)
            y[-k:] *= np.linspace(1, 0, k)
            y = y / np.abs(y).max() * .86
            if take == 0:
                tell(y, name)
            save(y, TAKES / f'Colossus{name}_{take}.wav')
