# What people wear and carry, for the two-legged creatures: cloth that hangs and folds, leather, iron and wood, stitches, rope and torn edges.
# Surfaces are painted by where a thing is worn, rubbed, wet and handled. Makers of meshes give (points, faces).
import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'forge'))
from parts import *
import mats


# ---- Surfaces: cloth, leather, iron and wood by where they are worn, not by noise -------------------------------------------------------------------
def fabric(col, dark, light, weave=900., dirt=.6, wet=None, patch=None, twill=False, stain='1e1812', kind=None, fade=1.):
    # Cloth: threads both ways, faded where the light and the rubbing were, dirty in the folds, wet and black toward the hem (wet: height below which).
    # The threads are real ones (mats.threads): finer than the sheet can hold they are left out, so nothing beats or crawls. kind: linen, sack or wool.
    col, dark, light, stain = map(srgb, (col, dark, light, stain)); kind = kind or ('wool' if twill else 'sack' if weave <= 620 else 'linen'); size = 1.31 / weave
    def f(m):
        P, N, cv = m['P'], m['N'], m['cv']; n, big = fbm(P * 26, 4, 2), fbm(P * 5, 3, 1); th, H = mats.threads(m, size, kind); wool = kind == 'wool'
        c = mix(col, dark, np.clip(.30 + .8 * big + .2 * n, 0, 1)); worn = smooth(cv, .05, .6) * .55 + smooth(N[:, 2], .3, .9) * .25 * fade; c = mix(c, light, np.clip(worn + .10 * th, 0, .8)); g = np.clip((1.0 - m['ao']) * 1.1 * dirt + smooth(-cv, .1, .7) * .5 * dirt + smooth(fbm(P * 7, 3, 7), .12, .42) * dirt * .45, 0, .85); c = mix(c, stain, g); r = (.95 if wool else .90) - .04 * n
        if wet is not None: w = smooth(P[:, 2] + .05 * n, wet, wet - .10); c = mix(c, c * .45 + stain * .15, w * .85); r = r - .22 * w
        return dict(col=c * np.clip(1 + .30 * th, .6, 1.3)[:, None], rough=np.clip(r, .4, .98), H=H + .0004 * n)
    return f
def tanned(col, dark, light, grease=.4, grain=1., cracks=.6, floor=None):
    # Hide with a grain; rubbed pale and smooth on edges, black with grease where it is handled, cracked where it bends.
    col, dark, light = map(srgb, (col, dark, light))
    def f(m):
        P, cv = m['P'], m['cv']; g1, g2 = cells(P * 340, 3); gr = np.clip(g2 - g1, 0, .5); n, big, low = fbm(P * 30, 4, 2), fbm(P * 6, 3, 1), fbm(P * 90, 3, 3); w = P + .02 * np.stack([n, n, 0 * n], 1); ck = smooth(abs(fbm(w * (26, 26, 60), 3, 5)), .030, .004) * smooth(big, -.05, .25) * cracks; e = smooth(cv, .08, .7)
        c = mix(col, dark, np.clip(.35 + .9 * big + .25 * n, 0, 1)); c = mix(c, light, np.clip(e * .75 + .10 * smooth(low, .15, .5), 0, .85)); d = np.clip(smooth(-cv, .06, .6) * .7 + (1.02 - m['ao']) * .9 - .05, 0, .85); c = mix(c, dark * .35, d); c = mix(c, light * .8, ck * .30 * (1 - d)); c = mix(c, dark * .4, ck * .4); sh = smooth(big + .3 * n, .05, .35) * grease; return dict(col=c, rough=np.clip(.70 - .16 * e - .24 * sh + .10 * d + .12 * ck, .28, .95), H=(.00030 * gr - .00055 * ck + .00025 * n) * grain)
    return f
def forged(col='7b7873', dark='3a3836', rust='6a3b1f', much=.45, shine=.42, seams=None, hammer=.6, fine=1.):
    # Iron that was good once: dull planes, bright edges, long scratches; rust begins in the seams, under rivets and below them, and is not metal any more.
    col, dark, rust = map(srgb, (col, dark, rust))
    def f(m):
        P, N, cv = m['P'], m['N'], m['cv']; k = 1 / fine; n, big, low = fbm(P * 34 * k, 4, 2), fbm(P * 7 * k, 3, 1), fbm(P * 150 * k, 3, 3); run = fbm(P * (60, 60, 9) * k, 3, 4); d = np.clip(smooth(-cv, .08, .7) * .8 + (1.0 - m['ao']) * 1.15, 0, 1.3); e = smooth(cv, .12, .8); r = np.clip(smooth(d * 1.05 + big * .30 + run * .38 + n * .20 + low * .06 - e * .55, .86 - much, 1.30 - much), 0, 1) ** 1.25; film = np.clip(smooth(d * .8 + big * .5 + run * .3 + n * .3, .45 - much, 1.05 - much) * .55, 0, .6)          # soft, out of the seams and running down from them
        s1 = smooth(abs(fbm(P * np.array((18, 210, 260)) * k, 2, 5)), .022, .004) * smooth(fbm(P * 8 * k, 2, 15), .0, .25); s2 = smooth(abs(fbm(P * np.array((240, 40, 150)) * k, 2, 6)), .018, .003) * smooth(fbm(P * 8 * k, 2, 16), .05, .3); sc = np.maximum(s1, s2) * (1 - r); c = mix(col, dark, np.clip(.36 + .7 * big + .35 * n + d * .35, 0, .95)); c = mix(c, rust * .55 + dark * .4, film); c = mix(c, np.minimum(col * 1.7, .72), np.clip(e * .85 * (1 - r) + sc * .5, 0, 1)); rc = mix(rust * 1.25, rust * .30, np.clip(.45 + n * .9 + low * .4, 0, 1)); dents = fbm(P * 24 * k, 2, 9)
        return dict(col=mix(c, rc, r), rough=np.clip(mix(.70 - shine * .60 + .20 * n + .12 * film - .10 * e + .05 * sc, .93, r), .30, .97), metal=np.clip(1 - r * 1.2 - film * .35, 0, 1), H=r * (.00050 * n + .00035 * low) * fine - .00014 * sc + .0009 * hammer * dents * fine)
    return f
