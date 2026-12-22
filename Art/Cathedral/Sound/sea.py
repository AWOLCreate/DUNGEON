# What the Drowned Cathedral sounds like, from arithmetic alone: water, shell, bronze, stone, glass and drowned throats. 48 kHz, one channel.
# cues.py uses these to make every effect; music.py the loops.
import numpy as np, wave, os
from scipy import signal
SR = 48000
rng = np.random.default_rng(1)
def seed(k): global rng; rng = np.random.default_rng(k)
R = lambda a, b: float(rng.uniform(a, b))
def T(d): return np.arange(int(round(SR * d))) / SR
def white(n): return rng.standard_normal(n)
def _sos(kind, f, order=2, q=None):
    f = np.clip(np.asarray(f, float), 12, SR * .47)
    return signal.butter(order, f, kind, fs=SR, output='sos')
def lp(x, f, o=2): return signal.sosfilt(_sos('low', f, o), x)
def hp(x, f, o=2): return signal.sosfilt(_sos('high', f, o), x)
def bp(x, f, q=2.): b, a = signal.iirpeak(min(f, SR * .45), q, fs=SR); return signal.lfilter(b, a, x)
def env(t, at=0., decay=.2, rise=.002): u = np.maximum(0, t - at); return (1 - np.exp(-u / max(rise, 1e-5))) * np.exp(-u / decay) * (t >= at)
def bow(t, a, b, c, d):
    # Rises from a to b, holds to c, is gone by d (seconds); smooth.
    s = lambda x: x * x * (3 - 2 * x); return s(np.clip((t - a) / max(b - a, 1e-4), 0, 1)) * s(np.clip((d - t) / max(d - c, 1e-4), 0, 1))
def line(t, *k): return np.interp(t, [a for a, _ in k], [b for _, b in k])
def osc(f, t, ph=0.): return np.sin(2 * np.pi * np.cumsum(np.broadcast_to(f, t.shape)) / SR + ph)
def at(x, s, n):
    # A sound laid into a longer silence, s seconds in.
    y = np.zeros(n); i = int(round(s * SR)); k = min(len(x), n - i)
    if k > 0 and i >= 0: y[i:i + k] = x[:k]
    return y
def mix(n, *parts):
    y = np.zeros(n)
    for x, s, g in parts: y += at(x, s, n) * g
    return y
