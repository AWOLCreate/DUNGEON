"""IRON COLOSSUS, the fight. Six closed loops in one sound; each stage of the second half is a step higher and busier."""
import sys,json,numpy as np,soundfile as sf
from functools import lru_cache
from multiprocessing import get_context
from luth import *; from brass import *; from mix import master,bands
from engine import eq,hall; from scipy import fft as sfft
A=[[(1.5,50),(.5,53),(2,57)],[(1.5,58),(.5,57),(2,53)],[(1.5,55),(.5,58),(2,62)],[(1.5,61),(.5,62),(2,57)],[(1.5,50),(.5,53),(2,57)],[(1.5,58),(.5,55),(2,63)],[(1,62),(1,58),(1,57),(1,61)],[(4,62)]]
Aturn=[(1,62),(1,58),(1,57),(1,61)]; Aopen=[(2,57),(1,61),(1,64)]
B=[[(2,69),(1,74),(1,76)],[(3,76),(1,72)],[(2,74),(1,77),(1,74)],[(3,72),(1,69)],[(2,70),(2,74)],[(1.5,77),(.5,76),(2,74)],[(2,79),(1,77),(1,75)],[(2,74),(2,73)]]
# chord -> root (bass, 31..42), three inner notes
C={'Dm':(38,(57,62,65)),'Bb':(34,(58,62,65)),'Gm':(31,(55,58,62)),'A':(33,(57,61,64)),'Eb':(39,(58,63,67)),'Am':(36,(57,60,64)),'F':(33,(57,60,65)),'DmF':(41,(57,62,65)),'BbmDb':(37,(58,61,65)),'FC':(36,(57,60,65)),'Bo':(35,(56,59,62)),'As':(33,(57,62,64)),'C':(36,(55,60,64))}
CA=[('Dm',),('Bb',),('Gm',),('A',),('Dm',),('Eb',),('Gm','A'),('Dm',)]; CAo=CA[:7]+[('A',)]; CB=[('Dm',),('Am',),('Bb',),('F',),('Gm',),('DmF',),('Eb',),('As','A')]; CC=[('Dm',),('BbmDb',),('FC',),('Bo',),('Bb',),('Eb',),('As',),('A',)]
RIFF=(((0,38,.7),(.75,38,.5),(1.5,41,.9),(2.5,39,1.3)),((0,38,.7),(.75,38,.5),(1.5,44,.9),(2.5,43,.7),(3.25,41,.7)))
Bd=curve(8); Bd2=curve(14)
R=lambda s:np.random.default_rng(s)
q1=lambda v:round(float(np.clip(v,.1,1.1)),1)
@lru_cache(None)
def c_chug(m,v,d,k): return chug(m,v,R(1000+m*7+k),Bd if m<50 else Bd2,d=d)
@lru_cache(None)
def c_tai(v,f,T,k): return taiko(v,R(50+k),f,T)
@lru_cache(None)
def c_plk(m,v,T,k): return pluck(m,v,R(3000+m*5+k),T=T,pos=.2,body=Bd2)
@lru_cache(None)
def c_iron(m,v,T,k): return iron(m,v,R(70+k),T=T)
@lru_cache(None)
def c_snare(v,k):
    r=R(400+k); L=int(.42*SR); t=np.arange(L)/SR; X=np.fft.rfft(r.normal(size=(L,2)),axis=0); F=np.fft.rfftfreq(L,1/SR)[:,None]; X*=1/np.sqrt(1+(900/np.maximum(F,1))**4)/np.sqrt(1+(F/5200)**6); n=np.fft.irfft(X,L,axis=0); n/=n.std()
    b=sum(a*np.sin(2*np.pi*f*(1+.25*np.exp(-t/.01))*t)*np.exp(-t/d) for f,a,d in((176,1.,.055),(287,.6,.04),(410,.35,.03))); y=b[:,None]*.9+n*(.42*np.exp(-t/.05)+.10*np.exp(-t/.13))[:,None]*(.5+.5*v); y=np.tanh(y*1.3); y[:30]*=np.linspace(0,1,30)[:,None]; y[-1500:]*=np.linspace(1,0,1500)[:,None]; return y*v**1.3
