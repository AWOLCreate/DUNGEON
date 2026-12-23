"""The thirteen things worn on the arms."""
from kit import *
import stuff as M
from stuff import rgb, over, seam, ridge, stitch, hem, panel, fbm, cells, rnd, mix
ix = {n: i for i, n in enumerate(R.names)}; ELB = R.at['LowerArm'][2]
def _prof():
    z = H.V[:, 2]; k = (H.own < 0); zz = np.arange(-560, 30, 4.); W = np.array([H.W[k & (np.abs(z - q) < 6)].mean(0) if (k & (np.abs(z - q) < 6)).any() else np.zeros(len(ix)) for q in zz]); bad = W.sum(1) < .5
    for i in np.flatnonzero(bad): W[i] = W[np.flatnonzero(~bad)[np.argmin(np.abs(np.flatnonzero(~bad) - i))]]
    f = ix['ForearmTwist']
    for q in ('Hand', 'WristHelp'): W[:, f] += W[:, ix[q]]; W[:, ix[q]] = 0
    return zz, W
_zz, _wz = _prof()
def armw(P):
    """stiff things round the forearm turn as rings, and leave the wrist free"""
    z = np.asarray(P)[..., 2].ravel(); return np.stack([np.interp(z, _zz, _wz[:, i]) for i in range(_wz.shape[1])], 1)
def at_z(z): return armw(np.array([[0, 0, float(z)]]))[0]
HARD, SOFT = [], []
def strap(z, a0, a1, w, lift, mat='strap', dz=0., th=1.7, n=26, W=None, holes=True, name='strap', soft=True, taper=False):
    """a leather strap laid round the limb from one angle to another; dz: how far it climbs on the way"""
    l = lift if callable(lift) else (lambda z_, a_: lift)
    def S(U, V): a = a0 + (a1 - a0) * U; ww = w * (1 - (.75 * smoothstep(.94, 1., U) if taper else 0)); zz = z + dz * U + (V - .5) * ww; return H.limb(zz, a, l(zz, a), soft)
    def pt(d):
        hem(d, 2., 'a08a60', 4.2)
        if holes: q = np.hypot((d.a % 9.) - 4.5, d.b); m = smoothstep(1.35, .95, q) * d.top * (d.k > .5); d.H -= 1.0 * m; d.col *= (1 - .8 * m)[:, None]
    return sheet(S, lines(n, abs(a1 - a0) * D2R * 45, ()), lines(4, w, (1.2,)), mat, th, W=W or armw, name=name, paint=pt, inner=2.5, k=1.)
def keeper(z, a, w, lift, mat, W=None, r=1.1):
    """the loop that holds a strap's end down"""
    l = lift if callable(lift) else (lambda z_, a_: lift)
    def S(U, V): zz = z + (U - .5) * (w + 3.); aa = a + (V - .5) * 6.2 / 45 / D2R; e = np.abs(U - .5) * 2; return H.limb(zz, aa, l(zz, aa) + 1.9 * (1 - smoothstep(.86, 1., e)) , True)
    return sheet(S, lines(8), lines(2), mat, 1.2, W=W or armw, name='keeper', inner=1.2)
def strap_buckle(z, a, w, lift, metal='iron', W=None):
    l = lift(z, a) if callable(lift) else lift; p, n = on(z, a, l + 1.7); q, _ = on(z, a + 3, l + 1.7); return buckle(p, n, q - p, w + 4.5, 13., metal, at_z(z) if W is None else W, 1.25)
def studs(pts, r, mat='iron', W=None, high=.5, washer=False): return [rivet(p, n, r, mat, W if W is not None else armw(np.array([p]))[0], high, washer=washer) for p, n in pts]

# ---- gauntlets ---------------------------------------------------------------------------------------------------------------
TOP = {'Thumb': 3.0, 'Index': 3.0, 'Middle': 3.0, 'Ring': 3.0, 'Little': 2.8}
def lame(d, t0, t1, half, lift, mat, W, th=1.1, nu=5, nv=12, point=0., ridge_=0., flare=0., name='lame', tip=False, paint=None, back0=0., cutside=.0, h0=None):
    """a plate over the back of a finger: from t0 to t1 along it, half round to each side; point: how far its fore edge runs out in the middle; flare: how much it widens toward its near end"""
    def S(U, V):
        s = V * 2 - 1; f = np.abs(s); ang = s * np.where(s < 0, *(half if isinstance(half, tuple) else (half, half))); a0, a1 = t0 - back0 * (1 - f ** 2) + cutside * f ** 3, t1 + point * (1 - f ** 1.8) - cutside * .6 * f ** 3; t = a0 + (a1 - a0) * U; return H.digit(d, t, ang, lift + flare * (1 - U) + ridge_ * np.exp(-(ang / 11) ** 2))
    return sheet(S, lines(nu, t1 - t0, (.9,)), lines(nv, (min(half) if isinstance(half, tuple) else half) * .3, (.9,)), mat, th, W=W, rim=BEVEL(th, .5), inner=2.2, name=name, paint=paint, h=h0)
def finger_plates(mat, lift=2.9, ridge_=.9, step=.75, th=1.35, paint=None, cop=2.1, tip=True, wide=66, thumb=True, point=3.4):
    """for each finger a plate, the cup over its middle knuckle, a second plate and a pointed one over the end; each slides under the one behind it"""
    out = []; g = lift
    for d in DIG[1:]:
        L = H.dig[d]['L']; a, b, c = L[1:]; k = .82 if d == 'Little' else 1.; near_ = wide - 19; q_ = lambda x, d=d: (x if d == 'Index' else min(x, near_), x if d == 'Little' else min(x, near_))          # narrower where the next finger lies: a fist presses them together
        out.append(lame(d, 3.5, a - 3.6 * k, q_(wide + 2), g + step * 1.0, mat, d + 'Proximal', th, 5, 12, 1.2, ridge_, 0, paint=paint))
        def S(U, V, d=d, a=a, k=k): s = V * 2 - 1; t = a - 7.6 * k + 14.6 * k * U; q = np.hypot((U - .5) * 2.0, s * 1.2); return H.digit(d, t, s * np.where(s < 0, *q_(wide + 2)) * (1 - .30 * np.abs(U * 2 - 1) ** 2), g + step * 2.6 + cop * k * np.maximum(1 - q ** 2.2, 0) ** .8 + ridge_ * np.exp(-(s * 80 / 9) ** 2) * (1 - np.abs(U * 2 - 1) ** 3))
        out.append(sheet(S, lines(7, 14, (.9,)), lines(14, 26, (.9,)), mat, th, W=one(H.digit(d, a, 0.)), rim=BEVEL(th, .5), inner=2., name='cop', paint=paint)); m = a + (b - a) * .5
        out.append(lame(d, a + 3.6 * k, b - 1.0, q_(wide - 2), g + step * 1.2, mat, d + 'Intermediate', th, 5, 13, 1.0, ridge_ * .8, 0, paint=paint))
        if tip: out.append(lame(d, b - 4.6 * k, b + (c - b) * .62, q_(wide - 6), g + step * 2.0, mat, d + 'Distal', th, 6, 12, point * k, ridge_ * .8, .4, paint=paint, name='tip'))
    if not thumb: return out
    L = H.dig['Thumb']['L']; a, b, c = L[1:]
    return out + [lame('Thumb', a * .36, a - 3., 62, lift + step * 2.8, mat, 'ThumbProximal', th, 6, 14, 2., ridge_, 1.6, paint=paint), lame('Thumb', a - 6., a + (b - a) * .58, 70, lift + step * 1.9, mat, 'ThumbIntermediate', th, 6, 14, 1.6, ridge_, 0, paint=paint), lame('Thumb', a + (b - a) * .42, b - 1.5, 72, lift + step * .9, mat, 'ThumbIntermediate', th, 5, 13, 1.4, ridge_, 0, paint=paint), lame('Thumb', b - 4.6, b + (c - b) * .62, 70, lift + step * 1.8, mat, 'ThumbDistal', th, 6, 12, point, ridge_, .4, paint=paint, name='tip')]
KX = [R.at[d + 'Proximal'][0] for d in DIG[1:]]; KZ = [R.at[d + 'Proximal'][2] for d in DIG[1:]]
ZW, XL, XR = [-10, 0, 20, 40, 60, 80, 95], [-33, -36, -42, -47, -50, -51, -48], [38, 41, 51, 58, 64, 68, 66]
def arc(x): return np.interp(x, [-60] + KX + [78], [KZ[0] - 5] + KZ + [KZ[3] - 4])
def knuckled(P):
    """rigid with the hand, but giving a little at its two fore corners, where a fist draws the outer knuckles in"""
    w = np.zeros((len(P), len(ix))); x, z = P[:, 0], P[:, 2]; f = smoothstep(56, 92, z); a, b = .42 * f * smoothstep(KX[2] + 2, KX[3] + 6, x), .26 * f * smoothstep(KX[1] - 4, KX[0] - 4, x); w[:, ix['LittleProximal']] = a; w[:, ix['IndexProximal']] = b; w[:, ix['Hand']] = 1 - a - b; return w
