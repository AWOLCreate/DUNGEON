"""Refits the forehead curve in EyeRig.Head, so the brows lie on the skin. Run it if the body's head or Face_Drawn changes.

    blender -b -P Art/PhaseX/Appearance/Eyes/fit_head.py          (or: pip install bpy numpy, then python fit_head.py)

It prints the new line for EyeRig.Head and how far off it is. Paste it in, then run EyesTest."""
import bpy, os, numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
root = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../../..'))
def load(path):
    before = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=os.path.join(root, path))
    return [o for o in bpy.data.objects if o not in before and o.type == 'MESH']
bpy.ops.wm.read_factory_settings(use_empty=True)
body = max(load('Assets/CharacterValidation/DungeonMotion.fbx'), key=lambda o: len(o.data.vertices))
skin = BVHTree.FromPolygons([body.matrix_world @ v.co for v in body.data.vertices], [tuple(p.vertices) for p in body.data.polygons])
face = load('Art/PhaseX/Appearance/Face_Drawn.fbx')[0]; me = face.data
co = np.array([(face.matrix_world @ v.co)[:] for v in me.vertices]); names = [m.name.split('.')[0] for m in me.materials]
def points(material, side):
    """The biggest joined piece of a material on one side: the white without its glint, the brow."""
    up = {}
    def root(i):
        while up[i] != i: i = up[i]
        return i
    for p in me.polygons:
        if names[p.material_index] == material and co[p.vertices[0], 0] * side > 0:
            for v in p.vertices: up.setdefault(v, v)
            for v in p.vertices[1:]: up[root(v)] = root(p.vertices[0])
    sets = {}
    for i in up: sets.setdefault(root(i), []).append(i)
    return co[max(sets.values(), key=lambda s: np.ptp(co[s], axis=0).max())]
# The character's left eye (+x): its ball, and the axes EyeRig builds.
w = points('EyeWhite', 1)
A = np.c_[2 * w, np.ones(len(w))]; s = np.linalg.lstsq(A, (w ** 2).sum(1), rcond=None)[0]; C = s[:3]
F = w.mean(0) - C; F /= np.linalg.norm(F); X = np.array([1., 0, 0]); X -= F * (X @ F); X /= np.linalg.norm(X); U = np.cross(F, X); U = U if U[2] > 0 else -U
d = w - C; r = np.linalg.norm(d - np.outer(d @ F, F), axis=1).max(); M = points('Hair', 1).mean(0)
P = []
for x in np.linspace(-.02, .42, 80):
    for z in np.linspace(2.98, 3.36, 50):
        hit = skin.ray_cast(Vector((x, -3, z)), Vector((0, 1, 0)))
        if hit[0]: P.append(hit[0][:])
D = (np.array(P) - M) / r; a, b, c = D @ X, D @ U, D @ F; k = (abs(a) < 1.5) & (abs(b) < 1.0); a, b, c = a[k], b[k], c[k]
T = [(i, j) for i in range(5) for j in range(5 - i)]; q, *_ = np.linalg.lstsq(np.stack([a ** i * b ** j for i, j in T], 1), c, rcond=None)
K = {t: float(v) for t, v in zip(T, q)}; f = lambda i, j: f'{K[i, j]:.4f}f'
print(f'eye radius {r:.4f}, worst error {abs(np.stack([a ** i * b ** j for i, j in T], 1) @ q - c).max() * r / 2 * 1000:.1f} mm in game')
print('return ' + f'y*({f(0,1)}+y*({f(0,2)}+y*({f(0,3)}+y*{f(0,4)})))+x*({f(1,0)}+y*({f(1,1)}+y*({f(1,2)}+y*{f(1,3)}))+x*({f(2,0)}+y*({f(2,1)}+y*{f(2,2)})+x*({f(3,0)}+y*{f(3,1)}+x*{f(4,0)})));')
