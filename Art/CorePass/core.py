# Core locations pass: the caravan, the small guild (three stops) and the small camp (three stops). Run:
#   blender -b --factory-startup -P core.py -- <repo root>
# Uses the art pass toolkit (Art/ArtPass/kit.py) and its materials, so nothing here needs a new material or texture.
# One FBX per prop goes to Assets/Resources/Core/Models. Unity space: metres, x right, y up, z forward.
# Every origin is on the ground at the centre of the thing it replaces, and a station's front is -z, as in the game code.
import os
here = os.path.dirname(os.path.abspath(__file__))
exec(compile(open(os.path.join(here, '..', 'ArtPass', 'kit.py')).read(), 'kit', 'exec'))
OUT = os.path.join(ROOT, 'Assets', 'Resources', 'Core', 'Models')

# kit.py's to_blender leaves models mirrored front to back once Unity has imported them (the camp chest's shield, written
# at z -.24, stands at z +.24 in Art/PhaseVIII/Evidence/ArtCampStations.png). kit.py is left alone, because the camp
# already uses its models; here the mapping is the exact inverse of Unity's FBX import, so z in this file is z in the game.
def to_blender(p): return V((-p[0], -p[2], p[1]))
class Prop(Prop):
    def done(self, folder):
        bmesh.ops.reverse_faces(self.bm, faces=list(self.bm.faces))   # the mapping mirrors, so the winding turns over
        self.bm.normal_update()
        return super().done(folder)
def sheet(p, pts, uvs, mat):
    """One polygon of cloth. Canvas and red cloth are two-sided materials; the leathers are not, so they get a back."""
    ids = list(range(len(pts))); p.raw(pts, [ids], uvs, mat)
    if mat in (leather, blue):
        a, b, c = (V(q) for q in pts[:3]); n = (b - a).cross(c - a).normalized() * .006   # Unity winds the other way: this is inward
        p.raw([tuple(V(q) - n) for q in pts], [ids[::-1]], uvs, mat)
def T(n): return os.path.join(ROOT, 'Assets', 'Resources', 'Art', 'Textures', n + '.png')
bark = material('Bark', '3e2c1f', T('Bark')); wood = material('Wood', '7a5032', T('Wood')); dark = material('DarkWood', '4b3220', T('DarkWood'))
stone = material('Stone', '77746b', T('Stone')); carved = material('CarvedStone', '8a857a', T('CarvedStone'))
canvas = material('Canvas', 'b3a37f', T('Canvas')); red = material('RedCloth', '7a1f17', T('RedCloth'))
iron = material('Iron', '4a4c52', T('Iron')); brass = material('Brass', 'b88a3e', T('Brass'))
rope = material('Rope', '8a7450', T('Rope')); parch = material('Parchment', 'd8c69d', T('Parchment'))
leather = material('Leather', '553420', T('Leather')); blue = material('BlueLeather', '24375c', T('BlueLeather'))
straw = material('Straw', 'b79a52', T('Straw')); ash = material('Ash', '2a2724', T('Ash'))
ember = material('Ember', 'ff7a1a'); glow = material('FlameCore', 'ffd36a'); crystal = material('Crystal', '8fc4ff')
made = {}
def finish(p): made[p.name] = p.done(OUT)

# ---------------------------------------------------------------- shared parts
def box(p, mat, at, size, e=(0, 0, 0), bevel=.012, along='y', tile=1.0):
    """A bevelled board. along names the axis the grain runs on."""
    return p.add(bx(size, bevel), mat, at=at, euler_deg=e, uvrot=(along == 'x'), tile=tile)
def rod(p, mat, a, b, d, n=8, **kw): return p.between(unit_cyl(n), mat, a, b, d, **kw)
def disc(p, mat, at, d, h, e=(0, 0, 0), n=16): return p.add(unit_cyl(n), mat, at=at, euler_deg=e, size=(d, h / 2, d))
def turned(p, mat, at, prof, s=1.0, e=(0, 0, 0), n=14, tile=2): return p.add(lathe(prof, n=n), mat, at=at, euler_deg=e, size=(s, s, s), tile=tile)
def ring(p, mat, at, r0, r1, h, e=(0, 0, 0), n=28):
    return p.add(lathe([(r0, -h / 2), (r1, -h / 2), (r1, h / 2), (r0, h / 2), (r0, -h / 2)], n=n), mat, at=at, euler_deg=e, tile=1.5)
def wheel(p, at, r, w=.1, spokes=10):
    """A spoked cart wheel whose axle lies along z."""
    x, y, z = at
    ring(p, wood, at, r - .1, r - .015, w, (90, 0, 0)); ring(p, iron, at, r - .02, r, w + .012, (90, 0, 0))
    disc(p, dark, at, .2, w + .1, (90, 0, 0), 14); disc(p, iron, at, .1, w + .15, (90, 0, 0), 10)
    ring(p, iron, at, .098, .108, .05, (90, 0, 0), 14)
    for i in range(spokes):
        a = 2 * pi * i / spokes
        rod(p, wood, (x + cos(a) * .08, y + sin(a) * .08, z), (x + cos(a) * (r - .07), y + sin(a) * (r - .07), z), .05, 6, tile=2)
def coins(p, at, n, seed=0):
    rng = random.Random(seed)
    for i in range(n): disc(p, brass, (at[0] + rng.uniform(-.004, .004), at[1] + .005 + i * .01, at[2] + rng.uniform(-.004, .004)), .045, .009, n=10)
def candle(p, at, h=.13):
    disc(p, brass, (at[0], at[1] + .008, at[2]), .1, .016); disc(p, parch, (at[0], at[1] + .016 + h / 2, at[2]), .04, h, n=10)
    p.add(lathe([(0, 0), (.4, .25), (.25, .6), (0, 1)], n=8), glow, at=(at[0], at[1] + .016 + h, at[2]), size=(.035, .06, .035))
def book(p, at, size, mat, yaw=0):
    box(p, mat, at, size, (0, yaw, 0), .006); box(p, parch, at, (size[0] * .94, size[1] * .7, size[2] * 1.02), (0, yaw, 0), .002)
def scroll(p, at, l, yaw=0, d=.05, tie=True):
    p.add(unit_cyl(10), parch, at=at, euler_deg=(0, yaw, 90), size=(d, l / 2, d))
    if tie: p.add(unit_cyl(10, caps=False), red, at=at, euler_deg=(0, yaw, 90), size=(d + .006, .012, d + .006))
bottle = [(0, 0), (.5, 0), (.5, .5), (.42, .62), (.16, .74), (.16, .94), (.2, 1), (0, 1)]
def flask(p, at, mat, h=.2, w=.1): p.add(lathe(bottle, n=12), mat, at=at, size=(w, h, w)); disc(p, wood, (at[0], at[1] + h * 1.03, at[2]), w * .3, h * .12, n=8)
def crate(p, at, s, yaw=0):
    x, y, z = at; R = euler((0, yaw, 0))
    def q(v): w = R @ V((v[0], v[1], v[2], 1)); return (x + w.x, y + w.y, z + w.z)
    box(p, wood, q((0, s / 2, 0)), (s * .92, s * .92, s * .92), (0, yaw, 0))
    for a in (-1, 1):
        for b in (-1, 1):
            box(p, dark, q((a * s * .45, s / 2, b * s * .45)), (s * .13, s, s * .13), (0, yaw, 0))
            box(p, dark, q((0, s / 2 + a * s * .44, b * s * .46)), (s * .8, s * .12, s * .06), (0, yaw, 0), along='x')
            box(p, dark, q((b * s * .46, s / 2 + a * s * .44, 0)), (s * .06, s * .12, s * .8), (0, yaw, 0))
def sack(p, at, s, mat=canvas, seed=0):
    p.add(lathe([(0, 0), (.38, .01), (.5, .18), (.47, .5), (.3, .78), (.1, .86), (.17, 1), (0, .98)], n=12, seed=seed, wobble=.07), mat, at=at, size=(s, s * 1.15, s * .85), tile=2)
    disc(p, rope, (at[0], at[1] + s * .99, at[2]), s * .24, s * .06, n=10)
def barrel(p, at, h, d):
    p.add(lathe([(0, 0), (.42, 0), (.5, .3), (.5, .7), (.42, 1), (.36, 1), (.36, .95), (0, .95)], n=16), wood, at=at, size=(d, h, d), tile=2)
    for t, r in ((.12, .93), (.33, 1.015), (.67, 1.015), (.88, .93)):
        p.add(unit_cyl(16, caps=False), iron, at=(at[0], at[1] + h * t, at[2]), size=(d * r + .012, h * .03, d * r + .012))
