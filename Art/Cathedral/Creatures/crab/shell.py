# The Walking Chapel: the giant crab of the High Altar, true size, he... it faces -Y and stands on z = 0. Built as the bishop is: clean quads,
# each part its own piece on its own cloth, textures worked out texel by texel. Two lids of shell meet along the back; the face across them is
# his own (the bishop's), pressed up from beneath. The bones are those of ../bellback.py, whose motions it wears.
import sys, os
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, os.path.join(HERE, '..', 'bishop'))
from kit import *
import stuff, armour
from stuff import dome, sd_seg
from flesh import man, cage, curve, ramp01, Mesh, normals
from scipy.interpolate import PchipInterpolator
from frame import RIM, HORN, HORN_DIR
EDGE = np.array([(0, -1.50), (.42, -1.56), (.95, -1.50), (1.55, -1.22), (2.08, -.66), (2.34, -.02), (2.16, .55), (1.68, 1.02), (1.05, 1.36), (.5, 1.48), (0, 1.52)]); _t = np.linspace(0, 1, len(EDGE)); EX, EY = PchipInterpolator(_t, EDGE[:, 0]), PchipInterpolator(_t, EDGE[:, 1])
LOBES = [(1.22, .3, .15, .55), (0, .62, .08, .42), (1.62, -.42, .08, .4), (.7, 1.05, .07, .3)]


def mask(size=520):
    # The bishop's own face as a height map: how far each place stands out of the smooth egg of the head. x, z in -1..1 of a square about the nose.
    h = man(); f = h.f[h.part('body')]; v = h.v.astype(np.float64)
    for _ in range(2): v, f = smooth_quads(v, f)
    c = np.array((0, 0, 1.095)); r = .118; k = (abs(v[:, 0]) < .2) & (v[:, 2] > .9); xy = np.stack([(v[:, 0] / r * .5 + .5) * size, (.5 - (v[:, 2] - c[2]) / r * .5) * size], 1); front = k[f].all(1) & (v[f][:, :, 1].mean(1) < .0); o, zb, i = raster(xy, v[:, 1], tris(f[front]), v[:, 1:2], size, size); d = np.where(i >= 0, -zb, np.nan).astype(np.float32); m = np.isnan(d); d[m] = 0; w = (~m).astype(np.float32); low = cv2.GaussianBlur(d, (0, 0), size * .16) / np.maximum(cv2.GaussianBlur(w, (0, 0), size * .16), 1e-3); y, x = np.mgrid[0:size, 0:size] / size * 2 - 1; e = np.clip(1 - np.sqrt((x / .70) ** 2 + (y / .92) ** 2), 0, 1); return np.where(m, 0, (d - low)) / r * ramp01(e, .0, .22).astype(np.float32)
_mask = None
# The front of the shell is a mask a man and a half high, leaning back a little: his face, looking at whoever stands before it. C: its middle, U: up it,
# F: the way it looks. A place on it is (a, b), each -1..1: across and up.
TILT = radians(28); C_, U_, F_ = np.array((0, -1.185, 2.43)), np.array((0, sin(TILT), cos(TILT))), np.array((0, -cos(TILT), sin(TILT))); HIGH, WIDE, FACE = .80, .84, .76
_mask = None
def tap(m, a, b):
    # A picture of the face read at places on the mask, however many. b's zero is the middle of the face.
    s = m.shape[0]; n = np.size(a); w = 16384; h = (n + w - 1) // w; q = lambda z: np.pad(np.ravel(z).astype(np.float32), (0, h * w - n)).reshape(h, w); return cv2.remap(m.astype(np.float32), q((a + 1) * .5 * s), q((1 - (b + 1) * .5) * s), cv2.INTER_LINEAR, borderMode=cv2.BORDER_CONSTANT).ravel()[:n].reshape(np.shape(a))
def face_mask():
    global _mask
    if _mask is None:
        # His lips are shut: whatever gapes there is filled.
        m = mask().astype(np.float32); n = m.shape[0]; y, x = np.mgrid[0:n, 0:n] / n * 2 - 1; shut = cv2.morphologyEx(m, cv2.MORPH_CLOSE, np.ones((11, 5), np.uint8)); hole = (np.hypot(x / .42, (y - .44) / .22) < 1) & (shut - m > .05); m[cv2.dilate(hole.astype(np.uint8), np.ones((3, 3), np.uint8)) > 0] = (shut - .03)[cv2.dilate(hole.astype(np.uint8), np.ones((3, 3), np.uint8)) > 0]; _mask = cv2.GaussianBlur(m, (0, 0), 1.3)
    return _mask
