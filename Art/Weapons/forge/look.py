"""Pictures to judge by, traced on the processor (Mitsuba): clay, textured, close, in the hand, and in dungeon light."""
import os, numpy as np, cv2, mitsuba as mi
mi.set_variant('llvm_ad_rgb'); from mitsuba import ScalarTransform4f as T


try: import pyoidn as CLEAN       # takes the grain out, so fewer rays do
except ImportError: CLEAN = None
LIT = {}        # meshes that shine: the shining is taken as its own picture and laid over
def _bmp(im, raw):
    return {'type': 'bitmap', 'bitmap': mi.Bitmap(np.ascontiguousarray(im.astype(np.float32))), 'raw': True, 'filter_type': 'bilinear'}


def mesh(m, bsdf, flipx=True):
    """Model space is left-handed as Unity's is; the picture is taken in the file's mirrored, right-handed space, which is what the player sees."""
    v, n, f = m['v'].astype(np.float32).copy(), m['n'].astype(np.float32).copy(), m['f']
    if flipx: v[:, 0] *= -1; n[:, 0] *= -1; f = f[:, ::-1]
    q = mi.Mesh('w', len(v), len(f), has_vertex_normals=True, has_vertex_texcoords=True, props=_props(bsdf)); p = mi.traverse(q)
    t = m['t'].astype(np.float32)
    p['vertex_positions'] = v.ravel(); p['vertex_normals'] = n.ravel(); p['vertex_texcoords'] = t.ravel(); p['faces'] = f.astype(np.uint32).ravel(); p.update()
    if 'glow' in bsdf: LIT[id(q)] = (q, mesh(m, {'type': 'diffuse', 'reflectance': {'type': 'rgb', 'value': 0.}, 'glow_': bsdf['glow']}, flipx))
    return q


def _props(bsdf):
    p = mi.Properties(); g = bsdf.get('glow'); p['mesh_bsdf'] = mi.load_dict({k: v for k, v in bsdf.items() if k not in ('glow', 'glow_')})
    if 'glow_' in bsdf: p['mesh_emitter'] = mi.load_dict(bsdf['glow_'])
    return p


def skin(maps, res=None):
    r = lambda x: (cv2.resize(x, (res, res), interpolation=cv2.INTER_AREA) if res and res != x.shape[0] else x)[::-1]
    ts = r(maps['ts']) * .5 + .5; ao = r(maps['ao'])[..., None]; col = r(maps['col']) * (.35 + .65 * ao); g = lambda x: np.repeat(r(x)[..., None], 1, 2)
    b = {'type': 'principled', 'base_color': _bmp(col, 1), 'roughness': _bmp(np.clip(g(maps['rough']), .08, 1), 1), 'metallic': _bmp(g(maps['metal']), 1), 'specular': .5}
    glow = {'glow': {'type': 'area', 'radiance': _bmp(r(maps['glow']) * 1.6, 1)}} if 'glow' in maps and maps['glow'].max() > .02 else {}
    return {**glow, 'type': 'twosided', 'b': {'type': 'normalmap', 'normalmap': _bmp(ts, 1), 'b': b}}


CLAY = {'type': 'twosided', 'b': {'type': 'principled', 'base_color': {'type': 'rgb', 'value': [.22, .215, .21]}, 'roughness': .5, 'specular': .4}}


def lights(kind, c, r):
    """c: centre, r: half the size of what is looked at. Lamps are cards around it."""
    c = np.asarray(c, float); out = {}
    def card(n, d, w, h, rgb, dist=2.6):
        p = c + np.array(d, float) / np.linalg.norm(d) * r * dist; out[n] = {'type': 'rectangle', 'to_world': T().look_at(origin=p.tolist(), target=c.tolist(), up=[0, 1, .01]) @ T().scale([w * r, h * r, 1]), 'e': {'type': 'area', 'radiance': {'type': 'rgb', 'value': list(rgb)}}}
    if kind == 'studio':
        card('key', (-.8, .75, 1.), .7, 1.1, (6.2, 5.9, 5.5)); card('fill', (1., .1, .8), .9, 1.4, (1.5, 1.7, 2.0)); card('rim', (.7, .5, -1.), .5, 1.4, (6, 6.5, 7.4)); card('strip', (-1., -.2, -.35), .25, 1.6, (6, 5.6, 5)); out['sky'] = {'type': 'constant', 'radiance': {'type': 'rgb', 'value': [.16, .17, .19]}}
    elif kind == 'neutral':
        card('key', (-.5, .9, 1.), 1.6, 1.6, (2.6, 2.6, 2.6)); card('b', (.9, .3, .6), 1.2, 1.6, (.9, .9, .9)); out['sky'] = {'type': 'constant', 'radiance': {'type': 'rgb', 'value': [.42, .42, .42]}}
    else:       # a torch to one side, moonlit stone behind
        card('torch', (-1., .35, .8), .35, .5, (46, 21, 7)); card('cold', (.9, .8, -.9), .6, 1., (2.2, 3., 4.6)); out['sky'] = {'type': 'constant', 'radiance': {'type': 'rgb', 'value': [.022, .024, .030]}}
    return out


