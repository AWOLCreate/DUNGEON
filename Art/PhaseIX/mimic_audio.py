"""Phase IX M12: original synthesised cues for the Mimic. 48 kHz mono.

Uses the oscillator and noise helpers from PhaseIV/foley.py without re-rendering that library.
Run with Blender's numpy-enabled interpreter:  python.exe Art/PhaseIX/mimic_audio.py
"""
from pathlib import Path
source=Path(__file__).resolve().parents[1]/'PhaseIV'/'foley.py'
head=source.read_text().split('\nfor m in ')[0].replace('sr=24000','sr=48000')
exec(compile(head,str(source),'exec'))
root=Path(__file__).resolve().parents[2]/'Assets/Resources/Resonance'
def creak(t,f,at=0,dur=.5):
    # Dry wood under strain: a stick-slip rasp whose pitch wanders.
    u=np.clip((t-at)/dur,0,1)
    pitch=f*(1+.35*u+.08*osc(t,5.3))
    slip=(osc(t,pitch)>.55)*1.0
    return (slip*band(t,f*6,f*3)*.7+osc(t,pitch*2.01)*.25*slip)*env(t,at,dur*.6,dur*.2)
def wet(t,at=0,decay=.12):
    # Something soft and slick moving.
    return (band(t,900,500)*.6+band(t,2600,1200)*.35)*env(t,at,decay,.01)*(1+.6*osc(t,37))
def clack(t,at=0,f=420):
    # Teeth and lid meeting.
    return np.roll(thud(t,f)*1.1+chime(t,f*2.4,.05)*.4+foley(t,'Wood')*.6,int(sr*at))
base=64
for tag,d in [('Alert',.8),('Idle',1.0),('Hurt',.3),('Stun',.7),('Death',1.5)]:
    emit('Mimic','Mimic'+tag,d,lambda t:voice(t,base*rand(.9,1.1),tag)*.55+wet(t,0,d*.5)*.6+.35*creak(t,rand(150,210),0,d*.8)+(clack(t,d*.6)*.5 if tag in ('Alert','Death') else 0))
emit('Mimic','MimicStep',.22,lambda t:thud(t,rand(150,190))*.7+.5*foley(t,'Wood')+.15*foley(t,'Bone'),4)
# The tell: a chest that creaks with nobody near it, and something soft under the creak.
emit('Mimic','MimicCreak',1.3,lambda t:creak(t,rand(120,170),.05,rand(.5,.9))+.12*wet(t,.5,.3)+.25*np.roll(foley(t,'Wood'),int(sr*rand(.8,1))),4)
emit('Mimic','MimicReveal',1.0,lambda t:creak(t,220,0,.25)+clack(t,.22,300)*.9+voice(t,base*1.3,'Alert')*.7+wet(t,.3,.4)+wind(t,700)*.5)
emit('Mimic','MimicSettle',1.3,lambda t:wet(t,0,.4)*.7+creak(t,140,.3,.6)+clack(t,1.0,360)*.7)
emit('Mimic','Chomp',.6,lambda t:voice(t,base*1.2,'Alert')*.4+wind(t,800)*.5+clack(t,.24,380)*1.3)
emit('Mimic','Lash',.7,lambda t:wet(t,0,.25)*.8+np.roll(wind(t,rand(1500,1900))*1.2,int(sr*.2))+.5*np.roll(wet(t,0,.08),int(sr*.36)))
emit('Mimic','Gulp',.9,lambda t:voice(t,base*.8,'Alert')*.6+creak(t,180,0,.4)*.6+wet(t,.1,.4)*.7+clack(t,.52,280)*1.5)
emit('Mimic','Crash',.9,lambda t:creak(t,160,0,.3)*.6+wind(t,500)*.6+np.roll(thud(t,52)*1.5+foley(t,'Wood')*1.2+foley(t,'Stone')*.5,int(sr*.46)))
print(sorted(p.name for p in (root/'Mimic').glob('*.wav')))
