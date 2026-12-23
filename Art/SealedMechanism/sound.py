# The sealed mechanism's sounds, from arithmetic alone (the instruments are the Drowned Cathedral's, Art/Cathedral/Sound).
#   uv run --with numpy --with scipy python Art/SealedMechanism/sound.py      -> Assets/Resources/Resonance/Vault
# All low and warm: nothing above about 1.6 kHz is left in any of them.
import os, sys
here = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, os.path.join(here, '../Cathedral/Sound'))
import cues as C
from cues import *
C.OUT = os.path.abspath(os.path.join(here, '../../Assets/Resources/Resonance/Vault')); CUES.clear()
clunk = lambda f, d=.7, ring=.5: lp(thump(T(d), f, .11, .25) + struck(T(d), f * 4.1, (1, 1.52, 2.3, 3.4), (.16 * ring, .11 * ring, .07 * ring, .04 * ring), None, .10) * .35, 1300)
simple('VaultTick', .5, lambda t: lp(struck(t, R(300, 322), (1, 1.6, 2.7), (.035, .022, .014), None, .06) * .7 + thump(t, 88, .035, .15) * .6, 1200), takes=4, loud=.07, wet=.14, fade=.05)
simple('VaultStrain', 1.7, lambda t: lp(creak(t, bow(t, 0, .3, .7, 1.4), 26) * .7 + grindstone(t, bow(t, 0, .3, .7, 1.3), 80, 9) * .5, 800) + mix(N(t), (clunk(62), .33, .5), (clunk(54), 1.35, .6)), takes=2, loud=.11, wet=.2)
simple('VaultSeat', 1.2, lambda t: lp(grindstone(t, bow(t, 0, .02, .05, .12), 120, 12), 900) * .4 + mix(N(t), (clunk(66, 1.0, 1.4), .06, 1.), (lp(bell(1.1, 196, .03, .25, .85), 1300), .07, .30)), loud=.13, wet=.22)
# From the train's start (1.05 s of the opening) to the core's rest (6.0): wheels gather and slow, six bolts, the petals, then the core on a low chord.
@cue('VaultOpen', 7.4, takes=1, loud=.15, wet=.34, room=2.4, fade=.6)
def _(t):
    n = N(t); e = bow(t, 0, 1.1, 1.7, 3.0); teeth = np.zeros(n); ph = np.cumsum(5 + 17 * e) / SR; u = T(.09)
    for k, i in enumerate(np.flatnonzero(np.diff(np.floor(ph)) > 0)): teeth += at(lp(struck(u, 210 * (1, 1.12, .94)[k % 3], (1, 1.7, 2.6), (.03, .02, .012), None, .08), 1000), i / SR, n) * (.12 + .5 * e[i])
    wheels = lp(grindstone(t, bow(t, 0, .9, 1.8, 3.2), 70, 14), 620) * .7
    bolts = mix(n, *((clunk(58 + 3 * i, .7, .8), 2.68 + .08 * i, .75) for i in range(6)))
    petals = lp(creak(t, bow(t, 2.9, 3.3, 3.8, 4.3), 34), 760) * .55 + mix(n, (thump(T(1.0), 44, .26, .15), 4.05, .9))
    rise = lp(grindstone(t, bow(t, 3.7, 4.1, 4.6, 5.0), 92, 8), 700) * .35 + mix(n, (thump(T(1.2), 40, .3, .1), 4.9, 1.0), *((lp(bell(2.4, 147 * r, .02, .6, .85), 1400), 4.35 + .16 * i, .30) for i, r in enumerate((1, 1.2599, 1.4983, 2))))
    return teeth + wheels + bolts + petals + rise
for k in list(CUES): C.make(k)
print(len(CUES), 'cues')
