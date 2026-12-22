# What was in the stone. The Vigil Saints were never carved to be prayed to: each is a cage, cast shut on something that would not be killed. It has stood in there
# ever since: starved, drowned, longer in the arm than anybody should be, irons still on it, nailed through in four places, half of its gaoler's face grown to
# its own, and the gold that sealed the stone run hot into every place where it has torn itself open. The halo went in at the back of the skull when it broke out.
#   python3 build.py [scale] [views] | export <folder>
import sys, os, importlib.util
OWN = os.path.dirname(os.path.abspath(__file__)); sys.path[:0] = [os.path.join(OWN, '..'), OWN, os.path.join(OWN, '..', 'saint')]
from broken import *
from flesh_of_it import *
import cloth_of_it, hair_of_it, pickle
import figure as SF, head as SH
from maker import _named, by
E_ = 'expression/units/caucasian/'
SHAPE = {'head/head-fat-decr': 1.3, 'head/head-age-incr': .7, 'head/head-scale-vert-incr': .5, 'head/head-invertedtriangular': .4, 'forehead/forehead-temple-decr': 1.2, 'eyebrows/eyebrows-trans-forward': .5, 'cheek/l-cheek-volume-decr': 1.9, 'cheek/l-cheek-inner-decr': 1.5, 'cheek/l-cheek-bones-incr': 1.3,
         'eyes/l-eye-push1-in': 1.3, 'eyes/l-eye-push2-in': 1.3, 'eyes/l-eye-bag-incr': 1., 'eyes/l-eye-scale-incr': .8, 'nose/nose-scale-vert-decr': .5, 'nose/nose-volume-decr': 1.2, 'nose/nose-scale-depth-decr': .8, 'nose/nose-nostrils-width-incr': .5,
         'mouth/mouth-scale-horiz-incr': .9, 'mouth/mouth-lowerlip-volume-decr': 1., 'mouth/mouth-upperlip-volume-decr': 1., 'chin/chin-height-incr': .7, 'chin/chin-width-decr': .6, E_ + 'mouth-open': 1.05, E_ + 'eyebrows-left-inner-up': .8, E_ + 'eye-left-opened-up': .7,
         'neck/neck-scale-vert-incr': .55, 'neck/neck-scale-horiz-decr': 1., 'neck/neck-scale-depth-decr': .8, 'torso/torso-scale-vert-incr': .5, 'torso/measure-waist-circ-decr': 1.3, 'torso/torso-muscle-pectoral-decr': 1., 'torso/torso-muscle-dorsi-decr': .8, 'torso/torso-scale-depth-decr': .5, 'stomach/stomach-pregnant-decr': 1., 'stomach/stomach-tone-incr': .3,
         'legs/l-upperleg-fat-decr': .85, 'legs/l-upperleg-muscle-decr': .8, 'legs/l-upperleg-scale-horiz-decr': .35, 'legs/l-upperleg-scale-depth-decr': .35, 'legs/l-lowerleg-fat-decr': 1., 'legs/l-lowerleg-muscle-decr': 1.1, 'legs/l-lowerleg-scale-depth-decr': .35, 'legs/l-lowerleg-scale-horiz-decr': .2, 'legs/measure-knee-circ-incr': .25, 'legs/lowerlegs-height-incr': .7, 'hip/hip-scale-depth-decr': .7, 'hip/hip-scale-horiz-decr': .6, 'buttocks/buttocks-volume-decr': 1.2, 'feet/l-foot-scale-incr': .6, 'feet/l-foot-scale-depth-incr': .5,
         'arms/l-upperarm-scale-horiz-incr': 1.15, 'arms/l-lowerarm-scale-horiz-incr': 2.0, 'arms/l-upperarm-scale-vert-decr': .7, 'arms/l-upperarm-scale-depth-decr': .7, 'arms/l-lowerarm-scale-vert-decr': .6, 'arms/l-lowerarm-scale-depth-decr': .5, 'arms/l-upperarm-muscle-decr': 1., 'arms/l-upperarm-fat-decr': 1., 'arms/l-lowerarm-muscle-decr': .7, 'arms/l-lowerarm-fat-decr': 1., 'arms/l-upperarm-shoulder-muscle-decr': .8,
         'hands/l-hand-fingers-length-incr': 2.2, 'hands/l-hand-fingers-diameter-decr': .9, 'hands/l-hand-scale-incr': .9, 'hands/l-hand-fingers-distance-incr': .6}
SCALE = 1.20
FINE = int(os.environ.get('FINE', 3))      # how often the body is made finer to be cut and painted
JAW = 20.      # how far down the jaw hangs as it was found, against the statue's shut one
GUARDS = [.080, .080, .055, .055, .105, .100, .125, .070, .060, .098]
seam_of = lambda P: SH.net(P)      # metres to the nearest of the lines the statue was mended along: it is torn where the cage was


# ---- What it is made of -----------------------------------------------------------------------------------------------------------------------------------------
def ember(t):
    # One eye, and it is a coal: a slit burnt into it, the iris in threads.
    r = np.clip(1 - t['y'] / t['h'], 0, 1); a = np.arctan2(t['N'][:, 2], t['N'][:, 0]); th = fbm(np.stack([np.cos(a) * 3, np.sin(a) * 3, r * 2], 1).astype(np.float32), 6., 4, .6); x = r * np.cos(a); y = r * np.sin(a); slit = smooth(abs(x) + .10 * y * y, .040, .075); h = np.clip(1.2 * smooth(r, .46, .16) + .55 * smooth(r, .66, .34) * (.6 + 1.3 * th), 0, 1.2) * slit; return dict(col=ramp(r, (0., 'ffd890'), (.42, '2a0e04'), (1., '0a0706')), rough=np.full(len(r), .10), glow=np.stack([h, h ** 2 * .34, h ** 4 * .07], 1) * 7.)
