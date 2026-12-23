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
D = Dog(B, pitch=11., g=.88, bone=.94, paw=1.05, cage=CAGE, loin=(.040, .036), belly=.452, neck=.94, temple=.2, jaw=.98, head=1.02, muzzle=1.10, ears=1.12, ribs=1.1, tail=.9, face=(-1, .150, .006, .030, .014), wounds=[(-1, .045, .468, .135, .080, -.10)])
h, J = D.h, D.J; COLD = '3f86e8'
_bites = [(1, .90, .012, .010)]
def leaving(P):
    # How far each place has gone over: 0 is flesh, 1 is air. Behind the ribs, along the top of the back, below the knees and at the heels.
    y, z = P[:, 1], P[:, 2]; hind = smooth(y, .14, .46) * (.62 + .24 * smooth(z, .40, .12)); back = .55 * smooth(y, -.10, .22) * smooth(z, .555, .60); fore = .52 * smooth(z, .20, .07) * (y < .05) * smooth(y, -.262, -.205); end = smooth(y, .52, .80) * .5; return np.clip(np.maximum.reduce([hind + back * .5, back, fore]) + end, 0, 1.3)
def grain(P):
    leg = smooth(P[:, 2], .40, .28)[:, None]; return (fbm(P * (34, 6.5, 30), 3, seed=21)[:, None] * (1 - leg) + fbm(P * (34, 26, 7.5), 3, seed=22)[:, None] * leg)[:, 0] * 1.05 + fbm(P * (70, 24, 60), 2, seed=23) * .28
def dissolve(g):
    P = g.points().reshape(-1, 3); a = g.g.reshape(-1).copy(); k = np.flatnonzero((a < .012) & ((P[:, 1] > -.12) | (P[:, 2] < .22))); P = P[k]; d = leaving(P); core = np.full(len(P), 9., np.float32); e = np.where(d > .02, (d + grain(P) * smooth(d, .02, .30) * 1.1 - .74) * .040, -1)
    # A thread of it holds along each bone, so that no part of it is loose.
    for sg in (1, -1):
        for q in (('HaunchL', 'CalfL', 'HockL', 'HeelL', 'PadL'), ('PawL', 'ToeL')):
            L = curve(np.array([J(b) * (sg, 1, 1) for b in q] + ([J('PadL') * (sg, 1, 1) + (0, -.045, -.010)] if len(q) > 2 else [])), 60); core = np.minimum(core, cKDTree(L).query(P)[0] - .0098)
    L = curve(np.array([J(b) - (0, 0, .022 if b in ('Spine', 'Croup') else .0) for b in ('Spine', 'Croup', 'Tail', 'Tail2')]), 60); core = np.minimum(core, cKDTree(L).query(P)[0] - .013); a[k] = np.maximum(a[k] + .0035 * smooth(d, .2, .8), np.minimum(e, core)); g.g = a.reshape(g.g.shape); return g
COAT = dict(back='15181f', side='2b313c', pale='434b58', deep='07080b', skin='262a33', blush='474d5a', meat='232331', crust='0b0c12', bone='5c5f62', ember=COLD)
def hide(cut=True): return D.hide(_bites, out=.62, back=1.15, long=.105)
def skin():
    f = D.hide_stuff(COAT, bald=.22, legs=.35, glow=1.5)
    def q(m):
        # Where it is leaving the hair is gone, the flesh is dark glass, and only the torn edges hold a little of the light within.
        o = f(m); P = m['P']; d = leaving(P); e = d + grain(P) * smooth(d, .02, .30) * 1.1; k = smooth(d, .10, .55)[:, None]; edge = smooth(e, .35, .80) * smooth(d, .12, .3) * (m['cv'] > -.6); n = fbm(P * 30, 3, seed=5); g_ = o['col']; o['col'] = mix(g_, srgb('0a0d14') * (1 + .8 * n)[:, None], k); o['rough'] = mix(o['rough'], .42 + .1 * n, k[:, 0]); o['H'] = o['H'] * (1 - .8 * k[:, 0]); o['glow'] = o['glow'] * (1 - .6 * k) + srgb(COLD) * (edge * (.015 + .10 * np.clip(n + .1, 0, 1)))[:, None]; return o
    return q
