# The Foundry Sentinel: a blast furnace taught to stand guard. A brick-lined barrel hooped in cast iron, two chimneys, a slit for eyes, fists cast in
# one piece like steam hammers that it walks on. Three plates keep the fire in: breast and both shoulders. 2.6 m to the brow, 2.95 over the tall stack.
import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'forge'))
from parts import *
import mats
from walker import *
NAME = 'Sentinel'; B = {}
def bone(k, at, up=None): B[k] = (V(*at), up)
def pair(k, at, up):
    for q, sg in (('R', -1), ('L', 1)): B[k + q] = (V(*at) * (sg, 1, 1), up + q if up + q in B else up)
J = lambda k: B[k][0]
bone('Rig', (0, 0, 0)); bone('Croup', (0, .10, 1.16), 'Rig'); bone('Spine', (0, .0, 1.41), 'Croup'); bone('Withers', (0, -.11, 1.76), 'Spine'); bone('Core', (0, -.32, 1.84), 'Withers'); bone('Vent', (0, -.64, 1.82), 'Withers'); bone('PlateC', (0, -.60, 1.92), 'Withers'); bone('Nape', (0, -.24, 2.15), 'Withers'); bone('Skull', (0, -.34, 2.35), 'Nape')
pair('Haunch', (.30, .10, 1.16), 'Croup'); pair('Calf', (.35, .05, .61), 'Haunch'); pair('Heel', (.35, .15, .13), 'Calf')
pair('Yoke', (.36, -.12, 2.00), 'Withers'); pair('Plate', (.62, -.19, 2.25), 'Yoke'); pair('Shoulder', (.55, -.18, 2.05), 'Yoke'); pair('Fore', (.75, -.24, 1.45), 'Shoulder'); pair('Foot', (.80, -.39, .73), 'Fore'); pair('FistTip', (.80, -.41, .26), 'Foot')
S_, E_, W_, H_, K_, A_ = (J(k + 'L') for k in ('Shoulder', 'Fore', 'Foot', 'Haunch', 'Calf', 'Heel')); MOUTH = V(0, -.50, 1.84)
def axes(d, u=(1, 0, 0)): d = unit(d); x = np.asarray(u, float); x = unit(x - d * (x @ d)); return (x, np.cross(d, x), d)
def core(only=None):
    # What the iron is wrapped round: rammed brick and stone, one block of it to a bone. only: that bone's block alone.
    s = Sculpt(.03); ok = lambda *b: only is None or only in b
    if ok('Croup'): s.limb('Croup', [(-.33, .10, 1.15, .19, .18), (0, .10, 1.13, .22, .21), (.33, .10, 1.15, .19, .18)], .05, wide=(0, 0, 1)); s.limb('Croup', [(0, .10, 1.10, .31, .23), (0, .07, 1.29, .28, .22)], .05)
    if ok('Spine'): s.limb('Spine', [(0, .07, 1.26, .27, .215), (0, .03, 1.40, .30, .24), (0, -.01, 1.54, .335, .27)], .03)
    if ok('Withers'):
        s.limb('Withers', [(0, -.01, 1.50, .35, .285), (0, -.08, 1.68, .475, .385), (0, -.14, 1.90, .535, .425), (0, -.13, 2.10, .50, .375), (0, -.08, 2.25, .37, .27)], .04, n=21); s.ball('Withers', (.44, -.16, 2.05), (.20, .21, .20), .05, sym=True)
        s.ball(None, MOUTH + V(0, .05, 0), (.215, .36, .205), .012, op=1)
    if ok('Nape'): s.limb('Nape', [(0, -.16, 2.18, .20, .19), (0, -.27, 2.30, .165, .165), (0, -.34, 2.40, .13, .14)], .03)
    for q, m in (('L', 1), ('R', -1)):
        M = V(m, 1, 1); f = lambda p, *r: (*(p * M), *r)
        if ok('Shoulder' + q): b = 'Shoulder' + q; s.limb(b, [f(S_, .155), f(lerp(S_, E_, .25), .165), f(lerp(S_, E_, .6), .145), f(lerp(S_, E_, .9), .115)], .03)
        if ok('Fore' + q): b = 'Fore' + q; s.limb(b, [f(E_, .125), f(lerp(E_, W_, .2), .165, .165), f(lerp(E_, W_, .5), .205, .205), f(lerp(E_, W_, .86), .195, .195), f(lerp(E_, W_, .97), .16, .16)], .03)
        if ok('Haunch' + q): b = 'Haunch' + q; s.limb(b, [f(H_, .175), f(lerp(H_, K_, .35), .180), f(lerp(H_, K_, .75), .140), f(K_, .110)], .03)
        if ok('Calf' + q): b = 'Calf' + q; s.limb(b, [f(K_, .115), f(lerp(K_, A_, .30), .150), f(lerp(K_, A_, .75), .150), f(lerp(K_, A_, 1.), .125)], .03)
    return s
