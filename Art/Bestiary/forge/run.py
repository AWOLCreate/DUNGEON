# python3 run.py hound clay        the shapes alone, quickly
#                      paint        laid out and painted (add "half" for a quick look)
#                      move Walk,Run [n]   film strips
#                      check        reach, timing and the floor
#                      film         the film of its motions again, alone
#                      blows        only the figures of its blows, into moves.json
#                      ship [still] game files, read back; pictures and (unless still) a film for people
import sys, os, time, json, importlib, subprocess
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path[:0] = [os.path.join(HERE, '..', 'beasts'), HERE]
from forge import *
import pelt, anim, ship, forge, whole, sway, turn
HEAVY = ('paint', 'ship', 'film', 'move', 'check', 'clay')
TORCH = dict(key=((-.35, .25, -.75), (1, .58, .26), 4.2), fill=((.85, .05, -.5), (.25, .33, .5), .25), rim=((.55, .45, .70), (.35, .5, .8), .9), rim2=((-.75, .20, .62), (.3, .4, .6), .3), sky=((.02, .024, .03), (.02, .015, .01)))
def lit(b, shot, light, back, res=(800, 700), **k): e, a, w = shot; return studio(b.look(**k), np.asarray(e, float), np.asarray(a, float), res=res, ortho=w, light=light, back=back, shadows=1536)
def wire(b, shot, res=(1000, 800)):
    im = view(b, *shot, res=res, clay='form'); e, a, w = (np.asarray(x, float) for x in shot); d = unit(a - e); r = unit(np.cross(d, (0, 0, 1))); u = np.cross(r, d); k = res[0] / float(w); p = b.v - a; xy = np.stack([(p @ r) * k + res[0] / 2, res[1] / 2 - (p @ u) * k], 1); z = p @ d; f = b.f; fn = np.cross(b.v[f[:, 1]] - b.v[f[:, 0]], b.v[f[:, 2]] - b.v[f[:, 0]]); sel = (fn @ d) < 0; front = f[sel]; hid = b.hid[sel] if getattr(b, 'hid', None) is not None and len(b.hid) == len(f) else np.full(len(front), -1); o = np.argsort(-z[front].mean(1)); hid = hid[o]; over = im.copy(); pts = (xy[front[o]] * 16).astype(np.int32)
    base = im.copy()
    for t, h in zip(pts, hid): q = t.reshape(-1, 1, 2); c = tuple(int(x) for x in base[min(max(int(q[:, 0, 1].mean() / 16), 0), res[1] - 1), min(max(int(q[:, 0, 0].mean() / 16), 0), res[0] - 1)]); cv2.fillPoly(over, [q], c, cv2.LINE_AA, 4); [cv2.line(over, tuple(map(int, t[i])), tuple(map(int, t[(i + 1) % 3])), (70, 45, 25), 1, cv2.LINE_AA, 4) for i in range(3) if i != h]
    return over
def outline(b, shot, res=(500, 440), pose=None):
    # Its shape alone, strands and all: black against white.
    e, a, w = (np.asarray(x, float) for x in shot); black = np.zeros((4, 4, 3), np.float32); off = {k: ((.31, .17, -.4), (0, 0, 0), 0) for k in ('key', 'fill', 'rim', 'rim2')}; off['sky'] = ((0, 0, 0), (0, 0, 0)); L = [(v, f, n, t, ft, Skin(black, 1., alpha=k.alpha)) for v, f, n, t, ft, k in b.look(pose)]; return studio(L, e, a, res=res, ortho=float(w), light=off, back=(1, 1, 1), shadows=False)
def reel(kind, names, path, fps, res):
    m = importlib.import_module(kind); b = pickle.load(open(f'/tmp/{kind}.pkl', 'rb')); R, m = whole.body(kind, m, b); st = m.STAGE; q = ship.lighter(b, .5); b.v, b.n, b.t, b.f, b.w = q['v'], q['n'], q['uv'], q['f'], q['w']; b.tn = tangents(b.v, b.f, b.t); b.R = {k: (cv2.resize(x, None, fx=.5, fy=.5, interpolation=cv2.INTER_AREA) if x.dtype != bool else x) for k, x in b.R.items()}
    ff = subprocess.Popen(['ffmpeg', '-y', '-loglevel', 'error', '-f', 'rawvideo', '-pix_fmt', 'bgr24', '-s', f'{res[0]}x{res[1]}', '-r', str(fps), '-i', '-', '-c:v', 'libx264', '-pix_fmt', 'yuv420p', '-crf', '20', path], stdin=subprocess.PIPE)
    for nm in names:
        L, *_, loop = R.clips[nm]; T = L * (max(1, round(1.3 / L)) if loop else 1); im = None
        for i in range(max(2, int(T * fps))): im = np.ascontiguousarray(view(b, st['eye'], st['at'], st['wide'], res=res, pose=R.world(nm, (i / fps) % L if loop else min(L, i / fps))), np.uint8).copy(); cv2.putText(im, nm, (12, 24), 0, .65, (240, 240, 240), 1, cv2.LINE_AA); ff.stdin.write(im.tobytes())
        if not loop: [ff.stdin.write(im.tobytes()) for _ in range(3)]
    ff.stdin.close(); ff.wait()
