"""Generate candidate replacements from the cue inventory; never overwrite game assets."""
import json
import os
import re
import sys
import time
from pathlib import Path

os.environ.setdefault('HF_HUB_OFFLINE', '1')
os.environ.setdefault('TRANSFORMERS_OFFLINE', '1')
app = Path(r'C:\Users\Titan\MOSS-DUNGEON-Test\app')
sys.path.insert(0, str(app))
import torch
torch.backends.cudnn.enabled = False
import generate

here = Path(__file__).resolve().parent
root = here.parents[1]
inventory = json.loads((here / 'moss_inventory.json').read_text(encoding='utf8'))
specific = {x['cue']: x for x in json.loads((here / 'moss_prompts.json').read_text(encoding='utf8'))}
contexts = {
    'Arms': 'a medieval weapon moving through air; emphasize its weight and speed and precise attack transient',
    'Beds': 'subtle continuous environmental atmosphere for a medieval fantasy location; no music or distinct foreground action',
    'Brute': 'a massive muscular dungeon monster; deep weighty body, rough breath and natural stone contact',
    'Burrower': 'a large underground burrowing creature; claws, dirt, gravel and rough animal breath',
    'Colossus': 'a gigantic animated stone and iron construct with a furnace core; grinding masonry, heavy plates and deep weight',
    'Combat': 'close first-person medieval melee combat, clear timing and physical weapon movement',
    'Contact': 'close physical adventurer interaction, natural materials and clearly defined movement',
    'Crystalback': 'a heavy armored creature with hard crystalline plates; stone weight and brittle crystal texture',
    'Deepcrawler': 'a hostile underground crawling creature; chitin, scratching limbs and animal breathing',
    'Foley': 'close detailed medieval adventurer Foley, leather, fabric and physical object movement',
    'Hound': 'a lean hostile dungeon hound, realistic canine breathing, growls and claws',
    'Kista': 'ancient ruined medieval stone architecture, heavy iron fittings and ominous fantasy atmosphere',
    'Mimic': 'a living predatory wooden treasure chest, aged wood creaks, iron hardware and animal movement',
    'Mine': 'an old medieval underground mine, rough stone, iron tools, chains and wooden machinery',
    'Scavenger': 'a hostile humanoid scavenger in a dungeon, clothing and worn weapon movement',
    'Sentinel': 'a large armored mechanical sentinel made of iron and stone, heavy joints and plates',
    'Signals': 'a short understated medieval fantasy interface feedback sound, warm physical materials, readable and restrained',
    'Surfaces': 'a close physical contact with the named surface, clear authentic material texture',
}
jobs=[]
for cue, takes in sorted(inventory.items()):
    for i, take in enumerate(takes):
        category=Path(take['path']).parent.name
        words=re.sub(r'(?<=[a-z])(?=[A-Z])', ' ', cue).lower()
        prompt = specific.get(cue, {}).get('prompt') or (
            f'Sound effect for {words}: {contexts.get(category, "grounded medieval fantasy physical sound")}. '
            'Depict this one specific action with a clear onset, detailed material texture, natural movement and a controlled decay. '
            'Designed for DUNGEON, an immersive first-person dark fantasy game. '
            'Close and clear isolated sound, no speech, no music, no unrelated events, minimal room echo.')
        jobs.append((cue, i, take, prompt))

out=root/'Library'/'MOSSFullBank'
out.mkdir(parents=True, exist_ok=True)
device,dtype=generate.resolve_device_dtype()
pipe=generate.mps_compat.load_pipeline(generate.MossSoundEffectPipeline,str(generate.MODEL_DIR),dtype,device)
if device!='cpu' and generate.rocm_compat.is_rocm(): generate.rocm_compat.use_cpu_vae(pipe)
for n,(cue,i,take,prompt) in enumerate(jobs):
    target=out/(cue+'_'+str(i)+'.wav')
    if target.exists(): continue
    print(f'{n+1}/{len(jobs)} {target.name}',flush=True)
    audio=pipe(prompt=prompt,seconds=max(3.0,min(10.0,take['seconds'])),num_inference_steps=25,cfg_scale=4.0,seed=30000+n)
    if not torch.isfinite(audio).all() or audio.abs().max().item()<1e-5:
        print('INVALID',target.name,flush=True); continue
    generate.save_wav(audio,str(target))
    with (out/'manifest.jsonl').open('a',encoding='utf8') as f:
        f.write(json.dumps({'file':target.name,'source':take,'prompt':prompt,'seed':30000+n})+'\n')
