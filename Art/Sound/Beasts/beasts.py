"""Who sounds like what. For every creature: its calls, its step, and for every attack two sounds,
     wind(id, su)       what is heard while it winds up: su seconds, until the blow is let go
     blow(id, ac)       what is heard from the moment the blow is let go: the air it moves, the teeth that meet, the floor it breaks
so that a blow that is stopped is never heard landing, and one that grows out of another (MonsterStrings.cs) can come in half way through its wind-up.
The attacks and their times are read from Art/Bestiary/moves.json."""
import json, os
import numpy as np
import kit
from kit import *

L = line
def pick(*a): return a[kit.rng.integers(len(a))]
def bell(d, a=.15, r=.4, top=1.): return L(d, (0, 0), (d * a, top), (d * (1 - r), top * .8), (d, 0))
def swell(d, top=1.): return L(d, (0, 0), (d * .35, top * .45), (d * .88, top), (d, 0))       # a wind-up: grows until it is let go
def scaled(k): return (lambda f: f * k)

# When its feet come down in every attack, and when its weight does: measured on its own movements (steps.py).
STEPS = json.load(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'steps.json')))
class Beast:
    calls = {}; steps = 4; loud = {}; own = (); winds = False
    # loud: what is not at the common level (make.py), dB. own: the blows a variant does not borrow. winds: nor any wind-up. (Borrowed, they are played
    # lower for a deeper creature, and so slower: a warning would still be going when the blow is let go.)
    def told(s, k): return next((STEPS[c.__name__].get(k, {}) for c in type(s).__mro__ if c.__name__ in STEPS), {})
    def tread(s, k, make, top=1., when='feet', least=0.):
        """Its own footfalls in this movement, the higher the foot was the harder. when: 'feet' until the blow is let go, 'after' from then on."""
        return [(make(), t - least, top * min(1., .55 + 1.3 * h)) for t, h in s.told(k).get(when, []) if t >= least]
    def land(s, k, else_): return s.told(k).get('land', else_)             # its weight meets the floor, seconds after the blow is let go
    def wind(s, k, su): raise NotImplementedError
    def blow(s, k, ac): raise NotImplementedError

# ==== Hollow Hound: a wolf with a fire in it ===============================================================================================
class Hound(Beast):
    size = 1.; edge = .22; air = .3; split = .57
    def growl(s, d, f=62, top=1., jaw=(.1, .3, .15), up=1.):
        z = s.size; return throat(d, L(d, (0, f / z), (d * .6, f * 1.2 * up / z), (d, f * .85 * up / z)), bell(d, .12, .3, top), 19 * z, jaw=L(d, (0, jaw[0]), (d * .5, jaw[1]), (d, jaw[2])), asym=s.split, flutter=.55, rate=25 / z ** .5, breath=s.air, chest=.35, edge=s.edge)
    def snarl(s, d, f=105, top=1.5, split=.6):
        z = s.size; return throat(d, L(d, (0, f / z), (d * .4, f * 1.5 / z), (d, f / z)), L(d, (0, 0), (.04, top), (d * .7, top), (d, 0)), 18 * z, jaw=L(d, (0, .15), (d * .35, .85), (d, .3)), asym=split, flutter=.35, rate=33, breath=s.air + .15, chest=.25, edge=s.edge * .8)
    def bark(s, d=.26, f=235, top=1.9):
        z = s.size; return throat(d, L(d, (0, f * .75 / z), (.05, f * 1.35 / z), (d, f * .6 / z)), L(d, (0, 0), (.018, top), (d * .45, top * .7), (d * .85, 0)), 18.5 * z, jaw=L(d, (0, .1), (.06, 1), (d, .1)), asym=.66, breath=s.air + .1, chest=.4, edge=.16)
    def howl(s, d=2.4, f=250):
        z = s.size; return throat(d, L(d, (0, f * .7 / z), (d * .22, f * 1.3 / z), (d * .7, f * 1.22 / z), (d, f * .75 / z)), L(d, (0, 0), (d * .14, .8), (d * .75, .95), (d, 0)), 20 * z, jaw=L(d, (0, .1), (d * .3, .4), (d, .15)), asym=.9, rest=.02, breath=.22, rough=.012)
    def yelp(s, d=.3, f=520):
        z = s.size; return throat(d, L(d, (0, f / z), (.04, f * 1.5 / z), (d, f * .55 / z)), L(d, (0, 0), (.012, 1.6), (d * .5, 1), (d, 0)), 17 * z, jaw=L(d, (0, .5), (d, .2)), asym=.72, breath=.2)
    def pant(s, d=.34, top=.6): return whisper(d, bell(d, .3, .5, top), 19 * s.size, .5)
    def paw(s, g=1.): return mix(.2, (unit(thud(.16, 120 / s.size, .03, .003, .8, 1300)), 0, g), (unit(grains(.1, 90, lambda: tooth(.04, R(1500, 2300)), np.exp(-T(.1) / .02))), .008, .22 * g), (unit(grit(.14, 160, 500, 2200, np.exp(-T(.14) / .04))), .01, .3 * g))
    def snap(s): return jaws(s.size, .7)
    def Idle(s): d = 1.5; return mix(d, (unit(s.growl(.9, 54, .5, (.05, .12, .05))), .1, .7), (unit(s.pant(.3)), 1.02, .45))
    def Alert(s): d = 1.25; return mix(d, (unit(s.growl(.6, 70, 1.2)), 0, .7), (unit(s.bark(.26, R(215, 250))), .5, 1), (unit(s.bark(.28, R(200, 235))), .84, .95))
    def Hurt(s): return mix(.42, (unit(s.yelp(.3, R(430, 560))), 0, 1), (unit(s.snarl(.26, 130)), .1, .45))
    def Stun(s): return mix(1.0, (unit(s.yelp(.24, 400)), 0, .8), (unit(throat(.7, L(.7, (0, 330), (.3, 420), (.7, 260)) / s.size, bell(.7, .15, .5, .6), 18 * s.size, jaw=.2, asym=.8, breath=.3)), .26, .7))
    def Death(s): return mix(2.0, (unit(s.snarl(.4, 150, 1.8)), 0, 1), (unit(throat(1.0, L(1, (0, 420), (.2, 380), (1, 130)) / s.size, L(1, (0, 0), (.06, 1.2), (.5, .6), (1, 0)), 19 * s.size, jaw=L(1, (0, .7), (1, .15)), asym=.62, breath=.45)), .42, .8), (unit(s.paw()), .34, .7), (unit(thud(.5, 70 / s.size, .09)), .63, .9), (unit(whisper(.6, bell(.6, .1, .8, .5), 19 * s.size)), 1.35, .4))
    def Step(s): return s.paw()
    def Dodge(s): return mix(.5, (unit(s.paw()), 0, .9), (unit(s.pant(.2, .8)), .02, .6), (unit(rush(.3, .1, 200, 800)), .04, .45), (unit(s.paw()), .4, .9))
    def Prance(s): d = 1.46; return mix(d, *s.tread('Prance', s.paw, .8), (unit(s.growl(1.3, 74, .9)), .05, .8), (unit(s.snap()), .7, .6))
    def Bow(s): return mix(1.5, (unit(s.growl(.5, 60, .8)), 0, .7), (unit(s.howl(1.2, 260)), .3, 1))
    def flame(s, d, e): return unit(fire(d, e, 80)) + .5 * unit(s.snarl(d, 80, 1.6))
    def wind(s, k, su):
        d = su + .06
        if k == 'Rift': return mix(d, (unit(s.growl(su, 48, 1.3, (.1, .2, .6), 1.5)), 0, .9), (unit(fire(su, swell(su))), 0, .6), (unit(whisper(.35, swell(.35), 22, .7)), su - .4, .7))
        if k in ('Zigzag', 'Lunge', 'Pounce', 'SpringL', 'SpringR'):
            g = unit(s.snarl(su, {'Lunge': 118, 'Pounce': 96}.get(k, 108), 1.4)) * np.linspace(.35, 1, N(su)); jump = [] if k in ('Zigzag', 'Lunge') else [(s.paw(), .04, .8), (unit(rush(.35, .14, 180, 700)), .06, .45)]
            return mix(d, (g, 0, 1), *jump, *s.tread(k, s.paw, .7))
        f, top = {'Bite': (84, 1.1), 'Snap': (92, 1.2), 'Swipe': (74, 1.1), 'Rake': (64, 1.5), 'Harry': (112, 1.4), 'HarryR': (118, 1.4)}[k]
        return mix(d, (unit(s.snarl(su, f, top) if k in ('Harry', 'HarryR', 'Snap') else s.growl(su, f, top, (.15, .35, .7), 1.35)) * np.linspace(.5, 1, N(su)), 0, 1), *s.tread(k, s.paw, .6))
    def blow(s, k, ac):
        if k == 'Rift': e = L(ac + .5, (0, 0), (.03, 1), (ac, .9), (ac + .5, 0)); return s.flame(ac + .5, e)
        if k in ('Swipe', 'Rake', 'Pounce'):
            claws = unit(grains(.16, 260, lambda: tooth(.03, R(1300, 2100)), np.exp(-T(.16) / .05)))
            heavy = k != 'Swipe'; at = s.land(k, .1); return mix(.75, (unit(rush(.32, .09, 260, 1300)), 0, .9), (unit(s.snarl(.34, 130, 1.8)), 0, .8), (claws, .07, .4), *(((unit(thud(.4, 66 / s.size, .09)), at, 1.1), (unit(grit(.35, 220, 400, 2000, np.exp(-T(.35) / .09))), at, .4)) if heavy else ()))
        two = [(unit(s.snap()), .05, 1)] + ([(unit(s.snap()), ac * .62, 1), (unit(s.snarl(.2, 150, 1.6)), ac * .4, .6)] if k == 'Snap' else [])
        return mix(max(.6, ac + .4), (unit(s.snarl(.3, {'Lunge': 150}.get(k, 135), 1.9)), 0, .75), (unit(rush(.26, .07, 220, 900)), 0, .5), *two, (unit(tear(.24)), .09, .22))

class AlphaHound(Hound): winds = True; size = 1.42; split = .53; air = .35
class ShadowHound(Hound):
    """Hardly a throat left in it: breath, and a voice that comes from behind the breath."""
    size = .92; split = .6; air = 1.4
    def ghost(s, x): n = len(x); y = np.zeros(n); i = N(.055); y[i:] = lp(x[::-1], 1400)[:n - i] * np.linspace(1, .3, n - i); return .75 * x + .55 * y * (x.std() / (y.std() + 1e-9))
    def Idle(s): return s.ghost(Hound.Idle(s))
    def Alert(s): d = 1.5; return s.ghost(mix(d, (unit(whisper(1.0, swell(1.0, 1.2), 18, .5)), 0, .8), (unit(s.howl(1.1, 330)), .35, .7), (unit(s.snarl(.4, 160)), .95, .8)))
    def Hurt(s): return s.ghost(Hound.Hurt(s))
    def Stun(s): return s.ghost(Hound.Stun(s))
    def Death(s): return mix(2.2, (s.ghost(Hound.Death(s)), 0, 1), (unit(whisper(1.5, bell(1.5, .3, .6), 24, .3)), .6, .8))

