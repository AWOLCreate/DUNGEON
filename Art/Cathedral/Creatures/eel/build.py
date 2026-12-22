# The Sluice Eel: three metres and a quarter of it, as thick as a thigh, black-green over a belly like old wax. It has worn an iron
# collar since it was small enough to go through the ring, and drags what is left of the chain. It faces -Y, its belly just off the floor.
#   python3 build.py [scale] [views] | export <folder>
import sys, os
OWN = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, os.path.join(OWN, '..'))
from maker import *
from maker import _named
from kit import tube, turned, grid, slab, Part, Mesh, curve, ramp01
import stuff
from stuff import dome
from noise import *
from math import *
from scipy.interpolate import PchipInterpolator
R = {}
def bone(k, a, t, up=''): R[k] = (np.asarray(a, float), np.asarray(t, float), up)
N = 9; Y0, Y1 = -.45, 2.12; H = .30                 # the coils: where the first begins and the last ends, and how high the back's middle line lies
bone('Root', (0, 0, 0), (0, .2, 0)); bone('Body', (0, Y0, H), (0, Y0 - .2, H), 'Root'); bone('Neck', (0, Y0, H), (0, -.74, H + .03), 'Body'); bone('Skull', (0, -.74, H + .03), (0, -1.02, H + .035), 'Neck'); bone('Jaw', (0, -.77, H - .015), (0, -1.10, H - .040), 'Skull'); bone('Snout', (0, -1.13, H + .02), (0, -1.21, H + .015), 'Skull')
for i in range(N): bone(f'Coil{i}', (0, Y0 + (Y1 - Y0) * i / N, H), (0, Y0 + (Y1 - Y0) * (i + 1) / N, H), f'Coil{i - 1}' if i else 'Body')
for s, k in ((-1, 'R'), (1, 'L')): bone('Fin' + k, (s * .115, -.40, H - .03), (s * .30, -.24, H - .05), 'Coil0'); bone('Foot' + k, (s * .1, 0, 0), (s * .1, -.1, 0), 'Root')
CHAIN = ['Neck'] + [f'Coil{i}' for i in range(N)]
# Half width, half height above and below, along y.
YS = np.array((-.86, -.74, -.60, -.45, -.20, .15, .60, 1.05, 1.45, 1.80, 2.05, 2.24)); W = PchipInterpolator(YS, (.108, .118, .126, .134, .150, .156, .146, .124, .096, .064, .034, .006)); U = PchipInterpolator(YS, (.090, .108, .124, .140, .160, .168, .160, .142, .118, .086, .054, .012)); D = PchipInterpolator(YS, (.086, .100, .116, .136, .160, .166, .154, .132, .106, .076, .046, .010))


def hide(t):
    # Its skin: mottled black-green going to wax underneath, a line of cold lights down each side, old scars, slime that takes the light.
    P = t['P'].astype(np.float32); x, y, z = P[:, 0], P[:, 1], P[:, 2] - H; n = t['N']; a, b, c = fbm(P * np.array((1.6, 1, 1.6), np.float32), 5., 6, .6), fbm(P + 3, 21., 5, .58), fbm(P + 7, 95., 3, .55); f1, _ = cells(P * np.array((1, .62, 1), np.float32), 26., .9); spot = smooth(f1, .40, .18) * smooth(a, -.25, .15)
    belly = smooth(-n[:, 2] * .72 - z * 1.8 + .22 * a, .10, .52); top_ = ramp(np.clip(.5 + .55 * a + .2 * b, 0, 1), (0., '070c0c'), (.45, '111f1b'), (.8, '243528'), (1., '3c4a30')); col = mix(top_, srgb('66693f')[None], spot * .50); col = mix(col, ramp(np.clip(.5 + .5 * b, 0, 1), (0., '8c7e5a'), (1., 'cfc19a')), belly); col = mix(col, srgb('30241c')[None], smooth(abs(fbm(P + 30, 3.1, 4, .5)), .035, .0) * belly * .6)
    th = np.arctan2(z, abs(x)); k = np.floor(y / .092); q = y / .092 - k - .5; side = np.exp(-((th - .10) / .16) ** 2); lights = smooth(np.hypot(q / .15, (th - .10) / .105), 1.05, .6) * (y > -.30) * (y < 1.95) * (.25 + .75 * rnd(k, 3)); col = mix(col, srgb('9fe8f0')[None], lights * .8)
    s1 = smooth(fbm(P * np.array((5, .5, 5), np.float32) + 17, 6., 4, .5), .36, .46) * smooth(fbm(P + 50, 1.6, 3), .06, .22); col = mix(col, srgb('5d5a48')[None], s1 * .40); fold = np.sin(y / .034 * 2 * pi + 2.2 * a) * belly * .5
    return dict(col=col, rough=np.clip(.20 + .12 * b + .10 * belly + .2 * s1, .08, .6), H=.0014 * b + .0005 * c + .0022 * spot * .5 + .0014 * fold - .0016 * s1 + .0022 * lights, glow=srgb('58d8ff')[None] * (lights * 1.5)[:, None])
