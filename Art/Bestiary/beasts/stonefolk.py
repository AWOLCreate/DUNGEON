# The brutes, of one kind: what carries them, how they move, and the gear that was put on them. Their stones are laid in brute.py, ancient.py, cursed.py.
from rocks import *
from biped import *
from scipy.ndimage import gaussian_filter1d
PLACES = dict(Hip=(0, .06, 1.03), Chest=(0, .08, 1.40), Neck=(0, -.12, 2.02), Head=(0, -.32, 2.10), Jaw=(0, -.36, 2.03), HornTip=(0, -.78, 2.26), Arm=(.63, .03, 2.00), Elbow=(.86, .08, 1.41), Palm=(.86, -.20, .95), Thigh=(.27, .05, 1.03), Shin=(.39, -.06, .62), Foot=(.43, .05, .22), Toe=(.47, -.20, .08), ClothF=(0, -.30, .98), ClothB=(0, .36, 1.0), Board=(.47, .02, 1.02))
# The fist: down, forward to the thumb, in to the palm.
class Fist:
    def __init__(s, palm, down=(-.05, -.20, -1), size=1., over={}):
        s.w = np.asarray(palm, float); s.d = unit(down); a = V(0, -1, .1); s.a = unit(a - s.d * (a @ s.d)); s.p = np.cross(s.a, s.d); s.p = s.p if s.p[0] < 0 else -s.p; s.k = size; s.A = np.stack([s.a, s.p, s.d]); s.knuckle = [s.at(.215 - .012 * abs(i - 1.2), (1.5 - i) * .104, -.01) for i in range(4)]; s.thumb = s.at(.10, .175, .05)
    def at(s, d, a=0., p=0.): return s.w + (s.d * d + s.a * a + s.p * p) * s.k
def skeleton(places=None, left=None, fists=None):
    # places: other joints than these. left: joints of the left side that differ (its own x and all). -> bones, the two fists
    q = {**PLACES, **(places or {})}; B = {'Rig': (V(0, 0, 0), None)}; M = V(-1, 1, 1)
    for k, u in (('Hip', 'Rig'), ('Chest', 'Hip'), ('Neck', 'Chest'), ('Head', 'Neck'), ('Jaw', 'Head'), ('HornTip', 'Head')): B[k] = (V(*q[k]), u)
    for k, u in (('Arm', 'Chest'), ('Elbow', 'Arm'), ('Palm', 'Elbow'), ('Thigh', 'Hip'), ('Shin', 'Thigh'), ('Foot', 'Shin'), ('Toe', 'Foot')):
        for s in 'RL': at = V(*q[k]) if s == 'L' else V(*q[k]) * M; at = V(*(left or {}).get(k, at)) if s == 'L' else at; B[k + s] = (at, u + s if u + s in B else u)
    F = {}
    for s in 'RL':
        f = Fist(B['Palm' + s][0] * (1 if s == 'L' else M), **(fists or {}).get(s, {})); F[s] = f
        for i in range(4): B[f'Knuckle{s}{i}'] = (f.knuckle[i] * (1 if s == 'L' else M), 'Palm' + s)
        B['Thumb' + s] = (f.thumb * (1 if s == 'L' else M), 'Palm' + s)
    for k in ('ClothF', 'ClothB'): B[k] = (V(*q[k]), 'Hip')
    for s in 'RL': B['Board' + s] = (V(*q['Board']) * (1 if s == 'L' else M), 'Hip')
    return B, F
def flip(R): return [r.mirrored() for r in R]
def hand(F, q, mat='stone', seed=0, tris=420, bed=None, tall=1., fingers=4):
    # A maul: one block for the back of it, four fingers of two stones each folded under, a thumb laid across. Made for the left and mirrored by the caller.
    f = F[q]; k = f.k; A = f.A; o = []; wide = .100 * 4 / fingers
    o.append(Rock('PalmL', f.at(.105, 0, -.012), V(.205, .118, .125) * k, A, seed, 1.16, 6, .014, bed=bed, tris=int(tris * 1.7), rank=2., flakes=8, tag='palm', mat=mat))
    for i in range(4):
        z = (1., 1.12, 1.04, .84)[i] * tall; c = (1.5 - i) * .108; w = (.056, .060, .056, .050)[i]; o.append(Rock(f'KnuckleL{i}', f.at(.275, c, -.030), V(w, .078, .098 * z) * k, A, seed + 10 + i, 1.24, 6, .011, bed=bed, tris=int(tris * .55), flakes=3, rank=1.5, mat=mat, warp=.006)); o.append(Rock(f'KnuckleL{i}', f.at(.335 + .012 * (i == 1), c * .97, .066), V(w * .94, .066, .070 * z) * k, np.stack([f.a, unit(f.p - f.d * .6), unit(f.d + f.p * .6)]), seed + 20 + i, 1.26, 6, .010, bed=bed, tris=int(tris * .45), flakes=3, mat=mat, warp=.006))
    o.append(Rock('ThumbL', f.at(.175, .215, .055), V(.062, .068, .105) * k, np.stack([unit(f.a + f.d * .2), unit(f.p - f.d * .3), unit(f.d + f.p * .3 - f.a * .2)]), seed + 31, 1.26, 6, .012, bed=bed, tris=int(tris * .6), flakes=3, rank=1.5, mat=mat, warp=.006)); o.append(Rock('ThumbL', f.at(.285, .165, .125), V(.054, .056, .062) * k, np.stack([unit(f.a + f.d * .4), f.p, unit(f.d - f.a * .4)]), seed + 32, 1.28, 5, .010, bed=bed, tris=int(tris * .4), flakes=2, mat=mat, warp=.006)); return o
