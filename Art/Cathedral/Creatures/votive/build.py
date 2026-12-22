# The Votive: a drifting light. A bell of sea-glass flesh hung with cut lights like a sanctuary lamp, a flame-coloured heart, arms of
# lace and stinging threads that stream under it. It hangs in the air as it would in the sea. Its middle is at the root's height
# plus 'aloft' in the game; here the bell's crown is at z 1.72.   python3 build.py [scale] [views] | export <folder>
import sys, os
OWN = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, os.path.join(OWN, '..'))
from maker import *
from maker import _named
from kit import tube, turned, grid, slab, Part, Mesh, curve, ramp01, moved, fuse
import stuff
from stuff import dome
from noise import *
from math import *
Z = 1.40                                    # where the bell's middle hangs
R = {}
def bone(k, a, t, up=''): R[k] = (np.asarray(a, float), np.asarray(t, float), up)
bone('Root', (0, 0, 0), (0, .2, 0)); bone('Body', (0, 0, Z), (0, 0, Z + .2), 'Root'); bone('Bell', (0, 0, Z), (0, 0, Z + .30), 'Body'); bone('Lamp', (0, 0, Z - .02), (0, 0, Z + .10), 'Bell')
PETALS = 8                                  # the rim opens and shuts on eight bones
for i in range(PETALS): a = 2 * pi * i / PETALS; d = np.array((cos(a), sin(a), 0)); bone(f'Rim{i}', d * .235 + (0, 0, Z + .02), d * .285 + (0, 0, Z - .16), 'Bell')
bone('FootL', (0, 0, 0), (0, .1, 0), 'Root'); bone('FootR', (0, 0, 0), (0, .1, 0), 'Root')
BELL = [(.004, .315), (.060, .310), (.120, .290), (.178, .250), (.222, .195), (.252, .125), (.268, .050), (.276, -.030), (.282, -.095), (.292, -.140)]


def flesh_(t):
    # Clear flesh over a light, drawn as a chapel's lantern is: sixteen panes between ribs, each a pointed light of deep glass with a small round one
    # above it, veins branching down over them, the rim left clear and thin.
    x, y, w, h = t['x'], t['y'], t['w'], t['h']; r = 1 - y / h; u = x / w * 16; k = np.floor(u); f = abs(u - k - .5); P = t['P'].astype(np.float32); n1, n2 = fbm(P, 9., 5, .55), fbm(P + 4, 38., 4, .6)
    half = .34 * np.sqrt(np.clip((r - .30) / .20, 0, 1)) * (1 - np.clip((r - .74) / .07, 0, 1) ** 2) ** .5; d = (half - f) * np.where((r > .30) & (r < .81), 1, -1); pane = smooth(d, .0, .035) * (half > .02); lead = smooth(abs(d - .012), .030, .014) * (r > .29) * (r < .82); eye_ = np.hypot(f / .115, (r - .215) / .040); oculus = smooth(eye_, 1., .86); lead = np.maximum(lead, smooth(abs(eye_ - 1.06), .16, .08))
    rib = smooth(f, .455, .488); g = abs(f - .20 - .10 * np.sin(r * 21 + k)); vein = smooth(g, .014, .004) * ramp01(r, .34, .44) * (.4 + .6 * smooth(n1, -.2, .3)); pal = np.array([srgb(q) for q in ('0d4f9c', '9c1420', '0b6a50', 'a8600e')])[k.astype(int) % 4]; pal2 = np.array([srgb(q) for q in ('b0701a', '0d4f9c', '9c1420', '0b7a5a')])[k.astype(int) % 4]
    base = ramp(np.clip(r + .22 * n1, 0, 1), (0., '0c2e34'), (.5, '1b5257'), (.86, '3f8a86'), (1., 'a8d6c4')); lit = np.exp(-(f / .24) ** 2) * (.55 + .45 * np.cos((r - .56) * 4)); glass = pal * (.55 + .75 * lit + .25 * n1)[:, None]; col = mix(base, glass, pane); col = mix(col, pal2 * (1 + .3 * n1)[:, None], oculus); col = mix(col, srgb('0a1a1c')[None], lead * .9); col = mix(col, srgb('8c7a4a')[None], rib * .8); col = mix(col, srgb('ffb890')[None], vein * .35 * (1 - lead))
    glow = base * (.05 + .10 * r ** 3)[:, None] + pal * (pane * (1 - lead) * (.20 + .75 * lit))[:, None] + pal2 * (oculus * .6)[:, None] + srgb('ffa868')[None] * (vein * .10)[:, None] + srgb('9fe6d0')[None] * (smooth(r, .93, .99) * .32)[:, None]
    return dict(col=col, rough=np.clip(.15 + .10 * n2 + .25 * rib, .06, .6), metal=rib * .6, H=.0040 * rib + .0018 * lead + .0020 * pane + .0008 * vein + .0006 * n2, glow=np.clip(glow, 0, 6))
