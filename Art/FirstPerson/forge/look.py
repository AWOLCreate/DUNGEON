"""Pictures to judge by, traced on the processor with Mitsuba: plain gray and painted, in the poses of the game, from outside and from the player's eye."""
import os, numpy as np, cv2, mitsuba as mi
mi.set_variant('llvm_ad_rgb'); from mitsuba import ScalarTransform4f as T
import pyoidn
def bmp(im, near=False): return {'type': 'bitmap', 'bitmap': mi.Bitmap(np.ascontiguousarray(im.astype(np.float32))), 'raw': True, 'filter_type': 'nearest' if near else 'bilinear'}
def clay(rgb=(.24, .235, .23), rough=.48): return {'type': 'twosided', 'b': {'type': 'principled', 'base_color': {'type': 'rgb', 'value': list(rgb)}, 'roughness': rough, 'specular': .45}}
lin = lambda c: np.where(c <= .04045, c / 12.92, ((c + .055) / 1.055) ** 2.4)
def painted(maps, tint=(1, 1, 1), gray=False):
    """maps: Color (sRGB), Normal (0..1), Mask (metal, ao, 0, smooth), top row first, as the files are. gray: the same relief without its colours"""
    f = lambda x: x[::-1]; no = maps['Normal'][..., :3]; ma = maps['Mask']; two = lambda a: np.repeat(f(a)[..., None], 1, 2)
    if gray: b = {'type': 'principled', 'base_color': {'type': 'rgb', 'value': [.24, .235, .23]}, 'roughness': .48, 'specular': .45}
    else: col = lin(maps['Color'][..., :3]) * lin(np.array(tint, float)) * (.45 + .55 * ma[..., 1:2]); b = {'type': 'principled', 'base_color': bmp(f(col)), 'roughness': bmp(two(np.clip((1 - ma[..., 3]) ** 1.0, .12, 1))), 'metallic': bmp(two(ma[..., 0])), 'specular': .5}
    return {'type': 'twosided', 'b': {'type': 'normalmap', 'normalmap': bmp(f(no)), 'b': b}}
def mesh(v, n, t, f, bsdf):
    """mm in the arm's own (left-handed) axes: x is turned round for the picture, which is what the player sees"""
    v = np.array(v, np.float32) * [-1, 1, 1]; n = np.array(n, np.float32) * [-1, 1, 1]; f = np.asarray(f)[:, ::-1]; g = np.cross(v[f[:, 1]] - v[f[:, 0]], v[f[:, 2]] - v[f[:, 0]]); 
    if (g * n[f].sum(1)).sum() < 0: f = f[:, ::-1]
    p = mi.Properties(); p['mesh_bsdf'] = mi.load_dict(bsdf); q = mi.Mesh('w', len(v), len(f), has_vertex_normals=True, has_vertex_texcoords=True, props=p); m = mi.traverse(q); m['vertex_positions'] = v.astype(np.float32).ravel(); m['vertex_normals'] = n.astype(np.float32).ravel(); m['vertex_texcoords'] = np.asarray(t, np.float32).ravel(); m['faces'] = f.astype(np.uint32).ravel(); m.update(); return q
def rod(a, b, r, col=(.03, .035, .05), rough=.5): a, b = [np.array(q, float) * [-1, 1, 1] for q in (a, b)]; return {'type': 'cylinder', 'p0': a.tolist(), 'p1': b.tolist(), 'radius': float(r), 'bsdf': {'type': 'twosided', 'b': {'type': 'principled', 'base_color': {'type': 'rgb', 'value': list(col)}, 'roughness': rough}}}
def lights(kind, c, r, F):
    out = {}; right, up, back = F
    def card(n, d, w, h, rgb, dist=2.8): p = c + (right * d[0] + up * d[1] + back * d[2]) / np.linalg.norm(d) * r * dist; out[n] = {'type': 'rectangle', 'to_world': T().look_at(origin=p.tolist(), target=c.tolist(), up=(up + .01 * right).tolist()) @ T().scale([w * r, h * r, 1]), 'e': {'type': 'area', 'radiance': {'type': 'rgb', 'value': list(rgb)}}}
    sky = lambda v: out.__setitem__('sky', {'type': 'constant', 'radiance': {'type': 'rgb', 'value': v}})
    if kind == 'studio': card('key', (-.75, .8, .7), .7, 1., (6.4, 6.1, 5.7)); card('fill', (1., -.1, .8), 1., 1.4, (1.1, 1.25, 1.5)); card('rim', (.8, .5, -.9), .5, 1.4, (6., 6.6, 7.6)); sky([.17, .18, .2])
    elif kind == 'neutral': card('key', (-.5, .9, .9), 1.5, 1.5, (2.7, 2.7, 2.7)); card('b', (.9, .3, .6), 1.2, 1.6, (.9, .9, .9)); sky([.4, .4, .4])
    else: card('torch', (-1., .35, .7), .35, .5, (48, 22, 8)); card('cold', (.9, .8, -.9), .6, 1., (2.4, 3.2, 4.8)); sky([.025, .028, .034])
    return out
