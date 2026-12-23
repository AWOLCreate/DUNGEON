# The Drowned Cathedral kit: every slot the room builder asks a biome for (same names, footprints and pivots as Kista's
# kit, PHASE_X_ASSET_MANIFEST.md) and the cathedral's own furniture. Run textures.py first, then from the project root:
#   blender -b -P Art/Cathedral/kit.py -- Kit        (or: python Art/Cathedral/kit.py -- Kit  with bpy installed)
# Writes Cathedral.fbx and Kit.png beside this file. CathedralBuild.Import brings the FBX into Unity.
# Blender x right, y = Unity z, z up. A wall's face looks to -y; a prop's front looks to +y.
import os, random
here = os.path.dirname(os.path.abspath(__file__))
exec(compile(open(os.path.join(here, '../PhaseIII/forge.py')).read(), 'forge', 'exec'))
exec(compile(open(os.path.join(here, '../PhaseX/Hollowdeep/hd.py')).read(), 'hd', 'exec'))
TEX = os.path.abspath(os.path.join(here, '../../Assets/Resources/World/Cathedral/Textures'))
random.seed(7703); R = random.uniform
port, tide, marb, slate, algae, barn, verd, silver, oak, kelp, coral, vellum, tallow, flame, gb, gr, gg, gy = [pmat(k) for k in PALETTE][:18]   # more.py asks for the rest by name
glass = [gb, gr, gg, gy]
_done = done
def done(label, bevel=.01, **k):
    o = _done(label, bevel, **k)
    for m in o.modifiers:
        if m.type == 'BEVEL': m.limit_method = 'ANGLE'; m.angle_limit = radians(62)
    return o

def prism(poly, y0, y1, m):
    """A convex (x, z) outline pushed from y0 to y1."""
    n = len(poly)
    v = [(x, y0, z) for x, z in poly] + [(x, y1, z) for x, z in poly]
    f = [tuple(range(n)), tuple(reversed(range(n, 2 * n)))] + [(i, n + i, n + (i + 1) % n, (i + 1) % n) for i in range(n)]
    return geo('Cut', v, f, m)
def arch(a, z0, rise, n=7):
    """Half-outline of a pointed arch, springing (a, z0) to the crown (0, z0 + rise)."""
    return [(a * (2 * cos(i / n * pi / 3) - 1), z0 + rise * sin(i / n * pi / 3) / sin(pi / 3)) for i in range(n + 1)]
def moulding(a, z0, rise, y, w, d, m, n=7):
    # Voussoirs share their mitred joints, so no two faces lie in one plane.
    pts = arch(a, z0, rise, n); rim = []
    for i, p in enumerate(pts):
        q0, q1 = pts[max(0, i - 1)], pts[min(n, i + 1)]; dx, dz = q1[0] - q0[0], q1[1] - q0[1]; L = (dx * dx + dz * dz) ** .5
        nx, nz = (1, 0) if i == 0 else (dz / L, -dx / L)
        if i == n:   # the crown: both halves meet on the middle line
            slope = nz / max(nx, .2); rim.append(((0, p[1] - w / 2 * (1 + slope * .3)), (0, p[1] + w / 2 * (1 + slope * .3)))); continue
        rim.append(((p[0] - nx * w / 2, p[1] - nz * w / 2), (p[0] + nx * w / 2, p[1] + nz * w / 2)))
    for s in (-1, 1):
        for (i0, o0), (i1, o1) in zip(rim, rim[1:]): prism([(s * i0[0], i0[1]), (s * o0[0], o0[1]), (s * o1[0], o1[1]), (s * i1[0], i1[1])], y - d / 2, y + d / 2, m)
def spandrel(a, z0, rise, half, top, y0, y1, m, n=7):
    """The masonry between a pointed opening and the square head over it."""
    pts = arch(a, z0, rise, n)
    for s in (-1, 1):
        prism([(s * a, z0), (s * half, z0), (s * half, top), (s * a, top)], y0, y1, m)
        for (x0, za), (x1, zb) in zip(pts, pts[1:]): prism([(s * x0, za), (s * x0, top), (s * x1, top), (s * x1, zb)], y0, y1, m)
def crust(n, x, y, z, m=None, face=-1):
    for _ in range(n):
        s = R(.05, .15); cx, cy, cz = R(*x), y + R(-.02, .02), R(*z)
        tube([(cx, cy, cz - s, s * .3, s * .2), (cx, cy, cz - s * .2, s, s * .55), (cx, cy, cz + s * .8, s * .55, s * .3)], m or random.choice([barn, barn, algae]), n=5)