def timber(col='6a4d30', dark='271a10', worn='a58a60', along=(0, 0, 1), hand=None, cracks=1.):
    # Grain along the length, split in long checks, polished and darkened where it is held (hand: a place and how far).
    col, dark, worn = map(srgb, (col, dark, worn)); a = unit(along)
    def f(m):
        P = m['P']; t = (P @ a)[:, None] * a; q = (P - t) + t * .05; wob = .006 * np.stack([fbm(P * 14, 2, i) for i in (1, 2, 3)], 1); fib = fbm((q + wob) * 300, 3, 3); ring = np.sin(fbm((q + wob) * 42, 2, 4) * 30); ck = smooth(abs(fbm((q + wob * .5) * 75, 2, 6)), .028, .002) * smooth(fbm(P * 9, 2, 7), -.05, .25) * cracks; big = fbm(P * 8, 3, 1); e = smooth(m['cv'], .1, .7)
        c = mix(col, dark, np.clip(.38 + .22 * ring + .40 * fib + .5 * big, 0, 1)); c = mix(c, worn, e * .55); c = mix(c, dark * .35, np.clip(ck * .85 + (1.0 - m['ao']) * .9, 0, .92)); r = .80 - .12 * e + .08 * fib
        if hand is not None: g = smooth(np.linalg.norm(P - hand[0], axis=1), hand[1], hand[1] * .4); c = mix(c, c * .45, g * .7); r = r - .28 * g
        return dict(col=c, rough=np.clip(r, .35, .95), H=.00045 * fib - .0013 * ck + .00018 * ring)
    return f


def ringed(col='6e6b65', dark='201e1c', rust='5a331c', f=430., R=.16, y0=.03, much=.5):
    # Mail: rows of rings, every row half a ring aside of the last; black with oil and dirt between them, brown where it stayed wet.
    base = forged(col, dark, rust, much, .40)
    def g(m):
        P = m['P']; f_ = min(f, pi / (4.2 * max(mats.texel(m), 1e-5))); a = np.arctan2(P[:, 0], P[:, 1] - y0) * R; u, v = a * f_, (P[:, 2] + .25 * P[:, 1]) * f_ * 1.15;          # (no ring smaller than the sheet can draw)
        k = np.floor(v / pi); x, z = ((u + (k % 2) * pi / 2) % pi) / pi - .5, (v % pi) / pi - .5; r = np.hypot(x * 1.05, z); q = smooth(abs(r - .36), .17, .05); o = base(m)
        old = smooth(fbm(P * 23, 3, 62), -.15, .35); q = q * (.62 + .38 * old) * np.clip(.85 + .5 * fbm(P * 260, 2, 61), .5, 1.1); o['col'] = o['col'] * (.16 + 1.05 * q)[:, None]; o['metal'] = o['metal'] * (.25 + .75 * q); o['rough'] = np.clip(o['rough'] + .25 * (1 - q), .2, .97); o['H'] = o['H'] + .0016 * q; return o
    return g


# ---- Made things that all three have ----------------------------------------------------------------------------------------------------------------
def hang(b, top, low, up='Hip'):
    def f(v): u = smooth(v[:, 2], top, low); return {b: .15 + .85 * u, up: .85 * (1 - u)}
    return f
def shares(d): return lambda v: {k: np.full(len(v), x) for k, x in d.items()}
def stitches(body, pts, every=.012, long=.007, r=.0011, off=.0015, across=True, n=None, zig=0.):
    # A row of stitches along a line on a surface: short bits of cord, sunk at both ends.
    q = curve(np.asarray(pts, float), 60); L = np.linalg.norm(np.diff(q, axis=0), axis=1).sum(); k = n or max(2, int(L / every)); p, d = body.on(curve(np.asarray(pts, float), k), 9); T = np.gradient(p, axis=0); T /= np.maximum(np.linalg.norm(T, axis=1, keepdims=True), 1e-9); out = []
    for i in range(k): s = unit(np.cross(T[i], d[i]) + T[i] * zig * (-1) ** i) if across else T[i]; o = p[i] + d[i] * off; out.append(swept([(*(o - s * long * .5 - d[i] * r * 1.5), r), (*(o - s * long * .22 + d[i] * r), r * 1.1), (*(o + s * long * .22 + d[i] * r), r * 1.1), (*(o + s * long * .5 - d[i] * r * 1.5), r)], 4, np.cross(s, d[i]), cap=False))
    return joined(*out)