def build(size=2048, fine=.0030, layout=True):
    body = hide(); g = dissolve(D.flay(D.rot(D.under(D.drape(body.field(fine)))))); one = lambda n, L, mat, thin=False: [Piece(n, *q, mat, b, thin=thin) for b, q in L]
    hd = Piece.of('hide', g, skin(), 26000, body, least=.004); hd.bone = D.carrier(hd, body); rb, lg, tg = D.bare_ribs(broken=[(4, .30, .44), (8, .44, .80)]), D.lights(9), D.tongue()
    ps = [hd, Piece.of('ribs', rb.field(.0018), lambda m: bone_stuff(m, '666b72', '14171e'), 3400, rb), Piece.of('lights', lg.field(.0025), lights_stuff(COLD, .85), 1500, lg), Piece('eye', *D.eyes(), eye_stuff(D, '5a7898', '6fb0ff', .6, white='101318'), 'Skull', dense=1.6), Piece.of('tongue', tg.field(.002), tongue_stuff, 420, tg)] + one('tooth', D.teeth(1.05), tooth_stuff) + one('claw', [c for c in D.claws(.033, .0062) if c[0][:3] != 'Pad'], claw_stuff)
    return Beast(NAME, B, ps, size, body, .012, 8) if layout else ps
# ---- What comes off it -------------------------------------------------------------------------------------------------------------
def smoke_cell(w, h_, seed=1, thick=.5, dark='05070b', mid='161c27', light='3e506c'):
    # A drawn-out wisp: sheets of vapour folded along their length, whole near the root, in threads and then in nothing toward the end.
    W, H = w * 2, h_ * 2; y, x = np.mgrid[0:H, 0:W].astype(np.float32); u, v = x / W, y / H; P = np.stack([u.ravel(), v.ravel(), 0 * u.ravel()], 1); warp = fbm(P * (2.2, 3.2, 1), 4, seed).reshape(H, W); bend = fbm(P * (.6, 2., 1), 2, seed + 9).reshape(H, W); u2 = u + warp * .16 * (.25 + v) + bend * .12 * v; Q = np.stack([u2.ravel() * 3.6, v.ravel() * 1.7, 0 * u.ravel()], 1); r1 = 1 - np.abs(fbm(Q, 3, seed + 2)).reshape(H, W) * 3.4; Q2 = np.stack([u2.ravel() * 9, v.ravel() * 2.4 + warp.ravel(), 0 * u.ravel()], 1); r2 = 1 - np.abs(fbm(Q2, 3, seed + 3)).reshape(H, W) * 3.; f = np.maximum(r1, r2 * .82); env = np.clip(1 - np.abs(u2 - .5) / (.40 * (1 - .35 * v)), 0, 1) ** .7; a = f * .55 + env * .85 - .15 - .80 * v ** 1.5 - .5 * smooth(v, .05, .0) + thick * .22; al = smooth(a, .44, .50).astype(np.float32); t = np.clip(r1 * .5 + .3 * (1 - v) + warp * .5, 0, 1); c = mix(srgb(dark)[None, None] * np.ones((H, W, 1), np.float32), srgb(mid)[None, None] * np.ones((H, W, 1), np.float32), t[..., None]); c = c + (srgb(light) - c) * (np.clip(r2 - .55, 0, 1) * .9 * smooth(v, .1, .5))[..., None]; return _pelt._down(c.astype(np.float32), al, np.clip(warp, -.5, .5), w, h_, .9)
def smoke_sheet():
    # The family's locks for the part that is still a hound, and wisps for the rest.
    base = coat_cells(('040508', '10131a', '2c333f'), ('07080c', '1f2530', '4c5563')); sh = hair_sheet({k: dict(c, share=c['share'] * .8) for k, c in base.items()}, size=(1024, 1024)); H, W = sh['a'].shape; cut = int(W * .40); small = {k: (cv2.resize(sh[k], (cut, H), interpolation=cv2.INTER_AREA)) for k in ('col', 'a', 'ts', 'rough')}; at = {k: [(a * cut / W, b * cut / W) for a, b in v] for k, v in sh['at'].items()}; n = 4; w = (W - cut) // n
    for k in small: q = sh[k]; q[:, :cut] = small[k]
    sh['a'][:, cut:] = 0
    for i in range(n):
        s = smoke_cell(w - 12, H - 8, 40 + i, (.62, .5, .35, .2)[i]); X = slice(cut + i * w + 6, cut + i * w + w - 6); hit = s['a'] > .3; from scipy.ndimage import distance_transform_edt as edt; j = edt(~hit, return_distances=False, return_indices=True); sh['col'][4:H - 4, X] = np.maximum(s['col'][j[0], j[1]], .001); sh['a'][:, X] = 0; sh['a'][4:H - 4, X] = s['a']; nx = s['nx'][j[0], j[1]]; nn = np.stack([nx, 0 * nx, np.sqrt(1 - nx ** 2)], 2); sh['ts'][4:H - 4, X] = nn; sh['rough'][4:H - 4, X] = .92; at.setdefault('smoke', []).append(((cut + i * w + 6) / W, (cut + i * w + w - 6) / W))
    sh['at'] = at; return sh
