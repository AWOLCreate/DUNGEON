# The Shadow Hound: a hound that is only partly here. Head, breast and forelegs are flesh and can be cut; behind the ribs it comes apart, in
# tongues along the grain of its muscles, and what comes off it hangs in the air behind. Longer than a hound and lower, always about to go.
from canine import *
from canine import rig as RIG, _pelt
NAME, BASE = 'Shadow', 'hound'
B = table([('Rig', (0, 0, 0), None), ('Croup', (0, .380, .535), 'Rig'), ('Spine', (0, .14, .558), 'Croup'), ('Withers', (0, -.12, .572), 'Spine'), ('Nape', (0, -.300, .588), 'Withers'), ('Crest', (0, -.435, .606), 'Nape'), ('Skull', (0, -.550, .620), 'Crest'), ('Muzzle', (0, -.815, .562), 'Skull'), ('Jaw', (0, -.570, .584), 'Skull'), ('Tongue', (0, -.675, .553), 'Jaw'), ('TongueTip', (0, -.735, .548), 'Tongue'),
    ('EarL', (.043, -.535, .674), 'Skull'),
    ('BladeL', (.040, -.095, .628), 'Withers'), ('ShoulderL', (.072, -.290, .440), 'BladeL'), ('ForeL', (.090, -.140, .335), 'ShoulderL'), ('PawL', (.084, -.200, .138), 'ForeL'), ('ToeL', (.087, -.236, .0525), 'PawL'),
    ('HaunchL', (.062, .400, .485), 'Croup'), ('CalfL', (.098, .245, .350), 'HaunchL'), ('HockL', (.088, .490, .205), 'CalfL'), ('HeelL', (.090, .448, .066), 'HockL'), ('PadL', (.092, .392, .0350), 'HeelL'),
    ('Tail', (0, .490, .520), 'Croup'), ('Tail2', (0, .610, .500), 'Tail'), ('Plume', (0, .735, .485), 'Tail2'), ('Plume2', (0, .860, .490), 'Plume')])
CAGE = ((-.300, .594, .430, .038), (-.25, .602, .355, .058), (-.16, .610, .312, .071), (-.05, .606, .318, .080), (.05, .592, .350, .078), (.14, .582, .398, .068), (.20, .576, .436, .056))
D = Dog(B, pitch=11., g=.88, bone=.94, paw=1.05, cage=CAGE, loin=(.040, .036), belly=.452, neck=.94, temple=.2, jaw=.98, head=1.02, muzzle=1.10, ears=1.12, ribs=1.1, tail=.9, face=(-1, .150, .004, .066, .034), snarl=1.1, tell=1.45, fade=.05, pale=.030, scowl=.5, dead=dict(Body=(-.13, .06, -.420), Nape=(6, 6, 2), Skull=(0, 1, 2)), wounds=[(-1, .045, .468, .135, .080, -.10)])
h, J = D.h, D.J; COLD = '3f86e8'
_bites = [(1, .90, .012, .010)]
def leaving(P):
    # How far each place has gone over: 0 is flesh, 1 is air. Behind the ribs, along the top of the back, below the knees and at the heels.
    y, z = P[:, 1], P[:, 2]; hind = smooth(y, .14, .46) * (.62 + .24 * smooth(z, .40, .12)); back = .55 * smooth(y, -.10, .22) * smooth(z, .555, .60); fore = .52 * smooth(z, .20, .07) * (y < .05) * smooth(y, -.262, -.205); end = smooth(y, .52, .80) * .5; x, f, u = D.to_head(P); ear = smooth(np.linalg.norm(P - D.B['EarL'][0] * (-1, 1, 1) - V(-.020, .02, .055), axis=1), .062, .022) * .95; nape = smooth(np.hypot((x + .040) / .042, (f + .040) / .050), 1.15, .35) * smooth(u, -.03, .03) * .72; thigh = smooth(np.linalg.norm((P - V(0, .345, .43)) * (0, 1, 1.0), axis=1), .115, .04) * .34; return np.clip(np.maximum.reduce([hind + back * .5 + thigh, back, fore, ear, nape]) + end, 0, 1.4)