# ==== Scavenger: small, spiteful, all nerves and rust ======================================================================================
class Scavenger(Beast):
    size = 1.; muffle = None; giggles = 0.
    def say(s, d, f, top=1.3, jaw=(.2, .9, .3), asym=.63, **k):
        z = s.size; k = {'tongue': .55, 'narrow': .5, 'breath': .35, 'edge': .16, **k}; c = [(d * i / (len(f) - 1), v / z) for i, v in enumerate(f)]
        y = throat(d, L(d, *c), L(d, (0, 0), (min(.04, d * .15), top), (d * .72, top * .8), (d, 0)), 12.4 * z, jaw=L(d, (0, jaw[0]), (d * .4, jaw[1]), (d, jaw[2])), asym=asym, rough=.03, **k)
        return y if s.muffle is None else unit(y) * .35 + unit(sweep(y, s.muffle, 3)) * .5 + unit(sweep(y, s.muffle * 2.3, 4)) * .35
    def cackle(s, n=4, f=330): return mix(.13 * n + .15, *[(unit(s.say(.1, (f * R(.95, 1.15) * (1 - i * .05), f * .8), 1.2, asym=.7)), i * .125 + R(0, .02), 1 - i * .1) for i in range(n)])
    def foot(s): return mix(.2, (unit(thud(.16, 135 / s.size, .024, .003, .9, 1500)), 0, 1), (unit(grit(.12, 200, 600, 2400, np.exp(-T(.12) / .035))), .012, .3), (unit(s.gear(.12)), .01, .25))
    def gear(s, d=.2): return grains(d, 55, lambda: iron(.12, R(500, 900), .02, .0004, 4500), np.exp(-T(d) / (d * .35)))
    def cut(s, d=.36, p=.1, hi=1700): return unit(blade(d, p, 420, hi, .16, R(850, 1000)))
    def Idle(s): return pick(lambda: mix(1.1, (unit(s.say(.34, (190, 230, 170), .6, (.1, .4, .1))), .05, .8), (unit(whisper(.4, bell(.4, .3, .5, .6), 12.4)), .5, .4)), lambda: mix(1.1, (unit(s.say(.5, (180, 160, 205, 150), .5, (.1, .3, .1), .58)), .1, .8), (unit(s.gear(.3)), .6, .25)))()
    def Alert(s): return mix(.95, (unit(s.say(.26, (250, 390, 330))), 0, .8), (unit(s.say(.55, (300, 470, 430, 250), 1.7, (.3, 1, .4), .59)), .27, 1), (unit(s.gear(.4)), .1, .2))
    def Hurt(s): return s.say(.3, pick((420, 560, 300), (380, 470, 250), (460, 380, 260)), 1.7, (.7, .9, .3), .6)
    def Stun(s): return mix(.9, (unit(s.say(.3, (380, 300, 190), 1.4)), 0, 1), (unit(s.say(.5, (170, 200, 150), .6, (.2, .4, .2), .57)), .34, .6), (unit(s.gear(.4)), .1, .3))
    def Death(s): return mix(1.9, (unit(s.say(.7, (430, 540, 400, 230), 1.9, (.6, 1, .5), .58)), 0, 1), (unit(s.say(.5, (190, 150, 110), .7, (.4, .3, .1), .5, breath=.8)), .84, .6), (unit(s.gear(.6)), .56, .4), (unit(thud(.4, 88 / s.size, .07)), .79, .9), (unit(whisper(.5, bell(.5, .1, .8, .5), 12.4)), 1.25, .35))
    def Step(s): return s.foot()
    def Dodge(s): return mix(.55, (unit(s.foot()), 0, .8), (unit(s.say(.16, (260, 340), .9)), .01, .5), (unit(rush(.3, .12, 260, 1000)), .04, .4), (unit(s.gear(.2)), .1, .3), (unit(s.foot()), .39, .8))
    def Jig(s): return mix(1.62, (unit(s.cackle(6, 350)), .1, 1), *s.tread('Jig', s.foot, .7), (unit(s.gear(1.3)), .1, .2))
    def Feint(s): return mix(1.2, (unit(s.say(.4, (240, 330, 380), 1.1)), 0, .8), (unit(rush(.3, .12, 350, 1100)), .4, .4), (unit(s.cackle(3, 320)), .68, .8))
    def wind(s, k, su):
        d = su + .06; run = s.tread(k, s.foot, .6)
        f = {'Swing': (210, 260, 330), 'Reverse': (230, 300, 350), 'Overhead': (180, 200, 280, 400), 'Jab': (280, 360), 'Ankles': (200, 170, 260), 'Leap': (220, 330, 450), 'Kick': (260, 320), 'Whirl': (250, 330, 400), 'Rush': (230, 280, 300, 440), 'Tumble': (260, 210, 330), 'HitAndRun': (300, 380)}[k]
        v = unit(s.say(su, f, 1.1 if su < .5 else 1.4, (.15, .4, .9), .6)) * np.linspace(.35, 1, N(su)); e = [(unit(s.gear(.2)), .02, .25)]
        if k == 'Tumble': e += [(unit(thud(.25, 105, .045)), .17, .7), (unit(thud(.25, 120, .04)), .52, .6), (unit(s.gear(.5)), .15, .4)]
        if k == 'Overhead': e += [(unit(rush(.5, .3, 160, 500)), .1, .3)]
        return mix(d, (v, 0, 1), *e, *run)
    def blow(s, k, ac):
        yell = lambda f=(400, 480, 300), d=.28: (unit(s.say(d, f, 1.8, (.6, 1, .3), .6)), 0, .7)
        if k == 'Kick': return mix(.6, yell((330, 260), .18), (unit(rush(.22, .06, 200, 900)), 0, .6), (unit(grit(.45, 420, 500, 2800, np.exp(-T(.45) / .13))), .04, .9), (unit(s.foot()), .02, .7))
        if k in ('Jab', 'HitAndRun'): return mix(.5, (unit(blade(.2, .05, 500, 1900)), 0, .9), yell((420, 330), .16), *([(s.foot(), t, .6) for t in (.2, .33)] if k == 'HitAndRun' else [(s.foot(), .05, .5)]))
        if k == 'Whirl': return mix(.85, (s.cut(.34, .1), 0, 1), (s.cut(.34, .11, 1500), .17, .85), yell((360, 450, 380), .4), (s.foot(), .2, .5))
        if k in ('Overhead', 'Leap'): at = s.land(k, .075); return mix(.95, (s.cut(.28, .06, 1500), max(0, at - .09), 1), yell((450, 520, 260), .34), (unit(iron(.6, 330, .10, .0008)), at, .55), (unit(stone(.4)), at, .8), (unit(grit(.5, 170, 500, 2400, np.exp(-T(.5) / .14))), at + .015, .35))
        return mix(.65, (s.cut(.36, .09, 1500 if k == 'Ankles' else 1800), 0, 1), yell(), (s.foot(), .12, .4), *([(unit(drag(.2, 240, [(1500, 6, 1), (2600, 8, .5), (700, 5, .6)], bell(.2), .3, 300, 4200)), .04, .3)] if k == 'Ankles' else []))

class ArmoredScavenger(Scavenger): size = 1.16; muffle = 620
class TricksterScavenger(Scavenger):
    size = .84
    def Alert(s): return mix(1.1, (unit(s.say(.22, (330, 480, 440))), 0, .8), (unit(s.cackle(6, 380)), .22, 1))
    def Idle(s): return mix(1.0, (unit(s.cackle(3, 270)), .1, .6), (unit(whisper(.3, bell(.3, .3, .5, .6), 11)), .55, .4))
    def Death(s): return mix(1.9, (Scavenger.Death(s), 0, 1), (unit(s.cackle(3, 420)), 1.15, .45))

# ==== Crypt Skeleton: no throat. Bone on bone, and a draught through the ribs ================================================================
class Skeleton(Beast):
    def rattle(s, d, rate=60, e=None, lo=420, hi=1050): return grains(d, rate, lambda: bone(R(lo, hi)), e if e is not None else np.exp(-T(d) / (d * .4)))
    def draught(s, d, e, f=1.): y = white(N(d)); g = 1 + .12 * np.sin(2 * np.pi * 3.1 * T(d)); return (sweep(y, 300 * f * g, 9) + .8 * sweep(y, 760 * f * g, 11) + .45 * sweep(y, 1450 * f, 9)) * e
    def clack(s, n=3, gap=.085): return beats(gap * n + .15, [i * gap + R(0, .012) for i in range(n)], lambda: unit(bone(R(620, 760))) + .7 * unit(tooth()) + .5 * unit(struck(.12, 290, .02, 4)))
    def foot(s): return mix(.24, (unit(bone(R(380, 480))), 0, 1), (unit(bone(R(560, 760))), R(.012, .022), .6), (unit(s.rattle(.18, 50)), .02, .35), (unit(thud(.12, 130, .02)), 0, .4))
    def cut(s, d=.36, p=.1, hi=1700): return unit(blade(d, p, 400, hi, .22, R(620, 760)))
    def Idle(s): return mix(1.4, (unit(s.draught(1.2, bell(1.2, .4, .5))), 0, .55), (unit(s.rattle(.4, 16, np.ones(N(.4)))), .25, .6), (unit(s.clack(2, .11)), .85, .6))
    def Alert(s): return mix(1.3, (unit(s.draught(1.0, L(1, (0, 0), (.5, .6), (.75, 1.2), (1, 0)), 1.25)), 0, .8), (unit(s.rattle(.7, 60, swell(.7))), .05, .7), (unit(s.clack(5, .075)), .72, 1))
    def Hurt(s): return mix(.5, (unit(bone(R(330, 420), .16)), 0, 1), (unit(s.rattle(.4, 90)), .01, .8), (unit(s.draught(.3, bell(.3, .1, .7), 1.5)), .02, .4))
    def Stun(s): return mix(1.1, (unit(s.rattle(.9, 48, L(.9, (0, 1), (.4, .6), (.9, .1)))), 0, 1), (unit(s.draught(.7, bell(.7), .8)), .1, .5), (unit(s.clack(2, .16)), .5, .7))
    def Death(s): return mix(2.1, (unit(s.draught(.8, bell(.8, .1, .7), 1.4)), 0, .7), (unit(s.rattle(1.3, 100, L(1.3, (0, .3), (.3, 1), (.7, .5), (1.3, 0)), 330, 950)), .38, 1), *[(unit(bone(R(300, 460), .16)), t, .8) for t in (.55, .74, .81, .98)], (unit(thud(.3, 105, .05)), .79, .7), (unit(mix(.5, (struck(.4, 340, .05, 9), 0, 1), (struck(.3, 350, .04, 8), .16, .5), (struck(.3, 345, .03, 8), .26, .3))), 1.0, .8), (unit(iron(.6, 420, .12)), .82, .4))
    def Step(s): return s.foot()
    def Dodge(s): return mix(.6, (s.foot(), 0, .8), (unit(s.rattle(.45, 45)), .05, .7), (s.foot(), .38, .8))
    def Rattle(s): d = 1.2; return mix(d, (unit(s.rattle(1.1, 95, L(1.1, (0, .1), (.3, 1), (.8, 1), (1.1, 0)))), 0, 1), (unit(s.clack(4, .11)), .5, .8), (unit(s.draught(1.1, bell(1.1), 1.1)), 0, .5))
    def Feint(s): return mix(1.2, (unit(s.rattle(.5, 40, swell(.5))), 0, .7), (unit(rush(.3, .12, 300, 1000)), .4, .4), (unit(s.clack(3, .1)), .75, .9))
    def wind(s, k, su):
        d = su + .06; e = swell(su); f = {'Overhead': .8, 'Lurch': .7, 'Reel': .9}.get(k, 1.1)
        p = [(unit(s.draught(su, e, f)), 0, .65), (unit(s.rattle(su, 34 if su < .6 else 26, .4 + .6 * e)), 0, .8), (unit(bone(R(360, 460))), su * .45, .6)]
        p += s.tread(k, s.foot, .7)
        if k in ('Overhead', 'Lurch'): p += [(unit(creak(su * .7, 14, 40, None, 1.4)), .05, .35), (unit(s.clack(2, .09)), su * .6, .7)]
        return mix(d, *p)
    def blow(s, k, ac):
        shake = (unit(s.rattle(.4, 70)), .1, .5)
        if k == 'Thrust': return mix(.6, (unit(blade(.24, .06, 500, 1900, .2, 800)), 0, 1), (unit(bone(500)), .07, .6), shake)
        if k in ('Whirl', 'Dervish'): return mix(.95, (s.cut(.36, .1), 0, 1), (s.cut(.36, .11, 1450), .19, .85), (unit(s.rattle(.6, 80)), .05, .6), (s.foot(), .2, .6))
        if k in ('Overhead', 'Lurch'): at = s.land(k, .085); return mix(1.0, (s.cut(.3, .07, 1450), max(0, at - .1), 1), (unit(iron(.7, 300, .13, .0008)), at, .6), (unit(stone(.4)), at, .8), (unit(s.rattle(.6, 110)), at, .8))
        return mix(.7, (s.cut(.36, .09, 1500 if k == 'Reap' else 1750), 0, 1), shake, (unit(s.clack(1)), .05, .45))

