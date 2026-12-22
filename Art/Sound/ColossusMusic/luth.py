"""Instruments built from physics rather than samples: struck/plucked strings, bowed strings, low voices, iron."""
import numpy as np
SR=48000
hz=lambda m:440*2**((m-69)/12)
def curve(seed,lo=60,hi=12000,per_oct=9,depth=5.5):
    """a wooden body: many fixed narrow resonances. Vibrato moves the harmonics across them, which is what makes a string sound alive"""
    r=np.random.default_rng(seed); n=int(np.log2(hi/lo)*per_oct); x=np.linspace(np.log2(lo),np.log2(hi),n); y=r.normal(0,depth,n)
    return lambda f:np.interp(np.log2(np.maximum(f,20)),x,y)
def pluck(m,v,rng,T=5.,pos=.17,bright=1.,body=None,course=True,dur=None):
    f0=hz(m)*2**(rng.normal(0,1.2)/1200); L=int(SR*min(9,T*1.25)); t=np.arange(L)/SR; y=np.zeros((L,2)); B=3e-5*(220/f0)**.6; fc=(1500+3800*v**1.4)*bright; p=pos*(1+rng.normal(0,.06))
    for c in range(2 if course else 1):
        d=1 if c==0 else 2**((3.2+rng.normal(0,.7))/1200); late=0 if c==0 else int(SR*(.007+.006*rng.random())); g=1 if c==0 else .62
        for n in range(1,int(min(70,11000/f0))+1):
            f=n*f0*d*np.sqrt(1+B*n*n); a=np.sin(n*np.pi*p)/n**.85*np.exp(-f/fc)*g
            if body: a*=10**(body(f)/20)
            if abs(a)<2e-4: continue
            t60=T/(1+(f/1500)**1.15+.04*n); ph=rng.random()*.6
            # two directions of swing: one dies quickly, one sings on, very slightly apart in pitch
            s=a*(.68*np.exp(-6.9*t/(t60*.42))*np.sin(2*np.pi*f*t+ph)+.36*np.exp(-6.9*t/t60)*np.sin(2*np.pi*f*1.00022*t+ph+.4)); pan=.10*np.sin(n*1.7+c); s=s[:L-late] if late else s
            y[late:,0]+=s*(1-pan); y[late:,1]+=s*(1+pan)
    k=int(.035*SR); nz=rng.normal(size=k)*np.exp(-np.arange(k)/(.0045*SR)); nz=np.convolve(nz,np.hanning(19)/7,'same'); th=np.sin(2*np.pi*(118+rng.normal(0,5))*t[:int(.16*SR)])*np.exp(-t[:int(.16*SR)]/.030)
    y[:k]+=nz[:,None]*.045*v*bright; y[:len(th)]+=th[:,None]*.10
    y[:48]*=np.linspace(0,1,48)[:,None]
    if dur: i=int(dur*SR); y=y[:i+int(.25*SR)]; r=len(y)-min(i,len(y)); y[len(y)-r:]*=np.exp(-np.arange(r)/(.05*SR))[:,None]
    y[-2400:]*=np.linspace(1,0,2400)[:,None]; return y*(.12+.88*v)**1.35
