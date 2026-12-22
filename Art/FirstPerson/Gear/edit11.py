f='pieces.py'; s=open(f).read()
def R(a,b):
    global s
    assert s.count(a)>=1, a[:90]
    s=s.replace(a,b)
i=s.index("def hand_plates("); j=s.index("def plate_marks")
s=s[:i]+'''def yb(x, z, l):
    """height of a plate l mm off the back of the hand, straight above (x, z)"""
    P, n = at_back(x, z, 0.); return P[..., 1] + np.asarray(l) / np.maximum(n[..., 1], .62)
def hand_plates(mat, HO, th=1.1, lift=2.4, paint=None):
    """Three lames on the back of the hand. The first turns in under the cuff about the wrist, the last rises in four domes over the knuckles."""
    out = []; g = th + .2; J = np.array([digit_frames(B, d)[0][0] for d in FN]); H = np.array([HO[d][0] for d in FN]) + .3; xs = J[:, 0]; mid = (xs[1:] + xs[:-1]) / 2
    knots = np.array([xs[0] - 9.6, xs[0], mid[0], xs[1], mid[1], xs[2], mid[2], xs[3], xs[3] + 8.8]); hh_ = np.array([H[0] * .68, H[0], H[:2].mean() * .76, H[1], H[1:3].mean() * .76, H[2], H[2:].mean() * .76, H[3], H[3] * .66])
    # the sides of all three run in one line, from the wrist out to the knuckles
    xl = lambda z: pchip([-30, 0, 30, 62, 100], [-22, -23.5, -27, knots[0] * .95, knots[0]], z); xr = lambda z: pchip([-30, 0, 30, 62, 100], [22, 24, 27.5, knots[-1] * .95, knots[-1]], z)
    across = lambda z, b: xl(z) + (xr(z) - xl(z)) * b
    def first(T, b):
        n = 9; k = np.rint(T * n).astype(int); q = np.clip(152 - k * 15.5, 90, 200) * D2R; z = np.clip((k - 4) / 5, 0, 1) * 38; dome = k < 4; x = across(z, b) * np.where(dome, 1 - .02 * (4 - k), 1); y = yb(x, z, lift); P = np.stack([x, y * np.where(dome, np.sin(q), 1), np.where(dome, y * np.cos(q), z)], -1); return P, np.stack([x * .6, y * 0 - 6, np.where(dome, 0, z)], -1)
    out.append(plate(first, np.linspace(0, 1, 10), np.linspace(0, 1, 15), mat, th, rim=LIP(1.7), inner=(0, 0), bone='Hand', paint=paint, name='lame'))
    def second(T, b): x0 = (b * 2 - 1); z = mix(28 + 4.5 * x0 * x0, 62., T); x = across(z, b); return np.stack([x, yb(x, z, lift + g), z], -1), np.stack([x * .6, x * 0 - 6, z], -1)
    out.append(plate(second, np.linspace(0, 1, 5), np.linspace(0, 1, 15), mat, th, rim=LIP(1.7), inner=(0, 0), bone='Hand', paint=paint, name='lame'))
    # the knuckle plate: a dome for each knuckle with a crease between, on the joints' own circles
    zz = lambda x: pchip([-46] + list(xs) + [42], [J[0, 2] - 4] + list(J[:, 2]) + [J[3, 2] - 6], x); yy = lambda x: pchip([-46] + list(xs) + [42], [J[0, 1] - 2] + list(J[:, 1]) + [J[3, 1] - 3], x)
    def dome(x):
        i = np.clip(np.searchsorted(knots, x, side='right') - 1, 0, 7); t = (x - knots[i]) / (knots[i + 1] - knots[i]); up = i % 2 == 0; q = np.where(up, 1 - t, t); return np.where(up, hh_[i + 1], hh_[i]) * (1 - q ** 2.2) + np.where(up, hh_[i], hh_[i + 1]) * q ** 2.2
    kl, kr = float(xl(56.)) / knots[0], float(xr(56.)) / knots[-1]
    def third(T, b):
        x = np.interp(b * 8, np.arange(9), knots); n = 10; k = np.rint(T * n).astype(int); s = np.clip(k / 6, 0, 1); far = np.where(x < 0, x / knots[0], x / knots[-1]); zj, yj, h = zz(x), yy(x), dome(x); x = x * (1 + (np.where(x < 0, kl, kr) - 1) * np.clip(far, 0, 1) * (1 - ease(s))); zs = 55 + 2 * (x / 38) ** 2
        z = mix(zs, zj, s); rb = yb(x, z, lift + 2 * g - .9 * g * ease((z - 62) / 6)); y = mix(rb, yj + h, ease((s - .30) / .70)); q = np.clip(90 - (k - 6) * 7.5, 0, 90) * D2R; hh = h + .5 * np.clip((k - 6) / 4, 0, 1)
        P2 = np.stack([x, yj + hh * np.sin(q), zj + hh * np.cos(q)], -1); P1 = np.stack([x, y, z], -1); return np.where((k <= 6)[..., None], P1, P2), np.stack([x * .6, x * 0 - 6, z - 4], -1)
    out.append(plate(third, np.linspace(0, 1, 11), np.linspace(0, 1, 25), mat, th, rim=LIP(1.7), inner=(0, 0), bone='Hand', paint=paint, name='knuckles')); return out
'''+s[j:]
R("for a in (-52, -27, 27, 52): o, n = on(8., a, 2.8, COV); p.add(","for x in (-19, -9, 9.5, 19.5): o, n = at_back(np.array(x * 1.), np.array(12.), 2.6); p.add(")
R("o, n = on(47, 2, 2.6 + 1.45, COV); gem(p, o, n, 5.6","o, n = at_back(np.array(1.5), np.array(45.), 4.1); gem(p, o, n, 5.6")
R("wx, wy = 32.5 + 21 * q ** 1.35, 24.6 + 25 * q ** 1.25;","wx, wy = 33.5 + 20 * q ** 1.35, 26.2 + 2.2 * np.maximum(0, k) * (1 - ease(q * 2)) + 23.4 * q ** 1.25;")
R("cut=under_plates, hemmed=False))","cut=under_plates, hemmed=None))")
# the numbers the seam needs
i=s.index("COV = (6, 9)\n"); j=s.index("# ---",i) if "# ---" in s[i:i+9000] else None
open(f,'w').write(s)
f='gearlib.py'; s=open(f).read(); R("        if len(lp) < 8 or (len(lp) == 52 and not hemmed): continue","        if len(lp) < 8 or hemmed is None or (len(lp) == 52 and not hemmed): continue"); open(f,'w').write(s)
