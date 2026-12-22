"""The fist weapons, worn over any glove or the bare hand. ./run.sh Fist_Claws   (see run.sh)
What is under them is out of sight: a solid leather pad lies between the hand and the iron and swallows a glove's own plates."""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from pieces import *
STEEL, BRASS_, IR = rgb('9a9da3'), rgb('a87f3c'), rgb('63666c')
CX = np.array([-2., 2.]); AX = (40., 14.)
_SK = {}
def section(z, a):
    """The skin of the hand's middle, round from the back (0) by the little finger's side (90), the palm (180) and the thumb's (270). -> P, n"""
    if not _SK:
        zs = np.arange(-8., 97., 4.); an = np.arange(0, 360, 5.); d = np.stack([AX[0] * np.sin(an * D2R), AX[1] * np.cos(an * D2R)], 1); d /= np.linalg.norm(d, axis=1)[:, None]; R = []
        for z_ in zs: o = np.tile([CX[0], CX[1], z_], (len(an), 1)); R.append(np.linalg.norm(cast(lambda P: arm(P, 0), o, np.c_[d, d[:, 0] * 0], 0, 70, 120) - o, axis=1))
        R = np.array(R); S_ = R.copy(); k = np.array([.25, .5, .25])
        far = np.where(zs[:, None] >= 50, 43.5, np.where(zs[:, None] < 0, 33.5, 39.)); R = np.where(d[None, :, 0] < -.05, np.minimum(R, (far + CX[0]) / np.maximum(-d[None, :, 0], .05)), R); S_ = R.copy()      # the thumb is not part of the hand a strap goes round
        for _ in range(7): S_ = k[0] * np.roll(S_, 1, 1) + k[1] * S_ + k[2] * np.roll(S_, -1, 1); q = np.pad(S_, ((1, 1), (0, 0)), mode='edge'); S_ = k[0] * q[:-2] + k[1] * q[1:-1] + k[2] * q[2:]
        S_ = np.maximum(S_, R - .5); S_ = .25 * np.roll(S_, 1, 1) + .5 * S_ + .25 * np.roll(S_, -1, 1); P = np.stack([CX[0] + d[:, 0] * S_, CX[1] + d[:, 1] * S_, np.repeat(zs[:, None], len(an), 1)], -1)
        gz = np.gradient(P, axis=0); ga = np.roll(P, -1, 1) - np.roll(P, 1, 1); n = nrm(np.cross(ga, gz)); n *= np.sign((n * (P - np.array([CX[0], CX[1], 0]) * [1, 1, 0] - P * [0, 0, 1])).sum(-1, keepdims=True)); _SK.update(z0=zs[0], m=len(zs), k=len(an), P=P, n=n)
    q = _SK; i = np.clip((np.asarray(z, float) - q['z0']) / 4, 0, q['m'] - 1.001); j = (np.asarray(a, float) % 360) / 5; i0, j0 = i.astype(int), j.astype(int) % q['k']; u, v = (i - i0)[..., None], (j - np.floor(j))[..., None]; j1 = (j0 + 1) % q['k']
    g = lambda T: (T[i0, j0] * (1 - u) + T[i0 + 1, j0] * u) * (1 - v) + (T[i0, j1] * (1 - u) + T[i0 + 1, j1] * u) * v
    return g(q['P']), nrm(g(q['n']))
turn = lambda a: ((np.asarray(a, float) + 180) % 360) - 180
def over(top, palm=1.55, a0=62., a1=112.): return lambda a: palm + (top - palm) * (1 - smoothstep(a0, a1, np.abs(turn(a))))     # how far a strap stands off: thin in the palm, up over the pad behind
def hand_weights(V, n):
    """The strap goes with the hand where it lies on the pad, with the skin in the palm."""
    W = B.weigh(V, 6); h = np.zeros_like(W); h[:, B.names.index('Hand')] = 1; t = smoothstep(-.2, .45, n)[:, None]; return tidy(W * (1 - t) + h * t)
