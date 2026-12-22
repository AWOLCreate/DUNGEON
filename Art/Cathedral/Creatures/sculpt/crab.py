# The crab of the High Altar, sculpted. Everything here is made of clay (clay.py) at full detail: the concept pictures are
# taken of it, and the model the game shows is cut down from it. Faces -Y, +X is its left, metres.
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
from clay import *
from scipy.interpolate import PchipInterpolator
rng = np.random.default_rng(3)
UP = V((0, 0, 1)); FINE = 1.0      # coarser for a quick look: 2
def st(x): return x * FINE


class Top:
    # The height of whatever has been sculpted so far, to lay grooves, knobs and candles on.
    def __init__(s, clay, step=.03):
        g, o = clay.solve(step); inside = g < 0; k = inside.shape[2] - 1 - np.argmax(inside[:, :, ::-1], axis=2); hit = inside.any(axis=2); i, j = np.indices(k.shape); a = g[i, j, k]; b = g[i, j, np.minimum(k + 1, g.shape[2] - 1)]
        s.z = np.where(hit, o[2] + (k + np.clip(a / (a - b + 1e-9), 0, 1)) * step, np.nan); s.o, s.step = o, step
    def __call__(s, x, y):
        u, v = (x - s.o[0]) / s.step, (y - s.o[1]) / s.step; i, j = int(np.clip(u, 0, s.z.shape[0] - 2)), int(np.clip(v, 0, s.z.shape[1] - 2)); u -= i; v -= j
        q = s.z[i, j] * (1 - u) * (1 - v) + s.z[i + 1, j] * u * (1 - v) + s.z[i, j + 1] * (1 - u) * v + s.z[i + 1, j + 1] * u * v; return V((x, y, float(q)))
    def ok(s, x, y): return not np.isnan(s(x, y).z)


def spline(pts, n): w = PchipInterpolator(np.linspace(0, 1, len(pts)), np.array(pts, float)); return [tuple(w(t)) for t in np.linspace(0, 1, n)]


def hide(v, n, rough=1.0, grain=1.0):
    # What a very old shell is like close to: pebbled, pitted, with growth lines and a few deep scars.
    f1, f2 = cells(v, 13 * grain); g1, _ = cells(v, 31 * grain); big = fbm(v, 1.3, 5); area = smooth(fbm(v + 7, 1.7, 4), -.05, .3); fine = fbm(v, 26, 4, .55)
    knob = smooth(f1, .42, .08) * area; pit = smooth(g1, .30, .10) * (1 - area); s1, s2 = cells(v * np.array([1, 1.6, 1.0], np.float32), 1.5); scar = smooth(s2 - s1, .035, .0) * smooth(fbm(v + 3, 1.1, 3), .12, .3)
    h = big * .020 + knob * .0095 + fine * .0038 - pit * .0065 - scar * .016; return h * rough, dict(knob=knob, scar=scar)


