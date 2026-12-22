# What it was buried in: grave linen, wound tight where it was wound and hanging where it came undone. The loose pieces are laid out, torn, and let fall
# on the body (drape.py), so their folds are cloth's own; then each is hung on a lattice of bones that TideSway.cs swings and holds together as one cloth.
import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..'))
from drape import *
from broken import *
from flesh import curve


def torn(P, closed, slits, ends, holes=(), gap=.55):
    # A sheet of places (rows down, columns across) with what is missing left out. slits: (column, first row). ends: rows left, for every column. holes: (column, row, radii in columns and rows).
    R, C = P.shape[:2]; m, _ = grid(P, closed=closed); n = C if closed else C - 1; r = np.repeat(np.arange(R - 1), n) + .5; c = np.tile(np.arange(n), R - 1) + .5; keep = r < np.interp(c, np.arange(len(ends)) * C / len(ends) + C / len(ends) / 2, ends, period=C if closed else None)
    for q, r0 in slits: d = abs(c - q); d = np.minimum(d, C - d) if closed else d; keep &= ~((d < gap) & (r > r0))
    for hc, hr, ac, ar in holes: d = abs(c - hc); d = np.minimum(d, C - d) if closed else d; keep &= (d / ac) ** 2 + ((r - hr) / ar) ** 2 > 1
    f = m.f[keep]; k, l = connected_components(coo_matrix((np.ones(len(f) * 4), (np.repeat(np.arange(len(f)), 4), len(f) + f.ravel())), (len(f) + len(m.v),) * 2), False); l = l[:len(f)]; hung = np.isin(l, np.unique(l[r[keep] < 1])); return m, keep & np.isin(np.cumsum(keep) - 1, np.flatnonzero(hung))      # what no longer hangs from anything has long since fallen off him


