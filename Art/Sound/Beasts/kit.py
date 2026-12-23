"""What the creatures are made of, as sound. Arithmetic only: no recordings, no samples, no downloads.

throat()   a voice: two folds of flesh that really swing (Steinecke and Herzel's asymmetric two-mass model), so that a growl breaks
           up, a scream splits into two notes and a cry gives out the way real ones do; the breath tears between them; and the
           whole of it runs down a tube of the creature's own length whose jaw opens and shuts (a Kelly-Lochbaum waveguide).
struck()   a body that is hit: many short modes, none of them a clean note.
grains()   anything made of many small events: grit, claws, legs, rattling bone, bubbles.
rush()     air that is pushed aside: a blade, an arm, a wing.
drag()     stick and slip: wood that creaks, iron that groans, stone on stone.
48 kHz, one channel. Everything takes its chance from `rng`; seed() makes a take repeatable.
"""
import numpy as np
from numba import njit
from scipy import signal

SR = 48000
rng = np.random.default_rng(1)
def seed(k):
    global rng
    rng = np.random.default_rng(k)
def R(a, b): return float(rng.uniform(a, b))
def N(d): return max(1, int(round(d * SR)))
def T(d): return np.arange(N(d)) / SR
def white(n): return rng.standard_normal(n)
def sos(x, kind, f, o=2): return signal.sosfilt(signal.butter(o, np.clip(np.asarray(f, float), 10, SR * .47), kind, fs=SR, output='sos'), x)
def lp(x, f, o=2): return sos(x, 'low', f, o)
def hp(x, f, o=2): return sos(x, 'high', f, o)
def band(x, a, b, o=2): return hp(lp(x, b, o), a, o)
def line(d, *k):
    """A curve through (second, value) points, eased between them."""
    t = T(d); a = np.array(k, float); i = np.clip(np.searchsorted(a[:, 0], t, 'right') - 1, 0, len(a) - 2) if len(a) > 1 else None
    if i is None: return np.full(len(t), a[0, 1])
    u = np.clip((t - a[i, 0]) / np.maximum(a[i + 1, 0] - a[i, 0], 1e-6), 0, 1); u = u * u * (3 - 2 * u)
    return a[i, 1] + (a[i + 1, 1] - a[i, 1]) * u
def wander(n, rate, amount):
    """A slow random drift: about `rate` turns a second, `amount` its usual size."""
    k = max(4, int(n / SR * rate) + 4); p = rng.standard_normal(k); x = np.linspace(0, k - 3.01, n); i = x.astype(int); u = x - i; u = u * u * (3 - 2 * u)
    return (p[i] * (1 - u) + p[i + 1] * u) * amount
def mix(d, *parts):
    """Sounds laid into d seconds: (sound, second, gain)."""
    y = np.zeros(N(d))
    for x, s, g in parts:
        i = int(round(s * SR)); a = max(0, -i); i = max(0, i); k = min(len(x) - a, len(y) - i)
        if k > 0: y[i:i + k] += x[a:a + k] * g
    return y
def unit(x):
    """Brought to one loudness (its loudest twentieth of a second), so that gains in a mix mean the same for every ingredient."""
    k = N(.05); p = np.convolve(x * x, np.ones(k) / k, 'same') if len(x) > k else np.array([np.mean(x * x)])
    return x / (np.sqrt(p.max()) + 1e-12)
def fade(x, a=.002, b=.02):
    x = x.copy(); i, j = min(N(a), len(x)), min(N(b), len(x)); x[:i] *= np.linspace(0, 1, i); x[-j:] *= np.linspace(1, 0, j) ** 1.5; return x
def warm(x, drive=1.):
    """Pressed a little, as anything loud is by the air and the ear."""
    p = np.abs(x).max() + 1e-9; y = x / p * drive; return np.tanh(y + .12 * y * y) / np.tanh(drive) * p
def pitch(x, k):
    """The same thing, bigger (k under one) or smaller."""
    n = int(len(x) / k); return np.interp(np.arange(n) * k, np.arange(len(x)), x)