# ---- The body --------------------------------------------------------------------------------------------------------------
def carapace(kind='bell'):
    c = Clay(.16).ball((0, .10, 2.02), (2.18, 1.50, .80)).ball((0, .30, 2.18), (1.55, 1.15, .78))
    c.ball((0, -.55, 2.50), (.72, .58, .34)); [c.ball((s * 1.12, .22, 2.46), (.74, .80, .40)) for s in (-1, 1)]; c.ball((0, .78, 2.60), (.46, .44, .30)); [c.ball((s * 1.62, -.42, 2.26), (.46, .42, .26)) for s in (-1, 1)]
    # The brow: a heavy beam of shell over the eyes, thickest in the middle where the horns stand.
    brow = [(-2.02, -.62, 2.10, .15), (-1.50, -1.16, 2.24, .19), (-.92, -1.46, 2.36, .22), (-.42, -1.56, 2.46, .24), (0, -1.60, 2.50, .27)]; c.chain(spline(brow + [(-x, y, z, r) for x, y, z, r in brow[-2::-1]], 17), .14)
    c.cut().ball((0, .1, 1.05), (2.6, 2.1, .86), k=.10); [c.ball((s * .66, -1.74, 2.12), (.34, .30, .22), k=.10) for s in (-1, 1)]; c.add()
    top = Top(c); line = lambda pts, r, n=22: [(*top(x, y), r) for x, y in spline(pts, n)]
    for s in (-1, 1):
        c.groove(.075).chain(line([(s * 1.78, -.62), (s * 1.10, -.42), (s * .62, -.02), (s * .50, .42), (s * .66, .92), (s * .60, 1.28)], .012), .10)
        c.groove(.050).chain(line([(s * .62, -.02), (s * 1.10, -.02), (s * 1.62, .12), (s * 1.95, .28)], .01), .08); c.groove(.040).chain(line([(0, -.98), (s * .26, -.72), (s * .62, -.98), (s * .95, -1.16)], .01), .07)
        c.groove(-.055).chain(line([(s * 1.95, -.40), (s * 1.62, .16), (s * 1.30, .72), (s * .90, 1.18)], .015), .10)     # a rib over each side
    c.add()
    # Spines round the edge, longest at the shoulder, all leaning forward like a crown laid flat.
    for s in (-1, 1):
        for x, y, z, l, r, d in ((1.18, -1.36, 2.24, .30, .11, (.40, -.90, .16)), (1.56, -1.12, 2.20, .42, .13, (.62, -.78, .16)), (1.90, -.76, 2.14, .58, .15, (.80, -.58, .18)), (2.12, -.30, 2.08, .95, .19, (.93, -.30, .22)), (2.08, .26, 2.06, .46, .14, (.97, .10, .14)), (1.86, .74, 2.06, .36, .12, (.86, .46, .14)), (1.50, 1.12, 2.04, .28, .10, (.62, .74, .14))): c.horn((s * x, y, z), (s * d[0], d[1], d[2]), l, r, (0, -.10, .16), 5, .07)
    top = Top(c)
    # Knobs marching along the ribs and the middle.
    rows = [[(s * 1.86, -.30), (s * 1.62, .16), (s * 1.28, .74), (s * .92, 1.16)] for s in (-1, 1)] + [[(s * .34, -.92), (s * .40, -.55), (s * .30, -.18)] for s in (-1, 1)] + [[(0, -1.1), (0, -.4), (0, .3), (0, 1.1)]] + [[(s * .86, -.90), (s * 1.18, -.55), (s * 1.40, -.62)] for s in (-1, 1)]
    for row in rows:
        for i, (x, y) in enumerate(spline(row, 9 if len(row) > 3 else 6)):
            if kind != 'spines' and (V((x, y)) - V((-.55, .62))).length < 1.0: continue
            r = .085 - .010 * (i % 3); p = top(x, y); c.ball(p + V((0, 0, r * .15)), (r, r, r * 1.05), k=.05)
    for _ in range(170):
        a, q = rng.uniform(0, 2 * pi), sqrt(rng.uniform(.03, .95)); x, y = 2.05 * q * cos(a), 1.40 * q * sin(a) + .08
        if top.ok(x, y): r = rng.uniform(.018, .05); c.ball(top(x, y), r, k=.03)
    return c, top


def underside():
    c = Clay(.14).ball((0, .10, 1.96), (2.02, 1.36, .62)).below((0, 0, 2.0), k=.05); c.ops[-1] = (4, 2, .06, (0, 0, 2.02), (0, 0, 0), (0, 0, 0, 0), (1, 0, 0, 0))
    for i in range(5): c.groove(.05).chain([(x, .95 - .38 * i - .10 * abs(x), 1.36 + .10 * abs(x) ** 1.6, .01) for x in np.linspace(-1.6, 1.6, 15)], .08)
    c.add().ball((0, .45, 1.36), (.42, .72, .12)); [c.groove(.045).chain([(x, .95 - .22 * i, 1.26, .01) for x in np.linspace(-.4, .4, 7)], .05) for i in range(5)]
    return c.mesh('Underside', st(.018), lambda v, n: hide(v, n, .7), 'ShellPale')