def grain(P):
    leg = smooth(P[:, 2], .40, .28)[:, None]; return (fbm(P * (34, 6.5, 30), 3, seed=21)[:, None] * (1 - leg) + fbm(P * (34, 26, 7.5), 3, seed=22)[:, None] * leg)[:, 0] * 1.05 + fbm(P * (70, 24, 60), 2, seed=23) * .28
def dissolve(g):
    P = g.points().reshape(-1, 3); a = g.g.reshape(-1).copy(); k = np.flatnonzero(a < .012); P = P[k]; d = leaving(P); core = np.full(len(P), 9., np.float32); e = np.where(d > .02, (d + grain(P) * smooth(d, .02, .30) * 1.1 - .74) * .062, -1)
    # A thread of it holds along each bone, so that no part of it is loose.
    for sg in (1, -1):
        for q in (('HaunchL', 'CalfL', 'HockL', 'HeelL', 'PadL'), ('PawL', 'ToeL')):
            L = curve(np.array([J(b) * (sg, 1, 1) for b in q] + ([J('PadL') * (sg, 1, 1) + (0, -.045, -.010)] if len(q) > 2 else [])), 60); core = np.minimum(core, cKDTree(L).query(P)[0] - .0098)
    L = curve(np.array([J(b) - (0, 0, .022 if b in ('Spine', 'Croup') else .0) for b in ('Spine', 'Croup', 'Tail', 'Tail2')]), 60); core = np.minimum(core, cKDTree(L).query(P)[0] - .013); a[k] = np.maximum(a[k] + .0035 * smooth(d, .2, .8), np.minimum(e, core)); g.g = a.reshape(g.g.shape); return g
COAT = dict(mask='565d68', back='14171e', side='232833', pale='14161c', leg='171a21', deep='07080b', skin='2b2f38', blush='4c5260', meat='232331', crust='0b0c12', bone='676b6f', ember=COLD, mud='171a20')
HEART = V(.004, .018, .468)          # where the cold fire sits
_BONES = [curve(np.array([J(b) * (q, 1, 1) for b in z]), 60) for q in (1, -1) for z in (('HaunchL', 'CalfL', 'HockL', 'HeelL', 'PadL'), ('ForeL', 'PawL', 'ToeL'))]; _BT = cKDTree(np.concatenate(_BONES))
def hide(cut=True): return D.hide(_bites, out=.62, back=1.15, long=.105)
def skin():
    f = D.hide_stuff(COAT, bald=.22, legs=.35, glow=1.5)
    def q(m):
        # Where it is leaving the hair is gone, the flesh is dark glass, and only the torn edges hold a little of the light within.
        o = f(m); P = m['P']; d = leaving(P); e = d + grain(P) * smooth(d, .02, .30) * 1.1; k = smooth(d, .10, .55)[:, None]; edge = smooth(e, .35, .80) * smooth(d, .12, .3) * (m['cv'] > -.6); n = fbm(P * 30, 3, seed=5); g_ = o['col']; o['col'] = mix(g_, srgb('0a0d14') * (1 + .8 * n)[:, None], k); o['rough'] = mix(o['rough'], .42 + .1 * n, k[:, 0]); o['H'] = o['H'] * (1 - .8 * k[:, 0]); o['glow'] = o['glow'] * (1 - .6 * k) + srgb(COLD) * (edge * (.012 + .06 * np.clip(n + .1, 0, 1)))[:, None]
        # Where flesh is gone the bone shows, and it too runs out into nothing.
        near = _BT.query(P)[0]; b = smooth(near, .0165, .0110) * smooth(d, .34, .62) * smooth(e, .35, .70); bn = bone_stuff(m, '7f858b', '161a22'); o['col'] = mix(o['col'], bn['col'], b); o['rough'] = mix(o['rough'], bn['rough'], b); w = HEART - P; r = np.linalg.norm(w, axis=1); w = w / np.maximum(r, 1e-6)[:, None]; t = D.trunk().at(P); o['glow'] = o['glow'] * (1 - .8 * (t < -.012))[:, None] + srgb(COLD) * ((t < -.010) * .085 * np.clip((m['N'] * w).sum(1), 0, 1) * np.exp(-r / .045))[:, None]; return o
    return q