class Piece:
    # One loose piece: its shape once it lay still, where every point of it was in the weave (across 0..1, down 0..1), and the lines of bones it hangs on.
    def __init__(s, name, P, lines, solid, held, closed=False, slits=(), ends=None, holes=(), links=5, seconds=2.4, top=.0, seed=1, thick=.009, skin=.006, bias=None, give=(0, 4e-7, 1.6e-6), **k):
        R, C = P.shape[:2]; s.name, s.closed = name, closed; m, keep = torn(P, closed, slits, ends if ends is not None else np.full(C, R), holes); u = np.unique(m.f[keep]); r = np.full(len(m.v), -1); r[u] = np.arange(len(u)); f = r[m.f[keep]]; row, col = u // C, u % C; x = fall(m.v[u], f, held(row, col), solid, seconds=seconds, seed=seed, thick=thick, skin=skin, give=give, **k); s.m = Mesh(x, f, *_corners(m, keep)); s.at = np.stack([(col + (0 if closed else 0)) / (C if closed else C - 1), row / (R - 1)], 1); s.R, s.C = R, C; s.slits = [(q / C, r0 / (R - 1)) for q, r0 in slits]; s.lines = lines; s.links = links; s.top = top; s.names = [f'{name}{i}' for i in range(lines)]
        # Down the middle of what lies between two tears, as far as the cloth goes there.
        mid = (np.arange(lines) + .5) / lines; e = []; s.run = []
        for c in mid:
            d = abs(s.at[:, 0] - c); d = np.minimum(d, 1 - d) if closed else d; k_ = d < .7 / lines; low = s.at[k_, 1].max() if k_.any() else .5; v = np.linspace(top, max(low - .01, top + .15), links + 1); q = []
            for w in v: g = np.exp(-((d / (.22 / lines)) ** 2) - ((s.at[:, 1] - w) / (.35 / links)) ** 2); q.append((x * g[:, None]).sum(0) / max(g.sum(), 1e-12))
            s.run.append((v, np.array(q)))
        s.mid = mid
    def hang(s, B, up):
        for n, (v, q) in zip(s.names, s.run): line(B, n, q, up if isinstance(up, str) else up(q[0]))
        return s
    def shares(s, above):
        # Which bones carry a point: two lines, unless a tear lies between, and two links of each. 'above': what carries it over the lines' beginning.
        at, tree = s.at, cKDTree(s.m.v); mid = s.mid; n = s.lines
        def go(p, B, ix):
            i = tree.query(p)[1]; a = at[i]; w = np.zeros((len(p), len(ix)), np.float32); c = a[:, 0] * n - .5; lo = np.floor(c).astype(int); g = c - lo; g = g * g * (3 - 2 * g)
            for sl, r0 in s.slits: b = sl * n - .5; cut_ = (np.floor(b).astype(int) % n == lo % n) & (a[:, 1] > r0 - .02); k = np.clip((a[:, 1] - r0 + .02) / .10, 0, 1); g = np.where(cut_, g * (1 - k) + k * (c - lo > b - np.floor(b)), g)
            for l, e in ((lo, 1 - g), (lo + 1, g)):
                l = l % n if s.closed else np.clip(l, 0, n - 1)
                for j in range(n):
                    k = (l == j) & (e > 0)
                    if not k.any(): continue
                    v = s.run[j][0]; t = np.clip((a[k, 1] - v[0]) / (v[-1] - v[0]) * s.links - .5, 0, s.links - 1); t0 = np.floor(t).astype(int); f = t - t0; b = np.array([ix[f'Sway_{s.names[j]}_{q}'] for q in range(s.links)]); r = np.flatnonzero(k); np.add.at(w, (r, b[t0]), e[k] * (1 - f)); np.add.at(w, (r, b[np.minimum(t0 + 1, s.links - 1)]), e[k] * f)
            h = np.clip((a[:, 1] - s.top) / .10 + .15, 0, 1)[:, None]; h = h * h * (3 - 2 * h); return w * h + above(p, B, ix) * (1 - h)
        return go
    def part(s, mat, above, thick=.0032, fray=.5, dense=.8, fine=0, name=None):
        # Its edges ravel: thread by thread a little further in than the tear went.
        m = s.m; at = s.at
        if fine: from human import spread; at = spread(at, m.f, None); m = finer(m, fine)
        n = m.n; e = np.concatenate([m.f[:, [i, (i + 1) % 4]] for i in range(4)]); key = np.sort(e, 1); _, inv, c = np.unique(key[:, 0].astype(np.int64) * len(m.v) + key[:, 1], return_inverse=True, return_counts=True); b = np.unique(e[c[inv] == 1]); b = b[at[b, 1] > .02] if not s.closed else b[at[b, 1] > .02]; d = cKDTree(m.v[b]).query(m.v)[0]; q = m.v.astype(np.float32); f = .0105 * fray * (.55 + 1.7 * np.clip(fbm(q + 2, 40., 5, .7), -.3, 1) + .7 * np.clip(fbm(q + 9, 150., 3, .6), -.3, 1)) - d; f = np.where(at[:, 1] < .03, -1, f); g = cut(m, f, thick, soft=True, least=10, n=n); return Part(name or s.name, g[0], g[1], mat, s.shares(above), dense=dense)
def _corners(m, keep): q, i = np.unique(m.ft[keep], return_inverse=True); return m.t[q], i.reshape(-1, 4)


