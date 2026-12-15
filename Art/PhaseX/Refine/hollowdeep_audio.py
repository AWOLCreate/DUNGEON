"""Phase X milestone 32 (spec 165): Hollowdeep's mining, carts, lift and machinery had borrowed sounds (Stone, Door,
Portcullis). Each gets its own, dry, three takes, same recipes as Art/PhaseIV/foley.py. Folder Resonance/Mine.
  PickStrike   a pick biting rock: bright metal tick, crunchy stone body.
  OreCrack     a deposit giving way: a split, a crystal ring and falling bits.
  CartLoad     ore dropped into an iron cart: a clank and a rattle.
  CartBump     a cart hitting a buffer or blocked rail: heavy iron thud.
  LiftWinch    the lift starting: chain ratchet over a low winch drone.
  EngineStart  fuel fed to an engine: a cough, then a rising gear grind and a hiss.
  Lever        a lever thrown: wooden handle swing and an iron latch.
  Groan        unstable rock and timber straining.
  Collapse     a passage caving in: long rumble with rock falls.
Run with Blender's numpy-enabled interpreter:  python.exe Art/PhaseX/Refine/hollowdeep_audio.py
"""
from pathlib import Path
source=Path(__file__).resolve().parents[2]/'PhaseIV'/'foley.py'
head=source.read_text().split('\nfor m in ')[0].replace('sr=24000','sr=48000')
exec(compile(head,str(source),'exec'))
root=Path(__file__).resolve().parents[3]/'Assets/Resources/Resonance'
def at(t,s,fn):
    k=int(s*sr);y=np.zeros_like(t)
    if k<len(t):y[k:]=fn(t[:len(t)-k])
    return y
def tick(t,f=3400):return band(t,f,1400)*env(t,0,.012)+.4*chime(t,f*.55,.05)
def crunch(t,n=9,spread=.08):
    return sum(at(t,rng.uniform(0,spread),lambda u:rng.uniform(.3,.8)*band(u,rng.uniform(900,2400),700)*env(u,0,rng.uniform(.01,.03))) for _ in range(n))
emit('Mine','PickStrike',.5,lambda t:.7*tick(t)+.8*thud(t,170)+.6*crunch(t))
emit('Mine','OreCrack',1.1,lambda t:.9*thud(t,110)+.8*band(t,1800,1500)*env(t,0,.05)+.35*chime(t,1320*rng.uniform(.95,1.05),.35)+at(t,.12,lambda u:.6*crunch(u,16,.6)))
emit('Mine','CartLoad',.6,lambda t:.6*thud(t,200)+.45*chime(t,420,.12)+.5*crunch(t,12,.25))
emit('Mine','CartBump',.7,lambda t:1.0*thud(t,85)+.5*chime(t,260,.2)+.35*chime(t,610,.1))
emit('Mine','LiftWinch',1.4,lambda t:.5*osc(t,55+8*np.minimum(t,1))*env(t,0,.9,.2)*(1+.3*sin(2*pi*7*t))+sum(at(t,.08*j,lambda u:.35*tick(u,2100)) for j in range(14)))
emit('Mine','EngineStart',1.8,lambda t:at(t,0,lambda u:.8*thud(u,70))+at(t,.25,lambda u:.6*thud(u,80))+.35*band(t,300,200)*np.minimum(1,np.maximum(0,t-.5)*1.5)*exp(-np.maximum(0,t-1.4)*6)*(1+.5*sin(2*pi*(12+10*t)*t))+.25*band(t,5200,2500)*env(t,.9,.5,.1))
emit('Mine','Lever',.6,lambda t:.4*wind(t,700)+at(t,.18,lambda u:.8*thud(u,230)+.5*tick(u,2700)))
emit('Mine','Groan',1.6,lambda t:.6*band(t,140,40)*sin(pi*np.minimum(1,t/1.6))**2*(1+.6*sin(2*pi*(3+2*t)*t))+.3*crunch(t,6,1.2))
emit('Mine','Collapse',2.6,lambda t:.9*band(t,60,40)*env(t,0,1.2,.05)+.7*thud(t,70)+.8*crunch(t,40,1.8)+at(t,.3,lambda u:.6*thud(u,95))+at(t,.9,lambda u:.5*thud(u,120)))
print('HOLLOWDEEP AUDIO done')
