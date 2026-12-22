# The statue's head: three faces cut from one block, hair in locks as a mason leaves them, and the halo. It is a piece by itself: it is the one thing about
# the statue that can be turned while the rest of it stays as it was.
from figure import *
from flesh import Chisel
import stuff, kit
AWAKE = {**{k: v for k, v in FACE.items() if 'slit' not in k}, E_ + 'eye-left-opened-up': 1.15, E_ + 'mouth-corner-puller': 1.25, E_ + 'mouth-open': .16, E_ + 'eyebrows-left-inner-up': .5, E_ + 'eyebrows-left-extern-up': .5, 'cheek/l-cheek-volume-decr': .5, 'eyes/l-eye-scale-incr': .6}
HOWL = {**{k: v for k, v in FACE.items() if 'slit' not in k}, E_ + 'eye-left-opened-up': 1.3, E_ + 'mouth-open': 1.55, E_ + 'eyebrows-left-inner-up': 1.2, E_ + 'nose-left-elevation': .7, 'cheek/l-cheek-volume-decr': 1.7, 'cheek/l-cheek-inner-decr': 1.2, 'cheek/l-cheek-bones-incr': 1.2, 'eyes/l-eye-scale-incr': 1.1, 'eyes/l-eye-bag-incr': 1., 'head/head-age-incr': .6, 'mouth/mouth-scale-horiz-incr': .3, 'chin/chin-height-incr': .6}


