"""The Last Sovereign of Kista, heard (2026-12-22): made from nothing but arithmetic, no recordings, no samples.

What he is made of, and how each part of it sounds:
  his sword    a bar of steel two and a half metres long and a hand wide. Bent across its width such a bar rings on D (147 Hz and
               its overtones, 1 : 2.76 : 5.40 ...), twisted it rings on A (110 Hz and its multiples), and bent across its flat it
               has a mode every hundred hertz or so: a dark clang, not a ping. The music of the fight is written round that D and A.
  his armour   shells of plate, padded from within: many short modes, never a clean note; lames that slide; mail that whispers.
  the hall     flags on rubble: a thud you feel, a crack, and grit that goes on falling.
  the air      a wide blade drags a wake behind it: noise whose colour climbs and falls with the speed of the steel.
  the fire     the azure of the dead: a low draught that breathes in vowels, with D and A singing somewhere inside it.
  the dead     bowed glass, and glass that breaks.
  the king     nobody inside: breath through an empty helm.
Harsh highs hurt (the person): every file is rolled off, and may keep no more than 3 % of its energy above 4 kHz.

Run:  python -I Art/Sound/king.py [project folder] [-only Name,Name] [-part 2/6]        (Blender's Python will do; it has numpy)
Takes go to Assets/Resources/Resonance/Kista/King*.wav, loops to Assets/Resources/Kista/Sovereign/Sound.
"""
import sys
import wave
import zlib
from pathlib import Path
import numpy as np

SR = 48000
rng = np.random.default_rng(0)
N = lambda d: int(round(SR * d))
clock = lambda d: np.arange(N(d)) / SR
U = lambda a, b: float(rng.uniform(a, b))
D2, A2, D3, F3, A3, D4, A4, D5, A5 = 73.42, 110.0, 146.83, 174.61, 220.0, 293.66, 440.0, 587.33, 880.0


# ---- Tools -----------------------------------------------------------------------------------------------------------
def conv(a, b, n=None):
    n = n or len(a) + len(b) - 1
    m = 1 << (len(a) + len(b)).bit_length()
    return np.fft.irfft(np.fft.rfft(a, m) * np.fft.rfft(b, m), m)[:n]


def tone(x, gain, wrap=False):
    """A fixed filter. gain(f) -> magnitude. On a circle for loops."""
    m = len(x) if wrap else 1 << (2 * len(x) - 1).bit_length()
    f = np.fft.rfftfreq(m, 1 / SR)
    return np.fft.irfft(np.fft.rfft(x, m) * gain(f), m)[:len(x)]


def band(x, lo, hi, order=2, wrap=False):
    def g(f):
        k = 1 / np.sqrt(1 + (f / hi) ** (2 * order))
        return k / np.sqrt(1 + (lo / np.maximum(f, .5)) ** (2 * order)) if lo else k
    return tone(x, g, wrap)


def air(n, lo, hi, order=2, wrap=False):
    y = band(rng.standard_normal(n), lo, hi, order, wrap)
    return y / y.std()


def moving(x, gain, frame=2048, hop=256, wrap=False):
    """A filter that moves. gain(f, t) -> magnitude for t an array of frame centres (frames x 1) and f (1 x bins)."""
    n = len(x)
    if wrap:
        x = np.concatenate([x[-frame:], x, x[:frame]])
    else:
        x = np.concatenate([np.zeros(frame), x, np.zeros(frame)])
    starts = np.arange(0, len(x) - frame, hop)
    w = np.hanning(frame + 1)[:frame]
    f = np.fft.rfftfreq(frame, 1 / SR)[None, :]
    t = ((starts + frame / 2 - frame) / SR)[:, None]
    if wrap:
        t = np.mod(t, n / SR)
    y = np.zeros(len(x))
    k = np.zeros(len(x))
    G = gain(f, t)
    for i, s in enumerate(starts):
        y[s:s + frame] += np.fft.irfft(np.fft.rfft(x[s:s + frame] * w) * G[i], frame) * w
        k[s:s + frame] += w * w
    return (y / np.maximum(k, 1e-6))[frame:frame + n]


def line(n, *points):
    """Straight lines through (share of the whole, level)."""
    return np.interp(np.arange(n) / max(1, n - 1), [p[0] for p in points], [p[1] for p in points])


def bump(t, at, before, after, p=1.0):
    """Rises to 1 at `at`, falls after it: the shape of anything that passes."""
    u = np.where(t < at, (t - at) / before, (t - at) / after)
    return np.exp(-np.abs(u) ** 1.7 * 1.2) ** p


def wander(n, rate, wrap=False):
    """Slow unevenness: mean 0, spread 1."""
    k = max(4, int(n / SR * rate) + (0 if wrap else 2))
    v = rng.standard_normal(k)
    x = np.arange(n) / n * (k if wrap else k - 1)
    i = x.astype(int)
    u = x - i
    u = u * u * (3 - 2 * u)
    return v[i % k] * (1 - u) + v[(i + 1) % k] * u


def lay(d, *parts):
    """Put (sound, at, gain) together on a length of d seconds."""
    y = np.zeros(N(d))
    for x, at, gain in parts:
        a = int(at * SR)
        s = 0
        if a < 0:
            s, a = -a, 0
        k = min(len(x) - s, len(y) - a)
        if k > 0:
            y[a:a + k] += x[s:s + k] * gain
    return y


def unit(x):
    return x / (np.abs(x).max() + 1e-12)


def ends(x, a=.002, b=.03):
    t = np.arange(len(x))
    return x * np.minimum(1, t / (a * SR + 1)) * np.minimum(1, (len(x) - 1 - t) / (b * SR + 1))


def ringing(d, f, t60, amp):
    """The modes of a thing, struck once. Arrays of frequency, time to fall 60 dB, and strength."""
    t = clock(d)
    y = np.zeros(len(t))
    out = np.minimum(1, (len(t) - np.arange(len(t))) / min(.45 * SR, len(t) * .5)) ** 1.5
    keep = (f > 25) & (f < 15000)
    for ff, tt, aa in zip(f[keep], t60[keep], amp[keep]):
        k = min(len(t), int(tt * SR * 1.15) + 1)
        y[:k] += aa * np.sin(2 * np.pi * ff * t[:k] + U(0, 6.283)) * np.exp(-6.908 * t[:k] / tt)
    return y * out


def strike(d, ms, bounces=1, spread=.012, fall=.55, rough=.25):
    """The push of one hard thing on another: short rounded pushes, each later and weaker, with a little tearing in them."""
    n = N(d)
    y = np.zeros(n)
    at, g = 0.0, 1.0
    for _ in range(bounces):
        w = max(3, int(ms * U(.85, 1.2) * SR / 1000))
        i = int(at * SR)
        if i + w >= n:
            break
        y[i:i + w] += g * np.sin(np.pi * np.arange(w) / w) ** 2 * (1 + rough * rng.standard_normal(w))
        at += spread * U(.5, 1.5)
        g *= fall * U(.8, 1.2)
    return y / w * 60


def room(x, seconds=1.6, amount=.2, dark=2200, early=True):
    """A little of the hall that belongs to the blow itself: the floor and the nearest pillars, and a short dark tail.
    The game adds the hall's own long echo round every sound (KistaAcoustics)."""
    n = len(x)
    y = x.copy()
    if early:
        for ms, g in ((U(9, 13), .20), (U(17, 23), .15), (U(29, 37), .12), (U(43, 53), .09)):
            k = int(ms * SR / 1000)
            y[k:] += band(x, 90, 2600, 1)[:n - k] * g * amount * 3
    t = np.arange(n) / SR
    g = band(rng.standard_normal(n) * np.exp(-6.908 * t / seconds) * (1 - np.exp(-t * 60)), 120, dark, 1)
    far = conv(x, g / np.sqrt((g ** 2).sum()), n)
    return y + far * amount * np.abs(x).max() / (np.abs(far).max() + 1e-9)


