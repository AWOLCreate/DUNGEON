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


def shaft(y0, y1, r, mat, n=26, m=90, p=2., wander=.0, seed=1, facets=0, name='shaft', knots=(), cx=0., cz=0., squash=1., even=True, under=(), **kw):
    """A pole: shaved, not turned, so never quite straight or round. r: number or function of y. facets: planed flats. knots: (y, angle, height, size)."""
    y = np.linspace(y0, y1, m); rs = np.random.default_rng(seed); w = lambda a: np.interp(y, np.linspace(y0, y1, 9), rs.normal(0, a, 9)); r_ = np.array([r(v) for v in y]) if callable(r) else np.full(m, float(r)); t = np.arange(n) / n * TAU; q = np.ones((m, n))
    if facets: a = (t * facets / TAU) % 1 - .5; q = q * (cos(pi / facets) / np.cos(a * TAU / facets)) * (1 + .5 * (1 - cos(pi / facets)))
    near = np.exp(-(np.minimum(y - y0, y1 - y) / .04) ** 2); dx, dz = w(wander) * (1 - near), w(wander) * (1 - near); hid = np.zeros(m)
    for a, b in under: hid = np.maximum(hid, ease(y, a + .001, a + .007) * ease(y, b - .001, b - .007)); far = np.maximum(ease(y, a - .10, a) * (y < b), ease(y, b + .10, b) * (y > a)); dx, dz = dx * (1 - far), dz * (1 - far)
    R = r_[:, None] * q * (1 + rs.normal(0, .006, (m, 1))) - (.0030 * hid)[:, None]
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


# ---- the list of weapons, and pieces several of them share -------------------------------------------------------------------
ARMS = {}
def arm(name, mats, **kw):
    """Marks a function as the maker of a weapon of the project."""
    def go(f): ARMS[name] = dict(build=f, mats=mats, about=(f.__doc__ or '').strip(), **kw); return f
    return go


def by(*pts): return lambda v: pw(np.clip(v, pts[0][0], pts[-1][0]), *pts)
def ribs(r, at, high=.0022, wide=.0040): return lambda v: r(v) + sum(high * np.exp(-((np.asarray(v, float) - c) / wide) ** 2) for c in at)
def rings(y, r, d, mat, sz=1., n=36, m=8, name='ring', **kw): t = np.linspace(0, TAU, n, endpoint=False); return loop(np.stack([r * np.cos(t), np.full(n, y), r * sz * np.sin(t)], 1), d, mat, n=m, up=(0, 1, 0), name=name, **kw)


def side_ring(y, x, z0, reach, r, mat, face=1, n=34, drop=0., tall=.6):
    """A ring standing off the flat of the cross to guard the fingers; its feet are forged into the bar."""
    a = np.linspace(-.12, pi + .12, n); p = np.stack([x * np.cos(a), y + drop * np.sin(a), face * (z0 + reach * np.sin(a))], 1); return tube(p, r * (1 + .28 * np.abs(np.cos(a)) ** 3), mat, n=10, p=2.4, flat=1.25, up=(0, 1., 0), name='side ring')


def facet_pommel(rows_, facets, mat, turn=0., sx=1., sz=1., n=6, crease=22, name='pommel', twist=0.):
    """A pommel filed to flats. rows_: (radius, y)."""
    p = np.asarray(rows_, float); k = facets * n; t = np.arange(k) / k * TAU; a = (t * facets / TAU) % 1 - .5; q = cos(pi / facets) / np.cos(a * TAU / facets); y0, y1 = p[0, 1], p[-1, 1]
    P = np.stack([np.stack([r * q * np.cos(t + turn + twist * (y - y0) / (y1 - y0)) * sx, np.full(k, y), r * q * np.sin(t + turn + twist * (y - y0) / (y1 - y0)) * sz], 1) for r, y in p]); return Part(P, mat, name=name, crease=crease).outward()


