"""Every piece worn on the first-person arms. ./run.sh LeatherArms   (see run.sh)"""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from gearlib import *
from piece import *
import paint as PT
from paint import rgb, mix, mixc
bpy.ops.wm.read_factory_settings(use_empty=True)
ARGS = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
RES = int(next((a for a in ARGS if a.isdigit()), 2048))
B = Base(); arm = B.arm
LEA, DARK, IRON, PLATE, EDGE, CHAIN, WOOL, LIN, PAD, SEAM, ROBE, RTRIM, ROPE = map(rgb, ('6b4529', '3b281b', '4d4f54', '8d9095', '5a5c61', '74777c', '5b5446', 'b9ab8a', 'a89a78', '7d715a', '4d5a6e', '8b7f62', 'a08f6a'))
bump = lambda z, c, w: np.exp(-((np.asarray(z, float) - c) / w) ** 2)
JT = {d: ([0] + list(np.cumsum((armlib.THUMB_LEN if d == 'Thumb' else armlib.FINGER[d][1])))) for d in FN + ['Thumb']}

HEM = -91         # gloves run this far up the forearm under whatever goes over them
# ------------------------------------------------------------------ shared: how a glove is sewn
def sewn(thread='8a7350', points=True, sides=True, crease=1., pitch=4.4, raised=.35):
    th = rgb(thread) if isinstance(thread, str) else thread
    def f(c, p):
        X = c.X; fid = np.rint(X['fid']); t, u, v = X['ft'], X['fu'], X['fv']; wob = PT.fbm(c.P, 9, 2, 5) - .5
        for k, d in enumerate(FN + ['Thumb']):
            m = (np.abs(X['fid'] - k) < .3).astype(float)
            if not m.any(): continue
            a, b_, L = JT[d][1:4]; top = smoothstep(-1, 3, v); bot = smoothstep(0, -3, v)
            for j, jc in enumerate((a, b_) if k < 4 else (b_,)):
                for o, g in ((-4.2, .6), (-1.4, 1.), (1.5, .9), (4.4, .55)): PT.groove(c, t - jc - o - 2.6 * wob * (1 + abs(o) * .2), .55, .26 * g * crease, .30 * g * crease, m * top)
                for o, g in ((-1.6, .8), (.8, 1.)): PT.groove(c, t - jc - o - 2. * wob, .7, .24 * g * crease, .26 * g * crease, m * bot)
            if sides:
                w = m * smoothstep(2.5, 4.5, np.abs(u)) * smoothstep(4, 9, t) * smoothstep(L - 1, L - 6, t); s_ = v + .6
                PT.ridge(c, s_, .7, raised, w); PT.stitch(c, np.abs(s_) - 1.25, t, th, 3.4, .55, .30, .22, .05, w)
        if sides:   # the thumb is set in with a seam of its own
            m = (np.abs(X['fid'] - 4) < .3).astype(float); s_ = t - 19 - 2.5 * np.sin(u * .18); PT.ridge(c, s_, .7, raised, m); PT.stitch(c, s_ - 1.5, u * 1.4 + v, th, 3.6, .55, .3, .22, .05, m)
        if points:
            up = smoothstep(.35, .7, c.N[:, 1]) * smoothstep(17, 22, c.P[:, 2]) * smoothstep(76, 70, c.P[:, 2]) * (X['fid'] < -.5)
            for x0, x1 in ((-19, -8), (.8, .8), (19.5, 9)):
                s_ = c.P[:, 0] - (x1 + (x0 - x1) * np.clip((c.P[:, 2] - 20) / 55, 0, 1) ** .8); PT.ridge(c, s_, 1.0, raised * 1.3, up, .10); PT.stitch(c, np.abs(s_) - 1.6, c.P[:, 2], th, pitch, .58, .34, .26, .06, up)
    return f
def hem_line(thread, at=3.2, pitch=4.4): th = rgb(thread) if isinstance(thread, str) else thread; return lambda c, p: PT.stitch(c, c.E[:, 0] - at, c.along, th, pitch, .6, .42, .34, .12, c.outer * 1.)
def both_paints(*fs): return lambda c, p: [f(c, p) for f in fs]

def strap(z, wide, lift, mat, th=1.8, a0=0., span=360., n=36, W=None, bone=None, paint=None, tilt=0., smooth=(4, 5), name='strap'):
    zz = lambda s: (lambda a: z + s * wide / 2 + tilt * np.sin(a * D2R)); S = ring_surface(B, zz(-1), zz(1), lift, a0, span, smooth)
    cl = span >= 360; b = around(n) if cl else lines(n, 2 * np.pi * 36 * span / 360, (1.5,)); return plate(S, lines(2, wide, (1.2,)), b, mat, th, cl, ROUND(th), (0, 0) if cl else (0, 0), W=W, bone=bone, base=B, h=lambda D, T, Bm: -.35 * np.clip(1 - D / 1.2, 0, 1) ** 2, paint=paint, name=name)
def on(z, deg, lift, smooth=(4, 5)):
    """a point on the limb and the way out there"""
    r = float(B.r(z, deg, smooth)) + lift; n = np.array([math.sin(deg * D2R), math.cos(deg * D2R), 0]); return n * r + np.array([0, 0, z]), n
def ringpath(z, lift, n=40, tilt=0., smooth=(4, 5)):
    a = np.arange(n) * 360 / n; zz = z + tilt * np.sin(a * D2R); r = B.r(zz, a, smooth) + lift; return np.stack([np.sin(a * D2R) * r, np.cos(a * D2R) * r, zz], 1), np.stack([np.sin(a * D2R), np.cos(a * D2R), a * 0], 1)

# ------------------------------------------------------------------ leather
def hand_panel(col, worn, thread, z0=16., z1=80., w0=17., w1=27., x0=2.):
    """A second layer of leather sewn on the back of the hand: part of the glove's surface, so it moves with it."""
    def f(c, q):
        P = c.P; zc, hz = (z0 + z1) / 2, (z1 - z0) / 2; v = (P[:, 2] - zc) / hz; hw = w0 + (w1 - w0) * np.clip((v + 1) / 2, 0, 1); u = (P[:, 0] - x0) / hw; D = (1 - (np.abs(u) ** 5 + np.abs(v) ** 5) ** .2) * np.minimum(hw, hz); D = np.where((c.X['pal'] < .4) & (c.X['fid'] < -.5), D, -9.)
        c2 = PT.C(P, c.N, c.E, c.st, c.X); PT.leather(c2, col, 11, .85, worn, 1.1, .34); m = smoothstep(-.12, .12, D); rub = np.exp(-(np.maximum(D, 0) / .7) ** 2)[:, None]; c2.col = c2.col * (1 - .45 * rub) + worn * .45 * rub
        c.col = (c.col * (1 - .5 * np.exp(-(np.minimum(D, 0) / .8) ** 2) * (1 - m))[:, None]) * (1 - m)[:, None] + c2.col * m[:, None]; c.smo = c.smo * (1 - m) + c2.smo * m; c.h = c.h * (1 - m) + (c2.h + 1.1) * m - .35 * m * np.exp(-((D - 2.6) / .7) ** 2)
        ang = np.arctan2(v * hz, u * hw) * 26.; PT.stitch(c, D - 2.6, ang, thread, 3.6, .6, .4, .28, .1, (D > 0) * 1.); PT.groove(c, D - 6.2, .45, .25, .35, (D > 0) * 1.)
    return f
