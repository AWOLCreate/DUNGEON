# The Hollow Hound: a wolf that starved in the dark and went on hunting. The hide has dried on to its ribs; on its right the flank has rotted
# through, and what moves it now smoulders far inside, behind the bones. Shoulder .72 m, nose to rump 1.15 m.
from canine import *
from canine import rig as RIG, _pelt
import parts
from rocks import links
B = table([('Rig', (0, 0, 0), None), ('Croup', (0, .30, .598), 'Rig'), ('Spine', (0, .09, .625), 'Croup'), ('Withers', (0, -.12, .640), 'Spine'), ('Nape', (0, -.275, .662), 'Withers'), ('Crest', (0, -.385, .708), 'Nape'), ('Skull', (0, -.480, .745), 'Crest'), ('Muzzle', (0, -.725, .678), 'Skull'), ('Jaw', (0, -.500, .708), 'Skull'), ('Tongue', (0, -.600, .672), 'Jaw'), ('TongueTip', (0, -.655, .665), 'Tongue'),
    ('EarL', (.045, -.474, .802), 'Skull'),
    ('BladeL', (.041, -.105, .692), 'Withers'), ('ShoulderL', (.074, -.288, .500), 'BladeL'), ('ForeL', (.084, -.168, .378), 'ShoulderL'), ('PawL', (.084, -.190, .150), 'ForeL'), ('ToeL', (.086, -.222, .050), 'PawL'),
    ('HaunchL', (.066, .325, .548), 'Croup'), ('CalfL', (.094, .195, .385), 'HaunchL'), ('HockL', (.086, .420, .215), 'CalfL'), ('HeelL', (.088, .385, .064), 'HockL'), ('PadL', (.090, .335, .035), 'HeelL'),
    ('Tail', (0, .408, .584), 'Croup'), ('Tail2', (0, .495, .530), 'Tail'), ('Plume', (0, .560, .440), 'Tail2'), ('Plume2', (0, .605, .345), 'Plume')])
CAGE = ((-.285, .662, .500, .040), (-.24, .668, .430, .060), (-.16, .674, .382, .074), (-.06, .672, .388, .084), (.03, .660, .420, .084), (.10, .650, .462, .074), (.15, .642, .500, .062))
D = Dog(B, pitch=14., g=.92, bone=1.02, paw=1.0, cage=CAGE, loin=(.046, .040), belly=.520, neck=1., temple=.0, jaw=1., face=(-1, .150, .004, .058, .030), wounds=[(-1, .015, .545, .118, .078, -.10)])
h, J = D.h, D.J
_bites = [(-1, .93, -.006, .008), (-1, .56, -.024, .008), (1, .74, .015, .006), (1, .36, -.028, .005)]
def hide(cut=True): return D.hide(_bites, long=.104)
COAT = dict(mask='8a8173', back='726a5e', side='3f3831', pale='2b2622', leg='241f1b', deep='141110', skin='4a3e3a', blush='6b5850', meat='34180f', crust='160c09', bone='7f745f', ember='6a35a8', mud='2e2822')
# The keeper's collar: iron-bound leather, buckled when it was a young dog and never let out. It has worn the neck bare, and a yard of broken chain is still on it.
_NC, _NA = V(0, -.330, .640), unit((0, -.955, .300)); _NX = V(1, 0, 0); _NZ = np.cross(_NA, _NX); _NZ = _NZ * np.sign(_NZ[2])
def _round(P): q = P - _NC; return q @ _NA, np.hypot(q[:, 0], q @ _NZ)          # along the neck from the collar's plane, and out from its middle
def gall(P): a, r = _round(P); n = fbm(P * 30, 3, seed=31); return smooth(np.abs(a - .002) + n * .012, .034, .020) * (r < .14)
D.gall = gall
def collar(body):
    a = np.linspace(0, 2 * pi, 49); t = np.linspace(.03, .16, 60); R = []
    for u in a: d = _NX * sin(u) + _NZ * cos(u); v = body.at(_NC + d * t[:, None]); R.append(t[np.argmax(v > 0)])
    R = np.array(R); R = np.convolve(np.r_[R[-7:-1], R, R[1:7]], np.ones(7) / 7, 'same')[6:-6]; sag = .010 * (1 - np.cos(a)) / 2; p = _NC + (_NX * np.sin(a)[:, None] + _NZ * np.cos(a)[:, None]) * (R + .001)[:, None] - _NA * sag[:, None] * 1.6
    m, c, d, T = parts.strap(body, p, w=.0135, t=.0062, lift=.0025, n=64, closed=True); at = lambda u: (lambda i: (c[i], unit(d[i]), unit(T[i])))(int(round((u % 1) * 63)))
    iron = []; b, n, tt = at(.86); iron.append(parts.buckle(b, n, tt, .0185, .0150, .0030))
    for u in (.06, .14, .22, .30, .40, .60, .70, .78): b, n, tt = at(u); iron.append(parts.stud(b - n * .001, n, .0052, .0040, 7))
    b, n, tt = at(.5); w = np.cross(n, tt); iron.append(swept([(*(b + tt * .011 + n * .001), .0032), (*(b + tt * .010 + n * .010), .0032), (*(b + n * .013), .0032), (*(b - tt * .010 + n * .010), .0032), (*(b - tt * .011 + n * .001), .0032)], 6, w, 11))
    g = b + V(0, -.004, -.026); ring = swept([(*(g + V(.0165 * sin(x), .004 * cos(x), .0165 * cos(x))), .0031) for x in np.linspace(0, 2 * pi, 19)[:-1]], 6, (0, 1, 0), closed=True); top = g + V(0, 0, -.0165)
    ch = links([top + V(0, 0, .006), top + V(.002, .002, -.05), top + V(.004, .003, -.112)], .0140, .0088, .0026, n=12, sides=5, seed=2)
    return m, joined(*iron), joined(ring, ch)