def rope(pts, r, twist=26., n=60, sides=8, strands=3, closed=False):
    # Three strands laid round each other: the section turns as it goes.
    q = curve(np.c_[np.asarray(pts, float)[:, :3], np.full(len(pts), r)], n); L = np.linalg.norm(np.diff(q[:, :3], axis=0), axis=1); s = np.concatenate([[0], np.cumsum(L)]); T, X, Y = frames(q[:, :3], (0, .1, 1)); a = np.arange(sides) * 2 * pi / sides; ph = s / r / twist * 2 * pi * 3; R = r * (1 + .16 * np.cos(strands * (a[None] - ph[:, None]))); P = q[:, None, :3] + X[:, None] * (np.cos(a)[None] * R)[..., None] + Y[:, None] * (np.sin(a)[None] * R)[..., None]; c = sides; i = np.arange(n - 1)[:, None] * c; j = np.arange(c)[None]; j1 = (j + 1) % c; f = np.concatenate([np.stack([i + j, i + j1, i + c + j1], -1).reshape(-1, 3), np.stack([i + j, i + c + j1, i + c + j], -1).reshape(-1, 3)]); v = P.reshape(-1, 3)
    if not closed: m = len(v); v = np.concatenate([v, q[:1, :3], q[-1:, :3]]); j = np.arange(c); l = (n - 1) * c; f = np.concatenate([f, np.stack([np.full(c, m), (j + 1) % c, j], 1), np.stack([np.full(c, m + 1), l + j, l + (j + 1) % c], 1)])
    return v.astype(np.float32), f.astype(np.int32)
def wound(body, a, b, turns, r=None, w=.0115, t=.0028, seed=0, lift=.0015, per=1.25, n=26, sag=.10):
    # A strip of rag wound round a limb from a to b, every turn over the last, none of them quite level. Returns the meshes.
    g = np.random.default_rng(seed); ax = unit(np.asarray(b, float) - a); X = unit(np.cross(ax, (0, .3, 1))); Y = np.cross(ax, X); out = []
    for k in range(turns):
        u0 = k / turns; u1 = (k + 1.15) / turns; tilt = g.uniform(-sag, sag); ph = g.uniform(0, 6); L = [lerp(a, b, min(1.02, lerp(u0, u1, q) + tilt * .5 * sin(2 * pi * q))) + (X * cos(2 * pi * q * per + ph) + Y * sin(2 * pi * q * per + ph)) * .07 for q in np.linspace(0, 1, 9)]; m, *_ = strap(body, L, w * g.uniform(.85, 1.15), t, lift + .0009 * (k % 3), n); out.append(m)
    return out
def pouch(b, o, n_, x, w, h, d, seed=0):
    # A pouch hung at o: n_ out of the body, x along the belt. Its flap, the weight in it, creases. Returns the shape and the toggle.
    A = (x, n_, V(0, 0, 1)); Z = V(0, 0, 1); m = o + n_ * d * .55 - Z * h * .85; s = Sculpt(.008).ball(b, m - Z * h * .30, (w * .92, d * .95, h * .68), .012, axes=A).box(b, m + Z * h * .12, (w * .70, d * .55, h * .62), .010, .012, axes=A); s.box(b, m + Z * h * .34 + n_ * d * .34, (w * .80, d * .56, h * .44), .008, .0015, axes=A); s.line([m + x * w * .9 + n_ * d * .9 - Z * h * .06, m + n_ * d * 1.2 - Z * h * .16, m - x * w * .9 + n_ * d * .9 - Z * h * .06], .004, .0032, sym=False)
    for u in (-.5, .1, .6): s.line([m + x * w * u + n_ * d * 1.1 - Z * h * .22, m + x * w * u * 1.3 + n_ * d * .9 - Z * h * .9], .006, .0035 * (1 if u != .1 else -1), sym=False)
    return s, swept([(*(m + n_ * d * 1.05 - Z * h * .02 + x * u * .011), .0032 * (1 - .5 * abs(u))) for u in (-1, -.4, .4, 1)], 6, n_)
def rivets(body, pts, r=.0036, h=.0028, off=0., sides=6): q, n = body.on(np.atleast_2d(np.asarray(pts, float)), 9); return joined(*[lathe([(r, -h * .6), (r * .92, h * .45), (r * .5, h * .9), (0, h)] if r > .0045 else [(r, -h * .6), (r * .85, h * .55), (0, h)], a + b * off, b, sides) for a, b in zip(q, n)])
def quilt(axis_a, axis_b, every, h, X=(1, 0, 0), start=0., cross=None):
    # Padding sewn down in channels that run along an axis: how high it stands. cross: sewn across as well, this far apart.
    a, b = np.asarray(axis_a, float), np.asarray(axis_b, float); ax = b - a; L = np.linalg.norm(ax); ax = ax / L; X = np.asarray(X, float); X = unit(X - ax * (X @ ax)); Y = np.cross(ax, X)
    def f(P, b_=None, r_=None): q = P - a; g = np.arctan2(q @ X, q @ Y); n = max(3, round(2 * pi / every)); s = np.abs(np.sin(n * .5 * (g + start) + .10 * np.sin(q @ ax * 40))) ** .55; s = s if cross is None else np.minimum(s, np.abs(np.sin(pi * (q @ ax) / cross)) ** .5); return h * (s - .6)
    return f
