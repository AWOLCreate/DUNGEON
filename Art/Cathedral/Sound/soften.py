# Takes the edge off the cathedral's brightest sounds, after cues.py has made them: a shelf that lowers everything above
# about 3 kHz. Run once after cues.py (a second run lowers them again).     uv run --with numpy --with scipy python soften.py
import glob, os, numpy as np, scipy.io.wavfile as w
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', '..', 'Assets', 'Resources', 'Resonance', 'Cathedral')
for name, down in (('GlassStep', 10), ('GlassBurst', 6), ('RelicbackAlert', 10), ('RelicbackDeath', 9), ('RelicbackStun', 8), ('RelicbackStep', 6), ('RelicbackHurt', 6), ('CandleOut', 6)):
    for f in sorted(glob.glob(os.path.join(OUT, name + '_*.wav'))):
        r, x = w.read(f); kind = x.dtype; y = x.astype(float); n = len(y); q = np.fft.rfftfreq(n * 2, 1 / r)
        gain = 10 ** (-down / 20 / (1 + (3000 / np.maximum(q, 1)) ** 3)); gain = gain if y.ndim == 1 else gain[:, None]
        y = np.fft.irfft(np.fft.rfft(y, n * 2, axis=0) * gain, n * 2, axis=0)[:n]
        w.write(f, r, np.clip(np.round(y), np.iinfo(kind).min, np.iinfo(kind).max).astype(kind) if np.issubdtype(kind, np.integer) else y.astype(kind)); print(os.path.basename(f), down)