def wide(b): b = np.asarray(b, float); return WIDE * np.sqrt(np.clip(1 - (np.clip(b, 0, 1.1) / 1.12) ** 2, .01, 1))
def swell(x, b): return -.34 * np.abs(x / WIDE) ** 2.2 - .13 * np.clip(b, 0, 2) ** 2.4 - .05 * np.clip(-b, 0, 2) ** 2
def stands(x, y_, relief=True):
    # How far the mask stands out along F at x metres across, y_ metres up from its middle.
    h = swell(x, y_ / HIGH); return h + tap(face_mask(), x / FACE, (y_ + .02) / FACE) * FACE * 1.12 if relief else h
def plate(nu=61, nv=65):
    b = np.linspace(-1, 1, nv); P = np.zeros((nv, nu, 3))
    for i, q in enumerate(b): x = np.linspace(-1, 1, nu) * wide(q); P[i] = C_ + np.stack([x, 0 * x, 0 * x], 1) + U_ * q * HIGH + F_ * stands(x, np.full(nu, q * HIGH))[:, None]
    return P
def rimline(w): u0 = np.interp(.90, EX(np.linspace(0, .4, 200)), np.linspace(0, .4, 200)); u = u0 + (.997 - u0) * w; return np.stack([EX(u), EY(u), np.full(len(w), RIM)], 1)
def seam(y): return .07 * (abs(((y + 1.5) * 1.55) % 1 - .5) * 4 - 1) * np.clip((y + .55) / .2, 0, 1) * (1 - np.clip(abs(y) / 1.52, 0, 1) ** 8)
RIDGE = PchipInterpolator((-.70, -.45, 0, .5, .9, 1.25, 1.45, 1.52), (3.03, 3.14, 3.12, 2.98, 2.76, 2.42, 2.12, 1.99))
def inner(w):
    # Where a lid's inside edge runs: up the side of the mask, over its brow, back along the ridge.
    b = np.linspace(-.60, 1, 34); side = C_ + np.stack([wide(b), 0 * b, 0 * b], 1) + U_ * (b * HIGH)[:, None] + F_ * (swell(wide(b), b))[:, None]; a = np.linspace(1, 0, 8)[1:] * float(wide(1.)); brow = C_ + np.stack([a, 0 * a, 0 * a], 1) + U_ * HIGH + F_ * swell(a, 1.)[:, None]; y = np.linspace(brow[-1, 1] + .07, 1.515, 34); back = np.stack([0 * y, y, RIDGE(y)], 1); L = np.concatenate([side, brow, back]); s = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(L, axis=0), axis=1))]); return np.stack([np.interp(w * s[-1], s, L[:, k]) for k in range(3)], 1), np.interp(w * s[-1], s, np.r_[np.zeros(len(side) + len(brow)), np.ones(len(back))])
def lid(sg, nu=61, nv=25):
    w = np.linspace(0, 1, nu); I, back = inner(w); O = rimline(w ** .92); P = np.zeros((nv, nu, 3))
    for i, v in enumerate(np.linspace(0, 1, nv) ** .92):
        xy = I[:, :2] * (1 - v) + O[:, :2] * v; f = (1 - v ** 2.3) ** .62; z = O[:, 2] + (I[:, 2] - O[:, 2]) * f; x, y = xy[:, 0], xy[:, 1]; e = np.clip(v * 5, 0, 1) * (1 - v ** 6)
        for lx, ly, h, r in LOBES: z = z + h * np.exp(-((x - lx) ** 2 + (y - ly) ** 2) / r ** 2) * e
        g = abs(x - (.98 + .25 * np.exp(-((y - .2) / .45) ** 2))); z = z - .09 * np.exp(-(g / .08) ** 2) * e * ramp01(y, -.55, -.05); x = x + np.where(back > .5, seam(I[:, 1]) * sg, 0) * (1 - v) ** 3 + .004; P[i] = np.stack([sg * x, y, z], 1)
    P[-1, :, 2] -= .05; P[-2, :, 2] -= .012; return P