def leather_arms(name='LeatherArms', glove_='49301e', lea=None, strap_=None, iron='8a8c90', worn='a57c50', thread='96805a', pad=True):
    p = Piece(name, B, RES); g = p.grounds; lea = LEA if lea is None else lea; strap_ = DARK * .92 if strap_ is None else strap_; gl = rgb(glove_)
    g['glove'] = lambda c, q: PT.leather(c, gl, 3, .6, gl * 1.5 + .05, 1.0, .30); g['lea'] = lambda c, q: PT.leather(c, lea, 11, .85, rgb(worn), 1.2, .34); g['strap'] = lambda c, q: PT.leather(c, strap_, 21, .8, strap_ * 1.6 + .06, .8, .38); g['iron'] = lambda c, q: PT.iron(c, rgb(iron), 5, .55, .85, .5, .3, .6); g['cord'] = lambda c, q: PT.leather(c, rgb('2f2118'), 25, .4, None, .6, .3)
    p.add(glove(B, 'glove', HEM, stiff=None if pad else 14, lift=lambda V, N, pal, own: (1.7 - .35 * own) * (1 - pal) + 1.05 * pal, relax=16, paint=both_paints(sewn(thread), hand_panel(lea, rgb(worn), rgb(thread))) if pad else sewn(thread), hemmed=False))
    # the bracer: a stiff sheet laced under the arm, wider at the elbow
    fl = lambda z: 2.4 * ease((z + 44) / 20) + 2.8 * ease((-186 - z) / 24)
    lift = lambda z, a: 4.4 + fl(z)
    end = lambda a: -208 - 9 * np.cos((a - 145) * D2R)
    br = plate(ring_surface(B, lambda a: -25 - 5 * np.cos(a * D2R), end, lift, 187, 346), lines(9, 180, (1.4, 3.4, 6)), lines(26, 215, (1.4, 3.4)), 'lea', 2.8, base=B, inner=(2, 2), rim=ROUND(2.8), h=lambda D, T, b: .5 * bump(D, 2.6, 1.6), paint=bracer_marks, name='bracer'); p.add(br)
    # the tongue behind the lacing
    p.add(plate(ring_surface(B, -40, -196, 2.6, 160, 40), lines(9, 150), lines(5, 24), 'glove', 1.2, base=B, name='tongue'))
    zz = np.linspace(-46, -190, 9)
    for i in range(8):
        for s in (1, -1):
            P = np.array([on(zz[i + (s < 0)], 180 + 8.5, lift(zz[i + (s < 0)], 0) + .7)[0], on((zz[i] + zz[i + 1]) / 2, 180, lift(zz[i], 0) + (1.4 if s > 0 else .4))[0], on(zz[i + (s > 0)], 180 - 8.5, lift(zz[i + (s > 0)], 0) + .7)[0]]); q = cord(P, .95, 'cord', None, (0, -1, 0), 4, stack='lace', name='lace'); q.W = B.weigh(q.V); p.add(q)
    for z, wd in ((-66, 15), (-172, 17)):
        L = lambda z_, a, z=z: lift(np.full(np.shape(z_), z * 1.), 0) + 2.0; s_ = strap(z, wd, L, 'strap', 2., paint=hem_line('7d6748', 2.0, 3.8), n=30); p.add(s_)
        for a in (38,):
            o, n = on(z, a, L(z, 0) + 1.5); al = np.cross((0, 0, 1.), n); w = B.weigh(o[None]); q = buckle(o, n, al, wd + 6, 17, 'iron', None, 1.5)
            for x in q: x.W = np.repeat(w, len(x.V), 0)
            # the strap's free end, through its keeper
            f = plate(ring_surface(B, z - wd / 2 + 1, z + wd / 2 - 1, lambda z_, a_, L=L: L(z_, 0) + 2.0, a + 12, 44), lines(2, wd - 2, (1.2,)), lines(5, 34, (1.2, 4)), 'strap', 1.5, base=B, inner=(0, 0), paint=hem_line('7d6748', 2.0, 3.8), name='tail'); kp = strap(z, 6, lambda z_, a_, L=L: L(z_, 0) + 4.0, 'strap', 1.2, a + 24, 13, 4, base_W()); p.add(q, f, kp)
        for k in range(3): o, n = on(z, a + 32 + 7 * k, L(z, 0) + 2.4); s_ = stud(o, n, 1.1, 'iron', None, .4, 6); s_.W = np.repeat(B.weigh(o[None]), len(s_.V), 0); p.add(s_)
    p.add(elbow_pad('lea', 'strap'))
    return p
def base_W(): return None
def pad_marks(c, q):
    PT.stitch(c, c.E[:, 0] - 3.6, c.along, rgb('96805a'), 4.2, .6, .42, .3, .12, c.outer * 1.)
    PT.groove(c, c.E[:, 0] - 6.2, .5, .22, .3, c.outer * 1.)
def bracer_marks(c, q):
    o = c.outer * 1.; PT.stitch(c, c.E[:, 0] - 5.2, c.along, rgb('9c8458'), 5., .62, .5, .38, .15, o); a = np.degrees(np.arctan2(c.P[:, 0], c.P[:, 1])); z = c.P[:, 2]
    # a tooled panel on the back of the forearm: a double line with pointed ends and a braid down its middle
    w = 27 * np.clip(1 - np.abs((z + 119) / 46) ** 5, 0, 1); x = a * .56; d = (w - np.abs(x)) * smoothstep(-172, -165, z) * smoothstep(-66, -73, z) - 3 * (1 - smoothstep(-172, -165, z) * smoothstep(-66, -73, z))
    PT.groove(c, d - 1.2, .55, .35, .42, o); PT.groove(c, d - 4., .4, .22, .3, o); ins = smoothstep(4.6, 5.6, d) * o; k = 11.; u = (z / k) % 1 - .5
    for s in (1, -1):
        f = x - s * 6.2 * np.sin(z / k * np.pi); PT.groove(c, np.abs(f) - 1.9, .42, .26, .30, ins)
    c.h += .12 * ins; c.col *= (1 - .20 * ins)[:, None]
    for z_ in np.linspace(-46, -190, 9):   # the lacing holes
        for s in (1, -1): da = ((a - s * 171.5 + 180) % 360 - 180) * .56; r = np.hypot(da, z - z_); c.h -= .8 * smoothstep(1.6, 1.0, r); c.col *= (1 - .75 * smoothstep(1.7, 1.1, r))[:, None]; c.h += .25 * bump(r, 2.2, .5)
def elbow_pad(mat, smat, h=41., w=41., th=3., bone='ElbowHelp', roll=False, span=36., phi=66., paint=pad_marks, ridge=0., bulge=4.):
    """A cap over the point of the elbow, turned about the joint's own hinge."""
    e = arm_dir(180); z = np.array([0, 0, 1.]); hx = np.cross(e, z); c = np.array([0, 0, -FOREARM])
    def S(T, b):
        k = T * 2 - 1; f = b * 2 - 1; q = k * span * (1 - .16 * f * f) * D2R; g = f * phi * (1 - .22 * k * k) * D2R; r = h + bulge * np.exp(-(k * k + f * f) / .30) + ridge * np.exp(-(f / .10) ** 2)
        o = e * np.cos(q)[..., None] + z * np.sin(q)[..., None]; return c + o * (r * np.cos(g))[..., None] + hx * ((w + ridge * np.exp(-(f / .10) ** 2)) * np.sin(g))[..., None], np.broadcast_to(c, T.shape + (3,))
    return plate(S, lines(6, 2 * span * D2R * h, (3.,)), lines(10, 2 * phi * D2R * w, (3.,)), mat, th, rim=ROLL(1.5, th) if roll else ROUND(th), bone=bone, h=lambda D, T, b: .4 * smoothstep(0, 3, D), inner=(1, 1), paint=paint, name='elbow')

# ------------------------------------------------------------------ iron plate
def joint_height(d, k, lift=1.2):
    """How far the glove stands off a digit's joint k on its back, over the arc the plates sweep."""
    J, fr = digit_frames(B, d); x, u, s = fr[min(k, 2)]; o = J[k]; best = 0
    for q in (72, 90, 108, 126): v = x * math.cos(q * D2R) + u * math.sin(q * D2R); best = max(best, np.linalg.norm(cast(lambda P: arm(P, 0), o[None], v[None], 0, 40, 60)[0] - o))
    return best + lift
def half_width(d, k): T = arm.thumb if d == 'Thumb' else arm.fingers[d]; return float(np.interp(T.joints[k], T.tt, T.w))
def finger_plates(mat, th=.9, gap=.45, glove_=1.2, paint=None, phi=60, digits=FN, step=.9):
    out = []; HI = {}; HO = {}
    for d in digits:
        hi = [joint_height(d, k, glove_) + .3 + th for k in range(3)]; ho = [h + gap + th for h in hi]; w = [half_width(d, k) + glove_ * .8 + .2 for k in range(3)]; wo = [x + gap + th * .8 for x in w]; HI[d], HO[d] = hi, ho
        out.append(phalanx(B, d, 0, hi[0], ho[1], w[0], wo[1], mat, th, phi, paint=paint, step=step)); out.append(phalanx(B, d, 1, hi[1], ho[2], w[1], wo[2], mat, th, phi + 4, paint=paint, step=0)); out.append(phalanx(B, d, 2, hi[2], hi[2] - 1.0, w[2], w[2] - .6, mat, th, phi + 8, tip=True, paint=paint, step=0, nose=8.))
    return out, HI, HO
