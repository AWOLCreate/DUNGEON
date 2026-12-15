"""Phase X: original synthesised cues for the Hollowdeep creatures. 48 kHz mono.

Uses the oscillator and noise helpers from PhaseIV/foley.py without re-rendering that library.
Run with Blender's numpy-enabled interpreter:  python.exe Art/PhaseX/Hollowdeep/Creatures/creature_audio.py [Crystalback ...]
"""
import sys
from pathlib import Path
source=Path(__file__).resolve().parents[3]/'PhaseIV'/'foley.py'
head=source.read_text().split('\nfor m in ')[0]
head=head.replace('sr=24000','sr=48000').replace("parents[2]","parents[2]")
exec(compile(head,str(source),'exec'))
root=Path(__file__).resolve().parents[4]/'Assets/Resources/Resonance'
want=set(sys.argv[1:]) or {'Crystalback'}
def grind(t,f,grit=.6):
    # Stone on stone: a low rumble with a rattle of grit through it.
    grains=sum(env(t,rand(0,t[-1]),rand(.004,.02),.0006) for _ in range(28))
    return band(t,f,f*.7)*(.6+.4*osc(t,7.3))+grit*band(t,2600,1700)*grains
def ring(t,f,tail=.5):
    # Crystal: bright inharmonic partials that hang.
    return sum(osc(t,f*r)*env(t,0,tail/r**.4)/r**.6 for r in (1,2.32,3.87,5.41))
if 'Crystalback' in want:
    base=72
    for tag,d in [('Alert',.9),('Idle',1.1),('Hurt',.32),('Stun',.7),('Death',1.6)]:
        emit('Crystalback','Crystalback'+tag,d,lambda t:voice(t,base*rand(.92,1.06),tag)*.8+.5*grind(t,180,.3)+(.12*ring(t,rand(1250,1400),.6) if tag in ('Alert','Death') else 0))
    emit('Crystalback','CrystalbackStep',.42,lambda t:thud(t,rand(52,62))*1.3+.35*foley(t,'Stone')+.08*ring(t,rand(1800,2100),.15),4)
    emit('Crystalback','Headbutt',.45,lambda t:voice(t,base*1.1,'Alert')*.5+wind(t,620)*.6+.4*np.roll(thud(t,70),int(sr*.2)))
    emit('Crystalback','Charge',.9,lambda t:voice(t,base*.9,'Charge')*.6+grind(t,140,.8)*.8+wind(t,480)*.5)
    emit('Crystalback','Tailsweep',.55,lambda t:wind(t,rand(380,460))*1.1+.25*ring(t,rand(1500,1650),.3)+.3*grind(t,220,.4))
    emit('Crystalback','Quake',1.1,lambda t:voice(t,base*.85,'Alert')*.45+np.roll(thud(t,44)*1.6+grind(t,110,1)*.9+.35*ring(t,rand(900,1000),.8),int(sr*.45)))
    emit('Crystalback','Bristle',.8,lambda t:grind(t,260,.9)+.5*sum(np.roll(ring(t,rand(1700,2600),.25),int(sr*rand(.05,.5))) for _ in range(4)))
    emit('Crystalback','CrystalBreak',.7,lambda t:ring(t,rand(1500,1800),.35)*1.1+band(t,4200,2600)*env(t,0,.05)*1.4+.5*thud(t,140))
    emit('Crystalback','Graze',.6,lambda t:grind(t,320,1.2)+.25*thud(t,rand(90,110)))
def click(t,rate,f=2400):
    # A rapid dry clicking: the Burrower's frills.
    clicks=sum(env(t,a,.004,.0003) for a in np.arange(0,t[-1],1/rate)+rand(0,.01))
    return band(t,f,f*.5)*clicks
