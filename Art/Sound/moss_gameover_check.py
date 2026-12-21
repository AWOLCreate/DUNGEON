"""Objective check of the game over cutaway takes: is a take noise-like and broadband, as a recording is, or a few pure
tones (the "beeps" of the old synthesized bank)? Prints per take: spectral flatness (0 tonal .. 1 white noise),
prominent spectral peaks, centroid, the share of energy above 4 kHz and a 10th-90th percentile spread, beside a real reference.
  python Art/Sound/moss_gameover_check.py <wav or folder> [...] [--ref <wav>]
"""
import sys
from pathlib import Path
import numpy as np
import soundfile as sf

def measure(path):
    x,sr=sf.read(path,dtype='float64')
    if x.ndim>1:x=x.mean(axis=1)
    n=2048;hop=512
    if len(x)<n:x=np.pad(x,(0,n-len(x)))
    frames=np.lib.stride_tricks.sliding_window_view(x,n)[::hop]*np.hanning(n)
    spec=np.abs(np.fft.rfft(frames,axis=1))**2+1e-14
    energy=spec.sum(axis=1);keep=energy>=energy.max()*.01
    s=spec[keep]
    freqs=np.fft.rfftfreq(n,1/sr)
    band=(freqs>=50)&(freqs<=16000);b=s[:,band]
    flat=float(np.median(np.exp(np.mean(np.log(b),axis=1))/np.mean(b,axis=1)))
    avg=s.mean(axis=0);db=10*np.log10(avg/avg.max())
    # prominent peaks: local maxima standing 12 dB over the median of their +-40 bin neighbourhood, above -50 dB
    peaks=0
    for i in range(41,len(db)-41):
        if db[i]>-50 and db[i]==db[i-3:i+4].max() and db[i]-np.median(db[i-40:i+41])>12:peaks+=1
    cent=float((avg*freqs).sum()/avg.sum())
    high=float(avg[freqs>4000].sum()/avg.sum())
    cum=np.cumsum(avg)/avg.sum();lo=freqs[np.searchsorted(cum,.1)];hi=freqs[np.searchsorted(cum,.9)]
    return dict(seconds=len(x)/sr,flatness=flat,peaks=peaks,centroid=cent,high=high,band=(lo,hi))

def row(name,m):
    return f"{name:44s} {m['seconds']:5.2f}s flat {m['flatness']:.3f} peaks {m['peaks']:3d} centroid {m['centroid']:6.0f} Hz >4k {m['high']*100:4.1f}% 10-90% {m['band'][0]:5.0f}-{m['band'][1]:5.0f} Hz"

if __name__=='__main__':
    args=sys.argv[1:];ref=None
    if '--ref' in args:i=args.index('--ref');ref=args[i+1];del args[i:i+2]
    if ref:print(row('REF '+Path(ref).name[:40],measure(ref)))
    for a in args:
        p=Path(a)
        for f in sorted(p.glob('*.wav')) if p.is_dir() else [p]:print(row(f.name,measure(f)))

def sheet(paths,out):
    """Waveform and spectrogram per take, stacked, for review."""
    import matplotlib;matplotlib.use('Agg');import matplotlib.pyplot as plt
    fig,ax=plt.subplots(len(paths),2,figsize=(14,2.2*len(paths)),squeeze=False)
    for i,p in enumerate(paths):
        x,sr=sf.read(p,dtype='float64')
        if x.ndim>1:x=x.mean(axis=1)
        t=np.arange(len(x))/sr;ax[i][0].plot(t,x,lw=.4);ax[i][0].set_xlim(0,t[-1] if len(t) else 1);ax[i][0].set_title(Path(p).name,fontsize=8)
        ax[i][1].specgram(x,NFFT=1024,Fs=sr,noverlap=768,cmap='magma',vmin=-140);ax[i][1].set_ylim(0,20000)
    fig.tight_layout();fig.savefig(out,dpi=90);plt.close(fig)