# ---- Shell -------------------------------------------------------------------------------------------------------------
# Court: pale arcaded wall. Vault: the same, long drowned. Moss: a wall the reef has taken.
for label, m, trim, wet in [('Court', port, marb, 5), ('Vault', tide, port, 16), ('Moss', tide, tide, 42)]:
    box(0, .17, 2.5, 4, .5, 5, m)
    box(0, -.2, .22, 4, .44, .44, trim); box(0, -.17, .5, 4, .34, .12, trim)
    for s in (-1, 1):
        lathe(s * 1.82, -.14, [(.5, .2), (.62, .15), (3.3, .15), (3.4, .24), (3.56, .24)], trim, 8)
        box(s * 1.82, -.13, 4.28, .3, .3, 1.44, m)
    moulding(1.72, 3.5, 1.05, -.16, .17, .24, trim)
    if label != 'Moss':
        box(0, -.12, 2.05, .1, .12, 3.1, trim); moulding(.82, 2.5, .8, -.12, .1, .12, trim, 5)
    box(0, -.21, 4.87, 4, .42, .26, trim)
    crust(wet, (-1.8, 1.8), -.1, (.3, 1.6 if label != 'Moss' else 4.4))
    if label == 'Moss':
        for _ in range(9): lathe(R(-1.6, 1.6), -.14, [(z := R(.5, 3.6), .02), (z + R(.2, .5), R(.12, .26)), (z + R(.55, .7), .05)], random.choice([algae, coral, barn]), 6)
    done(label, .018, clip=(-2, 2, -.42, .42, 0, 5))
# Flags: chequered marble, heaved by the tide. Crypt: big dark slabs in lead.
for j in range(4):
    for i in range(4): box(i - 1.5, j - 1.5, -.125 - R(0, .008), .985, .985, .25, marb if (i + j) % 2 else slate)
box(0, 0, -.2, 4, 4, .1, tide); done('Flags', .012, clip=(-2, 2, -2, 2, -.25, 0))
for j in range(2):
    for i in range(3): box((i - 1) * 1.333 , (j - .5) * 2, -.13, 1.31, 1.975, .24, slate)
box(0, 0, -.17, 4, 4, .16, tide); done('Crypt', .012, clip=(-2, 2, -2, 2, -.25, 0))
# Doorways, 4 m clear: a stone arch on clustered shafts, and the bronze-dressed one before the boss.
for label, m, trim in [('Rib', port, marb), ('Crown', slate, verd)]:
    spandrel(2.06, 3.7, 1.85, 2.72, 6.1, -.4, .4, m)
    for s in (-1, 1):
        box(s * 2.42, 0, 1.85, .62, .8, 3.7, m); box(s * 2.42, 0, .2, .8, 1, .4, trim)
        for y in (-.4, 0, .4): lathe(s * 2.12, y, [(.4, .13), (.5, .09), (3.5, .09), (3.6, .16), (3.74, .16)], trim, 7)
    for y in (-.4, .4): moulding(2.12, 3.7, 1.9, y, .2, .18, trim)
    box(0, 0, 6.17, 5.67, 1, .2, trim); box(0, 0, 5.72, .42, 1, .62, trim)
    done(label, .02, clip=(-2.835, 2.835, -.5, .5, 0, 6.27))
# Clustered pier and its broken stump.
for label, h in [('Pier', 6), ('Ruin', 2.35)]:
    box(0, 0, .16, 1.74, 1.74, .32, tide); lathe(0, 0, [(.32, .82), (.44, .8), (.56, .6)], port, 12)
    top = h - .62 if label == 'Pier' else h - .5
    lathe(0, 0, [(.5, .44), (top, .42)], port, 12)
    for k in range(8):
        a = k * pi / 4; lathe(.46 * cos(a), .46 * sin(a), [(.5, .13), (top - (0 if label == 'Pier' else R(0, .9)), .12)], marb if k % 2 else port, 7)
    if label == 'Pier':
        lathe(0, 0, [(top, .56), (top + .12, .6), (top + .36, .84)], marb, 12); box(0, 0, h - .13, 1.74, 1.74, .26, port)
    else:
        for _ in range(5): box(R(-.3, .3), R(-.3, .3), h - .42, R(.2, .5), R(.2, .5), R(.3, .8), port, R(-.4, .4), R(0, 3))
    crust(12, (-.55, .55), -.5, (.4, 1.5)); done(label, .012, clip=(-.875, .875, -.875, .875, 0, h))
# The great doors (and the sealed way on): bog oak under bronze straps, a cross-headed boss at the meeting.
for i in range(8): box((i - 3.5) * .5, 0, 2.75, .485, .3, 5.5, oak)
for z in (.35, 1.9, 3.5, 5.1):
    box(0, 0, z, 4, .46, .2, verd)
    for i in range(9): box((i - 4) * .46, -.24, z, .07, .07, .07, silver, .785)
