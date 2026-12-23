# A creature with everything it can do: its own clips, what beasts/lively.py makes of them, and nothing of it under the floor.
import os, sys, pickle, importlib, hashlib
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path[:0] = [os.path.join(HERE, '..', 'beasts'), HERE]
import ground, lively, steady
# What is meant to be out of sight: folded into the chest, under the ground, up on the ceiling.
WORK = os.environ.get('BESTIARY_WORK', '/tmp')          # where painted bodies and finished moves are kept while working
BELOW = dict(mimic=('Dormant', 'Shiver', 'Settle', 'Reveal'), burrower=('Burrow', 'Emerge', 'Erupt', 'Buried'), deepcrawler=('Hang', 'Climb', 'Drop', 'Descend'))
FLOOR = dict(bat=-1.45)
def body(kind, m=None, b=None, say=False):
    # -> (its rig, its module). Kept, as long as nothing it is made from has changed.
    m = m or importlib.import_module(kind); src = [os.path.join(HERE, f) for f in ('anim.py', 'travel.py', 'ground.py', 'flow.py', 'steady.py', 'whole.py')] + [os.path.join(HERE, '..', 'beasts', f) for f in os.listdir(os.path.join(HERE, '..', 'beasts')) if f.endswith('.py') and f not in ('strings.py', 'worn.py')]; skin = f'{WORK}/{kind}.pkl'; key = hashlib.md5((''.join(open(f).read() for f in sorted(src)) + str(os.path.getmtime(skin))).encode()).hexdigest(); keep = f'{WORK}/{kind}_moves.pkl'
    if os.path.exists(keep):
        try: k, clips, ways, antics, strikes, pace, weave = pickle.load(open(keep, 'rb'))
        except Exception: k = None
        if k == key: R = m.rig(); R.clips, R.paths, R.antics, R.pace, R.weave = clips, ways, antics, pace, weave; m.STRIKES = strikes; return R, m
    R = m.rig(); lively.wake(kind, m, R)
    if b is None: b = pickle.load(open(skin, 'rb'))
    R.sunk = ground.settle(R, b, skip=BELOW.get(kind, ()), floor=FLOOR.get(kind, 0.), say=say); steady.steady(R, say=say); steady.soften(R, say=say); ground.settle(R, b, skip=BELOW.get(kind, ()), floor=FLOOR.get(kind, 0.), say=False); steady.soften(R, say=say); from travel import Way, told; R.paths = {n: Way(told(R, n)) for n in R.paths}
    pickle.dump((key, R.clips, R.paths, R.antics, m.STRIKES, R.pace, R.weave), open(keep, 'wb')); return R, m
