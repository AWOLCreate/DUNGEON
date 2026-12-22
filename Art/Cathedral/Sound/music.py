# The Cathedral's two pieces of music and the air it stands in, from arithmetic alone.      python3 music.py [chapel] [bishop] [bed]
#   Chapel  under the crab: D with a flattened second, a tread with a limp in it, low strings, the crab's own bell, and somebody singing a long way down.
#   Bishop  under him: the same mode in six, like a sea getting up: strings that never stop, drums on the swell, four voices, a conch, his bell.
#   Cathedral_0  what the place sounds like when nothing is happening: water that knows its way round the pillars, drops from a high roof, stone.
# All of it is drawn on a circle (what rings past the end is laid over the beginning), so each repeats without a seam.
import sys, time
from sea import *
from cues import META, meta
HERE = os.path.dirname(os.path.abspath(__file__)); RES = os.path.abspath(os.path.join(HERE, '../../../Assets/Resources'))
hz = lambda n: 440 * 2 ** ((n - 69) / 12)
class Loop:
    def __init__(s, seconds): s.n = int(round(seconds * SR)); s.a = np.zeros((s.n, 2))
    def add(s, x, when, pan=0., gain=1.):
        i = (np.arange(len(x)) + int(when * SR)) % s.n; th = (pan + 1) * np.pi / 4; np.add.at(s.a[:, 0], i, x * gain * np.cos(th)); np.add.at(s.a[:, 1], i, x * gain * np.sin(th))
    def wide(s, L, R_, when, gain=1.): i = (np.arange(len(L)) + int(when * SR)) % s.n; np.add.at(s.a[:, 0], i, L * gain); np.add.at(s.a[:, 1], i, R_ * gain)
    def finish(s, path, rms, roof=3.6, wet=.45, dark=1500, top=5200, peak=.90):
        out = []
        for k in range(2):
            g = np.random.default_rng(31 + k); t = np.arange(s.n) / SR; ir = g.standard_normal(s.n) * np.exp(-6.9 * t / roof) * (1 - np.exp(-t * 55)); F = np.fft.rfftfreq(s.n, 1 / SR); G = np.fft.rfft(ir) / np.sqrt(1 + (F / dark) ** 4); e = np.fft.irfft(G, s.n); G /= np.sqrt((e ** 2).sum()); X = np.fft.rfft(s.a[:, k]); Y = (X + X * G * wet) / np.sqrt(1 + (F / top) ** 4); Y[F < 26] = 0; out.append(np.fft.irfft(Y, s.n))
        y = np.stack(out, 1); y *= rms / np.sqrt((y ** 2).mean()); m = np.abs(y); y = np.where(m > peak * .6, np.sign(y) * (peak * .6 + peak * .4 * np.tanh((m - peak * .6) / (peak * .4))), y); write(path, y); meta(path, True, 1, '.7'); X = np.abs(np.fft.rfft(y[:, 0])) ** 2; F = np.fft.rfftfreq(len(y), 1 / SR); print(os.path.basename(path), f'{len(y) / SR:.2f} s  rms {np.sqrt((y ** 2).mean()):.3f}  peak {np.abs(y).max():.2f}  seam {np.abs(y[0] - y[-1]).max():.4f}', *(f'>{f}: {10 * np.log10(X[F > f].sum() / X.sum()):.0f} dB' for f in (100, 400, 1500, 4000)))


# ---- Players ---------------------------------------------------------------------------------------------------------------------------
def drum(f=46., d=2.6, skin=1., hit=1.):
    # A great skin over a barrel: the note drops as it settles, two of the skin's own modes, the hand or the mallet.
    t = T(d); p = 2 * np.pi * np.cumsum(f * (1 + .55 * np.exp(-t / .035))) / SR; y = np.sin(p) * np.exp(-t / (d * .22)) + .42 * np.sin(1.594 * p + .4) * np.exp(-t / (d * .10)) + .22 * np.sin(2.136 * p + 1.1) * np.exp(-t / (d * .07)); y += lp(white(len(t)), 520) * np.exp(-t / .038) * 2.6 * skin + bp(white(len(t)), 1700, 1.5) * np.exp(-t / .010) * .8 * hit; y *= np.minimum(1, t / .0012); y[-3000:] *= np.linspace(1, 0, 3000); return np.tanh(y * 1.15) * .8