def courses(g, seed=0, tall=.074, long=.17):
    # Brickwork: courses round the block, every brick set a little in or out, the mortar long since burnt back.
    near = abs(g.g) < .05; P = g.points()[near]; w = .006 * fbm(P * 9, 2, seed + 3); z = P[:, 2] + w; r = np.hypot(P[:, 0] - np.sign(P[:, 0]) * (.35 if False else 0), P[:, 1]) + 1e-6; row = np.floor(z / tall); u = np.where(np.abs(P[:, 0]) > .02 + 0 * r, 1, 1) * np.arctan2(P[:, 0], -P[:, 1] + .05) * .42; u = u + (row % 2) * long * .5; col = np.floor(u / long); e = np.minimum(np.abs(z / tall - row - .5) * -tall + tall * .5, np.abs(u / long - col - .5) * -long + long * .5)
    h = np.modf(np.abs(np.sin(row * 127.1 + col * 311.7 + seed) * 43758.55))[0]; g.g[near] += .011 * smooth(e, .010, .001) - .010 * (h - .4) + .0035 * fbm(P * 40, 3, seed); return g
def iron(name, bd, region, off, thick, b, faces, mat='iron', rim=.008, rimw=.020, step=.0078, extra=None, **k): return Piece.of(name, plate(bd, region, off, thick, step, rim, rimw, extra), MAT[mat], faces, b, **k)
def both(ps): return ps + [p.mirrored() for p in ps]
def rivets(bd, pts, off, b, r=.014, h=.010, mat='iron', sides=8):
    P, N = bd.on(np.array(pts, float), 9); return Piece('rivet', *joined(*[stud(p + n * off, n, r, h, sides) for p, n in zip(P, N)]), MAT[mat], b, dense=.8)
def bolt(at, n, r=.026, h=.018, side=(1, 0, 0)): return joined(lathe([(r * 1.35, -.004), (r * 1.35, .004), (r * 1.30, .006), (0, .006)], at, n, 12, side), lathe([(r, .004), (r, h * .8), (r * .86, h), (0, h)], at, n, 6, side))
def fist():
    # The hand it was cast with: a palm like an anvil, four fingers folded for good, faces beaten flat by what they have been used on.
    b = 'FootL'; s = Sculpt(.012); x0 = W_[0]; s.box(b, (x0, -.355, .43), (.170, .150, .175), .045); s.limb(b, [(x0, -.385, .70, .150, .150), (x0, -.365, .60, .175, .160)], .03, n=3)
    for i, x in enumerate((-.147, -.049, .049, .147)):
        z = (.0, .012, .010, -.004)[i]; X = x0 + x; w = .0435
        s.box(b, (X, -.525, .335 + z), (w, .052, .165), .018, .004, axes=((1, 0, 0), unit((0, 1, -.12)), unit((0, .12, 1)))); s.box(b, (X, -.525, .505 + z), (w * 1.02, .070, .050), .026, .008); s.box(b, (X, -.425, .090), (w, .165, .086), .024, .004); s.box(b, (X, -.262, .185), (w * .95, .050, .130), .022, .004)
    s.box(b, (x0 - .205, -.365, .415), (.055, .075, .115), .030, .02); s.box(b, (x0 - .198, -.505, .330), (.040, .100, .060), .026, .010, axes=((1, .12, 0), unit((-.12, 1, .55)), unit((0, -.55, 1)))); s.under((0, 0, .004), (0, 0, -1), .010, 2); return s
def dented(g, amp=.006, f=6., seed=0): m = abs(g.g) < .04; P = g.points()[m]; g.g[m] += amp * .5 * fbm(P * f, 2, seed) + amp * smooth(cells(P * f * 1.5, seed + 2)[0], .34, .0); return g
def boot():
    b = 'HeelL'; s = Sculpt(.014); x = A_[0]; s.limb(b, [(x, .15, .20, .130, .135), (x, .14, .10, .150, .165)], .02, n=3); s.box(b, (x, .13, .060), (.150, .175, .056), .022); s.box(b, (x, -.065, .100), (.140, .090, .060), .030, .03)
    for i in (-1, 0, 1): s.box(b, (x + i * .108, -.165 - .02 * (i == 0), .064), (.048, .115, .060), .022, .006, axes=(unit((1, -.12 * i, 0)), unit((.12 * i, 1, .10)), (0, -.10, 1)))
    s.box(b, (x, .305, .068), (.075, .060, .058), .024, .02); s.under((0, 0, .003), (0, 0, -1), .010, 2); return s
def helm():
    # A riveter's hood in iron: a brow like a lintel over one slit, a ridge down the middle, a grille where a mouth would be.
    b = 'Skull'; s = Sculpt(.02); s.limb(b, [(0, -.27, 2.46, .150, .150), (0, -.36, 2.44, .155, .155)], .03, n=3, wide=(1, 0, 0)); s.box(b, (0, -.38, 2.37), (.145, .150, .120), .045); s.box(b, (0, -.430, 2.465), (.168, .135, .040), .018, .012, axes=((1, 0, 0), unit((0, 1, .10)), unit((0, -.10, 1)))); s.box(b, (0, -.47, 2.275), (.105, .085, .060), .022, .02, axes=((1, 0, 0), unit((0, 1, -.25)), unit((0, .25, 1))))
    for sg in (1, -1): s.under((sg * .150, -.50, 2.36), (sg * .62, -.78, 0), .012, 2)
    s.limb(b, [(0, -.22, 2.60, .014, .03), (0, -.36, 2.595, .018, .04), (0, -.52, 2.545, .016, .035), (0, -.580, 2.46, .014, .03)], .012, wide=(1, 0, 0)); s.box(None, (0, -.56, 2.388), (.128, .10, .0145), .006, .004, op=1); s.box(None, (0, -.43, 2.388), (.100, .10, .030), .01, .004, op=1)
    for i in range(-3, 4): s.box(None, (i * .0265, -.58, 2.270), (.0070, .10, .036), .004, .003, op=1)
    s.box(None, (0, -.42, 2.275), (.080, .08, .035), .01, .004, op=1); return s
