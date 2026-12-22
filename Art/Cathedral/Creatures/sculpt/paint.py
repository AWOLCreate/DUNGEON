# Surfaces for the sculpts (fine enough that Cycles can read edges and hollows straight off the clay), and the picture
# finishing: haze, glow, a little of the brush.
import bpy, sys, os
sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
from skins import N, rgb
import numpy as np


def _m(name): return bpy.data.materials.get(name) or bpy.data.materials.new(name)


class S(N):
    def attr(s, k): n = s.new('ShaderNodeAttribute'); n.attribute_name = k; return n.outputs['Fac']
    def ridge(s, lo=.5, hi=.6): return s.step(s.geo.outputs['Pointiness'], lo, hi)
    def out(s, color, rough=.5, metal=0., height=None, coat=0., glow=None, power=1., sss=0., alpha=None, spec=None):
        b = s.new('ShaderNodeBsdfPrincipled'); o = s.new('ShaderNodeOutputMaterial'); s.put(b.inputs['Base Color'], color); s.put(b.inputs['Roughness'], rough); s.put(b.inputs['Metallic'], metal); s.put(b.inputs['Coat Weight'], coat); b.inputs['Coat Roughness'].default_value = .24; b.inputs['Specular IOR Level'].default_value = .38
        if height is not None: k = s.new('ShaderNodeBump'); k.inputs['Strength'].default_value = 1; k.inputs['Distance'].default_value = 1; s.put(k.inputs['Height'], height); s.t.links.new(k.outputs[0], b.inputs['Normal'])
        if glow is not None: s.put(b.inputs['Emission Color'], glow); s.put(b.inputs['Emission Strength'], power)
        if sss: b.inputs['Subsurface Weight'].default_value = sss; b.inputs['Subsurface Radius'].default_value = (.12, .05, .03)
        if alpha is not None: s.put(b.inputs['Alpha'], alpha)
        s.t.links.new(b.outputs[0], o.inputs[0]); return b


# ---- Clay is painted point by point (clay.colour): cheap to render, and the light and dark are placed on purpose ----------------
def _c(h): return np.array(rgb(h)[:3], np.float32)
def blend(a, b, t): return a + (b - a) * np.asarray(t, np.float32)[:, None]
def ramp(x, *stops):
    x = np.asarray(x, np.float32); out = np.empty((len(x), 3), np.float32); ps = [s[0] for s in stops]; cs = np.array([_c(s[1]) for s in stops])
    for k in range(3): out[:, k] = np.interp(x, ps, cs[:, k])
    return out


