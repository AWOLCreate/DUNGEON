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
bone('Rig', (0, 0, 0)); bone('Croup', (0, .10, 1.16), 'Rig'); bone('Spine', (0, .0, 1.41), 'Croup'); bone('Withers', (0, -.11, 1.76), 'Spine'); bone('Core', (0, -.32, 1.84), 'Withers'); bone('Vent', (0, -.64, 1.82), 'Withers'); bone('PlateC', (0, -.60, 1.92), 'Withers'); bone('Nape', (0, -.27, 2.10), 'Withers'); bone('Skull', (0, -.43, 2.27), 'Nape')
pair('Haunch', (.30, .10, 1.16), 'Croup'); pair('Calf', (.35, .05, .61), 'Haunch'); pair('Heel', (.35, .15, .13), 'Calf')
pair('Yoke', (.36, -.12, 2.00), 'Withers'); pair('Plate', (.62, -.19, 2.25), 'Yoke'); pair('Shoulder', (.55, -.18, 2.05), 'Yoke'); pair('Fore', (.75, -.24, 1.45), 'Shoulder'); pair('Foot', (.80, -.39, .73), 'Fore'); pair('FistTip', (.80, -.41, .26), 'Foot')
S_, E_, W_, H_, K_, A_ = (J(k + 'L') for k in ('Shoulder', 'Fore', 'Foot', 'Haunch', 'Calf', 'Heel')); MOUTH = V(0, -.50, 1.84)
def stud(at, n, r=.006, h=.004, sides=6): return lathe([(r, -h * .3), (r * .88, h * .55), (r * .42, h * .95), (0, h)], at, n, 6)
def axes(d, u=(1, 0, 0)): d = unit(d); x = np.asarray(u, float); x = unit(x - d * (x @ d)); return (x, np.cross(d, x), d)
def moved(s, d):
    d = np.asarray(d, float); s.P = [{**q, 'a': np.asarray(q['a'], float) + d, 'b': np.asarray(q['b'], float) + (d if q['kind'] == 0 else 0)} for q in s.P]; s.G = [(o, f, n, k, z, np.where(abs(lo) < 1e8, lo + d, lo), np.where(abs(hi) < 1e8, hi + d, hi)) for o, f, n, k, z, lo, hi in s.G]; return s
def block(b, a, c, w0, w1, d0, d1, k=.022, round=.035, side=(1, 0, 0), chamfer=.30, ends=(.0, .0)):
    # A casting between two joints: square in section with its corners struck off, w0 wide (and d0 deep) at the top, w1 (d1) at the bottom.
    a, c = np.asarray(a, float), np.asarray(c, float); d = unit(c - a); L = np.linalg.norm(c - a); x, y, _ = axes(d, side); m = (a + c) / 2; s = Sculpt(.02).box(b, m, (max(w0, w1) + .02, max(d0, d1) + .02, L / 2), round, axes=(x, y, d))
    for u, p, q in ((x, w0, w1), (y, d0, d1)):
        for sg in (1, -1): n = unit(u * sg * L + d * (p - q)); s.under(a + u * sg * p, n, k, 2)
    for sx in (1, -1):
        for sy in (1, -1): p0 = a + x * sx * w0 * (1 - chamfer) + y * sy * d0; p1 = a + x * sx * w0 + y * sy * d0 * (1 - chamfer); p2 = c + x * sx * w1 * (1 - chamfer) + y * sy * d1; n = np.cross(p1 - p0, p2 - p0); n = n if n @ (x * sx + y * sy) > 0 else -n; s.under((p0 + p1) / 2, n, k * .7, 2)
    return s
_core = {}
def core(b):
    # What the iron is bolted to: rammed brick and cast stone, one block of it to a bone.
    if b in _core: return _core[b]
    if b == 'Croup': s = Sculpt(.03).box(b, (0, .10, 1.13), (.36, .205, .165), .06); [s.under((sg * .25, 0, .985), (sg * .75, 0, -.66), .03, 2) for sg in (1, -1)]; s.limb(b, [(0, .08, 1.20, .30, .22), (0, .05, 1.33, .285, .22)], .04)
    if b == 'Spine': s = Sculpt(.03).limb(b, [(0, .06, 1.27, .285, .225), (0, .02, 1.41, .315, .25), (0, -.03, 1.58, .36, .29)], .03)
    if b == 'Withers':
        # The furnace itself, as they are built: narrow at the foot, widest at the breast, corners struck off, heaped up behind the head.
        s = Sculpt(.03).box(b, (0, -.13, 1.98), (.56, .385, .47), .06)
        for sg in (1, -1): s.under((sg * .405, 0, 1.60), (sg * .86, 0, -.51), .05, 2); s.under((sg * .43, -.50, 1.9), (sg * .72, -.70, -.05), .035, 2); s.under((sg * .43, .24, 1.9), (sg * .72, .70, 0), .035, 2); s.under((sg * .30, 0, 2.31), (sg * .50, 0, .86), .06, 2)
        s.under((0, -.415, 1.60), (0, -.90, -.44), .05, 2); s.under((0, .20, 1.60), (0, .88, -.47), .05, 2); s.under((0, -.40, 2.215), (0, -.48, .87), .07, 2); s.under((0, .16, 2.33), (0, .55, .83), .06, 2); s.box(b, (.50, -.16, 2.04), (.12, .155, .150), .05, .04, sym=True)
        s.ball(None, MOUTH + V(0, .05, 0), (.215, .36, .205), .012, op=1)
    if b == 'Nape': s = Sculpt(.03).limb(b, [(0, -.20, 2.12, .20, .17), (0, -.34, 2.24, .165, .155), (0, -.43, 2.33, .13, .13)], .03)
    if b == 'ShoulderL': s = block(b, S_ - (E_ - S_) * .10, lerp(S_, E_, .96), .165, .118, .165, .120)
    if b == 'ForeL': d = E_ - W_; s = block(b, lerp(E_, W_, .10), lerp(E_, W_, .93), .150, .222, .150, .215, chamfer=.38); s.ball(b, E_, .125, .03)
    if b == 'HaunchL': s = block(b, H_ + V(0, 0, .02), lerp(H_, K_, 1.), .190, .118, .195, .120)
    if b == 'CalfL': s = block(b, K_ + V(0, 0, .02), lerp(K_, A_, .98), .110, .165, .115, .175)
    _core[b] = s; return s
def courses(g, seed=0, tall=.074, long=.17):
    # Brickwork: courses round the block, every brick set a little in or out, the mortar long since burnt back.
    near = abs(g.g) < .05; P = g.points()[near]; w = .006 * fbm(P * 9, 2, seed + 3); z = P[:, 2] + w; r = np.hypot(P[:, 0] - np.sign(P[:, 0]) * (.35 if False else 0), P[:, 1]) + 1e-6; row = np.floor(z / tall); u = np.where(np.abs(P[:, 0]) > .02 + 0 * r, 1, 1) * np.arctan2(P[:, 0], -P[:, 1] + .05) * .42; u = u + (row % 2) * long * .5; col = np.floor(u / long); e = np.minimum(np.abs(z / tall - row - .5) * -tall + tall * .5, np.abs(u / long - col - .5) * -long + long * .5)
    h = np.modf(np.abs(np.sin(row * 127.1 + col * 311.7 + seed) * 43758.55))[0]; g.g[near] += .011 * smooth(e, .010, .001) - .010 * (h - .4) + .0035 * fbm(P * 40, 3, seed); return g
def iron(name, bd, region, off, thick, b, faces, mat='iron', rim=.008, rimw=.020, step=.0078, extra=None, **k): return Piece.of(name, plate(bd if isinstance(bd, Sculpt) else core(b), region, off, thick, step, rim, rimw, extra), MAT[mat], faces, b, **k)
def both(ps): return ps + [p.mirrored() for p in ps]
def rivets(bd, pts, off, b, r=.014, h=.010, mat='iron', sides=8):
    P, N = (bd if isinstance(bd, Sculpt) else core(b)).on(np.array(pts, float), 9); return Piece('rivet', *joined(*[stud(p + n * off, n, r, h, sides) for p, n in zip(P, N)]), MAT[mat], b, dense=.8)
def bolt(at, n, r=.026, h=.018, side=(1, 0, 0)): return joined(lathe([(r * 1.35, -.004), (r * 1.33, .005), (r * .9, .005)], at, n, 9, side), lathe([(r, .004), (r, h * .8), (r * .84, h), (0, h)], at, n, 6, side))
def fist():
    # The hand's own block: a wrist, a palm like an anvil, and the row of clevises the fingers hang from.
    b = 'FootL'; x0 = W_[0]; s = Sculpt(.012).box(b, (x0, -.330, .375), (.185, .120, .215), .04); s.box(b, (x0, -.355, .555), (.215, .175, .070), .035, .02); [s.under((x0 + sg * .175, 0, .60), (sg * .75, 0, .66), .02, 2) for sg in (1, -1)]; s.under((0, -.49, .58), (0, -.72, .70), .02, 2); s.under((0, -.19, .58), (0, .72, .70), .02, 2); s.limb(b, [(x0, -.385, .74, .145, .145), (x0, -.365, .58, .165, .155)], .02, n=3)
    for i in range(5): s.box(b, (x0 + FX[0] - .054 + .108 * i, -.500, .505), (.011, .062, .050), .010, .004)
    s.box(b, (x0 - .200, -.375, .455), (.030, .070, .075), .014, .012); return s