def foot_(B, mat='stone', seed=0, bed=None, tris=520, wide=1., long=1.):
    # A plinth with three blocks before it; flat below.
    f, t = B['FootL'][0], B['ToeL'][0]; o = V(f[0], f[1], 0); fw = unit((t - f) * (1, 1, 0)); r = V(-fw[1], fw[0], 0); r = r if r[0] > 0 else -r; A = np.stack([r, -fw, V(0, 0, 1)]); R = [Rock('FootL', o + fw * .045 * long + V(0, 0, .115), (.205 * wide, .235 * long, .135), A, seed + 40, 1.12, 6, .016, bed=bed, tris=tris, rank=2.5, flakes=9, mat=mat)]
    for i, u in enumerate((-1, 0, 1)): R.append(Rock('ToeL', o + fw * (.335 - .022 * abs(u)) * long + r * u * .138 * wide + V(0, 0, .072 + .006 * (u == 0)), (.071 * wide, .125 * long, .085), np.stack([unit(r - fw * u * .12), unit(-fw - r * u * .12), V(0, 0, 1)]), seed + 44 + i, 1.16, 6, .012, bed=bed, tris=int(tris * .5), flakes=5, mat=mat))
    for x in R: x.plane((0, 0, -1), (0, 0, .004), .1)
    return R


# ---- Kista's mark: a broken ring over a downward nail ----------------------------------------------------------------------------------------
def mark(u, v, z=1.):
    # How far a place (in units of the ring's radius times z) is from the mark: below nothing inside it.
    u, v = u / z, v / z; r = np.hypot(u, v - .35); ring = np.abs(r - 1) - .15; gap = np.abs(np.angle(np.exp(1j * (np.arctan2(v - .35, u) - .85)))) - .30; ring = np.maximum(ring, -gap); w = np.interp(v, [-2.3, -1.9, 1.15, 1.2], [.0, .12, .17, .17]); nail = np.maximum(np.abs(u) - w, np.abs(v + .55) - 1.75); head = np.maximum(np.abs(u) - .42, np.abs(v - 1.33) - .14); return np.minimum(np.minimum(ring, nail), head) * z
def carved(at, X, Z, out, what, deep, worn=.35, seed=1):
    # Something cut into the face of a stone: at its middle, X and Z along it, out of it. what(u, v) -> distance to the drawing, inside below nothing.
    at, X, Z, out = (np.asarray(x, np.float32) for x in (at, unit(X), unit(Z), unit(out)))
    def f(P, d): q = P - at; dp = deep * np.clip(1 - worn * 1.6 * smooth(fbm(P * 4.3, 2, seed), -.15, .4), .05, 1); h = q @ out; g = np.minimum(np.minimum(-what(q @ X, q @ Z), d + dp), h + dp + .022); return np.where(h > -.09, g, -1)
    return f
