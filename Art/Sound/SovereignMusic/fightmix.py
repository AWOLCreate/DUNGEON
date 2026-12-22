"""Puts a written-down fight against the Last Sovereign together again and measures what can be heard in it.

SovereignTrials.Run -only mix (or -only film) writes Logs/Combat/King/mix.txt in the Unity project: every cue as it was played, where
each voice was and how loud in every frame, and the volume and place of every running part, the music with its dips among them. From that
and the WAV files the music and everything else are mixed again, apart, as loud as the game has them, and each warning and blow is
compared with whatever else sounds in the same moment, in 21 bands about as wide as the ear's.

usage: python -I fightmix.py <project> [-log file] [-hear out.wav]      -hear writes the whole of it as it is heard, with the hall's echo
What if (the same fight again with other numbers): -warn depth,down,hold,back and -blow depth,down,hold,back (dB and seconds; a hold of 'horn' lasts
as long as the horn, less the time it takes to come back), -cut the same for his lighter cuts, -with folder (other takes from there), -share 1,1,.9,.9,.9 (the stages' levels), -gain KingPlates=1.6,KingArmor=1.5
"""
import sys, os, glob, wave, numpy as np
SR = 48000
root = sys.argv[1]; hear = sys.argv[sys.argv.index('-hear') + 1] if '-hear' in sys.argv else None
log = sys.argv[sys.argv.index('-log') + 1] if '-log' in sys.argv else root + '/Logs/Combat/King/mix.txt'
opt = lambda n, d=None: sys.argv[sys.argv.index(n) + 1] if n in sys.argv else d
louder = {a.split('=')[0]: float(a.split('=')[1]) for a in opt('-gain', '').split(',') if a}
files = {os.path.basename(p)[:-4]: p for p in glob.glob(root + '/Assets/Resources/**/*.wav', recursive=True)}
if opt('-with'): files.update({os.path.basename(p)[:-4]: p for p in glob.glob(opt('-with') + '/**/*.wav', recursive=True)})
cache = {}
def clip(n, mono=True):
    if (n, mono) not in cache:
        w = wave.open(files[n]); d = w.getsampwidth(); b = w.readframes(w.getnframes())
        if d == 2: x = np.frombuffer(b, '<i2') / 32768
        else:
            r = np.frombuffer(b, 'u1').reshape(-1, d).astype(np.int64); x = sum(r[:, i] << (8 * i) for i in range(d)); x = np.where(x >= 1 << (8 * d - 1), x - (1 << (8 * d)), x) / (1 << (8 * d - 1))
        x = x.reshape(-1, w.getnchannels())
        # Unity brings every take up to full scale as it is imported (fightmix prints whether it did).
        x = x / max(1e-6, np.abs(x).max()) if raised else x
        cache[n, mono] = (x.mean(1) if mono else x, w.getframerate())
    return cache[n, mono]
def fall(d, near, far, tail):
    v = np.where(d <= near, 1, near / np.maximum(d, .01)); u = np.clip((d / far - tail) / (1 - tail), 0, 1); return v * (1 - u * u * (3 - 2 * u))
raised = False
stages, peaks = [], {}
for l in open(log):
    w = l.split()
    if not w: continue
    if w[0] == 'P': peaks[w[1]] = float(w[2])
    elif w[0] == 'S': stages.append((int(w[1]), {}, [], [], []))
    elif w[0] == 'K': stages[-1][4].append((float(w[1]), float(w[9]), int(w[8])))
    elif w[0] == 'E': stages[-1][1][int(w[1])] = (float(w[2]), w[3], w[4], float(w[5]), float(w[6]), w[7] == '1', w[8] if len(w) > 8 else '')
    elif w[0] == 'F': stages[-1][2].append((float(w[1]), [a.split('|') for a in w[2:]]))
    elif w[0] == 'V': stages[-1][3].append((float(w[1]), {int(a.split('|')[0]): [float(z) for z in a.split('|')[1:]] for a in w[2:]}))
