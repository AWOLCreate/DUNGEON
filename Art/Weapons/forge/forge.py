"""From parts to a finished weapon: unfolding, levels of detail, painting texel by texel, files for Unity, and pictures to judge by."""
import os, sys, json, time, struct, zlib, numpy as np, cv2, ctypes
from geo import *
from noise import *
import fbx
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.abspath(HERE + '/../../..')


# ---- which rows and columns carry shape ---------------------------------------------------------------------------------------
def thin(P, axis, tol, keep=(), wrap=False):
    """Greedy: the fewest rows (axis 0) or columns (1) such that straight lines between them stay within tol of every point left out."""
    Q = P if axis == 0 else P.transpose(1, 0, 2); Q = np.concatenate([Q, Q[:1]]) if wrap else Q; n = len(Q); must = {0, n - 1} | {int(k) for k in keep}; out = [0]; i = 0
    while i < n - 1:
        lim = min(m for m in must if m > i); j = i + 1
        lo, hi = i + 1, lim
        # widest step that still fits (gallop, then halve)
        def fits(b):
            if b - i < 2: return True
            a, c = Q[i], Q[b]; m = Q[i + 1:b]; d = c - a; l = np.maximum((d * d).sum(-1), 1e-18); t = np.clip(((m - a) * d).sum(-1) / l, 0, 1); return (np.linalg.norm(m - a - t[..., None] * d, axis=-1)).max() < tol
        while lo < hi:
            mid = (lo + hi + 1) // 2
            if fits(mid): lo = mid
            else: hi = mid - 1
        i = lo; out.append(i)
    return np.array(out)


def flat_axes(Q, a, b):
    """The two directions a flat chart is drawn along. They were given for the part as it was built: one turned since is drawn in its own plane, or it would be squeezed."""
    a, b = np.asarray(a, float), np.asarray(b, float); X = Q.reshape(-1, 3); X = X - X.mean(0); _, sv, vt = np.linalg.svd(X, full_matrices=False)
    if sv[2] > .35 * sv[1]: return a, b
    n = vt[2]; a2, b2 = a - n * (n @ a), b - n * (n @ b); la, lb = np.linalg.norm(a2), np.linalg.norm(b2)
    if min(la, lb) > .94: return a, b
    if lb >= la: b2 = b2 / lb; c = np.cross(b2, n); return (c if c @ a >= 0 else -c), b2
    a2 = a2 / la; c = np.cross(n, a2); return a2, (c if c @ b >= 0 else -c)