def several(*fs): return lambda P, d: np.max([f(P, d) for f in fs], 0)
def clasp(c, n, r=.075, bone='Hip', step=.0055, tris=1500):
    # The girdle's iron plate: the ring, broken, over the nail.
    n = unit(n); x = unit(np.cross((0, 0, 1), n)); x = x if x[0] > 0 else -x; z = np.cross(n, x); z = z if z[2] > 0 else -z; A = np.stack([x, n, z]); ex = V(1.7, .6, 2.45) * r; d = np.ceil(2 * ex / step).astype(int) + 1; U = np.stack(np.meshgrid(*[-ex[i] + np.arange(d[i]) * step for i in range(3)], indexing='ij'), -1); u, w, v = U[..., 0], U[..., 1], U[..., 2]; m = mark(u, v, r); back = np.hypot(u, v * .92) - 1.42 * r; back = smax(np.maximum(back, np.abs(w) - .008), -(np.hypot(np.abs(u) - 1.12 * r, v - .3 * r) - .10 * r), .003); f = np.minimum(back, smax(m - .003, np.abs(w - .012) - .013 - .008 * np.clip(-m / (.16 * r), 0, 1), .008)); f = f + .0016 * fbm(U.reshape(-1, 3) * 30, 3, 4).reshape(f.shape)
    p = thin('clasp', Grid(f.astype(np.float32), np.zeros(3, np.float32), step), None, tris, bone); T = lambda q: ((q - ex) @ A + c).astype(np.float32); p.v, p.hv = T(p.v), T(p.hv)
    if np.linalg.det(A) < 0: p.f = p.f[:, ::-1].copy(); 
    p.n, p.hn = (p.n @ A).astype(np.float32), (p.hn @ A).astype(np.float32); return p
def taut(bd, at, d, w, x=(1, 0, 0), n=72, lift=.004, far=.8):
    # A strap drawn tight round something lies on what stands out and bridges what does not: the hull of the section it goes round. -> places, outward
    from scipy.spatial import ConvexHull
    d = unit(d); x = unit(np.asarray(x, float) - d * (np.asarray(x, float) @ d)); y = np.cross(d, x); a = np.linspace(0, 2 * pi, n + 1)[:-1]; o = x * np.cos(a)[:, None] + y * np.sin(a)[:, None]; R = np.zeros(n)
    for g in (-w, -w * .3, w * .3, w):
        lo, hi = np.zeros(n), np.full(n, far)
        for _ in range(16): m = (lo + hi) / 2; i = bd.at(np.asarray(at) + d * g + o * m[:, None]) < 0; lo = np.where(i, m, lo); hi = np.where(i, hi, m)
        R = np.maximum(R, hi)
    q = np.stack([np.cos(a), np.sin(a)], 1) * (R + lift)[:, None]; h = q[ConvexHull(q).vertices]; h = np.vstack([h, h[:1]]); s = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(h, axis=0), axis=1))]); t = np.linspace(0, s[-1], n + 1)[:-1]; h = np.stack([np.interp(t, s, h[:, k]) for k in (0, 1)], 1); h = gaussian_filter1d(h, 1.2, axis=0, mode='wrap') * 1.004; e = np.roll(h, -1, 0) - np.roll(h, 1, 0); u = np.stack([e[:, 1], -e[:, 0]], 1); u /= np.linalg.norm(u, axis=1, keepdims=True); f = np.sign((u * h).sum()); u = u * f; return np.asarray(at) + x * h[:, :1] + y * h[:, 1:], x * u[:, :1] + y * u[:, 1:]
def hoop(P, O, d, w, t, prof=((-1, 0), (-1, .7), (-.86, 1), (0, 1.12), (.86, 1), (1, .7), (1, 0)), sag=None):
    # A band of this section along such a line.
    d = unit(d); n = len(P); D = np.zeros((n, 3)) + d if sag is None else d + np.asarray(sag)[:, None] * O; D /= np.linalg.norm(D, axis=1, keepdims=True); Q = np.stack([P + O * b * t + D * g * w for g, b in prof], 1); c = Q.shape[1]; i = np.arange(n)[:, None] * c; i1 = ((np.arange(n)[:, None] + 1) % n) * c; j = np.arange(c)[None]; j1 = (j + 1) % c; f = np.concatenate([np.stack([i + j, i + j1, i1 + j1], -1).reshape(-1, 3), np.stack([i + j, i1 + j1, i1 + j], -1).reshape(-1, 3)]); return outward(Q.reshape(-1, 3), f)
def belt(bd, z, w, t, at=(0, .05), tip=0., n=72, bow=0.):
    # -> mesh, its outer middle line, outward. tip: lower on one side; bow: lower in front.
    P, O = taut(bd, V(*at, z), (0, 0, 1), w, n=n); P = P + V(0, 0, 1) * (tip * P[:, :1] / .4 - bow * np.clip(-P[:, 1:2] / .3, -1, 1)); r = np.random.default_rng(int(z * 1000)); P[:, 2] += gaussian_filter1d(r.normal(0, .012, n), 5, mode='wrap'); return hoop(P, O, (0, 0, 1), w, t), P + O * t * 1.05, O
def girt(v):
    # The girdle gives where a thigh comes up under it.
    t = .35 * smooth(-v[:, 1], .02, .24) * smooth(np.abs(v[:, 0]), .10, .24) * smooth(v[:, 2], 1.14, .98); return {'Hip': 1 - t, 'ThighL': t * (v[:, 0] > 0), 'ThighR': t * (v[:, 0] <= 0)}
