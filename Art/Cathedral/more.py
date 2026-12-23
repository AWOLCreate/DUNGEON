# The Drowned Cathedral's second kit: what the tide lifts and shuts, the ringing floor, the rose window, what the two rare
# creatures wear, and the dungeon's own chest and rune stone (those two are used in every destination: DungeonFixtures).
# Run after textures.py, from the project root:
#   blender -b --factory-startup -P Art/Cathedral/more.py -- .        (add 'gray' for Additions-gray.png: form only)
# Writes Additions.fbx and Additions.png beside this file. CathedralBuild.Import brings the FBX in with the first kit's.
# Blender x right, y = Unity z, z up. Everything here looks to +y.
import os, random
here = os.path.dirname(os.path.abspath(__file__))
exec(compile(open(os.path.join(here, 'kit.py')).read().split('# ---- Shell ---')[0], 'kit', 'exec'))
random.seed(4127)
wood, iron, brass, bone_, scale_ = [palette[k] for k in ('Chestwood', 'Chestiron', 'Chestbrass', 'Fishbone', 'Eelfin')]

def ring(x, z, r, y, w, m, n=24, sides=6): tube([(x + r * cos(t), y, z + r * sin(t), w) for t in [k * 2 * pi / n for k in range(n + 1)]], m, n=sides)
def hoop(x, y, z, r, w, m, n=24, sides=6, h=None): tube([(x + r * cos(t), y + r * sin(t), z, h or w, w) for t in [k * 2 * pi / n for k in range(n + 1)]], m, n=sides)
def sheet(pts, x0, x1, m):
    """A (y, z) outline pushed along x."""
    n = len(pts); v = [(x0, y, z) for y, z in pts] + [(x1, y, z) for y, z in pts]
    return geo('Cut', v, [tuple(range(n)), tuple(reversed(range(n, 2 * n)))] + [(i, n + i, n + (i + 1) % n, (i + 1) % n) for i in range(n)], m)

_done2 = done
def done(label, bevel=.01, **k):
    o = _done2(label, bevel, **k)
    for q in [o] + [x for x in sc.objects if x.name == label + '_LOD1']:      # round things round, cut things cut
        for p in q.data.polygons: p.use_smooth = True
        q.data.set_sharp_from_angle(angle=radians(38))
    return o

# ---- The chest --------------------------------------------------------------------------------------------------------
# A travelling coffer: planked, bound in iron, a low vaulted lid. The body stands on the floor; the lid turns about its back edge.
W, D, T_ = 1.16, .76, .045
for k in range(3):        # planks, front and back, the joints open by a hair
    z = .105 + k * .175
    for s in (-1, 1): box(0, s * (D / 2 - T_ / 2), z, W - .02, T_, .169, wood)
for k in range(3):
    for s in (-1, 1): box(s * (W / 2 - T_ / 2), 0, .105 + k * .175, T_, D - .1, .169, wood)
box(0, 0, .05, W - .06, D - .06, .06, wood)
for s in (-1, 1):         # skids
    box(s * .4, 0, .02, .12, D + .02, .04, iron)
for z in (.045, .575):    # the iron frame, foot and rim
    for s in (-1, 1):
        box(0, s * (D / 2 + .004), z, W + .022, .018, .055, iron); box(s * (W / 2 + .004), 0, z, .018, D + .022, .055, iron)
for a in (-1, 1):
    for c in (-1, 1):     # corners
        box(a * (W / 2 - .028), c * (D / 2 + .009), .31, .074, .016, .5, iron); box(a * (W / 2 + .009), c * (D / 2 - .028), .31, .016, .074, .5, iron)
        for z in (.12, .31, .5): ball((a * (W / 2 - .028), c * (D / 2 + .018), z), (.013, .010, .013), brass, n=8)
for a in (-1, 1):         # two straps up the front and back, on to the lid
    for c in (-1, 1):
        box(a * .30, c * (D / 2 + .007), .31, .075, .016, .5, iron)
        for z in (.12, .31, .5): ball((a * .30, c * (D / 2 + .016), z), (.013, .010, .013), brass, n=8)
    # a drop handle at each end
    x = a * (W / 2 + .012)
    for y in (-.13, .13): box(x, y, .40, .03, .05, .07, iron)
    tube([(x + a * .025, -.13, .395, .012), (x + a * .040, -.12, .33, .013), (x + a * .043, -.06, .295, .014), (x + a * .043, .06, .295, .014), (x + a * .040, .12, .33, .013), (x + a * .025, .13, .395, .012)], iron, n=8)
