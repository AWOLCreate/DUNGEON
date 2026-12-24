# What the two spiders share: how a leg is put together (hard tubes with pale skin between them), eyes that give the light back, the hair a spider
# has and where it has it, and how a thing on eight legs moves, whirls and dies. Bodies are their own: spider.py, broodmother.py. Metres; faces -Y.
import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'forge'))
from parts import *
import mats, pelt as pelts
from walker import *
M = lambda sg: V(sg, 1, 1)
UP = V(0, 0, 1)
S01 = lambda x: np.clip(x, 0, 1) ** 2 * (3 - 2 * np.clip(x, 0, 1))
def share(a, b, at, d, r):
    # What two bones carry between them: a before the place `at`, b beyond it, along d, over r either side.
    if a == b: return lambda v: {a: np.ones(len(v))}
    at, d = np.asarray(at, float), unit(d); return lambda v: (lambda u: {a: 1 - u, b: u})(S01(((v - at) @ d) / (2 * r) + .5))
def grid_of(s, step, soft=1.):
    # Strands are put together out of short cones: a breath over the block of distances takes their seams away.
    from scipy.ndimage import gaussian_filter
    g = s.field(step, .012); g.g = gaussian_filter(g.g, soft); return g
def shell(n, s, step, mat, faces, bone, line=None, **k):
    # A hard piece. line: (from, to): every point knows how far along it is (m['u']), so bands and wear can follow the segment.
    p = Piece.of(n, grid_of(s, step), mat, faces, bone, web=True, **k); d = (np.asarray(line[1], float) - line[0]) if line is not None else V(0, 1, 0); o = np.asarray(line[0], float) if line is not None else V(0, 0, 0); l2 = float(d @ d); e = d / max(sqrt(l2), 1e-9); p.carry = {'u': ((p.hv - o) @ d / l2).astype(np.float32), **{q: np.full(len(p.hv), x, np.float32) for q, x in zip(('dx', 'dy', 'dz'), e)}}; return p
def both(ps): return [q for p in ps for q in (p, flip(p))]
def flip(p):
    q = p.mirrored()
    if 'dx' in p.carry: q.carry = {**p.carry, 'dx': -p.carry['dx']}
    if callable(p.bone) and not isinstance(p.bone, (Sculpt,)): f = p.bone; m = V(-1, 1, 1); q.bone = lambda v: {other(b): x for b, x in f(np.asarray(v) * m).items()}
    return q
def sleeve(mat, a, b, at, d0, d1, r, long=.022, rings=7, sides=9, flat=1., folds=2, wide=(1, 0, 0), dense=1.):
    # The skin of a joint: a short bag from one tube to the next, in folds, narrower than the horn it comes out of.
    d0, d1 = unit(d0), unit(d1); q = []
    for i in range(rings): u = i / (rings - 1) * 2 - 1; p = np.asarray(at, float) + (d0 * u if u < 0 else d1 * u) * long; k = r * (1 - .10 * sin(pi * (u + 1) / 2) + .055 * cos(folds * 2 * pi * u)); q.append((*p, k, k * flat))
    p = Piece('skin', *swept(q, sides, wide), mat, share(a, b, at, d0 + d1, long * .8), dense=dense); p.carry = {'lip': np.clip(np.abs((p.hv - np.asarray(at, float)) @ unit(d0 + d1)) / long, 0, 1).astype(np.float32)}; return p