def shaped(t, f, width=.6, amount=1.):
    # Noise whose middle wanders: f in Hz along t, width in octaves. Drawn window by window.
    n = len(t); N = 1024; H = 256; pad = np.zeros(N); x = np.concatenate([pad, white(n), pad]); w = np.hanning(N); fr = np.fft.rfftfreq(N, 1 / SR) + 1e-6; y = np.zeros(len(x)); f = np.broadcast_to(np.asarray(f, float), (n,)); width = np.broadcast_to(np.asarray(width, float), (n,)); m = np.arange(0, len(x) - N, H); seg = np.lib.stride_tricks.sliding_window_view(x, N)[m] * w; c = np.clip(m + N // 2 - N, 0, n - 1); F = np.log2(fr)[None] - np.log2(np.maximum(f[c], 20))[:, None]; G = np.exp(-.5 * (F / width[c][:, None]) ** 2); s = np.fft.irfft(np.fft.rfft(seg, axis=1) * G, N, axis=1) * w
    for i, k in enumerate(m): y[k:k + N] += s[i]
    y = y[N:N + n]; return y / (y.std() + 1e-9) * .25 * amount


# ---- Water -----------------------------------------------------------------------------------------------------------------------
def bubble(f, d=.05, rise=1.2): t = T(d); return np.sin(2 * np.pi * np.cumsum(f * (1 + rise * (t / d) ** 1.5)) / SR) * np.exp(-t / (d * .28)) * np.minimum(1, t / .0012)
def bubbles(t, rate, lo=300, hi=1800, when=None, size=1.):
    # Rate bubbles a second; when: how likely along t. Small ones ring high and briefly, large ones low and long.
    n = len(t); y = np.zeros(n); k = rng.poisson(rate * t[-1]); p = np.ones(200) if when is None else np.maximum(when[np.linspace(0, n - 1, 200).astype(int)], 0); p = p / max(p.sum(), 1e-9)
    for i in rng.choice(200, k, p=p): s = (i + rng.random()) / 200 * t[-1]; f = float(np.exp(rng.uniform(np.log(lo), np.log(hi)))); y += at(bubble(f, min(.16, 30 / f), R(.3, 1.6)), s, n) * R(.2, 1) * (lo / f) ** .35 * size
    return y
def water(t, e, bright=1., deep=1.):
    # Moving water: a low roll, a wash, and spray on top; e: how much of it along t.
    return shaped(t, 110 + 60 * e, .8) * e * 1.2 * deep + shaped(t, 520 * (.6 + .8 * e), 1.0) * e + hp(white(len(t)), 2600) * .055 * bright * e ** 1.6 + bubbles(t, 46, 240, 1500, e) * .16
def splash(d=.9, big=1., bright=1.):
    t = T(d); e = env(t, 0, .10 + .12 * big, .003); return shaped(t, line(t, (0, 1500), (.08, 900), (d, 380)), 1.1) * e * 1.5 * bright + lp(white(len(t)), 160) * env(t, 0, .07 * big, .002) * 1.3 * big + bubbles(t, 90, 380, 2600, env(t, .04, .22)) * .35 + hp(white(len(t)), 3400) * env(t, .03, .16, .02) * .16 * bright
def drops(t, n=8, lo=900, hi=2800): y = np.zeros(len(t)); [y.__iadd__(at(bubble(R(lo, hi), R(.03, .07), R(.4, 1.4)), R(0, t[-1] * .95), len(t)) * R(.15, .8)) for _ in range(n)]; return y


# ---- Things that ring --------------------------------------------------------------------------------------------------------------
def struck(t, f, ratios, decays, amps=None, hard=.4, jitter=.004):
    y = np.zeros(len(t))
    for i, (r, d) in enumerate(zip(ratios, decays)):
        a = (amps[i] if amps is not None else 1 / (1 + i) ** .7); g = f * r * (1 + R(-jitter, jitter))
        if g < SR * .45: y += a * np.sin(2 * np.pi * g * t + R(0, 6.28)) * np.exp(-t / d)
    return y * np.minimum(1, t / .0008) + hard * hp(white(len(t)), min(f * 3, 9000)) * env(t, 0, .006, .0004)
BELL = (.5, 1, 1.183, 1.506, 2.0, 2.514, 2.662, 3.011, 4.166, 5.433, 6.796)
def bell(d, f=196., strike=.35, tail=1., drowned=0.):
    # A great bell: hum, prime, tierce, quint, nominal; each a close pair that beats. drowned: how much of its top the water has taken.
    t = T(d); y = np.zeros(len(t))
    for i, r in enumerate(BELL):
        a = (.7, .85, .75, .45, 1., .35, .3, .42, .26, .16, .1)[i] * (1 - drowned * min(1, i / 7)); q = tail * (6.5, 3.4, 2.6, 1.7, 1.9, 1.1, .95, .9, .55, .35, .24)[i]
        for s in (-1, 1): y += a * .5 * np.sin(2 * np.pi * f * r * (1 + s * .0011 * (1 + i * .15)) * t + R(0, 6.28)) * np.exp(-t / q)
    return y * (1 - np.exp(-t / .0015)) + strike * bp(white(len(t)), f * 9, 1.2) * env(t, 0, .018, .0005) * 3
def shell(t, f=260., hard=1.):
    # Thick chitin struck: dead, woody, with a crack to it.
    return struck(t, f, (1, 1.62, 2.31, 3.4, 4.9, 6.7), (.055, .040, .030, .022, .015, .010), (1, .8, .7, .5, .4, .3), .8 * hard, .03) * 1.0 + lp(white(len(t)), 900) * env(t, 0, .014, .0006) * .9
def crack(t, sharp=1., f=1400.):
    # Something hard letting go: a snap, and the small ones that follow it.
    y = hp(white(len(t)), 700) * env(t, 0, .006, .0002) * 2.2 * sharp + bp(white(len(t)), f, 1.5) * env(t, .001, .03, .0004) * 4
    for _ in range(int(R(4, 9))): s = R(.004, .16) ** 1.2; y += at(hp(white(400), 1200) * np.exp(-np.arange(400) / R(18, 70)), s, len(t)) * R(.2, .9) * sharp
    return y
def thump(t, f=46., d=.28, click=.3): return np.sin(2 * np.pi * np.cumsum(f * (1 + 2.6 * np.exp(-t / .022))) / SR) * np.exp(-t / d) * np.minimum(1, t / .0015) + click * lp(white(len(t)), 700) * env(t, 0, .02, .0006)
def rubble(t, start=0., dur=1., n=40, f=(300, 1400)):
    y = np.zeros(len(t))
    for _ in range(n): u = T(.09); g = R(*f); y += at((struck(u, g, (1, 1.7, 2.9), (.018, .011, .007), None, .6, .05)), start + dur * rng.random() ** 1.6, len(t)) * R(.1, .8)
    return y
def grindstone(t, e, f=170., rough=22.):
    # Stone dragged over stone: noise that catches and lets go.
    g = np.abs(lp(white(len(t)), rough)); g = (g / (g.mean() + 1e-9)) ** 1.5; return (shaped(t, f, .5) * 1.4 + shaped(t, f * 4.2, .5) * .8 + shaped(t, 2500, .5) * .12) * np.minimum(g, 3.5) * e
def glass(t, f=2100., n=6): return sum(struck(t, f * r, (1, 2.32, 4.25, 6.6), (.32, .17, .08, .04), (1, .6, .4, .3), .15, .01) * .5 / (1 + i * .4) for i, r in enumerate(np.linspace(1, 1.9, n) * (1 + np.array([R(-.04, .04) for _ in range(n)]))))
def chain(t, n=12, span=None, f=(1500, 3600)):
    y = np.zeros(len(t)); span = span or t[-1]
    for _ in range(n): u = T(.14); y += at(struck(u, R(*f), (1, 1.47, 2.09, 2.9), (.045, .03, .02, .012), None, .4, .03), R(0, span), len(t)) * R(.2, 1)
    return y
def scrape(t, e, f=(900, 2600)): return (shaped(t, line(t, (0, f[0]), (t[-1], f[1])), .35) + .6 * shaped(t, line(t, (0, f[0] * 1.7), (t[-1], f[1] * 1.6)), .2)) * e


# ---- Throats ------------------------------------------------------------------------------------------------------------------------
VOWEL = dict(o=((430, 80, 1), (780, 90, .55), (2500, 160, .10)), a=((700, 110, 1), (1150, 120, .6), (2600, 170, .22)), u=((320, 60, 1), (700, 80, .35), (2300, 150, .05)), e=((480, 80, 1), (1750, 120, .45), (2500, 170, .25)), m=((250, 60, 1), (900, 120, .12), (2200, 200, .03)))
def buzz(f, t, tilt=1.2, shake=.0, top=6500):
    # A glottis: a pulse with falling harmonics, never quite steady.
    f = np.broadcast_to(np.asarray(f, float), t.shape) * (1 + shake * lp(white(len(t)), 14) * 6); ph = np.cumsum(f) / SR; y = np.zeros(len(t)); m = max(float(f.min()), 20)
    for h in range(1, int(min(60, top / m)) + 1): y += np.sin(2 * np.pi * ph * h + h * .7) / h ** tilt * (h * f < SR * .45)
    return y
def throat(x, a, b=None, k=None):
    # Formants; from one vowel to another along k.
    f = lambda v: sum(bp(x, q, q / w) * g for q, w, g in VOWEL[v]); return f(a) if b is None else f(a) * (1 - k) + f(b) * k
def choir(d, notes, vowel='o', voices=3, breath=.18, vib=.004, to=None, loop=False):
    # Several of them to a note, none of them quite on it.
    t = T(d); y = np.zeros(len(t))
    for n in notes:
        for _ in range(voices):
            f = 440 * 2 ** ((n - 69 + R(-.14, .14)) / 12); r = R(4.2, 5.6); r = round(r * d) / d if loop else r; f = round(f * d) / d if loop else f; q = f * (1 + vib * np.sin(2 * np.pi * r * t + R(0, 6.28))); x = buzz(q, t, 1.15, 0, 3800); y += throat(x, vowel, to, None if to is None else bow(t, 0, d * .5, d * .5, d)) * R(.7, 1.1)
    return y / max(1, len(notes) * voices) + breath * throat(white(len(t)) * .4, vowel) * .3
def folds(t, f, jitter=.03, shimmer=.15, sub=0., open_=.6):
    # The folds of a throat, opening and slamming shut: no two pulses the same length or strength; sub: every other one weaker, the rattle in a growl.
    n = len(t); y = np.zeros(n + 6000); pos = 0.; k = 0; f = np.broadcast_to(np.asarray(f, float), t.shape); drift = lp(white(n), 5) * 40
    while pos < n:
        i = int(pos); P = SR / max(18., f[i] * (1 + .012 * drift[i])) * max(.4, 1 + jitter * rng.normal()); a = (1 + shimmer * rng.normal()) * (1 - sub if k % 2 else 1); L = max(10, int(P * open_)); o = int(L * .47); q = np.concatenate([[0], .5 * (1 - np.cos(np.pi * np.arange(o) / max(o, 1))), np.cos(.5 * np.pi * np.arange(L - o) / max(L - o, 1)), [0]]); d = np.diff(q); y[i:i + len(d)] += a * d; pos += P; k += 1
    return y[:n] / (np.abs(y).max() + 1e-9)
MOUTH = dict(a=(730, 1090, 2440), e=(530, 1840, 2480), i=(270, 2290, 3010), o=(570, 840, 2410), u=(300, 800, 2240), m=(240, 1000, 2100), h=(500, 1500, 2500))
def mouth(x, t, vowels, size=1., nose=0., floor=.012, top=6500):
    # What is around the folds: three resonances that move from vowel to vowel, two that only move with the size of the head.
    n = len(x); N = 1024; H = 256; pad = np.zeros(N); X = np.concatenate([pad, x, pad]); w = np.hanning(N); fr = np.fft.rfftfreq(N, 1 / SR); m = np.arange(0, len(X) - N, H); at_ = np.clip(m + N // 2 - N, 0, n - 1) / SR; g = np.full((len(m), len(fr)), floor)
    xs = [a * t[-1] for a, _ in vowels]
    for j, (bw, amp) in enumerate(((95, 1.), (125, .62), (190, .34))): c = np.interp(at_, xs, [MOUTH[v][j] for _, v in vowels]) / size; b = bw * (1 + nose) * size ** -.3; g += amp / (1 + ((fr[None] - c[:, None]) / (b / 2)) ** 2)
    for c, b, amp in ((3500 / size, 280, .20), (4500 / size, 340, .11)): g += amp / (1 + ((fr[None] - c) / (b / 2)) ** 2)
    g *= np.clip(fr / 70, 0, 1)[None] / (1 + (fr / top) ** 2)[None]; seg = np.lib.stride_tricks.sliding_window_view(X, N)[m] * w; s = np.fft.irfft(np.fft.rfft(seg, axis=1) * g, N, axis=1) * w; y = np.zeros(len(X)); norm = np.zeros(len(X))
    for i, k in enumerate(m): y[k:k + N] += s[i]; norm[k:k + N] += w ** 2
    y = (y / np.maximum(norm, 1e-6))[N:N + n]; return y / (y.std() + 1e-9) * .25
def voice(t, f, e, vowels, size=1., jitter=.03, shimmer=.15, sub=0., air=.3, flutter=0., rate=22., rasp=0., wet=0., nose=0.):
    # A throat: folds, the air that leaks past them, and the mouth. wet: how much water it has to get through on the way.
    n = len(t); x = folds(t, f, jitter, shimmer, sub); gate = np.abs(lp(np.abs(x), 900)); gate = gate / (gate.max() + 1e-9); a = hp(white(n), 320) * (.3 + gate); x = x + air * a / (np.abs(a).max() + 1e-9)
    if rasp: b = hp(white(n), 1400) * gate; x = x + rasp * b / (np.abs(b).max() + 1e-9)
    if flutter: q = lp(white(n), rate); x = x * (1 + flutter * q / (np.abs(q).max() + 1e-9))
    if wet:
        # Air through water comes in gulps: each one lets the voice through and shuts it off again.
        q = lp(np.abs(lp(white(n), 13)), 26); q = q / (q.mean() + 1e-9); x = x * (1 - .75 * wet + .75 * wet * np.clip(q, 0, 2.2))
    y = mouth(x, t, vowels, size, nose) * e; return y + (bubbles(t, 44, 170 / size ** .5, 950 / size ** .3, e) * .62 * wet if wet else 0)
def roar(t, f, e, wet=.4, vowel=('u', 'a'), grit=.4, size=1.55, call=None):
    # The bishop's chest: one and a half times a man's in every direction, and full of the sea. It opens as it swells and closes as it dies.
    d = t[-1]; k = float(t[int(np.argmax(e))] / d); v = call or ((0, vowel[0]), (max(.05, k * .9), vowel[1]), (min(.92, k + .35), vowel[1]), (1, vowel[0])); y = voice(t, f, e, v, size, .035, .16, .30, .35, .22 + .3 * grit, 19, .22 + .35 * grit, wet)
    under = voice(t, np.asarray(f) * .5, e, ((0, 'u'), (1, 'o')), size * 1.25, .06, .25, .45, .2, .3, 14); return y * 1.05 + under * .5 + shaped(t, 95, .5) * e * .35
def bellows(t, f, e, wet=.7):
    # The crab has no throat: this is its gills, a ton of water and air driven through slots, and plates rubbed together over it.
    y = voice(t, f, e, ((0, 'u'), (.4, 'o'), (1, 'u')), 2.5, .09, .3, .5, .7, .5, 12, .4, wet); return y + shaped(t, 230 + 260 * e, .55) * e * .9 + shaped(t, 1500 + 900 * e, .5) * e * .22
def breath(t, e, f=900): return (shaped(t, f, .7) * .8 + shaped(t, f * 2.6, .5) * .35) * e


# ---- The place ------------------------------------------------------------------------------------------------------------------------
_ir = {}
def hall(y, secs=1.6, wet=.18, dark=2600, pre=.012):
    # Near walls and a long roof: only a little of it, the game adds its own.
    k = (secs, dark)
    if k not in _ir: g = np.random.default_rng(5); n = int(secs * 1.6 * SR); t = np.arange(n) / SR; x = g.standard_normal(n) * np.exp(-6.9 * t / secs) * (1 - np.exp(-t * 90)); x = lp(x, dark); x[:int(pre * SR)] = 0; _ir[k] = x / np.sqrt((x ** 2).sum())
    r = signal.fftconvolve(y, _ir[k])[:len(y)]; return y + r * wet * 1.0
def level(y, loud=.32, peak=.95, fade=.012):
    # One loudness for all, by the loudest fifth of a second; the top rounded off, never cut.
    y = y - y.mean(); w = int(.2 * SR); e = np.sqrt(signal.fftconvolve(y ** 2, np.ones(w) / w, 'same').clip(0)); y = y * (loud / max(e.max(), 1e-9)); m = peak; y = np.where(abs(y) > m * .7, np.sign(y) * (m * .7 + m * .3 * np.tanh((abs(y) - m * .7) / (m * .3))), y); k = int(fade * SR); y[:48] *= np.linspace(0, 1, 48); y[-k:] *= np.linspace(1, 0, k) ** 1.5; return y
def write(path, y, rate=SR):
    y = np.asarray(y); ch = 1 if y.ndim == 1 else y.shape[1]; os.makedirs(os.path.dirname(path), exist_ok=True)
    with wave.open(path, 'wb') as w: w.setparams((ch, 2, rate, 0, 'NONE', 'not compressed')); w.writeframes((np.clip(y, -1, 1) * 32767).astype('<i2').tobytes())