# ==== Grave Knight: an empty suit that breathes ==============================================================================================
class Knight(Beast):
    def plates(s, d=.3, rate=26, e=None, f=190): return grains(d, rate, lambda: iron(.3, R(f, f * 2.2), R(.02, .05), .0015, 3200), e if e is not None else np.exp(-T(d) / (d * .4)))
    def helm(s, x): return unit(x) * .4 + unit(sweep(x, 420, 5)) * .6 + unit(sweep(x, 940, 7)) * .4
    def groan(s, d, f=(62, 74, 58), top=.9, breath=1.1, asym=.7):
        c = [(d * i / (len(f) - 1), v) for i, v in enumerate(f)]; return s.helm(throat(d, L(d, *c), bell(d, .15, .4, top), 21, jaw=L(d, (0, .15), (d * .4, .45), (d, .15)), asym=asym, breath=breath, flutter=.25, rate=19, tongue=.35))
    def foot(s): return mix(.42, (unit(thud(.3, 72, .055, .004, .5, 1000)), 0, 1), (unit(iron(.3, R(230, 290), .035, .0014, 3000)), .004, .6), (unit(s.plates(.3, 30)), .03, .45), (unit(grit(.2, 120, 400, 1800, np.exp(-T(.2) / .05))), .015, .25))
    def cut(s, d=.52, p=.15, hi=1150): return unit(blade(d, p, 210, hi, .22, R(330, 380)))
    def Idle(s): return mix(1.8, (s.groan(1.2, (58, 64, 54), .55, 1.5), .1, .8), (unit(s.plates(.3, 14)), .7, .3), (s.helm(whisper(.6, bell(.6, .3, .5, .6), 21)), 1.15, .5))
    def Alert(s): return mix(1.6, (s.groan(1.2, (60, 92, 84, 56), 1.5, 1.0, .6), .05, 1), (unit(s.plates(.5, 26)), 0, .5), (unit(iron(1.2, 240, .35, .0008)), .95, .5))
    def Hurt(s): return mix(.7, (unit(iron(.6, R(180, 230), .08)), 0, .8), (unit(s.plates(.4, 40)), .01, .5), (s.groan(.45, (105, 70), 1.3), .02, .8))
    def Stun(s): return mix(1.4, (s.groan(1.0, (88, 70, 52), 1.1, 1.2, .56), 0, .9), (unit(s.plates(1.0, 24, L(1, (0, 1), (.5, .5), (1, 0)))), .05, .7), (unit(iron(.8, 170, .16)), .5, .5))
    def Death(s): return mix(2.5, (s.groan(1.3, (96, 80, 58, 42), 1.5, 1.3, .55), 0, 1), (unit(s.foot()), .44, .9), (unit(s.plates(1.4, 60, L(1.4, (0, .1), (.4, 1), (1.4, 0)))), .4, .9), (unit(thud(.7, 50, .13)), .79, 1.2), (unit(iron(1.4, 130, .3)), .79, .7), (unit(iron(1.3, 340, .3, .0008)), 1.16, .5), (s.helm(whisper(1.1, bell(1.1, .2, .7), 26)), 1.35, .5))
    def Step(s): return s.foot()
    def Dodge(s): return mix(.75, (s.foot(), 0, .8), (unit(s.plates(.5, 32)), .06, .5), (s.foot(), .38, .8))
    def Beckon(s): return mix(1.1, (s.groan(.8, (78, 66, 72), .8), .1, .8), (unit(iron(.8, 330, .28, .0008)), .1, .6), (unit(iron(.7, 345, .25, .0008)), .5, .6))
    def Feint(s): return mix(1.3, (unit(s.plates(.4, 26)), 0, .6), (unit(rush(.4, .16, 200, 700)), .4, .5), (s.groan(.6, (70, 84, 60), .9), .6, .8))
    def wind(s, k, su):
        d = su + .06; f = {'Overhead': (56, 66, 96), 'Judgement': (62, 80, 118), 'Onslaught': (60, 74, 112), 'Boot': (84, 92)}.get(k, (62, 76, 90))
        p = [(s.groan(su, f, 1.2, 1.) * np.linspace(.35, 1, N(su)), 0, .85), (unit(s.plates(su, 18, .4 + .6 * swell(su))), 0, .55)]
        p += s.tread(k, s.foot, .8)
        if k in ('Reap', 'Overhead', 'Thrust'): p += [(unit(drag(min(.5, su * .7), 210, [(900, 8, 1), (1700, 10, .6), (2700, 9, .3), (420, 6, .5)], swell(min(.5, su * .7)), .25, 200, 3600)), .06, .28)]
        return mix(d, *p)
    def blow(s, k, ac):
        yell = (s.groan(.5, (128, 96, 62), 1.7, .9, .6), 0, .65)
        if k == 'Boot': return mix(.7, yell, (unit(rush(.26, .07, 160, 700)), 0, .6), (unit(thud(.4, 74, .07)), .06, 1), (unit(iron(.4, 210, .06)), .06, .7))
        if k in ('Thrust', 'Onslaught'): return mix(.9, (unit(blade(.34, .08, 260, 1350, .3, 360)), 0, 1), yell, (unit(s.plates(.4, 30)), .1, .5), *([(unit(thud(.5, 62, .09)), .05, .8)] if k == 'Onslaught' else []))
        if k in ('Whirl', 'Tempest'): return mix(1.25, (s.cut(.5, .14), 0, 1), (s.cut(.5, .15, 1000), .22, .9), yell, (unit(s.plates(.8, 30)), .1, .5), (s.foot(), .25, .6))
        if k in ('Overhead', 'Judgement'): at = s.land(k, .1); return mix(1.7, (s.cut(.36, .08, 1000), max(0, at - .11), 1), yell, (unit(iron(1.5, 165, .34, .0009)), at, .8), (unit(thud(.7, 48, .13, .004, .5)), at, 1.3), (unit(stone(.5, 170)), at, .8), (unit(grit(.9, 200, 300, 1900, np.exp(-T(.9) / .22))), at + .02, .45))
        return mix(1.0, (s.cut(.52, .13, 1000 if k == 'Reap' else 1200), 0, 1), yell, (unit(s.plates(.5, 28)), .16, .5), (s.foot(), .2, .4))

# ==== Grave Brute: a mountain with a chest ===================================================================================================
class Brute(Beast):
    size = 1.; split = .56; gravel = 0.; twin = 0.; loud = dict(Step=-25.)
    def roar(s, d, f=(62, 96, 88, 50), top=1.7, jaw=(.2, 1, .3), breath=.4, flutter=.35):
        z = s.size; c = [(d * i / (len(f) - 1), v / z) for i, v in enumerate(f)]; j = L(d, (0, jaw[0]), (d * .35, jaw[1]), (d, jaw[2])); p = L(d, (0, 0), (min(.12, d * .2), top), (d * .72, top * .85), (d, 0))
        y = unit(throat(d, L(d, *c), p, 31 * z, jaw=j, asym=s.split, breath=breath, flutter=flutter, rate=21 / z ** .5, chest=.55, wide=5, edge=.2, dark=1250 / z ** .5))
        if s.twin: y = y + s.twin * unit(throat(d, L(d, *c) * 1.42, p * .9, 24 * z, jaw=j * .7, asym=.8, breath=.5, tongue=.6)) + .3 * s.twin * unit(sweep(y, 880 + 140 * np.sin(2 * np.pi * 5.5 * T(d)), 9))
        if s.gravel: y = y + s.gravel * unit(grind(d, np.minimum(1, p / top), 1100))
        return y
    def huff(s, d=.5, top=.8): return unit(whisper(d, bell(d, .2, .6, top), 31 * s.size, .4)) + .5 * unit(s.roar(d, (54, 60, 46), .5, (.1, .3, .1), .8))
    def foot(s): return mix(.6, (unit(thud(.5, 46 / s.size ** .5, .1, .005, .4, 700)), 0, 1), (unit(stone(.3, 150)), .004, .35), (unit(grit(.35, 170, 250, 1500, np.exp(-T(.35) / .09))), .02, .3))
    def slam(s, d=1.5): return mix(d, (unit(thud(d, 38 / s.size ** .5, .2, .004, .5, 800)), 0, 1.4), (unit(stone(.6, 120)), .002, .9), (unit(stone(.5, 210)), .028, .5), (unit(grit(1.1, 260, 220, 1700, np.exp(-T(1.1) / .3))), .03, .55), *[(unit(stone(.25, R(260, 480))), R(.15, .6), R(.08, .25)) for _ in range(6)])
    def fist(s, hi=620): return unit(rush(.5, .14, 90, hi, 2.0, .9))
    def Idle(s): return mix(2.0, (s.huff(.8), .05, .8), (s.roar(.9, (44, 52, 42), .5, (.05, .15, .05), .4, .6), .95, .7))
    def Alert(s): return mix(1.9, (s.roar(1.75, (58, 104, 110, 92, 52), 1.9, (.2, 1, .4)), 0, 1), (s.foot(), .15, .4))
    def Hurt(s): return s.roar(.55, pick((120, 96, 60), (104, 110, 58)), 1.6, (.5, .8, .2))
    def Stun(s): return mix(1.5, (s.roar(.7, (100, 78, 52), 1.3), 0, 1), (s.huff(.7, .9), .72, .7))
    def Death(s): return mix(2.7, (s.roar(1.25, (92, 118, 88, 56, 36), 1.9, (.5, 1, .3)), 0, 1), (s.foot(), .42, .9), (s.slam(1.4), .81, 1.2), (s.huff(1.0, .7), 1.6, .5))
    def Step(s): return s.foot()
    def Dodge(s): return mix(1.1, (s.huff(.4, 1), 0, .6), (s.foot(), .34, .9), (s.foot(), .78, 1))
    def Beat(s):
        hits = [.42, .62, .82, 1.02, 1.2]; chest = lambda: unit(thud(.35, 78 / s.size, .07, .004, .7, 900)) + .3 * unit(struck(.2, 190, .04, 5, 1.5, .002, 1200))
        return mix(1.8, (s.roar(1.6, (70, 108, 116, 100, 62), 1.8), .05, 1), *[(chest(), t, .9) for t in hits])
    def Feint(s): return mix(1.4, (s.roar(.5, (56, 80, 92), 1.1), 0, .8), (s.fist(480), .42, .5), (s.huff(.5, 1), .8, .8))
    def wind(s, k, su):
        d = su + .06; f = {'Smash': (50, 58, 76, 112), 'Quake': (62, 84, 116), 'Gore': (58, 70, 98), 'Stampede': (60, 78, 86, 112), 'Stomp': (56, 66, 88), 'Hook': (70, 92), 'Backhand': (62, 84)}.get(k, (58, 70, 96))
        p = [(s.roar(su, f, 1.4, (.1, .35, .9)) * np.linspace(.3, 1, N(su)), 0, 1)]
        p += s.tread(k, s.foot, .95)
        if k == 'Quake': p += [(s.foot(), .15, .9), (unit(rush(.5, .2, 80, 380)), .24, .5)]
        return mix(d, *p)
    def blow(s, k, ac):
        yell = (s.roar(.55, (128, 104, 62), 2.0, (.8, 1, .3)), 0, .7); at = s.land(k, .1)
        if k in ('Smash', 'Quake'): return mix(1.8, (yell[0], 0, .45), (s.fist(500)[:N(.3)], max(0, at - .13), .4), (s.slam(1.7), at, 1.6))
        if k == 'Stomp': return mix(1.4, (yell[0], 0, .4), (s.slam(1.2), at, 1.4))
        if k in ('Gore', 'Stampede'): return mix(1.1, yell, (s.fist(700), 0, .8), (unit(thud(.5, 55, .1)), .1, .7), (s.huff(.4, 1.2), .5, .5))
        if k == 'Sweep': return mix(1.1, yell, (unit(rush(.75, .22, 80, 560, 1.8, .9)), 0, 1), (unit(grit(.5, 160, 300, 1500, bell(.5))), .08, .3))
        if k == 'Drive': return mix(1.0, yell, (unit(rush(.4, .1, 110, 760, 2.2, .9)), max(0, at - .1), 1), (unit(thud(.5, 52, .1)), at, .8))
        return mix(1.0, yell, (s.fist(), 0, 1), (unit(thud(.4, 60, .07)), at, 1.1 if k in ('Crush', 'Haymaker') else .45), *s.tread(k, s.foot, .5, 'after'))

