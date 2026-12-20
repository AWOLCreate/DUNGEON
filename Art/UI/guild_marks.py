# DUNGEON UI | the guild seal graphic language: original marks, masks and icons, authored as vector shapes here and
# rasterised (4x4 supersampled) to white-on-alpha PNGs that the game tints with its UI swatches (UiGuild.cs).
#   "C:\Program Files (x86)\Steam\steamapps\common\Blender\blender.exe" -b --python Art/UI/guild_marks.py -- <out folder>
# Uses only Blender's bundled Python (numpy, zlib); nothing is downloaded. Every shape below is original work for this
# project. Coordinates are in a 64-unit box unless a size is given; y runs down.
import sys, os, zlib, struct, math
import numpy as np

SS = 4
SHEET = []
out = sys.argv[sys.argv.index('--') + 1] if '--' in sys.argv else 'Assets/Resources/UI/Guild'
os.makedirs(out, exist_ok=True)

def grid(w, h):
    y, x = np.mgrid[0:h * SS, 0:w * SS]
    return (x + .5) / SS, (y + .5) / SS

def poly(w, h, pts, k=1.0):
    px, py = grid(w, h)
    inside = np.zeros(px.shape, bool)
    n = len(pts)
    for i in range(n):
        x1, y1 = pts[i][0] * k, pts[i][1] * k
        x2, y2 = pts[(i + 1) % n][0] * k, pts[(i + 1) % n][1] * k
        if y1 == y2: continue
        cond = ((y1 > py) != (y2 > py)) & (px < (x2 - x1) * (py - y1) / (y2 - y1) + x1)
        inside ^= cond
    return inside.astype(np.float32)

def ellipse(w, h, cx, cy, rx, ry, k=1.0):
    px, py = grid(w, h)
    return ((((px - cx * k) / (rx * k)) ** 2 + ((py - cy * k) / (ry * k)) ** 2) <= 1).astype(np.float32)

def circle(w, h, cx, cy, r, k=1.0): return ellipse(w, h, cx, cy, r, r, k)

def line(w, h, a, b, width, k=1.0, cap=True):
    px, py = grid(w, h)
    ax, ay, bx, by = a[0] * k, a[1] * k, b[0] * k, b[1] * k
    dx, dy = bx - ax, by - ay
    L2 = dx * dx + dy * dy
    t = ((px - ax) * dx + (py - ay) * dy) / L2
    if cap: t = np.clip(t, 0, 1)
    d = np.hypot(px - (ax + t * dx), py - (ay + t * dy))
    m = d <= width * k / 2
    if not cap: m &= (t >= 0) & (t <= 1)
    return m.astype(np.float32)

def stroke(w, h, pts, width, k=1.0, closed=False):
    m = np.zeros((h * SS, w * SS), np.float32)
    seq = pts + ([pts[0]] if closed else [])
    for i in range(len(seq) - 1): m = np.maximum(m, line(w, h, seq[i], seq[i + 1], width, k))
    return m

def U(*ms):
    r = ms[0]
    for m in ms[1:]: r = np.maximum(r, m)
    return r
def cut(a, b): return a * (1 - b)

