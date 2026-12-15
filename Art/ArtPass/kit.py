# Art pass toolkit, shared by the prop scripts in this folder. Load with exec() from a script run by
#   blender -b --factory-startup -P <script>.py -- <repo root>
#
# Geometry is written in Unity coordinates (x right, y up, z forward, metres) and with Unity's Euler order,
# so a prop can be laid out with the same numbers the game code uses. to_blender() maps a Unity point to
# Blender space so that the FBX exporter's default axes bring it back exactly.
import bpy, bmesh, math, os, sys, random
import numpy as np
from mathutils import Vector as V, Matrix as M
from math import sin, cos, pi, radians

ROOT = os.path.abspath(sys.argv[sys.argv.index('--') + 1]) if '--' in sys.argv else os.getcwd()
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene

# ---------------------------------------------------------------- textures
def periodic(n, freq, aniso=(1, 1), power=1.6, seed=0):
    """Tileable fractal noise, 0..1, built in the frequency domain so it wraps at the edges."""
    rng = np.random.default_rng(seed)
    kx = np.fft.fftfreq(n)[:, None] * n
    ky = np.fft.rfftfreq(n)[None, :] * n
    k = np.sqrt((kx * aniso[0]) ** 2 + (ky * aniso[1]) ** 2)
    amp = 1 / (1 + (k / freq) ** 2) ** power
    amp[0, 0] = 0
    spec = amp * (rng.normal(size=amp.shape) + 1j * rng.normal(size=amp.shape))
    f = np.fft.irfft2(spec, s=(n, n))
    f -= f.min(); f /= f.max()
    return f

def cells(n, count, seed=0):
    """Tileable Voronoi: distance to the nearest and second nearest point, and the cell index."""
    rng = np.random.default_rng(seed)
    pts = rng.random((count, 2)) * n
    yy, xx = np.mgrid[0:n, 0:n].astype(np.float32)
    d1 = np.full((n, n), 1e9, np.float32); d2 = d1.copy(); idx = np.zeros((n, n), np.int32)
    for i, (px, py) in enumerate(pts):
        dx = np.abs(xx - px); dx = np.minimum(dx, n - dx)
        dy = np.abs(yy - py); dy = np.minimum(dy, n - dy)
        d = np.sqrt(dx * dx + dy * dy)
        closer = d < d1
        d2 = np.where(closer, d1, np.minimum(d2, d))
        idx = np.where(closer, i, idx)
        d1 = np.where(closer, d, d1)
    return d1, d2, idx

def ramp(t, *stops):
    """Colour ramp: stops are (position, hex)."""
    t = np.clip(t, 0, 1)
    out = np.zeros(t.shape + (3,))
    pos = [s[0] for s in stops]
    cols = [np.array([int(s[1][i:i + 2], 16) / 255 for i in (0, 2, 4)]) for s in stops]
    for c in range(3):
        out[..., c] = np.interp(t, pos, [col[c] for col in cols])
    return out

def normal_from(height, strength):
    gx = (np.roll(height, -1, 1) - np.roll(height, 1, 1)) * strength
    gy = (np.roll(height, -1, 0) - np.roll(height, 1, 0)) * strength
    nrm = np.stack([-gx, -gy, np.ones_like(height)], -1)
    nrm /= np.linalg.norm(nrm, axis=-1, keepdims=True)
    return nrm * .5 + .5

def save_png(rgb, path):
    n = rgb.shape[0]
    img = bpy.data.images.new(os.path.basename(path), n, n, alpha=False)
    px = np.ones((n, n, 4), np.float32)
    px[..., :3] = np.clip(rgb, 0, 1)
    img.pixels.foreach_set(px[::-1].ravel())   # Blender images start at the bottom row
    img.filepath_raw = path; img.file_format = 'PNG'
    img.save()
    return img

# ---------------------------------------------------------------- geometry
def euler(e):
    """Unity Quaternion.Euler(x,y,z) as a matrix: Z first, then X, then Y."""
    x, y, z = (radians(a) for a in e)
    return M.Rotation(y, 4, 'Y') @ M.Rotation(x, 4, 'X') @ M.Rotation(z, 4, 'Z')

def to_blender(p):
    return V((-p[0], p[2], p[1]))

