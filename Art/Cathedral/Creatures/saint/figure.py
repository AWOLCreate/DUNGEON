# The statue as a thing carved: one figure for every way it is ever seen standing. Real cloth is let fall over the body in each pose (drape.py) and is
# marble from then on; the poses share one cloth, cut the same, so they share what is carved into it. Nobody sees it go from one to the next.
import sys, os
OWN = os.path.dirname(os.path.abspath(__file__)); sys.path[:0] = [os.path.join(OWN, '..'), OWN]
from drape import *
from broken import *
from flesh import curve
import robed_acts as RA, anatomy
SCALE = 1.20
E_ = 'expression/units/caucasian/'
FACE = {'head/head-fat-decr': .4, 'cheek/l-cheek-bones-incr': .5, 'mouth/mouth-upperlip-volume-decr': -.2, E_ + 'eye-left-slit': .7, 'neck/neck-scale-vert-decr': -.3, 'hands/l-hand-fingers-length-incr': .8, 'hands/l-hand-fingers-diameter-decr': .3, 'eyebrows/eyebrows-trans-forward': .2, 'nose/nose-scale-vert-incr': .2, 'chin/chin-prominent-incr': .2}
HOW = dict(old=.10, muscle=1., weight=.45, races=dict(caucasian=.6, african=.25, asian=.15), ideal=1., tall=.6)


# ---- How it is seen standing --------------------------------------------------------------------------------------------------------------------------------------------------
def poses():
    # Every pose in numbers, of a man's size: see robed_acts.py. (The head turns by itself in the game; here it only bows.)
    h, P, foot = RA.hand, RA.P, RA.foot; s_ = lambda S: 1 if S == 'L' else -1
    bless = lambda S, x=.27, y=-.40, z=1.44: h((s_(S) * x, y, z), (s_(S) * .10, -.16, 1), (-s_(S), 0, 0), grip=(0, 4, 6), free=0, fan=2, claw=5, thumb=6); heart = lambda S: h((s_(S) * .055, -.205, 1.27), (-s_(S) * .92, -.12, .34), (0, .1, 1), grip=(6, 12, 12), fan=5, thumb=4)
    rest = lambda S: h((s_(S) * .30, -.05, .90), (s_(S) * .05, -.20, -1), (-s_(S) * .2, -1, 0), grip=(10, 18, 16), fan=3); open_ = lambda S, x=.36, y=-.46, z=1.10: h((s_(S) * x, y, z), (s_(S) * .28, -.94, .06), (s_(S) * .92, .25, -.1), grip=(2, 12, 14), fan=6, claw=4, thumb=2)
    hook = dict(grip=(-6, 38, 44), fan=11, claw=7, thumb=12); K = {}
    K['Idle'] = P(R=bless('R'), L=heart('L'), bow=2, head=(12, 0, 0), fL=foot('L', .0, .05), fR=foot('R', .0, -.03))
    pray = lambda S: h((s_(S) * .034, -.285, 1.135), (-s_(S) * .06, -.30, .95), (s_(S) * .10, .95, .28), grip=(-9, -9, -6), fan=.4, claw=0, thumb=-4); K['StanceRest'] = P(R=pray('R'), L=pray('L'), bow=4, head=(18, 0, 0))
    K['StancePoint'] = P(.0, .02, R=h((-.10, -.78, 1.42), (.10, -.99, .05), (.35, .0, .93), grip=(2, 4, 4), claw=0, thumb=26, point=1), L=heart('L'), bow=6, twist=18, head=(4, 0, -16), fL=foot('L', .01, -.06), fR=foot('R', .01, .14))
    K['StanceReach'] = P(.02, .05, R=open_('R', .22, -.72, 1.24), L=h((.30, -.18, 1.16), (.25, -.70, .60), (-.75, -.1, .6), grip=(6, 20, 20), fan=5), bow=14, twist=14, head=(0, 0, -12), fL=foot('L', .02, -.08), fR=foot('R', .02, .18))
    K['StanceHush'] = P(.02, .06, R=h((-.030, -.300, 1.475), (.10, .02, 1), (.42, .90, 0), grip=(4, 4, 4), thumb=34, point=1, pole=(.9, -.2, -.6), free=1), L=h((.36, -.40, 1.02), (.10, -.90, .20), (-.35, .2, .9), grip=(4, 14, 16), fan=6), bow=16, head=(-6, 9, 0), fL=foot('L', .02, .16), fR=foot('R', .02, -.06))
    K['StanceGrasp'] = P(.04, .10, R=h((-.23, -.70, 1.50), (.10, -.90, .42), (.94, .2, .1), **hook), L=h((.26, -.64, 1.42), (-.12, -.92, .36), (-.94, .2, .1), **hook), bow=22, twist=-6, head=(-14, 5, 4), fL=foot('L', .04, .28), fR=foot('R', .05, -.08, 0, 4))
    K['StanceStoop'] = P(.10, .16, R=h((-.42, -.86, 1.36), (.34, -.86, -.20), (.85, .3, .3), **hook), L=h((.42, -.82, 1.30), (-.34, -.86, -.20), (-.85, .3, .3), **hook), bow=48, head=(-30, 0, 0), fL=foot('L', .05, .24), fR=foot('R', .05, -.12, 0, 6))
    K['StanceSmite'] = P(.10, .22, R=h((.02, -.86, .92), (.35, -.86, -.45), (.90, .3, .1), grip=(-2, 10, 14), fan=8, thumb=6), L=h((.42, .02, 1.12), (.45, -.55, -.60), (-.6, -.6, .4), **hook), bow=34, twist=34, head=(-24, 0, -20), fL=foot('L', .04, .38), fR=foot('R', .05, -.14, 0, 8))
    # What is inside has begun to come out, and it holds itself shut with both hands.
    K['StanceHold'] = P(.05, .02, R=h((-.050, -.235, 1.300), (.78, -.10, .50), (-.45, .10, .88), grip=(4, 30, 34), fan=8, claw=6, thumb=14, pole=(.95, .1, -.4)), L=h((.058, -.245, 1.225), (-.88, -.08, .30), (.25, .10, .95), grip=(4, 28, 32), fan=8, claw=6, thumb=14, pole=(.95, .1, -.4)), bow=26, twist=-5, head=(10, -8, 6), fL=foot('L', .06, .10), fR=foot('R', .07, -.06, 0, 6))
    K['StanceBreak'] = P(.03, -.06, R=h((-.62, -.24, 1.44), (-.55, -.62, .55), (.62, -.62, .4), **hook), L=h((.62, -.22, 1.40), (.55, -.62, .55), (-.62, -.62, .4), **hook), bow=-14, head=(-22, 6, 0), fL=foot('L', .04, .20), fR=foot('R', .05, -.12, 0, 4))
    return K
