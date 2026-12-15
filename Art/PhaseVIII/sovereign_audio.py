"""Original sounds the Sovereign lacked (Phase VIII item 139). 48 kHz mono, three takes each.

Before this the boss walked on the Brute's footsteps, its plate made no sound unless struck, and its leap
left the ground in silence. Uses the oscillator and noise helpers from PhaseIV/foley.py.
Run with Blender's numpy-enabled interpreter:  python.exe Art/PhaseVIII/sovereign_audio.py
"""
from pathlib import Path
source=Path(__file__).resolve().parents[1]/'PhaseIV'/'foley.py'
head=source.read_text().split('\nfor m in ')[0]
head=head.replace('sr=24000','sr=48000')
exec(compile(head,str(source),'exec'))
root=Path(__file__).resolve().parents[2]/'Assets/Resources/Resonance'
def plates(t,start,n,f=1500,spread=.07):
    # Overlapping steel plates settling: short bright knocks with a little ring, spread over a few hundredths.
    y=0
    for _ in range(n):
        a=start+rand(0,spread);g=rand(.85,1.2)
        y=y+band(t,f*g,f*.35)*env(t,a,rand(.006,.016),.0004)+.25*osc(t,f*g*rand(1.9,2.2))*env(t,a,.03,.0004)
    return y
# An armoured boot on stone: a deep weight-bearing thump, grit under the sole and the plate shifting just after.
emit('Kista','SovereignStep',.45,lambda t:1.3*thud(t,rand(62,72))+.5*np.roll(thud(t,rand(118,130)),int(.012*sr))
     +.25*band(t,2800,1500)*sum(env(t,rand(0,.05),rand(.003,.01),.0005) for _ in range(12))
     +.35*plates(t,rand(.05,.08),6))
# Heavy plate moving with the body: a longer clink and grind, as when it turns or braces.
emit('Kista','SovereignPlate',.5,lambda t:.8*plates(t,.02,14,rand(1200,1400),.3)+.3*band(t,rand(600,700),250)*np.sin(np.pi*t/t[-1])**2
     +.15*plates(t,.0,6,rand(2600,3000),.35))
# The leap: the stone cracks under the push, the plate jumps and air rushes past as the bulk rises.
emit('Kista','SovereignLeap',.8,lambda t:1.2*thud(t,rand(54,60))+.45*band(t,rand(3200,3600),1800)*env(t,.0,.06,.001)
     +.6*plates(t,.03,10,rand(1300,1500),.12)+.9*wind(t,rand(260,300))*(t>.05))
