# The shell he kept: lames over the shoulders and forearms that slide one under the next as a lobster's tail does, and his claws.
# Growth runs from the rooted edge to the free one, always: the root dark and new, the free edge pebbled, thornier and worn to bone.
from kit import *
import stuff
from stuff import dome
HORN = dict(dark='1d0d08', mid='5a2a14', pale='c2a075')


def chitin(t):
    # Crab shell. Rooted edge at y = 0, free edge at y = h. Smooth and satin, beaded with small tubercles that crowd toward the free edge; a few faint growth lines; the rim worn to bone.
    x, y, w, h = t['x'], t['y'], t['w'], t['h']; q = t['q']; l = np.clip(y / h, 0, 1); a, b, c = fbm(q, 13., 5, .55), fbm(q + 6, 48., 5, .55), fbm(q + 2, 240., 3, .55); f1, f2 = cells(q, 118., .85); big = smooth(f1, .40, .10) * smooth(l + .30 * a, .30, .80); g1, _ = cells(q + 3, 290., .9); fine = smooth(g1, .42, .15); year = np.sin((y + .004 * a + .002 * np.sin(x / w * pi)) / (.021 - .010 * l) * 2 * pi); ln = smooth(year, .78, 1.) * smooth(l, .05, .3); e = np.minimum(np.minimum(x, w - x) * 1.8, h - y); rim = smooth(e + .0006 * b, .0055, .0030)
    col = ramp(np.clip(.06 + .66 * l + .34 * a + .16 * b, 0, 1), (.0, '2b130f'), (.25, '54190e'), (.55, '8a3214'), (.80, 'b0531f'), (1., 'c47a3e')); col = mix(col, ramp(.5 + .5 * b, (0., '33191a'), (1., '5a3833')), smooth(fbm(q + 11, 18., 5, .6) + .18 * (1 - l), .10, .36) * .70); col = mix(col, ramp(.5 + .6 * b, (0., 'c98d56'), (1., 'e0bf90')), np.clip(big * .55 + fine * .10 * l + rim * .80, 0, .88)); col = col * (1 + .07 * c - .10 * ln)[:, None]; chalk = smooth(fbm(q + 17, 8., 7, .62) + .25 * (1 - l) - .10, .26, .46); col = mix(col, ramp(.5 + .6 * b, (0., '6a6153'), (1., '9a8f7c')), chalk * .22)
    return dict(col=col, rough=np.clip(.40 + .08 * a + .07 * b + .22 * chalk + .06 * big + .05 * rim, .26, .85), H=.0004 * a + .00095 * big + .00012 * fine - .00030 * ln + .00005 * c + .0007 * rim)


def _body(G, c, dirs, near=.011):
    # How far his skin lies from an axis place in each direction.
    out = []
    for o in dirs:
        w = G.v - c; along = w @ o; d2 = (w * w).sum(1) - along ** 2; k = (along > 0) & (along < .16) & (d2 < near ** 2); out.append(along[k].max() if k.any() else np.nan)
    o = np.array(out); i = np.arange(len(o)); ok = ~np.isnan(o); return np.interp(i, i[ok], o[ok])