class Leg:
    # hip, knee, ankle (where the shank ends) and tip on the left side, how thick. The knee's own short segment goes with the shank.
    def __init__(s, i, h, k, t, f, w, deep=1.12, cox=.055, pat=.088, tar=.62): s.i, s.h, s.k, s.t, s.f, s.w, s.deep, s.cox, s.pat, s.tar = i, V(*h), V(*k), V(*t), V(*f), w, deep, cox, pat, tar; s.o = unit((s.k - s.h) * (1, 1, 0)); s.side = unit(np.cross(s.o, UP)); s.c = unit(s.k - s.h); s.d = unit(s.t - s.k); s.e = unit(s.f - s.t)
    def bones(s, bone, q, sg): i, m = s.i, M(sg); bone(f'Leg{i}{q}', s.h * m, 'Core'); bone(f'Shin{i}{q}', s.k * m, f'Leg{i}{q}'); bone(f'Tars{i}{q}', s.t * m, f'Shin{i}{q}'); bone(f'Foot{i}{q}', s.f * m, f'Tars{i}{q}')
    def pieces(s, mat, skin, step=.0030, much=1., fine=1.):
        i, w, o, sd = s.i, s.w, s.o, s.side; L, Sh, T = f'Leg{i}L', f'Shin{i}L', f'Tars{i}L'; out = []; s.S = {}; n = lambda x: int(x * much)
        # coxa: a stout barrel under the edge of the shield; it does not move
        a = s.h - o * s.cox - UP * .004; g = Sculpt(.006).limb('Core', [(*(a - o * .01), .024 * w, .025 * w), (*lerp(a, s.h, .45), .0315 * w, .034 * w), (*lerp(a, s.h, .80), .0300 * w, .032 * w), (*(s.h - o * .006), .0265 * w, .028 * w)], .004, wide=sd, n=12); g.line([lerp(a, s.h, .78) + sd * x * .05 + UP * .05 * (1 - abs(x)) for x in (-1, -.5, 0, .5, 1)], .004, .004, sym=False); g.line([lerp(a, s.h, .78) + sd * x * .05 - UP * .05 * (1 - abs(x)) for x in (-1, -.5, 0, .5, 1)], .004, .004, sym=False); s.S['coxa'] = g; out.append(shell('coxa', g, step, mat, n(230), 'Core', (a, s.h)))
        # trochanter and thigh: narrow at the root, bowed on top, a hood over the knee and cut away under it so that it can fold
        c = s.c; u = unit(np.cross(sd, c)); u = u if u[2] > 0 else -u; ln = np.linalg.norm(s.k - s.h); at = lambda v, up=0.: s.h + c * v * ln + u * up * w; g = Sculpt(.005); d = s.deep
        g.limb(L, [(*(s.h + c * .004), .0215 * w), (*(s.h + c * .017), .0245 * w), (*(s.h + c * .029), .0205 * w)], .002, wide=sd, n=8)
        g.limb(L, [(*at(.075), .0180 * w, .0185 * w), (*at(.14, .003), .0240 * w, .0255 * w * d), (*at(.30, .012), .0320 * w, .0385 * w * d), (*at(.50, .012), .0292 * w, .0350 * w * d), (*at(.74, .007), .0228 * w, .0268 * w * d), (*at(.90, .005), .0215 * w, .0245 * w), (*at(.965, .005), .0235 * w, .0265 * w), (*at(1.0, .006), .0215 * w, .0235 * w)], .003, wide=sd, n=26)
        g.limb(None, [(*(at(.93) - u * .034 * w), .020 * w, .022 * w), (*(at(1.06) - u * .016 * w), .026 * w, .030 * w)], .004, op=1, wide=sd)
        for z in (-1, 1): g.line([at(v, 0) + u * .05 * w + sd * z * .020 * w for v in (.16, .34, .52, .70, .84)], .0055 * w, .0036 * w, sym=False)
        g.line([at(.905) + sd * x * .04 * w + u * .05 * w * (1 - abs(x) * .7) for x in (-1, -.5, 0, .5, 1)], .004, .0030, sym=False); s.S['femur'] = g; out.append(shell('femur', g, step, mat, n(560), L, (s.h, s.k)))
        # the knee's own segment, a short horny cap, and the shank
        e = s.d; v_ = unit(np.cross(sd, e)); v_ = v_ if v_ @ (u + o) > 0 else -v_; tl = np.linalg.norm(s.t - s.k); at2 = lambda x, up=0.: s.k + e * x * tl + v_ * up * w; P = s.pat / tl; g = Sculpt(.004)
        g.limb(Sh, [(*(s.k - e * .008), .0165 * w, .0175 * w), (*at2(P * .25, .003), .0190 * w, .0215 * w), (*at2(P * .62, .004), .0205 * w, .0230 * w), (*at2(P * .92, .001), .0195 * w, .0205 * w)], .003, wide=sd, n=12); g.line([at2(P * x, 0) + v_ * .05 * w for x in (.1, .5, .9)], .004, -.0022, sym=False); s.S['patella'] = g; out.append(shell('patella', g, step, mat, n(190), Sh, (s.k, at2(P))))
        q0 = P + .022 / tl; g = Sculpt(.004); X = lambda x: q0 + (1 - .016 / tl - q0) * x
        g.limb(Sh, [(*at2(X(0)), .0165 * w, .0175 * w), (*at2(X(.07), .002), .0205 * w, .0225 * w), (*at2(X(.28), .003), .0215 * w, .0245 * w), (*at2(X(.62), .002), .0180 * w, .0200 * w), (*at2(X(.90), .001), .0155 * w, .0165 * w), (*at2(X(.97), .001), .0175 * w, .0185 * w), (*at2(X(1.)), .0160 * w, .0165 * w)], .003, wide=sd, n=24)
        for z in (-1, 1): g.line([at2(X(x)) + v_ * .04 * w + sd * z * .018 * w for x in (.12, .35, .6, .85)], .0048 * w, .0028 * w, sym=False)
        s.S['tibia'] = g; out.append(shell('tibia', g, step, mat, n(430), Sh, (at2(q0), s.t)))
        # The shank ends in a rounded lip, so that shell and skin meet along a line and not in splinters.
        c1 = at2(X(1.)) + e * .0095 * w; x_, y_ = sd, unit(np.cross(sd, e)); p = Piece('lip', *swept([(*(c1 + (x_ * cos(t) + y_ * sin(t) * 1.03) * .0118 * w), .0044 * w, .0046 * w) for t in np.linspace(0, 2 * pi, 11)[:-1]], 4, e, closed=True), mat, Sh); p.carry = {'u': np.full(len(p.hv), .945, np.float32)}; out.append(p)
        # the two last: slim, the very last a brush with claws
        f = s.e; fl = np.linalg.norm(s.f - s.t); at3 = lambda x: s.t + f * x * fl; g = Sculpt(.003); r = s.tar
        g.limb(T, [(*(s.t + f * .012), .0128 * w, .0135 * w), (*(s.t + f * .030), .0148 * w, .0160 * w), (*at3(r * .5), .0124 * w, .0134 * w), (*at3(r - .035), .0108 * w, .0114 * w), (*at3(r - .006), .0116 * w, .0120 * w)], .002, wide=sd, n=16); s.S['meta'] = g; out.append(shell('meta', g, step * .9, mat, n(270), T, (s.t, at3(r))))
        g = Sculpt(.003).limb(T, [(*at3(r + .030), .0092 * w), (*at3(r + .075), .0112 * w, .0120 * w), (*at3(r + .5 * (1 - r)), .0110 * w, .0125 * w), (*at3(.93), .0098 * w, .0110 * w), (*at3(.975), .0062 * w)], .002, wide=sd, n=14); s.S['tarsus'] = g; out.append(shell('tarsus', g, step * .9, mat, n(200), T, (at3(r), s.f)))
        # skin in every joint
        out += [sleeve(skin, 'Core', L, s.h, o, c, .0205 * w, .016, 5, wide=sd), sleeve(skin, L, Sh, s.k - v_ * .004 * w - c * .002, c, e, .0172 * w, .030, 9, wide=sd, folds=3, flat=1.05), sleeve(skin, Sh, Sh, at2(P + .011 / tl), e, e, .0149 * w, .016, 4, 9, wide=sd, folds=1), sleeve(skin, Sh, T, s.t, e, f, .0108 * w, .020, 6, 8, wide=sd), sleeve(skin, T, T, at3(r + .012), f, f, .0081 * w, .012, 4, 7, wide=sd, folds=1)]
        s.at3, s.at2, s.X, s.vv = at3, at2, X, v_; return out
    def claws(s, mat, z=1.):
        f = s.f + UP * .013; o = unit((s.f - s.t) * (1, 1, 0)); x = V(-o[1], o[0], 0); m = [swept([(*(f - s.e * .010 + x * g * .003), .0040 * z), (*(f + o * .010 * z + x * g * .005 * z + UP * .005 * z), .0038 * z), (*(f + o * .022 * z + x * g * .008 * z + UP * .001 * z), .0026 * z), (*(f + o * .029 * z + x * g * .009 * z - UP * .010 * z), .0004)], 5, UP, 6) for g in (1, -1)]; return Piece('claw', *joined(*m), mat, f'Foot{s.i}L')
    def spines(s, mat, under=((.22, .040), (.45, .046), (.68, .042), (.92, .032)), meta=((.10, .034), (.32, .036), (.54, .028)), thick=.0042, rows=(1, -1)):
        # What it pins its food with: paired, under the shank and the joint after it, each out of a little socket, lying forward.
        w = s.w; sd = s.side; m = []; q = []; one = lambda p, d, l, t, b: swept([(*(p - d * l * .12), t * 1.7), (*(p + d * t * .9), t * 1.55), (*(p + d * l * .10), t), (*(p + d * l * .55 + b * l * .3), t * .66), (*(p + d * l + b * l), t * .06)], 4, sd, cap=False)
        for x, l in under:
            for g in rows: p = s.at2(s.X(x)) + (sd * g * .013 - s.vv * .012) * w; m.append(one(p, unit(sd * g * .55 - s.vv * .75 + s.d * .85), l * w, thick * w, s.d * .2))
        for x, l in meta:
            for g in rows: p = s.at3(x) + (sd * g * .008 - s.vv * .007) * w; q.append(one(p, unit(sd * g * .6 - s.vv * .6 + s.e * .95), l * w, thick * .85 * w, s.e * .2))
        return [Piece('spine', *joined(*m), mat, f'Shin{s.i}L')] + ([Piece('spine', *joined(*q), mat, f'Tars{s.i}L')] if q else [])
    # ---- hair: which way it lies on each segment, and where a spider has it ----------------------------------------------------------------
    def coat(s, r, sides=(1, -1), dense=1., long=1., brush=True, cells=('leg', 'long', 'brush'), least=.0):
        out = []; w = s.w; sq = sqrt(w)
        for g in sides:
            m = M(g)
            for name, a, b, n, l, wd, lift in (('femur', s.h, s.k, 60, .036, .0095, .32), ('patella', s.k, s.at2(s.X(0)), 6, .024, .0080, .35), ('tibia', s.at2(s.X(0)), s.t, 50, .034, .0085, .36), ('meta', s.t, s.at3(s.tar), 24, .025, .0072, .40)):
                S_ = s.S[name]; d = unit(b - a); k = max(4, int(n * dense)); u = (np.arange(k) + r.uniform(.1, .9, k)) / k; u = u * .70 + .13; th = r.uniform(0, 2 * pi, k) if name != 'femur' else r.normal(0, 1.25, k) + pi / 2; x = unit(np.cross(d, UP)); y = np.cross(x, d); P = a + d * (u * np.linalg.norm(b - a))[:, None] + (x * np.cos(th)[:, None] + y * np.sin(th)[:, None]) * .05 * w; P, N = S_.on(P, 9); out.append(self_grow(S_, P, N, d, l * long * sq, wd * sq, lift, cells[0], r, m, segs=2, turn=.2)); k2 = max(3, int(n * .12 * dense)); i = r.permutation(len(P))[:k2]; out.append(self_grow(S_, P[i], N[i], d, l * 1.9 * long * sq, wd * 1.3 * sq, .95, cells[1], r, m, segs=2, turn=1.2))
            if brush:          # the pad it grips smooth stone with
                S_ = s.S['tarsus']; a, b = s.at3(s.tar + .05), s.at3(.97); d = unit(b - a); k = 22; u = np.linspace(.02, .98, k); th = r.uniform(0, 2 * pi, k); x = unit(np.cross(d, UP)); y = np.cross(x, d); P = a + d * (u * np.linalg.norm(b - a))[:, None] + (x * np.cos(th)[:, None] + y * np.sin(th)[:, None]) * .03; P, N = S_.on(P, 9); out.append(self_grow(S_, P, N, d, .021 * sq, .017 * sq, .55, cells[2], r, m, segs=2))
        return out
