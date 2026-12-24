"""Do the sounds land with the picture?      python heard.py <project> <folder of *_sound.txt>
BestiaryTrial.Sound writes down when each cue began and when the creature's body stopped falling. This finds the loudest knock in each clip and
sets the two against each other, for deaths and for blows in which the body or a limb comes down, and lists how loud each cue is where the player stands."""
import sys,os,glob,re,wave,io,numpy as np
from collections import defaultdict
root,out=sys.argv[1:3];files={os.path.basename(p)[:-4]:p for p in glob.glob(root+'/Assets/Resources/**/*.wav',recursive=True)};cache={}
def clip(n):
    if n not in cache:
        w=wave.open(files[n]);b=w.readframes(w.getnframes());d=w.getsampwidth()
        x=np.frombuffer(b,'<i2')/32768 if d==2 else ((np.frombuffer(b,np.uint8).reshape(-1,3).astype(np.int32)*[1<<8,1<<16,1<<24]).sum(1).astype(np.int32)>>8)/8388608
        x=x.reshape(-1,w.getnchannels()).mean(1);cache[n]=(x,w.getframerate())
    return cache[n]
def low(x,sr,fc=220):   # the weight of a fall is in the bottom
    X=np.fft.rfft(x);f=np.fft.rfftfreq(len(x),1/sr);return np.fft.irfft(X/(1+(f/fc)**4),len(x))
def knocks(n):
    x,sr=clip(n);y=low(x,sr);h=int(.01*sr);m=len(y)//h
    if m<4:return []
    e=np.sqrt((y[:m*h].reshape(m,h)**2).mean(1))+1e-6;r=[]
    for i in range(1,m-2):
        a=max(e[i:i+3]);b=np.mean(e[max(0,i-5):i])
        if a>2*b and a>.3*e.max():
            if not r or i*.01-r[-1][0]>.08:r.append((i*.01,a/e.max()))
            elif a/e.max()>r[-1][1]:r[-1]=(r[-1][0],a/e.max())
    return r
def rms(n):
    x,sr=clip(n);k=int(.1*sr);c=np.cumsum(np.concatenate([[0],x**2,np.zeros(k)]));return 10*np.log10((c[k:]-c[:-k]).max()/k+1e-12)
fall=lambda d:1 if d<=2.6 else 2.6/d
bad=0;lv=defaultdict(list)
for p in sorted(glob.glob(out+'/*_sound.txt')):
    who=os.path.basename(p)[:-10];E=[];G=defaultdict(list);B={}
    for l in open(p):
        w=l.split()
        if w[0]=='E':E.append((w[1],float(w[2]),w[3],w[4],float(w[5]),float(w[6]),float(w[7])))
        elif w[0]=='G':G[w[1]].append((float(w[2]),float(w[3])))
        elif w[0]=='B':B[w[1]]=tuple(map(float,w[2:]))
    for do,t,k,c,v,pi,d in E:
        if do=='fight':lv[who,re.sub(r'.*?(Alert|Idle|Hurt|Stun|Step|Hit|Warning)$',r'\1',k) if re.search('(Alert|Idle|Hurt|Stun|Step|Hit|Warning)$',k) else 'WindUp'].append(rms(c)+20*np.log10(v*fall(d)+1e-6))
    for do,g in G.items():
        g=[x for x in g if x[1]>.5]
        ks=[(t+a/pi,s) for dd,t,k,c,v,pi,d in E if dd==do and (k.endswith('Death') or k.endswith(do+'Hit')) for a,s in knocks(c)]
        if do!='Death':g=[x for x in g if x[0]>=B[do][0]-.03 and x[0]<=B[do][0]+B[do][1]+.12 and x[1]>1.2]
        if not g or not ks:
            if do=='Death':print(f'{who:12} Death      body {g}  no knock in the sound: {[c for dd,_,k,c,*_ in E if k.endswith("Death")]}')
            continue
        big=max(g,key=lambda x:x[1]);near=min(ks,key=lambda k:abs(k[0]-big[0]));gap=near[0]-big[0]
        flag='' if abs(gap)<=.13 else '   <-- OFF';bad+=bool(flag)
        if do=='Death' or flag:print(f'{who:12} {do:11} body down at {big[0]:.2f} s ({big[1]:.1f} m/s), all {[round(x[0],2) for x in g]}; nearest knock {near[0]:.2f}; knocks {[(round(a,2),round(s,1)) for a,s in ks]}{flag}')
print('off:',bad)
print('\nloudness where the player stands, dB (median of the loudest 100 ms)');cols=['WindUp','Hit','Alert','Hurt','Stun','Idle','Step','Warning'];print(' '*12+''.join(f'{c:>9}' for c in cols))
for who in sorted({k[0] for k in lv}):print(f'{who:12}'+''.join(f'{np.median(lv[who,c]):9.1f}' if lv.get((who,c)) else '        -' for c in cols))