def diamond(p, mat, at, s, thick=.02, e=(0, 0, 0)): box(p, mat, at, (s, s, thick), (e[0], e[1], e[2] + 45), .004)
def anvil(p, at, s=1.0):
    x, y, z = at
    box(p, iron, (x, y + .04 * s, z), (.34 * s, .08 * s, .22 * s)); box(p, iron, (x, y + .13 * s, z), (.18 * s, .14 * s, .13 * s))
    box(p, iron, (x, y + .25 * s, z), (.46 * s, .12 * s, .17 * s), bevel=.014)
    p.add(lathe([(.5, -1), (.42, -.2), (.2, .6), (0, 1)], n=10), iron, at=(x + .33 * s, y + .262 * s, z), euler_deg=(0, 0, -90), size=(.14 * s, .13 * s, .14 * s))
def hammer(p, at, yaw=0, l=.34):
    R = euler((0, yaw, 0)); d = (R @ V((1, 0, 0, 1))); a = V(at)
    e = a + V((d.x, 0, d.z)) * l
    rod(p, wood, a, e, .028); box(p, iron, tuple(e), (.06, .06, .14), (0, yaw, 0), .008)
def signboard(p, y=1.52, z=-.28, w=.96, h=.42):
    """The blank name board the game writes on: the same place and size as the code's own Sign."""
    box(p, dark, (0, y, z), (w, h, .06), along='x')
    for s in (-1, 1):
        box(p, wood, (0, y + s * (h / 2 + .01), z), (w + .08, .05, .085), along='x')
        box(p, wood, (s * (w / 2 + .01), y, z), (.05, h + .03, .085))
def counter(p, w=1.3, h=.95, d=.9, face=wood):
    """A panelled desk, front to -z."""
    box(p, face, (0, h * .5, 0), (w - .08, h - .1, d - .1)); box(p, dark, (0, .05, 0), (w, .1, d), along='x')
    n = 3
    for i in range(n + 1): box(p, dark, (-w / 2 + .05 + i * (w - .1) / n, h * .5, -d / 2 + .04), (.075, h - .12, .05))
    for y in (.17, h - .12): box(p, dark, (0, y, -d / 2 + .035), (w - .06, .08, .045), along='x')
    box(p, wood, (0, h, 0), (w + .06, .06, d + .06), along='x')
    return h + .03
def posts(p, x, top, z=-.2):
    for s in (-1, 1): box(p, dark, (s * x, top / 2, z), (.075, top, .075))

# ================================================================ THE CARAVAN
# Laid out round CaravanFloor's centre (4 x 3 m deck, walking surface at y .325). Travels toward +x; steps at the -x end.
# Both long sides are open: loot is thrown in and players walk in, exactly as with the bare deck.
D = .325
p = Prop('CaravanWagon')
for i in range(10): box(p, wood, (0, D - .03, -1.35 + i * .3), (4.0, .06, .288), along='x', bevel=.008)
for z in (-1.5, 1.5):
    box(p, dark, (.0, D - .11, z), (4.08, .2, .1), along='x')
    for x in (-1.9, -.65, .65, 1.9): box(p, iron, (x, D - .11, z * 1.037), (.07, .21, .02), bevel=.004)
for x in (-2.0, 2.0): box(p, dark, (x, D - .11, 0), (.1, .2, 3.05))
for x in (-1.1, 0, 1.1): box(p, dark, (x, D - .13, 0), (.12, .12, 2.95))
for x in (-1.45, 1.45):
    for z in (-1.7, 1.7):
        wheel(p, (x, .46, z), .46)
        box(p, dark, (x, .4, z * .925), (.3, .34, .1)); rod(p, iron, (x, .46, z * .9), (x, .46, z * 1.05), .06)
# Low quarter boards in front of and behind each wheel stop cargo rolling onto it.
for z in (-1.5, 1.5):
    for x in (-1.45, 1.45):
        for k in range(2): box(p, wood, (x, D + .13 + k * .2, z), (1.0, .17, .045), along='x')
        for e in (-.47, .47): box(p, dark, (x + e, D + .19, z), (.07, .46, .075))
# Headboard at the travelling end, with the guild's diamond.
for k in range(4): box(p, wood, (1.97, D + .14 + k * .22, 0), (.05, .205, 2.95), along='x')
for z in (-1.42, -.5, .5, 1.42): box(p, dark, (1.94, D + .47, z), (.07, .94, .09))
box(p, dark, (1.97, D + .94, 0), (.1, .07, 3.0), along='x')
box(p, blue, (1.925, D + .5, 0), (.02, .62, .62), (45, 0, 0)); box(p, brass, (1.915, D + .5, 0), (.025, .3, .3), (45, 0, 0))
# Foredeck: where the cargo racks bought at the guild stand (z -1.45 to .3; the clinic's side is left clear).
for i in range(6): box(p, wood, (2.36, D - .03, -1.31 + i * .29), (.68, .055, .28), along='x', bevel=.008)
box(p, dark, (2.68, D - .1, -.585), (.07, .16, 1.76))
for z in (-1.4, .25): rod(p, dark, (2.05, .14, z), (2.62, D - .07, z), .08)
# Pole and yoke, resting on a prop.
rod(p, wood, (1.9, .2, 0), (4.35, .34, 0), .12, 10, tile=1.5); rod(p, dark, (4.2, .38, -.75), (4.2, .38, .75), .09, 10)
for z in (-.55, .55): ring(p, iron, (4.2, .31, z), .055, .075, .02, (0, 0, 0), 12)
rod(p, dark, (3.9, .33, 0), (3.98, 0, .2), .06); rod(p, dark, (3.9, .33, 0), (3.98, 0, -.2), .06)
ring(p, iron, (3.4, .287, 0), .062, .078, .1, (0, 0, 90), 12)
# Steps up at the back.
for k, (x, y) in enumerate(((-2.19, .215), (-2.42, .11))):
    box(p, wood, (x, y, -.55), (.25, .045, 1.3), bevel=.008)
    for z in (-1.1, 0): box(p, dark, (x, y / 2, z), (.2, y - .02, .06))
# Hoops for the cover: posts outside the deck's edge, bent bows above head height.
H, RISE = 2.15, .85
def bow(p, mat, x, thick, lift=0, n=14):
    pts = [(x, H + lift, -1.5)] + [(x, H + lift + sin(pi * i / n) * RISE, -1.5 * cos(pi * i / n)) for i in range(1, n)] + [(x, H + lift, 1.5)]
    for a, b in zip(pts, pts[1:]): rod(p, mat, a, b, thick, 7)
for x in (-1.93, 0, 1.93):
    for z in (-1.5, 1.5):
        box(p, dark, (x, (D + H) / 2 - .05, z), (.075, H - D + .16, .075)); box(p, iron, (x, H - .05, z), (.09, .06, .09), bevel=.005)
        if x: rod(p, dark, (x, H - .42, z), (x - math.copysign(.4, x), H - .02, z), .05, 6)
for x in (-1.93, -.965, 0, .965, 1.93): bow(p, wood, x, .06)
for z in (-1.5, 1.5): box(p, dark, (0, H, z), (4.0, .08, .08), along='x')
rod(p, dark, (-1.95, H + RISE, 0), (1.95, H + RISE, 0), .06)
ring(p, rope, (1.86, D + .72, .95), .1, .16, .05, (0, 0, 90), 18)
finish(p)

# The cover is a separate model so the travel camera can hide it.
p = Prop('CaravanCanopy')
nu, nv = 18, 20
def cover(u, v, grow=.05):
    x = -2.12 + 4.24 * v; a = pi * u
    rib = abs(((x + 1.93) / .965) % 1 - .5) * 2   # 1 at a bow, 0 between bows
    sag = (1 - rib) * .055 * sin(a) ** .5 if 0 < u < 1 else 0
    return (x, H + .01 + sin(a) * (RISE + grow + .055 - sag), -(1.5 + grow) * cos(a))
pts = [cover(i / nu, j / nv) for j in range(nv + 1) for i in range(nu + 1)]
uvs = [(j / nv * 4.2, i / nu * 3.6) for j in range(nv + 1) for i in range(nu + 1)]
p.raw(pts, [[j * (nu + 1) + i, j * (nu + 1) + i + 1, (j + 1) * (nu + 1) + i + 1, (j + 1) * (nu + 1) + i] for j in range(nv) for i in range(nu)], uvs, canvas)
for s in (-1, 1):                                   # scalloped edge along both sides
    n = 14
    for i in range(n):
        x0 = -2.12 + 4.24 * i / n; x1 = -2.12 + 4.24 * (i + 1) / n; z = s * 1.555
        P = [(x0, H + .03, z), (x1, H + .03, z), (x1, H - .1, z), ((x0 * .25 + x1 * .75), H - .18, z), ((x0 + x1) / 2, H - .21, z), ((x0 * .75 + x1 * .25), H - .18, z), (x0, H - .1, z)]
        p.raw(P, [list(range(7))[::-s]], [(q[0], q[1]) for q in P], red if i % 2 else canvas)
    rod(p, rope, (-2.1, H + .025, s * 1.565), (2.1, H + .025, s * 1.565), .03, 6)
