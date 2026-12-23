# Plays each creature's rules as MonsterStrings.cs does, against somebody in reach who dodges, guards and is hit in turn.
# python3 fair.py: how much harder a creature gets by it, minute for minute, against the same creature with one blow at a time.
import json,random,os
H=os.path.join(os.path.dirname(os.path.abspath(__file__)),'..','');F=json.load(open(H+'flow.json'));M=json.load(open(H+'moves.json'));C=json.load(open(H+'../Cathedral/Creatures/moves.json'))
random.seed(4)
def run(name,link,T=6000):
    D=F[name];S={}
    for b in (M[name]['strikes'] if name in M else C[name]):S[b['id']]={**dict(weight=1,cooldown=1,minimum=0,flank=False,advance=0),**b}
    t=0;reuse={};hits=0;blows=0;prior=None;lens=[];open_=0;hist={}
    ret=.71 if name=='Hound' else .4 if name=='Scavenger' else .58 if name=='Brute' else .1
    while t<T:
        dist=random.uniform(.9,1.6) if name not in('Crystalback',) else 1.6
        side=random.random()<.12;c=[b for b in S.values() if b['flank']==side and b['weight']>0 and reuse.get(b['id'],0)<=t and b['minimum']<=dist<=b['reach']]
        if not c:t+=.1;continue
        b=random.choices(c,[x['weight']*(.14 if x is prior else 1) for x in c])[0];prior=b;n=1;used=set();start=t;land=t+b['startup'];reuse[b['id']]=t+b['startup']+b['active']+b['recovery']+b['cooldown'];hits+=0
        while True:
            blows+=1;r=random.random();out='hit' if r<.2 else 'block' if r<.45 else 'miss';hits+=b['damage'] if out=='hit' else 0
            zero=land-b['startup'];used.add(b['id']);nx=None
            if link and n<D['most']:
                side=random.random()<.12;d2=dist+(b.get('push',0)*.15 if out=='hit' else 0)+(random.choice((0,.3,1.)) if out=='miss' else 0)
                L=[l for l in D['links'] if l['after']==b['id'] and l['on'] in('any',out) and l['next'] not in used and S[l['next']]['flank']==side and S[l['next']]['minimum']-.2<=d2<=S[l['next']]['reach']+.1]
                for at in sorted({l['at'] for l in L}):
                    g=[l for l in L if l['at']==at];tot=D['restraint'];ch=None
                    for l in g:
                        tot+=l['weight']
                        if random.random()*tot<l['weight']:ch=l
                    if ch:nx=ch;break
            if not nx:break
            land=zero+nx['at']+nx['beat'];b=S[nx['next']];prior=b;n+=1;reuse[b['id']]=land+b['active']+b['recovery']+b['cooldown'];hist[(nx['after'],nx['next'])]=hist.get((nx['after'],nx['next']),0)+1;dist=d2
        end=land+b['active']+b['recovery'];open_+=b['recovery'];lens.append(n);t=end+ret+(n-1)*(D['breath'] if link else 0)
    return hits/T*60,blows/T*60,lens,open_/T,hist
print(f"{'':12s} damage a minute      blows a minute   strings of 1/2/3/4        time open")
for k in F:
    a=run(k,False);b=run(k,True);n=len(b[2]);print(f"{k:12s} {a[0]:6.0f} -> {b[0]:5.0f} (x{b[0]/a[0]:.2f})  {a[1]:4.0f} -> {b[1]:3.0f}   {' / '.join(f'{sum(x==i for x in b[2])/n*100:2.0f}%' for i in (1,2,3,4))}   {a[3]*100:2.0f}% -> {b[3]*100:2.0f}%   pairs seen {len(b[4])}")