def handplate(z0, z1, lift, mat, W='Hand', th=1.25, x0=None, x1=None, nu=7, nv=26, scallop=0., bow=0., bosses=0., crown=0., flute=0., name='handplate', paint=None, rim=None, h=None, lap=5.2):
    """a plate across the back of the hand; z0, z1: its near and fore edges, numbers or functions of x; its sides lap down over the edge of the hand"""
    f = lambda q: q if callable(q) else (lambda x: 0 * x + q); z0, z1 = f(z0), f(z1); xl = x0 or (lambda z: np.interp(z, ZW, XL)); xr = x1 or (lambda z: np.interp(z, ZW, XR))
    def S(U, V):
        s = V * 2 - 1; x = xl(50.) + (xr(50.) - xl(50.)) * V; z = z0(x) * (1 - U) + z1(x) * U; x = xl(z) + (xr(z) - xl(z)) * V; e = np.abs(s); l = lift + crown * (1 - e ** 2) + 0.
        for i in range(4):
            q = np.hypot((x - KX[i]) / 9.4, (z - KZ[i] + 1.5) / 8.2); l = l + bosses * np.maximum(1 - q ** 2, 0) ** .7
            if flute and i < 3: xm = (KX[i] + KX[i + 1]) / 2 * (z / 90) + (6 * (1 - z / 90)); l = l - flute * np.exp(-((x - xm) / 1.5) ** 2) * smoothstep(0, .2, U) 
        p = H.back(x, z, l); drop = smoothstep(.80, 1.02, e); p[..., 1] -= drop * lap; p[..., 0] -= np.sign(s) * drop * lap * .23; return p
    return sheet(S, lines(nu, 22, (1.,)), lines(nv, 80, (1.,)), mat, th, W=W, rim=rim or BEVEL(th, .55), inner=2.6, name=name, paint=paint, h=h)
def cuff(z0, z1, l0, l1, mat, th=1.5, nu=12, nv=56, curve=1.7, W=None, rim2=None, name='cuff', h=None, paint=None, dip=6., roll=2., crease=0.):
    """the flaring bell of a gauntlet; its near end rolled over a wire. z0 fore, z1 near the elbow"""
    def S(U, V): a = V * 360.; z = z0 + (z1 + dip * np.cos(a * D2R) * -1 - z0) * U; l = l0 + (l1 - l0) * U ** curve; return H.limb(z, a, l + crease * np.exp(-(wrap(a) / 9.) ** 2) * (1 - .3 * U), True)
    p = sheet(S, lines(nu, abs(z1 - z0), (1.2,)), around(nv), mat, th, True, W=W or armw, rim=BEVEL(th, .6), inner=3., name=name, h=h, paint=paint)
    out = [p]
    if roll: a = np.arange(nv) * 360. / nv; P = S(np.ones(nv), a / 360.); out.append(cord(P, roll, mat, armw, 8, True, 1., name='roll'))
    return out
def border(at=4.2, w=1.0, hi=.55):
    """a plate's edge set off by a hammered step"""
    return lambda e, a, b, U, V: hi * smoothstep(at + w, at - w, e)
def iron_plate(sov=False):
    m, trim, brass = ('steel', 'gilt', 'gilt') if sov else ('steel', 'steel', 'brass'); edge = (lambda w: (lambda d: gild(d, w))) if sov else (lambda w: None); tr = edge(1.7)
    out = glove('leather', lambda N, pal, own, z: 1.15 + .25 * pal, -78, fold=.9, stiff=6)
    out += finger_plates(m, paint=edge(1.25), ridge_=1.5 if sov else .9, point=5.2 if sov else 3.4)
    mid = lambda x: arc(x) * .50 + 6; sc = lambda x: (3.2 if sov else 2.2) * np.cos((np.interp(x, KX, [0, 1, 2, 3])) * 2 * np.pi)
    out.append(handplate(lambda x: arc(x) - 17, lambda x: arc(x) + 4.5 + sc(x), 6.2, m, bosses=3.8, nu=11, nv=44, W=knuckled, name='knuckles', th=1.5, paint=tr))
    out.append(handplate(lambda x: mid(x) - 2, lambda x: arc(x) - 11.5 + .6 * sc(x), 4.6, m, crown=1.2, flute=1.3, nu=9, nv=44, th=1.5, paint=tr))
    out.append(handplate(lambda x: 15 + 0 * x, lambda x: mid(x) + 4, 6.4, m, crown=1.2, flute=1.1, nu=7, nv=36, th=1.5, paint=tr)); out.append(handplate(lambda x: 3 + 0 * x, lambda x: 21 + 0 * x, 8.1, m, crown=1.2, nu=5, nv=26, th=1.5, paint=tr))
    out.append(handplate(lambda x: -13 + 0 * x, lambda x: 9 + 0 * x, 9.7, m, crown=1.2, nu=6, nv=26, W=one([[0, 20, 0.]]), th=1.5, paint=tr))
    for i, X_ in enumerate((XL, XR)):
        for z, l in ((15, 9.6), (30, 7.9), (57, 6.0)): x = np.interp(z, ZW, X_) * .84; out.append(rivet(H.back(np.array(float(x)), np.array(float(z)), l), nrm([(-.4, .4)[i], .9, 0]), 2.0, brass, 'Hand'))
    # the bell: flutes run out from the wrist to a scalloped, rolled edge
    n = 14; dip = 16. if sov else 7.; amp = 3.3; fl = lambda e, a, b, U, V: amp * np.abs(np.cos(V * np.pi * n)) ** .6 * smoothstep(.05, .7, U) - .5; zend = lambda a: -104 - dip * np.abs(np.cos(a * D2R / 2)) ** (5 if sov else 2) + dip * .5
    def S(U, V): a = V * 360.; z = -5 + (zend(a) + 5) * U; return H.limb(z, a, 10.2 + 14 * U ** 1.7, True)
    out.append(sheet(S, lines(14, 99, (1.2,)), around(84), m, 1.6, True, W=armw, rim=BEVEL(1.6, .6), name='cuff', h=fl, paint=filigree if sov else None)); a = np.arange(56) * 360 / 56; out.append(cord(H.limb(zend(a), a, 24.2 + amp * np.abs(np.cos(a * D2R / 2 * n)) ** .6, True), 2.4, trim, armw, 7, True, name='roll'))
    for q in range(n): a = (q + .5) * 360 / n; z = zend(a) + 9; p, k = on(z, a, 10.2 + 14 * ((-5 - z) / (-5 - zend(a))) ** 1.7 - .35); out.append(rivet(p, k, 2.1, brass, at_z(-98)))
    out.append(ring(-3.5, -12 if sov else -8.5, 11.2, brass, 1.4, 3, 48, W=armw, rim=ROUND(1.4), name='edge'))
    # the vambrace: two shells hinged on the little finger's side and strapped on the thumb's
    e0, e1 = -86, -214; lf = lambda z, a: 5.0 + 2.0 * np.exp(-(wrap(a) / 6) ** 2) + 2.2 * smoothstep(e1 + 22, e1, z); bd = border(5, .8, .8); dp = 13 if sov else 6
    out.append(sheet(lambda U, V: H.limb(e0 + (e1 - e0) * U - dp * U * np.cos((V * 2 - 1) * np.pi / 2) ** 3, V * 200 - 100, lf(e0 + (e1 - e0) * U, V * 200 - 100), True), lines(12, 130, (1.2, 4, 5.8)), lines(36, 170, (1.2, 4, 5.8)), m, 1.7, W=armw, rim=BEVEL(1.7, .6), name='vambrace', h=bd, paint=edge(4.4)))
    out.append(sheet(lambda U, V: H.limb(-88 - 122 * U, 93 + V * 174, 3.6 + 0 * U, True), lines(9, 122, (1.2, 4, 5.8)), lines(24, 140, (1.2, 4, 5.8)), m, 1.6, W=armw, rim=BEVEL(1.6, .6), name='vambrace2', h=bd, paint=edge(4.4)))
    for z in (-126, -190):
        out.append(strap(z, 230, 316, 15, 6.6, dz=2)); out += strap_buckle(z + 1.2, 274, 15, 6.6, brass if sov else 'iron'); out.append(keeper(z + 1.6, 291, 15, 8.4, 'strap')); out += studs([on(z + .2, 237, 8.3), on(z + 1.9, 311, 8.3)], 2.3, brass, washer=True)
    for z in (-124, -158, -192):
        out.append(sheet(lambda U, V, z=z: H.limb(z - 10 + 20 * V, 97 + (U - .5) * 28, 7.0, True), lines(6), lines(3), 'iron', 1.3, W=armw, name='hinge')); p = np.array([on(z - 10 + 20 * t, 97, 8.)[0] for t in np.linspace(0, 1, 4)]); out.append(cord(p, 2.1, 'iron', armw, 7)); out += studs([on(z + s, 97 + q, 8.2) for s in (-6, 6) for q in (-9, 9)], 1.6)
    out += elbow_plates(m, rivets=brass, paint=edge(4.)); out += [mailsleeve(-196, -318, 2.0)] if sov else arming('cloth', -196, -318, 1.7)
    if sov:
        p = H.back(np.array(6.), np.array(44.), 8.2); out += bezel(p, (0, 1, -.08), (1, 0, 0), 16, 23, 'gilt', 'Hand') + gem(p, (0, 1, -.08), (1, 0, 0), 16, 23, 7.5, 'gem', 'Hand')
        return dict(parts=out, mats=dict(steel=lambda d: M.steel(d, '434851', 3, .68, .5, .5, .06, .35), gilt=lambda d: M.steel(d, 'b8955a', 6, .70, .7, .7, .0, .3), leather=lambda d: glove_leather(d, '1f1c1d', '6a5630'), strap=lambda d: M.leather(d, '2a2020', 7, .5), iron=lambda d: M.steel(d, '3f4147', 5, .55, .6, .6, .1), gem=lambda d: M.crystal(d, '3f8fe6'), mail=lambda d: M.mail(d, '4a4d54')))
    return dict(parts=out, mats=dict(steel=lambda d: M.steel(d, '9b9fa4', 3), leather=lambda d: glove_leather(d, '4a3324'), strap=lambda d: M.leather(d, '5a3a24', 7, .6), iron=lambda d: M.steel(d, '6f6d6b', 5, .52, .6, .7, .5), brass=lambda d: M.steel(d, 'a88d5c', 6, .66, .7, .7, .0), cloth=lambda d: M.cloth(d, '7d705a', 3)))