def face():
    # Set far back under the brow: two small lit eyes, and plates that close over the mouth like a portcullis.
    c = Clay(.07)
    for s in (-1, 1):
        c.chain([(s * .22, -1.40, 2.18, .13), (s * .25, -1.62, 2.00, .15), (s * .24, -1.70, 1.74, .13), (s * .18, -1.66, 1.48, .08), (s * .12, -1.60, 1.34, .03)]); c.chain([(s * .52, -1.36, 2.12, .13), (s * .60, -1.54, 1.90, .13), (s * .55, -1.58, 1.62, .10), (s * .42, -1.56, 1.42, .04)])
        c.chain([(s * .86, -1.26, 2.08, .14), (s * .92, -1.38, 1.86, .12), (s * .84, -1.42, 1.62, .06)])
        for i in range(5): c.horn((s * .13, -1.76 + .02 * i, 1.92 - .11 * i), (-s * .5, -.7, -.4), .13, .035, (0, 0, -.2), 3, .02)
        c.groove(.04).chain([(s * .30, -1.72, 2.02, .01), (s * .29, -1.82, 1.76, .01), (s * .20, -1.74, 1.48, .01)], .05).add()
    c.mesh('Jaws', st(.009), lambda v, n: hide(v, n, .55, 1.6), 'Shell')
    for s in (-1, 1):
        e = Clay(.05).chain([(s * .52, -1.42, 2.22, .13), (s * .62, -1.62, 2.22, .10), (s * .66, -1.76, 2.20, .125)]).ball((s * .66, -1.76, 2.20), (.15, .15, .15)); e.cut().ball((s * .675, -1.86, 2.20), .125, k=.02); e.mesh('Socket', st(.007), lambda v, n: hide(v, n, .4, 1.8), 'Shell')
        bpy.ops.mesh.primitive_uv_sphere_add(segments=48, ring_count=24, radius=.118, location=(s * .672, -1.83, 2.20)); o = bpy.context.object; o.name = 'Eye'; o.data.shade_smooth(); o.data.materials.append(bpy.data.materials.get('Eye') or bpy.data.materials.new('Eye'))
        # Whips: long, thin, never quite still.
        f = Clay(.02).chain([(*p[:3], .055 * (1 - i / 26) ** .8 + .006) for i, p in enumerate(spline([(s * .34, -1.60, 2.06), (s * .75, -2.30, 2.42), (s * 1.45, -3.0, 2.95), (s * 2.5, -3.35, 3.15), (s * 3.5, -3.2, 2.85)], 26))]); f.mesh('Whip', st(.008), lambda v, n: smooth(np.sin(v[:, 0] * 95), .2, .9) * .004, 'Shell')


def horns(at=(0, -1.58, 2.60), d=(0, -.62, .785), size=1.0):
    # Three horns on the brow, too even and too bright at the points to have grown there.
    at, d = V(at), V(d).normalized(); u = V((1, 0, 0)); w = d.cross(u)
    def H(x, l, r, o=0): p = at + (u * x + d * l + w * o) * size; return (*p, r * size)
    c = Clay(.06).chain([H(0, -.12, .20), H(0, .12, .15), H(0, .42, .115), H(0, .80, .095), H(0, 1.06, .075)])
    for s in (-1, 1): c.chain([H(0, .20, .12), H(s * .22, .20, .115), H(s * .44, .27, .115), H(s * .57, .45, .105), H(s * .60, .72, .088), H(s * .585, .92, .072)])
    for _ in range(46): x = rng.choice((-.58, 0, .58)); l = rng.uniform(.0, .85); c.ball(V(H(x + rng.uniform(-.09, .09), l, 0, rng.uniform(-.10, .10))[:3]), rng.uniform(.02, .055) * size, k=.03)
    c.mesh('HornCrust', st(.008), lambda v, n: hide(v, n, .9, 1.5), 'Crust')
    g = Clay(.02)
    for x, l, e in ((0, 1.0, .64), (-.592, .84, .54), (.592, .84, .54)):
        lean = -np.sign(x) * .10; tip = [H(x, l, .058), H(x + lean * .12, l + e * .35, .050), H(x + lean * .5, l + e * .72, .030), H(x + lean, l + e, .003)]; g.chain(tip); g.chain([H(x + .055 * (1 if x <= 0 else -1), l + e * .42, .022), H(x + .13 * (1 if x <= 0 else -1), l + e * .30, .004)], .02)
        g.ring(V(H(x, l + .02, 0)[:3]), .062 * size, .014 * size, UP.rotation_difference(d))
    g.mesh('HornGold', st(.005), None, 'Gold')