FX = (-.162, -.054, .054, .162)
def digits():
    # Four fingers and a thumb, every one of three forged links on pins, folded so the hand walks on its second knuckles; daylight between them.
    out = []; b = 'FootL'; x0 = W_[0]
    def finger(P, w, d, side=V(1, 0, 0)):
        s = Sculpt(.006); pins = []
        for i, (a, c) in enumerate(zip(P, P[1:])):
            u = unit(c - a); L = np.linalg.norm(c - a); y = np.cross(u, side); y = unit(y); k = w * (1, .92, .86)[i]; t = d * (1, .92, .84)[i]; A = (side, y, u); m = (a + c) / 2
            s.box(b, m, (k, t, L / 2 - d * .42), .010, .006, axes=A); s.limb(b, [(*(a - side * k * .52), t * 1.12), (*(a + side * k * .52), t * 1.12)], .007, n=2); sg = -1 if y @ V(0, -1, -.35) > 0 else 1; s.box(b, m - y * sg * t * .92, (k * .74, t * .22, L / 2 - d * .72), .008, .004, axes=A); s.limb(None, [(*(m - y * sg * t * 1.4 - u * L * .16), .0055), (*(m - y * sg * t * 1.4 + u * L * .16), .0055)], .003, op=1, n=2); pins.append((a, t * .62, k + .010))
        s.ball(b, P[-1], (w * .80, d * .78, d * .78), .012); return s, pins
    for i, x in enumerate(FX):
        z = (.006, .000, .000, .010)[i]; X = x0 + x; g = 1. - .04 * (i in (0, 3)); P = [V(X, -.520, .500), V(X + x * .10, -.590, .285 + z), V(X + x * .12, -.475, .070 + z), V(X + x * .06, -.275, .085 + z), ]
        s, pins = finger(P, .040 * g, .050 * g); s.box(b, P[2] + V(0, .10, -.028), (.036, .085, .030), .014, .010); s.under((0, 0, .004), (0, 0, -1), .010, 2); out.append(Piece.of(f'finger{i}', dented(s.field(.0058), .004, 8, i), MAT['fist'], 1250, b, dense=1.05)); out.append(Piece('knuckle', *joined(*[lathe([(0, -w), (r * .8, -w), (r, -w + .006), (r, w - .006), (r * .8, w), (r * .42, w), (r * .36, w + .006), (0, w + .006)], a, (1, 0, 0), 12) for a, r, w in pins]), MAT['steel'], b, dense=.9))
    side = unit((.45, -.55, .75)); P = [V(x0 - .225, -.370, .470), V(x0 - .272, -.500, .375), V(x0 - .205, -.632, .300), V(x0 - .105, -.668, .262)]; s, pins = finger(P, .042, .046, unit(np.cross(np.cross(P[2] - P[0], (.3, -.2, 1)), P[2] - P[0]))); out.append(Piece.of('thumb', dented(s.field(.0058), .004, 8, 9), MAT['fist'], 1050, b, dense=1.05)); sd = unit(np.cross(np.cross(P[2] - P[0], (.3, -.2, 1)), P[2] - P[0])); out.append(Piece('knuckle', *joined(*[lathe([(0, -w), (r * .8, -w), (r, -w + .006), (r, w - .006), (r * .8, w), (0, w)], a, sd, 12) for a, r, w in pins]), MAT['steel'], b, dense=.9)); return out
def dented(g, amp=.006, f=6., seed=0): m = abs(g.g) < .04; P = g.points()[m]; g.g[m] += amp * .5 * fbm(P * f, 2, seed) + amp * smooth(cells(P * f * 1.5, seed + 2)[0], .34, .0); return g
def boot():
    # Cast heel and arch; three hinged toes on one long pin, each with its own shoe plate.
    b = 'HeelL'; s = Sculpt(.012); x = A_[0]; s.limb(b, [(x, .15, .20, .130, .135), (x, .14, .10, .145, .150)], .02, n=3); s.box(b, (x, .150, .055), (.138, .130, .052), .020); s.box(b, (x, .020, .092), (.150, .080, .062), .026, .02); s.box(b, (x, .000, .150), (.090, .075, .030), .016, .02, axes=((1, 0, 0), unit((0, 1, .45)), unit((0, -.45, 1))))
    s.box(None, (x, .062, .012), (.2, .030, .022), .012, .008, op=1)
    for i in (-1.5, -.5, .5, 1.5): s.box(b, (x + i * .098, -.070, .078), (.010, .050, .044), .012, .006)
    s.box(b, (x, .305, .066), (.070, .055, .056), .020, .012); [s.box(b, (x + sg * .095, .275, .050), (.022, .045, .046), .014, .008) for sg in (1, -1)]; s.under((0, 0, .003), (0, 0, -1), .010, 2); return s
def toes():
    out = []; b = 'HeelL'; x = A_[0]
    for i in (-1, 0, 1):
        u = unit((.13 * i, -1, 0)); r = V(-u[1], u[0], 0); a = V(x + i * .100, -.080, .074); L = .185 + .025 * (i == 0); s = Sculpt(.008).box(b, a + u * L * .50 - V(0, 0, .010), (.037, L * .44, .052), .014, axes=(r, -u, (0, 0, 1))); s.limb(b, [(*(a - r * .018), .050), (*(a + r * .018), .050)], .008, n=2); s.box(b, a + u * L * .86 - V(0, 0, .022), (.043, .040, .044), .018, .010, axes=(r, -u, (0, 0, 1))); s.box(b, a + u * L * .40 + V(0, 0, .044), (.030, L * .24, .010), .006, .004, axes=(r, unit(-u + V(0, 0, .12)), unit(u * .12 + V(0, 0, 1)))); s.under(a + u * L * .92 + V(0, 0, .02), unit(u + V(0, 0, .9)), .014, 2); s.under((0, 0, .003), (0, 0, -1), .010, 2); out.append(Piece.of('toe', dented(s.field(.0058), .004, 8, 20 + i), MAT['fist'], 620, b))
    out.append(Piece('knuckle', *lathe([(0, -.168), (.020, -.168), (.027, -.160), (.027, .160), (.020, .168), (0, .168)], (x, -.080, .074), (1, 0, 0), 12), MAT['steel'], b)); return out
HD = V(0, -.095, -.085)
def helm():
    # A riveter's hood in iron: a brow like a lintel over one slit, a ridge down the middle, a grille where a mouth would be.
    b = 'Skull'; s = Sculpt(.02); s.limb(b, [(0, -.27, 2.46, .150, .150), (0, -.36, 2.44, .155, .155)], .03, n=3, wide=(1, 0, 0)); s.box(b, (0, -.38, 2.37), (.145, .150, .120), .045); s.box(b, (0, -.430, 2.465), (.168, .135, .040), .018, .012, axes=((1, 0, 0), unit((0, 1, .10)), unit((0, -.10, 1)))); s.box(b, (0, -.47, 2.275), (.105, .085, .060), .022, .02, axes=((1, 0, 0), unit((0, 1, -.25)), unit((0, .25, 1))))
    for sg in (1, -1): s.under((sg * .150, -.50, 2.36), (sg * .62, -.78, 0), .012, 2)
    s.limb(b, [(0, -.22, 2.60, .014, .03), (0, -.36, 2.595, .018, .04), (0, -.52, 2.545, .016, .035), (0, -.580, 2.46, .014, .03)], .012, wide=(1, 0, 0)); s.box(None, (0, -.56, 2.388), (.128, .10, .0145), .006, .004, op=1); s.box(None, (0, -.43, 2.388), (.100, .10, .030), .01, .004, op=1)
    for i in range(-3, 4): s.box(None, (i * .0265, -.58, 2.270), (.0070, .10, .036), .004, .003, op=1)
    s.box(None, (0, -.42, 2.275), (.080, .08, .035), .01, .004, op=1); return moved(s, HD)
def furnace():
    # The hearth: a thick iron mouth, bars, and the coals packed behind them.
    out = []; b = 'Withers'; r = np.random.default_rng(4); f = Sculpt(.01).ring(b, MOUTH + V(0, -.050, 0), .225, .034, (0, -1, .02)); f.ring(b, MOUTH + V(0, -.020, 0), .265, .020, (0, -1, .02), .012); out.append(Piece.of('mouth', dented(f.field(.007), .004), MAT['cast'], 1900, b))
    for i, x in enumerate((-.135, -.068, 0, .068, .135)): h = sqrt(.222 ** 2 - x * x); out.append(Piece('bar', *swept([(x, MOUTH[1] - .035 + .010 * (i % 2), MOUTH[2] - h, .013), (x + .004 * (i - 2), MOUTH[1] - .046, MOUTH[2], .0125), (x, MOUTH[1] - .035 + .010 * (i % 2), MOUTH[2] + h, .013)], 8, n=5), MAT['cast'], b))
    out.append(Piece('bar', *swept([(-.215, MOUTH[1] - .058, MOUTH[2] - .045, .014), (0, MOUTH[1] - .066, MOUTH[2] - .055, .014), (.215, MOUTH[1] - .058, MOUTH[2] - .045, .014)], 8, (0, 0, 1), 7), MAT['cast'], b)); s = Sculpt(.004)
    for i in range(52): a, q = r.uniform(0, 2 * pi), sqrt(r.uniform(0, 1)) * .185; z = q * sin(a); A = np.linalg.qr(r.normal(size=(3, 3)))[0]; s.box('Core', MOUTH + V(q * cos(a), .115 + .06 * z / .18 + r.uniform(-.02, .02), z), r.uniform(.026, .046, 3), .012, axes=A)
    s.ball('Core', MOUTH + V(0, .22, 0), (.20, .12, .19), .01); out.append(Piece.of('coal', s.field(.0075), MAT['coal'], 1700, 'Core', dense=.8)); return out
