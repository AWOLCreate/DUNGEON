# How somebody in a long robe moves: arms that reach for places, feet that stay where they are put, a spine that bends as one. Shared by the
# Penitent and the Vigil Saint, whose own acts.py say what they do with it. Metres of the creature itself.
from anatomy import *
import anatomy


def body(table, high=1.75):
    # Takes the skeleton in: which way each hand lies at rest, and how long he stands.
    global B, HIGH, K, REST, HELD
    anatomy.dry({k: v for k, v in table.items() if not k.startswith(('Sway', 'Guard'))}); B = anatomy.bones; HIGH = high; K = high / 1.75; REST = {}; HELD = {}
    for S in 'LR':
        w, f = B['Hand' + S][0], B['Hand' + S][1]; d = (f - w).normalized(); t = B[f'Thumb{S}1'][1] - B[f'Hand{S}'][0]; s = 1 if S == 'L' else -1
        # Across the palm, from the little finger's side to the thumb's; and out of the back of the hand.
        a = (t - d * t.dot(d)).normalized(); a = (a - d * a.dot(d)).normalized(); n = d.cross(a) * -s; REST[S] = (d, a, n); h = STAFF_AXIS.get(S, a); e = (d - h * d.dot(h)).normalized(); HELD[S] = (e, h, e.cross(h) * -s)
    limbs = {}
    for S in 'LR': limbs['arm' + S] = dict(bones=[k for k in ('UpperArm' + S, 'Forearm' + S, 'Hand' + S, 'ForeTwist' + S) if k in B], side=S, solve=arm_); limbs['leg' + S] = dict(bones=['Thigh' + S, 'Shin' + S, 'Foot' + S], side=S, solve=leg_)
    living(limbs, None); anatomy.CALM = calm; return B
STAFF_AXIS = {}


def hinge(b, name, root, goal, l0, l1, pole):
    # Where the elbow or the knee goes: toward its pole, unless it has been told better (calm).
    d = goal - root; d = d.normalized() if d.length > 1e-6 else V((0, 0, -1)); side = b.pose.get('_side', {}).get(name); e = bend(root, goal, l0, l1, side if side is not None else pole); s = (e - root) - d * (e - root).dot(d); b.__dict__.setdefault('bent', {})[name] = [d, s.normalized() if s.length > 1e-6 else d.orthogonal().normalized(), None]; return e
def eased(x, loop, limit, ends=60.):
    # The line of numbers (one row a frame) as close to what it was as it can be with no step longer than the limit.
    from scipy.linalg import solveh_banded
    x = np.asarray(x, float); x = x[:, None] if x.ndim == 1 else x; step = lambda y: np.linalg.norm(np.diff(y, axis=0), axis=1).max() if len(y) > 1 else 0.
    if step(x) <= limit: return x
    n = len(x) - 1; y = np.concatenate([x[:-1] - (x[-1] - x[0]), x, x[1:] + (x[-1] - x[0])]) if loop else x; m = len(y); w = np.ones(m)
    if not loop: w[0] = w[-1] = ends
    for lam in (1., 2., 4., 8., 16., 32., 64., 128., 256., 512.):
        D = np.zeros((3, m)); D[0] = w; c = (1., -2., 1.)
        for i in range(3):
            for j in range(i, 3): D[j - i, i:m - 2 + i] += lam * c[i] * c[j]
        z = solveh_banded(D, y * w[:, None], lower=True); z = z[n:2 * n + 1] if loop else z
        if step(z) <= limit: break
    return z
