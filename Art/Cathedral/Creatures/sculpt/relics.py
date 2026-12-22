# What the crab carries and what stands about it: cloth, candles, chains, the bell, a rose window, a ruined apse, the hall.
from crab import *
import crab as K, clay, paint, importlib
sc = bpy.context.scene


def mat(ob, name): ob.data.materials.clear(); ob.data.materials.append(bpy.data.materials.get(name) or bpy.data.materials.new(name)); return ob


def candle(p, h=.3, r=.06, lit=True, power=5, melt=True):
    p = V(p); c = Clay(.03).limb(p - V((0, 0, .05)), p + V((0, 0, h)), r * 1.08, r); c.cut().ball(p + V((0, 0, h + r * .9)), r * .62, k=.015).add()
    if melt:
        for _ in range(7): a = rng.uniform(0, 2 * pi); d = V((cos(a), sin(a), 0)) * r * .96; z = h * rng.uniform(.0, .65); c.chain([(*(p + d + V((0, 0, h * .98))), r * .20), (*(p + d * 1.06 + V((0, 0, (h + z) / 2))), r * .16), (*(p + d * 1.12 + V((0, 0, z))), r * .26)], .02)
        c.ball(p, (r * 2.1, r * 1.9, r * .5), k=.05)
    c.mesh('Candle', st(.010), lambda v, n: fbm(v, 9, 4) * .006, 'Wax')
    if lit:
        q = p + V((0, 0, h + r * 1.5)); f = Clay(.02).chain([(*q, r * .34), (*(q + V((0, 0, r * .9))), r * .42), (*(q + V((r * .08, 0, r * 2.4))), r * .20), (*(q + V((r * .02, 0, r * 3.7))), .002)]); ALL_ = list(clay.ALL); o = f.mesh('Flame', st(.007), None, 'Flame'); clay.MADE.pop(); clay.ALL[:] = ALL_
        if power: d = bpy.data.lights.new('Candle light', 'POINT'); d.energy = power; d.color = (1, .55, .22); d.shadow_soft_size = .05; l = bpy.data.objects.new('Candle light', d); sc.collection.objects.link(l); l.location = q + V((0, 0, r * 2))


def drape(name, line, drop, folds=7, depth=.10, torn=.35, out=.25, sway=(0, 0, 0), seed=0, mat_='Vestment', nu=150, nv=90, hem=True):
    # Cloth hung from a line: line(u) gives the point it hangs from and the way it hangs away from the body.
    r = np.random.default_rng(seed); ph = r.uniform(0, 6.28, 6); verts = []; uv = []; edge = []; pts = [line(i / nu) for i in range(nu + 1)]; run = np.cumsum([0] + [(V(pts[i + 1][0]) - V(pts[i][0])).length for i in range(nu)]); W = run[-1]
    L = lambda u: drop(u) if callable(drop) else drop
    for j in range(nv + 1):
        t = j / nv
        for i in range(nu + 1):
            u = i / nu; p, o = V(pts[i][0]), V(pts[i][1]).normalized(); ln = L(u); amp = depth * (t ** .7) * (1 + .3 * sin(5 * u + ph[0])); w = amp * (sin(2 * pi * folds * u + ph[1] + .9 * sin(2.2 * t + ph[2])) + .35 * sin(2 * pi * folds * 2.3 * u + ph[3]))
            q = p + V((0, 0, -ln * t)) + o * (out * sin(min(1, t * 1.6) * pi / 2) + w) + V(sway) * t * t; verts.append(tuple(q)); uv.append((run[i], ln * t)); edge.append(min(run[i], W - run[i], ln * (1 - t)))
    va = np.array(verts, np.float32); wear = clay.fbm(va + seed * 3.1, 1.6, 6, .62) + .5 * clay.fbm(va * np.array([3.2, 3.2, .8], np.float32) + 9, 1.7, 4, .6); faces = []
    for j in range(nv):
        for i in range(nu):
            a = j * (nu + 1) + i; t = (j + .5) / nv; hole = wear[a] > .30 + .35 * (1 - t); rag = t > 1 - torn * (.5 + 1.1 * (wear[a] + .35))
            if not hole and not rag: faces.append((a, a + 1, a + nu + 2, a + nu + 1))
    me = bpy.data.meshes.new(name); me.from_pydata(verts, [], faces); l = me.uv_layers.new(name='UVMap'); vi = np.empty(len(me.loops), np.int32); me.loops.foreach_get('vertex_index', vi); l.data.foreach_set('uv', np.array(uv, np.float32)[vi].ravel()); a = me.attributes.new('hem', 'FLOAT', 'POINT'); a.data.foreach_set('value', np.array(edge, np.float32)); me.shade_smooth()
    o = bpy.data.objects.new(name, me); sc.collection.objects.link(o); m = o.modifiers.new('Thick', 'SOLIDIFY'); m.thickness = .018; mat(o, mat_); return o


