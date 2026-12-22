# The concept pictures.   python3 concepts.py A|B|C|M out.png [quality 0..2]
import sys, time; t0 = time.time()
import bpy; bpy.ops.wm.read_factory_settings(use_empty=True)
from relics import *
which, out = sys.argv[1], sys.argv[2]; q = int(sys.argv[3]) if len(sys.argv) > 3 else 0
K.FINE = [2.0, 1.35, 1.0][q]; RES = [(960, 540), (1280, 720), (1600, 900)][q]; SPP = [14, 28, 56][q]
paint.all_(); glows(); paint.cloth()


def arms(R, L, sizes=(1.12, .92)):
    # R, L: wrist, direction, up, gape
    for s, (w, d, u, g), z, kind in ((-1, R, sizes[0], 'crusher'), (1, L, sizes[1], 'cutter')):
        a, w = V((s * 1.18, -1.10, 1.86)), V(w); b = bend(a, w, 1.16, 1.02, V((s * 1.0, .1, .7)))
        strut('Arm', a, b, .23 * z, .34 * z, UP, [(.3, .26, .4), (.55, .30, .4), (.8, .24, .4)], .95); strut('Fore', b, w, .25 * z, .33 * z, UP, [(.35, .24, .3), (.7, .28, .3)], .95)
        for p in (a, b, w): Clay(.04).ball(p, .26 * z).mesh('Joint', st(.02), lambda v, n: fbm(v, 12, 4) * .012, 'Flesh')
        claw(s, w, d, u, z, g, kind)


def turn_(x, q, at, to): r = np.array(q.to_matrix(), np.float32); return ((x - np.array(at, np.float32)) @ r.T + np.array(to, np.float32)).astype(np.float32)


def growth(top, n=50, keep=lambda x, y: True, weeds=26):
    b = Clay(.03)
    for _ in range(n):
        a, r_ = rng.uniform(0, 2 * pi), sqrt(rng.uniform(.05, .92)); x, y = 2.0 * r_ * cos(a), 1.36 * r_ * sin(a) + .08
        if not top.ok(x, y) or not keep(x, y): continue
        for _ in range(rng.integers(2, 6)):
            u, w = x + rng.normal(0, .09), y + rng.normal(0, .09)
            if top.ok(u, w): p, r = top(u, w), rng.uniform(.035, .095); b.limb(p - V((0, 0, r * .3)), p + V((rng.normal(0, .02), rng.normal(0, .02), r * .95)), r, r * .62); b.cut().ball(p + V((0, 0, r * 1.45)), r * .42, k=.01).add()
    b.mesh('Barnacles', st(.010), lambda v, n: np.sin(np.arctan2(v[:, 0] * 37 % 1 - .5, v[:, 1] * 37 % 1 - .5) * 9) * .003 + fbm(v, 16, 4) * .008, 'Barnacle')
    w = Clay(.01)
    for _ in range(weeds):
        t = rng.uniform(0, 2 * pi); x, y = 2.12 * cos(t), 1.42 * sin(t) + .1; l = rng.uniform(.4, 1.3); p = V((x, y, 2.02)); s = rng.uniform(-.2, .2)
        w.chain([(*(p + V((s * k * k + .05 * sin(k * 9 + t), -.05 * k, -l * k))), .030 * (1 - k * .6)) for k in np.linspace(0, 1, 8)])
    w.mesh('Weed', st(.010), lambda v, n: fbm(v, 14, 4) * .010, 'Weed')


def rim(a0, a1, z=2.10, out=1.03):
    # A line along the edge of the shell for cloth to hang from; angles from the crab's left, going round by the back.
    def go(u): a = radians(a0 + (a1 - a0) * u); return V((2.12 * cos(a) * out, 1.46 * sin(a) * out + .1, z + .03 * sin(u * 23))), V((cos(a), sin(a), 0))
    return go


