"""Solid noise (points in, one number a point out) and small colour helpers."""
import os, ctypes, subprocess, numpy as np
_h = os.path.dirname(os.path.abspath(__file__)); _s = _h + '/forge.c'; _so = '/tmp/forge.so'
if not os.path.exists(_so) or os.path.getmtime(_so) < os.path.getmtime(_s):
    subprocess.run(['gcc', '-O3', '-march=native', '-ffast-math', '-fopenmp', '-shared', '-fPIC', _s, '-o', _so, '-lm'], check=True)
C = ctypes.CDLL(_so); _F = ctypes.POINTER(ctypes.c_float); _I = ctypes.POINTER(ctypes.c_int)
fp = lambda a: a.ctypes.data_as(_F)
ip = lambda a: a.ctypes.data_as(_I)


def fbm(p, scale, octaves=5, gain=.5):
    """About -1..1. scale: features per metre."""
    p = np.ascontiguousarray(p, np.float32); o = np.empty(len(p), np.float32)
    C.fbm(fp(p), ctypes.c_long(len(p)), ctypes.c_float(scale), octaves, ctypes.c_float(gain), fp(o)); return o


def cells(p, scale, loose=1.):
    p = np.ascontiguousarray(p, np.float32); a, b, c = (np.empty(len(p), np.float32) for _ in range(3))
    C.cells(fp(p), ctypes.c_long(len(p)), ctypes.c_float(scale), ctypes.c_float(loose), fp(a), fp(b), fp(c)); return a, b, c


def step(x, a, b):
    t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)


def rnd(*k):
    x = np.zeros_like(np.asarray(k[0], np.float64))
    for i, q in enumerate(k):
        x = x * 57.31 + np.asarray(q, np.float64) * (127.1 + 184.6 * i)
    x = np.sin(x) * 43758.5453; return (x - np.floor(x)).astype(np.float32)


def lin(h):
    """'8a7b60' (as seen on screen) to linear."""
    c = np.array([int(h[i:i + 2], 16) for i in (0, 2, 4)], np.float32) / 255
    return np.where(c <= .04045, c / 12.92, ((c + .055) / 1.055) ** 2.4).astype(np.float32)


def ramp(x, *stops):
    x = np.asarray(x, np.float32); cs = np.array([lin(s[1]) for s in stops])
    return np.stack([np.interp(x, [s[0] for s in stops], cs[:, k]) for k in range(3)], 1).astype(np.float32)


def mix(a, b, t):
    return a + (b - a) * np.asarray(t, np.float32)[:, None]


def srgb(x):
    x = np.clip(x, 0, 1); return np.where(x <= .0031308, x * 12.92, 1.055 * np.maximum(x, 1e-9) ** (1 / 2.4) - .055)