def cards(at, D, N, T, long, wide, cell, name, seed=1, segs=2, sag=.25, bow=.0):
    # Flat cards from an edge: root on it, their width along it.
    r = np.random.default_rng(seed); n = len(at); L = long * r.uniform(.7, 1.25, n)[:, None]; W = wide * r.uniform(.9, 1.15, n)[:, None]; V_ = []; up = .18
    for i in range(segs + 1): u = i / segs; c = at + D * L * (u * (1 + up) - up) + N * (.0012 + bow * L * u * u); V_.append(np.stack([c - T * W / 2, c + T * W / 2], 1))
    v = np.stack(V_, 1); nn = np.broadcast_to(N[:, None, None], v.shape); uv = np.stack(np.broadcast_arrays(np.array([0., 1.])[None, None], np.linspace(0, 1, segs + 1)[None, :, None]), 3); uv = np.broadcast_to(uv, (n, segs + 1, 2, 2)); f = [];
    for i in range(segs): a = i * 2; f += [(a, a + 1, a + 3), (a, a + 3, a + 2)]
    return dict(name=name, cell=cell, v=v.astype(np.float32), n=nn.astype(np.float32).copy(), uv=uv.astype(np.float32).copy(), f=np.array(f, np.int32), root=at, flip=r.random(n) < .5, pick=r.integers(0, 1 << 20, n))
def ridge(P, pts, w, h, ends=.25):
    # A fold in cloth: how high it stands at each point along a line, dying away at both ends.
    q = np.asarray(pts, float); best = np.full(len(P), 1e9); at = np.zeros(len(P)); L = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(q, axis=0), axis=1))]); T = L[-1]
    for i, (a, b) in enumerate(zip(q, q[1:])): d = b - a; l2 = d @ d; t = np.clip((P - a) @ d / l2, 0, 1); e = np.linalg.norm(P - a - t[:, None] * d, axis=1); m = e < best; best[m] = e[m]; at[m] = (L[i] + t[m] * sqrt(l2)) / T
    return h * np.exp(-(best / w) ** 2) * np.clip(at / ends, 0, 1) ** .7 * np.clip((1 - at) / ends, 0, 1) ** .7
def bunch(a, b, t0, t1, n, h, seed=0, slant=1.):
    # Cloth pushed together along a limb from a to b (between t0 and t1 of the way): slanting folds that run part of the way round and die.
    a, b = np.asarray(a, float), np.asarray(b, float); ax = b - a; l = np.linalg.norm(ax); ax = ax / l; X = unit(np.cross(ax, (0, .3, 1))); Y = np.cross(ax, X)
    def f(P): q = P - a; t = q @ ax / l; g = np.arctan2(q @ X, q @ Y); w = fbm(P * 9, 2, seed + 40); k = np.sin(2 * pi * n * (t - t0) / (t1 - t0) + slant * g + 2.2 * w + seed); return h * np.clip(k, 0, 1) ** 1.5 * smooth(t, t0 - .06, t0 + .10) * smooth(t, t1 + .04, t1 - .06) * np.clip(.55 + 2.2 * fbm(P * 13, 2, seed + 41), 0, 1.1)
    return f
def folds(body, *lines, lift=.006):
    # Several of them as one height, for plate(... extra=): each line is laid on the body first, so that it need only be about right.
    L = []
    for pts, *o in lines: q, n = body.on(curve(np.asarray(pts, float), 9), 9); L.append((q + n * lift, *o))
    return lambda P, b=None, r=None: sum(ridge(P, *l) for l in L)
class Thick:
    # The same body, thicker by so much: for what lies over cloth.
    def __init__(s, b, t): s.b, s.t = b, t
    def at(s, x): return s.b.at(x) - s.t
    def on(s, p_, turns=7): q, n = s.b.on(p_, turns); return q + n * s.t, n
    def field(s, *a, **k): g = s.b.field(*a, **k); g.g = g.g - s.t; return g
def buried(pieces, names, rays=90, rings=2, least=.003):
    # What lies under clothes for good is left out: faces of these pieces that see nothing of the sky, except next to those that do.
    P = [(p.v, p.f) for p in pieces if p.name in names]; pts = np.concatenate([np.concatenate([v, v[f].mean(1)]) for v, f in P]); nrm = np.concatenate([np.concatenate([p.n, (lambda n: n / np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-12))(np.cross(p.v[p.f[:, 1]] - p.v[p.f[:, 0]], p.v[p.f[:, 2]] - p.v[p.f[:, 0]]))]) for p in pieces if p.name in names]); o = seen([(p.v, p.f) for p in pieces], pts, nrm, rays, 1100, .0025); i = 0; was = now = 0
    for p in pieces:
        if p.name not in names: continue
        z = o[i:i + len(p.v)] > least; k = o[i + len(p.v):i + len(p.v) + len(p.f)] > least; i += len(p.v) + len(p.f); z[p.f[k].ravel()] = True
        for _ in range(rings): z[p.f[z[p.f].any(1)].ravel()] = True
        keep = z[p.f].any(1); was += len(keep); now += keep.sum()
        if keep.all() or keep.sum() < 8: continue
        if p.hid is not None: p.hid = p.hid[keep]
        made = p.fine_faces == len(p.f); u, f = np.unique(p.f[keep], return_inverse=True); p.v, p.n, p.f = p.v[u], p.n[u], f.reshape(-1, 3).astype(np.int32); p.fine_faces = len(p.f) if made else p.fine_faces
    print(f'  under the clothes: {was - now} of {was} faces left out', flush=True); return pieces