def calm(track, limbs, loop):
    n = len(track); side = [{} for _ in track]; end = [{} for _ in track]; work = 0
    for name in limbs:
        if n < 3 or not all(name in b.__dict__.get('bent', {}) for b in track): continue
        A = [b.bent[name] for b in track]; ref = A[0][1].copy(); refs, phi = [ref], [0.]
        for f in range(1, n):
            d0, d1 = A[f - 1][0], A[f][0]; ref = d0.rotation_difference(d1) @ ref; ref = (ref - d1 * ref.dot(d1)).normalized(); s = A[f][1]; a = np.arctan2(d1.dot(ref.cross(s)), ref.dot(s)); phi.append(phi[-1] + (a - phi[-1] + pi) % (2 * pi) - pi); refs.append(ref)
        psi = eased(phi, loop, radians(24))[:, 0]
        if np.abs(psi - phi).max() > 1e-4:
            work += 1
            for f in range(n): side[f][name] = Q(A[f][0], float(psi[f])) @ refs[f]
        if A[0][2] is None: continue
        q = [a[2].copy() for a in A]
        for f in range(1, n):
            if q[f].dot(q[f - 1]) < 0: q[f] = -q[f]
        x = np.array([tuple(k) for k in q]); flip = loop and x[0] @ x[-1] < 0; z = eased(x, loop and not flip, 2 * sin(radians(38) / 2) * .5)      # half the angle, as quaternions have it
        if np.abs(z - x).max() > 1e-4:
            work += 1
            for f in range(n): end[f][name] = Q(z[f] / np.linalg.norm(z[f]))
    if work:
        out = []
        for b, s, e in zip(track, side, end): p = dict(b.pose); p['_side'], p['_end'] = s, e; out.append(Body(p, limbs))
        track = out
    # The same for how a long bone is rolled about itself, which moves nothing but the hide on it.
    roll = [{} for _ in track]; work = 0
    for name, l in limbs.items():
        if n < 3 or name[:3] not in ('arm', 'leg'): continue
        for k in l['bones'][:2]:
            d = [(b.tip(k) - b.at[k]).normalized() for b in track]; t, phi = track[0].turn[k].copy(), [0.]
            for f in range(1, n): t = d[f - 1].rotation_difference(d[f]) @ t; q = track[f].turn[k] @ t.inverted(); a = 2 * np.arctan2(V((q.x, q.y, q.z)).dot(d[f]), q.w); phi.append(phi[-1] + (a - phi[-1] + pi) % (2 * pi) - pi)
            psi = eased(phi, loop, radians(20))[:, 0]
            if np.abs(psi - phi).max() > 1e-4:
                work += 1
                for f in range(n): roll[f][k] = float(np.degrees(psi[f] - phi[f]))
    if work:
        out = []
        for b, r in zip(track, roll): p = dict(b.pose); p['_roll'] = r; out.append(Body(p, limbs))
        track = out
    # And how far each hand is turned about its own forearm. Palm down to palm up is half a turn, and in an arm the whole of the forearm makes it, one bone
    # lying down across the other; left to the wrist it would wring that like a cloth. And there is a place it cannot pass: a hand that would have to go
    # round that way goes back the way it came.
    turned = [{} for _ in track]
    for name, l in limbs.items():
        if len(l['bones']) < 4 or not name.startswith('arm'): continue
        lo = radians(-110 if l['side'] == 'R' else -250); W = [wrung(b, l) for b in track]; phi = np.array([(a - lo) % (2 * pi) + lo for a, _ in W]); rho = np.array([tuple(r) for _, r in W])
        if n >= 3: phi, rho = eased(phi, loop, radians(24))[:, 0], eased(rho, loop, radians(26))      # bent back one moment and forward the next, it goes by way of straight
        for f in range(n): turned[f][name] = (float(phi[f]), V(rho[f]))
    if not turned[0]: return track
    out = []
    for b, r in zip(track, turned): p = dict(b.pose); p['_twist'] = r; out.append(Body(p, limbs))
    return out
def within(b, l, w, loose=1.):
    # No wrist folds back on its own forearm: past seventy degrees it gives less and less, and never a hundred, but where it is leant on.
    F, H = l['bones'][1:3]; x = (B[F][1] - B[F][0]).normalized(); d, h = b.turn[F] @ x, w @ x; a = d.angle(h); lo, hi = radians(70), radians(100)
    if a <= lo or loose <= 0: return w
    to = lo + (hi - lo) * (1 - np.exp(-(a - lo) / (hi - lo))); ax = h.cross(d); return Q(ax.normalized(), float(a - to) * loose) @ w if ax.length > 1e-4 else w
def wrung(b, l):
    # A hand against its forearm: how far round it is turned about the arm, and then how it is bent (an axis across the arm, as long as the bend is wide).
    _, F, H = l['bones'][:3]; q = b.turn[F].inverted() @ b.turn[H]; x = (B[F][1] - B[F][0]).normalized(); a = float(2 * np.arctan2(V((q.x, q.y, q.z)).dot(x), q.w)); s = q @ Q(x, -a); s = s if s.w >= 0 else -s; ax, an = s.to_axis_angle(); return a, ax * an


