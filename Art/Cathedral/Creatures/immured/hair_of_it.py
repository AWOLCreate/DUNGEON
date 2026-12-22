# Its hair: what grew after. Long, black, soaked, stuck together in cords that run out to points, falling over the half of the face that is its own. Every
# lock is a planned line laid against the skull and let hang; each then splits into thin cords (bishop/groom.py) and rides on a line of bones.
import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..'))
from broken import *
from flesh import curve
from groom import Groom
import strands
LINKS = 7


def groomed(X, B, eye, seed=11):
    # X: the finished head and all under it. Gives the locks, and lays the bones they swing on.
    G = Groom(X, {}, seed); r = G.r; hd = B['Head'][0]; sh = B['UpperArmL'][0]; c = np.array((0, hd[1] + .018, hd[2] + .075)); top = lambda x, y: G.on((x, y, hd[2] + .20))[0]; on = lambda *p: G.on(np.array(p, float))[0]; out = lambda *p: np.array(p, float); L = []
    # The parting runs back over the crown along the edge of the stone. From before it, over the brow and down beside the eye; from behind it, over the ear, over the shoulder, down the back.
    def lay(root, via, x, y, l, line_, w=.028, n=5, kinds=(0, 1, 2, 3), hold=.7, wave=.0062, sway=.010, **k):
        # via: places on the head it is combed over; then straight down from the last to length l, over (x, y).
        a = via[-1]; q = r.uniform(-sway, sway, 4); z = a[2]; G.lock([root, *via, (a[0] * .45 + x * .55 + q[0], a[1] * .45 + y * .55, z - l * .22), (x + q[1], y + q[2], z - l * .50), (x - q[0], y + q[3] * .6, z - l * .76), (x + q[2], y, z - l)], w, n, kinds, .014, (.0022, .0075), wave, hold, 'mane', 17, line_, pitch=.082, spray=1.2, ease=1.55, **k)
    for i, (y0, x, y, l, ln) in enumerate(((-.098, -.052, -.150, .43, 'A'), (-.084, -.064, -.140, .52, 'A'), (-.070, -.074, -.128, .58, 'B'), (-.055, -.084, -.112, .62, 'B'), (-.040, -.094, -.090, .60, 'B'), (-.022, -.102, -.062, .64, 'C'), (-.004, -.106, -.034, .60, 'C'))):
        rt = top(-.004 + .004 * (i % 2), y0 + .006); a = i / 6; lay(rt, [on(-.030, y0 - .012 + .010 * a, 1.755), on(-.062 - .006 * a, -.084 + .042 * a, 1.700), on(-.071 - .009 * a, -.070 + .052 * a, 1.640), out(-.069 - .016 * a, -.092 + .066 * a, 1.585)], x, y, l, 'Hair' + ln)
    for i, (y0, x, y, l, ln) in enumerate(((-.010, -.108, -.010, .60, 'C'), (.004, -.108, .030, .56, 'D'), (.018, -.100, .070, .60, 'D'), (.030, -.082, .096, .62, 'D'), (.040, -.056, .112, .58, 'E'), (.046, -.026, .118, .64, 'E'), (.048, .006, .120, .60, 'E'), (.046, .034, .118, .55, 'F'), (.040, .060, .110, .50, 'F'))):
        b = i / 8; rt = top(-.012 + .012 * b, y0); an = radians(178 - 118 * b); e = np.array((cos(an) if False else -cos(radians(60 * 0)) * 0, 0, 0)); d = np.array((-(1 - b * 1.45), .35 + .65 * min(1, b * 1.8), 0)); d /= np.linalg.norm(d); lay(rt, [on(*(c[:2] + d[:2] * .055), 1.752), on(*(c[:2] + d[:2] * .085), 1.690), on(*(c[:2] + d[:2] * .078), 1.610), out(*(c[:2] * (1, 1) + d[:2] * .080), 1.550)], x, y, l, 'Hair' + ln)
    # A second coat under the first, shorter, from the sides of the skull; and what sticks to the forehead and crosses the eye.
    for i, (an, x, y, l, ln) in enumerate(((-148, -.076, -.118, .40, 'B'), (-165, -.092, -.070, .44, 'C'), (-182, -.098, -.018, .46, 'C'), (-200, -.096, .036, .44, 'D'), (-220, -.076, .080, .46, 'D'), (-242, -.040, .102, .48, 'E'), (-266, .004, .108, .46, 'E'), (-290, .044, .100, .42, 'F'))):
        d = np.array((cos(radians(an)), -sin(radians(an)))) * (1, -1); d = np.array((cos(radians(an)), sin(radians(-an)))); d = np.array((cos(radians(an)), -sin(radians(an)) * -1)); d[1] = abs(d[1]) if an < -180 else -abs(d[1]); lay(on(*(c[:2] + d * .058), 1.742), [on(*(c[:2] + d * .078), 1.715), on(*(c[:2] + d * .085), 1.665), on(*(c[:2] + d * .080), 1.600), out(*(c[:2] + d * .078), 1.545)], x, y, l, 'Hair' + ln, .030, 4, (1, 2, 3, 4))
    for (x0, xs, l, w) in ((-.016, (-.021, -.043, -.056, -.056), .30, .009), (-.028, (-.036, -.052, -.062, -.062), .38, .012), (-.008, (-.012, -.016, -.022, -.040), .20, .004)): rt = top(x0, -.090); F = lambda x, z: G.v[(k := np.flatnonzero((abs(G.v[:, 0] - x) < .007) & (abs(G.v[:, 2] - z) < .007) & (G.n[:, 1] < .1)))[G.v[k, 1].argmin()]]; lay(rt, [F(xs[0], 1.735), F(xs[1], 1.695), F(xs[2], 1.655) + (0, -.004, 0), F(xs[3], 1.600) + (0, -.006, 0)], xs[3] + .004, F(xs[3], 1.600)[1] - .020, l, 'HairA', w, 2, (4, 5, 4), .35, .0040, .006)
    for i in range(13): an = r.uniform(120, 330); d = np.array((cos(radians(an)), sin(radians(an)))) * (1, 1); d[0] = -abs(d[0]) if d[1] < .35 else d[0]; ln = 'BCCDDEEFF'[min(8, int((d[1] * .5 + .5) * 9))]; lay(on(*(c[:2] + d * .06), 1.745), [on(*(c[:2] + d * .088), 1.690) + np.array((*d, 0)) * .006, out(*(c[:2] + d * .100), 1.600)], d[0] * .125 + r.uniform(-.02, .02), c[1] + d[1] * .125, r.uniform(.30, .62), 'Hair' + ln, .034, 1, (6, 7, 5), 0, .013, .024, cross=False)
    # The bones: each line the middle of the locks that ride on it, from where they leave the head.
    names = sorted({q[2] for q in G.locks}); runs = {}
    for n in names:
        M = []
        for g, _, ch, _ in G.locks:
            if ch != n or g[-1][2] > 1.42: continue
            k = np.flatnonzero(g[:, 2] < 1.60)[0]; p = g[k:]; s = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(p, axis=0), axis=1))]); M.append(np.stack([np.interp(np.linspace(0, s[-1], 24), s, p[:, j]) for j in range(3)], 1))
        p = np.mean(M, 0); s = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(p, axis=0), axis=1))]); runs[n] = np.stack([np.interp(np.linspace(0, s[-1], LINKS + 1), s, p[:, j]) for j in range(3)], 1); line(B, n, runs[n], 'Head')
    return G, runs