def linen(S):
    # A coarse weave, some hundreds of years wet: grey where the sea bleached it, brown where he lay in it, black at the ends it drags along the floor.
    def go(t):
        x, y, P = t['x'] / S, t['y'] / S, (t['P'] / S).astype(np.float32); a, b, c = fbm(P + 11, 6., 6, .56), fbm(P + 3, 27., 5, .6), fbm(P + 31, 120., 4, .6); q = np.stack([x, y, 0 * x + t['seed'] * .37], 1).astype(np.float32); th, tw = fbm(q * np.array((450, 20, 1), np.float32), 1., 3, .6), fbm(q * np.array((20, 450, 1), np.float32) + 9, 1., 3, .6); w = .0031; px, py = x / w + .14 * th, y / w + .14 * tw; over = (np.floor(px) + np.floor(py)) % 2 == 0; u, v = np.sin(px * pi) ** 2, np.sin(py * pi) ** 2; ov = np.where(over, u ** .6 * (.55 + .45 * v), v ** .6 * (.55 + .45 * u)); slub = np.where(over, th, tw)
        low = np.clip(1.05 - 1.02 * P[:, 2] + .34 * a, 0, 1); lay = fbm(P * np.array((3.0, 3.0, .6), np.float32) + 50, 4.4, 5, .6)
        col = ramp(np.clip(.50 + .34 * a + .18 * b + .045 * slub + .10 * (ov - .5), 0, 1), (0., '3b3329'), (.4, '5f5546'), (.75, '85796a'), (1., 'a69a86')); col = mix(col, ramp(np.clip(.5 + .6 * b, 0, 1), (0., '1f130d'), (1., '4b2f20')), smooth(lay, .02, .30) * .66); col = mix(col, ramp(np.clip(.4 + .6 * b, 0, 1), (0., '080706'), (1., '221c17')), smooth(low, .30, .95) * .88); col = mix(col, srgb('2f3a2c')[None], smooth(fbm(P + 70, 9., 5, .6), .12, .36) * low * .45); col = mix(col, srgb('b5aa95')[None], smooth(.6 * c + .8 * b - .8 * low, .22, .60) * .26); col = col * (.62 + .38 * smooth(ov, .12, .62))[:, None]
        return dict(col=col, rough=np.clip(.86 - .34 * smooth(low, .3, .9) + .08 * b, .30, .97), H=.00062 * ov + .00020 * slub + .0008 * b * .4 + .0003 * c)
    return go
def rope_(t):
    # Three strands of hemp laid round one another, wet, furred.
    w, h = t['w'], t['h']; x, y = t['x'], t['y']; r = w / (2 * pi); a = x / r; tw = y / (r * 7.2) * 2 * pi; s = (a * 1. + tw) * 3 / (2 * pi); s = abs(np.mod(s, 1) - .5) * 2; f = fbm(np.stack([a * 2 + tw * 1.8, y * 60, 0 * y + t['seed']], 1).astype(np.float32), 3., 4, .65); b = fbm(t['P'].astype(np.float32), 22., 5, .6); return dict(col=mix(ramp(np.clip(.48 + .5 * f + .35 * b, 0, 1), (0., '1d160e'), (.6, '5d4d35'), (1., '8f7d5b')), srgb('0d0906')[None], smooth(s, .72, 1.) * .85), rough=np.clip(.72 + .1 * f - .2 * smooth(b, .1, .4), .3, .95), H=.0040 * np.sqrt(np.clip(1 - s ** 2, 0, 1)) + .0008 * f)


def round_him(V, z, a, y0=.0, dz=.014, pad=.006):
    # How far out he goes at a height, in every direction round: half widths for a ring that lies on him.
    k = abs(V[:, 2] - z) < dz; k &= abs(V[:, 0]) < .20; p = V[k]; an = np.arctan2(p[:, 0], -(p[:, 1] - y0)); r = np.hypot(p[:, 0], p[:, 1] - y0); return np.array([np.max(r[abs((an - x + pi) % (2 * pi) - pi) < .20], initial=.05) for x in a]) + pad