# ---- Stone -------------------------------------------------------------------------------------------------------------------------------------------------------------------------
def marble(cut=None, hot=None, gild=None, green=0., S=SCALE, fold=1.):
    # White, a little warm, grey where it is veined. Polished where a hand would go over it, left from the rasp in the folds; then a few hundred years of water: dark in every hollow, streaked below every edge.
    # cut(t) -> metres of relief. gild(t) -> 0..1 where there is still gold on it. green: how far up it the sea stood. What comes of the pose it stands in (the dirt in its folds, the streaks, the weed) is given
    # apart, as 'soil', a number to multiply the colour by: the stone itself is one stone in all of them.
    def go(t):
        A = (t['P'] / S).astype(np.float32); P = t['rest'].astype(np.float32) if 'rest' in t else A; q = (t['q'] / S).astype(np.float32); n = t['N']      # A: where it is. P: where it was before it took up the pose, so that a vein stays where it is in every one
        fine, broad = (t['hollow'][:, 0], t['hollow'][:, 1]) if 'hollow' in t else (0 * P[:, 0], 0 * P[:, 0]); a, b, c, d = fbm(P, 3.1, 5, .56), fbm(P + 4, 15., 5, .58), fbm(P + 8, 70., 4, .58), fbm(P + 12, 330., 3, .6); H = cut(t) if cut else np.zeros(len(P), np.float32)
        warp = np.stack([fbm(P + 40 + 9 * i, 4., 3, .5) for i in range(3)], 1) * .10; v1, v2 = abs(fbm(P * np.array((1., 1., .55), np.float32) + warp + 20, 2.3, 4, .5)), abs(fbm(P + warp * .6 + 33, 6.5, 4, .5)); vein = smooth(v1, .045, .002) * (.55 + .8 * smooth(b, -.2, .3)) * .75 + smooth(v2, .022, .001) * .38
        col = ramp(np.clip(.60 + .30 * a + .12 * b + .05 * c, 0, 1), (0., 'a9a497'), (.45, 'cbc6b9'), (.8, 'dfdbcf'), (1., 'ece9e0')); col = mix(col, srgb('70777a')[None], np.clip(vein, 0, 1) * .66); col = mix(col, srgb('c9b48f')[None], smooth(fbm(P + 60, 4., 5, .6), .12, .40) * .28); pit = smooth(cells(P, 150., 1.)[0], .20, .08) * smooth(b + .6 * a, .02, .30); col = mix(col, srgb('5f5b50')[None], pit * .55)
        if cut: low = smooth(-H + .0002, .0002, .0011 * S); col = mix(col, srgb('4a463b')[None], low * .62)      # dust that nobody ever got out of the carving
        grey = lambda h: np.clip(srgb(h) / srgb('d6d2c6'), 0, 2)[None]; soil = np.ones((len(P), 3), np.float32)
        deep = smooth(fine * 1000 * .95 + broad * 1000 * .17 * fold + .50 * b + .25 * c, .55, 2.7); high = smooth(-fine * 1000 * 1.2 - broad * 1000 * .16 * fold + .3 * b, .3, 2.0); under = smooth(-n[:, 2] + .35 * a, .25, .85); grime = np.clip(deep * .92 + under * .30, 0, 1); soil = mix(soil, mix(grey('4d4a40'), grey('8d8a7e'), np.clip(.5 + .6 * b + .2 * c, 0, 1)), grime * .88)
        runs = smooth(fbm(P * np.array((17., 17., .75), np.float32) + 60, 1., 5, .56), .12, .36) * smooth(abs(n[:, 2]), .75, .3) * smooth(.35 + a, .0, .5); soil = soil * (1 - (1 - grey('6f7064')) * (runs * .55 * (1 - high * .6))[:, None]); rust = smooth(fbm(P * np.array((21., 21., .8), np.float32) + 90, 1., 4, .5), .24, .42) * smooth(a, .0, .3); soil = soil * (1 - (1 - grey('8a6a44')) * (rust * .34)[:, None])
        if green: w = smooth(green - A[:, 2] + .22 * a + .10 * b, -.02, .34); f1, f2 = cells(P, 34., 1.); lich = smooth(f1, .42, .30) * smooth(rnd(np.floor(P[:, 0] * 34), np.floor(P[:, 1] * 34), np.floor(P[:, 2] * 34)) + .6 * a, .62, .70) * smooth(A[:, 2] + .3 * a, 1.0, .5); weed = mix(grey('1c2618'), grey('5b6a47'), np.clip(.5 + .6 * b + .25 * c, 0, 1)); soil = mix(soil, soil * (1 - .75 * w[:, None]) + weed * .75 * w[:, None], w * (.35 + .60 * deep)); soil = mix(soil, mix(grey('7d8860'), grey('b4b98e'), np.clip(.5 + .7 * c, 0, 1)), lich * .60)
        rough = .36 + .10 * b + .05 * c + .20 * pit + (.30 * smooth(-H, .0002, .0010 * S) if cut else 0); H = H + .00030 * b + .00022 * c + .00005 * d - .0005 * pit; tool = np.sin((q[:, 1] * .8 + q[:, 0] * .25 + .008 * b + .01 * a) / .0105 * 2 * pi); H += .00020 * tool * smooth(b + .8 * a, .10, .45)
        if 'sky' in t: soil = soil * (.34 + .66 * np.clip(t['sky'] * 1.25, 0, 1) ** .8)[:, None] * (1, 1, 1)      # and the shade of its own folds
        out = dict(col=col, rough=np.clip(rough, .2, .95), H=H, metal=0. * rough, soil=np.clip(soil, .02, 2))
        if gild is not None:
            g = np.clip(gild(t), 0, 1) * smooth(b + .8 * c + .25, -.05, .15); out['col'] = mix(out['col'], ramp(np.clip(.5 + .5 * c, 0, 1), (0., '8a6124'), (1., 'd9a94e')), g); out['metal'] = .95 * g; out['rough'] = out['rough'] * (1 - g) + .30 * g
        if 'cracked' in t: k = t['cracked'](P, t.get('restn', n)); out['col'] = mix(out['col'], srgb('d6a040')[None], k); out['metal'] = np.maximum(out['metal'], .95 * k); out['rough'] = out['rough'] * (1 - k) + .28 * k; out['H'] = out['H'] * (1 - k) + .0013 * k; out['soil'] = mix(out['soil'], np.maximum(out['soil'], .55), k); out['data'] = np.stack([k, 0 * k, 0 * k], 1)
        if hot is not None: out['data'], glow = hot(P); out['glow'] = glow
        return out
    return go


