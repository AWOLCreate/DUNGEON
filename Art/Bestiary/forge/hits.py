# python3 hits.py [hound ...]     where a blade finds the new bodies
# MonsterVolumes has a few round regions to a creature, laid out for the old bodies: what each is worth, which open and which break. They stay
# as they are. This finds what they leave uncovered of the new body and fills it with balls that lie wholly inside the flesh, each on the bone
# that carries it, and writes them to flesh.json for BestiaryImport. Nothing that hangs or is held is filled.
import sys, os, json, pickle, importlib, numpy as np
from scipy.spatial import cKDTree
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path[:0] = [os.path.join(HERE, '..', 'beasts'), HERE]
BOOK = os.path.join(HERE, '..', 'flesh.json'); NAMES = 'Hound Scavenger Skeleton Knight Brute Spider Broodmother Bat Mimic Crystalback Burrower Sentinel Deepcrawler'.split()
LOOSE = ('Plume', 'Sack', 'Scarf', 'Shroud', 'Cloth', 'Cloak', 'Board', 'Tongue', 'Feel', 'Frill', 'Fing', 'WingTip', 'Digit', 'Thumb', 'Ear', 'Tip', 'Crest', 'Palp')
U = np.array([0, 0, 1.]); F = np.array([0, -1., 0]); RI = np.array([-1., 0, 0])
PARTS = 'Body Head Limb Joint Plate Shoulder Hind Gap'.split()  # BodyPart, in CombatClash.cs
def regs(k,B):
    P=lambda n:B[n][0];o=[];S=lambda a,b,t,r:o.append((f'{a}>{b}',P(a)+(P(b)-P(a))*t,r));T=lambda n,p,r:o.append((n,p,r))
    if k=='hound':
        for a in (('Skull','Muzzle',.26,.174),('Muzzle','Skull',.16,.085),('Nape','Withers',.28,.212),('Withers','Spine',.12,.17),('Spine','Croup',.08,.135),('Croup','Spine',0,.17)):S(*a)
        for s in 'LR':
            for a,b,t,r in (('Shoulder','Fore',.52,.09),('Fore','Paw',.52,.064),('Haunch','Calf',.34,.109),('Calf','Hock',.52,.069)):S(a+s,b+s,t,r)
    elif k in('scavenger','skeleton','knight','brute'):
        big=k=='brute'
        if big:
            S('Chest','Neck',.86,.373)
            for s in 'LR':S('Neck','Arm'+s,.54,.31);S('Chest','Arm'+s,.48,.282);S('Elbow'+s,'Palm'+s,.31,.227);S('Palm'+s,'Knuckle'+s+'1',.84,.203);S('Hip','Thigh'+s,.82,.19)
        S('Head','Neck',-.26 if big else -.72,.287 if big else .197);S('Neck','Head',.6,.256 if big else .135);S('Chest','Neck',.55,.39 if big else .16);S('Hip','Chest',.85,.33 if big else .135);S('Hip','Chest',0,.338 if big else .147)
        for s in 'LR':
            for a,b,t,r,q in (('Arm','Elbow',.28,.238,.09),('Elbow','Palm',.55,.195,.076),('Thigh','Shin',.4,.209,.093),('Shin','Foot',.4,.155,.07)):S(a+s,b+s,t,r if big else q)
    elif k=='bat':
        S('Core','Skull',.4,.24);S('Skull','Fang',.3,.15);[S('Wing'+s,'WingTip'+s,.5,.2) for s in 'LR']
    elif k in('spider','broodmother'):
        S('Core','Abdomen',.75,.32);S('Abdomen','Core',.9,.24);S('Core','Skull',.9,.17)
        for n in '0123':
            for s in 'LR':S('Leg'+n+s,'Shin'+n+s,.6,.08);S('Shin'+n+s,'Foot'+n+s,.45,.07)
    elif k=='deepcrawler':
        for a in (('Skull','MawTip',.3,.17),('Withers','Skull',.4,.16),('Spine','Withers',.5,.18),('Croup','Spine',.5,.19),('Tail','Tail2',.2,.18),('Tail2','Tail3',.5,.15),('Tail3','TailTip',.5,.11)):S(*a)
        for g in ('Withers','Spine','Croup','Tail','Tail2'):T('Back'+g,P(g)+U*.22,.16)
        for n in '01234':
            for s in 'LR':S('Shin'+n+s,'Leg'+n+s,.5,.06)
    elif k=='sentinel':
        S('Nape','Skull',.6,.2);T('PlateC',P('PlateC')+F*.05,.36);T('PlateL',P('PlateL')+U*.1,.3);T('PlateR',P('PlateR')+U*.1,.3);S('Spine','Withers',.7,.5);S('Croup','Spine',.3,.36)
        for s in 'LR':
            S('Shoulder'+s,'Fore'+s,.5,.15);T('Elbow'+s,P('Fore'+s),.16);S('Fore'+s,'Foot'+s,.5,.22);S('Foot'+s,'FistTip'+s,.3,.26);S('Haunch'+s,'Calf'+s,.5,.17);T('Knee'+s,P('Calf'+s),.15);S('Calf'+s,'Heel'+s,.5,.15)
    elif k=='burrower':
        for a in (('Skull','Jaw',.4,.2),('Skull','MuzzleTip',.65,.12),('Withers','Nape',.2,.25),('Spine','Withers',.5,.29),('Croup','Spine',.2,.27),('Tail','TailTip',.4,.1)):S(*a)
        for s in 'LR':
            p=P('Frill'+s);T('Frill'+s,p+(RI if p@RI>=0 else -RI)*.14+U*.1,.16)
            for a,b,t,r in (('Shoulder','Fore',.5,.11),('Fore','Foot',.5,.08),('Haunch','Calf',.4,.12),('Calf','Heel',.5,.07)):S(a+s,b+s,t,r)
    elif k=='crystalback':
        for a in (('Skull','Jaw',.35,.3),('Horn','HornTip',.3,.14),('Withers','Nape',.3,.45),('Spine','Withers',.5,.5),('Croup','Spine',.1,.48),('Tail','Club',.5,.2),('ClubTip','Club',.1,.24)):S(*a)
        T('Gland',P('Skull')-U*.24+F*.02,.17);T('Belly',P('Spine')*.7+P('Withers')*.3-U*.42,.32)
        for s in 'LR':
            for a,b,t,r in (('Shoulder','Fore',.45,.21),('Fore','Foot',.5,.17),('Haunch','Calf',.45,.23),('Calf','Heel',.5,.17)):S(a+s,b+s,t,r)
        for i in range(5):T(f'Crystal{i}',P(f'Crystal{i}')+U*.18,.26)
    elif k=='mimic':
        S('Lid','LidTip',.5,.36);T('Shell',P('Body')+U*.3,.4);S('Tongue2','Tongue3',.5,.15);S('Tongue4','TongueTip',.5,.15)
        for s in 'LR':
            S('Thigh'+s,'Shin'+s,.5,.11);T('Knee'+s,P('Shin'+s),.11);S('Shin'+s,'Foot'+s,.5,.09);S('Haunch'+s,'Calf'+s,.5,.11);T('Hock'+s,P('Calf'+s),.11);S('Calf'+s,'Heel'+s,.5,.09)
    return o
