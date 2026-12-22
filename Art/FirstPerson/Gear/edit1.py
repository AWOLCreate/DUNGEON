import re
f='gearlib.py'; s=open(f).read()
s=s.replace("""rim=None, inner=7., thumb=True, drop=()):""","""rim=None, inner=7., cut=None, coarse=True):""")
s=s.replace("""    if keep is None: keep = lambda l: l[0] != 'arm' or l[1] > hem + .1
    fi = [i for i, l in enumerate(lab) if keep(l)]
    F = B.F[fi] if not B.flip else B.F[fi][:, ::-1]; L = [lab[i] for i in fi]
""","""    if keep is None: keep = lambda l: l[0] != 'arm' or l[1] > hem + .1
    fi = [i for i, l in enumerate(lab) if keep(l)]
    F = B.F[fi] if not B.flip else B.F[fi][:, ::-1]; L = [lab[i] for i in fi]
    if coarse:                  # fewer loops: a glove has no wrinkles or nails to model
        mp = loops_kept(B, hem)[F]; ok = [len(set(q)) == 4 for q in mp.tolist()]; F = mp[ok]; L = [l for l, k in zip(L, ok) if k]
    if cut is not None:         # what a plate always hides
        c_ = V0[F].mean(1); n_ = B.N[F].mean(1); ok = ~cut(c_, n_, L); F = F[ok]; L = [l for l, k in zip(L, ok) if k]
""")
s=s.replace("""def unwrap(V, F, isl):""","""def loops_kept(B, hem):
    mp = np.arange(len(B.V)); by = {}
    for i, t in enumerate(B.tags):
        if t[0] in ('finger', 'thumb', 'arm'): by.setdefault((t[0], t[1] if t[0] != 'thumb' and t[0] != 'arm' else 0), {}).setdefault(float(t[1] if t[0] == 'arm' else t[2]), []).append(i)
    for (k, d), loops in by.items():
        ts = sorted(loops, reverse=k == 'arm'); 
        if k == 'arm': ts = [t for t in ts if t > hem - .5]; js = []; end = None
        else: T = B.arm.thumb if k == 'thumb' else B.arm.fingers[FN[int(d)]]; js = T.joints[1:3]; end = T.joints[3]
        full = 20 if k == 'thumb' else (52 if k == 'arm' else 16); last = None
        for n, t in enumerate(ts):
            if len(loops[t]) != full: last = None if k != 'arm' else last; continue
            near = min([abs(t - j) for j in js] or [99]); gap = (2.5 if near < 7 else 6.) if k != 'arm' else 9.
            if end is not None and t > end - 6: gap = 2.4
            keep_ = last is None or abs(t - last) >= gap or n == len(ts) - 1 or (k == 'thumb' and t < 36) or (k == 'arm' and t == 0)
            if keep_: last = t
            else: mp[loops[t]] = mp[loops[last]]
    return mp

def unwrap(V, F, isl):""")
s=s.replace("ROLL = lambda r, th: [(r * .8 + r * math.cos(a * D2R), r * .25 + r * math.sin(a * D2R)) for a in (140, 95, 50, 5, -40, -85, -130)] + [(0, -th)]","ROLL = lambda r, th: [(r * .8 + r * math.cos(a * D2R), r * .25 + r * math.sin(a * D2R)) for a in (130, 70, 10, -50, -110)] + [(0, -th)]\nEDGE = lambda th: [(th * .42, -th * .22), (th * .42, -th * .85)]")
# phalanx: fewer rows, a ridge down the middle
s=s.replace("np.linspace(back, 90, 5)[:-1]","np.linspace(back, 90, 4)[:-1]").replace("np.linspace(90, over, 4)[1:]: k = (90 - q) / (90 - over); sec","np.linspace(90, over, 3)[1:]: k = (90 - q) / (90 - over); sec")
s=s.replace("ys = [0, end * .2, end * .42, end * .52, end * .535, end * .56, end * .78, end] if step else [0, end * .25, end * .5, end * .75, end]","ys = [0, end * .26, end * .5, end * .525, end * .56, end * .8, end] if step else [0, end * .5, end]").replace("for q in (70, 50, 32, 16, 4)","for q in (66, 40, 18, 3)")
s=s.replace("step=.8, n=10, paint=None, nose=10., lift_mid=0.):","step=.8, n=8, paint=None, nose=10., lift_mid=0., ridge=.7):")
s=s.replace("return c + O[k] * (H[k] * np.cos(f))[..., None] + s * (Wd[k] * np.sin(f))[..., None], c - O[k] * 3\n    return plate(S, np.linspace(0, 1, m), np.linspace(0, 1, n + 1), mat, th, bone=d + ('Proximal', 'Intermediate', 'Distal')[i], paint=paint, name='lame')","return c + O[k] * (H[k] * np.cos(f) + ridge * (np.abs(B - .5) < .01))[..., None] + s * (Wd[k] * np.sin(f))[..., None], c - O[k] * 3\n    return plate(S, np.linspace(0, 1, m), np.linspace(0, 1, n + 1), mat, th, rim=EDGE(th * 1.5), inner=(0, 0), bone=d + ('Proximal', 'Intermediate', 'Distal')[i], paint=paint, name='lame')")
open(f,'w').write(s)
f='pieces.py'; s=open(f).read()
s=s.replace("""    z0 = lambda a: 20 + 6 * (a / 60) ** 2; z1 = lambda a: 86.5 - 9 * np.clip((a - 5) / 60, 0, 1) ** 1.2 - 4 * np.clip(-a / 60, 0, 1) ** 2
    pad = plate(ring_surface(B, z0, z1, lambda z, a: 2.0 + .5 * bump(z, 76, 14), -66, 134, (1, 1)), lines(14, 66, (1.2, 2.6)), lines(18, 74, (1.2, 2.6)), 'lea', 1.8, W=None, base=B, h=lambda D, T, b: .55 * smoothstep(0, 3.5, D), paint=pad_marks, name='pad'); p.add(pad)""",
"""    rnd = lambda a, c, k=3.: c * (1 - np.clip(1 - np.abs((a - 1) / 61) ** k, 0, 1) ** (1 / k))
    z0 = lambda a: 17 + rnd(a, 20, 2.2); z1 = lambda a: 80 - 6 * np.clip((a - 5) / 60, 0, 1) - rnd(a, 13)
    pad = plate(ring_surface(B, z0, z1, lambda z, a: 1.9, -60, 122, (2, 6)), lines(8, 60, (1.6, 3.6)), lines(12, 70, (1.4, 3.6)), 'lea', 2.0, W=None, base=B, h=lambda D, T, b: 1.0 * smoothstep(0, 3.6, D), paint=pad_marks, name='pad', inner=(0, 0)); p.add(pad)""")
