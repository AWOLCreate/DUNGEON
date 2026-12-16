"""Hollowdeep creatures, the mine, and Kista's world sounds, rebuilt from materials and voices.

Each cue keeps the length of the cue it replaces (timings in the creatures' moves were tuned to
them). Living creatures get voices (vocal tracts scaled to their size); constructs get materials
(stone grinding, iron groaning, plates, furnace and steam); the mine and the castle get rock, wood,
chain, ratchet and bell physics. The two magic cues (Arise, Decree) are built from the same matter, below.

Run with Blender's Python:  python -I -B Art/Sound/hollowdeep.py
"""
import sys
from pathlib import Path
import numpy as np

sys.path.insert(0, str(Path(__file__).parent))
from dsp import *  # noqa: F401,F403
from matter import *  # noqa: F401,F403
import hounds
from creatures import vocal
from recorded import k, trim, pitch, eq, mix, fit, count


def length(key):
    x, sr = read(sorted(BANK.rglob(f'{key}_0.wav'))[0])
    return len(x) / sr


def length(key):
    x, sr = read(sorted(BANK.rglob(f'{key}_0.wav'))[0])
    return len(x) / sr


def cue(key, make):
    d = length(key)
    emit(None, key, count(key), lambda i: fit(np.asarray(make(d, i), float), d))


def step_rec(i, ratio):
    return trim(pitch(k(f'footstep0{(i * 3 + 2) % 10}'), ratio))


def heavy_step(d, i, size=1.0, material='stone'):
    n = int(d * SR)
    t = clock(d)
    y = at(n, eq(step_rec(i, 0.5 / size ** 0.3), high=1500), 0, 0.8)
    y += lowpass(noise(n), 80) * env(t, 0.004, 0.08 * size) * 1.4
    if material == 'iron':
        y += at(n, iron_hit(min(d, 0.6), size * 0.8, 0.25), 0.004, 0.35)
    elif material == 'crystal':
        y += at(n, crystal(min(d, 0.4), r(1700, 2200), 2), 0.01, 0.15)
    else:
        y += at(n, rock_hit(min(d, 0.4), size), 0.002, 0.5)
    return y


# ---------------------------------------------------------------- living creatures

def burrower(tag):
    v = dict(size=1.25, jitter=0.07, shimmer=0.3, sub=0.3, breath=0.9, nasal=0.6)
    return {
        'Alert': lambda d, i: hounds.voice(d, [(0, 320), (0.3, 520), (1, 360)], [(0, 0.3), (0.3, 1), (1, 0.4)],
                                           [(0, 0), (0.1, 1), (0.8, 0.8), (1, 0)], flutter=0.5, **v),
        'Hurt': lambda d, i: hounds.voice(d, [(0, 600), (0.2, 760), (1, 420)], [(0, 0.6), (1, 0.4)],
                                          [(0, 0), (0.08, 1), (1, 0)], **{**v, 'jitter': 0.03}),
        'Death': lambda d, i: mix((0, hounds.voice(0.3, [(0, 650), (1, 420)], [(0, 0.7), (1, 0.3)], [(0, 0), (0.1, 1), (1, 0)], **v), 1.0),
                                  (0.25, hounds.voice(d - 0.3, [(0, 260), (1, 120)], [(0, 0.3), (1, 0.05)], [(0, 0), (0.1, 0.8), (1, 0)],
                                                      **{**v, 'jitter': 0.12, 'sub': 0.5}), 0.8), d=d),
        'Idle': lambda d, i: mix(*[(a, hounds.huff(0.5), 1.0) for a in (0, 0.45) if a < d], d=d),
        'Stun': lambda d, i: hounds.voice(d, [(0, 420), (0.5, 470), (1, 300)], [(0, 0.2), (1, 0.1)],
                                          [(0, 0), (0.15, 0.9), (0.8, 0.6), (1, 0)], **v),
    }[tag]


def burrower_attack(kind):
    def make(d, i):
        n = int(d * SR)
        y = at(n, hounds.growl(min(d, 0.4), 150, 1.4, 0.8, flutter=0.6), 0, 0.7)
        if kind in ('Rake', 'Maul'):
            y += at(n, hiss(0.25, 1500, 7000), d * 0.35, 0.4) + at(n, hounds.snap(int(0.1 * SR), 0), d * 0.5, 0.6)
        if kind in ('Dig', 'Creep'):
            y += at(n, rock_fall(d, 18 if kind == 'Dig' else 8, 0.5), 0, 0.8)
        if kind in ('Erupt', 'Spring'):
            y += at(n, rock_fall(d, 40, 0.8), 0, 1.0) + at(n, lowpass(noise(n), 90), 0, 0.6)
        return y
    return make