def arm_(b, name, l):
    S = l['side']; s = 1 if S == 'L' else -1; A, F, H = l['bones'][:3]; p = b.pose.get('hand' + S)
    if p is None: [b.set(k, euler(b.pose.get(k, (0, 0, 0)))) for k in (A, F, H)]; grip_(b, S, 12); return
    free = max(0, min(1, p.get('free', 0))); at = V(p['at']); at = b.point('Chest', at) * (1 - free) + at * free; _, h = b.base(A); pole = V(p.get('pole', (.55, .55, -.62))); pole.x *= s; pole = b.turn['Chest'] @ pole
    if p.get('slide', 0) > .5:
        # A hand that lies on the ground and cannot get there comes nearer along the ground, and does not hang short in the air.
        most = (length(A) + length(F)) * .985; d = at - h; flat = sqrt(d.x ** 2 + d.y ** 2)
        if d.length > most and flat > 1e-4: k = sqrt(max(.0, most ** 2 - d.z ** 2)) / flat; at = V((h.x + d.x * min(1, k), h.y + d.y * min(1, k), at.z))
    el = hinge(b, name, h, at, length(A), length(F), pole); r_ = b.pose.get('_roll', {}); b.aim(A, el - h, r_.get(A, 0)); at = el + (at - el).normalized() * length(F); b.aim(F, at - b.tip(A), r_.get(F, 0))
    d0, a0, n0 = REST[S]
    if 'dir' in p or 'across' in p:
        q = b.turn['Chest'].slerp(Q((1, 0, 0, 0)), max(free, min(1, p.get('level', 0)))); first = p.get('first', 0) > .5; d = V(p.get('dir', (0, -1, 0))); a = V(p.get('across', (0, 0, 1))); d, a = q @ d, q @ a
        if first: a = a.normalized(); d = (d - a * d.dot(a)).normalized()
        else: d = d.normalized(); a = (a - d * a.dot(d)).normalized()
        n = d.cross(a) * -s; R1 = M((d, a, n)).transposed(); R0 = M(HELD[S] if first else REST[S]).transposed(); w_ = within(b, l, b.pose.get('_end', {}).get(name) or (R1 @ R0.transposed()).to_quaternion(), max(1 - max(0, min(1, p.get('slide', 0))), min(1, max(0, b.tip(F).z / K - .09) / .05))); b.bent[name][2] = w_; b.force(H, w_)
    else: b.set(H, euler(b.pose.get(H, (0, 0, 0))))
    tw = b.pose.get('_twist', {}).get(name)
    if tw is not None: tw, r = tw; x = (B[F][1] - B[F][0]).normalized(); q = b.turn[F].copy(); b.force(F, q @ Q(x, tw / 3)); b.force(l['bones'][3], q @ Q(x, tw * 2 / 3)); b.force(H, q @ (Q(r.normalized(), r.length) if r.length > 1e-6 else Q((1, 0, 0, 0))) @ Q(x, tw))      # a third of it at the elbow, a third half way down, a third at the wrist
    grip_(b, S, p.get('grip', 14), p.get('thumb'), p.get('fan', 0), p.get('claw', 0), p.get('point', 0))
FREE = ('Index', 'Middle', 'Ring', 'Little')
def grip_(b, S, deg, thumb=None, fan=0, claw=0, point=0):
    # fan: fingers of their own spread this far apart (degrees between two). claw: and shut one after another, the little one first. point: the forefinger as told, the rest shut.
    d0, a0, n0 = REST[S]; ax = n0.cross(d0).normalized(); g = deg if isinstance(deg, (tuple, list)) else (deg, deg * 1.05, deg * .7)
    for i in range(3):
        if f'Grip{S}{i + 1}' in B: b.set(f'Grip{S}{i + 1}', Q(ax, radians(g[i])))
        for k, f in enumerate(FREE):
            if f'{f}{S}{i + 1}' in B: q = Q(ax, radians(g[i] + claw * (k - 1.5) + (((74, 92, 56)[i] - g[i]) * point if f != 'Index' else 0))); b.set(f'{f}{S}{i + 1}', Q(n0, radians((1.5 - k) * fan * (1 if S == 'R' else -1))) @ q if i == 0 and fan else q)
    t = B[f'Thumb{S}2'][1] - B[f'Thumb{S}1'][0]; ay = n0.cross(t.normalized()).normalized(); q = thumb if thumb is not None else min(34, (g[0] + g[1]) * .28)
    for i in range(3): b.set(f'Thumb{S}{i + 1}', Q(ay, radians(q * (.5, .9, .7)[i])))