for s in (-1, 1): box(s * 1.9, 0, 2.75, .2, .56, 5.5, verd)
for s in (-1, 1): tube([(s * .35 + .22 * cos(t), s * 0 - .27, 2.7 + .22 * sin(t), .035) for t in [k * pi / 6 for k in range(13)]], silver, n=6)
done('Seal', .01, clip=(-2, 2, -.3, .3, 0, 5.5))
# Fallen masonry.
for i in range(9):
    s = R(.35, .85); box(R(-.85, .85), R(-.6, .5), s * .32, s, s * R(.6, .95), s * .8, random.choice([port, tide, marb]), R(-.5, .5), R(0, 3))
lathe(.5, -.2, [(0, .36), (.95, .34)], port, 10); crust(8, (-.7, .7), -.75, (.1, .5)); done('Talus', .02)
# ---- Slots Kista fills with furniture --------------------------------------------------------------------------------
# Brazier: a bronze font-cup on a turned stem (the flame starts at 1.58 m).
lathe(0, 0, [(0, .42), (.09, .42), (.16, .16), (.7, .09), (.78, .17), (.86, .09), (1.18, .12), (1.3, .44), (1.52, .56), (1.56, .5)], verd, 12)
lathe(0, 0, [(1.42, .44), (1.52, .4)], slate, 10); done('FireCup', .006)
# Rood screen.
for i in range(9): lathe((i - 4) * .46, 0, [(0, .045), (3.2, .035), (3.4, .004)], verd, 6)
for z in (.2, 1.5, 2.75): box(0, 0, z, 3.9, .1, .1, verd)
for i in range(8):
    x = (i - 3.5) * .46
    for s in (-1, 1): box(x + s * .11, 0, 2.98, .04, .05, .34, silver, -s * .55)
done('Bars', .006, clip=(-1.95, 1.95, -.06, .06, 0, 3.4))
# Burial shelves.
for s in (-1, 1): box(s * 1.04, 0, 1.16, .17, 1.05, 2.32, tide)
for z in (.12, 1.15, 2.25): box(0, 0, z, 2.24, 1.05, .14, port)
for z in (.2, 1.23):
    ball((-.68, 0, z + .13), (.13, .13, .13), vellum, n=8); tube([(-.5, 0, z + .13, .2, .11), (.1, 0, z + .16, .22, .13), (.8, 0, z + .08, .1, .07)], vellum)
done('Bunks', .012)
# Lectern desk with a drowned book.
for s in (-1, 1): box(s * .8, 0, .42, .16, .8, .84, oak)
box(0, 0, .9, 2, 1.14, .1, oak); box(0, -.1, 1.02, 1, .7, .12, oak, 0, 0)
for s in (-1, 1): box(s * .25, -.1, 1.12, .48, .56, .08, vellum, s * -.09)
box(0, -.1, 1.075, 1.06, .62, .03, oak)
for x in (-.82, .78): lathe(x, .3, [(.95, .1), (.98, .03), (1.2, .035), (1.34, .03)], tallow, 7)
done('MapTable', .008)
# Bishop's throne.
box(0, 0, .3, 2.2, 2, .6, marb); box(0, .1, .85, 1.5, 1.2, .5, port); box(0, .75, 2.9, 1.7, .36, 4.1, port)
for s in (-1, 1):
    box(s * .85, .1, 1.35, .24, 1.3, 1, port); lathe(s * .95, .75, [(.6, .16), (5, .14), (5.25, .22), (6.0, .02)], marb, 8)
moulding(.84, 4.6, 1.5, .62, .16, .3, marb); lathe(0, .75, [(5.9, .16), (6.65, .01)], verd, 8)
box(0, .55, 3.2, .16, .06, 1.8, silver); box(0, .55, 3.6, .9, .06, .16, silver); done('Seat', .015, clip=(-1.11, 1.11, -1.02, 1.02, 0, 6.65))
# Weed on the floor, and weed hanging down a wall.
for i in range(17):
    x, y = R(-1.1, 1.1), R(-.4, .4); h = R(.3, .78); d = R(-.2, .2)
    tube([(x, y, 0, .05, .02), (x + d * .4, y, h * .5, .07, .015), (x + d, y + R(-.1, .1), h, .008, .006)], random.choice([kelp, kelp, algae]), n=5)
crust(8, (-1, 1), 0, (.0, .06)); done('Sedge', 0, clip=(-1.24, 1.24, -.53, .53, 0, .79))
for i in range(15):
    x = -1.2 + i * .17 + R(-.06, .06); L = R(1.2, 4.2); top = 5.15; p = []
    for k in range(6): p.append((x + .09 * sin(k * 1.7 + i), .22 + .06 * cos(k + i), top - L * k / 5, .085 if k < 5 else .02, .014))
    tube(p, random.choice([kelp, kelp, algae]), n=5)