def pelt():
    body = hide(); solid = lambda P, N: (leaving(P) < .16) * (1 - .97 * D.flank(P, N)) * smooth(fbm(P * 9, 3, seed=1), .40, .0); going = lambda a, b: lambda P, N: smooth(leaving(P), a, b)
    plan = [dict(name='fuzz', box=((-.14, -.40, .30), (.14, .22, .66)), n=620, apart=.0115, long=.046, wide=.020, cell='short', lift=.18, droop=.1, segs=2, cols=1, keep=solid),
        dict(name='ruff', box=((-.10, -.52, .36), (.10, -.18, .68)), n=260, apart=.0145, long=.085, wide=.027, cell='clump', lift=.28, droop=.25, segs=3, cols=1),
        dict(name='hackle', box=((-.030, -.52, .55), (.030, .06, .70)), n=120, apart=.0105, long=.125, wide=.022, cell='wisp', lift=.55, droop=.20, segs=4, cols=1, keep=lambda P, N: N[:, 2] > .5)]
    out = fur(D, body, plan)
    aft = lambda P, N: np.stack([N[:, 0] * .25, np.ones(len(P)), .10 + .25 * (P[:, 2] > .45) + .75 * smooth(P[:, 2], .20, .06)], 1)
    for i, q in enumerate([dict(box=((-.10, .02, .50), (.10, .50, .62)), n=56, apart=.034, long=.34, wide=.125, lift=.42, keep=lambda P, N: (N[:, 2] > .2) * 1.), dict(box=((-.14, .16, .28), (.14, .54, .56)), n=90, apart=.032, long=.36, wide=.125, lift=.30, keep=going(.12, .45)), dict(box=((-.14, .22, .045), (.14, .56, .30)), n=80, apart=.028, long=.25, wide=.090, lift=.30, keep=going(.2, .5)), dict(box=((-.13, -.27, .05), (.13, -.12, .22)), n=40, apart=.024, long=.17, wide=.062, lift=.25, keep=lambda P, N: N[:, 1] > .1), dict(box=((-.04, .48, .44), (.04, .98, .56)), n=60, apart=.022, long=.44, wide=.140, lift=.35)]):
        q = dict(q); P, N = _pelt.scatter(body, q.pop('box'), q.pop('n'), lambda P, N, k=q.pop('keep', None): np.ones(len(P)) if k is None else k(P, N), q.pop('apart'), 60 + i); out.append(_pelt.grow(None, P - N * .012, N, aft, q.pop('long'), q.pop('wide'), droop=-.35, curl=.55, segs=5, cols=2, cell='smoke', name='smoke', tip=1.25, turn=.9, arch=.30, seed=80 + i, **q))
    return out, smoke_sheet()
SOFT = [(('ruff', 'hackle'), 'H', dict(size=.15, least=.05, firm=1.6)), (('smoke',), 'S', dict(size=.15, least=.05))]
def rig(): return RIG(D)
STAGE = dict(eye=(-3, -1.2, .8), at=(0, .02, .40), wide=2.5)
SHOTS = [((-3, -2.2, 1.3), (0, .04, .36), 1.9), ((-4, 0, .5), (0, .06, .36), 2.05), ((0, -4, .6), (0, 0, .36), 1.0), ((-2.2, -2.2, .9), (0, -.65, .585), .50), ((2.4, 3, 1.6), (0, .06, .36), 1.9), ((-3, .3, .7), (0, .18, .42), .72)]
RINGS = [(D.eye * (s, 1, 1), .026 * D.p.head, (.7 * s, -.7, .15)) for s in (1, -1)]