def furnace():
    # The hearth: a thick iron mouth, bars, and the coals packed behind them.
    out = []; b = 'Withers'; r = np.random.default_rng(4); f = Sculpt(.01).ring(b, MOUTH + V(0, -.050, 0), .225, .034, (0, -1, .02)); f.ring(b, MOUTH + V(0, -.020, 0), .265, .020, (0, -1, .02), .012); out.append(Piece.of('mouth', dented(f.field(.007), .004), MAT['cast'], 1900, b))
    for i, x in enumerate((-.135, -.068, 0, .068, .135)): h = sqrt(.222 ** 2 - x * x); out.append(Piece('bar', *swept([(x, MOUTH[1] - .035 + .010 * (i % 2), MOUTH[2] - h, .013), (x + .004 * (i - 2), MOUTH[1] - .046, MOUTH[2], .0125), (x, MOUTH[1] - .035 + .010 * (i % 2), MOUTH[2] + h, .013)], 8, n=5), MAT['cast'], b))
    out.append(Piece('bar', *swept([(-.215, MOUTH[1] - .058, MOUTH[2] - .045, .014), (0, MOUTH[1] - .066, MOUTH[2] - .055, .014), (.215, MOUTH[1] - .058, MOUTH[2] - .045, .014)], 8, (0, 0, 1), 7), MAT['cast'], b)); s = Sculpt(.004)
    for i in range(52): a, q = r.uniform(0, 2 * pi), sqrt(r.uniform(0, 1)) * .185; z = q * sin(a); A = np.linalg.qr(r.normal(size=(3, 3)))[0]; s.box('Core', MOUTH + V(q * cos(a), .115 + .06 * z / .18 + r.uniform(-.02, .02), z), r.uniform(.026, .046, 3), .012, axes=A)
    s.ball('Core', MOUTH + V(0, .22, 0), (.20, .12, .19), .01); out.append(Piece.of('coal', s.field(.0075), MAT['coal'], 2600, 'Core', dense=.8)); return out
def breast(bd):
    # The plate over it: heater-shaped, hung on two lugs, five louvres to breathe through, the foundry's hammer raised above them.
    c = V(0, -.60, 1.875); rg = Sculpt(.02).box('PlateC', c, (.300, .30, .275), .05); [rg.under((sg * .185, -.6, 1.66), (sg * .82, 0, -.57), .03, 2) for sg in (1, -1)]
    for i in range(5): z = 1.735 + .042 * i; w = .150 - .012 * abs(i - 2) - .02 * (i == 0); rg.limb(None, [(-w, -.62, z, .30, .0115), (w, -.62, z, .30, .0115)], .004, op=1, wide=(0, 1, 0))
    def relief(P, d, e):
        x, z = P[:, 0], P[:, 2] - 2.035; head = np.maximum(abs(x) - .074, abs(z - .022) - .026); haft = np.maximum(abs(x) - .011, abs(z + .040) - .055); h = np.minimum(head, haft); v = .011 * smooth(h, .004, -.004); hood = sum(.012 * smooth(abs(P[:, 2] - (1.735 + .042 * i + .0165)), .011, .002) * smooth(abs(x), .165, .150) for i in range(5)); return v + hood + .006 * smooth(abs(x), .02, .0) * smooth(P[:, 2], 1.70, 1.67) + .0015 * fbm(P * 14, 3, 5)
    out = [iron('breast', bd, rg, .052, .026, 'PlateC', 5200, 'plate', .010, .028, .0062, relief, dense=1.25)]; ed = []
    for sg in (1, -1): ed += [(sg * .268, -.62, z) for z in np.linspace(1.80, 2.10, 5)] + [(sg * x, -.62, z) for x, z in ((.232, 1.725), (.180, 1.655))] + [(sg * x, -.62, 2.120) for x in (.065, .150, .225)]
    out.append(rivets(bd, [(x, y - .1, z) for x, y, z in ed], .077, 'PlateC', .0155, .012)); return out