done('ChestBody', .005)
prof = [(-.385, 0), (-.385, .17)] + [(-.385 * cos(t), .17 + .125 * sin(t)) for t in [k * pi / 8 for k in range(1, 8)]] + [(.385, .17), (.385, 0)]
def lidpt(u, out=0):
    """Round the lid's outline from the front foot over the top to the back: 0..1, 'out' metres proud of it."""
    pts = [(p[0] + .385, p[1]) for p in reversed(prof)]; L = [0]
    for p, q in zip(pts, pts[1:]): L.append(L[-1] + ((p[0] - q[0]) ** 2 + (p[1] - q[1]) ** 2) ** .5)
    s = u * L[-1]; i = next((k for k in range(1, len(L)) if s <= L[k] + 1e-9), len(L) - 1); f = (s - L[i - 1]) / (L[i] - L[i - 1])
    p, q = pts[i - 1], pts[i]; dy, dz = q[0] - p[0], q[1] - p[1]; l = (dy * dy + dz * dz) ** .5
    return p[0] + dy * f + dz / l * out, p[1] + dz * f - dy / l * out
def rib(x, wide, out, m, u0=0., u1=1., n=30):
    v = []; f = []
    for i in range(n + 1):
        u = u0 + (u1 - u0) * i / n
        for o in (-.012, out):
            y, z = lidpt(u, o)
            for s in (-1, 1): v.append((x + s * wide / 2, y, z))
    for i in range(n): a = i * 4; f += [(a + 2, a + 3, a + 7, a + 6), (a, a + 4, a + 5, a + 1), (a, a + 2, a + 6, a + 4), (a + 1, a + 5, a + 7, a + 3)]
    f += [(0, 1, 3, 2), (n * 4, n * 4 + 2, n * 4 + 3, n * 4 + 1)]
    return geo('Cut', v, f, m)
n = 9                       # staves over the vault, each a flat plank
for i in range(n): u0, u1 = i / n + .004, (i + 1) / n - .004; rib(0, W - .02, .0, wood, u0, u1, 2)
for s in (-1, 1): sheet([(y + .385, z) for y, z in prof], s * (W / 2 - .05), s * (W / 2 - .008), wood)
for s in (-1, 1): rib(s * (W / 2 - .03), .078, .013, iron); rib(s * .30, .075, .013, iron)
for s in (-1, 1):
    for x in (W / 2 - .03, .30):
        for u in (.05, .22, .36, .5, .64, .78, .95): y, z = lidpt(u, .014); ball((s * x, y, z), (.013, .013, .011), brass, n=8)
box(0, .77 + .002, .025, W + .02, .012, .05, iron)
for s in (-1, 1): box(s * (W / 2 + .004), .385, .025, .018, D + .02, .05, iron)
done('ChestLid', .004)
# Its lock, a piece of its own: a Mimic wears the chest but keeps a lock of its own.
box(0, .780, .09, .21, .022, .17, iron); box(0, .795, .095, .15, .02, .12, brass)
ball((0, .807, .115), (.017, .006, .017), iron, n=10); prism([(-.007, .065), (.007, .065), (.012, .108), (-.012, .108)], .801, .8125, iron)
for a in (-1, 1):
    for c in (.035, .148): ball((a * .088, .794, c), (.010, .008, .010), brass, n=8)
box(0, .790, -.035, .075, .02, .10, iron); done('ChestLock', .003)
# The Mimic's: a slit with an ember behind it where the keyhole would be, a tongue of iron that has no hasp, and two tooth tips at the lid's corners.
box(0, .780, .09, .21, .022, .17, iron); box(0, .795, .095, .15, .02, .12, brass)
ball((0, .802, .098), (.012, .006, .046), iron, n=10); ball((0, .8065, .100), (.005, .003, .017), flame, n=8)
for a in (-1, 1):
    for c in (.035, .148): ball((a * .088, .794, c), (.010, .008, .010), brass, n=8)
    tube([(a * .530, .755, .004, .015), (a * .545, .785, .000, .010), (a * .556, .806, -.014, .001)], bone_, n=7)
done('MimicLock', .002)

# ---- The rune stone ----------------------------------------------------------------------------------------------------
# A round slab let into the paving, cut with two rings and eight letters. The cuts are a piece of their own: they are what burns.
SEG = 48
def band(r0, r1, z, m, a0=0., a1=2 * pi, n=SEG, base=None):
    v, f = [], []
    for i in range(n + 1):
        t = a0 + (a1 - a0) * i / n
        for r in (r0, r1): v.append((r * cos(t), r * sin(t), z)); v.append((r * cos(t), r * sin(t), z - .012 if base is None else base))
    for i in range(n): a = i * 4; f += [(a, a + 2, a + 6, a + 4), (a + 1, a + 5, a + 7, a + 3), (a, a + 4, a + 5, a + 1), (a + 2, a + 3, a + 7, a + 6)]
    if a1 - a0 < 2 * pi - .01: f += [(0, 1, 3, 2), (n * 4, n * 4 + 2, n * 4 + 3, n * 4 + 1)]
    return geo('Cut', v, f, m)
