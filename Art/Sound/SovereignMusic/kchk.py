import sys,numpy as np,soundfile as sf
from scipy.signal import stft
from king import *
y,_=sf.read('/root/w/king_sample.wav'); m=y.mean(1); d=9*BAR1+4.49
def flux(m):
    _,_,Z=stft(m,SR,nperseg=1024,noverlap=1024-240); A=np.log1p(200*np.abs(Z)); fl=np.maximum(0,np.diff(A,axis=1)).sum(0); th=fl.mean(); on=sum(fl[i]==fl[max(0,i-8):i+9].max() and fl[i]>1.5*np.median(fl[max(0,i-60):i+60]) for i in range(len(fl))); return 'flux %.0f attacks/s %.1f'%(fl.mean(),on/(len(m)/SR))
for n,a,b in(('old',0,25.3),('dance',d,d+24*Q2),('menu1',d+24*Q2,d+48*Q2),('menu2',d+48*Q2,d+72*Q2)): print(n,flux(m[int(a*SR):int(b*SR)]))
c,_=sf.read('/root/w/out3/Stage6_LastHeat.wav'); print('colossus 6',flux(c.mean(1)[:24*SR]))
def sal(line,t0,q,name,up=0):      # is the tune the strongest pitch of its register at each note?
    x=0; ok=0; out=[]
    for dd,p in line:
        a=int((t0+x*q+.08)*SR); L=int(min(dd*q-.05,.5)*SR); x+=dd
        if L<4000: L=4000
        z=m[a:a+L]; S=np.abs(np.fft.rfft(z*np.hanning(L),1<<17)); g=lambda n:sum(S[int(hz(n)*h*(1<<17)/SR*.985):int(hz(n)*h*(1<<17)/SR*1.015)+2].max()/h**.3 for h in(1,2,3))
        v={n:g(n) for n in range(60+up,85+up)}; r=sorted(v,key=v.get,reverse=True).index(p+up if p+up>=60+up else p+12+up); out.append(r); 
    print(name,'rank of tune among 25 pitches per note:',out)
sal(KING,3*Q1,Q1,'king slow'); sal(KING,d,Q2,'king fast'); sal(MENU,d+24*Q2,Q2,'menu'); sal(KING,d,Q2,'king fast +8ve',12); sal(MENU,d+24*Q2,Q2,'menu +8ve',12)
e=[round(float(20*np.log10(np.sqrt((m[int(t*SR):int((t+.25)*SR)]**2).mean())+1e-6)),0) for t in np.arange(24.75,31,.25)]; print('turn levels per .25 s from 24.75',e)
import matplotlib; matplotlib.use('Agg'); import matplotlib.pyplot as plt
f,t,Z=stft(m,SR,nperseg=4096,noverlap=2048); k=(f>30)&(f<6000); plt.figure(figsize=(16,7)); plt.pcolormesh(t[::2],f[k],20*np.log10(np.abs(Z[k][:,::2])+1e-6),vmin=-90,vmax=-25,shading='auto'); plt.yscale('log'); plt.tight_layout(); plt.savefig('/root/w/king.png',dpi=65)