def lean(pieces, k=.6, least=90, spare=()):
    # Small made things (cords, straps, wire, nails) thinned to this share of their faces; what they were stays with them as the finer original.
    import fast_simplification; a = b = 0
    for p in pieces:
        n = len(p.f); a += n
        if p.fine_faces == n and p.hid is None and n >= least and p.name not in spare:
            v, f = fast_simplification.simplify(p.v, p.f, 1 - k, agg=3); v, f = np.asarray(v, np.float32), np.asarray(f, np.int32); f = f[(f[:, 0] != f[:, 1]) & (f[:, 1] != f[:, 2]) & (f[:, 0] != f[:, 2])]
            if len(f) > 8: u, f = np.unique(f, return_inverse=True); p.v, p.f = v[u], f.reshape(-1, 3).astype(np.int32); p.n = p.hn[cKDTree(p.hv).query(p.v, workers=-1)[1]]
        b += len(p.f)
    print(f'  small things thinned: {a} to {b}', flush=True); return pieces
def drape(top, out, long, cols=22, rows=15, n=5., deep=.020, thick=.0035, ragged=.35, tears=3, seed=0, flare=.25, fall=(0, 0, -1), away=.10, pinch=.35, hem_=None, folds=None, threads=0., bundle=2, slits=()):
    # Cloth hanging from a line. It falls in a few heavy folds, no two alike: each begins where the cloth is held, leans to one side, widens and dies away;
    # between them the cloth lies nearly flat. The hem is one long uneven line with torn notches in it.
    # top: places it hangs from; out: which way is out of the body there (one, or one for each). folds: (where along the top 0..1, half its width, how
    # high in shares of deep, where down it begins 0..1, how far it drifts sideways); left out, about n * .6 of them are made. threads: how long the loose
    # threads of the hem are: they are part of the mesh and hang on its own last points. slits: (where, how far up 0..1), torn open.
    # Returns the mesh, and the hem as (places, downward).
    r = np.random.default_rng(seed); T = curve(np.asarray(top, float), cols); O = np.asarray(out, float); O = curve(O, cols) if O.ndim == 2 else np.broadcast_to(O, T.shape); O = O / np.linalg.norm(O, axis=1, keepdims=True); s = np.linspace(0, 1, cols); fall = unit(fall); mid = T.mean(0); g1 = lambda k: sum(r.uniform(-1, 1) / (i + 1) * np.sin(2 * pi * (i + 1) * k * s + r.uniform(0, 6)) for i in range(3))
    ln = np.broadcast_to(np.asarray(long, float), cols) if np.ndim(long) == 0 else np.interp(s, np.linspace(0, 1, len(long)), long); ln = ln * (1 + ragged * (.14 * g1(1.1) + .07 * g1(3.3)))
    for _ in range(tears): c, w = r.uniform(.08, .92), r.uniform(.035, .09); x = (s - c) / w; ln = ln * (1 - ragged * r.uniform(.45, .95) * np.clip(1 - np.abs(np.where(x > 0, x, x * 2.2)), 0, 1) ** .8)
    for c, d in slits: ln = ln * (1 - d * np.clip(1 - np.abs(s - c) / .035, 0, 1))
    u = np.linspace(0, 1, rows)[:, None]; W = (T - mid) - np.outer((T - mid) @ fall, fall); P = T[None] + (u * ln[None])[..., None] * fall + (u ** 1.1)[..., None] * W[None] * flare + O[None] * (away * u ** .8 * ln[None])[..., None]
    if folds is None:
        k = max(2, int(round(n * .6))); w = r.uniform(.45, 1.6, k); gap = r.uniform(.5, 1.5, k); e = np.cumsum(w + gap) - w / 2 - gap / 2; full = (w + gap).sum(); folds = [(x / full, .5 * y / full * 1.35, .55 + .55 * y, r.uniform(0, .30) if i % 2 else 0., r.uniform(-.09, .09)) for i, (x, y) in enumerate(zip(e, w))]
    amp = np.zeros((rows, cols)); side = np.zeros((rows, cols))
    for i, (c, w, h, u0, dr) in enumerate(folds):
        lean_ = 1.55 if i % 2 else .62; x = s[None] - c - dr * u; q = w * (.55 + .45 * u ** .8); x = np.where(x > 0, x / (q * lean_), x / (q / lean_)); b = np.exp(-x ** 2 * 1.4); d = h * (pinch + (1 - pinch) * u ** .7) * (smooth(u, u0 - .02, u0 + .30) if u0 > 0 else 1); amp = amp + d * b; side = side + d * b * x * (.6 if lean_ > 1 else -.6)
    amp = amp - .28 * amp.mean(1, keepdims=True) + .10 * np.sin(5 * s[None] + 4 * u + seed) * u; Tn = np.gradient(T, axis=0); Tn = Tn / np.maximum(np.linalg.norm(Tn, axis=1, keepdims=True), 1e-9); P = P + O[None] * (deep * amp)[..., None] - Tn[None] * (deep * .55 * side)[..., None]
    P = P + O[None] * (.005 * np.sin(u * 6 + 3 * s[None] + seed) * u)[..., None]; th = np.full((rows, cols), thick); th[-1] *= .55; m = sheet(P, th); dn = P[-1] - P[-2]; dn = dn / np.maximum(np.linalg.norm(dn, axis=1, keepdims=True), 1e-9); hem = np.arange((rows - 1) * cols, rows * cols)
    if threads: m = joined(orient(m), tassels((P[-1], dn), threads, thick, seed, bundle, steep=1.2, root=m[0][hem]))
    else: m = orient(m)
    return m, (P[-1] - dn * np.linalg.norm(P[-1] - P[-2], axis=1, keepdims=True) * .12, dn)