if which == 'A':
    # The Bellback: a king of crabs, all thorns, the cathedral's bell sunk in its back and its altar cloth still snagged on it.
    c, top = carapace('bell'); at, up_ = V((-.38, .52, 2.72)), V((-.24, .34, .91)).normalized()
    for s in (-1, 1):
        for x, y, l, r_ in ((.62, -.62, .62, .13), (1.12, -.38, .92, .17), (1.58, .02, 1.05, .18), (1.62, .56, .85, .16), (1.18, 1.00, .66, .14)):
            if s < 0 and y > .3: continue
            c.horn(top(s * x, y) - V((0, 0, .05)), (s * .42, .18, 1), l, r_, (s * .05, .30, 0), 7, .05)
    for i in range(30): a = 2 * pi * i / 30; e = 1.0 + .10 * sin(i * 2.7); p = at + V((cos(a) * e, sin(a) * e * .95, 0)); p = top(p.x, p.y) if top.ok(p.x, p.y) else p; c.ball(p + V((0, 0, .05)), (.17, .17, .16 + .05 * sin(i * 1.7)), k=.10)
    c.mesh('Shell', st(.012), lambda v, n: hide(v, n), 'Shell'); underside(); face(); horns(); legs(1.06); great_bell(at, up_, 1.18)
    arms(((-2.28, -2.15, 1.55), (.36, -.93, -.06), (0, -.1, 1), 26), ((2.45, -1.85, 1.95), (-.22, -.93, .28), (0, -.3, 1), 30)); growth(top, 44, lambda x, y: (V((x, y)) - V((at.x, at.y))).length > 1.05)
    drape('Frontal', rim(150, 262), lambda u: 1.35 + .5 * sin(u * 3.1), 9, .10, .45, .16, seed=3); drape('Frontal', rim(-40, 40), lambda u: 1.0 + .35 * sin(u * 6), 6, .09, .5, .14, seed=8)
    for x, y, h in ((.62, -.30, .34), (.80, -.12, .22), (.48, -.06, .46), (.95, -.42, .16), (.30, -.36, .20)): candle(top(x, y), h, .062)
    chain_((-2.2, -.30, 2.05), (-1.95, -1.55, 1.95), .55); chain_((2.15, -.30, 2.05), (2.05, -1.35, 2.1), .6); hall('lancets'); ripples(.42); knight((-5.0, -4.6, .1), 215)
    lamp((1, 15.5, 12), 6500, (.30, .85, .95), 7, (0, -1, 2)); lamp((-7, -7, 11), 5200, (1, .84, .66), 1.6, (-.2, -.6, 2.4)); lamp((7.5, -8, 2.6), 1500, (1, .52, .24), 1.6, (0, -1, 1.8)); lamp((-8, -10, 2.2), 520, (.55, .85, 1), 4, (0, -1, 1.5))
    view = dict(eye=(-5.4, -11.6, 1.7), at=(.35, -.2, 2.75), lens=34, haze=((.016, .052, .060), 12, 42, .92), rays=(.5, -.1, .55, .5), expose=1.15)
