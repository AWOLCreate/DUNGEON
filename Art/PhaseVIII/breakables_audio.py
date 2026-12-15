"""Original breaking sounds for the breakable props: splintering wood and shattering fired clay. 48 kHz mono, three takes.
Uses the oscillator and noise helpers from PhaseIV/foley.py.
Run with Blender's numpy-enabled interpreter:  python.exe Art/PhaseVIII/breakables_audio.py
"""
from pathlib import Path
source=Path(__file__).resolve().parents[1]/'PhaseIV'/'foley.py'
head=source.read_text().split('\nfor m in ')[0]
head=head.replace('sr=24000','sr=48000')
exec(compile(head,str(source),'exec'))
root=Path(__file__).resolve().parents[2]/'Assets/Resources/Resonance'
def cracks(t,n,start,spread,f,width,decay=(.004,.014)):
    # Many short broadband snaps, each through its own resonance: fibres or shards letting go.
    y=0
    for _ in range(n):
        a=start+rand(0,spread)*rand(0,1)
        y=y+band(t,f*rand(.7,1.4),width)*env(t,a,rand(*decay),.0003)*rand(.4,1)
    return y
def clatter(t,n,start,spread,f,ring):
    # Pieces landing and knocking after the break: little bounces, each with a short pitched ring.
    y=0
    for _ in range(n):
        a=start+rand(0,spread);g=rand(.8,1.3)
        y=y+.6*band(t,f*g,f*.4)*env(t,a,.008,.0004)+ring*osc(t,f*g*rand(2.1,2.9))*env(t,a,.025,.0004)
    return y
# Wood: a hollow knock of the box, a tearing run of splinters, then boards clattering down.
emit('Combat','WoodBreak',.75,lambda t:1.1*thud(t,rand(150,175))+.5*np.roll(thud(t,rand(95,110)),int(.01*sr))
     +.9*cracks(t,26,.004,.09,rand(1800,2300),900)+.35*cracks(t,10,.02,.12,rand(3800,4400),1500,(.002,.006))
     +.45*clatter(t,9,.12,.45,rand(420,520),.05))
# Clay: a sharp ringing crack, a bright spray of shards and a long tinkling scatter across the stone.
emit('Combat','ClayBreak',.85,lambda t:.8*thud(t,rand(230,260))+.6*osc(t,rand(1150,1350))*env(t,0,.05,.0004)
     +.9*cracks(t,30,.0,.06,rand(3000,3600),1400,(.002,.008))
     +.55*clatter(t,22,.06,.6,rand(1500,1900),.35))
