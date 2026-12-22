# One road for every creature of the Cathedral made from kit parts: weigh, paint, look at it in any pose, hand it to the engine.
#   c = Creature('Crab', bones, {'Shell': (parts, 4096), 'Chapel': (parts2, 2048)})      bones: name -> (head, tail, parent)
# A part's bone is a name (it is rigid), or a function of its points giving shares (near, along, by).
import sys, os, json, time
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, os.path.join(HERE, 'bishop'))
from kit import *
import kit, stuff
from scene import tangents, flatten
from flesh import man, cage, ramp01, curve
import export as _ex


def near(*names, sigma=.05):
    # Shares by how near each bone runs: soft joints.
    def go(p, B, ix):
        D = []
        for k in names: a, t = np.asarray(B[k][0], float), np.asarray(B[k][1], float); d = t - a; u = np.clip(((p - a) @ d) / max(d @ d, 1e-9), 0, 1); D.append(np.linalg.norm(p - a - u[:, None] * d, axis=1))
        D = np.array(D).T; g = np.exp(-((D ** 2 - D.min(1, keepdims=True) ** 2) / sigma ** 2)); w = np.zeros((len(p), len(ix)), np.float32); [np.add.at(w, (np.arange(len(p)), ix[k]), g[:, i]) for i, k in enumerate(names)]; return w
    return go
def along(names, sharp=1., base=None):
    # A line of bones, each place shared between the two it lies between. base: what the first end holds on to.
    def go(p, B, ix):
        q = np.array([B[k][0] for k in names] + [B[names[-1]][1]], float); a, d = q[:-1], np.diff(q, axis=0); l = np.maximum((d * d).sum(1), 1e-9); x = p[:, None] - a[None]; t = np.clip((x * d[None]).sum(2) / l, 0, 1); e = np.linalg.norm(x - t[..., None] * d[None], axis=2); i = e.argmin(1); r = np.arange(len(p)); u = i + t[r, i] - .5; n = len(names); w = np.zeros((len(p), len(ix)), np.float32); lo = np.floor(u).astype(int); f = u - lo; f = np.clip((f - .5) * sharp + .5, 0, 1)
        for j, s in ((lo, 1 - f), (lo + 1, f)): k = np.array([ix[base] if (z < 0 and base) else ix[names[int(np.clip(z, 0, n - 1))]] for z in j]); np.add.at(w, (r, k), s)
        return w
    return go
def by(f): return lambda p, B, ix: _named(f(p), len(p), ix)
def _named(d, n, ix):
    w = np.zeros((n, len(ix)), np.float32)
    for k, s in d.items(): w[:, ix[k]] += s
    return w


class Posed:
    def __init__(s, R, p): s.R, s.p = R, p


def shared(w, v, B, ix, whole=False):
    # What hangs on a forearm hangs on two bones, the further down the arm the more on the second: the turn of a hand runs up all of it (robed_acts.calm). whole: a thing that does not bend.
    for S in 'LR':
        if 'ForeTwist' + S not in ix: continue
        i, j = ix['Forearm' + S], ix['ForeTwist' + S]; a, e = B['Forearm' + S][:2]; u = np.clip((((v - a) @ (e - a)) / ((e - a) @ (e - a)) - .18) / .64, 0, 1); c = u * u * (3 - 2 * u); c = np.full(len(c), c.mean()) if whole else c; w[:, j] += w[:, i] * c; w[:, i] *= 1 - c
    return w