class Sound(np.ndarray):
    """A sound that can be laid over a longer or a shorter one, or shaped by a curve a sample too long."""
    def _fit(a, b):
        a, b = np.asarray(a), np.asarray(b)
        return a, b, a.ndim == 1 and b.ndim == 1 and len(a) != len(b) and min(len(a), len(b)) > 1
    def __add__(a, b):
        a, b, odd = Sound._fit(a, b)
        if not odd: return (a + b).view(Sound)
        y = np.zeros(max(len(a), len(b))); y[:len(a)] += a; y[:len(b)] += b; return y.view(Sound)
    __radd__ = __add__
    def __mul__(a, b):
        a, b, odd = Sound._fit(a, b)
        if not odd: return (a * b).view(Sound)
        n = min(len(a), len(b)); return (a[:n] * b[:n]).view(Sound)
    __rmul__ = __mul__
def sound(f):
    def g(*a, **k): return np.asarray(f(*a, **k)).view(Sound)
    g.__doc__ = f.__doc__; return g

# ---- The voice.
@njit(cache=True, fastmath=True)
def _folds(q, ps, asym, rest, nz, sr):
    m1, m2, k1, k2, kc, r, d1, l, rho = .125, .025, .08, .008, .025, .02, .25, 1.4, .00113
    n = len(q); out = np.zeros(n); fl = 0.; x = np.zeros(4); v = np.zeros(4); x[0] = x[2] = .01
    for i in range(n):
        dt = 1000. / sr * q[i]; Q = asym[i]; a0 = rest[i]
        a1 = a0 + l * (x[0] + x[2]); a2 = a0 + l * (x[1] + x[3]); am = min(a1, a2)
        P = ps[i] * (1 + .15 * nz[i])
        p1 = P * (1 - (am / a1) ** 2) if (am > 0 and a1 > 0) else (P if a1 > 0 else 0.)
        for s in range(2):
            c = 1. if s == 0 else Q
            j, k = 2 * s, 2 * s + 1
            h1 = 3 * k1 * c * a1 / (2 * l) if a1 < 0 else 0.
            h2 = 3 * k2 * c * a2 / (2 * l) if a2 < 0 else 0.
            f1 = l * d1 * p1 - r * v[j] - k1 * c * x[j] - h1 - kc * c * (x[j] - x[k])
            f2 = -r * v[k] - k2 * c * x[k] - h2 - kc * c * (x[k] - x[j])
            v[j] += dt * f1 * c / m1; v[k] += dt * f2 * c / m2
        for j in range(4):
            v[j] = min(3., max(-3., v[j])); x[j] = min(1., max(-1., x[j] + dt * v[j]))
        # The air in the throat has weight: it is slow to start and is cut off when the folds meet. That cut is what gives a voice its edge.
        w = am / .16; g = dt * 1.1
        if w > .01 and P > 0:
            h = g / (w * w); fl = (-1 + np.sqrt(1 + 4 * h * (fl + g))) / (2 * h)
        else: fl *= .35
        out[i] = fl * np.sqrt(max(P, 0.) / .012)
    return out

@njit(cache=True, fastmath=True)
def _tube(u, area, hop, loss, lip, glot, dull):
    fr, n = area.shape; f = np.zeros(n); b = np.zeros(n); out = np.zeros(len(u)); k = np.zeros(n - 1); lz = 0.
    f2 = np.zeros(n); b2 = np.zeros(n)
    for i in range(len(u)):
        if i % 16 == 0:
            g = min(fr - 1.001, i / hop); a = int(g); w = g - a
            for s in range(n - 1):
                A = area[a, s] * (1 - w) + area[a + 1, s] * w; B = area[a, s + 1] * (1 - w) + area[a + 1, s + 1] * w
                k[s] = (A - B) / (A + B)
        f2[0] = b[0] * glot + u[i]
        lz += dull * (f[n - 1] - lz); b2[n - 1] = -lip * lz
        for s in range(n - 1):
            d = k[s] * (f[s] - b[s + 1])
            f2[s + 1] = f[s] + d; b2[s] = b[s + 1] + d
        out[i] = f[n - 1] - b2[n - 1]
        for s in range(n): f[s] = f2[s] * loss; b[s] = b2[s] * loss
    return out