for k in range(8):          # eight wedges round a middle stone, joints open
    a = k * pi / 4; band(.40, 1.185, .030 + (.004 if k % 3 == 0 else 0), slate, a + .010, a + pi / 4 - .010, 10, -.03)
lathe(0, 0, [(-.03, .385), (.026, .385), (.034, .365), (.034, .02)], slate, 40)
band(1.19, 1.27, .038, silver, n=64, base=-.03); band(.386, .399, .030, silver, base=-.03)
done('RuneStone', .004)
band(1.015, 1.045, .0385, flame); band(.60, .622, .0385, flame); band(.285, .300, .0385, flame, n=36)
def stroke(p, q, w=.019, z=.0385):
    p, q = V((*p, z)), V((*q, z)); d = (q - p).normalized(); s = V((-d.y, d.x, 0)) * w / 2; p -= d * w * .3; q += d * w * .3
    c = [p - s, p + s, q + s, q - s]; geo('Cut', [tuple(x) for x in c] + [(x.x, x.y, z - .008) for x in c], [(3, 2, 1, 0), (4, 5, 6, 7)] + [(i, (i + 1) % 4, 4 + (i + 1) % 4, 4 + i) for i in range(4)], flame)
LETTERS = [[((0, -1), (0, 1)), ((0, 1), (.7, .35)), ((0, .3), (.7, -.35))], [((-.5, -1), (-.5, 1)), ((-.5, 1), (.5, .2)), ((.5, .2), (.5, -1))], [((0, -1), (0, 1)), ((-.6, .3), (0, 1)), ((.6, .3), (0, 1))],
           [((-.5, -1), (-.5, 1)), ((.5, -1), (.5, 1)), ((-.5, .4), (.5, -.4))], [((-.5, -1), (.5, 0)), ((.5, 0), (-.5, 1)), ((-.5, 1), (-.5, -1))], [((0, -1), (0, 1)), ((-.55, .55), (.55, -.05))],
           [((-.5, 1), (.5, .3)), ((.5, .3), (-.5, -.3)), ((-.5, -.3), (.5, -1))], [((-.55, -1), (.55, 1)), ((.55, -1), (-.55, 1))]]
for k, L in enumerate(LETTERS):
    a = k * pi / 4 + pi / 8; o = V((cos(a), sin(a))); t = V((-o.y, o.x)); c = o * .815; f_ = lambda p: tuple(c + t * p[0] * .105 + o * p[1] * .115)
    for p, q in L: stroke(f_(p), f_(q))
for k in range(8):
    a = k * pi / 4; o = V((cos(a), sin(a))); stroke(tuple(o * .64), tuple(o * .70), .026); stroke(tuple(o * .96), tuple(o * 1.0), .026)
for k in range(4):          # an eye in the middle, four lashes
    a = k * pi / 2 + pi / 4; o = V((cos(a), sin(a))); stroke(tuple(o * .32), tuple(o * .56), .016)
band(.10, .125, .0465, flame, n=24, base=.034); lathe(0, 0, [(.034, .045), (.044, .04), (.047, .015)], flame, 16)
done('RuneCuts', 0)

# ---- What the tide lifts and shuts ---------------------------------------------------------------------------------------
# A gate for a passage, 4 x 5 m, that slides up into the arch: bars like reeds, two rows of wrought waves, a drowned face for a boss.
for i in range(11):
    x = (i - 5) * .37; h = 4.98
    lathe(x, 0, [(.02, .006), (.17, .046), (h, .040)], verd, 8)
    for z in (1.02, 2.42, 3.82): lathe(x, 0, [(z - .05, .045), (z, .066), (z + .05, .045)], silver, 8)
for z in (.42, 1.72, 3.12, 4.62): box(0, 0, z, 3.96, .075, .115, verd)
for z in (1.02, 3.82):
    for s in (-1, 1): tube([(-1.95 + 3.9 * k / 48, s * .055, z + .13 * sin(k / 48 * 2 * pi * 5 + (0 if s > 0 else pi)), .020) for k in range(49)], verd, n=6)
for s in (-1, 1): box(s * 1.96, 0, 2.5, .08, .14, 4.96, verd)
lathe(0, 0, [(-.05, .01), (.0, .40), (.06, .42), (.09, .36), (.10, .02)], verd, 28)
boss = parts[-1]
for v in boss.data.vertices: v.co = V((v.co.x, v.co.z * 1.4, v.co.y + 2.42))
both_ = boss.copy(); both_.data = boss.data.copy(); sc.collection.objects.link(both_); parts.append(both_)
for v in both_.data.vertices: v.co.y = -v.co.y
for s in (-1, 1):
    for k in range(9):      # a scallop, ribbed
        a = radians(20 + 17.5 * k); tube([(0, s * .15, 2.19, .020), (.18 * cos(a), s * .175, 2.24 + .17 * sin(a), .026), (.33 * cos(a), s * .15, 2.24 + .36 * sin(a), .018)], silver, n=7)