# ---- His sword -------------------------------------------------------------------------------------------------------
def blade(d, held=1.0, bright=1.0, sing=1.0, low=1.0):
    """What the greatsword answers when it is struck. held: how much the gauntlets damp it. sing: how much of D and A is heard."""
    f, t60, a = [], [], []

    def mode(ff, tt, aa):
        for twin, share in ((1, 1), (1 + U(.0012, .0045), U(.35, .8))):
            f.append(ff * twin)
            t60.append(tt * U(.85, 1.15) / held)
            a.append(aa * share)
    # Across its width: D and its overtones.
    for k, r in enumerate((1, 2.756, 5.404, 8.933, 13.344, 18.638, 24.81, 31.87)):
        ff = D3 * r
        mode(ff, 3.4 / (1 + (ff / 900) ** .8), sing * (.55 if k == 0 else .8) * U(.7, 1.1) / (1 + (ff / 2600) ** 2))
    # Twisted: A and its multiples.
    for k in range(1, 22):
        ff = A2 * k * U(.996, 1.004)
        mode(ff, 2.6 / (1 + (ff / 800) ** .8), sing * .30 * U(.2, 1) / (1 + (ff / 2200) ** 2))
    # Across its flat: a mode every hundred hertz or so, further apart as they climb.
    for k in range(5, 42):
        ff = 11.9 * ((k + .5) / 1.5) ** 2 * U(.985, 1.015)
        mode(ff, 2.2 / (1 + (ff / 700) ** .75), low * U(.25, 1) * (ff / 700) ** .35 / (1 + (ff / (2400 * bright)) ** 2.4))
    return ringing(d, np.array(f), np.array(t60), np.array(a))


def hilt(d=.35):
    """Grip, guard and pommel knocking together in his fist."""
    f = np.array([U(190, 420) * U(1, 6) for _ in range(26)])
    return unit(conv(strike(d, 1.1, 3, .02, .5), ringing(d, f, .10 * (400 / f) ** .4, 1 / (1 + (f / 1500) ** 2)), N(d)))


def clang(d, ms=.55, bounces=3, held=1.0, bright=1.0, sing=.6, low=1.0):
    return unit(conv(strike(.12, ms, bounces, .010, .5), blade(d, held, bright, sing, low), N(d)))


def scraping(d, speed, bright=1.0, grain=1.0, sing=.35):
    """Its point over flagstones: the stone's grain plucks the steel, faster and brighter as it goes faster. speed(share) -> 0 to 1."""
    n = N(d)
    v = np.clip(speed, 0, 1.5)
    pluck = np.zeros(n)
    # Every grain it meets is a small blow; joints between the flags are larger ones.
    rate = 90 + 520 * v
    at = np.cumsum(rate) / SR
    hits = np.flatnonzero(np.diff(np.floor(at + .35 * wander(n, 60)), prepend=0) > 0)
    pluck[hits] = rng.exponential(1, len(hits)) * v[hits] ** .8
    pluck = conv(pluck, np.sin(np.pi * np.arange(14) / 14) ** 2, n)
    tear = air(n, 260, 2300 * bright, 1) * v ** 1.3
    steel = conv(pluck * grain + tear * .10, blade(.7, 3.2, bright, sing, .8), n)
    return unit(unit(steel) * .75 + unit(tear * (1 + .5 * wander(n, 45))) * .34 + unit(conv(pluck, ringing(.06, np.array([U(500, 2400) for _ in range(18)]), np.full(18, .035), np.ones(18)), n)) * .28)


# ---- Air, cloth ------------------------------------------------------------------------------------------------------
def swing(d, at, before, after, wide=.17, fast=17.0, edge=.35, power=1.0):
    """The wake of a wide blade. Its loudest colour follows the speed of the steel; the thin edge hisses a little above it."""
    t = clock(d)
    n = len(t)

    def speed(tt):
        return .12 + .88 * np.exp(-np.abs(np.where(tt < at, (tt - at) / before, (tt - at) / after)) ** 1.6)
    x = rng.standard_normal(n)

    def wake(f, tt):
        v = speed(tt)
        fc = fast * v / wide
        return (f / fc) ** 1.1 / (1 + (f / (fc * 1.5)) ** 2) ** 1.05 * v ** 2.6

    def hiss(f, tt):
        v = speed(tt)
        fc = .21 * fast * v / .0085
        return np.exp(-(np.log(np.maximum(f, 1) / fc) / .42) ** 2) * v ** 3.6
    body = moving(x, wake)
    thin = moving(rng.standard_normal(n), hiss)
    flutter = 1 + .22 * wander(n, 26)
    # The push of air that is felt more than heard.
    push = band(rng.standard_normal(n), 34, 95) * speed(t) ** 3
    return ends(unit(unit(body) * flutter + unit(thin) * edge + unit(push) * .5 * power), .01, .05)


def cloth(d, flaps=4, weight=1.0):
    """Velvet as heavy as a rug, thrown open: dull claps with a soft rush between them."""
    n = N(d)
    t = clock(d)
    y = air(n, 80, 620 / weight, 1) * bump(t, d * .38, d * .25, d * .3) * (1 + .4 * wander(n, 18)) * .30
    for k in range(flaps):
        at = d * (.12 + .62 * (k + U(-.2, .3)) / flaps)
        k_ = clock(.16)
        y += lay(d, (air(len(k_), 55, 430 / weight, 1) * np.exp(-k_ * 34) * np.minimum(1, k_ / .005), at, U(.5, 1) * np.exp(-1.1 * k / flaps)))
    return ends(unit(y), .02, .08)


# ---- His armour ------------------------------------------------------------------------------------------------------
def plate(d, f0, count=46, ring=.22, dull=1700):
    """A shell of plate, padded from within: as many modes above as below, and none of them lasts."""
    f = f0 + (np.arange(count) + rng.uniform(-.45, .45, count)) * f0 * U(.55, .75)
    f = np.abs(f)
    return ringing(d, f, ring * (400 / np.maximum(f, 120)) ** .55 * rng.uniform(.6, 1.4, count), rng.uniform(.25, 1, count) / (1 + (f / dull) ** 2.2))


def knock(d=.4, f0=210, ring=.22, ms=.9, dull=1700, bounces=2):
    return unit(conv(strike(.09, ms, bounces, .014, .45), plate(d, f0, ring=ring, dull=dull), N(d)))


def lames(d=.3, count=4, f0=520):
    """Narrow plates sliding over one another, each clicking home after the last."""
    parts = []
    at = 0
    for k in range(count):
        parts.append((knock(.2, f0 * U(.8, 1.35), .10, .5, 2100, 1), at, U(.4, 1) * .85 ** k))
        at += U(.018, .05)
    n = N(d)
    rub = air(n, 420, 2100, 1) * line(n, (0, 0), (.15, 1), (.7, .3), (1, 0)) * (1 + .6 * wander(n, 90)) * .10
    return unit(lay(d, *parts) + rub)


def mail(d, shape=None):
    """Forty thousand rings: a dry whisper, thousands of small clicks."""
    n = N(d)
    k = np.zeros(n)
    m = int(900 * d)
    k[rng.integers(0, n, m)] = rng.exponential(1, m)
    y = conv(k, ringing(.03, rng.uniform(1400, 3900, 16), np.full(16, .022), np.ones(16)), n)
    e = line(n, (0, 0), (.2, 1), (.6, .5), (1, 0)) if shape is None else shape
    return unit(y * e)