if 'Burrower' in want:
    base=190
    for tag,d in [('Alert',.7),('Idle',.9),('Hurt',.24),('Stun',.6),('Death',1.3)]:
        emit('Burrower','Burrower'+tag,d,lambda t:voice(t,base*rand(.9,1.1),tag)*.45+click(t,rand(22,30) if tag!='Idle' else rand(8,12))*.9+.2*band(t,600,300))
    emit('Burrower','BurrowerStep',.25,lambda t:thud(t,rand(110,140))*.6+.5*foley(t,'Dirt')+.2*click(t,40,3200),4)
    emit('Burrower','Spring',.42,lambda t:voice(t,base*1.2,'Alert')*.5+wind(t,rand(900,1100))*.8+.4*click(t,45))
    emit('Burrower','Rake',.32,lambda t:wind(t,rand(1500,1800))+.4*band(t,3800,2000)*env(t,.12,.03))
    emit('Burrower','Creep',.6,lambda t:grind(t,420,1.1)*.7+.5*click(t,18)+wind(t,700)*.4)
    emit('Burrower','Erupt',.7,lambda t:grind(t,160,1.4)+thud(t,60)*.9+voice(t,base,'Alert')*.4)
    emit('Burrower','Maul',.6,lambda t:voice(t,base*.8,'Hurt')*.4+np.roll(thud(t,58)*1.3+wind(t,500)*.5,int(sr*.25)))
    emit('Burrower','Dig',1.2,lambda t:grind(t,300,1.6)+.4*sum(np.roll(thud(t,rand(80,120)),int(sr*a)) for a in (.05,.3,.55,.8)))
def servo(t,f0,f1,dur):
    # An electric-free whine: a geared drive spinning up or down.
    f=f0+(f1-f0)*np.clip(t/dur,0,1)
    return (osc(t,f)*.5+osc(t,f*2.01)*.3+osc(t,f*3.03)*.15)*env(t,0,dur*.8,dur*.1)
def clank(t,f=330,at=0):
    # Iron on iron: a thud with long metallic partials.
    return np.roll(thud(t,f*.4)*.8+sum(osc(t,f*r)*env(t,0,.35/r**.3)/r**.7 for r in (1,2.76,5.4,8.93))*.6,int(sr*at))
def furnace(t,depth=1):
    # A banked fire: low roar under a crackle.
    crack=sum(env(t,a,.006,.0005) for a in np.arange(0,t[-1],rand(.03,.07))+rand(0,.02))
    return band(t,90*depth,70)*1.1+band(t,400,300)*.3+band(t,3000,1500)*crack*.25
def steam(t,start=0,decay=.5):
    return band(t,5200,3800)*env(t,start,decay,.02)
if 'Sentinel' in want:
    emit('Sentinel','SentinelIdle',1.2,lambda t:furnace(t)*.5+servo(t,rand(110,130),rand(110,130),1.2)*.08)
    emit('Sentinel','SentinelAlert',.9,lambda t:servo(t,90,340,.6)*.6+steam(t,.15,.5)*.6+clank(t,rand(300,360),.55))
    emit('Sentinel','SentinelHurt',.5,lambda t:clank(t,rand(380,460))*1.1+steam(t,0,.2)*.3)
    emit('Sentinel','SentinelStun',1,lambda t:servo(t,300,80,.9)*.6+clank(t,250,.1)*.6)
    emit('Sentinel','SentinelDeath',2,lambda t:servo(t,260,40,1.4)*.6+furnace(t,.7)*env(t,0,1.4)*.6+clank(t,180,.9)+clank(t,230,1.3)*.8)
    emit('Sentinel','SentinelStep',.4,lambda t:thud(t,rand(60,75))*1.2+.4*foley(t,'Metal'),4)
    emit('Sentinel','SentinelWake',1.6,lambda t:servo(t,40,260,1.3)*.6+furnace(t)*env(t,.3,1.2,.3)*.8+steam(t,.9,.5)*.5+clank(t,300,1.2))
    emit('Sentinel','Hammerfall',.8,lambda t:servo(t,180,320,.4)*.3+wind(t,450)*.6+np.roll(thud(t,55)*1.3,int(sr*.4))+clank(t,280,.42))
    emit('Sentinel','ArmSweep',.6,lambda t:wind(t,rand(380,460))+servo(t,200,260,.4)*.25+clank(t,320,.3)*.4)
    emit('Sentinel','Bulwark',.5,lambda t:clank(t,300)+clank(t,340,.08)*.8+steam(t,.05,.3)*.4)
    emit('Sentinel','Slam',.9,lambda t:servo(t,160,300,.35)*.3+np.roll(thud(t,48)*1.5+foley(t,'Stone'),int(sr*.3))+clank(t,220,.32)*.5)
    emit('Sentinel','Vent',1.4,lambda t:furnace(t,1.4)*env(t,.3,.9,.1)*1.2+steam(t,.3,.9)*1.1+servo(t,120,90,.4)*.2)
    emit('Sentinel','Advance',1.5,lambda t:sum(np.roll(thud(t,60)*1.1+clank(t,300)*.3,int(sr*a)) for a in (.2,.55,.9,1.2))+servo(t,140,180,1.4)*.15)
    emit('Sentinel','PlateBreak',.7,lambda t:clank(t,520)*1.2+clank(t,700,.03)+band(t,2600,1800)*env(t,0,.15)*.8+np.roll(thud(t,120),int(sr*.35))*.6)