def tube(length, d, jaw, tongue=.45, narrow=.35, throat_=.6, wide=4.):
    """The shape of the way out, over d seconds: jaw 0 shut to 1 gaping, `tongue` where along it is narrowest, `narrow` how far it shuts there."""
    n = max(5, int(round(length / 34000 * SR * 2))); hop = 192; fr = int(d * SR * 2 / hop) + 3; x = np.linspace(0, 1, n)
    j = np.interp(np.linspace(0, d, fr), np.linspace(0, d, len(jaw)), jaw) if np.ndim(jaw) else np.full(fr, jaw)
    A = np.empty((fr, n)); bump = np.exp(-((x - tongue) / .13) ** 2); mouth = np.clip((x - .45) / .55, 0, 1)
    for i in range(fr): A[i] = np.maximum(.06, (throat_ + 1.6 * np.clip(x / .3, 0, 1)) * (1 - mouth) + mouth * (.25 + wide * j[i]) * (.5 + .5 * mouth)) * (1 - bump * narrow)
    return A, hop

def throat(d, f0, press, length, jaw=.5, asym=.9, rest=.012, breath=.25, edge=.22, rough=.02, chest=.0, flutter=0., rate=28., tongue=.45, narrow=.35, wide=4., bright=.55, damp=.9962, tone=1., dark=None):
    """d seconds. f0: curve or number, Hz. press: how hard it is driven, 0 silent, .3 soft, 1 full, 2 forced. asym: under .6 the two folds disagree
    and the voice breaks up. breath: noise torn off the flow. flutter/rate: slack flesh above the folds, beating. chest: what comes through the ribs."""
    dark = dark or 1800 * (13 / length) ** .7
    n = N(d); up = 2 * n; s = lambda v: np.interp(np.arange(up) / 2, np.arange(n), v) if np.ndim(v) else np.full(up, float(v))
    fr = (np.asarray(f0) if np.ndim(f0) else np.full(n, float(f0))) * np.exp(wander(n, 9, rough) + wander(n, 45, rough * .5))
    pr = np.clip((np.asarray(press) if np.ndim(press) else np.full(n, float(press))) * (1 + wander(n, 14, .06) + wander(n, 5, .13)), 0, None)
    nz = lp(white(up), 9000) * 2
    base = np.interp(s(asym), (.45, .52, .6, .8, 1.), (59, 68, 83, 120, 140.))
    U = _folds(s(fr) / base, s(pr) * .012, s(asym), s(rest), nz, SR * 2.)
    drive = np.sqrt(np.clip(s(pr), 0, 3))
    U = np.minimum(U, 6)
    if flutter > 0:
        ph = np.cumsum(rate * np.exp(wander(n, 7, .13))) / SR; fl = np.exp(-6 * np.mod(ph, 1)) * 1.6; U = U * (1 - flutter + flutter * s(lp(fl, 400)))
    air = signal.sosfilt(signal.butter(1, 1500, 'low', fs=SR * 2, output='sos'), white(up)) * 5
    # Each time the folds meet they cut the air off, and that blow is what rings the throat: sharp when it is driven hard, blunt when soft.
    k = signal.argrelmin(signal.sosfilt(signal.butter(2, 3000, fs=SR * 2, output='sos'), U), order=max(3, int(SR * 2 / 9000)))[0]; hit = np.zeros(up)
    if len(k) > 1:
        top = np.maximum.reduceat(U, np.concatenate(([0], k[:-1]))); hit[k] = np.clip(top - U[k], 0, 6) * np.exp(rng.normal(0, .12 + rough * 3, len(k)))
    tau = edge * .001; hit = signal.lfilter([1], [1, -np.exp(-1 / (SR * 2 * tau))], hit) * (1 - np.exp(-1 / (SR * 2 * tau))) * tau * SR * 2
    hit -= signal.lfilter([1], [1, -np.exp(-1 / (SR * .008))], hit) / (SR * .008)
    x = -hit * tone + (np.diff(U, prepend=0) * SR * 2 / 2600) * tone
    blow = signal.lfilter([1], [1, -np.exp(-1 / (SR * 2 * .0022))], np.abs(hit)) / 60
    x = x + air * breath * (.10 * drive + 1.1 * np.minimum(blow, 1.5) + .12 * np.clip(U, 0, 2)) * (1 if tone else 3) * .22
    A, hop = tube(length, d, jaw, tongue, narrow, wide=wide)
    y = _tube(x, A, hop, damp, .86, .72, bright)
    y = signal.resample_poly(y, 1, 2)[:n]; y = lp(lp(y, dark, 1), max(3600, dark * 2.2), 2)
    # The mouth itself: one broad resonance that climbs as the jaw drops. It is what makes a call open and shut.
    j = np.interp(np.linspace(0, 1, n), np.linspace(0, 1, len(jaw)), jaw) if np.ndim(jaw) else np.full(n, float(jaw)); F = (430 + 1050 * j) * (15 / length) ** .45
    y = np.asarray(y) * .55 + 1.25 * np.asarray(sweep(y, F, 2.3)) + .6 * np.asarray(sweep(y, F * 2.25, 3.2))
    if chest: y = y / (y.std() + 1e-9) + chest * unit(lp(signal.resample_poly(U, 1, 2)[:n] - U.mean(), 260, 3)) * 1.0
    return hp(y, 38) * np.minimum(1, np.arange(n) / 200.)