def rattle(d, hits, first=0.0, last=None, sizes=(170, 640), fall=.8, ring=.2):
    """Several plates in turn: what a suit of armour does when the man in it moves."""
    last = d * .7 if last is None else last
    parts = []
    for k in range(hits):
        at = first + (last - first) * ((k + U(-.3, .3)) / max(1, hits - 1) if hits > 1 else 0)
        f0 = sizes[0] * (sizes[1] / sizes[0]) ** rng.beta(1.2, 1.6)
        parts.append((knock(.45, f0, ring, U(.6, 1.2), 1700, int(rng.integers(1, 3))), max(0, at), U(.35, 1) * fall ** k))
    return lay(d, *parts)


# ---- Stone -----------------------------------------------------------------------------------------------------------
def thud(d=.9, f=44, drop=1.5, hold=.16, second=.75):
    t = clock(d)
    p = 2 * np.pi * (f * t + drop * f * .024 * (1 - np.exp(-t / .024)))
    y = .72 * np.sin(p) * np.exp(-t / hold) + second * np.sin(1.71 * p + .6) * np.exp(-t / (hold * .55)) + .6 * second * np.sin(2.93 * p + 1.9) * np.exp(-t / (hold * .34))
    return y * np.minimum(1, t / .0025)


def crack(d=.35, size=1.0):
    """Stone giving way: a dry report and its short, dull body."""
    n = N(d)
    t = clock(d)
    f = np.array([U(180, 1500) / size for _ in range(34)])
    body = conv(strike(.05, .8 * size, 3, .006, .6, .6), ringing(d, f, rng.uniform(.03, .10, 34) * size, 1 / (1 + (f / 1100) ** 2)), n)
    return unit(unit(body) + .5 * unit(air(n, 160 / size, 2600 / size, 1) * np.exp(-t * 46 / size)))


def pebble(size=1.0):
    d = .10 + .05 * size
    f = np.array([U(620, 2400) / size for _ in range(9)])
    return unit(conv(strike(.02, .35 * size, 1, .01, .5, .5), ringing(d, f, rng.uniform(.015, .045, 9) * size, 1 / (1 + (f / 1900) ** 2)), N(d)))


def grit(d, count, first=.03, size=(.6, 1.8), late=.35):
    """What was broken off comes down: each piece bounces, sooner and softer every time."""
    y = np.zeros(N(d))
    for _ in range(count):
        s = U(*size)
        at = first + rng.exponential(late)
        g, hop = U(.2, 1) * s ** .8 * np.exp(-1.6 * (at - first)), U(.07, .20)
        for _ in range(int(rng.integers(1, 5))):
            if at > d - .16:
                break
            y += lay(d, (pebble(s), at, g))
            at += hop
            hop *= .62
            g *= .5
    return y


def slide(d, size=1.0):
    """A flag dragging over another."""
    n = N(d)
    k = np.zeros(n)
    m = int(420 * d)
    k[rng.integers(0, n, m)] = rng.exponential(1, m)
    f = np.array([U(140, 1300) / size for _ in range(24)])
    y = unit(conv(k, ringing(.09, f, np.full(24, .05), 1 / (1 + (f / 700) ** 2)), n)) + .5 * unit(air(n, 50, 420 / size, 1) * (1 + .5 * wander(n, 22)))
    return y


# ---- The fire of the dead --------------------------------------------------------------------------------------------
VOWELS = np.array([[310, 760, 2300], [420, 860, 2350], [620, 1080, 2450], [480, 1500, 2400]])


def spirit(n, sung=.5, rate=1.3, wrap=False, notes=(D2 * 2, A2 * 2, D4)):
    """Air that breathes in vowels, with the notes of his sword somewhere in it."""
    k = VOWELS[rng.integers(0, 4, max(4, int(n / SR * rate) + 2))]
    if wrap:
        k[-1] = k[0]
    x = np.linspace(0, len(k) - 1, 400)
    i = np.minimum(x.astype(int), len(k) - 2)
    u = (x - i)[:, None]
    u = u * u * (3 - 2 * u)
    path = k[i] * (1 - u) + k[i + 1] * u
    d = n / SR

    def g(f, t):
        j = np.clip((t[:, 0] / d * 399).astype(int), 0, 399)
        y = np.zeros((len(t), f.shape[1]))
        for c, (w, a) in enumerate(((90, 1), (130, .55), (260, .10))):
            y += a / (1 + ((f - path[j, c][:, None]) / w) ** 2)
        return y
    whisper = moving(rng.standard_normal(n), g, wrap=wrap)
    y = unit(whisper)
    if sung:
        s = np.zeros(n)
        for note in notes:
            for h, a in ((1, 1), (2, .45), (3, .2)):
                q = tone(rng.standard_normal(n), lambda f, c=note * h: 1 / (1 + ((f - c) / (c * .006 + .8)) ** 2), wrap)
                s += a * q / (q.std() + 1e-12)
        y += sung * unit(s) * .8
    return y


def flame(n, wrap=False, low=1.0, rush=1.0):
    """The draught of a big fire with no wood in it: nothing crackles."""
    gust = np.clip(1 + .32 * wander(n, 7, wrap) + .20 * wander(n, 17, wrap), .15, 2.2)
    return unit(air(n, 45, 240, 1, wrap) * gust * low + .42 * air(n, 190, 950, 1, wrap) * gust ** 1.6 * rush)


def flare(d, at, before, after, sung=.4, deep=1.0):
    """The fire leaping: a soft clap of air, the roar behind it, and the voices going up with it."""
    n = N(d)
    t = clock(d)
    e = bump(t, at, before, after)
    y = flame(n) * e + .55 * unit(spirit(n, sung, 3)) * e ** 1.3
    return y + lay(d, (thud(.6, 52, 1.2, .09, .3) * deep, max(0, at - .02), .8))


# ---- The dead: bowed glass, and glass that breaks --------------------------------------------------------------------
def glass(d, f0, rise=.35, fall=.5, shimmer=1.0):
    """A glass rim bowed: nearly pure, but never still."""
    t = clock(d)
    n = len(t)
    y = np.zeros(n)
    for r, a in ((1, 1), (2.32, .30), (4.25, .07)):
        for twin in (1, 1 + U(.002, .005)):
            y += a * np.sin(2 * np.pi * np.cumsum(f0 * r * twin * (1 + .0016 * wander(n, 5))) / SR + U(0, 6)) * (1 + .25 * shimmer * wander(n, 9))
    y += .35 * unit(tone(rng.standard_normal(n), lambda f: 1 / (1 + ((f - f0) / (f0 * .02)) ** 2))) * 2
    e = np.minimum(1, t / (d * rise)) ** 1.6 * np.minimum(1, (d - t) / (d * fall)) ** 1.4
    return unit(y * e)


def shards(d, count=46, late=.10, lo=1300, hi=4300, ring=.16):
    y = np.zeros(N(d))
    for _ in range(count):
        f = U(lo, hi)
        k = 4
        p = unit(ringing(.3, f * np.array([1, 1.51, 2.2, 2.9])[:k], ring * rng.uniform(.4, 1.3, k) * (2000 / f) ** .5, np.array([1, .5, .22, .1])))
        y += lay(d, (ends(p, .0006, .02), rng.exponential(late), rng.exponential(.5) + .1))
    return unit(y)


# ---- Voices ----------------------------------------------------------------------------------------------------------
def helm(x):
    """Inside the helm: a tin room as big as a bucket, with slits for a door."""
    n = len(x)
    y = x.copy()
    for ms, g in ((1.05, .55), (1.62, -.35), (2.9, .22)):
        k = int(ms * SR / 1000)
        y[k:] += g * x[:n - k]
    return tone(y, lambda f: .35 + 1 / (1 + ((f - 430) / 190) ** 2) + .5 / (1 + ((f - 1180) / 260) ** 2))


