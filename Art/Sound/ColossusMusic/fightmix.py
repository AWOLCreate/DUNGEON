"""Puts a written-down fight together again and measures what can be heard over the music.

ColossusTrial.Run -only mix writes Logs/Combat/Colossus/mix.txt in the Unity project: every cue as it was played (clip, volume,
pitch, distance) and, each frame, the volume and place of every running loop, the music with its dips among them. From that and the
WAV files the music and everything else are mixed again, apart, exactly as loud as the game has them, and each warning and
blow is compared with whatever else sounds in the same moment, in 21 bands about as wide as the ear's.

usage: python -I fightmix.py <project> [fixed dip in dB for a "what if", or "log"]
"""
import sys, os, glob, wave, numpy as np
SR = 48000
root = sys.argv[1]; what = sys.argv[2] if len(sys.argv) > 2 else 'log'
files = {os.path.basename(p)[:-4]: p for p in glob.glob(root + '/Assets/Resources/**/*.wav', recursive=True)}
cache = {}
def clip(n):
    if n not in cache:
        w = wave.open(files[n]); d = w.getsampwidth(); b = w.readframes(w.getnframes())
        if d == 2: x = np.frombuffer(b, '<i2') / 32768
        else:
            r = np.frombuffer(b, 'u1').reshape(-1, d).astype(np.int64); x = sum(r[:, i] << (8 * i) for i in range(d)); x = np.where(x >= 1 << (8 * d - 1), x - (1 << (8 * d)), x) / (1 << (8 * d - 1))
        x = x.reshape(-1, w.getnchannels()).mean(1); cache[n] = (x, w.getframerate())
    return cache[n]
def fall(d, near, far, tail):
    v = np.where(d <= near, 1, near / np.maximum(d, .01)); u = np.clip((d / far - tail) / (1 - tail), 0, 1); return v * (1 - u * u * (3 - 2 * u))
stages, peaks = [], {}
for l in open(root + '/Logs/Combat/Colossus/mix.txt'):
    w = l.split()
    if not w: continue
    if w[0] == 'P': peaks[w[1]] = float(w[2])
    elif w[0] == 'S': stages.append((int(w[1]), [], []))
    elif w[0] == 'E': stages[-1][1].append((float(w[1]), w[2], w[3], float(w[4]), float(w[5]), float(w[6]), w[7] == '1', w[9]))
    elif w[0] == 'F': stages[-1][2].append((float(w[1]), [a.split('|') for a in w[2:]]))
# Does the import raise a take to full scale? Compare the clip in the game with the file.
up = {n: p / np.abs(clip(n)[0]).max() for n, p in peaks.items()}
raised = np.median(list(up.values())); print('import gain of cues: %.2f to %.2f' % (min(up.values()), max(up.values())))
gain = lambda n: min(1 / max(1e-6, np.abs(clip(n)[0]).max()), 99) if raised > 1.05 else 1.
edges = 100 * 2 ** (np.arange(22) * .3)   # 100 Hz to about 7.9 kHz
def bands(x):
    n = len(x); X = np.abs(np.fft.rfft(x * np.hanning(n))) ** 2 / n; f = np.fft.rfftfreq(n, 1 / SR)
    return np.array([X[(f >= a) & (f < b)].sum() for a, b in zip(edges[:-1], edges[1:])]) + 1e-12
def db(x): return 10 * np.log10(x)
print('stage | cue            | n  | clearest band dB (worst/median) | bands clear | 0.5-4 kHz dB (median) | the same with no dip | dip then')
for n, ev, fr in stages:
    T = np.array([f[0] for f in fr]); L = int((T[-1] + 1) * SR); t = np.arange(L) / SR
    music = np.zeros(L); loops = np.zeros(L); flat = np.zeros(L); keep, first = np.unique(T, return_index=True)
    first = len(T) - 1 - np.unique(T[::-1], return_index=True)[1]
    for k in range(len(fr[0][1])):
        names = np.array([fr[i][1][k][0] for i in first]); vol = np.array([float(fr[i][1][k][1]) for i in first]); pos = np.array([int(fr[i][1][k][2]) for i in first]); dist = np.array([float(fr[i][1][k][3]) for i in first])
        for nm in set(names) - {'-'}:
            v = np.where(names == nm, vol, 0)
            if v.max() <= 0: continue
            x, sr = clip(nm); i0 = int(np.argmax(v > 0)); start = pos[i0] / sr - keep[i0]
            y = x[((t + start) * sr).astype(np.int64) % len(x)] * gain(nm); e = np.interp(t, keep, v)
            if k < 5: loops += y * e * fall(np.interp(t, keep, dist), 5, 44, .7)
            else:
                music += y * e
                if 'Stage' in nm: flat += y * .55 * {'1': .52, '2': .56, '3': .76, '4': .92, '5': .94, '6': 1}[nm[5]]
    if what != 'log': music = flat * 10 ** (-float(what) / 20)
    cues = []
    rest = np.zeros(L)
    for at, key, nm, v, p, d, sp, act in ev:
        x, sr = clip(nm); m = int(len(x) / p * SR / sr); y = np.interp(np.arange(m) * p * sr / SR, np.arange(len(x)), x) * gain(nm) * v * (fall(d, 2.6, 24, .75) if sp else 1)
        i = int(at * SR); y = y[:L - i]; cues.append((at, key, i, y)); rest[i:i + len(y)] += y
    tot = np.sqrt(np.mean(music[:int(T[-1] * SR)] ** 2)); print('stage %d: music %.1f dB, engine and fire %.1f, all his cues %.1f' % (n, 20 * np.log10(tot + 1e-9), 20 * np.log10(np.sqrt(np.mean(loops ** 2)) + 1e-9), 20 * np.log10(np.sqrt(np.mean(rest ** 2)) + 1e-9)), {k: sum(c[1] == k for c in cues) for k in sorted({c[1] for c in cues})})
    for kind, span in (('ColossusWhine', .30), ('Warning', .30), ('ColossusSnap', .2), ('ColossusImpact', .25), ('ColossusSteam', .4), ('ColossusVent', .4), ('ColossusScrape', .4)):
        R = []
        for at, key, i, y in cues:
            if key != kind or at > T[-1] - .6: continue
            m = int(span * SR); a = y[:m]; a = np.pad(a, (0, m - len(a))); o = rest[i:i + m].copy(); o -= a
            M, F = music[i:i + m], flat[i:i + m]; r = db(bands(a) / bands(M + loops[i:i + m] + o)); r0 = db(bands(a) / bands(F + loops[i:i + m] + o)); mid = (edges[:-1] >= 480) & (edges[:-1] < 4000)
            alone = db(bands(a)[mid].sum() / bands(M)[mid].sum()); alone0 = db(bands(a)[mid].sum() / bands(F)[mid].sum())
            R.append((r.max(), (r > 3).sum(), alone, r0.max(), alone0, 10 * np.log10((F ** 2).mean() / ((M ** 2).mean() + 1e-12) + 1e-12)))
        if R:
            R = np.array(R); md = np.median(R, 0)
            print('  %d   | %-14s | %2d | %5.1f / %5.1f | %4.1f | %5.1f | %5.1f, %5.1f | %4.1f' % (n, kind, len(R), R[:, 0].min(), md[0], md[1], md[2], md[3], md[4], md[5]))
