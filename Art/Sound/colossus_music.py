"""Music for the Iron Colossus (2026-12-22), made from nothing but arithmetic. Three loops, each drawn on a circle so it has
no seam, all in C and all counted by his own engine: it turns over once a second in the first half and four times a second in
the second, and so does the music.
  Shift      60 beats a minute, 16 bars. A chain gang of a tune: a great drum, a struck rail, low brass that climbs and sinks.
  Overdrive 120 beats a minute, 24 bars. The same tune twice as fast over a driven low string figure.
  Last      the same 24 bars: choir, a second drum and high horns, laid over Overdrive as he nears his end.
Kept dark: each loop must have under 1 % of its energy above 2 kHz.   python -I music.py <folder>"""
import sys, wave
import numpy as np
R = 48000
rng = np.random.default_rng(3)
note = lambda m: 440 * 2 ** ((m - 69) / 12)
clock = lambda d: np.arange(int(R * d)) / R

def low(x, f, order=2):
    w = np.fft.rfftfreq(len(x), 1 / R); return np.fft.irfft(np.fft.rfft(x) / np.sqrt(1 + (w / f) ** (2 * order)), len(x))
def band(x, f, q):
    w = np.fft.rfftfreq(len(x), 1 / R) + 1e-6; return np.fft.irfft(np.fft.rfft(x) / (1 + 1j * q * (w / f - f / w)), len(x))
class Loop:
    def __init__(s, d): s.n = int(d * R); s.x = np.zeros((2, s.n))
    def add(s, y, at, pan=0., gain=1.):
        i = (np.arange(len(y)) + int(round(at * R))) % s.n; a = (pan + 1) * np.pi / 4
        np.add.at(s.x[0], i, y * gain * np.cos(a)); np.add.at(s.x[1], i, y * gain * np.sin(a))
def room(x, seconds, amount, seed):
    t = np.arange(len(x)) / R; g = np.random.default_rng(seed).standard_normal(len(x)) * np.exp(-t * 6.9 / seconds) * (1 - np.exp(-t * 50))
    g = low(g, 1000); g -= g.mean(); g /= np.sqrt((g ** 2).sum()); far = np.fft.irfft(np.fft.rfft(x) * np.fft.rfft(g), len(x)); return x + amount * far * x.std() / far.std()

# ---- Instruments
def drum(f, d, skin=1.):
    t = clock(d); p = 2 * np.pi * (f * t + f * .045 * (1 - np.exp(-t / .04)))
    y = np.sin(p) * np.exp(-t / (d * .22)) + .4 * np.sin(1.59 * p) * np.exp(-t / (d * .08)) + low(rng.standard_normal(len(t)), 380) * np.exp(-t / .045) * 3 * skin
    y *= 1 - np.exp(-t * 500); y[-1500:] *= np.linspace(1, 0, 1500); return np.tanh(1.2 * y) * .8
def rail(f, d):
    """A length of rail struck with a sledge, across the hall: dull, and gone quickly."""
    t = clock(d); y = np.zeros(len(t))
    for k, r in enumerate((1, 2.41, 3.9, 5.3)): y += np.sin(2 * np.pi * f * r * t + k) * np.exp(-t * (5 + 6 * k)) / (1 + 1.3 * k)
    y += low(rng.standard_normal(len(t)), 900) * np.exp(-t * 60) * 1.2
    return low(y * (1 - np.exp(-t * 900)), 1500) * .6
def brass(m, d, push=1., players=3):
    """Low horns: the harder they are blown the more of the upper partials there are, so each note opens and closes."""
    t = clock(d + .25); f = note(m); y = np.zeros(len(t))
    e = np.clip(t / .09, 0, 1) ** 1.3 * (.78 + .22 * np.exp(-t * 3)) * np.clip((d + .25 - t) / .3, 0, 1) ** 1.4
    for v in range(players):
        q = 2 * np.pi * f * 2 ** (rng.uniform(-7, 7) / 1200) * (t - .0012 / (2 * np.pi * 4.6) * np.cos(2 * np.pi * 4.6 * t + rng.uniform(0, 6))) + rng.uniform(0, 6)
        for h in range(1, max(2, int(1700 / f)) + 1): y += np.sin(q * h) / h ** .7 * np.exp(-(h - 1) * f / (330 + 620 * push * e))
    return y * e / players
