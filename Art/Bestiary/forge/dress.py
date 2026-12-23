# A variant: the creature it is laid over, tinted, with what it wears on it.  python3 forge/dress.py armored clay | paint [half] | move Clip,Clip [n] | ship
import run
from run import *
import worn, fbx, whole
class Dressed:
    # Looks and moves as one creature, though only the worn things are its own.
    def __init__(s, base, own, tint=None, much=0):
        s.base, s.own = base, own; s.B, s.names, s.ix, s.R = base.B, base.names, base.ix, base.R; o = len(base.v); s.v, s.n, s.t, s.w, s.f = np.concatenate([base.v, own.v]), np.concatenate([base.n, own.n]), np.concatenate([base.t, own.t]), np.concatenate([base.w, own.w]), np.concatenate([base.f, own.f + o]); s.tn = np.concatenate([base.tn, own.tn])
        if hasattr(own, 'body'): z = len(base.R['col']); base.R = {**base.R, **{k: cv2.resize(a, (z, z), interpolation=cv2.INTER_LINEAR) for k, a in own.body.items()}}
        elif tint is not None: base.R = {**base.R, 'col': base.R['col'] * srgb(''.join(f'{round(255 * (1 + (c - 1) * much)):02x}' for c in tint)).astype(np.float32)}
    def bend(s, pose): return Beast.bend(s, pose)
    def look(s, pose=None, clay=False, glow=1.): return s.base.look(pose, clay, glow) + s.own.look(pose, clay, glow)
def hide(kind, b, z=2048):
    # The body's colours gone over again for this one of them (worn.HIDES), on the same layout.
    f = worn.HIDES.get(kind)
    if f is None: return None
    R = {k: cv2.resize(b.R[k], (z, z), interpolation=cv2.INTER_AREA) for k in ('col', 'rough', 'metal', 'ao', 'glow')}; o, _, i = raster(np.stack([b.t[:, 0] * z, (1 - b.t[:, 1]) * z], 1).astype(np.float32), None, b.f, np.concatenate([b.v, b.n], 1), z, z, depth=False); k = i >= 0; m = dict(P=o[k][:, :3], N=o[k][:, 3:6], **{q: a[k] for q, a in R.items()}); r = f(m)
    from scipy.ndimage import distance_transform_edt as edt
    near = edt(~k, return_distances=False, return_indices=True)
    for q, a in r.items(): R[q][k] = np.clip(a, .06 if q == 'rough' else .001 if q == 'col' else 0, 1 if q != 'glow' else 9); R[q] = R[q][near[0], near[1]]
    return R