def throat(n, f0, open_, rasp=1.0, hiss=.6):
    """A throat four metres tall that has forgotten how: slow, uneven pulses under a great deal of breath.
    f0: pitch (array), open_: 0 closed vowel to 1 open."""
    p = np.cumsum(f0 * (1 + .035 * wander(n, 55) + .02 * wander(n, 9))) / SR
    k = np.floor(p)
    u = p - k
    even = 1 - .45 * rasp * (k % 2)
    flow = np.where(u < .62, np.sin(np.pi * u / .62) ** 2, 0) * even
    voice = np.diff(flow, prepend=0) * 40
    src = voice * 1.0 + hiss * rng.standard_normal(n) * (.35 + .65 * flow)

    def g(f, t):
        o = np.interp(t[:, 0], np.arange(n) / SR, open_)[:, None]
        y = np.zeros((len(t), f.shape[1]))
        for base, up, w, a in ((250, 190, 80, 1), (700, 330, 120, .6), (1380, 220, 180, .22), (2050, 150, 260, .10)):
            y += a / (1 + ((f - base - up * o) / w) ** 2)
        return y / (1 + (f / 2600) ** 4)
    return moving(src, g, 1024, 128)


def choir(d, notes, rise=.5, fall=.4, people=5, open_=.4):
    """His dead guard, far behind him, on an open fifth."""
    n = N(d)
    t = clock(d)
    y = np.zeros(n)
    f = np.fft.rfftfreq(4, 1)
    for note in notes:
        for _ in range(people):
            c = note * 2 ** (U(-14, 14) / 1200)
            p = 2 * np.pi * np.cumsum(c * (1 + .0045 * np.sin(2 * np.pi * U(4.2, 5.3) * t + U(0, 6)) + .003 * wander(n, 4))) / SR
            for h in range(1, int(2600 / note)):
                ff = note * h
                a = 1 / (1 + ((ff - 360 - 200 * open_) / 110) ** 2) + .5 / (1 + ((ff - 780 - 260 * open_) / 140) ** 2) + .06 / (1 + ((ff - 2350) / 260) ** 2) + .02
                y += a * np.sin(p * h + U(0, 6))
    y = unit(y) + .10 * unit(spirit(n, 0, 1))
    e = np.minimum(1, t / (d * rise)) ** 1.5 * np.minimum(1, (d - t) / (d * fall)) ** 1.5
    return unit(y * e)


def horn(d, notes, rise, cut=.045, growl=.5, dark=950, swell=1.35):
    """The horn before a blow that no shield will stop. Blown harder and harder, and gone the moment before it falls."""
    n = N(d)
    t = clock(d)
    e = np.clip(t / rise, 0, 1) ** swell * np.clip((rise + cut - t) / cut, 0, 1)
    y = np.zeros(n)
    for j, (note, g) in enumerate(notes):
        for v in range(3):
            c = note * 2 ** (U(-7, 7) / 1200) * (1 - .055 * np.exp(-t / .10) + .004 * wander(n, 6))
            p = 2 * np.pi * np.cumsum(c) / SR
            for h in range(1, 15):
                # Brass: the harder it is blown, the more of its upper partials speak.
                a = h ** .25 * np.exp(-h * note / (dark * (.35 + 1.15 * e)))
                y += g * a * np.sin(p * h + .6 * h)
    y = unit(y) * (1 + growl * .35 * np.sin(2 * np.pi * 27 * t + 2 * wander(n, 5)) * e)
    return y * e + .07 * unit(air(n, 240, 1400, 1)) * e ** 1.5


def bell(d, base=D2, soft=1.0):
    """The bell of Kista, cast on D: hum, prime, minor third, fifth, and the octave the ear takes for its note."""
    f, tt, a = [], [], []
    for r, t60, amp in ((1, 9, .42), (2, 6.0, .60), (2.378, 6.5, .72), (3.0, 4.2, .42), (4.0, 5.2, 1.0), (5.02, 2.8, .40), (5.35, 2.6, .34), (6.03, 3.2, .62), (8.2, 2.3, .50), (10.7, 1.7, .40), (13.3, 1.2, .32), (16.2, .9, .26), (20.4, .7, .20), (25.3, .55, .15), (31.7, .4, .10)):
        for twin, share in ((1, 1), (1 + U(.0007, .0020), U(.5, .9))):
            f.append(base * r * twin)
            tt.append(t60)
            a.append(amp * share)
    return unit(conv(strike(.05, .55 * soft, 1, .01, .5, .1), ringing(d, np.array(f), np.array(tt), np.array(a)), N(d)))


# ======================================================================================================================
# The cues. Each returns one take. Where a sound must meet a moment in the fight, its peak is named here and in SovereignSound.cs.
# ======================================================================================================================
def k_swing():
    # The one-handed cuts. Peak at .30 s.
    d = .95
    return lay(d, (swing(d, .30, .15, .13, .17, U(15.5, 18.5), .34), 0, 1), (blade(.6, 1.6, 1, 1) * line(N(.6), (0, 0), (.3, 1), (1, 0)), .12, .012), (mail(.4), .10, .035))


def k_cleave():
    # Both hands, from above. Peak at .42 s.
    d = 1.25
    y = lay(d, (swing(d, .42, .24, .11, .21, U(16.5, 19), .28, 1.5), 0, 1), (rattle(.7, 4, 0, .45, (190, 520), .9), .0, .10), (mail(.5), .12, .04))
    return y


def k_thrust():
    # Point first: less wake, more edge. Peak at .20 s.
    d = .75
    return lay(d, (swing(d, .20, .11, .10, .11, U(19, 22), .55, .8), 0, 1), (clang(.7, .3, 1, 1.4, .8, 1) * line(N(.7), (0, 0), (.1, 1), (1, .2)), .06, .06), (rattle(.4, 2, .15, .3, (260, 600)), 0, .12))


def k_stone():
    # The blade stops in the floor. Struck at 0.
    d = 2.6
    y = lay(d, (thud(1.0, U(45, 51), 1.6, .12), 0, .80), (crack(.4, U(.9, 1.2)), 0, .85), (clang(2.4, .55, 4, 1.15, .9, .95), .001, .85), (hilt(), .012, .20), (grit(d, 20, .05), 0, .16))
    return room(np.tanh(y * 1.1), 1.5, .16)


def k_touch():
    # The point comes to rest on the flags. At 0.
    d = .9
    n = N(.22)
    return lay(d, (crack(.12, .55), 0, .45), (clang(.85, .32, 3, 2.3, .9, .7, .8), .001, .60), (scraping(.22, line(n, (0, .3), (1, .12)), .8, .8, .5) * line(n, (0, 0), (.15, 1), (1, 0)), .02, .16), (thud(.2, 96, .4, .025), 0, .22), (grit(d, 4, .03, (.4, .9), .2), 0, .10))


def k_plant():
    # Driven into the floor to a hand's depth, and left shuddering there.
    d = 2.8
    t = clock(2.4)
    shudder = clang(2.4, .9, 2, 2.0, .55, 1.0, 1.2) * (1 + .75 * np.sin(2 * np.pi * (31 * t - 2.0 * t * t)) * np.exp(-t * 2.2))
    y = lay(d, (thud(1.2, U(39, 43), 2.0, .18), 0, 1.05), (crack(.5, 1.4), 0, .90), (shudder, .004, .95), (slide(.25, 1.3) * line(N(.25), (0, 1), (1, 0)), .0, .22), (grit(d, 26, .08, (.7, 2.4)), 0, .18))
    return room(np.tanh(y * 1.1), 1.8, .2)