_top = None
def top(x, y):
    # Height of the back at any place, read off the lid.
    global _top
    if _top is None:
        from scipy.interpolate import LinearNDInterpolator, NearestNDInterpolator
        P = lid(1).reshape(-1, 3); _top = LinearNDInterpolator(P[:, :2], P[:, 2]), NearestNDInterpolator(P[:, :2], P[:, 2])
    q = np.stack([np.abs(np.ravel(x)), np.ravel(y)], 1).astype(float); z = _top[0](q); m = np.isnan(z); z[m] = _top[1](q[m]); return z.reshape(np.shape(x))


def shellmat(k=1., red=0.):
    # Old crab shell, metres: pebbled, scarred, growths of green and chalk, rims worn to bone. k: how coarse the grain is.
    def go(t):
        P = t['P'].astype(np.float32); n = t['N']; h_ = t.get('along'); l = np.clip(t['y'] / t['h'], 0, 1); a, b, c = fbm(P, 1.5 / k, 6, .55), fbm(P + 6, 6.5 / k, 5, .56), fbm(P + 2, 34. / k, 4, .55); f1, _ = cells(P, 15. / k, .9); g1, _ = cells(P + 3, 42. / k, .95); big = smooth(f1, .44, .12) * smooth(a + .25 * n[:, 2], -.05, .35); fine = smooth(g1, .42, .15); col = ramp(np.clip(.46 + .52 * a + .22 * b, 0, 1), (.0, '2c110c'), (.30, '56200f'), (.58, '8a3614'), (.82, 'b05820'), (1., 'c88242')); col = mix(col, ramp(.5 + .5 * b, (0., '2d1917'), (1., '573733')), smooth(fbm(P + 11, 2.2 / k, 5, .6), .08, .34) * .62); col = mix(col, ramp(.5 + .6 * b, (0., 'c08a56'), (1., 'dcbc8e')), np.clip(big * .46 + fine * .10, 0, .85)); col = col * (1 + .10 * c)[:, None]
        e = edge_of_(t); rim = smooth(e + .006 * b * k, .030 * k, .012 * k) if t.get('rim', 1) else 0 * a; col = mix(col, srgb('c9a478')[None], rim * .60); moss = smooth(.30 * n[:, 2] + .72 * fbm(P + 21, 1.3, 7, .60), .34, .52) * t.get('grown', 1.); col = mix(col, ramp(.5 + .8 * b, (0., '1a2316'), (1., '56603c')), moss * .62); chalk = smooth(fbm(P + 40, 1.7, 7, .64), .24, .33) * t.get('grown', 1.); col = mix(col, ramp(.5 + .6 * c, (0., '6b6655'), (1., 'aca48e')), chalk * .50); s1, s2 = cells(P * np.array((1, 1.7, 1.), np.float32), 1.9 / k, 1.); scar = smooth(s2 - s1, .030, .0) * smooth(fbm(P + 3, 1.3, 3), .10, .28); col = mix(col, srgb('3a1a12')[None], scar * .5)
        return dict(col=col, rough=np.clip(.38 + .10 * a + .08 * b + .30 * np.maximum(moss, chalk) + .06 * big, .24, .92), H=(.0060 * a * .4 + .0085 * big + .0016 * fine + .0010 * c - .0095 * scar + .0035 * chalk * (.6 + c) + .003 * rim) * k)
    return go
def edge_of_(t): return np.minimum(np.minimum(t['x'], t['w'] - t['x']), np.minimum(t['y'], t['h'] - t['y']))
def under(t): r = shellmat(1.1)(t); r['col'] = mix(r['col'], ramp(.5 + .7 * fbm(t['P'].astype(np.float32), 3., 5), (0., '6a4630'), (1., 'c09a72')), np.full(len(t['x']), .72)); return r
def lining(t): P = t['P'].astype(np.float32); a, b = fbm(P, 3., 6, .58), fbm(P + 5, 14., 5, .6); v = smooth(abs(fbm(P + 9, 2.4, 4, .5)), .05, .0); return dict(col=mix(ramp(.5 + .6 * a, (0., '6d3a44'), (.5, 'a97a78'), (1., 'd2b0a2')), srgb('4a1c2c')[None], v * .7), rough=np.clip(.26 + .1 * b, .1, .6), H=.004 * b + .003 * v)
def hide(t): P = t['P'].astype(np.float32); a, b = fbm(P, 7., 5, .6), fbm(P * np.array((1, 1, 3), np.float32), 26., 4, .55); return dict(col=ramp(.5 + .6 * a, (0., '1f0f10'), (1., '6a3a34')), rough=.45 + .15 * a, H=.004 * b)
CLAWTIP = stuff.horn('160c09', '35201a', '8f7050', base=.5, ring=.05)