crust(26, (-1.8, 1.8), .05, (.05, .7), face=1); crust(16, (-1.8, 1.8), -.05, (.05, .7))
done('TideGate', .005, clip=(-2, 2, -.3, .3, 0, 5))
# The gauge beside it: a stone post with a slot, a silver rule, and rails for the float. The ring marks where the gate moves.
box(0, 0, .11, .62, .5, .22, tide); box(0, 0, .30, .5, .4, .16, port); box(0, -.10, 1.40, .40, .16, 2.1, port); box(0, 0, 2.50, .54, .42, .14, marb); lathe(0, 0, [(2.56, .20), (2.64, .22), (2.74, .10), (2.92, .012)], verd, 14)
for s in (-1, 1): box(s * .165, .03, 1.40, .07, .12, 2.1, marb); lathe(s * .095, .07, [(.38, .012), (2.43, .012)], silver, 8)
box(0, -.012, 1.40, .26, .02, 2.06, slate)
for k in range(19): z = .47 + k * .104; box(.0 if k % 3 == 0 else -.055, .001, z, .15 if k % 3 == 0 else .06, .012, .010, silver)
crust(10, (-.25, .25), .2, (.02, .35)); done('TideGauge', .008)
lathe(0, .07, [(-.115, .01), (-.10, .055), (-.05, .092), (0, .102), (.05, .092), (.10, .055), (.115, .01)], flame, 18)
for z in (-.055, .055): hoop(0, .07, z, .092, .010, brass, 20, 6)
hoop(0, .07, 0, .104, .011, brass, 22, 6); lathe(0, .07, [(.11, .02), (.15, .016), (.16, .004)], brass, 8); done('GaugeFloat', 0)
for s in (-1, 1): box(s * .165, .098, 0, .09, .03, .075, brass)
tube([(-.17, .12, 0, .014), (-.10, .178, 0, .014), (0, .195, 0, .014), (.10, .178, 0, .014), (.17, .12, 0, .014)], brass, n=8); done('GaugeRing', .003)

# The bier: a shallow boat with a reliquary built into it, moored at two posts. It lies on the bottom at the ebb and rides up with the flood.
sect = []
for i in range(13):
    u = i / 12 * 2 - 1; w = .50 * (1 - abs(u) ** 3.2) + .012; sheer = .20 * u * u
    sect.append([(u * 1.12, y_, z_) for y_, z_ in [(-w, .34 + sheer), (-w * .93, .17 + sheer * .7), (-w * .55, .035 + sheer * .4), (0, .0 + sheer * .3), (w * .55, .035 + sheer * .4), (w * .93, .17 + sheer * .7), (w, .34 + sheer)]])
for inner in (0, 1):
    v = [((x, y * (1 - .09 * inner), z + .035 * inner) if inner else (x, y, z)) for s_ in sect for x, y, z in s_]; m_ = 7
    geo('Cut', v, [((i * m_ + j), (i * m_ + j + 1), ((i + 1) * m_ + j + 1), ((i + 1) * m_ + j)) if not inner else ((i * m_ + j), ((i + 1) * m_ + j), ((i + 1) * m_ + j + 1), (i * m_ + j + 1)) for i in range(12) for j in range(6)], oak)
for j, r in ((0, .030), (6, .030), (3, .034)): tube([(*s_[j], r) for s_ in sect], verd, n=8)
for i in (3, 6, 9): tube([(p[0], p[1] * 1.012, p[2] - .004, .020) for p in sect[i]], verd, n=6)
for s in (-1, 1):           # stem and stern curl over a light
    tube([(s * 1.10, 0, .24, .045), (s * 1.24, 0, .44, .040), (s * 1.27, 0, .66, .032), (s * 1.18, 0, .80, .026), (s * 1.08, 0, .80, .020), (s * 1.07, 0, .74, .014)], verd, n=9)
    lathe(s * 1.075, 0, [(.52, .012), (.54, .05), (.60, .062), (.66, .05), (.70, .012)], flame, 12)
    for k in range(4): a = k * pi / 2 + pi / 4; tube([(s * 1.075 + .03 * cos(a), .03 * sin(a), .52, .007), (s * 1.075 + .066 * cos(a), .066 * sin(a), .60, .007), (s * 1.075 + .02 * cos(a), .02 * sin(a), .71, .007)], verd, n=5)
box(0, 0, .16, 1.30, .62, .12, oak); box(0, 0, .33, 1.18, .54, .26, marb)
for s in (-1, 1):
    for x in (-.42, -.14, .14, .42): moulding(.085, .33, .085, s * .272, .024, .022, silver, 5)
    pass
for x in (-.42, -.14, .14, .42):
    for p_ in parts[-1:]: pass
