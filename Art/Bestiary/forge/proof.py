# After an export: does what lies in the game's folders agree with itself?  python3 forge/proof.py [old moves.json to compare the figures of the thirteen with]
# Clips and their lengths, the moment of every blow, the joining clips, sheets the importer asks for, what is left over, loose pieces in the lighter copies, sizes, JSON.
import os, sys, json, glob, subprocess, tempfile
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path[:0] = [os.path.join(HERE, '..', 'beasts'), HERE]
import numpy as np
from export import ALL
OUT = os.environ.get('BESTIARY_OUT'); HOME = OUT or os.path.join(HERE, '..'); GAME = os.path.join(OUT, 'game') if OUT else os.path.join(HERE, '..', '..', '..', 'Assets', 'Resources', 'World', 'Bestiary'); V = 'Alpha Shadow Armored Trickster Ancient Cursed'.split()
def read(f, out=None): return json.loads(subprocess.run(['node', os.path.join(HERE, 'contents.mjs'), f] + ([out] if out else []), capture_output=True, text=True, check=True).stdout)
def loose(folder, name, near=.02):
    # Bodies of a mesh that touch nothing: how many, how far off the furthest is, and what share of the surface that is.
    from scipy.spatial import cKDTree; from scipy.sparse import coo_matrix; from scipy.sparse.csgraph import connected_components
    p = np.fromfile(f'{folder}/{name}.pos', np.float32).reshape(-1, 3); i = f'{folder}/{name}.idx'; f = np.fromfile(i, np.uint32).reshape(-1, 3) if os.path.exists(i) else np.arange(len(p)).reshape(-1, 3); _, a, s = np.unique(np.round(p * 1e4).astype(np.int64), axis=0, return_index=True, return_inverse=True); v = p[a]; g = s.ravel()[f]
    e = np.concatenate([g[:, :2], g[:, 1:]]); n, own = connected_components(coo_matrix((np.ones(len(e), np.int8), (e[:, 0], e[:, 1])), shape=(len(v), len(v))), directed=False); own = own[g[:, 0]]; A, B, C = v[g[:, 0]], v[g[:, 1]], v[g[:, 2]]; area = np.linalg.norm(np.cross(B - A, C - A), axis=1) / 2
    r = np.random.default_rng(1); m = np.maximum(3, np.ceil(area / 6e-5)).astype(int); k = np.repeat(np.arange(len(g)), m); u, w = r.random(len(k)), r.random(len(k)); x = u + w > 1; u[x], w[x] = 1 - u[x], 1 - w[x]; q = np.concatenate([A[k] + (B - A)[k] * u[:, None] + (C - A)[k] * w[:, None], A, B, C]); o = np.concatenate([own[k], own, own, own]); T = cKDTree(q); main = np.bincount(own, area).argmax(); out = []
    for c in range(n):
        if c == main: continue
        z = q[o == c]; z = z[:: max(1, len(z) // 400)]; d = next((d for d in (.004, .01, near, .04, .08, .16, .5) if any((o[j] != c).any() for j in T.query_ball_point(z, d))), 1.)
        if d > near: out.append((d, float(area[own == c].sum() / area.sum())))
    return n, out
def main(old=None):
    import whole; bad = []; J = {n: json.load(open(f'{HOME}/{n}.json')) for n in 'moves flow flesh sway'.split()}; fires = json.load(open(f'{GAME}/Fires.json')); say = lambda x: (bad.append(x), print('   !', x)); used = set()
    for k in ALL:
        n = k.capitalize(); m = J['moves'].get(n)
        if not m: say(f'{n} is not in moves.json'); continue
        R, mod = whole.body(k)
        with tempfile.TemporaryDirectory() as tmp:
            c = read(f'{GAME}/{n}.fbx', tmp); hair = [q for q in c['meshes'] if '_Hair' in q]; L = [loose(tmp, f'{n}_LOD{i}') for i in range(3)]
        used |= {f'{n}.fbx', f'Flow/{n}_Flow.fbx'}
        if set(c['clips']) != set(R.clips): say(f"{n}: clips differ {set(c['clips']) ^ set(R.clips)}")
        off = [q for q in c['clips'] if q in R.clips and abs(c['clips'][q] - R.clips[q][0]) > .002]; off and say(f'{n}: lengths differ {off}')
        if set(c['meshes']) != {f'{n}_LOD{i}' for i in range(3)} | ({f'{n}_Hair_LOD{i}' for i in range(3)} if hair else set()): say(f"{n}: meshes {list(c['meshes'])}")
        tri = [c['meshes'][f'{n}_LOD{i}'] + c['meshes'].get(f'{n}_Hair_LOD{i}', 0) for i in range(3)]; tri != m['triangles'] and say(f"{n}: triangles {tri}, moves.json {m['triangles']}")
        S = {s['id']: s for s in m['strikes']}
        for q, s in S.items():
            t = mod.STRIKES[q]['time']
            if q not in c['clips']: say(f'{n}: no clip for {q}')
            elif s['startup'] + s['active'] > c['clips'][q] + .002 or [s['startup'], s['active'], s['recovery']] != list(t): say(f'{n}: {q} strikes outside its clip')
        F = J['flow'][n]['links']; w = read(f'{GAME}/Flow/{n}_Flow.fbx'); x = {l['clip']: l['beat'] for l in F}
        if set(x) != set(w['clips']): say(f"{n}: joining clips differ {set(x) ^ set(w['clips'])}")
        late = [q for q in x if q in w['clips'] and abs(w['clips'][q] - x[q]) > .002]; late and say(f'{n}: joining clips of another length {late[:4]}')
        for l in F:
            if l['next'] not in S or l['after'] not in S and l['after'] != 'Parried': say(f"{n}: a link to no blow {l['clip']}")
            elif l['after'] in S and l['at'] > c['clips'][l['after']] + .002: say(f"{n}: {l['clip']} begins after its clip")
        want = [f'{n}_{p}_{q}' for p in ('Skin', 'Far') for q in ['Color.jpg', 'Normal.jpg', 'Mask.png'] + (['Glow.jpg'] if m['glow'] > 0 else [])] + ([f'{n}_Hair_{q}' for q in ('Color.png', 'Normal.jpg', 'Mask.png')] if hair else []); gone = [q for q in want if not os.path.exists(f'{GAME}/{q}')]; gone and say(f'{n}: missing {gone}'); used |= set(want)
        n in J['flesh'] or say(f'{n}: no hit areas'); names = set(R.B); lost = {r['bone'] for r in J['flesh'][n]['flesh']} - names; lost and say(f'{n}: hit areas on no bone {lost}')
        for b in [b for b in fires['beasts'] if b['name'] == k]: lost = {r['bone'] for r in b['ribbons'] + b['sparks']} - names; lost and say(f'{n}: fire on no bone {lost}')
        print(f"{n}: {len(c['clips'])} clips, {len(S)} blows, {len(F)} links; {tri[1] / tri[0]:.0%} and {tri[2] / tri[0]:.0%}; hair {'yes' if hair else 'no'}; bodies standing free (near, middle, far): " + ', '.join(f"{len(o)} of {a}" + (f' (up to {max(d for d, _ in o) * 100:.0f} cm, {sum(s for _, s in o):.1%})' if o else '') for a, o in L), flush=True)
    for f in glob.glob(f'{HOME}/*.json') + glob.glob(f'{GAME}/**/*.json', recursive=True): json.load(open(f))
    A = [f for f in glob.glob(f'{GAME}/**/*', recursive=True) if os.path.isfile(f)]; over = [f for f in A if os.path.getsize(f) > 1e8]; over and say(f'over 100 MB: {over}'); print(f'{len(A)} files, {sum(map(os.path.getsize, A)) / 1e6:.0f} MB, the largest {max(map(os.path.getsize, A)) / 1e6:.1f} MB')
    left = sorted(q for q in (os.path.relpath(f, GAME) for f in A) if q not in used and not q.startswith(('Variants/', 'Own/')) and not q.endswith(('.meta', '.mat', '.json', '.prefab', '.asset'))); print('asked for by nothing:', left)
    if old:
        O = json.load(open(old)); diff = []
        for n in O:
            if n in V: continue
            a, b = ({s['id']: s for s in q[n]['strikes']} for q in (O, J['moves'])); a.keys() != b.keys() and diff.append((n, set(a) ^ set(b)))
            diff += [(n, i, q, a[i].get(q), b[i].get(q)) for i in a.keys() & b.keys() for q in a[i].keys() | b[i].keys() if q not in ('way', 'note') and a[i].get(q) != b[i].get(q)]
        print('figures of the thirteen against', old, ':', diff or 'the same')
    print('NOT in order:' if bad else 'all in order', *bad, sep='\n  '); return bool(bad)
if __name__ == '__main__': sys.exit(main(*sys.argv[1:]))
