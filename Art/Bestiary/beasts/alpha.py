# The Alpha Hound: what a Hollow Hound becomes if it eats for thirty years. A third heavier before, sloping behind like a hyena, its head carried
# low under a boss of horn. One horn was broken in a fight and healed over. The rot is in it too, but it has it under the skin.
from canine import *
from canine import rig as RIG, _pelt
NAME, BASE = 'Alpha', 'hound'
B = table([('Rig', (0, 0, 0), None), ('Croup', (0, .320, .560), 'Rig'), ('Spine', (0, .11, .620), 'Croup'), ('Withers', (0, -.12, .672), 'Spine'), ('Nape', (0, -.300, .688), 'Withers'), ('Crest', (0, -.430, .694), 'Nape'), ('Skull', (0, -.545, .688), 'Crest'), ('Muzzle', (0, -.800, .596), 'Skull'), ('Jaw', (0, -.570, .648), 'Skull'), ('Tongue', (0, -.675, .605), 'Jaw'), ('TongueTip', (0, -.735, .597), 'Tongue'),
    ('EarL', (.060, -.528, .742), 'Skull'),
    ('BladeL', (.056, -.100, .740), 'Withers'), ('ShoulderL', (.108, -.315, .508), 'BladeL'), ('ForeL', (.120, -.180, .382), 'ShoulderL'), ('PawL', (.118, -.205, .160), 'ForeL'), ('ToeL', (.122, -.240, .0600), 'PawL'),
    ('HaunchL', (.076, .345, .512), 'Croup'), ('CalfL', (.108, .215, .355), 'HaunchL'), ('HockL', (.098, .435, .205), 'CalfL'), ('HeelL', (.102, .398, .070), 'HockL'), ('PadL', (.104, .345, .0440), 'HeelL'),
    ('Tail', (0, .425, .545), 'Croup'), ('Tail2', (0, .505, .485), 'Tail'), ('Plume', (0, .560, .395), 'Tail2'), ('Plume2', (0, .590, .305), 'Plume')])
CAGE = ((-.310, .690, .490, .060), (-.25, .702, .410, .088), (-.16, .712, .352, .108), (-.05, .705, .352, .118), (.05, .685, .385, .114), (.12, .655, .425, .098), (.17, .632, .460, .078))
D = Dog(B, pitch=20., g=1.42, bone=1.34, paw=1.24, cage=CAGE, loin=(.066, .056), belly=.470, neck=1.46, temple=1., jaw=1.36, head=1.30, muzzle=.68, ears=.86, ribs=.75, hollows=.3, tail=1.3, face=(1, .105, .046, .055, .030), wounds=[(-1, .075, .515, .100, .066, -.18)])
h, J = D.h, D.J
_bites = [(-1, .80, -.022, .015), (-1, .98, .0, .014), (1, .55, .031, .010)]
# ---- Horn --------------------------------------------------------------------------------------------------------------------------
LEFT = [h(*p) for p in ((.028, .030, .050), (.060, .010, .084), (.100, -.034, .102), (.136, -.082, .108), (.156, -.112, .140), (.152, -.104, .188))]
RIGHT = [p * (-1, 1, 1) for p in LEFT[:4]]; RIGHT[-1] = lerp(RIGHT[-2], RIGHT[-1], .35)
def _line(P, w0, w1, n=60): q = curve(np.array([(*p, 0) for p in P]), n)[:, :3]; u = np.linspace(0, 1, n); return q, w0 + (w1 - w0) * u ** .85
def horns():
    # Both cores out of one boss across the brow, the boss grown over the bone like bark over a nail.
    s = Sculpt(.012); L, w = _line(LEFT, .0400, .0040); R, v = _line(RIGHT, .0400, .0275)
    for q, a in ((L, w), (R, v)): s.limb('Skull', [(*p, r, r * .84) for p, r in zip(q[::4], a[::4])], .010, wide=(0, 1, .3), n=40)
    for x, f, u, r in ((.026, .036, .050, .030), (.012, .066, .049, .019), (.036, .058, .043, .017), (.030, .002, .058, .024), (.010, .020, .062, .020)): [s.ball('Skull', h(sg * x * (1 if sg > 0 else .94), f, u), r * D.p.head * np.array((1.15, 1, .72)), .012, axes=D.HA) for sg in (1, -1)]
    s.limb('Skull', [(*h(-.040, .034, .046), .017), (*h(0, .044, .054), .015), (*h(.040, .034, .046), .017)], .012)
    # where the right one broke: a slant of splinters, long since dull, and a lip grown round it
    e, d = R[-1], unit(R[-1] - R[-6]); s.ball('Skull', R[-7], .0300, .008); r = np.random.default_rng(6)
    for i in range(9): a = i * 2.4; o = np.cross(d, unit((cos(a), sin(a), .3))) * r.uniform(.008, .022); s.limb(None, [(*(e + o + d * r.uniform(-.014, .004)), .0060), (*(e + o * 1.25 + d * .05), .0125)], .002, op=1)
    return s
