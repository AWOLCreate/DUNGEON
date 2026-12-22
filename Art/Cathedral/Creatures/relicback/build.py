# The Relicback: a hermit crab, young of the thing in the High Altar, that has taken a ciborium for a shell.
#   python3 build.py [scale of the textures] [views]      a look at it
#   python3 build.py export <folder>                       its textures and body file (then ../toengine.py)
import sys, os
OWN = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, os.path.join(OWN, '..')); sys.path.insert(0, os.path.join(OWN, '..', 'crab'))
from maker import *
from maker import _named
import importlib.util
def _own(name): s = importlib.util.spec_from_file_location('relic_' + name, os.path.join(OWN, name + '.py')); m = importlib.util.module_from_spec(s); s.loader.exec_module(m); return m
fr = _own('frame')
_keep = sys.modules.get('frame'); _c = importlib.util.spec_from_file_location('frame', os.path.join(OWN, '..', 'crab', 'frame.py')); sys.modules['frame'] = importlib.util.module_from_spec(_c); _c.loader.exec_module(sys.modules['frame'])
import shell
from shell import swept, tubed, spine, shellmat, hide, eyeball, tube, turned, grid, slab, Part, Mesh, curve, ramp01, stuff, smooth, fbm, cells, ramp, srgb, mix, dome, sd_seg, rnd
from math import *
S = fr.S


def fine(mat, k):
    # A stuff made for a body 1/k times as large: the same look, k times as small.
    def go(t): q = dict(t); [q.__setitem__(a, t[a] / k) for a in ('x', 'y', 'w', 'h', 'P', 'q')]; r = dict(mat(q)); r['H'] = r.get('H', 0) * k; return r
    return go
def shrunk(parts, k):
    for p in parts: p.m = Mesh(p.m.v * k, p.m.f, p.m.t * k, p.m.ft); p.size = (p.size[0] * k, p.size[1] * k); p.mat = fine(p.mat, k)
    return parts
def borrowed(make, k, *tables):
    # The parent's limbs, made k times as thick on this one's bones: built on a table blown up by 1/k, then shrunk.
    big = {n: (a / k, t / k, u) for n, (a, t, u) in fr.R.items()}; return shrunk(make(big, *[{n: (np.asarray(wr) / k, m, z / k, s) for n, (wr, m, z, s) in t.items()} for t in tables]), k)