# ---- Faces ---------------------------------------------------------------------------------------------------------------------------------------------------------------------------
def carved_face(kind, J):
    # What a chisel makes crisp on each of them.
    def go(v, n):
        c = Chisel(v, n, None); L = c.line; F = c.front; e = J['eye']; m = J['lips']; brow = [(e[0] - .017, e[2] + .0155), (e[0] - .004, e[2] + .0215), (e[0] + .012, e[2] + .0225), (e[0] + .026, e[2] + .0150)]; L([F(*p) for p in brow], .0036, -.0016, .1, fade=.4); [L([F(np.interp(u, (0, .33, .66, 1), [p[0] for p in brow]), np.interp(u, (0, .33, .66, 1), [p[1] for p in brow]) - .0022), F(np.interp(u, (0, .33, .66, 1), [p[0] for p in brow]) + .0030, np.interp(u, (0, .33, .66, 1), [p[1] for p in brow]) + .0022)], .0009, .0008, .6) for u in np.linspace(.05, .95, 11)]
        L([F(e[0] - .013, e[2] + .0072), F(e[0], e[2] + .0118), F(e[0] + .014, e[2] + .0072)], .0016, .0018, .6, fade=.35); L([F(e[0] - .012, e[2] - .0078), F(e[0] + .001, e[2] - .0106), F(e[0] + .014, e[2] - .0070)], .0018, .0011, .5, fade=.35); L([F(.0068, m[2] + .021), F(.0105, m[2] + .026), F(.0120, m[2] + .033)], .0022, .0018, .5)
        if kind == 'Calm': L([F(-.024, m[2] + .0006), F(-.010, m[2] + .0014), F(0, m[2] + .0004), F(.010, m[2] + .0014), F(.024, m[2] + .0006)], .0013, .0016, .7, mirror=False, fade=.3); L([F(.0035, m[2] + .008), F(.0035, m[2] + .014)], .0016, -.0009, .1)
        if kind != 'Calm':
            L([F(.018, m[2] + .030), F(.028, m[2] + .016), F(.034, m[2] - .004), F(.034, m[2] - .024)], .0034, .0034 if kind == 'Howl' else .0026, .5); [L([F(e[0] + .017, e[2] + .003 * a), F(e[0] + .026, e[2] + .010 * a), F(e[0] + .035, e[2] + .018 * a)], .0015, .0013, .6, fade=.35) for a in (.7, .1, -.5)]
            for k in range(3 if kind == 'Howl' else 2): z = e[2] + .036 + .0105 * k; L([c.on((x, -.15, z + .003 * cos(x * 100))) for x in (-.038, -.022, -.008, .008, .022, .038)], .0022, .0016 if kind == 'Howl' else .0010, .5, mirror=False, fade=.45)
            L([F(.0055, e[2] + .004), F(.0080, e[2] + .018), F(.0075, e[2] + .028)], .0024, .0022, .5)
        if kind == 'Howl': [L([F(e[0] - .010 + .001 * i, e[2] - .014 - .0040 * i), F(e[0] + .004, e[2] - .019 - .0046 * i), F(e[0] + .018, e[2] - .013 - .0036 * i)], .0016, .0014, .6) for i in range(3)]; L([F(.044, m[2] + .030), F(.046, m[2] + .006), F(.040, m[2] - .022)], .0070, .0040, .2); [L([F(.0045 + .0035 * i, e[2] - .010), F(.0070 + .0045 * i, e[2] - .022)], .0011, .0010, .6) for i in range(2)]
        for i in range(4): z = lo_ + .028 + .0155 * i; L([c.on((-.050, -.03, z + .008)), c.on((-.022, -.08, z + .001)), c.on((0, -.09, z)), c.on((.022, -.08, z + .001)), c.on((.050, -.03, z + .008))], .0018, .0008, .5, mirror=False)
        L([c.on((.060, .0, lo_ + .10)), c.on((.044, -.04, lo_ + .055)), c.on((.016, -.055, lo_ + .010))], .0085, -.0030, .1, fade=.35); return c.h
    lo_ = J['neck'][2]; return go
def gullet(lip):
    def go(t): P = (t['P'] / SCALE).astype(np.float32); a = fbm(P, 90., 5, .6); d = P[:, 1] - lip; k = smooth(d, -.003, .008); g = smooth(d, .045, .085) * np.clip(.2 + 1.6 * a, 0, 1); return dict(col=mix(ramp(np.clip(.5 + .6 * a, 0, 1), (0., '5a574e'), (1., '8d897c')), srgb('050403')[None], k), rough=.6 + .1 * a, H=.0012 * a, glow=srgb('ff5a10')[None] * (.055 * g)[:, None], data=np.stack([.5 * g, 0 * g, .4 * g], 1))
    return go