def crystalback(tag):
    v = dict(size=1.85, jitter=0.08, shimmer=0.3, sub=0.5, breath=0.6, flutter=0.3, flutter_hz=15)
    tinkle = lambda d: sum(at(int(d * SR), crystal(0.6, r(1400, 2600), 1), r(0, d * 0.6), r(0.2, 0.5)) for _ in range(3))
    voices = {
        # The calls are lifted into a bellow's range and roughened less (audio pass 2): at 45-85 Hz with full
        # roughness they held a pitch 10% of the time and read as rumble.
        'Alert': ([(0, 72), (0.3, 112), (1, 80)], [(0, 'o'), (0.3, 'a'), (1, 'o')]),
        'Idle': ([(0, 66), (1, 61)], [(0, 'u'), (1, 'o')]),
        'Hurt': ([(0, 90), (0.2, 110), (1, 60)], [(0, 'a'), (1, '@')]),
        'Stun': ([(0, 60), (0.5, 70), (1, 50)], [(0, 'u'), (1, 'u')]),
        'Death': ([(0, 85), (0.2, 95), (1, 35)], [(0, 'a'), (0.6, 'o'), (1, 'u')]),
    }
    f0, vw = voices[tag]

    if tag in ('Alert', 'Idle'):
        v = {**v, 'jitter': 0.04, 'shimmer': 0.17, 'sub': 0.28, 'breath': 0.4, 'flutter': 0.18}

    def make(d, i):
        y = vocal(d, f0, vw, [(0, 0), (0.12, 1), (0.8, 0.8), (1, 0)], **v)
        return mix((0, y, 1.0), (0, tinkle(d), 0.18 if tag != 'Idle' else 0.08), d=d)
    return make


def crystalback_attack(kind):
    def make(d, i):
        n = int(d * SR)
        y = at(n, vocal(min(d, 0.5), [(0, 60), (1, 85)], [(0, 'o'), (1, 'a')], [(0, 0), (0.2, 1), (1, 0)],
                        size=1.85, jitter=0.08, sub=0.5, breath=0.6), 0, 0.6)
        y += at(n, whoosh(d, 150, 800, 0.55, 2.0), 0, 0.8)
        if kind in ('Headbutt', 'Quake', 'Charge'):
            y += at(n, rock_hit(0.6, 1.6), d * (0.45 if kind != 'Charge' else 0.7), 1.0)
        if kind == 'Quake':
            y += at(n, rock_fall(d * 0.6, 25, 0.7), d * 0.45, 0.6)
        if kind in ('Bristle', 'Tailsweep', 'Graze'):
            y += sum(at(n, crystal(0.5, r(1600, 2800), 1), r(0, d * 0.7), 0.35) for _ in range(5))
        if kind == 'Graze':
            y = at(n, hounds.huff(min(d, 0.5)), 0, 0.6) + at(n, rock_fall(d, 6, 0.4), 0.1, 0.3)
        return y
    return make


def deepcrawler(tag):
    """No voice box: a hiss from spiracles and the click of mouthparts and legs."""
    def make(d, i):
        n = int(d * SR)
        if tag == 'Alert':
            return at(n, hiss(d, 1800, 9000), 0, 1.0) + at(n, clicks(d, 30, 1500, 6000), 0, 0.8)
        if tag == 'Warn':   # a rattling hiss, like a rattlesnake: fast pulses of noise
            t = clock(d)
            gate = (np.sin(2 * np.pi * 48 * t) > 0.2) * 1.0
            return hiss(d, 2500, 10000) * lowpass(gate, 400)
        if tag == 'Hurt':
            return at(n, hiss(d, 3000, 11000), 0, 1.0) + at(n, clicks(d, 12, 2000, 7000), 0, 0.5)
        if tag == 'Death':
            t = clock(d)
            return hiss(d, 1500, 8000) * np.exp(-t * 2) + clicks(d, 25, 1200, 5000) * np.exp(-t * 3)
        if tag == 'Stun':
            return clicks(d, 18, 1200, 5000)
        if tag == 'Idle':
            return clicks(d, 10, 1500, 6000) * 0.6
        if tag == 'Step':
            return clicks(d, 6, 900, 4000, size=1.3)
    return make