def shell(deep='140602', dark='571806', mid='c04408', hot='ff8a1f', bone='ffd9a0', crust=1.0, wet=.40, gold=0):
    # Black in the hollows, burnt in the flats, bright only where it is worn: value first, orange second.
    from clay import fbm, cells, smooth
    def go(m):
        v, n = m['v'], m['n']; ao, cv, cm = m['ao'], m['cv'], m['cm']; big = fbm(v, .8, 6, .55); mott = fbm(v + 3, 3.1, 6, .6); fine = fbm(v, 19, 4, .6); f1, _ = cells(v, 6.5)
        c = ramp(.52 + .50 * big + .22 * mott + .10 * fine, (.16, dark), (.46, mid), (.80, hot)); c = blend(c, _c(dark), smooth(f1, .40, .10) * .5 * smooth(fbm(v + 9, 1.2, 3), -.2, .3)); c = blend(c, _c(deep), smooth(fine, .1, .5) * .22)
        c = blend(c, _c(hot), smooth(cm, .16, .75) * .72); c = blend(c, _c(deep), smooth(-cm, .06, .42) * .86); c = blend(c, _c(deep), (1 - smooth(ao, .06, .66)) * .88)
        c = blend(c, _c(bone), smooth(cv, .13, .34) * smooth(ao, .35, .8) * .58); c = blend(c, _c(deep), smooth(-cv, .07, .26) * .62)
        up = n[:, 2]; moss = smooth(.26 * up + .66 * fbm(v + 21, 1.1, 8, .60) + .20 * (1 - ao), .30, .46) * crust; c = blend(c, ramp(.5 + fbm(v, 8, 5, .6), (.2, '141c15'), (.8, '4b5c40')), moss * .72)
        lime = smooth(fbm(v + 40, 1.5, 8, .66), .25, .32) * crust * smooth(ao, .2, .6); c = blend(c, ramp(.5 + fbm(v, 15, 4, .6), (.2, '6f6a58'), (.8, 'd4ccb2')), lime * .72); c = blend(c, _c(deep), smooth(-cv, .08, .26) * lime * .8)
        if 'mask' in m['paint']:
            k = m['paint']['mask']; q = ramp(.5 + .7 * fbm(v, 2.6, 6, .55), (.2, 'a8683a'), (.6, 'e2b27a'), (.9, 'f6dcb0')); q = blend(q, _c('ff8a1f'), smooth(cm, .2, .8) * .30); q = blend(q, _c('3a1408'), np.clip(smooth(-cm, .05, .38) + (1 - smooth(ao, .15, .75)) * .9, 0, 1) * .92); q = blend(q, _c('fff0d2'), smooth(cv, .10, .30) * .45); c = blend(c, q, k * .92); moss = moss * (1 - k * .8); lime = lime * (1 - k)
        tip = m['paint'].get('tip', np.zeros(len(v), np.float32)); c = blend(c, ramp(.5 + fbm(v, 7, 5), (.2, '070505'), (.85, '3a2a20')), tip); r = np.clip(wet + .34 * mott + .45 * np.maximum(moss, lime) - .12 * smooth(cv, .03, .12), .16, .95) * (1 - tip) + .24 * tip
        return c, r, 0.
    return go


def simple(a, b, scale=5, rough=.5, metal=0., edge=None, dirt='0a0705', edge_at=.55, rust=None):
    from clay import fbm, smooth
    def go(m):
        v = m['v']; g = .5 + fbm(v, scale, 7, .6); c = ramp(g, (.2, a), (.8, b)); k = np.full(len(v), metal, np.float32); r = np.full(len(v), rough, np.float32) + .18 * (g - .5)
        if rust: t = smooth(fbm(v + 5, scale * .6, 7, .62), .0, .22); c = blend(c, _c(rust), t); k *= 1 - .75 * t; r += .3 * t
        if edge: e = smooth(m['cv'], .09, .30) * edge_at + smooth(m['cm'], .25, .9) * edge_at * .55; c = blend(c, _c(edge), np.clip(e, 0, 1)); r -= .1 * np.clip(e, 0, 1)
        d = np.maximum(1 - smooth(m['ao'], .05, .62), smooth(-m['cm'], .06, .45)); return blend(c, _c(dirt), d * .9), np.clip(r + .15 * d, .05, 1), k
    return go


RECIPES = dict(Shell=shell(), ShellPale=shell('140b07', '4a2c1a', '9a6438', 'dcae76', 'f7e4c0', .35, .42), Toe=shell('070404', '1c0a05', '5e220c', 'b9571c', 'f0c08a', .35, .30), Flesh=simple('3d1216', '9a4a38', 4, .34, edge='c9805e', dirt='14060a'), Crust=simple('2c1b10', '7d5c38', 5, .72, edge='d9bd84', dirt='0b0704', edge_at=.8), Gold=simple('7a4c12', 'c98d2c', 4, .30, 1., 'ffdc92', '1a0e04', .75),
               Coral=simple('4a1210', 'ab392c', 9, .6, edge='f2ad94'), Barnacle=simple('5b5748', 'cbc2aa', 8, .75, edge='efe8d4', dirt='0c0c09'), Weed=simple('0c160d', '35512b', 5, .3), Stone=simple('46514d', '8f978d', 2, .6, edge='dfe2d6', dirt='0a1010'), Wax=simple('c0ad7e', 'f1e5c4', 4, .38, dirt='4a3518'), Iron=simple('121416', '2f3438', 4, .42, .9, '8a9298', '040405', .55, '4a2412'), Bronze=simple('1f4b44', '6fa696', 4, .6, .35, 'd9a552', '070d0c', .8), Skin=None, Bone=simple('8f7f60', 'e2d4b2', 5, .5, edge='fff4da', dirt='1c130a'))