def dress(man, B, skin, shards, S_=1.):
    # skin: (points, normals) of what it lies on. Gives the parts, and puts the bones they swing on into B. shards: (x, z) where stone comes up through the cloth.
    S = Solid([skin], .011); V = skin[0]; F = []; r = np.random.default_rng(17); hz = B['Hips'][0][2]; hd = B['Head'][0]; sh = B['UpperArmL'][0]; cloth = linen(S_)
    # Round the hips and tied; it had been wound to the feet, and has torn into the lengths that hang. Long behind and on his right, little left before.
    C, R, n = 132, 58, 12; z = np.concatenate([np.linspace(1.012, .975, 5), np.linspace(.962, .14, R - 5)]); a = np.linspace(-pi, pi, C + 1)[:-1]; sk = Skirt([(1.012, .118, .092, .006, .000), (.975, .134, .112, .014, .002), (.94, .156, .130, .026, .004), (.80, .192, .164, .040, .004), (.55, .230, .208, .050, .002), (.14, .285, .270, .058, .0)], (11, 17, 26), 33, .35); P = sk.rings(z, C)[:, :-1]
    for i in range(5): q = round_him(V, z[i], a); q = np.array([np.mean(np.roll(q, j)) for j in range(1)]) if False else np.convolve(np.concatenate([q[-3:], q, q[:3]]), np.ones(7) / 7, 'valid') + .003 * np.cos(a * 23) + .003; k = i / 5; P[i, :, 0] = np.sin(a) * q * (1 - k * .2) + P[i, :, 0] * k * .2; P[i, :, 1] = -np.cos(a) * q * (1 - k * .2) + P[i, :, 1] * k * .2
    # From behind him round by his right, his front, his left, and back again.
    end = np.array([.18, .30, .14, .52, .34, .74, .62, .84, .80, .58, .26, .40]); rows = np.interp(-end, -z, np.arange(R)); ends = np.repeat(rows, 5) + r.uniform(-3.2, 3.2, 60) - np.tile(np.array((4.5, .8, 0, 1.4, 5.)), n); first = np.interp(-np.array([.66, .84, .58, .90, .78, .93, .90, .94, .92, .86, .70, .80]), -z, np.arange(R)); slits = [((i + 1) * C / n + r.uniform(-2.2, 2.2), first[i]) for i in range(n)]
    holes = [(r.uniform(0, C), r.uniform(14, 40), r.uniform(1.6, 3.4), r.uniform(1.2, 4.0)) for _ in range(15)]; F.append(Piece('Rag', P, n, S, lambda row, col: row < 4, True, slits, ends, holes, links=6, top=4 / (R - 1), seconds=2.6, seed=4, floor=.004, wind=(.8, .8, 0)).hang(B, 'Hips').part(cloth, near('Hips', 'Spine', sigma=.05)))
    # The cord it is tied with, twice round, knotted over his right hip; its ends hang to the knee.
    a2 = np.linspace(0, 4 * pi, 120) - .9; zz = .992 + .010 * np.linspace(-1, 1, 120) + .006 * np.sin(a2 * 1.5); q = np.array([round_him(V, zc, [x], pad=.0150)[0] for x, zc in zip((a2 + pi) % (2 * pi) - pi, zz)]); q = np.convolve(np.concatenate([[q[0]] * 4, q, [q[-1]] * 4]), np.ones(9) / 9, 'valid'); L = np.stack([np.sin(a2) * q, -np.cos(a2) * q, zz], 1); m, s = tube(L, .0068, 8); F.append(Part('cord', m, s, rope_, near('Hips', 'Spine', sigma=.05), dense=.9)); kn = L[0] + (L[0] * (1, 1, 0)) / np.linalg.norm(L[0][:2]) * .012; t = np.linspace(0, 2 * pi, 40)[:-1]; o = unit(kn * (1, 1, 0)); sd = np.cross(o, (0, 0, 1.)); m, s = tube(kn + .0125 * (np.sin(t) + 1.35 * np.sin(2 * t))[:, None] * sd * .62 + .0125 * (np.cos(t) - 1.35 * np.cos(2 * t))[:, None] * np.array((0, 0, 1.)) * .62 + .0085 * -np.sin(3 * t)[:, None] * o, .0066, 8, closed=True, up=tuple(o)); F.append(Part('knot', m, s, rope_, 'Hips', dense=.9))
    for i, (l, w) in enumerate(((.44, .010), (.31, -.014))):
        p = curve([kn + sd * w * .4 + o * .004, kn + sd * w + o * .022 + (0, 0, -.030), kn + sd * w * 1.3 + o * .034 + (0, 0, -l * .4), kn + sd * w * 1.6 + o * .036 + (0, 0, -l)], 26); line(B, f'Cord{i}', p[[2, 8, 14, 20, 25]], 'Hips'); m, s = tube(p, np.interp(np.linspace(0, 1, 26), [0, .86, .90, 1], [.0062, .0062, .0098, .0050]), 8); F.append(Part(f'cord{i}', m, s, rope_, along([f'Sway_Cord{i}_{j}' for j in range(4)], base='Hips'), dense=.9))
    # Over his shoulders and down his back: what was drawn over his face. The stone in his back has come up through it.
    C, R, n = 84, 64, 8; a = np.linspace(1.42, -1.86, C); z = np.concatenate([np.linspace(sh[2] + .062, sh[2] + .020, 6), np.linspace(sh[2] + .002, .46, R - 6)]); P = []
    for i, zc in enumerate(z): rx, ry, dy = (np.interp(-zc, -np.array((sh[2] + .062, sh[2] + .045, sh[2] + .020, sh[2] - .10, sh[2] - .35, .46)), q) for q in ((.088, .140, .196, .232, .250, .300), (.078, .094, .116, .150, .205, .290), (.016, .012, .010, .014, .020, .030))); f = np.interp(-zc, -np.array((sh[2] + .062, sh[2], sh[2] - .3, .46)), (.002, .008, .026, .040)); w = np.sin(a * 6.5 + .6 + zc) + .6 * np.sin(a * 11.3 - zc * 2) + .4 * np.sin(a * 17 + 2); P.append(np.stack([np.sin(a) * (rx + f * w), np.cos(a) * (ry + f * w) + dy, np.full(C, zc)], 1))
    P = np.array(P); end = np.array([.86, .60, .98, .52, .70, .48, .92, 1.10]); rows = np.interp(-end, -z, np.arange(R)); ends = np.repeat(rows, 5) + r.uniform(-3., 3., 40) - np.tile(np.array((4., .8, 0, 1.2, 4.5)), n); first = np.interp(-np.array([1.06, 1.16, .96, 1.08, .92, 1.12, 1.20]), -z, np.arange(R)); slits = [((i + 1) * C / n + r.uniform(-1.8, 1.8), first[i]) for i in range(n - 1)]
    holes = [(float(np.interp(-x / .20, -a, np.arange(C))), float(np.interp(-zc, -z, np.arange(R))), 3.0, 2.6) for x, zc in shards] + [(r.uniform(4, C - 4), r.uniform(18, 48), r.uniform(1.4, 3.2), r.uniform(1.2, 4.2)) for _ in range(12)]
    base = near('Chest', 'ShoulderL', 'ShoulderR', 'Neck', sigma=.07); F.append(Piece('Shroud', P, n, S, lambda row, col: (row < 3) | ((row < 6) & ((col < 5) | (col > C - 6))), False, slits, ends, holes, links=7, top=6 / (R - 1), seconds=2.8, seed=9, skin=.008, wind=(.8, .8, 0)).hang(B, 'Chest').part(cloth, base))
    # What came loose: off the arms, off the breast. Each a hand's length of nothing much, that never hangs quite the same way twice.
    for i, (up, at, o, wd, l, k) in enumerate((('UpperArmR', .58, (0, .4, -1), .046, .40, 3), ('ForeTwistL', .20, (0, -.1, -1), .040, .36, 5), ('UpperArmL', .72, (0, .5, -1), .038, .30, 7), ('Chest', (.070, -.112, 1.262), (.55, -.85, 0), .040, .46, 11), ('Spine2', (-.108, -.060, 1.180), (-.9, -.4, 0), .044, .52, 13))):
        b0, b1 = B[up][:2]; o = unit(o); p0 = b0 + (b1 - b0) * at + o * .030 if np.isscalar(at) else np.array(at) + o * .004; sd = unit(np.cross(o, (0, 0, 1.)) if abs(o[2]) < .7 else unit(b1 - b0) * (1, 1, .3)); R2, C2 = 26, 7; out = o * (1, 1, 0) * .012 if abs(o[2]) < .7 else np.zeros(3); P = np.array([[p0 + sd * (c - 3) / 6 * wd * np.interp(j, [0, 2, 18, 25], [.8, 1, .85, .35]) + (0, 0, -l * j / 25) + out * min(1, j / 3) + sd * .006 * sin(j * .5 + k) for c in range(C2)] for j in range(R2)]); e = np.full(7, 25.) + r.uniform(-4, 0, 7); F.append(Piece(f'End{i}_'.replace('_', 'x'), P, 1, S, lambda row, col: row < 2, False, (), e, (), links=4, top=2 / 25, seconds=1.6, seed=k, skin=.004, wind=(1.6, 1.6, 0), thick=.005, wob=.004, floor=-1).hang(B, up).part(cloth, lambda p, BB, ix, up=up: _all(p, ix, up), fray=.35))
    return F, S
def _all(p, ix, up): w = np.zeros((len(p), len(ix)), np.float32); w[:, ix[up]] = 1; return w
