# A creature with everything it can do: its own clips, what beasts/lively.py makes of them, and nothing of it under the floor.
import os, sys, pickle, importlib, hashlib
import numpy as np
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path[:0] = [os.path.join(HERE, '..', 'beasts'), HERE]
import ground, lively, steady, played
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
UNFOLD = dict(mimic=('Reveal', 'Settle'))
def body(kind, m=None, b=None, say=False):
    # -> (its rig, its module). Kept, as long as nothing it is made from has changed.
    m = m or importlib.import_module(kind); src = [os.path.join(HERE, f) for f in ('anim.py', 'travel.py', 'ground.py', 'flow.py', 'steady.py', 'played.py', 'whole.py')] + made_of(kind); skin = f'{WORK}/{kind}.pkl'; key = hashlib.md5((''.join(open(f).read() for f in sorted(src)) + str(os.path.getmtime(skin))).encode()).hexdigest(); keep = f'{WORK}/{kind}_moves.pkl'
    if os.path.exists(keep):
        try: k, clips, ways, antics, strikes, pace, weave = pickle.load(open(keep, 'rb'))
        except Exception: k = None
        if k == key: R = m.rig(); R.clips, R.paths, R.antics, R.pace, R.weave = clips, ways, antics, pace, weave; m.STRIKES = strikes; return R, m
    like = getattr(m, 'BASE', kind); R = m.rig(); lively.wake(like, m, R)          # BASE: the creature a variant is one of; it has its blows and its ways
    if b is None: b = pickle.load(open(skin, 'rb'))
    low = dict(skip=getattr(m, 'BELOW', BELOW.get(like, ())), floor=getattr(m, 'FLOOR', FLOOR.get(like, 0.))); R.sunk = ground.settle(R, b, say=say, **low)
    for n in UNFOLD.get(like, ()): ground.settle(R, b, names=[n], reach=0, say=say, floor=-.045)          # legs that come out under it lift it; the splinters of its floor may stay in the ground
    # No joint leaps; and what that has moved is held over the floor once more.
    steady.steady(R, say=say); steady.soften(R, say=say); ground.settle(R, b, say=False, **low); steady.soften(R, say=say); steady.quiet(R, say=say)
    for again in range(2):          # and whatever that has pressed into the floor comes out of it
        d = ground.depth(R, b, low['floor']); deep = [k for k, v in d.items() if v < -.025 and k not in low['skip']]
        if not deep: break
        ground.settle(R, b, names=deep, say=False, **low); steady.quiet(R, say=False)
    for n in UNFOLD.get(like, ()): ground.settle(R, b, names=[n], reach=0, say=False, floor=-.045)
    # Nor in the game's own pictures, which come at another pace. What is worse for it, a joint or a whole clip, is left as it was.
    was = dict(R.clips); held = ground.depth(R, b, low['floor']); played.even(R, say=say); steady.quiet(R, say=False); now = ground.depth(R, b, low['floor']); deep = [k for k, v in now.items() if v < min(-.025, held[k] - .005)]
    if deep: ground.settle(R, b, names=deep, say=False, **low); steady.quiet(R, say=False); now = ground.depth(R, b, low['floor'])
    import jumps
    for k in {k for k in deep if now[k] < min(-.03, held[k] - .01)}: R.clips[k] = was[k]
    for k in {j[0] for j in jumps.jumps(R)}:
        L, Rs, Ts, loop = R.clips[k]; R.clips[k] = (L, *steady.put(R, Rs, Ts, {j[1]: steady.local(R, was[k][1], j[1]) for j in jumps.jumps(R) if j[0] == k}, np.ones(len(Rs), bool)), loop)
        if any(j[0] == k for j in jumps.jumps(R)): R.clips[k] = was[k]
    if say: print('  lowest after all of it, cm:', {k: round(100 * v) for k, v in ground.depth(R, b, low['floor']).items() if v < -.03} or 'nothing under', flush=True)
    from travel import Way, told; R.paths = {n: Way(told(R, n)) for n in R.paths}
    pickle.dump((key, R.clips, R.paths, R.antics, m.STRIKES, R.pace, R.weave), open(keep, 'wb')); return R, m