elif which == 'B':
    # The Walking Chapel: the shell has grown up round a corner of the apse, window, saints and all, and carries it.
    c, top = carapace('plain'); ledge = lambda x, y, r_: c.ball(top(x, y) + V((0, 0, .02)), (r_ * 1.3, r_ * 1.1, .22), k=.16)
    for x in (-1.45, -.75, 0, .75, 1.45): ledge(x, .72 - .16 * abs(x), .42)
    c.mesh('Shell', st(.012), lambda v, n: hide(v, n), 'Shell'); underside(); face(); horns(size=.95); legs(.94, 1.22)
    f = V((0, -1, .10)); rose((0, .80, 4.80), 1.72, face=f, petals=12, broken=.40, thick=.1); s = Clay(.05)
    for x, y, h in ((-1.52, .52, 2.15), (1.52, .52, 1.25), (-.82, .78, 1.1), (.82, .78, 1.0)): [s.limb((x + dx, y + dy, 2.45), (x + dx * .9, y + dy * .9, 2.45 + h), .10, .09) for dx, dy in ((-.09, 0), (.09, 0), (0, -.09), (0, .09))]; [s.ring((x, y, z), .16, .045) for z in (2.75, 2.45 + h - .12, 2.45 + h - .02)]
    s.box((0, .80, 2.86), (1.70, .20, .16), .04); s.box((0, .80, 3.08), (1.55, .15, .07), .03); [s.horn((x, .8, 3.1 + abs(x) * .1), (0, 0, 1), .5, .06, (0, 0, 0), 4, .1) for x in (-1.15, 1.18)]
    s.mesh('Masonry', st(.013), lambda v, n: fbm(v, 2.4, 7, .6) * .045 - smooth(np.abs(((v[:, 2] * 2.6) % 1) - .5), .46, .5) * .022, 'Stone'); lancet((-1.52, .50, 2.5), .52, 2.7, f, r_=.075); lancet((1.50, .50, 2.5), .50, 1.9, f, glazed=False, r_=.075)
    great_bell((1.50, .46, 2.92), (0, 0, 1), .40); chain_((1.50, .46, 3.72), (1.50, .5, 4.35), .0, .09)
    arms(((-2.10, -2.35, 1.35), (.50, -.85, -.10), (0, -.1, 1), 14), ((2.10, -2.25, 1.35), (-.48, -.86, -.08), (0, -.1, 1), 16), (1.22, 1.12)); growth(top, 46, lambda x, y: y < .45)
    drape('Frontal', lambda u: (V((-1.62 + 3.24 * u, .50 - .10 * sin(pi * u), 2.94)), V((0, -1, 0))), lambda u: .55 + .30 * abs(sin(u * 9)), 10, .05, .5, .10, seed=5); drape('Frontal', rim(200, 250), 1.2, 5, .10, .45, .14, seed=4); drape('Frontal', rim(290, 340), 1.1, 5, .10, .5, .14, seed=6)
    for x, y, h in ((-.62, -.10, .40), (-.45, .08, .26), (-.80, .10, .55), (.55, .00, .34), (.72, .16, .50), (.38, .18, .22), (-.25, .22, .30), (.10, .20, .44), (-1.15, -.15, .24), (1.10, -.08, .30)): candle(top(x, y), h, .058, power=4)
    hall('lancets'); ripples(.42); knight((4.9, -4.7, .1), 145)
    lamp((-1, 15.5, 12), 6500, (.30, .85, .95), 7, (0, -1, 2.5)); lamp((0, 2.8, 5.6), 700, (1, .74, .42), 1.4, (0, .8, 4.6)); lamp((7, -7.5, 11), 5600, (1, .84, .66), 1.6, (.2, -.6, 2.4)); lamp((-7.5, -8, 2.6), 1500, (1, .52, .24), 1.6, (0, -1, 1.8)); lamp((8, -10, 2.2), 560, (.55, .85, 1), 4, (0, -1, 1.5))
    view = dict(eye=(5.0, -12.0, 1.7), at=(-.35, 0, 3.15), lens=33, haze=((.016, .052, .060), 12, 42, .92), rays=(.5, -.1, .55, .5), expose=1.15)