def string(m, d, bite=1.):
    """Basses and cellos digging in at the heel of the bow."""
    t = clock(d + .08); f = note(m); y = np.zeros(len(t))
    for v in range(4):
        q = 2 * np.pi * f * 2 ** (rng.uniform(-9, 9) / 1200) * t + rng.uniform(0, 6)
        for h in range(1, int(1500 / f) + 1): y += np.sin(q * h + h) / h ** 1.1
    y = low(y / 4, 760) * (np.exp(-t * 5) * .8 + .2) + low(rng.standard_normal(len(t)), 700) * np.exp(-t * 45) * .5 * bite
    return y * np.clip(t / .012, 0, 1) * np.clip((d + .08 - t) / .08, 0, 1)
def choir(m, d, voices=5):
    t = clock(d + .8); f = note(m); y = np.zeros(len(t)); L = d + .8
    for v in range(voices):
        r = rng.uniform(4.3, 5.4); q = 2 * np.pi * f * 2 ** (rng.uniform(-11, 11) / 1200) * (t - rng.uniform(.002, .005) / (2 * np.pi * r) * np.cos(2 * np.pi * r * t + rng.uniform(0, 6))) + rng.uniform(0, 6)
        for h in range(1, int(2000 / f) + 1): y += np.sin(q * h) / h
    y += low(rng.standard_normal(len(t)), 800) * .25; y = band(y, 420, 4) + .5 * band(y, 760, 6)
    return y / voices * np.clip(t / .5, 0, 1) ** 1.4 * np.clip((L - t) / .9, 0, 1) ** 1.3
def drone(loop, m, cut, gain, seed):
    r = np.random.default_rng(seed); t = np.arange(loop.n) / R; y = np.zeros(loop.n); d = loop.n / R
    for v in range(4):
        f = round(note(m) * 2 ** (r.uniform(-8, 8) / 1200) * d) / d; ph = r.uniform(0, 6)
        for h in range(1, 16): y += np.sin(2 * np.pi * f * h * t + ph * h) / h ** 1.2
    y = low(y / 4, cut); loop.x[0] += y * gain; loop.x[1] += np.roll(y, 400) * gain

def finish(loop, path, peak, cut, wet):
    y = np.stack([low(room(c, 2.8, wet, 5 + k), cut, 2) for k, c in enumerate(loop.x)], 1); y -= y.mean(0); y = np.tanh(y / np.abs(y).max() * 1.15); y *= peak / np.abs(y).max()
    with wave.open(path, 'wb') as w: w.setnchannels(2); w.setsampwidth(2); w.setframerate(R); w.writeframes((y * 32767).astype('<i2').tobytes())
    s = np.abs(np.fft.rfft(y.mean(1))) ** 2; f = np.fft.rfftfreq(len(y), 1 / R); over = lambda e: 10 * np.log10(s[f > e].sum() / s.sum())
    step = np.abs(y[0] - y[-1]).max() / np.abs(np.diff(y, axis=0)).max(); bars = np.sqrt((y.reshape(int(len(y) / R / 4), -1) ** 2).mean(1))
    print(path.replace('\\', '/').split('/')[-1], f'{len(y) / R:.0f} s, rms {np.sqrt((y ** 2).mean()):.3f}, seam {step:.2f},', ' '.join(f'>{e}:{over(e):.0f}dB' for e in (100, 200, 500, 1000, 2000, 4000)), 'level by 4 s:', ' '.join(f'{b:.2f}' for b in bars))
    assert step < 1 and over(2000) < -20, path

# The tune, in scale steps a miner could sing: C Eb F, G down to Eb, the flat second leaning on C at the end of each line.
# (beat within a four-bar line, length, note)
LINES = [[(0, 3, 36), (3, 1, 39), (4, 3, 41), (7, 1, 39), (8, 2, 43), (10, 2, 41), (12, 4, 39)],
         [(0, 3, 36), (3, 1, 39), (4, 3, 41), (7, 1, 43), (8, 3, 44), (11, 1, 43), (12, 2, 41), (14, 2, 37)],
         [(0, 3, 48), (3, 1, 46), (4, 3, 44), (7, 1, 43), (8, 2, 41), (10, 2, 44), (12, 4, 43)],
         [(0, 2, 44), (2, 2, 43), (4, 2, 41), (6, 2, 39), (8, 4, 37), (12, 4, 36)]]
ROOTS = [[36, 36, 32, 34], [36, 36, 29, 37], [32, 29, 29, 31], [32, 29, 25, 24]]   # the bass of each bar