def horned():
    s = horns(); g = s.field(.0020); L, w = _line(LEFT, .0400, .0040, 240); R, v = _line(RIGHT, .0400, .0275, 160); k = np.abs(g.g) < .009; P = g.points()[k]; add = np.zeros(len(P), np.float32); boss = np.zeros(len(P), np.float32) + 1
    for q, a in ((L, w), (R, v)):
        dd, i = cKDTree(q).query(P); ln = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(q, axis=0), axis=1))]); u = ln[i]; on = smooth(dd, a[i] * 1.7, a[i] * 1.25) * smooth(u, .034, .060); n = fbm(P * 22, 2, seed=5); ph = (u + .009 * n) / (.0205 - .034 * u); ring = np.abs((ph % 1) - .5) * 2; ring = 1 - ring ** 2.2; fade = smooth(u, ln[-1] * 1.02 if len(q) == 240 else 9., ln[-1] * .55 if len(q) == 240 else 8.); add += on * ((ring - .55) * .0034 * (1 + 1.2 * fbm(P * 15, 2, seed=11)) * fade + .0010 * fbm(P * 60, 3, seed=7)); boss = np.minimum(boss, 1 - on)
    add += boss * (.0030 * fbm(P * 55, 4, seed=3) - .0022 * smooth(np.abs(fbm(P * 34, 3, seed=9)), .06, .0)); g.g[k] -= add; return s, g
_LK = cKDTree(np.concatenate([_line(LEFT, .040, .0040, 200)[0], _line(RIGHT, .040, .0275, 120)[0]])); _LU = np.concatenate([np.linspace(0, 1, 200), np.linspace(0, .5, 120)])
def horn_stuff(m):
    P, cv = m['P'], m['cv']; _, i = _LK.query(P); u = _LU[i]; big = fbm(P * 12, 3, seed=1); n = fbm(P * 70, 4, seed=2); T = unit(LEFT[3] - LEFT[1]); al = P @ T; q = P - al[:, None] * T; fib = fbm(q * 260 + (al * 22)[:, None], 3, seed=4); c = mix(srgb('17130f'), srgb('4a3b2a'), np.clip(.20 + u * .75 + big * .4 + fib * .35, 0, 1)); c = mix(c, srgb('8d7a5a'), np.clip(smooth(u, .68, 1.) * .8 + smooth(cv, .15, .8) * .30, 0, .9)); c = mix(c, srgb('0d0a08'), np.clip(smooth(-cv, .05, .6) * .75 + (.7 - m['ao']) * .6, 0, .85)); e = smooth(np.linalg.norm(P - RIGHT[-1], axis=1), .030, .016); c = mix(c, srgb('6b5a43') * (1 + fib)[:, None], e * .7); dust = smooth(m['N'][:, 2], .3, .9) * np.clip(.4 + n, 0, 1) * .25; c = mix(c, srgb('6a5f50'), dust); return dict(col=c, rough=np.clip(.58 + .12 * n - .16 * smooth(u, .5, 1) - .06 * smooth(cv, .1, .6) + .2 * dust, .3, .95), H=.00022 * fib + .0003 * n)
