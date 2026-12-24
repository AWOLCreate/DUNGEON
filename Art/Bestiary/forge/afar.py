# The first copy for a distance (LOD1), about half of the near one, on the near one's own sheet.
#   python3 forge/afar.py sentinel cursed ...     how many triangles, what was left out, what stands off its seat; picture /tmp/<kind>_afar.jpg
# Every closed body in the mesh (a bolt, a stone, a crystal) is thinned by itself, as far as it goes and still keeps its skin and its size. A body made
# of flat faces is all seams in the layout, and a seam may not be moved: where that stops the thinning, a small hard part is built plainer
# without regard to seams, and each of its new faces is given a spot of the sheet that shows what the old one had there. What is too small to be
# seen from there is left out; crystals never lose anything of their foot. Last, whatever stood on something stands on it still.
import os, sys
from forge import *
from scipy.sparse import coo_matrix
from scipy.sparse.csgraph import connected_components
WHOLE = ('eye', 'light', 'orb', 'crystal', 'shard', 'splinter', 'bed', 'crust', 'scale', 'heart', 'pupil', 'lid')          # keep every point: eyes, and crystals with the crust they stand in
SEEN = ('tooth', 'claw', 'nail', 'horn', 'finger', 'thumb', 'toe')          # may be thinned but not left out
def islands(f, n): e = np.concatenate([f[:, :2], f[:, 1:]]); return connected_components(coo_matrix((np.ones(len(e), np.int8), (e[:, 0], e[:, 1])), shape=(n, n)), directed=False)
def surface(v, f): return np.linalg.norm(np.cross(v[f[:, 1]] - v[f[:, 0]], v[f[:, 2]] - v[f[:, 0]]), axis=1) / 2
def thinned(v, g, w, want, turn=.35):
    # Faces nobody could see were left out long ago (forge.hollow), so most bodies are open somewhere. Along an open edge a fin stands on the skin while it is
    # thinned, so that the edge holds its line; it is taken off again afterwards.
    g, w = np.asarray(g, np.int32), np.asarray(w, np.int32); e = np.concatenate([g[:, [0, 1]], g[:, [1, 2]], g[:, [2, 0]]]); ew = np.concatenate([w[:, [0, 1]], w[:, [1, 2]], w[:, [2, 0]]]); fc = np.tile(np.arange(len(g)), 3); key = e[:, 0].astype(np.int64) * len(v) + e[:, 1]; back = e[:, 1].astype(np.int64) * len(v) + e[:, 0]; rim = np.flatnonzero(~np.isin(key, back)); nv, nw = len(v), int(w.max()) + 1; keep = np.zeros(nv + len(rim), np.uint8)
    if len(rim): a, b = v[e[rim, 0]], v[e[rim, 1]]; q = v[g[fc[rim]]]; n = np.cross(q[:, 1] - q[:, 0], q[:, 2] - q[:, 0]); n /= np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-12); l = np.linalg.norm(b - a, axis=1, keepdims=True); v = np.concatenate([v, (a + b) / 2 + n * l]); c = np.arange(len(rim)); keep[nv:] = 1; g = np.concatenate([g, np.stack([e[rim, 1], e[rim, 0], nv + c], 1)]); w = np.concatenate([w, np.stack([ew[rim, 1], ew[rim, 0], nw + c], 1)])
    v = np.ascontiguousarray(v, np.float32); g = np.ascontiguousarray(g, np.int32).copy(); w = np.ascontiguousarray(w, np.int32).copy(); base = len(g) - len(rim); goal = max(8, want)
    for _ in range(4):          # fins count too, and go with the edge they stand on
        m = C.thin(ptr(v), ctypes.c_long(len(v)), ptr(g), ptr(w), ctypes.c_long(len(g)), ptr(keep), ptr(np.ones(len(v), np.float32)), ctypes.c_long(goal + int((g >= nv).sum())), ctypes.c_float(turn)); same = m == len(g); g, w = np.ascontiguousarray(g[:m]), np.ascontiguousarray(w[:m])
        if same or not len(rim) or (g < nv).all(1).sum() <= goal: break
    ok = (g < nv).all(1) & (g[:, 0] != g[:, 1]) & (g[:, 1] != g[:, 2]) & (g[:, 0] != g[:, 2]); return g[ok], w[ok]