def shift(out):
    l = Loop(64); drone(l, 24, 210, .12, 1)
    for bar in range(16):
        b = bar * 4.; root = ROOTS[bar // 4][bar % 4]
        l.add(drum(41, 2.8), b, 0, 1.15); l.add(drum(41, 2.2, .7), b + 2, 0, .70)
        if bar % 2: l.add(drum(55, 1.2, .8), b + 3.5, -.35, .42)
        if bar % 4 == 3: [l.add(drum(60 - 5 * k, 1.1, .9), b + 2.5 + .5 * k, -.4 + .4 * k, .45) for k in range(3)]
        l.add(rail(note(55), 1.4), b + 1, .45, .34); l.add(rail(note(55), 1.4), b + 3, .45, .42)
        l.add(brass(root - 12 if root > 30 else root, 3.0, .35), b, -.2, .30)
        for k in range(4): l.add(string(root, .8, .7), b + k, .15, .30 if bar >= 4 else .14)
    for i, line in enumerate(LINES):
        for at, d, m in line:
            l.add(brass(m + 12 if i == 1 else m, d * .95, .5 + .15 * i), i * 16 + at, .2, .50)
            if i >= 2: l.add(brass(m + 12, d * .95, .55), i * 16 + at, -.35, .30)
    for i, (m, k) in enumerate(((48, 8), (51, 8), (49, 12), (55, 12))): l.add(choir(m, 4), k * 4., (-.4, .4)[i % 2], .30)
    finish(l, out + '/Shift.wav', .85, 1400, .30)

FORM = [0, 1, 2, 0, 1, 3]                       # six lines of four bars at double speed
def overdrive(out):
    l = Loop(48); q = .5; drone(l, 24, 260, .09, 2)
    figure = (0, 0, 12, 0, 0, 10, 0, 7)          # driven eighths, one to each of his strokes
    for bar in range(24):
        b = bar * 2.; line = FORM[bar // 4]; root = ROOTS[line][bar % 4]; root += 12 if root < 28 else 0
        for at, f, g in ((0, 42, 1.15), (.75, 50, .55), (1, 44, .80), (1.75, 56, .50)): l.add(drum(f, 1.5 if f < 46 else .8, 1.1), b + at, {42: 0, 44: 0, 50: -.4, 56: .4}[f], g)
        l.add(rail(note(55), .9), b + .5, .4, .40); l.add(rail(note(55), .9), b + 1.5, .4, .50)
        for k in range(8): l.add(string(root + figure[k], .23, 1.2), b + k * .25, -.15, .62 if k % 4 == 0 else .46)
        if bar % 4 == 3: [l.add(drum(64 - 5 * k, .7, 1.2), b + 1 + .25 * k, -.6 + .4 * k, .46 + .06 * k) for k in range(4)]
        l.add(brass(root, 1.8, .6), b, .2, .34)
    for i, k in enumerate(FORM):
        for at, d, m in LINES[k]:
            up = 12 if i in (1, 3, 4) else 0
            l.add(brass(m + up, d * q * .93, .95), i * 8 + at * q, .15, .60); l.add(brass(m + 12 - up, d * q * .93, .8), i * 8 + at * q, -.4, .36)
    finish(l, out + '/Overdrive.wav', .85, 1600, .20)

def last(out):
    l = Loop(48); q = .5
    for bar in range(24):
        b = bar * 2.
        for k in range(8):
            if k % 2 or k == 4: l.add(drum(66 + 6 * (k % 3), .55, 1.3), b + k * .25, (-.7, .7)[k % 2], .40)
        l.add(drum(37, 2.4, 1.2), b, 0, .9)
    for i, k in enumerate(FORM):
        for bar in range(4):
            root = ROOTS[k][bar]; root += 12 if root < 28 else 0
            third = {36: 51, 32: 51, 34: 53, 29: 53, 37: 53, 31: 50, 25: 53, 24: 51}[ROOTS[k][bar]]
            for m, pan, g in ((root + 12, -.5, .62), (third, .5, .55), (root + 19, -.1, .50)): l.add(choir(m, 2), i * 8 + bar * 2 - .1, pan, g)
        for at, d, m in LINES[k]: l.add(brass(m + 24 if m < 42 else m + 12, d * q * .93, 1.0, 4), i * 8 + at * q, .45, .34)
    finish(l, out + '/Last.wav', .80, 1700, .30)

for part in (sys.argv[2:] or ('shift', 'overdrive', 'last')): rng = np.random.default_rng(len(part)); globals()[part](sys.argv[1])
