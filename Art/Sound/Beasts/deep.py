"""What the Last Sovereign, the Sea Bishop and the Drowned Cathedral are made of, on top of kit.py. Arithmetic only, like the rest.

Every sound is written as cue(name, whose, what happens): the action first, in words, and then the sound of exactly that, so the two cannot part.
How long each is, how many takes it has and how loud the game had it before are in bosses.json; nothing in the game has to change for these.
steel()    a sword as long as a man is tall and half as long again          plates()  a suit of armour with somebody moving in it
splash()   a body meeting water: slap, crown, the hole closing, the rain    flow()    water on the move
toll()     a cast bell, its partials in pairs that beat                     rubble()  broken stone coming down, every piece bouncing by itself
moan(), bellow(), scream(), chant()   throats of flesh (kit.throat), from a man's to one the size of a cart
bowed()    glass that is rubbed: breath through a very narrow resonance, never a clean tone
hall()     the tail of a stone room"""
import json, os
import numpy as np
from scipy import signal
import kit
from kit import *

HERE = os.path.dirname(os.path.abspath(__file__)); L = line; u = unit
SPEC = json.load(open(os.path.join(HERE, 'bosses.json')))
MOVES = {m['id']: m for v in json.load(open(os.path.join(HERE, '../../Cathedral/Creatures/moves.json'))).values() if isinstance(v, list) for m in v}
hit = lambda k: MOVES[k]['startup']                               # when a blow is let go, and when it is over
over = lambda k: MOVES[k]['startup'] + MOVES[k]['active']
CUES = {}
def cue(name, who, what, wet=.16, room=1.8, loud=None, end=.12, down=9):
    def keep(f): CUES[name] = dict(make=f, who=who, what=what, wet=wet, room=room, loud=loud, end=end, down=down); return f
    return keep
def pick(*a): return a[kit.rng.integers(len(a))]
def hump(d, a, b, c, e):
    """Nothing until a, all of it from b to c, nothing after e (seconds)."""
    t = T(d); up = np.clip((t - a) / max(b - a, 1e-4), 0, 1); dn = np.clip((e - t) / max(e - c, 1e-4), 0, 1); y = np.minimum(up, dn); return y * y * (3 - 2 * y)
def dies(d, tau, at=0., rise=.002): t = T(d) - at; return np.where(t < 0, 0, (1 - np.exp(-np.maximum(t, 0) / rise)) * np.exp(-np.maximum(t, 0) / tau))
def hall(x, secs, wet):
    n = N(secs); t = np.arange(n) / SR; w = white(n)
    tail = band(w, 90, 700, 1) * np.exp(-6.9 * t / secs) + .55 * band(white(n), 600, 2600, 1) * np.exp(-6.9 * t / (secs * .5)); tail *= 1 - np.exp(-t / .02)
    x = np.asarray(x); far = signal.fftconvolve(np.concatenate([np.zeros(N(.014)), x]), tail / np.sqrt((tail ** 2).sum()))[:len(x)]
    return x + far * wet * .8

# ---- Steel and plate.
def steel(d, held=1., dark=2200, blows=3, blunt=.0006):
    """The greatsword struck: bent across its width (D), twisted (A), and a crowd of modes across its flat; the hand on it damps it."""
    f, k = [], []
    for r in (1, 2.756, 5.404, 8.933, 13.34): f += [146.8 * r, 146.8 * r * (1 + R(.002, .006))]; k += [1.1, .7]
    for i in range(1, 16): f.append(110 * i * R(.99, 1.01)); k.append(R(.1, .45))
    for i in range(4, 34): f.append(12.4 * ((i + .5) / 1.5) ** 2 * R(.97, 1.03)); k.append(R(.3, 1.3))
    t = T(d); y = np.zeros(len(t))
    for q, g in zip(f, k):
        if q < 6500: y += np.sin(2 * np.pi * q * t + R(0, 6.3)) * np.exp(-t * held * (1.6 + (q / 420) ** .85)) * g / (1 + (q / dark) ** 2)
    x = np.zeros(N(.14)); at = 0.
    for i in range(blows):
        b = N(blunt * 5); j = N(at)
        if j + b < len(x): x[j:j + b] += np.exp(-np.arange(b) / (blunt * SR)) * (1 + .6 * white(b)) * .55 ** i
        at += R(.007, .028)
    y = signal.fftconvolve(y, x)[:len(t)]; p = np.abs(y).max() + 1e-9; y = np.tanh(1.8 * y / p); k_ = len(t) // 3; y[-k_:] *= np.linspace(1, 0, k_) ** 1.5; return y
