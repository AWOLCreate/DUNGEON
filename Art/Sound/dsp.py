"""DUNGEON sound redesign: shared signal tools.

The first sound set (Art/PhaseIV/foley.py) built everything from sine oscillators, a few harmonic
partials and a tanh: clean, periodic, tonal. That is why swords read as beeps and creatures as synths.
Real sounds are mostly noise shaped by resonances, with irregular sources. These tools build sounds
that way instead:
  - modal(): a struck or scraped object, as dozens of inharmonic damped modes excited by a noise burst
  - shape(): a time-varying filter (STFT), for moving whooshes, vocal tracts and room colour
  - pulses(): an irregular glottal pulse train (jitter, shimmer, subharmonics) for animal voices
No samples, no downloads: everything is generated, so the provenance stays simple.
"""
import wave
from pathlib import Path
import numpy as np

SR = 44100
ROOT = Path(__file__).resolve().parents[2]
BANK = ROOT / 'Assets/Resources/Resonance'

rng = np.random.default_rng(2026)


def seed(n):
    global rng
    rng = np.random.default_rng(n)


def r(a, b):
    return float(rng.uniform(a, b))


def clock(d):
    return np.arange(int(SR * d)) / SR


def noise(n):
    return rng.normal(size=n)


def fftconv(a, b):
    n = len(a) + len(b) - 1
    m = 1 << (n - 1).bit_length()
    return np.fft.irfft(np.fft.rfft(a, m) * np.fft.rfft(b, m), m)[:n]


def spectral(x, gain):
    """Static filter: gain(freq array) -> magnitude."""
    # Zero-padded so a filter's ringing never wraps from the end of the sound back to its start.
    n = len(x)
    m = 1 << (2 * n - 1).bit_length()
    f = np.fft.rfftfreq(m, 1 / SR)
    return np.fft.irfft(np.fft.rfft(x, m) * gain(f), m)[:n]


def bandnoise(n, lo, hi, tilt=0.0):
    def g(f):
        m = ((f >= lo) & (f <= hi)).astype(float)
        edge = np.exp(-0.5 * ((f - np.clip(f, lo, hi)) / (0.12 * (hi - lo) + 20)) ** 2)
        return np.maximum(m, edge) * np.maximum(f, 20) ** (-tilt / 2)
    y = spectral(noise(n), g)
    return y / (y.std() + 1e-12)


def shape(x, gain, frame=1024, hop=256):
    """Time-varying filter. gain(freqs, t) -> magnitude per bin, t in seconds (frame centre)."""
    n = len(x)
    pad = np.concatenate([np.zeros(frame), x, np.zeros(frame)])
    win = np.hanning(frame)
    out = np.zeros(len(pad))
    norm = np.zeros(len(pad))
    f = np.fft.rfftfreq(frame, 1 / SR)
    for s in range(0, len(pad) - frame, hop):
        t = (s + frame / 2 - frame) / SR
        seg = pad[s:s + frame] * win
        spec = np.fft.rfft(seg) * gain(f, t)
        out[s:s + frame] += np.fft.irfft(spec, frame) * win
        norm[s:s + frame] += win ** 2
    out /= np.maximum(norm, 1e-6)
    return out[frame:frame + n]


def formants(f, peaks, floor=0.02):
    """Sum of resonance bumps: peaks = [(freq, bandwidth, gain), ...]."""
    g = np.full_like(f, floor)
    for c, bw, a in peaks:
        g += a / (1 + ((f - c) / (bw / 2)) ** 2)
    return g


def env(t, attack, decay, start=0.0):
    u = np.maximum(0, t - start)
    return (1 - np.exp(-u / max(attack, 1e-5))) * np.exp(-u / decay) * (t >= start)


def adsr_curve(t, pts):
    """Piecewise-linear envelope through (time, level) points."""
    xs, ys = zip(*pts)
    return np.interp(t, xs, ys)


def modal(n, modes, phase=True):
    """Impulse response of damped modes: modes = [(freq, t60, amp), ...]."""
    t = np.arange(n) / SR
    y = np.zeros(n)
    for f, t60, a in modes:
        if f >= SR / 2 * 0.95:
            continue
        ph = r(0, 2 * np.pi) if phase else 0
        y += a * np.sin(2 * np.pi * f * t + ph) * np.exp(-6.91 * t / t60)
    return y


def blade_modes(f0, length=1.0, bright=1.0, ring=1.0):
    """A sword blade: free-free bar bending modes plus a dense cloud of plate-like high modes.
    Pairs of slightly detuned modes give the shimmer (beating) of real steel."""
    ratios = [1, 2.756, 5.404, 8.933, 13.344, 18.638, 24.81, 31.87, 39.81]
    out = []
    for i, k in enumerate(ratios):
        f = f0 * k * r(0.985, 1.015)
        t60 = ring * length * 2.4 / (1 + 0.35 * i) * r(0.8, 1.2)
        a = (1 / (1 + 0.25 * i)) * r(0.5, 1.0) * (0.3 if i < 2 else 1.0)
        out.append((f, t60, a))
        out.append((f * r(1.0015, 1.006), t60 * r(0.85, 1.1), a * r(0.3, 0.8)))
    # Torsional and edge modes: dense, inharmonic, high.
    for _ in range(int(46 * bright)):
        f = np.exp(r(np.log(1800), np.log(14000)))
        t60 = ring * r(0.25, 1.4) * (3000 / f) ** 0.3
        out.append((f, t60, r(0.05, 0.4) * bright))
    return out


