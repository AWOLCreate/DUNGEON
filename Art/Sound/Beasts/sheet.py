"""Pictures of sounds: python3 sheet.py out.png a.wav b.wav ...   (waveform over a spectrogram, 0 to 6 kHz)"""
import sys, os, numpy as np, soundfile as sf, matplotlib
matplotlib.use('Agg'); import matplotlib.pyplot as plt
from scipy import signal
f = sys.argv[2:]; c = 6; r = -(-len(f) // c); g, ax = plt.subplots(r, c, figsize=(4 * c, 2.7 * r), squeeze=False)
for p, a in zip(f, ax.flat):
    x, sr = sf.read(p); x = x if x.ndim == 1 else x.mean(1); F, t, S = signal.spectrogram(x, sr, nperseg=1024, noverlap=840); S = 10 * np.log10(S + 1e-13); a.pcolormesh(t, F, S - S.max(), vmin=-65, vmax=0, cmap='magma', rasterized=True); a.set_ylim(-1500, 6000)
    k = max(1, len(x) // 1500); e = np.abs(x[:len(x) // k * k]).reshape(-1, k).max(1); u = np.linspace(0, len(x) / sr, len(e)); a.fill_between(u, -750 - 700 * e, -750 + 700 * e, color='c'); a.set_title(os.path.basename(p)[:-4], fontsize=9); a.tick_params(labelsize=6)
for a in ax.flat[len(f):]: a.axis('off')
plt.tight_layout(); plt.savefig(sys.argv[1], dpi=62)
