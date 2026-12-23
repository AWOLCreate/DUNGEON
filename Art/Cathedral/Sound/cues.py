# Every sound of the Drowned Cathedral: its boss, its five creatures, its traps and its water.      python3 cues.py [name ...]
# Three takes of each (more of a step, one or two of what happens once), into Assets/Resources/Resonance/Cathedral. A blow's cue lands where moves.json says
# the blow does. The files are imported as they are (normalize 0 in the .meta written with them), so what is quiet here is quiet in the game.
import sys, json, time
from sea import *
HERE = os.path.dirname(os.path.abspath(__file__)); OUT = os.path.abspath(os.path.join(HERE, '../../../Assets/Resources/Resonance/Cathedral'))
M = {m['id']: m for L in json.load(open(os.path.join(HERE, '../Creatures/moves.json'))).values() if isinstance(L, list) for m in L}
start = lambda k: M[k]['startup']; ends = lambda k: M[k]['startup'] + M[k]['active']
CUES = {}
def cue(name, seconds, takes=3, loud=.15, wet=.16, room=1.6, fade=.03):
    def keep(f): CUES[name] = (f, seconds, takes, loud, wet, room, fade); return f
    return keep
def simple(name, seconds, f, takes=3, loud=.15, wet=.16, room=1.6, fade=.03): CUES[name] = (f, seconds, takes, loud, wet, room, fade)
N = lambda t: len(t)


# ==== The crab ==========================================================================================================================
def creak(t, e, f=95.):
    # Plates of shell working on each other: slow clicks that run together.
    rate = f * (.7 + .6 * e); ph = np.cumsum(rate) / SR; tick = np.zeros(len(t)); i = np.flatnonzero(np.diff(np.floor(ph)) > 0); tick[i] = rng.uniform(.3, 1, len(i)); u = T(.05); k = struck(u, 340, (1, 1.7, 2.6, 4.1), (.012, .009, .006, .004), None, .5, .05); return signal.fftconvolve(tick, k)[:len(t)] * e
def gurgle(t, e, f=62.): return lp(buzz(f * (1 + .25 * np.sin(2 * np.pi * 2.3 * t)), t, .8, .12) * (1 + .8 * lp(white(len(t)), 20) * 9), 420) * e * .5 + bubbles(t, 38, 120, 620, e) * .6
simple('CrabIdle', 2.4, lambda t: gurgle(t, bow(t, .1, .7, 1.2, 2.2), 54) * .8 + creak(t, bow(t, .4, .9, 1.3, 2.0), 34) * .5 + drops(t, 6) * .3, loud=.10)
simple('CrabAlert', 2.0, lambda t: bellows(t, line(t, (0, 58), (.5, 74), (1.6, 46)), bow(t, 0, .25, .9, 1.9)) * .8 + creak(t, bow(t, 0, .2, .5, 1.1), 120) * .8 + mix(N(t), (shell(T(.4), 210), .12, .9), (shell(T(.4), 190), .30, .8)))
simple('CrabHurt', .8, lambda t: shell(t, R(230, 280)) + crack(t, .7, 1100) * .5 + bellows(t, line(t, (0, 90), (.8, 58)), bow(t, .02, .08, .2, .7)) * .6, loud=.14)
simple('CrabStun', 1.8, lambda t: gurgle(t, bow(t, 0, .1, .8, 1.7), 48) + creak(t, bow(t, 0, .1, .9, 1.6), 46) * .7 + mix(N(t), (bell(1.6, 233, .1, .4, .6), .06, .25)))
simple('CrabDeath', 4.2, lambda t: bellows(t, line(t, (0, 70), (1.2, 52), (3.8, 28)), bow(t, 0, .2, 1.4, 3.8)) + creak(t, bow(t, .6, 1.4, 2.4, 3.6), 60) * .9 + mix(N(t), (thump(T(.9), 38), 1.9, 1.4), (splash(1.6, 1.6), 1.92, .9), (bell(2.2, 175, .3, .5, .4), 1.95, .5)), room=2.4, wet=.24)
simple('CrabStep', .7, lambda t: thump(t, R(58, 72), .10, .5) * .9 + shell(t, R(300, 380)) * .55 + rubble(t, .02, .2, 7) * .18 + mix(N(t), (splash(.6, .5), .015, .28)), takes=5, loud=.13)
simple('CrabStir', 2.6, lambda t: creak(t, bow(t, .2, .7, 1.4, 2.3), 26) * .8 + grindstone(t, bow(t, .3, .9, 1.3, 2.2), 120, 9) * .5 + mix(N(t), (bell(1.9, 175, .06, .6, .7), .5, .35)) + drops(t, 5) * .25, loud=.11, wet=.24)
@cue('CrabWake', 6.2, loud=.17, wet=.26, room=2.6)
def _(t):
    # It gets its feet under it: stone off its back, the bell, and then the breath.
    n = N(t); y = grindstone(t, bow(t, .3, 1.2, 2.6, 4.0), 95, 13) * 1.1 + rubble(t, .8, 2.6, 80, (180, 900)) * .5 + creak(t, bow(t, .8, 1.8, 3.6, 4.6), 74) * .9 + water(t, bow(t, 1.4, 2.4, 3.4, 5.4)) * .6 + mix(n, (bell(3.4, 175, .25, 1., .35), 1.9, .75), *((thump(T(.6), R(44, 56), .16), s, .9) for s in (1.0, 1.55, 2.1, 2.5)))
    return y + bellows(t, line(t, (0, 44), (4.0, 48), (4.6, 78), (6, 44)), bow(t, 3.8, 4.4, 5.2, 6.1)) * 1.1
simple('CrabBell', 4.0, lambda t: bell(4.0, 175, .45, 1.1, .22) + mix(N(t), (splash(.8, .4), .0, .12)), loud=.17, wet=.30, room=3.0)
@cue('CrabKnock', 2.8, wet=.24, room=2.2)
def _(t): n = N(t); return mix(n, *((shell(T(.5), R(160, 190), 1.1) + thump(T(.5), 66, .09, .6) * .9 + rubble(T(.5), .01, .1, 4) * .15, s, 1.) for s in (.02, .58, 1.14, 1.70)))
@cue('CrabCrash', 1.9, loud=.18, wet=.22)
def _(t): return thump(t, 40, .26) * 1.6 + shell(t, 150, 1.2) + crack(t, 1., 700) * .7 + rubble(t, .04, .9, 60, (160, 1000)) * .6 + mix(N(t), (bell(1.7, 175, .3, .35, .3), .03, .5), (splash(1.3, 1.2), .05, .5))
simple('CrabTopple', 2.4, lambda t: creak(t, bow(t, 0, .1, .3, .6), 150) * .9 + bellows(t, line(t, (0, 88), (.5, 60), (1.4, 44)), bow(t, 0, .08, .4, 1.2)) * .6 + mix(N(t), (thump(T(1), 36, .3), .52, 1.7), (shell(T(.5), 140, 1.2), .52, 1.), (rubble(T(1.4), 0, 1., 46, (160, 900)), .55, .5), (splash(1.6, 1.8), .55, 1.), (bell(1.7, 175, .3, .5, .35), .56, .6)), loud=.18, wet=.22)
simple('CrabLeg', 1.1, lambda t: crack(t, 1.1, 900) + shell(t, 240, 1.3) * .9 + mix(N(t), (crack(T(.5), .8, 1500), .09, .6)) + gurgle(t, env(t, .06, .3, .03), 60) * .5, loud=.16)
simple('BellHit', 1.6, lambda t: bell(1.6, R(228, 238), .7, .30, .15) + shell(t, 420) * .3, loud=.15, wet=.22)
@cue('BellCrack', 2.8, loud=.18, wet=.26, room=2.4)
def _(t): n = N(t); y = bell(2.8, 233, .9, .34, .05); y = np.tanh(y * 1.5 * (1 + .9 * np.sign(np.sin(2 * np.pi * 71 * t)) * env(t, .01, .5, .01))); return y + crack(t, 1.2, 2100) * .8 + mix(n, (struck(T(1.4), 311, BELL[1:9], (.5, .4, .3, .3, .2, .2, .1, .1), None, .6), .42, .7), (struck(T(1.4), 277, BELL[1:9], (.5, .4, .3, .3, .2, .2, .1, .1), None, .6), .66, .5), (thump(T(.5), 70, .1), .41, .8), (rubble(T(1.), 0, .6, 14, (500, 2200)), .44, .3))
@cue('CrabMolt', 5.0, loud=.13, wet=.2)
def _(t): return creak(t, line(t, (0, .1), (2.4, .7), (4.2, 1), (5, .5)), 70) * 1.1 + gurgle(t, line(t, (0, .2), (3, .8), (5, .4)), 46) * .7 + sum(at(crack(T(.4), R(.4, .8), R(700, 1700)), s, N(t)) * R(.3, .7) for s in (1.1, 2.0, 2.7, 3.2, 3.6, 3.95, 4.3)) + shaped(t, line(t, (0, 300), (5, 520)), .4) * line(t, (0, .1), (5, .6)) * .4
simple('CrabCrack', 1.0, lambda t: crack(t, 1.3, R(700, 1000)) + shell(t, 190, 1.2) * .8 + thump(t, 60, .08) * .6, loud=.17)
@cue('CrabSplit', 3.0, loud=.18, wet=.22, room=2.2)
def _(t): n = N(t); wet_ = bow(t, .1, .5, 1.3, 2.6); return mix(n, *((crack(T(.6), 1.2, R(500, 1400)) + shell(T(.6), R(130, 220), 1.2) * .7, s, g) for s, g in ((0, 1.2), (.16, .8), (.34, 1.), (.62, .9), (.98, .7)))) + creak(t, wet_, 190) * .8 + shaped(t, line(t, (0, 260), (1.2, 900), (3, 300)), .5) * wet_ * 1.1 + bubbles(t, 60, 150, 700, wet_) * .6 + thump(t, 44, .3) * 1.1 + mix(n, (splash(1.8, 1.5), .9, .6))
simple('CrabPincer', 2.1, lambda t: creak(t, bow(t, 0, .4, .8, 1.02), 100) * .7 + gurgle(t, bow(t, .1, .5, .8, 1.05), 60) * .5 + shaped(t, line(t, (0, 300), (.95, 420), (1.08, 900), (2.1, 300)), .5) * env(t, start('CrabPincer') - .10, .12, .05) * 1.6 + mix(N(t), (shell(T(.6), 210, 1.4) + crack(T(.6), .7, 1300) * .5, ends('CrabPincer') - .04, 1.3)), loud=.17)
simple('CrabShear', 2.2, lambda t: creak(t, bow(t, 0, .4, .8, 1.0), 120) * .6 + sum(shaped(t, 620, .5) * env(t, start('CrabShear') - .06 + d, .15, .05) * 1.5 for d in (0, .10)) + mix(N(t), (scrape(T(.35), bow(T(.35), 0, .05, .2, .35), (700, 1900)), start('CrabShear') + .12, 1.1), (shell(T(.6), 260, 1.3), ends('CrabShear') - .08, 1.1), (shell(T(.6), 230, 1.3), ends('CrabShear') - .03, 1.)), loud=.17)
@cue('CrabScuttle', 3.0, loud=.18)
def _(t):
    n = N(t); a, b = start('CrabScuttle'), ends('CrabScuttle'); k = np.arange(a - .25, b, .062); return creak(t, bow(t, 0, .4, .7, .95), 80) * .7 + mix(n, *((shell(T(.3), R(260, 400)) + thump(T(.3), R(60, 80), .05) * .8, s + R(-.01, .01), R(.5, 1.)) for s in k)) + shaped(t, 160, .7) * bow(t, a - .1, a + .2, b - .1, b + .5) * 1.3 + water(t, bow(t, a, a + .3, b, b + .6)) * .5 + scrape(t, bow(t, b - .1, b, b + .25, b + .55), (500, 280)) * .8
