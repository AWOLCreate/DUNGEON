"""Full-quality MOSS regeneration. Separate staged bank; never reuse low-quality takes."""
import argparse, json, math, os, shutil, subprocess, sys, time
from pathlib import Path
from collections import defaultdict
import numpy as np
import soundfile as sf
from scipy.signal import butter, sosfiltfilt, resample_poly
import moss_production as m

OUT=m.ROOT/'Library'/'MOSSQuality'
OUT.mkdir(parents=True,exist_ok=True)
BASE=m.OUT/'original'  # pre-MOSS reference, not the rejected first bank
BACKHAND='One powerful sweeping arm movement of a giant muscular monster, a realistic broad low air whoosh from left to right with a brief rough leather scrape, quick aggressive swing and clean natural decay. A single isolated physical game Foley recording, close microphone, no voice, no impact, no music, no electronic effects or background noise.'

def plan():
    descriptions=dict(line.split('|',1) for line in (m.HERE/'moss_descriptions.txt').read_text(encoding='utf8').splitlines() if '|' in line and not line.startswith('#'))
    manual={x['cue']:x['prompt'] for x in json.loads((m.HERE/'moss_prompts.json').read_text(encoding='utf8'))}
    jobs=m.make_plan()
    for index,j in enumerate(jobs):
        cue=j['cue'];cat=j['category'];d=j['seconds']
        desc=descriptions.get(cat+'/'+cue) or manual.get(cue) or descriptions.get(cue)
        if not desc:desc=m.SPECIES[cat]+': '+m.ACTIONS[cue[len(cat):]]+'.'
        if cue=='Backhand':desc=BACKHAND
        elif cat=='Beds' or cue=='FoundryRumble':desc+=' Natural continuous environmental recording with consistent perspective and understated volume; no music, electronic tones or voices.'
        elif cat=='Signals':desc+=' Clean isolated physical Foley or organic resonance; subtle, immediate and readable, without electronic static or digital glitches.'
        else:
            desc+=' One isolated, believable physical sound with natural material texture and a clear transient or defined movement, close-miked and dry; no electronic static, digital glitches, music or intelligible speech.'
            if d<.65:desc+=' A brief single action followed by quiet natural decay.'
        j.update(prompt=desc,generate_seconds=max(3.,round(d+.5,1)),steps=50,cfg=4.,sigma_shift=5.,seed=52000+index)
        if Path(j['path']).name=='Backhand_1.wav':j['seed']=8721
        # Alternate concrete recording descriptions for the three takes whose
        # first production run exhausted its seeds. Other accepted takes stay unchanged.
        recovery={
            'Contact/Brace_0.wav':'A close recording of a medieval fighter quickly lifting a steel weapon into guard. The leather handle squeaks once as the grip tightens, the steel guard makes a short dry metallic click, and the equipment comes to a firm stop. A single compact movement with a crisp physical transient and slight cloth rustle, then silence.',
            'Foley/Harvest_0.wav':'A gloved hand cuts a thick plant stem with a small sharp knife. One audible short scrape of the blade followed by a crisp fibrous snap and dry leaves rustling briefly as the plant comes free. Close, clear natural field recording, one action then silence.',
            'Kista/SovereignPlate_2.wav':'A heavy medieval forged iron armor plate slides against another plate and knocks once into position. A distinct low metallic clank with a rough iron scrape and short irregular ringing tail. Close detailed metal Foley, one strong mechanical contact and then silence.'}
        relative='/'.join(Path(j['path']).parts[-2:])
        if relative in recovery:j['prompt']=recovery[relative];j['seed']+=90731
    return jobs

def raw_quality(x,sr):
    x=np.asarray(x,dtype=float).reshape(-1)
    if not np.isfinite(x).all():raise ValueError('invalid model samples')
    rms=float(np.sqrt(np.mean(x*x)))
    if rms<1e-4:raise ValueError('silent model output')
    dc=float(abs(x.mean())/rms);clipped=float(np.mean(np.abs(x)>.999))
    if dc>.15:raise ValueError(f'excessive DC offset {dc:.3f}')
    if clipped>.02:raise ValueError(f'excessive model saturation {clipped:.3f}')
    return dict(raw_rms=rms,raw_dc_ratio=dc,raw_saturated_fraction=clipped)

