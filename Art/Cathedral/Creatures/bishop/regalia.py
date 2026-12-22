# What makes him a bishop: mitre, stole, chain and cross, the cord at his waist, the rings on his beard, and the trident. Every piece is its own.
from kit import *
import stuff
from stuff import dome, edge_of
from scipy.spatial import cKDTree
UP = np.array((0, .18, 1.)) / np.hypot(.18, 1); BK = np.cross(UP, (1., 0, 0)); RT = np.array((1., 0, 0)); AT = np.array((0, -.045, 1.196))      # how the crown sits: a little back on the head
SKULL = np.radians(np.array([-90, -60, -30, 0, 30, 60, 90, 120, 150, 180, 210, 240, 270])), np.array([.1040, .0985, .0820, .0775, .0866, .0990, .1035, .0990, .0866, .0775, .0820, .0985, .1040])
def seat(a, up=0., out=0.): a = np.asarray(a, float); r = np.interp(np.mod(a + pi / 2, 2 * pi) - pi / 2, *SKULL) + out; return AT + RT * (r * np.cos(a))[..., None] + BK * (r * np.sin(a))[..., None] + UP * np.asarray(up, float)[..., None] if np.ndim(up) else AT + RT * (r * np.cos(a))[..., None] + BK * (r * np.sin(a))[..., None] + UP * up


# ---- Lines to engrave and embroider -----------------------------------------------------------------------------------------
def spiral(c, r, turns=1.6, start=0., hand=1, n=60): t = np.linspace(0, 1, n); a = start + hand * t * turns * 2 * pi; q = r * (1 - t) ** .8; return np.stack([c[0] + q * np.cos(a), c[1] + q * np.sin(a)], 1)
def far(x, y, lines):
    p = [];
    for l in lines: l = np.asarray(l, float); s = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(l, axis=0), axis=1))]); n = max(2, int(s[-1] / .0004)); p.append(np.stack([np.interp(np.linspace(0, s[-1], n), s, l[:, k]) for k in (0, 1)], 1))
    return cKDTree(np.concatenate(p)).query(np.stack([x, y], 1), distance_upper_bound=.02)[0].astype(np.float32)
def waves(w, y, r, n):
    # A row of breaking waves, each curling over into the next.
    o = []
    for i in range(n): x = (i + .5) * w / n; o += [np.concatenate([[(x - w / n * .62, y - r * .95)], [(x - w / n * .25, y - r * .55)], spiral((x + r * .10, y + r * .05), r * .92, 1.35, pi * .95, -1)])]
    return o
def fish(c, l, up=True):
    t = np.linspace(-1, 1, 24); a = np.stack([t * l / 2, (1 - t ** 2) * l * .19], 1); b = a * (1, -1); q = [np.concatenate([a, [[l * .70, -l * .15]]]), np.concatenate([b, [[l * .70, l * .15]]])]; q = [np.stack([-y, x], 1) if up else p for p in q for x, y in [(p[:, 0], p[:, 1])]]; return [p + np.array(c) for p in q]


