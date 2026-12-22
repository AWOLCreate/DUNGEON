f='pieces.py'; s=open(f).read()
i=s.index("    # a stitched pad over the back of the hand"); j=s.index("    # the bracer: a stiff sheet")
s=s[:i]+s[j:]
a="relax=16, paint=sewn(thread), hemmed=False"; assert a in s
s=s.replace(a,"relax=16, paint=both_paints(sewn(thread), hand_panel(lea, rgb(worn), rgb(thread))) if pad else sewn(thread), hemmed=False")
a="def leather_arms("
s=s.replace(a,'''def hand_panel(col, worn, thread, z0=16., z1=80., w0=17., w1=27., x0=2.):
    """A second layer of leather sewn on the back of the hand: part of the glove's surface, so it moves with it."""
    def f(c, q):
        P = c.P; zc, hz = (z0 + z1) / 2, (z1 - z0) / 2; v = (P[:, 2] - zc) / hz; hw = w0 + (w1 - w0) * np.clip((v + 1) / 2, 0, 1); u = (P[:, 0] - x0) / hw; D = (1 - (np.abs(u) ** 5 + np.abs(v) ** 5) ** .2) * np.minimum(hw, hz); D = np.where((c.X['pal'] < .4) & (c.X['fid'] < -.5), D, -9.)
        c2 = PT.C(P, c.N, c.E, c.st, c.X); PT.leather(c2, col, 11, .85, worn, 1.1, .34); m = smoothstep(-.12, .12, D); rub = np.exp(-(np.maximum(D, 0) / .7) ** 2)[:, None]; c2.col = c2.col * (1 - .45 * rub) + worn * .45 * rub
        c.col = (c.col * (1 - .5 * np.exp(-(np.minimum(D, 0) / .8) ** 2) * (1 - m))[:, None]) * (1 - m)[:, None] + c2.col * m[:, None]; c.smo = c.smo * (1 - m) + c2.smo * m; c.h = c.h * (1 - m) + (c2.h + 1.1) * m - .35 * m * np.exp(-((D - 2.6) / .7) ** 2)
        ang = np.arctan2(v * hz, u * hw) * 26.; PT.stitch(c, D - 2.6, ang, thread, 3.6, .6, .4, .28, .1, (D > 0) * 1.); PT.groove(c, D - 6.2, .45, .25, .35, (D > 0) * 1.)
    return f
'''+a,1)
open(f,'w').write(s)