def embers():
    # Not an organ any more: three clots of it, one behind another, hung in threads between the ribs and the backbone.
    x = Sculpt(.010); r = np.random.default_rng(3); C = [(HEART, (.021, .027, .023)), (HEART + V(-.022, .040, -.022), (.012, .016, .013)), (HEART + V(-.010, -.034, .026), (.010, .013, .012)), (HEART + V(.012, .056, .022), (.009, .012, .009))]
    for c, q in C: x.ball('Spine', c, q, .008); [x.ball('Spine', c + r.normal(0, .010, 3), float(r.uniform(.006, .010)), .006) for _ in range(3)]
    for i in range(12): a = r.uniform(0, 2 * pi); c = C[i % 4][0]; e = V(cos(a) * .050, c[1] + r.uniform(-.05, .05), c[2] + sin(a) * .062); m = lerp(c, e, .55) + r.normal(0, .009, 3); x.limb('Spine', [(*c, .0050), (*m, .0018), (*e, .0032)], .006)
    return x
def ember_stuff(m):
    # A crust that has cracked open: dark flakes over the light, brightest in the middle, nothing on the threads' ends.
    P = m['P']; gap = smooth(fbm(P * 52, 4, seed=7) + .25 * fbm(P * 150, 2, seed=8), -.02, .30); r = np.linalg.norm(P - HEART, axis=1); n = fbm(P * 38, 3, seed=3); near = np.exp(-(r / .038) ** 2); g = near * (.10 + .90 * gap * np.clip(.7 + n, 0, 1)) + .05 * np.exp(-r / .05); return dict(col=mix(srgb('0c1018'), srgb('26364e'), np.clip(gap * .6 + n * .4, 0, 1)), rough=.5, H=-.0012 * gap, glow=srgb(COLD) * (g * 1.0)[:, None] + srgb('bfe0ff') * (.35 * near ** 3 * gap)[:, None])
def rib_stuff(m): o = bone_stuff(m, '80868c', '161a22'); w = HEART - m['P']; r = np.linalg.norm(w, axis=1); o['glow'] = srgb(COLD) * (.26 * np.clip((m['N'] * w).sum(1) / np.maximum(r, 1e-6), 0, 1) ** 1.3 * np.exp(-r / .040))[:, None]; return o
def tooth_dark(m): o = bone_stuff(m, '83888c', '1a1f28'); o['rough'] = np.full(len(m['P']), .30, np.float32); return o
def build(size=2048, fine=.0025, layout=True):
    body = hide(); g = dissolve(D.flay(D.face(D.rot(D.under(D.drape(body.field(fine))))))); one = lambda n, L, mat, thin=False: [Piece(n, *q, mat, b, thin=thin) for b, q in L]
    hd = Piece.of('hide', g, skin(), 21000, body, least=.004); hd.bone = D.carrier(hd, body); rb, lg, tg = D.bare_ribs(broken=[(4, .30, .44), (8, .44, .80)]), embers(), D.tongue()
    ps = [hd, Piece.of('ribs', rb.field(.0018), rib_stuff, 3400, rb), Piece.of('lights', lg.field(.0025), ember_stuff, 1500, lg), Piece('eye', *D.eyes(), eye_stuff(D, '2c4460', '6fb0ff', 1.1, white='0c0f15', pupil=.955, burn=.03), 'Skull', dense=1.6), Piece('lid', *D.lids(hd.v), lid_stuff('07080c', '1c2027'), 'Skull', dense=1.5), Piece.of('tongue', tg.field(.002), tongue_stuff, 420, tg)] + one('tooth', D.teeth(1.05), tooth_dark) + one('claw', [c for c in D.claws(.033, .0062) if c[0][:3] != 'Pad'], lambda m: (lambda o: o | dict(col=o['col'].mean(1, keepdims=True) * srgb('8c97a6') * 1.9))(claw_stuff(m)))
    return Beast(NAME, B, ps, size, body, .012, 8) if layout else ps