def skitter(t,rate,f=1800,span=None):
    # Many hard little feet on stone.
    span=span or t[-1]
    taps=sum(env(t,a,.012,.0004)*rand(.4,1) for a in np.arange(0,span,1/rate)+rand(0,.008))
    return band(t,f,f*.6)*taps+thud(t,rand(200,260))*.1
def hiss(t,start=0,decay=.4,f=4200):
    return band(t,f,f*.7)*env(t,start,decay,.03)
if 'Deepcrawler' in want:
    base=260
    for tag,d in [('Alert',.6),('Idle',1),('Hurt',.3),('Stun',.6),('Death',1.2)]:
        emit('Deepcrawler','Deepcrawler'+tag,d,lambda t:click(t,rand(26,40) if tag!='Idle' else rand(9,14),rand(2600,3400))*.9+voice(t,base*rand(.9,1.15),tag)*.25+hiss(t,0,d*.7)*(.5 if tag in('Alert','Hurt') else .15))
    emit('Deepcrawler','DeepcrawlerStep',.3,lambda t:skitter(t,40,2000,.2)*.8,4)
    # The warning before it drops: a hiss and a scrabble overhead, then grit pattering down.
    emit('Deepcrawler','DeepcrawlerWarn',1.1,lambda t:hiss(t,0,.7)*1.1+skitter(t,55,2400,.6)*.7+band(t,5200,3000)*sum(env(t,a,.006,.0005) for a in rand(.4,1.0,14))*.6)
    emit('Deepcrawler','Lash',.5,lambda t:hiss(t,0,.25,3200)*.6+wind(t,rand(700,900))*.7+click(t,60,3000)*.3)
    emit('Deepcrawler','BodySweep',.6,lambda t:wind(t,rand(380,450))+skitter(t,30,1600,.4)*.4)
    emit('Deepcrawler','Flurry',.9,lambda t:sum(np.roll(click(t,90,3600)*env(t,0,.08)*1.4+thud(t,300)*.3,int(sr*a)) for a in (.15,.38,.6))+hiss(t,0,.6)*.3)
    emit('Deepcrawler','Curl',.7,lambda t:skitter(t,70,1500,.3)*.6+sum(np.roll(foley(t,'Stone')*.6,int(sr*a)) for a in (.2,.3,.36)))
    emit('Deepcrawler','Descend',.8,lambda t:hiss(t,0,.3)*.7+np.roll(thud(t,70)*1.3+foley(t,'Stone')*.6,int(sr*.22))+voice(t,base*1.3,'Alert')*.3)
    emit('Deepcrawler','Climb',1,lambda t:skitter(t,48,2200)*.8+band(t,5000,3000)*sum(env(t,a,.005) for a in rand(0,.9,10))*.3)
def chains(t,n=10,span=None):
    # Hanging chain links knocking together.
    span=span or t[-1]
    return sum(osc(t,rand(1800,3200))*env(t,a,.05,.001) for a in rand(0,span,n))*.35
def roar(t,depth=1,start=0,dur=1):
    # The great furnace drawing: a deep surging roar.
    return (band(t,55*depth,40)*1.3+band(t,160*depth,90)*.6+band(t,900,600)*.2)*(.7+.3*osc(t,2.1))*env(t,start,dur,.15)
def quake(t,f=38,at=0):
    # A blow that the floor carries: sub thump, debris rattle.
    return np.roll(thud(t,f)*1.8+thud(t,f*1.6)*.8+foley(t,'Stone')*.9+band(t,2400,1600)*env(t,.05,.6)*.3,int(sr*at))
