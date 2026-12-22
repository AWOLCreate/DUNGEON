f='pieces.py'; s=open(f).read()
def R(a,b,n=1):
    global s
    assert s.count(a)>=1, a[:90]
    s=s.replace(a,b)
R("COV = (6, 9)\n",'''COV = (6, 9)
_BACK = {}
def back_height():
    """How high the back of the hand stands over each point of the palm's plane, evened out: what a plate laid on it follows."""
    if not _BACK:
        xs, zs = np.arange(-44., 46.1, 2.), np.arange(0., 98.1, 2.); X_, Z_ = np.meshgrid(xs, zs, indexing='ij'); o = np.stack([X_.ravel(), np.full(X_.size, 45.), Z_.ravel()], -1); y = np.full(len(o), 45.); live = np.ones(len(o), bool)
        for _ in range(90): p = o.copy(); p[:, 1] = y; d = np.asarray(arm(p, 0)).ravel(); live &= (np.abs(d) > .05) & (y > -20); y = np.where(live, y - np.abs(d) * .8, y)
        H = y.reshape(X_.shape); H = np.maximum(H, H.max(0, keepdims=True) - 22)
        def soft(H, k): 
            w = np.exp(-(np.arange(-6, 7) * 2. / k) ** 2); w /= w.sum()
            for ax in (0, 1): P = np.pad(H, [(6, 6) if a == ax else (0, 0) for a in (0, 1)], mode='edge'); H = np.apply_along_axis(lambda v: np.convolve(v, w, 'valid'), ax, P)
            return H
        S_ = soft(H, 9.)
        for _ in range(3): S_ = soft(np.maximum(S_, H), 5.)
        _BACK.update(x=xs, z=zs, H=np.maximum(S_, H - .25), gx=np.gradient(S_, 2., axis=0), gz=np.gradient(S_, 2., axis=1))
    return _BACK
def at_back(x, z, lift):
    b = back_height(); i = np.clip((np.asarray(x, float) - b['x'][0]) / 2, 0, len(b['x']) - 1.001); j = np.clip((np.asarray(z, float) - b['z'][0]) / 2, 0, len(b['z']) - 1.001); a, c = i.astype(int), j.astype(int); u, v = i - a, j - c
    g = lambda q: (q[a, c] * (1 - u) + q[a + 1, c] * u) * (1 - v) + (q[a, c + 1] * (1 - u) + q[a + 1, c + 1] * u) * v; gx, gz = g(b['gx']), g(b['gz']); n = nrm(np.stack([-gx, np.ones_like(gx), -gz], -1)); return np.stack([x, g(b['H']), z], -1) + n * np.asarray(lift)[..., None] if np.ndim(lift) else np.stack([x, g(b['H']), z], -1) + n * lift, n
def back_plate(z0, z1, w0, w1, x0, lift, k=.6, k1=None):
    """A shield on the back of the hand: half width w0 at the wrist's end, w1 at the knuckles', corners rounded by k."""
    def S(T, b):
        u, v = b * 2 - 1, T * 2 - 1; x = u * np.sqrt(1 - k * v * v / 2); y = v * np.sqrt(1 - (k if k1 is None else k1) * u * u / 2); z = (z0 + z1) / 2 + y * (z1 - z0) / 2; X_ = x0 + x * mix(w0, w1, (y + 1) / 2); P, n = at_back(X_, z, lift); return P, P - n * 5
    return S
def lining(q, th, mat='lining'):
    """The inside of a plate that can be seen from behind: a skin of dark leather under it."""
    f = [i for i, a in enumerate(q.F) if q.E[list(a), 0].max() > 1e-6 and q.E[list(a), 0].min() >= 0]; ids = sorted({j for i in f for j in q.F[i]}); m = {a: b for b, a in enumerate(ids)}; V = q.V[ids]; F = [tuple(m[j] for j in q.F[i]) for i in f]; n = np.zeros_like(V)
    for a in F:
        g = np.cross(V[a[2]] - V[a[0]], V[a[-1]] - V[a[1]] if len(a) == 4 else V[a[2]] - V[a[1]])
        for j in a: n[j] += g
    return Part(V - nrm(n) * th, [a[::-1] for a in F], [[(x * .45, y * .45) for x, y in q.st[i]][::-1] for i in f], q.W, mat, np.full(len(V), 30.), None, None, name='lining')
def lined(ps, th): return [z for q in ps for z in (q, lining(q, th))]
LINING = lambda c, q: PT.leather(c, rgb('1d1712'), 31, .2, None, .8, .12)
''')
# iron
R("p.add(hand_plates('plate', HO, paint=plate_marks))","p.add(lined(hand_plates('plate', HO, paint=plate_marks), 1.0)); g['lining'] = LINING")
# chain
i=s.index("    p.add(plate(round_patch(B, 47, 30, 2, 54, 2.7, .75, COV)"); j=s.index("    return p",i)
s=s[:i]+'''    q = plate(back_plate(16, 79, 19, 28, 1.5, 3.2, .55, .35), lines(8, 62, (2.,)), lines(12, 50, (2.,)), 'iron', 1.3, bone='Hand', rim=ROUND(1.6), h=lambda D, T, b: .8 * smoothstep(0, 9, D) + .9 * np.exp(-((b - .5) / .05) ** 2) * smoothstep(0, 10, D), paint=plate_marks, name='handplate', inner=(0, 0)); p.add(lined([q], 1.2)); g['lining'] = LINING
    for z, x in ((24, -12), (24, 15), (71, -18), (71, 21)): o, n = at_back(np.array(x * 1.), np.array(z * 1.), 3.7); p.add(stud(o, n, 1.9, 'iron', 'Hand', .6, 7))
'''+s[j:]
i=s.index("    p.add(plate(round_patch(B, 48, 31, 2, 55, 2.9, .5, COV)"); j=s.index("return p",i)
s=s[:i]+'''    q = plate(back_plate(15, 81, 20, 29, 1.5, 2.9, .42, .3), lines(8, 64, (2.,)), lines(12, 52, (2.,)), 'plate', 1.8, bone='Hand', rim=ROUND(1.9), h=lambda D, T, b: 1.0 * smoothstep(0, 9, D), paint=plate_marks, name='handplate', inner=(0, 0)); p.add(lined([q], 1.6)); g['lining'] = LINING
    for z, x in ((23, -13), (23, 16), (73, -20), (73, 23)): o, n = at_back(np.array(x * 1.), np.array(z * 1.), 3.5); p.add(stud(o, n, 2.1, 'bezel', 'Hand', .6, 7))
    o, n = at_back(np.array(1.5), np.array(48.), 3.8); gem(p, o, n, 7., 'crystal', 'bezel', 'Hand'); '''+s[j:]
R("m = np.where(dig, smoothstep(-2.8, -2.2, s), smoothstep(.55, .45, k))","m = np.where(dig, smoothstep(-2.8, -2.2, s), smoothstep(.55, .45, k)) * (np.abs(c.X['fid'] - np.rint(c.X['fid'])) < .04)          # a gusset of leather where a digit joins the hand\n       ")
open(f,'w').write(s)
f='piece.py'; s=open(f).read(); R("print('ao %.0f s' % (time.time() - t0)); return np.clip(a * 1.08, 0, 1)","print('ao %.0f s' % (time.time() - t0)); return .30 + .70 * np.clip(a * 1.08, 0, 1)          # never quite black: what is covered at rest comes into view when a joint bends")
open(f,'w').write(s)
