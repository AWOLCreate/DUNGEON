"""DUNGEON original mono effects. Rebuild with Blender's numpy-enabled interpreter."""
import wave
from pathlib import Path
import numpy as np
root=Path(__file__).resolve().parents[2]/'Assets/Resources/Resonance'
rng=np.random.default_rng(415)
rand=rng.uniform
sr=24000
sin=np.sin
exp=np.exp
pi=np.pi
def clock(d): return np.arange(round(sr*d))/sr
def band(t,f,width):
    freq=np.fft.rfftfreq(len(t),1/sr)
    form=exp(-.5*((freq-f)/width)**2)*np.minimum(1,freq/75)
    y=np.fft.irfft(np.fft.rfft(rng.normal(size=len(t)))*form,len(t))
    return y/y.std()
def osc(t,f):return sin(2*pi*np.cumsum(np.broadcast_to(f,t.shape))/sr)
def env(t,start,decay,rise=.002):
    u=np.maximum(0,t-start)
    return (1-exp(-u/rise))*exp(-u/decay)
def thud(t,f=120):
    return (osc(t,f*(.68+1.8*exp(-t*46)))+.8*band(t,f,52))*env(t,0,.056)+.46*band(t,940,950)*env(t,.003,.024)
def chime(t,f,tail=.13):
    return sum(osc(t,f*r)*env(t,0,tail/r**.65)/r**.8 for r in (1,1.51,2.68,4.21))
def wind(t,c):
    p=t/(t[-1]+1/sr)
    return (band(t,c,c*.65)*(1-p)+band(t,c*.38,c*.32)*p)*sin(pi*p)**2*exp(-2*p)
def foley(t,mat):
    hz={'Stone':181,'Dirt':98,'Wood':226,'Metal':344,'Gravel':175,'Grass':126,'Sand':143,'Water':206,'Hide':113,'Bone':423,'Coin':734,'Glass':1100}[mat]*rand(.9,1.08)
    y=thud(t,hz)
    if mat in ('Metal','Coin','Glass','Stone','Wood','Bone'):
        f=hz*dict(Metal=2.3,Glass=1.42,Coin=2.25,Stone=3.2,Wood=1.5,Bone=1.74)[mat]
        steel=mat in ('Metal','Coin','Glass')
        y+=chime(t,f,.13 if steel else .04)*(.83 if steel else .28)
        y+=np.roll(thud(t,hz*1.42),int(rand(.032,.068)*sr))*.38
    else:
        y*=.53
        c={'Dirt':1320,'Gravel':3100,'Sand':3930,'Grass':5700,'Water':1800,'Hide':712}[mat]
        grains=sum(env(t,rand(0,.14),rand(.002,.016),.0005) for _ in range(19))
        y+=band(t,c,c*.49)*grains*rand(.15,.32)
        if mat=='Water':
            for _ in range(10):
                a=rand(0,.15)
                y+=osc(t,rand(400,1360)*(1+11*np.maximum(0,t-a)))*env(t,a,.019)*.72
    return y
def voice(t,f,shape):
    p=t/t[-1]
    contour={'Alert':[.9,1.66,1.2,.91],'Hurt':[1.9,1.42,.92,.72],'Death':[1.54,1,.63,.44],'Idle':[.8,1,.89,.84],'Stun':[1.35,1.23,.8,.65]}.get(shape,[.68,.96,1.54,1.37])
    pitch=f*np.interp(p,[0,.18,.71,1],contour)*(1+.052*osc(t,31)+.032*band(t,14,8))
    source=sum(osc(t,pitch*i)/i**.52 for i in range(1,23))
    form=band(t,760,370)*.52+band(t,2010,680)*.16
    return np.tanh((source+form)*(.76+.26*osc(t,f*.39)))*sin(pi*p**.79)**.73
def emit(folder,name,d,fn,n=3):
    path=root/folder
    path.mkdir(parents=True,exist_ok=True)
    for i in range(n):
        t=clock(d)
        y=fn(t)
        y*=np.minimum(1,t*1450)*np.minimum(1,(t[-1]-t)*80)
        y*=min(.71/max(abs(y)),.144/np.std(y))
        assert np.std(y)>.008
        with wave.open(str(path/(name+'_'+str(i)+'.wav')),'wb') as out:
            out.setparams((1,2,sr,0,'NONE','not compressed'))
            out.writeframes((y*32767).astype('<i2').tobytes())
for m in 'Stone Dirt Gravel Wood Grass Metal Water Sand Hide Bone Coin Glass'.split():
    emit('Surfaces',m,.43,lambda t:foley(t,m),4)