box(0, 0, .475, 1.24, .60, .04, silver); done('Bier', .005)
roof = [(-.31, 0), (-.31, .05), (-.02, .25), (.02, .25), (.31, .05), (.31, 0)]
sheet([(y + .31, z) for y, z in roof], -.62, .62, verd)
for x in (-.62, -.31, 0, .31, .62): sheet([(y * 1.03 + .31, z * 1.03 + .002) for y, z in roof], x - .022, x + .022, silver)
tube([(-.66, .31, .262, .016), (.66, .31, .262, .016)], silver, n=8)
for s in (-1, 1): lathe(s * .66, .31, [(.23, .02), (.26, .038), (.30, .022), (.36, .004)], silver, 9)
for x in (-.465, -.155, .155, .465): lathe(x, .31, [(.262, .018), (.30, .010), (.34, .003)], silver, 7)
done('BierLid', .004)

# ---- The ringing floor -------------------------------------------------------------------------------------------------
# A bell of its own: crown at 0, mouth 1 below, .92 across; and the frame it swings in, 2.6 m high.
prof_ = [(0, .01), (-.02, .13), (-.06, .20), (-.14, .235), (-.42, .265), (-.66, .305), (-.82, .365), (-.93, .435), (-.985, .46), (-1.0, .452), (-1.0, .42), (-.93, .385), (-.80, .32), (-.60, .265), (-.20, .20), (-.10, .10)]
lathe(0, 0, prof_, brass, 36)
for z, r, w in ((-.115, .232, .012), (-.16, .242, .008), (-.70, .322, .010), (-.745, .337, .010), (-.955, .452, .013)): hoop(0, 0, z, r, w, brass, 36, 6)
for k in range(8):          # saints' heads round the waist, as plain roundels
    a = k * pi / 4; ball((.283 * cos(a), .283 * sin(a), -.44), (.036, .036, .048), brass, n=9)
for k in range(3): a = k * pi / 3; tube([(.12 * cos(a), .12 * sin(a), -.03, .026), (.10 * cos(a), .10 * sin(a), .075, .024), (0, 0, .11, .026), (-.10 * cos(a), -.10 * sin(a), .075, .024), (-.12 * cos(a), -.12 * sin(a), -.03, .026)], brass, n=7)
done('ChoirBell', .0)
lathe(0, 0, [(-1.10, .012), (-1.075, .06), (-1.02, .07), (-.97, .035), (-.20, .020), (-.14, .03)], iron, 12); done('Clapper', 0)
for s in (-1, 1):
    box(s * .98, 0, .10, .34, 1.02, .20, tide); box(s * .98, 0, 1.40, .17, .20, 2.42, oak)
    for c in (-1, 1):
        q0 = V((s * .98, c * .43, .20)); q1 = V((s * .98, c * .07, 1.62)); d_ = q1 - q0; o_ = box(0, 0, 0, .13, .11, d_.length, oak); a_ = d_.to_track_quat('Z', 'X'); mid_ = (q0 + q1) / 2
        for v in o_.data.vertices: v.co = a_ @ v.co + mid_
    for z in (.28, 1.62, 2.44): box(s * .98, 0, z, .21, .24, .07, iron)
    lathe(s * .98, 0, [(2.60, .10), (2.68, .11), (2.78, .05), (2.94, .008)], verd, 10)
box(0, 0, 2.52, 2.36, .24, .20, oak)
for x in (-.55, .55): box(x, 0, 2.52, .07, .27, .23, iron)
crust(12, (-1.1, 1.1), .3, (.03, .3)); done('BellFrame', .008)
# What the four bells unlock: a shrine with a door of four locks, one lamp over each.
box(0, 0, .10, 2.10, 1.22, .20, tide); box(0, 0, .26, 1.86, 1.02, .14, marb); box(0, -.03, .88, 1.62, .84, 1.12, port)
for s in (-1, 1):
    for y in (-.36, .40): lathe(s * .80, y, [(.33, .11), (.40, .075), (1.28, .07), (1.36, .12), (1.45, .12)], marb, 12)
    moulding(.24, .86, .26, .40, .05, .06, marb, 6)
