"""The hand of the player's body (Assets/CharacterValidation/DungeonMotion.fbx), as the hand the player sees.

The person asked for the first-person hands to match the third-person ones (2026-12-22). BodyArm is the same kind of thing as
armlib.Arm, with the body's own measures: broad palm, short round fingers, a thick wrist, no nails, creases or tendons. All
numbers below are the body's, in its own millimetres, read off its mesh section by section (hand 207 mm long, palm 157 wide),
and K brings them to the size it is seen at. The layout of points and the bones are armlib's, so every point of the old hand has
its fellow here: warp() carries whatever was made for the old hand (gloves, plates, claws) over to this one."""
import numpy as np
import armlib as A
from armlib import *

K = .75                        # the body's hand, seen at this size: 155 mm long, 118 across the palm
LEAN = 6.0                     # degrees the hand is turned thumbwards at the wrist: the body's leans that far to the little finger
S_ARM = A.FOREARM / 197.0      # the forearm keeps the length the view was composed for; its thickness is the body's

def lean(P):
    P = np.array(P, float); a = np.radians(LEAN); c, s = np.cos(a), np.sin(a); q = P.copy()
    q[..., 0] = P[..., 0] * c - P[..., 2] * s; q[..., 2] = P[..., 0] * s + P[..., 2] * c
    t = smoothstep(-6, 30, P[..., 2])[..., None]; return P * (1 - t) + q * t

#         knuckle, middle joint, end joint, tip (the tip's own middle)
JOINT = {'Thumb':  ((-35, -14, 49), (-72, -33, 86), (-88.5, -42, 112.6), (-91.5, -56, 143)),
         'Index':  ((-46.5, -2, 113.6), (-44.5, -3, 146.6), (-45.5, -11, 167.2), (-49, -26.5, 195.5)),
         'Middle': ((0, 0, 101.4), (2, -1.5, 139.6), (1.5, -9.7, 163.9), (-1, -28, 201)),
         'Ring':   ((48, 0, 104.2), (49.5, -1.8, 139.5), (48.8, -9.8, 161.7), (46, -27, 194)),
         'Little': ((96.8, -1.8, 114.6), (98.0, -2.9, 140.9), (96.0, -10.7, 156.8), (93, -22, 174))}
#         half widths, heights above, depths below at: root, knuckle, 1/2, 3/4, joint, 1/2, joint, 1/4, 1/2, 3/4, tip
GIRTH = {'Index':  ([14, 15, 16.8, 17.8, 18, 17.3, 16.2, 15.2, 14.2, 13, 11.5], [13, 14, 16.8, 17.8, 16.9, 16.6, 15, 14.4, 13.8, 12.6, 11], [14, 15.4, 17.5, 17.5, 18, 17.2, 17.3, 16.4, 15, 13.4, 11.5]),
         'Middle': ([15, 16, 18, 19.5, 18.8, 18.2, 17.2, 16.5, 15.5, 14.2, 12.5], [25, 25, 23.5, 21, 17.6, 16.7, 15.3, 15, 14.8, 13.6, 12], [16, 18, 19, 18.5, 19, 18.9, 19, 18, 17, 15.2, 13]),
         'Ring':   ([15, 16, 17.5, 18.4, 18, 17.5, 17.1, 16.4, 15, 13.4, 12], [24, 24, 21.5, 19.2, 16.6, 15.8, 14.2, 14, 13.8, 12.6, 11], [15, 16.4, 17.3, 17.8, 18.6, 18.5, 18.9, 18, 16.6, 14.6, 12.5]),
         'Little': ([11, 12, 15.2, 15.9, 15.8, 15.3, 13.7, 12.6, 11.4, 10.4, 9.5], [10, 11.5, 14, 15.6, 14.1, 14, 12.2, 11.6, 11, 10, 9], [10, 11, 14.6, 16.2, 16.5, 15.8, 14.9, 13.6, 12.4, 11, 9.5]),
         'Thumb':  ([22, 24, 24, 23.5, 21.6, 18.2, 16.1, 15.4, 14.4, 13, 11.5], [18, 21, 20.5, 19, 16.9, 16.5, 15.4, 15, 14.4, 13, 11], [20, 24, 23, 20, 18.8, 16, 16.6, 16, 15, 13.6, 11.5])}