def spots(b, V, g, faces, chart, res=2048):
    # A place on the sheet for each new face g (points of V), of a body whose old faces are `faces`: laid over the old face nearest to it at the old one's
    # scale, and drawn together until it lies within that patch of the layout.
    P, T = b.v[b.f[faces]], b.t[b.f[faces]]; nf = np.cross(P[:, 1] - P[:, 0], P[:, 2] - P[:, 0]); nf /= np.maximum(np.linalg.norm(nf, axis=1, keepdims=True), 1e-12); Q = V[g]; c = Q.mean(1); n = np.cross(Q[:, 1] - Q[:, 0], Q[:, 2] - Q[:, 0]); n /= np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-12); mid = P.mean(1); size = np.linalg.norm(np.ptp(P.reshape(-1, 3), axis=0)) + 1e-9
    j = (np.linalg.norm(c[:, None] - mid[None], axis=2) / size + 1.2 * (1 - n @ nf.T)).argmin(1); p, t = P[j], T[j]; e1, e2 = p[:, 1] - p[:, 0], p[:, 2] - p[:, 0]; a, d, o = (e1 * e1).sum(1), (e2 * e2).sum(1), (e1 * e2).sum(1); q = Q - c[:, None]; x, y = np.einsum('nki,ni->nk', q, e1), np.einsum('nki,ni->nk', q, e2); z = np.maximum(a * d - o * o, 1e-18)[:, None]; u, w = (x * d[:, None] - y * o[:, None]) / z, (y * a[:, None] - x * o[:, None]) / z
    off = u[..., None] * (t[:, 1] - t[:, 0])[:, None] + w[..., None] * (t[:, 2] - t[:, 0])[:, None]; at = t.mean(1); own = chart['of'][b.f[faces[j], 0]]; k = np.ones(len(g)); done = np.zeros(len(g), bool); px = lambda s: chart['map'][np.clip(((1 - s[..., 1]) * res).astype(int), 0, res - 1), np.clip((s[..., 0] * res).astype(int), 0, res - 1)]; test = np.array([(1, 0, 0), (0, 1, 0), (0, 0, 1), (.5, .5, 0), (0, .5, .5), (.5, 0, .5)])
    for s in (1, .8, .6, .45, .3, .2, .12, .05, .01):
        i = ~done; ok = (px(at[i, None] + np.einsum('ka,nax->nkx', test, off[i]) * s) == own[i, None]).all(1); k[np.flatnonzero(i)] = s; done[np.flatnonzero(i)[ok]] = True
    return at[:, None] + off * k[:, None, None], n
