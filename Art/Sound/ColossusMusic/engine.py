"""Small orchestral sampler. Everything is circular: whatever rings past the end of the piece lands on its start."""
from scipy.signal import lfilter
import json,glob,numpy as np,soundfile as sf
from functools import lru_cache
SR=48000; R='/root/w/vsco/'; IDX=json.load(open('/root/w/cache/index.json'))
SHORT={'horn_st','tbn_st','tpt_st','tuba_st','vc_sp','cb_sp','vn_sp','va_sp','vc_pz','cb_pz','bsn_st','harp'}
OFF={'harp':0}
def catalog(ins):
    if ins in('aah','ooh'):
        return [dict(p=f'/root/w/cache/{ins}_{m}.wav',root=float(m),v=1,on=0.,end=11.) for m in range(36,86)]
    o=[]
    for z in IDX:
        if z['ins']!=ins: continue
        if ins=='organ':
            b=z['p'].split('/')[-1]; n=int(b[-6:-4]); root=(35 if 'Man3' in b else 23)+n
            if ('Man3' in b): o.append(dict(z,root=float(root)))
            continue
        nm=z['name']+OFF.get(ins,12); root=float(nm)
        if z['midi'] and abs(z['midi']-nm)<.35 and z['conf']>.6: root=z['midi']
        elif ins=='cl' and 'F#5' in z['p']: root=nm-1.
        o.append(dict(z,root=root))
    return o
def pedal():
    return [dict(z,root=23.+int(z['p'][-6:-4])) for z in IDX if z['ins']=='organ' and 'Pedal' in z['p']]
@lru_cache(None)
def cat(ins):
    c=pedal() if ins=='pedal' else catalog(ins); L=sorted({z['v'] for z in c})
    return [[z for z in c if z['v']==v] for v in L]
