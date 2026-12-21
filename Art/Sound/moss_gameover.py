"""MOSS-SoundEffect cues for the game over cutaway (GameOver.cs, GameOverCutaway.cs).

Generates each cue with the local MOSS-SoundEffect-v2.0 install, keeps the raw take, fits it (onset trim, length, fades,
peak at -1 dBFS, mono 48 kHz; a seamless crossfade for loops) and writes it where AudioCuePlayer finds it:
Assets/Resources/Resonance/GameOver/<Cue>_<n>.wav. Raw and fitted copies go to Art/GameOverCutaway/review/audio.
Runs on the GPU (set MOSS_DEVICE=cpu to stay off it); one take at a time, free VRAM logged before each, and an
out-of-memory error waits a minute and retries (the GPU may be shared with ComfyUI), never touching the other job.
  <MOSS venv python> Art/Sound/moss_gameover.py [--only Cue,Cue] [--steps 25]
"""
import argparse, math, os, sys, time
from pathlib import Path
import numpy as np
import soundfile as sf

os.environ.setdefault('HF_HUB_OFFLINE','1');os.environ.setdefault('TRANSFORMERS_OFFLINE','1')
HERE=Path(__file__).resolve().parent
ROOT=HERE.parents[1]
APP=Path(r'C:\Users\Titan\MOSS-DUNGEON-Test\app')
BANK=ROOT/'Assets'/'Resources'/'Resonance'/'GameOver'
REVIEW=ROOT/'Art'/'GameOverCutaway'/'review'/'audio'
SR=48000
STYLE=' A single believable real-world field or Foley recording with natural material texture, 48 kHz, close microphone unless stated; no electronic tones, synth beeps, digital glitches, music, speech, screams or gore.'

# cue, (unused), generate seconds, fitted seconds (0: keep), loop, prompt. Every cue gets --takes takes; the best is kept.
CUES=[
 ('GoWalkOut',1,4.0,1.9,False,'Outdoor night recording in a cold stone castle courtyard: steady low wind gusting over stone walls, a faint crackle of a nearby iron brazier, one deep bronze church bell tolling once far away with a long natural tail, and three slow heavy leather boot footsteps on wet cobblestones walking away from the microphone.'),
 ('GoPanelSlam',1,3.0,.55,False,'A thick oak plank door with iron bands slammed shut hard in a small stone room: a short fast air whoosh, then one deep heavy wooden thud with the iron straps rattling briefly against the frame, short natural stone room decay. One slam only.'),
 ('GoHeadsmanCreak',1,3.0,.9,False,'A thick old hemp rope pulled taut over a weathered wooden beam, one slow low creaking groan of the rope fibres and the wood under heavy load, close microphone, quiet outdoor night. No impact.'),
 ('GoStageBed',1,6.0,4.2,False,'Outdoor night recording on a wooden execution scaffold: two pitch torches burning on posts nearby, flames fluttering and crackling with small pops, a heavy rope creaking under strain on a timber frame, light cold wind. Calm and tense, no voices, no crowd.'),
 ('GoBladeRelease',1,3.0,1.1,False,'A heavy iron guillotine blade released on an old wooden frame: one sharp loud wooden latch clack and pulley squeak, then the heavy iron blade scraping and rushing fast down greased wooden grooves with a rising metallic whine. The recording ends before any impact.'),
 ('GoShatter',1,3.0,1.3,False,'A large thick glass window pane smashed by one hard heavy blow in a stone hall: a loud sharp crack and bright explosive burst of breaking glass, many glass shards spraying out and tinkling down onto a stone floor, with a deep low body thump under the initial hit.'),
 ('GoBandSlam',1,3.0,1.0,False,'One huge heavy impact: a large iron plate slammed down onto a thick wooden stage, a deep low booming thump with a bright sharp metallic ring of the iron on top that decays quickly in a large stone hall. Single hit.'),
 ('GoDrone',1,10.0,6.0,True,'A quiet cold empty stone hall at night: a low steady wind moaning through gaps in the walls, deep soft room rumble, faint distant metallic chime of chains stirring now and then. Bleak, still and continuous, suitable for seamless looping.'),
 ('GoUiSlam',1,3.0,.35,False,'One short soft slam: a heavy leather-bound book dropped flat onto a wooden table from a short height, a quick puff of air and a tight low wooden thump, close microphone, dry room.'),
 ('GoTick',1,3.0,.15,False,'One tiny crisp click: a small brass latch snapping shut on a wooden box, a short dry wooden click with a faint metallic edge, close microphone, dry room. One click only.'),
]

