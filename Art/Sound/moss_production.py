"""Generate, fit, verify and install every existing sound in the master game bank."""
import argparse, hashlib, json, math, os, shutil, subprocess, sys, time
from pathlib import Path
from collections import defaultdict
import numpy as np
import soundfile as sf

HERE=Path(__file__).resolve().parent
ROOT=HERE.parents[1]
OUT=ROOT/'Library'/'MOSSProduction'
OUT.mkdir(parents=True,exist_ok=True)
APP=Path(r'C:\Users\Titan\MOSS-DUNGEON-Test\app')
BANK=ROOT/'Assets'/'Resources'/'Resonance'
SPECIES={'Brute':'enormous muscular humanoid brute with deep rough throat and tremendous weight','Burrower':'large subterranean beast with raspy nasal throat, dirt and heavy claws','Colossus':'gigantic furnace-powered stone and iron construct with grinding joints and pressure vents','Crystalback':'heavy crystal-armored beast with gritty mineral plates, broad animal chest and sharp crystal ticks','Deepcrawler':'long underground chitin-armored crawler with dry rasp and clicking claws','Hound':'lean predatory dungeon hound with realistic harsh canine throat and quick paws','Mimic':'living predatory treasure chest with old wood, rusty iron hinges and unnatural animal throat','Scavenger':'ragged hostile humanoid with strained nonverbal voice, worn leather and light boots','Sentinel':'large animated iron and stone guardian with resonant armor and heavy mechanical joints'}
ACTIONS={'Alert':'sudden distinct aggressive warning at spotting an intruder, quick escalation and decisive stop before attack','Death':'final labored groan or failing mechanical resonance descending in intensity, body settling heavily into stillness','Hurt':'one abrupt involuntary pained grunt or mechanical recoil, sharp onset and quickly suppressed decay, no separate weapon strike','Idle':'one quiet natural idle breath or mechanical settling cycle, subdued with no attack','Step':'one single foot or limb plants on rough stone, weighted contact transient and characteristic tiny surface and body movement, no second step','Stun':'one dazed recoil, strained broken growl or metallic rattle, abrupt loss of momentum and short finish'}

def make_plan():
    descriptions=dict(line.split('|',1) for line in (HERE/'moss_descriptions.txt').read_text(encoding='utf8').splitlines() if '|' in line and not line.startswith('#'))
    manual={x['cue']:x['prompt'] for x in json.loads((HERE/'moss_prompts.json').read_text(encoding='utf8'))}
    inventory=json.loads((HERE/'moss_inventory.json').read_text(encoding='utf8'))
    jobs=[]
    for cue,takes in sorted(inventory.items()):
        for take in takes:
            category=Path(take['path']).parent.name
            desc=descriptions.get(category+'/'+cue) or manual.get(cue) or descriptions.get(cue)
            if not desc and category in SPECIES and cue.startswith(category) and cue[len(category):] in ACTIONS:
                desc=SPECIES[category]+': '+ACTIONS[cue[len(category):]]+'.'
            if not desc:raise ValueError('Missing detailed description '+category+'/'+cue)
            d=take['seconds']; loop=category=='Beds'
            timing=f'Continuous level atmosphere for {d:.2f} seconds, no start or stop accent.' if loop else f'One action complete within {d:.3f} seconds. Begin immediately, maintain crisp onset, finish by the end, no repeated action or long lead-in.'
            prompt=f'{desc} {timing} Grounded medieval dark fantasy game sound, distinct acoustic textures, clean isolated source, no speech, music, or unrelated foreground events. '+('Steady ambient texture suitable for looping.' if loop else 'Dry close-miked audio, minimal room echo; the game adds environmental acoustics.')
            jobs.append(dict(take,cue=cue,category=category,prompt=prompt,generate_seconds=max(.5,round(d+.2,1)),seed=42000+len(jobs)))
    return jobs

def window(x,n):
    n=max(1,min(n,len(x))); c=np.r_[0.,np.cumsum(x.astype(np.float64)**2)];return (c[n:]-c[:-n])/n

def onset(x,sr):
    v=window(x,int(sr*.005)); hits=np.flatnonzero(v>=v.max()*.035)
    return int(hits[0]) if len(hits) and v.max()>1e-10 else 0

def loud(x,sr):
    if x.ndim>1:x=x.mean(axis=1)
    x=x/(np.max(np.abs(x))+1e-9);return 10*np.log10(max(1e-12,float(window(x,int(sr*.1)).max())))

