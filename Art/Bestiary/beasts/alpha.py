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
D = Dog(B, pitch=20., g=1.42, bone=1.34, paw=1.24, cage=CAGE, loin=(.066, .056), belly=.470, neck=1.46, temple=1., jaw=1.36, head=1.30, muzzle=.68, ears=1.06, snarl=1.15, stop=1.3, tell=1.2, dead=dict(Body=(-.13, .06, -.424), Nape=(6, 5, 2), Skull=(0, 5, 2)), fade=.045, pale=.050, scowl=.8, ribs=.75, hollows=.3, tail=1.3, face=(1, .105, .046, .055, .030), wounds=[(-1, .075, .505, .108, .078, -.18)])
h, J = D.h, D.J
_bites = [(-1, .62, -.030, .018), (-1, .86, .0, .022), (1, .55, .031, .010), (1, .90, -.012, .007)]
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
    x = D.hide(_bites, out=.95, back=.35, long=.092)
    # A short broad muzzle: flews over the fangs, a thick bridge, a chin to carry the lower ones.
    k = D.p.head
    x.limb('Skull', [(*h(.036, .120, -.016), .0125 * k, .0200 * k), (*h(.0345, .170, -.0195), .0130 * k, .0180 * k), (*h(.0285, .222, -.0200), .0125 * k, .0145 * k)], .012 * k, sym=True); x.limb('Skull', [(*h(0, .110, .026), .026 * k, .014 * k), (*h(0, .180, .009), .022 * k, .013 * k), (*h(0, .225, .002), .018 * k, .011 * k)], .014 * k)
    x.limb('Jaw', [(*h(.0335, .110, -.074), .0125 * k, .0190 * k), (*h(.0265, .170, -.068), .0120 * k, .0165 * k), (*h(.0120, .220, -.062), .0140 * k, .0145 * k)], .012 * k, sym=True)
    # The lip on its right was torn away over the great teeth and never closed.
    x.limb(None, [(*h(-.0420, .135, -.0310), .004 * k, .003 * k), (*h(-.0395, .160, -.0270), .009 * k, .0075 * k), (*h(-.0345, .188, -.0270), .007 * k, .005 * k)], .004, op=1)
    return x
def _vessels():
    # Swollen vessels that run out from the wound under the skin, forking twice: over the haunch, up to the backbone, down to the belly.
    r = np.random.default_rng(12); t = D.trunk(); sd, y0, z0, ry, rz, _ = D.p.wounds[0]; out = []; full = None
    def go(p, d, n, w):
        L = [(*p, w)]
        for i in range(n):
            d = unit(d + r.normal(0, .30, 2)); p = np.array(p) + d * .0095; L.append((*p, w * (1 - .75 * (i + 1) / n)))
            if w > .0022 and i in (4, 9): go(tuple(p), unit(d + np.array((-d[1], d[0])) * r.choice((-1, 1)) * .8), n - i - 1, w * .66)
        out.append(L)
    for a in (-.35, .15, .60, 1.5, 2.5, 3.6, 4.7): go((y0 + cos(a) * ry * .95, z0 + sin(a) * rz * .95), np.array((cos(a), sin(a))), 15, .0036)
    return [np.array(L) for L in out]
_VS = [curve(L, 5 * len(L)) for L in _vessels() if len(L) > 3]; _VT = cKDTree(np.concatenate([L[:, :2] for L in _VS])); _VW = np.concatenate([L[:, 2] for L in _VS]); _VU = np.concatenate([np.linspace(0, 1, len(L)) for L in _VS])
def vessel(P):
    # -> (0-1 on one of them, how far along it)
    d, i = _VT.query(P[:, 1:]); k = (P[:, 0] < -.03) & (d < .012); w = _VW[i]; return np.where(k, np.exp(-(d / (w * 1.5)) ** 2), 0).astype(np.float32), _VU[i]
def roots(g, k, P):
    # The skin puckers where it meets the horn, and the vessels stand up under it.
    e = np.zeros(len(P), np.float32)
    for q in (LEFT, RIGHT):
        d = unit(q[1] - q[0]); c = lerp(q[0], q[1], .30); w = P - c; al = w @ d; a = unit(np.cross(d, (0, 1, .2))); b = np.cross(d, a); rr = np.hypot(w @ a, w @ b); th = np.arctan2(w @ b, w @ a); on = np.exp(-((rr - .047) / .011) ** 2) * (np.abs(al) < .035); e += on * (.0022 * np.abs(np.sin(th * 7 + 2.5 * fbm(P * 26, 2, seed=4))) ** .6 - .0050)
    v, u = vessel(P); e -= v * .0030 * (1 - .6 * u); g.g[k] += e