def chain_(a, b, sag=.3, link=.075, mat_='Iron'):
    a, b = V(a), V(b); n = max(3, int(((b - a).length + sag) / (link * 1.35))); c = Clay(0); pts = [a.lerp(b, i / n) + V((0, 0, -4 * sag * (i / n) * (1 - i / n))) for i in range(n + 1)]
    for i in range(n):
        p, q = pts[i], pts[i + 1]; d = (q - p).normalized(); s = d.cross(V((0, 0, 1)) if abs(d.z) < .9 else V((1, 0, 0))).normalized(); s = Q(d, radians(90 * (i % 2))) @ s; m = (p + q) / 2; r = link * .17
        ends = [m + d * link * .55 + s * link * .30, m + d * link * .55 - s * link * .30, m - d * link * .55 - s * link * .30, m - d * link * .55 + s * link * .30]
        for x, y in zip(ends, ends[1:] + ends[:1]): c.limb(x, y, r, r, 0)
    return c.mesh('Chain', st(.009), None, mat_)


def great_bell(at, up, size, sway=0):
    # The bell in its full casting (bell.py), rounded at the edges, with its own metal.
    import types
    sys.modules.setdefault('anatomy', _Anatomy()); import bell; importlib.reload(bell); A = sys.modules['anatomy']; A.parts.clear(); bell.parts = A.parts; turn = UP.rotation_difference(V(up)); bell.cast(at, turn, size, n=72); obs = list(A.parts); A.parts.clear()
    for o in bpy.context.selected_objects: o.select_set(False)
    for o in obs: o.select_set(True)
    bpy.context.view_layer.objects.active = obs[0]; bpy.ops.object.join(); o = bpy.context.object; o.name = 'Great bell'; o.data.set_sharp_from_angle(angle=radians(40)); mat(o, 'BellMetal'); clay.ALL.append((1, 0, 0, tuple(at), tuple(V(at) + V(up) * 1.5 * size), (.85 * size, .6 * size, 0, 0), (1, 0, 0, 0))); return o


class _Anatomy:
    # bell.py builds with anatomy's words; here they make plain meshes.
    def __init__(s):
        import types
        src = open(os.path.join(os.path.dirname(K.__file__), '..', 'anatomy.py')).read(); src = src.replace("bpy.ops.wm.read_factory_settings(use_empty=True)\n", ""); src = src.split("# ---- Skeleton")[0].replace("os.path.dirname(os.path.abspath(__file__))", repr(os.path.abspath(os.path.join(os.path.dirname(K.__file__), '..')))); g = {}; exec(compile(src, 'anatomy', 'exec'), g); s.__dict__.update({k: v for k, v in g.items() if not k.startswith('__')}); s.__all__ = [k for k in g if not k.startswith('_')]