def tooth(t): a, b = fbm(t['P'].astype(np.float32), 60., 5), fbm(t['P'].astype(np.float32) + 3, 300., 3); y = t['y'] / t['h']; return dict(col=mix(ramp(np.clip(.45 + .6 * a + .2 * b, 0, 1), (0., '3a2a18'), (.5, '94805a'), (1., 'd2c398')), srgb('1a0e0a')[None], smooth(y, .42, .18) * .8), rough=.30 + .1 * a, H=.0004 * a)
def tongue(t): a = fbm(t['P'].astype(np.float32), 90., 5, .6); return dict(col=ramp(np.clip(.5 + .7 * a, 0, 1), (0., '0c0608'), (1., '2e1518')), rough=.22 + .1 * a, H=.0012 * a)
def nail(t): y = t['y'] / t['h']; a, b = fbm(t['q'] * np.array((3., .4, 1), np.float32), 60., 5, .6), fbm(t['q'], 20., 4); return dict(col=ramp(np.clip(y + .15 * b, 0, 1), (0., '0a090b'), (.55, '2a2422'), (1., '8d806a')) * (1 + .25 * a)[:, None], rough=.28 + .12 * a, H=.0004 * a)
def wrought(cut=None, blood=0.):
    # Iron somebody beat out by hand, and four hundred years of salt: flat blows, pits, scale coming off in leaves, and rust run down from it.
    def go(t):
        P = (t['P'] / SCALE).astype(np.float32); q = t['q'].astype(np.float32); a, b, c = fbm(P + 5, 26., 5, .58), fbm(P + 9, 95., 4, .6), fbm(P + 13, 330., 3, .6); f1, f2 = cells(q, 90., .9); blow = smooth(f1, .0, .8) * .0009; pit = smooth(cells(P, 210., 1.)[0], .30, .10) * smooth(b + .5 * a, -.15, .2); rust = smooth(a + .35 * b, -.12, .22); H = (cut(t) if cut else 0) - blow - .0009 * pit + .0005 * b * rust + .0002 * c
        col = mix(ramp(np.clip(.5 + .5 * b, 0, 1), (0., '121214'), (1., '34363a')), ramp(np.clip(.5 + .6 * b + .25 * c, 0, 1), (0., '1f0e08'), (.5, '4a2413'), (1., '8a4c26')), rust * .86); col = mix(col, srgb('0a0605')[None], pit * .7); return dict(col=col, rough=np.clip(.42 + .34 * rust + .12 * b + .1 * pit, .2, .95), metal=.96 - .84 * rust, H=H)
    return go


# ---- How the pieces are made --------------------------------------------------------------------------------------------------------------------------------------
def size_(m): return tuple(m.t.max(0) + 1e-4)
def wound(V_, a, b, turns, u0, u1, width, ang0=0., pad=.0035, n=None, slack=.0):
    # A strip of cloth wound round whatever of him lies between a and b: a sheet of places, along by across.
    a, b = np.asarray(a, float), np.asarray(b, float); L = np.linalg.norm(b - a); d = (b - a) / L; X = unit(np.cross(d, (0, 1., .1))); Y = np.cross(d, X); q = V_ - a; u = q @ d / L; r = q - np.outer(u * L, d); R = np.linalg.norm(r, axis=1); k = (u > min(u0, u1) - .25) & (u < max(u0, u1) + .25) & (R < .23); u, r, R = u[k], r[k], R[k]; an = np.arctan2(r @ Y, r @ X); s = .10; T = cKDTree(np.concatenate([np.stack([u * L, (an + o) * s], 1) for o in (-2 * pi, 0, 2 * pi)])); RR = np.tile(R, 3); n = n or int(abs(turns) * 26) + 2; P = np.zeros((n, 5, 3))
    for i in range(n):
        q = i / (n - 1); A = ang0 + turns * 2 * pi * q; c = u0 + (u1 - u0) * q + .02 * sin(q * 19 + ang0)
        for j, o in enumerate(np.linspace(-.5, .5, 5)): uu = c + o * width / L * (1 + .18 * sin(q * 31 + ang0 * 3)); aw = (A + pi) % (2 * pi) - pi; dd, ii = T.query([uu * L, aw * s], k=7); rad = float(np.max(RR[ii])) + pad + .002 * sin(q * 40 + j * 2) + slack * sin(pi * q); P[i, j] = a + d * uu * L + (X * cos(A) + Y * sin(A)) * rad
    return P
_cast = None
_sb = None
def saint_build():
    global _sb
    if _sb is None: q = importlib.util.spec_from_file_location('saint_shape', os.path.join(OWN, '..', 'saint', 'build.py')); _sb = importlib.util.module_from_spec(q); q.loader.exec_module(_sb)
    return _sb
def cage():
    # The statue as it would be if he had stood as this one does when it is measured: robe, sleeves and mantle let fall on him, for pieces of it to be taken from.
    global _cast
    if _cast is None:
        st = SF.model(); B = st.bones(); G = SF.wardrobe(st, B); f = '/tmp/saint_cast.pkl'; src = max(os.path.getmtime(SF.__file__), os.path.getmtime(os.path.join(OWN, '..', 'drape.py')))
        if os.path.exists(f) and os.path.getmtime(f) > src: o = {n: Mesh(*q) for n, q in pickle.load(open(f, 'rb')).items()}
        else:
            class Still: R = {k: np.eye(3) for k in B}; p = {k: np.asarray(B[k][0], float) for k in B}; carry = SF.Posed_.carry
            s = Still(); s.B = B; o = SF.carve(st, B, G, s, floor=-1.); pickle.dump({n: (m.v, m.f, m.t, m.ft) for n, m in o.items()}, open(f, 'wb'))
        _cast = st, B, G, o
    return _cast