def carapace():
    out = []; nu, nv = 40, 27; y = np.linspace(-1.20, .62, nv); wd = curve([(0, .02), (.05, .30), (.18, .50), (.42, .66), (.68, .60), (.86, .46), (1, .30)], 60); hi = curve([(0, .02), (.05, .20), (.18, .36), (.42, .50), (.68, .52), (.86, .44), (1, .28)], 60); lo = curve([(0, .02), (.05, .16), (.18, .24), (.42, .32), (.68, .32), (.86, .26), (1, .16)], 60); P = np.zeros((nv, nu, 3)); a = np.arange(nu) * 2 * pi / nu
    for i, u in enumerate(np.linspace(0, 1, nv)):
        w, h, l = (np.interp(u, q[:, 0], q[:, 1]) for q in (wd, hi, lo)); c, s = np.cos(a), np.sin(a); x = w * np.sign(s) * abs(s) ** .86; z = np.where(c > 0, h * abs(c) ** .92, -l * abs(c) ** .9)
        # A groove down either side of the back, lobes over the gills, and a beak between the eyes.
        g = np.exp(-((abs(x) - w * .52) / (.07 + .02 * w)) ** 2) * (c > 0) * ramp01(u, .2, .45); z = z - .055 * g + .05 * np.exp(-((abs(x) - w * .76) / .16) ** 2) * (c > 0) * ramp01(u, .25, .5) - .05 * np.exp(-((u - .40) / .045) ** 2) * (c > 0) * (abs(x) < w * .6); yy = y[i] - .16 * np.exp(-(x / .10) ** 2) * max(0, 1 - u / .14) * (c > -.2); P[i] = np.stack([x, np.full(nu, 0.) + yy, 1.30 + .06 * u + z], 1)
    m, s = tubed(P); out.append(Part('carapace', m, s, shellmat(.55), 'Body', dense=1.5, grown=.35, rim=0))
    for sg, k in ((-1, 'R'), (1, 'L')):
        for i, (x, y_, z, l, dx, dy) in enumerate(((.30, -1.02, 1.66, .17, .3, -.8), (.52, -.72, 1.62, .22, .7, -.4), (.62, -.36, 1.62, .24, .8, -.1), (.20, -.46, 1.86, .15, .1, -.3), (.62, .0, 1.62, .20, .8, .2))): out.append(spine((sg * x, y_, z), (sg * dx, dy, .7), l, .046, f'rim{i}{k}', 'Body', 'rim3R'))
        a, b = fr.R['Eye' + k][:2]; P, *_ = swept(a - (b - a) * .15, b, ((0, .075), (.2, .056), (.75, .050), (.9, .078), (1, .070)), 9, 8, (0, 1, 0), .05); m, s = tubed(P); out.append(Part('stalk' + k, m, s, shellmat(.45), 'Eye' + k, same='stalkR' if k == 'L' else None, dense=1., grown=.1)); g = b + (b - a) * .05; m, s = turned([(.008, .112), (.052, .098), (.088, .064), (.106, .018), (.102, -.036), (.072, -.074)][::-1], 14, g, np.array((sg * .30, -1, .10))); out.append(Part('eye' + k, m, s, eyeball, 'Eye' + k, same='eyeR' if k == 'L' else None, dense=1.4))
        for i in range(3): a, b = fr.R[f'Feeler{i}{k}'][:2]; m, s = tube(curve([a, (a + b) / 2 + (0, 0, .012), b], 5), np.interp(np.linspace(0, 1, 5), [0, 1], [(.036, .026, .016)[i], (.026, .016, .003)[i]]), 6); out.append(Part(f'feeler{i}{k}', m, s, stuff.horn('5a2212', 'b0522a', 'e0a878', ring=.03), f'Feeler{i}{k}', same=f'feeler{i}R' if k == 'L' else None, dense=.8))
        for j, (x, z, h, w) in enumerate(((.07, 1.32, .40, .060), (.18, 1.34, .46, .074), (.30, 1.36, .40, .066))): a = np.array((sg * x, -1.14 + .03 * j, z - .06)); b = a + (sg * -.03 * (1 - j), -.12, -h); P, *_ = swept(a, b, ((0, w * .8), (.2, w), (.7, w * .92), (1, w * .35)), 9, 7, (0, -1, 0), .12, .55); m, s = tubed(P); out.append(Part(f'jaw{j}{k}', m, s, shellmat(.45), 'Maw' + k, same=f'jaw{j}R' if k == 'L' else None, dense=.9, grown=.1))
    # What is soft of it goes back into the dark.
    P, *_ = swept((0, .42, 1.42), fr.MOUTH + fr.AXIS * .85, ((0, .34), (.3, .40), (.7, .34), (1, .10)), 14, 8, (0, 0, 1), .0, 1.); m, s = tubed(P); out.append(Part('soft', m, s, hide, 'Body', dense=.3)); return out


