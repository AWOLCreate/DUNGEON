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
print(sorted(p.name for p in root.rglob('*.wav') if p.parent.name in want))
