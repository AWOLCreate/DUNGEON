"""When do its feet come down?      python3 steps.py [Creature ...]
Reads every attack off the creature's own movements (Art/Bestiary) and writes steps.json, which beasts.py puts the footfalls and the landings of slams by:
     feet    [seconds, how high the foot was (metres)] until the blow is let go
     after   the same from then on, seconds after it was let go
     land    when the weight comes down, seconds after the blow was let go (only where something falls from more than 40 cm)
Prints when each body meets the floor as it dies. Run it again when movements change, then make.py. Needs what Art/Bestiary/forge needs."""
import importlib, json, os, sys
import numpy as np
HERE = os.path.dirname(os.path.abspath(__file__)); BEASTS = os.path.abspath(os.path.join(HERE, '../../Bestiary'))
sys.path[:1] = [os.path.join(BEASTS, 'beasts'), os.path.join(BEASTS, 'forge')]          # not from here: Art/Cathedral has a kit.py of its own
OWN = dict(Ancient=('AncientBrute', ('Smash', 'Quake')))          # variants whose own bodies strike at other times than their kin's
NEAR = .05; LATE = .02          # a foot counts as down this close to its floor (metres), and stands that much later (seconds)

def rig(kind):
    import lively
    m = importlib.import_module(kind.lower()); R = m.rig(); lively.wake(getattr(m, 'BASE', kind.lower()), m, R); return R

def downs(R, clip, hands):
    """[seconds, height it came from], feet (or hands) that come down together taken as one."""
    length, _, T, _ = R.clips[clip]; t = np.linspace(0, length, len(T)); found = []
    for limb, l in R.limbs.items():
        if limb.startswith('Hand') != hands or l.c[-1] not in R.names: continue
        z = T[:, R.names.index(l.c[-1]), 2]; low = np.median(np.sort(z)[:max(2, len(z) // 5)]); up = z > low + NEAR
        found += [(round(float(t[i]), 2), round(float(z[max(0, i - 8):i].max() - low), 2)) for i in range(1, len(z)) if up[i - 1] and not up[i]]
    out = []
    for a, h in sorted(found):
        if out and a - out[-1][0] <= .05: out[-1][1] = max(out[-1][1], h)
        else: out.append([a, h])
    return out

def falls(R, clip):
    """[seconds, metres a second]: where the body as a whole stops falling."""
    length, _, T, _ = R.clips[clip]; t = np.linspace(0, length, len(T)); v = np.gradient(T.mean(1)[:, 2], t); out = []
    for i in range(1, len(v) - 1):
        if v[i] < -.25 and v[i] <= v[i - 1] and v[i] < v[i + 1]: out.append((round(float(t[next((j for j in range(i, len(v)) if v[j] >= .3 * v[i]), len(v) - 1)]), 2), round(float(-v[i]), 1)))
    return out

def table(R, moves):
    out = {}
    for m in moves['strikes'] + moves['antics']:
        k = m['id']
        if k not in R.clips: continue
        feet = [[round(a + LATE, 2), h] for a, h in downs(R, k, False)]
        if 'startup' not in m: out[k] = dict(feet=feet); continue
        su, end = m['startup'], m['startup'] + m['active']; o = dict(feet=[f for f in feet if f[0] < su], after=[[round(a - su, 2), h] for a, h in feet if su <= a <= end + .12])
        heavy = [(h, a) for a, h in downs(R, k, False) + downs(R, k, True) if su - .04 < a <= end + .1 and h > .4]
        if heavy: o['land'] = max(0, round(max(heavy)[1] - su + LATE, 2))
        out[k] = o
    return out

if __name__ == '__main__':
    p = os.path.join(HERE, 'steps.json'); moves = json.load(open(os.path.join(BEASTS, 'moves.json'))); out = json.load(open(p)) if os.path.exists(p) else {}
    for kind in sys.argv[1:] or [k for k in moves if os.path.exists(os.path.join(BEASTS, 'beasts', k.lower() + '.py')) and (k in OWN or k not in ('Alpha', 'Shadow', 'Armored', 'Trickster', 'Cursed'))]:
        R = rig(kind); name, few = OWN.get(kind, (kind, None)); out[name] = {k: v for k, v in table(R, moves[kind]).items() if few is None or k in few}; print(kind, 'meets the floor as it dies at', falls(R, 'Death'), flush=True)
    open(p, 'w', newline='\n').write('{\n' + ',\n'.join(json.dumps(k) + ': {\n' + ',\n'.join('  ' + json.dumps(c) + ': ' + json.dumps(v) for c, v in o.items()) + '\n}' for k, o in out.items()) + '\n}\n')