def middle(b, share=.5, small=.0125, hold=.93, say=False):
    f = b.f; _, first, same = np.unique(np.round(b.v * 1e5).astype(np.int64), axis=0, return_index=True, return_inverse=True); same = same.ravel(); V = b.v[first].astype(np.float32); G = same[f]; n, own = islands(G, len(V)); fo = own[G[:, 0]]; cnt = np.bincount(fo, minlength=n); lo = np.full((n, 3), 9e9, np.float32); hi = -lo; np.minimum.at(lo, own, V); np.maximum.at(hi, own, V); size = np.linalg.norm(hi - lo, axis=1); tall = float(np.ptp(b.v, axis=0).max()); area = np.bincount(fo, surface(V, G), n); piece = np.zeros(n, int); piece[fo] = b.own; o = np.argsort(fo, kind='stable'); cut = np.cumsum(cnt); rigid = np.asarray(b.w).max(1) > .999; res = 2048; _, _, idn = raster(np.stack([b.t[:, 0] * res, (1 - b.t[:, 1]) * res], 1).astype(np.float32), None, f, np.zeros((len(b.v), 1), np.float32), res, res, depth=False); patch = islands(f, len(b.v))[1]; chart = dict(of=patch, map=np.where(idn >= 0, patch[f[np.maximum(idn, 0), 0]], -1)); parts = {}; gone = 0
    for i in range(n):
        k = o[cut[i] - cnt[i]:cut[i]]; name = b.pieces[piece[i]].name
        if not len(k): continue
        if size[i] < tall * small and not name.startswith(WHOLE + SEEN): gone += 1; continue
        if len(k) <= 12 or name.startswith(WHOLE): parts[i] = [(len(k), f[k], None)]; continue
        u, g = np.unique(G[k], return_inverse=True); g = g.reshape(-1, 3).astype(np.int32); v = np.ascontiguousarray(V[u]); L = []
        def still(gg, hold=hold): q = v[np.unique(gg)] if len(gg) else v[:1] * 0; return len(gg) and surface(v, gg).sum() >= area[i] * hold and max(np.abs(q.min(0) - lo[i]).max(), np.abs(q.max(0) - hi[i]).max()) < max(.004, .04 * size[i])
        for s in (.36, .44, .54, .66, .8):
            gg, ww = thinned(v, g, f[k], int(len(k) * s))
            if still(gg): L.append((len(gg), ww, None))
        # A small hard part whose seams hold it: built plainer.
        if size[i] < .16 * tall and rigid[f[k]].all() and (not L or L[0][0] > .5 * len(k)):
            for s, h in ((.3, .85), (.4, .85), (.5, .88)):
                gg, _ = thinned(v, g, g, int(len(k) * s), .2)
                if still(gg, h) and (not L or len(gg) < .85 * L[0][0]): L.insert(0, (len(gg), None, (u[gg], k))); break
        L.append((len(k), f[k], None)); parts[i] = L
    # Each takes the least that is still itself; what is left over goes to the largest surfaces first.
    pick = {i: 0 for i in parts}; total = sum(p[0][0] for p in parts.values()); want = int(len(f) * share)
    for i in sorted(parts, key=lambda i: -area[i] / parts[i][0][0]):
        while pick[i] + 1 < len(parts[i]) and total + parts[i][pick[i] + 1][0] - parts[i][pick[i]][0] <= want: total += parts[i][pick[i] + 1][0] - parts[i][pick[i]][0]; pick[i] += 1
    keep = [(i, parts[i][pick[i]]) for i in sorted(parts)]; plain = [x for x in keep if x[1][1] is None]; w = np.concatenate([x[1][1] for x in keep if x[1][1] is not None]); who = np.concatenate([np.full(x[1][0], x[0]) for x in keep if x[1][1] is not None]); u = np.unique(w); r = np.full(len(b.v), -1); r[u] = np.arange(len(u)); vs, ns, ts, ws, fs, of = [b.v[u]], [b.n[u]], [b.t[u]], [b.w[u]], [r[w].astype(np.int32)], [who]; at = len(u)
    tree = None
    for i, (m, _, (g, k)) in plain:
        t, fn = spots(b, V, g, k, chart, res); old = np.unique(f[k]); q = np.where(same[old][None] == g.reshape(-1)[:, None], (b.n[old] @ np.repeat(fn, 3, 0).T).T, -9).argmax(1); j = old[q]; vs.append(b.v[j]); ns.append(b.n[j]); ts.append(t.reshape(-1, 2).astype(np.float32)); ws.append(b.w[j]); fs.append(np.arange(m * 3, dtype=np.int32).reshape(-1, 3) + at); of.append(np.full(m, i)); at += m * 3
    M = dict(v=np.concatenate(vs), n=np.concatenate(ns), uv=np.concatenate(ts), w=np.concatenate(ws), f=np.concatenate(fs)); of = np.concatenate(of); moved = seat(M, of, V, G, fo, size)
    if say: print(f'{b.name}: {len(f)} -> {len(M["f"])} ({len(M["f"]) / len(f):.0%}); of {n} bodies {gone} left out, {len(plain)} built plainer, {moved} set back on their seat', flush=True)
    M['of'] = of; M['names'] = [b.pieces[p].name for p in piece]; return M