up = [p / np.abs(clip(n)[0]).max() for n, p in peaks.items()]; cache.clear(); raised = np.median(up) > 1.05
print('takes as the game has them, against the files: x%.2f to x%.2f' % (min(up), max(up)))
edges = 100 * 2 ** (np.arange(22) * .3)   # 100 Hz to about 7.9 kHz
def bands(x):
    n = len(x); X = np.abs(np.fft.rfft(x * np.hanning(n))) ** 2 / n; f = np.fft.rfftfreq(n, 1 / SR)
    return np.array([X[(f >= a) & (f < b)].sum() for a, b in zip(edges[:-1], edges[1:])]) + 1e-12
db = lambda x: 10 * np.log10(x)
lev = lambda x: 20 * np.log10(np.sqrt(np.mean(x ** 2)) + 1e-9)
# The part of each sound that has to be told apart, from its loudest moment on (or, for the horns, all of it but its beginning).
horn = {'KingWarnShort': .95, 'KingWarnMid': 1.3, 'KingWarnLong': 1.75}
def dips(L, ev, what, asks):
    # As SovereignMusic.Dip has it: straight lines in dB, a new call starts the hold again.
    d, down, hold, back = what.split(','); d, down, back = float(d), float(down), float(back); m = L * 1000 // SR + 1; on = np.zeros(m, bool)
    for at, key, into, p in sorted((e[0], e[1], e[4], e[3]) for e in ev.values()):
        if key not in asks: continue
        a = at + asks[key]; h = horn[key] - into - back if hold == 'horn' else float(hold); on[int(a * 1000):int((a + max(.05, h)) * 1000)] = True
    y = np.zeros(m); v = 0.
    for i in range(m): v = min(d, v + d / down / 1000) if on[i] else max(0., v - d / back / 1000); y[i] = v
    return np.interp(np.arange(L) / SR, np.arange(m) / 1000, y)
def heardas(x):
    # Loudness as broadcast measures it, without the gate.
    f = np.fft.rfftfreq(len(x), 1 / SR); X = np.fft.rfft(x, axis=0); hp = f ** 2 / (f ** 2 + 60 ** 2); shelf = 1 + .585 * f ** 2 / (f ** 2 + 1700 ** 2); y = np.fft.irfft(X * (hp * shelf)[:, None], len(x), axis=0)
    return -.7 + 10 * np.log10((y ** 2).mean(0).sum() + 1e-12)
moment = {'KingWarnShort': (.12, .86), 'KingWarnMid': (.15, 1.2), 'KingWarnLong': (.15, 1.6), 'KingSwing': (.18, .24), 'KingCleave': (.28, .28), 'KingThrust': (.1, .2), 'KingStone': (0, .25), 'KingPlant': (0, .25), 'KingLand': (.04, .3),
          'KingShatter': (0, .5), 'KingSlab': (.08, .25), 'KingFall': (.12, .3), 'KingCrescent': (.05, .5), 'KingRing': (.1, .5), 'small swings': (.2, .2), 'KingRanks': (.6, .4), 'KingStep': (.01, .15), 'KingPlates': (0, .3), 'KingArmor': (0, .2), 'KingHurt': (.01, .2), 'KingBell': (0, .8), 'KingCrown': (1, 1.2)}
