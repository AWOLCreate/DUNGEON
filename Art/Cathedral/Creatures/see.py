# Any creature here in any of its clips, as rows of small pictures:   python3 see.py <folder> <Clip,Clip,…> <out.png> [pictures in a row]
# (its build.py has make(), its acts.py has its clips; the painted body is kept in /tmp until a source changes)
import sys, os, time, pickle, importlib.util
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
import numpy as np, cv2
def load(name, path): s = importlib.util.spec_from_file_location(name, path); m = importlib.util.module_from_spec(s); s.loader.exec_module(m); return m
def body(folder, scale=.25):
    keep = f'/tmp/see_{folder}.pkl'; new = max(os.path.getmtime(os.path.join(HERE, folder, f)) for f in os.listdir(os.path.join(HERE, folder)) if f.endswith('.py') and f != 'acts.py'); b = load('see_build', os.path.join(HERE, folder, 'build.py'))
    if os.path.exists(keep) and os.path.getmtime(keep) > new: return b, pickle.load(open(keep, 'rb'))
    C = b.make(); C.paint(scale); [(setattr(p, 'mat', None), setattr(p, 'bone', None), p.more.clear()) for ps, _ in C.sheets.values() for p in ps]; pickle.dump(C, open(keep, 'wb')); return b, C
def main(folder, names, out, n=6, w=300, h=280):
    T = time.time(); A = load('see_acts', os.path.join(HERE, folder, 'acts.py')); b, C = body(folder); import maker; studio = maker.studio; view = getattr(b, 'SEE', ((-2, -3, 1.4), (0, 0, .6), 2.)); rows = []; clips = A.anatomy.clips
    for c in names.split(','):
        tr = clips[c][1]; ims = []; N = len(tr) - 1; posed = lambda f: maker.Posed({k: np.array(tr[f].turn[k].to_matrix()) for k in tr[f].turn}, {k: np.array(tr[f].at[k]) for k in tr[f].at}); swung = {}
        if os.environ.get('HANG'):
            # With what hangs from it swinging, as TideSway has it: a loop is run through twice first.
            import hangs; hg = hangs.Hangs(C.B, [g * getattr(b, 'SCALE', 1.) if folder == 'immured' else g for g in getattr(b, 'GUARDS', [])], floor=0. if folder == 'immured' else None); hg.wind = np.array((0, float(os.environ.get('WIND', dict(Walk=1.9 * 2.75 * .5, Run=5.2).get(c, 0)) if folder == 'immured' else 0), 0)); loop = A.anatomy.loops.get(c); water = float(os.environ.get('WATER', -9))
            for f in (list(range(N)) * 2 if loop else [0] * 30) + list(range(N + 1)): swung[f] = hg.step(posed(f), 1 / 30, water)
        for u in np.linspace(0, 1, n):
            f = int(round(u * N)); P = swung.get(f) or posed(f); im = studio(C.look(P), np.array(view[0], float), np.array(view[1], float), res=(w, h), ortho=view[2], ss=1, shadows=0, back=(.05, .06, .065)); im = np.ascontiguousarray(im).copy(); cv2.putText(im, f'{c} {f / 30:.2f}', (4, 14), 0, .42, (255, 255, 255), 1); ims.append(im)
        rows.append(np.concatenate(ims, 1))
    cv2.imwrite(out, np.concatenate(rows, 0)); print(round(time.time() - T, 1), 's')
if __name__ == '__main__': main(sys.argv[1], sys.argv[2], sys.argv[3], *map(int, sys.argv[4:]))