def hang(b, top, low, up='Hip'): return lambda v: {up: smooth(v[:, 2], low, top), b: 1 - smooth(v[:, 2], low, top)}
def shackle(at, d, bd, r=.028, w=.052, seed=0, bone='ElbowL', open_=(0, -1, 0)):
    # A forged cuff in two halves: a hinge on one side, an eye and a pin on the other. bd: what it lies round. -> mesh, the eye's place, the way out there
    d = unit(d); P, o = taut(bd, at, d, w, np.cross(d, (0, .3, 1)), 30, .004, .5); m = [hoop(P, o, d, w, r, ((-1, 0), (-1, .8), (-.86, 1.15), (-.62, 1.15), (-.5, .85), (.5, .85), (.62, 1.15), (.86, 1.15), (1, .8), (1, 0)))]; k = int((o @ np.asarray(open_, float)).argmax()); e = o[k]; p = P[k] + e * r; t = np.cross(d, e)
    for s in (-1, 1): m.append(solid(np.vstack([np.eye(3), -np.eye(3)]) @ np.stack([t, e, d]), [.012, .040, w * .8] * 2, p + t * s * .017 + e * .012, .005)[:2])          # the two lugs, and the pin through them
    m.append(swept([(*(p + e * .024 - t * .055), .013), (*(p + e * .024 + t * .050), .012)], 8, d)); h = (k + 15) % 30; q = P[h] + o[h] * r * .9; m.append(swept([(*(q - d * w * 1.05), .019), (*(q + d * w * 1.05), .019)], 9, o[h])); return joined(*m), p + e * .055, e


# ---- How they move ---------------------------------------------------------------------------------------------------------------------------
def steady(R, most=16.):
    # The way an elbow or a knee points may not leap from one moment to the next: where a limb goes straight or folds right up its plane is not told, and it is led across.
    # And a body that has turned right round is posed as if it had not, and then turned: a share of half a turn may go either way, and that made the joints flip.
    was = R.pose
    def pose(c):
        e = np.asarray(c.get(R.root, (0, 0, 0)), float); f = float(e[1])
        if abs(f) < 60: return was(c)
        c = dict(c); c[R.root] = (e[0], 0, e[2]); C = R.B[R.root][0] + np.asarray(c.get('Body', (0, 0, 0)), float)[:3]; Y = rz(radians(f))
        for n, l in R.limbs.items():
            if l.space or l.lock: continue
            g = R.B[l.c[-1]][0] if l.grip is None else np.asarray(l.grip, float); o = np.asarray(c.get(n, (0, 0, 0)), float)[:3]; t = np.asarray(c.get(n + '.turn', (0, 0, 0)), float)[:3]; c[n] = Y.T @ (g + o - C) + C - g; c[n + '.turn'] = (t[0], t[1] - f, t[2])
        Rs, Ts = was(c); return {k: (Y @ v if k in R.B and k != 'Rig' else v) for k, v in Rs.items()}, {k: (C + Y @ (v - C) if k != 'Rig' else v) for k, v in Ts.items()}
    R.pose = pose; old = R.clip; pairs = [l.c[:3] for l in R.limbs.values() if len(l.c) == 3]
    def clip(name, length, *a, **k):
        old(name, length, *a, **k); L, Rs, Ts, loop = R.clips[name]; n = len(Rs)
        if n < 4: return R
        for A, B, C in pairs:
            i, j, h = (R.names.index(x) for x in (A, B, C)); p = R.names.index(R.B[A][1]); S, K, E = Ts[:, i], Ts[:, j], Ts[:, h]; ax_ = E - S; ax_ = ax_ / np.maximum(np.linalg.norm(ax_, axis=1, keepdims=True), 1e-9); r = np.zeros((n, 3)); r[0] = unit(np.cross(ax_[0], (0.3, .2, 1)))
            for f in range(1, n): r[f] = between(ax_[f - 1], ax_[f]) @ r[f - 1]; r[f] = unit(r[f] - ax_[f] * (r[f] @ ax_[f]))
            o = np.cross(ax_, r); b = K - S; b = b - ax_ * (b * ax_).sum(1, keepdims=True); w = np.linalg.norm(b, axis=1); t = np.unwrap(np.arctan2((b * o).sum(1), (b * r).sum(1))); jump = np.degrees(np.abs(np.diff(t)))
            if jump.max() < most: continue
            u = t.copy()
            for _ in range(60):
                d = np.diff(u); m = radians(most) * .9; ex = np.clip(np.abs(d) - m, 0, None) * np.sign(d) * .5
                if np.abs(ex).max() < 1e-3: break
                u[:-1] += ex; u[1:] -= ex
            e = gaussian_filter1d(u - t, 1.2, mode='wrap' if loop and abs(u[-1] - u[0] - t[-1] + t[0]) < 1e-6 else 'nearest')
            for f in range(n):
                if abs(e[f]) < 1e-4: continue
                Q = axis(ax_[f], e[f]); Rs[f, i] = Q @ Rs[f, i]; Rs[f, j] = Q @ Rs[f, j]; Ts[f, j] = S[f] + Q @ (K[f] - S[f])
        return R
    R.clip = clip; return R