FACES = dict(Idle='Calm', StanceRest='Calm', StancePoint='Awake', StanceReach='Awake', StanceHush='Awake', StanceGrasp='Howl', StanceStoop='Howl', StanceSmite='Howl', StanceHold='Howl', StanceBreak='Howl')


class Posed_:
    # Where every bone of the man is in one of them, in his own metres.
    def __init__(s, pose, B):
        b = anatomy.Body(pose, anatomy.LIMBS); s.R = {k: np.array(b.turn[k].to_matrix()) for k in b.turn}; s.p = {k: np.array(b.at[k]) for k in b.at}; s.B = B; s.round = {}
        for S, lo in (('R', -110), ('L', -250)): s.round[S] = (RA.wrung(b, anatomy.LIMBS['arm' + S])[0] - radians(lo)) % (2 * pi) + radians(lo)
    def carry(s, v, w, names, flesh=False):
        # flesh: the forearm of a hand that is turned over is turned along its whole length, a little more with every inch from the elbow. (A sleeve is not.)
        A = np.stack([s.R[k] for k in names]); T = np.stack([s.p[k] - s.R[k] @ s.B[k][0] for k in names]); M = np.einsum('nb,bij->nij', w, A); q = np.einsum('nij,nj->ni', M, v) + w @ T
        if flesh:
            for S in 'LR': F = 'Forearm' + S; i = names.index(F); k = np.flatnonzero(w[:, i] > 0); a, e = s.B[F][:2]; x = (e - a) / np.linalg.norm(e - a); r = v[k] - a; z = np.clip(r @ x / np.linalg.norm(e - a), 0, 1) * s.round[S]; c, s_ = np.cos(z)[:, None], np.sin(z)[:, None]; q[k] += w[k, i][:, None] * ((r * c + np.cross(x, r) * s_ + np.outer(r @ x, x) * (1 - c) - r) @ s.R[F].T)
        return q