def sovereign(): return iron_plate(True)
def gild(d, w):
    """a strip of brass let into the edge of a plate, standing a hair proud"""
    o = d.like(); M.steel(o, 'b8955a', 6, .70, .7, .7, .0, .3); m = smoothstep(w + .12, w - .12, d.e) * d.top; d.blend(o, m, .22); g = np.exp(-((d.e - w - .25) / .28) ** 2) * d.top; d.H -= .14 * g; d.col *= (1 - .5 * g)[:, None]
def filigree(d):
    """brass scrollwork let into the bell between its flutes"""
    n = 14; an = np.degrees(np.arctan2(d.P[:, 0], d.P[:, 1])) % 360; q = (an / 360 * n) % 1 - .5; u = smoothstep(-5, -108, d.P[:, 2]); s = np.abs(q); v = u * 1.; w = .5 * .62 * smoothstep(.22, .80, v) * smoothstep(1.02, .84, v); mm = 360 / n * D2R * 58; li = np.minimum(np.abs(s - w) * mm, np.where((v > .24) & (v < .95), np.abs(s - .5 * w * np.abs(np.sin((v - .24) * 13.3))) * mm, 9)); m = smoothstep(.62, .38, li) * d.top * (v > .22) * (v < .97); o = d.like(); M.steel(o, 'b8955a', 6, .70, .7, .7, .0, .3); d.blend(o, m, .12)
def mailsleeve(z0, z1, lift, W=None, wave=0., mat='mail', folds=1.): return sheet(limb_ring((lambda a: z0 + wave * np.sin(a * D2R * 3)), z1, lift, .6), lines(max(8, int(abs(z1 - z0) / 7))), around(48), mat, 1.6, True, W=W, h=lambda e, a, b, U, V: folds * (.8 * np.sin(a * .30 + 2 * np.sin(V * 6.28)) * np.exp(-((z0 + (z1 - z0) * U - ELB) / 30) ** 2) + .35 * np.sin(V * 6.28 * 9 + a * .05)), name='mailsleeve')
def arming(mat, z0, z1, lift, rows=18, deep=.9, name='arming', W=None, seams=22):
    """a quilted sleeve worn under plate, gathered in the crook of the elbow"""
    f = lambda e, a, b, U, V: deep * (np.abs(np.sin(V * np.pi * rows)) ** .5 - .6) + 1.1 * np.sin(a * .42 + 1.5 * np.sin(V * 6.28 * 2)) * np.exp(-((z0 + (z1 - z0) * U - ELB) / 34) ** 2)
    def pt(d): an = (np.degrees(np.arctan2(d.P[:, 0], d.P[:, 1])) % 360) / 360 * rows; q = (an - np.round(an)) * 2 * np.pi * 45 / rows; seam(d, q, .3, .8, .35); stitch(d, q, d.a, 'b8a987', 3.8, .55, .36, .25)
    return [sheet(limb_ring(z0, z1, lift, .6), lines(max(10, int(abs(z1 - z0) / 5))), around(rows * 3), mat, 1.4, True, W=W, h=f, name=name, paint=pt)]
def elbow_plates(mat, up=True, rivets='brass', W=None, paint=None):
    """a cup over the point of the elbow with its wing, two lames each way, and the plate of the upper arm"""
    out = []; e = ELB; bd = border(4.5, .8, .6)
    def dome(U, V): s, t = V * 2 - 1, U * 2 - 1; q = np.hypot(s * .92, t); a = s * 104 * (1 - .30 * t * t); z = e + 2 + t * 33 * (1 - .10 * s * s); return H.limb(z, a, 9.4 + 11 * np.maximum(1 - q ** 2, 0) ** .75 + 2.4 * np.exp(-(a / 6) ** 2) * np.maximum(1 - t * t, 0), .7)
    We = one([[0, 40, e]], 'ElbowHelp') if 'ElbowHelp' in ix else None; out.append(sheet(dome, lines(15, 68, (1.2, 3.7, 5.3)), lines(28, 170, (1.2, 3.7, 5.3)), mat, 1.8, W=We, rim=BEVEL(1.8, .6), name='elbow', h=bd, paint=paint))
    for z0, z1, l, w in ((e + 18, e + 40, 4.4, at_z(e + 40)), (e - 50, e - 18, 3.4, at_z(e - 40))): out.append(sheet(lambda U, V, z0=z0, z1=z1, l=l: H.limb(z0 + (z1 - z0) * U, V * 220 - 110, l + 0 * U, .7), lines(4, 24, (1.2,)), lines(22, 160, (1.2,)), mat, 1.6, W=w, rim=BEVEL(1.6, .6), name='elame', paint=paint))
    if up: out.append(ring(e - 40, -452, lambda z, a: 5.0 + 1.4 * np.exp(-(wrap(a) / 7) ** 2) + 2.4 * smoothstep(-420, -452, z), mat, 1.7, 8, 44, .7, (1.2, 4, 5.8), W=armw, rim=BEVEL(1.7, .7), name='rerebrace', h=border(5, .8, .7), paint=paint)); a = np.arange(52) * 360 / 52; out.append(cord(H.limb(-451., a, 7.6, .7), 2., mat, armw, 8, True))
    out += [rivet(*on(e + 2, s * 95, 8.0, .7), 2.8, rivets, We, washer=True) for s in (-1, 1)]; return out
def glove_leather(d, base, thread='8a7350', seams=True, sm=.36):
    """a sewn glove: seams along the sides of the fingers, three darts on the back, lighter where it is gripped with"""
    M.leather(d, base, 2, .6, None, 1., sm); f = d.fid > -.5
    if seams:
        s = np.where(f, 1., 0.)
        for a in (92, -92): q = wrap(d.fu - a) * .15; w = s * smoothstep(6, 12, d.ft) * smoothstep(1.02, .9, d.ft / 80); seam(d, q, .38, .55, .4, w); stitch(d, q - 1.5, d.ft, thread, 3.6, .55, .34, .3, w * (np.abs(q) < 4))
    over(d, np.minimum(rgb(base) * 1.5 + .05, 1), d.pal * .35 * smoothstep(-.3, .5, fbm(d.P, 14, 3, .5, 9)))