def whisper(d, press, length, jaw=.4, **k): return throat(d, 90, press, length, jaw, rest=.3, breath=1., tone=.0, **k)

# ---- Struck bodies.
def struck(d, f, decay, modes=14, spread=2.2, soft=.0015, top=9000, lean=.8, jitter=.06):
    """A body about f Hz deep, ringing `decay` seconds at the bottom and less above. soft: how blunt the thing that hits it, seconds."""
    t = T(d); y = np.zeros(len(t))
    for k in range(modes):
        q = f * (1 + spread * k * (1 + .07 * k) * .5) * np.exp(rng.normal(0, jitter))
        if q > top: break
        y += np.sin(2 * np.pi * q * t + R(0, 6.28)) * np.exp(-t / (decay * (f / q) ** .7 * R(.6, 1.3))) * R(.4, 1) * (f / q) ** lean
    h = np.exp(-T(soft * 6) / soft) * (1 + .5 * white(N(soft * 6))); y = signal.fftconvolve(y, h)[:len(t)] / h.sum(); k = len(t) // 4; y[-k:] *= np.linspace(1, 0, k) ** 2; return y
def thud(d=.5, f=70, decay=.11, soft=.004, slap=.35, dull=900):
    """Weight that lands: the floor gives, and a short dull slap over it."""
    t = T(d); fr = f * (1 + .9 * np.exp(-t / .018)); y = np.sin(2 * np.pi * np.cumsum(fr) / SR) * np.exp(-t / decay) * (1 - np.exp(-t / soft))
    return y + slap * lp(white(len(t)), dull, 3) * np.exp(-t / .028) * 2.2 + .25 * lp(white(len(t)), 220) * np.exp(-t / (decay * 1.3)) * 4
def grains(d, rate, make, shape=None, vary=.6):
    """Many small things, `rate` a second where shape is 1."""
    n = N(d); y = np.zeros(n + SR); s = shape if shape is not None else np.ones(n); bank = [make() for _ in range(10)]
    for i in np.flatnonzero(rng.random(n) < rate * np.clip(s, 0, None) / SR):
        b = bank[rng.integers(10)]; y[i:i + len(b)] += b[:len(y) - i] * R(1 - vary, 1) * min(1, s[i] ** .5)
    return y[:n]
