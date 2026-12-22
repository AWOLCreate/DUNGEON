# The man inside the fish: MakeHuman's CC0 body (see base/), shaped by its own targets, with its loops, seams and weights kept.
# Blender's axes, metres: he faces -Y, his left is +X.
import os, json, numpy as np
HERE = os.path.dirname(os.path.abspath(__file__)); BASE = os.environ.get('BISHOP_BASE', os.path.join(HERE, 'base', 'human.npz'))


class Human:
    def __init__(s, path=BASE):
        z = np.load(path); s.v0 = z['v']; s.t = z['t']; f = z['f']; s.f, s.ft = f[:, :4], f[:, 4:]; s.g = z['g']; s.groups = [str(x) for x in z['groups']]; s.names = {str(k): i for i, k in enumerate(z['targets'])}; s.ti, s.to, s.td = z['ti'], z['to'], z['td']; s.rig = json.loads(str(z['rig'])); s.ranges = json.loads(str(z['groupranges'])); s.bones = [str(b) for b in z['bones']]; s.wi, s.wv, s.wb = z['wi'], z['wv'], z['wb']; s.d = np.zeros_like(s.v0)
    def add(s, name, k=1.0):
        # One target, or both sides of it when the name says l-/left.
        for n in {name, name.replace('/l-', '/r-').replace('-left-', '-right-')}:
            i = s.names[n]; a, b = s.to[i], s.to[i + 1]; np.add.at(s.d, s.ti[a:b], s.td[a:b] * k)
        return s
    def macro(s, old=.5, muscle=1., weight=.5, races=dict(caucasian=1.), ideal=1., tall=.5):
        for age, a in (('young', 1 - old), ('old', old)):
            for r, k in races.items(): s.add(f'macrodetails/{r}-male-{age}', a * k)
            for mu, m in (('average', 1 - muscle), ('max', muscle)):
                for we, w in (('min', 1 - weight), ('average', weight)):
                    q = a * m * w
                    if q > 1e-4: n = f'male-{age}-{mu}muscle-{we}weight'; s.add('macrodetails/universal-' + n, q); s.add(f'macrodetails/proportions/{n}-' + ('ideal' if ideal >= 0 else 'uncommon') + 'proportions', q * abs(ideal)); s.add(f'macrodetails/height/{n}-maxheight', q * tall)
        return s
    @property
    def v(s): w = (s.v0 + s.d) * .1; return np.stack([w[:, 0], -w[:, 2], w[:, 1]], 1)
    def part(s, name): return np.flatnonzero(s.g == s.groups.index(name))      # faces
    def verts(s, name): return np.concatenate([np.arange(a, b + 1) if isinstance(x, list) else [x] for x in s.ranges[name] for a, b in ([x] if isinstance(x, list) else [(x, x)])])
    def joint(s, name, v=None): v = s.v if v is None else v; return v[s.verts(name)].mean(0)
    def weights(s, n): w = np.zeros((n, len(s.bones)), np.float32); k = s.wi < n; w[s.wi[k], s.wb[k]] = s.wv[k]; return w / np.maximum(w.sum(1, keepdims=True), 1e-6)


def smooth_quads(v, f, t=None, ft=None, crease=None):
    # One round of Catmull-Clark on quads, borders kept as curves. t, ft: seams' own corners (UVs), smoothed the plain way so islands keep their edges.
    n, m = len(v), len(f); e = np.sort(np.stack([f, np.roll(f, -1, 1)], 2).reshape(-1, 2), 1); key = e[:, 0].astype(np.int64) * n + e[:, 1]; u, first, inv, cnt = np.unique(key, return_index=True, return_inverse=True, return_counts=True); E = e[first]; k = len(E); fe = inv.reshape(m, 4); fp = v[f].mean(1)
    ep = v[E].mean(1); acc = np.zeros_like(ep); np.add.at(acc, fe.ravel(), np.repeat(fp, 4, 0)); inner = cnt == 2; sharp = ~inner if crease is None else (~inner | crease(E)); ep2 = np.where(sharp[:, None], ep, (ep + acc / np.maximum(cnt, 1)[:, None]) / 2)
    val = np.zeros(n); np.add.at(val, E.ravel(), 1); Fs = np.zeros_like(v); nf = np.zeros(n); np.add.at(Fs, f.ravel(), np.repeat(fp, 4, 0)); np.add.at(nf, f.ravel(), 1); Rs = np.zeros_like(v); np.add.at(Rs, E.ravel(), np.repeat(ep, 2, 0)); w = np.maximum(val, 1)[:, None]; vp = (Fs / np.maximum(nf, 1)[:, None] + 2 * Rs / w + (w - 3) * v) / w
    bs = np.zeros_like(v); bc = np.zeros(n); be = E[sharp]; np.add.at(bs, be.ravel(), np.repeat(ep[sharp], 2, 0)); np.add.at(bc, be.ravel(), 1); vp = np.where((bc == 2)[:, None], v * .5 + bs / 2 / np.maximum(bc, 1)[:, None] * 1.0, vp); vp = np.where((bc > 2)[:, None], v, vp)
    nv = np.concatenate([vp, ep2, fp]).astype(v.dtype); a, b = n, n + k; F = np.arange(m) + b; nf_ = np.stack([np.stack([f[:, i], a + fe[:, i], F, a + fe[:, i - 1]], 1) for i in range(4)], 1).reshape(-1, 4); parent = (E, fe)
    if t is None: return nv, nf_
    nt, r = len(t), len(ft); e = np.sort(np.stack([ft, np.roll(ft, -1, 1)], 2).reshape(-1, 2), 1); key = e[:, 0].astype(np.int64) * nt + e[:, 1]; u, first, inv = np.unique(key, return_index=True, return_inverse=True); Et = e[first]; fe = inv.reshape(r, 4); T = np.concatenate([t, t[Et].mean(1), t[ft].mean(1)]).astype(t.dtype); a, b = nt, nt + len(Et); F = np.arange(r) + b; return nv, nf_, T, np.stack([np.stack([ft[:, i], a + fe[:, i], F, a + fe[:, i - 1]], 1) for i in range(4)], 1).reshape(-1, 4)


def spread(x, f, n_new):
    # What a round of smoothing does to anything else carried by the points (weights, masks): plain averages.
    n = len(x); e = np.sort(np.stack([f, np.roll(f, -1, 1)], 2).reshape(-1, 2), 1); key = e[:, 0].astype(np.int64) * n + e[:, 1]; _, first = np.unique(key, return_index=True); return np.concatenate([x, x[e[first]].mean(1), x[f].mean(1)])


def normals(v, f):
    a, b, c, d = (v[f[:, i]] for i in range(4)); q = np.cross(c - a, d - b); n = np.zeros_like(v); [np.add.at(n, f[:, i], q) for i in range(4)]; return n / np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-12)