def lug(sg): p = V(sg * .215, -.545, 2.185); s = Sculpt(.008).box('Withers', p, (.034, .070, .034), .012, axes=((1, 0, 0), unit((0, 1, .30)), unit((0, -.30, 1)))); s.limb('Withers', [(p[0] - .046, p[1] - .045, p[2] - .008, .022), (p[0] + .046, p[1] - .045, p[2] - .008, .022)], .004); return Piece.of('lug', s.field(.006), MAT['cast'], 420, 'Withers')
def hull(bd):
    # Hooped like a barrel and shingled like a roof: each course of plate laps the one under it, the front left open for the hearth.
    out = []; Z = (1.555, 1.700, 1.835, 1.965, 2.085)
    for i, (a, b) in enumerate(zip(Z, Z[1:] + (2.215,))):
        rg = Sculpt(.01).box('Withers', (0, -.05, (a + b) / 2 - .010), (.75, .70, (b - a) / 2 + .018), .008); rg.ball(None, MOUTH + V(0, -.05, .01), (.292, .30, .285), .01, op=1); rg.ball(None, (.62, -.17, 2.05), .235, .01, sym=True, op=1); rg.limb(None, [(0, .1, a - .1, .0045, .6), (0, .1, b + .1, .0045, .6)], .002, op=1) if i % 2 else rg.limb(None, [(.19, .2, a - .1, .0045, .45), (.21, .2, b + .1, .0045, .45)], .002, op=1, sym=True)
        out.append(iron(f'strake{i}', bd, rg, .004 + .008 * (i % 2), .018, 'Withers', 2100, 'iron', .006, .018, .0088, lambda P, d, e, i=i: .0022 * fbm(P * 11, 3, i) - .006 * smooth(cells(P * 6., i + 20)[0], .22, .0)))
        th = np.linspace(-2.35, 2.35, 27); out.append(rivets(bd, [(sin(t) * .9, .9 * cos(t) - .05, a + .028) for t in th if abs(sin(t) * .9) < .80], .021 + .008 * (i % 2), 'Withers', .0125, .009))
    # Two forged hoops over the lot, bolted at the flanks.
    for z, w in ((1.695, .026), (2.060, .024)):
        rg = Sculpt(.006).box('Withers', (0, -.05, z), (.75, .70, w), .006); rg.ball(None, MOUTH + V(0, -.05, 0), (.300, .30, .292), .006, op=1); rg.ball(None, (.62, -.17, 2.05), .225, .006, sym=True, op=1); out.append(iron('hoop', bd, rg, .024, .017, 'Withers', 1300, 'cast', .0, .01, .0075)); P, N = bd.on([(.9, .25, z), (-.9, .25, z), (.35, .9, z), (-.35, .9, z)], 9); out.append(Piece('bolt', *joined(*[bolt(p + n * .040, n, .020, .018) for p, n in zip(P, N)]), MAT['iron'], 'Withers'))
    # Below: iron staves over the brick of the waist, a girdle, and an apron plate in front.
    for i, t in enumerate(np.linspace(0, 2 * pi, 9)[:-1] + pi / 8): p, n = bd.on([(sin(t) * .6, .03 - cos(t) * .6, 1.40)], 9); d = V(sin(t), -cos(t), 0); x = V(cos(t), sin(t), 0); rg = Sculpt(.006).box('Spine', p[0], (.026, .12, .135), .006, axes=(x, d, (0, 0, 1))); out.append(iron('stave', bd, rg, .002, .020, 'Spine', 300, 'cast', .0, .01, .008))
    rg = Sculpt(.01).box('Croup', (0, .08, 1.225), (.6, .6, .045), .008); out.append(iron('girdle', bd, rg, .010, .026, 'Croup', 1500, 'cast', .007, .016, .0085)); out.append(rivets(bd, [(sin(t) * .8, .08 - cos(t) * .8, 1.225) for t in np.linspace(0, 2 * pi, 19)[:-1]], .036, 'Croup', .015, .011))
    rg = Sculpt(.02).box('Croup', (0, -.2, 1.06), (.165, .25, .150), .03); [rg.under((sg * .10, -.2, .92), (sg * .80, 0, -.6), .02, 2) for sg in (1, -1)]; out.append(iron('apron', bd, rg, .014, .022, 'Croup', 1100, 'plate', .008, .020, .0075)); out.append(rivets(bd, [(sg * .125, -.5, z) for sg in (1, -1) for z in (1.17, 1.10, 1.03)], .036, 'Croup', .013, .010))
    rg = Sculpt(.02).box('Croup', (0, .5, 1.07), (.185, .30, .145), .03); out.append(iron('seat', bd, rg, .014, .022, 'Croup', 1000, 'iron', .008, .020, .0085)); return out
def stacks():
    # Two chimneys raked back, one taller, soot down their sides; a steam dome, a valve wheel, and pipe between them.
    out = []; b = 'Withers'
    for sg, L, r, d in ((1, .60, .088, unit((.10, .30, 1))), (-1, .42, .080, unit((-.13, .34, 1)))):
        p = V(sg * .215, .145, 2.10); q = [(r * 1.42, .0), (r * 1.42, .035), (r * 1.12, .055), (r * 1.02, .09), (r * .98, L * .36), (r * 1.13, L * .38), (r * 1.13, L * .43), (r * .97, L * .45), (r * .94, L * .78), (r * 1.0, L * .86), (r * 1.24, L * .95), (r * 1.30, L * .975), (r * 1.30, L), (r * 1.20, L * 1.008), (r * 1.02, L * .985), (r * .84, L * .90), (r * .78, L * .62), (r * .5, L * .50), (0, L * .48)]
        out.append(Piece('stack', *lathe(q, p, d, 26), MAT['stack'], b, dense=1.)); x = axes(d); out.append(Piece('rivet', *joined(*[stud(p + d * h + (x[0] * cos(a) + x[1] * sin(a)) * rr, x[0] * cos(a) + x[1] * sin(a), .010, .008, 7) for h, rr, n in ((L * .405, r * 1.13, 10), (.018, r * 1.42, 8)) for a in np.linspace(0, 2 * pi, n + 1)[:-1]]), MAT['iron'], b, dense=.8))
    out.append(Piece('dome', *lathe([(.125, 0), (.125, .028), (.100, .036), (.098, .085), (.080, .130), (.045, .156), (.018, .162), (.018, .190), (.026, .194), (.026, .206), (0, .212)], (0, .235, 2.105), unit((0, .55, 1)), 24), MAT['brass'], b))
    c = V(0, .375, 1.90); n = unit((0, 1, .12)); x = axes(n); w = swept([(*(c + n * .065 + (x[0] * cos(a) + x[1] * sin(a)) * .092), .0125) for a in np.linspace(0, 2 * pi, 25)[:-1]], 8, n, closed=True); sp = [swept([(*(c + n * .062), .010), (*(c + n * .065 + (x[0] * cos(a) + x[1] * sin(a)) * .090), .008)], 6, n) for a in np.linspace(0, 2 * pi, 6)[:-1]]; hub = lathe([(.052, -.03), (.052, .012), (.030, .020), (.026, .050), (.030, .055), (.030, .078), (.012, .084), (0, .084)], c, n, 14); out.append(Piece('wheel', *joined(w, *sp, hub), MAT['brass'], b))
    for sg in (1, -1): out.append(Piece('pipe', *swept([(sg * .115, .315, 2.10, .024), (sg * .20, .375, 2.03, .024), (sg * .275, .375, 1.90, .024), (sg * .30, .335, 1.76, .024), (sg * .29, .285, 1.62, .024), (sg * .24, .24, 1.50, .024)], 10, n=22), MAT['brass'], b)); out.append(Piece('collar', *joined(*[lathe([(.036, -.014), (.036, .014), (.030, .018), (0, .018)], p, d, 12) for p, d in (((sg * .275, .375, 1.90), (sg * .1, -.1, -1)), ((sg * .29, .285, 1.62), (-.1 * sg, -.4, -1)))]), MAT['cast'], b))
    return out
