# Review pictures: every piece of the kit (Kit.png), every floor plan (Plans.png) and a few rooms from inside. The rooms are
# the game's own: rooms.json comes from CathedralRooms by way of CathedralCheck.Plans. From the project root:
#   python Art/Cathedral/preview.py -- all        (or kit, plans, views; or blender -b -P ...)
import os, sys
here = os.path.dirname(os.path.abspath(__file__))
exec(compile(open(os.path.join(here, 'kit.py')).read(), 'kit', 'exec'))
K = {o.name: o for o in models}
for o in list(sc.objects):
    if o.name.endswith('_LOD1'): b.data.objects.remove(o)
sc.render.engine = 'CYCLES'; sc.cycles.device = 'CPU'; sc.cycles.samples = 40; sc.cycles.use_denoising = True; sc.cycles.max_bounces = 5
sc.render.film_transparent = False; sc.view_settings.view_transform = 'AgX'; sc.view_settings.exposure = .4
w = b.data.worlds.new('W'); w.use_nodes = True; bg = w.node_tree.nodes['Background']; sc.world = w
cam = b.data.objects.new('Cam', b.data.cameras.new('Cam')); sc.collection.objects.link(cam); sc.camera = cam
def look(eye, at, lens=None, ortho=None):
    cam.location = eye; cam.rotation_euler = (V(at) - V(eye)).to_track_quat('-Z', 'Y').to_euler()
    cam.data.type = 'ORTHO' if ortho else 'PERSP'
    if ortho: cam.data.ortho_scale = ortho
    if lens: cam.data.lens = lens
def light(kind, at, power, col=(1, 1, 1), size=.3, rot=None):
    l = b.data.lights.new('L', kind); l.energy = power; l.color = col
    if kind != 'SUN': l.shadow_soft_size = size
    o = b.data.objects.new('L', l); o.location = at; sc.collection.objects.link(o)
    if rot: o.rotation_euler = rot
    return o
def shot(name, x, y):
    sc.render.resolution_x, sc.render.resolution_y = x, y; sc.render.filepath = os.path.join(here, name); b.ops.render.render(write_still=True)