def band(z, w, lift, mat, th=1.8, W=None, paint=None): return [ring(z - w / 2, z + w / 2, lift, mat, th, 4, 48, W=W, soft=True, name='band', paint=paint or (lambda d: hem(d, 2.2, 'a58c5c')))]
# ---- the hunter of Hollowdeep's, the plain leather, and what they share ------------------------------------------------------
def leather_arms(deep=False):
    T_ = 'a58c5c' if not deep else '7f8790'; sew = lambda at=2.4, p=4.6: (lambda d: hem(d, at, T_, p))
    out = glove('leather', lambda N, pal, own, z: 1.35 + .35 * pal, -74, fold=1.9)
    bx = lambda s, f=.80: (lambda z: np.interp(z, ZW, [XL, XR][s]) * f)
    if deep:
        q = lambda x: 58 + 4 * np.cos((x - 8) / 30 * np.pi * .8); out.append(handplate(lambda x: 14 + .010 * (x - 8) ** 2, q, 3.8, 'iron', x0=lambda z: -24 + 0 * z, x1=lambda z: 40 + 0 * z, nu=11, nv=22, crown=2.6, lap=1., th=1.8, W='Hand', h=border(5, .8, .8), rim=BEVEL(1.8, .6), name='deepplate')); p = H.back(np.array(8.), np.array(37.), 6.4); out += bezel(p, (.02, 1, -.1), (1, 0, 0), 16, 23, 'iron', 'Hand') + gem(p, (.02, 1, -.1), (1, 0, 0), 16, 23, 8., 'gem', 'Hand')
        for x, z in ((-20, 19), (36, 20), (-20, 57), (36, 57)): out.append(rivet(H.back(np.array(float(x)), np.array(float(z)), 5.4), (.0, 1, -.1), 2., 'iron', 'Hand'))
    else: out.append(handplate(lambda x: 6 + .008 * x * x, lambda x: arc(x) - 13, 3.4, 'panel', W=None, th=2.0, x0=bx(0), x1=bx(1), nu=11, nv=22, crown=1.2, rim=ROUND(2.), lap=1.2, paint=lambda d: (hem(d, 2.8, T_), stitch(d, d.e - 5.6, d.run, T_, 4.6, where=d.top)), name='backpanel'))
    # rolls of padding over the knuckles, a pad on each finger
    out.append(handplate(lambda x: arc(x) - 14, lambda x: arc(x) + 5, 5.4, 'panel', W=knuckled, th=2.2, x0=bx(0, .92), x1=bx(1, .95), nu=9, nv=44, bosses=2.6, rim=ROUND(2.2), paint=sew(), name='guard', h=lambda e, a, b, U, V: -1.1 * np.exp(-((((np.interp(b + 8, KX, [0, 1, 2, 3]) + .5) % 1 - .0) * (((np.interp(b + 8, KX, [0, 1, 2, 3]) + .5) % 1) < .5) + (1 - (np.interp(b + 8, KX, [0, 1, 2, 3]) + .5) % 1) * (((np.interp(b + 8, KX, [0, 1, 2, 3]) + .5) % 1) >= .5)) / .07) ** 2) * ease(e / 4)))
    for d in DIG[1:]: L = H.dig[d]['L']; out.append(lame(d, 3.5, L[1] - 4, 62, 2.6, 'panel', None, 1.6, 5, 11, 1.5, .4, 0, 'fpad', paint=sew(1.9, 3.8))); out.append(lame(d, L[1] + 4, L[2] - 1, 58, 2.5, 'panel', None, 1.5, 4, 10, 1., .3, 0, 'fpad', paint=sew(1.7, 3.6)))
    L = H.dig['Thumb']['L']; out.append(lame('Thumb', L[1] * .45, L[1] - 3, 52, 3.0, 'panel', None, 1.6, 6, 11, 1.5, .4, 0, 'fpad', paint=sew(1.9, 3.8)))
    out += band(-40, 12, 3.4, 'panel', paint=sew())
    # the bracer: thick leather, open along the inside of the arm and laced shut
    z0, z1 = -62, -212; lf = lambda z, a: 3.4 + .8 * bump(z, z0 - 5, 5) + 1.0 * bump(z, z1 + 6, 6)
    def S(U, V): a = 194 + V * 332; s = np.abs(V * 2 - 1); z = z0 + (z1 - z0) * U - 14 * smoothstep(.62, 0, s) * U + 6 * smoothstep(.5, 0, s) * (1 - U); return H.limb(z, a, lf(z, a), True)
    def emboss(e, a, b, U, V):
        an = V * 332 - 166; z = -(a + 56); x = an * .72; mz = (z + 139) / 52; q = np.maximum(np.abs(x) / (30 - 6 * mz), np.abs(mz)); box = (1 - q) * 28; inside = smoothstep(4, 6.5, box); v = np.minimum(np.abs(np.abs(np.sin(z / 14.) * 10) - np.abs(x)), np.abs(np.abs(np.cos(z / 14.) * 10) - np.abs(x))); return 1.6 * smoothstep(-.6, .9, box) - 1.5 * smoothstep(3.4, 4.6, box) + 1.45 * inside * np.exp(-(v / 1.7) ** 2) + .35 * np.sin(a / 11 + 1.2 * np.sin(b / 17)) * np.exp(-(np.abs(b) - 80) ** 2 / 900) * ease(e / 8)
    def brace(d):
        hem(d, 3., T_, 5.); z = -(d.a + 56); x = d.b * .92; mz = (z + 139) / 52; q = np.maximum(np.abs(x) / (30 - 6 * mz), np.abs(mz)); box = (1 - q) * 28; seam(d, box - 4.2, .3, .7, .35, d.top); inside = smoothstep(4.5, 6, box) * d.top; v = np.minimum(np.abs(np.abs(np.sin(z / 14.) * 10) - np.abs(x)), np.abs(np.abs(np.cos(z / 14.) * 10) - np.abs(x))); lo = inside * smoothstep(1.6, 2.4, v); d.col *= (1 - .30 * lo)[:, None]; pip = np.hypot((d.a % 2.6) - 1.3, (d.b % 2.6) - 1.3); d.H -= .16 * np.exp(-(pip / .55) ** 2) * lo; seam(d, v - 1.9, .2, .5, .25, inside)
    out.append(sheet(S, lines(32, 150, (1.4, 3.)), lines(66, 230, (1.4, 3.)), 'bracer', 2.8, W=armw, rim=ROUND(2.8), name='bracer', paint=brace, h=emboss))
    out.append(ring(z0 - 5, z1 - 6, 1.0, 'cloth', 1.2, 14, 44, W=armw, name='lining', h=lambda e, a, b, U, V: .5 * np.sin(a * .5 + 2 * np.sin(V * 12.6))))
    Z = np.linspace(z0 - 9, z1 + 8, 8)
    for i, z in enumerate(Z):
        for s in (-1, 1): p, n = on(z, 180 + s * 19.5, lf(z, 0)); out.append(lathe([(2.9, -.4), (2.8, .5), (2.0, .85), (1.4, -1.)], p, n, 'iron', at_z(z), 9, 'eyelet', 'eyelet'))
    for s in (-1, 1):
        P = []
        for i in range(7): q = s * (1 if i % 2 == 0 else -1); P += [on(Z[i], 180 + q * 19.5, 1.6)[0], on(Z[i] - .5, 180 + q * 15, 4.9)[0], on((Z[i] + Z[i + 1]) / 2, 180, 3.7 + (1.8 if (i % 2 == 0) == (s > 0) else 0))[0], on(Z[i + 1] + .5, 180 - q * 15, 4.9)[0], on(Z[i + 1], 180 - q * 19.5, 1.6)[0]]
        out.append(cord(along(catmull(np.array(P), 6), 92), 1.35, 'lace', armw, 5))
    out += bow(Z[-1], 180, 5.4, 'lace')
    zb = (-84, -186) if not deep else (-108, -190)
    for z in zb: out.append(strap(z, 212, 508, 16, 6.2, dz=0, n=40)); out += strap_buckle(z, 312, 16, 6.2); out.append(keeper(z, 326, 16, 7.9, 'strap')); out += studs([on(z, 217, 7.9), on(z, 503, 7.9)], 2.3, washer=True)
    if deep:          # the iron band and its six stones
        out.append(ring(-60, -94, 6.4, 'iron', 2.0, 9, 60, W=armw, rim=BEVEL(2., .7), near=(1.4, 4.2, 6.), h=border(5.1, .8, 1.), name='gemband')); W = at_z(-77)
        for i in range(6): p, n = on(-77, i * 60., 6.2); y = np.cross(n, (0, 0, 1.)); out += bezel(p, n, y, 11, 15, 'iron', W) + gem(p, n, y, 11, 15, 5.4, 'gem', W); out += [rivet(*on(-77 + s, i * 60. + 30, 6.4), 1.9, 'iron', W) for s in (-7, 7)]
    out += elbow_pad(sew=sew)
    a = dict(leather=lambda d: glove_leather(d, '49301e'), panel=lambda d: M.leather(d, '5f3d24', 4, .7), bracer=lambda d: M.leather(d, '5c3821', 5, .75), strap=lambda d: M.leather(d, '33221a', 6, .6), lace=lambda d: M.leather(d, '7a5c39', 8, .5), cloth=lambda d: M.cloth(d, '7d705c', 3), iron=lambda d: M.steel(d, '7a7672', 5, .55, .6, .6, .5))
    if deep: a.update(leather=lambda d: glove_leather(d, '3a2b26', T_), panel=lambda d: M.leather(d, '45342d', 4, .7), bracer=lambda d: M.leather(d, '4a372e', 5, .7), strap=lambda d: M.leather(d, '241c1b', 6, .6), iron=lambda d: M.steel(d, '6b717a', 5, .60, .7, .6, .25), gem=lambda d: M.crystal(d, '4fa9f5'), cloth=lambda d: M.cloth(d, '4c4a4c', 3))
    return dict(parts=out, mats=a)