def _front(): return Sculpt(.02).limb('PlateC', [(0, .30, 1.60, .74, .74), (0, .36, 1.88, .955, .955), (0, .42, 2.20, .955, .955)], .02)
def breast(bd):
    # The plate over it: heater-shaped, hung on two lugs, five louvres to breathe through, the foundry's hammer raised above them.
    c = V(0, -.60, 1.875); rg = Sculpt(.02).box('PlateC', c, (.300, .30, .275), .05); [rg.under((sg * .185, -.6, 1.66), (sg * .82, 0, -.57), .03, 2) for sg in (1, -1)]
    for i in range(5): z = 1.735 + .042 * i; w = .150 - .012 * abs(i - 2) - .02 * (i == 0); rg.limb(None, [(-w, -.62, z, .30, .0115), (w, -.62, z, .30, .0115)], .004, op=1, wide=(0, 1, 0))
    def relief(P, d, e):
        x, z = P[:, 0], P[:, 2] - 2.030; top = np.maximum(np.maximum(x - .070, -x - .105), np.maximum(z - .036, .004 + .30 * np.maximum(0, -x - .055) - z)); waist = np.maximum(abs(x) - .026 - .5 * abs(z + .016) ** 1.0, abs(z + .016) - .026); foot_ = np.maximum(abs(x) - .062, abs(z + .044) - .012); h = np.minimum(np.minimum(top, waist), foot_); v = .011 * smooth(h, .004, -.004); hood = sum(.012 * smooth(abs(P[:, 2] - (1.735 + .042 * i + .0165)), .011, .002) * smooth(abs(x), .165, .150) for i in range(5)); return v + hood + .006 * smooth(abs(x), .02, .0) * smooth(P[:, 2], 1.70, 1.67) + .0015 * fbm(P * 14, 3, 5)
    out = [iron('breast', _front(), rg, .0, .030, 'PlateC', 4200, 'plate', .010, .028, .0062, relief, dense=1.25)]; ed = []
    for sg in (1, -1): ed += [(sg * .268, -.62, z) for z in np.linspace(1.80, 2.10, 5)] + [(sg * x, -.62, z) for x, z in ((.232, 1.725), (.180, 1.655))] + [(sg * x, -.62, 2.120) for x in (.065, .150, .225)]
    out.append(rivets(_front(), [(x, y - .3, z) for x, y, z in ed], .030, 'PlateC', .0155, .012)); return out
def lug(sg): p = V(sg * .215, -.535, 2.175); s = Sculpt(.008).box('Withers', p, (.034, .070, .034), .012, axes=((1, 0, 0), unit((0, 1, .30)), unit((0, -.30, 1)))); s.limb('Withers', [(p[0] - .046, p[1] - .045, p[2] - .008, .022), (p[0] + .046, p[1] - .045, p[2] - .008, .022)], .004); return Piece.of('lug', s.field(.006), MAT['cast'], 420, 'Withers')
def hull(bd):
    # Hooped like a barrel and shingled like a roof: each course of plate laps the one under it, the front left open for the hearth.
    out = []; Z = (1.600, 1.725, 1.850, 1.975, 2.100)
    for i, (a, b) in enumerate(zip(Z, Z[1:] + (2.52,))):
        rg = Sculpt(.01).box('Withers', (0, -.05, (a + b) / 2 - .010), (.75, .70, (b - a) / 2 + .014), .006); rg.ball(None, MOUTH + V(0, -.05, .01), (.292, .30, .285), .01, op=1); rg.ball(None, (.62, -.17, 2.05), (.20, .205, .205), .01, sym=True, op=1); rg.limb(None, [(0, .1, a - .1, .0045, .6), (0, .1, b + .1, .0045, .6)], .002, op=1) if i % 2 else rg.limb(None, [(.19, .2, a - .1, .0045, .45), (.21, .2, b + .1, .0045, .45)], .002, op=1, sym=True)
        out.append(iron(f'strake{i}', bd, rg, .004 + .008 * (i % 2), .018, 'Withers', 1350, 'iron', .006, .018, .0088, lambda P, d, e, i=i, a=a: .012 * smooth(P[:, 2], a + .075, a) + .0022 * fbm(P * 11, 3, i) - .006 * smooth(cells(P * 6., i + 20)[0], .22, .0)))
        th = np.linspace(-2.35, 2.35, 27); out.append(rivets(bd, [(sin(t) * .9, .9 * cos(t) - .05, a + .030) for t in th if abs(sin(t) * .9) < .80], .030 + .008 * (i % 2), 'Withers', .0125, .009))
    # Two forged hoops over the lot, bolted at the flanks.
    for z, w in ((1.720, .027), (2.090, .025)):
        rg = Sculpt(.006).box('Withers', (0, -.05, z), (.75, .70, w), .006); rg.ball(None, MOUTH + V(0, -.05, 0), (.300, .30, .292), .006, op=1); rg.ball(None, (.62, -.17, 2.05), (.20, .205, .205), .006, sym=True, op=1); out.append(iron('hoop', bd, rg, .034, .018, 'Withers', 800, 'cast', .0, .01, .0075)); P, N = core('Withers').on([(.9, .25, z), (-.9, .25, z), (.35, .9, z), (-.35, .9, z)], 9); out.append(Piece('bolt', *joined(*[bolt(p + n * .052, n, .022, .020) for p, n in zip(P, N)]), MAT['iron'], 'Withers'))
    # Below: iron staves over the brick of the waist, a girdle, and an apron plate in front.
    for i, t in enumerate(np.linspace(0, 2 * pi, 9)[:-1] + pi / 8): p, n = core('Spine').on([(sin(t) * .6, .03 - cos(t) * .6, 1.40)], 9); d = V(sin(t), -cos(t), 0); x = V(cos(t), sin(t), 0); rg = Sculpt(.006).box('Spine', p[0], (.026, .12, .135), .006, axes=(x, d, (0, 0, 1))); out.append(iron('stave', bd, rg, .002, .020, 'Spine', 300, 'cast', .0, .01, .008))
    rg = Sculpt(.01).box('Croup', (0, .08, 1.225), (.6, .6, .045), .008); out.append(iron('girdle', bd, rg, .010, .026, 'Croup', 1500, 'cast', .007, .016, .0085)); out.append(rivets(bd, [(sin(t) * .8, .08 - cos(t) * .8, 1.225) for t in np.linspace(0, 2 * pi, 19)[:-1]], .036, 'Croup', .015, .011))
    rg = Sculpt(.02).box('Croup', (0, -.2, 1.06), (.165, .25, .150), .03); [rg.under((sg * .10, -.2, .92), (sg * .80, 0, -.6), .02, 2) for sg in (1, -1)]; out.append(iron('apron', bd, rg, .014, .022, 'Croup', 1100, 'plate', .008, .020, .0075)); out.append(rivets(bd, [(sg * .125, -.5, z) for sg in (1, -1) for z in (1.17, 1.10, 1.03)], .036, 'Croup', .013, .010))
    rg = Sculpt(.02).box('Croup', (0, .5, 1.07), (.185, .30, .145), .03); out.append(iron('seat', bd, rg, .014, .022, 'Croup', 1000, 'iron', .008, .020, .0085)); return out