for i,name in enumerate('Jab Cross Hook Uppercut Haymaker Cut ReturnCut Sweep Cleave'.split()):
    emit('Combat',name,[.107,.124,.162,.17,.212,.216,.235,.284,.31][i],lambda t:wind(t,rand(840,1630) if i<5 else rand(2250,2850))+.12*wind(t,290)+(.057*chime(t,1330) if i>=5 else 0))
for name,f in zip('Punch Slash Heavy Fatal Block Brace Release Break Palm Steel Draw Sheathe Equip Unequip Hurt Fall Land Jump Scuff Drop Trap Door Latch Cancel Full'.split(),[116,172,76,62,226,291,175,94,216,487,351,281,280,211,108,69,79,147,139,145,187,119,243,191,99]):
    def make(t):
        y=thud(t,f*rand(.92,1.06))
        if name in ('Heavy','Fatal','Fall','Break','Door','Land'):y+=np.roll(thud(t,f*1.44),1270)*.74
        if name in ('Slash','Punch','Hurt','Fatal','Palm','Break','Trap'):y+=band(t,2200,2100)*env(t,0,.038)
        if name in ('Slash','Steel','Draw','Sheathe','Trap','Equip','Latch','Block'):y+=chime(t,f*2.6,.46 if name=='Steel' else .115)
        if name in ('Draw','Sheathe','Door','Release','Jump','Scuff'):y+=wind(t,2400)*1.3
        if name=='Palm':y+=chime(t,739,.18)
        return y
    emit('Contact',name,1.31 if name=='Steel' else .44,make)
for name,f in zip('Cloth Scrape Slide CarveStart Harvest PackOpen PackClose Move Split Merge'.split(),[1070,3050,848,1950,1110,442,763,1210,1603,902]):
    emit('Foley',name,1.17 if name in ('Scrape','Slide') else .27,lambda t:band(t,f,f*.74)*(.66+.22*osc(t,3.42)+.12*osc(t,23))*(.78 if name=='Slide' else sin(pi*(t/t[-1]))**.7)+(.24*thud(t,182) if len(t)<sr else 0))
for species,base,actions in [('Scavenger',217,['Swing','Reverse','Overhead']),('Hound',109,['Bite','Lunge','Swipe']),('Brute',59,['Crush','Backhand','Smash','Drive'])]:
    for tag,d in [('Alert',.66),('Idle',.82),('Hurt',.26),('Stun',.57),('Death',1.27)]:
        emit(species,species+tag,d,lambda t:voice(t,base*rand(.94,1.08),tag))
    emit(species,species+'Step',.33,lambda t:thud(t,base*rand(1.09,1.4))+.38*foley(t,{'Scavenger':'Gravel','Hound':'Hide','Brute':'Stone'}[species]))
    for j,act in enumerate(actions):
        emit(species,act,[.28,.36,.51,.44][j],lambda t:voice(t,base*(.91+.16*j),act)+wind(t,570+j*432)*.62)
for name,notes in dict(Hover=[852],Select=[1180],Denied=[269,182],Pickup=[594,892],Rare=[741,1110,1479],Sale=[433,655,875],Quota=[440,550,659,880],Buy=[552,833,1105],Rest=[392,493,587],Travel=[294,440],Enter=[398,534],Leave=[530,396],Warning=[242,242],Revive=[323,484,646],Threshold=[392],Lost=[309,232,154]).items():
    emit('Signals',name,.106 if len(notes)==1 else .29*len(notes),lambda t:sum(np.roll(chime(t,f,.036 if len(notes)==1 else .15),j*2050) for j,f in enumerate(notes))+.18*thud(t,206),3 if len(notes)==1 else 1)
for name,f in [('Camp',435),('Guild',208),('Dungeon',127)]:
    def bed(t):
        y=band(t,f,f*.62)*(.55+.18*osc(t,.125))+.12*band(t,1570,582)+.18*band(t,84,29)
        for _ in range(25):
            a=rand(0,11.5)
            if name=='Camp':y+=band(t,3160,2041)*env(t,a,.031,.0004)*1.8
            if name=='Guild':y+=np.roll(foley(clock(12),'Wood' if rand()<.8 else 'Coin'),int(sr*a))*.89
            if name=='Dungeon':y+=osc(t,rand(635,1130)*(1+3*np.maximum(0,t-a)))*env(t,a,.09)*1.17
        return y
    emit('Beds',name,12,bed,1)
print(len(list(root.rglob('*.wav'))),'original cues')