def worth(kind, bone):
    if kind == 'mimic': return 'Plate' if bone in ('Body', 'Lid') else 'Limb'
    if kind == 'crystalback' and bone in ('Spine', 'Withers', 'Croup', 'Nape', 'Club') or bone[:5] in ('Cryst', 'Plate'): return 'Plate'
    if kind == 'hound' and bone[:4] in ('Haun', 'Crou'): return 'Hind'
    if bone[:3] in ('Hea', 'Sku', 'Jaw', 'Muz', 'Fan', 'Maw', 'Hor', 'Sno'): return 'Head'
    if bone in ('Body', 'Core', 'Abdomen', 'Abdomen2', 'Chest', 'Hip', 'Spine', 'Withers', 'Croup', 'Nape', 'Neck', 'Pelvis', 'Belly', 'Root', 'Tail', 'Tail2') or kind == 'deepcrawler' and bone == 'Tail3': return 'Body'
    return 'Limb'
def fill(name, most=40):
    k = name.lower(); m = importlib.import_module(k); B = m.rig().B; b = pickle.load(open(f'/tmp/{k}.pkl', 'rb')); names = list(B); v = np.asarray(b.v, float); n = np.asarray(b.n, float); b_, n_, _, w = b.still if hasattr(b, 'still') else (b.B, b.names, b.ix, b.w); names = list(n_); own = np.asarray(w).argmax(1); held = np.array([any(q.startswith(l) for l in LOOSE) for q in names])
    # What swings by itself is hair or cloth, not flesh.
    swings = np.array([q.startswith('Sw') for q in b.names])[np.asarray(b.w).argmax(1)]
    old = regs(k, B); out = lambda balls: np.min([np.linalg.norm(v - c, axis=1) - r for _, c, r in balls], 0); d = out(old)
    # A held weapon goes with the palm: whatever of a palm is further from it than a hand is long.
    palm = np.array([q.startswith('Palm') for q in names]); far = palm[own] & (np.linalg.norm(v - np.array([B[q][0] for q in names])[own], axis=1) > (.3 if k == 'brute' else .1)); flesh = ~held[own] & ~far & ~swings; size = np.ptp(v[flesh], 0).max(); near = max(.03, .015 * size); T = cKDTree(v); rng = np.random.default_rng(4); balls = []
    sizes = np.geomspace(.05, .24 * size, 14)
    while len(balls) < most:
        left = flesh & (d > near); share = left.sum() / flesh.sum()
        if share < .03: break
        p = rng.choice(np.flatnonzero(left), 160); best = None
        c = v[p][:, None] - n[p][:, None] * sizes[None, :, None] * .92; free = T.query(c.reshape(-1, 3))[0].reshape(len(p), -1); ok = free > sizes * .80
        for i in range(len(p)):
            g = np.flatnonzero(ok[i]); j = g[-1] if len(g) else 0; q = c[i, j]; hit = left & (np.linalg.norm(v - q, axis=1) < sizes[j] + near); s = hit.sum()
            if best is None or s > best[0]: best = (s, q, sizes[j], hit)
        s, q, r, hit = best; bone = int(np.bincount(own[hit]).argmax()); balls.append((names[bone], q, r)); d = np.minimum(d, np.linalg.norm(v - q, axis=1) - r)
    w = lambda x: (np.mean(x[flesh] < near), np.mean(x[flesh] > .15), x[flesh].max()); a, z = w(out(old)), w(d); print(f'{name}: {len(old)} regions and {len(balls)} more; {a[0]:.0%} of the flesh reached before, {z[0]:.0%} now; furthest out {a[2]:.2f} m before, {z[2]:.2f} now', flush=True)
    # Out in the engine's own directions: its right, up, ahead.
    row = lambda q, c, r: dict(bone=q, at=dict(zip('xyz', [round(float(x), 4) for x in ((c - B[q][0]) @ RI, (c - B[q][0]) @ U, (c - B[q][0]) @ F)])), radius=round(float(r), 3), part=PARTS.index(worth(k, q)))
    return dict(flesh=[row(*x) for x in balls])
def main():
    book = json.load(open(BOOK)) if os.path.exists(BOOK) else {}
    for q in NAMES:
        if not sys.argv[1:] or q.lower() in sys.argv[1:]: book[q] = fill(q)
    json.dump({q: book[q] for q in NAMES if q in book}, open(BOOK, 'w'), indent=1)
if __name__ == '__main__': main()