def drum(at, ax, r, w, b, mat='cast'):
    # A trunnion: the pin a joint turns on, capped and bolted.
    ax = unit(ax); m = [lathe([(0, -w), (r * .8, -w), (r, -w + .012), (r, w - .012), (r * .82, w), (r * .60, w), (r * .56, w - .012), (r * .36, w - .012), (r * .33, w + .010), (r * .22, w + .016), (0, w + .016)], at, ax, 22)]; x = axes(ax); m += [stud(np.asarray(at, float) + ax * (w - .002) + (x[0] * cos(a) + x[1] * sin(a)) * r * .70, ax, r * .10, .010, 6) for a in np.linspace(0, 2 * pi, 7)[:-1]]; return Piece('drum', *joined(*m), MAT[mat], b)
def rod(a, c, r, b, r2=None): a, c = np.asarray(a, float), np.asarray(c, float); d = unit(c - a); L = np.linalg.norm(c - a); r2 = r2 or r * 1.7; return [Piece('rod', *lathe([(0, 0), (r, 0), (r, L), (0, L)], a, d, 12), MAT['steel'], b), Piece('sleeve', *lathe([(0, 0), (r2, 0), (r2, L * .46), (r2 * 1.22, L * .47), (r2 * 1.22, L * .53), (r * 1.1, L * .545)], a, d, 14), MAT['cast'], b)]
def arm(bd):
    out = []; b = 'ShoulderL'; d = unit(E_ - S_); Ax = axes(d, (0, 1, 0)); o = V(*Ax[1]) * (1 if Ax[1][0] > 0 else -1)
    # Upper arm: channel irons over stone, two rams beside them.
    for sg in (1, -1): rg = Sculpt(.01).box(b, lerp(S_, E_, .50) + o * .10 * sg, (.080, .11, .185), .014, axes=(V(0, 1, 0), o, d)); out.append(iron('channel', bd, rg, .004, .024, b, 750, 'iron', .010, .018)); out.append(rivets(bd, [lerp(S_, E_, t) + o * .4 * sg + V(0, y, 0) for t in (.30, .50, .70) for y in (-.055, .055)], .026, b, .0125, .010))
    for y in (-1, 1): out += rod(lerp(S_, E_, .16) + V(0, y * .165, 0), lerp(S_, E_, .92) + V(0, y * .125, 0), .021, b)
    out += [drum(E_ + V(0, 0, 0), o, .135, .165, 'ForeL'), drum(S_ + o * .02, (1, 0, -.1), .175, .13, b)]
    # Forearm: a hammer's cylinder. Two shells, three bands, cooling fins where it runs hottest, twin guide rods to the collar.
    b = 'ForeL'; d = unit(W_ - E_); x, y, _ = axes(d)
    for sg in (1, -1): rg = Sculpt(.012).box(b, lerp(E_, W_, .60) + x * sg * .135, (.127, .30, .215), .02, axes=(x, y, d)); out.append(iron('vambrace', bd, rg, .004, .026, b, 1900, 'plate', .010, .024, .0075, lambda P, dd, e: .0022 * fbm(P * 12, 3, 8) - .008 * smooth(cells(P * 7, 31)[0], .24, 0)))
    for t, w in ((.36, .020), (.62, .018), (.855, .026)): rg = Sculpt(.006).box(b, lerp(E_, W_, t), (.4, .4, w), .006, axes=(x, y, d)); out.append(iron('band', bd, rg, .024, .020, b, 900, 'cast', 0, .01, .0075)); P, N = bd.on([lerp(E_, W_, t) + (x * cos(a) + y * sin(a)) * .5 for a in np.linspace(0, 2 * pi, 9)[:-1] + .39], 9); out.append(Piece('bolt', *joined(*[bolt(p + n * .043, n, .0145, .013) for p, n in zip(P, N)]), MAT['iron'], b, dense=.8))
    fins = []
    for i in range(5): t = .115 + .040 * i; r = .186 + .005 * i; fins.append(lathe([(.10, -.0075), (r, -.0075), (r + .006, -.003), (r + .006, .003), (r, .0075), (.10, .0075)], lerp(E_, W_, t), d, 26))
    out.append(Piece('fin', *joined(*fins), MAT['cast'], b, dense=.8))
    out.append(Piece('collar', *lathe([(.10, -.09), (.196, -.09), (.212, -.076), (.212, -.040), (.186, -.028), (.180, .015), (.194, .026), (.194, .050), (.15, .058), (0, .058)], W_, d, 28), MAT['cast'], 'FootL')); return out