def swept(a, b, prof, sides=12, rows=11, up=(0, 0, 1), ridge=.10, squash=.86, bow=0.):
    # A limb plate: a tube from a to b, its girth from prof (share along, half width), keeled along the top, a cuff at each end.
    a, b = np.asarray(a, float), np.asarray(b, float); d = b - a; L = np.linalg.norm(d); d /= L; u = np.asarray(up, float); u = u - d * (u @ d); u /= np.linalg.norm(u); s = np.cross(d, u); t = np.linspace(0, 1, rows); w = np.interp(t, *np.array(prof).T); P = np.zeros((rows, sides, 3)); q = np.arange(sides) * 2 * pi / sides; keel = 1 + ridge * np.exp(-((np.minimum(q, 2 * pi - q)) / .30) ** 2) + ridge * .35 * np.cos(q * 5)
    for i in range(rows): P[i] = a + d * L * t[i] + (u[None] * np.cos(q)[:, None] + s[None] * np.sin(q)[:, None] * squash) * (w[i] * keel)[:, None] + u * bow * sin(pi * t[i]) * L
    return P, d, u, s


def tubed(P, cap=True):
    m, s = grid(P, closed=True); c, r = P.shape[1], P.shape[0]
    if cap: n = len(m.v); v = np.concatenate([m.v, P[0].mean(0)[None], P[-1].mean(0)[None]]); nt = len(m.t); t = np.concatenate([m.t, [[s[0] / 2, 0], [s[0] / 2, s[1]]]]); L, Lt = (r - 1) * c, (r - 1) * (c + 1); f = [[n, (j + 2) % c, j + 1, j] for j in range(0, c, 2)] + [[n + 1, L + j, L + j + 1, L + (j + 2) % c] for j in range(0, c, 2)]; ft = [[nt, j + 2, j + 1, j] for j in range(0, c, 2)] + [[nt + 1, Lt + j, Lt + j + 1, Lt + j + 2] for j in range(0, c, 2)]; m = Mesh(v, np.concatenate([m.f, f]), t, np.concatenate([m.ft, ft]))
    vol = (m.v[m.f].mean(1) * np.cross(m.v[m.f[:, 2]] - m.v[m.f[:, 0]], m.v[m.f[:, 3]] - m.v[m.f[:, 1]])).sum(); c0 = m.v.mean(0); vol = ((m.v[m.f].mean(1) - c0) * np.cross(m.v[m.f[:, 2]] - m.v[m.f[:, 0]], m.v[m.f[:, 3]] - m.v[m.f[:, 1]])).sum(); return (Mesh(m.v, m.f[:, ::-1], m.t, m.ft[:, ::-1]) if vol < 0 else m), s


def spine(p, d, l, r, name, bone, same='rim3R', bend=(0, 0, .25)):
    d = np.asarray(d, float); d /= np.linalg.norm(d); p = np.asarray(p, float); m, s = tube(curve([p - d * r * .7, p + d * l * .5 + np.array(bend) * l * .1, p + d * l + np.array(bend) * l * .45], 7), r * np.interp(np.linspace(0, 1, 7), [0, .12, .24, .6, 1], [1.7, 1.2, 1., .55, .03]), 7, up=(.3, .5, 1)); return Part(name, m, s, stuff.horn('2a140d', '6a3418', 'c9a57a', base=.28, ring=.02), bone, same=same if name != same else None, dense=1.2)


def facemat(t):
    # The saint's face: the same shell, worn paler where it stands out and black in its hollows; what the mesh is too coarse to hold goes in the relief.
    r = shellmat(.7)(t); Q = t['P'] - C_; x, y = Q[:, 0], Q @ U_; M = face_mask(); e_ = .007; hx = (stands(x + e_, y) - stands(x - e_, y)) / (2 * e_); hy = (stands(x, y + e_) - stands(x, y - e_)) / (2 * e_); n_ = F_[None] - np.array((1., 0, 0))[None] * hx[:, None] - U_[None] * hy[:, None]; n_ = n_ / np.linalg.norm(n_, axis=1, keepdims=True); r['N'] = n_.astype(np.float32); at = (x / FACE, (y + .02) / FACE); m = tap(M, *at); low = tap(cv2.GaussianBlur(M.astype(np.float32), (0, 0), M.shape[0] * .045), *at); c = m - low; inside = smooth(np.hypot(x / FACE / .72, (y + .02) / FACE / .93), 1.0, .86); P = t['P'].astype(np.float32); pale = ramp(.5 + .5 * fbm(P, 9., 5), (0., '8a6040'), (1., 'd2ab7a')); k = np.clip(.40 + 5.0 * c + .45 * m, 0, 1) * inside; r['col'] = mix(r['col'], pale, k * .80); r['col'] *= (1 - .80 * smooth(-c, .012, .070) * inside)[:, None]; r['H'] = r['H'] * (1 - .55 * inside); r['rough'] = np.clip(r['rough'] + .08 * inside, 0, 1); return r


