# The Scavenger family's flesh and bones: a small, hunched, long-armed people. One anatomy; each creature says how it is built (how broad, how
# heavy, how it is twisted, where its joints are) and what it wears. Everything on trunk and head is written in the measure of the plain
# Scavenger and carried to where this one has that part (Part); the limbs are built from joint to joint.
import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'forge'))
from clothes import *
FORWARD = V(0, -.985, -.17); UPWARD = V(0, -.17, .985)
# Where the joints of the plain one are, left side.
JOINTS = dict(Hip=(0, .045, .555), Chest=(0, .080, .715), Neck=(0, -.012, .965), Head=(0, -.098, .985), Arm=(.160, .012, .888), Elbow=(.256, .036, .618), Palm=(.294, -.165, .455),
              Thigh=(.080, .040, .540), Shin=(.146, -.074, .336), Foot=(.138, .050, .085), Toe=(.152, -.062, .022))


def turn3(nod=0, yaw=0, lean=0):
    # As forge/anim.py has it: + nods forward, + turns to its own left, + leans to its own left.
    a, b, c = np.radians((nod, yaw, lean)); X = np.array([[1, 0, 0], [0, cos(a), -sin(a)], [0, sin(a), cos(a)]]); Y = np.array([[cos(c), 0, sin(c)], [0, 1, 0], [-sin(c), 0, cos(c)]]); Z = np.array([[cos(b), -sin(b), 0], [sin(b), cos(b), 0], [0, 0, 1]]); return Z @ Y @ X
class Part:
    # A rigid part of the trunk: what is written at a place of the plain creature stands here on this one.
    def __init__(s, frm, to, R=None, k=(1, 1, 1)): s.a, s.b, s.R, s.k = np.asarray(frm, float), np.asarray(to, float), np.eye(3) if R is None else R, np.asarray(k, float)
    def __call__(s, x, y, z, *r): p = s.b + s.R @ ((V(x, y, z) - s.a) * s.k); return (*p, *r) if r else p
    def d(s, x, y, z): return unit(s.R @ (V(x, y, z) * s.k))
    @property
    def axes(s): return tuple(s.R[:, i] for i in range(3))
class Face:
    # Places on the head: to its left, out of the face, up; in metres of a head .205 high.
    # warp makes another skull of the same head: x, f: (at which height, how much wider / further out), u: (written height, real height).
    def __init__(s, at, k=1., R=None, warp=None): s.at, s.k = np.asarray(at, float), k; R = np.eye(3) if R is None else R; s.X, s.F, s.U = R @ V(1, 0, 0), R @ FORWARD, R @ UPWARD; s.R = R; w = warp or {}; s.w = {q: np.array(w.get(q, d), float).T for q, d in (('x', [(0, 1), (1, 1)]), ('f', [(0, 1), (1, 1)]), ('u', [(-1, -1), (1, 1)]))}
    def __call__(s, x, f, u, *r): x, f, u = x * np.interp(u, *s.w['x']), f * np.interp(u, *s.w['f']), np.interp(u, *s.w['u']); p = s.at + (s.X * x + s.F * f + s.U * u) * s.k; return (*p, *(np.array(r) * s.k)) if r else p
    def back(s, P): q = (np.asarray(P, float) - s.at) / s.k; u = np.interp(q @ s.U, s.w['u'][1], s.w['u'][0]); return (q @ s.X) / np.interp(u, *s.w['x']), (q @ s.F) / np.interp(u, *s.w['f']), u
    @property
    def axes(s): return s.X, -s.F, s.U