def k_draw():
    # Torn out of the stone: it grates, then it is free and sings. Free at .42 s.
    d = 2.6
    n = N(.5)
    s = scraping(.5, line(n, (0, .25), (.55, .7), (.85, 1.2), (.95, .2), (1, 0)), 1.0, 1.2, .5)
    free = conv(strike(.05, .5, 2, .01, .4), blade(2.1, .75, .8, 1.35), N(2.1))
    return room(lay(d, (s, 0, .75), (slide(.42, 1.2) * line(N(.42), (0, .3), (.8, 1), (1, 0)), 0, .28), (unit(free) * np.minimum(1, clock(2.1) / .03), .40, .55), (grit(d, 12, .30), 0, .14)), 1.6, .18)


def k_guard():
    # He turns the flat of it to you and sets his other hand behind it.
    d = 1.3
    return room(lay(d, (rattle(.5, 3, 0, .16, (240, 620)), 0, .42), (hilt(), .13, .5), (clang(1.1, .45, 1, .9, .7, 1.2), .15, .42), (cloth(.4, 2), 0, .12)), 1.2, .15)


def k_answer():
    # Your blade on the flat of his: a great dark clang, and the two of them grinding while he holds you there.
    d = 2.2
    n = N(.5)
    bind = scraping(.5, line(n, (0, 0), (.1, .5), (.7, .35), (1, 0)), .8, .6, .6)
    y = lay(d, (clang(2.0, .30, 4, .85, 1.35, .95), 0, 1), (thud(.5, 78, 1, .06), 0, .42), (knock(.5, 180, .25), .004, .4), (bind, .07, .22))
    return room(np.tanh(y * 1.1), 1.7, .2)


def k_catch():
    # The azure takes hold of the steel at the end of a cut: drawn in, then lit. Lit at .22 s.
    d = 1.2
    return lay(d, (swing(.4, .24, .16, .05, .12, 14, .3, .3), 0, .35), (flare(1.0, .22, .07, .24, .7, .6), 0, .62), (glass(.9, A4, .22, .6), .10, .10), (glass(.9, D5, .2, .7), .14, .06), (blade(.8, 1.2, .7, 1.6) * line(N(.8), (0, 0), (.15, 1), (1, 0)), .16, .02))


def k_step():
    # Four hundredweight of plate on marble: the heel, the sole a moment after, and the leg settling into its plates.
    d = .95
    heel = lay(d, (thud(.5, U(56, 66), 1.0, .070), 0, .80), (crack(.18, U(1.0, 1.4)), 0, .46), (knock(.3, U(190, 260), .12, .7, 1500), .001, .50))
    sole = U(.055, .085)
    return room(lay(d, (heel, 0, 1), (knock(.3, U(300, 380), .09, .7, 1500, 1), sole, .30), (thud(.3, 78, .6, .04), sole, .30), (lames(.3, 3, U(420, 560)), sole + U(.05, .09), .18), (mail(.35), .05, .035)), 1.1, .14)


def k_plates():
    # He moves inside it.
    d = .8
    return lay(d, (rattle(d, int(rng.integers(3, 6)), 0, U(.25, .42), (170, 560), .85), 0, .8), (lames(.3, 4), U(.05, .2), .35), (mail(.6), .02, .10), (cloth(.6, 2), 0, .10))


def k_cape():
    return cloth(U(.75, .95), int(rng.integers(4, 6)), U(.9, 1.15))


def k_leap():
    # Knees, plates, and the cape cracking open as he leaves the floor. Off the floor at .16 s.
    d = 1.5
    return room(lay(d, (rattle(.4, 3, 0, .15, (170, 420)), 0, .45), (thud(.6, 50, 1.2, .10), .15, .9), (crack(.2, 1.2), .15, .3), (swing(1.2, .36, .16, .40, .34, 15, .12, 1.4), .02, .75), (cloth(.9, 5, 1.1), .20, .55)), 1.3, .14)


def k_land():
    # All of him, and the sword first. Struck at 0.
    d = 3.0
    y = lay(d, (thud(1.6, U(36, 40), 2.4, .23), 0, 1.35), (thud(.6, 74, 1.2, .08), .0, .6), (crack(.6, 1.5), 0, 1.15), (clang(2.4, .7, 4, 1.4, .8, .75, 1.2), .004, .80), (rattle(.8, 7, .02, .5, (150, 520), .78, .28), 0, .85), (grit(d, 34, .10, (.7, 2.6), .45), 0, .22), (cloth(.8, 3, 1.2), .08, .25))
    return room(np.tanh(y), 2.2, .24)


def k_wave():
    # The floor passes the blow on: a dull ring of dust and stone running away. Starts at 0.
    d = 1.8
    n = N(d)
    t = clock(d)
    r = moving(rng.standard_normal(n), lambda f, tt: 1 / (1 + (f / (420 * np.exp(-tt * 1.4) + 60)) ** 2) * np.exp(-tt * 2.2) * np.minimum(1, tt.clip(0) / .05))
    return lay(d, (unit(r), 0, 1), (slide(d, 1.4) * np.exp(-t * 3), .02, .16), (grit(d, 14, .1), 0, .10))


def k_hurt():
    # A good blow goes home: the shell booms, and something is let out of the helm.
    d = 1.0
    n = N(.7)
    g = helm(throat(n, line(n, (0, 74), (.3, 62), (1, 48)), line(n, (0, .7), (1, .1)))) * line(n, (0, 0), (.10, 1), (.35, .5), (1, 0))
    return room(lay(d, (knock(.7, U(135, 175), .30, .55, 1900, 3), 0, 1), (rattle(.4, 3, .03, .22, (300, 700)), 0, .38), (thud(.4, 82, .8, .05), 0, .4), (unit(g), .05, .38)), 1.2, .16)


def k_armor():
    # It glances off: no body in it.
    d = .7
    return room(lay(d, (knock(.6, U(330, 430), .20, .45, 2100, 2), 0, 1), (lames(.25, 2, 700), .03, .25)), 1.0, .14)


def k_break():
    # His footing goes: a knee, a hand, the sword's point, and the whole suit falling in on itself.
    d = 2.6
    n = N(1.5)
    g = helm(throat(n, line(n, (0, 58), (.25, 66), (1, 38)), line(n, (0, .2), (.3, .9), (1, 0)))) * line(n, (0, 0), (.15, 1), (.5, .6), (1, 0))
    y = lay(d, (knock(.9, 125, .45, .7, 1500, 4), 0, 1.1), (rattle(1.2, 9, .04, .85, (140, 620), .88, .3), 0, 1.0), (thud(.8, 46, 1.6, .14), .34, .9), (crack(.3, 1.2), .34, .4), (clang(1.8, .7, 3, 1.4, .7, .8), .52, .45), (unit(g), .12, .55), (grit(d, 10, .4), 0, .12))
    return room(np.tanh(y), 1.8, .2)


def k_breath():
    # In, a stillness, and out again. He has not needed to for four hundred years.
    d = 4.2
    n = N(d)
    e = line(n, (0, 0), (.10, .5), (.26, .75), (.34, 0), (.42, 0), (.50, 1), (.62, .7), (.92, .12), (1, 0)) ** 1.3
    o = line(n, (0, .2), (.3, .8), (.45, .6), (.6, .35), (1, 0))
    b = moving(rng.standard_normal(n), lambda f, t: sum(a / (1 + ((f - c * (1 + .35 * np.interp(t, np.arange(n) / SR, o))) / w) ** 2) for c, w, a in ((290, 90, 1), (780, 150, .5), (1450, 240, .16))))
    low = helm(throat(n, np.full(n, 41.0), o, 1.2, .2)) * line(n, (0, 0), (.44, 0), (.55, 1), (.75, .4), (1, 0))
    return lay(d, (unit(helm(unit(b) * e)), 0, 1), (unit(low), 0, .30), (lames(.5, 3, 420), 1.75, .05), (lames(.5, 3, 380), 3.3, .035))