# ---- Limbs ------------------------------------------------------------------------------------------------------------------
def strut(name, a, b, w, h, up, spines=(), waist=.72, cuff=1.0, detail=1.0, mat='Shell', belly=0):
    # One length of leg, like a piece of plate armour: cuffs at both joints, a keel above, a hollow along each side.
    a, b, up = V(a), V(b), V(up); d = b - a; L = d.length; d = d / L; up = (up - d * up.dot(d)).normalized(); x = d.cross(up)
    def A(t, u=0, s=0): return a + d * (t * L) + up * u + x * s
    q = _basis(x, d, up); c = Clay(.08); c.ball(A(.30), (w, L * .30, h), q).ball(A(.52, belly), (w * .9, L * .42, h * .86), q).ball(A(.80), (w * waist, L * .22, h * waist), q)
    c.ring(A(.06), h * .80, h * .20, UP.rotation_difference(d), .05).ring(A(.955), h * .72 * waist * 1.18, h * .20 * cuff, UP.rotation_difference(d), .05); c.cut().ball(A(-.03), (h * .74, h * .55, h * .74), q, .03).ball(A(1.03), (h * .56, h * .45, h * .56), q, .03)
    c.groove(-.05 * h / .28).chain([(*A(t, h * (.98 - .30 * max(0, t - .5) / .5)), .012) for t in np.linspace(.12, .90, 12)], .09 * h / .28)
    for s in (-1, 1): c.groove(.055 * h / .28).chain([(*A(t, h * .22, s * w * .95), .01) for t in np.linspace(.2, .82, 10)], .10 * h / .28); c.groove(.035 * h / .28).chain([(*A(t, -h * .35, s * w * .85), .01) for t in np.linspace(.2, .78, 10)], .07 * h / .28)
    c.add()
    for t, l, lean in spines: c.horn(A(t, h * (.86 - .25 * max(0, t - .5))), up + d * lean, l, l * .26, (d * .25), 5, .06)
    for _ in range(int(40 * L)): t = rng.uniform(.12, .9); an = rng.uniform(0, 2 * pi); c.ball(A(t, sin(an) * h * .88, cos(an) * w * .88), rng.uniform(.012, .034), k=.02)
    return c.mesh(name, st(.0095), lambda v, n: hide(v, n, .75 * detail, 1.25), mat)


def _basis(x, y, z):
    from mathutils import Matrix
    return Matrix((x, y, z)).transposed().to_quaternion()


def toe(name, a, b, r, up):
    a, b, up = V(a), V(b), V(up); d = (b - a); L = d.length; d /= L; up = (up - d * up.dot(d)).normalized(); x = d.cross(up)
    def A(t, u=0, s=0): return a + d * (t * L) + up * (u + sin(pi * t) * .10 * L) + x * s
    c = Clay(.05).chain([(*A(t), r * (1 - t) ** .72 * 1.0 + .006) for t in np.linspace(.04, 1, 14)]).ring(A(.05), r * .84, r * .24, UP.rotation_difference(d), .04)
    for s in (-1, 0, 1): c.groove(.022).chain([(*A(t, r * (1 - t) ** .72 * (.4 if s else 1.0), s * r * (1 - t) ** .72 * .9), .006) for t in np.linspace(.15, .85, 12)], .035)
    c.add()
    for t in (.22, .36, .50): c.horn(A(t, r * (1 - t) ** .72 * .8), up + d * .8, .10, .028, (0, 0, 0), 3, .03)
    return c.mesh(name, st(.0075), lambda v, n: hide(v, n, .4, 1.6), 'Toe')


