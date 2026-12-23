# The Hollow Hound: a wolf that starved in the dark and went on hunting. The hide has dried on to its ribs; on its right the flank has rotted
# through, and what moves it now smoulders far inside, behind the bones. Shoulder .72 m, nose to rump 1.15 m.
from canine import *
from canine import rig as RIG, _pelt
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
COAT = dict(back='2c2826', side='574e45', pale='7b7061', deep='141110', skin='453b38', blush='66544c', meat='2f1914', crust='150c09', bone='85765c', ember='6a35a8')
def build(size=2048, fine=.0030, layout=True):
    body = hide(); g = D.flay(D.rot(D.under(D.drape(body.field(fine))))); one = lambda n, L, mat, thin=False: [Piece(n, *q, mat, b, thin=thin) for b, q in L]; skin = D.hide_stuff(COAT, bald=.42)
    hd = Piece.of('hide', g, skin, 23500, body); hd.bone = D.carrier(hd, body); rb, lg, tg = D.bare_ribs(broken=[(6, .46, .66)]), D.lights(), D.tongue()
    ps = [hd, Piece.of('ribs', rb.field(.0018), lambda m: bone_stuff(m, '75664e', '1f150f'), 3400, rb), Piece.of('lights', lg.field(.0025), lights_stuff('7a3cc0', .40), 1300, lg), Piece('eye', *D.eyes(), eye_stuff(D, '7d7668', '8a4fd0', .7, blind=-1), 'Skull', dense=1.6), Piece.of('tongue', tg.field(.002), tongue_stuff, 420, tg)] + one('tooth', D.teeth(), tooth_stuff) + one('claw', D.claws(), claw_stuff)
    return Beast(NAME, B, ps, size, body, .012, 8) if layout else ps
def pelt():
    body = hide(); top = lambda P, N: np.clip(N[:, 2] * 1.4, 0, 1); patch = lambda a: lambda P, N: smooth(fbm(P * 9, 3, seed=1), .30, -.05) * a
    plan = [dict(name='fuzz', box=((-.14, -.36, .40), (.14, .46, .74)), n=1000, apart=.0105, long=.046, wide=.020, cell='short', lift=.22, droop=.15, segs=2, cols=1, keep=lambda P, N: patch(1.)(P, N) * (1 - .97 * D.flank(P, N))),
        dict(name='fuzz', box=((-.13, .10, .33), (.13, .46, .60)), n=240, apart=.0125, long=.040, wide=.019, cell='short', lift=.20, droop=.2, segs=2, cols=1, keep=patch(.9)),
        dict(name='ruff', box=((-.10, -.47, .44), (.10, -.20, .74)), n=300, apart=.0145, long=.082, wide=.026, cell='clump', lift=.34, droop=.45, segs=3, cols=2, keep=lambda P, N: .4 + .6 * smooth(fbm(P * 10, 3, seed=4), -.35, 0)),
        dict(name='hackle', box=((-.030, -.46, .62), (.030, .02, .80)), n=130, apart=.0100, long=.105, wide=.022, cell='wisp', lift=.75, droop=.50, segs=4, cols=1, keep=top),
        dict(name='fringe', box=((-.05, -.30, .36), (.05, .10, .47)), n=70, apart=.012, long=.070, wide=.020, cell='wisp', lift=.30, droop=1.1, segs=3, cols=1, keep=lambda P, N: N[:, 2] < -.2),
        dict(name='breech', box=((-.12, .30, .34), (.12, .46, .56)), n=90, apart=.012, long=.066, wide=.021, cell='clump', lift=.45, droop=.8, segs=3, cols=1, keep=lambda P, N: N[:, 1] > .35),
        dict(name='elbow', box=((-.12, -.17, .26), (.12, -.08, .42)), n=36, apart=.011, long=.050, wide=.017, cell='wisp', lift=.45, droop=.7, segs=3, cols=1, keep=lambda P, N: N[:, 1] > .5),
        dict(name='brush', box=((-.05, .40, .20), (.05, .70, .62)), n=170, apart=.0095, long=lambda P, N: .060 + .055 * smooth(P[:, 2], .56, .40) * smooth(P[:, 2], .18, .30), wide=.021, cell='clump', lift=.32, droop=.5, segs=3, cols=1, keep=lambda P, N: P[:, 1] > .43)]
    return fur(D, body, plan), hair_sheet(coat_cells(('100e0d', '2f2a27', '5d554c'), ('181412', '4d443b', '857966'), '8f8a80'))
SOFT = [(('ruff', 'fringe', 'breech', 'elbow', 'brush'), 'H', dict(size=.15, least=.05, firm=3.2)), (('hackle',), 'H', dict(size=.15, least=.05, firm=7.))]
def rig(): return RIG(D)
NAME = 'Hound'
STAGE = dict(eye=(-3, -1.2, .8), at=(0, -.02, .45), wide=2.2)
SHOTS = [((-3, -2.2, 1.3), (0, -.05, .42), 1.55), ((-4, 0, .5), (0, -.05, .42), 1.60), ((0, -4, .6), (0, 0, .42), 1.0), ((-2.2, -2.2, .9), (0, -.58, .71), .46), ((2.4, 3, 1.6), (0, -.02, .42), 1.55), ((-3, -.9, .5), (0, -.05, .53), .55)]
RINGS = [(D.eye * (s, 1, 1), .026 * D.p.head, (.7 * s, -.7, .15)) for s in (1, -1)]
