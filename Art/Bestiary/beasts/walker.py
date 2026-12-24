# How things on four legs, eight or ten move: footfalls, weight, turning, being hit, falling. Each creature brings its own blows and habits.
import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'forge'))
from anim import *
class Walker:
    # k: how high it stands (metres); offsets here are shares of it. root, chest, neck, head, jaw, tail: its bones, None where it has none.
    # broken: how it lies while its posture is broken (posture() makes it): dict(pose={control: value}, stir={control: {share of the loop: what is
    # added}}, layer=, length=). Without it there is only the old small sway.
    # walk, run: (footfalls {limb: 0..1}, share of the stride on the ground, lift, how far the foot folds, seconds). front: the limbs it fights with.
    # st: fighting stance; rest: at ease. dead: how it lies. heavy: slow to start and to stop. bob, roll: how much the body shows its steps.
    def __init__(s, R, strikes, speed, k, root, head, walk, run, front=(), chest=None, neck=None, jaw=None, tail=(), rest=None, dead=None, fall=None, heavy=1., bob=1., roll=1., gape=1., look=1., spine=(), gallop=0., loops=(2, 3), droop=1., broken=None):
        s.R, s.S, s.speed, s.k, s.root, s.head, s.chest, s.neck, s.jaw, s.tail, s.walk, s.run, s.front, s.heavy, s.bob, s.roll, s.gape, s.look, s.spine, s.gallop = R, strikes, speed, k, root, head, chest, neck, jaw, tail, walk, run, front, heavy, bob, roll, gape, look, spine, gallop
        s.st = R.stance; s.rest = {**{q: (0, 0, 0) for q in s.st}, **(rest or {})}; s.dead, s.fall, s.C = dead or {}, fall or {}, R.clip; s.legs = list(R.limbs); s.loops = loops; s.droop = droop; s.broken = broken
    def v(s, c, d=(0, 0, 0), base=None): return tuple(np.asarray((base or s.st).get(c, (0, 0, 0)), float)[:3] + np.asarray(d, float))
    def b(s, *a): return s.v('Body', V(*a) * s.k)
    def T(s, n): a, q, r = s.S[n]['time']; return a, q, a + q, a + q + r
    def named(s, d): return {q: x for q, x in d.items() if q is not None}
    def go(s, n, keys, **q): s.C(n, s.T(n)[3], s.named(keys), **q)
    def foot(s, n): l = s.R.limbs[n]; return np.asarray(l.grip, float) if l.grip is not None else s.R.B[l.c[-1]][0]
    def step(s, n, t0, t1, to, back=None, up=.12, t2=None):
        # A foot picked up at t0 and set down at t1, moved by `to`; put back over (back, t2).
        p = V(*s.v(n)); e = p + V(*to); r = {t0: tuple(p), (t0 + t1) / 2: tuple((p + e) / 2 + V(0, 0, up * s.k)), t1: tuple(e)}
        if back: r.update({back: tuple(e), (back + t2) / 2: tuple((p + e) / 2 + V(0, 0, up * s.k * .7)), t2: tuple(p)})
        return r
    def posture(s, side=1, drop=.5, nod=0., lean=12., turn=0., give=.20, keep=.0, slip=.10, sink=(0., 0.), pose=None, stir=None, layer=None, length=1.7):
        # A broken posture: the body goes down by drop (share of k) and leans over to one side (1 its left), where the legs have slipped out from
        # under it: their feet lie farther out (give, share of how far out they stand) and spread fore and aft (slip); those of the other side stay (keep).
        # Twice in a round it tries to get a leg under itself: the body comes up a little, the foot slides away again. pose: what else is told.
        c = {'Body': s.b(*sink, -drop), s.root: s.v(s.root, (nod, turn, lean * side))}; m = np.mean([s.foot(n)[1] for n in s.legs]); st = {'Body': {.0: (0, 0, 0), .26: V(-.02 * side, 0, .16 * drop) * s.k, .40: V(.02 * side, 0, -.02 * drop) * s.k, .66: V(-.01 * side, .01, .10 * drop) * s.k, .78: (0, 0, 0)}, s.root: {.26: (-2, 1.5 * side, -lean * .35 * side), .40: (1, 0, 1.5 * side), .66: (0, -2 * side, -lean * .2 * side), .78: (0, 0, 0)}}
        for i, n in enumerate(s.legs):
            p = s.foot(n) + V(*s.v(n)); p[2] = 0; g = p[0] * side > 0; o = V(p[0], p[1] - m, 0) * V(1, .5, 0); q = p + o * (give if g else keep) + V(0, copysign(slip, p[1] - m) * s.k * (1 if g else .3), 0); c[n] = tuple(q - s.foot(n))
            j = (i * .137) % .1
            if g: st[n] = {.10 + j: (0, 0, 0), .17 + j: tuple(-o * give * .55 + V(0, 0, .07 * s.k)), .24 + j: tuple(-o * give * .75), .40 + j * .5: (0, 0, 0), .62 + j: tuple(-o * give * .30), .76: (0, 0, 0)}
        c.update(pose or {}); [st.setdefault(k, {}).update(x) for k, x in (stir or {}).items()]; return dict(pose=c, stir=st, layer=layer, length=length)
    def common(s):
        C, k, h, N = s.C, s.k, s.heavy, s.named; v, b = s.v, s.b; rs = lambda c, d=(0, 0, 0): v(c, d, s.rest); lk = s.look; g = s.gape; root, chest, neck, head, jaw = s.root, s.chest, s.neck, s.head, s.jaw; f0 = s.front[0] if s.front else s.legs[0]; f1 = s.front[1] if len(s.front) > 1 else s.legs[1]
        def breath(n, a=1.): return lambda u: N({'Body': (0, 0, -.010 * k * a * (1 - cos(2 * pi * n * u))), chest or '': (.9 * a * wave(u, n), 0, 0), neck: (1.3 * a * wave(u, n, .15), 0, 0), jaw: (2.5 * g * a * (1 + wave(u, n, .1)), 0, 0)} if chest else {'Body': (0, 0, -.010 * k * a * (1 - cos(2 * pi * n * u))), neck: (1.3 * a * wave(u, n, .15), 0, 0), jaw: (2.5 * g * a * (1 + wave(u, n, .1)), 0, 0)})
        tails = lambda a, n=1, p=0.: lambda u: {t: (0, a * wave(u, n, p + .12 * i), 0) for i, t in enumerate(s.tail)}
        if 'Idle' not in s.fall: C('Idle', 4., N({head: {0: rs(head), .8: rs(head, (3, 14 * lk, 3)), 1.6: rs(head, (-3, 16 * lk, -2)), 2.4: rs(head, (4, -13 * lk, -3)), 3.2: rs(head, (0, -10 * lk, 2))}, neck: {.7: rs(neck, (2, 7 * lk, 0)), 2.3: rs(neck, (2, -8 * lk, 0))}, 'Body': {1.2: rs('Body', V(.02, 0, -.01) * k), 2.9: rs('Body', V(-.02, .01, -.012) * k)}, root: {1.2: rs(root, (0, 0, -1.2)), 2.9: rs(root, (0, 0, 1.2))}, f0: {1.75: rs(f0), 1.86: rs(f0, V(0, -.03, .07) * k), 1.97: rs(f0, V(0, -.05, 0) * k), 2.05: rs(f0, V(0, -.05, .05) * k), 2.15: rs(f0)}}), layers(breath(s.loops[0]), tails(7)), loop=True, base=s.rest)
        C('Alert', 1., N({'Body': {.15: rs('Body', V(0, .03, .05) * k), .6: rs('Body', V(0, .02, .04) * k)}, chest: {.15: rs(chest, (-7, 0, 0)), .6: rs(chest, (-6, 0, 0))}, neck: {.14: rs(neck, (-14, 0, 0)), .6: rs(neck, (-12, 0, 0))}, head: {.12: rs(head, (6, 10 * lk, 0)), .4: rs(head, (4, -14 * lk, 5)), .72: rs(head, (3, 6 * lk, -3))}, jaw: {.12: (0, 0, 0), .8: (6 * g, 0, 0)}, f0: {.2: rs(f0), .34: rs(f0, V(0, -.02, .16) * k), .74: rs(f0, V(0, -.02, .14) * k)}}), start=s.rest, base=s.rest, end=s.st)
        C('Guard', 1.4, N({'Body': {.4: b(.022, .012, -.022), 1.: b(-.022, .016, -.012)}, root: {.4: v(root, (0, 2, -1.5)), 1.: v(root, (0, -2, 1.5))}, neck: {.4: v(neck, (2, -4, 0)), 1.: v(neck, (-1, 4, 0))}, head: {.4: v(head, (1, -4, 4)), 1.: v(head, (-1, 4, -4))}, jaw: {.3: v(jaw, (8 * g, 0, 0)), .7: v(jaw), 1.1: v(jaw, (7 * g, 0, 0))}}), layers(breath(2, 1.2), tails(10)), loop=True)
        ph = s.walk[0]
        def shuffle(sg):
            def f(u):
                c = {}
                for n in s.legs:
                    x = (u - ph[n]) % 1; q = min(1, x / .42); up = sin(pi * q) if x < .42 else 0; w = -cos(pi * q) if x < .42 else 1 - 2 * (x - .42) / .58; p = s.foot(n); c[n] = rz(radians(9 * sg * w)) @ p - p + V(0, 0, .085 * k * up); c[n + '.turn'] = V(20 * up, 9 * sg * w, 0)
                for q, a in ((root, 4), (chest, 6), (neck, 10), (head, 9)):
                    if q: c[q] = V(0, a * sg * min(1, lk), 0)
                c['Body'] = V(0, 0, -.010 * k * (1 + wave(u, 2))); return {**c, **tails(-6 * sg)(u)}
            return f
        C('TurnLeft', .55 * h, None, shuffle(1), loop=True); C('TurnRight', .55 * h, None, shuffle(-1), loop=True)
        for n, (phase, duty, lift, curl, T), v0, lo in (('Walk', s.walk, s.speed / 2.75, 1.), ('Run', s.run, s.speed / 1.25, 1.6)):
            gt = s.R.gait(phase, v0, T, duty, lift, curl); m = 2 * s.bob * lo; ro = s.roll * lo; G = s.gallop if n == 'Run' else 0
            def body(u, m=m, ro=ro, G=G, r=n == 'Run'):
                c = {'Body': V(.012 * k * ro * wave(u, 1, .1), .02 * k * G * wave(u, 1, .2), .009 * k * m * wave(u, 2, .1) * (1 - min(1, G)) + (.05 + .07 * wave(u, 1, .56)) * k * G), root: V(-(12 * wave(u, 1, .92) + 2) * G, 2.4 * ro * wave(u, 1), 2.4 * ro * wave(u, 1, .2))}
                for i, q in enumerate(s.spine): c[q] = V(12 * G * wave(u, 1, .88), -2.4 * ro * wave(u, 1, .05 + .08 * i), -1.2 * ro * wave(u, 1, .2 + .08 * i))
                if chest: c[chest] = V(12 * G * wave(u, 1, .86), -3 * ro * wave(u, 1, .2), -2.5 * ro * wave(u, 1, .4))
                if neck: c[neck] = V(3 * s.bob * wave(u, 2, .5) * (1 - min(1, G)) - 12 * G * wave(u, 1, .9), 2.5 * ro * wave(u, 1, .22), 0)
                c[head] = V(-3 * s.bob * wave(u, 2, .55) * (1 - min(1, G)) + 5 * G, 1.6 * ro * wave(u, 1, .3), 1.5 * ro * wave(u, 1, .4))
                if jaw: c[jaw] = V((3 + 3 * wave(u, 2) + (6 if r else 0)) * g, 0, 0)
                for i, t in enumerate(s.tail): c[t] = V(8 * G * wave(u, 1, .1 + .1 * i), (6 + 2 * i) * ro * wave(u, 1, .1 + .12 * i), 0)
                return c
            C(n, T, None, layers(gt, body), loop=True, base={q: (0, 0, 0) for q in s.legs})
        C('Start', .31, N({'Body': {.10: b(0, .09, -.10), .22: b(0, -.07, -.02)}, root: {.1: v(root, (-4, 0, 0)), .22: v(root, (5, 0, 0))}, neck: {.1: v(neck, (10, 0, 0))}, head: {.1: v(head, (-6, 0, 0))}, f1: {.1: v(f1), .22: v(f1, V(0, -.12, .16) * k)}, f1 + '.turn': {.2: (30, 0, 0)}}))
        C('Stop', .42, N({'Body': {0: b(0, -.05, .02), .13: b(0, .09, -.10), .28: b(0, -.01, -.02)}, root: {.12: v(root, (-6, 0, 0))}, chest: {.12: v(chest, (5, 0, 0))}, neck: {.12: v(neck, (-8, 0, 0)), .25: v(neck, (8, 0, 0))}, f0: {0: v(f0, V(0, -.16, .05) * k), .1: v(f0, V(0, -.18, 0) * k), .24: v(f0, V(0, -.18, 0) * k), .34: v(f0, V(0, -.06, .05) * k)}, f1: {.1: v(f1, V(0, -.10, 0) * k), .2: v(f1, V(0, -.04, .06) * k), .3: v(f1)}, jaw: {.12: v(jaw, (8 * g, 0, 0))}}))
        C('Flinch', .38, N({'Body': {.07: b(.03, .09, -.03)}, root: {.07: v(root, (-3, 4, 4))}, chest: {.06: v(chest, (-6, 8, 5)), .2: v(chest, (3, 0, 0))}, neck: {.06: v(neck, (-10, 14, 0)), .2: v(neck, (5, 0, 0))}, head: {.06: v(head, (-10, 20 * min(1, lk), 14)), .2: v(head, (6, -5, -5))}, jaw: {.05: v(jaw, (22 * g, 0, 0)), .24: v(jaw)}, f0: {.03: v(f0), .1: v(f0, V(.02, .06, .10) * k), .2: v(f0)}}))
        C('HeavyHit', .67, N({'Body': {.10: b(.06, .20, -.02), .30: b(.05, .26, -.20), .5: b(.02, .10, -.08)}, root: {.1: v(root, (-6, 8, 7)), .3: v(root, (4, 4, 2))}, chest: {.09: v(chest, (-12, 14, 8)), .3: v(chest, (10 * s.droop, 2, 0))}, neck: {.08: v(neck, (-18, 18, 0)), .28: v(neck, (20 * s.droop, 4, 0))}, head: {.08: v(head, (-16, 24 * min(1, lk), 18)), .3: v(head, (12 * s.droop, -8, -8))}, jaw: {.07: v(jaw, (30 * g, 0, 0)), .4: v(jaw, (6 * g, 0, 0))}, f0: s.step(f0, .06, .22, V(.04, .22, 0) * k, .44, .12, .58), f1: s.step(f1, .16, .32, V(-.04, .24, 0) * k, .5, .12, .64)}))
        s.parried = N({'Body': {.09: b(0, .16, .08), .26: b(0, .12, -.04)}, root: {.09: v(root, (-10, 0, 5))}, chest: {.09: v(chest, (-14, -6, -5)), .26: v(chest, (3, 0, 0))}, neck: {.09: v(neck, (-20, -10, 0))}, head: {.09: v(head, (-14, -16 * min(1, lk), -12)), .26: v(head, (8, 0, 0))}, jaw: {.08: v(jaw, (28 * g, 0, 0))}, f0: {.02: v(f0), .1: v(f0, V(.05, .05, .34) * k), .28: v(f0, V(.02, .06, 0) * k)}, f1: {.02: v(f1), .1: v(f1, V(-.05, .03, .30) * k), .25: v(f1, V(-.02, .06, 0) * k)}}); C('Parried', .45, s.parried)
        sn = N({**{q: s.st[q] for q in s.st}, 'Body': b(0, .03, -.13), chest: v(chest, (6, 0, 0)), neck: v(neck, (20 * s.droop, 0, 0)), head: v(head, (18 * s.droop, 0, 0)), jaw: v(jaw, (14 * g, 0, 0))})
        bk = s.broken(s) if callable(s.broken) else s.broken
        if bk:
            sn = {**sn, **N(bk['pose'])}; at = lambda q, d: tuple(np.asarray(sn.get(q, (0,) * len(d)), float) + np.asarray(d, float)); L = bk.get('length', 1.7); own = bk.get('layer'); C('Stunned', L, N({q: {u * L: at(q, d) for u, d in {0.: V(*next(iter(z.values()))) * 0, **z}.items()} for q, z in bk.get('stir', {}).items()}), layers(breath(2, 1.6), tails(5), *([own] if own else [])), loop=True, base=sn)
            # Struck out of its balance it is already on the way down.
            half = {q: tuple(np.asarray(s.st.get(q, V(*x) * 0), float) * .5 + np.asarray(x, float) * .5) for q, x in sn.items() if not (q in s.legs or q.endswith('.turn'))}; C('Parried', .45, s.parried, end={**s.st, **half})
        else: C('Stunned', 1.5, N({'Body': {.5: b(.05, .03, -.15), 1.05: b(-.05, .03, -.14)}, root: {.5: v(root, (0, 0, 3)), 1.05: v(root, (0, 0, -3))}, neck: {.5: tuple(V(*sn.get(neck, (0, 0, 0))) + V(3, 8, 0)), 1.05: tuple(V(*sn.get(neck, (0, 0, 0))) + V(0, -8, 0))}, head: {.45: tuple(V(*sn[head]) + V(3, 9, 12)), 1.: tuple(V(*sn[head]) + V(0, -9, -12))}}), layers(breath(2, 2.), tails(5)), loop=True, base=sn)
        C('Recover', .58, N({head: {.15: (4, 22 * min(1, lk), 16), .26: (0, -20 * min(1, lk), -16), .38: v(head, (-3, 10 * min(1, lk), 7))}, 'Body': {.3: b(0, 0, -.05)}, jaw: {.2: v(jaw, (16 * g, 0, 0)), .4: v(jaw)}, **({n: {.04 + .05 * (i % 4): at(n, (0, 0, 0)), .16 + .05 * (i % 4): tuple((V(*at(n, (0, 0, 0))) + V(*v(n))) / 2 + V(0, 0, .14) * k), .28 + .05 * (i % 4): v(n)} for i, n in enumerate(s.legs)} if bk else {})}), start=sn)
        # Dying: it is thrown back, the front goes first, then the rest; what it lies like is its own.
        dd = {**{q: s.st[q] for q in s.st}, **s.dead}; z = {q: {(.84 if q in ('Body', root) else .94): x, 1.3: x} for q, x in dd.items()}; mid = lambda q, w, d=(0, 0, 0): tuple(V(*s.v(q)) * (1 - w) + V(*dd.get(q, (0, 0, 0)))[:3] * w + V(*d)); z['Body'].update({.12: b(.02, .12, .04), .40: mid('Body', .45, V(0, 0, .06) * k), .62: mid('Body', .85)}); z.setdefault(root, {.84: dd.get(root, (0, 0, 0)), 1.3: dd.get(root, (0, 0, 0))}); z[root].update({.12: v(root, (-8, 0, 4)), .42: mid(root, .22, (6 * s.droop, 0, 0))}); z.setdefault(head, {.94: dd.get(head, (0, 0, 0)), 1.3: dd.get(head, (0, 0, 0))}); z[head].update({.1: v(head, (-18, 16 * min(1, lk), 14)), .42: v(head, (14 * s.droop, 0, 0))})
        if jaw: z.setdefault(jaw, {.94: dd.get(jaw, (14, 0, 0)), 1.3: dd.get(jaw, (14, 0, 0))}); z[jaw].update({.1: v(jaw, (34 * g, 0, 0))})
        for i, n in enumerate(s.legs):
            if n in s.dead: t = .30 + .24 * ((ph[n] * 1.7) % 1); z[n].update({t: v(n), t + .18: mid(n, .6, V(0, 0, .05) * k)}); q = n + '.turn'; z.setdefault(q, {.94: dd.get(q, (0, 0, 0)), 1.3: dd.get(q, (0, 0, 0))}); z[q].update({t: v(q)})
        for q, x in s.fall.items():
            if q != 'Idle': z.setdefault(q, {}).update(x)
        C('Death', 1.3, z, end=dd); C('Dead', .1, None, start=dd, end=dd, swing=0); return s