done('Vines', 0, clip=(-1.38, 1.38, .04, .53, .81, 5.2))
# A saint: robed, hooded, its hands gone, crusted to the knee.
box(0, 0, .35, 1.9, 1.7, .7, tide); box(0, 0, .8, 1.5, 1.3, .22, marb)
lathe(0, 0, [(.9, .58), (1.6, .46), (2.6, .42), (3.25, .56), (3.6, .44), (3.72, .2)], port, 14)
for k in range(9):
    a = k * 2 * pi / 9; tube([(.54 * cos(a), .54 * sin(a), .92, .08), (.41 * cos(a), .41 * sin(a), 2, .055), (.4 * cos(a), .4 * sin(a), 3.1, .02)], marb, n=6)
ball((0, .08, 4.02), (.24, .26, .33), marb); lathe(0, -.04, [(3.6, .4), (4.0, .33), (4.35, .2), (4.5, .03)], port, 12)
for s in (-1, 1): tube([(s * .5, 0, 3.3, .17), (s * .55, .25, 2.75, .15), (s * .2, .52, 2.75, .1)], port, n=9)
tube([(.5 * cos(t), -.12, 4.3 + .5 * sin(t), .03) for t in [k * pi / 9 for k in range(19)]], verd, n=6)
crust(26, (-.5, .5), .5, (.9, 1.9)); done('Saint', .012, clip=(-1.03, 1.03, -.93, .93, 0, 4.78))
# ---- The cathedral's own ---------------------------------------------------------------------------------------------
box(0, .02, .46, 2.1, .5, .08, oak); box(0, -.27, .8, 2.1, .07, .9, oak, 0); box(0, -.27, 1.27, 2.14, .13, .07, oak)
for s in (-1, 1): box(s * 1.05, -.02, .55, .1, .62, 1.1, oak); lathe(s * 1.05, .2, [(1.08, .07), (1.2, .03)], oak, 6)
crust(5, (-.9, .9), .28, (.05, .4)); done('Pew', .01)
# Stained glass: a pointed light 2.4 x 4 m, leaded, in a stone frame.
pts = arch(1.02, 2.3, 1.4, 6)
for j in range(6):
    for i in range(4):
        x0, x1, z0, z1 = -1 + i * .5, -.5 + i * .5, .2 + j * .35, .55 + j * .35
        c = (abs(i - 1.5) + abs(j - 3)); prism([(x0 + .015, z0 + .015), (x1 - .015, z0 + .015), (x1 - .015, z1 - .015), (x0 + .015, z1 - .015)], .03, .07, gy if c < 1.2 else glass[(i * 3 + j * 5 + int(c)) % 3])
for s in (-1, 1):
    for k, ((x0, za), (x1, zb)) in enumerate(zip(pts, pts[1:])): prism([(s * x0 * .98, za), (0, 2.42), (s * x1 * .98, zb)], .03, .07, glass[(k * 2 + (s > 0)) % 4])
ball((0, .08, 2.75), (.2, .05, .2), gy, n=12); box(0, 0, 1.9, 2.1, .03, 3.4, slate)
box(0, .1, 1.3, .07, .14, 2.3, port); box(0, .1, 1.25, 2.1, .1, .05, port)
for s in (-1, 1): box(s * 1.08, .05, 1.2, .2, .3, 2.4, port)
moulding(1.08, 2.3, 1.48, .05, .2, .3, port); box(0, .1, .08, 2.4, .42, .16, marb); done('Glass', .008)
lathe(0, 0, [(0, .62), (.14, .62), (.2, .4), (.32, .26), (.68, .22), (.78, .4), (1.02, .64), (1.1, .64), (1.1, .52), (.94, .44)], marb, 8)
lathe(0, 0, [(.9, .4), (1.03, .5)], verd, 8); crust(9, (-.35, .35), .35, (.05, .6)); done('Font', .012)
box(0, 0, .12, 2.9, 1.4, .24, tide); box(0, 0, .72, 2.4, .9, .96, port); box(0, 0, 1.26, 2.7, 1.1, .14, marb)
for x in (-.8, 0, .8): moulding(.32, .75, .32, .46, .06, .06, marb, 4)
box(0, -.1, 1.75, .09, .09, .9, silver); box(0, -.1, 1.92, .5, .09, .09, silver)
for s in (-1, 1): lathe(s * .85, 0, [(1.33, .12), (1.37, .03), (1.6, .03), (1.63, .08)], silver, 8); lathe(s * .85, 0, [(1.63, .04), (1.9, .035)], tallow, 7)
done('Altar', .012)
# The fallen bell, tipped in its own crater of stone.
bell = [(.0, .98), (.1, .94), (.35, .72), (.9, .56), (1.25, .5), (1.42, .3), (1.48, .1)]
ob = lathe(0, 0, bell, verd, 20); q = Q((1, 0, 0), radians(-24))
for v in ob.data.vertices: v.co = q @ v.co + V((0, 0, .34))
tube([(.17 * cos(t), .62, 1.82 + .17 * sin(t), .05) for t in [k * pi / 5 for k in range(11)]], verd, n=6)
for i in range(7): box(R(-.9, .9), R(-.7, .7), .12, R(.3, .6), R(.3, .6), .3, port, R(-.3, .3), R(0, 3))
crust(14, (-.6, .6), .7, (.3, 1)); done('Bell', .01)
box(0, -.3, .7, 3.4, 1.2, 1.4, oak); box(0, .4, .86, 1.6, .5, .12, oak); box(0, .42, .94, 1.4, .3, .05, vellum); box(0, -.3, 1.45, 3.5, 1.3, .12, oak)
for i in range(15):
    x = (i - 7) * .22; h = 3 + 1.5 * abs(i - 7) / 7 + (.25 if i % 2 else 0); lathe(x, -.3 + (i % 2) * .16, [(1.5, .03), (1.75, .09), (1.5 + h * .75, .09)], silver if i % 3 else verd, 8)