def rose(at, R, up=(0, 0, 1), face=(0, -1, 0), petals=12, stone='Stone', broken=.0, glow=2.2, cols=('GlassTeal', 'GlassAmber', 'GlassBlue', 'GlassRed'), thick=.10, seed=2):
    # A rose window: two rings of petals round an eye, in stone, with glass between.
    at, f = V(at), V(face).normalized(); u = V(up); u = (u - f * u.dot(f)).normalized(); s = u.cross(f); r = np.random.default_rng(seed); c = Clay(.05 * R / 2)
    def W(a, q, o=0): return at + (s * cos(a) + u * sin(a)) * q * R + f * o
    def gone(a, q): return broken and q > .35 and (cos(a - radians(38)) > 1 - broken * 1.1) and q > .55 - .25 * cos(a * 5)
    def arc(q, w, n=96):
        for i in range(n):
            a, b = 2 * pi * i / n, 2 * pi * (i + 1) / n
            if not gone((a + b) / 2, q): c.limb(W(a, q), W(b, q), w * R, w * R)
    arc(1.0, .058); arc(.93, .022); arc(.60, .026); arc(.24, .030)
    for i in range(petals):
        a = 2 * pi * i / petals; h = pi / petals
        if not gone(a, .8): c.limb(W(a, .24), W(a, .62), .022 * R, .020 * R); c.limb(W(a + h, .60), W(a + h, .95), .022 * R, .022 * R); [c.limb(W(a - h + 2 * h * j / 10, .84 + .09 * sin(pi * j / 10)), W(a - h + 2 * h * (j + 1) / 10, .84 + .09 * sin(pi * (j + 1) / 10)), .017 * R, .017 * R) for j in range(10)]; c.ring(W(a, .505), .052 * R, .013 * R, UP.rotation_difference(f)); c.ring(W(a, .745), .070 * R, .015 * R, UP.rotation_difference(f))
    c.ring(W(0, 0), .13 * R, .018 * R, UP.rotation_difference(f)); [c.limb(W(2 * pi * k / 6, .03), W(2 * pi * k / 6, .22), .014 * R, .014 * R) for k in range(6)]
    c.mesh('Rose tracery', st(max(.012, R * .009)), lambda v, n: fbm(v, 3, 6) * .012, stone)
    for ring_, (q0, q1, off) in enumerate(((.26, .59, 0), (.62, .92, .5), (.03, .22, 0))):
        n = petals if ring_ < 2 else 6
        for i in range(n):
            a0, a1 = 2 * pi * (i + off) / n, 2 * pi * (i + 1 + off) / n; mid = (a0 + a1) / 2
            for k, (qa, qb) in enumerate(((q0, (q0 + q1) / 2), ((q0 + q1) / 2, q1))):
                for h in range(2):
                    b0, b1 = a0 + (a1 - a0) * h / 2, a0 + (a1 - a0) * (h + 1) / 2
                    if gone(mid, (qa + qb) / 2) or (broken and r.random() < .16): continue
                    g = .006; vs = [W(b0 + g, qa + g), W(b1 - g, qa + g), W(b1 - g, qb - g), W((b0 + b1) / 2, qb - g * .3), W(b0 + g, qb - g)]; me = bpy.data.meshes.new('Pane'); me.from_pydata([tuple(p) for p in vs], [], [(0, 1, 2, 3, 4)]); o = bpy.data.objects.new('Pane', me); sc.collection.objects.link(o); mat(o, cols[(i * (1 + k) + ring_ + h * (ring_ == 1)) % len(cols)])


def lancet(at, w, h, face=(0, -1, 0), stone='Stone', glazed=True, r_=.07, seed=0, frame=1.0, broken=.06):
    # A pointed window, h to its point and w to either side: moulded stone, and a saint in small leaded quarries.
    at, f = V(at), V(face).normalized(); s = UP.cross(f).normalized(); r = np.random.default_rng(seed + 5); W = lambda x, z, o=0: at + s * x + V((0, 0, z)) + f * (o + 0)
    sp = h - 1.732 * w; side = [(-w, z) for z in np.linspace(0, sp, 7)] + [(w - 2 * w * cos(t), sp + 2 * w * sin(t)) for t in np.linspace(.10, pi / 3, 10)]; c = Clay(.04)
    for e in (1, -1):
        for k, (o, q) in enumerate(((0, 1.0), (.10, .55), (-.10, .55))): line = [W(e * x * (1 + .10 * k), z + .02 * k, o) for x, z in side]; [c.limb(u, v, r_ * q * frame, r_ * q * frame) for u, v in zip(line, line[1:])]
    c.ball(W(0, h + r_ * .4), r_ * 1.7)
    if not glazed: c.mesh('Arch', st(.016), lambda v, n: fbm(v, 4, 6) * .014, stone); return
    c.limb(W(0, 0), W(0, sp + w * .2), r_ * .42, r_ * .42); c.ring(W(0, sp + w * .82), w * .40, r_ * .36, UP.rotation_difference(f)); [c.limb(W(e * w * .5 - e * w * .5 * cos(t), sp - w * .3 + w * .62 * sin(t)), W(e * w * .5 - e * w * .5 * cos(t + .3), sp - w * .3 + w * .62 * sin(t + .3)), r_ * .34, r_ * .34) for e in (-1, 1) for t in np.linspace(0, pi - .3, 8)]
    c.mesh('Tracery', st(.016), lambda v, n: fbm(v, 4, 6) * .012, stone); d = w / 5.0; groups = {}
    for i in range(-7, 8):
        for j in range(int(h / (d * .75)) + 2):
            x, z = (i + .5 * (j % 2)) * d, j * d * .75
            if abs(x) > w * .95 or z < d * .3 or (z > sp and ((abs(x) + w) ** 2 + (z - sp) ** 2) > (2 * w * .965) ** 2) or r.random() < broken: continue
            u = z / h; robe = .16 < u < .66 and abs(x) < w * (.62 - .42 * (u - .16) / .5); head = (x / (w * .20)) ** 2 + ((z - h * .705) / (w * .26)) ** 2 < 1; halo = (x / (w * .46)) ** 2 + ((z - h * .715) / (w * .50)) ** 2 < 1; edge = abs(x) > w * .80 or u < .06
            col = 'GlassAmber' if halo and not head else 'GlassPale' if head else ('GlassRed' if robe and abs(x) < w * .16 else 'GlassAmber' if robe and r.random() < .35 else 'GlassRed' if robe else ('GlassAmber' if edge and (j % 4 == 0) else 'GlassTeal' if (i + j) % 3 else 'GlassBlue')); groups.setdefault(col, []).append((x, z))
    for col, at_ in groups.items():
        vs, fs = [], []
        for x, z in at_: k = len(vs); g = .90; vs += [tuple(W(x + dx * d * .5 * g, z + dz * d * .75 * g)) for dx, dz in ((0, -1), (1, 0), (0, 1), (-1, 0))]; fs.append((k, k + 1, k + 2, k + 3))
        me = bpy.data.meshes.new('Quarries'); me.from_pydata(vs, [], fs); o = bpy.data.objects.new('Quarries', me); sc.collection.objects.link(o); mat(o, col)


