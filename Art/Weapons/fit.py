import re
# Build queue item 7: fit a Pixal3D weapon to the old model's frame, cut it to budget, make a distance LOD, export.
#   blender -b --factory-startup -P fit.py -- <glb> <old fbx> <old object name> <out folder> <Name> [tris] [lod tris] [flip]
# Writes <out>/<Name>.fbx (objects <Name> and <Name>_LOD1), <Name>_Base.png, <Name>_Mask.png (URP: metal in R,
# occlusion in G, smoothness in A), <Name>_Normal.png and review renders <Name>_views.png (side, back, edge, flat, top).
# Frame (shared with every held item, see Art/PhaseXII/starter_arms.py): the weapon stands along +Z, the middle of the
# main grip at the origin, edge or face toward +X. The new mesh takes the old one's length, its grip centre and its
# facing, chosen by comparing width profiles along the length for all eight ways the generated mesh can lie.
import bpy as b, bmesh, os, sys, math
import numpy as np
from mathutils import Vector as V, Matrix

a = sys.argv[sys.argv.index('--') + 1:]
glb, oldfbx, oldname, out, name = a[:5]
tris = int(a[5]) if len(a) > 5 else 5000
lodtris = int(a[6]) if len(a) > 6 else 1200
force = a[7] if len(a) > 7 else ''
TEX = 1024
os.makedirs(out, exist_ok=True)
b.ops.wm.read_factory_settings(use_empty=True)
sc = b.context.scene


def world_verts(o):
    m = o.matrix_world
    return np.array([tuple(m @ v.co) for v in o.data.vertices])


# ---- the old model
if oldfbx.lower().endswith('.obj'):
    # WeaponRemake.Export: the model's renderers in Unity axes; back to Blender's frame (x, y, z) = (-xu, -zu, yu)
    vs, fs = [], []
    for line in open(oldfbx):
        p = line.split()
        if p and p[0] == 'v':
            xu, yu, zu = map(float, p[1:4])
            vs.append((-xu, -zu, yu))
        elif p and p[0] == 'f':
            fs.append(tuple(int(q.split('/')[0]) - 1 for q in p[1:4]))
    me = b.data.meshes.new(oldname)
    me.from_pydata(vs, [], fs)
    sc.collection.objects.link(b.data.objects.new(oldname, me))
else:
    b.ops.import_scene.fbx(filepath=oldfbx)
old = next((o for o in sc.objects if o.type == 'MESH' and (o.name == oldname or o.name.split('.')[0] == oldname)), None)
if old is None:
    raise SystemExit('FIT no object %s in %s: %s' % (oldname, oldfbx, [o.name for o in sc.objects if o.type == 'MESH'][:80]))
# The armory file lays its weapons out side by side (location x = 0.9 per item); the game uses the mesh in its own
# frame, so drop the layout offset and keep only the import's axis turn.
old.location = (0, 0, 0)
b.context.view_layer.update()
P = world_verts(old)
z0, z1 = P[:, 2].min(), P[:, 2].max()
L = z1 - z0
print('FIT old %s length %.3f z %.3f..%.3f x %.3f..%.3f y %.3f..%.3f verts %d' % (oldname, L, z0, z1, P[:, 0].min(), P[:, 0].max(), P[:, 1].min(), P[:, 1].max(), len(P)))

def surface(o, n=30000):
    # area-weighted points on the surface: a low-poly old model and a dense generated one compare fairly
    me = o.data
    me.calc_loop_triangles()
    m = o.matrix_world
    co = np.array([tuple(m @ v.co) for v in me.vertices])
    tri = np.array([t.vertices[:] for t in me.loop_triangles])
    A, B, C = co[tri[:, 0]], co[tri[:, 1]], co[tri[:, 2]]
    area = np.linalg.norm(np.cross(B - A, C - A), axis=1) / 2
    rng = np.random.default_rng(1)
    k = rng.choice(len(tri), n, p=area / area.sum())
    u, v = rng.random(n), rng.random(n)
    sw = u + v > 1
    u[sw], v[sw] = 1 - u[sw], 1 - v[sw]
    return A[k] + (B[k] - A[k]) * u[:, None] + (C[k] - A[k]) * v[:, None]


S_old = surface(old)
W = max(np.abs(P[:, :2]).max() * 1.3, .03)
ZB, XB = 64, 32


def grids(Q):
    zi = np.clip(((Q[:, 2] - z0) / L * ZB).astype(int), 0, ZB - 1)
    g = []
    for ax in (0, 1):
        xi = np.clip(((Q[:, ax] + W) / (2 * W) * XB).astype(int), 0, XB - 1)
        h = np.zeros((ZB, XB), bool)
        h[zi, xi] = True
        g.append(h)
    return g


def iou(a, b2):
    return (a & b2).sum() / max(1, (a | b2).sum())


G_old = grids(S_old)
for o in list(sc.objects):
    b.data.objects.remove(o, do_unlink=True)

# grip centre of the old model (x, y at z = 0): the hand closes here
band = P[np.abs(P[:, 2]) < max(.01, L * .02)]
gx, gy = (band[:, 0].mean(), band[:, 1].mean()) if len(band) else (0, 0)

# grip centre of the old model (x, y at z = 0): the hand closes here
band = P[np.abs(P[:, 2]) < max(.01, L * .02)]
gx, gy = (band[:, 0].mean(), band[:, 1].mean()) if len(band) else (0, 0)

