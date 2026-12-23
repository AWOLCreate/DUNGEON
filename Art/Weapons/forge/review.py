"""python3 review.py <Name…> : pictures for judging, made from the files in the project, not from the maker: front, back turned, clay, wire (LOD0 and LOD1),
close clay, close, the other side by torchlight. One strip per weapon in /tmp/forge/review/<Name>.png."""
import sys, os, numpy as np, cv2; from compare import got
import look, fbx, held, export, smith, make
make.every(); os.makedirs('/tmp/forge/review', exist_ok=True)


def wire(m, d, res, box):
    """Triangles from back to front, each with its outline: what the topology is, hidden faces hidden."""
    d = np.array(d, float); d /= np.linalg.norm(d); r = np.cross((0, 1., 0), d); r /= np.linalg.norm(r); u = np.cross(d, r); v = m['v']; p = np.stack([v @ r, v @ u, v @ d], 1); c = np.array([(b[0], b[1], b[2]) for b in np.array(np.meshgrid(*zip(*box))).reshape(3, -1).T]); q = np.stack([c @ r, c @ u], 1); lo, hi = q.min(0), q.max(0); k = .94 * min(res[0] / (hi[0] - lo[0]), res[1] / (hi[1] - lo[1])); s = (p[:, :2] - (lo + hi) / 2) * k * (1, -1) + np.array(res) / 2; f = m['f']; e = np.cross(v[f[:, 1]] - v[f[:, 0]], v[f[:, 2]] - v[f[:, 0]]); e /= np.maximum(np.linalg.norm(e, axis=1, keepdims=True), 1e-20); face = e @ d; o = np.argsort(p[f][:, :, 2].mean(1)); im = np.full((res[1] * 2, res[0] * 2, 3), 58, np.uint8); sh = np.clip(.35 + .6 * np.abs(face), 0, 1)
    for i in o:
        if face[i] <= 0: continue
        t = (s[f[i]] * 2 * 16).round().astype(np.int32); g = int(200 * sh[i]); cv2.fillConvexPoly(im, t, (g, g, g), cv2.LINE_AA, 4); cv2.polylines(im, [t], True, (70, 40, 20), 1, cv2.LINE_AA, 4)
    return cv2.resize(im, res, interpolation=cv2.INTER_AREA)


def both(n):
    ms, _ = fbx.meshes(f'{export.ART}{n}/{n}.fbx'); return [dict(v=m['v'], f=m['f']) for m in ms]


def strip(n, H=560, spp=22):
    g = got(n, n); M, K = look.mesh(g[0], look.skin(g[1]), flipx=False), look.mesh(g[0], look.CLAY, flipx=False); v = g[0]['v']; lo, hi = v.min(0), v.max(0); s = held.seats().get(n); y0 = s['core'][1] if s else 0; a = smith.ARMS[n].get('far' if n in ('Arrow', 'IronArrow', 'Bolt') else 'near'); T = hi[1] - lo[1]; a = (a[0] + y0, a[1] + y0) if a and not (s and np.abs(s['turn']).max() > 5) else ((hi[1] - .36 * T, hi[1]) if T > .4 else (lo[1], hi[1])); q = v[(v[:, 1] > a[0]) & (v[:, 1] < a[1])]; z = (np.r_[q[:, 0].min(), a[0], q[:, 2].min()], np.r_[q[:, 0].max(), a[1], q[:, 2].max()]); W = int(np.clip(H * ((hi[0] - lo[0]) + (hi[2] - lo[2]) * .4) / T * 1.1, 150, 560)); L = both(n); low = (z[0], z[1])
    row = [look.label(look.view([M], (lo, hi), (.15, .05, 1), res=(W, H), spp=spp * 2), n), look.view([M], (lo, hi), (-.6, .15, -1), res=(W, H), spp=spp * 2), look.view([K], z, (.55, .3, 1), res=(430, H), spp=spp), look.label(wire(L[0], (.55, .3, 1), (430, H), z), str(len(L[0]['f']))), look.label(wire(L[1], (.55, .3, 1), (300, H), z), str(len(L[1]['f']))), look.view([M], z, (.55, .3, 1), res=(520, H), spp=spp * 3), look.label(look.view([M], z, (-.7, .35, -.8), res=(430, H), light='torch', spp=spp * 3), 'torch')]
    return np.hstack(row)


if __name__ == '__main__':
    for n in sys.argv[1:]: cv2.imwrite(f'/tmp/forge/review/{n}.png', strip(n)); print(n, flush=True)