def deepcrawler_attack(kind):
    def make(d, i):
        n = int(d * SR)
        y = at(n, hiss(min(d, 0.4), 2000, 9000), 0, 0.6) + at(n, whoosh(d, 400, 2200, 0.55, 0.8), 0, 0.8)
        if kind in ('Flurry', 'Lash'):
            y += at(n, clicks(d, 20, 1500, 6000), 0, 0.6)
        if kind in ('Climb', 'Descend', 'Curl'):
            y = at(n, clicks(d, 40, 1000, 5000), 0, 1.0) + at(n, rock_fall(d, 5, 0.3), 0, 0.3)
        return y
    return make


def mimic(tag):
    v = dict(size=1.3, jitter=0.1, shimmer=0.35, sub=0.5, breath=0.8, rasp=0.5, flutter=0.4)

    def wet(d):
        return sum(at(int(d * SR), bandnoise(int(0.05 * SR), 300, 2000) * np.hanning(int(0.05 * SR)), r(0, d * 0.8), r(0.2, 0.6)) for _ in range(6))

    def make(d, i):
        n = int(d * SR)
        if tag in ('Alert', 'Reveal'):
            return at(n, wood_creak(min(d, 0.6), 0.9), 0, 0.7) + at(n, vocal(d * 0.7, [(0, 90), (0.4, 140), (1, 80)], [(0, 'o'), (0.4, 'a'), (1, 'o')],
                                                                                  [(0, 0), (0.2, 1), (1, 0)], **v), d * 0.25, 1.0)
        if tag == 'Settle':
            return at(n, wood_creak(d * 0.7, 0.9), 0, 0.7) + at(n, lowpass(noise(int(0.3 * SR)), 300) * env(clock(0.3), 0.002, 0.04), d * 0.7, 1.0)
        if tag == 'Hurt':
            return at(n, vocal(d, [(0, 160), (0.2, 190), (1, 110)], [(0, 'a'), (1, '@')], [(0, 0), (0.1, 1), (1, 0)], **v), 0, 1.0) + at(n, wood_creak(d, 0.8), 0, 0.4)
        if tag == 'Death':
            return at(n, vocal(d * 0.8, [(0, 140), (1, 60)], [(0, 'a'), (1, 'u')], [(0, 0), (0.1, 1), (1, 0)], **v), 0, 1.0) + at(n, wood_creak(d, 1.1), d * 0.3, 0.6) + at(n, wet(d), 0, 0.4)
        if tag == 'Idle':
            return at(n, wood_creak(d * 0.6, 1.0), 0, 0.5) + at(n, wet(d), 0, 0.3)
        if tag == 'Stun':
            return at(n, vocal(d, [(0, 100), (1, 80)], [(0, 'u'), (1, 'o')], [(0, 0), (0.2, 0.8), (1, 0)], **v), 0, 1.0)
        if tag == 'Step':
            return at(n, lowpass(noise(n), 400) * env(clock(d), 0.002, 0.03), 0, 1.0) + at(n, wood_creak(min(d, 0.25), 0.8), 0, 0.4)
    return make


def mimic_attack(kind):
    def make(d, i):
        n = int(d * SR)
        lid = fftconv(exciter(400, width=0.002, hp=500), modal(int(0.3 * SR), plate_modes(r(180, 240), 40, ring=0.1)))
        y = at(n, whoosh(d, 250, 1400, 0.5, 1.0), 0, 0.6)
        if kind == 'Chomp':
            y += at(n, lid, d * 0.5, 1.0) + at(n, hounds.snap(int(0.1 * SR), 0), d * 0.5, 0.6)
        if kind == 'Crash':
            y += at(n, lid, d * 0.55, 1.0) + at(n, lowpass(noise(int(0.3 * SR)), 150) * env(clock(0.3), 0.003, 0.08), d * 0.55, 1.0)
        if kind == 'Gulp':
            y = at(n, vocal(d, [(0, 70), (1, 55)], [(0, 'o'), (1, 'u')], [(0, 0), (0.3, 1), (1, 0)], size=1.4, breath=1.2, jitter=0.1), 0, 1.0)
            y += sum(at(n, world_bubble(r(200, 500)), r(0.1, d * 0.8), 0.4) for _ in range(5))
        if kind == 'Lash':
            y += at(n, hiss(min(d, 0.3), 800, 4000), d * 0.3, 0.5)
        return y
    return make