def mitre():
    H, S = .345, .062; nu, nt = 17, 13; out = []; W = .30
    def face(f):
        P, T = np.zeros((nt, nu, 3)), np.zeros((nt, nu, 2)); mid = -pi / 2 if f < 0 else pi / 2
        for j, u in enumerate(np.linspace(-1, 1, nu)):
            a = mid + u * radians(86) * (-f); b = seat(a, .026, .0035); he = S + (H - S) * (1 - abs(u)) ** .66; xe = .104 * np.sign(u) * abs(u) ** .95; ye = f * (.030 + .058 * (1 - abs(u) ** 1.6) * .55) + .006; e = AT + RT * xe + BK * ye + UP * (.026 + he); belly = (b - AT); belly -= UP * (belly @ UP); belly /= np.linalg.norm(belly)
            for i, t in enumerate(np.linspace(0, 1, nt)): P[i, j] = b + (e - b) * t + belly * (.020 * sin(pi * t ** .85) * (1 - .35 * abs(u))); T[i, j] = (W / 2 + u * .128 * (1 - .22 * t), he * t)
        return P, T
    def field(t):
        # Vellum worked with overlapping scales, a breaking wave climbing each side; borders left plain for the gold.
        x, y = t['x'] - W / 2, t['y']; s = .017; r = y / (s * .5); c = x / s; h = np.zeros(len(x), np.float32); done = np.zeros(len(x), bool)
        for j in (0, 1): k = np.floor(r) + j - 1; o = .5 * np.mod(k, 2); b = c - (np.floor(c - o) + .5 + o); v = r - k; d = np.sqrt((v * .5) ** 2 + (b * 1.55) ** 2); m = (~done) & (d < .98) & (v >= 0); h[m] = smooth(d[m], .62, .80) * smooth(d[m], .98, .90); done |= m
        W_ = curve([(-1.75, -1.55, 0), (-1.0, -1.18, 0), (-.1, -1.05, 0), (.72, -.72, 0), (1.0, .05, 0), (.66, .74, 0), (-.05, .92, 0), (-.62, .52, 0), (-.62, -.10, 0), (-.16, -.42, 0), (.30, -.16, 0), (.26, .22, 0), (-.04, .26, 0)], 70)[:, :2]; L = [np.stack([sg * (cx - r_ * W_[:, 0]), cy + r_ * W_[:, 1]], 1) for sg in (1, -1) for cx, cy, r_ in ((.060, .060, .023), (.054, .121, .0185), (.043, .172, .014), (.032, .212, .010))]; d = far(x, y, L); k = smooth(d, .0026, .0019); return k, dome(d, .0026) * .0016, h
    base = stuff.cloth('6e5f49', 'a4947a', weave=.0011, stain=.9, art=lambda t: field(t))
    def panel(t):
        r = base(t); h = field(t)[2]; k = field(t)[0]; r['H'] = r['H'] + h * .00045 * (1 - k); r['col'] = r['col'] * (1 + .10 * h * (1 - k))[:, None]; rot = smooth(fbm(t['q'], 11., 6, .6) + .5 * smooth(t['y'], .10, .0), .28, .55); r['col'] = mix(r['col'], srgb('3a3326')[None], rot * .45); return r
    for f in (-1, 1):
        P, T = face(f); m, _ = slab(P, .0055); n = nu * nt; t = np.concatenate([T.reshape(-1, 2)]); m.t = t; out.append(Part(f'mitre{f}', m, (W, H + .004), panel, 'Head', dense=1.25, seed=5 + f))
        # Its gold: a cord round the edge, a band up the middle.
        e = np.concatenate([P[2:, 0][:0], P[1:, 0], P[-1, 1:-1], P[:0:-1, -1]]); e = curve(e[np.r_[0:nt - 1, nt - 1:nt - 1 + nu - 2, nt - 1 + nu - 2:len(e)]], 56); c, s = tube(e, .0046, 6, up=(0, 1, .2)); out.append(Part(f'cord{f}', c, s, stuff.gold(rope(.0046, .011), green=.2), 'Head', same=None if f < 0 else 'cord-1', dense=.9))
        J = nu // 2; mid = P[:, J - 1:J + 2]; c = curve(P[:, J], 15); T_ = np.gradient(c, axis=0); T_ /= np.linalg.norm(T_, axis=1, keepdims=True); o = np.cross(T_, RT) * (1 if f < 0 else -1); o = np.where((o @ (BK * f))[:, None] < 0, -o, o); w = np.interp(np.linspace(0, 1, 15), [0, .8, 1], [.0165, .0150, .0060]); G = np.stack([c + o * h_ + RT * (k * w)[:, None] * (1 if f < 0 else -1) for k, h_ in ((-1, .0008), (-.86, .0040), (0, .0046), (.86, .0040), (1, .0008))], 1); m, s = grid(G); fl = (m.n[len(m.v) // 2] @ (BK * f)) < 0; m = Mesh(m.v, m.f[:, ::-1] if fl else m.f, m.t, m.ft[:, ::-1] if fl else m.ft); out.append(Part(f'orphrey{f}', m, s, stuff.gold(orphrey), 'Head', same=None if f < 0 else 'orphrey-1', dense=1.5))
    # The gussets between the two horns, and dark lining inside.
    A, B = face(-1)[0], face(1)[0]
    for sg, ja, jb in ((1, -1, 0), (-1, 0, -1)):
        a, b = (A[:, ja], B[:, jb]) if np.linalg.norm(A[0, ja] - B[0, jb]) < np.linalg.norm(A[0, ja] - B[0, -1 - jb]) else (A[:, ja], B[:, -1 - jb]); G = np.stack([a, (a + b) / 2 - UP * np.linspace(0, .022, nt)[:, None] - RT * sg * np.linspace(0, .020, nt)[:, None], b], 1); m, s = grid(G); fl = (m.n[len(m.v) // 2] @ (RT * sg)) < 0; m = Mesh(m.v, m.f[:, ::-1] if fl else m.f, m.t, m.ft[:, ::-1] if fl else m.ft); out.append(Part(f'gusset{sg}', m, s, stuff.cloth('270a14', '5e1a2c'), 'Head', same=None if sg > 0 else 'gusset1', dense=.6))
    # The circlet.
    prof = [(-.0045, .000), (.0052, .0004), (.0064, .0030), (.0046, .0056), (.0050, .0225), (.0068, .0250), (.0056, .0282), (-.0010, .0290)]; a = np.arange(48) * 2 * pi / 48; P = np.stack([seat(a, h, .0045 + o) for o, h in prof]); m, s = grid(P, closed=True); fl = ((m.v - AT) * m.n).sum() < 0; m = Mesh(m.v, m.f[:, ::-1] if fl else m.f, m.t, m.ft[:, ::-1] if fl else m.ft); out.append(Part('circlet', m, s, stuff.gold(circlet, green=.5), 'Head', dense=1.3))
    n = 14; first = None
    for i in range(n):
        b = -pi / 2 + i * 2 * pi / n; o = seat(b, .014, .0095); ax = seat(b, .014, 1.) - AT; ax -= UP * (ax @ UP); ax /= np.linalg.norm(ax); m, s = turned([(.0082, -.002), (.0084, .0012), (.0070, .0024), (.0062, .0014)], 10, o, ax, UP); out.append(Part(f'bezel{i}', m, s, stuff.gold(), 'Head', same='bezel0' if i else None)); m, s = turned([(.0064, .0004), (.0060, .0030), (.0040, .0052), (.0006, .0060)], 10, o, ax, UP); out.append(Part(f'pearl{i}', m, s, stuff.pearl, 'Head', same='pearl0' if i else None))
    # Two lappets down the back.
    for sg in (1, -1):
        z = np.linspace(0, 1, 9); c = np.stack([sg * (.030 + .012 * z), .066 + .040 * np.sin(z * pi * .55) + .012 * z, 1.182 - .300 * z], 1); w = .021 + .006 * z; G = np.stack([c + (np.array((1, .12 * k, 0)) * (k * w)[:, None]) + np.array((0, 1, 0)) * (.004 * np.sin(z * 7 + k * 2) * z)[:, None] for k in np.linspace(-1, 1, 5)], 1); m, s = slab(G, .003); fl = m.n[len(G[0]) * 4 + 2][1] < 0; out.append(Part(f'lappet{sg}', m, s, stuff.cloth('5d4f3c', '8f7f66', weave=.0011, stain=.8, art=lappet), 'Lappet' + ('L' if sg > 0 else 'R'), same=None if sg > 0 else 'lappet1', dense=.8))
    return out


def rope(r, pitch): return lambda t: (.5 + .5 * np.cos((t['x'] / t['w'] + t['y'] / pitch) * 2 * pi * 3)) ** .6 * r * .16
def orphrey(t):
    x, y, w = t['x'], t['y'], t['w']; e = np.minimum(x, w - x); h = .0006 * dome(e - .0040, .0011) + .0006 * dome(e - .0068, .0007); p = .030; k = np.mod(y, p) - p / 2; d = abs(x - w / 2) * 1.25 + abs(k); loz = dome(d - .0098, .0010) * .0006 + smooth(d, .0072, .0050) * .0008; dots = dome(np.hypot(x - w / 2, np.mod(y + p / 2, p) - p / 2), .0021) * .0009; return np.maximum(h, np.maximum(loz, dots)).astype(np.float32)
def circlet(t):
    x, y, w = t['x'], t['y'], t['w']; y0 = t['h'] * .5; d = far(x, y, waves(w, y0, .0056, 28)); b = np.hypot(np.mod(x, .0042) - .0021, y - (y0 - .0098)); c = np.hypot(np.mod(x, .0042) - .0021, y - (y0 + .0098)); return np.maximum(dome(d, .0011) * .0008, np.maximum(dome(b, .0017), dome(c, .0017)) * .0010).astype(np.float32)
def lappet(t):
    x, y, w, h = t['x'], t['y'], t['w'], t['h']; d = far(x, y, [l for i in range(3) for l in fish((w / 2, h * (.24 + .26 * i)), .030)]); e = np.minimum(x, w - x); k = np.maximum(smooth(d, .0016, .0011), smooth(abs(e - .0048), .0014, .0009)); k = np.maximum(k, smooth(abs(t['y'] - .012), .0016, .0010) * (e > .004)); return k, np.maximum(dome(d, .0016), dome(e - .0048, .0014)) * .0009, None


def chain(G):
    # Links laid one through the next along a line on his breast, a cross where it hangs lowest.
    on = lambda x, y, z, l: G.on(np.array((x, y, z)), l)[0]; p = [on(sg * x, y, z, .0055) for sg, x, y, z in ((1, .090, -.172, .772), (1, .068, -.180, .735), (1, .038, -.186, .698))]; low = np.array((0, on(0, -.2, .672, .0055)[1] - .004, .672)); half = curve(np.array(p + [low]), 50); L = np.concatenate([half, (half * (-1, 1, 1))[-2::-1]]); s = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(L, axis=0), axis=1))]); n = int(s[-1] / .0150) // 2 * 2 + 1; q = np.stack([np.interp((np.arange(n) + .5) / n * s[-1], s, L[:, k]) for k in range(3)], 1); T = np.gradient(q, axis=0); T /= np.linalg.norm(T, axis=1, keepdims=True); out = []
    a = np.arange(10) * 2 * pi / 10; oval = np.stack([np.cos(a) * .0060, np.sin(a) * .0060 + np.sign(np.sin(a)) * .0044 * (abs(np.sin(a)) > .2), a * 0], 1); link, size = tube(np.concatenate([oval, oval[:1]]), .0021, 5, up=(0, 0, 1), closed=True)
    for i in range(n):
        if abs(i - n // 2) < 1: continue
        N = G.on(q[i])[1]; N = N - T[i] * (N @ T[i]); N /= np.linalg.norm(N); B = np.cross(T[i], N); r = radians(38 if i % 2 else -48); N2, B2 = N * cos(r) + B * sin(r), B * cos(r) - N * sin(r); out.append(Part(f'link{i}', moved(link, np.stack([B2, T[i], N2], 1), q[i]), size, stuff.gold(green=.5), 'Chest', same='link0' if i else None))
    # The cross: four flared arms with bevelled faces, a boss, a bail that holds it to the chain.
    o = low + (0, -.004, -.052); f = G.on(low)[1]; f = np.array((0, f[1], f[2] * .4)); f /= np.linalg.norm(f); up = np.cross(f, (1., 0, 0)); up /= np.linalg.norm(up); up = up if up[2] > 0 else -up
    for i, (d, l) in enumerate(((up, .034), (-up, .052), (RT, .034), (-RT, .034))):
        sd = np.cross(d, f); v = np.linspace(0, 1, 6); w = np.interp(v, [0, .55, 1], [.0052, .0062, .0135]); prof = ((-1, -.002), (-1, .0022), (-.62, .0050), (.62, .0050), (1, .0022), (1, -.002)); P = np.stack([o + d[None] * (.006 + (l - .006) * v)[:, None] + sd * (k * w)[:, None] + f * z for k, z in prof], 1); P = np.concatenate([P, [[o + d * (l + .002) + sd * (k * .0125) + f * min(z, .001) for k, z in prof]]]); m, s = grid(P); fl = (m.n[3 * 6 + 2] @ f) < 0; m = Mesh(m.v, m.f[:, ::-1] if fl else m.f, m.t, m.ft[:, ::-1] if fl else m.ft); out.append(Part(f'crossarm{i}', m, s, stuff.gold(arm), 'Chest', same='crossarm0' if i > 1 else None, dense=1.6))
    m, s = turned([(.0125, -.001), (.0128, .0040), (.0110, .0064), (.0088, .0060), (.0080, .0052)], 14, o, f, up); out.append(Part('boss', m, s, stuff.gold(), 'Chest', dense=1.4)); m, s = turned([(.0084, .0050), (.0076, .0086), (.0048, .0112), (.0006, .0120)], 12, o, f, up); out.append(Part('garnet', m, s, garnet, 'Chest', dense=1.4)); a = np.arange(10) * 2 * pi / 10; b = o + up * .043 + f * .002; m, s = tube(np.array([b + up * (.0085 * cos(q_)) + f * (.0065 * sin(q_)) for q_ in np.append(a, a[0])]), .0021, 5, up=RT, closed=True); out.append(Part('bail', m, s, stuff.gold(), 'Chest')); return out
def arm(t): x, y, w, h = t['x'], t['y'], t['w'], t['h']; c = abs(x - w / 2); return (dome(c, .0012) * .0006 + dome(np.hypot(c, y - h * .80), .0030) * .0008 + .0005 * dome(abs(y - h * .28), .0008)).astype(np.float32)
def garnet(t): a = fbm(t['P'].astype(np.float32), 160., 4); return dict(col=ramp(.5 + .6 * a, (0., '160406'), (1., '3c0a10')), rough=.10, metal=0.)


def stole(G):
    out = []
    for sg in (1, -1):
        p = [(.050, .130, .800), (.074, .110, .895), (.092, .050, .962), (.104, -.030, .955), (.116, -.110, .900), (.122, -.172, .815), (.114, -.186, .725), (.104, -.182, .620), (.098, -.180, .500), (.099, -.186, .390), (.104, -.206, .270), (.110, -.216, .130)]; c = curve(np.array(p) * (sg, 1, 1), 34); c[:18] = G.clear(c[:18], .0075); c = curve(c[::3], 34); T, _, _ = frames(c); z = np.linspace(0, 1, 34); n = np.array([G.on(q)[1] for q in c]); n[20:] = np.interp(z[20:], [z[20], z[24]], [0, 1])[:, None] * (np.array((.10 * sg, -1, 0)) - n[20:]) + n[20:]
        for _ in range(5): n[1:-1] = (n[:-2] + 2 * n[1:-1] + n[2:]) / 4
        n -= T * (n * T).sum(1, keepdims=True); n /= np.linalg.norm(n, axis=1, keepdims=True); S = np.cross(n, T); w = np.interp(z, [0, .3, .75, 1], [.034, .036, .040, .050]); hang = ramp01(z, .45, .95); cols = np.linspace(-1, 1, 11); pinch = 1 - .34 * np.exp(-((c[:, 2] - .455) / .045) ** 2); P = np.stack([c + S * (k * w * pinch * (1 - .10 * hang))[:, None] + n * ((.0100 * hang + .0016) * np.sin(k * 4.6 + 1.1 + 1.6 * np.sin(z * 3.1 + sg)) + .0032 * hang * np.sin(k * 9.5 + z * 6) + .0022 * (1 - k * k))[:, None] for k in cols], 1); q = P[:20].reshape(-1, 3); P[:20] = G.clear(q, .0035, 2).reshape(20, 11, 3); m, s = slab(P, .0028); fl = (m.n[12 * 11 + 5] @ n[12]) < 0
        if fl: m = Mesh(m.v, m.f[:, ::-1], m.t, m.ft[:, ::-1])
        # y runs from his back to the hem: turn it so the hem is 0, as the cloth expects.
        m.t = m.t * (1, -1) + (0, s[1]); m.f, m.ft = m.f, m.ft; out.append(Part(f'stole{sg}', m, s, stuff.cloth('270a14', '5e1a2c', weave=.0010, stain=.30, art=sewn), 'Stole' + ('L' if sg > 0 else 'R'), same=None, dense=.85, seed=11 + sg))
        cord = None
        for i in range(15):
            k = i / 14 * 2 - 1; j = (k + 1) / 2 * 10; j0 = min(9, int(j)); b = P[-1, j0] * (1 - j + j0) + P[-1, j0 + 1] * (j - j0); l = .046 + .006 * sin(i * 5.1); d = (T[-1] + S[-1] * .10 * sin(i * 3.7) + n[-1] * .12 * cos(i * 2.3)); pts = [b - T[-1] * .004, b + d * l * .5, b + d * l]; m, s = tube(curve(pts, 4), np.array([.0024, .0026, .0028, .0010]), 4); out.append(Part(f'fringe{sg}{i}', m, s, stuff.gold(rope(.0026, .006), tint=.8, green=.15), 'Stole' + ('L' if sg > 0 else 'R'), same='fringe10' if (sg, i) != (1, 0) else None))
    return out
def sewn(t):
    # Gold thread: a double line down each edge, a cross and a wave at the hem, and small fish at long intervals. The rest is left dark.
    x, y, w, h = t['x'], t['y'], t['w'], t['h']; e = np.minimum(x, w - x); c = (w / 2, .150); L = [[(c[0], c[1] - .046), (c[0], c[1] + .034)], [(c[0] - .024, c[1] + .006), (c[0] + .024, c[1] + .006)]]; L += [[(c[0] + dx - .006 * (dy != 0) , c[1] + dy - .006 * (dx != 0) * 0), (c[0] + dx + .006 * (dy != 0), c[1] + dy)] for dx, dy in ((0, -.046), (0, .034))] + [[(c[0] + dx, c[1]), (c[0] + dx, c[1] + .012)] for dx in (-.024, .024)]; L += waves(w, .052, .0085, 4); d = far(x, y, L); d2 = far(x, y, [l for i in range(4) for l in fish((w / 2, .34 + .27 * i), .036)]); k = np.maximum(smooth(d, .0026, .0019), smooth(d2, .0017, .0011)); rim = np.maximum(smooth(abs(e - .0042), .0016, .0010), smooth(abs(e - .0082), .0008, .0004)); bar = np.maximum(smooth(abs(y - .028), .0016, .0010), smooth(abs(y - .076), .0012, .0007)); k = np.maximum(k, np.maximum(rim, bar)); return k, np.maximum(np.maximum(dome(d, .0026), dome(d2, .0017)), np.maximum(dome(e - .0042, .0016), np.maximum(dome(y - .028, .0016), dome(y - .076, .0012)))) * .0011, None


def cord(G):
    # The cincture: a hempen rope twice round where skin gives way to scale, tied before his left hip.
    out = []; hemp = stuff.gold(rope(.0085, .034), tint=.62, green=.1)
    def hem(t): r = stuff.cloth('4a3a24', '8a7048', weave=.0009, stain=.6)(t); r['H'] = r['H'] + (.5 + .5 * np.cos((t['x'] / t['w'] + t['y'] / .034) * 2 * pi * 3)) ** .55 * .0019; g = (.5 + .5 * np.cos((t['x'] / t['w'] + t['y'] / .034) * 2 * pi * 3)); r['col'] = r['col'] * (.62 + .38 * smooth(g, .02, .35))[:, None]; return r
    for i, z in enumerate((.462, .446)):
        a = np.linspace(0, 2 * pi, 41)[:-1]; p = []
        for b in a: d = np.array((sin(b), -cos(b), 0)); c = np.array((0, -.035, z - .010 * sin(b) ** 2 + .004 * i)); k = np.flatnonzero(abs(G.v[:, 2] - c[2]) < .007); w = G.v[k] - c; l = np.linalg.norm(w[:, :2], axis=1); hit = k[(w @ d > .985 * l) & (l < .22)]; r = np.linalg.norm(G.v[hit] - c, axis=1).max() if len(hit) else .15; p.append(c + d * (r + .0070))
        p = np.array(p); p = (np.roll(p, 1, 0) + 2 * p + np.roll(p, -1, 0)) / 4; m, s = tube(np.concatenate([p, p[:1]]), .0085, 8, closed=True); out.append(Part(f'cincture{i}', m, s, hem, 'Hips', same='cincture0' if i else None, dense=.7))
    k0 = p[4] + np.array((0, -.004, .008)); m, s = turned([(.004, -.016), (.0135, -.010), (.0165, 0), (.0135, .010), (.004, .016)], 10, k0, (1, .2, .3)); out.append(Part('knot', m, s, hem, 'Hips'))
    for i, (dx, l) in enumerate(((.006, .30), (-.012, .24))):
        q = curve([k0 + (dx * .5, -.004, -.006), k0 + (dx * 1.2, -.018, -.05), k0 + (dx * 1.6, -.022, -l * .55), k0 + (dx * 2.0, -.030, -l)], 9); m, s = tube(q, .0072, 6); out.append(Part(f'end{i}', m, s, hem, 'Cord', dense=.7)); m, s = turned([(.0078, .004), (.0120, -.004), (.0112, -.016), (.0135, -.040), (.0125, -.062)], 10, q[-1], (0, .08, 1)); out.append(Part(f'tassel{i}', m, s, tassel, 'Cord', same='tassel0' if i else None))
    return out
def tassel(t): r = stuff.cloth('4a3a24', '8a7048', weave=.0008)(t); k = np.sin(t['x'] / .0016 * pi) ** 2; r['H'] = r['H'] + k * .0006 * (t['y'] < t['h'] * .72); r['col'] = r['col'] * (.7 + .3 * k)[:, None]; return r


def rings(G):
    out = []; g = next(q[0] for q in G.locks if q[1] == 'beard' and abs(q[0][0][0]) < 1e-3)
    for i, t in enumerate((.70, .80)): k = int(t * 23); T = g[k + 1] - g[k]; m, s = turned([(.0130, -.0055), (.0148, -.0050), (.0156, 0), (.0148, .0050), (.0130, .0055)], 16, g[k], T); out.append(Part(f'beardring{i}', m, s, stuff.gold(lambda t: .0005 * dome(np.mod(t['x'], .006) - .003, .0020) * (abs(t['y'] - t['h'] / 2) < .0028)), 'Beard', same='beardring0' if i else None, dense=1.2))
    return out


def trident():
    # Stood on its butt along +Z at the origin, prongs in the X-Z plane. The three horns are the crab's own.
    out = []; L = 1.42; z = np.linspace(.10, L, 15); wood = dict(); m, s = tube(np.stack([z * 0, z * 0, z], 1), .0165 + .0012 * np.sin(z * 9), 10, up=(1, 0, 0)); out.append(Part('shaft', m, s, haft, 'Trident', dense=.8))
    for i, (h, r, k) in enumerate(((.115, .0205, 1.), (.40, .0200, .8), (.98, .0200, .8), (1.30, .0215, 1.), (1.385, .0235, 1.2))): m, s = turned([(r - .004, -.011 * k), (r, -.0085 * k), (r + .0026, -.003 * k), (r + .0026, .003 * k), (r, .0085 * k), (r - .004, .011 * k)], 14, (0, 0, h)); out.append(Part(f'collar{i}', m, s, stuff.iron, 'Trident', same='collar0' if i else None))
    m, s = turned([(.0008, 0), (.006, .035), (.0125, .085), (.0185, .105), (.0185, .122)], 10); out.append(Part('butt', m, s, stuff.iron, 'Trident'))
    # The socket: bronze gripping the roots of the horns, a dull stone in it.
    m, s = turned([(.0190, L - .05), (.0225, L - .030), (.0240, L), (.0300, L + .020), (.0360, L + .040), (.0335, L + .058), (.0240, L + .068)], 14); out.append(Part('socket', m, s, stuff.gold(socket, green=.8), 'Trident', dense=1.2))
    for sg in (1, -1): m, s = turned([(.0150, 0), (.0155, .006), (.0130, .010), (.0110, .008)], 12, (0, sg * .030, L + .036), (0, sg, .1)); out.append(Part(f'eyeset{sg}', m, s, stuff.gold(), 'Trident', same=None if sg > 0 else 'eyeset1')); m, s = turned([(.0116, .006), (.0100, .0125), (.0060, .0165), (.0006, .0180)], 12, (0, sg * .030, L + .036), (0, sg, .1)); out.append(Part(f'eyestone{sg}', m, s, stone, 'Trident', same=None if sg > 0 else 'eyestone1'))
    H = stuff.horn('170b07', '42200f', 'b09068', base=.42, tip=1.0, ring=.013); Hb = stuff.horn('42200f', '8a6038', 'c9b08a', base=.4, ring=.003); B = L + .045; mid = curve([(0, 0, B), (0, .004, B + .20), (0, .002, B + .42), (0, -.004, B + .62)], 17); r = np.interp(np.linspace(0, 1, 17), [0, .08, .5, .85, 1], [.0285, .0275, .0215, .0105, .0006]); m, s = tube(mid, r, 10, up=(1, 0, 0), squash=.86); out.append(Part('horn0', m, s, H, 'Trident', dense=1.1))
    for sg in (1, -1):
        c = curve([(sg * .012, 0, B - .010), (sg * .085, .004, B - .016), (sg * .150, .006, B + .040), (sg * .178, .004, B + .150), (sg * .170, 0, B + .300), (sg * .142, -.004, B + .470)], 20); r = np.interp(np.linspace(0, 1, 20), [0, .08, .45, .85, 1], [.0250, .0245, .0205, .0095, .0006]); m, s = tube(c, r, 10, up=(0, 1, 0), squash=.86); out.append(Part(f'horn{sg}', m, s, H, 'Trident', same=None if sg > 0 else 'horn1', dense=1.1))
        for j, (k, l, w) in enumerate(((16, .070, .0085), (10, .055, .0100), (5, .062, .0120))): d = c[k + 1] - c[k]; d /= np.linalg.norm(d); o = np.array((sg * (-1 if j == 0 else 1), 0, 0)); o = o - d * (o @ d); o /= np.linalg.norm(o); e = d * -.75 + o * .9; m, s = tube(curve([c[k] + o * .004, c[k] + e * l * .55 + o * .004, c[k] + e * l * .85 + d * -.012], 7), np.interp(np.linspace(0, 1, 7), [0, .3, 1], [w, w * .72, .0005]), 7, up=(0, 1, 0)); out.append(Part(f'barb{sg}{j}', m, s, Hb, 'Trident', dense=1.5, same='barb10' if (sg, j) != (1, 0) else None))
        e = np.array((sg * .8, 0, -.8)); m, s = tube(curve([(0, 0, B + .520) + np.array((sg * .004, 0, 0)), (sg * .030, 0, B + .492), (sg * .040, 0, B + .462)], 7), np.interp(np.linspace(0, 1, 7), [0, .3, 1], [.0085, .0062, .0005]), 7, up=(0, 1, 0)); out.append(Part(f'point{sg}', m, s, Hb, 'Trident', same='barb10'))
    return out
def haft(t):
    # Bog oak, black with age; a grip of tarred line wound round the middle.
    q = t['q'] * np.array((1, .06, 1), np.float32); g = fbm(q, 260., 5, .6); l = fbm(t['q'], 9., 5, .55); col = ramp(.5 + .6 * g + .2 * l, (0., '120c09'), (1., '35241a')); H = .00035 * g; rough = .58 + .14 * l; y = t['y'] + .10; grip = smooth(y, .52, .523) * smooth(y, .905, .902); u = np.mod((y + t['x'] / t['w'] * .0062) / .0062, 1); c = dome(u - .5, .5); col = mix(col, ramp(.35 + .5 * c + .4 * fbm(t['q'], 90., 4), (0., '17110c'), (1., '4b3a28')), grip); return dict(col=col, rough=rough * (1 - grip) + .74 * grip, H=H * (1 - grip) + grip * c * .0017)
def socket(t): x, y, w, h = t['x'], t['y'], t['w'], t['h']; d = far(x, y, waves(w, h * .30, .0070, 7)); return (dome(d, .0014) * .0010 + .0009 * dome(y - h * .10, .0022) + .0009 * dome(y - h * .52, .0024)).astype(np.float32)
def stone(t): a = fbm(t['P'].astype(np.float32), 120., 5, .6); return dict(col=ramp(.5 + .7 * a, (0., '04100f'), (1., '0f3a34')), rough=np.full(len(a), .13, np.float32) + .05 * a, metal=0.)


def crown(G): return mitre() + chain(G) + stole(G) + cord(G) + rings(G)
