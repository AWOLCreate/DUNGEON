# The variants: what six of the creatures wear over the body they share. Each piece is made in the creature's own space, standing as it was
# sculpted, and belongs to one bone; the game hands it to that bone as it is (CreatureVariants.cs). The hide under it takes the variant's tint.
import sys, os, importlib
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'forge'))
from parts import *
import mats
def lying(body, rows, lift=0., turns=9):
    # Rows of places brought down onto a surface, and held off it by this much.
    P = np.asarray(rows, float); p, n = body.on(P.reshape(-1, 3), turns); l = np.broadcast_to(np.asarray(lift, float), P.shape[:2]).reshape(-1, 1); return (p + n * l).reshape(P.shape), n.reshape(P.shape)
def needs(m, *names):
    # These were cut to bodies that have since been made anew; the files they made stay in the game for want of anything better, and cannot be made again on these.
    gone = [k for k in names if not hasattr(m, k)]
    if gone: raise SystemExit(f'{m.__name__}.py has no {", ".join(gone)} any more: this set of worn pieces belongs to an older body. The variant has a body of its own now (beasts/, run.py); nothing was written.')
class Beaten:
    # A body with its surface moved in and out (metres, by place), so that sheet laid over it is bent and not thickened.
    def __init__(s, body, by): s.body, s.by = body, by
    def field(s, step, pad=.03, box=None): g = s.body.field(step, pad, box); near = abs(g.g) < .06; g.g[near] -= s.by(g.points()[near]).astype(np.float32); return g
def leaf(P, half, thick=.003, side=None, ends=(1, 1, .9, .55, .06), dish=.25, ragged=0., seed=0, cols=5):
    # A hanging strip, feather or tatter along a line of places P with sides given by side: broad, dished, drawn to an end.
    P = np.asarray(P, float); P = np.stack([np.interp(np.linspace(0, 1, 7), np.linspace(0, 1, len(P)), P[:, i]) for i in range(3)], 1); T = np.gradient(P, axis=0); r = np.random.default_rng(seed); S = np.asarray(side, float); S = np.broadcast_to(S, P.shape); S = S - T * ((S * T).sum(1) / np.maximum((T * T).sum(1), 1e-12))[:, None]; S = S / np.maximum(np.linalg.norm(S, axis=1, keepdims=True), 1e-9); N = np.cross(T, S); N /= np.maximum(np.linalg.norm(N, axis=1, keepdims=True), 1e-9)
    w = np.interp(np.linspace(0, 1, 7), np.linspace(0, 1, len(ends)), ends) * half; u = np.linspace(-1, 1, cols); Q = P[:, None] + S[:, None] * (u[None, :, None] * w[:, None, None]) * (1 + ragged * r.normal(0, .25, (7, cols)))[..., None] - N[:, None] * (dish * u ** 2)[None, :, None] * w[:, None, None]
    if ragged: Q[-1] += T[-1] / max(np.linalg.norm(T[-1]), 1e-9) * (r.uniform(-1, .4, cols) * ragged * half * 1.6)[:, None]
    return orient(sheet(Q, np.linspace(thick, thick * .5, 7)[:, None] * np.ones(cols)))
def bell(at, r, axis=(0, 0, 1)): return lathe([(0, -1.05), (.35, -1.02), (.72, -.78), (.98, -.30), (1.0, .05), (.90, .12), (1.0, .18), (.98, .30), (.72, .74), (.34, .98), (.26, 1.02), (.26, 1.22), (0, 1.24)], at, axis, 12) if r == 1 else (lambda m: ((m[0] - np.asarray(at, np.float32)) * r + np.asarray(at, np.float32), m[1]))(bell(at, 1, axis))


