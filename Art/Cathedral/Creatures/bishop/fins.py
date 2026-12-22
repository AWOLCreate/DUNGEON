# Fins: bony rays with skin drawn between them, thin enough at the edge to let light through. Ears, forearms, hips, the ridge of the back, and the fan at the end of the tail.
from kit import *
import stuff
from stuff import dome


def skin_(t):
    # Between two rays (x), root to edge (y). Finer rays branch out of the big ones toward the edge; bands cross them; the edge is dark, then worn pale.
    x, y, w, h, n = t['x'], t['y'], t['w'], t['h'], t['rays']; q = t['q']; l = y / h; c = x / w * (n - 1); k = abs(c - np.round(c)); step = w / (n - 1); a, b = fbm(q, 9., 6, .56), fbm(q + 4, 46., 5, .6); half = abs(np.mod(c * 2, 1) - .5) * 2; quart = abs(np.mod(c * 4, 1) - .5) * 2; fine = smooth(quart, .72, .98) * smooth(l, .42, .60) + smooth(1 - half, .80, .99) * smooth(l, .18, .34); seg = .5 + .5 * np.sin(y / .0065 * 2 * pi); bone = smooth(k, .10, .035)
    band = smooth(np.sin((l * t.get('bands', 3.2) + .10 * a + .02 * np.round(c)) * 2 * pi), .15, .75); col = ramp(np.clip(.12 + .70 * l + .26 * a + .08 * b, 0, 1), (.0, '4a180b'), (.30, '8c3410'), (.60, 'c26a22'), (.85, 'dc9a4a'), (1., 'e2b070')); col = mix(col, ramp(.5 + .6 * b, (0., '1b0d0b'), (1., '44200f')), np.clip(band * .72 * smooth(l, .12, .30) + smooth(l + .05 * a, .86, .97) * .70, 0, .9)); col = mix(col, srgb('5a2a14')[None], bone * .55 + fine * .25); fold = np.sin((l * 9 + 2.5 * a) * 2 * pi) * (1 - k * 1.5); return dict(col=col, rough=np.clip(.40 + .10 * a + .08 * b + .06 * bone, .25, .7), H=(bone * .0011 * (1 - .5 * l) + fine * .00045) * (1 + .05 * seg) + .00022 * fold + .00016 * b)
def ray_(t): l = t['y'] / t['h']; q = t['q']; a = fbm(q * np.array((1, .4, 1), np.float32), 60., 5, .6); seg = np.sin(t['y'] / .0068 * 2 * pi); return dict(col=ramp(np.clip(.15 + .75 * l + .25 * a, 0, 1), (0., '3a150b'), (.5, '7d3a17'), (1., 'c99a62')) * (1 - .05 * smooth(seg, .6, 1.))[:, None], rough=.46 + .12 * a)