def strings(f, d, players=5, dark=900., attack=.35, release=.5, press=1.):
    # Low strings: several players a hair apart, bow noise, and the body of the instrument.
    t = T(d); y = np.zeros(len(t))
    for _ in range(players):
        w = R(4.6, 5.6); q = f * 2 ** (R(-7, 7) / 1200) * (1 + .0032 * np.sin(2 * np.pi * w * t + R(0, 6)) * np.clip(t / .8, 0, 1)); ph = np.cumsum(q) / SR + R(0, 1); saw = 2 * (ph % 1) - 1; y += saw + hp(white(len(t)), 900) * .05 * press
    y = lp(y / players, dark, 2); y = y + bp(y, 250, 3) * .5 + bp(y, 440, 4) * .4 + bp(y, 700, 5) * .25; return y * bow(t, 0, attack, max(attack, d - release), d) * .5
def stroke(f, d=.34, players=4, dark=1300.): t = T(d); y = strings(f, d, players, dark, .015, .1, 2.); return y * (np.exp(-t / (d * .42)) * .9 + .1)
def conch(notes, d, dark=700.):
    # A shell blown like a horn: it scoops up to the note, and the brighter it is the harder it is blown.
    t = T(d); f = line(t, *notes) * (1 - .10 * np.exp(-t / .09)) * (1 + .004 * np.sin(2 * np.pi * 4.7 * t) * np.clip(t - .5, 0, 1)); e = bow(t, 0, .22, d * .72, d); x = buzz(f, t, .8, .01, 4000); y = lp(x, dark) * (1 - e) + lp(x, dark * 2.6) * e; return (y * .25 + shaped(t, f * 3, .4) * .16) * e
def surf(d, crest=.55, low=170, high=1100): t = T(d); e = bow(t, 0, d * crest, d * (crest + .04), d) ** 1.5; return shaped(t, low + (high - low) * e, .9) * e + hp(white(len(t)), 2400) * .03 * e ** 2
def drone(l, notes, gain, cut=300., cycles=(3, 5, 7), pan=.3):
    # Notes that go once, exactly, round the circle; each breathing at its own pace.
    n = l.n; t = np.arange(n) / SR; T_ = n / SR
    for j, m in enumerate(notes):
        for side in (0, 1):
            y = np.zeros(n)
            for _ in range(3):
                f = round(hz(m) * 2 ** (R(-6, 6) / 1200) * T_) / T_; ph = R(0, 6.28)
                for h in range(1, 18):
                    if h * f < 1500: y += np.sin(2 * np.pi * f * h * t + ph * h) / h ** 1.1 / np.sqrt(1 + (h * f / cut) ** 4)
            sw = .6 + .4 * np.cos(2 * np.pi * cycles[j % len(cycles)] * t / T_ + j * 1.7); l.a[:, side] += y * sw * gain / 3 / (1 + .35 * j) * (1 + (pan if side == j % 2 else -pan))