def fit(x,old,sr,loop):
    if x.ndim>1:x=x.mean(axis=1)
    if old.ndim>1:old=old.mean(axis=1)
    if sr!=48000:x=np.interp(np.arange(round(len(x)*sr/48000))*48000/sr,np.arange(len(x)),x)
    if not np.isfinite(x).all() or np.max(np.abs(x))<1e-4:raise ValueError('empty model output')
    n=len(old)
    if loop:
        if len(x)<n:raise ValueError('short atmosphere')
        f=min(int(sr*.15),len(x)-n,n//4);y=x[:n].copy()
        if f>0:
            t=np.linspace(0,1,f);y[:f]=x[n:n+f]*np.cos(t*np.pi/2)+y[:f]*np.sin(t*np.pi/2)
    else:
        lead=min(onset(old,sr),int(.025*sr),n//5);start=max(0,onset(x,sr)-lead)
        if start>=len(x)-max(1,n//5):raise ValueError('late or missing onset')
        y=np.zeros(n);cut=x[start:start+n];y[:len(cut)]=cut
        fi=min(int(.0015*sr),n//8);fo=min(int(.012*sr),n//5)
        if fi:y[:fi]*=np.linspace(0,1,fi)
        if fo:y[-fo:]*=np.linspace(1,0,fo)
    y-=np.mean(y)
    if not loop:y[-1]=0
    peak=np.max(np.abs(y))
    if peak<1e-4:raise ValueError('silent fitted cue')
    return (y*.89/peak).astype(np.float32)

def digest(path):return hashlib.sha256(path.read_bytes()).hexdigest()
def main():
    ap=argparse.ArgumentParser();ap.add_argument('--plan',action='store_true');ap.add_argument('--limit',type=int);ap.add_argument('--no-install',action='store_true');args=ap.parse_args()
    jobs=make_plan();(OUT/'plan.json').write_text(json.dumps(jobs,indent=2),encoding='utf8');print('PLAN',len(jobs),'takes',len(set(j['cue'] for j in jobs)),'keys',flush=True)
    if args.plan:return
    assert subprocess.check_output(['git','branch','--show-current'],cwd=ROOT,text=True).strip()=='master'
    backup=OUT/'original';staged=OUT/'staged';raw=OUT/'raw'
    for j in jobs:
        source=ROOT/j['path'];dest=backup/j['path']
        if not dest.exists():dest.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(source,dest)
    trims_backup=backup/'Trims.txt'
    if not trims_backup.exists():shutil.copy2(BANK/'Trims.txt',trims_backup)
    os.environ.setdefault('HF_HUB_OFFLINE','1');os.environ.setdefault('TRANSFORMERS_OFFLINE','1');sys.path.insert(0,str(APP))
    import torch
    torch.backends.cudnn.enabled=False
    import generate
    device,dtype=generate.resolve_device_dtype();pipe=generate.mps_compat.load_pipeline(generate.MossSoundEffectPipeline,str(generate.MODEL_DIR),dtype,device)
    if device!='cpu' and generate.rocm_compat.is_rocm():generate.rocm_compat.use_cpu_vae(pipe)
    for i,j in enumerate(jobs[:args.limit]):
        rel=j['path'];dest=staged/rel;candidate=raw/rel
        if dest.exists():continue
        old,sr=sf.read(backup/rel);dest.parent.mkdir(parents=True,exist_ok=True);candidate.parent.mkdir(parents=True,exist_ok=True)
        for retry in range(3):
            try:
                if not candidate.exists() or retry:
                    print(f'{i+1}/{len(jobs)} {rel} attempt {retry+1}',flush=True);d=j['generate_seconds']
                    audio=pipe(prompt=j['prompt'],seconds=d,max_inference_seconds=max(3,math.ceil(d)),num_inference_steps=25,cfg_scale=4.,seed=j['seed']+retry*10000)
                    generate.save_wav(audio,str(candidate))
                x,_=sf.read(candidate);y=fit(x,old,sr,j['category']=='Beds');tmp=dest.with_suffix('.tmp.wav');sf.write(tmp,y,sr,subtype='PCM_16');os.replace(tmp,dest);break
            except (ValueError,RuntimeError) as e:print('RETRY',rel,e,flush=True)
        else:print('FAILED',rel,flush=True)
    if args.limit or args.no_install:return
    old_trims={k:float(v) for k,v in (l.split() for l in trims_backup.read_text().splitlines() if l.strip())};trims=defaultdict(list);checks=[]
    for j in jobs:
        rel=j['path'];new=staged/rel;old=backup/rel
        if not new.exists():raise RuntimeError('Missing '+rel)
        a,s=sf.read(old);b,t=sf.read(new)
        if s!=t or len(a)!=len(b) or not np.isfinite(b).all() or np.max(np.abs(b))<.01:raise RuntimeError('Invalid timing/audio '+rel)
        name=Path(rel).stem;trims[name].append(float(np.clip(loud(a,s)+old_trims.get(name,0)-loud(b,t),-12,6)))
        checks.append(dict(path=rel,seconds=len(b)/t,sample_rate=t,peak=float(np.max(np.abs(b))),onset_ms=onset(b,t)*1000/t,original_onset_ms=onset(a,s)*1000/s))
        if digest(ROOT/rel) not in (digest(old),digest(new)):raise RuntimeError('Live asset changed: '+rel)
    (OUT/'validation.json').write_text(json.dumps(checks,indent=2),encoding='utf8')
    assert subprocess.check_output(['git','branch','--show-current'],cwd=ROOT,text=True).strip()=='master'
    for j in jobs:shutil.copy2(staged/j['path'],ROOT/j['path'])
    (BANK/'Trims.txt').write_text(''.join(f'{k} {np.mean(v):.2f}\n' for k,v in sorted(trims.items()) if abs(np.mean(v))>=.2),encoding='utf8')
    (OUT/'installed.json').write_text(json.dumps(dict(count=len(checks),branch='master',time=time.time())),encoding='utf8');print('INSTALLED',len(checks),'validated takes; Unity meta files preserved',flush=True)

if __name__=='__main__':main()