def spark(t): r = np.clip(1 - t['y'] / t['h'], 0, 1); a = np.arctan2(t['N'][:, 2], t['N'][:, 0]); th = fbm(np.stack([np.cos(a) * 3, np.sin(a) * 3, r * 2], 1).astype(np.float32), 6., 4, .6); h = np.clip(1.15 * smooth(r, .40, .10) + .55 * smooth(r, .62, .30) * (.6 + 1.2 * th), 0, 1); return dict(col=ramp(r, (0., 'ffd890'), (.4, '3a1404'), (1., '060404')), rough=np.full(len(r), .2), glow=np.stack([h, h ** 1.6 * .62, h ** 3 * .30], 1) * 1.6, data=np.stack([h, 0 * h, 0 * h], 1))
def eyeball(kind):
    # Blank and half shut; or drilled, as the old masons did it, so that wherever you stand it is looking.
    base = marble()
    def go(t):
        o = base(t); r = np.clip(1 - t['y'] / t['h'], 0, 1); o['col'] = o['col'] * .5 + srgb('dcd8cb')[None] * .5; o['rough'] = np.full(len(r), .30)
        if kind == 'Awake': p = smooth(r, .315, .285); g = np.exp(-((r - .50) / .030) ** 2); o['col'] = mix(o['col'], srgb('060504')[None], p * .97); o['col'] = mix(o['col'], srgb('57544a')[None], g * .7); o['H'] = o['H'] - .0022 * p - .0006 * g
        return o
    return go
def ball(name, e, g, mat, r=.0130, same=None): m, s = turned([(.0005, r), (r * .20, r * .98), (r * .38, r * .925), (r * .62, r * .78), (r * .88, r * .46), (r, 0), (r * .8, -r * .6)][::-1], 16, e, np.array((g * .05, -1, -.02)), (1, 0, 0)); return Part(name, m, s, mat, 'Head', same=same, dense=1.7)


def faces(man, B, fine=2):
    # Three heads' fronts, each with its own neck down into the collar, its own eyes and its own teeth.
    hd = B['Head'][0]; lo = B['Neck'][0][2]; eyes = [man.j('l-eye'), man.j('r-eye')]; shut = man.mouth(); out = {}; face_ = lambda c: (c[:, 2] > lo - .012) & ((c[:, 1] < hd[1] + .050) | (c[:, 2] < hd[2] - .010)) & ~((c[:, 2] > hd[2] + .128) & (c[:, 1] > -.085))
    for kind, shape in (('Calm', FACE), ('Awake', AWAKE), ('Howl', HOWL)):
        m2 = man if shape is FACE else Man(shape, 1.75, free=(2, 3, 4, 5), **HOW); ey = [m2.j('l-eye'), m2.j('r-eye')]; lift = (eyes[0][2] + eyes[1][2] - ey[0][2] - ey[1][2]) / 2; ey = [e + (0, 0, lift) for e in ey]; tee = [m2.v[np.unique(m2.h.f[m2.h.part(g)])] + (0, 0, lift) for g in ('helper-upper-teeth', 'helper-lower-teeth')]; mouth = np.array((0, min(q[:, 1].min() for q in tee) - .004, (tee[0][:, 2].mean() + tee[1][:, 2].mean()) / 2)); howl = kind == 'Howl'; gape = 24. if howl else 0.; jr = np.array(m2.bones()['Jaw'][0]) + (0, 0, lift); P_ = []; J = dict(eye=ey[0] - (0, 0, lift), lips=mouth - (0, 0, lift), neck=B['Neck'][0]); names = list(B); ix = {k: i for i, k in enumerate(names)}
        def set_(p, inside=False):
            # The jaw let down as far as it is told, in the piece and in the finer one it is painted from; and nothing of it moves after that.
            w0 = p.bone(p.m.v, B, ix)[:, ix['Jaw']]; tree = cKDTree(p.m.v)
            def move(m):
                d_, i_ = tree.query(m.v, 3); w_ = 1 / (d_ + 1e-6); w = ((w0[i_] * w_).sum(1) / w_.sum(1))[:, None]; v = m.v + (0, 0, lift)
                if inside: v[:, 0] *= 1 - .42 * np.clip((v[:, 1] - mouth[1] - .004) / .016, 0, 1)
                return Mesh(v + w * (turned_about(v, jr, (1, 0, 0), gape) - v), m.f, m.t, m.ft)
            c = p.more.get('cloth'); c = move(c) if c else None; p.m = move(p.m); p.bone = 'Head'
            if c: p.more['cloth'] = c
            P_.append(p)
        pick = lambda c: face_(c + (0, 0, lift)); wounds = CRACKED[kind]; extra = dict(carry={}, fine=fine, carve=carved_face(kind, J), gather=True)
        eye_ = ey[1] if howl else None; stone = marble()
        def skin(t, stone=stone, hole=eye_):
            o = stone(t)
            if hole is not None: P = (t['P'] / SCALE).astype(np.float32); k = smooth(np.linalg.norm((P - hole) * np.array((1, .5, 1.05), np.float32), axis=1), .0185, .0130) * smooth(P[:, 1], hole[1] - .014, hole[1] - .006); o['col'] = mix(o['col'], srgb('0a0706')[None], k * .97); o['metal'] = o['metal'] * (1 - k); o['data'] = np.stack([0 * k, 0 * k, .35 * smooth(np.linalg.norm(P - hole, axis=1), .030, .012)], 1)
            return o
        set_(m2.piece('face' + kind, pick, skin, dense=1.6, maw=shut, cracked=mended(wounds), **extra))
        if kind != 'Calm': set_(m2.piece('mouth' + kind, pick, gullet(mouth[1]), dense=.8, inside='only', maw=shut, gather=True), True)
        for i, (S, g) in enumerate((('L', 1), ('R', -1))):
            if howl and S == 'R': P_.append(ball('eyeHowlR', ey[1] + (0, .010, 0), g, spark, .0085))
            else: P_.append(ball(f'eye{kind}{S}', ey[i] + ((0, -.0015, 0) if kind != 'Calm' else 0), g, eyeball(kind), .0130 if kind == 'Calm' else .0140, None if S == 'L' else f'eye{kind}L'))
        if kind != 'Calm':
            one = None; r9 = np.random.default_rng(4)
            for up, q in ((1, tee[0]), (-1, tee[1])):
                yf, zc, w = q[:, 1].min(), q[:, 2].mean(), abs(q[:, 0]).max() - .002
                for i in range(14):
                    u = (i - 6.5) / 6.5
                    if abs(u) > ((.80 if howl else .95) if up > 0 else .47): continue
                    x = w * np.sin(u * 1.30) / np.sin(1.30) * (1 if up > 0 else .92); y = yf + .002 + .040 * abs(u) ** 2.3; l = (.0130 if up > 0 else .0115) * (1.2 if howl else .9) * r9.uniform(.85, 1.1) * (1 - .30 * abs(u)); c = np.array((x, y, zc + up * .003)); d = np.array((0, r9.uniform(-.06, .02), -up)); c, d = (c, d) if up > 0 or not gape else (turned_about(c, jr, (1, 0, 0), gape)[0], turned_about(d, 0 * d, (1, 0, 0), gape)[0]); r = .0031; m, s = tube([c - d * l * .35, c + d * l * .10, c + d * l * .60, c + d * l * .94, c + d * l], [r * .9, r * 1.05, r * .98, r * .66, .0004], 6, up=(1, 0, 0), squash=.72); nm = f'tooth{kind}{up}_{i}'; P_.append(Part(nm, m, s, stone, 'Head', same=one, dense=.9)); one = one or nm
        out[kind] = P_
    return out
