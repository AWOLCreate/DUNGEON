# A creature in a room with somebody in it, going about as the game has it (MonsterLively.cs): where its feet take it is where it is.
#   python3 roam.py hound out.mp4 'RoundL Zigzag>Snap HopR Bow Pounce>Bite Away'
# A word is something it does: an antic, a blow, or Run2.5 (runs until it is that near). A>B is a blow grown out of another. @x,y before a word:
# they step x metres to their left and y back while it does that. -4.5 first: how far off it begins.
import sys, os, subprocess, pickle
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path[:0] = [os.path.join(HERE, '..', 'beasts'), HERE]
import numpy as np, cv2
from forge import *
import ship, flow, whole, sway, fire, fires, dress, worn
from travel import STEP
def turnz(a): a = radians(a); return np.array([[cos(a), -sin(a), 0], [sin(a), cos(a), 0], [0, 0, 1.]])
def heading(d): return degrees(atan2(d[0], -d[1]))
def near_(a): return (a + 180) % 360 - 180
def mix(P, Q, u):
    # A little of each, as the game crosses one clip over into another.
    O = {}
    for k in P: A = P[k][0] * (1 - u) + Q[k][0] * u; x = A[:, 0] / np.linalg.norm(A[:, 0]); y = A[:, 1] - x * (A[:, 1] @ x); y /= np.linalg.norm(y); O[k] = (np.stack([x, y, np.cross(x, y)], 1), P[k][1] * (1 - u) + Q[k][1] * u)
    return O
def slabs(n=512):
    # Worn flagstones, two metres to a side of the sheet.
    r = np.random.default_rng(3); c = np.full((n, n, 3), .0, np.float32); hgt = np.zeros((n, n), np.float32); q = n // 4
    for i in range(4):
        for j in range(-1, 4):
            x = j * q + (i % 2) * q // 2; k = .075 * (1 + .5 * (r.random() - .5)); w = lambda a: np.arange(a + 4, a + q - 4) % n; c[np.ix_(np.arange(i * q + 4, i * q + q - 4), w(x))] = np.array((1, .96, .9)) * k; hgt[np.ix_(np.arange(i * q + 4, i * q + q - 4), w(x))] = 1
    g = cv2.GaussianBlur(r.random((n, n)).astype(np.float32), (0, 0), 6); g = (g - g.mean()) / g.std(); return (c * (1 + .16 * g[..., None]) + .012) * .62
def post():
    # Somebody to go for: a straw man of a man's height.
    z = np.array([0, .02, .05, .45, .85, .95, 1.1, 1.35, 1.46, 1.50, 1.56, 1.62, 1.70, 1.76, 1.78]); r = np.array([.0, .15, .13, .12, .16, .15, .17, .21, .13, .06, .075, .10, .10, .06, 0]); n = 24; a = np.arange(n) * 2 * pi / n; v = np.stack([np.outer(r, np.cos(a)), np.outer(r, np.sin(a)) * .72, np.repeat(z[:, None], n, 1)], -1).reshape(-1, 3).astype(np.float32); f = np.array([(i * n + j, i * n + (j + 1) % n, (i + 1) * n + (j + 1) % n, (i + 1) * n + j) for i in range(len(z) - 1) for j in range(n)]); f = np.concatenate([f[:, [0, 1, 2]], f[:, [0, 2, 3]]]).astype(np.int32); m = np.zeros_like(v); g = np.cross(v[f[:, 1]] - v[f[:, 0]], v[f[:, 2]] - v[f[:, 0]]); [np.add.at(m, f[:, i], g) for i in range(3)]; return v, f, (m / np.maximum(np.linalg.norm(m, axis=1, keepdims=True), 1e-9)).astype(np.float32)