def line(notes,total,rng,body,vib=13,rate=5.1,bright=1.,glide=.07,noise=.012,breath=None,attack=.09,formant=None,tilt=1.0,nh=60):
    """one player, one long line. notes: (start s, length s, midi, loudness). Pitch, loudness and colour move without breaks inside a phrase"""
    C=200; N=int(total*C); tc=np.arange(N)/C; pit=np.full(N,np.nan); amp=np.zeros(N); vb=np.zeros(N); prev=None
    for i,(s,d,m,v) in enumerate(notes):
        a,b=int(s*C),min(N,int((s+d)*C)); u=np.arange(b-a)/C; leg=prev is not None and abs(prev[0]-s)<.03
        p=np.full(b-a,float(m)); 
        if leg: k=u<glide*2.2; p[k]=m+(prev[1]-m)*(1-1/(1+np.exp(-(u[k]-glide)/(glide*.22))))
        else: p+=-.35*np.exp(-u/.035)
        pit[a:b]=p; x=u/max(d,.01); sh=np.interp(x,[0,.18,.55,.85,1],[.80,.93,1.06,.98,.80 if i+1<len(notes) and abs(notes[i+1][0]-(s+d))<.03 else .35]) if d>.8 else np.interp(x,[0,.3,1],[.88,1,.88])
        if not leg: sh=sh*np.clip(u/attack,0,1)**.7
        amp[a:b]=v*sh; vb[a:b]=np.clip((u-.28)/.55,0,1)*(1 if d>.6 else .35); prev=(s+d,m)
    ok=~np.isnan(pit); pit=np.interp(tc,tc[ok],pit[ok]); sm=lambda x,w:np.convolve(np.pad(x,w,'edge'),np.hanning(2*w+1)/np.hanning(2*w+1).sum(),'valid')
    amp=sm(amp,5); wob=sm(rng.normal(size=N),30)*3.2+sm(rng.normal(size=N),4)*1.1; r=rate*(1+.10*sm(rng.normal(size=N),60)*3); lfo=np.sin(2*np.pi*np.cumsum(r)/C); f=hz(pit)*2**((vb*vib*(1+.25*sm(rng.normal(size=N),50)*3)*lfo+wob)/1200)
    amp=amp*(1+.05*vb*np.roll(lfo,8)+.035*sm(rng.normal(size=N),6)*2.5); M=int(total*SR); ts=np.arange(M)/SR; fs=np.interp(ts,tc,f); phase=2*np.pi*np.cumsum(fs)/SR; y=np.zeros(M); H=int(min(nh,10500/f[amp>0].min()))
    for n in range(1,H+1):
        fn=f*n; dB=-20*tilt*np.log10(n)+body(fn)-(fn/(3300*bright*(.55+.8*amp)))**1.5*5.5
        if formant is not None: dB=dB+formant(fn)
        a=10**(dB/20)*amp**1.15*np.clip((10500-fn)/1500,0,1)
        if a.max()<1e-5: continue
        y+=np.interp(ts,tc,a)*np.sin(n*phase+rng.random()*6.28)
    nz=rng.normal(size=M); X=np.fft.rfft(nz); F=np.fft.rfftfreq(M,1/SR); X*=1/np.sqrt(1+(500/np.maximum(F,1))**4)/np.sqrt(1+(F/3600)**4)*10**(body(F)/20); nz=np.fft.irfft(X,M); return y+nz*noise*np.interp(ts,tc,amp)
def vowel(peaks): return lambda f:20*np.log10(sum(g/(1+((f-c)/w)**2) for c,w,g in peaks)+.004)
OO=vowel(((330,80,1.),(700,110,.35),(2400,200,.05),(2900,250,.03))); OH=vowel(((430,90,1.),(820,120,.55),(2500,200,.10),(3000,260,.05)))
def iron(m,v,rng,T=4.5):
    L=int(T*SR); t=np.arange(L)/SR; y=np.zeros((L,2)); f0=hz(m)
    for r,a,d in((1,1,1),(1.0035,.6,.9),(2.01,.35,.7),(2.74,.5,.6),(3.76,.28,.42),(5.12,.20,.3),(6.8,.12,.2),(9.1,.06,.12)):
        f=f0*r*(1+rng.normal(0,.001)); s=a*np.exp(-6.9*t/(T*d*.9))*np.sin(2*np.pi*f*t+rng.random()*6)*np.exp(-f/3200); q=rng.uniform(-.4,.4); y+=s[:,None]*[1-q,1+q]
    y[:96]*=np.linspace(0,1,96)[:,None]; y[-4800:]*=np.linspace(1,0,4800)[:,None]; return y*v
def drum(v,rng,f=52,T=.9):
    L=int(1.8*SR); t=np.arange(L)/SR; g=f*(1+.55*np.exp(-t/.022)); y=np.sin(2*np.pi*np.cumsum(g)/SR)*np.exp(-6.9*t/T)
    for r,a,d in((1.59,.35,.45),(2.14,.22,.33),(2.65,.12,.25),(3.5,.07,.16)): y+=a*np.sin(2*np.pi*f*r*t+r)*np.exp(-6.9*t/(T*d))
    k=int(.12*SR); n=np.convolve(rng.normal(size=k),np.hanning(40)/20,'same')*np.exp(-np.arange(k)/(.018*SR)); y[:k]+=n*.55*v; y[:60]*=np.linspace(0,1,60); return np.repeat((y*v)[:,None],2,1)
