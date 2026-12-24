# What every creature is judged by: the same pictures of each, in the same light, from the same places. No fog, no blur, nothing to hide behind.
#   python3 forge/review.py hound [alpha ...] [only turn,clay,close,shape,first] [to folder]      -> renders/<kind>/review_*.jpg
#   turn   front, side, rear, three quarters, in its own colours      clay   the same without any      close  head, material, red torch, blue torch
#   shape  silhouettes, the net, and beside a player                  first  what the player sees: at a blade's reach, close, and against a wall
#   before what it was and what it is
import sys, os
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path[:0] = [os.path.join(HERE, '..', 'beasts'), HERE]
import run
from run import *
from portraits import NAMES, STAND
import roam
FP = 18 / tan(atan(tan(radians(30)) * 16 / 9))          # the game's camera: sixty degrees high
RED = dict(key=((-.35, .25, -.75), (1, .52, .22), 3.4), fill=((.85, .05, -.5), (.30, .33, .42), .30), rim=((.55, .45, .70), (.9, .45, .2), .9), rim2=((-.75, .20, .62), (.3, .3, .4), .3), sky=((.030, .028, .030), (.024, .018, .012)))
BLUE = dict(key=((.35, .25, -.75), (.32, .58, 1), 3.2), fill=((-.85, .05, -.5), (.30, .33, .42), .28), rim=((-.55, .45, .70), (.25, .5, 1), .9), rim2=((.75, .20, .62), (.3, .3, .4), .3), sky=((.024, .028, .036), (.012, .016, .022)))
def man():
    # A player of 1.80 m, plain, to measure by.
    if os.path.exists('/tmp/man.npz'): q = np.load('/tmp/man.npz'); return q['v'], q['f'], q['n']
    s = Sculpt(.03); s.limb('a', [(0, 0, .92, .15, .11), (0, 0, 1.12, .135, .10), (0, -.01, 1.32, .17, .115), (0, 0, 1.46, .15, .08)]); s.limb('a', [(0, 0, 1.46, .055), (0, -.015, 1.58, .055)]); s.ball('a', (0, -.02, 1.69), (.075, .095, .115)); s.limb('a', [(.09, 0, .92, .085, .09), (.11, -.01, .50, .055, .06), (.115, .015, .28, .052, .058), (.12, .02, .07, .036, .042)], sym=True); s.limb('a', [(.12, .04, .04, .036, .035), (.13, -.13, .03, .042, .025)], sym=True); s.limb('a', [(.19, 0, 1.42, .055), (.25, .01, 1.12, .042), (.27, -.03, .87, .032), (.275, -.05, .76, .036, .02)], sym=True)
    v, f = biggest(*s.field(.012).mesh()); n = normals(v, f); np.savez('/tmp/man.npz', v=v, f=f, n=n); return v, f, n
def wall(P0, U, W, N, lo=0.):
    n = 14; i, j = np.meshgrid(np.arange(n + 1), np.arange(n + 1), indexing='ij'); v = (np.asarray(P0) + i.reshape(-1, 1) / n * np.asarray(U) + j.reshape(-1, 1) / n * np.asarray(W)).astype(np.float32); a = (i[:-1, :-1] * (n + 1) + j[:-1, :-1]).ravel(); f = np.concatenate([np.stack([a, a + n + 1, a + n + 2], 1), np.stack([a, a + n + 2, a + 1], 1)]).astype(np.int32); uv = np.stack([(i.ravel() / n * np.linalg.norm(U) / 2.4), (j.ravel() / n * np.linalg.norm(W) / 2.4)], 1).astype(np.float32); return v, f, np.tile(np.asarray(N, np.float32), (len(v), 1)), uv
_stone = None
def hall(e, wide=3.4, long=9., high=3.):
    # A passage round the player, who stands at e and looks along +Y. Only what is before the eye.
    global _stone
    if _stone is None: c = np.tile(roam.slabs(), (4, 4, 1)); _stone = Skin(c, .82)
    y0 = e[1] + .12; L = []
    for P0, U, W, N in (((-wide / 2, y0, 0), (wide, 0, 0), (0, long, 0), (0, 0, 1)), ((-wide / 2, y0, 0), (0, long, 0), (0, 0, high), (1, 0, 0)), ((wide / 2, y0, 0), (0, long, 0), (0, 0, high), (-1, 0, 0)), ((-wide / 2, y0 + long, 0), (wide, 0, 0), (0, 0, high), (0, -1, 0))): v, f, n, uv = wall(P0, U, W, N); L.append((v, f, n, uv / 4, f, _stone))
    return L
def seen_by(b, W, gap, lamps, res=(1200, 675), high=1.62, turn=0, up=0.):
    # The creature stands gap metres off (its nearest point to the player's eye) and faces them; they look at its head and chest.
    q = b.look(W); v = np.concatenate([x[0] for x in q[:1]]); c, s_ = cos(radians(turn)), sin(radians(turn)); Z = np.array([[c, -s_, 0], [s_, c, 0], [0, 0, 1]], np.float32); lift = np.array((0, 0, up), np.float32); o = v @ Z.T + lift; front = float(np.quantile(o[:, 1], .003)); e = V(0, front - gap, high); top = float(o[:, 2].max()); L = [((x[0] @ Z.T + lift).astype(np.float32), x[1], (x[2] @ Z.T).astype(np.float32), *x[3:5], x[5]) for x in q]
    for x in L: x[5].tan = None if x[5].tan is None else (x[5].tan @ Z.T).astype(np.float32)
    at = V(0, front + .25 * np.ptp(o[:, 1]) * .5, min(top * .72, high + .5)); pitch = degrees(atan2(at[2] - e[2], at[1] - e[1])); at = e + unit(at - e) * 4
    # The renderer looks along its own way in space, whichever way the creature faces.
    dark = dict(key=((-.3, .3, -.7), (.5, .5, .6), .10), fill=((.8, 0, -.5), (.5, .5, .6), .05), rim=((.5, .4, .7), (.5, .5, .6), .05), rim2=((-.7, .2, .6), (.5, .5, .6), .05), sky=((.020, .021, .024), (.012, .011, .010)))
    im = studio(L + hall(e), e, at, lens=FP, res=res, light=dark, back=(.002, .002, .003), shadows=False, lamps=[(e + V(*l), c_, p, r) for l, c_, p, r in lamps], expose=1.25); im = np.ascontiguousarray(im).copy(); return cv2.putText(im, f'{gap:.1f} m, looks {pitch:+.0f} deg', (12, res[1] - 14), 0, .55, (210, 215, 220), 1, cv2.LINE_AA)