def stacks():
    # Two chimneys raked back, one taller, soot down their sides; a steam dome, a valve wheel, and pipe between them.
    out = []; b = 'Withers'
    for sg, L, r, d in ((1, .66, .100, unit((.12, .34, 1))), (-1, .44, .090, unit((-.17, .40, 1)))):
        p = V(sg * .235, .105, 2.17); q = [(r * 1.42, .0), (r * 1.42, .035), (r * 1.12, .055), (r * 1.02, .09), (r * .98, L * .36), (r * 1.13, L * .38), (r * 1.13, L * .43), (r * .97, L * .45), (r * .94, L * .78), (r * 1.0, L * .86), (r * 1.24, L * .95), (r * 1.30, L * .975), (r * 1.30, L), (r * 1.20, L * 1.008), (r * 1.02, L * .985), (r * .84, L * .90), (r * .78, L * .62), (r * .5, L * .50), (0, L * .48)]
        out.append(Piece('stack', *lathe(q, p, d, 26), MAT['stack'], b, dense=1.)); x = axes(d); out.append(Piece('rivet', *joined(*[stud(p + d * h + (x[0] * cos(a) + x[1] * sin(a)) * rr, x[0] * cos(a) + x[1] * sin(a), .010, .008, 7) for h, rr, n in ((L * .405, r * 1.13, 10), (.018, r * 1.42, 8)) for a in np.linspace(0, 2 * pi, n + 1)[:-1]]), MAT['iron'], b, dense=.8))
    dn = unit((0, .62, 1)); g, _ = core('Withers').on([V(0, .165, 2.6)], 9); g = g[0]; g, dn = core('Withers').on([V(0, .165, 2.40)], 9); g, dn = g[0], unit(dn[0] + V(0, 0, .4)); base = g + dn * .012
    out.append(Piece('dome', *lathe([(.150, -.03), (.150, .026), (.142, .034), (.112, .036), (.106, .046), (.104, .095), (.086, .140), (.050, .166), (.020, .172), (.020, .200), (.030, .204), (.030, .218), (0, .224)], base, dn, 26), MAT['brass'], b)); ax_ = axes(dn); out.append(Piece('bolt', *joined(*[bolt(base + dn * .032 + (ax_[0] * cos(a) + ax_[1] * sin(a)) * .129, dn, .0105, .012) for a in np.linspace(0, 2 * pi, 11)[:-1]]), MAT['iron'], b, dense=.8))
    c = V(0, .285, 1.93); n = unit((0, 1, .0)); x = axes(n); w = swept([(*(c + n * .065 + (x[0] * cos(a) + x[1] * sin(a)) * .092), .0125) for a in np.linspace(0, 2 * pi, 25)[:-1]], 8, n, closed=True); sp = [swept([(*(c + n * .062), .010), (*(c + n * .065 + (x[0] * cos(a) + x[1] * sin(a)) * .090), .008)], 6, n) for a in np.linspace(0, 2 * pi, 6)[:-1]]; hub = lathe([(.052, -.03), (.052, .012), (.030, .020), (.026, .050), (.030, .055), (.030, .078), (.012, .084), (0, .084)], c, n, 14); out.append(Piece('wheel', *joined(w, *sp, hub), MAT['brass'], b))
    # Steam goes from the dome, over the shoulder of the boiler, and down into the waist: both ends run into a bolted flange.
    lo, ln = core('Spine').on([(sg * .20, .6, 1.44) for sg in (1, -1)], 9)
    for i, sg in enumerate((1, -1)):
        q0 = base + dn * .075; e0, e1 = lo[i] + ln[i] * .03, ln[i]; out.append(Piece('pipe', *swept([(*(q0 + V(sg * .06, .01, 0)), .024), (*(q0 + V(sg * .150, .03, .005)), .024), (sg * .225, .315, 2.19, .024), (sg * .250, .345, 2.02, .024), (sg * .250, .335, 1.84, .024), (sg * .240, .310, 1.66, .024), (*(e0 + e1 * .055 + V(0, 0, .07)), .024), (*(e0 + e1 * .035), .024), (*(e0 - e1 * .05), .024)], 12, n=34), MAT['brass'], lambda v: (lambda k: {'Withers': k, 'Spine': 1 - k})(smooth(v[:, 2], 1.50, 1.70)))); x_ = axes(e1)
        out.append(Piece('collar', *joined(lathe([(.058, -.03), (.058, .012), (.050, .018), (.034, .020), (.034, .034), (0, .036)], e0, e1, 14), *[bolt(e0 + e1 * .016 + (x_[0] * cos(a) + x_[1] * sin(a)) * .046, e1, .0065, .008) for a in np.linspace(0, 2 * pi, 6)[:-1]]), MAT['cast'], 'Spine')); u = unit(V(sg, .28, .05)); out.append(Piece('collar', *joined(lathe([(.044, -.012), (.044, .010), (.036, .016), (0, .018)], q0 + u * .098, u, 14)), MAT['cast'], b))
        for z, y in ((1.93, .342), (1.68, .314)): out.append(Piece('collar', *lathe([(.034, -.016), (.037, -.012), (.037, .012), (.034, .016), (0, .017)], (sg * (.2505 if z > 1.8 else .2415), y, z), (0, 0, -1), 14), MAT['cast'], b)); out.append(Piece('clip', *swept([(sg * .245, y, z, .012, .006), (sg * .245, y - .09, z - .0, .012, .006)], 6, (0, 0, 1)), MAT['cast'], b))
    return out
def drum(at, ax, r, w, b, mat='cast'):
    # A trunnion: the pin a joint turns on, capped and bolted.
    ax = unit(ax); m = [lathe([(0, -w), (r * .8, -w), (r, -w + .012), (r, w - .012), (r * .82, w), (r * .60, w), (r * .56, w - .012), (r * .36, w - .012), (r * .33, w + .010), (r * .22, w + .016), (0, w + .016)], at, ax, 15)]; x = axes(ax); m += [stud(np.asarray(at, float) + ax * (w - .002) + (x[0] * cos(a) + x[1] * sin(a)) * r * .70, ax, r * .10, .010, 6) for a in np.linspace(0, 2 * pi, 7)[:-1]]; return Piece('drum', *joined(*m), MAT[mat], b)
def rod(a, c, r, b, r2=None): a, c = np.asarray(a, float), np.asarray(c, float); d = unit(c - a); L = np.linalg.norm(c - a); r2 = r2 or r * 1.7; return [Piece('rod', *lathe([(0, 0), (r, 0), (r, L), (0, L)], a, d, 12), MAT['steel'], b), Piece('sleeve', *lathe([(0, 0), (r2, 0), (r2, L * .46), (r2 * 1.22, L * .47), (r2 * 1.22, L * .53), (r * 1.1, L * .545)], a, d, 14), MAT['cast'], b)]
def arm(bd):
    out = []; b = 'ShoulderL'; d = unit(E_ - S_); Ax = axes(d, (0, 1, 0)); o = V(*Ax[1]) * (1 if Ax[1][0] > 0 else -1)
    # Upper arm: channel irons over stone, two rams beside them.
    for sg in (1, -1): rg = Sculpt(.01).box(b, lerp(S_, E_, .50) + o * .10 * sg, (.080, .11, .185), .014, axes=(V(0, 1, 0), o, d)); out.append(iron('channel', bd, rg, .004, .024, b, 420, 'iron', .010, .018)); out.append(rivets(bd, [lerp(S_, E_, t) + o * .4 * sg + V(0, y, 0) for t in (.30, .50, .70) for y in (-.055, .055)], .026, b, .0125, .010))
    for y in (-1, 1): out += rod(lerp(S_, E_, .16) + V(0, y * .180, 0), lerp(S_, E_, 1.0) + V(0, y * .112, 0), .022, b)
    out += [drum(E_ + V(0, 0, 0), o, .135, .165, 'ForeL'), drum(S_ + o * .02, (1, 0, -.1), .175, .13, b)]
    # Forearm: a hammer's cylinder. Two shells, three bands, cooling fins where it runs hottest, twin guide rods to the collar.
    b = 'ForeL'; d = unit(W_ - E_); x, y, _ = axes(d)
    for sg in (1, -1): rg = Sculpt(.012).box(b, lerp(E_, W_, .60) + x * sg * .135, (.129, .30, .215), .02, axes=(x, y, d)); rg.limb(None, [(*(lerp(E_, W_, t) + x * sg * .4 + y * u), .018, .018) for t, u in ((.52, -.055), (.72, -.055))], .006, op=1, n=2); rg.limb(None, [(*(lerp(E_, W_, t) + x * sg * .4 + y * u), .018, .018) for t, u in ((.52, .055), (.72, .055))], .006, op=1, n=2); out.append(iron('vambrace', bd, rg, .004, .026, b, 1150, 'plate', .010, .024, .0075, lambda P, dd, e: .0022 * fbm(P * 12, 3, 8) - .008 * smooth(cells(P * 7, 31)[0], .24, 0)))
    for t, w in ((.385, .020), (.845, .030)): rg = Sculpt(.006).box(b, lerp(E_, W_, t), (.4, .4, w), .006, axes=(x, y, d)); out.append(iron('band', bd, rg, .024, .020, b, 560, 'cast', 0, .01, .0075, dense=.9)); P, N = core('ForeL').on([lerp(E_, W_, t) + (x * cos(a) + y * sin(a)) * .5 for a in np.linspace(0, 2 * pi, 9)[:-1] + .39], 9); out.append(Piece('bolt', *joined(*[bolt(p + n * .043, n, .0145, .013) for p, n in zip(P, N)]), MAT['iron'], b, dense=.8))
    fins = []
    for i in range(5): t = .115 + .040 * i; r = .188 + .008 * i; fins.append(lathe([(.10, -.0075), (r, -.0075), (r + .006, -.003), (r + .006, .003), (r, .0075), (.10, .0075)], lerp(E_, W_, t), d, 26))
    out.append(Piece('fin', *joined(*fins), MAT['cast'], b, dense=.8))
    out.append(Piece('collar', *lathe([(.10, -.09), (.200, -.09), (.222, -.076), (.222, -.040), (.190, -.028), (.176, .030), (.196, .046), (.196, .076), (.15, .084), (0, .084)], W_, d, 28), MAT['cast'], 'FootL')); return out