def carried(G, H, runs, sigma=.022):
    # Shares: every point of a lock between its own line and the nearest other, and along each between two links; the roots on the head.
    names = list(runs); own = np.array([names.index(w) for w in G.who])
    def go(p, B, ix):
        w = np.zeros((len(p), len(ix)), np.float32); D, T = [], []
        for n in names: q = runs[n]; a, d = q[:-1], np.diff(q, axis=0); l = (d * d).sum(1); x = p[:, None] - a[None]; t = np.clip((x * d[None]).sum(2) / l, 0, 1); e = np.linalg.norm(x - t[..., None] * d[None], axis=2); i = e.argmin(1); r = np.arange(len(p)); D.append(e[r, i]); T.append(i + t[r, i])
        D = np.array(D).T; T = np.array(T).T; r = np.arange(len(p)); D[r, own] *= .45; g = np.exp(-((D ** 2 - D.min(1, keepdims=True) ** 2) / sigma ** 2)); o = np.argsort(-g, 1)[:, 2:]; np.put_along_axis(g, o, 0, 1); g /= g.sum(1, keepdims=True); head = smooth(p[:, 2], 1.565, 1.605)
        for k, n in enumerate(names): t = np.clip(T[:, k] - .5, 0, LINKS - 1); i = np.floor(t).astype(int); f = t - i; b = np.array([ix[f'Sway_{n}_{q}'] for q in range(LINKS)]); np.add.at(w, (r, b[i]), g[:, k] * (1 - f)); np.add.at(w, (r, b[np.minimum(i + 1, LINKS - 1)]), g[:, k] * f)
        w *= (1 - head)[:, None]; w[:, ix['Head']] += head; return w
    return go
def black():
    # The hair sheet of the Sea Bishop's groom, strand for strand, as if it had never seen the sun.
    S = dict(strands.sheet()); l = S['col'] @ np.array((.35, .45, .20), np.float32); l = np.clip(l / np.percentile(l, 97), 0, 1); S['col'] = ramp(l.ravel() ** .8, (0., '020203'), (.35, '0b0a0c'), (.7, '1c191c'), (1., '3b3638')).reshape(S['col'].shape); S['rough'] = np.clip(S['rough'] * .92, .16, .6); return S