def all_():
    # The one shader clay wears, under each material's name, and the few things that need their own.
    for k in RECIPES:
        n = S(_m(k)); a = n.new('ShaderNodeAttribute'); a.attribute_name = 'Col'; n.out(a.outputs['Color'], n.attr('Rgh'), n.attr('Met'), n.sum((n.noise(48, 3, .6), .0022)) if k not in ('Gold',) else n.sum((n.noise(60, 2), .0008)), .18 if k in ('Shell', 'ShellPale', 'Toe', 'Flesh') else 0., sss=.35 if k == 'Wax' else .12 if k in ('Flesh', 'Skin') else 0.)
    n = S(_m('Flame')); z = n.new('ShaderNodeLayerWeight'); z.inputs[0].default_value = .35; n.out('ff9a3c', 1., glow=n.ramp(z.outputs['Facing'], (.0, 'ffd9a0'), (.6, 'ff8a24'), (1., 'c23c08')), power=16.)
    n = S(_m('Eye')); z = n.new('ShaderNodeLayerWeight'); z.inputs[0].default_value = .5; n.out('020404', .06, 0., None, 1., n.ramp(z.outputs['Facing'], (.0, 'd8fff4'), (.16, '4dffd8'), (.38, '0a5a4c'), (.6, '000000')), 9.)


def glass(name, col, power=2.2):
    n = S(_m(name)); g = n.noise(3, 6, .6, .6); c = n.mix(n.ramp(g, (.25, .55), (.7, 0.)), col, '000000'); n.out(c, .12, 0., n.sum((g, .02)), .5, c, power); return name


def cloth(name='Vestment', a='2a0716', b='6d1535', gold='d6a040', bands=((.0, .055), (.075, .085)), motif=True):
    # An altar frontal: heavy stuff, a gold orphrey round the edge and small crosses woven in. Needs a UV map in metres, edges at 0 and at (w,h).
    n = S(_m(name)); uv = n.new('ShaderNodeUVMap'); sep = n.new('ShaderNodeSeparateXYZ'); n.put(sep.inputs[0], uv.outputs[0]); u, v = sep.outputs[0], sep.outputs[1]; edge = n.attr('hem')
    col = n.ramp(n.noise(4, 7, .7), (.3, a), (.7, b)); fold = n.do('SUBTRACT', 1, n.shade(.25, 8)); g = None
    for p, q in bands: k = n.do('MULTIPLY', n.do('GREATER_THAN', edge, p), n.do('LESS_THAN', edge, q)); g = k if g is None else n.do('MAXIMUM', g, k)
    if motif:
        fu, fv = n.do('SUBTRACT', n.do('FRACT', n.do('MULTIPLY', u, 2.6)), .5), n.do('SUBTRACT', n.do('FRACT', n.do('MULTIPLY', v, 2.6)), .5); au, av = n.do('ABSOLUTE', fu), n.do('ABSOLUTE', fv)
        cross = n.do('MAXIMUM', n.do('MULTIPLY', n.do('LESS_THAN', au, .035), n.do('LESS_THAN', av, .16)), n.do('MULTIPLY', n.do('LESS_THAN', av, .035), n.do('LESS_THAN', au, .11))); dia = n.do('ADD', au, av); ring = n.do('MULTIPLY', n.do('GREATER_THAN', dia, .25), n.do('LESS_THAN', dia, .285)); g = n.do('MAXIMUM', g, n.do('MULTIPLY', n.do('MAXIMUM', cross, ring), n.do('GREATER_THAN', edge, .13)))
    worn = n.step(n.noise(9, 7, .72), .60, .44); g = n.do('MULTIPLY', g, worn); col = n.mix(g, col, n.ramp(n.noise(30, 4), (.3, '7a4d14'), (.7, gold))); col = n.mix(n.do('MULTIPLY', fold, .8), col, '060206')
    n.out(col, n.mix(g, .82, .38), n.do('MULTIPLY', g, .85), n.sum((n.do('MULTIPLY', n.wave(60, 'X', .5), n.wave(60, 'Z', .5)), .0014), (g, .004), (n.noise(12, 6), .004))); return name