def fit(x,old,sr,loop):
    """Preserve original sample count; choose a strong event window without accelerating pitch."""
    if x.ndim>1:x=x.mean(axis=1)
    x=x.astype(np.float64)
    # Remove DC and subsonic drift, which otherwise can dominate peak normalization.
    x=sosfiltfilt(butter(2,22,fs=48000,btype='highpass',output='sos'),x)
    if sr!=48000:
        g=math.gcd(sr,48000);x=resample_poly(x,sr//g,48000//g)
    n=len(old)
    if loop:
        if len(x)<n:raise ValueError('ambient source too short')
        f=min(int(sr*.15),len(x)-n,n//5);y=x[:n].copy()
        if f:
            t=np.linspace(0,1,f);y[:f]=x[n:n+f]*np.cos(t*np.pi/2)+y[:f]*np.sin(t*np.pi/2)
    else:
        # For one-shots, retain matching original onset, then crop a single meaningful
        # event. No forced 3-second-to-0.1-second resampling or pitch change.
        lead=min(m.onset(old,sr),n-1);available=n-lead
        if available<max(10,int(.035*sr)):raise ValueError('original onset leaves no useful event window')
        start=m.onset(x,sr)
        if len(x)-start<available: start=max(0,len(x)-available)
        region=x[start:start+available]
        # A long generated sound can contain quiet intro then peak well beyond the
        # game event. Favor a compact energetic segment if the first is too weak.
        win=m.window(x,available);best=int(np.argmax(win))
        if len(region)<available or np.mean(region**2)<win[best]*.35:region=x[best:best+available]
        y=np.zeros(n);y[lead:lead+len(region)]=region
        fi=min(max(1,int(sr*.0015)),available//5);fo=min(int(sr*.012),available//5)
        if fi:y[lead:lead+fi]*=np.linspace(0,1,fi)
        if fo:y[-fo:]*=np.linspace(1,0,fo)
    peak=float(np.max(np.abs(y)))
    if peak<1e-4:raise ValueError('silent fitted cue')
    return (y*.89/peak).astype(np.float32)

def main():
    ap=argparse.ArgumentParser();ap.add_argument('--plan',action='store_true');ap.add_argument('--install',action='store_true');args=ap.parse_args()
    jobs=plan();(OUT/'plan.json').write_text(json.dumps(jobs,indent=2),encoding='utf8')
    print('QUALITY PLAN',len(jobs),'takes | 50 steps | model default 30-second internal generation | CFG 4 | sigma 5',flush=True)
    if args.plan:return
    assert subprocess.check_output(['git','branch','--show-current'],cwd=m.ROOT,text=True).strip()=='master'
    raw=OUT/'raw';staged=OUT/'staged';rejected=OUT/'previous-bank';checks=[];trims=defaultdict(list)
    for j in jobs:
        rel=j['path'];dest=rejected/rel
        if not dest.exists():dest.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(m.ROOT/rel,dest)
    if not (rejected/'Trims.txt').exists():shutil.copy2(m.BANK/'Trims.txt',rejected/'Trims.txt')
    pending=[j for j in jobs if not (raw/j['path']).exists() or not (staged/j['path']).exists()]
    if not args.install and pending:
        attempts_path=OUT/'attempts.json'
        attempts=json.loads(attempts_path.read_text()) if attempts_path.exists() else {}
        os.environ.setdefault('HF_HUB_OFFLINE','1');os.environ.setdefault('TRANSFORMERS_OFFLINE','1');sys.path.insert(0,str(m.APP))
        import torch
        torch.backends.cudnn.enabled=False
        import generate
        device,dtype=generate.resolve_device_dtype();pipe=generate.mps_compat.load_pipeline(generate.MossSoundEffectPipeline,str(generate.MODEL_DIR),dtype,device)
        if device!='cpu' and generate.rocm_compat.is_rocm():generate.rocm_compat.use_cpu_vae(pipe)
        for i,j in enumerate(jobs):
            rel=j['path'];dest=staged/rel;candidate=raw/rel
            if dest.exists() and candidate.exists():continue
            dest.parent.mkdir(parents=True,exist_ok=True);candidate.parent.mkdir(parents=True,exist_ok=True)
            old,sr=sf.read(BASE/rel)
            for retry in range(8):
                try:
                    if not candidate.exists() or retry:
                        attempt=attempts.get(rel,0);attempts[rel]=attempt+1
                        attempts_path.write_text(json.dumps(attempts,indent=2),encoding='utf8')
                        seed=(j['seed']+attempt*10000)%(2**31-1)
                        print(f'{i+1}/{len(jobs)} {rel} attempt {attempt+1} seed {seed}',flush=True)
                        audio=pipe(prompt=j['prompt'],seconds=j['generate_seconds'],num_inference_steps=50,cfg_scale=4.,sigma_shift=5.,seed=seed)
                        x=audio[0].float().cpu().numpy().T.squeeze();raw_quality(x,48000)
                        sf.write(candidate,x,48000,subtype='FLOAT')
                    x,s=sf.read(candidate);raw_quality(x,s);y=fit(x,old,sr,j['category']=='Beds' or j['cue']=='FoundryRumble')
                    tmp=dest.with_suffix('.tmp.wav');sf.write(tmp,y,sr,subtype='PCM_16');os.replace(tmp,dest);break
                except (ValueError,RuntimeError) as e:print('RETRY',rel,e,flush=True)
            else:print('FAILED',rel,flush=True)
    old_trims={k:float(v) for k,v in (l.split() for l in (BASE/'Trims.txt').read_text().splitlines() if l.strip())}
    for j in jobs:
        rel=j['path'];new=staged/rel;candidate=raw/rel
        if not new.exists() or not candidate.exists():raise RuntimeError('Missing '+rel+'; rerun to resume')
        a,s=sf.read(BASE/rel);b,t=sf.read(new);x,r=sf.read(candidate)
        quality=raw_quality(x,r)
        if s!=t or len(a)!=len(b) or not np.isfinite(b).all() or np.max(np.abs(b))<.01:raise RuntimeError('Invalid timing/audio '+rel)
        stem=Path(rel).stem;trims[stem].append(float(np.clip(m.loud(a,s)+old_trims.get(stem,0)-m.loud(b,t),-12,6)))
        checks.append(dict(path=rel,seconds=len(b)/t,sample_rate=t,peak=float(np.max(np.abs(b))),onset_ms=m.onset(b,t)*1000/t,original_onset_ms=m.onset(a,s)*1000/s,**quality))
    (OUT/'validation.json').write_text(json.dumps(checks,indent=2),encoding='utf8')
    if not args.install:
        print('STAGED ALL',len(checks),'quality takes. Listen to representative candidates before installing.',flush=True);return
    for j in jobs:
        rel=j['path'];live=m.ROOT/rel;new=staged/rel
        if m.digest(live) not in (m.digest(rejected/rel),m.digest(BASE/rel),m.digest(new)):raise RuntimeError('Live asset changed '+rel)
    for j in jobs:shutil.copy2(staged/j['path'],m.ROOT/j['path'])
    (m.BANK/'Trims.txt').write_text(''.join(f'{k} {np.mean(v):.2f}\n' for k,v in sorted(trims.items()) if abs(np.mean(v))>=.2),encoding='utf8')
    (OUT/'installed.json').write_text(json.dumps(dict(count=len(checks),branch='master',time=time.time())),encoding='utf8')
    print('INSTALLED',len(checks),'high-quality takes on master',flush=True)

if __name__=='__main__':main()