elif which == 'C':
    # The Effigy: it bows, claws together, and the back it shows you is a sleeping face with a glory of spines about it.
    P0 = V((0, -.55, 2.78)); tilt = Q((1, 0, 0), radians(74)); body = lambda p: P0 + tilt @ (V(p) - V((0, -.2, 2.1))); first = len(clay.MADE)
    c, top = carapace('spines'); c.op = 0
    FC = V((0, .06, 2.62)); FQ = Q((1, 0, 0), radians(-90)) ; frame = lambda x, y, z: FC + V((x, y, z)) * 2.35; qf = Q((1, 0, 0, 0))
    c.ball((0, .05, 2.30), (1.25, 1.36, .62), k=.25); visage(c, frame, qf, 2.35)
    for i in range(34):
        a = radians(-18 + 216 * i / 33); l = (1.25 if i % 2 == 0 else .78) * (1 + .25 * sin(max(0, a))); p = V((2.10 * cos(a), 1.42 * sin(a) + .10, 2.12)); c.horn(p, (cos(a) * 1.0, sin(a) * 1.05, .10), l, .13 if i % 2 == 0 else .095, (0, 0, .10), 7, .05)
    def masked(v, n):
        h, p = hide(v, n, .8); u = (v - np.array(FC, np.float32)) / 2.35; k = clay.smooth(1 - ((u[:, 0] / .43) ** 2 + ((u[:, 1] + .06) / .60) ** 2), -.02, .22) * clay.smooth(n[:, 2], .0, .4); p['mask'] = k; return h * (1 - k * .78), p
    c.mesh('Shell', st(.011), masked, 'Shell'); underside(); face(); horns((0, -1.55, 2.62), (0, -.30, .95), .80)
    for m in clay.MADE[first:]: m['v'] = turn_(m['v'], tilt, V((0, -.2, 2.1)), P0); m['n'] = turn_(m['n'], tilt, V((0, 0, 0)), V((0, 0, 0))); m['ob'].data.vertices.foreach_set('co', m['v'].ravel())
    for o in [o for o in bpy.data.objects if o.name.startswith('Eye')]: o.location = body(o.location)
    clay.ALL[:] = [(k, o_, kk, tuple(body(a)) if k != 4 else a, tuple(body(b)) if k == 1 else b, r, tuple((Q(qq) @ tilt.inverted())) if k != 1 else qq) for k, o_, kk, a, b, r, qq in clay.ALL]
    hips = [tuple(body(h)) for h in HIPS]; K.HIPS[:] = [(1.45, .15, 2.95), (1.50, .40, 2.45), (1.42, .60, 1.95), (1.15, .75, 1.55)]; K.FEET[:] = [(3.35, -1.55, 0), (4.10, -.10, 0), (3.90, 1.45, 0), (2.85, 2.75, 0)]; legs(1.05)
    # The hands, laid together under the chin.
    for s, z in ((-1, 1.0), (1, 1.0)):
        a, w_ = V((s * 1.05, -.55, 1.15)), V((s * .50, -1.95, .62)); b = bend(a, w_, 1.15, 1.05, V((s, .1, -.1))); strut('Arm', a, b, .23, .33, V((s, 0, .4)), [(.3, .22, .4), (.6, .26, .4)], .95); strut('Fore', b, w_, .25, .32, V((s, 0, .4)), [(.35, .2, .3), (.7, .24, .3)], .95)
        for p in (a, b, w_): Clay(.04).ball(p, .25).mesh('Joint', st(.02), lambda v, n: fbm(v, 12, 4) * .012, 'Flesh')
        claw(s, w_, (-s * .12, -.34, .93), (s * .10, -.94, -.32), .66, 3, 'cutter')
    for s in (-1, 1):
        for k_ in range(5): candle((s * (3.6 + .35 * k_ % 1.3), -1.9 - .5 * (k_ % 3), .42), .30 + .12 * (k_ % 3), .07, power=7)
    drape('Frontal', lambda u: (V((s_ * 0, 0, 0)) if False else body((-1.95 + 3.9 * u, 1.50, 2.05)), V((0, 1, 0))), lambda u: 1.5 + .5 * sin(u * 8), 11, .12, .4, .1, seed=5)
    hall('rose'); ripples(.42); knight((-4.3, -5.4, .1), 200)
    lamp((0, 15.0, 12), 9500, (.34, .85, .95), 6, (0, -1, 2.5)); lamp((-6.5, -7, 10), 5200, (1, .88, .74), 1.3, (0, -.6, 2.9)); lamp((6.5, -7, 1.3), 620, (1, .62, .34), 1.2, (0, -.8, 2.8)); lamp((4, -11, 5.0), 700, (.60, .88, 1), 4, (0, -1, 2.8))
    view = dict(eye=(-2.4, -13.0, 1.7), at=(0, -.2, 3.45), lens=34, haze=((.016, .052, .060), 12, 42, .92), rays=(.52, .12, .60, .5), expose=1.15)