P = [cover(i / 16, 1) for i in range(17)]
p.raw(P, [list(range(17))], [(q[2], q[1]) for q in P], canvas)      # front end closed
box(p, blue, (2.128, H + .38, 0), (.012, .42, .42), (45, 0, 0), .003); box(p, brass, (2.138, H + .38, 0), (.012, .2, .2), (45, 0, 0), .003)
finish(p)

# Hangs from its origin (the hook), so it can sway.
def lantern(name, s=1.0):
    p = Prop(name)
    ring(p, iron, (0, -.03 * s, 0), .022 * s, .032 * s, .01 * s, (90, 0, 0), 12)
    turned(p, iron, (0, -.17 * s, 0), [(0, .12), (.03, .1), (.1, .02), (.11, 0), (0, 0)], s); disc(p, iron, (0, -.37 * s, 0), .2 * s, .025 * s)
    for i in range(4):
        a = radians(45 + 90 * i); rod(p, iron, (cos(a) * .088 * s, -.37 * s, sin(a) * .088 * s), (cos(a) * .088 * s, -.17 * s, sin(a) * .088 * s), .012 * s, 5)
    disc(p, parch, (0, -.325 * s, 0), .05 * s, .07 * s, n=10)
    p.add(lathe([(0, 0), (.45, .25), (.25, .6), (0, 1)], n=9), glow, at=(0, -.29 * s, 0), size=(.06 * s, .095 * s, .06 * s))
    finish(p)
lantern('CaravanLantern')

# The travel controls: same footprint as the grey pillars (.21 x .92 x .30), standing on the origin.
p = Prop('TravelPost')
box(p, dark, (0, .03, 0), (.24, .06, .33)); box(p, wood, (0, .42, 0), (.13, .76, .17)); box(p, dark, (0, .83, 0), (.2, .07, .28))
for y in (.14, .7): box(p, iron, (0, y, 0), (.15, .045, .19), bevel=.005)
for s in (-1, 1):
    diamond(p, brass, (s * .071, .46, 0), .1, .012, (0, 90, 0))
disc(p, brass, (0, .875, 0), .13, .03); turned(p, brass, (0, .885, 0), [(0, 0), (.05, 0), (.05, .012), (.02, .02), (0, .024)])
finish(p)

# The one stand outside the dungeon caravan (collider 1.5 x 1.45 x 1.1, front -z; lettering at y .64 and 1.62).
def decision(name, sign_y, w, h):
    p = Prop(name); top = counter(p, 1.15, .93, .86)
    box(p, dark, (0, sign_y, -.18), (w, h, .06), along='x')
    for s in (-1, 1):
        box(p, wood, (0, sign_y + s * (h / 2 + .01), -.18), (w + .06, .04, .08), along='x')
        box(p, wood, (s * (w / 2 - .05), (.95 + sign_y) / 2, -.13), (.06, sign_y - .95 + h * .5, .06))
    box(p, wood, (0, .64, -.41), (1.0, .2, .03), along='x')
    rod(p, iron, (w / 2 - .05, sign_y + h / 2 + .05, -.18), (w / 2 + .02, sign_y + h / 2 + .05, -.18), .022, 6)
    return p
p = decision('LeaveStand', 1.62, .96, .38)         # a hand bell to call it
box(p, dark, (0, .99, .16), (.42, .05, .24), along='x')
turned(p, brass, (0, 1.0, .16), [(0, .02), (.1, 0), (.125, .015), (.095, .06), (.075, .14), (.05, .19), (0, .2)], 1.1); rod(p, wood, (0, 1.21, .16), (0, 1.36, .16), .035)
finish(p)
# ================================================================ THE GUILD: one 12 x 10 m shop room and three stops
# Round floor under the loot: an ellipse of 3.2 x 2.3 m, .056 high. Scale the SellZone to the same numbers.
p = Prop('TurnInFloor'); ax, az, hh = 1.6, 1.15, .056; n = 56
def ell(k, r, y): return (cos(2 * pi * k / n) * ax * r, y, sin(2 * pi * k / n) * az * r)
def band(mat, r0, r1, y0, y1):
    A = [ell(k, r0, y0) for k in range(n)] + [ell(k, r1, y1) for k in range(n)]
    p.raw(A, [[k, (k + 1) % n, n + (k + 1) % n, n + k] for k in range(n)], [(q[0], q[2]) for q in A], mat)
band(brass, .95, .985, hh, hh); band(wood, .985, 1, hh, hh - .01); band(dark, 1, 1, hh - .01, 0); band(red, .87, .95, hh, hh); band(wood, .62, .87, hh, hh); band(brass, .59, .62, hh, hh)
C = [ell(k, .59, hh) for k in range(n)]; p.raw(C, [list(range(n))[::-1]], [(q[0], q[2]) for q in C], red)
for s, m in ((.6, brass), (.55, blue), (.25, brass)):
    y = hh + .001 + (1 - s) * .006; Q = [(0, y, -s * .95), (-s * 1.3, y, 0), (0, y, s * .95), (s * 1.3, y, 0)]
    p.raw(Q, [(0, 1, 2, 3)], [(q[0], q[2]) for q in Q], m)
finish(p)

# The room. Origin on the floor at its centre; inside 12 (x) by 10 (z) by 3.6 high; a 3 m doorway in the middle of the -z wall.
p = Prop('GuildShop'); W2, D2, HT = 6.0, 5.0, 3.6
for i in range(25): box(p, wood, (-5.76 + i * .48, -.026, 0), (.47, .06, 10.0), bevel=.006)
def wall(a, b, inward, top=HT, base=0.0):
    """Stone to 1 m, plaster boards above, posts every 2 m. a and b are floor points, inward the way the room lies."""
    a, b = V((a[0], 0, a[1])), V((b[0], 0, b[1])); L = (b - a).length; d = (b - a) / L; mid = (a + b) / 2; yaw = math.degrees(math.atan2(-d.z, d.x)); iv = V((inward[0], 0, inward[1])); c = mid - iv * .12
    if base < 1: box(p, stone, (c.x, .5, c.z), (L, 1.0, .24), (0, yaw, 0), .01, tile=.6); box(p, carved, (c.x, 1.03, c.z), (L, .07, .3), (0, yaw, 0), .012)
    lo = max(base, 1.06); box(p, canvas, (c.x, (lo + top) / 2, c.z), (L, top - lo, .14), (0, yaw, 0), .002, tile=.5)
    k = max(1, round(L / 2))
    for i in range(k + 1):
        q = a + d * (L * i / k) - iv * .1; box(p, dark, (q.x, (lo + top) / 2, q.z), (.18, top - lo, .22), (0, yaw, 0))
    for y in (2.35, top - .08):
        if y > lo: box(p, dark, (c.x + iv.x * .03, y, c.z + iv.z * .03), (L, .14, .2), (0, yaw, 0), along='x')
wall((-W2, D2), (W2, D2), (0, -1)); wall((-W2, -D2), (-W2, D2), (1, 0)); wall((W2, -D2), (W2, D2), (-1, 0))
wall((-W2, -D2), (-1.5, -D2), (0, 1)); wall((1.5, -D2), (W2, -D2), (0, 1)); wall((-1.5, -D2), (1.5, -D2), (0, 1), base=2.7)
for x in (-6.08, 6.08):
    for z in (-5.08, 5.08): box(p, dark, (x, HT / 2, z), (.34, HT, .34))
for s in (-1, 1): box(p, dark, (s * 1.6, 1.4, -5.12), (.24, 2.8, .34)); rod(p, dark, (s * 1.55, 2.0, -5.1), (s * .95, 2.62, -5.1), .13, 6)
box(p, dark, (0, 2.76, -5.12), (3.5, .24, .36), along='x'); box(p, carved, (0, -.02, -5.15), (3.0, .07, .5), along='x')
box(p, wood, (0, HT + .05, 0), (12.5, .08, 10.5), along='x')                                      # ceiling
for z in (-3.6, -1.2, 1.2, 3.6): box(p, dark, (0, HT - .1, z), (12.0, .24, .2), along='x')
for x in (-3.0, 3.0): box(p, dark, (x, HT - .27, 0), (.2, .14, 10.0))
for s in (-1, 1): box(p, dark, (0, HT + .75, s * 2.7), (13.2, .07, 5.75), (s * 14, 0, 0), along='x')
for x in (-6.2, 6.2):
    P = [(x, HT + .06, -5.2), (x, HT + .06, 5.2), (x, HT + 1.42, 0)]; sheet(p, P if x > 0 else P[::-1], [(q[2] * .5, q[1] * .5) for q in (P if x > 0 else P[::-1])], canvas)