class AncientBrute(Brute):
    """Heavier, and its fists are down sooner than its kin's: as the blow is let go. So the air they move belongs to the wind-up."""
    size = 1.3; split = .53; gravel = .55; own = ('Smash', 'Quake'); winds = True
    def wind(s, k, su): return mix(su + .06, (Brute.wind(s, k, su), 0, 1), *([(s.fist(500)[:N(.16)] * L(.16, (0, 1), (.13, 1), (.16, 0)), su - .13, .5)] if k == 'Smash' else []))
class CursedBrute(Brute): winds = True; size = 1.12; twin = .75

# ==== Vault Spider and Brood Mother: hair, claw and air pressed through slits =================================================================
class Spider(Beast):
    size = 1.; wet = .3
    def ticks(s, d, rate=38, e=None): z = s.size; return grains(d, rate, lambda: unit(shell(.07, R(900, 1700) / z)) + .5 * unit(tooth(.05, R(1500, 2200) / z)), e if e is not None else np.exp(-T(d) / (d * .4)))
    def rasp(s, d, e, rate=(60, 105), f=1.):
        """Leg drawn over a ridged side: how such a thing threatens."""
        z = s.size; n = N(d); return drag(d, np.linspace(rate[0], rate[1], n) / z ** .7, [(780 * f / z, 7, 1), (1500 * f / z, 9, .8), (2500 * f / z, 9, .5), (380 / z, 5, .6)], e, .12, 140 / z, 4200)
    def seethe(s, d, e): return hiss(d, 700 / s.size, 3400 / s.size ** .4, e, .5)
    def scream(s, d, f=(620, 820, 480), top=1.3): z = s.size; c = [(d * i / (len(f) - 1), v / z) for i, v in enumerate(f)]; return throat(d, L(d, *c), bell(d, .08, .5, top), 7.5 * z, jaw=.45, asym=.54, breath=.8, rough=.05, flutter=.4, rate=48 / z)
    def foot(s): z = s.size; return mix(.16 * z ** .5, (unit(shell(.09, R(650, 1000) / z)), 0, 1), (unit(shell(.07, R(1000, 1500) / z)), R(.02, .035), .7), (unit(shell(.07, R(900, 1300) / z)), R(.05, .07), .5), *([(unit(thud(.25, 84, .04)), 0, .9)] if z > 1.3 else []))
    def run(s, su, a=.03): return [(unit(s.ticks(su - a, 48, np.ones(N(su - a)))), a, .6)]
    def stab(s): z = s.size; return mix(.35, (unit(rush(.2, .05, 380 / z, 1500 / z ** .5)), 0, .8), (unit(shell(.12, 620 / z)), .05, 1), (unit(stone(.2, 330 / z)), .052, .6))
    def fangs(s): z = s.size; return mix(.4, (unit(shell(.12, 700 / z)), 0, .8), (unit(tooth(.08, 1250 / z)), .006, .7), (unit(spit(.25, 2300)), .008, .5 + s.wet))
    def Idle(s): return mix(1.4, (unit(s.ticks(1.2, 11, np.ones(N(1.2)))), .05, .8), (unit(s.rasp(.5, bell(.5), (40, 62))), .5, .45))
    def Alert(s): return mix(1.3, (unit(s.rasp(1.0, L(1, (0, 0), (.15, 1), (.7, 1), (1, 0)), (62, 128))), 0, .9), (unit(s.seethe(1.0, bell(1, .2, .4))), .1, .6), (unit(s.ticks(.4, 50)), 0, .5), (unit(s.scream(.5)), .5, .4 * s.size))
    def Hurt(s): return mix(.45, (unit(s.scream(.32, pick((760, 900, 520), (820, 700, 460)), 1.5)), 0, 1), (unit(shell(.12, 540 / s.size)), 0, .7), (unit(spit(.2, 2000)), .01, .4))
    def Stun(s): return mix(1.1, (unit(s.scream(.5, (680, 520, 380), 1)), 0, .7), (unit(s.ticks(.9, 42, L(.9, (0, 1), (.9, .1)))), .05, .8), (unit(s.seethe(.6, bell(.6, .1, .7))), .3, .4))
    def Death(s): return mix(2.0, (unit(s.scream(.8, (900, 760, 520, 330), 1.6)), 0, 1), (unit(s.seethe(1.2, bell(1.2, .1, .8))), .4, .5), (unit(s.ticks(1.2, 50, L(1.2, (0, .4), (.3, 1), (1.2, 0)))), .3, .8), (unit(thud(.25, 120 / s.size, .04)), .37, .5), (unit(splat(.4, 90 / s.size)), .64, .9), (unit(gurgle(.8, 40, 130 / s.size, 700 / s.size, bell(.8, .1, .8))), .72, .4), (unit(s.rasp(.5, bell(.5, .1, .8), (50, 18))), 1.1, .4))
    def Step(s): return s.foot()
    def Dodge(s): return mix(.65, (unit(s.ticks(.5, 62, bell(.5, .1, .3))), 0, 1), (unit(s.seethe(.25, bell(.25))), .02, .4), (s.foot(), .41, .7))
    def Threat(s): return mix(1.2, (unit(s.rasp(1.1, L(1.1, (0, 0), (.2, 1), (.9, 1), (1.1, 0)), (54, 140))), 0, 1), (unit(s.seethe(1.0, bell(1.0, .3, .3))), .05, .7), *[(s.stab(), t, .4) for t in (.5, 1.0)])
    def wind(s, k, su):
        d = su + .06; e = swell(su); p = [(unit(s.rasp(su, e, (48, 120 if su > .5 else 100))), 0, .7), (unit(s.seethe(su, e)), 0, .5)]
        if k in ('Skitter', 'SpringL', 'SpringR', 'Lash'): p += s.run(su)
        if k in ('Slam', 'Drop', 'Lash'): p += [(unit(s.scream(min(.5, su * .7), (420, 560, 760), 1.1)), su - min(.5, su * .7), .5)]
        if k == 'Venom': p += [(unit(gurgle(su, 70, 160 / s.size, 760 / s.size, e)), 0, .9)]
        if k == 'Brood': p += [(unit(gurgle(su, 60, 90, 420, e)), 0, .8), (unit(s.ticks(su, 90, e)), 0, .6), (unit(s.scream(su, (300, 380, 620), 1)), 0, .6)]
        p += s.tread(k, s.foot, .6) or [(s.foot(), .03, .5)]
        return mix(d, *p)
    def blow(s, k, ac):
        yell = (unit(s.scream(.26, (860, 640), 1.5)), 0, .45); z = s.size
        if k == 'Flurry': return mix(ac + .35, *[(s.stab(), ac * (i + .15) / 4, 1) for i in range(4)], (unit(s.rasp(ac, bell(ac), (90, 130))), 0, .35))
        if k == 'Venom': e = L(ac + .35, (0, 0), (.02, 1), (ac, .8), (ac + .35, 0)); return mix(ac + .9, (unit(hiss(ac + .35, 380 / z ** .5, 2700, e, .5)), 0, 1), (unit(gurgle(ac + .3, 120, 260, 1000, e[:N(ac + .3)])), 0, .7), yell, *[(unit(splat(.2, 140)), ac * R(.3, 1) + .12, .3) for _ in range(4)], (unit(hiss(.7, 1200, 3600, bell(.7, .1, .8), .7)), ac + .15, .25))
        if k in ('Slam', 'Drop'): at = s.land(k, .055); return mix(1.0 if z < 1.3 else 1.5, yell, (s.stab(), at - .05, .8), (s.stab(), at - .03, .8), (unit(thud(.6, 74 / z, .09)), at, 1.2), (unit(grit(.6, 200, 350, 2000, np.exp(-T(.6) / .16))), at + .005, .4), (unit(s.ticks(.3, 40)), at + .065, .4))
        if k == 'Whirl': return mix(.8, yell, (unit(rush(.45, .14, 240 / z, 1100)), 0, 1), (unit(s.ticks(.45, 70, bell(.45, .1, .4))), 0, .8), (s.stab(), .15, .5))
        if k in ('Stab', 'SpringL', 'SpringR'): return mix(.55, yell, (s.stab(), .01, 1.1), (s.foot(), .2, .4))
        if k == 'Brood': return mix(ac + .7, yell, (unit(splat(.4, 70)), .02, .9), (unit(s.scream(.5, (700, 820, 420), 1.6)), 0, .7), (unit(grains(ac + .5, 75, lambda: unit(shell(.05, R(1500, 2600))), bell(ac + .5, .15, .4))), .05, 1), *[(unit(splat(.15, 150)), R(.05, ac), .35) for _ in range(6)])
        return mix(.6, yell, (unit(rush(.24, .06, 260 / z, 1200)), 0, .6), (unit(s.fangs()), .06, 1), (s.foot(), .2, .4))
class Broodmother(Spider): size = 2.1; wet = .8