for s in (-1, 1): box(s * 1.68, -.3, 2.9, .16, .6, 2.9, oak); lathe(s * 1.68, -.3, [(4.3, .16), (4.95, .01)], oak, 6)
done('Organ', .008)
for x, y, h in [(-.25, 0, 1.1), (.05, .12, .75), (.3, -.05, 1.35), (.0, -.22, .5)]:
    lathe(x, y, [(0, .16), (.04, .16), (.07, .03), (h - .06, .025), (h - .04, .1), (h, .1)], verd, 8)
    lathe(x, y, [(h, .05), (h + .26, .045)], tallow, 7); lathe(x, y, [(h + .27, .005), (h + .33, .025), (h + .43, .002)], flame, 6)
done('Candles', 0)
# A fallen column in three drums.
for i, (x, y, a, L) in enumerate([(-.85, 0, .1, .95), (.25, .1, -.12, 1), (1.2, -.12, .5, .6)]):
    d = V((cos(a), sin(a), 0)) * L * .5; c = V((x, y, .43)); tube([(*(c - d), .43), (*(c + d), .43)], port, n=12)
    for e in (-1, 1): tube([(*(c + d * e * .97), .46), (*(c + d * e * .9), .46)], marb, n=12)
crust(14, (-1, 1), .35, (.2, .8)); done('Column', .012)
box(0, 0, .1, 2.6, 1.3, .2, tide); box(0, 0, .5, 2.2, .95, .62, port); box(0, 0, .87, 2.4, 1.1, .14, marb)
tube([(-.55, 0, 1.06, .2, .13), (0, 0, 1.1, .24, .17), (.95, 0, 1.0, .12, .1)], marb); ball((-.82, 0, 1.08), (.15, .14, .15), marb)
for x in (-.75, 0, .75): moulding(.26, .5, .2, .48, .05, .05, marb, 4)
done('Tomb', .012)
for s in (-1, 1): box(s * 1.1, 0, 1.2, .1, .55, 2.4, oak)
for z in (.1, .7, 1.3, 1.9, 2.4): box(0, 0, z, 2.3, .55, .07, oak)
for z in (.14, .74, 1.34, 1.94):
    x = -1
    while x < .95:
        w = R(.06, .14)
        if random.random() < .72: box(x + w / 2, 0, z + (h := R(.28, .42)) / 2, w * .92, .34, h, random.choice([oak, vellum, tide, coral]), R(-.06, .06))
        x += w
done('Shelf', .006)
for i in range(10):
    x, y = R(-.55, .55), R(-.45, .45); h = R(.4, 1.15); m = random.choice([coral, coral, barn, algae]); a = R(-.3, .3)
    tube([(x, y, 0, .11), (x + a * .5, y, h * .55, .085), (x + a, y + a * .4, h, .035)], m, n=7)
    if i % 2: tube([(x + a * .4, y, h * .45, .06), (x + a * .4 + .22, y + .1, h * .8, .03)], m, n=6)