# ---- What comes off it -------------------------------------------------------------------------------------------------------------
def smoke_cell(w, h_, seed=1, thick=.5, dark='04060a', mid='0f131b', light='2b384a'):
    # A drawn-out wisp of vapour: folded along its length, whole near the root, thinning into threads and then into specks, never ending at a line.
    W, H = w * 2, h_ * 2; y, x = np.mgrid[0:H, 0:W].astype(np.float32); u, v = x / W, y / H; F = lambda a, b, o, z, sh=0: fbm(np.stack([((u + sh) * a).ravel(), (v * b).ravel(), 0 * u.ravel()], 1), o, z).reshape(H, W); warp = F(2.2, 3.2, 4, seed); u2 = warp * .17 * (.25 + v) + F(.6, 2., 2, seed + 9) * .16 * v
    r1 = 1 - np.abs(F(3.2, 1.5, 3, seed + 2, u2)) * 3.2; r2 = 1 - np.abs(F(8, 2.2, 3, seed + 3, u2)) * 2.8; r3 = 1 - np.abs(F(21, 4.0, 3, seed + 4, u2)) * 2.6; env = np.clip(1 - np.abs(u + u2 - .5) / (.42 * (1 - .30 * v)), 0, 1); d = env ** .8 * .95 + np.maximum(r1 * .42, 0) + np.maximum(r2, -.9) * .42 * (.35 + v) + np.maximum(r3, -.8) * .30 * smooth(v, .10, .6) - .22 - 1.12 * v ** 1.25 - .5 * smooth(v, .06, .0) + thick * .22
    grit = F(95, 60, 2, seed + 5) * 1.1 + F(46, 9, 2, seed + 6, u2) * .7; soft = .06 + .34 * smooth(v, .08, .65) + .16 * smooth(env, .35, .05); al = np.clip((d - .40 + grit * soft) / .10 + .5, 0, 1).astype(np.float32)
    t = np.clip(r1 * .45 + .25 * (1 - v) + warp * .5, 0, 1); one = np.ones((H, W, 1), np.float32); c = mix(srgb(dark)[None, None] * one, srgb(mid)[None, None] * one, t[..., None]); thin = np.clip(smooth(d, .80, .42) * .8 * smooth(v, .10, .55) + np.clip(r2 - .6, 0, 1) * .5 * smooth(v, .1, .5), 0, 1); c = c + (srgb(light) - c) * thin[..., None]; return _pelt._down(c.astype(np.float32), al, np.clip(warp * .8, -.5, .5), w, h_, .95)
def smoke_sheet():
    # The family's locks for the part that is still a hound, and wisps for the rest.
    base = coat_cells(('040508', '12161e', '2f3743'), ('07080c', '1d232d', '49525f'), head=('14171d', '40474f', '79818c')); sh = hair_sheet({k: dict(c, share=c['share'] * .8) for k, c in base.items()}, size=(1024, 1024)); H, W = sh['a'].shape; cut = int(W * .46); small = {k: (cv2.resize(sh[k], (cut, H), interpolation=cv2.INTER_AREA)) for k in ('col', 'a', 'ts', 'rough')}; at = {k: [(a * cut / W, b * cut / W) for a, b in v] for k, v in sh['at'].items()}; n = 5; w = (W - cut) // n
    for k in small: q = sh[k]; q[:, :cut] = small[k]
    sh['a'][:, cut:] = 0
    for i in range(n):
        s = smoke_cell(w - 12, H - 8, 40 + i, (.60, .46, .32, .20, .10)[i]); X = slice(cut + i * w + 6, cut + i * w + w - 6); hit = s['a'] > .3; from scipy.ndimage import distance_transform_edt as edt; j = edt(~hit, return_distances=False, return_indices=True); sh['col'][4:H - 4, X] = np.maximum(s['col'][j[0], j[1]], .001); sh['a'][:, X] = 0; sh['a'][4:H - 4, X] = s['a']; nx = s['nx'][j[0], j[1]]; nn = np.stack([nx, 0 * nx, np.sqrt(1 - nx ** 2)], 2); sh['ts'][4:H - 4, X] = nn; sh['rough'][4:H - 4, X] = .92; at.setdefault('smoke', []).append(((cut + i * w + 6) / W, (cut + i * w + w - 6) / W))
    sh['at'] = at; return sh