# ---- the generated mesh
b.ops.import_scene.gltf(filepath=glb)
ms = [o for o in sc.objects if o.type == 'MESH']
for o in sc.objects:
    o.select_set(o in ms)
b.context.view_layer.objects.active = ms[0]
if len(ms) > 1:
    b.ops.object.join()
new = b.context.view_layer.objects.active
for o in [o for o in sc.objects if o is not new]:
    b.data.objects.remove(o, do_unlink=True)
new.parent = None
b.ops.object.transform_apply(location=True, rotation=True, scale=True)
# glTF arrives split at every UV seam (thousands of islands). Weld the coincident points first: otherwise the loose-part
# split below sees islands, and the budget cut moves each side of a seam on its own, which tears the surface open.
# 'islandfirst': drop floating crumbs among the unwelded islands first, then weld (a model whose welded body reaches a
# stray sliver, the claws, would otherwise keep it and lose its fit).


def weld(o):
    bm = bmesh.new()
    bm.from_mesh(o.data)
    nv0 = len(bm.verts)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-6)
    bm.to_mesh(o.data)
    o.data.update()
    print('FIT welded %d -> %d points, open edges %d' % (nv0, len(bm.verts), sum(1 for e in bm.edges if e.is_boundary)))
    bm.free()


if 'islandfirst' not in force:
    weld(new)
# floating crumbs (a speck above a mace head): split into loose parts, drop those under 0.3% of the vertices, rejoin
b.ops.object.select_all(action='DESELECT')
new.select_set(True)
b.ops.object.mode_set(mode='EDIT')
b.ops.mesh.select_all(action='SELECT')
b.ops.mesh.separate(type='LOOSE')
b.ops.object.mode_set(mode='OBJECT')
parts = [o for o in sc.objects if o.type == 'MESH']
tot = sum(len(o.data.vertices) for o in parts)
main = [o for o in parts if len(o.data.vertices) >= tot * .003]
bq = np.concatenate([np.array([v.co[:] for v in o.data.vertices]) for o in main])
blo, bhi = bq.min(0), bq.max(0)
pad = (bhi - blo).max() * .02


def inside(o):
    # a small part that sits on the body (a grip wrap, a band, a rivet) stays; only floating specks go
    c = np.array([v.co[:] for v in o.data.vertices]).mean(0)
    return bool(np.all(c > blo - pad) and np.all(c < bhi + pad))


keep = [o for o in parts if len(o.data.vertices) >= tot * .003 or (inside(o) and 'strict' not in force)]
for o in parts:
    if o not in keep:
        b.data.objects.remove(o, do_unlink=True)
print('FIT loose parts %d kept %d' % (len(parts), len(keep)))
b.ops.object.select_all(action='DESELECT')
for o in keep:
    o.select_set(True)
b.context.view_layer.objects.active = keep[0]
if len(keep) > 1:
    b.ops.object.join()
new = b.context.view_layer.objects.active
if 'islandfirst' in force:
    weld(new)
# A reference drawn at a slant gives a slanted mesh, and the turns below are all right angles: first turn the mesh
# so its long axis (principal axis of the surface) lies on the nearest coordinate axis. Round things are left alone.
S0 = surface(new)
S0 = S0 - S0.mean(0)
ev, EV = np.linalg.eigh(np.cov(S0.T))
if ev[2] > 4 * ev[1]:
    a = EV[:, 2]
    k = int(np.argmax(np.abs(a)))
    e = np.zeros(3)
    e[k] = np.sign(a[k])
    v = np.cross(a, e)
    sn = np.linalg.norm(v)
    if sn > 1e-6:
        Kx = np.array([[0, -v[2], v[1]], [v[2], 0, -v[0]], [-v[1], v[0], 0]]) / sn
        ang = math.atan2(sn, float(a @ e))
        R0 = np.eye(3) + math.sin(ang) * Kx + (1 - math.cos(ang)) * Kx @ Kx
        M0 = np.eye(4)
        M0[:3, :3] = R0
        new.data.transform(Matrix(M0.tolist()))
        new.data.update()
        print('FIT slant removed %.1f degrees' % math.degrees(ang))