def hand_strap(zc, wide, lift, mat, th=2., n=56, lap=0., paint=None, name='strap'):
    """A strap round the hand; zc(a) its middle line, lift(a) its top off the skin."""
    def S(T, b):
        a = b * 360; z = zc(a) + (T - .5) * wide; P, m = section(z, a); return P + m * (lift(a) + th * .0 + lap * (1 - T))[..., None], P - m * 4
    q = plate(S, lines(4, wide, (1.4,)), around(n), mat, th, True, ROUND(th), (0, 0), bone='Hand', h=lambda D, T, b: -.4 * np.clip(1 - D / 1.4, 0, 1) ** 2, paint=paint, name=name); N = vnormals(q.V, q.F); P = q.V - np.array([CX[0], CX[1], 0]); N *= 1 if (N[:, :2] * P[:, :2]).sum() > 0 else -1; q.W = hand_weights(q.V, P[:, 1] / 12.); return q
def wrist_strap(z, wide, lift, mat, mat2, a=28, paint=None, w=None):
    q = strap(z, wide, lift, mat, 2.2, n=34, paint=paint); o, n = on(z, a, lift + .8); b = buckle(o, n, np.cross((0, 0, 1.), n), wide + 5, 15, mat2, None, 1.5); W = np.repeat(B.weigh(o[None]), 1, 0)
    for k in b: k.W = np.repeat(W, len(k.V), 0)
    t = [ring_surface(B, z - wide / 2 + .8, z + wide / 2 - .8, lift + 2., a + 6, 46)]; e = plate(t[0], lines(2, wide, (1.2,)), np.linspace(0, 1, 9), mat, 2., rim=ROUND(2.), inner=(0, 0), W=None, base=B, paint=paint, name='strap'); return [q, b, e]
def pad(z0, z1, w0, w1, x0, lift, mat, th=6.5, k=.5, k1=.4, paint=None):
    """The solid leather between hand and iron; its foot sinks into the skin all round."""
    return plate(back_plate(z0, z1, w0, w1, x0, lift, k, k1), lines(9, z1 - z0, (1.6, 4.)), lines(12, 2 * w1, (1.6, 4.)), mat, th, bone='Hand', rim=[(1.1, -.5), (1.7, -2.), (1.8, -th * .55), (1.2, -th - .6)], inner=(0, 0), paint=paint, name='pad')
def S_at(S, t, b):
    """A point on a sheet and the way out of it."""
    T, Bm = np.array([[t, t + .01], [t, t + .01]]), np.array([[b, b], [b + .01, b + .01]]); P, C = S(T, Bm); n = nrm(np.cross(P[0, 1] - P[0, 0], P[1, 0] - P[0, 0])); return P[0, 0], n * (1 if n @ (P[0, 0] - C[0, 0]) > 0 else -1)
JH = np.array([joint_height(d, 0, 0.) for d in FN]); JK = np.array([digit_frames(B, d)[0][0] for d in FN])
def knuckle_band(z0, ex, wide=12., end=38., dome=.6, inset=0.):
    """Over the four knuckles, ex above their skin: from z0 on the hand's back to end degrees above the fingers' line. In a fist the fingers turn under it."""
    X_ = JK[:, 0]; ks = np.array([X_[0] - wide, X_[0], X_[1], X_[2], X_[3], X_[3] + wide - .8]); hs = np.array([JH[0] - 2.6, JH[0], JH[1], JH[2], JH[3], JH[3] - 3.]) + ex
    f = lambda y: (lambda x: pchip(ks, y, x)); fz, fy = f(np.r_[JK[0, 2] - 5, JK[:, 2], JK[3, 2] - 7]), f(np.r_[JK[0, 1] - 3, JK[:, 1], JK[3, 1] - 4]); fh = f(hs)
    def S(T, b):
        x = ks[0] + inset + (ks[-1] - ks[0] - 2 * inset) * b; zj, yj = fz(x), fy(x); h = fh(x) + dome * np.cos((np.interp(x, ks, np.arange(6)) - 1) * 2 * np.pi) ** 1; s = np.clip(T / .5, 0, 1); q = (90 - np.clip((T - .5) / .5, 0, 1) * (90 - end)) * D2R
        zb = z0 + 3. * ((x - 1) / 36) ** 2; z = mix(zb, zj, s); y = mix(yb(x, z, ex + 1.), yj + h, ease(s)); y = np.maximum(y, mix(yb(x, z, ex), -99, ease((s - .8) / .2) ** 4))
        a = np.stack([x, y, z], -1); c = np.stack([x, yj + h * np.sin(q), zj + h * np.cos(q)], -1); return np.where((T <= .5)[..., None], a, c), np.stack([x * .6, x * 0 - 6, z - 4], -1)
    return S