def leg_(b, name, l):
    S = l['side']; s = 1 if S == 'L' else -1; T, S_, F = l['bones']; r = B[F][0]
    if b.pose.get('stiff', 0) > .5: [b.set(k, Q((1, 0, 0, 0))) for k in (T, S_, F)]; return      # all of a piece
    f = b.pose.get('foot' + S, (r.x, r.y, 0, 0, 0)); _, h = b.base(T); goal = V((f[0], f[1], f[2] + r.z)); q = Q((0, 0, 1), radians(f[4])) @ Q((1, 0, 0), radians(f[3]))
    if f[3] > 0: goal = goal + V((0, .05 * K * sin(radians(f[3])), .12 * K * sin(radians(f[3]))))
    kn = hinge(b, name, h, goal, length(T), length(S_), V((s * (.12 + b.pose.get('splay' + S, b.pose.get('splay', 0))), -1, .1))); r_ = b.pose.get('_roll', {}); b.aim(T, kn - h, r_.get(T, 0)); b.aim(S_, goal - b.tip(T), r_.get(S_, 0)); q = b.pose.get('_end', {}).get(name) or q; b.bent[name][2] = q; b.force(F, q)


def P(dip=0, fwd=0, side=0, hips=(0, 0, 0), bow=0, lean=0, twist=0, head=(0, 0, 0), jaw=0, R=None, L=None, fL=None, fR=None, **k):
    # bow, lean, twist: forward, sideways and round, shared along the spine. Feet: x, y, z, heel lifted (degrees), turned out.
    r = B['FootL'][0].x; p = {'move': (side * K, -fwd * K, -dip * K), 'Hips': hips, 'Spine': (bow * .22, lean * .25, twist * .22), 'Spine2': (bow * .30, lean * .35, twist * .34), 'Chest': (bow * .48, lean * .40, twist * .44), 'Neck': (head[0] * .4, head[1] * .4, head[2] * .4), 'Head': (head[0] * .6, head[1] * .6, head[2] * .6), 'Jaw': (jaw, 0, 0), 'footL': fL or (r, B['FootL'][0].y, 0, 0, 8), 'footR': fR or (-r, B['FootR'][0].y, 0, 0, -8)}
    if R: p['handR'] = R
    if L: p['handL'] = L
    p.update(k); return p
def foot(S, x=0, y=0, z=0, heel=0, out=8): s = 1 if S == 'L' else -1; r = B['Foot' + S][0]; return (r.x + s * x * K, r.y - y * K, z * K, heel, s * out)
def hand(at, dir=(0, -1, 0), across=(0, 0, 1), grip=14, free=0, first=0, pole=None, thumb=None, level=0, fan=None, claw=None, point=None):
    # level: turned by the world and not by the chest, though it goes where the chest takes it. free: neither.
    # first: 1 when it is what is held that must lie true ('across'), 0 when it is the way the fingers point.
    q = dict(at=tuple(c * K for c in at), dir=dir, across=across, grip=grip if isinstance(grip, tuple) else (grip, grip * 1.05, grip * .7), first=first, level=level, free=free, pole=pole or (.55, .55, -.62))      # pole: which way the elbow goes, outward first
    if thumb is not None: q['thumb'] = thumb
    if fan is not None: q['fan'] = fan
    if claw is not None: q['claw'] = claw
    if point is not None: q['point'] = point
    return q


def stride(step, high=.06, duty=.62, bob=.02, sway=.02, roll=3, turn=5, heel=24, drag=1., wide=0.):
    # Two feet, half a turn apart. drag: how much of the lift the left one gets.
    def go(p, t, sec):
        for i, S in enumerate('LR'):
            ph = (t + .5 * i) % 1; up = high * (drag if S == 'L' else 1)
            if ph < duty: y, z, h = step * (.5 - ph / duty), 0, heel * max(0, (ph / duty - .72) / .28)
            else: q = (ph - duty) / (1 - duty); e = q * q * (3 - 2 * q); y, z, h = step * (e - .5), up * sin(pi * q), heel * (1 - q) * .8 - 12 * sin(pi * q) * q
            f = foot(S, wide, y, z, h, 6); p['foot' + S] = f
        m = V(p['move']); a = 2 * pi * t; c = cos(a - .35); p['move'] = (m.x + sway * K * c, m.y, m.z - bob * K * (.5 + .5 * cos(2 * a + .2))); h = V(p['Hips']); p['Hips'] = tuple(h + V((0, roll * c, turn * sin(a + .6)))); q = V(p['Chest']); p['Chest'] = tuple(q + V((0, -roll * .8 * c, -turn * 1.2 * sin(a + .6))))
    return go
