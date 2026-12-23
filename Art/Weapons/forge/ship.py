"""python3 ship.py Name… : makes weapons at full size, writes them into the project, and notes their numbers in /tmp/forge/ship/<Name>.json."""
import sys, json, os, time; from make import *
import export, smith
def smith_about(n): return smith.ARMS[n]['about']
os.makedirs('/tmp/forge/ship', exist_ok=True)
for n in sys.argv[1:]:
    t = time.time(); w = forge(n); f = export.put(w); v = w.full['v']; json.dump(dict(name=n, parts=len(w.parts), tris=[len(m['f']) for m in w.lod], verts=[len(m['v']) for m in w.lod], lo=v.min(0).tolist(), hi=v.max(0).tolist(), density=float(w.scale), fill=float(w.maps['hit'].mean()), glow=bool(w.maps['glow'].max() > .02), size=int(w.maps['col'].shape[0]), materials=sorted({p.mat if isinstance(p.mat, str) else p.name for p in w.parts}), about=smith_about(n)), open(f'/tmp/forge/ship/{n}.json', 'w')); print('   shipped', n, round(time.time() - t, 1), flush=True)