@lru_cache(None)
def c_hat(v,k):
    r=R(500+k); L=int(.09*SR); t=np.arange(L)/SR; X=np.fft.rfft(r.normal(size=(L,2)),axis=0); F=np.fft.rfftfreq(L,1/SR)[:,None]; X*=1/np.sqrt(1+(3800/np.maximum(F,1))**6)/np.sqrt(1+(F/8500)**6); y=np.fft.irfft(X,L,axis=0); y/=y.std(); return y*np.exp(-t/.016)[:,None]*v*.2
class Piece:
    def __init__(s,name,bars,bpm,key=0,loop=True): s.name=name; s.q=60/bpm; s.N=int(round(bars*4*s.q*SR)); s.key=key; s.loop=loop; s.S={}; s.jobs=[]; s.L={k:[] for k in('tune','hi','low','mid0','mid1','men0','men1','men2','top','bow','drone')}; s.r=R(sum(map(ord,name))); s.n=0
    def add(s,k,y,t,g=1.,pan=0.):
        b=s.S.setdefault(k,np.zeros((s.N,2))); y=y if y.ndim==2 else np.repeat(y[:,None],2,1); y=y*g*[np.sqrt(1-pan),np.sqrt(1+pan)]; i=int(round(t*SR))
        if s.loop: i%=s.N
        while len(y) and i<s.N:
            n=min(len(y),s.N-i); b[i:i+n]+=y[:n]; y=y[n:]; i=0
            if not s.loop: break
    def k(s,n=4): s.n+=1; return int(s.r.integers(n))
    def note(s,part,beat,d,m,v): s.L[part].append((beat*s.q,d*s.q,m+s.key,v))
    def tune(s,part,bar,line,v,up=0,speed=1.,at=0.):
        b=bar*4.+at
        for d,m in line: s.note(part,b,d/speed*(.97 if d>=1 else .88),m+up,v*(1 if d>=1 else .88)); b+=d/speed
    # ---- drums
    def tai(s,b,v,f,T=.9): s.add('drum',c_tai(q1(v),f,T,s.k()),b*s.q+(abs(s.r.normal(0,.002)) if b else 0))
    def sn(s,b,v): s.add('snare',c_snare(q1(v),s.k(5)),b*s.q+abs(s.r.normal(0,.002)),1,.08)
    def groove(s,bar,level,v=1.,fill=0):
        b=bar*4
        if level==1:   # first half of the fight, slow and heavy
            for o,w,f in((0,1.,52),(1.5,.6,62),(2,.9,52),(3,.62,62),(3.75,.62,72)): s.tai(b+o,w*v,f,1.2 if f<60 else .8)
        if level>=2:
            K={2:((0,1.),(1.5,.8),(2.5,.86)),3:((0,1.),(1,.8),(1.75,.7),(2,.9),(3,.8),(3.5,.72)),4:((0,1.),(.75,.7),(1,.86),(1.75,.7),(2,.96),(2.75,.7),(3,.88),(3.5,.8))}[level]
            for o,w in K: s.tai(b+o,w*v,54,.75)
            for o in {2:(1,3),3:(1,3),4:(.5,1.5,2.5,3.5)}[level]: s.sn(b+o,.95*v if level<4 else (.95 if o%2==1.5 else .8)*v)
            for o in {2:(3.75,),3:(.75,2.25,2.75,3.75),4:(.25,1.25,2.25,3.25,3.75)}[level]: s.sn(b+o,.38*v)
            T={2:(.5,.75,1.75,2.25,3.5,3.75),3:[x/4 for x in range(16) if x%4],4:[x/4 for x in range(16)]}[level]
            for o in T: s.tai(b+o,(.42 if o*4%2 else .54)*v+(.12 if level==4 and o in(.75,1.5,2.75,3.25) else 0),(84,72,72,84)[int(o*4)%4],.45)
            for x in range(8 if level==2 else 16): o=x/2 if level==2 else x/4; s.add('hat',c_hat(q1(.9 if (o*2)%2==1 else .55),s.k(6)),(b+o)*s.q+abs(s.r.normal(0,.0025)),1,-.25)
            for o in(1,3): s.add('iron',c_iron(62+s.key,.9,1.4,s.k(3)),(b+o)*s.q,.9,.3)
        if fill:       # fill beats at the end of the bar
            n=int(fill*4)
            for j in range(n): s.tai(b+4-fill+j/4,.55+.45*j/n,(84,84,72,72,62,62,54,54)[min(7,j*8//n)],.5); (j%2 or level>=3) and s.sn(b+4-fill+j/4,.35+.5*j/n)
    def crash(s,bar,v=1.): s.add('crash',crash(v,R(bar)),bar*4*s.q)
    def rise(s,bar,beats,v=1.): d=beats*s.q; s.add('crash',rise(d,R(bar+9))*.2*v,(bar*4-beats)*s.q)
    def run(s,bar,beats,lo,v=.8,n=4):
        """strings race up the scale into the bar"""
        sc=[0,2,3,5,7,8,11]; N=int(beats*n)
        for j in range(N):
            o,i=divmod(j,7); m=lo+12*o+sc[i]+s.key; t=(bar*4-beats+j/n)*s.q
            for u in(0,12): s.add('runs',c_chug(m+u,q1(v*(.6+.4*j/N)),.09,s.k(3)),t+.002*u/12,.9,-.2+.03*u)
    # ---- strings that never stop
    def drive(s,bar,ch,v,style,lyre=True):
        """style 0: quiet pulse; 1: slow heavy; 2: sixteenths with accents; 3: gallop, every sixteenth, moving line; 4: gallop in octaves with chord figure on top"""
        acc={0:1.,3:.86,6:.92,8:.95,11:.84,14:.88}
        for x in range(16):
            r,tr=C[ch[int(x/16*len(ch))]]; m=r if r>=36 else r+(12 if r<33 and style>=3 else 0); m+=s.key; t=(bar*4+x/4)*s.q; w=acc.get(x,.62)*v
            if style==0 and x not in(0,3,6,8,11,14): continue
            if style==1 and x%4==1: continue
            if style==2 and x%8==5: continue
            if style>=3: m+={3:0,6:12,7:7,11:12,14:10 if ch[0].endswith('m') else 12,15:7}.get(x,0)
            d={0:.12,1:.16,2:.10,3:.085,4:.085}[style]; s.add('chug',c_chug(m,q1(w),d,s.k()),t+(abs(s.r.normal(0,.002)) if t else 0),1.,.18); s.add('chug',c_chug(m+12,q1(w*.8),d,s.k()),t+.004,.7,-.18)
            if style==4: s.add('runs',c_chug(tr[(0,1,2,1,2,0,1,2)[x%8]]+12+s.key,q1(w*.75),.08,s.k()),t+.003,.75,-.25)
            if style==3: s.add('runs',c_chug(tr[(0,2,1,2)[x%4]]+s.key,q1(w*.7),.08,s.k()),t+.003,.7,-.25)
            if lyre and style>=2: s.add('lyre',c_plk(tr[(0,1,2,1)[x%4]]+(12 if x in(3,8,14) else 0)+s.key,q1(.62 if x in acc else .4),1.7,s.k(3)),t+abs(s.r.normal(0,.003)),.6,-.3)
    def lows(s,bar,ch,v,style):
        b=bar*4
        if len(ch)==2: s.note('low',b,1.9,C[ch[0]][0],v); s.note('low',b+2,1.9,C[ch[1]][0],v); return
        r=C[ch[0]][0]; r=r if r>=33 or style==9 else r
        for o,d,w in {1:((0,1.4,1),(1.5,.45,.85),(2,1.9,1)),2:((0,.7,1),(.75,.6,.85),(1.5,.5,.95),(2,1.8,1)),3:((0,.6,1),(.75,.5,.9),(1.5,.45,.95),(2,.6,1),(2.75,.5,.9),(3.5,.45,1.))}[style]: s.note('low',b+o,d,r+(12 if r<33 else 0),v*w)
    def pads(s,bar,ch,v,style):
        """inner horns: 1 held; 2 pushes; 3 off-beat stabs all the way through"""
        for j,c in enumerate(ch):
            tr=C[c][1]; L=4/len(ch); b=bar*4+j*L
            for k in(0,1):
                if style==1: s.note(f'mid{k}',b,L*.95,tr[k],v)
                elif style==2: s.note(f'mid{k}',b,.45,tr[k],v); L>2 and s.note(f'mid{k}',b+1.5,.4,tr[k],v); s.note(f'mid{k}',b+(2 if L>2 else .75),1.2 if L>2 else 1.1,tr[k],v)
                else: [s.note(f'mid{k}',b+o,.32,tr[k]+(12 if k==0 else 0),v) for o in(.5,1.5,1.75,2.5,3.25,3.5) if o<L]
    def choir(s,bar,ch,v):
        for j,c in enumerate(ch):
            L=4/len(ch); tr=C[c][1]
            for k in range(3): s.note(f'men{k}',bar*4+j*L,L*.99,tr[k]-(12 if k==0 else 0),v)
    def riff(s,bar,v,hi=False):
        for i in range(1):
            for o,m,d in RIFF[bar%2]:
                b=bar*4+o; s.note('low',b,d,m,v); s.note('mid0',b,d,m+12,v*.96); s.note('mid1',b,d,m+19 if m in(38,43) else m+12,v*.9); s.note('tune',b,d,m+12,v*.95); hi and s.note('hi',b,d,m+24,v*.8)
def s1():
    p=Piece('s1',12,60); 
    for i in range(12):
        ch=('Dm',) if i<4 else CA[i-4]; b=i*4; p.drive(i,ch,.46+.012*i,0); 
        p.tai(b,.72,52,1.3); p.tai(b+2.75,.42,62,.8); i%2 and p.tai(b+3.5,.46,62,.8); p.add('iron',c_iron(62,.8,2.4,p.k(3)),(b+3)*p.q,1,.3)
        p.note('drone',b,4 if len(ch)==1 else 2,C[ch[0]][0],.6); len(ch)==2 and p.note('drone',b+2,2,C[ch[1]][0],.6)
        x=0
        for d,m in (A[i-4] if i>=4 else ([(1.5,50),(.5,53),(2,57)],[(4,50)],[(1.5,50),(.5,53),(2,58)],[(2,57),(2,49)])[i]): p.add('lyre',c_plk(m,.8 if i<4 else .7,5.,p.k(3)),(b+x)*p.q,.9,-.2); x+=d
        if i>=4: p.tune('tune',i,A[i-4],.50+.01*i)
        if i>=8: p.lows(i,ch,.46,1); p.pads(i,ch,.40,1)
    return p
def s2():
    p=Piece('s2',12,60); ln=B+[[(1.5,65),(.5,69),(2,74)],[(1.5,73),(.5,70),(2,65)],[(1.5,69),(.5,72),(2,77)],[(2,76),(2,73)]]
    ch=CB+[('Dm',),('BbmDb',),('FC',),('As','A')]
    for i in range(12):
        c=ch[i]; b=i*4; late=i>=8
        p.tai(b,.66+.02*i,52,1.3); p.tai(b+3.5,.44,62,.8); late and [p.tai(b+o,.5+.05*(i-8),62,.8) for o in(1.5,2,3.75)]
        for x in range(8): cc=c[int(x/8*len(c))]; r,tr=C[cc]; p.add('lyre',c_plk((r+12 if r<38 else r,tr[0],tr[1],tr[2],tr[1]+12,tr[2],tr[1],tr[0])[x],.58 if x%4 else .72,4.,p.k(3)),(b+x/2)*p.q+abs(p.r.normal(0,.006)),.8,-.25)
        for j,cc in enumerate(c): p.note('drone',b+j*4/len(c),4/len(c),C[cc][0],.62+.015*i)
        p.tune('bow',i,ln[i],.72+.02*i); p.choir(i,c,.5+.025*i)
        if i>=4: p.pads(i,c,.36+.035*(i-4),1)
        if late: p.drive(i,c,.50+.06*(i-8),1); p.lows(i,c,.5+.07*(i-8),1); p.tune('tune',i,[(d,m-12) for d,m in ln[i]],.55+.07*(i-8))
    p.rise(12,3,.7); return p
def s3():
    p=Piece('s3',12,60); order=[0,1,2,3,4,5,6,7,4,5,6,8]
    for i,k in enumerate(order):
        c=CA[k] if k<8 else ('A',); v=.84+.012*i; l=A[k] if k<8 else Aopen
        p.groove(i,1,1.,2 if i in(7,) else 4 if i==11 else 0); p.drive(i,c,v,1); p.lows(i,c,v,1); p.pads(i,c,v*.9,1); p.tune('tune',i,l,v); x=0
        for d,m in l: p.add('lyre',c_plk(m,.9,5.,p.k(3)),(i*4+x)*p.q,.7,-.25); x+=d
        for o,w in((1,.8),(3,1.)): p.add('iron',c_iron(62,w,2.3,p.k(3)),(i*4+o)*p.q,1,.3)
        if i>=8: p.tune('hi',i,l,v*.86,12)
        if i>=4: p.choir(i,c,.6+.02*i)
    p.crash(0,.9); p.crash(8,.8); p.rise(8,2,.8); p.rise(12,4,1.); return p
def s4():
    p=Piece('s4',24,120)
    for i in range(24):
        f=1 if i in(3,19) else 2 if i==11 else 4 if i in(15,23) else 0; p.groove(i,2,1.,f)
        if i<4 or 12<=i<16: p.riff(i,1. if i>=12 else .97,i>=12); p.drive(i,('Dm',),.95,2)
        else:
            k=(i-4)%8 if i<12 else i-16; c=(CA if i<12 else CAo)[k]; l=A[k] if not(i==23) else Aopen; p.tune('tune',i,l,.97); (i>=16 or k>=4) and p.tune('hi',i,l,.86,12); p.drive(i,c,.95,2 if i<16 else 3); p.lows(i,c,.96,2); p.pads(i,c,.86,2 if i<16 else 3); i>=16 and p.choir(i,c,.7)
    for b in(0,4,12,16): p.crash(b,1.)
    for b in(12,16,24): p.rise(b,4,1.); 
    p.run(16,2,62); p.run(24,4,50); return p
DIM=[[(1.5,57),(.5,62),(2,65)],[(1.5,58),(.5,61),(2,65)],[(1.5,60),(.5,65),(2,69)],[(1.5,59),(.5,62),(2,68)],[(1.5,62),(.5,65),(2,70)],[(1.5,63),(.5,67),(2,70)],[(1.5,62),(.5,64),(2,69)],[(1.5,61),(.5,64),(2,69)]]
def s5():
    p=Piece('s5',24,120,2)
    for i in range(24):
        f=1 if i in(3,11,19) else 2 if i==7 else 4 if i in(15,23) else 0; p.groove(i,3,1.,f); k=i%8
        if i<8:        # the charge: the hammer call at double speed, thrown between low and high horns, over a sinking bass
            c=CC[k]; p.tune('tune',i,DIM[k],1.0,0,2.); p.tune('hi',i,DIM[k],.92,12 if k<4 else 7 if 0 else 12,2.,2.); p.drive(i,c,.98,3); p.lows(i,c,1.,3); p.pads(i,c,.88,3)
        elif i<16: c=CB[k]; p.tune('hi',i,B[k],.95); p.tune('tune',i,B[k],.98,-12); p.drive(i,c,.98,4); p.lows(i,c,.98,3); p.pads(i,c,.84,3); p.choir(i,c,.8)
        else: c=CAo[k]; l=A[k] if k<7 else Aopen; p.tune('tune',i,l,1.0); p.tune('hi',i,l,.92,12); p.drive(i,c,1.,4); p.lows(i,c,1.,3); p.pads(i,c,.9,3); p.choir(i,c,.8)
    for b in(0,8,16,20): p.crash(b,1.)
    for b in(8,16,24): p.rise(b,4,1.)
    p.run(8,2,62); p.run(16,4,50); p.run(20,1,69); p.run(24,4,50); return p
def s6():
    p=Piece('s6',24,120,3)
    for i in range(24):
        f=1 if i in(3,11,17,21) else 2 if i in(7,19) else 4 if i in(15,23) else 0; p.groove(i,4,1.,f); k=i%8
        if i<8: c=CAo[k]; l=A[k] if k<7 else Aopen; p.tune('tune',i,l,1.03); p.tune('hi',i,l,.98,12); p.tune('top',i,l,.95,12); up=0
        elif i<16: c=CB[k]; p.tune('hi',i,B[k],1.); p.tune('tune',i,B[k],1.02,-12); p.tune('top',i,B[k],1.); up=0
        else:          # the whole tune in half the time, twice, the second time a step up: no breath left in it
            j=(i-16)%4; up=2 if i>=20 else 0; c=CA[2*j]+CA[2*j+1] if j<3 else ('Gm','A'); l=A[2*j]+A[2*j+1]
            if j==3: l=[(1,62),(1,58),(1,67),(1,62),(2,64),(2,61)]
            if i==23: up=0
            p.key+=up; p.tune('tune',i,l,1.05,0,2.); p.tune('hi',i,l,1.,12,2.); p.tune('top',i,l,.95,12,2.)
        p.drive(i,c,1.03,4); p.lows(i,c,1.02,3); p.pads(i,c,.95,3); p.choir(i,c,.95)
        if i>=16: p.key-=up
    for b in range(0,24,4): p.crash(b,1.05)
    for b in(8,16,20,24): p.rise(b,4,1.)
    p.run(4,1,69); p.run(8,4,50); p.run(16,4,50); p.run(20,2,62); p.run(24,4,50); return p
def sw(name,big):                       # the hit is 1.0 s in; no pitch, so it fits any key
    p=Piece(name,3,120,loop=False); p.add('crash',rise(1.,R(5))*.26,0); [p.tai(1.+j/4,.45+.1*j,(84,84,72,62)[j%4] if j<4 else 54,.5) for j in range(4)] if big else [p.tai(1.5+j/4,.5+.1*j,(84,72)[j],.5) for j in range(2)]
    p.tai(2,1.,48,1.7); p.add('crash',crash(1.1 if big else .8,R(6),3.6),1.); p.add('iron',c_iron(50,1.,4.,0),1.,.8,.2); return p
def restart():                          # boots land at 6.8 s
    p=Piece('restart',5,120,loop=False); q=2.
    for m,t0 in((69,1.2),(74,2.4),(76,3.8)): p.L['top'].append((t0,6.7-t0,m,.75))
    p.L['bow'].append((.8,3.0,62,.45)); p.L['bow'].append((3.8,2.9,61,.7))
    for j,m in enumerate((57,58,61,64)): p.L['hi'].append((4.8+j*.5,.5 if j<3 else .45,m+5 if 0 else m+12,.35+.17*j))
    p.add('crash',rise(3.,R(3))*.3,3.8); [p.tai((5.3+j*.125)*q,.25+.06*j,84 if j<6 else 72,.45) for j in range(12)]; return p
def death():                            # F minor, from the last stage: two blows, then the hammer comes down for good
    p=Piece('death',7,120,3,loop=False); H=((0,1.9,'Eb'),(2,1.9,'A'),(4,9.,'Dm'))
    for t,d,c in H:
        r,tr=C[c]; e=.5*d if t<4 else 4.; tt=t*.75; e=d*.75 if t<4 else 4.6
        p.L['low'].append((tt,e,r+3,1.02)); [p.L[f'mid{k}'].append((tt,e,tr[k]+3,.95)) for k in(0,1)]; [p.L[f'men{k}'].append((tt,e+.8*(t==4),tr[k]+3-(12 if k==0 else 0),.95)) for k in range(3)]
        p.tai(tt*2,1.,48,1.8); p.add('crash',crash(1.,R(int(t)),4.),tt); p.add('iron',c_iron(53,1.,4.5,0),tt,1,.2)
    for t,d,m in((0,1.1,58),(1.12,.36,55),(1.5,.75,57),(2.25,.72,61),(3.,4.6,62)): p.L['tune'].append((t,d,m+3,1.04)); p.L['hi'].append((t,d,m+15,.95)); p.L['top'].append((t,d,m+15,.9))
    [p.tai((2.5+j*.125)*2,.6+.1*j,62,.5) for j in range(4)]; return p
#      ref dB wet  hp  lp   bells
MX={'tune':(-15,-7,95,9000,()),'hi':(-18,-6,200,8000,((2800,-1.5,.6),)),'low':(-17,-9,48,7000,()),'mid':(-19.5,-7,95,7000,()),'top':(-20,-2,220,8000,((3000,-2,.6),)),'men':(-22,-2,120,7000,()),'bow':(-16,-4,120,8500,((3000,-2.,.6),)),'drone':(-19,-9,30,5000,()),'sub':(-25,-30,30,220,()),
'chug':(-18,-13,58,6500,((280,-1.5,.6),)),'runs':(-22.5,-9,170,8000,()),'lyre':(-24,-8,120,10000,()),'drum':(-15.5,-11,42,9000,((95,-1.5,.5),(330,-2,.6),(2600,8,1.))),'snare':(-22,-9,120,7500,((3500,-1.5,.6),)),'hat':(-39,-14,2500,9500,()),'iron':(-31,-5,250,6000,()),'crash':(-29,-6,300,8000,())}
ADJ={'s1':dict(lyre=6,tune=-1,drone=1,drum=-2),'s2':dict(lyre=5,tune=-3,drum=-3,men=2,chug=-2),'s4':dict(snare=0),'s5':dict(snare=1,runs=1),'s6':dict(snare=1.5,runs=1.5,men=2,top=2,hi=1)}
def jobs(p):
    J=[]; W=p.N/SR+(1.5 if p.loop else 0)
    def sec(bus,part,n,g,pan,w,**k):
        nt=sorted(p.L[part])
        if nt:
            for i in range(n): J.append((bus,g/np.sqrt(n),pan+w*(2*i/max(1,n-1)-1),brass,([(t+(.004*i if t>.01 else 0),d,m,v) for t,d,m,v in nt],W),k))
    sec('tune','tune',5,1.,-.12,.35,push=1.,dark=3800,scoop=.45,rip=1.4); sec('hi','hi',3,1.,.15,.2,push=.85,dark=3600,bell=800,scoop=.4,rip=1.); sec('low','low',3,1.,.1,.2,push=1.25,dark=3000,bell=300); sec('mid','mid0',2,1.,.25,.15,push=1.05,dark=3400,bell=420); sec('mid','mid1',2,1.,.05,.15,push=1.05,dark=3400,bell=420)
    ln=lambda bus,g,pan,nt,b,**k: nt and J.append((bus,g,pan,lambda n,T,r,**kw:line(n,T,r,b,**kw),(sorted(nt),W),k))
    if p.L['low']: ln('sub',1.,0,[(t,d,m-12,v*.9) for t,d,m,v in p.L['low']],lambda f:0*f,vib=0,bright=.25,noise=0,attack=.03,glide=.03,nh=6,tilt=1.2)
    r=R(9)
    for x in range(9): ln('men',.5,r.uniform(-.5,.5),[(t+r.uniform(0,.03),d,m,v*.8) for t,d,m,v in p.L[f'men{x%3}']],curve(70+x,depth=2.5),vib=r.uniform(8,16),rate=r.uniform(4.6,5.6),bright=1.1,noise=.012,attack=.09,glide=.05,formant=OH,tilt=.65,nh=40)
    AH=vowel(((760,110,1.),(1180,140,.6),(2750,220,.16),(3400,300,.07)))
    top=p.L['top']; poly=p.name=='restart'
    for x in range(6): ln('top',.5,r.uniform(-.45,.45),[(t+r.uniform(0,.03),d,m,v*.85) for t,d,m,v in (top[x%3:x%3+1] if poly else top)],curve(170+x,depth=2.5),vib=r.uniform(14,26),rate=r.uniform(5.,5.9),bright=1.2,noise=.014,attack=.8 if poly else .07,glide=.05,formant=AH,tilt=.6,nh=24)
    ln('bow',1.,-.05,p.L['bow'],curve(44,depth=6),vib=15,rate=5.2,bright=1.,noise=.016,glide=.042); p.L['bow'] and ln('bow',.6,.12,[(t+.01,d,m-12,v*.85) for t,d,m,v in p.L['bow']],curve(57,depth=6),vib=11,rate=4.8,bright=.8,noise=.016,glide=.05)
    ln('drone',1.,0,p.L['drone'],Bd,vib=5,rate=4.3,bright=.42,noise=.02,attack=.5,glide=.1,nh=40); return J
def work(i): b,g,pan,fn,a,k=JB[i]; return fn(*a[:2],R(300+i),**k).astype('f4')
def mix(p):
    P=0 if p.loop else 3*SR; n=p.N+P; IR=hall(n,9); tot=0
    if p.name in('s4','s5','s6'):      # the beat pushes the held sound aside for an instant
        t=np.arange(p.N)/SR%.5; g=1-(.22 if p.name=='s4' else .32)*np.exp(-t/.07)*np.clip(t/.004,0,1)
        for k in('men','sub','low','mid','runs','top'):
            if k in p.S: p.S[k]=p.S[k]*g[:,None]
    for k,x in p.S.items():
        ref,w,hp,lp,b=MX[k]; ref+=ADJ.get(p.name,{}).get(k,0); x=np.concatenate([x,np.zeros((P,2))]) if P else x; act=np.abs(x).max(1)>1e-3
        if not act.any(): continue
        X=sfft.rfft(x,axis=0,workers=2)*eq(n,hp,lp,b); y=sfft.irfft(X,n,axis=0,workers=2); X*=10**((ref-20*np.log10(np.sqrt((y[act]**2).mean())))/20); tot=tot+X*(1+10**(w/20)*IR)
    x=sfft.irfft(tot*eq(n,38,14000,((720,-.8,.35),)+(((330,-2.6,.6),) if p.name=='s2' else ())),n,axis=0)[:p.N+P]; m=x.mean(1); s=(x[:,0]-x[:,1])/2; F=np.fft.rfftfreq(n,1/SR); s=sfft.irfft(sfft.rfft(s,n)*(.9*(1-.9/(1+(F/130)**3))),n); return np.stack([m+s,m-s],1)
def finish(p,x):
    if p.loop: x=x*10**(-13/20)/np.sqrt((x**2).mean()); x=np.tanh(x*1.15)/1.15; y,g=master(x,-14.,thr=-13,ratio=2.,ceil=.88)
    else: x=x*.9/np.abs(x).max(); y=np.tanh(x*1.6)/1.6; f=2*SR; y[-f:]*=np.cos(np.linspace(0,np.pi/2,f))[:,None]**2; y[:96]*=np.linspace(0,1,96)[:,None]
    return y*.82/np.abs(y).max()
if __name__=='__main__':
    import os,time; t=time.time(); nm=sys.argv[1]; p={'sw1':lambda:sw('sw1',0),'sw2':lambda:sw('sw2',1)}.get(nm) or globals()[nm]; p=p(); JB=jobs(p)
    if JB:
        with get_context('fork').Pool(min(int(os.environ.get('W','4')),len(JB))) as P: O=P.map(work,range(len(JB)),1)
        for (b,g,pan,*_),y in zip(JB,O): p.add(b,y,0,g,pan)
    np.savez(f'/root/w/f_{nm}.npz',**{k:v.astype('f4') for k,v in p.S.items()}); y=finish(p,mix(p)); sf.write(f'/root/w/f_{nm}.wav',y,SR,subtype='PCM_24')
    import pyloudnorm as pl; print(nm,round(len(y)/SR,2),'s LUFS %.1f'%pl.Meter(SR).integrated_loudness(y),'seam %.3f'%np.abs(y[0]-y[-1]).max(),[float(b) for b in bands(y)],'%.0fs'%(time.time()-t))
