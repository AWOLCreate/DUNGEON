"""THE LAST SOVEREIGN OF KISTA. A sarabande: three beats, the weight on the second. The menu theme is hidden in his tune and comes out whole at the end."""
import sys,os,json,time,numpy as np,soundfile as sf
from multiprocessing import get_context
import fight as F
from fight import *
BAR1=135000/SR; Q1=45000/SR; Q2=22500/SR      # 64 and 128 beats a minute, whole samples
F.C.update({'C/E':(40,(60,64,67)),'F/A':(33,(60,65,69)),'Gm':(31,(58,62,67)),'Dm':(38,(57,62,65))})
C=F.C
KING=[(1,62),(2,69),(1,70),(1.5,69),(.5,65),(1,64),(1.5,67),(.5,72),(1,69),(2.5,72),(.5,74),(1.5,77),(.5,76),(1,74),(2.5,70),(.5,69),(1,74),(1,73),(1,74),(2,69)]
KC=[(('Dm',3),),(('Bb',3),),(('C/E',3),),(('F',3),),(('Bb',3),),(('Gm',3),),(('As',2),('A',1)),(('Dm',3),)]
MENU=[(2.5,62),(1.5,69),(1,70),(1,69),(3.5,65),(1,64),(1.5,62),(2,60),(1,65),(1,67),(2,69),(3.5,67),(1.5,64),(1,60),(2.5,62),(1.5,69),(1,70),(1,69),(3,65),(1.5,62),(1.5,60),(2,57),(1,62),(3,64),(6,61)]
MC=[((c,3),) for c in ('Dm','DmF','Bb','Gm','FC','F/A','C','C/E','Dm','DmF','Bb','Bb','As','As','A','A')]
SWIRL=[77,76,74,81, 74,77,82,81, 81,79,77,84, 76,79,84,82, 81,77,74,81, 82,81,79,77, 76,77,79,81, 76,81,85,88]
def bell(m,v,rng,T=7.):
    L=int(T*SR); t=np.arange(L)/SR; y=np.zeros((L,2)); f0=hz(m)
    for r,a,d in((.5,.7,1.),(1,.9,.7),(1.19,.55,.55),(1.5,.3,.42),(2.,.8,.36),(2.51,.22,.22),(3.01,.25,.2),(4.1,.16,.13),(5.4,.08,.08)):
        for x in(-1,1): s=.5*a*np.exp(-6.9*t/(T*d))*np.sin(2*np.pi*(f0*r+x*.35)*t+rng.random()*6); q=rng.uniform(-.3,.3); y+=s[:,None]*[1-q,1+q]
    y[:150]*=np.linspace(0,1,150)[:,None]; y[-4800:]*=np.linspace(1,0,4800)[:,None]; return y*v
def organ(notes,total,rng):
    """a cathedral organ: every pipe slightly off from its neighbour, no key ever louder than another"""
    N=int(total*SR); out=np.zeros(N)
    for s,d,m,v in notes:
        L=int((d+.12)*SR); t=np.arange(L)/SR; y=np.zeros(L)
        for foot,g in((.5,.55),(1,1.),(2,.6),(3,.22),(4,.3)):
            f=hz(m)*foot*2**(rng.normal(0,2.5)/1200)
            for h in range(1,9):
                if f*h<5000: y+=g/h**1.5*np.sin(2*np.pi*f*h*t+rng.random()*6)/(1+(f*h/2400)**2)
        y*=v*np.clip(t/.045,0,1)*np.clip((d+.12-t)/.11,0,1); i=int(s*SR); k=min(L,N-i); out[i:i+k]+=y[:k]
    return out