for x, z, sx in ((-4, -5.255, 1), (4, -5.255, 1)):                                                 # lit windows by the door
    box(p, glow, (x, 1.75, z), (.8, .8, .01), bevel=.001)
    for q in (-.42, 0, .42): box(p, dark, (x + q, 1.75, z - .02), (.05, .9, .05)); box(p, dark, (x, 1.75 + q, z - .02), (.9, .05, .05), along='x')
rod(p, iron, (0, 3.25, -5.2), (0, 3.25, -6.0), .05); box(p, dark, (0, 2.98, -5.75), (.06, .5, .7)); 
for s in (-1, 1): diamond(p, brass, (s * .035, 2.98, -5.75), .27, .012, (0, 90, 0))
box(p, red, (0, .006, -3.25), (1.1, .012, 3.4), bevel=.002)
for s in (-1, 1): box(p, brass, (s * .5, .0135, -3.25), (.05, .004, 3.4), bevel=.001)
finish(p)
# Hangs from the ceiling beam; origin at the hook. Three of these light the room.
p = Prop('ShopLamp'); rod(p, iron, (0, 0, 0), (0, -.55, 0), .02, 6); ring(p, iron, (0, -.62, 0), .33, .37, .05, n=24)
for i in range(6):
    a = radians(60 * i); x, z = cos(a) * .35, sin(a) * .35
    if i % 2 == 0: rod(p, iron, (0, -.4, 0), (x, -.6, z), .015, 5)
    candle(p, (x, -.6, z), .1)
finish(p)

# ---- hooded people. Origin between the feet, facing -z. One mesh each: they breathe by a small scale and sway.
def robe(p, mat, trim, h=1.74, wide=1.0, fold=.035, seed=0):
    prof = [(.36, 0), (.345, .12), (.3, .45), (.25, .8), (.215, 1.02), (.235, 1.2), (.25, 1.34), (.2, 1.45), (.1, 1.52)]
    N = 40; pts, uv, F = [], [], []
    for r, y in prof:
        for k in range(N):
            a = 2 * pi * k / N; f = 1 + fold / r * .32 * sin(a * 9 + seed + y) * max(0, 1 - y / 1.25) * 1.4
            pts.append((sin(a) * r * wide * f, y * h / 1.74, cos(a) * r * .74 * f)); uv.append((k / N * 2.4, y))
    for j in range(len(prof) - 1):
        for k in range(N): F.append([j * N + k, (j + 1) * N + k, (j + 1) * N + (k + 1) % N, j * N + (k + 1) % N])
    F = [f[::-1] for f in F]; p.raw(pts, F, uv, mat)
    k = h / 1.74
    # hood: a shell open to the front, over a dark hollow, so there is no face to get wrong
    hood = [(.0, .335), (.07, .33), (.135, .285), (.17, .2), (.175, .1), (.16, 0), (.19, -.06), (.15, -.09)]
    p.add(lathe(hood, n=22, seed=seed, wobble=.012), mat, at=(0, 1.5 * k, .02), euler_deg=(-7, 0, 0), size=(1, 1, 1.12))
    p.add(rock(1, 2, 0), ash, at=(0, 1.635 * k, -.075), size=(.235, .3, .24))
    ring(p, trim, (0, 1.63 * k, -.165), .118, .15, .035, (90, 0, 0), 22)
    for s in (-1, 1):                                                                              # small eyes, so it looks back
        p.add(rock(2, 1, 0), glow, at=(s * .042, 1.65 * k, -.19), size=(.022, .014, .012))
    p.add(lathe([(.27, 0), (.285, .02), (.2, .16), (.1, .2)], n=26), mat, at=(0, 1.31 * k, 0), size=(wide, 1, .8))
def arm(p, mat, trim, s, elbow, hand, skin=leather):
    a = (s * .235, 1.36, 0); rod(p, mat, a, elbow, .15, 10); p.add(rock(3, 1, 0), mat, at=elbow, size=(.155, .155, .155))
    e, hnd = V(elbow), V(hand); w = e.lerp(hnd, .8); p.between(unit_cyl(12, .42, .62), mat, tuple(e), tuple(w), .17); p.between(unit_cyl(12, .64, .64, caps=False), trim, tuple(e.lerp(hnd, .74)), tuple(e.lerp(hnd, .81)), .17)
    p.add(rock(4, 2, 0), skin, at=hand, size=(.085, .07, .11))
p = Prop('FigureGuildmaster'); robe(p, red, brass, 1.8, 1.08)
box(p, dark, (0, .78, -.2), (.1, 1.4, .02), bevel=.004)
for s in (-1, 1): arm(p, red, brass, s, (s * .36, 1.12, -.1), (s * .16, 1.05, -.36))
for i in range(11):
    a = pi * (i / 10); disc(p, brass, (-cos(a) * .19, 1.42 - sin(a) * .24, -.19 - sin(a) * .03), .05, .014, (80, 0, 0), 10)
diamond(p, brass, (0, 1.13, -.235), .1, .02); book(p, (0, 1.09, -.42), (.36, .045, .26), leather); box(p, parch, (0, 1.118, -.42), (.33, .01, .23), bevel=.002); finish(p)
p = Prop('FigureSmith'); robe(p, dark, iron, 1.74, 1.16, .02, 2)
box(p, leather, (0, .92, -.215), (.42, .95, .03), bevel=.012); box(p, leather, (0, .86, .0), (.56, .07, .42), bevel=.02); box(p, brass, (0, .86, -.235), (.08, .08, .02), bevel=.006)
arm(p, dark, leather, -1, (-.42, 1.1, -.1), (-.3, .98, -.4)); arm(p, dark, leather, 1, (.44, 1.14, -.08), (.36, 1.2, -.38))
rod(p, wood, (.36, 1.1, -.4), (.36, 1.52, -.36), .035); box(p, iron, (.36, 1.53, -.36), (.09, .09, .2), bevel=.012); finish(p)
p = Prop('FigureMystic'); robe(p, blue, brass, 1.7, .96, .045, 4)
for s in (-1, 1): arm(p, blue, brass, s, (s * .33, 1.12, -.12), (s * .17, 1.16, -.36))
for i in range(5): diamond(p, brass, ((i - 2) * .085, .3 + abs(i - 2) * .05, -.262 + abs(i - 2) * .02), .05, .012)
p.add(rock(9, 1, 0), crystal, at=(0, 1.36, -.24), size=(.05, .07, .03)); finish(p)

# ---- 1. the Guildmaster's counter. Origin on the floor at the counter's middle; the figure stands at z .95; the board is
# on the wall behind at z 1.7. Footprint x -1.8 to 1.8, z -.5 to 1.8.
p = Prop('GuildCounter'); top = counter(p, 3.6, 1.02, .9)
for s in (-1, 1): box(p, dark, (s * 1.72, 1.5, -.3), (.12, 1.1, .12)); diamond(p, brass, (s * .9, .52, -.44), .24, .025)
box(p, red, (0, .56, -.445), (.62, .78, .02), bevel=.004); diamond(p, brass, (0, .58, -.46), .3, .02)
box(p, dark, (0, 2.1, -.3), (3.7, .3, .12), along='x'); 
for s in (-1, 1): box(p, wood, (0, 2.1 + s * .17, -.3), (3.8, .05, .16), along='x')
for i in range(12): p.raw([(-1.75 + i * .2917, 1.95, -.31), (-1.75 + (i + 1) * .2917, 1.95, -.31), (-1.75 + (i + .5) * .2917, 1.76, -.31)], [(0, 1, 2)], [(0, 0), (.3, 0), (.15, .2)], red if i % 2 else canvas)
turned(p, brass, (1.15, top, .1), [(0, 0), (.1, 0), (.1, .02), (.025, .05), (.018, .42), (.03, .44), (0, .46)]); rod(p, brass, (.88, top + .46, .1), (1.42, top + .4, .1), .022, 8)
for x, y in ((.88, .46), (1.42, .4)):
    for q in (-1, 1): rod(p, brass, (x, top + y, .1), (x + q * .08, top + y - .24, .1), .006, 5)
    turned(p, brass, (x, top + y - .265, .1), [(0, 0), (.06, .005), (.09, .03), (.08, .025), (0, .01)])