class Goblin:
    # joints: what differs from JOINTS (a name for both sides, or with its L or R). hip, chest, head: how those parts are turned. broad, deep: the
    # trunk against the plain one's. arm, leg: how heavy the limbs. gut: the belly. skull: the head's size. torn: the ear that is half gone. grip: finger curls of the right hand.
    def __init__(s, joints=None, hip=(8, 0, 0), chest=(27, 0, 0), head=(0, 0, 0), seat=(0, .046, .022), crane=(0, -.076, .046), broad=1., deep=1., arm=1., leg=1., gut=1., skull=1., hand=1.16, torn=-1, way=(-.085, -.505, .275), haft=.0155, loose=(26, 38, 34), left=(-.25, -.75, .45), ears=1.12, out=(.52, -.82, .18), sack=(.02, .20, .90), tall=1., face=None):
        s.q = dict(broad=broad, deep=deep, arm=arm, leg=leg, gut=gut, skull=skull, torn=torn, ears=ears); j = {}; s.haft = haft
        # face: what makes it another one's face. warp: the skull (Face); nose: its line from root to lip; wing, bridge: how broad it is; brow: how far each of
        # the five places of the brow is raised, inner to outer; browr: how heavy; eye: radius of the eyeball; lid: how far the upper lid hangs.
        s.face = {**dict(warp=None, nose=None, wing=1., bridge=1., brow=(0, 0, 0, 0, 0), browr=1., eye=.0128, lid=0., scars=True), **(face or {})}
        # seat: how far the hips stand from the plain place; crane: from the root of the neck to the skull. Shoulders and hip joints ride on the parts they grow from.
        Rh, Rc, Rf = turn3(*hip), turn3(*chest), turn3(*head); joints = dict(joints or {}); j['Hip'] = V(*joints.pop('Hip', V(*JOINTS['Hip']) + V(*seat))); s.hip = Part(JOINTS['Hip'], j['Hip'], Rh, (broad * .5 + .5, deep, 1)); j['Chest'] = V(*joints.pop('Chest', s.hip(*JOINTS['Chest']))); s.chest = c = Part(JOINTS['Chest'], j['Chest'], Rc, (broad, deep, tall)); j['Neck'] = c(*JOINTS['Neck']); j['Head'] = V(*joints.pop('Head', j['Neck'] + V(*crane)))
        for g, q in ((1, 'L'), (-1, 'R')):
            m = V(g, 1, 1); j['Arm' + q] = c(*(V(*JOINTS['Arm']) * m)); j['Thigh' + q] = s.hip(*(V(*JOINTS['Thigh']) * m))
            for k in ('Elbow', 'Palm', 'Shin', 'Foot', 'Toe'): j[k + q] = V(*JOINTS[k]) * m
        for k, a in joints.items():
            if k in j: j[k] = V(*a)
            else: j[k + 'L'], j[k + 'R'] = V(*a), V(*a) * (-1, 1, 1)
        s.j = j
        s.h = h = Face(j['Head'], skull, Rf, s.face['warp']); B = s.B = {}
        def b(k, at, up): B[k] = (np.asarray(at, float), up)
        b('Rig', (0, 0, 0), None); b('Hip', j['Hip'], 'Rig'); b('Chest', j['Chest'], 'Hip'); b('Neck', j['Neck'], 'Chest'); b('Head', j['Head'], 'Neck'); b('Jaw', h(0, .010, .020), 'Head'); s.ear = {}
        for g, q in ((1, 'L'), (-1, 'R')):
            e = h(g * .066, -.012, .050); d = unit(h.X * g * out[0] + h.F * out[1] + h.U * out[2]); w = h.U * .95 - h.X * g * .10 - h.F * .22; w = unit(w - d * (w @ d)); s.ear[q] = (e, d, w, unit(np.cross(d, w)) * g); b('Ear' + q, e, 'Head'); b('EarTip' + q, e + d * .070 * ears * skull, 'Ear' + q)
        for q in 'LR': b('Arm' + q, j['Arm' + q], 'Chest'); b('Elbow' + q, j['Elbow' + q], 'Arm' + q); b('Palm' + q, j['Palm' + q], 'Elbow' + q)
        for q in 'LR': b('Thigh' + q, j['Thigh' + q], 'Hip'); b('Shin' + q, j['Shin' + q], 'Thigh' + q); b('Foot' + q, j['Foot' + q], 'Shin' + q); b('Toe' + q, j['Toe' + q], 'Foot' + q)
        c, p = s.chest, s.hip; b('Sack', c(*sack), 'Chest'); b('Scarf', c(.045, -.085, .905), 'Chest'); b('ClothF', p(0, -.045, .52), 'Hip'); b('ClothB', p(0, .130, .53), 'Hip')
        # The hands: the right one is closed round a haft that runs `way`, the left hangs half open.
        def hold(w, e, d, a, curl, sg, **k): h_ = Hand(w, d, a, hand, 4, curl, side=1, thick=1., palm=.074, **k); return h_ if h_.p[0] * sg < 0 else Hand(w, d, a, hand, 4, curl, side=-1, thick=1., palm=.074, **k)
        wr, er, wl, el = j['PalmR'], j['ElbowR'], j['PalmL'], j['ElbowL']; s.HR = hold(wr, er, unit(wr - er) + V(.02, -.05, .03), V(*way), (64, 74, 62), -1, thumb=(46, 34)); s.HL = hold(wl, el, unit(wl - el) + V(-.02, -.02, -.02), V(*left), loose, 1, thumb=(26, 20), spread=.17)
        H = s.HR; H.thumb = [H.w + H.d * H.L * q + H.a * H.wd * x + H.p * o * H.k for q, x, o in ((.26, 1.60, .013), (.52, 2.20, .042), (.80, 1.75, .069), (1.02, 1.05, .077))]
        s.hold = s.HR.w + s.HR.d * s.HR.L * .93 + s.HR.p * (.0125 * hand + haft); s.way = unit(s.HR.a); s.HR.hold = s.hold
        for i in range(3): b(f'DigitL{i}', s.HL.fingers[i][0], 'PalmL'); b(f'DigitR{i}', s.HR.fingers[i][0], 'PalmR')
        b('ThumbL', s.HL.thumb[0], 'PalmL'); b('ThumbR', s.HR.thumb[0], 'PalmR'); b('Tip', s.hold + s.way * .52, 'PalmR')
    J = lambda s, k: s.B[k][0]
    # ---- The body --------------------------------------------------------------------------------------------------------------------------
    def body(s):
        g = Sculpt(.02); s.trunk(g); [s.leg(g, q) for q in 'LR']; s.core = g.copy(); [s.arm(g, q) for q in 'LR']; s.bare = g.copy(); s.neck(g); s.head(g); return g
    def trunk(s, g):
        c, p, q = s.chest, s.hip, s.q; M = lambda *a, **k: g.muscle(*a, sym=False, **k); X, Y = c.d(1, 0, 0), c.d(0, 1, 0); b, f = q['broad'], q['deep']; mid = lambda x, y, z, *r: (*lerp(p(x, y, z), c(x, y, z), smooth(np.array([z]), .57, .70)[0]), *r)
        # pelvis, a hollow waist, and an egg of ribs that leans out over it
        g.limb('Hip', [p(0, .048, .520, .080 * b, .064 * f), p(0, .046, .570, .087 * b, .066 * f), mid(0, .048, .620, .078 * b, .062 * f)], .03, wide=p.d(1, 0, 0))
        g.limb('Chest', [mid(0, .052, .640, .078 * b, .064 * f), mid(0, .060, .700, .092 * b, .078 * f), c(0, .064, .775, .113 * b, .096 * f), c(0, .062, .850, .120 * b, .099 * f), c(0, .048, .915, .100 * b, .082 * f), c(0, .022, .968, .060 * b, .054 * f)], .04, wide=X, n=41)
        g.ball('Hip', mid(0, -.012 - .012 * (q['gut'] - 1), .600), V(.066, .040, .052) * q['gut'], .045); g.ball('Chest', mid(0, .000, .660), V(.066, .040, .045) * q['gut'], .05, axes=c.axes)          # a hungry pot belly
        # the back: a bent spine that shows, long muscles beside it, shoulder blades standing off
        line = [(0, .108, .585), (0, .114, .640), (0, .134, .705), (0, .157, .775), (0, .164, .845), (0, .147, .910), (0, .108, .962), (0, .058, .995), (0, .010, 1.012)]
        g.limb('Chest', [mid(x, y - .022, z, .040 * b, .020) for x, y, z in line[1:]], .03, wide=X)
        for i, v in enumerate(curve(np.array(line), 15)): g.ball('Hip' if i < 2 else 'Chest' if i < 13 else 'Neck', mid(*v), (.0085, .0095, .0120), .010)
        for z in (.665, .735): g.ball('Chest', mid(0, .118 if z < .7 else .138, z), (.045 * b, .020, .055), .03)
        for sg in (1, -1):
            g.limb('Chest', [(*c(sg * .060, .036, .900), .056, .052), (*c(sg * .112, .026, .896), .046, .046), (*c(sg * .150, .018, .890), .038, .038)], .035); g.ball('Chest', c(sg * .078, .100, .862), V(.056, .034, .060), .035, axes=c.axes)
            blade = [c(sg * .040, .152, .905), c(sg * .052, .160, .775), c(sg * .128, .098, .880)]          # shoulder blade: inner edge, foot, socket
            g.limb('Chest', [(*blade[0], .013), (*lerp(blade[0], blade[1], .5), .013), (*blade[1], .012)], .026); g.limb('Chest', [(*blade[0], .010), (*(lerp(blade[0], blade[2], .5) + Y * .006), .011), (*c(sg * .142, .052, .925), .014)], .022)
            M('Chest', blade[1], c(sg * .150, .040, .868), .036, .020, k=.026, at=.45, wide=c.d(0, .2, 1)); M('Chest', c(sg * .030, .140, .720), c(sg * .132, .028, .850), .046, .018, k=.020, at=.55, wide=c.d(0, .5, 1), bow=c.d(sg, .3, 0) * .010)          # lats
            M('Chest', c(sg * .010, .070, 1.000), c(sg * .140, .040, .930), .030, .022, k=.022, at=.35, ends=.55, wide=Y); M('Chest', c(sg * .020, .130, .955), c(sg * .118, .085, .915), .030, .018, k=.022, ends=.5)          # the slope from neck to shoulder
            M('Chest', c(sg * .016, -.030, .855), c(sg * .146, -.002, .876), .036, .015, k=.016, at=.45, wide=c.d(0, .1, 1), ends=.5)          # a thin breast
            g.limb('Chest', [(*c(sg * .012, -.034, .925), .0085), (*c(sg * .070, -.034, .938), .0070), (*c(sg * .120, -.004, .940), .0070), (*c(sg * .150, .028, .934), .0095)], .010)          # collar bone
            for i in range(6): z = .690 + .031 * i; g.line([c(sg * .022, -.030 - .004 * i, z - .016), c(sg * (.070 + .005 * i), -.008 - .006 * i, z), c(sg * (.100 + .004 * i), .045, z + .020), c(sg * .092, .105, z + .034)], .010, .0042 if i < 4 else .003, sym=False)
            M('Hip', p(sg * .030, -.020, .640), p(sg * .024, -.018, .525), .022, .010, k=.014); g.limb('Hip', [(*p(sg * .078, .000, .580), .012), (*p(sg * .086, .040, .592), .012), (*p(sg * .062, .090, .580), .011)], .018)          # the rim of the hip
            t = s.J('Thigh' + 'LR'[sg < 0]); g.ball('Hip', p(sg * .046, .094, .528), (.046 * (.5 + .5 * b), .042, .048), .045)
        g.line([c(0, -.030, .900), c(0, -.036, .820), c(0, -.030, .765)], .012, .004, sym=False); g.ball(None, mid(0, -.056 * q['gut'] ** .5, .604), .0075, .006, op=1)
    def neck(s, g):
        c, h = s.chest, s.h; J = s.J; nk, X = J('Neck'), c.d(1, 0, 0); k = h.k; a = c(0, .015, .945); u = h(0, -.030, .012)
        g.limb('Neck', [(*a, .058 * k, .050 * k), (*lerp(a, u, .45), .046 * k, .044 * k), (*lerp(a, u, .8), .043 * k, .042 * k), (*u, .046 * k, .044 * k)], .03, wide=X)
        for sg in (1, -1): g.muscle('Neck', c(sg * .014, -.034, .925), h(sg * .056, -.018, .026), .0135 * k, .011 * k, k=.010, sym=False, ends=.6); g.muscle('Neck', c(sg * .045, .070, .965), h(sg * .040, -.060, .045), .024 * k, .018 * k, k=.018, sym=False, ends=.7)
        g.limb('Neck', [(*h(0, .000, -.022), .034 * k, .030 * k), (*lerp(h(0, -.02, -.03), c(0, -.004, .925), .5), .034 * k, .034 * k), (*c(0, -.002, .915), .038 * k, .034 * k)], .025, wide=X)
        # what hangs under the chin: windpipe, and two folds of loose skin
        g.limb('Neck', [(*h(0, .045, -.040), .013 * k), (*h(0, .012, -.052), .014 * k), (*lerp(h(0, .0, -.05), c(0, -.036, .93), .5), .013 * k), (*c(0, -.034, .930), .012 * k)], .014); g.ball('Neck', h(0, .008, -.064), (.010, .012, .013), .010)
        for sg in (1, -1): g.limb('Neck', [(*h(sg * .012, .070, -.050), .0042), (*h(sg * .014, .034, -.064), .0055), (*lerp(h(sg * .014, .0, -.05), c(sg * .016, -.036, .93), .55), .0050), (*c(sg * .016, -.034, .930), .004)], .010)
    def head(s, g):
        h, q, y = s.h, s.q, s.face; k = h.k; A = h.axes; X, F, U = h.X, h.F, h.U; ball = lambda b, at, r, jn, **o: g.ball(b, at, np.asarray(r, float) * k, jn, axes=A, **o); limb = lambda b, p, jn, **o: g.limb(b, [h(*x) for x in p], jn, wide=o.pop('wide', X), **o)
        ball('Head', h(0, .002, .072), (.0665, .088, .0560), .02); ball('Head', h(0, .050, .061), (.0550, .046, .0400), .03); ball('Head', h(0, -.056, .060), (.049, .036, .043), .025)
        limb('Head', [(0, .050, .054, .052, .044), (0, .074, .026, .045, .036), (0, .086, .004, .037, .028)], .025); limb('Head', [(0, -.030, .030, .046, .036), (0, .020, .010, .044, .030)], .025)
        for sg in (1, -1):
            limb('Head', [(sg * x_, f_, u_ + r_, w_ * y['browr']) for (x_, f_, u_, w_), r_ in zip(((.004, .0985, .0605, .0110), (.020, .1030, .0640, .0125), (.040, .0965, .0715, .0130), (.058, .0770, .0715, .0120), (.066, .0480, .0600, .0100)), y['brow'])], .022)          # brow: one heavy bar, lower in the middle
            limb('Head', [(sg * .032, .0900, .0225, .0100), (sg * .050, .0800, .0265, .0140), (sg * .064, .0540, .0345, .0120), (sg * .0690, .0220, .0420, .0090), (sg * .067, -.006, .0450, .0090)], .018); limb('Head', [(sg * .048, .0700, .0180, .0180, .0120), (sg * .0480, .0680, -.0040, .0200, .0105), (sg * .0440, .0660, -.0260, .0180, .0110)], .020, wide=F); limb('Head', [(sg * .052, .0400, .0150, .026, .012), (sg * .049, .0380, -.0140, .026, .012)], .022, wide=F)          # and the lean cheek under it          # cheekbone and its arch
            ball(None, h(sg * .084, .034, .070), (.016, .036, .028), .026, op=1); limb('Head', [(sg * .056, .006, .096, .020, .010), (sg * .060, .020, .064, .020, .010), (sg * .060, .030, .040, .012, .008)], .028, wide=F)          # temple, and the muscle in it
            limb('Head', [(sg * .066, .034, .034, .014, .009), (sg * .066, .024, .010, .019, .012), (sg * .059, .012, -.018, .016, .011)], .012, wide=F)          # what closes the jaw
            ball(None, h(sg * .0315, .1040, .0460), (.0190, .0200, .0115), .009, op=1)
        # the jaw, longer than the face above it
        for sg in (1, -1): limb('Jaw', [(sg * .064, .006, .012, .010, .009), (sg * .0615, .008, -.016, .015, .010), (sg * .055, .026, -.034, .015, .012), (sg * .041, .064, -.042, .013, .013), (sg * .019, .090, -.045, .013, .012), (0, .096, -.046, .013, .012)], .020, wide=F, n=21)
        limb('Jaw', [(0, .018, -.028, .046, .015), (0, .065, -.036, .036, .013), (0, .098, -.040, .022, .012)], .018); limb('Jaw', [(sg_ * .007, .100, -.048, .0125) for sg_ in (-1, 0, 1)], .016)
        # nose: broken once, thick at the root, its tip hanging over the lip
        nz = y['nose'] or [(0, .094, .064, .0120), (-.001, .110, .055, .0110), (.0018, .1265, .043, .0115), (.0024, .1370, .028, .0115), (.0014, .1400, .015, .0116), (.0010, .1330, .0045, .0085), (0, .118, .002, .0070)]; bw, wg = y['bridge'], y['wing']; limb('Head', nz, .013 if not y['nose'] else .010, n=25); y['nose'] and limb('Head', [(a * .6, f_ - d_, u_ + z_, r_ * q_) for (a, f_, u_, r_), d_, z_, q_ in zip(nz[1:6], (.012, .017, .020, .021, .022), (0, 0, 0, .001, .006), (1.10, 1.25, 1.3, 1.3, 1.2))], .012, n=17); limb('Head', [(0, .100, .044, .016 * bw, .012), (0, .112, .024, .017 * bw, .012), (0, .112, .010, .018 * bw, .010)], .014); y['nose'] or ball('Head', h(.0022, .1260, .0475), (.0105, .0100, .0085), .009)
        nx, nf = nz[4][0], nz[4][1] - .1400
        for sg in (1, -1): ball('Head', h(nx + sg * .0135 * wg, .1200 + nf * .6, .0115), V(.0090, .0125, .0090) * (.4 + .6 * wg), .007); ball(None, h(nx + sg * .0090 * wg, .1265 + nf * .6, .0030), V(.0044, .0075, .0050) * (.4 + .6 * wg), .0035, op=1); g.line([h(nx + sg * .016 * wg, .118 + nf * .5, .022), h(nx + sg * .0215 * wg, .117 + nf * .4, .010), h(nx + sg * .019 * wg, .115, .001)], .004, .0022, sym=False)
        # lips over the mouth, then the mouth cut between them
        limb('Head', [(sg * x, f, u, r) for sg, l in ((1, 1), (-1, 1)) for x, f, u, r in ()] or [(-.0475, .0760, -.0070, .0080), (-.030, .1020, -.0052, .0092), (0, .1150, -.0056, .0092), (.030, .1020, -.0052, .0092), (.0475, .0760, -.0070, .0080)], .014, n=21)
        limb('Jaw', [(-.0455, .0740, -.0230, .0075), (-.028, .0965, -.0262, .0085), (0, .1050, -.0275, .0090), (.028, .0965, -.0262, .0085), (.0455, .0740, -.0230, .0075)], .012, n=21)
        limb(None, [(-.0500, .0710, -.0165, .0024), (-.034, .0980, -.0162, .0042), (-.010, .1230, -.0150, .0048), (.012, .1230, -.0155, .0038), (.034, .0980, -.0140, .0052), (.0500, .0710, -.0135, .0028)], .0025, op=1, n=25); limb(None, [(0, .050, -.0140, .034, .0090), (0, .085, -.0148, .033, .0090), (0, .108, -.0150, .022, .0072)], .004, op=1)
        limb('Head', [(-.030, .0820, -.0045, .0052), (-.019, .1005, -.0045, .0056), (0, .1075, -.0045, .0056), (.019, .1005, -.0045, .0056), (.030, .0820, -.0045, .0052)], .004, n=17); limb('Jaw', [(-.029, .0800, -.0245, .0052), (-.018, .0985, -.0250, .0056), (0, .1050, -.0255, .0056), (.018, .0985, -.0250, .0056), (.029, .0800, -.0245, .0052)], .004, n=17)
        limb('Jaw', [(0, .040, -.0235, .022, .006), (0, .075, -.0225, .020, .006), (.002, .0980, -.0215, .012, .0045)], .006)
        # lids, thick, the upper one hanging; bags; the folds a face like this has, and no others
        for sg in (1, -1):
            ld, eg = y['lid'], (y['eye'] - .0128) * 1.; limb('Head', [(sg * .0165, .0935 + eg, .0440, .0036), (sg * .0230, .0965 + eg, .0500 - ld * .6 + eg * .8, .0050), (sg * .0315, .0955 + eg, .0525 - ld + eg, .0056), (sg * .0405, .0890 + eg, .0510 - ld + eg * .8, .0052), (sg * .0470, .0790 + eg, .0455 - ld * .7, .0038)], .006, n=17); limb('Head', [(sg * .0165, .0930, .0430, .0032), (sg * .0230, .0945, .0398, .0040), (sg * .0315, .0930, .0382, .0044), (sg * .0405, .0870, .0392, .0040), (sg * .0470, .0785, .0440, .0034)], .006, n=17)
            for pts, w, d in (([(.018, .108, .034), (.032, .104, .030), (.047, .092, .034)], .005, .0024), ([(.0185, .121, .010), (.032, .107, .002), (.0480, .086, -.010), (.049, .072, -.028)], .006, .0030), ([(.052, .088, .046), (.062, .072, .040)], .004, .0016), ([(.053, .087, .052), (.064, .072, .054)], .004, .0016), ([(.004, .118, .076), (.006, .113, .088)], .006, .0030), ([(.050, .078, .012), (.056, .056, -.010), (.050, .050, -.030)], .010, .0024)): g.line([h(sg * x, f, u) for x, f, u in pts], w * k, d * k, sym=False)
        for u, f, d in ((.090, .102, .0018), (.102, .092, .0014)): g.line([h(-.048, f - .026, u - .004), h(-.02, f, u + .002), h(.01, f + .001, u - .002), h(.046, f - .024, u + .001)], .006, d, sym=False)
        # what has happened to it: a dent and a long scar over the left brow, a lump behind
        if y['scars']: g.line([h(.030, .098, .104), h(.034, .114, .078), h(.036, .112, .066)], .005, .0036, sym=False); g.line([h(.044, .092, .026), h(.050, .084, .006), h(.049, .076, -.008)], .004, .0026, sym=False); ball('Head', h(-.026, -.022, .112), (.024, .026, .014), .035)
        for x, f, u, r in ((-.050, .087, .012, .0048), (.022, .115, .030, .0032), (-.012, .140, .030, .0034), (.024, .108, -.040, .0042))[:4 if not y['nose'] else 1]: ball('Head', h(x, f, u), (r,) * 3, .004)
        for sg, Q in ((1, 'L'), (-1, 'R')): s.earshape(g, sg, Q)
    def earshape(s, g, sg, Q):
        # A leaf of gristle rolled round its edge, laid back; one of them was torn long ago and healed: a slanting stump with a deep notch in it.
        e, d, w, n = s.ear[Q]; L = .158 * s.q['ears'] * s.h.k; k = s.h.k; P = lambda t, v=0., o=0.: e + d * L * t + w * v * k + n * o * k - s.h.U * .012 * k * max(0, t - .35) ** 1.5 * 3; torn = sg == s.q['torn']; E, T = 'Ear' + Q, 'EarTip' + Q; W = lambda t: float(np.interp(t, [-.1, 0, .12, .30, .50, .70, .88, 1.], [.014, .0195, .0255, .0275, .0235, .0155, .0080, .002])) * (1 - .62 * smooth(np.array([t]), .34, .72)[0] if torn else 1)
        end = .72 if torn else 1.
        for a, b, bn in ((-.08, .50, E), (.46, end, T)): t = np.linspace(a, b, 7); g.limb(bn, [(*P(x), max(W(x), .003) * k, (.0105 - .013 * x if x < .5 else .0040) * k) for x in t], .006, wide=w, n=13)
        t = np.linspace(.06, min(end, .86), 7); g.limb(None, [(*P(x, .001, .0075), max(W(x) - .0075, .002) * k, .0060 * k) for x in t], .003, op=1, wide=w, n=13)          # the hollow of it
        for v in (1, -1):
            t = np.linspace(-.04, .52, 7); g.limb(E, [(*P(x, v * (W(x) - .002), .0030), .0046 * k) for x in t], .004, n=13); t = np.linspace(.50, end, 6); g.limb(T, [(*P(x, v * max(W(x) - .002, 0), .0022), .0036 * k) for x in t], .004, n=11)
        g.limb(E, [(*P(-.02, -.004, .006), .0070 * k), (*P(.14, -.010, .006), .0056 * k), (*P(.30, -.006, .004), .0036 * k)], .006); g.ball(E, P(.00, -.012, .010), (.0060 * k,) * 3, .006)
        cut = lambda t, v, r, o=0.: g.ball(None, P(t, v, o), r * k, .0015, op=1)
        if torn: [cut(*a) for a in ((.735, .009, .0075), (.70, .016, .0060), (.52, .026, .0075), (.485, .021, .0050), (.33, -.0315, .0085), (.36, -.0235, .0050), (.60, -.0175, .0045))]
        else: [cut(*a) for a in ((.43, .033, .0100), (.48, .035, .0110), (.70, -.020, .0065), (.27, -.019, .0032))]
    def arm(s, g, Q):
        a, e, w = s.J('Arm' + Q), s.J('Elbow' + Q), s.J('Palm' + Q); z = s.q['arm']; A, E = 'Arm' + Q, 'Elbow' + Q; sg = 1 if Q == 'L' else -1; H = s.HL if Q == 'L' else s.HR; c = s.chest
        u, f = unit(e - a), unit(w - e); side = unit(np.cross(u, f)); side = side if side[0] * sg > 0 else -side; back = np.cross(side, u); back = back if back @ (e - (a + w) / 2) > 0 else -back; b2 = np.cross(side, f); b2 = b2 if b2 @ back > 0 else -b2          # side: outward; back: where the elbow points
        M = lambda b, p, q, wd, t, **k: g.muscle(b, p, q, wd * z, t * z, sym=False, **k); at = lambda t: lerp(a, e, t); fo = lambda t: lerp(e, w, t)
        g.limb(A, [(*a, .036 * z, .034 * z), (*at(.35), .028 * z), (*at(.75), .0235 * z), (*e, .0230 * z)], .018)
        top = c(sg * .150, .026, .932); M(A, top + back * .004, at(.52) + side * .012, .034, .022, wide=back, k=.014, at=.42, bow=side * .016, ends=.45); M(A, c(sg * .128, -.012, .930), at(.46) - back * .012 + side * .004, .022, .018, wide=side, k=.012, at=.4, bow=-back * .010, ends=.4); M(A, c(sg * .138, .070, .918), at(.48) + back * .012 + side * .004, .022, .018, wide=side, k=.012, at=.4, bow=back * .010, ends=.4)          # shoulder: three heads
        M(A, at(.10) - back * .012 - side * .004, at(1.02) - back * .010, .021, .021, wide=side, k=.008, at=.58, bow=-back * .011, ends=.30); M(A, at(.08) + back * .012 - side * .010, at(.97) + back * .014, .019, .019, wide=side, k=.008, at=.45, bow=back * .010 - side * .003, ends=.32); M(A, at(.22) + back * .008 + side * .008, at(.95) + back * .012 + side * .004, .017, .016, wide=side, k=.008, at=.42, bow=side * .006 + back * .004, ends=.32); M(A, at(.50) + side * .012 - back * .004, at(1.03) + side * .004 - back * .008, .013, .012, k=.008)
        g.ball(E, e + back * .015 * z - f * .004, V(.0115, .0115, .0140) * z, .009); g.ball(A, e - side * .021 * z - u * .008, (.010 * z,) * 3, .010); g.ball(A, e + side * .020 * z - u * .010, (.0095 * z,) * 3, .010)
        # forearm: heavier than the arm above it, two bellies near the elbow running to cords at the wrist, the bone bare along its back edge
        g.limb(E, [(*e, .0235 * z), (*fo(.28), .0265 * z, .0250 * z), (*fo(.62), .0205 * z, .0190 * z), (*fo(.88), .0185 * z, .0145 * z), (*w, .0205 * z, .0150 * z)], .012, wide=H.a)
        M(E, e + side * .010 - u * .034, fo(.80) + side * .010 - b2 * .002, .022, .020, wide=b2, k=.008, at=.38, bow=side * .010 - b2 * .004, ends=.30); M(E, e - side * .012 - u * .006, fo(.84) - side * .006 - b2 * .008, .024, .021, wide=b2, k=.008, at=.30, bow=-side * .010 - b2 * .005, ends=.28); M(E, e + side * .006 + b2 * .010, fo(.86) + side * .002 + b2 * .010, .015, .012, wide=side, k=.007, at=.33, bow=b2 * .004 + side * .004, ends=.32)
        g.limb(E, [(*(e + b2 * .014), .0090 * z), (*(fo(.45) + b2 * .0165 - side * .003), .0062 * z), (*(fo(.93) + b2 * .008 - H.a * .012), .0070 * z)], .008); g.ball(E, fo(.95) - H.a * .0165 * z - H.p * .006, (.0088 * z,) * 3, .007); g.ball(E, fo(.95) + H.a * .0150 * z - H.p * .002, (.0085 * z,) * 3, .008)
        for v in (-.005, .004): g.limb(E, [(*(fo(.55) + H.p * .015 * z + H.a * v), .0030), (*(fo(.99) + H.p * .0140 * z + H.a * v), .0034)], .006)
        s.hand(g, H, Q)
    def hand(s, g, H, Q):
        # Big in the knuckles, lean between them: each finger three bones, its joints wider than it, pads under the ends; cords fan over the back.
        z, w, d, a, p = H.k, H.wd, H.d, H.a, H.p; P = 'Palm' + Q; F = [f'Digit{Q}{i}' for i in (0, 1, 2, 2)]; at = lambda f, x=0., o=0.: H.w + d * f * H.L + a * x * z + p * o * z
        g.limb(P, [(*at(-.05), .0215 * z, .0160 * z), (*at(.30), w * 1.62, .0148 * z), (*at(.70), w * 1.92, .0130 * z), (*at(.96), w * 1.98, .0112 * z)], .010, wide=a); g.ball(P, at(.36, .024, .010), V(.0165, .0165, .0165) * z, .012); g.ball(P, at(.42, -.026, .009), V(.0120, .0140, .0200) * z, .012); g.ball(None, at(.62, .002, .0215), V(.016, .016, .010) * z, .010, op=1)
        for i, q in enumerate(H.fingers):
            v = -(i - 1.5); r = w * .385 * (1.04, 1.06, 1., .88)[i]; out = -p; L = [(*(q[0] - d * .020 * z), r * 1.05), (*q[0], r * 1.24), (*lerp(q[0], q[1], .5), r * .98), (*q[1], r * 1.20), (*lerp(q[1], q[2], .5), r * .90), (*q[2], r * 1.06), (*lerp(q[2], q[3], .65), r * .92), (*q[3], r * .62)]; g.limb(F[i], L, .0040, wide=a, n=22)
            for j, u in ((0, .0058), (1, .0040)): e = unit(q[j + 1] - q[j]); o = unit(np.cross(np.cross(e, out), e)); o = o if o @ (q[j] - at(.6, 0, .03)) > 0 else -o; g.ball(F[i], q[j] + o * r * .42, (r * .86,) * 3, .0045)          # knuckles
            g.limb(P, [(*at(.05, v * .006, -.0125), .0026 * z), (*(q[0] + out * .0075 * z - d * .004), .0036 * z)], .0060)
            if i < 3: m = lerp(q[0], H.fingers[i + 1][0], .5); g.ball(None, m + out * .012 * z + d * .003, V(.0036, .0036, .012) * z, .005, op=1, axes=(a, np.cross(d, a), d))
        q = H.thumb; r = w * .46; g.limb('Thumb' + Q, [(*q[0], r * 1.30), (*lerp(q[0], q[1], .55), r * 1.05), (*q[1], r * 1.22), (*lerp(q[1], q[2], .5), r * .98), (*q[2], r * 1.12), (*lerp(q[2], q[3], .6), r * 1.0), (*q[3], r * .70)], .0065, wide=a, n=20); g.limb(P, [(*at(.62, .034, .004), .0050 * z), (*lerp(q[0], q[1], .6), .0060 * z)], .010)
    def leg(s, g, Q):
        t, n, f = s.J('Thigh' + Q), s.J('Shin' + Q), s.J('Foot' + Q); z = s.q['leg']; T, S, F = 'Thigh' + Q, 'Shin' + Q, 'Foot' + Q; sg = 1 if Q == 'L' else -1; u, v = unit(n - t), unit(f - n); side = unit(np.cross(u, v)); side = side if side[0] * sg > 0 else -side; fr = np.cross(side, u); fr = fr if fr @ (n - (t + f) / 2) > 0 else -fr; f2 = np.cross(side, v); f2 = f2 if f2 @ fr > 0 else -f2
        M = lambda b, p, q, w, th, **k: g.muscle(b, p, q, w * z, th * z, sym=False, **k); at = lambda x: lerp(t, n, x); lo = lambda x: lerp(n, f, x)
        g.limb(T, [(*(t - u * .012), .056 * z, .054 * z), (*at(.35), .045 * z, .047 * z), (*at(.72), .034 * z, .036 * z), (*n, .0295 * z, .0295 * z)], .024, wide=side)
        M(T, at(.02) + side * .022 + fr * .014, at(.92) + side * .012 + fr * .012, .032, .026, wide=fr, k=.010, at=.48, bow=side * .010, ends=.4); M(T, at(.04) + fr * .030, at(.96) + fr * .014, .028, .022, wide=side, k=.010, at=.45, bow=fr * .012, ends=.35); M(T, at(.34) - side * .018 + fr * .012, at(1.0) - side * .015 + fr * .010, .024, .021, k=.009, at=.72, bow=-side * .004 + fr * .003, ends=.35); M(T, at(-.05) - side * .024, at(.70) - side * .012, .030, .028, k=.014, at=.35)
        M(T, at(.02) - fr * .036 + side * .010, at(1.04) - fr * .012 + side * .020, .024, .022, k=.010, at=.42, bow=-fr * .008, ends=.32); M(T, at(.02) - fr * .034 - side * .012, at(1.04) - fr * .012 - side * .018, .024, .022, k=.010, at=.42, bow=-fr * .008, ends=.32)
        g.ball(S, n + fr * .021 * z + v * .000, V(.0165, .0165, .0190) * z, .008); g.limb(S, [(*(n + f2 * .020 * z + v * .022), .0075 * z), (*(n + f2 * .017 * z + v * .044), .0085 * z)], .008); [g.ball(T, n + side * q * .021 * z + fr * .004 - u * .004, V(.013, .015, .017) * z, .012) for q in (1, -1)]; [g.ball(S, n + side * q * .019 * z + v * .020, V(.012, .013, .012) * z, .012) for q in (1, -1)]
        g.limb(S, [(*n, .0290 * z), (*lo(.22), .0265 * z, .0285 * z), (*lo(.55), .0205 * z, .0235 * z), (*lo(.86), .0160 * z, .0190 * z), (*f, .0190 * z, .0200 * z)], .014, wide=side); g.limb(S, [(*(lo(.10) + f2 * .018 * z - side * .004), .0085 * z), (*(lo(.45) + f2 * .0205 * z - side * .006), .0066 * z), (*(lo(.90) + f2 * .0140 * z - side * .008), .0072 * z)], .008)
        M(S, n - f2 * .020 + side * .012 - v * .012, lo(.66) - f2 * .018 + side * .004, .022, .023, k=.007, at=.40, bow=-f2 * .014 + side * .005, ends=.26); M(S, n - f2 * .020 - side * .012 - v * .012, lo(.70) - f2 * .018 - side * .004, .023, .024, k=.007, at=.42, bow=-f2 * .015 - side * .005, ends=.26); M(S, lo(.10) + side * .016, lo(.80) + side * .012, .014, .015, k=.009, at=.4, bow=side * .005); M(S, lo(.08) + side * .008 + f2 * .012, lo(.82) - side * .002 + f2 * .012, .012, .013, k=.008, at=.35, bow=side * .003 + f2 * .003)
        heel = V(f[0], f[1], 0) + unit(V(f[0] - s.J('Toe' + Q)[0], f[1] - s.J('Toe' + Q)[1], 0)) * .036; g.limb(S, [(*(lo(.60) - f2 * .026 * z), .0085 * z, .0070 * z), (*(lo(.86) - f2 * .0240 * z), .0060 * z, .0075 * z)], .008); g.limb(F, [(*(lo(.84) - f2 * .0240 * z), .0062 * z, .0075 * z), (*(heel + V(0, 0, .044)), .0100 * z, .0095 * z)], .010)
        g.ball(F, f + side * .0195 * z - V(0, 0, .004), V(.0085, .0105, .0125) * z, .007); g.ball(F, f - side * .0190 * z + V(0, 0, .003), V(.0085, .0110, .0125) * z, .007); s.foot(g, Q, f, z)
    def foot(s, g, Q, a, z):
        # A bare foot that has never been in a shoe: a wide fan of four toes with knuckles, the big one standing apart, a horny heel, an arch.
        T = s.J('Toe' + Q); F, D = 'Foot' + Q, 'Toe' + Q; fw = unit((T - a) * (1, 1, 0)); sg = 1 if Q == 'L' else -1; r = V(-fw[1], fw[0], 0); r = r if r[0] * sg > 0 else -r; at = lambda x, y, h, *w: (*(V(a[0], a[1], 0) + r * x * z + fw * y * z + V(0, 0, h * z)), *(np.array(w) * z)) if w else V(a[0], a[1], 0) + r * x * z + fw * y * z + V(0, 0, h * z)
        g.limb(F, [(*a, .0215 * z, .0230 * z), at(0, .008, .052, .0245, .0260)], .014, wide=r); g.ball(F, at(0, -.030, .0235), V(.0235, .0265, .0235) * z, .014, axes=(r, fw, V(0, 0, 1))); g.limb(F, [at(-.002, -.004, .050, .0240, .0260), at(-.004, .045, .043, .0280, .0190), at(-.002, .088, .0245, .0390, .0150)], .012, wide=r); g.limb(F, [at(.016, -.020, .014, .0140), at(.026, .035, .012, .0130, .0110), at(.034, .082, .0145, .0135)], .012); g.ball(F, at(-.026, .082, .0165), V(.0170, .0200, .0155) * z, .012, axes=(r, fw, V(0, 0, 1)))
        s.toes = getattr(s, 'toes', {}); s.toes[Q] = []
        for i, (x, y, l, w, sp) in enumerate(((-.0300, .092, .056, .0128, -.26), (-.0060, .102, .054, .0100, .00), (.0145, .098, .049, .0095, .14), (.0320, .086, .043, .0092, .32))):
            d = unit(fw + r * sp); p0, p1 = at(x, y - .012, .021), at(x, y, .0185); up = V(0, 0, 1) * z; k1 = p1 + d * l * .42 * z + up * .0050; k2 = p1 + d * l * .78 * z - up * .0020; k3 = p1 + d * l * z - up * .0090
            g.limb(F, [(*at(x * .45, .030, .050), .0050 * z), (*lerp(at(x * .45, .030, .050), p1, .6), .0048 * z), (*(p1 + up * .006), .0060 * z)], .007); g.limb(D, [(*p0, w * .95 * z), (*lerp(p1, k1, .45), w * .86 * z), (*k1, w * 1.06 * z), (*lerp(k1, k2, .5), w * .92 * z), (*k2, w * .98 * z), (*k3, w * .72 * z)], .006, wide=r, n=19); s.toes[Q].append((k3 + up * w * .35 + d * w * .1 * z, unit(d - V(0, 0, .28)), w * z))
    # ---- Which bone has what of the head: the mouth opens between the lips and nowhere else ------------------------------------------------------
    def headweights(s, g):
        names = list(s.B); h = s.h
        def f(v):
            D = g.owners(v, names); ix = {k: i for i, k in enumerate(names)}; use = ['Neck', 'Head', 'EarL', 'EarR', 'EarTipL', 'EarTipR', 'Chest']; D = D[:, [ix[k] for k in use]]; x, fw, u = h.back(v); D[:, use.index('Head')] = np.minimum(D[:, use.index('Head')], g.owners(v, names)[:, ix['Jaw']]); w = np.exp(-(D - D.min(1, keepdims=True)) / .010); w /= w.sum(1, keepdims=True); o = {k: w[:, i].copy() for i, k in enumerate(use)}
            line = -.0145 + .0015 * x / .04; edge = smooth(np.hypot(x, (fw - .085).clip(None, 0) * 1.), .036, .068); soft = .0022 + .020 * edge; jaw = smooth(line + .010 * edge - u, -soft, soft) * smooth(fw, -.020, .030) * smooth(u, -.085, -.050); o['Jaw'] = o['Head'] * jaw; o['Head'] = o['Head'] * (1 - jaw); nk = o['Neck'] * jaw * smooth(fw, .02, .06) * .8; o['Jaw'] += nk; o['Neck'] = o['Neck'] - nk; return o
        return f
    def pieces(s, g, skin, tooth, nail, eye, gum=None, faces=(8000, 7600, 1500), fine=.0036, cut=.78, mouth=None):
        # The flesh as it is shipped: the trunk with the limbs, and the head and the two hands apart, each finer than the last, joined where something covers the seam.
        h, J = s.h, s.J; out = []; k = h.k; a0, a1 = s.chest(0, .015, .945), h(0, -.030, .012); na = unit(a1 - a0); s.seam = lerp(a0, a1, .30); w = g.copy(); w.under(s.seam + na * .012, na, .002, 2)
        for Q, H in (('L', s.HL), ('R', s.HR)): e, p = J('Elbow' + Q), J('Palm' + Q); d = unit(p - e); c = lerp(e, p, cut + .05); X = unit(np.cross(d, H.p)); w.box(None, c + d * .15, (.085, .085, .15), .004, 0, axes=(X, np.cross(d, X), d), op=1)
        out.append(Piece.of('skin', w.field(fine).skin(.0045), skin, faces[0]))
        hd = g.copy(); hd.under(s.seam, -na, .002, 2); lo, hi = h(0, 0, 0) - .24 * k, h(0, 0, 0) + .24 * k; out.append(Piece.of('head', hd.field(.0021, 0, (lo, hi)), skin, faces[1], s.headweights(g), dense=1.45))
        for Q, H in (('L', s.HL), ('R', s.HR)):
            e, p = J('Elbow' + Q), J('Palm' + Q); d = unit(p - e); c = lerp(e, p, cut); X = unit(np.cross(d, H.p)); m = g.copy(); m.box(None, c + d * .13, (.10, .10, .13), .004, 0, axes=(X, np.cross(d, X), d), op=2); q = c + d * .13; out.append(Piece.of('hand' + Q, m.field(.0021, 0, (q - .165, q + .165)), skin, faces[2], [b for b in s.B if b in ('Elbow' + Q, 'Palm' + Q, 'Thumb' + Q) or b.startswith('Digit' + Q)], dense=1.2))
        out.append(Piece('eye', *joined(*[orb(c_, l, s.face['eye'] * k, 18, 11) for c_, l in zip(s.eyes()[0], s.eyes()[1])]), eye, 'Head', dense=1.6)); out += [Piece('tooth', *m, tooth, b) for b, m in s.teeth()] + [Piece('nail', *m, nail, b) for b, m in s.nails()]; return out
    def eyes(s): h = s.h; return [h(.0310, .0835, .0455), h(-.0310, .0835, .0455)], [h.F + h.X * .10 - h.U * .02, h.F - h.X * .10 - h.U * .02]
    def teeth(s, seed=5):
        # Not one of them straight, some gone, two lower dogs that show with the mouth shut. Each stands in its gum.
        h, r, T = s.h, np.random.default_rng(seed), []; U, k = h.U, h.k
        for i in range(9):
            u = (i - 4) / 4; x, f = .0265 * u, .1055 - .0270 * u * u; big = i in (1, 7); side = unit(h.X + h.F * u * .9)
            if i not in (3, 5) or i == 5 and seed % 2: l = .0085 * r.uniform(.8, 1.15) * ((2.35 if i == 7 else 1.9) if big else 1); T.append(('Jaw', fang(h(x, f, -.0215), U + h.X * r.normal(0, .16) + h.F * r.normal(.05, .10), l * k, .0036 * k * (1.25 if big else r.uniform(.85, 1.1)), h.F * -.06 + h.X * r.normal(0, .1), 6, side, .72)))
            if i not in (2, 6): l = .0080 * r.uniform(.75, 1.2) * (1.35 if big else 1); T.append(('Head', fang(h(x * .98, f + .0015, -.0085), -U + h.X * r.normal(0, .14) + h.F * r.normal(0, .06), l * k, .0037 * k * r.uniform(.85, 1.15), (0, 0, 0), 6, side, .66)))
        return T
    def nails(s):
        N = []
        for Q, H in (('L', s.HL), ('R', s.HR)): N += [(f'Digit{Q}{min(i, 2)}' if i >= 0 else 'Thumb' + Q, m) for i, m in H.nails(.0115, .0056, 6, claw=.42)]
        for Q in 'LR': N += [('Toe' + Q, fang(p - d * .004, d, .0215, w * .62, (0, 0, -.22), 7, (d[1], -d[0], 0), .62)) for p, d, w in s.toes[Q]]
        return N