CRACKED = dict(Calm=[((-.050, -.125, 1.600), .050)], Awake=[((-.050, -.125, 1.600), .060), ((-.030, -.140, 1.680), .060)], Howl=[((-.050, -.125, 1.600), .075), ((-.026, -.140, 1.650), .085), ((.012, -.150, 1.560), .070), ((.040, -.120, 1.690), .060)])
_net = None
def net(P, N=None, scale=.075):
    # Metres to the nearest seam of a net of loose cells over a man; along his surface, where one is given: a seam that only grazes it is no wider for that.
    global _net
    if _net is None:
        # No two of them so near that the seam between is a patch.
        r = np.random.default_rng(12); q = r.uniform((-.95, -.75, -.05), (.95, .75, 1.95), (26000, 3)); t = cKDTree(q); gone = np.zeros(len(q), bool)
        for i, near_ in enumerate(t.query_ball_point(q, scale * .82)):
            if not gone[i]: gone[[j for j in near_ if j > i]] = True
        _net = cKDTree(q[~gone])
    Q = (P + .018 * np.stack([fbm(P + k * 9, 9., 4, .6) for k in range(3)], 1)).astype(float); d, i = _net.query(Q, 2, workers=2); e = ((d[:, 1] - d[:, 0]) / 2).astype(np.float32)
    if N is None: return e
    g = (Q - _net.data[i[:, 1]]) / d[:, 1:] - (Q - _net.data[i[:, 0]]) / d[:, :1]; g = g / 2; g = g - N * (g * N).sum(1, keepdims=True); return (e / np.maximum(np.linalg.norm(g, axis=1), .06)).astype(np.float32)