@cue('CrabSlam', 4.0, loud=.20, wet=.24, room=2.4)
def _(t): n = N(t); a = start('CrabSlam') + .06; return creak(t, bow(t, 0, .5, 1., 1.25), 90) * .8 + gurgle(t, bow(t, .2, .8, 1.1, 1.3), 52) * .8 + shaped(t, line(t, (0, 200), (1.2, 260), (1.5, 620), (4, 200)), .6) * env(t, a - .22, .2, .1) * 1.2 + mix(n, (thump(T(1.8), 30, .5), a, 2.4), (shell(T(.6), 120, 1.3), a, 1.1), (splash(2.2, 2.4), a, 1.5), (rubble(T(1.8), 0, 1.2, 50, (150, 800)), a + .02, .5), (bell(2.2, 175, .3, .5, .35), a, .6)) + creak(t, bow(t, a + .7, a + 1.2, a + 1.9, a + 2.3), 60) * .5
simple('CrabToll', 5.2, lambda t: sum(creak(t, bow(t, s, s + .2, s + .3, s + .5), 50) * .7 for s in (.1, .7, 1.3, 1.9)) + mix(N(t), (bell(2.6, 175, .5, 1.1, .1) * 1.0, start('CrabToll') - .02, 1.5), (shell(T(.5), 240, 1.4), start('CrabToll') - .02, .9)), loud=.19, wet=.30, room=3.0)
simple('CrabFroth', 3.6, lambda t: breath(t, bow(t, .1, .7, 1., 1.15), 420) * .9 + bubbles(t, 90, 220, 1300, bow(t, 1.0, 1.3, 2.5, 3.1)) * 1.1 + gurgle(t, bow(t, 1., 1.3, 2.4, 3.1), 66) * .8, loud=.14)
simple('CrabShutter', 3.8, lambda t: mix(N(t), (shell(T(.6), 200, 1.4), .42, 1.2), (shell(T(.6), 180, 1.4), .48, 1.1), (thump(T(.8), 44, .2), ends('CrabShutter') + .03, 1.4), (shell(T(.6), 260, 1.4), ends('CrabShutter') + .04, 1.), (splash(1.0, .9), ends('CrabShutter') + .05, .5)) + creak(t, bow(t, .7, 1.2, 2.2, 2.7), 40) * .6 + shaped(t, 700, .5) * env(t, ends('CrabShutter') - .04, .16, .04) * 1.4, loud=.17)
simple('CrabBrood', 3.0, lambda t: mix(N(t), *((shell(T(.5), R(190, 220), 1.2) + thump(T(.5), 72, .08, .6), s, 1.) for s in (1.0, 1.34, 1.67, 2.01))) + gurgle(t, bow(t, .1, .5, .8, 1.), 58) * .5, loud=.15, wet=.24, room=2.2)


