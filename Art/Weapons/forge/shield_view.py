"""python3 shield_view.py <out> Name… : shields and worn things from the front, turned, from behind (clay and textured) and edge on."""
import sys; from make import *
import look
def views(n, ds=((0, 0, 1), (.8, .35, 1), (.7, .3, -1), (0, 0, -1), (1, .05, .1)), H=560, spp=24):
    w = forge(n, 1024, 24); v = w.full['v'] * (-1, 1, 1); b = v.min(0), v.max(0); K, M = look.mesh(w.lod[0], look.CLAY), look.mesh(w.lod[0], look.skin(w.maps)); return np.hstack([look.label(look.view([M], b, ds[0], res=(H, H), spp=spp * 2), n), look.view([K], b, ds[1], res=(H, H), spp=spp), look.view([M], b, ds[1], res=(H, H), spp=spp * 2), look.view([K], b, ds[2], res=(H, H), spp=spp), look.view([M], b, ds[2], res=(H, H), spp=spp * 2), look.view([M], b, ds[4], res=(H * 2 // 3, H), spp=spp)])
if __name__ == '__main__': cv2.imwrite('/tmp/forge/' + sys.argv[1] + '.png', np.vstack([views(n) for n in sys.argv[2:]]))