def hand():
    out = [Piece.of('fist', dented(fist().field(.0066), .007, 6.5, 3), MAT['fist'], 5200, 'FootL', dense=1.1)]; x0 = W_[0]
    # Knuckle pins, and an iron guard strapped over the back of the hand.
    for x in (-.147, -.049, .049, .147): out.append(Piece('knuckle', *lathe([(0, -.046), (.030, -.046), (.034, -.040), (.034, .040), (.030, .046), (0, .046)], (x0 + x, -.572, .515), (1, 0, 0), 14), MAT['steel'], 'FootL')); out.append(Piece('knuckle', *lathe([(0, -.0445), (.022, -.0445), (.026, -.039), (.026, .039), (.022, .0445), (0, .0445)], (x0 + x, -.570, .178), (1, 0, 0), 12), MAT['steel'], 'FootL'))
    fb = fist(); rg = Sculpt(.012).box('FootL', (x0, -.36, .545), (.35, .35, .030), .008); out.append(iron('cuff', fb, rg, .004, .022, 'FootL', 1300, 'plate', .007, .016, .0072)); out.append(Piece('bolt', *joined(*[bolt(p + n * .026, n, .020, .016) for p, n in zip(*fb.on([(x0 + a * .5, -.36 + c * .5, .545) for a, c in ((1, .15), (.4, 1), (-.4, 1), (-1, .15))], 9))]), MAT['iron'], 'FootL')); return out
def leg(bd):
    out = []; b = 'HaunchL'; d = unit(K_ - H_); x, y, _ = axes(d); out.append(drum(H_ + V(.10, 0, 0), (1, 0, 0), .165, .125, b))
    rg = Sculpt(.02).box(b, lerp(H_, K_, .50) + V(0, -.12, 0), (.155, .13, .195), .035, axes=(x, y, d)); out.append(iron('cuisse', bd, rg, .008, .024, b, 1500, 'plate', .010, .022)); rg = Sculpt(.02).box(b, lerp(H_, K_, .48) + V(.02, .14, 0), (.13, .12, .15), .03, axes=(x, y, d)); out.append(iron('hamplate', bd, rg, .008, .020, b, 900, 'iron', .008, .020)); out.append(rivets(bd, [lerp(H_, K_, t) + x * a * .35 + V(0, -.35, 0) for t in (.28, .50, .72) for a in (-.32, .32)], .032, b, .0135, .010))
    b = 'CalfL'; d = unit(A_ - K_); x, y, _ = axes(d); out.append(drum(K_, (1, 0, 0), .118, .155, b)); kn = Sculpt(.02).ball(b, K_ + V(0, -.085, .005), (.115, .090, .120), .02); kn.under(K_ + V(0, -.045, 0), (0, 1, 0), .012, 2); kn.limb(b, [(*(K_ + V(0, -.16, .10)), .012), (*(K_ + V(0, -.182, 0)), .014), (*(K_ + V(0, -.155, -.10)), .012)], .014); out.append(Piece.of('poleyn', dented(kn.field(.0072), .004, 8), MAT['plate'], 700, b))
    rg = Sculpt(.02).box(b, lerp(K_, A_, .58) + V(0, -.12, 0), (.145, .14, .165), .03, axes=(x, y, d)); out.append(iron('greave', bd, rg, .008, .026, b, 1500, 'plate', .010, .022)); rg = Sculpt(.006).box(b, lerp(K_, A_, .80), (.4, .4, .020), .006, axes=(x, y, d)); out.append(iron('band', bd, rg, .030, .018, b, 800, 'cast', 0, .01, .0075)); out += rod(lerp(K_, A_, .22) + V(0, .185, 0), lerp(K_, A_, 1.02) + V(0, .160, .02), .019, b)
    out.append(Piece.of('boot', dented(boot().field(.0066), .005, 7, 5), MAT['fist'], 2600, 'HeelL')); out.append(Piece('collar', *lathe([(.10, -.03), (.165, -.03), (.178, -.018), (.178, .018), (.165, .03), (.10, .03)], A_ + V(0, -.004, .095), unit(K_ - A_), 26), MAT['cast'], 'HeelL')); return out