def thumb_plates(mat, th=.9, gap=.45, glove_=1.2, paint=None, phi=62):
    J, fr = digit_frames(B, 'Thumb'); hi = [0] + [joint_height('Thumb', k, glove_) + .3 + th for k in (1, 2)]; ho = [0] + [h + gap + th for h in hi[1:]]; w = [0] + [half_width('Thumb', k) + glove_ * .8 for k in (1, 2)]; out = []
    x, u, s = fr[0]; L = np.linalg.norm(J[1] - J[0]); T = arm.thumb; cs = []
    for y in np.linspace(9, L, 7): o = J[0] + x * y; q = cast(lambda P: arm(P, 0), o[None], u[None], 0, 40, 60)[0]; cs.append(np.linalg.norm(q - o) + glove_ + .3 + th)
    cs = np.maximum(np.array(cs), pchip([9, L], [cs[0], ho[1]], np.linspace(9, L, 7))); cs[-1] = max(cs[-1], ho[1]); ho[1] = cs[-1]; sec = []
    for i, y in enumerate(np.linspace(9, L, 7)): k = i / 6; sec.append((J[0] + x * y, u, cs[i], mix(12.6, w[1] + gap + th, k), phi * (.62 + .38 * math.sin(min(1, k * 2.2) * math.pi / 2))))
    for q in (81, 72, 64): k = (90 - q) / 26; sec.append((J[1], x * math.cos(q * D2R) + u * math.sin(q * D2R), ho[1] + .4 * k, w[1] + gap + th, phi * (1 - .2 * k * k)))
    C, O, H, Wd, Ph = [np.array([a[i] for a in sec]) for i in range(5)]; m = len(sec)
    def S(T, b): k = np.rint(T * (m - 1)).astype(int); f = (b * 2 - 1) * Ph[k] * D2R; return C[k] + O[k] * (H[k] * np.cos(f))[..., None] + s * (Wd[k] * np.sin(f))[..., None], C[k] - O[k] * 3
    out.append(plate(S, np.linspace(0, 1, m), np.linspace(0, 1, 9), mat, th, rim=LIP(th * 1.5), inner=(0, 0), bone='ThumbProximal', paint=paint, name='lame'))
    out.append(phalanx(B, 'Thumb', 1, hi[1], ho[2], w[1], w[2] + gap + th, mat, th, phi, paint=paint, step=0)); out.append(phalanx(B, 'Thumb', 2, hi[2], hi[2] - 1.2, w[2], w[2] - .4, mat, th, phi + 6, tip=True, paint=paint, step=0, nose=9.)); return out
COV = (6, 9)
_BACK = {}
def back_height():
    """How high the back of the hand stands over each point of the palm's plane, evened out: what a plate laid on it follows."""
    if not _BACK:
        xs, zs = np.arange(-44., 46.1, 2.), np.arange(0., 98.1, 2.); H = np.full((len(xs), len(zs)), -99.); V = B.V      # the highest point of the arm's own mesh over each grid point
        for f in B.F:
            q = V[f]
            if q[:, 2].max() < -1 or q[:, 2].min() > 99 or q[:, 1].max() < -8 or np.abs(q[:, 0]).min() > 47: continue
            for t in ((0, 1, 2), (0, 2, 3)):
                a, b, c = q[list(t)]; d = (b[0] - a[0]) * (c[2] - a[2]) - (b[2] - a[2]) * (c[0] - a[0])
                if abs(d) < 1e-6: continue
                lo, hi = np.minimum(np.minimum(a, b), c), np.maximum(np.maximum(a, b), c); I = np.nonzero((xs >= lo[0] - .01) & (xs <= hi[0] + .01))[0]; K = np.nonzero((zs >= lo[2] - .01) & (zs <= hi[2] + .01))[0]
                for i in I:
                    for k in K:
                        u = ((xs[i] - a[0]) * (c[2] - a[2]) - (zs[k] - a[2]) * (c[0] - a[0])) / d; w = ((b[0] - a[0]) * (zs[k] - a[2]) - (b[2] - a[2]) * (xs[i] - a[0])) / d
                        if u > -.01 and w > -.01 and u + w < 1.01: H[i, k] = max(H[i, k], a[1] + u * (b[1] - a[1]) + w * (c[1] - a[1]))
        H = np.maximum(H, H.max(0, keepdims=True) - 22)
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
def yb(x, z, l):
    """height of a plate l mm off the back of the hand, straight above (x, z)"""
    P, n = at_back(x, z, 0.); return P[..., 1] + np.asarray(l) / np.maximum(n[..., 1], .62)
def hand_plates(mat, HO, th=1.1, lift=2.4, paint=None, wide=0., front=0., vale=.76):
    """Three lames on the back of the hand. The first turns in under the cuff about the wrist, the last rises in four domes over the knuckles."""
    out = []; g = th + .2; J = np.array([digit_frames(B, d)[0][0] for d in FN]); H = np.array([HO[d][0] for d in FN]) + .3; xs = J[:, 0]; mid = (xs[1:] + xs[:-1]) / 2
    knots = np.array([xs[0] - 9.6 - wide, xs[0], mid[0], xs[1], mid[1], xs[2], mid[2], xs[3], xs[3] + 8.8 + wide]); hh_ = np.array([H[0] * .80, H[0], H[:2].mean() * vale, H[1], H[1:3].mean() * vale, H[2], H[2:].mean() * vale, H[3], H[3] * .78])
    # the sides of all three run in one line, from the wrist out to the knuckles
    xl = lambda z: pchip([-30, 0, 30, 62, 100], [-24 - wide, -25.5 - wide, -28 - wide, knots[0] * .95, knots[0]], z); xr = lambda z: pchip([-30, 0, 30, 62, 100], [24 + wide, 26 + wide, 28.5 + wide, knots[-1] * .95, knots[-1]], z)
    across = lambda z, b: xl(z) + (xr(z) - xl(z)) * b
    def first(T, b):
        n = 9; k = np.rint(T * n).astype(int); q = np.clip(152 - k * 15.5, 90, 200) * D2R; z = np.clip((k - 4) / 5, 0, 1) * 38; dome = k < 4; x = across(z, b) * np.where(dome, 1 - .02 * (4 - k), 1); y = yb(x, z, lift + 1.1 * (1 - ease(z / 24))); P = np.stack([x, y * np.where(dome, np.sin(q), 1), np.where(dome, y * np.cos(q), z)], -1); return P, np.stack([x * .6, y * 0 - 6, np.where(dome, 0, z)], -1)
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
        z = mix(zs, zj, s); rb = yb(x, z, lift + 2 * g - .9 * g * ease((z - 62) / 6)); y = mix(rb, yj + h, ease((s - .30) / .70)); y = np.maximum(y, mix(yb(x, z, lift + .5), -99, ease((s - .86) / .14) ** 4)); q = np.clip(90 - (k - 6) * (7.5 + front), 0, 90) * D2R; hh = h + .5 * np.clip((k - 6) / 4, 0, 1)
        P2 = np.stack([x, yj + hh * np.sin(q), zj + hh * np.cos(q)], -1); P1 = np.stack([x, y, z], -1); return np.where((k <= 6)[..., None], P1, P2), np.stack([x * .6, x * 0 - 6, z - 4], -1)
    out.append(plate(third, np.linspace(0, 1, 11), np.linspace(0, 1, 25), mat, th, rim=LIP(1.7), inner=(0, 0), bone='Hand', paint=paint, name='knuckles')); return out
def plate_marks(c, q):
    o = c.outer * 1.; e = c.E[:, 0]; PT.ridge(c, e - 1.2, .8, .35, o, .15); PT.groove(c, e - 2.7, .4, .22, .5, o)
def under_plates(c, n, L):
    """faces no pose ever shows: the back of the hand under the lames, the middle of each finger's back"""
    out = np.zeros(len(c), bool); r = np.degrees(np.arctan2(c[:, 0], c[:, 1]))
    for i, l in enumerate(L):
        if l[0] in ('palm', 'web') and c[i, 2] > 5 and c[i, 2] < 88 and abs(r[i]) < 46 and n[i, 1] > .3: out[i] = True
        if l[0] == 'finger' and l[3] in (0, 1, 2, 3) : out[i] = True
        if l[0] == 'cap' and l[1] == 'finger' and l[3] == 0: out[i] = True
    return out