# ---- Body --------------------------------------------------------------------------------------------------------------------------
def hide(cut=True):
    x = D.hide(_bites, out=.75, back=.55)
    # A short broad muzzle: flews over the fangs, a thick bridge, a chin to carry the lower ones.
    k = D.p.head
    x.limb('Skull', [(*h(.036, .120, -.016), .0125 * k, .0200 * k), (*h(.0345, .170, -.0195), .0130 * k, .0180 * k), (*h(.0285, .222, -.0200), .0125 * k, .0145 * k)], .012 * k, sym=True); x.limb('Skull', [(*h(0, .110, .026), .026 * k, .014 * k), (*h(0, .180, .009), .022 * k, .013 * k), (*h(0, .225, .002), .018 * k, .011 * k)], .014 * k)
    x.limb('Jaw', [(*h(.0335, .110, -.074), .0125 * k, .0190 * k), (*h(.0265, .170, -.068), .0120 * k, .0165 * k), (*h(.0120, .220, -.062), .0140 * k, .0145 * k)], .012 * k, sym=True)
    # The skin rises round the horns' roots in a rolled collar.
    for q in (LEFT, RIGHT):
        d = unit(q[1] - q[0]); a = unit(np.cross(d, (0, 1, .2))); b = np.cross(d, a); c = lerp(q[0], q[1], .30)
        t = np.linspace(0, 2 * pi, 25); x.limb('Skull', [(*(c + (a * cos(u) + b * sin(u)) * (.0425 + .0015 * sin(3 * u)) - d * (.005 + .003 * sin(2 * u + 1))), .0085 + .0012 * sin(3 * u + 1)) for u in t], .013, n=50)
    return x
def gouges(g):
    # Old claws: three furrows over the right shoulder, one across the muzzle. They have healed as shine and pucker.
    L = [np.array([(-.128, -.285 + .026 * i, .585 - .012 * i), (-.150, -.225 + .028 * i, .525 - .014 * i), (-.150, -.165 + .030 * i, .455 - .010 * i)]) for i in range(3)] + [np.array([h(-.008, .185, .015), h(-.026, .150, .010), h(-.040, .125, -.012)])]; Q = np.concatenate([curve(q, 40) for q in L]); D.scars = cKDTree(Q); k = np.abs(g.g) < .012; P = g.points()[k]; d, _ = D.scars.query(P); g.g[k] += .0030 * np.exp(-(d / .0036) ** 2) - .0024 * np.exp(-((d - .0085) / .0035) ** 2); return g
COAT = dict(back='1f1a18', side='40342c', pale='584839', deep='0d0a09', skin='3a2e2b', blush='5a443d', meat='341a14', crust='150b08', bone='7d6d53', ember='6a2fae')
def skin():
    f = D.hide_stuff(COAT, bald=.14, glow=1.2)
    def q(m):
        o = f(m); P = m['P']; g_, _ = D.gone(P); t = D.trunk().at(P); v = fbm(P * 20, 4, seed=8); s = smooth(g_, 1.9, 1.15) * smooth(g_, 1.02, 1.12) * (t > -.015); o['glow'] = o['glow'] + srgb('6a2fae') * (s * .028 * np.clip(.2 + v * 1.6, 0, 1))[:, None]          # it shows through where the skin is thin
        d, _ = D.scars.query(P); w = smooth(d, .010, .003); o['col'] = mix(o['col'], srgb('6d524b') * (1 + .5 * fbm(P * 90, 3, 4))[:, None], w * .8); o['rough'] = mix(o['rough'], .48, w); o['H'] = o['H'] * (1 - .8 * w); return o
    return q
def build(size=2048, fine=.0030, layout=True):
    body = hide(); g = gouges(D.flay(D.rot(D.under(D.drape(body.field(fine)))))); one = lambda n, L, mat, thin=False: [Piece(n, *q, mat, b, thin=thin) for b, q in L]
    hd = Piece.of('hide', g, skin(), 24000, body); hd.bone = D.carrier(hd, body); rb, lg, tg = D.bare_ribs(broken=[(7, .40, .55)]), D.lights(), D.tongue(); hs, hg = horned()
    ps = [hd, Piece.of('ribs', rb.field(.0018), lambda m: bone_stuff(m, '6f5d45', '1c120d'), 3000, rb), Piece.of('lights', lg.field(.0025), lights_stuff('7a34c4', .55), 1200, lg), Piece('eye', *D.eyes(), eye_stuff(D, '5a3c14', 'b06a30', .10, white='2a2020'), 'Skull', dense=1.6), Piece.of('tongue', tg.field(.002), tongue_stuff, 420, tg), Piece.of('horn', hg, horn_stuff, 5200, 'Skull', dense=1.15)] + one('tooth', D.teeth(1.34), tooth_stuff) + one('claw', D.claws(.034, .0074), claw_stuff)
    return Beast(NAME, B, ps, size, body, .012, 8) if layout else ps
