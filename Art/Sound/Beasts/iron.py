"""The Iron Colossus's attacks, each with a wind-up and a stroke of its own. (All fifteen drew on the same three takes of one gathering groan.)
His steps, impacts, fire, engine and springs stay as they are: Art/Sound/colossus.py and colossus_machine.py. Dark on purpose, like those."""
import numpy as np
import kit
from kit import *

L = line
def swell(d, top=1.): return L(d, (0, 0), (d * .3, top * .5), (d * .9, top), (d, 0))
def bell(d, a=.15, r=.4): return L(d, (0, 0), (d * a, 1), (d * (1 - r), .8), (d, 0))
def load(d, f=52, e=None, dark=1300): return unit(groan(d, f, e if e is not None else swell(d), dark))
def ratchet(d, a, b, e=None):
    """Teeth let go one at a time, faster as the spring fills."""
    n = N(d); ph = np.cumsum(np.linspace(a, b, n)) / SR; y = np.zeros(n + SR); e = np.ones(n) if e is None else e
    for i in np.flatnonzero(np.diff(np.floor(ph)) > 0): k = np.asarray(iron(.3, R(210, 250), .035, .0016, 1900)); y[i:i + len(k)] += k * e[i] * R(.7, 1)
    return unit(y[:n])
def clunk(f=105): return unit(iron(.7, f, .13, .0025, 1900)) + .8 * unit(thud(.5, 46, .1))
def chain(d=.7, n=8): return mix(d, *[(iron(.3, R(420, 640), .035, .0012, 2600), d * .8 * (i / n) ** 1.3 + R(0, .02), R(.4, 1)) for i in range(n)])
def draw(d, e=None): e = swell(d) if e is None else e; return unit(band(white(N(d)), 60, 420) * e * np.clip(1 + wander(N(d), 14, .3), 0, 2)) + .4 * unit(sweep(white(N(d)), 190 + 160 * e, 3) * e)       # the furnace takes breath
def scrape(d, e=None): e = bell(d) if e is None else e; return unit(drag(d, 95, [(260, 6, 1), (520, 7, .8), (980, 8, .5), (1600, 8, .2)], e, .3, 80, 2300)) + .4 * unit(grind(d, e, 1000))
def air(d, p, hi=420): return unit(rush(d, p, 55, hi, 1.9, 1.0))
def boot(): return unit(thud(.7, 38, .13, .005, .5, 650)) + .4 * unit(iron(.5, 115, .1, .003, 1600))

