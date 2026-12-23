"""python3 make.py <Name> ...  ->  /tmp/forge/<name>.png and a pickled model for the exporter."""
import sys, os, importlib, time, pickle, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); from forge import *


def every():
    import glob, smith
    for f in sorted(glob.glob(HERE + '/arms/*.py')):
        if '__' not in f: importlib.import_module('arms.' + os.path.basename(f)[:-3])
    return smith.ARMS


def forge(name, size=2048, rays=40, res=None):
    m = every()[name]; w = Weapon(name, m.get('size', size) if size == 2048 else size); t = time.time(); m['build'](w); w.unfold(); w.bake(m['mats'], res=res, rays=rays); w.levels(**m.get('levels', {})); k = m.get('scale', lambda: 1.)(); k == 1 or w.grow(k); print(name, len(w.parts), 'parts', f"{w.scale:.0f} texels/m fill {w.maps['hit'].mean():.2f} LOD0 {len(w.lod[0]['f'])} LOD1 {len(w.lod[1]['f'])} box {w.full['v'].min(0).round(3)} {w.full['v'].max(0).round(3)} {time.time() - t:.1f}s", flush=True); return w


def sheet(w, near=None, spp=40, tex=None):
    """Whole, turned, clay, side, hilt close-up clay and textured, far end, torchlight."""
    import look; box = w.full['v'].min(0) * (1, 1, 1), w.full['v'].max(0); lo, hi = box; lo, hi = np.array([-hi[0], lo[1], lo[2]]), np.array([-lo[0], hi[1], hi[2]]); sk = look.skin(w.maps); M, K = look.mesh(w.lod[0], sk), look.mesh(w.lod[0], look.CLAY); tall = hi[1] - lo[1]; near = near or (lo[1], lo[1] + tall * .32); out = []; H = 900
    asp = lambda d: max(230, min(620, int(H * (abs(d[2]) * (hi[0] - lo[0]) + abs(d[0]) * (hi[2] - lo[2]) + .04 * tall) / tall)))
    for d, m, t in (((0, 0, 1), K, 'clay'), ((1, 0, .02), K, 'side'), ((.0, .0, 1), M, 'front'), ((.75, .15, 1), M, 'turned')):
        out.append(look.label(look.view([m], (lo, hi), d, res=(asp(d), H), spp=spp), t))
    zone = lambda a, b: (np.array([lo[0], a, lo[2]]), np.array([hi[0], b, hi[2]])); v = w.full['v']
    def tight(a, b): q = v[(v[:, 1] >= a) & (v[:, 1] <= b)]; return np.array([-q[:, 0].max(), a, q[:, 2].min()]), np.array([-q[:, 0].min(), b, q[:, 2].max()])
    out.append(look.label(look.view([K], tight(*near), (.55, .3, 1), res=(620, H), spp=spp), 'near clay')); out.append(look.label(look.view([M], tight(*near), (.55, .3, 1), res=(620, H), spp=spp * 2), 'near')); out.append(look.label(look.view([M], tight(hi[1] - (near[1] - near[0]), hi[1]), (-.5, .2, 1), res=(420, H), spp=spp * 2), 'far end')); out.append(look.label(look.view([M], tight(*near), (-.7, .35, -.8), res=(620, H), light='torch', spp=spp * 2), 'torch, other side')); return np.hstack(out)


def line(names, H=640, spp=28, zone={}):
    """Several weapons under one another: whole, hilt or head in clay, the same textured, other end."""
    import look, smith; out = []
    for n in names:
        w = forge(n, 1024, 24); v = w.full['v'] * (-1, 1, 1); lo, hi = v.min(0), v.max(0); T = hi[1] - lo[1]; K, M = look.mesh(w.lod[0], look.CLAY), look.mesh(w.lod[0], look.skin(w.maps)); a = (lo[1], lo[1] + .34 * T) if T < 1.12 else (lo[1], lo[1] + .27 * T); b = (hi[1] - .36 * T, hi[1]) if T < 1.12 else (hi[1] - .24 * T, hi[1]); o = smith.ARMS[n]; a, b = o.get('near', a), o.get('far', b)
        def box(q): z = v[(v[:, 1] >= q[0]) & (v[:, 1] <= q[1])]; return np.r_[z[:, 0].min(), q[0], z[:, 2].min()], np.r_[z[:, 0].max(), q[1], z[:, 2].max()]
        W = int(np.clip(H * ((hi[0] - lo[0]) + (hi[2] - lo[2]) * .4) / T * 1.1, 150, 420)); out.append(np.hstack([look.label(look.view([M], (lo, hi), (.4, .1, 1), res=(W, H), spp=spp), n), look.view([K], box(a), (.55, .3, 1), res=(430, H), spp=spp), look.view([M], box(a), (.55, .3, 1), res=(430, H), spp=spp * 2), look.view([M], box(a), (-1, .12, .25), res=(260, H), spp=spp), look.view([M], box(b), (-.45, .2, 1), res=(330, H), spp=spp * 2)]))
    W = max(o.shape[1] for o in out); return np.vstack([np.pad(o, ((0, 6), (0, W - o.shape[1]), (0, 0)), constant_values=90) for o in out])


if __name__ == '__main__':
    os.makedirs('/tmp/forge', exist_ok=True)
    if sys.argv[1] == 'line': cv2.imwrite('/tmp/forge/' + sys.argv[2] + '.png', line(sys.argv[3:])); sys.exit()
    for a in sys.argv[1:]:
        w = forge(a); t = time.time(); cv2.imwrite(f'/tmp/forge/{a}.png', sheet(w)); print('pictures', round(time.time() - t, 1))