def sweepblade(d, at, wide=1., fast=1.):
    """A slab of steel through the air: the push you feel, the roar of its wake, a little edge above it."""
    r = rush(d, at, 70 / wide, 520 * fast / wide, 2.4, .9, .9); e = rush(d, at, 380, 1500 * fast, 4.2, .1, 1.3); s = np.sin(2 * np.pi * np.cumsum(38 + 26 * dies(d, .1, max(0, at - .05), .05)) / SR) * hump(d, at - .12, at, at + .02, at + .22)
    return u(r) + .33 * u(e) + .5 * u(s)
def clack(f=None, d=.35, ring=.05): f = f or R(170, 420); return u(iron(d, f, ring, .0011, 2600)) + .5 * u(struck(d * .6, f * .52, .03, 7, 1.3, .002, 1500)) + .25 * u(thud(.15, 130, .02))
def lame(d=.22, n=4, f=620): return beats(d + .1, [d * i / n + R(0, .014) for i in range(n)], lambda: iron(.12, f * R(.8, 1.3), .018, .0004, 3800), [R(.4, 1) for _ in range(n)])
def leather(d, e, f=9): return u(drag(d, L(d, (0, f), (d, f * 2)), [(240, 9, 1), (430, 11, .8), (790, 12, .4)], e, .4, 90, 1500))
def plates(d, n, first=0., last=None, low=170, high=520, die=.85):
    last = d * .6 if last is None else last; p = []
    for i in range(n): p.append((clack(R(low, high) if i else low * R(1, 1.2)), first + (last - first) * i / max(1, n - 1) + R(0, .035), R(.5, 1) * die ** i))
    return mix(d, *p, (u(lame(min(.3, d * .5), 5)), first + .02, .3), (leather(min(.6, d * .8), hump(min(.6, d * .8), 0, .06, .2, min(.6, d * .8))), first, .22))
def cloak(d, n=4, w=1.):
    y = [(u(band(white(N(.2)), 60, 480 / w) * dies(.2, .035, 0, .006)), d * (.1 + .6 * (i + R(-.2, .2)) / n), R(.4, 1) * .85 ** i) for i in range(n)]
    return mix(d, *y, (u(band(white(N(d)), 90, 900 / w, 1) * hump(d, 0, d * .3, d * .4, d) * (1 + wander(N(d), 17, .4))), 0, .45))
def helm(x):
    """What is said inside a bucket of steel."""
    x = np.asarray(x); y = x.copy()
    for ms, g in ((1.1, .5), (1.74, -.35), (3.1, .25)): i = int(ms * SR / 1000); y[i:] += g * x[:-i]
    return .5 * u(y) + .55 * u(sweep(y, 410., 3)) + .3 * u(sweep(y, 1120., 4))
def king(d, f, e, jaw=.4, split=.57, breath=.55): return helm(throat(d, f, e, 25, jaw=jaw, asym=split, flutter=.35, rate=21, breath=breath, chest=.6, rough=.03, edge=.26, dark=900))
def azure(d, e, voices=.4):
    """The fire of the dead: no crackle, a draught that leans and roars, and somewhere in it people."""
    n = N(d); g = np.clip(1 + wander(n, 8, .4) + wander(n, 21, .25), .1, 3); y = u((band(white(n), 45, 330) * 1.4 + .55 * sweep(white(n), 420 + 420 * np.clip(e, 0, 1) * g, .9)) * g * e)
    if voices: y = y + voices * u(sum(np.asarray(throat(d, f * R(.98, 1.02), np.clip(e, 0, 1.2) * .7, 19, jaw=L(d, (0, .1), (d * .5, R(.4, .8)), (d, .2)), asym=.93, breath=.9, dark=900)) for f in (R(100, 118), R(146, 172))))
    return y
def bowed(d, f, e, q=38): n = N(d); return u(sum(np.asarray(sweep(white(n), f * r * (1 + wander(n, 5, .0035)), q)) * g for r, g in ((1, 1), (1.006, .8), (2.31, .3), (3.9, .1))) * (1 + wander(n, 8, .25)) * e)
def shards(d, n=30, late=.12, lo=900, hi=2700): return u(mix(d, *[(glass(.3, R(lo, hi)), min(d - .05, kit.rng.exponential(late)), kit.rng.exponential(.5) + .1) for _ in range(n)]))

