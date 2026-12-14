"""Original cues for quicksteps, withdrawn strikes and held heavies. Synthesised, 48 kHz mono.

Uses the oscillator and noise helpers from PhaseIV/foley.py without re-rendering that library.
Run with Blender's numpy-enabled interpreter:  python.exe Art/PhaseVIII/audio.py
"""
from pathlib import Path
source=Path(__file__).resolve().parents[1]/'PhaseIV'/'foley.py'
head=source.read_text().split('\nfor m in ')[0]
head=head.replace('sr=24000','sr=48000').replace(',1270)',',2540)')
head=head.replace("y=fn(t)","""y=fn(t)
        hz=np.fft.rfftfreq(len(t),1/sr)
        y=np.fft.irfft(np.fft.rfft(y)*(1+.7*hz**2/(hz**2+1650**2))*(.62+.38*hz**2/(hz**2+100**2)),len(t))""")
exec(compile(head,str(source),'exec'))
def sweep(t,a,b,width,rise=1.6):
    # Band of air whose centre glides from a to b: a body passing, not a blade.
    p=t/(t[-1]+1/sr)
    return (band(t,a,a*width)*(1-p)+band(t,b,b*width)*p)*sin(pi*p)**rise
# Feet leaving and cloth pulled through the air.
emit('Combat','Dodge',.3,lambda t:sweep(t,rand(520,640),rand(1500,1900),.6)+.5*band(t,1070,790)*env(t,.02,.07)+.3*thud(t,rand(118,140)))
# The same air with a thin bright edge that arrives late, so it reads as "that one went past".
emit('Combat','Evade',.42,lambda t:sweep(t,rand(700,820),rand(2500,2900),.55,.7)+.34*np.roll(chime(t,rand(1560,1640),.2),int(sr*.09))+.12*np.roll(chime(t,2349,.16),int(sr*.15)))
# A strike checked: short cloth snap and a small weight shift.
emit('Combat','Feint',.16,lambda t:band(t,1900,1300)*env(t,.004,.022,.001)+.5*band(t,760,420)*env(t,.03,.04)+.2*thud(t,150))
# Charge levels: a low breath drawn in, then the same with a firm knock on top.
emit('Combat','Gather',.34,lambda t:sweep(t,rand(230,270),rand(520,580),.5)*1.1+.22*thud(t,92))
emit('Combat','Primed',.46,lambda t:sweep(t,rand(260,300),rand(700,780),.5,.7)+.7*np.roll(thud(t,rand(70,78)),int(sr*.2))+.2*np.roll(chime(t,rand(392,400),.3),int(sr*.2)))
print(sorted(p.name for p in (root/'Combat').glob('*.wav') if p.name.split('_')[0] in ('Dodge','Evade','Feint','Gather','Primed')))
# --- M09: weapons meeting, regions of a body, armour, finishing strikes --------------------------
# Steel on something hard: a sharp tick and two short inharmonic partials.
emit('Combat','ClashSteel',.34,lambda t:band(t,5200,3600)*env(t,.001,.012,.001)*1.2+.5*chime(t,rand(2380,2620),.16)+.32*chime(t,rand(3620,3900),.11)+.18*thud(t,170))
# Steel into a wooden haft: a hollow knock with only a little ring.
emit('Combat','ClashWood',.28,lambda t:band(t,1350,950)*env(t,.002,.03,.001)*1.2+.7*thud(t,rand(190,230))+.14*chime(t,rand(2300,2500),.08))
# Knuckles on wood or stone: a dull, short knock.
emit('Combat','ClashFist',.22,lambda t:band(t,820,620)*env(t,.002,.035,.001)+.9*thud(t,rand(120,150)))
# A soft part struck cleanly: the ordinary hit with a short bright crack above it.
emit('Combat','Weak',.2,lambda t:band(t,3100,2000)*env(t,.001,.02,.001)+.5*thud(t,rand(150,180))+.16*chime(t,rand(1900,2100),.07))
# A blow sliding off plate or slab.
emit('Combat','Glance',.2,lambda t:sweep(t,rand(2400,2700),rand(1200,1400),.5)*.8+.3*band(t,640,420)*env(t,.004,.03))
# Armour taking a hit without giving: a low, closed thump with a stone edge.
emit('Combat','Armor',.3,lambda t:thud(t,rand(74,88))*1.1+.5*band(t,520,330)*env(t,.004,.05)+.12*chime(t,rand(310,340),.2))
# The finishing strike arriving: weight, then a short falling tail.
emit('Combat','Execute',.5,lambda t:thud(t,rand(62,70))*1.2+.6*band(t,1500,1100)*env(t,.002,.03,.001)+.4*np.roll(sweep(t,rand(900,1000),rand(300,340),.5),int(sr*.05)))
print(sorted(p.name for p in (root/'Combat').glob('*.wav') if p.name.split('_')[0] in ('ClashSteel','ClashWood','ClashFist','Weak','Glance','Armor','Execute')))
