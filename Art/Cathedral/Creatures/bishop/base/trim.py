# Keeps only the shape targets that somebody here is made with:  python3 trim.py <full human.npz> human.npz
import sys, os, importlib.util, numpy as np
HERE = os.path.dirname(os.path.abspath(__file__)); ALL = os.path.join(HERE, '..', '..'); os.environ['BISHOP_BASE'] = os.path.abspath(sys.argv[1]); out = os.path.abspath(sys.argv[2]); sys.path[:0] = [os.path.join(HERE, '..'), ALL, os.path.join(ALL, 'saint')]
import human
used = set(); add = human.Human.add
def note(s, name, k=1.): used.update({name, name.replace('/l-', '/r-').replace('-left-', '-right-')}); return add(s, name, k)
human.Human.add = note
def load(name, path): s = importlib.util.spec_from_file_location(name, path); m = importlib.util.module_from_spec(s); s.loader.exec_module(m); return m
import flesh; flesh.man(); print('the Sea Bishop', len(used), flush=True)
for k in ('penitent', 'immured'): load(k + '_build', os.path.join(ALL, k, 'build.py')).make(); print(k, len(used), flush=True)
import figure, head; man = figure.model(); B, _ = figure.stand(man); head.faces(man, B); print('the Saint', len(used), flush=True)
z = dict(np.load(os.environ['BISHOP_BASE'])); names = [str(x) for x in z['targets']]; keep = [i for i, n in enumerate(names) if n in used]; off = z['to']; ti = [z['ti'][off[i]:off[i + 1]] for i in keep]; td = [z['td'][off[i]:off[i + 1]] for i in keep]; z['targets'] = np.array([names[i] for i in keep]); z['to'] = np.concatenate([[0], np.cumsum([len(x) for x in ti])]).astype(np.int64); z['ti'] = np.concatenate(ti); z['td'] = np.concatenate(td); np.savez_compressed(out, **z); print(len(keep), 'targets', os.path.getsize(out) // 1000, 'kB')