def strap_stuff(m): P = m['P']; n = fbm(P * 60, 4, seed=3); g = fbm(P * 260, 3, seed=5); c = mix(srgb('231a14'), srgb('0f0b09'), np.clip(.4 + n * .9 + (.8 - m['ao']) * .6, 0, 1)); c = mix(c, srgb('57442f'), smooth(m['cv'] + n * .3, .25, .8) * .7); cr = smooth(np.abs(fbm(P * 95, 3, seed=9)), .05, .0); return dict(col=c * (1 - .4 * cr)[:, None], rough=np.clip(.62 + .15 * n, .4, .9), H=.0002 * g - .0004 * cr)
def iron_stuff(m): P = m['P']; n = fbm(P * 70, 4, seed=4); g = fbm(P * 300, 3, seed=6); r = np.clip(.62 + n * .9 + (.8 - m['ao']) * .8 - smooth(m['cv'], .3, .8) * .5, 0, 1); return dict(col=mix(srgb('55524e'), mix(srgb('4a2817'), srgb('20130d'), np.clip(.5 + g, 0, 1)), r), rough=np.clip(.42 + .45 * r, 0, .95), metal=np.clip(1 - r * 1.3, 0, .85), H=.0003 * g * r)
def build(size=2048, fine=.0024, layout=True):
    body = hide(); g = D.flay(D.face(D.rot(D.under(D.drape(body.field(fine)))))); one = lambda n, L, mat, thin=False: [Piece(n, *q, mat, b, thin=thin) for b, q in L]; skin = D.hide_stuff(COAT, bald=.42)
    hd = Piece.of('hide', g, skin, 22500, body); hd.bone = D.carrier(hd, body); rb, lg, tg = D.bare_ribs(broken=[(6, .46, .66)]), D.lights(), D.tongue()
    ps = [hd, Piece.of('ribs', rb.field(.0018), rib_mat(D, '7a6d58', '1f150f'), 3400, rb), Piece.of('lights', lg.field(.0025), lights_stuff('7a3cc0', .40), 1300, lg), Piece('eye', *D.eyes(), eye_stuff(D, '7d7668', '8a4fd0', .9, blind=-1, pupil=.945, burn=.8), 'Skull', dense=1.6), Piece('lid', *D.lids(hd.v), lid_stuff(), 'Skull', dense=1.5), Piece.of('tongue', tg.field(.002), tongue_stuff, 420, tg)] + one('tooth', D.teeth(), tooth_stuff) + one('claw', D.claws(), claw_stuff)
    st, ir, ch = collar(body); st = Piece('collar', *st, strap_stuff, dense=1.2); st.bone = D.carrier(st, body); w = st.bone(st.v); own = lambda P: (lambda i: {k: np.full(1, x[i].mean()) for k, x in w.items() if x[i].mean() > .02})(cKDTree(st.v).query(P, k=8)[1]); fix = lambda v, P: {k: np.full(len(v), x[0], np.float32) for k, x in own(P).items()}; low = st.v[st.v[:, 2].argmin()]; ps += [st, Piece('buckle', *ir, iron_stuff, lambda v: {k: x[cKDTree(st.v).query(v)[1]] for k, x in w.items()}), Piece('chain', *ch, iron_stuff, lambda v: fix(v, low))]
    return Beast(NAME, B, ps, size, body, .012, 8) if layout else ps