# The vessel's outline, along its axis from the lip (radius, height).
LIP = 1.04
CUP = [(LIP, 0), (LIP + .055, .03), (LIP + .05, .07), (1.00, .10), (1.04, .22), (1.075, .42), (1.05, .66), (.93, .90), (.70, 1.10), (.42, 1.24), (.22, 1.32), (.17, 1.40), (.155, 1.50), (.24, 1.56), (.34, 1.63), (.36, 1.70), (.33, 1.77), (.23, 1.83), (.15, 1.90), (.145, 2.02), (.20, 2.12), (.34, 2.22), (.56, 2.30), (.74, 2.36), (.80, 2.40), (.83, 2.45), (.83, 2.50), (.78, 2.52), (.40, 2.47), (.02, 2.44)]
def giltwork(t):
    # Silver-gilt: two bands of leaf and letters round the bowl, a ring of saints' arches between, gadroons at the foot of it, lobes on the knop.
    x, y, w, h = t['x'], t['y'], t['w'], t['h']; r = y / h; a = x / w; z = np.zeros(len(x), np.float32)
    for c, k in ((.028, .010), (.062, .008), (.108, .010), (.290, .010), (.318, .006), (.475, .008), (.640, .008), (.880, .010), (.925, .008)): z = np.maximum(z, dome((r - c) * h, k * 1.5) * k)
    u = a * 26; i = np.floor(u); f = u - i; v = (r - .070) / .030; on = (v > 0) & (v < 1); g = rnd(i, 1); st = np.maximum.reduce([smooth(abs(f - .26), .10, .06), smooth(abs(f - .70), .10, .06) * (g > .35), smooth(abs(v - .5 - .4 * (rnd(i, 2) - .5)), .12, .07) * (f > .2) * (f < .76)]); z = np.maximum(z, st * on * .007)
    u = a * 12; f = u - np.floor(u) - .5; v = (r - .125) / .150; on = (v > 0) & (v < 1); half = .40 * np.sqrt(np.clip(1 - np.clip((v - .55) / .42, 0, 1) ** 2, 0, 1)); arch = smooth(abs(abs(f) - half), .050, .028) * on * (v < .97); fig = np.maximum(smooth(np.hypot(f / .085, (v - .66) / .11), 1.05, .8), smooth(abs(f) - .13 * (1.15 - v), .03, -.02) * (v > .06) * (v < .58)); z = np.maximum(z, np.maximum(arch * .010, fig * on * .013)); field = on * (1 - np.maximum(arch, fig))
    u = a * 20; f = abs(u - np.floor(u) - .5) * 2; gad = (r > .335) * (r < .465); z = z + gad * .016 * np.sqrt(np.clip(1 - f ** 2, 0, 1)); u = a * 9; f = abs(u - np.floor(u) - .5) * 2; z = z + (r > .555) * (r < .625) * .02 * np.sqrt(np.clip(1 - f ** 2, 0, 1)); z = z + (r > .78) * (r < .872) * .012 * np.sqrt(np.clip(1 - (abs(a * 14 - np.floor(a * 14) - .5) * 2) ** 2, 0, 1))
    m = stuff.gold(lambda q: z, worn=.6, green=.30)(t); en = field * smooth(rnd(np.floor(a * 12), 5), .0, .001); P = t['P'].astype(np.float32); e = fbm(P, 9., 4, .55); m['col'] = mix(m['col'], np.where((np.floor(a * 12) % 2 == 0)[:, None], srgb('123a5e')[None], srgb('5e1420')[None]) * (1 + .3 * e)[:, None], en * .86); m['metal'] = m['metal'] * (1 - en * .9); m['rough'] = m['rough'] * (1 - en) + .18 * en
    dent = smooth(fbm(P + 11, 1.6, 4, .5), .20, .42); m['rough'] = np.clip(m['rough'] + .16 * dent, .1, .9); crusted = smooth(fbm(P + 31, 2.2, 6, .62) + .10 * t['N'][:, 2], .22, .34); m['col'] = mix(m['col'], ramp(.5 + .6 * e, (0., '3c4a34'), (1., '9a967e')), crusted * .75); m['metal'] = m['metal'] * (1 - crusted * .9); m['rough'] = m['rough'] * (1 - crusted) + .8 * crusted; m['H'] = m['H'] + .004 * crusted * (.6 + e); return m
def inside(t): P = t['P'].astype(np.float32); a = fbm(P, 5., 5, .6); l = t['y'] / t['h']; return dict(col=ramp(.5 + .6 * a, (0., '140d08'), (1., '4a3216')) * (1.1 - .8 * l)[:, None], rough=.5 + .2 * a, metal=.4, H=.004 * a)
def jewel(hexes):
    def go(t): r = t['y'] / t['h']; a = fbm(t['q'], 30., 4, .5); c = ramp(np.clip(r + .25 * a, 0, 1), (0., hexes[0]), (.6, hexes[1]), (1., hexes[2])); return dict(col=c, rough=np.full(len(r), .06), H=0 * r, glow=c * .10)
    return go
