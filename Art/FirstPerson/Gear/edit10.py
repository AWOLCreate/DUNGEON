f='pieces.py'; s=open(f).read()
def R(a,b):
    global s
    assert s.count(a)>=1, a[:90]
    s=s.replace(a,b)
R("back_plate(16, 79, 19, 28, 1.5, 3.2, .55, .35)","back_plate(16, 79, 19, 28, 1.5, 4.1, .55, .35)"); R("np.array(z * 1.), 3.7); p.add(stud(o, n, 1.9","np.array(z * 1.), 4.6); p.add(stud(o, n, 1.9")
R("back_plate(15, 81, 20, 29, 1.5, 2.9, .42, .3)","back_plate(15, 81, 20, 29, 1.5, 3.7, .42, .3)"); R("np.array(z * 1.), 3.5); p.add(stud(o, n, 2.1","np.array(z * 1.), 4.3); p.add(stud(o, n, 2.1"); R("np.array(48.), 3.8)","np.array(48.), 4.6)")
# padded
R("lane = 8.2 * (.72","lane = 13.5 * (.72"); R("(c.X['ft'] / 11. + .5) % 1 - .5) * 11.","(c.X['ft'] / 15. + .5) % 1 - .5) * 15."); R("tn * 1.2, 3.2, .55, .34, .2, .1, w)","tn * 1.08, 3.6, .55, .34, .2, .1, w)")
R("c.h += .9 * (1 - np.exp(-d / 2.)) * w;","c.h += 1.3 * (1 - np.exp(-d / 3.4)) * w;")
R("dig * smoothstep(-2.2, -2.9, c.X['fv']); c2","dig * smoothstep(-2.2, -2.9, c.X['fv']); palm = np.maximum(palm, np.abs(c.X['fid'] - np.rint(c.X['fid'])) >= .04); c2")
R("+ 2.6 * np.abs(np.sin((z + 30) / pt * np.pi)) ** .7 +","* ease((-46 - z) / 12) + 2.6 * np.abs(np.sin((z + 30) / pt * np.pi)) ** .7 * ease((-46 - z) / 10) - 2. * ease((z + 56) / 12) +")
R("6.0 + 3.6 * np.sin(np.clip((z + 50) / 40, 0, 1) * np.pi) ** .6 + 1.2","7.4 + 2.2 * np.sin(np.clip((z + 50) / 40, 0, 1) * np.pi) ** .6 + 1.2")
# strips begin and end on the underside of the wrist
R("31, 5.6, 2.2, 'wrap', 1.6, 1.8, 20, 60,","31, 6, 2.2, 'wrap', 1.6, 1.8, 20, 195,"); R("30, 8.2, 2.0, 'linen', 1.1, 1.4, 18, 100,","30, 8, 2.0, 'linen', 1.1, 1.4, 18, 195,"); R("30, 8., 1.9, 'linen', 1.2, 1.5, 20, 60,","30, 8, 1.9, 'linen', 1.2, 1.5, 20, 195,"); R("33, 5.4, 2.4, 'hide', 1.6, 1.9, 20, 30,","33, 7, 2.4, 'hide', 1.6, 1.9, 18, 195,")
# hunter
i=s.index("    tufts(p, -203, 26,"); j=s.index("    return p",i)
s=s[:i]+'''    for k, (z, n, L, lf_, dn) in enumerate(((-205, 34, 30, 10.5, -1.), (-199, 32, 24, 11.6, -1.), (-196, 34, 22, 11.4, 1.))): tufts(p, z, n, L, 3.1, 'fur', lf_, k + 1, dn)
    for d in FN:
        J = JT_REST(d); sc = .86 if d == 'Little' else 1.; o, n = at_back(np.array(J[0]), np.array(min(J[2] - 3, 97.)), .4); p.add(lathe([(6. * sc, -3.), (6. * sc, .4), (5.2 * sc, 1.5), (3.6 * sc, 3.6), (1.6 * sc, 6.), (0, 6.8)], o, nrm(n + np.array([0, 0, .25])), 'bone', 'Hand', 9, 'spike' + d, 'spike'))
'''+s[j:]
R("def hunter():","JT_REST = lambda d: digit_frames(B, d)[0][0]\ndef hunter():")
R("p.add(strap(z, 11, lambda z_, a: 6.4 + 0 * z_, 'hound', 1.7, n=28,","p.add(strap(z, 11, lambda z_, a: 6.4 + 0 * z_, 'hound', 1.7, n=24,")
i=s.index("def tufts("); j=s.index("def hunter",i)
s=s[:i]+'''def tufts(p, z, n, L, r, mat, lift, seed=0, down=1.):
    """Locks of fur lying along the arm, each a flat tapering lock with a bend of its own."""
    rg = np.random.RandomState(seed)
    for i in range(n):
        a = 360 * (i + rg.rand() * .6) / n; o, u = on(z + rg.uniform(-3, 3), a, lift); zd = np.array([0, 0, down]); s = np.cross(zd, u); ln = L * rg.uniform(.7, 1.25); sw = rg.uniform(-.35, .35); T = np.array([0, .35, .7, 1.]); P = o + u * (3.2 * np.sin(T * 2.6) - 1.)[:, None] + zd * (ln * T)[:, None] + s * (sw * ln * T ** 1.6)[:, None]
        q = cord(P, r * np.array([1., 1.05, .7, .08]) * rg.uniform(.85, 1.25), mat, None, u, 4, flat=.42, stack='tuft', name='tuft'); q.W = np.repeat(B.weigh(o[None]), len(q.V), 0); p.add(q)
JT_REST = lambda d: digit_frames(B, d)[0][0]
'''+s[j:]
open(f,'w').write(s)