def iron_plate_arms(name='IronPlateArms', ms=PLATE * 1.04, ed=EDGE * 1.15, gl=DARK * 1.05, st=LEA * .8, ch=CHAIN * 1.15, brass=False):
    p = Piece(name, B, RES); g = p.grounds
    g['plate'] = (lambda c, q: PT.iron(c, ms, 5, .60, .85, .55, .8, .5)) if not brass else (lambda c, q: trimmed(c, ms, ed)); g['edge'] = lambda c, q: PT.iron(c, ed, 9, .5, .8, .8, .3, .5); g['glove'] = lambda c, q: PT.leather(c, gl, 3, .4, gl * 1.6 + .05, 1., .30); g['strap'] = lambda c, q: PT.leather(c, st, 21, .8, st * 1.5 + .06, .8, .36); g['mail'] = lambda c, q: PT.mail(c, ch, 7)
    p.add(glove(B, 'glove', HEM, lift=lambda V, N, pal, own: 1.15 * (1 - pal) + 1.0 * pal, relax=14, paint=sewn('6d5a40', points=False), cut=under_plates, hemmed=None, stiff=-1))
    f, HI, HO = finger_plates('plate', paint=plate_marks); p.add(f, thumb_plates('plate', paint=plate_marks)); p.add(lined(hand_plates('plate', HO, paint=plate_marks), 1.0)); g['lining'] = LINING
    # the cuff: tight and round at the wrist, a bell over the forearm, drawn out to a point above
    zc = -14.
    FLUTES = ((0, 5.), (38, 4.), (-38, 4.)); cb = np.unique(np.concatenate([around(30)] + [[((m + d * w) / 360) % 1 for d in (-1.2, -.5, 0, .5, 1.2)] for m, w in FLUTES]))
    def cuff(z, a, r):
        q = np.clip((zc - z) / 96, 0, 1.3); s, k = np.sin(a * D2R), np.cos(a * D2R); wx, wy = 33.5 + 20 * q ** 1.35, 26.2 + 2.2 * np.maximum(0, k) * (1 - ease(q * 2)) + 23.4 * q ** 1.25; return 1 / np.sqrt((s / wx) ** 2 + (k / wy) ** 2) + 1.9 * ease(q * 3) * sum(np.exp(-(((a - m + 180) % 360 - 180) / w) ** 2) for m, w in FLUTES)
    cz1 = lambda a: -92 - 24 * np.maximum(0, np.cos(a * D2R)) ** 3
    p.add(plate(ring_surface(B, zc, cz1, 0., sq=cuff), lines(5, 90, (3.,)), cb, 'plate', 1.3, True, (ROLL(1.3, 1.3), ROLL(1.7, 1.3)), (0, 2), bone='ForearmTwist', h=lambda D, T, b: 0 * D, paint=cuff_marks, name='cuff'))
    # the vambrace
    vb = np.unique(np.concatenate([around(30), [((8 + d) / 360) % 1 for d in (-8, -3.5, 0, 3.5, 8)]])); vz1 = lambda a: -214 + 11 * np.cos((a + 35) * D2R); lf = lambda z, a: 6.2 + 2.6 * ease((-190 - z) / 26) + 2.2 * np.exp(-((((a - 8) + 180) % 360 - 180) / 5.) ** 2)
    p.add(plate(ring_surface(B, -72, vz1, lf, smooth=(6, 8)), lines(5, 140, (3.5,)), vb, 'plate', 1.4, True, (LIP(1.4), ROLL(1.7, 1.4)), (0, 1), bone='LowerArm', paint=vambrace_marks, name='vambrace'))
    for z in (-128, -184):
        L = lambda z_, a, z=z: lf(np.full(np.shape(z_), z * 1.), 90.) + 1.9; p.add(strap(z, 14, L, 'strap', 1.8, 128, 112, 14, bone='LowerArm', paint=hem_line('8a7350', 1.9, 3.8), smooth=(6, 8))); o, n = on(z, 178, L(z, 0) + 1.4, (6, 8)); p.add(buckle(o, n, np.cross((0, 0, 1.), n), 19, 15, 'edge', 'LowerArm', 1.4))
        for a in (133, 235): o, n = on(z, a, L(z, 0) + .1, (6, 8)); p.add(stud(o, n, 2.6, 'edge', 'LowerArm', .5, 8))
    # elbow cop with its fan, a plate on the upper arm, mail between them
    p.add(elbow_pad('plate', None, 45, 45, 1.5, roll=True, span=38, phi=70, paint=plate_marks, ridge=2.2, bulge=5)); e = arm_dir(90); c0 = np.array([0, 0, -FOREARM])
    p.add(lathe([(19, -2), (20.5, -.6), (21.2, 1.), (20.2, 2.4), (18, 2.2), (12, 4.6), (5.5, 6.6), (0, 7.2)], c0 + e * 41.5, e, 'plate', 'ElbowHelp', 20, name='fan')); p.add(stud(c0 + e * 48.3, e, 3.4, 'edge', 'ElbowHelp', .6, 10))
    p.add(plate(ring_surface(B, lambda a: -303 - 8 * np.cos((a + 35) * D2R), -402, lambda z, a: 6.5 + 2 * ease((z + 322) / 18), -42, 250, (6, 8)), lines(3, 95, (3.5,)), lines(14, 190, (3.5,)), 'plate', 1.4, rim=ROLL(1.6, 1.4), inner=(1, 1), bone='UpperArm', paint=plate_marks, name='rerebrace'))
    p.add(plate(ring_surface(B, -196, -440, 2.3, smooth=(4, 5)), np.linspace(0, 1, 16), around(28), 'mail', 1.2, True, CLOTH(1.2), (0, 0), base=B, name='mail'))
    for x in (-19, -9, 9.5, 19.5): o, n = at_back(np.array(x * 1.), np.array(12.), 3.0); p.add(stud(o, n, 1.7, 'edge', 'Hand', .5, 7))
    for a in range(0, 360, 45): z = -26.; r = float(cuff(np.array(z), np.array(a * 1. + 22), 0)); n = np.array([math.sin((a + 22) * D2R), math.cos((a + 22) * D2R), .25]); p.add(stud(np.array([math.sin((a + 22) * D2R) * r, math.cos((a + 22) * D2R) * r, z]), n, 1.8, 'edge', 'ForearmTwist', .55, 7))
    return p
def cuff_marks(c, q):
    o = c.outer * 1.; PT.groove(c, c.E[:, 0] - 5., .5, .25, .45, o); PT.groove(c, c.E[:, 0] - 7.4, .35, .14, .3, o); PT.groove(c, np.abs(c.P[:, 2] + 26) - 5.5, .4, .2, .4, o)
def vambrace_marks(c, q):
    o = c.outer * 1.; a = np.degrees(np.arctan2(c.P[:, 0], c.P[:, 1])); PT.groove(c, c.E[:, 0] - 4.5, .45, .22, .45, o); r = np.hypot(c.P[:, 0], c.P[:, 1])
    for m in (150, -150): PT.groove(c, ((a - m + 180) % 360 - 180) * D2R * r, .5, .7, .75, o)
    for m in (-34, 50): PT.ridge(c, ((a - m + 180) % 360 - 180) * D2R * r, 1.1, .35, o * smoothstep(8, 14, c.E[:, 0]), .1)

# ------------------------------------------------------------------ traveler: fingerless gloves, leather wound round the wrists, a rolled linen sleeve
def fingerless(at=.46, thumb=.80):
    """faces of the glove short of the first finger joint"""
    ok = {}
    for i, l in enumerate(B.lab):
        if l[0] == 'arm': r = l[1] > HEM + .1
        elif l[0] in ('palm', 'web'): r = True
        elif l[0] == 'cap': r = False
        else: ts = [float(B.tags[v][2]) for v in B.F[i] if B.tags[v][0] in ('finger', 'thumb')]; r = max(ts, default=0.) <= (JT[FN[int(l[1])]][1] * at if l[0] == 'finger' else JT['Thumb'][1] * thumb)
        ok[id(l)] = r
    return lambda l: ok[id(l)]
def linen_sleeve(p, mat='linen', roll='wool', z0=-292, z1=-470):
    puff = lambda z, a: 4 + 11 * np.sin(np.clip((-z - 286) / 150, 0, 1) * np.pi) ** .7 + 1.6 * np.sin(a * D2R * 7 + z * .03) * ease((-z - 292) / 20) + 1.2 * np.sin(a * D2R * 11 - z * .05)
    p.add(plate(ring_surface(B, z0 - 8, z1, puff, smooth=(6, 8)), np.linspace(0, 1, 9), around(36), mat, 1.4, True, LIP(1.4), (0, 0), base=B, name='sleeve'))
    rl = lambda z, a: 5.5 + 7.5 * np.sin(np.clip((-z - 280) / 30, 0, 1) * np.pi) ** .6 + .9 * np.sin(a * D2R * 5 + z * .25)
    p.add(plate(ring_surface(B, -281, -309, rl, smooth=(6, 8)), np.linspace(0, 1, 7), around(30), roll, 3., True, ROUND(3.), (1, 0), base=B, paint=roll_marks, name='roll'))
def roll_marks(c, q):
    a = np.degrees(np.arctan2(c.P[:, 0], c.P[:, 1])); s = c.P[:, 2] + 2.5 * np.sin(a * D2R * 2 + .6); PT.groove(c, s + 290, .8, .8, .45, c.outer * 1.); PT.groove(c, s + 300, .7, .6, .35, c.outer * 1.)
def wrap_marks(c, q): o = c.outer * 1.; PT.groove(c, c.E[:, 0] - 2.4, .45, .22, .30, o); u = PT.fbm(np.stack([c.st[:, 1] / 40, c.st[:, 0] / 3.2, c.st[:, 0] * 0], 1), 1., 2, 9); c.h += .30 * (u - .5) * o; c.col *= (1 + .22 * (u - .5))[:, None]
def cord_ring(p, z, lift, mat, r=1.5, tilt=0., n=28, turns=1, smooth=(4, 5)):
    for k in range(turns):
        P, U = ringpath(z - k * r * 2.05, lift, n, tilt, smooth); q = cord(P, r, mat, None, U, 6, True, name='cord'); q.W = B.weigh(q.V); p.add(q)
