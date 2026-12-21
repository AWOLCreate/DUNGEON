"""Generate a review batch with the local MOSS installation, without changing game audio."""
import json
import os
import sys
import time
from pathlib import Path

os.environ.setdefault('HF_HUB_OFFLINE', '1')
os.environ.setdefault('TRANSFORMERS_OFFLINE', '1')
APP = Path(r'C:\Users\Titan\MOSS-DUNGEON-Test\app')
sys.path.insert(0, str(APP))
import torch
torch.backends.cudnn.enabled = False  # Avoid MIOpen lock failures in this environment.
import generate

root = Path(__file__).resolve().parents[2]
out = root / 'Library' / 'MOSSReview'
out.mkdir(parents=True, exist_ok=True)
items = json.loads((Path(__file__).parent / 'moss_prompts.json').read_text(encoding='utf8'))
device, dtype = generate.resolve_device_dtype()
pipe = generate.mps_compat.load_pipeline(generate.MossSoundEffectPipeline, str(generate.MODEL_DIR), dtype, device)
if device != 'cpu' and generate.rocm_compat.is_rocm():
    generate.rocm_compat.use_cpu_vae(pipe)
for item in items:
    path = out / (item['cue'] + '_moss.wav')
    if path.exists():
        continue
    start = time.time()
    print('Generating', item['cue'], flush=True)
    audio = pipe(prompt=item['prompt'], seconds=item['seconds'], num_inference_steps=25, cfg_scale=4.0, seed=item['seed'])
    if not torch.isfinite(audio).all() or audio.abs().max().item() < 1e-5:
        print('FAILED validation', item['cue'], flush=True)
        continue
    generate.save_wav(audio, str(path))
    print('Saved', path, 'seconds', round(time.time() - start, 1), flush=True)