def shoot(ms, at, frm, up=(0, 0, 1), size=200, res=(640, 520), fov=12, light='studio', spp=20, back=(.075, .08, .09), eye=None, expose=1.):
    """at, frm (direction the camera is in), up: arm axes; size: mm across the picture's width. eye: a place instead of a direction."""
    fl = lambda a: np.array(a, float) * [-1, 1, 1]; at = fl(at); up = fl(up)
    if eye is None: d = fl(frm); d /= np.linalg.norm(d); dist = size / 2 / np.tan(np.radians(fov / 2)); o = at + d * dist
    else: o = fl(eye); d = o - at; dist = np.linalg.norm(d); d /= dist; size = 2 * dist * np.tan(np.radians(fov / 2))
    r = np.cross(up, d); r /= np.linalg.norm(r); u = np.cross(d, r)
    sc = {'type': 'scene', 'integrator': {'type': 'path', 'max_depth': 5, 'hide_emitters': True}, 'sensor': {'type': 'perspective', 'fov': fov, 'fov_axis': 'x', 'near_clip': 10., 'far_clip': 1e5, 'to_world': T().look_at(origin=o.tolist(), target=at.tolist(), up=u.tolist()), 'film': {'type': 'hdrfilm', 'width': res[0], 'height': res[1], 'pixel_format': 'rgba', 'rfilter': {'type': 'box'}}, 'sampler': {'type': 'independent', 'sample_count': spp}}, **lights(light, at, size / 2, (r, u, d))}
    for i, m in enumerate(ms): sc['m%d' % i] = m
    im = np.array(mi.render(mi.load_dict(sc), spp=spp)); rgb = pyoidn.denoise(np.ascontiguousarray(np.clip(np.nan_to_num(im[..., :3]), 0, 30), np.float32), hdr=True) if hasattr(pyoidn, 'denoise') else im[..., :3]; a = np.clip(im[..., 3:], 0, 1); yy = np.linspace(1.3, .7, res[1])[:, None, None]; rgb = (np.nan_to_num(rgb) + np.array(back) * yy * (1 - a)) * expose
    rgb = np.clip(rgb * (2.51 * rgb + .03) / (rgb * (2.43 * rgb + .59) + .14), 0, 1); rgb = np.where(rgb <= .0031308, rgb * 12.92, 1.055 * np.maximum(rgb, 1e-9) ** (1 / 2.4) - .055); return np.ascontiguousarray((rgb * 255).astype(np.uint8)[..., ::-1])
def label(im, s): cv2.putText(im, s, (10, 22), cv2.FONT_HERSHEY_SIMPLEX, .55, (0, 0, 0), 3, cv2.LINE_AA); cv2.putText(im, s, (10, 22), cv2.FONT_HERSHEY_SIMPLEX, .55, (240, 240, 240), 1, cv2.LINE_AA); return im
def sheet(ims, cols, path):
    while len(ims) % cols: ims.append(np.zeros_like(ims[0]))
    cv2.imwrite(path, np.concatenate([np.concatenate(ims[i:i + cols], 1) for i in range(0, len(ims), cols)], 0), [cv2.IMWRITE_JPEG_QUALITY, 90]); return path