# ==== Gloom Bat: skin, wind, and a small cry =================================================================================================
class Bat(Beast):
    def cry(s, d=.12, f=(1700, 2300, 1500), top=1.2, asym=.8): c = [(d * i / (len(f) - 1), v) for i, v in enumerate(f)]; return throat(d, L(d, *c), bell(d, .1, .5, top), 4.6, jaw=.6, asym=asym, breath=.45, rough=.03, dark=2600)
    def chatter(s, n=4, f=1.): return mix(.085 * n + .12, *[(unit(s.cry(R(.05, .08), (1900 * f * R(.9, 1.1), 2300 * f, 1500 * f))), i * R(.07, .085), R(.6, 1)) for i in range(n)])
    def wing(s, g=1.): return unit(flap(R(.2, .24), R(56, 66), .5)) * g
    def beat(s, d, step=.17, a=0): return [(s.wing(), t, .8) for t in np.arange(a, d - .15, step)]
    def Idle(s): return mix(.8, (s.wing(), 0, .6), (s.chatter(3, .9), .2, .5))
    def Alert(s): return mix(.95, *s.beat(.8, .16), (s.chatter(3), 0, .7), (unit(s.cry(.38, (1500, 2500, 2100, 1400), 1.5, .62)), .36, 1))
    def Hurt(s): return mix(.35, (unit(s.cry(.22, pick((2300, 2700, 1500), (2500, 1900, 1400)), 1.6, .62)), 0, 1), (s.wing(), .06, .7))
    def Stun(s): return mix(.9, (unit(s.cry(.25, (2200, 1500, 1100), 1.1, .64)), 0, .8), *s.beat(.9, .11), (s.chatter(2, .75), .5, .5))
    def Death(s): return mix(1.4, (unit(s.cry(.5, (2500, 2700, 1700, 900), 1.6, .58)), 0, 1), *s.beat(.65, .1), (unit(thud(.3, 150, .035, .003, .9, 1400)), .82, .9), (unit(flap(.25, 90, .9)), .86, .5), (unit(s.cry(.16, (1100, 800), .6)), 1.05, .3))
    def Step(s): return s.wing()
    def Dodge(s): return mix(.6, *s.beat(.6, .12), (unit(rush(.35, .12, 260, 1100)), .02, .5), (s.chatter(1), .02, .5))
    def Loop(s): return mix(1.0, *s.beat(1.0, .13), (unit(rush(.8, .5, 200, 1000)), .1, .5), (s.chatter(3), .35, .6))
    def wind(s, k, su):
        d = su + .06
        if k == 'Shriek': return mix(d, (unit(whisper(su, swell(su), 6, .5)), 0, .5), *s.beat(su, .14), (s.chatter(int(su / .09), .75) * 1., 0, .7))
        p = s.beat(su, .15) if k not in ('Swoop', 'Lunge') else s.beat(su * .5, .13) + [(unit(rush(su, su * .93, 160, 1100, 1.5)), 0, .9)]
        return mix(d, *p, (s.chatter(2 if su < .5 else 4, {'Rake': .9, 'Buffet': .8}.get(k, 1.)), .04, .7), (unit(s.cry(.16, (1500, 2100), 1.1, .7)), max(0, su - .18), .7))
    def blow(s, k, ac):
        if k == 'Shriek': d = ac + .3; w = T(d); return mix(d + .1, (unit(throat(d, 1650 + 260 * np.sin(2 * np.pi * 13 * w) + L(d, (0, 0), (.1, 500), (d, -300)), L(d, (0, 0), (.02, 1.9), (ac, 1.5), (d, 0)), 5.2, jaw=.9, asym=.56, breath=.5, rough=.05, dark=2300)), 0, 1), (unit(throat(d, 1080, L(d, (0, 0), (.02, 1.6), (ac, 1.3), (d, 0)), 6.5, jaw=.8, asym=.6, breath=.3, dark=2000)), 0, .7), (unit(rush(d, .1, 150, 700)), 0, .4))
        yell = (unit(s.cry(.16, (2300, 1600), 1.5, .64)), 0, .7)
        if k == 'Buffet': return mix(.6, (unit(flap(.24, 58, 1)), 0, 1), (unit(flap(.22, 64, 1)), .012, .8), (unit(thud(.25, 92, .04, .003, .9, 1500)), .07, .8), yell)
        if k == 'Wheel': return mix(.6, (unit(rush(.4, .11, 260, 1200)), 0, 1), (s.wing(), .02, .8), (s.wing(), .18, .6), yell)
        if k in ('Rake', 'Swoop'): return mix(.55, (unit(rush(.28, .07, 300, 1500)), 0, .9), (unit(grains(.14, 240, lambda: tooth(.03, R(1500, 2300)), np.exp(-T(.14) / .05))), .05, .6), yell, (s.wing(), .15, .7), (s.wing(), .32, .6))
        return mix(.5, (unit(rush(.22, .05, 300, 1300)), 0, .6), (unit(jaws(.55, .5, .2)), .05, 1), yell, (s.wing(), .12, .7), (s.wing(), .28, .6))

# ==== Mimic: a chest with a stomach ==========================================================================================================
class Mimic(Beast):
    def lid(s, g=1.): return mix(.6, (unit(wood(.3, 150)), 0, 1), (unit(wood(.25, 230)), .006, .7), (unit(thud(.4, 74, .07)), 0, .9), (unit(iron(.4, 380, .06, .0008)), .008, .4), (unit(iron(.3, 520, .03)), .06, .2)) * g
    def hinge(s, d, a=9, b=34, size=1.): return unit(creak(d, a, b, None, size)) + .25 * unit(drag(d, np.linspace(a * 7, b * 7, N(d)), [(1150, 22, 1), (1900, 20, .5)], bell(d), .15, 500, 3000))
    def gut(s, d, f=(66, 84, 58), top=1.2, jaw=(.2, .8, .3), wet=.5): c = [(d * i / (len(f) - 1), v) for i, v in enumerate(f)]; return unit(sum(g * unit(x) for g, x in ((1, throat(d, L(d, *c), bell(d, .12, .35, top), 26, jaw=L(d, (0, jaw[0]), (d * .4, jaw[1]), (d, jaw[2])), asym=.54, breath=.45, flutter=.5, rate=23, chest=.3)), (.45, sweep(white(N(d)), 230, 5) * bell(d)), (wet, gurgle(d, 55, 110, 560, bell(d))))))
    def slurp(s, d=.4, up=True): f = np.linspace(500, 1500, N(d)) if up else np.linspace(1400, 420, N(d)); return unit(sweep(white(N(d)) * np.clip(1 + wander(N(d), 60, .9), 0, 3), f, 3) * bell(d, .3, .3)) + .7 * unit(gurgle(d, 90, 250, 1100, bell(d)))
    def coins(s, d=.4, rate=45): return grains(d, rate, lambda: struck(.12, R(1500, 2300), R(.012, .03), 5, 1.2, .0003, 6000, .6), np.exp(-T(d) / (d * .4)))
    def foot(s): return mix(.26, (unit(wood(.2, R(190, 260))), 0, 1), (unit(thud(.2, 98, .035)), 0, .8), (unit(tooth(.05, R(1200, 1700))), .012, .3), (unit(s.coins(.2, 26)), .02, .2))
    def bite(s): return mix(.6, (s.lid(), 0, .9), (unit(jaws(1.7, .9)), 0, 1))
    def Idle(s): return mix(1.5, (s.gut(1.1, (48, 56, 44), .45, (.05, .2, .05), .8), .1, .7), (s.hinge(.5, 6, 12), .7, .5))
    def Alert(s): return mix(1.5, (s.hinge(.5, 12, 44), 0, .6), (s.gut(1.15, (62, 98, 90, 56), 1.7, (.2, 1, .4)), .25, 1), (unit(s.coins(.6)), .3, .2))
    def Hurt(s): return mix(.55, (unit(wood(.25, 210)), 0, .9), (s.gut(.42, (140, 112, 72), 1.6), .01, .9), (unit(s.coins(.3)), .03, .25))
    def Stun(s): return mix(1.3, (s.gut(.7, (100, 82, 54), 1.2), 0, .9), (s.hinge(.7, 26, 8), .3, .6), (s.lid(.7), .95, .6), (unit(s.coins(.5)), .1, .25))
    def Death(s): return mix(2.4, (s.gut(1.1, (112, 126, 84, 48), 1.8, (.6, 1, .2)), 0, 1), (s.hinge(.5, 30, 7), .1, .6), (s.lid(), .61, 1.2), (unit(wood(.4, 120)), .85, .7), (unit(s.coins(1.2, 70)), .63, .6), (unit(gurgle(1.0, 26, 80, 360, bell(1, .1, .8))), 1.15, .5))
    def Step(s): return s.foot()
    def Creak(s): d = .8; return s.hinge(d, R(6, 9), R(14, 22), R(.9, 1.15)) * L(d, (0, 0), (.08, 1), (.6, .8), (d, 0))
    def Reveal(s): return mix(1.3, (s.hinge(.32, 20, 70), 0, .8), (s.lid(), .3, .6), (s.foot(), .43, .7), (s.foot(), .47, .7), (s.gut(.95, (74, 124, 110, 60), 1.9, (.3, 1, .4)), .28, 1), (s.slurp(.35), .3, .5), (unit(s.coins(.6)), .3, .3))
    def Settle(s): return mix(1.3, (s.gut(.6, (60, 48), .5, (.3, .2, .05)), 0, .5), (s.hinge(.6, 24, 9), .15, .6), (s.lid(.8), .84, .9), (unit(wood(.2, 260)), 1.04, .3))
    def Dodge(s): return mix(.7, (s.foot(), 0, .9), (s.hinge(.25, 20, 40), .05, .4), (s.foot(), .4, 1), (s.lid(.6), .42, .6), (unit(s.coins(.3)), .42, .3))
    def Clatter(s): return mix(1.4, *[(s.lid(R(.6, 1)), t, .8) for t in (.1, .32, .5, .66, .8, .92, 1.03)], (s.gut(1.2, (70, 92, 100, 70), 1.2), .1, .7), (unit(s.coins(1.2, 50)), .1, .4))
    def wind(s, k, su):
        d = su + .06; f = {'Gulp': (46, 58, 92), 'Slam': (56, 70, 104), 'Crash': (60, 74, 110), 'Bounding': (64, 80, 108)}.get(k, (60, 74, 96)); v = s.gut(su, f, 1.3, (.1, .4, 1)) * np.linspace(.35, 1, N(su))
        p = [(v, 0, .9)]
        if k in ('Lash', 'Thrash'): p += [(s.slurp(su * .8), su * .15, .8), (s.hinge(su * .6, 14, 40), 0, .4)]
        elif k == 'Bounding': p += [(x, t, g) for t in (.42, .75) for x, g in ((s.foot(), .9), (s.lid(.7), .6))]
        elif k == 'Crash': p += [(s.lid(), .14, .8), (unit(rush(.5, .3, 90, 420)), .3, .5)]
        elif k in ('SpringL', 'SpringR'): p += [(s.foot(), .03, .7), (s.foot(), .46, .9), (s.hinge(.3, 16, 40), .3, .4)]
        else: p += [(s.hinge(su * .85, 10, 46), 0, .65), *s.tread(k, s.foot, .7)]
        if k == 'Gulp': p += [(s.slurp(.5), su - .52, .6)]
        return mix(d, *p)
    def blow(s, k, ac):
        yell = (s.gut(.4, (132, 104, 68), 1.8, (.7, 1, .2)), 0, .55)
        if k == 'Gnash': return mix(ac + .4, *[(s.bite(), ac * i / 3 + .03, 1) for i in range(3)], (s.gut(ac, (96, 120, 90), 1.5), 0, .5))
        if k in ('Lash', 'Thrash'): crack = (unit(struck(.08, 900, .006, 8, 1.3, .0003, 6000, .3)), .06, .8); return mix(.75, (unit(rush(.3 if k == 'Lash' else .5, .06 if k == 'Lash' else .15, 260, 1700)), 0, 1), *((crack, (s.slurp(.35, False), .16, .7)) if k == 'Lash' else ((s.slurp(.4, False), .1, .7),)), (unit(splat(.25, 120)), .07, .5), (s.gut(.3, (110, 80), 1.2), 0, .35))
        if k in ('Slam', 'Crash'): at = s.land(k, .04); return mix(1.2, yell, (s.lid(), at, .9), (unit(thud(.8, 54, .12)), at, 1.3), (unit(wood(.35, 130)), at + .005, .9), (unit(grit(.6, 180, 300, 1900, np.exp(-T(.6) / .16))), at + .01, .4), (unit(s.coins(.8, 80)), at + .01, .4))
        if k in ('Rake', 'SpringL', 'SpringR', 'Buck'): return mix(.7, yell, (unit(rush(.3, .08, 200, 1000)), 0, .9), (unit(grains(.18, 200, lambda: tooth(.04, R(1100, 1700)), np.exp(-T(.18) / .06))), .06, .5), (unit(wood(.2, 200)), .09, .7), *([(unit(thud(.4, 80, .07)), .06, .9)] if k == 'Buck' else []))
        if k == 'Gulp': return mix(1.3, yell, (s.bite(), .04, 1.2), (unit(gurgle(.5, 60, 100, 420, bell(.5))), .35, .7), (unit(pitch(bubble(170), .5)), .62, .9), (s.gut(.5, (58, 46), .6, (.1, .15, .05)), .68, .5))
        return mix(.85, yell, (s.bite(), .03, 1.2), (unit(tear(.35)), .12, .35))

