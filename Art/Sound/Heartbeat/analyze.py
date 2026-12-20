# Analyse MOSS heartbeat takes and cut single double-pulse beats. No playback.
# usage: python analyze.py <dir> [cut <out_dir> <take:start:end> ...]
import sys, os, json, glob
import numpy as np, soundfile as sf

def load(p):
    x, sr = sf.read(p, always_2d=True)
    return x.mean(axis=1), sr

def env(x, sr, ms=12):
    k = max(1, int(sr*ms/1000))
    return np.convolve(np.abs(x), np.ones(k)/k, mode="same")

def db(v): return 20*np.log10(max(v, 1e-9))

def bands(x, sr):
    spec = np.abs(np.fft.rfft(x*np.hanning(len(x))))**2
    f = np.fft.rfftfreq(len(x), 1/sr)
    tot = spec.sum()+1e-12
    return dict(below150=float(spec[f<150].sum()/tot), above2k=float(spec[f>2000].sum()/tot), above6k=float(spec[f>6000].sum()/tot),
                centroid=float((spec*f).sum()/tot))

def pulses(x, sr):
    e = env(x, sr)
    thr = e.max()*0.25
    above = e > thr
    on = []
    i = 0; n = len(e)
    while i < n:
        if above[i]:
            j = i
            while j < n and above[j]: j += 1
            pk = i+int(np.argmax(e[i:j]))
            on.append((i/sr, pk/sr, float(e[pk])))
            i = j+int(0.06*sr)
        else: i += 1
    return on, e

def report(p):
    x, sr = load(p)
    on, e = pulses(x, sr)
    peak = float(np.abs(x).max())
    rms = float(np.sqrt((x**2).mean()))
    clip = int((np.abs(x) >= 0.999).sum())
    # pair pulses into beats: a dub within 0.12-0.40 s after a lub
    beats = []; k = 0
    while k < len(on):
        if k+1 < len(on) and 0.12 <= on[k+1][1]-on[k][1] <= 0.40:
            beats.append((on[k][0], on[k][1], on[k+1][1], on[k][2], on[k+1][2])); k += 2
        else:
            beats.append((on[k][0], on[k][1], None, on[k][2], None)); k += 1
    quiet = np.percentile(e, 10)
    return dict(file=os.path.basename(p), sr=sr, seconds=round(len(x)/sr, 3), peak=round(peak, 3), peak_db=round(db(peak), 2),
                rms_db=round(db(rms), 2), clipped=clip, floor_db=round(db(quiet), 1), pulses=len(on),
                beats=[dict(start=round(b[0], 3), lub=round(b[1], 3), dub=None if b[2] is None else round(b[2], 3),
                            ratio=None if b[4] is None else round(b[4]/b[3], 2)) for b in beats],
                spectrum={k: round(v, 4) for k, v in bands(x, sr).items()})

def cut(src, sr_out_dir, spec, idx):
    take, a, b = spec.rsplit(":", 2)
    x, sr = load(take)
    a = int(float(a)*sr); b = int(float(b)*sr)
    y = x[a:b].copy()
    y = y-np.mean(y)
    fi = int(0.004*sr); fo = int(0.05*sr)
    y[:fi] *= np.linspace(0, 1, fi)
    y[-fo:] *= np.linspace(1, 0, fo)**2
    y *= 0.891/np.abs(y).max()
    out = os.path.join(sr_out_dir, f"beat_{idx}.wav")
    sf.write(out, y, sr, subtype="PCM_16")
    return report(out)

if __name__ == "__main__":
    d = sys.argv[1]
    if len(sys.argv) > 2 and sys.argv[2] == "cut":
        out = sys.argv[3]; os.makedirs(out, exist_ok=True)
        print(json.dumps([cut(None, out, s, i) for i, s in enumerate(sys.argv[4:])], indent=1))
    else:
        files = sorted(glob.glob(os.path.join(d, "*.wav"))) if os.path.isdir(d) else [d]
        print(json.dumps([report(p) for p in files], indent=1))