BEDS_V2={
 'GoWalkOut':'Close-miked crunch of several leather boots on gravel and packed dirt, slow heavy footsteps walking, leather creak and chainmail jingle with each step, wooden torches crackling nearby, one single distant bronze bell toll, light dry evening wind. No low rumble, no drone.',
 'GoStageBed':'Close crackling wooden pitch torches with popping embers and fluttering flames, creaking wooden scaffold planks underfoot, a thick rope straining and creaking under tension, a faint crowd murmur far away, light night wind. No low rumble, no drone.',
}

def window(x,n):
    n=max(1,min(n,len(x)));c=np.r_[0.,np.cumsum(x.astype(np.float64)**2)];return (c[n:]-c[:-n])/n
def onset(x):
    v=window(x,int(SR*.005));hits=np.flatnonzero(v>=v.max()*.03)
    return int(hits[0]) if len(hits) and v.max()>1e-10 else 0
# MOSS puts a lot of energy below 30 Hz (infrasonic wind and drift): normalised to peak, a bed came out as a rumble with
# its audible content 20 dB down. Each cue is high-passed first (beds harder than hits, which keep their low thump).
HIGHPASS={'GoWalkOut':100,'GoStageBed':100,'GoDrone':45,'GoHeadsmanCreak':60,'GoBladeRelease':60,'GoTick':120,'GoUiSlam':45}
def highpass(x,hz):
    from scipy.signal import butter,sosfiltfilt
    return sosfiltfilt(butter(4,hz,'highpass',fs=SR,output='sos'),x).astype(np.float32)