def scarring():
    L = [np.array([(-.128, -.285 + .026 * i, .585 - .012 * i), (-.150, -.225 + .028 * i, .525 - .014 * i), (-.150, -.165 + .030 * i, .455 - .010 * i)]) for i in range(3)] + [np.array([h(-.004, .205, .010), h(.020, .165, .012), h(.036, .125, .006)]), np.array([h(.020, .088, .044), h(.040, .070, .036), h(.060, .030, .006)]), np.array([h(-.008, .185, .015), h(-.026, .150, .010), h(-.040, .125, -.012)])]; b = hide(); Q = np.concatenate([gaussian_filter1d(b.on(curve(q, 60), 9)[0], 2., axis=0, mode='nearest') for q in L]); D.scars = cKDTree(Q)
def gouges(g):
    # Old claws: three furrows over the right shoulder, one across the muzzle. They have healed as shine and pucker.
    scarring(); k = np.abs(g.g) < .012; P = g.points()[k]; roots(g, k, P); d, _ = D.scars.query(P); g.g[k] += .0030 * np.exp(-(d / .0036) ** 2) - .0024 * np.exp(-((d - .0085) / .0035) ** 2); return g
COAT = dict(mask='736859', back='1c1715', side='352c26', pale='231d1a', leg='191412', deep='0d0a09', skin='3f322f', blush='61483f', meat='341a14', crust='150b08', bone='7d6d53', ember='6a2fae', mud='29231e')
def skin():
    f = D.hide_stuff(COAT, bald=.10, glow=1.2)
    def q(m):
        o = f(m); P = m['P']; g_, _ = D.gone(P); t = D.trunk().at(P); v, u = vessel(P); v = v * (t > -.015) * (g_ > 1.02); o['col'] = mix(o['col'], srgb('1c0f16'), np.clip(v * .8, 0, 1)); o['rough'] = mix(o['rough'], .46, v * .7); o['glow'] = o['glow'] + srgb('6a2fae') * (v ** 3 * smooth(u, .40, .0) * .10)[:, None]          # it smoulders in them only close to the wound
        d, _ = D.scars.query(P); w = smooth(d, .010, .003); o['col'] = mix(o['col'], srgb('6d5148') * (1 + .5 * fbm(P * 90, 3, 4))[:, None], w * .85); o['rough'] = mix(o['rough'], .48, w); o['H'] = o['H'] * (1 - .8 * w); return o
    return q
def build(size=2048, fine=.0025, layout=True):
    body = hide(); g = gouges(D.flay(D.face(D.rot(D.under(D.drape(body.field(fine))))))); one = lambda n, L, mat, thin=False: [Piece(n, *q, mat, b, thin=thin) for b, q in L]
    hd = Piece.of('hide', g, skin(), 22400, body); hd.bone = D.carrier(hd, body); rb, lg, tg = D.bare_ribs(broken=[(7, .40, .55)]), D.lights(), D.tongue(); hs, hg = horned()
    ps = [hd, Piece.of('ribs', rb.field(.0018), rib_mat(D, '6f614b', '1c120d'), 3000, rb), Piece.of('lights', lg.field(.0025), lights_stuff('7a34c4', .55), 1200, lg), Piece('eye', *D.eyes(), eye_stuff(D, '8a5a1a', 'c07a30', .10, white='2a2020', pupil=.93, burn=0.), 'Skull', dense=1.6), Piece('lid', *D.lids(hd.v), lid_stuff('0e0a0a', '33282a'), 'Skull', dense=1.5), Piece.of('tongue', tg.field(.002), tongue_stuff, 420, tg), Piece.of('horn', hg, horn_stuff, 4200, 'Skull', dense=1.15)] + one('tooth', D.teeth(1.34), tooth_stuff) + one('claw', D.claws(.034, .0074), claw_stuff)
    return Beast(NAME, B, ps, size, body, .012, 8) if layout else ps