def hand():
    out = [Piece.of('fist', dented(fist().field(.0066), .007, 6.5, 3), MAT['fist'], 2300, 'FootL', dense=1.05)]; x0 = W_[0]
    # Knuckle pins, and an iron guard strapped over the back of the hand.
    out += digits()
    fb = fist(); rg = Sculpt(.012).box('FootL', (x0, -.36, .545), (.35, .35, .030), .008); out.append(iron('cuff', fb, rg, .004, .022, 'FootL', 850, 'plate', .007, .016, .0072)); out.append(Piece('bolt', *joined(*[bolt(p + n * .026, n, .020, .016) for p, n in zip(*fb.on([(x0 + a * .5, -.36 + c * .5, .545) for a, c in ((1, .15), (.4, 1), (-.4, 1), (-1, .15))], 9))]), MAT['iron'], 'FootL')); return out
def leg(bd):
    out = []; b = 'HaunchL'; d = unit(K_ - H_); x, y, _ = axes(d); out.append(drum(H_ + V(.10, 0, 0), (1, 0, 0), .165, .125, b))
    rg = Sculpt(.02).box(b, lerp(H_, K_, .50) + V(0, -.12, 0), (.155, .13, .195), .035, axes=(x, y, d)); out.append(iron('cuisse', bd, rg, .008, .024, b, 950, 'plate', .010, .022)); rg = Sculpt(.02).box(b, lerp(H_, K_, .48) + V(.02, .14, 0), (.13, .12, .15), .03, axes=(x, y, d)); out.append(iron('hamplate', bd, rg, .008, .020, b, 560, 'iron', .008, .020)); out.append(rivets(bd, [lerp(H_, K_, t) + x * a * .35 + V(0, -.35, 0) for t in (.28, .50, .72) for a in (-.32, .32)], .032, b, .0135, .010))
    b = 'CalfL'; d = unit(A_ - K_); x, y, _ = axes(d); out.append(drum(K_, (1, 0, 0), .118, .155, b)); kn = Sculpt(.02).ball(b, K_ + V(0, -.085, .005), (.115, .090, .120), .02); kn.under(K_ + V(0, -.045, 0), (0, 1, 0), .012, 2); kn.limb(b, [(*(K_ + V(0, -.16, .10)), .012), (*(K_ + V(0, -.182, 0)), .014), (*(K_ + V(0, -.155, -.10)), .012)], .014); out.append(Piece.of('poleyn', dented(kn.field(.0072), .004, 8), MAT['plate'], 700, b))
    rg = Sculpt(.02).box(b, lerp(K_, A_, .58) + V(0, -.12, 0), (.145, .14, .165), .03, axes=(x, y, d)); out.append(iron('greave', bd, rg, .008, .026, b, 950, 'plate', .010, .022)); rg = Sculpt(.006).box(b, lerp(K_, A_, .80), (.4, .4, .020), .006, axes=(x, y, d)); out.append(iron('band', bd, rg, .030, .018, b, 480, 'cast', 0, .01, .0075)); out += rod(lerp(K_, A_, .22) + V(0, .185, 0), lerp(K_, A_, 1.02) + V(0, .160, .02), .019, b)
    out.append(Piece.of('boot', dented(boot().field(.0066), .005, 7, 5), MAT['fist'], 1500, 'HeelL')); out += toes(); out.append(Piece('collar', *lathe([(.10, -.03), (.165, -.03), (.178, -.018), (.178, .018), (.165, .03), (.10, .03)], A_ + V(0, -.004, .095), unit(K_ - A_), 26), MAT['cast'], 'HeelL')); return out
def pauldron():
    # Three lames over a block-headed cap, each kicked out at its hem, the top one keeled; big as a shield, because it is one.
    b = 'PlateL'; c = V(.625, -.18, 2.09); t = unit((.40, -.04, 1)); u = axes(t, (0, 1, 0)); y, x = u[0], u[1] * (1 if u[1][0] > 0 else -1); out = []; cap = Sculpt(.03).box(b, c - t * .02, (.300, .255, .215), .07, axes=(y, x, t))
    for a, n in ((y, 1), (y, -1), (x, 1)): cap.under(c + a * n * .255 + t * .12, unit(a * n * .62 + t * .78), .05, 2)
    for p in (1, -1): cap.under(c + y * p * .235 + x * .195, unit(y * p + x * 1.1 - t * .1), .035, 2)
    for i, (lo, hi, off) in enumerate(((.045, .40, .030), (-.055, .085, .014), (-.150, -.015, .0))):
        rg = Sculpt(.01).box(b, c + t * (lo + hi) / 2, (.5, .5, (hi - lo) / 2), .008, axes=(y, x, t)); rg = rg if i == 0 else rg.box(None, c - x * .5 - t * .1, (.6, .30 + .03 * i, .8), .01, op=1, axes=(y, x, t))
        def ex(P, d, e, i=i, lo=lo): q = P - c; keel = .030 * smooth(abs(q @ y), .040, .014) * smooth(q @ t, .02, .10) if i == 0 else 0; return keel + .034 * smooth(q @ t, lo + .085, lo) + .0025 * fbm(P * 10, 3, 6 + i) - .008 * smooth(cells(P * 5.5, 12 + i)[0], .20, 0)
        out.append(iron(f'lame{i}', cap, rg, off, .024, b, (2000, 1300, 1250)[i], 'plate', .009, .020, .0070, ex)); P = [c + t * (lo + .034) + (y * cos(a) + x * sin(a)) * .6 for a in np.linspace(-.35, pi + .35, 11)]; out.append(rivets(cap, P, off + .046, b, .0155, .012))
    P, N = cap.on([c + t * .5 + y * a + x * .02 for a in (-.13, .13)], 9); out.append(Piece('bolt', *joined(*[bolt(p + n * .054, n, .030, .026) for p, n in zip(P, N)]), MAT['cast'], b)); return out
def head():
    h = helm(); out = [Piece.of('helm', dented(h.field(.0052), .003, 9, 7), MAT['plate'], 3100, 'Skull', dense=1.4)]; out.append(Piece('eye', *swept([(x, -.462 + .10 * x * x * 6 + HD[1], 2.388 + HD[2], .020, .012) for x in np.linspace(-.105, .105, 9)], 8, (0, 0, 1)), MAT['eye'], 'Skull', dense=1.2)); out.append(Piece('throat', *swept([(x, -.455 + HD[1], 2.272 + HD[2], .030, .010) for x in np.linspace(-.075, .075, 5)], 8, (0, 0, 1)), MAT['throat'], 'Skull', dense=.8)); out.append(rivets(h, [(sg * x, y + HD[1], 2.465 + HD[2]) for sg in (1, -1) for x, y in ((.3, -.33), (.3, -.41), (.16, -.75), (.07, -.8))], 0, 'Skull', .011, .009))
    g = Sculpt(.012); g.limb('Nape', [(.265 * sin(a), -.27 - .215 * cos(a), 2.155 + .06 * (1 - cos(a)) , .020, .058) for a in np.linspace(-2.2, 2.2, 25)], .006, wide=(1, 0, 0), n=49); out.append(Piece.of('gorget', dented(g.field(.0075), .003), MAT['iron'], 1500, 'Withers')); return out
def build(size=2048, fine=.0095, layout=True):
    ps = []; bd = None
    for k, n in (('Croup', 1500), ('Spine', 1700), ('Withers', 2600), ('Nape', 500), ('ShoulderL', 1000), ('ForeL', 600), ('HaunchL', 900), ('CalfL', 900)):
        q = k[-1] != 'L'; g = core(k).field(fine); g = courses(g, len(ps)) if q else hewn(g, len(ps)); p = Piece.of('core' + k, g, MAT['brick' if q else 'stone'], n, k, dense=.85); ps += [p] if q else both([p])
    ps += hull(bd) + furnace() + breast(bd) + [lug(1), lug(-1)] + stacks() + head() + both(arm(bd)) + both(hand()) + both(leg(bd)) + both(pauldron()); return Beast(NAME, B, hollow(ps), size, None, .02, 4) if layout else ps
def hewn(g, seed): near = abs(g.g) < .05; P = g.points()[near]; a, b = cells(P * 7.5 + fbm(P * 4, 2, seed)[:, None] * .4, seed); g.g[near] += .012 * smooth(b - a, .10, .0) - .010 * (.4 - np.clip(a, 0, .7)) + .004 * fbm(P * 28, 3, seed); return g
def near(P): return np.linalg.norm((P - MOUTH) * (1, .8, 1), axis=1)
def _heat(m, o, much=1.):
    # Soot above every opening, scale and temper colours round the fire, rust run down from the lap of each plate.
    P = m['P']; n = fbm(P * 13, 4, 7); d = near(P); front = smooth(P[:, 1], -.25, -.42); t = np.clip(smooth(d + n * .06, .40, .24) * front, 0, 1) * much; o['col'] = mix(o['col'], mix(srgb('6b4a3a'), srgb('3b4a66'), np.clip(smooth(d + n * .10, .30, .36), 0, 1)), t * .55); so = np.clip(smooth(P[:, 2], 2.10, 2.60) * (.55 + n) + smooth(d, .5, .2) * front * smooth(P[:, 2], 1.86, 2.05) * (.7 + n) + mats.grime(m, .7), 0, .9); so = so * (1 - .5 * mats.edge(m)); o['col'] = mix(o['col'], srgb('15120f'), so * .8); o['rough'] = np.clip(o['rough'] + so * .3, .1, .97); st = fbm(P * (34, 34, 3.2), 3, 9); r = np.clip(smooth(st, .18, .45) * smooth(m['ao'], 1.0, .55) * 1.3, 0, .7) * (1 - so); o['col'] = mix(o['col'], srgb('5a3220'), r * .75); o['metal'] = o['metal'] * (1 - r) * (1 - so * .7); o['rough'] = np.clip(o['rough'] + r * .3, .1, .97)
    dust = np.clip(smooth(m['N'][:, 2], .45, .95) * (.35 + n) * (1 - so), 0, .45); o['col'] = mix(o['col'], srgb('8a8073'), dust); o['metal'] = o['metal'] * (1 - dust); o['rough'] = np.clip(o['rough'] + dust * .25, .1, .97); return o
