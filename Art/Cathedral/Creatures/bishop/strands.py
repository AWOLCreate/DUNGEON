# The hair sheet: eight locks laid side by side, each drawn strand by strand (roots at the top), then the colours, relief and cut-out taken from them.
from bake import *
KINDS = 8; SIZE = 2048


def lock(w, h, n, seed, fill=.94, point=.62, braid=.10, thick=3.0, stray=.05, part=2, short=.80):
    # n strands in a w by h strip, wet: they lie together in 'part' cords that cross one another a little and run out to a point from 'point' on.
    # Returns cover, side-on normal (x), number of the strand, how deep it lies.
    r = np.random.default_rng(seed); cov = np.zeros((h, w), np.float32); nx = np.zeros((h, w), np.float32); idn = np.zeros((h, w), np.float32); dep = np.zeros((h, w), np.float32); t = (np.arange(h) + .5) / h; hub = (np.arange(part) + .5) / part + r.uniform(-.06, .06, part); ph = r.uniform(0, 6.283, part); fr = r.uniform(.8, 1.5, part); end = np.sort(r.uniform(.86, 1., part))[::-1]
    for j in range(n):
        z = j / n; c = int(r.integers(0, part)); off = r.normal(0, .42); off = np.clip(off, -1, 1) / part * .62; free = r.random() < stray; L = end[c] * (r.uniform(short, 1.) if not free else r.uniform(.45, .95)); close = 1 - .90 * smooth(t, point * r.uniform(.9, 1.05), L * 1.02); cx = .5 + fill * (hub[c] - .5) * (.45 + .55 * np.cos(2 * pi_ * fr[c] * t + ph[c]) * braid * 4 + .30 * (1 - t)) * close; x = cx + fill * off * (1.15 - .35 * smooth(t, .0, .4)) * close + .010 * np.sin(t * r.uniform(9, 26) + r.uniform(0, 6)) * (.4 + t) + (r.uniform(-.22, .22) * t ** 1.5 if free else 0); x = np.clip(x, .015, .985) * w; th = thick * r.uniform(.7, 1.3) * np.clip((1 - t / L) * 3.4, 0, 1) ** .6; th[t > L] = 0; th[t < r.uniform(0, .05)] = 0; ident = r.random()
        for q in range(-int(thick) - 1, int(thick) + 2):
            px = np.floor(x).astype(int) + q; o = (px + .5 - x); hit = (abs(o) < th * .5 + .35) & (px >= 0) & (px < w) & (th > .12); y = np.flatnonzero(hit); p = px[hit]; a = np.clip(th[hit] * .5 + .5 - abs(o[hit]), 0, 1); u = np.clip(o[hit] / np.maximum(th[hit] * .5, .5), -1, 1); cov[y, p] = np.maximum(cov[y, p], a); s = a > .35; nx[y[s], p[s]] = u[s]; idn[y[s], p[s]] = ident; dep[y[s], p[s]] = z
    return cov, nx, idn, dep


HOW = [dict(n=230, part=2, point=.62), dict(n=230, part=3, point=.58, braid=.13), dict(n=220, part=2, point=.70, braid=.14), dict(n=210, part=3, point=.66), dict(n=130, part=2, point=.55, braid=.16, fill=.90), dict(n=110, part=2, point=.50, braid=.18, fill=.86, stray=.12), dict(n=36, part=2, point=.45, fill=.80, stray=.5, thick=2.6), dict(n=20, part=1, point=.40, fill=.7, stray=.6, thick=2.6)]
def sheet():
    w = SIZE // KINDS; C, NX, I, D, B = (np.zeros((SIZE, SIZE), np.float32) for _ in range(5))
    for i, k in enumerate(HOW): c, nx, idn, d = lock(w - 8, SIZE, seed=40 + i, **k); a = slice(i * w + 4, (i + 1) * w - 4); C[:, a], NX[:, a], I[:, a], D[:, a] = c, nx, idn, d; cv = cv2.GaussianBlur((c > .3).astype(np.float32), (0, 0), 14); g = np.gradient(cv, axis=1); B[:, a] = np.clip(-g * 55, -1, 1)      # B: each cord is round as a whole, and shines along its crown
    hit = C > .02; v = np.broadcast_to(((np.arange(SIZE) + .5) / SIZE)[:, None], C.shape).astype(np.float32); shade = cv2.GaussianBlur(D * hit, (0, 0), 3) / np.maximum(cv2.GaussianBlur(hit.astype(np.float32), (0, 0), 3), 1e-3)
    g = .5 + fbm(np.stack([np.arange(SIZE)[None].repeat(SIZE, 0).ravel() * .02, v.ravel() * 1.3, I.ravel() * 9], 1).astype(np.float32), 1., 4).reshape(C.shape); x = np.clip(.10 + .40 * v + .40 * (I - .5) + .22 * (g - .5), 0, 1); col = ramp(x.ravel(), (.0, '1a0a06'), (.30, '3a150a'), (.60, '66280f'), (.85, '92481c'), (1., 'b9743a')).reshape(SIZE, SIZE, 3); grey = smooth(I, .93, .94)[..., None]; col = col * (1 - grey) + grey * ramp((.35 + .5 * g).ravel(), (0., '32251e'), (1., '6b5948')).reshape(SIZE, SIZE, 3)
    ao = np.clip(.45 + .55 * smooth(D - shade + .5, .12, .62), 0, 1); q = np.clip(NX * .50 + B * .62, -.95, .95); n = np.stack([q, q * 0, np.sqrt(np.clip(1 - q ** 2, .05, 1))], 2); n /= np.linalg.norm(n, axis=2, keepdims=True); bleed(hit, col, n, ao, px=40); return dict(col=col.astype(np.float32), alpha=C, normal=n.astype(np.float32), ao=ao.astype(np.float32), rough=np.clip(.27 + .12 * (I - .5) + .12 * (1 - ao), .12, .6).astype(np.float32))
if __name__ == '__main__':
    import time; T = time.time(); s = sheet(); print(round(time.time() - T, 1)); a = s['alpha'][..., None]; im = tosrgb(s['col'] * s['ao'][..., None] * (.35 + .65 * s['normal'][..., 2:] ** 2) * 1.6) * a + .25 * (1 - a); cv2.imwrite('/tmp/strands.png', (np.clip(im, 0, 1) * 255).astype(np.uint8)[..., ::-1][::2, ::2])