def vessel():
    M, A = fr.MOUTH, fr.AXIS; X = np.array((1., 0, 0)); out = []; m, s = turned(CUP, 40, M, A, X); m = Mesh(m.v, m.f[:, ::-1], m.t, m.ft[:, ::-1]) if (m.n[40 * 5 + 3] @ (m.v[40 * 5 + 3] - (M + A * CUP[5][1]))) < 0 else m; out.append(Part('cup', m, s, giltwork, 'Vessel', dense=1.4))
    m, s = turned([(LIP, 0), (.99, .05), (.98, .3), (.95, .60), (.80, .92), (.50, 1.12), (.02, 1.2)], 30, M, A, X); m = Mesh(m.v, m.f[:, ::-1], m.t, m.ft[:, ::-1]) if (m.n[30 * 2 + 3] @ (m.v[30 * 2 + 3] - (M + A * .3))) > 0 else m; out.append(Part('hollow', m, s, inside, 'Vessel', dense=.35)); Y = np.cross(A, X)
    # Cabochons set round the lip band and the knop, each in its collet.
    stones = (('5a0a14', 'a01424', 'ff8a90'), ('08224a', '1450a0', '90c8ff'), ('0a3a24', '14804a', '98f0b8')); first = {}
    for ring, (n, r, h, z) in enumerate(((9, 1.075, .345, .066), (6, .365, 1.70, .046))):
        for i in range(n):
            a = 2 * pi * (i + .5 * ring) / n; d = X * cos(a) + Y * sin(a); p = M + A * h + d * (r - .012); q = (i + ring) % 3
            m, s = turned([(z * 1.30, -.01), (z * 1.34, z * .30), (z * 1.10, z * .42), (z * .98, z * .30)], 12, p, d, A); out.append(Part(f'collet{ring}{i}', m, s, stuff.gold(None, green=.2), 'Vessel', same='collet00' if (ring, i) != (0, 0) else None, dense=.9)); m, s = turned([(z, z * .18), (z * .92, z * .52), (z * .66, z * .80), (z * .30, z * .93), (.002, z * .96)], 12, p, d, A); nm = f'gem{ring}{i}'; out.append(Part(nm, m, s, jewel(stones[q]), 'Vessel', same=first.get(q), dense=.8)); first.setdefault(q, nm)
    # The sea's own work on it: barnacles in the crook of the foot, a rag of weed.
    rng = np.random.default_rng(9); one = None; prof = np.array(CUP)
    for i in range(26):
        a = rng.uniform(.10, .90) * pi if i % 3 else rng.uniform(0, 2 * pi); h = rng.choice((rng.uniform(.70, 1.30), rng.uniform(2.05, 2.36), rng.uniform(.45, .62))); r0 = float(np.interp(h, prof[:27, 1], prof[:27, 0])); d = X * cos(a) + Y * sin(a); k = rng.uniform(.034, .078); p = M + A * h + d * (r0 - k * .1); ax = d + rng.uniform(-.35, .35, 3); m, s = turned([(k * 1.15, -k * .3), (k * .95, k * .35), (k * .55, k), (k * .34, k * .82), (k * .05, k * .5)], 8, p, ax, A); import chapel; out.append(Part(f'barnacle{i}', m, s, chapel.crust, 'Vessel', same=one, dense=.8)); one = one or f'barnacle{i}'
    return out