s=s.replace("lines(13, 180, (1.4, 3.4, 6)), lines(30, 215, (1.4, 3.4)), 'lea', 2.8, base=B, inner=(4, 4)","lines(9, 180, (1.4, 3.4, 6)), lines(26, 215, (1.4, 3.4)), 'lea', 2.8, base=B, inner=(2, 2)")
s=s.replace("n=40); p.add(s_)\n        for a in (38,)","n=30); p.add(s_)\n        for a in (38,)")
s=s.replace("'cord', None, (0, -1, 0), 5, stack=None, name='lace')","'cord', None, (0, -1, 0), 4, stack='lace', name='lace')")
s=s.replace("return plate(S, lines(8, 2 * span * D2R * h, (1.4, 3.4)), lines(12, 2 * phi * D2R * w, (1.4, 3.4))","return plate(S, lines(6, 2 * span * D2R * h, (3.,)), lines(10, 2 * phi * D2R * w, (3.,))").replace("inner=(2, 2), paint=paint, name='elbow')","inner=(1, 1), paint=paint, name='elbow')")
# iron
s=s.replace("paint=sewn('6d5a40', points=False)))","paint=sewn('6d5a40', points=False), cut=under_plates))")
s=s.replace("p.add(glove(B, 'glove', -66,","p.add(glove(B, 'glove', -45,")
s=s.replace("def iron_plate_arms():","""def under_plates(c, n, L):
    \"\"\"faces no pose ever shows: the back of the hand under the lames, the middle of each finger's back\"\"\"
    out = np.zeros(len(c), bool); r = np.degrees(np.arctan2(c[:, 0], c[:, 1]))
    for i, l in enumerate(L):
        if l[0] in ('palm', 'web') and c[i, 2] > 5 and c[i, 2] < 88 and abs(r[i]) < 46 and n[i, 1] > .3: out[i] = True
        if l[0] == 'finger' and l[3] in (0, 1, 2, 3) : out[i] = True
        if l[0] == 'cap' and l[1] == 'finger' and l[3] == 0: out[i] = True
    return out
def iron_plate_arms():""")
s=s.replace("mat, th, bone='ThumbProximal'","mat, th, rim=EDGE(th * 1.5), inner=(0, 0), bone='ThumbProximal'").replace("np.linspace(0, 1, 11), mat, th, rim=EDGE","np.linspace(0, 1, 9), mat, th, rim=EDGE")
s=s.replace("lines(14, 62, (1.2,)), mat, th, bone='Hand'","np.linspace(0, 1, 13), mat, th, rim=EDGE(1.7), inner=(0, 0), bone='Hand'").replace("lines(5, 34, (1.2,)), lines(14, 68, (1.2,)), mat, th, bone='Hand'","np.linspace(0, 1, 5), np.linspace(0, 1, 13), mat, th, rim=EDGE(1.7), inner=(0, 0), bone='Hand'").replace("np.linspace(0, 1, 11), np.linspace(0, 1, 33), mat, th, bone='Hand'","np.linspace(0, 1, 11), np.linspace(0, 1, 29), mat, th, rim=EDGE(1.7), inner=(0, 0), bone='Hand'")
s=s.replace("y = mix(yb, yj + h, ease(s));","y = mix(rbase(x, z), yj + h, ease((s - .38) / .62)); y = np.where(s < .99, np.maximum(y, rbase(x, z) - 9 * ease((s - .55) / .4)), y);")
open(f,'w').write(s)