def world_bubble(f0):
    t = clock(0.12)
    return np.sin(2 * np.pi * np.cumsum(f0 * (1 + 3 * t)) / SR) * env(t, 0.001, 0.03)


# ---------------------------------------------------------------- constructs

def construct(tag, size=1.0):
    def make(d, i):
        n = int(d * SR)
        if tag in ('Alert', 'Wake', 'Stir', 'Assembly'):
            return at(n, metal_groan(d, size), 0, 1.0) + at(n, rock_fall(d, 12, 0.5 * size), d * 0.2, 0.4)
        if tag in ('Idle', 'BreachIdle'):
            return at(n, metal_groan(d, size * 1.3), 0, 0.5) + at(n, fire_roar(d, size), 0, 0.3 if size > 1 else 0.0)
        if tag == 'Hurt':
            return at(n, iron_hit(d, size, 0.3), 0, 1.0) + at(n, metal_groan(d, size), 0.05, 0.5)
        if tag == 'Stun':
            return at(n, ratchet(d * 0.6, 10, size), 0, 0.7) + at(n, metal_groan(d, size), 0.1, 0.6)
        if tag == 'Death':
            return at(n, metal_groan(d * 0.7, size * 1.2), 0, 0.8) + at(n, rock_fall(d * 0.8, 50, size), d * 0.25, 1.0) + at(n, iron_hit(d * 0.6, size, 0.5), d * 0.3, 0.7)
        if tag in ('Step', 'Advance'):
            return heavy_step(d, i, size, 'iron')
        if tag == 'Vent':
            return at(n, steam(d, 0.0, d * 0.5), 0, 1.0) + at(n, metal_groan(d * 0.5, size), 0, 0.3)
        if tag in ('PlateBreak', 'Armor'):
            return at(n, iron_hit(d, size * 0.8, 0.35), 0, 1.0) + at(n, rock_fall(d * 0.6, 10, 0.5), 0.02, 0.4)
    return make


def construct_attack(kind, size=1.0):
    def make(d, i):
        n = int(d * SR)
        hit_at = min(d * 0.55, max(0.15, d - 0.5))
        y = at(n, metal_groan(min(d, 0.8), size), 0, 0.4) + at(n, whoosh(min(d, hit_at + 0.25), 120, 700, hit_at / min(d, hit_at + 0.25), 2.2), 0, 0.8)
        if kind in ('Slam', 'Hammerfall', 'Hammer', 'Charge', 'Breach', 'Faultline', 'Ruin'):
            y += at(n, rock_hit(0.7, 1.8 * size), hit_at, 1.0) + at(n, iron_hit(min(1.0, d), size, 0.4), hit_at, 0.6)
            y += at(n, rock_fall(d - hit_at, 25, size * 0.7), hit_at, 0.6)
        if kind in ('Bulwark',):
            y = at(n, iron_hit(d, size, 0.5), 0.05, 1.0)
        if kind in ('Barrage', 'Discharge', 'Eruption', 'Overdrive', 'LastFurnace'):
            y += at(n, fire_roar(d, size), 0, 0.8) + at(n, steam(d, 0.1, d * 0.4), 0, 0.5)
            for _ in range(5 if kind == 'Barrage' else 2):
                y += at(n, rock_hit(0.5, 1.2), r(hit_at * 0.8, d * 0.9), 0.6)
        return y
    return make


# ---------------------------------------------------------------- the mine and Kista

def add(*xs):
    n = max(len(x) for x in xs)
    return sum(np.pad(x, (0, n - len(x))) for x in xs)


MINE = {
    'PickStrike': lambda d, i: rock_hit(d, 0.7, 1.4) + 0.4 * fftconv(exciter(300, width=0.0006, hp=2000), modal(int(d * SR), plate_modes(r(900, 1300), 20, ring=0.15)))[:int(d * SR)],
    'OreCrack': lambda d, i: add(rock_hit(min(d, 0.4), 0.8, 1.3), rock_fall(d, 10, 0.4)),
    'Collapse': lambda d, i: rock_fall(d, 120, 1.2) + lowpass(noise(int(d * SR)), 70) * np.interp(clock(d), [0, d * 0.1, d], [0, 1, 0]) * 1.5,
    'CartBump': lambda d, i: iron_hit(d, 0.7, 0.2) + rock_fall(d, 8, 0.4),
    'CartLoad': lambda d, i: rock_fall(d, 45, 0.6, spread=1.0) + 0.3 * iron_hit(d, 0.7, 0.3),
    'Groan': lambda d, i: wood_creak(d, 1.6),
    'Lever': lambda d, i: add(ratchet(d * 0.6, 6, 1.0), at(int(d * SR), iron_hit(0.4, 0.6, 0.15), d * 0.6, 0.6)),
    'LiftWinch': lambda d, i: ratchet(d, int(d * 14), 0.9) + 0.4 * chain(d, int(d * 20)),
    'EngineStart': lambda d, i: fire_roar(d, 1.2) * np.interp(clock(d), [0, d], [0.2, 1]) + 0.5 * steam(d, d * 0.3, d) + 0.3 * metal_groan(d, 1.0),
}