def fishtail(y0, y1, w0, w1, d0, d1, mat, notch=.006, n=30, name='pommel'):
    """A flat pommel widening to two horns."""
    t = np.linspace(0, 1, n); y = y0 + (y1 - y0) * t; hw = w0 + (w1 - w0) * t ** 1.7; hd = d0 + (d1 - d0) * t; u = ring(44, 1, 1, 2.8); P = np.stack([np.stack([u[:, 0] * a, np.full(44, q), u[:, 1] * b * (1 - .30 * np.abs(u[:, 0]) ** 3 * s)], 1) for q, a, b, s in zip(y, hw, hd, t)])
    lift = np.sign(y1 - y0) * notch; P[:, :, 1] += lift * (np.abs(P[:, :, 0]) / w1) ** 2 * t[:, None] ** 2 * 1.4 - lift * .5 * t[:, None] ** 2; e = P[-1]; m = e.mean(0)
    cap = [np.c_[e[:, 0] * s, e[:, 1] * 1. + np.sign(y1 - y0) * q, e[:, 2] * s2] for s, s2, q in ((.985, .90, .0012), (.95, .70, .0018), (.93, .35, .0021), (.92, .0, .0022))]; P = np.concatenate([P, np.stack(cap)]); P = np.concatenate([(P[0] * (0, 1, 0) + P[0] * (.2, 0, .2))[None], P]); return Part(P, mat, name=name, crease=34).outward()


