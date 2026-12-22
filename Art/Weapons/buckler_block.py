# Build queue item 7, Mirrored Buckler: a true-to-life blockout to feed Pixal3D Multi-View (via mvsheet.py).
#   blender -b --factory-startup -P buckler_block.py -- <out.blend>
# Same frame and size as the original model: 0.32 m across, the hand at the origin behind it, the face toward -Y.
# A shallow domed iron buckler: a polished mirror plate in a raised iron rim with rivets, a small central boss; on the
# back a dished plate and an upright iron fist grip on two posts, 1.6 cm in front of the hand point.
import bpy as b, bmesh, sys, math

out = sys.argv[sys.argv.index('--') + 1:][0]
for o in list(b.data.objects):
    b.data.objects.remove(o)
RAD, SAG, T = .16, .035, .006
BACK = -.04                     # back of the plate at the centre
FACE = BACK - T                 # front of the plate at the centre (before the dome)


def mat(n, col, met, rough):
    m = b.data.materials.new(n)
    m.use_nodes = True
    p = m.node_tree.nodes['Principled BSDF']
    p.inputs['Base Color'].default_value = col
    p.inputs['Metallic'].default_value = met
    p.inputs['Roughness'].default_value = rough
    return m


mirror, iron, leather = mat('mirror', (.92, .93, .95, 1), 1, .05), mat('iron', (.30, .31, .33, 1), .8, .4), mat('leather', (.16, .09, .05, 1), 0, .8)
Rs = (RAD * RAD + SAG * SAG) / (2 * SAG)    # sphere radius of the dome


def dome_y(r):
    # the dome rises toward -Y at the centre
    return FACE - (math.sqrt(max(Rs * Rs - r * r, 0)) - (Rs - SAG))


me = b.data.meshes.new('MirroredBuckler')
ob = b.data.objects.new('MirroredBuckler', me)
b.context.scene.collection.objects.link(ob)
for m in (mirror, iron, leather):
    me.materials.append(m)
bm = bmesh.new()
NR, NA = 24, 64
rings = []
for i in range(1, NR + 1):
    r = RAD * i / NR
    rings.append([bm.verts.new((r * math.cos(2 * math.pi * j / NA), dome_y(r), r * math.sin(2 * math.pi * j / NA))) for j in range(NA)])
c = bm.verts.new((0, dome_y(0), 0))
for j in range(NA):
    f = bm.faces.new((c, rings[0][j], rings[0][(j + 1) % NA]))
    f.material_index = 1
for i in range(NR - 1):
    for j in range(NA):
        f = bm.faces.new((rings[i][j], rings[i + 1][j], rings[i + 1][(j + 1) % NA], rings[i][(j + 1) % NA]))
        r = RAD * (i + .5) / NR
        f.material_index = 1 if (r < .035 or r > RAD - .018) else 0
bm.normal_update()
for f in bm.faces:
    if f.normal.y > 0:
        f.normal_flip()
bm.to_mesh(me)
bm.free()
sol = ob.modifiers.new('plate', 'SOLIDIFY')
sol.thickness = T
sol.offset = -1
b.context.view_layer.objects.active = ob
b.ops.object.modifier_apply(modifier='plate')
for p in me.polygons:                  # the back is plain iron
    if p.normal.y > .3:
        p.material_index = 1


def add(prim, m, **kw):
    getattr(b.ops.mesh, prim)(**kw)
    o = b.context.active_object
    o.data.materials.append(m)
    return o


parts = []
# raised iron rim: a ring round the edge, standing proud of the face
rim = add('primitive_torus_add', iron, major_radius=RAD - .006, minor_radius=.009, major_segments=64, minor_segments=10,
          location=(0, dome_y(RAD - .006) - .002, 0), rotation=(math.pi / 2, 0, 0))
parts.append(rim)
# rivets round the rim, a small central boss
for j in range(12):
    a = 2 * math.pi * j / 12
    r = RAD - .024
    parts.append(add('primitive_uv_sphere_add', iron, radius=.006, segments=10, ring_count=6,
                     location=(r * math.cos(a), dome_y(r) - .003, r * math.sin(a))))
boss = add('primitive_uv_sphere_add', iron, radius=.03, segments=24, ring_count=12, location=(0, dome_y(0) + .012, 0))
boss.scale = (1, .6, 1)
parts.append(boss)
# back: upright iron fist grip through the hand point, on two posts, wrapped in leather in the middle
bar_y = -.016
g = add('primitive_cylinder_add', iron, radius=.011, depth=.15, vertices=12, location=(0, bar_y, 0))
parts.append(g)
w = add('primitive_cylinder_add', leather, radius=.0125, depth=.09, vertices=12, location=(0, bar_y, 0))
parts.append(w)
for z in (-.075, .075):
    s = add('primitive_cylinder_add', iron, radius=.008, depth=abs(BACK - bar_y) + .01, vertices=10,
            location=(0, (BACK + bar_y) / 2, z), rotation=(math.pi / 2, 0, 0))
    parts.append(s)
for o in parts:
    o.select_set(True)
ob.select_set(True)
b.context.view_layer.objects.active = ob
b.ops.object.join()
b.ops.object.transform_apply(location=True, rotation=True, scale=True)
b.ops.wm.save_as_mainfile(filepath=out)
import numpy as _np
co = _np.array([v.co[:] for v in ob.data.vertices])
print('BKBLOCK', out, _np.round(co.min(0), 3), _np.round(co.max(0), 3))