def dots(v, f, cell=.008):
    a = surface(v, f); r = np.random.default_rng(3); k = np.repeat(np.arange(len(f)), np.minimum(r.poisson(a / cell ** 2) + 1, 400)); q = r.random((len(k), 2)); q = np.where(q.sum(1, keepdims=True) > 1, 1 - q, q); return np.concatenate([v[f[k, 0]] + (v[f[k, 1]] - v[f[k, 0]]) * q[:, :1] + (v[f[k, 2]] - v[f[k, 0]]) * q[:, 1:], v[f].reshape(-1, 3)]), np.concatenate([k, np.repeat(np.arange(len(f)), 3)])
def gaps(P, O, ids):
    # How far each body stands from the nearest other one, and which way.
    out = {}; T = cKDTree(P); order = np.argsort(O, kind='stable'); start = np.searchsorted(O[order], ids); end = np.searchsorted(O[order], ids, 'right')
    for i, a, z in zip(ids, start, end):
        p = P[order[a:z]]; best = (9., np.zeros(3), -1); p = p if len(p) < 1500 else p[::len(p) // 1500 + 1]
        for k in (8, 64, 512):
            d, j = T.query(p, k=min(k, len(P))); d = np.where(O[np.minimum(j, len(O) - 1)] == i, 9., d); x = np.unravel_index(d.argmin(), d.shape)
            if d[x] < 9: best = (float(d[x]), P[j[x]] - p[x[0]], int(O[j[x]])); break
        out[i] = best
    return out
def seat(M, of, V, G, fo, size, slack=.006, most=.5):
    # What touched something in the whole body and stands off it in the thinned one is moved back onto it. Large bodies stay where they are.
    p, k = dots(V, G); was = gaps(p, fo[k], np.unique(of)); moved = 0
    for turn in range(2):
        q, k = dots(M['v'], M['f']); now = gaps(q, of[k], np.unique(of)); n = 0
        for i, (d, way, j) in now.items():
            if d > was[i][0] + slack and size[i] < most * size.max() and (j < 0 or size[i] <= size[j] * 1.5): pts = np.unique(M['f'][of == i]); M['v'][pts] += (way * (1 + .004 / max(d, 1e-6))).astype(np.float32); n += 1
        moved = max(moved, n)
        if not n: break
    return moved
def of_body(b, m): c = object.__new__(Beast); c.__dict__.update({k: x for k, x in b.__dict__.items() if k != 'pelt'}); c.v, c.n, c.t, c.f, c.w = m['v'], m['n'], m['uv'], m['f'], m['w']; c.tn = tangents(c.v, c.f, c.t); c.hid = None; return c
if __name__ == '__main__':
    sys.path[:0] = [os.path.join(HERE, '..', 'beasts')]
    import importlib
    for kind in sys.argv[1:]:
        t = time.time(); b = pickle.load(open(f'/tmp/{kind}.pkl', 'rb')); b.pelt = None; M = middle(b, say=True); print(f'  {time.time() - t:.0f} s'); c = of_body(b, M); S = importlib.import_module(kind).SHOTS; R = (1000, 900); cv2.imwrite(os.environ.get('OUT', '/tmp') + f'/{kind}_afar.jpg', sheet_of([view(x, *S[s], res=R, clay=q) for x in (b, c) for s, q in ((0, False), (0, 'form'), (3, False))], 3)); del b, c