def weeds(B):
    # Three rags of weed that hang from its lip and foot and swing (TideSway).
    import chapel; out = []; X = np.array((1., 0, 0)); Y = np.cross(fr.AXIS, X); one = None
    for i, (a, h, l) in enumerate(((-.15 * pi, .06, .80), (1.12 * pi, .10, .66), (.02 * pi, 2.44, .95), (.93 * pi, 2.44, .72))):
        d = X * cos(a) + Y * sin(a); p = fr.MOUTH + fr.AXIS * h + d * (1.06 if h < 1 else .82); q = [p, p + d * .05 + (0, 0, -l * .34), p + d * .07 + (.02, .02, -l * .68), p + d * .06 + (0, .05, -l)]
        for j in range(3): fr.bone(f'Sway_Weed{i}_{j}', q[j], q[j + 1], f'Sway_Weed{i}_{j - 1}' if j else 'Vessel')
        fr.bone(f'SwayEnd_Weed{i}', q[3], q[3] + (0, 0, -.05), f'Sway_Weed{i}_2'); P = curve(q, 9); wd = np.interp(np.linspace(0, 1, 9), [0, .2, .6, 1], [.05, .085, .07, .012]); sd = np.cross(d, (0, 0, 1.)); sd /= max(1e-6, np.linalg.norm(sd)); G = np.stack([P + sd * (wd * e)[:, None] + d * (.016 * (1 - abs(e)))  for e in (-1, 0, 1)], 1); m, s = slab(G, .008); out.append(Part(f'weed{i}', m, s, chapel.weed, along([f'Sway_Weed{i}_{j}' for j in range(3)]), same=one, dense=.6)); one = one or f'weed{i}'
    return out


def relicback():
    own = carapace() + [p for p in borrowed(shell.legs, .60) if not p.name.startswith(('thighspine1', 'thighspine3', 'shinspine0', 'shinspine2'))] + borrowed(shell.claws, .94, fr.CLAW); cup = vessel() + weeds(fr.R)
    for p in own: p.more.setdefault('grown', .30)
    if 'Guard_0_a' not in fr.R:
        M, A = fr.MOUTH, fr.AXIS; fr.bone('Guard_0_a', M + A * .15, M + A * .2, 'Vessel'); fr.bone('Guard_0_b', M + A * .75, M + A * .8, 'Vessel')
    shrunk(own, S); shrunk(cup, S); B = {k: (a * S, t * S, u) for k, (a, t, u) in fr.R.items()}; order = [k for k in B if not k.startswith(('Sway', 'Guard'))] + [k for k in B if k.startswith(('Sway', 'Guard'))]
    return Creature('Relicback', {k: B[k] for k in order}, {'Shell': (own, 2048), 'Vessel': (cup, 2048)})
GUARDS = [1.05 * S]
make = relicback; SEE = ((-2.1, -3.0, 1.35), (0, -.08, .42), 1.9)


VIEWS = dict(three=((-2.1, -3.0, 1.35), (0, .05, .52), (1000, 860), 1.75), front=((0, -4, .8), (0, 0, .5), (1000, 860), 1.75), back=((2.2, 2.9, 1.7), (0, .1, .52), (1000, 860), 1.75), side=((-4, .1, .8), (0, .1, .5), (1000, 860), 1.75), face=((-.8, -2.2, .95), (0, -.25, .45), (900, 860), .8), eye=((-1.0, -2.6, 1.7), (0, 0, .4), (1000, 860), 1.9))
def shots(C, names, out, P=None, ss=1, shadows=1536, **k): L = C.look(P); cv2.imwrite(out, np.concatenate([cv2.resize(im, (int(im.shape[1] * 760 / im.shape[0]), 760)) for im in (studio(L, e, a, res=r, ortho=o, ss=ss, shadows=shadows, **k) for e, a, r, o in (VIEWS[n] for n in names.split(',')))], 1))
if __name__ == '__main__' and sys.argv[1:2] == ['export']: C = relicback(); C.paint(); C.export(sys.argv[2], extra=dict(guards=GUARDS))
elif __name__ == '__main__':
    T = time.time(); C = relicback(); print(C.count(), round(time.time() - T, 1), flush=True); C.paint(float(sys.argv[1]) if len(sys.argv) > 1 else .5); print('painted', round(time.time() - T, 1), flush=True)
    for n in (sys.argv[2] if len(sys.argv) > 2 else 'three,face,back').split(';'): shots(C, n, f'/tmp/relic_{n.split(",")[0]}.png')
    print('seen', round(time.time() - T, 1))