def scales(y0, y1, rx, rz, tang, mat, n=26, m=44, bow=None, name='scale', p=2.5):
    """Two cheeks of wood, horn or bone on a flat tang. rx, rz by height; bow: the grip's own bend in x."""
    out = []; y = np.linspace(y0, y1, m); b = np.zeros(m) if bow is None else np.array([float(bow(v)) for v in y])
    for f in (1, -1):
        a = np.linspace(-.06, pi + .06, n); c, s = np.cos(a), np.sin(a); k = (np.abs(c) ** p + np.abs(s) ** p) ** (-1 / p); c, s = c * k, np.maximum(s * k, 0); P = np.stack([np.stack([c * rx(q) + e, np.full(n, q), f * (tang + s * (rz(q) - tang))], 1) for q, e in zip(y, b)]); lo, hi = P[0].copy(), P[-1].copy()
        for z in (lo, hi): z[:, 2] = f * tang
        P = np.concatenate([lo[None], P[:1] * 1 + np.array((0, .0, 0)), P[1:-1], P[-1:], hi[None]]); back = P[:, [0, -1]].copy(); q = Part(P, mat, wrap=False, name=name, crease=40, weight=1.15)
        if ((q.normals()[m // 2, n // 2 - 1, 0] * (0, 0, f)).sum()) < 0: q.flip()
        out.append(q)
    return out


def ito(y0, y1, r, mat, pitch=.022, wide=.0095, thick=.0013, sz=.72, n=11, name='braid'):
    """Flat braid wound both ways so the bands cross on the flats and leave lozenges."""
    out = []; turns = (y1 - y0) / pitch
    for h in (1, -1):
        for ph in (0, pi):
            t = np.linspace(0, turns / 2 * TAU, int(turns / 2 * 36) + 1); a = ph + h * t; y = y0 + t / TAU * 2 * pitch; e = (1 + .5 * thick / .02 * (np.sin(a * 2 + (0 if h > 0 else pi)) * 0 + (1 if h > 0 else 0) * np.abs(np.sin(a)) ** 4)); R = np.array([float(r(v)) for v in y]) + (.0009 * np.abs(np.sin(a)) ** 6 if h > 0 else 0); c = np.stack([R * np.cos(a), y, R * sz * np.sin(a)], 1); nor = np.stack([np.cos(a) * sz, 0 * a, np.sin(a)], 1); nor /= np.linalg.norm(nor, axis=1, keepdims=True); T = np.gradient(c, axis=0); T /= np.linalg.norm(T, axis=1, keepdims=True); S_ = np.cross(nor, T)
            pinch = 1 - .34 * np.abs(np.sin(a)) ** 8; s = np.linspace(-1, 1, n); prof = thick * np.sqrt(np.clip(1 - s ** 4, 0, 1)); w_ = s[None] * (wide / 2 * pinch)[:, None]; P = c[:, None] + S_[:, None] * w_[..., None] + nor[:, None] * ((prof - .0006)[None, :, None] * (1 + .5 * (1 - pinch))[:, None, None]); P[..., 1] = np.clip(P[..., 1], y0, y1); q = Part(P, mat, wrap=False, name=name, crease=60, weight=1.1); m = len(P) // 2
            if (q.normals()[m, n // 2, 0] * nor[m]).sum() < 0: q.flip()
            out.append(q)
    return out


# ---- hafted heads --------------------------------------------------------------------------------------------------------------------
def coons(root, edge, bottom, top, m=40, k=22, up=1.):
    """A sheet stretched in a frame of four curves (each a list of x, y points): root and edge run bottom to top, bottom and top run root to edge."""
    f = lambda c, n: spline(np.asarray(c, float), n) if len(c) > 2 else np.asarray(c[0], float) + np.linspace(0, 1, n)[:, None] * (np.asarray(c[1], float) - np.asarray(c[0], float)); t = np.linspace(0, 1, m); v = .5 - .5 * np.cos(pi * t); v = .45 * t + .55 * v; w = np.linspace(0, 1, 201); g = lambda c, q: np.stack([np.interp(q, w, f(c, 201)[:, i]) for i in (0, 1)], 1); u = 1 - (1 - np.linspace(0, 1, k)) ** up
    R, E, B, T = g(root, v), g(edge, v), g(bottom, u), g(top, u); V, U = v[:, None, None], u[None, :, None]; return (1 - U) * R[:, None] + U * E[:, None] + (1 - V) * B[None] + V * T[None] - ((1 - U) * (1 - V) * B[0] + (1 - U) * V * T[0] + U * (1 - V) * B[-1] + U * V * T[-1]), u, v


def axe(root, edge, bottom, top, thick, mat, bevel=.014, m=44, k=26, soft=.006, name='bit', lip=.00010, up=1.25, cheek=None, edge_at='B', **kw):
    """An axe blade: thick at the eye, hollowing to the cheek, then a ground bevel. thick: half thickness as (at the root, at the bevel)."""
    C2, u, v = coons(root, edge, bottom, top, m, k, up); L = np.linalg.norm(np.diff(C2, axis=1), axis=2); d = np.concatenate([np.zeros((m, 1)), np.cumsum(L, 1)], 1); left = d[:, -1:] - d; s_ = np.concatenate([np.zeros((1, k)), np.cumsum(np.linalg.norm(np.diff(C2, axis=0), axis=2), 0)]); rim = np.minimum(s_, s_[-1:] - s_)
    # put a column exactly on the bevel's shoulder
    t = d / d[:, -1:]; bt = 1 - np.minimum(bevel / d[:, -1:], .5); j = k - 5; q = np.linspace(0, 1, k); tn = np.where(q[None] <= q[j], q[None] / q[j] * bt, bt + (1 - bt) * (q[None] - q[j]) / (1 - q[j])); C3 = np.stack([np.stack([np.interp(tn[i], t[i], C2[i, :, a]) for a in (0, 1)], 1) for i in range(m)]); left = (1 - tn) * d[:, -1:]
    a = np.clip(tn / bt, 0, 1); sh = thick[1] * 1.45; h = sh + (thick[0] - sh) * (1 - a) ** (.72 * (cheek or 1.8)) - .22 * sh * np.exp(-((left - 1.75 * bevel) / (.55 * bevel)) ** 2); h = np.where(left < bevel, lip + (sh - lip) * np.clip(left / bevel, 0, 1), h); r = np.clip(rim / soft, 0, 1); h = h * np.sqrt(np.clip(1 - (1 - r) ** 2, 0, 1)); C4 = np.concatenate([C3, np.zeros((m, k, 1))], 2)
    p = slab(C4[:, 0], C4[:, -1], lambda x, y: h, mat, us=tn, C=C4, crease=16, name=name, **kw); w = d[:, -1:]; e = np.concatenate([left, left[:, ::-1]], 1); f = p.attr['ea'].shape == e.shape; flip = np.abs(p.P[m // 2, 0, :2] - C4[m // 2, 0, :2]).sum() > 1e-6; p.attr['eb'] = e if not flip else e[:, ::-1]; p.attr['ea'] = np.ones_like(e); return p


def eye(y0, y1, rx, rz, mat, soft=.004, p=3.2, n=44, bulge=0., name='eye', cx=0., **kw):
    """The socket of a head: a squared barrel with worked rims round the haft. rx, rz: number or (bottom, top)."""
    a, b = np.broadcast_to(rx, (2,)), np.broadcast_to(rz, (2,)); h = y1 - y0; t = np.r_[0, .0, np.array([.12, .3, .6, 1.]) * soft / h, np.linspace(soft / h, 1 - soft / h, 9)[1:-1], 1 - np.array([1., .6, .3, .12]) * soft / h, 1., 1.]; k = np.r_[-.9 * soft, -.62 * soft, -.40 * soft, -.16 * soft, -.03 * soft, 0, bulge * np.sin(np.linspace(0, pi, 9))[1:-1], 0, -.03 * soft, -.16 * soft, -.40 * soft, -.62 * soft, -.9 * soft]; u = ring(n, 1, 1, p, turn=pi / n)
    P = np.stack([np.stack([cx + u[:, 0] * (a[0] + (a[1] - a[0]) * q + e), np.full(n, y0 + h * q), u[:, 1] * (b[0] + (b[1] - b[0]) * q + e)], 1) for q, e in zip(t, k)])
    if not cx: P[0][:, 1] += min(.0015, h * .1); P[-1][:, 1] -= min(.0015, h * .1); shut = lambda R: R * (0, 1, 0); P = np.concatenate([shut(P[:1]), P, shut(P[-1:])])
    return Part(P, mat, name=name, crease=34, **kw).outward()


def block(path, half, mat, p=5., n=40, soft=.003, name='block', up=(0, 0, 1.), crease=34, **kw):
    """A forged block along a path with worked end faces: hammer polls, faces, lugs. half: rows (side, up) one for each path point."""
    path = np.asarray(path, float); half = np.asarray(half, float); T, S_, U = frames(path, up); q = ring(n, 1, 1, p, turn=pi / n); P = path[:, None] + S_[:, None] * (q[None, :, :1] * half[:, None, :1]) + U[:, None] * (q[None, :, 1:] * half[:, None, 1:]); out = []
    for e, sg in ((0, -1), (-1, 1)):
        c, t = path[e], T[e] * sg; R = P[e] - c; hv = half[e].min(); cap = [c + R * (1 - soft / hv * (1 - cos(a))) + t * soft * sin(a) for a in np.linspace(0, pi / 2, 5)[1:]]; cap += [c + R * (1 - soft / hv) * k + t * soft for k in (.82, .4, 0.)]; out.append(np.stack(cap))
    return Part(np.concatenate([out[0][::-1], P, out[1]]), mat, name=name, crease=crease, **kw).outward()


def pyramid(at, d, r, h, mat, n=4, turn=pi / 4, flat=.12, name='stud', up=(0, 1, 0)):
    """A stud filed to a point, standing on a surface facing d."""
    d = np.asarray(d, float); d /= np.linalg.norm(d); a = np.cross(d, up); a = a / np.linalg.norm(a) if np.linalg.norm(a) > 1e-6 else np.array((1., 0, 0)); b = np.cross(d, a); k = n * 4; t = np.arange(k) / k * TAU; q = cos(pi / n) / np.cos(((t * n / TAU) % 1 - .5) * TAU / n); prof = [(1.04, -.35), (1.0, .10), (.93, .18), (flat, .97), (flat * .5, 1.), (0, 1.)]
    P = np.stack([np.asarray(at, float) + (np.cos(t + turn)[:, None] * a + np.sin(t + turn)[:, None] * b) * (q * r * x)[:, None] + d * h * y for x, y in prof]); return Part(P, mat, name=name, crease=20).outward()


def langets(y0, y1, z, hw, mat, sides=(1, -1), th=.0016, rivets=(), rmat=None, tip=.02, x=0., r=None, curve=None, name='langet', rr=.0042):
    """Iron straps down the haft from the head, with their rivets. z: how far out they lie."""
    out = []
    for f in sides:
        y = np.linspace(y0, y1, 40); w_ = hw * np.sqrt(np.clip(1 - (1 - np.clip((y - y0) / tip, 0, 1)) ** 2, 0, 1)); c = r or 1e9; Z = lambda xx: f * (z - (c - np.sqrt(np.maximum(c * c - xx * xx, 0)) if r else 0)); q = slab(np.stack([x - w_, y, 0 * y], 1), np.stack([x + w_, y, 0 * y], 1), lambda a, b: th * (1 - .5 * np.abs(2 * a - 1) ** 6), mat, ncol=11, name=name, crease=30); out.append(q.moved(lambda p: np.c_[p[:, 0], p[:, 1], p[:, 2] + Z(p[:, 0] - x)]).outward())
        for ry in rivets: out.append(rivet((x, ry, f * (z + th * .8)), (0, 0, f), rr, rr * .55, rmat or mat, n=12))
    return out


def haft(y0, y1, r, mat, sz=.86, seed=1, m=110, n=30, knots=2, wander=.0012, facets=0, **kw):
    """A shaved haft, oval so it does not turn in the hand."""
    rs = np.random.default_rng(seed); u = kw.get('under', ()); k = [q for q in ((rs.uniform(y0 + .15, y1 - .15), rs.uniform(0, TAU), .0022, .010) for _ in range(knots)) if not any(a - .02 < q[0] < b + .02 for a, b in u)]; return shaft(y0, y1, r, mat, n=n, m=m, wander=wander, seed=seed, knots=k, squash=sz, facets=facets, name='haft', **kw)


# ---- crystals, stones and grown wood ------------------------------------------------------------------------------------------------------
def aim(d, up=(0, 0, 1.)):
    """Turns +Y to d."""
    d = np.asarray(d, float); d = d / np.linalg.norm(d); a = np.cross(d, up); a = np.array((1., 0, 0)) if np.linalg.norm(a) < 1e-6 else a / np.linalg.norm(a); return np.stack([a, d, np.cross(a, d)], 1)


def shard(at, d, r, length, mat, sides=6, seed=1, point=.34, root=.12, name='shard', skew=.35):
    """A grown crystal: uneven sides, a slanted point."""
    rs = np.random.default_rng(seed); k = sides * 3; a = (np.arange(sides) + rs.uniform(-.22, .22, sides)) * TAU / sides; rr = r * rs.uniform(.80, 1.12, sides); c = np.stack([rr * np.cos(a), rr * np.sin(a)], 1); c = np.concatenate([c, c[:1]]); s = np.linspace(0, 1, 3, endpoint=False); sec = np.concatenate([c[i] + (c[i + 1] - c[i]) * s[:, None] for i in range(sides)]); tip = np.array(rs.normal(0, r * skew * .5, 2)); lean = rs.normal(0, .16, 2); rows_ = [(0, 0), (.0, .72), (root, 1.), (1 - point, .96)]; P = []
    for t, q in rows_: P.append(np.stack([sec[:, 0] * q, t * length + (sec @ lean) * (t > .5) * 1., sec[:, 1] * q], 1))
    P.append(np.stack([np.full(k, tip[0]), np.full(k, length), np.full(k, tip[1])], 1)); q = Part(np.stack(P), mat, name=name, crease=12).outward(); return place(q, aim(d), at)


def root(points, r0, r1, mat, seed=1, n=16, m=60, knob=.10, name='root', twist=3., flat=1.):
    """A limb of living wood: bends, swells and furrows along its length."""
    q = spline(points, m); t = np.linspace(0, 1, m); rs = np.random.default_rng(seed); ph = rs.uniform(0, TAU, 4); r = (r0 + (r1 - r0) * t ** .9) * (1 + knob * np.sin(t * 9 + ph[0]) * .5 + knob * np.sin(t * 21 + ph[1]) * .4); a = np.arange(n) / n * TAU; u = np.stack([np.cos(a), np.sin(a) * flat], 1); g = 1 + .10 * np.cos(3 * a[None] + twist * t[:, None] * 2 + ph[2]) + .05 * np.cos(5 * a[None] - twist * t[:, None] * 3 + ph[3]); T, S_, U = frames(q); P = q[:, None] + (S_[:, None] * u[None, :, :1] + U[:, None] * u[None, :, 1:]) * (r[:, None] * g)[..., None]; return Part(ends(P, (r0 * .3, r1 * .6)), mat, name=name, crease=60).outward()


def ball(at, r, mat, n=32, sy=1., name='ball', lobes=None, m=20): t = np.linspace(0, pi, m); return lathe(np.c_[r * np.sin(t), -r * np.cos(t) * sy], mat, n=n, at=at, name=name, lobes=lobes, crease=60)
def torus(at, R, r, mat, turn=None, n=72, m=10, flat=1., p=2.4, name='hoop', sx=1.): t = np.linspace(0, TAU, n, False); q = loop(np.stack([R * np.cos(t) * sx, 0 * t, R * np.sin(t)], 1), r, mat, n=m, up=(0, 1, 0), flat=flat, p=p, name=name); return place(q, turn, at)