def pelt():
    body = hide(); W = J('Withers'); part = lambda y0, y1: lambda P, N: smooth(P[:, 1], y1, y1 - .05)
    side = lambda P, N: .35 + .65 * smooth(N[:, 2], -.6, .2)
    clear = lambda P, N: np.where(np.minimum(cKDTree(np.array(LEFT)).query(P)[0], cKDTree(np.array(RIGHT)).query(P)[0]) > .052, 1., 0)
    plan = [dict(name='fuzz', box=((-.20, -.20, .36), (.20, .48, .78)), n=1000, apart=.0135, long=.050, wide=.024, cell='short', lift=.20, droop=.15, segs=2, cols=1, keep=lambda P, N: 1 - .5 * D.flank(P, N)),
        dict(name='under', box=((-.19, -.52, .36), (.19, -.02, .80)), n=420, apart=.0170, long=.105, wide=.040, cell='clump', lift=.30, droop=.40, segs=3, cols=1, keep=clear),
        dict(name='mane', box=((-.18, -.56, .40), (.18, -.06, .82)), n=430, apart=.0160, long=lambda P, N: .135 + .055 * smooth(N[:, 2], -.2, .7), wide=.034, cell='clump', lift=.62, droop=.62, segs=4, cols=1, curl=.3, keep=lambda P, N: clear(P, N) * smooth(P[:, 1], -.06, -.16)),
        dict(name='mane', box=((-.05, -.58, .66), (.05, .10, .84)), n=200, apart=.0105, long=lambda P, N: .20 - .10 * smooth(P[:, 1], -.12, .10), wide=.028, cell='wisp', lift=1.05, droop=.75, segs=4, cols=1, curl=.3, keep=lambda P, N: clear(P, N) * (N[:, 2] > .55)),
        dict(name='mane', box=((-.09, -.42, .33), (.09, -.10, .50)), n=130, apart=.0140, long=.125, wide=.032, cell='clump', lift=.35, droop=1.1, segs=4, cols=1, keep=lambda P, N: N[:, 2] < .1),
        dict(name='breech', box=((-.15, .32, .30), (.15, .50, .52)), n=80, apart=.014, long=.064, wide=.024, cell='clump', lift=.40, droop=.8, segs=3, cols=1, keep=lambda P, N: N[:, 1] > .35),
        dict(name='elbow', box=((-.17, -.20, .22), (.17, -.08, .44)), n=60, apart=.011, long=.072, wide=.021, cell='wisp', lift=.45, droop=.7, segs=3, cols=1, keep=lambda P, N: N[:, 1] > .45),
        dict(name='brush', box=((-.06, .41, .16), (.06, .70, .58)), n=170, apart=.0110, long=lambda P, N: .075 + .055 * smooth(P[:, 2], .54, .38) * smooth(P[:, 2], .14, .26), wide=.026, cell='clump', lift=.40, droop=.5, segs=3, cols=1, keep=lambda P, N: P[:, 1] > .45)]
    return fur(D, body, plan), hair_sheet(coat_cells(('080606', '1d1816', '463a31'), ('0e0b09', '392c23', '6f5a46'), '8d867c'))
SOFT = [(('mane', 'breech', 'elbow', 'brush'), 'H', dict(size=.15, least=.05, firm=1.4))]
def rig(): return RIG(D, post=dict(Nape=(9, 0, 0), Skull=(-7, 0, 0)))
STAGE = dict(eye=(-3, -1.2, .8), at=(0, -.05, .47), wide=2.4)
SHOTS = [((-3, -2.2, 1.3), (0, -.08, .46), 1.75), ((-4, 0, .5), (0, -.08, .46), 1.80), ((0, -4, .6), (0, 0, .46), 1.2), ((-2.2, -2.2, .9), (0, -.62, .70), .62), ((2.4, 3, 1.6), (0, -.02, .44), 1.75), ((-3, -.9, .5), (0, -.10, .54), .66)]
RINGS = [(D.eye * (s, 1, 1), .026 * D.p.head, (.7 * s, -.7, .15)) for s in (1, -1)]
