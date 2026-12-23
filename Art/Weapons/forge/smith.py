"""The pieces weapons are put together from. Each is shaped for its place, not a stock block: sections change along their length, metal has
thickness, edges are broken, and every piece runs into the next through a collar, a socket, a peen or a binding."""
from geo import *
import stuff, cv2


# ---- blades -----------------------------------------------------------------------------------------------------------------
def blade(y, left, right, thick, mat, bevel=.0045, body='lens', fullers=(), single=False, dull=None, wob=.00018, seed=1, bow=None, shoulder=.42, spine_curve=.35, name='blade', **kw):
    """y: rows. left, right: the outline's x at each row (left is the spine when single). thick: full thickness at each row.
    bevel: width of the honed bevel. body: lens, diamond, flat, hollow. fullers: [(centre 0..1 across, half width, depth)], each a number or an
    array by row. dull: 0..1 by row, 1 where the edge is left blunt (ricasso). bow: the middle's own bend out of plane, by row."""
    y = np.asarray(y, float); n = len(y); f = lambda v: np.broadcast_to(np.asarray(v, float), (n,)).copy(); L, R, Th, bv = f(left), f(right), f(thick), f(bevel); W = np.maximum(R - L, 0); dl = f(0 if dull is None else dull)
    rs = np.random.default_rng(seed); w1 = np.interp(y, np.linspace(y[0], y[-1], max(4, int(np.ptp(y) / .035))), rs.normal(0, 1, max(4, int(np.ptp(y) / .035)))) * wob; w2 = np.interp(y, np.linspace(y[0], y[-1], max(4, int(np.ptp(y) / .03))), rs.normal(0, 1, max(4, int(np.ptp(y) / .03)))) * wob
    k = np.clip(W / .012, 0, 1) * (1 - dl); L, R = L + w1 * k, R + w2 * k; W = np.maximum(R - L, 0); bw = np.minimum(bv, W * (.30 if not single else .42)); rnd = np.minimum(Th * .38, W * .18)
    # stations across: edge, end of the bevel, lips of each fuller, and so on
    st = []
    if single: st += [(L, 0, 5), (L + rnd, 1, 0)]
    else: st += [(L, 0, 3), (L + bw, 1, 0)]
    last = []
    for c, hw, dp in fullers:
        c, hw = f(c), np.minimum(f(hw), W * .30); m = L + c * W; last += [(m - hw, m + hw)]
    cuts = [st[-1][0]] + [q for a, b in last for q in (a, b)] + [R - bw]
    for i in range(1, len(cuts)): cuts[i] = np.maximum(cuts[i], cuts[i - 1])
    for i in range(len(cuts) - 2, -1, -1): cuts[i] = np.minimum(cuts[i], cuts[i + 1])
    X = [L[:, None]]; seg = [0]
    def run(a, b, m, near=False):
        t = np.linspace(0, 1, m + 1)[1:]; t = (np.r_[t[:-1], 1.] if not near else t); X.append(a[:, None] + (b - a)[:, None] * t)
    if single: t = np.linspace(0, pi / 2, 5)[1:]; X.append(L[:, None] + rnd[:, None] * (1 - np.cos(t)))
    else: run(L, cuts[0], 2)
    for i in range(len(cuts) - 1): run(cuts[i], cuts[i + 1], 9 if i % 2 else (6 if len(cuts) > 2 else 14))
    run(R - bw, R, 2); x = np.concatenate(X, 1); W_ = np.maximum(W, 1e-9)[:, None]; u = np.clip((x - L[:, None]) / W_, 0, 1); T2 = Th[:, None] / 2; b_ = (bw / np.maximum(W, 1e-9))[:, None]; hb = shoulder * T2 + (1 - shoulder) * T2 * dl[:, None] * .85
    if single:
        c = np.clip((u - (rnd / np.maximum(W, 1e-9))[:, None]) / np.maximum(1 - b_ - (rnd / np.maximum(W, 1e-9))[:, None], 1e-6), 0, 1); h = T2 + (hb - T2) * c ** (1 + spine_curve); near = x - L[:, None] < rnd[:, None] - 1e-9; h = np.where(near, T2 * np.sqrt(np.clip(1 - (1 - np.clip((x - L[:, None]) / np.maximum(rnd[:, None], 1e-9), 0, 1)) ** 2, 0, 1)), h); d = (R[:, None] - x)
    else:
        c = np.clip(abs(u - .5) / np.maximum(.5 - b_, 1e-6), 0, 1); d = np.minimum(x - L[:, None], R[:, None] - x)
        h = {'lens': lambda: hb + (T2 - hb) * (1 - c ** 2), 'diamond': lambda: hb + (T2 - hb) * (1 - c), 'flat': lambda: hb + (T2 - hb) * (1 - c ** 5), 'hollow': lambda: hb + (T2 - hb) * (1 - c) ** 1.7}[body]()
    for (c0, hw, dp), (a, b) in zip(fullers, last):
        m, hw_ = ((a + b) / 2)[:, None], np.maximum((b - a) / 2, 1e-6)[:, None]; q = np.clip(1 - ((x - m) / hw_) ** 2, 0, 1); h = h - np.minimum(f(dp)[:, None], h * .72) * q ** .8
    e = np.clip(d / np.maximum(bw[:, None], 1e-9), 0, 1); lip = np.minimum(.00009 + (.62 * hb - .00009) * dl[:, None], hb); h = np.where(e < 1, lip + (hb - lip) * e, h)
    z = np.zeros(n); A, B = np.stack([L, y, z], 1), np.stack([R, y, z], 1); q = slab(A, B, lambda a, b: h, mat, us=u, crease=9, name=name, attr=dict(dull=lambda a, b: dl[:, None] * np.ones_like(a)), **kw)
    if single: q.attr['ea'] = q.attr['ea'] * 0 + 1.
    for k_ in ('ea', 'eb'): q.attr[k_] = q.attr[k_] + q.attr['dull'] * .05
    if bow is not None: b = np.asarray(bow, float); q.P[..., 2] += np.interp(q.P[..., 1], y, b)
    return q