def finskin(t):
    # Thin web over rays, torn at the edge.
    x, y, w, h = t['x'], t['y'], t['w'], t['h']; r = y / h; a = fbm(t['q'], 26., 5, .6); ray = abs(np.sin(x / .020 * pi)); c = ramp(np.clip(r + .3 * a, 0, 1), (0., '14241c'), (.6, '3c4a2c'), (1., '8a5a30')); return dict(col=mix(c, srgb('b88a50')[None], smooth(ray, .3, .0) * .5), rough=.28 + .1 * a, H=.0012 * (1 - ray))
def gum(t): a = fbm(t['P'].astype(np.float32), 30., 4, .6); return dict(col=ramp(.5 + .6 * a, (0., '4a1620'), (1., 'b05a60')), rough=.16 + .1 * a, H=.001 * a)
def slit(t): r = abs(t['y'] / t['h'] - .5) * 2; return dict(col=ramp(np.clip(r, 0, 1), (0., '1c0608'), (.6, '3c1a18'), (1., '26301f')), rough=np.full(len(r), .25), H=0 * r)
def tooth(t): l = t['y'] / t['h']; return dict(col=ramp(l, (0., '8a7a58'), (1., 'f0ead2')), rough=np.full(len(l), .18), H=0 * l)
def eye(t): r = np.clip(1 - t['y'] / t['h'], 0, 1); a = fbm(t['q'], 90., 4); return dict(col=ramp(np.clip(r + .15 * a, 0, 1), (0., '05080a'), (.22, '0a1a1c'), (.30, 'b8d8c8'), (.55, '6a9a90'), (1., '26322c')), rough=np.full(len(r), .05), glow=srgb('8fe8d8')[None] * (smooth(abs(r - .36), .12, .02) * .8)[:, None])