class King(F.Piece):
    def __init__(s,name,secs,q,loop=False,t0=0.):
        super().__init__(name,1,60,0,loop); s.N=int(round(secs*SR)); s.q=q; s.t0=t0; s.heavy=16 if name=='crown' else 0; s.slow=name=='old'; s.low8=16
        for k in('org','hs','hs2','cel','horn','solo','alt0','alt1'): s.L[k]=[]
    def T(s,b): return s.t0+b*s.q
    def note(s,part,beat,d,m,v): s.L[part].append((s.T(beat),d*s.q,m+s.key,v))
    def tune(s,part,b,line,v,up=0,cres=0.):
        n=sum(d for d,_ in line); x=0
        for d,m in line: s.note(part,b+x,d*(.98 if d>=1 else .92),m+up,(v+cres*x/n)*(1. if d>=1 else .92)); x+=d
    def tai(s,b,v,f,T=.9): s.add('drum',c_tai(q1(v),f,T,s.k()),s.T(b)+(abs(s.r.normal(0,.002)) if b else 0))
    def sn(s,b,v): s.add('snare',c_snare(q1(v),s.k(5)),s.T(b)+abs(s.r.normal(0,.002)),1,.08)
    def pl(s,b,m,v,T=5.,pan=-.2): s.add('lyre',c_plk(m+s.key,q1(v),T,s.k(3)),s.T(b)+abs(s.r.normal(0,.007)),.9,pan)
    def lute(s,bar,ch,v):
        """bass, then the strummed second beat, then two single notes that lead on"""
        b=bar*3; r,tr=C[ch[0][0]]; tr2=C[ch[-1][0]][1]; r=r if r>=33 else r+12
        s.pl(b,r,v,7.,-.05); [s.pl(b+1+.03*i,m,v*(.8+.06*i),5.) for i,m in enumerate(tr)]; s.pl(b+2,tr2[0],v*.62); s.pl(b+2.5,tr2[1],v*.68)
    def groove(s,bar,v=1.,fill=0,full=True):
        b=bar*3; odd=bar%2
        for o,w in(((0,1.),(1,.98),(1.75,.72),(2.5,.86)) if not odd else ((0,1.),(.75,.8),(1,.9),(1.5,.84),(2.25,.9))): s.tai(b+o,w*v,52 if o in(0,1) else 58,.8)
        for o,w in((1,1.),(2,.78 if not odd else .9),(2.75,.45),(.5,.38),(1.5,.4)): s.sn(b+o,w*v)
        for x in range(12): s.tai(b+x/4,(.62 if x in(0,4,7,10) else .42)*v,(84,72,72,84)[x%4],.42)
        if full:
            for x in range(12): s.add('hat',c_hat(q1(.9 if x%4==2 else .5),s.k(6)),s.T(b+x/4)+abs(s.r.normal(0,.0025)),1,-.25)
        if s.heavy and bar>=s.heavy:      # the bells ring and the drums double for the second half of the song
            for o in(.25,.75,1.25,2.25): s.sn(b+o,.5*v)
            for o,f in((.5,62),(1.25,62),(2,56),(2.75,62)): s.tai(b+o,.85*v,f,.6)
        for j in range(int(fill*4)): u=j/(fill*4); s.tai(b+3-fill+j/4,.6+.45*u,(84,84,72,72,62,62,54,54)[int(u*8)],.5); s.sn(b+3-fill+j/4,.35+.55*u)
    def drive(s,bar,ch,v,top=True):
        acc={0:1.,4:1.,7:.86,9:.8,10:.9}; mv={2:12,4:7,6:12,7:12,10:7,11:12}
        for x in range(12):
            o=x/4; e=0
            for c,d in ch:
                e+=d
                if o<e: break
            r,tr=C[c]; m=(r if r>=36 else r+12 if r<33 else r)+mv.get(x,0); t=s.T(bar*3+o); w=acc.get(x,.64)*v; m+=s.key
            s.add('chug',c_chug(m,q1(w),.085,s.k()),t+(abs(s.r.normal(0,.002)) if t else 0),1.,.18); s.add('chug',c_chug(m+12,q1(w*.8),.085,s.k()),t+.004,.7,-.18)
            if top: s.add('runs',c_chug(tr[(0,1,2,1,0,2,1,2,0,1,2,1)[x]]+12+s.key,q1(w*.72),.08,s.k()),t+.003,.75,-.25)
    def court(s,bar,ch,v):
        """brass under the tune: down, WEIGHT, and a push into the next bar"""
        b=bar*3
        if len(ch)==1: r,tr=C[ch[0][0]]; H=((0,.8,r,tr,.95),(1,1.3,r,tr,1.),(2.5,.4,r+(7 if r<36 else 0),tr,.85))
        else: H=((0,.8,*C[ch[0][0]],.95),(1,.9,*C[ch[0][0]],1.),(2,.95,*C[ch[1][0]],1.))
        for o,d,r,tr,w in H:
            s.note('low',b+o,d,r+(12 if r<33 else 0),v*w); [s.note(f'mid{k}',b+o,d*.9,tr[k+1 if k else 0],v*w*.92) for k in(0,1)]
    def hold(s,bar,ch,v,parts=('men0','men1','men2'),down=(12,0,0)):
        b=bar*3
        for c,d in ch:
            for k,p in enumerate(parts): s.note(p,b,d*.99,C[c][1][k%3]-down[k],v)
            b+=d
    def boom(s,t,v=1.,T=3.2): s.add('crash',crash(v,R(int(t*10)),T),t)
    def swell(s,t,d,v=1.): s.add('crash',rise(d,R(int(t*7)))*.2*v,t-d)
    def scale(s,b,n,lo,v=.85):
        sc=[0,2,3,5,7,8,11]
        for j in range(n): o,i=divmod(j,7); [s.add('runs',c_chug(lo+12*o+sc[i]+u,q1(v*(.6+.4*j/n)),.09,s.k(3)),s.T(b-(n-j)/4)+.0001*u,.95,-.2+.03*u) for u in(0,12)]