elif which == 'M':
    # The moult: the shell stands open like a pair of doors, lit from inside, and the Bishop is out of it to the waist, his trident free.
    from merman import *; import merman; merman.recipes(); K.HIPS[:] = [(x, y, .78) for x, y, z in HIPS]; K.FEET[:] = [(x * 1.12, y * 1.1, 0) for x, y, z in FEET]; legs(1.0)
    c0, _ = carapace('plain'); base = list(c0.ops)
    for s, a in ((-1, -72), (1, 66)):
        l = Clay(.05); l.ops = list(base); l.cut().ball((0, .10, 1.76), (1.96, 1.30, .80), k=.05).ball((0, .30, 2.06), (1.36, .98, .66), k=.08); l.keep()._add(4, (0, 0, 0), q=UP.rotation_difference(V((-s, 0, 0))), k=.01); l.cut()
        for y in np.linspace(-1.6, 1.6, 15): l.ball((s * rng.uniform(-.06, .05), y, 2.75), (rng.uniform(.05, .20), .10, .6), k=.015)
        l.op = 0
        def lined(v, n): h, p = hide(v, n); e = ((v - np.array((0, .10, 1.76), np.float32)) / np.array((1.96, 1.30, .80), np.float32)); g = ((v - np.array((0, .30, 2.06), np.float32)) / np.array((1.36, .98, .66), np.float32)); k = np.maximum(smooth(1.05 - np.linalg.norm(e, axis=1), -.01, .02), smooth(1.05 - np.linalg.norm(g, axis=1), -.01, .02)); p['mask'] = k; return h * (1 - .7 * k), p
        l.mesh('Lid', st(.013), lined, 'Shell'); m = clay.MADE[-1]; hq, hp = turn(0, a, 0), V((s * 1.98, 0, 1.98)); m['v'] = turn_(m['v'], hq, hp, hp + V((0, 0, -1.02))); m['n'] = turn_(m['n'], hq, V((0, 0, 0)), V((0, 0, 0))); m['ob'].data.vertices.foreach_set('co', m['v'].ravel())
    clay.ALL[:] = [q_ for q_ in clay.ALL if q_ not in [(o[0], o[1], o[2], o[3], o[4], o[5], o[6]) for o in base]]
    u_ = Clay(.10).ball((0, .10, .94), (2.02, 1.36, .62)); u_.keep()._add(4, (0, 0, 1.0), k=.04); u_.cut().ball((0, .10, 1.06), (1.86, 1.22, .56), k=.04).add(); u_.chain([(2.02 * cos(t), .10 + 1.36 * sin(t), 1.0 + .05 * sin(t * 9), .085) for t in np.linspace(0, 2 * pi, 60)], .06); u_.mesh('Bowl', st(.015), lambda v, n: hide(v, n, .8), 'ShellPale')
    first = len(clay.MADE); eyes0 = set(bpy.data.objects); face()
    for m in clay.MADE[first:]: m['v'] = m['v'] + np.array((0, .06, -1.05), np.float32); m['ob'].data.vertices.foreach_set('co', m['v'].ravel())
    for o in set(bpy.data.objects) - eyes0:
        if o.name.startswith('Eye'): bpy.data.objects.remove(o)
    b_ = Clay(.12).chain(spline([(-2.02, -.62, 1.02, .13), (-1.50, -1.16, 1.14, .17), (-.92, -1.46, 1.24, .20), (-.42, -1.50, 1.26, .19), (0, -1.48, 1.18, .14), (.42, -1.50, 1.27, .19), (.92, -1.46, 1.24, .20), (1.50, -1.16, 1.14, .17), (2.02, -.62, 1.02, .13)], 21)); b_.cut(); [b_.ball((x, -1.62, 1.42), (.16, .16, .13), k=.02) for x in (-.22, .04, .26)]; b_.add(); b_.mesh('Brow', st(.012), lambda v, n: hide(v, n), 'Shell')
    arms_z = -1.0
    for s, wr, dr, z, kind in ((-1, (-2.75, -2.25, .62), (.35, -.93, -.05), 1.12, 'crusher'), (1, (2.85, -2.05, .58), (-.25, -.96, -.04), .92, 'cutter')):
        a, w_ = V((s * 1.18, -1.10, .84)), V(wr); b = bend(a, w_, 1.16, 1.02, V((s, .1, .6))); strut('Arm', a, b, .23 * z, .34 * z, UP, [(.3, .26, .4), (.55, .30, .4)], .95); strut('Fore', b, w_, .25 * z, .33 * z, UP, [(.35, .24, .3)], .95); [Clay(.04).ball(p, .26 * z).mesh('Joint', st(.02), lambda v, n: fbm(v, 12, 4) * .012, 'Flesh') for p in (a, b, w_)]; claw(s, w_, dr, (s * .5, 0, 1), z, 30, kind)
    hq, cq = turn(-4, 0, 8), turn(-14, 5, -10); hip = V((.02, .10, 1.72)); chest = hip + V((-.05, .10, .80)); head = chest + cq @ V((0, -.01, .345 * SCALE)); C_ = Frame(chest, cq); SR, SL = C_(-.198, .008, .128), C_(.198, .008, .128)
    ER = SR + V((-.80, .05, .52)).normalized() * .53; WR = ER + V((.10, -.30, .95)).normalized() * .47; EL = SL + V((.72, -.18, -.58)).normalized() * .53; WL = EL + V((.62, -.62, -.42)).normalized() * .47
    H, C, D, hands, face_, fs = figure(dict(hip=(hip, hq), chest=(chest, cq), head=(head, turn(-2, -4, -4)), elbowR=ER, wristR=WR, elbowL=EL, wristL=WL), [tuple(hip), (.02, .22, 1.40), (.10, .40, 1.02), (.45, .62, .80), (.95, .55, .78), (1.30, .15, .86), (1.25, -.35, .90), (.80, -.70, .88), (.2, -.78, .86)])
    vest(H, C, D, hands, face_, fs, (.18, .34, .10), 1.0); td = V((.34, -.10, .93)).normalized(); gp = WR + (WR - ER).normalized() * .115; trident(gp - td * 1.45, td, (1, .2, 0)); hand(WR, (WR - ER), td, (.2, -1, 0)); hand(WL, (WL - EL), (.4, .6, .2), (0, -1, .4), open_=True)
    bpy.ops.mesh.primitive_circle_add(vertices=64, radius=1, fill_type='NGON', location=(0, .1, .90)); o = bpy.context.object; o.scale = (1.72, 1.10, 1); n = paint.S(paint._m('Lit water')); n.out('0a3a36', .06, 0., n.sum((n.noise(5, 5, .6, .8), .05)), 0., '1fd8b8', 1.6); o.data.materials.append(paint._m('Lit water'))
    n = paint.S(paint._m('Drop')); n.out('dff6ff', .05, 0., None, 1., 'a8f0ff', .35)
    for _ in range(170):
        p = V((rng.normal(0, .75), rng.normal(-.1, .5), rng.uniform(1.0, 4.4))); bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1, radius=rng.uniform(.006, .022), location=p); o = bpy.context.object; o.scale = (1, 1, rng.uniform(1.2, 3.6)); o.data.materials.append(paint._m('Drop'))
    hall('rose'); ripples(.42); great_bell((-3.3, 1.6, .62), (-.55, .25, .62), 1.18)
    lamp((0, 15.0, 11), 9000, (.34, .85, .95), 6, (0, -1, 2.5)); lamp((-6.0, -7, 9), 3600, (1, .88, .74), 1.1, (0, -.2, 2.6)); lamp((0, .1, 1.15), 95, (.25, 1, .85), 1.4, (0, .1, 4)); lamp((6.0, -5, 2.6), 520, (1, .60, .32), 1.2, (0, -.2, 2.6)); lamp((3.5, 5, 5.5), 1500, (.45, .92, 1), 1.2, (0, 0, 2.8))
    view = dict(eye=(-2.3, -8.8, 1.25), at=(.10, -.1, 2.85), lens=41, haze=((.016, .052, .060), 10, 42, .92), rays=(.53, .10, .60, .5), expose=1.15)
    if len(sys.argv) > 4: view = dict(eye=(-1.5, -4.6, 2.2), at=(-.05, 0, 2.85), lens=46, haze=((.016, .052, .060), 10, 42, .92), expose=1.25)
print('sculpt', round(time.time() - t0, 1)); clay.shade(); clay.colour(paint.RECIPES); print('painted', round(time.time() - t0, 1), sum(len(m['f']) for m in clay.MADE) // 1000, 'k triangles')
w = bpy.data.worlds.new('W'); sc.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.010, .020, .024, 1)
eye, at_, lens = view.pop('eye'), view.pop('at'), view.pop('lens'); paint.shoot(out, eye, at_, lens, RES, SPP, **view); print('shot', round(time.time() - t0, 1))
