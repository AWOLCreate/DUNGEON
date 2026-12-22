"""Brass, bow chugs and heavy drums from physics. A loud horn is bright because the wave steepens inside the tube: the louder the
player blows, the closer it comes to a shock. SIG is how far along that road the wave is; the harmonics follow from it."""
import numpy as np
from luth import SR,hz,curve
G=np.linspace(0,4,81); NH=64
def _tab():
    T=np.zeros((len(G),NH+1)); th=np.linspace(0,np.pi,4097)
    for i,s in enumerate(G):
        lo=0.
        if s>1:
            a,b=1e-6,np.pi
            for _ in range(60): c=(a+b)/2; a,b=(c,b) if s*np.sin(c)>c else (a,c)
            lo=a
        xi=np.linspace(lo,np.pi,8001); y=np.interp(th,xi-s*np.sin(xi),np.sin(xi)); y[0]=0; full=np.concatenate([y[:-1],-y[::-1][:-1]]); T[i]=-2*np.fft.rfft(full).imag[:NH+1]/len(full)
    return T
TAB=_tab()
def smooth(x,w): h=np.hanning(2*w+1); return np.convolve(np.pad(x,w,'edge'),h/h.sum(),'valid')
def brass(notes,total,rng,push=1.,dark=4200.,bell=520.,scoop=.7,rip=0.,rough=.05):
    """one player. notes: (start s, length s, midi, loudness 0..1). Returns mono"""
    M=int(total*SR); out=np.zeros(M); C=400
    for i,(s,d,m,v) in enumerate(notes):
        s=max(0,s+(rng.normal(0,.007) if s>.01 else 0)); L=d+.16; n=int(L*C); u=np.arange(n)/C; v=np.clip(v*(1+rng.normal(0,.03)),.1,1.15)
        leg=i>0 and abs(notes[i-1][0]+notes[i-1][1]-s)<.03; at=.030 if v>.6 else .05
        env=np.clip(u/at,0,1)**.8*(1+.22*np.exp(-u/.06)); body=np.interp(u/d,[0,.12,.3,.85,1],[1,.90,.90,1.08,1.0]) if d>.6 else np.interp(u/d,[0,.5,1],[1,.95,.8]); env*=body*np.where(u<d-.03,1,np.exp(-np.maximum(0,u-d+.03)/.035))
        env*=1+rough*smooth(rng.normal(size=n),4)*2.2*v; env=np.maximum(env,0)
        cents=-100*scoop*np.exp(-u/.028)*(.4 if leg else 1)-(rip*100*np.exp(-u/.05) if (rip and v>1. and not leg and d>.45) else 0)+smooth(rng.normal(size=n),40)*22+smooth(rng.normal(size=n),6)*4+rng.normal(0,3.5)+np.clip((u-.45)/.5,0,1)*7*np.sin(2*np.pi*(4.9+rng.normal(0,.2))*u+rng.random()*6)
        f=hz(m)*2**(cents/1200); sig=np.clip(push*(.12+2.1*v**1.7)*smooth(env,8)**1.6,0,3.9)
        K=int(L*SR); ts=np.arange(K)/SR; fs=np.interp(ts,u,f); ph=2*np.pi*np.cumsum(fs)/SR; y=np.zeros(K); gi=np.interp(sig,G,np.arange(len(G)))
        for h in range(1,min(NH,int(9000/hz(m)))+1):
            fh=h*f; a=np.interp(gi,np.arange(len(G)),TAB[:,h])*env*(fh/bell)/np.sqrt(1+(fh/bell)**2)/np.sqrt(1+(fh/dark)**5)*(1+.5*np.exp(-.5*(np.log2(fh/640)/.45)**2)+.25*np.exp(-.5*(np.log2(fh/1500)/.35)**2))
            if a.max()<2e-4: continue
            y+=np.interp(ts,u,a)*np.sin(h*ph)
        nz=np.convolve(rng.normal(size=K),np.hanning(16)/8,'same')*np.interp(ts,u,env)*(.004+.05*np.exp(-ts/.018)); y=(y+nz)*(.25+.75*v); y[-200:]*=np.linspace(1,0,200)
        j=int(s*SR); k=min(K,M-j); out[j:j+k]+=y[:k]
    return out