box(0, 0, 1.50, 1.86, 1.02, .12, marb)
for x in (-.60, -.20, .20, .60): lathe(x, .30, [(1.55, .085), (1.58, .085), (1.60, .03), (1.66, .025), (1.69, .075), (1.76, .085)], brass, 14)
crust(10, (-.9, .9), .5, (.02, .3)); done('Ark', .008)
box(0, .0, 0, 1.30, .05, .92, verd)
for x in (-.62, 0, .62): box(x, .028, 0, .06, .02, .94, silver)
for z in (-.44, .44): box(0, .028, z, 1.30, .02, .06, silver)
for s in (-1, 1): lathe(0, 0, [(0, .17), (.02, .17), (.035, .12), (.05, .04)], silver, 22); o_ = parts[-1]; [setattr(v, 'co', V((v.co.x + s * .31, v.co.z + .02, v.co.y))) for v in o_.data.vertices]
done('ArkDoor', .004)
for _ in (0,): lathe(0, 0, [(0, .05), (.02, .066), (.07, .058), (.12, .026), (.17, .004)], flame, 12)
done('ArkLamp', 0)
# A bell-chamber come down: three great timbers and the iron that held them.
for x, y, z, L, a, t in [(-.4, .1, .24, 3.6, .25, -.09), (.35, -.35, .42, 3.0, -.5, .16), (.1, .45, .20, 2.4, 1.0, 0)]: box(x, y, z, L, .28, .30, oak, t, a); box(x + .8 * cos(a), y + .8 * sin(a), z - .8 * sin(t), .10, .32, .34, iron, t, a)
for i in range(5): s = R(.25, .5); box(R(-1.3, 1.3), R(-.7, .7), s * .3, s, s * .8, s * .7, random.choice([port, tide]), R(-.4, .4), R(0, 3))
crust(10, (-1.3, 1.3), -.3, (.05, .4)); done('Timbers', .012)

# ---- The rose --------------------------------------------------------------------------------------------------------------
# A round window 5.2 m across, its foot at z 0: twelve petals about an eye, twelve small lights outside them.
C, RO = 2.62, 2.42
def disc_(r, y0, y1, m, n=48, cx=0, cz=C): prism([(cx + r * cos(2 * pi * k / n), cz + r * sin(2 * pi * k / n)) for k in range(n)], y0, y1, m)
def wreath(r, w, y, d, m, n=48, cx=0, cz=C):
    for k in range(n):
        a0, a1 = 2 * pi * k / n, 2 * pi * (k + 1) / n
        prism([(cx + (r - w / 2) * cos(a0), cz + (r - w / 2) * sin(a0)), (cx + (r + w / 2) * cos(a0), cz + (r + w / 2) * sin(a0)), (cx + (r + w / 2) * cos(a1), cz + (r + w / 2) * sin(a1)), (cx + (r - w / 2) * cos(a1), cz + (r - w / 2) * sin(a1))], y - d / 2, y + d / 2, m)
disc_(2.44, -.02, .0, slate)
wreath(2.50, .24, .10, .30, port); wreath(2.36, .07, .13, .16, marb); wreath(.62, .11, .11, .18, port); wreath(1.80, .07, .10, .12, port)
for k in range(12):
    a = k * pi / 6; c_, s_ = cos(a), sin(a); P_ = lambda r, t: (r * cos(a + t), C + r * sin(a + t)); hues = [gb, gr, gb, gg][k % 4]
    for r0, r1, g in ((.70, 1.10, hues), (1.12, 1.48, gy if k % 2 else hues), (1.50, 1.755, hues)):
        prism([P_(r0, .05 / r0 * 1.2), P_(r1, .05 / r1 * 1.2), P_(r1, pi / 6 - .05 / r1 * 1.2), P_(r0, pi / 6 - .05 / r0 * 1.2)], .03, .06, g)
    prism([P_(.62, -.045 / .62), P_(2.38, -.030 / 2.38), P_(2.38, .030 / 2.38), P_(.62, .045 / .62)], .02, .17, port)
    am = a + pi / 12; cx, cz = 2.075 * cos(am), C + 2.075 * sin(am)
    disc_(.21, .03, .065, [gy, gr, gg, gb][k % 4], 16, cx, cz); wreath(.245, .055, .09, .11, marb, 16, cx, cz)
disc_(.55, .03, .06, gb, 24)
for k in range(8): a = k * pi / 4; prism([(.12 * cos(a - .3), C + .12 * sin(a - .3)), (.50 * cos(a), C + .50 * sin(a)), (.12 * cos(a + .3), C + .12 * sin(a + .3))], .06, .075, gy)
disc_(.15, .06, .095, gr, 16); done('Rose', .006)

# ---- What the rare ones wear ------------------------------------------------------------------------------------------------
# These stand where the creature stands (it looks to +y here); CathedralBuild hands them to CreatureVariants by the bone in the name.
# The Precentor: a crown of lit candles, a yoke across the shoulders with a bell at either end.
HZ = 1.645
hoop(0, .175, HZ, .135, .013, silver, 28, 6, .022); hoop(0, .175, HZ + .045, .140, .006, silver, 28, 5)
for k in range(9):
    a = k * 2 * pi / 9 + pi / 2; h = .19 - .05 * abs(((k + 4) % 9) - 4) / 4 if False else .10 + .09 * (.5 + .5 * cos(a - pi / 2)); x, y = .140 * cos(a), .175 + .140 * sin(a)
    lathe(x, y, [(HZ, .010), (HZ + .02, .022), (HZ + .035, .024)], silver, 10); lathe(x, y, [(HZ + .03, .0145), (HZ + .035 + h, .013)], tallow, 10); lathe(x, y, [(HZ + .035 + h, .002), (HZ + .06 + h, .011), (HZ + .105 + h, .001)], flame, 8)