def visage(c, C, q, s, shut=True):
    # A long, stern, sleeping face in relief. C(x,y,z): x across, y up, z out, one unit from chin to hair; q turns that frame.
    def L(pts): return [(*C(*p[:3]), p[3] * s) for p in pts]
    R = lambda *v: tuple(k * s for k in v)
    c.op = 0; c.ball(C(0, -.02, -.26), R(.40, .56, .38), q, .16 * s)
    for e in (-1, 1):
        c.chain(L([(e * .34, .10, -.02, .055), (e * .20, .165, .085, .068), (e * .06, .115, .125, .050), (e * .025, .06, .135, .035)]), .055 * s); c.ball(C(e * .255, -.10, .055), R(.115, .062, .095), q, .06 * s); c.chain(L([(e * .36, -.08, -.18, .09), (e * .30, -.34, -.06, .085), (e * .13, -.50, .02, .080)]), .09 * s)
        c.cut().ball(C(e * .175, .035, .145), R(.115, .062, .085), q, .05 * s).ball(C(e * .275, -.285, .13), R(.085, .135, .085), q, .11 * s).add()
        c.ball(C(e * .175, .028, .055), R(.092, .050, .062), q, .018 * s)
        c.groove(.020 * s).chain(L([(e * .085, .020, .112, .004), (e * .13, -.008, .122, .004), (e * .18, -.014, .120, .004), (e * .235, -.002, .105, .004), (e * .262, .020, .085, .004)]), .020 * s)
        c.groove(.016 * s).chain(L([(e * .09, .078, .125, .004), (e * .17, .098, .118, .004), (e * .26, .072, .085, .004)]), .022 * s); c.groove(.026 * s).chain(L([(e * .075, -.150, .165, .004), (e * .125, -.25, .145, .004), (e * .150, -.36, .10, .004)]), .045 * s); c.groove(.014 * s).chain(L([(e * .10, -.055, .13, .004), (e * .17, -.085, .13, .004), (e * .25, -.055, .10, .004)]), .030 * s).add()
        c.ball(C(e * .058, -.188, .165), R(.040, .036, .045), q, .025 * s); c.cut().ball(C(e * .032, -.222, .185), R(.017, .013, .030), q, .012 * s).add()
    c.chain(L([(0, .12, .120, .034), (0, .02, .160, .036), (0, -.09, .200, .042), (0, -.175, .232, .052)]), .045 * s); c.ball(C(0, -.29, .115), R(.12, .05, .06), q, .06 * s)
    c.chain(L([(-.125, -.352, .102, .012), (-.06, -.326, .142, .022), (0, -.336, .152, .020), (.06, -.326, .142, .022), (.125, -.352, .102, .012)]), .025 * s); c.chain(L([(-.095, -.372, .108, .014), (0, -.388, .144, .032), (.095, -.372, .108, .014)]), .03 * s); c.ball(C(0, -.495, .095), R(.10, .062, .075), q, .07 * s)
    c.groove(.024 * s).chain(L([(-.135, -.366, .10, .003), (-.05, -.352, .15, .003), (0, -.357, .16, .003), (.05, -.352, .15, .003), (.135, -.366, .10, .003)]), .016 * s); [c.groove(.012 * s).chain(L([(-.17, .24 + .07 * k, .09 - .02 * k, .003), (0, .255 + .07 * k, .115 - .02 * k, .003), (.17, .24 + .07 * k, .09 - .02 * k, .003)]), .03 * s) for k in range(2)]; c.add(); return c