heardmix = []
print('stage | sound          | n  | clearest band dB (worst/median) | bands clear by 3 dB | .5-4 kHz against the music alone')
for n, ev, fr, vo, ks in stages:
    T = np.array([f[0] for f in fr]); L = int((T[-1] + 4) * SR); t = np.arange(L) / SR; end = int(T[-1] * SR)
    # One reading for each tick of the sound card's clock.
    keep = np.unique(T); first = len(T) - 1 - np.unique(T[::-1], return_index=True)[1]
    music = np.zeros((L, 2)); loops = np.zeros((L, 2))
    for k in range(len(fr[0][1])):
        names = np.array([fr[i][1][k][0] for i in first]); vol, pos, dist, pitch = (np.array([float(fr[i][1][k][j]) for i in first]) for j in (1, 2, 3, 4))
        for nm in set(names) - {'-'}:
            v = np.where(names == nm, vol, 0)
            if v.max() <= 0: continue
            x, sr = clip(nm, False); x = np.repeat(x, 2, 1) if x.shape[1] == 1 else x; on = names == nm
            e = np.interp(t, keep, v, right=0)
            if nm in ('KingFire', 'KingDrag'):
                # Its pitch moves: the place in the file is followed from frame to frame.
                p = np.cumsum(np.concatenate([[0], np.diff(keep) * pitch[:-1]])); at = np.interp(t, keep, p) * sr
                loops += x[at.astype(np.int64) % len(x)] * (e * fall(np.interp(t, keep, dist), 5, 44, .7))[:, None]
            else:
                live = np.where(on & (vol > 0) & (pos > 0))[0]
                # Each time it was started anew it has a place of its own.
                start = np.round((pos[live] / sr - keep[live]) / .06) if len(live) else []
                for s0 in np.unique(start):
                    idx = live[start == s0]
                    if len(idx) < 3: continue
                    off = np.median(pos[idx] / sr - keep[idx]); a, b = int(max(0, keep[idx[0]] - .03) * SR), int(min(keep[idx[-1]] + .03, T[-1] + 4) * SR); j = ((t[a:b] + off) * sr).astype(np.int64)
                    good = j >= 0; y = np.zeros((b - a, 2)); y[good] = x[j[good] % len(x)]; music[a:b] += y * e[a:b, None]
    where = {}
    for i, (q, d) in enumerate(vo):
        for id_, z in d.items(): where.setdefault(id_, []).append((q, *z))
    if opt('-warn') or opt('-blow') or opt('-share') or opt('-cut'):
        was = np.interp(t, [k[0] for k in ks], [k[1] for k in ks]); new = np.maximum(dips(L, ev, opt('-warn', '10,.05,.38,.25'), {k: 0 for k in horn}), dips(L, ev, opt('-blow', '6,.015,.12,.35'), {'KingStone': 0, 'KingPlant': 0, 'KingLand': 0, 'KingCleave': float(opt('-cleave', '.38'))}))
        if opt('-cut'): new = np.maximum(new, dips(L, {i: e for i, e in ev.items() if i in where and where[i][0][1] > .5}, opt('-cut'), {'KingSwing': .22, 'KingThrust': .12}))
        music *= (10 ** ((was - new) / 20))[:, None] * (float(opt('-share', '1,1,1,1,1').split(',')[n - 1]) if n else 1)
    rest = np.zeros((L, 2)); cues = []
    for id_, (at, key, nm, p, into, sp, act) in ev.items():
        if id_ not in where: continue
        z = np.array(where[id_]); x, sr = clip(nm); m = min(int((len(x) / sr - into) / p * SR), int((z[-1, 0] - at + .05) * SR), L - int(at * SR))
        if m < 200: continue
        q = np.arange(m) / SR + at; y = np.interp((np.arange(m) / SR * p + into) * sr, np.arange(len(x)), x)
        small = key == 'KingSwing' and z[0, 1] < .5; key = 'small swings' if small else key
        g = np.minimum(1, np.interp(q, z[:, 0], z[:, 1]) * louder.get(key, 1)) * (fall(np.interp(q, z[:, 0], z[:, 2]), 2.6, 24, .75) if sp else 1)
        c = np.interp(q, z[:, 0], z[:, 3]) if sp else np.zeros(m); a = (c + 1) * np.pi / 4; y = (y * g)[:, None] * np.stack([np.cos(a), np.sin(a)], 1) * 2 ** .5
        i = int(at * SR); cues.append((at, key, into, p, i, y)); rest[i:i + m] += y
    print('stage %d: music %.1f LUFS, fire and dragging point %.1f, everything he and the player do %.1f' % (n, heardas(music[:end]), heardas(loops[:end]), heardas(rest[:end])), {k: sum(c[1] == k for c in cues) for k in sorted({c[1] for c in cues})})
    for kind, (a0, span) in moment.items():
        R = []
        for at, key, into, p, i, y in cues:
            o0 = int(max(0, (a0 - into) / p) * SR); m = int(span / p * SR)
            if key != kind or i + o0 + m > end: continue
            a = y[o0:o0 + m].mean(1); a = np.pad(a, (0, m - len(a))); o = rest[i + o0:i + o0 + m].mean(1) - a; M, F = music[i + o0:i + o0 + m].mean(1), loops[i + o0:i + o0 + m].mean(1)
            # The moment is looked at in pieces of a tenth of a second, and the middle one counts: a long horn is heard if most of it is.
            size = int(.1 * SR); pieces = [slice(s, s + size) for s in range(0, max(1, m - size + 1), size)]
            r = np.array([db(bands(a[s]) / bands((M + F + o)[s])) for s in pieces]); mid = (edges[:-1] >= 480) & (edges[:-1] < 4000)
            alone = np.median([db(bands(a[s])[mid].sum() / bands(M[s])[mid].sum()) for s in pieces])
            R.append((np.median(r.max(1)), np.median((r > 3).sum(1)), alone, at))
        if R:
            R = np.array(R); md = np.median(R, 0)
            print('  %d   | %-14s | %2d | %5.1f / %5.1f | %4.1f | %5.1f   worst at %.1f s' % (n, kind, len(R), R[:, 0].min(), md[0], md[1], md[2], R[np.argmin(R[:, 0]), 3]), end='')
            # A film runs through all the stages in one go: the middle one of each stage by itself.
            if not n: g = np.array([ks[min(len(ks) - 1, np.searchsorted([k[0] for k in ks], a))][2] for a in R[:, 3]]); print('   | by stage', ' '.join('%d: %.1f' % (z, np.median(R[g == z, 0])) for z in np.unique(g)), end='')
            print()
    heardmix.append((n, end, music, loops, rest))
