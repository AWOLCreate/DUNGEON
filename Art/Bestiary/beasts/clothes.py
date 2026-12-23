# What people wear and carry, for the two-legged creatures: cloth that hangs and folds, leather, iron and wood, stitches, rope and torn edges.
# Surfaces are painted by where a thing is worn, rubbed, wet and handled. Makers of meshes give (points, faces).
import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'forge'))
from parts import *
import mats


# ---- Surfaces: cloth, leather, iron and wood by where they are worn, not by noise -------------------------------------------------------------------
def fabric(col, dark, light, weave=900., dirt=.6, wet=None, patch=None, twill=False, stain='1e1812'):
    # Threads both ways, faded where the light and the rubbing were, dirty in the folds, wet and black toward the hem (wet: height below which).
    col, dark, light, stain = map(srgb, (col, dark, light, stain))
    def f(m):
        P, N, cv = m['P'], m['N'], m['cv']; T = np.stack([-N[:, 1], N[:, 0], 0 * N[:, 0]], 1); T /= np.maximum(np.linalg.norm(T, axis=1, keepdims=True), 1e-6); a = np.arctan2(P[:, 0], P[:, 1] - .04) * .12; u, v = (a if True else 0) * weave * 2, (P[:, 2] + .3 * P[:, 1]) * weave * 1.6; s = np.sin(u + (v if twill else 0)) ; t = np.sin(v); th = np.maximum(s, 0) ** .5 * .5 + np.maximum(t, 0) ** .5 * .5; n, big = fbm(P * 26, 4, 2), fbm(P * 5, 3, 1); slub = fbm(P * (30, 30, 420), 2, 4)
        c = mix(col, dark, np.clip(.30 + .8 * big + .2 * n, 0, 1)); c = mix(c, light, np.clip(smooth(cv, .05, .6) * .55 + smooth(N[:, 2], .3, .9) * .25 + .20 * slub, 0, .8)); g = np.clip((1.0 - m['ao']) * 1.1 * dirt + smooth(-cv, .1, .7) * .5 * dirt + smooth(fbm(P * 7, 3, 7), .12, .42) * dirt * .45, 0, .85); c = mix(c, stain, g); r = .90 - .04 * n
        if wet is not None: w = smooth(P[:, 2] + .05 * n, wet, wet - .10); c = mix(c, c * .45 + stain * .15, w * .85); r = r - .22 * w
        return dict(col=c * (.86 + .22 * th)[:, None], rough=np.clip(r, .4, .98), H=.00026 * th + .0004 * n + .00012 * slub)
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
        P, N, cv = m['P'], m['N'], m['cv']; k = 1 / fine; n, big, low = fbm(P * 34 * k, 4, 2), fbm(P * 7 * k, 3, 1), fbm(P * 150 * k, 3, 3); run = fbm(P * (60, 60, 9) * k, 3, 4); d = np.clip(smooth(-cv, .08, .7) * .8 + (1.0 - m['ao']) * 1.15, 0, 1.3); e = smooth(cv, .12, .8); r = np.clip(smooth(d * .85 + big * .55 + run * .55 + n * .25 - e * .55, .95 - much, 1.18 - much), 0, 1); film = np.clip(smooth(d * .6 + big * .7 + n * .4, .55 - much, .95 - much) * .55, 0, .6)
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
        P = m['P']; a = np.arctan2(P[:, 0], P[:, 1] - y0) * R; u, v = a * f, (P[:, 2] + .25 * P[:, 1]) * f * 1.15; k = np.floor(v / pi); x, z = ((u + (k % 2) * pi / 2) % pi) / pi - .5, (v % pi) / pi - .5; r = np.hypot(x * 1.05, z); q = smooth(abs(r - .36), .17, .05); o = base(m); o['col'] = o['col'] * (.16 + 1.05 * q)[:, None]; o['metal'] = o['metal'] * (.25 + .75 * q); o['rough'] = np.clip(o['rough'] + .25 * (1 - q), .2, .97); o['H'] = o['H'] + .0016 * q; return o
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
def drape(top, out, long, cols=22, rows=15, n=5., deep=.020, thick=.0035, ragged=.35, tears=3, seed=0, flare=.25, fall=(0, 0, -1), away=.10, pinch=.35, hem_=None):
    # Cloth hanging from a line: folds are pressed small where it is held and open as they fall, each its own width; the hem uneven, torn in a few places.
    # top: places it hangs from; out: which way is out of the body there (one, or one for each). Returns the mesh, and the hem as (places, downward).
    r = np.random.default_rng(seed); T = curve(np.asarray(top, float), cols); O = np.asarray(out, float); O = curve(O, cols) if O.ndim == 2 else np.broadcast_to(O, T.shape); O = O / np.linalg.norm(O, axis=1, keepdims=True); s = np.linspace(0, 1, cols); fall = unit(fall); mid = T.mean(0)
    warp = s + .06 * np.sin(2 * pi * s * 1.7 + r.uniform(0, 6)) + .03 * np.sin(2 * pi * s * 3.1 + r.uniform(0, 6)); ph = r.uniform(0, 6.3); f1 = np.cos(2 * pi * n * warp + ph); f1 = np.sign(f1) * np.abs(f1) ** .75; f2 = np.cos(2 * pi * n * .5 * warp + ph * 1.7); ln = np.broadcast_to(np.asarray(long, float), cols) if np.ndim(long) == 0 else np.interp(s, np.linspace(0, 1, len(long)), long); ln = ln * (1 - ragged * .25 * np.convolve(np.pad(r.random(cols), 1, mode='edge'), [.25, .5, .25], 'valid') - ragged * .12 * r.random(cols))
    for _ in range(tears): c = r.uniform(.08, .92); ln = ln * (1 - ragged * r.uniform(.5, 1.) * np.clip(1 - np.abs(s - c) / r.uniform(.05, .10), 0, 1))
    u = np.linspace(0, 1, rows)[:, None]; W = (T - mid) - np.outer((T - mid) @ fall, fall); P = T[None] + (u * ln[None])[..., None] * fall + (u ** 1.1)[..., None] * W[None] * flare + O[None] * (away * u ** .8 * ln[None])[..., None]; amp = deep * (pinch + (1 - pinch) * u ** .7); P = P + O[None] * (amp * (f1 * .75 + f2 * .35)[None])[..., None] + np.gradient(T, axis=0)[None] / np.maximum(np.linalg.norm(np.gradient(T, axis=0), axis=1), 1e-9)[None, :, None] * (amp * .5 * np.sin(2 * pi * n * warp + ph)[None])[..., None]
    P = P + O[None] * (.006 * np.sin(u * 7 + 3 * s[None] + ph) * u)[..., None]; th = np.full((rows, cols), thick); th[-1] *= .55; m = orient(sheet(P, th)); dn = P[-1] - P[-2]; return m, (P[-1] - dn * .12, dn / np.maximum(np.linalg.norm(dn, axis=1, keepdims=True), 1e-9))