def ring(y, w, u, d, n, sq=.86): a = np.arange(n) * 2 * pi / n; c, s = np.cos(a), np.sin(a); return np.stack([w * np.sign(s) * abs(s) ** sq, np.full(n, y), H + np.where(c > 0, u * abs(c) ** sq, -d * abs(c) ** sq)], 1)
def body():
    out = []; n = 28; ys = np.concatenate([np.linspace(-.80, -.45, 10), np.linspace(-.45, 2.12, 58)[1:], [2.18, 2.235]]); P = np.stack([ring(y, float(W(y)), float(U(y)), float(D(y)), n, .92 if y > 0 else .88) for y in ys]); m, s = grid(P, None, None, True); flip = m.n[n * 20][2] < 0; m = Mesh(m.v, m.f[:, ::-1], m.t, m.ft[:, ::-1]) if flip else m
    out.append(Part('hide', m, s, hide, along(CHAIN, 1.0), dense=1.2))
    # One fin the whole way round the tail: up from behind the head, over the point, back underneath.
    ys = np.linspace(-.30, 2.22, 74); up = np.interp(ys, [-.30, -.1, .6, 1.4, 1.9, 2.22], [.005, .070, .105, .120, .125, .10]); tear = .5 + .5 * np.sin(ys * 61) * np.sin(ys * 23 + 1); lo = np.interp(ys, [-.30, .45, .7, 1.5, 2.0, 2.22], [0, .0, .060, .095, .105, .09])
    for nm, hh, sg, y0 in (('dorsal', up, 1, 0), ('ventral', lo, -1, 24)):
        q = ys[y0:]; base = np.stack([.004 * np.sin(q * 40), q, H + sg * (np.array([float((U if sg > 0 else D)(min(v, 2.2))) for v in q]) - .012)], 1); g = np.stack([base + (0, 0, 0)] + [base + np.stack([.010 * np.sin(q * 34 + k * 2) * k, .05 * k * np.ones(len(q)), sg * hh[y0:] * k * (1 - .22 * tear[y0:] * k)], 1) for k in (.35, .7, 1.)]); m, s = slab(g, .004); out.append(Part(nm, m, s, finskin, along(CHAIN, 1.0), dense=.75))
    for sg, k in ((-1, 'R'), (1, 'L')):
        a = R['Fin' + k][0]; rows = []
        for i, r in enumerate(np.linspace(0, 1, 7)): th = np.linspace(-.55, .75, 9); l = r * (.20 + .05 * np.cos(th * 2.2)) * (1 - .10 * (np.arange(9) % 2) * (r > .9)); rows.append(a + np.stack([sg * np.cos(th * .8) * l * .80, np.sin(th) * l + .30 * l + .02, -.10 * l + .02 * np.sin(th * 5) * r], 1))
        m, s = slab(np.array(rows), .006); out.append(Part('fin' + k, m, s, finskin, near('Fin' + k, 'Coil0', sigma=.03), same='finR' if k == 'L' else None, dense=.8))
    return out