# ==== The bishop ==========================================================================================================================
simple('BishopIdle', 3.0, lambda t: breath(t, bow(t, .1, .9, 1.1, 1.6), 520) * .7 + breath(t, bow(t, 1.6, 2.1, 2.3, 2.9), 380) * .7 + throat(buzz(line(t, (0, 62), (3, 54)), t, 1., .06), 'u') * bow(t, .3, .8, 1.6, 2.6) * .7 + bubbles(t, 14, 200, 700, bow(t, .3, 1, 2, 2.8)) * .5 + drops(t, 5) * .2, loud=.10)
simple('BishopAlert', 2.0, lambda t: roar(t, line(t, (0, 66), (.35, 104), (1.7, 62)), bow(t, 0, .2, .9, 1.9), .45, ('o', 'a'), .45), loud=.16, wet=.22, room=2.2)
simple('BishopHurt', .9, lambda t: roar(t, line(t, (0, 128), (.9, 84)), bow(t, 0, .05, .25, .85), .4, ('a', 'o'), .55) + shaped(t, 1100, .6) * env(t, 0, .05) * .7, loud=.15)
simple('BishopStun', 2.0, lambda t: roar(t, line(t, (0, 96), (.6, 72), (2, 50)), bow(t, 0, .12, .8, 1.9), .8, ('a', 'u'), .3) * .9 + mix(N(t), (struck(T(1.2), 420, (1, 1.5, 2.7, 4.2), (.4, .3, .2, .1), None, .6), .12, .35)), loud=.15)
@cue('BishopDeath', 5.6, loud=.17, wet=.28, room=2.8)
def _(t): n = N(t); return roar(t, line(t, (0, 118), (1.2, 82), (3.4, 46), (5.4, 34)), bow(t, 0, .2, 1.6, 4.6), .8, ('a', 'u'), .5) + breath(t, bow(t, 3.2, 3.9, 4.4, 5.4), 340) * .6 + mix(n, (thump(T(1.2), 40, .3), 2.6, 1.3), (splash(1.8, 1.4), 2.62, .9), (struck(T(1.6), 260, (1, 1.48, 2.2, 3.1, 4.7), (.8, .6, .4, .3, .2), None, .7), 3.0, .6), (struck(T(1.4), 290, (1, 1.48, 2.2, 3.1, 4.7), (.6, .5, .3, .2, .1), None, .7), 3.4, .35)) + bubbles(t, 20, 160, 600, bow(t, 3, 3.6, 4.6, 5.5)) * .7
simple('BishopStep', .9, lambda t: mix(N(t), (splash(.8, .7), .02, .7)) + thump(t, R(52, 62), .12, .4) * .8 + shaped(t, line(t, (0, 500), (.9, 260)), .5) * bow(t, .1, .25, .4, .85) * .9 + scrape(t, bow(t, .1, .2, .4, .8), (420, 260)) * .4, takes=4, loud=.12)
simple('BishopGrip', .9, lambda t: struck(t, R(330, 360), (1, 1.52, 2.4, 3.7, 5.3), (.30, .22, .15, .08, .05), None, .8) * .7 + shaped(t, 900, .5) * env(t, 0, .05) * 1. + thump(t, 90, .05) * .5, loud=.14)
@cue('BishopRoar', 3.6, loud=.20, wet=.30, room=3.0)
def _(t): e = bow(t, 0, .35, 2.0, 3.4); f = line(t, (0, 84), (.4, 132), (1.6, 120), (3.4, 70)); return roar(t, f, e, .45, ('o', 'a'), .7) * 1.1 + roar(t, f * .667, e, .3, ('u', 'o'), .4) * .6 + choir(3.6, (50, 57), 'a', 2, .2) * e * .7 + water(t, bow(t, .3, 1., 2., 3.5)) * .35
@cue('BishopDraw', 2.3, loud=.17, wet=.24)
def _(t): e = bow(t, .05, .3, .9, 1.2); return scrape(t, e, (420, 1500)) * 1.3 + creak(t, e, 200) * .8 + mix(N(t), (struck(T(1.3), 392, (1, 1.50, 2.02, 2.98, 4.1, 5.4), (1.0, .8, .6, .5, .3, .2), None, .5), 1.05, 1.1), (crack(T(.5), .8, 1200), 1.04, .7), (splash(.8, .5), 1.1, .3))
simple('BishopStrike', 1.6, lambda t: struck(t, 294, (1, 1.50, 2.02, 2.98, 4.1, 5.4), (.9, .7, .5, .4, .25, .15), None, .9) * .8 + thump(t, 46, .24) * 1.4 + rubble(t, .02, .5, 18, (260, 1300)) * .35 + mix(N(t), (splash(1.0, .8), .01, .5)), loud=.17, wet=.26, room=2.4)
simple('BishopThrust', 2.9, lambda t: breath(t, bow(t, .3, 1.0, 1.4, 1.65), 480) * .7 + throat(buzz(70, t, 1., .05), 'o') * bow(t, .6, 1.2, 1.5, 1.7) * .7 + shaped(t, line(t, (0, 400), (1.6, 500), (1.8, 1500), (2.9, 400)), .45) * env(t, start('BishopThrust') - .10, .14, .06) * 2.0 + roar(t, line(t, (0, 120), (2.9, 100)), env(t, start('BishopThrust') - .05, .22, .04), .2, ('o', 'a'), .5) * .8, loud=.17)
simple('BishopReap', 2.4, lambda t: breath(t, bow(t, .1, .5, .8, .95), 560) * .6 + shaped(t, line(t, (0, 300), (.9, 420), (1.15, 1100), (1.5, 500), (2.4, 300)), .5) * bow(t, start('BishopReap') - .12, start('BishopReap') + .10, ends('BishopReap'), ends('BishopReap') + .35) * 2.1 + roar(t, 108, env(t, start('BishopReap'), .22, .05), .2, ('o', 'a'), .4) * .7 + mix(N(t), (splash(1.0, .8), start('BishopReap') + .16, .45)), loud=.17)
simple('BishopHarpoon', 3.4, lambda t: breath(t, bow(t, .2, .8, 1.0, 1.12), 520) * .7 + roar(t, line(t, (0, 100), (1.2, 140), (3, 80)), env(t, start('BishopHarpoon') - .02, .24, .04), .2, ('o', 'a'), .5) * .9 + shaped(t, line(t, (0, 700), (1.15, 900), (1.4, 2100), (3.4, 700)), .3) * env(t, start('BishopHarpoon'), .26, .03) * 1.7 + chain(t, 4, 1.) * .1, loud=.17)
@cue('BishopBreach', 4.4, loud=.19, wet=.24, room=2.4)
def _(t): a = start('BishopBreach'); return breath(t, bow(t, 0, .3, .5, .6), 520) * .6 + mix(N(t), (splash(1.3, 1.4), .55, .9), (splash(2.0, 2.4), a - .35, 1.5), (thump(T(1.4), 38, .36), a + .08, 1.7), (splash(1.6, 1.8), a + .1, 1.)) + shaped(t, line(t, (0, 120), (a, 260), (4.4, 120)), .5) * bow(t, .9, 1.7, a - .4, a) * 1.0 + bubbles(t, 60, 150, 800, bow(t, .8, 1.6, a - .4, a)) * .7 + roar(t, line(t, (0, 90), (a, 130), (4.4, 80)), bow(t, a - .3, a - .1, a + .3, a + .8), .4, ('o', 'a'), .5)
simple('BishopFont', 4.0, lambda t: throat(buzz(line(t, (0, 98), (1.3, 131), (3, 98)), t, 1.05, .03), 'o', 'a', bow(t, .3, 1.2, 2.6, 3.4)) * bow(t, .2, .9, 2.8, 3.6) * .9 + choir(4.0, (43, 50), 'o', 2) * bow(t, .4, 1.2, 2.8, 3.8) * .7 + mix(N(t), (struck(T(1.4), 294, (1, 1.5, 2.02, 2.98, 4.1), (.9, .7, .5, .4, .25), None, .9) + thump(T(1.4), 52, .2), start('BishopFont') - .02, 1.1)) + bubbles(t, 50, 140, 700, bow(t, 1.4, 1.9, 2.9, 3.6)) * .6, loud=.16, wet=.28, room=2.6)
simple('BishopCrescent', 3.2, lambda t: breath(t, bow(t, .1, .6, .85, 1.), 560) * .6 + sum(shaped(t, line(t, (0, 350), (s, 420), (s + .25, 1200), (3.2, 400)), .5) * env(t, s - .06, .20, .07) * 1.7 + at(splash(1.2, 1.3), s + .06, N(t)) * .8 for s in (start('BishopCrescent') + .12, start('BishopCrescent') + .84)) + roar(t, 104, env(t, 1.05, .2, .04) + env(t, 1.8, .24, .04), .2, ('o', 'a'), .4) * .7, loud=.17)
simple('BishopHusk', 2.8, lambda t: choir(2.8, (38, 45, 52), 'u', 3, .25, to='a') * bow(t, .1, 1.0, 1.7, 2.6) * 1.2 + throat(buzz(line(t, (0, 65), (1.4, 92), (2.8, 65)), t, 1., .06), 'u') * bow(t, .1, .9, 1.6, 2.4) * .9 + mix(N(t), (crack(T(.6), .8, 900), 1.35, .6), (shell(T(.5), 170), 1.5, .7)), loud=.15, wet=.30, room=2.8)
@cue('BishopHour', 13.8, takes=1, loud=.17, wet=.30, room=3.2)
def _(t):
    n = N(t); L = 14.0; y = choir(13.8, (38, 45, 50, 53), 'o', 3, .2, to='a') * bow(t, .4, 3., 11., 13.6) * .9 + water(t, bow(t, .8, 4., 10.5, 13.6), .8) * .7
    for s in (.173, .507, .840): y += at(bell(4.6, 147, .5, 1.1, .1), s * L, n) * 1.4 + at(thump(T(1.4), 34, .4), s * L, n) * 1.3
    return y


# ==== The sea ==============================================================================================================================
simple('SeaWave', 2.4, lambda t: water(t, bow(t, 0, .35, .9, 2.3), 1.3, 1.3) + mix(N(t), (splash(1.4, 1.4), .75, .6)) + shaped(t, line(t, (0, 200), (.8, 700), (2.4, 240)), .7) * bow(t, .1, .7, .9, 2.0) * 1.1, loud=.16)
simple('Geyser', 1.6, lambda t: thump(t, 58, .12) * 1.1 + splash(1.6, 1.5, 1.2) + shaped(t, line(t, (0, 300), (.2, 1500), (1.6, 500)), .7) * env(t, .01, .28, .02) * 1.4 + drops(t, 22) * .35, loud=.17)
simple('Harpoon', 1.0, lambda t: shaped(t, line(t, (0, 1200), (.2, 2400), (1, 700)), .3) * env(t, 0, .22, .01) * 1.6 + struck(t, 480, (1, 1.5, 2.6, 4.), (.25, .2, .1, .07), None, .3) * .35, loud=.14)
simple('Dive', 1.5, lambda t: splash(1.5, 1.6, .8) + bubbles(t, 80, 160, 900, env(t, .08, .5, .05)) * .9, loud=.16)
simple('HallDrain', 4.2, lambda t: shaped(t, line(t, (0, 260), (2, 420), (4.2, 180)), .6) * bow(t, 0, .8, 2.6, 4.1) * 1.2 + gurgle(t, bow(t, .3, 1.2, 3.2, 4.1), 44) * 1. + bubbles(t, 44, 140, 760, bow(t, .4, 1.4, 3.2, 4.1)) * .8 + grindstone(t, bow(t, 0, .1, .5, .9), 140, 16) * .6, loud=.15, wet=.24, room=2.4)
simple('HallFlood', 4.6, lambda t: water(t, line(t, (0, 0), (1.2, .5), (3, 1), (4, .7), (4.6, 0)), 1., 1.4) + shaped(t, 74, .6) * bow(t, .2, 1.6, 3.4, 4.5) * 1.6 + mix(N(t), (bell(3.2, 131, .2, .9, .6), .5, .5)), loud=.16, wet=.26, room=2.6)
simple('Bubble', .5, lambda t: bubbles(t, 30, 160, 520, env(t, 0, .16, .01)) + at(bubble(R(170, 240), .16, 1.1), .01, N(t)) * 1.2, loud=.11)
simple('BubblePop', .4, lambda t: hp(white(N(t)), 1400) * env(t, 0, .012, .0004) * 1.3 + at(bubble(R(420, 620), .09, 2.2), 0, N(t)) + drops(t, 5, 1500, 3600) * .5, loud=.12)