# Beds are softened at the top too (the person dislikes bright ambience): torch pops kept, hiss above the cut tamed.
LOWPASS={'GoStageBed':5000,'GoWalkOut':7000}
def fit(x,seconds,loop,cue=''):
    if x.ndim>1:x=x.mean(axis=1)
    x=highpass(x.astype(np.float64),HIGHPASS.get(cue,32))
    if cue in LOWPASS:
        from scipy.signal import butter,sosfiltfilt
        x=sosfiltfilt(butter(2,LOWPASS[cue],'lowpass',fs=SR,output='sos'),x).astype(np.float32)
    if not np.isfinite(x).all() or np.max(np.abs(x))<1e-4:raise ValueError('empty model output')
    if loop:
        n=int(seconds*SR);f=int(SR*.6)
        if len(x)<n+f:raise ValueError('short loop')
        y=x[:n].copy();t=np.linspace(0,1,f)
        y[:f]=x[n:n+f]*np.cos(t*np.pi/2)+y[:f]*np.sin(t*np.pi/2)
    else:
        start=max(0,onset(x)-int(SR*.008))
        y=x[start:]
        if seconds>0:y=y[:int(seconds*SR)]
        y=y.copy();fi=int(.002*SR);fo=min(int(.04*SR),len(y)//4)
        y[:fi]*=np.linspace(0,1,fi);y[-fo:]*=np.linspace(1,0,fo)**2
    y-=np.mean(y)
    return (y*.89/(np.max(np.abs(y))+1e-9)).astype(np.float32)

def main():
    ap=argparse.ArgumentParser();ap.add_argument('--only');ap.add_argument('--steps',type=int,default=50);ap.add_argument('--takes',type=int,default=3);ap.add_argument('--raw-only',action='store_true');ap.add_argument('--refit',action='store_true');ap.add_argument('--beds-v2',action='store_true');args=ap.parse_args()
    only=set(args.only.split(',')) if args.only else None
    if args.refit:
        # Fit again from the raw takes already made (no model loaded): after a change to the fitting only.
        for cue,_,gen,keep,loop,_ in CUES:
            if only and cue not in only:continue
            for raw in sorted((REVIEW/'raw').glob(cue+'_*.wav')):
                x,sr=sf.read(raw,dtype='float32');y=fit(x,keep,loop,cue)
                sf.write(BANK/raw.name,y,SR,subtype='PCM_16');sf.write(REVIEW/raw.name,y,SR,subtype='PCM_16');print('REFIT',raw.name,flush=True)
        return
    sys.path.insert(0,str(APP));os.chdir(APP)
    import torch
    torch.backends.cudnn.enabled=False
    import generate
    device,dtype=generate.resolve_device_dtype()
    t0=time.time()
    pipe=generate.mps_compat.load_pipeline(generate.MossSoundEffectPipeline,str(generate.MODEL_DIR),dtype,device)
    if device!='cpu' and generate.rocm_compat.is_rocm():generate.rocm_compat.use_cpu_vae(pipe)
    print(f'LOAD {device} {time.time()-t0:.0f}s',flush=True)
    def vram():
        if device=='cpu':return ''
        f,t=torch.cuda.mem_get_info();return f' vram free {f/2**30:.1f}/{t/2**30:.1f} GB'
    BANK.mkdir(parents=True,exist_ok=True);(REVIEW/'raw').mkdir(parents=True,exist_ok=True)
    cues=CUES
    if args.beds_v2:
        # The person's call (2026-12-21): the first beds came out as low rumble. Rerendered with prompts that lead with
        # the mid and high detail, takes 4-6 (take 6 at a higher CFG).
        cues=[(c,t,g,k,l,BEDS_V2[c]) for c,t,g,k,l,_ in CUES if c in BEDS_V2]
    for ci,(cue,takes,gen,keep,loop,prompt) in enumerate(cues):
        if args.beds_v2:ci=20+ci
        if only and cue not in only:continue
        for k in (range(4,4+args.takes) if args.beds_v2 else range(1,args.takes+1)):
            cfg=5.5 if args.beds_v2 and k==6 else 4.
            t0=time.time();seed=7100+ci*10+k
            # The settings the earlier quality pass settled on (Art/Sound/moss_quality.py): 50 steps, the model's full 30 s
            # internal generation (no max_inference_seconds: cutting it short is what made the first bank thin and tonal),
            # CFG 4, sigma shift 5, and at least 3 s asked for.
            raw=REVIEW/'raw'/f'{cue}_{k}.wav'
            if raw.exists():print(f'KEEP {cue}_{k} (raw take already made)',flush=True)
            else:
             for attempt in range(6):
                try:
                    print(f'TAKE {cue}_{k} seed {seed}{vram()}',flush=True)
                    audio=pipe(prompt=prompt+STYLE,seconds=max(3.,gen),num_inference_steps=args.steps,cfg_scale=cfg,sigma_shift=5.,seed=seed)
                    break
                except torch.OutOfMemoryError:
                    print(f'OOM {cue}_{k}: waiting 60 s{vram()}',flush=True)
                    torch.cuda.empty_cache();time.sleep(60)
             else:raise RuntimeError('out of memory six times: '+cue)
             if device!='cpu':torch.cuda.empty_cache()
             generate.save_wav(audio,str(raw))
            x,sr=sf.read(raw,dtype='float32');assert sr==SR
            y=fit(x,keep,loop,cue)
            sf.write(BANK/f'{cue}_{k}.wav',y,SR,subtype='PCM_16');sf.write(REVIEW/f'{cue}_{k}.wav',y,SR,subtype='PCM_16')
            print(f'CUE {cue}_{k} seed {seed} {len(y)/SR:.2f}s in {time.time()-t0:.0f}s',flush=True)
    print('DONE',flush=True)

if __name__=='__main__':main()