N = world_verts(new)
c = (N.min(0) + N.max(0)) / 2
ext = N.max(0) - N.min(0)
# Any of the three axes may be the length (a round shield or a book has no clear long axis): try each, both ends,
# four turns about the length; keep the one whose silhouettes overlap the old model's best.
AXR = {2: np.eye(3), 0: np.array([[0, 0, -1], [0, 1, 0], [1, 0, 0]]), 1: np.array([[1, 0, 0], [0, 0, -1], [0, 1, 0]])}
S_raw = surface(new) - c
best = None
forced = bool(re.match(r'a\d[nf]\d$', force.split(',')[0])) if force else False
for ax in (2, 0, 1):
    # 'longz': the generated thing's longest side is its height (a tower shield standing on its edge)
    if 'longz' in force and ax != {0: 0, 1: 1, 2: 2}[int(np.argmax(ext))]:
        continue
    R = AXR[ax]
    base = (N - c) @ R.T
    S_new = S_raw @ R.T
    for flip in (1, -1):
        for rot in range(4):
            ang = rot * math.pi / 2
            Rz = np.array([[math.cos(ang), -math.sin(ang), 0], [math.sin(ang), math.cos(ang), 0], [0, 0, 1]])
            F = np.diag([1, flip, flip])  # 180 degrees about X: swaps the ends
            Q = base @ (Rz @ F).T
            s = L / (Q[:, 2].max() - Q[:, 2].min())
            lo = (Q[:, 2] * s).min()
            T = (S_new @ (Rz @ F).T) * s
            T[:, 2] += z0 - lo
            Qs = Q * s
            Qs[:, 2] += z0 - lo
            band2 = Qs[np.abs(Qs[:, 2]) < max(.01, L * .02)]
            if len(band2):
                T[:, 0] += gx - band2[:, 0].mean()
                T[:, 1] += gy - band2[:, 1].mean()
            G = grids(T)
            score = 2 - iou(G[0], G_old[0]) - iou(G[1], G_old[1])
            key = 'a%d%s%d' % (ax, 'f' if flip < 0 else 'n', rot)
            print('FIT try %s %.3f' % (key, score))
            if 'headup' in force:
                # a haft weapon or staff: its widest part (head, blade, crystal) belongs at the top
                zb = np.clip(((T[:, 2] - z0) / L * 24).astype(int), 0, 23)
                wide = [np.ptp(T[zb == k, :2], 0).max() if (zb == k).sum() > 3 else 0 for k in range(24)]
                if int(np.argmax(wide)) < 12:
                    continue
                # and the head's broad side faces X (the old frame: edge or face toward +X), not Y
                top = T[T[:, 2] > z0 + L * .75]
                if len(top) and np.ptp(top[:, 0]) < np.ptp(top[:, 1]):
                    continue
            # a flat old model (blade, axe, spear leaf) has its width in X: the new one must lie the same way
            if not forced and np.ptp(P[:, 0]) > 1.3 * np.ptp(P[:, 1]) and np.ptp(T[:, 0]) < np.ptp(T[:, 1]):
                continue
            if force and force.split(',')[0] not in (key, key[2:]) and forced:
                continue
            if best is None or score < best[0]:
                best = (score, Rz @ F, s, key, R)
score, M3, s, key, R = best
print('FIT orientation %s score %.4f scale %.4f' % (key, score, s))
M = np.eye(4)
M[:3, :3] = M3 @ R * s
M[:3, 3] = -(M3 @ R @ c) * s
new.matrix_world = Matrix(M.tolist())
b.ops.object.select_all(action='DESELECT')
new.select_set(True)
b.ops.object.transform_apply(location=True, rotation=True, scale=True)
Q = world_verts(new)
dz = z0 - Q[:, 2].min()
bandn = Q[np.abs(Q[:, 2] + dz) < max(.01, L * .02)]
dx, dy = (gx - bandn[:, 0].mean(), gy - bandn[:, 1].mean()) if len(bandn) else (0, 0)
new.data.transform(Matrix.Translation((dx, dy, dz)))
new.data.update()
Q = world_verts(new)
print('FIT new length %.3f z %.3f..%.3f x %.3f..%.3f y %.3f..%.3f' % (Q[:, 2].max() - Q[:, 2].min(), Q[:, 2].min(), Q[:, 2].max(), Q[:, 0].min(), Q[:, 0].max(), Q[:, 1].min(), Q[:, 1].max()))

# ---- straighten: image-to-3D bends a flat-lying weapon through its thickness (Y). Take the centre line of each slice
# along the length, smooth it, and move every vertex back onto a straight one. Curves toward the edge (X) are kept.
if not 'keepbend' in force:
    co = np.array([v.co[:] for v in new.data.vertices])
    K = 48
    zi = np.clip(((co[:, 2] - z0) / L * K).astype(int), 0, K - 1)
    mid = np.array([np.median(co[zi == k, 1]) if (zi == k).any() else np.nan for k in range(K)])
    ok = ~np.isnan(mid)
    mid = np.interp(np.arange(K), np.arange(K)[ok], mid[ok])
    mid = np.convolve(np.pad(mid, 3, mode='edge'), np.ones(7) / 7, mode='valid')
    zc = (co[:, 2] - z0) / L * K - .5
    off = np.interp(zc, np.arange(K), mid) - np.interp(0, np.arange(K) * L / K + z0 + L / K / 2, mid)
    co[:, 1] -= off
    if 'swapbend' in force:
        # the curve came out through the thickness: turn it into the blade's own plane, tip sweeping back from the edge
        # only above the guard (the widest slice in the lower 40%), so the grip stays straight
        wid = np.array([np.ptp(co[zi == k, 0]) if (zi == k).sum() > 2 else 0 for k in range(K)])
        kg = int(np.argmax(wid[:int(K * .4)]))
        zg = z0 + (kg + 1) * L / K
        og = np.interp((zg - z0) / L * K - .5, np.arange(K), mid)
        sw = np.where(co[:, 2] > zg, np.interp(zc, np.arange(K), mid) - og, 0.0)
        tipoff = sw[co[:, 2].argmax()]
        co[:, 0] += (-1 if tipoff > 0 else 1) * 1.8 * sw
    new.data.vertices.foreach_set('co', co.ravel())
    new.data.update()
    Q = world_verts(new)
    print('FIT straightened: y %.3f..%.3f (bend removed %.3f)' % (Q[:, 1].min(), Q[:, 1].max(), np.ptp(mid)))