# ==== The Relicback =========================================================================================================================
def chitter(t, e, rate=24., f=1500.):
    ph = np.cumsum(np.broadcast_to(rate, t.shape) * (1 + .3 * lp(white(len(t)), 6) * 12)) / SR; i = np.flatnonzero(np.diff(np.floor(ph)) > 0); tick = np.zeros(len(t)); tick[i] = rng.uniform(.4, 1, len(i)); u = T(.03); return signal.fftconvolve(tick, struck(u, f, (1, 1.6, 2.7, 4.2), (.007, .005, .004, .003), None, .6, .06))[:len(t)] * e
def cup(t, f=1180., soft=1.): return struck(t, f, (1, 1.51, 2.74, 3.76, 5.1, 6.9), (.55 * soft, .42 * soft, .30 * soft, .2, .12, .08), (1, .7, .6, .4, .3, .2), .35)
simple('RelicbackIdle', 1.4, lambda t: chitter(t, bow(t, .05, .2, .7, 1.2), 13, 1900) * .8 + bubbles(t, 12, 600, 1700, bow(t, .1, .4, .8, 1.3)) * .4 + cup(t, R(1100, 1260), .3) * .10, loud=.09)
simple('RelicbackAlert', .9, lambda t: chitter(t, bow(t, 0, .06, .5, .85), 44, 1500) + cup(t, 1180, .5) * .35 + breath(t, bow(t, 0, .08, .3, .7), 2600) * .4, loud=.13)
simple('RelicbackHurt', .4, lambda t: shell(t, R(620, 760)) + chitter(t, env(t, .02, .1), 70, 2200) * .8 + cup(t, 1240, .2) * .25, loud=.13)
simple('RelicbackStun', .9, lambda t: chitter(t, env(t, 0, .4, .02), line(t, (0, 50), (.9, 9)), 1300) + cup(t, 1100, .5) * .4, loud=.12)
simple('RelicbackDeath', 1.5, lambda t: chitter(t, env(t, 0, .4, .01), line(t, (0, 60), (1.5, 6)), 1500) + crack(t, .6, 2000) * .4 + mix(N(t), (cup(T(1.0), 1120), .5, .8), (cup(T(.8), 1140, .7), .72, .4), (cup(T(.6), 1150, .5), .86, .22)), loud=.14)
simple('RelicbackStep', .22, lambda t: sum(at(shell(T(.1), R(900, 1500)) * R(.3, .9), s, N(t)) for s in (0, R(.03, .06), R(.08, .12))) + cup(t, 1200, .08) * .05, takes=5, loud=.08)
simple('RelicbackHide', .8, lambda t: chitter(t, env(t, 0, .06), 60, 1800) * .5 + scrape(t, bow(t, .02, .06, .12, .2), (1500, 2600)) * .3 + mix(N(t), (cup(T(.6), 980, .8) + thump(T(.6), 130, .04, .5) * .6, .16, 1.)), loud=.13)
simple('RelicbackBreak', 1.4, lambda t: cup(t, 1010, 1.3) + crack(t, .9, 3000) * .5 + mix(N(t), (cup(T(1.), 1390, .6), .20, .4), (cup(T(.8), 1560, .4), .34, .25)) + glass(t, 3200, 4) * .2 + thump(t, 120, .06) * .6, loud=.16)
simple('RelicPinch', 1.1, lambda t: chitter(t, bow(t, 0, .1, .3, .44), 40, 1400) * .6 + shaped(t, 1300, .4) * env(t, start('RelicPinch') - .05, .06, .02) * 1.2 + mix(N(t), (shell(T(.3), 640, 1.4), ends('RelicPinch') - .02, 1.1)), loud=.13)
simple('RelicRush', 1.7, lambda t: chitter(t, bow(t, 0, .2, .5, .62), 30, 1200) * .6 + mix(N(t), *((shell(T(.12), R(700, 1300)), s, R(.4, .9)) for s in np.arange(start('RelicRush') - .05, ends('RelicRush'), .034))) + cup(t, 1100, .5) * .1 + mix(N(t), (cup(T(.6), 940, .5) + thump(T(.6), 110, .06), ends('RelicRush') - .06, .9)), loud=.14)


# ==== The Penitent ===========================================================================================================================
def moan(t, notes, e, vowel=('m', 'o'), wet=.35): k = float(t[int(np.argmax(e))] / t[-1]); return voice(t, line(t, *notes), e, ((0, vowel[0]), (max(.05, k), vowel[1]), (1, vowel[0])), 1.04, .018, .12, .10, .55, .12, 9, .10, wet, .5) * 1.0 + breath(t, e, 700) * .22
simple('PenitentIdle', 2.2, lambda t: moan(t, ((0, 118), (1.0, 131), (2.2, 110)), bow(t, .1, .6, 1.2, 2.1)) * .8 + breath(t, bow(t, .6, 1.2, 1.5, 2.1), 1500) * .4, loud=.09, wet=.26)
simple('PenitentAlert', 1.8, lambda t: moan(t, ((0, 131), (.5, 220), (1.2, 208), (1.8, 139)), bow(t, 0, .25, 1.0, 1.75), ('o', 'a')) + moan(t, ((0, 98), (.6, 147), (1.8, 98)), bow(t, .05, .4, .9, 1.7), ('o', 'a')) * .7, loud=.14, wet=.28)
simple('PenitentHurt', .7, lambda t: moan(t, ((0, 196), (.7, 131)), bow(t, 0, .05, .2, .65), ('a', 'o')) + shaped(t, 420, .6) * env(t, 0, .05) * .7, loud=.12)
simple('PenitentStun', 1.5, lambda t: moan(t, ((0, 165), (.6, 123), (1.5, 98)), bow(t, 0, .1, .6, 1.45), ('a', 'm'), .7), loud=.12)
simple('PenitentDeath', 2.8, lambda t: moan(t, ((0, 175), (.8, 139), (2.4, 82)), bow(t, 0, .15, 1., 2.3), ('a', 'm'), .8) + mix(N(t), (thump(T(.6), 70, .1, .5) + splash(.6, .4) * .5, 1.25, .8)) + breath(t, bow(t, 1.4, 1.9, 2.2, 2.75), 500) * .7, loud=.13, wet=.24)
simple('PenitentStep', .5, lambda t: shaped(t, line(t, (0, 700), (.5, 340)), .6) * env(t, .02, .07, .012) * 1. + thump(t, R(88, 105), .04, .3) * .5 + breath(t, bow(t, .05, .15, .25, .45), 2400) * .18 + drops(t, 2, 1200, 2600) * .15, takes=5, loud=.07)
@cue('PenitentSong', 16.0, takes=2, loud=.11, wet=.34, room=3.4, fade=.4)
def _(t):
    # Four lines in the old mode, a breath between each, nobody quite together.
    n = N(t); y = np.zeros(n); P = [((50, 57), (53, 57), (52, 55), (50, 57)), ((57, 62), (55, 60), (53, 57), (52, 57)), ((53, 60), (52, 59), (50, 57), (48, 55)), ((50, 57), (49, 57), (50, 53), (50, 57))]
    for i, line_ in enumerate(P):
        for j, chord in enumerate(line_): d = 1.35 if j == 3 else 1.02; s = i * 4.0 + j * .92 + R(0, .04); q = T(d); y += at(choir(d, chord, 'oaou'[j], 3, .22, .005) * bow(q, 0, .22, d - .35, d), s, n)
    return y + bubbles(t, 5, 160, 600) * .3 + shaped(t, 420, .8) * .05
simple('CandleOut', .7, lambda t: shaped(t, line(t, (0, 2200), (.7, 900)), .6) * env(t, 0, .10, .004) * 1. + breath(t, env(t, .02, .16, .02), 3200) * .5, loud=.08)
simple('PenitentClutch', 1.9, lambda t: moan(t, ((0, 110), (.6, 147), (.9, 196), (1.9, 110)), bow(t, .1, .6, .95, 1.4), ('o', 'a')) + shaped(t, line(t, (0, 400), (.8, 800), (1.9, 400)), .5) * env(t, start('PenitentClutch') - .06, .12, .05) * 1.2, loud=.13)
simple('PenitentStaff', 2.3, lambda t: moan(t, ((0, 123), (.8, 165), (1.1, 220), (2.3, 110)), bow(t, .2, .8, 1.15, 1.7), ('o', 'a')) * .9 + shaped(t, line(t, (0, 300), (.95, 420), (1.15, 1000), (2.3, 300)), .45) * bow(t, start('PenitentStaff') - .08, start('PenitentStaff') + .10, ends('PenitentStaff') - .02, ends('PenitentStaff') + .15) * 1.9 + mix(N(t), (struck(T(.7), 610, (1, 1.6, 2.5, 3.9), (.2, .15, .1, .06), None, .7) * .6 + thump(T(.7), 84, .08) * .9, ends('PenitentStaff') - .02, 1.)), loud=.14)