def pushed(m, body, off, turns=4, thick=0., grid=None):
    # Cloth or mail laid over a body: whatever would lie closer to it than off is brought out to there. thick: of a sheet(), so that its
    # outer side stays outside the inner one; grid: rows * columns of it, where threads were added.
    v = np.array(m[0], float); h = grid or len(v) // 2; off = np.array(np.broadcast_to(np.asarray(off, float), len(v)))
    if thick: a, b = np.asarray(body.at(v[:h])).mean(), np.asarray(body.at(v[h:2 * h])).mean(); off[slice(0, h) if a > b else slice(h, 2 * h)] += thick; off[2 * h:] += thick * (a > b)
    for _ in range(turns):
        d = np.asarray(body.at(v)).ravel() - off; k = d < 0
        if not k.any(): break
        e = 1e-3; g = np.stack([(np.asarray(body.at(v[k] + a * e)).ravel() - np.asarray(body.at(v[k] - a * e)).ravel()) for a in np.eye(3)], 1); g /= np.maximum(np.linalg.norm(g, axis=1, keepdims=True), 1e-9); v[k] -= g * d[k][:, None]
    return v.astype(np.float32), m[1]
def gripped(h, hold, a, radii, thumb):
    # Fingers of bare bone closed on a haft through hold: every joint's bone lies against it. radii: how far each of the three bones' middles stay from its middle.
    # thumb: (along the haft, how far from it, angle about it) for its three later joints. Angle 0 is the way the knuckles point, 90 out of the palm.
    X = unit(a); D = unit(h.d - X * (h.d @ X)); P = np.cross(X, D); P = P if P @ h.p > 0 else -P; out = []
    for f in h.fingers:
        L = [np.linalg.norm(q - p) for p, q in zip(f, f[1:])]; q = f[0] - hold; x = q @ X; u = V(q @ D, q @ P, 0)[:2]; pts = [f[0]]
        for l, r in zip(L, radii): R = np.linalg.norm(u); r = min(r, R * .985); t = atan2(u[1], u[0]) + acos(r / R); u = u + l * np.array([-sin(t), cos(t)]); pts.append(hold + X * x + D * u[0] + P * u[1])
        out.append(pts)
    h.fingers = out; h.thumb = [h.thumb[0]] + [hold + X * x + (D * cos(radians(t)) + P * sin(radians(t))) * r for x, r, t in thumb]; h.hold = hold
def tassels(edge, long, thick=.003, seed=1, bundle=2, r=.0008, steep=9., root=None, wild=.20, every=None):
    # Loose threads of a hem as real thin things in the body's own mesh: twisted ends, a few of them long, some still holding a scrap of the weave. Each
    # begins inside the cloth. root: points of the cloth they are tied to (then they move with it whatever moves it); every: else, how far apart they stand.
    g = np.random.default_rng(seed + 77); P, D = np.asarray(edge[0], float), np.asarray(edge[1], float); T = np.gradient(P, axis=0); T = T / np.maximum(np.linalg.norm(T, axis=1, keepdims=True), 1e-9)
    if root is None and every: L = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))]); k = max(2, int(L[-1] / every)); x = (np.arange(k) + g.uniform(.2, .8, k)) / k * L[-1]; at = lambda A: np.stack([np.interp(x, L, A[:, i]) for i in range(3)], 1); P, D, T = at(P), at(D), at(T)
    out = []
    for i in range(len(P)):
        if abs(T[i][2]) > steep: continue
        for j in range(bundle):
            d = unit(D[i] + T[i] * g.normal(0, wild) + unit(np.cross(T[i], D[i])) * g.normal(0, wild * .6)); s = unit(np.cross(d, np.cross(T[i], D[i]) + 1e-6)); l = long * g.uniform(.35, 1.) * (1.7 if g.random() < .12 else 1); flat = g.random() < .28; w = r * (g.uniform(1.9, 3.0) if flat else g.uniform(.8, 1.3)); h = r * (.6 if flat else 1.); o = P[i] if root is None else np.asarray(root[i], float); a = o - D[i] * .004; n_ = np.cross(s, d); bend = s * g.normal(0, .30) + V(0, 0, -.55); b = o + d * l * .45 + T[i] * g.uniform(-.3, .3) * r * 4; e = b + unit(d + bend) * l * .6
            v = np.array([o if root is not None else a + n_ * h, a - s * w - n_ * h * .5, a + s * w - n_ * h * .5, b + n_ * h * .8, b - s * w * .8 - n_ * h * .5, b + s * w * .8 - n_ * h * .5, e]); f = [(0, 1, 4), (0, 4, 3), (1, 2, 5), (1, 5, 4), (2, 0, 3), (2, 3, 5), (3, 4, 6), (4, 5, 6), (5, 3, 6)]; out.append(orient((v.astype(np.float32), np.array(f, np.int32))))
    return joined(*out) if out else (np.zeros((0, 3), np.float32), np.zeros((0, 3), np.int32))