crust(12, (-.5, .5), 0, (0, .15)); done('Coral', 0)
# Kerb: the face of a drop in the floor, 4 x 1 x .2, its foot on the lower floor; its face looks to -y.
box(0, .1, .5, 4, .2, 1, tide)
for i in range(5): box((i - 2) * .8, .06, .42 + R(-.03, .03), .77, .22, .78 , random.choice([tide, tide, port]))
box(0, .04, .92, 4, .26, .16, marb); crust(9, (-1.8, 1.8), -.04, (.05, .6)); done('Kerb', .012, clip=(-2, 2, -.1, .2, 0, 1))
# Span: a transverse arch 4 m wide and 6 m high that springs from the walls at half height and leaves the floor clear.
moulding(1.94, 3.1, 2.75, 0, .2, .5, port, 9); moulding(1.86, 3.1, 2.6, 0, .1, .26, marb, 9)
for s in (-1, 1): prism([(s * 2, 2.35), (s * 2, 3.3), (s * 1.76, 3.3), (s * 1.76, 2.9)], -.3, .3, marb)
box(0, 0, 5.8, .34, .62, .4, marb); done('Span', .015, clip=(-2, 2, -.35, .35, 2.2, 6))
# The sluice: a stone pedestal and its bronze wheel (a separate piece: it turns).
box(0, 0, .12, .9, .6, .24, tide); box(0, -.03, .75, .56, .34, 1.1, port); box(0, 0, 1.36, .7, .46, .14, marb)
for s in (-1, 1): tube([(s * .3, -.05, .2, .035), (s * .3, -.05, 1.3, .035)], verd, n=6)
done('SluiceBase', .012)
tube([(.42 * cos(t), 0, .42 * sin(t), .04) for t in [k * pi / 12 for k in range(25)]], verd, n=7)
for k in range(3):
    a = k * pi / 3; tube([(-.42 * cos(a), 0, -.42 * sin(a), .025), (.42 * cos(a), 0, .42 * sin(a), .025)], verd, n=6)
tube([(0, -.2, 0, .07), (0, .1, 0, .07)], silver, n=8); done('SluiceWheel', 0)

# ---- What the traps are made of ----------------------------------------------------------------------------------------
# Floodgate: a gate-tower standing out from the wall (its foot at y 0), a black throat behind the grating, the works above it.
def ring(x, z, r, y, w, m, n=20, sides=6): tube([(x + r * cos(t), y, z + r * sin(t), w) for t in [k * 2 * pi / n for k in range(n + 1)]], m, n=sides)
box(0, .035, 1.2, 2.3, .07, 2.4, slate)
for s in (-1, 1):
    box(s * 1.3, .17, 1.15, .42, .34, 2.3, tide); box(s * 1.3, .2, .18, .56, .46, .36, port)
    lathe(s * 1.12, .32, [(.36, .11), (.46, .07), (1.62, .07), (1.7, .13), (1.8, .13)], marb, 8)
spandrel(1.1, 1.72, .72, 1.51, 2.66, 0, .33, tide); moulding(1.13, 1.72, .78, .33, .15, .12, marb)
box(0, .19, 2.72, 3.16, .46, .16, marb); box(0, .15, 3.5, 2.7, .3, 1.42, port); box(0, .2, 4.28, 2.96, .42, .16, marb)
for s in (-1, 1): lathe(s * 1.2, .16, [(4.34, .13), (4.44, .16), (4.6, .08), (4.95, .015)], marb, 8)
ring(0, 3.5, .5, .36, .045, verd); ring(0, 3.5, .17, .36, .05, verd, 12)
for k in range(10): a = k * pi / 5; tube([(.17 * cos(a), .36, 3.5 + .17 * sin(a), .028), (.5 * cos(a), .36, 3.5 + .5 * sin(a), .028)], verd, n=5); box(.56 * cos(a), .36, 3.5 + .56 * sin(a), .1, .07, .12, verd)
for s in (-1, 1): tube([(s * .86, .34, 2.82, .03), (s * .86, .34, 3.3, .03), (s * .52, .36, 3.62, .03)], silver, n=5)
box(0, .33, 2.3, .3, .14, .46, marb); box(0, .41, 2.32, .07, .05, .3, silver); box(0, .41, 2.38, .2, .05, .07, silver)
crust(26, (-1.45, 1.45), .33, (.06, .95)); done('Floodgate', .014, clip=(-1.58, 1.58, 0, .5, 0, 5))
for i in range(7):
    x = (i - 3) * .32; lathe(x, 0, [(0, .008), (.13, .042), (2.12, .036)], verd, 7)
for z in (.36, 1.0, 1.64, 2.08): box(0, 0, z, 2.12, .055, .085, verd)
for i in range(7):
    for z in (.36, 1.0, 1.64): box((i - 3) * .32, .035, z, .1, .04, .1, silver, .785)