def knot(p, z, a, lift, mat, r=1.6, tails=(26, 20)):
    o, n = on(z, a, lift + r); y = np.array([0, 0, 1.]); x = np.cross(y, n); w = B.weigh(o[None])
    k = lathe([(r * 1.6, -r), (r * 2., 0), (r * 1.7, r * 1.1), (0, r * 1.6)], o, n, mat, None, 8, stack=None, name='knot'); k.W = np.repeat(w, len(k.V), 0); p.add(k)
    for s, L in zip((1, -1), tails):
        P = [o + n * r * .6 + x * s * r]
        for t in np.linspace(.25, 1, 5): q = o + x * s * (r + 5 * t) - y * L * t; aa = math.degrees(math.atan2(q[0], q[1])); m, nn = on(q[2], aa, lift - 2 + r * .9 + 1.5 * t * (1 - t)); P.append(m)
        c = cord(catmull(P, 3), r * .72, mat, None, n, 5, stack=None, name='tail'); c.W = B.weigh(c.V); p.add(c)
def traveler():
    p = Piece('TravelerArms', B, RES); g = p.grounds; gl = rgb('553924')
    g['glove'] = lambda c, q: PT.leather(c, gl, 3, .8, rgb('8a6846'), 1.1, .28); g['wrap'] = lambda c, q: PT.leather(c, LEA * .98, 13, .9, rgb('a57c50'), 1.2, .30); g['cord'] = lambda c, q: PT.leather(c, DARK, 25, .5, None, .6, .3); g['linen'] = lambda c, q: PT.cloth(c, LIN, 5, 1.3, .10, 1.1); g['wool'] = lambda c, q: PT.cloth(c, WOOL, 8, 1.9, .07, 1.5)
    p.add(glove(B, 'glove', HEM, lift=lambda V, N, pal, own: (1.5 - .2 * own) * (1 - pal) + 1.05 * pal, relax=14, keep=fingerless(), paint=both_paints(sewn('a08a62'), finger_hems), rim=ROUND(1.3), inner=3., hemmed=False, name='glove'))
    p.add(spiral(B, -24, -138, 31, 6, 2.2, 'wrap', 1.6, 1.8, 20, 195, 1.2, 4, wrap_marks))
    cord_ring(p, -40, 5.0, 'cord', 1.5, 2., 28, 2); knot(p, -41.5, 28, 4.6, 'cord', 1.7)
    cord_ring(p, -128, 5.2, 'cord', 1.5, -2., 28, 1)
    linen_sleeve(p); return p
def finger_hems(c, q):
    X = c.X
    for k, d in enumerate(FN + ['Thumb']):
        m = (np.abs(X['fid'] - k) < .3).astype(float); lim = JT[d][1] * (.46 if k < 4 else .80); PT.stitch(c, X['ft'] - lim + 5.5, X['fu'] * 1.3 + X['fv'], rgb('a08a62'), 3.2, .55, .32, .25, .08, m)
# ------------------------------------------------------------------ chainmail: mail on the back of the hand, leather in the palm, a splinted guard on the forearm
def chain_glove(palm):
    def f(c, q):
        k = c.X['pal']; s = c.X['fv']; dig = c.X['fid'] > -.5; m = np.where(dig, smoothstep(-2.8, -2.2, s), smoothstep(.55, .45, k)) * (np.abs(c.X['fid'] - np.rint(c.X['fid'])) < .04)          # a gusset of leather where a digit joins the hand
       
        PT.mail(c, CHAIN * 1.2, 7, 4.6); A = (c.col, c.smo, c.met, c.h); c.h = np.zeros(len(k)); PT.leather(c, palm, 3, .5, palm * 1.5 + .05, 1., .3); L = (c.col, c.smo, c.met, c.h + .5)
        c.col = A[0] * m[:, None] + L[0] * (1 - m)[:, None]; c.smo, c.met, c.h = [a * m + b * (1 - m) for a, b in zip(A[1:], L[1:])]
        PT.stitch(c, np.where(dig, np.abs(s + 3.6), 99.), c.X['ft'], palm * 2.2, 3.4, .55, .35, .25, .05, dig * 1.)
    return f
def chainmail():
    p = Piece('ChainmailArms', B, RES); g = p.grounds; pl = rgb('4a3221')
    g['glove'] = chain_glove(pl); g['mail'] = lambda c, q: PT.mail(c, CHAIN * 1.2, 7); g['dark'] = lambda c, q: PT.leather(c, DARK * 1.15, 21, .8, rgb('6d5137'), 1., .34); g['lea'] = lambda c, q: PT.leather(c, LEA, 11, .8, rgb('a57c50'), 1., .34); g['iron'] = lambda c, q: PT.iron(c, IRON * 1.45, 5, .55, .85, .7, .6, .5)
    p.add(glove(B, 'glove', HEM, stiff=14, lift=lambda V, N, pal, own: (2.0 - .4 * own) * (1 - pal) + 1.05 * pal, relax=14, hemmed=False))
    fold = lambda z, a: 3.2 + 1.3 * np.sin(z * .33 + 1.2 * np.sin(a * D2R)) * smoothstep(-200, -240, z) + 5 * np.exp(-((z + 285) / 45.) ** 2) + 5. * smoothstep(-300, -420, z)
    p.add(plate(ring_surface(B, lambda a: -14 - 2.5 * np.cos(a * D2R * 6), -60, lambda z, a: 4.4 + 1.6 * ease((z + 40) / 24), smooth=(4, 6)), np.linspace(0, 1, 5), around(36), 'mail', 1.6, True, LIP(1.6), (1, 0), base=B, name='mailcuff'))
    p.add(plate(ring_surface(B, -176, -465, fold, smooth=(5, 6)), np.linspace(0, 1, 26), around(30), 'mail', 1.6, True, LIP(1.6), (0, 0), base=B, name='mail'))
    lf = lambda z, a: 6.2 + 3.0 * ease((-162 - z) / 26) + 1.2 * ease((z + 58) / 14); end = lambda a: -196 + 8 * np.cos((a + 35) * D2R)
    p.add(plate(ring_surface(B, -44, end, lf), lines(6, 145, (3.,)), around(34), 'dark', 2.6, True, ROUND(2.6), (1, 2), base=B, h=lambda D, T, b: .5 * bump(D, 1.8, 1.6), paint=hem_line('7d6748', 4.6, 4.6), name='guard'))
    for a in (-100, -60, -20, 20, 60, 100):
        S = ring_surface(B, -66, -184 + 5 * math.cos((a + 35) * D2R), lambda z, x: lf(z, x) + 2.0, a - 8, 16.); p.add(plate(S, lines(5, 112, (2.,)), np.linspace(0, 1, 5), 'iron', 1.6, rim=LIP(1.6), inner=(0, 0), base=B, h=lambda D, T, b: .9 * np.clip(1 - np.abs(b * 2 - 1), 0, 1), paint=plate_marks, name='splint'))
        for z in (-71.5, -178): o, n = on(z, a, lf(np.array(z * 1.), 0) + 2.9); s_ = stud(o, n, 2.0, 'iron', None, .55, 7); s_.W = np.repeat(B.weigh(o[None]), len(s_.V), 0); p.add(s_)
    for z, wd in ((-57, 12), (-124, 14)):
        L = lambda z_, a, z=z: lf(np.full(np.shape(z_), z * 1.), 0) + (2.0 if z > -60 else 4.6); p.add(strap(z, wd, L, 'lea', 1.8, n=30, paint=hem_line('b09468', 1.9, 3.8))); o, n = on(z, 40, L(z, 0) + 1.4); w = B.weigh(o[None])
        for x in buckle(o, n, np.cross((0, 0, 1.), n), wd + 6, 15, 'iron', None, 1.4): x.W = np.repeat(w, len(x.V), 0); p.add(x)
    # the plate at the back of the hand: rigid, domed, a crease down its middle
    q = plate(back_plate(16, 79, 19, 28, 1.5, 4.1, .55, .35), lines(8, 62, (2.,)), lines(12, 50, (2.,)), 'iron', 1.3, bone='Hand', rim=ROUND(1.6), h=lambda D, T, b: .8 * smoothstep(0, 9, D) + .9 * np.exp(-((b - .5) / .05) ** 2) * smoothstep(0, 10, D), paint=plate_marks, name='handplate', inner=(0, 0)); p.add(lined([q], 1.2)); g['lining'] = LINING
    for z, x in ((24, -12), (24, 15), (71, -18), (71, 21)): o, n = at_back(np.array(x * 1.), np.array(z * 1.), 4.6); p.add(stud(o, n, 1.9, 'iron', 'Hand', .6, 7))
    return p