WEB = {'Index': 127, 'Middle': 125, 'Ring': 122, 'Little': 121}       # how far out each finger comes free

def body_tube(f):
    p = lean(np.array(JOINT[f])) * K; L = np.linalg.norm(np.diff(p, axis=0), axis=1); a, b, c = np.cumsum(L)
    d = nrm(p[1] - p[0])
    up = np.array([0, 1., 0]) if f != 'Thumb' else np.array([-.80, .58, -.15])
    up = nrm(up - d * (up @ d))
    st = [-.3 * L[0], 0, .5 * a, .75 * a, a, a + .5 * L[1], b, b + .25 * L[2], b + .5 * L[2], b + .75 * L[2], c]
    w, ht, hb = [[q * K for q in g] for g in GIRTH[f]]
    T = Tube(p, up, st, w, ht, hb, 2.1, cap=(10 * K, (11 if f == 'Little' else 14) * K), samples=64, smooth=5.0, capA=2)
    k = L[2] / 21.0; T.joints = [0, a, b, c]; T.nail = (b + .30 * L[2], c, 1); T.name = f; T.k = k; T.up = up; return T

class BodyArm(Arm):
    JK = .62; ROOT = (14, 18, 22, 26, 30)
    def base_z(self, f): return WEB[f] * K
    def size(self, f): return self.fingers[f].k
    def finger_joints(self, f): p = lean(np.array(JOINT[f])) * K; return list(p), self.fingers[f].up
    def thumb_joints(self): p = lean(np.array(JOINT['Thumb'])) * K; return list(p), self.thumb.up
    def __init__(self):
        self.calm = None; self.creases = []; self.dorsal = []; self.VEIN_H = []; self.VEIN_A = []
        z  = [-520, -407, -300, -260, -230, -200, -170, -140, -110, -80, -50, -30, -15, 0, 15, 30, 45, 60, 75, 90, 101, 112]
        x0 = [-62, -62, -66, -65, -64, -62, -60, -61, -61, -59, -57, -56, -55, -54.5, -55, -56, -55, -54, -56, -57, -56, -54]       # thumb side
        x1 = [62, 62, 62, 60, 58, 58, 59, 58.5, 58, 55, 52, 50.6, 52.2, 56.6, 64.5, 76, 84, 91, 97, 100.5, 100, 98]                  # little side
        ht = [60, 60, 61, 59, 57, 55, 56.5, 59, 59, 57, 53.4, 50.5, 48, 46, 45.7, 41, 37, 33, 30.5, 28.5, 27, 25]
        hb = [60, 60, 60, 59.3, 59, 59, 57.6, 57, 55.7, 52.3, 48.5, 46, 44.5, 42.6, 41, 38, 33, 27, 24, 21, 19, 18]
        n  = [2, 2, 2, 2, 2, 2, 2, 2, 2, 2.05, 2.1, 2.1, 2.1, 2.1, 2.15, 2.2, 2.3, 2.4, 2.5, 2.5, 2.5, 2.5]
        z = np.array(z, float); x0, x1 = np.array(x0), np.array(x1); C = np.stack([(x0 + x1) / 2, 0 * z, z], 1); C[:, 0] *= smoothstep(-40, 10, z); C = lean(C) * K
        C[:, 2] = np.where(z < 0, z * K * S_ARM / 1.0 * (1 / K) , C[:, 2])
        zz = np.linspace(C[0, 2], C[-1, 2], 130); P = np.stack([pchip(C[:, 2], C[:, 0], zz), 0 * zz, zz], 1)
        L = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))]); st = np.interp(C[:, 2], zz, L)
        self.core = Tube(P, (0, 1, 0), st, (x1 - x0) / 2 * K, np.array(ht) * K, np.array(hb) * K, n, cap=(0, 24), samples=130)
        self.muscles = []
        def pad(name, pts, up, w, h, k, cap=10):
            p = catmull(lean(np.array(pts, float)) * K, 8); s = np.linalg.norm(np.diff(p, axis=0), axis=1).sum(); self.muscles.append((name, Tube(p, up, np.linspace(0, s, len(w)), np.array(w) * K, np.array(h) * K, None, 2.0, cap=(cap, cap), samples=24), k))
        pad('ball', [(-20, -14, 14), (-34, -22, 42), (-50, -27, 66)], (-.35, -1, 0), [16, 23, 18], [13, 19, 15], 14)       # the ball of the thumb
        # each finger's own root in the palm, so that the edge of the hand runs out into it
        for f, x, r in (('Index', -45, 16), ('Middle', 0, 19), ('Ring', 47, 18), ('Little', 90, 13.5)):
            k = JOINT[f]; e = np.array(k[0]) + (np.array(k[1]) - k[0]) * .35; pad('root' + f, [(x * .84, -2, 62), (x * .95, -1.5, 90), e], (0, 1, 0), [r * .9, r, r * .98], [r * .9, r, r], 12, 14)
        self.fingers = {f: body_tube(f) for f in FN}; self.thumb = body_tube('Thumb'); self.webs = []
        for f, g, zw in (('Index', 'Middle', 124), ('Middle', 'Ring', 122.5), ('Ring', 'Little', 119)):
            a, b = self.fingers[f], self.fingers[g]; mid = lambda q: (self._atz(a, q) + self._atz(b, q)) / 2
            p0, p1 = mid((zw - 26) * K), mid((zw - 4) * K)
            self.webs.append(Tube([p0, (p0 + p1) / 2, p1], (0, 1, 0), [0, 5, 11, 17], [8, 7.5, 7, 6.5], [16, 14, 11, 8], [12, 11, 10, 8], 2.2, cap=(5, 5), samples=12))
        self.sheet = [lean(np.array(q, float)) * K for q in ((-32, -6, 40), (-60, -26, 70), (-43, -3, 90))]
    def body(self, P, level=2):
        d = self.core(P, level, 60)
        for _, m, k in self.muscles: d = smin(d, m(P, level), k)
        near = ((P > np.array([-90, -60, 0])) & (P < np.array([20, 40, 110]))).all(1)
        if near.any(): d[near] = smin(d[near], tri_sheet(P[near], *self.sheet, 8.5), 12)
        return d
    body_full = body
    def __call__(self, P, level=2, skip=()):
        P = np.asarray(P, float); d = self.body(P, level); near = P[:, 2] > -10
        if near.any():
            Q = P[near]; dn = d[near]
            for w in self.webs: dn = smin(dn, w(Q, level), 7)
            dn = smin(dn, self.thumb(Q, level), 12); f = np.full(len(Q), A.BIG); kf = .02 + 5 * smoothstep(97, 88, Q[:, 2])
            for t in self.fingers.values(): f = smin(f, t(Q, level), kf)
            d[near] = smin(dn, f, 9)
        return d