def immured():
    man = Man(SHAPE, 1.75, free=(2, 3, 4, 5), old=.72, muscle=.0, weight=.0, races=dict(caucasian=.45, african=.30, asian=.25), ideal=.3, tall=.6); B = man.bones(); eyes = [man.j('l-eye'), man.j('r-eye')]; hd = B['Head'][0]; sh = B['UpperArmL'][0]; tee = [man.v[np.unique(man.h.f[man.h.part(g)])] for g in ('helper-upper-teeth', 'helper-lower-teeth')]; mouth = np.array((0, min(q[:, 1].min() for q in tee) - .004, (tee[0][:, 2].mean() + tee[1][:, 2].mean()) / 2)); F, R, W = [], [], []; root = np.array((0, hd[1] + .015, hd[2] + .080))
    J = places(man); J['eye'] = man.j('l-eye')
    body = man.piece('body', lambda c: np.ones(len(c), bool), skin_of_it(seam_of, SCALE), rounds=0, fine=FINE, dense=1., jaw=True, inside=True, carve=lambda v, n: trunk(v, n) + sinews(v, n, J), carry=dict(limb=limbs(man)), J=J, eyes=[e.astype(np.float32) for e in eyes], gob=mouth.astype(np.float32), root=root.astype(np.float32)); F.append(body); V_ = body.m.v; tree = cKDTree(V_); fine = body.more['cloth']
    def as_him(p, BB, ix, W=[None]):
        # Shares of the nearest of his own skin.
        if W[0] is None: W[0] = body.bone(V_, BB, ix)
        return W[0][tree.query(p)[1]]
    # The one eye that is left, far back; teeth; a tongue.
    e = eyes[1] + (0, .004, 0); r = .0118; m, s = turned([(.0005, r), (r * .32, r * .95), (r * .62, r * .78), (r * .88, r * .46), (r, 0), (r * .8, -r * .6)][::-1], 16, e, np.array((-.04, -1, -.05)), (1, 0, 0)); R.append(Part('eye', m, s, ember, 'Head', dense=3.))
    f = man.h.part('helper-tongue'); q, i = np.unique(man.h.f[f], return_inverse=True); k, o = np.unique(man.h.ft[f], return_inverse=True); v = man.v[q]; t = man.h.t[k].astype(float); t = (t - t.min(0)); t = t / max(t.max(), 1e-6) * np.ptp(v, 0).max() * 1.3; m = Mesh(v, i.reshape(-1, 4), t, o.reshape(-1, 4)); R.append(Part('tongue', m, size_(m), tongue, 'Jaw', dense=1.)); one = None; r9 = np.random.default_rng(3)
    for up, q, bone in ((1, tee[0], 'Head'), (-1, tee[1], 'Jaw')):
        # Long in the gum and gone at the root, each by itself.
        yf, zc, w = q[:, 1].min(), q[:, 2].mean(), abs(q[:, 0]).max() - .002
        for i in range(14):
            if (up, i) in ((1, 4), (-1, 9), (-1, 2)): continue
            u = (i - 6.5) / 6.5; x = w * np.sin(u * 1.30) / np.sin(1.30); y = yf + .002 + .040 * abs(u) ** 2.3; l = (.0165 if up > 0 else .0140) * (1.25 if abs(abs(i - 6.5) - 2.5) < .1 else 1) * r9.uniform(.72, 1.12) * (1 - .30 * abs(u)); c = np.array((x, y, zc + up * .004)); d = np.array((r9.uniform(-.12, .12), r9.uniform(-.18, .06), -up)); r = .0030 * (1.25 if abs(u) < .2 and up > 0 else 1); m, sz = tube([c - d * l * .35, c + d * l * .10, c + d * l * .55, c + d * l * .92, c + d * l], [r * .9, r * 1.05, r * .92, r * .50, .0003], 6, up=(1, 0, 0), squash=.72); R.append(Part(f'tooth{up}_{i}', m, sz, tooth, bone, same=one, dense=1.5)); one = one or f'tooth{up}_{i}'
    # Nails grown on past the ends of the fingers, and split from the stone.
    one = None
    for S in 'LR':
        n = S.lower()
        for q in range(1, 6): p3, p4 = man.j(f'{n}-finger-{q}-3'), man.j(f'{n}-finger-{q}-4'); d = unit(p4 - p3); dn = np.array((0, 0, -1.)); l = .030 if q == 1 else .046; r = .0052; b = (f'Thumb{S}3' if q == 1 else f'{FINGERS[q]}{S}3'); m, s = tube(curve([p4 - d * .012, p4 + d * l * .4, p4 + d * l * .8 + dn * l * .12, p4 + d * l + dn * l * .30], 7), [r * .9, r, r * .86, r * .66, r * .44, r * .22, .0004], 7); R.append(Part(f'nail{S}{q}', m, s, nail, b, same=one, dense=1.)); one = one or f'nail{S}{q}'
    # ---- The stone that is left on it, taken from the statue itself -------------------------------------------------------------------------------------------------
    st, SB, SG, so = cage(); marble, flat_ = SH.marble(fold=.6), SH.marble(); shd = SB['Head'][0]; off = hd - shd; lo = SB['Neck'][0][2]; SH.net(np.zeros((1, 3), np.float32)); pts = np.asarray(SH._net.data)
    def stone(name, m, s, thick, bone, put=None, mat=None, dense=1., hot=.0, ns=None, back=True, **k):
        c = cut(m, s, thick, n=ns, **k)
        if c is None: print('nothing of', name); return None
        m, sz, h0, ed = c; t0 = m.t0; m = m if back else faced(m); v = m.v if put is None else put(m.v); m = Mesh(v, m.f, m.t, m.ft); ed = ed if put is None else put(ed); R.append(Part(name, m, sz, raw(mat(t0) if callable(mat) and getattr(mat, 'placed', 0) else mat or marble, h0 * SCALE, ed, SCALE, hot=hot), bone, dense=dense, carry=dict(hollow=folds(m.v, m.f)))); return m
    # The face: its left half, from the hair to under the cheekbone; and what is on the jaw, which comes away from the rest along the mouth whenever it opens.
    Jf = dict(eye=st.j('l-eye'), lips=mouth - off, neck=SB['Neck'][0]); face = st.piece('mask', lambda c: (c[:, 2] > lo + .030) & (c[:, 1] < shd[1] + .055) & (abs(c[:, 0]) < .080) & ~((c[:, 2] > shd[2] + .150) & (c[:, 1] > -.09)), None, fine=1, jaw=False, carve=SH.carved_face('Calm', Jf), maw=st.mouth()).more['cloth']; V0 = face.v; n0 = (V0 - (0, shd[1] + .015, shd[2] + .055)) * (1, 1, .35); n0 /= np.linalg.norm(n0, axis=1, keepdims=True); x, z = V0[:, 0], V0[:, 2]; wob = .0035 * fbm(V0.astype(np.float32), 60., 4, .6); crack = seam(x, z, [(.004, 1.500), (.010, 1.545), (-.004, 1.566), (.004, 1.583), (.016, 1.600), (.005, 1.622), (-.009, 1.634), (.010, 1.652), (.003, 1.672), (.026, 1.690), (.012, 1.708), (.030, 1.735), (.022, 1.77)]) + wob; split = z - np.interp(x, [-.02, .004, .024, .040, .052, .070, .09], [1.584, 1.583, 1.5815, 1.572, 1.580, 1.560, 1.556]) + wob * .5
    over = lambda v: turned_about(v * (1.025, 1, 1) + off + (0, -.004, 0), hd, (1, 0, 0), 0); drop = turned_about; jw = B['Jaw'][0]
    stone('mask', Mesh(V0 + n0 * .006, face.f, face.t, face.ft), np.maximum(-crack, -split), .0085, 'Head', over, dense=2., one=True, hot=1.1, ns=n0, mat=flat_, back=False)
    stone('maskjaw', Mesh(V0 + n0 * .006, face.f, face.t, face.ft), np.maximum(np.maximum(-crack + .002, split + .0015), 1.532 - z + .10 * np.maximum(0, x - .045)), .0085, 'Jaw', lambda v: turned_about(over(v), jw, (1, 0, 0), JAW) + (0, .002, 0), dense=2., one=True, hot=1.1, ns=n0, mat=flat_, back=False)
    e = st.j('l-eye') + off + (.0010, -.0045, 0); r = .0138; m, sz = turned([(.0005, r), (r * .32, r * .95), (r * .62, r * .78), (r * .88, r * .46), (r, 0), (r * .8, -r * .6)][::-1], 16, e, np.array((.06, -1, 0)), (1, 0, 0)); R.append(Part('blind', m, sz, SH.eyeball('Calm'), 'Head', dense=1.5))
    # Its hair on that side, lock for lock, and the cap they lie on.
    hair = {p.name: p for p in SH.locks(st, SB)}; c0 = finer(hair.pop('cap').m, 1); c = c0.v; w_ = .004 * fbm(c.astype(np.float32), 40., 4, .6); edge_ = seam(c[:, 0], c[:, 2], [(.045, 1.50), (.034, 1.56), (.044, 1.62), (.024, 1.68), (.034, 1.735), (.016, 1.80)]) + w_ - .30 * np.clip(c[:, 1] - .02, 0, 1); on_head = lambda v: v * (1.02, 1, 1) + off + (.002, -.001, .004); stone('cap', c0, np.maximum(-edge_, 1.575 - c[:, 2]), .010, 'Head', on_head, one=True, hot=.6, dense=1.2, back=False)
    for n, p in hair.items():
        q = p.m.v; mid = q[len(q) // 2]
        if q[:, 0].mean() < .020 or seam(np.array([q[:, 0].mean()]), np.array([q[:, 2].mean()]), [(.045, 1.50), (.034, 1.56), (.044, 1.62), (.024, 1.68), (.034, 1.735), (.016, 1.80)])[0] - .30 * max(0, q[:, 1].mean() - .02) < .004: continue
        R.append(Part('st' + n, Mesh(on_head(q), p.m.f, p.m.t, p.m.ft), p.size, p.mat, 'Head', dense=1.1, seed=p.seed))
    # On its shoulder, a plate of the mantle; on the right arm a cuff of the sleeve, like a manacle; and down its back what would not come off, on edge.
    def sheet_(g, k=0):
        m = SG[g].m if False else so[g]; u, i = np.unique(m.f, return_inverse=True); q, j = np.unique(m.ft, return_inverse=True); m = Mesh(m.v[u], i.reshape(-1, 4), m.t[q], j.reshape(-1, 4)); m = finer(m, k); return m
    ds = sh - SB['UpperArmL'][0]; mantle = sheet_('mantle'); mc = mantle.v; gm = SG['mantle']; Wm = gm.size[0]
    def edged(t0):
        # The mantle's own border runs on over the plate: how far along its front edge, and in from it, on the bit of cloth this is.
        x0, y0 = t0; far = 9.; e = lambda t: [(t['y'] + y0 * SCALE, t['x'] + x0 * SCALE), (t['y'] + y0 * SCALE, Wm * SCALE - t['x'] - x0 * SCALE)]; hemmed = saint_build().hemmed; c_, g_ = hemmed(e); return SH.marble(cut=c_, gild=g_, fold=.6)
    def cuffed(t0): h_ = SG['sleeveR'].size[1]; c_, g_ = saint_build().hemmed(lambda t: [(t['x'] + t0[0] * SCALE, (h_ - t0[1]) * SCALE - t['y'])]); return SH.marble(cut=c_, gild=g_, fold=.6)
    edged.placed = cuffed.placed = 1; near_to = lambda at, r, e=(1, 1, 1): np.flatnonzero(np.linalg.norm((pts - np.asarray(at)) * e, axis=1) < r)
    sz_ = SB['UpperArmL'][0][2]; an = np.arctan2(mc[:, 1] - .01, mc[:, 0] - .20); low_ = sz_ + np.interp(an, [-3.2, -1.6, -1.1, -.7, -.2, .3, .7, 1.2, 1.6, 3.2], [.030, -.020, -.060, -.032, -.052, -.020, -.060, -.075, -.050, .0]) + .010 * fbm(mc.astype(np.float32), 25., 4, .6); stone('pauldron', mantle, np.maximum(among(mc, pts, near_to((.235, .02, sz_ + .01), .170)), low_ - mc[:, 2]), .017, by(lambda p: {'ShoulderL': .62, 'UpperArmL': .38}), lambda v: v + ds + (-.040, -.006, .008), one=True, hot=.5, mat=edged, dense=1.1)
    m = sheet_('sleeveR', 1); c = m.v; el0, wr0 = SB['ForearmR'][0], SB['ForearmR'][1]; el, wr = B['ForearmR'][0], B['ForearmR'][1]; dl = unit(wr0 - el0); u = (c - el0) @ dl / np.linalg.norm(wr0 - el0); d2 = unit(wr - el); ax = np.cross(dl, d2); ang = degrees(asin(min(1, np.linalg.norm(ax)))); ax = ax if np.linalg.norm(ax) > 1e-4 else (0, 0, 1); at0, at1 = el0 + (wr0 - el0) * .98, el + (wr - el) * .60; shrink = lambda v: (lambda q: at1 + d2 * (q @ d2)[:, None] + (q - np.outer(q @ d2, d2)) * .54)(turned_about(v - at0, np.zeros(3), ax, ang)); stone('cuff', m, np.maximum(among(c, pts, np.flatnonzero(np.linalg.norm((pts - at0 - (0, 0, -.05)) * (1, 1, .8), axis=1) < .165)), .10 * (abs(u - 1.05) - .60)), .011, 'ForearmR', shrink, one=True, hot=.6, dense=.9, mat=cuffed)
    back = np.array([V_[(abs(V_[:, 0]) < .02) & (abs(V_[:, 2] - z) < .02) & (V_[:, 1] > -.02)].max(0)[1] for z in np.linspace(1.0, 1.50, 11)]); tp = cKDTree(pts); pool = [i for i in range(len(pts)) if .10 < pts[i][1] < .34 and abs(pts[i][0]) < .26 and .30 < pts[i][2] < 1.38]; rng2 = np.random.default_rng(8); rng2.shuffle(pool); i = 0; SHARDS = ((-.045, 1.440, .150, 58, 24), (.052, 1.425, .125, 64, -30), (-.120, 1.400, .135, 46, 44), (.004, 1.375, .175, 52, 8), (-.075, 1.335, .150, 40, 30), (.060, 1.310, .125, 42, -34), (-.010, 1.275, .150, 34, -6), (-.055, 1.215, .115, 26, 26), (.030, 1.170, .110, 22, -18), (-.012, 1.105, .090, 14, 10))
    for x, z, l, up_, yaw in SHARDS:
        g = None
        while pool:
            k = pool.pop(); two = tp.query(pts[k], 3)[1][:2 + (i % 3 == 0)]; g = cut(mantle, among(mc, pts, two), .015, one=True)
            if g and .06 < g[1][0] < .30 and .08 < np.ptp(g[0].v, 0).max() < .30: break
        m, sz, h0, ed = g; c0 = m.v.mean(0); _, sv, A = np.linalg.svd(m.v - c0, full_matrices=False); A = A * np.array((1, 1, np.sign(np.linalg.det(A))))[:, None]; o = np.array((.55 * x / .1 * .3, cos(radians(up_)), sin(radians(up_)))); o /= np.linalg.norm(o); b_ = np.array((cos(radians(yaw)), sin(radians(yaw)) * .4, -.12)); b_ = unit(b_ - o * (b_ @ o)); G = np.stack([o, b_, np.cross(o, b_)]); q = (m.v - c0) @ A.T; e_ = (ed - c0) @ A.T; k_ = l / np.ptp(q[:, 0]); wd = min(1., .075 / (np.ptp(q[:, 1]) * k_)); f_ = np.array((k_, k_ * wd, 1.)); taper = lambda u: np.clip(1.05 - .75 * (u - q[:, 0].min()) / np.ptp(q[:, 0]), .2, 1.2)[:, None]; T_ = lambda p: (p * np.concatenate([np.ones((len(p), 1)), taper(p[:, 0]), np.ones((len(p), 1))], 1) * f_ - (q[:, 0].min() * k_ + .022, 0, 0)) @ G + (x, float(np.interp(z, np.linspace(1.0, 1.50, 11), back)) - 1.2 * abs(x) ** 1.6, z)
        R.append(Part(f'spine{i}', Mesh(T_(q), m.f, m.t, m.ft), sz, raw(marble, h0 * SCALE, T_(e_), SCALE, hot=.5), 'Chest' if z > 1.30 else 'Spine2' if z > 1.17 else 'Spine', dense=.9)); i += 1
    # The halo, two thirds of it, bent, driven in at the back of the head.
    H = {p.name: p for p in SH.halo(SB)}; hc0 = np.array((0, shd[1] + .098, shd[2] + .080)); hc = np.array((.012, hd[1] + .088, hd[2] + .135)); B['Halo'] = (hc, hc + (0, 0, .172), 'Head'); tilt = lambda q: turned_about(turned_about(np.atleast_2d(q), hc, (0, 1, 0), -17), hc, (1, 0, 0), 24)
    def bent(v):
        q = v - hc0; a = np.arctan2(q[:, 2], q[:, 0]); u = (np.degrees(a) + 40) % 360 / 208; r_ = np.hypot(q[:, 0], q[:, 2]); q = q + np.stack([0 * u, .05 * smooth(u, .70, 1.) * (r_ > .10) + .012 * np.sin(2.3 * a) * r_ / .17, -.030 * smooth(u, .80, 1.)], 1); return tilt(q + hc)
    ang = lambda v: (np.degrees(np.arctan2(v[..., 2] - hc0[2], v[..., 0] - hc0[0])) + 40) % 360; one = {}
    for n, p in H.items():
        m = p.m
        if n in ('halo', 'halo2'):
            a0 = 0 if n == 'halo' else 26; a1 = 208 if n == 'halo' else 172; a = ang(m.v[m.f].mean(1)); k = (a > a0) & (a < a1); f = m.f[k]; v = m.v.copy(); u = np.unique(f); av = ang(v[u]); e = np.unique(np.round(av, 1)); r_ = v[u] - hc0
            for lim in (av < av.min() + 1.5, av > av.max() - 1.5): j = u[lim]; cc = v[j].mean(0); v[j] = cc + (v[j] - cc) * .12      # the broken ends: drawn out thin
            m = Mesh(v, f, m.t, m.ft[k]); u, i = np.unique(m.f, return_inverse=True); q, j = np.unique(m.ft, return_inverse=True); m = Mesh(m.v[u], i.reshape(-1, 4), m.t[q], j.reshape(-1, 4)); R.append(Part(n, Mesh(bent(m.v), m.f, m.t, m.ft), p.size, p.mat, 'Halo', dense=1.4))
        elif n.startswith('ray'):
            a = ang(m.v[:4].mean(0)); fl = int(n[3:]) % 2
            if a > 204 or n in ('ray3', 'ray8'): continue
            rr = np.random.default_rng(int(n[3:]) + 7); q = bent(m.v); b = rr.normal(0, .016, 3) * (2.2 if n in ('ray6', 'ray21') else 1); s_ = np.clip((np.linalg.norm(m.v - hc0, axis=1) - .17) / .09, 0, 1)[:, None]; R.append(Part(n, Mesh(q + s_ ** 1.5 * b, m.f, m.t, m.ft), p.size, p.mat, 'Halo', same=one.get(fl), dense=.9)); one.setdefault(fl, n)
    m, s = tube(tilt([hc + (-.105, 0, .02), hc + (-.03, -.012, .004), hc + (.02, -.045, -.020)]), [.005, .006, .008], 8); R.append(Part('stem', m, s, wrought(), 'Head', dense=.8))
    # ---- What it was held with ----------------------------------------------------------------------------------------------------------------------------------------
    # Irons on both wrists, riveted on hot, and what is left of their chains; and four long nails that went through the stone, and through it, and into the stone again.
    for S, n0 in (('L', 8), ('R', 5)):
        a, b = B['Forearm' + S][0], B['Forearm' + S][1]; d = unit(b - a); at = a + (b - a) * (.90 if S == 'L' else .955); q = V_ - at; u = q @ d; k = (abs(u) < .022) & (np.linalg.norm(q, axis=1) < .09); X = unit(np.cross(d, (0, 1., .1))); Y = np.cross(d, X); rr = q[k] - np.outer(u[k], d); cx = rr.mean(0); rad = np.percentile(np.linalg.norm(rr - cx, axis=1), 97) + .0055; at = at + cx; prof = [(rad, -.0205), (rad + .0062, -.0215), (rad + .0078, -.0165), (rad + .0062, -.0120), (rad + .0062, .0120), (rad + .0078, .0165), (rad + .0062, .0215), (rad, .0205), (rad - .0012, 0), (rad, -.0205)]; m, sz = turned(prof, 30, at, d, X); m.v[:] = at + ((m.v - at) @ np.stack([X, Y, d]).T * (1.10, .94, 1)) @ np.stack([X, Y, d]); R.append(Part('iron' + S, m, sz, wrought(lambda t: .0009 * np.exp(-((np.mod(t['x'] / t['w'] * 3, 1) - .5) / .02) ** 2)), 'Forearm' + S, dense=1.2))
        dn = unit(np.array((0, 0, -1.)) - d * (np.array((0, 0, -1.)) @ d)); sd = np.cross(d, dn)
        for g, c_ in ((1, dn), (-1, -dn)): m, sz = turned([(.0088, 0), (.0090, .0050), (.0066, .0085), (.0005, .0098)], 9, at + c_ * (rad + .0045) + sd * .0, c_, d); R.append(Part(f'rivet{S}{g}', m, sz, wrought(), 'Forearm' + S, same=None if (S, g) == ('L', 1) else 'rivetL1', dense=1.))
        # A staple, and links from it.
        hk = at + dn * (rad + .0085); t = np.linspace(0, 2 * pi, 17)[:-1]; m, sz = tube(hk + dn * .008 + (np.cos(t) * .0135)[:, None] * dn + (np.sin(t) * .0115)[:, None] * d, .0032, 7, closed=True, up=tuple(sd)); R.append(Part('ring' + S, m, sz, wrought(), 'Forearm' + S, same=None if S == 'L' else 'ringL', dense=1.)); p0 = hk + dn * .018; L = .0255; q = [p0 + np.array((0, 0, -1.)) * L * i * 1. for i in range(n0 + 1)]; nb = 4 if S == 'L' else 3; line(B, f'Chain{S}', [q[int(round(i * n0 / nb))] for i in range(nb + 1)], 'ForeTwist' + S)
        for i in range(n0):
            c = (q[i] + q[i + 1]) / 2; X2 = d if i % 2 else sd; T_ = np.array((0, 0, -1.)); X2 = unit(X2 - T_ * (X2 @ T_)); broken_ = i == n0 - 1; t = np.linspace(.5, 2 * pi - .9, 13) if broken_ else np.linspace(0, 2 * pi, 15)[:-1]; pth = c + T_ * (np.cos(t + pi) * L * .70 * (1.0 if not broken_ else 1.1))[:, None] + X2 * (np.sin(t) * .0098)[:, None]; m, sz = tube(pth, .0030, 7, closed=not broken_, up=tuple(np.cross(T_, X2))); j = min(nb - 1, int((i + .5) / n0 * nb)); R.append(Part(f'link{S}{i}', m, sz, wrought(), f'Sway_Chain{S}_{j}', same=None if broken_ or (S, i) == ('L', 0) else 'linkL0', dense=.9))
    nails = [('ThighR', .34, (.92, -.36, .16), .150, .130), ('UpperArmL', .36, (.35, -.90, .28), .110, .105), ('ForearmL', .42, (.30, -.55, .78), .085, .090), ('ShinL', .30, (.80, -.58, -.10), .110, .095)]
    for i, (b, u, d, l0, l1) in enumerate(nails): a, e = B[b][:2]; c = a + (e - a) * u; d = unit(np.array(d) * (1 if b[-1] == 'L' else -1, 1, 1)); m, sz = tube([c + d * l0, c + d * (l0 - .020), c + d * .05, c, c - d * .05, c - d * (l1 - .03), c - d * l1], [.0074, .0070, .0064, .0062, .0060, .0050, .0008], 7, up=(0, .1, 1)); R.append(Part(f'nailed{i}', m, sz, wrought(), b, same='nailed0' if i else None, dense=.9)); m, sz = turned([(.0062, -.004), (.0155, -.001), (.0165, .003), (.0120, .0070), (.0040, .0092), (.0005, .0096)], 8, c + d * l0, d, unit(np.cross(d, (0, 0, 1.)))); R.append(Part(f'nailhead{i}', m, sz, wrought(), b, same='nailhead0' if i else None, dense=1.))
    # ---- Its shroud, and what it was wound in ------------------------------------------------------------------------------------------------------------------------
    linen = cloth_of_it.linen(SCALE); top1 = np.array(list(B))[body.bone(V_, B, {k: i for i, k in enumerate(B)}).argmax(1)]; of = lambda *k: V_[np.isin(np.char.rstrip(top1, 'LR0123456789'), k) & ((abs(V_[:, 0]) < .19) | ('Hips' not in k))]; side_ = lambda S, *k: (lambda q: q[q[:, 0] * (1 if S == 'L' else -1) > 0])(of(*k)); th = lambda S: (B['Thigh' + S][0], B['Thigh' + S][1])
    def strap(name, P, bone, thick=.0032, dense=.8, fray=.26):
        m, s = grid(P); c = P.mean((0, 1)); P2 = P if ((m.v - c) * m.n).sum() > 0 else P[:, ::-1]; m, s = grid(P2); m = finer(m, 1); at = np.zeros((len(m.v), 2)); at[m.f] = m.t[m.ft]; w = min(s); x, y = at[:, 0] if s[0] <= s[1] else at[:, 1], at[:, 1] if s[0] <= s[1] else at[:, 0]; e = np.minimum(x, w - x); L = max(s); j = fbm(m.v.astype(np.float32) + 2, 30., 5, .65) + .5 * fbm(m.v.astype(np.float32) + 9, 9., 3); ho = np.minimum(np.minimum(y, L - y), .05) * .6; m, sz, _, _ = cut(m, w * fray * (.12 + 1.5 * np.clip(j, -.2, 1)) - np.minimum(e, ho), thick, soft=True, least=12, n=m.n); W.append(Part(name, faced(m), sz, linen, bone, dense=dense))
    core_v = of('Hips', 'Spine', 'Chest', 'Shoulder', 'Thigh'); core = near('Hips', 'Spine', 'Spine2', 'Chest', sigma=.06); top_, low = np.array((0, .0, 1.40)), np.array((0, .0, .93)); strap('band0', wound(core_v, low, top_, 1.6, .18, .44, .046, .4), core); strap('band1', wound(core_v, low, top_, -1.05, .34, .80, .038, 2.0, pad=.006), core)
    for S, t in (('L', 2.2), ('R', 1.6)): a, b = B['UpperArm' + S][0], B['UpperArm' + S][1]; strap('arm' + S, wound(side_(S, 'UpperArm', 'Forearm', 'Shoulder'), a, b, t, .46, .92, .034, 1. + (S == 'R')), as_him)
    a, b = B['ForearmL'][0], B['ForearmL'][1]; strap('wrist', wound(side_('L', 'Forearm', 'Hand'), a, b, 2.6, .46, .84, .030, .5), as_him); a, b = B['HandR'][0], B['HandR'][1]; strap('palm', wound(side_('R', 'Hand', 'Forearm'), a, b, 2.2, .20, .78, .024, .5, pad=.0025), as_him)
    for S, u0, u1, t in (('L', .40, .78, 2.0), ('R', .50, .76, 1.4)): a, b = th(S); strap('thigh' + S, wound(side_(S, 'Thigh', 'Shin'), a, b, t, u0, u1, .046, .8), as_him)
    for S, u0, u1, t in (('L', .44, .74, 1.9), ('R', .34, .94, 3.4)): a, b = B['Shin' + S][0], B['Shin' + S][1]; strap('shin' + S, wound(side_(S, 'Shin', 'Foot'), a, b, t, u0, u1, .040, 2.8), as_him)
    m2 = man.piece('body', lambda c: np.ones(len(c), bool), None, fine=1, inside=True, carve=lambda v, n: trunk(v, n) + sinews(v, n, J)).more['cloth']; D, _ = cloth_of_it.dress(man, B, (m2.v, m2.n), [(x, z) for x, z, *_ in SHARDS], SCALE); W += D
    # ---- Its hair -----------------------------------------------------------------------------------------------------------------------------------------------------
    X = fine if FINE < 3 else man.piece('body', lambda c: np.ones(len(c), bool), None, fine=2, inside=True, carve=lambda v, n: trunk(v, n) + sinews(v, n, J)).more['cloth']; G, runs = hair_of_it.groomed(X, B, J['eye']); H = G.mesh()
    for i, (up, a, b) in enumerate((('ThighL', *B['ThighL'][:2]), ('ThighR', *B['ThighR'][:2]), ('ShinL', *B['ShinL'][:2]), ('ShinR', *B['ShinR'][:2]), ('Hips', B['Hips'][0] + (.06, 0, 0), B['Hips'][0] - (.06, 0, 0)), ('Spine2', B['Spine'][0], B['Spine2'][1]), ('Chest', B['Chest'][0] + (.05, 0, 0), B['Chest'][0] - (.05, 0, 0)), ('Chest', B['ShoulderL'][1], B['ShoulderR'][1]), ('Neck', B['Neck'][0], B['Neck'][1]), ('Head', hd + (0, 0, .06), hd + (0, 0, .12)))): guard(B, i, up, a, b)
    B0 = ordered(B); ix = {k: i for i, k in enumerate(B0)}; Wh = hair_of_it.carried(G, H, runs)(H.v, B0, ix); B = larger(F + R + W, B, SCALE); C = Creature('Immured', ordered(B), {'Flesh': (F, (4096, 4096)), 'Wraps': (W, (4096, 2048)), 'Relics': (R, (4096, 2048))}); C.wear('Hair', H.v * SCALE, H.nn, H.f, H.t, H.ft, Wh, H.tan, hair_of_it.black(), both=True); return C
def table():
    # Its bones alone, for those who only want to move it: kept until a source changes.
    f = '/tmp/immured_bones.pkl'; src = max(os.path.getmtime(os.path.join(OWN, n)) for n in os.listdir(OWN) if n.endswith('.py') and n != 'acts.py')
    if os.path.exists(f) and os.path.getmtime(f) > src: return pickle.load(open(f, 'rb'))
    B = immured().B; pickle.dump(B, open(f, 'wb')); return B
make = immured; SEE = ((-2.4, -3.6, 1.5), (0, -.25, .62), 2.3)
VIEWS = dict(three=((-1.9, -3.8, 1.9), (0, -.02, 1.12), (820, 1000), 2.1), face=((-1.0, -2.3, 1.95), (0, -.08, 1.93), (900, 1000), .62), back=((2.0, 3.6, 2.3), (0, 0, 1.12), (820, 1000), 2.1), front=((0, -4.6, 1.5), (0, 0, 1.12), (820, 1000), 2.1), chest=((-1.2, -2.6, 1.6), (0, -.05, 1.55), (900, 1000), 1.0), other=((1.5, -2.3, 1.95), (0, -.05, 1.90), (900, 1000), .80), shoulder=((1.8, 2.4, 2.4), (0, 0, 1.62), (900, 1000), 1.2), legs=((-1.4, -3.6, .9), (.02, 0, .60), (900, 1000), 1.3), side=((-4.4, -.4, 1.5), (0, 0, 1.12), (820, 1000), 2.1), hand=((1.2, -3.0, 1.2), (.62, -.22, .98), (900, 1000), .62), handr=((-1.2, -3.0, 1.2), (-.62, -.22, .98), (900, 1000), .62))
def shots(C, names, out, P=None, ss=1, shadows=1536, **k): L = C.look(P); cv2.imwrite(out, np.concatenate([cv2.resize(im, (int(im.shape[1] * 900 / im.shape[0]), 900)) for im in (studio(L, e, a, res=r, ortho=o, ss=ss, shadows=shadows, **k) for e, a, r, o in (VIEWS[n] for n in names.split(',')))], 1))
if __name__ == '__main__' and sys.argv[1:2] == ['export']: C = immured(); C.paint(); C.export(sys.argv[2], extra=dict(guards=[g * SCALE for g in GUARDS]), split=True, lava='Flesh')
elif __name__ == '__main__':
    T = time.time(); C = immured(); print(C.count(), round(time.time() - T, 1), flush=True); C.paint(float(sys.argv[1]) if len(sys.argv) > 1 else .5); shots(C, sys.argv[2] if len(sys.argv) > 2 else 'three,face,back', '/tmp/immured.png'); print('seen', round(time.time() - T, 1))
    [(setattr(p, 'mat', None), setattr(p, 'bone', None), p.more.clear()) for ps, _ in C.sheets.values() for p in ps]; pickle.dump(C, open('/tmp/see_immured.pkl', 'wb'))