STRIKES = dict(
    Crush=dict(socket='KnuckleR1', damage=25, reach=2.05, time=(.746, .16, .65), cooldown=1.2, advance=.2, radius=.32, weight=1.2, stagger=1.2, push=1.6, clash=2.6),
    Backhand=dict(socket='KnuckleL1', damage=25, reach=2.05, time=(.65, .26, .573), cooldown=1.2, advance=.15, radius=.34, weight=1.1, stagger=1.2, push=2.2, clash=2.4),
    Hook=dict(socket='KnuckleL1', damage=22, reach=1.95, time=(.58, .22, .55), cooldown=1.6, advance=.2, radius=.34, weight=1., stagger=1.1, push=1.8, clash=2.2),
    Smash=dict(socket='KnuckleR1', damage=40, reach=1.95, time=(1.253, .14, .90), cooldown=5., advance=.2, radius=.7, weight=.8, stagger=2., push=2.4, blockable=False, armor=34, note='both fists into the floor'),
    Drive=dict(socket='KnuckleR1', damage=32, minimum=1.4, reach=2.7, time=(.79, .22, .72), cooldown=3., advance=.75, radius=.34, weight=1., stagger=1.5, push=3., clash=2.8, note='the whole weight behind one straight arm'),
    Gore=dict(socket='HornTip', damage=28, minimum=1.8, reach=3.8, time=(.82, .34, .80), cooldown=6., advance=2.2, radius=.5, weight=.8, stagger=1.6, push=3.6, armor=30, note='lowers the horns and runs, then tosses'),
    Stomp=dict(socket='ToeL', damage=18, reach=1.7, time=(.72, .12, .62), cooldown=4., radius=1.1, weight=.7, stagger=1.4, push=1.2, blockable=False, armor=26, note='answers whoever stays under its arms'),
    Sweep=dict(socket='KnuckleR1', damage=24, reach=1.85, time=(.60, .44, .70), cooldown=3., radius=.36, weight=1.1, stagger=1.2, push=2.4, flank=True, armor=20))