def down(m):
    h, w = m.shape
    return m.reshape(h // SS, SS, w // SS, SS).mean(axis=(1, 3))

def save(name, m, already=False):
    a = m if already else down(m)
    SHEET.append((name, a))
    h, w = a.shape
    rgba = np.empty((h, w, 4), np.uint8)
    rgba[..., :3] = 255
    rgba[..., 3] = np.clip(a * 255 + .5, 0, 255).astype(np.uint8)
    raw = b''.join(b'\x00' + rgba[y].tobytes() for y in range(h))
    def chunk(t, d): return struct.pack('>I', len(d)) + t + d + struct.pack('>I', zlib.crc32(t + d) & 0xffffffff)
    png = b'\x89PNG\r\n\x1a\n' + chunk(b'IHDR', struct.pack('>IIBBBBB', w, h, 8, 6, 0, 0, 0)) + chunk(b'IDAT', zlib.compress(raw, 9)) + chunk(b'IEND', b'')
    open(os.path.join(out, name + '.png'), 'wb').write(png)
    print('guild mark', name, w, 'x', h)

def icon(name, m): save(name, m)      # icons are drawn at 128 px from 64-unit coordinates (k = 2)
K = 2; N = 128
def P(pts): return poly(N, N, pts, K)
def C(cx, cy, r): return circle(N, N, cx, cy, r, K)
def E(cx, cy, rx, ry): return ellipse(N, N, cx, cy, rx, ry, K)
def L(a, b, wd): return line(N, N, a, b, wd, K)
def S(pts, wd, closed=False): return stroke(N, N, pts, wd, K, closed)

def arch(x0, x1, base, spring, r, step=3):
    # A pointed (two-centred) arch outline, from the left foot up over the apex and down to the right foot.
    pts = [(x0, base), (x0, spring)]
    cxl, cxr = x0 + r, x1 - r
    mid = (x0 + x1) / 2
    top = spring - math.sqrt(max(0, r * r - (mid - cxl) ** 2))
    a0 = math.pi; a1 = math.atan2(top - spring, mid - cxl)      # left arc is centred to the right
    n = 14
    for i in range(1, n + 1):
        a = math.pi + (math.atan2(-(spring - top), mid - cxl) + math.pi) * 0  # placeholder, replaced below
    left = []
    for i in range(n + 1):
        x = x0 + (mid - x0) * i / n
        left.append((x, spring - math.sqrt(max(0, r * r - (x - cxl) ** 2))))
    right = [(x1 - (px - x0), py) for px, py in reversed(left)]
    return pts + left[1:] + right[1:] + [(x1, base)]

# ---------------------------------------------------------------- the seal: a pointed gate cut by three descending steps
gate = P(arch(11, 53, 61, 42, 44))
steps = P([(11, 62), (11, 40), (22, 40), (22, 47), (33, 47), (33, 54), (44, 54), (44, 62)])
icon('seal', cut(gate, steps))
# the same gate as a cut-out (for a stamp ring)
ring = cut(C(32, 32, 30), C(32, 32, 25.5))
small = poly(N, N, [(x * .62 + 12.2, y * .62 + 10.5) for x, y in arch(11, 53, 61, 42, 44)], K)
small_steps = poly(N, N, [(x * .62 + 12.2, y * .62 + 10.5) for x, y in [(11, 61), (11, 41), (22, 41), (22, 48), (33, 48), (33, 55), (44, 55), (44, 61)]], K)
rng = np.random.default_rng(7)
px, py = grid(N, N)
wear = (np.sin(px * 1.9 + py * .7) * np.sin(py * 2.3 - px * .4) > .86).astype(np.float32)   # a few ink voids, as a worn stamp leaves
icon('stamp', cut(U(ring, cut(small, small_steps)), wear))

# ---------------------------------------------------------------- the split diamond
dia = P([(32, 4), (56, 32), (32, 60), (8, 32)])
icon('diamond', cut(dia, P([(30.2, 0), (33.8, 0), (33.8, 64), (30.2, 64)])))
icon('diamond_solid', dia)

# ---------------------------------------------------------------- selection corner, hover notch, tips and wedges
save('corner', poly(48, 48, [(0, 0), (44, 0), (36, 7), (7, 7), (7, 36), (0, 44)]))
save('notch', poly(32, 32, [(0, 0), (30, 0), (0, 30)]))
save('tip', poly(64, 128, [(0, 0), (64, 64), (0, 128)]))                  # a lance point, stretched to a bar's height
save('wedge', poly(64, 512, [(0, 0), (64, 0), (0, 512)]))                # a slanted panel edge, stretched to a panel's height
save('rule', poly(512, 16, [(0, 8), (26, 4.5), (250, 5.5), (500, 7), (512, 8), (500, 9.4), (250, 10.5), (26, 11.5)]))   # a tapered lance rule

# ---------------------------------------------------------------- the ink field (nine-slice, hand-cut corners) and its soft shadow
F = 96
field = poly(F, F, [(0, 20), (20, 0), (F - 7, 0), (F, 7), (F, F - 20), (F - 20, F), (7, F), (0, F - 7)])
save('field', field)
edge = cut(field, poly(F, F, [(2, 20.8), (20.8, 2), (F - 7.8, 2), (F - 2, 7.8), (F - 2, F - 20.8), (F - 20.8, F - 2), (7.8, F - 2), (2, F - 7.8)]))
save('field_edge', edge)
slot = poly(64, 64, [(0, 5), (5, 0), (64, 0), (64, 59), (59, 64), (0, 64)])
save('slot', slot)
save('slot_edge', cut(slot, poly(64, 64, [(1.5, 5.6), (5.6, 1.5), (62.5, 1.5), (62.5, 58.4), (58.4, 62.5), (1.5, 62.5)])))
# shadow: a blurred box
def blur_box(n, inset, sigma):
    y, x = np.mgrid[0:n, 0:n].astype(np.float32)
    def edge(v): return .5 * (1 + np.vectorize(math.erf)((v) / (sigma * math.sqrt(2))))
    return edge(x - inset) * edge(n - 1 - inset - x) * edge(y - inset) * edge(n - 1 - inset - y)
save('shadow', blur_box(96, 28, 11).astype(np.float32), already=True)
# key cap: a cut plate outline with a heavier foot
kc = poly(64, 64, [(0, 6), (6, 0), (58, 0), (64, 6), (64, 58), (58, 64), (6, 64), (0, 58)])
save('keycap', cut(kc, poly(64, 64, [(3, 7.2), (7.2, 3), (56.8, 3), (61, 7.2), (61, 53.8), (56.8, 58), (7.2, 58), (3, 53.8)])))
save('keycap_fill', kc)

# ---------------------------------------------------------------- painted strokes (dry-brush bristles; deterministic)
def smooth(n, rng, scale):
    k = max(2, int(n / scale) + 2)
    pts = rng.uniform(-1, 1, k)
    xs = np.linspace(0, k - 1, n)
    i = np.clip(xs.astype(int), 0, k - 2); t = xs - i; t = t * t * (3 - 2 * t)
    return pts[i] * (1 - t) + pts[i + 1] * t

def brush(w, h, seed, cap_l, cap_r, dry, lance=0.0, flat_from=None, flat_to=None):
    # A horizontal painted stroke. Bristles run the length; each ends raggedly inside its cap; some run dry (gaps).
    # Between flat_from and flat_to the stroke is the same in every column, so that stretch can be scaled as a centre slice.
    rng = np.random.default_rng(seed)
    W, H = w * SS, h * SS
    m = np.zeros((H, W), np.float32)
    x = np.arange(W)
    y = 0
    top_w = smooth(W, rng, W / 5) * H * .035; bot_w = smooth(W, rng, W / 5) * H * .035
    f0 = (flat_from or 0) * SS; f1 = (flat_to or 0) * SS
    if flat_from is not None:
        ramp = np.clip(np.minimum(np.abs(x - f0), np.abs(x - f1)) / (H * .5), 0, 1); ramp[(x >= f0) & (x <= f1)] = 0
        top_w *= ramp; bot_w *= ramp
    while y < H:
        t = int(rng.integers(SS * 1, SS * 4))
        frac = (y + t / 2) / H
        centre = max(0.0, 1 - abs(frac - .5) * 2)                       # 1 on the stroke's spine, 0 at its edges
        reach = centre ** (.55 + lance)
        l = cap_l * SS * (1 - reach * rng.uniform(.55, 1.0)) + rng.uniform(0, cap_l * SS * .12)
        r = W - cap_r * SS * (1 - reach * rng.uniform(.55, 1.0)) - rng.uniform(0, cap_r * SS * .12)
        row = ((x >= l) & (x <= r)).astype(np.float32)
        # dry gaps near the ends, never in the flat centre
        if rng.uniform() < dry:
            for _ in range(int(rng.integers(1, 4))):
                side = rng.uniform() < .5
                g0 = (l + rng.uniform(0, cap_l * SS * 1.5)) if side else (r - rng.uniform(0, cap_r * SS * 1.5))
                gl = rng.uniform(4, 26) * SS
                a, b = (g0, g0 + gl) if side else (g0 - gl, g0)
                if flat_from is not None: a, b = (min(a, f0), min(b, f0)) if side else (max(a, f1), max(b, f1))
                row[(x >= a) & (x <= b)] = 0
        ys = slice(y, min(H, y + t))
        m[ys, :] = row[None, :]
        y += t
    yy = np.arange(H)[:, None]
    body = (yy >= H * .10 + top_w[None, :]) & (yy <= H * .90 + bot_w[None, :])
    m = m * body
    # Paint, not pixels: smear along the stroke and re-cut, so every dry gap and bristle end tapers to a point.
    def box(a, r, axis):
        if r < 1: return a
        pad = [(0, 0), (0, 0)]; pad[axis] = (r + 1, r)
        c = np.cumsum(np.pad(a, pad, mode='edge' if axis == 0 else 'constant'), axis=axis)
        return (c[2 * r + 1:, :] - c[:-(2 * r + 1), :] if axis == 0 else c[:, 2 * r + 1:] - c[:, :-(2 * r + 1)]) / (2 * r + 1)
    s = m
    for _ in range(2): s = box(box(s, int(H * .16), 1), max(1, int(SS * .6)), 0)
    out = np.clip((s - .5) * 6 + .5, 0, 1)
    if flat_from is not None: out[:, int(f0):int(f1) + 1] = body[:, int(f0):int(f1) + 1]
    return out

save('pennant', brush(384, 64, 11, 70, 96, .4, lance=.25, flat_from=150, flat_to=214))      # focus stroke: slices at 150 / 214
save('slash', brush(420, 72, 5, 150, 170, .95, lance=.5))                                    # the lapis heading slash (drawn tilted)
save('slash_small', brush(200, 30, 9, 60, 80, .9, lance=.6))                                 # short lapis edge accents
save('meter_fill', brush(256, 24, 3, 2, 22, .5, lance=.1, flat_from=40, flat_to=200))        # a meter's painted fill; right end ragged

# ---------------------------------------------------------------- icons (64-unit box, drawn at 128 px)
# pack: a tied sack with the split diamond
sack = U(P([(13, 27), (51, 27), (57, 53), (50, 61), (14, 61), (7, 53)]), P([(22, 15), (42, 15), (47, 27), (17, 27)]),
         P([(19, 6), (26, 12), (32, 5), (38, 12), (45, 6), (42, 15), (22, 15)]))
sack = cut(sack, P([(15, 22.2), (49, 22.2), (49, 25.4), (15, 25.4)]))
sack = cut(sack, cut(P([(32, 33), (41, 44), (32, 55), (23, 44)]), P([(31, 30), (33, 30), (33, 58), (31, 58)])))
icon('icon_pack', sack)
# gold: two stacks of coins
def coins(cx, ys, rx=14, ry=5.6):
    m = np.zeros((N * SS, N * SS), np.float32)
    for y in ys:                                    # bottom coin first; each coin above cuts a gap into the one below
        m = cut(m, E(cx, y, rx + 1.6, ry + 1.6))
        m = U(m, E(cx, y, rx, ry), cut(P([(cx - rx, y), (cx + rx, y), (cx + rx, y + 4.6), (cx - rx, y + 4.6)]), E(cx, y - .1, rx, ry)) , cut(E(cx, y + 4.6, rx, ry), E(cx, y - 1.7, rx + 1.6, ry + 1.6)))
    return m
gold = coins(22, [50, 40, 30, 20])
right = coins(45, [52, 42])
icon('icon_gold', U(cut(gold, U(E(45, 52, 15.6, 7.2), E(45, 42, 15.6, 7.2), P([(29.4, 42), (60.6, 42), (60.6, 58), (29.4, 58)]))), right))
# load: a market weight
icon('icon_load', U(P([(14, 58), (50, 58), (43, 27), (21, 27)]), cut(C(32, 17, 10.5), C(32, 17, 5.8))))
# main hand: a sword, point up and to the right
sword = U(P([(57, 5), (54, 17), (30, 41), (24, 35), (46, 8)]), L((16, 31), (33, 48), 5.2), L((23, 41), (13, 51), 5.4), C(10.5, 53.5, 4.6))
icon('icon_main', sword)
# off hand: a heater shield, split down the middle
sh = P([(13, 8), (51, 8), (51, 30), (45, 44), (32, 59), (19, 44), (13, 30)])
icon('icon_off', cut(sh, P([(30.4, 13), (33.6, 13), (33.6, 52), (30.4, 52)])))
# equipped: a solid pennant tab; stowed: the same tab hollow with a bar across (put away)
tab = P([(10, 4), (54, 4), (54, 42), (32, 60), (10, 42)])
icon('mark_equipped', cut(tab, P([(21, 23), (28, 30), (43, 14), (47, 18), (28, 38), (17, 27)])))
icon('mark_stowed', U(cut(tab, P([(15.5, 9.5), (48.5, 9.5), (48.5, 39.6), (32, 53), (15.5, 39.6)])), L((20, 34), (44, 16), 5)))
# worn: a blade edge with two nicks; broken: a blade snapped in two
blade = P([(8, 40), (50, 12), (58, 8), (54, 16), (26, 58)])
icon('mark_worn', cut(blade, U(P([(30, 27), (38, 20), (37, 30)]), P([(18, 46), (26, 40), (27, 50)]))))
icon('mark_broken', U(P([(6, 44), (26, 30), (30, 38), (36, 36), (22, 60)]), P([(34, 24), (52, 10), (60, 6), (56, 14), (44, 32), (40, 26)])))
# unknown (never a question mark)
parcel = cut(P([(10, 20), (54, 20), (54, 58), (10, 58)]), U(P([(29.6, 20), (34.4, 20), (34.4, 58), (29.6, 58)]), P([(10, 36.6), (54, 36.6), (54, 41.4), (10, 41.4)])))
# (the parcel above read as a gift in the slot; kept only as geometry) unknown: the guild's blank lozenge, a hollow diamond round a small solid one
icon('icon_unknown', U(cut(P([(32, 4), (60, 32), (32, 60), (4, 32)]), P([(32, 14), (50, 32), (32, 50), (14, 32)])), P([(32, 24), (40, 32), (32, 40), (24, 32)])))
# what a thing is, by where it is worn: stands in when an item's own picture is missing or empty (the name is still given)
icon('gear_head', cut(P([(14, 34), (16, 20), (24, 10), (32, 7), (40, 10), (48, 20), (50, 34), (50, 57), (40, 57), (38, 42), (26, 42), (24, 57), (14, 57)]), P([(21, 28), (43, 28), (43, 33), (21, 33)])))
icon('gear_chest', cut(P([(16, 7), (26, 12), (38, 12), (48, 7), (59, 20), (51, 29), (48, 24), (46, 58), (18, 58), (16, 24), (13, 29), (5, 20)]), P([(30.8, 22), (33.2, 22), (33.2, 58), (30.8, 58)])))
icon('gear_hands', cut(U(P([(17, 41), (47, 41), (51, 59), (13, 59)]), P([(18, 37), (18, 15), (24, 8), (40, 8), (46, 15), (46, 37)]), P([(46, 22), (55, 17), (58, 26), (46, 35)])), U(P([(26.2, 8), (27.8, 8), (27.8, 24), (26.2, 24)]), P([(31.2, 8), (32.8, 8), (32.8, 24), (31.2, 24)]), P([(36.2, 8), (37.8, 8), (37.8, 24), (36.2, 24)]))))
icon('gear_legs', cut(P([(14, 7), (50, 7), (53, 58), (36, 58), (32, 27), (28, 58), (11, 58)]), P([(13, 15), (51, 15), (51, 18), (13, 18)])))
icon('gear_feet', cut(P([(20, 6), (39, 6), (39, 35), (56, 45), (59, 58), (15, 58), (18, 40)]), P([(15, 50), (59, 50), (59, 52.6), (15, 52.6)])))
icon('gear_trinket', U(cut(C(32, 40, 18), C(32, 40, 11.5)), P([(32, 5), (42, 16), (32, 27), (22, 16)])))
# locked
icon('icon_locked', U(P([(13, 29), (51, 29), (51, 59), (13, 59)]), cut(cut(C(32, 27, 15), C(32, 27, 9.6)), P([(0, 29), (64, 29), (64, 64), (0, 64)]))) * (1 - C(32, 43, 4.4)))
# arrow (a lance head, pointing right) and scroll chevrons (pointing down)
icon('arrow', P([(6, 28.4), (36, 27), (30, 13), (59, 32), (30, 51), (36, 37), (6, 35.6)]))
icon('chevrons', U(P([(10, 12), (32, 28), (54, 12), (54, 21), (32, 38), (10, 21)]), P([(10, 33), (32, 49), (54, 33), (54, 42), (32, 59), (10, 42)])))
# split: the diamond's halves drawn apart; merge: two points closing on a bar; drop: a lance point down onto the ground
icon('act_split', U(P([(27, 6), (27, 58), (5, 32)]), P([(37, 6), (59, 32), (37, 58)])))
icon('act_merge', U(P([(4, 14), (24, 32), (4, 50)]), P([(60, 14), (40, 32), (60, 50)]), P([(29.6, 8), (34.4, 8), (34.4, 56), (29.6, 56)])))
icon('act_drop', U(P([(28.2, 4), (35.8, 4), (37, 26), (50, 21), (32, 47), (14, 21), (27, 26)]), P([(8, 54), (56, 53), (56, 59), (8, 60)])))
# gain (up) and cost (a warning cut) for signed changes
icon('sign_gain', P([(32, 8), (56, 40), (40, 37), (40, 58), (24, 58), (24, 37), (8, 40)]))
icon('sign_cost', cut(P([(32, 5), (60, 58), (4, 58)]), U(P([(29.4, 24), (34.6, 24), (33.6, 43), (30.4, 43)]), C(32, 50, 3.1))))
print('guild marks done')

# ---------------------------------------------------------------- a contact sheet for review (not an asset): -sheet <png>
if '-sheet' in sys.argv:
    path = sys.argv[sys.argv.index('-sheet') + 1]
    Wd, Hd = 1400, 1100
    img = np.zeros((Hd, Wd, 3), np.float32); img[:] = (0x10 / 255, 0x12 / 255, 0x1C / 255)
    img[:, Wd // 2:] = (.36, .33, .30)             # right half: a mid stone grey, to judge the marks over a lit wall
    tints = {'pennant': (1, .8, .07), 'slash': (.08, .33, .96), 'slash_small': (.08, .33, .96), 'meter_fill': (1, .8, .07), 'corner': (1, .8, .07), 'notch': (1, .8, .07)}
    x = y = 12; rowh = 0
    for half in (0, 1):
        x, y, rowh = 12 + half * Wd // 2, 12, 0
        for name, a in SHEET:
            if name in ('wedge', 'tip'): continue
            h, w = a.shape
            if x + w > (half + 1) * Wd // 2 - 8: x, y, rowh = 12 + half * Wd // 2, y + rowh + 10, 0
            if y + h > Hd: break
            t = np.array(tints.get(name, (1, .94, .81)), np.float32)
            img[y:y + h, x:x + w] = img[y:y + h, x:x + w] * (1 - a[..., None]) + t * a[..., None]
            x += w + 10; rowh = max(rowh, h)
    rgb = np.clip(img * 255 + .5, 0, 255).astype(np.uint8)
    raw = b''.join(b'\x00' + rgb[r].tobytes() for r in range(Hd))
    def chunk(t, d): return struct.pack('>I', len(d)) + t + d + struct.pack('>I', zlib.crc32(t + d) & 0xffffffff)
    open(path, 'wb').write(b'\x89PNG\r\n\x1a\n' + chunk(b'IHDR', struct.pack('>IIBBBBB', Wd, Hd, 8, 2, 0, 0, 0)) + chunk(b'IDAT', zlib.compress(raw, 9)) + chunk(b'IEND', b''))
    print('sheet', path)