def old():        # stage 1: he dances alone
    p=King('old',9*BAR1,Q1); ch=[(('Dm',3),)]+KC
    p.add('bell',bell(50,1.,R(1)),0); p.add('bell',bell(50,.8,R(2)),p.T(15))
    for i,c in enumerate(ch):
        b=i*3; g=i/8; p.lute(i,c,.62+.12*g); p.tai(b,.5+.14*g,50,1.4); p.tai(b+1,.36+.2*g,60,1.); i>=5 and p.tai(b+2.5,.4+.1*g,64,.8)
        x=b
        for cc,d in c: r=C[cc][0]; p.note('drone',x,d,r if r>=36 else r+0,.5+.12*g); x+=d
        if i>=3: p.hold(i,c,.34+.3*g,('hs2','alt0','alt1'),(0,0,0))
    a=[n for n in KING[:10]]; z=KING[10:]
    p.tune('cel',3,a,.66,0,.1); p.tune('cel',3+13.5-1.0+0*1,[],0) ; x=3+sum(d for d,_ in a); p.tune('cel',x,z,.84,0,.06); p.tune('cel2' if 0 else 'hs',x,z,.62,12,.1); p.tune('horn',x,z,.44,0,.12)
    p.note('solo',21,3,69,.5); p.note('solo',24,3,74,.55)
    return p