def rig(B, STRIKES, gd_=None, idle_=None, dead_=None, stoop=2, crouch=.055, floor=.20):
    k = 2.0; m = lambda *a: tuple(V(*a)); add_ = lambda a, b: tuple(np.asarray(a, float) + np.asarray(b, float)); sp = [('ClothF', (0, -.38, .5), 90, 7, 0, .7), ('ClothB', (0, .46, .5), 80, 7, 0, .7), ('BoardL', (.55, 0, .6), 120, 7, 0, .7), ('BoardR', (-.55, 0, .6), 120, 7, 0, .7)]
    gd = {'HandR': m(.06, -.26, .26), 'HandR.turn': (-34, 14, 0), 'HandL': m(-.02, -.36, .32), 'HandL.turn': (-44, -14, 0), 'Hip': (6, -10, 0), 'Chest': (8, -6, 0), 'Neck': (-2, 6, 0), 'Head': (-8, 10, 0)}; idle = {'HandR': m(.0, .02, -.02), 'HandR.turn': (0, 0, 0), 'Chest': (5, 0, 0), 'Head': (-3, 0, 0)}
    gd.update(gd_ or {}); idle.update(idle_ or {}); 
    b = Biped(B, STRIKES, 2.2, k, crouch, stoop, .9, springs=sp, guard=gd, idle=idle, arms=k, legs=k, heavy=1.7, step=.10, wide=.03, floor=floor, dead={**{'Body': m(.10, -.40, -.46), 'Hip': (76, 4, 6), 'Chest': (6, 6, 4), 'Head': (-24, 34, 8), 'HandR': m(.02, -.36, 1.10), 'HandR.turn': (-80, 0, 0), 'HandL': m(.12, -.10, .95), 'FootL': m(.04, .70, .25), 'FootR': m(-.06, .86, .26), 'HandL.turn': (-80, 0, 0)}, **(dead_ or {})}); steady(b.R); b.C = b.R.clip; b.common()
    st = b.st; B0 = V(*st['Body']); at = lambda *a: tuple(B0 + V(*a)); C = b.C
    def go(n, K, **q): C(n, b.T(n)[3], K, **q)
    a, q, e, L = b.T('Crush'); w = a * .66
    go('Crush', {'Body': {w: at(-.04, .10, .05), a + q * .6: at(.03, -.22, -.12), e + .16: at(.03, -.22, -.15)}, 'Hip': {w: (-4, -26, 0), a + q * .6: (16, 14, 0), e + .16: (18, 16, 0)}, 'Chest': {w: (-16, -26, -6), a + q * .6: (26, 20, 4), e + .16: (29, 22, 4)}, 'Neck': {w: (4, 14, 0), e: (-8, -10, 0)}, 'Head': {w: (2, 26, 0), a + q * .6: (-22, -14, 0), e + .16: (-24, -14, 0)}, 'Jaw': {w: (14, 0, 0), a: (26, 0, 0), e + .3: (4, 0, 0)}, 'HandR': {w * .5: m(-.12, .16, .60), w: m(-.05, .30, 1.12), a - .06: m(.05, .02, 1.20), a + q * .5: m(.40, -.72, .55), e: m(.44, -.66, .02), e + .18: m(.42, -.62, -.04)}, 'HandR.turn': {w: (-112, 0, 0), a - .06: (-104, 0, 0), a + q * .5: (-66, 0, 0), e: (-14, 0, 0), e + .18: (-10, 0, 0)}, 'HandL': {w: m(-.10, -.52, .50), e: m(.12, .12, .22)}, **b.stepin(a, .20)})
    a, q, e, L = b.T('Backhand'); w = a * .66
    go('Backhand', {'Body': {w: at(-.05, .06, -.05), a + q * .5: at(.03, -.18, -.08), e + .08: at(.06, -.18, -.08)}, 'Hip': {w: (6, -34, 0), a + q * .5: (8, 4, 0), e + .08: (6, 26, 0)}, 'Chest': {w: (12, -44, -4), a + q * .5: (12, 0, 0), e + .08: (6, 40, 6)}, 'Neck': {w: (0, 20, 0), e: (0, -16, 0)}, 'Head': {w: (-8, 40, 0), a + q * .5: (-8, 4, 0), e + .08: (-6, -30, 0)}, 'Jaw': {a: (24, 0, 0), e + .2: (4, 0, 0)}, 'HandL': {w: m(-.92, -.36, .46), a - .04: m(-.88, -.44, .46), a + q * .4: m(-.42, -.80, .40), a + q * .8: m(.10, -.74, .38), e + .08: m(.34, -.30, .38), e + .22: m(.26, -.14, .34)}, 'HandL.turn': {w: (-50, -96, 0), a + q * .4: (-72, -30, 0), a + q * .8: (-70, 20, 0), e + .08: (-56, 60, 0)}, 'HandR': {w: m(-.08, .16, .26), e: m(.10, .10, .24)}, **b.stepin(a, .16)})
    a, q, e, L = b.T('Hook'); w = a * .66
    go('Hook', {'Body': {w: at(.05, .06, -.04), a + q * .5: at(-.02, -.18, -.08), e + .08: at(-.05, -.18, -.09)}, 'Hip': {w: (4, 28, 0), a + q * .5: (8, -10, 0), e + .08: (8, -26, 0)}, 'Chest': {w: (4, 38, 6), a + q * .5: (14, -8, 0), e + .08: (14, -40, -5)}, 'Head': {w: (-6, -36, 0), a + q * .5: (-10, 6, 0), e + .08: (-10, 34, 0)}, 'Jaw': {a: (22, 0, 0), e + .2: (4, 0, 0)}, 'HandL': {w: m(.26, .34, .56), a - .04: m(.30, .12, .58), a + q * .4: m(.02, -.76, .52), a + q * .8: m(-.44, -.88, .46), e + .08: m(-.80, -.60, .40)}, 'HandL.turn': {w: (-60, 70, 0), a + q * .4: (-80, -10, 0), e + .08: (-70, -80, 0)}, 'HandR': {w: m(.20, -.40, .44), e: m(-.08, .10, .30)}, **b.stepin(a, .18, 'R')})
    a, q, e, L = b.T('Smash'); w = a * .72; hands = lambda g: {w * .4: m(-g * .20, -.42, .02), w: m(-g * .44, .10, 1.26), a - .05: m(-g * .46, -.14, 1.30), a + q * .5: m(-g * .46, -.78, .52), e: m(-g * .46, -.52, .0), e + .30: m(-g * .44, -.50, .0)}
    go('Smash', {'Body': {w * .4: at(0, .02, -.16), w: at(0, .10, .10), a - .05: at(0, .02, .12), e: at(0, -.26, -.28), e + .30: at(0, -.26, -.30)}, 'Hip': {w * .4: (18, 0, 0), w: (-12, 0, 0), e: (26, 0, 0), e + .3: (28, 0, 0)}, 'Chest': {w * .4: (22, 0, 0), w: (-26, 0, 0), a - .05: (-20, 0, 0), e: (34, 0, 0), e + .3: (36, 0, 0)}, 'Neck': {w: (10, 0, 0), e: (-14, 0, 0)}, 'Head': {w * .4: (-26, 0, 0), w: (16, 0, 0), e: (-34, 0, 0), e + .3: (-36, 6, 0)}, 'Jaw': {w * .5: (8, 0, 0), w: (34, 0, 0), a: (38, 0, 0), e + .3: (6, 0, 0)}, 'HandR': hands(-1), 'HandL': hands(1), **{f'Hand{g}.turn': {w * .4: (-10, 0, 0), w: (-155, 0, 0), a - .05: (-140, 0, 0), a + q * .5: (-60, 0, 0), e: (-6, 0, 0), e + .3: (-6, 0, 0)} for g in 'LR'}, **b.stepin(a, .16, 'L', e + .42)})
    a, q, e, L = b.T('Drive'); w = a * .68
    go('Drive', {'Body': {w: at(-.04, .18, -.08), a + q * .5: at(.03, -.40, -.10), e + .06: at(.03, -.42, -.12)}, 'Hip': {w: (4, -34, 0), a + q * .5: (18, 26, 0), e + .06: (18, 28, 0)}, 'Chest': {w: (6, -40, 0), a + q * .5: (18, 34, 0), e + .06: (18, 36, 0)}, 'Neck': {w: (0, 26, 0), e: (-6, -18, 0)}, 'Head': {w: (-8, 40, 0), a + q * .5: (-20, -38, 0), e + .06: (-20, -38, 0)}, 'Jaw': {w: (8, 0, 0), a: (32, 0, 0), e + .2: (4, 0, 0)}, 'HandR': {w: m(-.10, .44, .52), a - .04: m(.02, .10, .56), a + q * .45: m(.30, -1.02, .66), e + .04: m(.30, -1.00, .62), e + .22: m(.20, -.40, .40)}, 'HandR.turn': {w: (-60, 20, 0), a + q * .45: (-88, -30, 0), e + .04: (-88, -30, 0)}, 'HandL': {w: m(-.12, -.66, .56), a + q * .5: m(.14, .26, .30), e: m(.14, .26, .30)}, **b.stepin(a, .30, 'L', L - .30)})
    a, q, e, L = b.T('Gore'); w = a * .55; fl, fr = V(*st['FootL']), V(*st['FootR']); run = lambda f, p, s0: {0: tuple(f), **{t: tuple(f + V(0, y, z)) for t, y, z in p}, L: tuple(f)}
    go('Gore', {'Body': {w: at(0, .20, -.20), a: at(0, -.10, -.18), a + q * .55: at(0, -.36, -.26), e: at(0, -.34, .02), e + .15: at(0, -.24, .03)}, 'Hip': {w: (14, 0, 0), a: (30, 0, 0), a + q * .55: (34, 0, 0), e: (6, 0, 0), e + .15: (2, 0, 0)}, 'Chest': {w: (16, 0, 0), a: (32, 0, 0), a + q * .55: (34, 0, 0), e: (-14, 0, 0), e + .15: (-18, 0, 0)}, 'Neck': {w: (10, 0, 0), a + q * .55: (18, 0, 0), e: (-22, 0, 0)}, 'Head': {w: (6, 0, 0), a + q * .55: (14, 0, 0), e: (-30, 0, 0), e + .15: (-30, 8, 6)}, 'Jaw': {w: (20, 0, 0), a: (6, 0, 0), e: (30, 0, 0)}, 'HandR': {w: m(-.05, .10, .10), a: m(-.10, .40, .34), e: m(-.16, .10, .46)}, 'HandL': {w: m(.05, .02, .10), a: m(.10, .40, .34), e: m(.16, .10, .46)}, 'FootR': run(fr, ((w, 0, 0), (w + .10, -.22, .16), (w + .20, -.42, 0), (a, -.10, 0), (a + .10, .12, .10), (a + q * .7, -.10, .08), (e, -.02, 0)), 0), 'FootL': run(fl, ((w + .16, 0, 0), (a - .06, .20, .12), (a + .04, -.26, .10), (a + q * .5, -.30, 0), (e + .2, -.30, 0), (L - .2, -.14, .05)), 0)})
    a, q, e, L = b.T('Stomp'); w = a * .70
    go('Stomp', {'Body': {w: at(-.16, .06, .02), a: at(-.12, -.02, .03), e: at(.02, -.12, -.16), e + .14: at(.02, -.12, -.18)}, 'Hip': {w: (-10, -8, -9), a + q: (14, 4, 2)}, 'Chest': {w: (-2, 6, -8), a + q: (22, 0, 4)}, 'Head': {w: (14, 0, 6), a + q: (-4, 4, 0)}, 'Jaw': {w: (24, 0, 0), a: (30, 0, 0), e + .2: (4, 0, 0)}, 'FootL': {a * .22: tuple(fl), w: m(.03, -.42, .62), a - .03: m(.03, -.46, .66), a + q * .55: m(.03, -.42, .0), e + .22: m(.03, -.42, 0), L - .16: m(.04, -.28, .07)}, 'FootL.turn': {w: (-14, 6, 0), a: (-18, 6, 0), a + q * .55: (0, 6, 0)}, 'HandR': {w: m(-.24, .02, .62), a + q: m(-.10, .10, .22)}, 'HandL': {w: m(.26, .0, .66), a + q: m(.10, .10, .24)}})
    sweep(b); return b.R
