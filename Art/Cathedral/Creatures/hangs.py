# TideSway.cs (Assets/Scripts) in plain numbers, for any creature here: what hangs from it on lines of bones Sway_<line>_<n>, tried on its own clips.
#   h = Hangs(B, guards, feels); h.step(posed, dt)      posed: .R, .p of every other bone; the swinging ones are filled in
import numpy as np
from math import *
TICK = 1 / 90
FEELS = [('Beard', 30, .9, 1, .7, 2., .018), ('Fore', 40, .5, 1, .6, 2., .018), ('Back', 40, .5, 1, .6, 2., .018), ('Lappet', 8, .6, 1, 1.8, 2., .01), ('Stole', 6, .4, 1, 1.8, 2., .018), ('Cord', 2, .2, 1.2, .6, -2.6, .021), ('Cross', 2, .5, 1.4, .5, -2.6, .014),
         ('Rag', 5, .05, 1.2, 2.3, .6, .016), ('Shroud', 6, .05, 1.2, 2.2, .6, .016), ('End', .9, .03, 1.1, 2.6, .8, .012), ('Hair', 26, .06, 1.1, 1.3, 2., .016),
         ('Hem', 9, 2.4, 1, 2.6, .5, .014), ('Weed', 3, .4, 1, 1.6, 2.4, .012), ('Chain', 1.5, .3, 1.5, .5, -4, .02), ('Lace', 5, 1.2, .25, 2.6, 1.2, .01), ('Thread', 4, .7, .20, 2.2, 1.2, .01)]
def toward(a, b):
    a, b = a / max(np.linalg.norm(a), 1e-9), b / max(np.linalg.norm(b), 1e-9); v = np.cross(a, b); c = a @ b
    if c < -.9999: return np.eye(3)
    K = np.array(((0, -v[2], v[1]), (v[2], 0, -v[0]), (-v[1], v[0], 0))); return np.eye(3) + K + K @ K / (1 + c)


# Lines that are one cloth between them (Rag0, Rag1 ...; HairA, HairB ...): how far two neighbours may part at the top and at the tip, times what they were; whether the last is the first's neighbour; and how it beats in the wind of its own going.
TIES = {'Rag': (1.06, 1.35, True, .40), 'Shroud': (1.05, 1.30, False, .42), 'Hair': (1.4, 2.2, False, .30), 'End': (0, 0, False, .45)}
STIFF = {'Rag': .74, 'Shroud': .74, 'End': .66, 'Hair': .62, 'Cord': .8}      # how sharply two links may fold on one another: the least there may be between the ends of both, of what it is when they lie straight
SHEETS = ('Rag', 'Shroud')      # of these, a bone also turns to where its neighbours are: it is one cloth, and does not twist strip by strip
def family(n): q = n.rstrip('0123456789x'); return (q, int(''.join(c for c in n[len(q):] if c.isdigit()) or 0)) if q != n else (n[:-1], ord(n[-1]) - 65) if n[-1].isupper() else (n, 0)