# ---- The Scavenger in plate ------------------------------------------------------------------------------------------------------
def armored():
    import scavenger as S; needs(S, 'h', 'J', 'body', 'HA'); h, J, bd = S.h, S.J, S.body(); HA = np.array(S.HA); out = {k: [] for k in ('ScavHelm__Head', 'ScavPlate__Chest', 'ScavPauldronL__ArmL', 'ScavPauldronR__ArmR')}
    steel, black, brass = mats.metal('8a8985', .55, .42), mats.metal('4b4a4c', .70, .34, '1d1c1e'), mats.metal('a8803c', .12, .5, '3a2a12', '3f4a2c'); lea = mats.leather('33241a', '140d09', '7d5f42'); lining = mats.cloth('5b4a37', '211a12', '87745a', dirt=.8)
    put = lambda k, n, m, mat, **q: out[k].append(Piece(n, *m, mat, k.split('__')[1], **q)); make = lambda k, n, g, mat, f, **q: out[k].append(Piece.of(n, g, mat, f, k.split('__')[1], **q))
    # A man's helmet on a goblin: slots hacked for the ears, the face cut away for the nose, and the crown laid open by the one blow that killed its first owner. The crest stands out of the cut.
    K = 'ScavHelm__Head'; s = Sculpt(.03); s.ball('Head', h(0, .002, .086), (.112, .130, .114), .02, axes=HA); s.limb('Head', [(*h(0, .0, .08), .108, .116), (*h(0, -.010, .02), .112, .118), (*h(0, -.030, -.045), .124, .134)], .03)
    r = Sculpt(.01).box('Head', h(0, -.01, .09), (.2, .2, .15), .01, axes=HA); X = V(*HA[1]); U = V(*HA[2])
    r.box(None, h(0, .12, .016), (.052, .10, .076), .018, op=1, axes=HA); r.ball(None, h(.046, .13, .072), (.044, .06, .026), .008, op=1, axes=HA, sym=True); r.ball(None, h(0, .13, .055), (.036, .08, .040), .014, op=1, axes=HA)     # the face
    for sg in (1, -1): r.limb(None, [(sg * .06, -.10, 1.095, .036, .042), (sg * .20, -.085, 1.125, .050, .050)], .01, op=1)                                                                  # the ears
    q = [(.018 - .10 * u, .052 - .175 * u) for u in np.linspace(0, 1, 9)]; r.limb(None, [(*h(x, f, .22), .010 * sin(pi * min(1, .06 + .94 * u)) ** .5 + .003, .10) for (x, f), u in zip(q, np.linspace(0, 1, 9))], .003, op=1, wide=(1, 0, 0), n=24)     # the cut
    r.under(h(0, .0, -.040), V(0, 0, -1) + X * .10, .01, 2)
    def beat(P): l = P - J('Head'); f, u = l @ X, l @ U; return .011 * smooth(np.min([np.hypot(l[:, 0] - x, f - y) for x, y in q], 0), .026, .010) * smooth(u, .11, .15) - .007 * smooth(np.linalg.norm(P - h(-.085, .055, .125), axis=1), .036, .004) - .006 * smooth(np.linalg.norm(P - h(.075, -.06, .135), axis=1), .030, .004) + .012 * smooth(u, -.010, -.045) + .0009 * fbm(P * 24, 3, 4)
    def ex(P, d, e): u = (P - J('Head')) @ U; return .0032 * smooth(abs(u - .100), .015, .011) + .0028 * smooth(abs(u + .010), .007, .004)
    make(K, 'helm', plate(Beaten(s, beat), r, .008, .0046, .0024, .0026, .0085, ex), steel, 5200)
    for i in range(18):
        a = i * 2 * pi / 18 + .17; p, n = s.on([h(.2 * sin(a), .2 * cos(a), .100)]); p, n = p[0], n[0]
        if r.at([p])[0] < -.006: put(K, 'rivet', stud(p + n * .0150, n, .0048, .0030, 7), brass)
    nb = [h(0, .104, .150), h(0, .128, .120), h(0, .134, .100), h(.001, .139, .084)]; m = leaf([p + X * .015 for p in nb], .0135, .0062, (1, 0, 0), (.75, .9, 1, .95, .45), .35); put(K, 'nasal', m, steel); [put(K, 'rivet', stud(h(x, .137, .108), X, .0036, .0026, 7), brass) for x in (-.007, .007)]
    for sg in (1, -1): p, n = s.on([h(sg * .11, .055, .000)]); p, n = p[0] + n[0] * .013, n[0]; put(K, 'chin', leaf([p + n * .004, p + V(-sg * .006, -.004, -.040), p + V(-sg * .022, -.006, -.078), p + V(-sg * .036, .0, -.104)], .0085, .0036, (0, 1, 0), (1, 1, 1, .8, .4), .1), lea); put(K, 'chinrivet', stud(p + n * .006, n, .006, .0036, 8), brass)
    p, n = s.on([h(-.085, -.035, .055)]); 
    # Breastplate: keeled and rolled, holed once and mended with a brass patch, two lames below it, hung on straps that were never made for it.
    K = 'ScavPlate__Chest'; b = bd.copy(); b.limb('Chest', [(0, .024, .60, .094, .106), (0, .021, .68, .108, .119), (0, .030, .77, .120, .110), (0, .034, .84, .116, .092), (0, .035, .89, .098, .075)], .03)
    r = Sculpt(.02).box('Chest', (0, -.05, .752), (.150, .110, .105), .02); r.limb(None, [(.17, .02, .90, .062, .09), (.19, .03, .80, .058, .09)], .015, op=1, sym=True); r.ball(None, (0, -.09, .905), (.082, .10, .062), .012, op=1); r.under((0, .045, .75), (0, 1, 0), .01, 2)
    def beat(P): x, y, z = P.T; return .010 * smooth(abs(x), .034, .002) * smooth(z, .66, .74) - .010 * smooth(np.linalg.norm(P - V(-.055, -.095, .775), axis=1), .036, .004) - .005 * smooth(np.linalg.norm(P - V(.03, -.10, .70), axis=1), .024, .004) + .0009 * fbm(P * 24, 3, 5)
    def ex(P, d, e): x, y, z = P.T; return .0026 * smooth(abs(abs(x) - .055 - (z - .72) * .25), .0055, .002) * smooth(z, .67, .69) * smooth(z, .84, .82)
    make(K, 'breast', plate(Beaten(b, beat), r, .013, .0046, .0025, .0034, .010, ex), steel, 4600)
    for i, (z0, z1, o) in enumerate(((.626, .668, .0105), (.588, .636, .0070))): r = Sculpt(.01).box('Chest', (0, -.05, (z0 + z1) / 2), (.135 - .006 * i, .11, (z1 - z0) / 2), .006); r.under((0, .040, .7), (0, 1, 0), .01, 2); make(K, 'lame', plate(Beaten(b, lambda P, z0=z0: .007 * smooth(P[:, 2], z0 + .022, z0)), r, o, .0042, .0025, .0022, .007), steel, 1700); g = [b.on([(sg * x, -.2, z0 + .017)]) for sg in (1, -1) for x in (.045, .095)]; [put(K, 'rivet', stud(p[0] + n[0] * (o + .008), n[0], .0046, .003, 7), brass) for p, n in g]
    r = Sculpt(.01).box('Chest', (.056, -.10, .770), (.036, .08, .030), .008, axes=(unit((1, 0, .35)), (0, 1, 0), unit((-.35, 0, 1)))); make(K, 'patch', plate(b, r, .0165, .0034, .0025, .001, .004), brass, 420)
    for a, c in ((-1, -1), (1, -1), (1, 1), (-1, 1)): p, n = b.on([V(.056, -.13, .770) + unit((1, 0, .35)) * a * .028 + unit((-.35, 0, 1)) * c * .022]); put(K, 'rivet', stud(p[0] + n[0] * .0200, n[0], .0042, .003, 7), steel)
    for sg in (1, -1):
        line = [(sg * .070, -.080, .820), (sg * .086, -.040, .900), (sg * .088, .035, .935), (sg * .076, .095, .905), (sg * .060, .135, .840)]; m, p, d, t = strap(b, line, .0125, .0042, .0195, 26); put(K, 'strap', m, lea); put(K, 'buckle', buckle(p[7], d[7], t[7], .0175, .0145, .0025), brass)
        for z in (.70, .775): m, p, d, t = strap(b, [(sg * .108, -.030, z), (sg * .128, .020, z + .004), (sg * .120, .075, z + .008), (sg * .085, .125, z + .010)], .0105, .0038, .0185, 22); put(K, 'strap', m, lea); put(K, 'buckle', buckle(p[6], d[6], t[6], .015, .0125, .0023), brass)
    # Shoulders from two different suits: the left great and spiked, over the pot lid; the right three black lames.
    K = 'ScavPauldronL__ArmL'; a = J('ArmL'); t = unit((.52, -.10, .85)); x = unit(np.cross((0, 1, 0), t)); y = np.cross(t, x); A = (x, y, t); c = a + t * .024; cap = Sculpt(.02).ball('ArmL', c, (.098, .106, .078), .02, axes=A); cap.limb('ArmL', [(*(c + x * .03), .094, .098), (*(a + V(.075, .022, -.085)), .066, .074)], .03)
    for i, (lo, hi, o) in enumerate(((.012, .2, .012), (-.026, .030, .0075), (-.066, -.012, .003))): r = Sculpt(.01).box('ArmL', c + t * (lo + hi) / 2 + x * .02, (.17, .125 - .008 * i, (hi - lo) / 2), .006, axes=A); r.under(c - x * (.050 if i == 0 else .006), -x, .012, 2); make(K, f'lame{i}', plate(Beaten(cap, lambda P, i=i, lo=lo: .009 * smooth((P - c) @ t, lo + .026, lo) + (.010 * smooth(abs((P - c) @ y), .022, .003) if i == 0 else 0) - .008 * smooth(np.linalg.norm(P - c - x * .055 + y * .05 - t * .05, axis=1), .030, .004) + .0009 * fbm(P * 24, 3, i)), r, o, .0044, .0025, .0026, .008), steel, (3000, 1700, 1600)[i]); g = [cap.on([c + t * (lo + .012) + (x * cos(q) + y * sin(q)) * .2]) for q in np.linspace(-1.35, 1.35, 7)] if i else []; [put(K, 'rivet', stud(p[0] + n[0] * (o + .013), n[0], .0044, .003, 7), brass) for p, n in g]
    p, n = cap.on([c + t * .2 + x * .04]); p, n = p[0] + n[0] * .020, n[0]; put(K, 'spikebase', lathe([(0, -.008), (.021, -.008), (.0225, .0), (.018, .006), (.0135, .009), (0, .009)], p, n, 12), black); put(K, 'spike', swept([(*(p + n * z), w) for z, w in ((0, .0125), (.022, .0105), (.050, .0058), (.078, .0006))], 8, (0, 1, 0), 6), steel)
    for q, u in ((1.9, .7), (-1.9, .7)): p, n = cap.on([c + t * .02 * u + (x * cos(q * .62) + y * sin(q * .62)) * .2]); p, n = p[0] + n[0] * .016, n[0]; put(K, 'spike', swept([(*(p + n * z), w) for z, w in ((-.004, .0095), (.016, .0075), (.044, .0005))], 7, (0, 0, 1), 5), steel)
    m, *_ = strap(cap, [c + (x * cos(q) * .2 + y * sin(q) * .2) - t * .082 for q in np.linspace(-1.9, 1.9, 9)], .010, .0036, .0020, 30); put(K, 'strap', m, lea)
    K = 'ScavPauldronR__ArmR'; a = J('ArmR'); t = unit((-.60, -.06, .80)); x = unit(np.cross((0, -1, 0), t)); y = np.cross(t, x); A = (x, y, t); c = a + t * .006; cap = Sculpt(.02).ball('ArmR', c, (.072, .078, .062), .02, axes=A); cap.limb('ArmR', [(*(c + x * .02), .070, .072), (*(a + V(-.070, .040, -.120)), .050, .058)], .03)
    for i, (lo, hi, o) in enumerate(((.006, .2, .0105), (-.030, .022, .0065), (-.070, -.016, .0025))): r = Sculpt(.01).box('ArmR', c + t * (lo + hi) / 2 + x * .02, (.14, .092 - .006 * i, (hi - lo) / 2), .006, axes=A); r.under(c - x * (.036 if i == 0 else .004), -x, .012, 2); make(K, f'lame{i}', plate(Beaten(cap, lambda P, i=i, lo=lo: .008 * smooth((P - c) @ t, lo + .024, lo) + (.0035 * smooth(np.sin((P - c) @ y * 230), .0, .9) * smooth((P - c) @ t, .026, .040) if i == 0 else 0) + .0009 * fbm(P * 24, 3, 7 + i)), r, o, .0042, .0024, .0025, .0075), black, (2600, 1500, 1400)[i]); g = [cap.on([c + t * (lo + .011) + (x * cos(q) + y * sin(q)) * .2]) for q in np.linspace(-1.2, 1.2, 6)] if i else []; [put(K, 'rivet', stud(p[0] + n[0] * (o + .012), n[0], .0042, .003, 7), brass) for p, n in g]
    m, *_ = strap(cap, [c + (x * cos(q) * .2 + y * sin(q) * .2) - t * .084 for q in np.linspace(-1.9, 1.9, 9)], .009, .0034, .0020, 28); put(K, 'strap', m, lea); return out


