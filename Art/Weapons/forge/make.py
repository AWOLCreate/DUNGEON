"""python3 make.py <arms module> [quick]  ->  /tmp/forge/<name>.png and a pickled model for the exporter."""
import sys, os, importlib, time, pickle, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); from forge import *


def forge(mod, size=2048, rays=40, res=None):
    m = importlib.import_module('arms.' + mod) if isinstance(mod, str) else mod; name = ''.join(x.title() for x in mod.split('_')); w = Weapon(name, size); t = time.time(); m.build(w); w.unfold(); w.bake(m.mats, res=res, rays=rays); w.levels(); print(name, len(w.parts), 'parts', f"{w.scale:.0f} texels/m fill {w.maps['hit'].mean():.2f} LOD0 {len(w.lod[0]['f'])} LOD1 {len(w.lod[1]['f'])} box {w.full['v'].min(0).round(3)} {w.full['v'].max(0).round(3)} {time.time() - t:.1f}s", flush=True); return w


def sheet(w, near=None, spp=40, tex=None):
    """Whole, turned, clay, side, hilt close-up clay and textured, far end, torchlight."""
    import look; box = w.full['v'].min(0) * (1, 1, 1), w.full['v'].max(0); lo, hi = box; lo, hi = np.array([-hi[0], lo[1], lo[2]]), np.array([-lo[0], hi[1], hi[2]]); sk = look.skin(w.maps); M, K = look.mesh(w.lod[0], sk), look.mesh(w.lod[0], look.CLAY); tall = hi[1] - lo[1]; near = near or (lo[1], lo[1] + tall * .32); out = []; H = 900
    asp = lambda d: max(230, min(620, int(H * (abs(d[2]) * (hi[0] - lo[0]) + abs(d[0]) * (hi[2] - lo[2]) + .04 * tall) / tall)))
    for d, m, t in (((0, 0, 1), K, 'clay'), ((1, 0, .02), K, 'side'), ((.0, .0, 1), M, 'front'), ((.75, .15, 1), M, 'turned')):
        out.append(look.label(look.view([m], (lo, hi), d, res=(asp(d), H), spp=spp), t))
    zone = lambda a, b: (np.array([lo[0], a, lo[2]]), np.array([hi[0], b, hi[2]])); v = w.full['v']
    def tight(a, b): q = v[(v[:, 1] >= a) & (v[:, 1] <= b)]; return np.array([-q[:, 0].max(), a, q[:, 2].min()]), np.array([-q[:, 0].min(), b, q[:, 2].max()])
    out.append(look.label(look.view([K], tight(*near), (.55, .3, 1), res=(620, H), spp=spp), 'near clay')); out.append(look.label(look.view([M], tight(*near), (.55, .3, 1), res=(620, H), spp=spp * 2), 'near')); out.append(look.label(look.view([M], tight(hi[1] - (near[1] - near[0]), hi[1]), (-.5, .2, 1), res=(420, H), spp=spp * 2), 'far end')); out.append(look.label(look.view([M], tight(*near), (-.7, .35, -.8), res=(620, H), light='torch', spp=spp * 2), 'torch, other side')); return np.hstack(out)


if __name__ == '__main__':
    os.makedirs('/tmp/forge', exist_ok=True)
    for a in sys.argv[1:]:
        w = forge(a); t = time.time(); cv2.imwrite(f'/tmp/forge/{a}.png', sheet(w)); print('pictures', round(time.time() - t, 1))
