"""python3 close.py <arms module> y0 y1 [direction x y z] : large pictures of one stretch, clay beside textured."""
import sys; from make import *
import look
a = sys.argv; w = forge(a[1]); y0, y1 = float(a[2]), float(a[3]); d = [float(q) for q in a[4:7]] or [.5, .25, 1]; v = w.full['v']; q = v[(v[:, 1] >= y0) & (v[:, 1] <= y1)]; box = (np.array([-q[:, 0].max(), y0, q[:, 2].min()]), np.array([-q[:, 0].min(), y1, q[:, 2].max()])); M, K = look.mesh(w.lod[0], look.skin(w.maps)), look.mesh(w.lod[0], look.CLAY)
cv2.imwrite('/tmp/forge/close.png', np.hstack([look.view([K], box, d, res=(900, 1000), spp=64), look.view([M], box, d, res=(900, 1000), spp=128)]))