def fringe(edge, long, wide, cell, name, seed=1, every=.75, steep=1.1, **k):
    # Threads hanging out of a hem that drape() gave. steep: where a tear runs more upright than this no threads hang.
    P, D = edge; L = np.linalg.norm(np.diff(P, axis=0), axis=1); s = np.concatenate([[0], np.cumsum(L)]); n = max(1, int(round(s[-1] / (wide * every)))); u = (np.arange(n) + .5) / n * s[-1]; pick = lambda A: np.stack([np.interp(u, s, A[:, i]) for i in range(3)], 1); at, d, T = pick(P), pick(D), pick(np.gradient(P, axis=0)); T -= d * (T * d).sum(1, keepdims=True) / np.maximum((d * d).sum(1, keepdims=True), 1e-9); T /= np.maximum(np.linalg.norm(T, axis=1, keepdims=True), 1e-9); d /= np.maximum(np.linalg.norm(d, axis=1, keepdims=True), 1e-9); g = np.gradient(P, axis=0); g /= np.maximum(np.linalg.norm(g, axis=1, keepdims=True), 1e-9); q = np.interp(u, s, np.abs(g[:, 2])) < steep; at, d, T = at[q], d[q], T[q]; return cards(at, d, np.cross(T, d), T, long, wide, cell, name, seed, **k)
def edgeloop(body, off, rows, down, n=60):
    # Places round a limb or trunk where a garment ends, for its loose threads: a closed line of guesses laid on the surface and lifted.
    q = curve(np.asarray(rows, float), n); p, d = body.on(q, 9); return p + d * off, np.broadcast_to(np.asarray(down, float), p.shape).copy()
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
