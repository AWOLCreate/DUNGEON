# What is left of a statue some while after it came down: its pieces let fall in Blender's own physics, onto the floor and onto one another, until they lie.
import numpy as np
from math import *


def about(v, axis, deg): a = np.asarray(axis, float); a /= np.linalg.norm(a); c, s = cos(radians(deg)), sin(radians(deg)); return v * c + np.cross(a, v) * s + np.outer(v @ a, a) * (1 - c)
class Ground:
    # How high what lies there already comes, everywhere, on a net of two centimetres.
    G, N = .02, 200
    def __init__(s): s.H = np.zeros(s.N * s.N, np.float32)
    def under(s, v, f):
        # Which squares a thing covers, and its lowest and highest there; the middles of its faces too, or a net this fine would see between its corners.
        T = np.concatenate([f[:, [0, 1, 2]], f[:, [0, 2, 3]]]); P = np.concatenate([v] + [v[T[:, 0]] * b[0] + v[T[:, 1]] * b[1] + v[T[:, 2]] * b[2] for b in ((.5, .5, 0), (0, .5, .5), (.5, 0, .5), (1 / 3, 1 / 3, 1 / 3))]); i = np.clip(((P[:, :2] + s.G * s.N / 2) / s.G).astype(int), 0, s.N - 1); k = i[:, 0] * s.N + i[:, 1]; lo = np.full(s.N * s.N, 9., np.float32); np.minimum.at(lo, k, P[:, 2].astype(np.float32)); hi = np.full(s.N * s.N, -9., np.float32); np.maximum.at(hi, k, P[:, 2].astype(np.float32)); on = np.flatnonzero(lo < 8); return on, lo[on], hi[on]
    def lay(s, v, f, sink=100., gap=.012):
        # Set down from above until it touches (or, when less than all of it has to clear, sinks into what is soft).
        on, lo, hi = s.under(v, f); z = float(np.percentile(s.H[on] - lo, sink)) + gap; s.H[on] = np.maximum(s.H[on], hi + z); return v + (0, 0, z)


def stacked(L, rng, wide):
    # Every piece on its flat side, more or less, and clear of all the others, the big ones first: a tower that cannot stand.
    g = Ground(); out = [None] * len(L)
    for i in sorted(range(len(L)), key=lambda i: -np.prod(np.ptp(L[i][0], 0)) ** .5 * rng.uniform(.6, 1.4)):
        v, f = L[i]; w = v - v.mean(0); _, _, A = np.linalg.svd(w[::max(1, len(w) // 400)], full_matrices=False); A = A * np.array((1, 1, np.sign(np.linalg.det(A))))[:, None]; s = rng.choice((-1, 1)); q = (w @ A.T) * (1, s, s); e = rng.uniform(0, 2 * pi); q = about(about(q, (cos(e), sin(e), 0), rng.uniform(4, 24)), (0, 0, 1), rng.uniform(0, 360)); u = rng.uniform(0, 2 * pi); r = wide * rng.uniform(0, 1) ** .7; out[i] = g.lay(q + (r * cos(u), r * sin(u), 0), f)
    return out
def fallen(L, seed=5, seconds=3.5, wide=.36, near=.60, most=.34):
    # L: (points, faces) of every piece. Gives the points where they come to lie. Whatever slid off beyond 'near' is brought in again, never farther than 'most' beyond it.
    import bpy
    P = stacked(L, np.random.default_rng(seed), wide); bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene; sc.render.fps = 60; bpy.ops.rigidbody.world_add(); w = sc.rigidbody_world; w.substeps_per_frame = 14; w.solver_iterations = 24; n = int(seconds * 60); w.point_cache.frame_start = sc.frame_start = 1; w.point_cache.frame_end = sc.frame_end = n; obs = []; mid = [p.mean(0) for p in P]
    def body(name, v, f, kind, shape, at, mass=1.):
        me = bpy.data.meshes.new(name); me.from_pydata(v.tolist(), [], [list(dict.fromkeys(q)) for q in f.tolist()]); o = bpy.data.objects.new(name, me); sc.collection.objects.link(o); bpy.context.view_layer.objects.active = o; o.select_set(True); bpy.ops.rigidbody.object_add(); b = o.rigid_body; b.type = kind; b.collision_shape = shape; b.mesh_source = 'BASE'; b.friction = .85; b.restitution = .02; b.use_margin = True; b.collision_margin = .0015; o.location = tuple(float(q) for q in at); o.select_set(False)
        if kind == 'ACTIVE': b.mass = mass; b.linear_damping = .06; b.angular_damping = .25
        return o
    body('floor', np.array([(x, y, z) for z in (-.25, .25) for x, y in ((-4, -4), (4, -4), (4, 4), (-4, 4))], float), np.array(((0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7))), 'PASSIVE', 'BOX', (0, 0, -.25))
    for i, (p, (_, f), c) in enumerate(zip(P, L, mid)): a = np.linalg.norm(np.cross(p[f[:, 2]] - p[f[:, 0]], p[f[:, 3]] - p[f[:, 1]]), axis=1).sum() / 4; obs.append(body(f'p{i}', (p - c) * .97, f, 'ACTIVE', 'CONVEX_HULL', c, max(.2, a * .016 * 2600)))
    for f in range(1, n + 1): sc.frame_set(f)
    dg = bpy.context.evaluated_depsgraph_get(); out = []
    for o, p, c in zip(obs, P, mid): M = np.array(o.evaluated_get(dg).matrix_world); q = (p - c) @ (M[:3, :3] / np.linalg.norm(M[:3, :3], axis=0)).T + M[:3, 3]; m = q.mean(0); r = hypot(m[0], m[1]); k = r if r < near else near + most * (1 - exp(-(r - near) / .45)); out.append(q - m * (1, 1, 0) * (1 - k / max(r, 1e-6)))
    return out