def beats(d, times, make, gain=None):
    return mix(d, *[(make(), t, 1 if gain is None else gain[i]) for i, t in enumerate(times)])
def grit(d, rate=160, lo=500, hi=3200, shape=None):
    def g(): f = R(lo, hi); u = T(R(.004, .018)); return np.sin(2 * np.pi * f * u + R(0, 6)) * np.exp(-u / R(.0015, .005)) * R(.3, 1) + band(white(len(u)), f * .6, f * 1.5) * np.exp(-u / .003)
    return grains(d, rate, g, shape)
def bone(f=None, d=.12): return struck(d, f or R(420, 900), R(.012, .024), 7, 1.7, .0004, 6500, .55)
def tooth(d=.09, f=None): return struck(d, f or R(1100, 1700), R(.007, .012), 6, 1.5, .0003, 7000, .5)
def shell(d=.12, f=None): return struck(d, f or R(700, 1300), R(.008, .016), 8, 1.4, .0005, 6000, .45)
def iron(d=.8, f=160, decay=.22, soft=.0012, top=4200): return struck(d, f, decay, 22, 1.15, soft, top, .5, .09)
def glass(d=.5, f=None): return struck(d, f or R(900, 1700), R(.05, .12), 8, 1.9, .0004, 6500, .75)
def wood(d=.3, f=None): return struck(d, f or R(170, 300), R(.03, .05), 9, 1.6, .001, 3800, .7)
def stone(d=.4, f=None): return struck(d, f or R(180, 340), R(.018, .035), 12, 1.3, .0012, 4200, .45) + .5 * thud(d, 75, .06)

# ---- Air.
@njit(cache=True, fastmath=True)
def _svf(x, f, q, sr):
    lo = bd = 0.; y = np.zeros(len(x))
    for i in range(len(x)):
        g = np.tan(np.pi * min(f[i], sr * .45) / sr); k = 1 / q; a = 1 / (1 + g * (g + k)); v = a * (bd + g * (x[i] - lo)); w = lo + g * v
        bd = 2 * v - bd; lo = 2 * w - lo; y[i] = v
    return y
def sweep(x, f, q=1.2): return _svf(np.ascontiguousarray(x, dtype=np.float64), np.ascontiguousarray(np.broadcast_to(f, x.shape), dtype=np.float64), float(q), float(SR))
def rush(d, peak, lo, hi, sharp=2.2, body=.5, q=1.1):
    """Air pushed aside, fastest at `peak` seconds: its colour climbs from lo to hi Hz with the speed and falls again."""
    t = T(d); v = np.where(t < peak, np.exp(-((t - peak) / (peak * .42 + 1e-3)) ** 2), np.exp(-((t - peak) / ((d - peak) * .36 + 1e-3)) ** 2)); f = lo + (hi - lo) * v ** 1.3
    w = white(len(t)); gust = 1 + wander(len(t), 60, .28) + wander(len(t), 22, .2)
    return (sweep(w, f, q) + .5 * sweep(w, f * 1.9, q) * v + body * 1.6 * sweep(white(len(t)), f * .38, 1.4)) * v ** sharp * np.clip(gust, .1, 2)
def blade(d, peak, lo=350, hi=1900, ring=0., f=900):
    y = rush(d, peak, lo, hi, 2.6, .35, 1.5)
    if ring: y = unit(y) + ring * unit(mix(d, (iron(d, f, .2, .0008, 5200), peak * .6, 1)) * np.minimum(1, T(d) / peak))
    y = np.asarray(y).copy(); k = len(y) // 3; y[-k:] *= np.linspace(1, 0, k) ** 2; return y
