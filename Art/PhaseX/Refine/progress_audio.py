"""Phase X milestone 32 (spec 165): progression moments with their own sound instead of a borrowed interface click.
  Promotion       guild rank raised: a rising four-note brass-like call over a low drum.
  ContractSealed  a contract paid at the board: a wax-seal press (soft thud) and two bright notes.
  Mastery         an ability's mastery rises: a quick climbing shimmer of three chimes.
  Fitting         a camp or caravan fitting installed: two hammer taps and a ratchet.
Same recipes as Art/PhaseIV/foley.py, dry (no baked reverb), three takes each (the player picks one at random).
Run with Blender's numpy-enabled interpreter:  python.exe Art/PhaseX/Refine/progress_audio.py
"""
from pathlib import Path
source=Path(__file__).resolve().parents[2]/'PhaseIV'/'foley.py'
head=source.read_text().split('\nfor m in ')[0].replace('sr=24000','sr=48000')
exec(compile(head,str(source),'exec'))
root=Path(__file__).resolve().parents[3]/'Assets/Resources/Resonance'
def at(t,s,fn):
    # fn(t) started s seconds in
    k=int(s*sr);y=np.zeros_like(t);y[k:]=fn(t[:len(t)-k]);return y
def horn(t,f,d):
    return (osc(t,f)+.45*osc(t,2*f)+.22*osc(t,3*f)+.1*osc(t,4*f))*env(t,0,d,.02)
emit('Signals','Promotion',1.6,lambda t:.5*thud(t,90)+sum(.32*at(t,.16*j,lambda u,f=f:horn(u,f*rng.uniform(.995,1.005),.3+.25*(j==3))) for j,f in enumerate([392,494,587,784])))
emit('Signals','ContractSealed',.8,lambda t:.7*thud(t,150)+.25*band(t,400,300)*env(t,0,.04)+at(t,.12,lambda u:.55*chime(u,659))+at(t,.26,lambda u:.6*chime(u,988,.2)))
emit('Signals','Mastery',.9,lambda t:sum(at(t,.07*j,lambda u,f=f:.45*chime(u,f*rng.uniform(.99,1.01),.16)) for j,f in enumerate([880,1175,1568]))+.12*band(t,5200,1800)*env(t,.05,.25,.08))
emit('Signals','Fitting',.9,lambda t:.8*thud(t,240)+at(t,.2,lambda u:.7*thud(u,260))+sum(at(t,.42+.045*j,lambda u:.3*band(u,2600,900)*env(u,0,.012)) for j in range(7)))
print('PROGRESS AUDIO done')
