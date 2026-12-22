# The noises of ../sculpt/clay.c, without Blender. Points in, one number a point out.
import os, ctypes, subprocess, numpy as np
_h = os.path.dirname(os.path.abspath(__file__)); _s = os.path.join(_h, '..', 'sculpt', 'clay.c'); _so = '/tmp/clay.so'
if not os.path.exists(_so) or os.path.getmtime(_so) < os.path.getmtime(_s): subprocess.run(['gcc', '-O3', '-march=native', '-ffast-math', '-fopenmp', '-shared', '-fPIC', _s, '-o', _so, '-lm'], check=True)
_c = ctypes.CDLL(_so); _F = ctypes.POINTER(ctypes.c_float); _p = lambda a: a.ctypes.data_as(_F)
def fbm(p, scale, octaves=5, gain=.5): p = np.ascontiguousarray(p, np.float32); o = np.empty(len(p), np.float32); _c.fbm(_p(p), ctypes.c_long(len(p)), ctypes.c_float(scale), octaves, ctypes.c_float(gain), _p(o)); return o
def cells(p, scale, loose=1.): p = np.ascontiguousarray(p, np.float32); a, b = np.empty(len(p), np.float32), np.empty(len(p), np.float32); _c.cells(_p(p), ctypes.c_long(len(p)), ctypes.c_float(scale), ctypes.c_float(loose), _p(a), _p(b)); return a, b
def smooth(x, a, b): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def rnd(*k):
    # A steady number 0..1 for each combination of whole numbers.
    x = np.zeros_like(np.asarray(k[0], np.float64))
    for i, q in enumerate(k): x = x * 57.31 + np.asarray(q, np.float64) * (127.1 + 184.6 * i)
    x = np.sin(x) * 43758.5453; return (x - np.floor(x)).astype(np.float32)
def srgb(h): h = h.lstrip('#'); c = np.array([int(h[i:i + 2], 16) for i in (0, 2, 4)], np.float32) / 255; return np.where(c <= .04045, c / 12.92, ((c + .055) / 1.055) ** 2.4).astype(np.float32)
def ramp(x, *stops):
    x = np.asarray(x, np.float32); ps = [s[0] for s in stops]; cs = np.array([srgb(s[1]) for s in stops]); return np.stack([np.interp(x, ps, cs[:, k]) for k in range(3)], 1).astype(np.float32)
def mix(a, b, t): return a + (b - a) * np.asarray(t, np.float32)[:, None]