# ==== The Vigil Saint ============================================================================================================================
# It makes none itself: not a step, not a breath. What is heard is what is in it, and what is left when it goes.
simple('VigilSaintIdle', 3.2, lambda t: sum(at(thump(T(.4), R(50, 58), .10, .15) * g, s, N(t)) for s, g in ((.30, .55), (.52, .35), (1.42, .5), (1.63, .32), (2.5, .5), (2.7, .3))) + lp(voice(t, line(t, (0, 88), (1.6, 74), (3.2, 86)), bow(t, .3, .9, 1.3, 1.8) + .8 * bow(t, 1.9, 2.3, 2.6, 3.1), ((0, 'h'), (.5, 'u'), (1, 'h')), 1.35, .08, .3, .4, 1.3, .5, 14, .4), 420) * .9 + scrape(t, bow(t, 2.0, 2.2, 2.4, 2.7), (260, 420)) * .05, loud=.045, wet=.10)      # with an ear to the stone: a heart, somebody breathing, a nail drawn over the inside of it
simple('VigilSaintAlert', 1.3, lambda t: thump(t, 34, .5, .1) * 1.5 + choir(1.3, (81, 82, 87, 88), 'a', 2, .1, .012) * bow(t, 0, .02, .12, 1.2) * .9 + sum(struck(t, f, (1, 1.43, 2.09, 2.83), (.5, .4, .3, .2), None, .2) * .22 for f in (587, 622, 1175)) + shaped(t, line(t, (0, 2400), (.3, 500), (1.3, 200)), .5) * env(t, 0, .10, .002) * .8, loud=.15, wet=.34, room=2.8)      # you turned round, and it was there
simple('VigilSaintStep', .5, lambda t: rubble(t, .0, .2, 4, (900, 2600)) * .3, takes=1, loud=.02)
simple('SaintKnock', .9, lambda t: thump(t, R(40, 47), .20, .5) * 1.6 + struck(t, R(150, 175), (1, 1.62, 2.4, 3.3, 4.9), (.12, .08, .05, .03, .02), None, .9) * .7 + crack(t, R(.4, .7), R(900, 1500)) * .5 + rubble(t, .03, .5, 12, (500, 2600)) * .35, takes=5, loud=.17, wet=.26, room=2.4)      # from within
@cue('SaintBreach', 1.8, loud=.18, wet=.24, room=2.4)
def _(t): return thump(t, 44, .22) * 1.4 + crack(t, 1.3, 1000) + mix(N(t), (crack(T(.6), .9, 1900), .05, .8), (rubble(T(1.4), .0, .9, 46, (300, 2600)), .03, .8), (chain(T(.8), 9, .5), .10, .35)) + lp(howl(t, line(t, (0, 300), (.2, 520), (1.2, 380), (1.8, 240)), bow(t, .05, .2, .9, 1.7)), 1300) * .9
@cue('SaintShatter', 4.0, loud=.21, wet=.26, room=2.8)
def _(t):
    # All of it above the waist, at once: the blow, the stone going every way, and the gold it was mended with ringing where it lands.
    n = N(t); return thump(t, 30, .5) * 2.2 + crack(t, 1.5, 700) * 1.2 + shaped(t, line(t, (0, 1800), (.3, 420), (4, 160)), .7) * env(t, 0, .16, .002) * 1.6 + mix(n, (crack(T(.7), 1.1, 1700), .03, .9), (crack(T(.7), .9, 1200), .09, .7), (rubble(T(3.2), .15, 1.9, 150, (220, 2400)), .10, 1.0), *((struck(T(1.), R(300, 760), (1, 1.9, 2.9, 4.4), (.06, .04, .03, .02), None, 1.) + thump(T(1.), R(60, 90), .07, .5) * .7, s, R(.35, .8)) for s in np.sort(rng.uniform(.45, 1.9, 13))), *((struck(T(1.2), R(1300, 2300), (1, 1.5, 2.6, 3.9), (.5, .35, .2, .1), None, .5), s, R(.08, .16)) for s in (.7, .95, 1.4, 1.75)))
@cue('SaintCrumble', 2.8, loud=.18, wet=.24, room=2.4)
def _(t): n = N(t); return crack(t, 1.1, 600) + thump(t, 42, .2) + grindstone(t, bow(t, 0, .1, .3, .8), 110, 18) * .8 + mix(n, (thump(T(1.2), 34, .3), .42, 1.7), (rubble(T(2.2), .0, 1.4, 90, (180, 1700)), .30, 1.0), *((struck(T(1.), R(210, 460), (1, 1.8, 2.8, 4.1), (.07, .05, .03, .02), None, 1.) + thump(T(1.), R(48, 72), .1, .6), s, R(.5, 1.)) for s in (.38, .47, .60, .82, 1.06)))
@cue('StatueStrike', .8, takes=4, loud=.13, wet=.18)
def _(t): return struck(t, R(420, 560), (1, 1.9, 2.9, 4.4), (.07, .05, .03, .02), None, 1.) + crack(t, .6, 2000) * .5 + rubble(t, .02, .3, 10, (700, 3000)) * .4
# An arm of marble, out of nothing: hardly a breath of air before it, and then all the weight of it.
@cue('SaintBlow', 1.5, takes=3, loud=.20, wet=.18, room=2.0)
def _(t): n = N(t); return shaped(t, line(t, (0, 420), (.07, 1500), (.12, 500), (1.5, 300)), .9) * bow(t, 0, .055, .070, .11) * .9 + mix(n, (thump(T(1.2), 47, .17, .7) * 1.9 + struck(T(1.2), R(290, 350), (1, 1.71, 2.63, 3.9), (.13, .09, .05, .03), None, .9) * .8 + crack(T(1.2), .8, 1300) * .7 + rubble(T(1.2), .02, .5, 16, (400, 2600)) * .35, .062, 1.))
# ---- A candle: a flint drawn twice, and the wick takes; a small flame that has come to the end of its wax; one twisted off its spike. And what is molten, in the sea.
def crackles(t, rate, e, lo=1800, hi=6500, d=.004):
    y = np.zeros(N(t)); k = sea_rng().poisson(rate * t[-1]); w = e[np.linspace(0, N(t) - 1, 300).astype(int)]; w = np.maximum(w, 0) / max(np.maximum(w, 0).sum(), 1e-9)
    for i in sea_rng().choice(300, k, p=w): f = np.exp(R(np.log(lo), np.log(hi))); q = T(R(.006, .02)); y += at((np.sin(2 * np.pi * f * q + R(0, 6)) * .5 + white(len(q)) * .5) * np.exp(-q / R(d * .4, d * 1.6)), (i + R(0, 1)) / 300 * t[-1], N(t)) * R(.15, 1.) ** 2
    return y