def turn():       # seconds from the moment he falls to one knee
    p=King('turn',4.49+4.,1.)
    p.tai(0,.8,46,1.8); p.tai(1.02,.9,48,1.6); p.add('bell',bell(38,.55,R(4),4.),1.02); p.note('cel',1.35,.95,74,.16)
    t=2.35; p.boom(t,1.2,4.); p.tai(t,1.1,46,1.9); p.tai(t+.03,1.,58,1.2); p.swell(4.49,1.9,1.5); p.add('bell',bell(50,1.,R(5),6.),t)
    for c,t0,d in(('Dm',2.35,1.12),('A',3.49,.98)):
        r,tr=C[c]; p.note('low',t0,d,r+(0 if r>35 else 0),1.03); p.note('low',t0+.004,d,r+12,1.); [p.note(f'mid{k}',t0,d,tr[k],1.) for k in(0,1)]; p.note('tune',t0,d,tr[2] if c=='A' else 69,1.05); p.note('hi',t0,d,74 if c=='Dm' else 73,1.); p.note('top',t0,d,81,1.); p.note('alt0',t0,d,77 if c=='Dm' else 76,.95); p.note('alt1',t0,d,74 if c=='Dm' else 73,.95)
        [p.note(f'men{k}',t0,d,tr[k]-(12 if k==0 else 0),1.) for k in range(3)]; [p.note('org',t0,d,m,1.) for m in(r-(0 if r<36 else 0),r+12,*tr,tr[0]+12)]; [p.note('hs',t0,d,m,.95) for m in((86,) if c=='Dm' else (85,))]
    for j in range(16): u=j/16; t=2.42+(4.49-2.42)*(1-(1-u)**1.0); p.tai(t,.35+.65*u,(84,72,62,54)[int(u*4)],.5); u>.4 and p.sn(t,.3+.65*u)
    p.tai(3.49,1.05,50,1.5); p.boom(3.49,.8,2.5); p.q=Q2; p.t0=4.49; p.scale(0,8,62,1.); return p
def crown():      # the last stage: his dance at twice the pace, then the song of Kista over it, whole
    p=King('crown',24*3*Q2+7,Q2)
    for i in range(24):
        c=KC[i] if i<8 else MC[i-8]; f=1 if i in(3,11,15,19) else 2 if i==7 else 3 if i==23 else 0; v=.98 if i<8 else 1.02
        p.groove(i,v,f); p.drive(i,c,v); p.court(i,c,v); p.hold(i,c,.8 if i<8 else .92); p.hold(i,c,.6 if i<8 else .85,('alt0','alt1'),(-12,-12)) if i>=4 else 0
        r,tr=C[c[0][0]]; e=0
        for cc,d in c: r,tr=C[cc]; [p.note('org',i*3+e,d*.99,m,1.) for m in(r,r+12,*tr)]; e+=d
    p.tune('tune',0,KING,1.02); p.tune('hi',0,KING,.94,12); p.tune('hs',0,KING,.85,12)
    p.tune('tune',24,MENU,1.05); p.tune('hi',24,MENU,1.,12); p.tune('top',24,MENU,1.,12); p.tune('hs',24,[(1.5,m) for m in SWIRL],.95)
    for b in(8,12,16,18,20,22): p.add('bell',bell(62 if b<16 else 50+12*(b%4==0),1.,R(b),5.),p.T(b*3))
    for b in(0,4,8,12,16,18,20,22): p.boom(p.T(b*3),1.05)
    for b in(8,16,24): p.swell(p.T(b*3),1.4,1.); p.scale(b*3,8,62 if b!=24 else 57,1.)
    p.scale(12,4,69); p.scale(36,4,69); p.scale(60,4,69)
    b=72; p.boom(p.T(b),1.3,4.5); p.tai(b,1.1,46,2.); p.tai(b+.02,1.,56,1.4); p.add('bell',bell(50,1.,R(6),6.5),p.T(b)); D=4.6
    for part,m,v in(('low',38,1.),('mid0',57,.95),('mid1',65,.95),('tune',62,1.02),('hi',74,.95),('top',81,.95),('alt0',77,.9),('alt1',74,.9),('men0',45,.95),('men1',62,.95),('men2',65,.95),('org',26,1.),('org',38,1.),('org',50,1.),('org',57,1.),('org',62,1.),('org',65,1.),('hs',86,.8)): p.note(part,b,D,m,v)
    return p