def mended(wounds):
    # Where it has been broken and put together again with gold: seams that run out from a wound and give out.
    def go(P, N=None):
        k = np.zeros(len(P), np.float32); w = fbm(P + 77, 7., 4, .6)
        for c, r in wounds: k = np.maximum(k, 1 - np.linalg.norm(P - np.array(c, np.float32), axis=1) / r + .35 * w)
        m = k > .01; o = np.zeros(len(P), np.float32)
        if m.any(): e = net(P[m], None if N is None else N[m]); wd = (.0010 + .0024 * np.clip(k[m], 0, 1)) * (1 + .5 * fbm(P[m] + 91, 40., 3, .6)); o[m] = smooth(e, wd, wd * .6) * smooth(k[m], .02, .20)
        return o
    return go


# ---- Hair -----------------------------------------------------------------------------------------------------------------------------------------------------------------------------
def locks(man, B):
    # Parted in the middle, laid back in waves over the ears, cut at the collar. Each lock is a carved thing: a ridge down it, its edge undercut, its end turned in. Under them a cap, so there is stone wherever one looks.
    hd = B['Head'][0]; h = man.h; f = h.f[h.part('body')]; v, F = smooth_quads(man.v, f); u = np.unique(F); k = v[u, 2] > hd[2] - .12; n = normals(v, F); tv, tn = v[u][k], n[u][k]; tree = cKDTree(tv); r = np.random.default_rng(8); out = []; c = np.array((0, hd[1] + .015, hd[2] + .060))
    def at(p, off): p = np.asarray(p, float); i = tree.query(p, 3)[1]; q = tv[i].mean(0); m = tn[i].mean(0); return q + m / np.linalg.norm(m) * off, m / np.linalg.norm(m)
    cap = man.piece('cap', lambda c_: (c_[:, 2] > hd[2] - .070) & ~((c_[:, 1] < hd[1] - .020) & (c_[:, 2] < hd[2] + .118)) & ~((c_[:, 1] < hd[1] - .062) & (c_[:, 2] < hd[2] + .134)), marble(cut=lambda t: .0016 * np.sin(np.arctan2(t['P'][:, 0], -(t['P'][:, 1] / SCALE + .03) * SCALE) * 46 + 6 * fbm(t['P'].astype(np.float32), 9., 3))), dense=.9, jaw=False, carve=lambda v, n: np.full(len(v), .0085), gather=True); cap.bone = 'Head'; out.append(cap)
    def strand(t): x = t['x'] / t['w'] * 2 - 1; y = t['y']; tw = .55 * np.sin(y * 26 + t['seed']); g = np.sin((x * 2.6 + tw) * pi) * .5 + np.sin((x * 6.4 + tw * 1.7 + .6) * pi) * .28; return .0021 * g * np.clip(1.15 - abs(x), 0, 1)
    stone = marble(cut=strand)
    def lock(nm, pts, w, deep, lift=.004, wave=.006, ph=0., curl=0.):
        N = 18; g = curve(pts, 40); s = np.linspace(0, 1, N); idx = np.round(s * 39).astype(int); g = g[idx]; T = np.gradient(g, axis=0); T /= np.linalg.norm(T, axis=1, keepdims=True); O = np.array([at(p, 0)[1] for p in g]); O = O - T * (O * T).sum(1, keepdims=True); O /= np.linalg.norm(O, axis=1, keepdims=True); Sd = np.cross(T, O); wv = wave * np.interp(s, [0, .2, 1], [0, .7, 1.2]) * np.sin(s * 9.5 + ph); g = g + Sd * wv[:, None] + O * (lift + .45 * wave * np.interp(s, [0, .2, 1], [0, .7, 1.2]) * np.cos(s * 9.5 + ph))[:, None]
        if curl: k_ = np.clip((s - .74) / .26, 0, 1); a = curl * k_ ** 1.4 * 3.4; g = g + (Sd * np.sign(curl) * (1 - np.cos(a))[:, None] * .013 + T * 0 - O * 0) + np.array((0, 0, 1.)) * (np.maximum(0, k_ - .35) * .016)[:, None]
        wd = w * np.interp(s, [0, .10, .45, .80, 1], [.55, .92, 1.06, .80, .16]); dp = deep * np.interp(s, [0, .15, .6, .9, 1], [.5, 1, 1, .7, .2]); x = np.linspace(-1, 1, 8); pr = np.sqrt(np.clip(1 - x ** 2, 0, 1)); P = g[:, None] + Sd[:, None] * (x[None, :, None] * wd[:, None, None] / 2) + O[:, None] * ((pr[None] * dp[:, None] - .0035 * (1 - pr[None]))[..., None]); m, sz = grid(P); m = m if ((m.v - np.repeat(g, 8, 0)) * m.n).sum() > 0 else Mesh(m.v, m.f[:, ::-1], m.t, m.ft[:, ::-1]); out.append(Part(nm, m, sz, stone, 'Head', dense=1.15))
    z0 = hd[2]; i = 0
    for sd in (1, -1):
        # From under: the long ones behind; then those over the ear; last those that start at the brow and lie on top.
        for lay, (cnt, y0, y1, a0, a1, ze, w, dp) in enumerate(((6, .010, .050, 96, 168, -.098, .034, .010), (6, -.055, .040, 58, 150, -.082, .030, .010), (6, -.118, .010, 30, 128, -.066, .028, .011))):
            for j in range(cnt):
                b = (j + .5 * (lay == 1)) / max(1, cnt - .5); ya = y0 + (y1 - y0) * b; ang = radians(a0 + (a1 - a0) * b); dr = np.array((sin(ang) * sd, -cos(ang), 0)); st, _ = at((sd * (.003 + .003 * lay), hd[1] + ya + .005, z0 + .20), .004 + .004 * lay); pts = [st]
                for zz, rr, of, least in ((.112, .072, .005, 48), (.070, .083, .006, 70), (.020, .086, .008, 88), (-.030, .080, .010, 92)): e = max(ang, radians(least)); dr = np.array((sin(e) * sd, -cos(e), 0)); q, _ = at((c[0] + dr[0] * rr, c[1] + dr[1] * rr * 1.10, z0 + zz), of + .0045 * lay); pts.append(q)
                tip = pts[-1] + np.array((dr[0] * .008, dr[1] * .006, ze + .030)) + r.normal(0, .003, 3); pts.append((pts[-1] + tip) / 2 + np.array((dr[0], dr[1], 0)) * .006); pts.append(tip); lock(f'lock{i}', pts, w * r.uniform(.9, 1.12), dp, .001 + .0015 * lay, r.uniform(.0050, .0085), r.uniform(0, 6.28), r.choice((-1, 1)) * r.uniform(.25, .5)); i += 1
        for j, (y0, y1, y2, y3, z3) in enumerate(((-.122, -.098, -.052, -.004, .066), (-.108, -.082, -.036, .012, .058))):
            # The two that frame the brow, laid back over the temple and in behind the ear.
            pts = [at((sd * x, hd[1] + y, z0 + z), o)[0] for x, y, z, o in ((.004, y0 + .028, .20, .012), (.024, y0 + .008, .140, .013), (.050, y1, .118, .014), (.072, y2, .092, .015), (.084, y3, z3, .013), (.084, y3 + .030, z3 - .045, .009), (.078, y3 + .044, z3 - .100, .006))]; lock(f'brow{sd}{j}', pts, .024, .0105, .002, .0045, 1.2 + j * 2, 0)
    return out


