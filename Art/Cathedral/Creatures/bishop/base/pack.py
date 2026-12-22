# Takes what he is built on out of a clone of github.com/makehumancommunity/mpfb2 (its data is CC0) and packs it small:
#   python3 -I pack.py <clone> human.npz
# base mesh, the shape targets we might blend, the joints and the skin weights. Nothing of the add-on's code is used.
import sys, os, re, gzip, json, numpy as np
src = os.path.join(sys.argv[1], 'src/mpfb/data'); V, T, F, G, g = [], [], [], [], None; names = []
for l in open(os.path.join(src, '3dobjs/base.obj')):
    p = l.split()
    if not p: continue
    if p[0] == 'v': V.append([float(x) for x in p[1:4]])
    elif p[0] == 'vt': T.append([float(x) for x in p[1:3]])
    elif p[0] == 'g': g = p[1]; names.append(g) if g not in names else None
    elif p[0] == 'f':
        c = [[int(x) - 1 for x in q.split('/')] for q in p[1:]]
        if len(c) == 3: c.append(c[2])
        F.append([x[0] for x in c] + [x[1] for x in c]); G.append(names.index(g))
want = [r'macrodetails/caucasian-male-(young|old)', r'macrodetails/african-male-(young|old)', r'macrodetails/asian-male-(young|old)', r'macrodetails/universal-male-(young|old)-(average|max)muscle-(min|average)weight', r'macrodetails/proportions/male-(young|old)-(average|max)muscle-(min|average)weight-(ideal|uncommon)proportions', r'macrodetails/height/male-(young|old)-(average|max)muscle-(min|average)weight-maxheight',
        r'(nose|mouth|cheek|chin|forehead|head|neck|torso|eyebrows|eyes|ears|stomach|arms|hands|expression|legs|hip|feet|buttocks|pelvis)/.*']
names_t, idx, off, dat = [], [], [0], []
for d, _, fs in sorted(os.walk(os.path.join(src, 'targets'))):
    for f in sorted(fs):
        if not f.endswith('.target.gz'): continue
        k = os.path.relpath(os.path.join(d, f), os.path.join(src, 'targets'))[:-10]
        if not any(re.fullmatch(w, k) for w in want): continue
        i, x = [], []
        for l in gzip.open(os.path.join(d, f), 'rt'):
            p = l.split()
            if len(p) == 4 and p[0].isdigit(): i.append(int(p[0])); x.append([float(q) for q in p[1:]])
        names_t.append(k); idx += i; dat += x; off.append(len(idx))
rig = json.load(open(os.path.join(src, 'rigs/standard/rig.default.json'))); w = json.load(open(os.path.join(src, 'rigs/standard/weights.default.json')))['weights']; bones = list(rig); wi, wv, wb = [], [], []
def joint(e): return e.get('cube_name') or json.dumps({k: v for k, v in e.items() if k != 'default_position'})
for b, l in w.items():
    for i, v in l: wi.append(i); wv.append(v); wb.append(bones.index(b))
vg = json.load(open(os.path.join(src, 'mesh_metadata/basemesh_vertex_groups.json')))
np.savez_compressed(sys.argv[2], v=np.array(V, np.float32), t=np.array(T, np.float32), f=np.array(F, np.int32), g=np.array(G, np.int16), groups=names, targets=names_t, ti=np.array(idx, np.int32), to=np.array(off, np.int64), td=np.array(dat, np.float32), rig=json.dumps(rig), groupranges=json.dumps(vg), wi=np.array(wi, np.int32), wv=np.array(wv, np.float32), wb=np.array(wb, np.int16), bones=bones)
print(len(V), 'verts', len(F), 'faces', len(names_t), 'targets', os.path.getsize(sys.argv[2]) // 1000, 'kB')