X=dict(F.MX); X.update({'org':(-24,-4,34,4200,((330,-1.5,.6),)),'bell':(-27,-4,60,5000,()),'hs':(-21,-4,180,7500,((3000,-2.5,.6),)),'hs2':(-25,-3,120,6000,()),'cel':(-15,-4,95,8000,((3000,-2.,.6),)),'horn':(-21,2,95,4500,()),'solo':(-26,4,200,5000,()),'alt':(-23,-2,180,6500,((3000,-2,.6),))})
AJ={'old':dict(lyre=8.5,drum=-3,drone=4,cel=-1.5,hs2=-3,solo=-1),'turn':dict(cel=-22,runs=-1,low=2,drum=1),'crown':dict(top=2,men=0,alt=0,snare=2.5,runs=2,hs=0,hat=0,org=-3,low=3,chug=3,drum=1.5,bell=3,tune=.5,hi=.5,mid=-1)}
AH=vowel(((760,110,1.),(1180,140,.6),(2750,220,.14),(3400,300,.05)))
def jobs(p):
    J=F.jobs(p); J=[j for j in J if j[0]!='bow']; W=p.N/SR+(1.5 if p.loop else 0)
    ln=lambda bus,g,pan,nt,b,**k: nt and J.append((bus,g,pan,lambda n,T,r,**kw:line(n,T,r,b,**kw),(sorted(nt),W),k)); r=R(21)
    J+=[('org',1.,0,organ,(sorted(p.L['org']),W),{})]*(len(p.L['org'])>0)
    for x in range(5): ln('hs',.45,-.45+.15*x,[(t+r.uniform(0,.018),d,m,v) for t,d,m,v in p.L['hs']],curve(210+x,depth=4),vib=r.uniform(14,22),rate=r.uniform(5,5.9),bright=.95,noise=.014,attack=.06,glide=.035,nh=30)
    for x in range(3): ln('hs2',.6,-.3+.3*x,[(t+r.uniform(0,.02),d,m,v) for t,d,m,v in p.L['hs2']],curve(230+x,depth=4),vib=12,rate=r.uniform(4.7,5.5),bright=.6,noise=.012,attack=.3,glide=.05,nh=40)
    strings=p.slow
    for x in range(6): ln('hs2' if strings else 'alt',.5,r.uniform(-.5,.5),[(t+r.uniform(0,.03),d,m,v*.9) for t,d,m,v in p.L[f'alt{x%2}']],curve(250+x,depth=3 if not strings else 4),vib=r.uniform(12,22),rate=r.uniform(4.8,5.8),bright=.6 if strings else 1.1,noise=.013,attack=.3 if strings else .07,glide=.05,formant=None if strings else AH,tilt=1. if strings else .62,nh=30)
    ln('cel',1.,-.05,p.L['cel'],curve(44,depth=6),vib=17,rate=5.2,bright=1.,noise=.016,glide=.045); p.slow and ln('cel',.5,.12,[(t+.01,d,m-12,v*.85) for t,d,m,v in p.L['cel'] if t>p.low8*Q1],curve(57,depth=6),vib=11,rate=4.8,bright=.8,noise=.016,glide=.05)
    if p.L['horn']: J.append(('horn',1.,-.4,brass,(sorted(p.L['horn']),W),dict(push=.8,dark=2600.,bell=420,scoop=.3)))
    ln('solo',1.,.35,p.L['solo'],curve(301,depth=2.5),vib=20,rate=5.3,bright=1.,noise=.014,attack=.5,glide=.09,formant=AH,tilt=.7,nh=24); return J
def mix(p,pulse=0):
    Z=0 if p.loop else SR; n=p.N+Z; IR=hall(n,9); tot=0
    if pulse: t=np.arange(p.N)/SR%(3*Q2); u=np.where(t<Q2,t,t-Q2); g=1-.28*np.exp(-u/.07)*np.clip(u/.004,0,1); g[int(72*Q2*SR):]=1 if p.name=='crown' else g[int(72*Q2*SR):]
    for k,x in p.S.items():
        if pulse and k in('men','sub','low','mid','runs','top','alt','org','hs'): x=x*g[:,None]
        ref,w,hp,lp,b=X[k]; ref+=AJ[p.name].get(k,0); w+=3 if p.slow else 1; x=np.concatenate([x,np.zeros((Z,2))]); e=np.abs(x).max(1); act=e>max(1e-3,.02*e.max())
        if not act.any(): continue
        Y=sfft.rfft(x,axis=0,workers=4)*eq(n,hp,lp,b); y=sfft.irfft(Y,n,axis=0,workers=4); Y*=10**((ref-20*np.log10(np.sqrt((y[act]**2).mean())))/20); tot=tot+Y*(1+10**(w/20)*IR)
    x=sfft.irfft(tot*eq(n,38,12000,((720,-.8,.35),)),n,axis=0)[:p.N]; m=x.mean(1); s=(x[:,0]-x[:,1])/2; f=np.fft.rfftfreq(p.N,1/SR); s=sfft.irfft(sfft.rfft(s,p.N)*(1-.9/(1+(f/130)**3)),p.N); return np.stack([m+s,m-s],1)