for i, (x, z, c) in enumerate(((.55, -.2, 9), (.62, -.12, 6), (.5, -.08, 4), (.72, -.22, 3), (1.6, .2, 8))): coins(p, (x, top, z), c, 40 + i)
turned(p, brass, (-.05, top, -.25), [(0, .02), (.07, 0), (.085, .01), (.065, .045), (.035, .09), (0, .1)]); candle(p, (-1.6, top, .15), .2); candle(p, (-1.48, top, .27), .13)
crate(p, (-1.05, top, .16), .28, 8); scroll(p, (-.62, top + .03, .1), .3, 20); scroll(p, (-.6, top + .03, .17), .28, 12); box(p, parch, (-.75, top + .004, -.2), (.3, .006, .22), (0, 9, 0), .001)
box(p, wood, (0, 1.75, 1.72), (2.9, 1.15, .06), along='x')                                       # contracts on the wall behind
for y in (1.16, 2.34): box(p, dark, (0, y, 1.7), (3.05, .1, .1), along='x')
for s in (-1, 1): box(p, dark, (s * 1.48, 1.75, 1.7), (.1, 1.25, .1))
rng = random.Random(4)
for i in range(11):
    x = -1.2 + (i % 6) * .48 + (.24 if i > 5 else 0); y = 2.04 if i < 6 else 1.5; a = rng.uniform(-6, 6)
    box(p, parch, (x, y, 1.685), (.29, .38, .006), (0, 0, a), .001); disc(p, red, (x, y + .16, 1.676), .03, .014, (90, 0, 0), 8)
    for k in range(3 + i % 2): box(p, ash, (x, y + .07 - k * .05, 1.6805), (.19 - .03 * (k % 2), .009, .002), (0, 0, a), .0005)
finish(p)

# ---- the quota chest, and a measuring post beside it that reads from the doorway. QuotaCoins: origin on the chest's inner
# floor (0, .14, 0); scale y from .05 (empty) to 1 (heaped over the brim = quota met). QuotaMarker: origin where it grips the
# post; it slides from y .35 (nothing paid) to y 2.05 (met) at x 1.12.
p = Prop('QuotaChest'); w, d, h = 1.7, 1.05, .74
box(p, wood, (0, .1, 0), (w, .08, d), along='x'); box(p, dark, (0, .03, 0), (w + .1, .06, d + .1), along='x')
for s in (-1, 1):
    box(p, wood, (0, h / 2 + .06, s * (d / 2 - .035)), (w, h - .06, .07), along='x'); box(p, wood, (s * (w / 2 - .035), h / 2 + .06, 0), (.07, h - .06, d - .14), along='x')
    for x in (-.8, -.27, .27, .8): box(p, iron, (x, h / 2 + .05, s * (d / 2 + .004)), (.09, h, .03), bevel=.006)
    for z in (-.45, .45): box(p, iron, (s * (w / 2 + .004), h / 2 + .05, z), (.03, h, .1), bevel=.006)
diamond(p, brass, (0, .42, -d / 2 - .012), .24, .02); box(p, iron, (0, .7, -d / 2 - .01), (.2, .12, .03), bevel=.008)
box(p, dark, (1.12, 1.14, .1), (.1, 2.2, .1)); box(p, dark, (1.12, .05, .1), (.34, .1, .34)); box(p, parch, (1.12, 1.2, .045), (.075, 1.74, .012), bevel=.002)
for i in range(11): box(p, red if i == 10 else ash, (1.12, .35 + i * .17, .037), (.07 if i % 5 == 0 else .04, .012, .004), bevel=.001)
diamond(p, brass, (1.12, 2.34, .1), .17, .06)
hinge = M.Translation(V((0, h + .06, d / 2))) @ euler((-18, 0, 0))
def lid(size, mat, at, e=(0, 0, 0), along='x'): p.add(bx(size, .012), mat, at=at, euler_deg=e, pre=hinge, uvrot=(along == 'x'))
lid((w, d, .08), wood, (0, d / 2, .05)); 
for x in (-.8, -.27, .27, .8): lid((.09, d + .03, .11), iron, (x, d / 2, .05), along='y')
lid((.62, .62, .03), blue, (0, .52, -.005), (0, 0, 45)); lid((.34, .34, .035), brass, (0, .52, -.012), (0, 0, 45)); lid((w + .02, .07, .1), dark, (0, d, .05))
finish(p)
p = Prop('QuotaCoins'); rng = random.Random(11); nx, nz = 14, 9; H0 = .74; g = []
for j in range(nz + 1):
    for i in range(nx + 1):
        u, v = i / nx * 2 - 1, j / nz * 2 - 1; e = max(abs(u), abs(v)); g.append((u * .775, H0 * (.8 + .2 * (1 - e ** 2)) + (rng.uniform(-.02, .02) if e < 1 else -.03), v * .45))
p.raw(g, [[j * (nx + 1) + i, (j + 1) * (nx + 1) + i, (j + 1) * (nx + 1) + i + 1, j * (nx + 1) + i + 1] for j in range(nz) for i in range(nx)], [(q[0] * 2, q[2] * 2) for q in g], brass)
for i in range(90):
    x, z = rng.uniform(-.7, .7), rng.uniform(-.38, .38); e = max(abs(x) / .775, abs(z) / .45)
    disc(p, brass, (x, H0 * (.8 + .2 * (1 - e ** 2)) + .008, z), .075, .012, (rng.uniform(-35, 35), rng.uniform(0, 90), rng.uniform(-35, 35)), 10)
for i, m in enumerate((crystal, red, crystal)): p.add(lathe([(0, -1), (.6, 0), (.4, .4), (0, .45)], n=6), m, at=(-.35 + i * .37, H0 + .03, -.1 + (i % 2) * .2), size=(.05, .06, .05), euler_deg=(20, i * 40, 15), smooth=False)
finish(p)

p = Prop('QuotaMarker'); box(p, brass, (0, 0, .1), (.15, .09, .15), bevel=.012); sheet(p, [(.07, .05, .1), (.62, .0, .1), (.07, -.3, .1)], [(0, 0), (.6, .1), (0, .4)], red); rod(p, brass, (.07, .06, .1), (.07, -.32, .1), .02, 6); finish(p)

# ---- 2. the Smith. Origin on the floor, front -z, back edge at z .9. Footprint x -2 to 2, z -.9 to .9. Figure stands at (.35, 0, .35).
p = Prop('SmithSet'); rng = random.Random(6)
box(p, stone, (-1.35, .36, .25), (1.1, .72, 1.1), bevel=.03, tile=.8); box(p, carved, (-1.35, .75, .25), (1.2, .09, 1.2), bevel=.02); box(p, ash, (-1.35, .8, .2), (.8, .03, .75))
for i in range(26): p.add(rock(320 + i, 1, .3), ember if i % 3 else ash, at=(-1.35 + rng.uniform(-.32, .32), .83, .2 + rng.uniform(-.3, .3)), size=(.14, .1, .13))
for s in (-1, 1): box(p, stone, (-1.35 + s * .5, 1.2, .62), (.16, .85, .34), bevel=.02)
p.add(unit_cyl(4, .78, .3), carved, at=(-1.35, 1.95, .55), euler_deg=(0, 45, 0), size=(1.12, .36, .62), smooth=False); box(p, stone, (-1.35, 2.75, .62), (.5, .95, .42), bevel=.02)
box(p, leather, (-1.9, .95, -.25), (.2, .34, .5), (0, 0, 10), .05); rod(p, iron, (-1.86, .86, .0), (-1.6, .84, .15), .05)
p.add(log(12, seed=4), dark, at=(-.12, .3, -.3), size=(.46, .3, .46)); p.add(unit_cyl(12, caps=False), iron, at=(-.12, .48, -.3), size=(.485, .025, .485)); anvil(p, (-.15, .6, -.3), 1.15); rod(p, iron, (-.6, .93, -.2), (-.1, .955, -.3), .03); box(p, ember, (-.05, .957, -.31), (.16, .03, .034), (0, 11, 0), .005)
barrel(p, (.42, 0, -.55), .62, .44)
box(p, wood, (1.35, .86, -.35), (1.25, .08, .7), along='x')                                      # bench
for x in (.82, 1.88):
    for z in (-.62, -.08): box(p, dark, (x, .42, z), (.1, .84, .1))