BURN = 2.          # how bright white is in a hide's sheet of light (CreatureVariants.Burn)
def load(kind): base, make, tint, much, scale, size = worn.ALL[kind]; m = importlib.import_module(base); d = pickle.load(open(f'/tmp/v_{kind}.pkl', 'rb')); return Dressed(pickle.load(open(f'/tmp/{base}.pkl', 'rb')), d, tint, much), m
def shots(kind, m): S = list(m.SHOTS); a, b = worn.NEAR[kind]; g = 1.12 if kind in ('ancient', 'cursed') else 1.; w = [(e, (V(*c) + V(0, 0, .10 * (g > 1))), k * g) for e, c, k in S]; return [w[0], w[1], w[2], a, w[4], b]
def main(kind, what, *rest):
    base, make, tint, much, scale, size = worn.ALL[kind]; m = importlib.import_module(base); T = time.time(); say = lambda s: print(f'{time.time() - T:.0f}s {s}', flush=True); out = f'/tmp/v_{kind}.jpg'; S = shots(kind, m)
    if what == 'clay':
        P = make(); b = pickle.load(open(f'/tmp/{base}.pkl', 'rb')); [print(k, len(v), 'parts', sum(len(p.f) for p in v)) for k, v in P.items()]; grey = lambda c: Skin(np.full((4, 4, 3), c, np.float32), .6); L = [(b.v, b.f, b.n, np.zeros((len(b.v), 2), np.float32), b.f, grey(.16))] + [(lambda v, f, n: (v, f, n, np.zeros((len(v), 2), np.float32), f, grey(.30)))(*joined(*[(p.v, p.f) for q in P.values() for p in q]), np.concatenate([p.n for q in P.values() for p in q]))]; say('made')
        cv2.imwrite(out, sheet_of([studio(L, np.asarray(e, float), np.asarray(a, float), res=(800, 700), ortho=w, light=STUDIO, back=(.05, .055, .06), shadows=1536) for e, a, w in S], 3)); return say('clay')
    if what == 'paint':
        P = make(); b = pickle.load(open(f'/tmp/{base}.pkl', 'rb')); keys = list(P); ps = []
        for k in keys: ps += [setattr(p, 'name', p.name) or p for p in P[k]]
        o = Beast(kind, m.B, ps, size, None); o.keys = keys; o.part = np.array([keys.index(k) for k in keys for _ in P[k]]); o.sky = seen([(b.v, b.f), (o.v, o.f)], o.v, o.n); o.paint(.5 if 'half' in rest else 1); h = hide(kind, b); h is None or setattr(o, 'body', h); save(o, f'/tmp/v_{kind}.pkl'); d, _ = load(kind); say('painted'); cv2.imwrite(out, sheet_of([view(d, *s, res=(800, 700)) for s in S], 3)); return say(out)
    d, m = load(kind); st = dict(m.STAGE)
    if what == 'move': anim.strip(d, whole.body(base, m)[0], rest[0].split(','), out, n=int(rest[1]) if len(rest) > 1 else 8, clay=False, **st); return say(out)
    if what == 'ship':
        o = d.own; dest = os.path.join(ship.GAME, 'Variants'); os.makedirs(dest, exist_ok=True); name = kind.capitalize(); M = {}; tri = {}
        for i, sh in enumerate((1, .5, .22)):
            if i == 2: fb = ship.far(o, 3000, 256); q = dict(v=fb.v, n=fb.n, uv=fb.t, f=fb.f, w=fb.w)          # a skin of its own, as the creature has
            else: q = ship.lighter(o, sh, 3) if i else dict(v=o.v, n=o.n, uv=o.t, f=o.f, w=o.w)
            for j, k in enumerate(o.keys):          # which piece a face is of: by the bone that carries it
                c = o.ix[k.split('__')[1]]; f = q['f'][q['w'][q['f'][:, 0], c] > .5]; u = np.unique(f); r = np.full(len(q['v']), -1); r[u] = np.arange(len(u)); M[f'{k}_LOD{i}'] = dict(v=q['v'][u], n=q['n'][u], uv=q['uv'][u], f=r[f].astype(np.int32), mat=name + ('_WornFar' if i == 2 else '_Worn')); tri.setdefault(k, []).append(len(f))
        if hasattr(o, 'body'):
            H = o.body; g8 = lambda a: np.clip(a * 255 + .5, 0, 255).astype(np.uint8); a = np.zeros((*H['ao'].shape, 4), np.uint8); a[..., 2], a[..., 1], a[..., 3] = g8(H['metal']), g8(H['ao']), g8(1 - H['rough']); cv2.imwrite(f'{dest}/{name}_Body_Color.jpg', g8(tosrgb(H['col']))[..., ::-1], [1, 93]); cv2.imwrite(f'{dest}/{name}_Body_Mask.png', cv2.resize(a, (1024, 1024), interpolation=cv2.INTER_AREA)); H['glow'].max() > .01 and cv2.imwrite(f'{dest}/{name}_Body_Glow.jpg', g8(tosrgb(np.clip(H['glow'] / BURN, 0, 1)))[..., ::-1], [1, 92])
        n = fbx.write(f'{dest}/{name}.fbx', {}, M, None, material=name + '_Worn'); glow = ship.sheets(o, name + '_Worn', dest); ship.sheets(fb, name + '_WornFar', dest); book = os.path.join(ship.HOME, 'variants.json'); J = json.load(open(book)) if os.path.exists(book) else {}; J[kind] = dict(base=m.NAME, model=name, triangles=tri, glow=round(float(glow), 3)); json.dump(J, open(book, 'w'), indent=1); print(kind, tri)
        w = os.path.join(ship.SHOWN, kind); os.makedirs(w, exist_ok=True); put = lambda n, i: cv2.imwrite(f'{w}/{n}.jpg', i, [1, 90]); put('1_painted', sheet_of([view(d, *s, res=(800, 700)) for s in S], 3)); put('2_clay', sheet_of([view(d, *s, res=(800, 700), clay='form') for s in S], 3)); D = Dressed(d.base, o); D.look = d.look; put('3_wire_torch', sheet_of([wire(D, S[3]), lit(D, S[0], TORCH, (.004, .004, .005), (1000, 800))], 2)); put('5_silhouette', sheet_of([outline(D, s) for s in S[:3]], 3)); R, m = whole.body(base, m); anim.strip(D, R, [k for k in ('Idle', 'Run', 'Death') if k in R.clips] + list(m.STRIKES)[:4], f'{w}/6_poses.jpg', n=8, clay=False, res=(260, 220), **st); return say('shipped')
import json
if __name__ == '__main__': main(*sys.argv[1:])