done('PrecentorCrown__Head', .0)
tube([(-.56, .0, 1.37, .024), (-.30, -.02, 1.45, .034), (-.12, -.07, 1.475, .036), (.12, -.07, 1.475, .036), (.30, -.02, 1.45, .034), (.56, .0, 1.37, .024)], oak, n=10)
for s in (-1, 1):
    for x in (.18, .40): tube([(s * (x - .02), -.045, 1.462, .040), (s * (x + .02), -.03, 1.452, .040)], verd, n=10)
    for k in range(4): z = 1.345 - k * .036; tube([(s * .53 + (.012 * cos(t) if k % 2 else 0), (.0 if k % 2 else .012 * cos(t)), z + .022 * sin(t), .0045) for t in [j * pi / 5 for j in range(11)]], silver, n=5)
    lathe(s * .53, 0, [(1.205, .012), (1.198, .040), (1.17, .055), (1.08, .066), (1.03, .088), (1.005, .100), (1.0, .092), (1.03, .078), (1.08, .058)], brass, 20); lathe(s * .53, 0, [(.965, .006), (.98, .018), (1.0, .016), (1.03, .006)], iron, 8)
done('PrecentorYoke__Chest', .0)
# The old eel: a sail of spines down its back that stands clear of the water when it does not, and what men have left in it.
EH = .30
def sail(label, y0, y1, h0, h1, hm, n):
    pts_ = []
    for i in range(n + 1):
        u = i / n; y = y0 + (y1 - y0) * u; h = (h0 * (1 - u) + h1 * u) + hm * sin(pi * u); base = EH + .115
        pts_.append((y, base, h)); lean = -.10
        tube([(0, y, base - .04, .016), (0, y + lean * .4, base + h * .55, .011), (0, y + lean, base + h, .003)], bone_, n=7)
    v = []; f = []; m_ = 5
    for i in range(n * 4 + 1):
        t = i / 4; k = min(int(t), n - 1); w = t - k; y, base, h = [pts_[k][j] * (1 - w) + pts_[k + 1][j] * w for j in range(3)]; h *= .93 - .20 * sin(pi * w)
        for j in range(m_):
            q = j / (m_ - 1); lean = -.10 * q ** 1.5
            for s in (-1, 1): v.append((s * (.006 * (1 - q) + .0015), y + lean, base - .035 + (h + .035) * q))
    st = m_ * 2
    for i in range(n * 4):
        for j in range(m_ - 1): a = i * st + j * 2; f += [(a, a + 2, a + st + 2, a + st), (a + 1, a + st + 1, a + st + 3, a + 3)]
    geo('Cut', v, f, scale_); return done(label, 0)
sail('EelSailA__Coil0', .40, .10, .10, .20, .05, 4) if False else None
# It looks to +y here, so its back runs to -y: head end first.
sail('EelSailA__Coil0', .42, .17, .10, .27, .02, 3); sail('EelSailB__Coil1', .16, -.12, .27, .33, .02, 3); sail('EelSailC__Coil2', -.13, -.41, .33, .30, .02, 3); sail('EelSailD__Coil3', -.42, -.70, .30, .22, .02, 3); sail('EelSailE__Coil4', -.71, -.98, .22, .12, .01, 3)
# a broken trident, long since grown over
tube([(.05, -.02, EH + .06, .014), (.17, -.13, EH + .34, .014), (.26, -.21, EH + .55, .013)], oak, n=8); tube([(.05, -.02, EH + .06, .019), (.09, -.055, EH + .15, .019)], verd, n=8)
for _ in range(7): s = R(.016, .03); lathe(R(-.05, .09), R(-.12, .05), [(EH + .10, s), (EH + .125 + s * .3, s * .8), (EH + .14 + s, s * .35)], random.choice([barn, barn, coral]), 7)
done('EelSpear__Coil1', 0)
for s in (-1, 1):
    for k in range(4): y = .72 + k * .075; tube([(s * (.075 - .008 * k), y, EH + .115 - k * .006, .017), (s * (.12 - .01 * k), y - .035, EH + .17, .011), (s * (.15 - .012 * k), y - .10, EH + .215 - .01 * k, .002)], bone_, n=7)
done('EelCrown__Skull', 0)

