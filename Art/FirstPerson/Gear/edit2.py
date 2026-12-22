f='gearlib.py'; s=open(f).read()
def R(a,b,n=1):
    global s
    assert a in s, a[:80]
    s=s.replace(a,b)
R("keep = lambda l: l[0] != 'arm' or l[1] > hem + .1","keep = lambda l: (l[0] != 'arm' or l[1] > hem + .1) and not (l[0] == 'cap' and l[1] == 'arm')")
R("gap = (2.5 if near < 7 else 6.) if k != 'arm' else 9.","gap = (1.9 if near < 6 else 6.) if k != 'arm' else (4.5 if t > -20 else 9.)")
R("inner=7., cut=None, coarse=True):","inner=7., cut=None, coarse=True, hemmed=True):")
R("        if len(lp) < 8: continue","        if len(lp) != 52 or not hemmed: continue")
R("(130, 70, 10, -50, -110)]","(120, 45, -30, -105)]")
R("def border(loop, outs, uvd, ring, ks):","def border(loop, outs, uvd, ring, ks, prof=prof):")
R("            border(loop, outs, uvd, False, k)","            border(loop, outs, uvd, False, k, rim[row > 0] if isinstance(rim, tuple) else prof)")
R("lathe([(r, -r * .3), (r, r * .12), (r * .78, r * high * .75), (0, r * high)], at, n, mat, W, seg,","lathe([(r, -r * .1), (r * .8, r * high * .75), (0, r * high)], at, n, mat, W, seg,")
R("seg=8, stack='stud'","seg=7, stack='stud'")
R("nose=10., lift_mid=0., ridge=.7)","nose=10., lift_mid=0., ridge=.8)"); R("step=.8, n=8,","step=.8, n=6,")
R("lf = np.full(len(V), 1.2) if lift is None else lift(V, N, pal, own)","lf = np.full(len(V), 1.2) if lift is None else lift(V, N, pal, own)\n    kn = np.zeros(len(V))         # over a bent joint the skin stands out furthest\n    for i, t in enumerate(tg):\n        if t[0] in ('finger', 'thumb'): T = B.arm.thumb if t[0] == 'thumb' else B.arm.fingers[FN[int(t[1])]]; kn[i] = max(math.exp(-((float(t[2]) - j) / 5.) ** 2) for j in T.joints[1:3])\n        if t[0] in ('palm', 'arm') and abs(V[i, 2]) < 25: kn[i] = math.exp(-(V[i, 2] / 14.) ** 2)\n    lf = lf + .45 * kn * (1 - pal)")
R("    e = np.vstack([F[:, [i, (i + 1) % 4]]","    lo = lo + .5 * kn * (1 - pal)\n    e = np.vstack([F[:, [i, (i + 1) % 4]]")
open(f,'w').write(s)
f='pieces.py'; s=open(f).read()
R("lambda z, a: 1.9, -60, 122, (2, 6)), lines(8, 60, (1.6, 3.6)), lines(12, 70, (1.4, 3.6)), 'lea', 2.0,","lambda z, a: 1.2, -60, 122, (1, 3)), lines(8, 60, (1.6, 3.6)), lines(12, 70, (1.4, 3.6)), 'lea', 1.7,")
R("h=lambda D, T, b: 1.0 * smoothstep(0, 3.6, D), paint=pad_marks","h=lambda D, T, b: .9 * smoothstep(0, 3.6, D), paint=pad_marks")
R("sewn('96805a')))","sewn('96805a'), hemmed=False))"); R("cut=under_plates))","cut=under_plates, hemmed=False))")
a=s.index("    # the knuckle plate"); b=s.index("    out.append(plate(third,")
s=s[:a]+'''    # the knuckle plate: a dome for each knuckle with a crease between, on the joints' own circles
    J = np.array([digit_frames(B, d)[0][0] for d in FN]); H = np.array([HO[d][0] for d in FN]) + .3; xs = J[:, 0]; mid = (xs[1:] + xs[:-1]) / 2
    zz = lambda x: pchip([-46] + list(xs) + [42], [J[0, 2] - 4] + list(J[:, 2]) + [J[3, 2] - 6], x); yy = lambda x: pchip([-46] + list(xs) + [42], [J[0, 1] - 2] + list(J[:, 1]) + [J[3, 1] - 3], x)
    knots = np.array([xs[0] - 9.6, xs[0], mid[0], xs[1], mid[1], xs[2], mid[2], xs[3], xs[3] + 8.8]); hh_ = np.array([H[0] * .68, H[0], H[:2].mean() * .76, H[1], H[1:3].mean() * .76, H[2], H[2:].mean() * .76, H[3], H[3] * .66])
    def dome(x):
        i = np.clip(np.searchsorted(knots, x, side='right') - 1, 0, 7); t = (x - knots[i]) / (knots[i + 1] - knots[i]); up = i % 2 == 0; q = np.where(up, 1 - t, t); return np.where(up, hh_[i + 1], hh_[i]) * (1 - q ** 2.2) + np.where(up, hh_[i], hh_[i + 1]) * q ** 2.2
    def third(T, b):
        x = np.interp(b * 8, np.arange(9), knots); n = 10; k = np.rint(T * n).astype(int); s = np.clip(k / 6, 0, 1); zj, yj, h = zz(x), yy(x), dome(x); zs = 54 + 2 * (x / 38) ** 2
        z = mix(zs, zj, s); rb = rbase(x, z); y = mix(rb, yj + h, ease((s - .30) / .70)); y = np.where(s < .8, np.maximum(y, rb - 12 * np.clip(s - .5, 0, 1)), y); q = np.clip(90 - (k - 6) * 7.5, 0, 90) * D2R; hh = h + .5 * np.clip((k - 6) / 4, 0, 1)
        P2 = np.stack([x, yj + hh * np.sin(q), zj + hh * np.cos(q)], -1); P1 = np.stack([x, y, z], -1); return np.where((k <= 6)[..., None], P1, P2), np.stack([x * .6, x * 0 - 6, z - 4], -1)
    a_ = np.linspace(-80, 80, 81)
    def rbase(x, z):
        X_, Z_ = np.ravel(x), np.ravel(np.broadcast_to(z, np.shape(x))); res = []
        for xi, zi in zip(X_, Z_): rr = B.r(np.full(81, zi), a_, (3, 4)) + lift + 2 * g; res.append(np.interp(xi, rr * np.sin(a_ * D2R), rr * np.cos(a_ * D2R)))
        return np.array(res).reshape(np.shape(x))
'''+s[b:]
R("np.linspace(0, 1, 11), np.linspace(0, 1, 29), mat, th","np.linspace(0, 1, 11), np.linspace(0, 1, 25), mat, th")
R("for m, w in ((0, 5.), (34, 4.), (-34, 4.)))","for m, w in FLUTES)"); R("+ 1.1 * ease(q * 4) *","+ 1.9 * ease(q * 3) *"); R("    def cuff(z, a, r):","    FLUTES = ((0, 5.), (38, 4.), (-38, 4.)); cb = np.unique(np.concatenate([around(30)] + [[((m + d * w) / 360) % 1 for d in (-1.2, -.5, 0, .5, 1.2)] for m, w in FLUTES]))\n    def cuff(z, a, r):")
R("lines(9, 90, (1.6, 4.)), around(48), 'plate', 1.3, True, ROLL(1.5, 1.3), (2, 5)","lines(5, 90, (3.,)), cb, 'plate', 1.3, True, (ROLL(1.3, 1.3), ROLL(1.7, 1.3)), (0, 2)")
R("lines(10, 140, (1.6, 4.)), around(44), 'plate', 1.4, True, ROLL(1.6, 1.4), (1, 4)","lines(5, 140, (3.5,)), vb, 'plate', 1.4, True, (LIP(1.4), ROLL(1.7, 1.4)), (0, 1)"); R("    vz1 = lambda a:","    vb = np.unique(np.concatenate([around(30), [((8 + d) / 360) % 1 for d in (-8, -3.5, 0, 3.5, 8)]])); vz1 = lambda a:"); R("+ 1.5 * np.exp(-((((a - 8)","+ 2.2 * np.exp(-((((a - 8)"); R("/ 7.) ** 2)\n","/ 5.) ** 2)\n")
R("lines(6, 95, (1.6, 4.)), lines(22, 190, (1.6, 4.)), 'plate', 1.4, rim=ROLL(1.6, 1.4), inner=(3, 3)","lines(3, 95, (3.5,)), lines(14, 190, (3.5,)), 'plate', 1.4, rim=ROLL(1.6, 1.4), inner=(1, 1)")
R("ring_surface(B, -118, -462, 2.3, smooth=(4, 5)), np.linspace(0, 1, 27), around(30), 'mail'","ring_surface(B, -196, -440, 2.3, smooth=(4, 5)), np.linspace(0, 1, 16), around(28), 'mail'")
R("def plate_marks(c, q):\n    o = c.outer * 1.; e = c.E[:, 0]; PT.groove(c, e - 2.3, .35, .16, .45, o)","def plate_marks(c, q):\n    o = c.outer * 1.; e = c.E[:, 0]; PT.ridge(c, e - 1.2, .8, .35, o, .15); PT.groove(c, e - 2.7, .4, .22, .5, o)")
open(f,'w').write(s)
