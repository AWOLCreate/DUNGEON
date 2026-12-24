# Does anything come off that was grown on? Two bodies of a mesh that lie on each other over a good stretch at rest (a wing's skin on its arm, a plate on
# its strap) may slide, but may not leave each other. For every such pair: how far nine in ten of their touching points have parted, in every clip.
#   python3 forge/apart.py bat hound ...      the worst pairs, against the creature's size.   BestiaryImport.Whole_ does the same in Unity, with the same limits.
import os, sys
from forge import *
import afar, whole
TOUCH, MANY = .007, 24          # metres apart at rest to count as touching; how many points must
def pairs(b):
    _, first, same = np.unique(np.round(b.v * 1e5).astype(np.int64), axis=0, return_index=True, return_inverse=True); n, own = afar.islands(same.ravel()[b.f], len(first)); v = b.v[first]; d, j = cKDTree(v).query(v, k=12, distance_upper_bound=TOUCH); i = np.repeat(np.arange(len(v)), 12); j = j.ravel(); ok = j < len(v); i, j = i[ok], j[ok]; ok = own[i] < own[j]; i, j = i[ok], j[ok]; key = own[i].astype(np.int64) * n + own[j]
    _, one = np.unique(key * len(v) + i, return_index=True); i, j, key = i[one], j[one], key[one]; u, inv, c = np.unique(key, return_inverse=True, return_counts=True); ok = c[inv] >= MANY; return first[i[ok]], first[j[ok]], np.unique(key[ok], return_inverse=True)[1]
def worst(b, R, times=8, w=None):
    # -> [(how far, clip, a point of the one, a point of the other)] a pair, worst first
    i, j, k = pairs(b); w = b.w if w is None else w; names = list(b.names); n = int(k.max()) + 1 if len(k) else 0; out = [(0., '', 0, 0)] * n; order = np.argsort(k, kind='stable'); cut = np.flatnonzero(np.diff(k[order])) + 1; groups = np.split(order, cut) if n else []; I = np.unique(np.concatenate([i, j])); at = np.full(len(b.v), -1); at[I] = np.arange(len(I)); W = w[I]; V = b.v[I]; up = [names.index(b.B[q][1]) if b.B[q][1] else -1 for q in names]; rest = np.stack([b.B[q][0] for q in names]); turn = np.argsort([len(chain(b.B, q)) for q in names])
    for clip, (L, Rs, Ts, _) in R.clips.items():
        for s in np.linspace(0, len(Rs) - 1, times).astype(int):
            M = np.zeros((len(names), 3, 3)); T = np.zeros((len(names), 3)); have = {q: x for x, q in enumerate(R.names)}
            for x in turn:
                q = names[x]
                if q in have: M[x], T[x] = Rs[s][have[q]], Ts[s][have[q]]
                else: M[x] = M[up[x]]; T[x] = T[up[x]] + M[x] @ (rest[x] - rest[up[x]])
            D = T - np.einsum('nij,nj->ni', M, rest); P = np.einsum('nij,nj->ni', np.einsum('nb,bij->nij', W, M), V) + W @ D; d = np.linalg.norm(P[at[i]] - P[at[j]], axis=1)
            for x, g in enumerate(groups):
                y = float(np.percentile(d[g], 90))
                if y > out[x][0]: out[x] = (y, clip, int(i[g[0]]), int(j[g[0]]))
    return sorted(out, reverse=True)
def chain(B, q):
    c = [q]
    while B[c[-1]][1]: c.append(B[c[-1]][1])
    return c
if __name__ == '__main__':
    import importlib; sys.path[:0] = [os.path.join(HERE, '..', 'beasts')]
    for kind in sys.argv[1:]:
        t = time.time(); b = pickle.load(open(f'{whole.WORK}/{kind}.pkl', 'rb')); R, m = whole.body(kind, None, b); own = np.zeros(len(b.v), int); own[b.f.ravel()] = np.repeat(b.own, 3); size = float(np.ptp(b.v, axis=0).max()); W = worst(b, R); say = [f'{b.pieces[own[p]].name} from {b.pieces[own[q]].name} {d * 100:.0f} cm in {c}' for d, c, p, q in W[:5]]; print(f'{b.name}: {len(W)} pairs touch; worst {W[0][0] / size if W else 0:.0%} of its size: ' + '; '.join(say) + f'  ({time.time() - t:.0f} s)', flush=True); del b