TITLES = dict(armored='Armored Scavenger', trickster='Trickster', alpha='Alpha Hound', shadow='Shadow Hound', ancient='Ancient Brute', cursed='Cursed Brute')
class Room:
    def __init__(s, kind, dist):
        s.m, s.R, s.S, _, s.links = flow.book(kind); s.k = kind; s.p = np.zeros(2); s.h = 0.; s.t = np.array([0., -dist]); s.h = 0.; s.F = []; s.now = ('Guard', 0.) if 'Guard' in s.R.clips else ('Idle', 0.); s.was = None; s.go = None; s.strike = False
    def frame(s, dt):
        if s.go is not None: a, b, t, T = s.go; t += dt; u = min(1, t / T); s.t = a + (b - a) * u * u * (3 - 2 * u); s.go = None if u >= 1 else (a, b, t, T)
        P = s.R.world(*s.now)
        if s.was: w, u = s.was; P = mix(w, P, min(1, u)); s.was = None if u >= 1 else (w, u + dt / .14)
        s.pose = P; s.F.append((P, s.p.copy(), s.h, s.t.copy(), s.strike, s.say))
    def cross(s): s.was = (s.pose, 0.) if hasattr(s, 'pose') else None
    def way(s, w, t0, t1, turn, stretch, dt):
        g = lambda t: np.array([np.interp(t / STEP, np.arange(len(w)), np.asarray(w)[:, i]) for i in range(3)]); a, b = g(t0), g(t1); c = s.h - a[2]; to = s.t - s.p
        if turn: c += float(np.clip(near_(heading(to) - c), -turn * dt, turn * dt))
        s.h = c + b[2]; d = b[1] - a[1]; d *= stretch if d > 0 else 1; q = turnz(c) @ np.array([b[0] - a[0], -d, 0]); n = s.p + q[:2]
        if np.linalg.norm(s.t - n) < s.room and np.linalg.norm(s.t - n) < np.linalg.norm(to): e = (n - s.t) / max(np.linalg.norm(n - s.t), 1e-6); n = s.t + e * s.room
        s.p = n
    def play(s, script, fps=24):
        from travel import told
        dt = 1 / fps; R, S = s.R, s.S; s.say = ''; s.room = max(.55, .30 * float(np.ptp([v[0][1] for v in R.B.values()])))
        for w in script.split():
            if w[0] == '@': d, w = w[1:].split(':'); x, y = map(float, d.split(',')); u = unit(np.append(s.t - s.p, 0)); l = np.array([-u[1], u[0]]); s.next = s.t - l * x + u[:2] * y
            else: s.next = None
            if w.startswith('Run'):
                near = float(w[3:] or 2.5); v = dict(hound=5, scavenger=3.5, skeleton=3.1, knight=2.9, brute=2.2, spider=4.6, broodmother=3.4, bat=4.6, mimic=4.4, crystalback=3.7, burrower=5.4, sentinel=3.1, deepcrawler=5)[s.k]; s.cross(); t = 0.; s.say = ''; W = R.weave
                while np.linalg.norm(s.t - s.p) > near and t < 3: to = s.t - s.p; D = np.linalg.norm(to); side = np.array([-to[1], to[0]]) / D; aim = to + side * W * sin(t * 2.3) * min(1, max(0, (D - near) / 2.5)); c = near_(heading(aim) - s.h); s.h += float(np.clip(c, -320 * dt, 320 * dt)); s.p = s.p + (turnz(s.h) @ np.array([0, -v * dt * min(1, .3 + t * 3), 0]))[:2]; t += dt; L = R.clips['Run'][0]; s.now = ('Run', t % L); s.frame(dt)
                continue
            parts = w.split('>'); s.cross(); s.say = parts[0]
            if parts[0] in R.antics:
                L = R.clips[w][0]; W = told(R, w); t = 0.
                if s.next is not None: s.go = (s.t.copy(), s.next, 0., .5)
                while t < L - 1e-6: q = min(L, t + dt); s.way(W, t, q, 110, 1., dt); t = q; s.now = (w, t); s.frame(dt)
                continue
            now = parts[0]; t = 0.; join = None
            for i in range(len(parts)):
                o = S[now]; a, q, r = o['time']; W = told(R, now) if now in R.paths else [[0, o.get('advance', 0) * min(1, max(0, (x * STEP - a * .5) / (a * .5 + q))), 0] for x in range(int((a + q + r) / STEP) + 2)]; g = lambda t: np.interp(t / STEP, np.arange(len(W)), np.asarray(W)[:, 1]); ahead = g(a + q) - g(max(t, 0)); st = float(np.clip((np.linalg.norm(s.t - s.p) - (o['reach'] - o.get('advance', 0))) / ahead, .25, 1.15)) if ahead > .2 and not o.get('flank') else 1.
                end = a + q + r; l = None
                if i + 1 < len(parts): l = next(l for l in s.links if l['after'] == now and l['next'] == parts[i + 1] and not l['held']); end = l['at']
                s.say = ' > '.join(parts[:i + 1]); gone = False
                while t < end - 1e-6:
                    q_ = min(end, t + dt)
                    if s.next is not None and not gone and t > a - .22: s.go = (s.t.copy(), s.next, 0., .42); gone = True; s.next = None
                    s.way(W, max(0, t), max(0, q_), (0 if t > a - (.14 if join else 0) else max(o.get('turn', 35), 160 if join else 0)), st, dt); t = q_; s.strike = a <= t <= a + q; s.now = (join['clip'], t - (a - join['beat'])) if join and t < a else (now, t); s.frame(dt)
                if l: R.clips[l['clip']] = flow.linked(R, S, l); join = l; now = l['next']; t = S[now]['time'][0] - l['beat']
            s.strike = False
        s.say = ''; [s.frame(dt) for _ in range(6)]; return s.F
