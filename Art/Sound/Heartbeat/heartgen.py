# Headless MOSS-SoundEffect-v2.0 heartbeat takes (DUNGEON section 28). No UI, no playback.
# usage: python heartgen.py <app_dir> <out_dir> <seed> [<seed> ...]
import os, sys, time, json
os.environ.setdefault("TORCHDYNAMO_DISABLE", "1")
os.environ.setdefault("HF_HUB_OFFLINE", "1")
os.environ.setdefault("TRANSFORMERS_OFFLINE", "1")
os.environ.setdefault("TORCH_ROCM_AOTRITON_ENABLE_EXPERIMENTAL", "1")
app = sys.argv[1]; out = sys.argv[2]; seeds = [int(s) for s in sys.argv[3:]]
sys.path.insert(0, app)
import torch, soundfile as sf
import mps_compat, rocm_compat
rocm_compat.apply()
from moss_soundeffect_v2 import MossSoundEffectPipeline

PROMPT = ("Isolated internal human heartbeat, close chest perspective. Organic deep double pulse with a distinct natural "
          "lub-dub, soft tissue resonance and subtle variation. A clean, intimate recording with a sense of exertion. No music, "
          "digital static, high hats, metallic clicking, synthetic bass, environmental noise, artificial impacts or reverb tails.")
P = dict(seconds=8.0, num_inference_steps=50, cfg_scale=4.0, sigma_shift=5.0, max_inference_seconds=30)

device = "cuda" if torch.cuda.is_available() else "cpu"
dtype = torch.bfloat16 if device != "cpu" else torch.float32
t0 = time.time()
pipe = mps_compat.load_pipeline(MossSoundEffectPipeline, os.path.join(app, "models", "MOSS-SoundEffect-v2.0"), dtype, device)
if device != "cpu" and os.environ.get("MOSS_CPU_VAE", "1" if rocm_compat.is_rocm() else "0") == "1":
    rocm_compat.use_cpu_vae(pipe)
print(f"[load] {device} {time.time()-t0:.1f}s", flush=True)
log = []
for seed in seeds:
    t0 = time.time()
    audio = pipe(prompt=PROMPT, seed=seed, **P)
    wav = audio[0].float().cpu().numpy().T
    path = os.path.join(out, f"heart_{seed}.wav")
    sf.write(path, wav, 48000)
    log.append(dict(seed=seed, file=os.path.basename(path), seconds_taken=round(time.time()-t0, 1), **P))
    print(f"[saved] {path} {time.time()-t0:.1f}s", flush=True)
with open(os.path.join(out, "params.json"), "w") as f:
    json.dump(dict(prompt=PROMPT, model="MOSS-SoundEffect-v2.0", device=device, takes=log), f, indent=1)