# ---- The Trickster ---------------------------------------------------------------------------------------------------------------
def trickster():
    import scavenger as S; needs(S, 'h', 'J', 'body', 'HA'); h, J, bd = S.h, S.J, S.body(); HA = np.array(S.HA); out = {k: [] for k in ('TrickHood__Head', 'TrickMantle__Chest', 'TrickCapeL__ArmL', 'TrickCapeR__ArmR')}; rn = np.random.default_rng(4)
    def motley(m):       # two colours meeting down the middle, lozenges worn into both, patches
        P = m['P']; a, b = mats.cloth('3b3050', '14101f', '64587a', dirt=1.)(m), mats.cloth('6b5120', '271b0a', '937a48', dirt=1.)(m); s = np.sin(P[:, 0] * 62 + P[:, 2] * 40 + fbm(P * 9, 2, 5) * .5) * np.sin(P[:, 0] * 62 - P[:, 2] * 40); k = smooth(s * np.where(P[:, 0] > 0, 1, -1) + .0, -.05, .05); return {q: mix(a[q], b[q], k) if np.ndim(a[q]) else a[q] for q in a}
    violet, ochre, black, rope, brass, feather, bone_ = mats.cloth('3b3050', '14101f', '64587a', dirt=.9), mats.cloth('6b5120', '271b0a', '937a48', dirt=.9), mats.cloth('2c2a30', '100f12', '57535c'), mats.cloth('8d774f', '3a2d1a', 'b8a274', 1500, .5), mats.metal('b08a42', .06, .6, '3a2a12', '3f4a2c'), mats.plain('16151b', .42), mats.bone('c8bd9e', '5a4a30')
    put = lambda k, n, m, mat, **q: out[k].append(Piece(n, *m, mat, k.split('__')[1], **q)); make = lambda k, n, g, mat, f, **q: out[k].append(Piece.of(n, g, mat, f, k.split('__')[1], **q))
    # The hood: deep over the brow, holes for the ears, its long point flopped over to one side with a bell in the end.
    K = 'TrickHood__Head'; s = Sculpt(.03); s.ball('Head', h(0, .012, .100), (.116, .128, .112), .02, axes=HA); s.limb('Head', [(*h(0, .0, .09), .114, .122), (*h(0, -.020, .02), .112, .118), (*h(0, -.040, -.050), .100, .112)], .03); tip = [h(0, .0, .140), h(-.008, -.075, .185), h(-.034, -.150, .190), h(-.080, -.205, .140), h(-.108, -.218, .060)]; s.limb('Head', [(*p, w) for p, w in zip(tip, (.096, .066, .042, .027, .015))], .03, n=30)
    for i in range(9): a = i / 8; s.line([h(-.115, .02 - .10 * a, .05 + .05 * a), h(-.06, -.03 - .10 * a, .145 + .06 * a), h(.06, -.04 - .09 * a, .150 + .05 * a), h(.115, .01 - .08 * a, .06 + .05 * a)], .011, .0062 * (-1) ** i, sym=False)
    tc = curve(np.array([(*p, w) for p, w in zip(tip, (.096, .066, .042, .027, .015))]), 40)
    for i in range(7): k = 12 + 4 * i; ax = unit(tc[k + 1, :3] - tc[k - 1, :3]); u_ = unit(np.cross(ax, (1, .2, .1))); v_ = np.cross(ax, u_); s.line([tc[k, :3] + (u_ * cos(q) + v_ * sin(q)) * tc[k, 3] + ax * .008 * sin(2 * q + i) for q in np.linspace(i, i + 4.6, 8)], .008, .0034 * (1 if i % 2 else -1), sym=False)     # the slack of it, creased where it bends
    r = Sculpt(.01).box('Head', h(-.03, -.07, .14), (.22, .28, .22), .01, axes=HA); r.limb(None, [(*h(0, .16, .045), .076, .066), (*h(0, .05, .010), .070, .062), (*h(0, .02, -.08), .062, .070)], .02, op=1, wide=(1, 0, 0)); r.under(h(0, 0, -.062), V(0, 0, -1), .012, 2)
    for sg in (1, -1): r.limb(None, [(sg * .06, -.10, 1.095, .034, .042), (sg * .20, -.085, 1.125, .050, .050)], .01, op=1)
    make(K, 'hood', plate(s, r, .004, .0055, .003, .0050, .011, lambda P, d, e: .0025 * fbm(P * 16, 3, 3) + .0008 * fbm(P * 60, 2, 3)), motley, 4600)
    e = tip[-1] - V(0, 0, .020); put(K, 'bell', bell(e, .017, (.15, .05, 1)), brass); put(K, 'tie', swept([(*(tip[-1] + V(cos(q), sin(q), 0) * .0185 + V(0, 0, .006)), .0034) for q in np.linspace(0, 2 * pi, 11)[:-1]], 5, (0, 0, 1), closed=True), rope)
    # A patch, its stitches; a rook's feathers and two teeth stuck through the side.
    r = Sculpt(.008).box('Head', h(.07, .02, .165), (.030, .034, .05), .006, axes=HA); make(K, 'patch', plate(s, r, .0088, .0030, .0025, .0006, .003), black, 420)
    for a in np.linspace(0, 2 * pi, 15)[:-1]: u, v = cos(a), sin(a); k = 1 / max(abs(u), abs(v)); p, n = s.on([h(.07 + .029 * u * k, .02 + .033 * v * k, .175)]); d = unit(V(u, 0, 0) + V(*HA[1]) * v); d = unit(d - n[0] * (d @ n[0])); q = p[0] + n[0] * .0125; put(K, 'stitch', swept([(*(q - d * .006), .0011), (*(q + n[0] * .0012), .0014), (*(q + d * .006), .0011)], 4, np.cross(d, n[0])), rope)
    for i in range(4): p, n = s.on([h(-.10, .045 - .012 * i, .115 - .006 * i)]); p, n = p[0] + n[0] * .010, n[0]; d = unit(V(-.35, .55, .85 - .22 * i)); L = .150 - .022 * i; put(K, 'feather', leaf([p + d * L * u + n * .020 * sin(pi * u) + V(0, .02, -.03) * u * u for u in np.linspace(0, 1, 6)], .0135, .0016, np.cross(d, n), (.18, .9, 1, .85, .1), .18), feather, dense=.9); put(K, 'quill', swept([(*(p - d * .012), .0022), (*(p + d * L * .5 + n * .0215), .0014), (*(p + d * L * .93 + n * .006 + V(0, .017, -.026)), .0006)], 4), bone_)
    p, n = s.on([h(-.10, .030, .105)]); put(K, 'toggle', lathe([(0, -.004), (.013, -.004), (.0145, 0), (.012, .004), (.004, .0045), (0, .003)], p[0] + n[0] * .014, n[0], 12), bone_)
    # The mantle: two courses of tatters and rook's feathers over a cape that ends at the elbows, a cord of stolen trinkets across it.
    K = 'TrickMantle__Chest'; c = Sculpt(.04); c.limb('Chest', [(0, .020, .955, .096, .092), (0, .028, .925, .118, .108), (0, .042, .885, .150, .128), (0, .048, .835, .158, .150), (0, .050, .790, .150, .158)], .03, n=40); 
    for i in range(13): a = i * 2 * pi / 13 + .2; d = V(sin(a), -cos(a), 0); c.line([V(0, .02, .94) + d * (.10, .10, 0), V(0, .04, .88) + d * (.146, .125, 0), V(0, .05, .80) + d * (.150, .155, 0)], .016, .0065, sym=False)
    r = Sculpt(.01).box('Chest', (0, .04, .885), (.30, .26, .068), .008); r.limb(None, [(0, -.16, .97, .030, .10), (.004, -.17, .88, .022, .10), (.004, -.18, .78, .050, .10)], .01, op=1); r.ball(None, (0, .02, .965), (.094, .090, .040), .01, op=1); [r.ball(None, (.160 * sin(a), .05 - .175 * cos(a), .815), (.020, .020, .013 + .008 * (i % 3)), .004, op=1) for i, a in enumerate(np.linspace(.4, 2 * pi - .4, 17))]
    make(K, 'cape', plate(c, r, -.0035, .0060, .0034, .0028, .008, lambda P, d, e: .0020 * fbm(P * 18, 3, 3)), violet, 3600)
    for row, (z, L, w, o, m) in enumerate(((.850, .115, .030, .0065, 1), (.905, .088, .026, .0115, 0))):
        n_ = (30, 23)[row]
        for i in range(n_):
            a = .34 + (2 * pi - .68) * (i + .5 * row) / (n_ - 1 + .5 * row); d = V(sin(a), -cos(a), 0); rx, ry = (.156, .148) if row == 0 else (.142, .124); p0 = V(0, .046, z) + d * (rx, ry, 0); l = L * rn.uniform(.8, 1.2); ln = [p0 + d * (.16, .12, 0) * u * .55 * l / .1 * .5 + V(0, 0, -l * u) for u in np.linspace(0, 1, 6)]; P, N = lying(c, [ln], o); q = P[0]; q[2:] += (N[0] * V(1, 1, .3))[2:] * np.linspace(.001, .014, 4)[:, None]; sd = V(cos(a), sin(a), 0); fth = (i + row) % 3 == 1
            if row == 0 and abs(d[0]) > .80: continue          # the arm's cape hangs here
            if fth: put(K, 'feather', leaf(q, w * .62, .0018, sd, (.5, .9, 1, .8, .08), .2), feather); put(K, 'quill', swept([(*(q[0] + N[0][0] * .002), .0016), (*(q[3] + N[0][3] * .0022), .0012), (*q[5], .0006)], 4), bone_)
            else: put(K, 'tatter', leaf(q, w, .0032, sd, (.95, 1, .95, .85, .55), .12, .45, i + 40 * row), (black, ochre, violet)[(i // 2 + row) % 3])
    cl = [(.034, -.115, .925), (.055, -.100, .940), (.092, -.040, .952), (.10, .04, .955), (.0, .125, .950), (-.10, .04, .955), (-.092, -.040, .952), (-.055, -.100, .940), (-.034, -.115, .925)]; put(K, 'collar', swept([(*p, .0165 + .003 * (-1) ** i, .012) for i, p in enumerate(cl)], 9, (0, 0, 1), 34), black)
    put(K, 'clasp', lathe([(0, -.005), (.021, -.005), (.0235, 0), (.020, .0045), (.014, .003), (.010, .006), (0, .0075)], (0, -.128, .912), (0, -1, .35), 18), brass); put(K, 'pin', swept([(-.034, -.130, .902, .0022), (0, -.139, .913, .0026), (.040, -.128, .926, .0006)], 5), bone_)
    cord = lying(c, [[(-.115, -.10, .900), (-.075, -.16, .850), (-.02, -.18, .828), (.045, -.18, .838), (.095, -.14, .872), (.120, -.09, .905)]], .020)[0][0]; cq = curve(np.c_[cord, np.full(len(cord), .0026)], 40); put(K, 'cord', swept(cq, 5), rope)
    for i, k in enumerate((4, 9, 14, 19, 24, 29, 34)):
        p = cq[k, :3] - V(0, .004, .012)
        if i % 3 == 0: put(K, 'bell', bell(p, .0105), brass)
        elif i % 3 == 1: put(K, 'coin', lathe([(0, -.0012), (.0125, -.0012), (.0135, 0), (.0125, .0012), (.010, .0006), (0, .0010)], p - V(0, .003, .004), (.1, -1, .15), 14), brass)
        else: put(K, 'tooth', fang(p + V(0, 0, .006), (.05, -.1, -1), .032, .0062, (0, .15, 0)), bone_)
    # A cape to each shoulder, sewn to the mantle's edge: cloth over the joint, two courses of tatters and feathers falling from it.
    for K, sg in (('TrickCapeL__ArmL', 1), ('TrickCapeR__ArmR', -1)):
        b = K[-4:]; a = J(b); t = unit((sg * .52, -.06, .85)); x = unit(np.cross((0, sg, 0), t)); y = np.cross(t, x); A = (x, y, t); c = a + t * .022; big = 1. if sg > 0 else .88
        cap = Sculpt(.02).ball(b, c, V(.106, .114, .086) * big, .02, axes=A); cap.limb(b, [(*(c + x * .02), .098 * big, .104 * big), (*(a + V(sg * .055, .016, -.110)), .078 * big, .086 * big)], .03)
        for i in range(9): q = -2.0 + 4. * i / 8; d = x * cos(q) + y * sin(q); cap.line([c + t * .080 + d * .02, c + t * .035 + d * .10 * big, c - t * .05 + d * .115 * big], .013, .0085 * (-1) ** i, sym=False)
        r = Sculpt(.01).box(b, c + t * .056 + x * .02, (.17, .16, .088), .006, axes=A); r.under(c - x * .064, -x, .012, 2); [r.ball(None, c - t * .032 + (x * cos(q) + y * sin(q)) * .115 * big, .012 + .006 * (i % 3), .004, op=1) for i, q in enumerate(np.linspace(-2, 2, 11))]
        make(K, 'cape', plate(cap, r, .0015, .0058, .0034, .0026, .008, lambda P, d, e: .0018 * fbm(P * 18, 3, 3)), violet if sg > 0 else ochre, 1700)
        for row, (h0, L, w, o) in enumerate(((-.012, .120, .025, .0060), (.034, .080, .022, .0105))):
            n_ = (15, 11)[row]
            for i in range(n_):
                q = (-1.85 + 3.7 * i / (n_ - 1)) * (1 - .12 * row); d = x * cos(q) + y * sin(q); l = L * rn.uniform(.8, 1.2); P, N = lying(cap, [[c + t * (h0 - u * .05) + d * .2 for u in np.linspace(0, 1, 4)]], o); e = P[0][-1]; dn = unit(P[0][-1] - P[0][0]); dn = unit(dn * .8 + V(0, 0, -1)); ln = np.array([*P[0], *[e + dn * (l - .05) * u + N[0][-1] * .006 * u for u in np.linspace(.3, 1, 4)]]); sd = np.cross(N[0][0], dn)
                if (i + row) % 3 == 1: put(K, 'feather', leaf(ln, w * .62, .0018, sd, (.5, .9, 1, .8, .08), .2), feather); put(K, 'quill', swept([(*(ln[0] + N[0][0] * .002), .0016), (*(ln[3] + N[0][3] * .0022), .0012), (*ln[6], .0006)], 4), bone_)
                else: put(K, 'tatter', leaf(ln, w, .0032, sd, (.95, 1, .95, .85, .55), .12, .45, i + 40 * row + 90 * (sg > 0)), (black, ochre, violet)[(i // 2 + row) % 3])
    return out


# ---- The pack's leader -----------------------------------------------------------------------------------------------------------
def alpha():
    import hound as H; h, J = H.h, H.J; bd = H.hide(False); out = {k: [] for k in ('AlphaMane__Withers', 'AlphaRidge__Spine', 'AlphaCrest__Skull')}; rn = np.random.default_rng(9); j = lambda k=1.: k * rn.uniform(-1, 1)
    put = lambda k, n, m, mat, **q: out[k].append(Piece(n, *m, mat, k.split('__')[1], **q))
    horn = mats.bone('b8a888', '2c2018', 1.15, 1.); red = lambda m: (lambda r: {**r, 'col': mix(r['col'] * .62, srgb('4a211c'), .62 * smooth(m['P'][:, 2], .58, .74))})(H.fur_stuff(m))
    # A mane that stands up over the shoulders, longest at the withers, and falls down both sides of the chest as a ruff.
    for i in range(620):
        u = rn.uniform(0, 1); a = rn.uniform(-.86, .86) * rn.uniform(.55, 1); y = -.33 + .34 * u; top = 1 - abs(a); x = a * .13; q, n = bd.on([(x * 1.2, y, np.interp(abs(a), [0, .5, 1], [.80, .70, .54]))]); q, n = q[0], n[0]; L = (.075 + .125 * top) * rn.uniform(.75, 1.25) * (1 - .35 * abs(2 * u - 1)); d = n * (.30 + .85 * top ** 2) + V(j(.16), 1.0 - .2 * (1 - top), .25 * top - .55 * (1 - top)); put('AlphaMane__Withers', 'mane', tuft(q - n * .003, d, L, .0052 * rn.uniform(.75, 1.3), .42, np.cross(n, d) + V(.01, 0, 0), .62, 6, 4, j(.22)), red, thin=True)
    # Old spines broken out of the backbone, each with the split skin risen round it.
    for i, (y, L) in enumerate(((-.030, .115), (.020, .135), (.072, .120), (.122, .098), (.172, .080), (.222, .062))):
        q, n = bd.on([(0, y, .80)]); q = q[0]; d = unit((j(.12), .55 + .05 * i, 1)); w = .0150 - .0010 * i; pts = [(*(q - d * .022), w * 1.25, w * 1.5), (*(q + d * L * .10), w * 1.12, w * 1.45), (*(q + d * L * .28), w * .86, w * 1.25), (*(q + d * L * .55 + V(0, .012, -.002)), w * .62, w * .92), (*(q + d * L * .80 + V(0, .026, -.006)), w * .36, w * .55), (*(q + d * L + V(0, .042, -.012)), w * .05, w * .07)]; m = swept(pts, 9, (1, 0, 0), 12); v = m[0]; m = (v + (normals(v, m[1]) * (fbm(v * (70, 70, 34), 3, i) * .0030)[:, None]).astype(np.float32), m[1]); put('AlphaRidge__Spine', 'spine', m, horn)
        for sg in (1, -1):
            for k in range(2): p, n = bd.on([(sg * (.020 + .012 * k), y + .014 - .020 * k, .75)]); put('AlphaRidge__Spine', 'barb', fang(p[0], n[0] * .6 + V(sg * .5, .7, .5), .040 - .012 * k - .002 * i, .0068, (0, .10, -.12), 6), horn)
    for i in range(26): y = rn.uniform(-.06, .24); q, n = bd.on([(j(.030), y, .75)]); put('AlphaRidge__Spine', 'hackle', tuft(q[0], n[0] * .35 + V(j(.25), 1, .25), .060 * rn.uniform(.7, 1.3), .0115, .6, (1, .2, 0), .32, 5, 5, j(.3)), H.fur_stuff, thin=True)
    # A crown of bone: three plates down the keel of the skull, a pair of spurs swept back over the ears, one broken; a scarred brow.
    K = 'AlphaCrest__Skull'; sk = Sculpt(.02); H.head(sk)
    for i, (f, L, w) in enumerate(((.060, .046, .0125), (.022, .066, .0145), (-.020, .072, .0140))): q, n = sk.on([h(0, f, .12)]); d = unit(H.HU * 1. - H.HF * (.55 + .25 * i)); q = q[0]; m = swept([(*(q - d * .014), w * .9, w * 1.7), (*(q + d * L * .15), w * .62, w * 1.55), (*(q + d * L * .5 - H.HF * .004), w * .42, w * 1.05), (*(q + d * L * .85 - H.HF * .014), w * .22, w * .5), (*(q + d * L - H.HF * .022), w * .04, w * .06)], 9, (1, 0, 0), 11); put(K, 'plate', m, horn)
    for sg in (1, -1):
        pts = [h(.030, .058, .046), h(.044, .040, .078), h(.058, -.006, .110), h(.066, -.068, .128), h(.064, -.132, .130), h(.052, -.188, .150)]; ws = [.0165, .0155, .0130, .0100, .0062, .0008]
        if sg < 0: pts, ws = pts[:4], [.0165, .0155, .0130, .0112]
        c = curve(np.array([(*(p * (sg, 1, 1)), w) for p, w in zip(pts, ws)]), 34 if sg > 0 else 24); l = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(c[:, :3], axis=0), axis=1))]); c[:, 3] *= 1 + .10 * np.abs(np.sin(l * 260)) - .05; m = swept([(x, y, z, w, w * .82) for x, y, z, w in c], 10, (0, 0, 1)); v = m[0]; ax = unit(c[3, :3] - c[0, :3]); o1 = unit(np.cross(ax, (0, 0, 1))); o2 = np.cross(ax, o1); at = c[1, :3]
        for k, (dz, R_, w_) in enumerate(((-.002, 1.10, .0062), (.0065, 1.00, .0040))): put(K, 'burr', swept([(*(at + ax * dz + (o1 * cos(q) + o2 * sin(q) * .85) * .0165 * R_), w_ * (1 + .28 * sin(q * 7 + k * 2)), w_ * .9) for q in np.linspace(0, 2 * pi, 25)[:-1]], 6, ax, closed=True), horn)          # the burr it grows from
        if sg < 0: e = v[:, 1] > c[-1, 1] - .004; v[e] += (rn.normal(0, .0035, (e.sum(), 3))).astype(np.float32)
        put(K, 'spur', m, horn); q, n = sk.on([h(sg * .046, .098, .055)]); [put(K, 'burr', fang(sk.on([h(sg * (.030 + .008 * k), .086 - .022 * k, .06)])[0][0], H.HU * .8 - H.HF * .6 + V(sg * .5, 0, 0), .024 - .003 * k, .0062, sides=6), horn) for k in range(3)]
    return out


# ---- The hound nobody sees -------------------------------------------------------------------------------------------------------
def shadow():
    import hound as H; h, J = H.h, H.J; K = 'ShadowEyes__Skull'; out = {k: [] for k in (K, 'ShadowMane__Withers', 'ShadowRags__Croup', 'ShadowTail__Plume', 'ShadowHeelL__HockL', 'ShadowHeelR__HockR')}; put = lambda n, m, mat, **q: out[K].append(Piece(n, *m, mat, 'Skull', **q)); sk = Sculpt(.02); H.head(sk); cold = srgb('a8ecff'); C0 = H.EYE
    def fire(m):          # white at the heart, blue where it thins
        P = m['P'] * (np.sign(m['P'][:, :1]) * (1, 0, 0) + (0, 1, 1)); d = np.linalg.norm(P - C0, axis=1); n = fbm(P * 90, 3, 2); k = np.clip(1.2 - d / .055 + n * .12, .02, 1.2); return dict(col=np.tile(srgb('0b1418'), (len(P), 1)), rough=.4, glow=mix(srgb('2f8fd0') * .9, cold * 2.4, smooth(k, .35, 1.0)) * (.35 + k)[:, None])
    # Each eye burns: an almond of light set in the socket, a slit in it, and the light drawn back off it like breath in the cold.
    for sg in (1, -1):
        m1 = V(sg, 1, 1); c = C0 * m1; o = unit(H.HF * .5 + V(sg * .8, 0, 0)); side = unit(H.HF * .85 - V(sg * .5, 0, 0) - H.HU * .35); up = np.cross(o, side); up = up if up[2] > 0 else -up
        g = 9; Q = np.zeros((g, 5, 3))
        for i, u in enumerate(np.linspace(-1, 1, g)):
            for k, v in enumerate(np.linspace(-1, 1, 5)): Q[i, k] = c + o * (.0128 - .0045 * u * u - .0020 * v * v) + side * u * .0205 + up * v * .0085 * (1 - abs(u) ** 2.2) ** .8 + up * .0035 * (-u)
        put('eye', orient(sheet(Q, .0022)), fire, dense=2.)
        put('slit', swept([(*(c + o * .0150 + up * z), w, w * .5) for z, w in ((-.0072, .0004), (0, .0016), (.0072, .0004))], 6, side, 7), mats.plain('020304', .3))
        for i, (a, L, w, b) in enumerate(((.8, .072, .0036, .020), (.1, .050, .0028, .008))):
            p = c + o * .0110 - side * .015 + up * .003 * a; pts = []
            for t in np.linspace(0, 1, 8): q = p - H.HF * L * t + V(sg * .010 * sin(pi * t), 0, 0) + H.HU * (b * t + .006 * sin(5 * t + i)); s0, n0 = sk.on([q]); hold = sk.at([q])[0]; q = q + n0[0] * max(0, .0045 - hold); pts.append((*q, w * (1 - t) ** .8 * (1 + .35 * sin(9 * t + i)) + .0002, (w * (1 - t) ** .8 + .0002) * .55))
            put('wisp', swept(pts, 6, H.HU, 16), fire)
    # What it is made of comes away from it: a mane that streams like smoke off a wick, rags of it off the hips, a tail twice as long that divides, and the heels trailing.
    bd = H.hide(False); rn = np.random.default_rng(21); j = lambda k=1.: k * rn.uniform(-1, 1)
    def smoke(at):
        def f(m): P = m['P']; n = fbm(P * (60, 14, 60), 3, 4); far = np.clip(np.linalg.norm(P - at, axis=1) / .42, 0, 1); return dict(col=mix(srgb('05060a'), srgb('1b2433'), np.clip(far * .8 + n * .6, 0, 1)), rough=np.clip(.95 - .25 * n, .5, 1), H=.0008 * n, glow=srgb('3a78b0') * (.030 * far ** 2 * np.clip(.6 + n * 2, 0, 1.5))[:, None])
        return f
    def stream(k, p, d, L, w, lift, mat, sway=.13, n=13):
        # One strand: flat, drawn out to nothing, wandering as it goes.
        d = unit(d); s1 = unit(np.cross(d, (0, 0, 1))); a0, a1 = rn.uniform(0, 6.3, 2); pts = [(*(p + d * L * t + V(0, 0, lift * t * t) + (s1 * sin(a0 + 5 * t) + V(0, 0, 1) * cos(a1 + 6 * t)) * sway * L * t), w * sin(pi * min(1, .30 + .70 * max(t, 0))) ** .8 * (1 + .25 * sin(9 * t + a0)) + .0004, w * (1 - max(t, 0)) ** .8 * .26 + .0003) for t in np.linspace(-.04, 1, n)]; out[k].append(Piece('strand', *swept(pts, 5, unit(s1 * .5 + V(0, 0, 1) * rn.uniform(-1, 1)), 15), mat, k.split('__')[1], thin=True))
    M = smoke(np.array(J('Withers')))
    for i in range(92): u = rn.uniform(0, 1); a = rn.uniform(-.8, .8) * rn.uniform(.4, 1); q, n = bd.on([(a * .15, -.36 + .40 * u, np.interp(abs(a), [0, .5, 1], [.80, .70, .54]))]); top = 1 - abs(a); stream('ShadowMane__Withers', q[0] - n[0] * .004, n[0] * (.22 + .22 * top) + V(j(.12), 1, .10 * top - .30 * (1 - top)), rn.uniform(.20, .46) * (.5 + .6 * top), rn.uniform(.010, .024), .10 * top, M)
    M = smoke(np.array(J('Croup')))
    for i in range(40): a = rn.uniform(-1, 1); q, n = bd.on([(a * .14, rn.uniform(.10, .36), np.interp(abs(a), [0, .5, 1], [.80, .68, .48]))]); stream('ShadowRags__Croup', q[0] - n[0] * .004, n[0] * .35 + V(0, 1, .05 - .3 * abs(a)), rn.uniform(.16, .36), rn.uniform(.009, .020), .06 * (1 - abs(a)), M)
    M = smoke(np.array(J('Plume'))); t0 = np.array(J('Plume'))
    for i in range(18): u = rn.uniform(0, 1); p = t0 + (np.array(J('Plume2')) - t0) * u + V(j(.012), 0, j(.012)); stream('ShadowTail__Plume', p, V(j(.28), 1, .10 + j(.25)), rn.uniform(.30, .66), rn.uniform(.014, .030), .12, M, .13, 15)
    for K2, sg in (('ShadowHeelL__HockL', 1), ('ShadowHeelR__HockR', -1)):
        a, b = np.array(J('HockL')) * (sg, 1, 1), np.array(J('HeelL')) * (sg, 1, 1); M = smoke(a)
        for i in range(7): p = lerp(a, b, rn.uniform(0, .9)); stream(K2, p, V(j(.3), 1, .15 + j(.2)), rn.uniform(.10, .24), rn.uniform(.007, .013), .05, M)
    return out


# ---- The Brute the hill grew over ------------------------------------------------------------------------------------------------
def rock(b, at, r, seed, flat=.62, up=(0, 0, 1), step=.011):
    # A field stone: struck flat on several sides, its edges worn round.
    g = np.random.default_rng(seed); u = unit(up); x = unit(np.cross(u, (.3, 1, .1))); s = Sculpt(.03).ball(b, at, V(r, r * g.uniform(.78, .98), r * flat), .02, axes=(x, np.cross(u, x), u))
    for i in range(9): d = unit(g.normal(0, 1, 3)); R = r * (flat if abs(d @ u) > .6 else 1); s.under(np.asarray(at) + d * R * g.uniform(.66, .86), d, r * .10, 2)
    f = s.field(step); n = abs(f.g) < .05; P = f.points()[n]; f.g[n] += .010 * fbm(P * 9, 4, seed) * (r / .15) + .003 * fbm(P * 32, 3, seed + 1); return f
def ancient():
    import brute as R; needs(R, 'J', 'body'); J, bd = R.J, R.body(); keys = ('AncientCairnL__ArmL', 'AncientCairnR__ArmR', 'AncientCrown__Head', 'AncientSpine__Chest'); out = {k: [] for k in keys}; g = np.random.default_rng(12)
    st = mats.stone('7b7a68', '33342c', 'aeab95', 1.2, .8, None, '55682c', .5); men = mats.stone('8a8778', '3d3c35', 'bcb8a6', 1.5, 1., None, '4f6129', .5); root = mats.wood('4a3a28', '191109', (0, 0, 1), '84704f', 1.6)
    def lich(m): n = fbm(m['P'] * 40, 4, 2); return dict(col=mix(srgb('4c5628'), srgb('1c2410'), np.clip(.45 + n - m['cv'] * .5, 0, 1)[:, None]), rough=.95, H=.003 * n)
    def soil(m): n = fbm(m['P'] * 22, 4, 7); t = np.clip(m['N'][:, 2] * 1.2 - .1 + n, 0, 1); return dict(col=mix(srgb('2a2218') * (1 + n)[:, None], srgb('46521f') * (.8 + n)[:, None], t), rough=.96, H=.004 * n)
    put = lambda k, n, m, mat, **q: out[k].append(Piece(n, *m, mat, k.split('__')[1], **q)); make = lambda k, n, gr, mat, f, **q: out[k].append(Piece.of(n, gr, mat, f, k.split('__')[1], **q))
    def moss(k, p, n, r, sd): s = Sculpt(.02); b = k.split('__')[1]; q = np.random.default_rng(sd); t = unit(np.cross(n, (.2, 1, .3))); o = np.cross(n, t); [s.ball(b, np.asarray(p) + t * q.uniform(-r, r) + o * q.uniform(-r, r) - n * .008, V(1, 1, .55) * r * q.uniform(.35, .6), .02, axes=(t, o, n)) for _ in range(6)]; f = s.field(.009); z = abs(f.g) < .03; P = f.points()[z]; f.g[z] += .009 * fbm(P * 28, 3, sd); make(k, 'moss', f, lich, 420)
    def roots(k, start, seed, n=4, L=.40, w=.016):
        q = np.random.default_rng(seed); b = k.split('__')[1]
        for i in range(n):
            p = np.asarray(start, float) + q.uniform(-.07, .07, 3) * (1, 1, .2); d = unit((q.uniform(-.8, .8), q.uniform(-.8, .8), -1)); pts = []
            for t in np.linspace(0, 1, 11): s0, n0 = bd.on([p]); p1 = s0[0] + n0[0] * .010; pts.append((*p1, w * (1 - t * .85) * q.uniform(.85, 1.15))); d = unit(d + q.normal(0, .28, 3) + (0, 0, -.12)); p = p1 + (d - n0[0] * (d @ n0[0])) * L / 10
            put(k, 'root', swept(pts, 6, (0, 0, 1), 20), root); e = pts[5]; put(k, 'root', swept([(*e[:3], w * .45), (*(np.array(e[:3]) + V(q.uniform(-.06, .06), q.uniform(-.05, .05), -.05)), w * .3), (*(np.array(e[:3]) + V(q.uniform(-.12, .12), q.uniform(-.06, .06), -.10)), w * .06)], 5), root)
    # Cairns on both shoulders, piled by people who hoped that it would stay down.
    for k, sg, pile in ((keys[0], 1, ((.66, -.06, 2.255, .150, .62), (.76, .10, 2.235, .125, .66), (.60, .13, 2.285, .115, .62), (.67, .02, 2.385, .128, .52), (.70, .05, 2.480, .098, .50), (.675, .02, 2.555, .074, .50), (.69, .03, 2.615, .050, .60), (.84, -.07, 2.155, .085, .7), (.70, -.20, 2.190, .085, .7))), (keys[1], -1, ((.62, -.04, 2.265, .135, .62), (.75, -.13, 2.200, .110, .66), (.66, .13, 2.275, .110, .62), (.64, -.02, 2.375, .105, .52), (.655, .02, 2.450, .078, .55), (.82, .08, 2.160, .090, .7), (.68, -.20, 2.190, .075, .7)))):
        for i, (x, y, z, r, f) in enumerate(pile): make(k, f'rock{i}', rock(k.split('__')[1], (sg * x, y, 2.255 + (z - 2.255) * (.80 if z > 2.255 else 1)), r, i + (sg > 0) * 20, f, (g.uniform(-.2, .2), g.uniform(-.2, .2), 1)), st, 620 if r > .1 else 380, dense=.9)
        e = Sculpt(.05); b = k.split('__')[1]
        for x, y, z, r, f in pile: z = 2.255 + (z - 2.255) * (.80 if z > 2.255 else 1); e.ball(b, (sg * x, y, z - r * f * .55), V(1, 1, .62) * r * 1.02, .05)
        gr = e.field(.013); m = abs(gr.g) < .05; P = gr.points()[m]; gr.g[m] += .016 * fbm(P * 12, 4, 5) + .006 * fbm(P * 40, 3, 6); make(k, 'bed', gr, soil, 1500, dense=.8)          # the earth and turf that has gathered between them
        roots(k, (sg * .68, -.02, 2.25), 3 + sg, 5, .55, .017)
        for i, (x, y, z, r) in enumerate(((.60, -.13, 2.265, .055), (.78, .02, 2.275, .050), (.71, -.03, 2.41, .036))): moss(k, (sg * x, y, z), V(0, 0, 1), r, i + 5 * (sg > 0))
    # A ring of standing stones round its brow, two with their lintel still on.
    k = keys[2]; c = V(0, -.36, 2.30); tops = {}
    for i, a in enumerate(np.linspace(-1.95, 1.95, 8)):
        d = V(sin(a), -cos(a), 0); q, n = bd.on([c + d * (.24, .26, 0) + V(0, 0, .03 + .04 * (abs(a) > 1.3))]); hh = (.13, .19, .15, .215, .215, .165, .22, .12)[i]; w = (.040, .038, .044, .036, .038, .046, .037, .042)[i]; up = unit(V(0, 0, 1) + d * (.24 if i in (3, 4) else g.uniform(.12, .42)) + np.cross(d, (0, 0, 1)) * (0 if i in (3, 4) else g.uniform(-.16, .16))); f = unit(d - up * (d @ up)); x = np.cross(f, up); p = q[0] - up * .035 + n[0] * .010; s = Sculpt(.012).box('Head', p + up * hh * .5, (w, .027, hh * .5 + .018), .012, axes=(x, f, up)); s.under(p + up * (hh + .010), up + x * g.uniform(-.6, .6) * (i not in (3, 4)), .012, 2); gr = s.field(.0062); m = abs(gr.g) < .03; P = gr.points()[m]; gr.g[m] += .007 * fbm(P * 13, 4, i) + .002 * fbm(P * 45, 3, i); make(k, f'stone{i}', gr, men, 420); tops[i] = (p + up * hh, f)
    a, b = tops[3][0], tops[4][0]; m = (a + b) / 2 + V(0, 0, .020); x = unit(b - a); f = unit(tops[3][1] + tops[4][1]); s = Sculpt(.01).box('Head', m, (np.linalg.norm(b - a) / 2 + .040, .026, .021), .010, axes=(x, f, np.cross(x, f))); gr = s.field(.0062); z = abs(gr.g) < .03; P = gr.points()[z]; gr.g[z] += .007 * fbm(P * 13, 4, 33) + .002 * fbm(P * 45, 3, 3); make(k, 'lintel', gr, men, 420); moss(k, m + V(.02, 0, .018), V(0, 0, 1), .026, 44)
    r = Sculpt(.01).box('Head', c + V(0, .02, .024), (.40, .36, .036), .010); r.under((0, -.20, 2.3), (0, 1, 0), .015, 2)
    def cut(P, d, e): a = np.arctan2(P[:, 0], -(P[:, 1] - c[1])); u = np.modf(np.abs(a * 5.4))[0] - .5; z = P[:, 2] - c[2] - .024; return -.007 * np.maximum(smooth(abs(abs(u) - .22 + abs(z) * 4), .07, .03) * smooth(abs(z), .026, .020), smooth(abs(abs(z) - .027), .0035, .0015)) + .005 * fbm(P * 14, 4, 3) + .0016 * fbm(P * 48, 3, 4)
    make(k, 'band', plate(bd, r, -.004, .034, .0055, 0, .012, cut, pad=.03), men, 2600)          # one ring of stone, cut with notches, that they all stand in
    # Down its back, an avenue: menhirs leaning either side of the spine, turf between them.
    k = keys[3]
    for i, (x, y, z, L, w, lean) in enumerate(((-.12, .30, 2.36, .46, .080, (-.10, .55, 1)), (.17, .28, 2.34, .38, .072, (.22, .50, 1)), (-.36, .24, 2.20, .33, .066, (-.45, .60, 1)), (.38, .30, 1.80, .30, .066, (.40, .95, .75)), (-.22, .36, 1.86, .36, .074, (-.25, 1.0, .75)), (.14, .40, 1.58, .28, .064, (.15, 1.1, .5)), (-.14, .38, 1.50, .24, .058, (-.1, 1.1, .45)))):
        up = unit(lean); q, n = bd.on([(x, y, z)]); f = unit(np.cross(up, (1, .2 * (-1) ** i, 0))); x_ = np.cross(f, up); p = q[0] - up * .07; s = Sculpt(.03).limb('Chest', [(*p, w * 1.05, w * .62), (*(p + up * L * .35), w * 1.08, w * .60), (*(p + up * L * .75), w * .86, w * .50), (*(p + up * (L + .03)), w * .52, w * .34)], .02, wide=x_); r2 = np.random.default_rng(i); [s.under(p + up * L * r2.uniform(.3, .8) + d * w * r2.uniform(.45, .78), d, .014, 2) for d in (unit(f * r2.choice([-1, 1]) + x_ * r2.uniform(-.8, .8)) for _ in range(5))]; s.under(p + up * (L + .015), unit(up + x_ * r2.uniform(-.6, .6)), .015, 2); gr = s.field(.0092); m = abs(gr.g) < .04; P = gr.points()[m]; gr.g[m] += .012 * fbm(P * 8, 4, i) + .003 * fbm(P * 30, 3, i); make(k, f'menhir{i}', gr, men, 760, dense=.85); (lambda a, b: moss(k, a[0] + b[0] * .004, b[0], .060, 50 + i))(*bd.on([q[0] + V(.05, 0, -.03)]))
    roots(k, (0, .36, 2.05), 8, 6, .75, .020); return out


# ---- The Brute with the wrong thing in it ----------------------------------------------------------------------------------------
def shard(at, d, L, w, seed, sides=6, twist=0.):
    # A crystal: a six-sided bar of uneven faces with a slanted point, and a waist where it comes out of the rock.
    g = np.random.default_rng(seed); d = unit(d); x = unit(np.cross(d, (.2, .3, 1) if abs(d[2]) < .9 else (1, 0, .1))); y = np.cross(d, x); at = np.asarray(at, float); k = g.uniform(.78, 1.18, sides); a = np.arange(sides) * 2 * pi / sides + g.uniform(-.14, .14, sides) + twist; ring = lambda z, s, sl=0.: [at + d * (z + sl * cos(q - 1)) + (x * cos(q) + y * sin(q)) * w * s * m for q, m in zip(a, k)]; tip = at + d * L + x * w * g.uniform(-.3, .3)
    P = [ring(-.10 * L, .80), ring(.06 * L, .92), ring(.46 * L, 1.), ring(.68 * L, .92, .05 * L), ring(.72 * L, .80, .07 * L)]; F = []; v = []
    def quad(p): i = len(v); v.extend(p); F.append((i, i + 1, i + 2)); F.append((i, i + 2, i + 3)) if len(p) == 4 else None
    for r0, r1 in zip(P, P[1:]): [quad([r0[i], r0[(i + 1) % sides], r1[(i + 1) % sides], r1[i]]) for i in range(sides)]
    [quad([P[-1][i], P[-1][(i + 1) % sides], tip]) for i in range(sides)]; [quad([P[0][(i + 1) % sides], P[0][i], at - d * L * .10]) for i in range(sides)]; return np.array(v, np.float32), np.array(F, np.int32)
FAN = (((-.06, .22, 2.40), (-.10, .55, 1), .72, .082), ((.16, .20, 2.38), (.30, .45, 1), .56, .070), ((-.30, .18, 2.32), (-.62, .45, 1), .54, .066), ((.36, .16, 2.28), (.80, .40, 1), .40, .054), ((.04, .36, 2.18), (.05, 1.0, .80), .58, .072), ((-.24, .36, 2.02), (-.45, 1.1, .55), .46, .060), ((.24, .36, 1.94), (.50, 1.1, .50), .42, .056), ((-.05, .40, 1.72), (-.08, 1.2, .30), .36, .052), ((.17, .36, 1.52), (.30, 1.2, .15), .24, .040))
def cursed():
    import brute as R; needs(R, 'J', 'body'); J, bd = R.J, R.body(); keys = ('CursedShards__Chest', 'CursedBrand__Head'); out = {k: [] for k in keys}; g = np.random.default_rng(6); vio = srgb('b46bff')
    put = lambda k, n, m, mat, **q: out[k].append(Piece(n, *m, mat, k.split('__')[1], **q))
    def glass(root, L):   # lit from its root: runes of brighter light inside, dark at the edges
        def f(m):
            P, N = m['P'], m['N']; t = np.clip(np.linalg.norm(P - root, axis=1) / L, 0, 1); n = fbm(P * 9, 4, 3); v = smooth(abs(fbm(P * 11, 3, 5)), .030, .0) * smooth(t, .75, .15); q = np.modf(np.abs(np.sin(np.round(N * 3.1) @ np.array([12.9, 78.2, 37.7]))) * 437.5)[0]; tip = smooth(t, .62, 1.)
            k = np.clip(1 - t * 2.1 + n * .5, 0, 1.2) ** 2 * (.45 + .35 * q) + v * .30; c = mix(srgb('0d0618'), srgb('55309a'), np.clip(.04 + .75 * q + n * .2, 0, 1)); c = mix(c, srgb('b79ae6'), tip * (.15 + .5 * q)); return dict(col=c, rough=np.clip(.09 + .22 * q + .10 * n, .05, .5), H=.0012 * n, glow=mix(vio, srgb('f0dcff'), np.clip(k - .6, 0, 1)) * (k * .9)[:, None])
        return f
    def seam(m): n = fbm(m['P'] * 26, 3, 2); return dict(col=np.tile(srgb('1c0a2a'), (len(n), 1)), rough=.4, glow=mix(vio, srgb('ffe8ff'), np.clip(n, 0, 1)) * np.clip(.9 + n * 1.2, .15, 2)[:, None])
    scab = mats.stone('3a3444', '141018', '7a6e8c', 1.0, 1.)
    # Rune-glass driven through from inside: a fan of blades over the hump, lesser ones down the back, the hide split round each root.
    k = keys[0]; J1 = lambda s: g.uniform(-s, s)
    fan = FAN
    for i, (at, d, L, w) in enumerate(fan):
        q, n = bd.on([at]); q, n = q[0], n[0]; dd = unit(d); mt = glass(q, L); put(k, 'shard', shard(q - dd * .05, dd, L, w, i), mt, dense=.9)
        for j in range(4): a = j * 1.7 + i; t = unit(np.cross(dd, (.3, .2, 1))); o = np.cross(dd, t); s = (t * cos(a) + o * sin(a)); q2, n2 = bd.on([q + s * w * 1.25]); put(k, 'splinter', shard(q2[0] - dd * .02, unit(dd + s * .65), L * g.uniform(.22, .42), w * g.uniform(.24, .40), 10 * i + j, 5), glass(q2[0], L * .4), dense=.9)
        s = Sculpt(.02); [s.ball('Chest', bd.on([q + (np.cross(n, (.1, .3, 1)) * cos(a) + np.cross(n, np.cross(n, (.1, .3, 1))) * sin(a)) * w * 1.35])[0][0], V(1, 1, 1) * w * g.uniform(.30, .48), .012) for a in np.linspace(0, 2 * pi, 8)[:-1]]; gr = s.field(.0095); z = abs(gr.g) < .04; P = gr.points()[z]; gr.g[z] += .012 * fbm(P * 16, 4, i); out[k].append(Piece.of('crust', gr, scab, 420, 'Chest', dense=.8))
        for j in range(3):          # the light running out along the cracks
            a = g.uniform(0, 2 * pi); t = unit(np.cross(n, (.1, .3, 1))); d2 = t * cos(a) + np.cross(n, t) * sin(a); p = q + d2 * w; pts = []
            for u in np.linspace(0, 1, 8): s0, n0 = bd.on([p]); pts.append((*(s0[0] + n0[0] * .0075), .0085 * (1 - u) ** .7 + .001, .006 * (1 - u) + .001)); d2 = unit(d2 + g.normal(0, .55, 3)); p = s0[0] + (d2 - n0[0] * (d2 @ n0[0])) * .032
            put(k, 'seam', swept(pts, 5, n), seam)
    # The brand: an eye within a broken ring, burnt into the brow and still alight; glass grown out of the right temple.
    k = keys[1]; F = lambda x, z: bd.on([(x, -.80, z)]); b0 = V(0, 0, 2.292)
    def burn(line, w): 
        q = []; 
        for x, z in line: p, n = bd.on([(x, -.56 + abs(x) * .5, z + .02)], 12); q.append((*(p[0] + n[0] * .0055), w, w * .6))
        put(k, 'brand', swept(q, 6, (0, 0, 1), max(8, len(q) * 2)), seam, dense=1.4)
    for a0, a1 in ((.5, 2.7), (3.6, 5.9)): burn([(.062 * sin(a), 2.300 + .052 * cos(a)) for a in np.linspace(a0 + .4, a1 + .3, 9)], .0070)
    burn([(-.040, 2.300), (-.020, 2.317), (0, 2.322), (.020, 2.317), (.040, 2.300)], .0058); burn([(-.040, 2.300), (-.020, 2.283), (0, 2.279), (.020, 2.283), (.040, 2.300)], .0058); burn([(0, 2.312), (0, 2.288)], .0080); burn([(0, 2.345), (.002, 2.372), (-.004, 2.398)], .0062); burn([(.085, 2.30), (.118, 2.312), (.150, 2.300)], .0056); burn([(-.085, 2.30), (-.118, 2.312), (-.150, 2.300)], .0056)
    for i, (at, d, L, w) in enumerate((((-.10, -.44, 2.38), (-.18, -.42, 1), .24, .030), ((-.05, -.36, 2.41), (-.02, -.05, 1), .30, .034), ((-.145, -.40, 2.33), (-.75, -.50, .9), .17, .024), ((.03, -.42, 2.40), (.22, -.30, 1), .17, .023), ((.075, -.36, 2.38), (.40, .05, 1), .13, .019))): q, n = bd.on([at]); put(k, 'shard', shard(q[0] - unit(d) * .02, d, L, w, 60 + i), glass(q[0], L))
    s = Sculpt(.02); [s.ball('Head', bd.on([(x, y, 2.42)])[0][0], V(1, 1, .8) * r, .012) for x, y, r in ((-.12, -.42, .026), (-.08, -.49, .020), (-.04, -.42, .026), (.02, -.45, .020), (.06, -.38, .022), (-.02, -.33, .024), (-.10, -.36, .026))]; gr = s.field(.0065); z = abs(gr.g) < .03; P = gr.points()[z]; gr.g[z] += .006 * fbm(P * 30, 4, 3); out[k].append(Piece.of('crust', gr, scab, 420, 'Head')); return out


# name -> base, maker, tint, how much of it, how big the game makes it, texture size, and where to look from (as the base is looked at)
ALL = dict(armored=('scavenger', armored, None, 0, 1, 1024), trickster=('scavenger', trickster, None, 0, .92, 1024), alpha=('hound', alpha, (.5, .42, .4), .45, 1.32, 1024), shadow=('hound', shadow, (.07, .06, .1), .9, 1, 1024), ancient=('brute', ancient, (.42, .47, .36), .5, 1, 2048), cursed=('brute', cursed, (.3, .16, .42), .55, 1, 2048))
NEAR = dict(armored=[((-1.4, -3, 1.3), (0, -.10, 1.02), .62), ((2.4, -2.4, 1.1), (.04, -.03, .84), .62)], trickster=[((-2.4, -2.6, 1.5), (-.02, -.06, 1.07), .66), ((2.2, 3, 1.5), (0, .02, 1.0), .72)], alpha=[((-2.4, -1.8, 1.4), (0, -.52, .82), .62), ((-2.4, 1.6, 1.6), (0, -.02, .72), .80)], shadow=[((-2, -2.2, 1.0), (0, -.62, .77), .45), ((.4, -3, .9), (0, -.62, .77), .40)], ancient=[((-1.6, -4, 3.0), (0, -.25, 2.34), 1.7), ((3.0, 4.4, 3.0), (0, .15, 2.1), 1.9)], cursed=[((-1.8, -3.4, 2.7), (0, -.36, 2.30), 1.2), ((-3.0, 4.4, 3.0), (0, .15, 2.1), 1.9)])


# ---- The hide under it -----------------------------------------------------------------------------------------------------------
# Four of them are not only the creature under a coloured glass: the colours of the body they share are gone over again, place by place.
def _grey(c): return (c @ np.array([.3, .59, .11], np.float32))[:, None]
def _burn(m, to): return np.float32(srgb(to)) * (m['glow'].max(1) * 1.2)[:, None]
def alpha_hide(m):
    # An old dog: dark along the back, the red coming through on the shoulders, grey at the muzzle, bald scars where others have tried it.
    P, c = m['P'], m['col']; n = fbm(P * 11, 4, 3); g = _grey(c); back = smooth(P[:, 2] + n * .06, .56, .76); old = smooth(-P[:, 1] + n * .05, .56, .70); red = smooth(np.hypot(P[:, 1] + .16, P[:, 2] - .66) + n * .08, .34, .08); scar = np.zeros(len(P))
    for a, b in (((.16, -.22, .60), (.15, -.06, .52)), ((.16, -.18, .64), (.15, -.02, .56)), ((-.14, .10, .60), (-.13, .28, .50)), ((-.12, -.30, .66), (-.13, -.16, .50))): a, b = V(*a), V(*b); t = np.clip((P - a) @ (b - a) / ((b - a) @ (b - a)), 0, 1); scar = np.maximum(scar, smooth(np.linalg.norm(P - a - t[:, None] * (b - a), axis=1) + n * .006, .020, .008) * (P[:, 0] * a[0] > 0))
    c = c * mix(np.ones(3), V(.42, .34, .31), back) * .80; c = mix(c, g * V(1.30, .62, .48), red * .6); c = mix(c, g * V(1.15, 1.12, 1.05) + .02, old * .55); c = mix(c, srgb('5e4742') * (.8 + n)[:, None], scar * .75); return dict(col=c, rough=np.clip(m['rough'] - .25 * scar + .05 * back, .1, 1))
def shadow_hide(m):
    # Soot: not one black but three. Dull as a flue on the back, a wet sheen where the skin is bare, ash on what bone shows; and it thins to nothing at the feet.
    P, c = m['P'], m['col']; g = _grey(c); n, w = fbm(P * 9, 4, 5), fbm(P * 30, 3, 6); bone = smooth(g[:, 0], .16, .34); wet = smooth(n, .05, .25) * (1 - bone); low = smooth(P[:, 2], .30, .02); vein = smooth(abs(fbm(P * 13, 3, 8)), .022, .0) * smooth(n, -.1, .2)
    k = np.clip(g * .16, 0, .05) * V(.85, .95, 1.25) + .0035; k = mix(k, g * V(.72, .78, .86), bone * .9 * (1 - low)); k = k * (1 - .6 * low)[:, None] * (1 + w)[:, None]; import hound as H; old = smooth(np.linalg.norm(P * (np.sign(P[:, :1]) * (1, 0, 0) + (0, 1, 1)) - H.EYE, axis=1), .0165, .0135); k = k * (1 - old)[:, None] + .0012 * old[:, None]; return dict(col=k, rough=np.clip(.93 - .26 * wet - .12 * bone + .15 * w, .4, 1), glow=(1 - old)[:, None] * _burn(m, '7fd0ff') + srgb('2f7fc0') * (.05 * vein * (1 - bone))[:, None])
def ancient_hide(m):
    # Weathered: pale and dry where rain runs, moss on everything that faces up, black in the joints.
    P, N, c = m['P'], m['N'], m['col']; g = _grey(c); n, w = fbm(P * 3.2, 4, 5), fbm(P * 17, 4, 6); up = np.clip(N[:, 2] * 1.1 + n * .9 + w * .5, 0, 1) * smooth(P[:, 2], .5, 1.5); run = smooth(fbm(P * (9, 9, 1.1), 3, 7), .02, .22) * (1 - abs(N[:, 2])); lich = smooth(fbm(P * 8, 4, 9), .17, .25); stone = smooth(np.abs(c - g).max(1) / np.maximum(g[:, 0], .01), .30, .16)          # leather, horn and rust keep their own
    k = g * V(1.02, 1.0, .86); k = mix(k, k * 1.45, run * .55); k = mix(k, srgb('9aa07c') * (.7 + w)[:, None], lich * .55); k = mix(k, srgb('3f4c1d') * (.75 + 1.2 * w)[:, None], smooth(up, .45, .8) * .85); return dict(col=mix(c * .85, k, stone), rough=np.clip(m['rough'] + .12 * stone, 0, 1))
def cursed_hide(m):
    # Stained outward from every root of the glass, and nowhere else: the rest of it is the grey thing it was, gone ashen.
    P, N, c = m['P'], m['N'], m['col']; n, w = fbm(P * 4, 4, 5), fbm(P * 17, 3, 6); R = np.array([a for a, *_ in FAN] + [(-.08, -.42, 2.38)]); L = np.array([l for _, _, l, _ in FAN] + [.30]); d = np.min([np.linalg.norm(P - r, axis=1) / l for r, l in zip(R, L)], 0); k = smooth(d + n * .7, 1.35, .45); v = smooth(abs(fbm(P * 5.5, 3, 8)), .026, .004) * smooth(d + n * .5, 1.7, .7)
    c = mix(c * V(.80, .78, .82), c * V(.34, .20, .56), k * .9); c = mix(c, srgb('12061e'), v * .8); return dict(col=c, rough=np.clip(m['rough'] - .22 * k + .1 * w, .15, 1), glow=_burn(m, 'c58bff') + srgb('9a4dff') * (.55 * v * np.clip(1.5 - d, 0, 1) * np.clip(.5 + w * 1.5, 0, 1.2))[:, None])
HIDES = dict(alpha=alpha_hide, shadow=shadow_hide, ancient=ancient_hide, cursed=cursed_hide)