def k_effort():
    # The weight of a great blow, let out through his teeth.
    d = .85
    n = N(d)
    g = helm(throat(n, line(n, (0, 60), (.25, 78), (1, 46)), line(n, (0, .1), (.3, 1), (1, .2)), 1.0, .9)) * line(n, (0, 0), (.16, 1), (.4, .6), (1, 0)) ** 1.2
    return unit(g)


def k_rise():
    # Two lights open behind the visor; his breath comes; then centuries of standing still let go of the plates.
    # On the moments of his clip: eyes .1, fingers close .78, a foot drawn in 1.40, he rises 1.5 to 2.0, and stands 2.45.
    d = 4.4
    n = N(2.2)
    b = helm(throat(n, line(n, (0, 34), (.5, 52), (1, 40)), line(n, (0, 0), (.55, .8), (1, .1)), 1.2, .9)) * line(n, (0, 0), (.45, 1), (.7, .6), (1, 0)) ** 1.3
    y = lay(d, (glass(1.8, D4, .5, .6, .6), .05, .16), (glass(1.6, A4, .5, .6, .6), .2, .09), (choir(3.0, (D3, A3), .55, .4, 4, .1), .1, .16), (unit(b), .25, .60),
            (lames(.35, 6, 470), .74, .34), (knock(.3, 235, .14, .7, 1500, 2), .80, .30), (hilt(), .82, .16),
            (slide(.28, .8) * line(N(.28), (0, 0), (.5, 1), (1, 0)), 1.14, .10), (knock(.3, 215, .12, .7, 1500), 1.40, .34), (thud(.5, 58, .9, .07), 1.40, .40),
            (groan(1.0, 50, 36), 1.28, .36), (rattle(1.2, 7, 0, .9, (150, 560), .98, .26), 1.45, .55), (groan(.7, 38, 58), 2.02, .26), (rattle(.6, 4, .05, .4, (170, 480), .85, .24), 2.08, .42), (thud(.7, 47, 1.2, .12), 2.44, .42),
            (cloth(1.0, 4, 1.2), 1.65, .28), (grit(d, 26, 1.3, (.4, 1.1), .5), 0, .10), (mail(1.2), 1.5, .10))
    return room(y, 2.2, .2)


def groan(d, a, b):
    """Old plate giving in small slips. The pitch never holds."""
    n = N(d)
    f = np.interp(np.linspace(0, 1, n), np.linspace(0, 1, 9), np.linspace(a, b, 9) * rng.uniform(.84, 1.18, 9))
    p = np.cumsum(f) / SR
    slip = (np.diff(np.floor(p), prepend=0) > 0) * rng.uniform(.3, 1, n)
    return ends(unit(conv(slip, plate(.5, 135, 40, .30, 900), n)) * line(n, (0, 0), (.2, 1), (.7, .8), (1, 0)), .02, .1)


def k_kneel():
    # One knee on the marble, and the suit comes down after it. Knee at .30 s.
    d = 1.9
    n = N(1.3)
    g = helm(throat(n, line(n, (0, 64), (1, 36)), line(n, (0, .8), (1, 0)))) * line(n, (0, 0), (.12, 1), (.5, .5), (1, 0))
    return room(lay(d, (rattle(1.1, 7, 0, .7, (150, 560), .92, .28), .05, .7), (thud(.9, 44, 1.6, .15), .30, 1.0), (crack(.3, 1.2), .30, .65), (knock(.7, 135, .35, .8, 1400, 3), .30, .95), (unit(g), 0, .40), (cloth(.9, 3, 1.2), .15, .22)), 1.7, .2)


def k_crawl():
    # A line of light creeping out of the stone along his ribs: fine cracks, closer and closer. 1.05 s to the burst.
    d = 1.15
    n = N(d)
    y = np.zeros(n)
    for k in range(120):
        at = 1.05 * (1 - (1 - (k + U(0, 1)) / 120) ** 1.9)
        f = U(1100, 3000) * (.7 + .5 * at)
        y += lay(d, (unit(ringing(.06, f * np.array([1, 1.6, 2.3]), np.array([.03, .02, .012]), np.array([1, .5, .2]))), at, (.08 + .5 * (at / 1.05) ** 2) * U(.3, 1)))
    s = unit(spirit(n, 1.2, 3)) * line(n, (0, 0), (.9, 1), (.93, 0), (1, 0)) ** 2
    return y * .75 + s * .20 + glass(d, D4, .9, .06) * .10 + glass(d, D4 * 1.06, .9, .06) * .06


def k_ignite():
    # The stone bursts, and every fire in the hall leaps up. Burst at .02 s.
    d = 5.2
    y = lay(d, (thud(2.2, 33, 3.2, .42, .5), .02, 1.7), (thud(.8, 66, 1.6, .10), .02, .7), (crack(.7, 1.5), .02, .7), (shards(2.4, 90, .16), .02, .42), (flare(4.4, .16, .08, 1.1, .8, 1.2), .02, 1.05), (choir(4.6, (D3, A3, D4), .10, .75, 5, .8), .06, .62), (bell(4.8), .02, .34), (grit(d, 26, .2, (.5, 1.6), .5), 0, .10))
    return room(np.tanh(y * .8), 2.6, .22)


def k_crescent():
    # Fire thrown off the edge, going away from him. Loosed at .06 s.
    d = 1.6
    n = N(d)
    y = moving(rng.standard_normal(n), lambda f, t: (f / 300) ** .8 / (1 + (f / (260 + 620 * np.exp(-np.maximum(t - .06, 0) * 2.2))) ** 2.2) * np.where(t < .06, np.clip(t / .06, 0, 1), np.exp(-(t - .06) * 2.1)))
    return lay(d, (unit(y), 0, .9), (flare(1.2, .07, .04, .20, .6, .9), 0, .6), (glass(1.3, A4 * .5, .06, .85), .02, .16), (glass(1.2, D5, .05, .85), .04, .09))


def k_form():
    # A dead man's sword gathering overhead: bowed glass, out of nothing. Whole at 1.0 s, and hangs.
    d = 1.7
    f = [D4, A4, D5][int(rng.integers(0, 3))]
    y = lay(d, (unit(spirit(N(1.5), .5, 4)) * line(N(1.5), (0, 0), (.65, 1), (1, 0)) ** 1.3, 0, .80), (shards(1.0, 60, .30, 1100, 3000), .15, .16))
    # Every partial of the glass comes in on its own, some a hair sharp of the last.
    for k, (h, g) in enumerate(((1, .22), (1.5, .16), (2, .12), (2.68, .10), (3.4, .07), (4.1, .05))):
        y += lay(d, (glass(U(1.0, 1.4), f * h * U(.995, 1.006), U(.4, .7), .4, 1.6), .05 + .07 * k, g))
    return y


def k_fall():
    # It comes down through the air and stands in the floor. Falls for .16 s, struck at .16 s.
    d = 2.2
    y = lay(d, (swing(.4, .17, .13, .03, .10, 21, .5, .5), 0, .55), (thud(.8, 51, 1.8, .10), .16, .75), (crack(.35, 1.0), .16, .65), (shards(1.4, 40, .09, 1200, 3300), .162, .40), (glass(1.7, A4, .02, .95), .16, .20), (glass(1.7, D5, .02, .95), .16, .16), (flare(.9, .05, .03, .22, .5, .4), .14, .45), (grit(d, 9, .22), 0, .10))
    return room(np.tanh(y), 1.7, .18)


