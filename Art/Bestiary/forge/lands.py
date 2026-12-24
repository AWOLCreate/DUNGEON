# Does a blow touch somebody who stands still? The striking point, the way and the turn go as in the game (MonsterBrain, MonsterLively), the target
# is a man as thick as the game's own, at the distances the trial in Unity tries.
#   python3 forge/lands.py [hound ...]
import os, sys
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path[:0] = [os.path.join(HERE, '..', 'beasts'), HERE]
import numpy as np
from math import *
import travel
from jumps import ALL
SIZE = dict(hound=.37, scavenger=.285, brute=.86, skeleton=.30, knight=.40, spider=.5, broodmother=.775, bat=.28, mimic=.45, crystalback=.72, burrower=.42, sentinel=.7, deepcrawler=.45)
SCALE = dict(alpha=1.32, trickster=.92); LATE = dict(ancient=1.25); MAN = .3
def gap(p, q, at, scale=1.):
    # From the piece of the way the point went, to the man's middle line.
    best = 9.
    for t in np.linspace(0, 1, 7): a = p + (q - p) * t; best = min(best, float(np.linalg.norm(a - np.array([at[0], at[1], min(max(a[2], MAN), 1.55)]))))
    return best
def near(R, S, k, r, size, scale=1., side=0, aloft=0., fps=45, plain=True, late=1.):
    # -> how far from touching it stays (below nought: it lands). plain: the clip keeps time with the blow until it has struck.
    s = S[k]; a, q, e = s['time']; L, _, Ts, _ = R.clips[k]; T = Ts[:, R.names.index(s['socket'])] * scale + (0, 0, aloft); n = len(T) - 1; ad = s.get('advance', 0) * scale; W = R.paths.get(k); path = travel.told(R, k) if W is not None else None; go = lambda t: np.array([np.interp(t / travel.STEP, range(len(path)), [w[i] for w in path]) for i in range(3)]) * (scale, scale, 1)
    f = radians(120.96); at = np.array([side * r * sin(f), -r * cos(f)]) if s.get('flank') else np.array([0., -r]); pos = np.zeros(2); course = 0.; stride = 1.; dt = 1 / fps; lead = .43 * a; best = 9.; before = None
    if path is not None and not s.get('flank'):
        far = go(a + q)[1]
        if far > .2: stride = min(1.15, max(.25, (r - (s['reach'] * scale - ad)) / far))
    was = go(0.) if path is not None else None
    for i in range(1, int((a + q) * fps) + 2):
        t = i * dt
        if t > a + q: break
        if t < a and not s.get('flank'):          # it comes round after them until it strikes
            d = at - pos; want = atan2(d[0], -d[1]); most = radians(s.get('turn', 35)) * dt; course += min(max(want - course, -most), most)
        if path is not None: b = go(t); step = np.array([b[0] - was[0], -(b[1] - was[1]) * (stride if b[1] > was[1] else 1.)]); was = b
        elif t > a - lead: step = np.array([0., -ad * dt / (lead + q)])
        else: step = np.zeros(2)
        step = np.array([cos(course) * step[0] - sin(course) * step[1], sin(course) * step[0] + cos(course) * step[1]])
        new = pos + step
        if np.linalg.norm(new - at) < size * .96 + MAN + .01 and np.linalg.norm(new - at) < np.linalg.norm(pos - at): new = pos
        pos = new; turn = course + (radians(was[2]) if path is not None else 0.); G = np.array([[cos(turn), -sin(turn), 0], [sin(turn), cos(turn), 0], [0, 0, 1]]); u = t / (a + q + e * late) * L if not plain else t; x = min(max(u / L, 0), 1) * n; j = min(int(x), n - 1); p = G @ (T[j] * (1 - x + j) + T[j + 1] * (x - j)) + (*pos, 0)
        if t >= a: best = min(best, gap(before if before is not None else p, p, at) - s['radius'] * scale - MAN)
        before = p
    return best
def table(kind, R=None, m=None, plain=True):
    import whole
    if R is None: R, m = whole.body(kind)
    base = getattr(m, 'BASE', kind); sc = SCALE.get(kind, 1.); size = SIZE[base] * sc; out = {}
    for k, s in m.STRIKES.items():
        lo, hi = s.get('minimum', 0) * sc, s['reach'] * sc; sides = ((1, -1) if not s.get('side') else (s['side'],)) if s.get('flank') else (0,)
        for d in sides: out[k, d] = [(round(min(hi - (.2 if s.get('flank') else 0), min(max(lo + (hi - lo) * h, size + .7), hi)), 2), round(near(R, m.STRIKES, k, min(hi - (.2 if s.get('flank') else 0), min(max(lo + (hi - lo) * h, size + .7), hi)), size, sc, d, 1.45 if base == 'bat' else 0., plain=plain, late=LATE.get(kind, 1.)), 2)) for h in (.35, .6, .85)]
    return out
if __name__ == '__main__':
    for k in sys.argv[1:] or ALL:
        o = table(k); print(k + ':', '; '.join(f"{b}{'' if not d else ' left' if d > 0 else ' right'} " + ' '.join(f'{r}m {g:+.2f}' for r, g in v) for (b, d), v in o.items() if min(g for _, g in v) > 0) or 'every blow lands', '| only at some distances:', ', '.join(f"{b}{'' if not d else ' left' if d > 0 else ' right'}" for (b, d), v in o.items() if min(g for _, g in v) <= 0 < max(g for _, g in v)), flush=True)
        if k in LATE: o = table(k, plain=False); print('   with its clip drawn out over the longer rest (as the game did):', ', '.join(b for (b, d), v in o.items() if min(g for _, g in v) > 0))