class Creature:
    def __init__(s, name, bones, sheets):
        s.name, s.B, s.sheets = name, {k: (np.asarray(a, float), np.asarray(t, float), u) for k, (a, t, u) in bones.items()}, sheets; s.names = list(s.B); s.ix = {k: i for i, k in enumerate(s.names)}; s.all = {}
        for sh, (parts, size) in sheets.items():
            a = dict(v=[], n=[], f=[], ft=[], w=[], own=[]); o = ot = 0      # own: which mesh of its own a face goes to the engine in ('' for the body's)
            for p in parts:
                m = p.m; b = p.bone; w = _named({b: 1.}, len(m.v), s.ix) if isinstance(b, str) else b(m.v, s.B, s.ix); w = shared(w, m.v, s.B, s.ix, isinstance(b, str)); k = np.argsort(-w, 1)[:, 4:]; np.put_along_axis(w, k, 0, 1); w[w < .004] = 0; t = w.sum(1, keepdims=True); assert (t > 0).all(), (p.name, 'untied'); w /= t; a['v'].append(m.v); a['n'].append(m.n); a['f'].append(m.f + o); a['ft'].append(m.ft + ot); a['w'].append(w); a['own'].append(np.full(len(m.f), getattr(p, 'apart', ''), dtype='U24')); o += len(m.v); ot += len(m.t)
            s.all[sh] = {k: np.concatenate(q) for k, q in a.items()}
    def wear(s, sh, v, n, f, t, ft, w, tan, maps, both=False):
        # Something that comes with its own finished sheet: hair, off the groom's loom. w: shares for every point, over the bones as they are named here.
        # both: it is seen from behind as well, and has a back of its own, lit as a back is (the engine lights the back of a face as if it were its front).
        if both: N = len(v); v, n, f, ft, w, tan = np.concatenate([v, v]), np.concatenate([n, -n]), np.concatenate([f, f[:, ::-1] + N]), np.concatenate([ft, ft[:, ::-1]]), np.concatenate([w, w]), np.concatenate([tan, tan]); s.cull = (*getattr(s, 'cull', ()), sh)
        w = shared(w.copy(), v, s.B, s.ix); k = np.argsort(-w, 1)[:, 4:]; np.put_along_axis(w, k, 0, 1); w[w < .004] = 0; w /= w.sum(1, keepdims=True); s.sheets[sh] = ([], maps['col'].shape[1]); s.all[sh] = dict(v=v, n=n, f=f, ft=ft, w=w, own=np.full(len(f), '', dtype='U24'), t=t, tn=tan); s.worn = {**getattr(s, 'worn', {}), sh: maps}; return s
    def count(s): return {**{k: len(a['f']) * 2 for k, a in s.all.items()}, 'triangles': sum(len(a['f']) for a in s.all.values()) * 2, 'points': sum(len(a['v']) for a in s.all.values()), 'bones': len(s.B)}
    def paint(s, scale=1.):
        s.R = {}
        for sh, (parts, size) in s.sheets.items():
            z = (size, size) if np.isscalar(size) else size; z = tuple(int(q * scale) for q in z)
            if not parts:
                M = s.worn[sh]; M = {k: cv2.resize(q, z, interpolation=cv2.INTER_AREA) for k, q in M.items()} if z[0] != M['col'].shape[1] else M; s.R[sh] = dict(col=M['col'] * (.35 + .65 * M['ao'][..., None]), rough=M['rough'], metal=None, ts=M['normal'], glow=np.zeros((4, 4, 3), np.float32), hit=np.ones(M['rough'].shape, bool), fill=1., alpha=np.clip(M['alpha'] * (size / z[0]) ** .6, 0, 1)); continue
            d = kit.pack(parts, z); R = kit.paint(parts, z); R['ts'] = flatten(parts, R, z); R['fill'] = float(R['hit'].mean()); s.R[sh] = {k: R[k] for k in ('col', 'rough', 'metal', 'H', 'glow', 'hit', 'ts', 'fill', 'data', 'soil') if k in R}; s.all[sh]['t'] = np.concatenate([p.uv for p in parts]); s.all[sh]['tn'] = np.concatenate([tangents(p.m, p.uv) for p in parts]); print(sh, z, f'{d:.0f} texels a metre, {R["fill"] * 100:.0f}% used', flush=True)
        return s
    def skin(s, sh, P):
        a = s.all[sh]
        if P is None: return a['v'], a['n'], a['tn']
        M = np.stack([P.R[k] if k in P.R else np.eye(3) for k in s.names]); T = np.stack([(P.p[k] - M[i] @ s.B[k][0]) if k in P.p else np.zeros(3) for i, k in enumerate(s.names)]); use = a['w'].max(0) > 0; w = a['w'][:, use]; M, T = M[use], T[use]; A = np.einsum('nb,bij->nij', w, M); return np.einsum('nij,nj->ni', A, a['v']) + w @ T, np.einsum('nij,nj->ni', A, a['n']), np.einsum('nij,nj->ni', A, a['tn'])
    def rest(s, P):
        # Bones a pose does not name ride on their parents.
        for k in s.names:
            if k not in P.R: u = s.B[k][2]; P.R[k] = P.R[u] if u else np.eye(3); P.p[k] = P.p[u] + P.R[u] @ (s.B[k][0] - s.B[u][0]) if u else s.B[k][0]
        return P
    def look(s, P=None, hide=(), glow=1.):
        out = []; c = lambda x: np.asarray(x, np.float32); P = s.rest(P) if P is not None else None
        for sh, a in s.all.items(): v, n, tn = s.skin(sh, P); R = s.R[sh]; f = a['f']; ft = a['ft']; k = np.ones(len(f), bool) if not hide else ~np.isin(a['w'].argmax(1)[f[:, 0]], [s.ix[h] for h in hide if h in s.ix]) & ~np.isin(a['own'], list(hide)); out.append((c(v), f[k], c(n), c(a['t']), ft[k], Skin(R['col'] * R['soil'] if 'soil' in R else R['col'], R['rough'], R['metal'], R['ts'], R['glow'] * glow, tan=c(tn), alpha=R.get('alpha'), cull=sh in getattr(s, 'cull', ()))))
        return out
    def export(s, out, prefix=None, alpha=(), extra=None, split=False, lava=None):
        # Textures and the body file the Blender step reads. split: every sheet a mesh of its own, and each of those thinned out for further off. lava: the sheet
        # that has places in it that are molten; where they are is written down for the shader, and those faces are drawn a second time (Lava.shader).
        extra = dict(extra or {}); extra.update(split=[1, .34, .10] if split else None, lava=lava); os.makedirs(out, exist_ok=True); _ex.OUT = out; pre = prefix or s.name; all_ = [(a['v'], a['f']) for a in s.all.values()]; d = {}; meshes = []
        for i, (sh, a) in enumerate(s.all.items()):
            parts, _ = s.sheets[sh]; R = s.R[sh]; k = np.argsort(-a['w'], 1)[:, :4]
            if not parts: M = s.worn[sh]; _ex.save(f'{pre}_{sh}', M['col'], M['normal'], M['rough'], M['ao'], alpha=np.clip(M['alpha'] * 1.15, 0, 1)); q = len(meshes); d.update({f'v{q}': a['v'].astype(np.float32), f'n{q}': a['n'].astype(np.float32), f'f{q}': a['f'].astype(np.int32), f't{q}': a['t'].astype(np.float32), f'ft{q}': a['ft'].astype(np.int32), f'wi{q}': k.astype(np.int16), f'wv{q}': np.take_along_axis(a['w'], k, 1).astype(np.float32)}); meshes.append(dict(name=sh, sheet=sh)); continue
            h, w = R['hit'].shape; av = _ex.hidden(all_, a['v'], a['n']); ao = np.ones((h, w), np.float32); g = np.ones((h, w), np.float32); o = 0
            for p in parts:
                n = len(p.m.v)
                if not p.same: xy = np.stack([p.uv[:, 0] * w, (1 - p.uv[:, 1]) * h], 1); q, _, k = raster(xy, None, tris(p.m.ft), av[o:o + n][:, None], w, h, depth=False, atri=tris(p.m.f)); m = k >= 0; ao[m] = q[..., 0][m] * .75 + .25 * min(1, float(av[o:o + n].mean()) + .3); r, _ = _ex.hand(p.m, p.uv, (w, h)); g[m] = r[m]
                o += n
            H = R['H']; hit = R['hit'].astype(np.float32); bl = cv2.GaussianBlur(H * hit, (0, 0), 5) / np.maximum(cv2.GaussianBlur(hit, (0, 0), 5), 1e-3); R['col'] = R['col'] * np.clip(R['soil'], 0, 1.3) if 'soil' in R else R['col']; per = 1 / max(1e-6, float(np.percentile(abs(H - bl)[R['hit']], 98))); ao = ao * np.clip(1 + (H - bl) * per * .5, .45, 1); N = R['ts'].copy(); N[..., 1] *= g; bleed(R['hit'], ao, N, px=24); _ex.save(f'{pre}_{sh}', R['col'], N, R['rough'], ao, R['metal'], glow=R['glow'] if R['glow'].max() > .02 else None, alpha=R.get('alpha'))
            if sh == lava: D = R['data'].copy(); bleed(R['hit'], D, px=24); D = cv2.resize(D, (2048, 2048), interpolation=cv2.INTER_AREA); _ex.png(f'{out}/{pre}_Heat.png', _ex.eight(D)[..., ::-1]); q = np.maximum(D[..., 0], D[..., 2] * .5); d['heat'] = q.reshape(1024, 2, 1024, 2).max((1, 3)).astype(np.float16)
            k = np.argsort(-a['w'], 1)[:, :4]
            for own in sorted(set(a['own'].tolist())):
                g = a['own'] == own; q = len(meshes); d.update({f'v{q}': a['v'].astype(np.float32), f'n{q}': a['n'].astype(np.float32), f'f{q}': a['f'][g].astype(np.int32), f't{q}': a['t'].astype(np.float32), f'ft{q}': a['ft'][g].astype(np.int32), f'wi{q}': k.astype(np.int16), f'wv{q}': np.take_along_axis(a['w'], k, 1).astype(np.float32)}); meshes.append(dict(name=own or sh, sheet=sh, **({'apart': 1} if own else {})))
        d['about'] = json.dumps(dict(meshes=meshes, bones=[(k, a.tolist(), t.tolist(), u) for k, (a, t, u) in s.B.items()], names=s.names, **(extra or {}))); np.savez_compressed(f'{out}/{s.name}.npz', **d); print(s.name, s.count(), flush=True)
