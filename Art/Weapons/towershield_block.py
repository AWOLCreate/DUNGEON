# Build queue item 7, Iron Tower Shield: a true-to-life blockout to feed Pixal3D Multi-View (via mvsheet.py).
#   blender -b --factory-startup -P towershield_block.py -- <out.blend>
# Same frame and size as the original model: 0.55 m wide, 1.03 m tall, the hand at the origin behind the shield,
# the face toward -Y. A curved oak board 2 cm thick faced with iron bands and rivets, an iron rim, and on the back a
# leather arm strap and an iron hand grip through the origin.
import bpy as b, bmesh, sys, math
import numpy as np

out = sys.argv[sys.argv.index('--') + 1:][0]
for o in list(b.data.objects):
    b.data.objects.remove(o)
W, H, SAG, T = .275, .515, .06, .02
R = W * W / (2 * SAG)
YC = -.105                      # face centre (the original's front-most point is y = -0.111)


def face_y(x):
    return YC + (R - math.sqrt(max(R * R - x * x, 0)))


def mat(n, col, met, rough):
    m = b.data.materials.new(n)
    m.use_nodes = True
    p = m.node_tree.nodes['Principled BSDF']
    p.inputs['Base Color'].default_value = col
    p.inputs['Metallic'].default_value = met
    p.inputs['Roughness'].default_value = rough
    return m


oak, iron, leather = mat('oak', (.36, .22, .11, 1), 0, .75), mat('iron', (.30, .31, .33, 1), .8, .4), mat('leather', (.16, .09, .05, 1), 0, .8)

me = b.data.meshes.new('TowerShield')
ob = b.data.objects.new('TowerShield', me)
b.context.scene.collection.objects.link(ob)
for m in (oak, iron, leather):
    me.materials.append(m)
bm = bmesh.new()
NX, NZ = 44, 80
grid = [[None] * (NZ + 1) for _ in range(NX + 1)]
for i in range(NX + 1):
    for k in range(NZ + 1):
        x, z = -W + 2 * W * i / NX, -H + 2 * H * k / NZ
        grid[i][k] = bm.verts.new((x, face_y(x), z))
for i in range(NX):
    for k in range(NZ):
        f = bm.faces.new((grid[i][k], grid[i + 1][k], grid[i + 1][k + 1], grid[i][k + 1]))
        cx, cz = -W + 2 * W * (i + .5) / NX, -H + 2 * H * (k + .5) / NZ
        band = abs(cx) > W - .03 or abs(cz) > H - .03 or abs(cx) < .02 or abs(cz - .22) < .018 or abs(cz + .22) < .018
        f.material_index = 1 if band else 0
bm.normal_update()
for f in bm.faces:
    if f.normal.y > 0:          # face the front toward -Y
        f.normal_flip()
bm.to_mesh(me)
bm.free()
sol = ob.modifiers.new('board', 'SOLIDIFY')
sol.thickness = T
sol.offset = -1                 # thickness goes back toward the hand (+Y)
b.context.view_layer.objects.active = ob
b.ops.object.modifier_apply(modifier='board')
for p in me.polygons:                  # the back of the board is plain oak
    if p.normal.y > .5:
        p.material_index = 0


def add(prim, m, **kw):
    getattr(b.ops.mesh, prim)(**kw)
    o = b.context.active_object
    o.data.materials.append(m)
    return o


parts = []
# raised iron rim and bands: thin boxes standing proud of the face
for (x0, x1, z0, z1) in [(-W, W, H - .03, H), (-W, W, -H, -H + .03), (-W, -W + .03, -H, H), (W - .03, W, -H, H),
                         (-.02, .02, -H, H), (-W, W, .202, .238), (-W, W, -.238, -.202)]:
    nx = max(2, int((x1 - x0) / .02))
    for j in range(nx):
        xa, xb = x0 + (x1 - x0) * j / nx, x0 + (x1 - x0) * (j + 1) / nx
        xm = (xa + xb) / 2
        o = add('primitive_cube_add', iron, size=1, location=(xm, face_y(xm) - .004, (z0 + z1) / 2))
        o.scale = (xb - xa + .001, .008, z1 - z0)
        o.rotation_euler = (0, 0, math.atan(xm / math.sqrt(R * R - xm * xm)))
        parts.append(o)
# rivets on the bands
for z in (-H + .015, -.22, .22, H - .015):
    for x in np.linspace(-W + .015, W - .015, 9):
        parts.append(add('primitive_uv_sphere_add', iron, radius=.009, segments=10, ring_count=6, location=(x, face_y(x) - .009, z)))
for z in np.linspace(-H + .06, H - .06, 11):
    for x in (-W + .015, W - .015, 0):
        parts.append(add('primitive_uv_sphere_add', iron, radius=.009, segments=10, ring_count=6, location=(x, face_y(x) - .009, z)))
# back: iron hand grip (vertical bar through the origin) on two standoffs, and a leather arm strap above it
back = YC + T                  # back surface at the centre
g = add('primitive_cylinder_add', iron, radius=.014, depth=.16, vertices=12, location=(0, 0, 0))
parts.append(g)
for z in (-.075, .075):
    s = add('primitive_cube_add', iron, size=1, location=(0, (back + 0) / 2, z))
    s.scale = (.025, abs(back) + .01, .012)
    parts.append(s)
strap = add('primitive_cube_add', leather, size=1, location=(0, (back + .03) / 2, .3))
strap.scale = (.26, abs(back - .03) * .5 + .012, .045)
parts.append(strap)
for x in (-.13, .13):
    parts.append(add('primitive_cube_add', iron, size=.022, location=(x, back + .016, .3)))
for o in parts:
    o.select_set(True)
ob.select_set(True)
b.context.view_layer.objects.active = ob
b.ops.object.join()
b.ops.object.transform_apply(location=True, rotation=True, scale=True)
b.ops.wm.save_as_mainfile(filepath=out)
import numpy as _np
co = _np.array([v.co[:] for v in ob.data.vertices])
print('TSBLOCK', out, _np.round(co.min(0), 3), _np.round(co.max(0), 3))
