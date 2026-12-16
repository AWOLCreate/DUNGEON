"""Cues built from the Sonniss #GameAudioGDC 2026 bundle (licence: Art/Sound/LICENSES.md).

The person downloaded the bundle to C:/Users/Titan/Documents/Sonniss-GDC2026 (outside the repository; the raw
recordings never enter it). This script cuts single events out of the long multi-take recordings, varies and
filters them, and writes the game's cues at the loudness of the cue each replaces (dsp.emit).

Run with Blender's Python:  python -I Art/Sound/sonniss.py [analyse]
"""
import struct
import sys
from pathlib import Path
import numpy as np

sys.path.insert(0, str(Path(__file__).parent))
from dsp import *  # noqa: F401,F403
from recorded import trim, pitch, fit, eq, mix

SRC = Path('C:/Users/Titan/Documents/Sonniss-GDC2026/x')


def load(rel):
    """A WAV of any PCM width and rate, as mono float at the bank's rate."""
    p = next(SRC.glob(rel)) if any(c in rel for c in '*?') else SRC / rel
    b = p.read_bytes()
    i, fmt, data = 12, None, None
    while i < len(b) - 8:
        cid = b[i:i + 4]; sz = struct.unpack('<I', b[i + 4:i + 8])[0]
        if cid == b'fmt ':
            fmt = struct.unpack('<HHIIHH', b[i + 8:i + 24])
        elif cid == b'data':
            data = b[i + 8:i + 8 + sz]
        i += 8 + sz + (sz & 1)
    tag, ch, sr, _, _, bits = fmt
    n = len(data) // (bits // 8)
    if bits == 24:
        a = np.frombuffer(data[:n * 3], np.uint8).reshape(-1, 3).astype(np.int32)
        x = (a[:, 0] | (a[:, 1] << 8) | (a[:, 2] << 16)); x = np.where(x >= 1 << 23, x - (1 << 24), x) / float(1 << 23)
    elif bits == 16:
        x = np.frombuffer(data[:n * 2], '<i2') / 32768.0
    elif tag == 3:
        x = np.frombuffer(data[:n * 4], '<f4').astype(float)
    else:
        x = np.frombuffer(data[:n * 4], '<i4') / float(1 << 31)
    x = x[:len(x) // ch * ch].reshape(-1, ch)[:, :min(ch, 2)].mean(1)
    if sr != SR:
        # Band-limit, then resample: the bank is 44.1 kHz and these are 96 or 192 kHz.
        X = np.fft.rfft(x); m = int(len(x) * SR / sr)
        x = np.fft.irfft(X[:m // 2 + 1], m) * m / len(x)
    return x


def events(x, floor_db=-32, gap=0.09, least=0.05):
    """Single events in a multi-take recording: (start, end) in samples, loud enough and apart by a gap."""
    hop = int(0.005 * SR)
    e = np.sqrt(np.convolve(x ** 2, np.ones(hop) / hop, 'same')[::hop] + 1e-12)
    on = 20 * np.log10(e / e.max()) > floor_db
    out, s, quiet = [], None, 0
    for j, v in enumerate(on):
        if v:
            if s is None: s = j
            quiet = 0
        elif s is not None:
            quiet += 1
            if quiet * 0.005 > gap:
                end = j - quiet
                if (end - s) * 0.005 >= least: out.append((s * hop, end * hop + int(0.04 * SR)))
                s, quiet = None, 0
    if s is not None: out.append((s * hop, len(x)))
    return out


def cut(x, ev, pre=0.004, tail=0.06):
    a, b = ev
    y = x[max(0, a - int(pre * SR)):min(len(x), b + int(tail * SR))].copy()
    f = min(int(0.03 * SR), len(y) // 4); y[-f:] *= np.linspace(1, 0, f)
    return y


def centroid(y):
    S = np.abs(np.fft.rfft(y)); f = np.fft.rfftfreq(len(y), 1 / SR)
    return float((S * f).sum() / (S.sum() + 1e-9))


def analyse(rel):
    x = load(rel)
    ev = events(x)
    print(f'== {rel[:90]}  {len(x)/SR:.1f}s  {len(ev)} events')
    for k, e in enumerate(ev[:40]):
        y = x[e[0]:e[1]]
        print(f'  {k:2d} at {e[0]/SR:7.2f}s  {(e[1]-e[0])/SR:5.2f}s  peak {20*np.log10(np.abs(y).max()+1e-9):6.1f}dB  centroid {centroid(y):6.0f}Hz')


if __name__ == '__main__' and sys.argv[1:2] == ['analyse']:
    for rel in sys.argv[2:]:
        analyse(rel)


def at_peak(y, before=0.03):
    """The impact of a swing-to-hit take: from just before its loudest moment."""
    i = int(np.argmax(np.abs(y)))
    return y[max(0, i - int(before * SR)):]


def before_peak(y, before=0.012):
    """The swing of a swing-to-hit take: everything up to just before the hit, faded out."""
    i = int(np.argmax(np.abs(y)))
    s = y[:max(int(0.08 * SR), i - int(before * SR))].copy()
    f = min(int(0.02 * SR), len(s) // 3); s[-f:] *= np.linspace(1, 0, f)
    return s


def piece(y, a, d):
    """d seconds of y from a seconds in, faded at both ends."""
    s = y[int(a * SR):int((a + d) * SR)].copy()
    f = min(int(0.015 * SR), len(s) // 4); s[:f] *= np.linspace(0, 1, f); s[-f:] *= np.linspace(1, 0, f)
    return s


def loudest(y, d):
    """The loudest d seconds of y."""
    w = int(d * SR)
    c = np.convolve(y ** 2, np.ones(w), 'valid')
    return piece(y, int(np.argmax(c)) / SR, d)


def takes(path, floor_db=-32):
    x = load(path)
    return [cut(x, e) for e in events(x, floor_db)]


def build():
    seed(97)
    # ---- Hounds: a real dog, lowered toward a wolf's size. ----
    barks = takes('344 Audio - Dog*/*Barks*')                       # four barks
    grunts = takes('344 Audio - Dog*/*Shuffle*', -30)               # grunts, huffs and a settle
    grunts = sorted(grunts, key=lambda y: -np.abs(y).max())[:4]
    growl = trim(load('Epic Stock Media - Halloween*/*Werewolf*'))  # one long menacing growl
    emit('Hound', 'HoundAlert', 3, lambda i: eq(pitch(barks[[2, 0, 1][i]], [0.84, 0.8, 0.88][i]), low=90))
    emit('Hound', 'HoundIdle', 3, lambda i: piece(pitch(growl, [1.0, 0.94, 1.06][i]), [0.4, 1.8, 3.2][i], 1.1))
    emit('Hound', 'HoundHurt', 3, lambda i: fit(pitch(barks[[3, 1, 0][i]], [1.32, 1.4, 1.26][i]), 0.26))
    emit('Hound', 'HoundStun', 3, lambda i: fit(pitch(grunts[i], [1.05, 0.95, 1.1][i]), 0.6))
    emit('Hound', 'HoundDeath', 3, lambda i: mix((0, pitch(barks[i], 1.2), 0.8), (0.18, pitch(grunts[(i + 1) % 4], 0.9), 1.0)))
    emit('Hound', 'Lunge', 3, lambda i: loudest(pitch(growl, [0.96, 1.04, 0.9][i]), 0.7))
    punches = takes('344 Audio - Cinematic Fight*/*Punch*')
    emit('Hound', 'Bite', 3, lambda i: mix((0, loudest(pitch(growl, [1.12, 1.2, 1.05][i]), 0.4), 1.0),
                                           (0.05, eq(punches[i], high=2500), 0.45)))

    # ---- Blades and blunt arms: recorded melee weapons. ----
    heavy = takes('David*/*SWING IMPACTS*')                         # 21 heavy swings that land with a thud
    scrape = trim(load('David*/*SWING SCRAPE*'))                    # a long blade swung with a metal scrape
    ring = trim(load('David*/*METAL SWING HIT*'))                   # a swing onto metal with a resonant tail
    cuts = sorted(takes('344 Audio - Historical*/*Sword Slide*'), key=lambda y: -np.abs(y).max())
    wood = sorted(takes('344 Audio - Historical*/*Spear*'), key=lambda y: -np.abs(y).max())
    emit('Contact', 'Slash', 3, lambda i: mix((0, fit(cuts[i], 0.48), 1.0), (0.004, eq(at_peak(heavy[i + 3]), high=1800), 0.35)))
    emit('Contact', 'Heavy', 3, lambda i: fit(at_peak(heavy[[10, 13, 2][i]]), 0.55))
    emit('Contact', 'Thud', 3, lambda i: fit(eq(pitch(at_peak(heavy[[15, 7, 8][i]]), 0.86), high=3000), 0.6))
    emit('Combat', 'ClashSteel', 3, lambda i: fit(pitch(ring, [1.0, 0.93, 1.08][i])[int(0.0 * SR):], 1.1))
    emit('Combat', 'ClashWood', 3, lambda i: fit(wood[i], 0.4))
    emit('Combat', 'ClashFist', 3, lambda i: fit(punches[i + 1], 0.32))
    emit('Arms', 'GreatswordSwing', 3, lambda i: fit(pitch(scrape, [0.92, 0.86, 0.98][i]), 0.6))
    emit('Arms', 'GreatswordHeavy', 3, lambda i: fit(pitch(scrape, [0.78, 0.74, 0.82][i]), 0.72))
    emit('Arms', 'DaggerSlash', 3, lambda i: fit(pitch(scrape, [1.5, 1.6, 1.42][i]), 0.24))
    emit('Arms', 'DaggerHeavy', 3, lambda i: fit(pitch(scrape, [1.25, 1.3, 1.2][i]), 0.34))
    emit('Arms', 'AxeSwing', 3, lambda i: fit(before_peak(heavy[[0, 4, 9][i]]), 0.45))
    emit('Arms', 'AxeHeavy', 3, lambda i: fit(pitch(before_peak(heavy[[1, 5, 11][i]]), 0.9), 0.55))
    emit('Arms', 'MaulSwing', 3, lambda i: fit(pitch(before_peak(heavy[[6, 12, 16][i]]), 0.85), 0.5))
    emit('Arms', 'MaulHeavy', 3, lambda i: fit(pitch(before_peak(heavy[[17, 18, 19][i]]), 0.78), 0.66))

    # ---- The brute: a designed orc and a monstrous pain and death. ----
    orc = trim(load('Epic Stock Media - Humanoid*/*Orc*'))
    pain = trim(load('Epic Stock Media - Humanoid*/*Sea Beast*'))
    death = trim(load('Epic Stock Media - Humanoid*/*Death Vocal*'))
    huff = trim(load('SoundBits - Vox B*/*Violent*'))
    emit('Brute', 'BruteAlert', 3, lambda i: loudest(pitch(orc, [0.86, 0.8, 0.92][i]), 0.9))
    emit('Brute', 'BruteHurt', 3, lambda i: piece(pitch(pain, [0.8, 0.76, 0.84][i]), [0.2, 1.4, 2.6][i], 0.42))
    emit('Brute', 'BruteDeath', 3, lambda i: fit(pitch(death, [0.78, 0.74, 0.82][i]), 1.6))
    emit('Brute', 'BruteIdle', 3, lambda i: fit(pitch(huff, [0.62, 0.58, 0.66][i]), 0.82))
    print('SONNISS written: Hound voices and attacks, landed hits, clashes, weapon swings, Brute voices')


def loop(x, d, at, blend=1.5):
    """d seconds of x from at, its end crossfaded into its start so it loops without a seam."""
    n, b = int(d * SR), int(blend * SR)
    y = x[int(at * SR):int(at * SR) + n + b].copy()
    ramp = np.linspace(0, 1, b)
    head = y[:b] * ramp + y[n:n + b] * (1 - ramp)
    return np.concatenate([head, y[b:n]])


def build2():
    seed(131)
    orc = trim(load('Epic Stock Media - Humanoid*/*Orc*'))
    pain = trim(load('Epic Stock Media - Humanoid*/*Sea Beast*'))
    death = trim(load('Epic Stock Media - Humanoid*/*Death Vocal*'))
    screech = trim(load('Epic Stock Media - Humanoid*/*Screeching*'))
    huff = trim(load('SoundBits - Vox B*/*Violent*'))
    # ---- Scavengers: small, quick humanoids: the same voices, higher and shorter. ----
    emit('Scavenger', 'ScavengerAlert', 3, lambda i: mix((0, fit(pitch(screech, [1.15, 1.25, 1.08][i]), 0.5), 0.7),
                                                         (0.08, loudest(pitch(orc, [1.35, 1.45, 1.3][i]), 0.5), 1.0)))
    emit('Scavenger', 'ScavengerIdle', 3, lambda i: fit(pitch(huff, [1.1, 1.2, 1.0][i]), 0.6))
    emit('Scavenger', 'ScavengerHurt', 3, lambda i: piece(pitch(pain, [1.3, 1.4, 1.25][i]), [0.3, 1.2, 2.2][i], 0.3))
    emit('Scavenger', 'ScavengerDeath', 3, lambda i: fit(pitch(death, [1.2, 1.28, 1.14][i]), 1.27))
    emit('Scavenger', 'ScavengerStun', 3, lambda i: fit(pitch(screech, [0.95, 1.0, 0.9][i]), 0.57))

    rex = trim(load('344 Audio - Dinosaurs Vol. 1/*T Rex*'))
    roar = takes('344 Audio - Dinosaurs Vol. 2/*Herbivore*')
    raptor = trim(load('344 Audio - Dinosaurs Vol. 1/*Raptor*'))
    hatch = takes('344 Audio - Dinosaurs Vol. 1/*Hatchling*', -40)
    gurgle = trim(load('SoundBits - Vox B*/*Aquatic*'))
    insect = trim(load('SoundBits - Vox B*/*Insectoid*'))
    ghost = trim(load('SoundBits - Vox B*/*Ethereal*'))
    # ---- Crystalback: a heavy quadruped: a great herbivore's roar and a deep reptile's rumble. ----
    emit('Crystalback', 'CrystalbackAlert', 3, lambda i: loudest(pitch(roar[1], [1.0, 0.94, 1.06][i]), 1.3))
    emit('Crystalback', 'CrystalbackIdle', 3, lambda i: piece(pitch(rex, [1.0, 0.92, 1.08][i]), [0.3, 1.9, 3.4][i], 1.2))
    emit('Crystalback', 'CrystalbackHurt', 3, lambda i: loudest(pitch(roar[0], [1.25, 1.32, 1.18][i]), 0.45))
    emit('Crystalback', 'CrystalbackDeath', 3, lambda i: fit(pitch(roar[0], [0.9, 0.86, 0.94][i]), 2.2))
    emit('Crystalback', 'CrystalbackStun', 3, lambda i: piece(pitch(rex, [1.15, 1.2, 1.1][i]), [1.0, 2.5, 4.0][i], 0.6))
    glass = trim(load('Epic Stock Media - Elemental*/*Glass*'))
    emit('Crystalback', 'CrystalBreak', 3, lambda i: fit(pitch(glass, [1.0, 0.9, 1.1][i]), 0.9))
    # ---- Burrower: a digger: a raptor's flare, a wet gurgle, a young reptile's cry. ----
    emit('Burrower', 'BurrowerAlert', 3, lambda i: fit(pitch(raptor, [0.8, 0.74, 0.86][i]), 1.0))
    emit('Burrower', 'BurrowerIdle', 3, lambda i: piece(pitch(gurgle, [0.7, 0.66, 0.75][i]), [0.2, 1.4, 2.6][i], 1.0))
    emit('Burrower', 'BurrowerHurt', 3, lambda i: fit(pitch(hatch[i % len(hatch)], [0.8, 0.75, 0.85][i]), 0.4))
    emit('Burrower', 'BurrowerDeath', 3, lambda i: fit(pitch(roar[0], [1.15, 1.1, 1.2][i]), 1.4))
    emit('Burrower', 'BurrowerStun', 3, lambda i: piece(pitch(gurgle, [0.85, 0.8, 0.9][i]), [0.5, 1.6, 2.4][i], 0.55))
    # ---- Deepcrawler: a long segmented crawler: insect trembles and a grim, hollow cry. ----
    emit('Deepcrawler', 'DeepcrawlerAlert', 3, lambda i: fit(pitch(insect, [0.85, 0.8, 0.9][i]), 1.2))
    emit('Deepcrawler', 'DeepcrawlerIdle', 3, lambda i: piece(pitch(insect, [0.7, 0.66, 0.75][i]), [0.2, 0.9, 1.6][i], 0.8))
    emit('Deepcrawler', 'DeepcrawlerHurt', 3, lambda i: piece(pitch(insect, [1.15, 1.2, 1.1][i]), [0.1, 0.6, 1.2][i], 0.35))
    emit('Deepcrawler', 'DeepcrawlerDeath', 3, lambda i: fit(pitch(ghost, [0.8, 0.76, 0.84][i]), 1.6))
    emit('Deepcrawler', 'DeepcrawlerStun', 3, lambda i: piece(pitch(insect, [1.0, 0.95, 1.05][i]), [0.4, 1.0, 1.5][i], 0.55))
    # ---- Sentinel: an armoured construct: a bowed metal moan, struck plates. ----
    bowed = trim(load('The Noisery*/*Bowed*'))
    clang = trim(load('The Noisery*/*Thud*'))
    emit('Sentinel', 'SentinelAlert', 3, lambda i: piece(pitch(bowed, [1.2, 1.1, 1.3][i]), [1.0, 4.0, 7.0][i], 1.2))
    emit('Sentinel', 'SentinelIdle', 3, lambda i: piece(pitch(bowed, [1.0, 0.94, 1.06][i]), [9.0, 11.0, 2.5][i], 1.1))
    emit('Sentinel', 'SentinelHurt', 3, lambda i: fit(pitch(clang, [1.4, 1.5, 1.3][i]), 0.5))
    emit('Sentinel', 'SentinelDeath', 3, lambda i: mix((0, fit(pitch(clang, 0.9 + 0.05 * i), 1.8), 1.0),
                                                       (0.1, piece(pitch(bowed, 0.8), 5.0 + i, 1.6), 0.6)))
    emit('Sentinel', 'SentinelStun', 3, lambda i: fit(pitch(clang, [1.2, 1.25, 1.15][i]), 0.6))

    # ---- The camp: a campfire crackles under its air (the bed keeps what it had). ----
    fire = load('Ivo Vicic - Campfire - Bonfire FX/24*')
    old, _ = read(BANK / 'Beds/Camp_0.wav')
    crackle = eq(loop(fire, len(old) / SR, 40.0), low=120)
    crackle = crackle / (np.abs(crackle).max() + 1e-9)
    emit('Beds', 'Camp', 1, lambda i: old / (np.abs(old).max() + 1e-9) + 0.4 * crackle, edges=False)
    print('SONNISS 2 written: Scavenger, Crystalback, Burrower, Deepcrawler, Sentinel voices; CrystalBreak; camp fire')


def hits(x, n, d, pre=0.02, apart=1.0):
    """The n loudest separate strikes in a long recording, d seconds each from just before the strike."""
    hop = int(0.01 * SR)
    e = np.sqrt(np.convolve(x ** 2, np.ones(hop) / hop, 'same')[::hop] + 1e-12)
    rise = np.maximum(np.diff(np.log(e + 1e-9), prepend=0), 0) * e   # loud and sudden
    order, picked = np.argsort(-rise), []
    for j in order:
        if all(abs(j - k) * 0.01 > apart for k in picked):
            picked.append(j)
        if len(picked) == n: break
    picked.sort(key=lambda j: -e[j:j + 20].max())
    return [piece(x, max(0, j * 0.01 - pre), d) for j in picked]


def build3():
    seed(173)
    wood = load('344 Audio - Haunting Ambiences Vol. 3/WOOD*')
    whacks = hits(wood, 8, 1.0)                       # heavy dark wooden blows (a vampire's prison door)
    metal = load('344 Audio - Haunting Ambiences Vol. 3/METL*')
    bangs = hits(metal, 10, 1.6)                      # metal bangs on doors
    growl = trim(load('Epic Stock Media - Halloween*/*Werewolf*'))
    eat = takes('344 Audio - Dinosaurs Vol. 2/*Eating*')
    eat = sorted(eat, key=lambda y: -np.abs(y).max())
    whip = trim(load('David*/*WHIP*'))
    roar = takes('344 Audio - Dinosaurs Vol. 2/*Herbivore*')
    gurgle = trim(load('SoundBits - Vox B*/*Aquatic*'))
    pain = trim(load('Epic Stock Media - Humanoid*/*Sea Beast*'))
    # ---- Mimic: a chest that is a mouth: heavy wood, a wet growl, meat. ----
    emit('Mimic', 'MimicAlert', 3, lambda i: mix((0, eq(whacks[i], high=4000), 0.8), (0.05, loudest(pitch(growl, [0.8, 0.76, 0.84][i]), 0.75), 1.0)))
    emit('Mimic', 'MimicReveal', 3, lambda i: mix((0, whacks[i + 3], 1.0), (0.12, loudest(pitch(growl, [0.72, 0.7, 0.78][i]), 0.85), 0.9)))
    emit('Mimic', 'MimicIdle', 3, lambda i: piece(pitch(growl, [0.62, 0.6, 0.66][i]), [0.5, 2.0, 3.5][i], 1.0))
    emit('Mimic', 'MimicHurt', 3, lambda i: mix((0, fit(whacks[i + 5], 0.3), 0.6), (0, piece(pitch(pain, 0.9), 0.3 + i, 0.3), 1.0)))
    emit('Mimic', 'MimicStun', 3, lambda i: piece(pitch(gurgle, [0.6, 0.56, 0.64][i]), [0.4, 1.4, 2.4][i], 0.7))
    emit('Mimic', 'MimicDeath', 3, lambda i: mix((0, fit(pitch(roar[0], 0.8 + 0.04 * i), 1.5), 1.0), (0.6, whacks[(i + 2) % 8], 0.8)))
    emit('Mimic', 'MimicSettle', 3, lambda i: mix((0, fit(whacks[(i + 4) % 8], 0.6), 0.7), (0.25, fit(pitch(whacks[(i + 1) % 8], 1.2), 0.9), 0.4)))
    emit('Mimic', 'MimicStep', 3, lambda i: fit(eq(pitch(whacks[i + 1], 1.3), high=2500), 0.22))
    emit('Mimic', 'Chomp', 3, lambda i: mix((0, fit(eat[i], 0.6), 1.0), (0, fit(whacks[i], 0.6), 0.7)))
    emit('Mimic', 'Gulp', 3, lambda i: fit(eat[i + 3], 0.9))
    emit('Mimic', 'Crash', 3, lambda i: mix((0, fit(whacks[i + 2], 0.9), 1.0), (0.03, fit(bangs[i], 0.9), 0.35)))
    emit('Mimic', 'Lash', 3, lambda i: fit(eq(pitch(whip, [0.7, 0.66, 0.74][i]), high=5000), 0.7))

    # ---- The Colossus: a walking foundry: struck iron, groaning metal, fire and thunder. ----
    bowed = trim(load('The Noisery*/*Bowed*'))
    clang = trim(load('The Noisery*/*Thud*'))
    grind = trim(load('The Noisery*/*Scrape*'))
    drag = trim(load('344 Audio - Extreme Winds Vol. 1/METL*'))
    thunder = trim(load('Jake Fielding*/THUN*'))
    rex = trim(load('344 Audio - Dinosaurs Vol. 1/*T Rex*'))
    flare = trim(load('Epic Stock Media - Elemental*/FIRE*'))
    splash = trim(load('344 Audio - Elemental Palette*/WATR*'))
    swoosh = trim(load('344 Audio - Elemental Palette*/METL*'))
    emit('Colossus', 'ColossusStep', 3, lambda i: fit(eq(pitch(clang, [0.7, 0.66, 0.74][i]), high=1500), 0.7))
    emit('Colossus', 'ColossusHurt', 3, lambda i: fit(bangs[i], 0.6))
    emit('Colossus', 'ColossusArmor', 3, lambda i: fit(bangs[i + 3], 1.4))
    emit('Colossus', 'ColossusPlateBreak', 3, lambda i: mix((0, fit(bangs[i + 6], 1.0), 1.0), (0, fit(pitch(swoosh, 0.8), 1.0), 0.4)))
    emit('Colossus', 'ColossusHammer', 3, lambda i: mix((0, fit(pitch(clang, 0.8 + 0.05 * i), 2.8), 1.0), (0, fit(bangs[i], 2.8), 0.7),
                                                         (0.05, fit(thunder, 2.8), 0.4)))
    emit('Colossus', 'ColossusAlert', 3, lambda i: mix((0, piece(pitch(bowed, 0.7 + 0.04 * i), 2 + 3 * i, 1.6), 0.8),
                                                        (0.05, loudest(pitch(rex, 0.7 + 0.03 * i), 1.5), 1.0)))
    emit('Colossus', 'ColossusIdle', 3, lambda i: piece(pitch(grind, [0.8, 0.76, 0.84][i]), [0.4, 2.0, 3.4][i], 2.0))
    emit('Colossus', 'ColossusStir', 3, lambda i: mix((0, piece(grind, 1 + i, 2.4), 1.0), (0.2, piece(pitch(bowed, 0.6), 6 + 2 * i, 2.2), 0.5)))
    emit('Colossus', 'ColossusStun', 3, lambda i: mix((0, fit(bangs[(i + 1) % 10], 1.4), 1.0), (0.2, piece(pitch(bowed, 0.9), 9 + i, 1.2), 0.5)))
    emit('Colossus', 'ColossusDeath', 3, lambda i: mix((0, piece(pitch(bowed, 0.55 + 0.03 * i), 3 + 2 * i, 4.0), 0.8), (0, fit(bangs[i + 2], 1.6), 1.0),
                                                        (0.8, piece(drag, 10 + 8 * i, 3.2), 0.7), (1.5, fit(thunder, 2.5), 0.6)))
    emit('Colossus', 'ColossusSweep', 3, lambda i: mix((0, fit(pitch(swoosh, [0.55, 0.5, 0.6][i]), 2.2), 1.0), (0.1, piece(grind, 2 + i, 2.0), 0.5)))
    emit('Colossus', 'ColossusCharge', 3, lambda i: mix((0, piece(drag, 5 + 9 * i, 3.4), 1.0), (0.3, loudest(pitch(rex, 0.65), 1.6), 0.7)))
    emit('Colossus', 'ColossusFaultline', 3, lambda i: mix((0, piece(drag, 20 + 7 * i, 3.0), 1.0), (0, fit(thunder, 3.0), 0.7)))
    emit('Colossus', 'ColossusEruption', 3, lambda i: mix((0, fit(pitch(flare, [0.6, 0.56, 0.64][i]), 3.6), 1.0), (0.1, fit(thunder, 3.4), 0.7)))
    emit('Colossus', 'DebrisFall', 3, lambda i: mix((0, fit(bangs[(i + 4) % 10], 1.6), 0.6), (0, fit(pitch(whacks[i], 0.8), 1.6), 0.8)))
    emit('Colossus', 'MoltenSplash', 3, lambda i: mix((0, fit(pitch(splash, [0.6, 0.56, 0.64][i]), 1.2), 1.0), (0, fit(pitch(flare, 0.9), 1.2), 0.6)))
    emit('Colossus', 'FoundryRumble', 3, lambda i: mix((0, fit(pitch(thunder, 0.8 + 0.05 * i), 6.0), 1.0), (0, piece(grind, 0.5, 5.5), 0.3)))

    # ---- Kista: the citadel's bell, a dragged gate, the sovereign's iron. ----
    bell = load('Ivo Vicic - Church Bells/04*')
    far = load('Ivo Vicic - Church Bells/25*')
    tolls = hits(bell, 3, 2.6, apart=3.0)
    emit('Kista', 'Toll', 3, lambda i: tolls[i])
    emit('Kista', 'Funeral', 3, lambda i: eq(hits(far, 3, 2.6, apart=3.0)[i], high=3000))
    emit('Kista', 'Portcullis', 3, lambda i: mix((0, piece(drag, 30 + 6 * i, 2.0), 1.0), (1.7, fit(bangs[i], 0.3), 0.5)))
    emit('Kista', 'SovereignStep', 3, lambda i: fit(eq(pitch(clang, [0.95, 1.0, 0.9][i]), high=2500), 0.45))
    emit('Kista', 'SovereignPlate', 3, lambda i: fit(bangs[(i + 7) % 10], 0.5))

    # ---- The mines: picks on rock, a lever, a winch, groaning props, a fall of rock. ----
    tap = trim(load('Epic Stock Media - HD Game*/METLImpt*'))
    latch = trim(load('Epic Stock Media - HD Lock*/MECHLtch*'))
    reel = takes('Epic Stock Media - HD Lock*/MECHMisc*')
    spring = trim(load('Epic Stock Media - HD Lock*/METLTonl*'))
    emit('Mine', 'PickStrike', 3, lambda i: mix((0, fit(pitch(tap, [0.8, 0.75, 0.86][i]), 0.5), 1.0), (0, fit(whacks[i], 0.5), 0.35)))
    emit('Mine', 'Lever', 3, lambda i: fit(pitch(latch, [0.7, 0.66, 0.75][i]), 0.6))
    emit('Mine', 'LiftWinch', 3, lambda i: fit(pitch(reel[1], [0.6, 0.56, 0.64][i]), 1.4))
    emit('Mine', 'Groan', 3, lambda i: piece(pitch(grind, [1.1, 1.0, 1.2][i]), [0.6, 2.2, 3.6][i], 1.6))
    emit('Mine', 'Collapse', 3, lambda i: mix((0, fit(pitch(thunder, 1.1), 2.6), 1.0), (0.1, fit(whacks[i], 1.0), 0.7), (0.5, fit(whacks[i + 3], 1.0), 0.5)))
    emit('Mine', 'CartBump', 3, lambda i: fit(pitch(bangs[i], 1.3), 0.7))
    emit('Mine', 'CartLoad', 3, lambda i: mix((0, fit(whacks[i + 4], 0.6), 0.7), (0.02, fit(pitch(spring, 0.7), 0.6), 0.6)))

    # ---- Bare hands and traps ----
    punches = takes('344 Audio - Cinematic Fight*/*Punch*')
    emit('Contact', 'Punch', 3, lambda i: fit(punches[i], 0.44))
    emit('Contact', 'Palm', 3, lambda i: fit(pitch(punches[i + 1], 1.2), 0.44))
    emit('Contact', 'Trap', 3, lambda i: mix((0, fit(pitch(latch, [0.9, 0.85, 0.95][i]), 0.44), 1.0), (0.01, fit(spring, 0.44), 0.6)))
    print('SONNISS 3 written: Mimic, Colossus, Kista bell/gate/sovereign, mine works, punches, traps')


if __name__ == '__main__' and sys.argv[1:2] == ['3']:
    build3()
elif __name__ == '__main__' and sys.argv[1:2] == ['2']:
    build2()
elif __name__ == '__main__' and not sys.argv[1:]:
    build()
