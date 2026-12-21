"""Take the harsh top end off the ambience beds and the player's footsteps (2026-12-21).

The person said Kista's ambience hurt their ears and walking sounded high pitched and screechy. Measured:
- Every bed (Dungeon = Kista's halls, Field, Guild, Mines) had a hiss shelf whose level per Hz ROSE from 3 kHz to a
  peak at 15-18 kHz, about 10 dB above the 3 kHz level, steady for the whole loop. Real rooms fall off up there.
  Camp had the same kind of bump at 9-15 kHz.
- Stone steps (Kista and the guild) were the Kenney boots pitched UP 4-10 % with a +2.5 dB/octave treble tilt:
  60-80 % of their A-weighted energy sat between 1.6 and 10 kHz. Sand, gravel and water steps leaned the same way.
- Kista's 'Dust' air event (every 8-16 s in the halls) was hiss at 4-12 kHz (centroid near 10 kHz).
- The cloth rustle layered on every step centred at 2.5-4.8 kHz.

This lowers pitch where asked (stone and gravel steps, dust) and rolls the top off. Levels in game are set by the code
(Unity normalises every clip on import), so the quieter feel comes from the missing hiss plus small gain cuts in
PlayerFoley, AudioCuePlayer (bed) and KistaAcoustics (air).

Originals: the first run copies each file it changes to Art/Sound/Originals/<folder>/, and every run works from that
copy, so running it twice changes nothing. To revert a cue, copy its Originals files back over the bank. After
regenerating a cue with its generator script, delete its Originals copy before running this again.

Run with Blender's Python:  python -I Art/Sound/warm.py
"""
import shutil
import sys
import wave
from pathlib import Path
import numpy as np

HERE = Path(__file__).resolve().parent
BANK = HERE.parents[1] / 'Assets/Resources/Resonance'
KEEP = HERE / 'Originals'


def read(path):
    with wave.open(str(path), 'rb') as w:
        sr, ch, sw = w.getframerate(), w.getnchannels(), w.getsampwidth()
        if sw != 2:
            raise SystemExit(f'{path}: {8 * sw}-bit, expected 16-bit')
        x = np.frombuffer(w.readframes(w.getnframes()), '<i2').astype(float) / 32767
    return (x.reshape(-1, ch).mean(1) if ch > 1 else x), sr


def write(path, y, sr, peak):
    y = y / (np.abs(y).max() + 1e-12) * peak
    with wave.open(str(path), 'wb') as w:
        w.setparams((1, 2, sr, 0, 'NONE', 'not compressed'))
        w.writeframes((np.clip(y, -1, 1) * 32767).astype('<i2').tobytes())


def curve(f, lp, tilt=0.0, knee=1000.0, order=4):
    """Lowpass (Butterworth-like magnitude) times a downward tilt of `tilt` dB/octave above `knee`."""
    g = 1 / np.sqrt(1 + (f / lp) ** order)
    if tilt:
        g = g * 10 ** (-tilt * np.log2(np.maximum(f, knee) / knee) / 20)
    return g


def filt(x, sr, gain, loop=False):
    if loop:  # circular: a seamless loop stays seamless
        return np.fft.irfft(np.fft.rfft(x) * gain(np.fft.rfftfreq(len(x), 1 / sr)), len(x))
    m = 1 << (2 * len(x) - 1).bit_length()
    return np.fft.irfft(np.fft.rfft(x, m) * gain(np.fft.rfftfreq(m, 1 / sr)), m)[:len(x)]


def varispeed(x, ratio, n, sr):
    """ratio < 1 is lower and longer, like tape; cut back to n samples with a short fade."""
    y = np.interp(np.arange(int(len(x) / ratio)) * ratio, np.arange(len(x)), x)
    if len(y) >= n:
        y = y[:n].copy()
        f = max(1, min(int(0.03 * sr), n // 4))
        y[-f:] *= np.linspace(1, 0, f)
        return y
    return np.concatenate([y, np.zeros(n - len(y))])


# folder, cue, lowpass Hz, tilt dB/oct above knee, knee, pitch ratio (1 = unchanged), loop
PLAN = [
    ('Beds', 'Dungeon', 6000, 4.0, 1500, 1.0, True),
    ('Beds', 'Field', 7000, 3.0, 1500, 1.0, True),
    ('Beds', 'Guild', 6500, 3.5, 1500, 1.0, True),
    ('Beds', 'Mines', 6500, 3.5, 1500, 1.0, True),
    ('Beds', 'Camp', 5000, 4.0, 1500, 1.0, True),
    ('Surfaces', 'Stone', 3200, 2.0, 800, 0.86, False),
    ('Surfaces', 'Gravel', 4200, 1.5, 1000, 0.92, False),
    ('Surfaces', 'Sand', 3800, 2.0, 1000, 1.0, False),
    ('Surfaces', 'Water', 4500, 1.5, 1200, 1.0, False),
    ('Foley', 'Cloth', 4500, 2.0, 1500, 1.0, False),
    ('Kista', 'Dust', 3500, 2.0, 1000, 0.8, False),
]


def main():
    done = 0
    for folder, cue, lp, tilt, knee, ratio, loop in PLAN:
        files = sorted((BANK / folder).glob(f'{cue}_*.wav'))
        if not files:
            raise SystemExit(f'no takes for {folder}/{cue}')
        for path in files:
            keep = KEEP / folder / path.name
            if not keep.exists():
                keep.parent.mkdir(parents=True, exist_ok=True)
                shutil.copy2(path, keep)
            x, sr = read(keep)
            peak = np.abs(x).max()
            y = varispeed(x, ratio, len(x), sr) if ratio != 1 else x
            y = filt(y, sr, lambda f: curve(f, lp, tilt, knee), loop)
            write(path, y, sr, peak)
            done += 1
    print(f'{done} takes warmed; originals in {KEEP}')


if __name__ == '__main__':
    sys.exit(main())