# name: seconds of wind-up (Creatures/Colossus.asset), what is heard in it, and the stroke.
def hammer(d): return mix(d, (load(d, 46), 0, .9), (ratchet(d * .7, 5, 13), .05, .55), (draw(d), 0, .5), (clunk(120), d * .74, .55))
def sweep_(d): return mix(d, (scrape(d * .75), .04, .9), (load(d, 58), 0, .7), (chain(.6), .1, .35))
def rake(d): return mix(d, (load(d, 74), 0, .8), (ratchet(d * .8, 14, 26), .02, .6), (unit(iron(.3, 330, .04)), d * .7, .5))
def stomp(d): return mix(d, (load(d, 42), 0, 1), (unit(steam(d * .7, swell(d * .7), 1500)), d * .2, .35), (clunk(88), .03, .5))
# The hammer strikes the floor 1.1 s in (ColossusMoves.asset, seamAt), before the seam runs: he holds his breath for it.
def fault(d): return mix(d, (load(d, 40), 0, .9), (draw(d), 0, .8), (ratchet(d * .8, 4, 18), .1, .6), (scrape(.6), .15, .5), (clunk(100), d * .8, .7)) * L(d, (0, 1), (1., 1), (1.09, .03), (1.36, .03), (1.6, .8), (d, .8))
def advance(d): return mix(d, (load(d, 56), 0, .8), (boot(), .18, .8), (boot(), .72, .9), (unit(steam(.5, bell(.5, .05, .8), 1500)), .2, .35))
def charge(d): return mix(d, (draw(d), 0, 1), (load(d, 64), 0, .7), (ratchet(d * .6, 18, 34), .04, .4))
def boots(d): return mix(d, (load(d, 50), 0, .8), (boot(), .12, .7), (chain(.5), .25, .4), (draw(d), 0, .4))
def hook(d): return mix(d, (load(d, 66), 0, .8), (chain(.7), .03, .7), (scrape(.4), .3, .5))
def piston(d): return mix(d, (ratchet(d, 9, 30, swell(d)), 0, 1), (load(d, 52), 0, .6), (unit(steam(.35, swell(.35), 1600)), d - .4, .5))
def ring(d): return mix(d, (load(d, 60), 0, .7), (air(d, d * .92, 300), 0, .8), (chain(.8), .08, .6))
def crosscut(d): return mix(d, (load(d, 80), 0, .8), (scrape(d * .7), 0, .7), (clunk(140), .02, .4))
def vault(d): return mix(d, (load(d * .6, 44), 0, .9), (ratchet(d * .5, 6, 22), .05, .7), (clunk(90), .95, 1), (draw(d), 0, .5), (air(1.0, .85, 260), d - 1.0, .8))
def backdraft(d): return mix(d, (draw(d), 0, 1), (unit(fire(d, swell(d), 50)), 0, .5), (load(d, 70), 0, .5))
def swing(d=1.5, p=.35, hi=460, chain_=.4): return lambda: mix(d, (air(d * .8, p, hi), 0, 1), (unit(groan(d * .6, 84, bell(d * .6), 1200)), .05, .35), (chain(.6), p, chain_))
# The blows that end in the ground: ColossusImpact lands at or just after the let-go, so the stroke is only the air giving way before it,
# with nothing at the bottom, where the impact is heard over his music, and 12 dB under the open swings; his boots, nearest the ear and with no air before the impact at all, 21.
def fall(p=.12, hi=420): return lambda: mix(.45, (band(air(.45, p, hi), 300, 1500, 4) * L(.45, (0, 1), (p, 1), (p + .12, .25), (.45, 0)), 0, 1))
FALLS = ('Hammer', 'StompL', 'StompR', 'Piston', 'Vault')
_ = {'Hammer': (1.15, hammer, fall()), 'Sweep': (.95, sweep_, swing(1.7, .38)), 'Rake': (.65, rake, swing(1.1, .24, 620, .2)), 'StompL': (.85, stomp, fall(.09, 360)), 'StompR': (.85, stomp, fall(.09, 360)), 'Faultline': (1.75, fault, swing(1.4, .3, 380, .3)),
     'Advance': (1.3, advance, swing(1.4, .3, 420, .2)), 'Charge': (.85, charge, swing(1.6, .4, 520, .5)), 'Boots': (.85, boots, swing(1.4, .32, 440, .3)), 'Hook': (.8, hook, swing(1.5, .36, 520, .7)), 'Piston': (1.1, piston, fall(.08, 560)),
     'Ring': (1.2, ring, swing(1.6, .28, 500, .6)), 'Crosscut': (.6, crosscut, swing(1.3, .26, 560, .3)), 'Vault': (2., vault, fall(.07, 380)), 'Backdraft': (.75, backdraft, lambda: mix(1.2, (unit(fire(1.1, bell(1.1, .06, .7), 45)), 0, 1), (air(.8, .16, 520), 0, .7)))}
CUES = {}
for k, (su, f, g) in _.items(): CUES['Colossus' + k] = ((lambda f=f, su=su: f(su + .06)), 3, -17.5); CUES['Colossus' + k + 'Hit'] = (g, 3, -38. if 'Stomp' in k else -29. if k in FALLS else -17.)
# Two of his that were still cut from recordings: the voice of the furnace when he sees someone, and when he is brought to a stand; and rubble.
def alert(): d = 1.6; return mix(d, (unit(throat(d, L(d, (0, 34), (.5, 50), (d, 36)), L(d, (0, 0), (.3, 1.6), (1.1, 1.3), (d, 0)), 95, jaw=.4, asym=.95, breath=.5, rough=.006, dark=520, chest=.4)), 0, 1), (load(1.3, 62, bell(1.3)), .05, .5), (draw(d, bell(d)), 0, .6))
def stun(): d = 1.4; return mix(d, (load(1.2, 88, L(1.2, (0, 0), (.04, 1), (.8, .6), (1.2, 0))), 0, .9), (clunk(100), 0, .8), (unit(steam(1.0, L(1.0, (0, 0), (.05, 1), (1.0, 0)), 1500)), .3, .6), (ratchet(.7, 26, 6), .4, .4))
def debris(): d = 1.6; return mix(d, (unit(grit(1.5, 240, 220, 1500, np.exp(-T(1.5) / .4))), 0, .7), *[(unit(stone(.35, R(130, 420))), R(0, 1.0) ** 1.3, R(.25, .9)) for _ in range(14)])
CUES.update(ColossusAlert=(alert, 3, -14.), ColossusStun=(stun, 3, -15.5), DebrisFall=(debris, 3, -18.))