# ---- Skin -----------------------------------------------------------------------------------------------------------------------------------------
def hide(G, base='6f5b3b', deep='3a2d1e', blush='80503c', pale='93805a', dust='75664c', ash=0.):
    # Ochre skin gone dull underground. Big quiet fields of colour; veins and folds only where they belong; grease on brow, nose and knuckles, dust below the knee.
    C = {k: srgb(v) for k, v in dict(base=base, deep=deep, blush=blush, pale=pale, dust=dust).items()}; h = G.h; J = G.J; eyes = np.array(G.eyes()[0]); kn = np.array([p for H in (G.HL, G.HR) for q in H.fingers + [H.thumb] for p in q[:3]] + [J('ElbowL'), J('ElbowR'), J('ShinL'), J('ShinR')]); kt = cKDTree(kn); tips = cKDTree(np.array([q[-1] for H in (G.HL, G.HR) for q in H.fingers + [H.thumb]]))
    segs = [(J('Elbow' + q), J('Palm' + q)) for q in 'LR'] + [(J('Palm' + q), H.fingers[1][0]) for q, H in (('L', G.HL), ('R', G.HR))]
    def f(m):
        P, cv, N = m['P'], m['cv'], m['N']; z = P[:, 2]; big, mid, low = fbm(P * 4.5, 3, 1), fbm(P * 17, 4, 2), fbm(P * 48, 3, 3); x, fw, u = h.back(P); hd = smooth(np.linalg.norm(np.stack([x, fw, u - .04], 1), axis=1), .19, .16); up = N[:, 2]
        c = mix(C['base'], C['deep'], np.clip(.34 + .85 * big + .25 * mid, 0, 1)); c = mix(c, C['pale'], np.clip(smooth(-up, .0, .8) * .30 + smooth(cv, .15, .9) * .30 + .25 * smooth(low, .1, .5), 0, .6))
        d = kt.query(P)[0]; red = smooth(d, .020, .006) * .55 * smooth(cv, -.3, .5); nose = smooth(np.linalg.norm(np.stack([x, fw - .138, u - .022], 1), axis=1), .034, .012) * hd; ear = smooth(np.hypot(abs(x) - .115, fw + .06), .085, .045) * hd * smooth(abs(x), .070, .085); cheek = smooth(np.linalg.norm(np.stack([abs(x) - .056, fw - .078, u - .022], 1), axis=1), .026, .006) * hd; lip = smooth(np.hypot(u + .015, np.maximum(0, .08 - fw) * 2), .017, .007) * smooth(fw, .062, .080) * smooth(abs(x), .053, .042) * hd
        c = mix(c, C['blush'], np.clip(red + nose * .6 + ear * .50 + cheek * .35 + .30 * smooth(fbm(P * 11, 3, 5), .10, .40), 0, .8)); c = mix(c, srgb('4a2c26'), lip * .75); e = np.minimum(np.linalg.norm(P - eyes[0], axis=1), np.linalg.norm(P - eyes[1], axis=1)); c = mix(c, C['deep'] * .45, smooth(e, .031 * h.k, .0165 * h.k) * .72); inside = smooth(np.abs(u + .015), .011, .004) * smooth(fw, .120, .100) * smooth(abs(x), .040, .030) * smooth(fw, .03, .05) * hd; c = mix(c, srgb('3a1414'), inside * .9)
        # veins down the forearm and over the back of the hand
        vn = np.zeros(len(P), np.float32)
        for a, b in segs: ax = b - a; l = np.linalg.norm(ax); t = (P - a) @ ax / l ** 2; r = np.linalg.norm(P - a - t[:, None] * ax, axis=1); vn += smooth(t, -.05, .15) * smooth(t, 1.1, .95) * smooth(r, .055, .045)
        w = P + .010 * np.stack([fbm(P * 24, 2, i) for i in (31, 32, 33)], 1); vein = smooth(abs(fbm(w * 21, 2, 9)), .030, .006) * np.clip(vn, 0, 1) * smooth(fbm(P * 9, 2, 12), -.15, .15); c = mix(c, C['deep'] * .8 + srgb('2c3a3a') * .25, vein * .30)
        # moles, a few; pits and folds dark; dust from the ground up, worn away on the shins' edge
        cl, _ = cells(P * 38, 7, .9); mole = smooth(cl, .16, .08) * (fbm(P * 6, 2, 8) > .16); c = mix(c, C['deep'] * .55, mole * .7); dirt = np.clip(smooth(-cv, .10, .8) * .65 + (1.02 - m['ao']) * .75 - .10 + .30 * mid * (1.1 - m['ao']), 0, .8); c = mix(c, C['deep'] * .32, dirt); gr = np.clip(smooth(z, .30, .03) * (.62 + .7 * mid + .3 * low), 0, 1) * (1 - .5 * smooth(cv, .2, .8)); c = mix(c, C['dust'] * (.75 + .35 * low)[:, None], gr * .72); hand = smooth(tips.query(P)[0], .050, .010); c = mix(c, C['deep'] * .40, hand * np.clip(.40 + mid, 0, .7))
        pore = cells(P * 460, 4)[0]; grain = fbm(P * (210, 210, 210), 3, 6); fold = np.zeros(len(P), np.float32); fold += smooth(d, .024, .010) * np.sin(z * 900 + 3 * low) * .5
        r = .75 + .10 * low - .07 * smooth(cv, .1, .8) + .10 * dirt + .18 * gr; r = r - (nose * .26 + smooth(np.linalg.norm(np.stack([x * .6, fw - .108, u - .078], 1), axis=1), .040, .014) * .18 + lip * .20 + cheek * .10) * hd; r = np.where(inside > .4, .28, r); H = -.00030 * pore + .00026 * grain + .00050 * vein + .0012 * mole + .00022 * fold
        return dict(col=c * (1 + .10 * grain)[:, None], rough=np.clip(r, .22, .95), H=H, glow=np.zeros_like(P))
    return f


