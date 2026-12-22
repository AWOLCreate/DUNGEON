# The inspection every model has to pass: the same thing as clay, as wire, as a black shape, as itself in plain light, and as one meets it in the game.
#   python3 views.py creature <folder> <body.pkl> <clip@second or rest> <out.jpg>      |      statue <folder of saint/build.py export> <pose> <out.jpg>
import sys, os
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
from stage import *
PLAIN = dict(key=((-.55, .62, -.60), (1, .97, .93), 2.3), fill=((.9, .10, -.45), (.75, .85, 1.), .75), rim=((.5, .5, .70), (.85, .92, 1.), 1.1), rim2=((-.7, .2, .6), (.85, .92, 1.), .6), sky=((.20, .21, .22), (.09, .09, .09)))
DARK = dict(key=((-.45, .62, -.72), (.52, .74, 1.), .75), fill=((.8, -.1, -.4), (.4, .6, .8), .10), rim=((.60, .55, .62), (.40, .70, 1.), .9), rim2=((-.75, .20, .55), (.4, .7, 1.), .5), sky=((.022, .028, .034), (.008, .009, .010)))
NONE = {k: ((0, .5, -1), (0, 0, 0), 0.) if k != 'sky' else ((0, 0, 0), (0, 0, 0)) for k in ('key', 'fill', 'rim', 'rim2', 'sky')}
flat = lambda c: np.full((4, 4, 3), c, np.float32)
def clay(L): return [(v, f, n, t, ft, Skin(flat(.40), np.full((4, 4), .55, np.float32), alpha=s.alpha, cull=s.cull)) for v, f, n, t, ft, s in L]
def black(L): return [(v, f, n, t, ft, Skin(flat(0.), np.full((4, 4), 1., np.float32), alpha=s.alpha, cull=s.cull)) for v, f, n, t, ft, s in L]
def wire(L):
    # Every face gets the whole of a little picture of its own edges.
    k = 48; q = np.full((k, k, 3), .62, np.float32); e = 3; q[:e] = q[-e:] = .012; q[:, :e] = q[:, -e:] = .012; out = []; T = np.array(((0, 0), (1, 0), (1, 1), (0, 1)), np.float32)
    for v, f, n, t, ft, s in L: F = np.tile(np.arange(4), (len(f), 1)); F[f[:, 2] == f[:, 3], 3] = 2; out.append((v, f, n, T, F, Skin(q, np.full((4, 4), .7, np.float32), cull=s.cull)))
    return out
def ring(at, r, deg, up): return (at[0] + r * np.sin(np.radians(deg)), at[1] - r * np.cos(np.radians(deg)), at[2] + up)
def text(im, s): cv2.putText(im, s, (12, 28), cv2.FONT_HERSHEY_SIMPLEX, .62, (0, 0, 0), 4, cv2.LINE_AA); cv2.putText(im, s, (12, 28), cv2.FONT_HERSHEY_SIMPLEX, .62, (235, 235, 235), 1, cv2.LINE_AA); return im
def sheet(L, mid, tall, close, out, first=None, H=620):
    # mid: what it is looked at about; tall: how much of it one picture shows; close: [(name, eye, at, size)]
    rows = []; w = int(H * .80); go = lambda parts, e, a, o, light=PLAIN, r=(w, H), **k: studio(parts, np.array(e, float), np.array(a, float), res=r, ortho=o, light=light, shadows=1536, **k); around = (('front', 0), ('its left', 90), ('back', 180), ('its right', -90), ('three-quarter', -38))
    M = clay(L); rows.append([text(go(M, ring(mid, 6, d, .5), mid, tall), 'clay, ' + n) for n, d in around]); M = wire(L); rows.append([text(go(M, ring(mid, 6, d, .5), mid, tall), 'wire, ' + n) for n, d in around[:1] + around[2:3]] + [text(go(M, e, a, o), 'wire, ' + n) for n, e, a, o in close[:3]])
    M = black(L); rows.append([text(go(M, ring(mid, 6, d, .3), mid, tall, NONE, back=(.55, .55, .55)), 'outline, ' + n) for n, d in around]); rows.append([text(go(L, ring(mid, 6, d, .5), mid, tall), 'plain light, ' + n) for n, d in around]); rows.append([text(go(L, ring(mid, 6, d, h), mid, tall), n) for n, d, h in (('from above', -30, 5.), ('from below', -25, -1.1))] + [text(go(L, e, a, o), n) for n, e, a, o in close[:3]])
    W = 5 * w; k = W // 3; fl = floor(12.); far = []
    for d in (2.5, 6., 12.): e = np.array((.0, -d, 1.62)); far.append(text(studio(L + [fl], e, np.array((0, 0, min(1.45, mid[2] + .1))), lens=20, res=(k, int(k * 9 / 16)), light=DARK, back=(.006, .009, .011), shadows=1536, fog=11., expose=1.3, lamps=[(e + (-.45, .35, -.25), (1, .70, .40), 7. + d, 13.)] + list(first or ())), f'as met, {d:g} m away, by torchlight'))
    rows.append(far); rows = [np.concatenate([i[:min(j.shape[0] for j in r)] for i in r], 1) for r in rows]; rows = [r if r.shape[1] == W else cv2.copyMakeBorder(r, 0, 0, 0, W - r.shape[1], cv2.BORDER_CONSTANT) for r in rows]; cv2.imwrite(out, np.concatenate(rows), [cv2.IMWRITE_JPEG_QUALITY, 92]); print(out, sum(len(tris(p[1])) for p in L), 'triangles shown')
if __name__ == '__main__':
    if sys.argv[1] == 'statue':
        S = Statue(sys.argv[2], 4096); q = sys.argv[3]; L = S.figure(q); h = S.note['poses'][q]['at']; hd = np.array((-h[0], -h[2], h[1])); sheet(L, (0, 0, 1.22), 2.75, [('head', hd + (-1.0, -2.6, .35), hd + (0, 0, .10), .62), ('breast and hands', (-1.1, -3., 1.7), (0, -.1, 1.45), 1.05), ('hem', (-1.3, -2.8, 1.1), (0, -.1, .28), 1.0)], sys.argv[4])
    else:
        C = Creature_(sys.argv[2], sys.argv[3]); P = None
        if sys.argv[4] == 'rest': L = C.C.look(None); mid, tall = (0, 0, 1.12), 2.6; at = lambda k: np.asarray(C.C.B[k][0]) * 1.
        else:
            c, t = sys.argv[4].split('@'); t = float(t); P = C.pose(c, 0.)
            for i in range(24): P = C.step(C.pose(c, max(0., t - (23 - i) / 24)), 1 / 24, i == 0)
            L = C.look(P, pulse=lambda d: 1.15 + 0 * d); mid, tall = (0, -.15, .75), 2.5; at = lambda k: np.asarray(P.p[k])
        hd, ha, kn = at('Head'), at('HandR'), at('ShinL'); sheet(L, mid, tall, [('head', hd + (-1.1, -2.6, .45), hd + (0, -.06, .06), .72), ('hand', ha + (-1.2, -2.4, 1.2), ha + (0, -.06, -.04), .60), ('leg', kn + (1.4, -2.4, .7), kn + (0, 0, -.05), .95)], sys.argv[5], first=[((*at('Chest')[:2], at('Chest')[2]), (1, .4, .09), .7, 2.6)])