def plate_modes(f0, count=60, ring=0.6, spread=(1, 18)):
    out = []
    for _ in range(count):
        k = np.exp(r(np.log(spread[0]), np.log(spread[1])))
        f = f0 * k
        out.append((f, ring * r(0.4, 1.3) * (f0 * 4 / f) ** 0.6, r(0.2, 1.0) / k ** 0.3))
    return out


def exciter(n, width=0.002, hp=1500, hardness=1.0):
    """A contact: a short noise burst, brighter for harder contacts."""
    t = np.arange(n) / SR
    e = noise(n) * np.exp(-t / width)
    e = spectral(e, lambda f: np.clip(f / hp, 0, 1) ** (1 / max(hardness, 0.2)) + 0.15)
    e[0] += 3 * hardness
    return e


def pulses(t, f0, jitter=0.03, shimmer=0.15, sub=0.0, width=0.35, open_q=0.6):
    """Irregular glottal pulse train following f0(t) (array). Each period gets its own length and
    loudness; sub > 0 alternates pulse strength (period doubling, the rattle in a growl)."""
    n = len(t)
    y = np.zeros(n + 4096)
    pos = 0.0
    k = 0
    while pos < n:
        i = int(pos)
        f = max(20.0, float(f0[min(i, n - 1)]))
        period = SR / f * (1 + jitter * rng.normal())
        period = max(period, SR / 3000)
        amp = 1 + shimmer * rng.normal()
        if sub and k % 2:
            amp *= 1 - sub
        # A Rosenberg-like flow derivative: smooth opening, sharp closing.
        L = max(8, int(period * open_q))
        op = int(L * width / (width + 0.4))
        cl = max(2, L - op)
        p = np.concatenate([
            0.5 * (1 - np.cos(np.pi * np.arange(op) / max(op, 1))),
            np.cos(0.5 * np.pi * np.arange(cl) / cl)])
        d = np.diff(np.concatenate([[0], p, [0]]))
        y[i:i + len(d)] += amp * d
        pos += period
        k += 1
    return y[:n]


def lowpass(x, fc):
    return spectral(x, lambda f: 1 / np.sqrt(1 + (f / fc) ** 4))


def highpass(x, fc):
    return spectral(x, lambda f: (f / fc) ** 2 / np.sqrt(1 + (f / fc) ** 4))


def fade(y, a=0.002, b=0.02):
    n = len(y)
    t = np.arange(n) / SR
    return y * np.minimum(1, t / a) * np.minimum(1, (t[-1] - t) / b + 1e-9)


def write(path, y, peak=0.89):
    y = np.asarray(y, float)
    y = y / (np.abs(y).max() + 1e-12) * peak
    path.parent.mkdir(parents=True, exist_ok=True)
    with wave.open(str(path), 'wb') as w:
        w.setparams((1, 2, SR, 0, 'NONE', 'not compressed'))
        w.writeframes((np.clip(y, -1, 1) * 32767).astype('<i2').tobytes())


def read(path):
    with wave.open(str(path), 'rb') as w:
        sr = w.getframerate()
        ch = w.getnchannels()
        x = np.frombuffer(w.readframes(w.getnframes()), '<i2').astype(float) / 32767
    if ch > 1:
        x = x.reshape(-1, ch).mean(1)
    return x, sr


def loudness(x):
    """Rough short-term loudness: RMS over the loudest 100 ms, in dB."""
    w = int(0.1 * SR)
    if len(x) <= w:
        return 20 * np.log10(np.sqrt(np.mean(x ** 2)) + 1e-9)
    c = np.convolve(x ** 2, np.ones(w) / w, 'valid')
    return 10 * np.log10(c.max() + 1e-12)


def match(y, old_path):
    """Scale y so its loudness matches the cue it replaces, so the mix does not jump."""
    y = y / (np.abs(y).max() + 1e-12) * 0.89
    if old_path.exists():
        x, sr = read(old_path)
        target = loudness(x) if sr == SR else 10 * np.log10(
            np.convolve(x ** 2, np.ones(int(.1 * sr)) / int(.1 * sr), 'valid').max() + 1e-12)
        gain = 10 ** ((target - loudness(y)) / 20)
        y = y * min(gain, 0.99 / (np.abs(y).max() + 1e-12))
    return y


def emit(folder, key, takes, make, d=None, edges=True):
    """Write takes of a cue. make(i) -> signal. Keeps the old cue's loudness."""
    if folder is None:
        found = sorted(BANK.rglob(f'{key}_0.wav'))
        if len(found) != 1:
            raise SystemExit(f'{key}: found in {len(found)} folders; name the folder')
        folder = found[0].parent.relative_to(BANK)
    for i in range(takes):
        p = BANK / folder / f'{key}_{i}.wav'
        y = np.asarray(make(i), float)
        y = fade(y) if edges else y  # loops keep their ends: a fade would dip at the seam
        ref = p if p.exists() else BANK / folder / f'{key}_0.wav'
        y = match(y, ref)
        rate = SR
        if ref.exists():
            with wave.open(str(ref), 'rb') as w:
                if w.getframerate() == 48000:   # cues made at 48 kHz stay at 48 kHz (RefineCheck holds them to it)
                    rate = 48000
        if rate != SR:
            m = int(round(len(y) * rate / SR))
            y = np.fft.irfft(np.fft.rfft(y), m) * m / len(y) if m > len(y) else np.fft.irfft(np.fft.rfft(y)[:m // 2 + 1], m) * m / len(y)
        with wave.open(str(p), 'wb') as w:
            w.setparams((1, 2, rate, 0, 'NONE', 'not compressed'))
            w.writeframes((np.clip(y, -1, 1) * 32767).astype('<i2').tobytes())
