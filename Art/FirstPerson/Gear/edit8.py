f='piece.py'; s=open(f).read()
a="            for i in fk[k]: b = len(V);"; assert a in s
s=s.replace(a,"            # a long strip is cut into lengths, or it would set the scale of the whole sheet\n            cut = {i: int((np.mean([a for a, _ in s.st[i]]) - lo[0]) // 330) if wide > 480 else 0 for i in fk[k]}; wide += 6 * max(cut.values())\n"+a)
a="uv += [((a - lo[0] + x) / 1000,"; assert a in s
s=s.replace(a,"uv += [((a - lo[0] + x + 6 * cut[i]) / 1000,"); open(f,'w').write(s)
f='pieces.py'; s=open(f).read()
a="        P = c.P; X = c.X; d = P[:, 2] + .42"; assert a in s
s=s.replace(a,"        if 'fid' not in c.X: PT.cloth(c, col, 5, 1.15, .10, 1.); return          # the turned edge\n"+a); open(f,'w').write(s)
