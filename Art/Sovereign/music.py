# The hall's music for the Last Sovereign: two loops, made from nothing but arithmetic. "Regent" is slow and nearly empty: a
# deep drum, a low drone. "Unbound" keeps the same key with heavier drums and a low choir. Everything is dark: nothing rises
# above about 2 kHz. Both loops are drawn on a circle (tails wrap round), so they repeat without a seam.
#   python music.py <folder>      writes Regent_0.wav and Unbound_0.wav
import sys,wave
import numpy as np
R=44100
rng=np.random.default_rng(7)
def note(n):return 440*2**((n-69)/12)
def low(x,f,order=2):
    X=np.fft.rfft(x);w=np.fft.rfftfreq(len(x),1/R);return np.fft.irfft(X/np.sqrt(1+(w/f)**(2*order)),len(x))
def band(x,f,q):
    X=np.fft.rfft(x);w=np.fft.rfftfreq(len(x),1/R)+1e-6;return np.fft.irfft(X/(1+1j*q*(w/f-f/w)),len(x))
def room(x,seconds,amount,seed):
    n=len(x);t=np.arange(n)/R;g=np.random.default_rng(seed).standard_normal(n)*np.exp(-t*6.9/seconds)*(1-np.exp(-t*60))
    g=low(g,1100);g/=np.sqrt((g**2).sum());return x+amount*np.fft.irfft(np.fft.rfft(x)*np.fft.rfft(g),n)
class Loop:
    def __init__(s,seconds):s.n=int(seconds*R);s.L=np.zeros(s.n);s.R=np.zeros(s.n)
    def add(s,x,at,pan=0,gain=1):
        i=(np.arange(len(x))+int(at*R))%s.n;a=(pan+1)*np.pi/4
        np.add.at(s.L,i,x*gain*np.cos(a));np.add.at(s.R,i,x*gain*np.sin(a))
def drum(f,seconds,weight=1):
    t=np.arange(int(seconds*R))/R;p=2*np.pi*(f*t+f*1.1*.035*(1-np.exp(-t/.035)))
    x=np.sin(p)*np.exp(-t/(seconds*.24))+.45*np.sin(1.59*p)*np.exp(-t/(seconds*.09))
    skin=low(rng.standard_normal(len(t)),420)*np.exp(-t/.05)*3
    x=(x+skin*weight)*(1-np.exp(-t*700));x[-2000:]*=np.linspace(1,0,2000);return np.tanh(x*1.2)*.8
# Loops with whole numbers of cycles: the frequency is nudged to fit the circle.
def fit(f,n):return round(f*n/R)*R/n
def drone(n,f,voices,cut,seed):
    r=np.random.default_rng(seed);t=np.arange(n)/R;x=np.zeros(n)
    for v in range(voices):
        g=fit(f*2**(r.uniform(-7,7)/1200),n);ph=r.uniform(0,6.28)
        for h in range(1,26):x+=np.sin(2*np.pi*g*h*t+ph*h)/h**1.15
    return low(x/voices,cut)
def swell(n,seconds,a,b):
    k=max(1,round(n/R/seconds));t=np.arange(n)/n;return a+(b-a)*(.5-.5*np.cos(2*np.pi*k*t))
# A low choir on "oh": sawtooth throats with their own slow vibrato, through three formants.
def choir(f,seconds,voices,seed):
    r=np.random.default_rng(seed);n=int(seconds*R);t=np.arange(n)/R;x=np.zeros(n)
    for v in range(voices):
        rate=r.uniform(4.3,5.4);deep=r.uniform(.002,.0055);drift=2**(r.uniform(-11,11)/1200)
        p=2*np.pi*f*drift*(t-deep/(2*np.pi*rate)*np.cos(2*np.pi*rate*t+r.uniform(0,6)))+r.uniform(0,6)
        for h in range(1,int(2400/f)):x+=np.sin(p*h)/h
    x+=low(rng.standard_normal(n),900)*.25
    y=band(x,430,4)+.55*band(x,780,6)+.10*band(x,2300,9)
    e=np.clip(t/1.1,0,1)**1.5*np.clip((seconds-t)/1.4,0,1)**1.3
    return y/voices*e
def finish(l,path,peak,cut):
    out=[]
    for k,x in enumerate((l.L,l.R)):out.append(low(room(x,3.4,.5,11+k),cut,1))
    m=np.stack(out,1);m-=m.mean(0);m*=peak/np.abs(m).max()
    with wave.open(path,'wb') as w:w.setnchannels(2);w.setsampwidth(2);w.setframerate(R);w.writeframes((m*32767).astype('<i2').tobytes())
    X=np.abs(np.fft.rfft(m[:,0]))**2;w=np.fft.rfftfreq(len(m),1/R);tot=X.sum()
    print(path.split('/')[-1],f'{len(m)/R:.2f} s rms {np.sqrt((m**2).mean()):.3f}',' '.join(f'>{f}:{10*np.log10(X[w>f].sum()/tot):.0f}dB' for f in(200,800,2000,4000)))
out=sys.argv[1]
# ---- Regent: D, at 50 beats a minute, eight bars of four would be long: six bars of three.
beat=1.2;n=int(beat*18*R)
l=Loop(beat*18)
d=drone(n,note(26),4,260,1)*swell(n,10.8,.55,1);a=drone(n,note(33),3,320,2)*swell(n,7.2,.15,.6)
l.add(d,0,-.15,.30);l.add(a,0,.25,.20)
for bar in range(6):
    l.add(drum(46,2.6),bar*3*beat,0,1.0)
    if bar%2==1:l.add(drum(58,1.6,.6),(bar*3+2)*beat,-.3,.42)
    if bar==5:l.add(drum(52,1.8,.8),(bar*3+2.5)*beat,.3,.55)
l.add(choir(note(38),beat*5,5,21),beat*9,.1,.55);l.add(choir(note(41),beat*3,4,22),beat*15,-.2,.40)
finish(l,out+'/Regent_0.wav',.80,1500)
# ---- Unbound: the same key, 84 beats a minute, eight bars of four.
beat=60/84;n=int(beat*32*R);l=Loop(beat*32)
d=drone(n,note(26),5,330,3)*swell(n,beat*4,.6,1);l.add(d,0,0,.30)
for bar in range(8):
    b=bar*4*beat
    for at,f,g in((0,44,1.05),(1.5,56,.5),(2,48,.8),(3,60,.46),(3.5,54,.6)):l.add(drum(f,1.9 if f<50 else 1.1,1),b+at*beat,{44:0,48:.1,56:-.45,60:.45,54:-.3}[f],g)
    if bar%4==3:
        for k in range(4):l.add(drum(62-4*k,.9,1.1),b+(2+k*.5)*beat,-.6+.4*k,.42+.08*k)
for k,ch in enumerate(((38,45,50,53),(34,46,50,53),(31,43,46,50),(33,45,49,52))):
    for i,m in enumerate(ch):l.add(choir(note(m),beat*8+1.2,5,40+k*7+i),k*8*beat-.2+beat*32*(k==0),(-.6,.5,-.2,.35)[i],(.75,.55,.5,.42)[i])
finish(l,out+'/Unbound_0.wav',.85,1700)