def chug(m,v,rng,body,d=.11,dirt=1.6):
    """a short, hard down-bow on low strings"""
    L=int((d+.22)*SR); t=np.arange(L)/SR; y=np.zeros(L); f0=hz(m)*2**(rng.normal(0,2.5)/1200)
    for c in (-5,4):
        f=f0*2**(c/1200)*(1+.006*np.exp(-t/.02)); ph=2*np.pi*np.cumsum(f)/SR+rng.random()*6
        for h in range(1,min(48,int(6500/f0))+1): y+=10**((body(h*f0)*.7)/20)/h**.92*np.exp(-h*f0/(1500+2600*v))*np.sin(h*ph)*np.exp(-t*(3+h*f0/700))
    e=np.clip(t/.006,0,1)*np.where(t<d,1,np.exp(-(t-d)/.035)); n=np.convolve(rng.normal(size=L),np.hanning(24)/12,'same')*np.exp(-t/.014)*.35*v; y=np.tanh(dirt*(y*.6+n)*e)/dirt**.6; y[-300:]*=np.linspace(1,0,300); return y*v**1.3
def taiko(v,rng,f=58,T=1.1,click=1.):
    L=int(2.2*SR); t=np.arange(L)/SR; g=f*(1+.9*np.exp(-t/.016)+.12*np.exp(-t/.12)); y=np.sin(2*np.pi*np.cumsum(g)/SR)*np.exp(-6.9*t/T)*1.25
    for r,a,d in((1.594,.55,.5),(2.136,.42,.38),(2.296,.25,.33),(2.653,.25,.28),(3.156,.16,.2),(3.5,.13,.18),(4.06,.09,.13)): y+=a*np.sin(2*np.pi*np.cumsum(g*r)/SR+r*3)*np.exp(-6.9*t/(T*d))
    k=int(.2*SR); n=np.convolve(rng.normal(size=k),np.hanning(22)/11,'same'); y[:k]+=click*v*(n*np.exp(-np.arange(k)/(.006*SR))*1.1+np.convolve(n,np.hanning(60)/30,'same')*np.exp(-np.arange(k)/(.035*SR))*.7)
    y=np.tanh(1.5*y*(.5+.5*v))/1.1; y[:40]*=np.linspace(0,1,40); y[-4000:]*=np.linspace(1,0,4000); q=rng.uniform(-.06,.06); return (y*v**1.2)[:,None]*[1-q,1+q]
def rise(d,rng):
    n=int(d*SR); X=np.fft.rfft(rng.normal(size=(n,2)),axis=0); F=np.fft.rfftfreq(n,1/SR)[:,None]; X*=1/np.sqrt(1+(700/np.maximum(F,1))**4)/np.sqrt(1+(F/3800)**4); y=np.fft.irfft(X,n,axis=0); y/=np.abs(y).max(); return y*(np.linspace(0,1,n)**2.6)[:,None]
def crash(v,rng,T=3.2):
    n=int(T*SR); t=np.arange(n)/SR; y=np.zeros((n,2))
    for lo,hi,d,g in((350,1200,1.,.5),(1200,3000,.75,.8),(3000,6500,.42,.55)):
        X=np.fft.rfft(rng.normal(size=(n,2)),axis=0); F=np.fft.rfftfreq(n,1/SR)[:,None]; X*=1/np.sqrt(1+(lo/np.maximum(F,1))**6)/np.sqrt(1+(F/hi)**6); b=np.fft.irfft(X,n,axis=0); b/=b.std(); y+=b*g*np.exp(-6.9*t/(T*d))[:,None]
    y[:300]*=np.linspace(0,1,300)[:,None]; y[-3000:]*=np.linspace(1,0,3000)[:,None]; return y*v*.1
