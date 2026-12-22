# Build queue item 7: Multi-View can leave the back of a shield pale grey. Colour the back of the board (faces turned
# toward the hand, +Y) as oak in the base texture, keeping its shading detail; metal parts (grip, fixings) stay.
#   blender -b --factory-startup -P tintback.py -- <fit folder> <Name> [r g b]
import bpy as b, sys, os
import numpy as np

a = sys.argv[sys.argv.index('--') + 1:]
folder, name = a[0], a[1]
oak = np.array([float(v) for v in a[2:5]]) if len(a) >= 5 else np.array([150, 104, 62]) / 255
b.ops.import_scene.fbx(filepath=os.path.join(folder, name + '.fbx'))
img_path = os.path.join(folder, name + '_Base.png')
im = b.data.images.load(img_path)
W, H = im.size
px = np.array(im.pixels[:], dtype=np.float32).reshape(H, W, 4)
mask = np.zeros((H, W), bool)
other = np.zeros((H, W), bool)   # every other face: the gap filling below never spills onto them
for o in b.context.scene.objects:
    if o.type != 'MESH' or 'LOD' in o.name:
        continue
    me = o.data
    uv = me.uv_layers.active.data
    co = np.array([v.co[:] for v in me.vertices])
    ymax = co[:, 1].max()
    for p in me.polygons:
        n = (o.matrix_world.to_3x3() @ p.normal).normalized()
        # the board's back: turned toward the hand and lying on the back surface (not the grip standing off it)
        c = o.matrix_world @ p.center
        # the board's back surface (curved 3 cm toward the hand at the edges); grip and strap stand off it
        bk = -.040 + .03 * (c.x / .28) ** 2
        on = abs(c.y - bk) < .008
        grip = abs(c.x) < .02 and abs(c.z) < .1 and c.y > bk + .004
        # faces lying on the back surface, flat-back faces, and a lump beside the grip; never the iron grip itself.
        # Only pale texels are recoloured, so the dark strap stays. (Numbers are the Iron Tower Shield's.)
        lump = c.y > bk + .004 and abs(c.x) < .1 and abs(c.z) < .15 and not grip   # a pale lump beside the grip
        dst = mask if ((on and n.y > -.2) or (n.y >= .6 and c.y < bk + .008) or (lump and n.y > -.2)) else other
        pts = np.array([uv[i].uv[:] for i in p.loop_indices]) * (W - 1, H - 1)
        x0, y0 = np.floor(pts.min(0)).astype(int)
        x1, y1 = np.ceil(pts.max(0)).astype(int)
        if x1 - x0 > W // 3 or y1 - y0 > H // 3:
            continue
        yy, xx = np.mgrid[y0:y1 + 1, x0:x1 + 1]
        inside = np.ones(xx.shape, bool)
        k = len(pts)
        sgn = np.sign((pts[1, 0] - pts[0, 0]) * (pts[2, 1] - pts[0, 1]) - (pts[1, 1] - pts[0, 1]) * (pts[2, 0] - pts[0, 0])) or 1
        for i in range(k):
            ax, ay = pts[i]
            bx, by = pts[(i + 1) % k]
            inside &= sgn * ((bx - ax) * (yy - ay) - (by - ay) * (xx - ax)) >= -1.5
        ok = (yy >= 0) & (yy < H) & (xx >= 0) & (xx < W) & inside
        dst[yy[ok], xx[ok]] = True
other &= ~mask
rgb = px[..., :3]
sel = rgb[mask]
lum = sel.mean(1, keepdims=True)
# keep only the board (pale, unsaturated grey) - darker leather and brown stay as they are
pale = (lum[:, 0] > .35) & (np.ptp(sel, 1) < .12)
idx = np.argwhere(mask)[pale]
l = lum[pale]
rgb[idx[:, 0], idx[:, 1]] = np.clip(l / np.median(l) * oak, 0, 1)
# Mip levels and filtering read a few texels past each island's edge: carry the oak 4 texels out into the gaps
# between islands (pale, never another face), so no pale seam lines show on the back.
done = np.zeros((H, W), bool)
done[idx[:, 0], idx[:, 1]] = True
paleall = (rgb.mean(-1) > .35) & (np.ptp(rgb, -1) < .12)
grown = 0
for _ in range(4):
    nb = np.zeros_like(done)
    nb[1:] |= done[:-1]
    nb[:-1] |= done[1:]
    nb[:, 1:] |= done[:, :-1]
    nb[:, :-1] |= done[:, 1:]
    add = nb & ~done & ~other & paleall
    ys, xs = np.nonzero(add)
    src = np.stack([np.roll(rgb, s, ax) for s, ax in ((1, 0), (-1, 0), (1, 1), (-1, 1))])
    srcd = np.stack([np.roll(done, s, ax) for s, ax in ((1, 0), (-1, 0), (1, 1), (-1, 1))])
    k = np.argmax(srcd[:, ys, xs], axis=0)
    rgb[ys, xs] = src[k, ys, xs]
    done |= add
    grown += len(ys)
px[..., :3] = rgb
im.pixels = px.ravel()
im.filepath_raw = img_path
im.save()
print('TINTBACK %s: %d of %d back pixels coloured, %d gap texels filled' % (name, len(idx), mask.sum(), grown))