class Prop:
    """One exported model: parts are added in Unity space and joined into a single mesh with material slots."""
    def __init__(self, name):
        self.name = name
        self.bm = bmesh.new()
        self.uv = self.bm.loops.layers.uv.new('UV')
        self.mats = []

    def slot(self, mat):
        if mat not in self.mats: self.mats.append(mat)
        return self.mats.index(mat)

    def add(self, src, mat, at=(0, 0, 0), euler_deg=(0, 0, 0), size=(1, 1, 1), tile=1.0, smooth=True, sharp=35, uvrot=False, R=None, pre=None):
        """Copy a unit bmesh into the prop. UVs are box-projected in the part's scaled local frame, one repeat per
        1/tile metres, so texel density matches across parts and the grain of wood runs along the part's y axis."""
        s = self.slot(mat)
        R = R if R is not None else euler(euler_deg); T = M.Translation(V(at))
        if pre is not None: T = pre @ T
        verts = {}
        for v in src.verts:
            local = V((v.co.x * size[0], v.co.y * size[1], v.co.z * size[2]))
            world = (T @ R @ local.to_4d()).to_3d()
            verts[v] = (self.bm.verts.new(to_blender(world)), local)
        for f in src.faces:
            try: nf = self.bm.faces.new([verts[v][0] for v in f.verts])
            except ValueError: continue
            nf.material_index = s; nf.smooth = smooth
            n = f.normal; ax = max(range(3), key=lambda i: abs(n[i]))
            for loop, ol in zip(nf.loops, f.loops):
                p = verts[ol.vert][1]
                u, w = ((p.z, p.y), (p.x, p.z), (p.x, p.y))[ax]
                if uvrot: u, w = w, u
                loop[self.uv].uv = (u * tile, w * tile)
        if sharp is not None:
            self._sharp = sharp
        return self

    def between(self, src, mat, a, b, thick, **kw):
        """A unit part (y from -1 to 1) stretched from point a to point b, thick metres across."""
        a = V(a); b = V(b); d = b - a
        R = V((0, 1, 0)).rotation_difference(d.normalized()).to_matrix().to_4x4()
        return self.add(src, mat, at=(a + b) / 2, size=(thick, d.length / 2, thick), R=R, **kw)

    def raw(self, points, faces, uvs, mat, smooth=True):
        """Faces given directly in Unity space with one UV per point."""
        s = self.slot(mat)
        vs = [self.bm.verts.new(to_blender(p)) for p in points]
        for f in faces:
            nf = self.bm.faces.new([vs[i] for i in f]); nf.material_index = s; nf.smooth = smooth
            for loop, i in zip(nf.loops, f): loop[self.uv].uv = uvs[i]
        return self

    def done(self, folder):
        bm = self.bm
        for e in bm.edges:
            if len(e.link_faces) == 2:
                a, b = e.link_faces
                if a.normal.angle(b.normal, 0) > radians(34) or a.material_index != b.material_index:
                    e.smooth = False
        mesh = bpy.data.meshes.new(self.name)
        bm.to_mesh(mesh); bm.free()
        ob = bpy.data.objects.new(self.name, mesh)
        scene.collection.objects.link(ob)
        for m in self.mats: mesh.materials.append(m)
        for p in mesh.polygons:
            if p.use_smooth is False: continue
        bpy.ops.object.select_all(action='DESELECT')
        ob.select_set(True); bpy.context.view_layer.objects.active = ob
        os.makedirs(folder, exist_ok=True)
        bpy.ops.export_scene.fbx(filepath=os.path.join(folder, self.name + '.fbx'), use_selection=True,
            object_types={'MESH'}, bake_space_transform=True, add_leaf_bones=False, bake_anim=False,
            apply_scale_options='FBX_SCALE_ALL', mesh_smooth_type='OFF', use_tspace=True)
        print('PROP %-16s verts=%5d tris=%5d mats=%s' % (self.name, len(mesh.vertices),
              sum(len(p.vertices) - 2 for p in mesh.polygons), ','.join(m.name for m in self.mats)))
        return ob

def unit_box(bevel=.08, segs=1):
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1)
    if bevel > 0:
        bmesh.ops.bevel(bm, geom=list(bm.edges), offset=bevel, segments=segs, affect='EDGES', profile=.5)
    return bm

def unit_cyl(n=12, r0=.5, r1=.5, caps=True, rings=1, wobble=0, seed=0):
    """A cylinder or cone along +y from -1 to 1 (Unity's primitive cylinder is 2 tall)."""
    rng = random.Random(seed)
    bm = bmesh.new(); rows = []
    for i in range(rings + 1):
        t = i / rings; y = -1 + 2 * t; r = r0 + (r1 - r0) * t
        row = []
        for k in range(n):
            a = 2 * pi * k / n; rr = r * (1 + rng.uniform(-wobble, wobble))
            row.append(bm.verts.new((cos(a) * rr, y, sin(a) * rr)))
        rows.append(row)
    for i in range(rings):
        for k in range(n):
            bm.faces.new([rows[i][k], rows[i][(k + 1) % n], rows[i + 1][(k + 1) % n], rows[i + 1][k]])
    if caps:
        if r0 > 1e-4: bm.faces.new(list(reversed(rows[0])))
        if r1 > 1e-4: bm.faces.new(rows[-1])
        else:
            tip = bm.verts.new((0, 1, 0))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bm