@lru_cache(400)
def load(p,on,end,short):
    x,sr=sf.read(p,dtype='float32',always_2d=True); x=x-x.mean(0)
    a=max(0,int((on-.004)*sr)); x=x[a:int(min(len(x)/sr,end+.05)*sr)]
    m=x.mean(1)
    if short:
        h=int(.05*sr); e=np.sqrt(np.convolve(m**2,np.ones(h)/h,'same').max()); return x*(.16/max(e,1e-6)),0
    h=int(.30*sr); c=np.cumsum(np.concatenate([[0],m.astype('f8')**2])); i=np.arange(0,len(m),256); lo=np.maximum(0,i-h//2); hi=np.minimum(len(m),i+h//2)
    env=np.sqrt((c[hi]-c[lo])/(hi-lo)); ref=np.median(env[env>.3*env.max()])
    lev=np.clip((ref/np.maximum(env,1e-6))**.75,.35,2.2); x=x*np.interp(np.arange(len(m)),i,lev)[:,None].astype('f4')
    # bowed strings swell in slowly: start where the note has already spoken
    k=np.argmax(env>.62*ref)*256; skip=max(0,k-int(.03*sr)) if k>.14*sr else 0
    x=x[skip:]; r=np.sqrt((x[:int(3*sr)].mean(1)**2).mean()); return x*(.1/max(r,1e-6)),skip
def extend(x,n):
    """crossfade-loop the body of a held note until it is n samples long"""
    if len(x)>=n: return x
    sr=44100; a=int(len(x)*.28); b=int(len(x)*.80); f=min(int(.45*sr),(b-a)//3); o=[x[:b]]; L=b; w=np.linspace(0,1,f,dtype='f4')[:,None]; up=np.sin(w*np.pi/2); dn=np.cos(w*np.pi/2)
    cur=x[:b].copy()
    while len(cur)<n:
        seg=x[a:b].copy(); cur[-f:]=cur[-f:]*dn+seg[:f]*up; cur=np.concatenate([cur,seg[f:]])
    return cur
def herm(x,pos):
    i=pos.astype(np.int64); f=(pos-i).astype('f4')[:,None]; n=len(x)-1
    a=x[np.clip(i-1,0,n)];b=x[np.clip(i,0,n)];c=x[np.clip(i+1,0,n)];d=x[np.clip(i+2,0,n)]
    return ((( .5*(d-a)+1.5*(b-c))*f+(a-2.5*b+2*c-.5*d))*f+.5*(c-a))*f+b
class Bus:
    def __init__(s,N,seed): s.N=N; s.b=np.zeros((N,2),'f4'); s.rng=np.random.default_rng(seed); s.rr={}
    def add(s,y,t):
        i=int(round(t*SR))%s.N
        while len(y):
            k=min(len(y),s.N-i); s.b[i:i+k]+=y[:k]; y=y[k:]; i=0
    def note(s,ins,t,dur,midi,vel,stack=1,spread=.3,late=.012,cents=5,rel=.14,att=.004,shape='sing',pull=.05):
        L=cat(ins); short=ins in SHORT; vel=float(np.clip(vel+s.rng.normal(0,.018),.05,1)); li=min(len(L)-1,int(vel**.55*len(L)*.999))
        # each player in the section gets a different recording: next-nearest note, or the next dynamic
        C=sorted((abs(z['root']-midi)+3.5*abs(j-li)+.01*(n%7),n,j) for j,l in enumerate(L) for n,z in enumerate(l) if abs(z['root']-midi)<=6.5 and abs(j-li)<=1) or [(0,min(range(len(L[li])),key=lambda n:abs(L[li][n]['root']-midi)),li)]
        seen=[]; pick=[]
        for c in C:
            key=(c[2],round(L[c[2]][c[1]]['root']))
            if key not in seen: seen.append(key); pick.append(c[2:]+(key[1],))
        g=10**((vel-1)*26/20)/np.sqrt(stack); fc=3000*2**(6*(vel-.35))
        for k in range(stack):
            j,rt=pick[k%len(pick)]; c=[z for z in L[j] if round(z['root'])==rt]; key=(ins,j,rt); s.rr[key]=s.rr.get(key,-1)+1; z=c[s.rr[key]%len(c)]
            x,_=load(z['p'],z['on'],z['end'],short); ratio=2**((midi-z['root']+s.rng.normal(0,cents*.5)/100)/12)*44100/SR
            n=int((dur+rel)*SR)
            if short: n=min(int((max(dur,.12)+rel)*SR),int((len(x)-4)/ratio)) if ins!='harp' else min(int(4*SR),int((len(x)-4)/ratio))
            else: x=extend(x,int(n*ratio*1.02)+400)
            if n<200: continue
            if short: pos=np.arange(n)*ratio
            else:
                m=max(3,int(n/SR/.35)+2); w=np.interp(np.arange(n),np.linspace(0,n,m),s.rng.normal(0,cents*.55,m)); pos=np.cumsum(ratio*2**(w/1200))
            y=herm(x,pos).astype('f4')
            if fc<12000: p1=np.exp(-2*np.pi*fc/SR); y=lfilter([1-p1],[1,-p1],y,axis=0).astype('f4')
            e=np.ones(n,'f4'); a=max(2,int(att*SR)); e[:a]=np.sin(np.linspace(0,np.pi/2,a)); r=min(int(rel*SR),n-a)
            if ins!='harp': e[-r:]*=np.cos(np.linspace(0,np.pi/2,r))**1.5
            else: e[-2000:]*=np.linspace(1,0,2000)
            if not short:
                u=np.linspace(0,1,n)
                if shape=='sing' and dur>.7: e*=np.interp(u,[0,.12,.45,1],[.96,.88,1.05,.88])
                elif shape=='fp': e*=np.interp(u,[0,.06,.2,.7,1],[1.25,1.1,.7,.85,1.05])
                elif shape=='fade': e*=np.interp(u,[0,.15,1],[1.1,1,.12])
                elif shape=='cresc': e*=np.linspace(.18,1.15,n)**1.3
            p=0 if stack==1 else spread*(2*k/(stack-1)-1); y=y*(e*g)[:,None]; y=y*np.array([np.sqrt(1-p),np.sqrt(1+p)],'f4')
            d=0 if t<1e-6 else s.rng.normal(0,.0045)+(k and s.rng.uniform(0,late))-pull
            s.add(y,t+d)
    def hit(s,files,t,vel,semi=0,length=None,lp=None,fade=.3):
        """files: list sorted soft to loud, each a list of alternates"""
        vel=float(np.clip(vel+s.rng.normal(0,.02),.05,1)); f=files[min(len(files)-1,int(vel*len(files)*.999))]; k=id(files),len(f); s.rr[k]=s.rr.get(k,-1)+1; x,_=perc(f[s.rr[k]%len(f)])
        r=2**((semi+s.rng.normal(0,.04))/12)*44100/SR; n=int((len(x)-4)/r)
        if length: n=min(n,int(length*SR))
        y=herm(x,np.arange(n)*r).astype('f4'); q=min(n,int(fade*SR)); y[-q:]*=np.cos(np.linspace(0,np.pi/2,q))[:,None].astype('f4'); s.add(y*10**((vel-1)*24/20),t+(0 if t<1e-6 else s.rng.normal(0,.003)))
@lru_cache(None)
def perc(p):
    x,sr=sf.read(R+p,dtype='float32',always_2d=True); m=np.abs(x).max(1); pk=m.max(); a=max(0,int(np.argmax(m>.12*pk))-60); return x[a:]*(.7/pk),sr
def hall(N,seed=5):
    rng=np.random.default_rng(seed); n=int(3.6*SR); t=np.arange(n)/SR; F=np.fft.rfftfreq(n,1/SR); out=np.zeros((n,2))
    edges=[0,180,700,2200,5000,24000]; rts=[2.5,2.5,2.05,1.35,.7]; gs=[.8,1,.9,.6,.3]
    for c in range(2):
        X=np.fft.rfft(rng.normal(size=n))
        for lo,hi,rt,g in zip(edges,edges[1:],rts,gs):
            w=1/(1+(lo/np.maximum(F,1))**8)*(1/(1+(F/hi)**8)); out[:,c]+=g*np.fft.irfft(X*w,n)*10**(-3*t/rt)
    out*=np.clip(t/.03,0,1)[:,None]; out=np.roll(out,int(.022*SR),0); out[:int(.022*SR)]=0
    out/=np.sqrt((out**2).sum(0)); er=np.zeros((n,2))
    for d,g in((.011,.5),(.017,.42),(.023,.36),(.031,.30),(.041,.22),(.053,.17)):
        for c in range(2): er[int((d+rng.uniform(-.003,.003))*SR),c]+=g*rng.choice([-1,1])
    er/=np.sqrt((er**2).sum(0)); ir=np.zeros((N,2)); ir[:n]=.85*out+.5*er*1.0; return np.fft.rfft(ir,axis=0)
def eq(N,hp=30,lp=16000,bells=()):
    f=np.fft.rfftfreq(N,1/SR); H=1/np.sqrt(1+(hp/np.maximum(f,1))**6)/np.sqrt(1+(f/lp)**4)
    for fc,db,w in bells: H*=10**(db/20*np.exp(-.5*(np.log2(np.maximum(f,1)/fc)/w)**2))
    return H[:,None]