def under(t): r = t['y'] / t['h']; P = t['P'].astype(np.float32); a = fbm(P, 14., 5, .6); c = ramp(np.clip(r + .2 * a, 0, 1), (0., 'e8a860'), (.5, '3f6a60'), (1., '12363a')); return dict(col=c, rough=.3 + .1 * a, H=.002 * a, glow=c * (.7 * (1 - r) ** 2 + .05)[:, None])
def heart(t): P = t['P'].astype(np.float32); a = fbm(P + 2, 22., 5, .6); c = ramp(np.clip(.5 + .8 * a, 0, 1), (0., 'c04818'), (.5, 'ffa040'), (1., 'fff0c0')); return dict(col=c, rough=np.full(len(a), .5), H=.003 * a, glow=c * 3.6)
def lace(t): x, y, w, h = t['x'], t['y'], t['w'], t['h']; l = y / h; a = fbm(t['q'], 60., 5, .6); e = np.minimum(x, w - x) / w; c = ramp(np.clip(l + .3 * a, 0, 1), (0., '8a3420'), (.4, 'b8745c'), (1., 'c8dccc')); frill = smooth(e, .16, .05); return dict(col=mix(c, srgb('dcecd8')[None], frill * .5), rough=.3 + .1 * a, H=.002 * a + .001 * np.sin(y / .012 * 2 * pi), glow=c * (.16 * (1 - l) + .08 * frill)[:, None])
def thread(t): l = t['y'] / t['h']; b = smooth(np.sin(t['y'] / .034 * 2 * pi), .2, .8); c = mix(ramp(l, (0., '5aa8a0'), (1., 'b6ecdc')), srgb('ffd890')[None], b * .7); return dict(col=c, rough=np.full(len(l), .25), H=.0006 * b, glow=c * (.10 + .5 * b)[:, None])