def hollowdeep(): return leather_arms(True)
def bow(z, a, l, mat, W=None, r=1.35, k=1.):
    W = at_z(z) if W is None else W; out = []; p0 = on(z, a, l)[0]
    for s in (-1, 1):
        P = np.array([p0, on(z - 5 * k, a + s * 8 * k, l + 2.3)[0], on(z - 4 * k, a + s * 17 * k, l + 1.4)[0], on(z + 5 * k, a + s * 14 * k, l + 1.2)[0], on(z + 2 * k, a + s * 3 * k, l + 1.2)[0]]); out.append(cord(along(catmull(P, 8), 16), r, mat, W, 5)); P = np.array([p0, on(z + 9 * k, a + s * 5 * k, l + .3)[0], on(z + 20 * k, a + s * 10 * k, l - .2)[0], on(z + 31 * k, a + s * 7 * k, l - .4)[0]]); out.append(cord(along(catmull(P, 8), 12), r, mat, W, 5))
    return out + [cord(np.array([on(z, a + q, l + .8)[0] for q in (-4 * k, 0, 4 * k)]), r * 1.8, mat, W, 7)]
def elbow_pad(mat='panel', mat2='bracer', strap_='strap', sew=None):
    e = ELB; out = []
    def S(U, V, k=1., l=3.0): s, t = V * 2 - 1, U * 2 - 1; a = s * 88 * k * (1 - .24 * t * t); z = e - 2 + t * 38 * k * (1 - .16 * s * s); q = np.hypot(s, t); return H.limb(z, a, l + 4.2 * np.maximum(1 - q * q, 0), .3)
    out.append(sheet(S, lines(12, 80, (1.2, 2.6)), lines(22, 130, (1.2, 2.6)), mat2, 2.6, W=None, rim=ROUND(2.6), name='elbowpad', paint=sew(3.))); out.append(sheet(lambda U, V: S(U, V, .66, 6.6), lines(9, 56, (1.2,)), lines(16, 90, (1.2,)), mat, 2.4, W=None, rim=ROUND(2.4), name='elbowpad2', paint=sew(2.6)))
    for z in (e + 24, e - 30): out.append(sheet(limb_ring(z - 7, z + 7, lambda z_, a: 1.9 + 5.8 * smoothstep(100, 70, np.abs(wrap(a))), .3), lines(3), around(44), strap_, 1.6, True, W=None, name='elbowstrap', paint=lambda d: hem(d, 2., 'a08a60'))); out += strap_buckle(z, 232, 14, 1.7, W=one([on(z, 232, 0)[0]]))
    return out

# ---- cloth ---------------------------------------------------------------------------------------------------------------------
def drape(z, V, seed=1, amp=2., lam=46., elbow=1.6):
    """folds that spiral round a loose sleeve, and those that gather in the crook of the elbow"""
    t = V * 2 * np.pi; h = 0
    for j, (m, k) in enumerate(((1, 1.), (-2, .72), (2, 1.35), (-1, .55))): ph = m * t + z * 2 * np.pi / (lam / k) + seed * 2.1 * (j + 1) + .9 * np.sin(t * (j % 2 + 1) + z / 31. + seed); r = (1 - np.abs(np.sin(ph / 1.))) ** 1.7; h = h + r * (.35 + .65 * (.5 + .5 * np.sin(t * (1 + j % 2) + z / 23. + seed * 1.7 + j * 2))) * (1., .8, .55, .7)[j]
    g = np.exp(-((z - ELB) / 26) ** 2) * (.35 + .65 * (.5 - .5 * np.cos(t))); return amp * (h - .7) + elbow * g * (1 - np.abs(np.sin(z * .19 + 1.3 * np.sin(t * 2 + seed)))) ** 1.3 * 2 - elbow * g * .6
def sleeve(z0, z1, lift, mat, nu=50, nv=64, seed=1, amp=2., lam=46., inner=3., th=1.3, W=None, paint=None, name='sleeve', ends=8., soft=.8, rim=None, near=(1.6,)):
    f = z0 if callable(z0) else (lambda a: 0 * a + z0); return sheet(limb_ring(f, z1, lift, soft), lines(nu, abs(z1 - f(0.)), near), around(nv), mat, th, True, W=W, h=lambda e, a, b, U, V: drape(f(V * 360) * (1 - U) + z1 * U, V, seed, amp, lam) * (ease(e / ends) if ends else 1), name=name, paint=paint, inner=inner, rim=rim)
def wound(z0, z1, w, lift, mat, a0=0., W=None, seed=1, th=1.0, per=27, over_=1.2, wrinkle=.5, name='wound', paint=None, twist=1, tilt=0.):
    """a strip wound round the arm from z0 to z1, each turn lying on the one before it"""
    pitch = w * .66; turns = abs(z1 - z0) / pitch; sg = np.sign(z1 - z0); n = int(turns * per)
    def S(U, V): a = a0 + twist * U * turns * 360; zz = z0 + (z1 - z0) * U + sg * (V - .5) * w + tilt * np.sin(a * D2R); l = lift + over_ * (1 - V) * 1.35 + .25 * np.sin(a * D2R * 3 + zz * .2) - (lift - .2) * (1 - ease(U * turns / .22)); return H.limb(zz, a, l, .8)
    def h(e, a, b, U, V): t = U * turns * 2 * np.pi; return wrinkle * ((1 - np.abs(np.sin(b * .34 + 1.4 * np.sin(t * 1.3 + seed) + .5 * t))) ** 1.6 * (.5 + .5 * np.sin(t * 1.9 + seed * 2)) + .35 * np.sin(t * 7.3 + b * .5)) * ease(e / 2.5)
    return sheet(S, np.linspace(0, 1, n + 1), lines(4, w, (1.1,)), mat, th, W=W or armw, h=h, name=name, paint=paint, inner=2.)
def palmwrap(z, tilt, ph, w, lift, mat, seed=1, th=1.0, wrinkle=.5, paint=None, over_=1.1, nv=46):
    """one turn of cloth round the palm, behind or before the thumb"""
    def S(U, V): a = V * 360.; zz = z + (U - .5) * w + tilt * np.sin((a - ph) * D2R); zz = np.minimum(zz, arc(H.palm_mid(zz)[0] + 40 * np.sin(a * D2R)) - 9); return H.palm(zz, a, lift + over_ * (1 - U) + .2 * np.sin(a * D2R * 3))
    return sheet(S, lines(4, w, (1.1,)), around(nv), mat, th, True, h=lambda e, a, b, U, V: wrinkle * ((1 - np.abs(np.sin(a * .40 + 1.5 * np.sin(V * 12.6 + seed) + 6.28 * V * 2))) ** 1.6 * (.5 + .5 * np.sin(V * 18.8 + seed * 2)) + .3 * np.sin(V * 6.28 * 11)) * ease(e / 2.5), name='palmwrap', paint=paint, inner=2.)
def frayed(d):
    """the torn edge of a linen strip"""
    m = smoothstep(1.6, .2, d.e) * d.top; f = fbm(np.stack([d.run / .5, d.e / 4, d.e * 0], 1), 1., 2, .5, 3); d.H -= .22 * m * (f > 0); d.col *= (1 - .25 * m * (f > .1))[:, None]; seam(d, d.e - 2.2, .10, .5, .12, d.top)
def bandages(z1, mat='linen', hand=True, w=30, seed=1, knot=True):
    out = glove(mat, lambda N, pal, own, z: .55 + 0 * z, -20, dict(Thumb=9., Index=3.5, Middle=4.5, Ring=3.5, Little=2.), fold=.5, least=.45, rim=.8, relax=3)
    for i, (z, t, p, l) in enumerate(((-4, 3, 30, 1.0), (10, 6, 60, 1.3), (24, 8, 70, 1.6), (38, 9, 80, 1.9), (52, 8, 85, 2.2), (63, 5, 90, 2.6))): out.append(palmwrap(z, t, p, 22, l, mat, seed + i, paint=frayed, wrinkle=.8))
    out.append(palmwrap(30, -26, 90, 17, 3.7, mat, seed + 9, paint=frayed))
    t = abs(z1 + 8) / (w * .66) * 360; out.append(wound(z1, -8, w, 1.5, mat, 180 - t % 360, None, seed, paint=frayed, tilt=6., wrinkle=.95, over_=1.7))          # wound toward the hand, so that the edges lie to the player's eye
    if knot: out += knot_(z1 + 9, 20, 4.2, mat)
    return out