def body(R):
    # R: frame.py's bones.
    out = []; rng = np.random.default_rng(11)
    m, s = grid(plate()); m = Mesh(m.v, m.f[:, ::-1], m.t, m.ft[:, ::-1]) if m.n[len(m.v) // 2][1] > 0 else m; out.append(Part('face', m, s, facemat, 'Body', dense=1.7, grown=.55, rim=0))
    for sg, k in ((-1, 'R'), (1, 'L')):
        P = lid(sg); P = P if grid(P)[0].n[P.shape[1] * 6 + 30][2] > 0 else P[:, ::-1]; m, s = slab(P, .085); q = len(P) * P.shape[1]; inner = m.f.min(1) >= q; a = Mesh(m.v, m.f[~inner], m.t, m.ft[~inner]); b = Mesh(m.v, m.f[inner], m.t, m.ft[inner]); out.append(Part('lid' + k, a, s, shellmat(1.), 'Shell' + k, dense=1.15)); out.append(Part('lining' + k, b, s, lining, 'Shell' + k, same='liningR' if k == 'L' else None, dense=.35))
        # The rim's great thorns, rooted in the edge, larger at the corner; and a halo of them round the face.
        for i, u in enumerate(np.linspace(.26, .93, 9)): p = np.array((sg * EX(u), EY(u), RIM + .02)); d = np.array((sg * EX(u) / 2.3, EY(u) / 1.5, .28 + .10 * (i % 2))); out.append(spine(p * (.985, .985, 1), d, (.30, .40, .52, .56, .48, .36, .27, .24, .20)[i], (.065, .08, .10, .105, .09, .07, .055, .05, .045)[i], f'rim{i}{k}', 'Shell' + k, 'rim3R'))
        for i, b_ in enumerate((-.30, .05, .38, .68, .93)): x = float(wide(b_)) + .06; p = C_ + np.array((sg * x, 0, 0)) + U_ * b_ * HIGH + F_ * float(swell(x, b_)); d = np.array((sg * 1., 0, 0)) * (1 - .55 * i / 4) + U_ * (.05 + .95 * i / 4) + F_ * .28; out.append(spine(p, d, (.36, .44, .52, .56, .50)[i], (.056, .064, .070, .070, .062)[i], f'halo{i}{k}', 'Shell' + k, 'rim3R'))
        for i, (x, y, l) in enumerate(((1.62, -.45, .26), (1.80, .05, .30), (1.42, .72, .22), (1.98, -.22, .16))): out.append(spine((sg * x, y, float(top(np.array([x]), np.array([y]))[0])), (sg * .5, .15, 1), l, .055, f'back{i}{k}', 'Shell' + k, 'rim3R'))
        # Beneath: from the rim in to the breast plates.
        u = np.linspace(.004, .996, 41); ring = [(1.0, RIM - .05), (.985, RIM - .20), (.90, RIM - .36), (.70, RIM - .50), (.42, RIM - .60), (.0, RIM - .62)]; P = np.stack([np.stack([sg * EX(u) * a_ + .0, EY(u) * (a_ * .55 + .45 if a_ < .95 else a_) * (1 if a_ else .9), np.full(41, z)], 1) for a_, z in ring]); m, s = grid(P); m = Mesh(m.v, m.f[:, ::-1], m.t, m.ft[:, ::-1]) if m.n[41 * 3 + 20][2] > 0 else m; out.append(Part('under' + k, m, s, under, 'Body', same='underR' if k == 'L' else None, dense=.5))
        # Eyes on stalks.
        a, b = R['Eye' + k][:2]; P, d, up, sd = swept(a - (b - a) * .15, b, ((0, .115), (.2, .092), (.75, .078), (.9, .108), (1, .095)), 9, 8, (0, 1, 0), .05); m, s = tubed(P); out.append(Part('stalk' + k, m, s, shellmat(.55), 'Eye' + k, same='stalkR' if k == 'L' else None, dense=.9)); g = b + (b - a) * .06; m, s = turned([(.012, .138), (.064, .122), (.108, .082), (.130, .024), (.126, -.046), (.092, -.090)][::-1], 14, g, np.array((sg * .30, -1, .10))); out.append(Part('eye' + k, m, s, eyeball, 'Eye' + k, same='eyeR' if k == 'L' else None, dense=1.8))
        for i in range(3): a, b = R[f'Feeler{i}{k}'][:2]; m, s = tube(curve([a, (a + b) / 2 + (0, 0, .015), b], 5), np.interp(np.linspace(0, 1, 5), [0, 1], [(.052, .036, .022)[i], (.036, .022, .004)[i]]), 6); out.append(Part(f'feeler{i}{k}', m, s, stuff.horn('3a180d', '7a3a1a', 'c08a55', ring=.03), f'Feeler{i}{k}', same=f'feeler{i}R' if k == 'L' else None, dense=.7))
        # The jaws: three plates a side that work across each other.
        for j, (x, z, h, w) in enumerate(((.10, 1.90, .46, .085), (.25, 1.93, .56, .11), (.43, 1.95, .50, .10))): a = np.array((sg * x, -1.52 + .03 * j, z - .12)); b = a + (sg * -.03 * (1 - j), -.10, -h); P, *_ = swept(a, b, ((0, w * .8), (.2, w), (.7, w * .92), (1, w * .35)), 9, 7, (0, -1, 0), .12, .55); m, s = tubed(P); out.append(Part(f'jaw{j}{k}', m, s, shellmat(.6), 'Maw' + k, same=f'jaw{j}R' if k == 'L' else None, dense=.8))
    P, *_ = swept((0, -1.30, 1.95), (0, -1.52, 1.62), ((0, .16), (.5, .19), (1, .10)), 10, 6, (0, -1, 0), .05, 1.3); m, s = tubed(P); out.append(Part('chin', m, s, hide, 'Maw', dense=.4))
    # Three horns stood on the brow like a crown: they are the head of his trident.
    H = stuff.horn('170b07', '42200f', 'b09068', base=.42, tip=1.0, ring=.024); c0, f = HORN - HORN_DIR * .10, HORN_DIR
    m, s = tube(curve([c0, c0 + f * .55, c0 + f * 1.12], 11), np.interp(np.linspace(0, 1, 11), [0, .08, .5, .85, 1], [.105, .072, .046, .020, .001]), 9, up=(1, 0, 0)); out.append(Part('brow0', m, s, H, 'Horn', dense=1.))
    for sg in (1, -1): p = c0 + (sg * .09, .02, -.02); m, s = tube(curve([p, p + (sg * .19, -.05, .16), p + (sg * .27, -.18, .48), p + f * .92 + (sg * .20, 0, 0)], 11), np.interp(np.linspace(0, 1, 11), [0, .08, .5, .85, 1], [.090, .064, .042, .018, .001]), 9, up=(0, 1, 0)); out.append(Part(f'brow{sg}', m, s, H, 'Horn', same=None if sg > 0 else 'brow1'))
    return out


def eyeball(t):
    r = np.clip(1 - t['y'] / t['h'], 0, 1); a = t['x'] / t['w'] * 2 * pi; p = np.stack([np.cos(a) * 3, np.sin(a) * 3, r * 2], 1).astype(np.float32); th = fbm(p, 7., 5, .6); slit = smooth(np.hypot(p[:, 0] / 3 * r / .085, p[:, 1] / 3 * r / .34), .8, 1.1); g = np.clip(.22 + .9 * th + .8 * smooth(r, .55, .1), 0, 1.2) * smooth(r, .60, .46) * slit; return dict(col=ramp(np.clip(1 - r + .3 * th, 0, 1), (0., '120a06'), (.4, '0c3a34'), (1., '7fd8c4')) * (.15 + .85 * slit)[:, None], rough=np.full(len(r), .08), glow=g[:, None] * srgb('3fd8bb') * .95)


def legs(R):
    out = []
    for n in [k[5:] for k in R if k.startswith('Thigh')]:
        big = 1.0 if n[0] in '12' else .92; s_ = 1 if n[1] == 'L' else -1; T, S, O = (np.array(R[b + n][0], float) for b in ('Thigh', 'Shin', 'Toe')); F = np.array(R['Toe' + n][1], float); first = n == '1R'; up = np.array((0, 0, 1.))
        for name, a, b, bone, prof, upv, sp in (('thigh', T, S, 'Thigh', ((0, .20), (.07, .27), (.18, .29), (.62, .245), (.86, .225), (.95, .255), (1, .20)), up, 4), ('shin', S, O, 'Shin', ((0, .17), (.08, .235), (.22, .245), (.70, .185), (.90, .180), (.97, .20), (1, .15)), up * .5 + (s_, 0, 0), 3)):
            d = (b - a) / np.linalg.norm(b - a); P, d, u, sd = swept(a + d * .06, b - d * .05, [(x, w * big) for x, w in prof], 12, 12, upv, .16, .80); m, s = tubed(P); out.append(Part(name + n, m, s, shellmat(.85), bone + n, same=None if first else name + '1R', dense=.62))
            for i in range(sp): t = .24 + .56 * i / max(1, sp - 1); p = a + (b - a) * t + u * np.interp(t, *np.array(prof).T) * big * 1.10; out.append(spine(p, u + d * .55, .15 + .05 * ((i * 7) % 3), .042, f'{name}spine{i}{n}', bone + n, 'rim3R'))
        d = (F - O) / np.linalg.norm(F - O); P, *_ = swept(O + d * .03, F, ((0, .11 * big), (.10, .165 * big), (.35, .140 * big), (.75, .070 * big), (.94, .030), (1, .006)), 10, 12, up * .3 + (s_, 0, 0), .20, .80); m, s = tubed(P); out.append(Part('toe' + n, m, s, stuff.horn('6a2c14', '7a3a1c', '1d120d', base=.35, tip=.80, ring=.10), 'Toe' + n, same=None if first else 'toe1R', dense=.62))
        for j, (p, r, a_, b_) in enumerate(((T, .235, 'Body', 'Thigh'), (S, .175, 'Thigh', 'Shin'), (O, .125, 'Shin', 'Toe'))): m, s = turned([(.002, -r), (r * .45, -r * .89), (r * .8, -r * .6), (r, 0), (r * .8, r * .6), (r * .45, r * .89), (.002, r)], 10, p, (S - T) if j == 0 else (p - (T if j == 1 else S))); out.append(Part(f'joint{j}{n}', m, s, hide, b_ + n, same=None if first else f'joint{j}1R', dense=.3))
    return out


def claws(R, CLAW):
    # CLAW: side -> (wrist, 3x3 of the hand's own axes as columns, size, side sign), as bellback.py has it.
    out = []
    for k, (wr, M3, big, sg) in CLAW.items():
        wr, M3 = np.array(wr, float), np.array(M3, float); A, E = np.array(R['Arm' + k][0], float), np.array(R['Arm' + k][1], float); same = lambda n: None if k == 'R' else n + 'R'; up = np.array((0, 0, 1.)); place = lambda q: wr + (np.asarray(q, float) * big) @ M3.T
        for name, a, b, bone, prof in (('arm', A, E, 'Arm', ((0, .20), (.08, .29), (.5, .30), (.85, .35), (.96, .38), (1, .28))), ('fore', E, wr, 'Fore', ((0, .26), (.10, .36), (.5, .35), (.9, .34), (1, .24)))): d = (b - a) / np.linalg.norm(b - a); P, d, u, sd = swept(a + d * .05, b - d * .04, [(x, w * big) for x, w in prof], 12, 10, up, .14, .92); m, s = tubed(P); out.append(Part(name + k, m, s, shellmat(.9), bone + k, same=same(name), dense=.75)); [out.append(spine(a + (b - a) * t + u * np.interp(t, *np.array(prof).T) * big * 1.08, u + d * .5 + sd * o, .20, .055, f'{name}sp{i}{k}', bone + k, 'rim3R')) for i, (t, o) in enumerate(((.35, -.2), (.6, .25), (.85, 0)))]
        for p, r, bone in ((A, .30, 'Arm'), (E, .27, 'Fore'), (wr, .24, 'Palm')): m, s = turned([(.002, -r), (r * .45, -r * .89), (r * .8, -r * .6), (r, 0), (r * .8, r * .6), (r * .45, r * .89), (.002, r)], 10, p, wr - A); out.append(Part(f'knuckle{bone}{k}', m, s, hide, bone + k, same=same(f'knuckle{bone}'), dense=.3))
        def hand(name, rows, bone, sides, mat, dense, keel=.07, cap=True):
            # rows: (y along the hand, z toward the moving finger, half width across, half height)
            q = np.arange(sides) * 2 * pi / sides; P = []
            r_ = np.array(rows, float); yy = np.linspace(0, 1, max(len(rows), 2 * len(rows) - 3)); src = np.linspace(0, 1, len(rows)); r2 = np.stack([PchipInterpolator(src, r_[:, i])(yy) for i in range(4)], 1)
            for y, z, w, h in r2: rr = 1 + keel * np.exp(-((np.minimum(q, 2 * pi - q)) / .35) ** 2) + .03 * np.cos(q * 6); P.append(place(np.stack([np.sin(q) * w * rr, np.full(sides, y), z + np.cos(q) * h * rr], 1)))
            m, s = tubed(np.array(P), cap); out.append(Part(name + k, m, s, mat, bone + k, same=same(name), dense=dense))
        hand('palm', [(.00, 0, .14, .17), (.12, .01, .30, .40), (.40, .02, .40, .57), (.80, .0, .42, .64), (1.12, -.05, .36, .58), (1.34, -.12, .26, .40), (1.46, -.17, .14, .24)], 'Palm', 16, shellmat(1.), .95)
        hand('thumb', [(1.08, -.28, .22, .28), (1.40, -.38, .24, .25), (1.80, -.38, .19, .19), (2.10, -.30, .14, .14), (2.34, -.17, .085, .09), (2.52, .0, .008, .008)], 'Palm', 12, fingermat, .85); hand('finger', [(1.10, .27, .15, .16), (1.30, .42, .23, .23), (1.68, .47, .19, .19), (2.00, .40, .15, .155), (2.26, .27, .095, .10), (2.50, .05, .008, .008)], 'Finger', 12, fingermat, .85)
        r = .30; m, s = turned([(.002, -r), (r * .45, -r * .89), (r * .8, -r * .6), (r, 0), (r * .8, r * .6), (r * .45, r * .89), (.002, r)], 12, place((0, 1.30, .02)), M3[:, 0]); out.append(Part('web' + k, m, s, hide, 'Palm' + k, same=same('web'), dense=.4))
        for i, y in enumerate((1.36, 1.56, 1.76, 1.96, 2.14)):
            r = (.095, .125, .105, .085, .06)[i]; ax = M3[:, 2]
            for nm, z, sgn, bone in (('mol', (-.13, -.16, -.19, -.185, -.155)[i], 1, 'Palm'), ('mor', (.215, .265, .25, .22, .17)[i], -1, 'Finger')): m, s = turned([(r * 1.05, -r * .5), (r, 0), (r * .72, r * .55), (r * .30, r * .85), (.002, r * .92)], 8, place((0, y + (.09 if sgn < 0 else 0), z - sgn * r * .2)), ax * sgn, M3[:, 0]); out.append(Part(f'{nm}{i}{k}', m, s, tooth, bone + k, same='mol1R' if (nm, i, k) != ('mol', 1, 'R') else None, dense=.8))
        for i in range(5): out.append(spine(place((0, .28 + i * .22, .60 - .03 * i + (.02 if i < 3 else -.06))), M3 @ np.array((0, .5, 1.)), .24 * big, .066, f'palmsp{i}{k}', 'Palm' + k, 'rim3R'))
        for i in range(4): out.append(spine(place((.37 * (1 if i % 2 else -1), .45 + i * .16, .18 - .10 * i)), M3 @ np.array((1. if i % 2 else -1, .3, .3)), .13 * big, .045, f'palmsd{i}{k}', 'Palm' + k, 'rim3R'))
    return out
def fingermat(t): r = shellmat(.8)(t); l = t['y'] / t['h']; k = smooth(l + .05 * fbm(t['P'].astype(np.float32), 8., 4), .55, .72); r['col'] = mix(r['col'], ramp(l, (.5, '4a2a1c'), (1., '15100d')), k); r['rough'] = r['rough'] * (1 - k) + .30 * k; r['H'] = r['H'] * (1 - .8 * k); return r
def tooth(t): a = fbm(t['q'], 26., 5, .6); l = t['y'] / t['h']; return dict(col=ramp(np.clip(l + .3 * a, 0, 1), (0., '3a261b'), (.6, '9a7e5c'), (1., 'd8c6a2')), rough=.34 + .12 * a, H=.002 * a)