class Hangs:
    def __init__(s, B, guards, feels=FEELS, floor=None):
        # floor: the height of the ground, for what is long enough to lie on it.
        s.floor = floor; s.wind = np.zeros(3)
        s.B = B; s.g = [(B[f'Guard_{i}_a'][2], B[f'Guard_{i}_a'][0], B[f'Guard_{i}_b'][0], r) for i, r in enumerate(guards) if f'Guard_{i}_a' in B]; s.c = []; s.clock = 0.; s.fresh = True; s.worst = 0
        for n in dict.fromkeys(k[5:].rsplit('_', 1)[0] for k in B if k.startswith('Sway_')):
            names = [k for i in range(20) if (k := f'Sway_{n}_{i}') in B]; p = np.array([B[k][0] for k in names] + [B['SwayEnd_' + n][0]]); f = next((x for x in feels if n.startswith(x[0])), feels[0]); up = B[names[0]][2]; m = len(p); t = np.linspace(0, 1, m); s.c.append(dict(n=n, names=names, up=up, rest=p, off=p - B[up][0], L=np.linalg.norm(np.diff(p, axis=0), axis=1), f=f, at=p.copy(), was=p.copy(), hold=np.exp(np.log(f[1]) * (1 - t) + np.log(f[2]) * t), kin=family(n), room=np.array([[min(r + f[6], s.far(q, a, b) - .001) for _, a, b, r in s.g] for q in p]).reshape(m, len(s.g))))
        s.pairs = []; by = {}
        for i, c in enumerate(s.c): by.setdefault(c['kin'][0], {})[c['kin'][1]] = i
        for fam, m in by.items():
            t = TIES.get(fam)
            for c in m.values(): s.c[c]['beat'] = t[3] if t else 0.
            if not t or not t[0]: continue
            ks = sorted(m)
            for a, b in list(zip(ks, ks[1:])) + ([(ks[-1], ks[0])] if t[2] and len(ks) > 2 else []):
                A, B_ = s.c[m[a]], s.c[m[b]]; q = min(len(A['rest']), len(B_['rest'])); r = np.linalg.norm(A['rest'][:q] - B_['rest'][:q], axis=1); u = np.linspace(0, 1, q); s.pairs.append((m[a], m[b], q, r * (t[0] + (t[1] - t[0]) * u ** 2), r * .3))
                if fam in SHEETS: A['next'] = B_; B_['prev'] = A
        for c in s.c:
            if 'next' in c or 'prev' in c: c['across'] = s.across(c, 'rest')
    @staticmethod
    def across(c, key):
        # At every place of a line, from its neighbour on one side to its neighbour on the other.
        n = len(c[key]); at = lambda q, i: q[key][min(i, len(q[key]) - 1)]; a, b = c.get('prev', c), c.get('next', c); return np.array([at(b, i) - at(a, i) for i in range(n)])
    @staticmethod
    def far(p, a, b): d = b - a; t = np.clip((p - a) @ d / max(d @ d, 1e-9), 0, 1); return float(np.linalg.norm(p - a - d * t))
    def step(s, P, dt, water=-9.):
        n = max(1, int(round(dt / TICK))); caps = [(P.p[k] + P.R[k] @ (a - s.B[k][0]), P.p[k] + P.R[k] @ (b - s.B[k][0])) for k, a, b, _ in s.g]; roots = {c['up']: (P.R[c['up']], P.p[c['up']]) for c in s.c}; last, old = getattr(s, 'caps', caps), getattr(s, 'roots', roots); h = TICK; s.worst = 0
        for i in range(n):
            u = (i + 1) / n; s.clock += h; now = [(a0 + (a1 - a0) * u, b0 + (b1 - b0) * u) for (a0, b0), (a1, b1) in zip(last, caps)]
            for c in s.c:
                R, p0 = roots[c['up']]; p1 = old[c['up']][1]; root = p1 + (p0 - p1) * u; combed = root + c['off'] @ R.T; f = c['f']; at, was = c['at'], c['was']
                if s.fresh: at[:] = combed; was[:] = combed
                wet = np.clip((water - at[:, 2]) / .1, 0, 1)[:, None]; still = np.exp(-(f[4] * (1 - wet) + 5.5 * wet) * h); v = (at - was) * still + s.wind * h * (1 - still); pull = np.zeros_like(at); pull[:, 2] = (-9.8 * f[3] * (1 - wet) + f[5] * wet)[:, 0]; pull[:, 0] += .44 * np.sin(s.clock * 1.3 + at[:, 2] * 2.9) * (1 - wet[:, 0]); pull[:, 1] -= .44 * np.cos(s.clock * .9 - at[:, 0] * 4) * (1 - wet[:, 0]);                 go = (p0 - p1) / max(dt, 1e-6) - s.wind; sp = float(np.linalg.norm(go))
                if c['beat'] and sp > .5:
                    # A flag's own wave, running down it from where it is held, across the way it goes.
                    j_ = np.arange(len(at)); side = np.cross(go / sp, (0, 0, 1.)); side = side / max(np.linalg.norm(side), 1e-6); ph = s.clock * (5.5 + 1.6 * min(sp, 7)) - j_ * 1.25 + c['kin'][1] * 2.4; a_ = c['beat'] * min(sp, 7) ** 1.35 * (j_ / (len(at) - 1)) ** .7; pull = pull + (np.sin(ph) * a_)[:, None] * side + np.outer(np.cos(ph * .73 + 1) * a_ * .35, (0, 0, 1.))
                v += pull * h * h; was[:] = at; at += v; k = 1 - np.exp(-c['hold'][:, None] * (1 - .85 * wet) * h); k[1] = min(1, k[1, 0] * 3); at += (combed - at) * k; at[0] = combed[0]
                for _ in range(3):
                    for j in range(1, len(at)): d = at[j] - at[j - 1]; l = np.linalg.norm(d) + 1e-9; w = c['L'][j - 1] / l; w = 1 + (w - 1) * .8 if (j > 1 and l <= c['L'][j - 1] * 1.002) else w; at[j] = at[j - 1] + d * w
                    sf = STIFF.get(c['kin'][0], 0)
                    if sf and len(at) > 2:
                        for j in range(2, len(at)):
                            d = at[j] - at[j - 2]; l = np.linalg.norm(d) + 1e-9; lo = (c['L'][j - 1] + c['L'][j - 2]) * sf
                            if l < lo: at[j] += d * ((lo - l) / l * .6)
                    for g, (a, b) in enumerate(now):
                        d = b - a; t = np.clip((at - a) @ d / max(d @ d, 1e-9), 0, 1); o = at - a - t[:, None] * d; l = np.linalg.norm(o, axis=1); r = c['room'][:, g]; hit = (l < r) & (r > 0); hit[0] = False
                        if hit.any(): at[hit] += o[hit] / np.maximum(l[hit], 1e-6)[:, None] * (r[hit] - l[hit])[:, None]; was[hit] += (at[hit] - was[hit]) * .06
                    if s.floor is not None:
                        lie = at[:, 2] < s.floor + .012; lie[0] = False
                        if lie.any(): at[lie, 2] = s.floor + .012; was[lie] += (at[lie] + s.wind * h - was[lie]) * .10
            for a, b, q, most, least in s.pairs:
                A, B_ = s.c[a]['at'], s.c[b]['at']; d = B_[1:q] - A[1:q]; l = np.linalg.norm(d, axis=1) + 1e-9; w = np.where(l > most[1:], 1 - most[1:] / l, np.where(l < least[1:], 1 - least[1:] / l, 0))[:, None] * d * .5; A[1:q] += w; B_[1:q] -= w
            s.fresh = False
        s.caps, s.roots = caps, roots
        for c in s.c:
            R = P.R[c['up']]
            if 'across' in c:
                A = s.across(c, 'at'); A0 = c['across']; frame = lambda t, s_: (lambda t, n: np.stack([t, n, np.cross(t, n)], 1))(t / max(np.linalg.norm(t), 1e-9), (lambda q: q / max(np.linalg.norm(q), 1e-9))(np.cross(t, s_)))
                for i, k in enumerate(c['names']):
                    t, t0, a, a0 = c['at'][i + 1] - c['at'][i], c['rest'][i + 1] - c['rest'][i], A[i] + A[i + 1], A0[i] + A0[i + 1]; P.R[k] = frame(t, a) @ frame(t0, a0).T; P.p[k] = c['at'][i].copy()
                continue
            for i, k in enumerate(c['names']): R = toward(R @ (c['rest'][i + 1] - c['rest'][i]), c['at'][i + 1] - c['at'][i]) @ R; P.R[k] = R; P.p[k] = c['at'][i].copy()
        return P