def knot_(z, a, l, mat, W=None, k=1.):
    """a flat knot with two torn tails"""
    W = at_z(z) if W is None else W; out = []
    for s, dz in ((-1, 13), (1, 19)):
        P = catmull(np.array([on(z, a, l + 1.6)[0], on(z + 4 * k, a + s * 7 * k, l + 2.2)[0], on(z + dz * .6 * k, a + s * 12 * k, l + .6)[0], on(z + dz * 1.3 * k, a + s * 13 * k, l + .9)[0]]), 6); P = along(P, 12); out.append(cord(P, np.interp(np.arange(12), [0, 2, 6, 11], [2.4, 3.2, 4.4, 4.9]) * k, mat, W, 8, False, .26, None, 'tail'))
    out.append(cord(along(np.array([on(z + q * 4 * k, a - 5 * q, l + 1.8 - 1.4 * q * q)[0] for q in (-1.2, -.5, 0, .5, 1.2)]), 9), np.array([2., 3.2, 3.9, 4.2, 4.3, 4.2, 3.9, 3.2, 2.]) * k, mat, W, 10, False, .72, None, 'knot')); out.append(cord(along(np.array([on(z + q * 1.5, a + 9 * q, l + 1.2 - 1.6 * q * q)[0] for q in (-1.3, -.6, 0, .6, 1.3)]), 9), np.array([1.6, 2.6, 3., 3.1, 3.1, 3.1, 3., 2.6, 1.6]) * k, mat, W, 8, False, .7, None, 'knot')); return out
LINEN = lambda base='b3a585': (lambda d: M.cloth(d, base, 3, 1.25))
def wraps(): return dict(parts=bandages(-196, seed=3), mats=dict(linen=LINEN('d0c5aa')))
def apprentice():
    out = bandages(-172, seed=1, knot=False); zo = lambda a: -160 - 24 * np.cos(a * D2R) * -1 * -1 + 0 * a          # longer beneath the arm, as it hangs
    lf = lambda z, a: 7 + 46 * smoothstep(-330, -150, z) ** 1.25 * (.62 + .38 * (.5 - .5 * np.cos(a * D2R))) + 3 * np.sin(a * D2R * 3 + 1) * smoothstep(-300, -150, z)
    out.append(sleeve(zo, -466, lf, 'robe', 44, 60, 4, 2.6, 70, 3., 1.6, paint=None, name='robe'))
    tb = lambda e, a, b, U, V: .5 * smoothstep(1., 2.4, e) + drape(zo(V * 360) - 24 * U, V, 4, 2.6, 70) * ease((zo(V * 360) * 0 + a + 1) / 8)
    out.append(sheet(lambda U, V: H.limb(zo(V * 360) + 1.5 - 24 * U, V * 360, lf(zo(V * 360) + 1.5 - 24 * U, V * 360) + 2.8, .8), lines(6, 24, (1.4,)), around(72), 'trim', 1.7, True, W=None, h=tb, name='trim', paint=trimwork, inner=4.))
    return dict(parts=out, mats=dict(linen=LINEN(), robe=lambda d: M.cloth(d, '4d5f78', 5, 1.5, .16), trim=lambda d: M.cloth(d, '9a8a62', 6, 1.2, .2)))
def trimwork(d, dark=.55, w=24.):
    """a woven border: two cords and a row of lozenges, raised thread"""
    c = d.a - w / 2; t = d.top; r = d.P[:, 2] * 0 + d.uv[:, 0]; q = np.abs(((r / 15.) % 1) - .5) * 15; k = q + np.abs(c) * 1.2; m = np.maximum(np.exp(-((k - 5.6) / .85) ** 2), smoothstep(2.6, 2.0, k)); m = np.maximum(m, np.exp(-((np.abs(c) - (w / 2 - 4)) / .8) ** 2)) * t; tw = .5 + .5 * np.sin((r + c) * 4.2); d.H += m * (.42 + .10 * tw); d.col *= (1 - (1 - dark) * .55 * m * (.8 + .2 * tw))[:, None]; d.sm += .16 * m
def traveler():
    rc = {'Thumb': 27., 'Index': 13., 'Middle': 15., 'Ring': 13.5, 'Little': 9.}; sew = lambda d: hem(d, 2.4, 'b39a68')
    out = glove('leather', lambda N, pal, own, z: 1.4 + .35 * pal, -38, rc, fold=1.9, rim=1.9, paint=lambda d: hem(d, 2.6, 'b39a68', 4., where=1. * (d.e < 7)))
    out.append(handplate(lambda x: 14 + .006 * (x - 6) ** 2, lambda x: arc(x) - 15, 3.4, 'panel', W=None, th=2., x0=lambda z: np.interp(z, ZW, XL) * .72, x1=lambda z: np.interp(z, ZW, XR) * .76, nu=9, nv=20, crown=1.1, rim=ROUND(2.), lap=1.2, paint=sew, name='backpanel'))
    for i in range(3):          # thongs drawn through the back, toward the knuckles
        x0, x1 = (KX[i] + KX[i + 1]) / 2 * .55 + 3, (KX[i] + KX[i + 1]) / 2 * .92; n = 6
        for q in range(n): a, b = q / n + .02, (q + .66) / n; P = np.array([H.back(np.array(x0 + (x1 - x0) * t), np.array(20 + 40 * t), l) for t, l in ((a, 4.0), (a + .02, 5.3), ((a + b) / 2, 5.7), (b - .02, 5.3), (b, 4.0))]); out.append(cord(P, 1.15, 'lace', None, 5, stack='thong', name='thong'))
    out.append(wound(-26, -98, 23, 3.0, 'wrap', 200, armw, 2, 1.7, 34, 1.9, .55, paint=lambda d: hem(d, 2.4, 'b39a68', 4.4), tilt=2.5)); 
    for z, a0 in ((-43, 0), (-84, 40)):
        a = np.arange(56) * 720 / 55; P = np.array([on(z + q / 360 * 3.6 - 3 + 2.0 * np.sin(q * D2R), q + a0, 6.7)[0] for q in a]); out.append(cord(P, 1.5, 'lace', armw, 6, name='tie')); out += bow(z, 25, 8., 'lace', k=.9, r=1.4)
    out += rolled(-206, 'linen', 5)
    return dict(parts=out, mats=dict(leather=lambda d: glove_leather(d, '553924', 'b39a68'), panel=lambda d: M.leather(d, '654429', 4, .7), wrap=lambda d: M.leather(d, '6b4527', 5, .75), lace=lambda d: M.leather(d, '3a271a', 8, .4), linen=LINEN('b6ab92')))
def rolled(z, mat, seed=1, puff=17., rolls=3, r=6.5, wid=18):
    """a shirt sleeve turned back on itself: the roll in layers, the loose cloth above it"""
    out = []
    for i in range(rolls):
        zc = z - i * wid * .46; l0 = 4.5 + 2.4 * (rolls - 1 - i) * -1 + 2.4 * rolls; k = 1 - .12 * i
        def S(U, V, zc=zc, l0=l0, i=i, k=k): a = V * 360; t = (U * 1.5 - .22) * np.pi; rr = r * k * (1 + .13 * np.sin(a * D2R * 3 + i * 2) + .07 * np.sin(a * D2R * 7 + i)); return H.limb(zc + wid * .55 * np.cos(t) * k + 2.2 * np.sin(a * D2R * 2 + i * 1.3), a, l0 - 5 + rr * np.sin(t) + .8 * np.sin(a * D2R * 5 + i), .8)
        out.append(sheet(S, lines(12), around(48), mat, 1.4, True, W=None, h=lambda e, a, b, U, V, i=i: .75 * (1 - np.abs(np.sin(V * 6.28 * 6 + a * .10 + i + 1.2 * np.sin(V * 12.6)))) ** 1.6 * np.sin(np.clip(U * 1.1, 0, 1) * np.pi), name='roll', paint=lambda d: seam(d, d.e - 5, .25, .7, .25, d.top)))
    out.append(sleeve(z - wid * .7, -468, lambda q, a: 8 + puff * smoothstep(z - 14, z - 90, q) * smoothstep(-520, -400, q), mat, 40, 52, seed, 3.7, 62, ends=3., name='sleeve')); return out
def shirt():
    out = rolled(-288, 'linen', 3, 20, 3); return dict(parts=out, mats=dict(linen=LINEN('cfc6b2')))
def tunic():
    zo = lambda a: -250 - 10 * np.cos(a * D2R); lf = lambda z, a: 9 + 17 * smoothstep(-380, -250, z) + 3 * np.sin(a * D2R * 2 + .6) * smoothstep(-360, -250, z); w = 34
    dr = lambda U, V, z: drape(z, V, 6, 2.6, 66)
    out = [sleeve(lambda a: zo(a) - 3, -468, lf, 'wear', 44, 72, 6, 2.6, 66, ends=0, name='sleeve'), sheet(lambda U, V: H.limb(zo(V * 360) - w * U, V * 360, lf(zo(V * 360) - w * U, V * 360) + 1.7, .8), lines(8, w, (1.4,)), around(72), 'trim', 2., True, W=None, h=lambda e, a, b, U, V: dr(U, V, zo(V * 360) - w * U) + .4 * smoothstep(1, 2.4, e), name='trim', paint=lambda d: trimwork(d, .55, w), inner=4.)]
    return dict(parts=out, mats=dict(wear=LINEN('d6d0c4'), trim=lambda d: M.cloth(d, 'd2ccc0', 6, 1.2, .2)), slots=dict(wear='Wear', trim='Trim'))