if hear:
    # The hall's echo (KistaWorld.Reflections, Throne): early 60 ms off, a tail of 1.88 s, darker as it dies.
    g = np.random.default_rng(4); m = int(2.2 * SR); q = np.arange(m) / SR; ir = g.standard_normal((m, 2)) * (10 ** (-3 * q / 1.88))[:, None]
    f = np.fft.rfftfreq(m, 1 / SR); dark = g.standard_normal((m, 2)) * (10 ** (-3 * q / (1.88 * .78)))[:, None]
    low = 1 / (1 + (f / 1800) ** 2); ir = np.fft.irfft(np.fft.rfft(ir, axis=0) * low[:, None] + np.fft.rfft(dark, axis=0) * (1 - low)[:, None] / (1 + (f / 5000) ** 2)[:, None], m, axis=0)
    ir /= np.sqrt((ir ** 2).sum(0)); ir *= 10 ** (-23.5 / 20); d = int(.038 * SR); ir = np.concatenate([np.zeros((d, 2)), ir]); e = int(.06 * SR)
    for k in range(9): i = e + int(g.uniform(0, .07) * SR); ir[i] += g.choice([-1, 1], 2) * 10 ** (-19 / 20) / 3
    out = []
    for n, end, music, loops, rest in heardmix:
        N = len(rest) + len(ir); wet = np.fft.irfft(np.fft.rfft(rest, N, axis=0) * np.fft.rfft(ir, N, axis=0), N, axis=0)[:len(rest)]
        out.append((music + loops + rest + wet)[:end] * .8)
    y = np.concatenate(out)
    # The limiter on the listener: nothing over -1 dBFS, a few thousandths of a second ahead.
    top = 10 ** (-1 / 20); p = np.abs(y).max(1); w = int(.004 * SR); p = np.max(np.stack([np.roll(p, -k * (w // 8)) for k in range(9)]), 0); need = np.minimum(1, top / np.maximum(p, 1e-6))
    block = 96; nb = len(need) // block + 1; need = np.pad(need, (0, nb * block - len(need)), constant_values=1).reshape(nb, block).min(1); s = np.ones(nb); r = 1.
    for i in range(nb): r = min(need[i], r + (1 - r) * .02); s[i] = r
    gain = np.minimum(np.interp(np.arange(len(y)), (np.arange(nb) + .5) * block, s), 1); y = np.clip(y * gain[:, None], -.98, .98)
    w = wave.open(hear, 'wb'); w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR); w.writeframes((y * 32767).astype('<i2').tobytes()); w.close(); print('heard: %s, %.1f s, limited %.1f%% of the time' % (hear, len(y) / SR, 100 * np.mean(s < .97)))