def pelt():
    body = hide(); W = J('Withers'); part = lambda y0, y1: lambda P, N: smooth(P[:, 1], y1, y1 - .05)
    clear = lambda P, N: np.where(np.minimum(cKDTree(np.array(LEFT)).query(P)[0], cKDTree(np.array(RIGHT)).query(P)[0]) > .056, 1., 0) * (np.minimum(*[np.linalg.norm(P - (D.B['EarL'][0] + V(.03, .01, .03)) * (q, 1, 1), axis=1) for q in (1, -1)]) > .058)
    # The mane parts over the shoulder blades: there the short coat, the blade and the old scars show.
    bl = lerp(J('BladeL'), J('ShoulderL'), .42) + V(0, .055, -.01); blade = lambda P, N: smooth(np.hypot((np.abs(P[:, 0]) > .05) * 0 + (P[:, 1] - bl[1]) / 1.0, (P[:, 2] - bl[2]) / 1.25) + .02 * fbm(P * 14, 3, seed=6), .085, .115) + (np.abs(P[:, 0]) < .06)
    scar = lambda P, N: D.scars.query(P)[0] > .016
    tip_ = V(.054, -.122, .752); horned = lambda P: np.linalg.norm(P * (0, 1, 1) + np.abs(P * (1, 0, 0)) - tip_, axis=1) > .040          # on the sharp corner of the blade a lock would stand up alone
    plan = [dict(name='nap', box=head_box(D), n=620, apart=.0085, long=lambda P, N: .019 + .015 * smooth(D.to_head(P)[1], .12, .0), wide=.016, flat=True, close=.0045, all=True, coat='_h', keep=lambda P, N: on_head(D)(P, N) * clear(P, N) * scar(P, N)),
        dict(name='cheek', box=head_box(D), n=130, apart=.011, long=.060, wide=.022, cell='short', coat='_h', lift=.24, droop=.35, segs=3, cols=1, all=True, swirl=.3, keep=lambda P, N: clear(P, N) * (lambda q: smooth(q[1], .040, .0) * (q[1] > -.06) * (np.abs(q[0]) > .030) * (q[2] < .030))(D.to_head(P))),
        dict(name='fuzz', box=((-.20, -.36, .36), (.20, .48, .78)), n=900, apart=.0128, long=.046, wide=.024, cell='short', lift=.14, droop=.15, segs=2, cols=1, swirl=.6, keep=lambda P, N: (1 - .5 * D.flank(P, N)) * scar(P, N) * (vessel(P)[0] < .2)),
        dict(name='under', box=((-.19, -.54, .36), (.19, -.02, .80)), n=240, apart=.0205, long=.105, wide=.042, cell='clump', lift=.28, droop=.40, segs=3, cols=1, keep=lambda P, N: clear(P, N) * np.minimum(blade(P, N), 1) * scar(P, N) * horned(P)),
        dict(name='mane', box=((-.18, -.58, .40), (.18, -.06, .82)), n=330, apart=.0170, long=lambda P, N: .120 + .055 * smooth(N[:, 2], -.2, .7), wide=.034, cell='clump', lift=.52, droop=.66, segs=4, cols=1, curl=.3, swirl=.6, uneven=.45, keep=lambda P, N: clear(P, N) * np.minimum(blade(P, N), 1) * smooth(P[:, 1], -.06, -.16) * horned(P)),
        dict(name='mane', box=((-.05, -.60, .66), (.05, .10, .84)), n=150, apart=.0120, long=lambda P, N: .165 - .085 * smooth(P[:, 1], -.12, .10), wide=.032, cell='clump', lift=.52, droop=.75, segs=4, cols=1, curl=.3, swirl=.5, uneven=.30, keep=lambda P, N: clear(P, N) * (N[:, 2] > .55) * horned(P)),
        dict(name='mane', box=((-.09, -.42, .33), (.09, -.10, .50)), n=105, apart=.0150, long=.115, wide=.032, cell='clump', lift=.35, droop=1.1, segs=3, cols=1, uneven=.45, keep=lambda P, N: N[:, 2] < .1),
        dict(name='breech', box=((-.15, .32, .30), (.15, .50, .52)), n=80, apart=.014, long=.064, wide=.024, cell='clump', lift=.36, droop=.8, segs=3, cols=1, keep=lambda P, N: N[:, 1] > .35),
        dict(name='elbow', box=((-.17, -.20, .22), (.17, -.08, .44)), n=60, apart=.011, long=.068, wide=.021, cell='wisp', lift=.45, droop=.7, segs=3, cols=1, keep=lambda P, N: N[:, 1] > .45),
        dict(name='brush', box=((-.06, .41, .16), (.06, .70, .58)), n=150, apart=.0115, long=lambda P, N: .070 + .055 * smooth(P[:, 2], .54, .38) * smooth(P[:, 2], .14, .26), wide=.028, cell='clump', lift=.36, droop=.5, segs=3, cols=1, keep=lambda P, N: P[:, 1] > .45)]
    if not hasattr(D, 'scars'): scarring()
    return fur(D, body, plan), hair_sheet(coat_cells(('080606', '1d1816', '463a31'), ('0e0b09', '30271e', '51443a'), '5f574c', head=('241f1a', '5d5347', '8f8473')))
SOFT = [(('mane', 'breech', 'elbow', 'brush'), 'H', dict(size=.15, least=.05, firm=1.4))]
def rig(): return RIG(D, post=dict(Nape=(9, 0, 0), Skull=(-7, 0, 0), Jaw=(7, 0, 0)))
STAGE = dict(eye=(-3, -1.2, .8), at=(0, -.05, .47), wide=2.4)
SHOTS = [((-3, -2.2, 1.3), (0, -.08, .46), 1.75), ((-4, 0, .5), (0, -.08, .46), 1.80), ((0, -4, .6), (0, 0, .46), 1.2), ((-2.2, -2.2, .9), (0, -.62, .70), .62), ((2.4, 3, 1.6), (0, -.02, .44), 1.75), ((-3, -.9, .5), (0, -.10, .54), .66)]
RINGS = [(D.eye * (s, 1, 1), .026 * D.p.head, (.7 * s, -.7, .15)) for s in (1, -1)]