def self_grow(body, P, N, d, long, wide, lift, cell, r, m=None, segs=3, turn=.35, droop=.08, tip=.7, cols=1, name='hair', curl=.12, clear=.001, **more):
    way = (lambda P, N: np.broadcast_to(d, P.shape)) if not callable(d) else d; g = pelts.grow(body, P, N, way, long, wide, lift=lift, droop=droop, curl=curl, segs=segs, cols=cols, cell=cell, name=name, clear=clear, arch=.18, seed=int(r.integers(1 << 16)), tip=tip, turn=turn, **more)
    if m is not None and m[0] < 0: q = np.array(m, np.float32); g['v'] = g['v'] * q; g['n'] = g['n'] * q; g['root'] = g['root'] * m; g['f'] = g['f'][:, ::-1].copy()
    return g
def feather(H, cells, deep=.35, wide=2, seed=3):
    # Hairs do not all leave the skin on one line: the root of every card is let in, strand by strand, so that no straight edge shows.
    r = np.random.default_rng(seed); h, w = H['a'].shape
    for c in cells:
        for u0, u1 in H['at'][c]:
            x0, x1 = int(u0 * w), int(u1 * w); n = (x1 - x0) // wide + 1; t = (r.random(n) ** 1.6 * deep * h).astype(int); e = np.abs(np.linspace(-1, 1, n)) ** 3 * deep * h * .6
            for i in range(n): H['a'][:int(t[i] + e[i]) + 4, x0 + i * wide:min(x1, x0 + (i + 1) * wide)] = 0
    return H