def k_mark():
    # The floor takes light where something is about to happen.
    d = 1.1
    return lay(d, (flare(1.0, .10, .06, .26, .8, .5), 0, .85), (glass(.9, D4, .12, .8), .03, .16))


def k_ring():
    # A wall of fire leaves him and rolls out over the floor. Peak at .25 s.
    d = 2.6
    n = N(d)
    t = clock(d)
    e = bump(t, .25, .14, .85)
    return room(lay(d, (flame(n, low=1.3) * e, 0, 1), (unit(spirit(n, .5, 3)) * e ** 1.4, 0, .42), (thud(1.0, 41, 1.8, .18), .10, .8), (swing(1.6, .30, .2, .5, .3, 14, .2, 1), 0, .3)), 1.8, .15)


def k_crown():
    # The Final Coronation: he lifts the sword before his face and the dead begin to sing. Grows for 1.7 s, holds 3.8.
    d = 6.4
    n = N(d)
    e = line(n, (0, 0), (.26, .8), (.55, .9), (.84, 1), (.90, .3), (1, 0))
    return room(lay(d, (choir(6.2, (D3, A3, D4), .28, .14, 6, .6), 0, .75), (flame(n, low=1.1) * e, 0, .42), (bell(5.5), .02, .42), (unit(spirit(n, 1.0, 2)) * e, 0, .22)), 2.6, .2)


def k_salute():
    # The hilt to his brow; somewhere behind you a horn answers that nobody living blows.
    d = 3.0
    h = horn(2.3, ((D3, 1), (A3, .5)), 1.5, .7, .1, 520)
    far = conv(h, band(rng.standard_normal(N(1.6)) * np.exp(-clock(1.6) * 3.2), 150, 1100, 1), N(d))
    return lay(d, (clang(1.6, .5, 1, .8, .6, 1.3), 0, .28), (hilt(), 0, .22), (unit(far), .15, .85), (choir(2.4, (D3, A3), .4, .5, 4, .2), .3, .22))


def k_ranks():
    # A line of dead men passes at a run: feet that make no weight, steel that does not ring. Passes at .75 s.
    d = 1.9
    n = N(d)
    t = clock(d)
    e = bump(t, .75, .38, .42)
    feet = np.zeros(n)
    at = .1
    while at < 1.5:
        feet += lay(d, (knock(.18, U(260, 420), .06, .8, 900, 1), at, U(.4, 1)), (thud(.2, 92, .5, .025), at, .5))
        at += U(.07, .12)
    return lay(d, (feet * e, 0, .5), (flame(n) * e, 0, .55), (unit(spirit(n, .6, 5)) * e ** 1.5, 0, .55), (swing(d, .75, .34, .36, .4, 15, .2, 1.0), 0, .5))


def k_shade():
    # He is not where he was: what is left of him goes up like paper. Gone at .10 s.
    d = .95
    return lay(d, (flare(.9, .11, .05, .19, .5, .7), 0, .8), (swing(.6, .13, .08, .14, .26, 19, .25, 1), 0, .6), (glass(.7, A4, .1, .8), .05, .10), (cloth(.5, 3), .02, .22))


def k_shatter():
    # The floor breaks along a line, flag after flag thrown up out of its bed. Begins at 0.
    d = 2.6
    parts = [(thud(1.4, 40, 2.0, .22), 0, 1.0)]
    for k in range(7):
        a = .05 + .085 * k + U(-.02, .02)
        parts += [(crack(.4, U(.9, 1.4)), a, U(.65, 1.05) * .93 ** k), (thud(.5, U(50, 68), 1.2, .08), a, .40), (slide(.35, 1.3) * line(N(.35), (0, 0), (.15, 1), (1, 0)), a, .28)]
    y = lay(d, *parts, (grit(d, 42, .2, (.7, 2.6), .45), 0, .24), (flare(1.6, .25, .2, .5, .3, .4), 0, .30))
    return room(np.tanh(y * .9), 1.9, .2)


def k_slab():
    # One flag swings up out of the floor. Out at .10 s.
    d = 1.5
    y = lay(d, (slide(.22, 1.4) * line(N(.22), (0, 0), (.6, 1), (1, 0)), 0, .5), (crack(.4, U(1.0, 1.4)), .08, 1.1), (thud(.9, U(46, 54), 1.6, .12), .08, .85), (flare(.8, .12, .06, .20, .3, .3), 0, .34), (grit(d, 16, .16, (.7, 2.2), .25), 0, .24))
    return room(np.tanh(y), 1.5, .17)


def k_settle():
    # And falls back into its bed.
    d = 1.4
    return room(lay(d, (slide(.4, 1.6) * line(N(.4), (0, 0), (.7, 1), (1, 0)), 0, .32), (thud(.8, U(46, 54), 1.0, .10), .34, .85), (crack(.3, 1.6), .34, .75), (thud(.4, 60, .6, .05), .47, .4), (grit(d, 10, .4, (.7, 1.8), .2), 0, .2)), 1.4, .15)


def k_warn(length):
    # A blow that no guard will stop. The horn ends the moment before it falls.
    def make():
        d = length + .25
        n = N(d)
        up = unit(tone(rng.standard_normal(n), lambda f: np.exp(-(np.log(np.maximum(f, 1) / 620) / .5) ** 2))) * np.clip(clock(d) / length, 0, 1) ** 3 * np.clip((length + .04 - clock(d)) / .04, 0, 1)
        return lay(d, (horn(d, ((D2, 1), (A2, .75), (D3 * 1.0595, .32)), length, .045, .55, 1050, .85), 0, 1), (up, 0, .12), (blade(d, 1.4, .7, 1.4) * np.clip(clock(d) / length, 0, 1) ** 2 * np.clip((length + .1 - clock(d)) / .1, 0, 1), 0, .018))
    return make


def k_bell():
    return room(bell(6.5), 3.0, .16)


def k_death():
    # The fire goes out of him; the suit has nothing to stand on; the sword last of all. Then his bell, once.
    # On the moments of his clip: he sways on one knee, the point of the sword finds the floor 1.15, he goes down 1.45 to 2.1, both
    # knees 2.10 and 2.20, the fire is out 2.45, and the helm sinks until 3.1.
    d = 7.4
    n = N(2.6)
    out = helm(throat(n, line(n, (0, 60), (.3, 50), (1, 26)), line(n, (0, .9), (.5, .4), (1, 0)), 1.2, 1.0)) * line(n, (0, 0), (.06, 1), (.4, .55), (1, 0)) ** 1.2
    f = flame(N(3.2)) * line(N(3.2), (0, .9), (.3, .5), (.6, .15), (1, 0)) + .6 * unit(spirit(N(3.2), .8, 2)) * line(N(3.2), (0, .6), (.35, .8), (1, 0))
    last = flare(1.1, .30, .22, .16, .9, .7)
    y = lay(d, (unit(out), .05, .75), (f, 0, .5), (rattle(.8, 5, 0, .35, (140, 520), .8, .3), 0, .60), (thud(.6, 58, 1.0, .08), .02, .35),
            (clang(.9, .4, 2, 2.0, .8, .7), 1.15, .22), (slide(.2, .7) * line(N(.2), (0, 1), (1, 0)), 1.16, .08),
            (groan(.75, 56, 30), 1.38, .36), (cloth(.9, 3, 1.2), 1.5, .24), (rattle(.6, 4, 0, .4, (170, 560), 1.05), 1.5, .34),
            (thud(1.5, 36, 2.0, .24), 2.10, 1.35), (crack(.4, 1.5), 2.10, .55), (knock(.9, 118, .45, 1.2, 1100, 3), 2.10, .8), (thud(.7, 47, 1.3, .12), 2.20, .70), (rattle(1.8, 13, 0, 1.1, (130, 640), .9, .32), 2.11, .95), (clang(2.4, .8, 5, 1.1, .8, 1.0), 2.24, .42), (cloth(1.3, 3, 1.3), 2.08, .3),
            (last, 2.16, .42), (groan(.8, 34, 24), 2.62, .12), (lames(.5, 4, 360), 2.95, .10), (bell(3.9, D2, 1.15), 3.35, .62), (grit(d, 18, 2.2, (.5, 1.6), .4), 0, .1))
    return room(np.tanh(y * .9), 2.8, .24)


