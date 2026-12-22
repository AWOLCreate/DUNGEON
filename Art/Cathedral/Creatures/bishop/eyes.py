# His eyes: the only light he carries. A dark globe, a sea-green iris drawn thread by thread, an upright slit.
from flesh import *
from bake import *


def globes(h, seg=28, ring=12):
    # Two caps of a ball (the back is never seen), a little cornea on each. Texture: a disc, the middle of the eye in its middle.
    out = []
    hv = h.v
    for s, sg in (('l', 1), ('r', -1)):
        p = hv[h.verts(f'helper-{s}-eye')]; c = (p.min(0) + p.max(0)) / 2; r = float((p.max(0) - p.min(0))[[0, 2]].mean() / 2); look = np.array((sg * .035, -1, -.03)); look /= np.linalg.norm(look); x = np.cross(look, (0, 0, 1)) * -1; x /= np.linalg.norm(x); z = np.cross(x, look) * -1; z = np.cross(look, x); v, t, f = [c + look * (r * 1.045)], [(.5, .5)], []
        for i in range(1, ring + 1):
            a = i / ring * radians(100); q = r * (1 + .045 * ramp01(a, .55, .25))
            for j in range(seg): b = 2 * pi * j / seg; v.append(c + look * cos(a) * q + (x * cos(b) + np.array((0, 0, 1.)) * sin(b)) * sin(a) * q); k = .49 * i / ring; t.append((.5 + k * cos(b), .5 + k * sin(b)))
        for j in range(0, seg, 2): f.append([0, 1 + j, 1 + (j + 1) % seg, 1 + (j + 2) % seg])
        for i in range(ring - 1):
            for j in range(seg): a, b = 1 + i * seg, 1 + (i + 1) * seg; f.append([a + j, b + j, b + (j + 1) % seg, a + (j + 1) % seg])
        v, f = np.array(v), np.array(f); n = np.cross(v[f[:, 2]] - v[f[:, 0]], v[f[:, 3]] - v[f[:, 1]]); f = f[:, ::-1] if (n * (v[f].mean(1) - c)).sum() < 0 else f; m = Mesh(v, f, np.array(t), f.copy()); m.c, m.r, m.look = c, r, look; out.append(m)
    return out


def iris(size=512):
    y, x = np.mgrid[0:size, 0:size].astype(np.float32); x, y = (x + .5) / size * 2 - 1, 1 - (y + .5) / size * 2; r = np.sqrt(x * x + y * y) / .98 * 100; a = np.arctan2(y, x)      # r in degrees from the middle of the eye
    p = np.stack([np.cos(a) * 3, np.sin(a) * 3, r * .02], 2).reshape(-1, 3); threads = fbm(p, 9., 5, .62).reshape(size, size); threads2 = fbm(p + 5, 26., 3, .6).reshape(size, size); blot = fbm(np.stack([x, y, x * 0], 2).reshape(-1, 3), 3., 5).reshape(size, size); R = 36 + 1.5 * blot; ir = smooth(r, R + 1.5, R - 1.5)
    slit = smooth(abs(x) * 100 / .98, 1.0 + 5.2 * np.sqrt(np.clip(1 - (y * 100 / .98 / 30) ** 2, 0, 1)), .2 + 4.0 * np.sqrt(np.clip(1 - (y * 100 / .98 / 30) ** 2, 0, 1))) * (abs(y) * 100 / .98 < 30.5); ring = smooth(r, R - 9, R - 1); inner = smooth(r, 18, 5)
    col = ramp((.42 + .8 * threads + .35 * threads2 + .25 * inner).ravel(), (.0, '06201e'), (.35, '0f5a50'), (.65, '2fae95'), (1., 'c9f7e2')).reshape(size, size, 3); col = col * (1 - .85 * ring[..., None]); veins = smooth(abs(fbm(p * np.array((1, 1, 6), np.float32), 4., 4, .6)), .05, .0).reshape(size, size) * smooth(r, 40, 62); white = ramp((.5 + .8 * blot).ravel(), (0., '2a1a12'), (1., '5a4632')).reshape(size, size, 3); white = white * (1 - .7 * smooth(r, 52, 36))[..., None]; white = white + (srgb('5a1610') - white) * (veins * .6)[..., None]
    c = white * (1 - ir[..., None]) + col * ir[..., None]; c = c * (1 - .97 * (slit * ir)[..., None]); glow = (np.clip(.10 + .55 * threads + .9 * inner, .02, 1.2) * ir * (1 - ring) ** 1.5 * (1 - slit))[..., None] * srgb('46f0cf'); return dict(col=c.astype(np.float32), rough=np.full((size, size), .07, np.float32) + .10 * smooth(r, 44, 60), glow=glow.astype(np.float32))