def film(kind, R, path, fps=15, res=(560, 420)):
    # Four at once, joined at the end.
    n = list(R.clips); w = [R.clips[k][0] if not R.clips[k][3] else max(1.3, R.clips[k][0]) for k in n]; c = np.cumsum(w) / sum(w) * 4; g = [[k for k, x in zip(n, c - 1e-6) if int(x) == i] for i in range(4)]; g = [q for q in g if q]; env = dict(os.environ, OMP_NUM_THREADS='1'); ps = [subprocess.Popen([sys.executable, __file__, kind, 'reel', ','.join(q), f'/tmp/{kind}_{i}.mp4', str(fps), *map(str, res)], env=env) for i, q in enumerate(g)]; [p.wait() for p in ps]; open(f'/tmp/{kind}.txt', 'w').write(''.join(f"file '/tmp/{kind}_{i}.mp4'\n" for i in range(len(g)))); subprocess.run(['ffmpeg', '-y', '-loglevel', 'error', '-f', 'concat', '-safe', '0', '-i', f'/tmp/{kind}.txt', '-c', 'copy', path])
def sway_book(name, J):
    import fcntl; p = os.path.join(ship.HOME, 'sway.json')
    with open('/tmp/moves.lock', 'w') as lk: fcntl.flock(lk, fcntl.LOCK_EX); A = json.load(open(p)) if os.path.exists(p) else {}; A[name] = J; t = p + '.new'; f = open(t, 'w'); json.dump(A, f, indent=None, separators=(',', ':')); f.close(); os.replace(t, p)
def pictures(kind, m, b, R, say=print):
    d = os.path.join(ship.SHOWN, kind); os.makedirs(d, exist_ok=True); S = m.SHOTS; w = lambda n, i: cv2.imwrite(f'{d}/{n}.jpg', i, [1, 90])
    w('1_painted', sheet_of([view(b, *s, res=(800, 700)) for s in S], 3)); w('2_clay', sheet_of([view(b, *s, res=(800, 700), clay='form') for s in S], 3)); w('3_wire_torch', sheet_of([wire(b, S[0]), wire(b, S[3]), lit(b, S[0], TORCH, (.004, .004, .005), (1000, 800)), lit(b, S[3], TORCH, (.004, .004, .005), (1000, 800))], 2)); ship.distance(b, m.NAME, f'{d}/4_distance.jpg', **{**m.STAGE, 'eye': S[0][0]}); w('5_silhouette', sheet_of([outline(b, s) for s in S[:3]], 3)); say('pictures'); anim.strip(b, R, list(m.STRIKES), f'{d}/6_blows.jpg', n=9, clay=False, res=(260, 220), **m.STAGE); say('strips')
def main(kind, what, *rest):
    if what == 'reel': return reel(kind, rest[0].split(','), rest[1], int(rest[2]), (int(rest[3]), int(rest[4])))
    m = importlib.import_module(kind); forge.WEB.update(bones=m.B, rings=getattr(m, 'RINGS', ())); T = time.time(); say = lambda s: print(f'{time.time() - T:.0f}s {s}', flush=True); pk = f'/tmp/{kind}.pkl'; out = f'/tmp/{kind}.jpg'
    if what == 'clay': b = m.build(layout=False); quick(b, m.SHOTS, out, colours=getattr(m, 'TINT', None), pelt=pelt.Pelt(*m.pelt()) if hasattr(m, 'pelt') else None); return say('clay')
    if what == 'paint': b = m.build(); b.paint(.5 if 'half' in rest else 1); setattr(b, 'pelt', pelt.Pelt(*m.pelt()).lay(b) if hasattr(m, 'pelt') else None); sway.hang(b, kind); save(b, pk); say('painted'); cv2.imwrite(out, sheet_of([view(b, *s, res=(800, 700)) for s in m.SHOTS], 3)); return say(out)
    if what == 'blows': R, m = whole.body(kind, m); ship.restate(m.NAME, m.STRIKES, R); return say('blows restated')
    b = pickle.load(open(pk, 'rb')); R, m = whole.body(kind, m, b, say=True)
    if what == 'film': return film(kind, R, os.path.join(ship.SHOWN, kind, 'moves.mp4')) or say('film')
    if what == 'move': st = dict(m.STAGE); anim.strip(b, R, rest[0].split(','), out, n=int(rest[1]) if len(rest) > 1 else 8, clay=False, **st); return say(out)
    if what == 'check': anim.reaches(R, m.STRIKES, getattr(m, 'FRONT', .35)); low = anim.lowest(b, R); print('through the floor:', {k: v for k, v in low.items() if v[0] < -.03} or 'nothing', '| off it:', {k: v for k, v in low.items() if v[1] > .05} or 'nothing'); return say('checked')
    if what == 'ship':
        sway_book(m.NAME, sway.told(sway.reach(b))); ship.ship(b, R, m.STRIKES, m.NAME); ship.readback(b, R, m.NAME); say('shipped'); pictures(kind, m, b, R, say)
        'still' in rest or (film(kind, R, os.path.join(ship.SHOWN, kind, 'moves.mp4')), say('film'))
if __name__ == '__main__':
    n = 0 if len(sys.argv) < 3 or sys.argv[2] not in HEAVY else 2 if sys.argv[1].capitalize() in forge.BIG and sys.argv[2] in ('paint', 'ship') else 1
    if n:
        with turn.take(n): main(*sys.argv[1:])
    else: main(*sys.argv[1:])