box(p, wood, (1.35, .24, -.35), (1.1, .04, .55), along='x'); crate(p, (1.1, .26, -.35), .34, 5); sack(p, (1.6, .26, -.35), .3, canvas, 3)
flask(p, (1.78, .9, -.15), crystal, .26, .14); flask(p, (1.62, .9, -.12), red, .2, .11); turned(p, brass, (1.7, .9, -.42), [(0, 0), (.06, 0), (.045, .025), (.09, .1), (.1, .12), (.085, .115), (0, .04)]); hammer(p, (1.05, .93, -.5), 8, .3); box(p, leather, (1.32, .905, -.3), (.3, .012, .3), (0, 12, 0), .003)
for s in (-.02, 1.95): box(p, dark, (s, 1.35, .82), (.1, 1.5, .1))                               # wall rack
for y in (.95, 2.05): box(p, wood, (.97, y, .8), (2.05, .1, .12), along='x')
for i, x in enumerate((.18, .42, .66)):
    L = .95 - i * .08; y = 2.0; box(p, iron, (x, y - L / 2 - .05, .71), (.06, L, .015), bevel=.005); box(p, brass, (x, y - .03, .71), (.2, .035, .04), bevel=.008); rod(p, leather, (x, y - .01, .71), (x, y + .15, .71), .032)
for x, r in ((1.08, .27), (1.62, .24)):
    p.add(lathe([(0, 0), (r * .9, .012), (r, .03), (r, .05), (0, .075)], n=22), (wood, blue)[x > 1.5], at=(x, 1.5, .72), euler_deg=(-90, 0, 0)); ring(p, iron, (x, 1.5, .695), r - .02, r + .005, .04, (90, 0, 0)); p.add(lathe([(.07, 0), (.05, .035), (0, .05)], n=14), iron, at=(x, 1.5, .655), euler_deg=(-90, 0, 0))
box(p, red, (.97, 2.25, .78), (1.9, .24, .015), bevel=.003); diamond(p, brass, (.97, 2.25, .765), .15, .015); finish(p)

# ---- 3. the Mystic. Same footprint as the Smith. Figure stands at (0, 0, .3), behind the round table.
p = Prop('MysticSet')
for s in (-1, 1): box(p, dark, (s * 1.9, 1.35, .75), (.1, 2.7, .1)); box(p, dark, (s * 1.9, 1.35, -.75), (.1, 2.7, .1)); box(p, dark, (s * 1.9, 2.68, 0), (.1, .1, 1.6))
for z in (-.75, .75): box(p, dark, (0, 2.68, z), (3.9, .1, .1), along='x')
nu = 24
def drape(z0, x0, x1, y0, y1, amp, mat):
    P = [(x0 + (x1 - x0) * i / nu, y0 if k else y1, z0 + amp * sin(i * 1.9)) for k in (0, 1) for i in range(nu + 1)]
    F = [[i, i + 1, nu + 2 + i, nu + 1 + i] for i in range(nu)]; U = [(q[0], q[1]) for q in P]
    p.raw(P, F, U, mat); p.raw([(a, b, c + .004) for a, b, c in P], [f[::-1] for f in F], U, mat)
drape(.72, -1.85, 1.85, .02, 2.64, .035, blue); drape(-.74, -1.86, -1.25, .05, 2.64, .05, blue); drape(-.74, 1.25, 1.86, .05, 2.64, .05, blue)
for i in range(13): x = -1.85 + i * .2846; p.raw([(x, 2.64, -.79), (x + .2846, 2.64, -.79), (x + .1423, 2.36, -.79)], [(0, 1, 2)], [(0, 0), (.3, 0), (.15, .3)], red if i % 2 else canvas)
for s in (-1, 1): box(p, brass, (s * 1.56, 1.15, -.76), (.5, .06, .14), bevel=.02)
for i in range(9): diamond(p, brass, (-1.4 + i * .35, 1.6 + .5 * sin(i * 1.7), .665), .075, .01)
p.add(lathe([(.62, .02), (.6, .3), (.56, .72), (.6, .78), (0, .79)], n=28, seed=2, wobble=.02), red, at=(0, 0, -.35)); ring(p, brass, (0, .765, -.35), .59, .615, .03, n=30)
turned(p, brass, (0, .79, -.35), [(0, 0), (.13, 0), (.12, .02), (.05, .05), (.08, .09), (.1, .1), (0, .08)]); p.add(rock(1, 3, 0), crystal, at=(0, 1.0, -.35), size=(.26, .26, .26))
for i in range(5): box(p, parch, (-.32 + i * .16, .797, -.68 + abs(i - 2) * .05), (.1, .006, .16), (0, (i - 2) * -12, 0), .002); box(p, blue, (-.32 + i * .16, .8015, -.68 + abs(i - 2) * .05), (.08, .003, .14), (0, (i - 2) * -12, 0), .001)
candle(p, (-.42, .79, -.3), .16); candle(p, (.44, .79, -.26), .11); candle(p, (.36, .79, -.14), .2)
box(p, dark, (-1.35, .55, .4), (.75, 1.1, .4), bevel=.015)                                       # shelf of books and bottles, left
for y in (.38, .74): box(p, ash, (-1.35, y, .21), (.65, .28, .03)); 
for i in range(6): book(p, (-1.6 + i * .1, .35, .2), (.075, .2 - .02 * (i % 3), .1), (red, blue, leather)[i % 3])
for i in range(4): flask(p, (-1.6 + i * .165, .62, .19), (crystal, red)[i % 2], .19, .11)
for i in range(3): p.add(lathe([(0, 0), (.5, .2), (.4, .7), (0, 1)], n=6), crystal, at=(-1.5 + i * .15, 1.1, .4), euler_deg=((-10, 0, 8)[i], i * 40, (-14, 0, 16)[i]), size=(.14, .42 - .1 * (i % 2), .14), smooth=False)
for s in (0, 90): box(p, dark, (1.3, .045, .1), (.6, .09, .12), (0, s, 0), along='x')            # lectern with the open book, right
p.add(lathe([(0, .06), (.12, .06), (.06, .22), (.05, .5), (.09, .58), (.055, .66), (.065, .9), (.13, 1.0), (0, 1.0)], n=14), wood, at=(1.3, 0, .1)); box(p, dark, (1.3, 1.06, .1), (.7, .05, .5), (-18, 0, 0), along='x')
for s in (-1, 1): box(p, parch, (1.3 + s * .13, 1.105, .1), (.25, .035, .34), (-18, 0, s * 4), .008); box(p, red, (1.3 + s * .135, 1.088, .1), (.28, .02, .37), (-18, 0, s * 4), .004)
finish(p)

# ---- the guillotine, outside the door. Unlit, unused and clean: a warning, not a scene. The blade is separate (origin at its
# top middle) and hangs at (0, 2.95, 0) between the posts.
p = Prop('Guillotine')
box(p, wood, (0, .2, .1), (1.5, .07, 2.0)); 
for x in (-.68, .68):
    for z in (-.8, 1.0): box(p, dark, (x, .1, z), (.12, .2, .12))
box(p, dark, (0, .1, -.86), (1.4, .16, .06), along='x'); box(p, wood, (0, .09, -1.08), (.9, .05, .28), along='x')
for s in (-1, 1):
    box(p, dark, (s * .36, 1.75, 0), (.13, 3.1, .15)); box(p, iron, (s * .285, 1.8, 0), (.02, 2.7, .05), bevel=.003); rod(p, dark, (s * .36, 1.3, .06), (s * .36, .26, .85), .09, 6); rod(p, dark, (s * .4, 1.0, 0), (s * .68, .24, 0), .08, 6)
box(p, dark, (0, 3.32, 0), (1.05, .17, .2), along='x'); box(p, iron, (0, 3.2, 0), (.12, .1, .24), bevel=.01); diamond(p, brass, (0, 3.33, -.11), .13, .02)
for y, z in ((.86, 0), (1.12, 0)): box(p, wood, (0, y, z), (.58, .24, .07), along='x')
disc(p, ash, (0, .99, -.037), .2, .006, (90, 0, 0), 20); disc(p, ash, (0, .99, .037), .2, .006, (90, 0, 0), 20)
box(p, wood, (0, .72, .72), (.46, .06, 1.15)); 
for z in (.3, 1.05): box(p, dark, (0, .47, z), (.36, .48, .08))
rod(p, rope, (.05, 3.2, -.12), (.43, 1.35, -.1), .018, 6); ring(p, rope, (.45, 1.3, -.11), .04, .065, .03, (90, 0, 0), 14); finish(p)
p = Prop('GuillotineBlade'); box(p, dark, (0, -.09, 0), (.54, .18, .11), along='x', bevel=.015)
P = [(-.26, -.17, 0), (.26, -.17, 0), (.26, -.42, 0), (-.26, -.66, 0)]
for s in (-1, 1): Q = [(a, b, s * .009) for a, b, c in P]; p.raw(Q if s < 0 else Q[::-1], [(0, 1, 2, 3)], [(q[0], q[1]) for q in (Q if s < 0 else Q[::-1])], iron)
for i in range(4): a, b = P[i], P[(i + 1) % 4]; p.raw([(a[0], a[1], -.009), (a[0], a[1], .009), (b[0], b[1], .009), (b[0], b[1], -.009)], [(0, 1, 2, 3)], [(0, 0), (0, .1), (.5, .1), (.5, 0)], iron)
finish(p)