def grounds(g, le, st, ir, br=BRASS_, sm=.5):
    g['pad'] = lambda c, q: PT.leather(c, le, 3, .6, le * 1.7 + .04, 1.1, .28); g['strap'] = lambda c, q: PT.leather(c, st, 21, .8, st * 1.5 + .06, .9, .34); g['iron'] = lambda c, q: PT.iron(c, ir, 5, sm, .85, .9, 1.3, .7); g['bolt'] = lambda c, q: PT.iron(c, ir * .75, 9, .45, .8, .9, .3, .5); g['brass'] = lambda c, q: PT.iron(c, br, 11, .52, .85, .9, .5, .6); g['lining'] = LINING
def pad_edge(thread='8a7350'): return lambda c, q: PT.stitch(c, c.E[:, 0] - 4.6, c.along, rgb(thread), 4.8, .6, .5, .34, .14, c.outer * 1.)
def band_edge(c, q): o = c.outer * 1.; PT.ridge(c, c.E[:, 0] - 1.6, 1., .4, o, .12); PT.groove(c, c.E[:, 0] - 3.6, .5, .3, .5, o)
DROP = lambda a: np.sin(np.asarray(a, float) * D2R)        # +1 on the little finger's side, -1 on the thumb's

# ------------------------------------------------------------------ cestus: straps, a pad, a studded iron band
def cestus():
    p = Piece('Fist_Cestus', B, RES); grounds(p.grounds, rgb('4a3020'), rgb('6b4529'), IR); hm = hem_line('9a8258', 2.6, 4.8)
    p.add(pad(3, 74, 24, 34, 0, 5.8, 'pad', paint=pad_edge()))
    p.add(hand_strap(lambda a: 72 - 4 * DROP(a), 20, over(7.3, 1.6), 'strap', 1.9, lap=.3, paint=hm))
    p.add(hand_strap(lambda a: 12.5 + 1 * DROP(a), 18, over(7.2, 1.9, 50, 100), 'strap', 1.9, lap=.3, paint=hm))
    p.add(hand_strap(lambda a: 54 - 19 * DROP(a), 17, over(9.3, 2.4), 'strap', 1.9, paint=hm))
    p.add(hand_strap(lambda a: 33 + 18 * DROP(a), 17, lambda a: over(9.3, 3.0)(a) + 1.9 * smoothstep(-22, -4, turn(a)) * smoothstep(92, 72, turn(a)), 'strap', 1.9, paint=hm))
    p.add(wrist_strap(-5.5, 13, 2.6, 'strap', 'brass', 292, hem_line('9a8258', 2.1, 4.8)))
    ex = 9.9; b = np.linspace(0, 1, 25); t = np.unique(np.r_[np.linspace(0, .5, 7), np.linspace(.5, 1, 8), .03, .97]); k = knuckle_band(63, ex)
    p.add(plate(knuckle_band(61.5, ex - 2.4, inset=.8), t, b, 'pad', 6.4, bone='Hand', rim=[(.9, -.6), (1.4, -2.), (1.4, -4.), (.6, -6.4)], inner=(0, 0), paint=pad_edge(), name='pad'))
    p.add(plate(k, t, b, 'iron', 2.4, bone='Hand', rim=ROUND(2.6), inner=(1, 1), paint=band_edge, name='band'))
    X0, X1 = JK[0, 0] - 12, JK[3, 0] + 11.2
    for i in range(4):
        o, n = S_at(k, .72, (JK[i, 0] - X0) / (X1 - X0)); r = (7.4, 7.8, 7.4, 6.6)[i]; p.add(lathe([(r * 1.16, -.8), (r * 1.2, .7), (r * 1.02, 1.5), (r * .93, r * .36), (r * .74, r * .66), (r * .42, r * .88), (0, r * .97)], o, n, 'brass', 'Hand', 16, 'boss%d' % (r * 10), 'boss'))
    for x in (-33, -17.5, 1, 19, 32): o, n = S_at(k, .16, (x - X0) / (X1 - X0)); p.add(stud(o, n, 2.4, 'bolt', 'Hand', .6, 8))
    return p

