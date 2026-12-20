# Zoomed views of candidate beats: python zoom.py <wav> <out.png> start:end ...
import sys
import numpy as np, soundfile as sf
import matplotlib; matplotlib.use("Agg")
import matplotlib.pyplot as plt
from scipy.signal import butter, sosfiltfilt
x, sr = sf.read(sys.argv[1], always_2d=True); x = x.mean(axis=1)
b = sosfiltfilt(butter(4, [25, 400], btype="band", fs=sr, output="sos"), x)
hf = sosfiltfilt(butter(4, 1500, btype="high", fs=sr, output="sos"), x)
segs = [tuple(float(v) for v in s.split(":")) for s in sys.argv[3:]]
fig, ax = plt.subplots(len(segs), 1, figsize=(10, 2.0*len(segs)), squeeze=False)
for i, (a, e) in enumerate(segs):
    s = slice(int(a*sr), int(e*sr)); t = np.arange(s.stop-s.start)/sr+a
    ax[i][0].plot(t, x[s], lw=.5, color="0.5"); ax[i][0].plot(t, b[s], lw=.7, color="crimson"); ax[i][0].plot(t, hf[s]*4-1.2, lw=.4, color="steelblue")
    ax[i][0].set_ylim(-2, 2); ax[i][0].set_title(f"{a:.2f}-{e:.2f} s  peak {np.abs(x[s]).max():.2f}  >1.5kHz rms x4 (blue) {np.sqrt((hf[s]**2).mean()):.4f}", fontsize=8)
plt.tight_layout(); plt.savefig(sys.argv[2], dpi=70)