apply_all()
# The game's front is the other way: everything here looks to +y, and Unity's +z is -y.
from mathutils import Matrix
half_turn = Matrix.Rotation(pi, 4, 'Z'); meshes = {o.data for o in sc.objects if o.type == 'MESH'}
for me in meshes: me.transform(half_turn)
b.ops.object.select_all(action='SELECT')
b.ops.export_scene.fbx(filepath=os.path.join(here, 'Additions.fbx'), object_types={'MESH'}, bake_space_transform=True, add_leaf_bones=False, bake_anim=False, apply_scale_options='FBX_SCALE_ALL')
for me in meshes: me.transform(half_turn)
for o in models: print('KIT', o.name, 'x %.2f..%.2f y %.2f..%.2f z %.2f..%.2f' % tuple(f(v.co[i] for v in o.data.vertices) for i in range(3) for f in (min, max)), sum(len(p.vertices) - 2 for p in o.data.polygons))
# ---- The sheet -----------------------------------------------------------------------------------------------------------
gray = 'gray' in sys.argv
for o in list(sc.objects):
    if o.name.endswith('_LOD1'): b.data.objects.remove(o)
if gray:
    g = b.data.materials.new('Clay'); g.use_nodes = True; g.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (.45, .45, .45, 1); g.node_tree.nodes['Principled BSDF'].inputs['Roughness'].default_value = .6
    for o in models:
        for i in range(len(o.data.materials)): o.data.materials[i] = g
sc.render.engine = 'CYCLES'; sc.cycles.device = 'CPU'; sc.cycles.samples = 24; sc.cycles.use_denoising = True; sc.cycles.max_bounces = 4
sc.render.film_transparent = False; sc.view_settings.view_transform = 'AgX'; sc.view_settings.exposure = .5
w = b.data.worlds.new('W'); w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.16, .17, .18, 1); sc.world = w
for rot, en in (((.85, 0, .6), 3.4), ((1.0, 0, -1.2), 1.2)):
    l = b.data.lights.new('S', 'SUN'); l.energy = en; l.angle = .05; o = b.data.objects.new('S', l); o.rotation_euler = rot; sc.collection.objects.link(o)
cam = b.data.objects.new('Cam', b.data.cameras.new('Cam')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.type = 'ORTHO'
BY = {o.name: o for o in models}
for o in models: o.hide_render = True
def look(name, groups, eye, at, wide, x=1000, y=800):
    for o in models: o.hide_render = True
    for k, loc in groups: BY[k].hide_render = False; BY[k].location = loc
    cam.location = V(at) + V(eye) * 20; cam.rotation_euler = (-V(eye)).to_track_quat('-Z', 'Y').to_euler(); cam.data.ortho_scale = wide
    sc.render.resolution_x, sc.render.resolution_y = x, y; sc.render.filepath = os.path.join(here, 'Inspection', ('gray-' if gray else 'add-') + name + '.png'); b.ops.render.render(write_still=True)
E3 = V((-.55, 1, .55)).normalized()
want = [a for a in sys.argv if a.startswith('only=')]; want = want[0][5:].split(',') if want else None
SH = {'chest': ([('ChestBody', (0, 0, 0)), ('ChestLid', (0, -.385, .60)), ('ChestLock', (0, -.385, .60))], E3, (0, 0, .42), 2.0),
      'rune': ([('RuneStone', (0, 0, 0)), ('RuneCuts', (0, 0, 0))], V((-.2, .6, 1)).normalized(), (0, 0, 0), 3.0),
      'gate': ([('TideGate', (0, 0, 0)), ('TideGauge', (2.8, .2, 0)), ('GaugeFloat', (2.8, .2, 1.1)), ('GaugeRing', (2.8, .2, 1.8))], V((-.3, 1, .12)).normalized(), (.6, 0, 2.5), 6.6),
      'bier': ([('Bier', (0, 0, 0)), ('BierLid', (0, -.31, .495))], E3, (0, 0, .4), 3.1),
      'bells': ([('BellFrame', (0, 0, 0)), ('ChoirBell', (0, 0, 2.32)), ('Clapper', (0, 0, 2.32)), ('Ark', (-3, 0, 0)), ('ArkDoor', (-3, .43, .87)), ('Timbers', (3.6, 0, 0))], V((-.3, 1, .3)).normalized(), (.2, 0, 1.3), 9.6),
      'rose': ([('Rose', (0, 0, 0))], V((-.25, 1, .05)).normalized(), (0, 0, 2.6), 6),
      'precentor': ([('PrecentorCrown__Head', (0, 0, 0)), ('PrecentorYoke__Chest', (0, 0, 0))], E3, (0, 0, 1.45), 1.7),
      'eel': ([(k, (0, 0, 0)) for k in ('EelSailA__Coil0', 'EelSailB__Coil1', 'EelSailC__Coil2', 'EelSailD__Coil3', 'EelSailE__Coil4', 'EelSpear__Coil1', 'EelCrown__Skull')], V((-1, .5, .35)).normalized(), (0, 0, .5), 2.4)}
for k, (g_, e_, at_, w_) in SH.items():
    if want is None or k in want: look(k, g_, e_, at_, w_)
