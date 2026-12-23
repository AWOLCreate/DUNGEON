# A creature with everything it can do: its own clips, what beasts/lively.py makes of them, and nothing of it under the floor.
import os, sys, pickle, importlib, hashlib
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path[:0] = [os.path.join(HERE, '..', 'beasts'), HERE]
import ground, lively, steady
WORK = os.environ.get('BESTIARY_WORK', '/tmp')          # where painted bodies and finished moves are kept while working
# What is meant to be out of sight: folded into the chest, under the ground, up on the ceiling.
def made_of(kind):
    # The files a creature is written in: its own and whatever of beasts/ those bring in.
    import re; D = os.path.join(HERE, '..', 'beasts'); have = {f[:-3] for f in os.listdir(D) if f.endswith('.py')}; todo = [kind, 'lively']; got = set()
    while todo:
        k = todo.pop()
        if k in got or k not in have or k in ('strings', 'worn') and k != kind: continue
        got.add(k); todo += [w for l in re.findall(r'^\s*(?:from|import)\s+(.+)$', open(os.path.join(D, k + '.py')).read(), re.M) for w in re.findall(r'\w+', l)]
    return [os.path.join(D, k + '.py') for k in sorted(got)]
BELOW = dict(mimic=('Dormant', 'Shiver', 'Settle', 'Reveal'), burrower=('Burrow', 'Emerge', 'Erupt', 'Buried'), deepcrawler=('Hang', 'Climb', 'Drop', 'Descend'))
FLOOR = dict(bat=-1.45)
def body(kind, m=None, b=None, say=False):
    # -> (its rig, its module). Kept, as long as nothing it is made from has changed.
    m = m or importlib.import_module(kind); src = [os.path.join(HERE, f) for f in ('anim.py', 'travel.py', 'ground.py', 'flow.py', 'steady.py', 'whole.py')] + made_of(kind); skin = f'{WORK}/{kind}.pkl'; key = hashlib.md5((''.join(open(f).read() for f in sorted(src)) + str(os.path.getmtime(skin))).encode()).hexdigest(); keep = f'{WORK}/{kind}_moves.pkl'
    if os.path.exists(keep):
        try: k, clips, ways, antics, strikes, pace, weave = pickle.load(open(keep, 'rb'))
        except Exception: k = None
        if k == key: R = m.rig(); R.clips, R.paths, R.antics, R.pace, R.weave = clips, ways, antics, pace, weave; m.STRIKES = strikes; return R, m
    like = getattr(m, 'BASE', kind); R = m.rig(); lively.wake(like, m, R)          # BASE: the creature a variant is one of; it has its blows and its ways
    if b is None: b = pickle.load(open(skin, 'rb'))
    low = dict(skip=getattr(m, 'BELOW', BELOW.get(like, ())), floor=getattr(m, 'FLOOR', FLOOR.get(like, 0.))); R.sunk = ground.settle(R, b, say=say, **low)
    # No joint leaps; and what that has moved is held over the floor once more.
    steady.steady(R, say=say); steady.soften(R, say=say); ground.settle(R, b, say=False, **low); steady.soften(R, say=say); from travel import Way, told; R.paths = {n: Way(told(R, n)) for n in R.paths}
    pickle.dump((key, R.clips, R.paths, R.antics, m.STRIKES, R.pace, R.weave), open(keep, 'wb')); return R, m