def bend(root, goal, a, b, pole):
    d = goal - root; r = min(max(d.length, abs(a - b) + 1e-3), (a + b) * .999); d = d.normalized(); x = (a * a - b * b + r * r) / (2 * r); y = sqrt(max(0, a * a - x * x)); side = pole - d * pole.dot(d)
    return root + d * x + side.normalized() * y


HIPS = [(1.42, -.80, 1.80), (1.66, -.24, 1.74), (1.62, .36, 1.74), (1.34, .92, 1.80)]; FEET = [(3.30, -2.15, 0), (4.15, -.66, 0), (4.05, 1.05, 0), (3.10, 2.45, 0)]


def legs(tall=1.0, fat=1.0, lift={}):
    for s, k in ((-1, 'R'), (1, 'L')):
        for i in range(4):
            h, f = V(HIPS[i]), V(FEET[i]); h.x *= s; f.x *= s; f += V(lift.get(f'{i}{k}', (0, 0, 0))); out = V((f.x - h.x, f.y - h.y, 0)).normalized(); la, lb, lc = 1.78 * tall, 1.62 * tall, 1.12 * tall; an = f - (out * .26 + V((0, 0, -1))).normalized() * lc; kn = bend(h, an, la, lb, UP + out * .15); big = (1.0, 1.06, 1.04, .94)[i] * fat
            strut(f'Thigh{i}{k}', h, kn, .165 * big, .300 * big, UP, [(t, .30 - .20 * abs(t - .62), .55) for t in (.26, .40, .54, .68, .82)], .82)
            for p, r in ((h, .24), (kn, .185), (an, .13)): Clay(.04).ball(p, r * big).mesh('Joint', st(.016), lambda v, n: fbm(v, 14, 4) * .010 + np.sin(v @ np.array([31, 17, 43], np.float32)) * .003, 'Flesh')
            strut(f'Shin{i}{k}', kn, an, .135 * big, .215 * big, V((s, 0, .5)), [(t, .17, .5) for t in (.22, .40, .58, .76)], .78)
            toe(f'Toe{i}{k}', an, f, .150 * big, V((s, 0, .35)))


