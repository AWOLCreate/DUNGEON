# Sealed mechanism textures: tileable albedo, normal and metallic/smoothness maps for each entry of palette.json.
# Procedural and seeded, so a rerun gives the same pixels. No large soft noise on the metals: only fine grain, pits and
# scratches, so they never look like marble.  Run: python Art/SealedMechanism/textures.py   (numpy and Pillow)
import os, json
import numpy as np
from PIL import Image
here = os.path.dirname(os.path.abspath(__file__)); OUT = os.path.join(here, 'Textures'); os.makedirs(OUT, exist_ok=True)
PAL = {k: v for k, v in json.load(open(os.path.join(here, 'palette.json'))).items() if k[0] != '_'}
def rgb(h): return np.array([int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)])
def noise(n, lo, hi, rng, stretch=(1, 1)):
    """Periodic band-limited noise, unit deviation. lo..hi are cycles per tile."""
    fy, fx = np.meshgrid(np.fft.fftfreq(n, 1 / n) * stretch[1], np.fft.fftfreq(n, 1 / n) * stretch[0], indexing='ij')
    f = np.hypot(fx, fy); band = np.exp(-(np.log((f + 1e-6) / np.sqrt(lo * hi)) / np.log(hi / lo) * 1.6) ** 2) / (f + 1)
    v = np.fft.ifft2(np.fft.fft2(rng.standard_normal((n, n))) * band).real; return (v - v.mean()) / v.std()
def spots(n, count, r0, r1, rng):
    """Small round pits, wrapped at the edges."""
    a = np.zeros((n, n))
    for x, y, r in zip(rng.uniform(0, n, count), rng.uniform(0, n, count), rng.uniform(r0, r1, count)):
        k = int(r + 2); gx, gy = np.meshgrid(np.arange(-k, k + 1), np.arange(-k, k + 1)); d = np.clip(1 - np.hypot(gx, gy) / r, 0, 1)
        ix = (gx + int(x)) % n; iy = (gy + int(y)) % n; a[iy, ix] = np.maximum(a[iy, ix], d ** .6)
    return a
def scratches(n, count, length, rng):
    a = np.zeros((n, n))
    for _ in range(count):
        x, y = rng.uniform(0, n, 2); t = rng.uniform(0, np.pi); L = int(rng.uniform(.3, 1) * length); s = np.arange(L)
        a[(y + np.sin(t) * s).astype(int) % n, (x + np.cos(t) * s).astype(int) % n] = rng.uniform(.4, 1)
    return a
# Each recipe returns: brightness offset, height, normal strength, smoothness offset, stain amount, stain colour
def stone(n, r):
    g = noise(n, 60, 300, r); m = noise(n, 14, 60, r); p = spots(n, 900, 2, 9, r); c = np.exp(-(noise(n, 3, 14, r) / .035) ** 2) * (noise(n, 2, 6, r) > .7)
    return g * .06 + m * .022 - p * .14 - c * .22, g * .25 + m * .35 - p * 1.6 - c * 1.3, 2.2, -p * .1, np.clip(m * .10, 0, .15), '4c4f45'
def cast(n, r):
    g = noise(n, 90, 400, r); p = spots(n, 1300, 1.2, 4, r); s = scratches(n, 130, 120, r)
    return g * .05 - p * .22 + s * .16, g * .25 - p * 1.2 - s * .3, 1.3, -p * .25 + g * .03 + s * .1, p * .55, '4d7a68'
def forged(n, r):
    g = noise(n, 90, 400, r); h = noise(n, 18, 40, r); p = spots(n, 900, 1.5, 5, r); s = scratches(n, 120, 90, r)
    return g * .05 + h * .02 - p * .18 + s * .2, h * .22 + g * .15 - p * 1.0 - s * .25, 1.4, -p * .25 + g * .03 + s * .12, p * .4, '5c4030'
def brushed(n, r):
    g = noise(n, 60, 500, r, (.12, 1)); p = spots(n, 420, 1.2, 3.2, r); s = scratches(n, 260, 150, r)
    return g * .035 - p * .25 + s * .1, g * .14 - p * .9 - s * .3, .9, g * .035 - p * .25 - s * .05, p * .4, '4a3c22'
if __name__ == '__main__':
    for i, (name, p) in enumerate(PAL.items()):
        n = 1024 if p['texture'] in ('stone', 'cast') else 512; r = np.random.default_rng(4100 + i)
        v, h, k, sm, st, sc = globals()[p['texture']](n, r)
        col = rgb(p['hex']) * (1 + v[..., None]); st = np.clip(st, 0, 1)[..., None]; col = np.clip(col * (1 - st) + rgb(sc) * st, 0, 1)
        dx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * k * .25; dy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * k * .25
        nn = np.dstack([-dx, dy, np.ones_like(h)]); nn /= np.linalg.norm(nn, axis=2, keepdims=True)     # OpenGL green, as Unity wants
        sv = np.clip(p['smoothness'] + sm, .04, .95); me = np.clip(p['metallic'] * (1 - st[..., 0]), 0, 1)
        Image.fromarray((col * 255 + .5).astype(np.uint8)).save(os.path.join(OUT, name + '.png'))
        Image.fromarray((nn * 127.5 + 128).clip(0, 255).astype(np.uint8)).save(os.path.join(OUT, name + '_N.png'))
        Image.fromarray((np.dstack([me, me, me, sv]) * 255 + .5).astype(np.uint8)).save(os.path.join(OUT, name + '_M.png'))
        print('SEALED TEX', name, n)