def flap(d=.22, f=70, leather=.5):
    """One beat of a skin wing: a push of air you feel, then the skin going taut."""
    t = T(d); e = np.exp(-((t - d * .32) / (d * .16)) ** 2)
    return np.sin(2 * np.pi * f * t) * e * .7 + band(white(len(t)), 90, 700) * e * 1.3 + leather * band(white(len(t)), 600, 2300) * np.exp(-((t - d * .45) / (d * .07)) ** 2) * (1 + wander(len(t), 90, .6))
def hiss(d, lo=900, hi=4200, env=None, grain=.35):
    y = band(white(N(d)), lo, hi) * (1 + wander(N(d), 70, grain)); return y * (env if env is not None else 1)
def steam(d, env, dark=2600): return (band(white(N(d)), 180, dark, 1) + .6 * sweep(white(N(d)), 700 + 500 * env, 2)) * env * (1 + wander(N(d), 40, .25))
def fire(d, env, low=90):
    n = N(d); lick = np.clip(1 + wander(n, 11, .5) + wander(n, 27, .3), .1, 3)
    return (band(white(n), low, 480) * 1.6 + .5 * band(white(n), 400, 1900) * lick) * lick * env + .5 * grit(d, 26, 700, 2400, env)

# ---- Stick and slip.
def drag(d, rate, bodies, env, uneven=.35, low=80, high=3800):
    """Two things rubbed together: they stick, load up and slip `rate` times a second (a curve or a number), into bodies [(Hz, Q, gain)]."""
    n = N(d); r = np.broadcast_to(rate, n) * np.exp(wander(n, 13, uneven)); ph = np.cumsum(r) / SR; i = np.flatnonzero(np.diff(np.floor(ph)) > 0); x = np.zeros(n); x[i] = rng.uniform(.3, 1, len(i))
    x = signal.fftconvolve(x, np.exp(-T(.004) / .0006) * (1 + .7 * white(N(.004))))[:n] + .03 * white(n); y = np.zeros(n)
    for f, q, g in bodies: y += sweep(x, f * np.exp(wander(n, 5, .03)), q) * g
    return band(y, low, high) * env
def creak(d, f=11, to=26, env=None, size=1.):
    n = N(d); e = env if env is not None else line(d, (0, 0), (.06, 1), (d * .7, .9), (d, 0))
    return drag(d, np.linspace(f, to, n), [(310 * size, 14, 1), (520 * size, 16, .9), (840 * size, 18, .7), (1380 * size, 14, .4), (190 * size, 9, .6)], e, .3)
def groan(d, f, env, dark=1700):
    """A great piece of iron taking a load."""
    n = N(d); b = f * np.exp(wander(n, 2.2, .07)); return drag(d, b, [(f * k, 16, g) for k, g in ((1, 1), (2.07, .8), (3.4, .6), (5.1, .5), (7.3, .35))] + [(330, 5, .3)], env, .06, 45, dark)
def grind(d, env, dark=1500):
    n = N(d); return (band(white(n), 70, 420) * (1 + wander(n, 34, .7)) * 1.6 + band(white(n), 300, dark) * np.clip(wander(n, 55, .9), 0, 3)) * env + .5 * grit(d, 90, 300, 1500, env)

# ---- Wet.
def bubble(f=None):
    f = f or R(160, 700); u = T(R(.03, .08)); return np.sin(2 * np.pi * np.cumsum(f * (1 + 9 * u)) / SR) * np.exp(-u / (4.5 / f + .006)) * (1 - np.exp(-u / .0008))
def gurgle(d, rate=45, lo=130, hi=620, env=None): return grains(d, rate, lambda: bubble(R(lo, hi)), env)
def spit(d=.18, dark=2600):
    t = T(d); return band(white(len(t)), 300, dark) * np.exp(-t / .03) * np.clip(1 + wander(len(t), 120, .9), 0, 3) + .6 * gurgle(d, 90, 300, 1100, np.exp(-t / .06))