def fringe(edge, long, wide, cell, name, seed=1, every=.75, steep=1.1, **k):
    # Threads hanging out of a hem that drape() gave. steep: where a tear runs more upright than this no threads hang.
    P, D = edge; L = np.linalg.norm(np.diff(P, axis=0), axis=1); s = np.concatenate([[0], np.cumsum(L)]); n = max(1, int(round(s[-1] / (wide * every)))); u = (np.arange(n) + .5) / n * s[-1]; pick = lambda A: np.stack([np.interp(u, s, A[:, i]) for i in range(3)], 1); at, d, T = pick(P), pick(D), pick(np.gradient(P, axis=0)); T -= d * (T * d).sum(1, keepdims=True) / np.maximum((d * d).sum(1, keepdims=True), 1e-9); T /= np.maximum(np.linalg.norm(T, axis=1, keepdims=True), 1e-9); d /= np.maximum(np.linalg.norm(d, axis=1, keepdims=True), 1e-9); g = np.gradient(P, axis=0); g /= np.maximum(np.linalg.norm(g, axis=1, keepdims=True), 1e-9); q = np.interp(u, s, np.abs(g[:, 2])) < steep; at, d, T = at[q], d[q], T[q]; return cards(at, d, np.cross(T, d), T, long, wide, cell, name, seed, **k)
def edgeloop(body, off, rows, down, n=60):
    # Places round a limb or trunk where a garment ends, for its loose threads: a closed line of guesses laid on the surface and lifted.
    q = curve(np.asarray(rows, float), n); p, d = body.on(q, 9); return p + d * off, np.broadcast_to(np.asarray(down, float), p.shape).copy()
def hung(m, at, thing):
    # Something small tied to one point of a cloth: one of its own points is that point, so that it swings with it. Goes into the cloth's own mesh.
    v = np.array(thing[0], np.float32); w = np.asarray(m[0], np.float32); q = w[np.linalg.norm(w - at, axis=1).argmin()]; f = np.asarray(thing[1]); own = np.arange(len(v))
    while True:          # every part of it is tied, a loop as well as what hangs in it
        lo = own[f].min(1); new = own.copy(); np.minimum.at(new, f.ravel(), np.repeat(lo, 3)); new = new[new]
        if (new == own).all(): break
        own = new
    for part in np.unique(own[f.ravel()]): k = np.flatnonzero(own == part); v[k[np.linalg.norm(v[k] - q, axis=1).argmin()]] = q
    return joined(m, (v, thing[1]))
def also(cloth, other, centres, r):
    # The paint of a cloth that carries small things (hung): within r of these places the other material.
    C = np.atleast_2d(np.asarray(centres, float))
    def f(m):
        a, b = cloth(m), other(m); k = np.linalg.norm(m['P'][:, None] - C[None], axis=2).min(1) < r; n = len(k); o = {}
        for q in set(a) | set(b):
            x, y = [np.asarray(d.get(q, 0.), np.float32) for d in (a, b)]; nd = max(x.ndim, y.ndim); full = lambda z: np.broadcast_to(z, (n, 3) if nd == 2 else (n,)); o[q] = np.where(k[:, None] if nd == 2 else k, full(y), full(x)).astype(np.float32)
        return o
    return f
def around(c, X, Y, r, n=17, wob=0., seed=0):
    g = np.random.default_rng(seed); return [np.asarray(c, float) + np.asarray(X, float) * cos(a) * r + np.asarray(Y, float) * sin(a) * r + np.cross(X, Y) * wob * g.normal() for a in np.linspace(0, 2 * pi, n)]