# ------------------------------------------------------------------ padded
def padded():
    p = Piece('PaddedArms', B, RES); g = p.grounds; tn = PAD * 1.02; pt = 19.
    def quilted(c, q):
        dig = c.X['fid'] > -.5; PT.cloth(c, tn, 5, 1.25, .10, 1.); x = c.P[:, 0]; z = c.P[:, 2]; back = 1 - c.X['pal']
        # channels from the wrist to the knuckles, and rings round each finger between the joints
        lane = 13.5 * (.72 + .28 * smoothstep(5, 80, z)); d = np.where(dig, np.abs((c.X['ft'] / 15. + .5) % 1 - .5) * 15., np.abs((x / lane + .5) % 1 - .5) * lane); w = np.where(dig, 1., back)
        c.h += 1.3 * (1 - np.exp(-d / 3.4)) * w; gg = np.exp(-(d / 1.2) ** 2) * w; c.col *= (1 - .32 * gg)[:, None]; PT.stitch(c, d, np.where(dig, c.X['fu'] * 1.3, z), tn * 1.08, 3.6, .55, .34, .2, .1, w)
        palm = smoothstep(.45, .6, c.X['pal']) * ~dig + dig * smoothstep(-2.2, -2.9, c.X['fv']); palm = np.maximum(palm, np.abs(c.X['fid'] - np.rint(c.X['fid'])) >= .04); c2 = PT.C(c.P, c.N, c.E, c.st, c.X); PT.leather(c2, rgb('6a5038'), 9, .6, None, 1., .28); c.col = c.col * (1 - palm)[:, None] + c2.col * palm[:, None]; c.h = c.h * (1 - palm) + (c2.h + .3) * palm; c.smo = c.smo * (1 - palm) + c2.smo * palm
    g['glove'] = quilted; g['pad'] = lambda c, q: PT.quilt(c, tn, 7, pt, 'z', -30.); g['seam'] = lambda c, q: PT.cloth(c, SEAM, 9, 1.5, .09, 1.2); g['strap'] = lambda c, q: PT.leather(c, DARK, 21, .8, rgb('6d5137'), .8, .36); g['iron'] = lambda c, q: PT.iron(c, rgb('808287'), 5, .5, .85, .6, .3, .5)
    p.add(glove(B, 'glove', HEM, lift=lambda V, N, pal, own: (3.0 - 1.2 * own) * (1 - pal) + 1.1 * pal, relax=20, hemmed=False))
    puff = lambda z, a: 5.4 + 3.4 * ease((-40 - z) / 60) * ease((-46 - z) / 12) + 2.6 * np.abs(np.sin((z + 30) / pt * np.pi)) ** .7 * ease((-46 - z) / 10) - 2. * ease((z + 56) / 12) + .5 * np.sin(a * D2R * 3 + np.floor((z + 30) / pt) * 2.)
    zs = np.array([z for k in range(0, 23) for z in (-30 - k * pt, -30 - (k + .22) * pt, -30 - (k + .55) * pt)]); zs = zs[zs > -462]
    def sl(T, b): Z = np.interp(T, np.linspace(0, 1, len(zs)), zs); A = b * 360; r = B.r(Z, A, (6, 8)) + puff(Z, A); C = np.stack([Z * 0, Z * 0, Z], -1); return C + np.stack([np.sin(A * D2R), np.cos(A * D2R), Z * 0], -1) * r[..., None], C
    p.add(plate(sl, np.linspace(0, 1, len(zs)), around(28), 'pad', 2., True, ROUND(2.), (0, 0), base=B, name='sleeve'))
    p.add(plate(ring_surface(B, -11, -48, lambda z, a: 7.4 + 2.2 * np.sin(np.clip((z + 50) / 40, 0, 1) * np.pi) ** .6 + 1.2 * ease((z + 24) / 12), smooth=(5, 6)), lines(5, 37, (1.6, 4)), around(34), 'seam', 3.2, True, ROUND(3.2), (2, 0), base=B, paint=hem_line('b3a680', 3.6, 4.6), name='cuff'))
    z = -33; sm = (5, 6); p.add(strap(z, 13, lambda z_, a: 10.9 + 0 * z_, 'strap', 1.8, n=30, smooth=sm, paint=hem_line('7d6748', 1.9, 3.8))); o, n = on(z, 36, 12.4, sm); w = B.weigh(o[None])
    for x in buckle(o, n, np.cross((0, 0, 1.), n), 19, 15, 'iron', None, 1.4): x.W = np.repeat(w, len(x.V), 0); p.add(x)
    return p
# ------------------------------------------------------------------ apprentice: cloth bound round hand and forearm under a wide robe sleeve
def bound(col, per=15.):
    """The palm bound in strips: slanting bands, each lapping over the last."""
    def f(c, q):
        if 'fid' not in c.X: PT.cloth(c, col, 5, 1.15, .10, 1.); return          # the turned edge
        P = c.P; X = c.X; d = P[:, 2] + .42 * P[:, 0] * np.sign(P[:, 1] + 2) + 1.2 * np.sin(P[:, 0] * .11); th = np.abs(X['fid'] - 4) < .3; d = np.where(th, X['ft'] * 1.05 + 3.5 * np.sin(X['fu'] * .1), d); w = np.where(th, 11., per); u = (d / w) % 1; k = np.floor(d / w).astype(np.int64)
        PT.cloth(c, col, 5, 1.15, .10, 1.); lap = smoothstep(0, .07, u) * (1 - u * .55); c.h += 1.0 * lap; tone = PT.hash3(k, k * 0, k * 0, 3); edge = np.exp(-((u * w - .4) / .9) ** 2); c.col *= (1 - .42 * edge + .10 * (tone - .5) + .06 * lap)[:, None]
        run = PT.fbm(np.stack([d / 2.6, P[:, 0] / 26, P[:, 1] / 26], 1), 1., 2, 9); c.h += .28 * (run - .5); c.col *= (1 + .18 * (run - .5))[:, None]
    return f
def apprentice():
    p = Piece('ApprenticeArms', B, RES); g = p.grounds; li = rgb('a89c80')
    g['glove'] = bound(li); g['linen'] = lambda c, q: PT.cloth(c, li, 5, 1.15, .10, 1.); g['robe'] = lambda c, q: PT.cloth(c, ROBE * 1.05, 11, 1.3, .12, 1.); g['trim'] = lambda c, q: PT.cloth(c, RTRIM * 1.05, 15, 1.1, .16, 1.)
    p.add(glove(B, 'glove', HEM, lift=lambda V, N, pal, own: 1.7 * (1 - pal) + 1.1 * pal, relax=12, keep=fingerless(.30, .62), rim=ROUND(1.2), inner=2.5, hemmed=False))
    p.add(spiral(B, -16, -205, 30, 8, 2.0, 'linen', 1.1, 1.4, 18, 195, 1.4, 7, linen_marks))
    e, wd = -78., 145.          # hem above, and the side it hangs to: the point of the elbow
    hang = lambda a: np.maximum(0, np.cos((a - wd) * D2R)); zh = lambda a: e - 16 * hang(a + 180) ** 2 - 4 * hang(a)
    def lf(z, a): q = 1 - np.clip((-z - 78) / 250, 0, 1); fold = (np.sin(a * D2R * 5 + .8) + .6 * np.sin(a * D2R * 8 + z * .008)) * 2.3 * q ** 1.2; return 8 + 9 * q ** 1.5 + 46 * q ** 1.7 * hang(a) ** 1.3 + fold
    S = ring_surface(B, zh, -466, lf, smooth=(8, 10)); q = plate(S, np.array([0, .02, .05, .10, .17, .25, .34, .44, .55, .66, .77, .88, 1.]), around(40), 'robe', 2.2, True, (ROUND(2.4), LIP(2.)), (6, 0), W=np.zeros((1, 1)), name='robe', paint=robe_marks); q.W = robe_w(q.V); p.add(q)
    S2 = ring_surface(B, lambda a: zh(a) + .8, lambda a: zh(a) - 15, lambda z, a: lf(z, a) + 1.1, smooth=(8, 10)); q = plate(S2, lines(2, 15, (1.5,)), around(40), 'trim', 2.2, True, (ROUND(4.2), LIP(1.4)), (1, 0), W=np.zeros((1, 1)), name='trim', paint=trim_marks); q.W = robe_w(q.V); p.add(q); return p
def robe_w(V):
    W = B.weigh(V); i = {n: k for k, n in enumerate(B.names)}; W[:, i['LowerArm']] += W[:, i['ForearmTwist']] + W[:, i['Hand']]; W[:, i['ForearmTwist']] = 0; W[:, i['Hand']] = 0; return tidy(W)