def splat(d=.3, f=95): return .8 * thud(d, f, .05, .003, .8, 1500) + .7 * unit(spit(d, 2200))
def jaws(size=1., wet=.6, d=.3):
    """Teeth meeting: the clack, the hollow of the mouth shutting, and what is wet in it."""
    return mix(d, (unit(tooth(.09, 1250 / size)), 0, .8), (unit(tooth(.09, 1500 / size)), R(.004, .009), .55), (unit(struck(.14, 300 / size, .022, 5, 1.6, .001, 2500)), 0, .9), (unit(spit(.16, 2600)), .004, wet * .55), (unit(thud(.2, 120 / size, .035)), 0, .5))
def tear(d=.4):
    e = line(d, (0, 0), (.02, 1), (d * .5, .6), (d, 0)); return drag(d, 130, [(420, 3, 1), (900, 3, .8), (1700, 3, .5)], e, .6) + .5 * gurgle(d, 60, 200, 800, e)

for _n in ('unit', 'mix', 'fade', 'warm', 'pitch', 'throat', 'whisper', 'struck', 'thud', 'grains', 'beats', 'grit', 'bone', 'tooth', 'shell', 'iron', 'glass', 'wood', 'stone', 'rush', 'blade', 'flap', 'hiss', 'steam', 'fire',
           'drag', 'creak', 'groan', 'grind', 'bubble', 'gurgle', 'spit', 'splat', 'jaws', 'tear', 'sweep', 'band', 'line'): globals()[_n] = sound(globals()[_n])

# ---- The end of the chain.
_A = lambda f: (12194 ** 2 * f ** 4) / ((f ** 2 + 20.6 ** 2) * np.sqrt((f ** 2 + 107.7 ** 2) * (f ** 2 + 737.9 ** 2)) * (f ** 2 + 12194 ** 2)) * 1.2589
def heard(x):
    """How loud the loudest tenth of a second is to the ear (A-weighted, dB below full)."""
    n = 1 << int(np.ceil(np.log2(len(x) + 1))); f = np.fft.rfftfreq(n, 1 / SR); y = np.fft.irfft(np.fft.rfft(x, n) * _A(np.maximum(f, 1e-3)), n)[:len(x)]; k = N(.1)
    p = np.convolve(y * y, np.ones(k) / k, 'valid') if len(y) > k else np.array([np.sum(y * y) / k]); return 10 * np.log10(p.max() + 1e-14)
def soften(x, above=3400, down=7.):
    """A shelf: everything above `above` is lowered. The person finds bright sounds hurtful."""
    n = 1 << int(np.ceil(np.log2(len(x) * 2))); f = np.fft.rfftfreq(n, 1 / SR); g = 10 ** (-down / 20 / (1 + (above / np.maximum(f, 1)) ** 3)); g = g / np.sqrt(1 + (f / 9500) ** 6); return np.fft.irfft(np.fft.rfft(x, n) * g, n)[:len(x)]
def near(x, wet=.07, size=1.):
    """A few early echoes off floor and walls, so nothing sounds as if it were made in an empty page. The game adds the room itself."""
    y = x.copy()
    for d, g in ((.0063, .5), (.0112, -.42), (.0171, .36), (.0239, .3), (.0331, -.24), (.0437, .18)):
        i = N(d * size); y[i:] += lp(x, 2600, 1)[:-i] * g * wet * 3 if i < len(x) else 0
    return y
def finish(x, loud=-19., top=.9, down=7., wet=.07, low=34, a=.0015, b=.03, drive=1.1):
    """Shelf, near echoes, pressed, faded, and set to `loud` as the ear hears it; peaks past `top` are bent over, not cut."""
    x = np.asarray(x, float)
    x = near(soften(hp(x - x.mean(), low), down=down), wet); x = np.asarray(fade(warm(x, drive), a, b))
    for _ in range(4):
        x = x * 10 ** ((loud - heard(x)) / 20); p = np.abs(x); k = top * .6
        if p.max() <= top: break
        x = np.where(p > k, np.sign(x) * (k + (top - k) * np.tanh((p - k) / (top - k))), x)
    return x