# ---- Finishing -------------------------------------------------------------------------------------------------------------
def develop(rgb_, depth, out, haze=((.05, .10, .11), 14, 60, .85), glow=.55, brush=2, grade=((.92, 1.0, 1.05), (1.06, 1.0, .92)), vignette=.42, grain=.012, expose=1.0, rays=None):
    # rgb_: linear light. depth: metres. Haze by distance, bloom from what is bright, a filmic curve, a brush, a vignette.
    import cv2
    x = np.clip(rgb_.astype(np.float32) * expose, 0, 60); h, w = x.shape[:2]; col, a, b, k = haze; f = np.clip((depth - a) / (b - a), 0, 1) ** .8 * k; f = cv2.GaussianBlur(f.astype(np.float32), (0, 0), 1.2)[..., None]; x = x * (1 - f) + np.array(col[::1], np.float32) * f
    hot = np.minimum(np.maximum(x - .9, 0), 12); small = cv2.resize(hot, (w // 4, h // 4), interpolation=cv2.INTER_AREA); b1 = cv2.GaussianBlur(small, (0, 0), w / 400); b2 = cv2.GaussianBlur(small, (0, 0), w / 90); b3 = cv2.GaussianBlur(small, (0, 0), w / 28); x = x + glow * cv2.resize(.5 * b1 + .35 * b2 + .25 * b3, (w, h), interpolation=cv2.INTER_LINEAR)
    if rays:
        sx, sy, k, reach = rays; q = 2; src = cv2.resize(np.minimum(np.maximum(x - .55, 0), 4) * (depth[..., None] > b * .28), (w // q, h // q), interpolation=cv2.INTER_AREA).astype(np.float32); c0 = (sx * w / q, sy * h / q); acc = np.zeros_like(src); cur = src
        for i in range(40): M_ = cv2.getRotationMatrix2D(c0, 0, 1 + reach * (i + 1) / 40); acc += cv2.warpAffine(src, M_, (w // q, h // q), flags=cv2.INTER_LINEAR) * (1 - i / 40) ** 1.5
        x = x + k * cv2.resize(cv2.GaussianBlur(acc / 40, (0, 0), w / 500), (w, h), interpolation=cv2.INTER_LINEAR)
    y = np.clip((x * (2.51 * x + .03)) / (x * (2.43 * x + .59) + .14), 0, 1); y = np.where(y <= .0031308, y * 12.92, 1.055 * np.power(np.maximum(y, 1e-6), 1 / 2.4) - .055)
    lum = y.mean(2, keepdims=True); y = y * (np.array(grade[0], np.float32) * (1 - lum) + np.array(grade[1], np.float32) * lum)
    im = (np.clip(y, 0, 1) * 255).astype(np.uint8)
    if brush: im = kuwahara(im, brush)
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32); d = np.sqrt(((xx / w - .5) * 1.1) ** 2 + ((yy / h - .5) * 1.0) ** 2); v = 1 - vignette * np.clip((d - .28) / .5, 0, 1) ** 1.6; g = np.random.default_rng(1).normal(0, grain * 255, (h, w, 1)).astype(np.float32); im = np.clip(im.astype(np.float32) * v[..., None] + g, 0, 255).astype(np.uint8)
    cv2.imwrite(out, im[..., ::-1]); return im


def kuwahara(im, r=3):
    # Each pixel takes the calmest of the four corners round it: edges stay, noise turns to strokes. Half strength over the original.
    import cv2
    x = im.astype(np.float32); k = r + 1; m = cv2.boxFilter(x, -1, (k, k), anchor=(0, 0)); s = cv2.boxFilter(x * x, -1, (k, k), anchor=(0, 0)); var = np.maximum(s - m * m, 0).sum(2); best = None
    for dx, dy in ((0, 0), (-r, 0), (0, -r), (-r, -r)):
        T = np.float32([[1, 0, -dx], [0, 1, -dy]]); mm = cv2.warpAffine(m, T, (x.shape[1], x.shape[0]), borderMode=cv2.BORDER_REPLICATE); vv = cv2.warpAffine(var, T, (x.shape[1], x.shape[0]), borderMode=cv2.BORDER_REPLICATE)
        if best is None: best, bv = mm.copy(), vv.copy()
        else: q = vv < bv; best[q] = mm[q]; bv[q] = vv[q]
    return np.clip(.62 * x + .38 * best, 0, 255).astype(np.uint8)


def shoot(path, eye, at, lens=40, res=(1280, 720), samples=48, roll=0, **finish):
    # Beauty and depth in linear light, then develop().
    from mathutils import Vector as V, Quaternion as Q
    import cv2, math
    sc = bpy.context.scene; c = sc.camera
    if not c: c = bpy.data.objects.new('Lens', bpy.data.cameras.new('Lens')); sc.collection.objects.link(c); sc.camera = c
    c.location = eye; d = V(at) - V(eye); c.rotation_euler = (d.to_track_quat('-Z', 'Y') @ Q((0, 0, 1), math.radians(roll))).to_euler(); c.data.lens = lens; c.data.clip_end = 500
    sc.render.engine = 'CYCLES'; sc.cycles.device = 'CPU'; sc.cycles.samples = samples; sc.cycles.use_adaptive_sampling = True; sc.cycles.adaptive_threshold = .03; sc.cycles.use_denoising = True; sc.cycles.max_bounces = 5; sc.cycles.diffuse_bounces = 2; sc.cycles.glossy_bounces = 3; sc.cycles.transparent_max_bounces = 12; sc.cycles.sample_clamp_indirect = 6; sc.cycles.caustics_reflective = sc.cycles.caustics_refractive = False
    sc.render.resolution_x, sc.render.resolution_y = res; sc.render.resolution_percentage = 100; sc.view_settings.view_transform = 'Raw'; sc.render.film_transparent = False
    im = sc.render.image_settings; im.media_type = 'IMAGE'; im.file_format = 'OPEN_EXR'; im.color_depth = '32'; sc.render.filepath = '/tmp/_shot.exr'; bpy.ops.render.render(write_still=True); beauty = read_exr('/tmp/_shot.exr')
    # Distance, as a second quick picture in which everything shines as brightly as it is far away.
    m = bpy.data.materials.get('_far')
    if not m: m = bpy.data.materials.new('_far'); m.use_nodes = True; t = m.node_tree; t.nodes.clear(); d = t.nodes.new('ShaderNodeCameraData'); e = t.nodes.new('ShaderNodeEmission'); o = t.nodes.new('ShaderNodeOutputMaterial'); t.links.new(d.outputs['View Distance'], e.inputs['Strength']); t.links.new(e.outputs[0], o.inputs[0])
    vl = sc.view_layers[0]; vl.material_override = m; w = sc.world; sc.world = None; sc.cycles.samples = 1; sc.cycles.use_denoising = False; sc.render.filepath = '/tmp/_far.exr'; bpy.ops.render.render(write_still=True); vl.material_override = None; sc.world = w
    z = read_exr('/tmp/_far.exr')[..., 0]; z = np.where(z <= 0, 200, z); np.savez('/tmp/_shot.npz', rgb=beauty.astype(np.float32), z=z.astype(np.float32)); return develop(beauty, z, path, **finish)


def read_exr(p):
    import OpenEXR, Imath
    f = OpenEXR.InputFile(p); dw = f.header()['dataWindow']; w, h = dw.max.x - dw.min.x + 1, dw.max.y - dw.min.y + 1; t = Imath.PixelType(Imath.PixelType.FLOAT)
    return np.stack([np.frombuffer(f.channel(c, t), np.float32).reshape(h, w) for c in 'RGB'], 2)