# ---- Swords, and the mark of Kista ------------------------------------------------------------------------------------------------------------------
def blade(o, x, y, z0, z1, w0, w1, t0, t1, fuller=(.0, .62), deep=.55, point=.11, n=46, nicks=(), seed=1, wear=.0008, ricasso=.0):
    # A blade from z0 to z1 along x, its edges toward +y and -y. Flat diamond in section with a hollow down the middle for part of its length; thinner and
    # narrower toward the point. nicks: (share of the length, side, how deep). Returns the mesh.
    x = unit(x); y = unit(y - x * (np.asarray(y, float) @ x)); z = np.cross(x, y); r = np.random.default_rng(seed); R = []; L = z1 - z0; us = np.unique(np.concatenate([np.linspace(0, 1 - point, n - 9), 1 - point * (1 - np.linspace(0, 1, 10) ** .9), *[(u - .006, u - .002, u + .002, u + .006) for u, *_ in nicks]])); us = us[(us >= 0) & (us <= 1)]
    for u in us:
        q = 1 - max(0, (u - (1 - point)) / point); w = lerp(w0, w1, u) * max(.012, q ** .62 if q < 1 else 1); t = lerp(t0, t1, u) * max(.10, q ** .5 if q < 1 else 1); e = [w - max(0, r.normal(0, wear)), w - max(0, r.normal(0, wear))]
        for a, g, d in nicks: e[0 if g > 0 else 1] -= d * max(0, 1 - abs(u - a) / .0045)
        k = float(smooth(np.array([u]), fuller[0] - .02, fuller[0] + .02)[0] * smooth(np.array([u]), fuller[1] + .05, fuller[1] - .02)[0]); h = t * (1 - deep * k); b = t * (.52 if u > ricasso else .9); c = np.asarray(o, float) + x * (z0 + L * u); hw = w * .30
        R.append([c + y * e[0], c + y * w * .62 + z * lerp(b, t, .55), c + y * hw + z * t, c + y * hw * .55 + z * lerp(t, h, .75), c + z * h, c - y * hw * .55 + z * lerp(t, h, .75), c - y * hw + z * t, c - y * w * .62 + z * lerp(b, t, .55), c - y * e[1], c - y * w * .62 - z * lerp(b, t, .55), c - y * hw - z * t, c - y * hw * .55 - z * lerp(t, h, .75), c - z * h, c + y * hw * .55 - z * lerp(t, h, .75), c + y * hw - z * t, c + y * w * .62 - z * lerp(b, t, .55)])
    P = np.array(R); a, m = P.shape[:2]; i = np.arange(a - 1)[:, None] * m; j = np.arange(m)[None]; j1 = (j + 1) % m; f = np.concatenate([np.stack([i + j, i + j1, i + m + j1], -1).reshape(-1, 3), np.stack([i + j, i + m + j1, i + m + j], -1).reshape(-1, 3), [[0, k + 1, k] for k in range(1, m - 1)], [[(a - 1) * m, (a - 1) * m + k, (a - 1) * m + k + 1] for k in range(1, m - 1)]]); return P.reshape(-1, 3).astype(np.float32), f.astype(np.int32)
def honed(o, x, y, w, base):
    # A forged blade: the bevels bright to the very edge, the hollow dark, the marks of the stone across it.
    x = unit(x); y = unit(y - x * (np.asarray(y, float) @ x))
    def f(m):
        q = base(m); P = m['P'] - o; v = np.abs(P @ y) / w; u = P @ x; r = q['metal']; e = smooth(v, .66, .95) * r; n = fbm(np.stack([u * 700, P @ y * 60, 0 * u], 1), 2, 4); q['col'] = mix(q['col'], np.minimum(q['col'] * 1.7 + .06, .62), e * .75); q['rough'] = np.clip(q['rough'] - .10 * e + .06 * n * r, .22, .97); d = smooth(v, .30, .12); q['col'] = q['col'] * (1 - .35 * d)[:, None]; q['H'] = q['H'] + .00006 * n; return q
    return f
def kista(P, c, X, Y, s, worn=.35, seed=3):
    # The kingdom's mark: a broken ring over a nail that points down. How much of it is there, at each place (0 to 1), s: the ring's radius, about.
    q = np.asarray(P, float) - c; x, y = q @ unit(X) / s, q @ unit(Y) / s; a = np.degrees(np.arctan2(y - .55, x)); ring = smooth(np.abs(np.hypot(x, y - .55) - .80), .17, .11) * (1 - smooth(np.abs(a - 42), 26, 20)); w = np.interp(y, [-2.1, -.62, -.60, -.45, -.43], [.02, .15, .40, .40, .02]); nail = smooth(np.abs(x) - w, .04, -.02) * smooth(y, -2.12, -2.02) * smooth(y, -.36, -.44); return np.clip(ring + nail, 0, 1) * smooth(fbm(np.asarray(P) * 55 / max(s / .03, .4), 4, seed) + .5 * fbm(np.asarray(P) * 14, 2, seed + 1), worn, worn - .45)
def fewer(p, faces):
    # Piece.of() stops at a fiftieth of what the field gave; small plates cut from a fine field go on from there to what was asked.
    import fast_simplification
    if len(p.f) > faces * 1.05:
        v, f = fast_simplification.simplify(p.v, p.f, 1 - faces / len(p.f), agg=3); v, f = np.asarray(v, np.float32), np.asarray(f, np.int32); f = f[(f[:, 0] != f[:, 1]) & (f[:, 1] != f[:, 2]) & (f[:, 0] != f[:, 2])]; u, f = np.unique(f, return_inverse=True); p.v, p.f = v[u], f.reshape(-1, 3).astype(np.int32); p.n = p.hn[cKDTree(p.hv).query(p.v, workers=-1)[1]]
    return p