def pauldron():
    # Three lames over a dome, the top one ridged; big as a shield, because it is one.
    b = 'PlateL'; c = V(.60, -.18, 2.07); s = Sculpt(.02); t = unit((.46, -.05, 1)); out = []; dome = Sculpt(.02).ball(b, c, (.265, .290, .255), axes=axes(t)); side = np.cross(t, (0, 1, 0))
    for i, (lo, hi, off) in enumerate(((.095, .40, .020), (.010, .125, .010), (-.080, .040, .0))):
        rg = Sculpt(.01).box(b, c + t * (lo + hi) / 2, (.5, .5, (hi - lo) / 2), .008, axes=axes(t, (0, 1, 0))); rg.box(None, (.24, -.18, 2.0), (.105, .5, .5), .01, op=1)
        ex = (lambda P, d, e: .020 * smooth(abs((P - c) @ V(0, 1, 0)), .030, .012) + .0025 * fbm(P * 10, 3, 6) - .008 * smooth(cells(P * 5.5, 12)[0], .20, 0)) if i == 0 else (lambda P, d, e: .0025 * fbm(P * 10, 3, 6))
        out.append(iron(f'lame{i}', dome, rg, off, .024, b, (1900, 1500, 1500)[i], 'plate', .010, .022, .0082, ex)); u = axes(t, (0, 1, 0)); P = [c + t * (lo + .030) + (u[0] * cos(a) + u[1] * sin(a)) * .6 for a in np.linspace(0, 2 * pi, 15)[:-1]]; P = [p for p in P if p[0] > .42]; out.append(rivets(dome, P, off + .026, b, .0145, .011))
    return out
def head():
    h = helm(); out = [Piece.of('helm', dented(h.field(.0052), .003, 9, 7), MAT['plate'], 4200, 'Skull', dense=1.4)]; out.append(Piece('eye', *swept([(x, -.462 + .10 * x * x * 6, 2.388, .020, .012) for x in np.linspace(-.105, .105, 9)], 8, (0, 0, 1)), MAT['eye'], 'Skull', dense=1.2)); out.append(Piece('throat', *swept([(x, -.455, 2.272, .030, .010) for x in np.linspace(-.075, .075, 5)], 8, (0, 0, 1)), MAT['throat'], 'Skull', dense=.8)); out.append(rivets(h, [(sg * x, y, 2.465) for sg in (1, -1) for x, y in ((.3, -.33), (.3, -.41), (.16, -.75), (.07, -.8))], 0, 'Skull', .011, .009))
    g = Sculpt(.012); g.limb('Nape', [(.255 * sin(a), -.185 - .205 * cos(a), 2.225 + .030 * cos(a) - .02 + .05 * (1 - cos(a)) * .5, .020, .058) for a in np.linspace(-2.2, 2.2, 25)], .006, wide=(1, 0, 0), n=49); out.append(Piece.of('gorget', dented(g.field(.0075), .003), MAT['iron'], 1500, 'Withers')); return out
def build(size=2048, fine=.0095, layout=True):
    bd = core(); ps = []
    for k, n in (('Croup', 1500), ('Spine', 2200), ('Withers', 4200), ('Nape', 700), ('ShoulderL', 1300), ('ForeL', 1100), ('HaunchL', 1200), ('CalfL', 1100)):
        g = core(k).field(fine); g = courses(g, len(ps)) if k in ('Spine', 'Withers', 'Nape', 'Croup') else hewn(g, len(ps)); p = Piece.of('core' + k, g, MAT['brick' if k in ('Spine', 'Withers', 'Nape', 'Croup') else 'stone'], n, k, dense=.85); ps += both([p]) if k[-1] == 'L' else [p]
    ps += hull(bd) + furnace() + breast(bd) + [lug(1), lug(-1)] + stacks() + head() + both(arm(bd)) + both(hand()) + both(leg(bd)) + both(pauldron()); return Beast(NAME, B, ps, size, None, .02, 4) if layout else ps
def hewn(g, seed): near = abs(g.g) < .05; P = g.points()[near]; a, b = cells(P * 7.5 + fbm(P * 4, 2, seed)[:, None] * .4, seed); g.g[near] += .012 * smooth(b - a, .10, .0) - .010 * (.4 - np.clip(a, 0, .7)) + .004 * fbm(P * 28, 3, seed); return g
def near(P): return np.linalg.norm((P - MOUTH) * (1, .8, 1), axis=1)
def _heat(m, o, much=1.):
    # Soot above every opening, scale and temper colours round the fire, rust run down from the lap of each plate.
    P = m['P']; n = fbm(P * 13, 4, 7); d = near(P); front = smooth(P[:, 1], -.25, -.42); t = np.clip(smooth(d + n * .06, .40, .24) * front, 0, 1) * much; o['col'] = mix(o['col'], mix(srgb('6b4a3a'), srgb('3b4a66'), np.clip(smooth(d + n * .10, .30, .36), 0, 1)), t * .55); so = np.clip(smooth(P[:, 2], 2.10, 2.60) * (.55 + n) + smooth(d, .5, .2) * front * smooth(P[:, 2], 1.86, 2.05) * (.7 + n) + mats.grime(m, .7), 0, .9); so = so * (1 - .5 * mats.edge(m)); o['col'] = mix(o['col'], srgb('15120f'), so * .8); o['rough'] = np.clip(o['rough'] + so * .3, .1, .97); st = fbm(P * (34, 34, 3.2), 3, 9); r = np.clip(smooth(st, .12, .42) * smooth(m['ao'], 1.0, .55) * 1.3, 0, .7) * (1 - so); o['col'] = mix(o['col'], srgb('74391a'), r); o['metal'] = o['metal'] * (1 - r) * (1 - so * .7); o['rough'] = np.clip(o['rough'] + r * .3, .1, .97)
    dust = np.clip(smooth(m['N'][:, 2], .45, .95) * (.35 + n) * (1 - so), 0, .45); o['col'] = mix(o['col'], srgb('8a8073'), dust); o['metal'] = o['metal'] * (1 - dust); o['rough'] = np.clip(o['rough'] + dust * .25, .1, .97); return o