# ---- What it is made of --------------------------------------------------------------------------------------------------------------------
def horn(dark, mid, light, ring=None, gloss=.40, base=.020, dust='6b6257', dustful=.35, wear=.5, k=1., fuzz=.0, down='4a382a', band=(.20, .05, .86, .97), flash=None):
    # fuzz: how much short hair is painted along the segment, thick in the middle of it and gone at its ends, of the colour down. band: where the pale rings at
    # its two ends stop and begin. flash: a colour the underside has, which shows when the leg is lifted.
    # Shell: hard, dark, with one soft broad gleam. ring: how pale the root of every segment is. Pits where bristles stand; scuffed where it is knocked.
    dark, mid, light, dust, down = (mats.H3(c) for c in (dark, mid, light, dust, down)); fl = mats.H3(flash) if flash else None
    def f(m):
        P, N, cv = m['P'], m['N'], m['cv']; u = m.get('u', np.full(len(P), .5, np.float32)); big, n = fbm(P * 6 / k, 3, 1 + m['seed'] % 5), fbm(P * 34 / k, 3, 2); c = mix(dark, mid, np.clip(.42 + big * .9 + n * .18, 0, 1)); b = smooth(u + n * .03, band[0], band[1]) + smooth(u + n * .02, band[2], band[3]) * .6; c = mix(c, light * (1 + .5 * big + .5 * n)[:, None], np.clip(b * (ring if ring is not None else .5), 0, .8)); e = mats.edge(m, .15, .9); sc = smooth(fbm(P * (55 / k), 3, 7), .12, .42); c = mix(c, light * .9, np.clip(e * .38 * wear + e * sc * .4 * wear, 0, .7)); pr = cells(P * 330 / k, 6)[0]; pit_ = smooth(pr, .22, .06) * smooth(n, -.35, .1); lay = smooth(N[:, 2], .35, .95) * smooth(fbm(P * 13 / k, 4, 9), -.10, .35) * dustful; c = mix(c, dust, lay * .6); c = mix(c, dark * .35, np.clip(mats.pit(m, .15, .9) * .55 + mats.grime(m, .30) + pit_ * .5, 0, .85)); low = smooth(P[:, 2], .07 * k, .0) * .5; c = mix(c, dust * .8, low); H = (.00035 * n - .00050 * pit_ + .00022 * fbm(P * 150 / k, 2, 4)) * k; ro = np.clip(gloss + .10 * n + .30 * lay + .18 * low + .12 * sc * e + .10 * mats.pit(m), .22, .95)
        if fl is not None: q = smooth(N[:, 2] + .15 * n, .10, -.35) * smooth(u, .10, .22) * smooth(u, .92, .80); c = mix(c, fl * (1 + .5 * n)[:, None], q * .85)
        if ring is not None: lip = np.maximum(smooth(u, .035, .0), smooth(u, .972, 1.)); c = mix(c, light * .42, lip * .7)          # the shell thins out into the skin
        if fuzz and 'dx' in m and len(P) > 4000:
            D = np.stack([m['dx'], m['dy'], m['dz']], 1); t = cKDTree(P[::7]); way = lambda A, B: D[::7][t.query(A)[1]]; hh, tn, ut = pelts.hairs(P, N, way, long=.020 * k, wide=.0019 * k, thick=2.2, most=12, seed=4, swirl=.35); thickly = np.clip(smooth(u, .06, .24) * smooth(u, .94, .80) * np.clip(.75 + 1.1 * fbm(P * 11 / k, 3, 13), 0, 1) * fuzz * (1 - .5 * lay), 0, 1); on = (hh > 0) * thickly; c = mix(c, down * np.clip(.75 + .45 * tn + .7 * ut - .25, .25, 2.)[:, None], on * .85); H = H + .00045 * k * hh * thickly; ro = np.clip(ro + .28 * on, .2, .92)
        return dict(col=c, rough=ro, H=H)
    return f
def membrane(col='b58f6c', deep='6e4636', wet=.12):
    # Between the shells: pale, matt, in fine folds, dark at the bottom of each.
    col, deep = mats.H3(col), mats.H3(deep)
    def f(m): P = m['P']; n = fbm(P * 60, 3, 2); w = fbm(P * 240, 2, 3); lip = m.get('lip', np.zeros(len(P), np.float32)); c = mix(col, deep, np.clip(.30 + n * .6 + mats.pit(m, .0, .5) * .7 + mats.grime(m, .7) + .55 * smooth(lip + .10 * n, .30, .75), 0, .95)); return dict(col=c, rough=np.clip(.68 - wet + .1 * n, .3, .9), H=.0003 * w)
    return f
def fangs(z0, z1, dark='0d0808', tip='5e2418'):
    def f(m): P = m['P']; g = fbm(P * (260, 260, 60), 3, 2); return dict(col=mix(mats.H3(dark), mats.H3(tip), smooth(P[:, 2], z1, z0) * .85 + .05 * g), rough=np.clip(.20 + .12 * g + .25 * mats.pit(m), .1, .8), H=.00014 * g)
    return f
def eyeshine(C_, D_, R_, deep='0a0907', shine='8f9a52', back=.8):
    # A black bead with a mirror a long way down: it gives back what light falls on it and has none of its own.
    C_, D_, R_ = np.asarray(C_, float), np.asarray(D_, float), np.asarray(R_, float); deep, shine = mats.H3(deep), mats.H3(shine)
    def f(m): i = ((m['P'][:, None] - C_[None]) ** 2).sum(2).argmin(1); c = (m['N'] * D_[i]).sum(1); a = np.degrees(np.arccos(np.clip(c, -1, 1))); q = smooth(a, 40, 8) * (R_[i] > .009); return dict(col=mix(deep, shine, q * .8), rough=.05 + .10 * smooth(a, 62, 88), metal=q * back, H=0 * c)
    return f
# ---- How it moves --------------------------------------------------------------------------------------------------------------------------
def hinge(X, n):
    # How far a turn goes about this axis (radians, either way).
    v = V(X[2, 1] - X[1, 2], X[0, 2] - X[2, 0], X[1, 0] - X[0, 1]) @ unit(n); return atan2(v, float(np.trace(X)) - float(unit(n) @ X @ unit(n)))
