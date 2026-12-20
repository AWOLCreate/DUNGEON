# Waveform + band envelope + spectrogram pictures of heartbeat takes (analysis instead of listening).
import sys, os, glob
import numpy as np, soundfile as sf
import matplotlib; matplotlib.use("Agg")
import matplotlib.pyplot as plt
from scipy.signal import butter, sosfiltfilt, find_peaks

def band(x, sr, lo=25, hi=400):
    return sosfiltfilt(butter(4, [lo, hi], btype="band", fs=sr, output="sos"), x)

def envelope(x, sr, ms=25):
    k = int(sr*ms/1000); return np.sqrt(np.convolve(x**2, np.ones(k)/k, mode="same"))

d = sys.argv[1]; files = sorted(glob.glob(os.path.join(d, sys.argv[2] if len(sys.argv) > 2 else "heart_*.wav")))
fig, ax = plt.subplots(len(files)*2, 1, figsize=(14, 3.2*len(files)), squeeze=False)
for i, p in enumerate(files):
    x, sr = sf.read(p, always_2d=True); x = x.mean(axis=1)
    t = np.arange(len(x))/sr
    b = band(x, sr); e = envelope(b, sr)
    pk, _ = find_peaks(e, height=e.max()*0.3, distance=int(.08*sr))
    sub = sosfiltfilt(butter(4, 25, btype="low", fs=sr, output="sos"), x)
    a = ax[i*2][0]
    a.plot(t, x, lw=.4, color="0.6"); a.plot(t, e*3, color="crimson", lw=1); a.plot(t[pk], e[pk]*3, "k.")
    a.set_title(f"{os.path.basename(p)}  peak {20*np.log10(np.abs(x).max()):.1f} dBFS  sub-25Hz rms {20*np.log10(np.sqrt((sub**2).mean())+1e-9):.1f} dB  band rms {20*np.log10(np.sqrt((b**2).mean())+1e-9):.1f} dB  peaks {len(pk)}", fontsize=9)
    a.set_xlim(0, t[-1])
    a = ax[i*2+1][0]
    a.specgram(x, NFFT=2048, Fs=sr, noverlap=1536, cmap="magma", vmin=-140)
    a.set_ylim(0, 1500)
plt.tight_layout(); plt.savefig(os.path.join(d, sys.argv[3] if len(sys.argv) > 3 else "takes.png"), dpi=70)