def sea_rng(): import sea; return sea.rng
@cue('CandleLight', 1.9, takes=2, loud=.085, wet=.22, room=1.8)
def _(t): n = N(t); flint = lambda: shaped(T(.16), line(T(.16), (0, 2300), (.16, 4300)), .8) * bow(T(.16), 0, .012, .05, .12) * 1.4 + crackles(T(.16), 180, env(T(.16), .02, .05, .004), 2200, 6500, .003) * 1.3 + struck(T(.16), R(2500, 3300), (1, 1.6), (.012, .008), None, .6) * .5; catch = env(t, .78, .16, .030) + .32 * bow(t, .8, 1.0, 1.3, 1.85); return mix(n, (flint(), .03, 1.), (flint(), .43, 1.2)) + lp(shaped(t, line(t, (0, 700), (.8, 700), (1.1, 380), (1.9, 300)), .8), 1600) * catch * (1 + .5 * lp(white(n), 14) * 12) * .9 + crackles(t, 26, bow(t, .78, .85, 1.2, 1.8), 1500, 5200) * .5
@cue('CandleGutter', 1.3, takes=4, loud=.075, wet=.2, room=1.8)
def _(t): n = N(t); e = bow(t, 0, .06, .75, 1.25); beat_ = np.clip(.45 + lp(white(n), 11) * 22, 0, 1.6); return lp(shaped(t, line(t, (0, 520), (.4, 760), (1.3, 360)), .9), 1700) * e * beat_ * 1.0 + crackles(t, 46, e * beat_, 1400, 6800) * 1.1 + hp(white(n), 5200) * .03 * e * beat_ ** 2
@cue('CandleTake', .6, takes=2, loud=.075, wet=.16, room=1.6)
def _(t): n = N(t); return shaped(t, line(t, (0, 900), (.16, 1500), (.6, 700)), .7) * bow(t, 0, .03, .12, .2) * .5 + mix(n, (thump(T(.2), 150, .02, .4) * .8 + crack(T(.2), .25, 1500) * .7, .15, 1.), (struck(T(.4), R(1900, 2300), (1, 1.52, 2.7), (.10, .06, .03), None, .2) * .35, .17, 1.))
@cue('LavaHiss', 2.6, takes=2, loud=.12, wet=.24, room=2.2)
def _(t): n = N(t); e = env(t, 0, .55, .020) + .35 * bow(t, .1, .5, 1.1, 2.5); return hp(shaped(t, line(t, (0, 5200), (.5, 4200), (2.6, 2600)), 1.0), 1500) * e * 1.5 + bubbles(t, 70, 160, 900, e) * .55 + crackles(t, 60, e, 700, 4200, .006) * .7 + thump(t, 62, .10, .3) * .5
@cue('VigilSaintDeath', 3.2, loud=.18, wet=.24, room=2.4)
def _(t): a = 1.45; return crack(t, 1.1, 900) + grindstone(t, bow(t, .1, .5, 1.1, 1.45), 110, 13) * .9 + mix(N(t), (thump(T(1.4), 34, .34) * 2. + crack(T(1.4), 1.2, 800) + struck(T(1.4), 380, (1, 1.8, 2.9, 4.3), (.09, .06, .04, .02), None, 1.), a, 1.1), (rubble(T(1.7), 0, 1.3, 70, (260, 2400)), a, .7), (struck(T(1.2), 1320, (1, 1.51, 2.74, 3.76), (.5, .4, .3, .2), None, .3), a + .30, .3)) + choir(3.2, (45, 52), 'o', 2, .2) * bow(t, .1, .7, 1.2, 2.2) * .4
simple('VigilSaintHurt', .6, lambda t: struck(t, R(520, 640), (1, 1.9, 2.9, 4.4), (.05, .035, .02, .014), None, 1.) + crack(t, .8, 2400) * .5 + rubble(t, .02, .3, 14, (700, 3000)) * .45, loud=.14)
simple('VigilSaintStun', 1.5, lambda t: crack(t, 1., 1100) * .8 + grindstone(t, bow(t, .05, .2, .7, 1.4), 150, 12) * .8 + rubble(t, .05, 1., 22, (500, 2400)) * .4, loud=.14)
simple('SaintSmite', 1.9, lambda t: grindstone(t, bow(t, 0, .15, .4, .6), 160, 26) * .7 + shaped(t, line(t, (0, 200), (.6, 300), (.8, 700), (1.9, 200)), .5) * env(t, start('SaintSmite') - .05, .12, .05) * 1.5 + mix(N(t), (thump(T(1), 42, .24) * 1.7 + struck(T(1), 430, (1, 1.9, 3.1, 4.6), (.06, .04, .03, .02), None, 1.) * .8 + rubble(T(1), .01, .6, 26, (300, 1800)) * .5, ends('SaintSmite') - .05, 1.)), loud=.18)


# ==== What was in it ============================================================================================================================
def howl(t, f, e, grit=1.):
    # Somebody who has not used it for four hundred years: it breaks in two on the way out, and there is something lower under it that is not a throat at all.
    k = float(t[int(np.argmax(e))] / t[-1]); v = ((0, 'e'), (max(.05, k * .7), 'a'), (min(.9, k + .4), 'e'), (1, 'i')); y = voice(t, f, e, v, .94, .07, .34, .22, .75, .55 * grit, 44, .85 * grit) + voice(t, np.asarray(f) * 1.059, e * (.6 + .4 * np.sin(2 * np.pi * 7.3 * t) ** 2), v, .86, .09, .4, .0, .5, .6 * grit, 60, .9 * grit) * .7
    # Overdriven, as a throat is that has torn: what makes it hurt lies between two and five thousand.
    m = np.abs(y).max() + 1e-9; y = np.tanh(3.2 * y / m) * m * .55; tear = np.abs(lp(white(len(t)), 70)); tear = tear / (tear.mean() + 1e-9); y = y + 1.9 * hp(y, 1900) + shaped(t, 3900, .55) * e * (.35 + .65 * np.clip(tear, 0, 2)) * .42 * grit
    return y + voice(t, np.asarray(f) * .125 + 12, e, ((0, 'o'), (.5, 'a'), (1, 'u')), 1.7, .08, .35, .5, .3, .5, 16, .5) * .75 + scrape(t, e, (2300, 3600)) * .16
def gasp(t, a, b, f=1500): return breath(t, bow(t, a, b - .04, b - .02, b), f) * 1.1 + voice(t, line(t, (0, 210), (b, 330)), bow(t, a, b - .04, b - .02, b), ((0, 'i'), (1, 'e')), .9, .12, .4, .3, 1.6, .5, 30, .7) * .3
def rattle(t, e, f=74.): return voice(t, f * (1 + .1 * np.sin(2 * np.pi * .7 * t)), e, ((0, 'h'), (.5, 'e'), (1, 'h')), 1.2, .14, .5, .7, 1.0, .8, 18, .7, .25)
def slap(d=.3, g=1.): t = T(d); return (lp(white(len(t)), 1500) * env(t, 0, .018, .001) * 1.2 + thump(t, R(76, 98), .04, .5) * .8 + sum(at(struck(T(.12), R(1900, 3300), (1, 1.7, 2.6), (.012, .008, .006), None, .8) * .22, R(0, .03), len(t)) for _ in range(4))) * g      # a bare hand on stone, and the nails after it
simple('ImmuredIdle', 2.6, lambda t: rattle(t, bow(t, .1, .7, 1.0, 1.3) + .8 * bow(t, 1.5, 1.9, 2.1, 2.5)) * 1. + chain(t, 5, 2.2) * .16 + breath(t, bow(t, .1, .7, 1., 1.3), 1300) * .2, loud=.075)
@cue('ImmuredAlert', 2.1, loud=.19, wet=.30, room=2.8)
def _(t): return gasp(t, .02, .40) * .8 + howl(t, line(t, (0, 420), (.42, 520), (.56, 1010), (.95, 1120), (1.2, 900), (1.36, 640), (2.1, 300)), bow(t, .40, .52, 1.15, 1.52)) * 1.3 + chain(t, 9, 1.4) * .15
simple('ImmuredHurt', .7, lambda t: howl(t, line(t, (0, 780), (.12, 940), (.7, 420)), bow(t, 0, .03, .2, .62)) + slap(.7, .5) + chain(t, 4, .3) * .25, loud=.15)
simple('ImmuredStun', 1.9, lambda t: rattle(t, bow(t, 0, .15, .9, 1.8), 62) + howl(t, line(t, (0, 520), (.5, 380), (1.9, 210)), bow(t, 0, .06, .3, .8), .6) * .6 + chain(t, 6, .9) * .25, loud=.13)
@cue('ImmuredDeath', 3.4, loud=.18, wet=.28, room=2.6)
def _(t): n = N(t); return howl(t, line(t, (0, 700), (.35, 980), (1.1, 700), (1.7, 340), (3.4, 160)), bow(t, 0, .10, .9, 1.8)) * 1.1 + rattle(t, bow(t, 1.5, 2.0, 2.4, 3.3), 54) * .8 + mix(n, (thump(T(.9), 48, .2), 1.12, 1.1), (slap(.5, 1.2), 1.12, 1.), (thump(T(.9), 42, .24), 1.60, 1.3), (chain(T(1.2), 14, .7), 1.58, .5), (struck(T(1.4), 640, (1, 1.48, 2.2, 3.1, 4.7), (.7, .5, .3, .2, .1), None, .6), 1.64, .35)) + breath(t, bow(t, 2.3, 2.7, 3.0, 3.35), 700) * .5
simple('ImmuredStep', .42, lambda t: slap(.42) + at(chain(T(.3), 3, .14) * .35, .03, N(t)), takes=6, loud=.12)
simple('ImmuredRake', 1.5, lambda t: rattle(t, bow(t, 0, .2, .3, .42), 90) * .6 + howl(t, line(t, (0, 480), (.45, 760), (1.5, 420)), bow(t, start('ImmuredRake') - .10, start('ImmuredRake') + .04, start('ImmuredRake') + .2, start('ImmuredRake') + .55)) * .9 + shaped(t, line(t, (0, 700), (.45, 1600), (1.5, 500)), .4) * env(t, start('ImmuredRake') - .02, .10, .03) * 1.5 + scrape(t, bow(t, start('ImmuredRake') + .06, start('ImmuredRake') + .12, start('ImmuredRake') + .2, start('ImmuredRake') + .34), (1500, 2900)) * .35 + at(chain(T(.6), 7, .4), start('ImmuredRake'), N(t)) * .35, loud=.17)
simple('ImmuredRend', 2.2, lambda t: gasp(t, .05, .52, 1200) * .8 + howl(t, line(t, (0, 420), (.6, 560), (.8, 960), (1.3, 620), (2.2, 300)), bow(t, start('ImmuredRend') - .12, start('ImmuredRend') + .02, start('ImmuredRend') + .3, start('ImmuredRend') + .8)) * 1.1 + shaped(t, line(t, (0, 500), (.7, 1300), (2.2, 400)), .45) * env(t, start('ImmuredRend') - .04, .14, .05) * 1.7 + mix(N(t), (slap(.4, 1.6) + thump(T(.4), 46, .16) * 1.4, ends('ImmuredRend') - .02, 1.2), (slap(.4, 1.4), ends('ImmuredRend') + .02, 1.), (scrape(T(.4), bow(T(.4), 0, .05, .2, .4), (1200, 2600)), ends('ImmuredRend') - .02, .4), (chain(T(.7), 10, .4), start('ImmuredRend'), .4)), loud=.18, wet=.2)
simple('ImmuredPounce', 2.3, lambda t: rattle(t, line(t, (0, .1), (.6, 1.), (.68, 0), (2.3, 0)), 58) * 1.1 + howl(t, line(t, (0, 500), (.66, 620), (.86, 1080), (1.3, 720), (2.3, 380)), bow(t, start('ImmuredPounce') - .04, start('ImmuredPounce') + .1, start('ImmuredPounce') + .4, start('ImmuredPounce') + .8)) * 1.1 + shaped(t, 620, .5) * bow(t, start('ImmuredPounce'), start('ImmuredPounce') + .12, start('ImmuredPounce') + .35, start('ImmuredPounce') + .5) * .7 + mix(N(t), (slap(.4, 1.5) + thump(T(.4), 50, .14) * 1.3, ends('ImmuredPounce') - .02, 1.1), (slap(.4, 1.3), ends('ImmuredPounce') + .05, 1.), (chain(T(.8), 12, .5), ends('ImmuredPounce') - .02, .5)), loud=.18, wet=.2)
@cue('ImmuredHalo', 2.4, loud=.17, wet=.22, room=2.2)
def _(t): a = start('ImmuredHalo'); n = N(t); return howl(t, line(t, (0, 430), (.5, 690), (.8, 520), (2.4, 380)), bow(t, .28, .42, .6, .85)) * .8 + scrape(t, bow(t, .25, .4, .6, .72), (700, 1500)) * .7 + shaped(t, line(t, (0, 500), (a, 1500), (2.4, 600)), .35) * env(t, a, .16, .05) * 1.6 + mix(n, (struck(T(1.7), 523, (1, 1.48, 2.2, 3.1, 4.7), (.9, .7, .4, .3, .2), None, .6), a + .01, .5), (crack(T(.4), .5, 1500), .50, .6)) + howl(t, line(t, (0, 600), (2.4, 500)), env(t, a - .03, .2, .04)) * .6
@cue('HaloRing', 1.8, takes=4, loud=.15, wet=.3, room=2.4)
def _(t): f = R(500, 560); return struck(t, f, (1, 1.48, 2.2, 3.1, 4.7, 6.2), (.8, .6, .4, .3, .2, .1), None, .9) + crack(t, .5, 1800) * .5 + rubble(t, .01, .3, 8, (700, 2600)) * .2
@cue('HaloFly', 1.2, takes=2, loud=.11, wet=.12)
def _(t): r = 9.; return shaped(t, 900, .3) * (.35 + .65 * np.maximum(0, np.sin(2 * np.pi * r * t)) ** 2) * bow(t, 0, .08, .8, 1.15) + osc(523 * (1 + .01 * np.sin(2 * np.pi * r * t)), t) * bow(t, 0, .1, .7, 1.1) * .12
@cue('ImmuredEmerge', 4.0, loud=.20, wet=.30, room=2.8)
def _(t):
    # The first breath in four hundred years, and what it does with it; then stone, nails, chain, and two hands on the floor.
    n = N(t); d = 2.7; return gasp(t, .0, .16, 1700) + howl(t, line(t, (0, 420), (.20, 620), (.36, 1080), (.70, 1190), (.98, 860), (1.25, 480), (4, 300)), bow(t, .15, .26, .92, 1.30)) * 1.35 + rattle(t, bow(t, 1.3, 1.6, 2.0, 2.2) + .7 * bow(t, 2.3, 2.6, 2.9, 3.6), 80) * .7 + scrape(t, bow(t, 1.18, 1.3, 1.7, 1.95), (900, 2100)) * .45 + mix(n, (slap(.4, 1.2), .45 * d, .9), (slap(.4, 1.), .45 * d + .06, .8), (rubble(T(1.2), 0, .8, 26, (400, 2200)), 1.3, .5), (slap(.4, 1.5) + thump(T(.4), 52, .14), .70 * d, 1.), (slap(.4, 1.6) + thump(T(.4), 46, .18) * 1.3, .77 * d, 1.1), (chain(T(1.6), 26, 1.1), 1.4, .5))