# ---- Halo --------------------------------------------------------------------------------------------------------------------------------------------------------------------------------
def halo(B, bone='Head'):
    # A band, not a wire: rims, a row of beads, and between them words nobody has been able to read. Twenty-four rays, plain blade and flame by turns, let into it; a boss behind; the whole on one iron stem. Three rays are gone, one hangs.
    hd = B['Head'][0]; hc = np.array((0, hd[1] + .098, hd[2] + .080)); out = []; r = np.random.default_rng(5); ax = (0, -1., 0)
    def words(t):
        # Laid out over the front of the band; the back is plain.
        x, v = t['x'], (t['y'] / t['h'] - .288) / .141; on = abs(v) < 1; c_ = np.floor(x / .0112); u = np.mod(x / .0112, 1) - .5; q = v / .58; k, k2, k3 = rnd(c_, 0 * c_), rnd(c_, 0 * c_ + 3), rnd(c_, 0 * c_ + 7); st = np.exp(-((abs(u) - .24 * (k > .35)) / .065) ** 2) * (abs(q) < 1); bar = np.exp(-((q - (k2 - .5) * 1.5) / .15) ** 2) * (abs(u) < .32) * (k2 > .2); cr = np.exp(-((np.hypot(u * 2.3, q * .95) - .66) / .13) ** 2) * (k < .32); sl = np.exp(-((u - q * .28 * np.sign(k3 - .5)) / .06) ** 2) * (abs(q) < 1) * (k3 > .66); rim_ = np.exp(-((abs(v) - .78) / .05) ** 2); bead = np.sqrt(np.clip(1 - ((np.mod(x / .0042, 1) - .5) * 2.2) ** 2 - ((abs(v) - .92) / .10) ** 2, 0, 1)); return (.0009 * bead - .0007 * rim_ - .0012 * np.clip(st + bar + cr + sl, 0, 1)) * on
    leaf = stuff.gold(None, green=.40)
    def gold(t): o = leaf(t); h = words(t); k = smooth(-h, .0001, .0009); hi = smooth(h, .0002, .0008); o['col'] = mix(o['col'], srgb('1d1408')[None], k * .86); o['col'] = o['col'] * (1 + .25 * hi)[:, None]; o['metal'] = o['metal'] * (1 - .75 * k); o['rough'] = np.clip(o['rough'] + .30 * k - .06 * hi, .1, .95); o['H'] = o['H'] + h; return o
    plain = leaf; R0 = .172
    band = [(R0 - .015, -.0022), (R0 - .015, .0022), (R0 - .0125, .0042), (R0 - .0100, .0030), (R0 + .0100, .0030), (R0 + .0125, .0042), (R0 + .015, .0022), (R0 + .015, -.0022), (R0, -.0034), (R0 - .015, -.0022)]; m, s = turned(band, 72, hc, ax, (1, 0, 0)); out.append(Part('halo', m, s, gold, bone, dense=1.5)); inner = [(.1080, -.0016), (.1080, .0022), (.1115, .0040), (.1150, .0022), (.1150, -.0016), (.1080, -.0016)]; m, s = turned(inner, 48, hc, ax, (1, 0, 0)); out.append(Part('halo2', m, s, plain, bone, dense=1.1))
    first = {}
    for i in range(24):
        if i in (5, 13, 14): continue
        x = 2 * pi * i / 24 + pi / 24; d = np.array((cos(x), 0, sin(x))); t_ = np.array((-sin(x), 0, cos(x))); fl = i % 2; l = .092 if fl else .066; u = np.linspace(0, 1, 9 if fl else 6); p = hc + d * (.112 + (R0 + l - .112) * u)[:, None]; p = p + t_ * (.0062 * np.sin(np.clip((u - .42) / .58, 0, 1) * 2.6 * pi))[:, None] if fl else p; w = np.interp(u, [0, .34, .50, .62, 1], [.0036, .0044, .0082 if fl else .0070, .0076 if fl else .0060, .0005]); p = p + (r.normal(0, .010, 3) * (1, 1.6, 1) + ((0, .030, -.02) if i == 9 else 0)) * (u ** 2.2)[:, None]; T = np.gradient(p, axis=0); T /= np.linalg.norm(T, axis=1, keepdims=True); Sd = np.cross(T, (0, 1., 0)); Sd /= np.linalg.norm(Sd, axis=1, keepdims=True); O = np.cross(T, Sd); e = np.minimum(w * .42, .0030); Q = np.stack([p + Sd * w[:, None], p + O * e[:, None], p - Sd * w[:, None], p - O * e[:, None]], 1); m, s = grid(Q, closed=True); out.append(Part(f'ray{i}', m, s, plain, bone, same=first.get(fl), dense=.9)); first.setdefault(fl, f'ray{i}')
    m, s = turned([(.021, .000), (.022, .004), (.017, .008), (.011, .007), (.007, .012), (.001, .013)], 18, hc + (0, .004, 0), (0, 1, 0), (1, 0, 0)); out.append(Part('boss', m, s, plain, bone, dense=1.)); 
    for i in range(4): x = pi / 4 + pi / 2 * i; d = np.array((cos(x), 0, sin(x))); m, s = tube([hc + d * .012, hc + d * .058 + (0, .003, 0), hc + d * .110], [.0050, .0036, .0046], 6, up=(0, 1, 0)); out.append(Part(f'spoke{i}', m, s, plain, bone, same='spoke0' if i else None, dense=.7))
    m, s = tube(curve([hc + (0, .006, 0), hc + (0, -.006, -.018), hc + (0, -.030, -.040), hc + (0, -.055, -.045)], 9), [.0052] * 8 + [.0060], 8); out.append(Part('stem', m, s, stuff.iron, bone, dense=.6)); return out