def l_fire():
    # Along the blade for as long as he is unbound. Turned up by the speed of the steel.
    n = N(7)
    y = flame(n, True) * .9 + .62 * unit(spirit(n, .9, 1.4, True))
    return y


def l_drag():
    # The point of the sword on the flags behind him, as he walks. Loudness and pitch follow its speed.
    n = N(5)
    k = np.zeros(n)
    hits = np.sort(rng.integers(0, n, int(5 * 240)))
    k[hits] = rng.exponential(1, len(hits))
    ir = blade(.8, 3.0, .8, .5, .8)

    def around(a, b):
        m = n
        A = np.fft.rfft(a, m)
        z = np.zeros(m)
        np.add.at(z, np.arange(len(b)) % m, b)
        return np.fft.irfft(A * np.fft.rfft(z), m)
    steel = around(k, ir)
    stone = around(k, ringing(.06, np.array([U(420, 1900) for _ in range(20)]), np.full(20, .035), np.ones(20)))
    slow = np.clip(1 + .35 * wander(n, 6, True), .2, 2)
    y = (unit(steel) * .8 + unit(stone) * .35) * slow + .22 * unit(air(n, 220, 1500, 1, True) * slow)
    for _ in range(6):
        j = int(rng.integers(0, n))
        np.add.at(y, (np.arange(N(.4)) + j) % n, clang(.4, .5, 2, 3.0, .8, .5) * U(.25, .5))
    return y


CUES = dict(
    KingSwing=(4, k_swing), KingCleave=(3, k_cleave), KingThrust=(3, k_thrust), KingStone=(3, k_stone), KingTouch=(4, k_touch), KingPlant=(3, k_plant), KingDraw=(3, k_draw),
    KingGuard=(3, k_guard), KingAnswer=(3, k_answer), KingCatch=(3, k_catch),
    KingStep=(5, k_step), KingPlates=(5, k_plates), KingCape=(4, k_cape), KingLeap=(3, k_leap), KingLand=(3, k_land), KingWave=(3, k_wave),
    KingHurt=(4, k_hurt), KingArmor=(4, k_armor), KingBreak=(3, k_break), KingBreath=(4, k_breath), KingEffort=(4, k_effort),
    KingRise=(2, k_rise), KingKneel=(2, k_kneel), KingCrawl=(2, k_crawl), KingIgnite=(2, k_ignite),
    KingCrescent=(3, k_crescent), KingForm=(4, k_form), KingFall=(4, k_fall), KingMark=(3, k_mark), KingRing=(3, k_ring), KingCrown=(2, k_crown), KingSalute=(2, k_salute), KingRanks=(3, k_ranks),
    KingShade=(4, k_shade), KingShatter=(2, k_shatter), KingSlab=(4, k_slab), KingSettle=(4, k_settle),
    KingWarnShort=(2, k_warn(.95)), KingWarnMid=(2, k_warn(1.3)), KingWarnLong=(2, k_warn(1.75)), KingBell=(1, k_bell), KingDeath=(2, k_death))
LOOPS = dict(KingFire=l_fire, KingDrag=l_drag)


# What has to be heard through a choir and an organ is pressed closer together first, as tape would do it: this many dB into the curve.
# The game brings every take up to the same peak, so this is what decides how loud it is there.
PRESS = dict(KingWarnShort=8, KingWarnMid=8, KingWarnLong=8, KingCleave=8, KingThrust=7, KingSwing=5, KingPlates=6, KingArmor=6, KingStep=7, KingCrown=4, KingSlab=4, KingFall=4)


def press(y, db):
    if not db:
        return y
    g = 10 ** (db / 20)
    # What it adds on top is taken off again: it is to be fuller, not brighter.
    z = np.tanh(y / np.abs(y).max() * g)
    return tone(z, lambda f: 1 / np.sqrt(1 + (f / 5200) ** 2))


def finish(y, wrap=False):
    # Dark on purpose: a gentle fall from 3 kHz on, and a floor under it.
    y = tone(y - y.mean(), lambda f: 1 / np.sqrt(1 + (f / 3600) ** 2) / np.sqrt(1 + (f / 7000) ** 4) / np.sqrt(1 + (30 / np.maximum(f, .5)) ** 4), wrap)
    return y / np.abs(y).max() * .86


def tell(name, y):
    s = np.abs(np.fft.rfft(y)) ** 2
    f = np.fft.rfftfreq(len(y), 1 / SR)
    above = [10 * np.log10(s[f > e].sum() / s.sum() + 1e-12) for e in (100, 400, 1000, 2000, 4000)]
    w = N(.1)
    loud = 10 * np.log10(np.convolve(y ** 2, np.ones(w) / w, 'valid').max() + 1e-12) if len(y) > w else 0
    print(f'{name:18s} {len(y) / SR:4.2f} s  loudest .1 s {loud:5.1f} dB  centre {(s * f).sum() / s.sum():5.0f} Hz  above 100/400/1k/2k/4k: ' + ' '.join(f'{v:4.0f}' for v in above))
    return 10 ** (above[4] / 10)


def save(y, path):
    with wave.open(str(path), 'wb') as w:
        w.setparams((1, 2, SR, 0, 'NONE', 'not compressed'))
        w.writeframes((np.clip(y, -1, 1) * 32767).astype('<i2').tobytes())


if __name__ == '__main__':
    args = sys.argv[1:]
    opt = {args[i]: args[i + 1] for i in range(len(args) - 1) if args[i].startswith('-')}
    root = Path(args[0]) if args and not args[0].startswith('-') else Path(__file__).resolve().parents[2]
    only = set(opt['-only'].split(',')) if '-only' in opt else None
    if '-part' in opt:   # -part 2/6: every sixth cue, from the second
        a, b = map(int, opt['-part'].split('/'))
        only = set((list(CUES) + list(LOOPS))[a - 1::b])
    takes, loops = root / 'Assets/Resources/Resonance/Kista', root / 'Assets/Resources/Kista/Sovereign/Sound'
    takes.mkdir(parents=True, exist_ok=True)
    loops.mkdir(parents=True, exist_ok=True)
    for name, (count, make) in CUES.items():
        if only and name not in only:
            continue
        for i in range(count):
            rng = np.random.default_rng(zlib.crc32(name.encode()) + i)
            y = finish(press(ends(make(), .0008, .04), PRESS.get(name, 0)))
            high = tell(f'{name}_{i}', y)
            if high > .03:
                print(f'   TOO BRIGHT: {high:.1%} above 4 kHz')
            save(y, takes / f'{name}_{i}.wav')
    for name, make in LOOPS.items():
        if only and name not in only:
            continue
        rng = np.random.default_rng(zlib.crc32(name.encode()))
        y = finish(make(), True)
        seam = abs(y[0] - y[-1]) / (np.abs(np.diff(y)).max() + 1e-9)
        tell(name, y)
        assert seam <= 1, f'{name}: a click at the seam ({seam:.2f})'
        save(y, loops / f'{name}.wav')