def lathe(profile, n=16, seed=0, wobble=0):
    """Revolve a list of (radius, y) points around +y."""
    rng = random.Random(seed)
    bm = bmesh.new(); rows = []
    for r, y in profile:
        if r < 1e-4: rows.append([bm.verts.new((0, y, 0))] * n); continue
        rows.append([bm.verts.new((cos(2 * pi * k / n) * r * (1 + rng.uniform(-wobble, wobble)), y, sin(2 * pi * k / n) * r)) for k in range(n)])
    for i in range(len(rows) - 1):
        for k in range(n):
            q = [rows[i][k], rows[i][(k + 1) % n], rows[i + 1][(k + 1) % n], rows[i + 1][k]]
            q = [v for j, v in enumerate(q) if v not in q[:j]]
            if len(q) >= 3:
                try: bm.faces.new(q)
                except ValueError: pass
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bm

def rock(seed, detail=2, rough=.22):
    rng = np.random.default_rng(seed)
    bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=detail, radius=.5)
    for v in bm.verts:
        d = v.co.normalized()
        bump = 1 + rough * (np.sin(d.x * 3.1 + seed) * .5 + np.sin(d.y * 4.3 + seed * 2) * .3 + rng.uniform(-.4, .4))
        v.co = v.co * bump
        v.co.y = max(v.co.y, -.32)           # a flat-ish bottom to sit on
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bm

def log(n=10, seed=0, rings=4, bend=.0, wobble=.06, caps=True):
    bm = unit_cyl(n=n, rings=rings, wobble=wobble, seed=seed, caps=caps)
    rng = random.Random(seed)
    for v in bm.verts:
        v.co.x += bend * (1 - v.co.y * v.co.y) * rng.uniform(.7, 1)
    return bm

def plane_grid(nx, ny):
    """A flat grid in x/y from -.5 to .5, facing -z (towards a viewer in front of it)."""
    bm = bmesh.new(); g = [[bm.verts.new((i / nx - .5, j / ny - .5, 0)) for i in range(nx + 1)] for j in range(ny + 1)]
    for j in range(ny):
        for i in range(nx):
            bm.faces.new([g[j][i], g[j + 1][i], g[j + 1][i + 1], g[j][i + 1]])
    return bm, g

def material(name, hexcol, tex=None):
    m = bpy.data.materials.new(name)
    m.diffuse_color = tuple((int(hexcol[i:i + 2], 16) / 255) ** 2.2 for i in (0, 2, 4)) + (1,)
    if tex:
        m.use_nodes = True
        nodes = m.node_tree.nodes; bsdf = nodes.get('Principled BSDF')
        node = nodes.new('ShaderNodeTexImage'); node.image = bpy.data.images.load(tex)
        m.node_tree.links.new(node.outputs['Color'], bsdf.inputs['Base Color'])
        nodes.active = node
    return m

def review(path, objects, cam_at, look_at, ortho=None, res=(960, 600)):
    """A quick Workbench render with textures for checking a prop before it goes to Unity."""
    scene.render.engine = 'BLENDER_WORKBENCH'
    scene.display.shading.light = 'STUDIO'
    scene.display.shading.color_type = 'TEXTURE'
    scene.display.shading.show_cavity = True
    scene.display.shading.show_shadows = True
    scene.render.resolution_x, scene.render.resolution_y = res
    scene.render.film_transparent = False
    cam = bpy.data.cameras.new('Review'); co = bpy.data.objects.new('Review', cam); scene.collection.objects.link(co)
    if ortho: cam.type = 'ORTHO'; cam.ortho_scale = ortho
    else: cam.lens = 32
    co.location = to_blender(cam_at)
    d = to_blender(look_at) - co.location
    co.rotation_euler = d.to_track_quat('-Z', 'Y').to_euler()
    scene.camera = co
    for o in scene.objects:
        if o.type == 'MESH': o.hide_render = o not in objects
    scene.render.filepath = path
    bpy.ops.render.render(write_still=True)

def bx(size, bevel=.015):
    """A box of the given size in metres with edges bevelled by a fixed amount, so thin boards stay crisp."""
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1)
    for v in bm.verts: v.co = V((v.co.x * size[0], v.co.y * size[1], v.co.z * size[2]))
    b = min(bevel, min(size) / 2.5)
    if b > .001: bmesh.ops.bevel(bm, geom=list(bm.edges), offset=b, segments=1, affect='EDGES', profile=.5)
    return bm
