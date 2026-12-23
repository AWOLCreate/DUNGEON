# The fires of a creature as the game draws them (Assets/Scripts/BeastFire.cs, Assets/Resources/Shaders/BeastFlame.shader), for the films and pictures.
#   python3 forge/fire.py sentinel out.jpg 'Clip@sec@eye;at;wide' ...
import os, sys, json
from forge import *
import fires
from view import raster, camera
frac = lambda a: a - np.floor(a)
def Hash(x, y): x, y = frac(x * .1031), frac(y * .1030); d = x * (y + 33.33) + y * (x + 33.33); x, y = x + d, y + d; return frac((x + y) * x * 37.7)
def Noise(x, y): i, j = np.floor(x), np.floor(y); f, g = x - i, y - j; f, g = f * f * (3 - 2 * f), g * g * (3 - 2 * g); return (Hash(i, j) * (1 - f) + Hash(i + 1, j) * f) * (1 - g) + (Hash(i, j + 1) * (1 - f) + Hash(i + 1, j + 1) * f) * g
def Cloud(x, y): return Noise(x, y) * .57 + Noise(x * 2.03 + 7.1, y * 2.03 + 7.1) * .29 + Noise(x * 4.1 + 3.7, y * 4.1 + 3.7) * .14
def Cells(x, y):
    i, j = np.floor(x), np.floor(y); f, g = x - i, y - j; d = np.full(x.shape, 4., np.float32)
    for b in (-1, 0, 1):
        for a in (-1, 0, 1): d = np.minimum(d, (a + Hash(i + a, j + b) - f) ** 2 + (b + Hash(i + a + 19.7, j + b + 19.7) - g) ** 2)
    return np.sqrt(d)
S = lambda a, b, x: (lambda t: t * t * (3 - 2 * t))(np.clip((x - a) / (b - a), 0, 1))
def ink(kind, x, y, seed, tall, hue, much, t):
    # The shader's own arithmetic. -> light, cover
    y = np.clip(y, 0, 1); hue = np.asarray(hue, np.float32); L = lambda a: a[:, None]
    if kind == 0:
        q, r = x * .75 + seed * 13.7, y * tall * .75 - t * (2.1 + seed * .7); lean = (Cloud(q * .8, r * .8) - .5) * 1.7 * y; w = (1 - y ** 1.6) * S(-.12, .16, y) * .92 + .04; d = 1 - np.abs(x + lean) / w + (Cloud(q * 1.7, r * 1.7) - .5) * 1.15 - Cells(q * 2.1, r * 2.1 - t * .6) * .35 * S(0, .5, y) - y * .35 + .10
        thin, full, hot = S(.04, .16, d), S(.34, .46, d), S(.70, .84, d) * (1 - .6 * y); return (hue * hue * .42 * L(thin) + hue * 1.25 * L(full) + (hue * .6 + .75) * 1.5 * L(hot)) * much, thin * .34 * much
    if kind == 1:
        q, r = x * .8 + seed * 9.1, y * tall * .5 - t * (.55 + seed * .3); lean = (Cloud(q * .7, r * .7) - .5) * 1.5 * y; w = .45 + .5 * y; d = (1 - np.abs(x + lean) / w) * 1.1 + (Cloud(q * 1.6, r * 1.6) - .5) * 1.3 - Cells(q * 1.5, r * 1.5) * .3 - y * .25
        thick = S(.05, .62, d) * S(0, .12, y) * (1 - S(.55, 1, y)); rim = S(.04, .16, d) * (1 - S(.16, .42, d)) * (1 - y) * S(0, .12, y); return ((hue * .030 + .008) * L(thick * (.6 + .8 * Cloud(q * 2.2, r * 2.2))) + hue * L(rim * (1 - y) ** 3) * .45) * much, thick * .72 * much
    p = y * 2 - 1
    if kind == 2:
        r = np.hypot(x, p); a = np.arctan2(p, x) + r * 3.2 - t * (.7 + seed * .5); n = Cloud(np.cos(a) * (.8 + r * 1.6) + seed * 7, np.sin(a) * (.8 + r * 1.6) + seed * 7 + t * .3); c = Cells(np.cos(a) * (1.2 + r * 2) + seed * 5 - t * .4, np.sin(a) * (1.2 + r * 2) + seed * 5 - t * .4); g = np.clip(1 - r, 0, 1); w = S(.40, .58, n + g * .35 - c * .14); return hue * L(g * g * .55 + w * g * 1.1 + g ** 5 * 1.6) * much, 0 * x
    if kind == 3: g = np.clip(1 - np.hypot(x, p), 0, 1); return (hue * L(g * g * 1.6) + (hue * .4 + .6) * L(g ** 6 * 3)) * much, 0 * x
    a, b = np.abs(x), np.abs(p); g = np.exp(-a * 20) * np.clip(1 - b, 0, 1) ** 2.2 + np.exp(-b * 20) * np.clip(1 - a, 0, 1) ** 2.2 * .7 + np.clip(1 - np.hypot(x, p) * 2.2, 0, 1) ** 3; return (hue * .8 + .35) * L(g) * 1.7 * much, 0 * x
