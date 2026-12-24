# Everything of every creature into the game, several at a time:
#   python3 forge/export.py                  all nineteen; what is already done and unchanged is left alone, so after an interruption: the same again
#   python3 forge/export.py hound bat        only these
#   python3 forge/export.py --again [kinds]  also what is done
#   python3 forge/export.py --state          who is done, and how long it took and what memory
# For each: model and clips, sheets, far copies, blows and swings (ship.py), read back by another reader, pictures, joining clips (flow.py), hit areas (hits.py).
# At the end, once: fires.py and ledger.py. BESTIARY_OUT=/tmp/x writes to a scratch folder instead of the project.
import os, sys, json, time, hashlib, pickle, subprocess, resource, fcntl
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path[:0] = [os.path.join(HERE, '..', 'beasts'), HERE]
ALL = 'sentinel cursed crystalback brute ancient broodmother deepcrawler mimic knight trickster armored burrower skeleton shadow hound alpha scavenger spider bat'.split()
BIG = 'sentinel cursed crystalback brute ancient broodmother deepcrawler mimic'.split()          # sheets of 4096: two places of the four
OUT = os.environ.get('BESTIARY_OUT'); WORK = os.environ.get('BESTIARY_WORK', '/tmp'); DONE = os.path.join(OUT or WORK, 'exported'); os.makedirs(DONE, exist_ok=True)
def sort_of(kind):
    # What an export is made from: the painted body, its files and motions, and the workshop.
    import whole
    f = [os.path.join(HERE, k + '.py') for k in 'ship afar fbx flow hits sway whole steady played ground travel anim'.split()] + whole.made_of(kind) + [os.path.join(HERE, '..', 'beasts', 'strings.py')]
    skin = f'{WORK}/{kind}.pkl'; return hashlib.md5((''.join(open(x).read() for x in f) + f'{os.path.getmtime(skin)} {os.path.getsize(skin)}').encode()).hexdigest()
def done(kind):
    try: J = json.load(open(f'{DONE}/{kind}.json'))
    except Exception: return None
    return J if J['of'] == sort_of(kind) else None
def one(kind):
    import importlib, forge, whole, ship, sway, flow, hits, turn, run
    with turn.take(2 if kind in BIG else 1):
        t = time.time(); of = sort_of(kind); m = importlib.import_module(kind); forge.WEB.update(bones=m.B, rings=getattr(m, 'RINGS', ())); say = lambda s: print(f'{time.time() - t:.0f}s {s}', flush=True)
        b = pickle.load(open(f'{WORK}/{kind}.pkl', 'rb')); R, m = whole.body(kind, m, b, say=True); say('moves'); name = m.NAME
        run.sway_book(name, sway.told(sway.reach(b))); ship.ship(b, R, m.STRIKES, name); say('shipped'); back = ship.readback(b, R, name); ok = 'all in place' in back; say('read back')
        flow.FLOW = os.path.join(ship.GAME, 'Flow'); flow.BOOK = os.path.join(ship.HOME, 'flow.json'); flow.make(name); say('joining clips')
        J = hits.fill(name, b=b); book = os.path.join(ship.HOME, 'flesh.json')
        with open('/tmp/moves.lock', 'w') as lk:
            fcntl.flock(lk, fcntl.LOCK_EX); A = json.load(open(book)) if os.path.exists(book) else {}; A[name] = J; f = open(book + '.new', 'w'); json.dump({q: A[q] for q in hits.NAMES if q in A}, f, indent=1); f.close(); os.replace(book + '.new', book)
        say('hit areas'); run.pictures(kind, m, b, R, say)
        if not ok: sys.exit(f'{kind}: NOT read back in place')
        json.dump(dict(of=of, seconds=round(time.time() - t), memory=round(resource.getrusage(resource.RUSAGE_SELF).ru_maxrss / 2 ** 20, 1), back=back.strip().splitlines()[-1]), open(f'{DONE}/{kind}.json', 'w')); say('done')
def main(a):
    if a[:1] == ['one']: return one(a[1])
    ks = [k for k in ALL if k in a] or ALL
    if '--state' in a: [print(k, done(k) or 'not done, or changed since') for k in ks]; return
    todo = [k for k in ks if '--again' in a or not done(k)]; print(len(ks) - len(todo), 'done already; to do:', *todo, flush=True); env = dict(os.environ, OMP_NUM_THREADS='2'); t = time.time(); live = {}; bad = []; wait = list(todo); size = lambda k: 2 if k in BIG else 1
    while wait or live:
        for k in list(wait):          # as many as there are places for, the big ones first
            if sum(map(size, live)) + size(k) <= 4: wait.remove(k); live[k] = subprocess.Popen([sys.executable, __file__, 'one', k], stdout=open(f'{DONE}/{k}.log', 'w'), stderr=subprocess.STDOUT, env=env)
        time.sleep(1)
        for k in [k for k, p in live.items() if p.poll() is not None]:
            c = live.pop(k).returncode; r = done(k); print(f'{time.time() - t:.0f}s {k}:', f"{r['seconds']} s, {r['memory']} GB, {r['back']}" if c == 0 and r else f'FAILED, see {DONE}/{k}.log', flush=True); c == 0 and r or bad.append(k)
    if bad: sys.exit('failed: ' + ' '.join(bad))
    for f in ['fires.py'] + ([] if OUT else ['ledger.py']): subprocess.run([sys.executable, os.path.join(HERE, f)], check=True, stdout=subprocess.DEVNULL if f == 'ledger.py' else None)
    print(f'{time.time() - t:.0f}s all of it')
if __name__ == '__main__': main(sys.argv[1:])