def sweep(b, n='Sweep', low=.2):
    # All the way round, for whoever is behind: a mass like this does not skip about on its feet, it grinds round over them, one lightened and then the other,
    # and never faster than its hips. The arm goes out before it and is carried by the turn.
    a, q, e, L = b.T(n); st = b.st; w = a * .62; z = 2.; m = lambda *p: tuple(V(*p)); f = PchipInterpolator([0, w, a, a + q * .5, e, e + .22, L - .10, L], [0, -34, 26, 150, 276, 338, 360, 360]); T = np.linspace(0, L, 40); K = {'Hip': {float(t): (st['Hip'][0] + 6 * sin(pi * min(1, t / L * 1.2)) if t < L * .8 else st['Hip'][0], st['Hip'][1] + float(f(t)), 0) for t in T}}
    for k, ph in (('FootL', 0.), ('FootR', pi)):
        toe = V(b.B['Toe' + k[-1]][0][0], b.B['Toe' + k[-1]][0][1], 0); off = V(*st[k]); base = toe; K[k], K[k + '.turn'] = {}, {}
        for t in T: d = float(f(t)); on = smooth(np.array([d]), 12, 60)[0] * smooth(np.array([d]), 352, 320)[0]; x = radians(d) * 4 + ph; mv = d - 7.5 * on * sin(x); p = rz(radians(mv)) @ (base + off) - base; K[k][float(t)] = (p[0], p[1], .10 * on * max(0, -cos(x))); K[k + '.turn'][float(t)] = (0, st[k + '.turn'][1] + mv, 0)
    end = {**st, 'Hip': K['Hip'][float(T[-1])], 'FootL.turn': K['FootL.turn'][float(T[-1])], 'FootR.turn': K['FootR.turn'][float(T[-1])]}; B0 = V(*st['Body']); at = lambda *p: tuple(B0 + V(*p))
    b.C(n, L, {'Body': {w: at(-.03, .05, -.10), a + q * .5: at(0, 0, -.16), e: at(0, 0, -.15)}, 'Chest': {w: (12, -34, -4), a + q * .3: (14, 6, 0), e: (12, 22, 0), e + .2: (10, 12, 0)}, 'Head': {w: (-10, 26, 0), a: (-10, 24, 0), e: (-10, 14, 0)}, 'Jaw': {a: (24, 0, 0), e + .2: (4, 0, 0)}, 'HandR': {w: m(-.16, .10, .34), a: m(-.42, -.34, .52), a + q * .5: m(-.40, -.52, .54), e: m(-.30, -.56, .52), e + .2: m(-.10, -.40, .40)}, 'HandR.turn': {w: (-40, 20, 0), a: (-62, 26, 0), e: (-66, 10, 0), e + .2: (-48, 14, 0)}, 'HandL': {w: m(.02, -.30, .30), a + q * .3: m(.22, .0, .44), e: m(.20, .04, .42)}, 'HandL.turn': {w: (-40, 0, 0), a + q * .3: (-40, 0, 0), e: (-40, 0, 0)}, 'Hip': K['Hip'], **{k: K[k] for k in ('FootL', 'FootR', 'FootL.turn', 'FootR.turn')}}, end=end)