if 'onebow' in force or 'onebowneg' in force:
    # Multi-View mirrors a sabre's knuckle bow onto both sides: keep only the one on the edge side (+X, or -X with
    # 'onebowneg'), removing everything below the guard that stands out past the grip on the other side
    import bmesh
    co = np.array([v.co[:] for v in new.data.vertices])
    K = 48
    zi = np.clip(((co[:, 2] - z0) / L * K).astype(int), 0, K - 1)
    wid = np.array([np.ptp(co[zi == k, 0]) if (zi == k).sum() > 2 else 0 for k in range(K)])
    kg = int(np.argmax(wid[:int(K * .4)]))
    zg = z0 + kg * L / K
    grip = co[(co[:, 2] > z0 + L * .03) & (co[:, 2] < zg - L * .03)]
    gx = np.median(grip[:, 0])
    side = 1 if 'onebow' in force else -1
    gr = np.percentile(np.abs(grip[:, 1] - np.median(grip[:, 1])), 90) * 1.6
    bm = bmesh.new()
    bm.from_mesh(new.data)
    cut = [v for v in bm.verts if v.co.z < zg - L * .005 and side * (gx - v.co.x) > gr]
    bmesh.ops.delete(bm, geom=cut, context='VERTS')
    bmesh.ops.holes_fill(bm, edges=bm.edges, sides=200)   # close the cut (the model is welded)
    bm.to_mesh(new.data)
    bm.free()
    new.data.update()
    lowv = co[co[:, 2] < zg]
    print('FIT onebow: removed %d vertices below z %.3f; gx %.3f gr %.3f; below guard x %.3f..%.3f y %.3f..%.3f' % (len(cut), zg, gx, gr, lowv[:, 0].min(), lowv[:, 0].max(), lowv[:, 1].min(), lowv[:, 1].max()))
if 'thinboard' in force:
    # image-to-3D makes a shield board about three times too thick and flat: bring the face back toward the back
    # surface (which keeps the grip and strap where they are) to a believable board, and give it a gentle curve
    co = np.array([v.co[:] for v in new.data.vertices])
    mid = (np.abs(co[:, 0]) < np.ptp(co[:, 0]) * .3) & (np.abs(co[:, 2] - np.median(co[:, 2])) > np.ptp(co[:, 2]) * .2)
    front = np.percentile(co[mid, 1], 3)
    ys = np.sort(co[mid, 1])
    g = int(np.argmax(np.diff(ys)))           # the board is solid: no vertices between its face and its back
    front, back = np.percentile(ys[:g + 1], 50), ys[g + 1]
    keep = .5 if 'thin' not in [f.split('=')[0] for f in force] else float([f for f in force if f.startswith('thin=')][0][5:])
    board = co[:, 1] < back
    co[board, 1] = back - (back - co[board, 1]) * keep
    hw = np.abs(co[:, 0]).max()
    co[:, 1] += .03 * (co[:, 0] / hw) ** 2          # edges sweep back toward the bearer, 3 cm at the rim
    new.data.vertices.foreach_set('co', co.ravel())
    new.data.update()
    print('FIT thinboard: face %.3f back %.3f -> board %.3f m thick, curved 0.03' % (front, back, (back - front) * keep))
if 'flatall' in force:
    # a pole that came out as a loop or double shell through Y: press each slice onto its own centre, down to the
    # pole's thickness seen from the side (X)
    co = np.array([v.co[:] for v in new.data.vertices])
    K = 48
    zi = np.clip(((co[:, 2] - z0) / L * K).astype(int), 0, K - 1)
    wx = np.array([np.ptp(co[zi == k, 0]) if (zi == k).sum() > 3 else 0 for k in range(K)])
    for k in range(K):
        sel = zi == k
        if sel.sum() < 4:
            continue
        mid = np.median(co[sel, 1])
        span = np.ptp(co[sel, 1])
        if span > wx[k] * 1.2:
            co[sel, 1] = mid + (co[sel, 1] - mid) * (wx[k] / span)
    mids = np.array([np.median(co[zi == k, 1]) if (zi == k).sum() > 3 else 0 for k in range(K)])
    co[:, 1] -= mids[zi] - np.median(mids)
    new.data.vertices.foreach_set('co', co.ravel())
    new.data.update()
    print('FIT pole pressed to its side-view thickness')