# ---- What the family wears alike --------------------------------------------------------------------------------------------------------------------
def breeches(G, body, mat, low=(.20, .10), faces=3300, fat=1.):
    # Breeches to under the knee, bunched where they are tied, holes at the hem. Returns the piece and how high its folds stand.
    p, J = G.hip, G.J; r = Sculpt(.02).limb('Hip', [p(0, .045, .60, .17, .14), p(0, .045, .49, .17, .14)], .02); lines = []; k = G.q['leg']
    for q, sg, lo in (('L', 1, low[0]), ('R', -1, low[1])):
        t, n, f = J('Thigh' + q), J('Shin' + q), J('Foot' + q); r.limb('Thigh' + q, [(*t, .092 * k), (*lerp(t, n, .5), .078 * k), (*n, .064 * k), (*lerp(n, f, lo), .062 * k)], .02); fr, sd = V(0, -.05, 0), V(sg * .05, 0, 0)
        lines += [((t + sd, lerp(t, n, .45) + sd * .9 + fr * .4, n + sd * .7 - fr * .4), .012, .010), ((t + fr * 1.2, lerp(t, n, .5) + fr * .9 - sd * .3, n - sd * .6 + fr * .2), .012, .009), ((t - fr * 1.2, lerp(t, n, .5) - fr * .9, n - fr * .8 + sd * .3), .012, .010), ((lerp(t, n, .80) + fr * .6 - sd * .4, lerp(t, n, .92) + fr * .5 + sd * .2, n + sd * .6 - fr * .3), .007, .007), ((lerp(t, n, .86) - fr * .8 - sd * .4, n - fr * .7, lerp(t, n, .9) - fr * .6 + sd * .5), .006, .007), ((p(0, -.02, .52), lerp(t, n, .25) + fr * .7, lerp(t, n, .35) + sd), .010, .007)]
        r.ball(None, lerp(n, f, lo + .03) + V(sg * .02, -.04, 0), .016, .008, op=1)
    fo = folds(body, *lines); bs = [bunch(J('Thigh' + q), J('Shin' + q), t0, t1, n_, .0085 * fat, i, sl) for i, (q, t0, t1, n_, sl) in enumerate((('L', .15, .60, 2.2, 1.2), ('R', .15, .60, 2.2, -1.2), ('L', .62, .98, 3., -1.), ('R', .62, .98, 3., 1.)))]
    return Piece.of('breeches', plate(body, r, .0035, .0052, .0040, .0025, .007, lambda P, b, q: 1.4 * fo(P) * fat + sum(g(P) for g in bs) + .0085 * fat * np.clip(.35 + fbm(P * 7, 3, 5), 0, 1)), mat, faces), fo