def rows(a, b, n, tip=0., base=0.):
    """Row heights, closer together toward the tip (and the base)."""
    t = np.linspace(0, 1, n); t = t + 0; t = (1 - tip) * t + tip * (1 - (1 - t) ** 2.4); t = (1 - base) * t + base * t ** 1.6; return a + (b - a) * t


# ---- marks and engraving ----------------------------------------------------------------------------------------------------
class Mark:
    """A drawing pressed into a flat of the weapon. draw(line) lays strokes in a square -1..1; at: its middle (x, y), size: half its width."""
    def __init__(s, draw, at, size, face=0, aspect=1., px=640, w=.05):
        s.at, s.size, s.face, s.asp = at, size, face, aspect; H = int(px * aspect); im = np.zeros((H, px), np.uint8)
        def line(pts, width=w, closed=False): q = np.array([((x + 1) / 2 * px, (1 - (y / aspect + 1) / 2) * H) for x, y in pts]); cv2.polylines(im, [np.round(q * 16).astype(np.int32)], closed, 255, max(1, int(width * px / 2)), cv2.LINE_AA, 4)
        draw(line); s.im = cv2.GaussianBlur(im.astype(np.float32) / 255, (0, 0), px * .004)
    def __call__(s, d):
        P, N = d['P'], d['N']; x, y = (P[:, 0] - s.at[0]) / s.size, (P[:, 1] - s.at[1]) / s.size; H, W = s.im.shape; k = cv2.remap(s.im, ((x + 1) / 2 * W).astype(np.float32).reshape(-1, 1), ((1 - (y / s.asp + 1) / 2) * H).astype(np.float32).reshape(-1, 1), cv2.INTER_LINEAR, borderMode=cv2.BORDER_CONSTANT, borderValue=0)[:, 0] if len(x) < 32000 else np.concatenate([cv2.remap(s.im, ((a + 1) / 2 * W).astype(np.float32).reshape(-1, 1), ((1 - (b / s.asp + 1) / 2) * H).astype(np.float32).reshape(-1, 1), cv2.INTER_LINEAR, borderMode=cv2.BORDER_CONSTANT, borderValue=0)[:, 0] for a, b in zip(np.array_split(x, len(x) // 32000 + 1), np.array_split(y, len(x) // 32000 + 1))]); return k * ((N[:, 2] * s.face >= 0) if s.face else 1)


def cut(*marks, deep=2.5e-4, colour='17130f', metal=.2, rough=.7):
    """Engraving, dark in its bottom."""
    def go(d): k = np.max([m(d) for m in marks], 0); return k * .85, -deep * k, stuff.lin(colour), metal, rough
    return go


def inlay(*marks, colour='c79a4a', deep=4e-5, metal=1., rough=.32):
    """Another metal beaten into a cut and filed flush."""
    def go(d): k = np.max([m(d) for m in marks], 0); b = np.clip(k * (1 - k) * 4, 0, 1); return np.clip(k * 1.4, 0, 1), -deep * 3 * b, stuff.lin(colour) * (1 - .6 * b)[:, None], metal, rough
    return go


# ---- hilts -------------------------------------------------------------------------------------------------------------------
def block_section(n=28, p=3.2): return ring(n, 1, 1, p, turn=pi / n)


def quillons(at, half, mat, n=60, name='guard', p=3.4, facets=0, sect=None, **kw):
    """A cross forged from one bar. half: rows of (distance along the arm, y, z, half height, half depth), mirrored for the other arm unless a pair
    of lists is given. The two halves meet in the middle as one piece."""
    a, b = half if isinstance(half, tuple) else (half, half); a, b = np.array(a, float), np.array(b, float); a = a.copy(); a[:, 0] *= -1; pts = np.vstack([a[::-1], b[1:] if abs(b[0, 0]) < 1e-9 else b]); q = spline(pts, n); path = q[:, :3] + np.array(at); s = sect if sect is not None else block_section(28, p); sec = s[None] * np.stack([q[:, 3], q[:, 4]], 1)[:, None]
    d = np.gradient(path, axis=0); P, S_, U = frames(path, (0, 0, 1.)); P = path[:, None] + S_[:, None] * sec[..., :1] + U[:, None] * sec[..., 1:]; P = ends(P, (q[0, 3] * .35, q[-1, 3] * .35)); return Part(P, mat, name=name, crease=kw.pop('crease', 40), **kw).outward()


def collar(y0, y1, rx, rz, mat, p=2.6, lip=.0014, n=44, name='collar', belly=.0004, **kw):
    """A band that closes the end of a grip or a socket: a rolled bead at each edge and a slightly bellied middle. rx, rz: a number or (bottom, top)."""
    a, b = np.broadcast_to(rx, (2,)), np.broadcast_to(rz, (2,)); h = y1 - y0; bd = min(.0032, h * .3) / h; s = np.linspace(0, pi, 6); t = np.r_[0, bd / 2 - bd / 2 * np.cos(s), np.linspace(bd, 1 - bd, 5)[1:-1], 1 - bd / 2 - bd / 2 * np.cos(s), 1]; k = np.r_[-.003, lip * np.sin(s), belly * np.array([.7, 1, .7]), lip * np.sin(s), -.003]
    u = ring(n, 1, 1, p); P = np.stack([np.stack([u[:, 0] * (a[0] + (a[1] - a[0]) * q + e), np.full(n, y0 + h * q), u[:, 1] * (b[0] + (b[1] - b[0]) * q + e)], 1) for q, e in zip(t, k)]); return Part(P, mat, name=name, crease=48, **kw).outward()


def core(y0, y1, rx, rz, mat, n=36, m=40, p=2.2, name='grip', bulge=0., **kw):
    """The body of a handle, oval, waisted as its curves say. rx, rz: functions of y."""
    y = np.linspace(y0, y1, m); u = ring(n, 1, 1, p); P = np.stack([np.stack([u[:, 0] * rx(q), np.full(n, q), u[:, 1] * rz(q)], 1) for q in y]); return Part(P, mat, name=name, charts=[(0, n, 'even')], weight=1.15, **kw).outward()


def strap_wrap(y0, y1, r, mat, pitch=.0125, lift=.0011, over=.16, n=30, hand=1, sx=1., sz=1., thick=1., name='wrap', **kw):
    """A leather strip wound on, each turn lapping the last: a step where the edge lies, a soft crown, a slight gap in the lap."""
    def strip(f, y): return lift * thick * np.where(f < over, .15 + .85 * smooth(f / over), 1 - .30 * smooth((f - over) / (1 - over)) ** 1.5 - .55 * smooth((f - .955) / .045))
    q = helix_wrap(y0, y1, r, mat, pitch, strip, n=n, at=[.0, .04, .09, .16, .5, .8, .94, .97, .99], per=1, hand=hand, sx=sx, sz=sz, name=name, charts=None, weight=1.15, **kw); q.charts = [(0, q.P.shape[1] - 1, 'even')]; return q


def cord_wrap(y0, y1, r, mat, d=.0034, n=30, hand=1, sx=1., sz=1., name='wrap', **kw):
    """Cord wound tight, turn against turn."""
    def strip(f, y): return d * .5 * np.sqrt(np.clip(1 - (2 * f - 1) ** 2 * .96, 0, 1))
    q = helix_wrap(y0, y1, r, mat, d, strip, n=n, at=[.0, .12, .3, .5, .7, .88], per=1, hand=hand, sx=sx, sz=sz, name=name, weight=1.15, crease=80, **kw); q.charts = [(0, q.P.shape[1] - 1, 'even')]; return q


def wire(path, r, mat, n=6, **kw): return tube(path, r, mat, n=n, name='wire', **kw)


def spiral(y0, y1, turns, r, sx=1., sz=1., phase=0., per=22, hand=1):
    t = np.linspace(0, 1, int(abs(turns) * per) + 2); y = y0 + (y1 - y0) * t; a = phase + hand * turns * TAU * t; q = np.array([r(v) for v in y]); return np.stack([q * np.cos(a) * sx, y, q * np.sin(a) * sz], 1)


def shaft(y0, y1, r, mat, n=26, m=90, p=2., wander=.0, seed=1, facets=0, name='shaft', knots=(), cx=0., cz=0., squash=1., even=True, **kw):
    """A pole: shaved, not turned, so never quite straight or round. r: number or function of y. facets: planed flats. knots: (y, angle, height, size)."""
    y = np.linspace(y0, y1, m); rs = np.random.default_rng(seed); w = lambda a: np.interp(y, np.linspace(y0, y1, 9), rs.normal(0, a, 9)); r_ = np.array([r(v) for v in y]) if callable(r) else np.full(m, float(r)); t = np.arange(n) / n * TAU; q = np.ones((m, n))
    if facets: a = (t * facets / TAU) % 1 - .5; q = q * (cos(pi / facets) / np.cos(a * TAU / facets)) * (1 + .5 * (1 - cos(pi / facets)))
    near = np.exp(-(np.minimum(y - y0, y1 - y) / .04) ** 2); dx, dz = w(wander) * (1 - near), w(wander) * (1 - near); R = r_[:, None] * q * (1 + rs.normal(0, .006, (m, 1)))
    for ky, ka, kh, ks in knots: da = np.angle(np.exp(1j * (t[None] - ka))); d2 = ((y[:, None] - ky) / ks) ** 2 + (da * r_[:, None] / ks) ** 2; R = R + kh * np.exp(-d2) - kh * .55 * np.exp(-d2 * 9)
    P = np.stack([R * np.cos(t) + cx + dx[:, None], np.repeat(y[:, None], n, 1), R * np.sin(t) * squash + cz + dz[:, None]], 2); P = ends(P, (r_[0] * .25, r_[-1] * .25)); return Part(P, mat, name=name, charts=[(0, n, 'even' if even else 'unroll')], crease=30 if facets else 50, **kw).outward()


def pommel_disc(y, r, d, mat, n=56, rim=.18, boss=.30, stretch=1., name='pommel', **kw):
    """A wheel pommel: a chamfered disc standing in the blade's plane, raised in the middle of each face."""
    prof = [(0, 1.), (boss * .72, 1.), (boss, .86), (boss * 1.12, .72), (.80, .70), (.86, .72), (.985, .42), (1., .30)]; prof = np.array(prof + [(a, -b) for a, b in prof[::-1]]); p = round_corners(prof * (r, d), [0, .0008, .0008, .0008, .0008, .001, .001, .001] * 2, 3); t = np.arange(n) / n * TAU; P = np.stack([p[:, :1] * np.cos(t) * stretch, p[:, :1] * np.sin(t) + y, np.repeat(p[:, 1:], n, 1)], 2); half = len(p) // 2
    q = Part(P, mat, name=name, crease=28, **kw).outward(); return q


def leaf(A, B, half, mat, **kw): return slab(A, B, half, mat, **kw)


def chain(path, r, wire_r, mat, squash=.72, n=12, m=5, **kw):
    """Links along a path, each turned a quarter from the last."""
    out = []; p = np.asarray(path, float); L = np.linalg.norm(np.diff(p, axis=0), axis=1).sum(); step_ = 2 * (r - wire_r) * .98; k = max(1, int(round(L / step_))); q = resample(p, k + 1); u = np.array((0, 0, 1.))
    for i in range(k):
        c = (q[i] + q[i + 1]) / 2; d = q[i + 1] - q[i]; d /= np.linalg.norm(d); s = np.cross(d, u); s = s / max(np.linalg.norm(s), 1e-6); b = np.cross(d, s); a = s if i % 2 else b; t = np.arange(n) / n * TAU; ring_ = c + np.outer(np.cos(t) * r, d) + np.outer(np.sin(t) * r * squash, a); out.append(loop(ring_, wire_r, mat, n=m, up=np.cross(d, a), name='link', **kw))
    return out


def rope_ring(y, rx, rz, r, mat, ply=2, turns=9, n=60, **kw):
    """A twisted wire or cord laid once round a handle."""
    out = []
    for k in range(ply):
        t = np.linspace(0, TAU, n, endpoint=False); a = t * turns + k * TAU / ply; c = np.stack([(rx + r * .9 * np.cos(a)) * np.cos(t), y + r * .9 * np.sin(a), (rz + r * .9 * np.cos(a)) * np.sin(t)], 1); out.append(loop(c, r * .95, mat, n=5, up=(0, 1, 0), name='twist', **kw))
    return out


def surface_patch(host, i0, i1, j0, j1, rise, mat, **kw):
    """A strip laid on another part's surface, following it."""
    P = host.P[i0:i1 + 1, j0:j1 + 1]; N = np.cross(np.gradient(P, axis=0), np.gradient(P, axis=1)); N /= np.linalg.norm(N, axis=2, keepdims=True); return Part(P + N * rise, mat, wrap=False, **kw)