def worn(f, much=1.): return lambda m: _heat(m, f(m), much)
def brickm(m):
    P = m['P']; n, fine_ = fbm(P * 30, 4, 2), fbm(P * 130, 3, 3); big = fbm(P * 5, 3, 1); q = mats.pit(m, .02, .30); c = mix(srgb('8c4e36'), srgb('4a2c24'), np.clip(.35 + big * .9 + n * .5, 0, 1)); c = mix(c, srgb('b98a63'), np.clip(mats.edge(m, .06, .5) * .5 + smooth(fine_, .2, .5) * .15, 0, .7)); c = mix(c, srgb('2a211d'), np.clip(q * .8 + mats.grime(m, .8), 0, .92)); d = near(P); hot = smooth(d + n * .07, .56, .22) * (.25 + .75 * q) * np.clip(.7 + n * 1.2, 0, 1.4) * smooth(m['ao'], .15, .5) if False else smooth(d + n * .07, .50, .20) * (.20 + .80 * q) * np.clip(.7 + n * 1.2, 0, 1.4)
    return dict(col=c, rough=np.clip(.88 + .08 * fine_, .5, .98), metal=0., H=.0022 * n + .0009 * fine_, glow=mix(srgb('ff3a08'), srgb('ff9a30'), np.clip(hot, 0, 1)) * (hot * 1.1)[:, None])
def coalm(m):
    P = m['P']; n, f = fbm(P * 26, 4, 2), fbm(P * 90, 3, 5); q = mats.pit(m, .0, .5); hot = np.clip(.45 + n * 1.3 + q * .7 - mats.edge(m, .15, .7) * .5, .05, 1.4); return dict(col=mix(srgb('1a1412'), srgb('6a3a24'), np.clip(hot * .5, 0, 1)), rough=.9, metal=0., H=.0015 * f, glow=mix(mix(srgb('b81800'), srgb('ff5a10'), np.clip(hot * 1.4, 0, 1)), srgb('ffc060'), np.clip(hot * 1.6 - 1.1, 0, 1)) * (hot * 1.7)[:, None])
_fist = mats.metal('77736c', .45, .55, '26231f', '6b3d1e', 1.8, None, 2.2)
def fistm(m):
    # Bright where it lands, black where it never does.
    o = _heat(m, _fist(m), 0.); P = m['P']; n = fbm(P * 24, 4, 6); w = np.clip(smooth(P[:, 2], .16, .01) * smooth(-m['N'][:, 2], .2, .8) + smooth(-m['N'][:, 1], .5, .9) * smooth(P[:, 2], .48, .2) * .55 + n * .5 - .1, 0, 1) * (P[:, 2] < .6); o['col'] = mix(o['col'], srgb('a8a29a'), w * .55); o['rough'] = np.clip(o['rough'] - w * .22, .2, 1); o['H'] = o['H'] - .0016 * smooth(cells(P * 34, 4)[0], .30, .05) * w; return o
def stackm(m): o = worn(mats.metal('55514c', .75, .3, '1c1a18', '6b3517', 1.3, None, 2.))(m); P = m['P']; k = smooth(P[:, 2] + .05 * fbm(P * 12, 3, 3), 2.40, 2.66); o['col'] = mix(o['col'], srgb('0d0b0a'), k * .8); o['metal'] = o['metal'] * (1 - k * .8); o['rough'] = np.clip(o['rough'] + k * .3, 0, .97); return o
MAT = dict(brick=brickm, stone=mats.stone('6a655c', '2b2926', 'a39a89', 1.6, .8), iron=worn(mats.metal('56555a', .62, .40, '201e1e', '6b3a1c', 1.6, None, 2.4)), plate=worn(mats.metal('6f7078', .38, .58, '29282b', '6b3d20', 1.9, None, 2.6)), cast=worn(mats.metal('3f3d3d', .55, .35, '171514', '5c3218', 1.2, None, 2.), .5), steel=mats.metal('a9abb0', .15, .85, '3b3a3c', '6b4a2e', .4, None, 1.6), brass=worn(mats.metal('a87f3e', .18, .60, '3a2a14', '3f5a48', 1.4, None, 2.), .3), fist=fistm, stack=stackm, coal=coalm, eye=mats.plain('30140a', .5, 0, 'ff7a1c', 2.4), throat=mats.plain('2a120a', .6, 0, 'ff4a10', 1.1))
TINT = None
STAGE = dict(eye=V(-4.6, -6.0, 2.9), at=V(0, -.12, 1.35), wide=5.6)
SHOTS = [((-3.2, -5.2, 2.6), (0, -.12, 1.42), 3.35), ((-6, -.13, 1.5), (0, -.12, 1.42), 3.4), ((0, -6, 1.7), (0, -.1, 1.42), 3.2), ((-1.5, -3.2, 2.35), (0, -.42, 2.02), 1.45), ((3.0, 4.6, 3.0), (0, -.05, 1.45), 3.4), ((-1.6, -3.0, 1.3), (-.62, -.30, .55), 1.5)]
FRONT = .45