class Weapon:
    def __init__(s, name, size=2048, about=''):
        s.name, s.size, s.about, s.parts, s.seed = name, size, about, [], sum(map(ord, name)) % 997

    def add(s, *parts, **kw):
        for p in parts:
            for k, v in kw.items():
                setattr(p, k, v)
            s.parts.append(p)
        return parts[0] if len(parts) == 1 else parts

    # ---- unfolding -------------------------------------------------------------------------------------------------------------
    def unfold(s, margin=5):
        """Each chart in metres, laid flat; then all packed at one scale."""
        s.isles = []
        for pi_, p in enumerate(s.parts):
            ni, nj = p.P.shape[:2]
            for a, b, how in p.charts:
                cols = np.arange(a, b + 1) % nj if p.wrap else np.arange(a, b + 1); Q = p.P[:, cols]
                if isinstance(how, str):
                    du = np.linalg.norm(np.diff(Q, axis=1), axis=2); cu = np.concatenate([np.zeros((ni, 1)), np.cumsum(du, 1)], 1); tot = cu[:, -1:]; w = tot
                    if how == 'even':       # width kept level along it: for wrapped handles and shafts
                        cu = cu / np.maximum(tot, 1e-9) * tot.mean(); w = np.full_like(tot, tot.mean())
                    dv = np.linalg.norm(np.diff(Q, axis=0), axis=2); dv = dv.max(1) if how == 'even' else np.where(du[:-1].sum(1) + du[1:].sum(1) > 0, dv.mean(1), dv.max(1)); v = np.r_[0, np.cumsum(dv)]; uv = np.stack([cu - w / 2, np.repeat(v[:, None], len(cols), 1)], 2)
                else:
                    h = flat_axes(Q, how[0], how[1]); uv = np.stack([Q @ h[0], Q @ h[1]], 2)
                    if len(how) > 2:        # the thickness, folded out beside the face it borders (which of the two ends it is on depends on the way round)
                        for e, i1, i2 in ((-1, -2, -3), (0, 1, 2)):
                            thick = np.linalg.norm(Q[:, e] - Q[:, i1], axis=1); flat_ = np.linalg.norm(uv[:, e] - uv[:, i1], axis=1)
                            if (thick > flat_ * 4 + 1e-9).mean() > .5:
                                d = uv[:, i1] - uv[:, i2]; d = d / np.maximum(np.linalg.norm(d, axis=1, keepdims=True), 1e-9); d = np.where(np.linalg.norm(d, axis=1, keepdims=True) < .5, np.sign(np.median(uv[:, i1] - uv[:, i2], axis=0))[None], d); uv[:, e] = uv[:, i1] + d * thick[:, None]; break
                s.isles.append(dict(part=pi_, a=a, b=b, cols=cols, uv=uv * p.weight, r=(0, ni - 1)))
        lo, hi = 50., 60000.; best = None
        for _ in range(22):
            k = sqrt(lo * hi); got = s._pack(k, margin)
            if got: lo, best = k, (k, got)
            else: hi = k
        s.scale, s.placed = best; S = s.size
        for q in s.placed:
            uv = (q['uv'] - q['uv'].reshape(-1, 2).min(0)) * s.scale
            if q['turn']:
                uv = uv[..., ::-1]
            q['t'] = (uv + (q['x'] + margin, q['y'] + margin)) / S
        return s

    def _pack(s, k, m):
        S = s.size; rects = []
        for q in s.isles:
            uv = q['uv'] * k; h = np.ptp(uv[..., 1]); w = np.ptp(uv[..., 0]); L = max(h, w); n = int(np.ceil((L + 2 * m) / S)) if L + 2 * m > S else 1
            if n > 6: return None
            ni = len(uv)
            if h >= w and n > 1:
                y = uv[:, :, 1].mean(1); y = (y - y.min()) / np.ptp(y); y = y if y[-1] > y[0] else 1 - y; cut = [0] + [int(np.searchsorted(y, i / n)) for i in range(1, n)] + [ni - 1]
            else:
                if w + 2 * m > S: return None
                cut = [0, ni - 1]
            for a, b in zip(cut, cut[1:]):
                part = q['uv'][a:b + 1]; e = np.ptp(part.reshape(-1, 2), axis=0) * k + 2 * m; rects.append(dict(q, uv=part, r=(a, b), w=float(e[0]), h=float(e[1])))
        rects.sort(key=lambda r: -max(r['w'], r['h'])); sky = [(0, 0., S)]      # x, y, width
        for r in rects:
            best = None
            for turn in (0, 1):
                w, h = (r['h'], r['w']) if turn else (r['w'], r['h']); w, h = np.ceil(w), np.ceil(h)
                if w > S or h > S: continue
                for i in range(len(sky)):
                    x = sky[i][0]
                    if x + w > S: break
                    y, j, left = 0., i, w
                    while left > 0: y = max(y, sky[j][1]); left -= sky[j][2] if j != i else sky[j][2]; j += 1
                    if y + h <= S and (best is None or (y + h, x) < best[:2]): best = (y + h, x, y, w, h, turn)
            if best is None: return None
            _, x, y, w, h, turn = best; r.update(x=x, y=y, turn=turn); new = []
            for a, b, c in sky:
                e = a + c
                if e <= x or a >= x + w: new.append((a, b, c)); continue
                if a < x: new.append((a, b, x - a))
                if e > x + w: new.append((x + w, b, e - x - w))
            new.append((x, y + h, w)); new.sort(); sky = []
            for q in new:
                if sky and abs(sky[-1][1] - q[1]) < 1e-6: sky[-1] = (sky[-1][0], q[1], sky[-1][2] + q[2])
                else: sky.append(q)
        return rects

    def grow(s, k):
        """The finished weapon, k times as large."""
        for m in [s.full] + list(s.lod): m['v'] = m['v'] * k
        for p in s.parts: p.P = p.P * k
        s.scale /= k

    # ---- meshes ----------------------------------------------------------------------------------------------------------------
    def mesh(s, tol=None, drop=0.):
        """tol: how far the thinned surface may stray (metres); None keeps every row and column. Normals always come from the full surface."""
        V, N, T, F, own, quads = [], [], [], [], [], 0; o = 0; s.sheets = []
        for pi_, p in enumerate(s.parts):
            if drop and np.ptp(p.P.reshape(-1, 3), axis=0).max() < drop: continue
            ni, nj = p.P.shape[:2]; nor = p.N if p.N is not None else p.normals(); mine = [q for q in s.placed if q['part'] == pi_]
            if tol:
                te = tol * p.tol; seams = {q['a'] % nj for q in mine} | {q['b'] % nj for q in mine}; cuts = {q['r'][0] for q in mine} | {q['r'][1] for q in mine}
                rows = thin(p.P, 0, te, cuts | set(p.keep[0])); cols = thin(p.P[rows], 1, te, seams | set(k % nj for k in p.keep[1]), wrap=p.wrap)
                rows = thin(p.P[:, cols % nj], 0, te, cuts | set(p.keep[0]))
            else: rows, cols = np.arange(ni), np.arange(nj + 1 if p.wrap else nj)
            for q in mine:
                r = rows[(rows >= q['r'][0]) & (rows <= q['r'][1])]; a, b = q['a'], q['b']; c = np.unique(np.concatenate([cols, cols + nj, cols - nj])) if p.wrap else cols; c = c[(c >= a) & (c <= b)]
                if len(r) < 2 or len(c) < 2: continue
                R0, R1 = np.meshgrid(r[:-1], c[:-1], indexing='ij'); S0, S1 = np.meshgrid(r[1:], c[1:], indexing='ij'); w = nj if p.wrap else 10 ** 9
                # corners 00 01 11 10, each with the normal of the full quad that touches it from inside this one
                m0, m1 = nor.shape[:2]; cor = []
                for (i, j, qi, qj, k) in ((R0, R1, R0, R1, 0), (R0, S1, R0, S1 - 1, 1), (S0, S1, S0 - 1, S1 - 1, 2), (S0, R1, S0 - 1, R1, 3)):
                    cor.append((p.P[i, j % w if p.wrap else j], nor[qi, qj % m1, k], q['t'][i - q['r'][0], j - a]))
                v, n, t = (np.stack([x[z] for x in cor], 2).reshape(-1, x_) for z, x_ in ((0, 3), (1, 3), (2, 2))); m = len(v) // 4; f = np.arange(m * 4).reshape(-1, 4)
                diag = np.linalg.norm(v[f[:, 0]] - v[f[:, 2]], axis=1) <= np.linalg.norm(v[f[:, 1]] - v[f[:, 3]], axis=1); tri = np.where(diag[:, None, None], f[:, [[0, 1, 2], [0, 2, 3]]], f[:, [[0, 1, 3], [1, 2, 3]]]).reshape(-1, 3)
                g = np.linalg.norm(np.cross(v[tri[:, 1]] - v[tri[:, 0]], v[tri[:, 2]] - v[tri[:, 0]]), axis=1); tri = tri[g > 1e-13]
                V.append(v); N.append(n); T.append(t); F.append(tri + o); own.append(np.full(len(tri), pi_)); o += len(v)
        V, N, T, F, own = map(np.concatenate, (V, N, T, F, own))
        key = np.concatenate([np.round(V * 1e6), np.round(N * 500), np.round(T * 65536)], 1).astype(np.int64); _, ix, inv = np.unique(key, axis=0, return_index=True, return_inverse=True); F = inv.reshape(-1)[F]; ok = (F[:, 0] != F[:, 1]) & (F[:, 1] != F[:, 2]) & (F[:, 0] != F[:, 2]); F = F[ok]; own = own[ok]
        used = np.unique(F); back = np.zeros(len(ix), int); back[used] = np.arange(len(used)); F = back[F]; ix = ix[used]; return dict(v=V[ix], n=N[ix], t=T[ix], f=F, own=own)

    # ---- painting --------------------------------------------------------------------------------------------------------------
    def bake(s, mats, res=None, rays=40, reach=.05):
        """Every texel: where it is on the full surface, then what its material makes of that place."""
        S = res or s.size; M = s.mesh(); s.full = M; v, n, t, f = M['v'].astype(np.float32), M['n'].astype(np.float32), M['t'].astype(np.float32), M['f'].astype(np.int32)
        # numbers per point that parts carry: gathered through the grids again, per isle, by drawing them
        id_ = np.full((S, S), -1, np.int32); bar = np.zeros((S, S, 2), np.float32); xy = np.ascontiguousarray(np.stack([t[:, 0] * S, (1 - t[:, 1]) * S], 1), np.float32); C.raster(fp(xy), ip(f), ctypes.c_long(len(f)), S, S, ip(id_), fp(bar)); hit = id_ >= 0; ti = id_[hit]; b = bar[hit]; w = np.stack([1 - b.sum(1), b[:, 0], b[:, 1]], 1); tri = f[ti]
        P = np.einsum('ni,nij->nj', w, v[tri]); N = np.einsum('ni,nij->nj', w, n[tri]); N /= np.maximum(np.linalg.norm(N, axis=1, keepdims=True), 1e-6); own = M['own'][ti]; uv = np.einsum('ni,nij->nj', w, t[tri]); G = dict(P=P, N=N, own=own)
        ao, cv = s.sky(P, N, own, S, hit, rays, reach); G['ao'], G['cv'] = ao, cv
        col = np.zeros((S, S, 3), np.float32); rough = np.ones((S, S), np.float32); metal = np.zeros((S, S), np.float32); H = np.zeros((S, S), np.float32); glow = np.zeros((S, S, 3), np.float32); occ = np.ones((S, S), np.float32); at = np.argwhere(hit); s.maps = {}
        for i, p in enumerate(s.parts):
            k = np.flatnonzero(own == i)
            if not len(k): continue
            d = dict(P=P[k], N=N[k], ao=ao[k], cv=cv[k], seed=i + s.seed, part=p, **s._attrs(i, p, at[k], S)); r = (mats[p.mat] if isinstance(p.mat, str) else p.mat)(d); a = (at[k][:, 0], at[k][:, 1])
            col[a] = r['col']; rough[a] = r['rough']; metal[a] = r.get('metal', 0); H[a] = r.get('H', 0)
            if 'glow' in r: glow[a] = r['glow']
        occ[hit] = ao
        # relief: the slope of the height along the texture's own two directions, in metres of surface a texel
        e1, e2 = v[f[:, 1]] - v[f[:, 0]], v[f[:, 2]] - v[f[:, 0]]; d1, d2 = (t[f[:, 1]] - t[f[:, 0]]) * S, (t[f[:, 2]] - t[f[:, 0]]) * S; det = d1[:, 0] * d2[:, 1] - d2[:, 0] * d1[:, 1]; det = np.where(abs(det) < 1e-9, 1e-9, det)[:, None]; dU = np.linalg.norm((e1 * d2[:, 1:] - e2 * d1[:, 1:]) / det, axis=1); dV = np.linalg.norm((e2 * d1[:, :1] - e1 * d2[:, :1]) / det, axis=1)
        mU, mV = np.full((S, S), 1e-3, np.float32), np.full((S, S), 1e-3, np.float32); mU[hit], mV[hit] = np.clip(dU[ti], 1e-5, 1e-2), np.clip(dV[ti], 1e-5, 1e-2); ow = np.full((S, S), -1, np.int32); ow[hit] = own
        def slope(ax):
            a, c = np.roll(H, -1, ax), np.roll(H, 1, ax); oa, oc = np.roll(ow, -1, ax) == ow, np.roll(ow, 1, ax) == ow; return ((a - H) * oa + (H - c) * oc) / np.maximum(oa.astype(np.float32) + oc, 1)
        gx, gy = slope(1) / mU, -slope(0) / mV; nx, ny = -gx, -gy; l = np.sqrt(nx * nx + ny * ny); k = np.minimum(1, 2.0 / np.maximum(l, 1e-6)); ts = np.stack([nx * k, ny * k, np.ones_like(nx)], 2); ts /= np.linalg.norm(ts, axis=2, keepdims=True); ts[~hit] = (0, 0, 1)
        # the relief's own hollows
        hf = hit.astype(np.float32); bl = cv2.GaussianBlur(H * hf, (0, 0), 4) / np.maximum(cv2.GaussianBlur(hf, (0, 0), 4), 1e-3); occ = np.clip(occ * np.clip(1 + (H - bl) * 1400, .55, 1), 0, 1)
        s.maps = dict(col=col, rough=np.clip(rough, .08, 1), metal=np.clip(metal, 0, 1), ts=ts, glow=glow, ao=occ, hit=hit); s.bleed(); return s

    def _attrs(s, i, p, at, S):
        """Along, across and the part's own numbers for each texel, read off the isle it lies in."""
        out = {k: np.zeros(len(at), np.float32) for k in ('a', 'b', *p.attr)}; ni, nj = p.P.shape[:2]
        for q in [q for q in s.placed if q['part'] == i]:
            t = q['t']; lo, hi = t.reshape(-1, 2).min(0) * S, t.reshape(-1, 2).max(0) * S; x, y = at[:, 1] + .5, S - at[:, 0] - .5; k = np.flatnonzero((x >= lo[0] - 1.5) & (x <= hi[0] + 1.5) & (y >= lo[1] - 1.5) & (y <= hi[1] + 1.5))
            if not len(k): continue
            u0 = q['uv'].reshape(-1, 2).min(0); m = np.stack([x[k] - lo[0], y[k] - lo[1]], 1) / s.scale; m = m[:, ::-1] if q['turn'] else m; uv = (m + u0) / p.weight; out['a'][k], out['b'][k] = uv[:, 1], uv[:, 0]
            if p.attr:
                x0, y0 = int(lo[0]) - 2, int(S - hi[1]) - 2; W, H = int(hi[0] - lo[0]) + 6, int(hi[1] - lo[1]) + 6; X = np.stack([t[..., 0] * S - x0, (1 - t[..., 1]) * S - y0], 2).astype(np.float32); a_, b_ = X.shape[:2]; g = np.arange(a_ * b_).reshape(a_, b_); f = np.stack([g[:-1, :-1], g[:-1, 1:], g[1:, 1:], g[:-1, :-1], g[1:, 1:], g[1:, :-1]], 2).reshape(-1, 3).astype(np.int32); X = np.ascontiguousarray(X.reshape(-1, 2)); id_ = np.full((H, W), -1, np.int32); bar = np.zeros((H, W, 2), np.float32); C.raster(fp(X), ip(f), ctypes.c_long(len(f)), W, H, ip(id_), fp(bar))
                yy, xx = at[k, 0] - y0, at[k, 1] - x0; ok = (yy >= 0) & (yy < H) & (xx >= 0) & (xx < W); kk, yy, xx = k[ok], yy[ok], xx[ok]; tt = id_[yy, xx]; g2 = tt >= 0; kk, tt, bb = kk[g2], tt[g2], bar[yy[g2], xx[g2]]; ww = np.stack([1 - bb.sum(1), bb[:, 0], bb[:, 1]], 1)
                for name, A in p.attr.items():
                    out[name][kk] = (A[q['r'][0]:q['r'][1] + 1][:, q['cols']].reshape(-1)[f[tt]] * ww).sum(1)
        return out

    def sky(s, P, N, own, S, hit, rays, reach):
        """How open each place is to the sky (1 open), and how much it stands proud (edges and corners toward 1). Worked at a quarter of the
        texels and spread: both change slowly."""
        import embreex.rtcore_scene as rs, embreex.mesh_construction as mc
        M = s.full; tri = M['v'][M['f']].astype(np.float32); sc = rs.EmbreeScene(); mc.TriangleMesh(sc, tri); q = 4 if S >= 2048 else 2; at = np.argwhere(hit); pick = np.zeros((S, S), bool); pick[::q, ::q] = True; pick = pick[hit]
        p, n = P[pick].astype(np.float32), N[pick].astype(np.float32); a = np.cross(n, np.where(abs(n[:, :1]) < .8, (1., 0, 0), (0, 1., 0))); a /= np.linalg.norm(a, axis=1, keepdims=True); b = np.cross(n, a); rs_ = np.random.default_rng(1); ph = rs_.random(len(p)) * TAU
        def shoot(base, sign, dist, m, off):
            tot = np.zeros(len(base), np.float32)
            for i in range(m):
                z = sqrt((i + .5) / m); r = sqrt(1 - z * z); t = ph + i * 2.399963; d = (n * z * sign + a * (r * np.cos(t))[:, None] + b * (r * np.sin(t))[:, None]).astype(np.float32); h = sc.run(base.astype(np.float32), d, dists=np.full(len(base), dist, np.float32), query='DISTANCE'); tot += np.where(h < dist * .999, 1 - h / dist, 0) if sign > 0 else (h < dist * .999)
            return tot / m
        ao = 1 - shoot(p + n * 2e-4, 1, reach, rays, 0) * 1.15; near = shoot(p - n * 2e-4, -1, .0045, rays // 2, 0)
        gx, gy = np.meshgrid(np.arange(S, dtype=np.float32) / q, np.arange(S, dtype=np.float32) / q); few = S // q + 1; aa = at[pick] // q
        def spread(x, sig):
            im, w = np.zeros((few, few), np.float32), np.zeros((few, few), np.float32); im[aa[:, 0], aa[:, 1]] = x; w[aa[:, 0], aa[:, 1]] = 1; soft = lambda z: cv2.GaussianBlur(z, (0, 0), sig); return cv2.remap(soft(im) / np.maximum(soft(w), 1e-3), gx, gy, cv2.INTER_LINEAR)[hit]
        return np.clip(spread(ao, .8), 0, 1), np.clip(spread(near, .6), 0, 1)

    def bleed(s, px=12):
        hit = s.maps['hit']; d, lab = cv2.distanceTransformWithLabels((~hit).astype(np.uint8), cv2.DIST_L2, 5, labelType=cv2.DIST_LABEL_PIXEL); where = np.zeros(lab.max() + 1, np.int64); k = np.flatnonzero(hit); where[lab.ravel()[k]] = k; near = np.flatnonzero((~hit).ravel()); src = where[lab.ravel()[near]]
        for n in ('col', 'rough', 'metal', 'ts', 'glow', 'ao'):
            q = s.maps[n].reshape(hit.size, -1); q[near] = q[src]

    # ---- levels ----------------------------------------------------------------------------------------------------------------
    def levels(s, tol0=.00012, tol1=.0011, most=(26000, 4200)):
        for i in range(12):
            a = s.mesh(tol0)
            if len(a['f']) <= most[0]: break
            tol0 *= 1.3
        for i in range(24):
            b = s.mesh(tol1, drop=.012)
            if len(b['f']) <= most[1]: break
            tol1 *= 1.25
        s.lod = (mend(a), mend(b)); return s


def mend(m):
    """Where thinning has folded a small face away from its shading, the face gets corners of its own that look the way it does."""
    v, n, f = m['v'], m['n'], m['f'].copy(); e = np.cross(v[f[:, 1]] - v[f[:, 0]], v[f[:, 2]] - v[f[:, 0]]); l = np.linalg.norm(e, axis=1, keepdims=True); e = e / np.maximum(l, 1e-20); bad = np.flatnonzero((np.einsum('ij,ikj->ik', e, n[f]).min(1) < .02) & (l[:, 0] > 1e-14))
    if not len(bad): return m
    k = f[bad].ravel(); out = {q: np.concatenate([x, x[k]]) if isinstance(x, np.ndarray) and len(x) == len(v) and q != 'f' else x for q, x in m.items()}; out['n'][len(v):] = np.repeat(e[bad], 3, 0); f[bad] = np.arange(len(k)).reshape(-1, 3) + len(v); out['f'] = f; return out