def work(i): b,g,pan,fn,a,k=JB[i]; return fn(*a[:2],R(300+i),**k).astype('f4')
def build(nm,fn=None,pulse=None):
    global JB
    t=time.time(); p=(fn or globals()[nm])(); JB=jobs(p)
    O=[]
    if JB:
        with get_context("fork").Pool(int(os.environ.get("W","4"))) as P: O=P.map(work,range(len(JB)),1)
    for (b,g,pan,*_),y in zip(JB,O): p.add(b,y,0,g,pan)
    np.savez(f'/root/w/k_{nm}.npz',**{k:v.astype('f4') for k,v in p.S.items()}); x=mix(p,nm=='crown' if pulse is None else pulse); np.save(f'/root/w/k_{nm}.npy',x.astype('f4')); print(nm,len(x)/SR,'%.0fs'%(time.time()-t),{k:round(float(20*np.log10(np.sqrt((v**2).mean())+1e-9)),1) for k,v in p.S.items()},flush=True)
def sample():
    import pyloudnorm as pl; mt=pl.Meter(SR); from mix import limit
    o,t,c=(np.load(f'/root/w/k_{n}.npy').astype('f8') for n in('old','turn','crown')); k0=9*BAR1; d=k0+4.49; N=int((d+len(c)/SR)*SR)+1; y=np.zeros((N,2))
    def put(x,at,lufs,ref=None):
        g=10**((lufs-mt.integrated_loudness(x if ref is None else x[ref]))/20); x=np.tanh(x*g*1.2)/1.2; i=int(round(at*SR)); y[i:i+len(x)]+=x[:N-i]
    put(o,0,-20.5); put(t,k0,-12.5,slice(int(2.35*SR),int(4.49*SR))); a=np.interp(np.arange(len(c))/SR/(3*Q2),[0,7.8,8,15.8,16,24],[-2.,-1.8,-.9,-.7,.6,1.]); c=c*10**(a/20)[:,None]; put(c,d,-11.7,slice(0,int(72*Q2*SR)))
    y=limit(y,.82); f=int(3*SR); y[-f:]*=np.cos(np.linspace(0,np.pi/2,f))[:,None]**2; y[:96]*=np.linspace(0,1,96)[:,None]; y*=.82/np.abs(y).max(); sf.write('/root/w/king_sample.wav',y,SR,subtype='PCM_16')
    ref,_=sf.read('/mnt/project-files/DUNGEON_One_More_Night_in_Kista_Loop.wav'); print('length',N/SR,'LUFS',mt.integrated_loudness(y)); print('menu ',[float(b) for b in bands(ref)])
    for n,a,b in(('old',0,k0),('turn',k0+2.35,d),('dance',d,d+24*Q2),('menu1',d+24*Q2,d+48*Q2),('menu2',d+48*Q2,d+72*Q2),('end',d+72*Q2,d+72*Q2+4)): z=y[int(a*SR):int(b*SR)]; print(n,'%.2f'%a,'LUFS %.1f'%mt.integrated_loudness(z),'crest %.1f'%(20*np.log10(np.abs(z).max()/np.sqrt((z**2).mean()))),[float(q) for q in bands(z)])
if __name__=='__main__':
    for n in sys.argv[1:]: sample() if n=='sample' else build(n)