# --- the kit
bg.inputs[0].default_value = (.10, .12, .13, 1)
suns = [light('SUN', (0, 0, 9), 3.2, rot=(.85, 0, .5)), light('SUN', (0, 0, 9), 1.4, (.7, .9, 1), rot=(1.0, 0, -1.1))]
walls = {'Court', 'Vault', 'Moss', 'Rib', 'Crown', 'Seal', 'Vines', 'Bars'}
for i, o in enumerate(models):
    o.location = (i % 8 * 6, i // 8 * 10, 0)
    if o.name not in walls: o.rotation_euler = (0, 0, pi)
    if o.name == 'SluiceWheel': o.location.z = 1
sc.cycles.samples = 20; look((21, -50, 38), (21, 20, 2.2), ortho=52)
if sys.argv[-1] in ('all', 'kit', '.'): shot('Kit.png', 1700, 1180)
# --- rooms, from the game's own floor plans (rooms.json, written by the plan trial)
import json
ROOMS = json.load(open(os.path.join(here, 'rooms.json')))
for l in suns: b.data.objects.remove(l)
for o in models: o.hide_render = True
water = b.data.materials.new('Water'); water.use_nodes = True; p = water.node_tree.nodes['Principled BSDF']
p.inputs['Base Color'].default_value = (.02, .11, .12, 1); p.inputs['Roughness'].default_value = .06; p.inputs['Alpha'].default_value = .8
im = water.node_tree.nodes.new('ShaderNodeTexImage'); im.image = b.data.images.load(os.path.join(TEX, 'Water_N.png')); im.image.colorspace_settings.name = 'Non-Color'
nm = water.node_tree.nodes.new('ShaderNodeNormalMap'); nm.inputs[0].default_value = .35; water.node_tree.links.new(im.outputs[0], nm.inputs[1]); water.node_tree.links.new(nm.outputs[0], p.inputs['Normal'])
def room(d, ox, oy, H=10, level=1, roof=True, power=1):
    made = []; hx, hz = d['hx'], d['hz']
    def put(k, x, y, z=0, yaw=0, s=(1, 1, 1)):
        o = b.data.objects.new(k, K[k].data); sc.collection.objects.link(o); o.location = (x + ox, y + oy, z); o.rotation_euler = (0, 0, -radians(yaw)); o.scale = s; made.append(o); return o
    def lamp(x, y, z, pw, c, size=.3): made.append(light('POINT', (x + ox, y + oy, z), pw * power, c, size))
    # The paving, as KistaWorld.Pave lays it: a metre chequer on the dry level, dark slabs below.
    for stone in (marb, slate):
        v, f = [], []
        def quad(*c): f.append(tuple(range(len(v), len(v) + 4))); v.extend(c)
        for x, z, w, l, y in d['slabs']:
            x0, z0, x1, z1 = x - w / 2, z - l / 2, x + w / 2, z + l / 2
            if y < -.01 or y > .01:
                if stone is slate:
                    quad((x0, z0, y), (x1, z0, y), (x1, z1, y), (x0, z1, y))
            else:
                for i in range(math.floor(x0 + hx), math.ceil(x1 + hx)):
                    for j in range(math.floor(z0 + hz), math.ceil(z1 + hz)):
                        if ((i + j) % 2 == 0) == (stone is marb): a, e, c, g = max(x0, i - hx), max(z0, j - hz), min(x1, i + 1 - hx), min(z1, j + 1 - hz); quad((a, e, y), (c, e, y), (c, g, y), (a, g, y))
            if stone is slate:
                for p, q in (((x0, z0), (x1, z0)), ((x1, z0), (x1, z1)), ((x1, z1), (x0, z1)), ((x0, z1), (x0, z0))): quad((*p, y - .2), (*q, y - .2), (*q, y - .002), (*p, y - .002))
        if v:
            o = geo('Paving', v, f, stone); o.location = (ox, oy, 0); made.append(o); o.data.uv_layers.new()
            for li, uv in zip(o.data.loops, o.data.uv_layers[0].data): c = o.data.vertices[li.vertex_index].co; uv.uv = (c.x / 2, c.y / 2)
    for x, z, yaw, run, lo, hi in d['drops']: put('Kerb', x, z, lo, yaw, (run / 4, 1, hi - lo + .02))
    for k, x, y, z, yaw, sc_, w in d['blocks']:
        if k == 'Wall':
            for r in range(2 if roof else 1): put('Vault', x, z, r * 5, yaw, (w / 4, 1, 1 if roof else .5))
            continue
        put(k, x, z, y, yaw, (sc_, sc_, ((H - y) / 6 if roof else .55) if k == 'Pier' else sc_))
        if k == 'Glass': put(k, x, z, y, yaw + 180); lamp(x, z + (1 if yaw == 0 else -1), y + 2.2, 90, (.5, .8, .9))
        if k == 'Candles': lamp(x, z, y + 1.7, 60, (1, .72, .38))
    for x, z in d['fires']:
        put('FireCup', x, z); lamp(x, z, 2.1, 230, (1, .55, .22))
        f = b.data.objects.new('F', K['_flame'].data); sc.collection.objects.link(f); f.location = (x + ox, z + oy, 1.75); made.append(f)
    if d['wheel']: x, z = d['wheel']; put('SluiceBase', x, z); put('SluiceWheel', x, z + .16, 1.15)
    if d['chest']:
        x, y, z = d['chest']; f = b.data.objects.new('C', K['_chest'].data); sc.collection.objects.link(f); f.location = (x + ox, z + oy, y); made.append(f)
    for i in range(4):
        span, dist = (hx, hz) if i % 2 == 0 else (hz, hx); a = radians(90 * i); door = i in (0, 2)
        at = lambda u, v=0: (u * cos(a) + (dist + v) * sin(a), -u * sin(a) + (dist + v) * cos(a))
        gap = 2.3 if door else 0; n = math.ceil((span - gap) / 4.6); step = (span - gap) / n
        for s in (-1, 1):
            for j in range(n):
                for r in range(2 if roof else 1): put('Vault', *at(s * (gap + (j + .5) * step)), r * 5, 90 * i, (step / 4, 1, H / 10 if roof else .5))
        if door and roof: put('Rib', *at(0), 0, 90 * i); put('Vault', *at(0), 5.34, 90 * i, (gap / 2, 1, (H - 5.34) / 5))
        if door and roof: put('Seal', *at(0), 0, 90 * i + (180 if i == 2 else 0), (1.17, 1, 1))
        if not door and roof and d['m'] in ('Font Court', 'Island Shrine', 'Sunken Nave', 'Choir Stalls', 'Runnels'):
            for u in (0, 5, -5): put('Glass', *at(u, -.5), 4, 90 * i + 180); q = at(u, -2); lamp(*q, 5.6, 260, [(.35, .75, 1), (.95, .45, .35), (.45, .95, .7)][(int(u / 5) + i) % 3], .5)
    if roof:
        put('Crypt', 0, 0, H + .25, 0, (hx / 2, hz / 2, 1))
        for k in (-1, 0, 1): put('Span', 0, k * hz * .5, 0, 0, (hx / 2, 1, H / 6))
        for k in (-1, 1): lamp(k * hx * .45, -k * hz * .3, 5, 420, (.31, .69, .75), 1)
    if d['cut']:
        z = -d['cut'] + .12 + level * (d['cut'] - .24)
        sea = geo('Sea', [(-hx, -hz, 0), (hx, -hz, 0), (hx, hz, 0), (-hx, hz, 0)], [(0, 1, 2, 3)], water); sea.data.uv_layers.new()
        for li, uv in zip(sea.data.loops, sea.data.uv_layers[0].data): uv.uv = [c / 3 for c in sea.data.vertices[li.vertex_index].co[:2]]
        sea.location = (ox, oy, z); made.append(sea)
    return made
parts.clear(); ball((0, 0, 0), (.16, .16, .32), flame); K['_flame'] = parts.pop(); K['_flame'].hide_render = True
parts.clear(); box(0, 0, .3, 1.1, .7, .6, oak); box(0, 0, .66, 1.14, .74, .12, verd); K['_chest'] = join(); parts.clear(); K['_chest'].hide_render = True
which = sys.argv[-1]
if which in ('all', 'plans', '.'):
    # Every plan cut open and seen from above, the tide a third up.
    bg.inputs[0].default_value = (.16, .19, .2, 1); sun = light('SUN', (0, 0, 9), 2.6, rot=(.6, 0, .5)); made = []
    for i, d in enumerate([d for d in ROOMS if d['m'] != 'High Altar' and d['m'] != 'Procession']): made += room(d, i % 4 * 27, -(i // 4) * 30, 6, .35, False, .25)
    sc.cycles.samples = 24; look((40.5, -45 - 62, 150), (40.5, -45, 0), ortho=118); shot('Plans.png', 1800, 1720)
    for o in made + [sun]: b.data.objects.remove(o)
if which in ('all', 'views', '.'):
    bg.inputs[0].default_value = (.012, .022, .028, 1); sc.cycles.samples = 20; sc.cycles.use_adaptive_sampling = True; sc.cycles.adaptive_threshold = .05
    R_ = {d['m']: d for d in ROOMS}
    for name, level, eye, at, lens in [('Sunken Nave', .55, (3.2, -11.2, 2.6), (-.8, 4, .6), 18), ('Moat Hall', 1, (-3.8, -9.6, 2.3), (3.5, 6, .4), 18), ('Chapter House', .5, (6.4, -8.6, 3), (-1.5, 2, .4), 18), ('Glass Maze', 0, (1.5, -10.4, 1.9), (-1, 2, 1.8), 19)]:
        made = room(R_[name], 0, 0, 10, level); look(eye, at, lens=lens); shot(name.replace(' ', '') + '.png', 1280, 720)
        for o in made: b.data.objects.remove(o)
if which in ('all', 'traps', '.'):
    # The five traps as TrapDirector stands them up: floodgate, toll wire, undertow, censer, shatterglass (whole and burst).
    made = []; bg.inputs[0].default_value = (.035, .05, .055, 1); sc.cycles.samples = 24
    def put(k, x, y, z=0, yaw=0, s=(1, 1, 1), tilt=0):
        o = b.data.objects.new(k, K[k].data); sc.collection.objects.link(o); o.location = (x, y, z); o.rotation_euler = (tilt, 0, -radians(yaw)); o.scale = s; made.append(o); return o
    def lamp(x, y, z, p_, c, size=.3): made.append(light('POINT', (x, y, z), p_, c, size))
    for i in range(6):
        for r in range(2): put('Vault', -10 + i * 4, 4.2, r * 5)
        for r in range(3): put('Flags', -10 + i * 4, 2 - r * 4)
    f_ = lambda x: x   # the row: x from -10 to 10, everything facing the eye (-y)
    put('Floodgate', -8.6, 4.0, 0, 180); put('FloodgateLeaf', -8.6, 3.84, 0, 180); put('Sedge', -9.6, 3.4, 0, 30, (.5, .5, .5)); put('Sedge', -7.6, 3.3, 0, 140, (.5, .5, .5))
    put('Screen', 2.2, 3.45, 0, 180, tilt=radians(-7)); put('ScreenBroken', 4.6, 3.45, 0, 180, tilt=radians(-7))
    put('TollPost', -5.0, .4); put('TollPost', -1.8, .4, 0, 180); put('TollBell', -1.8 - .34, .4, 1.52)
    parts.clear(); tube([(-4.95, .4, .36, .009), (-1.85, .4, .36, .009)], silver, n=5); tube([(-2.05, .4, .36, .007), (-2.14, .4, 1.28, .007)], silver, n=5); w_ = join(); w_.name = 'wire'; made.append(w_); parts.clear()
    put('Undertow', 1.2, -1.2)
    put('Censer', 7.6, 1.4, 1.1); put('CenserStand', 10.2, 2.3)
    parts.clear()
    for k in range(34): box(7.6, 1.4, 1.86 + k * .19, .085 if k % 2 else .025, .025 if k % 2 else .085, .17, silver)
    tube([(10.2, 2.3, 1.05, .015), (7.7, 1.5, 8.2, .015)], silver, n=5); w_ = join(); made.append(w_); parts.clear()
    lamp(-8.6, .4, 4.2, 260, (.75, .9, 1), .8); lamp(-3.4, -2.6, 3.6, 240, (1, .72, .45), .5); lamp(3.4, .6, 2.6, 170, (.5, .85, 1), .5); lamp(7.6, 1.4, 1.15, 45, (1, .5, .2), .2); lamp(5.6, -3.6, 4.6, 300, (1, .78, .55), .6); lamp(1, -4, 5, 200, (.8, .9, 1), 1)
    look((.4, -11.5, 4.4), (.4, 1.6, 1.55), lens=26); shot('Traps.png', 1700, 860)
    for o in made: b.data.objects.remove(o)