# ------------------------------------------------------------------ carrying over what was made for the old hand
class Warp:
    """A smooth change of space that takes the old arm's skin onto the new one, point for point. How far a thing stands off the skin stays."""
    def __init__(self, old, new, most=2600):
        z = old[:, 2]; keep = np.where(z > -330)[0]; r = np.random.default_rng(3); hand = keep[z[keep] > -30]; arm = np.setdiff1d(keep, hand)
        i = np.concatenate([r.choice(hand, min(len(hand), int(most * .82)), False), r.choice(arm, min(len(arm), int(most * .18)), False)])
        self.c = old[i]; n = len(i); D = np.linalg.norm(self.c[:, None] - self.c[None], axis=2)
        M = np.zeros((n + 4, n + 4)); M[:n, :n] = D - 1.2 * np.eye(n); M[:n, n] = 1; M[:n, n + 1:] = self.c; M[n:, :n] = M[:n, n:].T
        b = np.zeros((n + 4, 3)); b[:n] = new[i] - self.c; self.w = np.linalg.solve(M, b)
    def __call__(self, P):
        P = np.asarray(P, float); out = np.empty_like(P)
        for k in range(0, len(P), 3000):
            q = P[k:k + 3000]; D = np.linalg.norm(q[:, None] - self.c[None], axis=2); out[k:k + 3000] = q + D @ self.w[:len(self.c)] + self.w[len(self.c)] + q @ self.w[len(self.c) + 1:]
        return out
    def far(self, P):
        """The same, but what stands well off the hand (blades, spikes) goes along as it is, with the place it stands on."""
        P = np.asarray(P, float); lo, hi = np.array([-95., -48, -330]), np.array([60., 46, 205]); return self(np.clip(P, lo, hi)) + P - np.clip(P, lo, hi)