TR = [((-1.3, .5, .55), (1, .50, .20), 17., 9.), ((1.4, 3.4, .5), (1, .46, .18), 10., 8.)]; TB = [((1.3, .5, .55), (.28, .55, 1), 17., 9.), ((-1.4, 3.4, .5), (.25, .5, 1), 10., 8.)]
HOVER = dict(bat=1.45)          # how high it flies, as in BestiaryImport.cs
def label(im, s): return cv2.putText(np.ascontiguousarray(im).copy(), s, (12, 26), 0, .7, (215, 220, 225) if im[:40, :200].mean() < 128 else (30, 30, 30), 1, cv2.LINE_AA)
def review(kind, only=None, to=None):
    m = importlib.import_module(kind); b = pickle.load(open(f'/tmp/{kind}.pkl', 'rb')); d = to or os.path.join(ship.SHOWN, kind); os.makedirs(d, exist_ok=True); S = m.SHOTS; want = lambda k: only is None or k in only; put = lambda n, i: (cv2.imwrite(f'{d}/review_{n}.jpg', i, [1, 91]), print(f'{d}/review_{n}.jpg', flush=True))
    R, m = whole.body(kind, m, b); st = getattr(m, 'STAND', STAND.get(kind, ('Idle', 0))); air = sway.Swing(b); W = R.world(*st)
    if air.C:
        for _ in range(30): W = air.step(R.world(*st), 1 / 30)
    lo, hi = b.bend(W)[0].min(0), b.bend(W)[0].max(0); c = (lo + hi) / 2; w = max(hi - lo) * 1.12; far_ = 6.; T = [('front', (0, -far_, .4)), ('side', (-far_, 0, .4)), ('rear', (0, far_, .4)), ('three quarters', (-far_ * .62, -far_ * .74, 1.5))]; T = [(n, (c + V(*e), c, w)) for n, e in T]
    if want('turn'): put('1_turn', sheet_of([label(view(b, *s, res=(900, 900), pose=W), n) for n, s in T], 2))
    if want('clay'): put('2_clay', sheet_of([label(view(b, *s, res=(900, 900), pose=W, clay='form'), n) for n, s in T], 2))
    if want('close'): q = T[3][1]; put('3_close', sheet_of([label(view(b, *S[3], res=(1000, 850)), 'head'), label(view(b, *S[5], res=(1000, 850)), 'material')] + [label(studio(b.look(W), q[0], q[1], res=(1000, 850), ortho=q[2] * 1.1, light=l, back=(.004, .004, .005), shadows=1536), n) for n, l in (('red torch', RED), ('blue torch', BLUE))], 2))
    if want('shape'):
        v, f, n = man(); x = lo[0] - .45; L = b.look(W) + [((v + np.array((x, 0, 0), np.float32)).astype(np.float32), f, n, np.zeros((len(v), 2), np.float32), f, Skin(np.full((4, 4, 3), .22, np.float32), .7))]; h = max(hi[2], 1.8); mid = V((x - .3 + hi[0]) / 2, 0, h / 2); scale = studio(L, mid + V(-1.6, -6, .5), mid, res=(900, 800), ortho=max(hi[0] - x + .7, h * 1.15) * 1.05, light=STUDIO, back=(.05, .055, .06), shadows=1536)
        put('4_shape', sheet_of([label(outline(b, s, (900, 800), W), n) for n, s in (T[0], T[1], T[3])] + [label(wire(b, S[0], (900, 800)), f'{len(b.f)} triangles' + (f' and {len(b.pelt.f)} of hair' if getattr(b, 'pelt', None) is not None else '')), label(wire(b, S[3], (900, 800)), 'head'), label(scale, f'beside a player of 1.80 m; it is {hi[2]:.2f} m high')], 3))
    if want('first'): put('5_first', sheet_of([seen_by(b, W, g, t, turn=a, up=HOVER.get(kind, 0.)) for g, t, a in ((2.4, TR, 0), (1.5, TR, 25), (1.5, TB, -20), (.8, TB, 0))], 2))
    if want('before'):
        p = f'/mnt/project-files/bestiary/photos/{NAMES[kind]}.jpg'
        if os.path.exists(p): import portraits; portraits.photo(kind, '/tmp/w'); a, z = cv2.imread(p), cv2.imread(f'/tmp/w/{NAMES[kind]}.jpg'); put('6_before_after', sheet_of([label(cv2.resize(a, (1000, 1000), interpolation=cv2.INTER_AREA), 'before'), label(cv2.resize(z, (1000, 1000), interpolation=cv2.INTER_AREA), 'after')], 2))
if __name__ == '__main__':
    a = sys.argv[1:]; only = a[a.index('only') + 1].split(',') if 'only' in a else None; to = a[a.index('to') + 1] if 'to' in a else None; ks = [k for k in a if k in NAMES]
    for k in ks:
        with turn.take(1): review(k, only, to)