def shot(meshes, eye, at, up=(0, 1, 0), fov=24, res=(700, 900), light='studio', spp=48, back=(.055, .058, .064), size=None, extra=None, floor=None, expose=1., clear=False):
    r = size or .5; sc = {'type': 'scene', 'integrator': {'type': 'path', 'max_depth': 5, 'hide_emitters': True}, 'sensor': {'type': 'perspective', 'fov': fov, 'fov_axis': 'larger', 'to_world': T().look_at(origin=list(map(float, eye)), target=list(map(float, at)), up=list(map(float, up))), 'film': {'type': 'hdrfilm', 'width': res[0], 'height': res[1], 'pixel_format': 'rgba', 'rfilter': {'type': 'box' if CLEAN else 'gaussian'}}, 'sampler': {'type': 'independent', 'sample_count': spp}}, **lights(light, at, r)}
    for i, m in enumerate(meshes): sc[f'm{i}'] = m
    sc.update(extra or {}); spp = max(12, spp // 3) if CLEAN else spp; im = np.array(mi.render(mi.load_dict(sc), spp=spp))
    if CLEAN: im[..., :3] = CLEAN.denoise(np.ascontiguousarray(np.clip(np.nan_to_num(im[..., :3]), 0, 40), np.float32), hdr=True)
    a = np.clip(im[..., 3:], 0, 1); rgb = im[..., :3]
    lit = [LIT[id(m)][1] if id(m) in LIT else m for m in meshes]
    if any(id(m) in LIT for m in meshes): g = {k: sc[k] for k in ('type', 'sensor')}; g['integrator'] = {'type': 'path', 'max_depth': 1}; g.update({f'm{i}': m for i, m in enumerate(lit)}); e = np.nan_to_num(np.array(mi.render(mi.load_dict(g), spp=max(16, spp // 3)))[..., :3]); rgb = rgb + e + .5 * cv2.GaussianBlur(e, (0, 0), res[1] / 160) + .28 * cv2.GaussianBlur(e, (0, 0), res[1] / 40)
    if clear: a, back = np.maximum(a, np.clip(rgb.max(2, keepdims=True) * 1.6, 0, 1) * (a < 1)), (0, 0, 0)
    rgb = np.nan_to_num(rgb); lum = rgb.max(2, keepdims=True); rgb = rgb * np.minimum(1, 14 / np.maximum(lum, 1e-6)); yy = np.linspace(1.25, .75, res[1])[:, None, None]; rgb = (rgb + np.array(back) * yy * (1 - a)) * expose
    rgb = np.clip((rgb * (2.51 * rgb + .03)) / (rgb * (2.43 * rgb + .59) + .14), 0, 1); rgb = np.where(rgb <= .0031308, rgb * 12.92, 1.055 * np.maximum(rgb, 1e-9) ** (1 / 2.4) - .055); u8 = (rgb * 255).astype(np.uint8)[..., ::-1]
    return np.dstack([u8, (np.clip(a[..., 0], 0, 1) * 255).astype(np.uint8)]) if clear else np.ascontiguousarray(u8)


def view(meshes, box, d, pad=1.08, fov=14, res=(700, 900), up=(0, 1, 0), **kw):
    """Looks from direction d at the box (min, max), as near as fits."""
    lo, hi = map(np.asarray, box); c = (lo + hi) / 2; d = np.asarray(d, float); d /= np.linalg.norm(d); u = np.asarray(up, float); x = np.cross(u, d); x /= np.linalg.norm(x); y = np.cross(d, x); k = np.array([[i, j, l] for i in (lo[0], hi[0]) for j in (lo[1], hi[1]) for l in (lo[2], hi[2])]) - c; w, h, z = np.ptp(k @ x), np.ptp(k @ y), np.ptp(k @ d); t = np.tan(np.radians(fov / 2)); big = max(res); dist = max(w / (t * res[0] / big), h / (t * res[1] / big)) / 2 * pad + z / 2; return shot(meshes, c + d * dist, c, up=up, fov=fov, res=res, size=max(w, h) / 2, **kw)


def denoise(im, k=3): return cv2.fastNlMeansDenoisingColored(im, None, k, k, 3, 9)
def label(im, text): cv2.rectangle(im, (0, 0), (12 + 11 * len(text), 30), (20, 20, 20), -1); cv2.putText(im, text, (8, 21), cv2.FONT_HERSHEY_SIMPLEX, .58, (235, 235, 235), 1, cv2.LINE_AA); return im