def worn(f, much=1.): return lambda m: _heat(m, f(m), much)
def brickm(m):
    P = m['P']; n, fine_ = fbm(P * 30, 4, 2), fbm(P * 130, 3, 3); big = fbm(P * 5, 3, 1); q = mats.pit(m, .02, .30); c = mix(srgb('8c4e36'), srgb('4a2c24'), np.clip(.35 + big * .9 + n * .5, 0, 1)); c = mix(c, srgb('b98a63'), np.clip(mats.edge(m, .06, .5) * .5 + smooth(fine_, .2, .5) * .15, 0, .7)); c = mix(c, srgb('2a211d'), np.clip(q * .8 + mats.grime(m, .8), 0, .92)); d = near(P); hot = smooth(d + n * .07, .56, .22) * (.25 + .75 * q) * np.clip(.7 + n * 1.2, 0, 1.4) * smooth(m['ao'], .15, .5) if False else smooth(d + n * .07, .50, .20) * (.20 + .80 * q) * np.clip(.7 + n * 1.2, 0, 1.4)
    return dict(col=c, rough=np.clip(.88 + .08 * fine_, .5, .98), metal=0., H=.0022 * n + .0009 * fine_, glow=mix(srgb('ff3a08'), srgb('ff9a30'), np.clip(hot, 0, 1)) * (hot * 1.1)[:, None])
def coalm(m):
    P = m['P']; n, f = fbm(P * 26, 4, 2), fbm(P * 90, 3, 5); q = mats.pit(m, .0, .5); hot = np.clip(.45 + n * 1.3 + q * .7 - mats.edge(m, .15, .7) * .5, .05, 1.4); return dict(col=mix(srgb('1a1412'), srgb('6a3a24'), np.clip(hot * .5, 0, 1)), rough=.9, metal=0., H=.0015 * f, glow=mix(mix(srgb('b81800'), srgb('ff5a10'), np.clip(hot * 1.4, 0, 1)), srgb('ffc060'), np.clip(hot * 1.6 - 1.1, 0, 1)) * (hot * 1.7)[:, None])
_fist = mats.metal('5f5c57', .40, .22, '211e1b', '50301c', .7, None, 1.5)
def fistm(m):
    # Bright where it lands, black where it never does.
    o = _heat(m, _fist(m), 0.); P = m['P']; n = fbm(P * 24, 4, 6); w = np.clip(smooth(P[:, 2], .16, .01) * smooth(-m['N'][:, 2], .2, .8) + smooth(-m['N'][:, 1], .5, .9) * smooth(P[:, 2], .48, .2) * .55 + n * .5 - .1, 0, 1) * (P[:, 2] < .6); o['col'] = mix(o['col'], srgb('a8a29a'), w * .55); o['rough'] = np.clip(o['rough'] - w * .22, .2, 1); o['H'] = o['H'] - .0016 * smooth(cells(P * 34, 4)[0], .30, .05) * w; return o
def stackm(m): o = worn(mats.metal('4a4643', .55, .14, '1c1a18', '50301e', .7, None, 1.5))(m); P = m['P']; k = smooth(P[:, 2] + .05 * fbm(P * 12, 3, 3), 2.40, 2.66); o['col'] = mix(o['col'], srgb('0d0b0a'), k * .8); o['metal'] = o['metal'] * (1 - k * .8); o['rough'] = np.clip(o['rough'] + k * .3, 0, .97); return o
MAT = dict(brick=brickm, stone=mats.stone('5d564c', '26231f', '94897a', 1.2, .8), iron=worn(mats.metal('4b4a4e', .50, .16, '1d1b1b', '4e2e1c', .7, None, 1.5)), plate=worn(mats.metal('62636a', .30, .24, '262528', '56341f', .8, None, 1.7)), cast=worn(mats.metal('3a3837', .45, .12, '151312', '4a2a1a', .5, None, 1.4), .5), steel=mats.metal('9a9ca1', .15, .62, '3b3a3c', '5c4330', .3, None, 1.2), brass=worn(mats.metal('8f6b36', .22, .34, '33240f', '3b5144', .7, None, 1.5), .3), fist=fistm, stack=stackm, coal=coalm, eye=mats.plain('30140a', .5, 0, 'ff7a1c', 2.4), throat=mats.plain('2a120a', .6, 0, 'ff4a10', 1.1))
STRIKES = dict(
    Piston=dict(socket='FistTipR', damage=17, reach=2.6, time=(.48, .14, .50), cooldown=.8, advance=.35, radius=.40, weight=1.4, stagger=.8, push=1.8, note='one fist straight out from the shoulder, quick for its size'),
    Hammerfall=dict(socket='FistTipL', damage=28, minimum=1.2, reach=2.7, time=(1.03, .10, .80), cooldown=2., advance=.45, radius=.45, weight=1.2, stagger=1.4, push=1.6, armor=20, note='the left fist right over its head and down'),
    ArmSweep=dict(socket='FistTipR', damage=22, reach=2.4, time=(.70, .25, .65), cooldown=1.6, advance=.25, radius=.45, weight=1.3, stagger=1.1, push=2.6, note='the right arm swung across at the height of a man'),
    Bulwark=dict(socket='PlateC', damage=6, reach=1.8, time=(.40, .90, .50), cooldown=7., advance=.5, radius=.80, weight=.8, stagger=.4, push=2.2, armor=95, note='closes its arms before the furnace and leans on whatever is there'),
    Slam=dict(socket='FistTipL', damage=26, reach=3.4, time=(.95, .15, .85), cooldown=6., advance=.4, radius=1.8, weight=.9, stagger=1.8, push=2., armor=40, blockable=False, note='both fists together; the floor carries it'),
    Vent=dict(socket='Vent', damage=14, reach=2.4, time=(.70, .70, .70), cooldown=7., radius=1.6, weight=.9, stagger=.3, push=.8, armor=30, blockable=False, note='plants itself and breathes the furnace out through the breast plate'),
    Advance=dict(socket='FistTipL', damage=20, minimum=2.5, reach=6.5, time=(.60, 1.20, .80), cooldown=8., advance=4.5, radius=.60, weight=1., stagger=1.4, push=3., armor=50, note='comes on in three great driving strides, fist first'),
    Turnabout=dict(socket='FistTipL', damage=20, reach=2.3, time=(.55, .30, .65), cooldown=2., radius=.50, weight=1.5, stagger=1.1, push=2.6, flank=True, armor=20, note='for whoever has got behind it: the whole body wrenched round, arm out'))