# ================================================================ THE CAMP: 14 x 6 m, three stops
# Stop 1, the map table's back board: party roll, charts and the ready bell. Origin on the floor, front -z, .35 deep, 2.6 wide.
p = Prop('CampBoard')
for s in (-1, 1): box(p, dark, (s * 1.2, 1.15, 0), (.13, 2.3, .13)); box(p, dark, (s * 1.2, .04, 0), (.18, .08, .34))
box(p, wood, (0, 1.5, 0), (2.3, 1.2, .05), along='x')
for y in (.88, 2.12): box(p, dark, (0, y, 0), (2.4, .1, .1), along='x')
for s in (-1, 1): box(p, dark, (0, 2.36, s * .13), (2.75, .04, .33), (s * 28, 0, 0), along='x')
box(p, ash, (-.62, 1.5, -.03), (.86, .98, .02), bevel=.004)                                      # slate: the party roll is written here
for s in (-1, 1): box(p, dark, (-.62 + s * .45, 1.5, -.035), (.05, 1.06, .04)); box(p, dark, (-.62, 1.5 + s * .52, -.035), (.95, .05, .04), along='x')
box(p, parch, (.42, 1.62, -.032), (.82, .62, .008), (0, 0, 2), .002)                             # chart
for i in range(7): box(p, red, (.12 + i * .1, 1.55 + .12 * sin(i * 1.1), -.039), (.06, .014, .004), (0, 0, 40 * cos(i * 1.1)), .0005)
for x, y in ((.1, 1.55), (.74, 1.62)): disc(p, blue, (x, y, -.04), .05, .008, (90, 0, 0), 12)
for i in range(3): scroll(p, (.2 + i * .28, 1.1, -.07), .24, 0, .06)
rod(p, iron, (1.2, 2.0, -.05), (1.2, 2.0, -.32), .03); turned(p, brass, (1.2, 1.76, -.27), [(0, .02), (.1, 0), (.125, .015), (.095, .06), (.075, .14), (.05, .19), (0, .2)]); rod(p, rope, (1.2, 1.78, -.27), (1.2, 1.45, -.27), .016, 6); finish(p)

# Stop 2, the campfire: four single seats round the camp's own Campfire and Flame models. Front (where the knees go) is -z.
p = Prop('LogSeat1'); p.add(log(12, seed=21, rings=4, wobble=.05, caps=False), bark, at=(0, .23, 0), euler_deg=(0, 0, 90), size=(.42, .4, .42), tile=1.3)
for s in (-1, 1): p.add(unit_cyl(12), wood, at=(s * .4, .23, 0), euler_deg=(0, 0, 90), size=(.41, .012, .41), tile=1.5); box(p, dark, (s * .24, .05, 0), (.12, .1, .44))
p.add(bx((.6, .05, .34), .02), (red), at=(0, .44, 0)); finish(p)
# The journal, .17 x .24 m closed. Three parts share the spine as origin (hinge along z, pages upward), so opening it is two
# rotations about z: JournalLeft from 180 (shut, lying on the right half) to 0, and JournalPage from 0 to 180 to turn a leaf.
def cover_half(name, s):
    p = Prop(name); box(p, leather, (s * .09, .006, 0), (.18, .012, .25), bevel=.004)
    for z in (-1, 1): box(p, brass, (s * .162, .0125, z * .108), (.034, .004, .034), bevel=.001); box(p, brass, (s * .162, -.0005, z * .108), (.034, .004, .034), bevel=.001)
    box(p, parch, (s * .083, .021, 0), (.162, .018, .232), bevel=.003)
    for k in range(9): box(p, ash, (s * .083 - (.012 if k % 4 == 3 else 0), .0302, -.09 + k * .021), (.125 - (.025 if k % 4 == 3 else 0), .0006, .0025), bevel=.0002) if s < 0 else None
    if s < 0: diamond(p, brass, (s * .09, -.0015, 0), .07, .004, (90, 0, 0))
    else: box(p, leather, (0, .006, 0), (.022, .014, .25), bevel=.004); box(p, red, (.03, .032, -.05), (.012, .0015, .2), bevel=.0004)
    finish(p)
cover_half('JournalLeft', -1); cover_half('JournalRight', 1)
p = Prop('JournalPage'); P = [(0, 0, -.114), (.155, 0, -.114), (.155, 0, .114), (0, 0, .114)]; U = [(0, 0), (.3, 0), (.3, .4), (0, .4)]
p.raw(P, [(0, 1, 2, 3)], U, parch); p.raw([(a, .0008, c) for a, b, c in P], [(3, 2, 1, 0)], U, parch); finish(p)
# Quill: origin at the nib, shaft along +y. Hold it about .06 up.
p = Prop('Quill'); rod(p, brass, (0, 0, 0), (0, .02, 0), .004, 6); rod(p, parch, (0, .018, 0), (.012, .22, 0), .005, 6)
L = [(.0015, .07), (-.022, .1), (-.03, .15), (-.02, .2), (.014, .245)]; Rr = [(.022, .235), (.034, .19), (.03, .13), (.012, .085)]
Q = [(a, b, 0) for a, b in L + Rr]; U = [(a * 6, b * 6) for a, b, c in Q]; idx = list(range(len(Q))); p.raw(Q, [idx], U, canvas); finish(p)
p = Prop('InkPot'); p.add(lathe([(0, 0), (.032, 0), (.036, .012), (.03, .034), (.016, .042), (.018, .052), (.012, .052), (.012, .04), (0, .04)], n=16), crystal); disc(p, ash, (0, .041, 0), .024, .003, n=12); finish(p)

# Stop 3, the caravan's stores: pack chest and gear stand, beside the wagon's steps. Front -z. 2.0 x .8.
p = Prop('CaravanStores'); x0 = -.4
box(p, wood, (x0, .3, 0), (1.1, .56, .62), along='x', bevel=.02); box(p, ash, (x0, .583, 0), (1.0, .01, .52))
for x in (-.36, .36): box(p, iron, (x0 + x, .3, 0), (.07, .6, .66), bevel=.008)
box(p, brass, (x0, .46, -.325), (.16, .2, .03), bevel=.006); hinge = M.Translation(V((x0, .6, .31))) @ euler((-15, 0, 0)); lid((1.12, .62, .08), wood, (0, .31, .02)); lid((.07, .64, .1), iron, (-.36, .31, .02)); lid((.07, .64, .1), iron, (.36, .31, .02))
p.add(unit_cyl(12), red, at=(x0 - .2, .64, .05), euler_deg=(0, 0, 90), size=(.17, .3, .17)); p.add(unit_cyl(12), blue, at=(x0 + .3, .63, -.05), euler_deg=(0, 70, 90), size=(.14, .2, .14))
sx = .68; rod(p, dark, (sx, 0, 0), (sx, 1.62, 0), .07); box(p, dark, (sx, .04, 0), (.5, .07, .1), along='x'); box(p, dark, (sx, .04, 0), (.1, .07, .5)); rod(p, wood, (sx - .3, 1.36, 0), (sx + .3, 1.36, 0), .06)
p.add(lathe([(.17, .76), (.2, .89), (.19, 1.09), (.25, 1.32), (.14, 1.42), (0, 1.43)], n=14), iron, at=(sx, 0, 0), size=(1, 1, .7)); p.add(lathe([(.13, 0), (.14, .1), (.1, .22), (0, .26)], n=14), iron, at=(sx, 1.55, 0)); box(p, leather, (sx, .82, -.005), (.4, .06, .29), bevel=.015)
p.add(lathe([(0, 0), (.23, .012), (.26, .03), (.26, .05), (0, .075)], n=20), wood, at=(sx, .34, -.2), euler_deg=(-78, 0, 0)); ring(p, iron, (sx, .345, -.235), .235, .262, .035, (102, 0, 0), 24); finish(p)