ROWS = 9; WIDE = 1.5
class Burn:
    def __init__(s, kind, B): s.J = fires.told(kind, B); s.B = B; s.p = {}; s.t = 0.; s.strike = 0.; s.hunt = 1.; s.motes = []; s.r = np.random.default_rng(5); s.owed = [0.] * len(s.J['sparks'])
    def root(s, r, pose): R, T = pose[r['bone']]; return T + R @ np.array(r['at']), R
    def step(s, pose, dt, strike=False, hunt=True):
        s.t += dt; s.strike += (float(strike) - s.strike) * (1 - exp(-dt * 12)); s.hunt += (float(hunt) - s.hunt) * (1 - exp(-dt * 5)); s.pose = pose
        for i, r in enumerate(s.J['ribbons']):
            if r['kind'] > 1: continue
            at, R = s.root(r, pose); o = R @ np.array(r['out'], float); o /= np.linalg.norm(o); P = s.p.get(i); seg = r['tall'] / (ROWS - 1); new = P is None; P = np.repeat(at[None], ROWS, 0) if new else P; P[0] = at
            for k in range(20 if new else 1):
                for j in range(1, ROWS):
                    u = j / (ROWS - 1); d = o * (1 - S(0, .7, u)) + np.array((0, 0, 1)) * S(0, .7, u); d = d / np.linalg.norm(d); to = P[j - 1] + d * seg; P[j] += (to - P[j]) * (1 - exp(-dt * (30 - 17 * u))); e = P[j] - P[j - 1]; l = np.linalg.norm(e); P[j] = P[j - 1] + e * min(1, seg * 1.8 / max(l, 1e-9))
            s.p[i] = P
        for i, r in enumerate(s.J['sparks']):
            s.owed[i] += r['rate'] * s.when(r['when']) * dt
            while s.owed[i] >= 1: s.owed[i] -= 1; at, R = s.root(r, pose); s.motes.append([at + s.r.normal(0, r['spread'] * .5, 3), np.array([*s.r.normal(0, .18, 2), s.r.uniform(.25, .8)]), 0., r['life'] * s.r.uniform(.6, 1.2), r['hue'], s.r.random()])
        for m in s.motes: m[2] += dt; m[1] = m[1] * (1 - dt * .8) + np.array([sin(s.t * 3 + m[5] * 40), cos(s.t * 2.6 + m[5] * 30), .3]) * dt * .7; m[0] = m[0] + m[1] * dt
        s.motes = [m for m in s.motes if m[2] < m[3]]
    def when(s, w): return (1., s.hunt, s.strike)[w]
    def draw(s, im, solid, eye, at, lens=85, ortho=0):
        # Over a picture already made. solid: what hides it, (v, f) each.
        h, w = im.shape[:2]; e, R, k = camera(eye, at, lens, (w, h))
        def put(v): p = (v - e) @ R.T; q = w / ortho if ortho else k / np.maximum(p[:, 2], 1e-3); return np.stack([w / 2 + p[:, 0] * q, h / 2 - p[:, 1] * q], 1).astype(np.float32), p[:, 2].astype(np.float32)
        zb = np.full((h, w), 1e9, np.float32)
        for v, f in solid: xy, z = put(v); zb = np.minimum(zb, raster(xy, z, f, np.zeros((len(v), 1), np.float32), w, h)[1])
        light = np.zeros((h, w, 3), np.float32); veil = np.ones((h, w), np.float32); Q = []
        for i, r in enumerate(s.J['ribbons']):
            much = r['much'] * s.when(r['when']) * (.86 + .14 * sin(s.t * 9 + i * 2.4) * sin(s.t * 5.3 + i))
            seed = frac(i * .618 + .13)
            if r['kind'] == 4: much *= max(0, sin(s.t * 1.3 + seed * 20)) ** 10
            if much < .02: continue
            if r['kind'] > 1:
                c = s.root(r, s.pose)[0]; side, up = R[0] * r['width'] * .5, R[1] * r['tall'] * .5; v = np.array([c - side - up, c + side - up, c + side + up, c - side + up]); Q.append((r['kind'], v, np.array([(-1, 0), (1, 0), (1, 1), (-1, 1)], np.float32), np.array([(0, 1, 2), (0, 2, 3)], np.int32), seed, r['tall'] / r['width'], r['hue'], much)); continue
            P = s.p[i]; T = np.gradient(P, axis=0); V_ = np.broadcast_to(R[2], P.shape) if ortho else P - e; side = np.cross(T, V_); side /= np.maximum(np.linalg.norm(side, axis=1, keepdims=True), 1e-9); hw = r['width'] * .5 * WIDE; v = np.concatenate([P - side * hw, P + side * hw]); y = np.linspace(0, 1, ROWS); a = np.concatenate([np.stack([np.full(ROWS, -WIDE), y], 1), np.stack([np.full(ROWS, WIDE), y], 1)]).astype(np.float32); j = np.arange(ROWS - 1); Q.append((r['kind'], v, a, np.concatenate([np.stack([j, j + ROWS, j + ROWS + 1], 1), np.stack([j, j + ROWS + 1, j + 1], 1)]).astype(np.int32), seed, r['tall'] / r['width'], r['hue'], much))
        for p, vel, age, life, hue, sd in s.motes: up = vel / max(np.linalg.norm(vel), 1e-6); side = np.cross(up, R[2]); side /= max(np.linalg.norm(side), 1e-6); a = .007; Q.append((3, np.array([p - side * a - up * a * 2, p + side * a - up * a * 2, p + side * a + up * a * 2, p - side * a + up * a * 2]), np.array([(-1, 0), (1, 0), (1, 1), (-1, 1)], np.float32), np.array([(0, 1, 2), (0, 2, 3)], np.int32), sd, 2, hue, (1 - age / life) * 1.2))
        for kind, v, a, f, seed, tall, hue, much in Q:
            xy, z = put(v.astype(np.float32)); x0, y0 = np.maximum(np.floor(xy.min(0)).astype(int) - 1, 0); x1, y1 = np.minimum(np.ceil(xy.max(0)).astype(int) + 1, (w, h))
            if x1 <= x0 or y1 <= y0: continue
            o, zz, idn = raster(xy - (x0, y0), z, f, a, int(x1 - x0), int(y1 - y0)); at_ = (slice(y0, y1), slice(x0, x1)); hit = idn >= 0; soft = np.clip((zb[at_] - zz) * 14 + .12, 0, 1); hit &= soft > 0
            if not hit.any(): continue
            l, c = ink(kind, o[hit][:, 0], o[hit][:, 1], seed, tall, hue, much, s.t); q = soft[hit]; A, B = light[at_], veil[at_]; A[hit] = A[hit] * (1 - c * q)[:, None] + l * q[:, None]; B[hit] = B[hit] * (1 - c * q)
        s_ = cv2.GaussianBlur(cv2.resize(np.clip(light - .5, 0, 6), (w // 4, h // 4), interpolation=cv2.INTER_AREA), (0, 0), 3); light = light + .30 * cv2.resize(s_, (w, h)); l = light * 1.1; y = np.clip(l * (2.51 * l + .03) / (l * (2.43 * l + .59) + .14), 0, 1)[..., ::-1]; b = (im[..., :3].astype(np.float32) / 255) ** 2.2 * veil[..., None]; return (np.clip(1 - (1 - b) * (1 - y), 0, 1) ** (1 / 2.2) * 255).astype(np.uint8)
if __name__ == '__main__':
    import run, sway, whole, dress, worn
    k, out, *rest = sys.argv[1:]; own = k in worn.ALL; base = worn.ALL[k][0] if own else k
    if own: b, m = dress.load(k); R, m = whole.body(base, m); bs = [b.base, b.own]
    else: R, m = whole.body(k); b = pickle.load(open(f'/tmp/{k}.pkl', 'rb')); bs = [b]
    ims = []
    for a in rest:
        n, t, s = a.split('@'); t = float(t); shot = [np.asarray(eval(x), float) for x in s.split(';')]; air = sway.Swing(*bs); fire = Burn(k if k in fires.FIRES else base, bs[0].B); st = m.STRIKES.get(n, {}).get('time'); W = R.world(n, 0); dt = 1 / 30; tt = max(0, t - 1.2)
        while tt < t: tt = min(t, tt + dt); W = R.world(n, tt); W = air.step(W, dt) if air.C else W; fire.step({**{q: x for q, x in W.items()}}, dt, bool(st) and st[0] * .5 <= tt <= st[0] + st[1] + .1)
        im = view(b, shot[0], shot[1], float(shot[2]), res=(640, 580), pose=W, back=(.012, .013, .016)); ims.append(fire.draw(im, [(b.bend(W)[0].astype(np.float32), b.f)], shot[0], shot[1], ortho=float(shot[2])))
    cv2.imwrite(out, sheet_of(ims, 3))