def knight(at, look=0, h=1.8):
    # Somebody your size: a hooded traveller with a drawn sword, only ever a dark shape.
    at = V(at); q = Q((0, 0, 1), radians(look)); k = h / 1.8; P = lambda x, y, z: at + q @ (V((x, y, z)) * k); c = Clay(.05 * k)
    for s in (-1, 1): c.limb(P(s * .10, 0, .92), P(s * .16, -.10 * s, .48), .095 * k, .07 * k).limb(P(s * .16, -.10 * s, .48), P(s * .18, .02 - .16 * s, .06), .068 * k, .05 * k).ball(P(s * .18, -.07 - .16 * s, .04), (.05 * k, .12 * k, .045 * k))
    c.limb(P(0, 0, .95), P(0, .02, 1.36), .15 * k, .19 * k).limb(P(-.19, .02, 1.42), P(-.30, -.06, 1.14), .075 * k, .055 * k).limb(P(-.30, -.06, 1.14), P(-.34, -.28, 1.06), .055 * k, .045 * k).limb(P(.19, .02, 1.42), P(.27, .04, 1.12), .075 * k, .055 * k).limb(P(.27, .04, 1.12), P(.26, -.12, .92), .055 * k, .045 * k)
    c.ball(P(0, -.01, 1.64), (.115 * k, .135 * k, .15 * k)).ball(P(0, .04, 1.56), (.15 * k, .14 * k, .12 * k))
    c.ball(P(0, .20, .98), (.30 * k, .13 * k, .62 * k), q @ Q((1, 0, 0), .16), .14 * k).ball(P(0, .27, .52), (.36 * k, .15 * k, .42 * k), q @ Q((1, 0, 0), .10), .12 * k); [c.groove(.035 * k).chain([(*P(x * (1 + t * .9), .30 + .16 * t, 1.36 - 1.2 * t), .004) for t in np.linspace(0, 1, 9)], .05 * k) for x in (-.16, -.09, -.02, .06, .13, .19)]; c.cut().box(P(0, .3, -.12), (.6 * k, .4 * k, .22 * k), .02, None, .03).add()
    c.mesh('Traveller', st(.014), lambda v, n: fbm(v, 7, 5) * .012, 'Iron'); b = Clay(.004); b.limb(P(-.34, -.28, 1.06), P(-.30, -.95, 1.62), .022 * k, .008 * k).limb(P(-.44, -.37, 1.10), P(-.24, -.35, 1.17), .014 * k, .014 * k); b.mesh('Sword', st(.008), None, 'Iron')


def pier(x, y, h=17, r=.85):
    c = Clay(.05).limb((x, y, -1), (x, y, h), r * .66, r * .60); [c.limb((x + cos(a) * r * .66, y + sin(a) * r * .66, -1), (x + cos(a) * r * .62, y + sin(a) * r * .62, h), r * .20, r * .18) for a in np.arange(8) * pi / 4 + pi / 8]
    for z, w in ((.7, 1.45), (1.0, 1.25), (1.35, 1.12), (h - 2.2, 1.05), (h - 1.7, 1.2), (h - 1.3, 1.35)): c.ring((x, y, z), r * .62 * w, .10)
    return c.mesh('Pier', st(.045), lambda v, n: fbm(v, 1.4, 6) * .04 - smooth(np.abs(((v[:, 2] * 1.05) % 1) - .5), .47, .5) * .03, 'Stone')