# ------------------------------------------------------------------ gauntlet: heavy lames, a short bell cuff, ember runes
def gauntlet():
    p = Piece('Fist_Gauntlet', B, RES); g = p.grounds; grounds(g, rgb('3b281b'), rgb('5a3a24'), IR * .92, sm=.52); p.slots['ember'] = 'Ember'; g['ember'] = lambda c, q: (PT.iron(c, rgb('ff8a30'), 3, .4, 0., 0, 0, 0)); hm = hem_line('9a8258', 2.4, 4.8)
    HO = {d: [JH[i] + 1.2 + .3 + .9 + 1.35 + 5.2] for i, d in enumerate(FN)}; ex = 8.4
    p.add(pad(2, 76, 26, 35, 0, ex - 1.6, 'pad', 8., paint=None)); ls = hand_plates('iron', HO, 1.9, ex, band_edge, 2.6, 2., .90); p.add(lined(ls, 1.8))
    t = np.unique(np.r_[np.linspace(0, .5, 6), np.linspace(.5, 1, 6)]); p.add(plate(knuckle_band(60, 6.6, 11.4, 44, .8, 1.), t, np.linspace(0, 1, 21), 'pad', 5.4, bone='Hand', rim=[(.6, -.8), (.9, -2.6), (.4, -5.4)], inner=(0, 0), name='pad'))
    p.add(hand_strap(lambda a: 72 - 4 * DROP(a), 19, over(7., 1.6), 'strap', 1.9, paint=hm), hand_strap(lambda a: 12 + 2 * DROP(a), 18, over(7., 2.2, 50, 100), 'strap', 2., paint=hm))
    # one lame along the first bone of each finger: the face of the fist
    for i, d in enumerate(FN):
        h0, h1 = JH[i] + 3.7, joint_height(d, 1, 0.) + 4.5; w0, w1 = half_width(d, 0) + 1.5, half_width(d, 1) + 1.9; q = phalanx(B, d, 0, h0, h1, w0, w1, 'iron', 1.3, 54, back=132, over=72, step=1.1, paint=band_edge); p.add(q, phalanx(B, d, 0, h0 - 1.3, h1 - 1.3, w0 - .9, w1 - .9, 'pad', 2.9, 54, back=124, over=76, step=1.1))
        J, fr = digit_frames(B, d); x, u, s = fr[0]; L = np.linalg.norm(J[1] - J[0]); o = J[0] + x * L * .30 + u * (mix(h0, h1, .3) - .2); p.add(stud(o, u, 2.6, 'bolt', d + 'Proximal', .7, 8))
    def cuff(z, a, r):
        q = np.clip((-6 - z) / 50, 0, 1.2); s, k = np.sin(a * D2R), np.cos(a * D2R); return 1 / np.sqrt((s / (41.5 + 6.5 * q ** 1.3)) ** 2 + (k / (34.5 + 8. * q ** 1.3)) ** 2) + 1.6 * ease(q * 3) * sum(np.exp(-((turn(a - m)) / w) ** 2) for m, w in ((0, 5.), (42, 4.5), (-42, 4.5)))
    cb = np.unique(np.concatenate([around(32)] + [[((m + d * w) / 360) % 1 for d in (-1.2, -.5, 0, .5, 1.2)] for m, w in ((0, 5.), (42, 4.5), (-42, 4.5))]))
    c_ = plate(ring_surface(B, -6, lambda a: -50 - 9 * np.maximum(0, np.cos(a * D2R)) ** 2, 0., sq=cuff), lines(5, 48, (4.,)), cb, 'iron', 2.2, True, (ROLL(1.8, 2.2), ROLL(2.3, 2.2)), (2, 3), bone='ForearmTwist', paint=band_edge, name='cuff'); p.add(c_, lining(c_, 2.1))
    p.add(plate(ring_surface(B, -14, -47, lambda z, a: 7.5 + 4 * ease((-14 - z) / 30)), lines(4, 33, (2.,)), around(30), 'pad', 5., True, ROUND(5.), (1, 1), bone='ForearmTwist', name='stuffing'))
    for a in range(0, 360, 45): z = -13.; r = float(cuff(np.array(z), np.array(a + 22.), 0)); n = np.array([math.sin((a + 22) * D2R), math.cos((a + 22) * D2R), .15]); p.add(stud(n * [r, r, 0] + [0, 0, z], n, 2.5, 'bolt', 'ForearmTwist', .6, 8))
    # the runes, inlaid
    def inlay(pts, lift, r=.95, step=2.):
        q = [np.array(pts[0], float)]
        for a, b in zip(pts[:-1], pts[1:]): m = max(1, int(math.dist(a, b) / step)); q += [np.array(a) + (np.array(b) - np.array(a)) * i / m for i in range(1, m + 1)]
        q = np.array(q); P = np.stack([q[:, 0], yb(q[:, 0], q[:, 1], lift), q[:, 1]], 1); p.add(cord(P, r, 'ember', 'Hand', at_back(q[:, 0], q[:, 1], 0.)[1], 6, flat=.7, name='rune'))
    L1, L2 = ex + .25, ex + 2.1 + .25
    for x, gl in ((-15, [[(4, 9), (-3.5, 17), (4, 25)]]), (1, [[(-5, 9), (-5, 25), (5, 9), (5, 25), (-5, 9)]]), (16, [[(0, 9), (0, 25)], [(-5, 19), (0, 25), (5, 19)]])):
        for s_ in gl: inlay([(x + a, z) for a, z in s_], L1)
    inlay([(-25, 41), (-14, 47), (-5, 41), (1, 50), (7, 41), (16, 47), (27, 41)], L2, 1.1); return p