def robe_marks(c, q): c.col *= np.where(c.outer, 1., .62)[:, None]
def trim_marks(c, q): o = c.outer * 1.; PT.stitch(c, c.E[:, 0] - 2.2, c.along, RTRIM * .6, 4., .6, .4, .25, .1, o); u = c.st[:, 0] / 12.; d = np.abs(np.abs((u % 1) - .5) * 12. - np.abs(c.E[:, 0] - 7.5) * 1.) - 1.; PT.groove(c, d, .5, .2, .4, o * smoothstep(3.4, 4.2, c.E[:, 0]))
def linen_marks(c, q): o = c.outer * 1.; c.col *= (1 - .25 * np.exp(-(c.E[:, 0] / 1.4) ** 2) * o)[:, None]; u = PT.fbm(np.stack([c.st[:, 1] / 34, c.st[:, 0] / 2.6, c.st[:, 0] * 0], 1), 1., 2, 9); c.h += .34 * (u - .5) * o; c.col *= (1 + .2 * (u - .5))[:, None]
# ------------------------------------------------------------------ the three sets
HIDE, HOUND, BONE = rgb('4a3a2a'), rgb('26211c'), rgb('d8ccb0')
def tufts(p, z, n, L, r, mat, lift, seed=0, down=1.):
    """Locks of fur lying along the arm, each a flat tapering lock with a bend of its own."""
    rg = np.random.RandomState(seed)
    for i in range(n):
        a = 360 * (i + rg.rand() * .6) / n; o, u = on(z + rg.uniform(-3, 3), a, lift); zd = np.array([0, 0, down]); s = np.cross(zd, u); ln = L * rg.uniform(.7, 1.25); sw = rg.uniform(-.35, .35); T = np.array([0, .35, .7, 1.]); P = o + u * (3.2 * np.sin(T * 2.6) - 1.)[:, None] + zd * (ln * T)[:, None] + s * (sw * ln * T ** 1.6)[:, None]
        q = cord(P, r * np.array([1., 1.05, .7, .08]) * rg.uniform(.85, 1.25), mat, None, u, 4, flat=.42, stack='tuft', name='tuft'); q.W = np.repeat(B.weigh(o[None]), len(q.V), 0); p.add(q)
JT_REST = lambda d: digit_frames(B, d)[0][0]
def hunter():
    p = Piece('HollowHunterHands', B, RES); g = p.grounds
    g['glove'] = lambda c, q: PT.leather(c, HIDE * 1.0, 3, .7, HIDE * 1.7, 1., .24); g['hide'] = lambda c, q: PT.hide(c, HIDE * 1.12, 5, HIDE * 1.8); g['hound'] = lambda c, q: PT.leather(c, HOUND * 1.15, 9, .8, HOUND * 2.2, 1., .30); g['fur'] = lambda c, q: PT.hide(c, HOUND * 1.35, 13, HOUND * 2.4); g['bone'] = lambda c, q: bone(c)
    p.add(glove(B, 'glove', HEM, lift=lambda V, N, pal, own: (1.5 - .2 * own) * (1 - pal) + 1.05 * pal, relax=14, paint=sewn('b8a888', raised=.45), hemmed=False))
    p.add(spiral(B, -22, -176, 33, 7, 2.4, 'hide', 1.6, 1.9, 18, 195, 1.8, 11, wrap_marks))
    for k, z in enumerate((-46, -84, -122, -160)): p.add(strap(z, 11, lambda z_, a: 6.4 + 0 * z_, 'hound', 1.7, n=24, tilt=(4, -3, 5, -4)[k], paint=hem_line('b8a888', 1.8, 4.2), name='band'))
    for z, a in ((-46, 24), (-84, 30), (-122, 26)):     # bone toggles
        o, n = on(z, a, 9.4); w = B.weigh(o[None]); y = nrm(np.array([.25 * n[1], -.25 * n[0], 1.])); q = cord(o + y * np.linspace(-10, 10, 7)[:, None], np.array([1.2, 2.5, 2.2, 1.7, 2.2, 2.5, 1.2]) * 1.1, 'bone', None, n, 7, stack='toggle', name='toggle'); q.W = np.repeat(w, len(q.V), 0); p.add(q)
    fl = lambda z, a: 6 + 6 * ease((-176 - z) / 24); p.add(plate(ring_surface(B, -170, -204, fl), lines(4, 34, (2.,)), around(30), 'hound', 2.6, True, ROUND(2.6), (0, 2), base=B, paint=hem_line('b8a888', 4., 5.), name='top'))
    for k, (z, n, L, lf_, dn) in enumerate(((-205, 34, 30, 10.5, -1.), (-199, 32, 24, 11.6, -1.), (-196, 34, 22, 11.4, 1.))): tufts(p, z, n, L, 3.1, 'fur', lf_, k + 1, dn)
    for d in FN:
        J = JT_REST(d); sc = .86 if d == 'Little' else 1.; o, n = at_back(np.array(J[0]), np.array(min(J[2] - 3, 97.)), .4); p.add(lathe([(6. * sc, -3.), (6. * sc, .4), (5.2 * sc, 1.5), (3.6 * sc, 3.6), (1.6 * sc, 6.), (0, 6.8)], o, nrm(n + np.array([0, 0, .25])), 'bone', 'Hand', 9, 'spike' + d, 'spike'))
    return p
def bone(c): n = PT.fbm(c.P, 4, 3, 5); m = PT.fbm(np.stack([c.P[:, 0] / 1.2, c.P[:, 1] / 1.2, c.P[:, 2] / 9], 1), 1., 3, 8); c.col = BONE[None] * (.70 + .30 * n + .12 * (m - .5))[:, None]; c.col = mixc(c.col, rgb('6b5a40'), .5 * smoothstep(.56, .75, m)); c.smo = .34 + .15 * (n - .5); c.h += .08 * (m - .5)
def gem(p, o, n, r, mat, bez, bone_, up=(0, 0, 1.), high=.8):
    k = 'gem%.0f' % (r * 10); p.add(lathe([(r * 1.34, -1.), (r * 1.42, .8), (r * 1.18, 1.9), (r * .98, 1.4)], o, n, bez, bone_, 12, k + 'b', 'bezel', up)); q = lathe([(r, .6), (r * .98, r * high * .45), (r * .52, r * high), (0, r * high * 1.02)], o, n, mat, bone_, 6, None, 'gem', up)
    V = []; F = []           # facets: every face with corners of its own
    for f in q.F: m = q.V[list(f)].mean(0); F.append(tuple(range(len(V), len(V) + len(f)))); V += [v + (m - v) * .004 for v in q.V[list(f)]]
    q.V, q.F, q.E, q.stack = np.array(V), F, np.full((len(V), 3), 99.), k + 'g'; p.add(q)
def hollowdeep():
    p = leather_arms('HollowdeepHands', '38281c', rgb('4a3525'), rgb('2a2520'), '5d5f63', '7a5d42', '7d6a4c', pad=False); g = p.grounds; ir = rgb('676a70')
    g['plate'] = lambda c, q: PT.iron(c, ir, 5, .42, .85, .8, 1.2, .7); g['crystal'] = lambda c, q: PT.crystal(c, rgb('62b6ff')); g['bezel'] = lambda c, q: PT.iron(c, rgb('3a3b3f'), 9, .4, .8, .9, .3, .5)
    lf = lambda z, a: 8.2 + 2.6 * ease((z + 44) / 20) + 0 * a
    p.add(plate(ring_surface(B, -21, -60, lf, smooth=(6, 8)), lines(4, 39, (2.5,)), around(34), 'plate', 2.2, True, (ROLL(1.5, 2.2), ROUND(2.2)), (2, 0), bone='ForearmTwist', paint=band_marks, name='band'))
    for a in (0, 60, 120, 180, 240, 300): o, n = on(-41, a, lf(-41., 0) - .4, (6, 8)); gem(p, o, n, 4.6, 'crystal', 'bezel', 'ForearmTwist')
    for a in (30, 90, 150, 210, 270, 330):
        for z in (-31, -52): o, n = on(z, a, lf(z * 1., 0) - .1, (6, 8)); p.add(stud(o, n, 1.8, 'bezel', 'ForearmTwist', .6, 7))
    q = plate(back_plate(15, 81, 20, 29, 1.5, 3.7, .42, .3), lines(8, 64, (2.,)), lines(12, 52, (2.,)), 'plate', 1.8, bone='Hand', rim=ROUND(1.9), h=lambda D, T, b: 1.0 * smoothstep(0, 9, D), paint=plate_marks, name='handplate', inner=(0, 0)); p.add(lined([q], 1.6)); g['lining'] = LINING
    for z, x in ((23, -13), (23, 16), (73, -20), (73, 23)): o, n = at_back(np.array(x * 1.), np.array(z * 1.), 4.3); p.add(stud(o, n, 2.1, 'bezel', 'Hand', .6, 7))
    o, n = at_back(np.array(1.5), np.array(48.), 4.6); gem(p, o, n, 7., 'crystal', 'bezel', 'Hand'); return p