def lames(G, a, b, spans, fr, name, bone, sg, first, keel=(0., 36., -36.), spines=True, nb=15, nl=9):
    # spans: (from, to, degrees each way, clearance at the root, at the free edge, how far the middle runs on). fr: which way the middle of the plates looks.
    d = b - a; L = np.linalg.norm(d); d /= L; o = np.asarray(fr, float); o = o - d * (o @ d); o /= np.linalg.norm(o); sd = np.cross(d, o); out = []
    for i, (t0, t1, B, c0, c1, run) in enumerate(spans):
        ang = np.radians(np.linspace(-B, B, nb)); dirs = np.cos(ang)[:, None] * o + np.sin(ang)[:, None] * sd; R = []
        for l in np.linspace(0, 1, nl): R.append(_body(G, a + d * L * (t0 + (t1 - t0) * l), dirs))
        R = np.array(R)
        for _ in range(4): Q = np.pad(R, 1, mode='edge'); R = np.maximum(R * .0 + (Q[:-2, 1:-1] + Q[2:, 1:-1] + Q[1:-1, :-2] + Q[1:-1, 2:] + 2 * Q[1:-1, 1:-1]) / 6, R * .985)
        R = np.maximum(R, R.max() * .80); P = np.zeros((nl, nb, 3)); teeth = .0032 * abs(np.sin(np.linspace(0, 1, nb) * pi * 7))
        for j, l in enumerate(np.linspace(0, 1, nl)):
            fl = c0 + (c1 - c0) * l ** 1.4; ridge = sum(m * np.exp(-((np.degrees(ang) - k) / w) ** 2) for k, w, m in ((keel[0], 9., .0085), (keel[1], 8., .0045), (keel[2], 8., .0045))) * (.35 + .65 * l); curl = -.004 * ramp01(l, .82, 1.) + .0022 * exp(-((l - .93) / .05) ** 2); r = R[j] + fl + ridge + curl; s_ = np.clip(abs(np.degrees(ang)) / B, 0, 1); tt = t0 + .035 * s_ ** 2 * (1 - l) + (t1 - t0) * l + run * l * (1 - s_ ** 2) - .085 * l * s_ ** 5; r = r + .0065 * sin(pi * min(1, l * 1.05)) * np.cos(ang * 80 / B) - .010 * s_ ** 6; P[j] = a + d * (L * tt)[:, None] + dirs * r[:, None] + d * (teeth * (l > .99))[:, None]
        fine = np.array([[P[j, k] for k in range(nb)] for j in range(nl)]); m, s = slab(fine, np.interp(np.linspace(0, 1, nl), [0, .1, .9, 1], [.0020, .0042, .0044, .0026])[:, None]); f = (m.n[(nl // 2) * nb + nb // 2] @ o) < 0
        if f: m = Mesh(m.v, m.f[:, ::-1], m.t, m.ft[:, ::-1])
        out.append(Part(f'{name}{i}{sg}', m, s, chitin, bone(i), same=None if first else f'{name}{i}1', dense=1.0, seed=3 + i * 7))
        if spines:
            for q, (k, big) in enumerate(((keel[0], 1.), (keel[1], .62), (keel[2], .62))):
                j = nl - 3; u = int(round((k + B) / (2 * B) * (nb - 1))); p = P[j, u]; out_ = dirs[u]; l_ = (.050, .064, .050, .036, .03)[min(i, 4)] * big * (1 if spines is True else spines); e = out_ * .95 - d * .42 + np.array((0, .10, .12)); e /= np.linalg.norm(e); c = curve([p - out_ * .004, p + e * l_ * .5 - d * l_ * .02, p + e * l_ - d * l_ * .16], 7); w = l_ * .20; m, s = tube(c, w * np.interp(np.linspace(0, 1, 7), [0, .10, .22, .6, 1], [1.9, 1.25, 1., .56, .03]), 7, up=d, squash=.85); out.append(Part(f'{name}spine{i}{q}{sg}', m, s, stuff.horn(**HORN, base=.25, ring=.004), bone(i), same=None if first and i == 0 and q == 0 else f'{name}spine001', dense=1.4))
    return out


def shoulders(M, J, G):
    out = []
    for sg in (1, -1):
        f = np.array((sg, 1, 1.)); a, b = J['S'] * f, J['E'] * f; up = np.array((sg * .55, .06, 1.)); out += lames(G, a, b, ((-.22, .12, 96, .010, .027, .07), (.03, .29, 92, .009, .025, .07), (.20, .44, 82, .008, .021, .06), (.36, .57, 70, .007, .016, .06)), up, 'pauldron', lambda i, sg=sg: 'Shoulder' + 'LR'[sg < 0] if i == 0 else ('UpperArm' + 'LR'[sg < 0]), sg, sg > 0)
    return out


def forearms(M, J, G):
    out = []
    for sg in (1, -1):
        f = np.array((sg, 1, 1.)); a, b, s = J['E'] * f, J['W'] * f, J['S'] * f; back = (a - s) / np.linalg.norm(a - s); d = (b - a) / np.linalg.norm(b - a); o = back * .8 + np.array((sg * .55, .25, .35)); out += lames(G, a, b, ((.05, .36, 80, .005, .015, .07), (.27, .57, 74, .005, .014, .07), (.48, .77, 66, .005, .012, .07)), o, 'vambrace', lambda i, sg=sg: 'Forearm' + 'LR'[sg < 0], sg, sg > 0, spines=False, nb=11, nl=8)
    return out


def claws(M, J, G):
    out = []; h = M.human; hv = h.v
    for sg, s in ((1, 'l'), (-1, 'r')):
        for i in range(1, 6):
            a, b = h.joint(f'joint-{s}-finger-{i}-3', hv), h.joint(f'joint-{s}-finger-{i}-4', hv); d = (b - a) / np.linalg.norm(b - a); q, n = G.on(b + (0, -.004, .006)); hand = h.joint(f'joint-{s}-hand', hv); pal = np.cross(h.joint(f'joint-{s}-finger-2-1', hv) - hand, h.joint(f'joint-{s}-finger-5-1', hv) - hand) * sg; pal /= np.linalg.norm(pal); pal = pal if pal @ np.array((0, 0, -1.)) > 0 else -pal; up = -pal; l = .030 if i > 1 else .026; w = .0062 if i > 1 else .0072; c = curve([b - d * .013 + up * .0030, b + up * .0030, b + d * l * .62 + up * .0010, b + d * l - up * .0085], 9); m, t = tube(c, w * np.interp(np.linspace(0, 1, 9), [0, .12, .35, .75, 1], [.55, .98, 1., .50, .04]), 8, up=up, squash=.82); out.append(Part(f'claw{i}{sg}', m, t, stuff.horn('2b1a12', '3f2417', 'a98b66', base=.4, ring=.003), 'Hand' + 'LR'[sg < 0] + str(i), same='claw21' if (i, sg) != (2, 1) else None, dense=1.6))
    out.sort(key=lambda p: p.same is not None); return out


def plates(M, X, J, G): return shoulders(M, J, G) + forearms(M, J, G) + claws(M, J, G)