def model(): return Man(FACE, 1.75, free=(2, 3, 4, 5), **HOW)
def stand(man):
    # The skeleton taken in, and every pose solved.
    B = man.bones(); RA.STAFF_AXIS.clear(); RA.body({k: (np.asarray(a), np.asarray(t), u) for k, (a, t, u) in B.items()}, 1.75); K = poses()
    # The finger to the lips has to be on the lips.
    p = K['StanceHush']; lips = man.j('head') * 0 + (0, -.150, 1.585)
    for _ in range(5): b = Posed_(p, B); tip = b.R['IndexR3'] @ (B['IndexR3'][1] - B['IndexR3'][0]) + b.p['IndexR3']; to = b.R['Head'] @ (lips + (0, -.020, .012) - B['Head'][0]) + b.p['Head']; p['handR']['at'] = tuple(np.array(p['handR']['at']) + to - tip)
    return B, {k: Posed_(p, B) for k, p in K.items()}


# ---- What it wears ------------------------------------------------------------------------------------------------------------------------------------------------------------------
class Garment:
    # A sheet laid out round him while he stands with his arms held off, tied to him point by point so that it goes where he goes, and only then let fall.
    def __init__(s, name, P, closed, man, B, bones, sigma=.08, drop=None):
        s.name = name; s.P = np.asarray(P, float); s.closed = closed; s.m, s.size = grid(s.P, closed=closed); c = np.repeat(s.P.mean(1), s.P.shape[1], 0) * ((1, 1, 1) if closed else (0, 0, 1)); s.m = s.m if ((s.m.v - c) * s.m.n).sum() > 0 else Mesh(s.m.v, s.m.f[:, ::-1], s.m.t, s.m.ft[:, ::-1]); s.keep = np.ones(len(s.m.f), bool) if drop is None else ~drop(s.m.v[s.m.f].mean(1)); s.names = [k for k in B if not k.startswith(('Sway', 'Guard'))]; ix = {k: i for i, k in enumerate(s.names)}; s.w = near(*bones, sigma=sigma)(s.m.v, B, ix) if not callable(bones) else bones(s.m.v, B, ix); s.w /= s.w.sum(1, keepdims=True); R, C = s.P.shape[:2]; s.row, s.col = np.divmod(np.arange(R * C), C); s.R, s.C = R, C
    def fall(s, body, solid, held, over=None, **k):
        f = s.m.f[s.keep]; u = np.unique(f); r = np.full(len(s.m.v), -1); r[u] = np.arange(len(u)); x0 = body.carry(s.m.v, s.w, s.names); x0 = x0 if over is None else clear(x0, u, over); x = x0.copy(); x[u] = fall(x0[u], r[f], held(s.row, s.col)[u], solid, pattern=s.m.v[u], **k); return Mesh(x, f, s.m.t, s.m.ft[s.keep])
def clear(x0, u, g, gap=.022):
    # Laid outside the gown to begin with, below the shoulders: what starts inside it hangs on it for good.
    i = np.unique(g.f); p, n = g.v[i], g.n[i]; t = cKDTree(p); x = x0.copy(); c = p.mean(0)
    for _ in range(40):
        d, i = t.query(x, 6); h = ((x[:, None] - p[i]) * n[i]).sum(2).mean(1); bad = (h < gap) & (d[:, 0] < .25)
        if not bad.any(): break
        o = x - c; o[:, 2] = 0; o /= np.maximum(np.linalg.norm(o, axis=1, keepdims=True), 1e-6); x[bad] += o[bad] * np.minimum(.012, gap - h[bad] + .002)[:, None]
    k = np.clip((x0[u, 2].max() - .25 - x0[:, 2]) / .2, 0, 1)[:, None]; return x0 * (1 - k) + x * k
def skin_of(m, pick=None): u = np.unique(m.f); u = u if pick is None else u[pick[u]]; return m.v[u], m.n[u]