# ==== The Sluice Eel =================================================================================================================================
def swirl(t, e, f=420): return shaped(t, f * (1 + .5 * np.sin(2 * np.pi * 2.2 * t)), .6) * e + bubbles(t, 26, 240, 1000, e) * .5
simple('SluiceEelIdle', 1.8, lambda t: swirl(t, bow(t, .1, .6, 1., 1.7)) * .9 + breath(t, bow(t, .6, .9, 1.1, 1.5), 1300) * .2, loud=.08)
simple('SluiceEelAlert', 1.1, lambda t: breath(t, bow(t, 0, .08, .5, 1.05), 2300) * 1.1 + roar(t, line(t, (0, 150), (.3, 205), (1.1, 120)), bow(t, 0, .1, .4, 1.), .6, ('u', 'e'), .8, 1.15) * .9, loud=.14)
simple('SluiceEelHurt', .5, lambda t: roar(t, line(t, (0, 260), (.5, 150)), bow(t, 0, .03, .12, .45), .4, ('e', 'u'), .8, 1.15) + swirl(t, env(t, 0, .1)) * .7, loud=.13)
simple('SluiceEelStun', 1.3, lambda t: sum(at(shaped(T(.18), R(500, 900), .6) * env(T(.18), 0, .04, .004) * 1.6 + thump(T(.18), R(120, 160), .03, .6), s, N(t)) for s in (.02, .24, .41, .66, .82, 1.02)) + breath(t, bow(t, .1, .3, .7, 1.2), 1800) * .5, loud=.13)
simple('SluiceEelDeath', 2.0, lambda t: roar(t, line(t, (0, 220), (.5, 150), (1.6, 70)), bow(t, 0, .1, .6, 1.6), .9, ('e', 'u'), .8, 1.15) * .9 + mix(N(t), (splash(1.2, 1.), .7, .8)) + bubbles(t, 40, 200, 800, bow(t, .8, 1.1, 1.5, 1.95)) * .8, loud=.14)
simple('SluiceEelStep', .6, lambda t: swirl(t, bow(t, 0, .15, .25, .58), R(360, 560)), takes=4, loud=.06)
simple('EelBite', 1.4, lambda t: breath(t, bow(t, 0, .2, .4, .5), 1900) * .5 + swirl(t, env(t, start('EelBite') - .12, .2, .06), 700) * 1.6 + mix(N(t), (shell(T(.3), 780, 1.6) + shell(T(.3), 640, 1.4) * .8, start('EelBite') + .10, 1.2), (splash(.8, .7), start('EelBite') + .02, .6)), loud=.15)
simple('EelLash', 1.7, lambda t: swirl(t, bow(t, .1, .5, .7, 1.2), 460) * 1. + shaped(t, line(t, (0, 260), (.6, 380), (.85, 1100), (1.7, 300)), .5) * bow(t, start('EelLash') - .08, start('EelLash') + .14, ends('EelLash') - .05, ends('EelLash') + .2) * 1.7 + mix(N(t), (splash(1., 1.2), start('EelLash') + .18, .9)), loud=.15)


# ==== The Votive =====================================================================================================================================
def shimmer(t, f, e): return sum(np.sin(2 * np.pi * f * r * t + R(0, 6)) * (.5 + .5 * np.sin(2 * np.pi * R(.6, 2.3) * t + R(0, 6))) * a for r, a in ((1, 1), (1.498, .6), (2.01, .5), (2.99, .3), (4.02, .2), (5.3, .12))) * e * .3
simple('VotiveIdle', 2.4, lambda t: shimmer(t, R(515, 535), bow(t, .1, .9, 1.4, 2.3)) + breath(t, bow(t, .3, 1.0, 1.3, 2.2), 1100) * .12, loud=.05)
simple('VotiveAlert', 1.1, lambda t: shimmer(t, line(t, (0, 520), (.5, 780), (1.1, 700))[0] * 1.2, bow(t, 0, .1, .4, 1.)) + glass(t, 2300, 3) * .4, loud=.10)
simple('VotiveHurt', .5, lambda t: glass(t, R(2300, 2800), 4) * .7 + at(bubble(R(300, 420), .14, 1.4), 0, N(t)) + hp(white(N(t)), 3000) * env(t, 0, .02) * .3, loud=.12)
simple('VotiveStun', 1.1, lambda t: shimmer(t, 390, env(t, 0, .4, .02)) * 1.4 + bubbles(t, 24, 300, 900, env(t, 0, .4, .02)) * .5, loud=.10)
simple('VotiveDeath', 1.6, lambda t: hp(white(N(t)), 1200) * env(t, 0, .02, .0005) * 1.2 + glass(t, 1900, 6) * .9 + mix(N(t), (splash(.9, .6), .02, .7)) + sum(at(glass(T(.4), R(2400, 4200), 2), s, N(t)) * R(.15, .4) for s in (.12, .2, .31, .45, .6)) + shimmer(t, 300, env(t, .05, .5, .05)), loud=.15)
simple('VotiveStep', .6, lambda t: shaped(t, 380, .5) * bow(t, 0, .18, .24, .58) * .8, takes=3, loud=.03)
@cue('VotiveShock', 1.6, loud=.16)
def _(t): e = env(t, start('VotiveShock') - .35, .30, .02) ; z = (rng.random(N(t)) < .012 * (e + .02)).astype(float) * rng.uniform(-1, 1, N(t)); return shimmer(t, 700, bow(t, 0, .4, .6, .85)) * .8 + signal.fftconvolve(z, hp(white(500), 1500) * np.exp(-np.arange(500) / 60))[:N(t)] * 1.3 + hp(np.sign(np.sin(2 * np.pi * 118 * t)) * e, 900) * .5 + mix(N(t), (hp(white(3000), 900) * np.exp(-np.arange(3000) / 420) * 1.6 + thump(T(.0625), 160, .03), start('VotiveShock') - .02, 1.))