def neckcloth(G, mat, rolls=3, r=(.0145, .0115), R=.066, faces=1300, slack=1., name='scarf', step=.0032, share=(.55, .45), lines=9):
    # A cloth wound loosely round the neck, over the seam of the head. Returns the piece, and where a knot would sit.
    h, c = G.h, G.chest; X = c.axes[0]; s = Sculpt(.012); u0 = unit(h(0, -.03, .012) - c(0, .015, .945)); m0 = G.seam - u0 * .012; Yn = np.cross(u0, X); Xn = unit(np.cross(Yn, u0)); kk = h.k
    for k in range(rolls): s.limb('Neck', [(*(m0 + (Xn * sin(a) + Yn * cos(a)) * (R + .007 * k) * kk + u0 * (.026 - .021 * k + slack * (.006 * sin(2 * a + 2 * k) + .012 * cos(a)))), r[0], r[1]) for a in np.linspace(0, 2 * pi, 13)], .009, wide=u0, n=32)
    kn = m0 + Xn * .034 + V(0, -.066, -.030) * kk; s.ball('Neck', kn, (.020, .016, .018), .010); [s.line([m0 + (Xn * sin(a) + Yn * cos(a)) * .09 + u0 * .03, m0 + (Xn * sin(a + .5) + Yn * cos(a + .5)) * .09 - u0 * .03], .006, .004, sym=False) for a in np.linspace(0, 6.2, lines)]
    return Piece.of(name, s.field(step), mat, faces, shares({'Neck': share[0], 'Chest': share[1]})), kn