def ripples(level=.5, size=90, seed=1, calm=1.0, tint='020807'):
    # Black water: a plane with moving-looking normals, clear enough to lose the feet in.
    bpy.ops.mesh.primitive_plane_add(size=size, location=(0, 10, level)); o = bpy.context.object; o.name = 'Water'; n = paint.S(paint._m('Water')); a = n.noise(1.1, 5, .55, .8, n.move(scale=(1, 1.9, 1))); b = n.noise(4.5, 4, .6, .5, n.move(scale=(1, 1.6, 1))); n.out(tint, .045, 0., n.sum((a, .045 / calm), (b, .010 / calm)), 0.); o.data.materials.append(paint._m('Water')); return o


def lamp(at, power, col, size, to, name='Lamp', kind='AREA', spot=None):
    d = bpy.data.lights.new(name, kind); d.energy = power; d.color = col
    if kind == 'AREA': d.size = size
    else: d.shadow_soft_size = size
    if spot: d.spot_size = radians(spot); d.spot_blend = .6
    o = bpy.data.objects.new(name, d); sc.collection.objects.link(o); o.location = at; o.rotation_euler = (V(to) - V(at)).to_track_quat('-Z', 'Y').to_euler(); return o


def glows():
    for n, c, p in (('GlassTeal', '1fae9f', 1.0), ('GlassBlue', '1a4fc0', 1.3), ('GlassAmber', 'ff9a2a', 1.5), ('GlassRed', 'c9241c', 1.1), ('GlassPale', 'ffe9c0', 1.5)): paint.glass(n, c, p)
    n = paint.S(paint._m('BellMetal')); streak = n.noise(1, 6, .62, .4, n.move(scale=(2.4, 2.4, .4))); cloud = n.noise(1.4, 6, .66, .5); rub = n.edge(.022); f = n.do('ADD', n.do('MULTIPLY', streak, .55), n.do('MULTIPLY', cloud, .62)); v = n.do('SUBTRACT', n.step(f, .50, .62), n.do('MULTIPLY', rub, .8), clamp=True)
    c = n.mix(v, n.mix(n.do('MULTIPLY', rub, .85), n.ramp(n.noise(5, 5), (.3, '2a180a'), (.7, '84571f')), 'eeb960'), n.ramp(n.noise(4.5, 6, .7), (.33, '0f2f2b'), (.52, '2f6f63'), (.70, '86bda9'))); c = n.mix(n.do('MULTIPLY', n.do('SUBTRACT', 1, n.shade(.16, 6)), .9), c, '040808'); n.out(c, n.do('ADD', .28, n.do('MULTIPLY', v, .45)), n.do('SUBTRACT', 1, n.do('MULTIPLY', v, .85)), n.sum((n.do('MULTIPLY', v, n.noise(26, 5, .7)), .012)))


def hall(window='rose', back=17, wide=8.2, lit=1.0):
    for y in (-3, 4.5, 12): [pier(s * wide, y) for s in (-1, 1)]
    for y in (-3, 4.5, 12):
        c = Clay(.05)
        for s in (-1, 1): [c.limb(a, b, .20, .20) for a, b in zip(*(lambda p: (p, p[1:]))([(s * (wide - 2 * wide * (1 - cos(t))), y, 16 + 2 * wide * sin(t)) for t in np.linspace(0, pi / 3, 14)]))]
        c.mesh('Rib', st(.06), lambda v, n: fbm(v, 1.5, 5) * .03, 'Stone')
    bpy.ops.mesh.primitive_plane_add(size=1, location=(0, back + 1.2, 14), rotation=(pi / 2, 0, 0)); w = bpy.context.object; w.scale = (60, 60, 1); n = paint.S(paint._m('Far wall')); n.out(n.ramp(n.noise(.5, 6), (.3, '0a1113'), (.7, '1a2526')), .8, 0., n.sum((n.noise(2, 6), .05))); w.data.materials.append(paint._m('Far wall'))
    if window == 'rose': rose((0, back, 12.2), 5.2, petals=16)
    if window: [lancet((x, back, 2.2), 1.25 if window == 'rose' else 1.7, 8.0 if window == 'rose' else 13.5 - abs(x) * .55, seed=int(x * 3) % 97, r_=.13) for x in ((-6.2, 6.2) if window == 'rose' else (-9.6, -4.8, 0, 4.8, 9.6))]