def votive():
    out = []; bz = lambda p: np.asarray(p, float) + (0, 0, Z); sides = 48; a = np.arange(sides) * 2 * pi / sides
    def rim_share(p, B, ix):
        # The skirt of the bell goes with the eight rim bones, the crown with the bell.
        low = np.clip((Z + .10 - p[:, 2]) / .20, 0, 1); low = low * low * (3 - 2 * low); an = np.mod(np.arctan2(p[:, 1], p[:, 0]) / (2 * pi) * PETALS, PETALS); i = np.floor(an).astype(int); f = an - i; w = np.zeros((len(p), len(ix)), np.float32); r = np.arange(len(p)); w[:, ix['Bell']] = 1 - low; np.add.at(w, (r, np.array([ix[f'Rim{q % PETALS}'] for q in range(PETALS + 1)])[i]), low * (1 - f)); np.add.at(w, (r, np.array([ix[f'Rim{q % PETALS}'] for q in range(PETALS + 2)])[i + 1]), low * f); return w
    prof = curve([(r, h, 0) for r, h in BELL], 22)[:, :2]; P = np.zeros((len(prof), sides, 3))
    for i, (r, h) in enumerate(prof): u = i / (len(prof) - 1); lobe = 1 + .030 * np.cos(a * 16) * ramp01(u, .25, .9) + .020 * np.cos(a * 8 + 1) * u; P[i] = np.stack([np.cos(a) * r * lobe, np.sin(a) * r * lobe, np.full(sides, h) - .020 * np.cos(a * 16) * ramp01(u, .8, 1.) + Z], 1)
    P = P[::-1]; m, s = grid(P, None, None, True); m = Mesh(m.v, m.f[:, ::-1], m.t, m.ft[:, ::-1]) if m.n[len(m.v) // 2] @ (m.v[len(m.v) // 2] - bz((0, 0, 0))) < 0 else m; out.append(Part('bell', m, s, flesh_, rim_share, dense=1.6))
    Q_ = P.copy(); c0 = np.array((0, 0, Z + .02)); Q_ = c0 + (Q_ - c0) * np.linspace(.985, .82, len(Q_))[:, None, None]; m, s = grid(Q_, None, None, True); m = Mesh(m.v, m.f[:, ::-1], m.t, m.ft[:, ::-1]) if m.n[len(m.v) // 2] @ (m.v[len(m.v) // 2] - bz((0, 0, 0))) > 0 else m; out.append(Part('lining', m, s, under, rim_share, dense=.5))
    # Its heart: a knot of light on a stalk from the crown, held in four claws as a lamp is in its cradle.
    m, s = turned([(.002, .150), (.034, .140), (.060, .112), (.074, .070), (.078, .020), (.068, -.030), (.046, -.070), (.020, -.095), (.002, -.105)][::-1], 18, bz((0, 0, 0))); out.append(Part('heart', m, s, heart, 'Lamp', dense=1.)); g = stuff.gold(None, green=.5)
    for i in range(4): q = pi / 4 + i * pi / 2; d = np.array((cos(q), sin(q), 0)); m, s = tube(curve([bz(d * .012 + (0, 0, .285)), bz(d * .075 + (0, 0, .20)), bz(d * .095 + (0, 0, .05)), bz(d * .074 + (0, 0, -.075)), bz(d * .030 + (0, 0, -.125))], 11), [.010, .009, .008, .0075, .007, .007, .007, .0065, .006, .005, .003], 6); out.append(Part(f'cradle{i}', m, s, g, 'Lamp', same='cradle0' if i else None, dense=.9))
    m, s = turned([(.002, -.150), (.010, -.146), (.016, -.130), (.010, -.112), (.030, -.104), (.036, -.092), (.012, -.080)], 12, bz((0, 0, 0))); out.append(Part('drop', m, s, g, 'Lamp', dense=.9)); m, s = turned([(.002, .372), (.016, .366), (.010, .350), (.030, .336), (.052, .318), (.040, .300)][::-1], 14, bz((0, 0, 0))); out.append(Part('finial', m, s, g, 'Bell', dense=.9))
    # Four arms of lace, and twelve threads round the rim: all of them swing (TideSway).
    for i in range(4):
        q = i * pi / 2 + .3; d = np.array((cos(q), sin(q), 0)); sd = np.array((-sin(q), cos(q), 0)); n = 4; pts = [bz(d * (.055 + .030 * j / n) + (0, 0, -.06 - .155 * j)) for j in range(n + 1)]
        for j in range(n): bone(f'Sway_Lace{i}_{j}', pts[j], pts[j + 1], f'Sway_Lace{i}_{j - 1}' if j else 'Lamp')
        bone(f'SwayEnd_Lace{i}', pts[n], pts[n] + (0, 0, -.05), f'Sway_Lace{i}_{n - 1}'); L = curve(pts, 21); wd = .045 * np.interp(np.linspace(0, 1, 21), [0, .15, .6, 1], [.6, 1, .8, .15]); ph = np.linspace(0, 21, 21); G = np.stack([L + sd * (wd * e)[:, None] + d * (.020 * e * np.sin(ph * 1.3 + e) * (abs(e) ** 1.5))[:, None] for e in (-1, -.5, 0, .5, 1)], 1); m, s = slab(G, .004); out.append(Part(f'lace{i}', m, s, lace, along([f'Sway_Lace{i}_{j}' for j in range(n)]), same='lace0' if i else None, dense=.8))
    for i in range(12):
        q = 2 * pi * (i + .5) / 12; d = np.array((cos(q), sin(q), 0)); n = 5; l = (.74, .58, .88)[i % 3]; pts = [bz(d * (.272 + .012 * j) + (0, 0, -.125 - l * j / n)) for j in range(n + 1)]; up = f'Rim{int(round(q / (2 * pi) * PETALS)) % PETALS}'
        for j in range(n): bone(f'Sway_Thread{i}_{j}', pts[j], pts[j + 1], f'Sway_Thread{i}_{j - 1}' if j else up)
        bone(f'SwayEnd_Thread{i}', pts[n], pts[n] + (0, 0, -.05), f'Sway_Thread{i}_{n - 1}'); m, s = tube(curve(pts, 16), np.interp(np.linspace(0, 1, 16), [0, .1, 1], [.0085, .0055, .0016]), 5); out.append(Part(f'thread{i}', m, s, thread, along([f'Sway_Thread{i}_{j}' for j in range(n)]), same='thread0' if i else None, dense=.6))
    order = [k for k in R if not k.startswith('Sway')] + [k for k in R if k.startswith('Sway')]; return Creature('Votive', {k: R[k] for k in order}, {'Glass': (out, 1024)})
make = votive; SEE = ((-1.5, -2.6, 1.5), (0, 0, 1.15), 1.7)
VIEWS = dict(three=((-1.5, -2.6, 2.0), (0, 0, 1.12), (800, 900), 1.5), low=((-1.2, -2.4, .4), (0, 0, 1.18), (800, 900), 1.5), close=((-1., -2., 1.75), (0, 0, 1.42), (900, 900), .85))
def shots(C, names, out, P=None, ss=1, shadows=1024, **k): L = C.look(P); cv2.imwrite(out, np.concatenate([cv2.resize(im, (int(im.shape[1] * 760 / im.shape[0]), 760)) for im in (studio(L, e, a, res=r, ortho=o, ss=ss, shadows=shadows, **k) for e, a, r, o in (VIEWS[n] for n in names.split(',')))], 1))
if __name__ == '__main__' and sys.argv[1:2] == ['export']: C = votive(); C.paint(); C.export(sys.argv[2], extra=dict(guards=[]))
elif __name__ == '__main__':
    T = time.time(); C = votive(); print(C.count(), flush=True); C.paint(float(sys.argv[1]) if len(sys.argv) > 1 else 1.); shots(C, sys.argv[2] if len(sys.argv) > 2 else 'three,low,close', '/tmp/votive.png'); print('seen', round(time.time() - T, 1))