def film(kind, out, script, res=(640, 480), fps=24, part=None, lens=40):
    dist = 4.5
    if script[0] == '-': d, script = script.split(' ', 1); dist = float(d[1:])
    who = kind; kind = worn.ALL[who][0] if who in worn.ALL else who; A = Room(kind, dist); F = A.play(script, fps); bs = [pickle.load(open(p, 'rb')) for p in [f'/tmp/{kind}.pkl'] + [f'/tmp/v_{who}.pkl'] * (who != kind)]
    for b in bs: q = ship.lighter(b, .3); b.v, b.n, b.t, b.f, b.w = q['v'], q['n'], q['uv'], q['f'], q['w']; b.tn = tangents(b.v, b.f, b.t); b.R = {k: (cv2.resize(x, None, fx=.5, fy=.5, interpolation=cv2.INTER_AREA) if x.dtype != bool else x) for k, x in b.R.items()}
    b = bs[0] if who == kind else dress.Dressed(*bs, worn.ALL[who][2], worn.ALL[who][3]); fire_ = fire.Burn(who if who in fires.FIRES else kind, bs[0].B)
    # Where the camera looks: after the two of them, unhurried.
    mid = np.array([p + (t - p) * min(.4, .24 * (A.m.STAGE['wide'] * 1.15 + 1.5) / max(.1, np.linalg.norm(t - p))) for _, p, _, t, _, _ in F]); n = int(fps * .8); pad = np.concatenate([np.repeat(mid[:1], n, 0), mid, np.repeat(mid[-1:], n, 0)]); k = np.hanning(2 * n + 1); k /= k.sum(); mid = np.stack([np.convolve(pad[:, i], k, 'valid') for i in range(2)], 1); far = A.m.STAGE['wide'] * 1.15 + 1.5; fly = 1.45 if kind == 'bat' else 0.
    # And from where: across the line between them, coming round after it, so that neither hides the other.
    turn = []; c = None
    for _, p, _, t, _, _ in F:
        w = degrees(atan2(t[1] - p[1], t[0] - p[0])); w = min((w + 90, w - 90), key=lambda x: abs(near_(x - (c if c is not None else -162)))); w = c + near_(w - c) if c is not None else w; c = w; turn.append(w)
    m = int(fps * .7); tp = np.concatenate([[turn[0]] * m, turn, [turn[-1]] * m]); k2 = np.hanning(2 * m + 1); turn = np.convolve(tp, k2 / k2.sum(), 'valid')
    col = slabs(); pv, pf, pn = post(); straw = Skin(np.full((4, 4, 3), (.20, .145, .075), np.float32), .85); stone = Skin(col, .78); size = far * 2.2; g = 24; ii, jj = np.meshgrid(np.arange(g + 1), np.arange(g + 1), indexing='ij'); gf = np.array([(i * (g + 1) + j, (i + 1) * (g + 1) + j, (i + 1) * (g + 1) + j + 1, i * (g + 1) + j + 1) for i in range(g) for j in range(g)]); gf = np.concatenate([gf[:, [0, 1, 2]], gf[:, [0, 2, 3]]]).astype(np.int32)
    tile = 2.; big = np.tile(col, (4, 4, 1)); stone = Skin(big, .78)
    ff = subprocess.Popen(['ffmpeg', '-y', '-loglevel', 'error', '-f', 'rawvideo', '-pix_fmt', 'bgr24', '-s', f'{res[0]}x{res[1]}', '-r', str(fps), '-i', '-', '-c:v', 'libx264', '-pix_fmt', 'yuv420p', '-crf', '19', out], stdin=subprocess.PIPE); lo, hi = part or (0, len(F))
    air = sway.Swing(*bs, floor=0.); air = air if air.C else None
    for i in range(0, min(hi, len(F))):
        P, p, h, t, hit, say = F[i]; Z = turnz(h); o = np.array([*p, fly]); W = {k: (Z @ r, Z @ x + o) for k, (r, x) in P.items()}; W = air.step(W, 1 / fps) if air else W; fire_.step(W, 1 / fps, hit or bool(say) and i + 8 < len(F) and any(q[4] for q in F[i:i + 8]))
        if i < lo: continue
        c = np.array([*mid[i], .55 + .12 * A.m.STAGE['wide'] + fly * .6]); az = radians(turn[i] + 14); eye = c + unit((cos(az), sin(az), .42)) * far * .92
        x0 = np.round(c[:2] / tile) * tile; L = b.look(W)
        for ox in (-1, 0, 1):          # nine sheets of stone, eight metres each
            for oy in (-1, 0, 1): v = np.stack([x0[0] + ox * 8 + (ii.ravel() / g - .5) * 8, x0[1] + oy * 8 + (jj.ravel() / g - .5) * 8, np.zeros((g + 1) ** 2)], 1).astype(np.float32); L.append((v, gf, np.tile(np.array((0, 0, 1), np.float32), (len(v), 1)), np.stack([ii.ravel() / g, jj.ravel() / g], 1).astype(np.float32), gf, stone))
        L.append(((pv + np.array([*t, 0], np.float32)).astype(np.float32), pf, pn, np.zeros((len(pv), 2), np.float32), pf, straw))
        im = np.ascontiguousarray(studio(L, eye, c, lens=lens, res=res, light=STUDIO, back=(.012, .014, .017), shadows=1024, fog=far * 4.5, expose=1.15), np.uint8).copy(); im = np.ascontiguousarray(fire_.draw(im, [(np.ascontiguousarray(x[0], np.float32), x[1]) for x in L if len(x[1]) != len(gf)], eye, c, lens=lens)).copy(); cv2.putText(im, TITLES.get(who, A.m.NAME), (14, 28), 0, .7, (240, 240, 240), 1, cv2.LINE_AA); cv2.putText(im, say, (14, res[1] - 16), 0, .5, (200, 215, 230), 1, cv2.LINE_AA); hit and cv2.circle(im, (res[0] - 22, 22), 8, (60, 120, 255), -1, cv2.LINE_AA); ff.stdin.write(im.tobytes())
    ff.stdin.close(); ff.wait(); return len(F)
if __name__ == '__main__': k, out, script, *r = sys.argv[1:]; print(k, film(k, out, script, part=tuple(map(int, r[:2])) if len(r) > 1 else None), 'frames')