SPEED = 3.1
def rig():
    M = {'L': V(1, 1, 1), 'R': V(-1, 1, 1)}; limbs = {}
    for q in 'LR': limbs['Foot' + q] = Limb('Shoulder' + q, 'Fore' + q, 'Foot' + q, grip=V(.80, -.43, 0) * M[q], blade='Yoke' + q, share=.42); limbs['Heel' + q] = Limb('Haunch' + q, 'Calf' + q, 'Heel' + q, grip=V(.35, -.02, 0) * M[q])
    st = {'Body': (0, .10, -.12), 'Croup': (10, 0, 0), 'Spine': (5, 0, 0), 'Withers': (7, 0, 0), 'Nape': (-6, 0, 0), 'Skull': (-12, 0, 0), 'FootL': (.02, -.16, 0), 'FootR': (-.02, -.02, 0), 'HeelL': (.04, .10, 0), 'HeelR': (-.04, .02, 0)}
    R = Rig(B, limbs, [], 'Croup', st); k = 1.15; four = dict(HeelL=.0, FootL=.26, HeelR=.5, FootR=.76); bound = dict(HeelL=.0, HeelR=.14, FootL=.46, FootR=.60); Z3 = (0, 0, 0)
    dead = {'Body': (.05, .30, -.62), 'Croup': (46, 6, 8), 'Spine': (12, 0, 4), 'Withers': (14, 0, 6), 'Nape': (16, 14, 0), 'Skull': (14, 16, 10), 'FootL': (.18, -.62, .22), 'FootR': (-.10, -.30, .20), 'HeelL': (.10, .50, .21), 'HeelR': (-.12, .38, .20), 'FootL.turn': (-70, -20, 0), 'FootR.turn': (-62, 30, 0), 'HeelL.turn': (55, 14, 0), 'HeelR.turn': (50, -14, 0)}
    rest = {**{q: Z3 for q in st}, 'Body': (0, .06, -.07), 'Croup': (7, 0, 0), 'Withers': (5, 0, 0), 'Skull': (-2, 0, 0), 'FootL': (0, -.10, 0), 'FootR': (0, -.06, 0), 'HeelL': (.02, .06, 0), 'HeelR': (-.02, .06, 0)}
    w = Walker(R, STRIKES, SPEED, k, 'Croup', 'Skull', (four, .70, .10, 16, 1.02), (bound, .46, .15, 24, .66), ('FootL', 'FootR'), chest='Withers', neck='Nape', rest=rest, dead=dead, heavy=2., bob=.8, roll=.9, look=.9, spine=('Spine',), gallop=.45, droop=.5); w.common(); C, go, v = R.clip, w.go, w.v; o = lambda x, y, z: v('Body', (x, y, z)); step = w.step; fl = lambda *a: v('FootL', a or Z3); fr = lambda *a: v('FootR', a or Z3)
    a, q, e, L = w.T('Piston'); h = a + q * .55
    go('Piston', {'Body': {a * .7: o(.03, .14, -.02), h: o(-.02, -.26, -.05), e + .06: o(-.02, -.28, -.06)}, 'Croup': {a * .7: (0, -14, 0), h: (4, 16, 0), e + .06: (4, 17, 0)}, 'Withers': {a * .7: (-4, -26, 4), h: (4, 24, -3), e + .06: (5, 26, -3)}, 'Nape': {a * .7: (0, 20, 0), h: (-4, -20, 0)}, 'Skull': {a * .7: (0, 18, 0), h: (-2, -18, 0)},
        'FootR': {a * .22: fr(), a * .7: fr(.10, .52, 1.12), a - .04: fr(.10, .50, 1.18), h: fr(.52, -1.42, 1.26), e + .05: fr(.54, -1.44, 1.22), e + .22: fr(.26, -.50, .70), L - .05: fr()}, 'FootR.turn': {a * .25: Z3, a * .7: (-76, 0, 0), a - .04: (-84, 0, 0), h: (-90, 0, 14), e + .05: (-88, 0, 14), e + .25: (-40, 0, 0), L - .06: Z3}, 'HeelL': step('HeelL', a - .16, h, (0, -.24, 0), e + .22, .10, L - .02)})
    a, q, e, L = w.T('Hammerfall'); h = a + q * .8
    go('Hammerfall', {'Body': {a * .3: o(0, .08, -.10), a * .78: o(.03, .16, .06), a - .05: o(.03, .12, .08), h: o(-.02, -.24, -.14), e + .2: o(-.02, -.24, -.17)}, 'Croup': {a * .3: (6, 4, 0), a * .78: (-10, 8, 3), a - .05: (-10, 8, 3), h: (14, -8, -2), e + .2: (15, -8, -2)}, 'Spine': {a * .78: (-6, 0, 0), h: (8, 0, 0), e + .2: (8, 0, 0)}, 'Withers': {a * .3: (6, 8, 0), a * .78: (-16, 20, 10), a - .05: (-17, 20, 10), h: (16, -16, -5), e + .2: (17, -16, -5)}, 'Nape': {a * .78: (10, -14, 0), h: (-14, 12, 0), e + .2: (-14, 12, 0)}, 'Skull': {a * .78: (12, -14, 0), h: (-14, 8, 0)},
        'FootL': {a * .16: fl(), a * .45: fl(.10, .10, 1.10), a * .78: fl(-.22, .40, 3.12), a - .05: fl(-.24, .52, 3.10), a + q * .35: fl(-.42, -1.05, 2.05), h: fl(-.44, -1.12, 0), e + .24: fl(-.44, -1.12, 0), e + .42: fl(-.30, -.60, .22), L - .06: fl()}, 'FootL.turn': {a * .2: Z3, a * .45: (-80, 0, 0), a * .78: (-168, 0, 0), a - .05: (-176, 0, 0), a + q * .35: (-92, 0, 0), h: Z3, e + .24: Z3}, 'HeelR': step('HeelR', a - .16, a + q * .5, (0, -.24, 0), e + .34, .10, L - .02)})
    a, q, e, L = w.T('ArmSweep'); m_ = a + q * .5
    go('ArmSweep', {'Body': {a * .7: o(.08, .10, -.03), m_: o(-.02, -.20, -.06), e: o(-.08, -.20, -.07), e + .1: o(-.08, -.18, -.07)}, 'Croup': {a * .7: (0, -22, 3), m_: (4, 8, 0), e: (4, 24, -3), e + .1: (4, 26, -3)}, 'Spine': {a * .7: (0, -10, 0), e: (0, 10, 0)}, 'Withers': {a * .7: (-4, -34, 6), m_: (6, 6, 0), e: (6, 36, -6), e + .1: (5, 40, -6)}, 'Nape': {a * .7: (0, 28, 0), m_: (-2, -6, 0), e: (-2, -26, 0)}, 'Skull': {a * .7: (0, 26, 0), m_: (-4, -6, 0), e: (-4, -24, 0)},
        'FootR': {a * .2: fr(), a * .7: fr(-.95, .62, .92), a - .04: fr(-1.0, .60, .96), a + q * .28: fr(-.80, -.90, .84), m_: fr(.42, -1.56, .78), e: fr(1.72, -.92, .82), e + .10: fr(1.84, -.60, .86), e + .30: fr(.8, -.40, .5), L - .06: fr()}, 'FootR.turn': {a * .22: Z3, a * .7: (-68, -62, 0), a - .04: (-72, -66, 0), a + q * .28: (-78, -24, 0), m_: (-78, 16, 0), e: (-76, 66, 0), e + .1: (-74, 78, 0), e + .34: (-30, 20, 0), L - .08: Z3}, 'HeelR': step('HeelR', a - .10, m_, (-.02, -.22, 0), e + .24, .10, L - .02)})
    a, q, e, L = w.T('Bulwark'); f = lambda c, s_, d=0.: {f'Foot{c}': {a * .2 + d: v('Foot' + c), a * .8 + d: v('Foot' + c, (s_ * -.46, -.52, 1.86)), a + .10: v('Foot' + c, (s_ * -.50, -.86, 1.90)), e - .1: v('Foot' + c, (s_ * -.50, -.90, 1.86)), e + .10: v('Foot' + c, (s_ * -.40, -.60, 1.3)), L - .08 + d: v('Foot' + c)}, f'Foot{c}.turn': {a * .25: Z3, a * .8: (-172, 0, s_ * 8), e: (-168, 0, s_ * 8), L - .1: Z3}}
    go('Bulwark', {'Body': {a * .8: o(0, .08, -.16), a + .12: o(0, -.22, -.12), a + .34: o(0, -.14, -.14), a + .56: o(0, -.30, -.12), e - .1: o(0, -.26, -.13), e + .12: o(0, -.10, -.10)}, 'Croup': {a * .8: (2, 0, 0), a + .12: (12, 0, 0), a + .56: (14, 0, 0), e: (12, 0, 0)}, 'Withers': {a * .8: (4, 0, 0), a + .12: (12, 3, 0), a + .56: (13, -3, 0), e: (12, 0, 0)}, 'Nape': {a * .8: (12, 0, 0), e: (12, 0, 0)}, 'Skull': {a * .8: (10, 0, 0), e: (8, 0, 0)}, **f('L', 1), **f('R', -1, .04), 'HeelL': step('HeelL', a * .5, a, (.06, -.26, 0), e + .1, .08, L - .12), 'HeelR': step('HeelR', a + .28, a + .50, (-.06, -.22, 0), e + .28, .08, L - .01)})
    a, q, e, L = w.T('Slam'); h = a + q * .7
    go('Slam', {'Body': {a * .25: o(0, .08, -.14), a * .74: o(0, .22, .08), a - .05: o(0, .20, .11), h: o(0, -.18, -.20), e + .16: o(0, -.18, -.24), e + .42: o(0, -.08, -.10)}, 'Croup': {a * .25: (6, 0, 0), a * .74: (-16, 0, 0), a - .05: (-18, 0, 0), h: (18, 0, 0), e + .16: (19, 0, 0)}, 'Spine': {a * .74: (-10, 0, 0), h: (10, 0, 0), e + .16: (10, 0, 0)}, 'Withers': {a * .25: (8, 0, 0), a * .74: (-20, 0, 0), a - .05: (-22, 0, 0), h: (18, 0, 0), e + .16: (20, 0, 0)}, 'Nape': {a * .74: (12, 0, 0), h: (-16, 0, 0)}, 'Skull': {a * .74: (18, 0, 0), h: (-18, 0, 0), e + .2: (-16, 0, 0)},
        **{f'Foot{c}': {a * .2: v('Foot' + c), a * .45: v('Foot' + c, (s_ * -.10, -.20, 1.2)), a * .74: v('Foot' + c, (s_ * -.40, .42, 3.05)), a - .05: v('Foot' + c, (s_ * -.42, .54, 3.02)), a + q * .3: v('Foot' + c, (s_ * -.46, -1.0, 2.0)), h: v('Foot' + c, (s_ * -.46, -1.02, 0)), e + .28: v('Foot' + c, (s_ * -.46, -1.02, 0)), e + .46 + .08 * (s_ < 0): v('Foot' + c, (s_ * -.24, -.5, .18)), L - .12 + .08 * (s_ < 0): v('Foot' + c)} for c, s_ in (('L', 1), ('R', -1))}, **{f'Foot{c}.turn': {a * .24: Z3, a * .45: (-86, 0, 0), a * .74: (-166, 0, 0), a - .05: (-176, 0, 0), a + q * .3: (-92, 0, 0), h: Z3, e + .28: Z3} for c in 'LR'}})
    # Vent: planted on both fists, drawn back like a bellows, then everything it has through the louvres.
    a, q, e, L = w.T('Vent'); shake = lambda t: {} if not a < t < e else {'Withers': V(1.4 * sin(t * 62), 1.0 * sin(t * 47), 0), 'Skull': V(1.6 * sin(t * 55), 0, 1.2 * sin(t * 39)), 'Body': V(.004 * sin(t * 70), .006 * sin(t * 58), 0), 'PlateC': V(3. * abs(sin(t * 50)), 0, 0)}
    C('Vent', L, {'Body': {a * .8: o(0, .22, .0), a + .10: o(0, -.16, -.12), e: o(0, -.20, -.14), e + .3: o(0, 0, -.04)}, 'Croup': {a * .8: (-8, 0, 0), a + .1: (4, 0, 0), e: (4, 0, 0)}, 'Withers': {a * .8: (-14, 0, 0), a + .1: (2, 0, 0), a + .35: (2, 7, 0), e: (3, -7, 0), e + .3: (14, 0, 0)}, 'Nape': {a * .8: (10, 0, 0), a + .1: (-16, 0, 0), e: (-16, 0, 0), e + .3: (10, 0, 0)}, 'Skull': {a * .8: (10, 0, 0), a + .1: (-20, 0, 0), e: (-20, 0, 0), e + .3: (12, 0, 0)}, 'FootL': step('FootL', a * .15, a * .55, (.20, -.14, 0), e + .30, .10, L - .08), 'FootR': step('FootR', a * .4, a * .85, (-.20, -.26, 0), e + .42, .10, L - .01), 'PlateC': {a * .9: Z3, a + .1: (-5, 0, 0), e: (-5, 0, 0), e + .1: Z3}}, shake)
    # The advance: three strides with the left fist carried out in front like a ram.
    a, q, e, L = w.T('Advance'); g = R.gait(dict(HeelL=.0, HeelR=.5, FootR=.25), 3.75, .60, .52, .16, 26)
    def run(t):
        x = min(1., max(0., min((t - (a - .08)) / .10, (e + .10 - t) / .12))); x = x * x * (3 - 2 * x)
        if x <= 0: return {}
        u = ((t - a) / .60) % 1.; c = {n: p * x * (V(.6, .62, 1) if not n.endswith('.turn') else 1) for n, p in g(u).items()}; return {**c, 'Body': V(.05 * wave(u, 1, .1), 0, .035 * wave(u, 2, .1)) * x, 'Croup': V(0, 6 * wave(u, 1), 3 * wave(u, 1, .1)) * x, 'Withers': V(2 * wave(u, 2, .2), -8 * wave(u, 1), 0) * x}
    C('Advance', L, {'Body': {a * .7: o(.02, .20, -.10), a + .12: o(0, -.18, -.06), e: o(0, -.22, -.07), e + .14: o(0, .10, -.14), e + .45: o(0, .02, -.05)}, 'Croup': {a * .7: (2, 10, 0), a + .12: (14, -8, 0), e: (14, -8, 0), e + .14: (2, 0, 0)}, 'Withers': {a * .7: (0, 22, 4), a + .12: (12, -20, 0), e: (12, -20, 0), e + .14: (2, -4, 0)}, 'Nape': {a * .7: (0, -14, 0), a + .12: (-10, 14, 0), e: (-10, 14, 0)}, 'Skull': {a * .7: (0, -14, 0), a + .12: (-12, 14, 0), e: (-12, 14, 0)}, 'FootL': {a * .15: fl(), a * .7: fl(-.04, .56, 1.02), a - .04: fl(-.04, .54, 1.06), a + .14: fl(-.40, -1.12, 1.12), a + .60: fl(-.36, -.98, 1.06), e - .12: fl(-.42, -1.02, 1.10), e: fl(-.44, -1.24, 1.14), e + .16: fl(-.36, -.96, .66), e + .30: fl(-.06, -.44, 0), e + .5: fl(-.06, -.44, 0), L - .15: fl(-.02, -.2, .12), L - .03: fl()}, 'FootL.turn': {a * .2: Z3, a * .7: (-78, 0, 0), a + .14: (-88, 0, 0), e: (-90, 0, 0), e + .16: (-46, 0, 0), e + .28: Z3}}, run)
    a, q, e, L = w.T('Turnabout'); m_ = a + q * .5
    go('Turnabout', {'Body': {a * .7: o(-.06, -.04, -.05), m_: o(.04, .06, -.05), e: o(.10, .10, -.06)}, 'Croup': {a * .7: (4, -22, -2), m_: (0, 14, 0), e: (0, 42, 3), e + .1: (0, 44, 3)}, 'Spine': {a * .7: (2, -10, 0), e: (0, 18, 0)}, 'Withers': {a * .7: (6, -30, -4), m_: (2, 16, 0), e: (0, 48, 6), e + .1: (0, 52, 6)}, 'Nape': {a * .7: (0, 20, 0), m_: (0, 24, 0), e: (0, 22, 0)}, 'Skull': {a * .7: (0, 10, 0), m_: (0, 30, 0), e: (0, 26, 0)},
        'FootL': {a * .18: fl(), a * .7: fl(-.90, -.74, .84), a - .04: fl(-.94, -.74, .88), a + q * .3: fl(.30, -1.10, .92), m_: fl(1.06, .05, .94), a + q * .8: fl(.90, 1.30, .92), e: fl(.42, 1.86, .90), e + .08: fl(.24, 1.94, .88), e + .28: fl(.62, .9, .60), L - .06: fl()}, 'FootL.turn': {a * .22: Z3, a * .7: (-72, -50, 0), a + q * .3: (-76, 30, 0), m_: (-76, 84, 0), a + q * .8: (-76, 140, 0), e: (-76, 164, 0), e + .08: (-76, 168, 0), e + .32: (-34, 70, 0), L - .08: Z3}, 'HeelR': step('HeelR', a * .2, a * .6, (-.06, -.14, 0), e + .30, .08, L - .02), 'HeelL': step('HeelL', a - .06, m_, (.10, .16, 0), e + .2, .08, L - .10)})
    # At its post: down on its fists, head sunk, the fire banked. Then the wake: a tick, a shudder, one arm, the other, the head last.
    low = {**{c: Z3 for c in st}, 'Body': (0, .06, -.30), 'Croup': (15, 0, 0), 'Spine': (8, 0, 0), 'Withers': (12, 0, 0), 'Nape': (14, 0, 0), 'Skull': (16, 0, 0), 'FootL': (-.14, -.14, 0), 'FootR': (.14, -.14, 0), 'HeelL': (.05, .06, 0), 'HeelR': (-.05, .06, 0)}
    C('Dormant', 4., None, lambda u: {'Body': V(0, 0, .004 * wave(u, 1))}, loop=True, base=low)
    tick = lambda t: {} if not .08 < t < .62 else {c: V(*x) * sin(pi * (t - .08) / .54) for c, x in (('Withers', (1.2 * sin(t * 80), 1.4 * sin(t * 61), 0)), ('YokeL', (0, 2.2 * sin(t * 72), 2 * sin(t * 90))), ('YokeR', (0, 2.2 * sin(t * 66), 2 * sin(t * 84))), ('Skull', (1.6 * sin(t * 75), 0, 1.4 * sin(t * 58))))}
    C('Wake', 1.4, {'Body': {.12: (0, .06, -.32), .5: (0, .08, -.24), .85: (0, .12, .0), 1.1: (0, .12, .02)}, 'Croup': {.5: (13, 0, 0), .85: (0, 0, 0), 1.1: (-2, 0, 0)}, 'Spine': {.5: (7, 0, 0), .9: (0, 0, 0)}, 'Withers': {.5: (12, 4, 0), .75: (2, -6, 0), 1.05: (-10, 4, 0)}, 'Nape': {.6: (14, 0, 0), 1.0: (2, 0, 0), 1.2: (-12, 0, 0)}, 'Skull': {.6: (18, 0, 0), .85: (8, 10, 6), 1.0: (4, -8, -4), 1.18: (-18, 0, 0)}, 'FootL': {.45: low['FootL'], .62: (-.02, -.22, .30), .76: fl()}, 'FootR': {.72: low['FootR'], .90: (.02, -.12, .30), 1.04: fr()}, 'FootL.turn': {.45: Z3, .62: (-26, 0, 0), .76: Z3}, 'FootR.turn': {.72: Z3, .90: (-26, 0, 0), 1.04: Z3}}, tick, start=low, end=st); return R
TINT = None
STAGE = dict(eye=V(-4.6, -6.0, 2.9), at=V(0, -.12, 1.35), wide=5.6)
SHOTS = [((-3.2, -5.2, 2.6), (0, -.12, 1.42), 3.35), ((-6, -.13, 1.5), (0, -.12, 1.42), 3.4), ((0, -6, 1.7), (0, -.1, 1.42), 3.2), ((-1.5, -3.2, 2.35), (0, -.42, 2.02), 1.45), ((3.0, 4.6, 3.0), (0, -.05, 1.45), 3.4), ((-1.6, -3.0, 1.3), (-.62, -.30, .55), 1.5)]
FRONT = .45