def pelt():
    body = hide(); solid = lambda P, N: (leaving(P) < .16) * (1 - .97 * D.flank(P, N)) * smooth(fbm(P * 9, 3, seed=1), .40, .0); going = lambda a, b: lambda P, N: smooth(leaving(P), a, b)
    plan = [dict(name='nap', box=head_box(D), n=620, apart=.0066, long=lambda P, N: .015 + .014 * smooth(D.to_head(P)[1], .12, .0), wide=.0125, flat=True, all=True, coat='_h', keep=lambda P, N: on_head(D)(P, N) * (leaving(P) < .2)),
        dict(name='cheek', box=head_box(D), n=120, apart=.0095, long=.046, wide=.018, cell='short', coat='_h', lift=.20, droop=.2, segs=3, cols=1, all=True, swirl=.3, keep=lambda P, N: (leaving(P) < .3) * (lambda q: smooth(q[1], .035, .0) * (q[1] > -.07) * (np.abs(q[0]) > .028) * (q[2] < .035))(D.to_head(P))),
        dict(name='fuzz', box=((-.14, -.40, .30), (.14, .22, .66)), n=560, apart=.0120, long=.044, wide=.019, cell='short', lift=.14, droop=.1, segs=2, cols=1, swirl=.55, keep=solid),
        dict(name='ruff', box=((-.10, -.52, .36), (.10, -.18, .68)), n=250, apart=.0148, long=.085, wide=.029, cell='clump', lift=.26, droop=.25, segs=3, cols=1, swirl=.5, uneven=.45),
        dict(name='hackle', box=((-.034, -.52, .55), (.034, .06, .70)), n=100, apart=.0118, long=.110, wide=.026, cell='clump', lift=.45, droop=.15, segs=4, cols=1, uneven=.45, keep=lambda P, N: N[:, 2] > .5)]
    out = fur(D, body, plan)
    # It streams back and up, each wisp curling over, so that from behind one looks at its breadth and not along it.
    aft = lambda P, N: np.stack([N[:, 0] * .22 + .22 * np.sin(P[:, 0] * 90 + P[:, 1] * 31), np.ones(len(P)) * .9, .46 + .22 * (P[:, 2] > .45) + .75 * smooth(P[:, 2], .20, .06)], 1); every = lambda P, N: np.ones(len(P))
    for i, q in enumerate([dict(box=((-.10, .00, .50), (.10, .50, .62)), n=58, apart=.034, long=.30, wide=.085, lift=.38, keep=lambda P, N: (N[:, 2] > .2) * 1.), dict(box=((-.14, .14, .28), (.14, .54, .56)), n=46, apart=.034, long=.26, wide=.070, lift=.24, keep=going(.12, .45)), dict(box=((-.14, .22, .045), (.14, .56, .30)), n=30, apart=.030, long=.17, wide=.045, lift=.24, keep=going(.2, .5)), dict(box=((-.13, -.27, .05), (.13, -.12, .22)), n=22, apart=.026, long=.12, wide=.045, lift=.22, keep=lambda P, N: N[:, 1] > .1), dict(box=((-.04, .46, .44), (.04, .98, .56)), n=56, apart=.022, long=.36, wide=.095, lift=.32), dict(box=((-.09, -.60, .58), (.02, -.44, .82)), n=20, apart=.018, long=.13, wide=.040, lift=.30, keep=going(.25, .5))]):
        q = dict(q); P, N = _pelt.scatter(body, q.pop('box'), q.pop('n'), q.pop('keep', every), q.pop('apart'), 60 + i); out.append(_pelt.grow(None, P - N * .010, N, aft, q.pop('long'), q.pop('wide'), droop=-.62, curl=.80, segs=5, cols=(2 if i < 2 or i == 4 else 1), cell='smoke', name='smoke', tip=1.35, turn=1.5, arch=.45, seed=80 + i, swirl=.5, patch=.10, uneven=.45, **q))
    return out, smoke_sheet()
SOFT = [(('ruff', 'hackle'), 'H', dict(size=.15, least=.05, firm=1.6)), (('smoke',), 'S', dict(size=.15, least=.05))]
def rig(): return RIG(D, post=dict(Nape=(-7, 0, 0), Skull=(5, 0, 0)))
STAGE = dict(eye=(-3, -1.2, .8), at=(0, .02, .40), wide=2.5)
SHOTS = [((-3, -2.2, 1.3), (0, .04, .36), 1.9), ((-4, 0, .5), (0, .06, .36), 2.05), ((0, -4, .6), (0, 0, .36), 1.0), ((-2.2, -2.2, .9), (0, -.65, .585), .50), ((2.4, 3, 1.6), (0, .06, .36), 1.9), ((-3, .3, .7), (0, .18, .42), .72)]
RINGS = [(D.eye * (s, 1, 1), .026 * D.p.head, (.7 * s, -.7, .15)) for s in (1, -1)]