# ---- Stone.
def piece(s): return struck(.12 + .05 * s, R(420, 1500) / s, R(.006, .016) * s, 7, 1.4, .0007 * s, 4200, .5) + .5 * s * struck(.12, 190 / s ** .5, .014, 3, 1.3, .002, 900)
def rubble(d, n, first=0., late=.4, size=(.5, 1.8)):
    """Broken stone comes down: every piece bounces by itself, sooner and softer each time, and the heavy ones come first."""
    p = []
    for _ in range(n):
        s = R(*size); t = first + kit.rng.exponential(late) * (1.4 - .3 * s); g = R(.25, 1) * s; hop = R(.06, .2)
        for _ in range(int(kit.rng.integers(1, 5))):
            if t > d - .08: break
            p.append((piece(s), t, g)); t += hop; hop *= .6; g *= .45
    return u(mix(d, *p) + .06 * u(grit(d, 260, 500, 2600, dies(d, late * 1.3, first)))) if p else np.zeros(N(d))
def rend(d=.6, size=1.):
    """Stone breaking: a run of small failures that becomes one, and its dull body."""
    pre = [(piece(R(.5, 1)), R(0, .035), R(.2, .5)) for _ in range(6)]
    return u(mix(d, *pre, (u(struck(.3, 330 / size, .03, 16, 1.1, .0009, 4600, .35)), .02, 1), (u(struck(.3, 210 / size, .035, 12, 1.2, .002, 2500)), .032, .8), (u(thud(.45, 62 / size, .09)), .025, .9), (u(band(white(N(.2)), 180, 2300) * dies(.2, .028)), .02, .55)))
def scrapestone(d, e, f=1.): return u(grind(d, e, 1300)) + .6 * u(drag(d, L(d, (0, 34), (d, 46)), [(130 * f, 5, 1), (290 * f, 6, .9), (560 * f, 7, .6), (1200 * f, 7, .25)], e, .5, 55, 2300))
def boom(f=40, d=1.2, hold=.2): return u(thud(d, f, hold, .005, .2, 420)) + .45 * u(thud(d * .6, f * 1.9, hold * .4, .003, .5, 900))

# ---- Water.
def splash(d=1., big=1., bright=1.):
    t = T(d); n = len(t); slap_ = band(white(n), 90 / big, 1500 * bright) * np.exp(-t / (.022 * big ** .5)); crown = band(white(n), 260, 2500 * bright / big ** .25, 1) * (1 - np.exp(-t / (.02 * big))) * np.exp(-t / (.13 * big)) * np.clip(1 + wander(n, 60, .5), .1, 3)
    p = [(u(slap_), 0, 1), (u(crown), .006, .8), (u(gurgle(d, 190 * big ** .5, 130 / big ** .4, 900, np.exp(-t / (.24 * big)))), .03, .75)]
    for i in range(1 + int(big)): p.append((u(np.sin(2 * np.pi * np.cumsum(R(62, 105) / big ** .4 * (1 + 3.5 * T(.2))) / SR) * dies(.2, .06, 0, .012)), .05 * big + R(0, .09) * big, .7))
    p.append((u(gurgle(d, 60, 600, 1700, np.clip(t / (.2 * big), 0, 1) * np.exp(-t / (.34 * big)))), .05, .28 * bright)); return mix(d, *p)
def flow(d, e, big=1., bright=.5):
    n = N(d); g = np.clip(1 + wander(n, 5, .3) + wander(n, 17, .25), .1, 3)
    return u(u(gurgle(d, 210, 95 / big ** .5, 760, np.clip(e, 0, 1.5))) + .8 * u(band(white(n), 45, 420 / big ** .3, 1) * g * e) + bright * .6 * u(sweep(white(n), (620 + 500 * np.clip(e, 0, 1)) * g ** .4, .8) * e ** 1.5 * g))
def under(x): return lp(x, 620, 2)
def drip(): f = R(520, 1150); return u(mix(.35, (bubble(f), .012, 1), (bubble(f * R(.55, .8)), R(.03, .07), .5), (u(band(white(N(.02)), 600, 3000) * dies(.02, .003)), 0, .15)))

# ---- Bronze, chain, shell.
def toll(d, f, clap=.5, long_=1., dark=3200):
    """A cast bell. f is the note it is said to have; the hum lies an octave under it. Every partial is two, a hair apart, and they beat."""
    t = T(d); y = np.zeros(len(t))
    for r, s, g in ((.5, 9, .5), (1, 5.5, .75), (1.187, 6, .85), (1.5, 3.4, .35), (2, 4.2, 1), (2.52, 2, .4), (2.67, 1.9, .3), (3.01, 2.2, .55), (4.17, 1.4, .4), (5.43, .9, .3), (6.8, .6, .22), (8.2, .45, .16), (9.9, .3, .1)):
        for q, h in ((1, 1), (1 + R(.0008, .0028), R(.5, .9))): y += np.sin(2 * np.pi * f * r * q * t + R(0, 6)) * np.exp(-t * 6.9 / (s * long_)) * g * h / (1 + (f * r / dark) ** 2)
    y *= 1 - np.exp(-t / .0012); return u(y) + clap * u(iron(min(d, .5), f * 1.7, .03, .0008, 4000)) + clap * .6 * u(thud(min(d, .4), 95, .04))