def wardrobe(man, B):
    lo = B['Neck'][0][2]; sh = B['UpperArmL'][0]; belt = B['Spine'][0][2] + .06; hz = B['Hips'][0][2]; G = {}
    # The gown: from the neck to the floor and more, gathered under the breast by a cord.
    rows = [(lo + .012, .072, .070, .001, .008), (sh[2] + .050, .130, .096, .003, .006), (sh[2] + .012, .172, .116, .007, .008), (sh[2] - .10, .190, .136, .014, .014), (belt + .12, .176, .138, .021, .012), (belt + .03, .148, .122, .020, .010), (belt, .138, .114, .017, .010), (belt - .03, .150, .124, .021, .010), (belt - .12, .196, .164, .036, .010), (hz - .16, .236, .206, .044, .010), (.50, .280, .258, .050, .006), (.20, .318, .302, .054, .0), (.0, .336, .322, .056, .0)]; sk = Skirt(rows, (13, 19, 28), 21, .25); z = np.concatenate([np.linspace(lo + .012, belt + .028, 24), [belt], np.linspace(belt - .028, -.030, 53)]); P = sk.rings(np.maximum(z, .0), 164)[:, :-1]; P[..., 2] = z[:, None]
    arm = lambda c: (abs(c[:, 0]) > .150) & (c[:, 2] > sh[2] - .085) & (c[:, 2] < sh[2] + .030)
    def low(p, B, ix):
        w = near('Hips', 'Spine', 'Spine2', 'Chest', 'Neck', sigma=.08)(p, B, ix); w /= w.sum(1, keepdims=True); k = np.clip((hz + .02 - p[:, 2]) / .45, 0, 1); k = k * k * (3 - 2 * k); g = np.clip(p[:, 0] / .16 * .5 + .5, 0, 1); d = np.clip((.62 - p[:, 2]) / .30, 0, 1); v = np.zeros_like(w); v[:, ix['ThighL']], v[:, ix['ThighR']], v[:, ix['ShinL']], v[:, ix['ShinR']] = g * (1 - d), (1 - g) * (1 - d), g * d, (1 - g) * d; return w * (1 - k)[:, None] + v * k[:, None]
    G['gown'] = Garment('gown', P, True, man, B, low, drop=arm); G['gown'].belt = 24
    for S in 'LR': P = fuller(sleeve(B, S, [(-.16, .060, 0), (.06, .078, .002), (.5, .098, .010), (1., .106, .024), (1.4, .126, .050), (1.72, .150, .080), (1.92, .168, .100)], 44, seed=6 if S == 'L' else 2), 34, 45)[:, :-1]; G['sleeve' + S] = Garment('sleeve' + S, P, True, man, B, ('UpperArm' + S, 'Forearm' + S, 'Shoulder' + S), .06)
    # The mantle: held before the throat by a chain, back over both shoulders, and down behind the arms to the floor, where a hand's breadth of it lies.
    N = 134; z = np.concatenate([np.linspace(sh[2] + .078, sh[2] + .040, 9), np.linspace(sh[2] + .024, -.085, 86)]); P = []; at_ = np.array((sh[2] + .078, sh[2] + .066, sh[2] + .040, sh[2] - .03, sh[2] - .16, belt + .02, belt - .16, .66, .0, -.085))
    for zc in z: am, rx, ry, dy, f = (np.interp(-zc, -at_, q) for q in ((2.60, 2.48, 2.30, 2.00, 1.74, 1.66, 1.66, 1.68, 1.74, 1.76), (.094, .190, .272, .322, .326, .306, .316, .345, .420, .455), (.086, .126, .156, .190, .222, .242, .268, .316, .400, .455), (.018, .014, .012, .018, .026, .034, .042, .052, .064, .080), (.002, .004, .008, .016, .028, .038, .046, .052, .056, .056))); a = np.linspace(-am, am, N); w = np.sin(a * 6.5 + .6 + zc * 1.2) + .6 * np.sin(a * 11.3 - zc * 2) + .35 * np.sin(a * 17 + 2 + zc); P.append(np.stack([np.sin(a) * (rx + f * w / 1.5), np.cos(a) * (ry + f * w / 1.5) + dy, np.full(N, zc)], 1))
    def cloak(p, B, ix): u = near('Chest', 'ShoulderL', 'ShoulderR', sigma=.09)(p, B, ix); u /= u.sum(1, keepdims=True); k = np.clip((sh[2] - .02 - p[:, 2]) / .30, 0, 1)[:, None]; k = k * k * (3 - 2 * k); v = np.zeros_like(u); q = np.clip((belt + .1 - p[:, 2]) / .5, 0, 1); v[:, ix['Spine2']] = 1 - q; v[:, ix['Hips']] = q; return u * (1 - k) + v * k
    G['mantle'] = Garment('mantle', np.array(P), False, man, B, cloak); return G


def smooth_weights(W, f, names):
    # How much of each point of the finer body is forearm and hand: the mantle hangs behind those and never meets them.
    from human import spread
    return spread(W[:, [i for i, n in enumerate(names) if n.startswith(('Forearm', 'Hand', 'Thumb', 'Index', 'Middle', 'Ring', 'Little'))]].sum(1, keepdims=True), f, None)[:, 0]
