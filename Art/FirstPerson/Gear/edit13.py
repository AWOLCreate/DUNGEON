f='pieces.py'; s=open(f).read()
i=s.index("        xs, zs = np.arange(-44., 46.1, 2.)"); j=s.index("        def soft(H, k):")
s=s[:i]+'''        xs, zs = np.arange(-44., 46.1, 2.), np.arange(0., 98.1, 2.); H = np.full((len(xs), len(zs)), -99.); V = B.V      # the highest point of the arm's own mesh over each grid point
        for f in B.F:
            q = V[f]
            if q[:, 2].max() < -1 or q[:, 2].min() > 99 or q[:, 1].max() < -8 or np.abs(q[:, 0]).min() > 47: continue
            for t in ((0, 1, 2), (0, 2, 3)):
                a, b, c = q[list(t)]; d = (b[0] - a[0]) * (c[2] - a[2]) - (b[2] - a[2]) * (c[0] - a[0])
                if abs(d) < 1e-6: continue
                lo, hi = np.minimum(np.minimum(a, b), c), np.maximum(np.maximum(a, b), c); I = np.nonzero((xs >= lo[0] - .01) & (xs <= hi[0] + .01))[0]; K = np.nonzero((zs >= lo[2] - .01) & (zs <= hi[2] + .01))[0]
                for i in I:
                    for k in K:
                        u = ((xs[i] - a[0]) * (c[2] - a[2]) - (zs[k] - a[2]) * (c[0] - a[0])) / d; w = ((b[0] - a[0]) * (zs[k] - a[2]) - (b[2] - a[2]) * (xs[i] - a[0])) / d
                        if u > -.01 and w > -.01 and u + w < 1.01: H[i, k] = max(H[i, k], a[1] + u * (b[1] - a[1]) + w * (c[1] - a[1]))
        H = np.maximum(H, H.max(0, keepdims=True) - 22)
'''+s[j:]
open(f,'w').write(s)