def claw(s, wrist, d, up, size, gape=22, kind='crusher', arm=True, mat='Shell'):
    # A hand. In its own frame y runs along it and z is toward the finger that moves.
    wrist, d, up = V(wrist), V(d).normalized(), V(up); up = (up - d * up.dot(d)).normalized(); x = d.cross(up); q = _basis(x, d, up)
    def C(a, b, c): return wrist + (x * a + d * b + up * c) * size
    def L(pts): return [(*C(*p[:3]), p[3] * size) for p in pts]
    Z = Q((1, 0, 0), radians(gape)); piv = V((0, 1.22, .34))
    def G(pts): return [(*C(*(piv + Z @ (V(p[:3]) - piv))), p[3] * size) for p in pts]
    big = kind == 'crusher'; c = Clay(.13 * size); r = (lambda *v: tuple(k * size for k in v))
    c.ball(C(0, .62, .04), r(.36, .66, .56), q).ball(C(0, .95, -.10), r(.40, .56, .58), q).ball(C(0, .40, .16), r(.30, .42, .46), q).ball(C(0, .16, .02), r(.22, .24, .27), q); c.chain(L([(0, 1.1, -.34, .30), (0, 1.45, -.42, .235), (0, 1.80, -.40, .185), (0, 2.12, -.28, .13), (0, 2.38, -.08, .075), (0, 2.52, .10, .014)]))
    c.ring(C(0, .10, .02), .25 * size, .060 * size, UP.rotation_difference(d), .05); side = lambda u: (1 if u else -1)
    # Ribs on its broad face, a furrow between them, and the row of knobs along each.
    for e in (-1, 1):
        for z0, z1, h in ((.34, .18, .05), (.04, -.12, .06), (-.28, -.42, .05)):
            pts = [(e * (.40 - .16 * abs(t - .45)) * (1 - .10 * abs(z0)), .22 + 1.05 * t, z0 + (z1 - z0) * t, .012) for t in np.linspace(0, 1, 12)]; c.groove(-h * size).chain(L(pts), .10 * size)
        for z0, z1 in ((.19, .03), (-.12, -.27)): c.groove(.05 * size).chain(L([(e * .39, .26 + .98 * t, z0 + (z1 - z0) * t, .01) for t in np.linspace(0, 1, 12)]), .08 * size)
        c.groove(.05 * size).chain(L([(e * .20, 1.20, -.36, .01), (e * .205, 1.5, -.42, .01), (e * .16, 1.85, -.38, .01), (e * .10, 2.15, -.25, .01)]), .06 * size); c.add()
        for z0, z1 in ((.34, .18), (.04, -.12), (-.28, -.42)):
            for t in np.linspace(.08, .95, 9): c.ball(C(e * (.415 - .15 * abs(t - .45)) * (1 - .1 * abs(z0)), .22 + 1.05 * t, z0 + (z1 - z0) * t), rng.uniform(.030, .052) * size, k=.03)
    for t, l in ((.10, .22), (.30, .34), (.52, .40), (.74, .34), (.94, .24)): c.horn(C(0, .22 + 1.0 * t, .52 + .10 * sin(pi * t)), d * -.35 + up, l * size, l * .30 * size, d * -.3, 5, .07 * size)
    for t in (.2, .5, .8): c.horn(C(0, .35 + 1.0 * t, -.56 - .06 * sin(pi * t)), d * .5 - up, .18 * size, .06 * size, (0, 0, 0), 4, .05 * size)
    # Teeth: molars for the crusher, a saw for the cutter.
    bite = [(1.44, .105), (1.66, .125), (1.88, .105), (2.08, .075), (2.25, .05)] if big else [(y, .055) for y in np.linspace(1.36, 2.30, 9)]
    for y, w in bite: c.ball(C(0, y, -.25 + .16 * smooth(np.float32(y), 1.6, 2.4)), r(w * .8, w, w * 1.0), q, .035 * size) if big else c.horn(C(0, y, -.27 + .20 * float(smooth(np.float32(y), 1.6, 2.4))), up + d * -.3, .13 * size, .05 * size, (0, 0, 0), 3, .03)
    def skin(v, n): w = (v - np.array(wrist, np.float32)) @ np.array(d, np.float32) / size; h, p = hide(v, n, .95, 1.0); p['tip'] = smooth(w, 1.98, 2.24); return h * (1 - .7 * p['tip']), p
    c.mesh('Palm', st(.010), skin, mat)
    f = Clay(.10 * size).chain(G([(0, 1.14, .30, .20), (0, 1.32, .46, .225), (0, 1.62, .54, .20), (0, 1.94, .49, .16), (0, 2.22, .34, .11), (0, 2.42, .14, .06), (0, 2.50, -.02, .012)]))
    for e in (-1, 0, 1): f.groove(.045 * size).chain(G([(e * .19, 1.30, .50 + (.17 if e == 0 else 0), .01), (e * .185, 1.62, .56 + (.17 if e == 0 else 0), .01), (e * .15, 1.94, .51 + (.13 if e == 0 else 0), .01), (e * .09, 2.24, .34 + (.10 if e == 0 else 0), .01)]), .055 * size)
    f.add()
    for y, l in ((1.30, .24), (1.52, .26), (1.76, .20)): f.horn(V(G([(0, y, .68, 0)])[0][:3]), (up * 1 - d * .25), l * size, l * .28 * size, (0, 0, 0), 4, .05 * size)
    for y, w in bite: p = V(G([(0, y + .05, .32 - .20 * float(smooth(np.float32(y), 1.5, 2.4)), 0)])[0][:3]); f.ball(p, r(w * .75, w * .95, w * .95), q, .035 * size) if big else f.horn(p, -up - d * .3, .13 * size, .05 * size, (0, 0, 0), 3, .03)
    f.mesh('Finger', st(.010), skin, mat); return C