def doublet():
    zc = lambda a: -14 + 0 * a; out = []; W = armw
    # the cuff, turned back and buttoned
    def S(U, V): a = 270 + V * 384; z = -13 - 50 * U; return H.limb(z, a, 5.5 + 11 * U ** 1.4 + 3.4 * smoothstep(.88, .97, V), True)
    out.append(sheet(S, lines(10, 50, (1.3,)), lines(56, 330, (1.3,)), 'trim', 2.2, W=W, rim=ROUND(2.2), name='cuff', inner=3., paint=lambda d: (hem(d, 3., 'ffffff', 4.2), stitch(d, d.e - 5.4, d.run, 'ffffff', 4.2, where=d.top)), h=lambda e, a, b, U, V: .5 * np.sin(V * 6.28 * 5 + a * .06) * U * ease(e / 5)))
    for i in range(3): z = -23 - 14 * i; p, n = on(z, 286 + 1, 9.6 + 11 * ((-13 - z) / 50) ** 1.4); out += button(p, n, 4.3, at_z(z))
    def sl(d): an = wrap(np.degrees(np.arctan2(d.P[:, 0], d.P[:, 1])) - 176); q = an * .75; seam(d, q, .5, .8, .4, d.top); stitch(d, q - 2., d.a, 'ffffff', 4.2, .6, .4, .35, d.top * (np.abs(q) < 5)); stitch(d, q + 2., d.a, 'ffffff', 4.2, .6, .4, .35, d.top * (np.abs(q) < 5))
    out.append(sleeve(-30, -306, lambda z, a: 3.6 + 2.5 * np.exp(-((z - ELB) / 40) ** 2), 'wear', 60, 60, 2, 1.7, 44, W=None, ends=5., name='sleeve', paint=sl))
    # the slashed puff of the upper arm: a pale lining that swells between broad panes, gathered into a band
    prof = lambda z: np.sin(np.clip((z + 306) / -168, 0, 1) * np.pi) ** .62; n = 12
    out.append(sheet(limb_ring(-304, -474, lambda z, a: 6 + 22 * prof(z), .8), lines(26), around(n * 8), 'lining', 1.2, True, W=None, h=lambda e, a, b, U, V: 3.4 * np.abs(np.sin(V * np.pi * n)) ** .8 * np.sin(U * np.pi) ** .5 - 1.5 + .5 * np.sin(V * 6.28 * n * 2 + a * .1) + .8 * np.sin(a * .22 + 2 * np.sin(V * 6.28 * 3)) * np.exp(-(np.minimum(a, 180 - a) / 30) ** 2), name='puff'))
    for i in range(n): c = i * 360 / n; out.append(sheet(lambda U, V, c=c: H.limb(-303 - 171 * U, c + (V - .5) * (15.5 + 3 * np.sin(U * np.pi)), 7.6 + 26.5 * prof(-303 - 171 * U) + 1.2 * (1 - (V * 2 - 1) ** 2), .8), lines(18), lines(5, 20, (1.2,)), 'wear', 1.9, W=None, rim=ROUND(1.9), name='pane', paint=lambda d: hem(d, 2.4, 'ffffff', 4.2)))
    out.append(ring(-296, -311, lambda z, a: 7.6, 'trim', 2.2, 5, 52, .8, W=None, rim=ROUND(2.2), name='armband', paint=lambda d: hem(d, 2.6, 'ffffff', 4.2)))
    for a in (290, 200, 20, 110): p, n_ = on(-303.5, a, 7.6, .8); out += button(p, n_, 3.4, one([p]))
    return dict(parts=out, mats=dict(wear=LINEN('d6d0c4'), trim=lambda d: M.leather(d, 'd2c9bc', 6, .25, 'efe9df', .8, .30), lining=lambda d: M.cloth(d, 'cfc4a8', 7, 1.1, .30), brass=lambda d: M.steel(d, 'a88d5c', 6, .68, .7, .7, .0)), slots=dict(wear='Wear', trim='Trim', lining='Outfit_Doublet', brass='Outfit_Doublet'))
def button(p, n, r, W, mat='brass'): return [lathe([(r * .5, -1.), (r * .55, .5), (r * .98, .9), (r, 1.5), (r * .86, 2.), (r * .66, 1.95), (r * .55, 2.5), (r * .3, 2.95), (0, 3.05)], p, n, mat, W, 14, 'button', 'button%.0f' % r)]
def padded():
    q = lambda d: M.cloth(d, 'b3a283', 3, 1.4); th_ = '8d7c5b'; out = glove('leather', lambda N, pal, own, z: 1.2 + .3 * pal, -46, fold=1.3)
    # quilted pads: the back in long rolls, the fingers in short ones
    n = 9
    def back(d): u = d.b / 100 * n + .5; k = (u - np.round(u)) * 100 / n; seam(d, k, .3, .8, .35, d.top); stitch(d, k, d.a, th_, 4.2, .55, .4, .25, d.top * smoothstep(3, 5, d.e)); hem(d, 2.6, th_)
    out.append(handplate(lambda x: -30 + 0 * x, lambda x: arc(x) + 1, 3.0, 'quilt', W=None, th=2.2, x0=lambda z: np.interp(z, ZW, XL) * .97, x1=lambda z: np.interp(z, ZW, XR) * .97, nu=20, nv=72, lap=3., rim=ROUND(2.2), name='quiltback', paint=back, h=lambda e, a, b, U, V: 2.1 * np.abs(np.cos((b / 100 * n) * np.pi)) ** .55 * ease(e / 5)))
    for d in DIG:
        L = H.dig[d]['L']; cuts = [(3.5 if d != 'Thumb' else L[1] * .35, L[1] - 2.5), (L[1] + 2.5, L[2] - 1.8), (L[2] + 1.8, L[2] + (L[3] - L[2]) * .72)]
        for i, (a, b) in enumerate(cuts): r = max(1, round((b - a) / 9.5)); out.append(lame(d, a, b, 84 if d != 'Thumb' else 70, 2.0, 'quilt', None, 1.8, 3 + 3 * r, 11, 1.2 if i == 2 else 0, 0, 0, 'fquilt', paint=lambda q, r=r, a=a, b=b: (hem(q, 1.6, th_, 3.6, False), [stitch(q, q.a - (b - a) * j / r, q.b, th_, 3.6, .55, .36, .25, q.top) for j in range(1, r)]), h0=lambda e, A_, B_, U, V, r=r: 1.7 * np.abs(np.sin(U * np.pi * r)) ** .55 * np.minimum(1, ease(e / 3) + .15)))
    # the cuff and its strap, and the quilted sleeve
    out.append(ring(-22, -66, lambda z, a: 8.4 + 2.2 * smoothstep(-22, -66, z), 'quilt', 2.4, 10, 80, W=armw, rim=ROUND(2.4), h=lambda e, a, b, U, V: 1.8 * np.abs(np.cos(V * np.pi * 20)) ** .55 * ease(e / 6), name='cuff', paint=lambda d: hem(d, 3., th_)))
    out.append(strap(-42, 30, 392, 14, 13.0, n=44)); out += strap_buckle(-42, 32, 14, 14.0); out.append(keeper(-42, 48, 14, 15.7, 'strap'))
    m = 30
    def rowp(d): k = d.a % 12.6; k = np.minimum(k, 12.6 - k); seam(d, k, .3, .8, .35, d.top); stitch(d, k, d.uv[:, 0], th_, 4.6, .55, .42, .3, d.top)
    out.append(sheet(limb_ring(-58, -458, 3.4, .7), lines(m * 3), around(36), 'quilt', 2.2, True, W=None, h=lambda e, a, b, U, V: 2.6 * np.abs(np.sin(a / 12.6 * np.pi)) ** .55 + .7 * np.sin(V * 6.28 * 3 + a * .05) * np.exp(-((a - 200) / 40) ** 2) - .6, name='qsleeve', paint=rowp))
    return dict(parts=out, mats=dict(quilt=q, leather=lambda d: glove_leather(d, '5a4028'), strap=lambda d: M.leather(d, '4a3020', 6, .6), iron=lambda d: M.steel(d, '7a7672', 5, .55, .6, .6, .5)))