# What each facility adds to its stop once bought. All stand on the floor, front -z, unless noted.
p = Prop('UpMedical')                                                                             # by the fire
for i in range(3): a = radians(i * 120 + 90); rod(p, dark, (cos(a) * .34, 0, sin(a) * .34), (0, .92, 0), .035, 6)
rod(p, iron, (0, .88, 0), (0, .55, 0), .012, 5); turned(p, iron, (0, .3, 0), [(0, 0), (.1, .01), (.15, .08), (.14, .19), (.12, .22), (.13, .24), (0, .2)]); ring(p, iron, (0, .56, 0), .1, .115, .012, (90, 0, 0), 16)
p.add(lathe([(0, 0), (.15, 0), (.19, .15), (.17, .15), (.13, .03), (0, .03)], n=16), straw, at=(.5, 0, .1))
for i in range(4): p.add(unit_cyl(12), parch, at=(.44 + (i % 2) * .12, .15 + (i // 2) * .03, .05 + (i % 2) * .09), euler_deg=(90 * (i % 2), 0, 20), size=(.09, .05, .09))
flask(p, (.72, 0, -.02), red, .2, .11); finish(p)
p = Prop('UpLaboratory')
for i, (x, z, s) in enumerate(((0, 0, .75), (.17, .06, .5), (-.16, .08, .56), (.05, -.16, .36), (-.12, -.12, .3))): p.add(lathe([(0, 0), (.5, .15), (.42, .7), (0, 1)], n=6), crystal, at=(x, -.03, z), euler_deg=(z * 110, i * 50, -x * 110), size=(.22 * s + .06, s, .22 * s + .06), smooth=False)
for i in range(7): a = i * .9; p.add(rock(500 + i, 1), stone, at=(cos(a) * .3, .04, sin(a) * .3), size=(.18, .14, .16))
finish(p)
p = Prop('UpWarehouse'); crate(p, (0, 0, 0), .6, 3); crate(p, (-.05, .6, .02), .44, -12); sack(p, (.1, 1.04, 0), .26, canvas, 5); finish(p)
p = Prop('UpMaps')
box(p, dark, (0, .72, .1), (.95, 1.44, .03)); 
for x in (-.46, 0, .46): box(p, dark, (x, .72, -.02), (.04, 1.44, .25))
for y in (.06, .42, .78, 1.14, 1.42): box(p, wood, (0, y, -.02), (.95, .04, .26), along='x')
for i in range(12):
    if i % 5 != 4: p.add(unit_cyl(9), parch, at=(-.36 + (i % 4) * .24, .13 + (i // 4) * .36, -.03), euler_deg=(90, 0, 0), size=(.1, .13, .1))
for i in range(6): book(p, (-.38 + i * .085, 1.265, -.02), (.065, .2 - .03 * (i % 2), .16), (red, blue, leather)[i % 3])
finish(p)
p = Prop('UpTrophies')                                                                            # hangs on the fence: origin at its middle, back at z 0
box(p, dark, (0, 0, -.02), (1.5, .95, .04), along='x', bevel=.015)
for x in (-.42, .42):
    p.add(lathe([(0, 0), (.24, .01), (.27, .03), (0, .05)], n=8), wood, at=(x, .02, -.04), euler_deg=(-90, 0, 0), smooth=False)
    p.add(lathe([(0, 0), (.09, .05), (.12, .16), (.1, .3), (0, .36)], n=10), parch, at=(x, -.15, -.14), euler_deg=(-8, 0, 0)); box(p, parch, (x, -.11, -.22), (.11, .16, .16), bevel=.03)
    for s in (-1, 1): box(p, ash, (x + s * .045, .04, -.245), (.04, .045, .02), bevel=.008); p.between(unit_cyl(7, .5, .3), parch, (x + s * .08, .13, -.14), (x + s * .24, .2, -.16), .06); p.between(unit_cyl(7, .3, .02), parch, (x + s * .24, .2, -.16), (x + s * .29, .38, -.2), .06)
diamond(p, brass, (0, .02, -.05), .17, .02); finish(p)
p = Prop('UpWorkshop')
box(p, wood, (0, .74, 0), (.95, .06, .5), along='x')
for x in (-.42, .42):
    for z in (-.2, .2): box(p, dark, (x, .36, z), (.07, .72, .07))
for i, m in enumerate((red, blue, straw)): turned(p, dark, (-.3 + i * .24, .77, .1), [(0, 0), (.08, 0), (.095, .1), (.085, .1), (.07, .02), (0, .02)]); disc(p, m, (-.3 + i * .24, .855, .1), .165, .01)
for i, m in enumerate((blue, red)): p.add(unit_cyl(12), m, at=(-.2 + i * .35, .83, -.12), euler_deg=(0, 0, 90), size=(.11, .14, .11))
rod(p, dark, (-.44, .77, .22), (-.44, 1.55, .22), .04, 6); rod(p, dark, (.44, .77, .22), (.44, 1.55, .22), .04, 6); rod(p, wood, (-.47, 1.52, .22), (.47, 1.52, .22), .035, 6)
for i, m in enumerate((red, canvas, red)): P = [(-.4 + i * .28, 1.51, .2), (-.16 + i * .28, 1.51, .2), (-.16 + i * .28, 1.08 - .06 * (i % 2), .19), (-.4 + i * .28, 1.08 - .06 * (i % 2), .19)]; p.raw(P, [(0, 1, 2, 3)], [(q[0], q[1]) for q in P], m)
finish(p)
p = Prop('UpTraining')
for y in (.4, 1.15): box(p, wood, (0, y, .05), (1.1, .08, .1), along='x')
for s in (-1, 1): box(p, dark, (s * .5, .65, .05), (.09, 1.3, .09)); box(p, dark, (s * .5, .04, 0), (.11, .08, .4))
for i in range(4): x = -.33 + i * .22; rod(p, wood, (x, .03, -.12), (x, 1.5, .0), .04, 8); (box(p, wood, (x, .4, -.09), (.17, .035, .05), bevel=.005) if i < 2 else p.add(unit_cyl(8, .5, 0), iron, at=(x, 1.58, .005), size=(.07, .1, .07)))
finish(p)
# Gate to the training pen: 2 m opening, one leaf standing open to the camp's outside (+z).
p = Prop('PenGate')
for s in (-1, 1): p.add(log(11, seed=60 + s, rings=5, wobble=.04), dark, at=(s * 1.0, 1.15, 0), size=(.26, 1.2, .26)); p.add(lathe([(.5, 0), (.36, .45), (.12, .85), (0, 1)], n=11), wood, at=(s * 1.0, 2.33, 0), size=(.26, .28, .26))
box(p, dark, (0, 2.12, 0), (2.2, .16, .16), along='x'); box(p, wood, (0, 1.86, -.02), (.9, .3, .05), along='x'); 
for s in (-1, 1): rod(p, rope, (s * .35, 2.08, 0), (s * .35, 1.98, 0), .02, 5)
for k in range(5): box(p, wood, (-1.06 - k * .06, .75, .2 + k * .34), (.05, 1.15, .32), (0, -10, 0))
for y in (.4, 1.1): rod(p, dark, (-1.0, y, .1), (-1.32, y, 1.72), .08, 6)
finish(p)
# Main gate: 6.6 m wide, the camp's whole east wall. The camp is on its +z side.
p = Prop('CampGate')
for s in (-1, 1):
    for z in (0,): p.add(log(12, seed=30 + s, rings=6, wobble=.04), dark, at=(s * 2.95, 2.0, z), size=(.6, 2.05, .6), tile=1.2)
    p.add(lathe([(.5, 0), (.36, .45), (.12, .85), (0, 1)], n=12), wood, at=(s * 2.95, 4.02, 0), size=(.6, .5, .6))
    for y in (.9, 2.6, 3.5): p.add(unit_cyl(12, caps=False), iron, at=(s * 2.95, y, 0), size=(.66, .05, .66))
    for i in range(6): box(p, wood, (s * (.27 + i * .44), 1.5, .02), (.425, 2.85 - .07 * i, .11), bevel=.015)
    for y in (.55, 2.3): box(p, dark, (s * 1.36, y, .13), (2.6, .24, .11), along='x')
    rod(p, dark, (s * .25, .62, .14), (s * 2.5, 2.25, .14), .2, 6)
    for y in (.55, 2.3):
        box(p, iron, (s * 2.1, y, .195), (1.1, .09, .02), along='x', bevel=.004); ring(p, iron, (s * .3, 1.35, .12), .08, .105, .03, (90, 0, 0), 14)
    box(p, red, (s * 2.1, 3.05, .34), (.75, .95, .012), bevel=.003)
    diamond(p, brass, (s * 2.1, 3.1, .35), .26, .016)
box(p, dark, (0, 1.42, .2), (1.5, .2, .13), along='x')
for s in (-1, 1): box(p, iron, (s * .5, 1.42, .2), (.08, .3, .2), bevel=.008)
p.add(log(12, seed=44, rings=5, wobble=.04), dark, at=(0, 3.72, 0), euler_deg=(0, 0, 90), size=(.42, 3.25, .42), tile=1.2)
box(p, blue, (0, 3.72, .24), (.7, .7, .05), (0, 0, 45)); box(p, brass, (0, 3.72, .27), (.36, .36, .05), (0, 0, 45)); finish(p)