def head():
    out = []; n = 30; sk = np.array([(-.70, .116, .118, .050), (-.76, .121, .134, .030), (-.83, .119, .140, .012), (-.91, .108, .128, .004), (-.98, .093, .104, .002), (-1.05, .076, .078, .002), (-1.105, .058, .058, .004), (-1.145, .034, .036, .004), (-1.162, .010, .012, .002)])
    # The skull: brow ridges over the eyes, a long flat snout, nostrils in little tubes; its under side is the roof of the mouth.
    yy = np.linspace(sk[0, 0], sk[-1, 0], 25); c = [PchipInterpolator(sk[::-1, 0], sk[::-1, i]) for i in (1, 2, 3)]; P = np.stack([ring(y, float(c[0](y)), float(c[1](y)), float(c[2](y)), n, .84) + (0, 0, .03 * (-.70 - y) * 0 + .015) for y in yy]); q = P.reshape(-1, 3); e = np.exp(-(((q[:, 1] + .935) / .050) ** 2 + ((abs(q[:, 0]) - .076) / .035) ** 2 + ((q[:, 2] - H - .108) / .040) ** 2)); q[:, 2] += .020 * e; q[:, 0] += np.sign(q[:, 0]) * .010 * e; m, s = grid(P, None, None, True); m = Mesh(m.v, m.f[:, ::-1], m.t, m.ft[:, ::-1]) if m.n[n * 8][2] < 0 else m; out.append(Part('skull', m, s, hide, near('Skull', 'Neck', sigma=.05), dense=2.0))
    # The jaw: a deep scoop with the throat running back out of it.
    jw = np.array([(-.70, .114, .035, .108), (-.77, .115, .010, .102), (-.86, .106, .004, .090), (-.95, .092, .003, .072), (-1.03, .074, .003, .054), (-1.095, .052, .006, .038), (-1.135, .026, .008, .022), (-1.148, .008, .004, .008)]); yy = np.linspace(jw[0, 0], jw[-1, 0], 21); c = [PchipInterpolator(jw[::-1, 0], jw[::-1, i]) for i in (1, 2, 3)]; P = np.stack([ring(y, float(c[0](y)), float(c[1](y)), float(c[2](y)), n, .84) - (0, 0, .004) for y in yy]); m, s = grid(P, None, None, True); m = Mesh(m.v, m.f[:, ::-1], m.t, m.ft[:, ::-1]) if m.n[n * 8][2] < 0 else m; out.append(Part('jaw', m, s, hide, near('Jaw', 'Neck', sigma=.05), dense=2.0))
    for nm, z, b, sg in (('palate', H + .012, 'Skull', -1), ('floor', H + .000, 'Jaw', 1)):
        ys = np.linspace(-.74, -1.125, 12); P = np.stack([np.stack([np.linspace(-1, 1, 9) * float(np.interp(-y, [.74, .88, 1.02, 1.125], [.094, .090, .066, .026])), np.full(9, y), z + sg * -.010 * np.sqrt(np.clip(1 - np.linspace(-1, 1, 9) ** 2, 0, 1))], 1) for y in ys]); m, s = grid(P); m = Mesh(m.v, m.f[:, ::-1], m.t, m.ft[:, ::-1]) if m.n[50][2] * sg < 0 else m; out.append(Part(nm, m, s, gum, b, dense=.7))
    m, s = tube(curve([(0, -.76, H - .004), (0, -.90, H + .008), (0, -1.01, H - .002)], 9), [.040, .042, .040, .036, .032, .028, .022, .014, .004], 9, up=(0, 0, 1), squash=1.5); out.append(Part('tongue', m, s, gum, 'Jaw', dense=.6)); one = None
    for sg, k in ((-1, 'R'), (1, 'L')):
        for up_, b, cnt in ((1, 'Skull', 13), (0, 'Jaw', 12)):
            for i in range(cnt):
                y = -.80 - .318 * (i + .5 * (1 - up_)) / (cnt - 1) * (1. if up_ else .97); w = float(np.interp(-y, [.80, .91, 1.03, 1.09, 1.125], [.097, .092, .067, .046, .026])) - (0 if up_ else .006); l = (.026, .040, .030)[i % 3] * (1.15 if i > cnt - 4 else 1); p = np.array((sg * w, y, H + (.016 if up_ else -.002))); d = np.array((sg * .12, .18, -1. if up_ else 1.)); m, s = tube([p - d * .008, p + d * l * .5 + (0, .004, 0), p + d * l + (0, .012, 0)], [.0066, .0046, .0006], 6, up=(1, 0, 0)); nm = f'tooth{k}{up_}{i}'; out.append(Part(nm, m, s, tooth, b, same=one, dense=.9)); one = one or nm
        # Eyes low and forward, filmed over.
        p = np.array((sg * .082, -.945, H + .088)); d = np.array((sg * .88, -.30, .42)); r = .024; m, s = turned([(r * 1.02, -r * .5), (r, 0), (r * .86, r * .42), (r * .52, r * .74), (r * .22, r * .86), (.0008, r * .90)], 16, p, d); out.append(Part('eye' + k, m, s, eye, 'Skull', same='eyeR' if k == 'L' else None, dense=2.)); m, s = tube([p + d * r * .10 + r * 1.22 * (np.array((0, 0, 1.)) * cos(a) + np.cross(d / np.linalg.norm(d), (0, 0, 1.)) * sin(a)) for a in np.linspace(0, 2 * pi, 17)[:-1]], r * .26, 6, closed=True); out.append(Part('lid' + k, m, s, hide, 'Skull', same='lidR' if k == 'L' else None, dense=1.))
        m, s = tube([(sg * .026, -1.105, H + .056), (sg * .031, -1.124, H + .070), (sg * .035, -1.137, H + .083)], [.008, .007, .005], 7); out.append(Part('nostril' + k, m, s, hide, 'Skull', same='nostrilR' if k == 'L' else None, dense=1.)); g = np.stack([np.stack([np.full(6, sg * (float(W(-.56)) + .0035 * sin(pi * q) - .003)), -.56 + .016 * (q - .5) + .010 * np.cos(np.linspace(-1.4, 1.4, 6)), H - .045 + np.linspace(-.036, .030, 6)], 1) for q in (0, .33, .66, 1)]); m, s = slab(g, .005); out.append(Part('gill' + k, m, s, slit, 'Neck', same='gillR' if k == 'L' else None, dense=.7))
    return out