def chainmail():
    def half_mail(d):
        o = d.like(); M.mail(o, '8f9297', 2, 5.0); t = smoothstep(.46, .40, d.pal + .03 * fbm(d.P, 9, 2, .5, 4)) * (d.e > 1); g = np.exp(-((d.pal - .47) / .05) ** 2); d.blend(o, t, .9); d.H += .3 * g * (1 - t)
    out = glove('leather', lambda N, pal, own, z: 1.5 + .5 * (1 - pal), -44, fold=1.0, paint=half_mail)
    out.append(handplate(lambda x: 16 + .006 * (x - 6) ** 2, lambda x: arc(x) - 18 + 2 * np.cos((x - 6) / 22), 4.0, 'steel', x0=lambda z: -30 + 0 * z, x1=lambda z: 44 + 0 * z, nu=10, nv=24, crown=3.2, flute=0, lap=1., th=1.7, W='Hand', h=lambda e, a, b, U, V: border(5, .8, .8)(e, a, b, U, V) + 1.3 * np.exp(-(b / 2.6) ** 2) * ease((e - 5) / 5), rim=BEVEL(1.7, .6), name='mailplate'))
    for x, z in ((-25, 21), (39, 21), (-25, 58), (39, 60)): out.append(rivet(H.back(np.array(float(x)), np.array(float(z)), 5.6), (0, 1, 0), 2.1, 'brass', 'Hand'))
    out.append(sheet(limb_ring(lambda a: -16 + 3 * np.sin(a * D2R * 4), -72, lambda z, a: 4.2 + 3 * smoothstep(-50, -18, z), True), lines(9), around(56), 'mail', 1.8, True, W=armw, name='mailcuff', h=lambda e, a, b, U, V: .9 * np.sin(V * 6.28 * 9 + 1) * (1 - U), inner=14.))
    # the guard: dark leather with steel splints under two straps
    z0, z1 = -62, -196; out.append(ring(z0, z1, 4.6, 'guard', 2.6, 12, 60, W=armw, rim=ROUND(2.6), near=(1.6, 4.), name='guard', paint=lambda d: (hem(d, 3.2, 'a58c5c'), None)[1]))
    for i in range(9):
        a = i * 40.; out.append(sheet(lambda U, V, a=a: H.limb(z0 - 9 + (z1 - z0 + 18) * U, a + (V - .5) * 17, 6.6 + 1.6 * (1 - (V * 2 - 1) ** 2), True), lines(9, 116, (1.2,)), lines(6, 13, (1.,)), 'steel', 1.7, W=armw, rim=BEVEL(1.7, .6), name='splint')); out += studs([on(z, a, 8.0) for z in (z0 - 14, z1 + 14)], 2.2, 'brass')
    for z in (z0 - 36, z1 + 36): out.append(strap(z, 120, 482, 15, lambda z_, a: 9.4, n=48)); out += strap_buckle(z, 340, 15, 9.4); out.append(keeper(z, 356, 15, 11.1, 'strap'))
    out.append(mailsleeve(-186, -464, 3.4, folds=1.5))
    return dict(parts=out, mats=dict(mail=lambda d: M.mail(d, '8f9297', 2, 5.2), leather=lambda d: glove_leather(d, '4c3423'), steel=lambda d: M.steel(d, '989ca1', 3), brass=lambda d: M.steel(d, 'a08a5e', 6, .62, .7, .7, .0), guard=lambda d: M.leather(d, '3a271c', 5, .7), strap=lambda d: M.leather(d, '6b4426', 6, .7), iron=lambda d: M.steel(d, '77746f', 5, .55, .6, .6, .5)))
def hunter():
    rng = np.random.default_rng(4); out = glove('leather', lambda N, pal, own, z: 1.5 + .35 * pal, -40, fold=2.0); T_ = 'c9b78c'
    out.append(handplate(lambda x: 10 + .008 * (x - 5) ** 2, lambda x: arc(x) - 12, 3.4, 'panel', W=None, th=2.2, x0=lambda z: np.interp(z, ZW, XL) * .82, x1=lambda z: np.interp(z, ZW, XR) * .84, nu=11, nv=24, crown=1.0, rim=ROUND(2.2), lap=1.2, name='backpanel', paint=lambda d: hem(d, 2.8, T_, 5.2), h=lambda e, a, b, U, V: .5 * np.sin(a * .23 + 1.4 * np.sin(b * .12)) * ease(e / 6)))
    for i in range(3):          # sinew drawn through in long stitches
        x0, x1 = (KX[i] + KX[i + 1]) / 2 * .5 + 3, (KX[i] + KX[i + 1]) / 2 * .9
        for q in range(5): t = (q + .5) / 5; x, z = x0 + (x1 - x0) * t, 20 + 38 * t; P = np.array([H.back(np.array(x + u), np.array(z + u * .5 * (-1) ** q), l) for u, l in ((-3.6, 4.0), (-2.6, 5.4), (0, 5.8), (2.6, 5.4), (3.6, 4.0))]); out.append(cord(P, .9, 'sinew', None, 5, stack='sinew', name='sinew'))
    # a strap across the knuckles that holds four teeth
    out.append(handplate(lambda x: arc(x) - 13, lambda x: arc(x) + 1.5, 4.6, 'band', W=knuckled, th=2., x0=lambda z: np.interp(z, ZW, XL) * .97, x1=lambda z: np.interp(z, ZW, XR) * .97, nu=5, nv=36, rim=ROUND(2.), name='toothband', paint=lambda d: hem(d, 2.2, T_, 4.6)))
    for i in range(4):
        p = H.back(np.array(KX[i] * (.97, .97, .97, .92)[i]), np.array(KZ[i] - 5.5), 3.8); k = (.95, 1.08, 1.02, .82)[i]; t = np.linspace(0, 1, 9); P = p + np.stack([0 * t + .5 * i * t, k * (19. * t - 4 * t ** 3), k * (13. * t ** 2)], 1); out.append(cord(P, k * 5.6 * np.array([1.06, 1.04, .97, .88, .76, .61, .44, .26, .10]), 'bone', one([p], knuckled), 9, False, .86, (0, 0, -1), 'tooth')); y = np.array([0, 0, 1.]); a = np.arange(14) * 2 * np.pi / 14; Q = p + np.stack([np.cos(a) * 6.4 * k, 0 * a + 2.4, np.sin(a) * 6.4 * k], 1); out.append(cord(Q, 1.3, 'sinew', one([p], knuckled), 5, True, 1., (0, 1, 0), 'lash', stack='lash%d' % i)); out.append(cord(Q + [0, 1.9, .3], 1.2, 'sinew', one([p], knuckled), 5, True, 1., (0, 1, 0), 'lash', stack='lashb%d' % i))
    out.append(wound(-24, -212, 40, 3.0, 'wrap', 160, armw, 5, 2.0, 32, 2.2, .9, paint=lambda d: hem(d, 3., T_, 5.4), tilt=4.))
    for i, z in enumerate((-60, -106, -150, -192)):
        out.append(ring(lambda a, z=z: z + 6 + 1.6 * np.sin(a * D2R + z), lambda a, z=z: z - 6 + 1.6 * np.sin(a * D2R + z), 7.8, 'band', 1.9, 3, 48, W=armw, rim=ROUND(1.9), name='band', paint=lambda d: hem(d, 2., T_, 4.6))); a = (8, -14, 16, -6)[i]; p, n = on(z + 1.6 * np.sin((a + z) * D2R), a, 11.3); W = at_z(z); y = nrm(np.cross(n, (0, 0, 1.)) * .35 + np.array([0, 0, 1.])); t = np.linspace(-1, 1, 11)
        out.append(cord(p + y * (t * 12)[:, None] + n * (-.9 * t ** 2)[:, None], np.array([2.3, 3.5, 3.3, 2.7, 2.35, 2.2, 2.35, 2.7, 3.3, 3.5, 2.3]), 'bone', W, 9, False, .9, n, 'toggle')); 
        for s in (-1.3, 1.3): a_ = np.arange(12) * 2 * np.pi / 12; x = np.cross(y, n); out.append(cord(p + y * s + (x * np.cos(a_)[:, None] * 3.2 + n * np.sin(a_)[:, None] * 2.9), 1.05, 'sinew', W, 5, True, 1., y, 'lash', stack='tlash'))
    # the pelt left on at the top
    out.append(ring(-206, -222, 6.2, 'fur', 2.4, 4, 44, W=armw, name='pelt'))
    for row, (z, m, ln_, l) in enumerate(((-206, 40, 24, 8.2), (-211, 42, 29, 7.2), (-215, 40, 33, 5.6))):
        for i in range(m):
            a = (i + rng.uniform(-.35, .35) + row * .5) * 360 / m; g = ln_ * rng.uniform(.75, 1.2); bend_ = rng.uniform(2, 7); sw = rng.uniform(-9, 9); t = np.linspace(0, 1, 5); P = np.array([on(z - g * q, a + sw * q * q, l - 1.2 + bend_ * np.sin(q * 2.3) - 2.5 * q * q)[0] for q in t]); out.append(cord(P, 3.5 * rng.uniform(.8, 1.15) * np.array([.75, 1., .82, .5, .1]), 'fur', at_z(z), 5, False, .42, None, 'tuft', stack='tuft%d' % (i % 4)))
    return dict(parts=out, mats=dict(leather=lambda d: glove_leather(d, '4a3a2a', T_), panel=lambda d: M.hide(d, '57442f', 4), wrap=lambda d: M.hide(d, '4e3d2b', 5), band=lambda d: M.leather(d, '26211c', 6, .5), bone=lambda d: M.bone(d, 'cdbf9f'), sinew=lambda d: M.leather(d, 'a8946a', 8, .4, None, .4), fur=lambda d: M.fur(d, '40352a', '8a7760')))