def fan(name, rays, bone, r0=.0050, sag=.22, rows=9, same=None, raysame=None, first=True, dense=.8, bands=3.2, sides=5, mids=1):
    # rays: lines from root to tip, with 'mids' columns between neighbours that fall short, so the edge is scalloped.
    n = len(rays); R = [curve(r, rows) for r in rays]; cols = []
    for i in range(n):
        cols.append(R[i])
        if i < n - 1:
            a, b = R[i], R[i + 1]; u = np.linspace(0, 1, rows)
            for m in range(1, mids + 1): q = m / (mids + 1); t = u * (1 - sag * (4 * q * (1 - q)) ** .8); A = np.stack([np.interp(t, u, a[:, k]) for k in range(3)], 1); B = np.stack([np.interp(t, u, b[:, k]) for k in range(3)], 1); cols.append(A * (1 - q) + B * q)
    P = np.stack(cols, 1); m, s = grid(P); out = [Part(name, m, s, skin_, bone, same=same, dense=dense, rays=n, bands=bands)]
    for i, r in enumerate(R):
        L = np.linalg.norm(np.diff(r, axis=0), axis=1).sum(); w = r0 * min(1.25, L / .22 + .35); m, s = tube(r, w * np.interp(np.linspace(0, 1, rows), [0, .3, .8, 1], [1., .78, .36, .10]), sides, up=(.3, .2, 1)); m.t[:, 0] *= .024 / s[0]; s = (.024, s[1]); out.append(Part(f'{name}ray{i}', m, s, ray_, bone, same=raysame if raysame else (None if i == n // 2 else f'{name}ray{n // 2}'), dense=.9))
    return out


def all_(M, X, J, G):
    out = []; Y = np.array((0, 1., 0)); Z = np.array((0, 0, 1.))
    # Ears.
    for sg in (1, -1):
        o = np.array((sg, 0, 0.)); rays = []
        for i, a in enumerate(np.radians(np.linspace(-34, 74, 8))):
            root = G.on(np.array((sg * .080, -.040 + .012 * sin(a), 1.100 + .024 * sin(a))), .001)[0]; d = o * (.74 - .16 * sin(a)) + Y * .62 * cos(a) + Z * sin(a); d /= np.linalg.norm(d); l = (.110, .135, .160, .182, .196, .200, .186, .150)[i]; bend = o * .16 + Y * .20 - Z * .05; rays.append([root, root + d * l * .5 + bend * l * .02, root + d * l + bend * l * .16])
        out += fan(f'ear{sg}', rays, 'Ear' + 'LR'[sg < 0], .0040, .20, 8, same=None if sg > 0 else 'ear1', raysame=None if sg > 0 else 'ear1ray4', dense=1.1, mids=3)
    # Forearms: out of the seam behind the plates.
    for sg in (1, -1):
        f = np.array((sg, 1, 1.)); a, b, s = J['E'] * f, J['W'] * f, J['S'] * f; d = (b - a) / np.linalg.norm(b - a); back = (a - s) / np.linalg.norm(a - s); o = back * .8 + np.array((sg * .55, .25, .35)); o -= d * (o @ d); o /= np.linalg.norm(o); rays = []
        for i, t in enumerate(np.linspace(.10, .80, 8)): l = (.055, .085, .108, .118, .112, .094, .068, .042)[i]; root = a + (b - a) * t + o * .046; e = o * .80 - d * .72; e /= np.linalg.norm(e); rays.append([root, root + e * l * .5 + o * l * .05, root + e * l])
        out += fan(f'arm{sg}', rays, 'Forearm' + 'LR'[sg < 0], .0034, .24, 7, same=None if sg > 0 else 'arm1', raysame='ear1ray4', dense=.9, bands=2.2)
    # Hips.
    for sg in (1, -1):
        o = np.array((sg, 0, 0.)); rays = []
        for i, a in enumerate(np.radians(np.linspace(8, 74, 8))):
            root = G.on(np.array((sg * .17, .020 + .010 * i, .335 - .012 * i)), .001)[0]; d = o * .62 * cos(a) + Y * .55 * cos(a) - Z * sin(a) + Y * .35; d /= np.linalg.norm(d); l = (.20, .26, .31, .34, .35, .33, .29, .22)[i]; rays.append([root, root + d * l * .5 + o * .02, root + d * l + (Y * .10 - o * .05) * l])
        out += fan(f'hip{sg}', rays, 'Hip' + 'LR'[sg < 0], .0046, .20, 8, same=None if sg > 0 else 'hip1', raysame='ear1ray4', dense=.7)
    # The ridge, from the small of the back to near the end of the tail: tall thorns first, soft after.
    p = M.path; s_ = M.s; L = M.L; tg = M.tan; rays = []; roots = [G.v[(k := np.flatnonzero((abs(G.v[:, 0]) < .008) & (abs(G.v[:, 2] - z) < .006) & (G.v[:, 2] > .42)))[G.v[k, 1].argmax()]] for z in (.630, .585, .540, .495, .452)]; info = [(r, np.array((0, .92, .40)), np.array((0, 0, -1.)), l) for r, l in zip(roots, (.045, .085, .120, .150, .168))]
    for q in np.linspace(.045, .90, 21): i = int(np.argmin(abs(s_ / L - q))); up = np.array((0, -tg[i][2], tg[i][1])); info.append((p[i] + up * np.interp(q, GIRTH_[0], GIRTH_[2]) * .97, up, tg[i], .055 + .125 * sin(pi * min(1, (q + .25) / 1.10)) ** 1.2 * (1. if q < .75 else 1 - (q - .75) * 2.2)))
    for i, (r, up, t, l) in enumerate(info): l *= (1.0 if i % 2 else .84); e = up * .82 + t * .58; e /= np.linalg.norm(e); rays.append([r - up * .006, r + e * l * .5, r + e * l + t * l * .16])
    for j, (a, b) in enumerate(((0, 9), (8, 17), (16, len(rays)))): out += fan(f'ridge{j}', rays[a:b], f'Ridge{j}', .0052, .30, 7, raysame='ear1ray4', dense=.62, bands=2.0)
    # The fan at the end, stood on edge.
    e = p[-1]; d = tg[-1]; up = np.array((0, -d[2], d[1])); rays = []; n = 17
    for i, a in enumerate(np.radians(np.linspace(-58, 76, n))): l = .34 + .30 * abs(sin(a * 1.05 + .15)) ** 1.1 + (.05 if a > 0 else -.02); q = d * cos(a) + up * sin(a); r = e + up * .036 * sin(a) - d * .02; rays.append([r, r + q * l * .5 + d * l * .05, r + q * l + d * l * .20])
    out += fan('fan0', rays[:9], 'Fan', .0062, .16, 11, raysame='ear1ray4', dense=.62, mids=2); out += fan('fan1', rays[8:], 'Fan', .0062, .16, 11, raysame='ear1ray4', dense=.62, mids=2); return out
from flesh import GIRTH as GIRTH_