# Magic, made from the same physical matter as the rest so it belongs to the world: no oscillator tones.
def choir(d, f0, vowel=((700, 180, 1.0), (1150, 200, 0.6), (2800, 300, 0.25)), voices=5):
    """A wordless chorus: breath shaped through vowel formants over a few detuned glottal pulses."""
    n = int(d * SR)
    t = clock(d)
    out = np.zeros(n)
    for v in range(voices):
        f = f0 * r(0.985, 1.015) * (1 + 0.006 * np.sin(2 * np.pi * r(4.5, 5.5) * t + r(0, 6)))
        ph = np.cumsum(f) / SR
        pulse = np.maximum(0, np.sin(2 * np.pi * ph)) ** 6   # a glottal train, rich in harmonics
        out += pulse
    out = out - out.mean()
    breath = noise(n) * 0.35
    return shape(out + breath, lambda ff, tt: formants(ff, vowel, 0.01))


def arise(d, i):
    """The Sovereign rises (also an echo summoned, and the Faith cast): stone grinding loose, air drawn up,
    a low chorus swelling, and the hall's bronze answering at the crest."""
    n = int(d * SR)
    t = clock(d)
    crest = d * 0.62
    grind = stick_slip(d * 0.7, (18, 40), plate_modes(r(90, 130), 40, ring=0.2, spread=(1, 14)), rough=0.6) * 0.5   # stone on stone
    rumble = lowpass(noise(n), 90) * np.interp(t, [0, crest, d], [0.3, 1.4, 0])
    rise = whoosh(d, 120, 2400, peak_at=crest / d, body=1.4)
    voice = choir(d, r(98, 110) * (1 + 0.04 * i)) * np.interp(t, [0, crest, d], [0, 1, 0.15]) * 0.5
    bloom = bell(d - crest, r(62, 70))
    return add(at(n, grind, 0, 0.8), rumble * 0.7, rise * 0.55, voice * 1.8, at(n, bloom, crest, 1.1))


def decree(d, i):
    """An unanswerable judgement (and the seal, and an order's blessing): a great bronze bell struck once
    against stone, the strike's iron edge, and the dust it shakes down."""
    n = int(d * SR)
    return add(bell(d, r(128, 142) * (1 + 0.03 * i)) * 1.1,
               rock_hit(min(d, 0.5), 1.6, 1.2) * 0.9,
               iron_hit(min(d, 0.8), 1.1, 0.4) * 0.35,
               at(n, rock_fall(d * 0.7, 14, 0.3), 0.12, 0.35))

KISTA = {
    'Portcullis': lambda d, i: add(chain(d, int(d * 35)), ratchet(d * 0.9, int(d * 10), 1.2) * 0.6, at(int(d * SR), iron_hit(min(d, 1.0), 1.4, 0.3), d - 0.6, 1.0)),
    'Toll': lambda d, i: bell(d, r(105, 118)),
    'Funeral': lambda d, i: bell(d, r(82, 90)) * np.interp(clock(d), [0, d], [1, 0.6]),
    'Draft': lambda d, i: shape(noise(int(d * SR)), lambda f, tt: formants(f, [(300 + 200 * np.sin(tt * 2), 500, 1)], 0.02)) * np.sin(np.pi * clock(d) / d),
    'Dust': lambda d, i: hiss(d, 4000, 12000) * np.exp(-clock(d) * 1.5) + 0.3 * rock_fall(d, 6, 0.25),
    'Fracture': lambda d, i: add(rock_hit(min(d, 0.5), 1.3, 1.5), at(int(d * SR), rock_fall(d * 0.8, 30, 0.6), 0.08, 0.8)),
    'SovereignStep': lambda d, i: heavy_step(d, i, 1.4, 'iron'),
    'SovereignPlate': lambda d, i: fftconv(exciter(400, width=0.0015, hp=1200), modal(int(d * SR), plate_modes(r(300, 380), 60, ring=0.35)))[:int(d * SR)],
    'SovereignLeap': lambda d, i: at(int(d * SR), whoosh(min(d, 0.6), 150, 900, 0.5, 2.0), 0, 0.8) + at(int(d * SR), heavy_step(min(0.6, d), i, 1.8, 'iron'), max(0, d - 0.7), 1.0),
}