def pelt():
    body = hide(); top = lambda P, N: np.clip(N[:, 2] * 1.4, 0, 1); patch = lambda a: lambda P, N: smooth(fbm(P * 9, 3, seed=1), .30, -.05) * a
    off = lambda P, N: 1 - smooth(_round(P)[0], -.020, -.010) * smooth(_round(P)[0], .062, .048) * (_round(P)[1] < .14)          # none under the collar, nor long hair just before it
    both = lambda *f: lambda P, N: np.prod([q(P, N) for q in f], 0)
    plan = [dict(name='nap', box=head_box(D), n=760, apart=.0066, long=lambda P, N: .015 + .013 * smooth(D.to_head(P)[1], .12, .0), wide=.0125, flat=True, all=True, keep=on_head(D)),
        dict(name='cheek', box=head_box(D), n=150, apart=.0085, long=.044, wide=.017, cell='short', lift=.22, droop=.25, segs=3, cols=1, all=True, swirl=.3, keep=lambda P, N: (lambda q: smooth(q[1], .035, .0) * (q[1] > -.06) * (np.abs(q[0]) > .030) * (q[2] < .030))(D.to_head(P))),
        dict(name='fuzz', box=((-.14, -.30, .40), (.14, .46, .74)), n=1050, apart=.0108, long=.044, wide=.019, cell='short', lift=.16, droop=.12, segs=2, cols=1, swirl=.6, keep=both(off, lambda P, N: patch(1.)(P, N) * (1 - .97 * D.flank(P, N)))),
        dict(name='fuzz', box=((-.13, .10, .33), (.13, .46, .60)), n=260, apart=.0125, long=.038, wide=.018, cell='short', lift=.15, droop=.2, segs=2, cols=1, swirl=.6, keep=patch(.9)),
        dict(name='ruff', box=((-.11, -.47, .44), (.11, -.18, .75)), n=330, apart=.0138, long=.080, wide=.027, cell='clump', lift=.34, droop=.40, segs=3, cols=1, swirl=.55, uneven=.4, keep=both(off, lambda P, N: .45 + .55 * smooth(fbm(P * 10, 3, seed=4), -.35, 0))),
        dict(name='hackle', box=((-.034, -.46, .62), (.034, .04, .80)), n=130, apart=.0105, long=.098, wide=.024, cell='clump', lift=.62, droop=.45, segs=4, cols=1, uneven=.45, keep=both(off, top)),
        dict(name='fringe', box=((-.05, -.30, .36), (.05, .10, .47)), n=70, apart=.012, long=.066, wide=.020, cell='wisp', lift=.30, droop=1.1, segs=3, cols=1, keep=lambda P, N: N[:, 2] < -.2),
        dict(name='breech', box=((-.12, .30, .34), (.12, .46, .56)), n=90, apart=.012, long=.066, wide=.022, cell='clump', lift=.40, droop=.8, segs=3, cols=1, keep=lambda P, N: N[:, 1] > .35),
        dict(name='elbow', box=((-.12, -.17, .26), (.12, -.08, .42)), n=36, apart=.011, long=.048, wide=.017, cell='wisp', lift=.45, droop=.7, segs=3, cols=1, keep=lambda P, N: N[:, 1] > .5),
        dict(name='brush', box=((-.05, .40, .20), (.05, .70, .62)), n=170, apart=.0095, long=lambda P, N: .056 + .050 * smooth(P[:, 2], .56, .40) * smooth(P[:, 2], .18, .30), wide=.023, cell='clump', lift=.30, droop=.5, segs=3, cols=1, keep=lambda P, N: P[:, 1] > .43)]
    return fur(D, body, plan), hair_sheet(coat_cells(('1a1714', '645c51', '9f9585'), ('0f0d0c', '3b342d', '6a5f52'), 'b3aa9b'))
SOFT = [(('ruff', 'fringe', 'breech', 'elbow', 'brush'), 'H', dict(size=.15, least=.05, firm=3.2)), (('hackle',), 'H', dict(size=.15, least=.05, firm=7.)), (('chain',), 'K', {})]
def rig(): return RIG(D)
NAME = 'Hound'
STAGE = dict(eye=(-3, -1.2, .8), at=(0, -.02, .45), wide=2.2)
SHOTS = [((-3, -2.2, 1.3), (0, -.05, .42), 1.55), ((-4, 0, .5), (0, -.05, .42), 1.60), ((0, -4, .6), (0, 0, .42), 1.0), ((-2.2, -2.2, .9), (0, -.58, .71), .46), ((2.4, 3, 1.6), (0, -.02, .42), 1.55), ((-3, -.9, .5), (0, -.05, .53), .55)]
RINGS = [(D.eye * (s, 1, 1), .026 * D.p.head, (.7 * s, -.7, .15)) for s in (1, -1)]