def chapel():
    # Twelve bars of four at sixty: it walks, and it is not in a hurry.
    seed(2201); beat = 1.; bars = 12; l = Loop(bars * 4 * beat); drone(l, (26, 33, 38), .20, 260)
    for b in range(bars):
        at0 = b * 4 * beat
        for q, f, g in ((0, 43, 1.05), (1.62, 55, .42), (2, 47, .74), (3.70, 58, .30)): l.add(drum(f, 2.6 if f < 50 else 1.4, 1, .6), at0 + q * beat, {43: 0, 55: -.4, 47: .15, 58: .4}[f], g)
        if b % 4 == 3:
            for k in range(5): l.add(drum(60 - 3 * k, 1., 1.1, .8), at0 + (2.5 + k * .3) * beat, -.6 + .3 * k, .20 + .07 * k)
    # The low strings: down a step, up a step, and never home for long. D E-flat D C, D F E-flat D, A B-flat A G.
    for i, (m, k) in enumerate(((38, 4), (39, 4), (38, 4), (36, 4), (38, 4), (41, 4), (39, 6), (38, 2), (33, 4), (34, 4), (33, 4), (37, 4))):
        w = sum(x for _, x in ((38, 4), (39, 4), (38, 4), (36, 4), (38, 4), (41, 4), (39, 6), (38, 2), (33, 4), (34, 4), (33, 4), (37, 4))[:i]); l.add(strings(hz(m), k * beat + .9, 5, 620, .7, .9), w * beat, -.25, .48); l.add(strings(hz(m - 12), k * beat + .9, 3, 380, .8, .9), w * beat, .2, .44)
    # A bowed fifth above it, thin as a thread, that comes and goes.
    for s, m, k in ((16, 57, 7), (24, 58, 5), (30, 57, 5), (40, 56, 6)): l.add(strings(hz(m), k, 4, 1500, 2., 2.2, .6), s, .45, .19)
    # The crab's bell, F, once in six bars; and what answers it.
    for s, g in ((0, .50), (24, .42)): l.add(bell(9., 174.6, .15, 1.5, .35), s, .1, g)
    for s, f in ((14.62, 220.), (38.62, 207.65)): l.add(bell(6., f, .05, 1.1, .75), s, -.5, .16)
    # Somebody a long way down.
    for s, ch in ((16, (50, 57)), (20, (51, 58)), (24, (50, 57)), (28, (48, 55)), (32, (50, 57, 62)), (36, (51, 58, 63)), (40, (49, 57, 61)), (44, (50, 57, 62))): q = T(5.2); l.add(choir(5.2, ch, 'u', 4, .30, .005, to='o') * bow(q, 0, 1.8, 3.2, 5.2), s - .4, -.15 if s % 8 else .2, 1.7)
    for s in range(0, 48, 8): l.wide(surf(7.5, .5), surf(7.5, .5), s + 3.2, .16)
    for _ in range(26): l.add(bubble(R(900, 2600), R(.03, .07), R(.5, 1.5)), R(0, 48), R(-.9, .9), R(.02, .10))
    l.finish(RES + '/World/Cathedral/Sound/Chapel_0.wav', .125, 4.2, .55, 1300, 3600)