elif 'flat' in force:
    # a thin blade that came out puffed through its thickness (a glaive head like a sail): press the head flat in Y
    co = np.array([v.co[:] for v in new.data.vertices])
    K = 48
    zi = np.clip(((co[:, 2] - z0) / L * K).astype(int), 0, K - 1)
    wx = np.array([np.ptp(co[zi == k, 0]) if (zi == k).sum() > 3 else 0 for k in range(K)])
    thin = np.median(wx[wx > 0])
    head = [k for k in range(K // 2, K) if wx[k] > 2.5 * thin]
    if head:
        zh = z0 + min(head) * L / K
        sel = co[:, 2] > zh - L / K
        mid = np.median(co[sel, 1])
        co[sel, 1] = mid + (co[sel, 1] - mid) * .06
        new.data.vertices.foreach_set('co', co.ravel())
        new.data.update()
        print('FIT head pressed flat above z %.3f' % zh)
if 'shaft' in force:
    # A haft or staff comes out leaning or bowed sideways too: fit a gentle curve through the thin slices (the haft,
    # not the head) and take it out of every vertex, so the head stays where the haft carries it.
    co = np.array([v.co[:] for v in new.data.vertices])
    K = 48
    zi = np.clip(((co[:, 2] - z0) / L * K).astype(int), 0, K - 1)
    zs = z0 + (np.arange(K) + .5) * L / K
    has = np.array([(zi == k).sum() > 3 for k in range(K)])
    for axis in (0, 1):
        wid = np.array([np.ptp(co[zi == k, axis]) if has[k] else np.nan for k in range(K)])
        med = np.array([np.median(co[zi == k, axis]) if has[k] else np.nan for k in range(K)])
        thin = has & (wid <= 1.6 * np.nanmedian(wid))
        if thin.sum() < 6:
            continue
        p = np.polyfit(zs[thin], med[thin], 2)
        co[:, axis] -= np.polyval(p, co[:, 2]) - np.polyval(p, 0)
        print('FIT shaft straightened in %s: lean removed %.3f' % ('xy'[axis], np.ptp(np.polyval(p, zs))))
    new.data.vertices.foreach_set('co', co.ravel())
    new.data.update()
if 'plate' in force:
    # a shield that came out buckled or zig-zagged through its thickness (Y): take the middle surface over a grid of
    # its face (X, Z), smooth it, and lay every vertex back onto a flat plate of the same thickness
    co = np.array([v.co[:] for v in new.data.vertices])
    G = 12
    xs = np.clip(((co[:, 0] - co[:, 0].min()) / max(np.ptp(co[:, 0]), 1e-6) * G).astype(int), 0, G - 1)
    zs2 = np.clip(((co[:, 2] - co[:, 2].min()) / max(np.ptp(co[:, 2]), 1e-6) * G).astype(int), 0, G - 1)
    mid = np.full((G, G), np.nan)
    for i in range(G):
        for j in range(G):
            s = (xs == i) & (zs2 == j)
            if s.sum() > 3:
                mid[i, j] = np.median(co[s, 1])
    mid = np.where(np.isnan(mid), np.nanmedian(mid), mid)
    # smooth the grid, then read it bilinearly so neighbouring vertices move together (no tearing at cell borders)
    p = np.pad(mid, 1, mode='edge')
    mid = sum(p[i:i + G, j:j + G] for i in range(3) for j in range(3)) / 9
    fx = np.clip((co[:, 0] - co[:, 0].min()) / max(np.ptp(co[:, 0]), 1e-6) * G - .5, 0, G - 1.001)
    fz = np.clip((co[:, 2] - co[:, 2].min()) / max(np.ptp(co[:, 2]), 1e-6) * G - .5, 0, G - 1.001)
    i0, j0 = fx.astype(int), fz.astype(int)
    tx, tz = fx - i0, fz - j0
    i1, j1 = np.minimum(i0 + 1, G - 1), np.minimum(j0 + 1, G - 1)
    surf = (mid[i0, j0] * (1 - tx) * (1 - tz) + mid[i1, j0] * tx * (1 - tz) + mid[i0, j1] * (1 - tx) * tz + mid[i1, j1] * tx * tz)
    co[:, 1] -= surf - np.median(mid)
    new.data.vertices.foreach_set('co', co.ravel())
    new.data.update()
    print('FIT plate: buckle removed %.3f' % np.ptp(mid))
if 'trimpole' in force:
    # a strap or thong hanging off a plain pole: along the middle of the length, cut away anything that stands out
    # from the pole by more than three times its own radius
    co = np.array([v.co[:] for v in new.data.vertices])
    K = 48
    zi = np.clip(((co[:, 2] - z0) / L * K).astype(int), 0, K - 1)
    cx = np.array([np.median(co[zi == k, 0]) if (zi == k).any() else 0 for k in range(K)])
    cy = np.array([np.median(co[zi == k, 1]) if (zi == k).any() else 0 for k in range(K)])
    r = np.hypot(co[:, 0] - cx[zi], co[:, 1] - cy[zi])
    rad = np.median(r)
    cut_ = (zi > K * .1) & (zi < K * .9) & (r > 1.7 * rad)
    bm = bmesh.new()
    bm.from_mesh(new.data)
    bm.verts.ensure_lookup_table()
    bmesh.ops.delete(bm, geom=[bm.verts[i] for i in np.where(cut_)[0]], context='VERTS')
    bmesh.ops.holes_fill(bm, edges=bm.edges, sides=200)   # close the cut (the model is welded)
    bm.to_mesh(new.data)
    bm.free()
    new.data.update()
    print('FIT trimpole: %d vertices cut off the pole' % cut_.sum())
if 'boxfit' in force:
    # a held thing whose length axis is its short side (a crossbow held by its pistol grip): the length match leaves
    # the stock and bow off size, so stretch each axis to the old model's box
    co = np.array([v.co[:] for v in new.data.vertices])
    lo, hi = co.min(0), co.max(0)
    olo, ohi = P.min(0), P.max(0)
    co = olo + (co - lo) * (ohi - olo) / np.maximum(hi - lo, 1e-6)
    new.data.vertices.foreach_set('co', co.ravel())
    new.data.update()
    print('FIT boxfit: stretched to the old box', np.round(ohi - olo, 3))
# Round shields. The silhouette match cannot tell a disc's face from its back, and three came out with the boss toward
# the bearer. 'rimcrop' cuts what sticks out past the old shield's rim (a grip rod that ran on past the edge);
# 'turnface' turns the shield half round about its upright middle line through the board, so the face looks out
# (-Y) and the hand keeps its distance from the board; 'quarter' turns it a quarter about its face normal (a grip bar
# that ran across now runs upright, like the other shields' handles).
SC = ((P[:, 0].min() + P[:, 0].max()) / 2, (P[:, 2].min() + P[:, 2].max()) / 2)
if 'rimcrop' in force:
    co = np.array([v.co[:] for v in new.data.vertices])
    R = max(np.ptp(P[:, 0]), np.ptp(P[:, 2])) / 2
    out_ = np.hypot(co[:, 0] - SC[0], co[:, 2] - SC[1]) > R * 1.04
    bm = bmesh.new()
    bm.from_mesh(new.data)
    bm.verts.ensure_lookup_table()
    bmesh.ops.delete(bm, geom=[bm.verts[i] for i in np.where(out_)[0]], context='VERTS')
    bmesh.ops.holes_fill(bm, edges=bm.edges, sides=200)
    bm.to_mesh(new.data)
    bm.free()
    new.data.update()
    print('FIT rimcrop: %d points past radius %.3f cut' % (out_.sum(), R * 1.04))
def backcrop():
    # backcrop=<y>[:<z>]: cut what lies behind y (toward the bearer), only below z when given
    mb = re.search(r'backcrop=(-?[\d.]+)(?::(-?[\d.]+))?', force)
    if not mb:
        return
    # a strap flap curling off a buckler's back toward the bearer: cut everything behind this y, close the cut
    co = np.array([v.co[:] for v in new.data.vertices])
    out_ = co[:, 1] > float(mb.group(1))
    if mb.group(2):
        out_ &= co[:, 2] < float(mb.group(2))
    bm = bmesh.new()
    bm.from_mesh(new.data)
    bm.verts.ensure_lookup_table()
    bmesh.ops.delete(bm, geom=[bm.verts[i] for i in np.where(out_)[0]], context='VERTS')
    bmesh.ops.holes_fill(bm, edges=bm.edges, sides=200)
    bm.to_mesh(new.data)
    bm.free()
    new.data.update()
    print('FIT backcrop: %d points behind y %s cut' % (out_.sum(), mb.group(1)))
if 'turnface' in force:
    co = np.array([v.co[:] for v in new.data.vertices])
    yc = float(np.median(co[:, 1]))
    co[:, 0] = 2 * SC[0] - co[:, 0]
    co[:, 1] = 2 * yc - co[:, 1]
    new.data.vertices.foreach_set('co', co.ravel())
    new.data.update()
    print('FIT turnface: turned about x %.3f y %.3f' % (SC[0], yc))
if 'quarter' in force:
    co = np.array([v.co[:] for v in new.data.vertices])
    x, z = co[:, 0] - SC[0], co[:, 2] - SC[1]
    co[:, 0], co[:, 2] = SC[0] + z, SC[1] - x
    new.data.vertices.foreach_set('co', co.ravel())
    new.data.update()
    print('FIT quarter turn about its face normal')
backcrop()   # measured in the final frame, after the turns
ms_ = re.search(r'shifty=(-?[\d.]+)', force)
if ms_:
    # move the whole thing toward (+) or away from (-) the hand, so its own grip bar lands in the closed hand
    co = np.array([v.co[:] for v in new.data.vertices])
    co[:, 1] += float(ms_.group(1))
    new.data.vertices.foreach_set('co', co.ravel())
    new.data.update()
    print('FIT shifty %s' % ms_.group(1))
TOUCH = 'touch' in force
if TOUCH and 'nogeo' not in force:
    # Blender touch-up: image-to-3D leaves blades and axe heads soft and puffy. On every flat slice along the length
    # (much wider in X than thick in Y: a blade, an axe or glaive head), press the cheeks flat and taper the thickness
    # toward the edge so it ends crisp. Round slices (haft, grip, pommel) are left alone.
    co = np.array([v.co[:] for v in new.data.vertices])
    K = 96
    zi = np.clip(((co[:, 2] - z0) / L * K).astype(int), 0, K - 1)
    has = np.array([(zi == k).sum() > 8 for k in range(K)])
    wx = np.array([np.ptp(co[zi == k, 0]) if has[k] else 0 for k in range(K)])
    wy = np.array([np.ptp(co[zi == k, 1]) if has[k] else 0 for k in range(K)])
    core = np.median(np.minimum(wx, wy)[has]) / 2
    one = 'edge1' in force   # single-edged: keep the spine (-X) thick
    flat = [k for k in range(K) if has[k] and wx[k] >= 2.2 * wy[k] and wx[k] >= 4 * core]
    # a crossguard is a short run of slices much wider than the blade: it keeps its thickness
    wide = 1.8 * np.median(wx[flat]) if len(flat) >= 10 else 1e9
    done = 0
    for k in flat:
        if wx[k] > wide:
            continue
        sel = np.where(zi == k)[0]
        x, y = co[sel, 0], co[sel, 1]
        yc = np.median(y)
        xp, xn = max(x.max() - core, 1e-4), max(-x.min() - core, 1e-4)
        t = np.clip(np.where(x > 0, (x - core) / xp, (-x - core) / xn), 0, 1)
        if one:
            t = np.where(x > 0, t, 0)
        s = .55 * (1 - .85 * t ** 1.4)   # cheeks pressed to 55%, the edge to under a tenth
        s = np.where(np.abs(x) <= core, np.maximum(s, .55), s)
        co[sel, 1] = yc + (y - yc) * s
        done += 1
    new.data.vertices.foreach_set('co', co.ravel())
    new.data.update()
    print('FIT touch-up: %d flat slices sharpened (core radius %.3f)' % (done, core))

# ---- textures: glTF metallicRoughness (G rough, B metal) -> URP mask (R metal, G occlusion, A smoothness)
mat = new.data.materials[0] if new.data.materials else None
imgs = {}
if mat and mat.use_nodes:
    bsdf = next((n for n in mat.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'), None)

    def src(sock):
        if not sock.is_linked:
            return None
        n = sock.links[0].from_node
        while n.type != 'TEX_IMAGE' and n.inputs and any(i.is_linked for i in n.inputs):
            n = next(i for i in n.inputs if i.is_linked).links[0].from_node
        return n.image if n.type == 'TEX_IMAGE' else None
    if bsdf:
        imgs['base'] = src(bsdf.inputs['Base Color'])
        imgs['mr'] = src(bsdf.inputs['Metallic']) or src(bsdf.inputs['Roughness'])
        imgs['normal'] = src(bsdf.inputs['Normal'])
    occ = next((n for n in mat.node_tree.nodes if n.type == 'GROUP' and 'glTF' in (n.node_tree.name if n.node_tree else '')), None)
    if occ and occ.inputs and occ.inputs[0].is_linked:
        imgs['occ'] = src(occ.inputs[0])
print('FIT textures', {k: (v.name if v else None) for k, v in imgs.items()})


def pixels(img):
    if img is None:
        return None
    img = img.copy()
    img.scale(TEX, TEX)
    return np.array(img.pixels[:], dtype=np.float32).reshape(TEX, TEX, 4)


def save(arr, fn, colour):
    im = b.data.images.new(fn, TEX, TEX, alpha=True)
    im.colorspace_settings.name = 'sRGB' if colour else 'Non-Color'
    im.pixels[:] = arr.ravel()
    im.filepath_raw = os.path.join(out, fn + '.png')
    im.file_format = 'PNG'
    im.save()


base_px = pixels(imgs.get('base'))
if base_px is not None:
    save(base_px, name + '_Base', True)
mr = pixels(imgs.get('mr'))
oc = pixels(imgs.get('occ'))
mask = np.zeros((TEX, TEX, 4), np.float32)
mask[..., 0] = mr[..., 2] if mr is not None else 0
mask[..., 1] = oc[..., 0] if oc is not None else 1
mask[..., 3] = 1 - (mr[..., 1] if mr is not None else .6)
if 'matte' in force:
    # Optional (off by default: the person wants the generated textures kept as they are): the generated metal/roughness map is speckled, which glitters on wood and leather. Median-filter it,
    # snap metal toward metal-or-not, and keep non-metal parts matte.
    def median5(c):
        p = np.pad(c, 2, mode='edge')
        return np.median(np.stack([p[i:i + TEX, j:j + TEX] for i in range(5) for j in range(5)]), axis=0)
    met = median5(mask[..., 0])
    met = np.clip((met - .35) / .3, 0, 1)
    sm = median5(mask[..., 3])
    mask[..., 0] = met
    mask[..., 3] = np.minimum(sm, .3 + .4 * met)
    print('FIT touch-up: mask cleaned')
save(mask, name + '_Mask', False)
nm = pixels(imgs.get('normal'))
if nm is not None:
    save(nm, name + '_Normal', False)

# ---- budget and distance LOD
faces0 = len(new.data.polygons)


def cut(o, target):
    b.ops.object.select_all(action='DESELECT')
    o.select_set(True)
    b.context.view_layer.objects.active = o
    b.ops.object.mode_set(mode='EDIT')
    b.ops.mesh.select_all(action='SELECT')
    b.ops.mesh.quads_convert_to_tris()
    b.ops.object.mode_set(mode='OBJECT')
    n = len(o.data.polygons)
    if n > target:
        d = o.modifiers.new('cut', 'DECIMATE')
        d.ratio = target / n
        d.use_collapse_triangulate = True
        b.ops.object.modifier_apply(modifier='cut')
    return len(o.data.polygons)


new.name = name
new.data.name = name
lod = new.copy()
lod.data = new.data.copy()
lod.name = name + '_LOD1'
lod.data.name = name + '_LOD1'
sc.collection.objects.link(lod)
t0 = cut(new, tris)
t1 = cut(lod, lodtris)


def back_grip(o):
    # 'backgrip': a shield whose back is bare gets the tower shield's handle: an upright iron bar through the hand
    # point (origin), 1.6 cm in front of it (toward the board, -Y), 15 cm tall, held off the board by two posts.
    # Its UVs sit in a small smooth patch of the shield's own iron, so no texture changes.
    from mathutils.bvhtree import BVHTree
    tree = BVHTree.FromPolygons([v.co[:] for v in o.data.vertices], [p.vertices[:] for p in o.data.polygons])
    r, rp, hz, seg = .011, .008, .075, 12
    ends = []
    for z in (-hz, hz):
        h = tree.ray_cast(V((0, 1, z)), V((0, -1, 0)))
        yb = h[0].y if h[0] is not None else -.04
        ends.append((z, yb, max(-.016, yb + r + .012)))
    # a quiet iron texel: metal, grey, darkish, least varied around it
    met, lum = mask[..., 0], base_px[..., :3].mean(-1)
    sat = base_px[..., :3].max(-1) - base_px[..., :3].min(-1)
    ok = (met > .5) & (sat < .08) & (lum > .1) & (lum < .3)
    if not ok.any():
        ok = (sat < .1) & (lum < .35)
    k = 4
    p = np.pad(lum, k, mode='edge')
    var = np.var(np.stack([p[i:i + TEX, j:j + TEX] for i in range(0, 2 * k + 1, 2) for j in range(0, 2 * k + 1, 2)]), axis=0)
    var[~ok] = 9
    var[:8, :], var[-8:, :], var[:, :8], var[:, -8:] = 9, 9, 9, 9
    py_, px_ = np.unravel_index(np.argmin(var), var.shape)
    u0, v0, du = (px_ + .5) / TEX, (py_ + .5) / TEX, 3.0 / TEX
    bm = bmesh.new()
    uvl = bm.loops.layers.uv.new(o.data.uv_layers.active.name)

    def tube(a, c, rad):
        # a closed cylinder from a to c
        a, c = V(a), V(c)
        ax = (c - a).normalized()
        e1 = ax.orthogonal().normalized()
        e2 = ax.cross(e1)
        rings = []
        for q in (a, c):
            rings.append([bm.verts.new(q + (e1 * math.cos(2 * math.pi * i / seg) + e2 * math.sin(2 * math.pi * i / seg)) * rad) for i in range(seg)])
        fs = [bm.faces.new((rings[0][i], rings[0][(i + 1) % seg], rings[1][(i + 1) % seg], rings[1][i])) for i in range(seg)]
        fs.append(bm.faces.new(rings[0][::-1]))
        fs.append(bm.faces.new(rings[1]))
        for f in fs:
            for lp in f.loops:
                # spread over a 3-texel square of the iron patch (no degenerate UVs for the tangents)
                i = rings[0].index(lp.vert) if lp.vert in rings[0] else rings[1].index(lp.vert)
                lp[uvl].uv = (u0 + du * (i / seg - .5), v0 + du * ((lp.vert in rings[1]) - .5))
    (za, yba, ya), (zc, ybc, yc) = ends
    tube((0, ya, za - rp), (0, yc, zc + rp), r)
    for z, yb, y in ends:
        tube((0, yb - .004, z), (0, y, z), rp)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = b.data.meshes.new('grip')
    bm.to_mesh(me)
    bm.free()
    g = b.data.objects.new('grip', me)
    sc.collection.objects.link(g)
    me.materials.append(o.data.materials[0] if o.data.materials else None)
    b.ops.object.select_all(action='DESELECT')
    g.select_set(True)
    o.select_set(True)
    b.context.view_layer.objects.active = o
    b.ops.object.join()
    print('FIT back grip on %s: board back y %.3f/%.3f, bar y %.3f/%.3f, iron texel %d,%d' % (o.name, yba, ybc, ya, yc, px_, py_))


if 'backgrip' in force:
    for o in (new, lod):
        back_grip(o)
    t0, t1 = len(new.data.polygons), len(lod.data.polygons)
for o in (new, lod):
    for p in o.data.polygons:
        p.use_smooth = True
    if TOUCH:
        # crisp edges where the surface folds (blade edges, bevels), smooth elsewhere
        b.ops.object.select_all(action='DESELECT')
        o.select_set(True)
        b.context.view_layer.objects.active = o
        b.ops.object.shade_smooth_by_angle(angle=math.radians(40))
print('FIT tris %d -> LOD0 %d, LOD1 %d' % (faces0, t0, t1))

# ---- review renders: side (edge toward +X), back (the guessed side), edge-on, flat and top views
lod.hide_render = True
w = b.data.worlds.new('w')
sc.world = w
w.color = (.18, .18, .19)
sc.render.engine = 'BLENDER_WORKBENCH'
sc.display.shading.light = 'STUDIO'
sc.display.shading.color_type = 'TEXTURE'
sc.render.resolution_x, sc.render.resolution_y = 480, 1080
cam = b.data.objects.new('cam', b.data.cameras.new('cam'))
sc.collection.objects.link(cam)
cam.data.type = 'ORTHO'
cam.data.ortho_scale = L * 1.1
sc.camera = cam
mid = (z0 + z1) / 2
shots = []
views = [('side', (0, -1, 0)), ('back', (0, 1, 0)), ('edge', (1, 0, 0)), ('spine', (-1, 0, 0))]
for tag, d in views:
    d = V(d)
    cam.location = V((0, 0, mid)) + d * 3
    cam.rotation_euler = (-d).to_track_quat('-Z', 'Y').to_euler()
    fn = os.path.join(out, '_%s_%s.png' % (name, tag))
    sc.render.filepath = fn
    b.ops.render.render(write_still=True)
    shots.append(fn)
# one strip
strip = []
for fn in shots:
    im = b.data.images.load(fn)
    strip.append(np.array(im.pixels[:], dtype=np.float32).reshape(1080, 480, 4))
    b.data.images.remove(im)
    os.remove(fn)
sheet = np.concatenate(strip, axis=1)
im = b.data.images.new(name + '_views', sheet.shape[1], sheet.shape[0], alpha=True)
im.pixels[:] = sheet.ravel()
im.filepath_raw = os.path.join(out, name + '_views.png')
im.file_format = 'PNG'
im.save()
lod.hide_render = False

# ---- export like the old sheets (axis baked so Unity's +Y is the weapon's length)
for o in sc.objects:
    o.select_set(o in (new, lod))
new.data.materials.clear()
lod.data.materials.clear()
m = b.data.materials.new(name)
new.data.materials.append(m)
lod.data.materials.append(m)
b.ops.export_scene.fbx(filepath=os.path.join(out, name + '.fbx'), use_selection=True, object_types={'MESH'},
                       bake_space_transform=True, add_leaf_bones=False, bake_anim=False,
                       apply_scale_options='FBX_SCALE_ALL', mesh_smooth_type='FACE', path_mode='STRIP')
print('FIT wrote', os.path.join(out, name + '.fbx'))





