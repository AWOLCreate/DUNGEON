# Which joints jump: turn far between two frames and neither before nor after, the way the trial in the game counts it (BestiaryTrial.Mark).
#   python3 forge/jumps.py [hound ...]        every joint of every clip, tongues, wings and feelers too
import os, sys
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path[:0] = [os.path.join(HERE, '..', 'beasts'), HERE]
import numpy as np
from steady import angle, local
ALL = 'hound alpha shadow burrower bat scavenger armored trickster skeleton knight brute ancient cursed crystalback sentinel spider broodmother deepcrawler mimic'.split()
def turns(rig, clip, b): q = local(rig, clip[1], b); return angle(np.einsum('nij,nkj->nik', q[1:], q[:-1]))
def jumps(rig, most=40, share=.3):
    out = []
    for n, c in rig.clips.items():
        if len(c[1]) < 5: continue
        for b in rig.names:
            if not rig.B[b][1]: continue
            d = turns(rig, c, b); p = np.r_[d[-1] if c[3] else 0, d[:-1]]; q = np.r_[d[1:], d[0] if c[3] else 0]
            for f in np.flatnonzero((d > most) & (p < share * d) & (q < share * d)): out.append((n, b, int(f), round(float(d[f])), round(float(p[f])), round(float(q[f]))))
    return out
if __name__ == '__main__':
    import whole
    for k in sys.argv[1:] or ALL:
        R, _ = whole.body(k); j = jumps(R); top = max((float(turns(R, c, b).max()), n, b) for n, c in R.clips.items() if len(c[1]) > 4 for b in R.names if R.B[b][1])
        print(f'{k}: {len(j)} jumps' + ''.join(f'\n   {n} {b} frame {f}: {a} ({p} before, {q} after)' for n, b, f, a, p, q in j) + f'\n   most in one frame: {top[0]:.0f} {top[1]} {top[2]}', flush=True)