def bishop():
    # Twenty-four bars of six, seventy-six dotted crotchets to the minute; every second bar is a wave.
    seed(4402); e8 = 60 / 76 / 3; bar = 6 * e8; bars = 24; l = Loop(bars * bar); drone(l, (26, 38, 33), .15, 340, (12, 6, 8))
    # Two bars to a chord: D minor, D minor, B-flat, G minor, D minor, E-flat, C, A.
    H = ((38, 45, 50, 53, 57), (38, 45, 50, 53, 57), (34, 46, 50, 53, 58), (31, 43, 50, 55, 58), (38, 45, 50, 57, 62), (39, 46, 51, 55, 63), (36, 48, 52, 55, 64), (33, 45, 49, 52, 61), (38, 45, 53, 57, 62), (34, 46, 53, 58, 65), (39, 46, 51, 58, 63), (33, 45, 49, 57, 61))
    for b in range(bars):
        s = b * bar; ch = H[b // 2]; root = ch[0]; hot = b >= 8
        for q, f, g in ((0, 42, 1.1), (3, 47, .82), (5, 57, .40)) + (((2, 60, .32), (4, 54, .34)) if hot else ()): l.add(drum(f, 2.0 if f < 50 else 1.0, 1.1, 1.), s + q * e8, {42: 0, 47: .1, 57: -.5, 60: .55, 54: -.3}[f], g)
        if b % 4 == 3:
            for k in range(6): l.add(drum(66 - 4 * k, .9, 1.2, 1.2), s + (3 + k * .5) * e8, -.75 + .3 * k, .26 + .07 * k)
        # Strings that never stop: root, root, third, fifth, third, the step above.
        third = 3 if (ch[3] - root) % 12 in (3, 8, 10) or root in (38, 31) else 4; pat = (0, 0, third, 7, third, 1 if root in (38, 33) else 2)
        for q, i in enumerate(pat): m = root + 12 + i if root < 36 else root + i; l.add(stroke(hz(m), e8 * 1.25, 4, 1150 if q % 3 else 1700), s + q * e8, -.35, 1.15 if q % 3 == 0 else .80); l.add(stroke(hz(m - 12), e8 * 1.3, 3, 600), s + q * e8, .25, .95 if q % 3 == 0 else .55)
    for i, ch in enumerate(H):
        s = i * 2 * bar; d = 2 * bar + 1.0; q = T(d); full = i >= 4
        for j, m in enumerate(ch[1:] if full else ch[1:4]): l.add(choir(d, (m,), 'o', 5, .22, .0055, to='a') * bow(q, 0, .9 if not full else .35, d - 1.1, d), s - .15, (-.6, .5, -.2, .35)[j], (1.8, 1.5, 1.4, 1.3)[j] * (1. if full else .7))
        l.add(strings(hz(ch[2]), d, 5, 1300, .5, .9), s - .1, .4, .34); l.add(strings(hz(ch[3]), d, 5, 1500, .5, .9), s - .1, -.5, .28)
    # The conch: a fifth, up and held; then the flattened second falling home.
    for s, notes, d in ((0, ((0, hz(50)), (.62, hz(50)), (.70, hz(57)), (3.2, hz(57))), 3.2), (8 * bar, ((0, hz(50)), (.62, hz(50)), (.70, hz(57)), (2.2, hz(57)), (2.3, hz(58)), (3.4, hz(58))), 3.4), (16 * bar, ((0, hz(57)), (.8, hz(57)), (.9, hz(62)), (3.0, hz(62)), (3.1, hz(63)), (3.9, hz(62)), (4.6, hz(62))), 4.6)): l.add(conch(notes, d), s, .15, .80); l.add(conch(tuple((a, f / 2) for a, f in notes), d, 420), s + .02, -.2, .55)
    for s, g in ((0, .42), (8 * bar, .42), (16 * bar, .5), (20 * bar, .3)): l.add(bell(7., 146.8, .3, 1.2, .05), s, -.1, g)
    for b in range(0, bars, 2): l.wide(surf(2 * bar + .8, .62, 200, 1700), surf(2 * bar + .8, .62, 200, 1700), b * bar + 2 * bar - (2 * bar + .8) * .62, .24)
    l.finish(RES + '/World/Cathedral/Sound/Bishop_0.wav', .165, 3.4, .42, 1700, 5200)

def bed():
    # A minute of it. Nothing in it may ask to be noticed twice.
    seed(77); L_ = 60.; l = Loop(L_); n = l.n; t = np.arange(n) / SR; F = np.fft.rfftfreq(n, 1 / SR)
    def ring(f, w): return np.fft.irfft(np.fft.rfft(white(n)) * np.exp(-.5 * (np.log2(np.maximum(F, 1) / f) / w) ** 2), n)
    def slow(k, lo, hi): return lo + (hi - lo) * (.5 - .5 * np.cos(2 * np.pi * k * t / L_ + R(0, 6.28)))
    for side in (0, 1):
        for f, w, a, b, k in ((62, .5, .5, 1., 3), (150, .7, .3, .9, 7), (420, .8, .12, .5, 11), (900, .6, .02, .16, 17)): x = ring(f, w); l.a[:, side] += x / x.std() * slow(k, a, b) * .05
    for _ in range(34): d = R(1.6, 3.4); l.add(surf(d, R(.35, .6), R(160, 260), R(420, 800)), R(0, L_), R(-.9, .9), R(.05, .20))                                     # it laps
    for _ in range(46): l.add(at(bubble(R(750, 2300), R(.03, .08), R(.4, 1.5)), 0, 6000), R(0, L_), R(-1, 1), R(.02, .14))                                          # and drips
    for s in (9., 31., 50.): q = T(5.); l.add(grindstone(q, bow(q, 0, 1.6, 2.4, 5.), R(48, 60), 5), s, R(-.6, .6), .16)                                               # the roof takes the weight
    l.add(bell(12., 174.6, .0, 1.8, .9), 21., -.3, .07); l.add(bell(12., 130.8, .0, 1.8, .9), 44., .4, .06)                                                             # a current finds a bell
    l.finish(RES + '/Resonance/Beds/Cathedral_0.wav', .135, 5.0, .9, 1500, 4200)

if __name__ == '__main__':
    want = sys.argv[1:] or ['chapel', 'bishop', 'bed']
    for k in want: a = time.time(); globals()[k](); print(k, round(time.time() - a, 1), 's')
