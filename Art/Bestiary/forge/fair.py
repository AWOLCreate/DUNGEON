# Plays each creature's rules as MonsterStrings.cs does, against somebody in reach who dodges, guards and is hit in turn.
# It has room to walk in, comes on from where the last string left them, and capers about between blows as MonsterLively.cs has it.
# python3 fair.py [moves.json flow.json of another time]: how hard a creature is, minute for minute, linked and on the move, against the same
# creature with one blow at a time that stands where it stands, or against that other time.
import json,random,os,sys
H=os.path.join(os.path.dirname(os.path.abspath(__file__)),'..','');F=json.load(open(H+'flow.json'));M=json.load(open(H+'moves.json'));C=json.load(open(H+'../Cathedral/Creatures/moves.json'));OLD=[json.load(open(p)) for p in sys.argv[1:3]]
SPEED=dict(Hound=5,Scavenger=3.5,Skeleton=3.1,Knight=2.9,Brute=2.2,Spider=4.6,Broodmother=3.4,Bat=4.6,Mimic=4.4,Crystalback=3.7,Burrower=5.4,Sentinel=3.1,Deepcrawler=5)
random.seed(4)
def run(name,link,T=12000,lively=True,M=M,F=F):
    D=F[name];S={};A=M[name].get('antics',[]) if name in M and lively else [];tired={};capers=0;v=SPEED.get(name,3)
    for b in (M[name]['strikes'] if name in M else C[name]):S[b['id']]={**dict(weight=1,cooldown=1,minimum=0,flank=False,advance=0),**b}
    if not lively:S={k:b for k,b in S.items() if not b.get('like')}
    t=0;reuse={};hits=0;blows=0;prior=None;lens=[];open_=0;hist={}
    ret=.71 if name=='Hound' else .4 if name=='Scavenger' else .58 if name=='Brute' else .1
    while t<T:
        r=random.random();dist=1.6 if name=='Crystalback' and r<.6 else random.uniform(.9,1.6) if r<.6 else random.uniform(1.6,3) if r<.86 else random.uniform(3,6)
        # A turn of its own before it strikes, now and then.
        def caper(p):
            c=[a for a in A if a['minimum']<=dist<=a['maximum'] and tired.get(a['id'],0)<=t]
            if not c or random.random()>p:return 0
            a=random.choices(c,[x['weight']*(2 if x['near'] and dist<2 else 1) for x in c])[0];tired[a['id']]=t+a['seconds']+a['cooldown'];return a['seconds']
        x=caper(.13);t+=x;capers+=x>0
        while dist>1.2 and not [b for b in S.values() if not b['flank'] and b['weight']>0 and reuse.get(b['id'],0)<=t and b['minimum']<=dist<=b['reach']]:t+=.1;dist-=v*.09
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
        end=land+b['active']+b['recovery'];open_+=b['recovery'];lens.append(n);t=end;rest=ret+(n-1)*(D['breath'] if link else 0);x=caper(.68 if rest>.45 else .4);capers+=x>0;t+=max(rest,x+(.3 if x else 0))
    return hits/T*60,blows/T*60,lens,open_/T,hist,capers/T*60
if __name__=='__main__':
    print(f"{'':12s} damage a minute      blows a minute   strings of 1/2/3/4        time open     antics a minute")
    for k in F:
        a=run(k,True,M=OLD[0] if k in OLD[0] else M,F=OLD[1]) if OLD else run(k,False,lively=False);b=run(k,True);n=len(b[2]);print(f"{k:12s} {a[0]:6.0f} -> {b[0]:5.0f} (x{b[0]/a[0]:.2f})  {a[1]:4.0f} -> {b[1]:3.0f}   {' / '.join(f'{sum(x==i for x in b[2])/n*100:2.0f}%' for i in (1,2,3,4))}   {a[3]*100:2.0f}% -> {b[3]*100:2.0f}%   {b[5]:4.1f}")