def links(d, rate, e=None, f=(620, 1500)): return u(grains(d, rate, lambda: iron(.13, R(*f), R(.012, .028), .0004, 5200), e))
def carapace(f=190, d=.4): return u(struck(d, f, .028, 14, 1.25, .0011, 3600, .4)) + .5 * u(struck(d * .7, f * 2.3, .012, 8, 1.5, .0006, 5000, .4)) + .5 * u(thud(.25, f * .42, .05))
def creaks(d, e, rate=12, f=1.): return u(drag(d, rate * np.exp(wander(N(d), 4, .35)), [(210 * f, 7, 1), (410 * f, 9, .9), (760 * f, 10, .6), (1350 * f, 9, .25)], e, .5, 80, 2600))
def ticks(d, e, rate=24, f=(800, 1700)): return u(grains(d, rate, lambda: shell(.05, R(*f)), e))
def crackshell(f=300, d=.5): return u(mix(d, *[(shell(.1, R(500, 1500)), R(0, .05), R(.3, .7)) for _ in range(7)], (carapace(f), .03, 1.1), (u(tear(.3)), .04, .35)))

# ---- Throats.
def moan(d, notes, e, jaw=(.1, .45, .1), size=17., split=.93, breath=.45, press=.7):
    return u(throat(d, L(d, *notes), np.asarray(e) * press, size, jaw=L(d, (0, jaw[0]), (d * .45, jaw[1]), (d, jaw[2])), asym=split, breath=breath, rough=.014, chest=.3, edge=.3, dark=1250))
def drowned(x, k=.8):
    """A throat with water standing in it."""
    n = len(x); return u(np.asarray(x) * np.clip(1 - k + k * 1.6 * lp(np.clip(wander(n, 24, .8), 0, 2), 60), 0, 2)) + .4 * k * u(gurgle(n / SR, 60, 160, 700, np.clip(np.abs(lp(np.abs(np.asarray(x)), 12)) / (np.abs(np.asarray(x)).mean() + 1e-9), 0, 1.5)))
def chant(d, notes, e, n=2, jaw=(.15, .5, .2)):
    return u(sum(np.asarray(moan(d, [(0, f * R(.97, .99)), (.12, f * R(.992, 1.008)), (d, f * R(.985, 1.))], np.roll(np.asarray(e), N(R(0, .05))), jaw, R(15.5, 19), .97, .4, .55)) for f in notes for _ in range(n)))
def bellow(d, notes, e, size=48., split=.55, wet=.6, jaw=(.2, .8, .3)):
    return drowned(u(throat(d, L(d, *notes), e, size, jaw=L(d, (0, jaw[0]), (d * .35, jaw[1]), (d, jaw[2])), asym=split, flutter=.5, rate=15, breath=.5, chest=.8, rough=.03, dark=720)), wet)
def scream(d, notes, e, split=.6, size=16.5):
    """Somebody who has not used it for four hundred years: it tears in two on the way out, and something lower goes with it."""
    a = throat(d, L(d, *notes), np.asarray(e) * 2.1, size, jaw=L(d, (0, .3), (d * .3, 1), (d, .4)), asym=split, flutter=.3, rate=38, breath=.6, rough=.03, edge=.2, dark=1500); b = throat(d, L(d, *[(t, f * .26) for t, f in notes]), np.asarray(e) * 1.5, 26, jaw=.7, asym=.53, flutter=.5, rate=29, breath=.5, chest=.5, dark=900)
    return u(warm(u(a), 2.2)) + .75 * u(b)
def gasp(d, e, size=18., jaw=.5): return u(whisper(d, np.asarray(e) * 1.2, size, jaw))
def horn(d, f, e, bore=70.):
    """A war horn is a throat of brass: lips for folds, and a long tube."""
    x = throat(d, f, e, bore, jaw=.75, asym=.98, breath=.12, rough=.006, edge=.16, dark=900, chest=.25); y = throat(d, f * 1.498, np.asarray(e) * .8, bore * .7, jaw=.7, asym=.98, breath=.1, rough=.006, edge=.16, dark=900)
    return u(warm(u(x), 1.8)) + .5 * u(y)