for _ in range(16): x = R(-1, 1); lathe(x, .03, [(z := R(.05, .7), .01), (z + .05, R(.03, .07)), (z + .11, .02)], random.choice([barn, barn, algae]), 6)
for i in range(6): x = R(-.95, .95); tube([(x, .05, 1.02, .03, .01), (x + R(-.05, .05), .08, .7, .04, .01), (x + R(-.08, .08), .07, R(.2, .45), .006, .005)], kelp, n=5)
done('FloodgateLeaf', .004)
# Toll wire: a wrought post whose arm reaches to +x, an eye for the wire, and the small bell that hangs from it.
lathe(0, 0, [(0, .17), (.05, .17), (.09, .06), (.3, .034), (.36, .05), (.42, .034), (1.5, .03), (1.56, .05), (1.62, .03), (1.76, .004)], verd, 8)
tube([(0, 0, 1.5, .02), (.14, 0, 1.6, .02), (.3, 0, 1.57, .018), (.36, 0, 1.52, .012)], verd, n=6)
tube([(.02, 0, 1.24, .014), (.13, 0, 1.3, .014), (.2, 0, 1.44, .012), (.16, 0, 1.52, .01), (.1, 0, 1.47, .01)], verd, n=6)
ring(.06, .36, .035, 0, .012, silver, 10, 5); crust(4, (-.1, .1), 0, (.02, .06)); done('TollPost', .003)
lathe(0, 0, [(-.30, .155), (-.27, .15), (-.21, .115), (-.10, .085), (-.045, .07), (-.02, .03), (0, .012)], verd, 16); lathe(0, 0, [(-.285, .142), (-.27, .148), (-.262, .148)], silver, 16)
ring(0, .012, .022, 0, .008, silver, 10, 5); lathe(0, 0, [(-.36, .008), (-.345, .032), (-.31, .03), (-.29, .008), (-.08, .006)], silver, 7); done('TollBell', .002)
# Undertow: a drain in a basin's floor, a hole at its heart, and every weed near it combed in.
tube([(.86 * cos(t), .86 * sin(t), .035, .085, .06) for t in [k * pi / 16 for k in range(33)]], verd, n=7)
tube([(.24 * cos(t), .24 * sin(t), .05, .045) for t in [k * pi / 8 for k in range(17)]], verd, n=6)
for k in range(12): a = k * pi / 6; tube([(.24 * cos(a), .24 * sin(a), .05, .032), (.84 * cos(a + .3), .84 * sin(a + .3), .04, .03)], verd, n=6)
lathe(0, 0, [(.004, .8), (.008, .78)], slate, 24)
for k in range(8):
    a = k * pi / 4 + .2; box(1.08 * cos(a), 1.08 * sin(a), .012, .42, .3, .05, tide, 0, a + pi / 2)
for k in range(22):
    a = k * 2 * pi / 22 + R(-.1, .1); r0 = R(1.05, 1.5); r1 = R(.35, .75); t = a + .55
    tube([(r0 * cos(a), r0 * sin(a), .03, .045, .012), ((r0 + r1) * .5 * cos(a + .22), (r0 + r1) * .5 * sin(a + .22), .10, .055, .012), (r1 * cos(t), r1 * sin(t), .075, .012, .006)], random.choice([kelp, kelp, algae]), n=5)
crust(14, (-1.2, 1.2), 0, (0, .05)); done('Undertow', .004, clip=(-1.55, 1.55, -1.55, 1.55, 0, .3))
# Censer: a bowl on three chains, its lid cut through with pointed lights over the coals. Hangs from (0, 0, .62).
lathe(0, 0, [(-.46, .02), (-.42, .10), (-.38, .06), (-.35, .13), (-.24, .27), (-.10, .345), (0, .36), (.03, .39), (.06, .36)], verd, 18)
lathe(0, 0, [(-.05, .30), (.05, .28), (.09, .12)], flame, 12)
for k in range(9):
    a = k * 2 * pi / 9; c, s_ = cos(a), sin(a); tube([(.35 * c, .35 * s_, .05, .024), (.33 * c, .33 * s_, .18, .02), (.24 * c, .24 * s_, .32, .02), (.10 * c, .10 * s_, .44, .02)], verd, n=6)
    b_ = a + pi / 9; tube([(.34 * cos(b_), .34 * sin(b_), .2, .016), (.33 * c, .33 * s_, .27, .012)], silver, n=5); tube([(.34 * cos(b_), .34 * sin(b_), .2, .016), (.33 * cos(a + 2 * pi / 9), .33 * sin(a + 2 * pi / 9), .27, .012)], silver, n=5)
lathe(0, 0, [(.42, .12), (.46, .13), (.5, .07), (.55, .04), (.6, .06), (.64, .01)], silver, 12); ring(0, .66, .05, 0, .014, silver, 12, 5)
for k in range(3):
    a = k * 2 * pi / 3 + .4; pts_ = [(.40 * cos(a), .40 * sin(a), .02), (.36 * cos(a), .36 * sin(a), .22), (.2 * cos(a), .2 * sin(a), .46), (.05 * cos(a), .05 * sin(a), .64)]
    tube([(*p_, .014) for p_ in pts_], silver, n=5); ball((.41 * cos(a), .41 * sin(a), .03), (.035, .035, .035), silver, n=8)