# ==== Crystalback: an old grazer under a hill of glass ========================================================================================
class Crystalback(Beast):
    def bellow(s, d, f=(78, 120, 112, 70), top=1.5, jaw=(.15, .7, .25), asym=.66, breath=.3): c = [(d * i / (len(f) - 1), v) for i, v in enumerate(f)]; return unit(throat(d, L(d, *c), L(d, (0, 0), (min(.14, d * .2), top), (d * .7, top * .85), (d, 0)), 38, jaw=L(d, (0, jaw[0]), (d * .4, jaw[1]), (d, jaw[2])), asym=asym, breath=breath, flutter=.2, rate=17, chest=.45, dark=1000, tongue=.6, wide=5))
    def snort(s, d=.4, top=1.1): return unit(whisper(d, L(d, (0, 0), (.03, top), (d * .5, top * .5), (d, 0)), 38, .35)) + .35 * unit(s.bellow(d, (70, 52), .7, (.1, .2, .1), .6, .7))
    def chime(s, d=.6, rate=26, e=None): return grains(d, rate, lambda: glass(.5, R(780, 1900)), e if e is not None else np.exp(-T(d) / (d * .3)))
    def foot(s): return mix(.6, (unit(thud(.5, 50, .09, .005, .4, 750)), 0, 1), (unit(stone(.25, 190)), .004, .3), (unit(s.chime(.4, 12)), .02, .22), (unit(grit(.25, 130, 300, 1500, np.exp(-T(.25) / .07))), .02, .25))
    def boom(s, d=1.5): return mix(d, (unit(thud(d, 40, .19, .004, .5, 800)), 0, 1.4), (unit(stone(.6, 130)), .002, .9), (unit(grit(1.0, 230, 240, 1700, np.exp(-T(1.0) / .28))), .03, .5), (unit(s.chime(1.1, 34)), .03, .5))
    def scuff(s, d=.35): return unit(grind(d, bell(d, .2, .5), 1300))
    def Idle(s): return mix(2.0, (s.bellow(1.1, (56, 64, 52), .5, (.05, .15, .05)), .1, .7), (s.snort(.4, .7), 1.3, .5), (unit(s.chime(.6, 8)), .5, .2))
    def Alert(s): return mix(2.0, (s.snort(.35), 0, .6), (s.bellow(1.5, (74, 128, 136, 104, 66), 1.8, (.2, .9, .3), .6), .3, 1), (unit(s.chime(1.2, 18, np.ones(N(1.2)))), .35, .22))
    def Hurt(s): return mix(.75, (s.bellow(.6, pick((150, 128, 84), (134, 140, 80)), 1.6, (.5, .8, .2)), 0, 1), (unit(s.chime(.5, 40)), 0, .4))
    def Stun(s): return mix(1.5, (s.bellow(.8, (118, 92, 62), 1.2), 0, 1), (s.snort(.5), .85, .6), (unit(s.chime(.9, 22)), .05, .3))
    def Death(s): return mix(2.6, (s.bellow(1.3, (120, 146, 118, 78, 44), 1.8, (.5, 1, .2), .58), 0, 1), (s.foot(), .22, .8), (s.boom(1.4), .67, 1.2), (unit(s.chime(1.4, 60)), .7, .7), (s.snort(.9, .7), 1.5, .5))
    def Step(s): return s.foot()
    def Dodge(s): return mix(1.05, (s.snort(.3), 0, .5), (s.foot(), .28, .9), (s.foot(), .45, .7), (s.foot(), .7, .9))
    def Paw(s): return mix(1.4, (s.scuff(), .08, .8), (s.snort(.35), .4, .8), (s.scuff(), .56, .9), (s.snort(.4), .95, .9), (s.bellow(.9, (62, 74, 60), .8, (.1, .2, .1)), .3, .5))
    def Buck(s): return mix(1.5, (s.bellow(.7, (96, 130, 90), 1.4), 0, .8), (s.boom(.8), .45, .7), (s.boom(.8), .85, .6), (unit(s.chime(.6, 40)), .1, .4))
    def Graze(s): return mix(1.0, *[(unit(grains(.16, 160, lambda: glass(.06, R(1000, 1900)), bell(.16))) * .5 + unit(stone(.16, R(300, 420))), t, R(.6, 1)) for t in (.03, .3, .56)], (s.snort(.3, .5), .66, .3))
    def Break(s): return mix(1.1, (unit(glass(.6, 760)), 0, 1), (unit(glass(.5, 1130)), .006, .8), (unit(stone(.25, 300)), 0, .8), (unit(s.chime(.9, 90)), .02, .9))
    def wind(s, k, su):
        d = su + .06; f = {'Charge': (70, 88, 132), 'Quake': (66, 84, 128), 'Pounce': (74, 100, 136), 'Swerve': (72, 90, 126)}.get(k, (74, 88, 112)); p = [(s.bellow(su, f, 1.3, (.1, .3, .8)) * np.linspace(.35, 1, N(su)), 0, .9)]
        if k == 'Charge': p += [(s.scuff(.2), t, g) for t, g in ((.1, .75), (.32, .85), (.53, .95))] + [(s.snort(.25), .3, .6)] + s.tread(k, s.foot, .5)          # it paws three times
        elif k == 'Swerve': p += s.tread(k, s.foot, 1.)
        elif k == 'Bristle': p += [(unit(s.chime(su, 46, swell(su))), 0, 1), (unit(grind(su, swell(su), 1200)), 0, .4)]
        elif k == 'Gore': p += [(unit(drag(su * .7, 150, [(620, 7, 1), (1300, 9, .6), (300, 5, .7)], swell(su * .7), .3, 120, 2600)), su * .3, .6)]
        else: p += [(s.snort(.3), .02, .5), *s.tread(k, s.foot, .9)]
        return mix(d, *p)
    def blow(s, k, ac):
        yell = (s.bellow(.55, (150, 124, 80), 1.9, (.7, 1, .3), .6), 0, .65); at = s.land(k, .05); air = lambda hi=620, d=.5: (unit(rush(d, d * .27, 90, hi, 2, .9)), 0, .9)
        if k == 'Charge': return mix(ac + .7, yell, air(500, ac + .3), *s.tread(k, s.foot, 1.2, 'after'), (s.snort(.4), ac + .15, .5))
        if k == 'Trample': return mix(ac + .7, yell, *[(unit(thud(.6, R(44, 52), .12)) + .5 * unit(stone(.4, 150)), t, 1.1) for t in (.09, .4, .72)], (unit(s.chime(ac + .3, 24)), .05, .3))
        if k in ('Quake', 'Pounce'): return mix(2.0, (yell[0], 0, .45), (s.boom(1.9), at, 1.6), *[(unit(glass(.5, R(700, 1200))), at + R(.03, .35), .35) for _ in range(5)])
        if k == 'Stomp': return mix(1.2, (yell[0], 0, .4), (s.boom(1.0), at, 1.4))
        if k == 'Bristle': return mix(1.0, (unit(glass(.6, 820)), 0, .8), (unit(glass(.6, 1080)), .03, .8), (unit(glass(.6, 640)), .055, .8), (unit(s.chime(.8, 80)), .01, .9), (unit(rush(.3, .06, 300, 1600)), 0, .6), yell)
        if k == 'Tailsweep': return mix(1.1, air(560, .7), (unit(s.chime(.6, 30)), .08, .4), (unit(thud(.4, 60, .07)), .16, .5), yell)
        return mix(1.0, yell, air(), (unit(thud(.4, 62, .07)), .1, .7), (unit(s.chime(.4, 26)), .1, .35), (s.foot(), .14, .5))

# ==== Burrower: teeth, claws and loose earth =================================================================================================
class Burrower(Beast):
    def squeal(s, d, f=(420, 640, 380), top=1.3, asym=.62, breath=.35): c = [(d * i / (len(f) - 1), v) for i, v in enumerate(f)]; return unit(throat(d, L(d, *c), bell(d, .07, .4, top), 10.5, jaw=L(d, (0, .3), (d * .4, .7), (d, .2)), asym=asym, breath=breath, rough=.035, narrow=.45, flutter=.2, rate=37))
    def grunt(s, d=.2, f=130): return unit(throat(d, L(d, (0, f), (d, f * .7)), bell(d, .1, .5, 1), 13, jaw=.3, asym=.55, breath=.6, chest=.3))
    def sniff(s, n=3): return mix(.13 * n + .1, *[(unit(sweep(white(N(.09)), np.linspace(700, 1300, N(.09)), 2.5) * bell(.09, .5, .3)), i * .125 + R(0, .02), R(.6, 1)) for i in range(n)])
    def teeth(s, n=5, gap=.05): return beats(gap * n + .1, [i * gap + R(0, .01) for i in range(n)], lambda: unit(tooth(.06, R(1100, 1500))) + .6 * unit(bone(R(600, 800), .07)))
    def soil(s, d, e, rate=230): return unit(grit(d, rate, 220, 1500, e)) + .8 * unit(band(white(N(d)), 90, 700) * e * np.clip(1 + wander(N(d), 30, .7), 0, 3))
    def foot(s): return mix(.22, (unit(thud(.18, 110, .03, .003, .8, 1100)), 0, 1), (unit(grains(.1, 120, lambda: tooth(.03, R(1300, 2000)), np.exp(-T(.1) / .03))), .006, .3), (s.soil(.16, np.exp(-T(.16) / .05)), .01, .35))
    def Idle(s): return mix(1.2, (s.sniff(4), .05, .8), (s.grunt(.18, 110), .66, .5), (s.teeth(3), .88, .4))
    def Alert(s): return mix(1.15, (s.teeth(5, .045), 0, .7), (s.squeal(.75, (420, 780, 700, 400), 1.7, .58), .2, 1), (s.sniff(1), 1.0, .3))
    def Hurt(s): return mix(.4, (s.squeal(.3, pick((760, 940, 520), (840, 700, 430)), 1.6), 0, 1), (s.teeth(2), .2, .3))
    def Stun(s): return mix(1.1, (s.squeal(.45, (640, 480, 300), 1.1), 0, .9), (s.teeth(7, .07), .4, .6), (s.grunt(.2, 100), .85, .5))
    def Death(s): return mix(1.7, (s.squeal(.7, (820, 980, 640, 300), 1.8, .56), 0, 1), (s.grunt(.35, 120), .74, .6), (unit(thud(.4, 82, .07)), .62, 1), (s.soil(.6, np.exp(-T(.6) / .18)), .64, .5), (s.teeth(2, .1), 1.2, .3))
    def Step(s): return s.foot()
    def Dig(s): d = 1.0; return mix(d + .1, *[(s.soil(.2, bell(.2, .15, .6)), t, R(.7, 1)) for t in np.arange(0, .86, .115)], (unit(thud(.4, 60, .09)), .02, .5), (unit(gurgle(1, 12, 90, 200)), 0, .1))
    def Dodge(s): return mix(.6, (s.foot(), 0, .8), (s.foot(), .14, .6), (s.squeal(.14, (480, 620), .9), .02, .5), (s.soil(.35, bell(.35, .1, .6)), .08, .5), (s.foot(), .4, .8))
    def Erupt(s): return s.blow('Erupt', .25)
    def Sniff(s): return mix(1.35, (s.sniff(7), .05, 1), (s.teeth(4), 1.0, .7), (s.foot(), .2, .3))
    def wind(s, k, su):
        d = su + .06
        if k == 'Erupt': return mix(d, (s.soil(su, swell(su), 400), 0, 1), (unit(thud(su, 48, .1)), 0, .8), (s.squeal(su, (380, 620), 1.2), 0, .5))
        f = {'Maul': (300, 380, 640), 'Spring': (340, 460, 720), 'Scythe': (320, 420, 640), 'Weave': (330, 420, 460, 680)}.get(k, (380, 460, 600))
        p = [(s.squeal(su, f, 1.1, .57) * np.linspace(.3, 1, N(su)), 0, .85), (s.teeth(3), .02, .45)]
        p += s.tread(k, s.foot, .75)
        if k == 'Creep': p += [(s.soil(su, swell(su)), 0, .5)]
        return mix(d, *p)
    def blow(s, k, ac):
        yell = (s.squeal(.26, (820, 700, 430), 1.7, .58), 0, .6); claws = lambda: unit(grains(.18, 260, lambda: tooth(.035, R(1000, 1700)), np.exp(-T(.18) / .06)))
        if k == 'Erupt': return mix(1.5, (unit(thud(1.0, 44, .16)), 0, 1.3), (s.soil(1.2, np.exp(-T(1.2) / .28), 480), 0, 1), *[(unit(stone(.2, R(300, 520))), R(.1, .7), R(.15, .4)) for _ in range(9)], (s.squeal(.5, (600, 900, 460), 1.9), .02, .8))
        if k == 'Creep': return mix(ac + .35, yell, *[(x, ac * t + .02, g) for t in (.05, .55) for x, g in ((unit(rush(.2, .06, 260, 1200)), .9), (claws(), .6), (s.soil(.2, np.exp(-T(.2) / .06)), .6))])
        if k in ('Bite', 'SpringL', 'SpringR'): return mix(.5, yell, (unit(rush(.2, .05, 260, 1100)), 0, .5), (unit(jaws(.95, .5)), .045, 1.1), (s.teeth(2, .05), .13, .4))
        if k == 'Tailwhip': return mix(.55, (unit(rush(.36, .11, 280, 1700)), 0, 1), (unit(struck(.07, 800, .006, 7, 1.4, .0004, 5000, .3)), .11, .6), (unit(splat(.2, 130)), .115, .4), yell)
        if k in ('Maul', 'Spring'): at = s.land(k, .06); return mix(.95, yell, (unit(rush(.26, .06, 180, 900)), max(0, at - .15), .7), (unit(thud(.5, 66, .08)), at, 1.1), (claws(), at - .005, .7), (s.soil(.5, np.exp(-T(.5) / .14)), at + .01, .8))
        n = 2 if k == 'Scythe' else 1; return mix(.65, yell, *[(x, .06 * i + t, g) for i in range(n) for x, t, g in ((unit(rush(.28, .08, 260, 1350)), 0, .9), (claws(), .06, .6))], *([(unit(bone(520)), .12, .8)] if n == 2 else []), (unit(tear(.2)), .08, .3))