def band_marks(c, q): o = c.outer * 1.; PT.groove(c, c.E[:, 0] - 4., .5, .3, .5, o); PT.groove(c, np.abs(c.P[:, 2] + 41) - 14., .4, .2, .4, o)
def trimmed(c, ms, ed):
    """Blackened steel edged in brass."""
    PT.iron(c, ms, 5, .60, .85, .45, .5, .4); A = (c.col, c.smo, c.met, c.h); c.h = c.h * 0; PT.iron(c, ed, 9, .58, .85, .8, .2, .35); e = np.where(c.outer, c.E[:, 0], 0.); big = 3.4 if c.name in ('cuff', 'vambrace', 'rerebrace', 'elbow', 'fan') else 1.9
    m = smoothstep(big + .25, big - .25, e); c.col = A[0] * (1 - m)[:, None] + c.col * m[:, None]; c.smo, c.met, c.h = [a * (1 - m) + b * m for a, b in zip(A[1:], (c.smo, c.met, c.h + .35))]
def sovereign():
    p = iron_plate_arms('SovereignHands', rgb('34373f'), rgb('b98a3a'), rgb('18171a'), rgb('2a2624'), rgb('3a3c42'), True); p.grounds['azure'] = lambda c, q: PT.crystal(c, rgb('3f8fe6'))
    o, n = at_back(np.array(1.5), np.array(45.), 4.1); gem(p, o, n, 5.6, 'azure', 'edge', 'Hand'); return p
# ------------------------------------------------------------------ the outfits' sleeves. The maps are pale: the dye is laid over them in the game.
PALE = rgb('e2e0dc')
def tunic():
    p = Piece('Outfit_Tunic', B, RES); g = p.grounds; p.slots.update(wear='Wear', trim='Trim'); g['wear'] = lambda c, q: PT.cloth(c, PALE, 5, 1.3, .11, 1.); g['trim'] = lambda c, q: PT.cloth(c, PALE, 9, 1.1, .2, 1.)
    zh = lambda a: -262 - 12 * np.cos((a + 35) * D2R); lf = lambda z, a: 9 + 11 * ease((z + 420) / 150) + (1.9 * np.sin(a * D2R * 5 + 1) + 1.3 * np.sin(a * D2R * 8 + z * .02)) * ease((z + 440) / 120)
    p.add(plate(ring_surface(B, zh, -468, lf, smooth=(8, 10)), np.array([0, .015, .05, .11, .2, .32, .46, .62, .8, 1]), around(40), 'wear', 2.4, True, (ROUND(2.6), LIP(2.)), (5, 0), base=B, paint=robe_marks, name='sleeve'))
    p.add(plate(ring_surface(B, lambda a: zh(a) + .9, lambda a: zh(a) - 13, lambda z, a: lf(z, a) + 1.1, smooth=(8, 10)), lines(2, 13, (1.5,)), around(40), 'trim', 2.4, True, (ROUND(4.4), LIP(1.4)), (1, 0), base=B, paint=lambda c, q: PT.stitch(c, np.abs(c.E[:, 0] - 6.6) - 4.4, c.along, PALE * .62, 4., .6, .4, .25, .1, c.outer * 1.), name='trim')); return p
def shirt():
    p = Piece('Outfit_Shirt', B, RES); g = p.grounds; g['linen'] = lambda c, q: PT.cloth(c, rgb('cdc3ac'), 5, 1.2, .11, 1.); g['wool'] = lambda c, q: PT.cloth(c, rgb('c6bba2'), 6, 1.2, .11, 1.); linen_sleeve(p); return p
def doublet():
    p = Piece('Outfit_Doublet', B, RES); g = p.grounds; p.slots.update(wear='Wear', trim='Trim'); g['wear'] = lambda c, q: PT.cloth(c, PALE, 5, 1.1, .16, .8); g['trim'] = lambda c, q: PT.cloth(c, PALE, 9, 1.0, .25, .8); g['linen'] = lambda c, q: PT.cloth(c, rgb('cfc7b4'), 7, 1.2, .11, 1.)
    fold = lambda z, a: 2.6 + 2.2 * np.exp(-((z + 262) / 38.) ** 2) + 1.1 * np.sin(z * .36 + 1.4 * np.cos((a + 35) * D2R)) * np.exp(-((z + 258) / 34.) ** 2) + .7 * np.sin(z * .3 + a * D2R) * np.exp(-((z + 80) / 24.) ** 2)
    p.add(plate(ring_surface(B, -30, -304, fold, smooth=(5, 6)), np.linspace(0, 1, 30), around(30), 'wear', 1.6, True, LIP(1.6), (0, 0), base=B, paint=doublet_marks, name='sleeve'))
    lf = lambda z, a: 5.4 + 8.5 * ease((-20 - z) / 48.); zb = lambda a: -66 - 5 * np.cos(a * D2R)
    p.add(plate(ring_surface(B, -13, zb, lf, smooth=(5, 6)), lines(5, 52, (1.8, 4.5)), around(36), 'trim', 2.4, True, ROUND(2.6), (1, 3), base=B, paint=hem_line(PALE * .55, 4., 4.4), name='cuff'))
    for k in range(4): o, n = on(-22 - k * 12, 118, lf(-22. - k * 12, 0) + .2, (5, 6)); q = stud(o, n, 2.4, 'trim', None, .7, 8); q.W = np.repeat(B.weigh(o[None]), len(q.V), 0); p.add(q)
    hp = lambda z, a: 6 + 24 * np.sin(np.clip((-z - 296) / 200, 0, 1) * np.pi) ** .75; sm = (8, 10)
    p.add(plate(ring_surface(B, -298, -468, hp, smooth=sm), np.linspace(0, 1, 8), around(28), 'linen', 1.6, True, LIP(1.6), (0, 0), base=B, name='puff'))
    for i in range(8):
        a = i * 45 + 20; S = ring_surface(B, -297, -468, lambda z, x: hp(z, x) + 1.8, a - 15, 30, sm); p.add(plate(S, np.linspace(0, 1, 8), np.linspace(0, 1, 5), 'wear', 1.8, rim=LIP(1.8), inner=(0, 0), base=B, h=lambda D, T, b: 1.1 * np.sin(b * np.pi), paint=hem_line(PALE * .6, 2., 4.), name='pane'))
    p.add(plate(ring_surface(B, -288, -304, 7.6, smooth=sm), lines(2, 16, (1.8,)), around(32), 'trim', 3., True, ROUND(3.), (0, 0), base=B, paint=hem_line(PALE * .55, 2.6, 4.), name='band')); return p
def doublet_marks(c, q):
    a = np.degrees(np.arctan2(c.P[:, 0], c.P[:, 1])); s = ((a - 150 + 180) % 360 - 180) * D2R * np.hypot(c.P[:, 0], c.P[:, 1]); PT.ridge(c, s, 1., .35, c.outer * 1.); PT.stitch(c, np.abs(s) - 1.8, c.P[:, 2], PALE * .6, 4., .6, .36, .25, .06, c.outer * 1.)
def wraps():
    p = Piece('Outfit_Wraps', B, RES); g = p.grounds; li = rgb('c4b99f'); g['linen'] = lambda c, q: PT.cloth(c, li, 5, 1.15, .10, 1.); g['glove'] = bound(li)
    p.add(glove(B, 'glove', HEM, lift=lambda V, N, pal, own: 1.7 * (1 - pal) + 1.1 * pal, relax=12, keep=fingerless(.24, .42), rim=ROUND(1.2), inner=2.5, hemmed=False))
    p.add(spiral(B, -14, -196, 30, 8, 1.9, 'linen', 1.2, 1.5, 20, 195, 1.4, 5, linen_marks)); knot(p, -178, 40, 3.6, 'linen', 2.0, (24, 17)); return p
def count(p):
    d = {}
    for q in p.parts: d[q.name] = d.get(q.name, 0) + sum(len(f) - 2 for f in q.F)
    return d

ALL = dict(TravelerArms=traveler, LeatherArms=leather_arms, ChainmailArms=chainmail, IronPlateArms=iron_plate_arms, PaddedArms=padded, ApprenticeArms=apprentice, HollowHunterHands=hunter, HollowdeepHands=hollowdeep, SovereignHands=sovereign,
           Outfit_Tunic=tunic, Outfit_Shirt=shirt, Outfit_Doublet=doublet, Outfit_Wraps=wraps)
DYE = dict(Wear='5d6f8a', Trim='c9a45a', Cloth='8a4b2e')
TINT = {k: DYE for k in ALL if k.startswith('Outfit')}
def go(ALL, sides=False):
    want = list(ALL) if 'all' in ARGS else [a for a in ARGS if a in ALL]
    for n in want:
        t0 = time.time(); p = ALL[n]().join()
        if 'wire' in ARGS: p.pack()
        if 'grey' in ARGS: print(n, p.tris * 2, 'tris', count(p)); review(p, grey=True, full=False)
        else:
            print(n, count(p)); p.pack(); 'nomaps' in ARGS or p.paint(); tint = TINT.get(n)
            if 'noexport' not in ARGS: p.export(tint); [p.export(tint, side=q) for q in ('Right', 'Left') if sides]
            if 'nopic' not in ARGS and 'nomaps' not in ARGS: review(p, tint)
        print(n, 'done in %.0f s' % (time.time() - t0))
if __name__ == '__main__': go(ALL)