def curling(R, legs, root='Core', angles=(-34, -128, -196), extra=None):
    # A dead spider's legs have no muscle to open them: they close of themselves over the breastplate. Control 'curl' (0..1; 'curl<leg>' for one of
    # them): from where the feet were to that, turned about each leg's own hinge.
    inner = R.pose; A = {}
    for l in legs:
        for q, sg in (('L', 1), ('R', -1)): A[l.i, q] = (l.o * M(sg), [R.B[b + str(l.i) + q][0] for b in ('Leg', 'Shin', 'Tars', 'Foot')])
    def pose(c):
        # Turned right round, its legs are solved as if it had not turned, and all of it is turned afterwards: a hip never finds itself back to front.
        c = extra(c) if extra else c; y = float(np.asarray(c.get(root, (0, 0, 0)), float)[1]); c = dict(c)
        if abs(y) > 1e-6:
            Z = rz(radians(-y)); near = max(-30, min(30, y)); b0 = R.B[root][0]; c[root] = np.asarray(c[root], float) * (1, 0, 1); c['Body'] = Z @ (b0 + np.asarray(c.get('Body', (0, 0, 0)), float)[:3]) - b0
            for n, l in R.limbs.items(): g = np.asarray(l.grip, float); c[n] = Z @ (g + np.asarray(c.get(n, (0, 0, 0)), float)[:3]) - g; c[n + '.turn'] = np.asarray(c.get(n + '.turn', (0, 0, 0)), float) - (0, near, 0)
        Rs, Ts = inner(c)
        if abs(y) > 1e-6: Z = Z.T; Rs = {n: Z @ x if n != 'Rig' else x for n, x in Rs.items()}; Ts = {n: Z @ x if n != 'Rig' else x for n, x in Ts.items()}
        w0 = c.get('curl', (0, 0, 0))
        for (i, q), (o, J) in A.items():
            w, tk = np.asarray(c.get(f'curl{i}{q}', w0), float)[:2]
            if w <= 1e-4: continue
            n = [b + str(i) + q for b in ('Leg', 'Shin', 'Tars', 'Foot')]; g = (angles(i, q) if callable(angles) else angles); g = [x + (y_ - x) * tk for x, y_ in zip(g, (-78, -196, -232))]; Rp = Rs[root]; ax = np.cross(o, UP); T = Ts[n[0]]
            for j in range(3):
                d = unit(J[j + 1] - J[j]); a0 = atan2(d[2], d @ o); a = radians(g[j]) - a0; X = Rp.T @ Rs[n[j]]; now = hinge(X, ax); Q = Rp @ part(X @ axis(ax, -now), 1 - w) @ axis(ax, now * (1 - w) + a * w); Rs[n[j]] = Q; Ts[n[j]] = T; T = T + Q @ (J[j + 1] - J[j])
            Rs[n[3]] = part(Rs[n[2]] @ Rs[n[3]].T, w) @ Rs[n[3]]; Ts[n[3]] = T
        return Rs, Ts
    R.pose = pose; return R
class Clips(dict):
    # Clips a creature has made for itself are not made over by those who come after (lively.py). Kept and sent on as a plain book.
    own = ()
    def __setitem__(s, k, x): dict.__setitem__(s, k, x) if k not in s.own or k not in s else None
    def __reduce__(s): return dict, (dict(s),)
def sidling(R, order, speeds, T, duty, lift, base, w, k):
    # Sideways and backwards on the same footfalls as its walk: every foot goes under it as fast as the floor does, and the last moment is the first.
    for n, vel in (('StrafeL', V(speeds[0], 0, 0)), ('StrafeR', V(-speeds[0], 0, 0)), ('Back', V(0, speeds[1], 0))):
        def f(u, vel=vel):
            c = {}
            for foot, ph in order.items():
                x = (u - ph) % 1.; st = vel * T * duty
                if x < duty: g = x / duty; p = st * (.5 - g)
                else: g = (x - duty) / (1 - duty); e = .25 * g + .75 * g * g * (3 - 2 * g); p = st * (e - .5) + UP * lift * sin(pi * g ** .85) ** 1.1
                c[foot] = p
            c['Body'] = V(0, 0, -.008 * k * (1 + wave(u, 2))); c['Core'] = V(-vel[1] * 1.2, 0, vel[0] * 1.6); return c
        R.clip(n, T, None, f, loop=True, base=base)
def fallen(w, z, claw, side=1, drop=.19, nod=3., lean=23., tail=(24, -8, 4), fore=(.10, -.16), up_=(.10, .02, .50), head=(6, 7, 0), jaws=(-34, -26), down=(.16, -.10), **q):
    # A spider whose blood pressure has failed it: a leg opens by being pumped full, and now the pump has stopped on one side. That side lies flat out,
    # the breastplate is on the floor, the head hangs and the jaws stand open; the belly sticks up behind and shakes (tail). head: how it hangs; up_: where
    # the other foreleg paws the air, None: it has fallen too and lies (down) in front.
    a, b = 'LR' if side > 0 else 'RL'; far = V(fore[0] * side, fore[1], 0) * z; k = w.k; j0, j1 = jaws
    pose = {'Skull': (head[0], head[1] * side, head[2] * side), 'Abdomen': (tail[0], tail[1] * side, tail[2] * side), 'ChelL': (j0, 16, 0), 'ChelR': (j1, -12, 0), 'ClawL': claw(-26), 'ClawR': tuple(V(*claw(-20)) * (1, -1, -1)), 'PalpL': (-4, 24, 0), 'PalpR': (6, -14, 0)}
    stir = {'Skull': {.26: (-9, 0, -4 * side), .40: (2, 5 * side, 2 * side), .66: (-5, -6 * side, 0)}, 'Abdomen': {.18: (5, 6, 0), .30: (-3, -8, 0), .42: (4, 5, 2), .66: (-3, -4, 0), .84: (3, 3, 0)}, 'ChelL': {.2: (-8, 0, 0), .45: (4, 0, 0), .7: (-6, 0, 0)}, 'ChelR': {.3: (-8, 0, 0), .55: (3, 0, 0), .8: (-4, 0, 0)}, 'PalpL': {.3: (-20, 0, 0), .5: (-4, 0, 0)}, 'PalpR': {.4: (-14, 0, 0), .62: (-3, 0, 0)}}
    p = w.posture(side, drop * z / k, nod, lean, **{**dict(give=.24, keep=.0, slip=.16, sink=(.04 * side, .06)), **q}); p['pose'].update(pose); p['pose'][f'Foot0{a}'] = tuple(V(*p['pose'][f'Foot0{a}']) + far); p['stir'].update(stir)
    n = f'Foot0{b}'
    if up_ is None:          # both have fallen. The one that still has strength drags itself in, slips and lies again.
        p['pose'][n] = tuple(V(-down[0] * side, down[1], 0) * z); p['stir'][n] = {.10: (0, 0, 0), .22: V(.07 * side, .07, .10) * z, .32: V(.09 * side, .12, 0) * z, .42: V(.01 * side, .0, 0) * z, .58: (0, 0, 0), .68: V(.04 * side, .03, .05) * z, .80: (0, 0, 0)}; return p
    # On the other side the foreleg finds no floor: it stands up in the air, half shut, and paws.
    at = V(-up_[0] * side, up_[1], up_[2]) * z; p['pose'][n] = tuple(at); p['pose'][n + '.turn'] = (30, 0, 0); p['stir'][n] = {.14: V(.05 * side, -.06, .06) * z, .30: V(-.07 * side, .04, -.10) * z, .44: V(.02 * side, -.05, .03) * z, .60: V(-.04 * side, .03, -.08) * z, .80: V(.03 * side, -.03, .04) * z}; return p