def iron():
    # The collar, grown into the neck, and the links that still hang from it (they swing: TideSway).
    out = []; n = 26; P = []; y0 = -.36
    for dy, k in ((-.034, 1.03), (-.036, 1.13), (-.020, 1.17), (.020, 1.17), (.036, 1.13), (.034, 1.03)): q = ring(y0 + dy, float(W(y0)) * k, float(U(y0)) * k, float(D(y0)) * k, n, .92); P.append(q)
    m, s = grid(np.array(P), None, None, True); m = Mesh(m.v, m.f[:, ::-1], m.t, m.ft[:, ::-1]) if m.n[n * 2][2] < 0 else m; out.append(Part('collar', m, s, stuff.iron, 'Coil0', dense=1.)); p = np.array((0, y0, H - float(D(y0)) * 1.16)); m, s = tube([p + (.026 * cos(a), 0, -.018 + .030 * sin(a)) for a in np.linspace(0, 2 * pi, 13)[:-1]], .008, 6, closed=True, up=(0, 1, 0)); out.append(Part('staple', m, s, stuff.iron, 'Coil0', dense=.8)); L = [p + np.array((0, .062 * i, -.040 - .010 * i)) for i in range(6)]
    for j in range(5): bone(f'Sway_Chain_{j}', L[j], L[j + 1], f'Sway_Chain_{j - 1}' if j else 'Coil0')
    bone('SwayEnd_Chain', L[5], L[5] + (0, .04, 0), 'Sway_Chain_4')
    for j in range(5):
        a, b = L[j], L[j + 1]; c = (a + b) / 2; d = (b - a) / np.linalg.norm(b - a); u = np.array((1., 0, 0)) if j % 2 else np.cross(d, (1., 0, 0)); m, s = tube([c + d * .042 * cos(q) + u * .020 * sin(q) for q in np.linspace(0, 2 * pi, 15)[:-1]], .0085, 6, closed=True, up=np.cross(d, u)); out.append(Part(f'link{j}', m, s, stuff.iron, f'Sway_Chain_{j}', same='link0' if j else None, dense=.8))
    return out
def eel():
    parts = body() + head() + iron(); order = [k for k in R if not k.startswith('Sway')] + [k for k in R if k.startswith('Sway')]; return Creature('SluiceEel', {k: R[k] for k in order}, {'Skin': (parts, 2048)})
make = eel; SEE = ((-3.4, -3.4, 2.4), (0, .45, .35), 3.6)
VIEWS = dict(three=((-3.2, -3.4, 1.9), (0, .50, .30), (1300, 760), 2.6), head=((-1.5, -2.4, .75), (0, -.92, .32), (900, 760), .72), side=((-5, .5, .8), (0, .5, .3), (1500, 500), 3.6))
def shots(C, names, out, P=None, ss=1, shadows=1536, **k): L = C.look(P); cv2.imwrite(out, np.concatenate([cv2.resize(im, (int(im.shape[1] * 700 / im.shape[0]), 700)) for im in (studio(L, e, a, res=r, ortho=o, ss=ss, shadows=shadows, **k) for e, a, r, o in (VIEWS[n] for n in names.split(',')))], 1))
if __name__ == '__main__' and sys.argv[1:2] == ['export']: C = eel(); C.paint(); C.export(sys.argv[2], extra=dict(guards=[]))
elif __name__ == '__main__':
    T = time.time(); C = eel(); print(C.count(), flush=True); C.paint(float(sys.argv[1]) if len(sys.argv) > 1 else .5); shots(C, sys.argv[2] if len(sys.argv) > 2 else 'three,head', '/tmp/eel.png'); print('seen', round(time.time() - T, 1))