# ------------------------------------------------------------------ claws: a plate on a leather pad, three curved blades
def blade(C, top, bot, thick, x_out, mat, rows=26, name='blade'):
    """C(u) the blade's middle, top(u), bot(u) how far back and edge stand from it, x_out(u) the way across. Flat back, full body, a ground edge below; every face its own, so the lines stay sharp."""
    u = np.linspace(0, 1, rows + 1); u = u ** .92; P = C(u); T = nrm(np.gradient(P, axis=0)); X_ = x_out(u); U = nrm(np.cross(T, X_)); U *= np.sign(U[:, 1:2]); X_ = nrm(np.cross(U, T)); a, b, h = top(u), bot(u), thick(u)
    R = [(X_ * (s * w * h)[:, None] + U * (np.where(f >= 0, f * a, f * b))[:, None]) + P for s, w, f in ((-1, .30, 1.), (1, .30, 1.), (1, .5, .55), (1, .5, -.25), (1, .04, -1.), (-1, .04, -1.), (-1, .5, -.25), (-1, .5, .55))]
    V = []; F = []; st = []; E = []; L = np.r_[0, np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))]; m = len(R); y = 0
    for j in range(m):
        p0, p1 = R[j], R[(j + 1) % m]; k = len(V); wid = np.linalg.norm(p1 - p0, axis=1); c = (p0 + p1) / 2; e = .004; V += list(p0 + (c - p0) * e); V += list(p1 + (c - p1) * e); near = {3: (9, 0.), 5: (0., 9), 4: (0., 0.)}.get(j, (2.5, 2.5)); E += [near[0]] * len(P) + [near[1]] * len(P); w = wid.max()
        for i in range(rows): F.append((k + i, k + i + 1, k + rows + 1 + i + 1, k + rows + 1 + i)); st.append([(y, L[i]), (y, L[i + 1]), (y + wid[i + 1], L[i + 1]), (y + wid[i], L[i])])
        y += w + (6 if False else 0)
    V = np.array(V); f = F[rows // 2]; g_ = np.cross(V[f[2]] - V[f[0]], V[f[3]] - V[f[1]])
    if g_ @ U[rows // 2] < 0: F = [q[::-1] for q in F]; st = [q[::-1] for q in st]
    return Part(V, F, st, 'Hand', mat, np.array(E), None, blade_marks, name=name)
def blade_marks(c, q):
    e = c.E[:, 0]; ed = smoothstep(8.4, 2., e) * (e < 9) * (np.abs(e - 2.5) > 1e-3); c.col = mixc(c.col, STEEL * 1.18, .75 * ed); c.smo = mix(c.smo, .68, ed); n = PT.noise(np.stack([c.st[:, 0] * .25, c.st[:, 1] / .5, c.st[:, 0] * 0], 1), 5); c.h += .02 * (n - .5) * ed; c.col *= (1 + .10 * (n - .5) * ed)[:, None]
def claws():
    p = Piece('Fist_Claws', B, RES); g = p.grounds; grounds(g, rgb('2a1f1a'), rgb('3a2a20'), IR, sm=.46); g['steel'] = lambda c, q: PT.iron(c, rgb('7d8086'), 7, .60, .9, .5, .5, .55); hm = hem_line('7d6a4c', 2.6, 4.8)
    p.add(pad(4, 84, 25, 35, 0, 8.4, 'pad', 9., .5, .35, paint=pad_edge('7d6a4c')))
    S = back_plate(11, 79, 20, 30, 0, 10.4, .55, .4); q = plate(S, lines(9, 68, (2.,)), lines(12, 56, (2.,)), 'iron', 2.2, bone='Hand', rim=ROUND(2.4), h=lambda D, T, b: 1.1 * smoothstep(0, 10, D), paint=band_edge, name='plate', inner=(0, 0)); p.add(q)
    p.add(hand_strap(lambda a: 72 - 4 * DROP(a), 20, over(7.4, 1.6), 'strap', 1.9, paint=hm), hand_strap(lambda a: 14 + 2 * DROP(a), 19, over(7.4, 2.2, 50, 100), 'strap', 2., paint=hm)); p.add(wrist_strap(-5.5, 13, 2.6, 'strap', 'bolt', 292, hem_line('7d6a4c', 2.1, 4.8)))
    for k, (x0, x1, L, dy) in enumerate(((-20, -33, 168, -1.2), (1, 1, 182, 0.), (21, 34, 164, -2.2))):
        z0 = 44.; z1 = 88 + L; base = float(at_back(np.array(x0 * 1.), np.array(62.), 0.)[0][1])
        def C(u, x0=x0, x1=x1, z1=z1, dy=dy): return np.stack([x0 + (x1 - x0) * u ** 1.25, 32.0 + dy + 31 * u - 62 * u ** 2, z0 + (z1 - z0) * u], 1)
        w = lambda u: 8.8 * np.clip(1 - u ** 2.6, 0, 1) ** .8 + .15; notch = lambda u: 1 - .42 * np.exp(-((u - .345) / .022) ** 4)
        p.add(blade(C, lambda u: w(u) * .8, lambda u: w(u) * 1.05 * notch(u), lambda u: 4.4 * (1 - .72 * u ** 1.5), lambda u, d=(x1 - x0) / 190.: np.tile(nrm(np.array([.80, -.60, -d])), (len(u), 1)), 'steel'))
        # its socket: a riveted iron sleeve on the plate
        zz = np.linspace(42, 78, 7); u = (zz - z0) / (z1 - z0); cc = C(np.clip(u, 0, 1)); cc[:, 2] = zz; p.add(cord(cc + [0, -1.2, 0], np.array([5.2, 5.7, 5.7, 5.7, 5.7, 5.7, 6.4]), 'iron', 'Hand', (0, 1, 0), 12, flat=1.35, name='socket', paint=None))
        for z in (50, 68):
            i = np.interp(z, zz, np.arange(7)); o = np.array([np.interp(z, zz, cc[:, j]) for j in range(3)])
            for s_ in (-1, 1): p.add(stud(o + [s_ * 5.4, 0, 0], np.array([s_, .15, 0.]), 2.1, 'bolt', 'Hand', .7, 8))
    for z, x in ((18, -13), (18, 14), (73, -10), (73, 11.5)): o, n = at_back(np.array(x * 1.), np.array(z * 1.), 11.3); p.add(stud(o, n, 2.4, 'bolt', 'Hand', .6, 8))
    return p
FISTS = dict(Fist_Cestus=cestus, Fist_Gauntlet=gauntlet, Fist_Claws=claws)
def both(f, glove):
    def mk():
        p, q = f(), ALL[glove](); p.add(q.parts); p.name = p.name + '_over_' + glove; return p
    return mk
OVER = {'%s_over_%s' % (a, b): both(f, b) for a, f in FISTS.items() for b in ALL}
if __name__ == '__main__': go({**FISTS, **OVER}, True)