done('Censer', .003)
# The stand its haul chain is made fast to.
box(0, 0, .06, .62, .46, .12, tide); lathe(0, 0, [(.1, .13), (.2, .07), (.86, .055), (.92, .1), (1.0, .1), (1.06, .05), (1.2, .012)], verd, 10)
ring(0, .9, .17, .1, .024, verd, 16); tube([(0, -.04, .9, .035), (0, .15, .9, .035)], silver, n=7)
for k in range(5): tube([(.085 * cos(t), .085 * sin(t) , .55 + k * .045 + .0045 * i, .013) for i, t in enumerate([j * pi / 5 for j in range(11)])], silver, n=5)
crust(6, (-.25, .25), .2, (.02, .1)); done('CenserStand', .006)
# Shatterglass: a single light out of its window, 1.6 x 2.6 m, sprung from its leading; and what is left of it afterwards.
def screen(burst):
    box(0, 0, .07, 1.72, .3, .14, marb)
    for s in (-1, 1): box(s * .8, 0, .95, .1, .14, 1.75, port); lathe(s * .8, .07, [(.14, .05), (1.8, .04)], marb, 6)
    moulding(.8, 1.8, .82, 0, .12, .16, port, 6)
    cols, rows = 5, 8; tint = random.Random(41)
    head = lambda x: 1.8 + .82 * max(0., 1 - abs(x) / .78) ** .62
    for j in range(rows):
        for i in range(cols):
            x0, x1 = -.74 + i * .296, -.74 + (i + 1) * .296; z0 = .16 + j * .3; z1 = min(z0 + .3, head((x0 + x1) / 2) - .05)
            if z1 - z0 < .06: continue
            edge = i in (0, cols - 1) or j == 0 or z1 < z0 + .295; g = gy if (i - 2) ** 2 + (j - 4.2) ** 2 < 1.4 else glass[(i * 5 + j * 3 + tint.randrange(2)) % 3]
            if not burst: prism([(x0 + .012, z0 + .012), (x1 - .012, z0 + .012), (x1 - .012, z1 - .012), (x0 + .012, z1 - .012)], -.012, .012, g)
            elif edge and tint.random() < .8:   # a splinter still held by its corner
                cx = x0 if i == 0 or (i < cols - 1 and tint.random() < .5) else x1; d = 1 if cx == x0 else -1; h_ = tint.uniform(.12, .28)
                prism(sorted([(cx, z0), (cx + d * tint.uniform(.08, .26), z0 + .01), (cx, z0 + h_)], key=lambda p: 0) if d > 0 else [(cx, z0), (cx, z0 + h_), (cx + d * tint.uniform(.08, .26), z0 + .01)], -.01, .01, g)
    if not burst:
        for i in range(1, cols): x = -.74 + i * .296; tube([(x + (.02 if k % 3 == i % 3 else 0), .016, .16 + (head(x) - .2) * k / 7, .011) for k in range(8)], slate, n=5)
        for j in range(1, rows): z = .16 + j * .3; w = .74 if z < 1.85 else .74 * max(.1, 1 - ((z - 1.8) / .82) ** 1.6); tube([(-w, .016, z, .011), (0, .016, z + (.012 if j % 2 else -.01), .011), (w, .016, z, .011)], slate, n=5)
        # The leading has split here, and light comes through the crack.
        tube([(-.5, .02, .62, .006), (-.28, .024, .95, .009), (-.31, .024, 1.22, .008), (.02, .024, 1.5, .01), (.12, .024, 1.86, .006)], silver, n=5); tube([(-.31, .024, 1.22, .007), (-.52, .02, 1.4, .004)], silver, n=5); tube([(.02, .024, 1.5, .007), (.36, .02, 1.38, .004)], silver, n=5)
    else:
        for i, x in enumerate((-.44, -.15, .15, .44)): tube([(x, .016, .16, .011), (x + R(-.05, .05), .05, .16 + R(.2, .7), .009), (x + R(-.14, .14), .16, .16 + R(.5, 1.0), .004)], slate, n=5)
        for _ in range(9): x = R(-.6, .6); box(x, R(.02, .3), .15 + R(0, .02), R(.06, .16), .01, R(.05, .12), random.choice(glass), R(1.2, 1.6), R(0, 3))
screen(False); done('Screen', .004); screen(True); done('ScreenBroken', .003)

apply_all()
b.ops.object.select_all(action='SELECT')
b.ops.export_scene.fbx(filepath=os.path.join(here, 'Cathedral.fbx'), object_types={'MESH'}, bake_space_transform=True, add_leaf_bones=False, bake_anim=False, apply_scale_options='FBX_SCALE_ALL')
for o in models: print('KIT', o.name, 'x %.2f..%.2f y %.2f..%.2f z %.2f..%.2f' % tuple(f(v.co[i] for v in o.data.vertices) for i in range(3) for f in (min, max)), sum(len(p.vertices) - 2 for p in o.data.polygons))