if 'Colossus' in want:
    emit('Colossus','ColossusIdle',2,lambda t:furnace(t,.6)*.6+servo(t,rand(70,80),rand(70,80),2)*.07+chains(t,4))
    emit('Colossus','ColossusAlert',1.6,lambda t:servo(t,50,260,1.2)*.6+roar(t,1,.2,1.2)*.8+steam(t,.9,.6)*.6+clank(t,200,1.1))
    emit('Colossus','ColossusHurt',.6,lambda t:clank(t,rand(260,320))*1.1+steam(t,0,.25)*.3)
    emit('Colossus','ColossusStun',1.4,lambda t:servo(t,240,50,1.2)*.6+clank(t,180,.1)*.6+chains(t,8,1))
    emit('Colossus','ColossusDeath',4,lambda t:servo(t,200,25,3)*.6+roar(t,.8,0,3)*env(t,0,3.2)*.7+quake(t,34,2.2)+clank(t,150,1.4)+clank(t,190,2.6)*.8+steam(t,2.2,1.6)*.7+chains(t,14,3.5))
    emit('Colossus','ColossusStep',.7,lambda t:quake(t,rand(42,50))*.9+clank(t,rand(140,170),.02)*.25+chains(t,3,.4),4)
    emit('Colossus','ColossusWake',6,lambda t:sum(clank(t,rand(160,260),a)*.5 for a in (.4,1.1,1.9,2.4))+servo(t,30,180,5)*.5+roar(t,1,1.5,4.5)*.9+steam(t,3.6,1.5)*.8+np.roll(quake(t,40),int(sr*4.6))*.8+chains(t,16,5.5))
    emit('Colossus','ColossusStir',2.4,lambda t:servo(t,60,90,1.1)*.25+np.roll(servo(t,90,60,1.1)*.25,int(sr*1.2))+furnace(t,.5)*.5+clank(t,220,.8)*.3+chains(t,5,2.2))
    emit('Colossus','ColossusHammer',2.8,lambda t:servo(t,120,320,1)*.4+chains(t,8,1)+wind(t,260)*env(t,1.4,.6)*.8+quake(t,36,1.95)*1.2+clank(t,200,1.97)*.6)
    emit('Colossus','ColossusSweep',2.2,lambda t:servo(t,150,240,1)*.35+wind(t,rand(280,340))*env(t,1.1,.8)+clank(t,260,1.4)*.4+chains(t,6,1.8))
    emit('Colossus','ColossusAdvance',3.2,lambda t:sum(quake(t,46,a)*.7 for a in (.7,1.25,1.8,2.3))+band(t,1800,1200)*env(t,.6,2.2)*(.5+.5*osc(t,23))*.5+servo(t,90,130,3)*.2+clank(t,210,2.7))
    emit('Colossus','ColossusFaultline',3,lambda t:servo(t,140,300,1.3)*.4+quake(t,32,1.7)*1.4+band(t,300,200)*env(t,1.75,1.1)*.8+foley(t,'Stone')*env(t,1.8,1)*.6)
    emit('Colossus','ColossusAssembly',4.4,lambda t:clank(t,230,1.0)*.8+quake(t,48,1.05)*.7+clank(t,260,2.0)*.8+quake(t,48,2.05)*.7+servo(t,120,320,.8)*np.roll(env(t,0,.8),int(sr*2.2))*.4+quake(t,34,3.05)*1.4+clank(t,180,3.07)*.7)
    emit('Colossus','ColossusArmor',1.4,lambda t:clank(t,300)+clank(t,340,.12)*.9+clank(t,280,.3)*.8+steam(t,.3,.6)*.5+servo(t,200,120,.6)*.3)
    emit('Colossus','ColossusPlateBreak',1,lambda t:clank(t,420)*1.3+clank(t,600,.04)+band(t,2400,1600)*env(t,0,.2)*.8+np.roll(quake(t,70),int(sr*.45))*.6+chains(t,6,.8))
    emit('Colossus','FoundryRumble',6,lambda t:roar(t,.7,0,6)*.8+sum(clank(t,rand(120,200),a)*.2 for a in rand(0,5.5,5))+steam(t,rand(1,4),1)*.3)
    # Phase II: the Uncontained Furnace. Timings follow the clips (Breach 6 s; attack lengths as in PhaseXCreatures).
    emit('Colossus','ColossusBreach',6,lambda t:sum(clank(t,rand(200,300),a)*.6 for a in (.4,.8,1.2,1.5))+servo(t,260,40,2.2)*.5+quake(t,30,2.3)*1.2+clank(t,520,2.9)*1.1+clank(t,480,3.35)*1.1+roar(t,1.3,2.9,3)*1.1+steam(t,3.0,2.5)*.9+hiss(t,3.2,2.2,3000)*.6+furnace(t,1.4)*env(t,2.8,3.2)*.7)
    emit('Colossus','ColossusBreachIdle',2.4,lambda t:furnace(t,1.2)*.7+hiss(t,0,2.4,2600)*.25*(.6+.4*osc(t,3))+servo(t,rand(90,110),rand(90,110),2.4)*.08)
    emit('Colossus','ColossusBarrage',3.6,lambda t:roar(t,1,.3,3.2)*.7+sum(np.roll(steam(t,0,.35)*1.1+quake(t,60)*.5,int(sr*a)) for a in (1.15,2.0,2.9)))
    emit('Colossus','MoltenSplash',1.2,lambda t:quake(t,rand(70,90))*.6+hiss(t,0,.9,3400)*.9+foley(t,'Stone')*env(t,0,.3)*.4,3)
    emit('Colossus','ColossusEruption',3.6,lambda t:furnace(t,1.5)*env(t,.2,2.2)*.9+servo(t,60,300,2.3)*.4+np.roll(quake(t,28)*1.5+roar(t,1.4,0,1.2)*1.1,int(sr*2.35))+np.roll(quake(t,34)*.9,int(sr*2.95)))
    emit('Colossus','ColossusCharge',3.4,lambda t:servo(t,80,420,.9)*.6+sum(quake(t,52,a)*.6 for a in (1.0,1.3,1.6,1.9,2.2))+band(t,2000,1400)*env(t,.9,1.4)*.6+clank(t,240,2.35)*1.2+quake(t,30,2.35)*1.3+steam(t,2.5,.9)*.8)
    emit('Colossus','ColossusRuin',3.2,lambda t:servo(t,140,320,1.6)*.4+wind(t,240)*env(t,1.5,.5)*.8+clank(t,160,1.86)*1.4+quake(t,30,1.86)*1.2+foley(t,'Stone')*env(t,1.9,1.2)*.8+chains(t,12,3))
    emit('Colossus','DebrisFall',1.6,lambda t:wind(t,rand(500,700))*env(t,0,.8)*.4+np.roll(quake(t,rand(55,70))*.9+foley(t,'Stone')*env(t,0,.6)*.9,int(sr*.8)),3)
    emit('Colossus','ColossusDischarge',4.2,lambda t:furnace(t,1.4)*env(t,.3,1.6)*.7+servo(t,200,900,1.9)*.35+np.roll(band(t,900,700)*(.7+.3*osc(t,31))*env(t,0,1.4)*1.1+roar(t,1.2,0,1.4)*.6,int(sr*2.0))+steam(t,3.4,.8)*.6)
    emit('Colossus','ColossusOverdrive',6,lambda t:sum(clank(t,rand(220,320),a)*.9+quake(t,44,a)*.8 for a in (1.08,1.98,2.7,3.3))+servo(t,120,520,3.3)*.3+np.roll(servo(t,300,30,2)*.5+steam(t,0,2)*.9,int(sr*3.7)))
    emit('Colossus','ColossusLastFurnace',8,lambda t:furnace(t,1.6)*env(t,0,6.5)*.8+roar(t,1.5,.6,6)*.6+sum(quake(t,30,a)*1.1+clank(t,200,a)*.6 for a in (2.4,3.7,5.0))+quake(t,24,6.4)*1.6+roar(t,1.6,6.4,1.5)*1.1+steam(t,6.5,1.4))
    emit('Colossus','FurnaceWarning',1,lambda t:band(t,700,300)*env(t,0,.9)*(.5+.5*osc(t,6))*.7+clank(t,900)*.4)
print(sorted(p.name for p in root.rglob('*.wav') if p.parent.name in want))