# ==== Foundry Sentinel: stone, iron, and a furnace that is never quite out =====================================================================
class Sentinel(Beast):
    def rub(s, d, e, f=70): return .8 * unit(groan(d, f, e)) + .7 * unit(grind(d, e, 1200))
    def gear(s, d, rate=12, e=None): return grains(d, rate, lambda: iron(.25, R(300, 480), .025, .0008, 2600), e)
    def core(s, d, e): return unit(fire(d, e, 60)) + .5 * unit(band(white(N(d)), 45, 130) * e)
    def foot(s): return mix(.8, (unit(thud(.7, 40, .12, .005, .5, 700)), 0, 1.1), (unit(iron(.6, 125, .11, .003, 1900)), .004, .5), (unit(stone(.3, 140)), .004, .5), (unit(grit(.4, 150, 220, 1400, np.exp(-T(.4) / .11))), .03, .3), (unit(s.gear(.3, 14)), .1, .15))
    def hammer(s, d=1.8): return mix(d, (unit(thud(d, 35, .22, .004, .5, 700)), 0, 1.4), (unit(iron(d, 96, .4, .0025, 2200)), .003, .8), (unit(stone(.6, 115)), .003, .9), (unit(grit(1.2, 260, 200, 1500, np.exp(-T(1.2) / .32))), .04, .5), *[(unit(stone(.25, R(240, 420))), R(.15, .7), R(.08, .25)) for _ in range(5)])
    def horn(s, d, f=(52, 58, 48), top=1.3):
        """The furnace drawing through its chest: the nearest it has to a voice."""
        c = [(d * i / (len(f) - 1), v) for i, v in enumerate(f)]; y = throat(d, L(d, *c), bell(d, .2, .35, top), 62, jaw=.35, asym=.95, breath=.6, rough=.006, dark=700, tongue=.3, narrow=.2, chest=.3); return unit(unit(y) + .5 * unit(sweep(y, 210, 8)) + .3 * unit(sweep(y, 465, 9)))
    def Idle(s): return mix(2.2, (s.core(2.0, bell(2.0, .3, .4)), 0, .6), (unit(groan(.9, 58, bell(.9))), .5, .4), (unit(s.gear(.7, 6, np.ones(N(.7)))), .9, .3))
    def Alert(s): return mix(2.2, (s.horn(1.7, (46, 66, 64, 50), 1.7), .1, 1), (s.rub(1.0, bell(1.0), 84), 0, .5), (s.core(1.8, bell(1.8, .3, .4)), .1, .5), (unit(iron(.7, 140, .16)), .05, .4))
    def Hurt(s): return mix(.9, (unit(iron(.8, R(120, 150), .14, .0014, 2600)), 0, 1), (unit(stone(.4, 180)), 0, .8), (unit(grit(.4, 130, 260, 1500, np.exp(-T(.4) / .12))), .02, .35), (s.horn(.5, (66, 48), 1), .02, .35))
    def Stun(s): return mix(1.9, (s.rub(1.3, L(1.3, (0, 0), (.05, 1), (.8, .7), (1.3, 0)), 96), 0, .9), (unit(steam(1.2, L(1.2, (0, 0), (.04, 1), (1.2, 0)), 2000)), .3, .5), (s.horn(.8, (60, 44, 34), 1), .1, .6), (s.foot(), 1.15, .6))
    def Death(s): return mix(3.4, (s.horn(1.4, (68, 60, 44, 28), 1.6), 0, .9), (s.rub(.9, bell(.9, .1, .4), 80), .05, .8), (unit(iron(1.2, 110, .3)), .3, .6), (s.hammer(2.0), .85, 1.3), *[(unit(stone(.5, R(120, 260))), t, .7) for t in (1.07, 1.25, 1.46, 1.73)], (unit(iron(1.0, 210, .22)), 1.45, .5), (s.core(1.8, L(1.8, (0, 1), (.4, .5), (1.8, 0))), 1.1, .6), (unit(steam(1.8, L(1.8, (0, 0), (.1, 1), (1.8, 0)), 1800)), 1.3, .4))
    def Step(s): return s.foot()
    def Wake(s): return mix(2.6, (unit(grind(1.6, bell(1.6, .3, .3), 1200)), 0, .7), (unit(grit(1.8, 110, 250, 1700, bell(1.8, .2, .5))), .1, .4), (s.core(1.9, swell(1.9)), .5, .7), (unit(groan(1.2, 66, bell(1.2))), .7, .6), (unit(iron(.9, 130, .22)), 1.5, .7), (s.horn(1.1, (40, 56, 50), 1.3), 1.4, .8))
    def Break(s): return mix(1.5, (unit(iron(1.4, 150, .3, .0008, 3400)), 0, 1), (unit(iron(.6, 260, .1)), .02, .6), (unit(stone(.4, 200)), 0, .8), (unit(iron(.8, 330, .16)), .42, .5), (unit(iron(.6, 340, .12)), .6, .3), (unit(grit(.5, 160, 300, 1900, np.exp(-T(.5) / .15))), .02, .4))
    def Dodge(s): return mix(1.4, (s.rub(.5, bell(.5), 74), 0, .4), (s.foot(), .37, .9), (s.foot(), .85, 1))
    def Pound(s): return mix(1.5, *[(unit(iron(.7, R(130, 150), .16, .0014, 2600)) + .6 * unit(thud(.5, 58, .09)), t, .9) for t in (.3, .55, .8, 1.04)], (s.horn(1.3, (50, 66, 60), 1.4), .1, .8))
    def wind(s, k, su):
        d = su + .06; e = swell(su); p = [(s.rub(su, e, {'Piston': 110, 'Hammerfall': 60, 'Slam': 58, 'Vault': 66}.get(k, 78)), 0, .8), (s.horn(su, (44, 52, 70), 1.3) * np.linspace(.3, 1, N(su)), 0, .6), (unit(s.gear(su, 10, e)), 0, .4)]
        if k == 'Vent': p += [(s.core(su, e), 0, 1), (unit(steam(su, e, 1800)), 0, .5)]
        p += s.tread(k, s.foot, .95)
        if k == 'Vault': p += [(s.foot(), .16, .8)]
        if k == 'Piston': p += [(unit(iron(.25, 330, .03, .0008)), su * .55, .6)]
        return mix(d, *p)
    def blow(s, k, ac):
        air = lambda d=.6, hi=480: (unit(rush(d, d * .27, 80, hi, 2, .9)), 0, .9); clank = (unit(iron(.9, 140, .16)), .1, .5)
        if k == 'Vent': e = L(ac + .6, (0, 0), (.03, 1), (ac, .85), (ac + .6, 0)); return mix(ac + .8, (s.core(ac + .6, e), 0, 1), (unit(steam(ac + .6, e, 2200)), 0, .8), (s.horn(ac, (76, 60), 1.6), 0, .5), (unit(iron(.7, 170, .1)), 0, .5))
        if k == 'Advance': return mix(ac + .7, *[(x, t, g) for t in (.29, .59, .89, 1.19) for x, g in ((s.foot(), 1.1), (unit(rush(.4, .1, 80, 460)), .5), (unit(iron(.5, 150, .1)), .35))], (s.rub(ac, bell(ac), 74), 0, .4))
        if k == 'Bulwark': return mix(ac + .3, (unit(iron(1.0, 120, .24, .0014, 2600)), 0, 1), (unit(iron(.8, 170, .16)), .03, .7), (unit(thud(.6, 48, .1)), 0, .9), (s.rub(ac, bell(ac), 62), .1, .4))
        if k in ('Hammerfall', 'Slam', 'Vault'): return mix(2.2, air(.3, 420), (s.hammer(2.0), s.land(k, .1), 1.35))
        if k == 'Piston': return mix(1.0, (unit(rush(.34, .07, 120, 720)), 0, .8), (unit(iron(.8, 180, .14, .0009, 3000)), .06, .9), (unit(thud(.4, 60, .07)), .06, .9), (unit(steam(.5, np.exp(-T(.5) / .12), 2200)), .08, .4))
        return mix(1.3, air(.75), clank, *s.tread(k, s.foot, .5, 'after'), (s.rub(.4, bell(.4), 90), 0, .35))

