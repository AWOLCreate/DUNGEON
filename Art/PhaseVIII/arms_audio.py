"""Original swing cues for the six later weapon families. 48 kHz mono, three takes each.

Uses the oscillator and noise helpers from PhaseIV/foley.py without re-rendering that library.
Run with Blender's numpy-enabled interpreter:  python.exe Art/PhaseVIII/arms_audio.py
"""
from pathlib import Path
source=Path(__file__).resolve().parents[1]/'PhaseIV'/'foley.py'
head=source.read_text().split('\nfor m in ')[0]
head=head.replace('sr=24000','sr=48000')
exec(compile(head,str(source),'exec'))
root=Path(__file__).resolve().parents[2]/'Assets/Resources/Resonance'
def creak(t,f,rate=38):
    # Wood under load: a slow train of dry ticks through a low resonance.
    ticks=sum(env(t,a,.006,.0004) for a in np.arange(0,t[-1],1/rate)+rand(0,.008))
    return band(t,f,f*.4)*ticks
def rattle(t,f=900,n=7):
    return band(t,f,f*.6)*sum(env(t,rand(0,t[-1]*.8),rand(.004,.012),.0004) for _ in range(n))
def whoosh(t,lo,hi,weight=1):
    # A swing: air rising through the arc and falling away, heavier blades lower and longer.
    p=t/t[-1]
    return band(t,lo,lo*.5)*sin(pi*p)**2*weight+band(t,hi,hi*.6)*np.exp(-((p-.55)/.16)**2)
# Ashen Greatsword: a long, broad rush of air with a ring off the flat.
emit('Arms','GreatswordSwing',.42,lambda t:whoosh(t,rand(300,360),rand(1400,1650),1.3)+.05*chime(t,rand(880,940),.25))
emit('Arms','GreatswordHeavy',.6,lambda t:whoosh(t,rand(220,260),rand(1100,1300),1.6)+.07*chime(t,rand(820,880),.32)+.2*wind(t,180))
# Warden's Spear: a quick hiss along the line and the knock of the ash haft.
emit('Arms','SpearThrust',.26,lambda t:band(t,rand(2600,3100),1500)*env(t,.02,.07,.01)+.35*creak(t,rand(420,480),70)*env(t,0,.12)+.25*thud(t,rand(150,170))*.4)
emit('Arms','SpearLunge',.4,lambda t:band(t,rand(2200,2500),1300)*env(t,.05,.12,.02)+.45*creak(t,rand(380,430),55)*env(t,0,.2)+.3*wind(t,520))
# Gravel Maul: a slow, low drone of a heavy head moving, with the haft groaning.
emit('Arms','MaulSwing',.55,lambda t:whoosh(t,rand(150,180),rand(700,820),2.1)+.3*creak(t,rand(220,260),24)*sin(pi*t/t[-1])+.12*thud(t,60))
emit('Arms','MaulHeavy',.75,lambda t:whoosh(t,rand(120,140),rand(600,700),2.4)+.35*creak(t,rand(200,230),20)*sin(pi*t/t[-1])+.2*wind(t,140))
# Twin Fangs: short bright whistles.
emit('Arms','DaggerSlash',.14,lambda t:whoosh(t,rand(1500,1800),rand(3800,4500),.5)+.03*chime(t,rand(2400,2700),.06))
emit('Arms','DaggerHeavy',.22,lambda t:whoosh(t,rand(1200,1400),rand(3300,3800),.6)+.04*chime(t,rand(2200,2500),.08))
# Bearded Axe: a chopping whoop, the beard catching the air unevenly.
emit('Arms','AxeSwing',.36,lambda t:whoosh(t,rand(420,480),rand(1700,2000),1.2)*(1+.35*osc(t,rand(17,23)))+.18*creak(t,rand(330,370),30)*sin(pi*t/t[-1]))
emit('Arms','AxeHeavy',.5,lambda t:whoosh(t,rand(330,380),rand(1400,1600),1.5)*(1+.4*osc(t,rand(14,18)))+.25*creak(t,rand(300,340),26)*sin(pi*t/t[-1]))
# Yew Longbow: the string's twang, the limbs' thump and the arrow leaving.
emit('Arms','BowLoose',.5,lambda t:sum(osc(t,rand(108,116)*r*(1+.3*np.exp(-t*30)))*env(t,0,.12/r)/r for r in (1,2,3.02,4.1))*.8+.5*thud(t,rand(90,100))+.4*band(t,3200,1800)*env(t,.01,.05))