def smooth(V, F, tags):
    """Draws the palm, the roots of the fingers and the thumb's root even, without letting them shrink."""
    e = np.unique(np.sort(np.vstack([F[:, [i, (i + 1) % 4]] for i in range(4)]), 1), axis=0); deg = np.bincount(e.ravel(), minlength=len(V)).astype(float)[:, None]
    m = np.array([{'palm': 1., 'web': .8}.get(t[0], 0) if t[0] != 'thumb' else max(0, 1 - max(0, t[1] - 5) / 6) if t[1] < 99 else 0 for t in tags])
    f = np.array([t[0] == 'finger' for t in tags]); m[f] = .55 * smoothstep(104, 94, V[f, 2]); m = np.where(np.array([t[0] == 'arm' for t in tags]), smoothstep(-40, -5, V[:, 2]), m)[:, None]
    for _ in range(26):
        for s in (.55, -.565): q = np.zeros_like(V); np.add.at(q, e[:, 0], V[e[:, 1]]); np.add.at(q, e[:, 1], V[e[:, 0]]); V = V + s * m * (q / deg - V)
    # A face folded over in a web is pulled flat by its neighbours.
    ring = np.zeros((len(V), 3))
    for k in range(60):
        n = np.cross(V[F[:, 2]] - V[F[:, 0]], V[F[:, 3]] - V[F[:, 1]]); n /= np.linalg.norm(n, axis=1)[:, None] + 1e-9; ring[:] = 0
        for j in range(4): np.add.at(ring, F[:, j], n)
        about = sum(ring[F[:, j]] for j in range(4)) - 4 * n; bad = (n * about).sum(1) < .15 * np.linalg.norm(about, axis=1)
        if not bad.any(): break
        w = np.zeros(len(V)); w[F[bad].ravel()] = 1; q = np.zeros_like(V); np.add.at(q, e[:, 0], w[e[:, 1], None]); np.add.at(q, e[:, 1], w[e[:, 0], None]); w = np.maximum(w, np.minimum(q[:, 0], 1) * .6)
        q = np.zeros_like(V); np.add.at(q, e[:, 0], V[e[:, 1]]); np.add.at(q, e[:, 1], V[e[:, 0]]); V = V + .5 * w[:, None] * (q / deg - V)
    print('folded faces left: %d after %d rounds' % (bad.sum(), k)); return V

_pair = None
def pair():
    """-> old arm, new arm, faces, tags, old points, new points (same order)"""
    global _pair
    if _pair is None:
        import hashlib, os
        old = Arm(); d = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'Gear', '_cache'); os.makedirs(d, exist_ok=True); f = os.path.join(d, 'pair_' + hashlib.md5(open(A.__file__, 'rb').read()).hexdigest()[:10] + '.npz')
        if os.path.exists(f): z = np.load(f, allow_pickle=True); Vo, F, V0 = z['V'], z['F'], z['V0']; tags = [tuple(t) for t in z['tags']]
        else:
            Vo, F, tags, V0 = build_calm(old); g = np.empty(len(tags), object); g[:] = tags; np.savez(f, V=Vo, F=F, V0=V0, tags=g)
        new = BodyArm(); g = os.path.join(d, 'body_' + hashlib.md5(open(A.__file__, 'rb').read() + open(os.path.abspath(__file__), 'rb').read()).hexdigest()[:10] + '.npz')
        if os.path.exists(g): z = np.load(g, allow_pickle=True); Vn, Fn = z['V'], z['F']; build_mesh.labels = [tuple(t) for t in z['labels']]      # (the cut of the skin asks for them)
        else: Vn, Fn, tn = build_mesh(new); Vn = smooth(Vn, Fn, tn); l = np.empty(len(Fn), object); l[:] = build_mesh.labels; np.savez(g, V=Vn, F=Fn, labels=l)
        assert len(Vn) == len(Vo) and (Fn == F).all(), (len(Vn), len(Vo)); _pair = (old, new, F, tags, Vo, Vn, V0)
    return _pair