# ==== The traps ========================================================================================================================================
simple('CenserSwing', 1.9, lambda t: creak(t, bow(t, .1, .3, .5, .8), 26) * .35 + chain(t, 9, 1.4, (700, 1700)) * .35 + shaped(t, line(t, (0, 200), (.8, 340), (1.9, 190)), .6) * bow(t, .1, .7, .9, 1.7) * .8, loud=.10)
simple('CenserHit', 1.3, lambda t: struck(t, 214, (1, 1.52, 2.33, 3.1, 4.6, 6.1), (.6, .45, .35, .25, .15, .1), None, .8) + thump(t, 80, .1) * 1.1 + chain(t, 10, .5) * .3, loud=.16)
simple('CenserFall', 2.6, lambda t: struck(t, 188, (1, 1.52, 2.33, 3.1, 4.6, 6.1), (.9, .7, .5, .35, .2, .1), None, 1.) + thump(t, 48, .22) * 1.6 + crack(t, .9, 900) * .5 + chain(t, 34, 1.3, (900, 2600)) * .7 + mix(N(t), (struck(T(1.), 232, (1, 1.52, 2.33, 3.1, 4.6), (.5, .4, .3, .2, .1), None, .8), .34, .6), (struck(T(.8), 246, (1, 1.52, 2.33, 3.1), (.4, .3, .2, .1), None, .7), .58, .35)) + shaped(t, 2600, .7) * env(t, .1, .5, .1) * .4, loud=.18, wet=.24)
simple('GlassHum', .9, lambda t: sum(np.sin(2 * np.pi * f * t * (1 + .0006 * np.sin(2 * np.pi * 31 * t)) + R(0, 6)) * a for f, a in ((880, 1), (1319, .6), (2217, .4), (3322, .25))) * bow(t, 0, .2, .4, .88) * (1 + .5 * np.sin(2 * np.pi * 27 * t)) + rubble(t, 0, .8, 9, (3000, 6000)) * .16, loud=.09)
simple('GlassBurst', 2.2, lambda t: crack(t, 1.3, 3400) + glass(t, 2300, 8) * .9 + hp(white(N(t)), 2400) * env(t, 0, .05, .0006) * 1.4 + sum(at(glass(T(.35), R(2600, 6200), 2), abs(R(.03, 1.0)) ** 1.3, N(t)) * R(.1, .5) for _ in range(34)), loud=.18, wet=.22)
simple('GlassStep', .35, lambda t: sum(at(glass(T(.15), R(3200, 6400), 2), R(0, .12), N(t)) * R(.2, .7) for _ in range(6)) + rubble(t, 0, .15, 14, (2200, 5200)) * .5 + thump(t, 130, .03, .4) * .3, takes=4, loud=.10)


META = '''fileFormatVersion: 2
guid: %s
AudioImporter:
  externalObjects: {}
  serializedVersion: 8
  defaultSettings:
    serializedVersion: 2
    loadType: %d
    sampleRateSetting: 0
    sampleRateOverride: 44100
    compressionFormat: 1
    quality: %s
    conversionMode: 0
    preloadAudioData: 0
  platformSettingOverrides: {}
  forceToMono: 0
  normalize: 0
  loadInBackground: 0
  ambisonic: 0
  3D: %d
  userData: 
  assetBundleName: 
  assetBundleVariant: 
'''
def meta(path, long_=False, three=1, quality='.8'):
    # Kept packed in memory when long, unpacked when short.
    import hashlib
    if not os.path.exists(path + '.meta'): open(path + '.meta', 'w').write(META % (hashlib.md5(('Cathedral/' + os.path.basename(path)).encode()).hexdigest(), 1 if long_ else 0, quality, three))
ONCE = dict(SaintShatter=2, CandleLight=2, CandleTake=2, LavaHiss=2, SaintCrumble=3, ImmuredEmerge=2, ImmuredDeath=2, VigilSaintStep=1, CrabWake=1, CrabDeath=2, CrabMolt=1, CrabSplit=2, CrabTopple=2, CrabStir=2, BellCrack=2, BishopRoar=2, BishopDraw=2, BishopDeath=2, BishopGrip=2, PenitentSong=1, HallFlood=2, HallDrain=2, CenserFall=2, CrabBell=2)
# ==== The air of the place, now and then (KistaWorld.Air) =================================================================================================
@cue('CathedralDrip', 2.6, takes=4, loud=.09, wet=.75, room=3.4, fade=.2)
def _(t): y = np.zeros(N(t)); [y.__iadd__(at(bubble(R(700, 1900), R(.05, .10), R(.5, 1.4)) * R(.5, 1), s, N(t))) for s in sorted(R(.02, 1.1) for _ in range(int(R(1, 4))))]; return y + at(splash(.5, .3) * .25, .03, N(t))
simple('CathedralGroan', 4.6, lambda t: grindstone(t, bow(t, .2, 1.4, 2.2, 4.2), R(52, 70), 6) * .9 + shaped(t, R(70, 90), .5) * bow(t, 0, 1.6, 2.4, 4.5) * .9 + rubble(t, 1.2, 2, 6, (400, 1500)) * .10, loud=.10, wet=.6, room=3.4, fade=.2)
simple('CathedralBell', 7.0, lambda t: bell(7.0, R(172, 177), .0, 1.6, .85) * bow(t, 0, .06, 5, 7) + water(t, bow(t, .2, 1.6, 2.4, 5.4)) * .12, loud=.11, wet=.8, room=3.6, fade=.6)


# ==== What the tide works, and the belfry (CathedralTide, CathedralWays, ChoirBells) ==============================================================
# The surge: a long low swell that arrives, breaks softly over stone and runs on; nothing sharp in it.
@cue('TideSurge', 5.5, takes=2, loud=.15, wet=.5, room=3.0, fade=.3)
def _(t): e = bow(t, .1, 1.7, 2.6, 5.2); return lp(water(t, e, .25, 1.5), 1500) * 1.1 + shaped(t, line(t, (0, 60), (1.8, 120), (5.5, 70)), .6) * bow(t, .2, 1.6, 2.4, 4.6) * 1.6 + mix(N(t), (lp(splash(1.8, 1.8, .4), 1100), 1.7, .7), (lp(splash(1.4, 1.2, .4), 900), 2.5, .4))
# One of the drowned bells; the game pitches it for the four (ChoirBells.Notes). Low, and most of its top gone with the water.
@cue('ChoirBell', 4.6, takes=2, loud=.15, wet=.42, room=3.2, fade=.5)
def _(t): return lp(bell(4.6, 147, .12, .85, .72), 2100)
@cue('ArkOpen', 4.0, takes=1, loud=.13, wet=.42, room=2.8, fade=.3)
def _(t): return lp(grindstone(t, bow(t, .15, .6, 2.2, 3.0), 105, 11), 1300) * .9 + mix(N(t), (thump(T(.9), 46, .24), .1, .8), (thump(T(1.1), 40, .3), 2.6, 1.1), *((lp(bell(2.6, 147 * r, .04, .5, .8), 1700), .3 + i * .22, .32) for i, r in enumerate((1, 1.1892, 1.4983, 1.7818))))

def make(name):
    f, d, takes, loud, wet, room, fade = CUES[name]; takes = ONCE.get(name, takes)
    for i in range(takes): seed(sum(ord(c) * (j + 7) for j, c in enumerate(name)) * 31 + i * 977); t = T(d); y = f(t); path = f'{OUT}/{name}_{i}.wav'; write(path, level(hall(y, room, wet), loud * 2.1, .95, fade)); meta(path, d > 2.6)
if __name__ == '__main__':
    want = [a for a in sys.argv[1:] if a in CUES] or list(CUES); a = time.time()
    for k in want: make(k)
    print(len(want), 'cues in', round(time.time() - a, 1), 's')