if __name__ == '__main__':
    seed(79)
    ONLY = set(sys.argv[1:])
    if ONLY == {'magic'}:
        cue('Arise', arise)
        cue('Decree', decree)
        sys.exit(0)
    if not ONLY or 'creatures' in ONLY:
        for tag in ['Alert', 'Hurt', 'Death', 'Idle', 'Stun']:
            cue('Burrower' + tag, burrower(tag))
            cue('Crystalback' + tag, crystalback(tag))
        cue('BurrowerStep', lambda d, i: heavy_step(d, i, 0.8, 'stone'))
        for kk in 'Creep Dig Erupt Maul Rake Spring'.split():
            cue(kk, burrower_attack(kk))
        cue('CrystalbackStep', lambda d, i: heavy_step(d, i, 1.6, 'crystal'))
        cue('CrystalBreak', lambda d, i: sum(at(int(d * SR), crystal(d, r(1200, 2600), 2), r(0, 0.05), 1.0) for _ in range(3)) + rock_fall(d, 20, 0.4))
        for kk in 'Bristle Charge Graze Headbutt Quake Tailsweep'.split():
            cue(kk, crystalback_attack(kk))
        for tag in ['Alert', 'Hurt', 'Death', 'Idle', 'Stun', 'Step', 'Warn']:
            cue('Deepcrawler' + tag, deepcrawler(tag))
        for kk in 'BodySweep Climb Curl Descend Flurry'.split():
            cue(kk, deepcrawler_attack(kk))
        for tag in ['Alert', 'Hurt', 'Death', 'Idle', 'Stun', 'Step', 'Reveal', 'Settle']:
            cue('Mimic' + tag, mimic(tag))
        for kk in 'Chomp Crash Gulp'.split():
            cue(kk, mimic_attack(kk))
        # 'Lash' is shared by the Mimic's tongue and the Deepcrawler: a wet whip works for both.
        for folder in ('Mimic', 'Deepcrawler'):
            d = len(read(BANK / folder / 'Lash_0.wav')[0]) / read(BANK / folder / 'Lash_0.wav')[1]
            emit(folder, 'Lash', len(list((BANK / folder).glob('Lash_*.wav'))), lambda i, d=d: fit(mimic_attack('Lash')(d, i), d))
        for tag in ['Alert', 'Hurt', 'Death', 'Idle', 'Stun', 'Step', 'Wake', 'Vent', 'PlateBreak']:
            cue('Sentinel' + tag if tag not in ('Vent', 'PlateBreak') else tag, construct(tag, 1.0))
        cue('Advance', construct('Advance', 1.0))
        for kk in 'ArmSweep Bulwark Hammerfall Slam'.split():
            cue(kk, construct_attack(kk, 1.0))
        for tag in ['Alert', 'Hurt', 'Death', 'Idle', 'Stun', 'Step', 'Wake', 'Stir', 'Assembly', 'Armor', 'PlateBreak', 'BreachIdle', 'Advance']:
            cue('Colossus' + tag, construct(tag, 1.6))
        for kk in 'Barrage Breach Charge Discharge Eruption Faultline Hammer LastFurnace Overdrive Ruin Sweep'.split():
            cue('Colossus' + kk, construct_attack(kk, 1.6))
        cue('DebrisFall', lambda d, i: rock_fall(d, 40, 1.0))
        cue('FoundryRumble', lambda d, i: fire_roar(d, 1.6) + 0.4 * metal_groan(d, 2.0))
        cue('FurnaceWarning', lambda d, i: fire_roar(d, 1.2) * np.interp(clock(d), [0, d], [0.3, 1]) + steam(d, d * 0.2, d))
        cue('MoltenSplash', lambda d, i: steam(d, 0, d * 0.4) + rock_fall(d, 10, 0.4) + fire_roar(d) * env(clock(d), 0.005, d * 0.4))
    for kk, f in MINE.items():
        cue(kk, f)
    for kk, f in KISTA.items():
        cue(kk, f)
    print('hollowdeep written')