RUFFLED = dict(StanceHold=dict(R=8, L=11), Idle=dict(L=6))      # sleeves that fell through themselves at the first try
LAID = dict(StanceReach=12)      # where the mantle has to be laid outside the gown first, and how it is ruffled then
# Sleeves that were caught in themselves at the bend of the arm, and are let fall a second time (let_out): how they are ruffled, and how close to the arm they start.
LOOSE = dict(Idle=dict(L=(14, .4), R=(9, .5)), StanceRest=dict(L=(14, .5), R=(9, .4)), StancePoint=dict(L=(11, .5), R=(3, .5)), StanceReach=dict(L=(5, .5)), StanceHush=dict(L=(3, .5), R=(7, .4)), StanceSmite=dict(R=(1, .5)), StanceHold=dict(L=(2, .5), R=(6, .5)))
def let_out(g, body, solid, old, seed, slim, top=10, taper=6, stages=10):
    # Below the shoulder it is laid on the arm once more, so close that it crosses itself nowhere, and let out to its own width a little at a time. Above that it stays as it lay.
    C = g.C; f = g.m.f[g.keep]; c = np.repeat(g.m.v.reshape(-1, C, 3).mean(1), C, 0); held = g.row <= top; q = np.clip((g.row - top) / taper, 0, 1)[:, None]; cutout = lambda k: c + (g.m.v - c) * (1 - (1 - k) * q); kw = dict(dt=1 / 600., thick=.0105, skin=.008, mu=.45, floor=-1, give=(0, 3e-7, 2.2e-6), seed=seed)
    x = body.carry(cutout(slim), g.w, g.names); d = (old - body.carry(g.m.v, g.w, g.names)).reshape(-1, C, 3)[top].mean(0); x = np.where(held[:, None], old, x + d * (1 - np.clip((g.row - top) / 3., 0, 1)[:, None]))
    for i in range(1, stages + 1): x = fall(x, f, held, solid, pattern=cutout(slim + (1 - slim) * i / stages), seconds=.10, wob=.0008 if i == 1 else 0, gravity=4., **kw)
    return Mesh(fall(x, f, held, solid, pattern=g.m.v, seconds=1.7, wob=.0005, **kw), f, g.m.t, g.m.ft[g.keep])
def carve(man, B, G, body, floor=.045, quick=1., name=None):
    # One figure: the body put in its pose, the gown let fall on it, the sleeves, and the mantle over all of them.
    h = man.h; f = h.f[h.part('body')]; own = [man.owner(b) for b in h.bones]; names = G['gown'].names; W = np.stack([man.w[:, [i for i, o in enumerate(own) if o == n]].sum(1) if n in own else np.zeros(len(man.v)) for n in names], 1); W[:, names.index('Head')] += W[:, names.index('Jaw')]; W[:, names.index('Jaw')] = 0; v = body.carry(man.v, W, names, flesh=True); fv, ff = smooth_quads(v, f); u = np.unique(ff); skin = (fv[u], normals(fv, ff)[u]); out = {'body': Mesh(v, f, h.t, h.ft[h.part('body')])}; S = Solid([skin], .013); dt = 1 / 600.
    out['gown'] = G['gown'].fall(body, S, lambda r, c: (r == 0) | (r == G['gown'].belt), seconds=2.2 * quick, dt=dt, thick=.0105, skin=.009, mu=.4, floor=floor, give=(0, 2e-7, 7e-7), seed=3)
    for s_ in 'LR': out['sleeve' + s_] = G['sleeve' + s_].fall(body, S, lambda r, c: r == 0, seconds=1.7 * quick, dt=dt, thick=.0105, skin=.008, mu=.45, floor=-1, give=(0, 3e-7, 2.2e-6), seed=RUFFLED.get(name, {}).get(s_, 5))
    top = G['sleeveL'].row < 11; arms = smooth_weights(W, f, names); S2 = Solid([(skin[0][arms[u] < .5], skin[1][arms[u] < .5]), (*skin_of(out['gown']), .045)] + [(*skin_of(out['sleeve' + q], top), .045) for q in 'LR'], .013); C = G['mantle'].C; out['mantle'] = G['mantle'].fall(body, S2, over=out['gown'] if name in LAID else None, held=lambda r, c: (r == 0) | ((r < 4) & ((c < 3) | (c > C - 4))), seconds=2.5 * quick, dt=dt, air=3.5, thick=.0115, skin=.013, mu=.35, floor=floor, give=(0, 2e-7, 8e-7), seed=LAID.get(name, 7))
    for s_, (seed, slim) in LOOSE.get(name, {}).items(): out['sleeve' + s_] = let_out(G['sleeve' + s_], body, S, out['sleeve' + s_].v, seed, slim)
    return out