def prowl(B, legs, S, speed, z, k, dead, st={}, rest={}, walk=(.60, .085, 20, .44), run=(.52, .11, 26, .33), heavy=1., bob=.6, low=-.075, big=False, angles=None, order=None, feet=None, slow=(2.75, 1.25), dying={}, tight=1., aside=(2.2, 2.0), fold=False, extra=None, heft=1., broken=None):
    # broken: how it lies while its posture is broken, over what is said below.
    # The ways of a spider. z: how large it is over the hunter, for the reach of its blows; k: how high it stands. dead: how it lies.
    f = lambda *a: V(*a) * z; o = lambda *a: tuple(f(*a)); tip = {f'Foot{l.i}{q}': l.f * M(sg) for l in legs for q, sg in (('L', 1), ('R', -1))}
    limbs = {f'Foot{l.i}{q}': Limb(f'Leg{l.i}{q}', f'Shin{l.i}{q}', f'Tars{l.i}{q}', f'Foot{l.i}{q}', grip=l.f * M(sg), follow=.55, fold=34, pole=unit(UP + l.o * M(sg) * .25)) for l in legs for q, sg in (('L', 1), ('R', -1))}
    claw = (lambda x: (max(-14, min(52, (x + 32) * 1.1)), 0, 0)) if fold else lambda x: (x * .5, 0, max(-14, min(62, (x + 30) * 1.15)))                                   # how far the fangs are folded in, from how far the jaws are lifted
    st = {'Body': o(0, .02, -.035), 'Core': (-5, 0, 0), 'Skull': (-4, 0, 0), 'Abdomen': (5, 0, 0), 'ChelL': (-14, 4, 0), 'ChelR': (-14, -4, 0), 'ClawL': claw(-16), 'ClawR': tuple(V(*claw(-16)) * (1, -1, -1)), 'PalpL': (-10, 6, 0), 'PalpR': (-10, -6, 0), 'Foot0L': o(-.06, .01, 0), 'Foot0R': o(.06, .01, 0), **st}
    rs = {q: (0, 0, 0) for q in st}; rs.update({'Body': o(0, 0, low), 'ClawL': (46, 0, 0) if fold else (0, 0, 40), 'ClawR': (46, 0, 0) if fold else (0, 0, -40), 'ChelL': (-4, 0, 0), 'ChelR': (-4, 0, 0)}); rs.update(rest); angles = angles or (lambda i, q: (lambda e: (6 + 16 * e, -150 - 9 * e + 3 * i, -214 - 14 * e))(((i * 37 + (q == 'R') * 53) % 100) / 50 - 1)); R = curling(Rig(B, limbs, [], 'Core', st), legs, angles=angles, extra=extra)
    four = order or {f'Foot{i}{q}': ((i % 2) * .5 + (q == 'R') * .5 + i * .035) % 1 for i in range(4) for q in 'LR'}
    end = {'ChelL': (-24, 8, 0), 'ChelR': (-24, -8, 0), 'ClawL': (8, 0, 0) if fold else (0, 0, 8), 'ClawR': (8, 0, 0) if fold else (0, 0, -8), 'PalpL': (18, 10, 0), 'PalpR': (22, -4, 0), **{f'curl{i}{q}': (tight, 0, 0) for i in range(4) for q in 'LR'}, **dead}; roll_ = {**{f'curl{i}L': {.16 + .03 * i: (0, 0, 0), .40: (.75, 1, 0), .62: (1, 1, 0), .92 + .02 * i: (tight, 0, 0)} for i in range(4)}, **{f'curl{i}R': {.22 + .05 * i: (0, 0, 0), .58 + .04 * i: (.7, .3, 0), .90 + .03 * i: (tight, 0, 0)} for i in range(4)}}
    w = Walker(R, S, speed, k * z, 'Core', 'Skull', (four, walk[0], walk[1] * z, walk[2], walk[3]), (four, run[0], run[1] * z, run[2], run[3]), ('Foot0L', 'Foot0R'), jaw='ChelL', tail=(), rest=rs, dead=end, fall={'Body': {.40: o(0, .05, .02), .56: o(.02, .05, .06), .70: o(.03, .05, -.06)}, **roll_, **dying}, heavy=heavy, bob=bob, roll=.7, gape=-1.2, look=.45, broken=lambda w: fallen(w, z, claw, **(broken or {}))); w.common(); C, go, st_ = R.clip, w.go, R.stance; v = w.v
    jaws = lambda ks: {'ChelL': ks, 'ChelR': {t: (x[0], -x[1], x[2]) for t, x in ks.items()}, 'ClawL': {t: claw(x[0]) for t, x in ks.items()}, 'ClawR': {t: tuple(V(*claw(x[0])) * (1, -1, -1)) for t, x in ks.items()}}; opn, shut = (-34, 12, 0), (18, -3, 0); B_ = lambda *a_: tuple(V(*st_['Body']) + f(*a_) * heft)
    up = lambda sg, x, y, h: tuple(f((x - .06) * sg, y + .01, h)); up1 = lambda sg, x, y, h: v('Foot1' + 'LR'[sg < 0], f(x * sg, y, h)); two = (('L', 1), ('R', -1))
    # Every blow is told by a change of outline that shows from in front. Bite: the front of it stands up and both forelegs go up, close together, over the
    # open jaws. Lash (below): it sinks back, belly up behind, and throws the forelegs wide to both sides.
    a, q, e, L = w.T('Bite'); hb, fw = (.62, -.28) if big else (.56, -.27)
    go('Bite', {'Body': {a * .55: B_(0, .15, .12), a * .85: B_(0, .15, .13), a + q * .35: B_(0, fw, .0), e + .06: B_(0, fw, -.03)}, 'Core': {a * .55: (-30, 0, 0), a * .85: (-32, 0, 0), a + q * .35: (8, 0, 0), e + .06: (10, 0, 0)}, 'Skull': {a * .55: (6, 0, 0), a * .85: (8, 0, 0), a + q * .35: (6, 0, 0)}, 'Abdomen': {a * .55: (24, 0, 0), a + q: (-6, 0, 0)}, **jaws({a * .55: opn, a * .9: (-44, 16, 0), a + q * .2: (-40, 14, 0), a + q * .6: shut, e + .12: shut}), 'PalpL': {a * .6: (-34, 22, 0), e: (6, 4, 0)}, 'PalpR': {a * .6: (-34, -22, 0), e: (6, -4, 0)},
        **{'Foot0' + c: {a * .12: v('Foot0' + c), a * .60: up(s, .06, .22, hb + .10), a * .88: up(s, .04, .16, hb + .14), a + q * .4: up(s, -.12, -.12, .0), L - .16 + d: up(s, -.12, -.12, .0), L - .08 + d: up(s, -.05, -.05, .05)} for (c, s), d in zip(two, (0, .03))}})
    a, q, e, L = w.T('Stab')
    go('Stab', {'Body': {a * .65: B_(.03, .10, .06), a + q * .4: B_(-.03, -.12, -.02), e + .05: B_(-.03, -.12, -.03)}, 'Core': {a * .65: (-14, -12, 4), a + q * .4: (4, 12, -2), e + .05: (4, 12, 0)}, 'Foot0R': {a * .25: v('Foot0R'), a * .65: up(-1, -.20, .26, .52), a - .03: up(-1, -.24, .16, .56), a + q * .5: up(-1, -.50, -.26, .12), e: up(-1, -.50, -.28, .08), e + .16: up(-1, -.30, -.06, .14), L - .08: v('Foot0R')}, **jaws({a: opn, e + .1: (-10, 4, 0)}), 'Abdomen': {a * .65: (12, 6, 0), a + q: (-4, -6, 0)}})
    a, q, e, L = w.T('Flurry'); hits = np.linspace(a + .02, e - .06, 4); K_ = {c: {a * .2: v('Foot0' + c), a * .7: up(s, -.20, .24, .50)} for c, s in two}
    for i, t in enumerate(hits): c, d = 'RL'[i % 2], 'LR'[i % 2]; sg = 1 if c == 'L' else -1; K_[c][t + .05] = up(sg, -.46, -.18, .14); K_[d][t + .05] = up(-sg, -.20, .18, .52)
    for c, s in two: K_[c][L - .16] = up(s, -.12, .04, .16)
    go('Flurry', {'Foot0L': K_['L'], 'Foot0R': K_['R'], 'Body': {a * .7: B_(0, .10, .06), a: B_(0, -.02, .05), e: B_(0, -.16, .03), e + .1: B_(0, -.12, 0)}, 'Core': {a * .7: (-18, 0, 0), **{t + .05: (-8, 9 * (1 if i % 2 == 0 else -1), 0) for i, t in enumerate(hits)}}, **jaws({a * .7: opn, a + q * .3: (-12, 4, 0), a + q * .6: opn, e: (-10, 4, 0)}), 'Abdomen': {a: (14, 0, 0)}})
    a, q, e, L = w.T('Slam')
    go('Slam', {'Body': {a * .7: B_(0, .16, .16), a - .04: B_(0, .10, .18), e: B_(0, -.12, -.10), e + .16: B_(0, -.12, -.12)}, 'Core': {a * .7: (-38, 0, 0), a - .04: (-36, 0, 0), e: (12, 0, 0), e + .16: (13, 0, 0)}, 'Abdomen': {a * .7: (30, 0, 0), e: (-8, 0, 0)}, 'Skull': {a * .7: (12, 0, 0), e: (-14, 0, 0)}, **jaws({a * .5: opn, e: (-20, 8, 0)}), **{f'Foot0{c}': {a * .25: v('Foot0' + c), a * .7: up(s_, -.16, .28, .80), a - .04: up(s_, -.14, .16, .84), e - .02: up(s_, -.36, -.25, .0), e + .22: up(s_, -.36, -.25, .0), L - .1: up(s_, -.15, -.04, .08)} for c, s_ in two}, **{f'Foot1{c}': {a * .35: v('Foot1' + c), a * .7: up1(s_, -.30, -.06, .50), a - .04: up1(s_, -.30, -.12, .52), e: up1(s_, -.26, -.20, .0), e + .24: up1(s_, -.26, -.20, 0), L - .08: up1(s_, -.1, -.08, .07)} for c, s_ in two}})
    a, q, e, L = w.T('Lash'); u = a - .12; air = lambda n, i, sg: {u - .06: v(n), u + .06: v(n, f(-.10 * sg, .10 if i > 1 else -.02, .16)), a + q * .4: v(n, f(-.16 * sg, -.06 if i < 2 else .16, .30 if i < 2 else .14)), e + .02: v(n)}
    wd = .34 if big else .26; hz = .34 if big else .46
    go('Lash', {'Body': {u * .6: B_(0, .20, -.09), u - .03: B_(0, .22, -.11), a + q * .3: B_(0, -.10, .26), e: B_(0, -.14, .0), e + .10: B_(0, -.10, -.10)}, 'Core': {u * .6: (-4, 0, 0), u: (-2, 0, 0), a: (-24, 0, 0), e: (10, 0, 0), e + .1: (6, 0, 0)}, 'Abdomen': {u * .35: (14, 9, 0), u * .6: (44, -7, 0), u * .85: (50, 5, 0), a: (24, 0, 0), e: (-10, 0, 0)}, 'Skull': {u * .6: (-8, 0, 0), a: (-12, 0, 0), e: (4, 0, 0)}, **jaws({u: (-30, 12, 0), a: (-42, 14, 0), e - .04: (-42, 14, 0), e + .03: shut, e + .2: shut}),
        **{f'Foot{i}{c}': air(f'Foot{i}{c}', i, s) for i in (1, 2, 3) for c, s in two}, **{f'Foot0{c}': {.04: v('Foot0' + c), u * .58: up(s, wd, .22, hz), u * .8: up(s, wd + .06, .16, hz + .06), u + .02: up(s, wd, .10, hz), a + q * .45: up(s, -.12, -.16, .34), e + .02: up(s, -.10, -.12, .0), e + .2: up(s, -.10, -.12, .0), L - .12: up(s, -.03, -.05, .08), L - .02: v('Foot0' + c)} for c, s in two}})
    a, q, e, L = w.T('Venom')
    go('Venom', {'Body': {a * .7: B_(0, .14, .10), a: B_(0, .06, .10), a + q * .5: B_(0, -.08, .05), e: B_(0, -.06, .03)}, 'Core': {a * .7: (-26, 0, 0), a + q * .3: (-6, 0, 0), e: (-4, 0, 0)}, 'Abdomen': {a * .5: (26, 0, 0), a: (34, 0, 0), a + q * .5: (4, 0, 0), e: (0, 0, 0)}, 'Skull': {a * .7: (-6, 0, 0), a + .04: (4, 0, 0), a + q * .5: (2, 12, 0), e: (2, -12, 0)}, **jaws({a * .6: (-30, 10, 0), a: (-46, 16, 0), e: (-46, 16, 0), e + .15: (-10, 4, 0)}), **{f'Foot0{c}': {a * .3: v('Foot0' + c), a * .75: up(s_, .04, .14, .56), a: up(s_, .06, .10, .54), e: up(s_, .06, .10, .50), L - .1: up(s_, 0, .04, .12)} for c, s_ in two}})
    # Round on whoever is behind: two short hops with the whole body turning in them. In the air the feet go round with it, drawn in, the hindmost
    # flung out at whoever is there; between them they touch.
    a, q, e, L = w.T('Whirl'); ang = [(0, 0), (a * .7, -24), (a + q * .5, 180), (e, 300), (L - .1, 360), (L, 360)]; t0, t1 = a * .7, L - .1; tm = a + q * .62; tt = np.arange(t0, t1 + 1e-6, 1 / 30); turned_ = PchipInterpolator([x for x, _ in ang], [y for _, y in ang]); F_ = {}
    for i in range(4):
        for c, sg in two:
            n = f'Foot{i}{c}'; at = tip[n] + V(*st_.get(n, (0, 0, 0))); ks = {0.: tuple(v(n))}; lag = .010 * i; back = rz(radians(-24)) @ at
            ks[t0 * .55] = tuple((at + back) / 2 - tip[n] + UP * .06 * z)
            for t in tt:
                g = float(turned_(min(t1, max(t0, t - lag)))); h1 = sin(pi * min(1, max(0, (t - t0) / (tm - t0)))); h2 = sin(pi * min(1, max(0, (t - tm) / (t1 - tm)))); h = max(h1, h2); out = 1 + (.14 if i == 3 else -.16) * h; ks[float(t)] = tuple(rz(radians(g)) @ (at * V(out, out, 1)) - tip[n] + UP * z * h * (.20 if i == 3 else .13))
            ks[L] = tuple(v(n)); F_[n] = ks
    go('Whirl', {**F_, 'Core': {float(t): (st_['Core'][0] + 5 * sin(pi * (t - t0) / (t1 - t0)), float(turned_(t)), 0) for t in [0, *tt, L]}, 'Body': {a * .6: B_(0, 0, -.07), (t0 + tm) / 2: B_(0, 0, .09), tm: B_(0, 0, -.03), (tm + t1) / 2: B_(0, 0, .06), t1: B_(0, 0, -.05)}, 'Abdomen': {a: (10, -14, 0), a + q * .5: (18, -16, 0), e: (10, 10, 0)}, **jaws({a: opn, e: (-10, 4, 0)})}, end={**st_, 'Core': (st_['Core'][0], 360, 0)})
    if 'Brood' in S:
        a, q, e, L = w.T('Brood'); go('Brood', {'Body': {a * .4: B_(0, .04, -.10), a: B_(0, .02, .10), a + q * .5: B_(0, .02, -.04), e: B_(0, .02, .06)}, 'Core': {a * .4: (10, 0, 0), a: (-20, 0, 0), e: (-12, 0, 0)}, 'Abdomen': {a * .4: (-12, 0, 0), a - .1: (24, 0, 0), a + q * .25: (14, 10, 8), a + q * .5: (26, -10, -8), a + q * .75: (14, 8, 6), e: (22, 0, 0)}, **jaws({a: (-42, 14, 0), e: (-42, 14, 0)}), **{f'Foot0{c}': {a * .4: v('Foot0' + c), a: up(s_, .10, .08, .60), e: up(s_, .10, .08, .56), L - .1: up(s_, 0, 0, .10)} for c, s_ in two}})
    sidling(R, four, aside, .44 * heavy, .58, .09 * z, st_, w, w.k); R.clips = Clips(R.clips); R.clips.own = ('StrafeL', 'StrafeR', 'Back'); return R