# ==== Deepcrawler: many legs, plates of stone, and a hiss that never comes from where it is =====================================================
class Deepcrawler(Beast):
    def legs(s, d, rate=22, e=None):
        """Ten legs, one after another: a ripple, not a rattle."""
        n = N(d); y = np.zeros(n); t = 0.; i = 0; e = np.ones(n) if e is None else e
        while t < d - .06:
            b = unit(shell(.06, (780, 960, 700, 1100, 860)[i % 5] * R(.93, 1.07))); k = N(t); m = min(len(b), n - k); y[k:k + m] += b[:m] * e[k] * R(.7, 1); t += (1 / rate / 2.2) * R(.8, 1.2) * (1.8 if i % 5 == 4 else 1); i += 1
        return y
    def plates(s, d, e, a=30, b=60): return drag(d, np.linspace(a, b, N(d)), [(430, 6, 1), (870, 8, .8), (1550, 9, .5), (230, 5, .7)], e, .2, 100, 3300)
    def hissing(s, d, e, low=1.): y = hiss(d, 500 * low, 3000, e, .55); return unit(y) + .5 * unit(sweep(y, 1150 * low, 3)) + .5 * unit(throat(d, L(d, (0, 74), (d * .5, 92), (d, 66)) * low, np.maximum(e, 0) * .8, 24, jaw=.3, asym=.5, breath=1.2, flutter=.7, rate=31))
    def shriek(s, d, f=(360, 520, 300), top=1.4): c = [(d * i / (len(f) - 1), v) for i, v in enumerate(f)]; return unit(throat(d, L(d, *c), bell(d, .08, .45, top), 15, jaw=.6, asym=.52, breath=.8, rough=.05, flutter=.45, rate=41))
    def hooks(s): return mix(.4, (unit(shell(.14, 480)), 0, 1), (unit(shell(.12, 720)), .007, .8), (unit(tooth(.09, 1100)), .004, .6), (unit(stone(.2, 320)), 0, .5), (unit(spit(.2, 2100)), .01, .35))
    def Idle(s): return mix(1.5, (unit(s.legs(.8, 13)), .1, .7), (s.hissing(.7, bell(.7, .4, .5), .8), .65, .5))
    def Alert(s): return mix(1.4, (unit(s.legs(.8, 30, swell(.8))), 0, .6), (s.hissing(1.0, L(1, (0, 0), (.2, 1), (.7, 1), (1, 0))), .15, .9), (s.shriek(.6, (320, 560, 480, 300), 1.6), .5, .8), (unit(s.plates(.6, bell(.6), 30, 90)), 0, .5))
    def Hurt(s): return mix(.5, (s.shriek(.36, pick((560, 640, 340), (600, 480, 300)), 1.6), 0, 1), (unit(stone(.2, 330)), 0, .6), (unit(s.legs(.3, 40)), .1, .4))
    def Stun(s): return mix(1.3, (s.shriek(.5, (480, 360, 240), 1.1), 0, .8), (unit(s.legs(1.1, 34, L(1.1, (0, 1), (1.1, .15)))), .05, .8), (s.hissing(.7, bell(.7, .1, .7), .8), .4, .5))
    def Death(s): return mix(2.4, (s.shriek(.8, (620, 700, 440, 230), 1.8), 0, 1), (unit(s.legs(1.6, 44, L(1.6, (0, .3), (.4, 1), (1.6, 0)))), .2, .8), (unit(thud(.5, 66, .09)), .42, 1.1), (unit(stone(.4, 210)), .42, .7), (unit(thud(.4, 80, .07)), .88, .7), (unit(s.plates(.8, bell(.8, .1, .8), 60, 14)), .6, .5), (s.hissing(1.0, bell(1, .1, .8), .7), .95, .6))
    def Step(s): return mix(.2, (unit(s.legs(.18, 40)), 0, 1), (unit(thud(.14, 130, .02)), 0, .3))
    def Warn(s): return mix(1.3, (s.hissing(1.1, swell(1.1, 1.2)), 0, .9), (unit(s.legs(1.0, 26, swell(1.0))), .05, .8), (unit(grit(.8, 60, 500, 2200, bell(.8))), .3, .5), (unit(s.plates(.5, swell(.5), 40, 110)), .6, .6))
    def Climb(s): return mix(1.1, (unit(s.legs(1.0, 24)), 0, 1), (unit(grit(1.0, 70, 450, 2100, np.ones(N(1.0)))), 0, .4), (unit(s.plates(.8, bell(.8), 26, 40)), .1, .4))
    def Dodge(s): return mix(.75, (unit(s.legs(.65, 42, bell(.65, .1, .3))), 0, 1), (unit(s.plates(.5, bell(.5), 40, 80)), .05, .5), (s.hissing(.3, bell(.3)), .02, .4))
    def Rise(s): return mix(1.4, (unit(s.plates(1.0, swell(1.0), 22, 90)), 0, .7), (s.hissing(1.2, L(1.2, (0, 0), (.7, 1), (1, 1), (1.2, 0))), .1, 1), (unit(s.legs(1.1, 20)), .1, .5), (unit(s.hooks()), .95, .6))
    def wind(s, k, su):
        d = su + .06; e = swell(su); p = [(s.hissing(su, e), 0, .7), (unit(s.plates(su, e, 26, 95)), 0, .7)]
        if k in ('Scuttle', 'Sidewind', 'Coil', 'Lash', 'Impale'): p += [(unit(s.legs(su, 40 if k in ('Sidewind', 'Scuttle') else 28)), 0, .7)]
        if k in ('Impale', 'Lash', 'Coil', 'Descend'): f = min(.5, su * .8); p += [(s.shriek(f, (280, 380, 560), 1.2), su - f, .5)]
        return mix(d, *p)
    def blow(s, k, ac):
        yell = (s.shriek(.3, (620, 480, 320), 1.7), 0, .5)
        if k == 'Flurry': return mix(ac + .4, *[(x, ac * i / 3 + .04, g) for i in range(3) for x, g in ((unit(s.hooks()), 1), (unit(rush(.2, .05, 240, 1100)), .5))], (s.hissing(ac, bell(ac)), 0, .4))
        if k == 'Impale': at = s.land(k, .04); return mix(1.3, yell, *[(x, at - .01 + i * .022, g) for i in range(4) for x, g in ((unit(shell(.14, R(420, 640))), .7), (unit(stone(.25, R(220, 340))), .6))], (unit(thud(.6, 58, .1)), at, 1.2), (unit(grit(.7, 200, 300, 1900, np.exp(-T(.7) / .19))), at + .02, .5))
        if k == 'Descend': at = s.land(k, .06); return mix(1.4, yell, (unit(rush(.2, .09, 150, 800)), 0, .5), (unit(thud(.9, 48, .14)), at, 1.3), (unit(stone(.5, 170)), at, .9), (unit(s.legs(.6, 46)), at + .04, .7), (unit(grit(.8, 220, 280, 1800, np.exp(-T(.8) / .22))), at + .02, .5))
        if k == 'Scuttle': return mix(ac + .45, yell, (unit(s.legs(ac + .1, 52)), 0, 1), (unit(rush(ac + .2, ac * .6, 130, 650)), 0, .7), (unit(s.hooks()), ac * .85, .8), (s.hissing(ac, bell(ac)), 0, .5))
        if k == 'Curl': return mix(ac + .3, (unit(stone(.4, 230)), 0, .9), (unit(s.plates(.4, bell(.4, .1, .6), 110, 30)), 0, .9), (unit(shell(.2, 420)), .1, .7), (unit(thud(.4, 70, .07)), .06, .8), (unit(grind(ac, bell(ac), 1100)), .1, .4), (s.hissing(ac, bell(ac), .8), .1, .35))
        if k == 'BodySweep': return mix(1.0, yell, (unit(rush(.6, .16, 120, 850, 2, .7)), 0, 1), (unit(s.legs(.6, 40)), .05, .6), (unit(s.hooks()), .16, .6), (unit(grit(.4, 160, 300, 1700, bell(.4))), .06, .4))
        return mix(.7, yell, (unit(rush(.3, .07, 200, 1100)), 0, .8), (unit(s.hooks()), .055, 1.1), (unit(s.legs(.3, 38)), .2, .4))

# ==== The Drowned Cathedral's two leaders: their kin have voices of their own already (Art/Cathedral/Sound/cues.py) ===========================
class PrecentorPenitent(Beast):
    """The choirmaster: a deep chest full of water, and the bells he carries."""
    def sing(s, d, f, top=1., wet=.5, asym=.93): c = [(d * i / (len(f) - 1), v) for i, v in enumerate(f)]; e = bell(d, .15, .35); return unit(unit(throat(d, L(d, *c), e * top, 19.5, jaw=L(d, (0, .15), (d * .5, .55), (d, .2)), asym=asym, breath=.4, rough=.014, tongue=.35)) + .5 * unit(throat(d, L(d, *c) * 1.5, e * top * .8, 18, jaw=.3, asym=.95, breath=.5, rough=.014)) + wet * unit(gurgle(d, 26, 110, 420, e)))
    def bells(s, d=1.6, n=3): return mix(d, *[(unit(struck(1.4, (466, 554, 622, 415)[i % 4], .28, 8, 1.6, .0012, 3200, 1.0, .02)), R(.0, .12) + i * R(.09, .16), R(.5, 1)) for i in range(n)])
    def Idle(s): return mix(2.0, (s.sing(1.5, (98, 104, 92), .6), .1, .8), (s.bells(1.2, 2), .5, .3))
    def Alert(s): return mix(2.6, (s.sing(1.9, (104, 156, 156, 117), 1.5, .3), .2, 1), (s.bells(2.0, 5), 0, .7))
    def Hurt(s): return mix(.9, (s.sing(.5, (180, 140, 96), 1.5, .6, .62), 0, 1), (s.bells(.8, 3), 0, .5))
    def Stun(s): return mix(1.6, (s.sing(1.1, (130, 100, 78), 1, .9, .6), 0, 1), (s.bells(1.2, 4), .1, .5))
    def Death(s): return mix(3.6, (s.sing(2.2, (156, 147, 117, 70), 1.4, .9, .7), 0, 1), (unit(thud(.7, 58, .1)), 2.0, 1), (s.bells(1.6, 8), 1.98, .9), (unit(gurgle(1.3, 34, 80, 380, bell(1.3, .1, .8))), 2.1, .5))
class ElderSluiceEel(Beast):
    """Older than the flood: a bull's voice under water."""
    def bellow(s, d, f, top=1.4, wet=.6): c = [(d * i / (len(f) - 1), v) for i, v in enumerate(f)]; return unit(unit(throat(d, L(d, *c), bell(d, .1, .4, top), 36, jaw=L(d, (0, .1), (d * .4, .8), (d, .2)), asym=.55, breath=.5, flutter=.5, rate=16, chest=.5, dark=900)) + wet * unit(gurgle(d, 48, 70, 380, bell(d))))
    def wash(s, d=.9): return unit(band(white(N(d)), 160, 1500) * L(d, (0, 0), (.05, 1), (d, 0)) * np.clip(1 + wander(N(d), 24, .5), 0, 3)) + .5 * unit(gurgle(d, 70, 160, 800, np.exp(-T(d) / .3)))
    def Idle(s): return mix(2.0, (s.bellow(1.2, (40, 48, 38), .6, .9), .1, .8), (s.wash(.8), 1.0, .3))
    def Alert(s): return mix(2.1, (s.bellow(1.6, (52, 88, 82, 46), 1.8), .1, 1), (s.wash(1.2), 0, .6))
    def Hurt(s): return mix(.8, (s.bellow(.6, (112, 90, 56), 1.6), 0, 1), (s.wash(.5), 0, .4))
    def Stun(s): return mix(1.6, (s.bellow(1.0, (84, 64, 44), 1.2, .9), 0, 1), (s.wash(.9), .5, .5))
    def Death(s): return mix(3.6, (s.bellow(2.1, (84, 104, 66, 32), 1.8, .8), 0, 1), (unit(thud(.9, 42, .16)), 2.05, 1.1), (s.wash(1.4), 2.05, .9), (unit(gurgle(1.2, 26, 60, 300, bell(1.2, .1, .8))), 2.3, .5))

KINDS = dict(Hound=Hound, Scavenger=Scavenger, Skeleton=Skeleton, Knight=Knight, Brute=Brute, Spider=Spider, Broodmother=Broodmother, Bat=Bat, Mimic=Mimic, Crystalback=Crystalback, Burrower=Burrower, Sentinel=Sentinel, Deepcrawler=Deepcrawler)
# The variants have calls of their own; their blows are their kin's, at their own pitch (CreatureVariants.cs).
VARIANTS = dict(AlphaHound=AlphaHound, ShadowHound=ShadowHound, ArmoredScavenger=ArmoredScavenger, TricksterScavenger=TricksterScavenger, AncientBrute=AncientBrute, CursedBrute=CursedBrute, PrecentorPenitent=PrecentorPenitent, ElderSluiceEel=ElderSluiceEel)
CALLS = ('Idle', 'Alert', 'Hurt', 'Stun', 'Death')
# Sounds the game already asks for by another name (Mimic.cs, Sentinel.cs, Crystalback.cs, Burrower.cs, Deepcrawler.cs).
NAMED = {'Mimic': {'MimicCreak': 'Creak', 'MimicReveal': 'Reveal', 'MimicSettle': 'Settle'}, 'Sentinel': {'SentinelWake': 'Wake', 'PlateBreak': 'Break'}, 'Crystalback': {'CrystalBreak': 'Break', 'Graze': 'Graze'}, 'Burrower': {'Dig': 'Dig', 'Erupt': 'Erupt'}, 'Deepcrawler': {'DeepcrawlerWarn': 'Warn', 'Climb': 'Climb'}}
